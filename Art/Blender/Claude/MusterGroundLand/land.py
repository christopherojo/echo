"""The shape of the Muster Ground (docs/gameplay/guard-boss-drum/DESIGN.md): numbers only, no Blender.

A level round place under the pass, 31 m across, and round it the stands Highmarch cut into the slope for those who came to watch: in the north
and at the sides two tiers of four rows with a way along between them, in the south only a few low ones, so that nothing there hides the ground.
In the north the pass goes on, in the south a ramp comes up, and beside it the mountain falls away.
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
# The stands. A step begins this far out, and lies this high (m): the way behind the wall, four rows, the way along, four more rows, the way under the back wall.
WALL = 16.1
TIERS = [(WALL, 1.3), (17.25, 1.65), (18.25, 2.15), (19.25, 2.65), (20.25, 3.15), (21.25, 3.2), (22.75, 4.75), (23.75, 5.35), (24.75, 5.95), (25.75, 6.55), (26.75, 6.6)]
LOWER, UPPER = TIERS[1:5], TIERS[6:10]
# In the south: sunk behind the lip.
WINGS = [(16.75, -.6), (17.85, -.35), (18.95, -.1), (20.05, -.1)]
BACK, WING_BACK = 27.5, 20.7
# In degrees from the north: where the high ones begin beside the pass (m from its middle) and end, and between which the low ones lie.
PASS_SIDE, HIGH_TO, WING = 5.7, 101, (106, 151)
# Stairs, and doors in the upper wall, on both sides (degrees); how wide those are (m).
AISLES, DOORS = (33, 57, 80), (45, 68.5, 90.5)
STAIR, DOOR = 1.3, 1.7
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

def bearing(x, z):
    """Degrees from the north, on either side."""
    return np.degrees(np.abs(np.arctan2(x, z)))

def northern(x, z):
    """1 where the high stands are, 0 in the south."""
    return smooth(HIGH_TO + 4, HIGH_TO + 1, bearing(x, z))

def winged(x, z):
    """1 where the low stands are."""
    off = bearing(x, z)
    return smooth(WING[0] - 3, WING[0], off) * smooth(WING[1] + 3, WING[1], off)

def under(steps, r, fall=.16):
    """The slope the rows are set into: a little lower than each where it begins, and snow in its corner behind."""
    at, up = [steps[0][0] + .12, steps[0][0] + .62], [0, steps[0][1] - .08]
    if steps[0][1] < 0:
        at = [a - .4 for a in at]
    for (a, h), (b, _) in zip(steps[1:], steps[2:] + [(steps[-1][0] + 1.5, 0)]):
        at += [a + .1, b - .1]
        up += [h - fall - .1, h + (.05 if b - a < 1.2 else -.1)]
    return np.interp(r, at, up)

def height(x, z):
    x, z = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float))
    inside, y = walk(x, z)
    wild = relief(x, z, SPOTS, 2.8) + 2.0 * rough(x, z, 9, 21) + .6 * rough(x, z, 2.6, 22, 2)
    r = np.hypot(x, z)
    # Nobody has swept them: here and there a drift lies over a row.
    drifts = .34 * np.maximum(0, rough(x, z, 4.5, 31, 2) - .12) * smooth(17, 18, r)
    back = under(TIERS, r) + drifts
    # The ways in under the upper rows are level.
    door = np.min([np.abs(bearing(x, z) - a) for a in DOORS], axis=0) * np.pi / 180 * r < DOOR / 2 + .5
    back = np.where(door & (r > 21.5) & (r < 24.6), 3.08, back)
    back = back + (wild - back) * smooth(BACK - .2, BACK + 3.4, r + .9 * rough(x, z, 6, 33))
    # In the south it falls away behind a lip of stones, or behind the low rows.
    wing = winged(x, z)
    y = y + (under(WINGS, r) + .6 * drifts - y) * wing * smooth(R + .5, R + 1.1, r)
    away = -inside + .8 * rough(x, z, 5, 23) + .3 * rough(x, z, 1.6, 24, 2) - wing * (WING_BACK - R - .6)
    drop = y + (np.minimum(wild, 6) - y) * smooth(.9, 4.6 + 1.2 * rough(x, z, 11, 25, 2), away)
    h = drop + (back - drop) * northern(x, z)
    # The pass is cut through all of it.
    cut, floor = trail(x, z, LINES[1:])
    open_ = smooth(.35, 2.6 + .5 * rough(x, z, 4, 35), -cut + .5 * rough(x, z, 3, 36, 2))
    h = np.where((z > 8) & (np.abs(x) < 12), floor + (h - floor) * open_, h)
    # Cliffs stand in broken steps.
    q = h / 2.7 + .6 * rough(x, z, 10, 26, 2)
    steps = h + (np.floor(q) + smooth(.25, .95, q - np.floor(q)) - q) * 2.7
    wilds = np.maximum(smooth(BACK, BACK + 3.5, r) * northern(x, z), smooth(1.4, 4, away) * (1 - northern(x, z)))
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
