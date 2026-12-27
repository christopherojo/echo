"""The shape of the Last Span, as one height field (docs/gameplay/guard-boss/DESIGN.md).

A deep gorge in late light. Coordinates are Unity's own (x east, y up, z north, metres). The camera looks north, so nothing tall
stands south of the way.

The route. Out of the rock in the south-west (-30, -112) and down to the riggers' yard (2, -95) with its cable drums. East and up to a
lookout (30, -70) over the whole gorge; back west on the ledge behind it to a shelf (-9, -55) before a chasm, where a rope bridge hangs
that one hammers up. Beyond it (-9, -35) a ledge leads down east to what is left of a cut bridge (15, -17), and the way goes on up west
to a terrace (-24, -17), round to the old wheel (-20, 2) and down along the gorge's wall to a landing (20, 25), where another bridge broke
off. Back west into the winch yard (0, 37): a windmill's drum has torn loose there and swings its line round. Stopped, it hauls up the
rope bridge over the cleft. Across it (0, 56), round the east of a stack of rock and up its back to a last shelf (1, 86), and out onto
the round bridgehead (0, 112), 16.5 m from its middle to its edge, open to the gorge on three sides. The great bridge leaves it in the north.
"""
import numpy as np
from landkit import *

GATE, LANDING, SHELF, FARSIDE, LAST, HEAD = 9., 4., 3., 3., 9.4, 10.5
START, YARD, LOOK, ANCHOR, UPPER, NOOK = 15., 11.5, 15.6, 9., 10., 3.6     # the southern half: UPPER is its terrace
FIRST, FIRST_X = (-49.4, -39.8), -9.5                                      # the first rope bridge hangs from here to here, at this x
WINCH, WINCH_YARD = (0., 36.6), 8.4                                        # the drum's middle, and how wide the yard round it is
MIDDLE, RADIUS = (0., 112.), 16.5
CLEFT = (46.2, 55.8)                                                   # the rope bridge hangs from here to here, at x = 0

# x, z, height, half width: middle lines.
WAYIN = [(-26, -111, START, 3), (-18, -107.5, 14.2, 2.9), (-11, -103, 12.9, 2.8), (-5, -99, 11.7, 3)]
CLIMB = [(9, -89.5, 11.9, 2.9), (16, -83.5, 13.2, 2.7), (22.5, -77.5, 14.8, 2.7), (27, -73.5, LOOK, 3)]
BACK = [(26.5, -65.5, 15.2, 2.6), (19.5, -61, 13.6, 2.6), (11, -58.6, 11.7, 2.6), (2.5, -57.6, 10.1, 2.7), (-4, -56.4, 9.2, 3)]
RISE = [(-13, -32.6, 9.1, 3), (-18.5, -27.5, 9.6, 2.9), (-22.5, -23, UPPER, 3.2)]
JOIN = [(-25, -9.5, 9.9, 3), (-23, -4, 9.3, 3.2)]
ASIDE = [(-5.6, -34.4, 8.8, 2.4), (1, -32.4, 7.4, 2.3), (7.6, -28.6, 5.7, 2.3), (12.6, -23, 4.3, 2.4)]
DESCENT = [(-16, 2.6, GATE, 3), (-9, 4.6, 8.4, 2.9), (-1, 9.4, 6.9, 2.8), (6.4, 14.4, 5.4, 2.8), (13.4, 20, 4.2, 3.2)]
LEDGE = [(16.4, 30, LANDING, 2.9), (11.6, 34, 3.5, 2.8), (6.4, 36, SHELF, 3.2)]
ROUND = [(1.6, 58.4, FARSIDE, 3), (7.6, 59.6, 3.3, 2.8), (13.8, 63.6, 4.3, 2.8), (16, 70.4, 5.8, 2.8), (13.4, 77, 7.3, 2.8), (7.4, 82, 8.7, 2.9), (2.4, 85.6, LAST, 3.2)]
APPROACH = [(.6, 89, LAST, 3), (0, 93, 10.1, 2.9), (0, 97.4, HEAD, 3.4)]
ONWARD = [(0, 126, HEAD, 3.3), (0, 131.2, HEAD, 3.3)]
LINES = [curve(n) for n in (WAYIN, CLIMB, BACK, RISE, JOIN, ASIDE, DESCENT, LEDGE, ROUND, APPROACH, ONWARD)]
LEVELS = [("disc", (-19.6, 2, 5), GATE), ("disc", (20, 25, 7.2), LANDING), ("disc", (*WINCH, WINCH_YARD), SHELF), ("disc", (-9.4, 34.6, 3.2), SHELF), ("disc", (0, 42.6, 4.6), SHELF),
          ("disc", (-30, -112, 5), START), ("disc", (2, -95, 9.2), YARD), ("disc", (30, -70, 5), LOOK), ("disc", (-9.5, -55, 5.6), ANCHOR), ("disc", (FIRST_X, -35.6, 4.4), ANCHOR), ("disc", (-24, -17, 7), UPPER), ("disc", (15.6, -17.6, 4.6), NOOK),
          ("disc", (0, 59.4, 4.), FARSIDE), ("disc", (1, 86.4, 5), LAST), ("disc", (*MIDDLE, RADIUS), HEAD)]

