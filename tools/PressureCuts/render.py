"""Reproducible, sample-free lead arrangements for DECK//ROGUE (Python 3, numpy, scipy).
Run from anywhere. Use --out DIR to audition without touching project files."""
from pathlib import Path
import argparse, subprocess, wave
import numpy as np
from scipy.signal import butter, sosfilt

ROOT = Path(__file__).resolve().parents[2]
ASSET = ROOT / 'DJ/Assets/_Game/Audio/Resources/TestLoops'
RATE = 48000
N = RATE * 16
STEP = RATE // 8
TAU = np.pi * 2
IDS = ('neon_pulse', 'bass_reactor', 'warehouse_line', 'signal_carrier')
# Frets relative to A; each bass phrase deliberately leaves pockets for the kick.
BASS = (
    [(0,0,1.8),(3,12,.8),(6,0,1.2),(9,7,.8),(12,3,1.6),(15,5,.65)],
    [(1,0,.68),(2,0,.76),(3,0,.56),(5,0,.82),(6,0,.58),(7,12,.48),(9,0,.7),(10,0,.7),(11,3,.54),(13,0,.9),(14,7,.65)],
    [(2,0,2.1),(6,0,1.65),(10,7,1.5),(14,3,1.2)],
    [(0,0,2.75),(5,7,.8),(7,3,1.2),(10,0,2.6),(14,-2,1.3)],
)
# Question, answer, and breath are scored, not picked at random. Length in sixteenths.
LINES = (
    [[(0,12,1.35),(3,19,.7),(6,15,2.1)],[(2,22,1),(7,19,1),(10,15,1.75),(14,10,.7)]],
    [[(2,0,.9),(5,12,.7),(7,15,.55),(10,0,.9),(14,7,.8)],[(2,0,.9),(5,7,1),(11,10,.85),(14,3,.9)]],
    [[(3,0,1.8),(10,5,1.25)],[(2,3,1.4),(14,-2,1.2)]],
    [[(0,12,1.1),(3,19,.65),(5,24,.6)],[(8,7,1.65),(12,15,1),(15,10,.55)]],
)
SHUFFLE = (.095,.024,.145,.105)
DROPS = (4,6,4,4)
def time(sec): return np.arange(max(1,round(RATE*sec))) / RATE
def smooth(t,attack,decay):
    return np.minimum(t/attack,1)*np.exp(-decay*t)*np.clip((t[-1]-t)/.006,0,1)
def band(x,low,high=None):
    return sosfilt(butter(2,[low,high] if high else low,btype='bandpass' if high else 'highpass',fs=RATE,output='sos'),x)
def pcm(x): return np.rint(np.clip(x,-1,1)*32767).astype('<i2')
def write(path, x):
    path.parent.mkdir(parents=True,exist_ok=True)
    with wave.open(str(path),'wb') as w:
        w.setparams((1 if x.ndim==1 else x.shape[1],2,RATE,len(x),'NONE','not compressed'))
        w.writeframes(pcm(x).tobytes())
def hz(fret,root=55): return root * 2**(fret/12)
def cyclic(dst,at,x):
    i=round(at)%N; head=min(len(x),N-i); dst[i:i+head]+=x[:head]
    if head<len(x): dst[:len(x)-head]+=x[head:]
def norm(x,target): return x*(target/np.max(np.abs(x)))
def kick(k,rng):
    t=time((.32,.405,.38,.28)[k]); f=(52,48,54,58)[k]
    phi=TAU*(f*t+102*.023*(1-np.exp(-t/.023))+235*.004*(1-np.exp(-t/.004)))
    body=np.sin(phi)+(.13 if k!=1 else .27)*np.sin(2*phi)*np.exp(-t*14)
    transient=.13*band(rng.standard_normal(len(t)),1300,6200)*np.exp(-t*510)
    return np.tanh((body+transient)*(1.55,2.3,1.34,1.55)[k])*smooth(t,.0013,(12,10,12,15)[k])
def bass(k,fret,steps,bar):
    t=time(.125*steps+.025); p=TAU*hz(fret)*t
    # additive partials decay independently; filtering/panning never shifts the sub image
    b=np.sin(p)+(.38,.60,.25,.52)[k]*np.sin(2*p)*np.exp(-8*t)+.18*np.sin(3*p)
    if k==1: b+=sum(.5/j*np.sin(j*p)*np.exp(-j*(1.9+.3*(bar%3))*t) for j in range(4,11))
    if k==3: b+=.16*np.sin(3*p+.85*np.sin(2*p))*np.exp(-t*9)
    return np.tanh(b*1.35)*smooth(t,.005,(4.9,8.5,4.2,3.8)[k])
