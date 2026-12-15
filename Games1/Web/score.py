"""Generate twelve original looping cues. Usage: python score.py DEST"""

import argparse
import math
import wave
from dataclasses import dataclass
from pathlib import Path

import numpy as np


RATE = 22_050
SEMITONES = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)


def frequency(pitch):
    accidental = {"": 0, "#": 1, "b": -1}[pitch[1:-1]]
    midi = 12 * (int(pitch[-1]) + 1) + SEMITONES[pitch[0]] + accidental
    return 440 * 2 ** ((midi - 69) / 12)


@dataclass(frozen=True)
class Voice:
    # Each partial has a frequency ratio, a gain and a decay rate.
    partials: tuple
    attack: float
    release: float
    decay: float
    sustain: float
    vibrato: float = 0.0
    drive: float = 0.0


ORGAN = Voice(((1, .62, 0), (2, .24, 0), (3, .12, 0), (4, .04, 0)),
              .10, .38, .30, .88)
REED = Voice(((1, .82, 0), (2, .19, 1), (3, .18, .5), (5, .05, 2)),
             .065, .26, .26, .75, .0034)
LUTE = Voice(((1, .75, 2), (2, .24, 5), (3, .17, 7), (4, .09, 12)),
             .010, .19, .15, .12)
BASS = Voice(((1, .79, .2), (2, .29, 1), (3, .14, 2), (4, .06, 3)),
             .022, .14, .21, .60, drive=.65)
BRASS = Voice(((1, .67, 0), (2, .33, .8), (3, .26, 2), (4, .10, 4), (5, .05, 7)),
              .035, .12, .17, .65, .0015, .80)
KEYS = Voice(((1, .78, .5), (2, .26, 3), (3, .13, 5), (4, .06, 9)),
             .012, .14, .19, .31)
PAD = Voice(((1, .54, 0), (.997, .30, 0), (2.008, .16, 0), (3, .06, .3)),
            .24, .58, .36, .86, .0028)
GLASS = Voice(((1, .81, .7), (2.01, .19, 3), (2.74, .11, 6), (4.06, .05, 9)),
              .018, .38, .35, .43, .0012)
LEAD = Voice(((1, .73, 0), (1.006, .19, 0), (2, .15, .7), (3, .12, 1)),
             .045, .26, .25, .75, .005)
GUITAR = Voice(((1, .64, .5), (2, .35, 1.8), (3, .23, 2.7), (4, .13, 4), (5, .08, 6)),
               .014, .15, .20, .43, .0025, 1.20)


def smooth_ramp(value):
    value = np.clip(value, 0, 1)
    return value * value * (3 - 2 * value)


def synth_note(pitch, hold, voice):
    t = np.arange(math.ceil((hold + voice.release) * RATE) + 1) / RATE
    hz = frequency(pitch)
    phase = 2 * np.pi * hz * t
    if voice.vibrato:
        phase += hz * voice.vibrato / 4.7 * (1 - np.cos(2 * np.pi * 4.7 * t))
    tone = np.zeros_like(t)
    for ratio, gain, decay in voice.partials:
        if hz * ratio < RATE / 2:
            tone += gain * np.sin(ratio * phase) * np.exp(-decay * t)
    if voice.drive:
        tone = np.tanh(voice.drive * tone) / voice.drive
    envelope = smooth_ramp(t / min(voice.attack, hold * .65))
    envelope *= smooth_ramp((hold + voice.release - t) / voice.release)
    envelope *= voice.sustain + (1 - voice.sustain) * np.exp(-t / voice.decay)
    return tone * envelope


def soft_noise(noise, width):
    return np.convolve(noise, np.full(width, 1 / width), mode="same")


def synth_drum(kind, rng):
    if kind == "kick":
        t = np.arange(round(.34 * RATE) + 1) / RATE
        phase = 2 * np.pi * (49 * t + 48 * .030 * (1 - np.exp(-t / .030)))
        sound = np.sin(phase) * np.exp(-t / .086)
    elif kind == "wheel":
        t = np.arange(round(.16 * RATE) + 1) / RATE
        noise = rng.uniform(-1, 1, t.size)
        sound = (soft_noise(noise, 3) - soft_noise(noise, 21)) * np.exp(-t / .018)
        sound += (.38 * np.sin(2 * np.pi * 630 * t)
                  + .22 * np.sin(2 * np.pi * 1031 * t)) * np.exp(-t / .035)
    elif kind == "march":
        t = np.arange(round(.38 * RATE) + 1) / RATE
        phase = 2 * np.pi * (43 * t + 67 * .035 * (1 - np.exp(-t / .035)))
        noise = soft_noise(rng.uniform(-1, 1, t.size), 9)
        sound = (.87 * np.sin(phase) + .21 * np.sin(1.48 * phase)) * np.exp(-t / .108)
        sound += .70 * (noise - soft_noise(noise, 37)) * np.exp(-t / .030)
    elif kind == "snare":
        t = np.arange(round(.23 * RATE) + 1) / RATE
        noise = rng.uniform(-1, 1, t.size)
        sound = 1.65 * (soft_noise(noise, 3) - soft_noise(noise, 20)) * np.exp(-t / .055)
        sound += .38 * np.sin(2 * np.pi * 194 * t) * np.exp(-t / .030)
    elif kind == "pulse":
        t = np.arange(round(.27 * RATE) + 1) / RATE
        phase = 2 * np.pi * (47 * t + 23 * .048 * (1 - np.exp(-t / .048)))
        sound = (np.sin(phase) + .24 * np.sin(2 * phase)) * np.exp(-t / .072)
    else:
        length, decay = {"brush": (.24, .061), "tick": (.11, .029), "rail": (.19, .050)}[kind]
        t = np.arange(round(length * RATE) + 1) / RATE
        noise = soft_noise(rng.uniform(-1, 1, t.size), 5)
        if kind == "brush":
            sound = 1.65 * (soft_noise(noise, 7) - soft_noise(noise, 31))
            sound += .27 * np.sin(2 * np.pi * (172 * t - 86 * t * t)) * np.exp(-t / .031)
        elif kind == "tick":
            sound = 1.55 * (soft_noise(noise, 4) - soft_noise(noise, 14))
        else:
            sound = 1.70 * (soft_noise(noise, 8) - soft_noise(noise, 39))
            sound += .14 * np.sin(2 * np.pi * 109 * t) * np.exp(-t / .047)
        sound *= np.exp(-t / decay)
    return sound * smooth_ramp(t / .007) * smooth_ramp((t[-1] - t) / .025)


