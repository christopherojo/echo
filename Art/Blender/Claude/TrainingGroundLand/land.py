"""The shape of the training ground's valley (the owner's notes N383 to N390): numbers only, no Blender.

A spring valley above the opening village. Six round pads, each for one part of what the tutorial teaches, joined by broad ways; between
them grass hills with ledges to jump up and off; and round the outside and up an obstacle course: lane, pond, crag, ravine, hill top, slide.
Coordinates are Unity's own (x east, y up, z north, metres). What stands on the pads and on the course is put there by
Assets/Echo/Scripts/Editor/TrainingCourseBuilder.cs, which counts on these middles, radii and heights: they may not move.

Nobody gets caught anywhere: every ledge below the course is at most 1.25 m above something one can stand on, or has a grass slope on one
side; the pond has a beach in the west, the ravine opens to the south. check.py walks all of it.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
import numpy as np
from landkit import smooth, rough, ridged, relief, trail, curve, in_rect, spread, contour

# ---- what may not move ------------------------------------------------------------------------------------------------------

# Middle, radius, height.
PADS = {"hub": ((0., 0.), 9., 0.), "strikes": ((-23., -2.), 10., 1.), "leaps": ((-21., 23.), 9., 2.2), "echo": ((0., 25.), 8., 1.2),
        "timing": ((21., 21.), 9.5, .6), "ring": ((0., -31.), 14., -1.)}
WAYS = [("hub", "strikes"), ("hub", "echo"), ("hub", "timing"), ("hub", "ring"), ("strikes", "leaps"), ("leaps", "echo"), ("echo", "timing")]
WIDE = 2.25                                                            # half a way
START, LANE, SWEEPS, LANDING = (11., 17., -8., -2., 0.), (18., 31., -9.2, -4.8, .3), ((37., 0.), 5., 1.), (34., 40., 18., 24.4, 2.)
POND, WATER, BANK = (33.5, 40.5, 6., 18.), .6, 1.4                     # nothing but water between its two banks
RISE, TOP = 1.2, 6.8                                                   # a ledge of the crag, and the crag's top
GAP = ((28., 37.), (12., 41.))                                         # over the ravine: from the crag's edge to the hill's
HILL, HILL_R, HILL_Y, HILL_EDGE = (3., 41.), 5., 7.6, 7.4
RAVINE = 1.9

# The crag's ledges lie on a bow from the landing to the top: its middle, its radius, the angle it begins at.
BOW, BOW_R, BOW_FROM = (16.57, 19.53), 21.15, 15.
LEDGES = (0., 2.95, 5.9, 8.85)                                         # how far along it each one's edge is

def on_bow(x, z):
    """How far along the crag's bow a place is, and how far right of it (m)."""
    dx, dz = x - BOW[0], z - BOW[1]
    along = np.radians(np.mod(np.degrees(np.arctan2(dz, dx)) - BOW_FROM + 180, 360) - 180) * BOW_R
    return along, np.hypot(dx, dz) - BOW_R

def bow_at(s, q=0.):
    a = np.radians(BOW_FROM) + s / BOW_R
    return BOW[0] + np.cos(a) * (BOW_R + q), BOW[1] + np.sin(a) * (BOW_R + q)

def closed(nodes, step=1.):
    """A smooth ring through nodes (x, z)."""
    p, out = np.array(nodes, float), []
    for i in range(len(p)):
        a, b, c, d = p[i - 1], p[i], p[(i + 1) % len(p)], p[(i + 2) % len(p)]
        n = max(2, int(np.hypot(*(c - b)) / step))
        for t in np.arange(n) / n:
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out)

