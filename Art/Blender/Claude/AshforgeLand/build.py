"""Claude's Ashforge: the city of kilns and the court under the hanging furnace, as one sculpted land (docs/DECISIONS.md D51).

Modelled toward docs/splashart/16-ashforge.png and docs/gameplay/ashforge/02-pangolin.png: brick terraces on a dry slope at sundown,
kilns with gold veins, aqueducts that carry molten metal, white banners, and over it all a furnace that hangs upside down.
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
The shape of the ground is in land.py; rock, walls and roads are ../highland.py's, dyed red. Nothing of ChatGPT's Ashforge is used.

Coordinates are Unity's own (x east, y up, z north, metres) and every module is placed at the origin:
  AF_Land    the ground, and what players stand on     AF_Cliff   rock broken from it
  AF_Stone   everything built                          AF_Plants  trees, flowers, cloth     AF_Light  fires, lit windows
  AF_Far     the country beyond, the hanging furnace   AF_Sky     the sky                   AF_Cloud  mist and smoke
  AF_Slag    molten metal: lake, streams, falls        AF_Glow    memory panes              AF_Water  the river, the bath
  AF_Rail    never shown: the edge of the walkable ground, as collision
Pieces that move or change have their own origin: AF_Crust0 to 5 (cooled channels, placed at the world's origin), AF_Valve, AF_Arm
(the crane's arm, along +z, turning round 0), AF_Ladle, AF_Mould3 to 6, AF_Gear (standing in the x-y plane, middle at 0), AF_Hammer (a
press's head, its face at 0), AF_Sled, AF_Lever, AF_Bars. places.json says where they go and which boxes are solid.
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
from land import *

random.seed(83)
mats = {n: material("AF_" + n, "ffffff") for n in ("painted", "leafy", "light", "far", "sky", "cloud", "glow", "molten", "water", "unseen")}
ground, cliffs, stones = Module("AF_Land", mats["painted"]), Module("AF_Cliff", mats["painted"]), Module("AF_Stone", mats["painted"])
plants, lights, far = Module("AF_Plants", mats["leafy"]), Module("AF_Light", mats["light"]), Module("AF_Far", mats["far"])
sky, clouds, rail, glows = Soft("AF_Sky", mats["sky"]), Soft("AF_Cloud", mats["cloud"]), Module("AF_Rail", mats["unseen"]), Module("AF_Glow", mats["glow"])
slag, river = Module("AF_Slag", mats["molten"]), Module("AF_Water", mats["water"])
pieces = {}
def piece(name, stuff="painted"):
    pieces[name] = Module("AF_" + name, mats[stuff])
    return pieces[name]
PLACES = {"solids": []}
def solid(x, y, z, w, h, d, yaw=0.):
    """Something nobody walks through: a box that stands on y."""
    PLACES["solids"].append({"at": [round(float(k), 3) for k in (x, y + h / 2, z)], "size": [round(float(k), 3) for k in (w, h, d)], "yaw": round(float(yaw), 2)})

near = Survey(-96, 110, -40, NORTH + 3)
INSIDE, PATH = walk(near.x, near.z)
GROUND, CITY, SLAG = height(near.x, near.z), city_at(near.x, near.z), slag_at(near.x, near.z)
PATCH, FINE = rough(near.x, near.z, 6, 273), rough(near.x, near.z, 1.4, 277, 2)
at_ = lambda field: (lambda x, z: near.at(field, x, z))
inside_at, path_at, ground_at, patch_at, fine_at, urban_at, basin_at = (at_(f) for f in (INSIDE, PATH, GROUND, PATCH, FINE, CITY, SLAG))
built_at = inside_at                                                   # all of the way is paved
STRUCTURES = [(2, 13, 51.4, 58), (48.6, 59.4, 103.4, 113.5)]           # the drive, the great kiln
free = lambda x, z, by=0.: not any(near_rect(x, z, r, by) for r in STRUCTURES)

BRICK = [lin(h) for h in ("9c5248", "a95f4f", "8c4741", "b56e5d", "7f403c")]
CREAM_ = [lin(h) for h in ("dcc1a8", "cdb09b", "e6cdb6", "c3a594")]
PAVERS = [lin(h) for h in ("c2a091", "b08d85", "cbab9b", "a5847c", "bb978a")]
DARK = [lin(h) for h in ("5a4f63", "4d4357", "675a6e", "554a61", "726479")]
SAND, SAND_DARK, SOIL = lin("dcb29d"), lin("ba8a86"), lin("c4917f")
DRY = [lin(h) for h in ("a59a58", "8f8a4c", "b6a765")]
FIRE, FLAME, VIOLET, PALE = lin("ff9a3d"), lin("ffd27a"), lin("a874ff"), lin("e0ccff")
AWNING, LINEN = lin("ad3f3a"), lin("eadccb")
REDTILE = [lin(h) for h in ("b0574a", "a34c42", "bd6656")]
LEAFS, CYPRESS = [lin(h) for h in ("7b8b4c", "8c9a58", "697a42")], [lin(h) for h in ("465f41", "3c5339", "527049")]
PETALS = [lin(h) for h in ("b783e4", "cda6f2", "9d68d4", "e3c9fa")]
AIR = lin("d9a9ba")
def aired(c, x, z):
    d = math.hypot(x - 10, z - 50)
    return c.lerp(AIR, 1 - math.exp(-max(0, d - 100) / 300))
settle(inside_at=inside_at, path_at=path_at, ground_at=ground_at, patch_at=patch_at, fine_at=fine_at, built_at=built_at, free=free, aired=aired, near=near,
       cliffs=cliffs, stones=stones, plants=plants, lights=lights, far=far, clouds=clouds,
       CRAG=[lin(h) for h in ("a5675c", "925650", "b67a69", "80494a", "bf8b77")], WARM=lin("c79a7c"), DEEP=lin("5d3a55"), SNOW=SAND, SNOW_BLUE=SAND_DARK,
       PACKED=SAND, GROUT=lin("8a6468"), MIST=lin("d8b0c4"), PAVE=PAVERS, MASON=BRICK, TILE=REDTILE, CRIMSON=AWNING, CRIMSON_DARK=lin("6f3433"))
bedrock, distant, GROUT = highland.bedrock, highland.distant, highland.GROUT
masons = lambda tints: settle(MASON=tints)
in_court = lambda x, z: math.hypot(x - MIDDLE[0], z - MIDDLE[1]) < 30 or x < -26 and z > 84

# ---- the ground --------------------------------------------------------------------------------------------------------------

def lay_ground():
    xs, zs = spread((-96, -60, 1.75), (-60, 80, .5), (80, 110, 1.5)), spread((-40, -12, 1.75), (-12, 150, .5), (150, NORTH + 2, 1))
    x, z = np.meshgrid(xs, zs)
    inside, _ = walk(x, z)
    step = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    loose, rng = np.where(inside < -.7, .3, 0) * step, np.random.default_rng(83)
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    y, (inside, _), city, basin = height(x.ravel(), z.ravel()).reshape(x.shape), walk(x, z), city_at(x, z), slag_at(x, z)
    n, m, index, points, faces, colors = len(xs), len(zs), {}, [], [], []
    def corner(k, i):
        if (k, i) not in index:
            index[k, i] = len(points)
            points.append(V((x[k, i], y[k, i], z[k, i])))
        return index[k, i]
    def paint(k, i, up, tone):
        px, py, pz, w = x[k, i], y[k, i], z[k, i], inside[k, i]
        bit = fine_at(px, pz)
        if basin[k, i] > -1.5 and w < -.05 and py < LAKE + .9:
            return lin("4a2a33").lerp(lin("ff8a3a"), clamp(1.1 - abs(py - LAKE) * 1.6, 0, .8)) * tone      # scorched, lit by the slag
        if up < .7 and w < .1:
            if city[k, i] > .5:
                return BRICK[int(math.floor(py / .55)) % 5].lerp(highland.DEEP, clamp(.2 - bit * .3, 0, .4)) * tone
            c = rock_at(px, py, pz, bit)
            return (c.lerp(lin("6a5570"), .55) if in_court(px, pz) else c) * tone
        c = SAND.lerp(SAND_DARK, clamp(.35 + patch_at(px, pz) * .8 - bit * .3))
        c = c.lerp(SOIL, clamp(.3 - patch_at(pz, px) * .9, 0, .7))
        if in_court(px, pz):
            c = c.lerp(lin("7a6480"), .7)
        if w > -.3:
            return c.lerp(GROUT, clamp((w + .3) * 2 + bit * .3, 0, .85)) * (.8 + .2 * tone)
        grass = clamp(2.2 * (noise.noise(V((px * .11, 3, pz * .11))) + .1) + bit * .3)
        return c.lerp(DRY[int(abs(px * 3 + pz * 7)) % 3], grass * .75) * tone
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
lay_ground()

gx, gz = np.arange(-62, 74, .25), np.arange(-10, 150, .25)
SHORE = -.3                                                            # so far out one is in the metal already, not on its bank
_x, _z = np.meshgrid(gx, gz)
EDGE = contour(np.maximum(walk(_x, _z)[0] + .06, slag_at(_x, _z) - SHORE), gx, gz)
def gate_in(x, z):
    """Where the way is open though the ground ends: channels in the slag, and the hoist's platform."""
    for i, j in CHANNELS:
        (a, _), (b, _) = ISLANDS[i], ISLANDS[j]
        d = V((b[0] - a[0], b[1] - a[1], 0)); size = d.length; d /= size
        along, off = (x - a[0]) * d.x + (z - a[1]) * d.y, abs((x - a[0]) * -d.y + (z - a[1]) * d.x)
        if 0 < along < size and off < 1.62:
            return True
    (x0, z0, _), (x1, z1, _) = SLED
    return abs(z - z0) < 2.9 and x < -18.6 and x > -20 or abs(x - x1) < 3.4 and 86 < z < 87.2