class Loop:
    def __init__(self, bpm, bars, seed):
        self.frames = round(RATE * 60 * 4 * bars / bpm)
        self.frames_per_beat = self.frames / (4 * bars)
        self.rng = np.random.default_rng(seed)
        self.dry = np.zeros(self.frames)
        self.room = np.zeros(self.frames)
        self.echo = np.zeros(self.frames)

    def add(self, bus, beat, signal):
        # Wrap every release and effect across the same boundary as the beat grid.
        start = round(beat * self.frames_per_beat) % self.frames
        count = min(signal.size, self.frames - start)
        bus[start:start + count] += signal[:count]
        bus[:signal.size - count] += signal[count:]

    def note(self, beat, duration, pitch, voice, gain, room=.16, echo=0):
        hold = duration * self.frames_per_beat / RATE
        signal = gain * synth_note(pitch, hold, voice)
        self.add(self.dry, beat, signal)
        if room:
            self.add(self.room, beat, room * signal)
        if echo:
            self.add(self.echo, beat, echo * signal)

    def chord(self, beat, duration, pitches, voice, gain, room=.16):
        names = pitches.split()
        for pitch in names:
            self.note(beat, duration, pitch, voice, gain / math.sqrt(len(names)), room)

    def phrase(self, bar, notes, voice, gain, room=.16, echo=0):
        for beat, duration, pitch in notes:
            self.note(4 * bar + beat, duration, pitch, voice, gain, room, echo)

    def drum(self, beat, kind, gain, room=.12):
        signal = gain * synth_drum(kind, self.rng)
        self.add(self.dry, beat, signal)
        self.add(self.room, beat, room * signal)

    def pcm(self):
        mix = self.dry.copy()
        room = np.convolve(np.pad(self.room, 4, mode="wrap"), np.full(9, 1 / 9), mode="valid")
        for delay, gain in ((.034, .38), (.057, .32), (.098, .25), (.151, .20),
                            (.224, .13), (.331, .08)):
            mix += gain * np.roll(room, round(delay * RATE))
        for delay, gain in ((.75, .56), (1.5, .27), (2.25, .12), (3, .05)):
            mix += gain * np.roll(self.echo, round(delay * self.frames_per_beat))
        mix -= mix.mean()
        mix = np.tanh(1.15 * mix / np.max(np.abs(mix)))
        mix -= mix.mean()
        mix *= .82 / np.max(np.abs(mix))
        return np.rint(mix * 32767).astype("<i2")


def mausoleum():
    score = Loop(84, 8, 33)
    harmony = (
        ("A3 C4 E4 F4", "D2 A2", "D4 A4 E5"),
        ("A3 Bb3 D4 F4", "Bb1 F2", "D4 F4 A4"),
        ("Bb3 D4 F4 A4", "G2 D3", "G4 D5 A4"),
        ("G3 Bb3 C#4 E4", "A1 E2", "E4 Bb4 C#5"),
        ("A3 D4 E4 F4", "F2 A2", "D4 A4 F5"),
        ("Bb3 D4 Eb4 G4", "Eb2 Bb2", "Eb4 G4 D5"),
        ("Bb3 D4 F4 A4", "G2 Bb2", "F4 Bb4 D5"),
        ("G3 Bb3 C#4 E4", "A1 C#2", "E4 Bb4 G4"),
    )
    melody = (
        ((.5, .9, "A4"), (1.5, 1.35, "D5"), (3, .72, "C5")),
        ((0, 1.24, "Bb4"), (1.5, .41, "G4"), (2, .88, "A4"), (3.15, .69, "F4")),
        ((0, .66, "G4"), (1, .44, "A4"), (1.5, 1.1, "Bb4"), (2.85, .82, "D5")),
        ((0, 1.35, "E5"), (1.5, .71, "Bb4"), (2.5, 1.15, "C#5")),
        ((0, 1.23, "D5"), (1.5, .68, "F5"), (2.25, .40, "E5"), (2.75, .92, "A4")),
        ((0, 1.53, "G4"), (1.75, .42, "Bb4"), (2.25, 1.36, "Eb5")),
        ((0, .89, "D5"), (1, .87, "F5"), (2.12, .56, "Eb5"), (2.75, .87, "Bb4")),
        ((0, .62, "A4"), (.75, .57, "Bb4"), (1.5, 1.36, "C#5"), (3, 1.04, "D5")),
    )
    for bar, (chord, bass, chimes) in enumerate(harmony):
        beat = 4 * bar
        low, high = bass.split()
        score.chord(beat, 3.62, chord, ORGAN, .26, .47)
        score.note(beat, 2.28, low, BASS, .28)
        score.note(beat + 2.5, 1.21, high, BASS, .18)
        for offset, pitch in zip((.25, 1.75, 3.25), chimes.split()):
            score.note(beat + offset, .28, pitch, LUTE, .19, .41)
        score.phrase(bar, melody[bar], REED, .34, .42, .10)
        score.drum(beat, "kick", .20, .26)
        score.drum(beat + 2.72, "brush", .10, .32)
    return score


