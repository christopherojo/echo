"""Claude's forest round Greenwood's settlement road, modelled toward docs/gameplay/greenwood/01-lift.png.

Blender 4.2, background:  blender -b --factory-startup --python-exit-code 1 -P build.py [-- preview FOLDER]
The road itself (decks, stairs, lodges, wheel, logs, stump) is the kit in Art/Blender/Greenwood/Approach, copied to
Assets/Echo/Art/Environments/Greenwood. This adds what that kit lacks: ground under the road, a stream that runs through
it, rocks, plants, rails on every open edge, the flume that drives the wheel, and the shut gate at the end. The kit's
cedar is read here and written out again as a trunk and a crown, so that the camera can look past the crown.

Coordinates are the game's: x east, y up, z north, metres, from the road's south end. Everything is one white toon
material times painted vertex colour, except the water and the lantern light. Leaves have no ink outline, and their
material shows both sides.

Modules, each its own FBX in FBX/, all with the road's origin except the lodge and cedar pieces:
  GD_Ground   the forest floor and the stream's bed
  GD_Water    the stream, the rapids under the bridge, the flume's water and its fall
  GD_Rocks    mossy boulders
  GD_Plants   ferns, bushes, grass and flowers
  GD_Rails    posts and rails along the road's open edges
  GD_Works    flume, lantern posts, banners and the gate
  GD_Light    the lanterns' panes
  GD_Dapple   leaves high over the road that are never seen: they only break up the sunlight
  GD_LodgeSide, GD_LodgeMoss
              boards, a window and firewood for the bare side the kit's lodge turns to the camera, and moss for its roof;
              origin on the lodge's floor, not turned with it
  GD_Trunk    the kit's cedar without its leaves, origin at its foot
  GD_Crown    its leaves
placement.json says where the cedars and the wheel stand.
"""
import sys, json
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import scenekit
from scenekit import *

ROOT = Path(__file__).resolve().parent
KIT = ROOT.parents[3] / "Assets/Echo/Art/Environments/Greenwood"
random.seed(60)
bpy.ops.wm.read_factory_settings(use_empty=True)
scenekit.MOSS, scenekit.MOSS_LIT = lin("6f8038"), lin("a5b244")

painted, leafy, water_mat, light = material("GD_painted", "ffffff"), material("GD_leafy", "ffffff"), material("GD_water", "4e969c"), material("GD_light", "ffd785")
ground, rocks, rails, works, side_, trunk = (Module("GD_" + n, painted) for n in ("Ground", "Rocks", "Rails", "Works", "LodgeSide", "Trunk"))
plants, roof, crown, dapple = (Module("GD_" + n, leafy) for n in ("Plants", "LodgeMoss", "Crown", "Dapple"))
water, panes, shafts = Module("GD_Water", water_mat), Module("GD_Light", light), Module("GD_Shafts", material("GD_shaft", "ffedae"))

