"""The shape of the Tangled Mile, as one height field and the pieces of road that hang over it (docs/gameplay/tangled-mile/DESIGN.md).

Coordinates are Unity's own (x east, y up, z north, metres). The camera looks north, 29 degrees down, so nothing tall stands south of
the way, and whatever runs further north also runs higher.

The couriers' road. Out of the pass's cave in the west (-54, -6) and down to the hollow (-26, 0) at the shore of a deep basin. Over
the gap where the road is gone (-12 to -6.6), north between the snatchers (5, 5 to 16), east past the knot (20, 17) and to the two hammers
(34, 11). Behind their gate the court of the post house (37, 31). West of it the start (19, 34). From there the course runs back west
over the basin on pieces of the road that hang in the air, turns at the far end (-62, 36 to 56), comes back east one storey higher
along the mountain, and ends on a headland (18, 51) right above its own start. The way on is behind it in the north.
"""
import numpy as np
from landkit import *

CAVE, HOLLOW, FAR_BANK, LANDING, PLATE, COURT, START, LEDGE, HEAD = 7., 0., 1.5, 4., 7., 8., 8.6, 14., 18.6
GAP, GAP_Z = (-12., -6.6), 2.                                             # only a jump with the echo's push gets over: 5.4 m wide and 1.5 m up
MIDDLE, RADIUS = (37., 31.), 11.5                                          # the court
START_AT, GATE_X = (19.5, 34.5), 13.6
BELL_AT = (18.5, 51.5)
SPUR, LEDGE_END, HEAD_END = 10., -51., 7.8                                 # where the solid ground ends and the road goes on through the air (x)

# ---- the ground: x, z, height, half width ------------------------------------------------------------------------------------------
WAYIN = [(-57, -5.6, CAVE, 2.6), (-50, -6.6, 6.2, 2.6), (-44, -8.4, 4.6, 2.6), (-38.5, -7.4, 2.6, 2.7), (-33, -4, .7, 3)]
TOGAP = [(-22, 1, HOLLOW, 3.4), (-17, 2, HOLLOW, 3.1), (-10, 2, HOLLOW, 3.)]
TOLANE = [(0, 3, 1.5, 2.8), (3.2, 5, 1.9, 2.1), (4.6, 7.6, 2.3, 1.7), (5, 12, 2.9, 1.6), (5.6, 16.6, 3.6, 1.8), (7.6, 19, LANDING, 2.6)]
NOOK = [(7, 20.6, LANDING, 1.8), (4, 21.2, LANDING, 1.2), (1.2, 20, LANDING, 1.5)]
TOKNOT = [(11.5, 19.6, 4.3, 2.7), (16, 18.2, 4.8, 2.5), (20.4, 16.6, 5.2, 2.2), (24.2, 14, 5.7, 2.5), (27, 10.4, 6.3, 2.5), (30.4, 9.2, PLATE, 2.8)]
TOCOURT = [(34, 14.6, PLATE, 1.9), (34, 17.8, 7.3, 1.75), (34.4, 20.6, COURT, 2.2), (35.4, 23.6, COURT, 3)]
TOSTART = [(28, 32.6, COURT, 2.8), (25, 33.6, 8.3, 2.5), (22, 34.4, START, 3)]
SETOUT = [(16, 34.5, START, 2.6), (8, 34.5, START, 2.6)]
ALONG = [(-67.4, 56.2, 13.9, 2.4), (-62, 56.6, LEDGE, 2.7), (-56, 57.2, 14.2, 2.5), (-49, 57, 14.5, 2.4)]
HOMEWARD = [(6, 52.4, 18.2, 2.4), (12, 52.2, 18.4, 2.8), (17, 51.6, HEAD, 4)]
ONWARD = [(18.5, 56, HEAD, 2.4), (18.6, 61, 18.8, 2.2), (21.4, 66, 19.1, 2.5), (26, 70.4, 19.3, 2.6), (28.6, 74.4, 19.2, 2.8)]
LINES = [curve(n) for n in (WAYIN, TOGAP, TOLANE, NOOK, TOKNOT, TOCOURT, TOSTART, SETOUT, ALONG, HOMEWARD, ONWARD)]
LEVELS = [("disc", (-54, -5.6, 3.6), CAVE), ("disc", (-26, 0, 7.6), HOLLOW), ("disc", (-2.4, 2, 4.4), FAR_BANK), ("disc", (8.6, 20, 3.6), LANDING), ("disc", (14.6, 18.7, 3.2), 4.7),
          ("disc", (34, 11.2, 5.2), PLATE), ("disc", (*MIDDLE, RADIUS), COURT), ("disc", (*START_AT, 5.6), START), ("disc", (*BELL_AT, 6), HEAD)]
