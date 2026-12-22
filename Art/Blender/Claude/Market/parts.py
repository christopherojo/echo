"""Walls, slate roofs, doors and windows of Saltcoast, and the frame its pieces are built in. Used by build.py and goods.py."""
from scenekit import *

PAVE = [lin(h) for h in ("c9b5a1", "bda997", "d2bfab", "b3a091", "c4aea0")]
LIME = [lin(h) for h in ("f4e8d6", "ecdfca", "f8efe0")]
MAGENTA = [lin(h) for h in ("ea3f8e", "f45c9f", "d62f7d", "ff86b5")]
QUOIN = [lin(h) for h in ("dccdb6", "cfbfa8", "e6d9c4", "c5b5a2")]
SLATE = [lin(h) for h in ("4f6fb0", "5f80c0", "45629f", "6e8fca", "3f5a94")]
NAVY, SAIL, DOOR = lin("2f4f9c"), lin("f3e9d6"), lin("3c62a8")
CLAY, SALT, ICE = lin("c06a45"), lin("fbf8f6"), lin("dcecf5")
SILVER, BACK, WICKER = lin("cfd9e2"), lin("6b8299"), [lin("c9a064"), lin("b0864e")]
DARK, SACK = lin("37343f"), lin("d8c19a")
WATER_LEVEL = -1.5

class Spot:
    """Builds in a piece's own frame."""
    def __init__(self, module, at=(0, 0, 0), yaw=0.):
        self.m, self.put, self.yaw = module, frame(at, yaw), yaw
    def box(self, p, size, tint, turn=0., **kw):
        box(self.m, self.put(p), size, self.yaw + turn, tint=tint, **kw)
    def stone(self, p, size, turn=0., **kw):
        stone(self.m, self.put(p), size, self.yaw + turn, **kw)
    def tube(self, a, b, ra, rb, tint, **kw):
        tube(self.m, self.put(a), self.put(b), ra, rb, tint, **kw)
    def pole(self, a, b, r, tint=None):
        pole(self.m, self.put(a), self.put(b), r, tint)
    def tie(self, p, axis, r, turns=3):
        lashing(self.m, self.put(p), self.put(axis) - self.put((0, 0, 0)), r, turns)
    def hull(self, points, tint, **kw):
        hull(self.m, [self.put(p) for p in points], tint, **kw)
    def lump(self, p, r, tint, **kw):
        lump(self.m, self.put(p), r, tint, **kw)
    def rope(self, a, b, sag, r=.022, steps=7, tint=ROPE):
        a, b = V(a), V(b)
        at = lambda t: a.lerp(b, t) - V((0, sag * 4 * t * (1 - t), 0))
        for k in range(steps):
            self.tube(at(k / steps), at((k + 1.06) / steps), r, r, tint * (.92 if k % 2 else 1.04), n=5, bevel=0, ao=0)
    def coil(self, c, r, thick, n):
        """One turn of rope lying flat."""
        for k in range(n):
            p, q = (V(c) + V((cos(a) * r, 0, sin(a) * r)) for a in (2 * pi * k / n, 2 * pi * (k + 1.08) / n))
            self.tube(p, q, thick, thick, ROPE * random.uniform(.86, 1.05), n=6, bevel=0, ao=.12)

