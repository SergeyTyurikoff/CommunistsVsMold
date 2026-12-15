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
def roof_knock(fx):
    for t in (0, .185):
        fx.noise(t, .062, .42, 320, 3500, decay=7)
        fx.tone(t, .215, .72, 232, 161, color=.38, decay=6)
        fx.tone(t, .25, .16, 565, 543, decay=4)


def roof_whistle(fx):
    fx.noise(0, .84, .19, 800, 3600, end=720, attack=.03, decay=2)
    for f in (466, 590):
        fx.tone(.02, .78, .35, f, f*.53, attack=.05, color=.22, decay=1.5)


def roof_wind(fx):
    fx.noise(0, 2.45, .55, 74, 1285, end=248, attack=.45, decay=1.6)
    fx.noise(.43, 1.65, .25, 480, 1520, end=810, attack=.25, decay=2)


def ticket(fx):
    for delay, gain, pitch in ((0, .84, 1340), (.126, 1, 960)):
        fx.noise(delay, .064, gain, 620, 6400, end=2350, decay=6)
        fx.tone(delay, .077, gain * .57, pitch, pitch * .72, color=.36, decay=6)
        fx.tone(delay + .006, .054, gain * .40, 290, 177, color=.46, decay=6)
    for delay, gain in ((.202, .56), (.244, .43), (.279, .32), (.307, .22), (.332, .15)):
        fx.noise(delay, .045, gain, 470, 4700, end=1700, decay=5)
        fx.tone(delay, .051, gain * .34, 790, 528, decay=5)


def gust(fx):
    fx.noise(0, .84, 1, 95, 5600, end=380, attack=.035, decay=3.0)
    fx.noise(.026, .69, .85, 530, 8200, end=1450, attack=.049, decay=4)
    fx.noise(.069, .70, .62, 42, 950, end=200, attack=.065, decay=2.8)
    fx.noise(.25, .48, .29, 250, 3100, end=780, attack=.060, decay=2.6)


def fog(fx):
    fx.noise(0, 2.57, .75, 920, 5900, end=1750, attack=.36, decay=2.6)
    fx.noise(.18, 2.32, .70, 130, 1300, end=340, attack=.61, decay=1.9)
    fx.tone(.05, 2.47, .24, 81, 57, color=.52, wobble=.53, attack=.46, decay=2.3)
    fx.tone(.11, 2.31, .19, 84, 60, color=.41, wobble=.67, attack=.57, decay=2.4)
    fx.tone(.64, 1.85, .09, 207, 108, wobble=.82, attack=.51, decay=2.1)


def steps(fx):
    for step, gain in enumerate((.27, .38, .52, .66, .82, 1)):
        beat = .52 * step
        fx.tone(beat, .31, gain, 106, 38, color=.38, decay=3.1)
        fx.noise(beat, .22, gain * .83, 86, 1870, end=410, decay=3.7)
        fx.tone(beat + .016, .25, gain * .48, 71, 34, color=.31, decay=3.3)
        fx.noise(beat + .029, .21, gain * .42, 220, 3200, end=630, decay=4.2)


def wheel(fx):
    fx.noise(0, .56, .64, 230, 2500, end=700, attack=.040, decay=2.3)
    for delay, start, end, gain in ((.026, 490, 920, .61),
                                    (.181, 970, 580, .46),
                                    (.337, 690, 440, .33)):
        fx.tone(delay, .23, gain, start, end, color=.67, wobble=1.3,
                attack=.027, decay=2.4)
        fx.noise(delay, .075, gain, 510, 4200, end=1500, decay=5)


def pulse(fx):
    for delay, pitch, gain in ((0, 76, 1), (.19, 62, .60)):
        fx.tone(delay, .27, gain, pitch, 44, color=.36, attack=.011, decay=4.5)
        fx.noise(delay, .105, gain * .33, 72, 560, end=210, attack=.008, decay=4)


def seed(fx):
    fx.noise(0, .045, 1, 950, 6900, end=2300, attack=.001, decay=7)
    fx.tone(.001, .051, .64, 1740, 710, color=.38, attack=.001, decay=7)
    fx.tone(.009, .063, .33, 470, 235, attack=.002, decay=6)


def breath(fx):
    fx.noise(0, .74, 1, 190, 2350, end=900, attack=.31, decay=1.1)
    fx.noise(.17, .50, .58, 630, 4000, end=1450, attack=.18, decay=1.6)
    fx.noise(.37, .39, .51, 135, 780, end=360, attack=.11, decay=2)


def strange(fx):
    for delay, pitch, filter_high, gain in ((0, 187, 1240, 1),
                                            (.29, 173, 820, .55),
                                            (.63, 154, 590, .34),
                                            (1.01, 131, 410, .20)):
        fx.tone(delay, .46, .74 * gain, pitch, pitch * .63, color=.46,
                wobble=2.4, attack=.044, decay=2.8)
        fx.tone(delay + .019, .43, .37 * gain, pitch * 1.47, pitch * .84,
                wobble=1.9, attack=.051, decay=2.5)
        fx.noise(delay, .43, gain, 100, filter_high, end=220, attack=.023, decay=2.6)


def rock(fx):
    # Original two-bar riff, with a chord still ringing when the cue cuts.
    for start, duration, root, gain in (
        (0, .39, 82.41, 1), (.50, .19, 82.41, .70), (.75, .41, 98.00, .90),
        (1.25, .19, 82.41, .72), (1.50, .38, 116.54, .93),
        (2, .38, 110.00, 1), (2.50, .19, 82.41, .70), (2.75, .42, 98.00, .89),
        (3.25, .19, 116.54, .80), (3.50, .90, 82.41, 1),
    ):
        for ratio, level in ((1, .83), (1.5, .61), (2, .37)):
            pitch = root * ratio
            fx.tone(start, duration, gain * level, pitch, pitch * .998,
                    color=.83, attack=.005, decay=1.3)
    fx.mix = [math.tanh(2.6 * sample) for sample in fx.mix]
    for start in (0, .75, 1.50, 2, 2.75, 3.50):
        fx.tone(start, .18, .73, 128, 43, color=.25, decay=4.3)
    for start in (.50, 1.50, 2.50, 3.50):
        fx.noise(start, .20, .79, 360, 5400, end=1900, decay=4.1)
        fx.tone(start, .12, .33, 210, 135, decay=4.3)
    for step in range(16):
        fx.noise(step * .25, .083, .26, 3700, 9950, end=5300, decay=5.1)
    fx.noise(3.50, .72, .43, 2200, 9500, end=4200, decay=1.8)
    # Keep the abrupt stop while smoothing the last few samples.
    cut_frames = round(.003 * RATE)
    for index in range(cut_frames):
        fx.mix[-cut_frames + index] *= 1 - index / (cut_frames - 1)


EFFECTS = {
    "g1_roof_knock": (.47, .77, roof_knock),
    "g1_roof_whistle": (.89, .64, roof_whistle),
    "g1_roof_wind": (2.5, .52, roof_wind),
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
    "g1_ticket": (.40, .72, ticket),
    "g1_gust": (.84, .72, gust),
    "g1_fog": (2.60, .58, fog),
    "g1_steps": (2.93, .81, steps),
    "g1_wheel": (.58, .62, wheel),
    "g1_pulse": (.46, .67, pulse),
    "g1_seed": (.075, .58, seed),
    "g1_breath": (.78, .54, breath),
    "g1_strange": (1.49, .63, strange),
    "g1_rock": (4, .86, rock),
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
