"""Measures sounds without ears: length, level, loudness, how they rise and fall, where their energy lies, and the seam of a loop.

  python measure.py [part of a name ...] [--from FOLDER] [--json FILE]   (Blender's python, see synth.py)

Loudness follows ITU-R BS.1770-4 (K-weighting, 400 ms blocks, gates at -70 LUFS and 10 LU below). A sound shorter than a block has no
integrated loudness, so for every sound the loudest single block is given too (short), padded with silence: that is the number to
compare sounds by. True peak is read after four times oversampling. Both sound outputs of a mono clip are counted, as Unity plays it.

For a sound:  peak/true peak, crest, rise (time to the loudest 5 ms), lead (silence before it), tail (from the loudest moment to 30 dB
              less), low/mid/warn/high: share of energy below 250 Hz, 250-1000, 1000-4000 (where the warnings live) and above;
              centre: the middle of the spectrum in Hz; flat: 1 is noise, 0 a bare tone; dc; clicks: a first or last sample above -46 dB.
For a loop:   seam: step from the last sample to the first against the usual step; jump: change of level over the seam against the
              biggest elsewhere; colour: how far the spectra on both sides of the seam lie apart against the usual (over 1: heard);
              sides: likeness of left and right (1: mono); room: level at 1-4 kHz against the whole (LU);
              repeats: after how long the same music comes again; swing: loudness range between quiet and loud stretches (LU);
              held: share of the tones from 230 to 4000 Hz that stand instead of dying away; wail: share of those that stand and also
              wander in pitch (vibrato, slides, slow swaying), with how far (sway, cents): what the owner heard as wailing (N235)."""
import glob
import json
import os
import sys
import wave

import numpy as np

from synth import AUDIO


def read(path):
    with wave.open(path, "rb") as f:
        data = np.frombuffer(f.readframes(f.getnframes()), dtype="<i2").reshape(-1, f.getnchannels()) / 32768.0
        return data, f.getframerate()


def db(x):
    return 20 * np.log10(np.maximum(x, 1e-6))


def loudness(x, size):
    m = x.size // size
    return np.sqrt(np.mean(x[: m * size].reshape(m, size) ** 2, axis=1))


