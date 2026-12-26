"""Echo's loops by Claude (2026-12-25): the fog of the waking (wind and hollow music) and the tense layer over each piece of music.

A tense layer is half as long as its piece, in the same key and beat, so the two stay together when they start on the same sample.
All of it is made on a circle: what rings over the end goes on at the start. Run: see synth.py; names as for make_sounds.py."""
import sys

import numpy as np

from synth import SR, band, curve, hall, hz, place, press, ring, save, seconds, strike, sweep, tone


def whole(freq, length):
    """The nearest frequency that fits into the loop a whole number of times."""
    return round(freq * length) / length


def breathing(t, length, times, phase, low):
    return low + (1 - low) * (0.5 + 0.5 * np.sin(2 * np.pi * times * t / length + phase))


# ---- The waking ----------------------------------------------------------------------------------------------------------

def pipe(rng, freq, length, loud):
    """A note blown over a hollow thing: only the odd tones of a closed pipe, and the breath beside it."""
    t = seconds(length)
    shape = curve(t, (0, 0), (0.9, 1), (length * 0.55, 0.75), (length, 0)) ** 1.5
    sway = freq * (1 + 0.004 * np.sin(2 * np.pi * 4.3 * t) * curve(t, (0, 0), (1.4, 1), (length, 1)))
    out = sum(tone(t, sway * k) / k ** 1.7 for k in (1, 3, 5, 7)) * shape
    air = sweep(rng, t.size, np.full(t.size, freq * 1.0), 0.16) + 0.5 * sweep(rng, t.size, np.full(t.size, freq * 3.0), 0.2)
    return loud * (out + 0.55 * air * shape * curve(t, (0, 1.6), (0.8, 1), (length, 0.7)))


def waking(rng):
    """32 s in D, at the pace of the Awakening's own music, which follows it."""
    length = 32.0
    t = seconds(length)
    left, right = np.zeros(t.size), np.zeros(t.size)
    notes = [("D4", 0.5, 5.5, 0.9, -0.4), ("A3", 4.5, 5.5, 0.8, 0.5), ("F4", 8.5, 5.0, 0.75, -0.2), ("E4", 12.5, 4.5, 0.7, 0.3), ("C4", 15.5, 5.5, 0.8, -0.5),
             ("D4", 20.5, 6.0, 0.85, 0.2), ("A4", 24.5, 4.5, 0.5, 0.6), ("G4", 27.5, 5.5, 0.55, -0.3), ("D3", 0.0, 9.0, 0.6, 0.0), ("A2", 15.0, 9.0, 0.7, 0.1)]
    for name, at, long, loud, side in notes:
        sound = pipe(rng, hz(name), long, loud)
        place(left, sound, at, np.sqrt(0.5 - side / 2))
        place(right, sound, at + 0.011, np.sqrt(0.5 + side / 2))
    for at, note, side in ((0.0, "D3", 0.3), (16.0, "A2", -0.3)):
        s = seconds(8.0)
        far = ring(s, 0.02, hz(note), [(0.5, 0.6, 7), (1, 1, 6), (1.19, 0.5, 5), (1.5, 0.3, 4), (2, 0.4, 3)], 0.7, 0.03)
        place(left, far, at, 0.30 * (1 - side))
        place(right, far, at, 0.30 * (1 + side))
    for out, phase in ((left, 0.0), (right, 1.3)):
        for freq, loud in ((hz("D2"), 0.32), (hz("A2"), 0.16), (hz("D3") * 1.004, 0.07)):
            out += loud * tone(t, whole(freq, length), phase) * breathing(t, length, 3, phase, 0.3)
    return [press(hall(rng, c, 6.0, 0.5, 2600, circle=True), 1.3) for c in (left, right)]


