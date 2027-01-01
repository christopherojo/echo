"""Claude's Tangled Mile: the couriers' road round and over a basin that the past has swallowed (docs/gameplay/tangled-mile/DESIGN.md).

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=gap,court]]
The shape of the ground and every piece of road in the air are in land.py; layout.py writes the places for the code from the same plan.
Rock, walls and cloud are ../highland.py's, roots and cut stone ../OldCapitalLand/parts.py's, in this basin's own colours.

Coordinates are Unity's own (x east, y up, z north, metres). What each FBX is, and where its pivot lies: docs/gameplay/tangled-mile/layout.json,
"modules". FBX/places.json: solid boxes.
"""
import json
import sys
import time
from pathlib import Path
ROOT_ = Path(__file__).resolve().parent
for folder in (ROOT_.parent / "OldCapitalLand", ROOT_.parent, ROOT_):
    sys.path.insert(0, str(folder))
import numpy as np
import highland
import parts
from parts import *
from parts import Sheets
import land
from land import GAP, MIDDLE, RADIUS, START_AT, BELL_AT, NORTH, walk, in_air, height, HEAD, COURT, START, PLATE

began = time.time()
def done(what):
    print(f"[{time.time() - began:6.1f} s] {what}", flush=True)
random.seed(429)
some = lambda *hs: [lin(h) for h in hs]
def palette(**names):
    for n, v in names.items():
        for where in (highland, parts):
            setattr(where, n, v)
        globals()[n] = v
# Cold evening: violet rock, blue-green turf with the last frost on it, a road of warm pale stone. Glow is the network's, pale violet.
palette(CRAG=some("7d84a0", "989db0", "696d90", "aaabba", "8588a4"), WARM=lin("a58f8c"), DEEP=lin("3c3764"),
        SNOW=lin("9db283"), SNOW_BLUE=lin("648676"), PACKED=lin("ecd6ae"), GROUT=lin("bfa88f"), MIST=lin("a79fd0"),
        PAVE=some("f4e2bd", "e6d2ae", "fbedcd", "d8c4a6", "efdbb4"), MASON=some("c4b8ae", "b0a6a6", "d0c5b8", "a49ca4", "bcb0a8"),
        CRIMSON=lin("8c3f56"), CRIMSON_DARK=lin("57304a"), GOLD=lin("a9773c"), GOLD_LIT=lin("dcb068"), TILE=some("4d5878", "5a6688", "434c6a"),
        ROOT_LIT=lin("c9b2da"), ROOT_MID=lin("8d74ab"), ROOT_DARK=lin("5a467c"), ROOT_DEEP=lin("33264f"), GILT=lin("d9c8ff"), FLOW=lin("e2d4ff"))
FROST, GREENED, PLATING, STEEL = lin("cdd6e6"), lin("6aa08e"), some("6c6680", "7d7790", "5b5570"), lin("57506e")
VEIN, VEIN_DEEP, CORE, CORE_LIT, EMBER = lin("cbb4ff"), lin("8f6ff0"), lin("54d88a"), lin("b9ffd0"), lin("ffd08a")
BRONZE, SILVER, MEDAL = some("b3713f", "d69a62", "7f4c2c"), some("b9bfcc", "e6ebf4", "838a9c"), some("e0aa3c", "ffdf86", "a87522")

mats = {n: material("TM_" + n, "ffffff") for n in ("painted", "leafy", "light", "glow", "core", "far", "sky", "cloud", "unseen")}
made = []
def piece(name, stuff="painted", kind=Module):
    m = kind("TM_" + name, mats[stuff])
    made.append(m)
    return m
ground, hung = piece("Land"), piece("Land_Road")
cliffs, stones, grown = piece("Cliff"), piece("Stone"), piece("Root", "painted", Soft)
plants, lights, glow = piece("Plants", "leafy"), piece("Light", "light"), piece("Glow", "glow")
far, sky, clouds, rail = piece("Far", "far"), piece("Sky", "sky", Soft), piece("Cloud", "cloud", Soft), piece("Rail", "unseen")
PLACES = {"solids": [], "lamps": []}
r3 = lambda *v: [round(float(k), 3) for k in v]
def solid(x, y, z, w, h, d, yaw=0.):
    """Something nobody walks through: a box that stands on y."""
    PLACES["solids"].append({"at": r3(x, y + h / 2, z), "size": r3(w, h, d), "yaw": round(float(yaw), 2)})

# ---- what lies where -------------------------------------------------------------------------------------------------------------------

near = Survey(-100, 72, -36, NORTH + 3, .35)
INSIDE, PATH = walk(near.x, near.z)
GROUND = height(near.x, near.z)
AIR_IN, AIR_Y, _, _ = in_air(near.x, near.z)
PATCH, FINE = rough(near.x, near.z, 6, 373), rough(near.x, near.z, 1.4, 377, 2)
at_ = lambda field: (lambda x, z: near.at(field, x, z))
inside_at, path_at, ground_at, patch_at, fine_at, air_at, air_y = (at_(f) for f in (INSIDE, PATH, GROUND, PATCH, FINE, AIR_IN, AIR_Y))
def built(x, z):
    """How far inside the paved road, rather than the worn earth beside it, a place is."""
    d = walk(x, z)[0] - .35
    return d + .25 * rough(x, z, 2.4, 391, 2)
built_at = at_(INSIDE - .35)
STRUCTURES = [(-62, -56, -12, 1), (30, 38, 15, 20.4), (14, 23, 56, 62.5), (24, 30, 68, 74), (29, 47, 40.5, 50), (-80.5, -71.5, 41.5, 50.5), (19, 27, 36, 48), (-13, 22, 36, 42), (-50.6, -40.4, -5.2, -2.6), (-33.4, -19.6, 7.2, 8.6), (16, 27.2, 36, 41), (10, 19, 20.4, 22), (11.2, 15.8, 55.2, 58.2)]
free = lambda x, z, by=0.: not any(near_rect(x, z, r, by) for r in STRUCTURES)
AIR_ = lin("8f8ac0")
def aired(c, x, z):
    d = math.hypot(max(0, abs(x + 15) - 50), max(0, z - 62, -z - 20))
    return c.lerp(AIR_, 1 - math.exp(-max(0, d - 6) / 190))
def hides(x, z, top, inside_at=None):
    """Whether something this tall would stand before somebody's knees, for a camera that looks north and 29 degrees down."""
    return top > min(float(land.cap_at(np.array(x + s), np.array(z))) for s in (-.8, 0, .8)) + .55
highland.hides = hides
settled = dict(inside_at=inside_at, path_at=path_at, ground_at=ground_at, patch_at=patch_at, fine_at=fine_at, built_at=built_at, free=free, aired=aired, near=near,
               cliffs=cliffs, stones=stones, plants=plants, lights=lights, far=far, clouds=clouds)
settle(**settled)
LAMPS = []                                                              # where the lanterns really stand; layout.py takes them from places.json
plain_lamp = highland.lamp
def lamp(x, y, z, s=1., heart=None):
    LAMPS.append([round(float(v), 2) for v in (x, y + 1.33 * s, z)])
    plain_lamp(x, y, z, s, heart)
highland.lamp = lamp
bedrock, distant = highland.bedrock, highland.distant
done("surveyed")

class Put:
    """Writes into another module, turned and shifted; paint(colour, place) may change the colours."""
    def __init__(self, module, at, yaw=0., pitch=0., roll=0., paint=None):
        self.module, self.put, self.paint = module, frame(at, yaw, pitch, roll), paint
    def add(self, points, faces, colors, uvs=None):
        points = [self.put(p) for p in points]
        if self.paint:
            colors = [[self.paint(k, points[i]) for k, i in zip(c if isinstance(c, list) else [c] * len(f), f)] for f, c in zip(faces, colors)]
        self.module.add(points, faces, colors, uvs)

# ---- the ground ---------------------------------------------------------------------------------------------------------------------------

