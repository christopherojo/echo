"""The shape of the Old Capital: a bluff over a lake, bridges, a floor of still water and the crown's isle (docs/DECISIONS.md D51,
docs/design/levels/old-capital.md).

Drawn toward docs/splashart/20-old-capital.png: a city in the roots of a giant tree, five bridges that run together at a crown, a dark sun,
and all of it a second time in still water. Coordinates are Unity's own (x east, y up, z north, metres).

You come out of a hollow root high in the south (4, -27) onto a bridge that breaks off, and see the lake. The way goes down in bends, from
20 m to the water: west to the scales (-47, 45), east over the king's bridge to the great bollard (52, 80), back to the hand on the lake
(0, 118), and over the water in an S to the crown's isle (0, 198). A second way leads from the middle of the bridge through a hanging garden.

Every room has its own outline: a forecourt, a terrace that broke off along a diagonal, a square with a sunken fountain, a garden that has
overgrown its shape, a bastion, a drowned court. Only the pans of the scales and the hall are round.

There are four layers. LAND is one height field. DECKS are bridges with nothing under them but the lake. GLASS is the lake itself where
it is only a hand deep: you walk on it. The ISLE hangs over its place at first and comes down in three steps.

The camera looks north and 29 degrees down, from 18 m south of the players and 11 m above them. It never sees the sky. It sees the sky
in the lake: what stands h above the water is drawn a second time h below it.
"""
import numpy as np
from landkit import *

START, LOOK, SCALES, KING, GARDEN, SPUR, RING, WATER, HALL, SHELF = 21., 20., 13., 12., 7., 7.6, 6.5, 0., 1., 2.2
LAKE_BED = -7.                                                          # never seen
HANGS = (36., 24., 12., 0.)                                              # how high the isle hangs: at first, and after each root
MIDDLE, RADIUS = (0., 198.), 18.                                         # the round floor of both last fights
THRONE, SAPLING, CROWN = (-12.5, 228.5), (12.5, 228.5), (0., 226.5)      # hold on, let go, and what lies between
PAN_R = 10.
PANS = [((-59.4, 55.), PAN_R), ((-37.4, 55.), PAN_R)]                     # the scales' two pans
KNOTS = [(-59.4, 67.2), (-37.4, 67.2)]                                   # what holds the first root, 3 m above the level pans
ROUND = dict(at=(52., 80.), r=12.2, half=2.9, drum=4.4, top=9.)          # the round bridge and the bollard in it
PALM, PALM_R, WELL = (0., 118.), 14., 1.7                                # the hand's floor of water and the well in its middle
FINGERS = [90 + 72 * k for k in range(5)]                                # bearings of the hand's fingers, degrees from east
FOUNTAIN = (1.6, 57.4, 3.1)                                              # the bed in the king's square, a hand lower than the floor; round it a rim .22 high, .9 wide

