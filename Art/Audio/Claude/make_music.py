"""Echo's loops by Claude (2026-12-25): the fog of the waking (wind and hollow music) and the tense layer over each piece of music.

A tense layer is half as long as its piece, in the same key and beat, so the two stay together when they start on the same sample.
All of it is made on a circle: what rings over the end goes on at the start. Run: see synth.py; names to make only those, --to FOLDER."""
import os
import sys

import numpy as np

import synth
from instruments import play
from make_pieces import level_of, pitch, tame, write
from synth import SR, band, curve, hall, hz, place, press, ring, seconds, strike, sweep, tone


def whole(freq, length):
    """The nearest frequency that fits into the loop a whole number of times."""
    return round(freq * length) / length


def breathing(t, length, times, phase, low):
    return low + (1 - low) * (0.5 + 0.5 * np.sin(2 * np.pi * times * t / length + phase))


# ---- The waking ----------------------------------------------------------------------------------------------------------

def waking(rng):
    """32 s in D, at the pace of the Awakening's own music, which follows it: single notes of a piano, far apart, and a glass bowl behind
    some of them. More silence than notes. (Until 2026-12-26 a blown pipe with vibrato: it whined.)"""
    length = 32.0
    t = seconds(length)
    left, right = np.zeros(t.size), np.zeros(t.size)
    notes = [("piano", "D4", 0.5, 5.0, 0.55, -0.2), ("piano", "A3", 4.5, 5.0, 0.5, 0.2), ("piano", "F4", 8.5, 4.5, 0.5, -0.1), ("piano", "E4", 12.5, 3.5, 0.45, 0.15),
             ("piano", "C4", 15.5, 5.0, 0.5, -0.25), ("piano", "D4", 20.5, 5.5, 0.55, 0.1), ("piano", "A4", 24.5, 4.0, 0.45, 0.3), ("piano", "G4", 27.5, 4.5, 0.45, -0.15),
             ("bowl", "D5", 1.12, 6.0, 0.34, 0.5), ("bowl", "F5", 9.12, 6.0, 0.30, -0.5), ("bowl", "D5", 21.12, 6.0, 0.32, -0.45), ("bowl", "A5", 25.12, 6.0, 0.24, 0.5),
             ("low", "D3", 0.0, 7.5, 0.34, 0.0), ("low", "A2", 15.0, 8.0, 0.36, 0.1), ("piano", "D2", 0.0, 7.0, 0.5, -0.1), ("piano", "A1", 16.0, 7.0, 0.5, 0.1)]
    for kind, name, at, long, loud, side in notes:
        sound = play((kind, pitch(name), long, loud))
        place(left, sound, at, np.sqrt(0.5 - side / 2))
        place(right, sound, at + 0.004, np.sqrt(0.5 + side / 2))
    for out, phase in ((left, 0.0), (right, 1.3)):
        for freq, loud in ((hz("D2"), 0.030), (hz("A2"), 0.012)):
            out += loud * tone(t, whole(freq, length), phase) * breathing(t, length, 3, phase, 0.3)
    return [hall(rng, c, 6.0, 0.5, 2600, circle=True) for c in (left, right)]


def fog_wind(rng):
    """16 s of wind in an empty place: a low push, and gusts. Only air: no gust finds a tone to howl on (it did until 2026-12-26)."""
    length = 16.0
    t = seconds(length)
    turn = 2 * np.pi * t / length
    gust = 0.5 + 0.3 * np.sin(turn * 1 + 0.4) + 0.2 * np.sin(turn * 3 + 2.0)
    out = []
    for side, phase in (("left", 0.0), ("right", 0.5)):
        x = 0.75 * band(rng, t.size, 45, 170) * (0.6 + 0.4 * gust)
        x += 0.8 * sweep(rng, t.size, 520 * 2 ** (0.9 * np.sin(turn + 0.4 + phase)), 0.9) * gust
        x += 0.5 * band(rng, t.size, 260, 1100) * np.clip(gust - 0.35, 0, 1) ** 1.3
        x += 0.12 * band(rng, t.size, 2500, 7000) * gust ** 2
        out.append(x)
    shared = 0.25 * (out[0] + out[1])
    return [press(hall(rng, 0.8 * c + shared, 3.0, 0.3, 2400, circle=True), 1.3) for c in out]


# ---- The tense layer --------------------------------------------------------------------------------------------------------

def skin(rng, deep, loud):
    """A drum with a hollow body."""
    s = seconds(0.9)
    x = tone(s, curve(s, (0, deep * 1.7), (0.05, deep), (0.9, deep * 0.94))) * strike(s, 0.002, 0.5, 0.003)
    x += 0.6 * ring(s, 0.002, deep * 2.0, [(1, 1, 0.3), (1.59, 0.9, 0.24), (2.14, 0.8, 0.18), (2.9, 0.6, 0.12)])
    x += 0.4 * band(rng, s.size, 200, 1800) * strike(s, 0.001, 0.05)
    return 0.62 * loud * x


def tick(rng, freq, loud):
    """A dull tap on hollow metal."""
    s = seconds(0.35)
    return loud * (ring(s, 0.001, freq, [(1, 1, 0.16), (2.76, 0.5, 0.09), (5.4, 0.25, 0.05)]) + 0.4 * band(rng, s.size, 1500, 6000) * strike(s, 0.001, 0.03))


