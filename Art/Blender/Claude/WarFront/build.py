"""Claude's road from the mill to Saltcoast: the First War Front, the Silent Road and Saltcoast Overlook.

Modelled toward docs/gameplay/opening/escape-08.png, escape-09.png and escape-10.png (and 40-war-front.png for the lanes).
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
None of ChatGPT's Saltcoast files are used or changed; the distances and floors follow mill-to-saltcoast.json.

Coordinates are Unity's own (x east, y up, z north, metres), so the big modules are placed at the origin.
  WF_Land        ground, dirt road, chalk cliffs, sea stacks, the slope down to the town
  WF_Stones      cliffs, sea stacks, boulders, pebbles, broken field walls
  WF_Arch        the ruined gate at z 258 and its walls
  WF_Timber      fence, broken barricades, spears and arrows left in the ground
  WF_Terrace     the overlook's paving, walls, gate and steps
  WF_Lighthouse  the light on its rock
  WF_Plants      grass, ivy, flowers          WF_Straw  the tall gold grass on the slope
  WF_Sea         the water, 14 m down
  WF_Approach, WF_ApproachPlants   the south part of the ground and its grass again, cut to fit against the mill court: the view
                                   of the front from the mill's exit, at the end of Awakening
Pieces with their origin at the foot, placed by placement.json:
  WF_BannerGold, WF_BannerTide, WF_Stakes, WF_CartWheel, WF_HouseA, WF_HouseB, WF_Ship
"""
import sys, json
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from scenekit import *

ROOT = Path(__file__).resolve().parent
random.seed(49)
bpy.ops.wm.read_factory_settings(use_empty=True)
painted, leafy, sea_mat = material("WF_painted", "ffffff"), material("WF_leafy", "ffffff"), material("WF_sea", "1f8c93")
land = Module("WF_Land", leafy)   # no ink: seen edge-on, a fold in the ground would draw a black sliver
stones, arch, timber, terrace, light = (Module(n, painted) for n in ("WF_Stones", "WF_Arch", "WF_Timber", "WF_Terrace", "WF_Lighthouse"))
plants, straw = Module("WF_Plants", leafy), Module("WF_Straw", leafy)
sea = Module("WF_Sea", sea_mat)
gold, tide, stakes, cart, house_a, house_b, ship = (Module(n, painted) for n in ("WF_BannerGold", "WF_BannerTide", "WF_Stakes", "WF_CartWheel", "WF_HouseA", "WF_HouseB", "WF_Ship"))

GRASS = [lin(h) for h in ("8f9b48", "7d8b41", "a3a855", "69793b")]
EARTH = [lin(h) for h in ("b48862", "a57a57", "c0956d", "946b4c")]
ROCK = [lin(h) for h in ("b8aa98", "a99c8c", "c6b8a4", "9b9088")]
CHALK = [lin(h) for h in ("efe8da", "e4dccd", "f5efe3", "d8d2c8")]
CREAM = [lin(h) for h in ("ddd0ba", "d2c4af", "e6dac5")]
TIMBER = [lin(h) for h in ("7d5a42", "6d4c38", "8c674c", "5f4232")]
ROPE, IRON, CREST = lin("cdb488"), lin("4a4650"), lin("f3e6c4")
GOLD, TIDE, RED_BAR = lin("d9992f"), lin("4a6fae"), lin("b8463a")
STRAW = [lin(h) for h in ("8d8a45", "cfae5c", "efd793")]
SEA_LEVEL = -14.

smooth = lambda t: max(0, min(1, t)) ** 2 * (3 - 2 * max(0, min(1, t)))
rough = lambda x, z, k=1., seed=0.: noise.noise(V((x * k, seed, z * k)))

def along(points, z, ease=smooth):
    """The x of a line given as (z, x) pairs."""
    for (z0, x0), (z1, x1) in zip(points, points[1:]):
        if z <= z1:
            return x0 + (x1 - x0) * ease((z - z0) / (z1 - z0))
    return points[-1][1]

# ---- the lie of the land --------------------------------------------------------------------------------------------
FLOORS = ((9, 17, 215, 228), (5, 21, 228, 260), (9, 17, 260, 274), (6, 14, 274, 290), (2, 18, 290, 308))
def off_floor(x, z):
    return min(math.hypot(max(x0 - x, 0, x - x1), max(z0 - z, 0, z - z1)) for x0, x1, z0, z1 in FLOORS)

def coast(z):
    """How far west the land reaches."""
    shore = along(((200, -17), (250, -15), (262, 2.5), (268, 6.8), (274, 6.2), (278, 3.6), (287, 3.4), (291, .7), (308, .5), (314, 2.5), (324, 6), (336, 9), (352, 20), (380, 24)), z)
    return shore + rough(0, z, .35, 4) * (.9 if z < 288 or z > 312 else .15)

def height(x, z):
    d = off_floor(x, z)
    if z > 308.2:
        # Down to the harbour, with the hill still standing to the east.
        return -.5 - (z - 308.2) * .30 + max(0, x - 20) * .34 + rough(x, z, .2, 3) * .5
    t = smooth((d - .3) / 3.)
    roll = rough(x, z, .16, 9) * .9 + rough(x, z, .45, 2) * .25
    hill = max(0, d - .6) * (.36 if z > 262 else .12 + .24 * smooth((z - 252) / 12)) if x > 13 else 0
    return -.035 + t * (.18 + roll * min(1, d / 4)) + hill * min(1, max(0, x - 14) / 3)

def path_middle(z):
    return along(((215, 13), (262, 13), (272, 12.6), (280, 10.4), (292, 10)), z)
def worn(x, z):
    """1 on the bare road, 0 in the grass."""
    if z > 291:
        return 0
    half = 4.3 if z < 262 else 3.5
    d = abs(x - path_middle(z) - rough(0, z, .22, 6) * .8) + rough(x, z, .8, 7) * .9
    # The charges have trampled their two strips to mud, edge to edge.
    lanes = max(smooth((2.1 - abs(z - lane + rough(x, z, .5, 5) * .5)) / .9) * smooth((9.5 - abs(x - 13)) / 1.6) * .72 for lane in (238, 250))
    return max(smooth((half - d) / 1.1), lanes)

def ground_tint(x, z, bare=None):
    n, f = rough(x, z, .3, 1), rough(x, z, 1.1, 8)
    grass = GRASS[1].lerp(GRASS[0], max(0, min(1, .5 + n * 1.4))).lerp(GRASS[3], max(0, min(1, -f * 1.3)))
    if z > 262 and x > 13:
        grass = grass.lerp(STRAW[1], .45 * smooth((x - 17) / 4))
    earth = EARTH[1].lerp(EARTH[0], max(0, min(1, .5 + f * 1.2))).lerp(EARTH[3], max(0, min(1, -n * 1.2)))
    return grass.lerp(earth, worn(x, z) if bare is None else bare)

EAST, rows, columns = 44., [206 + .62 * k for k in range(240)], 78
points, tints = [], []
for z in rows:
    west = coast(z)
    for i in range(columns + 1):
        u = i / columns
        x = west + (EAST - west) * (u * .72 + u * u * .28)
        w = V((rough(x, z, 2.7, 11), 0, rough(x, z, 2.7, 12))) * (.34 if 0 < i < columns else 0)
        p = V((x + w.x, 0, z + w.z))
        p.y = height(p.x, p.z)
        points.append(p)
        tints.append(ground_tint(p.x, p.z) * (1 + rough(p.x, p.z, 2.2, 13) * .10))
n = columns + 1
faces = [[k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1] for k in range(len(rows) - 1) for i in range(columns)
         if not (290.4 < rows[k] < 307.2 and points[k * n + i].x > 2.6 and points[k * n + i + 1].x < 17.4)]
land.add(points, faces, [[tints[k] for k in f] for f in faces])

