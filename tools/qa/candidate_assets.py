#!/usr/bin/env python3
"""Validate built-in Unity resources in a checkout, not a Unity build or a human playtest.

Usage: python tools/qa/candidate_assets.py --root . --json /tmp/assets.json
Requires Python 3, NumPy. Uses only committed WAV/Unity source assets; never rewrites them.
"""
import argparse
import collections
import itertools
import json
from pathlib import Path
import re
import sys
import wave
import numpy as np


def audit(root, focus):
    assets = root / 'DJ/Assets'
    loopdir = assets / '_Game/Audio/Resources/TestLoops'
    catalog = (assets / '_Game/Core/Audio/TrackLibrary.cs').read_text(encoding='utf-8-sig')
    records = re.findall(r'Record\(\s*"(track_[^"]+)"\s*,\s*"[^"]*"\s*,\s*"[^"]*"\s*,\s*\d+\s*,\s*"[^"]*"\s*,\s*"([^"]+)"', catalog)
    expected = [sid for _, sid in records]
    errors, warnings, mixes, focus_metrics = [], [], {}, {}
    def gate(ok, msg):
        if not ok: errors.append(msg)
    gate(bool(records), 'No catalog records parsed')
    gate(len(set(expected)) == len(expected), 'Duplicate resource stem key in catalog')
    gate(len(dict(records)) == len(records), 'Duplicate track id in catalog')
    gates = {t+'_'+r for t in expected for r in ('low', 'perc', 'music')}
    actual = {p.stem for p in loopdir.glob('*.wav')}
    for key in sorted(gates-actual): errors.append('Missing catalog stem: '+key)
    if actual-gates: warnings.append('Unreferenced stems: '+', '.join(sorted(actual-gates)))
    formats = collections.Counter(); guids = set()
    for f in sorted(loopdir.glob('*.wav')):
        m = Path(str(f)+'.meta')
        guid = re.search(r'^guid: ([0-9a-f]{32})$', m.read_text(), re.M) if m.is_file() else None
        gate(guid is not None, f'Missing Unity asset GUID: {f.name}')
        if guid:
            gate(guid[1] not in guids, f'Duplicate WAV GUID: {f.name}'); guids.add(guid[1])
        with wave.open(str(f), 'rb') as wav:
            fmt = (wav.getframerate(), wav.getnframes(), wav.getnchannels(), wav.getsampwidth()); formats[fmt] += 1
            gate(fmt[0] == 48000 and fmt[1] == 768000, f'Grid mismatch: {f.name} {fmt}')
            gate(fmt[3] == 2, f'Expected 16-bit delivery PCM: {f.name} {fmt}')
            gate(fmt[2] in ((1,2) if f.stem.endswith('_music') else (1,)), f'Unexpected channels: {f.name} {fmt}')
    for name in focus:
        if name not in expected: errors.append('Focus track not found: '+name); continue
        layers = []
        for role in ('low', 'perc', 'music'):
            with wave.open(str(loopdir / f'{name}_{role}.wav'), 'rb') as wav:
                if wav.getsampwidth()!=2: continue
                raw = wav.readframes(wav.getnframes()); x = np.frombuffer(raw, '<i2').astype('float32').reshape(-1,wav.getnchannels()) / 32768
                if x.shape[0] != 768000 or x.shape[1] not in (1,2): continue
                gate(float(np.sqrt(np.mean(x*x))) > .001, f'{name}/{role} is effectively silent')
                gate(float(np.max(np.abs(x[-1]-x[0]))) <= .03, f'Potential wrap click: {name}/{role}')
                gate(float(np.max(np.abs(x))) < .999, f'Clipped stem: {name}/{role}')
                layers.append(x)
        if len(layers)!=3: continue
        mix = layers[0]+layers[1]+layers[2]; no_low = layers[1]+layers[2]; peak = float(np.max(np.abs(mix)))
        gate(peak < 1., f'Clip in full record: {name}'); mixes[name] = mix
        # Mean magnitude squared below 140 Hz, comparing actual source mixes before/after bass kill.
        def bass(x):
            block = x.mean(axis=1).reshape(-1,3840); win = np.hanning(3840)
            b = np.fft.rfft(block*win,axis=1)[:,1:12]
            return float(np.mean(b.real*b.real+b.imag*b.imag))
        delta_db = 10*np.log10((bass(mix)+1e-12)/(bass(no_low)+1e-12))
        gate(delta_db > 2., f'Bass kill changes sub-140Hz energy by only {delta_db:.2f} dB on {name}')
        bar_rms = np.sqrt(np.mean(np.square(mix.reshape(8,96000,-1)),axis=(1,2)))
        focus_metrics[name] = dict(mix_peak=round(peak,3), bass_drop_db=round(float(delta_db),2),bar_rms=[round(float(i),3) for i in bar_rms])
    worst_pair = {'peak':0., 'pair':None, 'fader':None}
    for (name_a,a),(name_b,b) in itertools.combinations(mixes.items(),2):
        for pos in (.125,.25,.375,.5,.625,.75,.875):
            p = float(np.max(np.abs(np.cos(pos*np.pi*.5)*a + np.sin(pos*np.pi*.5)*b)))
            if p>worst_pair['peak']: worst_pair=dict(peak=round(p,4),pair=[name_a,name_b],fader=pos)
            gate(p<1., f'Full-scale equal-power overlap: {name_a}+{name_b} at {pos}: {p:.4f}')
    route_text=(root/'DJ/ProjectSettings/EditorBuildSettings.asset').read_text()
    route=re.findall(r'- enabled: 1\s+path: (.+?)\s+guid: ([0-9a-f]{32})',route_text)
    gate([Path(p).stem for p,g in route][:3]==['Boot','MainMenu','AudioSpike'],'Boot/MainMenu/AudioSpike scene route changed')
    for p,g in route:
        scene=root/'DJ'/p; meta=Path(str(scene)+'.meta'); gate(scene.is_file() and meta.is_file() and ('guid: '+g) in meta.read_text(), 'Scene reference does not resolve: '+p)
    return dict(catalog_records=len(records),wav_stems=len(actual),grid_formats={str(k):v for k,v in sorted(formats.items())},scenes=[p for p,g in route],focus=focus_metrics,worst_equal_power=worst_pair,warnings=warnings,errors=errors)


