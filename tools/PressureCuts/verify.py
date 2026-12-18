"""Audit the checked-in playable assets, not an isolated synthesis function."""
import argparse, hashlib, itertools, json, pathlib, re, subprocess, wave
import numpy as np
from PIL import Image
ROOT = pathlib.Path(__file__).resolve().parents[2]
AUDIO = ROOT/'DJ/Assets/_Game/Audio/Resources/TestLoops'
RES = ROOT/'DJ/Assets/Resources'
IDS = ('neon_pulse','bass_reactor','warehouse_line','signal_carrier')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def fail(cond,msg):
    if not cond: raise AssertionError(msg)
def audit(measure):
    sums={}; paths=[];stats={}
    for id in IDS:
        layers=[]
        for role,ch in (('low',1),('perc',1),('music',2)):
            p=AUDIO/(id+'_'+role+'.wav'); paths.append(p)
            with wave.open(str(p)) as w:
                fail((w.getnchannels(),w.getsampwidth(),w.getframerate(),w.getnframes())==(ch,2,48000,768000),str(p)+' incorrect PCM grid')
                x=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype('float32').reshape(-1,ch)/32768
            fail(np.max(abs(x[[0,-1]]))==0,str(p)+' click at seam')
            fail(np.sqrt(np.mean(x*x))>.004,str(p)+' silent stem')
            meta=pathlib.Path(str(p)+'.meta').read_text()
            fail('forceToMono: 0' in meta and 'normalize: 0' in meta,str(p)+' unexpected importer rematrix/gain')
            layers.append(x)
        lo,pc,mu=layers
        fail(np.sqrt(np.mean((mu[:,0]-mu[:,1])**2))>.002,id+' stereo reduced to dual mono')
        sums[id]=y=lo+pc+mu
        stats[id]={'sample_peak':round(float(np.max(abs(y))),4)}
        if measure:
            run=subprocess.run(['ffmpeg','-hide_banner','-nostats','-f','f32le','-ar','48000','-ac','2','-i','-',
                '-af','ebur128=peak=true','-f','null','-'],input=y.astype('<f4').tobytes(),capture_output=True,check=True)
            summ=run.stderr.decode().split('Summary:')[-1];lufs=float(re.search(r'I:\s+(-?[.\d]+) LUFS',summ)[1])
            fail(-22<=lufs<=-19,id+' integrated loudness mismatches shipping crate');stats[id]['LUFS_I']=lufs
    pair=max(float(np.max(abs(a*np.cos(g)+b*np.sin(g)))) for a,b in itertools.combinations(sums.values(),2) for g in np.linspace(0,np.pi/2,9))
    fail(pair<=.95,'two-deck overlap too hot')
    for n,moves in (('DanceCast',6),('PressureDance',3)):
        p=RES/(n+'.png');paths.append(p); im=Image.open(p).convert('RGBA')
        fail(im.size==(256,40*6*moves),n+' dimensions')
        for row in range(6*moves):
            cells=[im.crop((32*f,40*row,32*f+32,40*row+40)) for f in range(8)]
            fail(all(c.getbbox() for c in cells),n+' empty pose')
            fail(len({c.tobytes() for c in cells})==8,n+' repeated frame row '+str(row))
    p=RES/'PressureRigs.png';paths.append(p);im=Image.open(p).convert('RGBA')
    fail(im.size==(480,360),'wrong rig sheet')
    fail(len({im.crop((0,i*90,480,(i+1)*90)).tobytes() for i in range(4)})==4,'rig duplicated')
    allids={p.name.removesuffix('_music.wav') for p in AUDIO.glob('*_music.wav')}
    cs=(ROOT/'DJ/Assets/_Game/Audio/PixelClubView.Pressure.cs').read_text()
    shaped=set(re.findall(r'case "track_([a-z0-9_]+)":',cs))
    fail(allids==shaped,'missing or orphaned art-directed record')
    fingerprints=set()
    for id in allids:
        h=2166136261
        for c in ('track_'+id).encode('ascii'): h=((h^c)*16777619)&0xffffffff
        fingerprints.add(h)
    fail(len(fingerprints)==len(allids),'non-unique pin stencils')
    for id in IDS[2:]:
        p=ROOT/'tools/ClubRecords/Mixes'/(id+'.wav');paths.append(p)
        target=ROOT/'DJ/Assets/_Game/Editor/Records'/('Club' if id=='warehouse_line' else 'Rewards')/(id.replace('_',' ').title()+'.wav');paths.append(target)
        fail(digest(target)==digest(p),id+' editor preview out of sync')
    paths.append(ROOT/'tools/PressureCuts/pressure-cuts-preview.mp3')
    print(json.dumps({'pressings':stats,'max_two_deck_peak':round(pair,4),'catalog_stencils':len(allids),'distinct_pose_rows':54,'rig_recipes':4},indent=2))
    return {str(p.relative_to(ROOT)):digest(p) for p in sorted(paths)}
if __name__=='__main__':
    ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('--measure',action='store_true',help='also run FFmpeg EBU R128 on the decoded stereo program');ap.add_argument('--write-manifest',action='store_true')
    args=ap.parse_args(); actual=audit(args.measure); manifest=pathlib.Path(__file__).with_name('assets.sha256.json')
    if args.write_manifest:manifest.write_text(json.dumps(actual,indent=2,sort_keys=True)+'\n')
    else:fail(actual==json.loads(manifest.read_text()),'generated assets diverge from approved SHA-256 manifest')