# x, z, height, half width: middle lines. On land:
ENTRY = [(4, -29, START, 3.2), (3, -20, 20.8, 3.2), (0, -12, 20.3, 3.3), (-2, -5, LOOK, 3.6)]
DOWN = [(-7, -3.4, LOOK, 3.3), (-11.2, -4, 19.8, 3.2), (-15, -4.4, 18.9, 3.1), (-24, -2, 17.4, 3.1), (-32.6, 4, 15.8, 3.1), (-39.6, 11.6, 14.3, 3.2), (-45, 20, SCALES, 3.6)]
QUAYS = [[(-52, 39, SCALES, 3.1), (-56.6, 46, SCALES, 3.1)], [(-43, 39, SCALES, 3.1), (-39.4, 46, SCALES, 3.1)]]
LAND_LINES = [curve(n) for n in (ENTRY, DOWN)]
# On bridges:
STUB = [(-1.4, 4, LOOK, 3), (-.6, 10, LOOK, 3), (.4, 15.4, LOOK, 2.9)]
KING_WEST = [(-27.2, 54.6, SCALES, 3.2), (-21, 55.4, 12.7, 3.1), (-14, 54.8, 12.2, 3.2), (-9, 54, KING, 3.4)]
KING_EAST = [(9, 52.4, KING, 3.4), (13.2, 51.2, KING, 3.2), (19.8, 50.6, 10, 3.1), (26.6, 52.2, SPUR, 3.2), (29.4, 54, SPUR, 3.3), (32, 55.6, SPUR, 3.4)]
TO_ROUND = [(39.4, 63, SPUR, 3.2), (41, 65.4, 7.5, 3.1), (43, 68.9, RING, 3.1), (44.4, 71.2, RING, 3.1)]
STAIR = [(7.6, 61, KING, 3.1), (12.2, 65, 11.9, 2.9), (16.6, 72, 9.7, 2.8), (14.6, 79, 7.8, 2.9), (9.6, 84, GARDEN, 3.1)]
BRANCH = [(9.6, 88, GARDEN, 3), (17, 89.4, GARDEN, 2.8), (26, 87, 6.7, 2.8), (34, 83, RING, 2.9), (40.4, 81, RING, 3.1)]
TO_PALM = [(43, 88.6, RING, 3.1), (40.8, 91.4, RING, 3.1), (38.4, 94.6, 5.9, 3), (33.6, 101, 4.2, 2.9), (28, 107, 2.3, 2.9), (21.6, 111.6, .9, 3), (16.6, 114.3, .12, 3.2), (13, 115.6, .12, 3.2)]
DECK_LINES = [curve(n) for n in (*QUAYS, STUB, KING_WEST, KING_EAST, TO_ROUND, STAIR, BRANCH, TO_PALM)]
# On the water:
NIGHT = [(0, 130, WATER, 3.2), (-4, 137.4, WATER, 3.2), (-13, 141.6, WATER, 3.2), (-21.4, 147.6, WATER, 3.3), (-21, 156, WATER, 3.2), (-11.6, 160.8, WATER, 3.2), (0, 161.4, WATER, 3.2),
         (10.6, 162.6, WATER, 3.2), (17, 168.4, WATER, 3.2), (12.6, 172.6, WATER, 3.2), (5.4, 172.6, WATER, 3.2), (0, 173.2, WATER, 2.9)]
GLASS_LINES = [curve(NIGHT)]
STATIONS = [((-20.6, 149.), 6.6), ((1., 161.6), 7.), ((14.8, 168.6), 6.4)]  # where the night plays
# On the isle:
STEP_UP, STEP_ON = [(0, 175.4, .1, 3.4), (0, 176.8, .17, 3.4), (0, 178.8, .76, 3.5), (0, 180.2, HALL, 3.6), (0, 186, HALL, 4)], [(0, 212, HALL, 5), (0, 216, HALL, 5), (0, 221.4, SHELF, 5), (0, 225.5, SHELF, 5)]
ISLE_LINES = [curve(n) for n in (STEP_UP, STEP_ON)]

# The rooms' outlines, counter-clockwise corners (x, z), and their floors.
ROOMS = {
    "root": ([(-1.6, -30), (.6, -33.8), (6, -34.6), (10, -31), (10.4, -26), (7.6, -22), (1.2, -22), (-1.8, -25.4)], START),
    "forecourt": ([(-9.8, -5), (-6.6, -9.2), (-.4, -10), (4.8, -7.6), (6.6, -2.4), (4.4, 3.8), (-.2, 5.6), (-5.8, 5.2), (-9.4, 1.6)], LOOK),
    "terrace": ([(-60, 23.4), (-52.4, 18.6), (-39.6, 18.4), (-34.4, 22), (-36.8, 26.6), (-34.6, 30.2), (-38.6, 33.4), (-37.4, 37.4), (-41.6, 41.6), (-53, 41.8), (-60.6, 38)], SCALES),
    "square": ([(-12, 45), (-4.6, 41.2), (1.4, 42.8), (5.4, 41), (8, 45.6), (11.8, 46.8), (11.4, 53.6), (13, 60.2), (8.4, 65), (2.4, 66), (-2, 63.8), (-7.4, 65.2), (-11.4, 61.6), (-12.6, 53.8)], KING),
    "garden": ([(-4.8, 83.4), (.2, 79.6), (5.4, 79), (10, 81), (12, 85), (11.2, 90.6), (8.6, 93.6), (4.4, 94.2), (.6, 92.4), (-2.8, 94), (-6.6, 91.8), (-6, 87.6)], GARDEN),
    "bastion": ([(28.4, 55), (31.4, 51), (38.8, 50.2), (44, 54), (44.2, 60.8), (40.8, 65.6), (33.8, 65), (29.6, 60.8)], SPUR),
}
COURT = [(cos_ * r + PALM[0], sin_ * r + PALM[1]) for r, cos_, sin_ in [(q, np.cos(np.radians(a)), np.sin(np.radians(a))) for a, q in ((4, 15.4), (31, 13.4), (58, 15), (84, 13.8), (112, 15.6), (139, 13.4), (166, 15.2), (195, 13.6), (221, 15.4), (247, 13.6), (274, 15.2), (301, 13.4), (331, 15))]]