# Where the exchange and the hoist's dock meet, their edges run out into open floor as two spurs that nobody can see, right before the hoist.
# The edge goes straight across the foot of each instead: (the spur's x and z from, to), (its foot's two ends).
SPURS = [((-12.05, -10.9, 42., 43.4), ((-12.05, 42.5), (-11.06, 42.))), ((-10.32, -9.12, 47.1, 48.25), ((-10.32, 48.25), (-9.12, 48.25)))]
in_spur = lambda x, z: any(x0 < x < x1 and z0 < z < z1 for (x0, x1, z0, z1), _ in SPURS)
EDGE = [(a, b) for a, b in EDGE if not in_spur((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)] + [foot for _, foot in SPURS]
for a, b in EDGE:
    mx, mz = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
    if gate_in(mx, mz):
        continue
    # Nothing holds you back from the slag but good sense. The country behind it does not let you in: the edge follows the shore.
    low = BANK if basin_at(mx, mz) > SHORE - .2 else min(path_at(*a), path_at(*b))
    points = [V((p[0], low + h, p[1])) for p in (a, b) for h in (-1.4, 4.2)]
    rail.add(points, [[0, 1, 3, 2]], [WHITE])
    rail.add(points, [[2, 3, 1, 0]], [WHITE])

# ---- rock -------------------------------------------------------------------------------------------------------------------------

def off_track(x, z):
    (x0, z0, _), (x1, z1, _) = SLED
    t = clamp(((x - x0) * (x1 - x0) + (z - z0) * (z1 - z0)) / ((x1 - x0) ** 2 + (z1 - z0) ** 2), 0, 1.1)
    return math.hypot(x - x0 - (x1 - x0) * t, z - z0 - (z1 - z0) * t)
wild = lambda x, z: urban_at(x, z) < .3 and basin_at(x, z) < -4.2 and off_track(x, z) > 7.5
crags(-90, 104, -28, NORTH, -14., 50, height, ground_at, inside_at, wild, bedrock)
placed, tries = 0, 0
while placed < 120 and tries < 20000:
    tries += 1
    x, z = random.uniform(-60, 90), random.uniform(-18, 172)
    h, w = ground_at(x, z), inside_at(x, z)
    r = random.uniform(.35, 1.) if random.random() < .75 else random.uniform(1.1, 2.)
    if h < -13 or w > -r - .1 or not free(x, z, r) or not wild(x, z) or hides(x, z, h + r * 1.2) or max(abs(ground_at(x + 1, z) - h), abs(ground_at(x, z + 1) - h)) > 1.1:
        continue
    rock((x, h + r * .25, z), (r * 2, r * random.uniform(1.2, 1.8), r * random.uniform(1.4, 2)), random.uniform(0, 180), random.uniform(-14, 14), random.uniform(-14, 14), n=12, bevel=.05)
    placed += 1

# ---- molten metal -------------------------------------------------------------------------------------------------------------------

def molten(rows, flow, crust=0.):
    """A sheet of it. Vertex red is how much of it has a skin, green how fast it runs; uvs are metres, y downstream."""
    n, points, uvs, faces, colors = len(rows[0]), [], [], [], []
    down = 0.
    for k, row in enumerate(rows):
        if k:
            down += (V(row[n // 2]) - V(rows[k - 1][n // 2])).length
        for i, p in enumerate(row):
            points.append(V(p)); uvs.append(((V(p) - V(row[0])).length, down))
    for k in range(len(rows) - 1):
        for i in range(n - 1):
            f = [k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1]
            faces += [f, f[::-1]]
            colors += [V((crust, flow, 0))] * 2
    slag.add(points, faces, colors, uvs)

def lake():
    xs, zs = np.arange(18, 72, 1.), np.arange(18, 70, 1.)
    keep = {}
    points, faces, colors, uvs = [], [], [], []
    def corner(i, k):
        if (i, k) not in keep:
            keep[i, k] = len(points)
            points.append(V((xs[i], LAKE, zs[k]))); uvs.append((xs[i] * .42, zs[k] * 1.3))
        return keep[i, k]
    for k in range(len(zs) - 1):
        for i in range(len(xs) - 1):
            ring = [(i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k)]
            if max(basin_at(xs[a], zs[b]) for a, b in ring) < -1.15:
                continue
            faces.append([corner(*q) for q in ring])
            colors.append([V((clamp(max(1.1 - min(basin_at(xs[a], zs[b]) + .6, -inside_at(xs[a], zs[b]) - .2) / 1.5, .55 + .34 * noise.noise(V((xs[a] * .13, 5, zs[b] * .13))))), .07, 0)) for a, b in ring])
    slag.add(points, faces, colors, uvs)
lake()

def stream(nodes, wide, curb=True, lift=.12):
    """Metal that runs down the land's own steps in a brick gutter: slow where it is level, a fall where it isn't."""
    line, rows, last = curve([(x, z, 0, wide) for x, z in nodes], .45), [], None
    for p, q in zip(line[:-1], line[1:]):
        d = V((q[0] - p[0], 0, q[1] - p[1])).normalized()
        s = V((-d.z, 0, d.x))
        y = max(ground_at(p[0] + d.x * .3, p[1] + d.z * .3), ground_at(p[0], p[1])) + lift
        y = min(y, last) if last is not None else y
        rows.append([V((p[0], y, p[1])) + s * wide * e for e in (-1, -.33, .33, 1)])
        if curb and last is not None and last - y < .35 and random.random() < .8:
            for e in (-1, 1):
                c = V((p[0], y, p[1])) + s * (wide + .28) * e
                stone(stones, (c.x, c.y, c.z), (.6, .7, .56), degrees(math.atan2(d.x, d.z)), rough=.05, chips=1, tint=random.choice(BRICK), bevel=.04)
        last = y
    for a in range(0, len(rows) - 1):
        fall = (rows[a][1] - rows[a + 1][1])
        molten([rows[a], rows[a + 1]], clamp(.3 + fall.y * .9))
    return rows
stream([(82, 146), (79, 126), (80, 108), (77, 92), (76.6, 78), (74.6, 66), (72, 57), (67.4, 51.6), (65, 50.4)], 1.5)
stream([(24, 160), (22.6, 142), (23.6, 126), (23, 114), (23, 108.6)], 1.2)
stream([(-6, 150), (-3, 134), (-6.4, 120), (-5.6, 109.4)], .9)

# ---- paving and walls ----------------------------------------------------------------------------------------------------------------

for x, z, r in ((0, 0, 7.2), (5.6, 16, 5.4), (-14.6, 46.4, 4.6), (0, 100, 7.2), (-17.4, 12.4, 5.4), (18.4, 82, 6.6), (-38, 91, 4.6), (-42, 142, 4.4)):
    road([(x + cos(t) * r, z + sin(t) * r) for t in np.linspace(0, 2 * pi, 19)[:-1]], random.uniform(0, 1), (.6, 1.8), keep=-.55)
for (x, z), r in ISLANDS:
    road([(x + cos(t) * r, z + sin(t) * r) for t in np.linspace(0, 2 * pi, 15)[:-1]], random.uniform(0, 1), (.7, 2.), keep=-.4)
road([(-19, 43.7), (-14, 43.7), (-14, 49.3), (-19, 49.3)], 0, (.6, 1.6), keep=-.6)
def pave(nodes, treads=.3):
    line, k = curve(nodes), 0
    slope = max(abs(b[2] - a[2]) / (math.hypot(b[0] - a[0], b[1] - a[1]) or 1) for a, b in zip(line, line[1:]))
    if slope > treads:
        return steps(nodes)
    while k < len(line) - 5:
        a, b, after = line[k], line[k + 3], line[k + 4]
        road([beside(a, line[k + 1], a[3] * .95, 1), beside(b, after, b[3] * .95, 1), beside(b, after, b[3] * .95, -1), beside(a, line[k + 1], a[3] * .95, -1)], math.atan2(b[1] - a[1], b[0] - a[0]), (.6, 1.7), keep=-.5)
        k += 3
for nodes in (ROAD, LANE, ASCENT, WALK, RELIEF, QUAYSIDE, SIDEWAY, ONWARD):
    pave(nodes)

def ring_floor(cx, cz, y, radius, tints, bands, blown=0.):
    """A floor of stones cut to circles, with darker bands at some of them."""
    r = 1.
    hull(stones, [V((cx + cos(t) * r, y + h, cz + sin(t) * r)) for t in np.linspace(0, 2 * pi, 17)[:-1] for h in (.02, -.12)], tints[2], bevel=.03, ao=.05)
    while r < radius - .3:
        wide = min(random.choice((1.2, 1.35, 1.5)), radius - .2 - r)
        for b, w in bands:
            if abs(r - b) < .02:
                wide = w
            elif r < b < r + wide:
                wide = b - r
        narrow, turn_ = any(abs(r - b) < .02 for b, _ in bands), random.uniform(0, 1)
        count = max(8, int(2 * pi * (r + wide / 2) / random.uniform(1.2, 1.6)))
        for i in range(count):
            a, b = (2 * pi * (i + turn_ + e) / count for e in (.096 / (r + wide), 1 - .096 / (r + wide)))
            m, up = (a + b) / 2, random.uniform(.012, .028)
            x, z = cx + cos(m) * (r + wide / 2), cz + sin(m) * (r + wide / 2)
            loop = [(cx + cos(t) * q, cz + sin(t) * q) for q, t in ((r + .025, a), (r + wide - .025, a), (r + wide - .025, m), (r + wide - .025, b), (r + .025, b))]
            c = random.choice(tints) * (.78 if narrow else 1)
            hull(stones, [V((p, y + h, q)) for p, q in loop for h in (up, -.12)], c.lerp(SAND, clamp(blown + patch_at(x, z) * .6, 0, .6)), bevel=.025, ao=.06, jitter=.05)
        r += wide
def gold(points, tint=GOLD_LIT):
    """A strip of gold in the floor. Only its top: a second side below would draw its dark outline over it."""
    up = (points[1] - points[0]).cross(points[2] - points[0]).y > 0
    stones.add(points, [[0, 1, 2, 3] if up else [3, 2, 1, 0]], [tint])
def inlaid(cx, cz, y, r, wide=.07, gaps=.12):
    n = int(r * 9)
    for i in range(n):
        a, b = 2 * pi * i / n, 2 * pi * (i + 1) / n
        if noise.noise(V((cos(a) * 2.4, r, sin(a) * 2.4))) > gaps - .5:
            gold([V((cx + cos(t) * q, y + .036, cz + sin(t) * q)) for q, t in ((r - wide, a), (r + wide, a), (r + wide, b), (r - wide, b))])
def cogs(cx, cz, y, r, count, long=.5, wide=.3):
    for k in range(count):
        a = 2 * pi * k / count
        d, s, m = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a))), V((cx, y + .036, cz))
        gold([m + d * r - s * wide / 2, m + d * r + s * wide / 2, m + d * (r + long) + s * wide / 2, m + d * (r + long) - s * wide / 2])

ring_floor(0, 42, EXCHANGE, 11, PAVERS, ((3.6, .5), (7.2, .5)), .1)
for r in (3.68, 4.02, 7.28, 7.62):
    inlaid(0, 42, EXCHANGE, r)
cogs(0, 42, EXCHANGE, 4.1, 15)                                         # five spokes, as the hub wants
for k in range(5):
    a = pi / 2 + 2 * pi * k / 5
    d, s, m = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a))), V((0, EXCHANGE + .036, 42))
    gold([m + d * 1.1 - s * .16, m + d * 1.1 + s * .16, m + d * 3.6 + s * .16, m + d * 3.6 - s * .16])
ring_floor(*CRANE, YARD, 13.4, PAVERS, ((7.8, .5), (8.7, .5)), .05)
for r in (7.9, 9.1):
    inlaid(*CRANE, YARD, r)
CX, CZ = MIDDLE
masons(DARK)
ring_floor(CX, CZ, COURT, RADIUS, DARK, ((4.4, .5), (10.2, .55)))
for r in (4.48, 4.82, 10.28, 10.67, 15.4):
    inlaid(CX, CZ, COURT, r)
cogs(CX, CZ, COURT, 10.75, 24, .55, .34)
for k in range(10):
    a = 2 * pi * k / 10 + .3
    d, s, m = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a))), V((CX, COURT + .036, CZ))
    gold([m + d * 5 - s * .07, m + d * 5 + s * .07, m + d * (7.2 if k % 2 else 9.4) + s * .07, m + d * (7.2 if k % 2 else 9.4) - s * .07])

masonry(circle(CX, CZ, RADIUS), 12, parapet=.72, gap=4.45, lamps=0)
masonry(circle(-38, 91, 4.4), 8, gap=4, lamps=0)
for nodes in (LANDING, ONWARD):
    for line in sides(nodes):
        masonry(line, 7, gap=4.6, lamps=0)
masonry(circle(-42, 142, 4.4), 5, gap=4., lamps=0)
masons(BRICK)
masonry(circle(0, 0, 7.2), 9, gap=4.6, lamps=0)
masonry(circle(5.6, 16, 5.4), 7, gap=4.6, lamps=0)
masonry(circle(0, 42, 11), 9, gap=4.8, lamps=0)
masonry(circle(*DOCK, 4.6), 9, gap=4.8, lamps=0)
masonry(circle(-17.4, 12.4, 5.4), 7, gap=5, lamps=0)
masonry(circle(*CRANE, 13.4), 8, gap=5, lamps=0)
masonry(circle(0, 100, 7.2), 8, gap=5, lamps=0)
masonry(circle(18.4, 82, 6.6), 6, gap=5, lamps=0)
for nodes in (ROAD, LANE, ASCENT, WALK, RELIEF, QUAYSIDE, SIDEWAY):
    for line in sides(nodes):
        masonry(line, 7, gap=4.8, lamps=0)
for (x, z), r in ISLANDS:
    # A ring of scorched blocks round each stone island.
    for a in np.arange(0, 2 * pi, .62 / r):
        px, pz = x + cos(a) * (r + .1), z + sin(a) * (r + .1)
        if inside_at(px + cos(a) * .7, pz + sin(a) * .7) < -.3:
            for k in range(3):
                stone(stones, (px + cos(a) * .06 * k, BANK - .2 - k * .45, pz + sin(a) * .06 * k), (.66, .46, .6), 90 - degrees(a), rough=.05, chips=2, tint=random.choice(DARK).lerp(BRICK[k], .45), bevel=.05, ao=.3)

# ---- what a city is made of -----------------------------------------------------------------------------------------------------------

def opening(put, yaw, w, h, module=stones, lit=None):
    """An arched door or window on a wall that faces local -z."""
    heart = lights if lit else module
    box(heart, put(V((0, h * .4, .02))), (w, h * .8, .12), yaw, tint=lit or lin("3b2532"), bevel=0, ao=0, jitter=0)
    hull(heart, [put(V((cos(t) * w / 2, h * .8 + sin(t) * w / 2, e))) for t in np.linspace(0, pi, 7) for e in (-.04, .08)], lit or lin("3b2532"), bevel=0, ao=0, jitter=0)
    for t in np.linspace(.2, pi - .2, 5):
        stone(module, put(V((cos(t) * (w / 2 + .1), h * .8 + sin(t) * (w / 2 + .1), -.05))), (.28, .24, .2), yaw, rough=.02, chips=0, tint=CREAM_[1], roll=degrees(t) - 90, bevel=0)