def plaster(spot, start, right, wide, tall, tint=LIME[0]):
    """Hand-laid limewash: a wall seen from outside, running to the viewer's right; tall may be a function of the distance along."""
    start, right = V(start), V(right).normalized()
    out = right.cross(V((0, 1, 0)))
    out = out if out.dot(V((0, 0, -1)) if abs(right.x) > .5 else V((-1, 0, 0))) > 0 else -out   # fronts face -z, ends face -x
    top = tall if callable(tall) else lambda s: tall
    nx, ny = 2 * max(1, round(wide / 1.1)), max(1, round(max(top(wide * k / 8) for k in range(9)) / .5))
    points, tints = [], []
    for i in range(nx + 1):
        for j in range(ny + 1):
            s, y = wide * i / nx, top(wide * i / nx) * j / ny
            p = start + right * s + V((0, y, 0))
            w = spot.put(p)
            n = noise.noise(V((w.x * .7, w.y * .9, w.z * .7)))
            inner = 0 < i < nx and 0 < j < ny
            points.append(spot.put(p + out * (.035 * noise.noise(w * 1.3) if inner else 0)))
            stain = max(0, .55 - y) * .5 + max(0, n - .1) * .35
            tints.append(tint.lerp(QUOIN[1], min(.8, stain * 1.5)) * (.95 + n * .08))
    m = ny + 1
    faces = [[i * m + j, i * m + j + 1, (i + 1) * m + j + 1, (i + 1) * m + j] for i in range(nx) for j in range(ny)]
    spot.m.add(points, faces, [[tints[k] for k in f] for f in faces])

def bare(spot, start, right, places):
    """Where the limewash has come off: a few stones showing, a finger proud."""
    start, right = V(start), V(right).normalized()
    yaw = degrees(math.atan2(right.x, right.z)) - 90
    for s, y in places:
        for level in range(random.randint(2, 3)):
            at = s + random.uniform(-.2, .1)
            for _ in range(random.randint(1, 3)):
                w = random.uniform(.32, .6)
                spot.stone(start + right * (at + w / 2) + V((0, y + level * .27, 0)), (w * .95, .25, .09), yaw, rough=.02, chips=random.choice((0, 1)), tint=random.choice(QUOIN) * .97, bevel=.02, ao=.1)
                at += w

def quoins(spot, x, z, tall):
    y, k = 0, 0
    while y < tall - .15:
        h = random.uniform(.32, .44)
        spot.stone((x, y + h / 2, z), (.52 if k % 2 else .40, h * .96, .40 if k % 2 else .52), rough=.02, chips=random.choice((0, 0, 1)), tint=random.choice(QUOIN), bevel=.025, ao=.1)
        y += h
        k += 1

def slates(spot, a, b, drop, rows, across=.46, tints=SLATE):
    """Overlapping slates with cut corners on one roof slope: ridge from a to b, drop from the ridge to the eave."""
    a, b, drop = V(a), V(b), V(drop)
    along, length = (b - a).normalized(), (b - a).length
    count = max(2, round(length / across))
    step, up = length / count, along.cross(drop).normalized()
    up = up if up.y > 0 else -up
    for r in range(rows):
        shift = .5 if r % 2 else 0
        for c in range(count + (1 if shift else 0)):
            lo, hi = max(0, (c - shift) * step), min(length, (c - shift + 1) * step)
            if hi - lo < .1:
                continue
            t0, t1 = r / rows, min(1.03, (r + 1.22 + random.uniform(-.03, .05)) / rows)
            cut, gap, lift = min(.09, (hi - lo) * .3), .012, random.uniform(0, .018)
            rim = [(lo + gap, t0), (hi - gap, t0), (hi - gap, t1 - .22 / rows), (hi - cut, t1), (lo + cut, t1), (lo + gap, t1 - .22 / rows)]
            spot.hull([a + along * s + drop * t + up * (.035 + (.075 + lift) * (t - t0) / (t1 - t0) - thick) for s, t in rim for thick in (0, .05)], random.choice(tints) * random.uniform(.92, 1.08), bevel=0, ao=0, jitter=.05)

def ridge(spot, a, b, r=.13, tint=SLATE[3]):
    a, b = V(a), V(b)
    count = max(2, round((b - a).length / .5))
    for k in range(count):
        spot.tube(a.lerp(b, k / count), a.lerp(b, (k + 1.08) / count), r * 1.06, r, tint * random.uniform(.92, 1.06), n=8, bevel=.015, ao=.1)