def poly(x, z, ring):
    """How far inside a ring of corners a place is."""
    best, odd = np.full(np.shape(x), 1e9), np.zeros(np.shape(x), bool)
    for (ax, az), (bx, bz) in zip(ring, ring[1:] + ring[:1]):
        t = np.clip(((x - ax) * (bx - ax) + (z - az) * (bz - az)) / ((bx - ax) ** 2 + (bz - az) ** 2), 0, 1)
        best = np.minimum(best, np.hypot(x - ax - t * (bx - ax), z - az - t * (bz - az)))
        odd ^= ((az > z) != (bz > z)) & (x < (bx - ax) * (z - az) / np.where(bz == az, 1e-9, bz - az) + ax)
    return np.where(odd, best, -best)

_arr = lambda *v: [np.atleast_1d(np.asarray(k, float)) for k in v]
def _join(inside, y, d, level):
    return np.maximum(inside, d), y + (level - y) * smooth(-1.6, -.05, d)

def steps_at(x, z):
    """The king's square isn't quite level: a raised walk along its west side, and the fountain's bed and rim. No step is higher than .25."""
    fx, fz, r = FOUNTAIN
    q = np.maximum(np.maximum(np.abs(x - fx), np.abs(z - fz)), (np.abs(x - fx) + np.abs(z - fz)) * .7071)     # an octagon
    return .22 * smooth(-7.6, -8., x + .14 * (z - 53)) + .22 * smooth(r + .95, r + .65, q) - .25 * smooth(r + .1, r - .3, q)

def on_land(x, z):
    """How far inside the ways on land a place is (negative outside), and their height."""
    x, z = _arr(x, z)
    inside, y = trail(x, z, LAND_LINES)
    inside = inside + .3 * rough(x, z, 4, 611, 2)
    torn = .55 * rough(x, z, 3.2, 612, 2)
    for name, (ring, level) in ROOMS.items():
        inside, y = _join(inside, y, poly(x, z, ring) + torn, level + (steps_at(x, z) if name == "square" else 0))
    return inside, y

def on_deck(x, z):
    x, z = _arr(x, z)
    inside, y = trail(x, z, DECK_LINES)
    (cx, cz), r = ROUND["at"], ROUND["r"]
    d = ROUND["half"] - np.abs(np.hypot(x - cx, z - cz) - r)
    return np.maximum(inside, d), y + (RING - y) * smooth(-1.2, -.05, d)

def on_glass(x, z):
    """The drowned court and the drowned street."""
    x, z = _arr(x, z)
    inside, _ = trail(x, z, GLASS_LINES)
    torn = .5 * rough(x, z, 3.4, 613, 2)
    inside = np.maximum(inside + .8 * torn, poly(x, z, COURT) + torn)
    for (cx, cz), r in STATIONS:
        inside = np.maximum(inside, r - np.hypot(x - cx, z - cz) + 1.5 * torn)
    return inside

