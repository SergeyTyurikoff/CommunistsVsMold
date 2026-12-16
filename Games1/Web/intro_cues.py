"""Recreate the original 01.06 and 01.11 mono cues in an output directory."""
import math
from pathlib import Path
import random
import struct
import sys
import wave


def render(audio):
    audio.mkdir(exist_ok=True, parents=True)
    for idx,(name,duration) in enumerate([('InkCrack',.43),('InkBoom',1.22)]):
        path=audio/(name+'.wav')
        rng=random.Random(519+idx)
        with wave.open(str(path),'wb') as f:
            f.setparams((1,2,24000,0,'NONE','not compressed'))
            low=mid=phase=0
            data=bytearray()
            for i in range(round(24000*duration)):
                t=i/24000
                n=rng.uniform(-1,1)
                low+=.032*(n-low)
                mid+=.36*(n-mid)
                phase+=math.tau*((42 if idx else 78)+140*math.exp(-t*32))/24000
                if idx:
                    v=(low*3.1+math.sin(phase)*.34+mid*.23)*math.exp(-t*3.6)
                    v+=mid*.41*math.exp(-abs(t-.122)*22)
                else:
                    v=n*.6*math.exp(-t*51)+(mid*.73+low*1.35+math.sin(phase)*.34)*math.exp(-t*14)
                    v+=mid*.34*math.exp(-abs(t-.103)*37)
                data+=struct.pack('<h',int(21800*math.tanh(v)*min(1,t*1200,(duration-t)*25)))
            f.writeframes(data)


if __name__ == "__main__":
    render(Path(sys.argv[1]))
