"""Render the legacy bank only. Usage: python press_audio.py OUTPUT_DIR (numpy, scipy, ffmpeg)."""
from pathlib import Path
import sys
import subprocess
import os
import numpy as np
from scipy.signal import butter, sosfilt
from scipy.io.wavfile import write

out = Path(sys.argv[1])
out.mkdir(parents=True, exist_ok=True)
rng = np.random.default_rng(461216)
rate = 24000


def time(seconds):
    return np.arange(round(seconds*rate))/rate


def filter_band(x, lo, hi):
    return sosfilt(butter(3, (lo, hi), btype='bandpass', fs=rate, output='sos'), x)


def grit(t, lo, hi):
    y = filter_band(rng.normal(size=len(t)), lo, hi)
    return y / max(.001, y.std())


def place(buf, at, clip, volume=1):
    i = round(at*rate)
    if i < len(buf):
        section = buf[i:i+len(clip)]
        section += volume * clip[:len(section)]


def save(name, y, level=.137):
    y = filter_band(y, 38, 9800)
    y = np.tanh(y * (level / max(.0001, y.std())))
    y[:48] *= np.linspace(0, 1, 48)
    y[-300:] *= np.linspace(1, 0, 300)
    write(out/((name if name.startswith('Ink') else 'g1_'+name)+'.wav'), rate, np.int16(y*29200))


def blow(size, length, dirt=.35):
    t = time(length)
    # Body resonance, brittle contact and trailing room.
    body = np.sin(2*np.pi*size*(t+.012*(1-np.exp(-118*t))))
    body += .54*grit(t, 65, 360) + .21*grit(t, 400, 1260)
    y = body*np.exp(-6*t/length)
    y += dirt*grit(t, 810, 7700)*np.exp(-48*t/length)
    y += .18*grit(t, 150, 1950)*np.exp(-4*t/length)
    return y


def air(length, lo, hi, rise=.16):
    t = time(length)
    v = np.minimum(t/(length*rise), (length-t)/(length*(1-rise)))
    return (grit(t, lo, hi)+.24*grit(t, hi, min(10500, hi*2))) * v**1.5


def clink(hz, seconds):
    t = time(seconds)
    return sum(np.sin(t*2*np.pi*hz*f)*np.exp(-(5+i)*t/seconds)/(1+i*.7)
               for i, f in enumerate((1,1.52,2.31,2.92,3.98)))


for name, hz, span, rasp in [
    ('mosin',75,.56,1.35),('obrez',57,.46,1.14),('pistol',137,.32,1.62),
    ('InkBoom',49,1.22,.71),('InkCrack',86,.56,1.7),('brute_slam',58,.51,.5),
    ('boss_oil',72,.48,.48),('crunch',95,.35,1.2),('foe_down',72,.44,.55),
    ('foe_hit',125,.22,.85),('player_down',55,.66,.42),('player_hit',88,.31,.7),
    ('roof_knock',130,.42,.29),('plate_hit',155,.39,.45),('stamp',179,.26,.56),
    ('land',101,.26,.23),('seed',266,.105,1.27),('run',127,.145,.49),('walk',103,.165,.31)
]:
    y = blow(hz, span, rasp)
    if name in ('mosin','obrez','pistol','InkBoom','InkCrack'):
        y += air(span,110,2200,.034)*.36
        for d in (.024,.067,.117):
            place(y,d,y.copy(),.23)
    if name in ('roof_knock','plate_hit','stamp','seed'):
        y += .54*clink(hz*4.8,span)
    for k in range(9):
        place(y, rng.uniform(.006,span*.48), blow(240,.031,.61),rng.uniform(.06,.19))
    save(name,y,.098 if name in ('walk','run') else .157)


for name, length, lo, hi, rise in [
    ('jump',.24,620,2420,.22),('dash',.27,144,1770,.38),('slide',.43,300,4100,.15),
    ('courier_dash',.32,710,2770,.43),('spore',.41,204,1200,.27),('gust',.58,148,1930,.41),
    ('fog',2.6,545,4790,.089),('roof_wind',2.5,72,626,.59),('breath',.77,450,2250,.34),
    ('roof_whistle',.88,820,1280,.38),('strange',1.51,88,309,.67),('boss_growl',.67,59,355,.28)
]:
    y=air(length,lo,hi,rise)
    if name in ('boss_growl','strange','breath','spore'):
        y *= .72+.27*np.sin(2*np.pi*time(length)*31)
    if name=='gust':
        place(y,.236,blow(102,.32,.71),2.1)
    if name=='jump':
        place(y,.008,blow(122,.14,.42),1.4)
    if name=='roof_whistle':
        y+=.4*air(length,1500,1590,.57)
    save(name,y,.126)


