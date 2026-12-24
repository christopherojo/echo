"""What people built in the wood behind the gate: the gate itself, the rooms in the great cedar, the lift, the walks between the trees,
the log chute, both landings at the pond. Read by upper.py once woodkit knows the land; not a script of its own.
"""
import numpy as np
from woodkit import *
import scenekit
import land
from land import YARD_Y, HIGH, SHORE, RING_Y, GATE_Y, LIFT, POND, RING_TRUNK, DECK_DISCS, DECKS

up = lambda y: V((0, y, 0))
PLACES = {}   # x, z of places on the ground
PIECES = []   # what stands here from the settlement's kit
kit = lambda module, x, z, yaw=0., y=None: PIECES.append(dict(module=module, x=x, y=round(path_y(x, z), 3) if y is None else y, z=z, yaw=yaw, scale=1.))

def stack(x, z, yaw, rows=3, wide=4, r=.2, long=1.):
    """Logs in a heap, cut ends showing."""
    y, step = path_y(x, z), r * 2.05
    put = frame((x, y, z), yaw)
    u = put((1, 0, 0)) - put((0, 0, 0))
    for row in range(rows):
        for k in range(wide - row):
            a = put((0, r + row * step * .84, (k - (wide - 1 - row) / 2) * step))
            tube(works, a - u * long * .5, a + u * long * .5, r, r, LOGWOOD * random.uniform(.9, 1.1), n=9, bevel=.02, ao=.05)
            for e in (-1, 1):
                tube(works, a + u * e * long * .5, a + u * e * (long * .5 + .012), r * .83, r * .83, HEART[2] * random.uniform(.9, 1.05), n=9, bevel=0, ao=0)
                tube(works, a + u * e * (long * .5 + .01), a + u * e * (long * .5 + .02), r * .4, r * .4, HEART[1], n=8, bevel=0, ao=0)
    for e in (-.32, .32):
        # Two ropes round the heap.
        w = wide * step / 2
        line = [put((e * long, .04, -w)), put((e * long, r * 1.4, -w - .03)), put((e * long, rows * step * .84 + r * .35, -(wide - rows) * step / 2 - .1)),
                put((e * long, rows * step * .84 + r * .35, (wide - rows) * step / 2 + .1)), put((e * long, r * 1.4, w + .03)), put((e * long, .04, w))]
        for a, b in zip(line, line[1:]):
            tube(works, a, b, .035, .035, ROPE, n=6, bevel=0, ao=0)
    block(x, y + rows * step * .42, z, long, rows * step * .9, wide * step, yaw)
def bench(x, z, yaw):
    """A saw bench with the log it was left in."""
    y = path_y(x, z)
    put = frame((x, y, z), yaw)
    for sx in (-.7, .7):
        for s in (-1, 1):
            girder(works, put((sx, 0, -s * .42)), put((sx, 1.05, s * .34)), .1, .1, RAIL_WOOD[0])
    tube(works, put((-1.25, .86, 0)), put((1.25, .86, 0)), .24, .22, LOGWOOD, n=9, bevel=.02, ao=.05)
    for e in (-1, 1):
        tube(works, put((e * 1.25, .86, 0)), put((e * 1.265, .86, 0)), .19, .18, HEART[2], n=9, bevel=0, ao=0)
    block(x, y + .55, z, 2.5, 1.1, .8, yaw)
def lamp(x, z, toward, y=None):
    lamp_post(x, path_y(x, z) if y is None else y, z, toward)
def mill_wheel(module, at, r, wide, spokes=8, tint=TIMBER):
    """A wheel that turns round z, its brass hub at at."""
    at = V(at)
    rim = [(cos(2 * pi * k / 20), sin(2 * pi * k / 20)) for k in range(20)]
    for (ax, ay), (bx, by) in zip(rim, rim[1:] + rim[:1]):
        hull(module, [at + V((x * q, y * q, s * wide / 2)) for x, y in ((ax, ay), (bx, by)) for q in (r - .16, r) for s in (-1, 1)], random.choice(tint), bevel=.015, ao=.05)
    for k in range(spokes):
        a = pi * k / spokes * 2
        girder(module, at + V((cos(a) * .12, sin(a) * .12, 0)), at + V((cos(a) * (r - .1), sin(a) * (r - .1), 0)), .13, wide * .55, tint[k % 3])
    tube(module, at - V((0, 0, wide * .8)), at + V((0, 0, wide * .8)), .2, .2, BRASS, n=10, bevel=.02, ao=0)

# ---- the gate: a bar with brass bands, that only the woodcutter's axe goes through ------------------------------------------------------
GX, GZ = 3.05, 62.6
for s in (-1, 1):
    box(works, (GX + s * 2.05, 5.3, GZ), (.44, 3.9, .44), tint=RAIL_WOOD[1], bevel=.035)
    for y in (4.05, 6.25):
        box(works, (GX + s * 2.05, y, GZ), (.52, .16, .52), tint=BRASS)
    tube(works, (GX + s * 2.05, 7.2, GZ), (GX + s * 2.05, 7.45, GZ), .3, .1, BRASS, n=8, bevel=.02, ao=0)
    lantern((GX + s * 2.05, 6.15, GZ - .47))
    box(works, (GX + s * 2.05, 6.2, GZ - .34), (.08, .08, .4), tint=IRON)
    # What the bar lies in.
    box(works, (GX + s * 2.05, 5.0, GZ - .3), (.16, .5, .18), tint=IRON)
box(works, (GX, 6.9, GZ), (4.9, .42, .5), tint=RAIL_WOOD[0], bevel=.035)
box(works, (GX, 7.25, GZ), (3.9, .2, .62), tint=PLANK[0], bevel=.03)
door = piece("Door")
for k in range(4):
    box(door, (.23 + k * .457, 1.475, 0), (.44, 2.95, .14), tint=random.choice(PLANK) * (1 if k % 2 else .88))
for y in (.5, 2.4):
    box(door, (.92, y, -.11), (1.8, .24, .1), tint=RAIL_WOOD[1])
    box(door, (.3, y, -.17), (.6, .12, .05), tint=BRASS)
girder(door, (.2, .55, -.11), (1.66, 2.35, -.11), .1, .2, RAIL_WOOD[2])
bar = piece("Bar")
tube(bar, (0, 0, 0), (2.1, 0, 0), .19, .18, LOGWOOD, n=9, bevel=.02, ao=.08)
for x in (.4, 1.0, 1.6):
    tube(bar, (x - .07, 0, 0), (x + .07, 0, 0), .215, .215, BRASS, n=9, bevel=.012, ao=0)
