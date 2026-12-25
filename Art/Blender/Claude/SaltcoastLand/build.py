"""Claude's Saltcoast past the salt gate: the whole path as one sculpted coast (docs/DECISIONS.md D51).

Modelled toward docs/gameplay/saltcoast/05-salt-pans.png and 06-guard-lord.png: white cliffs, a clear sea, a court on its rock.
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
The shape of the ground is in land.py. Nothing of ChatGPT's Art/Blender/Saltcoast is used or changed; its lock, yard
arcades, beacons, balconies and bells are set on this land by SaltcoastUpperBuilder.cs.

Coordinates are Unity's own (x east, y up, z north, metres) and every module is placed at the origin:
  SL_Land    the ground: cliffs, hillside, trail, beaches, sea bed near the shore. Also what players stand on
  SL_Cliff   the cliffs' beds of rock, block by block, and the stacks and boulders the sea has broken off them
  SL_Stone   the old road in the trail, the wall along its edge, the court's and the yard's paving, terraces
  SL_Town    the houses on the cliffs and the bell tower over the court
  SL_Plants  grass, bougainvillea, cypresses         SL_Sea   the water, paler where it is shallow, and foam round the shore
  SL_Rail    never shown: the edge of the walkable ground, straight up, as collision
"""
import sys, json
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent / "Market", ROOT.parent):
    sys.path.insert(0, str(folder))
from scenekit import *
from parts import *
import numpy as np
import land
from land import SEA, QUAY, TERRACE, COURT, LINES, walk, height, rough

random.seed(51)
bpy.ops.wm.read_factory_settings(use_empty=True)
painted, leafy, sea_mat, unseen = material("SL_painted", "ffffff"), material("SL_leafy", "ffffff"), material("SL_sea", "ffffff"), material("SL_unseen", "ff00ff")
ground, cliffs, stones, houses, plants, sea, rail = Module("SL_Land", painted), Module("SL_Cliff", painted), Module("SL_Stone", painted), Module("SL_Town", painted), Module("SL_Plants", leafy), Module("SL_Sea", sea_mat), Module("SL_Rail", unseen)

class Survey:
    """The land measured once, every quarter of a metre, to look things up in."""
    X, Z, STEP = -46., 340., .25
    def __init__(self):
        x, z = np.meshgrid(np.arange(self.X, 80, self.STEP), np.arange(self.Z, 494, self.STEP))
        self.inside, self.path = walk(x, z)
        self.ground = height(x, z)
    def __call__(self, field, x, z):
        i, k = min(max((x - self.X) / self.STEP, 0), field.shape[1] - 1.001), min(max((z - self.Z) / self.STEP, 0), field.shape[0] - 1.001)
        a, b = int(i), int(k)
        u, v = i - a, k - b
        return float((field[b, a] * (1 - u) + field[b, a + 1] * u) * (1 - v) + (field[b + 1, a] * (1 - u) + field[b + 1, a + 1] * u) * v)
survey = Survey()
ground_at = lambda x, z: survey(survey.ground, x, z)
inside_at = lambda x, z: survey(survey.inside, x, z)
path_at = lambda x, z: survey(survey.path, x, z)
near_rect = lambda x, z, r, by: r[0] - by <= x <= r[1] + by and r[2] - by <= z <= r[3] + by

def hides(x, z, top):
    """Whether something this tall would stand between the camera (looking north, 50 degrees down) and somebody walking."""
    return any(inside_at(x + side, z + back) > 0 and top - path_at(x + side, z + back) > back * 1.19 + .5 for back in np.arange(.4, 9, .4) for side in (-.7, 0, .7))

# ---- the ground --------------------------------------------------------------------------------------------------------------

CLIFF = [lin(h) for h in ("eadfce", "f3eadb", "ddcfba", "e4d6c2", "cfbfa9")]
OCHRE, WET, WEED = lin("d3b184"), lin("7f7769"), lin("5f6b4a")
SAND, DAMP, TRAIL, WORN = lin("e2d0ae"), lin("a99a85"), lin("cbb592"), lin("dcc9a8")
TURF = [lin(h) for h in ("93a04a", "7f9143", "a9ad58", "6f8340")]

bands_, patches_ = (lambda g: (rough(*g, 14, 71, 2), rough(*g, 5, 73)))(np.meshgrid(np.arange(Survey.X, 80, Survey.STEP), np.arange(Survey.Z, 494, Survey.STEP)))

def in_gully(x, z):
    """0 to 1: beside the channels, where the tide keeps everything dark."""
    d = min(max(abs(x - (r[0] + r[1]) / 2) - (r[1] - r[0]) / 2, abs(z - (r[2] + r[3]) / 2) - (r[3] - r[2]) / 2) for r in ((42, 50, 379, 397), (48, 66, 395, 403)))
    return max(0, min(1, 1.2 - d))

def rock_at(x, y, z, bit=0.):
    """The coast's rock: pale beds that lie the same way in the ground and in every stone broken from it, dark below the tide."""
    band, patch = survey(bands_, x, z), survey(patches_, x, z)
    layer = y / 1.15 + band * 2.4 + .22 * noise.noise(V((x * .5, y * 1.5, z * .5)))
    t = layer - math.floor(layer)
    c = CLIFF[int(math.floor(layer)) % 5].lerp(CLIFF[(int(math.floor(layer)) + 1) % 5], max(0, min(1, (t - .7) / .3)))
    c = c.lerp(OCHRE, max(0, min(.5, patch * 1.1 - .12 + bit * .2)))
    tide = -.9 + 1.9 * in_gully(x, z)
    return c.lerp(WET, max(0, min(.85, (tide - y) / .9))).lerp(WEED, max(0, min(.6, (tide - .8 - y) / .6)))