BUILT = [(-19.6, 2, 5), (*MIDDLE, RADIUS), (-30, -112, 5), (30, -70, 5)]     # floors that somebody laid
NORTH = 152.                                                           # where the country beyond begins
# Spot heights of the gorge round the way: x, z, height.
SPOTS = [
    # the deep, south and east
    (-6, -7, -18), (10, -2, -18), (24, 6, -18), (36, 14, -18), (50, 24, -20), (2, 0, -12), (14, 9, -14),
    # the wall in the west, over the way down
    (-28, 4, 15), (-36, 12, 24), (-24, 13, 17), (-14, 13, 14), (-8, 16, 10), (-30, 28, 28), (-18, 26, 19), (-9, 25, 8), (0, 21, 0), (-15, 36, 15), (-22, 42, 26), (-40, 40, 34),
    # between the landing and the ledge below it, and east of both
    (7, 24, -10), (11, 27.5, -9), (1, 25.6, -9), (-6, 27, 3), (30, 20, -12), (31, 30, -10), (27, 35, 6), (22, 37, 11), (16, 40, 6), (34, 42, -6), (44, 34, -18),
    # the southern half: the wall in the west and between the ways
    (-46, -122, 30), (-39, -106, 30), (-28, -101, 24), (-38, -88, 30), (-18, -96, 21), (-22, -82, 23), (-9, -85, 19), (-36, -68, 30), (-22, -62, 19), (-19, -72, 21), (-30, -50, 27), (-19, -47, 17), (-18, -39, 15), (-30, -36, 25), (-36, -18, 25), (-35, -6, 24), (-50, -50, 36),
    (3, -80, 16), (11, -77, 17), (6, -69, 14), (16, -69, 16), (-6, -66, 14), (-13, -64, 14),
    # its deep
    (-34, -122, 4), (-24, -119, -5), (-12, -113, -8), (0, -110, -13), (14, -104, -15), (20, -93, -13), (30, -85, -10), (38, -76, -12), (40, -64, -17), (36, -57, -15), (25, -53, -11), (13, -50, -12), (3, -49, -13), (-9.5, -44.6, -16), (-2, -44, -15), (8, -40, -15), (20, -36, -17), (16, -31, -10), (24, -22, -15), (22, -10, -17), (6, -20, -12), (-2, -24, -6), (-9, -24, 1), (-12, -16, -4), (-14, -7, -7), (3, -13, -15),
    (50, -100, -18), (56, -40, -18), (50, -10, -18), (-20, -138, -14), (20, -128, -17), (50, -132, -18), (-50, -140, 4),
    # the cleft
    (-3, 51, -11), (0, 50, -17), (8, 48, -15), (17, 48, -13), (28, 52, -17), (-8, 49, 2), (-10, 44, 13),
    # west of the far side, the stack, and the drop east of it
    (-7, 60, 8), (-12, 56, 14), (-14, 68, 19), (-24, 60, 28), (-38, 66, 36), (1, 66, 9), (7, 69, 15), (9, 73, 16), (5, 76, 13), (-2, 74, 12), (-6, 80, 15), (22, 60, -13), (24, 70, -15), (22, 80, -12), (34, 74, -18), (15, 86, -2), (24, 90, -16), (-14, 84, 19), (-26, 82, 28),
    # round the bridgehead: gulf
    (-9, 90, 11), (-12, 94, 8), (-20, 96, 4), (10, 92, -4), (20, 98, -13), (26, 108, -18), (27, 120, -18), (20, 130, -18), (9, 134, -17), (-9, 134, -17), (-20, 130, -18), (-27, 120, -18), (-26, 108, -14), (-32, 98, 8), (-40, 92, 26), (-44, 112, -6), (-50, 126, -18), (0, 146, -20), (40, 100, -20), (44, 130, -20), (-30, 146, -20), (30, 146, -20),
]

