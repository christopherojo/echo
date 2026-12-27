"""The Drum Captain's sounds: her war drum, both skins, and what happens to it. Made like the fighting sounds (see make_fight.py).

  python make_drum.py [part of a name ...] [--to FOLDER]   (Blender's python, see synth.py)

They lie in Audio/DrumCaptain and belong to her prefab alone, not to the AudioLibrary. The right skin is a fourth lower than the left one, so
that one hears where in the bar one is; a stroke is dry at its start, for its place in time has to be plain."""
import os
import sys
import zlib
from concurrent.futures import ProcessPoolExecutor

import numpy as np

import make_fight as fight
import synth
from make_fight import SR, air, crack, one, steel, thud, wood
from synth import band, curve, grains, hall, resonate, ring, seconds, strike, tone

OUT = os.path.join(synth.AUDIO, "DrumCaptain")
SOUNDS = {}


def sound(name, level, length, takes=1):
    def keep(maker):
        SOUNDS[name] = (maker, level, length, takes)
        return maker
    return keep


# A round skin's own tones, against its lowest; the first dies soonest, for it pushes the most air.
SKIN = ((1.0, 1.0, 0.75), (1.59, 0.55, 1.0), (2.14, 0.33, 0.8), (2.65, 0.2, 0.6), (3.16, 0.12, 0.4))


def skin(r, t, at, base, long, hard=1.0, bend=0.35):
    """A great drum: the beater's knock, the skin that gives and comes back, the barrel under it."""
    x = np.clip(t - at, 0, None)
    out = np.zeros(t.size)
    for ratio, strength, decay in SKIN:
        f = base * ratio * r.uniform(0.995, 1.005) * (1 + bend * np.exp(-x / 0.028))
        out += strength * np.sin(2 * np.pi * np.cumsum(np.where(t < at, 0, f)) / SR) * strike(t, at, long * decay, 0.0012)
    knock = one(band(r, t.size, 260, 1500) * strike(t, at, 0.05, 0.0006))
    slap = one(band(r, t.size, 1800, 5200) * strike(t, at, 0.022, 0.0004))
    barrel = one(resonate(band(r, t.size, 80, 700) * strike(t, at, 0.12, 0.001), ((118, 1.0), (196, 0.7), (331, 0.5)), 14))
    return one(out) + 0.42 * hard * knock + 0.2 * hard * slap + 0.35 * barrel


def valley(r, x, mix=0.16):
    """The mountain answers."""
    return hall(r, one(x), 2.2, mix, 1500.0)


@sound("DrumRight", -15.5, 1.5, 3)
def _(r, t, k):
    return valley(r, skin(r, t, 0.002, 61.0, 0.95, 1.5))


@sound("DrumLeft", -15.5, 1.4, 3)
def _(r, t, k):
    return valley(r, skin(r, t, 0.002, 81.5, 0.85, 1.1))


@sound("DrumBoth", -12.5, 2.2)
def _(r, t, k):
    x = skin(r, t, 0.002, 54.0, 1.35, 1.2) + 0.7 * skin(r, t, 0.006, 81.5, 1.0) + 0.25 * steel(r, t, 0.004, 310, 0.5, bright=0.7)
    return valley(r, x, 0.24)


@sound("DrumFaint", -22.0, 1.3, 2)
def _(r, t, k):
    # Tired, before the fight: more skin than beater.
    return valley(r, skin(r, t, 0.004, 61.0 if k == 0 else 78.0, 0.8, 0.35, 0.2), 0.35)


@sound("DrumTap", -20.0, 0.34, 4)
def _(r, t, k):
    # One of the many of a roll.
    return skin(r, t, 0.002, 61.0 if k % 2 == 0 else 81.5, 0.24, 0.8, 0.25)


@sound("DrumWrong", -14.5, 0.8, 3)
def _(r, t, k):
    # The skin has been struck with an edge, in the wrong place at the wrong time: it chokes, flaps and goes flat.
    x = np.clip(t - 0.002, 0, None)
    f = 132 * r.uniform(0.96, 1.04) * (1 - 0.34 * np.clip(x / 0.32, 0, 1)) * (1 + 0.03 * np.sin(2 * np.pi * 23 * x))
    moan = np.sin(2 * np.pi * np.cumsum(f) / SR) + 0.6 * np.sin(2 * np.pi * np.cumsum(f * 1.47) / SR)
    flap = np.tanh(5 * moan * (0.6 + 0.4 * np.sin(2 * np.pi * 31 * x))) * strike(t, 0.002, 0.42, 0.002)
    return one(flap) + 0.7 * crack(r, t, 0.001, 0.05, 500, 3200) + 0.35 * wood(r, t, 0.004, 410, 0.08) + 0.3 * one(band(r, t.size, 900, 3000) * strike(t, 0.05, 0.3, 0.02))


