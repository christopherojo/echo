"""Claude's Buried Pass: Highmarch's tangled zone behind the keep, as one sculpted land (docs/DECISIONS.md D51), with the Ram's court.

Modelled toward docs/gameplay/highmarch/02-ram.png and docs/splashart/15-highmarch-tangle.png: a violet evening over snow, a
convoy an avalanche buried and the network lifts out again, a round paved court on arches over the cloud, towers that hang upside down.
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
The shape of the ground is in land.py; rock, roads, walls and pines are ../highland.py's. Nothing of ChatGPT's Pass is used.

Coordinates are Unity's own (x east, y up, z north, metres) and every module is placed at the origin:
  BP_Land    the ground, and what players stand on     BP_Cliff   rock broken from it, snow heaps
  BP_Stone   paving, walls, the keep's wall, the arch  BP_Plants  pines, banners       BP_Light  lanterns, lit windows, gold inlay
  BP_Far     the country beyond, the hanging towers    BP_Sky     the sky              BP_Cloud  cloud in the gorge
  BP_Glow    memory panes, light in the snow           BP_Rail    never shown: the edge of the walkable ground, as collision
Pieces that move have their own origin: BP_Wagon (its bed at 0, facing +z), BP_Wall and BP_Rubble (a court wall, whole and broken,
lying east and west), BP_Lump (a lump of the avalanche, 2 m wide), BP_Bars (the arch's grating). places.json says where they go,
which boxes are solid, and how the gale road runs.
"""
import json
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
from highland import *
import highland
import land
from land import DOOR, HOLLOW, BREAK, LEE, COURT, ARCH, MIDDLE, RADIUS, NORTH, walk, height, far_height, slide_at

random.seed(71)
mats = {n: material("BP_" + n, "ffffff") for n in ("painted", "leafy", "light", "far", "sky", "cloud", "glow", "unseen")}
ground, cliffs, stones = Module("BP_Land", mats["painted"]), Module("BP_Cliff", mats["painted"]), Module("BP_Stone", mats["painted"])
plants, lights, far = Module("BP_Plants", mats["leafy"]), Module("BP_Light", mats["light"]), Module("BP_Far", mats["far"])
sky, clouds, rail, glows = Soft("BP_Sky", mats["sky"]), Soft("BP_Cloud", mats["cloud"]), Module("BP_Rail", mats["unseen"]), Module("BP_Glow", mats["glow"])
PLACES = {"solids": []}
def solid(x, y, z, w, h, d, yaw=0.):
    """Something nobody walks through: a box that stands on y."""
    PLACES["solids"].append({"at": [round(float(k), 3) for k in (x, y + h / 2, z)], "size": [round(float(k), 3) for k in (w, h, d)], "yaw": round(float(yaw), 2)})

near = Survey(-60, 90, -40, NORTH + 3)
INSIDE, PATH = walk(near.x, near.z)
GROUND, SLIDE = height(near.x, near.z), slide_at(near.x, near.z)
PATCH, FINE = rough(near.x, near.z, 6, 173), rough(near.x, near.z, 1.4, 177, 2)
at_ = lambda field: (lambda x, z: near.at(field, x, z))
inside_at, path_at, ground_at, patch_at, fine_at, snowy_at = (at_(f) for f in (INSIDE, PATH, GROUND, PATCH, FINE, SLIDE))
PAVED = [curve(n) for n in (land.DESCENT, land.CAUSEWAY, land.ONWARD)]
def paved(x, z):
    """How far inside the built road, rather than the trodden snow, a place is."""
    d = trail(x, z, PAVED)[0]
    for i in (0, 4, 5):
        d = np.maximum(d, land.level_in(x, z, "disc", land.LEVELS[i][1]))
    return d
BUILT = paved(near.x, near.z)
built_at = at_(BUILT)
RUTS = land.GALE[0][3] - trail(near.x, near.z, [curve(land.GALE)])[0]      # how far from the middle of the gale road
rut_at = at_(RUTS)
STRUCTURES = [(-20, -5.6, -4, 8)]
free = lambda x, z, by=0.: not any(near_rect(x, z, r, by) for r in STRUCTURES)

# The light of a violet evening: the far air and the clouds take it, and the snow a little of it.
AIR, VIOLET, PALE = lin("b3a9e2"), lin("a874ff"), lin("e0ccff")
def aired(c, x, z):
    d = math.hypot(x - 15, z - 40)
    return c.lerp(AIR, 1 - math.exp(-max(0, d - 90) / 330))
highland.MIST, highland.SNOW_BLUE = lin("b8b2ea"), lin("a5a4e2")
highland.CRIMSON, highland.CRIMSON_DARK = lin("6f4fa6"), lin("43306f")       # the cloth here has turned violet
settle(inside_at=inside_at, path_at=path_at, ground_at=ground_at, patch_at=patch_at, fine_at=fine_at, built_at=built_at, free=free, aired=aired, near=near,
       cliffs=cliffs, stones=stones, plants=plants, lights=lights, far=far, clouds=clouds)
bedrock, distant, SNOW_BLUE = highland.bedrock, highland.distant, highland.SNOW_BLUE
is_open = lambda x, z: snowy_at(x, z) < .3

# ---- the ground --------------------------------------------------------------------------------------------------------------