def smooth(a, b, x):
    t = max(0, min(1, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)
rough = lambda x, z, scale, seed=0: noise.noise(V((x * scale, seed, z * scale)))

# ---- the road: x0, x1, z0, z1, height at z0, height at z1 --------------------------------------------------------------
ROAD = {
    "entry": (-2, 2, 0, 8, 0, 0), "log court": (-4, 4, 8, 16, 0, 0), "main rise": (-2, 2, 16, 24, 0, 2), "spur": (4, 14, 10, 14, 0, 0),
    "lower landing": (10, 14, 14, 16, 0, 0), "mill rise": (10, 14, 16, 24, 0, 2), "upper landing": (10, 14, 24, 26, 2, 2),
    "return": (4, 14, 26, 30, 2, 2), "stump court": (-4, 4, 24, 32, 2, 2), "exit": (-2, 2, 32, 40, 2, 2),
}
def deck(x, z, margin=0.):
    """The lowest road over this place, or None."""
    under = [y0 + (y1 - y0) * max(0, min(1, (z - z0) / (z1 - z0))) for x0, x1, z0, z1, y0, y1 in ROAD.values() if x0 - margin <= x <= x1 + margin and z0 - margin <= z <= z1 + margin]
    return min(under) if under else None
def off_road(x, z):
    return min(math.hypot(max(x0 - x, 0, x - x1), max(z0 - z, 0, z - z1)) for x0, x1, z0, z1, _, _ in ROAD.values())
PLACED = json.loads((KIT / "GreenwoodApproach.json").read_text())["unity"]
# The kit's cedars, but the two at the entry stand further out: in the kit's places they fill the picture whenever the
# camera looks at the lower court. Around them more of the forest, further than anyone walks.
OUTWARD = {(-6, 3): (-12.4, 3.5), (6, 4): (18.2, 3.2)}
CEDARS = [OUTWARD.get((p["position"][0], p["position"][2]), (p["position"][0], p["position"][2])) for p in PLACED if p["module"] == "GW_Cedar"]
# Slimmer where they would close off the upper court.
SLIM = {(-5, 20): .82, (6, 22): .82, (-6, 36): .85, (5, 36): .85}
FOREST = [(-21, 8), (-20, 24), (-24, 38), (-19, 50), (-9, 57), (5, 60), (16, 54), (27, 44), (25, 25), (28, 11), (33, 33), (-31, 17), (-31, 47), (-4, 71), (14, 70), (30, 60), (-22, 64), (38, 20), (39, 47), (-30, -2), (31, -3)]
LODGES = [(-6.07, 12, 2.2, 3.4), (-6.07, 28, 2.2, 3.4), (10, 40, 3.4, 2.2), (-9, 39, 3.4, 2.2)]
in_lodge = lambda x, z, m=.0: any(abs(x - a) < w + m and abs(z - b) < d + m for a, b, w, d in LODGES)
off_cedar = lambda x, z: min(math.hypot(x - a, z - b) for a, b in CEDARS + FOREST)

# ---- the stream: x, z, half width, surface -----------------------------------------------------------------------------
COURSE = [(34, 74, 4.5, -.3), (27, 58, 4., -.45), (20, 46, 3.7, -.6), (14.5, 37.5, 3.3, -.7), (11, 32, 2.9, -.85), (9.4, 27.5, 2.6, -1.9), (8.4, 23, 2.7, -3.),
          (6.9, 17.5, 3.2, -3.2), (6.7, 12.5, 3.1, -3.25), (8.6, 7.6, 3.1, -3.35), (11.6, 2.6, 3.2, -3.45), (13.4, -4, 3.6, -3.6), (16, -14, 4., -3.8), (22, -30, 4.4, -4.)]
def flow(steps=9):
    """The course as a smooth line: x, z, half width, surface and length so far."""
    out, length, last = [], 0, len(COURSE) - 1
    for i in range(last):
        p = [COURSE[max(0, min(last, i + k))] for k in (-1, 0, 1, 2)]
        for s in range(steps + (i == last - 1)):
            t = s / steps
            q = [.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3) for a, b, c, d in zip(*p)]
            if out:
                length += math.hypot(q[0] - out[-1][0], q[1] - out[-1][1])
            out.append((*q, length))
    return out
FLOW = flow()
def stream(x, z):
    """How far this place is from the stream's edge (inside is negative), and the surface there."""
    best = min(FLOW, key=lambda f: math.hypot(x - f[0], z - f[1]) - f[2])
    return math.hypot(x - best[0], z - best[1]) - best[2], best[3]

def height(x, z):
    d = off_road(x, z)
    h = -.95 + 2.1 * smooth(14, 27, z) + rough(x, z, .16) * .8 + rough(x, z, .5, 4) * .22
    h += smooth(7, 26, d) * 4.2 * (1 if z > 2 else smooth(-22, 2, z)) + max(0, d - 26) * .1
    edge, surface = stream(x, z)
    if edge < 4.2:
        # A steep bank, with a ledge at the water's edge.
        bed, bank = surface - 1.1, surface + .25 + rough(x, z, .7, 8) * .35
        h = bed + (bank - bed) * smooth(-1.1, .15, edge) + (h - bank) * smooth(.25, 3.2 + rough(x, z, .3, 5), edge) if edge > -1.1 else bed
    over = deck(x, z, .9)
    if over is not None:
        h = min(h, over - .78 + rough(x, z, .8, 2) * .1)
    return h

# ---- ground --------------------------------------------------------------------------------------------------------
SOIL, LITTER, TURF, TURF_LIT, SILT = lin("74553d"), lin("8d6a45"), lin("5c7036"), lin("80943f"), lin("64736c")
def turf(p, slope):
    n, m = rough(p.x, p.z, .22, 1), rough(p.x, p.z, .6, 6)
    c = TURF.lerp(TURF_LIT, max(0, min(1, .5 + n * 1.5 + m * .5)))
    c = c.lerp(LITTER, max(0, min(.85, -n * 2.4 + m)))
    if slope < .93:
        c = c.lerp(SOIL, max(0, min(.9, (1 - slope) * 2.2)))
    c = c.lerp(SOIL, .75 * (1 - smooth(0, 1.6, off_cedar(p.x, p.z) - 2.4)))
    if deck(p.x, p.z, .4) is not None:
        c = c.lerp(SOIL * .75, .8)
    edge, surface = stream(p.x, p.z)
    return c.lerp(SILT, 1 - smooth(0, .8, p.y - surface)) if edge < 3 else c
