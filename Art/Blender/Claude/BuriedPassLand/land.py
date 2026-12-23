"""The shape of the Buried Pass, as one height field (docs/DECISIONS.md D51).

Drawn toward docs/gameplay/highmarch/02-ram.png and docs/splashart/15-highmarch-tangle.png: Highmarch's tangled zone, behind the
keep. An avalanche once buried a convoy here, and the network runs it backwards: snow and wagons climb the slopes again.
Coordinates are Unity's own (x east, y up, z north, metres). The camera looks north, so nothing tall stands south of the way.

The route. Out of the keep's back door in the west (-8, 2) into a small court, down to the hollow (33, 30) where the first wagons
lie, back west over a shoulder to the windbreak (7, 50), and from there up the gale road, a long bend round the chute the avalanche
climbs, to the lee (27, 99) behind a shoulder of rock. A causeway over the cloud leads to the round court (30, 138), 17 m from its
middle to its wall. Behind it the slope goes up into the sky. The way on leaves it in the north-west, to an arch (0, 164).
"""
import numpy as np
from landkit import *

DOOR, HOLLOW, BREAK, LEE, COURT, ARCH = 0., -1.6, 3., 11.4, 13.5, 16.
MIDDLE, RADIUS = (30., 138.), 17.

# x, z, height, half width: middle lines.
DESCENT = [(4, 6, DOOR, 3.4), (11, 11.6, -.5, 3), (18, 17, -1.2, 3), (26, 23, HOLLOW, 3.6)]
SHOULDER = [(29, 37, HOLLOW, 3.4), (24.4, 42.6, -.6, 2.9), (17.6, 45.6, 1., 2.8), (11, 48.4, 2.6, 3.2)]
GALE = [(7, 51, BREAK, 4), (2.4, 58, 4.2, 4), (-1.6, 67, 5.9, 4), (-1.8, 77, 7.6, 4), (2.6, 86, 9., 4), (10, 92.6, 10.2, 4), (18.4, 96.8, 11.2, 4), (24, 98.6, LEE, 4)]
CAUSEWAY = [(29.4, 102, LEE, 3), (31, 106.6, 11.8, 2.8), (31, 113, 12.8, 2.8), (30.2, 119, COURT, 3), (30, 122, COURT, 3.2)]
ONWARD = [(15.6, 147.2, COURT, 3), (11, 151.4, 13.8, 2.6), (6.4, 156.4, 14.8, 2.6), (2, 161.4, ARCH, 3)]
LINES = [curve(n) for n in (DESCENT, SHOULDER, GALE, CAUSEWAY, ONWARD)]
LEVELS = [("disc", (0, 2, 7.4), DOOR), ("disc", (33, 30, 10.4), HOLLOW), ("disc", (7, 50, 6), BREAK), ("disc", (27, 99, 6), LEE), ("disc", (*MIDDLE, RADIUS), COURT), ("disc", (0, 164, 5), ARCH)]

# The low walls in the court: middle, half length, turn (degrees; 0 lies east and west). They are pieces of their own.
WALLS = [((21., 133.4), 2.7, 12.), ((39.6, 132.2), 2.7, -14.), ((30.6, 146.), 2.7, 3.)]

NORTH = 178.                                                           # where the country beyond begins
# Spot heights of the mountain round the way: x, z, height.
SPOTS = [
    # the gorge in the south
    (-40, -26, -24), (0, -22, -22), (30, -16, -24), (62, -20, -22), (14, -8, -16), (24, 6, -14), (38, 10, -15), (52, 14, -13), (-10, -14, -14),
    # the keep's rock in the west
    (-14, 4, 1), (-22, 10, 4), (-20, -8, -2), (-14, 16, 5), (-26, 26, 10), (-40, 10, -6), (-4, 15, -4), (4, 18, -11), (14, 27, -13), (-8, 28, -6),
    # east of the hollow
    (47, 26, 7), (50, 36, 13), (58, 28, 16), (46, 44, 8), (66, 44, 24), (74, 24, 14), (38, 44, 1), (62, 10, -6),
    # between the hollow and the windbreak, and the wall over it
    (20, 34, -12), (12, 38, -14), (2, 40, -10), (-8, 44, -2), (-5, 54, 8), (-12, 50, 8), (-9, 64, 13), (-20, 58, 18), (-10, 76, 16), (-9, 88, 18), (-24, 74, 28), (-20, 92, 27), (-4, 95, 17), (3, 101, 18), (12, 102, 17), (17, 106, 15), (-34, 60, 22), (-40, 90, 30),
    # the chute the avalanche climbs: under the road all the way, open to the south
    (12, 60, -9), (20, 54, -12), (28, 50, -10), (9, 68, -6), (18, 68, -7), (28, 64, -11), (9, 78, -1), (18, 78, -2), (28, 76, -8), (14, 86, 4), (22, 88, 3), (30, 88, -3), (38, 58, -14), (42, 72, -16), (46, 88, -16),
    # beside the lee and under the causeway
    (36, 96, 2), (36, 104, 1), (22, 108, 5), (24, 114, -8), (42, 108, -15), (38, 116, -13), (14, 114, 2), (8, 118, -8), (54, 104, -18),
    # round the court: cloud in the south and east, the great slope in the north
    (18, 121, -13), (42, 121, -14), (52, 128, -15), (54, 140, -10), (51, 152, 4), (8, 130, -12), (8, 140, -4), (44, 160, 24), (34, 162, 23), (24, 162, 22), (15.4, 158, 19), (30, 172, 38), (44, 174, 42), (16, 174, 37), (62, 160, 24), (66, 174, 44), (70, 134, -14),
    # beside the way on
    (0, 150, 4), (-4, 158, 12), (4, 150, 6), (12, 162, 19), (-7, 168, 21), (0, 173, 27), (8, 170, 28), (-12, 160, 14), (-22, 150, 4), (-24, 170, 26), (-20, 130, -10), (-24, 112, 10), (-40, 130, -8), (-44, 160, 10), (-6, 108, 14),
]