def lay_ground():
    xs, zs = spread((-60, -26, 1.75), (-26, 62, .5), (62, 90, 1.75)), spread((-40, -12, 1.75), (-12, 172, .5), (172, NORTH + 2, 1))
    x, z = np.meshgrid(xs, zs)
    inside, _ = walk(x, z)
    step = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    loose, rng = np.where(inside < -.7, .3, 0) * step, np.random.default_rng(71)
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    y, (inside, _), built, slide = height(x.ravel(), z.ravel()).reshape(x.shape), walk(x, z), paved(x, z), slide_at(x, z)
    n, m, index, points, faces, colors = len(xs), len(zs), {}, [], [], []
    def corner(k, i):
        if (k, i) not in index:
            index[k, i] = len(points)
            points.append(V((x[k, i], y[k, i], z[k, i])))
        return index[k, i]
    # Precompute smooth grid normals so rock/snow transitions never checkerboard across alternating jittered triangles.
    dy_z, dy_x = np.gradient(y)
    dx_x = np.maximum(np.abs(np.gradient(x, axis=1)), 1e-4)
    dz_z = np.maximum(np.abs(np.gradient(z, axis=0)), 1e-4)
    smooth_up = 1.0 / np.sqrt(1.0 + (dy_x / dx_x) ** 2 + (dy_z / dz_z) ** 2)

    def paint(k, i, up, tone):
        px, py, pz, w = x[k, i], y[k, i], z[k, i], inside[k, i]
        bit = fine_at(px, pz)
        s_up = float(smooth_up[k, i])
        c = snow_at(px, pz, py)
        if w < .1 and slide[k, i] < .4:
            rock_blend = clamp((.74 - s_up) / .24)
            if rock_blend > 0:
                c = c.lerp(rock_at(px, py, pz, bit), rock_blend)
            if rock_blend >= .99:
                return c * tone
        if slide[k, i] > .1 and w < 0:
            # Violet light in the furrows of the snow that climbs.
            vein = clamp(1.6 * (noise.noise(V((px * .55, pz * .07, 3))) - .18)) * slide[k, i]
            c = c.lerp(PALE, clamp(vein * 1.6)).lerp(VIOLET, clamp((vein - .35) * 1.1, 0, .55))
        trod = clamp((w - .2 + bit * .5) / 1.1)
        if built[k, i] > w - .3:
            c = c.lerp(GROUT.lerp(PACKED, clamp(.45 + bit * .8 + patch_at(px, pz) * .6)), clamp((w - .1 + bit * .3) / .7))
        else:
            c = c.lerp(PACKED, trod * .85)
            if w > .2:
                # Ripples the wind has drawn across the snow, and the ruts of the wagons that came this way.
                ripple = clamp(2.4 * (noise.noise(V((px * .55, pz * 2.1, 9))) - .12))
                c = c.lerp(SNOW, ripple * .55)
                rut = clamp(1.3 - abs(rut_at(px, pz) - 1.25) / .3) * clamp(.75 + bit * 1.4)
                c = c.lerp(SNOW_BLUE * .62, rut * .6)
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

gx, gz = np.arange(-24, 62, .25), np.arange(-10, 172, .25)
EDGE = contour(walk(*np.meshgrid(gx, gz))[0] + .06, gx, gz)
for a, b in EDGE:
    low = min(path_at(*a), path_at(*b))
    points = [V((p[0], low + h, p[1])) for p in (a, b) for h in (-1.4, 4.2)]
    rail.add(points, [[0, 1, 3, 2]], [WHITE])
    rail.add(points, [[2, 3, 1, 0]], [WHITE])

# ---- cliffs, fallen blocks, heaped snow ---------------------------------------------------------------------------------------

crags(-46, 80, -26, NORTH, -15., 46, height, ground_at, inside_at, is_open, bedrock)
placed, tries = 0, 0
while placed < 130 and tries < 20000:
    tries += 1
    x, z = random.uniform(-34, 62), random.uniform(-16, 172)
    h, w = ground_at(x, z), inside_at(x, z)
    r = random.uniform(.35, 1.) if random.random() < .75 else random.uniform(1.1, 2.)
    if h < -11 or w > -r - .1 or not free(x, z, r) or hides(x, z, h + r * 1.2) or max(abs(ground_at(x + 1, z) - h), abs(ground_at(x, z + 1) - h)) > 1.1:
        continue
    rock((x, h + r * .25, z), (r * 2, r * random.uniform(1.4, 2.2), r * random.uniform(1.4, 2)), random.uniform(0, 180), random.uniform(-14, 14), random.uniform(-14, 14), n=12, bevel=.05)
    placed += 1

# In the hollow: boulders to put between yourself and a Ramkin.
for x, z, w, tall, yaw in ((29.4, 27.4, 2.4, 1.7, 20), (37.4, 31.4, 2.7, 1.9, -30), (31.6, 34.6, 1.9, 1.5, 70)):
    rock((x, HOLLOW + tall * .38, z), (w, tall * 1.3, w * .8), yaw, n=18, bevel=.06)
    drift(x + .3, z - .5, w * .7, .4, HOLLOW)
    solid(x, HOLLOW - .2, z, w * .86, tall + .3, w * .68, yaw)

# ---- paving: the road, the court's rings, gold let into them --------------------------------------------------------------------

road([(-7.4, -5), (7.4, -5), (7.4, 9.4), (-7.4, 9.4)], .3, (.8, 2.2))
road([(-5, 159), (5, 159), (5, 169), (-5, 169)], .2, (.7, 1.8), keep=-.6)
for nodes in (land.DESCENT, land.CAUSEWAY, land.ONWARD):
    line, k = curve(nodes), 0
    while k < len(line) - 5:
        a, b, after = line[k], line[k + 3], line[k + 4]
        road([beside(a, line[k + 1], a[3] * .95, 1), beside(b, after, b[3] * .95, 1), beside(b, after, b[3] * .95, -1), beside(a, line[k + 1], a[3] * .95, -1)], math.atan2(b[1] - a[1], b[0] - a[0]), (.6, 1.7), keep=-.5)
        k += 3

CX, CZ = MIDDLE
TAWNY = [lin(h) for h in ("a3969a", "948a95", "b1a5a3", "8a8193", "a99d9b")]
def ring_stones(r0, r1, count, tints, keep=-9., lift=0.):
    """One course of the court's floor: stones cut to a circle."""
    turn_ = random.uniform(0, 1)
    for i in range(count):
        a, b = (2 * pi * (i + turn_ + e) / count for e in (.012 * 8 / r1, 1 - .012 * 8 / r1))
        m = (a + b) / 2
        x, z = CX + cos(m) * (r0 + r1) / 2, CZ + sin(m) * (r0 + r1) / 2
        if noise.noise(V((x * .33, 7, z * .33))) < keep:
            continue
        up = random.uniform(.012, .028) + lift
        loop = [(CX + cos(t) * r, CZ + sin(t) * r) for r, t in ((r0 + .025, a), (r1 - .025, a), (r1 - .025, m), (r1 - .025, b), (r0 + .025, b))]
        blown = clamp(.25 + patch_at(x, z) * .9 + fine_at(x, z) * .5 + (math.hypot(x - CX, z - CZ) - 13.5) * .16, 0, .85)
        hull(stones, [V((p, COURT + h, q)) for p, q in loop for h in (up, -.12)], random.choice(tints).lerp(SNOW, blown), bevel=.025, ao=.06, jitter=.05)
