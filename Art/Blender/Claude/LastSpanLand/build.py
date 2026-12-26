"""Claude's Last Span: a gorge in late light with a great bridge over it, as one sculpted land (docs/gameplay/guard-boss/DESIGN.md).

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=12,13]]
The shape of the ground is in land.py; rock, roads, walls and cloud are ../highland.py's, in this gorge's own colours.

Coordinates are Unity's own (x east, y up, z north, metres) and every module is placed at the origin:
  LS_Land    the ground, and what players stand on     LS_Cliff   rock broken from it
  LS_Stone   paving, walls, the bridge's towers        LS_Plants  trees, heather, grass, pennants     LS_Light  lanterns
  LS_Far     the far wall of the gorge, hills          LS_Sky     the sky                             LS_Cloud  mist in the gorge
  LS_Rail    never shown: the edge of the walkable ground, as collision
  LS_Span    the great bridge with its deck, which sinks a hand's breadth at the end: its place is 0 as well
Pieces with their own origin: LS_Plank (one plank of the rope bridge, along x, its top at 0). places.json: solid boxes, and where
the rope bridge, the loose pin, the great cable's ends and the bollards are.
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
from land import GATE, LANDING, SHELF, FARSIDE, LAST, HEAD, MIDDLE, RADIUS, CLEFT, NORTH, walk, height, far_height

random.seed(83)
# This gorge's own colours: rose and ochre stone, violet in the shade, late heath on top, bronze gone green.
def palette(**names):
    for n, v in names.items():
        setattr(highland, n, v)
        globals()[n] = v
some = lambda *hs: [lin(h) for h in hs]
palette(CRAG=some("a97f6c", "c39a80", "94706a", "cfaa88", "a57b6c"), WARM=lin("d3a06c"), DEEP=lin("574a6c"),
        SNOW=lin("aea05a"), SNOW_BLUE=lin("7f8649"), PACKED=lin("c8a67c"), GROUT=lin("957869"), MIST=lin("b3c6cf"),
        PAVE=some("ad9584", "9b8479", "baa28c", "917d76", "b29a84"), MASON=some("af9583", "9b8379", "bda48d", "927d78", "b49b85"),
        CRIMSON=lin("9a5240"), CRIMSON_DARK=lin("5e3a3c"), GOLD=lin("a9773c"), GOLD_LIT=lin("dcb068"), TILE=some("5c6f6e", "6a7f7a", "52636a"))
HEATH, HEATH_LIT, GREENED = lin("8c6a86"), lin("b48fa6"), lin("6aa08e")

mats = {n: material("LS_" + n, "ffffff") for n in ("painted", "leafy", "light", "far", "sky", "cloud", "unseen")}
ground, cliffs, stones = Module("LS_Land", mats["painted"]), Module("LS_Cliff", mats["painted"]), Module("LS_Stone", mats["painted"])
plants, lights, far = Module("LS_Plants", mats["leafy"]), Module("LS_Light", mats["light"]), Module("LS_Far", mats["far"])
sky, clouds, rail = Soft("LS_Sky", mats["sky"]), Soft("LS_Cloud", mats["cloud"]), Module("LS_Rail", mats["unseen"])
span, plank = Module("LS_Span", mats["painted"]), Module("LS_Plank", mats["painted"])
PLACES = {"solids": []}
r3 = lambda *v: [round(float(k), 3) for k in v]
def solid(x, y, z, w, h, d, yaw=0.):
    """Something nobody walks through: a box that stands on y."""
    PLACES["solids"].append({"at": r3(x, y + h / 2, z), "size": r3(w, h, d), "yaw": round(float(yaw), 2)})

near = Survey(-60, 70, -30, NORTH + 3)
INSIDE, PATH = walk(near.x, near.z)
GROUND = height(near.x, near.z)
PATCH, FINE = rough(near.x, near.z, 6, 273), rough(near.x, near.z, 1.4, 277, 2)
at_ = lambda field: (lambda x, z: near.at(field, x, z))
inside_at, path_at, ground_at, patch_at, fine_at = (at_(f) for f in (INSIDE, PATH, GROUND, PATCH, FINE))
PAVED = [curve(n) for n in (land.APPROACH, land.ONWARD)]
def paved(x, z):
    """How far inside the built road, rather than the trodden earth, a place is."""
    d = trail(x, z, PAVED)[0]
    for i in (0, 5):
        d = np.maximum(d, land.level_in(x, z, "disc", land.LEVELS[i][1]))
    return np.minimum(d, walk(x, z)[0])
BUILT = paved(near.x, near.z)
built_at = at_(BUILT)
STRUCTURES = [(-30, -22.6, -5, 9), (-7, 7, 128, 136), (-3, 3, 44, 58)]
free = lambda x, z, by=0.: not any(near_rect(x, z, r, by) for r in STRUCTURES)

AIR = lin("b4bfd6")
def aired(c, x, z):
    d = math.hypot(x, z - 70)
    return c.lerp(AIR, 1 - math.exp(-max(0, d - 80) / 270))
settle(inside_at=inside_at, path_at=path_at, ground_at=ground_at, patch_at=patch_at, fine_at=fine_at, built_at=built_at, free=free, aired=aired, near=near,
       cliffs=cliffs, stones=stones, plants=plants, lights=lights, far=far, clouds=clouds)
bedrock, distant = highland.bedrock, highland.distant

# ---- the ground --------------------------------------------------------------------------------------------------------------

def lay_ground():
    xs, zs = spread((-60, -32, 1.75), (-32, 34, .5), (34, 70, 1.75)), spread((-30, -8, 1.75), (-8, 136, .5), (136, NORTH + 2, 1.2))
    x, z = np.meshgrid(xs, zs)
    inside, _ = walk(x, z)
    step = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    loose, rng = np.where(inside < -.7, .3, 0) * step, np.random.default_rng(83)
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    y, (inside, _), built = height(x.ravel(), z.ravel()).reshape(x.shape), walk(x, z), paved(x, z)
    n, m, index, points, faces, colors = len(xs), len(zs), {}, [], [], []
    def corner(k, i):
        if (k, i) not in index:
            index[k, i] = len(points)
            points.append(V((x[k, i], y[k, i], z[k, i])))
        return index[k, i]
    dy_z, dy_x = np.gradient(y)
    dx_x, dz_z = np.maximum(np.abs(np.gradient(x, axis=1)), 1e-4), np.maximum(np.abs(np.gradient(z, axis=0)), 1e-4)
    smooth_up = 1. / np.sqrt(1. + (dy_x / dx_x) ** 2 + (dy_z / dz_z) ** 2)
    def paint(k, i, up, tone):
        px, py, pz, w = x[k, i], y[k, i], z[k, i], inside[k, i]
        bit, s_up = fine_at(px, pz), float(smooth_up[k, i])
        c = snow_at(px, pz, py)
        c = c.lerp(HEATH, clamp(1.6 * noise.noise(V((px * .21, 3, pz * .21))) - .1 + bit * .3, 0, .5))
        if w < .1:
            c = c.lerp(rock_at(px, py, pz, bit), clamp((.80 - s_up) / .22))
            c = c.lerp(DEEP, clamp((-3 - py) / 14, 0, .55))          # the gorge drinks the light
        if built[k, i] > w - .3:
            c = c.lerp(GROUT.lerp(PACKED, clamp(.45 + bit * .8 + patch_at(px, pz) * .6)), clamp((w - .1 + bit * .3) / .7))
        else:
            # Trodden earth in the middle of the way, turf creeping in from its sides.
            c = c.lerp(PACKED.lerp(GROUT, clamp(.18 + patch_at(px, pz) * .4 - bit * .3, 0, .4)), clamp((w - .55 + bit * .9 + patch_at(px, pz) * .5) / 1.2) * .92)
        return c * (tone if w > 0 else .5 + .5 * tone)
    for k in range(m - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            if max(y[q] for q in ring) < -16.6:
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
SUN = getattr(highland, "SUN", V((-.45, .75, -.48)).normalized())
lay_ground()

gx, gz = np.arange(-28, 32, .25), np.arange(-8, 134, .25)
for a, b in contour(walk(*np.meshgrid(gx, gz))[0] + .06, gx, gz):
    if (a[1] + b[1]) / 2 > 131.2 and abs(a[0] + b[0]) / 2 < 3.25:
        continue                                                          # onto the great bridge
    low = min(path_at(*a), path_at(*b))
    points = [V((p[0], low + h, p[1])) for p in (a, b) for h in (-1.4, 4.2)]
    rail.add(points, [[0, 1, 3, 2]], [WHITE])
    rail.add(points, [[2, 3, 1, 0]], [WHITE])

for a, b in [((e * 3.1, z), (e * 3.1, z + 3)) for e in (-1, 1) for z in np.arange(131.4, 152, 3)] + [((-3.1, 152.4), (3.1, 152.4))]:
    points = [V((p[0], HEAD + h, p[1])) for p in (a, b) for h in (-1.4, 4.2)]
    rail.add(points, [[0, 1, 3, 2]], [WHITE])
    rail.add(points, [[2, 3, 1, 0]], [WHITE])
solid(0, HEAD - 1.12, 142, 6.4, 1, 21)                                    # its deck, as it lies once it has settled

# ---- cliffs and fallen blocks ---------------------------------------------------------------------------------------------------

crags(-46, 56, -22, NORTH, -15., 40, height, ground_at, inside_at, lambda x, z: not (x > 19.5 and 46 < z < 104), bedrock)
placed, tries = 0, 0
while placed < 110 and tries < 20000:
    tries += 1
    x, z = random.uniform(-32, 40), random.uniform(-10, 128)
    h, w = ground_at(x, z), inside_at(x, z)
    r = random.uniform(.3, .9) if random.random() < .75 else random.uniform(1., 1.8)
    if h < -9 or w > -r - .1 or not free(x, z, r) or hides(x, z, h + r * 1.2) or max(abs(ground_at(x + 1, z) - h), abs(ground_at(x, z + 1) - h)) > 1.1:
        continue
    rock((x, h + r * .25, z), (r * 2, r * random.uniform(1.4, 2.2), r * random.uniform(1.4, 2)), random.uniform(0, 180), random.uniform(-14, 14), random.uniform(-14, 14), n=12, bevel=.05)
    placed += 1
# On the landing: two boulders to put between yourself and whoever waits there.
for x, z, w, tall, yaw in ((23.4, 27.6, 2.3, 1.6, 20), (17.4, 22.2, 1.9, 1.3, -30)):
    rock((x, LANDING + tall * .38, z), (w, tall * 1.3, w * .8), yaw, n=18, bevel=.06)
    solid(x, LANDING - .2, z, w * .86, tall + .3, w * .68, yaw)

# ---- paving ---------------------------------------------------------------------------------------------------------------------

road([(-25, -4), (-14, -4), (-14, 8), (-25, 8)], .3, (.7, 1.9), keep=-.35)
for nodes in (land.APPROACH, land.ONWARD):
    line, k = curve(nodes), 0
    while k < len(line) - 5:
        a, b, after = line[k], line[k + 3], line[k + 4]
        road([beside(a, line[k + 1], a[3] * .95, 1), beside(b, after, b[3] * .95, 1), beside(b, after, b[3] * .95, -1), beside(a, line[k + 1], a[3] * .95, -1)], math.atan2(b[1] - a[1], b[0] - a[0]), (.6, 1.7), keep=-.5)
        k += 3
# The sill of the great bridge, and flat stones trodden into the earth of the way down.
z = 127.9
for deep in (.95, .9, .95, .9):
    x = -3.2
    while x < 3.15:
        wide = min(random.uniform(.9, 1.6), 3.2 - x)
        stone(stones, (x + wide / 2, HEAD - .1, z + deep / 2), (wide * .98, .26, deep * .97), rough=.015, chips=1, tint=random.choice(PAVE), bevel=.03, ao=.08)
        x += wide
    z += deep
flat_, tries = [], 0
while len(flat_) < 230 and tries < 30000:
    tries += 1
    x, z = random.uniform(-24, 24), random.uniform(-4, 92)
    r = random.uniform(.2, .52)
    if inside_at(x, z) < .55 + r * .4 or built_at(x, z) > -.2 or noise.noise(V((x * .22, 11, z * .22))) < -.02 or any(math.hypot(x - a, z - b) < r + c + .05 for a, b, c in flat_):
        continue
    flat_.append((x, z, r))
    spin, m = random.uniform(0, 6), random.choice((5, 6, 7))
    ring = [(x + cos(spin + 2 * pi * i / m) * r * random.uniform(.82, 1.1) * 1.2, z + sin(spin + 2 * pi * i / m) * r * random.uniform(.82, 1.1)) for i in range(m)]
    hull(stones, [V((p, ground_at(p, q) + h, q)) for p, q in ring for h in (.022, -.12)], random.choice(PAVE).lerp(PACKED, random.uniform(.1, .5)), bevel=.03, ao=.06, jitter=.05)
# The bridgehead's floor is laid like a pulley wheel: a hub, six spokes, a rim.
CX, CZ = MIDDLE
FLOOR = [c.lerp(lin("b09887"), .5) for c in some("b59d8a", "a68f82", "c0a892", "9c877f", "b9a08c")]
ring_floor(CX, CZ, HEAD, RADIUS, FLOOR, ((3.6, .5), (12.4, .55)), dust=lin("a19a78"), blown=.12)
for r in (3.66, 4.04, 12.46, 12.9):
    inlaid(CX, CZ, HEAD, r, .055)
for k in range(6):
    a = 2 * pi * k / 6 + pi / 6
    d, s = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a)))
    m = V((CX, HEAD + .036, CZ))
    for e in (-1, 1):
        # Spokes with a waist, like the one on its keeper's back.
        line = [(4.2, .82), (6.2, .5), (8.2, .42), (10.2, .55), (12.3, 1.)]
        for (r0, w0), (r1, w1) in zip(line, line[1:]):
            p, q = m + d * r0 + s * w0 * e, m + d * r1 + s * w1 * e
            gold([p - s * .045, p + s * .045, q + s * .045, q - s * .045])

# ---- walls -----------------------------------------------------------------------------------------------------------------------------

masonry(circle(-19.6, 2, 5), 6, gap=4.4)
masonry(sides(land.DESCENT)[1], 4, parapet=.4, gap=6.5, lamps=2)
for line in sides(land.APPROACH):
    masonry(line, 9, parapet=.45, gap=4.6)
masonry(circle(CX, CZ, RADIUS), 13, parapet=.34, gap=5.15, lamps=2)
for line in sides(land.ONWARD):
    masonry(line, 9, parapet=.5, gap=9, lamps=0)
def arcade(cx, cz, r, first, last, top, low, bays, deep=1.6):
    """Tall arches that carry the bridgehead's rim over the gulf."""
    for i in range(bays + 1):
        a = radians(first + (last - first) * i / bays)
        p = V((cx + cos(a) * r, 0, cz + sin(a) * r))
        for k in range(int((top - low) / 1.5)):
            stone(stones, (p.x, low + k * 1.5 + .75, p.z), (deep * (1.14 if k == 0 else 1), 1.49, 1.5), -degrees(a), rough=.05, chips=2, tint=random.choice(MASON).lerp(DEEP, clamp(.6 - k * .05)), bevel=.06)
        if i < bays:
            b = radians(first + (last - first) * (i + 1) / bays)
            q = V((cx + cos(b) * r, 0, cz + sin(b) * r))
            half, mid, d = (q - p).length / 2 - .7, (p + q) / 2, (q - p).normalized()
            n = V((cos((a + b) / 2), 0, sin((a + b) / 2)))
            for t in np.linspace(.12, pi - .12, 9):
                c = mid + d * cos(t) * half + V((0, top - 1.1 - half + sin(t) * half, 0)) + n * .1
                stone(stones, (c.x, c.y, c.z), (.62, .9, deep * .92), degrees(math.atan2(-d.z, d.x)), rough=.03, chips=1, tint=random.choice(MASON), roll=degrees(t) - 90, bevel=.05)
            stone(stones, (mid.x, top - .35, mid.z), ((q - p).length, .7, deep), degrees(math.atan2(-d.z, d.x)), rough=.04, chips=2, tint=random.choice(MASON), bevel=.05)