def k_weight(x, sr):
    """The two filters of BS.1770 (a shelf for the head, a cut for the lows), laid over the spectrum. One column per channel."""
    n = x.shape[0] + sr // 2
    z = np.exp(-2j * np.pi * np.fft.rfftfreq(n, 1 / sr) / sr)

    def biquad(kind, f0, q, gain=0.0):
        k = np.tan(np.pi * f0 / sr)
        if kind == "shelf":
            vh = 10 ** (gain / 20)
            vb = vh ** 0.4996667741545416
            a0 = 1 + k / q + k * k
            b = ((vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0)
        else:
            a0 = 1 + k / q + k * k
            b = (1.0, -2.0, 1.0)
        a = (1.0, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0)
        return (b[0] + b[1] * z + b[2] * z * z) / (a[0] + a[1] * z + a[2] * z * z)

    shape = biquad("shelf", 1681.974450955533, 0.7071752369554196, 3.999843853973347) * biquad("cut", 38.13547087602444, 0.5003270373238773)
    return np.fft.irfft(np.fft.rfft(x, n, axis=0) * shape[:, None], n, axis=0)[: x.shape[0]]


def blocks(data, sr, length=0.4, hop=0.1):
    """Loudness of each block (LUFS)."""
    y = k_weight(data, sr)
    if y.shape[1] == 1:
        y = np.repeat(y, 2, axis=1)
    size, step = int(length * sr), int(hop * sr)
    if y.shape[0] < size:
        y = np.vstack([y, np.zeros((size - y.shape[0], y.shape[1]))])
    total = np.vstack([np.zeros((1, y.shape[1])), np.cumsum(y ** 2, axis=0)])
    at = np.arange(0, y.shape[0] - size + 1, step)
    return -0.691 + 10 * np.log10(np.maximum(((total[at + size] - total[at]) / size).sum(axis=1), 1e-12))


def gated(levels):
    power = 10 ** ((levels + 0.691) / 10)
    loud = levels > -70
    if not loud.any():
        return -99.0
    limit = -0.691 + 10 * np.log10(power[loud].mean()) - 10
    return -0.691 + 10 * np.log10(power[loud & (levels > limit)].mean())


def true_peak(data):
    n = data.shape[0]
    high = 0.0
    for c in range(data.shape[1]):
        spec = np.fft.rfft(np.pad(data[:, c], (0, 256)))
        high = max(high, np.abs(np.fft.irfft(np.pad(spec, (0, (n + 256) * 2 + 1 - spec.size)), (n + 256) * 4)).max() * 4)
    return high


def shares(power, f):
    total = power.sum() + 1e-20
    return [float(power[(f >= a) & (f < b)].sum() / total) for a, b in ((0, 250), (250, 1000), (1000, 4000), (4000, 1e9))]


def colour(x, sr):
    """The spectrum in third octaves (dB)."""
    power = np.abs(np.fft.rfft(x * np.hanning(x.size))) ** 2
    f = np.fft.rfftfreq(x.size, 1 / sr)
    edges = 60 * 2 ** (np.arange(0, 24) / 3)
    return 10 * np.log10(np.array([power[(f >= a) & (f < b)].mean() if ((f >= a) & (f < b)).any() else 0 for a, b in zip(edges[:-1], edges[1:])]) + 1e-9)


def repeats(x, sr):
    """The first time after which the same music comes again (s), or the whole length."""
    hop = sr // 20
    m = x.size // hop
    frames = x[: m * hop].reshape(m, hop) * np.hanning(hop)
    spec = np.log(np.abs(np.fft.rfft(frames, axis=1))[:, 3:200] + 1e-3)
    spec = spec - spec.mean(axis=0)
    spec /= np.linalg.norm(spec, axis=1, keepdims=True) + 1e-9
    for lag in range(20 * 4, m // 2 + 1):
        if np.mean(np.sum(spec * np.roll(spec, -lag, axis=0), axis=1)) > 0.9:
            return lag / 20
    return x.size / sr


def follow(x, sr, low=230.0, high=4000.0):
    """The tones of the middle and high range, each followed for as long as it lasts: lists of (time s, Hz, strength)."""
    size, hop = 4096, 1024
    window = np.hanning(size)
    first, last = int(low * size / sr), int(high * size / sr)
    loudest = 1e-9
    living, done = [], []
    for i in range(max(0, (x.size - size) // hop + 1)):
        mag = np.abs(np.fft.rfft(x[i * hop : i * hop + size] * window))[first - 1 : last + 2]
        loudest = max(loudest * 0.999, mag.max())
        inner = mag[1:-1]
        at = np.nonzero((inner > mag[:-2]) & (inner >= mag[2:]) & (inner > 0.02 * loudest))[0] + 1
        at = at[np.argsort(-mag[at])][:24]
        a, b, c = (np.log(mag[at + d] + 1e-12) for d in (-1, 0, 1))
        freq = (at + first - 1 + 0.5 * (a - c) / (a - 2 * b + c - 1e-12)) * sr / size
        left = list(zip(freq, mag[at]))
        still = []
        for path in living:
            near = min(left, key=lambda p: abs(p[0] - path[-1][1]), default=None)
            if near is not None and abs(1200 * np.log2(near[0] / path[-1][1])) < 45:
                path.append((i * hop / sr, *near))
                left.remove(near)
                still.append(path)
            else:
                done.append(path)
        living = still + [[(i * hop / sr, *p)] for p in left]
    return done + living


def wail(x, sr):
    """What whines: tones of the middle and high range that are held (not struck and dying away) for over 0.8 s and whose pitch
    wanders by more than 25 cents. Less than that also comes from neighbouring notes that ring into each other (a piano whose notes stand
    perfectly still shows 15 to 20 in a full piece). Gives their share of the energy of all tones there (%), and how far they wander (cents, on average)."""
    everything, bad, sway, held = 0.0, 0.0, 0.0, 0.0
    for path in follow(x, sr):
        p = np.array(path)
        power = p[:, 2] ** 2
        everything += power.sum()
        if p[-1, 0] - p[0, 0] < 0.8:
            continue
        k = max(1, len(p) // 4)
        if db(np.sqrt(power[-2 * k : -k].mean()) / np.sqrt(power[k : 2 * k].mean())) < -7:
            continue
        held += power.sum()
        cents = np.convolve(1200 * np.log2(p[2:-2, 1] / np.median(p[:, 1])), np.ones(3) / 3, "valid")
        spread = np.percentile(cents, 95) - np.percentile(cents, 5)
        if spread > 25:
            bad += power.sum()
            sway += power.sum() * spread
    return 100 * bad / (everything + 1e-12), sway / (bad + 1e-12), 100 * held / (everything + 1e-12)


def measure(path):
    data, sr = read(path)
    x = data.mean(axis=1)
    n = x.size
    power = np.abs(np.fft.rfft(x)) ** 2
    f = np.fft.rfftfreq(n, 1 / sr)
    bins = np.array([p.mean() for p in np.array_split(power[(f > 100) & (f < 10000)], 400)]) + 1e-15
    levels = blocks(data, sr)
    peak = np.abs(data).max()
    rms = np.sqrt(np.mean(x ** 2))
    out = {
        "name": os.path.basename(path)[:-4], "folder": os.path.basename(os.path.dirname(path)), "length": n / sr, "loop": data.shape[1] == 2,
        "peak": float(db(peak)), "true": float(db(true_peak(data))), "crest": float(db(peak / (rms + 1e-9))),
        "whole": float(gated(levels)), "short": float(levels.max()),
        "bands": shares(power, f), "centre": float((f * power).sum() / power.sum()), "flat": float(np.exp(np.mean(np.log(bins))) / bins.mean()),
        "dc": float(db(np.abs(x.mean()))), "click": bool(max(np.abs(data[0]).max(), np.abs(data[-1]).max()) > 0.005),
    }
    if out["loop"]:
        out["wail"], out["sway"], out["held"] = (float(v) for v in wail(x, sr))
        step = np.abs(np.diff(data, axis=0))
        turned = np.roll(x, sr // 2)
        change = np.abs(np.diff(db(loudness(turned, sr // 4))))
        size = sr // 4
        parts = [colour(turned[i * size : (i + 1) * size], sr) for i in range(n // size)]
        apart = np.array([np.sqrt(np.mean((a - b) ** 2)) for a, b in zip(parts[:-1], parts[1:])])
        spec = np.fft.rfft(x)
        mid = np.fft.irfft(np.where((f >= 1000) & (f < 4000), spec, 0), n)
        steady = blocks(data, sr, 3.0, 1.0) if n > 4 * sr else levels
        out.update({
            "seam": float(np.abs(data[0] - data[-1]).max() / (np.percentile(step, 99) + 1e-9)), "jump": float(change[:3].max()), "jumps": float(change.max()),
            "colour": float(apart[1] / (np.percentile(apart, 90) + 1e-9)), "sides": float(np.corrcoef(data[:, 0], data[:, 1])[0, 1]),
            "room": float(gated(blocks(mid[:, None], sr)) - gated(blocks(x[:, None], sr))), "repeats": repeats(x, sr),
            "swing": float(np.percentile(steady, 95) - np.percentile(steady, 10)),
        })
    else:
        size = int(0.005 * sr)
        env = db(loudness(x, size))
        top = int(env.argmax())
        after = np.nonzero(env[top:] < env[top] - 30)[0]
        out.update({"rise": top * 0.005, "lead": float(np.argmax(env > env[top] - 40)) * 0.005, "tail": float(after[0] if after.size else env.size - top) * 0.005})
    return out


def line(m):
    bands = " ".join("%3d" % round(100 * b) for b in m["bands"])
    text = "%-22s %6.2fs pk%6.1f tp%6.1f crest%5.1f | LUFS whole%6.1f short%6.1f | low/mid/warn/high %s centre%5d flat%.2f" % (
        m["name"], m["length"], m["peak"], m["true"], m["crest"], m["whole"], m["short"], bands, m["centre"], m["flat"])
    if m["loop"]:
        text += " | seam %.2f jump %.1f/%.1f colour %.2f sides %.2f room %.1f repeats %.1fs swing %.1f | held %.0f%% wail %.1f%% sway %.0f ct" % tuple(
            m[k] for k in ("seam", "jump", "jumps", "colour", "sides", "room", "repeats", "swing", "held", "wail", "sway"))
    else:
        text += " | rise %.3f lead %.3f tail %.2f" % (m["rise"], m["lead"], m["tail"])
    return text + (" CLICK" if m["click"] and not m["loop"] else "") + (" DC" if m["dc"] > -50 else "") + (" OVER" if m["true"] > -0.5 else "")


if __name__ == "__main__":
    words, folder, target = [], AUDIO, None
    rest = iter(sys.argv[1:])
    for word in rest:
        if word == "--from":
            folder = next(rest)
        elif word == "--json":
            target = next(rest)
        else:
            words.append(word)
    found = []
    for path in sorted(glob.glob(os.path.join(folder, "**", "*.wav"), recursive=True)):
        name = os.path.basename(path)[:-4]
        if words and not any(part.lower() in name.lower() for part in words):
            continue
        found.append(measure(path))
        print(line(found[-1]))
    if target:
        with open(target, "w") as f:
            json.dump(found, f, indent=1)