class Bedrock:
    """Stones that take the coast's own colours: what is painted on them is only light and shade."""
    def add(self, points, faces, colors, uvs=None):
        points, out = [V(p) for p in points], []
        for f, c in zip(faces, colors):
            up = (points[f[1]] - points[f[0]]).cross(points[f[2]] - points[f[0]]).normalized().y
            row = []
            for k, i in enumerate(f):
                p, shade = points[i], (c[k] if isinstance(c, list) else c)
                tint = rock_at(p.x, p.y, p.z)
                if up > .7 and p.y > 2.4:
                    tint = tint.lerp(TURF[0], max(0, min(.85, survey(patches_, p.x, p.z) * 2 + .45)))
                row.append(V((tint.x * shade.x, tint.y * shade.y, tint.z * shade.z)))
            out.append(row)
        cliffs.add(points, faces, out)
bedrock, PLAIN = Bedrock(), V((1, 1, 1))

def rock(at, size, yaw=0., pitch=0., roll=0., n=15, flat=.74, **kw):
    """A piece of limestone: neither box nor ball, its top and bottom split along the bed."""
    put, points = frame(at, yaw, pitch, roll), []
    for k in range(n):
        d = V([random.gauss(0, 1) for _ in range(3)]).normalized()
        p = V([math.copysign(abs(c) ** .52, c) for c in d]) * random.uniform(.84, 1.06)
        if abs(p.y) > flat:
            p.y = math.copysign(flat + random.uniform(0, .06), p.y)
        points.append(put(V((p.x * size[0] / 2, p.y / flat * size[1] / 2, p.z * size[2] / 2))))
    hull(bedrock, points, PLAIN, **{**dict(bevel=.07, ao=.24, jitter=.05, edge=.1), **kw})

def spread(*parts):
    out = []
    for low, high, step in parts:
        out += list(np.arange(low, high - 1e-6, step))
    return np.array(out + [parts[-1][1]])

