"""The shape of the salt pans, as one height field (docs/DECISIONS.md D51).

Drawn toward docs/gameplay/saltcoast/07-mirror-ray.png and docs/splashart/11-saltcoast-tangle.png: salt pans as flat as a mirror,
stone causeways edged with blue tiles, heaps and floes of salt, broken aqueducts that hang in a lilac sky.
Coordinates are Unity's own (x east, y up, z north, metres). The camera looks north, so nothing tall stands south of the way.

It is a field, not a road. From the landing on the sea wall (0, 0) stairs lead down to the apron (6, 18), and from there everything
lies open. A tide that isn't there any more still runs over it from the sea in the west, waist deep: the low ground is only safe
between two waves, and whatever stands HIGH or higher (blue tiles, white floes) always is. In the middle stands the tide house
(0, 47). Three things have to be done, in any order, before the gate in the north (6, 84) opens:
  west        the wreck (-31, 42): its bell has to be rung out
  north-west  the pump mill's two valves (-31, 70) and (-18, 74), out on the low ground
  east        the salt store (37, 66), over the deep water, by the baskets of the old ropeway from the crane (27, 27)
From the store the top of a broken aqueduct leads back to the gate. Behind the gate lies the Ray's pool (6, 107), and past it the
old quay (-26, 122).
"""
import numpy as np
from landkit import *

WALL, HIGH, PAN, TOP, BED = 6., 1.3, 0., 5., -6.                       # the landing; causeways and floes; the pans; crane and store; deep water
WATER = .1                                                             # the mirror
CREST = 1.                                                             # how high the tide's wave stands: nothing of HIGH is under it

# x, z, height, half width: middle lines.
DOWN = [(3.4, 1.6, WALL, 2.4), (8.6, 3.6, 5.3, 2.1), (13.6, 7.4, 3.8, 2.1), (14.8, 12.4, 2.4, 2.2), (11.4, 16.4, HIGH, 2.8), (7, 18, HIGH, 4)]
ROAD_A = [(5.6, 20, HIGH, 2.2), (3.4, 25, HIGH, 1.9), (-.6, 29.4, HIGH, 1.8), (-2.2, 31.6, HIGH, 1.7)]
ROAD_B = [(-2.6, 36.6, HIGH, 1.7), (-1.4, 40, HIGH, 2), (0, 44, HIGH, 2.4)]
ROAD_C = [(1, 52, HIGH, 2.2), (3.6, 57, HIGH, 1.8), (7.4, 60.6, HIGH, 1.7)]
ROAD_D = [(10.4, 66.4, HIGH, 1.7), (10, 71, HIGH, 1.9), (7, 76, HIGH, 2.8)]
WEST = [(-6, 47.6, HIGH, 1.7), (-11, 49.4, HIGH, 1.5), (-15.4, 48.4, HIGH, 1.4)]
CRANE = [(14.6, 22.2, PAN, 1.8), (17.4, 21, HIGH, 1.8), (21, 21.2, 2.7, 1.7), (24.6, 23.2, 4.4, 1.8), (26.6, 25.4, TOP, 2.4)]
PASSAGE = [(6, 80, HIGH, 3), (6, 86, HIGH, 2.7), (6, 89.6, HIGH, 3.6), (6, 92.4, .9, 3), (6, 95, PAN, 3)]
OUT = [(-7, 115, PAN, 2), (-10.4, 117.6, .7, 1.9), (-13.6, 119.8, HIGH, 1.9), (-19, 121.8, HIGH, 2.2), (-25, 122.4, HIGH, 2.8),
       (-34, 122.8, HIGH, 2.8), (-46, 123.2, HIGH, 2.8), (-58, 123.6, HIGH, 2.8)]
PLANK = [(-21.4, 35.2, HIGH, 1.5), (-24, 37.6, 1.9, 1.3), (-27.4, 40.8, 3.2, 1.3)]           # the wreck's mast lies here
LINES = [curve(n) for n in (DOWN, ROAD_A, ROAD_B, ROAD_C, ROAD_D, WEST, CRANE, PASSAGE, OUT)]
STAIRS = [curve(n) for n in (DOWN, CRANE)]
ROADS = [curve(n) for n in (ROAD_A, ROAD_B, ROAD_C, ROAD_D, WEST, PASSAGE, OUT)]