def lay(xs, zs, keep):
    w, points = len(xs), []
    for k, z in enumerate(zs):
        for i, x in enumerate(xs):
            q = (x + noise.noise(V((i * 3.1, k * 1.7, 2))) * .3 * (xs[1] - xs[0]), z + noise.noise(V((i * 1.3, k * 2.9, 7))) * .3 * (zs[1] - zs[0]))
            points.append(V((q[0], height(*q), q[1])))
    faces, colors = [], []
    for k in range(len(zs) - 1):
        for i in range(w - 1):
            a, b, c, d = k * w + i, (k + 1) * w + i, (k + 1) * w + i + 1, k * w + i + 1
            if not keep((points[a] + points[c]) / 2):
                continue
            for f in ([a, b, c], [a, c, d]):
                normal = (points[f[1]] - points[f[0]]).cross(points[f[2]] - points[f[0]]).normalized()
                tone = .86 + .16 * max(0, abs(normal.y)) + random.uniform(-.03, .03)
                faces.append(f)
                colors.append([turf(points[v], abs(normal.y)) * tone for v in f])
    ground.add(points, faces, colors)
lay([-16 + .8 * k for k in range(48)], [-12 + .8 * k for k in range(78)], lambda p: -14 <= p.x <= 20 and -10 <= p.z <= 48)
lay([-58 + 2.6 * k for k in range(47)], [-34 + 2.6 * k for k in range(52)], lambda p: not (-12 <= p.x <= 18 and -8 <= p.z <= 46))

# ---- water --------------------------------------------------------------------------------------------------------
# Larger than in the kit's list, and raised: there, only its rim shows over the road.
WHEEL, WHEEL_SCALE = V((6.6, -.6, 16.95)), 1.35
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
    line.append((V((x, y, z)), V((d.z, 0, -d.x)) * (half + .25), length))
drop = lambda p: smooth(22, 24.5, p.z) * (1 - smooth(30.5, 33, p.z))
boil = lambda p: 1 - smooth(1.2, 3.6, math.hypot(p.x - 8.6, p.z - 17.))
ribbon(line, 10, lambda p, u, _: max(.3, .62 * smooth(.62, 1, abs(u)), .8 * drop(p), .98 * boil(p)), lambda p: .4 + .6 * max(drop(p), boil(p) * .7))

# ---- flume: from the mill lodge, under the bridge, down past the cedar and onto the wheel -------------------------------------
FLUME = [V((9.2, 1.32, 37.9)), V((9.2, 1.12, 31)), V((9.2, .98, 25)), V((9.18, .88, 20.5)), V((9.02, .8, 18.2))]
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
        if k % 2 == 0 and deck(p.x, p.z) is None:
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
    p = lip + out * (.95 * min(1, t * 2.2) ** .6) + V((.28 * t, -(lip.y + 3.25) * t ** 1.55, 0))
    if fall:
        length += (p - fall[-1][0]).length
    fall.append((p, line[-1][1] * (1 + .5 * t), length))
ribbon(fall, 6, lambda p, u, l: .55 + .28 * abs(u) + .3 * smooth(1.5, 3.8, l), lambda p: 1)
for _ in range(46):
    # Spray where it lands and where the wheel dips in.
    a, r = random.uniform(0, 2 * pi), random.uniform(0, 1) ** .7
    if random.random() < .62:
        at = V((9.2 + cos(a) * r * 1.1, -3.2 + random.uniform(-.05, .28) * (1 - r), 16.9 + sin(a) * r * 1.2))
    else:
        at = V((random.uniform(4.9, 8.2), -3.2 + random.uniform(-.05, .1), random.choice((15.8, 18.)) + random.uniform(-.25, .25)))
    lump(rocks, at, random.uniform(.1, .26), FOAM, squash=.7, n=6, bevel=0, ao=.1, jitter=.03)

