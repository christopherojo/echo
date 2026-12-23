"""The shape of Highmarch's road, as one height field (docs/DECISIONS.md D51).

Drawn toward docs/gameplay/highmarch/01-keep.png: a paved road that climbs over a gorge full of cloud to a gate under the keep.
Coordinates are Unity's own (x east, y up, z north, metres). The camera looks north, so the way climbs as it goes north and
nothing tall stands south of it.

The route. From the landing (0, 3) the walled ramp climbs north-east to the turn (38, 41). There the gate is seen across a chasm
and can't be reached. The snow shelf leads away from it, west over a ridge to the frozen tarn (2, 60), through a cleft and back
east over the high bridge to the grand stair, the forecourt and the gate, which is shut. A second way leaves the landing low, over
the gorge bridge and up a stair in the rock, and meets the first at the turn.

Off the way, for whoever looks: a path down from the gorge bridge, over a worse bridge, to the carriers' camp (15, -19), from
where a lift goes back up to the landing; an old watch rock (50, 60) between two weak bridges, which cut the corner from the turn
to the stair; and the ice cave behind the frozen fall, down to the winch hall (-25, 98), where the gate is opened, and out by the
back onto a ledge above the chasm that ends at the high bridge. Behind the gate is the yard, under the keep's inner door.

The cave is a deep cut in this same height field. `roof` is the mountain as if there were no cave: the lid that is laid over it,
and taken off while somebody is inside. South of the cave's floor the cut is wide enough for the camera to look in.
"""
import numpy as np
from landkit import *

LANDING, TURN, TARN, SPAN, FORECOURT = 0., 10., 14.5, 18., 25.5      # heights of the level places
LOW, CAMP = -2.6, -7.5                                                 # the gorge bridge, the carriers' camp
WATCH, GALLERY, HALL, INNER = 12.5, 12.4, 10., 27.6                    # the watch rock, the cave, the keep's inner door

# x, z, height, half width: middle lines.
RAMP = [(3, 7, LANDING, 3.4), (9, 12.5, 1.1, 3.2), (16.5, 18, 3.2, 3.1), (24, 23.5, 5.4, 3.1), (31, 30, 7.8, 3.1), (36, 36.5, 9.7, 3.4), (38, 41, TURN, 4)]
SHELF = [(38, 42, TURN, 3.6), (33.5, 47.5, 10.7, 2.5), (26, 50.6, 12, 2.2), (18, 51.6, 13.2, 2.3), (11, 53.6, 14.2, 2.8), (5, 57, TARN, 4)]
CLEFT = [(4.4, 64.5, TARN, 3.2), (7.4, 70.5, 15.4, 2.3), (9, 76, 16.9, 2.2), (12, 81, SPAN, 2.7), (14, 82.8, SPAN, 2.2)]
STAIR = [(31, 82.8, SPAN, 3), (32, 87, SPAN, 4.4), (32, 95, 21.6, 4.2), (32, 98, 21.8, 4.2), (32, 106, FORECOURT, 4.2)]
DOWN = [(5.6, 1.4, LANDING, 2.4), (10.6, -1.6, -1.3, 2.1), (14, -2.4, LOW, 2.1), (15.5, -2.5, LOW, 2.1)]
CARVED = [(29.6, 7.2, LOW, 2), (36, 12.5, -1.2, 2), (41, 19, 1.8, 1.9), (44.2, 26, 4.8, 1.9), (44.6, 33, 7.9, 2), (42.6, 38.6, TURN, 2.5)]
CRAG_PATH = [(29.6, 7.2, LOW, 2), (34.5, 4.6, -3.2, 2), (38.6, -1, -4.6, 2), (39, -7.5, -6, 2), (37.4, -11.8, -7.1, 2.2), (35.6, -14.2, CAMP, 2.2)]
LIFT_FOOT = [(12, -18, CAMP, 3), (8.4, -16.4, CAMP, 2.3), (5, -13.8, CAMP, 1.9)]
MOUTH = [(.4, 65.5, TARN, 3), (-2.6, 69.2, 14.4, 2.3), (-5.4, 73.6, 13.6, 2.1), (-7.6, 78, 12.8, 2.4), (-9, 82, GALLERY, 3.5)]
TUNNEL = [(-11.5, 84.5, GALLERY, 2.6), (-15.6, 87.6, 11.6, 2), (-19.6, 91, 10.6, 2.2), (-23, 95, HALL, 3.4)]
BACK = [(-19, 102.6, HALL, 3), (-14.4, 106.2, 10.9, 2.1), (-8.4, 107.6, 12.3, 2.1), (-2.6, 105.4, 13.9, 2.1), (1.4, 100.4, 15.2, 2.1), (4.6, 95, 16.3, 2.1), (8, 89.6, 17.4, 2.2), (11, 84.6, SPAN, 2.3)]
INNER_STAIR = [(32, 141, FORECOURT, 3.8), (32, 142.4, FORECOURT, 3.8), (32, 148.6, INNER, 3.6), (32, 151, INNER, 3.6)]
OPEN_LINES = [curve(n) for n in (RAMP, SHELF, CLEFT, STAIR, DOWN, CARVED, CRAG_PATH, LIFT_FOOT, INNER_STAIR)]
CAVE_LINES = [curve(n) for n in (MOUTH, TUNNEL, BACK)]
# What lies under the lid.
COVERED = [curve(MOUTH[1:]), curve(TUNNEL), curve(BACK[:3] + [(-5.6, 106.8, 13, 2.1), (-3, 105.6, 13.8, 2.1)])]