BUILT = [(-2.4, 2, 4.4), (34, 11.2, 5.2), (*MIDDLE, RADIUS), (*START_AT, 5.6), (*BELL_AT, 6)]     # floors that somebody laid

# ---- the road that hangs in the air: x, z, height, half width ------------------------------------------------------------------------
ROADS = {
    "R1": [(3.9, 34.4, 8.6, 2.3), (-1, 33.2, 8.9, 2.2), (-7, 32.5, 9.6, 2.2), (-11.4, 33.4, 10.2, 2.2)],                 # the row of snatchers
    "R2": [(-14.4, 34.4, 10.2, 2.3), (-18.5, 35.6, 10.5, 2.4), (-22, 35.9, 10.8, 2.3), (-25.5, 35.4, 11., 2.3)],          # the knot
    "R3": [(-37.1, 34.8, 11.1, 2.3), (-42, 34., 11.4, 2.2), (-46.6, 34.2, 11.6, 2.2)],
    "R4": [(-49.6, 34.8, 11.6, 2.2), (-55, 36.2, 11.4, 2.3), (-59.6, 36.4, 11.2, 2.8), (-64.8, 36.2, 11.2, 2.8)],               # ends in the fork
    "R5": [(-67.6, 37, 11.4, 2.), (-72, 39.2, 12.1, 1.9), (-75.8, 43.4, 12.8, 2.)],                                         # the long way round...
    "R6": [(-76.4, 48.6, 12.8, 2.), (-75.4, 52, 13.2, 1.9), (-72.6, 54.6, 13.7, 2.)],                                     # ...and back to the mountain
    "R7": [(-44.9, 57, 14.5, 2.3), (-39.4, 56, 15.1, 2.2), (-34.6, 55.2, 15.5, 2.3)],
    "R8": [(-21.6, 54, 16.9, 2.3), (-15.6, 52.8, 17.2, 2.2), (-9.4, 52.4, 17.5, 2.2)],
    "R9": [(-6.4, 52.6, 17.5, 2.2), (-1, 53.2, 17.8, 2.2), (4.6, 52.8, 18.1, 2.3)],
}
TOWER = (-76., 46., 3.7, 12.8)                                              # the old post tower's floor: x, z, radius, height
ROUNDS = {                                                                  # x, z, radius, height
    "A1": (7., 38.4, 1.2, 8.6),                                             # beside the first gap of the course
    "Q1": (-62.4, 46.6, 1.95, 12.6),                                       # between the two pushes of the short way
    "T": TOWER,
    "T2": (-74.2, 60.2, 1.25, 14.2),                                        # a courier seal
    "T3": (-82.2, 47.4, 1.3, 12.8),                                         # a courier seal, behind the tower's broken wall
    "L1": (-12.4, 13.2, 2.1, -.3),                                          # a courier seal, beside the first gap
}
ROOT_WAY = [(-53.4, 59., 14.3, 1.1), (-50.6, 61.2, 13.9, 1.), (-47.6, 61.8, 13.8, 1.), (-44.6, 60.6, 14.1, 1.), (-43.2, 58.4, 14.5, 1.1)]   # the slow way past the second gap
ROADS["W1"] = ROOT_WAY
AIR = {name: curve(nodes, .35) for name, nodes in ROADS.items()}
MOVING = {                                                                  # middle of the top: from, to, seconds for one way, phase (0 to 1 of a whole there and back)
    "M1": ((-28.3, 11.1, 35.1), (-34.3, 11.1, 34.9), 2.2, 0.),
    "M2": ((-31.1, 15.2, 55.), (-31.1, 17., 55.), 1.6, 0.),
    "M3": ((-25.3, 17.2, 54.5), (-25.3, 15.4, 54.5), 1.6, 0.),
}
MOVING_SIZE = (3.6, 3.4)