arcade(CX, CZ, RADIUS + 1.4, 178, 362, HEAD - 5.6, -13, 14)

def wheel(module, at, radius, thick, axis_yaw, spokes=6, tint=None, spin=.2):
    """A bronze pulley wheel, gone green in the rain. It stands upright; axis_yaw 0: it is seen whole from the south."""
    put = frame(at, axis_yaw)
    aged = lambda k: GOLD.lerp(GREENED, clamp(.25 + .75 * noise.noise(V((k * 1.7, at[0], at[2])))))
    n = 28
    for i in range(n):
        a, b = 2 * pi * i / n, 2 * pi * (i + 1.06) / n
        ring = [V((cos(t) * r, sin(t) * r, z)) for t in (a, b) for r, z in ((radius * .84, -thick * .3), (radius * .84, thick * .3), (radius, -thick * .5), (radius, thick * .5))]
        hull(module, [put(p) for p in ring], aged(i), bevel=.02, ao=.12)
    for i in range(spokes):
        a = 2 * pi * i / spokes + spin
        tube(module, put(V((cos(a) * radius * .12, sin(a) * radius * .12, 0))), put(V((cos(a) * radius * .88, sin(a) * radius * .88, 0))), radius * .07, radius * .09, aged(i * 3), n=6, bevel=.01)
    tube(module, put(V((0, 0, -thick * .9))), put(V((0, 0, thick * .9))), radius * .19, radius * .19, GOLD_LIT.lerp(GREENED, .25), n=12, bevel=.03)