for z in (15.25, 18.65):
    # What carries its axle.
    for w in (-1, 1):
        girder(works, (WHEEL.x + w * 1.15, -4.2, z), (WHEEL.x + w * .12, WHEEL.y + .12, z), .24, .26, TIMBER[2], bevel=.03)
    box(works, (WHEEL.x, WHEEL.y + .06, z), (.95, .5, .34), tint=PLANK[1], bevel=.04)
    girder(works, (WHEEL.x - .85, -2.6, z), (WHEEL.x + .85, -2.6, z), .16, .2, TIMBER[1])
    tube(works, (WHEEL.x, WHEEL.y, z - .22), (WHEEL.x, WHEEL.y, z + .22), .2, .2, BRASS, n=10, bevel=.02, ao=0)

# ---- rails -------------------------------------------------------------------------------------------------------
def open_edges():
    """The stretches of the road's outline that no other piece continues: (name, a, b, outward)."""
    for name, (x0, x1, z0, z1, y0, y1) in ROAD.items():
        if "rise" in name:
            continue   # the kit's stairs have their own rails
        for fixed, low, high, out in ((x0, z0, z1, (-1, 0)), (x1, z0, z1, (1, 0)), (z0, x0, x1, (0, -1)), (z1, x0, x1, (0, 1))):
            gaps = []
            for other, (a0, a1, b0, b1, _, _) in ROAD.items():
                if other == name:
                    continue
                touching = (a1 if out[0] < 0 else a0) == fixed if out[0] else (b1 if out[1] < 0 else b0) == fixed
                span = (b0, b1) if out[0] else (a0, a1)
                if touching and span[0] < high and span[1] > low:
                    gaps.append((max(low, span[0]), min(high, span[1])))
            at = low
            for a, b in sorted(gaps) + [(high, high)]:
                if a > at + .01:
                    ends = [V((fixed, y0, s)) if out[0] else V((s, y0, fixed)) for s in (at, a)]
                    yield name, *ends, V((out[0], 0, out[1]))
                at = max(at, b)
RAIL_WOOD, CAP = [lin(h) for h in ("8a5a3a", "7a4d33", "966443")], lin("cfc3b4")
posts = []
def post(p, tall=1.12, r=.15):
    if any((p - q).length < .3 for q in posts):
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
for name, a, b, out in open_edges():
    if name.endswith("court") and out.x < 0 or name == "exit" and out.z > 0:
        continue   # a lodge stands there, or the gate
    a, b = a - out * .1, b - out * .1
    d = (b - a).normalized()
    a, b = a + d * .1, b - d * .1
    n = max(1, round((b - a).length / 2.05))
    spots = [a.lerp(b, k / n) for k in range(n + 1)]
    for p in spots:
        post(p)
    for p, q in zip(spots, spots[1:]):
        girder(rails, p + V((0, .72, 0)), q + V((0, .72, 0)), .09, .12, random.choice(RAIL_WOOD) * 1.05, bevel=.015)
        rope(p + V((0, .4, 0)), q + V((0, .4, 0)), .035, .07, ROPE)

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
for spot in ((3.72, 0, 15.7, (-1, -1)), (-1.72, 0, .5, (1, .2)), (13.72, 0, 10.3, (-1, .4)), (4.3, 2, 29.72, (1, -.6)), (3.72, 2, 24.3, (-1, .6)), (-1.75, 2, 38.4, (1, -.4)), (10.3, 2, 24.25, (1, .3))):
    lamp_post(*spot)
# On the south faces of the cedars that stand over the road; their bark is up to 2.45 m from the middle.
for x, z, y, tall in ((6, 22, 4.6, 1.9), (-5, 20, 4.4, 1.9), (-6, 36, 5.2, 1.8), (5, 36, 5.2, 1.8)):
    banner((x, y, z - 2.36 * SLIM[x, z]), (0, -1), .95, tall)

GATE = 39.35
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

