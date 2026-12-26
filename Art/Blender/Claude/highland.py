"""What Highmarch's mountains are made of: rock in beds with snow on it, paved roads, walls with lamps, banners, pines, far keeps
and cloud. First written in HighmarchLand/build.py, which still has its own copy; used by BuriedPassLand.

A land gives it its own ground first, with settle(): the lookups inside_at, path_at, ground_at, patch_at, fine_at and built_at
(x, z), free(x, z, by), aired(colour, x, z), and the modules cliffs, stones, plants, lights, far, clouds. bedrock() is made from cliffs.
"""
from scenekit import *
from landkit import *

def settle(**names):
    globals().update(names)
    globals()["bedrock"], globals()["distant"] = Bedrock(), Distant()

bpy.ops.wm.read_factory_settings(use_empty=True)

def _ball(subdivisions):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=subdivisions, radius=1)
    o = bpy.context.object
    shape = [V((v.co.x, v.co.z, v.co.y)) for v in o.data.vertices], [list(f.vertices)[::-1] for f in o.data.polygons]
    bpy.data.objects.remove(o)
    return shape
BALL, SMALL = _ball(3), _ball(2)

class Soft(Module):
    def build(self):
        o = super().build()
        o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
        return o
clamp = lambda v, a=0., b=1.: max(a, min(b, v))

def hides(x, z, top, inside_at=None):
    """Whether something this tall would stand between the camera (looking north, 50 degrees down) and somebody walking."""
    inside_at = inside_at or globals()["inside_at"]
    return any(inside_at(x + side, z + back) > 0 and top - path_at(x + side, z + back) > back * 1.19 + .5 for back in np.arange(.4, 14, .5) for side in (-.8, 0, .8))

def outward(x, z):
    d = .25
    a, b = inside_at(x + d, z) - inside_at(x - d, z), inside_at(x, z + d) - inside_at(x, z - d)
    size = math.hypot(a, b) or 1
    return -a / size, -b / size
CRAG = [lin(h) for h in ("747186", "8b8799", "656279", "9b96a5", "7f7a8c")]
WARM, DEEP = lin("978575"), lin("454560")
SNOW, SNOW_BLUE, PACKED, GROUT = lin("e3eaf6"), lin("9fb7e0"), lin("b9c6df"), lin("77738a")
MIST = lin("b9cfee")
PAVE = [lin(h) for h in ("968e92", "867f88", "a59c9b", "7b7583", "9c928b")]
MASON = [lin(h) for h in ("8f8890", "7f7986", "9f9798", "767080", "968c88")]
ICE = [lin(h) for h in ("a9d3e8", "8fc3e0", "c4e4f0", "7db4d8")]
CRIMSON, CRIMSON_DARK, GOLD, GOLD_LIT, TILE = lin("a32f3f"), lin("71202f"), lin("d3a04a"), lin("f3cb78"), [lin(h) for h in ("4b5068", "575c76", "414559")]
LAMP = lin("ffd58a")
CHILL, SECTION, FROST = lin("4a6ea8"), lin("232b4c"), lin("8fb2de")
NEEDLE = [lin(h) for h in ("3f6156", "4a6e5c", "35544e", "557861")]

def rock_at(x, y, z, bit=0.):
    """The mountain's rock: grey beds that lie the same way in the ground and in every stone broken from it."""
    patch = patch_at(x, z)
    layer = y / 1.9 + patch * 1.6 + .5 * noise.noise(V((x * .35, y * .5, z * .35)))
    t = layer - math.floor(layer)
    k = int(math.floor(layer))
    c = CRAG[k % 5].lerp(CRAG[(k + 1) % 5], clamp((t - .6) / .4))
    c = c.lerp(WARM, clamp(patch * .9 - .1 + bit * .25, 0, .5))
    streak = noise.noise(V((x * 1.4, y * .16, z * 1.4)))
    c = c.lerp(DEEP, clamp(.35 * streak + .1 - bit * .15, 0, .4))
    return c

def snow_at(x, z, y=None):
    # The wind has combed it: long low ridges, lit on one side.
    comb = sin((x * .8 + z * .45) * 2.1 + 2.6 * noise.noise(V((x * .16, 1, z * .16))) * 2) * (.5 + .5 * noise.noise(V((x * .1, 5, z * .1))))
    return SNOW.lerp(SNOW_BLUE, clamp(.3 + patch_at(x, z) * .75 - fine_at(x, z) * .45 + .26 * comb))

