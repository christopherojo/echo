"""Claude's Greenwood: the settlement road as one sculpted land, modelled toward docs/gameplay/greenwood/01-lift.png.

Blender 4.2, background:  blender -b --factory-startup --python-exit-code 1 -P build.py [-- preview FOLDER]
The shape of the ground is in land.py. Everything here is set into it. From ChatGPT's kit (Art/Blender/Greenwood/Approach,
copied to Assets/Echo/Art/Environments/Greenwood) come single things: the lodges, the wheel, the logs, the stump and the
two plank bridges. No floor is one of its tiles.

Coordinates are the game's: x east, y up, z north, metres. Everything is one white toon material times painted vertex
colour, except the water and the lantern light. Leaves have no ink outline, and their material shows both sides.

Modules, each its own FBX in FBX/, all with the world's origin except the lodge and cedar pieces:
  GD_Land     the ground, from the ridge to the Root Hall and the far hills. Players stand on this same mesh
  GD_Edge     never shown: the outline of the walkable ground, straight up, as collision. A bank, a rock, a rail or the
              gorge is there to be seen wherever it runs
  GD_Water    the stream, its fall, the flume's water and its fall
  GD_Rocks    mossy boulders and beds of rock
  GD_Plants   ferns, bushes, grass, flowers and fallen leaves
  GD_Rails    posts and rails along drops and bridges
  GD_Works    flume, felled trunk over the gorge, log steps, lantern posts, banners, yard goods and the gate
  GD_Hall     the great cedar the Root Hall is in, and the walks round the trees beside it
  GD_Light    the lanterns' panes
  GD_Dapple   leaves high over the road that are never seen: they only break up the sunlight
  GD_LodgeSide, GD_LodgeMoss
              boards, a window and firewood for the bare side the kit's lodge turns to the camera, and moss for its roof;
              origin on the lodge's floor, not turned with it
  GD_Trunk    the kit's cedar without its leaves, origin at its foot: for the forest further off
  GD_Cedar, GD_Ivy
              the great cedars by the road, in the same shape: bark in strips, buttresses, moss, and what climbs up on it
  GD_Crown    the kit's leaves, for both
placement.json says where everything single stands, what is solid, and where the woodcutter goes.
"""
import sys, json
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
import numpy as np
import scenekit
from scenekit import *
import land
from land import RIDGE, LOW, UPPER, GATE_Y, SOUTH_BRIDGE, MILL_BRIDGE, TRUNK, BRIDGES, LODGES, STUMP, WORK, HUNT, lodge_size

KIT = ROOT.parents[3] / "Assets/Echo/Art/Environments/Greenwood"
random.seed(60)
bpy.ops.wm.read_factory_settings(use_empty=True)
scenekit.MOSS, scenekit.MOSS_LIT = lin("6f8038"), lin("a5b244")

class Soft(Module):
    """Ground: round where it is gentle, broken where it is steep."""
    def build(self):
        o = super().build()
        for p in o.data.polygons:
            p.use_smooth = p.normal.z > .8
        return o

painted, leafy, water_mat, light = material("GD_painted", "ffffff"), material("GD_leafy", "ffffff"), material("GD_water", "4e969c"), material("GD_light", "ffd785")
ground = Soft("GD_Land", material("GD_ground", "ffffff"))
rocks, rails, works, hall, side_, trunk, giant = (Module("GD_" + n, painted) for n in ("Rocks", "Rails", "Works", "Hall", "LodgeSide", "Trunk", "Cedar"))
plants, roof, crown, dapple, ivy = (Module("GD_" + n, leafy) for n in ("Plants", "LodgeMoss", "Crown", "Dapple", "Ivy"))
water, panes, shafts, edge_ = Module("GD_Water", water_mat), Module("GD_Light", light), Module("GD_Shafts", material("GD_shaft", "ffedae")), Module("GD_Edge", material("GD_unseen", "ff00ff"))

