"""What only the great ferry sounds like: old planks and ropes that give as it leans, bales and boots that skid over the deck, a rail that
breaks, somebody in the water. All made from noise and tones, with the tools of make_fight.py.

  python make_ferry.py [part of a name ...] [--to FOLDER]   (Blender's python, see synth.py)

The Ferry Warden's config (Assets/Echo/Config/FerryWarden.asset) holds the clips, not the sound library."""
import os
import sys
from concurrent.futures import ProcessPoolExecutor

import numpy as np

import make_fight
import synth
from make_fight import after, air, crack, one, push, room, rubble, sound, thud, wood
from synth import band, curve, grains, resonate

OTHERS = set(make_fight.SOUNDS)


def groan(r, t, at, long, low, high, body):
    """Wood under a load: small slips, closer together and then further apart."""
    x = np.clip((t - at) / long, 0, 1)
    rate = np.where((t > at) & (t < at + long), low + (high - low) * np.sin(np.pi * x) ** 1.5, 0.0)
    slips = grains(r, t.size, rate, 0.0014) * band(r, t.size, 90, 3600)
    return one(resonate(slips * np.sin(np.pi * x) ** 0.6, [(f * r.uniform(0.94, 1.06), s) for f, s in zip(body, (1.0, 0.8, 0.4))], 10, 0.05))


@sound("FerryCreak", -21.0, 1.9)
def _(r, t, k):
    x = 0.9 * groan(r, t, 0.02, 1.0, 22, 74, (128, 318, 760)) + 0.8 * groan(r, t, 0.62, 1.15, 16, 52, (96, 247, 610))
    x += 0.3 * groan(r, t, 0.3, 0.7, 40, 120, (420, 980, 1900))                       # the ropes
    return room(r, x, 0.7, 0.2, 1900)


@sound("FerryThump", -15.0, 0.6)
def _(r, t, k):
    x = 1.0 * thud(t, 0.006, 150, 58, 0.2, 0.04) + 0.6 * wood(r, t, 0.006, 172, 0.12, 0.8) + 0.35 * wood(r, t, 0.02, 331, 0.07)
    x += 0.35 * crack(r, t, 0.006, 0.05, 180, 2200) + 0.25 * rubble(r, t, 0.05, 0.18, 6, 260, 900)
    return room(r, x, 0.5, 0.16, 2200)


@sound("FerrySkid", -16.5, 0.85)
def _(r, t, k):
    # Something heavy and coarse over planks: a scrape with a knock at every joint.
    drag = curve(t, (0, 0), (0.05, 1), (0.5, 0.8), (0.85, 0))
    x = 0.8 * one(resonate(band(r, t.size, 160, 3400) * (0.55 + 0.45 * band(r, t.size, 9, 34)), [(340, 1), (820, 0.8), (1720, 0.4)], 3, 0.25)) * drag
    for i, at in enumerate(np.arange(0.04, 0.7, 0.085)):
        x += 0.3 * r.uniform(0.6, 1) * wood(r, t, at + r.uniform(0, 0.02), 230 * r.uniform(0.85, 1.2), 0.04) * (1 - 0.6 * at)
    return x + 0.4 * push(t, 0.2, 0.15, 0.5, 90, 60)


@sound("FerrySplinter", -13.6, 1.15)
def _(r, t, k):
    # First it gives, then it goes, then the pieces.
    x = 1.0 * crack(r, t, 0.045, 0.07, 500, 7000) + 0.7 * thud(t, 0.05, 170, 60, 0.22)
    for at, base in ((0.012, 520), (0.05, 390), (0.085, 610), (0.13, 470), (0.2, 720)):
        x += 0.7 * wood(r, t, at, base * r.uniform(0.95, 1.05), 0.07, 1.4) + 0.4 * crack(r, t, at, 0.02, 900, 6000)
    x += 0.5 * rubble(r, t, 0.16, 0.6, 16, 320, 1500)
    return room(r, x, 0.7, 0.18, 3000)


@sound("FerrySplash", -15.0, 1.5)
def _(r, t, k):
    # In, the water that closes, and drops.
    x = 0.9 * thud(t, 0.01, 210, 70, 0.16, 0.05) + 0.9 * crack(r, t, 0.012, 0.16, 250, 3800, 0.006)
    x += 0.9 * air(r, t, 0.24, 0.16, 0.6, 500, 2300, 0.9)
    drops = grains(r, t.size, curve(t, (0, 0), (0.3, 20), (0.6, 60), (1.4, 6)), 0.003) * band(r, t.size, 700, 5200)
    x += 0.5 * one(resonate(drops, [(1150, 1), (1900, 0.7), (2800, 0.4)], 12, 0.1)) * after(t, 0.28)
    return room(r, x, 0.6, 0.18, 3600)


MINE = [n for n in make_fight.SOUNDS if n not in OTHERS]

if __name__ == "__main__":
    words = sys.argv[1:]
    target = os.path.join(synth.AUDIO, "Ferry")
    if "--to" in words:
        i = words.index("--to")
        target = words[i + 1]
        words = words[:i] + words[i + 2:]
    os.makedirs(target, exist_ok=True)
    with ProcessPoolExecutor(5) as pool:
        for text in pool.map(make_fight.make, [(n, 0, target) for n in MINE if not words or any(w.lower() in n.lower() for w in words)]):
            print(text, flush=True)