r = 1.
hull(stones, [V((CX + cos(t) * r, COURT + h, CZ + sin(t) * r)) for t in np.linspace(0, 2 * pi, 17)[:-1] for h in (.02, -.12)], TAWNY[2], bevel=.03, ao=.05)
while r < RADIUS - .3:
    band_ = r in (4.,) or abs(r - 10.6) < .01
    wide = min(.55 if abs(r - 4.) < .02 or abs(r - 10.55) < .02 else random.choice((1.2, 1.35, 1.5)), RADIUS - .2 - r)
    if r < 4. < r + wide:
        wide = 4. - r
    elif r < 10.55 < r + wide:
        wide = 10.55 - r
    ring_stones(r, r + wide, max(8, int(2 * pi * (r + wide / 2) / random.uniform(1.2, 1.6))), TAWNY if wide > .56 else [lin("6f6784"), lin("7a718c")])
    r += wide
def gold(points):
    """A strip of gold in the floor. Only its top: a second side below would draw its dark outline over it."""
    up = (points[1] - points[0]).cross(points[2] - points[0]).y > 0
    stones.add(points, [[0, 1, 2, 3] if up else [3, 2, 1, 0]], [GOLD_LIT])
def inlaid(r, wide=.07, gaps=.12):
    """A line of gold let into the floor, broken here and there."""
    n = int(r * 9)
    for i in range(n):
        a, b = 2 * pi * i / n, 2 * pi * (i + 1) / n
        if noise.noise(V((cos(a) * 2.4, r, sin(a) * 2.4))) < gaps - .5:
            continue
        gold([V((CX + cos(t) * q, COURT + .036, CZ + sin(t) * q)) for q, t in ((r - wide, a), (r + wide, a), (r + wide, b), (r - wide, b))])
for r in (4.08, 4.48, 10.63, 11.03, 15.6):
    inlaid(r)
for k in range(12):
    # Hours, like a clock's: strokes between the two inner rings, and small circles on the outer one.
    a = 2 * pi * k / 12
    d, s = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a)))
    m = V((CX, COURT + .036, CZ))
    long = 1.5 if k % 3 == 0 else .7
    gold([m + d * 4.75 - s * .06, m + d * 4.75 + s * .06, m + d * (4.75 + long) + s * .06, m + d * (4.75 + long) - s * .06])
    c = m + d * 10.83
    for i in range(12):
        p, q = 2 * pi * i / 12, 2 * pi * (i + 1) / 12
        gold([c + d * cos(t) * u + s * sin(t) * u for u, t in ((.3, p), (.4, p), (.4, q), (.3, q))])

# ---- walls ---------------------------------------------------------------------------------------------------------------------

masonry(circle(0, 2, 7.4), 8, gap=4.6)
for nodes in (land.DESCENT, land.CAUSEWAY, land.ONWARD):
    for line in sides(nodes):
        masonry(line, 9 if nodes is land.CAUSEWAY else 6, gap=4.8)
masonry(circle(CX, CZ, RADIUS), 11, parapet=.72, gap=4.45)
masonry(circle(0, 164, 5), 5, gap=4.)

def arcade(cx, cz, r, first, last, top, low, bays, deep=1.6):
    """Tall arches that carry the court's rim over the cloud."""
    for i in range(bays + 1):
        a = radians(first + (last - first) * i / bays)
        p = V((cx + cos(a) * r, 0, cz + sin(a) * r))
        for k in range(int((top - low) / 1.5)):
            y = low + k * 1.5
            stone(stones, (p.x, y + .75, p.z), (deep * (1.14 if k == 0 else 1), 1.49, 1.5), -degrees(a), rough=.05, chips=2, tint=random.choice(MASON).lerp(DEEP, clamp(.5 - k * .06)), bevel=.06)
        if i < bays:
            b = radians(first + (last - first) * (i + 1) / bays)
            q = V((cx + cos(b) * r, 0, cz + sin(b) * r))
            half, mid, d = (q - p).length / 2 - .7, (p + q) / 2, (q - p).normalized()
            n = V((cos((a + b) / 2), 0, sin((a + b) / 2)))
            for t in np.linspace(.12, pi - .12, 9):
                c = mid + d * cos(t) * half + V((0, top - 1.1 - half + sin(t) * half, 0)) + n * .1
                stone(stones, (c.x, c.y, c.z), (.62, .9, deep * .92), degrees(math.atan2(-d.z, d.x)), rough=.03, chips=1, tint=random.choice(MASON), roll=degrees(t) - 90, bevel=.05)
            stone(stones, (mid.x, top - .35, mid.z), ((q - p).length, .7, deep), degrees(math.atan2(-d.z, d.x)), rough=.04, chips=2, tint=random.choice(MASON), bevel=.05)
arcade(CX, CZ, RADIUS + 1.5, 196, 344, COURT - 5.2, -11, 13)

# The keep's wall, in the west: the back door they came out of.
BX = -8.4
for k in range(13):
    y, z = DOOR + k * .72, -4.6
    while z < 8.6:
        wide = random.uniform(.9, 1.7)
        zz = z + wide / 2
        dz, dy = abs(zz - 2), y + .36 - 2.5
        z += wide
        if dz < 1.75 and dy < 0 or dy >= 0 and math.hypot(dz, dy) < 1.75:
            continue
        stone(stones, (BX - .5, y + .36, zz), (1.1, .71, wide * .985), rough=.04, chips=random.choice((0, 1, 2)), tint=random.choice(MASON), bevel=.05, ao=.18)
