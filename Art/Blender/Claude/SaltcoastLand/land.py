"""The shape of Saltcoast's land past the salt gate, as one height field (docs/DECISIONS.md D51).

Everything the coast is made of asks these functions: the ground itself, its colours, the shallows and the foam round it,
the rocks and plants on it, and the edge players can't cross. Coordinates are Unity's own (x east, y up, z north, metres).

The path is a horseshoe round a cove: out of the customs yard, up the cliff to a lookout from which the Guard-lord's court
is seen across the water, down to the tide flats, over two channels with an islet between them, and up the headland to her.
Change a number here, run build.py, then rebuild the War Front scene; SaltcoastUpperBuilder.cs holds the same places.
"""
import numpy as np

SEA, BED = -2.4, -4.6
QUAY, LOOKOUT, TERRACE, COURT = .75, 4.2, 5.5, 6.5     # heights of the floors
CHANNEL = QUAY - .35

# x, z, height, half width: the trail's middle line (widened coastal grass margins per PT-25).
CLIMB = [(12, 369, QUAY, 2.7), (12, 374.6, QUAY, 2.9), (9.3, 380, 1.5, 2.9), (8.3, 385.6, 2.9, 2.9), (11.3, 391.2, 3.9, 3.3), (17.6, 395, LOOKOUT, 4.9),
         (24.6, 394, 4.0, 3.3), (30.1, 391.4, 2.7, 2.9), (34.7, 388.9, 1.4, 3.0), (38.6, 388, QUAY, 3.5)]
HEADLAND = [(57, 407.6, QUAY, 3.6), (52.8, 410.5, 1.25, 3.0), (49, 412.6, 2.15, 2.9), (45, 413.8, 3.05, 2.9), (39.2, 414.6, 4.2, 4.0), (32, 416.4, 5.2, 3.1), (26, 418, TERRACE, 3.3)]

# Level ground. Rectangles are x from, x to, z from, z to.
YARD = (3.6, 20.4, 359.4, 371.6)
WEST_CHANNEL, EAST_CHANNEL = (42, 50, 385.1, 390.9), (54.1, 59.9, 395, 403)     # crossed along x; crossed along z
STEPS, SEA_COURT = (22, 27, 420.5, 423.4), (17.57, 31.43, 423.4, 437.6)
LEVELS = [("disc", (18, 395, 6.0), LOOKOUT), ("rect", (36.2, 42, 384.5, 391.5), QUAY), ("disc", (56.5, 388, 6.8), QUAY), ("rect", (50, 53, 384.6, 391.4), QUAY),
          ("rect", (53.6, 60.4, 391, 395), QUAY), ("rect", (53.6, 60.4, 403, 407), QUAY), ("disc", (57, 407.8, 5.1), QUAY), ("rect", (20.5, 28.5, 415.6, 420.5), TERRACE)]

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

LINES = [curve(CLIMB), curve(HEADLAND)]
PIECES = np.concatenate([np.concatenate([l[:-1], l[1:]], 1) for l in LINES])

# ---- where people walk --------------------------------------------------------------------------------------------------

def trail(x, z):
    """How far inside the trail a place is, and the trail's height there."""
    x, z = np.asarray(x, float), np.asarray(z, float)
    inside, height, weight = np.full_like(x, -1e9), np.zeros_like(x), np.zeros_like(x)
    for x0, z0, y0, w0, x1, z1, y1, w1 in PIECES:
        t = np.clip(((x - x0) * (x1 - x0) + (z - z0) * (z1 - z0)) / ((x1 - x0) ** 2 + (z1 - z0) ** 2 + 1e-9), 0, 1)
        d = w0 + (w1 - w0) * t - np.hypot(x - x0 - t * (x1 - x0), z - z0 - t * (z1 - z0))
        w = np.exp(np.clip(2.2 * d, -300, 50))
        inside, height, weight = np.maximum(inside, d), height + w * (y0 + (y1 - y0) * t), weight + w
    return inside, height / np.maximum(weight, 1e-280)