# ---- rocks -------------------------------------------------------------------------------------------------------
STONES = [lin(h) for h in ("9b939c", "8b8490", "aaa3a6", "7f7a88", "a39a98")]
CUSHION = [lin(h) for h in ("7c9038", "93a742", "a9b94c", "6b8035")]
taken = []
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
def boulder(x, z, r, sunk=.35, moss=.72, tall=.85):
    if not clear(x, z, r) or in_lodge(x, z, r * .6):
        return
    y, over = height(x, z), deck(x, z, r * .9)
    if over is not None:
        r = min(r, .55)
        if y + r * tall > over - .5:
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
for s in range(len(FLOW) - 1):
    # Along both banks, and some standing in the water.
    x, z, half, y, _ = FLOW[s]
    if not -16 < z < 60:
        continue
    d = V((FLOW[s + 1][0] - x, 0, FLOW[s + 1][1] - z)).normalized()
    side = V((-d.z, 0, d.x))
    for w in (-1, 1):
        for _ in range(3):
            q = V((x, 0, z)) + side * w * (half + random.uniform(-.7, 1.5)) + d * random.uniform(-.8, .8)
            if math.hypot(q.x - WHEEL.x, q.z - WHEEL.z) > 3.5:
                boulder(q.x, q.z, random.choice((.45, .6, .8, 1.05, 1.3)))
    if random.random() < .55:
        q, r = V((x, 0, z)) + side * random.uniform(-.6, .6) * half, random.uniform(.45, .85)
        if math.hypot(q.x - 7.4, q.z - 17) > 3.9 and clear(q.x, q.z, r) and deck(q.x, q.z, .5) is None:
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
for x, z, r in ((3.1, 6.9, 1.0), (4.4, 7.0, .8), (3.0, 17.3, .9), (3.3, 19.2, .75), (-3.0, 17.2, .8), (-2.9, 6.6, 1.1), (-4.6, 7.2, .8), (-3.4, 1.2, .9), (3.4, .9, .9), (15.2, 12.0, 1.1), (15.4, 15.6, 1.2),
                (15.1, 23, 1.), (15.4, 27, 1.2), (4.9, 31.6, 1.0), (3.2, 33.6, .8), (-3.4, 33.6, 1.0), (-3.2, 22.6, .8), (2.9, 23.1, .55), (-2.7, 37.9, .7), (2.9, 38.6, .8), (9.0, 8.6, .8), (12.4, 8.8, .9)):
    boulder(x, z, r, tall=random.uniform(.8, 1.05))
for _ in range(420):
    x, z = random.uniform(-26, 30), random.uniform(-14, 62)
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
def green(x, z, r):
    """Whether something may grow here: dry ground, off the road, clear of walls and bark."""
    return off_road(x, z) > r * .8 + .12 and stream(x, z)[0] > .35 and off_cedar(x, z) > 2.3 and not in_lodge(x, z, .1)
def spot(nearest, furthest):
    while True:
        x, z = random.uniform(-14, 24), random.uniform(-9, 47)
        if nearest <= off_road(x, z) <= furthest:
            return x, z
for count, far, size, grow in ((210, (.35, 5), (.5, .95), "fern"), (120, (.7, 7), (.4, .95), "bush"), (60, (.4, 4), (.4, .62), "lilac"), (560, (.15, 7), (.22, .5), "tuft"),
                               (90, (5, 15), (.7, 1.3), "fern"), (75, (6, 18), (.8, 1.7), "bush")):
    for _ in range(count):
        x, z = spot(*far)
        s = random.uniform(*size)
        if not green(x, z, s if grow != "tuft" else .1):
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
for x, z, r in taken:
    # Something growing at the foot of the rocks by the road.
    if off_road(x, z) < 6 and r > .5 and random.random() < .7:
        a = random.uniform(0, 2 * pi)
        q = (x + cos(a) * r * 1.05, z + sin(a) * r * 1.05)
        if green(*q, .35):
            (fern if random.random() < .6 else bush)(V((q[0], height(*q) - .05, q[1])), random.uniform(.4, .75))
for x, z in CEDARS:
    for _ in range(9):
        a, r = random.uniform(0, 2 * pi), random.uniform(2.75, 3.5)
        q = (x + cos(a) * r, z + sin(a) * r)
        if off_road(*q) > .6 and stream(*q)[0] > .3 and not in_lodge(*q, .2):
            fern(V((q[0], height(*q) - .05, q[1])), random.uniform(.6, 1.05))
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

# ---- what the woodcutter leaves -----------------------------------------------------------------------------------------
# He has stood at (-0.5, 29) for a long time. Chips lie thickest where his axe ends, so the boards show how far he reaches.
for _ in range(520):
    a = random.uniform(0, 2 * pi) if random.random() < .5 else random.gauss(pi, .75)
    r = random.gauss(2.28, .16) if random.random() < .8 else random.uniform(1.0, 2.9)
    x, z = -.5 + cos(a) * r, 29 + sin(a) * r
    if abs(x) > 3.7 or math.hypot(x + 2.42, z - 29) < 1.95:
        continue
    turn, wide, long = random.uniform(0, 2 * pi), random.uniform(.02, .05), random.uniform(.05, .13)
    u, w = V((cos(turn), 0, sin(turn))), V((-sin(turn), 0, cos(turn)))
    c = V((x, 2.022, z))
    chip = random.choice((lin("ecc896"), lin("f3d9ac"), lin("d9ab74"), lin("c08a58")))
    works.add([c - u * long - w * wide, c - u * long * .8 + w * wide, c + u * long + w * wide * .8 + V((0, random.uniform(0, .03), 0)), c + u * long * .9 - w * wide], [[0, 1, 2, 3]], [chip])

