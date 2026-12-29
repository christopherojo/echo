"""Claude's fen ferry: the great ferry the Ferry Warden steers, and the marsh it crosses (docs/gameplay/guard-boss-ferry/DESIGN.md).

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=1,2]]
Fenlight's water at dusk, further out: a channel that winds between a bank with houses on stilts and small islands, from one landing to
the other. One shaped land; how a house, a boat, a willow and reeds look is taken from FenlightLand/build.py, so that it is the same country.

Coordinates are Unity's own (x east, y up, z north, metres).
The marsh, all at the origin with its water at height 0. The game carries it past the ferry (east to west) and leans it:
  FF_Land  the ground     FF_Cliff  rock      FF_Stone  everything built      FF_Plants  trees, reeds      FF_Light  windows, lanterns
  FF_Far   hills beyond   FF_Sky, FF_Cloud    FF_Water  the water             FF_Afloat  boats and lilies
The ferry, its deck's planks at height 0, its mast at the origin:
  FF_Ferry (hull, deck, posts, mast)   FF_FerryLight (its corner lanterns)   FF_Wake (foam round it, its height 0 on the water)   FF_Lamp, FF_LampLight (hangs from 0 under the mast's arm)
  FF_RailA, B, C and FF_StumpA, B, C (one piece of rail along x, 4.75, 6.364 and 3.5 m; whole, and what is left of it)
  FF_Ramp (from its hinge along +x, lying down)   FF_LoadA, FF_LoadB (bales, standing on 0)   FF_Lash (the ropes over one)
"""
import ast
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
from highland import *
import highland

random.seed(41)
SEA, DECK, HIGH = 0., 1.6, .05
WEST, EAST = -19.2, 79.2                                               # where the two landings begin; the ferry goes 60 m
mats = {n: material("FF_" + n, "ffffff") for n in ("painted", "leafy", "light", "far", "sky", "cloud", "water", "wake")}
ground, cliffs, stones = Module("FF_Land", mats["painted"]), Module("FF_Cliff", mats["painted"]), Module("FF_Stone", mats["painted"])
plants, lamps, far = Module("FF_Plants", mats["leafy"]), Module("FF_Light", mats["light"]), Module("FF_Far", mats["far"])
sky, clouds, lagoon, afloat = Soft("FF_Sky", mats["sky"]), Soft("FF_Cloud", mats["cloud"]), Module("FF_Water", mats["water"]), Module("FF_Afloat", mats["leafy"])
lights, PLACES = [lamps] * 4, {"lamps": []}
three = lambda *p: [round(float(k), 3) for k in p]
quarter = lambda x, z: 0

# ---- the shape of the marsh ------------------------------------------------------------------------------------------------------

NORTH = 62.
LANDINGS = [curve(n) for n in ([(-28, 0, 1, 6.5), (-38, 4, 1, 8), (-50, 15, 1, 10), (-60, 34, 1, 15)], [(88.6, 0, 1, 6.5), (99, 6, 1, 8.5), (111, 18, 1, 12), (121, 36, 1, 17)])]
ISLES = [((13., 19.5), 4.6), ((33.5, 17.4), 2.5), ((37.6, 20.8), 3.4), ((67., 18.2), 4.), ((62.4, 21.4), 2.4), ((-9.5, 17.6), 1.9), ((1., 60.), 9.)]
bank = lambda x: 28.5 + 5.6 * np.sin(x / 19. + .5) + 2.6 * np.sin(x / 7.9 + 2.) + 1.2 * np.sin(x / 3.7)
def land_in(x, z):
    """How far inside the land a place is (m); below nought it is water."""
    d = np.maximum(z - bank(x), trail(x, z, LANDINGS)[0])
    for (ix, iz), r in ISLES:
        d = np.maximum(d, r - np.hypot((x - ix) * .82, z - iz))
    return d + .9 * rough(x, z, 4.2, 419, 2)
def height(x, z):
    d = land_in(x, z)
    y = np.where(d > 0, .1 + 1.15 * (1 - np.exp(-np.maximum(d, 0) / 1.9)) + .035 * np.maximum(d, 0), np.maximum(d * .55, -2.8))
    quay = trail(x, z, LANDINGS)[0]
    y = np.maximum(y, np.where(quay > .4, 1.25 + .2 * smooth(.4, 3., quay), -9))
    inland = smooth(6, 34, z - bank(x))
    return y + inland * (4.5 + 7 * ridged(x, z, 30, 423, 3)) + np.where(d > 0, .12, .04) * rough(x, z, 1.7, 421, 2)

near = Survey(-104, 164, -30, NORTH + 2)
LANDS, GROUND = land_in(near.x, near.z), height(near.x, near.z)
PATCH, FINE = rough(near.x, near.z, 6, 431), rough(near.x, near.z, 1.4, 433, 2)
at_ = lambda field: (lambda x, z: near.at(field, x, z))
land_at, ground_at, patch_at, fine_at = (at_(f) for f in (LANDS, GROUND, PATCH, FINE))
path_at, inside_at, free = ground_at, (lambda x, z: -5.), (lambda x, z, by=0.: True)
AIR = lin("7f7fc0")
def aired(c, x, z):
    d = math.hypot(max(abs(x - 30) - 60, 0), z)
    return c.lerp(AIR, 1 - math.exp(-max(0, d - 70) / 230))

