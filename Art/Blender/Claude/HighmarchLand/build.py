"""Claude's Highmarch road: a whole mountain stage as one sculpted land (docs/DECISIONS.md D51). A study of terrain and route.

Modelled toward docs/gameplay/highmarch/01-keep.png and docs/splashart/14-highmarch.png: grey cliffs under snow, a walled road
over a gorge full of cloud, a gate with swept roofs, a keep behind it and snow peaks beyond.
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
The shape of the ground is in land.py. Nothing of ChatGPT's Art/Blender/Highmarch is used or changed.

Coordinates are Unity's own (x east, y up, z north, metres) and every module is placed at the origin:
  HM_Land    the ground near the way, and what players stand on      HM_Cliff   rock broken from it, ice, snow caps
  HM_Stone   road, steps, retaining walls, parapets, the gate, pylons, bridges
  HM_Plants  pines, banners                                          HM_Light   lanterns and lit windows
  HM_Far     the country beyond, the keep, the viaduct (its distance is painted on)
  HM_Sky     the sky                                                 HM_Cloud   the cloud in the gorge
  HM_Rail    never shown: the edge of the walkable ground, straight up, and the bridges' decks, as collision
  HM_Glow    ice that shines in the cave                             HM_CaveTop the mountain over the cave, and the frozen fall
  HM_GateHouse, HM_GateCloth, HM_GateLight   the gate, taken away while somebody is behind it
Pieces that move have their own origin: HM_LeafL and HM_LeafR (the gate's leaves, in place), HM_Board (a weak board, 1.6 m long and
2 m wide), HM_LiftFloor, HM_Wheel and HM_Lever (the winch: one wheel, two levers), HM_Parcel, HM_Car. places.json says where they go, and what is solid.
"""
import json
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
from scenekit import *
from landkit import *
import land
from land import LANDING, TURN, TARN, SPAN, FORECOURT, LOW, CAMP, WATCH, GALLERY, HALL, INNER, GATE_Z, NORTH, BOARD, BRIDGES, SPANS, LIFT, walk, height, far_height

random.seed(60)
bpy.ops.wm.read_factory_settings(use_empty=True)

class Soft(Module):
    def build(self):
        o = super().build()
        o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
        return o

mats = {n: material("HM_" + n, "ffffff") for n in ("painted", "leafy", "light", "far", "sky", "cloud", "glow", "unseen")}
ground, cliffs, stones = Module("HM_Land", mats["painted"]), Module("HM_Cliff", mats["painted"]), Module("HM_Stone", mats["painted"])
plants, lights, far = Module("HM_Plants", mats["leafy"]), Module("HM_Light", mats["light"]), Module("HM_Far", mats["far"])
sky, clouds, rail = Soft("HM_Sky", mats["sky"]), Soft("HM_Cloud", mats["cloud"]), Module("HM_Rail", mats["unseen"])
glows, lid = Module("HM_Glow", mats["glow"]), Module("HM_CaveTop", mats["painted"])
PLACES = {"boards": [], "bridges": [], "solids": [], "lamps": []}
day = Module("HM_Day", mats["glow"])                                 # daylight in the cave's way out, seen only from inside
def solid(x, y, z, w, h, d, yaw=0.):
    """Something nobody walks through: a box that stands on y."""
    PLACES["solids"].append({"at": [round(float(k), 3) for k in (x, y + h / 2, z)], "size": [w, h, d], "yaw": round(float(yaw), 2)})

near = Survey(-58, 82, -42, 157)
INSIDE, PATH = walk(near.x, near.z)
FIRM = walk(near.x, near.z, bridges=False)[0]
GROUND, ROOF = height(near.x, near.z), land.roof(near.x, near.z)
OUTSIDE = walk(near.x, near.z, cave=False)[0]
CUT = land.mountain(near.x, near.z) - GROUND
CAVE_IN, CAVE_Y = land.cave(near.x, near.z)
CAVE_CAP, OPEN_CAP = np.minimum(land.view_cap(near.x, near.z), 99), np.minimum(land.open_cap(near.x, near.z), 99)
PATCH, FINE = rough(near.x, near.z, 6, 73), rough(near.x, near.z, 1.4, 77, 2)
inside_at, path_at, ground_at = (lambda x, z: near.at(INSIDE, x, z)), (lambda x, z: near.at(PATH, x, z)), (lambda x, z: near.at(GROUND, x, z))
firm_at, patch_at, fine_at = (lambda x, z: near.at(FIRM, x, z)), (lambda x, z: near.at(PATCH, x, z)), (lambda x, z: near.at(FINE, x, z))
clamp = lambda v, a=0., b=1.: max(a, min(b, v))
roof_at, outside_at = (lambda x, z: near.at(ROOF, x, z)), (lambda x, z: near.at(OUTSIDE, x, z))
covered = lambda x, z, y: -42 < x < 6 and 60 < z < 114 and roof_at(x, z) > y + .9 and roof_at(x, z) - ground_at(x, z) > .5

def hides(x, z, top, inside_at=None):
    """Whether something this tall would stand between the camera (looking north, 50 degrees down) and somebody walking."""
    inside_at = inside_at or globals()["inside_at"]
    return any(inside_at(x + side, z + back) > 0 and top - path_at(x + side, z + back) > back * 1.19 + .5 for back in np.arange(.4, 14, .5) for side in (-.8, 0, .8))

def outward(x, z):
    d = .25
    a, b = inside_at(x + d, z) - inside_at(x - d, z), inside_at(x, z + d) - inside_at(x, z - d)
    size = math.hypot(a, b) or 1
    return -a / size, -b / size

# ---- colours --------------------------------------------------------------------------------------------------------------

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
    if covered(x, z, y):
        # In the cave the stone is under ice.
        c = c.lerp(CHILL, clamp(.6 + .5 * streak, .35, .85)) * .8
    return c

def snow_at(x, z, y=None):
    if y is not None and covered(x, z, y):
        return FROST.lerp(CHILL, clamp(.35 + patch_at(x, z) * .6 - fine_at(x, z) * .4)) * .85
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
bedrock, lidrock, PLAIN = Bedrock(), Bedrock(lid), V((1, 1, 1))

def rock(at, size, yaw=0., pitch=0., roll=0., n=16, flat=.8, into=None, **kw):
    """A piece of the mountain: neither box nor ball."""
    put, points = frame(at, yaw, pitch, roll), []
    for _ in range(n):
        d = V([random.gauss(0, 1) for _ in range(3)]).normalized()
        p = V([math.copysign(abs(c) ** .5, c) for c in d]) * random.uniform(.84, 1.06)
        if abs(p.y) > flat:
            p.y = math.copysign(flat + random.uniform(0, .08), p.y)
        points.append(put(V((p.x * size[0] / 2, p.y / flat * size[1] / 2, p.z * size[2] / 2))))
    rises = lambda cap: any(at[1] + size[1] / 2 > near.at(cap, at[0] + e * size[0] / 2, at[2] + f * size[2] / 2) for e in (-1, 0, 1) for f in (-1, 0, 1))
    if rises(OPEN_CAP):
        return
    if into in (None, bedrock) and -44 < at[0] < 8 and 52 < at[2] < 114 and rises(CAVE_CAP):
        # What would stand before the cave's floor belongs to the lid, and goes when it goes.
        into = lidrock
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

# ---- the ground --------------------------------------------------------------------------------------------------------------

PAVED = [curve(n) for n in (land.RAMP, land.STAIR, land.DOWN, land.CARVED, land.CRAG_PATH, land.INNER_STAIR)]
def paved(x, z):
    """How far inside the built road, rather than the trodden snow, a place is."""
    d = trail(x, z, PAVED)[0]
    for i in (0, 1, 3, 4, 5, 6):
        kind, shape, _ = land.LEVELS[i]
        d = np.maximum(d, in_rect(x, z, shape) if kind == "rect" else shape[2] - np.hypot(x - shape[0], z - shape[1]))
    return d
BUILT = paved(near.x, near.z)
built_at = lambda x, z: near.at(BUILT, x, z)

def lay_ground():
    xs = spread((-58, -38, 1.75), (-38, 57, .5), (57, 82, 1.5))
    zs = spread((-42, -30, 1.75), (-30, 153, .5), (153, 156, 1))
    x, z = np.meshgrid(xs, zs)
    inside, _ = walk(x, z, bridges=False)
    step = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    loose = np.where(inside < -.7, .3, 0) * step
    rng = np.random.default_rng(60)
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    y, (inside, _), built = height(x, z), walk(x, z, bridges=False), paved(x, z)
    n, m, index, points, faces, colors = len(xs), len(zs), {}, [], [], []

    def corner(k, i):
        if (k, i) not in index:
            index[k, i] = len(points)
            points.append(V((x[k, i], y[k, i], z[k, i])))
        return index[k, i]

    def paint(k, i, up, tone):
        px, py, pz, w = x[k, i], y[k, i], z[k, i], inside[k, i]
        bit = fine_at(px, pz)
        if w < .1 and near.at(CUT, px, pz) > .15:
            # The mountain cut open so that the camera can look in: seen only with the lid off.
            return SECTION.lerp(rock_at(px, py, pz, bit) * .55, clamp(1.1 + w * .55, .12, 1)) * (.9 + .1 * tone)
        if up < .7 and w < .1:
            return rock_at(px, py, pz, bit) * tone
        c = snow_at(px, pz, py)
        # Trodden snow on the shelf; between the road's stones it is swept thin.
        trod = clamp((w - .2 + bit * .5) / 1.1)
        if built[k, i] > w - .3:
            c = c.lerp(GROUT.lerp(PACKED, clamp(.45 + bit * .8 + patch_at(px, pz) * .6)), clamp((w - .1 + bit * .3) / .7))
        else:
            c = c.lerp(FROST if covered(px, pz, py) else PACKED, trod * .85)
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

