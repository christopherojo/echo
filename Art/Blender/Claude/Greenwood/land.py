"""The shape of Greenwood's settlement road as one height field (docs/DECISIONS.md D51, D60).

First the land, then the things on it: the ground mesh, its colours, the water, the edge players can't cross and everything
that grows or stands here ask these functions. Coordinates are the game's (x east, y up, z north, metres).

The road comes in over a ridge from which the Root Hall's gate is seen across the valley, winds down to a stream in a
gorge, over a bridge to the log court (the gate is out of sight now), and up again by one of two ways: the main rise
straight up the terrace, or the mill road over the gorge, up its east bank past the waterwheel and back over a felled
trunk above the fall. Both end in the stump court, where the gate comes into sight again.

The camera looks north and 29 degrees down, so its picture ends 9 degrees below the horizon: only what lies lower than the
ridge can be seen from it, and a hill south of a player hides them. SIGHT keeps every hill below the camera's line.

Change a number here, run build.py, then rebuild the Greenwood scene: placement.json carries the places over to Unity.
"""
import numpy as np

RIDGE, LOW, UPPER, GATE_Y = 7., 0., 3.2, 3.7

# x, z, height, half width: the middle of each stretch of road.
ENTRY = [(-16.5, -25, 6.4, 2.3), (-15.6, -18.5, 6.5, 2.4), (-12.8, -12.4, 6.9, 2.5), (-7.6, -8.6, RIDGE, 3.), (-1.4, -7.4, 6.2, 2.4), (4.8, -5.4, 4.9, 2.3), (10, -2.2, 3.6, 2.4),
         (12.2, 2.2, 2.5, 2.5), (9.4, 5.6, 1.6, 2.4), (4.6, 7.4, .6, 2.5), (.2, 8.2, LOW, 2.4)]
RISE = [(-1.6, 26, LOW, 2.6), (-3.7, 30, .85, 2.3), (-3.5, 34, 2.05, 2.3), (-1.5, 38, UPPER, 2.6)]
MILL = [(16.4, 20.2, .1, 2.8), (18.3, 24.6, .8, 2.3), (18.7, 29.6, 1.95, 2.3), (17.7, 34.8, 3.15, 2.4), (15.8, 39.8, 3.9, 2.8), (13.6, 43.6, 3.5, 2.3)]
HALL = [(-.6, 48, UPPER, 2.7), (.9, 52.6, 3.35, 2.5), (2.4, 57, 3.55, 2.5), (3, 61.5, GATE_Y, 2.8)]

# Level ground: discs are x, z, radius; polygons run round their corners.
LOG_COURT = [(-9.1, 18.4), (-4.4, 17), (3.6, 16.8), (6.3, 18.2), (6.6, 22.4), (4.6, 26.4), (.6, 28.2), (-5.2, 27.8), (-8.9, 25.2)]
STUMP_COURT = [(-7.6, 40.4), (-4.4, 37.9), (1.8, 37.8), (5.1, 40), (6., 43.4), (4.6, 47.4), (.8, 49.8), (-4.6, 49.4), (-7.8, 46.2)]
LEVELS = [("disc", (-7.6, -8.2, 4.1), RIDGE), ("disc", (.2, 8.4, 2.9), LOW), ("polygon", LOG_COURT, LOW), ("disc", (16.6, 20.2, 3.5), .1), ("disc", (15.4, 40.2, 3.5), 3.9), ("polygon", STUMP_COURT, UPPER)]

# What carries people over the gorge. Rectangles are x from, x to, z from, z to; their height at the first and second end.
SOUTH_BRIDGE = (-2, 2, 9, 17)              # along z
MILL_BRIDGE = (6.6, 14.6, 18.2, 22.2)      # along x
TRUNK = (5.2, 13.2, 42.2, 45)              # along x, the felled cedar: from the stump court up to the mill road
BRIDGES = [(SOUTH_BRIDGE, "z", LOW, LOW), (MILL_BRIDGE, "x", .02, .08), (TRUNK, "x", UPPER, 3.55)]

# Level places for the lodges: x, z, yaw, floor. Turned by -90 the door looks east and a bare side south.
LODGES = [(-11.9, 21.6, -90, .05), (-11.2, 32.4, 0, 1.1), (-10.9, 44, -90, UPPER + .05), (24.6, 33.4, 0, 2.6), (-9.8, 57, 0, 4.4), (22.6, 52.5, 0, 5.2)]
def lodge_size(yaw):
    return (2.7, 3.8) if yaw else (3.8, 2.7)