# ---- where they come from: a gate in the rock -----------------------------------------------------------------------------------------------

BX = -24.4
for t in np.linspace(0, pi, 11):
    stone(stones, (BX + .1, GATE + 2.5 + sin(t) * 1.95, 2 + cos(t) * 1.95), (1.1, .62, .5), rough=.02, chips=1, tint=MASON[2], pitch=degrees(t), bevel=.05)
for dz in (-1.95, 1.95):
    for k in range(4):
        stone(stones, (BX + .1, GATE + .34 + k * .66, 2 + dz), (1.1, .65, .52), rough=.02, chips=1, tint=MASON[(k + 1) % 5], bevel=.05)
box(stones, (BX - .5, GATE + 1.8, 2), (.3, 3.9, 3.7), tint=lin("2e2836"), bevel=.03)
for dz in (-1.2, -.4, .4, 1.2):
    box(stones, (BX - .3, GATE + 1.7, 2 + dz), (.14, 3.4, .7), tint=random.choice(TIMBER), bevel=.03)
for y in (.9, 2.6):
    box(stones, (BX - .2, GATE + y, 2), (.1, .2, 3.1), tint=GOLD.lerp(GREENED, .4), bevel=.03)
for x, z, w, tall, deep in ((-26.4, -2.6, 4.2, 6, 4.4), (-26.6, 6.8, 4.4, 7, 4.6), (-27.4, 2, 5, 5.2, 8)):
    y0 = GATE - 1.5 if tall != 5.2 else GATE + 4.4
    rock((x, y0 + tall / 2, z), (w, tall, deep), random.uniform(-12, 12), 3, random.uniform(-5, 5), n=22, bevel=.08)
