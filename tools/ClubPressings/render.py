"""Render authored, mixable DECK//ROGUE scores. Requires NumPy, SciPy and FFmpeg.
Original synthesis only; no external samples or recordings."""
from __future__ import annotations
from concurrent.futures import ThreadPoolExecutor
from itertools import chain
from pathlib import Path
import argparse
import hashlib
import json
import re
import subprocess
import wave
import numpy as np
from scipy.signal import butter, sosfilt
from pressings import BATCHES, Pressing

ROOT = Path(__file__).resolve().parents[2]
ASSET = ROOT/'DJ/Assets/_Game/Audio/Resources/TestLoops'
EDITOR = ROOT/'DJ/Assets/_Game/Editor/Records'
MIXES = ROOT/'tools/ClubRecords/Mixes'
RATE, N, GRID, BAR = 48000, 768000, 6000, 96000
TAU = np.pi*2
MINOR = (0,2,3,5,7,8,10)
NOTES = 'abcdefgABCDEFG'
STEPS = '0123456789abcdef'
ANCHORS = ('neon_pulse','bass_reactor','warehouse_line','signal_carrier')
# Final gain normalized by a single integrated EBU trim per pressing, not layer-wise.
# 0 dB/.63 pairs have a worst-case equal-power bound of .891 fs; real alignment is measured separately.
PROGRAM_PEAK = .63
# Kick note, pitch sweep, length, harmonic drive, color/decay, hat band, snare tone, tom tuning,
# bass waveform, bass/perc/lead weight, phrase color.
KITS = {
 'silk':    (52,155,.280,1.10,13,4850,175,168,'round',.8,.47,.73,.11),
 'velvet':  (55,149,.235,1.15,15,4440,205,186,'round',.77,.57,.67,.085),
 'electro': (46,209,.355,1.50,10,5100,185,246,'808',.89,.71,.66,.032),
 'tunnel':  (48,178,.345,1.48,12,3500,180,254,'dub',.83,.56,.67,.25),
 'slam':    (48,238,.385,2.52,10,5140,220,224,'grit',.90,.57,.58,.035),
 'torsion': (55,219,.308,1.78,13,4370,235,292,'fm',.72,.72,.52,.06),
 'hazard':  (51,229,.330,1.92,12,4040,225,172,'body',.84,.64,.65,.056),
 'stride':  (51,205,.312,1.72,13,5600,202,245,'grit',.77,.69,.59,.049),
 'glass':   (57,174,.280,1.30,15,5900,233,310,'dub',.81,.55,.72,.12),
 'shuffle': (46,193,.335,1.48,11,4900,188,198,'808',.87,.69,.65,.08),
 'dawn':    (52,152,.260,1.12,13,3620,164,215,'round',.78,.52,.74,.15),
 'blast':   (50,252,.406,2.60,10,5200,254,232,'grit',.90,.62,.64,.035),
 'valve':   (53,211,.295,1.75,13,4750,195,308,'fm',.79,.65,.74,.078),
 'rail':    (44,168,.405,1.72,11,3730,204,196,'body',.88,.62,.57,.047),
}
# The space is part of the arrangement: narrower mono pressings provide mix contrast
# after the wider club/environment pieces. Mono-centre is levels-matched without width expansion.
VOICES = {
 # synth, harmonic offsets, octave, attack, decay, space (0 = mono), early delay(s)
 'velour':  ('ensemble',(0,2,4,6),4,.035,3.8,.80,.055),
 'tines':   ('epiano',(0,2,4,8),4,.007,7.4,.70,.034),
 'grid':    ('pulse',(0,),3,.005,9.3,.00,.059),
 'pin':     ('metal',(0,),5,.003,8.4,.46,.046),
 'dub':     ('pressure',(0,2,4,6),3,.011,7.8,.82,.078),
 'ribbon':  ('ensemble',(0,4,8),4,.052,3.2,.62,.065),
 'reed':    ('comb',(0,),4,.005,6.6,.00,.044),
 'strike':  ('metal',(0,),4,.002,12.2,.25,.033),
 'beacon':  ('radio',(0,4),5,.006,5.6,.22,.11),
 'furnace': ('crush',(0,),4,.005,10.5,.00,.035),
 'coil':    ('acid',(0,),4,.003,7.1,.00,.031),
 'plate':   ('metal',(0,4),4,.003,8.1,.38,.062),
 'choir':   ('formant',(0,4,7),4,.071,3.9,.76,.059),
 'keys':    ('epiano',(0,2,5,8),3,.008,6.9,.62,.054),
 'brass':   ('nasal',(0,4),3,.008,8.2,.00,.033),
 'subway':  ('pulse',(0,7),3,.005,5.4,.00,.062),
 'pylon':   ('acid',(0,4),4,.006,5.0,.38,.075),
 'wire':    ('crush',(0,7),4,.005,15.1,.00,.046),
 'air':     ('grain',(0,4,9),4,.024,5.2,.85,.058),
 'ray':     ('ensemble',(0,4,7),4,.009,5.4,.49,.073),
 'splinters':('grain',(0,),5,.004,9.0,.64,.044),
 'chords':  ('pressure',(0,2,5,8),4,.012,6.5,.74,.075),
 'floor':   ('nasal',(0,),3,.005,8.6,.00,.05),
 'tape':    ('epiano',(0,4),3,.014,5.8,.16,.09),
 'string':  ('formant',(0,4,7,11),4,.024,4.7,.74,.067),
 'radar':   ('radio',(0,),4,.004,7.1,.21,.084),
 'hiss':    ('grain',(0,),4,.019,7.1,.48,.085),
}
# Kick, bass, percussion, main, answer. A bar still has a useful rhythm reference on soloed PERC.
SECTIONS = {
 'O': (.93,.82,.77,.75,.30), 'G': (1,1,1,1,.54), 'S': (.81,.57,.79,.64,.25),
 'R': (1.04,1.04,1,.96,.78), 'A': (.95,.93,.91,.86,.89), 'F': (.92,.72,1.02,.72,.70),
 'T': (.77,.56,.98,.90,.60), 'H': (1.04,1.01,1.05,1.04,.67), 'E': (.90,.86,.84,.72,.83),
 'X': (.60,.36,.95,.58,.38), 'D': (1.02,1.06,1.06,1.08,.94), 'Z': (.76,.43,.98,.67,.51),
}
# Triplet/fill percussion is placed by arrangement, never random pattern generation.
HIT_ROLE = {'h':('closed',.40),'H':('closed',.70),'o':('open',.42),'O':('open',.70),
            'c':('clap',.69),'C':('clap',.92),'g':('ghost',.32),'G':('ghost',.52),
            'r':('rim',.42),'R':('rim',.68),'m':('tom',.48),'M':('tom',.76),
            's':('shaker',.54),'S':('shaker',.80),'b':('ride',.55),'B':('ride',.76)}