# x, z, half width, surface.
COURSE = [(34, 96, 4., 2.9), (27, 82, 3.6, 2.5), (19, 70, 3.2, 2.2), (12.8, 59, 2.8, 1.9), (9.8, 51, 2.4, 1.6), (9.2, 45, 2.15, 1.4), (9.2, 40.9, 2.1, 1.2), (9.4, 39., 2.3, -2.3),
          (9.8, 36.4, 2.9, -2.75), (10.2, 31.6, 2.9, -2.9), (10.4, 26.6, 3., -3.), (10.6, 20.4, 2.6, -3.15), (9.4, 15.6, 2.7, -3.25), (5.4, 13.1, 2.6, -3.35), (0, 12.9, 2.5, -3.45),
          (-7, 13.1, 2.7, -3.6), (-13.4, 11.3, 2.9, -3.75), (-21, 8.4, 3.1, -3.9), (-31, 7.4, 3.5, -4.1), (-52, 12, 4., -4.4)]

def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)

# ---- noise, the same for the same place ---------------------------------------------------------------------------------

def value(x, z, seed):
    xi, zi = np.floor(x), np.floor(z)
    fx, fz = x - xi, z - zi
    fx, fz = fx * fx * (3 - 2 * fx), fz * fz * (3 - 2 * fz)
    def at(i, k):
        n = np.sin((xi + i) * 127.1 + (zi + k) * 311.7 + seed * 74.7) * 43758.5453
        return n - np.floor(n)
    return (at(0, 0) * (1 - fx) + at(1, 0) * fx) * (1 - fz) + (at(0, 1) * (1 - fx) + at(1, 1) * fx) * fz

def rough(x, z, size, seed, octaves=3):
    """-1 to 1; the largest lumps are this big (m)."""
    total, weight, out = 0, 1, np.zeros_like(np.asarray(x, float))
    for i in range(octaves):
        k = 2 ** i / size
        out += weight * (value(x * k, z * k, seed + i * 13) * 2 - 1)
        total, weight = total + weight, weight * .5
    return out / total

# ---- distances: positive inside -------------------------------------------------------------------------------------------

def in_rect(x, z, r):
    dx, dz = np.abs(x - (r[0] + r[1]) / 2) - (r[1] - r[0]) / 2, np.abs(z - (r[2] + r[3]) / 2) - (r[3] - r[2]) / 2
    return -np.where((dx > 0) & (dz > 0), np.hypot(np.maximum(dx, 0), np.maximum(dz, 0)), np.maximum(dx, dz))

def in_polygon(x, z, poly):
    best, inside = np.full_like(x, 1e9), np.zeros(x.shape, bool)
    for (ax, az), (bx, bz) in zip(poly, poly[1:] + poly[:1]):
        t = np.clip(((x - ax) * (bx - ax) + (z - az) * (bz - az)) / ((bx - ax) ** 2 + (bz - az) ** 2), 0, 1)
        best = np.minimum(best, np.hypot(x - ax - t * (bx - ax), z - az - t * (bz - az)))
        crosses = (az > z) != (bz > z)
        with np.errstate(divide="ignore", invalid="ignore"):
            inside ^= crosses & (x < (bx - ax) * (z - az) / (bz - az) + ax)
    return np.where(inside, best, -best)

def curve(nodes, step=.7):
    """A smooth line through the nodes, cut into short pieces."""
    p = np.array([nodes[0]] + list(nodes) + [nodes[-1]], float)
    out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        n = max(2, int(np.hypot(*(c - b)[:2]) / step))
        for t in np.arange(n) / n:
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out + [p[-1]])

LINES = [curve(l) for l in (ENTRY, RISE, MILL, HALL)]
PIECES = np.concatenate([np.concatenate([l[:-1], l[1:]], 1) for l in LINES])
FLOW = curve(COURSE, .8)

# ---- where people walk --------------------------------------------------------------------------------------------------

def bridge_floor(x, z, bridge):
    r, along, first, second = bridge
    a, low, high = (x, r[0], r[1]) if along == "x" else (z, r[2], r[3])
    return first + (second - first) * np.clip((a - low) / (high - low), 0, 1)