def lay_lid():
    """The mountain over the cave. It dips just under the ground all round its edge, and leaves the cave's two mouths open."""
    xs, zs = np.arange(-42, 6, .5), np.arange(58, 114, .5)
    x, z = np.meshgrid(xs, zs)
    top, base = land.roof(x, z), height(x, z)
    over = top - base > .5
    y = np.where(over, top, base - .06)
    points = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())]
    doors, faces, colors, n = [(-3, 69.2, 14.4), (-3.2, 70.6, 14.2), (-4.6, 106.4, 13.3), (-3.2, 105.6, 13.8), (-2.2, 104.9, 14)], [], [], len(xs)
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            if not over[k:k + 2, i:i + 2].any():
                continue
            for q in ([k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1], [k * n + i, (k + 1) * n + i + 1, k * n + i + 1]):
                a, b, c = (points[j] for j in q)
                m, normal = (a + b + c) / 3, (b - a).cross(c - a).normalized()
                if any(math.hypot(m.x - p, m.z - r) < (3 if r < 72 else 2.3) and m.y < f + 4.4 for p, r, f in doors):
                    continue
                tone = .8 + .2 * max(0, normal.dot(SUN)) + random.uniform(-.025, .025) * (1 if normal.y > .7 else 2.4)
                faces.append(q)
                colors.append([(snow_at(p.x, p.z) if normal.y > .7 else rock_at(p.x, p.y + 2, p.z, fine_at(p.x, p.z))) * tone for p in (a, b, c)])
    lid.add(points, faces, colors)
lay_lid()

# ---- the edge people can't cross, and the bridges' decks ----------------------------------------------------------------------

gx, gz = np.arange(-37, 57, .25), np.arange(-29, 153, .25)
mx, mz = np.meshgrid(gx, gz)
EDGE = contour(walk(mx, mz)[0] + .06, gx, gz)
for a, b in EDGE:
    low = min(path_at(*a), path_at(*b))
    points = [V((p[0], low + h, p[1])) for p in (a, b) for h in (-1.4, 4.2)]
    rail.add(points, [[0, 1, 3, 2]], [WHITE])        # one sheet for each side
    rail.add(points, [[2, 3, 1, 0]], [WHITE])

def across(a, b, r):
    """The unit vectors along a line and to its left, and corners r to each side of its ends."""
    d = V((b[0] - a[0], 0, b[1] - a[1]))
    d.normalize()
    return d, V((-d.z, 0, d.x))

class Deck:
    """A bridge's floor, measured along it from its first end."""
    def __init__(self, name, a, b, y0, y1, w, holes, weak):
        self.name, self.w, self.weak = name, w, [(s, s + BOARD) for s in weak]
        self.d, self.side = across(a, b, w)
        self.long, self.start, self.end = math.hypot(b[0] - a[0], b[1] - a[1]), V((a[0], y0, a[1])), V((b[0], y1, b[1]))
        self.rise, self.yaw = (y1 - y0) / self.long, degrees(math.atan2(self.d.x, self.d.z))
        self.gone = sorted([(p, q) for p, q, e in holes if e == 0] + self.weak)       # no floor at all
        self.half = [h for h in holes if h[2]]
        self.holes = [(p, q) for p, q, e in holes if e == 0]
    def at(self, s, off=0., up=0.):
        return self.start + self.d * s + self.side * off + V((0, self.rise * s + up, 0))
    def spans(self, cuts, first, last):
        """What is left of first..last without the cuts."""
        out = []
        for p, q in sorted(cuts):
            out.append((first, p))
            first = q
        return [(p, q) for p, q in out + [(first, last)] if q - p > .05]
DECKS = [Deck(*bridge) for bridge in BRIDGES]
for deck in DECKS:
    w, bank = deck.w + .3, lambda p: [round(k, 3) for k in p]
    for p, q in deck.spans(deck.gone + [h[:2] for h in deck.half], -.4, deck.long + (0 if deck.name == "Jetty" else .4)):
        rail.add([deck.at(p, w), deck.at(q, w), deck.at(q, -w), deck.at(p, -w)], [[0, 1, 2, 3]], [WHITE])
    for p, q, e in deck.half:
        u, v = (0, -w) if e > 0 else (w, 0)
        rail.add([deck.at(p, u), deck.at(q, u), deck.at(q, v), deck.at(p, v)], [[0, 1, 2, 3]], [WHITE])
    if deck.gone or deck.half:
        PLACES["bridges"].append({"name": deck.name, "from": bank(deck.start), "to": bank(deck.end), "halfWidth": deck.w, "fromBank": bank(deck.at(-1.5)), "toBank": bank(deck.at(deck.long + 1.5))})
    for p, q in deck.weak:
        PLACES["boards"].append({"bridge": deck.name, "at": bank(deck.at((p + q) / 2)), "yaw": round(deck.yaw, 3), "pitch": round(-degrees(math.atan(deck.rise)), 3), "wide": deck.w})

# ---- cliffs: broken faces -----------------------------------------------------------------------------------------------------

STRUCTURES = [(18, 46, 118.2, 125.4), (20, 44, 150.8, 158), (2, 8, -14, -9)]
near_rect = lambda x, z, r, by: r[0] - by <= x <= r[1] + by and r[2] - by <= z <= r[3] + by
free = lambda x, z, by=0.: not any(near_rect(x, z, r, by) for r in STRUCTURES)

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
crags(-46, 74, -36, 154, -15., 46, height, ground_at, inside_at, lambda x, z: True, bedrock)
is_lid = lambda x, z: -42 < x < 6 and 60 < z < 114 and roof_at(x, z) - ground_at(x, z) > .4
crags(-42, 6, 60, 114, 11., 30, land.roof, roof_at, outside_at, lambda x, z: is_lid(x, z) and min(math.hypot(x + 2.8, z - 70), math.hypot(x + 3, z - 105.4)) > 4.5, Bedrock(lid))

placed, tries = 0, 0
while placed < 170 and tries < 20000:
    # Fallen blocks, half drowned in snow.
    tries += 1
    x, z = random.uniform(-36, 58), random.uniform(-30, 150)
    h, w = ground_at(x, z), inside_at(x, z)
    r = random.uniform(.35, 1.) if random.random() < .75 else random.uniform(1.1, 2.)
    if h < -11 or w > -r - .1 or is_lid(x, z) or not free(x, z, r) or hides(x, z, h + r * 1.2) or max(abs(ground_at(x + 1, z) - h), abs(ground_at(x, z + 1) - h)) > 1.1:
        continue
    rock((x, h + r * .25, z), (r * 2, r * random.uniform(1.4, 2.2), r * random.uniform(1.4, 2)), random.uniform(0, 180), random.uniform(-14, 14), random.uniform(-14, 14), n=12, bevel=.05)
    placed += 1

def drift(x, z, r, tall, y=None):
    """A soft heap of snow."""
    y = ground_at(x, z) if y is None else y
    rows = [[(x + cos(a) * r * s * (1 + .18 * noise.noise(V((cos(a) * 2 + x, z, sin(a) * 2)))), y - .15 + (tall + .15) * (1 - s * s) ** .8, z + sin(a) * r * s * (1 + .18 * noise.noise(V((cos(a) * 2 + x, z, sin(a) * 2)))))
             for a in np.linspace(0, 2 * pi, 12)] for s in (1, .8, .5, .22, .01)]
    light, dark = (FROST, CHILL) if covered(x, z, y) else (SNOW, SNOW_BLUE)
    sheet(cliffs, rows, lambda p: light.lerp(dark, clamp(1 - (p.y - y) / max(tall, .1)) * .7), lambda c: V((0, 1, 0)))

# ---- the road: flagstones, steps, walls ------------------------------------------------------------------------------------------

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

ramp = curve(land.RAMP)
road([(-8, -5), (8.4, -5), (8.4, 11.4), (-8, 11.4)], .25, (.8, 2.4))
road([(33, 36), (44, 36), (44, 47), (33, 47)], .5, (.7, 2.))
road([(23.2, 106.4), (40.8, 106.4), (40.8, 119), (23.2, 119)], 0, (.9, 2.6), keep=-.6)
road([(29.4, 119), (34.6, 119), (34.6, 126), (29.4, 126)], 0, (.6, 1.6), keep=-9)
road([(21.2, 126), (42.8, 126), (42.8, 142.8), (21.2, 142.8)], 0, (1.2, 3.4), keep=-.5)
road([(28.2, 148.6), (35.8, 148.6), (35.8, 151.4), (28.2, 151.4)], 0, (.6, 1.6), keep=-9)
k = 5
while k < len(ramp) - 8:
    a, b, after = ramp[k], ramp[k + 3], ramp[k + 4]
    road([beside(a, ramp[k + 1], a[3] * .95, 1), beside(b, after, b[3] * .95, 1), beside(b, after, b[3] * .95, -1), beside(a, ramp[k + 1], a[3] * .95, -1)], math.atan2(b[1] - a[1], b[0] - a[0]), (.6, 1.7))
    k += 3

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
for nodes in (land.STAIR, land.DOWN, land.CARVED, land.CRAG_PATH, land.INNER_STAIR):
    steps(nodes)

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
for line in sides(land.RAMP):
    masonry(line, 11)
masonry(circle(0, 3, 8.6), 8, gap=4.6)
masonry(circle(38.4, 41.4, 5.8), 8, gap=4.4)
for line in sides(land.STAIR):
    masonry(line, 9, gap=4.4)
for line in sides(land.DOWN) + sides(land.CARVED) + sides(land.CRAG_PATH):
    masonry(line, 4, parapet=.34, gap=6.5, lamps=3)
masonry([(23, 119), (23, 106.6), (41, 106.6), (41, 119)], 11, gap=4.4)
masonry([(21, 126), (21, 143), (43, 143), (43, 126)], 12, gap=4.4)
for line in sides(land.INNER_STAIR):
    masonry(line, 5, gap=3.4, lamps=1)

# The shelf, the cleft and the tarn have no wall: rocks and heaped snow mark where the ground ends.
taken = []
for a, b in sorted(EDGE, key=lambda e: (round(e[0][0] * .3), e[0][1])):
    x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
    size = random.uniform(.5, 1.5)
    if built_at(x, z) > -.9 or firm_at(x, z) < -.3 or near_rect(x, z, LIFT, .8) or any(math.hypot(x - p, z - q) < (size + r) * .55 for p, q, r in taken):
        continue
    ox, oz = outward(x, z)
    taken.append((x, z, size))
    drop = path_at(x, z) - ground_at(x + ox * 2.4, z + oz * 2.4)
    if random.random() < (.72 if drop > .8 else .4):
        rock((x + ox * (.25 + size * .3), path_at(x, z) + .12, z + oz * (.25 + size * .3)), (size, random.uniform(.6, 1.05), size * random.uniform(.55, .8)), degrees(math.atan2(ox, oz)) + random.uniform(-15, 15), n=12, bevel=.04)
    else:
        drift(x + ox * size * .3, z + oz * size * .3, size * random.uniform(.8, 1.15), random.uniform(.2, .36), y=path_at(x, z))