solid(BX - 1.2, GATE - .5, 2, 2.2, 9, 12)
for x, z in ((-22.6, -1.6), (-22.6, 5.6)):
    lamp(x, GATE, z, 1.1)

# ---- the old bridge that fell: its stump on the landing, and the other beyond the gulf ----------------------------------------------------------

def broken_span(x0, z0, x1, z1, y, wide, sag=.8):
    """Planks and girders that end in the air."""
    a, b = V((x0, y, z0)), V((x1, y - sag, z1))
    d = (b - a)
    n = int(d.length / .42)
    s = V((-d.z, 0, d.x)).normalized()
    yaw = degrees(math.atan2(-d.z, d.x)) + 90
    for k in range(n):
        t = k / n
        if t > .55 and random.random() < (t - .5) * 1.5:
            continue
        p = a.lerp(b, t) - V((0, sag * t * t * .6, 0))
        box(stones, (p.x, p.y, p.z), (wide * random.uniform(.9, 1.04) * (1 if t < .7 else random.uniform(.5, 1)), .11, .36), yaw + random.uniform(-3, 3), tint=random.choice(TIMBER), pitch=random.uniform(-3, 3), roll=random.uniform(-3, 3), bevel=.02)
    for e in (-1, 1):
        for k in range(4):
            p, q = a.lerp(b, k / 4) + s * e * wide * .42, a.lerp(b, (k + 1) / 4) + s * e * wide * .42
            tube(stones, p - V((0, .25 + sag * (k / 4) ** 2 * .6, 0)), q - V((0, .25 + sag * ((k + 1) / 4) ** 2 * .6, 0)), .13, .13, GOLD.lerp(GREENED, .6), n=6, bevel=0)
        # What is left of its cable hangs down.
        top = a + s * e * wide * .5 + V((0, 1.9, 0))
        rope(top, b + s * e * wide * .5 + V((0, .5, 0)), .5, .06)
        rope(b + s * e * wide * .5 + V((0, .5, 0)), b + s * e * wide * .5 + d.normalized() * .8 - V((0, 4.5, 0)), -.1, .06)
        stone(stones, a + s * e * wide * .56 + V((0, .8, 0)), (.7, 2.3, .7), yaw, rough=.04, chips=2, tint=random.choice(MASON), bevel=.05)
        solid(a.x + s.x * e * wide * .56, y - .4, a.z + s.z * e * wide * .56, .8, 2.6, .8, yaw)
