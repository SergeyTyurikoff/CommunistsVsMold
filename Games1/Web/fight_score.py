"""Print six short original boss loops into the Unity Resources directory."""
from pathlib import Path
import sys
import wave
from score import Loop, RATE, BASS, PAD, ORGAN, REED, BRASS, GUITAR, KEYS, GLASS

# Each refrain has its own pitch set, phrasing, percussion and answer.
SCORES = {
    4: (128, BRASS, "D2 D2 Bb1 A1", "D4 F4 A4 C5 Bb4 A4 F4 E4", (0, .75, 1, 2.5), "march"),
    5: (166, GUITAR, "E2 G2 F2 B1", "B3 E4 G4 E4 F4 E4 C4 B3", (0, .5, 1.5, 2, 2.75, 3.5), "wheel"),
    9: (146, REED, "A1 Bb1 D2 E2", "A4 Bb4 C#5 D5 E5 F5 D5 C#5", (.25, 1, 1.5, 2.75, 3), "brush"),
    10: (104, KEYS, "F2 Db2 Eb2 C2", "F4 C4 Ab4 F4 Eb4 G4 Ab4 C5", (0, .75, 1.75, 3.25), "snare"),
    11: (151, ORGAN, "C2 Ab1 F2 G1", "C4 Eb4 G4 Ab4 B4 C5 Eb5 D5", (0, .5, 1, 1.5, 2.5, 3), "rail"),
    12: (82, GLASS, "D2 D2 Eb2 A1", "D4 E4 F4 A4 Ab4 F4 E4 D4", (0, 1.5, 2.5), "pulse")
}


def fight(index):
    bpm, lead, roots, motif, steps, drum = SCORES[index]
    loop = Loop(bpm, 8, 1510 + index)
    melody = motif.split()
    for bar, root in enumerate(roots.split() * 2):
        start = 4 * bar
        answer = bar >= 4
        loop.note(start, 3.9, root[0:-1] + str(int(root[-1])+1), PAD, .115, .45)
        for i, t in enumerate(steps):
            pitch = (i + bar * 2) % 8
            if answer:
                pitch = 7 - pitch
            loop.note(start+t, .52 if i == 0 else .32, melody[pitch], lead, .23, .29, .21)
            if answer and i % 2 == 0:
                loop.note(start+t+.38, .44, melody[(pitch+2)%8], KEYS if index!=12 else PAD, .116, .42)
        for beat in (0, 2.5) if index in (10,12) else (0, 1.5, 2, 3.5):
            loop.note(start+beat, .42, root, BASS, .28)
            loop.drum(start+beat, "pulse" if index==12 else "kick", .43)
        for tick in (1, 3):
            loop.drum(start+tick, drum, .42)
            if index != 12:
                loop.drum(start+tick+.5, "tick", .15)
        if bar in (3, 7):
            for i in range(3):
                loop.drum(start+3.25+.25*i, drum, .15+.08*i)
    return loop.pcm()


if __name__ == "__main__":
    for number in SCORES:
        dest = Path(sys.argv[1]) / f"g1_fight{number}.wav"
        samples = fight(number)
        with wave.open(str(dest), "wb") as stream:
            stream.setparams((1, 2, RATE, samples.size, "NONE", "not compressed"))
            stream.writeframes(samples.tobytes())
        print(dest.name, round(samples.size/RATE, 1), max(abs(samples)))