def red_square():
    score = Loop(112, 12, 34)
    harmony = (
        ("C4 E4 G4", "C2 G2 B2"), ("G3 A3 C#4 E4", "A2 E2 C#3"),
        ("A3 D4 F4", "D2 A2 F2"), ("G3 B3 D4 F4", "G2 D2 B2"),
        ("G3 C4 E4", "E2 G2 E2"), ("A3 C4 F4", "F2 C3 F#2"),
        ("D4 F#4 A4 C5", "D2 A2 F#2"), ("G3 B3 F4", "G2 D2 B2"),
        ("C4 E4 A4", "C2 G2 E2"), ("Ab3 C4 Eb4 Gb4", "Ab2 Eb2 F2"),
        ("A3 D4 F#4 C5", "D2 A2 F#2"), ("G3 B3 D4 F4", "G2 D2 B2"),
    )
    melody = (
        ((0, .36, "G4"), (.5, .38, "E4"), (1, .67, "C5"), (2.25, .43, "A4"), (3, .66, "G4")),
        ((0, .34, "E4"), (.5, .38, "G4"), (1, .72, "C#5"), (2, .46, "B4"), (2.75, .32, "A4"), (3.25, .57, "E5")),
        ((0, .8, "F5"), (1, .38, "D5"), (1.5, .38, "A4"), (2.25, .76, "C5"), (3.5, .34, "A4")),
        ((0, .58, "B4"), (.75, .44, "G4"), (1.5, .8, "D5"), (2.75, .46, "F5"), (3.5, .38, "D5")),
        ((0, .36, "C5"), (.5, .36, "G4"), (1, .72, "E5"), (2.25, .42, "D5"), (3, .66, "C5")),
        ((0, .62, "A4"), (.75, .44, "C5"), (1.5, .83, "F5"), (2.75, .77, "E5")),
        ((0, .4, "D5"), (.5, .31, "C5"), (1, .69, "F#4"), (2, .43, "A4"), (2.75, .36, "C5"), (3.25, .5, "F#5")),
        ((0, .9, "G5"), (1.25, .45, "F5"), (2, .82, "B4"), (3.25, .64, "G4")),
        ((.25, .8, "E5"), (1.25, .65, "A4"), (2, .34, "C5"), (2.5, .4, "E5"), (3.25, .58, "G5")),
        ((0, .49, "Gb5"), (.75, .64, "Eb5"), (1.5, .4, "C5"), (2.25, .74, "Ab4"), (3.25, .57, "C5")),
        ((0, .36, "A4"), (.5, .38, "C5"), (1, .66, "F#5"), (2.25, .38, "E5"), (3, .68, "D5")),
        ((0, .56, "B4"), (.75, .55, "D5"), (1.5, .57, "F5"), (2.5, .36, "D5"), (3.25, .56, "C5")),
    )
    for bar, (chord, bass) in enumerate(harmony):
        beat = 4 * bar
        root, fifth, pickup = bass.split()
        for offset, duration, pitch in ((0, .63, root), (1.75, .28, pickup),
                                        (2, .62, fifth), (3.57, .25, pickup)):
            score.note(beat + offset, duration, pitch, BASS, .31 if offset in (0, 2) else .21)
        for offset, gain in ((.92, .23), (2.91, .27), (3.47, .12)):
            score.chord(beat + offset, .28, chord, KEYS, gain, .24)
        score.phrase(bar, melody[bar], BRASS, .37, .25)
        if bar in (3, 7, 11):
            score.note(beat + 2.55, .50, chord.split()[0], BRASS, .18, .30)
        score.drum(beat, "kick", .21)
        score.drum(beat + 2, "kick", .17)
        for offset in (1, 3):
            score.drum(beat + offset, "brush", .25)
            score.drum(beat + offset + .54, "tick", .12)
    return score


def future_mushroom():
    score = Loop(94, 8, 35)
    harmony = (
        ("G3 B3 D4 F#4", "E2 B2", "B4 F#5 G4 D5"),
        ("G3 B3 C#4 F#4", "A2 E3", "C#5 B4 F#5 E5"),
        ("G3 B3 D4 E4", "C2 G2", "E5 B4 D5 G4"),
        ("A3 B3 E4 F#4", "B1 F#2", "F#4 E5 A4 B4"),
        ("G3 A3 D4 F#4", "E2 D3", "D5 G4 F#5 A4"),
        ("A3 C#4 E4 G4", "F#2 C#3", "E5 A4 C#5 G4"),
        ("A3 B3 D4 F#4", "G2 D3", "B4 A4 D5 F#5"),
        ("A3 C4 D#4 F#4", "B1 F#2", "F#5 D#5 C5 A4"),
    )
    melody = (
        ((.75, .9, "E4"), (1.75, .48, "G4"), (2.5, 1.16, "B4")),
        ((.25, .7, "C#5"), (1.25, 1.43, "F#4"), (3.25, .62, "E4")),
        ((0, 1.35, "G4"), (1.5, .56, "B4"), (2.25, .64, "D5"), (3, .88, "E5")),
        ((.25, 1.52, "B4"), (2.25, .63, "A4"), (3.25, .62, "F#4")),
        ((0, 1.10, "G4"), (1.25, .6, "A4"), (2, 1.42, "D5"), (3.55, .37, "B4")),
        ((0, 1.14, "C#5"), (1.5, .64, "E5"), (2.25, .53, "G5"), (3, .85, "F#5")),
        ((0, .74, "D5"), (1, 1.15, "B4"), (2.5, .61, "A4"), (3.25, .63, "G4")),
        ((.25, .73, "F#4"), (1.25, .59, "A4"), (2, 1.2, "D#5"), (3.45, .68, "E5")),
    )
    for bar, (chord, bass, arpeggio) in enumerate(harmony):
        beat = bar * 4
        root, upper = bass.split()
        score.chord(beat - .15, 3.57, chord, PAD, .23, .42)
        for offset, duration, pitch in ((0, .96, root), (1.5, .64, upper),
                                        (2.5, .76, root), (3.5, .32, upper)):
            score.note(beat + offset, duration, pitch, BASS, .27 if pitch == root else .19)
        for offset, pitch in zip((.35, 1.10, 2.15, 3.65), arpeggio.split()):
            score.note(beat + offset, .44, pitch, GLASS, .20, .33, .59)
        score.phrase(bar, melody[bar], LEAD, .27, .33, .34)
        score.drum(beat, "kick", .21)
        score.drum(beat + 2.55, "kick", .14)
        score.drum(beat + 2.04, "brush", .21, .34)
        for offset in (.57, 1.73, 3.34):
            score.drum(beat + offset, "tick", .11)
    return score