def house(x, z, y, w, d, h, yaw, into=None, plain=False):
    """A house of the kiln city: plaster or brick, a red roof, arched windows, some of them lit."""
    m, put = into or stones, frame((x, y, z), yaw)
    tint = random.choice(CREAM_ + CREAM_ + BRICK[:2])
    box(m, (x, y + h / 2 - .8, z), (w, h + 1.6, d), yaw, tint=tint, bevel=0 if plain else .05, ao=.2, jitter=.03)
    if plain:
        for k in range(max(1, int(w / 2))):
            c = put(V((-w / 2 + (k + .5) * w / max(1, int(w / 2)), h * .6, -d / 2 - .03)))
            box(m, c, (.5, .9, .1), yaw, tint=lin("ffce84") if random.random() < .4 else lin("4b2f3f"), bevel=0, ao=0, jitter=0)
    else:
        box(m, (x, y - .1, z), (w + .16, .7, d + .16), yaw, tint=random.choice(BRICK), bevel=.04, ao=.2)
        opening(frame(put(V((random.uniform(-.25, .25) * w, 0, -d / 2))), yaw), yaw, .95, 1.9)
        for k in range(max(1, int(w / 1.7))):
            opening(frame(put(V((-w / 2 + (k + .5) * w / max(1, int(w / 1.7)), h * .58, -d / 2))), yaw), yaw, .5, .85, lit=LAMP if random.random() < .45 else None)
    if random.random() < .82:
        roof(m, (x, y + h, z), w, d, min(w, d) * random.uniform(.3, .42), .32, .04, max(.05, (w - d) / 2), steps_=3 if plain else 5, sides=1 if plain else 3, snow=9, tints=REDTILE, eave=lin("6f3433")) if abs(yaw) < 1 else \
            hull(m, [put(V(p)) for p in ((-w / 2 - .3, h, -d / 2 - .3), (w / 2 + .3, h, -d / 2 - .3), (w / 2 + .3, h, d / 2 + .3), (-w / 2 - .3, h, d / 2 + .3), (-w / 2, h + d * .36, 0), (w / 2, h + d * .36, 0))], random.choice(REDTILE), bevel=0, ao=.12, jitter=.05)
    else:
        box(m, (x, y + h + .15, z), (w + .3, .3, d + .3), yaw, tint=random.choice(CREAM_), bevel=0 if plain else .04)

def vein(m, at, first, last, a, r=.1, branches=3):
    """The network's gold climbing something round: at(angle, share of its height) gives points."""
    t, line = first, [(a, first)]
    while t < last:
        t += random.uniform(.07, .14)
        a += random.uniform(-.3, .3)
        line.append((a, min(t, last)))
    for p, q in zip(line, line[1:]):
        if (at(*p) - at(*q)).length < r:
            continue
        tube(m, at(*p), at(*q), r, r * .95, GOLD_LIT, n=6, bevel=0, ao=0)
        lump(m, at(*q), r * 1.7, GOLD_LIT, squash=1, n=7, bevel=0, ao=0)
    for _ in range(branches):
        b, t = line[random.randrange(1, len(line))]
        turn = random.choice((-1, 1))
        for _ in range(random.choice((1, 2))):
            nb, nt = b + turn * random.uniform(.2, .45), min(last, t + random.uniform(.03, .1))
            if (at(b, t) - at(nb, nt)).length > r:
                tube(m, at(b, t), at(nb, nt), r * .75, r * .6, GOLD_LIT, n=5, bevel=0, ao=0)
            b, t = nb, nt

def kiln(x, z, y, r, h, into=None, plain=False, veins=3, mouth=True, fire=True, box_=True):
    """A bottle of brick with a fire in it."""
    m = into or stones
    n, sides_ = max(4, int(h / (1.6 if plain else .85))), 12 if plain else 18
    wide = lambda t: r * (1 - .52 * clamp(t) ** 1.15)
    for k in range(n):
        a, b = k / n, (k + 1) / n
        tint = random.choice(BRICK)
        hull(m, [V((x + cos(t + k * .2) * wide(s) * e, y - .6 * (k == 0) + h * s, z + sin(t + k * .2) * wide(s) * e)) for s, e in ((a, 1.012), (b, .995)) for t in np.linspace(0, 2 * pi, sides_ + 1)[:-1]], tint, bevel=0 if plain else .03, ao=.12, jitter=.05)
    for s, e in ((.0, 1.1), (.62, 1.05), (1., 1.2)):
        tube(m, (x, y + h * s - .1, z), (x, y + h * s + h * .045, z), wide(s) * e, wide(s) * e, CREAM_[1] if s < 1 else BRICK[4], n=sides_, bevel=0 if plain else .03)
    tube(lights if not plain else m, (x, y + h * 1.04, z), (x, y + h * 1.055, z), wide(1) * .9, wide(1) * .9, FIRE, n=sides_, bevel=0, ao=0, jitter=0)
    on = lambda a, t: V((x + cos(a) * (wide(t) + .05), y + h * t, z + sin(a) * (wide(t) + .05)))
    for k in range(veins):
        vein(m, on, .05, random.uniform(.6, .95), -pi / 2 + (k - (veins - 1) / 2) * .95 + random.uniform(-.15, .15) + (.5 if veins == 2 else 0), .08 + .012 * r, 3)
    if mouth:
        front, s = z - wide(.1) - .05, r * .3
        put = frame((x, y, front), 0)
        hull(lights, [put(V((cos(t) * s, max(0, s * 1.1 + sin(t) * s) if sin(t) > 0 else 0, e))) for t in np.linspace(-.2, pi + .2, 9) for e in (-.06, .5)], FIRE, bevel=0, ao=.3, jitter=0)
        hull(lights, [put(V((cos(t) * s * .6, max(0, s * .7 + sin(t) * s * .6) if sin(t) > 0 else 0, e))) for t in np.linspace(-.2, pi + .2, 9) for e in (-.12, -.05)], FLAME, bevel=0, ao=0, jitter=0)
        for t in np.linspace(0, pi, 9):
            stone(m, put(V((cos(t) * s * 1.22, s * 1.1 + sin(t) * s * 1.22, 0))), (s * .42, s * .36, .8), rough=.02, chips=0, tint=CREAM_[1], roll=degrees(t) - 90, bevel=.02)
        for e in (-1, 1):
            stone(m, put(V((e * s * 1.22, s * .5, 0))), (s * .4, s * 1.2, .8), rough=.02, chips=1, tint=CREAM_[3], bevel=.02)
    if box_ and inside_at(x, max(z - r - 1.5, -39)) > -2.5:
        solid(x, y - .5, z, r * 1.8, h, r * 1.8)

def smoke(x, y, z, r, tall):
    """Smoke that leans with the evening wind."""
    for k in range(int(tall / r * 1.7)):
        t = k * r / 1.7
        c = V((x + t * .42 + random.uniform(-.3, .3) * r, y + t, z + random.uniform(-.4, .4) * r))
        q = r * (.6 + t / tall * 1.1) * random.uniform(.8, 1.1)
        verts, faces = SMALL
        points = [c + V((v.x, v.y * .8, v.z)) * q * (1 + .34 * noise.noise(v * 1.5 + c)) for v in verts]
        dark, light = lin("8a6d80"), lin("d3a6ae")
        shade = [aired(dark.lerp(light, clamp((p.y - c.y + q) / (2 * q) * .8 + t / tall * .3)), p.x, p.z) for p in points]
        clouds.add(points, faces, [[shade[i] for i in f] for f in faces])

# The city's terraces: arched retaining walls along every step of the hill that faces the way.
def terraces():
    cx_, cz_ = np.arange(-12, 104, .5), np.arange(52, 172, .5)
    X, Z = np.meshgrid(cx_, cz_)
    p_ = relief(X, Z, SPOTS, 2.8) + 2. * rough(X, Z, 10, 221) * .2
    count = 0
    for tier in range(0, 18):
        used = []
        for a, b in contour(near_field(X, Z) - (tier + .86) * TIER + TIER * .5, cx_, cz_):
            x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
            if urban_at(x, z) < .6 or inside_at(x, z) > -.9 or not free(x, z, .5):
                continue
            gx_, gz_ = ground_at(x + .8, z) - ground_at(x - .8, z), ground_at(x, z + .8) - ground_at(x, z - .8)
            size = math.hypot(gx_, gz_)
            if size < 1.4 or gz_ < .35 * size or any(math.hypot(x - p, z - q) < 2.75 for p, q in used):
                continue
            used.append((x, z))
            nx, nz = -gx_ / size, -gz_ / size
            foot, top = ground_at(x + nx * 1.3, z + nz * 1.3), ground_at(x - nx * 1.3, z - nz * 1.3)
            tall = top - foot
            if tall < 1.6 or tall > 7 or hides(x, z, top + .3):
                continue
            yaw, far_ = degrees(math.atan2(-nx, -nz)), z > 128
            c = V((x + nx * .35, 0, z + nz * .35))
            put = frame((c.x, foot, c.z), yaw)
            box(stones, (c.x, foot + tall / 2 - .3, c.z), (3., tall + .6, .7), yaw, tint=random.choice(BRICK), bevel=0, ao=.25, jitter=.04)
            r = min(1., tall * .32)
            if tall > 2.2 and (count := count + 1):
                deep = lin("4b2a38")
                lit = random.random() < .22
                hull(lights if lit else stones, [put(V((cos(t) * r, max(0, tall * .82 - r - .3) + max(0, sin(t)) * r if sin(t) >= 0 else 0, e))) for t in list(np.linspace(0, pi, 9)) for e in (-.42, -.3)]
                     + [put(V((s * r, 0, e))) for s in (-1, 1) for e in (-.42, -.3)], (FIRE * .8 if lit else deep), bevel=0, ao=.2 if lit else 0, jitter=0)
                if not far_:
                    for t in np.linspace(0, pi, 7):
                        stone(stones, put(V((cos(t) * (r + .12), max(0, tall * .82 - r - .3) + sin(t) * (r + .12), -.42))), (.42, .3, .22), yaw, rough=.02, chips=0, tint=CREAM_[1], roll=degrees(t) - 90, bevel=0)
            box(stones, put(V((0, tall + .1, -.05))), (3.1, .3, .95), yaw, tint=random.choice(CREAM_), bevel=0 if far_ else .04, ao=.05)
            for e in (-1.42, 1.42):
                box(stones, put(V((e, tall / 2, -.3))), (.42, tall + .3, .6), yaw, tint=BRICK[1], bevel=0, ao=.2)
    return count
def near_field(X, Z):
    return height(X.ravel(), Z.ravel()).reshape(X.shape)
bays = terraces()

homes, tries = [], 0
while len(homes) < 130 and tries < 60000:
    tries += 1
    x, z = random.uniform(-8, 98), random.uniform(56, 168)
    if urban_at(x, z) < .7 or not free(x, z, 3):
        continue
    w, d, h = random.uniform(3.4, 6.2), random.uniform(3., 4.4), random.uniform(2.6, 4.4) * (1.25 if z > 108 else .8)
    y = ground_at(x, z)
    spots_ = [ground_at(x + sx * w * .5, z + sz * d * .5) for sx in (-1, 1) for sz in (-1, 1)]
    if max(spots_) - min(spots_) > .8 or max(inside_at(x + sx * w * .6, z + sz * d * .6) for sx in (-1, 0, 1) for sz in (-1, 0, 1)) > -.8 or basin_at(x, z) > -5:
        continue
    if any(abs(x - p) < (w + q) / 2 + .5 and abs(z - r) < (d + s) / 2 + 1.1 for p, r, q, s in homes) or any(math.hypot(x - p, z - q) < 6 for p, q in ((78, 126), (78, 100), (75, 70), (23, 130), (23, 112), (-5, 130), (62, 118), (36, 114), (8, 114))):
        continue
    if hides(x, z, y + h * 1.32):
        continue
    homes.append((x, z, w, d))
    house(x, z, min(spots_), w, d, h, random.choice((0, 0, 0, random.uniform(-14, 14))), plain=z > 130)

# Kilns: the great one that feeds the crane, those behind the press walk, and more up the hill.
kiln(54, 108.8, YARD, 5., 13., veins=4)
kiln(36.4, 114.6, ground_at(36.4, 114.6) - .4, 3.6, 10.5); kiln(8.4, 114, ground_at(8.4, 114) - .4, 3.3, 9.5); kiln(68, 112, ground_at(68, 112) - .4, 3.6, 10)
kiln(79.6, 62, ground_at(79.6, 62) - .5, 3.8, 11); kiln(85, 78, ground_at(85, 78) - .5, 3.4, 9.5)
kiln(18.6, 91.2, ground_at(18.6, 91.2) - .2, 2.6, 6.2)
for x, z, r, h in ((14, 130, 4, 12), (44, 132, 4.6, 14), (66, 134, 4, 12), (90, 126, 4.4, 13), (30, 152, 5, 15), (58, 156, 5, 15), (84, 154, 5, 16), (2, 146, 4, 12)):
    kiln(x, z, ground_at(x, z) - .6, r, h, plain=True, veins=2, mouth=False)
for x, y, z, r, tall in ((54, 23, 108.8, 1.7, 26), (36.4, 25, 114.6, 1.2, 17), (79.6, 24, 62, 1.2, 17), (44, 46, 132, 1.7, 22), (84, 66, 154, 2.2, 30), (14, 38, 130, 1.4, 17)):
    smoke(x, y, z, r, tall)

# ---- the works ------------------------------------------------------------------------------------------------------------------------

# The tap: a brick spout from the great kiln to where the ladle hangs to be filled.
TX, TZ = CRANE[0], CRANE[1] + RING
for k in range(5):
    stone(stones, (TX, YARD + 5.4 - k * .22, 104.4 - k * .8), (1.5, .8, .86), 0, rough=.03, chips=1, tint=random.choice(BRICK), bevel=.04)
box(stones, (TX, YARD + 2.2, 103.6), (1.7, 4.8, 1.3), tint=BRICK[2], bevel=.06, ao=.3)
molten([[V((TX + e, YARD + 5.86 - k * .235, 104.6 - k * .86)) for e in (-.42, 0, .42)] for k in range(5)], .5)
PLACES["tap"] = [TX, YARD + 4.8, 100.8]
solid(TX, YARD - .5, 104.2, 2.2, 6, 2.6)
masons(BRICK)