broken_span(26.6, 24, 31.8, 23, LANDING - .02, 3.)
broken_span(47, 20, 41.6, 21.2, LANDING - .4, 3., 1.3)
rock((49, -6, 19.4), (8, 24, 9), 12, 0, 4, n=26, bevel=.12)
rock((50, 4.8, 21), (6, 4, 7), 40, 6, 4, n=20, bevel=.1)

# ---- the rope bridge: what stands at its two ends ----------------------------------------------------------------------------------------------------

Z0, Z1 = CLEFT
for z, y in ((Z0, SHELF), (Z1, FARSIDE)):
    for e in (-1, 1):
        out = -.55 if z == Z0 else .55
        stone(stones, (e * 1.45, y + .62, z + out), (.62, 1.7, .62), random.uniform(-3, 3), rough=.04, chips=2, tint=random.choice(MASON), bevel=.05)
        tube(stones, (e * 1.45, y + 1.42, z + out), (e * 1.45, y + 1.72, z + out), .27, .2, GOLD_LIT.lerp(GREENED, .3), n=10, bevel=.03)
        solid(e * 1.45, y - .3, z + out, .62, 2.1, .62)
    box(stones, (0, y - .06, z + (-.1 if z == Z0 else .1)), (2.7, .2, .5), tint=TIMBER[1], bevel=.03)
box(plank, (0, -.055, 0), (2.3, .11, .40), tint=TIMBER[0], bevel=.02)
for e in (-1, 1):
    tube(plank, (e * 1.02, -.15, -.26), (e * 1.02, -.15, .26), .045, .045, ROPE, n=6, bevel=0)
    tube(plank, (e * 1.02, -.17, 0), (e * 1.02, .03, 0), .07, .07, ROPE * .9, n=7, bevel=0)
PIN = (-3.5, 42.6)
# The block the loose pin stands in: a cracked stone, bronze round its hole.
for k in range(8):
    a = 2 * pi * k / 8
    stone(stones, (PIN[0] + cos(a) * .62, SHELF + .04, PIN[1] + sin(a) * .62), (.5, .22, .42), -degrees(a), rough=.03, chips=1, tint=MASON[k % 5], bevel=.04)
PLACES["bridge"] = {"near": r3(0, SHELF, Z0), "far": r3(0, FARSIDE, Z1), "pin": r3(PIN[0], SHELF, PIN[1]), "post": r3(-1.45, SHELF + 1.6, Z0 - .55)}

# ---- the great bridge -------------------------------------------------------------------------------------------------------------------------------------

DECK, TOWER = HEAD, 21.5                                             # the deck's height, and how high a tower stands above it
def tower(module, z, foot, y=DECK, tint=1.):
    """Two legs of stone, tied by an arch and a bronze head with a wheel in it, over which the cables run."""
    for e in (-1, 1):
        course, h = 0, foot
        while h < y + TOWER - 2:
            step_ = 1.5 if h < y else 1.15
            s = 1 + .012 * (y + TOWER - h)
            stone(module, (e * 5.2, h + step_ / 2, z), (2.3 * s, step_ * .99, 2.6 * s), rough=.03, chips=random.choice((1, 2)), tint=random.choice(MASON).lerp(DEEP, clamp((y - 3 - h) * .04, 0, .5)) * tint, bevel=.06)
            h, course = h + step_, course + 1
        for t in np.linspace(.12, pi / 2 - .05, 7):
            stone(module, (e * (cos(t) * 4.1), y + 8.2 + sin(t) * 3.4, z), (.8, 1.05, 2.2), roll=e * (degrees(t) - 90), rough=.03, chips=1, tint=random.choice(MASON) * tint, bevel=.05)
        box(module, (e * 5.2, y + TOWER - 1.5, z), (3., .5, 3.1), tint=GOLD.lerp(GREENED, .5) * tint, bevel=.06)
        wheel(module, (e * 5.2, y + TOWER, z), 1.5, .6, 90, tint=tint)
        for d in (-.75, .75):
            stone(module, (e * 5.2 + d, y + TOWER - .4, z), (.35, 2., 1.2), rough=.02, chips=1, tint=MASON[1] * tint, bevel=.05)
    for k in range(5):
        stone(module, (-3.2 + k * 1.6, y + 12.4, z), (1.6, 1.3, 2.3), rough=.03, chips=1, tint=random.choice(MASON) * tint, bevel=.05)
tower(stones, 133.4, -14)
for e in (-1, 1):
    solid(e * 5.2, DECK - 1, 133.4, 2.9, 12, 3.2)
