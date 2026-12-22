"""Claude's mill court: the Mill Hare's pit, modelled toward docs/gameplay/39-mill-hare.png.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview]
Everything is written here from scratch; none of ChatGPT's OrchardCrossing files are used or changed.

Coordinates below are the game's: x east, y up, z north, metres, from the court's centre (Unity (13, 0, 208)).
Every solid is one white toon material times painted vertex colour. Leaves and petals are the same without the ink
outline (they are thin and two-sided, so an outline would fill them in). Water has its own material: vertex red is how
foamy it is, UVs are metres (x across, y along the flow).

Modules, each its own FBX in FBX/:
  MC_Court    flagstones, brass ring, kerb, channel lining, walls, brass-banded piers, sluices, rubble
  MC_Path     the orchard's flagstone path and fight court, south of the pit; same origin as the court
  MC_LowWall  2 m of the fight court's low wall, along x, origin at its foot
  MC_Plants   grass, ivy and petals round the court
  MC_Water    the channel and its waterfalls
  MC_Wheel    the broken mill wheel, origin at the hub, axle along x
  MC_GatePost one side of the gate that shuts during the fight, origin at its foot
  MC_Blossom  a blossom tree, origin at its foot, leaning toward +z
"""
import sys, json
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from scenekit import *

ROOT = Path(__file__).resolve().parent
PREVIEW = "preview" in sys.argv
random.seed(39)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

# ---- collecting geometry -----------------------------------------------------------------------------------------

painted, leafy, water_mat = material("MC_painted", "ffffff"), material("MC_leafy", "ffffff"), material("MC_water", "4a9aa4")
court, water = Module("MC_Court", painted), Module("MC_Water", water_mat)
path, low_wall, wheel, tree, post, plants, meadow = Module("MC_Path", painted), Module("MC_LowWall", painted), Module("MC_Wheel", painted), Module("MC_Blossom", leafy), Module("MC_GatePost", painted), Module("MC_Plants", leafy), Module("MC_Meadow", painted)

def gap(bearing, r, half=2.12):
    """True where the corridor (x -2..2) runs through a ring at this bearing."""
    return abs(cos(radians(bearing)) * r) < half

# ---- floor --------------------------------------------------------------------------------------------------------
FLOOR = 9.12

paving([(cos(2 * pi * i / 72) * FLOOR, sin(2 * pi * i / 72) * FLOOR) for i in range(72)], True, module=court, damp=lambda p: (math.hypot(p.x, p.z) - 7.6) / 1.6)

# Earth and moss in the joints.
rings, segs = 14, 72
points = [V((0, -.055, 0))] + [V((cos(2 * pi * s / segs) * 9.3 * r / rings, -.055, sin(2 * pi * s / segs) * 9.3 * r / rings)) for r in range(1, rings + 1) for s in range(segs)]
faces = [[0, 1 + (s + 1) % segs, 1 + s] for s in range(segs)]
for r in range(rings - 1):
    for s in range(segs):
        a, b = 1 + r * segs + s, 1 + r * segs + (s + 1) % segs
        faces.append([a, b, b + segs, a + segs])
court.add(points, faces, [[joint(points[k]) for k in f] for f in faces])

# The brass ring let into the floor: long dashes, small gaps, a disc between pairs; time has taken a few.
RING = 6.75

for g in range(12):
    start = g * 30 + 3
    hull(court, ring_points(polar(start, RING, -.03), polar(start, RING, .022), .15, .14, 14), BRASS, bevel=.01, ao=0)
    hull(court, ring_points(polar(start, RING, 0), polar(start, RING, .03), .085, .08, 12), BRASS_LIT, bevel=.008, ao=0)
    for a, b in ((2.4, 13.2), (14.2, 27.6)):
        if random.random() < .14:
            continue
        arc(court, start + a, start + b, RING, .17, .018, .05, BRASS.lerp(BRASS_LIT, random.uniform(0, .35)), 8)

# ---- kerb, walls, piers -------------------------------------------------------------------------------------------
WHEEL_AT, SLUICES = 32., {134: 1.45, 186: 1.1, 224: .75, -8: 1.05, -42: .75, 64: 1.5}
PIERS = {76: 2.35, 104: 2.35, 152: 2.1, 204: 1.55, 246: 1.1, 294: 1.1, 336: 1.5, 12: 1.95}
near = lambda a, b: abs((a - b + 180) % 360 - 180)