class Bedrock:
    """Stones in the mountain's own colours, with snow on what faces the sky: what is painted on them is only light and shade."""
    def __init__(self, module=None, snow=.8):
        self.module, self.snow = module or cliffs, snow
    def add(self, points, faces, colors, uvs=None):
        points, out = [V(p) for p in points], []
        for f, c in zip(faces, colors):
            up = (points[f[1]] - points[f[0]]).cross(points[f[2]] - points[f[0]]).normalized().y
            row = []
            for k, i in enumerate(f):
                p, shade = points[i], (c[k] if isinstance(c, list) else c)
                tint = rock_at(p.x, p.y, p.z)
                if up > self.snow:
                    tint, shade = snow_at(p.x, p.z, p.y), shade.lerp(V((1, 1, 1)), .6)
                row.append(V((tint.x * shade.x, tint.y * shade.y, tint.z * shade.z)))
            out.append(row)
        self.module.add(points, faces, out)
PLAIN = V((1, 1, 1))

def rock(at, size, yaw=0., pitch=0., roll=0., n=16, flat=.8, into=None, **kw):
    """A piece of the mountain: neither box nor ball."""
    put, points = frame(at, yaw, pitch, roll), []
    for _ in range(n):
        d = V([random.gauss(0, 1) for _ in range(3)]).normalized()
        p = V([math.copysign(abs(c) ** .5, c) for c in d]) * random.uniform(.84, 1.06)
        if abs(p.y) > flat:
            p.y = math.copysign(flat + random.uniform(0, .08), p.y)
        points.append(put(V((p.x * size[0] / 2, p.y / flat * size[1] / 2, p.z * size[2] / 2))))
    hull(into or bedrock, points, PLAIN, **{**dict(bevel=.07, ao=.24, jitter=.05, edge=.08), **kw})

def sheet(module, rows, paint, toward):
    """A curved surface through rows of points; every face is turned to look the way toward(centre) says."""
    n, points = len(rows[0]), [V(p) for r in rows for p in r]
    faces, colors = [], []
    for k in range(len(rows) - 1):
        for i in range(n - 1):
            f = [k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1]
            a, b, c, d = (points[j] for j in f)
            normal = (c - a).cross(d - b)
            if normal.dot(toward((a + b + c + d) / 4)) < 0:
                f = f[::-1]
            faces.append(f)
            colors.append([paint(points[j]) for j in f])
    module.add(points, faces, colors)

def across(a, b, r):
    """The unit vectors along a line and to its left, and corners r to each side of its ends."""
    d = V((b[0] - a[0], 0, b[1] - a[1]))
    d.normalize()
    return d, V((-d.z, 0, d.x))
near_rect = lambda x, z, r, by: r[0] - by <= x <= r[1] + by and r[2] - by <= z <= r[3] + by

def crags(x0, x1, z0, z1, first, last, surface, y_at, inside_at, wanted, into):
    """Slabs of the mountain's own rock standing in its steep faces, bed above bed."""
    cx_, cz_ = np.arange(x0, x1, .5), np.arange(z0, z1, .5)
    face, level = surface(*np.meshgrid(cx_, cz_)), first
    while level < last:
        bed, here = random.uniform(3., 5.2), []
        for a, b in contour(face - level, cx_, cz_):
            x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
            if not wanted(x, z):
                continue
            gx_, gz_ = y_at(x + .6, z) - y_at(x - .6, z), y_at(x, z + .6) - y_at(x, z - .6)
            steep = math.hypot(gx_, gz_) / 1.2
            # The camera never sees a face that looks north.
            if steep < 1.05 or gz_ < -.55 * math.hypot(gx_, gz_):
                continue
            w = random.choice((random.uniform(1.8, 3), random.uniform(2.8, 4.8), random.uniform(4, 6.5)))
            if any(math.hypot(x - p, z - q) < (w + r) * .46 for p, q, r in here) or noise.noise(V((x * .15, level, z * .15))) > .22:
                continue
            nx, nz = -gx_ / steep / 1.2, -gz_ / steep / 1.2
            deep, tall = random.uniform(1.8, 3.2), bed * random.uniform(1.25, 1.9)
            back = deep * .5 - random.uniform(.1, .7)
            while back < deep and inside_at(x + nx * (deep / 2 - back), z + nz * (deep / 2 - back)) > -.45:
                back += .15
            cx, cz, cy = x - nx * back, z - nz * back, level + bed * .5 + random.uniform(-.4, .4)
            if any(inside_at(cx - nz * w * s + nx * deep * f, cz + nx * w * s + nz * deep * f) > -.3 for s in (-.5, -.25, 0, .25, .5) for f in (-.5, 0, .5)):
                continue
            if hides(cx, cz, cy + tall / 2, inside_at) or not free(cx, cz):
                continue
            here.append((x, z, w))
            rock((cx, cy, cz), (w, tall, deep), degrees(math.atan2(nx, nz)) + random.uniform(-14, 14), random.uniform(-7, 5), random.uniform(-8, 8), n=random.choice((13, 16, 20)), into=into)
        level += bed