def channel_floor(x, z, r, along_x):
    a, low, high = (x, r[0], r[1]) if along_x else (z, r[2], r[3])
    return QUAY - (QUAY - CHANNEL) * np.clip(np.minimum(a - low, high - a), 0, 1)

def walk(x, z):
    """How far inside the walkable ground a place is (negative outside), and that ground's height."""
    inside, y = trail(x, z)
    for kind, shape, level in LEVELS:
        d = in_rect(x, z, shape) if kind == "rect" else shape[2] - np.hypot(x - shape[0], z - shape[1])
        inside, y = np.maximum(inside, d), y + (level - y) * smooth(-2.4, 0, d)
    for r, floor in ((WEST_CHANNEL, lambda: channel_floor(x, z, WEST_CHANNEL, True)), (EAST_CHANNEL, lambda: channel_floor(x, z, EAST_CHANNEL, False)),
                     (STEPS, lambda: TERRACE + (COURT - TERRACE) * np.clip((z - STEPS[2]) / (STEPS[3] - STEPS[2]), 0, 1)), (SEA_COURT, lambda: COURT)):
        # The channels' floors run on to both sides, where the tide comes and goes.
        beyond = 3.4 if r in (WEST_CHANNEL, EAST_CHANNEL) else 0
        wide = (r[0], r[1], r[2] - beyond, r[3] + beyond) if r is WEST_CHANNEL else (r[0] - beyond, r[1] + beyond, r[2], r[3])
        inside, y = np.maximum(inside, in_rect(x, z, r)), np.where(in_rect(x, z, wide) >= 0, floor(), y)
    return inside, y

# ---- the land round it --------------------------------------------------------------------------------------------------

MAINLAND = [(-46, 340), (5.4, 340), (5.4, 343.5), (3.2, 348), (-1, 352), (-2.6, 357), (-1.4, 362), (2.4, 366.4), (6.8, 371.4), (8.6, 376), (8.6, 382), (7.6, 387), (9.6, 392),
            (11.6, 397.4), (12.4, 401), (9.4, 405), (6.6, 409), (5.4, 414), (7, 420), (11.5, 426), (13.2, 433), (14, 440), (36, 438), (46, 444), (58, 452), (70, 466), (78, 494), (-46, 494)]
KNOLL = [(58, 411.4), (51.8, 412.2), (45.8, 414.8), (39.2, 416.6), (33.6, 418.6), (34.4, 425), (34.6, 440), (38, 450), (50, 446), (60, 439), (68, 431), (70, 420), (64.5, 412.6)]
APRON = [(3, 419), (9, 416.4), (17, 413.6), (31, 413.6), (36, 417), (39, 424), (39, 446), (9, 446), (5, 430)]
HILLSIDE = [(14.6, 373.8), (20, 377), (27, 383), (33, 384.4), (36.5, 384.6), (36, 390), (25, 397), (12, 396), (7, 388), (9, 377)]
FOOT = [(4.6, 357.5), (19.4, 356.6), (23.6, 361), (23.4, 368), (20.4, 374), (15, 377), (4.4, 376), (3, 366)]
PANS_BACK = [(18.9, 353.6), (36, 353.6), (41, 356.5), (38, 361.5), (30, 363.6), (24, 366), (19, 362)]
STACK = [(62.4, 383.4), (65.6, 385), (67, 389), (64.6, 393), (61.8, 392.4)]

# Level places for the houses on the cliffs: x, z, width, depth, height.
TERRACES = [(-1.5, 379.5, 9, 8, 7.4), (-9, 390, 11, 9, 10.2), (-.5, 402, 9.5, 9, 8.6), (-10.5, 409, 10, 9, 12), (-1.5, 419.5, 10, 9, 10), (-12, 372, 9, 9, 8.6), (-4, 434, 11, 9, 13), (24.5, 446, 18, 9, 11), (47, 430, 11, 9, 11.4)]

