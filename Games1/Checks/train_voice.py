"""Fit and render offline. Usage: python train_voice.py training originals converted
training: mono 12 kHz archival speech WAVs. originals: 24 kHz iteration 40 game lines.
Requires numpy, scipy, praat-parselmouth 0.4.7. Never mixes source recordings into dialogue.
"""
from pathlib import Path
import sys
import numpy as np
from scipy import signal, ndimage
from scipy.io import wavfile
import parselmouth as pm
from parselmouth.praat import call

BANDS = np.array([185, 265, 360, 480, 610, 770, 930, 1100, 1300, 1520, 1740,
                  1970, 2220, 2490, 2780, 3090, 3450, 3850, 4300])
MOLD = {13, 30, 31, 32, 35, 37, 39, 41, 47, 49, 50}


def features(x, fs):
    # Cepstral envelope, with the pitch harmonics smoothed out.
    n = fs // 25
    f, t, z = signal.stft(x, fs, nperseg=n, noverlap=n - fs // 100)
    energy = np.sum(abs(z)**2, axis=0)
    env = 10 * np.log10(ndimage.gaussian_filter1d(abs(z)**2, 4, axis=0) + 1e-11)
    db = env[np.round(BANDS / 25).astype(int)].T
    return db - db.mean(axis=1, keepdims=True), energy, f, t, z


def voiced(path):
    fs, data = wavfile.read(path)
    x = data / 32768.
    assert data.dtype == np.int16 and x.ndim == 1 and fs in (12000, 24000)
    x = signal.sosfilt(signal.butter(3, [150, 4400], fs=fs, btype="bandpass", output="sos"), x)
    pitch = pm.Sound(x, fs).to_pitch_ac(.01, 82, pitch_ceiling=320)
    env, e, _, t, _ = features(x, fs)
    index = np.rint(pitch.xs() * 100).astype(int)
    a = pitch.selected_array
    ok = (a["frequency"] > 0) & (a["strength"] > .57) & (e[index] > np.quantile(e, .9) * .075)
    return np.c_[np.log2(a["frequency"][ok]), env[index[ok]]]


def power(c, exponent):
    w, v = np.linalg.eigh(c)
    return (v * np.maximum(.001, w)**exponent) @ v.T


def fit(source, archive):
    # Equal weight per speech, irrespective of length or restoration quality.
    x = np.concatenate([voiced(p) for p in source])
    raw, ys = [], []
    for path in archive:
        y = voiced(path)
        assert len(y) >= 300, path
        print(path.name, len(y), np.round(2**np.quantile(y[:, 0], [.1,.5,.9])), flush=True)
        raw.append(y)
        ys.append(y[np.linspace(0, len(y)-1, 1500).astype(int)])
    y = np.concatenate(ys)
    # Regularized optimal linear transport between unpaired log-spectral distributions.
    def cov(a):
        return np.cov(a[:, 1:].T) + np.eye(len(BANDS)) * 8
    s, d = cov(x), cov(y)
    h, inv = power(s, .5), power(s, -.5)
    warp = inv @ power(h @ d @ h, .5) @ inv
    fq = np.array([np.quantile(a[:, 0], [.1,.5,.9]) for a in (x,y)])
    print("Source and archive F0 quantiles", np.round(2**fq, 1))
    # Estimate typical pitch excursions over a syllable independently of disc speed.
    def excursion(a):
        return np.median(np.abs(a[12:,0] - a[:-12,0]))
    emphasis = np.clip(np.median([excursion(a) for a in raw])/excursion(x), .99, 1.42)
    return dict(emphasis=emphasis, warp=warp, mu=x[:, 1:].mean(0), target=y[:, 1:].mean(0), fq=fq)


def render(path, out, model, mold=False):
    fs, data = wavfile.read(path)
    assert fs == 24000 and data.ndim == 1
    x = data / 32768.
    # PSOLA preserves timing, consonants and each individual phrase contour.
    # Undo the sped-up formants baked into the original takes.
    rate = .948 if not mold else .965
    m = call(pm.Sound(x, fs*rate), "To Manipulation", .01, 77, 335)
    tier = call(m, "Extract pitch tier")
    old, new = model["fq"]
    center = old[1]
    slope = model["emphasis"]
    shift = np.clip((new[1]-center)*.92, -.28, .53) - (.11 if mold else 0)
    center += np.log2(rate)
    shift -= np.log2(rate)
    call(tier, "Formula", f"min(317, max(81, 2^({center+shift} + (log2(self)-{center})*{slope})))")
    call([tier, m], "Replace pitch tier")
    duration = call(m, "Extract duration tier")
    call(duration, "Add point", .01, rate)
    call([duration, m], "Replace duration tier")
    synthesized = call(m, "Get resynthesis (overlap-add)")
    changed = synthesized.resample(fs).values[0]
    changed = np.pad(changed, (0,max(0,len(x)-len(changed))))[:len(x)]
    db, e, f, t, z = features(changed, fs)
    mapped = (db-model["mu"]) @ model["warp"] + model["target"]
    # Bound adaptation in sibilants and low-energy frames. Leave high frequencies intact.
    amount = np.clip(e/(np.quantile(e, .90)*.17+1e-9), .1, 1)
    delta = ndimage.gaussian_filter((mapped-db)*amount[:, None], (1.3, .7))
    gain = np.array([np.interp(f, BANDS, np.clip(row*.82, -11, 8), right=0) for row in delta])
    y = signal.istft(z * 10**(gain.T/20), fs, nperseg=960, noverlap=720)[1][:len(x)]
    y *= np.linalg.norm(x)/max(1e-6, np.linalg.norm(y))
    y = np.tanh(y*1.17)*.90
    y[:100] *= np.linspace(0,1,100)
    y[-160:] *= np.linspace(1,0,160)
    assert len(y) == len(x) and np.isfinite(y).all()
    wavfile.write(out/path.name, fs, (y*32767).astype('<i2'))


if __name__ == "__main__":
    train, src, dest = map(Path, sys.argv[1:4])
    dest.mkdir(exist_ok=True)
    lines = [src/f"g1_line_{i:02}.wav" for i in range(51)]
    model = fit([p for i,p in enumerate(lines) if i not in MOLD], sorted(train.glob("*.wav")))
    np.savez(dest/"profile.npz", **model)
    for i,p in enumerate(lines):
        render(p, dest, model, i in MOLD)