SUN_ = highland.SUN
def lay_ground():
    xs, zs = spread((-100, -86, 1.75), (-86, 56, .5), (56, 72, 1.6)), spread((-36, -14, 1.75), (-14, 64, .5), (64, NORTH + 2, 1.))
    xs = np.unique(np.append(xs, [GAP[1]]))                            # the far edge of the lesson's gap, to the centimetre
    x, z = np.meshgrid(xs, zs)
    inside, _ = walk(x, z)
    step = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    loose, rng = np.where(inside < -.7, .3, 0) * step, np.random.default_rng(429)
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    y, (inside, _) = height(x.ravel(), z.ravel()).reshape(x.shape), walk(x, z)
    n, m, index, points, faces, colors = len(xs), len(zs), {}, [], [], []
    def corner(k, i):
        if (k, i) not in index:
            index[k, i] = len(points)
            points.append(V((x[k, i], y[k, i], z[k, i])))
        return index[k, i]
    dy_z, dy_x = np.gradient(y)
    dx_x, dz_z = np.maximum(np.abs(np.gradient(x, axis=1)), 1e-4), np.maximum(np.abs(np.gradient(z, axis=0)), 1e-4)
    smooth_up = 1. / np.sqrt(1. + (dy_x / dx_x) ** 2 + (dy_z / dz_z) ** 2)
    memo = {}
    def paint(k, i):
        if (k, i) in memo:
            return memo[k, i]
        px, py, pz, w = x[k, i], y[k, i], z[k, i], inside[k, i]
        bit, s_up = fine_at(px, pz), float(smooth_up[k, i])
        c = snow_at(px, pz, py)
        frost = clamp(1.5 * noise.noise(V((px * .17, 3, pz * .17))) - .25 + bit * .4, 0, .4) * clamp((10 - px) / 50)
        c = c.lerp(FROST, frost)
        if w < .1:
            c = c.lerp(rock_at(px, py, pz, bit), clamp((.82 - s_up) / .2))
            c = c.lerp(DEEP, clamp((-1 - py) / 15, 0, .72))           # the basin drinks the light
        road_ = GROUT.lerp(PACKED, clamp(.5 + bit * .7 + patch_at(px, pz) * .5))
        c = c.lerp(road_, clamp((w - .25 + bit * .5) / .8))
        memo[k, i] = c
        return c
    for k in range(m - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            if max(y[q] for q in ring) < -13.6:
                continue
            flat = abs(y[ring[0]] - y[ring[2]]) <= abs(y[ring[1]] - y[ring[3]])
            for tri in ((0, 1, 2), (0, 2, 3)) if flat else ((0, 1, 3), (1, 2, 3)):
                q = [ring[t] for t in tri]
                a, b, c = (V((x[p], y[p], z[p])) for p in q)
                normal = (b - a).cross(c - a).normalized()
                tone = .78 + .22 * max(0, normal.dot(SUN_)) + random.uniform(-.025, .025) * (1 if normal.y > .7 else 2.6)
                faces.append([corner(*p) for p in q])
                colors.append([paint(*p) * (tone if inside[p] > 0 else .35 + .65 * tone) for p in q])
    ground.add(points, faces, colors)
lay_ground()
done("ground")

# The unseen edge. It stays open where the road broke off and along the whole course.
OPEN = [(-13.2, -11.5, -2.2, 6.4), (-15, -11, 4, 6.6), (-7.4, -6, -1, 5.4), (9, 24, 28, 42), (-72, -50, 52, 61), (6.5, 14, 48, 56)]
gx, gz = np.arange(-60, 52, .25), np.arange(-14, 76, .25)
for a, b in contour(walk(*np.meshgrid(gx, gz))[0] + .06, gx, gz):
    mid = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
    if any(near_rect(*mid, r, 0) for r in OPEN) or mid[0] < -50 and mid[1] > 20 or mid[1] > 74.6:
        continue
    low = min(path_at(*a), path_at(*b))
    points = [V((p[0], low + h, p[1])) for p in (a, b) for h in (-1.4, 4.2)]
    rail.add(points, [[0, 1, 3, 2]], [WHITE])
    rail.add(points, [[2, 3, 1, 0]], [WHITE])

# ---- rock broken from it -------------------------------------------------------------------------------------------------------------------

def near_way(x, z):
    return max(inside_at(x, z), air_at(x, z) if abs(ground_at(x, z) - air_y(x, z)) < 5 else -9)
def face_(x0, x1, z0, z1, first, last, bed=(3., 5.2), thick=(1.8, 3.2), steepest=1.05, most=.22, wide=((1.8, 3), (2.8, 4.8), (4, 6.5)), here_all=None):
    """Slabs of rock that stand in the steep faces, bed above bed. Each has its foot in the ground and its head at most a step above what is behind it."""
    gx, gz = np.arange(x0, x1, .5), np.arange(z0, z1, .5)
    surface, level, n = height(*np.meshgrid(gx, gz)), first, 0
    while level < last:
        rise, here = random.uniform(*bed), []
        for a, b in contour(surface - level, gx, gz):
            x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
            gx_, gz_ = ground_at(x + .6, z) - ground_at(x - .6, z), ground_at(x, z + .6) - ground_at(x, z - .6)
            slope = math.hypot(gx_, gz_)
            if slope / 1.2 < steepest or gz_ < -.55 * slope or x > 56 and z > 50:          # the camera never sees a face that looks north
                continue
            w = random.uniform(*random.choice(wide))
            if any(math.hypot(x - p, z - q) < (w + r) * .46 for p, q, r in here) or noise.noise(V((x * .15, level, z * .15))) > most:
                continue
            nx, nz, deep = -gx_ / slope, -gz_ / slope, random.uniform(*thick)
            back, feet = deep * .5 - random.uniform(.1, .6), [(s, f) for s in (-.5, -.25, 0, .25, .5) for f in (-.5, 0, .5)]
            while back < deep and near_way(x + nx * (deep / 2 - back), z + nz * (deep / 2 - back)) > -.45:
                back += .15
            cx, cz, lid = x - nx * back, z - nz * back, 1e9
            spots = [(cx - nz * w * s + nx * deep * f, cz + nx * w * s + nz * deep * f) for s, f in feet]
            if any(near_way(*p) > -.3 for p in spots):
                # Under the road's own edge it may stand in the cliff, as long as its head stays well below who walks there.
                if level > path_at(x, z) - 1.6 or inside_at(x, z) < -6:
                    continue
                back = deep * .5 - random.uniform(.2, .75)
                cx, cz = x - nx * back, z - nz * back
                spots = [(cx - nz * w * s + nx * deep * f, cz + nx * w * s + nz * deep * f) for s, f in feet]
                lid = min(path_at(*p) for p in spots if inside_at(*p) > -1.2) - .55 if any(inside_at(*p) > -1.2 for p in spots) else 1e9
                lid = min([lid] + [float(air_y(*p)) - 3 for p in spots if air_at(*p) > -.3])
            if not free(cx, cz, w * .3):
                continue
            behind = max(ground_at(cx - nx * deep * .5 - nz * w * s, cz - nz * deep * .5 + nx * w * s) for s in (-.3, 0, .3))
            top = min(level + rise * random.uniform(.9, 1.35), behind + random.uniform(.1, 1.5), lid - random.uniform(0, 1.2))
            foot = min(ground_at(cx + nx * deep * .5 - nz * w * s, cz + nz * deep * .5 + nx * w * s) for s in (-.5, 0, .5)) - .5
            foot = max(foot, top - 11)
            if top - foot < 1. or hides(cx, cz, top, inside_at):
                continue
            here.append((x, z, w)); n += 1
            rock((cx, (top + foot) / 2, cz), (w, top - foot, deep), degrees(math.atan2(nx, nz)) + random.uniform(-14, 14), -random.uniform(0, 6), random.uniform(-4, 4), n=random.choice((13, 16, 20)), into=bedrock)
        level += rise
    return n
print("[land] slabs", face_(-96, 64, -18, NORTH, -11.5, 34), "pillars", face_(-84, 54, -14, 66, -10.5, 24, bed=(2.2, 3.6), thick=(1.1, 1.9), steepest=1.5, most=.34, wide=((1., 1.8), (1.5, 2.6))))
done("crags")
placed, tries = 0, 0
while placed < 380 and tries < 60000:
    tries += 1
    x, z = random.uniform(-88, 54), random.uniform(-14, 70)
    h, w = ground_at(x, z), inside_at(x, z)
    r = random.uniform(.3, .9) if random.random() < .7 else random.uniform(1., 2.)
    if h < -11.5 or near_way(x, z) > -r - .1 or not free(x, z, r) or hides(x, z, h + r * 1.2) or max(abs(ground_at(x + 1, z) - h), abs(ground_at(x, z + 1) - h)) > 1.1:
        continue
    low_ = min(ground_at(x + a * r * .8, z + b * r * .8) for a in (-1, 1) for b in (-1, 1)) - .25
    tall = h + r * random.uniform(.5, 1.) - low_
    rock((x, low_ + tall / 2, z), (r * 2, tall, r * random.uniform(1.4, 2)), random.uniform(0, 180), random.uniform(-7, 7), random.uniform(-7, 7), n=12, bevel=.05)
    placed += 1
# Before the nook behind the snatchers.
rock((1.3, 4.3, 17.4), (3.2, 2.6, 1.6), 8, 4, 0, n=18, bevel=.07)
done("rock")

# ---- paving -----------------------------------------------------------------------------------------------------------------------------------

def flags(quad, along, size, y_at, ok, tints=PAVE, keep=-.3, into=None, worn=0.):
    """Flat stones cut out of a quadrangle and laid at the height y_at gives."""
    if area(quad) < 0:
        quad = quad[::-1]
    for bit in cut(quad, along, size):
        cx, cz = sum(p[0] for p in bit) / len(bit), sum(p[1] for p in bit) / len(bit)
        if noise.noise(V((cx * .33, 7, cz * .33))) < keep or not ok(cx, cz):
            continue
        loop = inset(bit, random.uniform(.025, .05))
        if len(loop) < 3 or area(loop) < .06:
            continue
        up = random.uniform(.012, .03)
        hull(into or stones, [V((p, y_at(p, q) + h, q)) for p, q in loop for h in (up, -.1)], random.choice(tints).lerp(GROUT, clamp(worn + patch_at(cx, cz) * .5, 0, .5)), bevel=.025, ao=.06, jitter=.05)
def along_line(line, step, half=None):
    k = 0
    while k < len(line) - step - 1:
        a, b, after = line[k], line[k + step], line[min(k + step + 1, len(line) - 1)]
        a2 = line[k + 1]
        w0, w1 = (half or a[3]) * .98, (half or b[3]) * .98
        yield [beside(a, a2, w0, 1), beside(b, after, w1, 1), beside(b, after, w1, -1), beside(a, a2, w0, -1)], math.atan2(b[1] - a[1], b[0] - a[0])
        k += step
laid_ = set()
def unlaid(x, z):
    spot = (round(x * 1.5), round(z * 1.5))
    if spot in laid_ or inside_at(x, z) < .3 or math.hypot(x - MIDDLE[0], z - MIDDLE[1]) < RADIUS - .2 or math.hypot(x - BELL_AT[0], z - BELL_AT[1]) < 5.8 or math.hypot(x - START_AT[0], z - START_AT[1]) < 5.4 or math.hypot(x - 34, z - 11.2) < 5:
        return False
    laid_.add(spot)
    return True
for nodes, keep in ((land.WAYIN, -.12), (land.TOGAP, -.1), (land.TOLANE, -.3), (land.NOOK, .1), (land.TOKNOT, -.25), (land.TOCOURT, -.5), (land.TOSTART, -.4), (land.SETOUT, -.6), (land.ALONG, -.35), (land.HOMEWARD, -.4), (land.ONWARD, -.3)):
    for quad, way in along_line(curve(nodes), 3):
        flags(quad, way, (.5, 1.5), ground_at, unlaid, keep=keep, worn=.12)
for x, z, r in ((-26, 0, 7.4), (-2.4, 2, 4.2), (8.6, 20, 3.4), (14.6, 18.7, 3.), (-54, -5.6, 3.5)):
    flags([(x - r, z - r), (x + r, z - r), (x + r, z + r), (x - r, z + r)], .3 + x * .02, (.6, 1.7), ground_at, lambda p, q: math.hypot(p - x, q - z) < r and unlaid(p, q), keep=-.02, worn=.15)
done("paving")

def rimmed(line, every=(.7, 1.3), skip=.14, y=None, tint=None, lift=.1, sink=.34):
    """Kerb stones along an edge: they stand a hand's breadth over the road at most."""
    pts = [V((p[0], 0, p[1])) for p in line]
    runs = np.cumsum([0] + [(b - a).length for a, b in zip(pts, pts[1:])])
    s = random.uniform(0, .5)
    while s < runs[-1]:
        wide = random.uniform(*every)
        i = min(max(int(np.searchsorted(runs, s + wide / 2)) - 1, 0), len(pts) - 2)
        a, b = pts[i], pts[i + 1]
        p, d = a.lerp(b, clamp((s + wide / 2 - runs[i]) / max(1e-6, runs[i + 1] - runs[i]))), (b - a).normalized()
        s += wide
        if random.random() < skip:
            continue
        top = (y(p.x, p.z) if callable(y) else y) + lift + random.uniform(-.05, .03)
        stone(stones, (p.x, top - sink / 2, p.z), (wide * .97, sink, .42), degrees(math.atan2(-d.z, d.x)) + random.uniform(-2, 2), rough=.03, chips=random.choice((1, 1, 2)), tint=tint or random.choice(MASON).lerp(PAVE[2], .35), bevel=.04, ao=.25)
def edges(nodes, **kw):
    """Kerbs at both sides of a way on the ground, where nothing joins it."""
    for side in sides(nodes):
        run = []
        for p in side + [None]:
            if p and -.35 < inside_at(*p) < .55 and free(*p):
                run.append(p)
            else:
                if len(run) > 3:
                    rimmed(run, y=path_at, **kw)
                run = []
for nodes in (land.WAYIN, land.TOGAP, land.TOLANE, land.TOKNOT, land.TOSTART, land.SETOUT, land.ALONG, land.HOMEWARD, land.ONWARD):
    edges(nodes, skip=.3)

# ---- the road in the air -------------------------------------------------------------------------------------------------------------------------

LAYERS = some("a08d84", "8a7a78", "756874", "5f5670", "4a4468")
def hang(line, seed_, deep=2.3):
    """One torn-out piece of road: a flat top to run on, a rim of masonry, and the earth it stood in, coming to a ragged keel."""
    profile = ((1., 0.), (1.03, -.34), (.97, -.78), (.8, -1.15), (.5, -1.75), (.18, -2.2))
    runs = np.cumsum([0] + [math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(line, line[1:])])
    rows = []
    for k, p in enumerate(line):
        q, o = line[min(k + 1, len(line) - 1)], line[max(k - 1, 0)]
        d = V((q[0] - o[0], 0, q[1] - o[1])).normalized()
        left, t = V((-d.z, 0, d.x)), runs[k] / runs[-1]
        keel = (.42 + .58 * sin(pi * clamp(t, .04, .96)) ** .7) * deep / 2.3
        row = []
        for side in (1, -1):
            loop = []
            for j, (w, h) in enumerate(profile):
                rag = noise.noise(V((runs[k] * .55, j * 1.7 + side * 9, seed_))) if j > 1 else .25 * noise.noise(V((runs[k] * .9, side * 5, seed_)))
                out = p[3] * w * (1 + (.16 * rag if j > 1 else 0)) + (.05 * rag if j == 1 else 0)
                # The ends are drawn in underneath, so that the top juts out, broken.
                back = (.9 * (j / 5) ** 1.1) * (1 if k == 0 else -1 if k == len(line) - 1 else 0) * 1.5
                loop.append(V((p[0], p[2] + h * keel * (1 + .5 * rag if j > 2 else 1), p[1])) + left * side * out + d * back)
            row.append(loop)
        rows.append(row[0] + row[1][::-1])                       # left top ... keel ... right top
    n, points, faces, colors = len(rows[0]), [q for r in rows for q in r], [], []
    def tint(q, j, up):
        bit = fine_at(q.x, q.z)
        if up:
            return GROUT.lerp(PACKED, clamp(.55 + bit * .7 + patch_at(q.x, q.z) * .4))
        level = min(j, n - 1 - j)
        c = LAYERS[min(4, max(0, level - 1))].lerp(rock_at(q.x, q.y, q.z, bit), .35)
        return c.lerp(ROOT_DARK, .07 * level * clamp(.5 + noise.noise(q * .6)))
    def put(f, up=False, out=None):
        a, b, c = (points[i] for i in f[:3])
        normal = (b - a).cross(c - a)
        if normal.length < 1e-9:
            return
        p = line[min(len(line) - 1, f[0] // n)]
        if normal.dot(out or ((a + b + c) / 3 - V((p[0], p[2] - (1.2 if up else .8) * deep / 2.3, p[1])))) < 0:
            f, normal = f[::-1], -normal
        normal = normal.normalized()
        tone = .8 + .24 * max(0, normal.dot(SUN_)) + random.uniform(-.03, .03)
        faces.append(f)
        colors.append([tint(points[i], i % n, up) * tone for i in f])
    for k in range(len(rows) - 1):
        for j in range(n - 1):
            a = k * n + j
            put([a, a + n, a + n + 1]); put([a, a + n + 1, a + 1])
        a, b = k * n, k * n + n - 1                                     # the top
        put([a, b, b + n], True); put([a, b + n, a + n], True)
    for k, o in ((0, 2), (len(rows) - 1, len(rows) - 3)):               # broken ends
        for j in range(1, n - 1):
            put([k * n, k * n + j, k * n + j + 1], False, V((line[k][0] - line[o][0], 0, line[k][1] - line[o][1])))
    hung.add(points, faces, colors)

def hang_round(cx, cz, r, y, seed_, deep=2.6):
    """A torn-out lump of road with a round top."""
    n, points, faces, colors = 18, [], [], []
    for j, (w, h) in enumerate(((1., 0.), (1.03, -.3), (.95, -.75), (.72, -1.3), (.36, -2.), (.05, -2.5))):
        for i in range(n):
            a = 2 * pi * i / n
            rag = noise.noise(V((cos(a) * 1.3, j * 1.9 + seed_, sin(a) * 1.3)))
            q = r * w * (1 + (.2 * rag if j > 1 else .03 * rag))
            points.append(V((cx + cos(a) * q, y + h * deep / 2.5 * min(1, .5 + r / 3) * (1 + (.35 * rag if j > 1 else 0)), cz + sin(a) * q)))
    top = len(points)
    points.append(V((cx, y, cz)))
    def put(f, level):
        a, b, c = (points[i] for i in f[:3])
        normal = (b - a).cross(c - a)
        if normal.length < 1e-9:
            return
        if normal.dot((a + b + c) / 3 - V((cx, y - 1.2, cz))) < 0:
            f, normal = f[::-1], -normal
        tone = .8 + .24 * max(0, normal.normalized().dot(SUN_)) + random.uniform(-.03, .03)
        faces.append(f)
        colors.append([(GROUT.lerp(PACKED, .6) if level < 0 else LAYERS[min(4, level)].lerp(rock_at(*points[i], 0), .35)) * tone for i in f])
    for j in range(5):
        for i in range(n):
            a, b = j * n + i, j * n + (i + 1) % n
            put([a, b, b + n], j); put([a, b + n, a + n], j)
    for i in range(n):
        put([top, (i + 1) % n, i], -1)
    hung.add(points, faces, colors)

ROADS, ROUNDS = {k: np.array(v) for k, v in land.AIR.items()}, land.ROUNDS
def level_of(line):
    def y(x, z):
        return float(trail(np.array(x), np.array(z), [line])[1])
    return y
keels = []
for s, (name, line) in enumerate(ROADS.items()):
    thin = name == "W1"
    if thin:
        continue
    short = line[::2] if len(line) % 2 else np.vstack([line[::2], line[-1:]])
    hang(short, s * 3.7)
    y_at = level_of(line)
    for quad, way in along_line(line, 5):
        flags(quad, way, (.45, 1.35), y_at, lambda p, q: True, keep=-.42, worn=.05)
    for side in (1, -1):
        rimmed([beside(p, q, p[3] - .12, side) for p, q in zip(line, line[1:])], y=y_at, skip=.16)
    # Blocks of its old bed that still hang on, and lumps of the rock it stood on.
    for k in range(3, len(line) - 3, 2):
        for side in (1, -1):
            if random.random() < .45:
                x, z = beside(line[k], line[k + 1], line[k][3] - .1, side)
                d = line[k + 1] - line[k - 1]
                stone(stones, (x, line[k][2] - random.uniform(.5, .75), z), (random.uniform(.6, 1.1), random.uniform(.32, .46), .6), degrees(math.atan2(-d[1], d[0])) + random.uniform(-4, 4), rough=.05, chips=2, tint=random.choice(MASON).lerp(DEEP, .18), bevel=.05, ao=.2)
    for k in range(6, len(line) - 6, max(6, len(line) // 5)):
        p = line[k]
        x, z = beside(p, line[k + 1], random.uniform(-.9, .9), 1)
        tall = random.uniform(1.6, 3.)
        rock((x, p[2] - 1.5 - tall * .4, z), (random.uniform(1.4, 2.6), tall, random.uniform(1.2, 2.)), random.uniform(0, 180), random.uniform(-10, 10), random.uniform(-10, 10), n=13, bevel=.06)
        keels.append((name, V((x, p[2] - 1.6 - tall * .7, z))))
for s, (name, (cx, cz, r, y)) in enumerate(ROUNDS.items()):
    if name == "T":
        continue
    hang_round(cx, cz, r, y, 50 + s * 3)
    flags([(cx - r, cz - r), (cx + r, cz - r), (cx + r, cz + r), (cx - r, cz + r)], s * .7, (.3, .9), lambda p, q: y, lambda p, q: math.hypot(p - cx, q - cz) < r - .25, keep=-.6, worn=.05)
    rimmed(circle(cx, cz, r - .14, 0, 360), every=(.5, .9), y=y, skip=.2)
done("road in the air")

# ---- great roots and wires -------------------------------------------------------------------------------------------------------------------------

def great(nodes, lobes=5, veins=1, shoots=2, wraps=1, rooted=False, **kw):
    if rooted:                                                        # no end stops in the air: both go on into the ground
        for end, other in ((0, 1), (-1, -2)):
            (x, y, z, r), (a, _, b, _) = nodes[end], nodes[other]
            far_ = max(.3, math.hypot(x - a, z - b))
            u, v = (x - a) / far_, (z - b) / far_
            low = ground_at(x + u * 2.2, z + v * 2.2) - .9
            if low < y - .3:
                more = [(x + u * 1.4, y - (y - max(low, y - 7)) * .36, z + v * 1.4, r * .95), (x + u * 2.3, max(low, y - 7), z + v * 2.3, r * .7)]
                nodes = more[::-1] + nodes if end == 0 else nodes + more
    return root(grown, nodes, lobes=lobes, veins=veins, shoots=shoots, wraps=wraps, gold=glow, floor=-15, thread=1.15, **kw)
def carry(name, where, side, foot, r=.6, up=.5):
    """A root that grows out of the basin, goes under a piece of road, and lays its end round the kerb on the other side."""
    line = ROADS[name]
    p = line[int(where * (len(line) - 1))]
    q = line[min(len(line) - 1, int(where * (len(line) - 1)) + 2)] if where < .95 else p + (p - line[-3])
    near_, over = beside(p, q, p[3] + .5, side), beside(p, q, p[3] + .35, -side)
    lip = beside(p, q, p[3] - .1, -side)
    fx, fz = foot
    fy = ground_at(fx, fz) - .6
    y = p[2]
    bow = random.choice((-1, 1)) * random.uniform(1.7, 2.8)
    u = lambda t: fy + (y - fy) * t
    great([(fx + bow * 1.5, fy - .2, fz + random.uniform(-1, 1), r * 1.2), (fx + bow * .5, fy + 1.1, fz, r * 1.5), ((fx * 2 + near_[0]) / 3 - bow * .75, u(.38), (fz * 2 + near_[1]) / 3 + random.uniform(-.8, .8), r * 1.15), ((fx + near_[0] * 3) / 4 - bow * .35, u(.74), (fz + near_[1] * 3) / 4, r),
           (near_[0], y - 2.1, near_[1], r * .9), (p[0], y - 2.5, p[1], r * .8), (over[0], y - 1.5, over[1], r * .6), (over[0] * 1.5 - lip[0] * .5, y - .5, over[1] * 1.5 - lip[1] * .5, r * .42), (lip[0], y + .06, lip[1], r * .2)])
    # A thinner one climbs round it from another place and lets go of it under the road.
    gx, gz = fx - bow * 1.7, fz + random.uniform(-1.6, 1.6)
    great([(gx - bow * .6, ground_at(gx, gz) - .6, gz, r * .7), (gx, u(.14), gz, r * .8), (fx + bow * .1, u(.34), fz + .5, r * .62), ((fx + near_[0]) / 2 + bow * .55, u(.58), (fz + near_[1]) / 2 - .4, r * .5), (near_[0] - bow * .25, y - 2.4, near_[1] - .2, r * .42), (near_[0] + bow * .5, y - 1.5, near_[1], r * .3), (near_[0] + bow * .9, y - .35, near_[1] + .1 * side, r * .12)], lobes=3, shoots=3)
for args in (("R1", .25, -1, (4, 27.5), .55), ("R1", .8, -1, (-10, 42), .6), ("R2", .3, 1, (-17, 28), .6), ("R2", .8, -1, (-26, 43), .5), ("R3", .5, 1, (-43, 27), .65), ("R4", .25, -1, (-53, 44), .55), ("R4", .8, 1, (-61, 29), .7),
             ("R5", .5, 1, (-69, 31), .5), ("R6", .6, 1, (-69, 49), .5), ("R7", .4, 1, (-42, 47), .6), ("R8", .3, 1, (-20, 45.5), .55), ("R8", .85, 1, (-11.5, 46), .45), ("R9", .5, 1, (-3, 45), .55)):
    carry(*args)
# The slow way past the second gap is a root itself: broad, flat on top, grown to both ends.
w1 = ROADS["W1"]
great([(-55.5, 12.4, 60.5, .9)] + [(p[0], p[2] - 1., p[1], .96) for p in w1[::6]] + [(-41.6, 13.1, 56.4, .6), (-40.4, 11.6, 55.6, .3)], lobes=6, shoots=5, wraps=2, veins=2)
hang(np.array([[p[0], p[1], p[2], .8] for p in w1[::3]]), 91, deep=.9)
# The lumps in the air hang on a root each.
for (cx, cz, r, y), (fx, fz), k in ((ROUNDS["A1"], (9, 42.6), .32), (ROUNDS["Q1"], (-58, 50), .5), (ROUNDS["T2"], (-76, 62.5), .3), (ROUNDS["T3"], (-85, 51), .34), (ROUNDS["L1"], (-15, 20), .46)):
    fy = ground_at(fx, fz) - .5
    great([(fx, fy, fz, k * 1.5), ((fx * 2 + cx) / 3, fy + (y - 2 - fy) * .5, (fz * 2 + cz) / 3, k * 1.1), (cx + r * .6, y - 1.9, cz + r * .5, k), (cx - r * .5, y - 1.5, cz - r * .2, k * .75), (cx - r * 1.02, y - .5, cz - r * .35, k * .4), (cx - r * .85, y + .05, cz - r * .2, k * .18)], lobes=4, shoots=2)
# What grows through the lessons: beside the lane, over the knot's rock, and out of the basin over the shore.
for nodes in ([(-1.6, 3.2, 20, .2), (-.6, 5.6, 15.4, .5), (1.4, 5.9, 11.2, .55), (.6, 4.6, 7.6, .4), (-1.4, 2.2, 6.8, .24), (-3.4, .2, 8.6, .14)], [(12.4, 6.6, 12, .24), (9.6, 7., 12.6, .5), (7.9, 5.4, 9.6, .45), (8.4, 3.2, 6.2, .3), (9.6, .6, 4.4, .2)],
              [(-34.6, 1.4, 9.6, .3), (-31.4, 1.6, 9.4, .5), (-27.6, .2, 10.4, .6), (-24, -3.4, 12.6, .7), (-20.6, -8.4, 16.4, .8)], [(23.4, 11.4, 22.4, .3), (20.6, 9.4, 21.2, .55), (17.4, 7.6, 22.8, .5), (14.6, 4, 25.4, .6), (12, -4, 27.6, .7)],
              [(26.4, 17.6, 43.4, .4), (24., 18.2, 45.8, .7), (19., 17., 45.4, .75), (14.4, 17.6, 46.6, .6), (10.4, 14., 46, .7), (6., 4, 44.6, .8), (2, -7, 41.5, .9)], [(15.6, 8.3, 41.8, .4), (17.4, 12, 44.4, .6), (18.4, 16, 45.2, .5), (20, 18.3, 46.2, .25)],
              [(28.4, 8.4, 44, .3), (27, 10.6, 45, .55), (25.8, 15, 46, .5), (26.6, 18.8, 48.6, .35), (26.2, 20.4, 52, .2)], [(48.6, 8.6, 20.6, .3), (50.6, 9.4, 24, .55), (51.4, 9, 29, .6), (51., 9.6, 34.4, .5), (48.8, 11, 38.6, .3)]):
    great(nodes, shoots=3, rooted=True)
# The slide from the headland down to the start: a trough of three roots grown together.
SLIDE = [(22.2, 18.3, 47.8), (24.2, 16.9, 45.4), (25., 14.2, 43.2), (24.6, 11.4, 41.2), (23., 9.3, 39.2), (21.4, 8.35, 37.4), (20.9, 8.2, 36.6)]
for off, lift, r in ((-.95, .28, .44), (0, -.3, .62), (.95, .28, .44)):
    rows = []
    for k, p in enumerate(SLIDE):
        a, b = V(SLIDE[max(0, k - 1)]), V(SLIDE[min(len(SLIDE) - 1, k + 1)])
        s = (b - a).cross(UP).normalized()
        end = .35 if k in (0, len(SLIDE) - 1) else 1
        q = V(p) + s * off + V((0, lift * end, 0))
        rows.append((q.x, q.y, q.z, r * (.55 if end < 1 else 1)))
    root(grown, rows, lobes=4, veins=2, shoots=2 if off else 0, wraps=0, gold=glow, floor=-15, thread=1.3)
done("roots")

def wire(a, b, sag, r=.05, lit=False, n=14):
    line = [V(a).lerp(V(b), t) - V((0, sag * 4 * t * (1 - t), 0)) for t in np.linspace(0, 1, n + 1)]
    strand(glow if lit else grown, line, r, VEIN if lit else STEEL, 5)
    return line
def anchor(x, y, z, yaw=0.):
    """An iron plate with a ring, where a wire is made fast."""
    box(stones, (x, y, z), (.5, .5, .16), yaw, tint=random.choice(PLATING), bevel=.03)
    tube(stones, frame((x, y, z), yaw)((0, 0, -.16)), frame((x, y, z), yaw)((0, 0, .1)), .16, .16, GOLD.lerp(GREENED, .4), n=10, bevel=.02)
def pylon(x, y, z, tall, lean=0.):
    """One of the network's masts: root and plating in one, with a light in its head."""
    top = V((x + lean, y + tall, z))
    root(grown, [(x, y - .6, z, .34), (x + lean * .2, y + tall * .35, z, .22), (x + lean * .6, y + tall * .7, z, .16), (top.x, top.y, top.z, .1)], lobes=3, veins=1, gold=glow, floor=-15, thread=1.3)
    for k in range(3):
        q = V((x, y, z)).lerp(top, .3 + .24 * k)
        box(stones, (q.x, q.y, q.z), (.62 - .1 * k, .3, .5 - .08 * k), random.uniform(-20, 20), tint=random.choice(PLATING), bevel=.04)
    lump(glow, top + V((0, .16, 0)), .17, FLOW, squash=1.3, n=8, bevel=0, ao=0, jitter=0)
    return top
# Wires from the mountain to the road, and along it from mast to mast, always north of the runners.
masts = []
for name, where, tall in (("R1", .3, 3.6), ("R2", .5, 4.), ("R3", .5, 3.8), ("R4", .2, 3.6), ("R7", .5, 3.8), ("R8", .5, 3.8), ("R9", .5, 3.6)):
    line = ROADS[name]
    k = int(where * (len(line) - 1))
    x, z = beside(line[k], line[k + 1], line[k][3] + .35, 1 if line[k + 1][0] > line[k][0] else -1)
    masts.append(pylon(x, line[k][2] - .5, z, tall, random.uniform(-.5, .5)))
for a, b in zip(masts[:3], masts[1:4]):
    wire(a, b, 1.5, .045); wire(a + V((0, -.5, .1)), b + V((0, -.5, .1)), 1.9, .03, lit=True)
for a, b in zip(masts[4:6], masts[5:7]):
    wire(a, b, 1.3, .045); wire(a + V((0, -.5, .1)), b + V((0, -.5, .1)), 1.7, .03, lit=True)
for m_, (x, z) in zip(masts[4:], ((-37, 67), (-16, 66), (0, 64))):
    y = ground_at(x, z) + 1.2
    wire(m_, (x, y, z), .8, .05); anchor(x, y, z - .1)
wire(masts[0], (11.5, 12.9, 41.7), .8, .045)
# The network's light: threads that run together over the floor of the basin, and pools where they meet.
def creep(x, z, turn, long, wide):
    """A thread of light over the ground, downhill by choice."""
    path = []
    for k in range(long):
        if not (-94 < x < 60 and -20 < z < 70) or inside_at(x, z) > -.5 or path and abs(ground_at(x, z) + .07 - path[-1].y) > .8:
            break
        path.append(V((x, ground_at(x, z) + .07, z)))
        gx_, gz_ = ground_at(x + .5, z) - ground_at(x - .5, z), ground_at(x, z + .5) - ground_at(x, z - .5)
        turn += random.uniform(-.5, .5)
        x, z = x + cos(turn) * .55 - clamp(gx_, -1, 1) * .22, z + sin(turn) * .55 - clamp(gz_, -1, 1) * .22
    if len(path) > 5:
        strand(glow, path, [wide * (1 - .7 * k / len(path)) for k in range(len(path))], VEIN.lerp(VEIN_DEEP, random.uniform(0, .5)), 4, True)
        for k in range(8, len(path) - 6, 9):
            if random.random() < .5 and wide > .05:
                creep(path[k].x, path[k].z, random.uniform(0, 6.28), long // 3, wide * .55)
for x, z in ((-9.3, 6), (-9.3, -3), (-52, 40), (-40, 46), (-28, 34), (-16, 44), (-6, 38), (-24, 24), (-38, 24), (-50, 30), (-66, 42), (-8, 28), (2, 34), (-60, 48), (-20, 52), (-34, 54)):
    for k in range(3):
        creep(x + random.uniform(-2, 2), z + random.uniform(-2, 2), random.uniform(0, 6.28), 42, random.uniform(.07, .13))
done("network")

# ---- what people built -----------------------------------------------------------------------------------------------------------------------------

MASONRY = MASON
def wall_line(line, low, parapet=.45, gap=5.5, lamps=2):
    kept = highland.SNOW, highland.SNOW_BLUE
    highland.SNOW, highland.SNOW_BLUE = PAVE[2], PAVE[3]            # its cap stones are bare
    masonry(line, low, parapet=parapet, gap=gap, lamps=lamps)
    highland.SNOW, highland.SNOW_BLUE = kept
def horn(m, at, s, yaw=0., tint=GOLD_LIT, n=8):
    """The couriers' sign: a post horn, one turn and a wide mouth. It looks south."""
    put, line = frame(at, yaw), []
    for t in np.linspace(-.15, 1.12, 18):
        a = 2 * pi * t + pi * .5
        line.append(put(V((cos(a) * .55 * s, sin(a) * .5 * s, .05 * s * sin(a)))))
    a = line[0]; line = [a + (line[0] - line[2]) * 1.2] + line
    strand(m, line, [s * (.045 + .05 * k / len(line)) for k in range(len(line))], tint, n)
    end, d = line[-1], (line[-1] - line[-2]).normalized()
    strand(m, [end, end + d * .22 * s, end + d * .4 * s, end + d * .5 * s], [s * .1, s * .14, s * .22, s * .32], tint, n + 2)
    tube(m, end + d * .44 * s, end + d * .5 * s, .29 * s, .30 * s, GOLD * .5, n=n + 2, bevel=0)

def milestone(m, x, y, z, yaw=0., tall=1.25, lean=0.):
    put = Put(m, (x, y, z), yaw, lean, random.uniform(-3, 3))
    stone(put, (0, .1, 0), (.86, .32, .66), rough=.03, chips=1, tint=MASON[1], bevel=.04)
    stone(put, (0, tall * .5 + .1, 0), (.58, tall, .34), rough=.02, chips=0, tint=PAVE[0], bevel=.05)
    tube(put, (0, tall + .08, -.17), (0, tall + .08, .17), .29, .29, PAVE[2], n=12, bevel=.03)
    horn(put, (0, tall * .84, -.2), .22, tint=GOLD)
    for k in range(3):
        box(put, (0, tall * .5 - k * .15, -.18), (.3 - .06 * k, .05, .03), tint=DEEP.lerp(MASON[3], .3), bevel=0, ao=0)
STONES_AT = [(-36.6, -2.2), (-13.6, -1.4), (11.6, 22.8), (25.4, 17.2), (23.6, 37.2), (11.4, 31.6), (-66.5, 59.6), (21., 62.6)]
for x, z in STONES_AT:
    y = ground_at(x, z) if inside_at(x, z) < .1 else path_at(x, z)
    milestone(stones, x, y, z, random.uniform(-14, 14))

def post_arch(m, glowing, seed_=7, piers=True):
    """The arch that stands here three times over, every time with the same wounds. Its foot at 0, its front to -z; 4.6 m wide inside."""
    with own(seed_):
        for e in (-1, 1):
            stone(m, (e * 3.15, .25, 0), (2.1, .6, 2.2), rough=.04, chips=1, tint=MASON[1], bevel=.06)
            pier(m, e * 3.1, 0, .5, 3.1, 1.6, 1.7, 0, MASON + PAVE[:2], course=.62)
            stone(m, (e * 3.05, 3.22, 0), (2., .32, 2.), rough=.02, chips=1, tint=PAVE[2], bevel=.05)
        voussoirs(m, (0, 3.35, 0), V((1, 0, 0)), 2.3, .8, 1.6, MASON + PAVE[:3], n=13)
        for x in (-1.7, 0, 1.7):                                       # where the three seals sit; on the other two arches they are empty
            tube(m, (x, 5.83, -.7), (x, 5.83, -.9), .86, .84, PAVE[2], n=18, bevel=.03)
            tube(m, (x, 5.83, -.86), (x, 5.83, -.93), .7, .7, DEEP.lerp(MASON[3], .35), n=18, bevel=.01)
        # Above it a wall with a cornice. Its left shoulder is gone.
        for k in range(5):
            y0 = 3.5 + k * .68
            inner = math.sqrt(max(0., 3.15 ** 2 - max(0, y0 + .3 - 3.35) ** 2)) if y0 < 6.2 else 0.
            for e in (-1, 1):
                edge = 3.9 if e > 0 else 3.9 - max(0, k - 2) * .55
                s = inner
                while s < edge - .2:
                    wide = min(random.uniform(.7, 1.3), edge - s)
                    stone(m, (e * (s + wide / 2), y0 + .34, 0), (wide * .98, .67, 1.5), rough=.035, chips=random.choice((0, 1, 2)), tint=random.choice(MASON), bevel=.05)
                    s += wide
        for x, w in ((-.2, 1.5), (1.3, 1.5), (2.8, 1.5), (4., .8)):
            stone(m, (x, 7.05, 0), (w * .98, .36, 2.), rough=.03, chips=1, tint=PAVE[random.randrange(5)], bevel=.05)
        for x, y, r in ((-4.4, .3, 24), (-4.9, .2, -10), (-3.9, .9, 40)):
            stone(m, (x, y, -1.2 + r * .02), (1., .6, .8), r, rough=.05, chips=2, tint=random.choice(MASON), bevel=.05)
        if glowing:
            for line in ([(-3.9, .1, -.9), (-3.7, 1.4, -.95), (-3.2, 2.6, -.98), (-2.9, 3.6, -.9), (-2.9, 4.8, -.9), (-2.8, 5.7, -.82), (-2.4, 6.5, -.8)], [(3.9, 5.2, -.8), (3.4, 4.5, -.82), (3.5, 3.4, -1.02), (3.1, 2.2, -.9), (3.3, 1., -.9), (2.6, .1, -.95)]):
                strand(glowing, [V(p) for p in line], [.05, .07, .07, .06, .05, .04, .03][:len(line)], VEIN, 5, True)
post_arch(Put(stones, (18.6, 18.72, 59.4)), Put(glow, (18.6, 18.72, 59.4)))
post_arch(Put(stones, (26.3, 19.25, 70.8), 32), Put(glow, (26.3, 19.25, 70.8), 32))
faint = lambda c, p: c.lerp(VEIN, .42)
post_arch(Put(stones, (37.5, 21.5, 86), 20, 4, -13, paint=faint), Put(glow, (37.5, 21.5, 86), 20, 4, -13))
for e in (-1, 1):
    solid(18.6 + e * 3.1, 18, 59.4, 1.75, 5, 1.9)
    a = V((cos(radians(-32)), 0, sin(radians(-32))))
    solid(26.3 + a.x * e * 3.1, 18.6, 70.8 + a.z * e * 3.1, 1.75, 5, 1.9, 32)
# The third carries its own lump of ground with it.
rock((37.5, 20.2, 86.2), (9.4, 2.6, 4.6), 18, 4, -13, n=24, bevel=.1); rock((38, 18.2, 86.6), (5, 3.4, 3.4), 40, 0, 0, n=18, bevel=.1)
great([(37, 16.6, 87, .5), (34, 12, 88, .7), (30, 9, 90, .9)], shoots=3); great([(41, 21.4, 85, .3), (44, 19, 86, .5), (47, 12, 89, .8)], shoots=2)
# Walls that close the gate's sides.
for x0, x1 in ((13.2, 14.8), (22.4, 24.4)):
    courses(x0, x1, 17.6, 22.4, 59.9, deep=1.2)
    solid((x0 + x1) / 2, 17, 59.9, x1 - x0 + .3, 6, 1.3)

# The cave's mouth, where they come from.
BX, BZ, BY = -58.6, -5.6, 7.
for t in np.linspace(0, pi, 11):
    stone(stones, (BX, BY + 2.3 + sin(t) * 2., BZ + cos(t) * 2.1), (1.2, .7, .6), rough=.03, chips=1, tint=random.choice(MASON), pitch=degrees(t), bevel=.05)
for dz in (-2.1, 2.1):
    for k in range(4):
        stone(stones, (BX, BY + .3 + k * .6, BZ + dz), (1.25, .59, .62), rough=.03, chips=1, tint=random.choice(MASON), bevel=.05)
box(stones, (BX - .8, BY + 1.9, BZ), (.3, 4.4, 4.2), tint=lin("191432"), bevel=0)
for x, z, w, tall, deep in ((BX - 2.2, BZ - 5., 5, 7, 5), (BX - 2.4, BZ + 5., 5, 9, 5), (BX - 3, BZ, 5, 6, 8)):
    y0 = BY - 1.5 if tall != 6 else BY + 4.2
    rock((x - .5, y0 + tall / 2, z), (w * .9, tall, deep * .9), random.uniform(-12, 12), 3, random.uniform(-5, 5), n=22, bevel=.08)
    for k in range(7):
        a, t = random.uniform(-2.2, 1.), random.uniform(.35, .85)
        rock((x + cos(a) * w * .42, y0 + tall * t / 2 - .3, z + sin(a) * deep * .44), (random.uniform(1.2, 2.4), tall * t, random.uniform(1.2, 2.2)), random.uniform(0, 180), random.uniform(-5, 5), random.uniform(-5, 5), n=14, bevel=.07)
solid(BX - .6, BY - .5, BZ, 1.2, 8, 12)

# Parapets where the road hugs a drop, low enough to look over.
wall_line(sides(land.WAYIN)[1], 5, parapet=.38, gap=6.5)
wall_line(sides(land.TOKNOT)[1], 5, parapet=.36, gap=5.6)
wall_line(circle(34, 11.2, 5.2, 150, 400), 8, parapet=.36, gap=4.6)
wall_line(circle(-2.4, 2, 4.4, 190, 330), 6, parapet=.36, gap=4.2)
wall_line(circle(*MIDDLE, RADIUS, -80, 60), 8, parapet=.5, gap=5.)
wall_line(circle(*MIDDLE, RADIUS, 200, 258), 7, parapet=.4, gap=5.)
wall_line(circle(*START_AT, 5.6, 190, 330), 7, parapet=.34, gap=4.4)
wall_line(circle(*BELL_AT, 6, 180, 285), 10, parapet=.34, gap=4.6)
done("walls")

# ---- the two hammers' yard and the gate behind it --------------------------------------------------------------------------------------------------

GZ = 17.8
for e in (-1, 1):
    pier(stones, 34 + e * 2.5, GZ, 6.4, 10., 1.2, 1.4, 0, MASON, course=.62)
    stone(stones, (34 + e * 2.5, 10.1, GZ), (1.7, .3, 1.9), rough=.02, chips=1, tint=PAVE[2], bevel=.05)
    solid(34 + e * 2.5, 6, GZ, 1.4, 5, 1.6)
    x0, x1 = (34 + e * 3.1, 34 + e * 6.6) if e > 0 else (34 + e * 5.6, 34 + e * 3.1)
    courses(x0, x1, 6.6, 8.9, GZ + .1, deep=.9, skip=lambda x, y: y > 9.3 - abs(x - 34) * .1 - .4 * noise.noise(V((x, 0, 0))))
    solid((x0 + x1) / 2, 6, GZ + .1, x1 - x0, 5, 1.)
bow_ = [V((34 - cos(a) * 2.5, 10.15 + sin(a) * 1.25, GZ)) for a in np.linspace(0, pi, 13)]      # only an iron hoop: a lintel would hide who stands behind it
strand(stones, bow_, [.07] * 13, IRON, 6)
horn(stones, (34, 11.75, GZ), .42)
ring_floor(34, 11.2, PLATE, 5.1, PAVE, ((2., .4),), dust=GROUT, blown=.1)
inlaid(34, 11.2, PLATE, 2.2, .05)

# ---- the post house and its court -------------------------------------------------------------------------------------------------------------------

CX, CZ = MIDDLE
ring_floor(CX, CZ, COURT, RADIUS, PAVE, ((4., .5), (8.4, .5)), dust=GROUT, blown=.12)
for r in (4.06, 4.44, 8.46, 8.84):
    inlaid(CX, CZ, COURT, r, .05)
ring_floor(*START_AT, START, 5.5, PAVE, ((3.4, .45),), dust=GROUT, blown=.1); inlaid(*START_AT, START, 3.6, .05)
ring_floor(*BELL_AT, HEAD, 5.9, PAVE, ((3.4, .45),), dust=GROUT, blown=.1); inlaid(*BELL_AT, HEAD, 3.6, .05)
ROOFED = some("5a6488", "6a7598", "4b5476")
def post_house():
    """Two storeys with their front half torn away, so that one sees in; its roof hangs over it, broken in two."""
    y, z = COURT, 42.6
    door = lambda x, h: abs(x - 36.2) < 1.15 and h < y + 2.9 or abs(x - 32) < .7 and y + 1.1 < h < y + 2.7 or abs(x - 40.6) < .75 and y + 1.1 < h < y + 2.7 or any(abs(x - c) < .7 and y + 4.2 < h < y + 5.8 for c in (33.4, 36.4, 39.6))
    broken = lambda x: y + 6.6 - max(0, 33.6 - x) * 1.5 - max(0, x - 40.5) * 1.1 + .5 * noise.noise(V((x * .8, 1, 0)))
    courses(29.6, 44.4, y - 1, y + 7, z, deep=.8, skip=lambda x, h: door(x, h) or h > broken(x), tints=PAVE[1:4] + MASON[:3])
    box(stones, (36.2, y + 1.5, z + .9), (2.6, 3.4, .1), tint=lin("1d1736"), bevel=0)
    for x in (32, 40.6, 33.4, 36.4, 39.6):
        high = x in (33.4, 36.4, 39.6)
        box(stones, (x, y + (5. if high else 1.9), z + .42), (1.6, 1.8, .1), tint=lin("1d1736"), bevel=0)
        if x in (40.6, 33.4):
            box(lights, (x, y + (5. if high else 1.9), z + .3), (1.1, 1.3, .06), tint=EMBER * .8, bevel=0, ao=0, jitter=0)
        for s_ in (-.28, .28):
            box(stones, (x + s_, y + (5. if high else 1.9), z + .1), (.07, 1.6, .07), tint=TIMBER[0], bevel=0)
        stone(stones, (x, y + (4.1 if high else 1.), z - .16), (1.8, .2, .95), rough=.02, chips=1, tint=PAVE[2], bevel=.04)
    for e in (-1, 1):
        stone(stones, (36.2 + e * 1.3, y + 1.4, z - .2), (.5, 2.9, .9), rough=.02, chips=1, tint=PAVE[2], bevel=.05)
    stone(stones, (36.2, y + 3.05, z - .25), (3.5, .5, 1.1), rough=.02, chips=1, tint=PAVE[2], bevel=.05)
    horn(stones, (36.2, y + 3.75, z - .5), .62)
    box(stones, (37, y + 3.55, z), (14, .22, 1.), tint=TIMBER[1], bevel=.03)
    for x in (30.2, 44):
        courses(x - .4, x + .4, y - 1, y + (4.6 if x < 35 else 3.6), z + 2, deep=4., tints=MASON)
    courses(30, 44, y - 1, y + 6.4, z + 5, deep=.8, skip=lambda x, h: h > y + 6.6 - abs(x - 37) * .25, tints=MASON)
    # The roof: one half lies on the back wall, the other hangs a storey higher and turns away.
    for cx, w, up, yaw_, roll_ in ((39.4, 7., 0, 0, -3), (32.6, 5.2, 1.5, -9, 9)):
        m = Put(stones, (cx, y + 6.7 + up, z + 2.6), yaw_, 0, roll_)
        rows = [[V((x, 2.5 * (1 - t), -3.2 * t - .1)) for x in np.linspace(-w / 2, w / 2, 9)] for t in np.linspace(0, 1, 6)]
        sheet(m, rows, lambda p: random.choice(ROOFED) * random.uniform(.9, 1.1), lambda c: V((0, 1, -1)))
        sheet(m, [[V((p.x, p.y - .2, p.z)) for p in r] for r in rows], lambda p: TIMBER[1] * .6, lambda c: V((0, -1, 1)))
        for t in np.linspace(0, 1, 6):
            for x in np.arange(-w / 2 + .2, w / 2, .55):
                box(m, (x + .15 * (int(t * 5) % 2), 2.5 * (1 - t) + .05, -3.2 * t - .2), (.5, .07, .74), pitch=-38, tint=random.choice(ROOFED), bevel=.015, ao=.1, roll=random.uniform(-3, 3))
        for x in (-w / 2, w / 2):
            tube(m, (x, 2.55, 0), (x, -.1, -3.3), .1, .1, TIMBER[0], n=6, bevel=0)
        tube(m, (-w / 2 - .2, 2.6, 0), (w / 2 + .2, 2.6, 0), .13, .13, TIMBER[2], n=6, bevel=0)
    solid(33, y - .5, z, 4.2, 6, 1.); solid(41, y - .5, z, 7, 6, 1.); solid(36.2, y - .5, z + 1, 3, 5, .4)
post_house()
for x, z in ((-51, -3.5), (-31.8, 5.7), (14., 47.4), (21.5, 57.3)):      # lanterns where somebody who falls comes back, and where no wall carries one
    y = float(height(x, z)[0])
    lamp(x, y, z)
    solid(x, y - .2, z, .7, 1.9, .7)
for _ in range(26):                                                  # slates from the roof and chips of the wall lie before it; flat enough to walk over
    x, z = random.uniform(29.6, 42), random.uniform(38.6, 41.9)
    if math.hypot(x - CX, z - CZ) < RADIUS - .3:
        box(stones, (x, COURT + .05, z), (random.uniform(.3, .6), .06, random.uniform(.25, .5)), random.uniform(0, 180), pitch=random.uniform(-4, 4), roll=random.uniform(-4, 4), tint=random.choice(ROOFED + MASON[:2]), bevel=.012, ao=.1)
great([(45.4, 8, 45.6, .3), (44.6, 12, 43.6, .45), (42, 14.4, 42, .5), (39, 14.8, 42.2, .42), (37.6, 12.6, 41.9, .3), (38.4, 10.6, 41.7, .2), (39.2, 8.2, 41.4, .1)], shoots=4)
# The stable in the west, two walls of it, and the yard door in the east.
courses(25.4, 29.2, 7.6, 10.4, 39.4, skip=lambda x, y: y > 10.6 - (29.2 - x) * .5, deep=.7)
solid(27.3, 7.4, 39.4, 3.9, 3.4, .8)
for z in (37.6, 39):
    stone(stones, (25.2, 8.9, z), (.7, 2.2 - (39 - z) * .6, 1.3), rough=.05, chips=2, tint=random.choice(MASON), bevel=.05)
solid(25.2, 7.4, 38.3, .8, 2.6, 2.6)
for dz in (-1.5, 1.5):
    pier(stones, 48.9, 28.6 + dz, 7.6, 10.6 + dz * .3, .9, .9, 0, MASON, course=.6)
    solid(48.9, 7.4, 28.6 + dz, 1., 4, 1.)
# The wall one can get up to: crates, then along the top to the corner.
WALL_TOP = 10.3
for (x0, z0), (x1, z1) in (((46.3, 36.2), (44.9, 38.3)), ((44.9, 38.3), (42.2, 40.6))):
    d = V((x1 - x0, 0, z1 - z0)); long, yaw_ = d.length, degrees(math.atan2(-d.z, d.x))
    for k in range(4):
        s = random.uniform(-.3, 0)
        while s < long:
            wide = random.uniform(.7, 1.2)
            p = V((x0, 0, z0)) + d.normalized() * (s + wide / 2)
            if 0 <= s + wide / 2 <= long:
                stone(stones, (p.x, COURT + .28 + k * .575, p.z), (wide * .98, .57, 1.25), yaw_, rough=.03, chips=random.choice((0, 1)), tint=random.choice(MASON), bevel=.045, ao=.14)
            s += wide
    solid((x0 + x1) / 2, COURT - .3, (z0 + z1) / 2, long + .5, WALL_TOP - COURT + .3, 1.25, yaw_)
def crate(x, y, z, s, yaw_, h=None):
    h = h or s
    box(stones, (x, y + h / 2, z), (s, h, s), yaw_, tint=TIMBER[1], bevel=.03, ao=.25)
    put = Put(stones, (x, y, z), yaw_)
    for e in (-1, 1):
        for a, b in (((e * s * .47, h * .5, -s * .5), (.14, h * 1.01, .08)), ((0, h * .5 + e * h * .44, -s * .5), (s, .13, .08)), ((e * s * .5, h * .5, -s * .44), (.08, h * 1.01, .14)), ((e * s * .5, h * .5 + h * .44, 0), (.08, .13, s)), ((e * s * .44, h + .02, 0), (.13, .06, s))):
            box(put, a, b, tint=TIMBER[2], bevel=.015, ao=0)
    solid(x, y - .1, z, s, h + .1, s, yaw_)
crate(46., COURT, 34.4, 1.3, 12, 1.15); crate(47.4, COURT, 35., 1.1, -20, 1.); crate(30., COURT, 40.4, 1.2, 8); crate(31.3, COURT, 40.8, .9, -24)
def coach(x, y, z, yaw_, tilt):
    """A mail coach on its side wheels, one of them gone."""
    m = Put(stones, (x, y, z), yaw_, 0, tilt)
    for k, (w, h, d, yy) in enumerate(((3., .22, 1.5, .95), (2.8, 1.1, 1.45, 1.6), (3.1, .16, 1.7, 2.22))):
        box(m, (0, yy, 0), (w, h, d), tint=(TIMBER[0], CRIMSON, TIMBER[2])[k], bevel=.06)
    for xx in (-.75, .2):
        box(m, (xx, 1.72, -.74), (.62, .56, .05), tint=lin("1d1736"), bevel=0)
    for w in (-1.42, 1.42):
        box(m, (w, 1.6, 0), (.1, 1.2, 1.5), tint=GOLD * .8, bevel=.02)
    horn(m, (1., 1.7, -.78), .24)
    for xx, zz in ((-1., -.85), (1.05, -.85), (-1., .85)):
        for k in range(14):
            a, b = 2 * pi * k / 14, 2 * pi * (k + 1) / 14
            tube(m, (xx + cos(a) * .62, .62 + sin(a) * .62, zz), (xx + cos(b) * .62, .62 + sin(b) * .62, zz), .07, .07, TIMBER[1], n=5, bevel=0)
        for k in range(6):
            a = 2 * pi * k / 6
            tube(m, (xx, .62, zz), (xx + cos(a) * .6, .62 + sin(a) * .6, zz), .04, .04, TIMBER[2], n=4, bevel=0)
    solid(x, y - .2, z, 3., 2.4, 1.7, yaw_)
coach(46., COURT, 25.3, -44, 7)
coach(-45, ground_at(-45, 30), 30, 30, 24)
done("post house")

# ---- the start, the clock, the bell ------------------------------------------------------------------------------------------------------------------

# A beam for the three start lamps, north of where they wait.
for x in (13.5, 19.1):
    y = ground_at(x, 38.2)
    tube(stones, (x, y - .6, 38.3), (x, START + 3.5, 38.3), .17, .14, TIMBER[0], n=8, bevel=.02)
    lashing(stones, (x, START + 3.3, 38.3), (0, 1, 0), .2)
    solid(x, y - .4, 38.3, .4, 4.5, .4)
tube(stones, (13., START + 3.45, 38.3), (19.6, START + 3.45, 38.3), .13, .13, TIMBER[2], n=8, bevel=.02)
for x in (14.7, 16.3, 17.9):
    tube(stones, (x, START + 3.4, 38.25), (x, START + 3.2, 38.25), .05, .05, IRON, n=5, bevel=0)
    tube(stones, (x, START + 3.25, 38.25), (x, START + 3.15, 38.25), .2, .3, GOLD.lerp(GREENED, .3), n=10, bevel=.02)
    for a in range(4):
        tube(stones, (x + cos(a * pi / 2 + .8) * .26, START + 3.18, 38.25 + sin(a * pi / 2 + .8) * .26), (x + cos(a * pi / 2 + .8) * .2, START + 2.62, 38.25 + sin(a * pi / 2 + .8) * .2), .025, .025, IRON, n=4, bevel=0)
for e in (-1, 1):
    pier(stones, 13.6, 34.5 + e * 2.72, START - 1.4, START + 1.9, .5, .5, 0, MASON, course=.5)
    tube(stones, (13.6, START + 1.9, 34.5 + e * 2.72), (13.6, START + 2.15, 34.5 + e * 2.72), .3, .12, GOLD_LIT.lerp(GREENED, .2), n=8, bevel=.02)
    solid(13.6, START - 1, 34.5 + e * 2.72, .5, 3.1, .5)
# The clock's board stands on the rock under the headland.
for x in (11.6, 16.4):
    y = ground_at(x, 41.6)
    tube(stones, (x, y - .8, 41.7), (x, ground_at(14, 41.4) + 4.4, 41.7), .16, .12, TIMBER[1], n=7, bevel=.02)

# ---- the old post tower ----------------------------------------------------------------------------------------------------------------------------------

def tower():
    """Broken in the middle; the upper part never came down. Its floor is where the long way turns."""
    cx, cz, r, top = land.TOWER
    rng = range(18)
    for level, y in enumerate(np.arange(-9, 6.5, .9)):
        for k in rng:
            a = 2 * pi * (k + .5 * (level % 2)) / 18
            if y > 3.5 + 2.5 * noise.noise(V((cos(a) * 1.5, 2, sin(a) * 1.5))) or sin(a) > .5:
                continue
            q = r * .9
            stone(stones, (cx + cos(a) * q, y + .45, cz + sin(a) * q), (2 * pi * q / 18 * .99, .88, 1.), -degrees(a) + 90, rough=.04, chips=random.choice((0, 1, 2)), tint=random.choice(MASON).lerp(DEEP, clamp((3 - y) * .05, 0, .6)), bevel=.05, ao=.12)
    for level, y in enumerate(np.arange(top - 4.6, top - .2, .78)):
        for k in rng:
            a = 2 * pi * (k + .5 * (level % 2)) / 18
            if y < top - 3.4 + 1.6 * noise.noise(V((cos(a) * 1.7, 5, sin(a) * 1.7))) or sin(a) > .6:
                continue
            q = r * .96
            stone(stones, (cx + cos(a) * q, y + .39, cz + sin(a) * q), (2 * pi * q / 18 * .99, .77, .9), -degrees(a) + 90, rough=.04, chips=random.choice((0, 1)), tint=random.choice(MASON), bevel=.05, ao=.12)
    hang_round(cx, cz, r, top, 77, deep=3.6)
    ring_floor(cx, cz, top, r, PAVE, ((2.2, .4),), dust=GROUT, blown=.1)
    # What is left of its wall: in the north-west, a window in it, and the way out to the lost seal behind.
    for level in range(5):
        for k in range(18):
            a = 2 * pi * (k + .5 * (level % 2)) / 18
            deg = degrees(a) % 360
            tall = 5 - abs(deg - 150) / 17
            if not (128 < deg < 205) or level > tall or 158 < deg < 184 and level < 4:
                continue
            q = r + .25
            x, z = cx + cos(a) * q, cz + sin(a) * q
            stone(stones, (x, top + .36 + level * .72, z), (2 * pi * q / 18 * .99, .71, .7), -degrees(a) + 90, rough=.03, chips=random.choice((0, 1)), tint=random.choice(MASON), bevel=.05, ao=.12)
            if level == 0:
                solid(x, top - .2, z, 1.35, 3, .7, -degrees(a) + 90)
    lamp(cx + 2., top, cz + 2.4, 1.)
    solid(cx + 2., top - .2, cz + 2.4, .7, 1.8, .7)
tower()
great([(-71, -9, 41, .9), (-73.6, -2, 42.4, .8), (-74.4, 4, 43.6, .75), (-76, 8.4, 44.6, .6), (-79.2, 10.6, 45.6, .5), (-80.4, 12.4, 46.4, .3), (-79.6, 14.4, 48.6, .24), (-78, 16, 49.9, .12)], shoots=4, wraps=2)
great([(-82, -2, 52, .8), (-80.6, 5, 50, .7), (-78, 8.6, 48.6, .55), (-74.6, 9.6, 48, .4), (-72.4, 11.6, 47.4, .2)], shoots=3)

# ---- what the basin has swallowed ------------------------------------------------------------------------------------------------------------------------

def stump(x, z, w, d, tall, yaw_, tilt=0.):
    """A house the basin has: three walls and a gable, leaning."""
    y = min(ground_at(x + a, z + b) for a in (-w / 3, w / 3) for b in (-d / 3, d / 3)) - .5
    m = Put(stones, (x, y, z), yaw_, tilt * .4, tilt, paint=lambda c, p: c.lerp(DEEP, clamp((4 - p.y) * .035, 0, .5)))
    for (ax, az), (bx, bz), h in (((-w / 2, d / 2), (w / 2, d / 2), tall), ((-w / 2, -d / 2), (-w / 2, d / 2), tall * .7), ((w / 2, -d / 2), (w / 2, d / 2), tall * .55), ((-w / 2, -d / 2), (-w * .1, -d / 2), tall * .4)):
        a, b = V((ax, 0, az)), V((bx, 0, bz))
        long = (b - a).length
        for k in range(int(h / .75)):
            s = random.uniform(-.4, 0)
            while s < long:
                wide = random.uniform(.8, 1.5)
                t = (s + wide / 2) / long
                s += wide
                if not 0 <= t <= 1 or k * .75 > h * (.72 + .4 * noise.noise(V((t * 3, k * .2, w)))) or .4 < t < .6 and 1 < k < 4 and long > 3:
                    continue
                p = a.lerp(b, t)
                stone(m, (p.x, k * .75 + .37, p.z), (wide * .98, .74, .6), degrees(math.atan2(-(b - a).z, (b - a).x)), rough=.05, chips=random.choice((1, 2)), tint=random.choice(MASON), bevel=.05, ao=.15)
for args in ((-36, 46, 6, 5, 6.5, 12, 5), (-13, 36, 5, 4.4, 5, -20, -7), (-54, 30, 5.4, 5, 6, 24, 6), (-24, 46, 4.4, 4.4, 8, 4, -9), (-2, 41, 4.6, 4, 5.5, -12, 6), (-62, 42, 4.6, 4.6, 5, 30, -8), (-43, 20, 5, 4.4, 4, -8, 4)):
    stump(*args)
def torn_piece(x, y, z, w, d, yaw_, pitch_, roll_):
    """A bit of road that hangs far from any use."""
    m = Put(stones, (x, y, z), yaw_, pitch_, roll_)
    for a in np.arange(-w / 2 + .5, w / 2, 1.):
        for b in np.arange(-d / 2 + .5, d / 2, 1.):
            if random.random() > .14:
                stone(m, (a, 0, b), (.97, .3, .97), rough=.04, chips=1, tint=random.choice(PAVE).lerp(DEEP, .25), bevel=.04, ao=.1)
    rock((x, y - .9, z), (w * .8, 1.7, d * .8), yaw_, pitch_, roll_, n=16, bevel=.07)
for args in ((-20, 1., 43.5, 4, 3, 20, 14, 10), (-44, 4, 41, 3.4, 3, -30, -12, 16), (-33, -3, 28, 4, 3, 10, 20, -8), (-58, 2, 45, 3, 3, 40, 10, -14), (-6, 3.4, 45.6, 3, 2.6, -18, -10, 12), (-10, -4, 30, 3.6, 3, 36, -16, -8), (-27, 8, 48.6, 2.6, 2.4, 8, 18, 12), (-67, 4, 37, 2.6, 2.4, 0, -14, 20)):
    torn_piece(*args)

def dead_tree(x, z, tall, y=None):
    """A tree the network has drunk from: bare, pale, with a last thread of light in it."""
    y = ground_at(x, z) if y is None else y
    lean = random.uniform(-.2, .2) * tall
    line = [(x, y - .3, z, tall * .06), (x + lean * .3, y + tall * .35, z, tall * .042), (x + lean * .7, y + tall * .7, z + .1, tall * .026), (x + lean, y + tall, z, tall * .01)]
    strand(grown, [V(p[:3]) for p in line], [p[3] for p in line], ROOT_MID.lerp(FROST, .25), 6)
    for k in range(7):
        t, a = .35 + .6 * k / 7, k * 2.4 + x
        p = V((x + lean * t, y + tall * t, z))
        d = V((cos(a), .75, sin(a) * .7)) * tall * (.34 - .2 * t)
        strand(grown, [p, p + d * .55 + V((0, .05, 0)), p + d + V((0, tall * .06, 0))], [tall * .02, tall * .012, .01], ROOT_MID.lerp(FROST, random.uniform(.1, .4)), 4)
trees, tries = [], 0
while len(trees) < 66 and tries < 30000:
    tries += 1
    x, z, tall = random.uniform(-86, 52), random.uniform(-13, 70), random.uniform(2.2, 4.8)
    h, w = ground_at(x, z), inside_at(x, z)
    if h < -11 or w > -1. or not free(x, z, 1.2) or air_at(x, z) > -1.2 and h + tall > air_y(x, z) - 3 or max(abs(ground_at(x + .8, z) - h), abs(ground_at(x, z + .8) - h)) > 1. or any(math.hypot(x - p, z - q) < 3 for p, q in trees) or hides(x, z, h + tall * .8):
        continue
    trees.append((x, z)); dead_tree(x, z, tall)
tufts = 0
for _ in range(120000):
    x, z = random.uniform(-64, 52), random.uniform(-13, 74)
    w, h = inside_at(x, z), ground_at(x, z)
    if not (-3.4 < w < .25) or h < -5 or not free(x, z) or max(abs(ground_at(x + .5, z) - h), abs(ground_at(x, z + .5) - h)) > .7 or noise.noise(V((x * .3, 1, z * .3))) < -.05:
        continue
    bloom_ = noise.noise(V((x * .24, 9, z * .24))) > .16
    tuft(plants, (x, h - .03, z), random.uniform(.26, .5), 5, (VEIN_DEEP.lerp(CRAG[0], .45), VEIN.lerp(CRAG[3], .35)) if bloom_ else (SNOW_BLUE * .9, SNOW * 1.2), back=True)
    tufts += 1
    if tufts > 2300:
        break
for _ in range(60000):                                               # thinner, over the slopes that the course looks at
    x, z = random.uniform(-90, 52), random.uniform(-13, 76)
    h, w = ground_at(x, z), inside_at(x, z)
    if not -16 < w < -3.4 or h < -8 or not free(x, z) or max(abs(ground_at(x + .5, z) - h), abs(ground_at(x, z + .5) - h)) > .55 or noise.noise(V((x * .2, 4, z * .2))) < .02:
        continue
    tuft(plants, (x, h - .03, z), random.uniform(.34, .62), 4, (SNOW_BLUE * .85, SNOW * 1.12) if random.random() < .8 else (VEIN_DEEP.lerp(CRAG[0], .45), VEIN.lerp(CRAG[3], .35)), back=True)
    tufts += 1
    if tufts > 3500:
        break
def pennants(a, b, sag, n):
    """The couriers' small cloths, which still show the way."""
    line = wire(a, b, sag, .025, n=10)
    for k in range(n):
        t = (k + .5) / n
        p = V(a).lerp(V(b), t) - V((0, sag * 4 * t * (1 - t), 0))
        d, tint = (V(b) - V(a)).normalized(), (CRIMSON, lin("d6cbb4"), lin("4f7f96"))[k % 3] * random.uniform(.9, 1.05)
        for e in (1, -1):
            sheet(plants, [[p + d * .2, p - d * .2], [p + d * .05 - V((0, .6, -.16)), p - d * .05 - V((0, .6, -.16))]], lambda q: tint * (1 if e > 0 else .8), lambda c: V((0, 0, -e)))
def mast(x, z, tall=3.4, y=None):
    y = ground_at(x, z) if y is None else y
    tube(stones, (x, y - .5, z), (x, y + tall, z), .09, .06, random.choice(TIMBER), n=6, bevel=0)
    return V((x, y + tall, z))
for (ax, az), (bx, bz), n in (((-50, -3.2), (-41, -4.6), 9), ((-33, 8.2), (-20, 7.6), 12), ((26.6, 36.4), (16.6, 40.6), 9), ((10.4, 21.6), (18.6, 20.9), 7), ((11.6, 55.6), (15.3, 57.8), 4)):
    pennants(mast(ax, az), mast(bx, bz), .7, n)
done("things that grow")

# ---- the country beyond --------------------------------------------------------------------------------------------------------------------------------------

def far_height(x, z):
    """Mountains behind, higher in the west; in the north-east the land falls away to Ashforge."""
    west = smooth(60, -40, x)
    h = -24 + (22 + 26 * west) * smooth(NORTH - 4, NORTH + 30, z) + 120 * ridged(x + 30, z, 170, 347, 5) ** 1.6 * smooth(NORTH, 260, z) * (.35 + .65 * west) + 9 * rough(x, z, 30, 341)
    side = np.maximum(smooth(-92, -150, x), smooth(66, 140, x) * .25)
    h = np.maximum(h, -24 + side * (64 + 18 * rough(x, z, 40, 345)) + 40 * ridged(x, z, 90, 349, 4) * side)
    q = h / 6.5 + .5 * rough(x, z, 40, 351)
    return h + (np.floor(q) + smooth(.3, .9, q - np.floor(q)) - q) * 6.5 * .75
def lay_far():
    def field(xs, zs):
        x, z = np.meshgrid(xs, zs)
        y = far_height(x, z)
        points, faces, colors, n = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())], [], [], len(xs)
        for k in range(len(zs) - 1):
            for i in range(n - 1):
                for q in ([k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1], [k * n + i, (k + 1) * n + i + 1, k * n + i + 1]):
                    a, b, c = (points[j] for j in q)
                    if max(a.y, b.y, c.y) < -14:
                        continue
                    normal, m = (b - a).cross(c - a).normalized(), (a + b + c) / 3
                    frost = clamp((normal.y - .66 + .2 * noise.noise(m * .05)) * 5) * clamp((m.y - 4) / 30)
                    rock_ = CRAG[int(m.y / 5 + 2 * noise.noise(m * .02)) % 5].lerp(DEEP, clamp(.3 - m.y * .01, 0, .5))
                    lit = .72 + .34 * max(0, normal.dot(SUN_)) + random.uniform(-.03, .03)
                    faces.append(q); colors.append(aired(rock_.lerp(FROST, frost) * lit, m.x, m.z))
        far.add(points, faces, colors)
    field(spread((-330, -120, 9), (-120, 110, 3.4), (110, 330, 9)), spread((NORTH - 1, 180, 3.4), (180, 260, 7), (260, 460, 12)))
    field(spread((-240, -99, 6)), spread((-90, NORTH, 6))); field(spread((71, 200, 6)), spread((-90, NORTH, 6)))
lay_far()
SMOKE, FIRE = lin("5b4650"), lin("e08a4e")
for x, z, w, tall in ((74, 190, 7, 30), (88, 204, 6, 38), (104, 196, 8, 26), (62, 214, 5, 24)):      # Ashforge's chimneys
    for k in range(4):
        hull(distant, [V((x + sx * w * (.5 - .07 * (k + t)), -10 + tall * (k + t) / 4, z + sz * w * (.5 - .07 * (k + t)))) for sx in (-1, 1) for sz in (-1, 1) for t in (0, 1)], SMOKE * random.uniform(.85, 1.05), bevel=0, ao=.1)
    box(distant, (x, -10 + tall, z), (w * .7, 1.2, w * .7), tint=FIRE, bevel=0, ao=0, jitter=0)
viaduct((-130, 168), (-40, 176), 22, -12, 8)
bastion(-70, 20, 190, 16, 12, 22, windows=3); tower_roof(-70, 42, 190, 11); bastion(-52, 20, 194, 9, 9, 13, windows=1)

HORIZON, LOW_, MIDDLE_, ZENITH = lin("f0c9b8"), lin("c9a6cb"), lin("7d7fc0"), lin("39407f")
def heaven(p):
    e = clamp((p.y + 10) / 420)
    c = HORIZON.lerp(LOW_, clamp(e * 8)).lerp(MIDDLE_, clamp((e - .07) * 4)).lerp(ZENITH, clamp((e - .24) * 2.2))
    c = c.lerp(lin("e6a98c"), clamp(p.x / 700) * clamp(1 - e * 6) * .6)          # the forge's glow in the east
    return c.lerp(lin("f4dccb"), clamp(1.5 * noise.noise(V((p.x * .004, p.y * .022, p.z * .004))) - .1) * clamp(1 - e * 2.6) * .55)
dome = [[(sin(a) * cos(e) * 700, sin(e) * 700 - 30, 30 + cos(a) * cos(e) * 700) for a in np.linspace(-pi, pi, 49)] for e in np.radians([-6, 0, 2, 4, 7, 10, 14, 19, 25, 33, 44, 58, 74, 89.9])]
sheet(sky, dome, heaven, lambda c: V((0, 60, 30)) - c)
for x, z, r in ((-9.3, 0, 2.6), (-9, -10, 6), (-26, -17, 8), (-44, -24, 9), (6, -14, 8), (26, -12, 8), (46, -14, 9), (62, 6, 9), (60, 26, 7), (40, 76, 7), (54, 66, 8), (48, 88, 9), (-70, 34, 4)):
    cloud(x, -11.6 + random.uniform(-.6, .8), z, r, 7, fine=True)
for _ in range(34):
    x, z = random.choice((random.uniform(-200, -100), random.uniform(50, 200))), random.uniform(-40, 130)
    cloud(x, -11 + random.uniform(-2, 2), z, random.uniform(9, 17), 7, air=True)
for _ in range(16):
    cloud(random.uniform(40, 200), random.uniform(-9, -4), random.uniform(90, 180), random.uniform(10, 18), 7, air=True)
for x, y, z, r in ((-150, 120, 430, 28), (120, 105, 430, 30), (230, 120, 400, 26), (-250, 140, 430, 28)):
    cloud(x, y, z, r, 7, air=True)
sheet(clouds, [[(x, -13.2, z) for x in np.linspace(-360, 360, 9)] for z in np.linspace(-240, 460, 10)], lambda p: aired(MIST, p.x, p.z).lerp(MIST, .5) * .8, lambda c: V((0, 1, 0)))
def misty(c):
    return lin("6a5fb0").lerp(lin("e6dcf6"), clamp((c.z + c.y + c.x) / 3 * 1.7 - .45))
def in_bowl(i):
    p = clouds.verts[i]
    return -80 < -p[0] < 16 and 12 < -p[1] < 56 and p[2] < 0
DUSK = lin("5d55a0")
clouds.colors = [misty(c).lerp(DUSK, .62) if in_bowl(i) else misty(c) for i, c in zip([i for f in clouds.faces for i in f], clouds.colors)]
done("far")

exec(compile((ROOT_ / "pieces.py").read_text(encoding="utf-8"), str(ROOT_ / "pieces.py"), "exec"))
done("loose pieces")

# ---- the light of the place: violet in the deep, soot towards Ashforge ------------------------------------------------------------------------------------------

SOOT = np.array(lin("8a6a58")) / .22
def grade(m):
    """Cold where the road comes from, sooty where it goes: what is painted changes as one walks."""
    p = np.array([m.verts[i] for f in m.faces for i in f], float)
    c = np.array([tuple(k) for k in m.colors], float)
    x, y, z = -p[:, 0], p[:, 2], -p[:, 1]
    soot = np.clip((x - 4) / 46, 0, 1) * .45 + np.clip((z - 54) / 20, 0, 1) * np.clip((x + 6) / 20, 0, 1) * .35
    low = np.clip((-2 - y) / 12, 0, 1) * (z > 6) * (z < 62)
    grey = c.mean(1, keepdims=True)
    warm = (c * .55 + grey * .45) * np.array([1.18, .96, .76])
    c = c + (warm - c) * soot[:, None] * (1.25 if m in (cliffs, ground) else .8)
    c = c * (1 + low[:, None] * (np.array([.82, .78, 1.12]) - 1))
    # Lamplight on what stands near a lamp, and the network's own shine from below.
    for lx, ly, lz in LAMPS:
        near_ = np.exp(-((x - lx) ** 2 + 1.6 * (y - ly) ** 2 + (z - lz) ** 2) / 11.)[:, None]
        c = c * (1 + near_ * np.array([.42, .2, -.12]))
    shine = np.clip((-3 - y) / 8, 0, 1) * np.exp(-(((x + 28) / 34) ** 2 + ((z - 37) / 17) ** 2) * 1.2)
    c = c * (1 + shine[:, None] * np.array([.2, .08, .55]))
    m.colors = [V(tuple(k)) for k in np.clip(c, 0, 1)]
for m in (ground, hung, cliffs, stones, plants):
    grade(m)

# ---- out ------------------------------------------------------------------------------------------------------------------------------------------------------------

print("[land]", {m.name: m.tris() for m in made}, "total", sum(m.tris() for m in made), "trees", len(trees), "tufts", tufts, "solids", len(PLACES["solids"]))
objects = export(ROOT_ / "FBX", made)
PLACES["lamps"] = LAMPS
(ROOT_ / "FBX" / "places.json").write_text(json.dumps(PLACES, indent=1), encoding="utf-8")
exec(compile((ROOT_ / "views.py").read_text(encoding="utf-8"), str(ROOT_ / "views.py"), "exec"))
done("PASS")