# Name, from, to, height at each end, half width. The ground falls away beneath them. Then what is wrong with them, along the way
# from the first end (m): holes (from, to, 0 for the whole width, 1 / -1 for its left or right half) and weak boards (where each
# begins). A weak board is BOARD long, and never are more than two side by side: a running jump clears both when they are gone.
BOARD = 1.6
BRIDGES = [("Gorge Bridge", (15, -2.5), (30, 7.4), LOW, LOW, 1.5, [(4.6, 6.2, 0), (8.2, 9.6, 1), (11.4, 13.4, 0)], []),
           ("High Bridge", (13.6, 82.8), (31.4, 82.8), SPAN, SPAN, 1.7, [], [3.4, 7.6, 9.2, 13.4]),
           ("Camp Bridge", (34.4, -14.8), (21.6, -18.1), CAMP, CAMP, 1.4, [(2.4, 3.8, -1), (5, 7.2, 0)], [8.2]),
           ("Watch Bridge", (42.4, 45.2), (48.2, 56.4), TURN, WATCH, 1.3, [], [2.8, 7.2]),
           ("Long Bridge", (47.4, 63.4), (35.6, 84.2), WATCH, SPAN, 1.3, [(12.4, 13.8, 0)], [3, 7.6, 9.2, 16.2, 19.2]),
           ("Jetty", (5, -3.4), (5, -9.4), LANDING, LANDING, 1.5, [], [])]
# Lines that are kept in sight, and the ground that could hide them (x0, x1, z0, z1).
SEEN = [(curve(BACK[3:]), (-9, 16, 72, 108)), (np.array([(42.4, 45.2, TURN, 1.3), (48.2, 56.4, WATCH, 1.3), (50, 61, WATCH, 3.4)], float), (38, 57, 30, 62))]
SPANS = [np.array([(*a, y0, w), (*b, y1, w)], float) for _, a, b, y0, y1, w, _, _ in BRIDGES]
LIFT = (3.4, 6.6, -12.6, -9.4)                                         # the lift's floor, from the camp up to the jetty

LEVELS = [("disc", (0, 3, 8.6), LANDING), ("disc", (38.4, 41.4, 5.8), TURN), ("disc", (1.6, 60, 8.2), TARN), ("rect", (23, 41, 106.6, 119), FORECOURT),
          ("rect", (29.4, 34.6, 116, 127), FORECOURT), ("rect", (21, 43, 126, 143), FORECOURT), ("rect", (28, 36, 149, 151.4), INNER),
          ("disc", (14, -19.4, 8), CAMP), ("rect", LIFT, CAMP), ("disc", (50, 60, 4.4), WATCH)]
CAVES = [("disc", (-9.4, 82.6, 5), GALLERY), ("disc", (-25, 98.5, 9.2), HALL)]
GATE_Z, NORTH = 118.4, 154.                                            # NORTH: where the country beyond begins

