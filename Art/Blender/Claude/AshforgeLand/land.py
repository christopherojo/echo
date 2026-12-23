"""The shape of Ashforge's cold works, as one height field (docs/DECISIONS.md D51).

Drawn toward docs/splashart/16-ashforge.png and docs/gameplay/ashforge/02-pangolin.png: a red city of kilns on a dry slope over a
river, and above it, on a rock of its own, the court of the furnace that hangs upside down in the sky.
Coordinates are Unity's own (x east, y up, z north, metres). The camera looks north, so nothing tall stands south of the way.

The route is a loop with a tail. From the customs terrace (0, 0) up a bend to the exchange (0, 42), where the hoist's drive has lost
a gear. East down a lane to the slag field, a lake of molten metal with islands (24 to 66, 24 to 66). Out of it in the north-east and
up to the casting yard (54, 92). West along the press walk (z 103) to the quenching bath (0, 100), and down the relief track back to
the exchange. From its west side the hoist climbs a trestle to the kiln court (-40, 114), 17 m above everything else.
Beside the way: the dry quay under the customs terrace (-17, 12), from where stairs lead to the exchange, and a smithy (18, 82).
"""
import numpy as np
from landkit import *

TERRACE, EXCHANGE, BANK, YARD, PRESS, BATH, COURT, ARCH = 0., 3., 1.4, 9., 8.6, 7.6, 22., 23.6
QUAY, SMITHY = -3.2, 7.4
MIDDLE, RADIUS = (-40., 114.), 16.7
LAKE = .95                                                             # the molten metal's surface
BED = -.6                                                              # the ground under it

# The casting yard's crane and what lies under its ring: bearings in degrees, 0 east, 90 north.
CRANE, RING, TAP = (54., 92.), 8.5, 90.
MOULDS = [(6, 20.), (4, 170.), (5, 225.), (3, 320.)]                   # how many spokes, and where; the hub wants five
PRESSES = [34.5, 27., 19.5, 12.]                                       # where on the press walk (x)
HUB = (7.2, 51.9)                                                      # where the gear is missing

# x, z, height, half width: middle lines.
ROAD = [(1, 6, TERRACE, 3.2), (5.4, 13, .9, 3.6), (5, 21, 1.9, 3.6), (1, 29, EXCHANGE, 3.2), (0, 33, EXCHANGE, 3.4)]
LANE = [(9, 43, EXCHANGE, 3.4), (14.4, 45.4, 2.5, 3), (19, 45.6, 1.8, 3), (23, 45, BANK, 3)]
ASCENT = [(62, 61, BANK, 3), (66, 66.4, 3.2, 2.9), (66.4, 73, 5.9, 2.9), (62.4, 78.6, 8.2, 3), (59, 82, YARD, 3.4)]
WALK = [(44, 99.6, YARD, 3.6), (38, 102.4, YARD, 3.5), (30, 103, 8.8, 3.5), (20, 103, PRESS, 3.5), (11, 103, 8.2, 3.5), (5, 101.6, BATH, 3.6)]
RELIEF = [(0, 95, BATH, 3.6), (2.6, 86, 6.9, 3.5), (.6, 77, 5.9, 3.5), (-3, 68, 4.7, 3.5), (-3, 59, 3.5, 3.6), (-1, 52, EXCHANGE, 4)]
QUAYSIDE = [(-5.6, .6, TERRACE, 2.7), (-10.6, 3.6, -1.4, 2.6), (-14.6, 8, QUAY, 2.8), (-17.6, 17, QUAY, 2.8), (-16.4, 24, -1.4, 2.5), (-12.4, 30.4, 1.2, 2.5), (-8, 36, EXCHANGE, 2.8)]
SIDEWAY = [(4, 83.6, 6.6, 2.9), (10.6, 82.6, 7.1, 2.8), (14, 82, SMITHY, 3)]
LANDING = [(-38, 91, COURT, 3.4), (-39.4, 97, COURT, 3.2), (-40, 100, COURT, 3.4)]
ONWARD = [(-42, 130, COURT, 3), (-43.6, 134.6, 22.6, 2.8), (-42, 140, ARCH, 3)]
LINES = [curve(n) for n in (ROAD, LANE, ASCENT, WALK, RELIEF, QUAYSIDE, SIDEWAY, LANDING, ONWARD)]