def wall_height(b):
    """Taller behind the fight, low in front of the camera."""
    return .78 + .62 * max(0, min(1, (sin(radians(b)) + .75) / 1.3))

def course(r, depth, y, tall, length, skip=lambda b: False, rough=.055, **kw):
    b = random.uniform(0, 4)
    end = b + 360
    while b < end - 1:
        wide = random.uniform(*length)
        step = degrees(wide / r)
        mid = b + step / 2
        b += step
        if skip(mid) or gap(mid, r, 2.12 + wide * .5):
            continue
        h = tall(mid) if callable(tall) else tall
        stone(court, polar(mid, r + random.uniform(-.04, .04), y + h / 2), (wide * .97, h, depth * random.uniform(.92, 1.05)), facing(mid) + random.uniform(-2, 2), rough=rough, **kw)

broken = lambda b: near(b, WHEEL_AT) < 11
course(9.42, .56, -.75, lambda b: random.uniform(1.02, 1.3) if not broken(b) else random.uniform(.7, .95), (.62, 1.15), moss=.28)
course(9.40, .46, .36, lambda b: random.uniform(.14, .24), (.45, .8), skip=lambda b: broken(b) or random.random() < .45, moss=.25)

# Channel bed.
steps = 96
points, faces, colors = [], [], []
for s in range(steps):
    points += [polar(360 * s / steps, 8., -.72), polar(360 * s / steps, 12., -.72)]
for s in range(steps):
    a, b = s * 2, (s + 1) % steps * 2
    faces.append([a, b, b + 1, a + 1]); colors.append(DIRT * .9)
court.add(points, faces, colors)

for i, (low, high) in enumerate(((-.8, -.12), (-.12, .42), (.42, .92), (.92, 1.4))):
    course(11.95 + i * .05, 1.05 - i * .05, low, high - low, (.8, 1.45),
           skip=lambda b, low=low: low + .2 > wall_height(b) or low > -.2 and any(near(b, s) < 4.3 for s in SLUICES) or low > 0 and near(b, WHEEL_AT) < 15
           or low > .8 and random.random() < .25, moss=.34 if i > 1 else .16)

def pier(b, tall):
    yaw, r = facing(b), 11.9
    put = frame(polar(b, r), yaw)
    y = -.75
    while y < tall - .05:
        h = min(random.uniform(.62, .85), tall - y)
        h = tall - y if tall - y - h < .3 else h
        top = y + h >= tall - .06
        stone(court, put((random.uniform(-.03, .03), y + h / 2, 0)), (1.62, h, 1.5 if not top else 1.58), yaw + random.uniform(-1.5, 1.5), rough=.045, chips=1, tint=random.choice(STONE) * 1.04, moss=.18 if top else .05, bevel=.045)
        y += h
    # Brass straps: over the top and down both faces, and one across.
    for x in (-.42, .42):
        box(court, put((x, tall + .025, 0)), (.17, .07, 1.72), yaw)
        for face in (-.83, .83):
            box(court, put((x, tall - .42, face)), (.17, .95, .07), yaw)
            for drop in (.1, .75):
                box(court, put((x, tall - drop, face * 1.045)), (.07, .07, .04), yaw, tint=BRASS_LIT)
    box(court, put((0, tall - .5, -.845)), (1.74, .14, .06), yaw)
    for x in (-.85, .85):
        box(court, put((x, tall - .5, 0)), (.06, .14, 1.72), yaw)

for b, tall in PIERS.items():
    pier(b, tall)