for k in range(5):
    # Where it will break it is splintered already: somebody has been at it with an axe before.
    a = 2 * pi * k / 5
    hull(bar, [V((2.0, cos(a) * .13 + y, sin(a) * .13 + z)) for y in (-.05, .05) for z in (-.05, .05)] + [V((2.1 + random.uniform(.02, .16), cos(a) * .1, sin(a) * .1))], HEART[k % 3], bevel=0)
POINTS.update(hingeWest=(GX - 1.84, GATE_Y - .02, GZ), hingeEast=(GX + 1.84, GATE_Y - .02, GZ), barWest=(GX - 2.1, 5.02, GZ - .3), barEast=(GX + 2.1, 5.02, GZ - .3))
PLACES["gate"] = (GX, GZ)

# ---- the greatest cedar: a room in it, two ways through the bark ------------------------------------------------------------------------
FLOOR = 3.93
IN_WEST, IN_SOUTH = math.atan2(1.4, -6.7), -pi / 2
def girth(a, y):
    rise = max(0, y - 3.4)
    toes = max(0, cos(4.5 * a + .35)) ** 1.5 * 3.4 * math.exp(-rise / 2.6)
    return 7.6 + 1.5 * math.exp(-rise / 3.5) + toes + .5 * noise.noise(V((cos(a) * 1.4, y * .05, sin(a) * 1.4))) + .3 * sin(a * 26 + 2 * noise.noise(V((cos(a) * 3, y * .12, sin(a) * 3))))
def door_at(a, y, r):
    """Whether the bark is open here: a pointed arch toward the gate, and one to the west."""
    for way, wide, tall in ((IN_SOUTH, 2.0, 4.3), (IN_WEST, 1.95, 3.9)):
        off = abs((a - way + pi) % (2 * pi) - pi)
        if off < 1:
            t = (y - FLOOR) / tall
            if t < 1 and sin(off) * r < wide * min(1, 1.6 * (1 - max(0, t)) ** .55):
                return True
    return False
def skin(module, radius, levels, angles, paint, inward=False, holes=True, depth=None):
    n, points, faces, colors = len(angles), [], [], []
    for y in levels:
        for a in angles:
            r = radius(a, y)
            points.append(V((HALL.x + cos(a) * r, y, HALL.z + sin(a) * r)))
    for s in range(len(levels) - 1):
        for k in range(n - 1):
            a, y = (angles[k] + angles[k + 1]) / 2, (levels[s] + levels[s + 1]) / 2
            if holes and door_at(a, y, radius(a, y)):
                continue
            f = [s * n + k, (s + 1) * n + k, (s + 1) * n + k + 1, s * n + k + 1]
            faces.append(f[::-1] if inward else f)
            colors.append(paint(a, y, points[f[0]]))
    module.add(points, faces, colors)
def bark(a, y, p):
    groove = .5 + .5 * sin(a * 26)
    tint = BARK_RED["bark"].lerp(BARK_RED["oak"], groove) * random.uniform(.9, 1.08)
    return tint.lerp(scenekit.MOSS_LIT, max(0, min(.8, (7 - y) * .16 + noise.noise(p * .4))) * (.4 + .6 * groove))
ROUND = list(np.linspace(-pi, pi, 151))
RISES = [1.5, 2.6, 3.4, 3.9, 4.4, 4.9, 5.4, 5.9, 6.4, 6.8, 7.2, 7.6, 8., 8.4, 9, 10.5, 13, 17, 22, 30]
skin(shell, girth, RISES, ROUND, bark)
# Inside: the wood's own grain, in long strips.
room = lambda a, y: 5.45 + .16 * sin(a * 17 + noise.noise(V((cos(a) * 2, y * .2, sin(a) * 2))) * 3) + .3 * noise.noise(V((cos(a) * 2.2, y * .3, sin(a) * 2.2))) - .02 * (y - 4) ** 2
grain = lambda a, y, p: (HEART[1] * .62).lerp(HEART[0] * .92, .5 + .5 * sin(a * 17)) * (.94 + .06 * sin(y * 3 + noise.noise(p) * 4)) * (1 + .1 * noise.noise(V((a * 9, y * .25, 0))))
# Where it is cut open for the eye: from the west door round by the gate to the east.
EAST_CUT, WEST_CUT = -.12, 2.62
NORTHERN = list(np.linspace(EAST_CUT, WEST_CUT, 70))
SOUTHERN = list(np.linspace(WEST_CUT, 2 * pi + EAST_CUT, 86))
TALL = [3.6, 4.4, 5.2, 6., 6.7, 7.2, 7.7, 8.2, 8.9]
skin(hall, room, TALL, NORTHERN, grain, inward=True)
skin(shell, room, [4.6] + TALL[2:], SOUTHERN, grain, inward=True)
def rim(module, angles, y, tuck):
    """The wood between the room and the bark where it is cut open for the eye: rings, from pale to red."""
    steps = 7
    points = [V((HALL.x + cos(a) * r, y + .02 * sin(a * 9 + t * 7), HALL.z + sin(a) * r)) for a in angles for t in range(steps + 1) for r in (room(a, y) + (girth(a, y) - tuck - room(a, y)) * t / steps,)]
    faces, colors = [], []
    for k in range(len(angles) - 1):
        if door_at((angles[k] + angles[k + 1]) / 2, y, 6.5):
            continue
        for t in range(steps):
            i = k * (steps + 1) + t
            f = [i, i + 1, i + steps + 2, i + steps + 1]
            if (points[f[1]] - points[f[0]]).cross(points[f[2]] - points[f[0]]).y < 0:
                f = f[::-1]
            faces.append(f)
            colors.append((HEART[2].lerp(BARK_RED["oak"], (t / steps) ** 2)) * (1 if t % 2 else .86) * random.uniform(.96, 1.04))
    module.add(points, faces, colors)
