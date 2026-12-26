"""The shape of Awakening's land as one height field (docs/DECISIONS.md D51; owner's notes N005, N011, N014, N016, N019).

Drawn toward docs/gameplay/opening/01-awakening.png to 08-mill.png and 36-orchard-traversal.png. A mill valley on the side of a hill: the
hill climbs in the west with its pear terraces and an old aqueduct, the river runs far below in the east.
Coordinates are Unity's own (x east, y up, z north, metres).

You wake in a round garden (0, -2). A road winds up over a knoll and through a gateway into three walled gardens (z 32 to 80), whose gates
do not lie in a line. Behind the dead tree's lawn (0, 88) the land breaks off into a brook's ravine: one broad old bridge leads over it,
and beside it steps go down to the water, a place of its own. Beyond lie the village square, the orchard, a knoll with the first near view of the
mill, the mill court (Art/Blender/Claude/MillCourt, kept as it is) and a road that climbs to a pass above the coast.

Everything that was fought on or learned on keeps its x and z, and its height 0. Only the gates between the gardens move sideways.
The camera looks north and 29 degrees down from 18 m south of the players and 11 m above them: nothing may stand higher than its line.
"""
import numpy as np
from landkit import *

MILL = (13., 208.)                                                      # the middle of the mill court; its own model lies within this many metres
MILL_OWN, MILL_FLOOR = 15., 9.1
BROOK_Y = -4.4                                                          # the bed of the brook where one walks in it
PASS_Y = 6.4
BELVEDERE_Y = 1.7
GATES = {"gate": (0., 29.8), "one": (-8., 44.5), "two": (9., 62.3), "three": (-9., 80.2), "village": (13., 120.4), "echo": (13., 148.), "orchard in": (13., 161.7), "orchard out": (13., 182.3)}

# x, z, height, half width: middle lines of the ways.
ROAD = [(0, 6, 0, 4.4), (.5, 11.6, 0, 4.4), (3.6, 16, 1., 4.9), (4.4, 19.6, 1.05, 5.), (2.2, 23.6, .05, 4.8), (.2, 26.2, 0, 3.3), (0, 28, 0, 3.05), (0, 31.6, 0, 3.05), (-.4, 34.5, 0, 4)]
ONE = [(-7.6, 41.5, 0, 3.4), (-8, 44.5, 0, 3.), (-6.6, 48, 0, 3.6)]
TWO = [(9, 59.6, 0, 3.4), (9, 62.3, 0, 3.), (7.4, 65, 0, 3.6), (3, 67.6, 0, 4)]
THREE = [(-9, 77.4, 0, 3.4), (-9, 80.2, 0, 3.), (-8, 83, 0, 3.6), (-5, 86, 0, 4)]
# The bridge: broad at both ends, bitten away on both sides in the middle, where the barricade closes it.
BRIDGE = [(2.4, 95, 0, 4), (3.7, 100, 0, 3.7), (5.6, 104.4, 0, 3.6), (6.75, 107.3, 0, 3.1), (7.35, 108.6, 0, 1.95), (7.75, 109.5, 0, 1.95), (8.4, 110.8, 0, 3.), (9.9, 114, 0, 3.6), (12, 117.6, 0, 3.4), (13, 119.6, 0, 2.2), (13, 121.6, 0, 2.2), (13, 124, 0, 4)]
# Down to the brook and back: a broad way in the west, and steps beside the bridge head.
DOWN = [(-6.6, 91.5, 0, 3.), (-11.2, 94.4, -.5, 2.7), (-15.6, 98.6, -2.3, 2.6), (-17, 103.4, -4., 2.8), (-14.6, 107.2, BROOK_Y, 3.6)]
STAIR = [(-2.6, 95.4, 0, 2.2), (-4.4, 98.6, -.7, 1.9), (-5.6, 103.2, -3.3, 1.9), (-6.4, 106, BROOK_Y, 2.8)]
BED = [(-16.4, 109.6, BROOK_Y, 4.4), (-10.5, 110.4, BROOK_Y, 4.9), (-4.6, 109.2, BROOK_Y, 4.3), (-1.4, 109.8, BROOK_Y, 2.6)]
VIEW = [(3, 71.4, 0, 3), (7.4, 70.8, 0, 2.6), (9.6, 71., .15, 2.3), (13.4, 71.8, 1.6, 2.2), (16, 71.8, BELVEDERE_Y, 2.6)]
TO_ORCHARD = [(13, 146.4, 0, 4), (13, 148, 0, 2.6), (13.6, 150, 0, 3.4), (18, 153.6, .6, 4.6), (16.6, 158.4, .25, 4.4), (13, 161.7, 0, 4), (13, 164, 0, 5)]
TO_MILL = [(13, 180, 0, 4.6), (13, 182.3, 0, 3.5), (11.4, 185, .5, 3.9), (7.8, 188.6, 1.7, 4.2), (8.4, 192, 1.5, 3.9), (11.4, 194.6, .5, 3.1), (13, 197, 0, 2.35), (13, 199.6, 0, 2.35)]
ONWARD = [(13, 216.4, 0, 2.35), (13, 222, 0, 2.35), (13.6, 225, .3, 3.4), (18, 230, 1.6, 4.4), (25.4, 233.6, 3.3, 4.5), (31.4, 239, 4.9, 4.4), (31.6, 246, 6.2, 4.6), (29, 252, PASS_Y, 5)]
WAYS = dict(road=ROAD, one=ONE, two=TWO, three=THREE, bridge=BRIDGE, down=DOWN, stair=STAIR, bed=BED, view=VIEW, to_orchard=TO_ORCHARD, to_mill=TO_MILL, onward=ONWARD)
LINES = [curve(n) for n in WAYS.values()]
# Rooms: middle, half sizes, how round (2 an ellipse, more a box with round corners), height, how uneven its rim.
ROOMS = {"waking": ((0., -2.), (11.6, 11.), 2., 0., .25), "herbs": ((-4.6, 38.), (12.4, 5.8), 3.6, 0., .35), "ring": ((3.6, 53.4), (12.8, 8.1), 2.8, 0., .35), "water": ((-6., 71.3), (12.6, 8.1), 3.6, 0., .35),
         "belvedere": ((18., 71.8), (4.4, 4.6), 2., BELVEDERE_Y, .15), "tree": ((-.4, 89.), (10.6, 8.6), 2., 0., .7), "refuge": ((10.6, 105.4), (3.4, 3.), 2., 0., .1), "isle": ((-12.6, 114.4), (3.4, 2.6), 2., BROOK_Y + .5, .3),
         "square": ((13.4, 134.6), (12.4, 13.4), 3.6, 0., .7), "orchard": ((13., 171.9), (14., 9.5), 2.6, 0., .7), "pass": ((28., 254.), (8., 6.5), 2., PASS_Y, .7)}