# Where nobody gets further: a dry wall, a hedge or a cliff stands along all of it.
RIM = closed([(0, -48.6), (9, -47), (15.6, -41.4), (19.4, -33.6), (22, -26.4), (26.4, -19.6), (31.6, -13.6), (38.6, -9.4), (44.2, -4.6), (45.4, 2), (44.4, 8), (43.6, 13.4),
              (42.2, 18.2), (41.5, 22.4), (41.2, 26), (40., 30), (38.4, 33), (36.4, 35.9), (34, 38.6), (30.4, 41.2), (26, 43), (20.6, 44.4), (15, 45.8), (9.4, 47), (3.6, 47.3), (-2, 46), (-6.6, 43.6),
              (-11.4, 42), (-17, 40), (-22.6, 37), (-28.4, 33.6), (-32.6, 28.6), (-33.8, 22), (-33.2, 15), (-34.6, 7.6), (-36.6, -1), (-35, -9.6), (-29.8, -15.6), (-24.6, -20.6), (-20.6, -26.6), (-19, -33.4), (-15.8, -41.4), (-9, -47)])

def ring_distance(x, z, ring):
    """How far inside a closed line a place is; negative outside it."""
    x, z = np.asarray(x, float), np.asarray(z, float)
    best, odd = np.full(x.shape, 1e9), np.zeros(x.shape, bool)
    for (x0, z0), (x1, z1) in zip(ring, np.roll(ring, -1, 0)):
        t = np.clip(((x - x0) * (x1 - x0) + (z - z0) * (z1 - z0)) / ((x1 - x0) ** 2 + (z1 - z0) ** 2 + 1e-12), 0, 1)
        best = np.minimum(best, np.hypot(x - x0 - t * (x1 - x0), z - z0 - t * (z1 - z0)))
        cuts = (z0 > z) != (z1 > z)
        if abs(z1 - z0) > 1e-9:
            odd ^= cuts & (x < x0 + (z - z0) * (x1 - x0) / (z1 - z0))
    return np.where(odd, best, -best)

# ---- the firm ground: pads, ways and course ------------------------------------------------------------------------------------

def disc(x, z, c, r):
    return r - np.hypot(x - c[0], z - c[1])

def slope(x, z, a, b, half):
    """A straight ramp from a (x, z, height) to b: how far inside it, and its height."""
    long = np.hypot(b[0] - a[0], b[1] - a[1])
    t = np.clip(((x - a[0]) * (b[0] - a[0]) + (z - a[1]) * (b[1] - a[1])) / long ** 2, 0, 1)
    return half - np.hypot(x - a[0] - t * (b[0] - a[0]), z - a[1] - t * (b[1] - a[1])), a[2] + (b[2] - a[2]) * t

def way_ends(one, other):
    """From rim to rim."""
    ((x0, z0), r0, y0), ((x1, z1), r1, y1) = PADS[one], PADS[other]
    long = np.hypot(x1 - x0, z1 - z0)
    u, v = (x1 - x0) / long, (z1 - z0) / long
    return (x0 + u * r0, z0 + v * r0, y0), (x1 - u * r1, z1 - v * r1, y1)

# Ramps of the course. To the landing one also gets from the timing pad: that is the way back for whoever fell.
RAMPS = [((9., -3.2, 0.), (11.5, -4.2, 0.), 2.2), ((17., -7., 0.), (18., -7., .3), 2.2), ((32.09, -5.73, .3), (33.75, -3.8, 1.), 2.2), ((30.5, 22.3, .6), (34., 22.3, 2.), 1.9)]