# How Fenlight is built: its own colours and its own hands, read out of its file.
WANTED = {"paper", "panes", "awning", "stilt_house", "pile", "boat", "lily", "willow", "lilac", "blades", "surface", "heaven"}
for node in ast.parse((ROOT.parent / "FenlightLand" / "build.py").read_text(encoding="utf-8")).body:
    if isinstance(node, ast.FunctionDef) and node.name in WANTED or isinstance(node, ast.Assign) and all(
            n.id.rstrip("_").isupper() and n.id not in ("INSIDE", "PATH", "GROUND", "PATCH", "FINE", "BOARDS", "LANDS", "PLACES", "EDGE", "OPEN", "SEEN", "SEEN_Y", "BEAM_DROP", "ROOT", "AIR", "RX", "RY", "RZ", "WATER")
            for t in node.targets for n in ast.walk(t) if isinstance(n, ast.Name)):
        try:
            exec(compile(ast.Module([node], []), "FenlightLand", "exec"))
        except NameError:
            pass                                                       # something about its own ground, not a colour
settle(inside_at=inside_at, path_at=path_at, ground_at=ground_at, patch_at=patch_at, fine_at=fine_at, built_at=land_at, free=free, aired=aired, near=near,
       cliffs=cliffs, stones=stones, plants=plants, lights=lamps, far=far, clouds=clouds,
       CRAG=CRAG_, WARM=lin("9b8ba6"), DEEP=lin("3c3a66"), SNOW=MEADOW, SNOW_BLUE=MEADOW_DARK,
       PACKED=lin("8d8199"), GROUT=lin("5b5474"), MIST=lin("8f8ecb"), PAVE=PAVERS, MASON=STONEWORK, TILE=SLATE, CRIMSON=VIOLET, CRIMSON_DARK=VIOLET_DARK)
bedrock, distant = highland.bedrock, highland.distant
SUN = getattr(highland, "SUN", V((-.45, .75, -.48)).normalized())