def railway_station():
    score = Loop(126, 12, 36)
    harmony = (
        ("E3 B3", "E2 E2 G2 B2 D3 B2"), ("E3 B3", "E2 E2 G2 B2 C#3 D3"),
        ("A3 E4", "A2 A2 C3 E3 G3 F#3"), ("E3 B3", "E2 E2 G2 A2 Bb2 B2"),
        ("G3 D4", "G2 G2 B2 D3 E3 D3"), ("A3 E4", "A2 A2 C3 E3 F#3 G3"),
        ("E3 B3", "E2 E2 G2 B2 D3 B2"), ("E3 B3", "E2 G2 A2 Bb2 B2 E3"),
        ("C4 G4", "C2 C2 E2 G2 B2 G2"), ("D4 A4", "D2 D2 F#2 A2 C3 A2"),
        ("B3 D#4 F#4", "B1 B1 F#2 A2 D#3 F#2"), ("E3 B3", "E2 E2 G2 B2 D3 D#3"),
    )
    melody = (
        ((.25, .42, "B4"), (.75, .26, "D5"), (1.25, .75, "E5"), (2.38, .38, "G5"), (3, .66, "E5")),
        ((0, .48, "C#5"), (.75, .46, "B4"), (1.5, .66, "G4"), (2.5, .40, "A4"), (3.25, .58, "B4")),
        ((0, .42, "E5"), (.5, .33, "G5"), (1, .83, "A5"), (2.25, .64, "F#5"), (3.12, .64, "E5")),
        ((0, .55, "D5"), (.75, .58, "B4"), (1.5, .33, "G4"), (2.25, .40, "Bb4"), (2.75, .37, "A4"), (3.25, .60, "E4")),
        ((0, .85, "B4"), (1.25, .46, "D5"), (2, .38, "E5"), (2.5, .66, "G5"), (3.5, .36, "F#5")),
        ((0, .61, "E5"), (.75, .45, "D5"), (1.5, 1.01, "A4"), (2.75, .45, "C5"), (3.5, .39, "E5")),
        ((.25, .38, "B4"), (.75, .26, "D5"), (1.25, .80, "E5"), (2.5, .39, "B5"), (3.12, .58, "G5")),
        ((0, .46, "E5"), (.75, .38, "D5"), (1.25, .63, "B4"), (2.1, .31, "Bb4"), (2.5, .33, "A4"), (3.25, .55, "G4")),
        ((0, .94, "E5"), (1.25, .46, "C5"), (2, .66, "G4"), (3.12, .66, "B4")),
        ((0, .62, "A4"), (.75, .49, "D5"), (1.5, .91, "F#5"), (2.75, .43, "E5"), (3.38, .52, "D5")),
        ((0, .53, "D#5"), (.75, .36, "F#5"), (1.25, .73, "A5"), (2.25, .66, "F#5"), (3.12, .72, "D#5")),
        ((0, 1.05, "E5"), (1.38, .41, "G5"), (2, .61, "D5"), (2.75, .36, "B4"), (3.35, .74, "E4")),
    )
    for bar, (chord, bass) in enumerate(harmony):
        beat = bar * 4
        for offset, duration, pitch in zip((0, .68, 1.5, 2, 2.72, 3.5),
                                          (.52, .45, .34, .56, .48, .42), bass.split()):
            score.note(beat + offset, duration, pitch, BASS, .32 if offset in (0, 2) else .23)
        for offset, duration, gain in ((0, .49, .24), (1.08, .27, .18),
                                       (2, .41, .26), (3.17, .31, .19)):
            score.chord(beat + offset, duration, chord, GUITAR, gain, .19)
        score.phrase(bar, melody[bar], GUITAR, .38, .24, .12)
        if bar in (4, 5, 8, 9, 10):
            score.chord(beat + .18, 3.08, chord, ORGAN, .12, .29)
        for offset in (0, 1.72, 2.5):
            score.drum(beat + offset, "kick", .25 if offset == 0 else .16)
        for offset in (1, 3):
            score.drum(beat + offset, "brush", .31)
        for offset, gain in ((.31, .14), (.59, .22), (1.33, .10), (1.61, .19),
                             (2.31, .14), (2.61, .23), (3.32, .11), (3.61, .19)):
            score.drum(beat + offset, "rail", gain)
    return score