def patch(module, x, z, size, tint, y=.0, squash=.6, turn=None):
    """A flat brush mark on the ground."""
    count, turn = random.randint(9, 12), random.uniform(0, pi) if turn is None else turn
    ring = []
    for k in range(count):
        a, r = 2 * pi * k / count, size * random.uniform(.8, 1)
        dx, dz = cos(a) * r, sin(a) * r * squash
        ring.append(V((x + dx * cos(turn) - dz * sin(turn), y, z + dx * sin(turn) + dz * cos(turn))))
    module.add(ring, [list(range(count))[::-1]], [tint])
for _ in range(760):
    # Dry, damp and scuffed places along the road, only a shade off it.
    z = random.uniform(215, 290)
    x = path_middle(z) + random.gauss(0, 2.2)
    if worn(x, z) > .8 and off_floor(x, z) <= 0:
        dry = random.random() < .5
        patch(land, x, z, random.uniform(.10, .42) * (1.5 if random.random() < .15 else 1), ground_tint(x, z).lerp(EARTH[2] if dry else EARTH[3], random.uniform(.12, .38)), random.uniform(-.016, -.008), random.uniform(.45, .85), random.gauss(pi / 2, .5))
def fringe(x, z, out):
    """Turf creeping over the road's edge, with a few blades standing on it; out points to the grass."""
    if off_floor(x, z) > 0 or z > 289.6:
        return
    size = random.uniform(.14, .40)
    patch(land, x + out[0] * size * .8, z + out[1] * size * .8, size, ground_tint(x + out[0], z + out[1], 0) * random.uniform(.96, 1.03), random.uniform(-.007, -.002), random.uniform(.6, .95))
    if random.random() < .8:
        tuft(plants, (x + out[0] * size * random.uniform(-.2, .8), -.02, z + out[1] * size * random.uniform(-.2, .8)), random.uniform(.10, .22), random.randint(5, 8), (GRASS[3].lerp(GRASS[0], .35), GRASS[2]))
for k in range(620):
    z = 215 + k * .122
    for side in (-1, 1):
        # Out from the middle of the road until the grass begins.
        x = path_middle(z)
        while worn(x, z) > .42 and abs(x - 13) < 9:
            x += side * .16
        if abs(x - 13) < 8:
            fringe(x + random.gauss(0, .16), z, (side, 0))
for lane in (238, 250):
    for side in (-1, 1):
        for k in range(110):
            x = 5 + k * .146
            z = lane
            while worn(x, z) > .42 and abs(z - lane) < 5:
                z += side * .14
            if abs(z - lane) < 4 and k % 2:
                fringe(x, z + random.gauss(0, .14), (0, side))
for lane in (238, 250):
    # Boot marks across the two strips.
    for _ in range(150):
        x, z = random.uniform(5.2, 20.8), lane + random.uniform(-1.4, 1.4)
        patch(land, x, z, random.uniform(.09, .15), EARTH[3] * random.uniform(.72, .95), -.001, .45, random.gauss(0, .25))

# ---- chalk cliffs and stacks ------------------------------------------------------------------------------------------
def column(x, z, wide, top, foot, lean, tint):
    """A leaning chalk pillar with broken corners; the foot spreads."""
    count, spin, points = 7, random.uniform(0, 1), []
    for y, grow, off in ((top, .82, 0), (top - .5, 1., .1), (top + (foot - top) * .45, 1.08, .45), (foot, 1.45, 1.)):
        for k in range(count):
            a = spin + 2 * pi * k / count
            r = wide * grow * random.uniform(.78, 1.05)
            points.append(V((x + cos(a) * r - lean * off, y + random.uniform(-.25, .1) * (y < top - .1), z + sin(a) * r)))
    hull(stones, points, tint, bevel=.06, ao=.10, jitter=.05, edge=.08)
z = 246.
while z < 372:
    step = random.uniform(1.3, 2.4)
    x, shore = coast(z), z > 309
    column(x + random.uniform(.2, .8), z, step * .85, height(x + .8, z) - (.15 if shore else .25), SEA_LEVEL - .8, random.uniform(1., 2.2), random.choice(CHALK))
    if random.random() < .75 and not shore:
        # A lower shoulder, some with turf on it.
        ledge, wide = random.uniform(-10, -2.5), random.uniform(.8, 1.6)
        at = (x - random.uniform(1.2, 2.4), z + random.uniform(-.6, .6))
        column(*at, wide, ledge, SEA_LEVEL - .8, random.uniform(.4, 1.4), random.choice(CHALK))
        if random.random() < .6:
            lump(stones, (at[0], ledge + .03, at[1]), wide * .85, random.choice(GRASS), squash=.22, n=9, bevel=0, ao=0)
    z += step
STACKS = ((-1.5, 266, 1.5, -5.5), (-5.8, 272, 1.1, -8.8), (-3.4, 279, 1.9, -4.2), (-8.6, 283, 1.2, -9.5), (-5.6, 290, 1.5, -7.), (-13, 277, 1.6, -7.5), (-15.5, 288, 1.1, -10), (-4.8, 300, 1.2, -9.), (-20, 270, 1.4, -9.))
for x, z, wide, top in STACKS:
    for k in range(3):
        a = 2.1 * k
        column(x + cos(a) * wide * .55 * (k > 0), z + sin(a) * wide * .55 * (k > 0), wide * (1 if k == 0 else .7), top - k * 1.6, SEA_LEVEL - .8, 0, random.choice(CHALK))
    lump(stones, (x, top + .02, z), wide * .82, random.choice(GRASS), squash=.24, n=10, bevel=0, ao=0)

# ---- the sea ----------------------------------------------------------------------------------------------------------
points, colors, uvs = [], [], []
xs, zs = [-74 + 1.7 * k for k in range(64)], [222 + 1.8 * k for k in range(88)]
for z in zs:
    for x in xs:
        shore = x - coast(z) + 2.6
        surf = max([1 + shore / 3.2 if shore < 0 else 1.] + [1.25 - math.hypot(x - sx, z - sz) / (wide * 2.1) for sx, sz, wide, _ in STACKS + ((-12, 318, 4.6, 0),)])
        swell = max(0, rough(x * .5, z, .5, 21)) * .5
        points.append(V((x, SEA_LEVEL + rough(x, z, .25, 20) * .25, z)))
        colors.append(V((max(.05, min(1, surf * .85 + swell * .35)), .22, 0)))
        uvs.append((z * .34, x * .30 + z * .06))
n = len(xs)
faces = [[k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1] for k in range(len(zs) - 1) for i in range(n - 1) if xs[i] < coast(zs[k]) + 4]
sea.add(points, faces, [[colors[k] for k in f] for f in faces], uvs)

# ---- walls, boulders, pebbles --------------------------------------------------------------------------------------------
def wall(module, a, b, tall, deep=.75, tints=ROCK, course=.46, broken=.55, long=(.55, 1.05), **kw):
    """A run of rough courses; tall is a height or a function of 0-1 along it. The top is ragged."""
    a, b = V(a), V(b)
    length = (b - a).length
    d = (b - a) / length
    yaw = degrees(math.atan2(d.x, d.z)) + 90
    for level in range(24):
        y0, at, placed = level * course, random.uniform(-.35, 0), False
        while at < length:
            wide = random.uniform(*long)
            t = (at + wide / 2) / length
            top = tall(max(0, min(1, t))) if callable(tall) else tall
            if 0 <= t <= 1 and y0 + course * random.uniform(.3, .3 + broken) < top:
                p = a + d * (at + wide / 2)
                stone(module, (p.x, min(a.y, b.y) + y0 + course / 2, p.z), (wide * .97, course * random.uniform(.94, 1.04), deep * random.uniform(.88, 1.08)), yaw + random.uniform(-2.5, 2.5),
                      rough=.05, chips=random.choice((1, 2, 2, 3)), tint=random.choice(tints), moss=.28 if level == 0 else .14, **kw)
                placed = True
            at += wide
        if not placed:
            return