def road(x, z):
    """How far inside the walkable ground a place is (negative outside), and that ground's height; without the bridges."""
    x, z = np.asarray(x, float), np.asarray(z, float)
    inside, y, weight = np.full_like(x, -1e9), np.zeros_like(x), np.zeros_like(x)
    for x0, z0, y0, w0, x1, z1, y1, w1 in PIECES:
        t = np.clip(((x - x0) * (x1 - x0) + (z - z0) * (z1 - z0)) / ((x1 - x0) ** 2 + (z1 - z0) ** 2 + 1e-9), 0, 1)
        d = w0 + (w1 - w0) * t - np.hypot(x - x0 - t * (x1 - x0), z - z0 - t * (z1 - z0))
        w = np.exp(np.clip(2.2 * d, -300, 50))
        inside, y, weight = np.maximum(inside, d), y + w * (y0 + (y1 - y0) * t), weight + w
    y = y / np.maximum(weight, 1e-280)
    for kind, shape, level in LEVELS:
        d = in_polygon(x, z, shape) if kind == "polygon" else shape[2] - np.hypot(x - shape[0], z - shape[1])
        inside, y = np.maximum(inside, d), y + (level - y) * smooth(-2.2, .3, d)
    # Trodden, not levelled; but flush with the bridges.
    calm = np.full_like(x, 1e9)
    for r, *_ in BRIDGES:
        calm = np.minimum(calm, -in_rect(x, z, r))
    return inside, y + (.07 * rough(x, z, 2.6, 91, 2) - .03) * smooth(.2, 1.6, calm)

def walk(x, z):
    """The same with the bridges."""
    inside, y = road(x, z)
    for b in BRIDGES:
        (x0, x1, z0, z1), on = b[0], .7
        # Its way on reaches past both ends, or the outline would close between the bridge and the road.
        longer = (x0, x1, z0 - on, z1 + on) if b[1] == "z" else (x0 - on, x1 + on, z0, z1)
        inside, y = np.maximum(inside, in_rect(x, z, longer) - .25), np.where(in_rect(x, z, b[0]) >= 0, bridge_floor(x, z, b), y)
    return inside, y

# ---- the land round it --------------------------------------------------------------------------------------------------

def stream(x, z):
    """How far this place is from the stream's edge (inside is negative), and the surface there."""
    best, surface = np.full_like(x, 1e9), np.zeros_like(x)
    for fx, fz, half, y in FLOW:
        d = np.hypot(x - fx, z - fz) - half
        near = d < best
        best, surface = np.where(near, d, best), np.where(near, y, surface)
    return best, surface

def ledges(h, x, z, tall, seed, much):
    """Beds of rock: the same rise in steps, uneven from place to place."""
    q = h / tall + .45 * rough(x, z, 7, seed, 2)
    step = (np.floor(q) + smooth(.35, .95, q - np.floor(q)) - (q - h / tall)) * tall
    return h + (step - h) * much

def bend(x, at, heights):
    """Through these heights, without a crease at each of them."""
    return sum(np.interp(x + o, at, heights) for o in (-4, -2, 0, 2, 4)) / 5

def natural(x, z):
    """The valley before anybody walked in it."""
    n, m = rough(x, z, 11, 3), rough(x, z, 3.2, 5, 2)
    # The ridge in the south, lowest in the east where the road goes down over it.
    top = bend(x + 2 * n, [-46, -30, -18, -4, 5, 12, 20, 32, 52], [10.5, 9., 7.5, 6.9, 5., 3., 3.6, 7, 10]) + .6 * n
    lip = bend(x, [-46, -18, -8, 2, 9, 14, 24, 52], [-3, -5, -4.4, -3.4, .5, 5, 3, 0]) + 1.4 * n + .5 * m
    south = LOW + .2 + (top - LOW - .2) * smooth(6, 0, z - lip)
    # The terrace in the north: a rock face below the stump court, softer in the east.
    foot = bend(x, [-46, -16, -7, 4, 7, 14, 20, 34, 52], [26, 29, 32.4, 33.2, 34, 25, 23, 20, 18]) + .9 * n
    wide = bend(x, [-46, -8, 7, 15, 24, 52], [9, 4.6, 4.4, 15, 16, 18])
    t = np.clip((z - foot) / wide, 0, 1)
    face = LOW + .25 * m + (UPPER + .1) * smooth(0, 1, t)
    face = ledges(face, x, z, 1.05, 17, .75 * smooth(0, .15, t) * smooth(1, .85, t) * smooth(16, 9, x))
    north = face + .05 * np.clip(z - 50, 0, 60) + (.25 * n + .12 * m) * smooth(0, 1, t)
    h = south + (north - south) * smooth(9, 19, z)
    # Up on both sides: it is a valley.
    away = np.maximum(np.maximum(-11.5 - x, x - 23.5), 0) * smooth(4, 20, z)
    h = h + 5.2 * smooth(0, 17, away) + .1 * away + 1.1 * m * smooth(0, 5, away) + .9 * n * smooth(0, 8, away)
    return h + 2.6 * smooth(66, 90, z) + .16 * m