# ---- the tarn: ice under blown snow, and a fall that froze ------------------------------------------------------------------------

lake = [(1.2 + cos(t) * (5.6 + .7 * sin(3 * t + 1)), 60.4 + sin(t) * (4.7 + .5 * cos(2 * t))) for t in np.linspace(0, 2 * pi, 26)[:-1]]
for piece in cut(lake, .6, (1.2, 5), askew=38):
    loop = inset(piece, .035)
    if len(loop) < 3 or area(loop) < .1:
        continue
    mx_, mz_ = sum(p[0] for p in loop) / len(loop), sum(p[1] for p in loop) / len(loop)
    tint = random.choice(ICE).lerp(SNOW, clamp(.15 + patch_at(mx_, mz_) * 1.2 + (math.hypot(mx_ - 1.2, mz_ - 60.4) - 3.6) * .3, 0, .8))
    hull(cliffs, [V((p, TARN + h, q)) for p, q in loop for h in (.03, -.08)], tint, bevel=.02, ao=0, jitter=.04, edge=.12)

# Its way in is a gap in the ice, dark behind.
fall, gap = (-3.6, 69.4), -2.7
for k in range(64):
    # Water that stopped on its way down: columns, thick at the top and where they meet the ice.
    x, z = fall[0] + random.uniform(-4.2, 4.2), fall[1] + random.uniform(-.9, .9)
    top, foot = 24.6 + random.uniform(-1.5, .4) - abs(x - fall[0]) * .6, TARN + random.choice((0, 0, .5, random.uniform(1.5, 5)))
    if abs(x - gap) < 2.1:
        foot = TARN + random.uniform(4.2, 5.6)
    y, r = top, random.uniform(.34, .72)
    while y > foot:
        h = random.uniform(1.2, 2.4)
        low = max(y - h, foot)
        thin = r * (random.uniform(.55, 1.05) if low > foot + .1 or foot < TARN + .6 else .06)
        tube(lid, (x, low, z - .05 * (top - low)), (x, y, z - .05 * (top - y)), thin, r, random.choice(ICE).lerp(SNOW, random.uniform(0, .45)), n=7, bevel=.03, ao=.15)
        y, r = low, thin
for k in range(12):
    drift(gap + random.choice((-1, 1)) * random.uniform(2.9, 4.6), fall[1] - 1. + random.uniform(-.6, .6), random.uniform(.7, 1.3), random.uniform(.4, .9))

# ---- the bridges ------------------------------------------------------------------------------------------------------------------

def rope(a, b, sag, r=.035, n=6):
    line = [V(a).lerp(V(b), t) - V((0, sag * 4 * t * (1 - t), 0)) for t in np.linspace(0, 1, n + 1)]
    for p, q in zip(line, line[1:]):
        tube(stones, p, q, r, r, ROPE, n=5, bevel=0, ao=0)

def broken(deck, s, turn):
    """What is left where boards have gone: short ends that hang."""
    for k in range(5):
        off = deck.w * (-.8 + .4 * k) + random.uniform(-.1, .1)
        at = deck.at(s + turn * .14, off, -.12)
        tube(stones, at - deck.d * turn * .3, at + deck.d * turn * random.uniform(.05, .3) - V((0, random.uniform(.02, .2), 0)), .06, .03, random.choice(TIMBER), n=5, bevel=0)

for deck in DECKS:
    d, side, w, long = deck.d, deck.side, deck.w, deck.long
    s_ = -.35
    far_end = 0 if deck.name == "Jetty" else .35       # the lift comes up past the jetty's end
    while s_ < long + far_end:
        wide = min(random.uniform(.24, .36), long + far_end - s_ + .02)
        m, lost = s_ + wide / 2, [e for q, r, e in deck.half if q < s_ + wide / 2 < r]
        s_ += wide
        if any(q < m < r for q, r in deck.gone):
            continue
        p = deck.at(m, random.uniform(-.07, .07) + (-lost[0] * w * .54 if lost else 0), -.06 + random.uniform(-.012, .012))
        snowy = clamp(.5 * noise.noise(V((p.x * .7, 2, p.z * .7))) + random.uniform(-.1, .3), 0, .7)
        stone(stones, p, ((w if lost else 2 * w) + random.uniform(-.1, .3), .12, wide * .93), deck.yaw + random.uniform(-1, 1), rough=.012, chips=0, tint=random.choice(TIMBER).lerp(SNOW, snowy), bevel=.015, ao=0)
    for q, r in deck.spans(deck.gone, -.8, long + (0 if deck.name == "Jetty" else .8)):
        for e in (-1, 0, 1):
            tube(stones, deck.at(q, e * w * .8, -.27), deck.at(r, e * w * .8, -.27), .14, .14, TIMBER[1], n=6, bevel=0)
    for q, r in deck.holes:
        broken(deck, q, 1); broken(deck, r, -1)
    count_ = max(3, round(long / 3.1))
    for e in (-1, 1):
        heads = []
        for i in range(count_ + 1):
            p = deck.at(long * i / count_, e * (w + .16))
            tube(stones, p - V((0, .5, 0)), p + V((0, 1.15, 0)), .09, .075, random.choice(TIMBER), n=6, bevel=.01)
            lump(cliffs, p + V((0, 1.18, 0)), .13, SNOW, squash=.6, n=8, bevel=0, ao=.1)
            heads.append(p + V((0, 1.0, 0)))
        for p, q in zip(heads, heads[1:]):
            rope(p, q, .16)
            rope(p - V((0, .45, 0)), q - V((0, .45, 0)), .1, .025)
    for i in range(1, count_):
        # Trestles, braced back to the rock.
        m = long * i / count_
        if i in (1, count_ - 1) and deck.name != "Jetty":
            for e in (-1, 1):
                tube(stones, deck.at(m, e * w * .7, -.3), deck.at(long * (i + (-.9 if i == 1 else .9)) / count_, e * w * .5, -4.2), .13, .15, random.choice(TIMBER), n=6, bevel=0)
        elif i % 2 == 0 or deck.name == "Jetty":
            for e in (-1, 1):
                tube(stones, deck.at(m, e * w * .75, -.3), deck.at(m, e * w * 1.15, -14), .15, .2, random.choice(TIMBER), n=6, bevel=0)
            for k in range(3):
                e = (-1) ** k
                tube(stones, deck.at(m, e * w * .85, -1.2 - k * 2.6), deck.at(m, -e * w * .95, -3.6 - k * 2.6), .08, .08, random.choice(TIMBER), n=5, bevel=0)

# A weak board: old wood that has split, lashed once already.
board, OLD = Module("HM_Board", mats["painted"]), [lin(h) for h in ("4d3a2f", "5a4537", "43332b")]
z_ = -BOARD / 2
while z_ < BOARD / 2 - .05:
    wide = min(random.uniform(.26, .36), BOARD / 2 - z_)
    cut_ = random.uniform(-.5, .5)
    for a, b in ((-1.02, cut_ - .02), (cut_ + .02, 1.02)):
        stone(board, ((a + b) / 2, -.06 + random.uniform(-.03, .01), z_ + wide / 2), (b - a, .11, wide * .86), random.uniform(-3, 3), rough=.02, chips=2, tint=random.choice(OLD), bevel=.015, ao=.1)
    z_ += wide
for x in (-.7, .7):
    tube(board, (x, -.2, -BOARD / 2), (x, -.2, BOARD / 2), .06, .05, OLD[0], n=5, bevel=0)
    tube(board, (x - .16, .02, -.1), (x + .16, .02, .12), .035, .035, ROPE, n=5, bevel=0, ao=0)

# ---- banners ------------------------------------------------------------------------------------------------------------------------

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

for x, z in ((-6.6, 8.2), (7.6, 9.6), (44.2, 40.2), (27, 104.8), (37, 104.8), (24.4, 116.6), (39.6, 116.6), (16.9, 79.9), (22.2, 141.6), (41.8, 141.6), (27.4, 148.8), (36.6, 148.8)):
    ox, oz = outward(x, z)
    if inside_at(x, z) > -.3:
        x, z = x + ox * (inside_at(x, z) + .55), z + oz * (inside_at(x, z) + .55)
    banner(x, path_at(x - ox * .8, z - oz * .8) - .1, z)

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

trees, tries = [], 0
while len(trees) < 190 and tries < 70000:
    tries += 1
    x, z = random.uniform(-44, 72), random.uniform(-24, 152)
    h, w, tall = ground_at(x, z), inside_at(x, z), random.uniform(2.6, 5.6)
    if near.at(OPEN_CAP, x, z) < 98:
        continue
    if is_lid(x, z):
        h, w = roof_at(x, z), outside_at(x, z)
        if min(math.hypot(x + 2.8, z - 70), math.hypot(x + 3, z - 105.4)) < 4 or math.hypot(x + 17.5, z - 74) < 3 or x > -9 and z > 85:
            continue
        slope = max(abs(roof_at(x + .8, z) - h), abs(roof_at(x, z + .8) - h))
        if slope < 1.1 and w < -.75 and not any(math.hypot(x - p, z - q) < 1.7 for p, q in trees) and not hides(x, z, h + tall, outside_at):
            # On the cave's lid, so they go when it goes.
            kept, stones, plants = (stones, plants), lid, lid
            trees.append((x, z))
            pine(x, z, tall, h)
            stones, plants = kept
        continue
    if h < -9 or w > -.75 or not free(x, z, 1.4) or max(abs(ground_at(x + .8, z) - h), abs(ground_at(x, z + .8) - h)) > .85:
        continue
    if noise.noise(V((x * .09, 4, z * .09))) < -.12 or any(math.hypot(x - p, z - q) < 1.7 for p, q in trees) or hides(x, z, h + tall * 1.02):
        continue
    trees.append((x, z))
    pine(x, z, tall)

# ---- the gate ---------------------------------------------------------------------------------------------------------------------------

