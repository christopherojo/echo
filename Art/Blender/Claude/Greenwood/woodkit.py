"""What Greenwood's wood is made of: carpentry, lanterns, banners, ferns, mossy boulders, roots, water.

build.py (the valley) and upper.py (what lies behind the gate) both build with it. Tell it with settle() into which modules things
go and how the land lies: height, path_y, road_in, stream, off_cedar, in_lodge, on_bridge, hides, and mine, the part of the land
the script is dressing.
"""
import numpy as np
from scenekit import *
import scenekit
import land

def settle(**names):
    globals().update(names)
mine = lambda x, z: True

def smooth(a, b, x):
    t = max(0, min(1, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)
rough = lambda x, z, scale, seed=0: noise.noise(V((x * scale, seed, z * scale)))
SOIL, LITTER, TURF, TURF_LIT, SILT = lin("74553d"), lin("8d6a45"), lin("5c7036"), lin("80943f"), lin("64736c")
TRAIL, WORN, DAMP = lin("a67c52"), lin("c59d6c"), lin("7d5c40")
STONES = [lin(h) for h in ("9b939c", "8b8490", "aaa3a6", "7f7a88", "a39a98")]
def ribbon(line, wide, foamy, speed):
    """A strip of water along (point, half its width as a vector, length so far) samples."""
    points, uvs, colors, faces = [], [], [], []
    for at, side, length in line:
        for k in range(wide + 1):
            u = k / wide * 2 - 1
            p = at + side * u
            points.append(p)
            uvs.append((u * side.length, length))
            colors.append(V((max(0, min(1, foamy(p, u, length))), speed(p), 0)))
    for s in range(len(line) - 1):
        for k in range(wide):
            a = s * (wide + 1) + k
            faces.append([a, a + 1, a + wide + 2, a + wide + 1])
    water.add(points, faces, [[colors[k] for k in f] for f in faces], uvs)
PLANK = [lin(h) for h in ("9a6a45", "8a5c3c", "a87850", "7d5237")]
def girder(module, a, b, wide, deep, tint=None, bevel=.02, ao=.08):
    a, b = V(a), V(b)
    d = (b - a).normalized()
    side = d.cross(V((0, 1, 0)) if abs(d.y) < .9 else V((0, 0, 1))).normalized()
    over = side.cross(d)
    hull(module, [p + side * (sx * wide / 2) + over * (sy * deep / 2) for p in (a, b) for sx in (-1, 1) for sy in (-1, 1)], tint or random.choice(PLANK), bevel=bevel, ao=ao)
RAIL_WOOD, CAP = [lin(h) for h in ("8a5a3a", "7a4d33", "966443")], lin("cfc3b4")
posts = []
def post(p, tall=1.12, r=.15):
    if any((p - q).length < .5 for q in posts):
        return
    posts.append(p)
    tube(rails, p - V((0, .42, 0)), p + V((0, tall, 0)), r, r * .93, random.choice(RAIL_WOOD), n=8, bevel=.02, ao=.1)
    tube(rails, p + V((0, tall - .02, 0)), p + V((0, tall + .06, 0)), r * 1.06, r * .9, CAP, n=8, bevel=.015, ao=0)
    for y in (.86, .92, .98):
        tube(rails, p + V((0, y - .026, 0)), p + V((0, y + .026, 0)), r * 1.13, r * 1.13, ROPE * random.uniform(.85, 1.04), n=8, bevel=.008, ao=0)
def rope(a, b, r, sag, tint):
    last = a
    for k in range(1, 5):
        t = k / 4
        p = a.lerp(b, t) - V((0, sag * 4 * t * (1 - t), 0))
        tube(rails, last, p, r, r, tint * random.uniform(.93, 1.05), n=6, bevel=0, ao=0)
        last = p
def fence(spots):
    for p in spots:
        post(p)
    for p, q in zip(spots, spots[1:]):
        girder(rails, p + V((0, .72, 0)), q + V((0, .72, 0)), .09, .12, random.choice(RAIL_WOOD) * 1.05, bevel=.015)
        rope(p + V((0, .4, 0)), q + V((0, .4, 0)), .035, .07, ROPE)
taken = []
GLASS = lin("ffd785")
def lantern(p):
    """A brass lantern hanging from this point."""
    p, up = V(p), lambda y: V((0, y, 0))
    tube(works, p + up(-.12), p, .02, .02, IRON, n=5, bevel=0, ao=0)
    tube(works, p + up(-.22), p + up(-.1), .15, .05, BRASS, n=6, bevel=.01, ao=0)
    tube(panes, p + up(-.48), p + up(-.22), .1, .115, GLASS, n=6, bevel=0, ao=0, jitter=0)
    tube(works, p + up(-.54), p + up(-.47), .13, .13, BRASS, n=6, bevel=.01, ao=0)
    for k in range(6):
        c = V((cos(k * pi / 3), 0, sin(k * pi / 3))) * .118
        tube(works, p + c + up(-.48), p + c + up(-.2), .013, .013, BRASS_LIT, n=4, bevel=0, ao=0)
def lamp_post(x, y, z, toward):
    d = V((toward[0], 0, toward[1])).normalized()
    foot, top = V((x, y, z)), V((x, y + 2.7, z))
    block(x, y + 1.35, z, .24, 2.7, .24)
    tube(works, foot - V((0, .4, 0)), top, .085, .065, RAIL_WOOD[1], n=8, bevel=.012, ao=.1)
    tube(works, foot, foot + V((0, .3, 0)), .13, .11, BRASS, n=8, bevel=.015, ao=0)
    last = top
    for k in range(1, 6):
        a = k / 5 * pi * .8
        p = top + d * (.3 * (1 - cos(a))) + V((0, .3 * sin(a), 0))
        tube(works, last, p, .035, .035, IRON, n=6, bevel=0, ao=0)
        last = p
    lantern(last)
CLOTH, LEAF_GOLD = lin("efe0c0"), lin("d39a35")
def banner(p, faces_to, wide=.7, tall=1.5):
    """Cream cloth with a gold leaf branch and a swallow tail, hanging from p, seen from the side it faces."""
    put = frame(p, degrees(math.atan2(faces_to[0], faces_to[1])))
    tube(works, put((-wide * .62, 0, 0)), put((wide * .62, 0, 0)), .035, .035, RAIL_WOOD[0], n=6, bevel=.008, ao=0)
    w = wide / 2
    points = [put(c) for c in ((-w, -.02, .03), (w, -.02, .03), (w, -tall, .03), (0, -tall * .84, .03), (-w, -tall, .03))]
    toward = put((0, 0, 1)) - put((0, 0, 0))
    def sheet(points, tints):
        f = list(range(len(points)))
        if (points[1] - points[0]).cross(points[2] - points[0]).dot(toward) < 0:
            f = f[::-1]   # one side only, the one that is seen
        works.add(points, [f], [[tints[v] for v in f]])
    for f in ([0, 3, 1], [1, 3, 2], [0, 4, 3]):
        sheet([points[v] for v in f], [CLOTH * (1.02 if v < 2 else .86) for v in f])
    def mark(points):
        sheet([put((x, y * tall / 1.5, .05)) for x, y in points], [LEAF_GOLD] * len(points))
    mark([(-.017, -1.0), (-.017, -.3), (.017, -.3), (.017, -1.0)])
    mark([(0, -.2), (.06, -.31), (0, -.44), (-.06, -.31)])
    for y, s in ((-.5, 1.), (-.68, 1.1), (-.86, .85)):
        for side in (-1, 1):
            mark([(0, y - .05), (side * .1 * s, y - .01), (side * .19 * s, y + .13 * s), (side * .06 * s, y + .09)])
CUSHION = [lin(h) for h in ("7c9038", "93a742", "a9b94c", "6b8035")]
def cushion(at, r):
    """Moss on top of a rock, spilling over its edge."""
    at = V(at)
    lump(rocks, at, r, random.choice(CUSHION[:2]), squash=.36, n=9, bevel=.04 * min(1, r), ao=.3, jitter=.05)
    for _ in range(int(34 * r)):
        a = random.uniform(0, 2 * pi)
        out = V((cos(a), 0, sin(a)))
        leaf(plants, at + out * r * random.uniform(.7, 1.02) + V((0, random.uniform(-.2, .16) * r, 0)), V((-out.z, 0, out.x)), (V((0, 1, 0)) - out * .6).normalized(), random.uniform(.06, .12), .6, random.choice(CUSHION) * random.uniform(.85, 1.15))
def clear(x, z, r):
    return all(math.hypot(x - a, z - b) > (r + s) * .72 for a, b, s in taken)
def boulder(x, z, r, sunk=.35, moss=.72, tall=.85, by=.8):
    """A rock with its moss. Never on the road, never between the camera and somebody on it."""
    if not mine(x, z) or not clear(x, z, r) or in_lodge(x, z, r * .6) or road_in(x, z) > -r * by or on_bridge(x, z, .3):
        return
    y = height(x, z)
    while hides(x, z - r * .5, y + r * tall * 1.15):
        r *= .75
        if r < .22:
            return
    taken.append((x, z, r))
    for k in range(3 if r > .8 else 2 if r > .5 else 1):
        a, s = random.uniform(0, 2 * pi), r * (1 if k == 0 else random.uniform(.4, .62))
        o = 0 if k == 0 else r * .8
        at = V((x + cos(a) * o, 0, z + sin(a) * o))
        at.y = (y if k == 0 else height(at.x, at.z)) + s * tall * (1 - sunk * 2) * .5
        lump(rocks, at, s, random.choice(STONES), squash=tall, n=13 if s > .5 else 8, bevel=.05 * min(1, s), ao=.42, jitter=.05, moss=moss)
        if s > .42 and random.random() < .72:
            cushion(at + V((random.uniform(-.15, .15), tall * .72, random.uniform(-.15, .15))) * s, s * random.uniform(.55, .78))
FERN = [lin(h) for h in ("6f8f3a", "8aa845", "a4bd52", "5f7f36")]
BUSH = [lin(h) for h in ("7f9a3c", "9db348", "b9c855", "66823a")]
LILAC, SNOW = [lin(h) for h in ("a789d6", "bb9fe4", "9474c4")], lin("fbf6ea")
def fern(at, size, fronds=8):
    at = V(at)
    spin, tint = random.uniform(0, 2 * pi), random.choice(FERN)
    for f in range(fronds):
        a = spin + 2 * pi * f / fronds + random.uniform(-.25, .25)
        d, side = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a)))
        long, up = size * random.uniform(.8, 1.15), random.uniform(.55, .85)
        spine = lambda t: at + d * (long * t) + V((0, long * up * (1.7 * t - 1.35 * t * t), 0))
        points, faces, colors, n = [], [], [], 7
        c = tint * random.uniform(.9, 1.12)
        for k in range(n):
            t0, t1 = .1 + .86 * k / n, .1 + .86 * (k + .62) / n
            w = long * .27 * sin(pi * (.16 + .8 * (k + .5) / n)) ** .8
            for s in (-1, 1):
                b = len(points)
                points += [spine(t0), spine(t1), spine(min(1, t1 + .1)) + side * (s * w) - V((0, w * .28, 0))]
                shade = c * (.72 + .45 * (k + 1) / n)
                faces.append([b, b + 1, b + 2])
                colors.append([shade * .8, shade * .8, shade * 1.12])
        plants.add(points, faces, colors)