for name, length, count in [('steps',2.93,29),('wheel',.64,6),('water',.48,24),
                            ('ticket',.37,4),('coin',.34,3),('pulse',.56,2)]:
    y=time(length)*0
    for i in range(count):
        at=i*length*.72/count
        if name=='water':
            at=rng.uniform(0,.307)
            place(y,at,.7*air(.07,730,3400)+clink(rng.uniform(412,1560),.07))
        elif name=='ticket':
            place(y,at,air(.12,1400,7800),.42 if i%2 else 1)
        elif name=='coin':
            place(y,at,clink((1951,2470,1648)[i],.18)+blow(250,.18),.76**i)
        else:
            place(y,at,blow(61 if name=='pulse' else rng.uniform(106,191),.21,.12),.76 if i%2 else 1)
            if name=='wheel':
                place(y,at,clink(431+i*3,.13),.24)
    save(name,y,.13)


# Picked low strings with inharmonic partials through a saturated, band-limited cabinet.
def chord(hz,span,mute):
    t=time(span)
    y=np.zeros_like(t)
    for factor in (1,1.498,2.006):
        f=hz*factor*rng.uniform(.997,1.003)
        for k in range(1,15):
            phase=2*np.pi*f*k*(1+.00006*k*k)*(t+.00067*(1-np.exp(-46*t)))
            y+=np.sin(phase)*np.sin(.43*k)*np.exp(-(2.5+k*.67)*t)/k
    y+=.17*grit(t,1200,6500)*np.exp(-112*t)
    amp=np.minimum(1,t/.003)*np.clip((span-t)/.03,0,1)
    return amp*filter_band(np.tanh(y*6),73,3200)*np.exp((-13 if mute else -1.65)*t)


kick=blow(54,.29,.26)
snare=blow(174,.25,.6)+air(.25,800,5400,.022)*.44
cymbal=air(.72,4100,9060,.012)
for name, notes in [('caution',[1,1]),('reply',[1,1.5]),('turn',[1,1.059,1.26]),
                    ('coda',[1.5,1.26,1,.75]),('fanfare',[1,1.498,2]),('boss_victory',[1,1.19,1.5,2])]:
    gap=.102 if len(notes)<3 else .155
    y=time(gap*len(notes)+.26)*0
    for j,f in enumerate(notes):
        last=j==len(notes)-1
        place(y,j*gap,chord(73.42*f,.41 if last else gap,not last))
        place(y,j*gap,snare if last else kick)
        if last:
            place(y,j*gap,cymbal,.34)
    if name=='caution':
        place(y,0,clink(1037,.32),.65)
    save(name,y,.165)


# Eight- or sixteen-bar cuts of the four existing CC0 recordings by MintoDog.
# Each cut is taken on bar boundaries. Crossfade the preceding pickup into the tail.
sources=Path(__file__).resolve().parents[2]/'CommunistsVsMold/Assets/Games1/Resources'
tracks={}
for track,tempo in [('run1',190),('run2',185),('boss1',200),('boss2',110)]:
    stream=subprocess.check_output([os.getenv("FFMPEG","ffmpeg"),"-v","error","-i",
        str(sources/("g1_metal_"+track+".ogg")),"-ac","1","-ar",str(rate),"-f","f32le","-"])
    tracks[track]=(np.frombuffer(stream,dtype="<f4"),rate*240/tempo)


def cut(name,track,start,bars):
    raw,bar=tracks[track]
    a,n=round(bar*start),round(bar*bars)
    x=raw[a:a+n].copy()
    assert len(x)==n
    fade=round(.085*rate)
    x[-fade:]+=np.linspace(0,1,fade)*(raw[a-fade:a]-x[-fade:])
    boss=name.startswith("fight")
    if not boss:
        # Keep the dialogue register free, with a much darker bed under the prologue.
        x=filter_band(x,58,4200 if name not in ("music1","music12") else 1350)
        x-=.32*filter_band(x,750,2500)
    save(name,x,.166 if boss else .109)


for i,(track,first) in enumerate([('boss2',4),('run1',9),('run2',18),('boss1',16),
        ('boss2',13),('run2',37),('run1',26),('boss1',34),('run2',6),('run1',41),
        ('boss1',49),('boss2',29)],1):
    cut('music'+str(i),track,first,8 if track=='boss2' else 16)
for i,track,first in [(4,'boss1',5),(5,'boss2',7),(9,'run1',45),(10,'boss1',39),
                      (11,'boss2',21),(12,'boss1',24)]:
    cut('fight'+str(i),track,first,12 if track=='boss2' else 16)