GX, FLOOR = 32., FORECOURT
# Everything of the gate that would hide whoever has gone through it.
gatehouse, gatecloth, gatelight = Module("HM_GateHouse", mats["painted"]), Module("HM_GateCloth", mats["leafy"]), Module("HM_GateLight", mats["light"])
outer = stones, plants, lights
stones, plants, lights = gatehouse, gatecloth, gatelight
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

SPRING, HALF = 2.9, 2.7
def opening(x, y):
    dx, dy = abs(x - GX), y - FLOOR - SPRING
    return dx < HALF + .1 and (dy < 0 or math.hypot(dx, dy) < HALF + .35)
courses(20.4, 43.6, FLOOR - 3, FLOOR + 8.2, GATE_Z + .9, opening)
for x0, x1, y0, y1 in ((20.4, GX - HALF - .1, FLOOR - 3, FLOOR + 8.2), (GX + HALF + .1, 43.6, FLOOR - 3, FLOOR + 8.2), (GX - HALF - .1, GX + HALF + .1, FLOOR + SPRING + HALF, FLOOR + 8.2)):
    box(stones, ((x0 + x1) / 2, (y0 + y1) / 2, GATE_Z + 3.6), (x1 - x0, y1 - y0, 5), tint=MASON[1], bevel=.05)
# Its back, seen from the yard only as the gate comes and goes.
courses(20.4, 43.6, FLOOR - .1, FLOOR + 8.2, GATE_Z + 6.1, opening)
for k in range(13):
    a = pi * (k + .5) / 13
    stone(stones, (GX + cos(a) * (HALF + .35), FLOOR + SPRING + sin(a) * (HALF + .35), GATE_Z + .78), (.62, .68, .95), 0, rough=.02, chips=1, tint=MASON[2] if k % 2 else PAVE[2], roll=degrees(a) - 90, bevel=.04)
for e in (-1, 1):
    courses(GX + e * (HALF + .35) - .36, GX + e * (HALF + .35) + .36, FLOOR - .1, FLOOR + SPRING, GATE_Z + .74, deep=.9, course=.72, tints=[MASON[2]])
# Two shut leaves of old red timber, barred with gold. They part into the walls.
leaves = {e: Module("HM_Leaf" + "RL"[e < 0], mats["painted"]) for e in (-1, 1)}
for e, leaf in leaves.items():
    for k in range(5):
        x = GX + e * (.29 + k * .57)
        tall = SPRING + math.sqrt(max(.2, (HALF + .3) ** 2 - (x - GX) ** 2))
        box(leaf, (x, FLOOR + tall / 2, GATE_Z + 1.5), (.55, tall, .22), tint=lin(("7c2b36", "6b2430", "87323c")[k % 3]), bevel=.03)
    for y in (.7, 2.2, 3.7):
        box(leaf, (GX + e * 1.42, FLOOR + y, GATE_Z + 1.36), (2.6, .2, .12), tint=GOLD, bevel=.03)
        for k in range(4):
            box(leaf, (GX + e * (.4 + k * .65), FLOOR + y, GATE_Z + 1.28), (.15, .15, .1), 0, GOLD_LIT, bevel=.03)
    tube(leaf, (GX + e * .42, FLOOR + 1.75, GATE_Z + 1.24), (GX + e * .42, FLOOR + 1.75, GATE_Z + 1.36), .26, .26, GOLD_LIT, n=12, bevel=.03)
box(stones, (GX, FLOOR + 8.3, GATE_Z + 3.4), (23.8, .3, 6.2), tint=MASON[2], bevel=.05)
for k in range(12):
    x = 21.2 + k * 1.97
    stone(stones, (x, FLOOR + 8.85, GATE_Z + .7), (1.15, .95, .7), rough=.03, chips=1, tint=random.choice(MASON), bevel=.05)
    stone(stones, (x, FLOOR + 9.36, GATE_Z + .7), (1.25, .16, .8), rough=.03, chips=1, tint=SNOW, bevel=.05, ao=.1)

def pavilion(x, y, z, w, d, h, over, bays, module=stones, glow=lights):
    """Crimson posts, plaster and lit paper between them, under a swept roof."""
    box(module, (x, y + h / 2, z), (w - .5, h, d - .5), tint=lin("d9cbb8"), bevel=.02)
    for i in range(bays + 1):
        px = x - w / 2 + w * i / bays
        box(module, (px, y + h / 2, z - d / 2 + .1), (.26, h, .26), tint=CRIMSON, bevel=.02)
        if i < bays:
            wx = px + w / bays / 2
            glow.add([V((wx + sx * w / bays * .3, y + sy * h, z - d / 2 + .2)) for sx, sy in ((-1, .28), (-1, .8), (1, .8), (1, .28))], [[0, 1, 2, 3]], [lin("ffd890")])
            for t in (-.3, 0, .3):
                box(module, (wx + t * w / bays * .9, y + h * .54, z - d / 2 + .14), (.05, h * .56, .06), tint=CRIMSON_DARK, bevel=0)
            box(module, (wx, y + h * .54, z - d / 2 + .14), (w / bays * .62, .05, .06), tint=CRIMSON_DARK, bevel=0)
    box(module, (x, y + h - .14, z), (w + .5, .3, d + .5), tint=CRIMSON, bevel=.03)
    box(module, (x, y + h + .08, z), (w + .7, .12, d + .7), tint=GOLD, bevel=.02)
    roof(module, (x, y + h + .1, z), w, d, over * 1.5, over, over * .5, w * .3, sides=10, snow=.34)
pavilion(GX, FLOOR + 8.4, GATE_Z + 3.4, 12, 4.4, 2.6, 1.9, 5)
pavilion(GX, FLOOR + 13.1, GATE_Z + 3.4, 6.4, 3, 1.9, 1.5, 3)
for e in (-1, 1):
    pavilion(GX + e * 9.4, FLOOR + 8.4, GATE_Z + 3.4, 3.6, 3.6, 1.8, 1.2, 2)
    at = V((GX + e * 5.4, FLOOR + 7.6, GATE_Z + .38))
    rows = [[at + V(((u - .5) * 1.9, -v * 5.4 + (.45 * (1 - abs(2 * u - 1)) if v == 1 else 0), -.1 - .08 * sin(v * 6 + e + u * 2))) for u in np.linspace(0, 1, 7)] for v in np.linspace(0, 1, 9)]
    sheet(plants, rows, lambda p: (GOLD if abs(p.x - at.x) > .8 else CRIMSON) * (.92 + .1 * sin((at.y - p.y) * 2)), lambda c: V((0, 0, -1)))
    emblem(plants, at + V((0, -2.5, -.24)), V((1, 0, 0)), .95)
    tube(stones, at + V((-1.1, .06, -.08)), at + V((1.1, .06, -.08)), .07, .07, GOLD, n=6, bevel=0)
    lamp(GX + e * 3.9, FLOOR, GATE_Z - .5, 1.35)
    # Gold in the stone: the kingdom's sign, from the parapet down.
    vein = [(e * 8.6, 7.9), (e * 8.6, 5.6), (e * 9.6, 4.6), (e * 9.6, 1.2)]
    for (ax, ay), (bx, by) in zip(vein, vein[1:]):
        tube(stones, (GX + ax, FLOOR + ay, GATE_Z + .58), (GX + bx, FLOOR + by, GATE_Z + .58), .06, .06, GOLD_LIT, n=5, bevel=0, ao=0)
stones, plants, lights = outer
solid(24.85, FLOOR, 121.5, 9.1, 9, 6); solid(39.15, FLOOR, 121.5, 9.1, 9, 6)
# What stays when the gate is taken away: its foot, as a map would show it.
for x0, x1 in ((20.4, 29.2), (34.8, 43.6)):
    courses(x0, x1, FLOOR - .1, FLOOR + .55, 119.6)
    courses(x0, x1, FLOOR - .1, FLOOR + .55, 124.1)
for e in (-1, 1):
    # The passage's own edges, so that nobody runs against a wall that isn't there.
    z = 119.7
    while z < 125.9:
        wide = min(random.uniform(.8, 1.5), 126 - z)
        stone(stones, (GX + e * 2.95, FLOOR + .22, z + wide / 2), (.55, .5, wide * .97), random.uniform(-2, 2), rough=.03, chips=2, tint=random.choice(MASON), bevel=.05)
        z += wide
# Walls that tie the gate into the mountain on both sides.
courses(14, 20.4, FLOOR - 9, FLOOR + 5.4, GATE_Z + 1.9)
courses(43.6, 49, FLOOR - 1, FLOOR + 6, GATE_Z + 1.6)
box(stones, (17.2, FLOOR - 2, GATE_Z + 4), (6.4, 14.6, 4), tint=MASON[1], bevel=.05)
for x in (15, 17, 19):
    stone(stones, (x, FLOOR + 5.8, GATE_Z + 1.9), (1.2, .9, .8), rough=.03, chips=1, tint=random.choice(MASON), bevel=.05)

# ---- the yard, and the keep's inner door ---------------------------------------------------------------------------------------------------

for x, z in ((26.4, 131.6), (37.6, 131.6), (26.4, 138), (37.6, 138)):
    # Low plinths with fire bowls: something to fight round, never tall enough to hide anybody.
    for k, (w, h) in enumerate(((1.9, .35), (1.5, .55))):
        stone(stones, (x, FLOOR + .17 + k * .42, z), (w, h, w), k * 4, rough=.03, chips=2, tint=MASON[k], bevel=.05)
    tube(stones, (x, FLOOR + .85, z), (x, FLOOR + 1.12, z), .34, .62, IRON, n=12, bevel=.03)
    for k in range(5):
        lump(lights, (x + random.uniform(-.25, .25), FLOOR + 1.2 + .1 * k, z + random.uniform(-.25, .25)), .26 - .035 * k, LAMP, squash=1.3, n=8, bevel=0, ao=0, jitter=0)
    solid(x, FLOOR, z, 1.7, 1.2, 1.7)
# Set in the middle of the paving: a ring, and Highmarch's branching line.
MX, MZ, INLAY = 32., 134.8, [lin("b08a4a"), lin("a27d42"), lin("bd9857")]
for k in range(44):
    a = 2 * pi * k / 44
    stone(stones, (MX + cos(a) * 4.3, FLOOR - .02, MZ + sin(a) * 4.3), (.56, .1, .34), 90 - degrees(a), rough=.01, chips=1, tint=snowed(random.choice(INLAY), MX + cos(a) * 4.3, MZ + sin(a) * 4.3, .6), bevel=.015, ao=.05)