def smooth(a, b, x):
    t = max(0, min(1, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)
rough = lambda x, z, scale, seed=0: noise.noise(V((x * scale, seed, z * scale)))

# ---- the land, measured ------------------------------------------------------------------------------------------------
L = land.Land()
SKYLINE = np.minimum(land.sight(L.x, L.z, L.inside, L.path), 99)
height = lambda x, z: float(L(L.ground, x, z))
road_in = lambda x, z: float(L(L.inside, x, z))      # with the bridges; positive on the road
off_road = lambda x, z: max(0., -road_in(x, z))
path_y = lambda x, z: float(L(L.path, x, z))
stream = lambda x, z: (float(L(L.edge, x, z)), float(L(L.surface, x, z)))
hides = lambda x, z, top: top > float(L(SKYLINE, x, z)) + .35
def on_bridge(x, z, by=0.):
    return any(r[0] - by <= x <= r[1] + by and r[2] - by <= z <= r[3] + by for r, *_ in BRIDGES)
in_lodge = lambda x, z, m=0.: any(abs(x - a) < lodge_size(t)[0] + m and abs(z - b) < lodge_size(t)[1] + m for a, b, t, _ in LODGES)

# Great cedars by the road, x, z and scale; then more of the forest, further than anyone walks.
CEDARS = {(4.3, 32.4): .92, (-15.6, 28.6): 1., (-16.4, 39): 1., (24.4, 24.6): .95, (23.4, 42.6): .92, (-15.4, 51.6): 1., (22.5, -5): .9, (-23.5, -14): 1., (-20.5, 4.4): .95, (19.8, 9.4): 1.,
          (10.8, 66.5): .9, (-8.2, 66.5): 1.}
HALL = V((3.1, 0, 74.))
FOREST = []
while len(FOREST) < 60:
    x, z = random.uniform(-44, 50), random.uniform(-40, 95)
    if off_road(x, z) > 7.5 and height(x, z) > -.5 and stream(x, z)[0] > 3.4 and not in_lodge(x, z, 3.5) and math.hypot(x - HALL.x, z - HALL.z) > 14 and all(math.hypot(x - a, z - b) > 7.5 for a, b in list(CEDARS) + FOREST):
        FOREST.append((round(x, 1), round(z, 1)))
off_cedar = lambda x, z: min(math.hypot(x - a, z - b) for a, b in list(CEDARS) + FOREST)

FLOW = []
for x, z, half, y in land.curve(land.COURSE, .35):
    FLOW.append((x, z, half, y, FLOW[-1][4] + math.hypot(x - FLOW[-1][0], z - FLOW[-1][1]) if FLOW else 0.))

# ---- ground --------------------------------------------------------------------------------------------------------
SOIL, LITTER, TURF, TURF_LIT, SILT = lin("74553d"), lin("8d6a45"), lin("5c7036"), lin("80943f"), lin("64736c")
TRAIL, WORN, DAMP = lin("a67c52"), lin("c59d6c"), lin("7d5c40")
STONES = [lin(h) for h in ("9b939c", "8b8490", "aaa3a6", "7f7a88", "a39a98")]
def lay_ground():
    def spread(*parts):
        out = []
        for low, high, step in parts:
            out += list(np.arange(low, high - 1e-6, step))
        return np.array(out + [parts[-1][1]])
    xs = spread((-46, -30, 2), (-30, -20, 1), (-20, 22, .4), (22, 30, .8), (30, 52, 2))
    zs = spread((-44, -30, 2), (-30, -28, 1), (-28, 65, .4), (65, 75, 1), (75, 98, 2.3))
    x, z = np.meshgrid(xs, zs)
    loose = np.where(L(L.inside, x, z) < -.7, .3, 0) * np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    rng = np.random.default_rng(60)
    x, z = np.clip(x + rng.uniform(-1, 1, x.shape) * loose, -46, 52), np.clip(z + rng.uniform(-1, 1, x.shape) * loose, -44, 98)
    y, on, shore, surface = L(L.ground, x, z), L(L.inside, x, z), L(L.edge, x, z), L(L.surface, x, z)
    broad, patch, bit = land.rough(x, z, 9, 71, 2), land.rough(x, z, 3.4, 73), land.rough(x, z, .9, 77, 2)
    near = [L(L.ground, np.clip(x + a, -46, 52), np.clip(z + b, -44, 98)) for a, b in ((1.6, 0), (-1.6, 0), (0, 1.6), (0, -1.6), (0, 0))]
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
        return c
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
    ground.add(points, faces, colors)
lay_ground()

# ---- the edge people can't cross -----------------------------------------------------------------------------------------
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
EDGE = [c for c in outline() if len(c) > 12]
for chain in EDGE:
    # One post every half metre is as good as every cut.
    kept = chain[::2] + [chain[-1]]
    for a, b in zip(kept, kept[1:]):
        low = min(path_y(*a), path_y(*b))
        edge_.add([V((p[0], low + h, p[1])) for p in (a, b) for h in (-1.4, 4.4)], [[0, 1, 3, 2], [2, 3, 1, 0]], [WHITE, WHITE])
def outward(x, z):
    d = .3
    gx, gz = road_in(x + d, z) - road_in(x - d, z), road_in(x, z + d) - road_in(x, z - d)
    size = math.hypot(gx, gz) or 1
    return V((-gx / size, 0, -gz / size))

# ---- water --------------------------------------------------------------------------------------------------------
# The wheel is larger than in the kit's list; there, only its rim shows over the road.
WHEEL, WHEEL_SCALE = V((10.2, -.4, 26.8)), 1.35
FALL = V((9.4, 0, 39.4))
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
line = []
for i, (x, z, half, y, length) in enumerate(FLOW):
    a, b = FLOW[max(0, i - 1)], FLOW[min(len(FLOW) - 1, i + 1)]
    d = V((b[0] - a[0], 0, b[1] - a[1])).normalized()
    line.append((V((x, y, z)), V((d.z, 0, -d.x)) * (half + .3), length))
drop = lambda p: smooth(37.6, 38.8, p.z) * (1 - smooth(40.8, 42.2, p.z)) if p.x < 20 else 0
boil = lambda p: max(1 - smooth(1.2, 3.6, math.hypot(p.x - WHEEL.x - 2, p.z - WHEEL.z)), 1 - smooth(1.6, 4.4, math.hypot(p.x - FALL.x, p.z - FALL.z + 2)))
ribbon(line, 10, lambda p, u, _: max(.3, .62 * smooth(.62, 1, abs(u)), .86 * drop(p) - .3 * (abs(u) < .3), .98 * boil(p)), lambda p: .4 + .6 * max(drop(p), boil(p) * .7))

# ---- flume: from above the fall, under the felled trunk, down the gorge's east side and onto the wheel ----------------------------
FLUME = [V((10.9, 1.42, 45.8)), V((12.1, 1.34, 41.6)), V((12.95, 1.24, 37)), V((12.9, 1.15, 33)), V((12.78, 1.08, 30.35)), V((12.62, 1., 28.05))]
HALF = .4
PLANK = [lin(h) for h in ("9a6a45", "8a5c3c", "a87850", "7d5237")]
def girder(module, a, b, wide, deep, tint=None, bevel=.02, ao=.08):
    a, b = V(a), V(b)
    d = (b - a).normalized()
    side = d.cross(V((0, 1, 0)) if abs(d.y) < .9 else V((0, 0, 1))).normalized()
    over = side.cross(d)
    hull(module, [p + side * (sx * wide / 2) + over * (sy * deep / 2) for p in (a, b) for sx in (-1, 1) for sy in (-1, 1)], tint or random.choice(PLANK), bevel=bevel, ao=ao)
sides = []
for i in range(len(FLUME)):
    d = FLUME[min(i + 1, len(FLUME) - 1)] - FLUME[max(i - 1, 0)]
    sides.append(V((d.z, 0, -d.x)).normalized())
for i in range(len(FLUME) - 1):
    a, b, s, t = FLUME[i], FLUME[i + 1], sides[i], sides[i + 1]
    girder(works, a - V((0, .08, 0)), b - V((0, .08, 0)), HALF * 2 + .16, .1)
    for w in (-1, 1):
        girder(works, a + s * (w * (HALF + .05)) + V((0, .14, 0)), b + t * (w * (HALF + .05)) + V((0, .14, 0)), .1, .44)
    n = max(1, round((b - a).length / 1.9))
    for k in range(n):
        p, q = a.lerp(b, (k + .5) / n), s.lerp(t, (k + .5) / n)
        yaw = degrees(math.atan2(q.x, q.z)) - 90
        for w in (-1, 1):
            box(works, p + q * (w * (HALF + .13)) + V((0, .1, 0)), (.1, .62, .14), yaw, tint=random.choice(PLANK) * .8)
        box(works, p - V((0, .18, 0)), (HALF * 2 + .5, .14, .16), yaw, tint=PLANK[3])
        if k % 2 == 0:
            foot = V((p.x, height(p.x, p.z) - .4, p.z))
            for w in (-1, 1):
                pole(works, p + q * (w * (HALF + .02)) - V((0, .2, 0)), foot + q * (w * (HALF + .3)), .1, tint=TIMBER[1])
line, length = [], 0
for i in range(len(FLUME) - 1):
    n = max(2, round((FLUME[i + 1] - FLUME[i]).length / .5))
    for k in range(n + (i == len(FLUME) - 2)):
        p = FLUME[i].lerp(FLUME[i + 1], k / n) + V((0, .16, 0))
        if line:
            length += (p - line[-1][0]).length
        line.append((p, sides[i].lerp(sides[i + 1], k / n) * -HALF, length))
ribbon(line, 4, lambda p, u, _: .5 + .3 * abs(u), lambda p: 1)
# The fall: over the lip, down the wheel's right shoulder, into the stream.
lip, out = line[-1][0], FLUME[-1] - FLUME[-2]
out = V((out.x, 0, out.z)).normalized()
fall, length = [], 0
for k in range(17):
    t = k / 16
    p = lip + out * (.95 * min(1, t * 2.2) ** .6) + V((.28 * t, -(lip.y + 3.05) * t ** 1.55, 0))
    if fall:
        length += (p - fall[-1][0]).length
    fall.append((p, line[-1][1] * (1 + .5 * t), length))
ribbon(fall, 6, lambda p, u, l: .55 + .28 * abs(u) + .3 * smooth(1.5, 3.8, l), lambda p: 1)
for _ in range(46):
    # Spray where it lands and where the wheel dips in.
    a, r = random.uniform(0, 2 * pi), random.uniform(0, 1) ** .7
    if random.random() < .62:
        at = V((WHEEL.x + 2.6 + cos(a) * r * 1.1, -3. + random.uniform(-.05, .28) * (1 - r), WHEEL.z - .05 + sin(a) * r * 1.2))
    else:
        at = V((WHEEL.x + random.uniform(-1.7, 1.6), -3. + random.uniform(-.05, .1), WHEEL.z + random.choice((-1.15, 1.05)) + random.uniform(-.25, .25)))
    lump(rocks, at, random.uniform(.1, .26), FOAM, squash=.7, n=6, bevel=0, ao=.1, jitter=.03)
for _ in range(60):
    # And where the stream comes down.
    a, r = random.uniform(0, 2 * pi), random.uniform(0, 1) ** .6
    lump(rocks, (FALL.x + cos(a) * r * 2.4, -2.45 + random.uniform(-.05, .4) * (1 - r), 38.1 + sin(a) * r * 1.3), random.uniform(.12, .34), FOAM, squash=.7, n=6, bevel=0, ao=.1, jitter=.03)

for z in (WHEEL.z - 1.7, WHEEL.z + 1.7):
    # What carries its axle.
    for w in (-1, 1):
        girder(works, (WHEEL.x + w * 1.15, -4., z), (WHEEL.x + w * .12, WHEEL.y + .12, z), .24, .26, TIMBER[2], bevel=.03)
    box(works, (WHEEL.x, WHEEL.y + .06, z), (.95, .5, .34), tint=PLANK[1], bevel=.04)
    girder(works, (WHEEL.x - .85, -2.4, z), (WHEEL.x + .85, -2.4, z), .16, .2, TIMBER[1])
    tube(works, (WHEEL.x, WHEEL.y, z - .22), (WHEEL.x, WHEEL.y, z + .22), .2, .2, BRASS, n=10, bevel=.02, ao=0)

# ---- rails: along the drops beside the courts and bridges ----------------------------------------------------------------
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
for r, along, first, second in BRIDGES:
    n = 5
    for w in (-1, 1):
        spots = []
        for k in range(n):
            t = k / (n - 1)
            y = first + (second - first) * t
            spots.append(V((r[0] + .1 + (r[1] - r[0] - .2) * t, y, (r[2] if w < 0 else r[3]) - w * .06)) if along == "x" else V(((r[0] if w < 0 else r[1]) - w * .06, y, r[2] + .1 + (r[3] - r[2] - .2) * t)))
        fence(spots)

taken = []
def drop_at(x, z, o):
    """How far down it goes beyond the edge here."""
    return path_y(x, z) - min(height(x + o.x * by, z + o.z * by) for by in (1.4, 2., 2.6))
def fenced(x, z):
    """Rails where people live and work: round both courts, at the lookouts and the heads of the bridges. Elsewhere rocks."""
    courts = max(float(land.in_polygon(np.array([x]), np.array([z]), c)[0]) for c in (land.LOG_COURT, land.STUMP_COURT))
    return courts > -.6 or on_bridge(x, z, 2.2) or math.hypot(x + 7.6, z + 8.2) < 5 or math.hypot(x - 15.4, z - 40.2) < 4.2 or math.hypot(x - 16.6, z - 20.2) < 4.2
EDGE_ROCKS = []
for chain in EDGE:
    run, since = [], 0.
    def close():
        global run
        if len(run) > 1:
            fence(run)
        run = []
    for (ax, az), (bx, bz) in zip(chain, chain[1:]):
        since += math.hypot(bx - ax, bz - az)
        if on_bridge(bx, bz, .35):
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
                EDGE_ROCKS.append((bx, bz, o, down, down < .6 and rise < 1.6))
    close()

# ---- lanterns, banners, gate -----------------------------------------------------------------------------------------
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
for x, z, toward in ((-11.6, -14.6, (1, .5)), (-4.4, -4.6, (-.4, -1)), (2.6, 8.9, (-1, .2)), (-2.5, 17.5, (1, .3)), (6.2, 17.7, (-1, .5)), (-1., 28.6, (-1, -.4)), (19.9, 21.3, (-1, -.2)), (17.6, 42.3, (-1, -.3)), (4.9, 45.6, (-1, -.3)), (.9, 38., (-1, .3)), (-2.6, 50.4, (1, .2)), (5.6, 58.6, (-1, .2))):
    for _ in range(12):
        # Beside the road, not in it.
        if road_in(x, z) < -.12:
            break
        o = outward(x, z)
        x, z = x + o.x * .15, z + o.z * .15
    lamp_post(x, height(x, z) + .05, z, toward)
# On the south faces of the cedars by the road; their bark is up to 2.45 m from the middle.
for (x, z), up, tall in (((4.3, 32.4), 3.2, 1.9), ((23.4, 42.6), 7.6, 1.9), ((-15.6, 28.6), 6.4, 1.8), ((10.8, 66.5), 7.4, 1.9), ((-8.2, 66.5), 8.2, 1.9)):
    banner((x, up, z - 2.36 * CEDARS[x, z]), (0, -1), .95, tall)
GATE = 39.35
GATE_Z = 62.6
kept, works = works, Moved(works, (3.05, GATE_Y - 2, GATE_Z - GATE))
kept_panes, panes = panes, Moved(panes, (3.05, GATE_Y - 2, GATE_Z - GATE))
for x in (-2.02, 2.02):
    box(works, (x, 3.6, GATE), (.42, 3.9, .42), tint=RAIL_WOOD[1], bevel=.035)
    for y in (2.35, 4.55):
        box(works, (x, y, GATE), (.5, .16, .5), tint=BRASS)
    tube(works, (x, 5.5, GATE), (x, 5.75, GATE), .3, .1, BRASS, n=8, bevel=.02, ao=0)
box(works, (0, 5.2, GATE), (4.9, .42, .5), tint=RAIL_WOOD[0], bevel=.035)
box(works, (0, 5.55, GATE), (3.9, .2, .62), tint=PLANK[0], bevel=.03)
for k in range(8):
    box(works, (-1.6 + k * .457, 3.45, GATE + .05), (.44, 2.95, .14), tint=random.choice(PLANK) * (1 if k % 2 else .88))
for y in (2.5, 4.4):
    box(works, (0, y, GATE - .06), (3.7, .24, .1), tint=RAIL_WOOD[1])
box(works, (0, 3.45, GATE - .12), (4.3, .3, .2), tint=lin("5f3d2c"), bevel=.03)
for side in (-1, 1):
    box(works, (side * 1.15, 3.45, GATE - .2), (.2, .5, .12), tint=BRASS)
    banner((side * 1.05, 4.95, GATE - .27), (0, -1), .6, 1.1)
    lantern((side * 2.02, 4.4, GATE - .45))
    box(works, (side * 2.02, 4.45, GATE - .33), (.08, .08, .4), tint=IRON)
works, panes = kept, kept_panes

# ---- rocks -------------------------------------------------------------------------------------------------------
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
    if not clear(x, z, r) or in_lodge(x, z, r * .6) or road_in(x, z) > -r * by or on_bridge(x, z, .3):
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
for x, z, o, down, bare in EDGE_ROCKS:
    # What stops you is there to be seen: rocks on the brink, and at the foot of the banks. Where the land hardly rises, they close up.
    r = random.uniform(.42, .74) if down > .6 or bare else random.uniform(.25, .5)
    if down > .6 or bare or random.random() < .4:
        boulder(x + o.x * (r * .85 + .05), z + o.z * (r * .85 + .05), r, tall=random.uniform(.8, 1.1), by=.6)
for s in range(0, len(FLOW) - 1, 2):
    # Along both banks, and some standing in the water.
    x, z, half, y, _ = FLOW[s]
    if not (-34 < x < 32 and z < 88):
        continue
    d = V((FLOW[s + 1][0] - x, 0, FLOW[s + 1][1] - z)).normalized()
    side = V((-d.z, 0, d.x))
    for w in (-1, 1):
        for _ in range(2):
            q = V((x, 0, z)) + side * w * (half + random.uniform(-.6, 1.3)) + d * random.uniform(-.8, .8)
            if math.hypot(q.x - WHEEL.x, q.z - WHEEL.z) > 3.4 and (abs(q.z - FALL.z) > 2.2 or abs(q.x - FALL.x) > 2.3):
                boulder(q.x, q.z, random.choice((.45, .6, .8, 1.05, 1.3)))
    if random.random() < .3:
        q, r = V((x, 0, z)) + side * random.uniform(-.6, .6) * half, random.uniform(.45, .85)
        if math.hypot(q.x - WHEEL.x - .8, q.z - WHEEL.z) > 3.9 and clear(q.x, q.z, r) and not on_bridge(q.x, q.z, .5) and not 36 < q.z < 43:
            taken.append((q.x, q.z, r))
            lump(rocks, (q.x, y + r * .12, q.z), r, random.choice(STONES), squash=.8, n=12, bevel=.05, ao=.4, moss=.5)
            if random.random() < .5:
                cushion((q.x, y + r * .72, q.z), r * .6)
            # Foam piles up against it and trails off past it on either side, unevenly.
            up = math.atan2(-d.z, -d.x)
            for w in (-1, 1):
                far = random.uniform(1.5, 2.5)
                wake = []
                for k in range(9):
                    a, thick = up + w * far * k / 8, r * .15 * (1 - (k / 8) ** 2) * random.uniform(.75, 1.25) + .004
                    way = V((cos(a), 0, sin(a)))
                    wake.append((V((q.x, y + .03, q.z)) + way * r * (1.0 + .22 * k / 8), way * thick * w, k * r * .3))
                ribbon(wake, 2, lambda p, u, _: .95, lambda p: .15)
for z_ in np.arange(28, 37, .75):
    # The face under the stump court, and the fall's two shoulders.
    for x_ in np.arange(-9.5, 7.6, .8):
        x, z = x_ + random.uniform(-.4, .4), z_ + random.uniform(-.35, .35)
        steep = height(x, z + .5) - height(x, z - .5)
        if steep > .55 and random.random() < .5:
            boulder(x, z, random.uniform(.5, 1.05), sunk=.28)
def beds():
    """The gorge and the terrace are rock: long slabs lying on each other wherever the land is steep and in the picture."""
    for x0 in np.arange(-30, 27, 1.05):
        for z0 in np.arange(2, 62, .62):
            x, z = x0 + random.uniform(-.4, .4), z0 + random.uniform(-.25, .25)
            edge, surface = stream(x, z)
            gx, gz = (height(x + .4, z) - height(x - .4, z)) / .8, (height(x, z + .4) - height(x, z - .4)) / .8
            steep = math.hypot(gx, gz)
            if steep < 1.05 or edge < .1 or road_in(x, z) > -.55 or on_bridge(x, z, .1) or in_lodge(x, z, .2) or gz < -.35 * steep or random.random() < .12:
                continue
            wide, tall, deep = random.uniform(.9, 1.9), random.uniform(.45, .85), random.uniform(.7, 1.1)
            y = height(x, z)
            if hides(x, z, y + tall * .5):
                continue
            stone(rocks, (x, y - tall * .12, z), (wide, tall, deep), degrees(math.atan2(gx, gz)) + random.uniform(-10, 10), rough=.12, chips=random.choice((1, 2, 3)), tint=random.choice(STONES) * random.uniform(.86, 1.06),
                  moss=.62, bevel=.05, ao=.34, pitch=random.uniform(-7, 5), roll=random.uniform(-7, 7))
beds()
for w in (-1, 1):
    for z, y, r in ((40.9, 1.1, 1.), (40.1, .3, 1.15), (39.3, -.8, 1.2), (38.7, -2., 1.3)):
        lump(rocks, (FALL.x + w * (2.35 + random.uniform(0, .3)), y, z), r, random.choice(STONES), squash=.9, n=13, bevel=.05, ao=.4, moss=.6)
        taken.append((FALL.x + w * 2.5, z, r * .8))
for _ in range(900):
    x, z = random.uniform(-34, 40), random.uniform(-32, 84)
    d = off_road(x, z)
    if d > .7 and off_cedar(x, z) > 2.6 and stream(x, z)[0] > .3 and random.random() < .5 - d * .014:
        boulder(x, z, random.uniform(.25, .7) * (1 + smooth(6, 16, d) * 1.3))

# ---- plants -------------------------------------------------------------------------------------------------------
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
    return road_in(x, z) < -r * .55 and stream(x, z)[0] > .35 and off_cedar(x, z) > 2.3 and not in_lodge(x, z, .1) and not on_bridge(x, z, .3) and not hides(x, z, height(x, z) + tall)
def spot(nearest, furthest):
    while True:
        x, z = random.uniform(-32, 36), random.uniform(-34, 80)
        if nearest <= off_road(x, z) <= furthest:
            return x, z
for count, far, size, grow in ((520, (.3, 5), (.45, .95), "fern"), (300, (.5, 7), (.4, .95), "bush"), (150, (.3, 4), (.4, .62), "lilac"), (1500, (.05, 7), (.2, .48), "tuft"),
                               (220, (5, 15), (.7, 1.3), "fern"), (190, (6, 18), (.8, 1.7), "bush")):
    for _ in range(count):
        x, z = spot(*far)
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
for x, z, o, down, bare in EDGE_ROCKS:
    # A hedge behind the stones, thick where the land hardly rises.
    for out in (.95, 1.75) if bare else (1.5,) if down < .6 and random.random() < .5 else ():
        s, w = random.uniform(.5, .8) * (.8 if out < 1 else 1.15), random.uniform(-.35, .35)
        q = (x + o.x * out - o.z * w, z + o.z * out + o.x * w)
        while s > .28 and not green(*q, .3, s * .85):
            s *= .8
        if s > .28:
            at = V((q[0], height(*q) - .05, q[1]))
            fern(at, s * 1.15, 9) if random.random() < .3 else bush(at, s, SNOW if random.random() < .35 else None)
for _ in range(420):
    # Low grass where few feet go: the edge of the road frays.
    x, z = spot(0, 0)
    if road_in(x, z) < .75 and rough(x, z, .8, 4) > -.1 and not on_bridge(x, z, .5):
        tuft(plants, V((x, height(x, z) - .02, z)), random.uniform(.1, .22), random.randint(4, 7), tints=(FERN[3], FERN[2]))
FALLEN = [lin(h) for h in ("c98d3f", "a9662f", "d9b04c", "8f9a45", "b5793c")]
for _ in range(2600):
    # Fallen leaves, thicker along the edges.
    x, z = spot(0, .8)
    if on_bridge(x, z) or random.random() < .45 * smooth(.4, 2.2, road_in(x, z)):
        continue
    a = random.uniform(0, 2 * pi)
    leaf(plants, V((x, height(x, z) + .025, z)), V((cos(a), random.uniform(-.1, .2), sin(a))), V((-sin(a), random.uniform(-.1, .2), cos(a))), random.uniform(.05, .11), .55, random.choice(FALLEN) * random.uniform(.85, 1.1))
for x, z, r in list(taken):
    # Something growing at the foot of the rocks by the road.
    if off_road(x, z) < 6 and r > .4 and random.random() < .8:
        a = random.uniform(0, 2 * pi)
        q = (x + cos(a) * r * 1.05, z + sin(a) * r * 1.05)
        s = random.uniform(.4, .75)
        if green(*q, .2, s * .7):
            (fern if random.random() < .6 else bush)(V((q[0], height(*q) - .05, q[1])), s)
for x, z in CEDARS:
    for _ in range(9):
        a, r = random.uniform(0, 2 * pi), random.uniform(2.75, 3.5)
        q, s = (x + cos(a) * r, z + sin(a) * r), random.uniform(.6, 1.05)
        if green(*q, .5, s * .8):
            fern(V((q[0], height(*q) - .05, q[1])), s)
for p in posts:
    # Ivy over the foot of the rails, here and there.
    if random.random() < .42:
        for _ in range(26):
            q = p + V((random.gauss(0, .22), random.uniform(-.55, .45) - abs(random.gauss(0, .1)), random.gauss(0, .22)))
            leaf(plants, q, V((1, 0, 0)), V((0, .8, -.6)), random.uniform(.05, .1), .6, random.choice(BUSH) * random.uniform(.8, 1.1))

# ---- the lodge's bare side and its roof --------------------------------------------------------------------------------------
# The kit's lodge, turned to face east: its wall toward the camera is one flat plank 4 m wide, 3 m south of its middle.
FACE = -3.04
for k in range(8):
    y = .2 + k * .385
    box(side_, (random.uniform(-.02, .02), y, FACE), (4.02, .36, .09), tint=random.choice(PLANK) * random.uniform(.74, .98), roll=random.uniform(-.4, .4), bevel=.018)
for x in (-2.0, -.95, .95, 2.0):
    box(side_, (x, 1.45, FACE - .06), (.2 if abs(x) > 1 else .15, 3.0, .16), tint=TIMBER[3] * .9, bevel=.02)
for y in (.08, 2.92):
    box(side_, (0, y, FACE - .07), (4.3, .2, .22), tint=TIMBER[3] * .85, bevel=.025)
box(side_, (0, 1.72, FACE - .07), (1.34, 1.16, .1), tint=lin("ffd07a"), bevel=.01, ao=.1)
for x in (-.68, 0, .68):
    box(side_, (x, 1.72, FACE - .13), (.1, 1.28, .1), tint=TIMBER[1])
for y in (1.12, 1.72, 2.32):
    box(side_, (0, y, FACE - .13), (1.5, .1, .11), tint=TIMBER[1])
box(side_, (0, 1.04, FACE - .24), (1.7, .1, .3), tint=PLANK[0])
for k in range(16):
    # A window box.
    leaf(roof, V((random.uniform(-.75, .75), 1.12 + random.uniform(0, .2), FACE - .28 + random.uniform(-.1, .08))), V((1, 0, 0)), V((0, .8, -.6)), .1, .6, random.choice(BUSH) * random.uniform(.85, 1.1))
for k in range(9):
    flower(roof, (random.uniform(-.7, .7), 1.24 + random.uniform(0, .14), FACE - .34), .07, up=V((0, .4, -1)), tint=random.choice((SNOW, LILAC[1])))
for row in range(4):
    for k in range(7 - row):
        # Firewood against the wall.
        x, y = -1.72 + (k + row * .5) * .27, -.62 + row * .235
        tube(side_, (x, y, FACE - .72), (x + random.uniform(-.02, .02), y, FACE - .12), .13, .13, BARK[0], n=7, bevel=.012, ao=0)
        tube(side_, (x, y, FACE - .735), (x, y, FACE - .715), .105, .105, lin("dfb583") * random.uniform(.88, 1.05), n=7, bevel=0, ao=0)
def on_roof(d):
    """The roof d metres south of its ridge."""
    return 5.5 - abs(d) * .67
for _ in range(24):
    x, d, wide = random.uniform(-2.3, 2.3), -3.5 * random.random() ** .6, random.uniform(.22, .55)
    for k in range(int(70 * wide)):
        q, e = x + random.gauss(0, wide * .55), min(.2, d + random.gauss(0, wide * .4))
        if abs(q) < 2.55 and e > -3.75:
            leaf(roof, V((q, on_roof(e) + random.uniform(.0, .12), e)), V((1, 0, 0)), V((0, .6, .8)), random.uniform(.08, .15), .65, random.choice(CUSHION) * random.uniform(.82, 1.16))
for _ in range(90):
    # Spilling over the eaves.
    q = random.uniform(-2.4, 2.4)
    if noise.noise(V((q * 1.3, 3, 1))) > -.05:
        leaf(roof, V((q, on_roof(3.62) + random.uniform(-.38, .1), -3.66 + random.uniform(-.08, .04))), V((1, 0, 0)), V((0, 1, -.2)), random.uniform(.07, .13), .55, random.choice(CUSHION) * random.uniform(.82, 1.12))

# ---- log steps: where the road is steep, half-logs hold the earth ---------------------------------------------------------------
for line in land.LINES:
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

# ---- set into the road by many feet: flat stones, and the cedars' roots ----------------------------------------------------------
for _ in range(330):
    x, z = spot(0, 0)
    if road_in(x, z) < .15 or on_bridge(x, z, .4) or rough(x, z, .22, 31) < .06 or math.hypot(x - STUMP[0], z - STUMP[1]) < 2.2:
        continue
    r = random.uniform(.16, .42)
    n, spin, y = random.randint(5, 7), random.uniform(0, 2 * pi), height(x, z)
    rim = [V((cos(spin + 2 * pi * k / n) * r * random.uniform(.8, 1.1), 0, sin(spin + 2 * pi * k / n) * r * random.uniform(.7, .95))) for k in range(n)]
    points = [V((x + q.x * s, height(x + q.x * s, z + q.z * s) + h, z + q.z * s)) for s, h in ((1, -.12), (.86, .03)) for q in rim]
    hull(rocks, points, random.choice(STONES).lerp(WORN, .35) * random.uniform(.85, 1.02), bevel=.015, ao=.1, moss=.15)
for (cx, cz), bearing, long in (((4.3, 32.4), 205, 4.6), ((4.3, 32.4), 232, 5.4), ((4.3, 32.4), 128, 5.), ((24.4, 24.6), 172, 5.6), ((24.4, 24.6), 200, 5.), ((23.4, 42.6), 188, 6.), ((-15.6, 28.6), 330, 5.), ((-8.2, 66.5), 318, 7.), ((10.8, 66.5), 222, 6.4)):
    a, path = radians(bearing), []
    for k in range(9):
        a += random.uniform(-.2, .2)
        r = 1.9 + long * k / 8
        q = (cx + cos(a) * r, cz + sin(a) * r)
        # Never high enough to trip over.
        path.append((q[0], height(*q) + (.0 if road_in(*q) > -.4 else .1) - (.25 if k == 8 else 0), q[1]))
    tendril(works, path, .3, .05, BARK_RED["wood"], n=8, moss=.45, flat=.55)

# A cedar lies across the trail where the road begins: nobody goes back that way.
path = []
for k in range(8):
    x, z = -21.6 + 11.4 * k / 7, -24.9 + .25 * sin(k * 1.3) + .1 * k
    path.append((x, height(x, z) + .22, z))
tendril(works, path, .62, .5, BARK_RED["wood"], n=36, moss=.5)
for k in range(9):
    x, z = random.uniform(-20.5, -11), -24.4 + random.uniform(.25, .5)
    fern(V((x, height(x, z) - .03, z)), random.uniform(.35, .55), 8)

# ---- the felled cedar over the gorge --------------------------------------------------------------------------------------
HEART = [lin(h) for h in ("c08a58", "b57d4d", "cb9762")]
def felled():
    """Rough bark round, planed flat on top where people walk."""
    x0, x1, z0, z1 = TRUNK
    middle, half, deep, n = (z0 + z1) / 2, (z1 - z0) / 2, 2.1, 26
    points, faces, colors = [], [], []
    ends = 14
    for s in range(ends + 1):
        t = s / ends
        x = x0 - 1.3 + (x1 - x0 + 2.6) * t
        y = float(land.bridge_floor(np.array(x), np.array(middle), BRIDGES[2]))
        for k in range(n + 1):
            # From the south rim of the planed top, down round the belly to the north rim.
            a = pi * k / n
            r = 1 + .07 * noise.noise(V((x * .5, k * .9, 2))) + .05 * sin(k * 2.6)
            points.append(V((x, y - .02 - sin(a) * deep * r, middle - cos(a) * (half + .22 * sin(a)) * (r if 0 < k < n else 1))))
    for s in range(ends):
        for k in range(n):
            a, b, c, d = (s * (n + 1) + k, s * (n + 1) + k + 1, (s + 1) * (n + 1) + k + 1, (s + 1) * (n + 1) + k)
            tint = BARK_RED["bark"].lerp(BARK_RED["oak"], .5 + .5 * sin(k * 2.6)) * random.uniform(.88, 1.06)
            low = points[a].y < UPPER - 1.3
            tint = tint.lerp(scenekit.MOSS, .5 * max(0, noise.noise(points[a] * .8) + .2) * (0 if low else 1))
            faces.append([a, d, c, b])
            colors.append(tint)
    for s, turn in ((0, 1), (ends, -1)):
        ring = [s * (n + 1) + k for k in range(n + 1)]
        faces.append(ring[::turn])
        colors.append(HEART[0] * .8)
    works.add(points, faces, colors)
    for lane in range(5):
        # The adze left long shallow planes.
        z_a, z_b = z0 + (z1 - z0) * lane / 5 + .015, z0 + (z1 - z0) * (lane + 1) / 5 - .015
        for s in range(6):
            a, b = x0 - 1.25 + (x1 - x0 + 2.5) * s / 6, x0 - 1.25 + (x1 - x0 + 2.5) * (s + 1) / 6
            ya, yb = (float(land.bridge_floor(np.array(q), np.array(middle), BRIDGES[2])) + random.uniform(-.006, .012) for q in (a, b))
            works.add([V((a, ya, z_a)), V((a, ya, z_b)), V((b, yb, z_b)), V((b, yb, z_a))], [[0, 1, 2, 3]], [HEART[(lane + s) % 3] * random.uniform(.9, 1.04)])
felled()

# ---- in the log court ------------------------------------------------------------------------------------------------------
SOLIDS, LOGWOOD = [], lin("6f4a36")
def block(x, y, z, w, h, d, yaw=0.):
    SOLIDS.append(dict(x=round(x, 3), y=round(y, 3), z=round(z, 3), w=w, h=h, d=d, yaw=yaw))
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
def sawhorse(x, z, yaw):
    """A trestle with a log on it, half sawn through."""
    y = path_y(x, z)
    put = frame((x, y, z), yaw)
    for e in (-.65, .65):
        for w in (-1, 1):
            girder(works, put((e, 0, w * .42)), put((e, .95, -w * .16)), .1, .1, PLANK[3])
    tube(works, put((-1.15, .92, 0)), put((1.15, .92, 0)), .23, .21, LOGWOOD, n=9, bevel=.02, ao=.1)
    for e in (-1, 1):
        tube(works, put((e * 1.15, .92, 0)), put((e * 1.165, .92, 0)), .19, .19, HEART[2], n=9, bevel=0, ao=0)
    for _ in range(90):
        q = put((random.gauss(.2, .4), 0, random.gauss(0, .35)))
        a = random.uniform(0, 2 * pi)
        leaf(works, V((q.x, height(q.x, q.z) + .02, q.z)), V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a))), random.uniform(.03, .07), .5, random.choice((lin("ecc896"), lin("d9ab74"))))
    block(x, y + .6, z, 2.3, 1.2, .8, yaw)