def bush(at, size, flowers=None):
    at, tint = V(at), random.choice(BUSH[:3])
    lump(plants, at + V((0, size * .3, 0)), size * .68, BUSH[3] * .72, squash=.72, n=9, bevel=0, ao=.4, jitter=.05)
    for _ in range(int(95 * size ** 1.2) + 18):
        d = V((random.gauss(0, 1), abs(random.gauss(.35, .7)), random.gauss(0, 1))).normalized()
        p = at + V((d.x, d.y * .78 + .16, d.z)) * size * random.uniform(.74, 1.06)
        u = d.cross(V((.3, 1, .2))).normalized()
        w = (u.cross(d) + d * .45).normalized()
        leaf(plants, p, u, w, size * random.uniform(.13, .2) + .035, .55, tint.lerp(BUSH[2], max(0, d.y) * .7) * (.7 + .42 * max(0, d.y) + random.uniform(-.07, .07)))
        if flowers and random.random() < .24 and d.y > .1:
            flower(plants, p + d * .05, random.uniform(.06, .1), up=(d + V((0, .4, -.5))).normalized(), tint=flowers, both=True)
def lilac(at, size):
    at, tint = V(at), random.choice(LILAC)
    for _ in range(random.randint(5, 9)):
        lean = V((random.uniform(-.35, .35), 1, random.uniform(-.35, .35))).normalized()
        root, tall = at + V((random.uniform(-.25, .25), 0, random.uniform(-.25, .25))) * size, size * random.uniform(.7, 1.15)
        for k in range(9):
            t, a = .38 + .62 * k / 9, k * 2.4
            out = V((cos(a), .25, sin(a))).normalized()
            leaf(plants, root + lean * (tall * t) + out * (.07 * size * (1.25 - t)), out.cross(lean).normalized(), lean, size * .085 * (1.35 - t * .7), .7, tint * random.uniform(.85, 1.18))
    tuft(plants, at, size * .55, 7, tints=(FERN[3], FERN[1]))