rim(hall, NORTHERN, 8.9, .2)
rim(hall, SOUTHERN, 4.6, .25)
skin(hall, room, [3.6, 4.1, 4.6], SOUTHERN, grain, inward=True)
for a, way in ((EAST_CUT, -1), (WEST_CUT, 1)):
    # The two upright cuts, the same rings standing.
    o, s = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a))) * way
    levels, across = [3.3, 4.6, 5.6, 6.6, 7.8, 8.9], 7
    points = [V((HALL.x, y, HALL.z)) + o * (room(a, y) + (girth(a, y) - .2 - room(a, y)) * t / across) for y in levels for t in range(across + 1)]
    faces, colors = [], []
    for k in range(len(levels) - 1):
        for t in range(across):
            i = k * (across + 1) + t
            f = [i, i + 1, i + across + 2, i + across + 1]
            faces.append(f if (points[f[1]] - points[f[0]]).cross(points[f[2]] - points[f[0]]).dot(s) > 0 else f[::-1])
            colors.append(HEART[2].lerp(BARK_RED["oak"], (t / across) ** 2) * (.92 if t % 2 else .8) * random.uniform(.96, 1.04))
    hall.add(points, faces, colors)
skin(hall, lambda a, y: girth(a, y) - .25, [1.5, 2.6, 3.6, 4.1, 4.6], SOUTHERN, bark)
skin(hall, lambda a, y: girth(a, y) - .2, [y for y in RISES if y < 8.9] + [8.9], NORTHERN, bark)
def jamb(way, wide, tall, y0):
    """The way through the bark, framed by two roots that grew together over it."""
    out, side = V((cos(way), 0, sin(way))), V((-sin(way), 0, cos(way)))
    centre = V((HALL.x, 0, HALL.z))
    for r, thick, module in ((girth(way, 5) + .1, .55, shell), (5.5, .34, shell)):
        path = []
        for t in np.linspace(-1, 1, 13):
            h = tall * (1 - abs(t) ** 2.4)
            path.append(centre + out * r + side * (wide * (1 if abs(t) > .7 else abs(t) / .7) * (1 if t > 0 else -1) * 1.04) + up(y0 - .5 + (h + .5) * min(1, 1.12)))
        tendril(module, path, thick, thick, BARK_RED["wood"], n=12, moss=.4 if r > 6 else .05)
    for s in (-1, 1):
        # And the wall of it, seen when the bark is left out.
        for h, module in ((.62, hall), (tall * .8, shell)):
            a, b = centre + out * 5.3 + side * s * wide * 1.02, centre + out * (girth(way, 4) - .3) + side * s * wide * 1.02
            points = [a + up(y0 - .3), b + up(y0 - .3), b + up(y0 + h), a + up(y0 + h)]
            face = [0, 1, 2, 3] if (points[1] - points[0]).cross(points[2] - points[0]).dot(side * -s) > 0 else [3, 2, 1, 0]
            module.add(points, [face], [HEART[0] * .7])
jamb(IN_SOUTH, 2.0, 4.3, FLOOR)
jamb(IN_WEST, 1.95, 3.9, FLOOR)
# Its floor is the tree itself, planed: a ring for every few years.
r = 0.
while r < 4.95:
    w = random.uniform(.14, .34)
    tint, n = random.choice(HEART) * random.uniform(.78, .98), max(10, int(16 + r * 8))
    points = [V((3.1 + cos(2 * pi * k / n) * q, FLOOR + .004, 73.4 + sin(2 * pi * k / n) * q)) for q in (r, min(r + w, 4.98)) for k in range(n)]
    faces = [[k, n + k, n + (k + 1) % n, (k + 1) % n] for k in range(n)]
    faces = [f[::-1] if (points[f[1]] - points[f[0]]).cross(points[f[2]] - points[f[0]]).y < 0 else f for f in ([f for f in faces] if r else [[0, n + k, n + (k + 1) % n] for k in range(n)])]
    hall.add(points, faces, [tint * random.uniform(.97, 1.03) for _ in faces])
    r += w + .012
for a in (.35, .95, 1.5707, 2.2):
    # Shelves with what the hall keeps, and a face of memory between two lanterns: the wood remembers whoever lived here.
    q = V((HALL.x + cos(a) * 5.05, 0, HALL.z + sin(a) * 5.05))
    yaw = degrees(math.atan2(-cos(a), -sin(a)))
    put = frame((q.x, FLOOR, q.z), yaw)
    if abs(a - 1.5707) < .01:
        for s in (-1, 1):
            tube(hall, put((s * .95, 0, 0)), put((s * .95, 2.9, 0)), .13, .1, RAIL_WOOD[1], n=8, bevel=.02)
            girder(hall, put((s * .95, 2.75, 0)), put((s * .95, 2.75, .55)), .08, .08, IRON)
            lantern(put((s * .95, 2.72, .5)))
        lump(hall, put((0, 1.35, -.15)), 1.02, STONES[1], squash=1.25, n=14, bevel=.06, moss=.3)
        points = [put((cos(t) * .5, 1.55 + sin(t) * .72 - (.1 if sin(t) < -.7 else 0), .92 + .02 * cos(3 * t))) for t in np.linspace(0, 2 * pi, 15)[:-1]]
        face = list(range(14))
        if (points[1] - points[0]).cross(points[5] - points[0]).dot(put((0, 0, 1)) - put((0, 0, 0))) < 0:
            face = face[::-1]
        ringlight.add(points, [face], [lin("c79bff")])
        block(q.x, FLOOR + 1., q.z, 2.2, 2., 1.2, yaw)
        continue
    for y in (.5, 1.25, 2.):
        girder(hall, put((-.9, y, .1)), put((.9, y, .1)), .42, .07, random.choice(PLANK))
        for _ in range(4):
            x, s = random.uniform(-.75, .75), random.uniform(.09, .15)
            tube(hall, put((x, y + .035, .1)), put((x, y + .035 + s * 2, .1)), s, s * .7, random.choice((BRASS, STONES[0], lin("7a8fa8"), lin("a5583e"))), n=8, bevel=.01, ao=0)
    for s in (-.9, .9):
        girder(hall, put((s, 0, .1)), put((s, 2.4, .1)), .1, .42, RAIL_WOOD[0])
    block(q.x, FLOOR + 1.2, q.z, 1.9, 2.4, .5, yaw)
for path, r0, r1 in (([(-1.6, 6.2, 66), (-2.4, 5.6, 63.4), (-2.7, 4.5, 60.6), (-3.6, 3.5, 57.6), (-5.2, 2.4, 55), (-6.4, 1.4, 53.4)], 1.45, .3), ([(7.8, 6.2, 66), (8., 5.4, 63), (7.6, 4.3, 60.2), (7.9, 3.3, 57.4), (8.8, 1.6, 55.6), (9.8, .4, 54.8)], 1.4, .3),
                     ([(-4, 5, 67), (-7, 4.6, 63.4), (-10.6, 4.2, 61.6), (-14, 3.2, 61.4), (-16, 2.2, 61.6)], 1.2, .3), ([(10.6, 5.6, 71.4), (14, 4.8, 73), (17, 4., 76.6), (19.4, 2.6, 79)], 1.2, .3),
                     ([(-3.6, 5.4, 81.6), (-6, 5.6, 84.4), (-9.6, 5.8, 85.6), (-12, 5.2, 84.8)], .9, .25)):
    root(path, r0, r1)