def barrel(x, z, r=.34, tall=.86):
    y = path_y(x, z)
    tube(works, (x, y, z), (x, y + tall / 2, z), r * .86, r, PLANK[0], n=10, bevel=.015, ao=.1)
    tube(works, (x, y + tall / 2, z), (x, y + tall, z), r, r * .86, PLANK[0], n=10, bevel=.015, ao=0)
    for h in (.16, .7):
        tube(works, (x, y + tall * h - .03, z), (x, y + tall * h + .03, z), r * 1.02, r * 1.02, BRASS, n=10, bevel=.006, ao=0)
LOGS = (-6.6, 26.1)
block(LOGS[0], LOW + 1, LOGS[1], 2.2, 2., 2.9)
sawhorse(3.4, 25.2, 24)
for x, z, s, yaw, y in ((-8.1, 18.9, .8, 12, None), (-7.3, 18.5, .62, -20, None), (-8., 18.95, .55, 40, .8), (17.9, 17.9, .8, 8, None), (18.7, 18.6, .6, 30, None)):
    crate(x, z, s, yaw, y)
block(-7.8, LOW + .7, 18.75, 1.5, 1.4, .9, 8)
block(18.2, .5, 18.1, 1.5, 1., .9, 30)
for x, z in ((-8.5, 24.4), (-8.3, 23.6), (5.9, 19.1), (3.6, 47.3), (4.2, 46.6)):
    barrel(x, z)
    block(x, path_y(x, z) + .43, z, .6, .86, .6)
