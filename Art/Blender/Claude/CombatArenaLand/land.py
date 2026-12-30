"""The shape of the combat arena's land: numbers only, no Blender.

A round theatre older than the kingdoms, gone back to the hills. A flat floor, 28 m across; round it hills in terraces of 1.2, 2.4 and 3.4 m
with sharp edges to jump from; between them six ways up which lead old mouths that foes step out of, and in the south the hollow
where the party appears. A broken arch joins two terraces in the east; in the west the same arch has a gap.
Coordinates are Unity's own (x east, y up, z north, metres); the middle of the floor is 0, 0, 0. The camera looks north, so the south is low.

The land is a height field with cuts: TIERS are fields that are positive on a terrace, and the ground's height depends on the highest
terrace a place lies on (its level, 0 to 3). Where two levels meet there is an upright wall, but where a ramp crosses it there is none.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import numpy as np
from landkit import smooth, rough, trail, curve

R = 14.                                                                # the floor
FLOOR = -.012                                                          # the ground under the paving and under the eight stones
LEVELS = (0., 1.2, 2.4, 3.4)                                           # the terraces' heights
HOLLOW, HOLLOW_R = (0., -20.), 4.
RAIL = 24.3                                                            # nobody gets further out than this
MOUTHS = [(-20., 8.), (20., 8.), (-20., -7.), (20., -7.), (-9., 21.), (9., 21.)]
STONES = [((0., 0.), 1.8, 24), ((-7., 5.), 1.6, 8), ((7., 5.), 1.6, 8), ((-8., -4.), 1.5, 6), ((8., -4.), 1.5, 6), ((0., 9.5), 1.65, 12), ((-4.4, -9.4), 1.45, 10), ((4.4, -9.4), 1.45, 10)]

def _way(at):
    r = np.hypot(*at)
    u, v = at[0] / r, at[1] / r
    return curve([(u * d, v * d, y, w) for d, y, w in ((12.6, 0, 3.5), (15.4, .05, 3.05), (18.4, .22, 2.65), (r, .45, 2.4), (24.4, .5, 2.3), (27.8, .5, 2.2))])
WAYS = [_way(at) for at in MOUTHS]
SOUTH = [curve([(0, -12.4, 0, 3.4), (0, -15, 0, 2.8), (0, -17.5, 0, 2.6)])]

# The arches: from a round tower of the third level to one of the second (E) — in the west the same, with a gap.
ARCHES = [((13.7, 10.9), 1.75, (17.1, 1.8), 1.65), ((-13.8, 11.0), 1.75, (-17.1, 1.8), 1.65)]

# x, z, height, half width. Each is a slope one can walk, foes too.
def _mirror(nodes):
    return [(-x, z, y, w) for x, z, y, w in nodes]
W = 1.25
_EAST = [
    [(6.0, 16.7, .1, W), (4.3, 17.2, .65, W), (2.6, 17.7, 1.2, W)],                    # north hill, from the way beside it
    [(8.3, 14.7, .06, W), (9.6, 13.9, .6, W), (10.9, 13.1, 1.2, W)],                   # north-east hill, from the same way
    [(10.9, 13.2, 1.2, W), (11.5, 14.6, 1.8, W), (12.3, 16.0, 2.4, W)],
    [(12.6, 16.2, 2.4, W), (13.9, 17.0, 2.9, W), (15.3, 17.4, 3.4, W)],
    [(16.3, 14.7, 2.4, W), (15.5, 13.5, 2.9, W), (14.75, 12.35, 3.4, W)],              # up to the arch
    [(17.9, 9.2, .33, W), (17.2, 11.8, 1.4, W), (16.9, 14.2, 2.4, W)],
    [(19.4, 5.5, .32, W), (19.8, 3.0, 1.4, W), (20.1, .4, 2.4, W)],                    # east hill, straight up to its second level
    [(15.5, -3.5, .06, W), (16.0, -2.1, .6, W), (16.5, -.6, 1.2, W)],
    [(15.0, -7.7, .06, W), (14.9, -9.4, .62, W), (14.6, -11.0, 1.2, W)],               # south-east hill
    [(12.6, -12.4, 1.2, W), (11.6, -14.4, 1.8, W), (10.6, -16.4, 2.4, W)],
    [(2.0, -16.2, .0, W), (3.8, -16.6, .6, W), (5.6, -16.9, 1.2, W)],                  # and from the hollow's way
]
RAMPS = [curve(n, .5) for n in _EAST + [_mirror(n) for n in _EAST]
         + [[(-2.0, 17.6, 1.2, W), (-.5, 18.9, 1.8, W), (1.1, 20.2, 2.4, W)], [(1.5, 20.4, 2.4, W), (.3, 21.6, 2.9, W), (-1.0, 22.8, 3.4, W)]]]

def table(at, *rows):
    """A value that goes smoothly from row to row (degrees from north, the same to the east and to the west)."""
    a, v = zip(*rows)
    return np.interp(at, a, v)

def off_north(x, z):
    return np.degrees(np.abs(np.arctan2(x, z)))

def ways(x, z):
    """How far inside the open ways and the hollow a place is, and the ways' height there."""
    a, y = trail(x, z, WAYS)
    b, _ = trail(x, z, SOUTH)
    hollow = HOLLOW_R - np.hypot(x - HOLLOW[0], z - HOLLOW[1])
    return np.maximum(np.maximum(a, b), hollow), y * smooth(-1.5, .5, a)