FARTOWER, FAREND = 196., 216.
class Aired:
    """Paints the air on what of the bridge is far off."""
    def __init__(self, module): self.module = module
    def add(self, points, faces, colors, uvs=None):
        self.module.add(points, faces, [[aired(k, points[i][0], points[i][2]) for k, i in zip(c if isinstance(c, list) else [c] * len(f), f)] for f, c in zip(faces, colors)])
tower(Aired(far), FARTOWER, -20)
over = Aired(span)
def deck_y(z):
    return DECK - .02 - 0. * z
z = 131.5
while z < FAREND:
    wide = .46 if z < 160 else 1.4
    gone = z > 146 and noise.noise(V((z * .6, 2, 0))) > .42 and z < 190
    if not gone:
        box(over, (random.uniform(-.05, .05), DECK - .08, z + wide / 2), (6.4 * random.uniform(.985, 1.02), .16, wide * .93), random.uniform(-.7, .7), tint=random.choice(TIMBER) * 1.12, bevel=.02 if z < 160 else 0)
    z += wide
for e in (-1, 1):
    # Girders of bronze under it, a rail beside it, the great cable over it with its hangers.
    for k in range(17):
        a, b = 131.5 + k * 5, min(FAREND, 131.5 + (k + 1) * 5)
        box(over, (e * 2.9, DECK - .5, (a + b) / 2), (.34, .7, (b - a) * 1.01), tint=GOLD.lerp(GREENED, .55), bevel=0)
        for h, r in ((1.05, .06), (.55, .04)):
            tube(over, (e * 3.15, DECK + h, a), (e * 3.15, DECK + h, b), r, r, ROPE * .85, n=5, bevel=0)
    for k in range(43):
        z = 132 + k * 2
        box(over, (e * 3.15, DECK + .55, z), (.13, 1.2, .13), tint=TIMBER[k % 4], bevel=0)
    top0, top1 = V((e * 5.2, DECK + TOWER + 1.5, 133.4)), V((e * 5.2, DECK + TOWER + 1.5, FARTOWER))
    dip = TOWER - 1.4
    main = [top0.lerp(top1, t) - V((0, 4 * dip * t * (1 - t), 0)) for t in np.linspace(0, 1, 33)]
    for p, q in zip(main, main[1:]):
        tube(over, p, q, .2, .2, lin("6d6674"), n=7, bevel=0)
    for k, p in enumerate(main[1:-1]):
        if k % 9 == 4:
            continue
        tube(over, p, (e * 3.15, DECK + .1, p.z), .05, .05, lin("7d7582"), n=5, bevel=0, ao=0)
    # From the tower's head down to the bridgehead's foot, where the anchors are; and on to the far wall.
    tube(stones, top0, (e * 12.4, HEAD - 6, 126), .2, .2, lin("6d6674"), n=7, bevel=0)
    tube(over, top1, (e * 9, DECK + 1, FAREND + 6), .2, .2, lin("6d6674"), n=6, bevel=0)
PLACES["cable"] = {"ends": [{"at": r3(-4.3, HEAD + 5.4, 132.4)}, {"at": r3(4.3, HEAD + 5.4, 132.4)}], "bollard": [{"at": r3(-4.3, HEAD + 1.02, 126.6)}, {"at": r3(4.3, HEAD + 1.02, 126.6)}]}
for e in (-1, 1):
    # The two horned bollards its great cable is laid over.
    b = V((e * 4.3, HEAD, 126.6))
    tube(stones, b, b + V((0, .9, 0)), .42, .34, GOLD.lerp(GREENED, .45), n=12, bevel=.04)
    tube(stones, b + V((0, .82, 0)), b + V((0, 1.05, 0)), .5, .46, GOLD_LIT.lerp(GREENED, .3), n=12, bevel=.04)
    stone(stones, b + V((0, .06, 0)), (1.3, .3, 1.3), rough=.03, chips=2, tint=MASON[1], bevel=.05)
    solid(b.x, HEAD - .3, b.z, 1., 1.6, 1.)
    tube(stones, (e * 4.3, HEAD + 5.4, 132.2), (e * 4.3, HEAD + 5.4, 133), .3, .3, GOLD_LIT.lerp(GREENED, .3), n=10, bevel=.04)

# ---- what grows and flutters here ---------------------------------------------------------------------------------------------------------------------------

LEAF = some("b98a4c", "a87545", "c79d5a", "9c7a4a", "ad6d4a")
def birch(x, y, z, tall, lean):
    """A small bent tree of the gorge in its last leaves."""
    line = [V((x + lean * t ** 1.6, y - .3 + tall * (t - .16 * t * t), z + .3 * sin(t * 4))) for t in (0, .25, .5, .75, 1)]
    pale = some("cfc0b0", "b9a99c", "8f7f7a")
    for k, (p, q) in enumerate(zip(line, line[1:])):
        tube(stones, p, q, .17 - .035 * k, .135 - .035 * k, pale[k % 3], n=6, bevel=0)
    dye = random.choice(LEAF)
    for k in range(9):
        p = line[2 + k % 3]
        q = p + V((cos(k * 2.4) * tall * .30 + lean * .2, random.uniform(.2, .8), sin(k * 2.4) * tall * .28))
        tube(stones, p, q, .05, .02, BARK[0], n=5, bevel=0)
        for _ in range(16):
            c = q + V((random.gauss(0, .42), random.gauss(0, .26), random.gauss(0, .42)))
            up = V((random.gauss(0, .5), 1, random.gauss(-.4, .5))).normalized()
            side = up.cross(V((1, 0, .3))).normalized()
            other, s, tint = up.cross(side), random.uniform(.12, .2), dye.lerp(random.choice(LEAF), .5) * random.uniform(.85, 1.12)
            for j in range(3):
                t = pi * j / 1.5
                d, e = side * cos(t) + other * sin(t), other * cos(t) - side * sin(t)
                plants.add([c, c + (d * .7 + e * .45) * s, c + d * s * 1.25, c + (d * .7 - e * .45) * s] * 2, [[3, 2, 1, 0], [4, 5, 6, 7]], [tint, tint * .9])