def level_in(x, z, kind, shape):
    return in_rect(x, z, shape) if kind == "rect" else shape[2] - np.hypot(x - shape[0], z - shape[1])

def walk(x, z):
    """How far inside the walkable ground a place is (negative outside), and that ground's height."""
    inside, y = trail(x, z, LINES)
    for kind, shape, level in LEVELS:
        d = level_in(x, z, kind, shape)
        inside, y = np.maximum(inside, d), y + (level - y) * smooth(-1.6, .4, d)
    return inside, y

STEP = .5
_x, _z = np.meshgrid(np.arange(-60, 90, STEP), np.arange(-40, 200, STEP))
def _caps():
    """How high the ground may stand at a place before the camera, looking north and 50 degrees down, loses the way behind it."""
    inside, y = walk(_x, _z)
    cap = np.full(_x.shape, 1e9)
    for k in range(1, 32):
        seen = np.where(inside[k:] > -.1, y[k:] + .3 + .82 * k * STEP, 1e9)
        cap[:-k] = np.minimum(cap[:-k], seen)
    return np.minimum(np.minimum(cap, np.roll(cap, 1, 1)), np.roll(cap, -1, 1))
CAP = _caps()
def cap_at(x, z):
    i, k = np.clip((x + 60) / STEP, 0, CAP.shape[1] - 1.001), np.clip((z + 40) / STEP, 0, CAP.shape[0] - 1.001)
    a, b = i.astype(int), k.astype(int)
    return np.minimum(np.minimum(CAP[b, a], CAP[b, a + 1]), np.minimum(CAP[b + 1, a], CAP[b + 1, a + 1]))

LEDGE = (30., 161., 22.4)
def height(x, z):
    """The top of the ground: the way, a shoulder beside it, and then the mountain in broken steps, or smooth where the avalanche runs."""
    x, z = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float))
    inside, y = walk(x, z)
    snow = slide_at(x, z)
    wild = relief(x, z, SPOTS, 2.8) + (2.2 * rough(x, z, 9, 121) + .7 * rough(x, z, 2.6, 122, 2)) * (1 - .8 * snow)
    away = -inside + .9 * rough(x, z, 5, 123) + .35 * rough(x, z, 1.6, 124, 2)
    run = 2.6 + 1.1 * rough(x, z, 11, 125, 2) + 3.4 * snow
    t = smooth(.35, np.maximum(run, 1.4), away)
    h = y + (wild - y) * t
    q = h / 2.7 + .6 * rough(x, z, 10, 126, 2)
    ledges = h + (np.floor(q) + smooth(.25, .95, q - np.floor(q)) - q) * 2.7
    h = np.where(t < .02, h, h + (ledges - h) * .75 * (1 - snow) * smooth(0, .3, t) * smooth(1.2, 4, np.abs(wild - y)))
    # What the avalanche left: long furrows up and down the slope.
    h = h + snow * t * (.45 * np.sin(x * 1.05 + 2.4 * rough(x, z, 14, 128, 2)) + .5 * rough(x, z, 3.4, 129, 2))
    # The ledge the ram calls the avalanche from.
    h = h + (LEDGE[2] - h) * smooth(5.4, 3.2, np.hypot(x - LEDGE[0], z - LEDGE[1])) * smooth(.6, 1.6, -inside)
    h = h + .22 * smooth(-.1, .7, -inside) * (1 - t) + .05 * rough(x, z, 1.1, 127, 2) * smooth(.1, .8, -inside)
    return np.where(inside > -.02, y, np.where(inside > -.4, h, np.minimum(h, cap_at(x, z))))

def slide_at(x, z):
    """Where the avalanche runs (0 to 1): the chute beside the gale road, and the slope behind the court."""
    chute = smooth(-2, 5, 15 + 6 * rough(x, z, 20, 131) - np.hypot((x - 20) / 1.1, (z - 72) / 1.75))
    slope = smooth(150, 157, z) * smooth(10, 18, x) * smooth(66, 54, x)
    return np.maximum(chute, slope)

FAR = (-330., 380., NORTH - 2, 620.)
def far_height(x, z):
    """The country beyond: the slope goes on up to a ridge, crags stand in the cloud, then peaks."""
    away = np.hypot(x - 20, z - 60)
    crags = 74 * ridged(x, z, 95, 141, 4) ** 1.6 - 28 + 8 * rough(x, z, 22, 143)
    peaks = 200 * ridged(x + 40, z, 230, 147, 5) ** 1.5 - 20
    h = crags + (peaks - crags) * smooth(210, 380, away)
    ridge = np.exp(-((x - 34) / 46) ** 2 - ((z - 214) / 34) ** 2)
    h = h + ridge * (74 + 12 * rough(x, z, 26, 151) - h)
    q = h / 5 + .6 * rough(x, z, 24, 152)
    return h + (np.floor(q) + smooth(.3, .9, q - np.floor(q)) - q) * 5 * .6 * smooth(320, 200, z) * (1 - .8 * ridge)