def both(a, b, k=2.4):
    """Inside both, with a rounded corner."""
    return -np.logaddexp(-k * a, -k * b) / k

def tiers(x, z):
    """For each of the three terraces how far inside it a place is (negative outside)."""
    x, z = np.asarray(x, float), np.asarray(z, float)
    r, off, open_ = np.hypot(x, z), off_north(x, z), ways(x, z)[0]
    # The masons' work is round; where the hill has taken it back its edge wanders.
    wild = table(off, (0, .15), (60, .2), (80, .5), (180, .8))
    stray = wild * (.55 * rough(x, z, 5.5, 31) + .2 * rough(x, z, 1.9, 32, 2))
    first = both(r - table(off, (0, 16.2), (46, 15.8), (89, 15.9), (125, 15.9), (180, 16.4)) + stray, -open_ - .35 + stray * .4)
    second = both(r - table(off, (0, 18.8), (46, 18.4), (75, 18.5), (100, 18.7), (118, 19.4), (140, 19.0), (160, 19.4), (180, 20)) + stray, -open_ - 1.7 + stray)
    third = both(r - table(off, (0, 21.4), (46, 20.9), (62, 21.2), (69, 40), (180, 60)) + stray, -open_ - 3.0 + stray)
    for (ax, az), ar, (bx, bz), br in ARCHES:
        # In front of the towers no hill: they stand there from the ground up.
        for tx, tz, tr in ((ax, az, ar), (bx, bz, br)):
            first = first - 3 * smooth(tr + 1.9, tr + .7, np.hypot(x - tx, z - tz)) * smooth(.9, -.3, r - np.hypot(tx, tz))
        third = np.maximum(third, ar - np.hypot(x - ax, z - az))
        second = np.maximum(second, np.maximum(ar + .02 - np.hypot(x - ax, z - az), br - np.hypot(x - bx, z - bz)))
        first = np.maximum(first, np.maximum(ar + .04 - np.hypot(x - ax, z - az), br + .02 - np.hypot(x - bx, z - bz)))
    return np.stack([first, second, third])

def level_of(fields):
    """0 to 3: the highest terrace a place lies on."""
    return np.where(fields[2] > 0, 3, np.where(fields[1] > 0, 2, np.where(fields[0] > 0, 1, 0)))

