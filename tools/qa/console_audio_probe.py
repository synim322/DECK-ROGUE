#!/usr/bin/env python3
"""Render actual C# console programs with game WAVs and the WebGL filter in Chromium.

Create trace.json with tools/qa/DeckRogue.AudioProbe. This is a deterministic,
source-level A/B using a test Unity command sink, not the Unity Player/audio driver.
Python: NumPy, Playwright. Optional --wave outputs an equal-level-settings reel.
"""
from __future__ import annotations

import argparse
import base64
import json
from pathlib import Path
import shutil
import sys
import wave
import numpy as np
from playwright.sync_api import sync_playwright

SHIMS = '''globalThis.LibraryManager={library:{}};
globalThis.mergeInto=(library, additions)=>Object.assign(library, additions);
globalThis.WEBAudio={};'''
PROBE = r'''async trace => {
    const fs = 48000, lib = LibraryManager.library;
    const clipIds = ['A_Low', 'A_Perc', 'A_Music', 'B_Low', 'B_Perc', 'B_Music'];
    const decode = new OfflineAudioContext(2, 128, fs);
    const clips = {};
    await Promise.all(clipIds.map(async id => {
        const bytes = await (await fetch(`/audio/${id}.wav`)).arrayBuffer();
        clips[id] = await decode.decodeAudioData(bytes);
        if (clips[id].length !== 768000) throw Error(`Decoded stem has wrong length: ${id}`);
    }));
    const result = {};
    for (const [mode, program] of Object.entries(trace.Programs)) {
        const ctx = new OfflineAudioContext(2,fs*trace.Seconds,fs);
        let time = 0;
        Object.assign(WEBAudio, {audioInstances:{}, audioContext:{get currentTime(){return time;},createBiquadFilter:()=>ctx.createBiquadFilter()}});
        globalThis.DeckRogueFilter = {...lib.$DeckRogueFilter, channels:[], targets:[]};
        for (const e of program.Events) {
            const deck = e.Clip.charAt(0) === 'A' ? 0 : 1;
            const role = clipIds.indexOf(e.Clip) % 3;
            const column = 1 + role + deck*5;
            lib.DeckRogue_BeginChannel(deck,role);
            const gain = ctx.createGain(), source = ctx.createBufferSource();
            source.buffer = clips[e.Clip]; source.loop = true;
            gain.connect(ctx.destination);
            const ch = { source, gain, spatialBlendLevel:0, configurePanningNodes(){this.source.disconnect();this.source.connect(this.gain);}, release(){} };
            WEBAudio.audioInstances[String(Object.keys(WEBAudio.audioInstances).length+1)] = ch;
            lib.DeckRogue_CaptureChannel();
            ch.configurePanningNodes();
            if (!ch.deckRogueFilter) throw Error('A real splice was not installed');
            source.start(e.Start,e.Offset); source.stop(e.Stop);
            for (const f of program.Frames) {
                if (f[0] === 0) gain.gain.setValueAtTime(f[column],0);
                else gain.gain.linearRampToValueAtTime(f[column],f[0]);
            }
        }
        for(const f of program.Frames) {
            time=f[0];
            lib.DeckRogue_SetDeckFilter(0,f[4],f[5]);
            lib.DeckRogue_SetDeckFilter(1,f[9],f[10]);
        }
        const out=await ctx.startRendering();
        const interleaved=new Float32Array(out.length*2);
        for (let c=0;c<2;c++) {const x=out.getChannelData(c);for(let n=0;n<out.length;n++) interleaved[2*n+c]=x[n];}
        const bytes=new Uint8Array(interleaved.buffer);
        let buf='';for(let i=0;i<bytes.length;i+=16000)buf+=String.fromCharCode(...bytes.subarray(i,i+16000));
        result[mode]=btoa(buf);
    }
    return result;
}'''


def rms(y):
    return float(np.sqrt(np.mean(np.square(y, dtype=np.float64))))


def db(ratio):
    return round(float(20*np.log10(max(1.e-12, ratio))), 2)


def high(y):
    # Same time window, no smoothing the measured A/B. 2.5–12 kHz power.
    v = y.reshape(-1, 960, 2).astype('float64') * np.hanning(960)[None,:,None]
    f = np.fft.rfft(v, axis=1)
    return float(np.sqrt(np.mean(np.square(np.abs(f[:,50:240,:])))))