for x, z, yaw in ((-6.6, 47.7, 24), (-6.2, 40.9, -30)):
    # Rounds he has cut, stacked at the edge of his court.
    y = path_y(x, z)
    put = frame((x, y, z), yaw)
    for row in range(3):
        for k in range(4 - row):
            a = put((0, .2 + row * .34, (k - (3 - row) / 2) * .41))
            u = put((1, 0, 0)) - put((0, 0, 0))
            tube(works, a - u * .5, a + u * .5, .2, .2, LOGWOOD, n=8, bevel=.015, ao=.05)
            for e in (-1, 1):
                tube(works, a + u * e * .5, a + u * e * .512, .165, .165, HEART[2] * random.uniform(.9, 1.05), n=8, bevel=0, ao=0)
    block(x, y + .5, z, 1.1, 1., 1.7, yaw)

# ---- what the woodcutter leaves -----------------------------------------------------------------------------------------
# He has worked here for a long time: chips lie all round his stump, thickest where he stands.
for _ in range(1100):
    if random.random() < .55:
        x, z = random.gauss(WORK[0], .95), random.gauss(WORK[1], .85)
    else:
        a, r = random.uniform(0, 2 * pi), random.uniform(1.7, 3.6)
        x, z = STUMP[0] + cos(a) * r, STUMP[1] + sin(a) * r
    if road_in(x, z) < .2 or math.hypot(x - STUMP[0], z - STUMP[1]) < 1.72:
        continue
    turn, wide, long = random.uniform(0, 2 * pi), random.uniform(.02, .05), random.uniform(.05, .13)
    u, w = V((cos(turn), 0, sin(turn))), V((-sin(turn), 0, cos(turn)))
    c = V((x, height(x, z) + .03, z))
    chip = random.choice((lin("ecc896"), lin("f3d9ac"), lin("d9ab74"), lin("c08a58")))
    works.add([c - u * long - w * wide, c - u * long * .8 + w * wide, c + u * long + w * wide * .8 + V((0, random.uniform(0, .03), 0)), c + u * long * .9 - w * wide], [[0, 1, 2, 3]], [chip])