def tense(rng, root, whole_piece, bars, steps, drums, ticks, drone=1.0):
    """whole_piece: samples of the piece it lies over; bars and steps of this half; drums and ticks: strength per step of a bar."""
    n = whole_piece // 2
    length = n / SR
    t = np.arange(n) / SR
    step = length / (bars * steps)
    base = hz(root)
    left, right = np.zeros(n), np.zeros(n)
    deep = base if base < 80 else base * 0.75
    for bar in range(bars):
        for i in range(steps):
            at = (bar * steps + i) * step
            hit = drums[i % len(drums)] * (1.25 if i == 0 and bar % 4 == 0 else 1.0)
            if bar == bars - 1 and i >= steps - 2:
                hit = max(hit, 0.55)
            if hit:
                sound = skin(rng, deep, hit * rng.uniform(0.92, 1.05))
                place(left, sound, at)
                place(right, sound, at + 0.0006)
            tap = ticks[(i + bar) % len(ticks)]
            if tap:
                sound = tick(rng, base * (8 if (i + bar) % 3 else 12) * rng.uniform(0.99, 1.01), tap * 0.3)
                side = 0.35 if i % 2 else -0.35
                place(left, sound, at, 1 - side)
                place(right, sound, at, 1 + side)

    # Low strings: root and fifth held very low, and over them short strokes in the same steps, denser and with the half tone above
    # rubbing against the root toward the end. Nothing in it is held in the middle range, and no pitch moves.
    key = pitch(root)
    end = curve(t, (0, 0.0), (length * 0.55, 0.0), (length * 0.94, 1.0), (length, 0.0))
    for out, phase in ((left, 0.0), (right, 1.9)):
        for ratio, loud in ((1, 0.17), (1.4983, 0.09)):
            f = whole(base * ratio, length)
            out += drone * loud * sum(tone(t, f * k, phase * k) / k / (1 + (f * k / 260) ** 3) for k in range(1, 5)) * breathing(t, length, 2, phase, 0.6)
        out += 0.10 * band(rng, n, 160, 900) * end ** 1.5
    for i in range(bars * steps):
        near = float(np.interp(i * step, t, end))
        if i % 2 and near < 0.25:
            continue
        up = 1 if near > 0.45 and i % 4 == 2 else 7 if i % 4 == 3 else 0
        sound = play(("stroke", key + 12 + up, 0.32, round(0.45 + 0.3 * near, 1))) * drone * (4.5 + 2.5 * near)
        side = -0.3 if i % 2 else 0.25
        place(left, sound, i * step, 1 - side)
        place(right, sound, i * step, 1 + side)
    wet = [hall(rng, c, 1.8, 0.2, 3200, circle=True) for c in (left, right)]
    return [press(c, 1.7) for c in wet]


# The number of samples of the piece below, its key, the beats of the half above it; last the loudness (LUFS), as it was before.
LOOPS = {
    "Ambience_FogWind": ("Ambience", fog_wind, -13.3),
    "Music_Waking": ("Music", waking, -12.7),
    "Music_TenseAwakening": ("Music", lambda r: tense(r, "D2", 1411200, 4, 8, [1, 0, 0, .55, .8, 0, .5, 0], [0, .6, .35, .6], 1.0), -12.9),
    "Music_TenseSnow": ("Music", lambda r: tense(r, "F#2", 1323000, 4, 8, [1, 0, .4, 0, .8, 0, 0, .55], [.3, .6, 0, .6], 1.0), -13.0),
    "Music_TenseFire": ("Music", lambda r: tense(r, "D2", 1323000, 8, 8, [1, 0, 0, .7, 0, 0, .8, 0], [.2, .5, .7, .5], 0.9), -13.2),
    "Music_TenseGrass": ("Music", lambda r: tense(r, "G2", 1270080, 8, 6, [1, 0, .4, .7, 0, .55], [0, .6, .4], 0.95), -12.8),
    "Music_TenseCoast": ("Music", lambda r: tense(r, "D2", 1270080, 12, 6, [1, 0, .35, .8, 0, .5], [.2, .5, .5], 0.95), -13.2),
    "Music_TenseDusk": ("Music", lambda r: tense(r, "C2", 1176000, 4, 8, [1, 0, 0, .5, 0, .7, 0, .5], [0, .5, 0, .7, .3], 1.0), -13.8),
    "Music_TenseBoss": ("Music", lambda r: tense(r, "C2", 1282909, 8, 16, [1, 0, .4, .6, 0, 0, .85, 0, .9, 0, .4, .6, 0, .7, .85, .5], [.3, .6, .4, .8], 0.8), -12.7),
}

if __name__ == "__main__":
    words = sys.argv[1:]
    target = None
    if "--to" in words:
        i = words.index("--to")
        target = words[i + 1]
        words = words[:i] + words[i + 2:]
    for i, (name, (folder, make, wanted)) in enumerate(LOOPS.items()):
        if words and name not in words:
            continue
        data = np.stack([c - c.mean() for c in make(np.random.default_rng(20261300 + i))], axis=1)
        for _ in range(3):
            data, deepest, often = tame(data * 10 ** ((wanted - level_of(data)) / 20), 0.78)
        write(target or os.path.join(synth.AUDIO, folder), name, data)
        print("%-24s %6.2f s %6.1f LUFS" % (name, data.shape[0] / SR, level_of(data)), flush=True)