for x, y, tall in ((-.6, 10.4, 1.5), (6.9, 10.6, 1.5), (3.1, 11.2, 1.8)):
    # Lit windows in the bark, over the gate.
    a = math.atan2(-9, x - HALL.x)
    r = girth(a, y) + .02
    at = V((HALL.x + cos(a) * r, y, HALL.z + sin(a) * r))
    yaw = degrees(math.atan2(cos(a), sin(a)))
    box(shell, frame(at, yaw)((0, 0, .16)), (.8, tall, .3), yaw, tint=GLASS * 1.1, bevel=0, ao=0, jitter=0)
    for w in (-1, 1):
        box(shell, frame(at, yaw)((w * .46, 0, .16)), (.14, tall + .3, .5), yaw, tint=PLANK[0])
    for h in (-1, 1):
        box(shell, frame(at, yaw)((0, h * (tall / 2 + .08), .16)), (1.2, .16, .55), yaw, tint=PLANK[2])
PLACES.update(hall=(3.1, 72.), out=(-6.4, 76.2))

# ---- the lift yard ------------------------------------------------------------------------------------------------------------------------
lx, lz = (LIFT[0] + LIFT[1]) / 2, (LIFT[2] + LIFT[3]) / 2
TOP = HIGH + 3.3   # no higher, and no roof: the camera looks over it at whoever stands on the boards
for sx in (-1, 1):
    x = lx + sx * 2.5
    for z, top in ((LIFT[2] - .1, TOP), (LIFT[3] + .1, HIGH + 1.2)):
        foot = min(height(x, z), YARD_Y) - .4
        box(works, (x, (foot + top) / 2, z), (.44, top - foot, .44), tint=RAIL_WOOD[1] * random.uniform(.92, 1.05), bevel=.035)
        for y in (YARD_Y + .5, YARD_Y + 3.4, HIGH - .5, HIGH + .9):
            box(works, (x, y, z), (.52, .16, .52), tint=BRASS)
    tube(works, (x, HIGH + 1.18, LIFT[3] + .1), (x, HIGH + 1.4, LIFT[3] + .1), .3, .12, BRASS, n=8, bevel=.02, ao=0)
    # Bracing on both sides of the shaft, none in front of it.
    for y0, y1 in ((YARD_Y + 3.2, HIGH - .3), (YARD_Y + .3, YARD_Y + 3.2)):
        for a, b in ((LIFT[2], LIFT[3]), (LIFT[3], LIFT[2])):
            girder(works, (x, y0, a), (x, y1, b), .14, .16, TIMBER[1])
    girder(works, (x, YARD_Y + 3.2, LIFT[2]), (x, YARD_Y + 3.2, LIFT[3]), .16, .2, TIMBER[2])
    girder(works, (x, TOP - .5, LIFT[2]), (x, HIGH + 1., LIFT[3]), .18, .2, RAIL_WOOD[0])
for o in (-.24, .24):
    girder(works, (lx - 3, TOP - .1, LIFT[2] - .1 + o), (lx + 3, TOP - .1, LIFT[2] - .1 + o), .2, .4, RAIL_WOOD[0], bevel=.03)
for x in (-2.95, 0, 2.95):
    box(works, (lx + x, TOP - .1, LIFT[2] - .1), (.16, .48, .76), tint=BRASS)
for sx in (-1, 1):
    mill_wheel(works, (lx + sx * 1.35, TOP - .18, LIFT[2] - .1), .66, .16, 6, [BRASS * .95, BRASS, BRASS_LIT * .9])
    tube(works, (lx + sx * 1.98, TOP - .2, LIFT[2] - .1), (lx + sx * 1.98, HIGH + .4, LIFT[2] - .1), .04, .04, ROPE, n=6, bevel=0, ao=0)
for s in (-1, 1):
    banner((lx + s * 2.5, HIGH - 1.1, LIFT[2] - .36), (0, -1), .62, 1.3)
    lantern((lx + s * 2.5, YARD_Y + 3.1, LIFT[2] - .55))
    box(works, (lx + s * 2.5, YARD_Y + 3.15, LIFT[2] - .42), (.08, .08, .4), tint=IRON)
platform_ = piece("Lift")
for k in range(10):
    box(platform_, (0, -.09, -1.95 + k * .433), (4.3, .18, .42), tint=random.choice(PLANK), bevel=.02)
for s in (-1, 1):
    girder(platform_, (s * 1.8, -.27, -2.1), (s * 1.8, -.27, 2.1), .22, .2, TIMBER[1])
    girder(platform_, (s * 2.08, .95, -2.05), (s * 2.08, .95, 2.05), .1, .12, RAIL_WOOD[0])
    for z in (-2.05, 0, 2.05):
        tube(platform_, (s * 2.08, 0, z), (s * 2.08, 1.02, z), .08, .07, RAIL_WOOD[1], n=7, bevel=.012, ao=0)
    for z in (-2.05, 2.05):
        tube(platform_, (s * 2.08, .95, z), (s * 1.6, 2.6, z * .5), .035, .035, ROPE, n=6, bevel=0, ao=0)
        box(platform_, (s * 2.08, .1, z), (.24, .26, .24), tint=BRASS)
# The wheel that winds it up, in its bearings beside the shaft, and what has grown over it.
DRUM = V((-8.4, YARD_Y + 1.62, 116.))
drum = piece("Drum")
mill_wheel(drum, (0, 0, -.34), 1.5, .24, 8)
tube(drum, (0, 0, -.2), (0, 0, .62), .62, .62, LOGWOOD, n=14, bevel=.02, ao=.05)
for k in range(8):
    tube(drum, (0, 0, -.14 + k * .095), (0, 0, -.05 + k * .095), .67, .67, ROPE * random.uniform(.88, 1.05), n=14, bevel=.02, ao=0)
for z in (-.75, .85):
    for s in (-1, 1):
        girder(works, DRUM + V((s * .95, -1.62, z)), DRUM + V((s * .06, .2, z)), .2, .2, RAIL_WOOD[1])
    box(works, DRUM + V((0, 0, z)), (.5, .5, .24), tint=BRASS, bevel=.03)