def t(sec): return np.arange(max(2,round(sec*RATE)),dtype=np.float64)/RATE
def fade(tm, atk, decay, release=.008):
    return np.minimum(tm/atk,1)*np.exp(-decay*tm)*np.clip((tm[-1]-tm)/release,0,1)
def band(samples, lp=None, hp=None, order=2):
    if lp and hp: mode,val='bandpass',(hp,lp)
    elif lp: mode,val='lowpass',lp
    else: mode,val='highpass',hp
    return sosfilt(butter(order,val,btype=mode,fs=RATE,output='sos'),samples)
def hz(degree, octave):
    return (27.5*2**(octave-1))*2**(MINOR[degree%7]/12 + degree//7)
def peak(x): return float(np.max(np.abs(x)))
def norm(x,gain): return gain*x/max(.00001,peak(x))
def rms(x): return float(np.sqrt(np.mean(np.square(x))))
def pcm(x): return np.rint(np.clip(x,-1,1)*32767).astype('<i2')
def cyc(target,i,x):
    i=round(i)%N; head=min(len(x),N-i); target[i:i+head]+=x[:head]
    if head<len(x): target[:len(x)-head]+=x[head:]
def add_wav(path,x):
    path.parent.mkdir(parents=True,exist_ok=True)
    with wave.open(str(path),'wb') as w:
        w.setparams((1 if x.ndim==1 else x.shape[1], 2, RATE,len(x),'NONE','not compressed'))
        w.writeframes(pcm(x).tobytes())
def read_wav(path):
    with wave.open(str(path)) as w:
        return np.frombuffer(w.readframes(w.getnframes()),'<i2').astype('float32').reshape(-1,w.getnchannels())/32768
def stereo(x):return np.broadcast_to(x[:,None] if x.ndim==1 else x,(len(x),2))

def parse(s:Pressing):
    if len(s.roots)!=8 or len(s.motifs)!=8 or len(s.arc)!=8:
        raise ValueError(f'{s.id}: eight explicit roots, motif order and arrangement stages are required')
    source=s.instruments.split('/')
    if len(source)!=2:
        raise ValueError(f'{s.id}: give the main and answer voice')
    kick=[[STEPS.index(i) for i in bar] for bar in s.kick.split('|')]
    hats=[]
    for bar in s.perc.split('|'):
        bar=''.join(bar.split())
        if (len(bar)%2): raise ValueError('uneven PERC ' + s.id + ' ' + bar)
        hats.append([(STEPS.index(bar[i]),bar[i+1]) for i in range(0,len(bar),2)])
    def pitch(pattern):
        result=[]
        for bar in pattern.split('|'):
            result.append([(STEPS.index(slot),NOTES.index(p),int(d,16)) for slot,p,d in bar.split()])
        return result
    bass=pitch(s.bass);lead=pitch(s.lead)
    if any(len(part)!=2 or not all(part) for part in (kick,hats,bass,lead)):
        raise ValueError(f'{s.id}: write two populated bars of all four parts')
    for hat in hats:
        for _,v in hat:
            if v not in HIT_ROLE: raise ValueError(s.id+' unknown drum: '+v)
    if not all(c in 'AB' for c in s.motifs) or not all(c in SECTIONS for c in s.arc) or not all(c in 'abcdefg' for c in s.roots):
        raise ValueError(s.id+' invalid motif, section or root')
    return kick, hats, bass, lead, source

def thump(kit):
    fundamental,bend,dur,drive,decay,*_=kit;tm=t(dur)
    p=TAU*(fundamental*tm+bend*.018*(1-np.exp(-tm/.018))+340*.0027*(1-np.exp(-tm/.0027)))
    y=np.sin(p)+.20*np.sin(2*p)*np.exp(-19*tm)+.07*np.sin(3*p)*np.exp(-30*tm)
    y+=.19*np.sin(TAU*2800*tm)*np.exp(-237*tm)
    return norm(np.tanh(y*drive)*fade(tm,.001,decay,.018),1)

def drum(kit,name,sign,rng):
    _,_,_,drive,_,hatf,snare,tom,*_=kit
    if name in ('closed','open','shaker','ride'):
        tm=t({'closed':.084,'open':.249,'shaker':.109,'ride':.225}[name])
        detune = 1+sign*.012; offset=hatf/4750
        metal=sum(np.sin(TAU*tm*f*offset*detune)/6 for f in (2351,3019,4091,5333,7561,9497))
        noise=band(rng.standard_normal(len(tm)),lp=15200,hp=hatf*(.81 if name=='ride' else 1))
        if name=='ride':
            raw=.38*noise+.72*metal+.13*np.sin(TAU*tm*hatf*1.14)*np.exp(-20*tm)
        elif name=='shaker':
            raw=.71*noise+.21*metal
        else:raw=.43*noise+.78*metal
        atk=.006 if name=='shaker' else .0012
        return norm(raw*fade(tm,atk,{'closed':70,'open':20,'shaker':36,'ride':15}[name]),1)
    if name in ('clap','ghost'):
        tm=t(.25 if name=='clap' else .102)
        pat=sum((tm>d)*np.exp(-310*np.maximum(0,tm-d)) for d in (0,.009,.019))
        noise=band(rng.standard_normal(len(tm)),lp=6900+(hatf-4500)*.43,hp=700+snare*1.8)
        phase=TAU*(snare*tm+165*.0031*(1-np.exp(-tm/.0031)))
        raw=(.21+.84*pat)*noise+.41*np.sin(phase)*np.exp(-27*tm)
        return norm(raw*fade(tm,.0013,23 if name=='clap' else 36),1)
    if name=='rim':
        tm=t(.108);f=tom*(2.45+sign*.04)
        raw=np.sin(TAU*tm*f)+.44*np.sin(TAU*tm*f*1.43)+.13*band(rng.standard_normal(len(tm)),lp=6100,hp=1170)
        return norm(raw*fade(tm,.0017,53),1)
    tm=t(.18);f=tom*(1+sign*.04)
    phase=TAU*(f*tm+f*.23*.030*(1-np.exp(-tm/.030)))
    return norm((np.sin(phase)+.39*np.sin(2.07*phase))*fade(tm,.0023,24),1)

def subvoice(kit,degree,duration,accent,phase_code):
    flavor=kit[8]; rate={'round':5.2,'808':3.3,'dub':4.7,'grit':5.7,'fm':6.2,'body':5.6}[flavor]
    tm=t(duration*.125+.038)
    f=hz(degree,2)
    if f>115: f*=.5
    slide=(.27 if accent>.83 and flavor in ('808','fm','body') else .035)
    p=TAU*(f*tm+f*slide*.021*(1-np.exp(-tm/.021)))
    if flavor=='round': y=np.sin(p)+.25*np.sin(2*p)*np.exp(-9*tm)+.12*np.sin(3*p)
    elif flavor=='808': y=np.sin(p)+.37*np.sin(2*p)*np.exp(-12*tm)+.19*np.sin(3*p)*np.exp(-22*tm)
    elif flavor=='dub': y=np.sin(p)+.23*np.sin(3*p)*np.exp(-9*tm)+.12*np.sin(5*p)
    elif flavor=='grit': y=sum(np.sin(i*p)/i*np.exp(-tm*i*3.1) for i in range(1,8))
    elif flavor=='fm': y=np.sin(p+.54*np.exp(-tm*8)*np.sin(p*2.0))+.23*np.sin(2*p)
    else:y=np.sin(p)+.46*np.sin(2*p)*np.exp(-10*tm)+.32*np.sin(p*3)*np.exp(-16*tm)
    return np.tanh(y*(1.15+kit[3]*.27))*fade(tm,.005,rate,.011)

def voice(spec,degree,duration,accent,step,bar):
    synth,chord,octave,attack,decay,width,room=spec
    base=.125*duration; tail=.18 if synth in ('ensemble','formant','pressure') else .088
    tm=t(base+tail); y=np.zeros((len(tm),2)); brightness=.80+.29*accent+.1*np.sin((bar+step/6)*1.62)
    for j,d in enumerate(chord):
        f=hz(degree+d,octave)
        if f>1750: f*=.5
        for side in range(2 if width>0 else 1):
            shift=.0014*width*(1 if side else -1)*(1 if j%2==0 else -.88)
            p=TAU*f*tm*(1+shift)
            if synth=='ensemble':
                u=np.sin(p+.30*np.sin(2*p))+.31*np.sin(p*1.004+np.pi*j*.13)+.18*np.sin(3*p)*np.exp(-tm*2.5)
            elif synth=='epiano':
                u=np.sin(p+(1.46 if j==0 else .78)*np.exp(-tm*(6.4+j))*np.sin(2*p))+.25*np.sin(2*p)*np.exp(-tm*7)
            elif synth=='pulse':
                u=sum(np.sin(k*p)/k*np.exp(-tm*(k-1)*2.1) for k in (1,3,5,7))+.13*np.sin(2*p)
            elif synth=='metal':
                u=np.sin(p+2.35*brightness*np.exp(-tm*12)*np.sin((1.5+j*.5)*p))+.19*np.sin(p*3.03)*np.exp(-tm*10.2)
            elif synth=='pressure':
                u=np.sin(p)+.23*np.sin(2*p)*np.exp(-tm*7)+.17*np.sin(3*p)*np.exp(-tm*6)
            elif synth=='comb':
                u=np.sin(p+1.6*brightness*np.exp(-tm*6)*np.sin(p*2))+.36*np.sin(2*p)+.14*np.sin(5*p)*np.exp(-tm*3)
            elif synth=='radio':
                slow=TAU*f*.009*.10*(1-np.exp(-tm/.1))
                u=(.75+.25*np.sin(tm*TAU*(11+bar%3*3)))*np.sin(p+slow+2.1*np.sin(p*3)*np.exp(-tm*10))
            elif synth=='crush':
                u=np.tanh(2.3*np.sin(p+(1.8+.35*brightness)*np.exp(-tm*16)*np.sin(1.5*p)))+.28*np.sin(2*p)
            elif synth=='acid':
                # Time-varying harmonic envelope approximates a sliding resonant lowpass with no self-oscillating peaks.
                cf=(1.1+7.7*brightness*np.exp(-tm*(3.3+bar%4*.55)))
                u=sum((.8+.80*np.exp(-((k-cf)*.55)**2))*np.sin(k*p)/k*np.exp(-k/cf) for k in range(1,15))
            elif synth=='formant':
                u=sum(np.sin(k*p)*(.69*np.exp(-((k*f-(650+95*np.sin(7*tm)))/360)**2)+.32*np.exp(-((k*f-1530)/420)**2))/np.sqrt(k)
                      for k in range(1,10))
            elif synth=='nasal':
                u=sum(np.sin(k*p+(k%2)*.07)*np.exp(-tm*k*1.53)/(k**.74) for k in range(1,9))+.16*np.sin(2*p)
            else:
                u=np.sin(p+.60*np.sin(p*3+tm*7))*((.58+.42*np.cos(TAU*tm*(31+3*(bar%3)))))+.15*np.sin(4*p)*np.exp(-tm*3)
            y[:,side]+=u/(1+j*.41)
    if width>0:
        mid=(y[:,0]+y[:,1])*.5
        y=np.stack((y[:,0]*width+mid*(1-width),y[:,1]*width+mid*(1-width)),axis=1)
    else:y[:,1]=y[:,0]
    env=fade(tm,attack,decay/max(1,np.sqrt(duration*.50)),.036 if attack>.015 else .016)
    return y*env[:,None]/np.sqrt(len(chord))

def loudness(samples):
    q=subprocess.run(['ffmpeg','-hide_banner','-nostats','-f','f32le','-ar',str(RATE),'-ac','2','-i','-',
        '-af','ebur128=peak=true','-f','null','-'],input=np.asarray(stereo(samples),dtype='<f4').tobytes(),capture_output=True,check=True)
    summary=q.stderr.decode().split('Summary:')[-1]
    result=re.search(r'I:\s+(-?[.\d]+) LUFS',summary)
    tp=re.search(r'Peak:\s+(-?[.\d]+) dBFS',summary)
    if not result or not tp: raise RuntimeError('No valid EBU reading')
    return float(result[1]),float(tp[1])

def energy_for(id):
    library=(ROOT/'DJ/Assets/_Game/Core/Audio/TrackLibrary.cs').read_text()
    m=re.search(r'Record\("track_'+re.escape(id)+r'", "[^"]+", "[^"]+", (\d+),',library)
    return int(m[1]) if m else 6

def render(s:Pressing):
    ks,ps,bs,ms,instruments=parse(s)
    lead_patch, answer_patch=[VOICES[n] for n in instruments]
    k=KITS[s.kit]; rng=np.random.default_rng(int(hashlib.sha256(s.id.encode()).hexdigest()[:10],16))
    drums={(name,i):drum(k,name,i-1,rng) for name in sorted({p[0] for p in HIT_ROLE.values()}) for i in range(3)}
    kick, low, sub, perc, music, duck = thump(k), np.zeros(N), np.zeros(N), np.zeros(N), np.zeros((N,2)),np.ones(N)
    for bar,(root,motif,scene) in enumerate(zip(s.roots,s.motifs,s.arc)):
        octave=NOTES.index(root); m='AB'.index(motif)
        kg,bg,pg,mg,ag=SECTIONS[scene]
        def slot(step, swing=1.0):return bar*BAR+(step+(int(step)%2)*s.swing*swing)*GRID
        def put(step,kickish,voice_gain):
            name,velocity=HIT_ROLE[kickish]
            jitter=0 if name in ('clap','tom') else int(rng.integers(-48,49))
            cyc(perc,slot(step,.90)+jitter,drums[name,(int(step)+bar)%3]*velocity*voice_gain)
        for step in ks[m]:
            if scene in ('T','X','Z') and step>= (8 if scene!='X' else 4): continue
            if scene=='S' and step==12 and bar%2: continue
            n=round(slot(step,.47)); hit=(.99 if step%4==0 else .74+.07*(step%2))
            cyc(low,n,kick*(kg*hit))
            dt=t(.155);ix=(n+np.arange(len(dt)))%N
            duck[ix]=np.minimum(duck[ix],.36+.64*(1-np.exp(-dt/(.034+.008*k[12]))))
        for step,d,dur in bs[m]:
            if scene in ('T','X','Z') and step>= (10 if scene=='T' else 6): continue
            root_note=d + (octave if octave<5 else octave-7)
            accent=(.96 if step%2==0 else .76)
            cyc(sub,slot(step,.81),subvoice(k,root_note,dur,accent,bar) * bg * k[9]*accent)
        for step,hit in ps[m]:
            gain=pg*(.84+.13*np.sin((step+bar*2)*.61)+.06*(m+1))
            if scene=='X': gain*=.71 if step<8 else .94
            put(step,hit,gain)
        if scene in ('T','F','X','Z'):
            fill=(('g','r','R'),('r','m','g'),('h','H','G'),('M','g','M'))[(int(s.swing*100)+bar)%4]
            for ii,(step,h) in enumerate(zip((12,13.33,14.666) if scene in ('T','Z') else (13.5,14.5,15.5),fill)):
                put(step,h,.41+.14*ii)
        for j,(step,d,dur) in enumerate(ms[m]):
            if scene=='X' and step>=9: continue
            if scene in ('T','Z') and step>=12: continue
            answer=j==len(ms[m])-1
            patch=answer_patch if answer and (m==1 or scene in ('A','R','D','E')) else lead_patch
            # Diatonic transposition within A natural minor; voicing and inversion are part of the patch.
            y=voice(patch,d+octave,dur,.61+.24*(j==0),step,bar)
            width=patch[5]; pan=.50 if width==0 else .5+(.12 if (j+bar)%2 else -.12)*width
            y*=np.sqrt(2)*np.array([np.cos(pan*np.pi/2),np.sin(pan*np.pi/2)])
            at=slot(step,1.12); amp=mg*(.84 if not answer else .76+ag*.29)
            cyc(music,at,y*amp)
            # Original two reflections + a darker, tempo-synced return. Odd-side returns are echoed opposite,
            # never stereo by phase inversion. Delay is sent from MUSIC only; LOW kill stays audible.
            if width>0:
                damp=np.stack([band(y[:,i],lp=4350-510*k[12],hp=160) for i in range(2)],axis=1)
                cyc(music,at+round(patch[6]*RATE),damp[:,::-1]*amp*(.16+.17*width))
                cyc(music,at+.375*RATE,damp[:,::-1]*amp*(.16+k[12]+.13*(answer and scene!='X')))
                if k[12]>=.10:
                    cyc(music,at+.75*RATE,damp*amp*(.14+k[12]*.48))
            elif answer and scene in ('A','R','D','E'):
                cyc(music,at+.25*RATE,y*amp*.21)
            if j==0 and scene in ('A','R','D','E') and ag>.72:
                add=voice(answer_patch,d+octave+4,min(2,dur),.67,step,bar)
                cyc(music,at+GRID*(1 if m==0 else 1.5),add*ag*.38)
        if scene in ('T','X','Z'):
            end=(bar+1)*BAR; count=int(.082*RATE); end_fade=np.linspace(1,.18,count)
            low[end-count:end]*=end_fade
            sub[end-count:end]*=end_fade
            music[end-count:end]*=end_fade[:,None]

    # Different shaping (not the same preset applied to a full mix); all low-frequency weight is isolated to LOW.
    low=band(low+sub*duck,lp=1250,hp=26,order=2)
    low=norm(np.tanh(low*(1.18+(k[3]-.95)*.21)),.48)
    perc=norm(np.tanh(band(perc,lp=15600,hp=156,order=2)*1.38), k[10]*.26)
    music=np.stack([band(music[:,i],lp=11800,hp=133,order=2) for i in (0,1)],axis=1)
    music=norm(np.tanh(music*1.04), k[11]*.45)
    # Gentle loop splice, exactly 768000 grid samples, with the echoes already rolled into the loop.
    bar_window=np.ones(BAR)
    # Any beat-quantized 1/2/4-bar slice is also a valid click-free repeat.
    bar_window[:68]=np.linspace(0,1,68)
    bar_window[-260:]=np.linspace(1,0,260)
    window=np.tile(bar_window,8)
    low*=window; perc*=window; music*=window[:,None]
    y=(low+perc)[:,None]+music
    initial_lufs,_=loudness(y)
    target=round(-20.5+np.clip((energy_for(s.id)-6)*.19,-.65,.65),1)
    gain=min(10**((target-initial_lufs)/20),PROGRAM_PEAK/peak(y))
    low*=gain;perc*=gain;music*=gain
    side=rms(music[:,0]-music[:,1])
    # Sparse answers can be narrower than the character of their patch; don't allocate
    # a duplicate L/R bed when the score has no practical stereo content.
    mono=all(VOICES[name][5]==0 for name in instruments) or side < max(.002,.052*rms(music))
    if mono:
        music=np.mean(music,axis=1)
    mix=(low+perc)[:,None]+stereo(music)
    final_lufs, true_pk=loudness(mix)
    if abs(final_lufs-target)>1.0: raise ValueError(f'{s.id}: target {target} LUFS, achieved {final_lufs}; peaks need arranging')
    if not mono and rms(music[:,0]-music[:,1])<.0019:
        raise ValueError(f'{s.id}: stereo part lacks actual stereo')
    if peak(mix)>.631 or min(rms(low),rms(perc),rms(music))<.003:
        raise ValueError(f'{s.id}: clip or unplayable stem')
    return {"low":low,"perc":perc,"music":music},mix,{
        'lufs_i':final_lufs,'true_peak_dbtp':true_pk,'peak':round(peak(mix),5),'target_lufs_i':target,
        'stereo_music':not mono,'stem_rms':{role:round(rms(x),5) for role,x in [('low',low),('perc',perc),('music',music)]}}

def save(s:Pressing,out:Path,canonical):
    stems,master,report=render(s); tracked=[]
    for role,signal in stems.items():
        p=out/(s.id+'_'+role+'.wav');add_wav(p,signal);tracked.append(p)
        if canonical:
            meta=p.with_suffix('.wav.meta')
            xml=meta.read_text().replace('forceToMono: 1','forceToMono: 0').replace('normalize: 1','normalize: 0')
            if xml!=meta.read_text(): meta.write_text(xml)
    if canonical:
        path=MIXES/(s.id+'.wav')
        if path.exists():
            add_wav(path,master)
            tracked.append(path)
            editor_name=s.id.replace('_',' ').title()+'.wav'
            for folder in ('Club','Rewards'):
                target=EDITOR/folder/editor_name
                if target.exists():
                    target.write_bytes(path.read_bytes());tracked.append(target)
    report['sha256']={(str(p.relative_to(ROOT)) if canonical else p.name):hashlib.sha256(p.read_bytes()).hexdigest() for p in tracked}
    return report

def main():
    parser=argparse.ArgumentParser(description=__doc__); parser.add_argument('--batch',type=int,choices=range(1,5));parser.add_argument('--only',nargs='+')
    parser.add_argument('--out',type=Path);parser.add_argument('--workers',type=int,default=3);parser.add_argument('--check-scores',action='store_true')
    args=parser.parse_args(); scores=list(chain.from_iterable(BATCHES.values()))
    if args.check_scores:
        for s in scores:
            try: parse(s)
            except Exception as e: raise RuntimeError(s.id) from e
        ids=[s.id for s in scores]
        if len(set(ids))!=len(ids) or set(ids)&set(ANCHORS): raise ValueError('duplicate scores')
        print(f'{len(ids)} valid scores across {len(BATCHES)} batches')
        return
    if args.batch: scores=list(BATCHES[args.batch])
    if args.only:
        ids=set(args.only); scores=[s for s in scores if s.id in ids]
        if {s.id for s in scores}!=ids: raise ValueError('unknown pressing')
    out=args.out or ASSET; dest=Path(__file__).resolve().parent
    with ThreadPoolExecutor(max_workers=args.workers) as pool:
        reports={}
        for s,result in zip(scores,pool.map(lambda score:save(score,out,args.out is None),scores)):
            reports[s.id]=result
            print(f"{s.id}: {result['lufs_i']} LUFS, {result['true_peak_dbtp']} dBTP, {'stereo' if result['stereo_music'] else 'mono'}",flush=True)
    if args.batch and not args.only and args.out is None:
        (dest/('batch-'+str(args.batch)+'.json')).write_text(json.dumps(reports,indent=2,sort_keys=True)+'\n')

if __name__=='__main__':main()