# ---- broken light ---------------------------------------------------------------------------------------------------
for _ in range(1500):
    # Twigs full of leaves: their shadows fray at the edge and let specks of sun through.
    x, z, y = random.uniform(-14, 36), random.uniform(-24, 42), random.uniform(13, 15)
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
for x, z, wide in ((-15, 21, 2.2), (-12.5, 30, 1.5), (-1.5, 47, 2.4), (3.2, 50, 1.4), (17, 26, 1.9), (19.5, 33, 2.6), (13.5, 45, 1.8), (-19, 40, 2.4), (24, 14, 2.0)):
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
BARK_RED = {"bark": lin("6f4235"), "wood": lin("85503c"), "oak": lin("9a5f45")}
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

# ---- export -------------------------------------------------------------------------------------------------------
modules = [ground, water, rocks, plants, rails, works, panes, shafts, dapple, side_, roof, trunk, crown]
objects = export(ROOT / "FBX", modules)
up = sum(p.area * (1 if p.normal.z > 0 else -1) for p in objects["GD_Ground"].data.polygons)
assert up > 5000, f"ground faces up: {up}"
out_ = sum(p.area * (1 if p.normal.x * p.center.x + p.normal.y * p.center.y > 0 else -1) for p in objects["GD_Trunk"].data.polygons)
assert out_ > 100, f"bark faces out: {out_}"
high = max(height(x / 2, z / 2) - deck(x / 2, z / 2) for x in range(-8, 29) for z in range(0, 81) if deck(x / 2, z / 2) is not None)
assert high < -.5, f"ground through the road: {high}"
print("GREENWOOD", {m.name: m.tris() for m in modules}, "digest", digest(modules), "rails", len(posts), "rocks", len(taken))

# Trees nearer the camera than this keep their leaves out of the picture : it looks from up there.
trees = [dict(x=x, z=z, yaw=round(degrees(x * 1.7 + z) % 360, 1), scale=SLIM.get((x, z), 1.) if (x, z) in CEDARS else round(random.uniform(.85, 1.15), 2), near=(x, z) in CEDARS, crown=z >= 30) for x, z in CEDARS + FOREST]
(ROOT / "placement.json").write_text(json.dumps(dict(wheel=dict(x=round(WHEEL.x, 3), y=round(WHEEL.y, 3), z=round(WHEEL.z, 3), yaw=-90., scale=WHEEL_SCALE), trees=trees), indent=1), encoding="utf-8")
for t in trees:
    for n in ("GD_Trunk", "GD_Crown"):
        o = objects[n].copy()
        bpy.context.scene.collection.objects.link(o)
        o.location, o.scale = (-t["x"], -t["z"], 0), (t["scale"],) * 3
        o.rotation_euler = (0, 0, -radians(t["yaw"]))
        o.hide_render = n == "GD_Crown" and not t["crown"]
for n in ("GD_Trunk", "GD_Crown", "GD_Dapple", "GD_Shafts", "GD_LodgeSide", "GD_LodgeMoss"):
    objects[n].hide_render = True
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "Greenwood.blend"), compress=True)

if "preview" in sys.argv:
    for p in PLACED:
        if p["module"] in ("GW_Cedar", "GW_Rail", "GW_Stream"):
            continue
        bpy.ops.import_scene.fbx(filepath=str(KIT / f"{p['module']}.fbx"))
        for o in bpy.context.selected_objects:
            o.location = (-p["position"][0], -p["position"][2], p["position"][1])
            o.rotation_euler.rotate_axis("Z", -radians(p["yaw"]))
    scenekit.preview(Path(sys.argv[sys.argv.index("preview") + 1]), [painted, leafy, light], water_mat,
                     [("entry", 0, 3, 29, 20.5), ("court", 1, 12, 29, 20.5), ("wheel", 9, 12, 29, 20.5), ("stump", 0, 28, 29, 20.5), ("return", 9, 27, 29, 20.5), ("exit", 0, 36, 29, 20.5), ("both", 6, 18, 29, 40)])