rope(DRUM + V((-.3, .6, .3)), V((lx + 1.98, TOP - .2, LIFT[2] - .1)), .045, -.1, ROPE)
block(DRUM.x, DRUM.y, DRUM.z, 3., 3.2, 1.7)
vines = piece("Vines")
for k in range(9):
    a = 2 * pi * k / 9 + .3
    path = [V((cos(a) * 2.1, -1.7, sin(a) * 1.1))]
    for j in range(1, 6):
        t = j / 5
        b = a + t * random.uniform(1.4, 2.6)
        path.append(V((cos(b) * (1.75 - .9 * t), -1.3 + 2.6 * t * random.uniform(.8, 1.1), -.62 - .16 * sin(b * 2) if j % 2 else .5)))
    tendril(vines, path, .13, .05, lin("8a3f3a"), n=7, moss=.25)
    for q in path[1:]:
        for _ in range(3):
            d = V((random.gauss(0, 1), random.gauss(0, 1), random.gauss(-.4, .6))).normalized()
            hull(vines, [q + d.orthogonal().normalized() * .035, q - d.orthogonal().normalized() * .035, q + d.cross(d.orthogonal()).normalized() * .035, q + d * .24], lin("d98a62"), bevel=0, ao=0)
            leaf(vines, q + d * .1, d.orthogonal().normalized(), d, random.uniform(.12, .2), .55, random.choice(FERN))
POINTS.update(liftLow=(lx, YARD_Y, lz), liftHigh=(lx, HIGH, lz), drum=tuple(DRUM))
stack(-21.6, 103.4, 80, 3, 4, .3, 2.6)
stack(-6.6, 107.6, 96, 3, 4, .27, 2.4)
bench(-17.6, 101.2, 24)
for x, z, s, yaw in ((-22.4, 109.8, .8, 12), (-21.8, 110.9, .6, 40), (-6.4, 112.2, .75, -14), (-7.1, 103.2, .62, 30)):
    crate(x, z, s, yaw)
    block(x, path_y(x, z) + s / 2, z, s, s, s, yaw)
crate(-22.35, 109.75, .5, 30, path_y(-22.4, 109.8) + .8)
barrel(-5.6, 110.4)
barrel(-6., 111.2, .3, .74)
block(-5.8, YARD_Y + .4, 110.8, .9, .9, 1.4)
lamp(-23.4, 101.2, (1, .2)), lamp(-5, 104.8, (-1, .1)), lamp(-17.4, 116.4, (.4, -1)), lamp(-19.2, 97.2, (1, .5)), lamp(-24.6, 90.4, (1, .1)), lamp(-11.6, 74.6, (-.3, 1))
PLACES.update(yard=(-14.6, 104.), bud0=(-19.2, 112.6), bud1=(-14.4, 113.6), bud2=(-9.6, 112.8), yardIn=(-18.4, 99.6))

# ---- the walks between the trees -----------------------------------------------------------------------------------------------------------
def boards(disc, tree):
    """A round floor of planks on posts, tied to the tree north of it."""
    cx, cz, r = disc
    for z in np.arange(cz - r, cz + r, .43):
        xs = np.arange(cx - r - .1, cx + r + .1, .05)
        on = np.minimum.reduce([land.deck(xs, np.full_like(xs, z + o))[0] for o in (.03, .4)]) > -.06
        if on.sum() < 6:
            continue
        x, end = xs[on].min(), xs[on].max()
        while x < end - .2:
            to = min(end, x + random.uniform(2.2, 4.2))
            to = end if end - to < .8 else to
            t = random.uniform(-.012, .012)
            hull(works, [V((q, HIGH + h + t, z + w)) for q in (x + .012, to - .012) for w in (.012, .418) for h in (0, -.15)], random.choice(PLANK) * random.uniform(.92, 1.06), bevel=.014, ao=.05)
            x = to
    n = 18
    for k in range(n):
        a, b = 2 * pi * k / n, 2 * pi * (k + 1) / n
        girder(works, (cx + cos(a) * (r - .25), HIGH - .3, cz + sin(a) * (r - .25)), (cx + cos(b) * (r - .25), HIGH - .3, cz + sin(b) * (r - .25)), .2, .28, TIMBER[k % 3])
    for k in range(9):
        a = pi * (1.02 + .96 * k / 8)
        x, z = cx + cos(a) * (r - .55), cz + sin(a) * (r - .55)
        if in_lift(x, z, .3):
            continue
        foot = V((x, height(x, z) - .4, z))
        tube(works, foot, (x, HIGH - .4, z), .22, .18, RAIL_WOOD[k % 3], n=8, bevel=.02, ao=.1)
        box(works, (x, HIGH - .62, z), (.5, .16, .5), tint=BRASS)
        girder(works, (x, HIGH - 2.3, z), (x + (cx - x) * .34, HIGH - .4, z + (cz - z) * .34), .15, .16, TIMBER[1])
    tx, tz = tree
    for s in (-1, 0, 1):
        girder(works, (cx + s * 2.6, HIGH - .34, cz + r - 1.), (tx + s * 1.5, HIGH - .34, tz - 1.2), .24, .26, TIMBER[0])
        girder(works, (cx + s * 2.4, HIGH - .45, cz + r - 1.2), (tx + s * 1.2, HIGH - 3.4, tz - 1.7), .2, .22, TIMBER[1])
boards(DECK_DISCS[0], (-13, 133.7))
boards(DECK_DISCS[1], (8.6, 141.4))
def across(line, every, tint=PLANK, thick=.09, start=0.):
    """Planks across a line of (x, z, y, half width)."""
    p = [V((q[0], q[2], q[1])) for q in line]
    length = [0.]
    for a, b in zip(p, p[1:]):
        length.append(length[-1] + (b - a).length)
    where = lambda s: V([float(np.interp(s, length, [q[i] for q in p])) for i in range(3)])
    wide = lambda s: float(np.interp(s, length, line[:, 3]))
    for s in np.arange(start, length[-1] - every * .5, every):
        a, b = where(s + .02), where(min(length[-1], s + every - .02))
        side = (b - a).cross(V((0, 1, 0))).normalized()
        w = wide(s + every / 2) + random.uniform(-.04, .04)
        hull(works, [c + side * (e * w) + up(h) for c in (a, b) for e in (-1, 1) for h in (0, -thick)], random.choice(tint) * random.uniform(.9, 1.06), bevel=.012, ao=.05)
    return where, wide, length[-1]