for t in np.linspace(0, pi, 11):
    stone(stones, (BX + .1, 2.5 + sin(t) * 1.95, 2 + cos(t) * 1.95), (.8, .62, .5), rough=.02, chips=1, tint=MASON[2], pitch=degrees(t), bevel=.05)
for dz in (-1.95, 1.95):
    for k in range(4):
        stone(stones, (BX + .1, .34 + k * .66, 2 + dz), (.8, .65, .52), rough=.02, chips=1, tint=MASON[(k + 1) % 5], bevel=.05)
box(stones, (BX - .75, 1.7, 2), (.3, 3.6, 3.7), tint=lin("3a2c3c"), bevel=.03)
for dz in (-1.2, -.4, .4, 1.2):
    box(stones, (BX - .55, 1.7, 2 + dz), (.14, 3.3, .7), tint=random.choice(TIMBER), bevel=.03)
for y in (.8, 2.4):
    box(stones, (BX - .46, y, 2), (.1, .2, 3.1), tint=GOLD, bevel=.03)
roof(stones, (BX - 3.6, DOOR + 9.3, 2), 7, 12.4, 3., 1.3, .5, 1.2)
for k in range(5):
    box(lights, (BX + .07, 6.3, -2.6 + k * 2.3), (.1, 1.2, .56), tint=LAMP, bevel=0, ao=0, jitter=0)
for sz in (-2.9, 6.9):
    for k in range(17):
        stone(stones, (BX - .1, .3 + k * .62, sz), (1.7, .61, 1.7), rough=.04, chips=2, tint=random.choice(MASON), bevel=.06)
    roof(stones, (BX - .1, 10.8, sz), 1.9, 1.9, 1.5, .7, .3, .2, steps_=5)
solid(BX - 1.2, -.5, 2, 2.6, 9, 13)
for x, z in ((-5.6, -2.6), (-5.6, 6.6)):
    lamp(x, DOOR, z, 1.2)

def arch_gate(x, y, z, half, tall, yaw=0.):
    """Highmarch's round arch, gold along its edge, with the network's line running up it."""
    put, ang = frame((x, y, z), yaw), yaw
    for e in (-1, 1):
        for k in range(int(tall / .7)):
            stone(stones, put(V((e * (half + .75), .35 + k * .7, 0))), (1.5, .69, 1.5), ang, rough=.04, chips=2, tint=random.choice(MASON), bevel=.06)
        tube(stones, put(V((e * (half + .75), .2, -.78))), put(V((e * (half + .75), tall * .7, -.78))), .06, .06, GOLD_LIT, n=5, bevel=0, ao=0)
        tube(stones, put(V((e * (half + .75), tall * .7, -.78))), put(V((e * (half + .35), tall * .86, -.78))), .06, .06, GOLD_LIT, n=5, bevel=0, ao=0)
        lump(stones, put(V((e * (half + .75), tall * .7, -.8))), .16, GOLD_LIT, squash=1, n=8, bevel=0, ao=0)
    n = 15
    for i in range(n):
        t = pi * (i + .5) / n
        c = put(V((cos(t) * (half + .75), tall + sin(t) * (half + .75), 0)))
        stone(stones, c, (pi * (half + .75) / n * 1.06, 1.5, 1.4), ang, rough=.03, chips=1, tint=random.choice(MASON), roll=degrees(t) - 90, bevel=.05)
    for i in range(24):
        a, b = pi * i / 24, pi * (i + 1) / 24
        tube(stones, put(V((cos(a) * (half + .12), tall + sin(a) * (half + .12), -.66))), put(V((cos(b) * (half + .12), tall + sin(b) * (half + .12), -.66))), .09, .09, GOLD_LIT, n=6, bevel=0, ao=0)
    for e in (-1, 1):
        q = put(V((e * (half + .75), 0, 0)))
        solid(q[0], y - .2, q[2], 1.5, tall + 2, 1.5, yaw)
arch_gate(0, ARCH, 167.6, 2.3, 4.2)
arch_gate(CX, COURT, 119.4, 2.7, 3.2)
bars = Module("BP_Bars", mats["painted"])
for k in range(7):
    x = -2.1 + k * .7
    tube(bars, (x, 0, 0), (x, 5.4 if abs(x) < 1.5 else 4.6, 0), .07, .07, IRON, n=6, bevel=0)
for y in (1.2, 2.8, 4.3):
    tube(bars, (-2.3, y, 0), (2.3, y, 0), .06, .06, GOLD, n=6, bevel=0)

# ---- the court's low walls, whole and broken --------------------------------------------------------------------------------------

def low_wall(module, broken_):
    """An arcade 5.4 m long and 1.7 m high. Broken, its foot is left standing among its stones."""
    for i in range(5):
        x, end = -2.4 + i * 1.2, i in (0, 4)
        rows = (1 if i in (1, 3) else 2 if end else 0) if broken_ else 4
        for k in range(rows):
            stone(module, (x, .2 + k * .4, 0), (.62 if end else .44, .39, .95 if end else .8), random.uniform(-1.5, 1.5), rough=.04, chips=2, tint=random.choice(MASON), bevel=.05)
    if not broken_:
        for i in range(4):
            c = -1.8 + i * 1.2
            for t in np.linspace(.3, pi - .3, 5):
                stone(module, (c + cos(t) * .46, .95 + sin(t) * .46, 0), (.34, .4, .78), rough=.03, chips=1, tint=random.choice(MASON), roll=degrees(t) - 90, bevel=.04)
        x = -2.7
        while x < 2.65:
            wide = min(random.uniform(.7, 1.2), 2.7 - x)
            stone(module, (x + wide / 2, 1.66, 0), (wide * .98, .3, .98), rough=.035, chips=2, tint=random.choice(MASON), bevel=.05)
            stone(module, (x + wide / 2, 1.86, 0), (wide, .16, .9), rough=.04, chips=1, tint=SNOW.lerp(SNOW_BLUE, random.uniform(0, .3)), bevel=.05, ao=.1)
            x += wide
        for x in (-2.4, 0, 2.4):
            tube(module, (x, .2, -.5), (x, 1.5, -.5), .035, .035, GOLD_LIT, n=5, bevel=0, ao=0)
            lump(module, (x, 1.15, -.5), .1, GOLD_LIT, squash=1, n=8, bevel=0, ao=0)
    for k in range(26 if broken_ else 7):
        x, z = random.uniform(-3, 3), random.gauss(0, .75) if broken_ else random.choice((-1, 1)) * random.uniform(.55, .85)
        s = random.uniform(.24, .56) if broken_ else random.uniform(.16, .3)
        stone(module, (x, s * .28, z), (s * 1.3, s * .8, s), random.uniform(0, 180), rough=.05, chips=2, tint=random.choice(MASON), pitch=random.uniform(-16, 16), roll=random.uniform(-16, 16), bevel=.04)
        if k % 3 == 0:
            lump(module, (x + .2, .04, z - .1), s * .9, SNOW, squash=.4, n=8, bevel=0, ao=.12)