# Spot heights of the mountain round the way: x, z, height.
SPOTS = [
    # the gorge in the south and west, under the cloud
    (-58, -26, -22), (-20, -26, -22), (0, -22, -22), (50, -26, -20), (80, -22, -14), (-15, -10, -20), (-46, 0, -22), (-40, 26, -20), (-2, -12, -20), (12, -9, -19),
    # round the camp and the path down to it
    (22, -8, -19), (28, -11, -20), (29, -20, -21), (25.4, -16.4, -19), (25.2, -20.4, -19), (24.6, -12.5, -18), (24, -25, -19), (15, -31, -21), (2, -18, -20), (38, -20, -17), (45, -14, -8), (45.5, -4, 1), (43, 3, 3), (30, 1, -18), (15, -44, -22), (45, -44, -22), (52, 4, 4),
    # the pylon's crag beside the landing
    (-14, 6, 5), (-16, 14, 10), (-13, 20, 7), (-22, 12, 4), (-27, 18, -10), (-14, 27, -8), (-20, 0, -8),
    # under the ramp and the gorge bridge
    (22, 5, -18), (28, -4, -19), (20, 12, -15), (14, 7, -14), (30, 17, -7), (36, 24, -1), (38, 29, 3),
    # between the ramp and the shelf: the cable car's gorge
    (3, 22, -12), (8, 30, -15), (16, 36, -16), (24, 38, -13), (0, 40, -16), (-10, 38, -16), (-28, 44, -17), (28, 42, -6), (12, 45, -8), (2, 48, -9), (-8, 48, -8), (20, 45, -7),
    # the eastern wall
    (50, 14, 5), (48, 24, 14), (52, 34, 21), (49, 43, 21), (62, 6, 8), (66, 22, 24), (74, 44, 38), (62, 56, 33), (56, 66, 30), (54, 78, 30), (82, 70, 44), (80, 8, 10),
    # the bowl north of the turn: open air, so that the gate shows
    (40, 50, 5), (42, 57, -8), (34, 58, -12), (28, 57, -6), (30, 68, -16), (40, 70, -14), (26, 74, -14), (37, 78, -4), (45, 52, -8), (43, 62, -12), (47, 71, -10), (51, 51, 5), (56.5, 60, 17),
    # the pine ridge and the tarn's walls
    (17, 57, 16), (13, 61, 15.6), (14, 66, 17), (17, 72, 20), (15, 78, 21), (22, 66, 4), (-9, 57, 15.4), (-12, 62, 16), (-11, 66, 17), (-10, 72, 24), (-5, 70.6, 24), (0, 71.4, 23), (1, 77, 24), (3.4, 73, 20), (-17, 55, 7), (-24, 62, 10), (-20, 74, 20), (-6, 51, 8),
    # the mountain over the cave
    (-9, 82, 24), (-2, 84, 23), (-15, 88, 23), (-17, 80, 23), (-24, 90, 21), (-25, 98, 22), (-33, 96, 15), (-24, 108, 20), (-15, 105, 21), (-12, 96, 23), (-4, 92, 22), (-3, 98, 20), (-9, 111, 18), (-40, 88, 2), (-44, 104, -10), (-30, 116, 4), (-28, 80, 8),
    # the chasm under the high bridge, open to the west
    (22, 82, -15), (20, 92, -16), (23, 100, -4), (14, 93, -14), (10, 104, -16), (4, 112, -16), (-8, 120, -14), (24, 78, -13), (2.6, 88.6, 21),
    # beside the stair and round the forecourt
    (39, 88, 24), (44.5, 96, 26), (47, 104, 27), (46, 118, 34), (26, 94, 6), (25, 101, 12), (18, 112, 6), (17, 124, 13), (27, 122, 21), (38, 122, 22), (43.6, 122, 26), (66, 100, 44), (80, 120, 50), (4, 126, -6), (-20, 126, -16), (-58, 120, -18), (-57, 70, -20), (-57, 46, -20), (-57, 92, -20), (-48, 72, -4),
    # round the yard
    (15.5, 134, 12), (15, 146, 17), (4, 144, 4), (47, 128, 37), (50, 138, 44), (47, 148, 41), (24, 151, 29.5), (40, 151, 31), (32, 157, 31), (80, 150, 54), (-30, 150, -10),
]

def level_in(x, z, kind, shape):
    return in_rect(x, z, shape) if kind == "rect" else shape[2] - np.hypot(x - shape[0], z - shape[1])

def walk(x, z, bridges=True, cave=True):
    """How far inside the walkable ground a place is (negative outside), and that ground's height."""
    inside, y = trail(x, z, OPEN_LINES + (CAVE_LINES if cave else [curve(BACK[3:])]))
    for kind, shape, level in LEVELS + (CAVES if cave else []):
        d = level_in(x, z, kind, shape)
        inside, y = np.maximum(inside, d), y + (level - y) * smooth(-1.6, .4, d)
    if bridges:
        d, h = trail(x, z, SPANS)
        inside, y = np.maximum(inside, d), np.where(d > inside, h, y)
    return inside, y

def cave(x, z):
    """How far inside the covered floor a place is, and that floor's height."""
    inside, y = trail(x, z, COVERED)
    for kind, shape, level in CAVES:
        d = level_in(x, z, kind, shape)
        inside, y = np.maximum(inside, d), y + (level - y) * smooth(-1.6, .4, d)
    return inside, y

