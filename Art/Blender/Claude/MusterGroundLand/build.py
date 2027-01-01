"""The Muster Ground of Highmarch, the Drum Captain's place: one sculpted land (docs/DECISIONS.md D51).

Made toward docs/gameplay/guard-boss-drum/DESIGN.md, in the colours and the way of building of HighmarchLand: grey beds of rock under snow,
masonry, crimson and gold.
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
The shape of the ground is in land.py. Coordinates are Unity's own (x east, y up, z north, metres) and every module lies at the origin:
  MG_Land   the ground                                 MG_Cliff  rock broken from it, stones, snow
  MG_Stands the rows of the stands, their walls, ways  MG_Stone  lances, helmets, poles, standing stones, the two boxes beside the pass
            and stairs                                 MG_Plants pines
  MG_Cloth  banners and pennants. Its UVs say how it moves (BeatCloth.cs): u is how loose a point is (0 where it is tied, 1 at its end),
            v is a phase of its own for each cloth
  MG_Fire   the fires in the bowls on the stands; they jump on the beat like the cloth, with the same UVs
  MG_Crowd  the people on the stands (crowd.py says what is written into its points)
  MG_Far    the country beyond (its air is painted on) MG_Sky, MG_Cloud
  MG_Rail   never shown: the edge of the walkable ground, straight up, as collision
"""
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
from scenekit import *
from landkit import *
import crowd
import land
from land import R, POST, AISLES, DOORS, STAIR, DOOR, walk, height, far_height, northern, bearing

random.seed(71)
bpy.ops.wm.read_factory_settings(use_empty=True)

class Soft(Module):
    def build(self):
        o = super().build()
        o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
        return o

mats = {n: material("MG_" + n, "ffffff") for n in ("ground", "painted", "leafy", "far", "sky", "cloud", "fire", "crowd", "unseen")}
ground, cliffs, stones = Module("MG_Land", mats["ground"]), Module("MG_Cliff", mats["painted"]), Module("MG_Stone", mats["painted"])
plants, cloth, far = Module("MG_Plants", mats["leafy"]), Module("MG_Cloth", mats["leafy"]), Module("MG_Far", mats["far"])
stands, fire, people = Module("MG_Stands", mats["painted"]), Module("MG_Fire", mats["fire"]), crowd.Crowd("MG_Crowd", mats["crowd"])
sky, clouds, rail = Soft("MG_Sky", mats["sky"]), Soft("MG_Cloud", mats["cloud"]), Module("MG_Rail", mats["unseen"])

near = Survey(-62, 62, -54, 66)
INSIDE, PATH = walk(near.x, near.z)
GROUND, NORTHERN = height(near.x, near.z), northern(near.x, near.z)
PATCH, FINE = rough(near.x, near.z, 6, 73), rough(near.x, near.z, 1.4, 77, 2)
inside_at, path_at, ground_at = (lambda x, z: near.at(INSIDE, x, z)), (lambda x, z: near.at(PATH, x, z)), (lambda x, z: near.at(GROUND, x, z))
patch_at, fine_at, north_at = (lambda x, z: near.at(PATCH, x, z)), (lambda x, z: near.at(FINE, x, z)), (lambda x, z: near.at(NORTHERN, x, z))
clamp = lambda v, a=0., b=1.: max(a, min(b, v))

def hides(x, z, top):
    """Whether something this tall would stand between the camera (looking north, 36 to 50 degrees down) and somebody walking."""
    return any(inside_at(x + side, z + back) > 0 and top - path_at(x + side, z + back) > back * .75 + .5 for back in np.arange(.4, 14, .5) for side in (-.8, 0, .8))

def on_stands(x, z, by=0.):
    r, off = math.hypot(x, z), float(bearing(x, z))
    return land.WALL - by < r < land.BACK + by and off < land.HIGH_TO + 2 or land.WALL - by < r < land.WING_BACK + by and land.WING[0] - 5 < off < land.WING[1] + 3

# ---- colours: Highmarch's --------------------------------------------------------------------------------------------------

CRAG = [lin(h) for h in ("747186", "8b8799", "656279", "9b96a5", "7f7a8c")]
WARM, DEEP = lin("978575"), lin("454560")
SNOW, SNOW_BLUE, PACKED, BARE = lin("e3eaf6"), lin("9fb7e0"), lin("b9c6df"), lin("6d6877")
MIST, AIR = lin("b9cfee"), lin("b4cdec")
MASON = [lin(h) for h in ("8f8890", "7f7986", "9f9798", "767080", "968c88")]
CRIMSON, CRIMSON_DARK, GOLD, GOLD_LIT, LINEN = lin("a32f3f"), lin("71202f"), lin("d3a04a"), lin("f3cb78"), lin("efe6da")
STEEL, STEEL_DARK = lin("8d93a6"), lin("5a5f76")
NEEDLE = [lin(h) for h in ("3f6156", "4a6e5c", "35544e", "557861")]

def rock_at(x, y, z, bit=0.):
    """The mountain's rock: grey beds that lie the same way in the ground and in every stone broken from it."""
    patch = patch_at(x, z)
    layer = y / 1.9 + patch * 1.6 + .5 * noise.noise(V((x * .35, y * .5, z * .35)))
    t, k = layer - math.floor(layer), int(math.floor(layer))
    c = CRAG[k % 5].lerp(CRAG[(k + 1) % 5], clamp((t - .6) / .4))
    c = c.lerp(WARM, clamp(patch * .9 - .1 + bit * .25, 0, .5))
    return c.lerp(DEEP, clamp(.35 * noise.noise(V((x * 1.4, y * .16, z * 1.4))) + .1 - bit * .15, 0, .4))

def snow_at(x, z):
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
                    tint, shade = snow_at(p.x, p.z), shade.lerp(WHITE, .6)
                row.append(V((tint.x * shade.x, tint.y * shade.y, tint.z * shade.z)))
            out.append(row)
        self.module.add(points, faces, out)
bedrock = Bedrock()

def rock(at, size, yaw=0., pitch=0., roll=0., n=16, flat=.8, into=None, **kw):
    """A piece of the mountain: neither box nor ball."""
    put, points = frame(at, yaw, pitch, roll), []
    for _ in range(n):
        d = V([random.gauss(0, 1) for _ in range(3)]).normalized()
        p = V([math.copysign(abs(c) ** .5, c) for c in d]) * random.uniform(.84, 1.06)
        if abs(p.y) > flat:
            p.y = math.copysign(flat + random.uniform(0, .08), p.y)
        points.append(put(V((p.x * size[0] / 2, p.y / flat * size[1] / 2, p.z * size[2] / 2))))
    hull(into or bedrock, points, WHITE, **{**dict(bevel=.07, ao=.24, jitter=.05, edge=.08), **kw})

def sheet(module, rows, paint, toward, uv=None):
    """A curved surface through rows of points; every face is turned to look the way toward(centre) says."""
    n, points = len(rows[0]), [V(p) for r in rows for p in r]
    faces, colors = [], []
    for k in range(len(rows) - 1):
        for i in range(n - 1):
            f = [k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1]
            a, b, c, d = (points[j] for j in f)
            if (c - a).cross(d - b).dot(toward((a + b + c + d) / 4)) < 0:
                f = f[::-1]
            faces.append(f)
            colors.append([paint(points[j]) for j in f])
    module.add(points, faces, colors, [uv(k, i) for k in range(len(rows)) for i in range(n)] if uv else None)

# ---- the ground --------------------------------------------------------------------------------------------------------------