whole, rubble = Module("BP_Wall", mats["painted"]), Module("BP_Rubble", mats["painted"])
low_wall(whole, False); low_wall(rubble, True)
PLACES["walls"] = [{"at": [x, COURT, z], "half": half, "yaw": yaw} for (x, z), half, yaw in land.WALLS]

# ---- the convoy --------------------------------------------------------------------------------------------------------------------

wagon = Module("BP_Wagon", mats["painted"])
BODY, PLANK = lin("4a3b52"), [lin(h) for h in ("6a5266", "5c4659", "755c6c")]
def build_wagon():
    """Highmarch's freight wagon: dark timber, gold straps, a sun on its side, four wheels, a snowed-over load."""
    m = wagon
    for k in range(5):
        for sx in (-1, 1):
            box(m, (sx * 1.02, .95 + k * .27, 0), (.12, .26, 3.5), tint=random.choice(PLANK), bevel=.02)
    for sz in (-1, 1):
        for k in range(5):
            box(m, (0, .95 + k * .27, sz * 1.75), (2.1, .26, .12), tint=random.choice(PLANK), bevel=.02)
    box(m, (0, .78, 0), (2.2, .16, 3.8), tint=BODY, bevel=.03)
    for z in (-1.75, -.6, .6, 1.75):
        for sx in (-1, 1):
            box(m, (sx * 1.1, 1.5, z), (.08, 1.5, .16), tint=GOLD, bevel=.02)
    for sx in (-1, 1):
        box(m, (sx * 1.1, 2.24, 0), (.12, .12, 3.7), tint=GOLD, bevel=.02)
        c = V((sx * 1.12, 1.5, 0))
        tube(m, c, c + V((sx * .06, 0, 0)), .42, .42, GOLD_LIT, n=16, bevel=.01)
        for j in range(8):
            a = pi * j / 4
            tube(m, c + V((sx * .05, cos(a) * .42, sin(a) * .42)), c + V((sx * .05, cos(a) * .62, sin(a) * .62)), .05, .012, GOLD_LIT, n=5, bevel=0, ao=0)
        for z in (-1.2, 1.2):
            tube(m, (sx * 1.14, .62, z), (sx * 1.34, .62, z), .62, .62, BODY, n=16, bevel=.02)
            tube(m, (sx * 1.16, .62, z), (sx * 1.38, .62, z), .5, .5, PLANK[0], n=16, bevel=.02)
            tube(m, (sx * 1.3, .62, z), (sx * 1.44, .62, z), .15, .13, GOLD, n=10, bevel=.02)
            for j in range(8):
                a = pi * j / 4 + .2
                tube(m, (sx * 1.39, .62 + cos(a) * .12, z + sin(a) * .12), (sx * 1.39, .62 + cos(a) * .52, z + sin(a) * .52), .045, .04, GOLD * .8, n=5, bevel=0, ao=0)
    for x, y, z, w, h, d in ((-.35, 2.35, -.8, 1.1, .7, 1.3), (.45, 2.25, .5, .9, .6, 1.4), (-.45, 2.2, .9, .8, .5, 1.)):
        box(m, (x, y, z), (w, h, d), random.uniform(-9, 9), tint=random.choice(TIMBER), bevel=.04)
        box(m, (x, y, z), (w * 1.03, h * 1.03, .12), tint=GOLD * .8, bevel=.01)
    lump(m, (0, 2.62, -.2), 1.1, SNOW, squash=.3, n=14, bevel=0, ao=.15)
    lump(m, (.3, 2.5, 1.1), .7, SNOW, squash=.3, n=12, bevel=0, ao=.15)
    tube(m, (-.95, 2.2, -1.7), (-.95, 4.2, -1.7), .05, .04, TIMBER[0], n=6, bevel=0)
    flag_ = [[V((-.95 - 1.15 * t, 4.1 - e * (.62 - .3 * t) - .12 * sin(t * 5), -1.7 + .14 * sin(t * 6))) for e in (0, 1)] for t in np.linspace(0, 1, 7)]
    for turn_ in (1, -1):
        sheet(m, flag_, lambda p: highland.CRIMSON * (.95 if turn_ > 0 else .75), lambda c: V((0, 0, -turn_)))
build_wagon()

def sunken(x, z, yaw, pitch, roll, sink, y=None):
    """A wagon the snow still holds, drawn into the land."""
    y = ground_at(x, z) if y is None else y
    put = frame((x, y - sink, z), yaw, pitch, roll)
    stones.add([put(V(v)) for v in wagon.verts], wagon.faces, wagon.colors)
    if inside_at(x, z) > -2:
        solid(x, y - .4, z, 2.4, 2.9 - sink, 3.8, yaw)
sunken(25.6, 33.6, 62, 5, -12, .55, HOLLOW)
sunken(38.6, 25.4, -36, -7, 9, .45, HOLLOW)
for x, z, yaw, pitch, roll, sink in ((13, 72, 20, -18, 14, .9), (19, 62, -34, -14, -16, 1.1), (24, 80, 8, -20, 12, 1.), (17, 156.6, 16, -24, 10, .8), (36, 159, -12, -30, -9, 1.), (47, 163, 22, -26, 16, .9), (26, 168, 5, -30, -14, 1.2)):
    sunken(x, z, yaw, pitch, roll, sink)

