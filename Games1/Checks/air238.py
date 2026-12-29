"""Foley only. Seeded circular noise + short resonances, no samples or musical material."""
from pathlib import Path
import uuid
import wave
import numpy as np

def render(name, seed, bands, hits):
    hz=24000
    n=hz*9
    rng=np.random.default_rng(seed)
    t=np.arange(n)/hz
    f=np.fft.rfftfreq(n,1/hz)
    def noise(center,width):
        x=np.fft.irfft(np.fft.rfft(rng.normal(size=n))*np.exp(-.5*((f-center)/width)**2))
        return x/x.std()
    bed=np.zeros(n)
    for i,(center,width,level) in enumerate(bands):
        bed+=level*noise(center,width)*(1+.29*np.sin(t*(i+1)*np.pi*2/9+seed*i))
    for pos,freq,decay,gain in hits(rng):
        x=t[:int(hz*decay*8)]
        env=np.exp(-x/decay)*(1-np.exp(-x*750))
        tone=np.sin(2*np.pi*x*freq*(1-.017*np.exp(-80*x)))
        ping=(tone+.53*np.sin(2*np.pi*x*freq*2.37)+rng.normal(size=x.size)*.22)*gain*env
        for offset,amp in ((0,1),(.083,.32),(.161,.14)):
            bed[(int(hz*(pos+offset))+np.arange(x.size))%n]+=amp*ping
    bed-=bed.mean()
    bed=np.tanh(bed/bed.std()*.18)*.59
    path=Path(__file__).resolve().parents[2]/"CommunistsVsMold/Assets/Games1/Resources"/("g1_air_"+name+".wav")
    with wave.open(str(path),"wb") as w:
        w.setparams((1,2,hz,n,'NONE','not compressed'))
        w.writeframes((bed*32767).astype('<i2').tobytes())
    meta=Path(str(path)+'.meta')
    if not meta.exists():
        meta.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n',encoding='ascii')
    print(name,round(np.sqrt(np.mean(bed**2)),3),round(abs(bed).max(),3))

def scatter(count,lo,hi,decay,gain):
    return lambda r: [(r.uniform(0,9),r.uniform(lo,hi),r.uniform(.35,1)*decay,r.uniform(.36,1)*gain) for _ in range(count)]
def rails(r):
    for i in range(13):
        for delay in (0,.145):
            yield i*9/13+delay, r.uniform(84,98),.067,r.uniform(4.5,8)

if __name__=="__main__":
    render("station",238,[(132,44,.68),(410,139,.32),(3300,710,.14)],scatter(9,390,780,.14,3))
    render("rails",239,[(75,31,1),(342,161,.37),(1680,820,.2)],rails)
    render("canal",240,[(241,72,.25),(940,380,.45),(2440,795,.31)],scatter(81,450,2370,.045,2.7))
    render("mine",241,[(110,50,.51),(590,250,.15)],scatter(11,170,510,.265,4.2))
    render("quarry",242,[(100,42,.35),(278,36,.12),(1380,542,.1)],scatter(22,1200,2400,.032,1.9))