def drift(x, z, r, tall, y=None):
    """A soft heap of snow."""
    y = ground_at(x, z) if y is None else y
    rows = [[(x + cos(a) * r * s * (1 + .18 * noise.noise(V((cos(a) * 2 + x, z, sin(a) * 2)))), y - .15 + (tall + .15) * (1 - s * s) ** .8, z + sin(a) * r * s * (1 + .18 * noise.noise(V((cos(a) * 2 + x, z, sin(a) * 2)))))
             for a in np.linspace(0, 2 * pi, 12)] for s in (1, .8, .5, .22, .01)]
    light, dark = SNOW, SNOW_BLUE
    sheet(cliffs, rows, lambda p: light.lerp(dark, clamp(1 - (p.y - y) / max(tall, .1)) * .7), lambda c: V((0, 1, 0)))

def cut(poly, across_, size, askew=10):
    """Like scenekit's paving, but gives the stones back."""
    if area(poly) < random.uniform(*size):
        return [poly]
    turn = radians(random.uniform(-askew, askew)) + across_
    n = (cos(turn), sin(turn))
    reach = [p[0] * n[0] + p[1] * n[1] for p in poly]
    d, out = min(reach) + (max(reach) - min(reach)) * random.uniform(.38, .62), []
    for half in (clip(poly, n, d), clip(poly, (-n[0], -n[1]), -d)):
        if len(half) >= 3 and area(half) > .03:
            along = [p[0] * cos(across_) + p[1] * sin(across_) for p in half]
            other = [-p[0] * sin(across_) + p[1] * cos(across_) for p in half]
            out += cut(half, across_ if max(along) - min(along) > (max(other) - min(other)) * 1.1 else across_ + pi / 2, size, askew)
    return out

def snowed(tint, x, z, most=.95):
    """Stone with snow blown over it: thick at the road's edge, thin where people walk."""
    return tint.lerp(SNOW, clamp(1.05 - inside_at(x, z) / .95 + fine_at(x, z) * .9 + patch_at(x, z) * .5, 0, most))
laid = set()

def road(poly, along, size=(.5, 1.5), keep=-.3):
    if area(poly) < 0:
        poly = poly[::-1]
    for piece in cut(poly, along, size):
        cx, cz = sum(p[0] for p in piece) / len(piece), sum(p[1] for p in piece) / len(piece)
        spot = (round(cx * 1.6), round(cz * 1.6))
        if spot in laid or noise.noise(V((cx * .33, 7, cz * .33))) < keep or inside_at(cx, cz) < .2 or built_at(cx, cz) < .1:
            continue
        loop = inset(piece, random.uniform(.025, .05))
        if len(loop) < 3 or area(loop) < .06:
            continue
        laid.add(spot)
        up = random.uniform(.012, .03)
        hull(stones, [V((p, ground_at(p, q) + h, q)) for p, q in loop for h in (up, -.12)], snowed(random.choice(PAVE), cx, cz), bevel=.025, ao=.06, jitter=.05)

def beside(p, q, r, side):
    dx, dz = q[0] - p[0], q[1] - p[1]
    size = math.hypot(dx, dz) or 1
    return p[0] - dz / size * r * side, p[1] + dx / size * r * side

def steps(nodes, tread=.44, long=(.8, 1.7)):
    """Treads laid wherever the way is steep enough to need them; flags where it isn't."""
    line = curve(nodes, .11)
    since = tread
    for p, q in zip(line[:-1], line[1:]):
        since += math.hypot(q[0] - p[0], q[1] - p[1])
        if since < tread or built_at(p[0], p[1]) < .2:
            continue
        since = 0
        slope = (q[2] - p[2]) / (math.hypot(q[0] - p[0], q[1] - p[1]) or 1)
        yaw, w, s = degrees(math.atan2(q[0] - p[0], q[1] - p[1])), p[3] * .97, None
        s = -w
        while s < w - .15:
            wide = min(random.uniform(*long), w - s)
            x, z = beside(p, q, s + wide / 2, -1)
            stone(stones, (x, path_at(x, z) - .13 + .03 * (abs(slope) > .12), z), (wide * .975, .3, tread * 1.06), yaw + random.uniform(-.8, .8), rough=.02, chips=random.choice((0, 1, 1, 2)),
                  tint=snowed(random.choice(PAVE), x, z, .9), bevel=.03, ao=.3)
            s += wide

