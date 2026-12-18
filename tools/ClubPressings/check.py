"""Portable crate gate; inspect the checked-in WAV source and metadata, not imported Unity audio."""
from collections import Counter
from itertools import chain
from pathlib import Path
import hashlib
import json
import re
import wave
import numpy as np
from render import ANCHORS, ASSET, BAR, RATE, N, ROOT, parse, peak, rms, stereo
from pressings import BATCHES

def require(test,reason):
    if not test: raise ValueError(reason)
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def check():
    source=Path(__file__).resolve().parent
    scores=list(chain.from_iterable(BATCHES.values()))
    anchors=set(ANCHORS)
    ids={s.id for s in scores} | anchors
    lib=(ROOT/'DJ/Assets/_Game/Core/Audio/TrackLibrary.cs').read_text()
    catalog=set(re.findall(r'Record\("track_([a-z0-9_]+)",',lib))
    require(len(scores)==56 and len(ids)==len(catalog)==60 and ids==catalog,'catalogue coverage')
    for s in scores:
        parse(s)
    # A shared straight kick grid is intentional on 4-on-the-floor records.
    # Their complete rhythmic score (kick plus percussion) and notes are distinct.
    require(len({(s.kick,s.perc) for s in scores})==len(scores),'repeated complete rhythmic grid')
    for member in ('perc','bass','lead'):
        pats={getattr(s,member) for s in scores}
        require(len(pats)==len(scores),'duplicate complete score lane: '+member)
    manifest={}
    stats={}
    for batch_idx,batch in BATCHES.items():
        reports=json.loads((source/f'batch-{batch_idx}.json').read_text())
        require(set(reports)=={s.id for s in batch},f'batch {batch_idx} provenance')
        for id,report in reports.items():
            require(-21.8<=report['lufs_i']<=-19.4,id+' unsafe level overlap')
            stats[id]=report
            manifest.update(report['sha256'])
    for p,h in json.loads((ROOT/'tools/PressureCuts/assets.sha256.json').read_text()).items():
        if p.endswith('.wav'):
            manifest[p]=h
    paths={p.relative_to(ROOT).as_posix() for p in ASSET.glob('*.wav')}
    expected={f'{ASSET.relative_to(ROOT).as_posix()}/{id}_{role}.wav' for id in ids for role in ('low','perc','music')}
    require(paths==expected and all(p in manifest for p in paths),'orphaned runtime WAV or missing release manifest')
    for path,expected_sha in manifest.items():
        require(sha(ROOT/path)==expected_sha,path+' does not match approved master')
    digests={role:set() for role in ('low','perc','music')}
    channel_counts=Counter()
    peaks={}
    for id in ids:
        stems=[]
        for role in ('low','perc','music'):
            p=ASSET/(id+'_'+role+'.wav')
            metadata=p.with_suffix('.wav.meta').read_text()
            for item in ('forceToMono: 0','normalize: 0','loadType: 0','sampleRateSetting: 0','compressionFormat: 0','preloadAudioData: 1'):
                require(item in metadata,str(p)+' missing authored setting '+item)
            with wave.open(str(p),'rb') as clip:
                frames,ch=clip.getnframes(),clip.getnchannels()
                channels=(1,2) if role=='music' else (1,)
                require((frames,clip.getsampwidth(),clip.getframerate())==(N,2,RATE) and ch in channels,str(p)+' grid, PCM or channel count')
                if role=='music' and (ch == 2) != (id in anchors or stats[id]['stereo_music']):
                    raise ValueError(str(p)+' channel policy differs from master')
                raw=clip.readframes(frames)
                filehash=hashlib.sha256(raw).hexdigest()
                require(filehash not in digests[role],str(p)+' has repeated PCM data')
                digests[role].add(filehash)
                buf=np.frombuffer(raw,'<i2').astype('float32').reshape(frames,ch)/32768
                starts=np.arange(0,frames,BAR); ends=starts+BAR-1
                require(np.max(abs(buf[np.concatenate((starts,ends))]))==0,str(p)+' has a nonzero slice edge')
                require(rms(buf)>.003,str(p)+' not an audible stem at source')
                if ch==2:
                    require(rms(buf[:,0]-buf[:,1])>.0019,str(p)+' is dual mono')
                stems.append(stereo(buf))
                channel_counts[(role,ch)]+=1
        peaks[id]=peak(sum(stems))
    overlap=float(np.linalg.norm(sorted(peaks.values())[-2:]))
    require(overlap<.95,'catalogue cannot safely perform arbitrary source equal-power pairs')
    print(f'{len(ids)} playable records; 168 new scored stems + 12 signature seam updates; no duplicate PCM or nonzero bar edges')
    print(f"LOW/PERC: {channel_counts['low',1]}/{channel_counts['perc',1]} mono; MUSIC: {channel_counts['music',2]} true stereo, {channel_counts['music',1]} purposeful mono")
    print(f'Conservative equal-power source peak bound for any two masters: {overlap:.4f} full scale')
if __name__=='__main__':check()
