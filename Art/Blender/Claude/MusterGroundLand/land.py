"""The shape of the Muster Ground (docs/gameplay/guard-boss-drum/DESIGN.md): numbers only, no Blender.

A level round place under the pass, 31 m across. The rock stands round its northern half in ledges like the rows of a theatre; that is where
the company stood when it was mustered. In the north the pass goes on, in the south a ramp comes up, and beside it the mountain falls away.
Coordinates are Unity's own (x east, y up, z north, metres); the middle of the ground is 0, 0, 0.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import numpy as np
from landkit import smooth, rough, ridged, relief, trail, curve

R = 15.5                                                               # the ground
POST = (0, 9.6)                                                        # where she drums
RAMP = [(0, -30, -3, 3.6), (0, -25, -2.7, 4.3), (.4, -20, -1.5, 3.2), (0, -15.4, 0, 3.6), (0, -12, 0, 3.4)]
PASS = [(0, 12, 0, 3), (0, 16, 0, 2.9), (-.4, 21, .7, 2.7), (.6, 27, 2.0, 2.6), (.2, 32, 2.6, 2.6)]
LINES = [curve(RAMP), curve(PASS)]
# The rows: from this far out, that much higher (m).
LEDGES = [(16.1, 1.25), (19.3, 1.6), (22.6, 1.9)]
SPOTS = [
    # the theatre's back wall and the pass
    (-7, 29, 12), (7, 30, 13), (-6, 38, 17), (8, 39, 18), (-17, 27, 13), (18, 27, 14), (-27, 20, 13), (28, 19, 12), (-22, 38, 22), (24, 39, 21), (0, 50, 16), (-12, 52, 26), (14, 52, 25),
    (-36, 30, 20), (38, 30, 19), (-31, 8, 11), (32, 7, 10), (-42, 12, 13), (44, 12, 12), (-50, 40, 24), (52, 40, 25), (-34, 54, 30), (36, 55, 31), (0, 62, 28),
    # its ends, broken off
    (-27, -5, 4), (27, -6, 5), (-37, -8, 1), (38, -8, 0), (-52, 4, 2), (52, 2, 3),
    # the depth in the south, under the cloud
    (-19, -14, -8), (19, -14, -9), (-10, -19, -13), (10, -19, -12), (-9, -28, -17), (9, -28, -17), (-26, -22, -18), (26, -22, -18), (0, -38, -18), (-20, -40, -22), (22, -40, -22), (-48, -24, -20), (48, -24, -20), (-52, -46, -22), (52, -46, -22),
]

def walk(x, z):
    """How far inside the walkable ground a place is (negative outside), and that ground's height."""
    inside, y = trail(x, z, LINES)
    d = R - np.hypot(x, z)
    return np.maximum(inside, d), y * (1 - smooth(-1.4, .5, d))

def northern(x, z):
    """1 where the ledges stand, 0 in the south."""
    off = np.degrees(np.abs(np.arctan2(x, z)))
    return smooth(112, 92, off + 5 * rough(x, z, 9, 11))

def height(x, z):
    x, z = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float))
    inside, y = walk(x, z)
    wild = relief(x, z, SPOTS, 2.8) + 2.0 * rough(x, z, 9, 21) + .6 * rough(x, z, 2.6, 22, 2)
    r = np.hypot(x, z) + .55 * rough(x, z, 6, 31) + .2 * rough(x, z, 1.7, 32, 2)
    rows = sum(up * smooth(at, at + .75, r) for at, up in LEDGES)
    back = rows + (wild - rows) * smooth(24.2, 28.5, r)
    # In the south it falls away behind a lip of stones.
    away = -inside + .8 * rough(x, z, 5, 23) + .3 * rough(x, z, 1.6, 24, 2)
    drop = y + (np.minimum(wild, 6) - y) * smooth(.9, 4.6 + 1.2 * rough(x, z, 11, 25, 2), away)
    h = drop + (back - drop) * northern(x, z)
    # The pass is cut through all of it.
    cut, floor = trail(x, z, LINES[1:])
    open_ = smooth(.35, 2.6 + .5 * rough(x, z, 4, 35), -cut + .5 * rough(x, z, 3, 36, 2))
    h = np.where((z > 8) & (np.abs(x) < 12), floor + (h - floor) * open_, h)
    # Cliffs stand in broken steps.
    q = h / 2.7 + .6 * rough(x, z, 10, 26, 2)
    steps = h + (np.floor(q) + smooth(.25, .95, q - np.floor(q)) - q) * 2.7
    wilds = np.maximum(smooth(24.5, 29, r) * northern(x, z), smooth(1.4, 4, away) * (1 - northern(x, z)))
    h = h + (steps - h) * .75 * wilds
    h = h + .16 * smooth(-.1, .8, -inside) * (1 - wilds) + .05 * rough(x, z, 1.1, 27, 2) * smooth(.1, .8, -inside)
    return np.where(inside > -.02, y, h)

def far_height(x, z):
    away = np.hypot(x, z)
    crags = 66 * ridged(x + 11, z, 95, 41, 4) ** 1.6 - 24 + 8 * rough(x, z, 22, 43)
    peaks = 200 * ridged(x + 90, z - 30, 230, 47, 5) ** 1.5 - 20
    h = crags + (peaks - crags) * smooth(120, 300, away)
    # The way the pass goes: a white saddle between two mountains.
    return h - 30 * np.exp(-((x + 4) / 30) ** 2) * smooth(60, 120, z) * smooth(420, 300, z) + 14 * smooth(50, 80, z) * smooth(140, 90, z)