# ---- the Root Hall: the greatest cedar of all, seen from the ridge and again from the stump court -------------------------------------
def girth(a, y):
    up = max(0, y - 3.4)
    toes = max(0, cos(4.5 * a + .35)) ** 1.5 * 3.4 * math.exp(-up / 2.6)
    return 7.6 + 1.5 * math.exp(-up / 3.5) + toes + .5 * noise.noise(V((cos(a) * 1.4, y * .05, sin(a) * 1.4))) + .3 * sin(a * 26 + 2 * noise.noise(V((cos(a) * 3, y * .12, sin(a) * 3))))
def great_cedar():
    n, levels, points, faces, colors = 120, [1.5, 2.6, 3.4, 4.2, 5, 6, 7.2, 8.6, 10.5, 13, 17, 22, 30], [], [], []
    for y in levels:
        for k in range(n):
            a = 2 * pi * k / n
            r = girth(a, y)
            points.append(V((HALL.x + cos(a) * r, y, HALL.z + sin(a) * r)))
    for s in range(len(levels) - 1):
        for k in range(n):
            a, b = s * n + k, s * n + (k + 1) % n
            groove = .5 + .5 * sin(2 * pi * k / n * 26)
            tint = BARK_RED["bark"].lerp(BARK_RED["oak"], groove) * random.uniform(.9, 1.08)
            moss = max(0, min(.8, (7 - levels[s]) * .16 + noise.noise(points[a] * .4)))
            faces.append([a, a + n, b + n, b])
            colors.append(tint.lerp(scenekit.MOSS_LIT, moss * (.4 + .6 * groove)))
    hall.add(points, faces, colors)