for p, q in (((0, -1), (0, .9)), ((0, -.35), (-.42, .1)), ((-.42, .1), (-.42, .62)), ((0, -.05), (.42, .35)), ((.42, .35), (.42, .8)), ((0, -.7), (.3, -.4)), ((.3, -.4), (.3, -.05))):
    ax, az, bx, bz = MX + p[0] * 3.6, MZ + p[1] * 3.6, MX + q[0] * 3.6, MZ + q[1] * 3.6
    n = max(1, round(math.hypot(bx - ax, bz - az) / .6))
    for k in range(n):
        t = (k + .5) / n
        stone(stones, (ax + (bx - ax) * t, FLOOR - .02, az + (bz - az) * t), (.3, .1, math.hypot(bx - ax, bz - az) / n * .95), degrees(math.atan2(bx - ax, bz - az)), rough=.01, chips=0, tint=random.choice(INLAY), bevel=.015, ao=.05)
DOOR_Z = 151.6
inner = lambda x, y: abs(x - GX) < 1.9 and y < INNER + 4.4
courses(21, 43, FLOOR + .6, INNER + 8.4, DOOR_Z + .5, inner)
box(stones, (GX, INNER + 1.6, DOOR_Z + 3.6), (22, 13.6, 5), tint=MASON[1], bevel=.05)
for e in (-1, 1):
    for k in range(3):
        box(stones, (GX + e * (.32 + k * .62), INNER + 2.2, DOOR_Z + .7), (.6, 4.4, .24), tint=lin(("8a6b2f", "96763a", "7d5f2a")[k]), bevel=.03)
    for y in (.8, 2.2, 3.6):
        box(stones, (GX + e * .95, INNER + y, DOOR_Z + .54), (1.8, .18, .12), tint=GOLD_LIT, bevel=.03)
    stone(stones, (GX + e * 2.25, INNER + 2.2, DOOR_Z + .3), (.7, 4.6, .8), rough=.03, chips=2, tint=MASON[2], bevel=.06)
    lamp(GX + e * 3.1, INNER, DOOR_Z - .5, 1.25)
    at = V((GX + e * 6.2, INNER + 7.4, DOOR_Z))
    rows = [[at + V(((u - .5) * 1.9, -v * 5.2 + (.45 * (1 - abs(2 * u - 1)) if v == 1 else 0), -.1 - .08 * sin(v * 6 + e + u * 2))) for u in np.linspace(0, 1, 7)] for v in np.linspace(0, 1, 9)]
    sheet(plants, rows, lambda p: (GOLD if abs(p.x - at.x) > .8 else CRIMSON) * (.92 + .1 * sin((at.y - p.y) * 2)), lambda c: V((0, 0, -1)))
    emblem(plants, at + V((0, -2.4, -.24)), V((1, 0, 0)), .95)
stone(stones, (GX, INNER + 4.75, DOOR_Z + .3), (5.4, .8, .9), rough=.03, chips=2, tint=MASON[2], bevel=.06)
for k in range(11):
    x = 22 + k * 2
    stone(stones, (x, INNER + 8.95, DOOR_Z + .5), (1.15, .95, .7), rough=.03, chips=1, tint=random.choice(MASON), bevel=.05)
    stone(stones, (x, INNER + 9.46, DOOR_Z + .5), (1.25, .16, .8), rough=.03, chips=1, tint=SNOW, bevel=.05, ao=.1)
pavilion(GX, INNER + 8.4, DOOR_Z + 3.6, 9, 4, 2.4, 1.7, 4, module=stones, glow=lights)

# ---- the carriers' camp, and their lift ---------------------------------------------------------------------------------------------------

CLOTH = [lin(h) for h in ("56739c", "6b86ab", "d9d2c4")]
def tent(x, z, yaw, w, l, h, tint):
    """Canvas over a ridge pole, sagging, with snow along the top."""
    put = frame((x, CAMP, z), yaw)
    for e in (-1, 1):
        rows = [[put((e * w / 2 * v ** .9 * (1 + .04 * sin(u * 9)), h * (1 - v) ** 1.0 - .22 * sin(pi * v) + .05 - .12 * sin(pi * u) * (1 - v), (u - .5) * l)) for u in np.linspace(0, 1, 9)] for v in np.linspace(0, 1, 7)]
        way = put((e, .8, 0)) - put((0, 0, 0))
        dye = lambda p: tint.lerp(SNOW, clamp(((p.y - CAMP) / h - .62) * 4 + fine_at(p.x, p.z) * .5, 0, .95)) * (.95 + .05 * sin((p.x + p.z) * 5))
        sheet(plants, rows, dye, lambda c: way)
        sheet(plants, rows, lambda p: dye(p) * .55, lambda c: -way)
    for e in (-1, 1):
        end = [put((-w / 2 * .95, .05, e * l * .46)), put((0, h * .98, e * l * .46)), put((w / 2 * .95, .05, e * l * .46))]
        plants.add(end, [[0, 1, 2], [2, 1, 0]], [tint * .45, tint * .45])
        tube(stones, put((0, -.1, e * l * .52)), put((0, h + .3, e * l * .52)), .06, .05, TIMBER[0], n=6, bevel=0)
    tube(stones, put((0, h, -l * .56)), put((0, h, l * .56)), .05, .05, TIMBER[1], n=6, bevel=0)
    solid(x, CAMP, z, w * .8, h, l * .96, yaw)
tent(14.4, -13.4, 82, 3.2, 4.4, 2.3, CLOTH[0])
tent(19.4, -15.4, 38, 2.8, 3.8, 2.1, CLOTH[2])
tent(7.6, -21.8, 8, 2.8, 3.8, 2.1, CLOTH[1])
FIRE = V((14, CAMP, -19.2))
for k in range(9):
    a = k * 2 * pi / 9
    rock(FIRE + V((cos(a) * .75, .1, sin(a) * .75)), (.42, .36, .4), k * 40, n=10, bevel=.03)
for k in range(4):
    a = k * pi / 4 + .3
    tube(stones, FIRE + V((cos(a) * .55, .1, sin(a) * .55)), FIRE + V((-cos(a) * .3, .42, -sin(a) * .3)), .08, .07, BARK[k % 3], n=6, bevel=0)
for k in range(6):
    lump(lights, FIRE + V((random.uniform(-.2, .2), .3 + .13 * k, random.uniform(-.2, .2))), .28 - .035 * k, LAMP, squash=1.4, n=8, bevel=0, ao=0, jitter=0)
solid(*FIRE, 1.4, .5, 1.4)
banner(20.4, CAMP - .1, -20.6, 3.8, cloth=CLOTH[0]); banner(10.2, CAMP - .1, -25.6, 3.8, cloth=CLOTH[0])

LX, LZ = (LIFT[0] + LIFT[1]) / 2, (LIFT[2] + LIFT[3]) / 2
for x in (LIFT[0] - .3, LIFT[1] + .3):
    for z in (LIFT[2] - .1, LIFT[3] + .1):
        tube(stones, (x, CAMP - 3, z), (x, 2.5, z), .13, .11, TIMBER[0], n=7, bevel=.02)
        solid(x, CAMP, z, .3, 11, .3)
    tube(stones, (x, 2.4, LIFT[2] - .4), (x, 2.4, LIFT[3] + .4), .11, .11, TIMBER[1], n=7, bevel=.02)
    for k in range(3):
        tube(stones, (x, CAMP + .6 + k * 3.4, LIFT[2 + k % 2]), (x, CAMP + 3.6 + k * 3.4, LIFT[3 - k % 2]), .07, .07, TIMBER[2], n=5, bevel=0)
tube(stones, (LIFT[0] - .6, 2.55, LZ), (LIFT[1] + .6, 2.55, LZ), .13, .13, TIMBER[0], n=7, bevel=.02)
tube(stones, (LX - .1, 2.3, LZ), (LX + .1, 2.3, LZ), .34, .34, IRON, n=14, bevel=.03)
lift = Module("HM_LiftFloor", mats["painted"])                        # its origin is the middle of its floor
wide, deep = LIFT[1] - LIFT[0], LIFT[3] - LIFT[2]
for k in range(8):
    stone(lift, (0, -.07, (k + .5) * deep / 8 - deep / 2), (wide - .06, .14, deep / 8 * .94), random.uniform(-.6, .6), rough=.012, chips=0, tint=random.choice(TIMBER), bevel=.015, ao=0)
for x in (-1, 1):
    tube(lift, (x * wide * .4, -.22, -deep / 2), (x * wide * .4, -.22, deep / 2), .11, .11, TIMBER[1], n=6, bevel=0)
    tube(lift, (x * wide * .47, .95, -deep / 2), (x * wide * .47, .95, deep / 2), .05, .05, GOLD, n=6, bevel=0)
    for z in (-1, 0, 1):
        tube(lift, (x * wide * .47, 0, z * deep * .48), (x * wide * .47, .98, z * deep * .48), .05, .05, TIMBER[0], n=6, bevel=0)
    tube(lift, (x * wide * .47, .9, 0), (0, 2.1, 0), .03, .03, IRON, n=5, bevel=0, ao=0)
PLACES["lift"] = {"area": list(LIFT), "bottom": CAMP, "top": LANDING}

# ---- the watch rock ------------------------------------------------------------------------------------------------------------------------

WX, WZ = 50., 60.
for k in range(15):
    # What is left of a round tower: a broken arc on the side away from the camera, open where the Long Bridge begins.
    a = radians(-14 + k * 7.5)
    for course in range(int(2.2 + 3.2 * abs(sin(k * .9 + .4)))):
        stone(stones, (WX + cos(a) * 3.5, WATCH + .28 + course * .56, WZ + sin(a) * 3.5), (.68, .56, .6), 90 - degrees(a), rough=.03, chips=2, tint=random.choice(MASON), bevel=.045, ao=.18)
for k in range(4):
    a = radians(0 + k * 27)
    solid(WX + cos(a) * 3.5, WATCH, WZ + sin(a) * 3.5, 1.9, 2.4, .7, 90 - degrees(a))