def lay_ground():
    xs, zs = spread((-104, -62, 1.75), (-62, 126, .55), (126, 163, 1.75)), spread((-30, -8, 1.4), (-8, 40, .55), (40, NORTH + 1.5, 1.5))
    x, z = np.meshgrid(xs, zs)
    step = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    rng = np.random.default_rng(41)
    x, z = x + rng.uniform(-1, 1, x.shape) * .3 * step, z + rng.uniform(-1, 1, x.shape) * .3 * step
    y, d = height(x.ravel(), z.ravel()).reshape(x.shape), land_in(x, z)
    n, m, index, points, faces, colors = len(xs), len(zs), {}, [], [], []
    def corner(k, i):
        if (k, i) not in index:
            index[k, i] = len(points)
            points.append(V((x[k, i], y[k, i], z[k, i])))
        return index[k, i]
    def paint(k, i, up, tone):
        px, py, pz = x[k, i], y[k, i], z[k, i]
        bit = fine_at(px, pz)
        if py < .3:
            c = MUD.lerp(MUD_WET, clamp(.3 - patch_at(px, pz) * .9 - bit * .5 + (.1 - py) * .6))
            return c.lerp(SLIME, clamp(1.6 * (noise.noise(V((px * .13, 3, pz * .13))) + .05) + bit * .4, 0, .65)) * tone
        if up < .7:
            return rock_at(px, py, pz, bit).lerp(SLIME, clamp((1. - py) * .5, 0, .6)) * tone
        return MEADOW.lerp(MEADOW_DARK, clamp(.4 + patch_at(px, pz) * .8 - bit * .3)) * tone
    for k in range(m - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            if max(y[q] for q in ring) < -1.3:
                continue                                               # too deep to be seen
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

channel = lambda x, z, by=0.: abs(z) < 13.2 + by and WEST - 2 < x < EAST + 2   # where the ferry goes: nothing stands in it
placed, tries = 0, 0
while placed < 130 and tries < 30000:
    tries += 1
    x, z = random.uniform(-70, 134), random.uniform(-20, 48)
    h, d = ground_at(x, z), land_at(x, z)
    r = random.uniform(.35, .9) if random.random() < .72 else random.uniform(1., 2.1)
    if h < -1.1 or channel(x, z, r + .5) or not -2.2 < d < 3.5 or max(abs(ground_at(x + 1, z) - h), abs(ground_at(x, z + 1) - h)) > 1.1:
        continue
    if trail(np.array(x), np.array(z), LANDINGS)[0] > .3:
        continue
    rock((x, h + r * .25, z), (r * 2, r * random.uniform(1.2, 1.8), r * random.uniform(1.4, 2)), random.uniform(0, 180), random.uniform(-14, 14), random.uniform(-14, 14), n=12, bevel=.05)
    placed += 1
# Tall ones, for the way to be told by.
for x, z, w, tall in ((35.4, 19.4, 2.6, 4.6), (33.4, 17.6, 1.7, 2.8), (38.9, 21.6, 1.9, 3.), (-44, 30, 3., 4.), (75.4, 30.6, 3.2, 5.4), (78.6, 32.2, 2.2, 3.4), (20, 34, 2.6, 4.4)):
    rock((x, max(ground_at(x, z), -.8) + tall * .34, z), (w, tall, w * .85), random.uniform(0, 90), random.uniform(-6, 6), random.uniform(-6, 6), n=18, bevel=.06)

def sea(module, xs, zs, wanted, y, foam):
    """Water whose streaks lie along the ferry's way and run past it. Vertex red is foam, green how fast it runs."""
    points, faces, colors, uvs, keep = [], [], [], [], {}
    def corner(i, k):
        if (i, k) not in keep:
            keep[i, k] = len(points)
            points.append(V((xs[i], y, zs[k]))); uvs.append((zs[k] * .6, -xs[i] * .35))
        return keep[i, k]
    for k in range(len(zs) - 1):
        for i in range(len(xs) - 1):
            ring = [(i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k)]
            if any(wanted(xs[a], zs[b]) for a, b in ring):
                faces.append([corner(*q) for q in ring])
                colors.append([V((foam(xs[a], zs[b]), 1, 0)) for a, b in ring])
    module.add(points, faces, colors, uvs)
sea(lagoon, np.arange(-150, 214.1, 4.), np.arange(-72, NORTH + 6.1, 4.), lambda x, z: z < 52, SEA, lambda x, z: clamp(.34 - abs(ground_at(clamp(x, -103, 163), clamp(z, -29, 60)) + .15) * 1.1, 0, .34) if -100 < x < 160 and z > -28 else 0.)

# ---- the landings ----------------------------------------------------------------------------------------------------------------

def landing(x0, x1):
    """A jetty of planks on piles, 10 m wide, from the water's edge to where the ferry's ramp comes down."""
    out = 1 if x1 > x0 else -1
    a = x0
    while (x1 - a) * out > 0:
        cuts = [-5.] + sorted(random.uniform(-3, 3) for _ in range(2)) + [5.]
        for c, d in zip(cuts, cuts[1:]):
            box(stones, (a, DECK - .06 + random.uniform(-.012, .012), (c + d) / 2), (.42, .12, d - c - .04), random.uniform(-.5, .5), tint=random.choice(PLANK) * random.uniform(.92, 1.08), bevel=.018, ao=.1, jitter=.04)
        a += .46 * out
    for e in (-1, 1):
        box(stones, ((x0 + x1) / 2, DECK - .28, e * 4.7), (abs(x1 - x0), .34, .3), tint=TIMBERS[2], bevel=.03)
        for x in np.linspace(x0, x1, 5):
            pile(x, e * 5.1, DECK + 1.05, .2, foot=-2.6, cap=True)
        for x, y in zip(np.linspace(x0, x1, 5), np.linspace(x0, x1, 5)[1:]):
            for h in (.55, .95):
                rope((x, DECK + h, e * 5.1), (y, DECK + h, e * 5.1), .12, .04, 5)
    for z in (-3., 0, 3.):
        for x in np.linspace(x0, x1, 4):
            pile(x, z, DECK - .12, .19, foot=-2.6)
    for e in (-1, 1):
        x, z = x0 + .35 * out, e * 5.1
        tube(stones, (x, DECK, z), (x, DECK + 3., z), .12, .1, TIMBERS[3], n=7, bevel=.02)
        box(stones, (x, DECK + 2.8, z - e * .45), (.12, .1, 1.2), tint=TIMBERS[3], bevel=.02)
        lump(stones, (x, DECK + 3.08, z), .14, GOLD, squash=.8, n=7, bevel=0, ao=0)
        paper(x, DECK + 2.75, z - e * .85, 1.3)
landing(WEST, -27.6)
landing(EAST, 88.2)

# ---- those who live here ------------------------------------------------------------------------------------------------------------

HOMES = [(-46., 26., 5.6, 4.4, 2.6, 2), (-37.4, 24.6, 4.6, 3.8, 2.4, 1), (-28.6, 28.2, 6.2, 4.4, 2.6, 2), (-20.4, 23., 4.4, 3.6, 2.4, 1), (-13., 28.6, 5., 4., 2.5, 1),
         (44.4, 24.6, 4.6, 3.8, 2.4, 1), (51.2, 27.6, 6., 4.4, 2.6, 2), (57.6, 25., 4.2, 3.6, 2.4, 1),
         (86.6, 27.8, 4.8, 4., 2.5, 1), (94.4, 30.6, 6.4, 4.6, 2.6, 2), (104.6, 40., 5.4, 4.2, 2.6, 1), (3.4, 37., 5., 4., 2.5, 2), (24.6, 39.6, 5.4, 4.2, 2.5, 1)]
for x, z, w, d, h, floors in HOMES:
    stilt_house(x, z, w, d, h, floors, max(1.35, ground_at(x, z) + .5) + random.uniform(-.1, .25))
for (x, z, w, *_), (x1, z1, w1, *_ ) in ((HOMES[1], HOMES[0]), (HOMES[3], HOMES[2]), (HOMES[5], HOMES[6]), (HOMES[7], HOMES[6])):
    a, b = V((x, 0, z - 2.6)), V((x1, 0, z1 - 3.))
    d = b - a
    for k in range(int(d.length / .5)):
        c = a.lerp(b, (k + .5) / int(d.length / .5))
        box(stones, (c.x, 1.3, c.z), (1.4, .08, .46), degrees(math.atan2(d.x, d.z)), tint=random.choice(PLANK), bevel=0, ao=0)
        if k % 6 == 0:
            pile(c.x, c.z, 1.25, .13)
# Lanterns on the islands, for whoever comes in the fog.
for x, z in ((14.6, 17.2), (66., 16.2), (-9.4, 17.2)):
    y = ground_at(x, z)
    tube(stones, (x, y - .3, z), (x, y + 2.9, z), .1, .085, TIMBERS[3], n=7, bevel=.02)
    box(stones, (x + .42, y + 2.8, z), (1.2, .1, .12), tint=TIMBERS[3], bevel=.02)
    paper(x + .84, y + 2.75, z, 1.25)

for x, z, long, yaw, cover in ((-30.6, 12.6, 5.4, 74, True), (-22., 14.6, 3.8, 20, False), (6., 23.6, 4.2, 60, False), (26.8, 21.6, 5.6, 82, True), (49., 18.8, 4., -40, False),
                               (76.6, 21.4, 5.8, 66, True), (90.6, -10.4, 4.4, 34, False), (-33., -10.6, 4.6, -30, False), (59.4, 16.4, 3.6, 12, False)):
    boat(x, z, long, yaw, cover)
for _ in range(150):
    px, pz = random.uniform(-60, 124), random.uniform(-26, 34)
    for _ in range(random.randrange(4, 12)):
        x, z, r = px + random.gauss(0, 1.4), pz + random.gauss(0, 1.1), random.uniform(.22, .55)
        if ground_at(x, z) < -.35 and not channel(x, z, -.6):
            lily(x, z, r)

# ---- what grows ----------------------------------------------------------------------------------------------------------------------

trees, tries = [], 0
def clear(x, z, r):
    return all(math.hypot(x - p, z - q) > r for p, q in trees) and not any(abs(x - h[0]) < h[2] / 2 + r * .5 and -h[3] / 2 - r < z - h[1] < h[3] / 2 + r * .4 for h in HOMES)
for x, z, tall in ((11.8, 20.6, 6.6), (68., 19.6, 6.2), (-42., 7.4, 6.8), (102.6, 9.4, 7.), (-55, 21, 7), (40.6, 27.6, 6.4), (-5.4, 27, 6.4)):
    trees.append((x, z)); willow(x, z, tall)
while len(trees) < 54 and tries < 40000:
    tries += 1
    x, z = random.uniform(-96, 156), random.uniform(16, 58)
    h, tall = ground_at(x, z), random.uniform(4.5, 7.6)
    if h < .7 or land_at(x, z) < 1.2 or not clear(x, z, 5.4) or max(abs(ground_at(x + .8, z) - h), abs(ground_at(x, z + .8) - h)) > 1.:
        continue
    trees.append((x, z))
    if random.random() < .4:
        willow(x, z, tall)
    else:
        lilac(x, z, random.uniform(1.4, 2.8))
bushes, tries = 0, 0
while bushes < 90 and tries < 40000:
    tries += 1
    x, z, r = random.uniform(-70, 134), random.uniform(-20, 44), random.uniform(.5, 1.15)
    if ground_at(x, z) < .35 or channel(x, z, 1) or not clear(x, z, 1.7) or trail(np.array(x), np.array(z), LANDINGS)[0] > 2 or noise.noise(V((x * .1, 9, z * .1))) < -.05:
        continue
    bushes += 1
    lilac(x, z, r)
reeds, tries = 0, 0
while reeds < 640 and tries < 90000:
    tries += 1
    x, z = random.uniform(-66, 130), random.uniform(-22, 38)
    h = ground_at(x, z)
    if not (-.9 < h < .4) or channel(x, z, .4) or noise.noise(V((x * .14, 5, z * .14))) < -.1 or any(abs(x - q[0]) < q[2] / 2 + .6 and abs(z - q[1]) < q[3] / 2 + 1. for q in HOMES):
        continue
    reeds += 1
    golden = noise.noise(V((x * .07, 11, z * .07))) > .12
    blades(plants, x, h - .1, z, random.randrange(8, 13), -h + random.uniform(1.1, 2.), DRYREED if golden else REED, .065, .4, .3 if golden else .12)

# ---- the country beyond -----------------------------------------------------------------------------------------------------------------

def far_height(x, z):
    return -3 + smooth(66, 220, z) * (16 + 62 * ridged(x, z, 120, 443, 4)) + 9 * rough(x, z, 40, 447, 3) - 30 * smooth(300, 640, z) * smooth(160, 20, np.abs(x + 30))
def lay_far():
    xs, zs = spread((-420, -108, 10), (-108, 168, 4), (168, 480, 10)), spread((NORTH - 2, 110, 4), (110, 300, 8), (300, 640, 13))
    x, z = np.meshgrid(xs, zs)
    y = far_height(x, z)
    rim = height(np.clip(x, -103, 163).ravel(), np.full(x.size, NORTH + 1.)).reshape(x.shape)
    blend = smooth(NORTH + 30, NORTH, z)
    y = y * (1 - blend) + (rim - .4) * blend
    points, faces, colors = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())], [], []
    n = len(xs)
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            for q in ([k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1], [k * n + i, (k + 1) * n + i + 1, k * n + i + 1]):
                a, b, c = (points[j] for j in q)
                normal, m = (b - a).cross(c - a).normalized(), (a + b + c) / 3
                rock_ = highland.CRAG[int(m.y / 5 + 3 * noise.noise(m * .02)) % 5].lerp(highland.DEEP, .2)
                top = MEADOW_DARK.lerp(lin("5b7f86"), clamp(.5 + noise.noise(m * .02)))
                faces.append(q)
                colors.append(aired(rock_.lerp(top, clamp((normal.y - .6) * 5)) * (.74 + .34 * max(0, normal.dot(SUN)) + random.uniform(-.025, .025)), m.x, m.z))
    far.add(points, faces, colors)
