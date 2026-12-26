"""The instruments of Echo's music (2026-12-26). Everything here is struck or plucked and dies away by itself, or is held low and still.

The owner heard "a dying wailing instrument" in the music (N235). It was the horn and the choir of the older scripts, whose pitch swung
wider the longer a note lasted, and the bowed leads with their vibrato and slides. So the rule here: no pitch ever moves. Nothing slides,
nothing sways; what is held is low, or a soft pad far behind. measure.py has a number for it (wail).

play((kind, key, seconds, strength)) gives one note as mono sound, always as loud as its strength says, whatever the instrument:
  piano  felt piano, darker the softer it is played    harp   long soft strings        lute   gut strings on a wooden body, short
  bowl   glass bowl, struck with felt                  wood   wooden bars              low    low strings, held
  pad    a still, dark chord far away                  choir  voices on "oo", still    stroke low strings, one short stroke
  drum   great drum    frame  hand drum    iron  a dull blow on iron
pad and choir take a tuple of keys."""
import zlib

import numpy as np

from synth import SR, band, seconds, strike


def hz(key):
    return 440.0 * 2 ** ((key - 69) / 12)


def even(x, loud):
    """As loud as its strength: measured where it is loudest (a quarter of a second)."""
    size = min(x.size, SR // 4)
    total = np.cumsum(np.concatenate([[0.0], x ** 2]))
    return x * 0.1 * loud ** 1.4 / np.sqrt((total[size:] - total[:-size]).max() / size + 1e-12)


def damp(t, at, release):
    """The hand or the felt comes down on the string."""
    return np.exp(-np.clip(t - at, 0, None) / release)


def string(t, f, count, shape, loss, stiff=0.0, twin=0.0):
    """A string: shape(k, Hz) is the strength of its k-th tone, loss(k) how fast it dies (per second). First quick, then slow."""
    out = np.zeros(t.size)
    for k in range(1, count + 1):
        fk = f * k * np.sqrt(1 + stiff * k * k)
        if fk > 9000:
            break
        fall = 0.72 * np.exp(-1.7 * loss(k) * t) + 0.28 * np.exp(-0.45 * loss(k) * t)
        tone = np.sin(2 * np.pi * fk * t + 0.3 * k)
        if twin:
            tone = 0.6 * tone + 0.4 * np.sin(2 * np.pi * fk * (1 + twin) * t + 1.1 * k)
        out += shape(k, fk) * tone * fall
    return out


def piano(rng, key, long, loud):
    f = hz(key)
    t = seconds(long + 1.6)
    dark = 500 + 2600 * loud ** 1.5
    x = string(t, f, 14, lambda k, fk: abs(np.sin(np.pi * k * 0.121)) / k ** 0.9 / (1 + (fk / dark) ** 2), lambda k: (0.55 + 0.0016 * f) * (1 + 0.30 * (k - 1)), 1.6e-4 * f / 262, 2.5e-4)
    x /= np.abs(x).max()
    x *= 1 - np.exp(-t * (180 + 260 * loud))
    knock = band(rng, t.size, 70, 520) * strike(t, 0.0, 0.07, 0.003)
    return (x + 0.055 * knock) * damp(t, long, 0.28)


def harp(rng, key, long, loud):
    f = hz(key)
    t = seconds(max(long, 1.2) + 0.6)
    dark = 1100 + 2600 * loud
    x = string(t, f, 12, lambda k, fk: abs(np.sin(np.pi * k * 0.23)) / k ** 1.25 / (1 + (fk / dark) ** 2), lambda k: (0.85 + 0.0019 * f) * (1 + 0.45 * (k - 1)))
    x /= np.abs(x).max()
    finger = band(rng, t.size, 300, 2400) * strike(t, 0.0, 0.02, 0.001)
    return (x * (1 - np.exp(-t * 420)) + 0.03 * finger) * damp(t, max(long, 1.2), 0.25)


def lute(rng, key, long, loud):
    f = hz(key)
    t = seconds(max(long, 0.5) + 0.5)
    dark = 1300 + 2700 * loud
    wood = lambda fk: 1 + 1.3 * np.exp(-((np.log2(fk / 215) / 0.35) ** 2)) + 0.9 * np.exp(-((np.log2(fk / 480) / 0.35) ** 2)) + 0.5 * np.exp(-((np.log2(fk / 1150) / 0.4) ** 2))
    x = string(t, f, 16, lambda k, fk: abs(np.sin(np.pi * k * 0.15)) / k ** 1.05 * wood(fk) / (1 + (fk / dark) ** 2), lambda k: (1.7 + 0.0026 * f) * (1 + 0.28 * (k - 1)), 3e-5, 4e-4)
    x /= np.abs(x).max()
    nail = band(rng, t.size, 500, 3200) * strike(t, 0.0, 0.018, 0.0008)
    body = np.sin(2 * np.pi * 112 * t) * strike(t, 0.0, 0.09, 0.002)
    return (x * (1 - np.exp(-t * 700)) + 0.05 * nail + 0.12 * body) * damp(t, max(long, 0.5), 0.09)


def bowl(rng, key, long, loud):
    f = hz(key)
    t = seconds(max(long, 3.0) + 0.5)
    x = np.zeros(t.size)
    for ratio, strength, loss in ((0.5, 0.22, 0.8), (1, 1.0, 0.9), (2.003, 0.30 * loud, 1.7), (2.756, 0.20 * loud, 2.6), (4.07, 0.10 * loud, 4.5)):
        if f * ratio < 6000:
            x += strength * np.sin(2 * np.pi * f * ratio * t) * np.exp(-loss * t)
    return x * (1 - np.exp(-t * 110)) * damp(t, max(long, 3.0), 0.12)


def wood(rng, key, long, loud):
    f = hz(key)
    t = seconds(1.8)
    x = sum(s * np.sin(2 * np.pi * f * q * t) * np.exp(-d * t) for q, s, d in ((1, 1.0, 3.2), (2.0, 0.10, 6), (3.93, 0.22 * loud, 11), (9.1, 0.06 * loud, 26)) if f * q < 7000)
    tap = band(rng, t.size, 250, 1500) * strike(t, 0.0, 0.02, 0.001)
    return x * (1 - np.exp(-t * 500)) + 0.04 * tap


def held(rng, keys, long, rise, fall, tones, players, spread):
    """Still tones that come and go slowly. Several players beside each other, each with a pitch of its own that stays where it is."""
    t = seconds(long + fall)
    out = np.zeros(t.size)
    for key in keys:
        for p in range(players):
            f = hz(key) * 2 ** (spread * (p - (players - 1) / 2) / 1200)
            for ratio, strength in tones(f):
                out += strength * np.sin(2 * np.pi * f * ratio * t + rng.uniform(0, 6.28))
    up, down = np.clip(t / rise, 0, 1), np.clip((long + fall - t) / fall, 0, 1)
    return out * (0.5 - 0.5 * np.cos(np.pi * up)) * (0.5 - 0.5 * np.cos(np.pi * down))


def low(rng, key, long, loud):
    dark = 260 + 420 * loud
    tones = lambda f: [(k, 1 / k / (1 + (f * k / dark) ** 3)) for k in range(1, 9)]
    x = held(rng, (key,), long, min(0.9, long * 0.35), 0.9, tones, 3, 1.6)
    return x + 0.012 * np.abs(x).max() * band(rng, x.size, 150, 900) * np.abs(x) / (np.abs(x).max() + 1e-9)


def pad(rng, keys, long, loud):
    return held(rng, keys, long, min(1.4, long * 0.4), 1.6, lambda f: ((1, 1.0), (2, 0.16), (3, 0.05)), 2, 1.8)


def choir(rng, keys, long, loud):
    mouth = lambda f: 0.10 + np.exp(-((np.log2(f / 370) / 0.45) ** 2)) + 0.32 * np.exp(-((np.log2(f / 800) / 0.35) ** 2))
    x = held(rng, keys, long, min(1.3, long * 0.4), 1.5, lambda f: [(k, mouth(f * k) / k ** 1.1) for k in range(1, 8) if f * k < 1600], 3, 3.0)
    breath = band(rng, x.size, 280, 900)
    size = SR // 20
    quiet = np.convolve(np.abs(x), np.ones(size) / size, "same")
    return x + 0.10 * breath * quiet


def stroke(rng, key, long, loud):
    f = hz(key)
    t = seconds(max(0.32, long) + 0.12)
    dark = 500 + 1500 * loud
    x = sum(np.sin(2 * np.pi * f * k * t + 0.5 * k) / k / (1 + (f * k / dark) ** 2) for k in range(1, 22) if f * k < 5000)
    bite = band(rng, t.size, 250, 2200) * strike(t, 0.0, 0.05, 0.004)
    return (x * (1 - np.exp(-t * 260)) + 0.35 * loud * bite) * np.exp(-t / (0.10 + 0.22 * long)) * damp(t, max(0.32, long), 0.03)


def drum(rng, key, long, loud):
    f = hz(key)
    t = seconds(1.5)
    x = np.sin(2 * np.pi * (f * t + 0.35 * f * 0.03 * (1 - np.exp(-t / 0.03)))) * np.exp(-3.4 * t)
    x += 0.45 * np.sin(2 * np.pi * 1.59 * f * t) * np.exp(-7 * t) + 0.25 * np.sin(2 * np.pi * 2.3 * f * t) * np.exp(-11 * t)
    x += 0.10 * loud * band(rng, t.size, 120, 1500) * strike(t, 0.0, 0.09, 0.002)
    return x * (1 - np.exp(-t * 500))


def frame(rng, key, long, loud):
    f = hz(key)
    t = seconds(0.7)
    x = np.sin(2 * np.pi * (f * t + 0.4 * f * 0.02 * (1 - np.exp(-t / 0.02)))) * np.exp(-11 * t) + 0.5 * np.sin(2 * np.pi * 1.7 * f * t) * np.exp(-17 * t)
    return x * (1 - np.exp(-t * 700)) + 0.16 * band(rng, t.size, 250, 2600) * strike(t, 0.0, 0.05, 0.001)


def iron(rng, key, long, loud):
    f = hz(key)
    t = seconds(0.9)
    x = sum(s * np.sin(2 * np.pi * f * q * t) * np.exp(-d * t) for q, s, d in ((1, 1, 8), (1.71, 0.7, 11), (2.62, 0.5, 16), (3.9, 0.25 * loud, 24)))
    return x * (1 - np.exp(-t * 900)) + 0.16 * band(rng, t.size, 300, 2600) * strike(t, 0.0, 0.03, 0.0006)


KINDS = {f.__name__: f for f in (piano, harp, lute, bowl, wood, low, pad, choir, stroke, drum, frame, iron)}


def play(note):
    """One note (may run in a process of its own). The same note is always the same sound."""
    kind, key, long, loud = note
    x = even(KINDS[kind](np.random.default_rng(zlib.crc32(repr(note).encode())), key, long, loud), loud)
    edge = min(256, x.size)
    x[-edge:] *= np.linspace(1, 0, edge)
    return x
