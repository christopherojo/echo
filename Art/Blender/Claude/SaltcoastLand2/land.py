"""The shape of the whole Saltcoast as one height field (docs/DECISIONS.md D51; owner's notes N044, N047, N055 of 2026-12-25).

One land from the downs in the south to the way out behind the Guard-lord's court. Everything else asks it: the ground, its paint, the
rocks, plants and walls on it, the edge nobody crosses. Coordinates are Unity's own (x east, y up, z north, metres).

  z  84-226  the walk: out of a hollow, over the downs along the cliffs, up to the brow (the war front seen from afar), down past the
             old camp to the muster ground, where the first strip of the front begins
  z 226-307  the front's crossing, the broken gate, the gate's green, the silent road, the overlook: where they were, with room round them
  z 307-372  market, lock and yard stand on it; their floors are the market's and the kit's
  z 372-424  the cliff path, the lookout, the strand, two channels, the islet, the beach, the headland
  z 424-490  the Guard-lord's shelf, and a cut between the cliffs that leads on

The camera looks north, 29 degrees down, from 18 m south of the players and 11 m above them: nothing may stand higher than its line.
"""
import numpy as np
from landkit import *

SEA, BED = -1.5, -4.4                                                    # one sea for the whole stage, at the market's old level
BROW, CAMP, FRONT, QUAY, LOOKOUT, TERRACE, COURT = 10.5, 3.0, 0., .75, 4.4, 5.5, 6.5
CHANNEL = QUAY - .35

# x, z, height, half width: middle lines of the ways. The half width takes in the grass beside the track; people may walk on it.
WALK = [(-13, 82, 4., 5.), (-12, 92, 4.1, 5.6), (-5, 104, 4.9, 5.6), (5, 114, 6.2, 5.6), (11, 125, 7.8, 5.6), (8, 136, 9.2, 5.8), (0, 145, 10.2, 6.5), (-4, 153, BROW, 7.),
        (-3, 162, 9.6, 6.2), (5, 171, 7.4, 5.8), (14, 179, 5., 6.), (20, 188, CAMP, 7.), (19, 199, 1.5, 6.6), (14, 208, .3, 8.), (13, 216, FRONT, 9.), (13, 227, FRONT, 9.)]
CLIMB = [(12, 369, QUAY, 4.), (12, 374.6, QUAY, 4.2), (9.4, 380, 1.5, 4.2), (8.2, 386, 2.9, 4.2), (11.3, 391.6, 4., 5.), (17.6, 394, LOOKOUT, 6.), (25.2, 393, 3.9, 4.4), (31, 390.6, 2.4, 4.3), (36, 388.6, QUAY, 4.6)]
HEADLAND = [(58, 410, QUAY, 5.), (52.6, 412, 1.4, 4.4), (47, 413.4, 2.6, 4.6), (41, 414.2, 3.8, 4.8), (35, 415, 5., 4.6), (30, 416, TERRACE, 4.4)]
ONWARD = [(24.5, 439, COURT, 4.), (24.5, 447, COURT, 3.4), (25.5, 456, 6.9, 3.2), (29, 465, 7.4, 3.2), (32, 475, 7.8, 3.2), (33, 487, 8., 3.2)]
LINES = [curve(n) for n in (WALK, CLIMB, HEADLAND, ONWARD)]

# Rooms with soft edges: middle, radius, height.
ROOMS = [((-3.5, 153.), 9.5, BROW), ((19.5, 189.), 10.5, CAMP), ((13., 214.), 12.5, FRONT), ((13.2, 266.5), 9.4, FRONT), ((11.5, 279.), 8.2, FRONT), ((17., 394.), 8.2, LOOKOUT), ((37.4, 388.), 7., QUAY),
         ((58.6, 386.4), 9.4, QUAY), ((58.4, 410.), 7.6, QUAY), ((44.5, 413.8), 6.4, 3.05), ((24.5, 415.6), 8.6, TERRACE)]