# The stones that stand in the slag, and the channels between them that water can cool: (from, to).
ISLANDS = [((23., 45.), 4.2), ((38., 37.6), 4.3), ((38., 54.), 4.1), ((52.4, 46.), 4.7), ((55., 29.4), 4.), ((62., 60.4), 4.1)]
CHANNELS = [(0, 1), (0, 2), (1, 3), (2, 3), (3, 4), (3, 5)]
DOCK = (-14.6, 46.4)
SLED = ((-22.9, 46.6, EXCHANGE), (-37.6, 83.1, COURT))                        # the hoist's platform at rest below and above
SLED_SIZE = (7.6, 6.6)

LEVELS = [("disc", (0, 0, 7.2), TERRACE), ("disc", (5.6, 16, 5.4), 1.2), ("disc", (0, 42, 11), EXCHANGE), ("disc", (*DOCK, 4.6), EXCHANGE), ("rect", (-19.05, -12, 43.6, 49.4), EXCHANGE)] \
    + [("disc", (*at, r), BANK) for at, r in ISLANDS] \
    + [("disc", (54, 92, 13.4), YARD), ("disc", (0, 100, 7.2), BATH), ("disc", (-17.4, 12.4, 5.4), QUAY), ("disc", (18.4, 82, 6.6), SMITHY), ("disc", (-38, 91, 4.4), COURT), ("rect", (-41.2, -34., 86.45, 91), COURT), ("disc", (*MIDDLE, RADIUS), COURT), ("disc", (-42, 142, 4.4), ARCH)]