HUB, APRON, FORE, REFUGE, QUAY = (0, 47, 6.6), (6.6, 18, 4.8), (6, 78, 5.2), (6, 89.4, 3.8), (-26, 122.6, 5.6)
PAVED = [(*HUB, HIGH), (*APRON, HIGH), (*FORE, HIGH), (*REFUGE, HIGH), (*QUAY, HIGH), (0, 0, 5.6, WALL)]
CRANE_TOP, STORE, RACKS = (27.6, 27.2, 3.5), (37, 66.8, 6.4), [(27.3, 40, 1.9), (29.7, 51.6, 1.9)]
TOWERS = [(*CRANE_TOP, TOP), (*STORE, TOP), *[(*r, TOP) for r in RACKS]]
MOUND = (-31, 40.6, 9.4)
# Floes of salt that never went under: x, z, radius.
FLOES = [(-11.6, 24.4, 2.9), (-21.4, 28.6, 2.5), (-12.6, 35.6, 2.4), (13.2, 32.4, 2.7), (13.4, 43.6, 2.4), (-20, 52, 2.3), (-10.6, 58.4, 2.7), (-22, 62, 2.3), (15.4, 56, 2.5),
         (-5.4, 67.4, 2.4), (-30.6, 57, 2.6), (16.4, 68.6, 2.6), (-37, 27, 2.9), (-40.6, 56.4, 2.4), (-25.6, 79.4, 2.5), (-11.4, 76.6, 2.4), (-39.6, 68, 2.5), (2.6, 68.8, 1.9), (17.6, 28, 1.9), (-29.6, 20.6, 2.6)]
SHELVES = [(-4.4, 101.4, 1.7), (15.6, 103, 1.7), (4.6, 114.6, 1.9)]      # in the pool: over its wakes, but no higher
SHELF = .75
VALVES = [(-31, 70), (-18, 74)]
MILL = (-41.5, 79.5)

# The wreck: stern, bow, half its width, and its deck's height at both ends.
STERN, BOW, BEAM, DECK = (-39.2, 35.6), (-24.2, 47.2), 3., (4.1, 3.)
# The aqueduct's top: from, to, along its line, half width. Between them it has fallen in.
SPANS = [((32.4, 70.2), (27.4, 72.8)), ((24.7, 74.1), (19.6, 76.2)), ((16.8, 77.2), (11.8, 78.8))]      # gaps of 3 m: a jump carries 3.8
SPAN = 1.4
# The ropeway, for the baskets: its line out and its line back, at the baskets' floor.
ROPE_OUT, ROPE_BACK = ((29.6, 31.2), (34.9, 59.5)), ((33.2, 30.5), (38.5, 58.8))

FIELD = [(-6, 10.6), (-20, 13), (-34, 15.4), (-44, 22), (-47, 34), (-46.4, 50), (-46.6, 62), (-45, 74), (-40, 84.4), (-28, 86), (-14, 82.6), (-4, 81), (0, 83), (12, 83), (17, 81.4), (28, 79),
         (41, 76), (46.4, 68), (45.6, 58), (42.4, 44), (39.4, 32), (33.6, 23.6), (26, 18), (18, 16.4), (14, 14), (4, 12.6)]
DEEP = [(23.4, 31), (21.4, 38), (21, 47), (22.6, 56), (21.4, 64), (22, 72), (17, 79), (16, 84), (30, 84), (52, 80), (52, 56), (48, 40), (42, 26), (32, 21), (31, 26), (28, 31)]
POOL = (6, 107, 17., 13.2)