# Level floors with straight edges, all of them laid or built on: x from, x to, z from, z to, height.
FIELD = (4., 22., 226., 260.)                                           # the crossing: as wide as the ranks are long
GREEN, SILENT = (5.4, 21., 260., 274.), (4.4, 18.6, 272., 290.)         # behind the gate; the silent road
OVERLOOK = (-1.5, 21.5, 288., 307.2)
STREET, STEPS, LOCK, YARD = (4., 18., 307.2, 333.), (9., 15., 333., 340.5), (4., 20., 340.5, 359.4), (1., 23., 359.4, 371.6)
WEST_CHANNEL, EAST_CHANNEL = (42., 50., 385.1, 390.9), (54.1, 59.9, 395., 403.)     # crossed along x; crossed along z
COURT_STEPS, SEA_COURT = (22., 27., 420.5, 423.4), (10.5, 38.5, 423.4, 441.6)
STRANDS = [(39., 42., 384.6, 391.4), (50., 53., 384.6, 391.4), (53.6, 60.4, 391., 395.), (53.6, 60.4, 403., 406.), (19., 30., 415., 420.5)]
STRAND_Y = (QUAY, QUAY, QUAY, QUAY, TERRACE)
BUILT = [STREET, STEPS, LOCK, YARD, SEA_COURT]                          # floors of their own: the ground stays below them

# The two armies' camps on either side of the crossing, and level ground for houses: x, z, width, depth, height.
TERRACES = [(-9, 390, 11, 9, 10.2), (-1.5, 402.5, 9.5, 9, 8.8), (-10.5, 410, 10, 9, 12), (-1.5, 420.5, 10, 9, 10.4), (-12, 372, 9, 9, 8.6), (-4, 435, 11, 9, 13), (8.6, 452.5, 10, 8, 12.2), (48, 431, 11, 9, 11.4)]

# The coast. Mainland in the south and west, with the harbour and the cove cut into its east side in the north.
SOUTH = [(-40, 40), (-34, 70), (-28, 92), (-24, 112), (-21, 128), (-18, 140), (-13.6, 147), (-13.8, 158), (-16.4, 166), (-15, 176), (-12, 186), (-13, 198), (-16, 210), (-19, 224), (-19, 240), (-15, 252), (-9, 262), (-5, 272), (-4, 282), (-6, 290),
         (-7, 300), (-9, 308), (-10, 320), (-15, 327), (-20, 336), (-24, 346), (-22, 352), (4, 350), (4, 341), (3.4, 334), (3.4, 312), (17, 308.4), (24, 307.4), (32, 309), (36.6, 312), (36.4, 333), (37.4, 344), (37, 352), (43, 356), (54, 352), (64, 338), (72, 322), (86, 306), (100, 296), (150, 286), (150, 40)]
NORTH = [(-90, 338), (4., 339), (4., 343.5), (1.4, 348), (-2.6, 353), (-4.6, 358), (-3.8, 364), (-1., 370), (3.4, 374.6), (4.6, 380), (4., 387), (5.2, 394), (7.6, 400), (8.6, 404), (6.6, 409), (5.4, 414), (5.6, 420), (7.4, 426), (8.2, 434), (8.4, 443), (12, 446), (20.6, 446), (20.8, 456), (24, 467), (27.4, 478),
         (28.4, 500), (28.4, 560), (-90, 560)]
EASTERN = [(40, 420.6), (40.6, 428), (40.6, 443), (36, 446), (28.6, 446), (29.6, 456), (33.6, 465), (36.6, 475), (37.4, 500), (37.4, 560), (112, 560), (104, 520), (92, 492), (78, 474), (70, 458), (70, 440), (72, 428), (70, 419), (64, 418.6), (58, 419.6), (50, 419), (45, 420)]
SHELF = [(4, 420), (8, 410), (15, 408.4), (28, 408.6), (40, 410), (43, 419), (43, 446), (6, 448), (3, 430)]
HILLSIDE = [(15.6, 373.4), (21, 375.6), (28, 380.6), (35, 382), (40, 382.6), (38, 393), (27, 400), (12, 402.4), (5, 394), (3, 384), (6, 375)]
FOOT = [(-1.4, 357.6), (3.4, 356.6), (20.6, 356.6), (25.4, 358.6), (26.2, 368), (22.6, 374.6), (15, 377.6), (2, 376.4), (-1.4, 370)]
PANS_BACK = [(18.9, 353.6), (36, 353.6), (41, 356.5), (38, 361.5), (32, 363.4), (26, 365), (20, 362)]
STACK = [(67.4, 383.4), (70.6, 385), (72, 389), (69.6, 393), (66.8, 392.4)]

