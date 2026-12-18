#!/usr/bin/env python3
"""Exercise the *actual* WebGL JS plugin with Chromium's OfflineAudioContext.
This models the Emscripten registry and Unity's 2D channel API. It is not a
Unity build, a recording-device check, or a substitute for the Web player.
Install Python playwright + Chromium; pass --chromium if not on PATH.
"""
import argparse
import json
from pathlib import Path
import shutil
from playwright.sync_api import sync_playwright

# The engine normally supplies these objects. The filter implementation itself
# is injected unmodified from the checkout being tested.
SHIMS = '''globalThis.LibraryManager={library:{}};
globalThis.mergeInto=(library, additions)=>Object.assign(library, additions);
globalThis.WEBAudio={};'''
PROBE = '''async () => {
  const plugin=LibraryManager.library;
  async function render(closedDeck) {
    const fs=48000, frames=fs;
    const ctx=new OfflineAudioContext(2,frames,fs);
    Object.assign(WEBAudio,{audioInstances:{},audioContext:ctx});
    globalThis.DeckRogueFilter={...plugin.$DeckRogueFilter,channels:[],targets:[]};
    const stereo=ctx.createChannelMerger(2); stereo.connect(ctx.destination);
    const wave=ctx.createBuffer(1,frames,fs), a=wave.getChannelData(0);
    for (let n=0;n<frames;n++) a[n]=0.075*(Math.sin(2*Math.PI*55*n/fs)+Math.sin(2*Math.PI*3200*n/fs));
    let released=0; const created=[];
    for(let d=0;d<2;d++) {
      // A set before creation must transfer to new channels. For B send it
      // after creation to cover the opposite order and filter independence.
      if(d===0) plugin.DeckRogue_SetDeckFilter(d,d===closedDeck?180:22000,1);
      for(let s=0;s<3;s++) {
        plugin.DeckRogue_BeginChannel(d,s);
        const source=ctx.createBufferSource(),gain=ctx.createGain();
        source.buffer=wave; gain.gain.value=1/3; gain.connect(stereo,0,d);
        const ch={source,gain,spatialBlendLevel:0,configurePanningNodes(){this.source.disconnect();this.source.connect(this.gain);},release(){released++;}};
        WEBAudio.audioInstances[String(d*3+s)]=ch;
        plugin.DeckRogue_CaptureChannel();
        // WebGL can reconfigure panning between captures and playback.
        ch.configurePanningNodes(); ch.source.start(0); created.push(ch);
      }
      if(d===1) plugin.DeckRogue_SetDeckFilter(d,d===closedDeck?180:22000,1);
    }
    if(DeckRogueFilter.channels.length!==2 || DeckRogueFilter.channels.some(row=>row.length!==3)) throw Error('Not all deck/stem channels captured');
    const audio=await ctx.startRendering();
    function amp(c,f) {
      const x=audio.getChannelData(c); let si=0,co=0; const from=fs/2, to=fs; // after smoothing settles
      for(let n=from;n<to;n++) { const phi=2*Math.PI*f*n/fs; si+=x[n]*Math.sin(phi);co+=x[n]*Math.cos(phi); }
      return (2/(to-from))*Math.hypot(si,co);
    }
    for(const ch of created) ch.release();
    if(released!==6 || DeckRogueFilter.channels.some(row=>row.length)) throw Error('Channels leaked/missing release callback');
    return [[amp(0,55),amp(0,3200)],[amp(1,55),amp(1,3200)]];
  }
  const open=await render(-1), Aclosed=await render(0), Bclosed=await render(1);
  function db(r) { return 20*Math.log10(Math.max(r,1e-12)); }
  const rows=[];
  for(const [d,rendered] of [[0,Aclosed],[1,Bclosed]]) {
    const low=db(rendered[d][0]/open[d][0]),high=db(rendered[d][1]/open[d][1]);
    const other=db(rendered[1-d][1]/open[1-d][1]);
    if(![low,high,other].every(Number.isFinite) || Math.abs(low)>3 || high>-24 || Math.abs(other)>0.1) throw Error(`d${d}: low ${low}, high ${high}, other high ${other}`);
    rows.push({deck:d===0?'A':'B',change55HzDb:+low.toFixed(2),change3200HzDb:+high.toFixed(2),otherDeckHighDb:+other.toFixed(2)});
  }
  return rows;
}'''


def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--root',type=Path,default=Path(__file__).resolve().parents[2]);p.add_argument('--chromium',default=shutil.which('chromium'));args=p.parse_args()
    plugin=(args.root/'DJ/Assets/Plugins/WebGL/DeckRogueWebFilter.jslib').read_text(encoding='utf-8-sig')
    with sync_playwright() as pw:
        browser=pw.chromium.launch(executable_path=args.chromium,headless=True)
        context=browser.new_context(offline=True);page=context.new_page();page.add_script_tag(content=SHIMS);page.add_script_tag(content=plugin)
        result=page.evaluate(PROBE); print(json.dumps({'chromium':browser.version,'probes':result},indent=2)); browser.close()

if __name__=='__main__': main()