def in_polygon(x, z, poly):
    x, z = np.asarray(x, float), np.asarray(z, float)
    best, inside = np.full(x.shape, 1e9), np.zeros(x.shape, bool)
    for (ax, az), (bx, bz) in zip(poly, poly[1:] + poly[:1]):
        t = np.clip(((x - ax) * (bx - ax) + (z - az) * (bz - az)) / ((bx - ax) ** 2 + (bz - az) ** 2), 0, 1)
        best = np.minimum(best, np.hypot(x - ax - t * (bx - ax), z - az - t * (bz - az)))
        crosses = (az > z) != (bz > z)
        with np.errstate(divide="ignore", invalid="ignore"):
            inside ^= crosses & (x < (bx - ax) * (z - az) / (bz - az) + ax)
    return np.where(inside, best, -best)

def disc(x, z, d):
    return d[2] - np.hypot(x - d[0], z - d[1])

def in_pool(x, z):
    return (1 - np.hypot((x - POOL[0]) / POOL[2], (z - POOL[1]) / POOL[3])) * POOL[3]

def along(x, z, a, b):
    """Metres along a line from a, metres to its left, and its length."""
    dx, dz = b[0] - a[0], b[1] - a[1]
    size = float(np.hypot(dx, dz))
    dx, dz = dx / size, dz / size
    return (x - a[0]) * dx + (z - a[1]) * dz, (z - a[1]) * dx - (x - a[0]) * dz, size

def wreck(x, z):
    """How far inside the hull's outline a place is, and the deck's height there."""
    s, off, size = along(x, z, STERN, BOW)
    t = np.clip(s / size, 0, 1)
    wide = BEAM * np.where(t < .62, 1 - .12 * ((.62 - t) / .62) ** 2, 1 - (np.maximum(t - .62, 0) / .38) ** 2.1)
    return np.minimum(np.minimum(wide - np.abs(off), s + .1), size - s), DECK[0] + (DECK[1] - DECK[0]) * t

def spans(x, z):
    best = np.full(np.shape(x), -1e9)
    for a, b in SPANS:
        s, off, size = along(x, z, a, b)
        best = np.maximum(best, np.minimum(SPAN - np.abs(off), np.minimum(s, size - s)))
    return best

def high(x, z):
    """How far inside the ground that never goes under a place is, and that ground's height."""
    inside, y = trail(x, z, LINES)
    for x0, z0, r, level in PAVED + TOWERS:
        d = disc(x, z, (x0, z0, r))
        inside, y = np.maximum(inside, d), y + (level - y) * smooth(-1.2, .3, d)
    for f in FLOES + [MOUND]:
        d = disc(x, z, f) + (.5 if f is not MOUND else 1.1) * rough(x, z, 3 if f is not MOUND else 5, 81)
        y = np.where(d > np.maximum(inside, -.6), HIGH + .16 * rough(x, z, 2.2, 82, 2) * smooth(.2, 1.4, d), y)
        inside = np.maximum(inside, d)
    d, h = trail(x, z, [curve(PLANK)])
    inside, y = np.maximum(inside, d), np.where(d > -.1, np.maximum(h, y * (inside > 0)), y)
    d, h = wreck(x, z)
    inside, y = np.maximum(inside, d), np.where(d > -.12, h, y)
    d = spans(x, z)
    return np.maximum(inside, d), np.where(d > -.1, TOP, y)

def region(x, z):
    """How far inside everything players can get to a place is: past it is deep water, or a wall."""
    inside = np.maximum(in_polygon(x, z, FIELD), in_pool(x, z))
    d, _ = trail(x, z, [curve(DOWN), curve(PASSAGE), curve(OUT)])
    return np.maximum(np.maximum(inside, d), np.maximum(np.maximum(disc(x, z, (0, 0, 5.6)), disc(x, z, APRON)), np.maximum(disc(x, z, REFUGE), disc(x, z, QUAY))))

def grid(x, z):
    """The pans' own pattern: metres to the nearest dike's middle, and which pan this is. The lines wander, as if laid by hand."""
    wx = x + 3.4 * rough(x, z, 26, 11, 2) + .22 * z
    wz = z + 3.2 * rough(x, z, 24, 12, 2) - .16 * x
    row = np.floor(wz / 8.2)
    wx = wx + 4.6 * np.mod(row, 2)                                       # laid like bricks
    u, v = wx / 10.4, wz / 8.2
    d = np.minimum(np.abs(u - np.round(u)) * 10.4, np.abs(v - np.round(v)) * 8.2)
    return d, np.floor(u), row