# How high the southern country lies away from the ways: spot heights like a map maker's (x, z, height).
SPOTS = [(-26, 60, 5), (0, 60, 7), (30, 60, 14), (60, 60, 22), (-24, 84, 3.6), (-22, 100, 4.6), (2, 92, 7.5), (14, 100, 9.6), (28, 108, 13), (-16, 118, 6.2), (-6, 122, 7.2), (24, 128, 13), (-10, 134, 9), (22, 142, 13.5), (-14, 146, 10.4), (12, 154, 12.2),
         (24, 160, 12.6), (-13, 166, 9.6), (-8, 176, 7.8), (4, 186, 5), (-6, 190, 5), (-6, 206, 3), (32, 178, 10), (36, 194, 8.4), (32, 208, 4), (-8, 222, 1.6), (-12, 238, 1.7), (-3, 232, .35), (-3, 246, .35), (29, 226, .9), (30, 240, .9), (30, 254, 1.1), (0, 262, .8), (28, 266, 2.4),
         (27, 280, 2.8), (28, 294, 2.6), (30, 304, 1.2), (-2, 276, .5), (-4, 300, .2), (0, 320, -.15), (-6, 316, -.15), (-10, 334, -.15), (40, 318, 1.4), (39, 330, 1.7), (40, 342, 2.), (48, 330, 4.6), (54, 316, 8), (44, 300, 6), (44, 270, 7.5), (48, 240, 7), (48, 216, 11), (54, 190, 16), (54, 160, 21), (52, 128, 21),
         (72, 100, 28), (80, 150, 34), (80, 200, 28), (74, 240, 18), (74, 280, 15), (70, 305, 10), (110, 120, 42), (112, 200, 40), (112, 260, 26)]

def in_polygon(x, z, poly):
    best, inside = np.full_like(x, 1e9), np.zeros(x.shape, bool)
    for (ax, az), (bx, bz) in zip(poly, poly[1:] + poly[:1]):
        t = np.clip(((x - ax) * (bx - ax) + (z - az) * (bz - az)) / ((bx - ax) ** 2 + (bz - az) ** 2), 0, 1)
        best = np.minimum(best, np.hypot(x - ax - t * (bx - ax), z - az - t * (bz - az)))
        crosses = (az > z) != (bz > z)
        with np.errstate(divide="ignore", invalid="ignore"):
            inside ^= crosses & (x < (bx - ax) * (z - az) / (bz - az) + ax)
    return np.where(inside, best, -best)

# ---- where people walk -------------------------------------------------------------------------------------------------------------

def channel_floor(x, z, r, along_x):
    a, low, high = (x, r[0], r[1]) if along_x else (z, r[2], r[3])
    return QUAY - (QUAY - CHANNEL) * np.clip(np.minimum(a - low, high - a), 0, 1)

def wander(x, z):
    """The edge of a meadow is never a ruler's line."""
    return 1.1 * rough(x, z, 8, 211, 2)

def walk(x, z):
    """How far inside the walkable ground a place is (negative outside), and that ground's height."""
    x, z = np.asarray(x, float), np.asarray(z, float)
    soft = wander(x, z)
    inside, y = np.full_like(x, -1e9), np.zeros_like(x)
    near = [((z > 60) & (z < 250)), ((z > 340) & (z < 430)), ((z > 380) & (z < 445)), ((z > 420))]
    total = np.full_like(x, 1e-280)
    for line, m in zip(LINES, near):
        if not m.any():
            continue
        d, h = trail(x[m], z[m], [line])
        w = np.exp(np.clip(2.2 * d, -300, 50))
        inside[m] = np.maximum(inside[m], d + (soft[m] if line is LINES[0] else .35 * soft[m]))
        y[m], total[m] = y[m] + w * h, total[m] + w
    y = y / total
    for (cx, cz), r, level in ROOMS:
        d = r + soft * (.9 if cz < 240 else .4) - np.hypot(x - cx, z - cz)
        reach = np.clip(8 * np.abs(level - y), 2.4, 9)                  # the more there is to climb, the longer the slope: nowhere over 24 degrees
        inside, y = np.maximum(inside, d), y + (level - y) * smooth(-.1, 1, (d + .2 * reach) / reach)
    for r, level in [(FIELD, FRONT), (GREEN, FRONT), (SILENT, FRONT), (OVERLOOK, FRONT), (STREET, FRONT), (YARD, QUAY)] + list(zip(STRANDS, STRAND_Y)):
        d = in_rect(x, z, r)
        inside, y = np.maximum(inside, d), y + (level - y) * smooth(-4.6 if r in STRANDS else -2.4, 0, d)
    ramp = lambda r, a, b: a + (b - a) * np.clip((z - r[2]) / (r[3] - r[2]), 0, 1)
    for r, floor in ((STEPS, lambda: ramp((0, 0, 333., 334.3), FRONT, QUAY)), (LOCK, lambda: QUAY), (WEST_CHANNEL, lambda: channel_floor(x, z, WEST_CHANNEL, True)), (EAST_CHANNEL, lambda: channel_floor(x, z, EAST_CHANNEL, False)),
                     (COURT_STEPS, lambda: ramp(COURT_STEPS, TERRACE, COURT)), (SEA_COURT, lambda: COURT)):
        beyond = 3.4 if r in (WEST_CHANNEL, EAST_CHANNEL) else 0         # the channels' floors run on to both sides, where the tide comes and goes
        wide = (r[0], r[1], r[2] - beyond, r[3] + beyond) if r is WEST_CHANNEL else (r[0] - beyond, r[1] + beyond, r[2], r[3])
        inside, y = np.maximum(inside, in_rect(x, z, r)), np.where(in_rect(x, z, wide) >= 0, floor(), y)
    return inside, y