def roof_ride():
    score = Loop(120, 12, 37)
    accordion = Voice(((1, .58, 0), (1.008, .35, 0), (.993, .23, 0),
                       (2, .28, .6), (2.015, .13, .5), (3, .21, .4),
                       (4, .08, 1.2), (5, .10, 1.5)), .025, .11, .17, .81, .001)
    whistle = Voice(((1, .84, 0), (2, .17, .28), (3, .06, 1.1)),
                    .12, .48, .27, .73, .0045)
    harmony = (
        ("G3 B3 D4", "G2 D3"), ("A3 D4 F#4", "F#2 D3"),
        ("G3 B3 E4", "E2 B2"), ("G3 C4 E4", "C2 G2"),
        ("G3 B3 D4", "G2 D3"), ("A3 C4 E4", "A2 E3"),
        ("G3 C4 E4", "C2 G2"), ("A3 C4 D4 F#4", "D2 A2"),
        ("G3 B3 D4", "G2 D3"), ("G3 C4 E4", "C2 G2"),
        ("G3 A3 C4 E4", "A2 E3"), ("A3 C4 D4 F#4", "D2 A2"),
    )
    melody = (
        ((0, .32, "D5"), (.5, .32, "E5"), (1, .67, "G5"), (2, .43, "B5"), (2.75, .35, "A5"), (3.25, .53, "G5")),
        ((0, .60, "F#5"), (.75, .39, "E5"), (1.25, .55, "D5"), (2, .38, "A4"), (2.5, .39, "D5"), (3, .65, "F#5")),
        ((0, .41, "G5"), (.5, .39, "E5"), (1, .64, "B4"), (2, .40, "E5"), (2.5, .40, "G5"), (3, .72, "A5")),
        ((0, .59, "G5"), (.75, .33, "E5"), (1.25, .36, "D5"), (1.75, .67, "C5"), (3.5, .34, "E5")),
        ((0, .32, "D5"), (.5, .32, "E5"), (1, .67, "G5"), (2, .43, "B5"), (2.75, .35, "D6"), (3.25, .52, "B5")),
        ((0, .65, "C6"), (.75, .43, "A5"), (1.5, .36, "G5"), (2, .63, "E5"), (3, .69, "A5")),
        ((0, .38, "G5"), (.5, .38, "E5"), (1, .61, "G5"), (2, .45, "C6"), (2.75, .36, "B5"), (3.25, .52, "G5")),
        ((0, .63, "F#5"), (.75, .36, "D5"), (1.25, .38, "A4"), (2, .39, "C5"), (2.5, .41, "D5"), (3, .69, "F#5")),
        ((0, .70, "G5"), (1, .38, "B5"), (1.5, .62, "D6"), (2.5, .41, "B5"), (3, .74, "G5")),
        ((0, .38, "E5"), (.5, .40, "G5"), (1, .66, "A5"), (2, .44, "G5"), (2.75, .35, "E5"), (3.25, .53, "C5")),
        ((0, .37, "A4"), (.5, .36, "C5"), (1, .60, "E5"), (2, .43, "A5"), (2.75, .34, "G5"), (3.25, .53, "E5")),
        ((0, .55, "F#5"), (.75, .38, "A5"), (1.25, .34, "F#5"), (1.75, .60, "D5"), (3.5, .37, "A4")),
    )
    for bar, ((chord, bass), phrase) in enumerate(zip(harmony, melody)):
        beat = 4 * bar
        low, high = bass.split()
        score.note(beat, .59, low, BASS, .27)
        score.note(beat + 2, .55, high, BASS, .22)
        for offset, duration, gain in ((1, .24, .20), (2.75, .14, .12), (3, .24, .19)):
            score.chord(beat + offset, duration, chord, accordion, gain, .20)
        score.phrase(bar, phrase, accordion, .36, .20)
        for offset in range(4):
            score.drum(beat + offset + .04, "rail", .38, .16)
            score.drum(beat + offset + .45, "rail", .25, .16)
        for offset in (1, 3):
            score.drum(beat + offset, "brush", .20)
            score.drum(beat + offset + .49, "tick", .18)
        score.drum(beat, "kick", .16)
        score.drum(beat + 2, "kick", .12)

    for beat, low, high in ((14.5, "G4", "E5"), (46.5, "D5", "A5")):
        score.note(beat, .94, low, whistle, .16, .43, .64)
        score.note(beat + .06, .82, high, whistle, .07, .43, .64)
    return score


def moving_carriage():
    score = Loop(128, 12, 38)
    harmony = (
        ("Ab3 D4 G4", "Bb2 D3 F3 Gb3"), ("G3 Db4 F4", "Eb2 G2 Bb2 B2"),
        ("Ab3 D4 F4", "Bb2 C3 D3 F3"), ("Ab3 D4 G4", "Bb2 F2 Ab2 A2"),
        ("G3 Db4 F4", "Eb2 G2 Bb2 D3"), ("Gb3 C4 Eb4", "E2 Bb2 C3 Eb3"),
        ("Ab3 D4 F4", "F2 Bb2 D3 F3"), ("B3 F4 A4", "G2 B2 D3 Db3"),
        ("Bb3 Eb4 G4", "C3 Eb3 G3 Gb3"), ("A3 Eb4 G4", "F2 A2 C3 B2"),
        ("Ab3 D4 G4", "Bb2 D3 G2 B2"), ("Bb3 Eb4 G4", "C3 G2 F2 A2"),
    )
    melody = (
        ((.67, .24, "F4"), (1, .53, "G4"), (1.67, .24, "Bb4"), (2, .54, "D5"), (3.67, .24, "Db5")),
        ((0, .56, "Bb4"), (1, .50, "G4"), (2.67, .25, "F4"), (3, .67, "Eb4")),
        ((0, .54, "F4"), (.67, .24, "G4"), (1, .54, "Bb4"), (2, .55, "F5"), (2.67, .24, "D5"), (3, .56, "Bb4")),
        ((.67, .24, "Ab4"), (1, .62, "F4"), (2.67, .22, "D4"), (3, .61, "F4")),
        ((0, .64, "G4"), (1, .55, "Bb4"), (1.67, .23, "C5"), (2, .55, "Db5"), (3, .68, "Bb4")),
        ((0, .57, "G4"), (1.67, .24, "Gb4"), (2, .55, "Eb4"), (3, .58, "C4")),
        ((.67, .24, "F4"), (1, .53, "G4"), (1.67, .24, "Bb4"), (2, .55, "D5"), (3, .63, "F5")),
        ((0, .58, "G5"), (.67, .23, "F5"), (1, .63, "D5"), (2.67, .24, "B4"), (3, .55, "D5")),
        ((0, .62, "Eb5"), (1, .55, "G5"), (1.67, .24, "F5"), (2, .57, "Eb5"), (3, .58, "C5")),
        ((0, .55, "A4"), (.67, .22, "C5"), (1, .62, "Eb5"), (2.67, .26, "Db5"), (3, .61, "A4")),
        ((0, .70, "Bb4"), (1.67, .23, "G4"), (2, .57, "F4"), (3, .61, "D4")),
        ((.67, .23, "Eb4"), (1, .59, "G4"), (2, .53, "A4"), (2.67, .24, "C5"), (3, .62, "Eb5")),
    )
    for bar, ((chord, bass), phrase) in enumerate(zip(harmony, melody)):
        beat = 4 * bar
        for offset, pitch in enumerate(bass.split()):
            score.note(beat + offset, .69, pitch, BASS, .28)
        for offset, gain in ((.67, .16), (1.67, .25), (2.67, .14), (3.67, .22)):
            voicing = "A3 Eb4 G4" if bar == 11 and offset > 2 else chord
            score.chord(beat + offset, .20, voicing, KEYS, gain, .20)
        score.phrase(bar, phrase, REED, .34, .24)
        for offset in range(4):
            score.drum(beat + offset + .03, "rail", .28, .18)
            score.drum(beat + offset + .67, "wheel", .30, .20)
        for offset in (1, 3):
            score.drum(beat + offset, "brush", .28)
        score.drum(beat, "kick", .16)
        score.drum(beat + 2, "kick", .12)
    return score


