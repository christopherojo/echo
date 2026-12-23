"""The shape of Fenlight, as one height field and the boardwalks over it (docs/DECISIONS.md D51).

Drawn toward docs/splashart/18-fenlight.png, 19-fenlight-tangle.png and docs/gameplay/fenlight/: a lantern town on stilts in a lagoon at
dusk, a cliff with a gate behind it, and behind the gate the drowned court of the heron.
Coordinates are Unity's own (x east, y up, z north, metres). The camera looks north, so nothing tall stands south of the way.

The route winds. From the ferry landing (0, 0) to the market with the flame (12, 30). West to the net yard (-36, 44), either over broken
boardwalks (z 38) or round by the boat house (-22, 14). Down into the lagoon's bed at low water and east under the town (z 62 to 72), up
to the sluice isle (14, 94). There two wheels, one on each arm, raise the water; the floats rise with it and lead in a bow from the east
arm (34, 98) to the gate terrace (2, 131). Behind the gate the court (2, 168). A footbridge leads from the sluice back to the market.
There are two layers: the land (islets, bed, court) and the decks, which stand on piles and leave the lagoon's floor as it is.
"""
import numpy as np
from landkit import *

DECK, BED, FLOOR = 1., -2.2, -4.6                                      # boards and quays, the road in the lagoon's bed, its deepest ground
LOW, HIGH = -2.38, .1                                                  # the one water, at its two heights
COURT, ARCH = 0., 2.2
MIDDLE, RADIUS = (2., 168.), 17.5
COURT_WATER = .13                                                      # ankle-deep, always
SHRINE = (12., 31.)                                                    # where the flame burns first
BEACONS = [(-39.6, 47.6), (14., 97.6), (2., 136.2)]                    # net yard, sluice, gate
WHEELS = [(-8.2, 101.4), (36.2, 99.4)]
GATE = (2., 141.5)

# x, z, height, half width: middle lines on land.
DOWN = [(-37, 52.4, DECK, 3), (-37.4, 57, .1, 2.8), (-36, 62, -1.5, 2.8), (-32.6, 66.6, BED, 3.2)]
BEDWAY = [(-32.6, 66.6, BED, 3.2), (-25, 70, BED, 4), (-16, 69.4, BED, 4), (-8, 64, BED, 3.4), (0, 63, BED, 4), (6, 68, BED, 3.4), (8, 74, BED, 3.2)]
UP = [(8, 74, BED, 3.2), (9.4, 79, -1.1, 2.8), (11.4, 85, .9, 2.8), (12.6, 88, DECK, 3)]
THROUGH = [(2, 139, DECK, 3), (2, 143, DECK, 2.9), (2, 147, .4, 3), (2, 151, COURT, 3.6)]
ONWARD = [(2, 185, COURT, 3), (.6, 189.6, 1.1, 2.7), (-.6, 194, ARCH, 2.9)]
LAND_LINES = [curve(n) for n in (DOWN, BEDWAY, UP, THROUGH, ONWARD)]
LAND_LEVELS = [((0., 0.), 7.2, DECK), ((12., 30.), 10.5, DECK), ((-36., 44.), 9.5, DECK), ((-20.6, 70.), 6.6, BED), ((0., 63.6), 6.6, BED), ((14., 94.), 9.2, DECK), ((2., 131.), 9.2, DECK),
               (MIDDLE, RADIUS, COURT), ((-1., 197.6), 4.4, ARCH)]