# ---- how high the ground may be before it hides the way from the camera ---------------------------------------------------------------

STEP, X0, X1, Z0, Z1 = .5, -90., 150., 44., 560.
_x, _z = np.meshgrid(np.arange(X0, X1, STEP), np.arange(Z0, Z1, STEP))
def _caps():
    inside, y = walk(_x, _z)
    cap = np.full(_x.shape, 1e9)
    for k in range(1, 40):
        seen = np.where(inside[k:] > -.1, y[k:] + .3 + .52 * k * STEP, 1e9)
        cap[:-k] = np.minimum(cap[:-k], seen)
    for by in range(1, 5):
        cap = np.minimum(cap, np.minimum(np.roll(cap, 1, 1), np.roll(cap, -1, 1)))
    # A slope and not a comb: the line is drawn on past its sides, and smoothed downward.
    cap = np.minimum(cap, 60)
    for k in range(24):
        cap = np.minimum(cap, np.minimum(np.roll(cap, 1, 1), np.roll(cap, -1, 1)) + .45)
    low = cap
    for _ in range(5):
        low = (low + np.roll(low, 1, 0) + np.roll(low, -1, 0) + np.roll(low, 1, 1) + np.roll(low, -1, 1)) / 5
    return np.minimum(low, cap)
CAP = _caps()
def cap_at(x, z):
    i, k = np.clip((x - X0) / STEP, 0, CAP.shape[1] - 1.001), np.clip((z - Z0) / STEP, 0, CAP.shape[0] - 1.001)
    a, b = i.astype(int), k.astype(int)
    u, v = i - a, k - b
    return (CAP[b, a] * (1 - u) + CAP[b, a + 1] * u) * (1 - v) + (CAP[b + 1, a] * (1 - u) + CAP[b + 1, a + 1] * u) * v

# ---- the land round the ways ---------------------------------------------------------------------------------------------------------

def cliff(x, z, inside, top, run, seed):
    """Up from the sea bed to a top, over this many metres, in ledges."""
    ragged = inside + 1.7 * rough(x, z, 7, seed) + .5 * rough(x, z, 1.8, seed + 5, 2)
    h = BED + (top - BED) * smooth(0, run, ragged)
    q = h / 2.6 + .5 * rough(x, z, 9, seed + 9, 2)
    ledges = (np.floor(q) + smooth(.3, .95, q - np.floor(q)) - (q - h / 2.6)) * 2.6
    return np.where((ragged > 0) & (ragged < run), h + (np.minimum(ledges, top) - h) * .7, h)

def downs(x, z):
    """The rolling country of the south: soft, with a few beds of chalk breaking through on the steep sides."""
    h = relief(x, z, SPOTS, 8.) + 1.1 * rough(x, z, 22, 241) * smooth(-8, 6, np.abs(x - 10) - 14) + .3 * rough(x, z, 6, 242, 2)
    return h + 7 * ridged(x, z, 55, 243) * smooth(56, 110, x) * smooth(330, 280, z)