# The rope bridge.
where, wide, long = across(DECKS[1], .37)
for e in (-1, 1):
    last = None
    for s in np.arange(0, long + .01, long / 13):
        a, b = where(max(0, s - .2)), where(min(long, s + .2))
        side = (b - a).cross(V((0, 1, 0))).normalized() * (e * (wide(s) - .06))
        q = where(s) + side
        end = s < .01 or s > long - .01
        tube(works, q - up(.1), q + up(1.35 if end else 1.), .15 if end else .03, .13 if end else .03, RAIL_WOOD[0] if end else ROPE * .9, n=7, bevel=.015 if end else 0, ao=0)
        if last is not None:
            for h, r in ((1.02, .05), (.5, .035), (-.12, .05)):
                rope(last + up(h), q + up(h), r, .03, ROPE)
        last = q
# The log chute: rollers and a bed of boards between two logs, on trestles.
where, wide, long = across(DECKS[2], .46, HEART, .12, 1.5)
for e in (-1, 1):
    for s in np.arange(1.5, long - .3, 1.6):
        a, b = where(s), where(min(long, s + 1.62))
        side = (b - a).cross(V((0, 1, 0))).normalized() * e
        tube(works, a + side * (wide(s) - .02) + up(.02), b + side * (wide(s + 1.6) - .02) + up(.02), .2, .2, LOGWOOD * random.uniform(.92, 1.06), n=9, bevel=.02, ao=.05)
for s in np.arange(1.8, long - 2.4, 2.7):
    c, side = where(s), (where(s + .3) - where(s - .3)).cross(V((0, 1, 0))).normalized()
    girder(works, c - side * 1.9 - up(.3), c + side * 1.9 - up(.3), .24, .26, TIMBER[1])
    for e in (-1, 1):
        top = c + side * (e * 1.45) - up(.35)
        q = top + side * (e * .55)
        foot = V((q.x, height(q.x, q.z) - .3, q.z))
        tube(works, foot, top, .17, .15, RAIL_WOOD[1], n=8, bevel=.02, ao=.1)
    if c.y - height(c.x, c.z) > 2.4:
        girder(works, c - side * 1.7 - up(.6), V((c.x + side.x * 1.8, height(c.x, c.z) + .3, c.z + side.z * 1.8)), .13, .14, TIMBER[2])
# The same boards as a floor to stand on: seen by nobody.
STEP = .25
gx, gz = np.meshgrid(np.arange(-19, 25, STEP), np.arange(121, 152, STEP))
din, dy = land.deck(gx, gz)
for i in range(gx.shape[0] - 1):
    for k in range(gx.shape[1] - 1):
        if min(din[i, k], din[i + 1, k], din[i, k + 1], din[i + 1, k + 1]) > -.3:
            deck.add([V((gx[i + a, k + b], dy[i + a, k + b], gz[i + a, k + b])) for a, b in ((0, 0), (1, 0), (1, 1), (0, 1))], [[0, 1, 2, 3]], [WHITE])
for (cx, cz, r), angles in ((DECK_DISCS[0], (160, 60)), (DECK_DISCS[1], (150, 80))):
    for a in angles:
        x, z = cx + cos(radians(a)) * (r - .45), cz + sin(radians(a)) * (r - .45)
        lamp_post(x, HIGH, z, (cx - x, cz - z))
for x, z, s, yaw in ((-16.2, 128.2, .7, 20), (5.2, 136.4, .7, -20), (4.5, 135.6, .5, 14)):
    crate(x, z, s, yaw, HIGH)
    block(x, HIGH + s / 2, z, s, s, s, yaw)
POINTS.update(deckWest=(-13., HIGH, 125.), deckEast=(8., HIGH, 132.4), chuteTop=(11.4, HIGH, 135.))

# ---- both landings at the pond ----------------------------------------------------------------------------------------------------------------
def quay(line):
    """A timber edge over the water."""
    for (ax, az), (bx, bz) in zip(line, line[1:]):
        a, b = V((ax, SHORE, az)), V((bx, SHORE, bz))
        n = max(1, round((b - a).length / 1.5))
        girder(works, a + up(.0), b + up(.0), .5, .2, PLANK[0], bevel=.03)
        for k in range(4):
            girder(works, a - up(.3 + k * .34), b - up(.3 + k * .34), .16, .3, TIMBER[k % 3])
        for k in range(n + 1):
            q = a.lerp(b, k / n)
            tube(works, q - up(2.4), q + up(.16), .2, .18, RAIL_WOOD[k % 3], n=8, bevel=.02, ao=.1)
            tube(works, q + up(.14), q + up(.24), .21, .17, CAP, n=8, bevel=.02, ao=0)
quay([(30.7, 149.5), (31.6, 151.6), (31.8, 154.6), (31.5, 157.4), (30.6, 158.6)])
quay([(52.8, 148.6), (52.4, 151.4), (52.6, 155.4), (53.2, 159.8)])
def lever(x, z, name, faces):
    """The brass foot of a lever; its arm is a piece of its own."""
    y = path_y(x, z)
    box(works, (x, y + .3, z), (.95, .6, .8), faces, tint=RAIL_WOOD[1], bevel=.04)
    box(works, (x, y + .64, z), (.75, .12, .6), faces, tint=BRASS, bevel=.03)
    mill_wheel(works, (x + .0, y + .55, z - .5), .42, .1, 6, [BRASS * .9, BRASS, BRASS_LIT * .9])
    block(x, y + .4, z, .95, .8, .8, faces)
    POINTS[name] = (x, round(y + .66, 3), z)
lever(28.8, 150.8, "leverWest", 0.)
lever(55.4, 151.2, "leverEast", 0.)
arm = piece("Arm")
tube(arm, (0, -.1, 0), (0, .95, 0), .05, .045, IRON, n=7, bevel=.01, ao=0)
tube(arm, (0, .78, 0), (0, 1.12, 0), .08, .08, lin("a5403a"), n=8, bevel=.02, ao=0)
lump(arm, (0, 1.16, 0), .1, BRASS_LIT, squash=1, n=8, bevel=.02, ao=0)
raft = piece("Raft")
for k in range(5):
    x = -.98 + k * .49
    tube(raft, (x, -.24, -2.38 + random.uniform(-.1, .1)), (x, -.24, 2.38 + random.uniform(-.1, .1)), .25, .24, LOGWOOD * random.uniform(.88, 1.12), n=10, bevel=.02, ao=.12)
    for e in (-1, 1):
        tube(raft, (x, -.24, e * 2.34), (x, -.24, e * 2.5), .2, .2, HEART[k % 3], n=9, bevel=.01, ao=0)