def analyze(audio):
    start,end=5*48000, int(7.5*48000)
    reference=audio['Dry'][start:end]
    baseline_rms=rms(reference)
    if baseline_rms<.005:
        raise ValueError('Dry reference is effectively silent')
    errors=[]
    measured={}
    for key, x in audio.items():
        if not np.all(np.isfinite(x)):
            errors.append(f'{key}: nonfinite audio')
        wet=x[start:end]
        if key in ('Transport', 'KnifePlain', 'KnifePad'):
            # This one changes track alignment, not circuit tone. Its schedule is checked in C#.
            continue
        delta=db(rms(wet-reference)/baseline_rms)
        peak=float(np.max(np.abs(x)))
        if peak>=.998:
            errors.append(f'{key}: full-scale clip risk ({peak:.4f})')
        if key != 'Dry' and delta<-31.:
            errors.append(f'{key}: same controls, rendered change is nearly a no-op ({delta:.2f} dBr)')
        measured[key] = {'full_capture_peak_dBFS': db(peak), 'window_RMS_change_dB': db(rms(wet)/baseline_rms),
                         'window_difference_RMS_dBr': delta, 'window_2500_to_12000_Hz_change_dB': db(high(wet)/high(reference))}
    if measured['Cut']['window_2500_to_12000_Hz_change_dB'] > -1.5:
        errors.append('Cut does not actually soften 2.5–12 kHz in this practical blend')
    if 'KnifePad' in audio and 'KnifePlain' in audio:
        a, b = audio['KnifePlain'], audio['KnifePad']
        times = (.15,.39)
        deltas = []
        for start in times:
            sample = round((5+start)*48000)
            y = slice(sample, sample + 4*960)
            deltas.append(db(high(b[y])/max(1e-12,high(a[y]))))
        measured['KnifeManualCUT'] = {'first_and_second_top_window_change_dB': deltas,
                                      'full_capture_peak_dBFS': db(float(np.max(np.abs(b))))}
        if max(deltas)>-2. or float(np.max(np.abs(b)))>=.998:
            errors.append('Manual CUT pad is not cleanly distinguishable in actual PCM')
    return measured,errors


def write_wav(path, audio):
    parts=[]
    track_order=['Dry','Cut','Dry','Strips','Dry','Latch','Dry','Ear','Dry','Knife']
    gap=np.zeros((6000,2),dtype='float32')
    for key in track_order:
        # Same aligned part on each gear; fixed global master gain, no auto-level on Ear.
        x=audio[key][5*48000:7*48000].copy()
        ramp=np.linspace(0,1,960,dtype='float32')[:,None]
        x[:960]*=ramp; x[-960:]*=ramp[::-1]
        parts.extend((x,gap))
    if 'KnifePad' in audio and 'KnifePlain' in audio:
        for key in ('KnifePlain','KnifePad'):
            x=audio[key][int(4.5*48000):int(6.5*48000)].copy()
            x[:960]*=ramp; x[-960:]*=ramp[::-1]
            parts.extend((x,gap));track_order.append(key)
    with wave.open(str(path),'wb') as w:
        w.setnchannels(2);w.setsampwidth(2);w.setframerate(48000)
        w.writeframes((np.clip(np.vstack(parts),-1,1)*32767).astype('<i2').tobytes())
    return track_order


def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('trace',type=Path);p.add_argument('--wave',type=Path);p.add_argument('--json',type=Path)
    p.add_argument('--root',type=Path,default=Path(__file__).resolve().parents[2]);p.add_argument('--chromium',default=shutil.which('chromium'))
    p.add_argument('--pair',nargs=2,default=['neon_pulse','city_static'],metavar=('DECK_A','DECK_B'))
    a=p.parse_args(); root=a.root.resolve(); data=json.loads(a.trace.read_text()); plugin=(root/'DJ/Assets/Plugins/WebGL/DeckRogueWebFilter.jslib').read_text(encoding='utf-8-sig')
    loops=root/'DJ/Assets/_Game/Audio/Resources/TestLoops'; routes={f'/audio/{d}_{role}.wav':loops/f'{key}_{role.lower()}.wav' for d,key in zip(('A','B'),a.pair) for role in ('Low','Perc','Music')}
    with sync_playwright() as pw:
        browser=pw.chromium.launch(executable_path=a.chromium,headless=True)
        ctx=browser.new_context()
        def fixture(route):
            path=route.request.url.removeprefix('http://deckrogue-qa.invalid')
            if path=='/':route.fulfill(status=200,body='<!doctype html><meta charset=utf-8><title>Deck Rogue QA</title>')
            elif path in routes:route.fulfill(status=200,content_type='audio/wav',path=routes[path])
            else:route.abort()
        ctx.route('http://deckrogue-qa.invalid/**',fixture)
        page=ctx.new_page();page.goto('http://deckrogue-qa.invalid/');page.add_script_tag(content=SHIMS);page.add_script_tag(content=plugin)
        buffers=page.evaluate(PROBE,data); version=browser.version;browser.close()
    audio={k:np.frombuffer(base64.b64decode(v),'<f4').reshape(-1,2) for k,v in buffers.items()}
    results, errors = analyze(audio)
    plain = np.array(data['Programs']['KnifePlain']['Frames']); pad = np.array(data['Programs']['KnifePad']['Frames'])
    same_low = bool(np.array_equal(plain[:,6], pad[:,6]))
    if not same_low: errors.append('Manual CUT changed the native target of the LOW channel')
    report={'chromium':version,'pair':a.pair,'window':'5.0–7.5 seconds, same performance/recording and fader for each circuit',
            'mode_metrics':results,'manual_CUT_low_target_unchanged':same_low,'quantized_CUE_at_seconds':data['Programs']['Transport']['CueAt'],
            'loop_clocks':{k:[v['LoopLanded'],v['LoopExited']] for k,v in data['Programs'].items()},'errors':errors}
    if a.wave: report['reel_order']=write_wav(a.wave,audio)
    rendered=json.dumps(report,indent=2,ensure_ascii=False);print(rendered)
    if a.json:a.json.write_text(rendered+'\n',encoding='utf-8')
    return 1 if errors else 0


if __name__=='__main__': sys.exit(main())