def loudness(root, focus, report):
    """Measure real stereo-broadcast stem sums; do not normalize away gain mismatches."""
    from concurrent.futures import ThreadPoolExecutor
    import shutil
    import subprocess
    if not shutil.which('ffmpeg'):
        report['errors'].append('--loudness requires ffmpeg with ebur128')
        return
    loops = root / 'DJ/Assets/_Game/Audio/Resources/TestLoops'
    # This project-wide timing enforcer runs on every fresh import. Per-asset channel
    # layout and mastering are owned by .meta; checking .meta alone missed a real regression.
    enforcer = (root / 'DJ/Assets/_Game/Editor/TestLoopAudioImport.cs').read_text(encoding='utf-8-sig')
    if re.search(r'\bimporter\.(?:forceToMono|normalize)\s*=', enforcer):
        report['errors'].append('Shared Unity timing enforcer overwrites authored channel layout/normalization')
    for name in focus:
        for role in ('low', 'perc', 'music'):
            importer = (loops / f'{name}_{role}.wav.meta').read_text(encoding='utf-8-sig')
            if not all(re.search(r'^\s*'+key+r': 0\s*$', importer, re.M) for key in ('forceToMono', 'normalize')):
                report['errors'].append(f'{name}_{role}: Unity importer does not preserve the authored stem gain/layout')
    def measure(name):
        layers = []
        for role in ('low', 'perc', 'music'):
            with wave.open(str(loops / f'{name}_{role}.wav')) as wav:
                x = np.frombuffer(wav.readframes(wav.getnframes()), '<i2').astype('float32') / 32768
                layers.append(x.reshape(-1, wav.getnchannels()))
        mixed = sum(layers)
        samples = np.broadcast_to(mixed, (len(mixed), 2)).astype('<f4').tobytes()
        process = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-f', 'f32le', '-ar', '48000',
                                  '-ac', '2', '-i', '-', '-af', 'ebur128=peak=true', '-f', 'null', '-'],
                                 input=samples, capture_output=True, check=True)
        summary = process.stderr.decode().split('Summary:')[-1]
        lufs = float(re.search(r'I:\s+(-?[.\d]+) LUFS', summary)[1])
        return name, lufs
    names = sorted(f.name[:-8] for f in loops.glob('*_low.wav'))
    with ThreadPoolExecutor(max_workers=4) as executor:
        readings = dict(executor.map(measure, names))
    comparison = [v for k, v in readings.items() if k not in focus]
    if not comparison:
        report['errors'].append('No remaining records to compare to focus masters')
        return
    median = float(np.median(comparison))
    selected = {i: readings[i] for i in focus if i in readings}
    # A patch should not create a large volume jump between catalogues.
    for key, value in selected.items():
        if abs(value - median) > 3.:
            report['errors'].append(f'{key}: {value:.1f} LUFS vs other records median {median:.1f} (limit 3 LU)')
    report['master_lufs'] = {'reference_records': len(comparison), 'reference_median': round(median, 2),
                             'focus': selected, 'method': 'EBU R128 stereo; mono stems duplicated to L and R'}