NORTH = 176.                                                           # where the country beyond begins
SPOTS = [
    # the river, south and west
    (-40, -30, -15), (0, -30, -15), (40, -30, -15), (80, -30, -14), (-14, -12, -12), (14, -12, -12), (30, -8, -13), (60, -4, -12), (90, 0, -10), (-9, -4, -8), (-24, 2, -11), (-30, 0, -15), (-50, 20, -15), (-34, 24, -14), (-26, 36, -11), (-36, 48, -12), (-60, 50, -15), (-70, 80, -14), (-25, 18, -10), (-24, 28, -9), (-9, 14, -3.4), (-9, 22, -2), (-6, 9, -4),
    # the slope between the road and the slag
    (14, 6, -7), (15, 16, -4), (14, 26, -2), (20, 34, -2), (22, 22, -6), (34, 14, -8), (48, 12, -8), (30, 26, -2), (64, 14, -6), (-8, 30, .5),
    # round the slag field: a low rim in the south, the city's first terrace in the east
    (30, 28, -1), (46, 22, -2), (62, 22, 0), (69, 30, 3), (72, 40, 6), (72, 52, 8), (76, 62, 12), (80, 40, 11), (88, 60, 18), (74, 76, 13), (78, 90, 17), (84, 24, 5),
    # the city between the slag and the press walk, rising in terraces
    (12, 56, 1), (24, 56, .4), (30, 62, 1), (44, 64, 2), (52, 66, 3), (12, 66, 2.4), (24, 68, 3.4), (36, 70, 4), (48, 74, 4.4), (12, 78, 4), (24, 80, 5.2), (36, 82, 5.6), (14, 90, 5.4), (26, 92, 6.2), (36, 92, 6.4), (10, 95, 5.6), (56, 72, 4.6),
    # north of the press walk: the city climbs the hill
    (8, 112, 13), (22, 111, 13), (36, 111, 14), (48, 109, 15), (64, 106, 16), (0, 112, 12), (-8, 108, 11), (12, 124, 20), (30, 124, 22), (50, 122, 23), (70, 118, 24), (4, 138, 26), (26, 140, 31), (50, 140, 34), (74, 136, 34), (90, 110, 27), (96, 140, 38), (20, 160, 42), (50, 164, 47), (80, 164, 48), (0, 160, 36), (30, 178, 52), (70, 180, 58),
    # west of the relief track: down to the river, then the furnace's own rock
    (-10, 60, 0), (-14, 68, -4), (-12, 78, 0), (-10, 88, 3), (-12, 98, 5), (-20, 60, -8), (-26, 70, -8), (-24, 82, -4), (-20, 92, 2), (-16, 104, 8), (-30, 80, 2), (-30, 88, 14), (-46, 86, 12), (-48, 76, -6), (-40, 74, -4), (-22, 100, 10), (-18, 116, 12), (-20, 128, 16), (-22, 112, 12), (-60, 98, 8), (-62, 114, 6), (-60, 130, 8), (-72, 110, -12), (-74, 130, -10), (-56, 142, 14), (-30, 134, 18), (-26, 146, 24), (-34, 148, 26), (-50, 150, 25), (-14, 144, 26), (-42, 158, 30), (-20, 166, 34), (-64, 160, 14), (-84, 150, -8), (-90, 100, -14),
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

def slag_at(x, z):
    """How far inside the slag field's basin a place is, islands and banks left out."""
    return 22.6 - np.hypot((x - 44.6) * .98, (z - 44.6) * 1.06) + 3.4 * rough(x, z, 15, 233) + 1.2 * rough(x, z, 5, 232)

STEP = .5
_x, _z = np.meshgrid(np.arange(-96, 110, STEP), np.arange(-40, 200, STEP))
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
    i, k = np.clip((x + 96) / STEP, 0, CAP.shape[1] - 1.001), np.clip((z + 40) / STEP, 0, CAP.shape[0] - 1.001)
    a, b = i.astype(int), k.astype(int)
    return np.minimum(np.minimum(CAP[b, a], CAP[b, a + 1]), np.minimum(CAP[b + 1, a], CAP[b + 1, a + 1]))

TIER = 3.4                                                             # from one of the city's terraces to the next
def city_at(x, z):
    """Where the land is built into terraces (1) and where it is left as rock (0)."""
    near = smooth(4, 10, x) * smooth(54, 60, z)
    return np.maximum(near, smooth(-10, -2, x) * smooth(107, 111, z)) * smooth(100, 88, x) * smooth(172, 160, z)

def height(x, z):
    """The top of the ground: the way, then the city's terraces or the dry rock, and the basin with the slag."""
    x, z = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float))
    inside, y = walk(x, z)
    city = city_at(x, z)
    wild = relief(x, z, SPOTS, 2.8) + (2. * rough(x, z, 10, 221) + .6 * rough(x, z, 2.8, 222, 2)) * (1 - .8 * city)
    away = -inside + (.9 * rough(x, z, 5, 223) + .35 * rough(x, z, 1.6, 224, 2)) * (1 - .7 * city)
    run = 2.4 + 1. * rough(x, z, 11, 225, 2)
    t = smooth(.35, np.maximum(run, 1.4), away)
    h = y + (wild - y) * t
    q = h / 2.9 + .5 * rough(x, z, 12, 226, 2)
    beds = h + (np.floor(q) + smooth(.3, .92, q - np.floor(q)) - q) * 2.9
    p = wild / TIER
    tiers = (np.floor(p) + smooth(.8, .92, p - np.floor(p))) * TIER
    h = np.where(t < .02, h, h + (beds - h) * .8 * (1 - city) * smooth(0, .3, t) * smooth(1.2, 4, np.abs(wild - y)))
    h = h + (y + (tiers - y) * t - h) * city * smooth(0, .4, t)
    basin = slag_at(x, z)
    # The rim that holds the slag in: a dam where the land falls away in the south.
    h = np.where(inside < -.02, np.maximum(h, -30 + (LAKE + 31.1) * smooth(-4.4, -2.9, basin) * (basin < 1)), h)
    h = np.where(inside < -.02, h + (BED - h) * smooth(-1.4, .5, basin) * smooth(-.02, -.75, inside), h)
    h = h + (.16 * smooth(-.1, .7, -inside) * (1 - t) + .05 * rough(x, z, 1.1, 227, 2) * smooth(.1, .8, -inside)) * (basin < -1.4)
    return np.where(inside > -.02, y, np.where(inside > -.4, h, np.minimum(h, cap_at(x, z))))

FAR = (-360., 400., NORTH - 2, 640.)
def far_height(x, z):
    """The country beyond: the hill goes on to a ridge, then a red plain with table mountains, then lavender hills."""
    away = np.hypot(x - 10, z - 60)
    ridge = 60 * np.exp(-((x - 46) / 62) ** 2 - ((z - 186) / 34) ** 2)
    plain = -12 + 7 * rough(x, z, 90, 241) + 2 * rough(x, z, 24, 242)
    tables = smooth(.36, .5, ridged(x, z, 120, 243, 3)) * smooth(150, 240, away) * (30 + 26 * value(x / 130, z / 130, 244))
    q = tables / 11 + .3 * rough(x, z, 20, 245)
    tables = np.maximum(0, tables + (np.floor(q) + smooth(.55, .95, q - np.floor(q)) - q) * 11 * .8)
    hills = (62 * ridged(x + 30, z, 260, 246, 4) - 8) * smooth(330, 520, away)
    return np.maximum(plain + tables, np.maximum(plain + ridge, hills))