for z in (-1.6, 0, 1.6):
    girder(raft, (-1.22, -.02, z), (1.22, -.02, z), .3, .07, PLANK[2])
    for x in (-1.1, 1.1):
        tube(raft, (x, -.22, z - .2), (x, -.22, z + .2), .28, .28, ROPE, n=10, bevel=.02, ao=0)
boom = piece("Boom")
for k in range(4):
    tube(boom, (.15 + k * 2.42, 0, 0), (2.45 + k * 2.42, 0, 0), .24, .22, LOGWOOD * random.uniform(.9, 1.1), n=10, bevel=.02, ao=.05)
    for x in (.35, 2.25):
        tube(boom, (x + k * 2.42 - .07, 0, 0), (x + k * 2.42 + .07, 0, 0), .265, .265, BRASS, n=10, bevel=.015, ao=0)
    if k:
        tube(boom, (.0 + k * 2.42, .05, 0), (.2 + k * 2.42, .05, 0), .07, .07, IRON, n=6, bevel=0, ao=0)
for x, name in ((32.4, "boomWest"), (51.8, "boomEast")):
    tube(works, (x, 3.8, 147.9), (x, 7.2, 147.9), .32, .28, RAIL_WOOD[1], n=10, bevel=.03, ao=.1)
    tube(works, (x, 5.45, 147.9), (x, 5.85, 147.9), .38, .38, BRASS, n=10, bevel=.03, ao=0)
    tube(works, (x, 7.18, 147.9), (x, 7.4, 147.9), .36, .2, BRASS, n=10, bevel=.02, ao=0)
    POINTS[name] = (x, 5.6, 147.9)
# The weir below it, and the frame the rafts come in through above.
tube(works, (38.2, 5.32, 141.2), (47.4, 5.32, 141.2), .34, .32, LOGWOOD, n=10, bevel=.03, ao=.1)
for x in (38.6, 40.8, 43, 45.2, 47.2):
    tube(works, (x, 3.2, 140.9), (x, 6.1, 140.9), .16, .14, RAIL_WOOD[1], n=8, bevel=.02, ao=.1)
for x in (36.2, 47.6):
    tube(works, (x, 4.2, 163.4), (x, 9.6, 163.4), .3, .26, RAIL_WOOD[0], n=10, bevel=.03, ao=.1)
    for y in (6.6, 9.):
        tube(works, (x, y - .08, 163.4), (x, y + .08, 163.4), .34, .34, BRASS, n=10, bevel=.02, ao=0)
girder(works, (35.4, 9.5, 163.4), (48.4, 9.5, 163.4), .34, .42, RAIL_WOOD[1])
for x in (39, 42, 45):
    banner((x, 9.2, 163.1), (0, -1), .7, 1.4)
# The crane they are sorted with.
CRANE = V((27.4, path_y(27.4, 159.6), 159.6))
tube(works, CRANE - up(.3), CRANE + up(3.2), .42, .34, RAIL_WOOD[1], n=10, bevel=.03, ao=.1)
for y in (.5, 2.9):
    tube(works, CRANE + up(y - .1), CRANE + up(y + .1), .47, .46, BRASS, n=10, bevel=.02, ao=0)
tip = V((38.6, 11.4, 157.8))
heel = CRANE + (CRANE + up(3.2) - tip).normalized() * 2.6 + up(3.1)
girder(works, heel, tip, .36, .42, RAIL_WOOD[0], bevel=.03)
box(works, heel, (1., .9, .9), 0, tint=STONES[3], bevel=.06)
for t in (.3, .55, .8, .97):
    q = heel.lerp(tip, t)
    box(works, q, (.3, .54, .48), degrees(0), roll=degrees(math.atan2((tip - heel).y, (tip - heel).x)), tint=BRASS)
rope(CRANE + up(4.6), tip + up(.3), .045, .1, ROPE), rope(CRANE + up(3.2), CRANE + up(4.7), .09, 0, ROPE)
tube(works, tip - up(3.2), tip, .04, .04, ROPE, n=6, bevel=0, ao=0)
for s in (-1, 1):
    last = tip - up(3.1)
    for k in range(1, 7):
        a = k / 6 * pi * .8
        p = tip + V((s * .62 * sin(a), -3.1 - .62 * (1 - cos(a)), 0))
        tube(works, last, p, .09 - .008 * k, .08 - .008 * k, BRASS, n=7, bevel=.01, ao=0)
        last = p
block(CRANE.x, CRANE.y + 1.5, CRANE.z, .95, 3.4, .95)
stack(19.6, 159.2, 4, 3, 4, .32, 2.8)
stack(24.2, 160, 0, 2, 3, .28, 2.2)
stack(60.6, 158.4, 100, 3, 4, .3, 2.4)
bench(18.8, 151.4, 70)
for x, z, s, yaw in ((17.4, 155.6, .75, 10), (57.2, 147.6, .7, 24), (58.1, 147.9, .55, 60), (62.2, 152.4, .7, 6)):
    crate(x, z, s, yaw)
    block(x, path_y(x, z) + s / 2, z, s, s, s, yaw)
barrel(17.2, 154.2)
barrel(61.9, 153.4)
block(17.2, SHORE + .43, 154.2, .6, .86, .6)
block(61.9, SHORE + .43, 153.4, .6, .86, .6)
lamp(30.2, 148.8, (-.4, 1)), lamp(16.6, 149.6, (1, .3)), lamp(30.2, 160.2, (-.5, -1)), lamp(54, 147.6, (.4, 1)), lamp(62.8, 157, (-1, 0)), lamp(54.4, 160.4, (.3, -1))
lamp(67.2, 171.6, (-1, 0)), lamp(64.4, 182.4, (-1, -.2)), lamp(56.8, 181.6, (0, 1)), lamp(43, 193.8, (1, -.2)), lamp(57.6, 197.6, (-1, -.3))
PLACES.update(west=(22.6, 151.6), westGuard=(23., 154.6), east=(56.6, 153.6), eastGuard=(57.6, 154.6))
POINTS.update(pond=(POND[0], POND[4], POND[1]))