def petersburg_march():
    score = Loop(120, 12, 39)
    harmony = (
        ("Bb3 D4 F4", "Bb1 F2"), ("Bb3 D4 F4", "F2 Bb2"),
        ("A3 C4 Eb4 F4", "F2 C3"), ("Bb3 D4 F4", "Bb1 F2"),
        ("Bb3 Eb4 G4", "Eb2 Bb2"), ("Bb3 Eb4 Gb4", "Eb2 Bb2"),
        ("Bb3 D4 F4", "D2 Bb2"), ("A3 C4 Eb4 F4", "F2 C3"),
        ("Bb3 D4 F4", "Bb1 F2"), ("G3 Bb3 Db4 E4", "E2 Bb2"),
        ("A3 C4 Eb4 F4", "F2 C3"), ("Bb3 D4 F4", "Bb1 F2"),
    )
    fanfare = (
        ((0, .59, "Bb4"), (.75, .17, "D5"), (1, .69, "F5"), (2, .58, "D5"), (2.75, .17, "F5"), (3, .64, "Bb5")),
        ((0, .62, "A5"), (1, .35, "F5"), (1.5, .33, "D5"), (2, 1.25, "Bb4")),
        ((0, .58, "C5"), (.75, .17, "Eb5"), (1, .66, "F5"), (2, .58, "A5"), (2.75, .17, "G5"), (3, .67, "Eb5")),
        ((0, 1.32, "D5"), (1.5, .32, "C5"), (2, .84, "Bb4")),
        ((0, .63, "Eb5"), (1, .35, "G5"), (1.5, .34, "Bb5"), (2, .68, "G6"), (3, .62, "Eb6")),
        ((0, .61, "Gb5"), (.75, .17, "F5"), (1, .61, "Eb5"), (2, .35, "Db5"), (2.5, .35, "Bb4"), (3, .61, "Gb4")),
        ((0, .58, "F4"), (.75, .17, "Bb4"), (1, .68, "D5"), (2, .57, "F5"), (2.75, .16, "E5"), (3, .67, "F5")),
        ((0, 1.31, "A5"), (1.5, .34, "G5"), (2, .60, "Eb5"), (3, .63, "C5")),
        ((0, .58, "Bb4"), (.75, .17, "D5"), (1, .69, "F5"), (2, .59, "Bb5"), (2.75, .17, "C6"), (3, .65, "D6")),
        ((0, .63, "Db6"), (1, .61, "Bb5"), (2, .61, "G5"), (3, .62, "E5")),
        ((0, .58, "F5"), (.75, .17, "A5"), (1, .62, "C6"), (2, .37, "A5"), (2.5, .37, "F5"), (3, .66, "Eb5")),
        ((0, 1.15, "D5"), (1.5, .33, "F5"), (2, .93, "Bb5"), (3.5, .34, "F5")),
    )
    for bar, ((chord, bass), phrase) in enumerate(zip(harmony, fanfare)):
        beat = 4 * bar
        root, fifth = bass.split()
        score.note(beat, .59, root, BASS, .35)
        score.note(beat + 2, .53, fifth, BASS, .30)
        for offset in (1, 3):
            score.chord(beat + offset, .35, chord, BRASS, .23, .29)
            score.drum(beat + offset, "snare", .39, .25)
        voice = REED if bar == 5 else BRASS
        score.phrase(bar, phrase, voice, .38, .30)
        score.drum(beat, "march", .59, .25)
        score.drum(beat + 2, "march", .48, .25)
        for offset in (1.5, 2.75):
            score.drum(beat + offset, "snare", .16, .22)
        if bar in (3, 7, 11):
            for offset, gain in ((3.25, .20), (3.50, .26), (3.75, .39)):
                score.drum(beat + offset, "snare", gain, .27)
    return score