lay_far()
dome = [[(30 + sin(a) * cos(e) * 760, sin(e) * 760 - 40, 40 + cos(a) * cos(e) * 760) for a in np.linspace(-pi, pi, 61)] for e in np.radians([-9, -3, 0, 2, 4, 6, 8, 11, 14, 18, 22, 27, 33, 41, 52, 66, 89])]
sheet(sky, dome, heaven, lambda c: V((30, 60, 40)) - c)
highland.settle(MIST=lin("9a93d6"))
for _ in range(34):
    z = random.uniform(120, 460)
    cloud(30 + random.uniform(-1, 1) * (110 + z * .6), 2 + z * .04 + random.uniform(-3, 4), z, 9 + z * .06, 6, air=True)
for x, y, z, r in ((-170, 130, 480, 32), (150, 150, 500, 34), (300, 110, 460, 28), (-290, 160, 480, 30), (20, 180, 520, 26)):
    cloud(x, y, z, r, 7, air=True)

# ==== the ferry ===========================================================================================================================

HX, HZ, CUT = 14., 10.5, 4.5
ferry, glow = Module("FF_Ferry", mats["painted"]), Module("FF_FerryLight", mats["light"])
CORNERS = [(CUT - HX, HZ), (HX - CUT, HZ), (HX, HZ - CUT), (HX, CUT - HZ), (HX - CUT, -HZ), (CUT - HX, -HZ), (-HX, CUT - HZ), (-HX, HZ - CUT)]
half = lambda z: HX - max(0, abs(z) - (HZ - CUT))
IRON = lin("3d3a52")