def lay_ground():
    xs, zs = spread((-62, -30, 1.75), (-30, 30, .5), (30, 62, 1.75)), spread((-54, -34, 1.75), (-34, 42, .5), (42, 66, 1.5))
    x, z = np.meshgrid(xs, zs)
    inside, _ = walk(x, z)
    step = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    loose, rng = np.where(inside < -.7, .3, 0) * step, np.random.default_rng(72)
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    y, (inside, _) = height(x, z), walk(x, z)
    n, m, index, points, faces, colors = len(xs), len(zs), {}, [], [], []

    def corner(k, i):
        if (k, i) not in index:
            index[k, i] = len(points)
            points.append(V((x[k, i], y[k, i], z[k, i])))
        return index[k, i]

    def paint(k, i, up, tone):
        px, py, pz, w = x[k, i], y[k, i], z[k, i], inside[k, i]
        bit = fine_at(px, pz)
        if up < .7 and w < .1:
            return rock_at(px, py, pz, bit) * tone
        c = snow_at(px, pz)
        # Where a company has marched for years the snow is trodden, and where she stands it is beaten down to the stone.
        r = math.hypot(px, pz)
        c = c.lerp(PACKED, clamp((w - .2 + bit * .5) / 1.1) * (.72 + .28 * patch_at(px, pz)))
        ring = math.exp(-((r - 10.6 + 1.1 * patch_at(px, pz)) / 1.35) ** 2) * (.5 + .5 * noise.noise(V((px * .5, 3, pz * .5))))
        c = c.lerp(SNOW_BLUE.lerp(PACKED, .35), clamp(ring * .9 + bit * .15 * (w > .5)))
        post = math.hypot(px - POST[0], pz - POST[1])
        c = c.lerp(SNOW_BLUE.lerp(BARE, .3), clamp((2.2 - post + bit * 1.1) / 1.1) * .85)
        lane = math.exp(-((px - .8 * noise.noise(V((1, pz * .12, 7)))) / 1.5) ** 2) * (w > .1) * (abs(pz) > 11)
        c = c.lerp(SNOW_BLUE, clamp(lane * (.5 + bit * .6)))
        return c * (tone if w > 0 else .5 + .5 * tone)

    for k in range(m - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            if max(y[q] for q in ring) < -17:
                continue
            flat = abs(y[ring[0]] - y[ring[2]]) <= abs(y[ring[1]] - y[ring[3]])
            for tri in ((0, 1, 2), (0, 2, 3)) if flat else ((0, 1, 3), (1, 2, 3)):
                q = [ring[t] for t in tri]
                a, b, c = (V((x[p], y[p], z[p])) for p in q)
                normal = (b - a).cross(c - a).normalized()
                tone = .8 + .2 * max(0, normal.dot(SUN)) + random.uniform(-.025, .025) * (1 if normal.y > .7 else 2.4)
                faces.append([corner(*p) for p in q])
                colors.append([paint(*p, normal.y, tone) for p in q])
    ground.add(points, faces, colors)
lay_ground()

gx, gz = np.arange(-20, 20, .25), np.arange(-36, 36, .25)
mx, mz = np.meshgrid(gx, gz)
for a, b in contour(walk(mx, mz)[0] + .06, gx, gz):
    low = min(path_at(*a), path_at(*b))
    points = [V((p[0], low + h, p[1])) for p in (a, b) for h in (-1.4, 4.2)]
    rail.add(points, [[0, 1, 3, 2]], [WHITE])        # one sheet for each side
    rail.add(points, [[2, 3, 1, 0]], [WHITE])

# ---- cliffs ---------------------------------------------------------------------------------------------------------------------

def crags(x0, x1, z0, z1, first, last):
    """Slabs of the mountain's own rock standing in its steep faces, bed above bed."""
    cx_, cz_ = np.arange(x0, x1, .5), np.arange(z0, z1, .5)
    face, level = height(*np.meshgrid(cx_, cz_)), first
    while level < last:
        bed, here = random.uniform(2.8, 4.8), []
        for a, b in contour(face - level, cx_, cz_):
            x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
            sx, sz = ground_at(x + .6, z) - ground_at(x - .6, z), ground_at(x, z + .6) - ground_at(x, z - .6)
            steep = math.hypot(sx, sz) / 1.2
            if steep < 1.05 or sz < -.55 * math.hypot(sx, sz) or on_stands(x, z, 1.2) and abs(x) > 5:
                continue
            w = random.choice((random.uniform(1.8, 3), random.uniform(2.8, 4.8), random.uniform(4, 6.5)))
            if any(math.hypot(x - p, z - q) < (w + r) * .46 for p, q, r in here) or noise.noise(V((x * .15, level, z * .15))) > .25:
                continue
            nx, nz = -sx / steep / 1.2, -sz / steep / 1.2
            deep, tall = random.uniform(1.8, 3.2), bed * random.uniform(1.25, 1.9)
            back = deep * .5 - random.uniform(.1, .7)
            while back < deep and inside_at(x + nx * (deep / 2 - back), z + nz * (deep / 2 - back)) > -.45:
                back += .15
            cx, cz, cy = x - nx * back, z - nz * back, level + bed * .5 + random.uniform(-.4, .4)
            corners = [(cx - nz * w * s + nx * deep * f, cz + nx * w * s + nz * deep * f) for s in (-.5, -.25, 0, .25, .5) for f in (-.5, 0, .5)]
            if any(inside_at(*p) > -.3 or on_stands(*p, .1) and cy + tall / 2 > ground_at(*p) - .1 for p in corners) or hides(cx, cz, cy + tall / 2):
                continue
            here.append((x, z, w))
            rock((cx, cy, cz), (w, tall, deep), degrees(math.atan2(nx, nz)) + random.uniform(-14, 14), random.uniform(-7, 5), random.uniform(-8, 8), n=random.choice((13, 16, 20)))
        level += bed
crags(-58, 58, -50, 62, -15., 34)

# The lip in the south: knee-high, half drowned, so that one sees the ground ends there.
a = 104.
while a < 256:
    w = random.uniform(1., 2.1)
    x, z = sin(radians(a)) * (R + .72), cos(radians(a)) * (R + .72)
    if inside_at(x, z) < -.45:
        rock((x, .1, z), (w, random.uniform(.75, 1.15), .9), a + random.uniform(-9, 9), random.uniform(-6, 6), random.uniform(-6, 6), n=13, bevel=.06)
    a += degrees(w * random.uniform(1.0, 1.35) / R)
for x0, side in ((-1, -1), (1, 1)):
    for z in np.arange(-29, -16.4, 1.5):
        x = side * 2.4
        while inside_at(x, z) > -.62:
            x += side * .1
        rock((x, path_at(x - side, z) + .05, z), (random.uniform(1.0, 1.5), random.uniform(.6, .95), random.uniform(.7, .9)), 90 + random.uniform(-12, 12), n=12, bevel=.05)
        if inside_at(x, z) < -.35 and random.random() < .4:
            rock((x + side * .8, path_at(x - side, z) - .5, z), (1.6, 1.4, 1.6), random.uniform(0, 90), n=14)

placed, tries = 0, 0
while placed < 90 and tries < 9000:
    # Fallen blocks, half drowned in snow.
    tries += 1
    x, z = random.uniform(-36, 36), random.uniform(-32, 40)
    h, w = ground_at(x, z), inside_at(x, z)
    r = random.uniform(.3, .8) if random.random() < .8 else random.uniform(.9, 1.6)
    if h < -11 or w > -r - .3 or on_stands(x, z, 1.5) or hides(x, z, h + r * 1.2) or max(abs(ground_at(x + 1, z) - h), abs(ground_at(x, z + 1) - h)) > 1.1:
        continue
    rock((x, h + r * .25, z), (r * 2, r * random.uniform(1.3, 2.), r * random.uniform(1.4, 2)), random.uniform(0, 180), random.uniform(-14, 14), random.uniform(-14, 14), n=12, bevel=.05)
    placed += 1

# ---- what the company has left ----------------------------------------------------------------------------------------------------

UP = V((0, 1, 0))
def emblem(module, at, right, s, tint=GOLD_LIT, out=V((0, 0, -.03)), uv=None):
    """Highmarch's branching line."""
    for p, q in (((0, -1), (0, .9)), ((0, -.35), (-.42, .1)), ((-.42, .1), (-.42, .62)), ((0, -.05), (.42, .35)), ((.42, .35), (.42, .8)), ((0, -.7), (.3, -.4)), ((.3, -.4), (.3, -.05))):
        a, b = (at + right * u[0] * s + UP * u[1] * s + out for u in (p, q))
        d = (b - a).normalized()
        n = d.cross(right.cross(UP)).normalized() * s * .055
        corners = [a - n, a + n, b + n, b - n]
        module.add(corners * 2, [[3, 2, 1, 0], [4, 5, 6, 7]], [tint, tint], [uv(c) for c in corners] * 2 if uv else None)

def helmet(at, yaw, tilt, s=1.):
    """A watchman's kettle hat: a bowl, a broad brim, a gold rib."""
    put = frame(at, yaw, tilt, random.uniform(-8, 8))
    rings = [(.0, .27), (.03, .165), (.15, .15), (.235, .09), (.265, .01)]
    rows = [[put(V((cos(a) * r * s, y * s - (.035 * s if r > .2 else 0), sin(a) * r * s * 1.12))) for a in np.linspace(0, 2 * pi, 11)] for y, r in rings]
    mid = put(V((0, .02, 0)))
    tone = lambda p: STEEL_DARK.lerp(STEEL, clamp((p.y - at[1]) / (.22 * s))) * random.uniform(.94, 1.04)
    sheet(stones, rows, tone, lambda c: (c - mid) + UP * .05)
    sheet(stones, [[p - UP * .012 for p in rows[0]], [mid + UP * .02] * 11], lambda p: STEEL_DARK * .6, lambda c: -UP)
    for a, b in zip(rings[1:], rings[2:]):
        tube(stones, put(V((0, a[0] * s, -a[1] * 1.13 * s))), put(V((0, b[0] * s, -b[1] * 1.13 * s))), .018 * s, .018 * s, GOLD_LIT, n=5, bevel=0, ao=0)
    lump(stones, put(V((0, .28 * s, 0))), .035 * s, GOLD, n=6, bevel=0, ao=0)

def pennant(at, right, long, tall, phase, torn):
    """A narrow streamer, tied along the shaft; its end is frayed."""
    away = right.cross(UP).normalized()
    n = 7
    def edge(t, e):
        ragged = torn * (.25 + .75 * abs(sin(phase * 7 + t * 19 + e * 2))) * t ** 2
        return at + right * long * t * (1 - .06 * e) + UP * (-(e * tall) * (1 - .55 * t) - .34 * long * t * t + ragged * tall * .4 * (1 - 2 * e)) + away * (.12 * sin(phase + t * 5) * t * long)
    rows = [[edge(t, e) for e in (0, 1)] for t in np.linspace(0, 1, n)]
    tint = random.choice((CRIMSON, CRIMSON, CRIMSON * .85, CRIMSON.lerp(LINEN, .25)))
    for turn in (1, -1):
        sheet(cloth, rows, lambda p: tint * (1. if turn > 0 else .72) * (.9 + .15 * sin((p - at).length * 6 + phase)), lambda c: away * turn, uv=lambda k, i: (.8 * k / (n - 1), phase / 6.2832))

def lance(x, z, yaw, lean, tall, y=None, bare=False):
    """Stuck into the snow by its foot; on it hangs its owner's helmet."""
    y = ground_at(x, z) if y is None else y
    put = frame((x, y - .25, z), yaw, lean, random.uniform(-3, 3))
    p = lambda h: put(V((0, h, 0)))
    tube(stones, p(0), p(tall), .034, .026, random.choice(BARK), n=6, bevel=0)
    blade = [(.0, .03), (.10, .075), (.17, .062), (.46, .0)]
    front, side = (put(V((0, 0, 1))) - put(V((0, 0, 0)))), (put(V((1, 0, 0))) - put(V((0, 0, 0))))
    points = [p(tall + h) + side * w * s for h, w in blade[:-1] for s in (-1, 1)] + [p(tall + .46)] + [p(tall + .12) + front * .022 * s for s in (-1, 1)]
    hull(stones, points, STEEL * 1.1, bevel=0, ao=.05, jitter=.03)
    tube(stones, p(tall - .12), p(tall + .02), .045, .045, GOLD, n=6, bevel=0, ao=0)
    phase = random.uniform(0, 6.28)
    right = V((cos(radians(random.uniform(-24, 24))), 0, sin(radians(random.uniform(-24, 24)))))
    pennant(p(tall - .16), right, random.uniform(1., 1.5), .42, phase, random.uniform(.2, 1))
    if not bare:
        # Its shaft goes through the chin strap, so it sits at an angle.
        helmet(p(tall * .60) + front * -.05, yaw + 180 + random.uniform(-25, 25), random.uniform(10, 26), 1.05)
        tube(stones, p(tall * .60) + side * .15, p(tall * .60 - .2), .012, .012, BARK[0], n=4, bevel=0, ao=0)
    lump(cliffs, (x + random.uniform(-.05, .05), y - .02, z), random.uniform(.2, .3), SNOW, squash=.4, n=8, bevel=0, ao=.15)

# They stand along the wall of the high stands, one for each that marched, between the ground and those who watch.
LANCES = 0
for k, a in enumerate(np.arange(-99, 100, 4.9)):
    aa = a + random.uniform(-.6, .6)
    x, z = sin(radians(aa)) * 16.9, cos(radians(aa)) * 16.9
    if abs(x) < land.PASS_SIDE + .5 or noise.noise(V((a * .11, 0, 2))) > .42:
        continue
    LANCES += 1
    lance(x, z, a, random.uniform(-5, 5) if random.random() < .85 else random.uniform(10, 18), random.uniform(1.95, 2.3), bare=random.random() < .12)
# A few that nobody straightens any more, outside the lip where the south opens.
for a, lean in ((156, 16), (161, -9), (200, -14), (205, 11)):
    x, z = sin(radians(a)) * (R + 1.5), cos(radians(a)) * (R + 1.5)
    if inside_at(x, z) < -.5:
        lance(x, z, a, lean, 1.5, y=-.05)

def banner(x, z, yaw, tall=6.6, wide=1.7):
    """The six that show the beat: long, crimson, and hung so that they face the ground."""
    y = ground_at(x, z)
    right, away = V((cos(radians(yaw)), 0, -sin(radians(yaw)))), V((sin(radians(yaw)), 0, cos(radians(yaw))))
    at = V((x, y, z))
    for k in range(3):
        rock((x + random.uniform(-.4, .4), y + .1, z + random.uniform(-.4, .4)), (1.0, .8, .9), random.uniform(0, 90), n=12, bevel=.05)
    tube(stones, at - UP * .3, at + UP * (tall + .5), .1, .075, GOLD * .62, n=8, bevel=0)
    for h in (.32, .66):
        tube(stones, at + UP * tall * h, at + UP * (tall * h + .14), .13, .13, GOLD, n=8, bevel=0, ao=0)
    lump(stones, at + UP * (tall + .66), .2, GOLD_LIT, squash=1.3, n=9, bevel=0, ao=0)
    bar = at + UP * (tall + .14) - away * .16
    tube(stones, bar - right * wide * .6, bar + right * wide * .6, .06, .06, GOLD, n=6, bevel=0)
    for e in (-1, 1):
        lump(stones, bar + right * wide * .62 * e, .1, GOLD_LIT, n=7, bevel=0, ao=0)
    phase, long = random.uniform(0, 6.28), tall * .66
    hang = lambda u, v: bar + right * (u - .5) * wide * (1 - .05 * v) + UP * (-.07 - v * long) - away * (.06 + .13 * v * sin(phase + v * 4 + u * 2.2))
    us, vs = np.linspace(0, 1, 7), np.linspace(0, 1, 12)
    rows = [[hang(u, v - (.1 * (1 - abs(2 * u - 1)) + .03 * sin(u * 31 + phase) if v == 1 else 0)) for u in us] for v in vs]
    dye = lambda p: (LINEN if abs((p - bar).dot(right)) > wide * .38 or (bar.y - p.y) > long * .9 else CRIMSON) * (.93 + .1 * sin(phase + (bar.y - p.y) * 3))
    loose = lambda k, i: (float(vs[k]), phase / 6.2832)
    sheet(cloth, rows, dye, lambda c: -away, uv=loose)
    sheet(cloth, rows, lambda p: dye(p) * .72, lambda c: away, uv=loose)
    centre = bar - UP * long * .45 - away * .15
    emblem(cloth, centre, right, wide * .33, out=V((0, 0, 0)), uv=lambda p: (clamp((bar.y - .07 - p.y) / long), phase / 6.2832))
# Over the doors in the upper wall, and two beside the pass.
BANNERS = [(sin(radians(a)) * r, cos(radians(a)) * r, a * .55) for a, r in ((-68, 22), (-44, 22), (-15.8, 22.1), (15.8, 22.1), (44, 22), (68, 22))]
for x, z, yaw in BANNERS:
    banner(x, z, yaw)

# The pass: two stones older than the company, with Highmarch's line in gold.
for e, tall, lean in ((-1, 5.4, 4), (1, 4.9, -5)):
    x, z = e * 4.35, 17.4
    y = path_at(0, z) - .4
    put = frame((x, y, z), e * 12, -3, lean)
    points = [put(V((sx * w, h, sz * d))) for h, w, d in ((0, 1.0, .62), (tall * .5, .92, .55), (tall * .86, .74, .46), (tall, .42, .32)) for sx in (-1, 1) for sz in (-1, 1)]
    hull(bedrock, points, WHITE, bevel=.1, ao=.3, jitter=.04)
    face = put(V((0, tall * .56, -.62)))
    emblem(stones, face, put(V((1, 0, 0))) - put(V((0, 0, 0))), .78, out=V((0, 0, -.03)))
    for _ in range(4):
        a = random.uniform(0, 6.28)
        bx, bz = x + cos(a) * 1.2 + e * .5, z + sin(a) * 1.0
        if inside_at(bx, bz) < -.5:
            rock((bx, ground_at(bx, bz) + .1, bz), (.9, .7, .8), random.uniform(0, 90), n=12, bevel=.05)

# ---- the stands -------------------------------------------------------------------------------------------------------------------------

BOXES = 24.5                                                         # the middle of each of the two boxes, and
BOX_WIDE, BOX_FROM, BOX_DEEP, BOX_FLOOR = 4., 18.3, 2.7, 3.0         # how wide, from how far out, how deep and how high they are (m)
at_ = lambda a, r, y=0.: V((sin(radians(a)) * r, y, cos(radians(a)) * r))
wide_as = lambda m, r: degrees(m / r)

class Masonry:
    """Dressed stone and old boards, with snow on them wherever nobody has trodden it away."""
    def add(self, points, faces, colors, uvs=None):
        points, out = [V(p) for p in points], []
        for f, c in zip(faces, colors):
            up = (points[f[1]] - points[f[0]]).cross(points[f[2]] - points[f[0]]).normalized().y
            row = list(c) if isinstance(c, list) else [c] * len(f)
            if up > .55:
                row = [k.lerp(snow_at(points[i].x, points[i].z), clamp(.42 + 1.5 * noise.noise(points[i] * .42) + .5 * noise.noise(points[i] * 1.7), .05, .96)) for k, i in zip(row, f)]
            out.append(row)
        stands.add(points, faces, out)
masonry = Masonry()

def slab(a0, a1, r0, r1, low, top, tint=None, loose=.035, **kw):
    """A stone between two bearings (degrees), two distances and two heights."""
    points = [at_(a, r, y) + V([random.uniform(-loose, loose) for _ in range(3)]) for a in (a0, a1) for r in (r0, r1) for y in (low, top)]
    hull(masonry, points, tint or random.choice(MASON), **{**dict(bevel=.05, ao=.3, jitter=.05, edge=.12), **kw})

def spans(r, aisles=True, doors=False, boxes=False):
    """The stretches of a row this far out: between the pass, the stairs, the doors and the end."""
    first, gaps = wide_as(land.PASS_SIDE, r), []
    if aisles:
        gaps += [(a, STAIR / 2 + .03) for a in AISLES]
    if doors:
        gaps += [(a, DOOR / 2 + .32) for a in DOORS]
    if boxes:
        gaps.append((BOXES, BOX_WIDE / 2 + .1))
    for side in (-1, 1):
        since = first
        for a, half in sorted(gaps) + [(land.HIGH_TO, 0)]:
            until = a - wide_as(half, r)
            if until - since > wide_as(.5, r):
                yield side, since, until
            since = max(since, a + wide_as(half, r))

def course(r0, r1, low, top, long=(1.6, 2.9), where=None, **kw):
    for side, a, b in where or spans(r0):
        while a < b - 1e-6:
            w = wide_as(random.uniform(*long), r0)
            c = b if b - a < w * 1.5 else a + w
            slab(side * a, side * (c - wide_as(.03, r0)), r0, r1, low, top + random.uniform(-.025, .025), **kw)
            a = c

def boards(side, a, b, r, top):
    """A row that was mended with wood."""
    while a < b - 1e-6:
        w = wide_as(random.uniform(2., 3.1), r)
        c = b if b - a < w * 1.5 else a + w
        for k in range(2):
            if random.random() < .93:
                slab(side * (a + wide_as(random.uniform(0, .07), r)), side * (c - wide_as(random.uniform(.02, .09), r)), r + .03 + .5 * k, r + .49 + .5 * k, top - .1, top + random.uniform(-.02, .03), random.choice(WOOD), .02, bevel=0)
        slab(side * a, side * (a + wide_as(.16, r)), r + .06, r + .95, top - .62, top - .1, WOOD[3], .01, bevel=0)
        a = c

# The wall round the ground, dressed, and its coping.
course(15.98, 16.7, -.3, .5, where=spans(16, aisles=False))
course(16.02, 16.7, .5, 1.24, where=spans(16, aisles=False))
course(15.9, 16.75, 1.24, 1.42, (1.2, 2.2), where=spans(16, aisles=False), tint=MASON[2])
for side in (-1, 1):
    # Where it ends beside the pass.
    slab(side * wide_as(3.85, 16), side * wide_as(5.8, 16), 15.9, 17.3, -.3, 1.5, MASON[3], bevel=.07)
    slab(side * wide_as(3.75, 16), side * wide_as(5.85, 16), 15.82, 17.36, 1.5, 1.74, MASON[2], bevel=.06)
for tier, rows in enumerate((land.LOWER, land.UPPER)):
    for k, (r, top) in enumerate(rows):
        for side, a, b in spans(r, doors=tier == 1 and k < 2, boxes=tier == 0 and k > 0):
            if tier == 1 and noise.noise(V((side * a * .09, k * .8, 4))) > .02:
                boards(side, a, b, r, top)
            else:
                course(r, r + 1.04, top - .62, top, where=[(side, a, b)], bevel=.05 if tier == 0 else .035)
# The upper wall with its doors, and the wall behind everything.
course(22.55, 23., 3., 3.95, where=spans(22.6, doors=True))
course(22.58, 23., 3.95, 4.8, where=spans(22.6, doors=True))
course(27.0, 27.7, 5.8, 7.1, (2., 3.6), where=spans(27, aisles=False), bevel=.035)
course(27.05, 27.65, 7.1, 7.9, (1.6, 3.2), where=[(s, a + 2 * k, b) for k, (s, a, b) in enumerate(spans(27, aisles=False))], bevel=.035)

for side in (-1, 1):
    for a in AISLES:
        for rows, rise in ((land.LOWER, .5), (land.UPPER, .6)):
            for k, (r, top) in enumerate(rows):
                half = wide_as(STAIR / 2, r)
                for s in range(2):
                    slab(side * (a - half), side * (a + half), r - .5 + .5 * s, r + .54 + .5 * s, top - rise * (1.5 - .5 * s), top - rise * .5 * (1 - s) + .01, MASON[2], .02, bevel=0)
    for a in DOORS:
        # A dark way in, between two jambs and under a lintel with Highmarch's line.
        half, r, low, high = wide_as(DOOR / 2, 22.6), 22.6, 3.15, 5.25
        inner = [at_(side * a, r + d) + (at_(side * a + 90, 1) * w) + UP * y for d in (.12, 1.5) for w in (-DOOR / 2 - .05, DOOR / 2 + .05) for y in (low, high)]
        middle = at_(side * a, r + .7) + UP * 4.2
        dark = DEEP * .22
        for q in ((0, 1, 5, 4), (2, 3, 7, 6), (4, 5, 7, 6), (1, 3, 7, 5)):
            face = [inner[i] for i in q]
            if (face[2] - face[0]).cross(face[3] - face[1]).dot(middle - (face[0] + face[2]) / 2) < 0:
                face = face[::-1]
            stands.add(face, [[0, 1, 2, 3]], [dark * (2.4 if q != (4, 5, 7, 6) else .8)])
        for e in (-1, 1):
            slab(side * (a + e * wide_as(DOOR / 2 + .16, r)) - wide_as(.2, r), side * (a + e * wide_as(DOOR / 2 + .16, r)) + wide_as(.2, r), 22.38, 24.2, 3., high, MASON[0])
        slab(side * a - wide_as(DOOR / 2 + .55, r), side * a + wide_as(DOOR / 2 + .55, r), 22.3, 24.3, high, high + .42, MASON[2])
    # Beside the pass, and at the end: a parapet that goes up with the rows.
    for (r, h), (r1, _) in zip(land.TIERS, land.TIERS[1:] + [(land.BACK, 0)]):
        z0, z1 = (math.sqrt(q * q - land.PASS_SIDE ** 2) for q in (r, r1))
        points = [V((side * x, y, z)) + V([random.uniform(-.03, .03) for _ in range(3)]) for x in (land.PASS_SIDE - .62, land.PASS_SIDE + .02) for y in (max(0, h - 2.6), h + .62) for z in (z0, z1 - .03)]
        if z0 > 17.9:
            hull(masonry, points, random.choice(MASON), bevel=.05, ao=.3, jitter=.05)
        slab(side * land.HIGH_TO, side * (land.HIGH_TO + wide_as(.6, r)), r, r1 - .03, max(-.4, h - 3.4), h + .62)
    # The low rows in the south, the wall behind them, and what it stands on.
    low = [(side, land.WING[0], land.WING[1])]
    for r, top in land.WINGS[:3]:
        course(r, r + 1.14, top - .5, top, where=low)
    course(20.05, 20.62, -.7, .42, where=low)
    for k in range(4):
        course(20.0 + .1 * k, 20.75 + .16 * k, -1.65 - .95 * k, -.7 - .95 * k, (1.8, 3.4), where=low, tint=random.choice(MASON).lerp(DEEP, .1 * k))
    for a in land.WING:
        for r, r1, h in ((16.75, 18.4, .1), (18.4, 20.7, .5)):
            slab(side * a - wide_as(.3, r), side * a + wide_as(.3, r), r, r1, -2.4, h)

def timber(p, q, r=.09, tint=None):
    tube(stands, p, q, r, r * .9, tint or random.choice(WOOD), n=5, bevel=0, ao=.1)
# A gallery of old timber on the back wall: posts, two rails, some of them fallen.
for side, a, b in spans(27.3, aisles=False):
    posts = np.linspace(a + 1, b - 1.5, 17)
    tops = []
    for a_ in posts:
        lean, tall = V((random.uniform(-.12, .12), 0, random.uniform(-.12, .12))), random.uniform(1.7, 2.3)
        foot = at_(side * a_, 27.35, 7.6)
        timber(foot, foot + UP * tall + lean, .12)
        lump(stands, foot + UP * (tall + .06) + lean, .17, SNOW, squash=.55, n=5, bevel=0, ao=.1)
        tops.append((foot, foot + UP * tall + lean))
    for (f0, t0), (f1, t1) in zip(tops, tops[1:]):
        for t, there in ((.86, .84), (.42, .7)):
            if random.random() < there:
                timber(f0.lerp(t0, t), f1.lerp(t1, t + random.uniform(-.05, .05)), .07)

def hang(at, right, out, wide, long, phase, loose, dye, mark=0.):
    """A cloth that hangs from a line; loose: how much of a banner's jump its lower edge has."""
    us, vs = np.linspace(0, 1, 5), np.linspace(0, 1, 5)
    rows = [[at + right * (u - .5) * wide - UP * v * long + out * (.05 + .07 * v * sin(phase + u * 5 + v * 2)) for u in us] for v in vs]
    tie = lambda k, i: (loose * float(vs[k]), phase / 6.2832)
    sheet(cloth, rows, dye, lambda c: out, uv=tie)
    if mark:
        emblem(cloth, at - UP * long * .5 + out * .15, right, mark, out=V((0, 0, 0)), uv=lambda p: (loose * clamp((at.y - p.y) / long), phase / 6.2832))
for side in (-1, 1):
    for a in (39, 51, 63, 74, 86, 97):
        # Over the wall, between the lances: seen from the ground.
        at, out = at_(side * a, 15.86, 1.36), -at_(side * a, 1)
        hang(at, V((out.z, 0, -out.x)), out, 1.5, 1.02, random.uniform(0, 6.28), .3, lambda p: GOLD if at.y - p.y > .92 or (p - at).cross(UP).length > .7 else CRIMSON * random.uniform(.94, 1.04))

# ---- the two boxes beside the pass: her lord's, whose chair is empty, and the great horns ---------------------------------------------------

def box_at(side):
    """right: along its front, to the east; out: to the ground."""
    middle, out = at_(side * BOXES, BOX_FROM + BOX_DEEP / 2), -at_(side * BOXES, 1)
    right = V((-out.z, 0, out.x))
    return lambda x, y, z: middle + right * x + UP * y + out * z, side * BOXES + 180, right, out
def beam(put, a, b, r, tint):
    tube(stones, put(*a), put(*b), r, r, tint, n=6, bevel=0, ao=.1)
half, front = BOX_WIDE / 2, BOX_DEEP / 2
for side in (-1, 1):
    put, yaw, right, out = box_at(side)
    block = lambda c, size, tint, **kw: box(masonry if kw.pop("old", False) else stones, put(*c), size, yaw, tint=tint, **{**dict(bevel=.03), **kw})
    for x in (-1, 1):
        block((x * half * .5, BOX_FLOOR - .95, 0), (half * .99, 1.7, BOX_DEEP), random.choice(MASON), old=True, bevel=.05, ao=.3)
    block((0, BOX_FLOOR - .05, .04), (BOX_WIDE + .22, .2, BOX_DEEP + .2), WOOD[1])
    for x in (-1, 1):
        for z in (-1, 1):
            beam(put, (x * (half - .12), BOX_FLOOR, z * (front - .14)), (x * (half - .12), BOX_FLOOR + 2.75, z * (front - .14)), .1, WOOD[3])
        beam(put, (x * (half - .12), BOX_FLOOR + .8, -front + .1), (x * (half - .12), BOX_FLOOR + .8, front - .1), .06, GOLD * .8)
    beam(put, (-half + .1, BOX_FLOOR + .8, front - .14), (half - .1, BOX_FLOOR + .8, front - .14), .07, GOLD)
    beam(put, (-half - .1, BOX_FLOOR + 2.72, front - .1), (half + .1, BOX_FLOOR + 2.72, front - .1), .1, GOLD * .9)
    # A roof with a ridge along it, its eaves far out, half of it white.
    eave, ridge = BOX_FLOOR + 2.7, BOX_FLOOR + 3.85
    for z in (-1, 1):
        steps = [[put(x, eave + (ridge - eave) * t ** 1.3, z * (front + .45) * (1 - t)) + UP * (.18 * abs(x / half) ** 3 * (1 - t)) for x in np.linspace(-half - .5, half + .5, 9)] for t in np.linspace(0, 1, 5)]
        tiled = lambda p: CRIMSON_DARK.lerp(CRIMSON, .5 + .5 * sin(p.y * 26)).lerp(SNOW, clamp(((p.y - eave) / (ridge - eave) - .35 + .7 * noise.noise(p * .8)) * 4, 0, .95))
        sheet(stones, steps, tiled, lambda c: UP)
        sheet(stones, [[p - UP * .07 for p in steps[0]], [p - UP * .07 for p in steps[-1]]], lambda p: CRIMSON_DARK * .45, lambda c: -UP)
        sheet(stones, [steps[0], [p - UP * .13 for p in steps[0]]], lambda p: GOLD, lambda c: out * z)
    beam(put, (-half - .5, ridge + .03, 0), (half + .5, ridge + .03, 0), .09, GOLD)
    for x in (-1, 1):
        lump(stones, put(x * (half + .55), ridge + .12, 0), .17, GOLD_LIT, squash=1.3, n=8, bevel=0, ao=0)
        wing_ = [put(x * (half + .12), eave, z * (front + .1)) for z in (-1, 1)] + [put(x * (half + .12), ridge - .1, 0)]
        for turn in (1, -1):
            stones.add([p.copy() for p in wing_], [[0, 1, 2][::turn]], [CRIMSON_DARK * .8])
    cover = put(0, BOX_FLOOR + .82, front + .02)
    hang(cover, right, out, BOX_WIDE - .3, 1.75, 1.3 * side, .22, lambda p: GOLD if cover.y - p.y > 1.6 or abs((p - cover).dot(right)) > half - .35 else CRIMSON, .62)
# West: a great chair, and nobody in it.
put, yaw, right, out = box_at(-1)
seat = lambda c, size, tint, **kw: box(stones, put(*c), size, yaw, tint=tint, **{**dict(bevel=.03), **kw})
seat((0, BOX_FLOOR + .1, -.25), (1.9, .22, 1.5), MASON[2])
seat((0, BOX_FLOOR + .45, -.3), (1.05, .5, .95), WOOD[1])
seat((0, BOX_FLOOR + .75, -.26), (.92, .14, .86), CRIMSON)
hull(stones, [put(x * w, BOX_FLOOR + y, z) for y, w in ((.3, .54), (1.75, .56), (2.2, .3), (2.38, .06)) for x in (-1, 1) for z in (-.86, -.7)], WOOD[1], bevel=.03)
seat((0, BOX_FLOOR + 1.35, -.68), (.74, 1.0, .06), CRIMSON)
for x in (-1, 1):
    seat((x * .55, BOX_FLOOR + .98, -.28), (.15, .12, .95), GOLD)
    seat((x * .55, BOX_FLOOR + .72, .12), (.12, .45, .12), GOLD * .8)
    lump(stones, put(x * .56, BOX_FLOOR + 1.88, -.78), .12, GOLD_LIT, n=7, bevel=0, ao=0)
emblem(stones, put(0, BOX_FLOOR + 1.4, -.63), right, .38, out=V((0, 0, 0)))
people.stand(*put(-1.45, BOX_FLOOR + .05, -.35), 1.06, 4)
people.stand(*put(1.45, BOX_FLOOR + .05, -.35), 1.06, 4)
# East: two horns, longer than a man, that were blown when a company marched out.
put, yaw, right, out = box_at(1)
for x in (-.85, .85):
    line = [(x, BOX_FLOOR + 1.32, -.75), (x, BOX_FLOOR + 1.2, -.2), (x, BOX_FLOOR + 1.0, .5), (x, BOX_FLOOR + .92, 1.2), (x, BOX_FLOOR + 1.02, 1.85), (x, BOX_FLOOR + 1.32, 2.4), (x, BOX_FLOOR + 1.62, 2.7)]
    size = [.035, .05, .07, .095, .13, .2, .36]
    for k, (p, q) in enumerate(zip(line, line[1:])):
        tube(stones, put(*p), put(*q), size[k], size[k + 1], BRASS_LIT if k % 2 else BRASS, n=9, bevel=0, ao=.05)
    lump(stones, put(x, BOX_FLOOR + 1.58, 2.66), .27, DEEP * .4, squash=.5, n=8, bevel=0, ao=0, jitter=0)
    for z in (.3, 1.05):
        beam(put, (x, BOX_FLOOR, z), (x, BOX_FLOOR + .95, z), .045, WOOD[3])
    people.stand(*put(x, BOX_FLOOR + .05, -1.0), 1.02, 2)

# ---- fires, and a string of pennants over the pass -------------------------------------------------------------------------------------------

EMBER, FLAME, WHITE_HOT = lin("d9713a"), lin("f0b24f"), lin("fff0c0")
def bowl(at, s=1., post=0.):
    """An iron bowl with a fire in it."""
    if post:
        stone(stones, at - UP * post / 2, (.95 * s, post, .95 * s), random.uniform(-3, 3), rough=.03, chips=2, tint=random.choice(MASON), bevel=.05)
        stone(stones, at + UP * .02, (1.15 * s, .16, 1.15 * s), random.uniform(-3, 3), rough=.02, chips=1, tint=MASON[2], bevel=.03)
    at = at + UP * .1
    hull(stones, [at + V((cos(t) * r, y, sin(t) * r)) * s for r, y in ((.2, 0), (.5, .3), (.54, .42)) for t in np.arange(0, 6.2, .7)], IRON, bevel=0, ao=.2)
    phase = random.uniform(0, 6.28)
    for k in range(5):
        # Tongues that lean together; u, how loose a point is, is how high it is.
        t, tall = k * 1.257 + phase, random.uniform(.75, 1.05) if k else 1.45
        foot = at + V((cos(t) * .2, .4, sin(t) * .2)) * s * (1 if k else 0) + (UP * .4 * s if not k else V())
        rings = [(0., .17), (.3, .19), (.65, .1), (1., .0)]
        rows = [[foot + V((cos(u) * r * s, h * tall * s, sin(u) * r * s)) - V((cos(t), 0, sin(t))) * (.16 * h * s if k else 0) for u in np.linspace(0, 2 * pi, 6)] for h, r in rings]
        core = foot + UP * tall * .4 * s
        glow = lambda p: WHITE_HOT.lerp(FLAME, clamp((p.y - foot.y) / (tall * s) * 2)).lerp(EMBER, clamp((p.y - foot.y) / (tall * s) * 1.8 - .7))
        sheet(fire, rows, glow, lambda c: c - core, uv=lambda i, _: (rings[i][0], (phase + k) % 6.2832 / 6.2832))
for side in (-1, 1):
    bowl(at_(side * (land.HIGH_TO + 1.3), 16.45, 2.2), 1.1, 2.7)
    bowl(at_(side * (land.WING[1] + 2.4), 17.0, .7), .85, 2.4)
    bowl(at_(side * 57, 23.05, 5.6), .95, 1.2)
ends = [V((side * 5.95, 8.3, 21.3)) for side in (-1, 1)]
string = [ends[0].lerp(ends[1], t) - UP * 4.4 * t * (1 - t) for t in np.linspace(0, 1, 13)]
for k, (p, q) in enumerate(zip(string, string[1:])):
    tube(stones, p, q, .03, .03, ROPE, n=4, bevel=0, ao=0)
    m, phase = p.lerp(q, .5), random.uniform(0, 6.28)
    for turn in (1, -1):
        tint = (CRIMSON if k % 2 else GOLD) * (1 if turn > 0 else .75)
        cloth.add([m - V((.27, 0, 0)), m + V((.27, 0, 0)), m - UP * .75], [[0, 1, 2][::turn]], [tint], [(0, phase / 6.2832), (0, phase / 6.2832), (.45, phase / 6.2832)])

# ---- who sits there -------------------------------------------------------------------------------------------------------------------------------

def fill(rows, where, near, spacing, wanted):
    """Groups with gaps between them; wanted: how full a row is (share)."""
    for k, (r, top) in enumerate(rows):
        for side, a, b in where(k, r):
            a += wide_as(.35, r)
            while a < b - wide_as(.3, r):
                rr = r + .56 + random.uniform(-.1, .14)
                p = at_(side * a, rr)
                a += wide_as(random.uniform(*spacing), r)
                if .5 + 1.1 * noise.noise(V((p.x * .34, 11 + k * 1.7, p.z * .34))) + random.uniform(-.2, .2) > wanted or not near(p):
                    continue
                people.stand(p.x, max(top, ground_at(p.x, p.z) - .05), p.z)
clear = lambda p: abs(p.x) > land.PASS_SIDE + .45
fill(land.LOWER, lambda k, r: spans(r, boxes=k > 0), clear, (.64, .84), 1.02)
fill(land.UPPER, lambda k, r: spans(r, doors=k < 2), lambda p: clear(p) and not (bearing(p.x, p.z) < 31.5 and math.hypot(p.x, p.z) < 25), (.7, 1.05), .66)
fill(land.WINGS[:3], lambda k, r: [(-1, *land.WING), (1, *land.WING)], lambda p: not hides(p.x, p.z, ground_at(p.x, p.z) + 2.3), (.8, 1.3), .56)

# ---- pines ----------------------------------------------------------------------------------------------------------------------------

def pine(x, z, tall, y=None):
    """A mountain pine: a bent trunk and a few flat clouds of needles, each with snow on it."""
    y, lean, turn = ground_at(x, z) if y is None else y, random.uniform(.04, .14) * tall, random.uniform(0, 2 * pi)
    line = [V((x + cos(turn) * lean * sin(t * 2.6), y - .3 + tall * t, z + sin(turn) * lean * sin(t * 2.6))) for t in (0, .3, .55, .8, 1)]
    for k, (p, q) in enumerate(zip(line, line[1:])):
        tube(stones, p, q, tall * (.034 - .006 * k), tall * (.028 - .006 * k), BARK[k % 3], n=6, bevel=0)
    dark, n = random.choice(NEEDLE), random.choice((4, 5, 5, 6))
    for k in range(n):
        t = .36 + .6 * k / (n - 1)
        c = line[0].lerp(line[-1], t) if k == n - 1 else V((x, y + tall * t, z)) + V((cos(turn + k * 2.3), 0, sin(turn + k * 2.3))) * tall * .15 * (1.15 - t) * 1.3
        r = tall * (.27 - .15 * t) * random.uniform(.9, 1.15)
        for _ in range(2):
            o = V((random.uniform(-.4, .4) * r, 0, random.uniform(-.4, .4) * r))
            ring = [c + o + V((cos(a) * r * random.uniform(.75, 1.08), random.uniform(-.1, .04) * r, sin(a) * r * random.uniform(.75, 1.08))) for a in np.arange(0, 6.2, .7)]
            hull(plants, ring + [c + o + V((cos(a) * r * .55, r * .34, sin(a) * r * .55)) for a in np.arange(.3, 6.2, 1.25)] + [c + o - V((0, r * .22, 0))], dark * random.uniform(.9, 1.15), bevel=0, ao=.45, jitter=.08)
            hull(plants, [c + o + V((cos(a) * r * .8 * random.uniform(.7, 1.05), r * .2, sin(a) * r * .8 * random.uniform(.7, 1.05))) for a in np.arange(0, 6.2, .8)]
                 + [c + o + V((cos(a) * r * .5, r * .42, sin(a) * r * .5)) for a in np.arange(.3, 6.2, 1.25)], SNOW.lerp(SNOW_BLUE, random.uniform(0, .35)), bevel=0, ao=.2, jitter=.03)

trees, tries = [], 0
while len(trees) < 46 and tries < 30000:
    tries += 1
    x, z = random.uniform(-50, 50), random.uniform(-24, 60)
    h, tall = ground_at(x, z), random.uniform(2.6, 5.4)
    if h < -9 or on_stands(x, z, 1.4) or inside_at(x, z) > -2.4 or max(abs(ground_at(x + .8, z) - h), abs(ground_at(x, z + .8) - h)) > .95:
        continue
    if noise.noise(V((x * .09, 4, z * .09))) < -.1 or any(math.hypot(x - p, z - q) < 1.7 for p, q in trees) or hides(x, z, h + tall * 1.02):
        continue
    trees.append((x, z))
    pine(x, z, tall)

# ---- the country beyond, sky and cloud ----------------------------------------------------------------------------------------------------------

def aired(c, x, z):
    return c.lerp(AIR, 1 - math.exp(-max(0, math.hypot(x, z) - 60) / 330))

def lay_far():
    xs, zs = spread((-300, -60, 8), (-60, 60, 5), (60, 300, 8)), spread((-120, 60, 9), (60, 200, 5), (200, 480, 9))
    x, z = np.meshgrid(xs, zs)
    y = far_height(x, z)
    # Under the near ground, and where that ends.
    y = np.where((np.abs(x) < 64) & (z < 68), -30, y)
    points, faces, colors, n = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())], [], [], len(xs)
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            for q in ([k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1], [k * n + i, (k + 1) * n + i + 1, k * n + i + 1]):
                a, b, c = (points[j] for j in q)
                if max(a.y, b.y, c.y) < -17 or min(a.y, b.y, c.y) < -29:
                    continue
                normal, m = (b - a).cross(c - a).normalized(), (a + b + c) / 3
                snowy = clamp((normal.y - .52 + .2 * noise.noise(m * .06) + (m.y - 40) * .0022) * 6)
                bare = CRAG[int(m.y / 7 + 3 * noise.noise(m * .02)) % 5].lerp(DEEP, .25)
                lit = .72 + .36 * max(0, normal.dot(SUN)) + random.uniform(-.03, .03)
                faces.append(q)
                colors.append(aired(bare.lerp(SNOW, snowy) * lit, m.x, m.z))
    far.add(points, faces, colors)