# ---- Ringwood: where the woodcutter's cedars come from --------------------------------------------------------------------------------------------
def stump(x, z, r, tall):
    """What is left of one of them: a table as wide as a room, its roots still holding the ground."""
    y = path_y(x, z)
    n, tint = 22, BARK_RED["bark"]
    for k in range(n):
        a, b = 2 * pi * k / n, 2 * pi * (k + .96) / n
        w = 1 + .1 * sin(3 * a + x)
        hull(works, [V((x + cos(t) * q * w, y + h, z + sin(t) * q * w)) for t in (a, b) for q, h in ((r * 1.18, -.3), (r * .9, -.3), (r, tall - .05), (r * .86, tall - .05))], tint * random.uniform(.85, 1.15), bevel=.03, ao=.3, moss=.4)
    tube(works, (x, y + tall - .25, z), (x, y + tall, z), r * .95, r * .95, HEART[0], n=n, bevel=0, ao=0)
    for q in np.arange(.25, r * .92, .22):
        m = int(12 + q * 10)
        points = [V((x + cos(2 * pi * k / m) * c, y + tall + .008, z + sin(2 * pi * k / m) * c)) for c in (q, q + .05) for k in range(m)]
        faces = [[k, m + k, m + (k + 1) % m, (k + 1) % m] for k in range(m)]
        faces = [f[::-1] if (points[f[1]] - points[f[0]]).cross(points[f[2]] - points[f[0]]).y < 0 else f for f in faces]
        works.add(points, faces, [HEART[1] * .78] * m)
    for k in range(5):
        a = 2 * pi * (k + .3) / 5 + x
        path = [V((x + cos(a + j * .1) * (r * .9 + j * .42), 0, z + sin(a + j * .1) * (r * .9 + j * .42))) for j in range(5)]
        path = [V((q.x, height(q.x, q.z) + (.34, .24, .14, .04, -.16)[j], q.z)) for j, q in enumerate(path)]
        tendril(works, path, .34, .08, BARK_RED["wood"], n=8, moss=.4, flat=.7)
    block(x, y + tall / 2, z, r * 1.75, tall, r * 1.75)
stump(57.2, 194.8, 1.5, .9)
stump(48.2, 198.6, 1.2, .75)
stack(58.4, 187.4, 92, 3, 4, .3, 2.6)
bench(46.4, 185, -18)
cedar = piece("Ringwood")
TREE, R, FLAT = V(((RING_TRUNK[1] + .9), RING_Y, (RING_TRUNK[2] + RING_TRUNK[3]) / 2)), 1.72, 1.12
def trunk(module, y0, y1):
    n, step = 40, .6
    levels = np.linspace(y0, y1, max(2, round((y1 - y0) / step) + 1))
    points, faces, colors = [], [], []
    for y in levels:
        for k in range(n):
            a = 2 * pi * k / n
            s, groove = strips(13 * k / n, y * .4, 1.1, 3.)
            r = (R - .012 * y + .5 * math.exp(-max(0, y) / .5)) * (1 - .06 * groove)
            points.append(V((min(cos(a) * r, FLAT), y, sin(a) * r)))
    for i in range(len(levels) - 1):
        for k in range(n):
            f = [i * n + k, (i + 1) * n + k, (i + 1) * n + (k + 1) % n, i * n + (k + 1) % n]
            mid = sum((points[v] for v in f), V((0, 0, 0))) / 4
            planed = mid.x > FLAT - .04
            groove = strips(13 * (k + .5) / n, levels[i] * .4, 1.1, 3.)[1]
            faces.append(f)
            colors.append(random.choice(HEART) * random.uniform(.86, 1.) if planed else (BARK_RED["bark"].lerp(BARK_RED["oak"], .5 + .5 * noise.noise(mid * .7)) * (1.05 - .4 * groove)).lerp(scenekit.MOSS_LIT, max(0, .5 - mid.y * .2) * .7))
    module.add(points, faces, colors)
trunk(cedar, -.5, 19.4)
for y in (3.2, 3.62, 8.4, 13.6, 18.2):
    # Brass bands, let in on the side that will be walked on.
    n = 36
    for k in range(n):
        a, b = 2 * pi * k / n, 2 * pi * (k + 1) / n
        ring = [V((min(cos(t) * q, FLAT + (.015 if q > R else -.1)), y + h, sin(t) * q)) for t in (a, b) for q in (R - .1, R + .07) for h in (0, .26)]
        hull(cedar, ring, BRASS * random.uniform(.94, 1.06), bevel=.01, ao=0)
for k in range(7):
    # Two axes have been at it: a notch on the side it will fall to.
    a = pi + (k - 3) * .2
    hull(cedar, [V((cos(a + s * .1) * q, y, sin(a + s * .1) * q)) for s in (-1, 1) for q, y in ((R + .06, .95), (R + .06, 1.9), (R * .72, 1.38))], HEART[k % 3], bevel=0, ao=.1)
for k in range(26):
    # The ground it is rooted in stays: a table level with the road, ragged at both sides.
    a = 2 * pi * k / 26
    side = abs(sin(a)) > .62
    q, r0 = V((cos(a), 0, sin(a))), R * .95
    c, w = TREE + q * r0, V((-sin(a), 0, cos(a))) * .22
    hull(works, [c + w - up(.5), c - w - up(.5), c - q * .5 - up(.5), c + w + up(.02), c - w + up(.02), c + q * .25 - up(.4)] + ([c - q * .1 + up(random.uniform(.25, .7))] if side else []), random.choice(HEART) * .85, bevel=.01, ao=.1)
    hull(works, [TREE + up(-.4), TREE + up(.02), c + w - up(.4), c - w - up(.4), c + w + up(.015), c - w + up(.015)], random.choice(HEART) * .95, bevel=0, ao=.05)
for k in range(6):
    a = 2 * pi * k / 6 + .5
    path = [TREE + V((cos(a + j * .08) * (1.6 + j * .5), 0, sin(a + j * .08) * (1.6 + j * .5))) for j in range(5)]
    path = [V((q.x, min(height(q.x, q.z), RING_Y) + (.2, .16, .1, .02, -.2)[j], q.z)) for j, q in enumerate(path)]
    tendril(works, path, .3, .08, BARK_RED["wood"], n=8, moss=.4, flat=.6)
POINTS.update(tree=tuple(TREE), treeLies=(RING_TRUNK[1] + .9, RING_Y + .03 - FLAT, TREE.z))
PLACES.update(ringwood=(51.6, 190.), brink=(55.4, 187.4), cutterNorth=(47., 192.6), cutterSouth=(47., 188.))
