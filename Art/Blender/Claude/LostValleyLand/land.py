"""The shape of the Lost Valley as one height field (docs/DECISIONS.md D51, docs/design/levels/lost-valley.md).

Drawn toward docs/splashart/04-the-lost.png and 05-first-tangle.png: pear terraces round a deep middle, houses and wheels on the banks,
a broken aqueduct across it, and a hill with a ring tower behind. Coordinates are Unity's own (x east, y up, z north, metres).

You come in high in the south (0, -22) and see the whole valley. The pear road winds down to the bell bank (0, 34), where the
aqueduct breaks off. A loop runs round the deep and can be walked either way: west and down to the mill (-46, 65), under the great
arch to the market (24, 103), up to the washing terraces (49, 66), and back to the bell. Every home at rest puts four of the twelve
arches back (x 0, z 45 to 153). They lead to the north bank, and from there the road climbs to the ring tower's court (4, 204).

The camera looks north and 29 degrees down from 18 m south of the players and 11 m above them: nothing may stand higher than its line.
"""
import numpy as np
from landkit import *

PEAR, BELL, MILL, MARKET, WASH, NORTH_BANK, TOWER, OUT, SHOAL = 17., 12., 5., 0., 14., 12.1, 19., 21., -5.1
FLOOR, RIVER, BED = -11., -9.4, -5.9                                              # the deep's ground and the water in it
ARCHES = dict(x=0., wide=2.4, y=BELL)                                   # the aqueduct's channel is the way over it
# Where its piers stand. The great arch over the market road is wide enough for the camera, which flies 18 m south of the players.
PIERS = [45., 53., 61., 69., 77., 108., 115.5, 123., 130.5, 138., 143., 148., 153.]
MIDDLE, RADIUS = (4., 204.), 17.5                                      # the Hounds' court

# x, z, height, half width: middle lines of the ways.
ENTRY = [(0, -24, PEAR, 3.2), (-1, -16, PEAR, 3.4), (-7, -8, 16.6, 3.2), (-13, 0, 15.8, 3.1), (-12, 9, 14.8, 3.1), (-5, 16, 13.6, 3.2), (0, 24, BELL + .4, 3.6), (0, 30, BELL, 4)]
TO_MILL = [(-9, 35, BELL, 3.4), (-19, 37, 10.8, 3.1), (-29, 41, 9., 3.1), (-37, 48, 7., 3.2), (-43, 56, 5.4, 3.6)]
UNDER = [(-46, 74, MILL, 3.6), (-44, 84, 3.4, 3.2), (-37, 94, 1.2, 3.1), (-26, 100, -.8, 3.1), (-13, 103, -1.9, 3.3), (0, 103.5, -2., 3.5), (12, 103, -.6, 3.6)]
TO_WASH = [(35, 103, MARKET, 3.6), (46, 103, 1.8, 3.2), (57, 100, 4.6, 3.1), (65, 92, 7.8, 3.2), (66, 83, 11., 3.2), (61, 77.5, 13.4, 3.3), (54, 72, WASH, 3.6)]
BACK = [(44, 58, WASH, 3.5), (36, 50, 14.4, 3.2), (27, 44, 13.8, 3.1), (17, 39, 12.6, 3.2), (8, 35, BELL, 3.5)]
HILL = [(0, 153, NORTH_BANK, 3.2), (0, 160, NORTH_BANK, 4), (-8, 167, 13.6, 3.3), (-15, 174, 15.2, 3.2), (-13, 183, 17., 3.2), (-5, 189, 18.4, 3.5), (2, 194, TOWER, 4)]
ONWARD = [(8, 220, TOWER, 3.2), (11, 226, 19.6, 3), (9, 234, 20.6, 3), (6, 242, OUT, 3)]
LANDING = [(-55, 44, SHOAL - .35, 2.2), (-49, 44, SHOAL - .35, 2.2)]     # the shoal's edge along the wheel, as low as its boards: one walks onto it
LINES = [curve(n) for n in (ENTRY, TO_MILL, UNDER, TO_WASH, BACK, HILL, ONWARD, LANDING)]
# Rooms: middle, radius, height. Wide, so that two players have air around them (D62).
LEVELS = [((-.6, -20.), 6.5, PEAR), ((0., 34.), 11.5, BELL), ((-46., 65.), 12.5, MILL), ((-51., 39.6), 4.6, SHOAL), ((23., 103.), 13., MARKET), ((49., 66.), 12.5, WASH), ((0., 160.), 8.5, NORTH_BANK), (MIDDLE, RADIUS, TOWER), ((6., 243.), 5., OUT)]
# The river comes out of the north-west, under the arches, and leaves over a fall in the south-east. x, z, height of its water, half width.
COURSE = [(-96, 150, -4, 6), (-70, 138, -7, 6), (-46, 126, RIVER, 7), (-22, 124, RIVER, 8), (4, 128, RIVER, 9), (26, 130, RIVER, 9), (50, 122, RIVER, 8), (74, 112, -9.8, 7), (110, 104, -10.4, 7)]
# The mill race comes down from the western hills along the bank and runs over a flume onto the great wheel. Below it the brook goes
# through a culvert under the mill road and into the mere in the deep, which drains under the market road.
STREAM = [(-104, 118, 16, 1.8), (-90, 108, 13, 1.8), (-79, 96, 10, 1.8), (-72, 82, 8.2, 1.8), (-69.5, 68, 7.4, 1.8), (-69, 56, 6.9, 1.8), (-67.5, 49.5, 6.7, 1.6), (-65, 47.6, 6.6, 1.4)]
BROOK = [(-60, 47.6, BED, 2.2), (-50, 48, BED, 2.2), (-44, 46.6, BED - .1, 2.1), (-41, 45, BED - .2, 2.)]
OUTFALL = [(-33.6, 50.6, -7.4, 2.2), (-30, 56, -8.4, 2.4), (-27, 62, RIVER, 3.)]
WHEEL = dict(at=(-53., .4, 47.6), reach=6.)                            # its hub, and how far its paddles reach; it turns round z
PIT = (-60.4, -45.6, 46.35, 49.)                                        # nothing stands in its way
MERE = [(-24, 66, RIVER, 5), (-17, 74, RIVER, 8), (-4, 82, RIVER, 9.5), (10, 80, RIVER, 9), (20, 72, RIVER, 6)]
FLOW, RACE, STILL, UNDERMILL, LAST = (curve(n) for n in (COURSE, STREAM, MERE, BROOK, OUTFALL))
WATERS = ((FLOW, 1.7), (STILL, 1.5), (RACE, 1.), (UNDERMILL, .8), (LAST, .9))