# Along the gale road: marker poles with torn streamers that all blow one way, and what the wagons lost.
gale = curve(land.GALE)
for k in range(6, len(gale) - 4, 9):
    a, b = gale[k], gale[k + 1]
    for side in ((1, -1) if k % 2 else (-1,)):
        x, z = beside(a, b, a[3] + .3, side)[:2]
        if snowy_at(x, z) > .95:
            continue
        y, lean = path_at(x, z), V((-(b[0] - a[0]), 0, -(b[1] - a[1]))).normalized()
        top = V((x, y + 2.7, z)) + lean * .35
        tube(stones, (x, y - .5, z), top, .075, .055, random.choice(TIMBER), n=6, bevel=0)
        lump(stones, (x, y + .02, z), .42, SNOW, squash=.5, n=9, bevel=0, ao=.12)
        rows = [[top + lean * (1.9 * t) + V((0, -.12 - .5 * t * t - e * .34 * (1 - .6 * t) + .1 * sin(t * 7 + k), 0)) + lean.cross(V((0, 1, 0))) * .16 * sin(t * 6 + k) for e in (0, 1)] for t in np.linspace(0, 1, 7)]
        for turn_ in (1, -1):
            sheet(plants, rows, lambda p: highland.CRIMSON * (1. if turn_ > 0 else .8), lambda c: V((turn_, .2, -.3)))
for x, z, w in ((-4.6, 71, .8), (-4.2, 72.2, .6), (5.4, 90.6, .75), (6.6, 91.6, .55), (3.6, 45.6, .8), (2.8, 46.7, .6), (30.4, 94.8, .8), (38.6, 34.6, .7), (27.8, 23.6, .6)):
    y = path_at(x, z)
    box(stones, (x, y + w * .32, z), (w * 1.3, w, w), random.uniform(0, 90), tint=random.choice(TIMBER), pitch=random.uniform(-14, 14), roll=random.uniform(-14, 14), bevel=.04)
    box(stones, (x, y + w * .32, z), (w * 1.34, w * .2, w * 1.04), random.uniform(0, 90), tint=GOLD * .8, bevel=.01)
    lump(stones, (x + .1, y + w * .78, z), w * .62, SNOW, squash=.3, n=9, bevel=0, ao=.1)
    solid(x, y - .3, z, w * 1.1, w * 1.1, w, 0)

lumpy = Module("BP_Lump", mats["painted"])
for k in range(9):
    # A lump of the running snow: a rolling front, higher behind.
    a, s = random.uniform(-1, 1), random.uniform(.55, 1.05)
    c = V((a * .55, .5 + .75 * random.uniform(.2, 1.) * (k > 2), random.uniform(-1., .5)))
    verts, faces = SMALL
    points = [c + V((v.x * .82, v.y * .8, v.z * .9)) * s * (1 + .4 * noise.noise(v * 1.7 + c * 3)) for v in verts]
    shade = [SNOW.lerp(VIOLET, clamp(.55 - p.y * .34 + .25 * noise.noise(p * 1.4))) for p in points]
    lumpy.add(points, faces, [[shade[i] for i in f] for f in faces])

# ---- banners, pines, blossom ------------------------------------------------------------------------------------------------------------

for x, z in ((6.6, 5.6), (27.2, 104), (34.2, 104.6), (13.4, 141.6), (47.4, 141), (44.4, 126.4), (15.8, 126.2), (-4.4, 166.4), (4.4, 166.4), (3.4, 55.8), (24, 104.6)):
    ox, oz = outward(x, z)
    if inside_at(x, z) > -.4:
        x, z = x + ox * (inside_at(x, z) + .55), z + oz * (inside_at(x, z) + .55)
    banner(x, path_at(x - ox * .8, z - oz * .8) - .1, z, cloth=highland.CRIMSON)

trees, tries = [], 0
while len(trees) < 90 and tries < 60000:
    tries += 1
    x, z = random.uniform(-44, 74), random.uniform(-10, 172)
    h, w, tall = ground_at(x, z), inside_at(x, z), random.uniform(2.6, 5.2)
    if h < -9 or w > -.9 or not free(x, z, 2) or not is_open(x, z) or max(abs(ground_at(x + .8, z) - h), abs(ground_at(x, z + .8) - h)) > .85:
        continue
    if noise.noise(V((x * .09, 4, z * .09))) < -.05 or any(math.hypot(x - p, z - q) < 1.8 for p, q in trees) or hides(x, z, h + tall * 1.02):
        continue
    trees.append((x, z))
    pine(x, z, tall)

BLOOMS = [lin(h) for h in ("e6c7f7", "d3a8ee", "f3dcfb", "c190e2")]
def blossoming(x, y, z, tall, lean):
    """A small bent tree in pale violet flower, as on the sheet."""
    line = [V((x + lean * t ** 1.6, y - .3 + tall * (t - .16 * t * t), z + .3 * sin(t * 4))) for t in (0, .25, .5, .75, 1)]
    for k, (p, q) in enumerate(zip(line, line[1:])):
        tube(stones, p, q, .2 - .04 * k, .16 - .04 * k, random.choice(BARK), n=6, bevel=0)
    twigs = [(line[2 + k % 3], line[2 + k % 3] + V((cos(k * 2.4) * 1.1 + lean * .2, random.uniform(.2, .8), sin(k * 2.4) * 1.))) for k in range(9)]
    for p, q in twigs:
        tube(stones, p, q, .06, .025, BARK[0], n=5, bevel=0)
        for _ in range(15):
            c = q + V((random.gauss(0, .42), random.gauss(0, .26), random.gauss(0, .42)))
            up = V((random.gauss(0, .5), 1, random.gauss(-.4, .5))).normalized()
            side = up.cross(V((1, 0, .3))).normalized()
            other, s, tint = up.cross(side), random.uniform(.11, .19), random.choice(BLOOMS)
            for j in range(4):
                t = pi * j / 2
                d, e = side * cos(t) + other * sin(t), other * cos(t) - side * sin(t)
                plants.add([c, c + (d * .7 + e * .45) * s, c + d * s * 1.25, c + (d * .7 - e * .45) * s] * 2, [[3, 2, 1, 0], [4, 5, 6, 7]], [tint, tint])   # each side has its own points, or Blender keeps only one