# ... and on boards.
ROAD = [(1.6, 6.4, DECK, 2.7), (6.4, 11.4, DECK, 2.8), (8.6, 17, DECK, 2.8), (9.6, 21.6, DECK, 3)]
BROKEN = [(3, 34.6, DECK, 2.6), (-4, 38, DECK, 2.6), (-10, 38.4, DECK, 2.6), (-17, 37.4, DECK, 2.6), (-23, 39.6, DECK, 2.6), (-28.4, 42, DECK, 2.7)]
BOATS = [(-6, 2.4, DECK, 2.5), (-12, 4.6, DECK, 2.5), (-18, 10, DECK, 2.6), (-22, 14, DECK, 2.8), (-27, 21, DECK, 2.5), (-31, 28, DECK, 2.5), (-33.4, 35.4, DECK, 2.7)]
FOOTWAY = [(19.6, 37, DECK, 2.4), (26, 45, DECK, 2.4), (29, 57, DECK, 2.4), (26.6, 70, DECK, 2.4), (21.4, 81, DECK, 2.4), (18, 86.6, DECK, 2.6)]
WEST_ARM = [(6, 97, DECK, 2.5), (0, 99.6, DECK, 2.5), (-7, 100.4, DECK, 2.6)]
EAST_ARM = [(22, 95.4, DECK, 2.5), (28, 97.6, DECK, 2.5), (34, 98, DECK, 2.6)]
DECK_LINES = [curve(n) for n in (ROAD, BROKEN, BOATS, FOOTWAY, WEST_ARM, EAST_ARM)]
DECK_DISCS = [((-22., 14.), 5.), ((-7.6, 100.6), 4.2), ((34.6, 98.4), 4.4), ((-17., 37.6), 3.3)]
# Where boards are missing: (middle, half length across the way, half width along it, bearing of the way in degrees from east).
GAPS = [((-11.4, 38.3), 1.8, 4., 180.), ((-22.6, 39.5), 1.8, 4., 158.)]
BRIDGE = ((26.9, 69.), 2.3)                                            # the footway's leaf, up until the sluice's beacon burns
REEDS = [((-27.2, 41.6), 158.), ((-30.4, 26.8), 60.)]                  # dry reeds across the way, and its bearing

# Floats that rise with the water: middle, size, yaw. The way from the east arm to the gate terrace.
FLOATS = [((35.6, 105.6), 4.4, 6.), ((38.8, 111.6), 4., 24.), ((36.4, 117.8), 4., -16.), ((30.2, 120.8), 4.2, 12.), ((24., 118.6), 3.8, -20.), ((17.8, 121.4), 4., 14.), ((13.2, 126.4), 3.8, 40.)]

NORTH = 216.                                                           # where the country beyond begins

def gap_in(x, z):
    """How far inside a place without boards."""
    out = np.full_like(np.asarray(x, float), -1e9)
    for (gx, gz), long, wide, way in GAPS:
        c, s = np.cos(np.radians(way)), np.sin(np.radians(way))
        out = np.maximum(out, np.minimum(long - np.abs((x - gx) * c + (z - gz) * s), wide - np.abs((z - gz) * c - (x - gx) * s)))
    return out

def on_land(x, z):
    """How far inside the walkable land a place is (negative outside), and that land's height."""
    inside, y = trail(x, z, LAND_LINES)
    for (cx, cz), r, level in LAND_LEVELS:
        d = r - np.hypot(x - cx, z - cz)
        inside, y = np.maximum(inside, d), y + (level - y) * smooth(-1.2, .4, d)
    return inside, y

def on_deck(x, z):
    """How far inside the boards a place is. They all lie at one height."""
    inside, _ = trail(x, z, DECK_LINES)
    for (cx, cz), r in DECK_DISCS:
        inside = np.maximum(inside, r - np.hypot(x - cx, z - cz))
    return np.minimum(inside, -gap_in(x, z))

def walk(x, z):
    """Either of them; where both are, the land counts."""
    x, z = np.asarray(x, float), np.asarray(z, float)
    land, y = on_land(x, z)
    deck = on_deck(x, z)
    return np.maximum(land, deck), np.where(land > -.05, y, np.where(deck > land, DECK, y))

def shore_at(x, z):
    """How far outside the lagoon a place is (m); the lagoon is open to the south."""
    bend = 5. * rough(x, z, 26, 311) + 1.6 * rough(x, z, 7, 312, 2)
    sides = np.maximum(-54 - x, x - 56) + bend
    # The north shore: behind the town in the west, at the gate's dam in the middle.
    north = 114 + 26 * smooth(-22, -6, x) - 6 * smooth(40, 58, x)
    return np.maximum(sides, z - north + bend * .7 * smooth(4, 14, np.abs(x - 2)))

def bowl_at(x, z):
    """How far inside the drowned hollow round the court."""
    return 27 + 2.4 * rough(x, z, 13, 313) - np.hypot((x - MIDDLE[0]) * .86, z - MIDDLE[1])