def surround(spot, x, y, wide, tall, arch=True, thick=.24):
    """Dressed stones round an opening on a front."""
    spring = tall - wide / 2 if arch else tall
    for side in (-1, 1):
        at, k = y, 0
        while at < y + spring - .05:
            h = min(random.uniform(.30, .42), y + spring - at)
            w = thick * (1.25 if k % 2 else .95)
            spot.stone((x + side * (wide / 2 + w / 2), at + h / 2, 0), (w, h * .96, .2), rough=.015, chips=0, tint=random.choice(QUOIN) * 1.03, bevel=.02, ao=.08)
            at += h
            k += 1
    if arch:
        for k in range(9):
            a0, a1 = pi * k / 9 + .015, pi * (k + 1) / 9 - .015
            spot.hull([V((x + cos(a) * r, y + spring + sin(a) * r, dz)) for a in (a0, a1) for r in (wide / 2, wide / 2 + thick * (1.2 if k == 4 else 1)) for dz in (-.11, .1)], random.choice(QUOIN) * 1.03, bevel=.018, ao=0)
    else:
        spot.stone((x, y + tall + .12, 0), (wide + thick * 2.3, .24, .22), rough=.015, chips=0, tint=QUOIN[2], bevel=.02, ao=0)

def door(spot, x, wide, tall, tint=DOOR):
    surround(spot, x, 0, wide, tall)
    spring, planks = tall - wide / 2, 5
    top = lambda s: spring + math.sqrt(max(0, (wide / 2) ** 2 - s * s))
    for k in range(planks):
        s0, s1 = -wide / 2 + wide * k / planks + .008, -wide / 2 + wide * (k + 1) / planks - .008
        spot.hull([V((x + s, h, dz)) for s in (s0, s1, (s0 + s1) / 2) for h in (0, top(s)) for dz in (-.05, .04)], tint * random.uniform(.88, 1.08), bevel=.01, ao=.15)
    for h in (.45, spring - .1):
        spot.box((x - wide * .06, h, -.07), (wide * .8, .07, .03), IRON, bevel=.006, ao=0)
    spot.tube((x + wide * .3, tall * .45, -.06), (x + wide * .3, tall * .45, -.12), .05, .05, BRASS, n=8, bevel=.008, ao=0)
    spot.stone((x, -.02, -.22), (wide + .5, .16, .5), rough=.02, chips=1, tint=QUOIN[0], bevel=.02)

def window(spot, x, y, wide=.62, tall=.86, shutters=True, box_=False):
    spot.box((x, y, -.005), (wide, tall, .05), DARK, bevel=0, ao=0)
    surround(spot, x, y - tall / 2, wide, tall, arch=False, thick=.12)
    spot.stone((x, y - tall / 2 - .06, -.05), (wide + .36, .12, .26), rough=.012, chips=0, tint=QUOIN[2], bevel=.015, ao=0)
    spot.box((x, y, -.045), (.04, tall, .03), TIMBER[0], bevel=0, ao=0)
    spot.box((x, y + .05, -.045), (wide, .04, .03), TIMBER[0], bevel=0, ao=0)
    for side in (-1, 1) if shutters else ():
        c = x + side * (wide / 2 + .12 + wide * .27)
        spot.box((c, y, -.06), (wide * .52, tall + .06, .05), DOOR, bevel=.01, ao=.1)
        for k in range(5):
            spot.box((c, y - tall * .38 + k * tall * .19, -.092), (wide * .40, .035, .02), DOOR * 1.35, bevel=0, ao=0)
    if box_:
        spot.box((x, y - tall / 2 - .18, -.2), (wide + .3, .2, .26), TIMBER[0], bevel=.015)

def lantern(spot, x, y):
    spot.pole((x, y + .38, 0), (x, y + .42, -.38), .022, IRON)
    for h0, h1, r0, r1, tint in ((.40, .30, .012, .012, IRON), (.30, .20, .035, .13, IRON), (.20, -.06, .10, .075, lin("ffd98a")), (-.06, -.10, .10, .08, IRON)):
        spot.tube((x, y + h0, -.34), (x, y + h1, -.34), r0, r1, tint, n=6, bevel=0, ao=0)