# How high the country lies, away from the ways: spot heights like on a map.
SPOTS = [(0, -40, 19), (-40, -20, 20), (40, -20, 20), (-34, 14, 14), (34, 10, 17), (0, 12, 14), (-51, 33, -4), (-52, 25, -.5), (-53, 16, 3.5), (-60, 35, 0), (-42, 32, 0), (-63, 25, 7), (-39, 22, 7), (-76, 34, 15), (76, 30, 24), (-20, 54, -4), (20, 56, -5), (0, 58, -8), (0, 78, FLOOR), (-22, 84, -8), (30, 84, -4), (0, 124, FLOOR),
         (-34, 118, FLOOR), (40, 122, FLOOR), (-74, 60, 12), (-74, 112, 10), (-84, 128, 4), (80, 64, 25), (84, 92, 19), (62, 112, 1), (84, 122, -2), (-34, 150, 9), (34, 150, 8), (-60, 170, 22), (60, 170, 20), (-22, 196, 21), (34, 196, 21),
         (-50, 214, 30), (62, 214, 30), (0, 236, 21), (-34, 244, 32), (44, 244, 32)]

def on_land(x, z):
    """How far inside the walkable land a place is (negative outside), and that land's height."""
    x, z = np.asarray(x, float), np.asarray(z, float)
    inside, y = trail(x, z, LINES)
    for (cx, cz), r, level in LEVELS:
        d = r + (.5 if (cx, cz) == MIDDLE or level == SHOAL else 1.9) * rough(x, z, 9, 411, 2) - np.hypot(x - cx, z - cz)
        inside, y = np.maximum(inside, d), y + (level - y) * smooth(-2.3, -.15, d)
    return inside, y

JETTY = (-55.2, -50.8, 49.1, 55.4)                                     # boards at the mill's height, out over the wheel's top
def on_boards(x, z):
    """How far inside the mill's jetty."""
    return in_rect(np.asarray(x, float), np.asarray(z, float), JETTY)

