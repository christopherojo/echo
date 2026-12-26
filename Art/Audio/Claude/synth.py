"""Small sound workshop for Echo: noise, resonances and decays, and WAV files. Nothing recorded, nothing downloaded.

Needs numpy, which comes with Blender:
  "C:/Program Files/Blender Foundation/Blender 4.2/4.2/python/bin/python.exe" make_sounds.py
"""
import os
import wave

import numpy as np

SR = 44100
AUDIO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Assets", "Echo", "Audio"))
NOTES = {"C": 0, "C#": 1, "D": 2, "Eb": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "Ab": 8, "A": 9, "Bb": 10, "B": 11}


def hz(name):
    return 440.0 * 2.0 ** ((NOTES[name[:-1]] + 12 * (int(name[-1]) + 1) - 69) / 12.0)


def seconds(length):
    return np.arange(int(round(length * SR))) / SR


def curve(t, *points):
    """Straight lines through (time, value) pairs."""
    return np.interp(t, [p[0] for p in points], [p[1] for p in points])


def strike(t, at, decay, attack=0.002):
    """Rises quickly at one moment and dies away (decay: seconds down to a thousandth)."""
    x = t - at
    return np.where(x < 0, 0.0, np.clip(x / attack, 0, 1) * np.exp(-6.9 * np.clip(x, 0, None) / decay))


def band(rng, n, low, high):
    """Noise between two frequencies with soft edges. Made as one round of a circle, so it loops without a seam."""
    f = np.fft.rfftfreq(n, 1 / SR)
    shape = 1 / (1 + (low / np.maximum(f, 1e-3)) ** 6) / (1 + (f / high) ** 6)
    spec = shape * (rng.normal(size=f.size) + 1j * rng.normal(size=f.size))
    out = np.fft.irfft(spec, n)
    return out / (np.std(out) + 1e-12)


def sweep(rng, n, centre, width=0.7, low=50.0, high=13000.0, steps=30):
    """Noise whose pitch follows a curve (Hz per sample); width in octaves."""
    at = np.log2(np.maximum(centre, 20.0))
    out = np.zeros(n)
    edges = np.geomspace(low, high, steps + 1)
    for a, b in zip(edges[:-1], edges[1:]):
        out += band(rng, n, a, b) * np.exp(-(((np.log2(np.sqrt(a * b)) - at) / width) ** 2)) * 0.5
    return out


def tone(t, freq, phase=0.0):
    """A pure wave; freq may change over time."""
    if np.ndim(freq) == 0:
        return np.sin(2 * np.pi * freq * t + phase)
    return np.sin(2 * np.pi * np.cumsum(freq) / SR + phase)


def ring(t, at, base, partials, beat=0.0, attack=0.0015):
    """A struck body: (ratio, strength, decay) for each of its tones; beat splits each into two that drift against each other (Hz)."""
    out = np.zeros(t.size)
    x = np.clip(t - at, 0, None)
    for i, (ratio, strength, decay) in enumerate(partials):
        f = base * ratio
        if f > 15000:
            continue
        body = np.sin(2 * np.pi * f * x)
        if beat:
            body = 0.6 * body + 0.4 * np.sin(2 * np.pi * (f + beat * (1 + 0.37 * i)) * x)
        out += strength * body * strike(t, at, decay, attack)
    return out


def shards(rng, t, first, spread, count, low, high, decay=(0.04, 0.2)):
    """Splinters that ring for a moment each: dense at first, sparse at the end."""
    out = np.zeros(t.size)
    for _ in range(count):
        at = first + spread * rng.random() ** 2.0
        f = low * (high / low) ** rng.random()
        out += ring(t, at, f, [(1, 1.0, rng.uniform(*decay)), (rng.uniform(1.5, 1.8), 0.5, decay[0]), (2.76, 0.3, decay[0])]) * rng.uniform(0.25, 1.0)
    return out / np.sqrt(count)


def grains(rng, n, rate, sharp=0.004):
    """Uneven little pushes, as of stone on stone or a creaking bow: their rate (per second) may change over time."""
    hit = (rng.random(n) < np.broadcast_to(np.asarray(rate, dtype=float), (n,)) / SR) * rng.uniform(0.3, 1.0, n)
    length = int(sharp * 8 * SR)
    return np.convolve(hit, np.exp(-np.arange(length) / (sharp * SR)))[:n]


def resonate(x, freqs, sharpness=12.0, dry=0.15):
    """The sound as heard through a body with these tones."""
    size = 2 * x.size
    f = np.fft.rfftfreq(size, 1 / SR)
    gain = np.full(f.size, dry, dtype=complex)
    for f0, strength in freqs:
        gain += strength / (1 + 1j * sharpness * (np.maximum(f, 1.0) / f0 - f0 / np.maximum(f, 1.0)))
    return np.fft.irfft(np.fft.rfft(x, size) * gain, size)[: x.size]


def hall(rng, x, length=2.5, mix=0.3, dark=3500.0, circle=False):
    """A wide hollow room. In a circle, the tail runs over the end back into the start, so that a loop has no seam."""
    m = int(length * SR)
    ti = np.arange(m) / SR
    size = x.size if circle else x.size + m
    impulse = band(rng, max(size, m), 160.0, dark)[:m] * np.exp(-6.9 * ti / length) * np.clip(ti / 0.012, 0, 1)
    impulse /= np.sqrt(np.sum(impulse ** 2))
    folded = np.zeros(size)
    np.add.at(folded, np.arange(m) % size, impulse)
    wet = np.fft.irfft(np.fft.rfft(x, size) * np.fft.rfft(folded), size)[: x.size]
    return (1 - mix) * x + mix * wet


def place(loop, sound, at, gain=1.0):
    """Puts a sound into a loop; what is longer than the loop goes on at its start."""
    np.add.at(loop, (int(round(at * SR)) + np.arange(sound.size)) % loop.size, gain * sound)


def press(x, drive):
    """Softly squeezed, so that it carries without its peaks getting in the way."""
    x = x / (np.max(np.abs(x)) + 1e-12)
    return np.tanh(drive * x) / np.tanh(drive)


def save(folder, name, channels, peak_db, fade_in=0.0, fade_out=0.0):
    """16 bit. One channel for a sound, two for a loop; fades only for what doesn't loop."""
    data = np.stack([c - np.mean(c) for c in channels], axis=1)
    if fade_in:
        m = int(fade_in * SR)
        data[:m] *= np.linspace(0, 1, m)[:, None]
    if fade_out:
        m = int(fade_out * SR)
        data[-m:] *= (0.5 + 0.5 * np.cos(np.linspace(0, np.pi, m)))[:, None]
    data *= 10 ** (peak_db / 20) / np.max(np.abs(data))
    path = os.path.join(AUDIO, folder, name + ".wav")
    with wave.open(path, "wb") as out:
        out.setnchannels(data.shape[1])
        out.setsampwidth(2)
        out.setframerate(SR)
        out.writeframes(np.round(data * 32767).astype("<i2").tobytes())
    print("%-24s %6.2f s" % (name, data.shape[0] / SR))