lay_far()

HORIZON, MIDDLE, ZENITH = lin("d5e6f7"), lin("86b7e8"), lin("3f7fcb")
def heaven(p):
    e = clamp((p.y + 10) / 420)
    return HORIZON.lerp(MIDDLE, clamp(e * 3.4)).lerp(ZENITH, clamp((e - .22) * 1.7))
dome = [[(sin(a) * cos(e) * 600, sin(e) * 600 - 30, cos(a) * cos(e) * 600) for a in np.linspace(-pi, pi, 49)] for e in np.radians([-6, 0, 3, 6, 10, 15, 21, 28, 38, 52, 70, 89.9])]
sheet(sky, dome, heaven, lambda c: V((0, 60, 0)) - c)

bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1)
small = bpy.context.object
PUFF = [V((v.co.x, v.co.z, v.co.y)) for v in small.data.vertices], [list(f.vertices)[::-1] for f in small.data.polygons]
bpy.data.objects.remove(small)
def cloud(x, y, z, r, puffs):
    for k in range(puffs):
        a, s = random.uniform(0, 2 * pi), random.uniform(0, 1) ** .7
        c = V((x + cos(a) * r * s * 1.5, y + r * .1 * (1 - s), z + sin(a) * r * s * .8))
        q = r * random.uniform(.32, .72) * (1.2 - .55 * s)
        points = [c + V((v.x, v.y * .5, v.z)) * q * (1 + .34 * noise.noise(v * 1.5 + c) + .16 * noise.noise(v * 3.4 + c)) for v in PUFF[0]]
        shade = [aired(MIST.lerp(lin("f2f6fd"), clamp((p.y - c.y + q * .25) / (q * .8))), p.x, p.z) for p in points]
        clouds.add(points, PUFF[1], [[shade[i] for i in f] for f in PUFF[1]])