trees, tries = [], 0
while len(trees) < 46 and tries < 60000:
    tries += 1
    x, z = random.uniform(-40, 40), random.uniform(-8, 128)
    h, w, tall = ground_at(x, z), inside_at(x, z), random.uniform(2.4, 4.4)
    if h < -4 or w > -.9 or not free(x, z, 1.5) or max(abs(ground_at(x + .8, z) - h), abs(ground_at(x, z + .8) - h)) > .95:
        continue
    if any(math.hypot(x - p, z - q) < 2.4 for p, q in trees) or hides(x, z, h + tall * 1.05):
        continue
    trees.append((x, z))
    birch(x, h, z, tall, random.uniform(-1.2, 1.2))
tufts = 0
for _ in range(60000):
    x, z = random.uniform(-32, 34), random.uniform(-8, 130)
    w, h = inside_at(x, z), ground_at(x, z)
    if not (-3.2 < w < .55) or h < -5 or built_at(x, z) > w - .5 or not free(x, z) or max(abs(ground_at(x + .5, z) - h), abs(ground_at(x, z + .5) - h)) > .7 or noise.noise(V((x * .3, 1, z * .3))) < -.05:
        continue
    heath = noise.noise(V((x * .24, 9, z * .24))) > .12
    tuft(plants, (x, h - .03, z), random.uniform(.26, .5), 5, (HEATH * .8, HEATH_LIT) if heath else (SNOW_BLUE, SNOW * 1.15), back=True)
    tufts += 1
    if tufts > 1300:
        break
def pennants(a, b, sag, n):
    """A line of small cloths, as riggers hang them out to see the wind."""
    rope(a, b, sag, .03, n=10)
    for k in range(n):
        t = (k + .5) / n
        p = V(a).lerp(V(b), t) - V((0, sag * 4 * t * (1 - t), 0))
        d, tint = (V(b) - V(a)).normalized(), (CRIMSON, lin("cdbb9c"), lin("5f7f8c"))[k % 3] * random.uniform(.9, 1.05)
        for e in (1, -1):
            sheet(plants, [[p + d * .2, p - d * .2], [p + d * .05 - V((.1 * e * 0, .62, -.16)), p - d * .05 - V((0, .62, -.16))]], lambda q: tint * (1 if e > 0 else .8), lambda c: V((0, 0, -e)))
def mast(x, z, tall=3.6, y=None):
    y = ground_at(x, z) if y is None else y
    tube(stones, (x, y - .5, z), (x, y + tall, z), .09, .06, random.choice(TIMBER), n=6, bevel=0)
    return V((x, y + tall, z))
for (ax, az), (bx, bz), n in (((-13.5, 7.), (-4.6, 11.4), 10), ((13.8, 40.4), (5.6, 44.2), 9), ((-5.2, 57.6), (-5.4, 62.6), 5), ((-5, 84), (-4.6, 91), 7)):
    pennants(mast(ax, az), mast(bx, bz), .7, n)
for e in (-1, 1):
    pennants((e * 5.2 - e * 1.2, DECK + 7.6, 132), (0, DECK + 7.9, 132), .8, 5)

# ---- the country beyond ---------------------------------------------------------------------------------------------------------------------------------------

def lay_far():
    xs, zs = spread((-330, -100, 9), (-100, 100, 3.2), (100, 330, 9)), spread((NORTH - 1, 260, 3), (260, 340, 7), (340, 560, 12))
    x, z = np.meshgrid(xs, zs)
    y = far_height(x, z)
    points, faces, colors = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())], [], []
    n = len(xs)
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            for q in ([k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1], [k * n + i, (k + 1) * n + i + 1, k * n + i + 1]):
                a, b, c = (points[j] for j in q)
                if max(a.y, b.y, c.y) < -16.5:
                    continue
                normal, m = (b - a).cross(c - a).normalized(), (a + b + c) / 3
                green = clamp((normal.y - .72 + .2 * noise.noise(m * .06)) * 6)
                rock_ = CRAG[int(m.y / 5 + 2 * noise.noise(m * .02)) % 5].lerp(DEEP, clamp(.3 - m.y * .01, 0, .5))
                lit = .74 + .34 * max(0, normal.dot(SUN)) + random.uniform(-.03, .03)
                faces.append(q)
                colors.append(aired(rock_.lerp(SNOW.lerp(SNOW_BLUE, .4 + .4 * noise.noise(m * .03)), green) * lit, m.x, m.z))
    far.add(points, faces, colors)
lay_far()
viaduct((-150, 236), (-60, 226), 24, -16, 7)
bastion(20, 12, 226, 11, 9, 15, windows=2); tower_roof(20, 27, 226, 9)
bastion(-22, 14, 230, 8, 8, 9, windows=1)