def green(x, z, r, tall=0.):
    """Whether something may grow here: dry ground, off the road, clear of walls and bark, not in front of anybody."""
    return mine(x, z) and road_in(x, z) < -r * .55 and stream(x, z)[0] > .35 and off_cedar(x, z) > 2.3 and not in_lodge(x, z, .1) and not on_bridge(x, z, .3) and not hides(x, z, height(x, z) + tall)
FALLEN = [lin(h) for h in ("c98d3f", "a9662f", "d9b04c", "8f9a45", "b5793c")]
BARK_RED = {"bark": lin("6f4235"), "wood": lin("85503c"), "oak": lin("9a5f45")}
def strips(turn, along, wander, seed=0.):
    """Bark: which strip this is, and how near to the groove beside it (0 to 1). turn counts strips round the wood."""
    s = turn + wander * noise.noise(V((turn * .22, along * .45, seed)))
    return math.floor(s), smooth(.55, 1, abs(s - math.floor(s) - .5) * 2)
def tendril(module, path, r0, r1, tint, n=10, moss=.5, flat=1.):
    """A root: one skin through these points, knotted, thinner to its end, moss on its back. A great one shows its bark."""
    ribs = n // 4 if n > 24 else 0
    line = land.curve([(*q, 0) for q in path], .45)[:, :3]
    p = [V(q) for q in line]
    last, points, faces, colors = len(p) - 1, [], [], []
    for i, at in enumerate(p):
        d = (p[min(last, i + 1)] - p[max(0, i - 1)]).normalized()
        side = d.cross(V((0, 1, 0))).normalized()
        up = side.cross(d)
        up = up if up.y > 0 else -up
        r = r0 + (r1 - r0) * (i / last) ** .8
        r *= 1 + .16 * noise.noise(at * (.5 / max(.3, r0) ** .5) + V((3, 1, 7)))
        for k in range(n):
            a = 2 * pi * k / n
            q = r * (1 + .14 * noise.noise(V((cos(a) * 1.7, i * .22, sin(a) * 1.7))) + .08 * sin(4 * a + i * .3))
            q *= 1 - .1 * strips(ribs * k / n, i * .5, 1.2)[1] if ribs else 1
            points.append(at + side * (cos(a) * q) + up * (sin(a) * q * flat))
    for i in range(last):
        for k in range(n):
            a, b = i * n + k, i * n + (k + 1) % n
            tone = random.uniform(-.03, .03)
            def shade(v):
                c = sin(2 * pi * (v % n) / n)
                green_ = max(0, min(.85, moss * (c * 1.1 + .1) + moss * noise.noise(points[v] * (.9 / max(.4, r0) ** .5)) * 1.6))
                if ribs:
                    # The moss lies in patches on its back; between them the bark shows.
                    groove = strips(ribs * (v % n) / n, v // n * .5, 1.2)[1]
                    green_ = max(0, min(.9, 1.5 * c - .75 + 1.5 * noise.noise(points[v] * .8))) * (1 - .35 * groove)
                    return (tint * ((.82 + .26 * max(0, c) + tone) * (1 - .45 * groove))).lerp(scenekit.MOSS.lerp(scenekit.MOSS_LIT, max(0, c)), green_)
                return (tint * (.7 + .24 * max(0, c) + .07 * sin(v % n * 2.4) + tone)).lerp(scenekit.MOSS.lerp(scenekit.MOSS_LIT, max(0, c)), green_)
            faces.append([a, a + n, b + n, b])
            colors.append([shade(v) for v in (a, a + n, b + n, b)])
    faces.append([last * n + k for k in range(n)])
    colors.append(tint * .7)
    turn = (points[n] - points[0]).cross(points[1] - points[0]).dot(points[0] - p[0])
    module.add(points, [f[::-1] for f in faces] if turn < 0 else faces, colors)
HEART = [lin(h) for h in ("c08a58", "b57d4d", "cb9762")]
SOLIDS, LOGWOOD = [], lin("6f4a36")
def block(x, y, z, w, h, d, yaw=0.):
    SOLIDS.append(dict(x=round(x, 3), y=round(y, 3), z=round(z, 3), w=w, h=h, d=d, yaw=yaw))
def rail_block(a, b, tall=1.25, thick=.16):
    """A solid rail from one place to another, both at its foot."""
    a, b = V(a), V(b)
    d, c = b - a, (a + b) / 2
    flat = math.hypot(d.x, d.z)
    SOLIDS.append(dict(x=round(c.x, 3), y=round(c.y + tall / 2, 3), z=round(c.z, 3), w=thick, h=tall, d=round(d.length, 3), yaw=round(degrees(math.atan2(d.x, d.z)), 2), pitch=round(-degrees(math.atan2(d.y, flat)), 2)))
def crate(x, z, s, yaw, y=None):
    y = path_y(x, z) if y is None else y
    box(works, (x, y + s / 2, z), (s, s, s), yaw, tint=PLANK[1], bevel=.02)
    put = frame((x, y + s / 2, z), yaw)
    for sx in (-1, 1):
        for sz in (-1, 1):
            girder(works, put((sx * s * .47, -s / 2, sz * s * .5)), put((sx * s * .47, s / 2, sz * s * .5)), .08, .05, PLANK[0])
    for sz in (-1, 1):
        for sy in (-.42, .42):
            girder(works, put((-s / 2, sy * s, sz * s * .51)), put((s / 2, sy * s, sz * s * .51)), .08, .05, PLANK[2])
def barrel(x, z, r=.34, tall=.86):
    y = path_y(x, z)
    tube(works, (x, y, z), (x, y + tall / 2, z), r * .86, r, PLANK[0], n=10, bevel=.015, ao=.1)
    tube(works, (x, y + tall / 2, z), (x, y + tall, z), r, r * .86, PLANK[0], n=10, bevel=.015, ao=0)
    for h in (.16, .7):
        tube(works, (x, y + tall * h - .03, z), (x, y + tall * h + .03, z), r * 1.02, r * 1.02, BRASS, n=10, bevel=.006, ao=0)
def root(path, r0, r1):
    """A root as thick as a house, over the ground and into it."""
    tendril(hall, path, r0, r1, BARK_RED["wood"], n=40, moss=.42)
def platform(x, y, z, r):
    """A walk round a tree, with its rail."""
    n = 14
    for k in range(n):
        a, b = 2 * pi * k / n, 2 * pi * (k + 1) / n
        ring = [V((x + cos(t) * q, y + h, z + sin(t) * q)) for t in (a, b) for q in (r - 1.6, r) for h in (0, .18)]
        hull(hall, ring, random.choice(PLANK), bevel=.015)
        p, q = (V((x + cos(t) * (r - .1), y + .18, z + sin(t) * (r - .1))) for t in (a, b))
        tube(hall, p, p + V((0, 1, 0)), .07, .06, RAIL_WOOD[1], n=6, bevel=.01, ao=0)
        girder(hall, p + V((0, .95, 0)), q + V((0, .95, 0)), .08, .1, RAIL_WOOD[0])
        girder(hall, p + V((0, .5, 0)), q + V((0, .5, 0)), .05, .06, RAIL_WOOD[2])
        if k % 2 == 0:
            girder(hall, p - V((0, .1, 0)), V((x + cos(a) * (r - 1.5), y - 1.5, z + sin(a) * (r - 1.5))), .14, .14, TIMBER[1])
def hanging(a, b, sag):
    """A rope bridge."""
    a, b = V(a), V(b)
    side = (b - a).cross(V((0, 1, 0))).normalized() * .55
    at = lambda t: a.lerp(b, t) - V((0, sag * 4 * t * (1 - t), 0))
    n = max(6, round((b - a).length / .45))
    for k in range(n):
        p, q = at((k + .1) / n), at((k + .9) / n)
        hull(hall, [c + side * s + V((0, h, 0)) for c in (p, q) for s in (-1, 1) for h in (0, -.07)], random.choice(PLANK), bevel=0)
    for s in (-1, 1):
        for k in range(0, n, 2):
            p, q = at(k / n) + side * s, at(min(1, (k + 2) / n)) + side * s
            tube(hall, p + V((0, .95, 0)), q + V((0, .95, 0)), .035, .035, ROPE, n=5, bevel=0, ao=0)
            tube(hall, p, p + V((0, .95, 0)), .025, .025, ROPE * .85, n=4, bevel=0, ao=0)

# ---- whole stretches of the land at once ------------------------------------------------------------------------------------------

def lay_ground(module, xs, zs, mood=lambda c, x, z: c):
    """The land between these grid lines, painted; mood has the last word on a colour."""
    x, z = np.meshgrid(xs, zs)
    loose = np.where(L(L.inside, x, z) < -.7, .3, 0) * np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    rng = np.random.default_rng(60)
    x, z = np.clip(x + rng.uniform(-1, 1, x.shape) * loose, xs[0], xs[-1]), np.clip(z + rng.uniform(-1, 1, x.shape) * loose, zs[0], zs[-1])
    y, on, shore, surface = L(L.ground, x, z), L(L.inside, x, z), L(L.edge, x, z), L(L.surface, x, z)
    broad, patch, bit = land.rough(x, z, 9, 71, 2), land.rough(x, z, 3.4, 73), land.rough(x, z, .9, 77, 2)
    near = [L(L.ground, x + a, z + b) for a, b in ((1.6, 0), (-1.6, 0), (0, 1.6), (0, -1.6), (0, 0))]
    face_ = np.maximum.reduce(near) - np.minimum.reduce(near)
    n, points, index, faces, colors = len(xs), [], {}, [], []
    def corner(k, i):
        if (k, i) not in index:
            index[k, i] = len(points)
            points.append(V((x[k, i], y[k, i], z[k, i])))
        return index[k, i]
    def paint(k, i, up):
        px, py, pz = x[k, i], y[k, i], z[k, i]
        b, p, f = broad[k, i], patch[k, i], bit[k, i]
        c = TURF.lerp(TURF_LIT, max(0, min(1, .5 + p * .9 + b * .6))).lerp(LITTER, max(0, min(.8, -b * 1.5 + f * .5 - .1)))
        c = c.lerp(SOIL, .75 * (1 - smooth(0, 1.6, off_cedar(px, pz) - 2.4)))
        if up < .8:
            # Beds of rock where it is steep, with moss on every ledge.
            layer = py / .5 + b * 2
            stone_ = STONES[int(layer) % 5].lerp(STONES[(int(layer) + 1) % 5], .5 + .4 * f) * .92
            earth = SOIL.lerp(LITTER, .5 + f * .6)
            c = c.lerp(earth.lerp(stone_, smooth(1.7, 2.6, face_[k, i])), min(1, (.86 - up) * 5)).lerp(scenekit.MOSS, max(0, min(.6, p * 1.1 + .1)))
        c = c.lerp(SILT, 1 - smooth(0, .8, py - surface[k, i])) if shore[k, i] < 3 else c
        worn = smooth(-.25, .7, on[k, i] + .5 * p + .35 * f)
        if worn > 0 and up > .7:
            trail = TRAIL.lerp(WORN, max(0, min(1, on[k, i] / 2.6 - .1 + f * .5 + p * .35))).lerp(DAMP, max(0, min(.55, -b * 1.1 - .12 - f * .2)))
            trail = trail.lerp(scenekit.MOSS_LIT, max(0, min(.5, p * 1.2 - .42)))
            c = c.lerp(trail, worn)
        return mood(c, px, pz)
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            flat = abs(y[ring[0]] - y[ring[2]]) <= abs(y[ring[1]] - y[ring[3]])
            for tri in ((0, 1, 2), (0, 2, 3)) if flat else ((0, 1, 3), (1, 2, 3)):
                q = [ring[t] for t in tri]
                a, b, c = (V((x[p], y[p], z[p])) for p in q)
                up = abs((b - a).cross(c - a).normalized().y)
                tone = .86 + .15 * up + random.uniform(-.05, .05) * smooth(.9, .7, up)
                faces.append([corner(*p) for p in q])
                colors.append([paint(*p, up) * tone for p in q])
    module.add(points, faces, colors)


def outline():
    """The walkable ground's outline as closed or open chains of (x, z)."""
    field = np.maximum(L.inside, -1e3)
    links, places = {}, {}
    def cut(k0, i0, k1, i1):
        key = (k0, i0, k1, i1)
        if key not in places:
            a, b = field[k0, i0], field[k1, i1]
            t = a / (a - b)
            places[key] = (L.x[k0, i0] + (L.x[k1, i1] - L.x[k0, i0]) * t, L.z[k0, i0] + (L.z[k1, i1] - L.z[k0, i0]) * t)
        return key
    positive = field > 0
    mixed = positive[:-1, :-1].astype(int) + positive[1:, :-1] + positive[:-1, 1:] + positive[1:, 1:]
    for k, i in zip(*np.where((mixed > 0) & (mixed < 4))):
        cuts = [cut(*e) for e in ((k, i, k + 1, i), (k + 1, i, k + 1, i + 1), (k, i + 1, k + 1, i + 1), (k, i, k, i + 1)) if positive[e[0], e[1]] != positive[e[2], e[3]]]
        for a, b in zip(cuts[::2], cuts[1::2]):
            links.setdefault(a, []).append(b)
            links.setdefault(b, []).append(a)
    chains, seen = [], set()
    for start in sorted(links):
        if start in seen:
            continue
        chain, at = [start], start
        seen.add(start)
        while True:
            following = [n for n in links[at] if n not in seen]
            if not following:
                break
            at = following[0]
            seen.add(at)
            chain.append(at)
        chains.append([places[c] for c in chain] + [places[start]])
    return chains
def raise_edge(module, chains, wanted):
    """An unseen wall along the outline, wherever wanted(x, z)."""
    for chain in chains:
        # One post every half metre is as good as every cut.
        kept = chain[::2] + [chain[-1]]
        for a, b in zip(kept, kept[1:]):
            if not wanted((a[0] + b[0]) / 2, (a[1] + b[1]) / 2):
                continue
            low = min(path_y(*a), path_y(*b))
            wall = [V((p[0], low + h, p[1])) for p in (a, b) for h in (-1.4, 4.4)]
            for face in ([0, 1, 3, 2], [2, 3, 1, 0]):
                module.add(wall, [face], [WHITE])   # corners of its own for either side: Unity throws one of two faces on the same corners away

def outward(x, z):
    d = .3
    gx, gz = road_in(x + d, z) - road_in(x - d, z), road_in(x, z + d) - road_in(x, z - d)
    size = math.hypot(gx, gz) or 1
    return V((-gx / size, 0, -gz / size))


def drop_at(x, z, o):
    """How far down it goes beyond the edge here."""
    return path_y(x, z) - min(height(x + o.x * by, z + o.z * by) for by in (1.4, 2., 2.6))

def along_edge(chains, fenced, wanted):
    """Rails where fenced(x, z) and it goes down; returns where rocks belong instead: x, z, outward, how deep, whether the land is bare."""
    out = []
    for chain in chains:
        run, since = [], 0.
        def close():
            nonlocal run
            if len(run) > 1:
                fence(run)
            run = []
        for (ax, az), (bx, bz) in zip(chain, chain[1:]):
            since += math.hypot(bx - ax, bz - az)
            if on_bridge(bx, bz, .35) or not wanted(bx, bz):
                close()
                continue
            o = outward(bx, bz)
            down = drop_at(bx, bz, o)
            if down > .8 and fenced(bx, bz):
                at = V((bx + o.x * .12, path_y(bx, bz), bz + o.z * .12))
                if not run or (at - run[-1]).length > 1.75:
                    run.append(at)
                    since = 0
            else:
                close()
                if since > .85:
                    since = 0
                    rise = max(height(bx + o.x * by, bz + o.z * by) for by in (1.2, 1.8, 2.4)) - path_y(bx, bz)
                    out.append((bx, bz, o, down, down < .6 and rise < 1.6))
        close()
    return out

def brink(spots):
    """Rocks where the road ends at a drop or a bank."""
    for x, z, o, down, bare in spots:
        # What stops you is there to be seen: rocks on the brink, and at the foot of the banks. Where the land hardly rises, they close up.
        r = random.uniform(.42, .74) if down > .6 or bare else random.uniform(.25, .5)
        if down > .6 or bare or random.random() < .4:
            boulder(x + o.x * (r * .85 + .05), z + o.z * (r * .85 + .05), r, tall=random.uniform(.8, 1.1), by=.6)

def beds(x_from, x_to, z_from, z_to):
    """The gorge and the terrace are rock: long slabs lying on each other wherever the land is steep and in the picture."""
    for x0 in np.arange(x_from, x_to, 1.05):
        for z0 in np.arange(z_from, z_to, .62):
            x, z = x0 + random.uniform(-.4, .4), z0 + random.uniform(-.25, .25)
            edge, surface = stream(x, z)
            gx, gz = (height(x + .4, z) - height(x - .4, z)) / .8, (height(x, z + .4) - height(x, z - .4)) / .8
            steep = math.hypot(gx, gz)
            if not mine(x, z) or steep < 1.05 or edge < .1 or road_in(x, z) > -.55 or on_bridge(x, z, .1) or in_lodge(x, z, .2) or gz < -.35 * steep or random.random() < .12:
                continue
            wide, tall, deep = random.uniform(.9, 1.9), random.uniform(.45, .85), random.uniform(.7, 1.1)
            y = height(x, z)
            if hides(x, z, y + tall * .5):
                continue
            stone(rocks, (x, y - tall * .12, z), (wide, tall, deep), degrees(math.atan2(gx, gz)) + random.uniform(-10, 10), rough=.12, chips=random.choice((1, 2, 3)), tint=random.choice(STONES) * random.uniform(.86, 1.06),
                  moss=.62, bevel=.05, ao=.34, pitch=random.uniform(-7, 5), roll=random.uniform(-7, 7))

def spot(nearest, furthest, area):
    while True:
        x, z = random.uniform(*area[:2]), random.uniform(*area[2:])
        if nearest <= off_road(x, z) <= furthest:
            return x, z

def grow(area, much=1.):
    """Ferns, bushes, lilac and grass in (x from, x to, z from, z to), thickest beside the road."""
    for count, far, size, grow in ((520, (.3, 5), (.45, .95), "fern"), (300, (.5, 7), (.4, .95), "bush"), (150, (.3, 4), (.4, .62), "lilac"), (1500, (.05, 7), (.2, .48), "tuft"),
                                   (220, (5, 15), (.7, 1.3), "fern"), (190, (6, 18), (.8, 1.7), "bush")):
        for _ in range(int(count * much)):
            x, z = spot(*far, area)
            s = random.uniform(*size)
            if not green(x, z, s if grow != "tuft" else .05, s * .8):
                continue
            at = V((x, height(x, z) - .04, z))
            if grow == "fern":
                fern(at, s, random.randint(7, 9))
            elif grow == "bush":
                bush(at, s, SNOW if random.random() < .4 else None)
            elif grow == "lilac":
                lilac(at, s * 1.4)
            else:
                tuft(plants, at, s, random.randint(6, 10), tints=(FERN[3], FERN[2]))

def hedge(spots):
    """Bushes behind the rocks on the brink."""
    for x, z, o, down, bare in spots:
        # A hedge behind the stones, thick where the land hardly rises.
        for out in (.95, 1.75) if bare else (1.5,) if down < .6 and random.random() < .5 else ():
            s, w = random.uniform(.5, .8) * (.8 if out < 1 else 1.15), random.uniform(-.35, .35)
            q = (x + o.x * out - o.z * w, z + o.z * out + o.x * w)
            while s > .28 and not green(*q, .3, s * .85):
                s *= .8
            if s > .28:
                at = V((q[0], height(*q) - .05, q[1]))
                fern(at, s * 1.15, 9) if random.random() < .3 else bush(at, s, SNOW if random.random() < .35 else None)

def litter(area, much=1.):
    """What lies and grows on the road itself."""
    for _ in range(int(420 * much)):
        # Low grass where few feet go: the edge of the road frays.
        x, z = spot(0, 0, area)
        if road_in(x, z) < .75 and rough(x, z, .8, 4) > -.1 and not on_bridge(x, z, .5):
            tuft(plants, V((x, height(x, z) - .02, z)), random.uniform(.1, .22), random.randint(4, 7), tints=(FERN[3], FERN[2]))
    for _ in range(int(2600 * much)):
        # Fallen leaves, thicker along the edges.
        x, z = spot(0, .8, area)
        if on_bridge(x, z) or random.random() < .45 * smooth(.4, 2.2, road_in(x, z)):
            continue
        a = random.uniform(0, 2 * pi)
        leaf(plants, V((x, height(x, z) + .025, z)), V((cos(a), random.uniform(-.1, .2), sin(a))), V((-sin(a), random.uniform(-.1, .2), cos(a))), random.uniform(.05, .11), .55, random.choice(FALLEN) * random.uniform(.85, 1.1))

def feet(cedars):
    """Ferns at the foot of rocks and trees."""
    for x, z, r in list(taken):
        # Something growing at the foot of the rocks by the road.
        if off_road(x, z) < 6 and r > .4 and random.random() < .8:
            a = random.uniform(0, 2 * pi)
            q = (x + cos(a) * r * 1.05, z + sin(a) * r * 1.05)
            s = random.uniform(.4, .75)
            if green(*q, .2, s * .7):
                (fern if random.random() < .6 else bush)(V((q[0], height(*q) - .05, q[1])), s)
    for x, z in cedars:
        for _ in range(9):
            a, r = random.uniform(0, 2 * pi), random.uniform(2.75, 3.5)
            q, s = (x + cos(a) * r, z + sin(a) * r), random.uniform(.6, 1.05)
            if green(*q, .5, s * .8):
                fern(V((q[0], height(*q) - .05, q[1])), s)

def ivied():
    """Ivy over the foot of the rails, here and there."""
    for p in posts:
        if random.random() < .42:
            for _ in range(26):
                q = p + V((random.gauss(0, .22), random.uniform(-.55, .45) - abs(random.gauss(0, .1)), random.gauss(0, .22)))
                leaf(plants, q, V((1, 0, 0)), V((0, .8, -.6)), random.uniform(.05, .1), .6, random.choice(BUSH) * random.uniform(.8, 1.1))

def log_steps(lines):
    """Where the road is steep, half-logs hold the earth."""
    for line in lines:
        last, risen = None, 0.
        for (x0, z0, y0, w0), (x1, z1, y1, w1) in zip(line, line[1:]):
            d = V((x1 - x0, 0, z1 - z0))
            if d.length < 1e-6:
                continue
            slope, d = (y1 - y0) / d.length, d.normalized()
            side, at = V((d.z, 0, -d.x)), V((x0, 0, z0))
            inside = float(land.in_polygon(np.array([x0]), np.array([z0]), land.STUMP_COURT)[0])
            if slope < .17 or inside > .4 or last is not None and (at - last).length < .82:
                continue
            last, wide = at, w0 - .28
            n = 4
            for k in range(n):
                # Follows the ground across the road.
                p, q = (at + side * wide * (2 * j / n - 1) for j in (k, k + 1))
                p.y, q.y = height(p.x, p.z) + .015, height(q.x, q.z) + .015
                tube(works, p, q, .135, .135, random.choice(RAIL_WOOD) * random.uniform(.9, 1.08), n=8, bevel=.012, ao=.1)
            for w in (-1, 1):
                p = at + side * wide * w - d * .13
                p.y = height(p.x, p.z)
                tube(works, p - V((0, .3, 0)), p + V((0, .17, 0)), .06, .05, RAIL_WOOD[1], n=6, bevel=.01, ao=.1)

def flat_stones(area, wanted=lambda x, z: True, many=330):
    """Set into the road by many feet."""
    for _ in range(many):
        x, z = spot(0, 0, area)
        if road_in(x, z) < .15 or on_bridge(x, z, .4) or rough(x, z, .22, 31) < .06 or not wanted(x, z):
            continue
        r = random.uniform(.16, .42)
        n, spin, y = random.randint(5, 7), random.uniform(0, 2 * pi), height(x, z)
        rim = [V((cos(spin + 2 * pi * k / n) * r * random.uniform(.8, 1.1), 0, sin(spin + 2 * pi * k / n) * r * random.uniform(.7, .95))) for k in range(n)]
        points = [V((x + q.x * s, height(x + q.x * s, z + q.z * s) + h, z + q.z * s)) for s, h in ((1, -.12), (.86, .03)) for q in rim]
        hull(rocks, points, random.choice(STONES).lerp(WORN, .35) * random.uniform(.85, 1.02), bevel=.015, ao=.1, moss=.15)

def flown(x, z, scale):
    """Would the camera fly through a trunk here? It is 18 m south of whoever it follows, on the road or on a raft above the boom."""
    px, pz, wx, wz, _ = land.POND
    walked = (L.inside > .5) | (abs(L.x - px) < wx) & (L.z > pz - 5) & (L.z < pz + wz)
    return (walked & (abs(L.x - x) < 2.6 * scale) & (abs(L.z - z - 18) < 2.5)).sum() * L.STEP ** 2 > 1

def crown_shows(x, z, scale):
    """Leaves stay on a tree unless they would hang between the camera and the road."""
    c = np.array([x, height(x, z) + 17 * scale, z])
    on = L.inside[::6, ::6] > 0
    px, pz, py = L.x[::6, ::6][on], L.z[::6, ::6][on], L.path[::6, ::6][on] + 1
    for t in np.linspace(.25, 1.35, 14):
        if (np.sqrt((px - c[0]) ** 2 + (py + 9.94 * t - c[1]) ** 2 + (pz - 17.93 * t - c[2]) ** 2) < 9.5 * scale + 1.5).any():
            return False
    return True

def banded(module, cuts):
    """The same module in pieces from south to north, cut at these z, so that the game only draws what is near."""
    out, starts, corner = [], [], 0
    for f in module.faces:
        starts.append(corner)
        corner += len(f)
    middle = [-sum(module.verts[k][1] for k in f) / len(f) for f in module.faces]
    for i, (low, high) in enumerate(zip([-1e9] + list(cuts), list(cuts) + [1e9])):
        part, index = type(module)(f"{module.name}{i}", module.material), {}
        for f, c, z in zip(module.faces, starts, middle):
            if low <= z < high:
                for v in f:
                    if v not in index:
                        index[v] = len(part.verts)
                        part.verts.append(module.verts[v])
                part.faces.append([index[v] for v in f])
                part.colors += module.colors[c:c + len(f)]
                part.uvs += module.uvs[c:c + len(f)]
        if part.faces:
            out.append(part)
    return out
