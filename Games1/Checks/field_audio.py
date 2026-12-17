"""Prepare shot recordings for Games1. Run after press_audio.py with sounds.zip and the output folder."""
from hashlib import sha256
from io import BytesIO
from pathlib import Path
import sys
from zipfile import ZipFile

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, resample_poly, sosfilt

# Gunshot Sounds, Vincent Sevedge (Tabasco), 2009, CC BY 3.0
# https://opengameart.org/content/gunshot-sounds
# https://opengameart.org/sites/default/files/sounds.zip
path, out = map(Path, sys.argv[1:])
if sha256(path.read_bytes()).hexdigest() != "5b3960083a94e18ee47bc84376615a476debc884b18f25b93ea4b6ab3f278e4f":
    raise ValueError("Unexpected source archive")
out.mkdir(exist_ok=True, parents=True)
rate = 24000

with ZipFile(path) as bank:
    for name, take, start, duration, speed, level in [
        ("mosin", "mosin", 3.5635, .76, 96, .124),
        ("pistol", "cz", 2.8213, .32, 109, .112),
        ("obrez", "shotty", .0304, .63, 84, .141),
        ("fx_roll0", "sks", 3.3346, .198, 93, .097),
        ("fx_roll1", "sks", 7.7055, .208, 98, .097),
    ]:
        sr, raw = wavfile.read(BytesIO(bank.read("sounds/" + take + ".wav")))
        if sr != 48000 or raw.dtype != np.int16:
            raise ValueError(take)
        i = int(sr * (start - .003))
        signal = raw[i:i+sr].mean(axis=1) / 32768
        y = resample_poly(signal, 50, speed)[:round(duration * rate)]
        y = sosfilt(butter(3, (49, 9600), fs=rate, btype="bandpass", output="sos"), y)
        t = np.arange(len(y)) / rate
        # Enrich the low report of the clipped field recorder without a pitched synth tone.
        body = sosfilt(butter(2, 285, fs=rate, output="sos"), y)
        y += (1.55 if name=="obrez" else .85)*body
        y *= np.exp(-t*(6 if name.startswith("fx") else 1.65))
        direct = y.copy()
        for delay, gain in [(.031, .22), (.072, .14), (.131, .085)]:
            j = round(delay * rate)
            y[j:] += direct[:-j] * gain
        y *= np.minimum(1,t/.001)*np.minimum(1,(duration-t)/(.28*duration))
        y = .84*np.tanh(y*level/(.84*np.std(y)))
        wavfile.write(out/("g1_"+name+".wav"),rate,np.round(y*32767).astype("<i2"))
        print(name,len(y)/rate,round(abs(y).max(),3),round(np.std(y),3))