def firm(x, z):
    """How far inside the pads, ways and course places a place is (negative outside), and their height, blended between them."""
    x, z = np.asarray(x, float), np.asarray(z, float)
    flats = [(disc(x, z, c, r), np.full(x.shape, y)) for c, r, y in PADS.values()]
    flats += [(in_rect(x, z, r[:4]), np.full(x.shape, r[4])) for r in (START, LANE)]
    flats += [(disc(x, z, SWEEPS[0], SWEEPS[1]), np.full(x.shape, SWEEPS[2]))]
    flats += [(in_rect(x, z, (LANDING[0], LANDING[1], 19.6, LANDING[3])), np.full(x.shape, LANDING[4]))]
    leads = [slope(x, z, *way_ends(*w), WIDE) for w in WAYS] + [slope(x, z, a, b, half) for a, b, half in RAMPS]
    leads += [(in_rect(x, z, (32.8, 41.2, 3.4, 6.)), 1. + .4 * np.clip((z - 4.94) / 1.06, 0, 1)), (in_rect(x, z, (33.4, 41.2, 18., 19.7)), 1.4 + .6 * np.clip((z - 18.) / 1.6, 0, 1))]
    inside, total, weight = np.full(x.shape, -1e9), np.zeros(x.shape), np.zeros(x.shape)
    for d, y in flats + leads:
        w = 1 / (np.maximum(-d, 0) ** 2 + 1e-7)
        inside, total, weight = np.maximum(inside, d), total + w * y, weight + w
    y = total / weight
    for d, level in flats:                                              # a flat place is flat to its edge
        y = np.where(d >= 0, level, y)
    return inside, y

# ---- the valley's own ground --------------------------------------------------------------------------------------------------

# Spot heights like on a map: x, z, height. First what lies inside the rim.
SPOTS = [(-11, 12, 1.7), (-5.6, 13, .8), (-5, 18, 1.), (6, 14, .9), (10, 17, .9), (12, 6, .4), (14, 2, .7), (21, 4, 1.1), (27, 2, .9), (29, 8, 1.7), (31.5, 12, 1.4), (31, 15.6, 1.1), (15, 10.6, .4), (10, -12, .1), (17, -18, .3), (25, -14, .5), (22, -24, .4), (34, -9.6, 1.), (43.4, 0, 1.4),
         (-15, -16, .5), (-10, -11, .1), (-25, -15, 1.4), (-31, -11, 2.), (-35, -4, 2.2), (-33, 9, 2.8), (-26, 11, 1.9), (-32, 27, 3.2), (-25, 34, 3.4), (-15, 37, 2.8), (-9.6, 34, 2.), (-8, 41, 3.), (-4.4, 42.6, 4.6), (12, 31, 1.4), (17, 32.6, 1.3), (20, 37, RAVINE), (15, 38, RAVINE), (25, 38, RAVINE), (21, 42, RAVINE + .1), (26, 32.6, 1.4), (31, 27.4, 1.3), (33, 30, 1.8),
         (18.4, -31, -.3), (-18, -31, -.2), (0, -47.4, -.8), (-13.6, -43, -.6), (13.6, -43, -.6), (42, 15, 1.5), (41, 21, 2.)]
# Then the hills round it: the valley opens in the south, where the village lies.
AROUND = [(-41, -3, 4.4), (-44, 9, 5.2), (-44, 20, 6.), (-39, 33, 7.2), (-28, 42, 7.6), (-16, 48, 8.6), (-5, 53, 11.), (6, 55, 12.), (18, 52, 12.6), (28, 49, 13.), (37, 45, 12.4), (44, 40, 10.4), (47, 32, 7.), (49, 24, 6.), (49, 15, 3.8), (51, 6, 1.), (50, -6, .4), (43, -14, .2), (34, -20, -.8), (28, -29, -1.8), (23, -40, -2.6),
          (13, -53, -2.6), (0, -56, -3.), (-13, -53, -2.4), (-23, -42, -1.2), (-27, -31, .4), (-32, -22, 1.6), (-40, -14, 3.2), (-60, -2, 9.), (-62, 26, 12.5), (-54, 48, 15.), (-32, 60, 16.), (-6, 68, 18.), (18, 68, 19.), (42, 62, 19.), (62, 46, 16.), (66, 24, 11.), (68, 2, 5.), (66, -22, -2.), (56, -2, .2), (64, -10, -1.), (73, -17, -3.2), (47.4, 29, 5.8), (47.4, 22, 5.), (48, -40, -5.), (28, -58, -6.5), (0, -70, -8.), (-30, -60, -5.), (-54, -38, 1.)]