def on_isle(x, z):
    x, z = _arr(x, z)
    inside, y = trail(x, z, ISLE_LINES)
    inside, y = _join(inside, y, RADIUS - np.hypot(x - MIDDLE[0], z - MIDDLE[1]), HALL)
    shelf = poly(x, z, [(-20, 224.4), (-16.4, 221.4), (16, 221.2), (20.2, 224.8), (19.4, 232.4), (13.6, 235.4), (5, 234.4), (-3, 235.2), (-14, 235.6), (-19.6, 232)])
    return _join(inside, y, shelf + .4 * rough(x, z, 3, 614, 2), SHELF)

def on_pans(x, z):
    x, z = _arr(x, z)
    return np.maximum(*[r - np.hypot(x - cx, z - cz) for (cx, cz), r in PANS])

def layers(x, z):
    """All the floors, with the isle down and the pans level: land, isle, bridges, pans, water."""
    x, z = _arr(x, z)
    return [on_land(x, z), on_isle(x, z), on_deck(x, z), (on_pans(x, z), np.full(x.shape, SCALES)), (on_glass(x, z), np.zeros(x.shape))]
def walk(x, z):
    best, y = None, None
    for inside, level in layers(x, z):
        if best is None:
            best, y = inside, level
            continue
        take = (inside > best) & (best < .4)                             # where two meet, the first one's floor lies on top
        best, y = np.maximum(inside, best), np.where(take, level, y)
    return best, y

def shore_at(x, z):
    """How far outside the lake a place is."""
    bend = 5.5 * rough(x, z, 30, 621) + 1.6 * rough(x, z, 8, 622, 2)
    q = np.hypot(x / 80, (z - 143) / 118)
    out = (q - 1) * 88 + bend
    spur = 15 - np.hypot(x - 45, (z - 46) * .9) + bend * .5              # the east bluff reaches out to the king's bridge
    return np.maximum(out, spur)

# How high the country lies, away from the ways.
SPOTS = [(0, -46, 26), (-40, -30, 25), (44, -34, 27), (-14, 14, 13), (14, 12, 14), (30, 14, 16), (-22, 22, 10), (-70, 24, 17), (-78, 4, 26), (-94, 44, 16), (52, 38, 13), (74, 34, 20), (92, 60, 17), (30, 40, 8),
         (-92, 78, 8), (-104, 104, 11), (-94, 140, 7), (-102, 170, 10), (-84, 206, 8), (94, 90, 9), (104, 118, 12), (94, 150, 7), (102, 180, 10), (84, 210, 8), (-60, 256, 7), (60, 256, 7), (0, 276, 12), (-80, 276, 16), (80, 276, 16)]
TOWN = (2.2, 6.4, 12., 20.4)                                             # the terraces of the town all round the lake: quay, street, upper town, crown

STEP, X0, X1, Z0, Z1 = .5, -124, 128, -56, 304
_x, _z = np.meshgrid(np.arange(X0, X1, STEP), np.arange(Z0, Z1, STEP))
def _caps():
    """How high anything may stand at a place before it hides the way behind it from the camera."""
    inside, y = walk(_x, _z)
    cap = np.full(_x.shape, 1e9)
    for k in range(1, 40):
        seen = np.where(inside[k:] > -.1, y[k:] + .3 + .52 * k * STEP, 1e9)
        cap[:-k] = np.minimum(cap[:-k], seen)
    for by in range(1, 5):
        cap = np.minimum(cap, np.minimum(np.roll(cap, 1, 1), np.roll(cap, -1, 1)))
    return cap
CAP = _caps()
def cap_at(x, z):
    i, k = np.clip((x - X0) / STEP, 0, CAP.shape[1] - 1.001), np.clip((z - Z0) / STEP, 0, CAP.shape[0] - 1.001)
    a, b = i.astype(int), k.astype(int)
    return np.minimum(np.minimum(CAP[b, a], CAP[b, a + 1]), np.minimum(CAP[b + 1, a], CAP[b + 1, a + 1]))

def town_at(x, z):
    """How much a place belongs to the town's terraces."""
    return smooth(60, 78, z)