HORIZON, LOW_, MIDDLE_, ZENITH = lin("f3dcc4"), lin("e3c8c6"), lin("a9b6d8"), lin("6b85c0")
def heaven(p):
    e = clamp((p.y + 10) / 420)
    c = HORIZON.lerp(LOW_, clamp(e * 7)).lerp(MIDDLE_, clamp((e - .08) * 3.6)).lerp(ZENITH, clamp((e - .28) * 1.9))
    return c.lerp(lin("f6e4d2"), clamp(1.5 * noise.noise(V((p.x * .004, p.y * .022, p.z * .004))) - .1) * clamp(1 - e * 2.4) * .6)
dome = [[(sin(a) * cos(e) * 700, sin(e) * 700 - 30, 40 + cos(a) * cos(e) * 700) for a in np.linspace(-pi, pi, 49)] for e in np.radians([-6, 0, 2, 4, 7, 10, 14, 19, 25, 33, 44, 58, 74, 89.9])]
sheet(sky, dome, heaven, lambda c: V((0, 60, 40)) - c)
for x, z, r in ((-30, -14, 9), (-10, -14, 8), (10, -8, 8), (30, 0, 9), (44, 14, 9), (38, 32, 8), (6, 27, 4), (0, 51, 5), (13, 49, 5), (30, 50, 8), (30, 68, 8), (28, 84, 8), (36, 100, 10), (30, 116, 9), (24, 134, 9), (0, 142, 9), (-24, 134, 9), (-32, 118, 9), (-30, 106, 7), (-46, 124, 10), (48, 120, 10), (46, 76, 10)):
    cloud(x, -13.4 + random.uniform(-.8, .6), z, r, 8, fine=True)
for _ in range(46):
    x, z = random.uniform(-190, 190), random.uniform(150, 212)
    cloud(x, -13 + random.uniform(-2, 2), z, random.uniform(9, 17), 7, air=True)
for x, y, z, r in ((-150, 120, 480, 30), (130, 150, 500, 34), (230, 120, 470, 28), (-260, 150, 480, 30)):
    cloud(x, y, z, r, 7, air=True)
sheet(clouds, [[(x, -15.8, z) for x in np.linspace(-360, 360, 9)] for z in np.linspace(-120, 560, 9)], lambda p: aired(highland.MIST, p.x, p.z).lerp(highland.MIST, .5), lambda c: V((0, 1, 0)))

# The mist is Fenlight's: teal in its folds, and warm where the sun is on it.
def misty(c):
    light = clamp((c.z + c.y + c.x) / 3 * 1.5 - .55)
    return lin("7fb0b4").lerp(lin("f7e9da"), light)
clouds.colors = [misty(c) for c in clouds.colors]

# ---- out ------------------------------------------------------------------------------------------------------------------------------------------------------------

modules = [ground, cliffs, stones, plants, lights, far, sky, clouds, rail, span, plank]
print("[land]", {m.name: m.tris() for m in modules}, "total", sum(m.tris() for m in modules), "trees", len(trees), "tufts", tufts, "solids", len(PLACES["solids"]))
objects = export(ROOT / "FBX", modules)
(ROOT / "FBX" / "places.json").write_text(json.dumps(PLACES, indent=1), encoding="utf-8")
objects["LS_Rail"].hide_render = objects["LS_Rail"].hide_viewport = True
objects["LS_Plank"].location = (0, -51, 3)
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "LastSpanLand.blend"), compress=True)

if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    preview(out, list(mats.values())[:-1], material("none", "4a9aa4"), [])
    for n in ("sky", "light"):
        nt = mats[n].node_tree
        emit = nt.nodes.new("ShaderNodeEmission")
        nt.links.new(next(k for k in nt.nodes if k.type == "VERTEX_COLOR").outputs[0], emit.inputs[0])
        nt.links.new(emit.outputs[0], next(k for k in nt.nodes if k.type == "OUTPUT_MATERIAL").inputs[0])
    bpy.data.lights["Sun"].energy = 3.0
    scene, cam = bpy.context.scene, bpy.context.scene.camera
    cam.data.clip_end = 2000
    scene.render.resolution_x, scene.render.resolution_y = 960, 540
    only = next((a[5:].split(",") for a in sys.argv if a.startswith("only=")), None)
    for name, x, y, z, pitch, back in (("01-gate", -19, 9, 2, 50, 18), ("02-first-view", -17, 11, 3, 5, 19), ("03-descent", -3, 7.4, 8.5, 50, 18), ("04-landing", 20, 4, 25, 50, 20), ("05-ledge", 9, 3.4, 36, 50, 18), ("06-shelf", 0, 3, 43, 50, 20),
                                       ("07-farside", 3, 3, 59, 50, 18), ("08-stack", 14, 5.6, 70, 50, 18), ("09-last", 1, 9.4, 87, 50, 18), ("10-approach", 0, 10.5, 96, 20, 26), ("11-head", 0, 10.5, 112, 50, 30), ("12-head-low", 0, 12, 112, 14, 36), ("13-bridge", 0, 11, 130, 30, 24), ("14-whole", 0, 0, 66, 40, 150)):
        if only and name[:2] not in only:
            continue
        a = radians(pitch)
        cam.location = V((-x, -z, y)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(out / f"{name}.png")
        bpy.ops.render.render(write_still=True)
print("PASS")