# The crane's post.
hull(stones, ring_points((CRANE[0], YARD - .1, CRANE[1]), (CRANE[0], YARD + .7, CRANE[1]), 1.5, 1.35, 12), BRICK[0], bevel=.06)
tube(stones, (CRANE[0], YARD + .6, CRANE[1]), (CRANE[0], YARD + 5.9, CRANE[1]), .55, .42, lin("54404c"), n=10, bevel=.03)
for y in (1.2, 2.8, 4.4):
    tube(stones, (CRANE[0], YARD + y, CRANE[1]), (CRANE[0], YARD + y + .28, CRANE[1]), .62, .62, GOLD, n=12, bevel=.03)
solid(CRANE[0], YARD - .5, CRANE[1], 2.2, 7, 2.2)
BEAM, IRON_ = [lin(h) for h in ("7a5547", "6a483f", "8a6251")], lin("4d3f4a")
arm = piece("Arm")
box(arm, (0, 5.5, RING / 2 - 1.2), (.5, .6, RING + 3.4), tint=BEAM[0], bevel=.04)
box(arm, (0, 6.02, RING / 2 - 1.2), (.62, .12, RING + 3.4), tint=GOLD * .8, bevel=.02)
tube(arm, (0, 5.1, 0), (0, 6.6, 0), .5, .4, IRON_, n=10, bevel=.03)
for e in (.45, .95):
    tube(arm, (0, 6.5, 0), (0, 5.8, RING * e), .05, .05, IRON_, n=5, bevel=0)
box(arm, (0, 5.4, -2.7), (1.3, 1.2, 1.1), tint=IRON_, bevel=.06)       # its counterweight
for sx in (-.42, .42):
    for k in range(9):
        a, b = V((sx * .4 + sx * .6 * k / 9, 5.2 - k * .28, RING)), V((sx * .4 + sx * .6 * (k + 1) / 9, 5.2 - (k + 1) * .28, RING))
        tube(arm, a, b, .06 if k % 2 else .035, .06 if k % 2 else .035, IRON_, n=5, bevel=0)
ladle = piece("Ladle")                                                 # its rim at 2.6 m, its foot at 1 m
for k, (r0, r1, tint) in enumerate(((.55, .82, BEAM[1]), (.82, .98, lin("6a4a45")), (.98, 1.06, BEAM[1]), (1.06, 1.1, GOLD * .85))):
    hull(ladle, ring_points((0, 1. + k * .42, 0), (0, 1.42 + k * .42 - (.18 if k == 3 else 0), 0), r0, r1, 14), tint, bevel=.03, ao=.15)
for y in (1.4, 2.2):
    tube(ladle, (0, y, 0), (0, y + .12, 0), 1.06 if y > 2 else .9, 1.1 if y > 2 else .92, IRON_, n=14, bevel=.01)
for a in np.linspace(0, 2 * pi, 11)[:-1]:
    lump(ladle, (cos(a) * 1.1, 2.26, sin(a) * 1.1), .07, GOLD_LIT, squash=1, n=6, bevel=0, ao=0)
for e in (-1, 1):
    tube(ladle, (e * 1.12, 2.1, 0), (e * .52, 2.95, 0), .07, .07, IRON_, n=6, bevel=0)
box(ladle, (0, 2.95, 0), (1.3, .16, .22), tint=GOLD * .8, bevel=.02)
brim = piece("Brim", "molten")
disc_ = [V((cos(a) * .98, 2.42, sin(a) * .98)) for a in np.linspace(0, 2 * pi, 15)[:-1]]
brim.add(disc_, [list(range(14))[::-1]], [V((0, 0, 0))])
brim.add(disc_, [list(range(14))], [V((0, 0, 0))])

def gear(m, spokes, r, thick, tint, hub=.42, teeth=None, flat=True, put=lambda p: V(p)):
    """A cog in the x-y plane."""
    teeth = teeth or spokes * 3
    n = teeth * 4
    ring = lambda q, e: [put((cos(2 * pi * i / n) * q, sin(2 * pi * i / n) * q, e)) for i in range(n)]
    outer = [r if (i % 4) in (0, 1) else r * .86 for i in range(n)]
    front, back = ([put((cos(2 * pi * (i + .5) / n) * outer[i], sin(2 * pi * (i + .5) / n) * outer[i], e)) for i in range(n)] for e in (-thick / 2, thick / 2))
    inner_f, inner_b = ring(r * .66, -thick / 2), ring(r * .66, thick / 2)
    points = front + back + inner_f + inner_b
    centre = put((0, 0, 0))
    faces, colors = [], []
    def quad(f, want, c):
        p = [points[i] for i in f]
        if (p[1] - p[0]).cross(p[2] - p[0]).dot(want) < 0:
            f = f[::-1]
        faces.append(f); colors.append(c)
    z_ = (put((0, 0, 1)) - centre).normalized()
    for i in range(n):
        j = (i + 1) % n
        quad([i, j, 2 * n + j, 2 * n + i], -z_, tint)
        quad([n + i, n + j, 3 * n + j, 3 * n + i], z_, tint * .8)
        out = ((points[i] + points[j]) / 2 - centre)
        quad([i, j, n + j, n + i], out, tint * 1.12)
        quad([2 * n + i, 2 * n + j, 3 * n + j, 3 * n + i], -out, tint * .7)
    m.add(points, faces, colors)
    for k in range(spokes):
        a = pi / 2 + 2 * pi * k / spokes
        d, s = V((cos(a), sin(a), 0)), V((-sin(a), cos(a), 0))
        hull(m, [put(d * q + s * w * e + V((0, 0, f * thick * .42))) for q, w in ((r * hub * .7, r * .11), (r * .7, r * .085)) for e in (-1, 1) for f in (-1, 1)], tint * .95, bevel=.02, ao=0, jitter=.02)
    hull(m, ring_points(put((0, 0, -thick * .62)), put((0, 0, thick * .62)), r * hub * .62, r * hub * .62, 14), tint * 1.05, bevel=.03, ao=0, jitter=.02)

wheel = piece("Gear")
gear(wheel, 5, 1.45, .42, GOLD_LIT)
for spokes, bearing in MOULDS:
    m = piece(f"Mould{spokes}")                                        # a bed of black sand with the shape pressed into it
    for a in np.linspace(0, 2 * pi, 13)[:-1]:
        stone(m, (cos(a) * 1.86, .1, sin(a) * 1.86), (1.02, .34, .4), 90 - degrees(a), rough=.03, chips=1, tint=random.choice(BRICK), bevel=.04)
    hull(m, [V((cos(a) * 1.72, h, sin(a) * 1.72)) for a in np.linspace(0, 2 * pi, 17)[:-1] for h in (-.1, .14)], lin("3a2c35"), bevel=.02, ao=0)
    gear(m, spokes, 1.45, .06, lin("a88f80"), put=lambda p: V((p[0], .16 - p[2] * .5, p[1])))
    t = radians(bearing)
    x, z = CRANE[0] + cos(t) * RING, CRANE[1] + sin(t) * RING
    PLACES.setdefault("moulds", []).append({"spokes": spokes, "bearing": bearing, "at": [round(x, 3), YARD, round(z, 3)]})

def press(x):
    """One of the walk's presses: an arm that reaches out from the wall behind, so that nothing stands before the camera."""
    z, y = 103., path_at(x, 103)
    for k in range(9):
        for e in (-1.7, 1.7):
            stone(stones, (x + e, y + .4 + k * .82, z + 5.4), (1.25, .8, 1.7), rough=.04, chips=1, tint=random.choice(BRICK), bevel=.05)
    box(stones, (x, y + 3.6, z + 5.9), (2.2, 7.2, .8), tint=lin("5b3b41"), bevel=.05)
    for y_, h in ((7.4, .9), (8.2, .5)):
        box(stones, (x, y + y_, z + 2.6), (3.9, h, 7.6), tint=lin("5f4650") if y_ < 8 else GOLD * .8, bevel=.06)
    for e in (-1.5, 1.5):
        tube(stones, (x + e, y + 3.6, z + 4.6), (x + e, y + 7.2, z + .4), .2, .2, IRON_, n=7, bevel=0)
        for k in range(3):
            lump(stones, (x + e * 1.1, y + 7.5, z - .6 + k * 2.2), .17, GOLD_LIT, squash=1, n=7, bevel=0, ao=0)
    gear(stones, 6, 1.5, .4, GOLD * .85, put=lambda p: V((x + p[0], y + 7.2 + p[1], z - 1.45 + p[2])))
    # What it strikes: an iron bed let into the walk.
    low = lambda sx: path_at(x + sx * 2.25, z)
    hull(stones, [V((x + sx * 2.25, low(sx) + h, z + sz * 3.1)) for sx in (-1, 1) for sz in (-1, 1) for h in (.075, -.2)], lin("574650"), bevel=.04, ao=0, jitter=.02)
    for sx in (-1, 1):
        gold([V((x + sx * 2.05 + e, low(sx) + .1, z + s)) for e, s in ((-.05, -2.9), (.05, -2.9), (.05, 2.9), (-.05, 2.9))])
    solid(x, y - .5, z + 5.6, 4.6, 8, 2.)
    PLACES.setdefault("presses", []).append([x, round(y, 3), z])
for x in PRESSES:
    press(x)
hammer = piece("Hammer")
box(hammer, (0, .95, 0), (4.3, 1.6, 6.), tint=lin("6d525a"), bevel=.12, ao=.2)
box(hammer, (0, .16, 0), (4.5, .32, 6.2), tint=lin("8d6f6c"), bevel=.06, ao=0)
box(hammer, (0, 1.8, 0), (4.4, .24, 6.1), tint=GOLD * .85, bevel=.04)
tube(hammer, (0, 1.8, 0), (0, 8.6, 0), .5, .5, lin("b79a86"), n=12, bevel=.02)
for sx in (-1, 1):
    for sz in (-2.2, 0, 2.2):
        lump(hammer, (sx * 2.16, 1.1, sz), .2, GOLD_LIT, squash=1, n=7, bevel=0, ao=0)
gear(hammer, 5, .78, .1, GOLD_LIT, put=lambda p: V((p[0], .98 + p[1], -3.03 + p[2])))

# The bath, at the end of the walk.
BX, BZ = -1.6, 103.4
for a in np.linspace(0, 2 * pi, 17)[:-1]:
    for k in range(2):
        stone(stones, (BX + cos(a) * 2.5, BATH + .25 + k * .42, BZ + sin(a) * 2.5), (1.06, .42, .62), 90 - degrees(a), rough=.03, chips=1, tint=random.choice(CREAM_ if k else BRICK), bevel=.04)
river.add([V((BX + cos(a) * 2.35, BATH + .62, BZ + sin(a) * 2.35)) for a in np.linspace(0, 2 * pi, 17)[:-1]], [list(range(16))[::-1]], [lin("4fa3ae")], [(cos(a) * 2, sin(a) * 2) for a in np.linspace(0, 2 * pi, 17)[:-1]])
PLACES["bath"] = [BX, BATH + .62, BZ]
solid(BX, BATH - .4, BZ, 4.6, 1.5, 4.6)

# The rail the gear rolls on, from the yard to the hub.
walk_line, relief_line = curve(WALK), curve(RELIEF)
way = [(47.4, 94.2, YARD)] + [(*beside(p, q, 2.55, -1), p[2]) for p, q in zip(walk_line[:-1], walk_line[1:])][::4] + [(BX + .3, BZ - .6, BATH)]
way += [(*beside(p, q, 2.5, 1), p[2]) for p, q in zip(relief_line[:-1], relief_line[1:])][4::4] + [(4.4, 50.6, EXCHANGE), (HUB[0], HUB[1] - 1.1, EXCHANGE)]
RAILS = curve([(x, z, y, 1) for x, z, y in way], .8)
for p, q in zip(RAILS[:-1], RAILS[1:]):
    if math.hypot(p[0] - BX, p[1] - BZ) < 2.2 or inside_at(p[0], p[1]) < .1:
        continue
    for side in (-1, 1):
        a, b = beside(p, q, .24, side), beside(p, q, .24, side)
        b = (b[0] + q[0] - p[0], b[1] + q[1] - p[1])
        tube(stones, (a[0], path_at(*a) + .04, a[1]), (b[0], path_at(*b) + .04, b[1]), .05, .05, lin("7d6068"), n=5, bevel=0, ao=0)
PLACES["rails"] = [{"at": [round(float(k), 3) for k in (x, y, z)]} for x, z, y, _ in RAILS]