z, row = -HZ + .2, 0
while z < HZ:
    h, x = half(abs(z) + .2) - .2, None
    cuts = [-h]
    a = -h + (random.uniform(1.4, 4.4))
    while a < h - 1.2:
        cuts.append(a)
        a += random.uniform(3., 5.4)
    cuts.append(h)
    for a, b in zip(cuts, cuts[1:]):
        worn = clamp(1.15 - math.hypot((a + b) / 2, z * 1.2) / 13)      # paler where most have walked
        box(ferry, ((a + b) / 2, -.06 + random.uniform(-.008, .008), z), (b - a - .035, .12, .42), random.uniform(-.12, .12), tint=random.choice(PLANK).lerp(lin("a58088"), worn * .3) * random.uniform(.9, 1.08), bevel=.018, ao=.1, jitter=.04)
        for e in (a + .16, b - .16):
            lump(ferry, (e, .0, z), .032, IRON, squash=.35, n=5, bevel=0, ao=0)
    z += .457
    row += 1
hull(ferry, [V((x * .985, -.2, z * .985)) for x, z in CORNERS] + [V((x * .86, -3.6, z * .84)) for x, z in CORNERS], TIMBERS[1], bevel=.05, ao=.35)
for (ax, az), (bx, bz) in zip(CORNERS, CORNERS[1:] + CORNERS[:1]):
    long, yaw = math.hypot(bx - ax, bz - az), degrees(math.atan2(-(bz - az), bx - ax))
    mx, mz, ox, oz = (ax + bx) / 2, (az + bz) / 2, (bz - az), -(bx - ax)
    size = math.hypot(ox, oz)
    ox, oz = -ox / size, -oz / size
    box(ferry, (mx - ox * .3, .0, mz - oz * .3), (long + .2, .18, .72), yaw, tint=TIMBERS[2], bevel=.035, ao=.15)
    for k in range(4):                                                 # strakes on her side
        s = .06 + k * .13
        box(ferry, (mx - ox * s, -.45 - k * .62, mz - oz * s), (long + .1 - k * .15, .54, .24), yaw, tint=TIMBERS[k % 4] * random.uniform(.92, 1.06), bevel=.03, ao=.3)
    box(ferry, (mx + ox * .08, -.32, mz + oz * .08), (long + .1, .13, .12), yaw, tint=GOLD * .8, bevel=.02, ao=0)
    for t in np.arange(.8, long - .6, 1.9):                            # rope fenders
        x, z = ax + (bx - ax) * t / long + ox * .26, az + (bz - az) * t / long + oz * .26
        tube(ferry, (x, -.35, z), (x, -1.15, z), .15, .17, ROPE * .75, n=8, bevel=.03, ao=.3)
        for y in (-.55, -.95):
            tube(ferry, (x, y, z), (x, y - .07, z), .19, .19, TIMBERS[0], n=8, bevel=0, ao=0)

def post(module, x, z, tall, r=.13):
    tube(module, (x, -.3, z), (x, tall, z), r, r * .9, random.choice(TIMBERS), n=8, bevel=.02)
    tube(module, (x, tall * .72, z), (x, tall * .72 + .1, z), r * 1.15, r * 1.15, IRON, n=8, bevel=0, ao=0)
    lump(module, (x, tall + .03, z), r * 1.35, GOLD, squash=.6, n=8, bevel=0, ao=0)
IN = .22                                                               # posts and rail stand this far in from the edge
def rails():
    """The deck's rail in the pieces the game knows (FerryDeck.cs)."""
    for i, ((ax, az), (bx, bz)) in enumerate(zip(CORNERS, CORNERS[1:] + CORNERS[:1])):
        a, b = V((ax, 0, az)), V((bx, 0, bz))
        long = (b - a).length
        cuts = [0, (long - 5) / 2, (long + 5) / 2, long] if i in (2, 6) else list(np.linspace(0, long, max(1, round(long / 4.75)) + 1))
        for s, t in zip(cuts, cuts[1:]):
            yield i, a.lerp(b, s / long), a.lerp(b, t / long)