# The brook: out of the hills in the north-east, over a fall beside the crag, past it, over a second fall into the pond, and out in the
# south-east. x, z, height of its water, half width.
SPRING = [(58, 72, 17.6, 1.4), (54, 62, 16., 1.4), (49.6, 53, 13.6, 1.5), (46.4, 46, 10.9, 1.5), (45.2, 42.6, 10.2, 1.5)]
BESIDE = [(44.4, 38.6, 4.7, 1.9), (44.6, 34, 4.5, 1.5), (44.2, 29, 4.2, 1.4), (43.7, 24.6, 3.9, 1.4), (43.4, 21, 3.7, 1.4)]
OUTFLOW = [(41.2, 9.4, .6, 1.4), (44.6, 7.6, .52, 1.5), (49, 4.4, .1, 1.6), (55, -1.6, -.8, 1.8), (62, -9, -2., 2.), (72, -16, -4., 2.2)]
FEED, BROOK, LEAVE = (curve(n) for n in (SPRING, BESIDE, OUTFLOW))
WATERS = ((FEED, .7), (BROOK, .6), (LEAVE, .5))
FALLS = [((45.2, 42.4, 10.2), (44.5, 39.6, 4.7), 1.35), ((43.4, 20.6, 3.7), (41., 16.7, .6), 1.1)]

DROP = .55                                                             # how water falls: this power of how far it is down is how far it is out

def rise(x, z):
    """The hills round the valley."""
    h = relief(x, z, AROUND, 5.) + 1.5 * rough(x, z, 19, 821) + .4 * rough(x, z, 5, 822, 2)
    return h + 9 * ridged(x, z, 48, 823) * smooth(52, 92, np.hypot(x, z - 4)) * smooth(-30, 20, z)

# ---- hills with ledges -----------------------------------------------------------------------------------------------------------

# Middle, half sizes, turned by, top, the bearing its grass slope looks at (degrees, 0 east, 90 north; None: ledges all round), how long
# that slope is, how lobed. The later ones stand on the earlier.
KNOLLS = [((-11.6, 11.4), (6.6, 4.8), 40, 2.4, 235, 5.6, 1.1), ((-10.2, 13.2), (3.6, 2.5), 25, 3.6, None, 0., .5),              # between hub, strikes and leaps
          ((6.2, 14.8), (3.2, 2.5), 60, 1.9, 262, 3.8, .5), ((6.8, 15.9), (1.5, 1.15), 20, 3., None, 0., .2),                    # beside the way to the timing pad
          ((20.2, 2.8), (7.6, 5.), 12, 1.6, 178, 5., 1.2), ((21.8, 3.6), (4.8, 3.2), 18, 2.8, 215, 3.4, .7), ((23.6, 4.6), (2.2, 1.7), 0, 4., None, 0., .3),   # over the arrow lane
          ((-15.6, -16.2), (6.2, 4.9), -30, 1.4, 100, 4.6, 1.), ((-14.6, -17.2), (4., 2.8), -40, 2.6, None, 0., .6), ((-13.2, -18.4), (1.9, 1.5), 0, 3.7, None, 0., .25),   # over the ring's west side
          ((18.6, -19.6), (5.6, 4.2), 35, 1.3, 95, 4., .9), ((17.2, -20.8), (2.9, 2.3), 30, 2.45, None, 0., .4),                 # over the ring's east side
          ((11.7, 32.9), (2.7, 2.2), 100, 2.45, 262, 3., .3), ((10.5, 34.1), (1.6, 1.35), 40, 3.6, None, 0., .15), ((7.9, 34.5), (2.1, 1.6), 0, 4.7, None, 0., .25),   # steps up under the hill top
          ((-15., 36.8), (3.9, 3.), 20, 3.9, 248, 4., .5), ((-15.4, 38.), (2.2, 1.6), 20, 5., None, 0., .25),                    # beside the slide
          ((-29.4, 10.8), (3., 2.3), 70, 3.1, 8, 3.4, .4)]