# The hoist's drive on the exchange: a housing with everything in it but one gear.
HX, HZ = HUB
def drive():
    y = EXCHANGE
    for k in range(9):
        x = HX - 4.4
        while x < HX + 4.3:
            wide = min(random.uniform(.8, 1.5), HX + 4.4 - x)
            c = x + wide / 2
            x += wide
            if math.hypot(c - HX, y + .3 + k * .62 - (y + 2.6)) < 1.75:
                continue
            stone(stones, (c, y + .3 + k * .62, HZ + 1.), (wide * .985, .61, 1.3), rough=.035, chips=random.choice((0, 1, 1)), tint=random.choice(BRICK), bevel=.045, ao=.18)
    box(stones, (HX, y + 2.8, HZ + 1.9), (8.4, 6., .7), tint=lin("4a2f39"), bevel=.04)
    for t in np.linspace(0, 2 * pi, 19)[:-1]:
        stone(stones, (HX + cos(t) * 1.86, y + 2.6 + sin(t) * 1.86, HZ + .32), (.6, .34, .5), rough=.02, chips=0, tint=CREAM_[1], roll=degrees(t) - 90, bevel=.03)
    hull(stones, ring_points((HX, y + 2.6, HZ + 1.6), (HX, y + 2.6, HZ + .1), .3, .3, 12), GOLD, bevel=.02)      # the bare axle
    gear(stones, 7, 1.05, .34, GOLD * .85, put=lambda p: V((HX - 2.75 + p[0], y + 4.55 + p[1], HZ + .25 + p[2])))
    gear(stones, 8, 1.3, .34, GOLD * .85, put=lambda p: V((HX + 2.95 + p[0], y + 4.2 + p[1], HZ + .25 + p[2])))
    roof(stones, (HX, y + 5.85, HZ + 1.2), 9., 2.6, 1.5, .5, .1, 3.2, steps_=6, sides=4, snow=9, tints=REDTILE, eave=lin("6f3433"))
    solid(HX, y - .5, HZ + 1.3, 9, 7, 2.2)
    # The old gear, in pieces before it: three of five spokes are left on the larger part.
    put = frame((HX - 4.7, y + .34, HZ - 2.4), 24, 74, 8)
    gear(stones, 5, 1.4, .4, lin("9b7d63"), put=lambda p: put(V(p)))
    # Its chain, on posts, to where the hoist waits.
    posts = [(HX - 4.6, HZ + 1.2, y + 5.4), (-9.6, 53.2, y + 5.6), (-19.8, 51.4, y + 5.2)]
    for x, z, top in posts[1:]:
        tube(stones, (x, ground_at(x, z) - .5, z), (x, top + .4, z), .26, .2, BEAM[1], n=7, bevel=.02)
        tube(stones, (x, top, z - .3), (x, top, z + .3), .5, .5, GOLD * .85, n=12, bevel=.02)
    for a, b in zip(posts, posts[1:]):
        for off in (-.42, .42):
            rope((a[0], a[2] + off, a[1]), (b[0], b[2] + off, b[1]), .3, .055, 8)
drive()
PLACES["hub"] = [HX, EXCHANGE + 2.6, HZ + .2]

# The hoist's track up to the court.
A, B = V((SLED[0][0], SLED[0][2], SLED[0][1])), V((SLED[1][0], SLED[1][2], SLED[1][1]))
along = (B - A).normalized()
flat = V((along.x, 0, along.z)).normalized()
side_ = V((-flat.z, 0, flat.x))
for e in (-1.7, 1.7):
    for k in range(20):
        p, q = A.lerp(B, (k - 1.2) / 20) + side_ * e - V((0, 1.15, 0)), A.lerp(B, (k - .2) / 20) + side_ * e - V((0, 1.15, 0))
        tube(stones, p, q, .16, .16, lin("7d6068"), n=6, bevel=0)
for k in range(24):
    c = A.lerp(B, (k - .5) / 24) - V((0, 1.36, 0))
    box(stones, c, (5., .24, .34), degrees(math.atan2(flat.x, flat.z)), tint=random.choice(BEAM), bevel=.02)
for k in range(1, 12):
    c = A.lerp(B, k / 12) - V((0, 1.5, 0))
    for e in (-1.7, 1.7):
        top, foot = c + side_ * e, c + side_ * e * 1.7
        foot.y = ground_at(foot.x, foot.z) - .6
        if foot.y < top.y - 1:
            tube(stones, foot, top, .24, .18, random.choice(BEAM), n=6, bevel=0)
    if c.y - ground_at(c.x, c.z) > 5:
        for h in (.35, .7):
            y = ground_at(c.x, c.z) + (c.y - ground_at(c.x, c.z)) * h
            w = 1.7 * (1.7 - .7 * h) + .3
            tube(stones, c * 1 + side_ * w - V((0, c.y - y, 0)), c * 1 - side_ * w - V((0, c.y - y, 0)), .12, .12, random.choice(BEAM), n=5, bevel=0)
sled = piece("Sled")
W, D = SLED_SIZE
for k in range(9):
    box(sled, (-W / 2 + (k + .5) * W / 9, -.09, 0), (W / 9 * .97, .18, D), tint=random.choice(BEAM), bevel=.02, ao=0)
for e in (-1, 1):
    box(sled, (0, -.3, e * (D / 2 - .3)), (W, .3, .4), tint=IRON_, bevel=.03)
    box(sled, (e * (W / 2 - .06), .02, 0), (.16, .3, D), tint=GOLD * .85, bevel=.02)
hull(sled, [V((sx * 2.1, y, z)) for sx in (-1, 1) for y, z in ((-.4, -2.8), (-.4, 2.8), (-1.05, -2.8), (-.75, 2.8))], IRON_, bevel=.05)
for sx in (-1, 1):
    for sz in (-1, 1):
        x, z = sx * (W / 2 - .2), sz * (D / 2 - .2)
        tube(sled, (x, 0, z), (x, 1.3, z), .11, .09, GOLD, n=7, bevel=.02)
        lump(sled, (x, 1.42, z), .17, GOLD_LIT, squash=1, n=8, bevel=0, ao=0)
gear(sled, 5, 1.2, .05, GOLD_LIT, put=lambda p: V((p[0], .03 - p[2] * .4, p[1])))
PLACES["sled"] = [[A.x, A.y, A.z], [B.x, B.y, B.z]]

lever = piece("Lever")                                                 # struck to let the hoist go
stone(lever, (0, .3, 0), (1.1, .7, 1.1), rough=.03, chips=1, tint=BRICK[1], bevel=.05)
tube(lever, (0, .6, 0), (0, 1.7, -.3), .1, .08, IRON_, n=8, bevel=0)
lump(lever, (0, 1.78, -.32), .2, GOLD_LIT, squash=1, n=9, bevel=0, ao=0)
PLACES["lever"] = [-13.4, EXCHANGE, 49.2]

valve = piece("Valve")                                                 # a hand wheel on a pipe
stone(valve, (0, .16, 0), (1., .36, 1.), rough=.03, chips=1, tint=BRICK[2], bevel=.05)
tube(valve, (0, .2, 0), (0, 1.12, 0), .2, .18, lin("4f7f86"), n=10, bevel=.02)
tube(valve, (0, .5, 0), (0, .5, .9), .15, .15, lin("4f7f86"), n=9, bevel=.02)
tube(valve, (0, .5, .85), (0, -1.2, 1.), .15, .15, lin("4f7f86"), n=9, bevel=.02)
wheel_ = piece("Wheel")                                                # that hand wheel, its middle at 0, turning round y
for a, b in zip(np.linspace(0, 2 * pi, 15), np.linspace(0, 2 * pi, 15)[1:]):
    tube(wheel_, (cos(a) * .5, 0, sin(a) * .5), (cos(b) * .5, 0, sin(b) * .5), .055, .055, lin("6fb1b6"), n=6, bevel=0, ao=0)
for k in range(4):
    tube(wheel_, (0, 0, 0), (cos(k * pi / 2) * .5, 0, sin(k * pi / 2) * .5), .04, .04, lin("6fb1b6"), n=5, bevel=0, ao=0)
lump(wheel_, (0, .02, 0), .13, GOLD_LIT, squash=1, n=8, bevel=0, ao=0)
for k, ((x, z), r) in enumerate(ISLANDS):
    a = radians((90, 90, 90, 90, -90, 60)[k])
    PLACES.setdefault("valves", []).append([round(x + cos(a) * (r - 1.), 3), BANK, round(z + sin(a) * (r - 1.), 3)])

for k, (i, j) in enumerate(CHANNELS):
    (a, ra), (b, rb) = ISLANDS[i], ISLANDS[j]
    a, b = V((a[0], 0, a[1])), V((b[0], 0, b[1]))
    d = (b - a).normalized()
    s, m = V((-d.z, 0, d.x)), piece(f"Crust{k}")
    start, long = a + d * (ra - .45), (b - a).length - ra - rb + .9
    rows, n = [], max(4, round(long / 1.15))
    for r in range(n):
        cut_ = sorted([-1.75, random.uniform(-.75, -.2), random.uniform(.3, .85), 1.75])
        for p, q in zip(cut_, cut_[1:]):
            z0, z1 = r * long / n, (r + 1) * long / n
            loop = [(p + .05, z0 + .05), (q - .05, z0 + .05), (q - .05, z1 - .05), (p + .05, z1 - .05)]
            loop = [(u * (1 + .06 * noise.noise(V((r, u, 3)))), v + random.uniform(-.06, .06)) for u, v in loop]
            up = random.uniform(-.02, .04)
            hull(m, [start + s * u + d * v + V((0, h, 0)) for u, v in loop for h in (LAKE + .24 + up, LAKE - .35)], random.choice((lin("4d3a44"), lin("5a434b"), lin("43323d"))), bevel=.05, ao=.4, jitter=.06, edge=.22)
    c = start + d * long / 2
    PLACES.setdefault("channels", []).append({"from": i, "to": j, "at": [round(c.x, 3), LAKE + .24, round(c.z, 3)], "long": round(long, 3), "yaw": round(degrees(math.atan2(d.x, d.z)), 2)})

bars = piece("Bars")
for k in range(9):
    tube(bars, (-3.2 + k * .8, 0, 0), (-3.2 + k * .8, 3.4, 0), .08, .08, IRON_, n=6, bevel=0)
for y in (.8, 2.8):
    box(bars, (0, y, 0), (7., .18, .16), tint=GOLD * .85, bevel=.02)

# ---- gates, arches, the court's ruins ---------------------------------------------------------------------------------------------------

def arch_gate(x, y, z, half, tall, yaw=0., tints=BRICK, veined=True):
    put = frame((x, y, z), yaw)
    for e in (-1, 1):
        for k in range(int(tall / .7)):
            stone(stones, put(V((e * (half + .75), .35 + k * .7, 0))), (1.5, .69, 1.5), yaw, rough=.04, chips=2, tint=random.choice(tints), bevel=.06)
        q = put(V((e * (half + .75), 0, 0)))
        solid(q[0], y - .2, q[2], 1.5, tall + 2, 1.5, yaw)
    n = 15
    for i in range(n):
        t = pi * (i + .5) / n
        stone(stones, put(V((cos(t) * (half + .75), tall + sin(t) * (half + .75), 0))), (pi * (half + .75) / n * 1.06, 1.5, 1.4), yaw, rough=.03, chips=1, tint=random.choice(tints), roll=degrees(t) - 90, bevel=.05)
    if veined:
        line = [(-half - .75, .4), (-half - .9, tall * .5), (-half - .6, tall)] + [(cos(t) * (half + .8), tall + sin(t) * (half + .8)) for t in np.linspace(pi * .9, pi * .2, 9)]
        for p, q in zip(line, line[1:]):
            tube(stones, put(V((p[0], p[1], -.8))), put(V((q[0], q[1], -.8))), .1, .1, GOLD_LIT, n=6, bevel=0, ao=0)
            lump(stones, put(V((q[0], q[1], -.82))), .16, GOLD_LIT, squash=1, n=7, bevel=0, ao=0)
for x, z, tall in ((13.6, 49., 4), (14.6, 41.4, 2)):
    for k in range(tall):
        stone(stones, (x, 2.3 + k * .74, z), (1.5 - .06 * k, .73, 1.4 - .05 * k), 14, rough=.05, chips=2, tint=random.choice(BRICK), bevel=.06)
    lump(stones, (x, 2.3 + tall * .74, z), .5, GOLD, squash=.8, n=9, bevel=.03, ao=.1)
arch_gate(CX + .4, COURT, 96.4, 2.7, 3.2, 0, DARK)
arch_gate(-42, ARCH, 145.4, 2.4, 3.8, 0, DARK)

def ruin(first, last, r, bays, top, low, broken_=.3):
    """Arches round the court, with the furnace's fire behind some of them. Their crowns have fallen here and there."""
    for i in range(bays + 1):
        a = radians(first + (last - first) * i / bays)
        p = V((CX + cos(a) * r, 0, CZ + sin(a) * r))
        whole_ = random.random() > broken_
        tall = top if whole_ else top - random.uniform(1.6, 3.4)
        for k in range(int((tall - low) / 1.1)):
            stone(stones, (p.x, low + k * 1.1 + .55, p.z), (1.5 if k else 1.9, 1.09, 1.5), -degrees(a), rough=.06, chips=2, tint=random.choice(DARK), bevel=.06, ao=.2)
        if random.random() < .5:
            on = lambda u, t: p + V((-cos(a), 0, -sin(a))) * .85 + V((-sin(a), 0, cos(a))) * clamp(u, -.6, .6) + V((0, low + (tall - low) * t, 0))
            vein(stones, on, .3, .95, 0., .09, 3)
        if i < bays and whole_ and random.random() > broken_:
            b = radians(first + (last - first) * (i + 1) / bays)
            q = V((CX + cos(b) * r, 0, CZ + sin(b) * r))
            half, mid, d = (q - p).length / 2 - .5, (p + q) / 2, (q - p).normalized()
            for t in np.linspace(.1, pi - .1, 9):
                c = mid + d * cos(t) * half + V((0, top - half * .8 + sin(t) * half * .8, 0))
                stone(stones, c, (.7, .8, 1.3), degrees(math.atan2(-d.z, d.x)), rough=.04, chips=1, tint=random.choice(DARK), roll=degrees(t) - 90, bevel=.05)
            stone(stones, (mid.x, top + .55, mid.z), ((q - p).length, .8, 1.4), degrees(math.atan2(-d.z, d.x)), rough=.06, chips=3, tint=random.choice(DARK), bevel=.06)
