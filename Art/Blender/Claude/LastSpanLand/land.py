"""The shape of the Last Span, as one height field (docs/gameplay/guard-boss/DESIGN.md).

A deep gorge in late light. Coordinates are Unity's own (x east, y up, z north, metres). The camera looks north, so nothing tall
stands south of the way.

The route. Out of the rock in the west (-20, 2) and down along the gorge's wall to a landing (20, 25), where an older bridge broke off.
Back west on a lower ledge to a shelf (0, 41) before a cleft. A rope bridge hangs into it, slack; its pin stands loose on the shelf.
Across it (0, 56), round the east of a stack of rock and up its back to a last shelf (1, 86), and out onto the round bridgehead
(0, 112), 16.5 m from its middle to its edge, open to the gorge on three sides. The great bridge leaves it in the north.
"""
import numpy as np
from landkit import *

GATE, LANDING, SHELF, FARSIDE, LAST, HEAD = 9., 4., 3., 3., 9.4, 10.5
MIDDLE, RADIUS = (0., 112.), 16.5
CLEFT = (46.2, 55.8)                                                   # the rope bridge hangs from here to here, at x = 0

# x, z, height, half width: middle lines.
DESCENT = [(-16, 2.6, GATE, 3), (-9, 4.6, 8.4, 2.9), (-1, 9.4, 6.9, 2.8), (6.4, 14.4, 5.4, 2.8), (13.4, 20, 4.2, 3.2)]
LEDGE = [(16.4, 30, LANDING, 2.9), (10.6, 35.2, 3.5, 2.7), (4.4, 39, SHELF, 3.2)]
ROUND = [(1.6, 58.4, FARSIDE, 3), (7.6, 59.6, 3.3, 2.8), (13.8, 63.6, 4.3, 2.8), (16, 70.4, 5.8, 2.8), (13.4, 77, 7.3, 2.8), (7.4, 82, 8.7, 2.9), (2.4, 85.6, LAST, 3.2)]
APPROACH = [(.6, 89, LAST, 3), (0, 93, 10.1, 2.9), (0, 97.4, HEAD, 3.4)]
ONWARD = [(0, 126, HEAD, 3.3), (0, 131.2, HEAD, 3.3)]
LINES = [curve(n) for n in (DESCENT, LEDGE, ROUND, APPROACH, ONWARD)]
LEVELS = [("disc", (-19.6, 2, 5), GATE), ("disc", (20, 25, 7.2), LANDING), ("disc", (0, 41, 5.4), SHELF), ("disc", (0, 59.4, 4.), FARSIDE), ("disc", (1, 86.4, 5), LAST), ("disc", (*MIDDLE, RADIUS), HEAD)]

NORTH = 152.                                                           # where the country beyond begins
# Spot heights of the gorge round the way: x, z, height.
SPOTS = [
    # the deep, south and east
    (-44, -20, -18), (-22, -12, -16), (-6, -8, -18), (10, -2, -18), (24, 6, -18), (36, 14, -18), (50, 24, -20), (-30, -6, -8), (2, 0, -12), (14, 9, -14),
    # the wall in the west, over the way down
    (-28, 4, 15), (-36, 12, 24), (-24, 13, 17), (-14, 13, 14), (-8, 16, 10), (-30, 28, 28), (-18, 26, 19), (-8, 26, 8), (0, 21, 2), (-12, 36, 15), (-22, 42, 26), (-40, 40, 34),
    # between the landing and the ledge below it, and east of both
    (7, 25, -10), (10, 28, -12), (3, 30, -11), (-3, 32, 1), (30, 20, -12), (31, 30, -10), (27, 35, 6), (22, 37, 11), (16, 40, 6), (34, 42, -6), (44, 34, -18),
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
    edge = 131.6 - z
    return np.where(z > 124, np.minimum(inside, edge), inside), y

STEP = .5
_x, _z = np.meshgrid(np.arange(-60, 70, STEP), np.arange(-30, 170, STEP))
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
    i, k = np.clip((x + 60) / STEP, 0, CAP.shape[1] - 1.001), np.clip((z + 30) / STEP, 0, CAP.shape[0] - 1.001)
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