def sight(x, z, inside, y):
    """The highest the land may be at every place of a grid, so that nobody walking north of it is hidden from the camera."""
    cap = np.full_like(x, 1e9)
    dz = z[1, 0] - z[0, 0]
    limit = np.where(inside > 0, y + .5, 1e9)
    for k in range(len(z) - 2, -1, -1):
        cap[k] = np.minimum(cap[k + 1], limit[k + 1]) + .47 * dz
    # As wide as a player with a sword.
    near = max(1, round(1. / (x[0, 1] - x[0, 0])))
    out = cap.copy()
    for s in range(1, near + 1):
        out[:, s:] = np.minimum(out[:, s:], cap[:, :-s])
        out[:, :-s] = np.minimum(out[:, :-s], cap[:, s:])
    return out

class Land:
    """The whole land measured once on a fine grid, to look things up in."""
    X, Z, STEP = (-46., 52.), (-44., 98.), .25
    def __init__(self):
        x, z = np.meshgrid(np.arange(self.X[0], self.X[1] + .01, self.STEP), np.arange(self.Z[0], self.Z[1] + .01, self.STEP))
        self.x, self.z = x, z
        self.inside, self.path = walk(x, z)
        on_road, y = road(x, z)
        self.road = on_road
        self.edge, self.surface = stream(x, z)
        h = natural(x, z)
        for lx, lz, yaw, floor in LODGES:
            w, d = lodge_size(yaw)
            h = h + (floor - .1 - h) * smooth(-2., 0, in_rect(x, z, (lx - w, lx + w, lz - d, lz + d)))
        # The gorge: steep, in beds of rock, with a strip of shingle at the water.
        shore = self.surface + .18 + .22 * rough(x, z, 2.4, 8, 2)
        run = 1.5 + .35 * rough(x, z, 4, 21, 2) + 1.4 * smooth(.6, 2.2, h - shore) * smooth(-14, -24, x) + 2.2 * smooth(52, 64, z)
        climb = smooth(.3, 1, np.clip(self.edge / run, 0, 1) * 1.)
        bank = shore + (h - shore) * climb
        bank = ledges(bank, x, z, 1.1, 33, .55 * smooth(.05, .3, climb) * smooth(1, .8, climb))
        bed = self.surface - 1.
        h = np.where(self.edge < run, np.where(self.edge < 0, bed + (shore - bed) * smooth(-1., .1, self.edge), bank), h)
        self.wild = h
        # Where the land beside a trail is as high as the trail, nothing would say that it ends there: a bank rises.
        level = 1 - smooth(.5, 1.3, np.abs(h - y))
        apart = np.minimum.reduce([-in_polygon(x, z, c) for c in (LOG_COURT, STUMP_COURT)] + [-in_rect(x, z, r[0]) for r in BRIDGES]
                                  + [-in_rect(x, z, (lx - lodge_size(t)[0], lx + lodge_size(t)[0], lz - lodge_size(t)[1], lz + lodge_size(t)[1])) for lx, lz, t, _ in LODGES])
        bank = smooth(-.5, -1.5, on_road) * smooth(-6.5, -2.8, on_road) * smooth(1.6, 3.2, self.edge) * smooth(.8, 2.4, apart)
        h = h + (1.45 + .5 * rough(x, z, 3.1, 47, 2)) * level * bank
        h = np.minimum(h, sight(x, z, self.inside, self.path))
        # The road, let into it. Under a bridge there is none.
        soft = 1.15 + .5 * rough(x, z, 3, 61, 2)
        h = h + (y - h) * smooth(0, 1, (on_road + soft) / soft)
        self.ground = h

    def __call__(self, field, x, z):
        i, k = np.clip((np.asarray(x, float) - self.X[0]) / self.STEP, 0, field.shape[1] - 1.001), np.clip((np.asarray(z, float) - self.Z[0]) / self.STEP, 0, field.shape[0] - 1.001)
        a, b = i.astype(int), k.astype(int)
        u, v = i - a, k - b
        return (field[b, a] * (1 - u) + field[b, a + 1] * u) * (1 - v) + (field[b + 1, a] * (1 - u) + field[b + 1, a + 1] * u) * v

# Where the woodcutter goes after somebody: discs of ground (x, z, radius), and where he works.
STUMP = (-3.5, 45.1)
WORK = (-2.35, 46.55)
HUNT = [(-3.4, 42.6, 3.7), (.6, 42.2, 3.8), (2.2, 44, 3.2), (-.4, 45.6, 3.7), (-4, 45.6, 3.2), (-1.4, 38.6, 2.), (.2, 49.6, 2.2), (1, 52.6, 1.9), (4.2, 43.4, 1.5)]