def lamp(x, y, z, s=1., heart=None):
    """A stone post with a lantern: brass cage, a lit heart, a little swept roof."""
    stone(stones, (x, y + .45 * s, z), (.62 * s, .95 * s, .62 * s), random.uniform(-2, 2), rough=.03, chips=2, tint=random.choice(MASON), bevel=.04)
    stone(stones, (x, y + .98 * s, z), (.78 * s, .14 * s, .78 * s), rough=.015, chips=1, tint=random.choice(MASON), bevel=.03)
    lump(heart or lights, (x, y + 1.33 * s, z), .2 * s, LAMP, squash=1.2, n=9, bevel=0, ao=0, jitter=0)
    for dx in (-1, 1):
        for dz in (-1, 1):
            tube(stones, (x + dx * .2 * s, y + 1.03 * s, z + dz * .2 * s), (x + dx * .2 * s, y + 1.62 * s, z + dz * .2 * s), .03 * s, .03 * s, GOLD, n=5, bevel=0, ao=0)
    roof(stones, (x, y + 1.6 * s, z), .3 * s, .3 * s, .3 * s, .2 * s, .07 * s, .03 * s, steps_=3, sides=2, snow=.55)

def roof(module, c, w, d, h, out, lift, ridge, steps_=7, sides=6, snow=.3, tints=TILE, eave=CRIMSON_DARK):
    """A hipped roof that sweeps up at its corners, tiled, with snow lying on its upper half."""
    x, y, z = c
    rows = []
    def ring(t, drop=0.):
        hx, hz = (w / 2 + out) * (1 - t) + ridge * t, (d / 2 + out) * (1 - t) + .06 * t
        loop = []
        for sx, sz, tx, tz in ((-1, -1, 1, 0), (1, -1, 0, 1), (1, 1, -1, 0), (-1, 1, 0, -1)):
            for i in range(sides):
                s = i / sides
                px, pz = sx * hx + tx * 2 * hx * s, sz * hz + tz * 2 * hz * s
                loop.append(V((x + px, y - drop + h * t ** 1.45 + lift * abs(2 * s - 1) ** 3 * (1 - t) ** 2, z + pz)))
        return loop + [loop[0]]
    for i in range(steps_ + 1):
        rows.append(ring(i / steps_))
    def tiled(p):
        t = clamp((p.y - y) / h) ** (1 / 1.45)
        c_ = tints[int(t * steps_ * 2 + .5) % len(tints)]
        return c_.lerp(SNOW, clamp((t - snow + .5 * noise.noise(V((p.x * .5, p.y, p.z * .5)))) * 5, 0, .96))
    sheet(module, rows, tiled, lambda m: V((0, 1, 0)))
    sheet(module, [ring(0, .02), ring(0, max(.05, h * .09))], lambda p: eave, lambda m: V((m.x - x, 0, m.z - z)))
    sheet(module, [ring(0, max(.05, h * .09)), ring(.35, max(.05, h * .42))], lambda p: eave * .6, lambda m: V((0, -1, 0)))

