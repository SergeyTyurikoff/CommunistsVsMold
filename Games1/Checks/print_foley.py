"""Print a small mono sound bank from oscillators and filtered noise. Needs numpy and scipy."""
from pathlib import Path
import numpy as np
from scipy.signal import butter,sosfilt
from scipy.io.wavfile import write
import sys
out=Path(sys.argv[1])
rng=np.random.default_rng(20261216)
fs=24000
def begin(length):
    global t,mix
    t=np.arange(int(fs*length))/fs
    mix=np.zeros(len(t))
def sine(f):
    return np.sin(2*np.pi*np.cumsum(f+0*t)/fs)
def env(start,span,attack=.025,release=.06):
    return np.clip(np.minimum((t-start)/attack,(start+span-t)/release),0,1)
def band(x,lo,hi):
    return sosfilt(butter(3,[lo,hi],btype="bandpass",fs=fs,output="sos"),x)
def wind(lo,hi):
    return band(rng.normal(size=len(t)),lo,hi)
def save(k):
    x=mix*env(0,t[-1],.004,.022)
    x=np.tanh(x/max(.0001,x.std())*.31)
    write(out/('g1_fx_'+k+'.wav'),fs,np.int16(x*24500))
def throat(start,span,hz,rasp,level):
    global mix
    u=(t-start)/span
    f=hz*(.72+.54*np.sin(np.pi*(u+.04))+.043*sine(6.7)+.043*sine(23)+.09*wind(8,110))
    ph=2*np.pi*np.cumsum(f)/fs
    throat=np.tanh(np.sin(ph)*3.2)+.55*np.sin(2*ph)+.23*np.sin(3*ph)+rasp*wind(220,2800)
    throat*=.72+.23*sine(31)+.17*sine(43)
    y=.28*throat+band(throat,380,650)+.74*band(throat,910,1150)
    mix+=level*env(start,span,.13*span,.35*span)*y
begin(1.48)
for j in range(7):
    throat(.06*j,rng.uniform(.82,1.12),rng.uniform(117,204),.36,.6)
mix[4100:]+=.32*mix[:-4100]
save('howl')
begin(.73);throat(.0,.54,83,1.5,.9);throat(.21,.49,71,.74,.72);save('snarl')
begin(.44);mix=wind(2100,6700)*env(0,.39,.17,.1)*(.51+.2*sine(23))+.24*wind(700,1450)*env(.15,.26);save('hiss')
begin(.53)
mix+=env(0,.25,.006,.22)*(.7*sine(51+158*np.exp(-25*t))+.55*wind(130,1900))
for i in range(33):
    a=rng.uniform(0,.36)**1.25
    d=rng.uniform(.026,.12)
    mix+=env(a,d,.002,d*.84)*(.12*wind(250,5800)+.17*sine(rng.uniform(240,1280)*np.exp(np.clip(-14*(t-a),-4,2))))
save('splat')
begin(.86);throat(.1,.66,70,.46,.74)
mix+=env(0,.51,.29,.12)*(.65*wind(260,1660)+.54*sine(70+440*t*t))+.64*sine(41+150*np.exp(-20*t))*env(.27,.58,.013,.48)
save('morph')
begin(2.4)
for a in np.arange(0,2.4,.6):
    for delay,vol in ((.015,1),(.146,.67)):
        u=t-a-delay
        mix+=vol*env(a+delay,.24,.003,.23)*(.8*wind(70,520)+.18*wind(1000,4700)+.17*sine(187)+.09*sine(459))
mix+=.1*wind(45,170);save('train')
begin(.98)
for i,f in enumerate((1800,1270)):
    mix+=env(.5*i,.115,.002,.107)*(.3*sine(f)+wind(720,4600))
save('clock')
begin(1.31)
mix=(sine(620+420*np.exp(-t*3)+8*sine(18))*.15+wind(1200,5300)*.25+wind(80,270)*.72)*env(0,1.04,.36,.19)
mix+=wind(95,780)*env(.75,.49,.005,.42)
save('brakes')
begin(1.57);throat(.0,1.02,82,.37,.31)
mix+=env(.94,.58,.08,.28)*(.12*sine(605+35*sine(4))+.45*wind(930,1530))
save('snore')
begin(.63)
mix+=env(0,.43,.018,.27)*wind(440,2800)*.45
mix+=env(.32,.3,.003,.27)*(.35*sine(123)+wind(70,950)+.1*sine(490))
save('door')
begin(.6)
mix+=sum(env(i*.14,.16,.03,.13)*wind(880,6200)*v for i,v in enumerate([.7,.45,.22]))
save('paper')