for x, z, r in ((-16, -26, 7), (17, -27, 7), (-28, -20, 7), (29, -19, 7), (-9, -40, 9), (12, -41, 9), (-32, -36, 9), (34, -34, 9), (-46, -16, 9), (47, -14, 9), (0, -52, 10), (-24, -54, 10), (26, -54, 10)):
    cloud(x, -13.4 + random.uniform(-.8, .6), z, r, 9)
for _ in range(44):
    a, d = radians(random.uniform(-75, 75)), random.uniform(95, 330)
    cloud(sin(a) * d, -10 + d * .05 + random.uniform(-3, 6), cos(a) * d, 8 + d * .06, 7)
sheet(clouds, [[(x, -16.2, z) for x in np.linspace(-320, 320, 9)] for z in np.linspace(-160, 480, 9)], lambda p: aired(MIST, p.x, p.z), lambda c: UP)

# ---- out --------------------------------------------------------------------------------------------------------------------------------------------

modules = [ground, cliffs, stands, stones, plants, cloth, fire, far, sky, clouds, rail, people]
print("[land]", {m.name: m.tris() for m in modules}, "total", sum(m.tris() for m in modules), "pines", len(trees), "lances", LANCES, "people", len(people.people))
objects = export(ROOT / "FBX", modules)
objects["MG_Rail"].hide_render = objects["MG_Rail"].hide_viewport = True
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "MusterGroundLand.blend"), compress=True)