def drum(voice,k,rng):
    sec={'ch':.073,'oh':.22,'clap':.25,'rim':.11,'can':.19,'ghost':.13}[voice]
    t=time(sec); n=rng.standard_normal(len(t))
    if voice in ('ch','oh'):
        c=(3900,5100,4500,3600)[k]
        src=.32*band(n,c,14500)+.18*sum(np.sin(TAU*f*t) for f in (3011,4013,5261,6983))*np.exp(-23*t)
        return src*smooth(t,.0015,25 if voice=='oh' else 83)
    if voice in ('clap','ghost'):
        comb=sum(np.exp(-np.maximum(t-offset,0)*385)*(t>=offset) for offset in (0,.010,.021))
        snap=band(n,(820,1020,1100,970)[k],(7400,5900,6100,9050)[k])
        clav=.38*np.sin(TAU*(178*t+.54*(1-np.exp(-t/.009))))
        return (snap*(.36+.7*comb)+clav*np.exp(-30*t))*smooth(t,.0016,26 if voice=='clap' else 43)
    f=(620,431,785,970)[k]*(1 if voice=='rim' else .58)
    return (.64*np.sin(TAU*f*t)+.37*np.sin(TAU*(1.58*f)*t)+.19*band(n,1500,6500))*smooth(t,.0018,50 if voice=='rim' else 25)
def instr(k,fret,steps,answer,bar):
    t=time(.125*steps+(.09,.042,.38,.076)[k]); f=hz(fret,220); p=TAU*f*t
    if k==0:  # hard-sync-like fluorescent glass, with an answering bell
        s=np.sin(p+(1.9 if answer else 3.4)*np.exp(-t*13)*np.sin(p*1.5))+.19*np.sin(2*p)
        env=smooth(t,.006,8+answer*2)
    elif k==1: # one-pole-like harmonic sweep in a mono-compatible acid reed
        decay=9-(bar%4)*1.6
        s=sum(np.sin(j*p)/j*np.exp(-j*t*decay) for j in range(1,14))+.18*np.sin(p+1.6*np.sin(p)*np.exp(-t*25))
        env=smooth(t,.003,7)
    elif k==2: # minor ninth voicing, short muted chord; the room return is part of the music stem
        s=np.zeros_like(t)
        for ii,n in enumerate((0,3,7,14)):
            q=TAU*f*2**(n/12)*t
            s+=.31*np.sin(q+.29*np.sin(q*2))+.07*np.sin(2*q+ii*.31)
        env=smooth(t,.009,8.8)
    else: # two interleaved narrow-band operators; a space after the call
        s=np.sin(p+2.7*np.exp(-20*t)*np.sin(p*(2 if answer else 3)))+.27*np.sin(2*p)
        env=smooth(t,.004,12 if answer else 9)
    return s*env