def lay_ground():
    xs = spread((-44, -10, 2), (-10, 2, 1), (2, 69, .5), (69, 80, 1.5))
    zs = spread((340, 356, 1), (356, 441, .5), (441, 455, 1), (455, 492, 2.5))
    x, z = np.meshgrid(xs, zs)
    inside, _ = walk(x, z)
    # Off the path nothing stands in rows.
    step = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    loose = np.where(inside < -.7, .3, 0) * step
    rng = np.random.default_rng(51)
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    y = height(x, z)
    inside, _ = walk(x, z)
    bands, patches, fine = rough(x, z, 14, 71, 2), rough(x, z, 5, 73), rough(x, z, 1.3, 77, 2)
    n, m = len(xs), len(zs)
    index, points, faces, colors = {}, [], [], []

    def corner(k, i):
        if (k, i) not in index:
            index[k, i] = len(points)
            points.append(V((x[k, i], y[k, i], z[k, i])))
        return index[k, i]

    def paint(k, i, up, tone):
        """One corner of a face: what grows or lies there."""
        px, py, pz, w, patch, bit = x[k, i], y[k, i], z[k, i], inside[k, i], patches[k, i], fine[k, i]
        if up < .74 and w < .15:
            c = rock_at(px, py, pz, bit)
        elif py < CHANNEL_WET:
            c = DAMP.lerp(WET, max(0, min(.7, (.3 - py) / 2.2 + bit * .2)))
        else:
            low = max(0, min(1, (1.5 + patch * .5 - py) / .7))
            grass = TURF[0].lerp(TURF[1], .5 + .5 * patch).lerp(TURF[2], max(0, bit) * .7)
            trail = TRAIL.lerp(WORN, max(0, min(1, w / 2.2 + bit * .35)))
            edge = max(0, min(1, (w + .15 + patch * .55 + bit * .3) / .75))
            sand = SAND.lerp(TRAIL, max(0, min(.8, patch * 1.3 + .25))).lerp(DAMP, max(0, min(.4, -bands[k, i] * 1.6 - .35)))
            c = grass.lerp(sand, low).lerp(trail.lerp(sand, low), edge)
            # Dried salt at the height the tide reaches.
            c = c.lerp(SALT, .8 * max(0, 1 - abs(py - .62 - bit * .04) / .1) * (py < .73 and px > 33))
        return c * tone

    for k in range(m - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            if max(y[q] for q in ring) < SEA - 1.1:
                continue
            # Cut each square where the ground folds.
            flat = abs(y[ring[0]] - y[ring[2]]) <= abs(y[ring[1]] - y[ring[3]])
            for tri in ((0, 1, 2), (0, 2, 3)) if flat else ((0, 1, 3), (1, 2, 3)):
                q = [ring[t] for t in tri]
                a, b, c = (V((x[p], y[p], z[p])) for p in q)
                normal = (b - a).cross(c - a)
                normal = (normal if normal.y > 0 else -normal).normalized()
                tone = .8 + .2 * max(0, normal.dot(SUN)) + random.uniform(-.03, .03) * (1 if normal.y > .74 else 2.2)
                faces.append([corner(*p) for p in q])
                colors.append([paint(*p, normal.y, tone) for p in q])
    ground.add(points, faces, colors)

CHANNEL_WET = land.CHANNEL + .08
lay_ground()

# ---- the edge people can't cross ------------------------------------------------------------------------------------------------

def contour(field, x, z):
    """Where a field on a grid is zero, as short pieces."""
    pieces = []
    for k in range(len(z) - 1):
        for i in range(len(x) - 1):
            ring = [(i, k), (i + 1, k), (i + 1, k + 1), (i, k + 1)]
            v = [field[q[1], q[0]] for q in ring]
            cuts = []
            for a in range(4):
                b = (a + 1) % 4
                if (v[a] > 0) != (v[b] > 0):
                    t = v[a] / (v[a] - v[b])
                    cuts.append((x[ring[a][0]] + (x[ring[b][0]] - x[ring[a][0]]) * t, z[ring[a][1]] + (z[ring[b][1]] - z[ring[a][1]]) * t))
            pieces += [cuts[j:j + 2] for j in range(0, len(cuts) - 1, 2)]
    return pieces

gx, gz = np.arange(3, 68, .25), np.arange(371.2, 441, .25)
mx, mz = np.meshgrid(gx, gz)
# A hand's width outside: where two level places only touch, the way between them is open and no edge.
EDGE = contour(walk(mx, mz)[0] + .06, gx, gz)
for a, b in EDGE:
    low = min(path_at(*a), path_at(*b))
    mid_x, mid_z = (a[0] + b[0]) * .5, (a[1] + b[1]) * .5
    # Sea-facing cliff edges get a waist-high walk parapet (0.92 m) so normal walking stays safely grounded (above
    # CharacterController.stepOffset) while a deliberate jump vaults cleanly into the lethal deep ocean below (PT-25).
    in_court = near_rect(mid_x, mid_z, land.SEA_COURT, 1.2) or near_rect(mid_x, mid_z, land.STEPS, 1.0)
    top_h = 4.2 if in_court else .92
    points = [V((p[0], low + h, p[1])) for p in (a, b) for h in (-1.4, top_h)]
    # Two sheets, one for each side: Blender drops a second face on the same corners.
    rail.add(points, [[0, 1, 3, 2]], [WHITE])
    rail.add(points, [[2, 3, 1, 0]], [WHITE])

def outward(x, z):
    d = .2
    gx_, gz_ = inside_at(x + d, z) - inside_at(x - d, z), inside_at(x, z + d) - inside_at(x, z - d)
    size = math.hypot(gx_, gz_) or 1
    return -gx_ / size, -gz_ / size

# ---- along the edge: what stops you is there to be seen ---------------------------------------------------------------------------

WALLED = [land.SEA_COURT, land.STEPS]
IN_TIDE = [land.WEST_CHANNEL, land.EAST_CHANNEL]
taken = []
for a, b in sorted(EDGE, key=lambda e: (round(e[0][0] * .3), e[0][1])):
    x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
    if z < 372 or any(near_rect(x, z, r, .6) for r in WALLED + IN_TIDE):
        continue
    ox, oz = outward(x, z)
    drop = ground_at(x + ox * .3, z + oz * .3) - ground_at(x + ox * 2.6, z + oz * 2.6)
    size = random.uniform(.55, 1.0) if drop > .5 else random.uniform(.3, .55)
    if any(math.hypot(x - p, z - q) < size * .5 + r * .5 for p, q, r in taken):
        continue
    if drop <= .5 and random.random() > .22:
        continue
    built = noise.noise(V((x * .16, 5, z * .16))) > -.05
    if not built:
        size *= random.uniform(1.1, 2.2)
    taken.append((x, z, size))
    if drop > .5 and random.random() < (.06 if built else .3):
        continue   # fallen out
    px, pz = x + ox * (.26 if built else .2 + size * .2), z + oz * (.26 if built else .2 + size * .2)
    tall = random.uniform(.42, .68) if drop > .5 else size * .6
    y, yaw = path_at(x, z) if drop > .5 else ground_at(px, pz), degrees(math.atan2(ox, oz)) + random.uniform(-9, 9)
    if built:
        stone(stones, (px, y + tall * .3, pz), (size, tall, random.uniform(.4, .55)), yaw, rough=.07, chips=random.choice((1, 2, 3)), tint=random.choice(CREAM + ROCK), moss=.2, bevel=.04,
              pitch=random.uniform(-4, 4), roll=random.uniform(-4, 4))
    else:
        rock((px, y + tall * .1, pz), (size, tall * random.uniform(1.1, 1.7), size * random.uniform(.5, .8)), yaw, n=11, bevel=.035)

# What is left of the old road: courses of flagstones, whole in places, gone in others.
def cut(poly, across, size, askew=10):
    """Like scenekit's paving, but gives the stones back."""
    if area(poly) < random.uniform(*size):
        return [poly]
    turn = radians(random.uniform(-askew, askew)) + across
    n = (cos(turn), sin(turn))
    reach = [p[0] * n[0] + p[1] * n[1] for p in poly]
    d = min(reach) + (max(reach) - min(reach)) * random.uniform(.38, .62)
    out = []
    for half in (clip(poly, n, d), clip(poly, (-n[0], -n[1]), -d)):
        if len(half) >= 3 and area(half) > .03:
            along = [p[0] * cos(across) + p[1] * sin(across) for p in half]
            other = [-p[0] * sin(across) + p[1] * cos(across) for p in half]
            out += cut(half, across if max(along) - min(along) > (max(other) - min(other)) * 1.1 else across + pi / 2, size, askew)
    return out

def road(poly, along, keep, tints=PAVE, size=(.35, 1.)):
    if area(poly) < 0:
        poly = poly[::-1]
    for piece in cut(poly, along, size):
        cx, cz = sum(p[0] for p in piece) / len(piece), sum(p[1] for p in piece) / len(piece)
        whole = noise.noise(V((cx * .33, 7, cz * .33))) + .35 * noise.noise(V((cx * 1.3, 3, cz * 1.3)))
        if whole < keep or inside_at(cx, cz) < .12 or cz < 372:
            continue
        loop = inset(piece, random.uniform(.025, .05))
        if len(loop) < 3 or area(loop) < .04:
            continue
        up = random.uniform(.012, .035)
        hull(stones, [V((p, ground_at(p, q) + h, q)) for p, q in loop for h in (up, -.12)], random.choice(tints), bevel=.025, ao=.08, jitter=.06, moss=.1)

for line in LINES:
    k = 1
    while k < len(line) - 4:
        a, b = line[k], line[k + 3]
        def beside(p, q, r, side):
            dx, dz = q[0] - p[0], q[1] - p[1]
            size = math.hypot(dx, dz) or 1
            return p[0] - dz / size * r * side, p[1] + dx / size * r * side
        before, after = line[k - 1], line[min(k + 4, len(line) - 1)]
        wa, wb = min(a[3], 2.7) * .92, min(b[3], 2.7) * .92
        quad = [beside(a, line[k + 1], wa, 1), beside(b, after, wb, 1), beside(b, after, wb, -1), beside(a, line[k + 1], wa, -1)]
        road(quad, math.atan2(b[1] - a[1], b[0] - a[0]), .02)
        k += 3
road([(51.5, 383), (61.5, 383), (61.5, 393), (51.5, 393)], .4, .12)
road([(20.6, 415.4), (28.4, 415.4), (28.4, 420.5), (20.6, 420.5)], 0, -.1)

# Blue glaze along the lip of dry ground: what the tide doesn't reach (concept 05).
BLUE = [lin(h) for h in ("3f63b8", "5277c9", "365699", "6a8dd6")]
def lip(a, b):
    a, b = V((a[0], 0, a[1])), V((b[0], 0, b[1]))
    length, s = (b - a).length, 0
    while s < length - .1:
        w = min(random.uniform(.3, .44), length - s)
        p = a.lerp(b, (s + w / 2) / length)
        if random.random() > .07:
            stone(stones, (p.x, ground_at(p.x, p.z) - .035, p.z), (w * .93, .14, .3), degrees(math.atan2((b - a).x, (b - a).z)) + 90 + random.uniform(-2, 2), rough=.012, chips=random.choice((0, 0, 1)), tint=random.choice(BLUE), bevel=.02, ao=0)
        s += w
for r, along_x in ((land.WEST_CHANNEL, True), (land.EAST_CHANNEL, False)):
    for end in (0, 1):
        if along_x:
            lx = (r[0] - .25, r[1] + .25)[end]
            lip((lx, r[2] + .1), (lx, r[3] - .1))
        else:
            lz = (r[2] - .25, r[3] + .25)[end]
            lip((r[0] + .1, lz), (r[1] - .1, lz))

def post(x, z):
    y = ground_at(x, z)
    for k in range(5):
        tube(stones, (x, y - .3 + .42 * k, z), (x, y + .12 + .42 * k, z), .11, .11, (LIME[1], BLUE[2])[k % 2], n=8, bevel=.008, ao=0)
    lump(stones, (x, y + 1.9, z), .15, BRASS, squash=.8, n=8, bevel=0, ao=.1)
for r, along_x in ((land.WEST_CHANNEL, True), (land.EAST_CHANNEL, False)):
    for end in (0, 1):
        # Only on the far side, or beside the way: nothing between the players and the camera.
        post(*((r[end] + (.55, -.55)[end] - (1.0, -1.0)[end], r[3] + .55) if along_x else ((r[0] - .55, r[1] + .55)[end], r[3] - .2)))

# ---- the cliffs: beds of pale rock, one above the other -----------------------------------------------------------------------------------

bx, bz = np.arange(-8, 72, .4), np.arange(343, 450, .4)
face = height(*np.meshgrid(bx, bz))
level = SEA - .7
while level < 13.5:
    bed_, placed_here = random.uniform(.9, 2.3), []
    for a, b in contour(face - level, bx, bz):
        x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
        gx_, gz_ = ground_at(x + .5, z) - ground_at(x - .5, z), ground_at(x, z + .5) - ground_at(x, z - .5)
        steep = math.hypot(gx_, gz_)
        if steep < 1.1:
            continue
        nx, nz = -gx_ / steep, -gz_ / steep
        w = random.choice((random.uniform(1.2, 2.2), random.uniform(2, 3.6), random.uniform(3.4, 5.4)))
        deep, tall = random.uniform(1.3, 2.3), bed_ * random.uniform(1.15, 1.75)
        if any(math.hypot(x - p, z - q) < (w + r) * .33 for p, q, r in placed_here) or noise.noise(V((x * .21, level, z * .21))) > .5:
            continue
        back = deep * .5 - random.uniform(.1, .6)
        while back < deep and inside_at(x + nx * (deep / 2 - back), z + nz * (deep / 2 - back)) > -.2:
            back += .15
        cx, cz, cy = x - nx * back, z - nz * back, level + bed_ * .5 + random.uniform(-.3, .3)
        side = (-nz, nx)
        if any(inside_at(cx + side[0] * w * s_ + nx * deep * f, cz + side[1] * w * s_ + nz * deep * f) > -.12 for s_ in (-.5, -.25, 0, .25, .5) for f in (-.5, 0, .5)) or hides(cx, cz, cy + tall / 2 + .1):
            continue
        if near_rect(cx, cz, (20.6, 28.4, 436, 441), 0) or near_rect(cx, cz, land.YARD, 1.6) or near_rect(cx, cz, (41.5, 50.5, 378, 398), 0) or near_rect(cx, cz, (47, 67, 394.6, 403.4), 0):
            continue
        placed_here.append((x, z, w))
        rock((cx, cy, cz), (w, tall, deep), degrees(math.atan2(nx, nz)) + random.uniform(-16, 16), random.uniform(-7, 7), random.uniform(-6, 6), n=random.choice((13, 16, 20)))
    level += bed_

# ---- rocks at the foot of the cliffs, stacks in the sea ---------------------------------------------------------------------------

def boulder(x, z, r, tall):
    rock((x, ground_at(x, z) + r * tall * .35, z), (r * 2, r * 2 * tall, r * random.uniform(1.4, 2)), random.uniform(0, 180), random.uniform(-12, 12), random.uniform(-12, 12), n=12, bevel=.05)

placed = 0
while placed < 170:
    x, z = random.uniform(-4, 72), random.uniform(355, 440)
    h = ground_at(x, z)
    if not SEA - .9 < h < .4 or inside_at(x, z) > -1.1:
        continue
    if near_rect(x, z, land.YARD, 2) or near_rect(x, z, (43, 49, 379, 397), 0) or near_rect(x, z, (48, 66, 396, 402), 0):   # the tide runs here
        continue
    r = random.uniform(.35, 1.) if random.random() < .8 else random.uniform(1.1, 1.8)
    if hides(x, z, h + r):
        continue
    boulder(x, z, r, random.uniform(.6, .95))
    placed += 1

def stack(x, z, r, tall):
    """A pillar the sea has left standing, bed upon bed, narrow at the waist where the waves work."""
    y, top = SEA - 1.6, SEA + tall
    dx, dz = random.uniform(-.12, .12), random.uniform(-.12, .12)
    while y < top:
        h, up = random.uniform(.8, 1.5) * (.7 + r * .3), (y - SEA) / tall
        wide = 2 * r * (1.15 - .4 * max(0, up) + (.18 if up > .75 else 0)) * random.uniform(.88, 1.1)
        rock((x + dx * (y - SEA), y + h / 2, z + dz * (y - SEA)), (wide, h * 1.45, wide * random.uniform(.75, .95)), random.uniform(0, 180), random.uniform(-6, 6), random.uniform(-6, 6), n=18, bevel=.09)
        y += h
for x, z, r, tall in ((30.5, 405.5, 1.7, 3.2), (34.6, 402.4, 1., 1.7), (20.5, 407, 1.1, 2.1), (72.5, 398, 2.6, 7.5), (76, 404, 1.6, 4.4), (70, 383, 1.9, 5), (45, 402.6, 1.2, 1.9),
                      (30, 372, 1.5, 1.9), (40.5, 374.5, 1.9, 2.4), (52, 371, 1.3, 1.6), (64, 372.5, 2.2, 3.4), (12.6, 408.6, 1.3, 2.4)):
    stack(x, z, r, tall)

# ---- the hillside below the lookout: old terraces ------------------------------------------------------------------------------------

for a, b in (((15.2, 380.6), (24.2, 383.4)), ((14.2, 385), (20.4, 386.4)), ((22.6, 388.6), (29.4, 387.6))):
    p, q = V((a[0], ground_at(*a) - .25, a[1])), V((b[0], ground_at(*b) - .25, b[1]))
    wall(stones, p, q, lambda t: .95 - .35 * abs(2 * t - 1) + .15 * sin(t * 9), deep=.5, tints=CREAM + ROCK, course=.3, long=(.4, .8))

# ---- the customs yard's floor, the court and its steps ---------------------------------------------------------------------------------

class Raised(Moved):
    def __init__(self, y):
        super().__init__(stones, (0, y, 0))

x0, x1, z0, z1 = land.YARD
paving([(x0 - .4, z0 - .3), (x1 + .4, z0 - .3), (x1 + .4, z1 + .3), (x0 - .4, z1 + .3)], True, tints=PAVE, size=(.7, 2.1), askew=8, module=Raised(QUAY), damp=lambda p: -.4)
bed = [V((x, QUAY - .07, z)) for x, z in ((x0 - .5, z0 - .4), (x0 - .5, z1 + .3), (x1 + .5, z1 + .3), (x1 + .5, z0 - .4))]
stones.add(bed, [[0, 1, 2, 3]], [DIRT.lerp(SALT, .35)])
x = 9.6
while x < 14.4:
    # The sill under the yard's gate.
    w = random.uniform(.8, 1.3)
    stone(stones, (x + w / 2, QUAY - .18, 371.95), (w * .97, .4, 1.05), random.uniform(-.6, .6), rough=.025, chips=1, tint=random.choice(PAVE), bevel=.04)
    x += w
for _ in range(26):
    # Salt spilt from the sacks, swept into the corners.
    x, z = random.choice((random.uniform(x0, x0 + 1.6), random.uniform(x1 - 1.6, x1))), random.uniform(z0 + .4, z1 - .4)
    r = random.uniform(.15, .5)
    hull(stones, [V((x + cos(a) * r * random.uniform(.6, 1.1), QUAY + .004, z + sin(a) * r * random.uniform(.6, 1.1))) for a in np.arange(0, 6.2, .8)] + [V((x, QUAY + .05, z))], SALT, bevel=0, ao=0, jitter=.02)

x0, x1, z0, z1 = land.SEA_COURT
CX, CZ = (x0 + x1) / 2, 430.6                        # the middle of the duel
paved = [lin(h) for h in ("c7b6a2", "bbaa98", "d0bfaa", "b2a294", "c2ad9c")]
paving([(x0 - .5, z0), (x1 + .5, z0), (x1 + .5, z1 + .5), (x0 - .5, z1 + .5)], False, tints=paved, size=(.8, 2.5), askew=11, module=Raised(COURT), damp=lambda p: (.3 - min(p.x - x0, x1 - p.x)) * .6)
stones.add([V((x, COURT - .07, z)) for x, z in ((x0 - .6, z0), (x0 - .6, z1 + .6), (x1 + .6, z1 + .6), (x1 + .6, z0))], [[0, 1, 2, 3]], [DIRT.lerp(QUOIN[1], .4)])

def tiled(r, wide, tints, long, gaps=.06, skip=lambda a: False):
    """A ring of glazed tiles let into the floor; a few are lost."""
    n = max(8, int(2 * pi * r / long))
    for k in range(n):
        a = 2 * pi * (k + .5) / n
        if random.random() < gaps or skip(degrees(a)):
            continue
        half, points = pi / n * .93, []
        for h in (.012, -.05):
            points += [V((CX + cos(a + s * half) * (r + v * wide / 2), COURT + h, CZ + sin(a + s * half) * (r + v * wide / 2))) for s, v in ((-1, -1), (-1, 1), (1, 1), (1, -1))]
        hull(stones, points, random.choice(tints), bevel=.012, ao=0, jitter=.09)
SOFT = [c.lerp(paved[1], .28) for c in BLUE]
emblem = lambda a: abs((a - 270 + 180) % 360 - 180) < 9
tiled(5.95, .3, SOFT, .46, skip=emblem)
tiled(5.5, .42, SOFT, .55, skip=emblem)
tiled(2.35, .22, [c.lerp(BRASS, .5) for c in SOFT], .4)
# The city's sign at the way in, in worn brass.
for r, w in ((.86, .12), (.6, .05)):
    for k in range(24):
        a, b = 2 * pi * k / 24, 2 * pi * (k + 1.02) / 24
        points = [V((CX + cos(t) * (r + v), COURT + h, CZ - 5.72 + sin(t) * (r + v))) for t in (a, b) for v in (-w / 2, w / 2) for h in (.016, -.04)]
        hull(stones, points, BRASS.lerp(paved[1], .3), bevel=0, ao=0, jitter=.04)
for s in (-1, 1):
    hull(stones, [V((CX + p, COURT + h, CZ - 5.72 + q)) for p, q in ((.02 * s, -.42), (.15 * s, -.42), (.42 * s, .34), (.28 * s, .34)) for h in (.018, -.04)], BRASS.lerp(paved[1], .3), bevel=0, ao=0)

# Its south face, seen from below, and the steps through it.
x0s, x1s, z0s, z1s = land.STEPS
for a, b in ((x0 - .7, x0s), (x1s, x1 + .7)):
    wall(stones, (a, TERRACE - .5, z0 - .1), (b, TERRACE - .5, z0 - .1), COURT - TERRACE + .94, deep=.55, tints=CREAM + LIME, course=.36, broken=.1, long=(.6, 1.1))
for k in range(5):
    x = x0s - .1
    while x < x1s:
        w = min(random.uniform(1.1, 1.9), x1s + .1 - x)
        w = x1s + .1 - x if x1s + .1 - x - w < .5 else w
        stone(stones, (x + w / 2, TERRACE + .2 * (k + 1) - .19, z0s + .58 * k + .36), (w * .985, .36, .76), random.uniform(-.4, .4), rough=.02, chips=random.choice((0, 1, 1)), tint=random.choice(CREAM), bevel=.04, moss=.05)
        x += w
for x in (x0s - .42, x1s + .42):
    for k in range(3):
        stone(stones, (x, TERRACE + .35 + .32 * k, z0s + .5 + .96 * k), (.6, 1., .98), random.uniform(-1, 1), rough=.03, chips=1, tint=random.choice(LIME), bevel=.045)

# ---- the town on the cliffs ----------------------------------------------------------------------------------------------------------

def house(x, z, level, wide, deep, eaves, lift, yaw=0., turned=False, chimney=None, shows=2):
    put = frame((x, level, z), yaw)
    s = shop(houses, put((-wide / 2, 0, -deep / 2)), wide, deep, eaves, lift, turned=turned, chimney=chimney, yaw=yaw)
    door(s, wide * .28, 1.05, 2.15)
    for floor in range(shows):
        for k in range(max(1, int(wide / 2.4))):
            wx = wide * (.62 + .24 * k) if floor == 0 else wide * (.2 + .3 * k)
            if wx < wide - .7 and 1.6 + 2 * floor < eaves - .5:
                window(s, wx, 1.6 + 2.1 * floor, .66, .92, box_=floor > 0)
    return s

W = {(t[0], t[1]): t[4] for t in land.TERRACES}
house(-2.6, 380.4, W[-1.5, 379.5], 6.2, 5.4, 4.6, 2.2, 14, chimney=(1.4, 3))
house(-10.6, 391, W[-9, 390], 6.4, 5.8, 5.4, 2.4, 4, turned=True)
house(-4.6, 390.2, W[-9, 390], 3.6, 4.4, 3.4, 1.7, 20)
house(-1.2, 403, W[-.5, 402], 6.8, 5.6, 4.6, 2.3, 26, chimney=(5, 3))
house(-11, 410, W[-10.5, 409], 7, 6, 5.6, 2.4, 10)
house(-2.4, 420.6, W[-1.5, 419.5], 6.4, 5.6, 5., 2.3, 18, turned=True)
house(-12.4, 372.6, W[-12, 372], 6.4, 5.6, 4.8, 2.2, 0)
house(-4.6, 435, W[-4, 434], 7.4, 6, 5., 2.4, 16, chimney=(1.6, 3))
house(47.4, 431, W[47, 430], 6.6, 5.6, 4.6, 2.3, -14, turned=True)

# The bell tower over the court: what the lookout shows from across the water.
TX, TZ, TY = 24.5, 446.5, 11.
house(16.9, 446.4, TY, 5.4, 5.6, 4.2, 2., 0)
house(32.2, 446.4, TY, 5.4, 5.6, 4.2, 2., 0, chimney=(3.8, 3))
tower = Spot(houses, (TX, TY, TZ))
tower.box((0, 3.6, 0), (4.6, 7.6, 4.6), LIME[1] * .92, bevel=.05, ao=.12)
for y, w in ((7.5, 5.2), (11.9, 5.0)):
    tower.box((0, y, 0), (w, .42, w), QUOIN[2], bevel=.05, ao=0)
for x in (-1.85, 1.85):
    for z in (-1.85, 1.85):
        tower.box((x, 9.7, z), (.95, 4.2, .95), LIME[0], bevel=.05, ao=.08)
for x, z, w, d in ((0, -1.95, 2.9, .7), (0, 1.95, 2.9, .7), (-1.95, 0, .7, 2.9), (1.95, 0, .7, 2.9)):
    tower.box((x, 11.35, z), (w, .75, d), LIME[0], bevel=.03, ao=0)
for a, b, ra, rb in ((12.1, 13.1, 2.35, 2.2), (13.1, 14.1, 2.2, 1.65), (14.1, 14.8, 1.65, .7), (14.8, 15.1, .7, .16)):
    tower.tube((0, a, 0), (0, b, 0), ra, rb, SLATE[1], n=14, bevel=.02, ao=0)
tower.tube((0, 15.1, 0), (0, 16.1, 0), .07, .05, BRASS, n=6, bevel=0, ao=0)
for a, b, ra, rb in ((10.7, 10.9, .3, .62), (9.7, 10.7, .92, .62), (9.3, 9.7, 1.2, .92)):
    tower.tube((0, b, 0), (0, a, 0), rb, ra, BRASS, n=14, bevel=.01, ao=.1)
for y in (1.6, 4.6):
    tower.box((0, y + .5, -2.33), (.8, 1.5, .1), NAVY * .7, bevel=.02, ao=0)

# ---- what grows ------------------------------------------------------------------------------------------------------------------------

def cypress(x, z, tall):
    y = ground_at(x, z)
    tube(stones, (x, y - .3, z), (x, y + tall * .16, z), .11, .09, random.choice(BARK), n=6, bevel=0)
    dark = random.choice((lin("4a6a3e"), lin("55743f"), lin("426239")))
    for k, (low, high, r) in enumerate(((.1, .5, .5), (.34, .76, .42), (.6, 1., .28))):
        n, spin = 8, random.uniform(0, 1)
        points = [V((x + cos(spin + 2 * pi * j / n) * r * w * tall * .24 * random.uniform(.88, 1.1), y + tall * h, z + sin(spin + 2 * pi * j / n) * r * w * tall * .24 * random.uniform(.88, 1.1)))
                  for j in range(n) for h, w in ((low, .75), (low + (high - low) * .35, 1))] + [V((x, y + tall * high, z))]
        hull(plants, points, dark * (1 + .1 * k), bevel=0, ao=.35, jitter=.09)

def bush(x, z, r, flowers):
    y = ground_at(x, z)
    for _ in range(3):
        dx, dz = random.uniform(-.5, .5) * r, random.uniform(-.5, .5) * r
        lump(plants, (x + dx, y + r * .42, z + dz), r * random.uniform(.6, .85), random.choice(IVY), squash=.75, n=8, bevel=0, ao=.35, jitter=.09)
    for _ in range(flowers):
        d = V([random.gauss(0, 1) for _ in range(3)])
        d = V((d.x, abs(d.y) + .25, d.z - .5)).normalized()
        flower(plants, (x + d.x * r * 1.02, y + r * .42 + d.y * r * .8, z + d.z * r * 1.02), r * random.uniform(.2, .3), up=d, tint=random.choice(MAGENTA))

count, tries = {"cypress": 0, "bush": 0, "tuft": 0}, 0
want = {"cypress": 62, "bush": 96, "tuft": 700}
while any(count[k] < want[k] for k in want) and tries < 40000:
    tries += 1
    kind = random.choices(list(want), (1, 2, 8))[0]
    if count[kind] >= want[kind]:
        continue
    x, z = random.uniform(-16, 68), random.uniform(362, 448)
    h, w = ground_at(x, z), inside_at(x, z)
    steep = max(abs(ground_at(x + .5, z) - h), abs(ground_at(x, z + .5) - h))
    if h < 1.7 or steep > (.5 if kind != "tuft" else .7) or any(near_rect(x, z, r, .9) for r in (land.YARD, land.SEA_COURT, land.STEPS)):
        continue
    if any(near_rect(x, z, (cx - a / 2, cx + a / 2, cz - b / 2, cz + b / 2), -.8) for cx, cz, a, b, _ in land.TERRACES):
        continue
    if kind == "tuft":
        if w > -.1 and random.random() > .15:
            continue
        tuft(plants, (x, h - .03, z), random.uniform(.22, .5), random.choice((5, 6, 7)), tints=(TURF[1], TURF[2]))
    elif kind == "bush":
        r = random.uniform(.45, .95)
        if w > -r - .1 or hides(x, z, h + r * 1.1):
            continue
        bush(x, z, r, random.choice((0, 9, 16, 22)))
    else:
        tall = random.uniform(2.6, 5.2)
        if w > -1.2 or hides(x, z, h + tall):
            continue
        cypress(x, z, tall)
    count[kind] += 1

# Left on the sand by the tide: wrack, driftwood, shells.
for _ in range(60):
    x, z = random.choice(((random.uniform(35, 42), random.uniform(384.5, 391.5)), (random.uniform(50, 62.5), random.uniform(382, 394)), (random.uniform(52.5, 61.5), random.uniform(403.5, 411.5))))
    if inside_at(x, z) < .15 or ground_at(x, z) > .95:
        continue
    y, kind = ground_at(x, z), random.random()
    if kind < .3 and inside_at(x, z) < 1.4:
        a, long = random.uniform(0, 3), random.uniform(.5, 1.3)
        tube(stones, (x - cos(a) * long / 2, y + .05, z - sin(a) * long / 2), (x + cos(a) * long / 2, y + .07, z + sin(a) * long / 2), .07, .045, lin("b9a48c"), n=6, bevel=.01, ao=.1)
    elif kind < .65:
        r = random.uniform(.12, .3)
        hull(stones, [V((x + cos(t) * r * random.uniform(.5, 1.3), y + .015, z + sin(t) * r * random.uniform(.5, 1.3))) for t in np.arange(0, 6.2, .9)] + [V((x, y + .04, z))], WEED.lerp(OCHRE, .25), bevel=0, ao=0)
    else:
        for _ in range(4):
            lump(stones, (x + random.uniform(-.4, .4), y + .02, z + random.uniform(-.4, .4)), random.uniform(.04, .09), random.choice((WHITE * .93, lin("e8b9a0"), lin("d9c4d6"))), squash=.5, n=4, bevel=0, ao=0)

# ---- the sea -----------------------------------------------------------------------------------------------------------------------------

SHALLOW, CLEAR, OPEN_, DEEP = lin("8fdcd2"), lin("4fb9c4"), lin("2f8fb8"), lin("2673a4")
xs, zs = spread((-20, 0, 2.5), (0, 78, 1), (78, 130, 6), (130, 230, 25)), spread((336, 448, 1), (448, 500, 5), (500, 640, 28))
x, z = np.meshgrid(xs, zs)
rng = np.random.default_rng(7)
near = (x > 1) & (x < 77) & (z > 343) & (z < 446)
x, z = x + np.where(near, rng.uniform(-.3, .3, x.shape), 0), z + np.where(near, rng.uniform(-.3, .3, x.shape), 0)
depth, swell = SEA - height(np.clip(x, -46, 79), np.clip(z, 340, 493)), rough(x, z, 9, 91)
depth = np.where(x > 78, 2.2, depth)

# How far each place is from land, up to 14 m.
dry = height(*np.meshgrid(np.arange(-46, 94, 1.), np.arange(334, 494, 1.))) > SEA - .15
away = np.where(dry, 0., 99.)
for _ in range(14):
    for axis, by, far in ((0, 1, 1), (0, -1, 1), (1, 1, 1), (1, -1, 1)):
        away = np.minimum(away, np.roll(away, by, axis) + far)
    for by in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        away = np.minimum(away, np.roll(away, by, (0, 1)) + 1.41)

def water(k, i):
    d = min(14, away[int(min(max(z[k, i] - 334, 0), 159)), int(min(max(x[k, i] + 46, 0), 139))]) if x[k, i] < 93 and z[k, i] < 493 else 14
    d = d * .42 + swell[k, i] * .5
    return SHALLOW.lerp(CLEAR, max(0, min(1, (d - .35) / .9))).lerp(OPEN_, max(0, min(1, (d - 1.5) / 1.7 + swell[k, i] * .3))).lerp(DEEP, max(0, min(1, (z[k, i] - 455) / 90 + (x[k, i] - 66) / 60)))
points = [V((x[k, i], SEA, z[k, i])) for k in range(len(zs)) for i in range(len(xs))]
faces, colors = [], []
for k in range(len(zs) - 1):
    for i in range(len(xs) - 1):
        ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
        if min(depth[q] for q in ring) < -2.5:
            continue
        tone = random.uniform(.985, 1.015)
        faces.append([q[0] * len(xs) + q[1] for q in ring])
        colors.append([water(*q) * tone for q in ring])
sea.add(points, faces, colors)

# Foam: a broken white line where the sea meets the land, a fainter one further out, and a few crests.
fx, fz = np.arange(0, 78, .5), np.arange(343, 447, .5)
mx, mz = np.meshgrid(fx, fz)
bottom = height(mx, mz)
for level, wide, keep, y in ((SEA + .05, .42, .93, .035), (SEA - .75, .2, .5, .025), (SEA - 1.35, .13, .28, .02)):
    for a, b in contour(bottom - level, fx, fz):
        mid = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
        if noise.noise(V((mid[0] * .4, level, mid[1] * .4))) * .5 + .5 > keep:
            continue
        d = V((b[0] - a[0], 0, b[1] - a[1]))
        if d.length < 1e-3:
            continue
        a_, b_, side = V((a[0], SEA + y, a[1])) - d * .08, V((b[0], SEA + y, b[1])) + d * .08, V((-d.z, 0, d.x)).normalized() * wide * random.uniform(.6, 1.2)
        sea.add([a_ - side, b_ - side, b_ + side, a_ + side], [[0, 1, 2, 3], [3, 2, 1, 0]], [FOAM, FOAM])
for _ in range(260):
    x, z = random.uniform(2, 110), random.uniform(345, 520)
    if x < 78 and z < 492 and ground_at(x, z) > SEA - .8:
        continue
    a, w = random.uniform(.6, 2.2), random.uniform(.03, .07)
    sea.add([V((x + p * a, SEA + .03, z + q * w + p * .1)) for p, q in ((-1, 0), (0, 1), (1, 0), (0, -1))], [[0, 1, 2, 3], [3, 2, 1, 0]], [FOAM.lerp(CLEAR, .25)] * 2)

# ---- out ------------------------------------------------------------------------------------------------------------------------------------

modules = [ground, cliffs, stones, houses, plants, sea, rail]
print("[land]", digest(modules), {m.name: m.tris() for m in modules}, count)
objects = export(ROOT / "FBX", modules)
objects["SL_Rail"].hide_render = objects["SL_Rail"].hide_viewport = True
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "SaltcoastLand.blend"), compress=True)