def level_in(x, z, kind, shape):
    return in_rect(x, z, shape) if kind == "rect" else shape[2] - np.hypot(x - shape[0], z - shape[1])

def walk(x, z):
    """How far inside the walkable ground a place is (negative outside), and that ground's height."""
    inside, y = trail(x, z, LINES)
    for kind, shape, level in LEVELS:
        d = level_in(x, z, kind, shape)
        inside, y = np.maximum(inside, d), y + (level - y) * smooth(-1.6, .4, d)
    # The cleft is cut clean across, whatever runs up to it, and the bridge begins at a clean edge.
    gap = np.minimum(z - (CLEFT[0] - .25), (CLEFT[1] + .25) - z)
    inside = np.where(np.abs(x) < 12, np.minimum(inside, np.where(gap > -3, -gap, 1e9)), inside)
    gap = np.minimum(z - (FIRST[0] - .25), (FIRST[1] + .25) - z)
    inside = np.where(np.abs(x - FIRST_X) < 9, np.minimum(inside, np.where(gap > -3, -gap, 1e9)), inside)
    edge = 131.6 - z
    return np.where(z > 124, np.minimum(inside, edge), inside), y

STEP = .5
_x, _z = np.meshgrid(np.arange(-60, 70, STEP), np.arange(-150, 170, STEP))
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
    i, k = np.clip((x + 60) / STEP, 0, CAP.shape[1] - 1.001), np.clip((z + 150) / STEP, 0, CAP.shape[0] - 1.001)
    a, b = i.astype(int), k.astype(int)
    return np.minimum(np.minimum(CAP[b, a], CAP[b, a + 1]), np.minimum(CAP[b + 1, a], CAP[b + 1, a + 1]))

def height(x, z):
    """The top of the ground: the way, a shoulder beside it, and then the gorge's wall in broad beds, one standing back behind the other."""
    x, z = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float))
    inside, y = walk(x, z)
    wild = relief(x, z, SPOTS, 2.6) + 2. * rough(x, z, 9, 221) + .6 * rough(x, z, 2.6, 222, 2)
    away = -inside + .7 * rough(x, z, 5, 223) + .3 * rough(x, z, 1.6, 224, 2)
    run = 2.3 + 1. * rough(x, z, 11, 225, 2)
    t = smooth(.3, np.maximum(run, 1.3), away)
    h = y + (wild - y) * t
    q = h / 3.4 + .5 * rough(x, z, 14, 226, 2)
    ledges = h + (np.floor(q) + smooth(.3, .92, q - np.floor(q)) - q) * 3.4
    h = np.where(t < .02, h, h + (ledges - h) * .85 * smooth(0, .3, t) * smooth(1.2, 4, np.abs(wild - y)))
    h = h + .16 * smooth(-.1, .7, -inside) * (1 - t) + .05 * rough(x, z, 1.1, 227, 2) * smooth(.1, .8, -inside)
    return np.where(inside > -.02, y, np.where(inside > -.4, h, np.minimum(h, cap_at(x, z))))

FAR = (-330., 330., NORTH - 2, 560.)
def far_height(x, z):
    """The country beyond: the gulf, the far wall the bridge goes over to, tablelands behind it, and blue hills."""
    wall = 214 + 16 * rough(x, z * .2, 60, 241) + .10 * np.abs(x) - 5 * np.exp(-(x / 16) ** 2)
    table = 13 + 24 * smooth(14, 90, np.abs(x)) + 14 * rough(x, z, 70, 243) * smooth(8, 40, np.abs(x)) + .16 * np.maximum(0, z - 230)
    h = -30 + (table + 30) * smooth(-4, 9, z - wall)
    # The near side goes on to the west and east, and turns away.
    near_ = np.maximum(smooth(-52, -96, x), smooth(66, 120, x)) * smooth(212, 176, z)
    h = np.maximum(h, -30 + near_ * (62 + 16 * rough(x, z, 40, 245)))
    h = h + 130 * ridged(x + 60, z, 210, 247, 5) ** 1.5 * smooth(280, 430, z)
    q = h / 6.5 + .5 * rough(x, z, 40, 249)
    return h + (np.floor(q) + smooth(.3, .9, q - np.floor(q)) - q) * 6.5 * .8