def fog_wind(rng):
    """16 s of wind in an empty place: a low push, and gusts that begin to howl in something hollow and let go again."""
    length = 16.0
    t = seconds(length)
    turn = 2 * np.pi * t / length
    gust = 0.5 + 0.3 * np.sin(turn * 1 + 0.4) + 0.2 * np.sin(turn * 3 + 2.0)
    out = []
    for side, phase in (("left", 0.0), ("right", 0.5)):
        howl = 330 * 2 ** (0.55 * np.sin(turn + phase) + 0.22 * np.sin(turn * 3 + 1 + phase))
        x = 0.75 * band(rng, t.size, 45, 170) * (0.6 + 0.4 * gust)
        x += 0.8 * sweep(rng, t.size, 520 * 2 ** (0.9 * np.sin(turn + 0.4 + phase)), 0.9) * gust
        x += 1.5 * sweep(rng, t.size, howl, 0.10, steps=90) * np.clip(gust - 0.35, 0, 1) ** 1.3
        x += 0.8 * sweep(rng, t.size, howl * 1.52, 0.09, steps=90) * np.clip(gust - 0.5, 0, 1) ** 1.3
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

    # Low strings that never settle: root and fifth, trembling, and toward the end the half tone above rubs against them.
    end = curve(t, (0, 0.0), (length * 0.55, 0.0), (length * 0.94, 1.0), (length, 0.0))
    trembles = whole(1 / step * (2 if step > 0.22 else 1), length)
    for out, phase in ((left, 0.0), (right, 1.9)):
        shiver = 0.62 + 0.38 * np.sin(2 * np.pi * trembles * t + phase) ** 2
        for ratio, loud in ((1, 0.30), (1.4983, 0.20), (2, 0.20)):
            for drift in (-0.35, 0.4):
                f = whole(base * ratio + drift, length)
                out += drone * loud * sum(tone(t, whole(f * k, length), phase * k) / k ** 1.05 for k in range(1, 8)) * shiver * 0.5 * breathing(t, length, 2, phase, 0.6)
        rub = whole(base * 2 * 1.0595, length)
        out += drone * 0.12 * sum(tone(t, whole(rub * k, length), phase) / k ** 1.4 for k in (1, 2, 3, 5)) * shiver * end
        out += 0.16 * sweep(rng, n, 300 * 2 ** (3.0 * end), 0.6) * end ** 1.5
    wet = [hall(rng, c, 1.8, 0.2, 3200, circle=True) for c in (left, right)]
    return [press(c, 1.7) for c in wet]


# The number of samples of the piece below, its key, the beats of the half above it: all as its own maker wrote them.
LOOPS = {
    "Ambience_FogWind": ("Ambience", fog_wind, -3.2),
    "Music_Waking": ("Music", waking, -2.4),
    "Music_TenseAwakening": ("Music", lambda r: tense(r, "D2", 1411200, 4, 8, [1, 0, 0, .55, .8, 0, .5, 0], [0, .6, .35, .6], 1.0), -2.2),
    "Music_TenseSnow": ("Music", lambda r: tense(r, "F#2", 1323000, 4, 8, [1, 0, .4, 0, .8, 0, 0, .55], [.3, .6, 0, .6], 1.0), -2.2),
    "Music_TenseFire": ("Music", lambda r: tense(r, "D2", 1323000, 8, 8, [1, 0, 0, .7, 0, 0, .8, 0], [.2, .5, .7, .5], 0.9), -2.2),
    "Music_TenseGrass": ("Music", lambda r: tense(r, "G2", 1270080, 8, 6, [1, 0, .4, .7, 0, .55], [0, .6, .4], 0.95), -2.2),
    "Music_TenseCoast": ("Music", lambda r: tense(r, "D2", 1270080, 12, 6, [1, 0, .35, .8, 0, .5], [.2, .5, .5], 0.95), -2.2),
    "Music_TenseDusk": ("Music", lambda r: tense(r, "C2", 1176000, 4, 8, [1, 0, 0, .5, 0, .7, 0, .5], [0, .5, 0, .7, .3], 1.0), -2.2),
    "Music_TenseBoss": ("Music", lambda r: tense(r, "C2", 1282909, 8, 16, [1, 0, .4, .6, 0, 0, .85, 0, .9, 0, .4, .6, 0, .7, .85, .5], [.3, .6, .4, .8], 0.8), -2.2),
}

if __name__ == "__main__":
    for i, (name, (folder, make, peak)) in enumerate(LOOPS.items()):
        if len(sys.argv) > 1 and name not in sys.argv[1:]:
            continue
        save(folder, name, make(np.random.default_rng(20261300 + i)), peak)