def cliff(x, z, inside, top, run, seed):
    """Up from the sea bed to a top, over this many metres, in ledges."""
    ragged = inside + 1.5 * rough(x, z, 6, seed) + .5 * rough(x, z, 1.8, seed + 5, 2)
    h = BED + (top - BED) * smooth(0, run, ragged)
    q = h / 2.1 + .5 * rough(x, z, 9, seed + 9, 2)
    ledges = (np.floor(q) + smooth(.3, .95, q - np.floor(q)) - (q - h / 2.1)) * 2.1
    return np.where((ragged > 0) & (ragged < run), h + (np.minimum(ledges, top) - h) * .7, h)

def land(x, z, inside, y):
    """The land without the path cut into it."""
    n = rough(x, z, 7, 3)
    d = in_polygon(x, z, MAINLAND)
    h = cliff(x, z, d, 7.2 + 5.5 * smooth(0, 16, d) + 4 * smooth(18, 50, d) + 1.3 * n, 3.4, 11)
    h = np.maximum(h, cliff(x, z, in_polygon(x, z, KNOLL), 9.6 + 1.6 * n, 3.2, 23))
    h = np.maximum(h, cliff(x, z, in_polygon(x, z, APRON), TERRACE - .25 + .25 * n, 3., 31))
    slope = .3 + 3.5 * smooth(376, 391, z) * (1 - .8 * smooth(23, 36, x))
    h = np.maximum(h, cliff(x, z, in_polygon(x, z, HILLSIDE), slope + .3 * n, 3., 37))
    h = np.maximum(h, cliff(x, z, in_polygon(x, z, FOOT), .6 + .1 * n, 2.6, 41))
    h = np.maximum(h, cliff(x, z, in_polygon(x, z, PANS_BACK), .7 + .3 * n, 3., 43))
    h = np.maximum(h, cliff(x, z, in_polygon(x, z, STACK), 2.6 + .8 * n, 2.2, 47))
    # What the path stands on, and the shelves of wet sand the tide runs in over.
    h = np.maximum(h, cliff(x, z, inside + 2.9, y - .12 + .1 * n, 2.5, 53))
    for r, along_x in ((WEST_CHANNEL, True), (EAST_CHANNEL, False)):
        across = np.abs(z - (r[2] + r[3]) / 2) if along_x else np.abs(x - (r[0] + r[1]) / 2)
        between = np.minimum(x - r[0], r[1] - x) if along_x else np.minimum(z - r[2], r[3] - z)
        ragged = between + .8 * rough(x, z, 4.5, 67, 2) * smooth(2.8, 5, across) + .3 * np.maximum(0, across - 4)
        h = np.maximum(h, np.where(ragged > -.5, CHANNEL - .02 - 5 * smooth(3.6, 12, across + 1.6 * rough(x, z, 4, 69, 2)) + .1 * n * smooth(3, 4.5, across), -9))
    for cx, cz, w, deep, level in TERRACES:
        h = h + (level - h) * smooth(-1.6, 0, in_rect(x, z, (cx - w / 2, cx + w / 2, cz - deep / 2, cz + deep / 2)))
    return h

def height(x, z):
    """The ground, with the path in it."""
    x, z = np.asarray(x, float), np.asarray(z, float)
    inside, y = walk(x, z)
    h = land(x, z, inside, y)
    bank = 1. + .45 * rough(x, z, 3, 61, 2)
    h = h + (y - h) * smooth(0, 1, (inside + bank) / bank)
    # Under the paving of the yard and the court, which have floors of their own.
    h = np.where(in_rect(x, z, YARD) > -.4, np.minimum(h, .3), h)
    return np.where(in_rect(x, z, SEA_COURT) > -.3, np.minimum(h, COURT - .35), h)