ruin(118, 176, RADIUS + 3.4, 5, COURT + 6.6, COURT - 6)
ruin(4, 62, RADIUS + 3.4, 5, COURT + 6.6, COURT - 6)
ruin(188, 262, RADIUS + 2.4, 8, COURT - 2.4, 2, 0.)
ruin(276, 352, RADIUS + 2.4, 8, COURT - 2.4, 4, 0.)
for a, r, s, lean, turn_ in ((205, 15.4, 2.2, 66, 20), (152, 15.2, 1.7, 58, -40), (24, 15.3, 1.9, 62, 30)):
    x, z = CX + cos(radians(a)) * r, CZ + sin(radians(a)) * r
    put = frame((x, COURT + s * .62, z), 90 - a, -90 + lean, turn_)
    gear(stones, 5, s, .4, GOLD * .9, put=lambda p: put(V(p)))
    solid(x, COURT - .3, z, s * 1.4, s * 1.2, s * 1.1, 90 - a)

# ---- the lower quay, the smithy, things left standing ------------------------------------------------------------------------------------

def crate(x, y, z, w, yaw=0., solid_=True):
    box(stones, (x, y + w * .42, z), (w, w * .84, w * .9), yaw, tint=random.choice(BEAM), bevel=.03)
    for e in (-.36, .36):
        box(stones, frame((x, y, z), yaw)(V((e * w, w * .42, 0))), (w * .1, w * .88, w * .94), yaw, tint=GOLD * .75, bevel=.01)
    if solid_:
        solid(x, y - .3, z, w, w * .84 + .3, w * .9, yaw)
def barrel(x, y, z, s=1.):
    for y0, y1, r0, r1 in ((0, .5, .36, .44), (.5, 1., .44, .36)):
        hull(stones, ring_points((x, y + y0 * s, z), (x, y + y1 * s, z), r0 * s, r1 * s, 11), random.choice(BEAM), bevel=0, ao=.15)
    for h in (.2, .8):
        tube(stones, (x, y + h * s - .04, z), (x, y + h * s + .04, z), .42 * s, .42 * s, IRON_, n=11, bevel=0)
    solid(x, y - .3, z, .8 * s, 1.3 * s, .8 * s)
def ingots(x, y, z, yaw=0., rows=3):
    """A handcart with gold bars."""
    put = frame((x, y, z), yaw)
    box(stones, put(V((0, .62, 0))), (1.3, .5, 2.), yaw, tint=BEAM[0], bevel=.03)
    for e in (-.74, .74):
        for s in (-.6, .6):
            tube(stones, put(V((e, .38, s))), put(V((e * 1.12, .38, s))), .38, .38, BEAM[1], n=12, bevel=.02)
    for k in range(rows):
        for i in range(4 - k):
            for j in range(3):
                box(stones, put(V((-.45 + (i + k / 2) * .3, .96 + k * .15, -.62 + j * .62))), (.26, .14, .54), yaw, tint=GOLD_LIT, bevel=.02, ao=0)
    solid(x, y - .3, z, 1.5, 1.6, 2.1, yaw)
def anvil(x, y, z, yaw=0.):
    put = frame((x, y, z), yaw)
    stone(stones, put(V((0, .3, 0))), (.9, .64, .7), yaw, rough=.03, chips=1, tint=BRICK[0], bevel=.04)
    box(stones, put(V((0, .72, 0))), (.4, .3, .34), yaw, tint=IRON_, bevel=.03)
    hull(stones, [put(V(p)) for p in ((-.5, .84, -.2), (-.5, .84, .2), (.45, .84, -.2), (.45, .84, .2), (-.5, 1.08, -.24), (-.5, 1.08, .24), (.45, 1.08, -.24), (.45, 1.08, .24), (.95, 1.06, 0))], IRON_ * 1.2, bevel=.02, ao=0)
    solid(x, y - .3, z, 1.2, 1.4, .9, yaw)
def awning(x, y, z, w, d, h, yaw, tints):
    put = frame((x, y, z), yaw)
    for sx in (-1, 1):
        for sz in (-1, 1):
            tube(stones, put(V((sx * w / 2, -.4, sz * d / 2))), put(V((sx * w / 2, h + (.5 if sz > 0 else 0), sz * d / 2))), .07, .06, BEAM[1], n=6, bevel=0)
    rows = [[put(V(((u - .5) * w * 1.08, h + .5 * v - .3 * sin(u * pi) * sin(v * pi) + .05, (v - .5) * d * 1.1))) for u in np.linspace(0, 1, 13)] for v in np.linspace(0, 1, 6)]
    stripe = lambda p: tints[int(((p - put(V((-w / 2, 0, 0)))).length) / .8) % len(tints)]
    sheet(plants, rows, stripe, lambda c: V((0, 1, 0)))
    sheet(plants, rows, lambda p: stripe(p) * .7, lambda c: V((0, -1, 0)))
def brazier(x, y, z, s=1., tint=None):
    stone(stones, (x, y + .4 * s, z), (.6 * s, .85 * s, .6 * s), rough=.03, chips=2, tint=tint or random.choice(BRICK), bevel=.04)
    hull(stones, ring_points((x, y + .82 * s, z), (x, y + 1.1 * s, z), .24 * s, .46 * s, 10), IRON_, bevel=.02)
    lump(lights, (x, y + 1.2 * s, z), .34 * s, FIRE, squash=.7, n=9, bevel=0, ao=0, jitter=0)
    hull(lights, [V((x + cos(a) * .2 * s, y + 1.24 * s, z + sin(a) * .2 * s)) for a in np.arange(0, 6.2, 1.2)] + [V((x + .05 * s, y + 1.86 * s, z))], FLAME, bevel=0, ao=0, jitter=0)
def pennant(x, y, z, tall=5., wide=1.3, yaw=0., cloth=LINEN, sign=None):
    """A long white banner with the violet tree on it."""
    right, away, at = V((cos(radians(yaw)), 0, -sin(radians(yaw)))), V((sin(radians(yaw)), 0, cos(radians(yaw)))), V((x, y, z))
    tube(stones, at - V((0, .4, 0)), at + V((0, tall + .3, 0)), .08, .06, BEAM[1], n=6, bevel=0)
    bar = at + V((0, tall, 0)) + right * wide * .56
    tube(stones, at + V((0, tall, 0)), bar + right * wide * .56, .05, .05, GOLD, n=6, bevel=0)
    phase = random.uniform(0, 6)
    rows = [[bar + right * (u - .5) * wide + V((0, -.06 - v * tall * .7, 0)) - away * (.05 + .12 * v * sin(phase + v * 4 + u * 2)) for u in np.linspace(0, 1, 5)] for v in np.linspace(0, 1, 8)]
    edge_ = lin("9a7ab8")
    dye = lambda p: edge_ if abs((p - bar).dot(right)) > wide * .45 else cloth
    sheet(plants, rows, dye, lambda c: -away)
    sheet(plants, rows, lambda p: dye(p) * .75, lambda c: away)
    emblem(plants, bar - V((0, tall * .33, 0)), right, wide * .36, tint=sign or lin("7a4fb0"), out=-away * .17)

for x, y, z in ((-3.8, TERRACE, -4.8), (5.2, TERRACE, 3.6), (-5.8, EXCHANGE, 33.6), (7.6, EXCHANGE, 34.8), (-9.4, EXCHANGE, 47.4), (8.8, EXCHANGE, 47.6), (-4.7, BATH, 95.2), (5.6, BATH, 97.2), (43, YARD, 86), (64.6, YARD, 97), (64.6, YARD, 86.2), (12.6, SMITHY, 86), (23.6, SMITHY, 79), (-20.6, QUAY, 9.2), (-14, QUAY, 16.2)):
    brazier(x, y, z, 1.1)
    solid(x, y - .3, z, .7, 1.6, .7)
for a in (200, 236, 304, 340, 40, 140, 76, 104):
    x, z = CX + cos(radians(a)) * 15.9, CZ + sin(radians(a)) * 15.9
    brazier(x, COURT, z, 1.15, random.choice(DARK))
for x, z, yaw in ((-6.2, 4.6, 0), (7.4, 20.4, 0), (-4.6, 32.2, 0), (4.2, 32.2, 0), (10.8, 48.4, 0), (-10.2, 50.4, 0), (45.8, 104.6, 0), (62.8, 103.6, 0), (68.4, 70, 0), (4.8, 107.2, 0), (-7.6, 102, 0), (24.8, 84.6, 0), (-22.2, 15.4, 0), (-34.4, 94.4, 0), (-42.2, 94, 0)):
    ox, oz = outward(x, z)
    if inside_at(x, z) > -.4:
        x, z = x + ox * (inside_at(x, z) + .6), z + oz * (inside_at(x, z) + .6)
    court_ = z > 90 and x < -20
    pennant(x, path_at(x - ox * .8, z - oz * .8) - .1, z, 5., 1.3, yaw, cloth=lin("c06a4c") if court_ else LINEN, sign=GOLD_LIT if court_ else None)

# On the terrace: what the river used to bring.
for x, z, w, yaw in ((-4.6, 2.6, 1.1, 12), (-5.2, 1.3, .8, 40), (4.6, -3.6, 1.2, -14), (5.2, -2.2, .8, 24)):
    crate(x, TERRACE, z, w, yaw)
ingots(9.4, .95, 17.4, 30)
barrel(2.4, 1.1, 19.4); barrel(1.7, 1.1, 18.6, .9)
ingots(-6.6, EXCHANGE, 36.4, -24); barrel(6.4, EXCHANGE, 34, 1.); crate(-8.8, EXCHANGE, 38.4, 1.1, 20)
# The quay and a barge that lies dry beside it.
for x, z, w, yaw in ((-21, 14, 1.2, 8), (-20.8, 12.6, .9, 30), (-14.2, 9.6, 1., -20)):
    crate(x, QUAY, z, w, yaw)
barrel(-14, QUAY, 14.4); barrel(-13.6, QUAY, 13.4, .9)
def barge(x, y, z, yaw, roll):
    put = frame((x, y, z), yaw, 3, roll)
    ribs = [(-7, .5, 1.1), (-6, 1.5, .5), (-3, 2.1, .1), (0, 2.2, 0), (3, 2.1, .1), (6, 1.5, .5), (7, .5, 1.1)]
    for (z0, w0, k0), (z1, w1, k1) in zip(ribs, ribs[1:]):
        for lo, hi, a, b in ((0, .75, .72, .9), (.75, 1.5, .9, 1.), (1.5, 2.2, 1., 1.04)):
            for e in (-1, 1):
                hull(stones, [put(V((e * w * t - e * inset_, k + h, zz))) for zz, w, k in ((z0, w0, k0), (z1, w1, k1)) for h, t in ((lo, a), (hi, b)) for inset_ in (0, .16)], random.choice(BEAM), bevel=0, ao=.2)
        hull(stones, [put(V((e * w * .7, k + h, zz))) for zz, w, k in ((z0, w0, k0), (z1, w1, k1)) for e in (-1, 1) for h in (0, .15)], BEAM[1], bevel=0)
        for e in (-1, 1):
            tube(stones, put(V((e * w0 * 1.04, k0 + 2.24, z0))), put(V((e * w1 * 1.04, k1 + 2.24, z1))), .11, .11, GOLD * .8, n=6, bevel=0)
    tube(stones, put(V((0, .2, 1.4))), put(V((0, 7.4, 1.4))), .17, .11, BEAM[2], n=8, bevel=0)
    tube(stones, put(V((-2.4, 6., 1.4))), put(V((2.4, 6.3, 1.4))), .08, .08, BEAM[2], n=6, bevel=0)
    rag = [[put(V(((u - .5) * 4.4, 6.05 + .12 * u - v * (2.6 + .5 * sin(u * 9)), 1.4 - .5 * sin(v * 2.4)))) for u in np.linspace(0, 1, 9)] for v in np.linspace(0, 1, 6)]
    for turn_ in (1, -1):
        sheet(plants, rag, lambda p: LINEN * (.92 if turn_ > 0 else .7), lambda c: V((0, 0, -turn_)))
    for k in range(5):
        box(stones, put(V((random.uniform(-.8, .8), .6, -3 + k * 1.1))), (1.2, .8, .9), yaw + random.uniform(-14, 14), tint=random.choice(BEAM), bevel=.03)