if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    preview(out, (painted, leafy, sea_mat), material("none", "4a9aa4"), [])
    bpy.data.lights["Sun"].energy = 3.1
    cam = bpy.context.scene.camera
    for name, x, y, z, pitch, back in (("01-gate", 12, .75, 375, 50, 17), ("02-climb", 9, 2.5, 385, 50, 17), ("03-lookout", 18, 4.2, 395, 50, 18), ("04-vista", 19, 5.5, 402, 24, 26), ("05-down", 31, 2.5, 391, 50, 17),
                                       ("06-strand", 40, .75, 388, 50, 18), ("07-islet", 56, .75, 388, 50, 19), ("08-channel", 57, .5, 399, 50, 18), ("09-refuge", 56, .75, 408, 50, 18), ("10-shelf", 40, 4, 414, 50, 18),
                                       ("11-terrace", 25, 5.5, 418, 50, 18), ("12-court", 24.5, 6.5, 430, 50, 21), ("13-yard", 12, .75, 364, 50, 18), ("20-whole", 32, 0, 400, 42, 95), ("21-from-east", 34, 0, 402, 30, 70)):
        a = radians(pitch)
        cam.location = V((-x, -z, y)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        bpy.context.scene.render.filepath = str(out / f"{name}.png")
        bpy.ops.render.render(write_still=True)