# The land north of the ring lies a step above it: a low ledge to leap down from. Bearings from, to.
TIERS = [(107, 168), (22, 73)]
STEEP = .34                                                            # how wide a ledge's front is

def knoll(x, z, k):
    """How far outside a hill's edge a place is, and how wide its front is there."""
    (cx, cz), (rx, rz), turn, top, looks, long, lobes = KNOLLS[k]
    c, s = np.cos(np.radians(turn)), np.sin(np.radians(turn))
    u, v = (x - cx) * c + (z - cz) * s, (z - cz) * c - (x - cx) * s
    far_, a = np.hypot(x - cx, z - cz) + 1e-9, np.arctan2(z - cz, x - cx)
    own = far_ / np.maximum(np.hypot(u / rx, v / rz), 1e-9)              # the ellipse's radius that way
    out = far_ - own - lobes * rough(np.cos(a) * 2.2 + k * 7.3, np.sin(a) * 2.2, 1.5, 831 + k, 2)
    if looks is None:
        return out, np.full(np.shape(x), STEEP)
    off = np.abs(np.mod(np.degrees(a) - looks + 180, 360) - 180)
    return out, STEEP + (long - STEEP) * smooth(100, 24, off)

def tier(x, z, k):
    first, last = TIERS[k]
    (cx, cz), r, _ = PADS["ring"]
    away, a = np.hypot(x - cx, z - cz), np.degrees(np.arctan2(z - cz, x - cx))
    return np.maximum(r + 1.35 + .45 * rough(x, z, 3.4, 829, 2) - away, np.maximum(first - a, a - last) * .26 + .4 * rough(x, z, 2., 828, 2))

def lift(h, out, wide, top, straight=False):
    """Ground raised to a height inside an edge, and falling away outside it."""
    t = np.clip(out / wide, 0, 1)
    fall = np.where(wide > 1, t, smooth(0, 1, t))
    return np.maximum(h, top + (np.minimum(h, top) - top) * fall)

# ---- the slide -------------------------------------------------------------------------------------------------------------------

LIP = 2.2                                                              # it begins this far below the hill top: nobody jumps back up
SLIDE = curve([(-2., 39.1, HILL_Y - LIP, 1.7), (-4.4, 38.5, 5.05, 1.75), (-7.6, 37., 4.3, 1.8), (-9.2, 34.2, 3.05, 1.85), (-8.5, 31.6, 1.95, 1.95), (-6.6, 29.6, 1.22, 2.1), (-5.4, 28.6, 1.2, 2.1)], .5)

def edge_field(x, z):
    """What the outlines of the raised ground are drawn from: name, how far outside it, the top, the width of its front."""
    s, q = on_bow(x, z)
    wob = .1 * rough(q, 0 * q, 1.7, 841, 2)
    out = []
    lip = lambda at, sign, by: sign * ((x - at[0]) * -.970 + (z - at[1]) * .2425) - by
    side = np.maximum(-3.4 - .25 * rough(s, 0 * s, 2.6, 842, 2) - q, q - 5.5)
    for k, at in enumerate(LEDGES[:3]):
        front = at + wob + .04 * rough(q, 0 * q, 1.1, 843 + k, 2) - s
        out.append((f"ledge{k}", np.maximum(np.maximum(front, side + .12 * k), s - 14), LANDING[4] + RISE * (k + 1), np.full(np.shape(x), .3)))
    crown = np.minimum(np.maximum(LEDGES[3] + wob - s, side + .4), np.hypot(x - 29.8, z - 36.4) - 3.4 - .25 * rough(x, z, 2., 846, 2))
    crown = np.minimum(crown, np.maximum(36.6 - z, 27.4 - x))              # and on to the rim
    crown = np.maximum(np.maximum(crown, lip(GAP[0], 1, .35)), LEDGES[3] + wob - s)
    out.append(("crown", crown, TOP, .4 + 0 * x))
    hill = np.hypot(x - HILL[0], z - HILL[1]) - 5.45 - .25 * rough(x, z, 2.2, 847, 2)
    tongue = np.maximum(np.abs(z - 40.9) - 2.7 - .2 * rough(x, z, 2., 848, 2), 3 - x)
    behind = np.maximum(41. - z, np.maximum(-2. - x, x - 13))
    hill = np.maximum(np.minimum(np.minimum(hill, tongue), behind), lip(GAP[1], -1, .35))
    out.append(("hill", hill, HILL_Y + (HILL_EDGE - HILL_Y) * np.clip((x - 8.2) / 1.4, 0, 1), .45 + 0 * x))
    return out