for a, b, tall in (((-9, .3, 255.5), (4.2, .1, 258), lambda t: 1.1 + 1.1 * t), ((21.8, .1, 258), (35, 1.2, 254.5), lambda t: 2.2 - 1.2 * t),
                   ((-10, .2, 232), (-4, .2, 236), 1.2), ((29, .9, 240), (36, 1.2, 245), 1.3)):
    wall(stones, a, b, tall)
def boulder(x, z, size, tall=.8, sink=.25):
    stone(stones, (x, height(x, z) + size * tall * (.5 - sink), z), (size, size * tall, size * random.uniform(.7, 1.05)), random.uniform(0, 360), rough=size * .09, chips=3, tint=random.choice(ROCK),
          pitch=random.uniform(-9, 9), roll=random.uniform(-9, 9), moss=.16, bevel=.045)
for x, z, size in ((3.2, 227.5, 1.7), (2.1, 229.8, 1.2), (4.4, 225.4, 1.1), (22.6, 227.2, 1.8), (24.4, 229.3, 1.5), (21.5, 225.3, 1.2), (3.6, 244.6, .9), (22.4, 244.2, 1.), (3.0, 253.6, 1.3), (23.2, 253.4, 1.2),
                   (18.6, 263.5, 1.3), (20.6, 266.4, 2.0), (18.9, 271.5, 1.0), (16.4, 276.6, 1.5), (18.6, 279.5, 2.5), (16.1, 284.4, 1.1), (19.4, 287.2, 1.7), (7.4, 270.6, .8), (4.7, 281.7, .8), (4.9, 286.0, .7), (22.8, 273.8, 2.2), (25, 283, 2.6)):
    boulder(x, z, size)
for x, z in ((6.0, 256.3), (20.1, 256.3)):
    # Stumps of the gate's outer posts.
    stone(stones, (x, .42, z), (1.15, .9, 1.05), random.uniform(-6, 6), rough=.05, chips=1, tint=ROCK[2], moss=.2)
    stone(stones, (x + .03, 1.12, z), (1.0, .55, .95), random.uniform(-9, 9), rough=.06, chips=2, tint=ROCK[0], moss=.25)
for _ in range(190):
    # Pebbles along the road's edge, kept low: nobody trips on them.
    z = random.uniform(216, 290)
    x = path_middle(z) + random.choice((-1, 1)) * (random.gauss(4.0 if z < 262 else 3.4, .5))
    s = random.uniform(.08, .26)
    if off_floor(x, z) <= 0:
        stone(stones, (x, height(x, z) + .015, z), (s * 1.5, .07, s), random.uniform(0, 360), rough=.025, chips=1, bevel=.012, tint=random.choice(ROCK))

# ---- the ruined gate ------------------------------------------------------------------------------------------------------
GX, GZ, OPEN, SPRING, RISE = 13., 258., 3.95, 2.55, 3.05
for side in (-1, 1):
    y = -.15
    for h, wide in ((.62, 1.9), (.55, 1.62), (.58, 1.6), (.55, 1.62), (.5, 1.6)):
        split = random.choice((.44, .56))
        for part in (split, 1 - split):
            w = wide * part
            at = OPEN + (w / 2 if part == split else wide - w / 2)
            stone(arch, (GX + side * at, y + h / 2, GZ), (w * .97, h * .97, 1.75 + (.2 if y < 0 else 0)), random.uniform(-1.5, 1.5), rough=.045, chips=random.choice((0, 1, 2)), tint=random.choice(ROCK), moss=.2 if y < 0 else .07, bevel=.04)
        y += h
    stone(arch, (GX + side * (OPEN + .74), y + .13, GZ), (1.95, .28, 2.0), 0, rough=.03, chips=1, tint=ROCK[2], moss=.12)
    # The wall standing over the shoulder, ragged at the top.
    for level in range(6):
        y0 = SPRING + .28 + level * .52
        at = OPEN * (1 - max(0, min(.97, (y0 + .3 - SPRING) / RISE)) ** 2) ** .5 + .95
        outer = OPEN + 2.0 - level * .10 - (random.uniform(.2, .9) if level > 3 else 0)
        while at < outer - .2:
            w = min(random.uniform(.55, 1.0), outer - at)
            stone(arch, (GX + side * (at + w / 2), y0 + .26, GZ + random.uniform(-.03, .03)), (w * .97, .5, 1.35), random.uniform(-2, 2), rough=.05, chips=random.choice((1, 2, 3)), tint=random.choice(ROCK), moss=.22 if level > 3 else .06)
            at += w