def render(k):
    rng=np.random.default_rng(41311+101*k); low=np.zeros(N); sub=np.zeros(N); pc=np.zeros(N); mu=np.zeros((N,2))
    kickwave=kick(k,rng); drum_bank={(v,j):drum(v,k,rng) for v in ('ch','oh','clap','ghost','rim','can') for j in range(4)}
    duck=np.ones(N)
    for bar in range(8):
        pre=bar==DROPS[k]-1; drop=bar==DROPS[k]; lift=bar>DROPS[k]
        transpose = ((0,0,0,3,0,0,5,-2),(0,0,0,0,3,0,0,-2),(0,0,5,0,0,0,-2,0),(0,0,0,5,0,0,3,-2))[k][bar]
        def at(step,shuffle=True): return (bar*16+step+(SHUFFLE[k] if shuffle and int(step)%2 else 0))*STEP
        def put(v,step,amp):
            cyclic(pc,at(step)+rng.integers(-27,28),drum_bank[v,(bar+int(step))%4]*amp)
        kicks=([(0,3,7,10),(0,6,9,14)] if k==0 else [(0,4,8,12),(0,4,8,12)] if k<3 else [(0,3,10),(0,7,9,14)])[bar%2]
        if bar==7: kicks=tuple(s for s in kicks if s<13)+(14,)
        for s in kicks:
            if pre and s>=8: continue
            n=round(at(s,False)); a=.98 if s%4==0 else .76
            cyclic(low,n,kickwave*a)
            length=round(.17*RATE); idx=(n+np.arange(length))%N
            duck[idx]=np.minimum(duck[idx],.25+.75*(1-np.exp(-time(.17)/.047)))
        for s,f,d in BASS[k]:
            if pre and s>=8: continue
            cyclic(sub,at(s),bass(k,f+transpose,d,bar)*(.69 if s%2==0 else .60))
        for s in range(16):
            if pre and s>=14: continue
            vel=(.34 if s%2==0 else .1)*(1 if s%4==2 else .75)
            if s%2==0 or (s in (5,11,15) and (bar+k)%3!=0):
                put('oh' if s%4==2 and (bar+s+k)%3!=0 else 'ch',s,vel)
        for s in ((4,12),(4,12),(4,12),(8,))[k]:
            if not (pre and s>=12): put('clap',s,.78 if s!=4 or k!=2 else .65)
        for s in ((11,15),(3,11),(5,13),(4,11,15))[k]:
            if not pre and (bar%2 or s<12): put('rim' if s<13 else 'ghost',s,.18+.10*(bar%2))
        if (bar%2 or drop) and not pre:
            for j in (1,9) if k==1 else (6,): put('can',j,.22)
        if pre or bar==7:
            for j,s in enumerate((11,12.5,13.5) if pre else (13,14.5,15.5)): put('ghost' if k!=2 else 'can',s,.22+j*.065)
        line=LINES[k][bar%2]
        for j,(s,f,d) in enumerate(line):
            if pre and s>=8: continue
            tone=instr(k,f+(transpose if k!=2 else 0),d,bar%2,bar)
            pan=(.55 if j%2==0 else .42)+(.06 if bar%2 else 0)
            stereo=np.column_stack((tone*np.cos(pan*np.pi/2),tone*np.sin(pan*np.pi/2)))
            cyclic(mu,at(s),stereo*(1.10 if drop else .93))
            # Different short early reflections per side; stronger dotted send only on line endings.
            for delay,g in ((.035,.13),(.057,.085),(.375,.32 if j==len(line)-1 else .12),(.75,.11)):
                cyclic(mu,at(s)+delay*RATE,stereo[:,::-1]*g*(1.4 if k==2 else .95))
        if drop or lift and bar%2==0:
            s=(12,15,8,6)[k]; echo=instr(k,(19,12,7,24)[k],.7,True,bar)
            cyclic(mu,at(s),np.column_stack((echo*.36,echo*.25)))
    low+=sub*duck
    low=norm(np.tanh(low*1.28),.49); pc=norm(np.tanh(pc*1.35),.17)
    mu=band(mu.T[0],95),band(mu.T[1],95)
    mu=norm(np.tanh(np.stack(mu,axis=1)*1.27),.31)
    # The break is an actual breath even with an echo send open; preserve the PERC timing cue.
    i=DROPS[k]*RATE*2; l=int(.12*RATE); ramp=np.linspace(1,.03,l)
    low[i-l:i]*=ramp; mu[i-l:i]*=ramp[:,None]
    # Match the full crate's 1/2/4-bar slice edges. The composition stays unchanged.
    bar_window=np.ones(N//8)
    bar_window[:68]=np.linspace(0,1,68)
    bar_window[-260:]=np.linspace(1,0,260)
    fade=np.tile(bar_window,8)
    low*=fade; pc*=fade; mu*=fade[:,None]
    mx=(low+pc)[:,None]+mu; gain=min(1,.663/np.max(abs(mx)))
    # QA measured the existing shipping crate at -20.95 median integrated LUFS.
    # Preserve the shape and relative layer levels; no runtime limiter or duck added.
    gain *= 10**((-5.2,-6.0,-6.5,-4.4)[k]/20)
    return low*gain,pc*gain,mu*gain,mx*gain
if __name__=='__main__':
    ap=argparse.ArgumentParser(description=__doc__); ap.add_argument('--out',type=Path); ap.add_argument('--preview',type=Path)
    args=ap.parse_args(); out=args.out or ASSET; mixes=[]
    for k,id in enumerate(IDS):
        lo,pc,mu,mx=render(k); mixes.append(mx)
        for role,stem in (('low',lo),('perc',pc),('music',mu)): write(out/(id+'_'+role+'.wav'),stem)
        if not args.out and k>=2:
            title=id.replace('_',' ').title()+'.wav'
            write(ROOT/'tools/ClubRecords/Mixes'/(id+'.wav'),mx)
            write(ROOT/'DJ/Assets/_Game/Editor/Records'/('Club' if k==2 else 'Rewards')/title,mx)
        print(id,'peak %.3f, rms %.3f, side rms %.3f' %
              (np.max(abs(mx)),np.sqrt(np.mean(mx**2)),np.sqrt(np.mean((mu[:,0]-mu[:,1])**2))))
    if args.preview:
        # Beat-aligned transitions: six seconds of each record plus two-second equal-power handovers.
        reel=mixes[0][2*RATE:10*RATE].copy()
        for mx in mixes[1:]:
            seg=mx[2*RATE:12*RATE]; g=np.linspace(0,np.pi/2,2*RATE)[:,None]
            reel[-2*RATE:]=reel[-2*RATE:]*np.cos(g)+seg[:2*RATE]*np.sin(g)
            reel=np.concatenate((reel,seg[2*RATE:]))
        if args.preview.suffix.lower()=='.mp3':
            # Distribution-only loudness lift. Never adjust the game/importer gains to master the reel.
            subprocess.run(['ffmpeg','-v','error','-y','-f','s16le','-ar',str(RATE),'-ac','2','-i','pipe:0',
                '-map_metadata','-1','-af','volume=4dB','-fflags','+bitexact','-flags:a','+bitexact',
                '-c:a','libmp3lame','-b:a','192k','-id3v2_version','0',str(args.preview)],
                input=pcm(reel).tobytes(),check=True)
        else:
            write(args.preview,reel)