stone(stones, (WX, WATCH + .2, WZ + 1), (1.5, .4, 1.5), 12, rough=.03, chips=2, tint=MASON[0], bevel=.05)
tube(stones, (WX, WATCH + .4, WZ + 1), (WX, WATCH + .72, WZ + 1), .3, .66, IRON, n=12, bevel=.03)
for k in range(6):
    lump(lights, (WX + random.uniform(-.25, .25), WATCH + .8 + .13 * k, WZ + 1 + random.uniform(-.25, .25)), .32 - .04 * k, LAMP, squash=1.4, n=8, bevel=0, ao=0, jitter=0)
solid(WX, WATCH, WZ + 1, 1.4, .8, 1.4)
banner(53.6, WATCH - .1, 58.6, 4.2)

# ---- in the cave ---------------------------------------------------------------------------------------------------------------------------

SHINE = [lin(h) for h in ("5fd0ff", "86e0ff", "49b4f2")]
def spire(module, x, y, z, r, tall, tint, lean=.12):
    a, sides_ = random.uniform(0, 6.3), random.choice((5, 6))
    tip = V((x + cos(a) * tall * lean, y + tall, z + sin(a) * tall * lean))
    base = [V((x + cos(a + k * 2 * pi / sides_) * r, y - .2, z + sin(a + k * 2 * pi / sides_) * r)) for k in range(sides_)]
    waist = [q.lerp(tip, .62) + (q - V((x, y - .2, z))) * .22 for q in base]
    hull(module, base + waist + [tip], tint, bevel=.02, ao=.12, jitter=.04, edge=.12)
grown, tries = [], 0
while len(grown) < 34 and tries < 20000:
    # Ice that shines, in the corners.
    tries += 1
    x, z = random.uniform(-36, 0), random.uniform(71, 110)
    c, y = [near.at(CAVE_IN, x, z)], [near.at(CAVE_Y, x, z)]
    if not -.9 < c[0] < -.15 or z < 73 or x > -6.5 and z > 98 or any(math.hypot(x - p, z - q) < 2.3 for p, q in grown) or hides(x, z, y[0] + 1.5):
        continue
    grown.append((x, z))
    for k in range(random.randint(3, 6)):
        a, r = random.uniform(0, 6.3), random.uniform(0, .55)
        spire(glows if k % 3 else cliffs, x + cos(a) * r, y[0], z + sin(a) * r, random.uniform(.1, .24), random.uniform(.5, 1.7), random.choice(SHINE if k % 3 else ICE))
for x, z in grown[::4]:
    y = float(near.at(CAVE_Y, x, z))
    PLACES["lamps"].append({"at": [round(x, 2), round(y + .9, 2), round(z, 2)], "reach": 5, "kind": "ice"})
HX, HZ = -25., 98.
grown, tries = [], 0
while len(grown) < 30 and tries < 20000:
    # Columns of ice against the walls the camera looks at.
    tries += 1
    x, z = random.uniform(-38, -2), random.uniform(72, 112)
    c, y = [near.at(CAVE_IN, x, z)], [near.at(CAVE_Y, x, z)]
    ox, oz = outward(x, z)
    if not -1.5 < c[0] < -.55 or oz < .25 or z < 73 or x > -7 and z > 98 or math.hypot(x - HX, z - HZ - 7) < 4 or any(math.hypot(x - p, z - q) < 1.5 for p, q in grown) or hides(x, z, y[0] + 4):
        continue
    grown.append((x, z))
    for k in range(random.randint(2, 4)):
        a, r, tall = random.uniform(0, 6.3), random.uniform(0, .7), random.uniform(2.2, 6.5)
        tube(cliffs, (x + cos(a) * r, y[0] - .3, z + sin(a) * r * .6), (x + cos(a) * r, y[0] + tall, z + sin(a) * r * .6 + .3), random.uniform(.3, .6), random.uniform(.12, .5), random.choice(ICE).lerp(CHILL, random.uniform(0, .45)), n=7, bevel=.03, ao=.2)
for e in (-1, 1):
    for k in range(16):
        # Two more falls that froze, either side of the winch.
        x, z, top = HX + e * random.uniform(3.6, 6.2), HZ + 7.7 + random.uniform(-.2, .6) - abs(random.gauss(0, .5)), HALL + random.uniform(4, 8)
        y_, r = top, random.uniform(.28, .5)
        while y_ > HALL:
            low = max(y_ - random.uniform(1.2, 2.2), HALL - .1)
            tube(cliffs, (x, low, z), (x, y_, z + .1), r * random.uniform(.7, 1.2), r, random.choice(ICE).lerp(CHILL, random.uniform(0, .4)), n=7, bevel=.03, ao=.15)
            y_ = low
pool = [(HX + cos(t) * (5.2 + .6 * sin(3 * t)), HZ - .6 + sin(t) * (4.2 + .5 * cos(2 * t))) for t in np.linspace(0, 2 * pi, 26)[:-1]]
for piece in cut(pool, .3, (1.2, 5), askew=38):
    loop = inset(piece, .035)
    if len(loop) >= 3 and area(loop) > .1:
        hull(cliffs, [V((p, HALL + h, q)) for p, q in loop for h in (.03, -.08)], random.choice(ICE).lerp(CHILL, random.uniform(.2, .6)), bevel=.02, ao=0, jitter=.04, edge=.12)
for x, z in ((-5.2, 77.4), (-12.6, 84), (-21.2, 94.2), (-14.8, 104.2)):
    ox, oz = outward(x, z)
    reach = inside_at(x, z) + .1
    lamp(x + ox * reach, path_at(x, z) - .05, z + oz * reach, 1.1)
    PLACES["lamps"].append({"at": [round(float(k), 2) for k in (x + ox * (reach - .5), path_at(x, z) + 1.5, z + oz * (reach - .5))], "reach": 7, "kind": "fire"})
# The winch that lifts the gate's bars: a wheel in a frame, chains that go up through the rock, and a lever in front.
AXLE = V((HX, HALL + 2.7, HZ + 7.3))
for e in (-1, 1):
    for k in range(5):
        stone(stones, (HX + e * 2.35, HALL + .35 + k * .68, AXLE.z), (1.05 - .05 * k, .68, 1.2 - .05 * k), random.uniform(-2, 2), rough=.035, chips=2, tint=random.choice(MASON).lerp(CHILL, .3), bevel=.05)
    tube(stones, (HX + e * 1.75, AXLE.y, AXLE.z), (HX + e * 2.95, AXLE.y, AXLE.z), .3, .3, GOLD, n=12, bevel=.03)
    for k in range(26):
        # Chain, link by link.
        box(stones, (HX + e * 1.2, AXLE.y + .4 + k * .42, AXLE.z + .3), (.2, .34, .08) if k % 2 else (.08, .34, .2), tint=IRON, bevel=.02)
tube(stones, (HX - 3, HALL + 4.1, AXLE.z + .2), (HX + 3, HALL + 4.1, AXLE.z + .2), .22, .22, TIMBER[0], n=8, bevel=.03)
solid(HX, HALL, AXLE.z, 6, 4, 1.3)
wheel = Module("HM_Wheel", mats["painted"])                           # turns about its own Z
rim = 1.55
for k in range(20):
    a, b = 2 * pi * k / 20, 2 * pi * (k + 1) / 20
    tube(wheel, (cos(a) * rim, sin(a) * rim, 0), (cos(b) * rim, sin(b) * rim, 0), .13, .13, GOLD if k % 5 else GOLD_LIT, n=7, bevel=0)
for k in range(8):
    a = 2 * pi * k / 8
    tube(wheel, (0, 0, 0), (cos(a) * rim * 1.22, sin(a) * rim * 1.22, 0), .09, .07, TIMBER[k % 2], n=6, bevel=0)
    lump(wheel, (cos(a) * rim * 1.24, sin(a) * rim * 1.24, 0), .13, GOLD_LIT, n=8, bevel=0, ao=0)
tube(wheel, (0, 0, -.3), (0, 0, .3), .34, .34, GOLD, n=12, bevel=.04)
LEVERS = [V((HX + e * 3.9, HALL + .95, HZ + 4)) for e in (-1, 1)]     # struck in turn: too far apart for one sword
for e, at in zip((-1, 1), LEVERS):
    for k, (w, h) in enumerate(((1.5, .3), (1.05, .6))):
        stone(stones, (at.x, HALL + .15 + k * .4, at.z), (w, h, w), k * 3, rough=.03, chips=2, tint=MASON[k].lerp(CHILL, .2), bevel=.05)
    # A shaft from each to the wheel's frame.
    tube(stones, (at.x, HALL + .5, at.z + .3), (HX + e * 2.5, HALL + .9, AXLE.z - .3), .11, .11, IRON, n=8, bevel=.02)
    lump(stones, (HX + e * 2.5, HALL + .9, AXLE.z - .55), .24, GOLD, n=10, bevel=0, ao=0)
lever = Module("HM_Lever", mats["painted"])                           # stands along its own Y, swings about its own X
tube(lever, (-.24, 0, 0), (.24, 0, 0), .24, .24, GOLD, n=12, bevel=.03)
tube(lever, (0, 0, 0), (0, 1.5, 0), .085, .065, IRON, n=8, bevel=.01)
lump(lever, (0, 1.6, 0), .2, CRIMSON, n=12, bevel=0, ao=.1)
PLACES["winch"] = {"wheel": list(AXLE), "levers": [{"at": list(at)} for at in LEVERS]}

# ---- the cave's two doors -------------------------------------------------------------------------------------------------------------------

# The party goes through them in the dark (CavePassage.cs). What the mouths look like is made in mouths.py; the frames they had
# here go nowhere, and are still made only so that everything after them keeps its random numbers.
gone = Module("HM_Gone", mats["painted"])
NIGHT, NIGHT_FLOOR, DAY = lin("04060d"), lin("131c33"), lin("cfe6ff")
def shade(module, a, b, foot, tall, low, high):
    """An upright sheet from a to b (x, z), seen from its right-hand side as one walks from a to b."""
    a, b = V((a[0], foot, a[1])), V((b[0], foot, b[1]))
    rows = [[a.lerp(b, u) + V((0, v * tall, 0)) for u in np.linspace(0, 1, 5)] for v in np.linspace(0, 1, 6)]
    d = b - a
    sheet(module, rows, lambda p: low.lerp(high, clamp((p.y - foot) / tall * 1.8)), lambda c: V((d.z, 0, -d.x)))