def masonry(line, low, parapet=.62, gap=5.2, lamps=2, closed=False, facing=None):
    """A wall under and along a line of (x, z): courses down to the rock, a parapet above, posts, and a lamp on some."""
    pts = [V((p[0], 0, p[1])) for p in line]
    lengths = np.cumsum([0] + [(b - a).length for a, b in zip(pts, pts[1:])])
    def at(s):
        i = min(int(np.searchsorted(lengths, s, "right")) - 1, len(pts) - 2)
        i = max(i, 0)
        a, b = pts[i], pts[i + 1]
        return a.lerp(b, (s - lengths[i]) / max(lengths[i + 1] - lengths[i], 1e-6)), (b - a).normalized()
    total, post, count_ = lengths[-1], gap * .4, 0
    def usable(p):
        ox, oz = outward(p.x, p.z)
        return -.55 < inside_at(p.x, p.z) < .5 and inside_at(p.x + ox * 1.1, p.z + oz * 1.1) < -.3 and free(p.x, p.z), ox, oz
    for course in range(-1, low):
        s = random.uniform(-.5, 0)
        while s < total:
            wide = random.uniform(.75, 1.5)
            p, d = at(clamp(s + wide / 2, 0, total))
            s += wide
            ok, ox, oz = usable(p)
            if not ok:
                continue
            top = path_at(p.x - ox * .3, p.z - oz * .3)
            beyond = ground_at(p.x + ox * 1.5, p.z + oz * 1.5)
            yaw = degrees(math.atan2(d.x, d.z)) + 90
            if course < 0:
                if beyond > top + .9:
                    continue          # the mountain itself is the wall here
                stone(stones, (p.x + ox * .2, top + parapet / 2 - .05, p.z + oz * .2), (wide * .98, parapet + .1, .5), yaw + random.uniform(-1, 1), rough=.03, chips=random.choice((1, 1, 2)), tint=random.choice(MASON), bevel=.04)
                stone(stones, (p.x + ox * .2, top + parapet + .06, p.z + oz * .2), (wide * 1.0, .14, .62), yaw, rough=.03, chips=1, tint=SNOW.lerp(SNOW_BLUE, random.uniform(0, .4)), bevel=.04, ao=.1)
            else:
                y = top - .3 - course * .56
                if y + .3 < beyond - .3:
                    continue
                out = .26 + course * .055
                stone(stones, (p.x + ox * out, y, p.z + oz * out), (wide * .985, .55, .7), yaw + random.uniform(-1, 1), rough=.035, chips=random.choice((0, 1, 1, 2)), tint=random.choice(MASON).lerp(DEEP, min(.35, course * .035)), bevel=.045, ao=.2)
    while post < total:
        p, d = at(post)
        ok, ox, oz = usable(p)
        if ok and ground_at(p.x + ox * 1.5, p.z + oz * 1.5) < path_at(p.x, p.z) + .9:
            y, count_ = path_at(p.x - ox * .2, p.z - oz * .2), count_ + 1
            if lamps and count_ % lamps == 0:
                lamp(p.x + ox * .22, y - .02, p.z + oz * .22, 1.12)
            else:
                stone(stones, (p.x + ox * .22, y + .5, p.z + oz * .22), (.72, 1.15, .72), degrees(math.atan2(d.x, d.z)), rough=.03, chips=2, tint=random.choice(MASON), bevel=.05)
                stone(stones, (p.x + ox * .22, y + 1.13, p.z + oz * .22), (.86, .18, .86), degrees(math.atan2(d.x, d.z)), rough=.03, chips=1, tint=SNOW, bevel=.05, ao=.1)
        post += gap

def sides(nodes, first=0, last=None):
    line = curve(nodes)[first:last]
    return [[beside(p, q, p[3], side) for p, q in zip(line[:-1], line[1:])] for side in (1, -1)]
circle = lambda x, z, r, a=0., b=360.: [(x + cos(radians(t)) * r, z + sin(radians(t)) * r) for t in np.arange(a, b + 1, 5)]

def rope(a, b, sag, r=.035, n=6):
    line = [V(a).lerp(V(b), t) - V((0, sag * 4 * t * (1 - t), 0)) for t in np.linspace(0, 1, n + 1)]
    for p, q in zip(line, line[1:]):
        tube(stones, p, q, r, r, ROPE, n=5, bevel=0, ao=0)

def emblem(module, at, right, s, tint=GOLD_LIT, out=V((0, 0, -.03))):
    """Highmarch's branching line, sewn on."""
    up = V((0, 1, 0))
    for p, q in (((0, -1), (0, .9)), ((0, -.35), (-.42, .1)), ((-.42, .1), (-.42, .62)), ((0, -.05), (.42, .35)), ((.42, .35), (.42, .8)), ((0, -.7), (.3, -.4)), ((.3, -.4), (.3, -.05))):
        a, b = (at + right * u[0] * s + up * u[1] * s + out for u in (p, q))
        d = (b - a).normalized()
        n = d.cross(right.cross(up)).normalized() * s * .055
        module.add([a - n, a + n, b + n, b - n] * 2, [[3, 2, 1, 0], [4, 5, 6, 7]], [tint, tint])   # each side has its own points, or Blender keeps only one