barge(-29.4, -12.6, 13, -12, -13)
def tilt_crane(x, y, z, yaw, reach=5., tall=5.4):
    """A dock crane with a pot on its hook."""
    put = frame((x, y, z), yaw)
    stone(stones, put(V((0, .4, 0))), (1.5, 1., 1.5), yaw, rough=.04, chips=1, tint=BRICK[0], bevel=.06)
    tube(stones, put(V((0, .8, 0))), put(V((0, tall, 0))), .3, .22, BEAM[1], n=8, bevel=.02)
    tube(stones, put(V((0, tall - .2, -1.4))), put(V((0, tall + 1.5, reach))), .22, .16, BEAM[0], n=7, bevel=.02)
    tube(stones, put(V((0, tall * .55, 0))), put(V((0, tall + .9, reach * .6))), .13, .13, BEAM[2], n=6, bevel=0)
    tip = put(V((0, tall + 1.4, reach - .1)))
    tube(stones, tip, tip - V((0, 3., 0)), .045, .045, IRON_, n=5, bevel=0)
    hull(stones, ring_points(tip - V((0, 3.9, 0)), tip - V((0, 3., 0)), .42, .6, 11), IRON_, bevel=.03)
    lump(lights, tip - V((0, 3., 0)), .5, FIRE, squash=.25, n=10, bevel=0, ao=0, jitter=0)
tilt_crane(-22.6, QUAY - .6, 19.4, -64)
tilt_crane(71, ground_at(71, 81) - .2, 81, -50, 4.6)
tilt_crane(-8.8, BATH - .4, 105.6, 40, 4.)
# The smithy.
awning(18.6, SMITHY, 88., 7., 3.2, 3.1, 0, (AWNING, LINEN))
anvil(17.4, SMITHY, 83.4, 12); anvil(20.6, SMITHY, 84.2, -30)
ingots(14.2, SMITHY, 78.6, 40); barrel(22.8, SMITHY, 84.4); barrel(23.4, SMITHY, 83.4, .9); crate(22.6, SMITHY, 80.2, 1., 14)
anvil(64, YARD, 90.2, 90); crate(43.4, YARD, 89.6, 1.1, 12); crate(43.2, YARD, 91, .8, 40); barrel(63.6, YARD, 100.4); ingots(44.2, YARD, 83.8 + 1.4, 30)
for x, z, w, yaw in ((-4.8, 97.4, 1., 16), (4.4, 104.4, 1.1, -12)):
    crate(x, BATH, z, w, yaw)

# ---- plants -------------------------------------------------------------------------------------------------------------------------------

def olive(x, z, tall, y=None):
    y, turn = ground_at(x, z) if y is None else y, random.uniform(0, 6.3)
    lean = V((cos(turn), 0, sin(turn))) * tall * .13
    line = [V((x, y - .3, z)), V((x, y + tall * .24, z)) + lean, V((x, y + tall * .5, z)) - lean * .3]
    for k, (p, q) in enumerate(zip(line, line[1:])):
        tube(stones, p, q, tall * (.065 - .015 * k), tall * (.05 - .015 * k), random.choice(BARK).lerp(lin("8a6a5e"), .4), n=7, bevel=0)
    tint = random.choice(LEAFS)
    for k in range(random.choice((4, 5, 6))):
        a = turn + k * 1.35
        r = tall * random.uniform(.17, .25)
        c = line[-1] + V((cos(a) * tall * .24, tall * random.uniform(.05, .27), sin(a) * tall * .22)) * (0.2 if k == 0 else 1)
        tube(stones, line[-1], c, tall * .025, tall * .015, BARK[0], n=5, bevel=0)
        lump(plants, c, r * 1.1, tint * random.uniform(.92, 1.12), squash=.66, n=11, bevel=0, ao=.42, jitter=.07)
def cypress(x, z, tall, y=None):
    y, tint = ground_at(x, z) if y is None else y, random.choice(CYPRESS)
    tube(stones, (x, y - .3, z), (x, y + tall * .16, z), tall * .03, tall * .026, BARK[0], n=6, bevel=0)
    for a, b, r0, r1 in ((.08, .4, .09, .115), (.36, .72, .115, .08), (.68, 1., .08, .008)):
        hull(plants, [V((x + cos(t) * tall * r * random.uniform(.9, 1.08), y + tall * h, z + sin(t) * tall * r * random.uniform(.9, 1.08))) for h, r in ((a, r0), (b, r1)) for t in np.arange(0, 6.2, .8)], tint * random.uniform(.94, 1.08), bevel=0, ao=.35, jitter=.05)
trees, tries = [], 0
while len(trees) < 150 and tries < 60000:
    tries += 1
    x, z = random.uniform(-60, 100), random.uniform(-14, 172)
    h, w, slim = ground_at(x, z), inside_at(x, z), random.random() < .34
    tall = random.uniform(4., 7.) if slim else random.uniform(2.2, 4.2)
    if h < -6 or w > -(.8 if slim else 1.4) or not free(x, z, 1) or basin_at(x, z) > -3.6 or off_track(x, z) < 6 or max(abs(ground_at(x + .8, z) - h), abs(ground_at(x, z + .8) - h)) > .8 or in_court(x, z):
        continue
    if any(math.hypot(x - p, z - q) < 2.2 for p, q in trees) or any(abs(x - p) < w_ / 2 + 1 and abs(z - q) < d / 2 + 1 for p, q, w_, d in homes) or hides(x, z, h + tall) or any(math.hypot(x - p, z - q) < 4.4 for p, q in ((78, 126), (78, 100), (75, 70), (23, 130), (23, 112), (-5, 130), (36.4, 114.6), (8.4, 114), (68, 112), (79.6, 62), (85, 78))):
        continue
    trees.append((x, z))
    (cypress if slim else olive)(x, z, tall)
flowers, tries = 0, 0
while flowers < 420 and tries < 60000:
    tries += 1
    x, z = random.uniform(-62, 76), random.uniform(-10, 150)
    w, h = inside_at(x, z), ground_at(x, z)
    if not (-2.6 < w < -.35 or w > 0 and w < .5 and random.random() < .25) or basin_at(x, z) > -2.6 or noise.noise(V((x * .16, 9, z * .16))) < .02 or max(abs(ground_at(x + .4, z) - h), abs(ground_at(x, z + .4) - h)) > .4:
        continue
    flowers += 1
    if random.random() < .5:
        tuft(plants, (x, h - .02, z), random.uniform(.24, .4), 7, tints=(DRY[1], DRY[2]))
    for _ in range(random.choice((1, 2, 3))):
        c = V((x + random.uniform(-.3, .3), h + random.uniform(.08, .26), z + random.uniform(-.3, .3)))
        flower(plants, c, random.uniform(.13, .22), up=V((random.uniform(-.4, .4), 1, random.uniform(-.7, .1))), tint=random.choice(PETALS), both=True)

# ---- what the network remembers ----------------------------------------------------------------------------------------------------------------

def pane(c, w, h, yaw, tilt):
    put, n = frame(c, yaw, tilt, random.uniform(-12, 12)), 7
    loop = [V((cos(t) * w * random.uniform(.8, 1.1), sin(t) * h * random.uniform(.8, 1.1), 0)) for t in np.linspace(.3, 2 * pi + .3, n + 1)[:-1]]
    pts = [put(p) for p in loop + [q * .9 for q in loop]]
    for i in range(n):
        j = (i + 1) % n
        for f in ([i, j, n + j, n + i], [n + i, n + j, j, i]):
            glows.add([pts[k] for k in f], [[0, 1, 2, 3]], [PALE])
    inner_ = lambda p: lin("6a4fb8").lerp(lin("b79cf0"), clamp((p.y - c[1] + h) / (2 * h)))
    for f in (list(range(n, 2 * n)), list(range(n, 2 * n))[::-1]):
        glows.add([pts[k] for k in f], [list(range(n))], [[inner_(pts[k]) * .8 for k in f]])
for x, y, z, w, h, yaw in ((-62, 24, 108, 2., 1.4, 24), (-16, 27, 126, 1.8, 1.3, -22), (-58, 30, 134, 2.4, 1.6, 18), (-24, 14, 72, 1.4, 1., -20), (-46, 18, 82, 1.5, 1.1, 26), (-28, 33, 150, 2.2, 1.5, -12), (-54, 38, 152, 2.6, 1.8, 12)):
    pane((x, y, z), w, h, yaw, random.uniform(-12, 12))

# ---- the country beyond ---------------------------------------------------------------------------------------------------------------------------

def lay_far():
    xs, zs = spread((-360, -110, 9), (-110, 125, 3.5), (125, 400, 9)), spread((NORTH - 1, 250, 3.5), (250, 340, 6), (340, 640, 11))
    x, z = np.meshgrid(xs, zs)
    y = far_height(x, z)
    rim = height(np.clip(x, -95, 109).ravel(), np.full(x.size, NORTH + 1.)).reshape(x.shape)
    seam = (x > -98) & (x < 112)
    blend = smooth(NORTH + 24, NORTH + 2, z) * seam
    y = np.where((z < NORTH + 3) & seam, np.minimum(y, rim - 1.2), y * (1 - blend) + np.maximum(rim - .4, y) * blend)
    points, faces, colors = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())], [], []
    n = len(xs)
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            for q in ([k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1], [k * n + i, (k + 1) * n + i + 1, k * n + i + 1]):
                a, b, c = (points[j] for j in q)
                normal, m = (b - a).cross(c - a).normalized(), (a + b + c) / 3
                rock_ = highland.CRAG[int(m.y / 5 + 3 * noise.noise(m * .02)) % 5].lerp(highland.DEEP, .15)
                top = SAND.lerp(lin("c08478"), clamp(.5 + noise.noise(m * .02)))
                lit = .74 + .34 * max(0, normal.dot(SUN)) + random.uniform(-.025, .025)
                faces.append(q)
                colors.append(aired(rock_.lerp(top, clamp((normal.y - .72) * 7)) * lit, m.x, m.z))
    far.add(points, faces, colors)
lay_far()

# The west bank, over the river: another half of the city that nobody can reach. Its two bridges stand raised.
for _ in range(90):
    x = random.uniform(-190, -104)
    z = random.uniform(-10, 170)
    y = -12 + (-104 - x) * .3 + 3 * noise.noise(V((x * .04, 0, z * .04)))
    if random.random() < .16:
        kiln(x, z, y, random.uniform(3.4, 5), random.uniform(10, 15), into=distant, plain=True, veins=1, mouth=False, box_=False)
    else:
        house(x, z, y, random.uniform(5, 9), random.uniform(4, 7), random.uniform(4, 8), 0, into=distant, plain=True)
bank = [[(x, -13 + max(0, -100 - x) * .3 + 1.6 * noise.noise(V((x * .05, 2, z * .05))), z) for x in np.linspace(-230, -96, 20)] for z in np.linspace(-90, 230, 36)]
sheet(far, bank, lambda p: aired(SAND.lerp(BRICK[1], clamp(.5 + noise.noise(V(p) * .05))), p.x, p.z), lambda c: V((0, 1, 0)))
sheet(far, [[(-96, h, z) for z in np.linspace(-90, 230, 36)] for h in (-15.5, -12.6)], lambda p: aired(BRICK[4], p.x, p.z), lambda c: V((1, 0, 0)))
for z in (30, 66):
    for x, lean in ((-96, 1), (-56, -1)):
        bastion(x, -16, z + 6, 6, 5, 16 if x < -90 else 13, teeth=True)
        a, b = V((x + lean * 2, -2, z)), V((x + lean * 9, 14, z))
        for e in (-2, 2):
            tube(distant, a + V((0, 0, e)), b + V((0, 0, e)), .5, .4, BEAM[1], n=6, bevel=0)
        hull(distant, [p + V((0, h, e)) for p in (a, b) for h in (0, .5) for e in (-2.4, 2.4)], BEAM[0], bevel=0)
viaduct((96, 168), (190, 214), 46, 6, 9)
viaduct((-60, 196), (-150, 236), 34, -10, 8)
viaduct((104, 96), (150, 60), 30, -6, 7)
for x, z, r, h in ((104, 176, 6, 20), (128, 190, 7, 24), (-10, 190, 6, 20), (24, 200, 7, 24), (68, 204, 8, 26), (110, 140, 6, 18), (124, 110, 6, 18)):
    kiln(x, z, float(far_height(np.array([x]), np.array([z]))[0]) - 1 if z > NORTH else 14, r, h, into=distant, plain=True, veins=2, mouth=False, box_=False)
bastion(46, 58, 196, 30, 16, 10, windows=7, vein=True)
bastion(62, 58, 200, 8, 8, 24, windows=1); roof(distant, (62, 82, 200), 9, 9, 5, .8, .1, .3, steps_=4, sides=2, snow=9, tints=REDTILE)