for x, z, tall, lean in ((-6.4, 9.6, 3.4, 1.4), (45.6, 33.6, 3.2, -1.6), (-1.6, 48.4, 3., 1.2), (21.6, 104.8, 3.2, 1.1), (12.4, 134.6, 3., 1.3), (-7, 160.6, 3.2, 1.4)):
    if inside_at(x, z) < -.4:
        blossoming(x, ground_at(x, z), z, tall, lean)

# ---- what the network remembers: panes in the air, light in the snow --------------------------------------------------------------------------

def pane(c, w, h, yaw, tilt):
    """A broken pane of memory."""
    put, n = frame(c, yaw, tilt, random.uniform(-12, 12)), 7
    loop = [V((cos(t) * w * random.uniform(.8, 1.1), sin(t) * h * random.uniform(.8, 1.1), 0)) for t in np.linspace(.3, 2 * pi + .3, n + 1)[:-1]]
    middle = [q * .9 for q in loop]
    pts = [put(p) for p in loop + middle]
    for i in range(n):
        j = (i + 1) % n
        for f in ([i, j, n + j, n + i], [n + i, n + j, j, i]):
            glows.add([pts[k] for k in f], [[0, 1, 2, 3]], [PALE])
    inner_ = lambda p: lin("6a4fb8").lerp(lin("b79cf0"), clamp((p.y - c[1] + h) / (2 * h)))
    for f in (list(range(n, 2 * n)), list(range(n, 2 * n))[::-1]):
        glows.add([pts[k] for k in f], [list(range(n))], [[inner_(pts[k]) * .8 for k in f]])
for x, y, z, w, h, yaw in ((44, 9, 52, 1.6, 1.1, 20), (30, 4, 62, 1.1, .8, -30), (36, 8, 84, 1.9, 1.3, 25), (52, 17, 112, 1.7, 1.2, -20), (8, 17, 124, 1.5, 1., 24), (56, 24, 146, 2.2, 1.5, -24), (6, 26, 172, 1.7, 1.2, 14), (40, 40, 176, 2.6, 1.8, -10), (62, 5, 24, 1.4, 1., -28), (16, 30, 170, 1.4, 1., 30)):
    pane((x, y, z), w, h, yaw, random.uniform(-12, 12))

# ---- the country beyond ---------------------------------------------------------------------------------------------------------------------

def lay_far():
    xs, zs = spread((-330, -80, 8), (-80, 110, 3), (110, 380, 8)), spread((NORTH - 1, 240, 3), (240, 330, 6), (330, 620, 10))
    x, z = np.meshgrid(xs, zs)
    y = far_height(x, z)
    rim = height(np.clip(x, -59, 89).ravel(), np.full(x.size, NORTH + 1.)).reshape(x.shape)
    blend = smooth(NORTH + 22, NORTH + 2, z) * ((x > -62) & (x < 92))
    y = np.where((z < NORTH + 3) & (x > -62) & (x < 92), np.minimum(y, rim - 1.2), y * (1 - blend) + np.maximum(rim - .4, y) * blend)
    points, faces, colors = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())], [], []
    n = len(xs)
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            for q in ([k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1], [k * n + i, (k + 1) * n + i + 1, k * n + i + 1]):
                a, b, c = (points[j] for j in q)
                if max(a.y, b.y, c.y) < -17:
                    continue
                normal, m = (b - a).cross(c - a).normalized(), (a + b + c) / 3
                snowy = clamp((normal.y - .5 + .2 * noise.noise(m * .06) + (m.y - 40) * .0022) * 6)
                rock_ = CRAG[int(m.y / 7 + 3 * noise.noise(m * .02)) % 5].lerp(DEEP, .3)
                lit = .72 + .36 * max(0, normal.dot(SUN)) + random.uniform(-.03, .03)
                c_ = rock_.lerp(SNOW, snowy) * lit
                if m.z < 262 and abs(m.x - 34) < 46:
                    vein = clamp(1.7 * (noise.noise(V((m.x * .3, m.z * .04, 3))) - .1))
                    c_ = c_.lerp(PALE, vein * snowy).lerp(VIOLET, clamp(vein - .4) * snowy * .6)
                faces.append(q)
                colors.append(aired(c_, m.x, m.z))
    far.add(points, faces, colors)
lay_far()

def hanging(x, y, z, w, tall):
    """A tower of the keep the network remembers upside down: battlements above, a point below."""
    layers = [(1.24, 0), (1.24, -.07), (1., -.1), (.94, -.42), (1.08, -.45), (1.08, -.5), (.72, -.54), (.62, -.74), (.3, -.86), (.05, -1.)]
    for (r0, a), (r1, b) in zip(layers, layers[1:]):
        if a == b:
            continue
        hull(distant, [V((x + cos(t) * w * r, y + tall * h, z + sin(t) * w * r)) for r, h in ((r0, a), (r1, b)) for t in np.linspace(0, 2 * pi, 11)[:-1]], random.choice(MASON) * .92, bevel=0, ao=.12)
    box(distant, (x, y + .3, z), (w * 2.1, .5, w * 2.1), tint=SNOW, bevel=0)
    for k in range(9):
        t = 2 * pi * k / 9
        box(distant, (x + cos(t) * w * 1.12, y + w * .16, z + sin(t) * w * 1.12), (w * .3, w * .34, w * .3), tint=MASON[2], bevel=0)
    for k in range(5):
        t = -pi / 2 + (k - 2) * .5
        for h in (-.2, -.32):
            box(distant, (x + cos(t) * w * 1.0, y + tall * h, z + sin(t) * w * 1.0), (w * .14, tall * .06, w * .14), tint=lin("ffd890"), bevel=0, ao=0, jitter=0)
    tube(distant, (x - w * .4, y - tall * .12, z - w), (x - w * .3, y - tall * .5, z - w * 1.02), w * .035, w * .035, GOLD_LIT, n=5, bevel=0, ao=0)