@sound("DrumTight", -14.0, 0.7, 2)
def _(r, t, k):
    # The blade is thrown back by a skin as hard as a board.
    x = np.clip(t - 0.002, 0, None)
    f = 175 * (1 + 0.9 * np.exp(-x / 0.03))
    return 0.9 * one(np.sin(2 * np.pi * np.cumsum(f) / SR) * strike(t, 0.002, 0.22, 0.0008)) + 0.8 * crack(r, t, 0.001, 0.04, 900, 6500) + 0.45 * steel(r, t, 0.003, 720, 0.45)


@sound("DrumLost", -13.5, 1.9)
def _(r, t, k):
    # Both skins at once in the wrong moment, the beaters knock against the barrel, each later than the last.
    out = 1.0 * skin(r, t, 0.002, 74.0, 0.7, 1.2, 0.8)
    for at, base, loud in ((0.19, 292, 0.6), (0.33, 331, 0.45), (0.61, 270, 0.5), (1.02, 305, 0.3)):
        out += loud * wood(r, t, at, base, 0.13) + loud * 0.5 * thud(t, at, 150, 92, 0.16)
    x = np.clip(t - 0.05, 0, None)
    f = curve(x, (0, 118), (0.5, 96), (1.6, 58))
    out += 0.5 * one(np.tanh(3 * tone(t, f)) * strike(t, 0.05, 1.5, 0.08))
    return valley(r, out, 0.2)


@sound("DrumBoot", -21.0, 0.4, 3)
def _(r, t, k):
    # An iron boot in trodden snow; on the beat that isn't struck it is all there is to hear.
    snow = one(band(r, t.size, 700, 4200) * grains(r, t.size, 900, 0.003) * strike(t, 0.004, 0.2, 0.012))
    return 0.8 * thud(t, 0.002, 120, 62, 0.16) + 0.45 * snow + 0.16 * steel(r, t, 0.004, 540, 0.16)


@sound("DrumRank", -17.5, 0.6, 3)
def _(r, t, k):
    # Five pairs of boots that were once one step.
    out = np.zeros(t.size)
    for _ in range(9):
        at = 0.004 + abs(r.normal(0, 0.022))
        out += r.uniform(0.5, 1) * thud(t, at, 135, 66, 0.15) + 0.2 * r.uniform(0.3, 1) * steel(r, t, at + 0.004, r.uniform(420, 900), 0.2)
    return one(out) + 0.5 * one(band(r, t.size, 800, 3800) * grains(r, t.size, 1500, 0.003) * strike(t, 0.004, 0.28, 0.015))


@sound("DrumBlast", -14.0, 1.4)
def _(r, t, k):
    # What leaves the skins at a Broadside: the air itself, and snow.
    return one(air(r, t, 0.05, 0.04, 1.0, 500, 1500, 1.0, 0.25)) + 0.7 * thud(t, 0.002, 130, 42, 0.6, 0.06)


@sound("DrumDown", -14.5, 1.6)
def _(r, t, k):
    # At the end it is set down in the snow, and hums a while.
    x = skin(r, t, 0.02, 57.0, 1.5, 0.3, 0.1) + 0.8 * thud(t, 0.004, 110, 48, 0.3) + 0.3 * wood(r, t, 0.012, 180, 0.2)
    return valley(r, x, 0.3)


def make(job):
    name, k, to = job
    fight.SOUNDS[name] = SOUNDS[name]
    return fight.make((name, k, to))


if __name__ == "__main__":
    words = sys.argv[1:]
    target = OUT
    if "--to" in words:
        i = words.index("--to")
        target = words[i + 1]
        words = words[:i] + words[i + 2:]
    jobs = [(name, k, target) for name, (_, _, _, takes) in SOUNDS.items() for k in range(takes) if not words or any(w.lower() in name.lower() for w in words)]
    with ProcessPoolExecutor(6) as pool:
        for text in pool.map(make, jobs):
            print(text)