def fog_march():
    score = Loop(84, 8, 40)
    harmony = (
        ("D3 A3 Eb4", "D2"), ("D3 A3 F4", "D2"),
        ("Eb3 Bb3 E4", "Eb2"), ("Eb3 A3 Eb4", "Eb2"),
        ("F3 C4 Gb4", "F2"), ("F3 Bb3 E4", "F2"),
        ("Eb3 A3 Db4", "Eb2"), ("D3 Ab3 C#4", "D2"),
    )
    exchanges = (
        ((.25, .77, "D3"), (1.25, .47, "Eb3"), (2, 1.32, "A2")),
        ((.50, .62, "A4"), (1.5, .41, "Bb4"), (2.5, .90, "E4")),
        ((.25, .77, "Eb3"), (1.25, .47, "E3"), (2, 1.32, "Bb2")),
        ((.50, .62, "Bb4"), (1.5, .41, "A4"), (2.5, .90, "Eb4")),
        ((.25, .65, "F3"), (1.25, .47, "Gb3"), (2, 1.35, "C3")),
        ((.50, .62, "C5"), (1.5, .41, "Db5"), (2.5, .90, "G4")),
        ((.25, .62, "Eb3"), (1.25, .47, "Db3"), (2, 1.22, "A2")),
        ((.50, .62, "Ab4"), (1.5, .41, "A4"), (2.5, .98, "Eb4")),
    )
    for bar, ((chord, pedal), phrase) in enumerate(zip(harmony, exchanges)):
        beat = 4 * bar
        score.chord(beat - .18, 3.82, chord, PAD, .24, .45)
        score.note(beat - .08, 3.62, pedal, ORGAN, .16, .34)
        if bar % 2 == 0:
            score.phrase(bar, phrase, BRASS, .39, .43, .14)
        else:
            score.phrase(bar, phrase, GLASS, .31, .48, .32)
        for offset, gain in ((0, .53), (1, .31), (2, .44), (3, .33)):
            score.drum(beat + offset, "march", gain, .38)
        for offset in (1.05, 3.05):
            score.drum(beat + offset, "brush", .17, .46)
    return score


def dumplings():
    score = Loop(114, 8, 41)
    # Lopsided bass and saucepan-like taps under a short comic reed line.
    harmony = (
        ("D2 A2", "F3 A3 D4"), ("Eb2 Bb2", "G3 Bb3 Eb4"),
        ("D2 A2", "F3 Ab3 C4"), ("A1 E2", "G3 Bb3 C#4"),
        ("Bb1 F2", "F3 Ab3 D4"), ("G2 D3", "G3 Bb3 E4"),
        ("D2 Ab2", "F3 Ab3 D4"), ("A1 E2", "G3 Bb3 C#4"),
    )
    melody = (
        ((.25, .48, "D4"), (.83, .22, "F4"), (1.5, .47, "Ab4"), (2.75, .32, "A4"), (3.3, .46, "D5")),
        ((0, .64, "Bb4"), (1.25, .21, "G4"), (1.75, .47, "Eb4"), (3.2, .40, "E4")),
        ((.25, .46, "F4"), (.83, .22, "Ab4"), (1.5, .47, "C5"), (2.75, .48, "Ab4")),
        ((0, .33, "Bb4"), (.5, .35, "A4"), (1.5, .56, "E4"), (2.75, .42, "C#4")),
        ((.25, .48, "D5"), (.83, .22, "F5"), (1.5, .47, "Ab5"), (2.75, .32, "F5"), (3.3, .46, "D5")),
        ((0, .67, "E5"), (1.25, .21, "Bb4"), (1.75, .47, "G4"), (3.2, .46, "E4")),
        ((.25, .46, "F4"), (.83, .22, "Ab4"), (1.5, .47, "D5"), (2.75, .59, "F5")),
        ((0, .41, "E5"), (.5, .35, "Bb4"), (1.5, .62, "A4"), (3.4, .36, "C#5")),
    )
    for bar, ((bass, chord), phrase) in enumerate(zip(harmony, melody)):
        beat = 4 * bar
        root, fifth = bass.split()
        score.note(beat, .55, root, BASS, .34)
        score.note(beat + 2.5, .39, fifth, BASS, .28)
        for offset in (1, 2, 3.25):
            score.chord(beat + offset, .22, chord, LUTE, .32, .22)
        score.phrase(bar, phrase, REED, .40, .25)
        score.drum(beat, "kick", .27)
        score.drum(beat + 1.04, "wheel", .19, .23)
        score.drum(beat + 2.5, "brush", .25)
        score.drum(beat + 3.77, "tick", .15)
    return score


def mine_workers():
    score = Loop(96, 8, 42)
    # A swaggering low riff alternates with the workers' higher answer.
    harmony = (
        ("E2 G2 Bb2 B2", "E3 B3 D4"), ("E2 G2 A2 B2", "G3 B3 E4"),
        ("C2 E2 G2 Bb2", "C4 E4 G4"), ("B1 D2 F#2 A2", "A3 D#4 F#4"),
        ("E2 G2 Bb2 B2", "E3 B3 D4"), ("G2 Bb2 B2 D3", "G3 Bb3 D4"),
        ("A2 C3 E3 G3", "A3 C4 E4"), ("B1 D2 F#2 B2", "A3 D#4 F#4"),
    )
    parts = (
        ((0, .34, "E3"), (.75, .42, "G3"), (1.75, .31, "Bb3"), (2.5, .64, "B3")),
        ((0, .82, "B4"), (1.25, .52, "G4"), (2, 1.32, "E4")),
        ((0, .36, "C3"), (.75, .39, "E3"), (1.75, .31, "G3"), (2.5, .60, "Bb3")),
        ((0, .72, "F#4"), (1, .61, "A4"), (2, 1.46, "D#4")),
        ((0, .34, "E3"), (.75, .42, "G3"), (1.75, .31, "Bb3"), (2.5, .64, "E4")),
        ((0, .82, "D5"), (1.25, .52, "Bb4"), (2, 1.32, "G4")),
        ((0, .36, "A3"), (.75, .39, "C4"), (1.75, .31, "E4"), (2.5, .60, "G4")),
        ((0, .72, "F#4"), (1, .59, "A4"), (2, .76, "B4"), (3, .71, "D#5")),
    )
    for bar, ((bass, chord), phrase) in enumerate(zip(harmony, parts)):
        beat = 4 * bar
        for offset, pitch in zip((0, 1.5, 2.25, 3.5), bass.split()):
            score.note(beat + offset, .36, pitch, BASS, .39)
        for offset in (.75, 2.75):
            score.chord(beat + offset, .28, chord, GUITAR, .31, .23)
        if bar % 2:
            score.phrase(bar, phrase, REED, .37, .35, .18)
            score.chord(beat, 3.2, chord, ORGAN, .19, .32)
        else:
            score.phrase(bar, phrase, BRASS, .40, .21)
        for offset, gain in ((0, .48), (1.5, .22), (2.25, .36)):
            score.drum(beat + offset, "march", gain, .24)
        for offset in (1, 3):
            score.drum(beat + offset, "snare", .30, .20)
            score.drum(beat + offset + .17, "rail", .21, .37)
    return score