# ---- the ground ----------------------------------------------------------------------------------------------------------------------

def pond_bed(x, z):
    """How far inside the pond's basin a place is, and its bed. In the west it is a beach."""
    d = in_rect(x, z, (33.5 - .9, 41.7, 6., 18.))
    corner = np.hypot(np.maximum(33.5 - x, 0) + np.maximum(x - 40.8, 0), np.maximum(6.9 - z, 0) + np.maximum(z - 17.1, 0))
    d = np.where((corner > .9) & (np.maximum(33.5 - x, x - 40.8) > 0) & (np.maximum(6.9 - z, z - 17.1) > 0), .9 - corner, d)
    deep = .28 - .5 * smooth(.4, 2.6, d) + .06 * rough(x, z, 1.6, 851, 2)
    beach = 1.4 - .36 * (x - 31.)
    mouth = 1 - smooth(-.9, .3, np.maximum(8.6 + .35 * (x - 32.6) * 0 - z, z - 15.8))    # the beach is this wide
    return d, deep, beach, mouth

def height(x, z, parts=False, fronts=None):
    """The top of the ground. fronts: a list that gets every ledge: its name, how far outside its edge each place is, how wide its front."""
    x, z = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float))
    inside, y = firm(x, z)
    rim = ring_distance(x, z, RIM)
    wild = relief(x, z, SPOTS, 2.6) + (.22 * rough(x, z, 7, 811) + .07 * rough(x, z, 2.2, 812, 2)) * smooth(.4, 2., -inside)
    h = y + (wild - y) * smooth(.45, 4.2, -inside)
    away = smooth(.15, 1.1, -inside)                                   # nothing below reaches into the firm ground
    for k in range(len(TIERS)):
        if fronts is not None:
            fronts.append((f"tier{k}", np.where(inside > -.4, 9., tier(x, z, k)), np.full(x.shape, STEEP), .12))
        ledge = np.maximum(h, .12 + .05 * rough(x, z, 2.4, 827, 2))
        h = h + (h + (ledge - h) * smooth(STEEP, 0, tier(x, z, k)) * smooth(9., 5., np.hypot(x, z + 31) - 14) - h) * np.where(inside > 0, 0, away)
    for k in range(len(KNOLLS)):
        out, wide = knoll(x, z, k)
        if fronts is not None:
            fronts.append((f"knoll{k}", np.where(inside > -.4, 9., out), wide, KNOLLS[k][3]))
        h = h + (lift(h, out, wide, KNOLLS[k][3] + .05 * rough(x, z, 2.4, 832, 2)) - h) * np.where(inside > 0, 0, away)
    # The slide: a hollow in the hill's flank, its outer bank a little higher.
    d, level = trail(x, z, [SLIDE])
    outer = smooth(6.4, 7.4, np.hypot(x - HILL[0] - .6, z - HILL[1] + 1.4) + 1.2 * smooth(35, 31, z))
    bank = level + .5 * smooth(.35, -.5, d) * outer
    h = np.where(d > -2.6, h + (bank - h) * np.maximum(smooth(-2.6, -.5, d) * (h < bank), smooth(-.5, .1, d)) * smooth(-.02, -.5, inside), h)
    for name, out, top, wide in edge_field(x, z):
        front = wide + .1 * np.maximum(top - h, 0)
        if fronts is not None:
            fronts.append((name, out, front, top))
        h = lift(h, out, front, top)
    # Where the slide leaves the hill top it is cut into it.
    cut = smooth(-.1, .25, d) * smooth(5.06, 5.3, np.hypot(x - HILL[0], z - HILL[1])) * (z < 41)
    h = h + (np.minimum(h, level) - h) * cut
    # The pond.
    d_pond, deep, beach, mouth = pond_bed(x, z)
    wall = np.where(d_pond > 0, deep + (h - deep) * (1 - smooth(0, .2, d_pond)), h)
    sandy = np.minimum(h, np.maximum(beach, deep))
    west = mouth * smooth(36.5, 35, x) * smooth(30.9, 31.3, x)
    h = np.where((d_pond > -2.6) & (inside < .02), wall + (sandy - wall) * west, h)
    # Beyond the rim: hills.
    beyond = -rim
    over = rise(x, z)
    edge = np.clip(over - h, 0, 9)
    t = smooth(.25, 1.4 + .16 * edge + 1.6 * smooth(-1, -3.5, over - h), beyond + .25 * rough(x, z, 2.4, 861, 2) * smooth(.3, 1, beyond))
    wild = h + (over - h) * t
    # It climbs in beds of rock where it is steep.
    b = wild / 2.1 + .5 * rough(x, z, 9, 862, 2)
    wild = wild + ((np.floor(b) + smooth(.3, .95, b - np.floor(b)) - b) * 2.1) * .7 * smooth(.6, 2, beyond) * smooth(9, 5, beyond) * smooth(1.6, 4, edge)
    h = np.where(beyond > .2, wild, h)
    for line, down in WATERS:
        w, level = trail(x, z, [line])
        bed = level - down * smooth(-.35, 1., w)
        near = smooth(-3.4, -.3, w) * smooth(0, .4, beyond)
        h = np.where(near > 0, h + (np.minimum(h, bed + .75 * np.maximum(-w - .1, 0)) - h) * near, h)
        h = np.where((near > 0) & (w > -.9), np.maximum(h, bed - .1 + .5 * smooth(-.2, -.8, w)), h)
    for (x0, z0, y0), (x1, z1, y1), half in FALLS:                     # the falls have cut themselves a chute; build.py lets the water drop the same way
        long = np.hypot(x1 - x0, z1 - z0)
        s = np.clip(((x - x0) * (x1 - x0) + (z - z0) * (z1 - z0)) / long ** 2, 0, 1)
        off = half + .1 - np.hypot(x - x0 - s * (x1 - x0), z - z0 - s * (z1 - z0))
        h = np.where((off > -1.) & (inside < -.05), h + (np.minimum(h, y0 + (y1 - y0) * s ** (1 / DROP) - .3) - h) * smooth(-.7, .1, off), h)
    h = np.where(inside > -.001, y, h)
    return (h, inside, y, rim) if parts else h

def far_height(x, z):
    """The country beyond: green hills that climb to the north, open in the south."""
    r = np.hypot(x, z - 10)
    hills = 16 + 46 * ridged(x + 40, z, 150, 871, 4) + 10 * rough(x, z, 52, 872)
    peaks = 40 + 120 * ridged(x - 60, z + 30, 260, 873, 4) ** 1.3
    h = hills + (peaks - hills) * smooth(190, 380, r)
    return h * smooth(-90, 60, z + .1 * np.abs(x)) - 14 * smooth(0, -110, z)