WEDGES = 17
for k in range(WEDGES):
    # Voussoirs: each a true wedge, a few cracked or slipped.
    a0, a1 = pi * k / WEDGES, pi * (k + 1) / WEDGES
    slip = random.uniform(-.05, .05)
    deep, outer = .74 + random.uniform(-.04, .04), .92 + random.uniform(-.06, .10)
    points = [V((GX + cos(a) * (OPEN + r), SPRING + .28 + sin(a) * (RISE + r) + slip, GZ + dz + random.uniform(-.02, .02))) for a in (a0 + .012, a1 - .012) for r in (0, outer) for dz in (-deep, deep)]
    hull(arch, points, random.choice(ROCK) * (1.05 if k == WEDGES // 2 else 1), bevel=.04, moss=.10)
for side in (-1, 1):
    wall(arch, (GX + side * (OPEN + 1.7), 0, GZ), (GX + side * 11.6, 0, GZ), lambda t: 3.6 - 1.9 * t, deep=1.0)

# ---- banners, stakes, wheel: pieces with their origin at the foot -----------------------------------------------------------
def pole(module, a, b, r, tint=None, n=7):
    tube(module, a, b, r, r * .88, tint or random.choice(TIMBER), n=n, bevel=.008, ao=.12, jitter=.08)
def spike(module, at, d, r, long, tint=IRON):
    at, d = V(at), V(d).normalized()
    hull(module, ring_points(at, at + d * long * .35, r * .55, r, 4) + [at + d * long], tint * 1.4, bevel=.006, ao=0)
def lashing(module, at, axis, r, turns=4):
    at, axis = V(at), V(axis).normalized()
    for k in range(turns):
        c = at + axis * (k - (turns - 1) / 2) * .045
        tube(module, c - axis * .021, c + axis * .021, r, r, ROPE * random.uniform(.82, 1.05), n=8, bevel=.006, ao=0)

def cloth_sheet(module, origin, wide, tall, tint, seed, crest):
    """A hanging banner in the x-y plane, facing -z: folds, a torn hem and a few holes; the crest lies on both faces."""
    across, down, ox, oy, oz = 14, 15, *origin
    hem = [(.34 if k % 3 == 1 else .05) * random.uniform(.4, 1.3) for k in range(across + 1)]
    def at(u, v):
        z = .055 * sin(u * 9 + v * 2.2 + seed) * min(1, v * 2.5) + .10 * v * v * sin(v * 3 + seed)
        return V((ox + (u - .5) * wide * (1 - .05 * v), oy - v * tall, oz + z))
    grid = [[at(i / across, j / down) - V((0, hem[i] * tall * max(0, (j / down - .72) / .28), 0)) for i in range(across + 1)] for j in range(down + 1)]
    holes = {(random.randint(9, 13), random.choice((1, 2, 3, 10, 11, 12))) for _ in range(5)}
    def shade(p, i, j):
        fold = .84 + .22 * (.5 + .5 * sin((i / across) * 9 + j / down * 2.2 + seed + 1.2)) + rough(p.x * 3, p.y, 1.7, seed) * .12
        return tint * (fold * (.86 if i in (0, across) or j == 0 else 1)) * (1 - .16 * j / down)
    points, faces, colors = [], [], []
    for thick in (0, .022):
        base = len(points)
        points += [p + V((0, 0, thick)) for row in grid for p in row]
        for j in range(down):
            for i in range(across):
                if (j, i) not in holes:
                    q = [base + j * (across + 1) + i, base + j * (across + 1) + i + 1, base + (j + 1) * (across + 1) + i + 1, base + (j + 1) * (across + 1) + i]
                    f = q[::-1] if thick else q
                    faces.append(f)
                    colors.append([shade(points[k], (k - base) % (across + 1), (k - base) // (across + 1)) for k in f])
    module.add(points, faces, colors)
    for back in (False, True):
        for shape in crest:
            # Flat (u, v) shapes laid on the cloth, turned to face out on either side.
            turning = sum(shape[k - 1][0] * s[1] - s[0] * shape[k - 1][1] for k, s in enumerate(shape))
            order = list(range(len(shape)))
            module.add([at(u, v) + V((0, 0, .034 if back else -.012)) for u, v in shape], [order if (turning > 0) != back else order[::-1]], [CREST])

def slab(cx, a, b, w0, w1, steps=6):
    """A vertical bar cut in steps, so it follows the folds."""
    out = []
    for k in range(steps):
        v0, v1 = a + (b - a) * k / steps, a + (b - a) * (k + 1) / steps
        q0, q1 = w0 + (w1 - w0) * k / steps, w0 + (w1 - w0) * (k + 1) / steps
        out.append([(cx - q0, v0), (cx + q0, v0), (cx + q1, v1), (cx - q1, v1)])
    return out
SWORD = slab(.5, .30, .66, .032, .024) + [[(.476, .66), (.524, .66), (.5, .735)]] + slab(.5, .19, .30, .015, .015, 2)
SWORD += [[(.36 + .056 * k, .283), (.416 + .056 * k, .283), (.416 + .056 * k, .307), (.36 + .056 * k, .307)] for k in range(5)] + [[(.5, .155), (.53, .18), (.5, .205), (.47, .18)]]
LAUREL = []
for side in (-1, 1):
    for k in range(8):
        a = radians(-62 + k * 21)
        u, v = .5 + side * cos(a) * .255, .47 - sin(a) * .185
        lean = a + pi / 2 + (.55 if k % 2 else -.55)
        du, dv = side * cos(lean) * .066, -sin(lean) * .046
        nu, nv = -dv * .55, du * .30
        LAUREL.append([(u - du, v - dv), (u + nu, v + nv), (u + du, v + dv), (u - nu, v - nv)])
def banner(module, tint, seed, crest):
    random.seed(seed)
    pole(module, (0, -.4, 0), (.05, 3.55, .02), .062)
    spike(module, (.05, 3.5, .02), (0, 1, 0), .085, .42)
    pole(module, (-.82, 3.05, -.06), (.86, 3.12, -.06), .045)
    for x in (-.86, .9):
        spike(module, (x, 3.05 if x < 0 else 3.12, -.06), (1 if x > 0 else -1, 0, 0), .055, .2)
    lashing(module, (.04, 3.09, -.03), (0, 1, 0), .085)
    for x in (-.55, .02, .58):
        tube(module, (x - .05, 3.085, -.06), (x + .05, 3.085, -.06), .062, .062, tint * .8, n=8, bevel=.006, ao=0)
    cloth_sheet(module, (.02, 3.05, -.10), 1.36, 2.05, tint, seed, crest)
kept = random.getstate()
banner(gold, GOLD, 5, SWORD)
banner(tide, TIDE, 8, SWORD + LAUREL)
random.setstate(kept)

pole(stakes, (-2.1, .12, .15), (2.0, .95, -.05), .13)
for k, x in enumerate((-1.75, -1.15, -.55, .1, .7, 1.35)):
    y = .12 + .83 * (x + 2.1) / 4.1
    lean = random.uniform(-.12, .12)
    # Raked toward the enemy, but standing: the points must read from above.
    a, b = V((x - lean, -.3, .42)), V((x + lean, y + random.uniform(1.0, 1.4), -.40))
    pole(stakes, a, b, .085)
    d = (b - a).normalized()
    hull(stakes, ring_points(b - d * .02, b + d * .05, .078, .066, 7) + [b + d * .34], TIMBER[2] * 1.12, bevel=.005, ao=0)
    if k % 2 == 0:
        lashing(stakes, a + (b - a) * ((y + .3) / (b.y - a.y)), (b - a), .125, 3)

hub = lambda t, r, z=0.: V((cos(t) * r, .78 + sin(t) * r, z))
for k in range(12):
    a, b = 2 * pi * k / 12, 2 * pi * (k + 1.03) / 12
    hull(cart, [hub(t, r, z) for t in (a, b) for r in (.64, .78) for z in (-.06, .06)], random.choice(TIMBER) * 1.1, bevel=.01, ao=0)
    hull(cart, [hub(t, r, z) for t in (a, b) for r in (.775, .815) for z in (-.05, .05)], BRASS * .8, bevel=.006, ao=0)
    if k != 3:
        tube(cart, hub(a, .1), hub(a, .67), .036, .03, random.choice(TIMBER), n=6, bevel=.004, ao=0)
tube(cart, (0, .78, -.13), (0, .78, .13), .15, .15, TIMBER[0], n=12, bevel=.015, ao=0)
tube(cart, (0, .78, -.17), (0, .78, -.12), .1, .1, BRASS, n=10, bevel=.012, ao=0)

# ---- timber along the road -----------------------------------------------------------------------------------------------
def plank(module, a, b, wide, deep, tint=None):
    a, b = V(a), V(b)
    d = (b - a).normalized()
    side = d.cross(V((0, 1, 0))).normalized() if abs(d.y) < .95 else V((1, 0, 0))
    over = d.cross(side).normalized()
    pts = [p + side * (sx * deep / 2) + over * (sy * wide / 2) + V([random.uniform(-.015, .015) for _ in range(3)]) for p in (a, b) for sx in (-1, 1) for sy in (-1, 1)]
    hull(module, pts, tint or random.choice(TIMBER), bevel=.012, ao=.08, jitter=.08)
def fence(points):
    posts = []
    for x, z in points:
        y, tall = height(x, z), random.uniform(.72, .95)
        stone(timber, (x, y + tall / 2 - .12, z), (.24, tall + .24, .24), random.uniform(-8, 8), rough=.02, chips=1, tint=random.choice(ROCK) * 1.05, moss=.12, bevel=.02)
        posts.append(V((x, y + tall * .66, z)))
    for a, b in zip(posts, posts[1:]):
        if random.random() < .82:
            plank(timber, a, b, .10, .07)
fence([(coast(z) + 1.15, z) for z in (264.5, 266.7, 268.8, 270.9, 273.0, 275.2)])
fence([(coast(z) + 1.0, z) for z in (278.6, 280.6, 282.6, 284.6, 286.6, 288.4)])
def barricade(x, z, yaw):
    put = frame((x, height(x, z), z), yaw)
    for px in (-1.35, 1.25):
        box(timber, put((px, .62, 0)), (.32, 1.75, .30), yaw + random.uniform(-4, 4), tint=random.choice(TIMBER), bevel=.02, roll=random.uniform(-4, 4))
        lashing(timber, put((px, .82, 0)), (0, 1, 0), .245, 4)
    for y in (.18, .48, .80):
        plank(timber, put((-1.75, y + random.uniform(-.05, .05), -.2)), put((1.6, y + random.uniform(-.06, .1), -.2)), .24, .07)
    plank(timber, put((-1.2, .05, -.3)), put((1.15, 1.12, -.3)), .22, .08)
    plank(timber, put((1.2, .1, -.36)), put((-.2, .86, -.36)), .2, .07)
    plank(timber, put((-1.55, -.1, .75)), put((-1.35, .95, .1)), .2, .12)
barricade(18.2, 268.6, -62)
barricade(17.0, 282.1, -66)
for x, z, lean, arrow in ((4.3, 250.6, .22, 0), (22.0, 247.2, -.2, 0), (3.3, 240.6, -.3, 0), (22.9, 233.6, .25, 0), (5.7, 232.0, .35, 1), (7.6, 246.0, -.4, 1), (19.6, 243.4, .3, 1), (18.9, 254.2, -.35, 1), (4.7, 247.2, .3, 1), (21.6, 239.6, .2, 1)):
    # Spears and arrows left standing.
    d = V((lean, 1, .12)).normalized()
    a = V((x, height(x, z) - .1, z))
    if not arrow:
        pole(timber, a, a + d * 2.5, .036)
        spike(timber, a + d * 2.48, d, .07, .42)
    else:
        tube(timber, a, a + d * .72, .014, .014, TIMBER[2], n=5, bevel=0, ao=0)
        for turn in (0, pi / 2):
            o = V((cos(turn), 0, sin(turn))) * .05
            timber.add([a + d * .5 + o, a + d * .74 + o, a + d * .74 - o, a + d * .5 - o], [[0, 1, 2, 3], [3, 2, 1, 0]], [CREST * .95] * 2)

# ---- the overlook ----------------------------------------------------------------------------------------------------------
kept = random.getstate()
random.seed(41)
damp = lambda p: (.55 - min(p.x - 2, 18 - p.x, p.z - 290, 308 - p.z)) / .8
FLAGS = [lin(h) for h in ("aca094", "a2978d", "b6aa9c", "9b918a", "a99e90")]
def slabs(poly, across):
    """Bigger, squarer stones than the mill's."""
    if area(poly) < random.uniform(1.1, 3.4):
        flag(poly, random.choice(FLAGS), module=terrace, damp=damp)
        return
    turn = radians(random.uniform(-5, 5)) + (pi / 2 if across else 0)
    n = (cos(turn), sin(turn))
    reach = [p[0] * n[0] + p[1] * n[1] for p in poly]
    d = min(reach) + (max(reach) - min(reach)) * random.uniform(.38, .62)
    for half in (clip(poly, n, d), clip(poly, (-n[0], -n[1]), -d)):
        if len(half) >= 3 and area(half) > .02:
            wide = max(p[0] for p in half) - min(p[0] for p in half)
            deep = max(p[1] for p in half) - min(p[1] for p in half)
            slabs(half, deep * 1.35 > wide)
slabs([(2, 290), (18, 290), (18, 308), (2, 308)], False)
bed = [V((2 + i, -.07, 290 + 18.2 * k / 18)) for k in range(19) for i in range(17)]
terrace.add(bed, [[k * 17 + i, (k + 1) * 17 + i, (k + 1) * 17 + i + 1, k * 17 + i + 1] for k in range(18) for i in range(16)], [DIRT.lerp(MOSS, .4)] * 288)
ring = Moved(terrace, (10, 0, 299.5))
for a0, a1 in ((18, 74), (106, 162)):
    # Two brass arcs, broken where the road passes through.
    a = a0
    while a < a1:
        arc(ring, a, min(a + 8.2, a1), 5.6, .16, .02, .05, BRASS.lerp(BRASS_LIT, random.uniform(.1, .5)), 5)
        a += 9.3
    for a in (a0, (a0 + a1) / 2, a1):
        hull(ring, ring_points(polar(a, 5.6, -.03), polar(a, 5.6, .026), .15, .14, 14), BRASS_LIT, bevel=.01, ao=0)

def pillar(x, z, tall, wide=.95, cap=CREAM[2]):
    y = -.2
    while y < tall - .05:
        h = min(random.uniform(.42, .6), tall - y)
        h = tall - y if tall - y - h < .22 else h
        stone(terrace, (x, y + h / 2, z), (wide, h * .98, wide), random.uniform(-1.5, 1.5), rough=.03, chips=random.choice((0, 1)), tint=random.choice(CREAM), moss=.12 if y < 0 else 0, bevel=.035)
        y += h
    stone(terrace, (x, tall + .11, z), (wide * 1.18, .22, wide * 1.18), random.uniform(-2, 2), rough=.02, chips=0, tint=cap, bevel=.03)
def parapet(a, b, tall=.92):
    wall(terrace, a, b, tall, deep=.52, tints=CREAM, course=.36, broken=.25, long=(.5, .85), bevel=.03)
    a, b = V(a), V(b)
    d, length = (b - a).normalized(), (b - a).length
    at, yaw = 0, degrees(math.atan2(d.x, d.z)) + 90
    while at < length - .1:
        w = min(random.uniform(.8, 1.2), length - at)
        p = a + d * (at + w / 2)
        stone(terrace, (p.x, a.y + tall + .12, p.z), (w * .98, .2, .66), yaw, rough=.02, chips=random.choice((0, 0, 1)), tint=random.choice(CREAM) * 1.04, bevel=.03, moss=.05)
        at += w
CORNERS = ((1.72, 290.4), (1.72, 296.2), (1.72, 302.4), (4.4, 307.6), (15.6, 307.6), (18.28, 302.4), (18.28, 296.2), (18.28, 290.4))
for (x0, z0), (x1, z1) in zip(CORNERS, CORNERS[1:]):
    if (x0, x1) != (4.4, 15.6):
        parapet((x0, -.1, z0), (x1, -.1, z1))
parapet((4.4, -.1, 307.6), (7.1, -.1, 308.1))
parapet((12.9, -.1, 308.1), (15.6, -.1, 307.6))
parapet((1.72, -.1, 290.4), (5.4, -.1, 289.9), .6)
parapet((14.6, -.1, 289.9), (18.28, -.1, 290.4), .6)
for x, z in CORNERS:
    pillar(x, z, 1.35 if z > 291 else .95)
for side in (-1, 1):
    # The gate: two tall posts banded in gold, a blue pennant on each and an iron leaf standing open.
    x = 10 + side * 2.65
    pillar(x, 308.1, 3.1, 1.15, cap=GOLD * .95)
    for y in (.35, 2.55):
        box(terrace, (x, y, 308.1), (1.24, .1, 1.24), 0, tint=GOLD, bevel=.015)
    w, top, bottom, face = .30, 2.42, 1.0, 308.1 - .60
    cloth = [V((x - w, top, face)), V((x + w, top, face)), V((x + w, bottom + .25, face - .02)), V((x, bottom, face - .03)), V((x - w, bottom + .25, face - .02))]
    terrace.add(cloth, [[0, 1, 2, 3, 4]], [[TIDE * .92, TIDE * .92, TIDE * .8, TIDE * .74, TIDE * .8]])
    for k in range(5):
        tube(terrace, cloth[k - 1], cloth[k], .022, .022, GOLD, n=5, bevel=0, ao=0)
    anchor = lambda px, py: V((x + px, 1.74 + py, face - .035))
    for a, b, ra, rb in ((anchor(0, -.26), anchor(0, .2), .022, .022), (anchor(-.1, .12), anchor(.1, .12), .018, .018),
                         (anchor(0, -.26), anchor(-.13, -.17), .02, .016), (anchor(-.13, -.17), anchor(-.17, -.05), .016, .008),
                         (anchor(0, -.26), anchor(.13, -.17), .02, .016), (anchor(.13, -.17), anchor(.17, -.05), .016, .008)):
        tube(terrace, a, b, ra, rb, CREST, n=5, bevel=0, ao=0)
    hinge, out = V((10 + side * 2.0, 0, 308.4)), V((side * .30, 0, 1)).normalized()
    for k in range(7):
        p = hinge + out * (k * .27)
        tube(terrace, p, p + V((0, 2.3 + .35 * sin(k / 6 * pi / 2), 0)), .022, .022, IRON, n=5, bevel=0, ao=0)
    for y in (.25, 1.3, 2.2):
        box(terrace, hinge + out * .81 + V((0, y, 0)), (.05, .07, 1.7), degrees(math.atan2(out.x, out.z)), tint=IRON, bevel=0, ao=0)
# The town is shut to strangers: a painted bar across the gate, on two forked posts.
for x in (8.15, 11.85):
    box(terrace, (x, .5, 307.55), (.16, 1.1, .16), 0, tint=TIMBER[0], bevel=.015)
    for s in (-1, 1):
        box(terrace, (x, 1.08, 307.55 + s * .09), (.14, .2, .05), 0, tint=TIMBER[1], bevel=.008)
for k in range(9):
    tube(terrace, (7.85 + k * .4778, 1.04, 307.55), (7.85 + (k + 1) * .4778, 1.04, 307.55), .062, .062, RED_BAR if k % 2 else CREAM[2], n=8, bevel=.004, ao=0)
box(terrace, (10, .80, 307.50), (.62, .34, .05), 0, tint=TIMBER[2], bevel=.01)
box(terrace, (10, .80, 307.468), (.46, .06, .02), 0, tint=RED_BAR, bevel=0, ao=0)
for k in range(26):
    # Steps down to the harbour.
    stone(terrace, (10 + random.uniform(-.04, .04), -.16 - k * .175, 308.9 + k * .56), (4.2 + .06 * k, .3, .62), random.uniform(-.6, .6), rough=.02, chips=0, tint=random.choice(CREAM) * random.uniform(.92, 1.02), bevel=.025)
for x, z, s in ((16.7, 304.4, 1.), (17.0, 303.2, .82), (3.2, 303.9, .7)):
    # Oil jars.
    for a, b, ra, rb in ((0, .25, .20, .36), (.25, .62, .36, .33), (.62, .86, .33, .16), (.86, .96, .19, .21)):
        tube(terrace, (x, a * s, z), (x, b * s, z), ra * s, rb * s, lin("b5633f") * (1.12 if a > .8 else 1), n=12, bevel=.012, ao=.1, jitter=.03)
box(terrace, (3.3, .34, 301.4), (.75, .68, .7), 14, tint=TIMBER[2], bevel=.02)
for y in (.08, .6):
    box(terrace, (3.3, y, 301.4), (.82, .1, .77), 14, tint=TIMBER[0], bevel=.012)
for r in (.34, .27, .20):
    # A coil of rope.
    coil = lambda a: (3.5 + cos(a) * r, .05 + (.34 - r) * .5, 299.9 + sin(a) * r)
    for k in range(12):
        tube(terrace, coil(2 * pi * k / 12), coil(2 * pi * k / 12 + .56), .04, .04, ROPE, n=6, bevel=0, ao=.1)
random.setstate(kept)

# ---- lighthouse, houses, ship ------------------------------------------------------------------------------------------------
LX, LZ, LY = -12., 318., -4.
for k in range(9):
    a, r = 2 * pi * k / 9, random.uniform(2.2, 3.6)
    points = [V((LX + cos(a) * r + cos(2 * pi * j / 6 + k) * w, y, LZ + sin(a) * r + sin(2 * pi * j / 6 + k) * w)) for y, w in ((LY - random.uniform(0, 1.6), 1.5), (LY - 5, 2.1), (SEA_LEVEL - 1, 2.9)) for j in range(6)]
    hull(light, points, random.choice(ROCK) * .95, bevel=.07, ao=.2)
lump(light, (LX, LY - .1, LZ), 4.6, GRASS[1], squash=.14, n=14, bevel=0, ao=0)
WHITEWASH, ROOF, SHUTTER, RED = lin("f6efe2"), lin("d8763f"), lin("5f8f86"), lin("c9483c")
for k in range(6):
    tube(light, (LX, LY + k * 1.35, LZ), (LX, LY + (k + 1) * 1.35, LZ), 1.45 - k * .10, 1.45 - (k + 1) * .10, WHITEWASH * (1 if k % 2 else .97), n=14, bevel=0, ao=0, jitter=.015)
top = LY + 8.1
tube(light, (LX, top, LZ), (LX, top + .22, LZ), 1.35, 1.35, RED, n=14, bevel=.02, ao=0)
for k in range(12):
    a = 2 * pi * k / 12
    tube(light, (LX + cos(a) * 1.22, top + .2, LZ + sin(a) * 1.22), (LX + cos(a) * 1.22, top + .75, LZ + sin(a) * 1.22), .035, .035, RED, n=5, bevel=0, ao=0)
tube(light, (LX, top + .2, LZ), (LX, top + 1.35, LZ), .72, .72, lin("ffe7a8"), n=10, bevel=.02, ao=0)
hull(light, ring_points((LX, top + 1.35, LZ), (LX, top + 1.7, LZ), .98, .78, 12) + [V((LX, top + 2.4, LZ))], RED, bevel=.02, ao=0)

def house(module, wide, deep, tall, floors, seed, chimney=True):
    """White walls, a clay roof in rows of tiles, green shutters. Front faces -z."""
    kept = random.getstate()
    random.seed(seed)
    dark = lin("3d3a48")
    box(module, (0, tall / 2 - .6, 0), (wide, tall + 1.2, deep), 0, tint=WHITEWASH, bevel=.05, ao=.12, jitter=.02)
    pitch, over, rows = .46, .32, 5
    ridge = tall + deep / 2 * pitch
    hull(module, [V((sx * wide / 2, y, z)) for sx in (-1, 1) for y, z in ((tall - .02, -deep / 2), (tall - .02, deep / 2), (ridge - .05, 0))], WHITEWASH, bevel=0, ao=0)
    count = max(3, int(wide / .75))
    step = (wide + 2 * over) / count
    for side in (-1, 1):
        for r in range(rows):
            ends = [side * (deep / 2 + over) * (1 - t) for t in (r / rows, (r + 1.12) / rows)]
            for c in range(count):
                hull(module, [V((-wide / 2 - over + (c + sx) * step, ridge - abs(z) * pitch + .10 + dy, z)) for sx in (.02, .98) for z in ends for dy in (0, -.12)], ROOF * random.uniform(.84, 1.12), bevel=.02, ao=0, jitter=.05)
    tube(module, (-wide / 2 - over, ridge + .12, 0), (wide / 2 + over, ridge + .12, 0), .13, .13, ROOF * 1.08, n=7, bevel=.02, ao=0)
    for f in range(floors):
        y = 1.2 + f * 1.9
        for x in ((-.28, .28) if wide > 3.6 else (0,)):
            if f == 0 and x < 0:
                box(module, (x * wide, .9, -deep / 2 - .02), (.95, 1.9, .1), 0, tint=lin("4d6e9c"), bevel=.02, ao=0)
                continue
            for z in (-deep / 2 - .02, deep / 2 + .02):
                box(module, (x * wide, y + .2, z), (.62, .85, .08), 0, tint=dark, bevel=0, ao=0)
                for s in (-1, 1):
                    box(module, (x * wide + s * .48, y + .2, z), (.30, .95, .1), 0, tint=SHUTTER, bevel=.01, ao=0)
        for side in (-1, 1):
            box(module, (side * (wide / 2 + .02), y + .2, .1), (.08, .85, .62), 0, tint=dark, bevel=0, ao=0)
    if chimney:
        box(module, (wide * .28, ridge + .25, deep * .16), (.5, 1.1, .5), 0, tint=WHITEWASH * .96, bevel=.03, ao=0)
        box(module, (wide * .28, ridge + .85, deep * .16), (.62, .14, .62), 0, tint=ROOF, bevel=.02, ao=0)
    random.setstate(kept)
house(house_a, 5.2, 4.4, 4.2, 2, 3)
house(house_b, 3.4, 3.8, 2.6, 1, 6, chimney=False)

def loft(sections, tint, module):
    """A skin over a row of loops, seen from both sides."""
    points, faces, colors, n = [V(p) for loop in sections for p in loop], [], [], len(sections[0])
    for a in range(len(sections) - 1):
        for i in range(n - 1):
            q = [a * n + i, a * n + i + 1, (a + 1) * n + i + 1, (a + 1) * n + i]
            faces += [q, q[::-1]]
            colors += [tint * random.uniform(.9, 1.06)] * 2
    module.add(points, faces, colors)
HULLS = ((-4.6, .55, 2.2), (-3.2, 1.25, 1.5), (0, 1.5, 1.15), (3, 1.2, 1.4), (4.9, .1, 2.1))   # z, half width, deck height
loft([[(w * k, y * h, z) for k, h in ((-1, 1), (-.92, .45), (-.55, .02), (0, -.12), (.55, .02), (.92, .45), (1, 1))] for z, w, y in HULLS], TIMBER[0], ship)
ship.add([V((s * w, y - .3, z)) for z, w, y in HULLS for s in (-1, 1)], [[k * 2, k * 2 + 2, k * 2 + 3, k * 2 + 1] for k in range(4)], [TIMBER[2] * 1.2] * 4)
for z, tall, wide in ((-2.4, 5.2, 2.5), (.4, 6.6, 3.2), (3., 5.0, 2.4)):
    pole(ship, (0, .6, z), (0, tall + 1.4, z), .09)
    for low, high, w in ((1.9, tall * .62, wide), (tall * .66, tall + .7, wide * .72)):
        pole(ship, (-w * .55, high, z), (w * .55, high, z), .05)
        loft([[V((u * w, low + (high - low) * v, z + .75 * sin(v * pi) * (1 - u * u * 1.6))) for u in (-.5, -.25, 0, .25, .5)] for v in (0, .33, .66, 1)], lin("efe3cb"), ship)
    ship.add([V((0, tall + 1.4, z)), V((0, tall + 1.1, z)), V((0, tall + 1.2, z + .9))], [[0, 1, 2], [2, 1, 0]], [RED] * 2)

# ---- everything that grows ---------------------------------------------------------------------------------------------------
def clear(x, z):
    """True off the bare road and off the terrace."""
    return worn(x, z) < .25 and not (290 < z < 308.5 and 1.4 < x < 18.6) and x > coast(z) + .3
for _ in range(820):
    # Grass in clumps: one or two tall tufts with low ones round them.
    cx, cz = random.uniform(-9, 33), random.uniform(212, 312)
    if random.random() > 1.25 - off_floor(cx, cz) / 13 or cx > 17 and cz > 262 and random.random() < .6:
        continue
    for k in range(random.randint(2, 6)):
        x, z = cx + random.gauss(0, .38) * (k > 0), cz + random.gauss(0, .3) * (k > 0)
        if clear(x, z):
            tall = random.uniform(.13, .26) if off_floor(x, z) <= 0 else random.uniform(.2, .5)
            tuft(plants, (x, height(x, z) - .03, z), tall * (1 if k < 2 else .65), random.randint(5, 8), (GRASS[3].lerp(GRASS[0], .35), GRASS[2]))
def daisy(x, z, size):
    at = V((x, height(x, z) + random.uniform(.08, .24), z))
    spin, tilt = random.uniform(0, 2), V((random.uniform(-.3, .3), 1, random.uniform(-.6, .05))).normalized()
    u = tilt.cross(V((0, 0, 1))).normalized()
    w = tilt.cross(u)
    points, faces, colors = [at], [], []
    for k in range(5):
        a = spin + 2 * pi * k / 5
        out = lambda t, r, up: at + (u * cos(a + t) + w * sin(a + t)) * size * r + tilt * size * up
        i = len(points)
        points += [out(-.42, .75, .12), out(0, 1, .16), out(.42, .75, .12)]
        faces.append([0, i, i + 1, i + 2]); colors.append(lin("fbf7ee") * random.uniform(.94, 1.04))
    i = len(points)
    points += [at + (u * cos(a) + w * sin(a)) * size * .28 + tilt * size * .14 for a in (0, 1.57, 3.14, 4.71)]
    faces.append([i, i + 1, i + 2, i + 3]); colors.append(lin("e8b23c"))
    # Clockwise from above, whichever way round the ring came out.
    if (points[2] - points[0]).cross(points[1] - points[0]).dot(tilt) > 0:
        faces = [f[::-1] for f in faces]
    plants.add(points, faces, colors)
for _ in range(150):
    cx, cz = random.uniform(-4, 28), random.uniform(217, 311)
    if clear(cx, cz) and off_floor(cx, cz) < 8:
        for _ in range(random.randint(3, 9)):
            x, z = cx + random.gauss(0, .5), cz + random.gauss(0, .4)
            if clear(x, z):
                daisy(x, z, random.uniform(.07, .12))

WIND = V((.86, 0, .22))
def sheaf(x, z, size, blades):
    """Tall gold grass, all of it bending with the sea wind."""
    base = V((x, height(x, z) - .05, z))
    for _ in range(blades):
        a, r = random.uniform(0, 2 * pi), random.uniform(0, .32) * size
        root = base + V((cos(a) * r, 0, sin(a) * r))
        tall, lean = size * random.uniform(.7, 1.15), random.uniform(.55, 1.05)
        d = (WIND + V((random.uniform(-.25, .25), 0, random.uniform(-.3, .3)))) * lean
        side = V((-d.z, 0, d.x)).normalized() * size * .026
        at = lambda t: root + V((0, tall * (t - .30 * t * t * lean), 0)) + d * tall * t * t * .8
        points = [at(0) - side, at(0) + side, at(.5) + side, at(.5) - side, at(.82) + side * 1.7, at(.82) - side * 1.7, at(1.)]
        tone = random.uniform(.9, 1.1)
        shade = [STRAW[0] * .8] * 2 + [STRAW[1] * tone] * 2 + [STRAW[2] * tone] * 3
        faces = [[0, 1, 2, 3], [3, 2, 4, 5], [5, 4, 6]]
        faces += [f[::-1] for f in faces]
        straw.add(points, faces, [[shade[k] for k in f] for f in faces])
for _ in range(1500):
    x, z = random.uniform(14, 34), random.uniform(261, 312)
    if off_floor(x, z) > .9 and rough(x, z, .24, 30) > -.22 and clear(x, z) and random.random() < 1.15 - (x - 14) / 26:
        sheaf(x, z, random.uniform(.75, 1.35), random.randint(8, 13))
for z in [262 + .55 * k for k in range(50)]:
    x = coast(z) + random.uniform(.4, 1.5)
    if rough(0, z, .4, 31) > .02 and off_floor(x, z) > .3 and z < 289.5:
        sheaf(x, z, random.uniform(.55, .95), random.randint(7, 11))

IVY = [lin("6f8a3c"), lin("87a049"), lin("567033")]
def leaf(at, u, w, size, slim, tint):
    """One four-cornered leaf in the plane of u and w, seen from both sides."""
    turn = random.uniform(0, 2 * pi)
    points = [at + (u * cos(turn + k * pi / 2) + w * sin(turn + k * pi / 2)) * size * (1 if k % 2 else slim) for k in range(4)]
    plants.add(points, [[0, 1, 2, 3], [3, 2, 1, 0]], [tint, tint])
for x, y, spread, drop, count in ((8.0, 5.2, 1.3, 2.6, 190), (17.9, 5.3, 1.3, 2.3, 170), (10.6, 6.2, .9, .8, 70), (15.2, 6.4, 1.0, .7, 70), (7.2, 2.9, .5, 1.9, 60), (18.9, 2.8, .5, 2.0, 60)):
    # Ivy down the face of the gate.
    for _ in range(count):
        at = V((x + random.gauss(0, .42) * spread, y - abs(random.gauss(0, .45)) * drop, GZ - .78 - random.uniform(.02, .16)))
        leaf(at, V((1, 0, random.uniform(-.3, .3))), V((0, 1, random.uniform(-.3, .3))), random.uniform(.09, .17), .62, random.choice(IVY) * random.uniform(.8, 1.15))
BLOOM = [lin("d6489a"), lin("e566ae"), lin("bf3b88"), lin("ee86c0")]
for x, z in ((1.95, 299.0), (1.95, 304.0), (17.9, 298.6)):
    # Bougainvillea over the overlook's walls.
    for _ in range(150):
        at = V((x + random.uniform(-.35, .35), 1.12 + random.gauss(0, .16) - .45 * random.random(), z + random.gauss(0, 1.0)))
        up = V((random.uniform(-.7, .7), 1, random.uniform(-.9, .1))).normalized()
        u = up.cross(V((0, 0, 1))).normalized()
        leaf(at, u, up.cross(u), random.uniform(.08, .15), 1, random.choice(BLOOM if random.random() < .6 else IVY) * random.uniform(.85, 1.12))
for _ in range(90):
    # Weeds along the foot of the overlook's walls.
    x, z = random.choice(((random.uniform(2.1, 2.5), random.uniform(290.5, 302)), (random.uniform(17.5, 17.9), random.uniform(290.5, 302)), (random.choice((random.uniform(4.9, 7.), random.uniform(13, 15.1))), random.uniform(306.8, 307.2))))
    tuft(plants, (x, -.02, z), random.uniform(.14, .34), random.randint(5, 8), (GRASS[3], GRASS[2]))

# ---- where the single pieces stand ---------------------------------------------------------------------------------------------
def spot(kind, x, z, yaw, scale=1., y=None, pitch=0., roll=0.):
    return dict(kind=kind, x=x, y=round(height(x, z) if y is None else y, 3), z=z, yaw=yaw, scale=scale, pitch=pitch, roll=roll)
PLACED = [spot("WF_BannerGold", 3.6, 248.0, 6, 1.25, roll=3), spot("WF_BannerGold", 2.4, 235.2, -8, 1.2, roll=-5), spot("WF_BannerTide", 22.6, 249.0, -6, 1.25, roll=-3), spot("WF_BannerTide", 23.2, 234.4, 10, 1.3, roll=6),
          spot("WF_BannerGold", 7.3, 256.75, 0, 1.15, y=.0), spot("WF_BannerTide", 18.7, 256.75, 0, 1.15, y=.0),
          spot("WF_Stakes", 2.6, 241.6, 24, 1.15), spot("WF_Stakes", 23.6, 241.8, -24, 1.15), spot("WF_Stakes", 2.9, 231.2, -14), spot("WF_Stakes", 23.0, 231.4, 18), spot("WF_Stakes", 3.4, 253.4, 8, .95), spot("WF_Stakes", 23.0, 254.6, -12, .95),
          spot("WF_CartWheel", 3.7, 240.5, 18, 1.1, pitch=-14), spot("WF_CartWheel", 24.4, 255.9, -20, 1.25, pitch=-16)]
for kind, x, z, yaw, scale in (("WF_HouseA", 21.5, 314, -28, 1.), ("WF_HouseB", 16.6, 316.5, -12, 1.), ("WF_HouseA", 27.5, 319, -36, 1.05), ("WF_HouseB", 15.6, 322.5, 8, 1.1), ("WF_HouseA", 20.8, 324, -20, 1.), ("WF_HouseB", 26.5, 327, -30, 1.1),
                               ("WF_HouseA", 15.4, 330.5, 4, 1.), ("WF_HouseB", 21.6, 332, -15, 1.), ("WF_HouseA", 28, 336, -28, 1.1), ("WF_HouseB", 17, 338, 6, 1.1), ("WF_HouseA", 23, 342, -10, 1.), ("WF_HouseA", 33.5, 328, -40, 1.1), ("WF_HouseB", 5.2, 316.5, 12, .9)):
    PLACED.append(spot(kind, x, z, yaw, scale))
PLACED += [spot("WF_Ship", -9., 338, 64, 1.25, y=SEA_LEVEL), spot("WF_Ship", -26., 316, 20, 1.0, y=SEA_LEVEL)]

def cut(module, name, material_, keep):
    """The faces of a module whose middle passes keep(x, z), as a module of their own."""
    out, corner, used = Module(name, material_), 0, {}
    for f in module.faces:
        x = -sum(module.verts[k][0] for k in f) / len(f)
        z = -sum(module.verts[k][1] for k in f) / len(f)
        if keep(x, z):
            for k in f:
                if k not in used:
                    used[k] = len(out.verts)
                    out.verts.append(module.verts[k])
            out.faces.append([used[k] for k in f])
            out.colors += module.colors[corner:corner + len(f)]
            out.uvs += module.uvs[corner:corner + len(f)]
        corner += len(f)
    return out
# Against the mill court: only the road between its walls, then the whole field from where its hill comes down.
seen = lambda x, z: z < 264 and -6 < x < 34 and (z > 222.5 or z > 216.3 and abs(x - 13) < 2.7)
approach = cut(land, "WF_Approach", leafy, seen)
approach_plants = cut(plants, "WF_ApproachPlants", leafy, lambda x, z: seen(x, z) and z < 260)

modules = [approach, approach_plants, land, stones, arch, timber, terrace, light, plants, straw, sea, gold, tide, stakes, cart, house_a, house_b, ship]
objects = export(ROOT / "FBX", modules)
print("WARFRONT", {m.name: m.tris() for m in modules}, "total", sum(m.tris() for m in modules))
for name, least in (("WF_Land", 2500), ("WF_Terrace", 250), ("WF_Sea", 4000)):
    up = sum(p.area * (1 if p.normal.z > 0 else -1) for p in objects[name].data.polygons if abs(p.normal.z) > .8)
    assert up > least, f"{name} faces up: {up}"
(ROOT / "placement.json").write_text(json.dumps(dict(pieces=PLACED), indent=1), encoding="utf-8")

SWAP = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))   # the game's axes to Blender's
for name in ("WF_Approach", "WF_ApproachPlants"):
    bpy.data.objects.remove(objects[name])   # the same ground twice: not wanted in the .blend
used = set()
for p in PLACED:
    o = objects[p["kind"]]
    if p["kind"] in used:
        o = o.copy()
        bpy.context.scene.collection.objects.link(o)
    used.add(p["kind"])
    turn = Matrix.Rotation(radians(p["yaw"]), 3, "Y") @ Matrix.Rotation(radians(p["pitch"]), 3, "X") @ Matrix.Rotation(radians(p["roll"]), 3, "Z")
    o.location = SWAP @ V((p["x"], p["y"], p["z"]))
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = (SWAP @ turn @ SWAP.inverted()).to_quaternion()
    o.scale = (p["scale"],) * 3
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "WarFront.blend"), compress=True)

if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    scene = bpy.context.scene
    for m in (painted, leafy, sea_mat):
        m.use_nodes = True
        nt = m.node_tree
        nt.nodes.clear()
        attr, bsdf, end = nt.nodes.new("ShaderNodeVertexColor"), nt.nodes.new("ShaderNodeBsdfDiffuse"), nt.nodes.new("ShaderNodeOutputMaterial")
        attr.layer_name = "Shade"
        if m is sea_mat:
            split, ramp = nt.nodes.new("ShaderNodeSeparateColor"), nt.nodes.new("ShaderNodeValToRGB")
            ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (*lin("1f8c93"), 1), (1, 1, 1, 1)
            ramp.color_ramp.elements[1].position = .9
            nt.links.new(attr.outputs[0], split.inputs[0]); nt.links.new(split.outputs[0], ramp.inputs[0]); nt.links.new(ramp.outputs[0], bsdf.inputs[0])
        else:
            nt.links.new(attr.outputs[0], bsdf.inputs[0])
        nt.links.new(bsdf.outputs[0], end.inputs[0])
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy, sun.data.color = 3.6, (1, .93, .82)
    sun.rotation_euler = (radians(42), radians(12), radians(28))
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.sensor_fit, cam.data.angle, cam.data.clip_end = "VERTICAL", radians(40), 400
    for o in (sun, cam):
        scene.collection.objects.link(o)
    scene.camera = cam
    scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.45, .66, .88, 1)
    scene.world.node_tree.nodes["Background"].inputs[1].default_value = .75
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.view_settings.view_transform = "Standard"
    scene.render.resolution_x, scene.render.resolution_y = 1280, 720
    for name, x, z, pitch, back in (("a_field", 13, 236, 42, 18), ("b_arch", 13, 250, 40, 18), ("c_road", 12, 268, 40, 18), ("d_bend", 10, 281, 38, 18), ("e_overlook", 10, 298, 38, 19), ("f_gate", 10, 303, 32, 20), ("g_wide", 12, 262, 38, 70)):
        a = radians(pitch)
        cam.location = V((-x, -z, .9)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(out / f"{name}.png")
        bpy.ops.render.render(write_still=True)