MINOR = ("isle",)
# Doors and porches of the houses one can enter, and the ghost house: rectangles of the walkable land at height 0 (x0, x1, z0, z1).
PLOTS = {"west house": (1.7, 7.4, 122.3, 127.7), "cottage": (18.6, 24.3, 134.3, 139.7), "ghost": (2.9, 7.6, 138.4, 143.6)}

# The brook falls out of the western hill, runs through the ravine and under the bridge, and down to the river. x, z, height of its water, half width.
FALL = (-23.5, 113.)
SPRING = [(-74, 142, 15, 1.6), (-58, 133, 11.4, 1.7), (-44, 124, 7., 1.8), (-33, 117.4, 4.6, 1.9), (-27, 114, 4., 1.9)]
BROOK = [(-24, 113, BROOK_Y + .16, 3.4), (-17, 111, BROOK_Y + .16, 4.2), (-10, 110.6, BROOK_Y + .14, 4.6), (-3, 109.6, BROOK_Y + .1, 4.2), (3, 109.8, BROOK_Y + .05, 3.4), (10, 110.8, BROOK_Y, 3.), (17, 110.6, -5.2, 2.8), (26, 107, -8.4, 2.8), (36, 102, -12.2, 3.4), (46, 98, -14., 4.)]
RIVER = [(74, 262, -9, 6), (64, 238, -10, 6), (57, 212, -11, 6.5), (54, 186, -11.8, 6.5), (56, 160, -12.4, 7), (54, 132, -13.2, 7), (49, 104, -14, 7.5), (48, 76, -14.6, 7.5), (53, 46, -15.2, 8), (57, 14, -15.8, 8), (52, -20, -16.4, 8), (44, -54, -17, 8)]
FEED, STREAM, FLOW = (curve(n) for n in (SPRING, BROOK, RIVER))
WATERS = ((FLOW, 1.9), (FEED, .9), (STREAM, .5))
CHANNEL = [(-15.6, 77.6), (-15.6, 65.2), (1.9, 65.2)]                  # the water garden's stone channel, x and z