def mountain(x, z, cave=True):
    """The top of the ground: the way, a shoulder beside it, and then the mountain."""
    inside, y = walk(x, z, bridges=False, cave=cave)
    wild = relief(x, z, SPOTS, 2.6) + 2.2 * rough(x, z, 9, 21) + .7 * rough(x, z, 2.6, 22, 2)
    # Cliffs stand in broken steps: the face hangs back at some heights and stands out at others.
    away = -inside + .9 * rough(x, z, 5, 23) + .35 * rough(x, z, 1.6, 24, 2)
    run = 2.6 + 1.1 * rough(x, z, 11, 25, 2)
    t = smooth(.35, np.maximum(run, 1.4), away)
    h = y + (wild - y) * t
    q = h / 2.7 + .6 * rough(x, z, 10, 26, 2)
    ledges = h + (np.floor(q) + smooth(.25, .95, q - np.floor(q)) - q) * 2.7
    h = np.where(t < .02, h, h + (ledges - h) * .75 * smooth(0, .3, t) * smooth(1.2, 4, np.abs(wild - y)))
    # Snow lies a little deeper beside the way than on it.
    h = h + .22 * smooth(-.1, .7, -inside) * (1 - t) + .05 * rough(x, z, 1.1, 27, 2) * smooth(.1, .8, -inside)
    # Level ground under the gatehouse, for when it is taken away.
    under = in_rect(x, z, (20.6, 43.4, 118.6, 126.4))
    h = np.where(under > 0, FORECOURT - .05 + (h - FORECOURT) * smooth(.8, 0, under) * (np.abs(h - FORECOURT) < 3), h)
    return np.where(inside > -.02, y, np.where(inside > -.4, h, np.minimum(h, open_cap(x, z))))

def roof(x, z):
    return mountain(np.asarray(x, float), np.asarray(z, float), cave=False)

def view_cap(x, z):
    """How high anything may stand here before it comes between the camera and the cave's floor."""
    cap = np.full(np.shape(x), 1e9)
    for side in (-1.5, 0, 1.5):
        for back in np.arange(.25, 17, .5):
            inside, y = cave(x + side, z + back)
            # Flatter than the camera looks down, because it sees what is far ahead at a flatter angle.
            cap = np.where(inside > -.1, np.minimum(cap, y + .3 + .55 * back), cap)
    return cap

def open_cap(x, z):
    """The same for two narrow ways the mountain would otherwise hide: the ledge at the cave's back door, and the way onto the watch rock."""
    cap = np.full(np.shape(x), 1e9)
    for line, (x0, x1, z0, z1) in SEEN:
        if not np.any((x > x0) & (x < x1) & (z > z0) & (z < z1)):
            continue
        for side in (-1, 0, 1):
            for back in np.arange(.25, 17, .5):
                inside, y = trail(x + side, z + back, [line])
                cap = np.where(inside > -.1, np.minimum(cap, y + .35 + .8 * back), cap)
    return cap

def height(x, z):
    """The ground itself, cut open south of the cave so that the camera (looking north, 50 degrees down) sees its floor."""
    x, z = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float))
    h, near = mountain(x, z), (x > -42) & (x < 6) & (z > 52) & (z < 114)
    if near.any():
        px, pz = x[near], z[near]
        cap = view_cap(px, pz)
        # Where people walk it stays as it is.
        keep = walk(px, pz, bridges=False)[0] > -.6
        h[near] = np.where(keep, h[near], np.minimum(h[near], cap))
    return h

KEEP, KEEP_X, KEEP_Z = 36., 4., 188.
FAR = (-330., 350., NORTH - 2, 560.)

def far_height(x, z):
    """The country beyond: crags in the cloud, then the snow peaks."""
    away = np.hypot(x - 20, z - 40)
    crags = 70 * ridged(x, z, 95, 41, 4) ** 1.6 - 26 + 8 * rough(x, z, 22, 43)
    peaks = 190 * ridged(x + 40, z, 230, 47, 5) ** 1.5 - 20
    h = crags + (peaks - crags) * smooth(210, 380, away)
    # The hill behind the gate, in ledges like the road's own cliffs.
    hill = np.exp(-((x - 44) / 34) ** 2 - ((z - 158) / 24) ** 2)
    h = h + hill * (24 + 16 * smooth(34, 62, x) + 6 * rough(x, z, 14, 51) - h)
    q = h / 5 + .6 * rough(x, z, 24, 52)
    h = h + (np.floor(q) + smooth(.3, .9, q - np.floor(q)) - q) * 5 * .7 * smooth(300, 180, z) * (1 if np.ndim(h) else 1)
    # A clear way for the eye: down the valley in the north-west, and level ground under the keep.
    h = h - 40 * np.exp(-((x + 62) / 40) ** 2) * (1 - smooth(300, 460, z))
    d = np.hypot((x - KEEP_X) / 1.25, z - KEEP_Z)
    h = h + (KEEP - h) * (1 - smooth(20, 46, d + 5 * rough(x, z, 18, 49)))
    return h