MX_, MZ_, MY_ = -3.1, 70.7, float(path_at(-3.3, 70.4))
shade(gone, (MX_ - 3.4, MZ_ + .05), (MX_ + 3.4, MZ_ + .05), MY_ - .3, 5.6, NIGHT_FLOOR, NIGHT)
for e in (-1, 1):
    for k in range(6):
        stone(gone, (MX_ + e * (1.98 + .03 * (k % 2)), MY_ + .2 + k * .56, MZ_ - .35), (.86 - .03 * k, .56, .95), random.uniform(-3, 3), rough=.035, chips=2, tint=random.choice(MASON).lerp(FROST, .12 + .05 * k), bevel=.05)
    lump(gone, (MX_ + e * 2.25, MY_ + .05, MZ_ - .8), .6, SNOW, squash=.5, n=10, bevel=0, ao=.1)
    kept, stones = stones, lid
    lamp(MX_ + e * 2.75, MY_ - .05, MZ_ - 1.3, 1.05, lid)                  # goes with the lid, flame and all
    stones = kept
stone(gone, (MX_, MY_ + 3.75, MZ_ - .35), (5.2, .74, 1.05), 1, rough=.035, chips=2, tint=MASON[2].lerp(FROST, .3), bevel=.06)
stone(gone, (MX_, MY_ + 4.2, MZ_ - .35), (5.4, .2, 1.2), 1, rough=.05, chips=1, tint=SNOW, bevel=.07, ao=.1)
emblem(gone, V((MX_, MY_ + 3.75, MZ_ - .92)), V((1, 0, 0)), .42)
for k in range(13):
    x, r = MX_ - 1.5 + k * .25 + random.uniform(-.06, .06), random.uniform(.05, .1)
    tube(gone, (x, MY_ + 3.42 - random.uniform(.25, .95), MZ_ - .7), (x, MY_ + 3.45, MZ_ - .7), .012, r, random.choice(ICE), n=6, bevel=0, ao=0)
PLACES["mouth"] = {"at": [MX_, round(MY_, 3), MZ_]}
solid(MX_, MY_ - 1, MZ_, 8, 6, .4)
# The back door: old pit props in the ledge's end.
BX_, BZ_, BY_ = -5.2, 106.5, float(path_at(-5.2, 106.5))
shade(gone, (BX_ - 1.6, BZ_ + 2.9), (BX_ + .9, BZ_ + 2.9), BY_ - .4, 3.95, NIGHT_FLOOR, NIGHT)
shade(gone, (BX_ - 1.5, BZ_ - 3), (BX_ - 1.5, BZ_ + 3), BY_ - .4, 3.95, NIGHT_FLOOR, NIGHT)
for z in (-2.05, 2.05):
    tube(gone, (BX_ + .5, BY_ - .4, BZ_ + z), (BX_ + .4, BY_ + 3.3, BZ_ + z * .9), .19, .16, TIMBER[0], n=7, bevel=.03)
    lump(gone, (BX_ + .7, BY_ + .02, BZ_ + z * 1.15), .5, SNOW, squash=.5, n=10, bevel=0, ao=.1)
tube(gone, (BX_ + .45, BY_ + 3.35, BZ_ - 2.6), (BX_ + .45, BY_ + 3.35, BZ_ + 2.6), .2, .2, TIMBER[1], n=7, bevel=.03)
tube(gone, (BX_ + .45, BY_ + 3.56, BZ_ - 2.5), (BX_ + .45, BY_ + 3.56, BZ_ + 2.5), .15, .15, SNOW, n=7, bevel=.03)
shade(day, (BX_ + .3, BZ_ + 3.2), (BX_ + 3.2, BZ_ - 1.4), BY_ - .3, 5.4, DAY, DAY * .7)
PLACES["back"] = {"at": [BX_, round(BY_, 3), BZ_]}
solid(BX_, BY_ - 1, BZ_, .4, 6, 8)
PLACES["lamps"] += [{"at": [MX_ - .6, MY_ + 1.8, MZ_ - .2], "reach": 8.5, "kind": "day"}, {"at": [BX_ + .4, BY_ + 1.8, BZ_], "reach": 8.5, "kind": "day"},
                    {"at": [HX, HALL + 4.6, HZ + 1], "reach": 11, "kind": "day"}]

# ---- a lost parcel: paper, a crimson ribbon, a gold seal ------------------------------------------------------------------------------------

parcel = Module("HM_Parcel", mats["painted"])
box(parcel, (0, 0, 0), (.62, .4, .48), tint=lin("c9a77a"), bevel=.03)
box(parcel, (0, 0, 0), (.12, .43, .51), tint=CRIMSON, bevel=.01)
box(parcel, (0, 0, 0), (.65, .43, .11), tint=CRIMSON, bevel=.01)
tube(parcel, (0, .2, 0), (0, .25, 0), .11, .11, GOLD_LIT, n=10, bevel=.01)
for e in (-1, 1):
    tube(parcel, (0, .23, 0), (e * .2, .36, .05), .05, .02, CRIMSON, n=6, bevel=0)

# ---- the cableway --------------------------------------------------------------------------------------------------------------------------

def pylon(x, z, tall):
    y = ground_at(x, z) - .6
    for k in range(int(tall / .8)):
        w = 3.1 - 1.5 * k * .8 / tall
        for dx, dz, a, b in ((-.25, -.5, .5, .5), (.25, -.5, .5, .5), (0, 0, 1, .6)):
            stone(stones, (x + dx * w, y + .4 + k * .8, z + dz * w * .5), (w * a * 1.02, .8, w * b * .9), rough=.04, chips=1, tint=random.choice(MASON), bevel=.05, ao=.12)
    top = y + int(tall / .8) * .8
    box(stones, (x, top + .25, z), (4.4, .5, 1.5), tint=TIMBER[1], bevel=.05)
    box(stones, (x, top + .62, z), (4.8, .24, 1.8), tint=GOLD * .8, bevel=.04)
    lump(cliffs, (x, top + .8, z), 1.5, SNOW, squash=.18, n=12, bevel=0, ao=.1)
    for e in (-1, 1):
        tube(stones, (x + e * 1.9, top + .1, z - .5), (x + e * 1.9, top + .1, z + .5), .42, .42, GOLD, n=12, bevel=.03)
        tube(stones, (x + e * .6, y + tall * .55, z - .72), (x + e * .6, top, z - .6), .06, .06, GOLD_LIT, n=5, bevel=0, ao=0)
    return V((x + 1.9, top + .5, z))
lower_ = pylon(-16, 13.6, 13)
kept, stones = stones, lid                                              # the upper one stands on the cave's lid
CABLE = [lower_, pylon(-17.5, 74, 12)]
stones = kept
CABLE = [V((-24, 14, -60))] + CABLE + [V((-14, 58, 150))]
cables = Module("HM_Cable", mats["leafy"])
for off in (0, -3.8):
    for p, q in zip(CABLE, CABLE[1:]):
        p, q = p + V((off, 0, 0)), q + V((off, 0, 0))
        line = [p.lerp(q, t) - V((0, (q - p).length * .028 * 4 * t * (1 - t), 0)) for t in np.linspace(0, 1, 15)]
        for a, b in zip(line, line[1:]):
            tube(cables, a, b, .055, .055, IRON, n=5, bevel=0, ao=0)

car = Module("HM_Car", mats["painted"])
box(car, (0, -3.2, 0), (2.3, 1.9, 3.4), tint=lin("5b4a3c"), bevel=.12)
box(car, (0, -3.0, 0), (2.36, .9, 3.2), tint=lin("ffdf9c"), bevel=.02, ao=0)
for dz in (-1.6, -.8, 0, .8, 1.6):
    box(car, (0, -3.0, dz), (2.44, 1., .12), tint=GOLD, bevel=.02)
for y in (-4.1, -3.55, -2.4):
    box(car, (0, y, 0), (2.5, .14, 3.6), tint=GOLD * .85, bevel=.03)
roof(car, (0, -2.3, 0), 2.2, 3.3, .55, .22, .08, .3, snow=.15)
tube(car, (0, -2, 0), (0, .1, 0), .09, .09, IRON, n=6, bevel=0)
box(car, (0, .05, 0), (.4, .25, 1.6), tint=GOLD, bevel=.05)
PLACES["cablePoints"] = [{"at": [round(c, 3) for c in p]} for p in CABLE]

# ---- the country beyond ---------------------------------------------------------------------------------------------------------------------

AIR = lin("b4cdec")
def aired(c, x, z):
    d = math.hypot(x - 15, z - 20)
    return c.lerp(AIR, 1 - math.exp(-max(0, d - 80) / 400))

def lay_far():
    xs, zs = spread((-330, -60, 7), (-60, 90, 2.6), (90, 350, 7)), spread((NORTH - 2, 205, 2.6), (205, 280, 5), (280, 560, 8))
    x, z = np.meshgrid(xs, zs)
    rng = np.random.default_rng(61)
    loose = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None]) * .3
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose * (z > NORTH)
    y = far_height(x, z)
    # Where it meets the near ground it goes under it.
    rim = height(np.clip(x, -58, 82).ravel(), np.full(x.size, NORTH + 1.)).reshape(x.shape)
    y = np.where((z < NORTH + 3) & (x > -60) & (x < 84), np.minimum(y, rim - 1.5), y)
    points, faces, colors = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())], [], []
    n = len(xs)
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            for q in ([k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1], [k * n + i, (k + 1) * n + i + 1, k * n + i + 1]):
                a, b, c = (points[j] for j in q)
                if max(a.y, b.y, c.y) < -17:
                    continue
                normal = (b - a).cross(c - a).normalized()
                m = (a + b + c) / 3
                snowy = clamp((normal.y - .52 + .2 * noise.noise(m * .06) + (m.y - 40) * .0022) * 6)
                rock_ = CRAG[int(m.y / 7 + 3 * noise.noise(m * .02)) % 5].lerp(DEEP, .25)
                lit = .72 + .36 * max(0, normal.dot(SUN)) + random.uniform(-.03, .03)
                faces.append(q)
                colors.append(aired(rock_.lerp(SNOW, snowy) * lit, m.x, m.z))
    far.add(points, faces, colors)
lay_far()