def rim(x, z):
    """The country outside: cliffs in the north, banks at the sides, and in the south it falls away."""
    r, off = np.hypot(x, z), off_north(x, z)
    near = table(off, (0, 3.6), (9, 3.9), (17, 5.6), (24, 5.7), (46, 6.8), (68, 5.4), (90, 4.4), (112, 3.0), (135, 2.45), (155, 2.35), (166, 1.3), (174, .7), (180, .65))
    middle = table(off, (0, 2.5), (9, 3.4), (20, 8), (27, 9.5), (46, 11), (68, 8), (90, 5.6), (112, 2.9), (135, .2), (155, -2.4), (180, -3.4))
    beyond = table(off, (0, -2), (10, 0), (26, 13), (46, 16), (90, 8), (112, 3), (135, -3), (180, -8))
    h = near + (middle - near) * smooth(27, 35, r) + (beyond - middle) * smooth(36, 58, r)
    h = h + (1.3 * rough(x, z, 9, 21) + .5 * rough(x, z, 3, 22, 2)) * smooth(25, 31, r) * table(off, (0, 1.5), (110, 1), (180, .7))
    # Rock breaks in steps; grass doesn't.
    q = h / 2.3 + .6 * rough(x, z, 9, 26, 2)
    steps = h + (np.floor(q) + smooth(.2, .9, q - np.floor(q)) - q) * 2.3
    return h + (steps - h) * .7 * table(off, (0, 1), (90, .8), (130, .2), (180, 0))

def height(x, z, level=None):
    """The ground's height; with a level, as if that were the terrace the place lies on."""
    x, z = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float))
    if level is None:
        level = level_of(tiers(x, z))
    r, (open_, y) = np.hypot(x, z), ways(x, z)
    ground = y + .05 * (1 + rough(x, z, 3.1, 41, 2)) * smooth(.4, -.6, open_) * smooth(14.4, 15.4, r)
    # The towers' tops are paved and level; ramps end at their rims.
    off_tower = np.ones_like(x)
    for (ax, az), ar, (bx, bz), br in ARCHES:
        for tx, tz, tr, k in ((ax, az, ar, 3), (bx, bz, br, 2)):
            off_tower = np.where((np.hypot(x - tx, z - tz) < tr + .05) & (np.asarray(level) >= k), 0, off_tower)
    flat = np.asarray(LEVELS)[level] + .045 * rough(x, z, 3.4, 42, 2) * off_tower
    # Behind the hollow only a low bank: the camera looks over it.
    flat = np.where(np.asarray(level) == 1, flat - .5 * smooth(-22.4, -23.8, z) * smooth(6.5, 4.5, np.abs(x)), flat)
    h = np.where(np.asarray(level) == 0, ground, flat)
    inside, up = trail(x, z, RAMPS)
    # On the open ways the ramps count for nothing: foes come down there, four metres abreast.
    h = h + (up - h) * smooth(-1.05, -.05, inside) * smooth(1.0, .3, open_) * off_tower
    out = smooth(24.55, 26.3, r) * np.maximum(smooth(.25, 1.3, -open_), smooth(26.9, 27.4, r))
    h = h + (rim(x, z) - h) * out
    return np.where(r < 14.15, FLOOR, FLOOR + (h - FLOOR) * smooth(14.15, 15.3, r))

def far_height(x, z):
    r, off = np.hypot(x, z), off_north(x, z)
    rolling = 26 * (.5 + .5 * rough(x + 7, z, 90, 43, 3)) - 12 + 5 * rough(x, z, 26, 44, 2)
    peaks = 150 * np.clip(.55 + .8 * rough(x + 60, z - 20, 210, 47, 4), 0, 2) ** 2.2 - 14
    h = rolling + (peaks - rolling) * smooth(150, 340, r)
    # A wide valley opens in the north, where one looks first.
    return h - (h * .55 + 8) * np.exp(-((x + 8) / 42) ** 2) * smooth(40, 90, z) * smooth(330, 210, z)