great_cedar()
def root(path, r0, r1):
    """A root as thick as a house, over the ground and into it."""
    tendril(hall, path, r0, r1, BARK_RED["wood"], n=40, moss=.42)
root([(-1.6, 6.2, 66), (-2.4, 5.6, 63.4), (-2.7, 4.5, 60.6), (-3.6, 3.5, 57.6), (-5.2, 2.4, 55), (-6.4, 1.4, 53.4)], 1.45, .3)
root([(7.8, 6.2, 66), (8., 5.4, 63), (7.6, 4.3, 60.2), (7.9, 3.3, 57.4), (8.8, 1.6, 55.6), (9.8, .4, 54.8)], 1.4, .3)
root([(-4, 5, 67), (-7, 4.6, 63.4), (-10.6, 4.2, 61.6), (-14, 3.2, 61.4), (-16, 2.2, 61.6)], 1.2, .3)
root([(.2, 9.4, 65.6), (1.2, 8.9, 64), (3.2, 8.6, 63.4), (5.2, 8.9, 64), (6.4, 9.6, 65.6)], .75, .75)
for x, y, tall in ((-.6, 10.4, 1.5), (6.9, 10.6, 1.5), (3.1, 11.2, 1.8)):
    # Lit windows in the bark, over the gate.
    a = math.atan2(-9, x - HALL.x)
    r = girth(a, y) + .02
    at = V((HALL.x + cos(a) * r, y, HALL.z + sin(a) * r))
    yaw = degrees(math.atan2(cos(a), sin(a)))
    box(panes, at, (.8, tall, .3), yaw, tint=GLASS, bevel=0, ao=0, jitter=0)
    for w in (-1, 1):
        box(hall, frame(at, yaw)((w * .46, 0, .05)), (.14, tall + .3, .5), yaw, tint=PLANK[0])
    for h in (-1, 1):
        box(hall, frame(at, yaw)((0, h * (tall / 2 + .08), .05)), (1.2, .16, .55), yaw, tint=PLANK[2])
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
platform(-8.2, 8.3, 66.5, 4.1)
platform(10.8, 7.4, 66.5, 3.8)
hanging((-4.3, 8.45, 66.8), (-2.6, 8.8, 68), .1)
hanging((14.4, 7.55, 66.2), (24, 8.4, 60), 1.)
hanging((-12.2, 8.45, 66), (-24, 9.4, 58), 1.2)

# ---- broken light ---------------------------------------------------------------------------------------------------
for _ in range(3000):
    # Twigs full of leaves: their shadows fray at the edge and let specks of sun through.
    x, z, y = random.uniform(-26, 36), random.uniform(-44, 62), random.uniform(15, 17)
    if rough(x, z, .13, 11) > .16:
        continue   # a clearing
    spread, twig = random.uniform(.35, .95), random.uniform(0, 2 * pi)
    for _ in range(random.randint(6, 12)):
        a, r = random.uniform(0, 2 * pi), spread * random.random() ** .6
        c = V((x + cos(twig) * cos(a) * r * 1.5 - sin(twig) * sin(a) * r * .8, y + random.uniform(-.1, .1), z + sin(twig) * cos(a) * r * 1.5 + cos(twig) * sin(a) * r * .8))
        turn, long = random.uniform(0, 2 * pi), random.uniform(.16, .36)
        u, w = V((cos(turn), 0, sin(turn))) * long, V((-sin(turn), 0, cos(turn))) * long * random.uniform(.45, .65)
        points = [c - u, c - u * .3 + w, c + u * .45 + w * .8, c + u, c + u * .45 - w * .8, c - u * .3 - w]
        dapple.add(points, [list(range(6))], [FERN[0]])