for i, a, b in rails():
    out_ = V((a.z - b.z, 0, b.x - a.x)).normalized()                     # clockwise from above: outward is to the left
    p = a - out_ * IN
    corner_ = any(math.hypot(a.x - x, a.z - z) < .01 for x, z in CORNERS)
    post(ferry, p.x, p.z, 2.5 if corner_ else 1.25, .16 if corner_ else .13)
    if corner_:
        d = V((a.x, 0, a.z)).normalized()
        box(ferry, (p.x + d.x * .3, 2.3, p.z + d.z * .3), (.1, .09, .95), degrees(math.atan2(d.x, d.z)), tint=TIMBERS[3], bevel=.02)
        paper(p.x + d.x * .62, 2.26, p.z + d.z * .62, .95, into=glow, trim=ferry, listed=False)

# The mast: thick, short, banded; an arm toward the camera for the lamp, and a board with little shoes on it.
tube(ferry, (0, -.3, 0), (0, .5, 0), .72, .6, TIMBERS[0], n=12, bevel=.04, ao=.3)
tube(ferry, (0, .4, 0), (0, 6.4, 0), .46, .34, TIMBERS[3], n=12, bevel=.03, ao=.25)
for y, r in ((.55, .52), (2.1, .47), (3.6, .435), (5.2, .4)):
    tube(ferry, (0, y, 0), (0, y + .16, 0), r, r, IRON, n=12, bevel=.01, ao=0)
lump(ferry, (0, 6.45, 0), .42, GOLD, squash=.6, n=10, bevel=0, ao=0)
box(ferry, (0, 5.75, -.62), (.2, .22, 1.9), tint=TIMBERS[2], bevel=.03)
tube(ferry, (0, 5.0, -.34), (0, 5.68, -1.0), .06, .06, IRON, n=6, bevel=0, ao=0)
for a in (35, 145, 215, 325):                                          # stays
    rope_end = V((cos(radians(a)) * 1.5, .06, sin(radians(a)) * 1.5))
    lump(ferry, rope_end, .1, IRON, squash=.7, n=7, bevel=0, ao=0)
box(ferry, (0, 1.5, -.5), (1.9, .16, .1), tint=PLANK[2], bevel=.02, ao=.1)
SHOES = [lin(h) for h in ("c8743c", "7a8fc8", "b9525c", "d8b45c", "7da06a")]
for k, tint in enumerate(SHOES):
    x = -.76 + k * .38
    for e in (-.07, .07):
        drop = random.uniform(.22, .32)
        tube(ferry, (x + e * .3, 1.46, -.57), (x + e, 1.46 - drop, -.6), .012, .012, LINEN, n=4, bevel=0, ao=0)
        hull(ferry, [V((x + e + dx * .05, 1.46 - drop - dy, -.6 + dz)) for dx in (-1, 1) for dy, dz in ((0, .045), (0, -.03), (.09, -.12), (.13, -.11), (.13, .05))], tint * random.uniform(.92, 1.05), bevel=.012, ao=.1)
# Coils of rope and a bucket or two along the edge, where nobody trips over them.
for x, z in ((-10.6, 8.2), (10.8, -8.), (-10.9, -8.), (10.6, 8.2)):
    for k in range(4):
        for a in np.linspace(0, 2 * pi, 13)[:-1]:
            r = .42 - k * .045
            tube(ferry, (x + cos(a) * r, .1 + k * .1, z + sin(a) * r), (x + cos(a + .53) * r, .1 + k * .1, z + sin(a + .53) * r), .062, .062, ROPE * random.uniform(.85, 1.), n=5, bevel=0, ao=0)

# Foam where the water meets her, and a little of it behind her. Lies on the water, its middle under the mast.
wake = Module("FF_Wake", mats["wake"])
def foam_at(x, z):
    ax, az = abs(x), abs(z)
    out = max(ax - HX, az - HZ, (ax + az - (HX + HZ - CUT)) / math.sqrt(2))
    behind = clamp(1 - (-x - HX) / 11) * clamp(1.25 - az / 8.) if x < -HX + 1 else 0
    return max(clamp(.74 - max(out + .3, 0) * .36, 0, .74), .56 * behind)
sea(wake, np.arange(-HX - 12, HX + 3.1, .5), np.arange(-HZ - 3, HZ + 3.1, .5), lambda x, z: foam_at(x, z) > .3 and foam_at(x * .93, z * .93) > 0 and max(abs(x) - HX, abs(z) - HZ, (abs(x) + abs(z) - (HX + HZ - CUT)) / math.sqrt(2)) > -1.6, .02, foam_at)

lamp_, heart = Module("FF_Lamp", mats["painted"]), Module("FF_LampLight", mats["light"])
for k in range(4):
    tube(lamp_, (0, -k * .17, 0), (0, -k * .17 - .12, 0), .035, .035, IRON, n=5, bevel=0, ao=0)
paper(0, -.6, 0, 1.75, into=heart, trim=lamp_, listed=False)
tube(lamp_, (0, -2.25, 0), (0, -2.75, 0), .05, .015, VIOLET, n=6, bevel=0, ao=0)