NORTH = 78.                                                                 # where the country beyond begins
# Spot heights of the land round the way: x, z, height.
SPOTS = [
    # south of everything: it falls away
    (-66, -18, 2), (-58, -14, 1), (-50, -15, -2), (-42, -16, -6), (-32, -15, -11), (-22, -12, -12), (-10, -10, -13), (0, -8, -11), (10, -4, -11), (20, 2, -10), (28, -2, -12), (38, -2, -12), (48, 2, -12), (60, 8, -12), (-10, -22, -17), (20, -20, -18), (50, -18, -18), (-50, -28, -14), (-80, -24, 4),
    # the pass's rock in the west
    (-64, -6, 15), (-60, 2, 14), (-52, 3, 13), (-45, 1, 9), (-70, 6, 22), (-60, 10, 13), (-76, -8, 26), (-86, 4, 32), (-38, 2, 5), (-36, 8, 3), (-46, 10, 4), (-82, 20, 24), (-72, 18, 12),
    # the basin: deep and broad, open to the hollow
    (-26, 12, -4), (-32, 16, -8), (-22, 18, -10), (-14, 9, -7), (-9, 8, -7), (-9, -3, -8), (-9, 15, -10), (-3, 12, -6), (-50, 20, -6), (-60, 26, -6), (-44, 28, -11), (-30, 28, -12), (-16, 28, -12), (-3, 24, -10), (4, 28, -10), (-60, 36, -9), (-46, 40, -12), (-30, 40, -13), (-14, 40, -13), (2, 42, -11), (-70, 32, -2), (-80, 36, 6), (-86, 46, 14), (-66, 46, -8), (-50, 48, -10), (-34, 48, -11), (-18, 47, -10), (-4, 47, -8), (6, 44, -6),
    # between the lane and the sea of road, and the cliff under the start
    (0, 9, 5), (-1, 14, 6), (1, 16.6, 5.2), (10, 9, 5), (11, 13.4, 6.4), (16, 12, 3), (20, 10, 0), (13, 24.6, 1), (18, 23.6, 7), (22, 21, 8.4), (26, 20, 9.4), (29.6, 18.6, 9.8), (16, 28, 3), (21, 27.4, 6), (8, 30, -4), (25, 27, 8.6), (39, 17.6, 8.8), (41.4, 11, 8.4), (43, 16, 9), (40, 5, 2), (34, 4, 2), (26, 5.4, 0), (49, 20, 6), (53, 28, 7), (52, 38, 11), (58, 32, 4),
    # behind the court, the headland's cliff
    (46, 46, 15), (38, 47, 15), (30, 44, 13), (28, 50, 17), (40, 56, 15), (54, 50, 12), (16, 43, 11), (12, 46, 9), (24, 43.6, 11), (8, 47, 4), (29, 59, 20), (28, 64, 17.6), (34, 66, 12), (40, 74, 6), (52, 64, 6), (34, 78, 11), (22, 74, 25), (17, 70, 27), (22, 80, 27), (12, 61, 23), (12, 70, 29), (10, 78, 32), (2, 62, 20), (4, 72, 27), (-2, 58, 10),
    # the mountain behind the way back
    (-12, 60, 12), (-22, 62, 15), (-34, 63, 15), (-41, 62, 11), (-54, 63, 18), (-62, 63, 20), (-70, 63, 18), (-78, 60, 14), (-84, 58, 18), (-47.6, 65, 15), (-20, 72, 27), (-40, 72, 28), (-60, 72, 30), (-80, 72, 30), (-92, 60, 28), (-94, 40, 24), (-57, 53, 3), (-64, 53, 2), (-38, 52, -6),
]

def level_in(x, z, kind, shape):
    return in_rect(x, z, shape) if kind == "rect" else shape[2] - np.hypot(x - shape[0], z - shape[1])

def walk(x, z):
    """How far inside the walkable ground a place is (negative outside), and that ground's height. Without the road in the air."""
    x, z = np.asarray(x, float), np.asarray(z, float)
    inside, y = trail(x, z, LINES)
    for kind, shape, level in LEVELS:
        d = level_in(x, z, kind, shape)
        inside, y = np.maximum(inside, d), y + (level - y) * smooth(-1.6, .4, d)
    # Where the road broke off it ends at a clean edge.
    near_gap = (z > -9) & (z < 9)
    off = np.minimum(x - GAP[0], GAP[1] - x)
    inside = np.where(near_gap & (off > -3), np.minimum(inside, -off), inside)
    inside = np.where((z > 28) & (z < 42) & (x < 14), np.minimum(inside, x - SPUR), inside)
    inside = np.where((z > 51) & (z < 64) & (x < -30) & (x > -58), np.minimum(inside, LEDGE_END - x), inside)
    inside = np.where((z > 46) & (z < 60) & (x < 12) & (x > -5), np.minimum(inside, x - HEAD_END), inside)
    return inside, y