if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    preview(out, list(mats.values())[:-1], material("none", "4a9aa4"), [])
    nt = mats["sky"].node_tree
    emit = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(next(k for k in nt.nodes if k.type == "VERTEX_COLOR").outputs[0], emit.inputs[0])
    nt.links.new(emit.outputs[0], next(k for k in nt.nodes if k.type == "OUTPUT_MATERIAL").inputs[0])
    bpy.data.lights["Sun"].energy = 3.0
    # The people as their shader draws them, more or less: light, gold for her, pale blue for the players.
    nt = mats["crowd"].node_tree
    split, tint, lit = nt.nodes.new("ShaderNodeSeparateColor"), nt.nodes.new("ShaderNodeMix"), nt.nodes.new("ShaderNodeEmission")
    tint.data_type = "RGBA"
    side, light = nt.nodes.new("ShaderNodeMath"), nt.nodes.new("ShaderNodeMath")
    side.operation, light.operation = "LESS_THAN", "MULTIPLY_ADD"
    light.inputs[1].default_value, light.inputs[2].default_value = 1.2, .1
    tint.inputs[6].default_value, tint.inputs[7].default_value = (*lin("ffd88f"), 1), (*lin("b9dcff"), 1)
    nt.links.new(next(k for k in nt.nodes if k.type == "VERTEX_COLOR").outputs[0], split.inputs[0])
    nt.links.new(split.outputs[0], side.inputs[0]); nt.links.new(side.outputs[0], tint.inputs[0])
    nt.links.new(split.outputs[1], light.inputs[0]); nt.links.new(light.outputs[0], lit.inputs[1])
    nt.links.new(tint.outputs[2], lit.inputs[0])
    nt.links.new(lit.outputs[0], next(k for k in nt.nodes if k.type == "OUTPUT_MATERIAL").inputs[0])
    nt = mats["fire"].node_tree
    lit = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(next(k for k in nt.nodes if k.type == "VERTEX_COLOR").outputs[0], lit.inputs[0])
    nt.links.new(lit.outputs[0], next(k for k in nt.nodes if k.type == "OUTPUT_MATERIAL").inputs[0])
    scene, cam = bpy.context.scene, bpy.context.scene.camera
    cam.data.clip_end = 2000
    scene.render.resolution_x, scene.render.resolution_y = 1280, 720
    REST = crowd.REST
    moods = {
        "claps": {**REST, "beat": .5, "hers": (.8, .1, 0, 0)},
        "roars": {**REST, "beat": .5, "support": .5, "hers": (0, 1, 1, 0), "theirs": (0, 0, 0, 1)},
        "waves": {**REST, "beat": .3, "sway": 1, "wave": (.07, .11, 1)},
        "throws": {**REST, "beat": .3, "support": .2, "throw": (.93, .07, 1), "swing": .35, "hers": (0, .5, .3, 0)},
        "bows": {**REST, "support": .5, "bow": 1},
    }
    was, standing = None, None
    only = sys.argv[sys.argv.index("preview") + 2:]
    # below: how far under the middle of the picture the point stands that the camera follows (share of its height), as OverlookConfig has it.
    for name, x, y, z, pitch, back, below, mood in (
            ("01-ramp", 0, -1, -22, 14, 22, .3, None), ("02-ground", 0, 1, 0, 36, 22, .22, "claps"), ("03-north", 0, 1, 7, 36, 22, .22, "roars"), ("04-south", 0, 1, -8, 36, 22, .22, "waves"),
            ("05-west", -8, 1, 3, 36, 22, .22, "throws"), ("06-first-view", 0, 3, 4, 8, 26, 0, None), ("07-boxes", 0, 4, 19, 20, 15, 0, "bows"), ("08-near", -13, 2.5, 13, 18, 9, 0, "roars"),
            ("09-east", 15, 3, 4, 24, 15, 0, "waves"), ("10-whole", 0, 0, 0, 55, 78, 0, None)):
        if only and name[:2] not in only:
            continue
        if mood != was:
            was = mood
            if standing:
                bpy.data.objects.remove(standing)
            objects["MG_Crowd"].hide_render = mood is not None
            standing = people.build(moods[mood]) if mood else None
        a = radians(pitch)
        lift = math.tan(radians(20)) * 2 * below * back
        cam.location = V((-x, -z, y)) + V((0, cos(a), sin(a))) * back + V((0, -sin(a), cos(a))) * lift
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(out / f"{name}.png")
        bpy.ops.render.render(write_still=True)
print("PASS")