pieces = [ferry, glow, wake, lamp_, heart]
for name, long in (("A", 4.75), ("B", CUT * math.sqrt(2)), ("C", 3.5)):
    whole, stump = Module("FF_Rail" + name, mats["painted"]), Module("FF_Stump" + name, mats["painted"])
    pieces += [whole, stump]
    ends = np.linspace(-long / 2 + .1, long / 2 - .1, 3 if long < 5.5 else 4)
    def line_(module, a, b, sag, r=.045):
        way = [V(a).lerp(V(b), t) - V((0, sag * 4 * t * (1 - t), 0)) for t in np.linspace(0, 1, 7)]
        for p, q in zip(way, way[1:]):
            tube(module, p, q, r, r, ROPE, n=6, bevel=0, ao=0)
    for x in ends[1:-1]:
        post(whole, x, 0, 1.12, .11)
        tube(stump, (x, -.2, 0), (x, .3, 0), .11, .1, TIMBERS[1], n=8, bevel=.01)
        for _ in range(4):
            dx, dz = random.uniform(-.07, .07), random.uniform(-.07, .07)
            hull(stump, [V((x + dx + i * .03, .26, dz + j * .03)) for i in (-1, 1) for j in (-1, 1)] + [V((x + dx * 1.5, random.uniform(.36, .52), dz * 1.5))], PLANK[2], bevel=0, ao=0)
    for a, b in zip(ends, ends[1:]):
        for h, sag in ((.98, .1), (.6, .12)):
            line_(whole, (a, h, 0), (b, h, 0), sag)
    box(whole, (0, .24, 0), (long - .16, .2, .07), tint=PLANK[1], bevel=.02, ao=.1)
    for e in (-1, 1):
        x = e * (long / 2 - .12)
        box(stump, (x - e * .32, .22, 0), (.6, .19, .07), roll=random.uniform(4, 9) * -e, tint=PLANK[1], bevel=.02, ao=.1)
        for h in (.98, .6):
            line_(stump, (x, h, 0), (x - e * .16, h - .62, -.05), .0, .04)
            for _ in range(3):
                tube(stump, (x - e * .16, h - .62, -.05), (x - e * random.uniform(.12, .26), h - random.uniform(.74, .84), random.uniform(-.12, .04)), .016, .006, ROPE, n=4, bevel=0, ao=0)

ramp = Module("FF_Ramp", mats["painted"])
for k in range(11):
    box(ramp, (.26 + k * .465, -.06, 0), (.43, .12, 4.7), random.uniform(-.3, .3), tint=random.choice(PLANK) * random.uniform(.92, 1.08), bevel=.02, ao=.1)
for e in (-1, 1):
    box(ramp, (2.6, -.02, e * 2.38), (5.2, .24, .2), tint=TIMBERS[2], bevel=.03)
    box(ramp, (2.6, -.16, e * 1.2), (5.1, .14, .24), tint=TIMBERS[1], bevel=.02)
    for x in (.3, 2.6, 4.9):
        lump(ramp, (x, .12, e * 2.38), .07, GOLD, squash=.5, n=7, bevel=0, ao=0)
tube(ramp, (0, -.06, -2.45), (0, -.06, 2.45), .1, .1, IRON, n=8, bevel=0, ao=0)

straw = [lin(h) for h in ("c9a25a", "b88f4a", "d8b56c", "a9803f")]
bale = Module("FF_LoadA", mats["painted"])                                # reeds, cut and bound: stands on its end
for ring_, (r, count) in enumerate(((.6, 22), (.38, 14), (.15, 6))):
    for k in range(count):
        a = k * 2 * pi / count + ring_ * .3
        x, z = cos(a) * r, sin(a) * r
        lean = random.uniform(1.02, 1.1)
        tube(bale, (x * 1.04, 0, z * 1.04), (x * .9, .58, z * .9), .105, .092, random.choice(straw) * random.uniform(.86, 1.04), n=6, bevel=0, ao=.25)
        tube(bale, (x * .9, .56, z * .9), (x * lean, 1.06 + random.uniform(-.06, .09), z * lean), .092, .07, random.choice(straw) * random.uniform(.95, 1.12), n=6, bevel=0, ao=0)
for y, r in ((.3, .74), (.58, .69), (.84, .73)):
    tube(bale, (0, y, 0), (0, y + .09, 0), r, r, VIOLET_DARK if y == .58 else ROPE * .8, n=16, bevel=.01, ao=0)
sack = Module("FF_LoadB", mats["painted"])                                # household goods in a violet cloth, tied at the top
rows = [[V((cos(a) * r * (1 + .045 * sin(a * 5 + h * 4)), h, sin(a) * r * (1 + .045 * cos(a * 4 + h * 3)))) for a in np.linspace(0, 2 * pi, 17)] for h, r in ((0, .6), (.12, .7), (.45, .74), (.75, .69), (.95, .5), (1.05, .22), (1.09, .1))]
sheet(sack, rows, lambda p: VIOLET.lerp(VIOLET_DARK, clamp(.75 - p.y * .75 + .2 * sin(math.atan2(p.z, p.x) * 5))), lambda c: V((c.x, .3, c.z)))
for y in (.5,):
    tube(sack, (0, y - .04, 0), (0, y + .06, 0), .765, .765, ROPE * .85, n=16, bevel=.01, ao=0)
for a in np.linspace(0, 2 * pi, 6)[:-1]:
    hull(sack, [V((cos(a + d) * r, y, sin(a + d) * r)) for d, r, y in ((-.5, .07, 1.06), (.5, .07, 1.06), (-.3, .3, 1.2), (.3, .3, 1.24), (0, .16, 1.1))], VIOLET * random.uniform(.95, 1.15), bevel=.01, ao=0)
for a in (.6, 2.7, 4.4):
    tube(sack, (cos(a) * .52, .7, sin(a) * .52), (cos(a) * .66, 1.0, sin(a) * .66), .07, .05, random.choice((GOLD, TIMBERS[3], LINEN)), n=7, bevel=.01, ao=0)