def in_air(x, z, skip=()):
    """The same for the road in the air: how far inside, how high, and which piece (index into names)."""
    x, z = np.asarray(x, float), np.asarray(z, float)
    best, height, which, names = np.full(x.shape, -1e9), np.zeros(x.shape), np.full(x.shape, -1), []
    for name, line in AIR.items():
        if name in skip:
            continue
        names.append(name)
        inside, y = trail(x, z, [line])
        # Its ends are broken straight across, not round.
        for (a, b) in ((line[0], line[2]), (line[-1], line[-3])):
            d = np.array([b[0] - a[0], b[1] - a[1]]); d = d / np.hypot(*d)
            inside = np.minimum(inside, np.where(np.hypot(x - a[0], z - a[1]) < 6, (x - a[0]) * d[0] + (z - a[1]) * d[1], 1e9))
        better = inside > best
        best, height, which = np.where(better, inside, best), np.where(better, y, height), np.where(better, len(names) - 1, which)
    for name, (cx, cz, r, y) in ROUNDS.items():
        if name in skip:
            continue
        names.append(name)
        inside = r - np.hypot(x - cx, z - cz)
        better = inside > best
        best, height, which = np.where(better, inside, best), np.where(better, y, height), np.where(better, len(names) - 1, which)
    return best, height, which, names

STEP, WEST, SOUTH = .5, -100., -36.
_x, _z = np.meshgrid(np.arange(WEST, 72, STEP), np.arange(SOUTH, 96, STEP))
def _caps():
    """How high the ground may stand at a place before the camera, looking north and 29 degrees down, loses the way behind it."""
    inside, y = walk(_x, _z)
    air, over, _, _ = in_air(_x, _z)
    both, top = np.maximum(inside, air), np.where(air > inside, over, y)
    cap = np.full(_x.shape, 1e9)
    for k in range(1, 40):
        seen = np.where(both[k:] > -.1, top[k:] + .35 + .5 * k * STEP, 1e9)
        cap[:-k] = np.minimum(cap[:-k], seen)
    return np.minimum(np.minimum(cap, np.roll(cap, 1, 1)), np.roll(cap, -1, 1))
CAP = _caps()
def cap_at(x, z):
    i, k = np.clip((x - WEST) / STEP, 0, CAP.shape[1] - 1.001), np.clip((z - SOUTH) / STEP, 0, CAP.shape[0] - 1.001)
    a, b = i.astype(int), k.astype(int)
    return np.minimum(np.minimum(CAP[b, a], CAP[b, a + 1]), np.minimum(CAP[b + 1, a], CAP[b + 1, a + 1]))

BROKEN = (((-13, -5.6, -9, 9), lambda x: np.minimum(x - GAP[0], GAP[1] - x)), ((0, 11, 28, 42), lambda x: SPUR - x), ((-58, -40, 51, 62), lambda x: x - LEDGE_END), ((0, 9, 46, 60), lambda x: HEAD_END - x))
def height(x, z):
    """The top of the ground: the way, a shoulder beside it, then rock in broad beds down into the basin and up the mountain."""
    x, z = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float))
    inside, y = walk(x, z)
    wild = relief(x, z, SPOTS, 2.7) + 1.9 * rough(x, z, 9, 321) + .6 * rough(x, z, 2.6, 322, 2)
    away = -inside + .7 * rough(x, z, 5, 323) + .3 * rough(x, z, 1.6, 324, 2)
    run = 2.1 + .9 * rough(x, z, 11, 325, 2)
    t = smooth(.3, np.maximum(run, 1.2), away)
    h = y + (wild - y) * t
    q = h / 3.1 + .5 * rough(x, z, 13, 326, 2)
    ledges = h + (np.floor(q) + smooth(.3, .92, q - np.floor(q)) - q) * 3.1
    h = np.where(t < .02, h, h + (ledges - h) * .85 * smooth(0, .3, t) * smooth(1.2, 4, np.abs(wild - y)))
    h = h + .14 * smooth(-.1, .7, -inside) * (1 - t) + .05 * rough(x, z, 1.1, 327, 2) * smooth(.1, .8, -inside)
    # Where the road broke off the rock falls at once, without a shoulder: the gaps are as wide as they were planned.
    for box, beyond in BROKEN:
        off = beyond(x)
        h = np.where((z > box[2]) & (z < box[3]) & (x > box[0]) & (x < box[1]) & (off > .01), np.minimum(h, np.maximum(y - 14 * off, wild)), h)
    # The bottom of the basin is a floor of its own: nothing there falls below the mist.
    bowl = smooth(-82, -76, x) * smooth(20, 14, x) * smooth(9, 15, z) * smooth(60, 54, z)
    bowl = np.maximum(bowl, smooth(-18, -15, x) * smooth(-2, -5, x) * smooth(-17, -14, z) * smooth(20, 15, z))       # and the cleft under the first gap
    h = np.where(bowl > .5, np.maximum(h, -12.1 + .5 * rough(x, z, 6, 328)), h)
    # And nothing stands up into the road in the air.
    air, over, _, _ = in_air(x, z)
    h = np.minimum(h, over - 3.6 + 1.5 * np.maximum(0, -air - .7))
    return np.where(inside > -.02, y, np.where(inside > -.4, h, np.minimum(h, cap_at(x, z))))