def land(x, z, inside, y):
    """The land without the ways cut into it."""
    n = rough(x, z, 7, 3)
    southern = downs(x, z)
    h = cliff(x, z, in_polygon(x, z, SOUTH), southern, 2.6, 7)
    d = in_polygon(x, z, NORTH)
    h = np.maximum(h, cliff(x, z, d, (7.4 + 5.5 * smooth(0, 16, d) + 5 * smooth(18, 60, d) + 1.4 * n) * smooth(334, 356, z - 1.2 * np.minimum(0, x + 9)), 3.4, 11))
    d = in_polygon(x, z, EASTERN)
    h = np.maximum(h, cliff(x, z, d, 8.8 + 5 * smooth(0, 20, d) + 1.6 * n, 3.2, 23))
    h = np.maximum(h, cliff(x, z, in_polygon(x, z, SHELF), TERRACE - .25 + .25 * n, 3., 31))
    slope = .3 + 3.7 * smooth(376, 391, z) * (1 - .85 * smooth(24, 36, x))
    h = np.maximum(h, cliff(x, z, in_polygon(x, z, HILLSIDE), slope + .3 * n, 3., 37))
    h = np.maximum(h, cliff(x, z, in_polygon(x, z, FOOT), .6 + .1 * n, 2.6, 41))
    h = np.maximum(h, cliff(x, z, in_polygon(x, z, PANS_BACK), .7 + .3 * n, 3., 43))
    h = np.maximum(h, cliff(x, z, in_polygon(x, z, STACK), 2.6 + .8 * n, 2.2, 47))
    # What the ways stand on, and the shelves of wet sand the tide runs in over.
    h = np.maximum(h, cliff(x, z, inside + 3.2, y - .12 + .1 * n, 2.6, 53))
    for r, along_x in ((WEST_CHANNEL, True), (EAST_CHANNEL, False)):
        across = np.abs(z - (r[2] + r[3]) / 2) if along_x else np.abs(x - (r[0] + r[1]) / 2)
        between = np.minimum(x - r[0], r[1] - x) if along_x else np.minimum(z - r[2], r[3] - z)
        ragged = between + .8 * rough(x, z, 4.5, 67, 2) * smooth(2.8, 5, across) + .3 * np.maximum(0, across - 4)
        h = np.maximum(h, np.where(ragged > -.5, CHANNEL - .02 - 4 * smooth(3.6, 12, across + 1.6 * rough(x, z, 4, 69, 2)) + .1 * n * smooth(3, 4.5, across), -9))
    for cx, cz, w, deep, level in TERRACES:
        h = h + (level - h) * smooth(-1.6, 0, in_rect(x, z, (cx - w / 2, cx + w / 2, cz - deep / 2, cz + deep / 2)))
    return h

HARBOUR = (18.8, 35.4, 309., 355.)                                       # the market's basin and its salt pans, which stand on its bed
def height(x, z):
    """The ground, with the ways in it."""
    x, z = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float))
    inside, y = walk(x, z)
    wild = land(x, z, inside, y)
    away = -inside + (.7 * rough(x, z, 5, 61) + .25 * rough(x, z, 1.6, 62, 2)) * smooth(.4, 2, -inside)
    up = wild > y                                                       # banks rise steeply enough to stop people; the seaward side falls off
    t = np.where(up, smooth(.05, 2.4, away), smooth(.2, 1.7, away))
    h = y + (wild - y) * t
    # Banks at the ways' edges: a shoulder of turf that says where the way ends.
    h = h + .34 * smooth(0, .8, -inside) * smooth(4., 1.6, -inside) * smooth(-1.5, 0, wild - y) * (z < 306)
    h = h + .04 * rough(x, z, 1.1, 63, 2) * smooth(.1, .8, -inside)
    h = np.where(inside > -.02, y, np.minimum(h, cap_at(x, z)))
    hold = smooth(-.8, .4, in_rect(x, z, HARBOUR))
    h = h + (np.minimum(h, -3.4) - h) * hold
    for r in BUILT:
        low = (COURT - .35) if r is SEA_COURT else -.35 if r is STREET else -.1 if r is STEPS else -3. if r is LOCK else .3
        h = np.where(in_rect(x, z, r) > -.35, np.minimum(h, low), h)
    return h