def wild_at(x, z):
    """The ground as it would be without anybody's way over it: thick beds of rock, broken off in ledges, with cracks across them."""
    out = shore_at(x, z)
    h = relief(x, z, SPOTS, 9.) + 2.6 * rough(x, z, 17, 631) + .8 * rough(x, z, 5, 632, 2)
    thick = 2.7
    q = h / thick + .55 * rough(x, z, 13, 633, 2)                         # the beds are not level, and each breaks off on its own line
    f = q - np.floor(q)
    h = h + ((np.floor(q) + .16 * f + .84 * smooth(.62, .9, f)) - q) * thick * .96
    crack = np.abs(rough(x, z, 11, 635, 2) + .12 * rough(x, z, 2.2, 636, 2))
    h = h - 2.1 * smooth(.055, .012, crack) * smooth(-1, 6, out)
    h = h + 16 * smooth(96, 122, np.abs(x)) + 12 * smooth(-34, -56, z)
    steps = TOWN[0] + (TOWN[1] - TOWN[0]) * smooth(7, 8, out) + (TOWN[2] - TOWN[1]) * smooth(18.4, 19.6, out) + (TOWN[3] - TOWN[2]) * smooth(30, 31.4, out)
    h = h + (steps - h) * town_at(x, z)
    return LAKE_BED + (h - LAKE_BED) * smooth(-2.4, .9, out + .9 * rough(x, z, 4, 634, 2))

def height(x, z):
    """The top of the ground, without bridges and without the isle."""
    x, z = _arr(x, z)
    inside, y = on_land(x, z)
    wild = wild_at(x, z)
    away = -inside + (.9 * rough(x, z, 5, 641) + .4 * rough(x, z, 1.6, 642, 2)) * smooth(.4, 2, -inside) * (wild > 0)
    # A way that stands in the lake goes straight down into it; on the bluff it runs out into the slope.
    t = np.where(wild < 0, smooth(0, .7, away), smooth(.35, 3., away))
    h = y + (wild - y) * t
    h = h + .12 * smooth(-.1, .7, -inside) * (1 - t) + .05 * rough(x, z, 1.1, 643, 2) * smooth(.1, .8, -inside)
    h = np.where(inside > -.02, y, np.minimum(h, cap_at(x, z) - .5 * smooth(.6, 2.4, -inside)))      # room for what grows on it
    # Under a bridge the ground stays below its boards.
    boards, top = on_deck(x, z)
    pans = on_pans(x, z)
    h = np.where((boards > -.6) & (inside < -.02), np.minimum(h, top - .6), np.where((pans > -5) & (inside < -.02), np.minimum(h, SCALES - 1.4), h))
    return np.where((pans > np.where(boards > -.6, -.45, -1.6)) & (inside < -.02), np.minimum(h, -3.), h)      # and under the pans, that go up and down, there is none

# The isle's outline: a narrow lip in the south, where you step up, and broad torn ground with ruins on it everywhere else.
ISLE_RIM = [(-4.6, 175.2), (4.6, 175), (9, 178.4), (15, 181.2), (20.6, 186.4), (24.8, 191), (23.6, 198), (28, 204), (26.2, 212), (29.4, 219), (26, 227), (28, 234), (22.4, 240), (16.6, 247.4), (7.4, 245.4), (0, 250.4),
            (-8, 246.2), (-16, 248.4), (-23.4, 240.4), (-27, 232), (-25.4, 224), (-29, 216), (-25, 207), (-27.6, 199), (-23.4, 191.4), (-19.4, 185), (-13.8, 180.8), (-8, 177.8)]
def isle_top(x, z):
    """The isle's own ground, as it lies when it is down, and how far inside its outline a place is."""
    x, z = _arr(x, z)
    inside, y = on_isle(x, z)
    deep = poly(x, z, ISLE_RIM) + .7 * rough(x, z, 4.4, 651, 2)
    deep = np.maximum(deep, inside + .9)
    out = smooth(.2, 1.4, -inside)
    return np.where(inside > -.02, y, y + (.45 * rough(x, z, 2.4, 652, 2) - .25) * out - 1.1 * smooth(2.4, .2, deep) * out), deep