class Distant:
    """Paints the air on whatever is built through it."""
    def add(self, points, faces, colors, uvs=None):
        out = []
        for f, c in zip(faces, colors):
            row = c if isinstance(c, list) else [c] * len(f)
            out.append([aired(k, points[i][0], points[i][2]) for k, i in zip(row, f)])
        far.add(points, faces, out)
distant = Distant()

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

K, KX, KZ = land.KEEP, land.KEEP_X, land.KEEP_Z
bastion(KX, K - 8, KZ - 6, 62, 30, 16, windows=9, vein=True)
bastion(KX - 34, K - 12, KZ - 2, 14, 14, 25, windows=2); tower_roof(KX - 34, K + 13, KZ - 2, 13)
bastion(KX + 34, K - 12, KZ - 4, 15, 15, 23, windows=2); tower_roof(KX + 34, K + 11, KZ - 4, 14)
bastion(KX + 5, K + 6, KZ + 4, 42, 24, 13, windows=7, vein=True)
bastion(KX - 13, K + 14, KZ + 6, 11, 11, 15, windows=2); tower_roof(KX - 13, K + 29, KZ + 6, 11)
bastion(KX + 12, K + 16, KZ + 10, 20, 16, 17, windows=4, vein=True); tower_roof(KX + 12, K + 33, KZ + 10, 16, 2)
for dx, dz, w in ((-22, -14, 9), (-8, -16, 11), (20, -15, 10)):
    # Halls on the outer wall.
    box(distant, (KX + dx, K + 9.6, KZ + dz + 8), (w, 3.2, 6), tint=lin("d9cbb8"), bevel=0)
    roof(distant, (KX + dx, K + 11, KZ + dz + 8), w, 6, 3, 1.6, .8, w * .3, snow=.3)
for dx in (-19, -4, 11, 25):
    at = V((KX + dx, K + 6.4, KZ - 21.9))
    sheet(distant, [[at + V((u * 2.6, -v * 9 + (.8 * (1 - abs(2 * u)) if v == 1 else 0), 0)) for u in (-.5, 0, .5)] for v in (0, .5, 1)], lambda p: CRIMSON, lambda c: V((0, 0, -1)))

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
viaduct((KX - 40, KZ), (KX - 150, KZ + 26), K + 1, -16, 9)
viaduct((KX + 40, KZ + 4), (KX + 130, KZ + 40), K + 4, -10, 7)

# ---- sky and cloud ----------------------------------------------------------------------------------------------------------------------------

HORIZON, MIDDLE, ZENITH = lin("d5e6f7"), lin("86b7e8"), lin("3f7fcb")
def heaven(p):
    e = clamp((p.y + 10) / 420)
    return HORIZON.lerp(MIDDLE, clamp(e * 3.4)).lerp(ZENITH, clamp((e - .22) * 1.7))
dome = [[(sin(a) * cos(e) * 700, sin(e) * 700 - 30, 40 + cos(a) * cos(e) * 700) for a in np.linspace(-pi, pi, 49)] for e in np.radians([-6, 0, 3, 6, 10, 15, 21, 28, 38, 52, 70, 89.9])]
sheet(sky, dome, heaven, lambda c: V((0, 60, 40)) - c)

bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=1)
ball = bpy.context.object
BALL = [V((v.co.x, v.co.z, v.co.y)) for v in ball.data.vertices], [list(f.vertices)[::-1] for f in ball.data.polygons]
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1)
small = bpy.context.object
SMALL = [V((v.co.x, v.co.z, v.co.y)) for v in small.data.vertices], [list(f.vertices)[::-1] for f in small.data.polygons]
for o in (ball, small):
    bpy.data.objects.remove(o)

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

for x, z, r in ((-30, -14, 8), (-10, -20, 7), (0, -30, 7), (14, -36, 7), (32, -28, 7), (46, -24, 8), (24, -7, 5), (28, -14, 4), (22, 4, 5), (38, 7, 4), (-28, 34, 9), (-8, 34, 7), (6, 30, 6), (16, 32, 6), (22, 39, 5), (4, 41, 6),
                (30, 68, 7), (39, 72, 6), (43, 62, 4), (26, 77, 5), (21, 92, 6), (14, 99, 6), (8, 108, 8), (-6, 122, 9), (-26, 124, 10), (2, 136, 9), (-24, 142, 11), (-52, 112, 10), (-44, 46, 8), (-54, 10, 10)):
    cloud(x, -13.2 + random.uniform(-.8, .6), z, r, 9, fine=True)
for _ in range(70):
    z = random.uniform(164, 440)
    x = random.uniform(-1, 1) * (70 + z * .62)
    if math.hypot(x - KX, z - KZ) < 44:
        continue
    cloud(x, -14 + (z - 150) * .06 + random.uniform(-3, 5), z, 9 + (z - 120) * .075, 7, air=True)
for x, y, z, r in ((-150, 118, 470, 30), (120, 150, 500, 34), (-30, 170, 520, 26), (230, 120, 470, 28), (-260, 150, 480, 30)):
    cloud(x, y, z, r, 7, air=True)
floor = [[(x, -16.2, z) for x in np.linspace(-360, 380, 9)] for z in np.linspace(-120, 560, 9)]
sheet(clouds, floor, lambda p: aired(MIST, p.x, p.z).lerp(MIST, .5), lambda c: V((0, 1, 0)))

# ---- out --------------------------------------------------------------------------------------------------------------------------------------------

modules = [ground, cliffs, stones, plants, lights, glows, day, lid, gatehouse, gatecloth, gatelight, far, sky, clouds, cables, rail, leaves[-1], leaves[1], board, lift, wheel, lever, parcel, car]
# Pines on the hill behind the gate.
near_trees = len(trees)
while len(trees) < near_trees + 60:
    x, z = random.uniform(-30, 96), random.uniform(NORTH + 3, 184)
    y = float(far_height(np.array([x]), np.array([z]))[0])
    if y < 4 or math.hypot(x - KX, z - KZ) < 34 or max(abs(float(far_height(np.array([x + 1.2]), np.array([z]))[0]) - y), abs(float(far_height(np.array([x]), np.array([z + 1.2]))[0]) - y)) > 1.4 or noise.noise(V((x * .06, 8, z * .06))) < -.2:
        if random.random() < .002:
            break
        continue
    trees.append((x, z))
    pine(x, z, random.uniform(3.4, 6.5), y)
print("[land]", {m.name: m.tris() for m in modules}, "total", sum(m.tris() for m in modules), "pines", len(trees))
objects = export(ROOT / "FBX", modules)
(ROOT / "FBX" / "places.json").write_text(json.dumps(PLACES, indent=1), encoding="utf-8")
objects["HM_Rail"].hide_render = objects["HM_Rail"].hide_viewport = True
objects["HM_Car"].location = (12, -40, 26)
def stand(name, at, yaw=0., pitch=0.):
    objects[name].location, objects[name].rotation_euler = (-at[0], -at[2], at[1]), (0, radians(pitch), -radians(yaw))
stand("HM_LiftFloor", (LX, CAMP, LZ)); stand("HM_Wheel", AXLE); stand("HM_Lever", LEVERS[0], 0, 40); stand("HM_Lever", LEVERS[1], 0, -40); stand("HM_Parcel", (18.8, CAMP + .7, -24)); stand("HM_Board", (22, SPAN, 82.8), 90)
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "HighmarchLand.blend"), compress=True)

if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    preview(out, list(mats.values())[:-1], material("none", "4a9aa4"), [])
    for n in ("sky", "light", "glow"):
        nt = mats[n].node_tree
        emit = nt.nodes.new("ShaderNodeEmission")
        nt.links.new(next(k for k in nt.nodes if k.type == "VERTEX_COLOR").outputs[0], emit.inputs[0])
        nt.links.new(emit.outputs[0], next(k for k in nt.nodes if k.type == "OUTPUT_MATERIAL").inputs[0])
    bpy.data.lights["Sun"].energy = 3.0
    scene, cam = bpy.context.scene, bpy.context.scene.camera
    cam.data.clip_end = 2000
    scene.render.resolution_x, scene.render.resolution_y = 960, 540
    views = [("01-first-view", -.6, 3, .4, 1, 17.5), ("02-landing", 2, 0, 1, 50, 18), ("03-gorge-bridge", 22, -2.6, 2.5, 50, 17), ("04-crag-path", 38, -5, -4, 50, 17), ("05-camp-bridge", 28, -7.5, -16.6, 50, 17), ("06-camp", 13, -7.5, -18.5, 50, 19),
             ("07-lift", 6, -4, -12, 35, 20), ("08-turn-view", 38, 12.5, 41, 1, 23), ("09-watch-bridge", 45, 11, 51, 50, 17), ("10-watch-rock", 50, 12.5, 60, 50, 17), ("11-long-bridge", 42, 15, 74, 50, 18), ("12-tarn", 0, 14.5, 63, 50, 18),
             ("13-ledge", 1, 15, 100, 50, 18), ("18-cave-door", -2.4, 14.4, 67.6, 50, 16), ("19-back-door", -2.4, 14, 105, 50, 16), ("14-high-bridge", 22, 18, 83, 50, 18), ("15-gate-view", 32, 27.5, 110, 3, 20), ("16-whole", 16, 0, 60, 40, 150), ("17-side", 8, 8, 90, 24, 100)]
    inside = [("20-mouth", -4, 14, 72, 50, 17), ("21-gallery", -9, 12.4, 82, 50, 17), ("22-tunnel", -16, 11.6, 88, 50, 17), ("23-hall", -25, 10, 99, 50, 19), ("24-way-out", -12, 11.5, 107, 50, 17)]
    behind = [("30-passage", 32, 25.5, 123, 50, 18), ("31-yard", 32, 25.5, 133, 50, 19), ("32-inner-door", 32, 27.6, 147, 40, 19)]
    for name, x, y, z, pitch, back in views + inside + behind:
        for n, off in (("HM_CaveTop", name[0] == "2"), ("HM_Day", name[0] != "2"), ("HM_GateHouse", name[0] == "3"), ("HM_GateCloth", name[0] == "3"), ("HM_GateLight", name[0] == "3"), ("HM_LeafL", name[0] == "3"), ("HM_LeafR", name[0] == "3")):
            objects[n].hide_render = off
        a = radians(pitch)
        cam.location = V((-x, -z, y)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(out / f"{name}.png")
        bpy.ops.render.render(write_still=True)