def banner(x, y, z, tall=4.6, wide=1.05, yaw=0., cloth=CRIMSON, foot=True, streamer=True):
    right, away = V((cos(radians(yaw)), 0, -sin(radians(yaw)))), V((sin(radians(yaw)), 0, cos(radians(yaw))))
    at = V((x, y, z))
    if foot:
        stone(stones, at + V((0, .15, 0)), (.7, .5, .7), yaw, rough=.04, chips=2, tint=random.choice(MASON), bevel=.05)
    tube(stones, at, at + V((0, tall + .5, 0)), .07, .055, GOLD * .7, n=6, bevel=0)
    lump(stones, at + V((0, tall + .62, 0)), .14, GOLD_LIT, squash=1.3, n=8, bevel=0, ao=0)
    bar = at + V((0, tall + .12, 0)) + right * wide * .55
    tube(stones, bar - right * wide * .62, bar + right * wide * .62, .045, .045, GOLD, n=6, bevel=0)
    phase = random.uniform(0, 6)
    hang = lambda u, v: bar + right * (u - .5) * wide + V((0, -.06 - v * tall * .62, 0)) - away * (.05 + .16 * v * sin(phase + v * 4 + u * 2.2))
    rows = [[hang(u, v - (.09 * (1 - abs(2 * u - 1)) if v == 1 else 0)) for u in np.linspace(0, 1, 7)] for v in np.linspace(0, 1, 9)]
    white = lin("efe6da")
    dye = lambda p: (white if abs((p - bar).dot(right)) > wide * .4 or (bar.y - p.y) > tall * .54 else cloth) * (.93 + .1 * sin(phase + (bar.y - p.y) * 3))
    sheet(plants, rows, dye, lambda c: -away)
    sheet(plants, rows, lambda p: dye(p) * .75, lambda c: away)
    emblem(plants, bar - V((0, tall * .31, 0)), right, wide * .32, out=-away * .13)
    if streamer:
        tip = at + V((0, tall + .4, 0))
        ribbon = [[tip + right * (.1 + 2.6 * t) + V((0, .32 * sin(phase + t * 5) * t - e * (.42 - .3 * t), 0)) + away * .35 * sin(phase * 2 + t * 6) * t for e in (0, 1)] for t in np.linspace(0, 1, 11)]
        for turn in (1, -1):
            sheet(plants, ribbon, lambda p: CRIMSON * (.9 if turn > 0 else .7), lambda c: -away * turn)

def pine(x, z, tall, y=None):
    """A mountain pine: a bent trunk and a few flat clouds of needles, each with snow on it."""
    y, lean, turn = ground_at(x, z) if y is None else y, random.uniform(.04, .14) * tall, random.uniform(0, 2 * pi)
    line = [V((x + cos(turn) * lean * sin(t * 2.6), y - .3 + tall * t, z + sin(turn) * lean * sin(t * 2.6))) for t in (0, .3, .55, .8, 1)]
    for k, (p, q) in enumerate(zip(line, line[1:])):
        tube(stones, p, q, tall * (.034 - .006 * k), tall * (.028 - .006 * k), BARK[k % 3], n=6, bevel=0)
    dark, n = random.choice(NEEDLE), random.choice((4, 5, 5, 6))
    for k in range(n):
        t = .36 + .6 * k / (n - 1)
        i = min(int(t * 4), 3)
        c = line[0].lerp(line[-1], t) if k == n - 1 else V((x, y + tall * t, z)) + V((cos(turn + k * 2.3), 0, sin(turn + k * 2.3))) * tall * .15 * (1.15 - t) * 1.3
        r = tall * (.27 - .15 * t) * random.uniform(.9, 1.15)
        if k < n - 1:
            tube(stones, V((x, c.y - r * .3, z)), c, tall * .012, tall * .008, BARK[0], n=5, bevel=0)
        for _ in range(2):
            o = V((random.uniform(-.4, .4) * r, 0, random.uniform(-.4, .4) * r))
            ring = [c + o + V((cos(a) * r * random.uniform(.75, 1.08), random.uniform(-.1, .04) * r, sin(a) * r * random.uniform(.75, 1.08))) for a in np.arange(0, 6.2, .7)]
            hull(plants, ring + [c + o + V((cos(a) * r * .55, r * .34, sin(a) * r * .55)) for a in np.arange(.3, 6.2, 1.25)] + [c + o - V((0, r * .22, 0))], dark * random.uniform(.9, 1.15), bevel=0, ao=.45, jitter=.08)
            hull(plants, [c + o + V((cos(a) * r * .8 * random.uniform(.7, 1.05), r * .2, sin(a) * r * .8 * random.uniform(.7, 1.05))) for a in np.arange(0, 6.2, .8)]
                 + [c + o + V((cos(a) * r * .5, r * .42, sin(a) * r * .5)) for a in np.arange(.3, 6.2, 1.25)], SNOW.lerp(SNOW_BLUE, random.uniform(0, .35)), bevel=0, ao=.2, jitter=.03)

