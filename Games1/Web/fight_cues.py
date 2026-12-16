"""Short non-looping combat cues. Run with the Unity Resources folder as the argument."""
import sys
import wave
from pathlib import Path
import numpy as np
from score import BRASS, GLASS, KEYS, RATE, synth_note, synth_drum


def render(name, duration, notes, drums):
    signal = np.zeros(round(RATE * duration))
    random = np.random.default_rng(1806)

    def mix(at, samples, gain):
        start = round(at * RATE)
        size = min(len(samples), len(signal) - start)
        signal[start:start+size] += gain * samples[:size]

    for time, pitch, voice, hold in notes:
        note = synth_note(pitch, hold, voice)
        mix(time, note, .7)
        mix(time+.052, note, .12)
    for time, kind, gain in drums:
        mix(time, synth_drum(kind, random), gain)
    signal[-512:] *= np.linspace(1., 0., 512)
    pcm = (signal / np.max(np.abs(signal)) * 15800).astype('<i2')
    with wave.open(str(Path(sys.argv[1]) / ('g1_' + name + '.wav')), 'wb') as stream:
        stream.setparams((1, 2, RATE, len(pcm), 'NONE', 'not compressed'))
        stream.writeframes(pcm.tobytes())


if __name__ == '__main__':
    render('fanfare', .82, [(0, 'D3', BRASS, .14), (.13, 'A3', BRASS, .11),
                           (.26, 'D4', BRASS, .26), (.26, 'F4', BRASS, .21)],
           [(0, 'march', .7), (.20, 'snare', .26), (.26, 'kick', .47)])
    render('caution', .29, [(0, 'C5', KEYS, .035), (.106, 'C5', KEYS, .052)],
           [(0, 'rail', .28), (.106, 'rail', .33)])
    render('reply', .38, [(0, 'A4', GLASS, .09), (.056, 'E5', GLASS, .1)], [(0, 'brush', .25)])
    render('turn', .54, [(0, 'D3', BRASS, .13), (.14, 'Eb3', BRASS, .17)],
           [(0, 'kick', .56), (.07, 'tick', .3), (.14, 'march', .64)])
    render('coda', .76, [(0, 'D2', BRASS, .32), (.09, 'A3', KEYS, .25),
                         (.2, 'D4', KEYS, .24), (.25, 'F4', KEYS, .2)],
           [(0, 'march', .92), (.035, 'snare', .37), (.10, 'wheel', .38)])