# Shafts of sun between the trees, beside and behind the road: soft because three thin sheets lie in each other. They fall
# the way the scene's sun does (50 degrees down, 35 west of north) and face the camera.
SUN, LOOK = V((-.369, -.766, .527)), V((0, .485, -.875))
for x, z, wide in ((-17.5, 21, 2.2), (-13.5, 38, 1.5), (-6.5, 53, 2.), (7.4, 53, 1.6), (21.4, 28, 1.7), (22, 38, 2.4), (15.5, 49, 1.8), (-19, 46, 2.4), (25, 17, 2.), (-17, 9, 2.2), (12, 60, 2.2), (-5, 24, 1.3)):
    foot = V((x, height(x, z) - .4, z))
    top = foot - SUN * (17 / .766)
    side = SUN.cross(LOOK).normalized()
    for k, share in enumerate((1, .62, .3)):
        w, lift = side * wide * share, LOOK * .05 * k
        points = [foot - w * 1.25 + lift, foot + w * 1.25 + lift, top + w * .8 + lift, top - w * .8 + lift]
        face = [0, 1, 2, 3]
        if (points[1] - points[0]).cross(points[2] - points[0]).dot(LOOK) < 0:
            face = face[::-1]
        shafts.add(points, [face], [FERN[0]])

# ---- the kit's cedar, split and repainted ---------------------------------------------------------------------------------
bpy.ops.import_scene.fbx(filepath=str(KIT / "GW_Cedar.fbx"))
cedar = bpy.context.selected_objects[0]
LEAVES = {"moss": lin("7c9040"), "leaf": lin("a9b94a"), "meadow": lin("8b9d48"), "pear": lin("d9cc5e")}
def bark(p, tint):
    a = math.atan2(p.z, p.x)
    c = tint * ((.96 + noise.noise(V((cos(a) * 5, p.y * .12, sin(a) * 5))) * .3) * (.72 + .28 * smooth(-3.5, 2.5, p.y)))
    return c.lerp(scenekit.MOSS_LIT, .8 * max(0, min(1, 1.1 - (p.y + 1) * .42 + noise.noise(p * .9) * 1.3))) if p.y > -3.4 else c
canopy = []
names = [m.name.split("_")[-1].split(".")[0] for m in cedar.data.materials]
# Importing and exporting turn the model about the same axes, so this is its own space again: Blender's to the game's.
verts = [V((-v.x, v.z, -v.y)) for v in (cedar.matrix_world @ u.co for u in cedar.data.vertices)]
for poly in cedar.data.polygons:
    name, points = names[poly.material_index], [verts[k] for k in poly.vertices][::-1]
    centre = sum(points, V((0, 0, 0))) / len(points)
    face = [list(range(len(points)))]
    if name in LEAVES:
        if centre.y > 5:
            normal = (points[1] - points[0]).cross(points[2] - points[0]).normalized()
            # Darker than its leaves, so that they stand out from it.
            crown.add(points, face, [LEAVES[name] * (.52 + .2 * max(0, abs(normal.y)) + random.uniform(-.04, .04))])
            canopy.append((points, normal, LEAVES[name]))
    elif max(math.hypot(p.x, p.z) for p in points) > 2.9 and centre.y > 5:
        crown.add(points, face, [BARK_RED[name] * .9])
    elif max(p.y for p in points) > -5:
        trunk.add(points, face, [[bark(p, BARK_RED[name]) for p in points]])
bpy.data.objects.remove(cedar)
sizes = [sum((points[k] - points[0]).cross(points[k + 1] - points[0]).length / 2 for k in range(1, len(points) - 1)) for points, _, _ in canopy]
for points, normal, tint in random.choices(canopy, sizes, k=2600):
    # Tufts of leaves all over the kit's smooth clouds, lying like shingles and lifting at the edge.
    share = [random.random() ** 1.5 for _ in points]
    at = sum((p * w for p, w in zip(points, share)), V((0, 0, 0))) / sum(share)
    turn = V((random.uniform(-1, 1), random.uniform(-.3, .3), random.uniform(-1, 1)))
    u = normal.cross(turn).normalized()
    w = (u.cross(normal) + normal * random.uniform(.25, .9)).normalized()
    leaf(crown, at + normal * random.uniform(-.02, .12), u, w, random.uniform(.24, .46), .6, tint * (.8 + .34 * smooth(-.6, .9, normal.y)) * random.uniform(.85, 1.15))

# ---- the great cedars by the road -----------------------------------------------------------------------------------------
def great_cedar():
    """The kit's trunk is a dozen planks. This one keeps its size: strips of bark that wander, part and end, over buttresses."""
    ribs, n = 38, 190
    heights = [-3.6, -2.4, -1.4, -.7, 0, .7, 1.5, 2.4, 3.4, 4.5, 5.7, 7, 8.4, 9.9, 11.5, 13.3, 15.5, 18.2, 23]
    girth = lambda y: float(np.interp(y, [-3.6, -.6, .5, 1.6, 3, 5, 16, 23], [3.1, 2.8, 2.55, 2.3, 2.17, 2.08, 1.62, 1.16]))
    def bark_at(k, y):
        a = 2 * pi * k / n
        around = V((cos(a), 0, sin(a)))
        strip, groove = strips(ribs * (k % n) / n + 1.3 * noise.noise(around * 1.6 + V((0, y * .14, 0))), y * .16, .9)
        foot = smooth(3.2, -1, y)
        r = girth(y) * (1 + (.035 + .075 * foot) * sin(7 * a + 1.1 * sin(2 * a) + y * .05) + .04 * noise.noise(around * 1.3 + V((5, y * .1, 0))))
        lift = .055 * noise.noise(V((strip * 1.7, y * .3, 9)))
        return around * (r + lift - .13 * groove) + V((0, y, 0)), strip, groove, a
    points, faces, colors, tones = [], [], [], []
    reds = [BARK_RED["bark"], BARK_RED["wood"], BARK_RED["oak"], BARK_RED["wood"].lerp(lin("b0714d"), .5)]
    for y in heights:
        for k in range(n):
            p, strip, groove, a = bark_at(k, y)
            points.append(p)
            c = reds[int(3.99 * (.5 + .5 * noise.noise(V((strip * 2.3, y * .11, 2)))))]
            c = c * ((1.02 + .16 * noise.noise(p * .7)) * (1 - .52 * groove) * (.74 + .26 * smooth(-1.5, 3.5, y)))
            green_ = 1.15 - (y + .6) * .34 + noise.noise(V((p.x * .8, y * .35, p.z * .8))) * 1.5
            tones.append(c.lerp(scenekit.MOSS.lerp(scenekit.MOSS_LIT, .5 + .5 * noise.noise(p * 1.4)), max(0, min(.88, green_)) * (1 - .3 * groove)))
    turned_out = (points[n] - points[0]).cross(points[1] - points[0]).dot(V((points[0].x, 0, points[0].z))) > 0
    for i in range(len(heights) - 1):
        for k in range(n):
            a, b = i * n + k, i * n + (k + 1) % n
            f = [a, a + n, b + n, b] if turned_out else [b, b + n, a + n, a]
            faces.append(f)
            colors.append([tones[v] for v in f])
    giant.add(points, faces, colors)
    def on_bark(a, y, out=0.):
        p = bark_at(a / (2 * pi) * n, y)[0]
        d = V((p.x, 0, p.z)).normalized()
        return p + d * out, d
    for stem in range(9):
        # Ivy, all round: each tree stands turned another way.
        a, y, top = 2 * pi * (stem + random.uniform(-.3, .3)) / 9, -.6, random.uniform(2.2, 8.5)
        last = on_bark(a, y, .04)[0]
        while y < top:
            y += .34
            a += random.uniform(-.1, .1)
            p, d = on_bark(a, y, .05)
            tube(giant, last, p, .035, .03, SOIL, n=5, bevel=0, ao=0)
            last = p
            thin = 1 - .55 * y / top
            for _ in range(int(15 * thin) + 3):
                q, d = on_bark(a + random.gauss(0, .19) * thin, y + random.uniform(-.3, .3), random.uniform(.05, .2))
                u = d.cross(V((random.uniform(-.4, .4), 1, 0))).normalized()
                leaf(ivy, q, u, (V((0, 1, 0)) - d * random.uniform(.2, .7)).normalized(), random.uniform(.1, .19), .66, random.choice(BUSH) * random.uniform(.8, 1.15))
    for k in range(7):
        # Young twigs straight out of the old wood.
        a, y = 2 * pi * (k + random.uniform(-.25, .25)) / 7, random.uniform(4.5, 11)
        (p, d), size = on_bark(a, y), random.uniform(.55, .95)
        end = p + d * size * 1.1 + V((0, .35, 0))
        tube(giant, p - d * .15, end, .07, .035, BARK_RED["wood"], n=6, bevel=0, ao=0)
        for _ in range(85):
            v = V((random.gauss(0, 1), random.gauss(.1, .55), random.gauss(0, 1))).normalized()
            q = end + V((v.x, v.y * .55, v.z)) * size * random.uniform(.45, 1.)
            u = v.cross(V((.2, 1, .1))).normalized()
            leaf(ivy, q, u, (u.cross(v) + v * .5).normalized(), random.uniform(.13, .22), .6, LEAVES["leaf"].lerp(LEAVES["pear"], max(0, v.y) * .5) * (.72 + .4 * max(0, v.y) + random.uniform(-.07, .07)))