def courses(x0, x1, y0, y1, z, skip=lambda x, y: False, deep=.6, course=.62, module=None, tints=MASON):
    y, module = y0, module or stones
    while y < y1 - .1:
        h, x = min(course, y1 - y), x0 - random.uniform(0, .6)
        while x < x1:
            wide = random.uniform(.8, 1.7)
            a, b = max(x, x0), min(x + wide, x1)
            x += wide
            if b - a < .15 or skip((a + b) / 2, y + h / 2):
                continue
            stone(module, ((a + b) / 2, y + h / 2, z), ((b - a) * .985, h * .98, deep), rough=.03, chips=random.choice((0, 1, 1, 2)), tint=random.choice(tints).lerp(DEEP, clamp(.3 - (y - y0) * .06)), bevel=.045, ao=.16)
        y += h

class Distant:
    """Paints the air on whatever is built through it."""
    def add(self, points, faces, colors, uvs=None):
        out = []
        for f, c in zip(faces, colors):
            row = c if isinstance(c, list) else [c] * len(f)
            out.append([aired(k, points[i][0], points[i][2]) for k, i in zip(row, f)])
        far.add(points, faces, out)

def bastion(x, y, z, w, d, h, batter=.06, teeth=True, windows=0, vein=False):
    """A mass of the keep: leaning walls in broad courses, battlements, lit slits."""
    hx, hz, n = w / 2, d / 2, max(2, round(h / 3))
    for k in range(n):
        a, b = k / n, (k + 1) / n
        s0, s1 = 1 + batter * (1 - a) * 2, 1 + batter * (1 - b) * 2
        points = [V((x + sx * hx * s, y + h * t, z + sz * hz * s)) for s, t in ((s0, a), (s1, b)) for sx in (-1, 1) for sz in (-1, 1)]
        hull(distant, points, random.choice(MASON) * random.uniform(.92, 1.04), bevel=0, ao=.1, jitter=.02)
    if teeth:
        for i in range(int(w / 2.6)):
            box(distant, (x - hx + 1.3 + i * w / int(w / 2.6), y + h + .6, z - hz + .4), (1.3, 1.3, .9), tint=MASON[2], bevel=0)
        box(distant, (x, y + h + .08, z), (w * .98, .3, d * .98), tint=SNOW, bevel=0)
    for i in range(windows):
        wx = x - hx * .8 + 1.6 * hx * (i + .5) / windows
        box(distant, (wx, y + h * .62, z - hz * (1 + batter * .8) - .02), (.7, 1.9, .3), tint=lin("ffd890"), bevel=0, ao=0, jitter=0)
    if vein:
        front = z - hz * (1 + batter * 2) - .15
        for px in (-.25, .28):
            line = [(px, 1.), (px, .66), (px + .1, .56), (px + .1, .2), (px + .02, .1)]
            for (ax, ay), (bx, by) in zip(line, line[1:]):
                tube(distant, (x + ax * w, y + ay * h, front), (x + bx * w, y + by * h, front), .22, .22, GOLD_LIT, n=5, bevel=0, ao=0)

def tower_roof(x, y, z, w, tiers=1):
    for k in range(tiers):
        s = w * (1 - .28 * k)
        box(distant, (x, y + .9, z), (s * .8, 1.9, s * .8), tint=CRIMSON, bevel=0)
        roof(distant, (x, y + 1.7, z), s, s, s * .36, s * .22, s * .1, s * .06, steps_=5, sides=6, snow=.35)
        y += s * .36 + 1.2

def viaduct(a, b, top, low, bays, deep=3.4):
    """Arches striding over the cloud."""
    a, b = V((a[0], 0, a[1])), V((b[0], 0, b[1]))
    d = (b - a) / bays
    size, n = d.length, V((-d.z, 0, d.x)).normalized()
    n = n if n.z < 0 else -n
    u = d.normalized()
    pier = size * .22
    for i in range(bays + 1):
        p = a + d * i
        hull(distant, [p + u * sx * pier * (.62 if y > low else .8) + n * sz * deep * (.5 if y > low else .7) + V((0, y, 0)) for sx in (-1, 1) for sz in (-1, 1) for y in (low, top - .4)], random.choice(MASON), bevel=0, ao=.1)
        if i < bays:
            r, mid = size / 2 - pier * .6, p + d / 2
            arch_ = [mid + u * cos(t) * r + V((0, top - 1.2 - r + sin(t) * r, 0)) for t in np.linspace(pi, 0, 11)]
            lid = [V((q.x, top - .3, q.z)) for q in arch_]
            sheet(distant, [[q + n * deep * .45 for q in arch_], [q + n * deep * .45 for q in lid]], lambda q: MASON[1], lambda c: n)
            sheet(distant, [[q + n * deep * .45 for q in arch_], [q - n * deep * .45 for q in arch_]], lambda q: MASON[1] * .6, lambda c: V((0, -1, 0)))
    m = (a + b) / 2
    box(distant, (m.x, top, m.z), ((b - a).length + pier * 2, .8, deep * 1.15), yaw=degrees(math.atan2(-u.z, u.x)), tint=MASON[2], bevel=0)
    box(distant, (m.x, top + .5, m.z), ((b - a).length + pier * 2, .25, deep * .9), yaw=degrees(math.atan2(-u.z, u.x)), tint=SNOW, bevel=0)

