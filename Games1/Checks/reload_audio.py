"""Prepare short mechanical reload recordings from the author's supplied sound bank.

Usage: python reload_audio.py SOUND_BANK.zip UNITY_RESOURCES
Requires numpy, scipy, and imageio-ffmpeg (the same local audio tooling).
"""
from pathlib import Path
from zipfile import ZipFile
import subprocess
import sys

import imageio_ffmpeg
import numpy as np
from scipy.io.wavfile import write
from scipy.signal import butter, sosfilt


RATE = 24000
SOURCES = {
    "latch": "832-Car-Door-Locking.mp3",
    "shutter": "563-Camera-Shutter-Click.mp3",
    "rattle": "2037-Metal-Rattling.mp3",
    "clank": "1781-Metal-Clang.mp3",
}


def recording(bank, name):
    matches = [path for path in bank.namelist() if path.endswith("/" + SOURCES[name])]
    if len(matches) != 1:
        raise ValueError(f"missing or ambiguous recording: {name}")
    response = subprocess.run(
        [imageio_ffmpeg.get_ffmpeg_exe(), "-hide_banner", "-loglevel", "error",
         "-i", "pipe:0", "-ac", "1", "-ar", str(RATE), "-f", "f32le", "pipe:1"],
        input=bank.read(matches[0]), capture_output=True, check=True,
    )
    sound = np.frombuffer(response.stdout, dtype="<f4").astype(float)
    return sosfilt(butter(3, (85, 8700), fs=RATE, btype="bandpass", output="sos"), sound)


def click(sound, duration):
    # Find the loudest short mechanical transient, leaving a little leading air.
    window = max(1, RATE // 200)
    energy = np.convolve(sound * sound, np.ones(window) / window, mode="same")
    start = max(0, int(np.argmax(energy) - .022 * RATE))
    samples = sound[start:start + round(duration * RATE)].copy()
    samples *= np.minimum(1, np.arange(len(samples)) / (RATE * .004))
    samples *= np.minimum(1, np.arange(len(samples))[::-1] / (RATE * .035))
    return samples / max(.001, np.max(np.abs(samples)))


def mix(parts, seconds, output):
    sound = np.zeros(round(seconds * RATE))
    for offset, sample, gain in parts:
        start = round(offset * RATE)
        length = min(len(sample), len(sound) - start)
        sound[start:start + length] += gain * sample[:length]
    sound *= .74 / max(.74, np.max(np.abs(sound)))
    write(output, RATE, np.round(sound * 32767).astype("<i2"))


def main():
    archive, output = map(Path, sys.argv[1:])
    with ZipFile(archive) as bank:
        latch = click(recording(bank, "latch"), .21)
        shutter = click(recording(bank, "shutter"), .15)
        rattle = click(recording(bank, "rattle"), .29)
        clank = click(recording(bank, "clank"), .18)
    recipes = {
        "obrez": (.43, [(0, latch, .6), (.17, clank, .43)]),
        "pistol": (.31, [(0, shutter, .55), (.14, latch, .55)]),
        "mosin": (.41, [(0, latch, .50), (.16, rattle, .63)]),
        "maxim": (.61, [(0, rattle, .75), (.26, rattle, .43), (.43, clank, .48)]),
        "ready": (.20, [(0, shutter, .64), (.045, clank, .32)]),
    }
    for weapon, (seconds, parts) in recipes.items():
        mix(parts, seconds, output / f"g1_reload_{weapon}.wav")


if __name__ == "__main__":
    main()