def on_arches(x, z):
    """How far inside the aqueduct's channel, all of it standing."""
    return np.minimum(ARCHES["wide"] - np.abs(np.asarray(x, float) - ARCHES["x"]), np.minimum(np.asarray(z, float) - PIERS[0] + 2, PIERS[-1] + 2 - z))

STEP, X0, X1, Z0, Z1 = .5, -110, 114, -52, 262
_x, _z = np.meshgrid(np.arange(X0, X1, STEP), np.arange(Z0, Z1, STEP))
def _caps():
    """How high the ground may stand at a place before it hides the way behind it from the camera."""
    inside, y = on_land(_x, _z)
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

TERRACE = 2.3
def beds(h, x, z):
    """Counts the orchard's terraces: a wall stands where this passes a whole number."""
    return h / TERRACE + .3 * rough(x, z, 24, 421, 2)

def terraces(h, x, z, tall, much):
    """The same slope as steps with walls between them: orchard terraces."""
    q = beds(h, x, z)
    return h + (np.floor(q) + smooth(.8, .97, q - np.floor(q)) - q) * tall * much

def orchard(x, z):
    """Where people laid terraces: the banks, not the rock of the deep nor the far hills."""
    return smooth(-.35, .1, rough(x, z, 40, 431, 2) + .35) * smooth(262, 236, z)

def rise(x, z):
    """The slopes before anybody laid terraces on them."""
    return relief(x, z, SPOTS, 9.) + 1.7 * rough(x, z, 21, 441) + .5 * rough(x, z, 6, 442, 2)

def wild_at(x, z):
    """The ground as it would be without anybody's way over it."""
    h = rise(x, z)
    bank = smooth(-1., 4., h)                                          # rock below, meadows above
    h = h + (terraces(h, x, z, TERRACE, 1.) - h) * bank * orchard(x, z)
    q = h / 2.9 + .5 * rough(x, z, 13, 443, 2)
    h = h + ((np.floor(q) + smooth(.35, .95, q - np.floor(q)) - q) * 2.9) * .85 * (1 - bank) * smooth(FLOOR + 1, FLOOR + 4, h)
    # Hills shut the valley in.
    side = np.abs(x) + 17 * rough(x, z, 70, 445, 2) - 9 * smooth(150, 215, z)
    h = h + (18 * smooth(62, 116, side) + 11 * ridged(x, z, 60, 444) * smooth(54, 98, side)) * (1 - .75 * smooth(24, 8, np.abs(z - np.interp(x, FLOW[:, 0], FLOW[:, 1]))))
    for line, deep in WATERS:
        w, level = trail(x, z, [line])
        bed = level - deep * smooth(-.4, 2.4, w)
        h = h + (np.minimum(h, bed + .5 * np.maximum(-w, 0)) - h) * smooth(-7, -.5, w)
    return h

def height(x, z):
    """The top of the ground."""
    x, z = np.atleast_1d(np.asarray(x, float)), np.atleast_1d(np.asarray(z, float))
    inside, y = on_land(x, z)
    away = -inside + (.8 * rough(x, z, 5, 451) + .3 * rough(x, z, 1.6, 452, 2)) * smooth(.4, 2, -inside)
    t = smooth(.3, 2.6, away)
    wild = wild_at(x, z)
    h = y + (wild - y) * t
    # Where the bank breaks off it breaks in beds: ledges with steep fronts, not a curtain.
    q = h / 1.9 + .55 * rough(x, z, 8, 454, 2)
    h = h + (np.floor(q) + smooth(.45, .95, q - np.floor(q)) - q) * 1.9 * .9 * smooth(.35, 1.3, -inside) * smooth(1.5, 4, np.abs(y - wild)) * smooth(9, 4, -inside)
    h = h + .12 * smooth(-.1, .7, -inside) * (1 - t) + .05 * rough(x, z, 1.1, 453, 2) * smooth(.1, .8, -inside)
    pit = smooth(0, .3, in_rect(x, z, PIT))
    h = h + (np.minimum(h, -7.1 + .25 * rough(x, z, 3, 455, 2)) - h) * pit
    return np.where(inside > -.02, y, np.minimum(h, cap_at(x, z)))