STEP = .5
_x, _z = np.meshgrid(np.arange(-100, 104, STEP), np.arange(-40, 240, STEP))
def _caps():
    """How high the ground may stand at a place before the camera, looking north and 50 degrees down, loses the way behind it."""
    inside, y = walk(_x, _z)
    cap = np.full(_x.shape, 1e9)
    for k in range(1, 34):
        seen = np.where(inside[k:] > -.1, y[k:] + .3 + .82 * k * STEP, 1e9)
        cap[:-k] = np.minimum(cap[:-k], seen)
    return np.minimum(np.minimum(cap, np.roll(cap, 1, 1)), np.roll(cap, -1, 1))
CAP = _caps()
def cap_at(x, z):
    i, k = np.clip((x + 100) / STEP, 0, CAP.shape[1] - 1.001), np.clip((z + 40) / STEP, 0, CAP.shape[0] - 1.001)
    a, b = i.astype(int), k.astype(int)
    return np.minimum(np.minimum(CAP[b, a], CAP[b, a + 1]), np.minimum(CAP[b + 1, a], CAP[b + 1, a + 1]))

def wild_at(x, z):
    """The ground as it would be without anybody's way over it."""
    bed, _ = trail(x, z, [curve(BEDWAY)])
    floor = FLOOR + .7 * rough(x, z, 12, 321) + .25 * rough(x, z, 3, 322, 2)
    # Mud banks beside the road in the bed, and a few others for the reeds: dry at low water, gone at high.
    banks = smooth(-9, -1.5, bed + 2.4 * rough(x, z, 9, 323)) + smooth(.3, .62, rough(x, z, 17, 324)) * smooth(-2, -14, shore_at(x, z))
    floor = floor + (-2.06 + .3 * rough(x, z, 4, 325, 2) - floor) * np.clip(banks, 0, 1)
    out = shore_at(x, z)
    cliff = smooth(100, 118, z)                                        # rock in the north, meadows beside the lagoon
    low = 1.1 * smooth(-3, 2, out) + 6.5 * smooth(6, 40, out) + 2. * rough(x, z, 16, 326) * smooth(2, 14, out)
    high = 8.5 * smooth(-1, 4, out) + 9 * smooth(7, 13, out) + 13 * smooth(16, 36, out) + 3. * rough(x, z, 13, 327) * smooth(2, 12, out)
    land = floor + (low + (high - low) * cliff - floor) * smooth(-4.5, .5, out)
    hollow = bowl_at(x, z)
    drowned = -.75 + .5 * rough(x, z, 8, 328)
    land = land + (drowned - land) * smooth(-7, .5, hollow)
    return land

def height(x, z):
    """The top of the ground, without the boards."""
    x, z = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float))
    inside, y = on_land(x, z)
    wild = wild_at(x, z)
    away = -inside + (.8 * rough(x, z, 5, 331) + .3 * rough(x, z, 1.6, 332, 2)) * smooth(.4, 2, -inside)
    # Quays drop straight down; the road in the bed runs out into the mud.
    run = np.where(y < -1.2, 3.4, 1.7)
    t = smooth(.3, run, away)
    h = y + (wild - y) * t
    # Beds of rock in what is steep.
    q = h / 2.6 + .45 * rough(x, z, 11, 333, 2)
    beds = h + (np.floor(q) + smooth(.3, .92, q - np.floor(q)) - q) * 2.6
    h = h + (beds - h) * .8 * smooth(3, 7, h) * smooth(0, .4, t)
    h = h + (.1 * smooth(-.1, .7, -inside) * (1 - t) + .05 * rough(x, z, 1.1, 334, 2) * smooth(.1, .8, -inside))
    whole, _ = walk(x, z)
    return np.where(inside > -.02, y, np.where(whole > -.4, np.minimum(h, np.where(inside > -.4, h, DECK - .7)), np.minimum(h, cap_at(x, z))))

FAR = (-380., 420., NORTH - 2, 660.)
def far_height(x, z):
    """The country beyond: the cliff goes on to a wooded ridge, then a wide valley with water in it, then blue hills."""
    ridge = 46 * np.exp(-((x + 40) / 70) ** 2 - ((z - 236) / 30) ** 2) + 40 * np.exp(-((x - 92) / 52) ** 2 - ((z - 232) / 34) ** 2)
    plain = -5 + 6 * rough(x, z, 80, 341) + 1.6 * rough(x, z, 22, 342)
    hills = (78 * ridged(x + 60, z, 250, 343, 4) - 14) * smooth(330, 540, np.hypot(x - 2, z - 100))
    return np.maximum(plain + ridge, hills)