def cloud(x, y, z, r, puffs, fine=False, air=False):
    """A bank of cloud: puffs that crowd round a middle, white where the sun is on them, and the gorge's mist beneath."""
    for k in range(puffs):
        a, s = random.uniform(0, 2 * pi), random.uniform(0, 1) ** .7
        c = V((x + cos(a) * r * s * 1.5, y + r * .1 * (1 - s), z + sin(a) * r * s * .8))
        q = r * random.uniform(.32, .72) * (1.2 - .55 * s)
        verts, faces = BALL if fine else SMALL
        points = [c + V((v.x, v.y * .5, v.z)) * q * (1 + .34 * noise.noise(v * 1.5 + c) + .16 * noise.noise(v * 3.4 + c)) for v in verts]
        shade = []
        for p in points:
            t = clamp((p.y - c.y + q * .25) / (q * .8))
            tint = MIST.lerp(lin("f2f6fd"), t)
            shade.append(aired(tint, p.x, p.z).lerp(tint, .5) if air else tint)
        clouds.add(points, faces, [[shade[i] for i in f] for f in faces])

# ---- floors cut to circles (first written in AshforgeLand/build.py, which still has its own copy) ------------------------------------

def ring_floor(cx, cz, y, radius, tints, bands, dust=None, blown=0.):
    """A floor of stones cut to circles, with darker bands at some of them; dust is what lies on it."""
    r = 1.
    hull(stones, [V((cx + cos(t) * r, y + h, cz + sin(t) * r)) for t in np.linspace(0, 2 * pi, 17)[:-1] for h in (.02, -.12)], tints[2], bevel=.03, ao=.05)
    while r < radius - .3:
        wide = min(random.choice((1.2, 1.35, 1.5)), radius - .2 - r)
        for b, w in bands:
            if abs(r - b) < .02:
                wide = w
            elif r < b < r + wide:
                wide = b - r
        narrow, turn_ = any(abs(r - b) < .02 for b, _ in bands), random.uniform(0, 1)
        count = max(8, int(2 * pi * (r + wide / 2) / random.uniform(1.2, 1.6)))
        for i in range(count):
            a, b = (2 * pi * (i + turn_ + e) / count for e in (.096 / (r + wide), 1 - .096 / (r + wide)))
            m, up = (a + b) / 2, random.uniform(.012, .028)
            x, z = cx + cos(m) * (r + wide / 2), cz + sin(m) * (r + wide / 2)
            loop = [(cx + cos(t) * q, cz + sin(t) * q) for q, t in ((r + .025, a), (r + wide - .025, a), (r + wide - .025, m), (r + wide - .025, b), (r + .025, b))]
            c = random.choice(tints) * (.78 if narrow else 1)
            hull(stones, [V((p, y + h, q)) for p, q in loop for h in (up, -.12)], c.lerp(dust or c, clamp(blown + patch_at(x, z) * .6, 0, .6)), bevel=.025, ao=.06, jitter=.05)
        r += wide

def gold(points, tint=GOLD_LIT):
    """A strip of gold in the floor. Only its top: a second side below would draw its dark outline over it."""
    up = (points[1] - points[0]).cross(points[2] - points[0]).y > 0
    stones.add(points, [[0, 1, 2, 3] if up else [3, 2, 1, 0]], [tint])

def inlaid(cx, cz, y, r, wide=.07, gaps=.12):
    n = int(r * 9)
    for i in range(n):
        a, b = 2 * pi * i / n, 2 * pi * (i + 1) / n
        if noise.noise(V((cos(a) * 2.4, r, sin(a) * 2.4))) > gaps - .5:
            gold([V((cx + cos(t) * q, y + .036, cz + sin(t) * q)) for q, t in ((r - wide, a), (r + wide, a), (r + wide, b), (r - wide, b))])