def chariot_race():
    score = Loop(152, 12, 43)
    harmony = (
        ("D2 A2", "D4 F4 A4"), ("D2 A2", "D4 F4 A4"),
        ("Bb1 F2", "D4 F4 Bb4"), ("C2 G2", "C4 E4 G4"),
        ("D2 A2", "D4 F4 A4"), ("F2 C3", "C4 F4 A4"),
        ("G2 D3", "D4 G4 Bb4"), ("A1 E2", "C#4 E4 A4"),
        ("Bb1 F2", "D4 F4 Bb4"), ("G2 D3", "D4 G4 Bb4"),
        ("A1 E2", "C#4 E4 A4"), ("A1 E2", "C#4 E4 G4"),
    )
    fanfare = (
        ((0, .69, "D5"), (1, .28, "F5"), (1.5, .39, "A5"), (2.5, 1.06, "D6")),
        ((0, .58, "A5"), (.75, .27, "G5"), (1.25, .69, "F5"), (2.5, .83, "D5")),
        ((0, .72, "Bb4"), (1, .29, "D5"), (1.5, .55, "F5"), (2.5, 1.07, "Bb5")),
        ((0, .62, "G5"), (.75, .29, "E5"), (1.5, .60, "G5"), (3, .68, "C6")),
        ((0, .65, "D6"), (1, .36, "A5"), (1.5, .56, "F5"), (2.75, .82, "D5")),
        ((0, .71, "F5"), (1, .31, "A5"), (1.5, .45, "C6"), (2.5, 1.12, "A5")),
        ((0, .63, "Bb5"), (.75, .28, "A5"), (1.5, .57, "G5"), (2.75, .82, "D5")),
        ((0, .71, "E5"), (1, .28, "C#5"), (1.5, .49, "E5"), (2.5, 1.07, "A5")),
        ((0, .68, "Bb5"), (1, .32, "F5"), (1.5, .55, "Bb5"), (2.5, 1.08, "D6")),
        ((0, .67, "G5"), (1, .32, "Bb5"), (1.5, .48, "D6"), (2.5, 1.12, "G6")),
        ((0, .67, "E6"), (1, .31, "C#6"), (1.5, .55, "A5"), (2.5, 1.09, "E5")),
        ((0, .69, "G5"), (1, .32, "E5"), (1.5, .60, "C#5"), (3.25, .43, "A4")),
    )
    for bar, ((bass, chord), phrase) in enumerate(zip(harmony, fanfare)):
        beat = 4 * bar
        root, fifth = bass.split()
        for offset in (0, 2):
            score.note(beat + offset, .54, root, BASS, .35)
            score.note(beat + offset + .75, .26, fifth, BASS, .24)
            score.drum(beat + offset, "march", .47)
        for offset in (1, 3):
            score.chord(beat + offset, .44, chord, BRASS, .27, .26)
            score.drum(beat + offset, "snare", .29, .20)
        for offset in range(4):
            score.drum(beat + offset + .5, "rail", .18)
            score.drum(beat + offset + .75, "wheel", .21, .22)
        score.phrase(bar, phrase, BRASS, .43, .28, .12)
    return score


def dark_echo():
    score = Loop(68, 8, 44)
    # Slower, lower fragments of the first three cues over a shared pedal.
    harmony = (
        "D3 A3 Eb4", "D3 A3 F4", "D3 Ab3 C4", "D3 G3 C#4",
        "D3 Bb3 E4", "D3 A3 Eb4", "D3 Bb3 C#4", "D3 Ab3 E4",
    )
    memories = (
        ((.5, 1, "A3"), (1.65, 1.14, "D4"), (3, .63, "C4")),  # Mausoleum
        ((1.25, .66, "Bb3"), (2.4, 1.10, "A3")),
        ((.68, .47, "G3"), (1.45, .47, "E3"), (2.23, .95, "C4")),  # Red Square
        ((.85, .55, "A3"), (2.55, .81, "G3")),
        ((.75, .85, "E3"), (1.8, .53, "G3"), (2.65, 1.03, "B3")),  # Future Mushroom
        ((.42, .94, "C#4"), (2.0, .85, "F#3")),
        ((.7, .74, "A3"), (2.25, 1.02, "D4")),
        ((.6, .68, "Ab3"), (1.62, .68, "A3"), (2.7, .80, "Eb4")),
    )
    for bar, (chord, phrase) in enumerate(zip(harmony, memories)):
        beat = 4 * bar
        score.chord(beat - .28, 4.12, chord, PAD, .22, .58)
        score.note(beat - .08, 3.93, "D2", ORGAN, .14, .32)
        score.phrase(bar, phrase, ORGAN, .26, .36, .75)
        for offset in (0, 2):
            score.drum(beat + offset, "pulse", .54, .24)
            score.drum(beat + offset + .30, "pulse", .28, .29)
        score.drum(beat + 3.35, "brush", .09, .52)
    return score


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("destination", metavar="DEST", type=Path, help="existing output directory")
    args = parser.parse_args()
    if not args.destination.is_dir():
        parser.error("DEST must be an existing directory")
    cues = (mausoleum, red_square, future_mushroom, railway_station, roof_ride,
            moving_carriage, petersburg_march, fog_march, dumplings, mine_workers,
            chariot_race, dark_echo)
    for index, cue in enumerate(cues, 1):
        samples = cue().pcm()
        destination = args.destination / f"g1_music{index}.wav"
        with destination.open("wb") as stream, wave.open(stream, "wb") as output:
            output.setparams((1, 2, RATE, samples.size, "NONE", "not compressed"))
            output.writeframes(samples.tobytes())


if __name__ == "__main__":
    main()
