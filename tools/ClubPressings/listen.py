"""Build source auditions. These are authored transitions, not a Unity/player capture."""
from pathlib import Path
from itertools import chain
import argparse
import subprocess
import numpy as np
from render import ANCHORS, ASSET, ROOT, RATE, BAR, loudness, peak, pcm, read_wav, stereo
from pressings import BATCHES

HIGHLIGHTS=(
    ('neon_pulse',2),('afterhours',4),('warehouse_line',1),('press_line',4),
    ('signal_breach',4),('dusk_pad',4),('strobe_grid',4),('pier_roll',4),
    ('throne_hum',4),('prism_pane',4),('favor_bass',4),('sky_cable',4),
    ('festival_grid',4),('festival_anthem',4),
)
DIR=Path(__file__).resolve().parent
PRESSURES={
 'neon_pulse':('Broken electro / glass call and high answering bells',
               'Skippy sub and a gap in the middle to pick up the second deck.'),
 'bass_reactor':('Industrial techno / four-on-the-floor pressure and sliding bass',
                 'Staggered 16ths beneath a short resonant upper line.'),
 'warehouse_line':('Dub techno / swung stabs and metallic ambience',
                   'Muted minor ninths, dotted echoes and little holes for the low notes.'),
 'signal_carrier':('Bleep electro / half-time kicks under a radio reply',
                   'Call-and-response narrowband FM followed by an isolated returning answer.'),
}

def catalogue():
    import re
    lib=(ROOT/'DJ/Assets/_Game/Core/Audio/TrackLibrary.cs').read_text()
    pairs=re.findall(r'Record\("track_([a-z0-9_]+)", "([^"]+)"',lib)
    return dict(pairs)

def source(id,start,bars):
    i=start*BAR;j=(start+bars)*BAR
    lo=read_wav(ASSET/(id+'_low.wav'))[i:j]
    pc=read_wav(ASSET/(id+'_perc.wav'))[i:j]
    mu=stereo(read_wav(ASSET/(id+'_music.wav'))[i:j])
    return lo,pc+mu

def set_reel(plan,bars,overlap):
    n=overlap*BAR
    length=len(plan)*(bars-overlap)*BAR+n
    samples=np.zeros((length,2),dtype=np.float32)
    shape=np.linspace(0,1,n,dtype=np.float32)[:,None]
    inc=np.sin(shape*np.pi/2); out=np.cos(shape*np.pi/2)
    # The outgoing deck's LOW is removed across the middle just before introducing
    # the next low channel. Above it the two sets of full-res PERC/MUSIC remain audible.
    low_in=np.clip((shape-.48)/.25,0,1)
    low_out=1-np.clip((shape-.24)/.25,0,1)
    for k,(id,start) in enumerate(plan):
        lo,upper=source(id,start,bars)
        a=k*(bars-overlap)*BAR
        direct=(lo+upper).copy()
        if k:
            direct[:n]=inc*(upper[:n]+lo[:n]*low_in)
        if k+1<len(plan):
            direct[-n:]=out*(upper[-n:]+lo[-n:]*low_out)
        samples[a:a+len(direct)]+=direct
    samples[:960]*=np.linspace(0,1,960)[:,None]
    samples[-7200:]*=np.linspace(1,0,7200)[:,None]
    i,_=loudness(samples)
    return samples*min(.92/peak(samples),10**((-16.7-i)/20))
def export(samples,path,bits):
    path.parent.mkdir(parents=True,exist_ok=True)
    subprocess.run(['ffmpeg','-v','error','-y','-f','s16le','-ar',str(RATE),'-ac','2','-i','pipe:0',
        '-map_metadata','-1','-fflags','+bitexact','-flags:a','+bitexact','-c:a','libmp3lame','-b:a',bits,'-id3v2_version','0',str(path)],
        input=pcm(samples).tobytes(),check=True)
def stamp(sec):return f'{sec//60:02}:{sec%60:02}'
def make_notes(lib,short,whole):
    descriptions={s.id:(s.direction,s.treatment) for s in chain.from_iterable(BATCHES.values())}|PRESSURES
    marks={id:stamp(k*4) for k,(id,_) in enumerate(whole)}
    out=['# DECK//ROGUE — колода из 60 пластинок','',
         'Это авторские монтажи из игровых WAV-стемов, не запись прохождения и не настоящий DJ-сет московского клуба.',
         'Переключения рассчитаны на сетке 120 BPM. На переходе слышны обе перкуссии и оба верхних слоя, но низ передаётся по очереди.',
         'Громкость увеличена на весь файл только для прослушивания; в игре уровни не меняются.', '',
         '## [Короткий сет по 12 залам и наградам](Moscow-Rave-Short-Set.mp3)','',
         'Время до начала перехода: ' + ' · '.join(stamp(i*6)+' '+lib[id] for i,(id,_) in enumerate(short)), '',
         '## [Все 60 — непрерывный сэмплер](Moscow-Rave-All-60.mp3)','',
         'Старт перехода в новую пластинку:','',
         '| Время | Пластинка | Что искать в звуке |','| --- | --- | --- |']
    out += [f"| {marks[id]} | **{name}** | {descriptions[id][0]}. {descriptions[id][1]} |" for id,name in lib.items()]
    return '\n'.join(out)+'\n'
def main():
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--out',type=Path,default=DIR);args=parser.parse_args()
    lib=catalogue();owned=set(PRESSURES)|{s.id for s in chain.from_iterable(BATCHES.values())}
    if set(lib)!=owned or len(lib)!=60 or set(PRESSURES)!=set(ANCHORS):raise ValueError('catalogue and score coverage diverged')
    whole=tuple((id,(2,4,0,4,1)[i%5]) for i,id in enumerate(lib))
    assert len(whole)==60
    highlights=set_reel(HIGHLIGHTS,4,1); all_sixty=set_reel(whole,3,1)
    export(highlights,args.out/'Moscow-Rave-Short-Set.mp3','160k')
    export(all_sixty,args.out/'Moscow-Rave-All-60.mp3','112k')
    (args.out/'LISTEN.md').write_text(make_notes(lib,HIGHLIGHTS,whole))
    print(f'Short: {len(highlights)/RATE:.0f} seconds, {len(HIGHLIGHTS)} tracks; full: {len(all_sixty)/RATE:.0f} seconds, {len(whole)} tracks')
if __name__=='__main__':main()
