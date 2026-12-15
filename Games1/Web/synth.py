"""Render original arcade foley with Python's standard library.

Usage: python synth.py OUTPUT_DIRECTORY
"""

from array import array
import math
from pathlib import Path
import random
import sys
import wave


RATE = 24_000
LIMIT = 1_800_000
TAU = 2 * math.pi


class Effect:
    def __init__(self, duration, seed):
        self.mix = [0.0] * round(duration * RATE)
        self.random = random.Random(seed)

    def _layer(self, start, duration, gain, attack, decay):
        offset = round(start * RATE)
        count = round(duration * RATE)
        attack_samples = max(1, round(attack * RATE))
        tail_samples = max(1, min(round(.014 * RATE), count // 4))
        for i in range(min(count, len(self.mix) - offset)):
            edge = min(1.0, i / attack_samples, (count - 1 - i) / tail_samples)
            yield offset + i, i / count, gain * edge * math.exp(-decay * i / count)

    def tone(self, start, duration, gain, f0, f1, *, color=0, wobble=0,
             attack=.004, decay=3):
        phase = 0.0
        sin = math.sin
        for index, t, level in self._layer(start, duration, gain, attack, decay):
            phase += TAU / RATE * f0 * (f1 / f0) ** t
            bend = wobble * sin(.73 * phase)
            signal = sin(phase + bend)
            signal += color * (.68 * sin(2 * phase) + .32 * sin(3 * phase))
            self.mix[index] += level * signal

    def noise(self, start, duration, gain, low, high, *, end=None,
              attack=.002, decay=4):
        upper = lower = 0.0
        slow = 1 - math.exp(-TAU * low / RATE)
        fast = 1 - math.exp(-TAU * high / RATE)
        finish = fast if end is None else 1 - math.exp(-TAU * end / RATE)
        draw = self.random.random
        for index, t, level in self._layer(start, duration, gain, attack, decay):
            white = 2 * draw() - 1
            upper += (fast + (finish - fast) * t) * (white - upper)
            lower += slow * (upper - lower)
            self.mix[index] += level * (upper - lower)

    def pcm(self, peak):
        maximum = max(map(abs, self.mix))
        scale = peak * 32767 / maximum
        samples = array("h", (round(value * scale) for value in self.mix))
        if sys.byteorder == "big":
            samples.byteswap()
        return samples.tobytes()


def pistol(fx):
    # A bright enamel snap and a tiny ringing return.
    fx.noise(0, .058, 1, 770, 6800, end=1900)
    fx.tone(0, .091, .7, 620, 143, color=.7, wobble=.8)
    fx.tone(.018, .101, .19, 2320, 1740, decay=5)


def mosin(fx):
    # A single long brass-like sweep with two parts to the release.
    fx.noise(0, .16, 1, 150, 4900, end=540)
    fx.tone(.003, .26, .8, 278, 53, color=.81, wobble=.6)
    fx.tone(.033, .264, .25, 830, 295, wobble=1.6, decay=4)
    fx.noise(.104, .082, .32, 880, 4000, end=1600, decay=6)


def obrez(fx):
    # Three staggered, gritty bursts over one short low punch.
    for delay, gain, pitch in ((0, 1, 164), (.018, .72, 131), (.044, .48, 96)):
        fx.noise(delay, .095, gain, 240, 4200, end=860)
        fx.tone(delay, .147, gain * .48, pitch, 52, color=.86, wobble=1.4)
    fx.tone(.061, .128, .15, 1120, 460, decay=5)


def walk(fx):
    fx.tone(0, .085, .68, 148, 79, color=.33)
    fx.noise(.005, .081, .67, 270, 2450, end=710)
    fx.noise(.047, .057, .32, 760, 4200, decay=5)


def run(fx):
    fx.tone(0, .089, .8, 226, 86, color=.61)
    fx.noise(0, .069, .81, 390, 3500, end=1200)
    fx.tone(.046, .075, .26, 370, 215, wobble=.7)
    fx.noise(.047, .065, .31, 960, 3800, end=1300)


def jump(fx):
    fx.tone(0, .146, .72, 241, 770, color=.44, wobble=.67, attack=.012)
    fx.tone(.047, .117, .26, 610, 1120, attack=.009)
    fx.noise(0, .071, .45, 490, 2600, end=4500)


def land(fx):
    fx.tone(0, .139, .83, 169, 57, color=.36, decay=4)
    fx.noise(0, .127, .71, 150, 3000, end=590)
    fx.noise(.068, .092, .27, 540, 2650, end=1300)


def slide(fx):
    fx.noise(0, .325, .89, 190, 5600, end=530, attack=.016, decay=2)
    fx.tone(.009, .235, .31, 240, 61, color=.75, wobble=1.65)
    for delay in (.066, .118, .177):
        fx.noise(delay, .079, .32, 1100, 4500, end=1850, decay=5)


def dash(fx):
    fx.tone(0, .145, .55, 121, 1040, color=.44, wobble=.9, attack=.008)
    fx.noise(.009, .164, .88, 490, 7800, end=1760, attack=.024, decay=2.2)
    fx.tone(.071, .129, .42, 640, 111, color=.33, decay=4)


def water(fx):
    for delay, start, end in ((0, 390, 755), (.049, 580, 1120), (.099, 817, 1540)):
        fx.tone(delay, .093, .52, start, end, wobble=.54, decay=3.8)
        fx.noise(delay, .045, .18, 320, 3200, end=1640)
    fx.tone(.12, .148, .22, 1260, 1235, decay=4)


def coin(fx):
    for delay, pitch, gain in ((0, 1120, .75), (.055, 1812, .54)):
        fx.tone(delay, .16, gain, pitch, pitch * .992, decay=4)
        fx.tone(delay, .104, .21, pitch * 2.67, pitch * 2.59, decay=6)
    fx.noise(0, .032, .31, 1450, 7900)


def courier(fx):
    fx.tone(0, .188, .58, 950, 210, color=.65, wobble=1.26)
    fx.noise(.005, .207, .74, 410, 4100, end=1580, attack=.01, decay=2.8)
    for delay, pitch in ((.035, 188), (.094, 174), (.147, 146)):
        fx.tone(delay, .075, .46, pitch, 67, color=.55, decay=4)


def spore(fx):
    fx.noise(0, .091, .74, 330, 4900, end=900)
    fx.tone(.007, .163, .65, 280, 550, wobble=1.8)
    fx.tone(.069, .226, .48, 760, 245, color=.35, wobble=1.05, decay=2.8)
    fx.tone(.119, .151, .22, 430, 210, wobble=1.2)


def brute(fx):
    fx.tone(0, .242, .91, 131, 43, color=.85, wobble=.57)
    fx.noise(0, .161, .9, 110, 3400, end=520)
    fx.tone(.069, .252, .38, 72, 43, color=.48, decay=2.6)
    for delay in (.093, .146, .223):
        fx.noise(delay, .082, .28, 380, 2400, end=780, decay=5)


def foe_hit(fx):
    fx.tone(0, .111, .72, 326, 115, color=.82, wobble=.88, decay=4)
    fx.noise(0, .095, .85, 440, 4700, end=830)


def foe_down(fx):
    fx.tone(0, .22, .72, 427, 85, color=.72, wobble=1.65, decay=2.4)
    fx.tone(.152, .17, .58, 119, 49, color=.5, decay=3.6)
    fx.noise(.148, .215, .71, 170, 3900, end=540)


def player_hit(fx):
    fx.tone(0, .138, .66, 502, 185, color=.83, wobble=1.13)
    fx.tone(.044, .162, .46, 267, 129, color=.55)
    fx.noise(0, .116, .71, 260, 4400, end=1050)


def player_down(fx):
    for delay, pitch in ((0, 470), (.104, 351), (.206, 232)):
        fx.tone(delay, .25, .65, pitch, pitch * .79, color=.62, wobble=.48)
    fx.tone(.256, .304, .45, 128, 45, color=.43, decay=2)
    fx.noise(.269, .211, .43, 210, 2300, end=470)


def growl(fx):
    fx.tone(0, .438, .78, 73, 52, color=.86, wobble=1.9, attack=.041, decay=1.8)
    fx.tone(.036, .379, .52, 124, 81, color=.74, wobble=1.4, attack=.036, decay=2.5)
    fx.noise(.019, .396, .72, 190, 1940, end=720, attack=.052, decay=2)
    fx.tone(.183, .224, .29, 300, 158, wobble=1.2, attack=.033)


def oil(fx):
    fx.noise(0, .279, .88, 160, 5300, end=620, decay=3.2)
    for delay, pitch in ((.009, 227), (.067, 148), (.123, 194), (.202, 117)):
        fx.tone(delay, .131, .6, pitch, pitch * .39, wobble=1.35, decay=3.5)


def victory(fx):
    fx.noise(0, .264, .9, 75, 4700, end=430)
    fx.tone(0, .31, .75, 160, 44, color=.75, wobble=.8, decay=2.8)
    # A rising five-note motif resolves into a glassy suspended chord.
    for delay, pitch in ((.114, 294), (.236, 392), (.346, 440), (.469, 587), (.576, 784)):
        fx.tone(delay, .32, .52, pitch, pitch * .999, color=.37, decay=2.6)
        fx.tone(delay, .174, .23, pitch * 2.53, pitch * 2.51, decay=5)
    for pitch in (294, 440, 587, 659):
        fx.tone(.579, .591, .17, pitch, pitch, attack=.038, decay=2.3)


# Duration in seconds, peak amplitude, and the synthesis recipe.
EFFECTS = {
    "g1_pistol": (.13, .80, pistol),
    "g1_mosin": (.31, .88, mosin),
    "g1_obrez": (.21, .85, obrez),
    "g1_walk": (.11, .38, walk),
    "g1_run": (.13, .47, run),
    "g1_jump": (.17, .63, jump),
    "g1_land": (.17, .60, land),
    "g1_slide": (.33, .61, slide),
    "g1_dash": (.21, .70, dash),
    "g1_water": (.28, .62, water),
    "g1_coin": (.22, .55, coin),
    "g1_courier_dash": (.22, .65, courier),
    "g1_spore": (.30, .67, spore),
    "g1_brute_slam": (.33, .81, brute),
    "g1_foe_hit": (.12, .62, foe_hit),
    "g1_foe_down": (.37, .70, foe_down),
    "g1_player_hit": (.21, .73, player_hit),
    "g1_player_down": (.57, .81, player_down),
    "g1_boss_growl": (.45, .77, growl),
    "g1_boss_oil": (.34, .68, oil),
    "g1_boss_victory": (1.18, .89, victory),
}


def render(name):
    duration, peak, recipe = EFFECTS[name]
    effect = Effect(duration, name)
    recipe(effect)
    return effect.pcm(peak)


def write_wav(destination, pcm):
    with wave.open(destination, "wb") as stream:
        stream.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        stream.writeframes(pcm)


def main(output):
    total = sum(44 + 2 * round(duration * RATE) for duration, _, _ in EFFECTS.values())
    if total > LIMIT:
        raise ValueError(f"WAV output would exceed {LIMIT} bytes")
    output.mkdir(parents=True, exist_ok=True)
    for name in EFFECTS:
        write_wav(str(output / f"{name}.wav"), render(name))


if __name__ == "__main__":
    if len(sys.argv) != 2:
        raise SystemExit("Usage: python synth.py OUTPUT_DIRECTORY")
    main(Path(sys.argv[1]))