def sluice(b, tall):
    """A stone mouth the water leaves by, and the fall below it."""
    yaw = facing(b)
    put = frame(polar(b, 11.75), yaw)
    for x in (-.86, .86):
        stone(court, put((x, tall / 2 - .35, -.12)), (.56, tall + .75, 1.25), yaw, rough=.04, chips=1, moss=.2)
    stone(court, put((-.62, tall + .2, -.16)), (1.12, .46, 1.36), yaw, rough=.05, chips=2, moss=.4, tint=STONE[2])
    stone(court, put((.58, tall + .18, -.13)), (1.22, .42, 1.4), yaw - 2, rough=.06, chips=3, moss=.4, tint=STONE[1])
    stone(court, put((random.uniform(-.5, .5), tall + .5, .12)), (random.uniform(.6, .9), .26, .7), yaw + 8, rough=.05, chips=3, moss=.5)
    stone(court, put((0, tall - .72, .1)), (1.3, .42, 1.1), yaw, rough=.03, chips=0, tint=STONE[3])
    box(court, put((0, tall - .15, .42)), (1.3, .8, .1), yaw, tint=lin("241c22"), bevel=0, jitter=0)
    for x in (-.86, .86):
        box(court, put((x, tall + .02, -.8)), (.6, .12, .06), yaw)
    # The fall: out of the mouth, over the lip, down into the channel.
    wide, down = 5, 9
    points, uvs, colors, faces = [], [], [], []
    drop = tall - .45 + .42
    for j in range(down + 1):
        t = j / down
        out = -.5 - .75 * min(1, t * 1.25)
        y = tall - .45 - drop * max(0, (t - .12) / .88) ** 1.7
        for i in range(wide + 1):
            u = i / wide - .5
            points.append(put((u * (1.16 + .25 * t), y + .05 * cos(u * pi), out - .06 * cos(u * pi * 3))))
            uvs.append((u * 1.2, t * (drop + .6)))
    foamy = lambda k: V((min(1, .30 + .7 * (k // (wide + 1) / down) ** 2 + (.35 if k % (wide + 1) in (0, wide) else 0)), 1, 0))
    for j in range(down):
        for i in range(wide):
            k = j * (wide + 1) + i
            f = [k, k + wide + 1, k + wide + 2, k + 1]
            faces.append(f); colors.append([foamy(c) for c in f])
    water.add(points, faces, colors, uvs)
    # Spray heaped where it lands.
    for _ in range(24):
        a = random.uniform(-1, 1)
        lump(court, put((a * .85, -.36 + random.uniform(-.05, .12) * (1 - abs(a)), -1.25 + random.uniform(-.32, .22))), random.uniform(.10, .24) * (1.2 - .5 * abs(a)), FOAM, squash=.75, bevel=0, ao=.12, jitter=.03)

for b, tall in SLUICES.items():
    sluice(b, tall)

# ---- channel water ------------------------------------------------------------------------------------------------
steps, across = 240, 6
points, uvs, foam = [], [], []
for s in range(steps + 1):
    b = 360 * s / steps
    for k in range(across + 1):
        r = 9.62 + (11.52 - 9.62) * k / across
        points.append(polar(b, r, -.42 + .02 * sin(b * .3 + k)))
        uvs.append((r, radians(b) * 10.5))
        fall = max((1 - math.hypot(near(b, m) * pi / 180 * 10.6, (r - 10.6) * .8) / 1.9 for m in SLUICES), default=0)
        turn = 1 - math.hypot(near(b, WHEEL_AT) * pi / 180 * 10.4, (r - 10.3) * .6) / 2.6
        bank = .52 if k in (0, across) else .2 if k in (1, across - 1) else .08
        foam.append(V((min(1, max(bank, fall * 1.1, turn * .8)), .55, 0)))
faces = [[s * (across + 1) + k, s * (across + 1) + k + 1, (s + 1) * (across + 1) + k + 1, (s + 1) * (across + 1) + k] for s in range(steps) for k in range(across)]
water.add(points, [f[::-1] for f in faces], [[foam[k] for k in f[::-1]] for f in faces], uvs)

# ---- ground round the pit -----------------------------------------------------------------------------------------
GROUND = [lin("6f7a52"), lin("848a5c"), lin("7d6d78")]
def bank_height(x, z):
    r, b = math.hypot(x, z), degrees(math.atan2(z, x))
    h = wall_height(b) - .28 + max(0, r - 12.5) * .05 + noise.noise(V((x * .25, 5, z * .25))) * .5
    open_ = max(0, min(1, (abs(x) - 2.5) / 1.4))
    # Past the trees the hill rolls away under the haze, so it has no edge.
    return -1.3 + (h + 1.3) * open_ * open_ * (3 - 2 * open_) - (max(0, r - 19.) / 9.) ** 1.7 * 3.4
steps, radii = 120, (12.2, 12.9, 13.8, 15., 16.4, 18.2, 20.5, 23.5, 27., 31., 36.)
points = [V((cos(2 * pi * s / steps) * r, bank_height(cos(2 * pi * s / steps) * r, sin(2 * pi * s / steps) * r), sin(2 * pi * s / steps) * r)) for r in radii for s in range(steps)]
faces = [[r * steps + s, r * steps + (s + 1) % steps, (r + 1) * steps + (s + 1) % steps, (r + 1) * steps + s] for r in range(len(radii) - 1) for s in range(steps)]
def ground(p):
    n = noise.noise(V((p.x * .3, 1, p.z * .3)))
    far = max(0, min(1, (math.hypot(p.x, p.z) - 14) / 8))
    return GROUND[0].lerp(GROUND[1], max(0, min(1, .5 + n * 1.3))).lerp(GROUND[2], max(far * .8, max(0, min(1, -n * 2.2))))
shades = [ground(p) for p in points]
court.add(points, faces, [[shades[k] for k in f] for f in faces])

# The orchard's meadow, south of the pit: flat under the paving, rolling away past the trees. Same origin as the court.
FLOORS = ((-4, 4, -56, -46), (-8, 8, -46, -26), (-2, 2, -26, -9), (-10, 10, -88, -56))
def off_floor(x, z):
    return min(math.hypot(max(x0 - x, 0, x - x1), max(z0 - z, 0, z - z1)) for x0, x1, z0, z1 in FLOORS)
def meadow_height(x, z):
    d, t = off_floor(x, z), 0
    t = max(0, min(1, (d - .4) / 3.5))
    h = -.12 + .42 * t * t * (3 - 2 * t) + noise.noise(V((x * .22, 9, z * .22))) * .55 * min(1, d / 3)
    return h - (max(0, d - 9.) / 8.) ** 1.7 * 4. - max(0, -57 - z) * .5 - max(0, 21.5 - math.hypot(x, z)) * .5
xs, zs = [-27 + 1.2 * k for k in range(46)], [-66 + 1.2 * k for k in range(43)]
wobble = lambda i, k: V((noise.noise(V((i * 3.1, k * 1.7, 2))), 0, noise.noise(V((i * 1.3, k * 2.9, 7))))) * .7
points = []
for k, z in enumerate(zs):
    for i, x in enumerate(xs):
        q = V((x, 0, z)) + wobble(i, k)
        points.append(V((q.x, meadow_height(q.x, q.z), q.z)))
def meadow_shade(p):
    n = noise.noise(V((p.x * .3, 1, p.z * .3)))
    c = GROUND[0].lerp(GROUND[1], max(0, min(1, .5 + n * 1.3))).lerp(GROUND[2], max(0, min(1, -n * 2.2)))
    return c.lerp(GROUND[2], max(0, min(.8, (off_floor(p.x, p.z) - 8) / 9)))
shades = [meadow_shade(p) for p in points]
w = len(xs)
faces = [[k * w + i, (k + 1) * w + i, (k + 1) * w + i + 1, k * w + i + 1] for k in range(len(zs) - 1) for i in range(w - 1)]
meadow.add(points, faces, [[shades[k] for k in f] for f in faces])

# Low walls along the way in and out.
for z in (-1, 1):
    for x in (-1, 1):
        at = 9.9
        while at < 15.5:
            long = random.uniform(.8, 1.3)
            stone(court, (x * 2.42, -.22, z * (at + long / 2)), (.5, random.uniform(1.0, 1.35), long * .97), 0, moss=.3)
            at += long

# The orchard's paving, in the court's stone: the path in, the fight court and the path on to the pit. It has its own
# random numbers, so changing it leaves the court as it is.
kept = random.getstate()
random.seed(35)
WALKS = ((-4, 4, -56, -46), (-8, 8, -46, -26), (-2, 2, -26, -9.1))
def verge(p):
    """How near the edge of the walkable stone a point is: moss creeps in from the grass."""
    inside = max(min(p.x - x0, x1 - p.x, p.z - z0 if z0 == -56 else 9, 9) for x0, x1, z0, z1 in WALKS if z0 - .1 <= p.z <= z1 + .1)
    return (.75 - inside) / .75
for x0, x1, z0, z1 in WALKS:
    paving([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], False, module=path, damp=verge)
    nx, nz, far = int(x1 - x0) + 1, int(z1 - z0) + 1, z1 + (.6 if z1 > -10 else 0)
    points = [V((x0 + (x1 - x0) * i / (nx - 1), -.062, z0 + (far - z0) * k / (nz - 1))) for k in range(nz) for i in range(nx)]
    faces = [[k * nx + i, (k + 1) * nx + i, (k + 1) * nx + i + 1, k * nx + i + 1] for k in range(nz - 1) for i in range(nx - 1)]
    path.add(points, faces, [[joint(points[k]) for k in f] for f in faces])

ring = Moved(path, (0, 0, -36))
for g in range(12):
    start = g * 30 + 11
    hull(ring, ring_points(polar(start, 5.6, -.03), polar(start, 5.6, .022), .13, .12, 14), BRASS, bevel=.01, ao=0)
    for a, b in ((2.4, 13.2), (14.2, 27.6)):
        if random.random() < .3:
            continue
        arc(ring, start + a, start + b, 5.6, .15, .018, .05, BRASS.lerp(BRASS_LIT, random.uniform(0, .35)), 8)

# Two uneven courses and a coping, each stone its own; the ends are flush so lengths of it join.
for y, tall, deep, cuts in ((-.12, .44, .46, (0, .72, 1.34, 2)), (.32, .30, .42, (0, .46, 1.16, 1.62, 2)), (.62, .17, .54, (0, .98, 2))):
    for a, b in zip(cuts, cuts[1:]):
        stone(low_wall, ((a + b) / 2 - 1, y + tall / 2, random.uniform(-.015, .015)), (b - a - .02, tall * random.uniform(.96, 1.03), deep), random.uniform(-1.2, 1.2), moss=.35 if y < 0 else .15)
random.setstate(kept)

# ---- rubble, plants, petals ---------------------------------------------------------------------------------------
for _ in range(34):
    b = WHEEL_AT + random.gauss(0, 9)
    r = random.uniform(9.35, 12.2)
    s = random.uniform(.22, .62) * (1.2 if r > 10.5 else .8)
    stone(court, polar(b, r, (-.35 if 9.8 < r < 11.4 else .32) + random.uniform(0, .3)), (s * 1.3, s * .8, s), random.uniform(0, 360), pitch=random.uniform(-25, 25), roll=random.uniform(-25, 25), chips=2, moss=.1)
for _ in range(46):
    # Chips along the foot of the kerb, off the fighting floor.
    b, s = random.uniform(0, 360), random.uniform(.06, .17)
    if not gap(b, 9, 2.4):
        stone(court, polar(b, random.uniform(8.78, 9.08), s * .3), (s * 1.4, s, s), random.uniform(0, 360), rough=.03, chips=1, bevel=.012)

for _ in range(190):
    b = random.uniform(0, 360)
    if not gap(b, 9, 2.3):
        tuft(plants, polar(b, random.uniform(8.8, 9.1), -.01), random.uniform(.16, .36), random.randint(5, 9))
for _ in range(26):
    b, r = random.uniform(0, 360), 8.6 * random.random() ** .5
    tuft(plants, polar(b, r, -.03), random.uniform(.1, .2), random.randint(4, 6))
for _ in range(120):
    b = random.uniform(0, 360)
    if not gap(b, 12.4, 3.2):
        x = polar(b, random.uniform(12.3, 14.5))
        tuft(plants, (x.x, bank_height(x.x, x.z) - .03, x.z), random.uniform(.3, .62), random.randint(6, 10))

for _ in range(210):
    # Long grass round the orchard, thickest against the walls.
    x, z = random.uniform(-15, 15), random.uniform(-55, -23)
    d = off_floor(x, z)
    if d > .5 and random.random() < 1.2 - d / 9:
        tuft(plants, (x, meadow_height(x, z) - .03, z), random.uniform(.3, .65), random.randint(6, 10))

LEAF = [lin("6f7d3e"), lin("87914a"), lin("59683a")]
def ivy(b, r, y, spread):
    """Leaves spilling down a wall's inner face."""
    yaw = facing(b)
    put = frame(polar(b, r, y), yaw)
    for _ in range(int(46 * spread)):
        x, drop = random.gauss(0, .34) * spread, abs(random.gauss(0, .42)) * spread
        s = random.uniform(.06, .12)
        turn = random.uniform(0, 2 * pi)
        points = [put((x + cos(turn + k * pi / 2) * s * (1 if k % 2 else .62), -drop + sin(turn + k * pi / 2) * s * (1 if k % 2 else .62), -.02 - random.uniform(0, .07))) for k in range(4)]
        c = random.choice(LEAF) * random.uniform(.8, 1.15)
        plants.add(points, [[0, 1, 2, 3], [3, 2, 1, 0]], [c, c])
for b in (118, 143, 165, 176, 196, 214, 350, 22, 325):
    ivy(b, 11.36, wall_height(b) + .05, random.uniform(.8, 1.35))

for _ in range(80):
    b, r = random.gauss(135, 55) if random.random() < .6 else random.gauss(-40, 40), 9 * random.random() ** .42
    flower(plants, polar(b, r, .012), random.uniform(.07, .13), cup=.06)
for _ in range(40):
    flower(plants, polar(random.uniform(0, 360), random.uniform(9.8, 11.2), -.385), random.uniform(.07, .12), cup=.05)
for _ in range(110):
    # Loose petals.
    p, a, s = polar(random.uniform(0, 360), 9 * random.random() ** .5, .012), random.uniform(0, 2 * pi), random.uniform(.03, .055)
    d, e = V((cos(a), 0, sin(a))) * s, V((-sin(a), 0, cos(a))) * s * .55
    plants.add([p - d, p + e, p + d, p - e], [[3, 2, 1, 0], [0, 1, 2, 3]], [random.choice(PINK)] * 2)

# ---- the broken wheel ---------------------------------------------------------------------------------------------
R, HALF, PARTS = 2.55, .5, 16
lost = {2, 3, 4}   # rim pieces torn away, at the upper right as the court sees it
at = lambda a, r, x=0.: V((x, sin(a) * r, cos(a) * r))
def beam(a, b, wide, deep, tint=None, **kw):
    """A plank between two points; wide along the axle."""
    a, b = V(a), V(b)
    d = (b - a).normalized()
    side = V((1, 0, 0))
    over = d.cross(side).normalized()
    points = [p + side * (sx * wide / 2) + over * (sy * deep / 2) + V([random.uniform(-.012, .012) for _ in range(3)]) for p in (a, b) for sx in (-1, 1) for sy in (-1, 1)]
    hull(wheel, points, tint or random.choice(WOOD), bevel=.018, ao=.05, **kw)
for side in (-1, 1):
    for k in range(PARTS):
        if k in lost and not (side < 0 and k == 4):
            continue
        a, b = 2 * pi * k / PARTS, 2 * pi * (k + 1.04) / PARTS
        beam(at(a, R, side * HALF), at(b, R, side * HALF), .15, .34)
        beam(at(a + .03, R - .42, side * HALF), at(b, R - .42, side * HALF), .11, .16)
        if k % 2 == 0:
            m = a + .02
            box(wheel, at(m, R, side * HALF), (.19, .4, .13), pitch=-degrees(m) + 0, tint=BRASS * .9)
    for k in range(8):
        a = 2 * pi * k / 8 + .1
        torn = k in (1, 2)
        reach = R - .1 if not torn else random.uniform(1.1, 1.6)
        beam(at(a, .3, side * HALF * .72), at(a + (.0 if not torn else .06), reach, side * HALF), .13, .24)
for k in range(PARTS):
    if k in lost:
        continue
    a = 2 * pi * (k + .5) / PARTS
    beam(at(a, R - .38), at(a, R + .28), HALF * 2 + (.3 if k % 5 else .05), .07)
for k, (a, r) in enumerate(((.95, 2.35), (1.35, 2.1))):
    beam(at(a, r, -.4), at(a + .5, r + .5, .3), .13, .2)
for a, b, r, c in ((-1.05, 1.05, .2, WOOD[1]), (-.72, .72, .34, WOOD[0])):
    tube(wheel, (a, 0, 0), (b, 0, 0), r, r, c, n=12, bevel=.02, ao=.1)
for x in (-.74, .74):
    tube(wheel, (x - .07, 0, 0), (x + .07, 0, 0), .5, .5, BRASS, n=16, bevel=.025, ao=0)
    tube(wheel, (x * 1.12 - .05, 0, 0), (x * 1.12 + .05, 0, 0), .3, .3, BRASS_LIT, n=12, bevel=.02, ao=0)
for x in (-1.12, 1.12):
    tube(wheel, (x - .06, 0, 0), (x + .06, 0, 0), .24, .24, BRASS, n=10, bevel=.02, ao=0)

# ---- gate post ----------------------------------------------------------------------------------------------------
y = -.3
for h, w in ((.75, .74), (.66, .64), (.62, .6), (.5, .58)):
    stone(post, (0, y + h / 2, 0), (w, h, w), random.uniform(-3, 3), rough=.03, chips=1, moss=.15 if y < 0 else 0)
    y += h
stone(post, (0, y + .1, 0), (.78, .22, .78), 4, rough=.03, chips=2, moss=.35)
for at in (.52, 1.5):
    box(post, (0, at, 0), (.7, .13, .7), 0)
    for x in (-.36, .36):
        box(post, (x, at, 0), (.05, .07, .07), 0, tint=BRASS_LIT)
        box(post, (0, at, x), (.07, .07, .05), 0, tint=BRASS_LIT)
lump(post, (0, y + .36, 0), .19, lin("a46cf0"), squash=1.25, n=5, bevel=.01, ao=0)

# ---- blossom tree -------------------------------------------------------------------------------------------------
tips = []
def limb(points, r0, r1):
    n = len(points) - 1
    for i in range(n):
        a, b = r0 + (r1 - r0) * i / n, r0 + (r1 - r0) * (i + 1) / n
        d = (V(points[i + 1]) - V(points[i])).normalized()
        tube(tree, V(points[i]) - d * a * .3, V(points[i + 1]) + d * b * .2, a, b, random.choice(BARK), n=7, bevel=.0, ao=.0, jitter=.1)
def grow(at, d, length, r, depth):
    points = [V(at)]
    for _ in range(3):
        d = (d + V((random.uniform(-.3, .3), random.uniform(-.12, .22), random.uniform(-.3, .3)))).normalized()
        points.append(points[-1] + d * length / 3)
    limb(points, r, r * .62)
    if depth == 0:
        tips.append(points[-1]); tips.append(points[-2])
        return
    if depth == 1:
        tips.append(points[-1])
    for k in range(3 if depth > 1 else 2):
        a = random.uniform(0, 2 * pi)
        out = (d + V((cos(a), random.uniform(-.1, .35), sin(a))) * .85).normalized()
        grow(points[-1] if k else points[-2], out, length * random.uniform(.62, .8), r * .58, depth - 1)
trunk = [(0, -.3, 0), (.12, .7, .1), (-.05, 1.5, .5), (.1, 2.2, 1.1)]
limb(trunk, .36, .22)
for k in range(5):
    a = 2 * pi * k / 5 + .3
    tube(tree, (cos(a) * .15, .35, sin(a) * .15), (cos(a) * .75, -.25, sin(a) * .75), .17, .05, random.choice(BARK), n=6, bevel=0, ao=0)
for a, up in ((.3, .55), (1.5, .75), (2.6, .5), (4.4, .85)):
    grow(trunk[-1], V((cos(a), up, sin(a) + .25)).normalized(), 1.5, .16, 2)
clusters = []
for t in tips:
    if all((t - c).length > .5 for c in clusters):
        clusters.append(t)
for c in clusters:
    size = random.uniform(.42, .68)
    lump(tree, c, size * .6, random.choice(PINK[:3]) * .86, squash=.75, n=7, bevel=0, ao=.35, jitter=.05)
    for _ in range(int(36 * size / .55)):
        d = V((random.gauss(0, 1), random.gauss(.25, .8), random.gauss(0, 1))).normalized()
        p = c + V((d.x, d.y * .78, d.z)) * size * random.uniform(.78, 1.1)
        flower(tree, p, random.uniform(.13, .2), up=(d + V((0, .35, -.2))).normalized(), both=True)

# ---- export -------------------------------------------------------------------------------------------------------
modules = [court, path, low_wall, plants, meadow, water, wheel, tree, post]
objects = export(ROOT / "FBX", modules)
up = sum(p.area * (1 if p.normal.z > 0 else -1) for p in objects["MC_Court"].data.polygons if abs(p.normal.z) > .9 and p.center.z > -.1 and math.hypot(p.center.x, p.center.y) < 8.8)
assert up > 200, f"floor faces up: {up}"
up = sum(p.area * (1 if p.normal.z > 0 else -1) for p in objects["MC_Meadow"].data.polygons)
assert up > 1000, f"meadow faces up: {up}"
up = sum(p.area * (1 if p.normal.z > 0 else -1) for p in objects["MC_Path"].data.polygons if abs(p.normal.z) > .9)
assert up > 700, f"path faces up: {up}"
print("MILLCOURT", {m.name: m.tris() for m in modules}, "digest", digest(modules), "blossom clusters", len(clusters))

# ---- dressing for the .blend and the preview ----------------------------------------------------------------------
WHEEL_POSITION, WHEEL_YAW = V((8.75, 1.5, 5.45)), -53.
TREES = [(-12.6, 8.4, 128., 1.25), (13.4, -8.6, -52., 1.15), (-15.2, -5., 80., 1.05), (14.8, 11.5, 235., 1.2), (-6.5, 15.2, 170., 1.15), (6.2, 15.8, 190., 1.05), (17.2, 2.2, -90., 1.1)]
def place(o, x, y, z, yaw, scale=1.):
    o.location = (-x, -z, y)
    o.rotation_euler = (0, 0, -radians(yaw))
    o.scale = (scale,) * 3
place(objects["MC_GatePost"], -2.3, 0, 9., 0.)
place(objects["MC_Wheel"], *WHEEL_POSITION, WHEEL_YAW)
for i, (x, z, yaw, scale) in enumerate(TREES):
    o = objects["MC_Blossom"] if i == 0 else objects["MC_Blossom"].copy()
    if i:
        scene.collection.objects.link(o)
    place(o, x, bank_height(x, z), z, yaw, scale)
(ROOT / "placement.json").write_text(json.dumps(dict(centre=[13, 0, 208], wheel=dict(x=8.75, y=1.5, z=5.45, yaw=WHEEL_YAW, scale=1.),
    trees=[dict(x=x, y=round(bank_height(x, z), 3), z=z, yaw=yaw, scale=s) for x, z, yaw, s in TREES]), indent=1), encoding="utf-8")
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "MillCourt.blend"), compress=True)

if PREVIEW:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    for m in (painted, leafy, water_mat):
        m.use_nodes = True
        nt = m.node_tree
        nt.nodes.clear()
        attr, bsdf, end = nt.nodes.new("ShaderNodeVertexColor"), nt.nodes.new("ShaderNodeBsdfDiffuse"), nt.nodes.new("ShaderNodeOutputMaterial")
        attr.layer_name = "Shade"
        if m is not water_mat:
            nt.links.new(attr.outputs[0], bsdf.inputs[0])
        else:
            split, mix = nt.nodes.new("ShaderNodeSeparateColor"), nt.nodes.new("ShaderNodeMix")
            mix.data_type = "RGBA"
            mix.inputs[6].default_value, mix.inputs[7].default_value = (.03, .2, .24, 1), (.85, .95, 1, 1)
            nt.links.new(attr.outputs[0], split.inputs[0]); nt.links.new(split.outputs[0], mix.inputs[0]); nt.links.new(mix.outputs[2], bsdf.inputs[0])
        nt.links.new(bsdf.outputs[0], end.inputs[0])
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy, sun.data.angle, sun.data.color = 3.6, .01, (1, .9, .78)
    sun.rotation_euler = V((-.35, .5, -.85)).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(sun)
    scene.world = bpy.data.worlds.new("Haze")
    scene.world.color = (.40, .33, .52)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x, scene.render.resolution_y = 1600, 900
    scene.view_settings.view_transform = "Standard"
    for name, eye, look, fov in (("game", (0, 17.5, -15.5), (0, 0, -.6), 40), ("wheel", (2, 7, -5), (9, .8, 5.6), 45), ("sluice", (-4, 5, 0), (-9.5, .3, 8.6), 45), ("tree", (-5, 6, -3), (-12.6, 3.6, 9.4), 50)):
        g = lambda p: V((-p[0], -p[2], p[1]))
        cam.location = g(eye)
        cam.rotation_euler = (g(look) - g(eye)).to_track_quat("-Z", "Y").to_euler()
        cam.data.angle = radians(fov * 16 / 9 * .92)
        scene.render.filepath = str(out / f"{name}.png")
        bpy.ops.render.render(write_still=True)