# How high the country lies away from the ways: spot heights like on a map.
SPOTS = [(0, -16, -4), (0, -26, -15), (-16, -22, -11), (16, -24, -15), (-20, -4, 3), (-34, -14, 4), (20, 0, -4), (30, -10, -12),
         (-18, 18, 4.4), (-36, 20, 11), (13, 14, -1.6), (24, 20, -7), (-24, 38, 5), (-42, 44, 13), (17, 38, -1.6), (29, 42, -8), (-20, 56, 4.), (-38, 66, 12), (21, 54, -1.6), (31, 58, -8), (-22, 74, 4.6), (-40, 86, 12), (28, 74, -5), (34, 78, -9), (0, 97, .2),
         (-24, 92, 4.), (-34, 104, 8), (-22, 104, 1.), (12, 92, -2.5), (22, 94, -7), (-26, 121, 7), (-14, 121, 2.4), (-6, 119, .6), (20, 112, -5), (28, 116, -5),
         (-8, 130, 3.), (-22, 136, 7.4), (-40, 140, 14), (-8, 146, 3.6), (30, 128, 1.), (31, 146, 1.6), (40, 134, -5), (4, 154, 1.6), (22, 157, 1.6), (-8, 162, 4.4), (-28, 168, 11), (32, 164, 1.4), (42, 170, -4), (-8, 178, 4), (32, 180, 1.6), (0, 186, 2.6), (22, 190, .8), (-2, 196, 3.),
         (-12, 208, 5), (-30, 210, 11), (36, 206, 1.4), (13, 226, 2.4), (0, 228, 5), (-16, 236, 10), (34, 222, 3.), (42, 236, 1), (16, 244, 7.4), (42, 252, 3), (10, 262, 7), (28, 268, .5), (46, 268, -7), (6, 274, 3)]

TENT, CAMP_Y = (-18.9, 106.), -4.28                                    # the wanderer's tent by the brook, and its level ground
def room(x, z, name):
    """How far inside a room a place is."""
    (cx, cz), (hx, hz), power, _, uneven = ROOMS[name]
    u, v = np.abs(x - cx) / hx, np.abs(z - cz) / hz
    q = (u ** power + v ** power + 1e-12) ** (1 / power)                 # 1 on the rim
    far_ = np.hypot(x - cx, z - cz)
    return np.where(far_ > .5, far_ * (1 / np.maximum(q, 1e-6) - 1), min(hx, hz)) + uneven * 1.6 * rough(x, z, 7, 611, 2)

def on_land(x, z):
    """How far inside the walkable land a place is (negative outside), and that land's height."""
    x, z = np.asarray(x, float), np.asarray(z, float)
    inside, y = trail(x, z, LINES)
    for name, (_, _, _, level, _) in ROOMS.items():
        d = room(x, z, name)
        inside, y = np.maximum(inside, d), y + (level - y) * smooth(-1.6, .1, d)
    for r in PLOTS.values():
        d = in_rect(x, z, r)
        inside, y = np.maximum(inside, d), y + (0 - y) * smooth(-1., 0, d)
    # Between the gardens stand walls: only their gates are open.
    return inside, y

STEP, X0, X1, Z0, Z1 = .5, -112, 100, -62, 276
_x, _z = np.meshgrid(np.arange(X0, X1, STEP), np.arange(Z0, Z1, STEP))
def _caps():
    """How high the ground may stand at a place before it hides the way behind it from the camera."""
    inside, y = on_land(_x, _z)
    cap = np.full(_x.shape, 1e9)
    for k in range(1, 40):
        seen = np.where(inside[k:] > .3, y[k:] + .35 + .52 * k * STEP, 1e9)
        cap[:-k] = np.minimum(cap[:-k], seen)
    for by in range(1, 5):
        cap = np.minimum(cap, np.minimum(np.roll(cap, 1, 1), np.roll(cap, -1, 1)))
    return cap
CAP = _caps()
def cap_at(x, z):
    i, k = np.clip((x - X0) / STEP, 0, CAP.shape[1] - 1.001), np.clip((z - Z0) / STEP, 0, CAP.shape[0] - 1.001)
    a, b = i.astype(int), k.astype(int)
    return np.minimum(np.minimum(CAP[b, a], CAP[b, a + 1]), np.minimum(CAP[b + 1, a], CAP[b + 1, a + 1]))