great_cedar()

# ---- export -------------------------------------------------------------------------------------------------------
modules = [ground, edge_, water, rocks, plants, rails, works, hall, panes, shafts, dapple, side_, roof, trunk, giant, ivy, crown]
objects = export(ROOT / "FBX", modules)
up = sum(p.area * (1 if p.normal.z > 0 else -1) for p in objects["GD_Land"].data.polygons)
assert up > 9000, f"ground faces up: {up}"
out_ = sum(p.area * (1 if p.normal.x * p.center.x + p.normal.y * p.center.y > 0 else -1) for p in objects["GD_Trunk"].data.polygons)
assert out_ > 100, f"bark faces out: {out_}"
print("GREENWOOD", {m.name: m.tris() for m in modules}, "digest", digest(modules), "rails", len(posts), "rocks", len(taken), "edges", [len(c) for c in EDGE])

# ---- what stands singly, what is solid, and where things happen -------------------------------------------------------------------
def crown_shows(x, z, scale):
    """Leaves stay on a tree unless they would hang between the camera and the road."""
    c = np.array([x, height(x, z) + 17 * scale, z])
    on = L.inside[::6, ::6] > 0
    px, pz, py = L.x[::6, ::6][on], L.z[::6, ::6][on], L.path[::6, ::6][on] + 1
    for t in np.linspace(.25, 1.35, 14):
        if (np.sqrt((px - c[0]) ** 2 + (py + 9.94 * t - c[1]) ** 2 + (pz - 17.93 * t - c[2]) ** 2) < 9.5 * scale + 1.5).any():
            return False
    return True
trees = []
for x, z in list(CEDARS) + FOREST:
    near = (x, z) in CEDARS
    scale = CEDARS[x, z] if near else round(random.uniform(.85, 1.15), 2)
    trees.append(dict(x=x, y=round(height(x, z) - .25, 2), z=z, yaw=round(degrees(x * 1.7 + z) % 360, 1), scale=scale, near=near, crown=bool(crown_shows(x, z, scale))))
piece = lambda module, x, y, z, yaw=0.: dict(module=module, x=x, y=y, z=z, yaw=yaw, scale=1.)
middle = lambda r: ((r[0] + r[1]) / 2, (r[2] + r[3]) / 2)
sx, sz = middle(SOUTH_BRIDGE)
mx, mz = middle(MILL_BRIDGE)
pieces = [piece("GW_Lodge", x, y, z, yaw) for x, z, yaw, y in LODGES] + [piece("GW_Span", sx, .03, sz), piece("GW_Span", mx, .06, mz, 90.), piece("GW_Logs", LOGS[0], LOW, LOGS[1]), piece("GW_Stump", STUMP[0], UPPER, STUMP[1])]
for r, along, first, second in BRIDGES:
    # Decks: laid from end to end, their tops on the walked line.
    x, z = middle(r)
    long = r[1] - r[0] if along == "x" else r[3] - r[2]
    SOLIDS.append(dict(x=x, y=(first + second) / 2 - .25, z=z, w=(r[3] - r[2]) if along == "x" else (r[1] - r[0]), h=.5, d=math.hypot(long, second - first) + .1, yaw=90. if along == "x" else 0., pitch=-degrees(math.atan2(second - first, long))))
at = lambda x, z: dict(x=x, y=round(path_y(x, z), 3), z=z)
places = dict(spawn=at(-16., -21.), lookout=at(-7.6, -8.2), lower=at(.6, 21.4), upper=at(-.5, 39.8), stump=at(*STUMP), work=at(*WORK), gate=at(3.05, GATE_Z))
(ROOT / "placement.json").write_text(json.dumps(dict(wheel=dict(module="GW_Wheel", x=round(WHEEL.x, 3), y=round(WHEEL.y, 3), z=round(WHEEL.z, 3), yaw=-90., scale=WHEEL_SCALE), pieces=pieces, trees=trees, solids=SOLIDS, places=places,
                                                     hunt=[dict(x=x, z=z, r=r) for x, z, r in HUNT]), indent=1), encoding="utf-8")
for t in trees:
    for n in ("GD_Cedar", "GD_Ivy", "GD_Crown") if t["near"] else ("GD_Trunk", "GD_Crown"):
        if n == "GD_Crown" and not t["crown"]:
            continue
        o = objects[n].copy()
        bpy.context.scene.collection.objects.link(o)
        o.location, o.scale = (-t["x"], -t["z"], t["y"]), (t["scale"],) * 3
        o.rotation_euler = (0, 0, -radians(t["yaw"]))
for x, z, yaw, y in LODGES:
    for n in ("GD_LodgeSide", "GD_LodgeMoss") if yaw else ():
        o = objects[n].copy()
        bpy.context.scene.collection.objects.link(o)
        o.location = (-x, -z, y)
for n in ("GD_Trunk", "GD_Cedar", "GD_Ivy", "GD_Crown", "GD_Dapple", "GD_Shafts", "GD_LodgeSide", "GD_LodgeMoss", "GD_Edge"):
    objects[n].hide_render = True
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "Greenwood.blend"), compress=True)

if "preview" in sys.argv:
    for p in pieces + [dict(module="GW_Wheel", x=WHEEL.x, y=WHEEL.y, z=WHEEL.z, yaw=-90., scale=WHEEL_SCALE)]:
        bpy.ops.import_scene.fbx(filepath=str(KIT / f"{p['module']}.fbx"))
        for o in bpy.context.selected_objects:
            turned = Matrix.Rotation(-radians(p["yaw"]), 3, "Z") @ o.rotation_euler.to_matrix()
            o.location, o.scale = (-p["x"], -p["z"], p["y"]), o.scale * p["scale"]
            o.rotation_mode, o.rotation_euler = "XYZ", turned.to_euler()
    folder = Path(sys.argv[sys.argv.index("preview") + 1])
    folder.mkdir(parents=True, exist_ok=True)
    scenekit.preview(folder, [painted, leafy, light, ground.material], water_mat, [])
    scene, cam = bpy.context.scene, bpy.context.scene.camera
    only = sys.argv[sys.argv.index("only") + 1].split(",") if "only" in sys.argv else None
    for name, x, z, back, lift in (("spawn", -16, -20, 20.5, 0), ("ridge", -7.6, -8.2, 26, 4), ("hairpin", 11, 0, 20.5, 0), ("south-bridge", 0, 12, 20.5, 0), ("log-court", -1, 21, 20.5, 0), ("mill-bridge", 10.6, 20.2, 20.5, 0), ("rise", -3.5, 32, 20.5, 0),
                                   ("mill-road", 18.6, 29, 20.5, 0), ("mill-lookout", 15.4, 40.2, 20.5, 0), ("trunk", 9.2, 43.6, 20.5, 0), ("stump-court", -1, 43, 20.5, 0), ("gate", 2.6, 58, 20.5, 0), ("both", 6, 32, 42, 0)):
        if only and name not in only:
            continue
        a = radians(29)
        cam.location = V((-x, -z, path_y(x, z) + 1)) + V((0, cos(a), sin(a))) * back + V((0, -sin(a), cos(a))) * lift
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(folder / f"{name}.png")
        bpy.ops.render.render(write_still=True)