def shop(module, at, wide, deep, eaves, lift, turned=False, chimney=None, yaw=-90):
    """A building seen from its front, local x along it and local z into it. Ridge along the front, or across it if turned.
    As the shops stand (yaw -90) x runs north and z west."""
    s = Spot(module, at, yaw)
    over = .30
    s.box((wide / 2, eaves / 2 - .05, deep / 2 + .02), (wide - .08, eaves, deep - .1), LIME[1] * .9, bevel=0, ao=0)
    peak = eaves + lift
    if turned:
        plaster(s, (0, 0, 0), (1, 0, 0), wide, lambda q: eaves + lift * (1 - abs(q / wide * 2 - 1)))
        plaster(s, (0, 0, deep), (0, 0, -1), deep, eaves)
        s.hull([V((x, y, q)) for q in (.05, deep) for x, y in ((.03, eaves - .1), (wide - .03, eaves - .1), (wide / 2, peak - .05))], LIME[1] * .9, bevel=0, ao=0)
        for side in (-1, 1):
            slates(s, (wide / 2, peak + .02, -over), (wide / 2, peak + .02, deep), ((wide / 2 + over) * side, -lift * (1 + 2 * over / wide), 0), 7)
        ridge(s, (wide / 2, peak + .12, -over), (wide / 2, peak + .12, deep))
    else:
        plaster(s, (0, 0, 0), (1, 0, 0), wide, eaves)
        plaster(s, (0, 0, deep), (0, 0, -1), deep, lambda q: eaves + lift * (1 - abs(q / deep * 2 - 1)))
        s.hull([V((q, y, z_)) for q in (.05, wide - .05) for z_, y in ((.03, eaves - .1), (deep - .03, eaves - .1), (deep / 2, peak - .05))], LIME[1] * .9, bevel=0, ao=0)
        slates(s, (-over, peak + .02, deep / 2), (wide + over * .4, peak + .02, deep / 2), (0, -lift * (1 + 2 * over / deep), -(deep / 2 + over)), 8)
        s.hull([V((q, y - d, z_)) for q in (-over, wide + over * .4) for z_, y in ((deep / 2, peak + .03), (deep + over, eaves - lift * 2 * over / deep)) for d in (0, .1)], SLATE[2], bevel=0, ao=0)
        ridge(s, (-over, peak + .12, deep / 2), (wide + over * .4, peak + .12, deep / 2))
    quoins(s, .12, .12, eaves)
    quoins(s, wide - .12, .1, eaves)
    at = .5
    while at < wide - .5:
        w = random.uniform(.5, .85)
        s.stone((at + w / 2, .16, .02), (w * .97, .36, .24), rough=.02, chips=random.choice((0, 1)), tint=random.choice(QUOIN) * .94, moss=.12, bevel=.025)
        at += w
    if chimney:
        x, d = chimney
        base = eaves + lift * (1 - abs(d / deep * 2 - 1))
        s.box((x, base + .45, d), (.62, 1.5, .62), LIME[0], bevel=.04, ao=.12)
        s.stone((x, base + 1.24, d), (.80, .16, .80), rough=.015, chips=0, tint=QUOIN[2], bevel=.025, ao=0)
        s.box((x, base + 1.34, d), (.42, .1, .42), DARK, bevel=0, ao=0)
    return s

def disc(spot, c, r, z, tint, deep=.12, n=28, **kw):
    """A round plate facing -z."""
    spot.hull(ring_points(V(c) + V((0, 0, z)), V(c) + V((0, 0, z - deep)), r, r * .985, n), tint, **{"bevel": .02, "ao": 0, **kw})

def vee(spot, c, size, z, tint):
    """The town's mark."""
    for side in (-1, 1):
        a, b = V(c) + V((side * size * .55, size * .52, z)), V(c) + V((0, -size * .58, z))
        w = size * .15
        spot.hull([p + V((dx, 0, dz)) for p in (a, b) for dx in (-w, w) for dz in (0, -.06)], tint, bevel=.008, ao=0)
        spot.box((c[0] + side * size * .55, c[1] + size * .54, c[2] + z - .03), (size * .5, size * .12, .06), tint, bevel=.008, ao=0)