lash = Module("FF_Lash", mats["painted"])                                  # over the top, to four rings in the deck
for a in (45, 135, 225, 315):
    c, s = cos(radians(a)), sin(radians(a))
    way = [V((c * r, y, s * r)) for r, y in ((0, 1.22), (.4, 1.2), (.74, .98), (.86, .55), (1.12, .07))]
    for p, q in zip(way, way[1:]):
        tube(lash, p, q, .055, .055, lin("e8d2a0"), n=6, bevel=0, ao=0)
    lump(lash, (c * 1.14, .05, s * 1.14), .12, GOLD, squash=.7, n=8, bevel=0, ao=0)
lump(lash, (0, 1.24, 0), .13, lin("e8d2a0"), squash=.8, n=8, bevel=0, ao=0)
pieces += [ramp, bale, sack, lash]

# ---- out ---------------------------------------------------------------------------------------------------------------------------------

modules = [ground, cliffs, stones, plants, lamps, far, sky, clouds, lagoon, afloat, *pieces]
for m in modules:
    print("[ferry] %-14s %7d triangles" % (m.name, m.tris()))
print("[ferry] all", sum(m.tris() for m in modules), "trees", len(trees), "bushes", bushes, "reeds", reeds, "rail pieces", len(list(rails())))
objects = export(ROOT / "FBX", modules)
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "FenFerry.blend"))

if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    only = [a[5:].split(",") for a in sys.argv if a.startswith("only=")]
    def put_at(name, at, yaw=0., copy=False):
        o = objects[name]
        if copy:
            o = o.copy()
            bpy.context.scene.collection.objects.link(o)
        o.location, o.rotation_euler = (-at[0], -at[2], at[1]), (0, 0, -radians(yaw))
        return o
    GONE = float(next((a[5:] for a in sys.argv if a.startswith("gone=")), 0))
    for name in ("FF_Ferry", "FF_FerryLight"):
        put_at(name, (GONE, DECK, 0))
    for name in ("FF_Lamp", "FF_LampLight"):
        put_at(name, (GONE, DECK + 5.65, -1.35))
    for k, (i, a, b) in enumerate(rails()):
        long = (b - a).length
        if long > 4.9 and i in (2, 6):
            o = put_at("FF_Ramp", (GONE + (14 if i == 2 else -14), DECK, 0), 0, True)
            o.rotation_euler = (0, radians(80) * (1 if i == 2 else 1), 0) if i == 2 else (0, radians(-80), pi)
            continue
        kind = "A" if abs(long - 4.75) < .1 else "B" if long > 5 else "C"
        out_ = V((a.z - b.z, 0, b.x - a.x)).normalized()
        m = (a + b) / 2 - out_ * IN
        put_at(("FF_Stump" if k == 5 else "FF_Rail") + kind, (GONE + m.x, DECK, m.z), degrees(math.atan2(-(b.z - a.z), b.x - a.x)), True)
    for k, (x, z) in enumerate(((-8, 5.5), (0, 7.4), (8, 5.5), (8, -5.5), (0, -7.4), (-8, -5.5))):
        put_at("FF_LoadA" if k % 2 == 0 else "FF_LoadB", (GONE + x, DECK, z), k * 40, True)
        if k != 3:
            put_at("FF_Lash", (GONE + x, DECK, z), 0, True)
    for name in ("FF_Wake", "FF_Ramp", "FF_RailA", "FF_RailB", "FF_RailC", "FF_StumpA", "FF_StumpB", "FF_StumpC", "FF_LoadA", "FF_LoadB", "FF_Lash"):
        objects[name].hide_render = True
    preview(out, [m for n, m in mats.items() if n not in ("water", "wake")], material("none", "4a9aa4"), [])
    for n in ("sky", "light", "water"):
        mats[n].use_nodes = True
        nt = mats[n].node_tree
        if n == "water":
            nt.nodes.clear()
            glossy, end = nt.nodes.new("ShaderNodeBsdfPrincipled"), nt.nodes.new("ShaderNodeOutputMaterial")
            glossy.inputs["Base Color"].default_value, glossy.inputs["Roughness"].default_value = (*lin("2a3a8c"), 1), .12
            nt.links.new(glossy.outputs[0], end.inputs[0])
            continue
        emit = nt.nodes.new("ShaderNodeEmission")
        nt.links.new(next(k for k in nt.nodes if k.type == "VERTEX_COLOR").outputs[0], emit.inputs[0])
        nt.links.new(emit.outputs[0], next(k for k in nt.nodes if k.type == "OUTPUT_MATERIAL").inputs[0])
    bpy.data.lights["Sun"].energy, bpy.data.lights["Sun"].color = 2.4, (.86, .82, 1.)
    scene, cam = bpy.context.scene, bpy.context.scene.camera
    cam.data.clip_end = 2000
    scene.render.resolution_x, scene.render.resolution_y = 1280, 720
    cam.data.sensor_fit, cam.data.angle = "VERTICAL", radians(40)
    for name, x, y, z, pitch, back in (("1-deck", GONE, DECK, 0, 40, 29), ("2-low", GONE, DECK, 2, 20, 34), ("3-mast", GONE, DECK + 2, 0, 24, 9), ("4-load", GONE + 8, DECK + .4, -5.5, 30, 6), ("5-rail", GONE + 13, DECK, 6, 26, 9), ("6-whole", 30, 0, 20, 42, 130)):
        if only and name[:1] not in only[0]:
            continue
        a = radians(pitch)
        cam.location = V((-x, -z, y)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(out / f"{name}.png")
        bpy.ops.render.render(write_still=True)