TERRACE = 1.9
def beds(h, x, z):
    """Counts the orchard's terraces: a wall stands where this passes a whole number."""
    return h / TERRACE + .3 * rough(x, z, 24, 621, 2)

def orchard(x, z):
    """Where people laid terraces: the near hillsides, not the ravine nor the river's banks."""
    ravine = np.maximum(smooth(16, 6, np.abs(z - 108) + .25 * np.maximum(-x - 20, 0)), smooth(-9, -14, z))
    return smooth(-.5, -.1, rough(x, z, 40, 631, 2)) * (1 - ravine) * smooth(262, 250, z)

def rise(x, z):
    """The slopes before anybody laid terraces on them."""
    near_ = np.hypot(x - MILL[0], z - MILL[1])
    h = relief(x, z, SPOTS, 8.) + (1.5 * rough(x, z, 21, 641) + .45 * rough(x, z, 6, 642, 2)) * smooth(16, 30, near_)
    return h + (1.85 + .3 * rough(x, z, 9, 643, 2) - h) * smooth(30, 19, near_)

def wild_at(x, z):
    """The ground as it would be without anybody's way over it."""
    h = rise(x, z)
    bank = smooth(-2.4, .6, h)                                         # rock below, meadows above
    q = beds(h, x, z)
    h = h + (np.floor(q) + smooth(.8, .97, q - np.floor(q)) - q) * TERRACE * bank * orchard(x, z) * smooth(22, 30, np.hypot(x - MILL[0], z - MILL[1]))
    q = h / 2.7 + .5 * rough(x, z, 13, 644, 2)
    h = h + ((np.floor(q) + smooth(.35, .95, q - np.floor(q)) - q) * 2.7) * .85 * (1 - bank) * smooth(-14, -10, h)
    # The hill in the west, the far bank in the east.
    west, east = -x + 12 * rough(x, z, 60, 645, 2), x + 10 * rough(x, z, 60, 646, 2)
    h = h + 20 * smooth(42, 108, west) + 10 * ridged(x, z, 55, 647) * smooth(50, 100, west) + (17 * smooth(64, 100, east) + 6 * ridged(x, z, 50, 648) * smooth(68, 100, east))
    for line, deep in WATERS:
        w, level = trail(x, z, [line])
        bed = level - deep * smooth(-.4, 1.8, w)
        steep = .75 if line is STREAM else .5
        h = h + (np.minimum(h, bed + steep * np.maximum(-w, 0)) - h) * smooth(-9 if line is FLOW else -4, -.5, w)
    return h

def height(x, z):
    """The top of the ground."""
    x, z = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float))
    inside, y = on_land(x, z)
    away = -inside + (.7 * rough(x, z, 5, 651) + .3 * rough(x, z, 1.6, 652, 2)) * smooth(.4, 2, -inside)
    built = np.maximum(smooth(13, 9, np.hypot(x - 7, (z - 107.5) * 1.05)), smooth(3, 1, np.abs(np.hypot(x - 18, z - 71.8) - 4)) * smooth(14, 15, x))
    t = smooth(.25, 2.6 - 1.7 * built, away)
    wild = wild_at(x, z)
    h = y + (wild - y) * t
    # Where the bank breaks off it breaks in beds: ledges with steep fronts, not a curtain.
    q = h / 1.7 + .55 * rough(x, z, 8, 654, 2)
    h = h + (np.floor(q) + smooth(.45, .95, q - np.floor(q)) - q) * 1.7 * .85 * smooth(.35, 1.3, -inside) * smooth(1.5, 4, np.abs(y - wild)) * smooth(9, 4, -inside) * (1 - built)
    h = h + .1 * smooth(-.1, .7, -inside) * (1 - t) + .05 * rough(x, z, 1.1, 653, 2) * smooth(.1, .8, -inside)
    # The mill court's own model lies here; its rim comes up over this ground.
    own = smooth(MILL_OWN + 1.4, MILL_OWN - .6, np.hypot(x - MILL[0], z - MILL[1]))
    h = h + (np.minimum(h, -1.6) - h) * own
    y = np.where(np.hypot(x - MILL[0], z - MILL[1]) < MILL_OWN, y - .03, y)
    isle = room(x, z, "isle")
    h = np.where(inside > -.02, y, np.where(isle > -1.4, np.minimum(h, cap_at(x, z) + .4), np.minimum(h, cap_at(x, z))))
    return h + (CAMP_Y - h) * smooth(3.4, 2.1, np.hypot(x - TENT[0], z - TENT[1]))