# The furnace that hangs upside down over the court.
FX, FY, FZ = -42., 66., 196.
def furnace():
    layers = [(38, 46), (40, 40), (36, 38), (37, 30), (30, 27), (31, 21), (23, 18), (24, 12), (16, 9), (17, 4), (11, 2), (10, 0)]
    for k, ((r0, h0), (r1, h1)) in enumerate(zip(layers, layers[1:])):
        hull(distant, [V((FX + cos(t) * r, FY + h, FZ + sin(t) * r)) for r, h in ((r0, h0), (r1, h1)) for t in np.linspace(0, 2 * pi, 25)[:-1]], (BRICK[k % 5] if k % 2 else lin("6b4350")), bevel=0, ao=.1)
    prof = lambda t: float(np.interp(FY + 46 * t, [FY + h for _, h in layers[::-1]], [r for r, _ in layers[::-1]]))
    on = lambda a, t: V((FX + cos(a) * (prof(t) + .5), FY + 46 * t, FZ + sin(a) * (prof(t) + .5)))
    for k in range(9):
        vein(distant, on, .05, random.uniform(.6, .98), pi + pi * (k + .5) / 9, .6, 4)
    for t in np.linspace(pi, 2 * pi, 15):
        for r, h in ((36.8, 34), (30.6, 24.), (23.6, 15)):
            box(distant, (FX + cos(t) * r, FY + h, FZ + sin(t) * r), (2.2, 3.4, 2.2), 90 - degrees(t), tint=lin("ffb864") if random.random() < .6 else lin("4b2f3f"), bevel=0, ao=0, jitter=0)
    mouth = [V((FX + cos(t) * 9.4, FY - .3, FZ + sin(t) * 9.4)) for t in np.linspace(0, 2 * pi, 21)[:-1]]
    slag.add(mouth, [list(range(20))], [V((0, .4, 0))], [(p.x, p.z) for p in mouth])
    fall = [[V((FX + e * (3.4 - 1.6 * t), FY - 70 * t, FZ - 1.)) for e in (-1, -.3, .3, 1)] for t in np.linspace(0, 1, 16)]
    molten(fall, 1.)
    for turn_ in (0, pi):
        coil = [V((FX + cos(turn_ + t * 7) * (3.5 + 15 * t), FY - 2 - 58 * t, FZ + sin(turn_ + t * 7) * (3.5 + 11 * t))) for t in np.linspace(0, 1, 60)]
        molten([[c + V((0, 1.1 * e, 0)) for e in (-1, 0, 1)] for c in coil], .8)
furnace()
for x, y, z, w, d, h in ((-86, 10, 186, 12, 10, 26), (-112, 4, 200, 14, 12, 34), (2, 30, 206, 10, 9, 18), (-70, 40, 236, 12, 10, 26)):
    settle(MASON=DARK)
    bastion(x, y, z, w, d, h, windows=3, vein=True)
masons(BRICK)

HORIZON, LOW_, MIDDLE_, ZENITH = lin("f9cdb0"), lin("eda9b2"), lin("b88cc6"), lin("6c63ae")
def heaven(p):
    e = clamp((p.y + 10) / 420)
    c = HORIZON.lerp(LOW_, clamp(e * 6)).lerp(MIDDLE_, clamp((e - .09) * 3.4)).lerp(ZENITH, clamp((e - .3) * 1.8))
    band_ = clamp(1.7 * noise.noise(V((p.x * .004, p.y * .024, p.z * .004))) - .05)
    return c.lerp(lin("fbd8c0"), band_ * clamp(1 - e * 1.9) * .75).lerp(lin("c98aa8"), clamp(1.5 * noise.noise(V((p.x * .005 + 9, p.y * .03, p.z * .005))) - .25) * .6)
dome = [[(sin(a) * cos(e) * 700, sin(e) * 700 - 30, 40 + cos(a) * cos(e) * 700) for a in np.linspace(-pi, pi, 61)] for e in np.radians([-6, 0, 2, 4, 6, 8, 11, 14, 18, 22, 27, 33, 41, 52, 66, 80, 89.9])]
sheet(sky, dome, heaven, lambda c: V((0, 60, 40)) - c)

flood = [[(x, -13.4, z) for x in np.linspace(-98, 110, 40)] for z in np.linspace(-90, 230, 60)]
def wet(p):
    return lin("7e7fae").lerp(lin("d99aa6"), clamp(.5 + .9 * noise.noise(V((p.x * .03, 4, p.z * .06)))))
points, faces, colors, uvs = [V(p) for r in flood for p in r], [], [], [(p[0], -p[2]) for r in flood for p in r]
for k in range(59):
    for i in range(39):
        f = [k * 40 + i, (k + 1) * 40 + i, (k + 1) * 40 + i + 1, k * 40 + i + 1]
        if min(ground_at(clamp(points[j].x, -95, 109), clamp(points[j].z, -39, NORTH)) for j in f) < -11.5 or points[f[0]].z > NORTH or points[f[0]].z < -38:
            faces.append(f); colors.append([wet(points[j]) for j in f])
river.add(points, faces, colors, uvs)
settle(MIST=lin("dcb2c6"))
for x, z, r in ((-52, -8, 8), (-40, 12, 7), (-46, 34, 7), (-56, 58, 8), (-70, 84, 9), (-80, 108, 10), (-84, 132, 10), (24, -22, 8), (56, -20, 9), (-10, -24, 8), (-24, 66, 5), (-28, 76, 5), (-20, 82, 5), (-56, 78, 7), (-66, 100, 6), (-68, 118, 7)):
    cloud(x, -12.8 + random.uniform(-.6, .6), z, r, 8, fine=False)
for _ in range(40):
    z = random.uniform(230, 520)
    x = random.uniform(-1, 1) * (90 + z * .6)
    if abs(x + 42) < 60 and z < 260:
        continue
    cloud(x, -6 + (z - 200) * .05 + random.uniform(-3, 4), z, 10 + (z - 150) * .06, 6, air=True)
for x, y, z, r in ((-170, 120, 480, 30), (120, 140, 500, 34), (240, 110, 460, 28), (-270, 150, 480, 30), (30, 170, 520, 26)):
    cloud(x, y, z, r, 7, air=True)

# ---- out --------------------------------------------------------------------------------------------------------------------------------------------

def tiles(module, size=44.):
    """The module cut into squares, so that the game only draws those in view."""
    parts, k = {}, 0
    for f in module.faces:
        n = len(f)
        cx = sum(module.verts[i].x for i in f) / n; cy = sum(module.verts[i].y for i in f) / n
        key = (round(-cx / size), round(-cy / size))
        if key not in parts:
            parts[key] = (Module(f"{module.name}_{len(parts)}", module.material), {})
        part, index = parts[key]
        ring = []
        for i in f:
            if i not in index:
                index[i] = len(part.verts); part.verts.append(module.verts[i])
            ring.append(index[i])
        part.faces.append(ring); part.colors += module.colors[k:k + n]; part.uvs += module.uvs[k:k + n]
        k += n
    return [p for p, _ in parts.values()]
def clear_away(module, x0, x1, z0, z1, above):
    """Takes out every whole piece whose middle is in here and higher than this. After all else is made, so that nothing else changes."""
    root = list(range(len(module.verts)))
    def top(i):
        while root[i] != i:
            root[i] = root[root[i]]; i = root[i]
        return i
    for f in module.faces:
        for i in f[1:]:
            root[top(i)] = top(f[0])
    pieces = {}
    for i, v in enumerate(module.verts):
        pieces.setdefault(top(i), []).append(v)
    gone = set()
    for k, vs in pieces.items():
        x, z, y = -sum(v.x for v in vs) / len(vs), -sum(v.y for v in vs) / len(vs), sum(v.z for v in vs) / len(vs)
        if x0 < x < x1 and z0 < z < z1 and y > above:
            gone.add(k)
    k, faces, colors, uvs = 0, [], [], []
    for f in module.faces:
        if top(f[0]) not in gone:
            faces.append(f); colors += module.colors[k:k + len(f)]; uvs += module.uvs[k:k + len(f)]
        k += len(f)
    module.faces, module.colors, module.uvs = faces, colors, uvs
    print("[land] cleared", len(gone), "pieces")
clear_away(stones, -20.4, -18.2, 43.9, 49.3, EXCHANGE + .06)            # the dock's parapet ran right across the hoist's mouth
def shore_walls():
    """A parapet where a station touches the bank: the ground goes on there, and one sees why one can't."""
    kept = random.getstate()                                           # nothing after it changes
    masons(BRICK)
    for (x, z), r in ISLANDS:
        ring = [(x + cos(a) * r, z + sin(a) * r) for a in np.arange(0, 4 * pi, .1)]
        line = []
        for k, p in enumerate(ring):
            bank = slag_at(*p) < .6 and slag_at(p[0] + (p[0] - x) / r * 1.4, p[1] + (p[1] - z) / r * 1.4) < SHORE
            if bank and k < len(ring) - 1:
                line.append(p)
                continue
            if len(line) > 5 and k > 62 and k - len(line) < 63:
                print("[land] a parapet at the station", (x, z), "from", tuple(round(float(q), 1) for q in line[0]), "to", tuple(round(float(q), 1) for q in line[-1]))
                masonry(line[:63], 1, gap=4.4, lamps=0)
            line = []
    random.setstate(kept)
shore_walls()
OUT = next((Path(a[4:]) for a in sys.argv if a.startswith("out=")), ROOT / "FBX")   # elsewhere: to compare before anything changes
OUT.mkdir(parents=True, exist_ok=True)
for old in OUT.glob("AF_*_*.fbx"):
    old.unlink()
modules = [*tiles(ground), *tiles(cliffs), *tiles(stones), *tiles(plants), lights, far, sky, clouds, glows, slag, river, rail, *pieces.values()]
print("[land]", len(modules), "modules, biggest", sorted(((m.tris(), m.name) for m in modules), reverse=True)[:6], "total", sum(m.tris() for m in modules), "homes", len(homes), "trees", len(trees), "bays", bays, "solids", len(PLACES["solids"]))
objects = export(OUT, modules)
(OUT / "places.json").write_text(json.dumps(PLACES, indent=1), encoding="utf-8")
objects["AF_Rail"].hide_render = objects["AF_Rail"].hide_viewport = True
bpy.ops.wm.save_as_mainfile(filepath=str((ROOT if OUT == ROOT / "FBX" else OUT) / "AshforgeLand.blend"))

def stand(name, at, yaw=0.):
    objects[name].location, objects[name].rotation_euler = (-at[0], -at[2], at[1]), (0, 0, -radians(yaw))
stand("AF_Arm", (CRANE[0], YARD, CRANE[1]), 40)
for n in ("AF_Ladle", "AF_Brim"):
    stand(n, (CRANE[0] + sin(radians(40)) * RING, YARD, CRANE[1] + cos(radians(40)) * RING), 40)
for m in PLACES["moulds"]:
    stand(f"AF_Mould{m['spokes']}", m["at"])
stand("AF_Gear", (31, 8.8 + 1.45, 100.4)); stand("AF_Hammer", (PRESSES[1], 8.9 + 4.8, 103)); stand("AF_Sled", PLACES["sled"][0], 0); stand("AF_Lever", PLACES["lever"])
stand("AF_Valve", PLACES["valves"][0]); stand("AF_Wheel", (PLACES["valves"][0][0], BANK + 1.2, PLACES["valves"][0][2])); stand("AF_Bars", (-42, ARCH, 145))

if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    only = [a[5:].split(",") for a in sys.argv if a.startswith("only=")]
    preview(out, list(mats.values())[:-1], material("none", "4a9aa4"), [])
    for n in ("sky", "light", "glow", "molten"):
        nt = mats[n].node_tree
        emit = nt.nodes.new("ShaderNodeEmission")
        if n == "molten":
            emit.inputs[0].default_value = (1., .24, .03, 1)
        else:
            nt.links.new(next(k for k in nt.nodes if k.type == "VERTEX_COLOR").outputs[0], emit.inputs[0])
        nt.links.new(emit.outputs[0], next(k for k in nt.nodes if k.type == "OUTPUT_MATERIAL").inputs[0])
    bpy.data.lights["Sun"].energy = 3.0
    scene, cam = bpy.context.scene, bpy.context.scene.camera
    cam.data.clip_end = 2000
    scene.render.resolution_x, scene.render.resolution_y = 960, 540
    for name, x, y, z, pitch, back in (("01-terrace", 0, 0, 2, 50, 18), ("02-first-view", 0, 3, 6, 6, 22), ("03-quay", -16, -3, 14, 50, 18), ("04-exchange", 0, 3, 42, 50, 20), ("05-lane", 17, 2, 46, 50, 18), ("06-slag-west", 33, 1.4, 45, 50, 21), ("07-slag-east", 53, 1.4, 48, 50, 21),
                                       ("08-ascent", 65, 5, 72, 50, 18), ("09-yard", 54, 9, 92, 50, 24), ("10-press", 27, 8.8, 102, 50, 19), ("11-bath", 0, 7.6, 100, 50, 18), ("12-smithy", 14, 7, 82, 50, 18), ("13-relief", -2, 4.6, 66, 50, 18), ("14-hoist", -30, 13, 66, 38, 26),
                                       ("15-court", -40, 22, 112, 45, 27), ("16-court-low", -40, 24, 108, 10, 32), ("17-whole", 6, 0, 70, 42, 170), ("18-city", 30, 8, 80, 18, 70)):
        if only and name[:2] not in only[0]:
            continue
        a = radians(pitch)
        cam.location = V((-x, -z, y)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(out / f"{name}.png")
        bpy.ops.render.render(write_still=True)