for x, y, z, w, tall in ((-34, 74, 250, 9, 46), (96, 92, 270, 12, 60), (28, 118, 330, 15, 74), (-100, 96, 330, 13, 62), (150, 70, 330, 10, 48), (66, 66, 218, 6, 30), (-72, 52, 214, 6, 32), (-6, 150, 420, 18, 86)):
    hanging(x, y, z, w, tall)
viaduct((-60, 196), (-190, 236), 30, -16, 9)
viaduct((110, 200), (230, 250), 34, -14, 8)
bastion(-86, 26, 208, 26, 20, 26, windows=4, vein=True); tower_roof(-86, 52, 208, 22)
bastion(-110, 22, 216, 16, 16, 20, windows=2)

# The keep, behind and to the west: they have just come out of it.
bastion(-34, -8, 34, 22, 24, 26, windows=4, vein=True); tower_roof(-34, 18, 34, 18)

HORIZON, LOW_, MIDDLE_, ZENITH = lin("f3c9d8"), lin("cdb2ea"), lin("8f8ee0"), lin("4c55b8")
def heaven(p):
    e = clamp((p.y + 10) / 420)
    c = HORIZON.lerp(LOW_, clamp(e * 7)).lerp(MIDDLE_, clamp((e - .08) * 3.6)).lerp(ZENITH, clamp((e - .28) * 1.9))
    band_ = clamp(1.5 * noise.noise(V((p.x * .004, p.y * .022, p.z * .004))) - .1)
    return c.lerp(lin("f0b8d4"), band_ * clamp(1 - e * 2.4) * .6)
dome = [[(sin(a) * cos(e) * 700, sin(e) * 700 - 30, 40 + cos(a) * cos(e) * 700) for a in np.linspace(-pi, pi, 49)] for e in np.radians([-6, 0, 2, 4, 7, 10, 14, 19, 25, 33, 44, 58, 74, 89.9])]
sheet(sky, dome, heaven, lambda c: V((0, 60, 40)) - c)

for x, z, r in ((-36, -14, 9), (-14, -22, 8), (6, -18, 7), (26, -20, 8), (48, -14, 9), (24, 6, 5), (40, 9, 6), (56, 6, 7), (12, 30, 6), (18, 34, 5), (4, 34, 5), (30, 54, 6), (38, 62, 8), (44, 76, 9), (48, 92, 9), (56, 108, 10), (44, 112, 6),
                (24, 113, 4), (14, 122, 6), (8, 134, 6), (44, 122, 7), (56, 130, 8), (60, 142, 8), (68, 126, 9), (-18, 132, 9), (-34, 130, 9), (-30, 146, 7)):
    cloud(x, -13.2 + random.uniform(-.8, .6), z, r, 9, fine=True)
for _ in range(64):
    z = random.uniform(200, 470)
    x = random.uniform(-1, 1) * (80 + z * .62)
    if abs(x - 34) < 70 and z < 270:
        continue
    cloud(x, -10 + (z - 180) * .07 + random.uniform(-3, 5), z, 10 + (z - 150) * .075, 7, air=True)
for x, y, z, r in ((-150, 120, 480, 30), (130, 150, 500, 34), (230, 120, 470, 28), (-260, 150, 480, 30)):
    cloud(x, y, z, r, 7, air=True)
floor = [[(x, -16.2, z) for x in np.linspace(-360, 400, 9)] for z in np.linspace(-120, 620, 9)]
sheet(clouds, floor, lambda p: aired(highland.MIST, p.x, p.z).lerp(highland.MIST, .5), lambda c: V((0, 1, 0)))

# ---- out --------------------------------------------------------------------------------------------------------------------------------------------

PLACES["gale"] = [{"at": [round(float(k), 3) for k in (x, y, z)]} for x, z, y, _ in gale]
modules = [ground, cliffs, stones, plants, lights, far, sky, clouds, glows, rail, wagon, whole, rubble, lumpy, bars]
print("[land]", {m.name: m.tris() for m in modules}, "total", sum(m.tris() for m in modules), "pines", len(trees), "solids", len(PLACES["solids"]))
objects = export(ROOT / "FBX", modules)
(ROOT / "FBX" / "places.json").write_text(json.dumps(PLACES, indent=1), encoding="utf-8")
objects["BP_Rail"].hide_render = objects["BP_Rail"].hide_viewport = True
def stand(name, at, yaw=0.):
    objects[name].location, objects[name].rotation_euler = (-at[0], -at[2], at[1]), (0, 0, -radians(yaw))
stand("BP_Wagon", (5, 3.6, 55.4), -28); stand("BP_Wall", (21, COURT, 133.4), 12); stand("BP_Rubble", (39.6, COURT, 132.2), -14); stand("BP_Lump", (30, COURT, 124)); stand("BP_Bars", (0, ARCH, 167.6))
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "BuriedPassLand.blend"), compress=True)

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
    for name, x, y, z, pitch, back in (("01-door", 0, 0, 2, 50, 18), ("02-first-view", 0, 3, 3, 4, 19), ("03-descent", 15, -1, 14, 50, 17), ("04-hollow", 33, -1.6, 30, 50, 20), ("05-shoulder", 18, 1, 45, 50, 17), ("06-windbreak", 7, 3, 51, 50, 18), ("07-gale-low", 0, 5, 63, 50, 18),
                                       ("08-gale-high", 1, 8.4, 83, 50, 18), ("09-gale-end", 16, 11, 95, 50, 18), ("10-lee", 27, 11.4, 99, 50, 18), ("11-causeway", 30.6, 12.4, 111, 50, 18), ("12-court", 30, 13.5, 138, 50, 28), ("13-court-low", 30, 15, 134, 14, 34), ("14-onward", 8, 14.5, 155, 50, 18),
                                       ("15-arch", 0, 18, 163, 12, 20), ("16-whole", 20, 0, 80, 40, 160), ("17-gale-view", 4, 5, 52, 8, 22)):
        a = radians(pitch)
        cam.location = V((-x, -z, y)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(out / f"{name}.png")
        bpy.ops.render.render(write_still=True)