def pan_kind(i, k):
    """0: under water. 1: a crust of salt that is just dry. 2: rose water."""
    n = np.sin(i * 127.1 + k * 311.7) * 43758.5453
    n = n - np.floor(n)
    return np.where(n < .66, 0, np.where(n < .78, 1, 2))

def pans(x, z):
    """The low ground: shallow pans between low dikes that anybody can step over. They give no shelter from the tide."""
    d, i, k = grid(x, z)
    kind = pan_kind(i, k)
    crust = .17 + .05 * rough(x, z, 2.4, 14, 2)
    wet = -.05 + .13 * smooth(.25, .75, rough(x, z, 5.5, 13)) * (kind != 0) + .05 * rough(x, z, 2.6, 15, 2)
    y = np.where(kind == 1, crust, wet)
    return y + (.42 + .05 * rough(x, z, 2, 16, 2) - y) * smooth(.95, .45, d)

def far_pans(x, z):
    """Beyond the deep water the pans go on, out of reach."""
    d, i, k = grid(x, z)
    kind = pan_kind(i, k)
    y = np.where(kind == 1, .2 + .06 * rough(x, z, 3, 14, 2), -.5)
    return y + (.45 - y) * smooth(1.3, .5, d)

def height(x, z):
    x, z = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float))
    room = region(x, z)
    low = pans(x, z)
    # The Ray's pool has no dikes in it: a mirror with a skin of salt round its edge.
    p = in_pool(x, z)
    low = np.where(p > -.4, -.02 + .2 * smooth(1.5, 0, p + .8 * rough(x, z, 4, 17, 2)), low)
    for s in SHELVES:
        d = disc(x, z, s) + .35 * rough(x, z, 2, 83, 2)
        low = np.where(d > -.5, low + (SHELF - low) * smooth(-.45, 0, d), low)
    # Round the valves the floor is paved, and level.
    for vx, vz in VALVES:
        d = 2.6 - np.hypot(x - vx, z - vz)
        low = low + (.12 - low) * smooth(-.8, .1, d)
    deep = in_polygon(x, z, DEEP) + .7 * rough(x, z, 5, 18)
    low = low + (BED - low) * smooth(-.1, 1.3, deep) * (p < -.5)
    # Past the edge of everything the ground falls away, and further out the pans begin again.
    gone = -room + .8 * rough(x, z, 6, 19)
    out = -4.5 + (far_pans(x, z) + 4.5) * smooth(4.2, 5.4, gone)
    low = np.where(room < 0, low + (out - low) * smooth(.1, 1.2, gone), low)
    # The sea wall in the south, and the land it holds up.
    wall = 6.4 - z + .5 * rough(x, z, 9, 20) - 5 * smooth(18, 34, x) + 3.4 * smooth(-14, -34, x)
    low = low + (WALL - .3 + .5 * rough(x, z, 6, 21) - low) * smooth(-.2, .5, wall)
    inside, y = high(x, z)
    # White cliffs in the east, behind the deep water.
    east = x - 53 - 2.4 * rough(x, z, 12, 22) - .22 * np.maximum(0, z - 84)
    shelf = 3 + 9 * smooth(2, 16, east) + 7 * smooth(14, 30, east) + 2.4 * rough(x, z, 9, 23)
    q = shelf / 2.4
    shelf = shelf + (np.floor(q) + smooth(.3, .9, q - np.floor(q)) - q) * 1.9
    low = low + (shelf - low) * smooth(0, 1.6, east)
    y = low + (y - low) * smooth(-.5, -.02, inside)
    # The ways into the pool end under its water, corners and all.
    return y + (low - y) * smooth(.6, 1.5, p)

def dry(x, z):
    """How far inside ground the tide never reaches a place is."""
    return high(x, z)[0]