def stage_assets(root, report):
    from PIL import Image
    import hashlib
    resources = root / 'DJ/Assets/Resources'
    atlas_rows = {'DanceCast': 36, 'PressureDance': 18}
    for name, rows in atlas_rows.items():
        file = resources / (name + '.png')
        if not file.exists():
            report['errors'].append(f'Missing {name} dance atlas'); continue
        im = Image.open(file).convert('RGBA')
        if im.size != (256, rows * 40):
            report['errors'].append(f'{name}: incorrect 6-person, 8-frame atlas dimensions {im.size}'); continue
        for row in range(rows):
            cells = [im.crop((x*32, row*40, (x+1)*32, (row+1)*40)) for x in range(8)]
            if any(not c.getchannel('A').getbbox() for c in cells):
                report['errors'].append(f'{name} row {row}: empty frame')
            if len({hashlib.sha256(c.tobytes()).digest() for c in cells}) < 8:
                report['errors'].append(f'{name} row {row}: duplicate animation frames')
    for name in (*atlas_rows, 'PressureRigs'):
        meta = resources / (name + '.png.meta')
        if not meta.exists() or 'isReadable: 1' not in meta.read_text() or 'nPOTScale: 0' not in meta.read_text():
            report['errors'].append(f'{name}: runtime GetPixels32 requires readable, non-rescaled texture')
    rigs = resources / 'PressureRigs.png'
    if not rigs.exists() or Image.open(rigs).size != (480, 360):
        report['errors'].append('Missing or invalid four-fixture atlas')
    report['stage_source'] = {'people': 6, 'poses_per_person': 9, 'frames_per_pose': 8, 'venue_rig_variants': 4}


def main():
    ap=argparse.ArgumentParser(description=__doc__); ap.add_argument('--root',type=Path,default=Path(__file__).resolve().parents[2]);ap.add_argument('--json',type=Path);ap.add_argument('--focus',nargs='+',default=['neon_pulse','bass_reactor','warehouse_line','signal_carrier'])
    ap.add_argument('--loudness', action='store_true', help='use FFmpeg to match featured masters against the other records')
    ap.add_argument('--stage', action='store_true', help='also validate the pressure-stage source atlases (Pillow required)')
    args=ap.parse_args()
    report=audit(args.root.resolve(),args.focus)
    if args.loudness and not report['errors']: loudness(args.root.resolve(), args.focus, report)
    if args.stage: stage_assets(args.root.resolve(), report)
    result=json.dumps(report,indent=2,ensure_ascii=False);print(result)
    if args.json: args.json.write_text(result+'\n',encoding='utf-8')
    return 1 if report['errors'] else 0

if __name__=='__main__': sys.exit(main())
