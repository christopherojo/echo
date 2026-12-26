"""Saltcoast's whole land, from the downs to the way out behind the court, as one sculpted piece (docs/DECISIONS.md D51; notes N044, N047, N055).

Modelled toward docs/gemini-splashart/04-warfront-saltcoast.png: a green meadow over white cliffs and a bright sea, then the white town.
Blender 4.2, background:  blender -b --factory-startup --python-exit-code 1 -P build.py [-- fast]
The shape is in land.py; views.py looks at the result from the game's camera; WIRING.md says how the scene builders take it in.

Coordinates are Unity's own (x east, y up, z north, metres) and every module is placed at the origin. A, B and C are the south (to z 262),
the middle (to z 350) and the north, so that what is out of sight need not be drawn:
  SC2_Ground?  the ground, seen and walked on                      SC2_Rock?    chalk: beds in the cliffs, outcrops, boulders, stacks
  SC2_Stone?   dry walls, parapets, quays, steps                   SC2_Pave?    flat stone that casts no shadow: the old road, floors, tiles
  SC2_Town     houses on the cliffs and the bell tower             SC2_Camp     what the army left along the walk and round the crossing
  SC2_Plants?  grass, straw, flowers, thorn trees, cypresses       SC2_Sea      one sea for the whole stage, and foam
  SC2_Far      the coast beyond, for the views
  SC2_Rail     never shown: the edge of the walkable ground, straight up, as collision
"""
import sys
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent / "Market", ROOT.parent):
    sys.path.insert(0, str(folder))
from scenekit import *
from parts import *
import parts
import numpy as np
import land
from land import SEA, QUAY, TERRACE, COURT, LINES, walk, height, rough, in_rect, contour, spread, smooth, Survey, trail, curve, cap_at

FAST = "fast" in sys.argv
random.seed(2512)
bpy.ops.wm.read_factory_settings(use_empty=True)
painted, turf_, leafy, sea_mat, unseen = (material("SC2_" + n, h) for n, h in (("painted", "ffffff"), ("ground", "ffffff"), ("leafy", "ffffff"), ("sea", "ffffff"), ("unseen", "ff00ff")))

class Parted:
    """One kind of thing, cut into south, middle and north by where each piece stands."""
    CUTS = (262., 350.)
    def __init__(self, name, stuff):
        self.parts = [Module(f"SC2_{name}{k}", stuff) for k in "ABC"]
    def add(self, points, faces, colors, uvs=None):
        z = sum(p[2] for p in points) / len(points)
        self.parts[sum(z > c for c in self.CUTS)].add(points, faces, colors, uvs)
ground, rocks_, stones, paves, plants = Parted("Ground", turf_), Parted("Rock", painted), Parted("Stone", painted), Parted("Pave", painted), Parted("Plants", leafy)
camp, houses, sea, far, rail = Module("SC2_Camp", painted), Module("SC2_Town", painted), Module("SC2_Sea", sea_mat), Module("SC2_Far", turf_), Module("SC2_Rail", unseen)

# ---- the land measured once -------------------------------------------------------------------------------------------------------

near = Survey(-92., 76., 70., 500.)
INSIDE, PATH = walk(near.x, near.z)
GROUND = height(near.x.ravel(), near.z.ravel()).reshape(near.x.shape)
BANDS, PATCHES, FINE = rough(near.x, near.z, 14, 71, 2), rough(near.x, near.z, 5, 73), rough(near.x, near.z, 1.3, 77, 2)
ground_at = lambda x, z: near.at(GROUND, x, z)
inside_at = lambda x, z: near.at(INSIDE, x, z)
path_at = lambda x, z: near.at(PATH, x, z)
clamp = lambda v, a=0., b=1.: a if v < a else b if v > b else v
INLAND = land.in_polygon(near.x, near.z, land.SOUTH)
near_rect = lambda x, z, r, by: r[0] - by <= x <= r[1] + by and r[2] - by <= z <= r[3] + by
def low_enough(x, z, top, r=0.):
    """Whether something this tall stays under the camera's line to everybody behind it."""
    q = np.array([-r, 0, r])
    return top < float(cap_at(x + q, np.full(3, z)).min()) + .35

# The wheel track: where feet and carts have worn the grass away.
ROAD = [curve([(x, z, 0, w) for x, z, w in line]) for line in (
    [(-13, 80, 1.9), (-12, 92, 2.), (-5, 104, 1.9), (5, 114, 2.), (11, 125, 2.1), (8, 136, 2.1), (0, 145, 2.3), (-4, 153, 3.), (-3, 162, 2.2), (5, 171, 2.1), (14, 179, 2.2), (19, 188, 3.), (19, 199, 2.4), (14, 208, 2.6), (13, 216, 3.2), (13, 230, 3.2),
     (13, 245, 3.), (13, 258, 3.2), (13.2, 266, 4.2), (12, 274, 2.6), (10.8, 281, 2.5), (10, 289, 3.2)],
    [(12, 371, 2.6), (12, 374.6, 2.3), (9.4, 380, 2.2), (8.2, 386, 2.2), (11.3, 391.6, 2.8), (17.6, 394, 3.4), (25.2, 393, 2.4), (31, 390.6, 2.4), (36, 388.6, 3.4), (42, 388, 3.4)],
    [(58, 407, 3.), (57, 410, 3.2), (52.6, 412, 2.4), (47, 413.4, 2.6), (41, 414.2, 2.7), (35, 415, 2.6), (30, 416, 2.8), (24.5, 418, 3.4)],
    [(24.5, 441, 2.6), (24.5, 447, 2.2), (25.5, 456, 2.1), (29, 465, 2.1), (32, 475, 2.1), (33, 487, 2.1)])]
WORN = trail(near.x, near.z, ROAD)[0] + .7 * PATCHES + .35 * FINE
for z_ in (233.6, 238., 250., 254.2):                                  # the ranks run here, for ever, from side to side
    WORN = np.maximum(WORN, 1.5 - np.abs(near.z - z_) + .8 * PATCHES - 3. * smooth(8.5, 12, np.abs(near.x - 13)))
worn_at = lambda x, z: near.at(WORN, x, z)

# ---- paint ------------------------------------------------------------------------------------------------------------------------

CHALK = [lin(h) for h in ("ece0ce", "f5ecdd", "e0d2bd", "e8dbc7", "d5c4ac")]
OCHRE, WET, WEED = lin("dcbd92"), lin("7f7769"), lin("5f6b4a")
SAND, DAMP, TRAIL, TRODDEN, MUD = lin("ead8b6"), lin("a99a85"), lin("cda87c"), lin("dfc49a"), lin("a67f5c")
TURF = [lin(h) for h in ("86a848", "6f9640", "a6b858", "5f8640")]
HAY = lin("c9b866")
CHANNEL_WET, FLAGBED = land.CHANNEL + .08, lin("b3a48f")

def in_gully(x, z):
    """0 to 1: beside the channels, where the tide keeps everything dark."""
    d = min(max(abs(x - (r[0] + r[1]) / 2) - (r[1] - r[0]) / 2, abs(z - (r[2] + r[3]) / 2) - (r[3] - r[2]) / 2) for r in ((42, 50, 379, 397), (48, 66, 395, 403)))
    return clamp(1.2 - d)

def look(field, x, z):
    return near.at(field, clamp(x, -91.9, 75.7), clamp(z, 70.1, 499.7))

def rock_at(x, y, z, bit=0.):
    """The coast's chalk: pale beds that lie the same way in the ground and in every stone broken from it, dark below the tide."""
    band, patch = look(BANDS, x, z), look(PATCHES, x, z)
    layer = y / 1.5 + band * 1.6 + .2 * noise.noise(V((x * .4, y * 1.2, z * .4)))
    t = layer - math.floor(layer)
    c = CHALK[int(math.floor(layer)) % 5].lerp(CHALK[(int(math.floor(layer)) + 1) % 5], clamp((t - .7) / .3))
    c = c.lerp(OCHRE, clamp(patch * .9 - .2 + bit * .2, 0, .4))
    tide = -.35 + 1.35 * in_gully(x, z)
    return c.lerp(WET, clamp((tide - y) / .9, 0, .8)).lerp(WEED, clamp((tide - .7 - y) / .6, 0, .6))

def meadow(x, z, bit, patch):
    big = noise.noise(V((x * .035, 3, z * .035)))
    c = TURF[0].lerp(TURF[1], clamp(.45 + patch * .6 + big * .9)).lerp(TURF[2], clamp(bit * .6 - big * .8, 0, .8))
    return c.lerp(HAY, clamp(noise.noise(V((x * .09, 8, z * .09))) * 1.6 - .25, 0, .45))

def lay_ground():
    """Fine where people walk and where it folds, coarse in the distance: squares of half a metre to eight, sewn together."""
    U = .5
    x0, z0, n, m = -90., 44., 480, 1024                                # in half metres; both whole numbers of eights
    gx, gz = x0 + U * np.arange(n + 1), z0 + U * np.arange(m + 1)
    x, z = np.meshgrid(gx, gz)
    y, (inside, _) = height(x.ravel(), z.ravel()).reshape(x.shape), walk(x, z)
    dz, dx = np.gradient(y, U)
    steep = np.hypot(dx, dz)
    worn, _ = trail(x, z, ROAD)
    want = np.full(x.shape, 16)
    want[inside > -34] = 8
    want[inside > -16] = 4
    want[(steep > .8) & (inside > -26)] = 2
    want[inside > -5] = 2
    want[(inside > -2.8) & (inside < .5) | (steep > 1.) & (inside > -9)] = 1
    want[(np.abs(worn) < 1.) & (inside > 0)] = 1
    want[(steep > .8) & (inside > -75) & (z > 325)] = 2                  # the cliffs across the harbour
    if FAST:
        want = np.maximum(want, 2)
    leaves = []
    def cut(k, i, s):
        block = slice(k, k + s + 1), slice(i, i + s + 1)
        if y[block].max() < SEA - 1.2:
            return
        if s > want[block].min():
            h = s // 2
            for a, b in ((0, 0), (0, h), (h, 0), (h, h)):
                cut(k + a, i + b, h)
        else:
            leaves.append((k, i, s))
    for k in range(0, m, 16):
        for i in range(0, n, 16):
            cut(k, i, 16)
    used, small = np.zeros(x.shape, bool), np.full(x.shape, 99)
    for k, i, s in leaves:
        for a, b in ((k, i), (k + s, i), (k + s, i + s), (k, i + s)):
            used[a, b] = True
            small[a, b] = min(small[a, b], s)
    # Off the ways nothing stands in rows.
    loose, rng = np.where((inside < -.7) & (small < 99), .3 * U * small, 0), np.random.default_rng(51)
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    moved = loose > 0
    y[moved], inside[moved] = height(x[moved], z[moved]), walk(x[moved], z[moved])[0]

    def paint(q, up, tone):
        px, py, pz, w = x[q], y[q], z[q], inside[q]
        up = .5 * up + .5 / math.hypot(1, steep[q])                     # half the face's own slope, half the land's: no saw teeth where turf ends
        bit, patch = look(FINE, px, pz), look(PATCHES, px, pz)
        chalky = .6 if py < 2.4 or pz > 340 else .47                        # turf holds on to all but the steepest sides
        if pz < 306 and look(INLAND, px, pz) > 5:
            chalky = -1                                                     # and to all of them away from the sea
        bare = clamp((chalky + .07 - up) / .14) if w < .1 else 0.
        if bare >= 1:
            return rock_at(px, py, pz, bit) * tone
        if near_rect(px, pz, (land.OVERLOOK[0], land.OVERLOOK[1], land.OVERLOOK[2] + 1.9, land.OVERLOOK[3]), .05):
            return DIRT.lerp(FLAGBED, .45) * tone
        if py < CHANNEL_WET and (pz > 340 or py < -.6):
            ripple = sin((px * .5 + pz) * 4.4 + 2.2 * noise.noise(V((px * .3, 2, pz * .3))))           # the tide's ripples, and pools it left
            pool = clamp(2.4 * noise.noise(V((px * .22, 17, pz * .22))) - .5)
            return DAMP.lerp(SAND, clamp(.24 + .2 * ripple + .5 * patch, 0, .6)).lerp(WET, clamp((.1 - py) / 2.2, 0, .7)).lerp(lin("6fb0b0"), .55 * pool * (py > -.6)) * tone
        grass = meadow(px, pz, bit, patch)
        low = clamp((1.5 + patch * .5 - py) / .7) * clamp((pz - 372) / 6)      # sand by the cove
        sand = SAND.lerp(TRAIL, clamp(patch * 1.3 + .15, 0, .6))
        road = near.at(WORN, px, pz) if -92 < px < 75 and 70 < pz < 499 else -9
        track = TRAIL.lerp(TRODDEN, clamp(road / 2.4 + bit * .35)).lerp(MUD, clamp(1.3 * noise.noise(V((px * .13, 5, pz * .13))) + .5 * (218 < pz < 262) + bit * .3 - .1, 0, .75))
        c = grass.lerp(sand, low).lerp(track.lerp(sand, low), clamp((road + .25) / .8))
        if pz > 372:
            c = c.lerp(SALT, .4 * clamp(1 - abs(py - .62 - bit * .04) / .1) * (py < .73 and px > 33))
        return (c.lerp(rock_at(px, py, pz, bit), bare) if bare else c) * tone
    index, points, faces, colors = [{}, {}, {}], [[], [], []], [[], [], []], [[], [], []]
    for k, i, s in leaves:
        ring = [(a, i) for a in range(k, k + s) if used[a, i]] + [(k + s, b) for b in range(i, i + s) if used[k + s, b]] + [(a, i + s) for a in range(k + s, k, -1) if used[a, i + s]] + [(k, b) for b in range(i + s, i, -1) if used[k, b]]
        if len(ring) == 4:
            flat = abs(y[ring[0]] - y[ring[2]]) <= abs(y[ring[1]] - y[ring[3]])
            tris = [[ring[t] for t in tri] for tri in (((0, 1, 2), (0, 2, 3)) if flat else ((0, 1, 3), (1, 2, 3)))]
        else:
            c = (k + s // 2, i + s // 2)
            tris = [[ring[j - 1], ring[j], c] for j in range(len(ring))]
        part = sum(gz[k] + U * s * .5 > c for c in Parted.CUTS)
        at = index[part]
        for q in tris:
            a, b, c = (V((x[p], y[p], z[p])) for p in q)
            normal = (b - a).cross(c - a)
            if normal.length < 1e-9:
                continue
            normal = (normal if normal.y > 0 else -normal).normalized()
            tone = .82 + .18 * max(0, normal.dot(SUN)) + random.uniform(-.02, .02) * (1 if normal.y > .74 else 2.4)
            for p in q:
                if p not in at:
                    at[p] = len(points[part])
                    points[part].append(V((x[p], y[p], z[p])))
            faces[part].append([at[p] for p in q])
            colors[part].append([paint(p, normal.y, tone) for p in q])
    for k in range(3):
        ground.parts[k].add(points[k], faces[k], colors[k])
lay_ground()
print("ground", [m.tris() for m in ground.parts], flush=True)

# ---- the edge people can't cross -----------------------------------------------------------------------------------------------------

gx, gz = np.arange(-24, 72, .25), np.arange(78, 491, .25)
FLAT = [land.STREET, land.STEPS, land.LOCK, land.YARD, land.SEA_COURT, land.COURT_STEPS]     # their builders have rails, gates and doors of their own
EDGE = contour(walk(*np.meshgrid(gx, gz))[0] + .06, gx, gz)
def outward(x, z):
    d = .25
    a, b = inside_at(x + d, z) - inside_at(x - d, z), inside_at(x, z + d) - inside_at(x, z - d)
    size = math.hypot(a, b) or 1
    return -a / size, -b / size
def over_sea(x, z):
    """Whether one step past the edge is a fall into the sea, and no ledge to be stranded on."""
    ox, oz = outward(x, z)
    return all(ground_at(x + ox * r, z + oz * r) < SEA + .35 for r in (2.6, 3.4)) and ground_at(x + ox * 1.6, z + oz * 1.6) < path_at(x, z) - 1.2
def fence(a, b, foot, head):
    points = [V((p[0], h, p[1])) for p in (a, b) for h in (foot, head)]
    rail.add(points, [[0, 1, 3, 2]], [WHITE])                           # two sheets: Blender drops a second face on the same corners
    rail.add(points, [[2, 3, 1, 0]], [WHITE])
START = contour(walk(*np.meshgrid(gx, np.arange(60, 78.01, .25)))[0] + .06, gx, np.arange(60, 78.01, .25))      # round behind the start, where one walked out
RAILED = [e for e in EDGE + START if not any(near_rect((e[0][0] + e[1][0]) * .5, (e[0][1] + e[1][1]) * .5, r, .3) for r in FLAT)]
MIDDLES = np.array([((a[0] + b[0]) * .5, (a[1] + b[1]) * .5) for a, b in RAILED])
SEAWARD = np.array([over_sea(x, z) for x, z in MIDDLES])
FALLS = np.array([SEAWARD[np.hypot(*(MIDDLES - m).T) < 1.2].all() for m in MIDDLES])      # and so for a step to both sides
OPEN_SEA = [tuple(m) for m, falls in zip(MIDDLES, FALLS) if falls]
ends = {}
for (a, b), falls in zip(RAILED, FALLS):
    low = min(path_at(*a), path_at(*b))
    fence(a, b, low - 1.4, low + (.92 if falls else 4.2))               # a waist-high edge over the sea: a jump goes over it, a step doesn't (PT-25)
    for p in (a, b):
        ends.setdefault((round(p[0], 2), round(p[1], 2)), []).append(falls)
WINGS = 0
for (x, z), kinds in ends.items():
    if len(set(kinds)) == 2:                                            # where the low edge ends: along the ledge outside of it one got away into the country
        ox, oz = outward(x, z)
        fence((x, z), (x + ox * 3.4, z + oz * 3.4), path_at(x, z) - 6, path_at(x, z) + 4.2)
        WINGS += 1
print("edge pieces", len(RAILED), "over the sea", int(FALLS.sum()), "of", int(SEAWARD.sum()), "wings", WINGS, flush=True)

# ---- chalk ----------------------------------------------------------------------------------------------------------------------------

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
                if up > .7 and p.y > 1.8:
                    tint = tint.lerp(meadow(p.x, p.z, 0, 0), clamp(look(PATCHES, p.x, p.z) * 2 + .55, 0, .95))
                row.append(V((tint.x * shade.x, tint.y * shade.y, tint.z * shade.z)))
            out.append(row)
        rocks_.add(points, faces, out)
bedrock, PLAIN = Bedrock(), V((1, 1, 1))

def rock(at, size, yaw=0., pitch=0., roll=0., n=15, flat=.74, **kw):
    """A piece of chalk: neither box nor ball, its top and bottom split along the bed."""
    put, points = frame(at, yaw, pitch, roll), []
    for k in range(n):
        d = V([random.gauss(0, 1) for _ in range(3)]).normalized()
        p = V([math.copysign(abs(c) ** .52, c) for c in d]) * random.uniform(.84, 1.06)
        if abs(p.y) > flat:
            p.y = math.copysign(flat + random.uniform(0, .06), p.y)
        points.append(put(V((p.x * size[0] / 2, p.y / flat * size[1] / 2, p.z * size[2] / 2))))
    hull(bedrock, points, PLAIN, **{**dict(bevel=.07, ao=.22, jitter=.04, edge=.1), **kw})

def buttress(x, z, nx, nz, w, deep, foot, top):
    """An upright pillar of the cliff's face: broad below, broken off flat above, split now and then by a bed."""
    y, yaw = foot, degrees(math.atan2(nx, nz)) + random.uniform(-14, 14)
    while y < top - .3:
        h = min(random.uniform(1.6, 3.6), top - y)
        h = top - y if top - y - h < .8 else h
        t = (y - foot) / max(.1, top - foot)
        wide, thick = w * (1.12 - .3 * t) * random.uniform(.88, 1.08), deep * (1.15 - .35 * t)
        put, points, sides = frame((x + random.uniform(-.12, .12), y, z + random.uniform(-.12, .12)), yaw + random.uniform(-5, 5)), [], 7
        spin = random.uniform(0, 1)
        for level, s in ((-.12, 1.04), (h + .06, random.uniform(.86, .97))):
            for k in range(sides):
                a = spin + 2 * pi * k / sides
                c, s_ = cos(a), sin(a)
                points.append(put((math.copysign(abs(c) ** .7, c) * wide / 2 * s * random.uniform(.9, 1.05), level + random.uniform(-.1, .1), math.copysign(abs(s_) ** .7, s_) * thick / 2 * s * random.uniform(.9, 1.05))))
        hull(bedrock, points, PLAIN, bevel=.09 if inside_at(clamp(x, -91.9, 75.7), z) > -7 else 0, ao=.16, jitter=.035, edge=.09)
        y += h

def cliffs():
    """Pillars side by side wherever the ground breaks off to the sea, and shorter ones where the hills show their bones."""
    g = GROUND[::2, ::2]
    xs, zs = near.x[0, ::2], near.z[::2, 0]
    count = 0
    for level, wide in ((SEA + .1, (2.2, 4.6)), (3.2, (1.6, 3.4)), (6.6, (1.6, 3.2)), (10., (1.4, 3.))):
        placed = []
        pieces = contour(g - level, xs, zs)
        random.shuffle(pieces)
        for a, b in pieces:
            x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
            if z < 84 or z > 492 or not -90 < x < 74:
                continue
            sx, sz = ground_at(x + .75, z) - ground_at(x - .75, z), ground_at(x, z + .75) - ground_at(x, z - .75)
            steep = math.hypot(sx, sz) / 1.5
            if steep < .95:
                continue
            nx, nz = -sx / steep / 1.5, -sz / steep / 1.5
            if nz > .55:
                continue                                                # turned away from the camera, always
            w = random.uniform(*wide)
            if any((x - p) ** 2 + (z - q) ** 2 < ((w + r) * .4) ** 2 for p, q, r in placed):
                continue
            if any(near_rect(x, z, r, by) for r, by in ((land.HARBOUR, 0), (land.LOCK, 1.4), (land.YARD, .7), (land.STREET, 1.), ((41.5, 50.5, 378, 398), 0), ((47, 67, 394.6, 403.4), 0), ((-15, 4, 326, 343), 0), ((9, 40, 438, 446), 0))):
                continue
            deep = random.uniform(1.2, 2.2)
            foot = min(ground_at(x + nx * 1.6, z + nz * 1.6), level) - .7
            back = [ground_at(x - nx * r, z - nz * r) for r in (.6, 1.4, 2.4)]
            top = min(max(back), level + random.uniform(2.2, 4.4)) - random.uniform(-.25, .5)
            if top - foot < 1.2:
                continue
            into = deep * .3
            cx, cz = x - nx * into, z - nz * into
            if any(inside_at(cx + sx_ * w * .6 + nx * f, cz + sz_ * w * .6 + nz * f) > -.35 for sx_, sz_ in ((-nz, nx), (0, 0), (nz, -nx)) for f in (-deep * .6, 0, deep * .6)):
                into = -deep * .15
                cx, cz = x - nx * into, z - nz * into
                if any(inside_at(cx + sx_ * w * .55 + nx * f, cz + sz_ * w * .55 + nz * f) > -.2 for sx_, sz_ in ((-nz, nx), (0, 0), (nz, -nx)) for f in (-deep * .55, 0, deep * .55)):
                    continue
            cap = float(cap_at(np.array([cx - w / 2, cx, cx + w / 2]), np.full(3, cz - .5)).min()) + .3
            top = min(top, cap)
            if top - foot < 1.:
                continue
            placed.append((x, z, w))
            buttress(cx, cz, nx, nz, w, deep, foot, top)
            count += 1
    return count
print("pillars", cliffs(), flush=True)

def boulder(x, z, r, tall):
    rock((x, ground_at(x, z) + r * tall * .35, z), (r * 2, r * 2 * tall, r * random.uniform(1.4, 2)), random.uniform(0, 180), random.uniform(-12, 12), random.uniform(-12, 12), n=12, bevel=.05)

placed, tries = 0, 0
while placed < 260 and tries < 60000:                                   # at the foot of the cliffs
    tries += 1
    x, z = random.uniform(-32, 73), random.uniform(90, 470)
    h = ground_at(x, z)
    if not SEA - .9 < h < .6 or inside_at(x, z) > -1.1 or 222 < z < 300 and h > -.6 or any(near_rect(x, z, r, by) for r, by in ((land.YARD, 2), (land.LOCK, 1), (land.HARBOUR, .5), ((43, 49, 379, 397), 0), ((48, 66, 396, 402), 0))):
        continue
    r = random.uniform(.35, 1.) if random.random() < .8 else random.uniform(1.1, 1.9)
    if low_enough(x, z, h + r, r):
        boulder(x, z, r, random.uniform(.6, .95))
        placed += 1

OUTCROPS = 0
tries = 0
while OUTCROPS < 34 and tries < 40000:                                  # chalk breaking through the turf, two or three stones together
    tries += 1
    x, z = random.uniform(-16, 60), random.uniform(84, 306)
    h, w = ground_at(x, z), inside_at(x, z)
    if w > -1.6 or h < .5 or noise.noise(V((x * .07, 12, z * .07))) < .05:
        continue
    r = random.uniform(.5, 1.5) * (1 + .5 * (w < -10))
    if not low_enough(x, z, h + r, r):
        continue
    for _ in range(random.choice((1, 2, 3, 4))):
        a, q = random.uniform(0, 6.3), random.uniform(0, 1.4) * r
        px, pz, s = x + cos(a) * q, z + sin(a) * q * .7, r * random.uniform(.5, 1.05)
        if inside_at(px, pz) < -s * .9:
            rock((px, ground_at(px, pz) + s * .36, pz), (s * 2, s * random.uniform(1.1, 1.5), s * random.uniform(1.1, 1.6)), random.uniform(-25, 25), random.uniform(-8, 4), random.uniform(-6, 6), n=14, bevel=.06)
    OUTCROPS += 1

def stack(x, z, r, tall):
    """A pillar the sea has left standing: upright beds round a tall one, green on top."""
    buttress(x, z, 0, -1, r * 1.9, r * 1.7, SEA - 1.8, SEA + tall)
    turn, n = random.uniform(0, 6.3), 3 + int(r)
    for k in range(n):
        a, s = turn + 2 * pi * k / n + random.uniform(-.3, .3), random.uniform(.8, 1.15)
        buttress(x + cos(a) * r * .82, z + sin(a) * r * .74, cos(a), sin(a), r * s, r * s * .9, SEA - 1.8, SEA + tall * random.uniform(.18, .78))
for x, z, r, tall in ((-30, 132, 2.2, 7.5), (-34, 138, 1.4, 4.), (-27, 168, 2.8, 9.), (-33, 174, 1.6, 4.6), (-25, 200, 1.8, 5.), (-31, 222, 2.6, 6.4), (-36, 230, 1.5, 3.4), (-24, 262, 2.4, 6.6), (-17, 274, 1.5, 3.8), (-15, 291, 2.1, 5.4), (-22, 300, 1.4, 3.), (-40, 200, 2.4, 7.),
                      (24, 406.4, 1.2, 2.), (33.4, 403.4, 1., 1.7), (76.5, 398, 2.6, 7.5), (80, 404, 1.6, 4.4), (74, 380, 1.9, 5), (45.6, 402.8, 1.2, 1.9), (31, 370, 1.5, 1.9), (42.5, 374.5, 1.9, 2.4), (54, 369, 1.3, 1.6), (66, 370.5, 2.2, 3.4)):
    stack(x, z, r, tall)
print("rock", [m.tris() for m in rocks_.parts], flush=True)

# ---- the old road: courses of flagstones, whole in places, gone in others --------------------------------------------------------------

def cut_up(poly, across, size, askew=10):
    """Like scenekit's paving, but gives the stones back."""
    if area(poly) < random.uniform(*size):
        return [poly]
    turn = radians(random.uniform(-askew, askew)) + across
    n = (cos(turn), sin(turn))
    reach = [p[0] * n[0] + p[1] * n[1] for p in poly]
    d, out = min(reach) + (max(reach) - min(reach)) * random.uniform(.38, .62), []
    for half in (clip(poly, n, d), clip(poly, (-n[0], -n[1]), -d)):
        if len(half) >= 3 and area(half) > .03:
            along = [p[0] * cos(across) + p[1] * sin(across) for p in half]
            other = [-p[0] * sin(across) + p[1] * cos(across) for p in half]
            out += cut_up(half, across if max(along) - min(along) > (max(other) - min(other)) * 1.1 else across + pi / 2, size, askew)
    return out

ROADSTONE = [lin(h) for h in ("c9b99f", "bbaa92", "d2c3aa", "ae9d88", "c1b097")]
def flagged(poly, along, keep, tints=ROADSTONE, size=(.4, 1.3), skip=(land.STREET, land.STEPS, land.LOCK, land.YARD, land.OVERLOOK, land.SEA_COURT, land.WEST_CHANNEL, land.EAST_CHANNEL)):
    if area(poly) < 0:
        poly = poly[::-1]
    for piece in cut_up(poly, along, size):
        cx, cz = sum(p[0] for p in piece) / len(piece), sum(p[1] for p in piece) / len(piece)
        whole = noise.noise(V((cx * .2, 7, cz * .2))) + .35 * noise.noise(V((cx * 1.1, 3, cz * 1.1))) + random.uniform(-.2, .2)
        if whole < keep or inside_at(cx, cz) < .12 or any(near_rect(cx, cz, r, .2) for r in skip):
            continue
        loop = inset(piece, random.uniform(.025, .05))
        if len(loop) < 3 or area(loop) < .05:
            continue
        up = random.uniform(.012, .035)
        hull(paves, [V((p, ground_at(p, q) + h, q)) for p, q in loop for h in (up, -.12)], random.choice(tints), bevel=0, ao=.08, jitter=.06, moss=.16)

def beside(p, q, r, side):
    dx, dz = q[0] - p[0], q[1] - p[1]
    size = math.hypot(dx, dz) or 1
    return p[0] - dz / size * r * side, p[1] + dx / size * r * side
for line, keep in zip(ROAD, (.12, .02, .02, .1)):
    k = 1
    while k < len(line) - 4:
        a, b = line[k], line[k + 3]
        before, after = line[k + 1], line[min(k + 4, len(line) - 1)]
        wa, wb = min(a[3], 3.), min(b[3], 3.)
        flagged([beside(a, before, wa, 1), beside(b, after, wb, 1), beside(b, after, wb, -1), beside(a, before, wa, -1)], math.atan2(b[1] - a[1], b[0] - a[0]), keep - (.1 if 206 < a[1] < 290 else 0))
        k += 3
flagged([(51.5, 379.5), (65.5, 379.5), (65.5, 393), (51.5, 393)], .4, .12)
flagged([(53, 405), (64, 405), (64, 415), (53, 415)], .3, .12)
flagged([(18, 409.4), (31, 409.4), (31, 420.5), (18, 420.5)], 0, -.05)
flagged([(6, 261), (20.4, 261), (20.4, 271), (6, 271)], .05, .12)

# ---- along the edge: what stops you is there to be seen ------------------------------------------------------------------------------------

def strung(pieces):
    """The contour's short pieces in their order, as lines."""
    left, lines, ends = dict(enumerate(pieces)), [], {}
    key = lambda p: (round(p[0], 3), round(p[1], 3))
    for i, (a, b) in left.items():
        for p in (a, b):
            ends.setdefault(key(p), []).append(i)
    while left:
        _, (a, b) = left.popitem()
        line = [a, b]
        for _ in (0, 1):
            while True:
                following = [j for j in ends.get(key(line[-1]), []) if j in left]
                if not following:
                    break
                p, q = left.pop(following[0])
                line.append(q if key(p) == key(line[-1]) else p)
            line.reverse()
        lines.append(line)
    return lines
def stepped(line, step):
    """Points along a line, this far apart."""
    out, carry = [], 0.
    for a, b in zip(line, line[1:]):
        d = math.hypot(b[0] - a[0], b[1] - a[1])
        while carry < d:
            t = carry / d
            out.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
            carry += step
        carry -= d
    return out
BORDER = [l for l in strung(EDGE) if len(l) > 12]

DRY = [lin(h) for h in ("d9cdb9", "cbbfab", "e4d9c6", "bfb3a1", "d2c5b0")]
def dry_wall(points, tall, deep=.55, course=.27, out=.34, tints=DRY):
    """A field wall that follows the land, one course on another, its top slumped here and there."""
    for level in range(5):
        for k in range(level % 2, len(points) - 1, 2):
            (ax, az), (bx, bz) = points[k], points[min(k + 2, len(points) - 1)]
            x, z, long = (ax + bx) / 2, (az + bz) / 2, math.hypot(bx - ax, bz - az)
            if long < .2:
                continue
            ox, oz = outward(x, z)
            x, z = x + ox * out, z + oz * out
            top = tall * (1 + .55 * noise.noise(V((x * .14, 7, z * .14))) + .25 * noise.noise(V((x * .6, 5, z * .6))))
            if (level + .55) * course > top:
                continue
            stone(stones, (x, min(path_at(ax, az), ground_at(x, z)) + course * (level + .42), z), (long * 1.02, course * random.uniform(.92, 1.08), deep * random.uniform(.86, 1.1) * (1 - .06 * level)), degrees(math.atan2(bx - ax, bz - az)) + 90 + random.uniform(-3, 3),
                  rough=.045, chips=random.choice((1, 1, 2, 3)), tint=random.choice(tints), moss=.3 if level == 0 else .12, bevel=.035)

random.seed(77)
def runs(may, least):
    """The stretches of the border where this holds."""
    for line in BORDER:
        run = []
        for p in stepped(line, .42) + [None]:
            if p is not None and may(*p):
                run.append(p)
            else:
                if len(run) > least:
                    yield run
                run = []
# The seaward side of the walk, but for the brow, where the cliff itself is the edge.
for run in runs(lambda x, z: 86 < z < 226 and outward(x, z)[0] < -.25 and not over_sea(x, z) and noise.noise(V((x * .05, 21, z * .05))) > -.32, 5):
    dry_wall(run, .74)

taken = []
for a, b in sorted(EDGE, key=lambda e: (round(e[0][0] * .3), e[0][1])):
    x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
    if z < 372 and not over_sea(x, z) or any(near_rect(x, z, r, .6) for r in FLAT + [land.WEST_CHANNEL, land.EAST_CHANNEL, land.OVERLOOK]):
        continue
    ox, oz = outward(x, z)
    drop = ground_at(x + ox * .3, z + oz * .3) - ground_at(x + ox * 2.6, z + oz * 2.6)
    size = random.uniform(.55, 1.0) if drop > .5 else random.uniform(.3, .55)
    if any(math.hypot(x - p, z - q) < size * .5 + r * .5 for p, q, r in taken) or drop <= .5 and random.random() > .22:
        continue
    built = noise.noise(V((x * .16, 5, z * .16))) > -.05
    size *= 1 if built else random.uniform(1.1, 2.2)
    taken.append((x, z, size))
    if drop > .5 and random.random() < (.06 if built else .3):
        continue                                                        # fallen out
    by = .26 if built else .2 + size * .2
    px, pz, tall = x + ox * by, z + oz * by, random.uniform(.42, .68) if drop > .5 else size * .6
    y, yaw = path_at(x, z) if drop > .5 else ground_at(px, pz), degrees(math.atan2(ox, oz)) + random.uniform(-9, 9)
    if built:
        stone(stones, (px, y + tall * .3, pz), (size, tall, random.uniform(.4, .55)), yaw, rough=.07, chips=random.choice((1, 2, 3)), tint=random.choice(CREAM + DRY), moss=.2, bevel=.04, pitch=random.uniform(-4, 4), roll=random.uniform(-4, 4))
    else:
        rock((px, y + tall * .1, pz), (size, tall * random.uniform(1.1, 1.7), size * random.uniform(.5, .8)), yaw, n=11, bevel=.035)

# ---- what the army left ---------------------------------------------------------------------------------------------------------------------

random.seed(78)
GOLD_CLOTH, TIDE_CLOTH, CANVAS, STEEL = lin("e2a733"), lin("3f68b4"), [lin("e8dcc4"), lin("d9caae"), lin("f0e6d2")], lin("8f97a6")
def plank(a, b, wide, deep, tint=None):
    a, b = V(a), V(b)
    d = (b - a).normalized()
    side = d.cross(V((0, 1, 0))).normalized() if abs(d.y) < .95 else V((1, 0, 0))
    over = d.cross(side).normalized()
    hull(camp, [p + side * (s * deep / 2) + over * (t * wide / 2) + V([random.uniform(-.015, .015) for _ in range(3)]) for p in (a, b) for s in (-1, 1) for t in (-1, 1)], tint or random.choice(TIMBER), bevel=.012, ao=.08, jitter=.08)

def stake(x, z, d, long, r=.075):
    a, d = V((x, ground_at(x, z) - .25, z)), V(d).normalized()
    tube(camp, a, a + d * (long - .35), r, r * .9, random.choice(TIMBER), n=7, bevel=.008, ao=.12, jitter=.08)
    tube(camp, a + d * (long - .36), a + d * long, r * .92, .012, TIMBER[2] * 1.25, n=7, bevel=0, ao=0)

def breastwork(run):
    """Earth held by planks and posts, with sharpened stakes leaning out over it, as in docs/gameplay/40-war-front.png."""
    points = run[::4]
    for (ax, az), (bx, bz) in zip(points, points[1:]):
        ox, oz = outward((ax + bx) / 2, (az + bz) / 2)
        if noise.noise(V((ax * .11, 33, az * .11))) < -.28:
            continue                                                    # broken down here
        p, q = V((ax + ox * .22, 0, az + oz * .22)), V((bx + ox * .22, 0, bz + oz * .22))
        y0, y1 = path_at(ax, az), path_at(bx, bz)
        for k in range(2):
            up = .16 + .27 * k
            plank(p + V((0, y0 + up + random.uniform(-.03, .03), 0)), q + V((0, y1 + up + random.uniform(-.03, .03), 0)), .25, .07)
        plank(p + V((-ox * .1, y0 - .3, -oz * .1)), p + V((-ox * .06, y0 + random.uniform(.7, 1.), -oz * .06)), .17, .14)
        for _ in range(random.choice((1, 2, 2, 3))):
            c = p.lerp(q, random.random()) + V((ox, 0, oz)) * random.uniform(.6, 1.1)
            stake(c.x, c.z, (-ox * .15 + random.uniform(-.2, .2), 1, -oz * .15 + random.uniform(-.2, .2)), random.uniform(1.1, 1.9))
for run in runs(lambda x, z: 229 < z < 256.6 or 262 < z < 272 and x > 13, 14):
    breastwork(run)

def spear(x, z, lean, long=2.6, broken=False):
    y, d = ground_at(x, z), V((lean[0], 1, lean[1])).normalized()
    a = V((x, y - .15, z))
    tube(camp, a, a + d * long, .036, .03, random.choice(TIMBER), n=6, bevel=0, ao=.1)
    if not broken:
        tube(camp, a + d * long, a + d * (long + .13), .032, .085, STEEL, n=6, bevel=0, ao=0); tube(camp, a + d * (long + .13), a + d * (long + .48), .085, .008, STEEL * 1.15, n=6, bevel=0, ao=0)

def shield(x, z, tint, yaw, pitch=-62.):
    """A tall soldier's shield, dropped."""
    put = frame((x, ground_at(x, z) + .1, z), yaw, pitch)
    rim = [(-.36, 0), (-.4, .5), (-.36, 1.02), (0, 1.16), (.36, 1.02), (.4, .5), (.36, 0), (0, -.12)]
    hull(camp, [put((p, q, d + .1 * (abs(p) > .3))) for p, q in rim for d in (-.03, .04)], tint, bevel=.02, ao=.1)
    tube(camp, put((0, .52, -.03)), put((0, .52, -.13)), .13, .07, STEEL, n=9, bevel=0, ao=0)

def cloth(points, columns, shades, out, back=.6, deep=.03, open_=()):
    """Cloth from rows of points, as a thin closed body: a sheet that only faces one way is black from behind, where the ink outline fills it.
    out says for a place which way its outer side looks; open_ names edges without a hem (top, foot), because nobody sees them."""
    rows = len(points) // columns
    quads = [[j * columns + i, j * columns + i + 1, (j + 1) * columns + i + 1, (j + 1) * columns + i] for j in range(rows - 1) for i in range(columns - 1)]
    lean = [V((0, 0, 0)) for _ in points]
    across = lambda q: (points[q[1]] - points[q[0]]).cross(points[q[2]] - points[q[0]]) + (points[q[2]] - points[q[0]]).cross(points[q[3]] - points[q[0]])
    middle = quads[len(quads) // 2]
    if across(middle).dot(out(sum((points[k] for k in middle), V((0, 0, 0))) / 4)) < 0:
        quads = [q[::-1] for q in quads]
    for q in quads:
        for k in q:
            lean[k] += across(q)
    n = len(points)
    points = points + [p - d.normalized() * deep for p, d in zip(points, lean)]
    faces, colors = [], []
    for q, s in zip(quads, shades):                                      # the quads aren't flat: both sides fold along the same line, or one would show through the other
        for a, b, c in ((q[0], q[1], q[2]), (q[0], q[2], q[3])):
            faces += [[a, b, c], [c + n, b + n, a + n]]; colors += [s, s * back]
    edges = {}
    for q, s in zip(quads, shades):
        for a, b in zip(q, q[1:] + q[:1]):
            edges.pop((b, a), None) or edges.__setitem__((a, b), s)
    for (a, b), s in edges.items():
        row = {a // columns, b // columns}
        if not (row == {0} and "first" in open_ or row == {rows - 1} and "last" in open_):
            faces.append([b, a, a + n, b + n]); colors.append(s * .85)
    camp.add(points, faces, colors)

def banner(x, z, tint, yaw, tall=4.2, lean=.06, torn=.5):
    """A standard on its pole, the cloth in long rags."""
    d = V((lean, 1, random.uniform(-.05, .05))).normalized()
    a = V((x, ground_at(x, z) - .3, z))
    top = a + d * tall
    tube(camp, a, top, .06, .045, TIMBER[1], n=7, bevel=0, ao=.1); tube(camp, top, top + d * .4, .09, .01, BRASS, n=6, bevel=0, ao=0)
    put, columns, rows = frame(top - d * .25, yaw), 7, 8
    tube(camp, put((-.75, 0, 0)), put((.75, 0, 0)), .04, .04, TIMBER[0], n=6, bevel=0, ao=0)
    tails = [random.uniform(1 - torn, 1.) for _ in range(columns)]
    points = [put((-.62 + 1.24 * i / (columns - 1), -.05 - 2.1 * tails[i] * j / (rows - 1), -.05 + .12 * sin(i * 1.1 + j * .8) * j / rows)) for j in range(rows) for i in range(columns)]
    front = put((0, 0, -1)) - put((0, 0, 0))
    cloth(points, columns, [tint * (1.05 - .06 * j + .05 * sin(i * 1.7)) for j in range(rows - 1) for i in range(columns - 1)], lambda p: front, back=.85)
    for (p, q), (r, s) in (((0, -.45), (0, -1.15)), ((-.18, -.62), (.18, -.62)), ((-.12, -1.05), (.12, -1.05))):
        tube(camp, put((p, q, -.09)), put((r, s, -.09)), .035, .035, lin("f6ecd8"), n=5, bevel=0, ao=0)

def tent(x, z, yaw, r=2.1, tall=2.7, tint=CANVAS[0], fallen=0.):
    """A round field tent; its flap stands open."""
    n, put, top = 13, frame((x, ground_at(x, z), z), yaw), V((fallen * r * .8, tall * (1 - .45 * fallen), 0))
    points, shades = [], []
    angle = lambda i: -pi / 2 + .32 + (2 * pi - .64) * i / (n - 1)
    eave = .62 * (1 - .5 * fallen)
    for ring, up, toward in ((1., -.15, 0), (1.02, eave, 0), (.56, None, .5), (.05, None, .98)):
        for i in range(n):
            a, sag = angle(i), .93 if i % 2 and up is not None else 1.
            foot = V((cos(a) * r * ring * sag, 0, sin(a) * r * ring * sag))
            points.append(put(foot + (V((0, up, 0)) if up is not None else V((top.x * toward, eave + (top.y - eave) * (toward - .06 * (toward == .5)), 0)))))
    for j in range(3):
        for i in range(n - 1):
            shades.append(tint * (random.uniform(.94, 1.03) - .1 * (j == 0) - (.12 if i % 4 == 0 else 0)))
    axis = put((0, 0, 0))
    cloth(points, n, shades, lambda p: V((p.x - axis.x, 0, p.z - axis.z)), open_=("first",))
    tube(camp, put(top * .2), put(top * 1.12), .05, .04, TIMBER[0], n=6, bevel=0, ao=0)
    for i in range(0, n, 3):
        a = angle(i)
        p, q = put((cos(a) * r, eave, sin(a) * r)), put((cos(a) * r * 1.5, 0, sin(a) * r * 1.5))
        q.y = ground_at(q.x, q.z)
        tube(camp, p, q, .014, .014, ROPE, n=4, bevel=0, ao=0); tube(camp, q - V((0, .15, 0)), q + V((0, .2, 0)), .03, .02, TIMBER[2], n=5, bevel=0, ao=0)

def cart(x, z, yaw, lost_wheel=True):
    """A supply cart that went no further."""
    put = frame((x, ground_at(x, z) + .75, z), yaw, 4, -13 if lost_wheel else 0)
    bar = lambda a, b, w, d, t=None: plank(put(a), put(b), w, d, t)
    for k in range(5):
        bar((-.62 + .31 * k, 0, -1.5), (-.62 + .31 * k, 0, 1.4), .06, .29)
    for s in (-1, 1):
        bar((s * .8, .12, -1.5), (s * .8, .12, 1.4), .1, .1, TIMBER[1])
        for zz in (-1.4, -.5, .4, 1.3):
            bar((s * .8, 0, zz), (s * .86, .72, zz), .1, .08, TIMBER[1])
        bar((s * .85, .5, -1.5), (s * .85, .5, 1.4), .2, .05)
        bar((s * .4, -.1, 1.4), (s * .3, -.42, 3.2), .1, .1, TIMBER[0])
    def wheel(place, at=V((0, 0, 0)), r=.68, n=12):
        for k in range(n):
            a, b = 2 * pi * k / n, 2 * pi * (k + 1.04) / n
            hull(camp, [place(at + V((dx, sin(t) * q, cos(t) * q))) for t in (a, b) for q in (r, r - .12) for dx in (-.05, .05)], random.choice(TIMBER), bevel=.008, ao=0)
        for k in range(8):
            a = 2 * pi * k / 8
            tube(camp, place(at), place(at + V((0, sin(a) * (r - .1), cos(a) * (r - .1)))), .035, .03, TIMBER[2], n=5, bevel=0, ao=0)
        tube(camp, place(at + V((-.12, 0, 0))), place(at + V((.12, 0, 0))), .12, .12, IRON, n=9, bevel=.01, ao=0)
    wheel(put, V((-1.05, -.12, -.1)))
    if lost_wheel:
        wheel(frame((x + 1.9, ground_at(x + 1.9, z - .8) + .1, z - .8), 20, 0, 82))
    else:
        wheel(put, V((1.05, -.12, -.1)))
    for a, b in ((-.35, .5), (.3, .1), (-.1, -.7)):
        lump(camp, put((a, .3, b)), .34, SACK * random.uniform(.9, 1.05), squash=.75, n=9, bevel=0, ao=.25)

def crate(x, z, s, yaw):
    base = ground_at(x, z)
    box(camp, (x, base + s / 2, z), (s, s, s), yaw, tint=TIMBER[2], bevel=.02, ao=.2)
    for h in (.12, .88):
        box(camp, (x, base + s * h, z), (s * 1.07, s * .15, s * 1.07), yaw, tint=TIMBER[0], bevel=.012, ao=0)

def cold_fire(x, z):
    y = ground_at(x, z)
    for k in range(9):
        a = 2 * pi * k / 9
        stone(stones, (x + cos(a) * .75, y + .04, z + sin(a) * .75), (.34, .2, .3), degrees(-a), rough=.05, chips=2, tint=random.choice(DRY) * .85)
    hull(camp, [V((x + cos(a) * .6, y + .03, z + sin(a) * .6)) for a in np.arange(0, 6.2, .7)] + [V((x, y + .1, z))], lin("4b4340"), bevel=0, ao=0)
    for k in range(4):
        a = k * 1.7
        tube(camp, (x + cos(a) * .55, y + .1, z + sin(a) * .55), (x - cos(a) * .1, y + .2, z - sin(a) * .1), .07, .06, lin("3b302c"), n=6, bevel=0, ao=0)

def rack(x, z, yaw, tint):
    """Spears nobody came back for."""
    put = frame((x, ground_at(x, z), z), yaw)
    for s in (-1, 1):
        plank(put((s * 1.3, -.2, 0)), put((s * 1.3, 1.35, 0)), .12, .12)
    for h in (.45, 1.2):
        plank(put((-1.45, h, 0)), put((1.45, h, 0)), .1, .08)
    for k in range(5):
        u = -1.05 + .52 * k + random.uniform(-.08, .08)
        a, b = put((u, -.02, -.55)), put((u + random.uniform(-.1, .1), 2.4, .18))
        d = (b - a).normalized()
        tube(camp, a, b, .034, .03, TIMBER[2], n=5, bevel=0, ao=0); tube(camp, b, b + d * .42, .08, .008, STEEL, n=6, bevel=0, ao=0)
    p = put((1.0, 0, -.5))
    shield(p.x, p.z, tint, yaw, -14)

def milestone(x, z, yaw):
    put = frame((x, ground_at(x, z), z), yaw, random.uniform(-3, 3), random.uniform(-5, 5))
    hull(stones, [put((u, v, w)) for u, v in ((-.3, -.3), (.3, -.3), (.31, .95), (.17, 1.2), (-.17, 1.2), (-.31, .95)) for w in (-.17, .17)], DRY[2], bevel=.03, moss=.25, ao=.2)
    for a, b in (((0, .4), (0, 1.0)), ((-.14, .82), (0, .66)), ((.14, .82), (0, .66))):     # the crown's three branches
        tube(stones, put((a[0], a[1], -.18)), put((b[0], b[1], -.18)), .026, .026, BRASS, n=5, bevel=0, ao=0)

def off(x, z, by=.7):
    """Moves a thing out of the way until nobody can bump into it."""
    for _ in range(60):
        if inside_at(x, z) < -by:
            break
        ox, oz = outward(x, z)
        x, z = x + ox * .3, z + oz * .3
    return x, z
for x, z, yaw in ((-7.5, 97, 18), (16.5, 127, -12), (5.5, 162, -20), (23.5, 212, -14)):
    milestone(*off(x, z), yaw)
# The first signs on the way up: one cart, then spears and a shield, then a banner; on the brow the banners of both.
cart(*off(12.6, 113.5, 1.9), -52)
crate(*off(14.4, 116.4), .7, 20); crate(*off(13.6, 118.4), .55, -15)
for x, z, l in ((-9.6, 108, (.3, .1)), (-1.4, 117, (-.25, .2)), (16.8, 131, (.2, -.2)), (17.6, 133.4, (-.35, .1)), (-1, 135, (.4, 0)), (8.6, 148.4, (-.2, .1))):
    spear(*off(x, z), l, broken=random.random() < .25)
shield(*off(17, 129.4), TIDE_CLOTH, 30); shield(*off(0, 133), GOLD_CLOTH, -40)
banner(*off(10.8, 157.4), GOLD_CLOTH, -14, lean=.08); banner(*off(-11.4, 163.4), TIDE_CLOTH, 12, lean=-.1)
# The old camp.
for x, z, yaw, r, tint, down in ((32.4, 193.6, 60, 2.2, CANVAS[0], 0), (33.2, 187.4, 78, 2., CANVAS[1], 0), (29.6, 201.4, 40, 2.3, CANVAS[2], .75), (4.4, 194.6, -70, 2.1, CANVAS[0], 0), (5.6, 200.6, -110, 1.9, CANVAS[1], .8)):
    tent(*off(x, z, r + .3), yaw, r, tint=tint, fallen=down)
cold_fire(23.6, 193.)
rack(*off(29.6, 183.6, 1.), 62, TIDE_CLOTH); rack(*off(8.6, 189.4, 1.), -76, GOLD_CLOTH)
for x, z, s in ((28.4, 197.2, .8), (30.1, 195.4, .6), (9.4, 197.4, .75), (8.2, 198.2, .55)):
    crate(*off(x, z), s, random.uniform(0, 80))
banner(*off(31.4, 197.4), TIDE_CLOTH, -26, 4.6); banner(*off(8.2, 184.6), GOLD_CLOTH, 20, 4.4)
cart(*off(3.6, 206.6, 1.9), 74, lost_wheel=False)
for x, z, tint in ((27, 206, TIDE_CLOTH), (28.4, 214, TIDE_CLOTH), (27.6, 221.4, TIDE_CLOTH), (0, 212.4, GOLD_CLOTH), (-1, 220.4, GOLD_CLOTH)):
    banner(*off(x, z), tint, random.uniform(-24, 24), random.uniform(3.8, 4.8), random.uniform(-.14, .14))
for _ in range(90):
    x, z = random.uniform(-9, 36), random.uniform(204, 275)
    if -5 < inside_at(x, z) < -1 and ground_at(x, z) > -.2:
        if random.random() < .72:
            spear(x, z, (random.uniform(-.45, .45), random.uniform(-.4, .2)), random.uniform(1.6, 2.6), random.random() < .3)
        else:
            shield(x, z, GOLD_CLOTH if x < 13 else TIDE_CLOTH, random.uniform(-60, 60), random.uniform(-80, -50))
def arrow(x, z):
    a, d = V((x, ground_at(x, z) - .08, z)), V((random.uniform(-.6, .6), 1, random.uniform(-.35, .35))).normalized()
    tube(camp, a, a + d * .72, .014, .014, TIMBER[2], n=4, bevel=0, ao=0)
    for turn in (0, pi / 2):
        o = V((cos(turn), 0, sin(turn))) * .05
        flight = [a + d * .5 + o, a + d * .74 + o, a + d * .74 - o, a + d * .5 - o]
        camp.add(flight * 2, [[0, 1, 2, 3], [7, 6, 5, 4]], [lin("f0e6d4")] * 2)
for _ in range(95):                                                     # thickest where the front runs
    arrow(random.uniform(3, 23), min(258, max(207, random.gauss(242, 15))))
# Tents of the two hosts, far enough off that they only show how large they were.
hosts = []
for k in range(60):
    x, z = (random.uniform(29, 46), random.uniform(206, 262)) if k % 3 else (random.uniform(-15, -4), random.uniform(214, 246))
    if len(hosts) < 20 and ground_at(x, z) > .3 and inside_at(x, z) < -4.5 and low_enough(x, z, ground_at(x, z) + 2.4, 2) and all(math.hypot(x - p, z - q) > 5.4 for p, q in hosts):
        hosts.append((x, z))
        tent(x, z, random.uniform(-90, 90), random.uniform(1.8, 2.4), tint=random.choice(CANVAS), fallen=random.choice((0, 0, 0, .7)))
print("camp", camp.tris(), flush=True)

# ---- the overlook: a broad stone terrace over the water --------------------------------------------------------------------------------------

random.seed(79)
class Raised(Moved):
    def __init__(self, y):
        super().__init__(paves, (0, y, 0))
FLAGS = [lin(h) for h in ("d6c9b4", "c9bca7", "ddd1bd", "c0b29e", "d0c2ac")]
x0, x1, z0, z1 = land.OVERLOOK
paving([(x0 - .2, z0 + 1.6), (x1 + .2, z0 + 1.6), (x1 + .2, z1 + .5), (x0 - .2, z1 + .5)], False, tints=FLAGS, size=(.8, 3.), askew=9, module=Raised(.03), damp=lambda p: (.7 - min(p.x - x0, x1 - p.x)) * .7)
for row, keep in ((z0 + .55, .02), (z0 - .55, .2), (z0 - 1.6, .34)):     # its south edge is not cut off: stones lie further and further apart in the grass
    flagged([(x0 + .4, row - .1), (x1 - .4, row - .1), (x1 - .4, row + 1.05), (x0 + .4, row + 1.05)], 0, keep, FLAGS, (.5, 1.7), ())
paves.add([V((x, -.045, z)) for x, z in ((x0 - .3, z0 + 1.6), (x0 - .3, z1 + .6), (x1 + .3, z1 + .6), (x1 + .3, z0 + 1.6))], [[0, 1, 2, 3]], [DIRT.lerp(QUOIN[1], .5)])
def pillar(x, z, tall, wide=.9, y=0.):
    at, top = y - .25, y + tall
    while at < top - .05:
        h = min(random.uniform(.42, .6), top - at)
        h = top - at if top - at - h < .22 else h
        stone(stones, (x, at + h / 2, z), (wide, h * .98, wide), random.uniform(-1.5, 1.5), rough=.03, chips=random.choice((0, 1)), tint=random.choice(LIME + CREAM), bevel=.035)
        at += h
    stone(stones, (x, top + .11, z), (wide * 1.2, .22, wide * 1.2), random.uniform(-2, 2), rough=.02, chips=0, tint=QUOIN[2], bevel=.03)
def parapet(a, b, tall=.74, y=0.):
    a, b = V((a[0], y - .1, a[1])), V((b[0], y - .1, b[1]))
    wall(stones, a, b, tall, deep=.5, tints=LIME + CREAM, course=.34, broken=.2, long=(.55, 1.), bevel=.03)
    d, length, at = (b - a).normalized(), (b - a).length, 0
    while at < length - .1:
        w = min(random.uniform(.8, 1.3), length - at)
        p = a + d * (at + w / 2)
        stone(stones, (p.x, y + tall + .06, p.z), (w * .98, .18, .66), degrees(math.atan2(d.x, d.z)) + 90, rough=.02, chips=random.choice((0, 0, 1)), tint=random.choice(QUOIN) * 1.05, bevel=.03)
        at += w
WEST = [(x0 - .28, z) for z in (290.2, 295.8, 301.6, 307.2)]
EAST = [(x1 + .28, z) for z in (291., 296.4, 301.8, 307.2)]
for row in (WEST, EAST):
    for a, b in zip(row, row[1:]):
        parapet(a, b)
    for p in row:
        pillar(*p, 1.12)
for a, b in (((x0 - .28, 307.7), (3.4, 307.7)), ((17.4, 307.7), (x1 + .28, 307.7))):
    parapet(a, b)
def jar(x, z, s, y=0., tint=CLAY):
    for a, b, ra, rb in ((0, .25, .20, .36), (.25, .62, .36, .33), (.62, .86, .33, .16), (.86, .96, .19, .21)):
        tube(stones, (x, y + a * s, z), (x, y + b * s, z), ra * s, rb * s, tint * (1.12 if a > .8 else 1), n=12, bevel=.012, ao=.1, jitter=.03)
for x, z, s in ((20.6, 305.9, 1.15), (20.9, 304.8, .9), (19.7, 306.4, .8), (-.7, 306.2, 1.05), (.2, 306.5, .75)):
    jar(x, z, s)

def tiled(r, wide, tints, long, gaps=.06, skip=lambda a: False, at=None):
    """A ring of glazed tiles let into a floor; a few are lost."""
    CX, COURT_, CZ = at or (MX, COURT, MZ)
    n = max(8, int(2 * pi * r / long))
    for k in range(n):
        a = 2 * pi * (k + .5) / n
        if random.random() < gaps or skip(degrees(a)):
            continue
        half, points = pi / n * .93, []
        for h in (.012, -.05):
            points += [V((CX + cos(a + t * half) * (r + v * wide / 2), COURT_ + h, CZ + sin(a + t * half) * (r + v * wide / 2))) for t, v in ((-1, -1), (-1, 1), (1, 1), (1, -1))]
        hull(paves, points, random.choice(tints), bevel=.012, ao=0, jitter=.09)
MX = MZ = 0.
BLUE = [lin(h) for h in ("3f63b8", "5277c9", "365699", "6a8dd6")]
COMPASS = (10., .03, 298.4)                                             # a sea compass where the port is first seen, its needle to the north
tiled(4.6, .3, [c.lerp(FLAGS[1], .3) for c in BLUE], .5, .12, at=COMPASS); tiled(4.15, .2, [BRASS.lerp(FLAGS[1], .35)], .6, .2, at=COMPASS)
for k in range(8):
    a, long, w = k * pi / 4, 3.6 if k % 2 == 0 else 2.2, .42 if k % 2 == 0 else .26
    for s_ in (-1, 1):
        tip, side, root = polar(degrees(a), long), polar(degrees(a) + 90 * s_, w), polar(degrees(a), .25)
        hull(paves, [V(COMPASS) + p + V((0, h, 0)) for p in (tip, side + polar(degrees(a), .6), root) for h in (.012, -.05)], (BLUE[2] if s_ > 0 else BLUE[3] if k % 2 else LIME[1]).lerp(FLAGS[1], .22), bevel=0, ao=0, jitter=.04)

# ---- the cove: blue glaze along the lip of dry ground, posts at the channels, old terraces below the lookout -----------------------------------

random.seed(80)
def lip(a, b):
    a, b = V((a[0], 0, a[1])), V((b[0], 0, b[1]))
    length, s = (b - a).length, 0
    while s < length - .1:
        w = min(random.uniform(.3, .44), length - s)
        p = a.lerp(b, (s + w / 2) / length)
        if random.random() > .07:
            stone(stones, (p.x, ground_at(p.x, p.z) - .035, p.z), (w * .93, .14, .3), degrees(math.atan2((b - a).x, (b - a).z)) + 90 + random.uniform(-2, 2), rough=.012, chips=random.choice((0, 0, 1)), tint=random.choice(BLUE), bevel=.02, ao=0)
        s += w
def post(x, z):
    y = ground_at(x, z)
    for k in range(5):
        tube(stones, (x, y - .3 + .42 * k, z), (x, y + .12 + .42 * k, z), .11, .11, (LIME[1], BLUE[2])[k % 2], n=8, bevel=.008, ao=0)
    lump(stones, (x, y + 1.9, z), .15, BRASS, squash=.8, n=8, bevel=0, ao=.1)
for r, along_x in ((land.WEST_CHANNEL, True), (land.EAST_CHANNEL, False)):
    for end in (0, 1):
        if along_x:
            lx = (r[0] - .25, r[1] + .25)[end]
            lip((lx, r[2] + .1), (lx, r[3] - .1))
            post(r[end] + (.55, -.55)[end] - (1., -1.)[end], r[3] + .55)
        else:
            lz = (r[2] - .25, r[3] + .25)[end]
            lip((r[0] + .1, lz), (r[1] - .1, lz))
            post((r[0] - .55, r[1] + .55)[end], r[3] - .2)
for a, b in (((16.4, 379.4), (25.4, 382.2)), ((15.4, 383.6), (23.4, 385.2))):
    p, q = V((a[0], ground_at(*a) - .25, a[1])), V((b[0], ground_at(*b) - .25, b[1]))
    wall(stones, p, q, lambda t: .95 - .35 * abs(2 * t - 1) + .15 * sin(t * 9), deep=.5, tints=CREAM + DRY, course=.3, long=(.4, .8))

# ---- the customs yard's floor -------------------------------------------------------------------------------------------------------------------

def quay(x0, x1, z0, z1, top, sides="sew", foot=-3.4):
    """A quay's faces, course on course, down into the water."""
    faces_ = dict(s=((x0, z0), (x1, z0)), e=((x1, z0), (x1, z1)), n=((x1, z1), (x0, z1)), w=((x0, z1), (x0, z0)))
    for k in sides:
        a, b = faces_[k]
        wall(stones, (a[0], foot, a[1]), (b[0], foot, b[1]), top - foot, deep=.55, tints=CREAM + DRY, course=.7, broken=.62, long=(1.1, 2.4), bevel=.04)
quay(18.62, 19.2, 308.6, 334.6, -1.5, "e", -4.)                         # below the market's harbour wall, which ends at the water
quay(3.9, 20.1, 343.3, 355.5, .28, "sew"); quay(10.2, 13.8, 340.6, 343.2, .28, "ew"); quay(10.2, 13.8, 355.6, 359.2, .28, "ew")
x0, x1, z0, z1 = land.YARD
quay(x0 - .2, x1 + .2, z0 - .2, z1 + .2, QUAY - .1, "sew")
paving([(x0 - .4, z0 - .3), (x1 + .4, z0 - .3), (x1 + .4, z1 + .3), (x0 - .4, z1 + .3)], True, tints=PAVE, size=(.7, 2.4), askew=8, module=Raised(QUAY), damp=lambda p: -.4)
paves.add([V((x, QUAY - .07, z)) for x, z in ((x0 - .5, z0 - .4), (x0 - .5, z1 + .3), (x1 + .5, z1 + .3), (x1 + .5, z0 - .4))], [[0, 1, 2, 3]], [DIRT.lerp(SALT, .35)])
x = 9.6
while x < 14.4:                                                         # the sill under the yard's gate
    w = random.uniform(.8, 1.3)
    stone(stones, (x + w / 2, QUAY - .18, 371.95), (w * .97, .4, 1.05), random.uniform(-.6, .6), rough=.025, chips=1, tint=random.choice(PAVE), bevel=.04)
    x += w
for _ in range(30):                                                     # salt spilt from the sacks, swept into the corners
    x, z, r = random.choice((random.uniform(x0, x0 + 2.4), random.uniform(x1 - 2.4, x1))), random.uniform(z0 + .4, z1 - .4), random.uniform(.15, .5)
    hull(paves, [V((x + cos(a) * r * random.uniform(.6, 1.1), QUAY + .004, z + sin(a) * r * random.uniform(.6, 1.1))) for a in np.arange(0, 6.2, .8)] + [V((x, QUAY + .05, z))], SALT, bevel=0, ao=0, jitter=.02)

# ---- the Guard-lord's shelf: room for a court of 28 by 18 metres ----------------------------------------------------------------------------------

x0, x1, z0, z1 = land.SEA_COURT
MX, MZ = CX, CZ = (x0 + x1) / 2, (z0 + z1) / 2
paved = [lin(h) for h in ("d2c3ae", "c6b7a3", "dbcdb9", "bcad9b", "cebfa9")]
paving([(x0 - .5, z0), (x1 + .5, z0), (x1 + .5, z1 + .5), (x0 - .5, z1 + .5)], False, tints=paved, size=(.9, 3.2), askew=11, module=Raised(COURT), damp=lambda p: (.3 - min(p.x - x0, x1 - p.x)) * .6)
paves.add([V((x, COURT - .07, z)) for x, z in ((x0 - .6, z0), (x0 - .6, z1 + .6), (x1 + .6, z1 + .6), (x1 + .6, z0))], [[0, 1, 2, 3]], [DIRT.lerp(QUOIN[1], .4)])
SOFT = [c.lerp(paved[1], .28) for c in BLUE]
emblem = lambda a: abs((a - 270 + 180) % 360 - 180) < 8
tiled(8., .34, SOFT, .5, skip=emblem); tiled(7.45, .46, SOFT, .6, skip=emblem); tiled(2.9, .24, [c.lerp(BRASS, .5) for c in SOFT], .42)
for r, w in ((.96, .13), (.68, .05)):                                    # the city's sign at the way in, in worn brass
    for k in range(24):
        a, b = 2 * pi * k / 24, 2 * pi * (k + 1.02) / 24
        hull(paves, [V((CX + cos(t) * (r + v), COURT + h, CZ - 7.7 + sin(t) * (r + v))) for t in (a, b) for v in (-w / 2, w / 2) for h in (.016, -.04)], BRASS.lerp(paved[1], .3), bevel=0, ao=0, jitter=.04)
for s in (-1, 1):
    hull(paves, [V((CX + p, COURT + h, CZ - 7.7 + q)) for p, q in ((.02 * s, -.46), (.16 * s, -.46), (.46 * s, .38), (.3 * s, .38)) for h in (.018, -.04)], BRASS.lerp(paved[1], .3), bevel=0, ao=0)
sx0, sx1, sz0, sz1 = land.COURT_STEPS
for a, b in ((x0 - .7, sx0), (sx1, x1 + .7)):                            # its south face, seen from below, and the steps through it
    wall(stones, (a, TERRACE - .5, z0 - .1), (b, TERRACE - .5, z0 - .1), COURT - TERRACE + .94, deep=.55, tints=CREAM + LIME, course=.36, broken=.1, long=(.6, 1.1))
for k in range(5):
    x = sx0 - .1
    while x < sx1:
        w = min(random.uniform(1.1, 1.9), sx1 + .1 - x)
        w = sx1 + .1 - x if sx1 + .1 - x - w < .5 else w
        stone(stones, (x + w / 2, TERRACE + .2 * (k + 1) - .19, sz0 + .58 * k + .36), (w * .985, .36, .76), random.uniform(-.4, .4), rough=.02, chips=random.choice((0, 1, 1)), tint=random.choice(CREAM), bevel=.04, moss=.05)
        x += w
for x in (sx0 - .42, sx1 + .42):
    for k in range(3):
        stone(stones, (x, TERRACE + .35 + .32 * k, sz0 + .5 + .96 * k), (.6, 1., .98), random.uniform(-1, 1), rough=.03, chips=1, tint=random.choice(LIME), bevel=.045)
print("stone", [m.tris() for m in stones.parts], flush=True)

# ---- the town on the cliffs ---------------------------------------------------------------------------------------------------------------------

random.seed(81)
def house(x, z, level, wide, deep, eaves, lift, yaw=0., turned=False, chimney=None, shows=2):
    put = frame((x, level, z), yaw)
    s = shop(houses, put((-wide / 2, 0, -deep / 2)), wide, deep, eaves, lift, turned=turned, chimney=chimney, yaw=yaw)
    door(s, wide * .28, 1.05, 2.15)
    for floor in range(shows):
        for k in range(max(1, int(wide / 2.4))):
            wx = wide * (.62 + .24 * k) if floor == 0 else wide * (.2 + .3 * k)
            if wx < wide - .7 and 1.6 + 2 * floor < eaves - .5:
                window(s, wx, 1.6 + 2.1 * floor, .66, .92, box_=floor > 0)
    side = Spot(houses, put((wide / 2 - .03, 0, -deep / 2)), yaw - 90)     # the wall that looks out over the cove
    for wx, wy in ((.3, 1.7), (.72, 1.7), (.5, 3.7)):
        if wy < eaves - .6:
            window(side, deep * wx, wy, .62, .88, box_=wy > 3)
W = [None] + [t[4] for t in land.TERRACES]
def far_slates(spot, a, b, drop, rows, across=.46, tints=SLATE):
    """The market's roofs, for houses nobody comes near: larger slates, and only the sides that are seen."""
    a, b, drop, rows = V(a), V(b), V(drop), rows - 2
    along, length = (b - a).normalized(), (b - a).length
    count = max(2, round(length / .62))
    step, up = length / count, along.cross(drop).normalized()
    up = up if up.y > 0 else -up
    for r in range(rows):
        shift = .5 * (r % 2)
        for c in range(count + (r % 2)):
            lo, hi = max(0, (c - shift) * step), min(length, (c - shift + 1) * step)
            if hi - lo < .1:
                continue
            t0, t1, tint = r / rows, min(1.03, (r + 1.1 + random.uniform(-.03, .05)) / rows), random.choice(tints) * random.uniform(.9, 1.06)
            p = [spot.put(a + along * s + drop * t + up * h) for s, t, h in ((lo + .012, t0, .035), (hi - .012, t0, .035), (hi - .012, t1, .12), (lo + .012, t1, .12), (hi - .012, t1, .02), (lo + .012, t1, .02))]
            for ring, c_ in (([0, 1, 2, 3], tint), ([3, 2, 4, 5], tint * .6)):
                n_ = (p[ring[1]] - p[ring[0]]).cross(p[ring[2]] - p[ring[0]])
                want_ = spot.put(up) - spot.put((0, 0, 0)) if c_ is tint else spot.put(drop) - spot.put((0, 0, 0))
                spot.m.add([p[q] for q in ring], [[0, 1, 2, 3] if n_.dot(want_) > 0 else [3, 2, 1, 0]], [c_])
parts.slates = far_slates
if not FAST:
    house(-10.6, 391, W[1], 6.4, 5.8, 5.4, 2.4, 4, turned=True); house(-4.6, 390.2, W[1], 3.6, 4.4, 3.4, 1.7, 20)
    house(-2.2, 403.5, W[2], 6.8, 5.6, 4.6, 2.3, 26, chimney=(5, 3)); house(-11, 411, W[3], 7, 6, 5.6, 2.4, 10); house(-2.4, 421.6, W[4], 6.4, 5.6, 5., 2.3, 18, turned=True)
    house(-12.4, 372.6, W[5], 6.4, 5.6, 4.8, 2.2, 0); house(-4.6, 436, W[6], 7.4, 6, 5., 2.4, 16, chimney=(1.6, 3)); house(48.4, 432, W[8], 6.6, 5.6, 4.6, 2.3, -14, turned=True)
# The bell tower, beside the way out: what the brow and the lookout show from across the land.
tower = Spot(houses, (8.6, W[7], 452.5))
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
    for x, z, a, b in ((0, -2.33, .8, .1), (2.33, 0, .1, .8)):
        tower.box((x, y + .5, z), (a, 1.5, b), NAVY * .7, bevel=.02, ao=0)
        tower.box((x, y - .34, z), (a + .36 * (a > .5), .18, b + .36 * (b > .5)), QUOIN[2], bevel=.03, ao=0)
for x, z in ((-2.25, -2.25), (2.25, -2.25), (2.25, 2.25)):
    for k in range(13):
        tower.box((x, .3 + .55 * k, z), ((.5, .8)[k % 2], .5, (.8, .5)[k % 2]), random.choice(QUOIN), bevel=.03, ao=0)
print("town", houses.tris(), flush=True)

# ---- what grows ------------------------------------------------------------------------------------------------------------------------------------

random.seed(82)
LEAF = [lin(h) for h in ("5f8a3f", "709a48", "4f7a3a", "82a850")]
def thorn(x, z, tall):
    """A thorn tree the sea wind has combed: a leaning trunk, its crown all to one side."""
    y, lean = ground_at(x, z), V((random.uniform(.25, .5), 0, random.uniform(.05, .25)))
    line_ = [V((x, y - .3, z)), V((x, y + tall * .25, z)) + lean * tall * .1, V((x, y + tall * .5, z)) + lean * tall * .45]
    for k, (p, q) in enumerate(zip(line_, line_[1:])):
        tube(plants, p, q, tall * (.05 - .012 * k), tall * (.038 - .012 * k), random.choice(BARK), n=7, bevel=0, ao=.2)
    for k in range(4):
        tip = line_[2] + lean * tall * random.uniform(.1, .7) + V((random.uniform(-.2, .1), random.uniform(.05, .2), random.uniform(-.2, .2))) * tall
        tube(plants, line_[2], tip, tall * .022, tall * .01, BARK[0], n=5, bevel=0, ao=0)
    for k in range(9):
        t = k / 8
        c = line_[2] + lean * tall * (t * 1.1 - .2) + V((0, (.16 + .1 * sin(t * 3)) * tall, 0)) + V((random.gauss(0, .06), random.gauss(0, .035), random.gauss(0, .13))) * tall
        lump(plants, c, tall * random.uniform(.15, .22) * (1.1 - .45 * t), LEAF[k % 4] * random.uniform(.9, 1.1), squash=.62, n=12, bevel=0, ao=.42, jitter=.07)

def cypress(x, z, tall):
    y = ground_at(x, z)
    tube(plants, (x, y - .3, z), (x, y + tall * .16, z), .11, .09, random.choice(BARK), n=6, bevel=0)
    dark = random.choice((lin("4a6a3e"), lin("55743f"), lin("426239")))
    for k, (low, high, r) in enumerate(((.1, .5, .5), (.34, .76, .42), (.6, 1., .28))):
        n, spin = 8, random.uniform(0, 1)
        hull(plants, [V((x + cos(spin + 2 * pi * j / n) * r * w * tall * .24 * random.uniform(.88, 1.1), y + tall * h, z + sin(spin + 2 * pi * j / n) * r * w * tall * .24 * random.uniform(.88, 1.1))) for j in range(n) for h, w in ((low, .75), (low + (high - low) * .35, 1))] + [V((x, y + tall * high, z))],
             dark * (1 + .1 * k), bevel=0, ao=.35, jitter=.09)

GORSE = [lin("e8b93a"), lin("f2cc55"), lin("d9a52c")]
def bush(x, z, r, flowers, tints=LEAF, blooms=MAGENTA):
    y = ground_at(x, z)
    for _ in range(4):
        dx, dz = random.uniform(-.6, .6) * r, random.uniform(-.5, .5) * r
        lump(plants, (x + dx, y + r * random.uniform(.25, .5), z + dz), r * random.uniform(.5, .8), random.choice(tints) * random.uniform(.9, 1.08), squash=.75, n=9, bevel=0, ao=.4, jitter=.08)
    for _ in range(flowers):
        d = V([random.gauss(0, 1) for _ in range(3)])
        d = V((d.x, abs(d.y) + .25, d.z - .5)).normalized()
        flower(plants, (x + d.x * r * 1.05, y + r * .42 + d.y * r * .8, z + d.z * r * 1.05), r * random.uniform(.18, .28), up=d, tint=random.choice(blooms))

FACING = True
def grass(x, z, size, blades, tints, wind=.35):
    """A tuft that bends the way the wind goes, dark at the foot. Its blades have one side, turned to the camera, which always looks north."""
    root = V((x, ground_at(x, z) - .04, z))
    for _ in range(blades):
        a, tall = random.uniform(0, 6.3), size * random.uniform(.6, 1.15)
        d = V((cos(a), 0, sin(a))) * random.uniform(.15, .55) + V((wind, 0, wind * .3))
        s, w, c = V((-sin(a), 0, cos(a))), size * random.uniform(.05, .085), random.choice(tints) * random.uniform(.88, 1.12)
        base = root + V((cos(a), 0, sin(a))) * random.uniform(0, .3) * size
        mid, tip = base + V((0, tall * .62, 0)) + d * tall * .3, base + V((0, tall * .95, 0)) + d * tall
        plants.add([base - s * w, base + s * w, mid + s * w * .75, mid - s * w * .75, tip], *(([[0, 1, 2, 3], [3, 2, 4]], [[c * .62, c * .62, c, c], [c, c, c * 1.18]]) if (s.x < 0) == FACING else ([[3, 2, 1, 0], [4, 2, 3]], [[c, c, c * .62, c * .62], [c * 1.18, c, c]])))

def daisy(x, z, size, tint):
    at, up = V((x, ground_at(x, z) + random.uniform(.12, .3), z)), V((random.uniform(-.3, .3), 1, random.uniform(-.6, .05))).normalized()
    flower(plants, at, size, up=up, tint=tint, cup=.12)

STRAWS, GREENS = [lin("d9c878"), lin("c9b565"), lin("e6d892"), lin("b7ab5a")], [TURF[0], TURF[1], TURF[2], lin("93b052")]
def free(x, z, r):
    return not any(near_rect(x, z, q, r) for q in (land.YARD, land.SEA_COURT, land.COURT_STEPS, land.STREET, land.STEPS, land.LOCK, land.OVERLOOK, land.HARBOUR, (-15.5, 4.5, 308, 343))) and not any(near_rect(x, z, (cx - a / 2, cx + a / 2, cz - b / 2, cz + b / 2), -.8) for cx, cz, a, b, _ in land.TERRACES)
def steep_at(x, z):
    h = ground_at(x, z)
    return max(abs(ground_at(x + .5, z) - h), abs(ground_at(x, z + .5) - h))
def sow(count, box_, test, make, tries=60000):
    done = 0
    for _ in range(tries):
        if done >= count:
            break
        x, z = random.uniform(box_[0], box_[1]), random.uniform(box_[2], box_[3])
        if ground_at(x, z) > .2 and free(x, z, .6) and test(x, z, inside_at(x, z)):
            make(x, z)
            done += 1
few = .3 if FAST else 1
patchy = lambda x, z, size, seed_: noise.noise(V((x / size, seed_, z / size)))
trees = []
def may_stand(x, z, tall, wide, apart):
    return low_enough(x, z, ground_at(x, z) + tall, wide) and all(math.hypot(x - p, z - q) > apart for p, q in trees) and all(math.hypot(x - p, z - q) > 3.4 for p, q in hosts)
def tree(x, z):
    tall = random.uniform(3.4, 6.)
    if may_stand(x, z, tall * .85, tall * .4, 4.5):
        trees.append((x, z)); thorn(x, z, tall)
sow(130, (17, 74, 84, 330), lambda x, z, w: w < -3.4 and steep_at(x, z) < .5 and patchy(x, z, 16, 3) > -.05, tree)
sow(9, (-16, 20, 84, 300), lambda x, z, w: w < -2.6 and steep_at(x, z) < .45, tree)
def spire(x, z):
    tall = random.uniform(2.8, 5.6)
    if may_stand(x, z, tall, .6, 1.3):
        trees.append((x, z)); cypress(x, z, tall)
sow(110, (-20, 74, 352, 486), lambda x, z, w: w < -1.4 and steep_at(x, z) < .5 and ground_at(x, z) > 1.7, spire)
def shrub(blooms, tints, share):
    def make(x, z):
        r = random.uniform(.45, 1.05)
        if inside_at(x, z) < -r * 1.1 - .2 and low_enough(x, z, ground_at(x, z) + r * 1.1, r):
            bush(x, z, r, random.randint(7, 16) if random.random() < share else 0, tints, blooms)
    return make
sow(int(150 * few), (-16, 52, 84, 300), lambda x, z, w: -16 < w < -.8 and steep_at(x, z) < .8 and patchy(x, z, 9, 5) > .02, shrub(GORSE, LEAF, .75))
sow(int(110 * few), (-16, 70, 356, 486), lambda x, z, w: -14 < w < -.8 and steep_at(x, z) < .6 and ground_at(x, z) > 1.2, shrub(MAGENTA, IVY, .65))
verge = lambda x, z, w: -11 < w < 4.5 and worn_at(x, z) < -.15 and steep_at(x, z) < .75
sow(int(1900 * few), (-17, 42, 80, 306), lambda x, z, w: verge(x, z, w) and patchy(x, z, 5, 9) > -.12, lambda x, z: grass(x, z, random.uniform(.22, .5) * (.75 if inside_at(x, z) > 0 else 1.1), random.randint(4, 7), GREENS))
sow(int(1250 * few), (-17, 46, 80, 306), lambda x, z, w: -14 < w < -.3 and steep_at(x, z) < .8 and patchy(x, z, 8, 11) > .1, lambda x, z: grass(x, z, random.uniform(.55, 1.05), random.randint(6, 10), STRAWS, .55))
sow(int(900 * few), (-16, 68, 356, 486), lambda x, z, w: -12 < w < .1 and ground_at(x, z) > 1.6 and steep_at(x, z) < .7, lambda x, z: grass(x, z, random.uniform(.25, .55), random.randint(4, 7), GREENS + STRAWS[:1]))
def drift(x, z):
    tint = lin("fbf7ee") if patchy(x, z, 26, 13) > -.12 else random.choice((lin("e85a4a"), lin("f0705a")))      # daisies, and poppies in their own places
    for _ in range(random.randint(5, 12)):
        p, q = x + random.gauss(0, .7), z + random.gauss(0, .55)
        if inside_at(p, q) < 3.5 and worn_at(p, q) < -.1:
            daisy(p, q, random.uniform(.09, .15), tint * random.uniform(.94, 1.04))
sow(int(210 * few), (-15, 36, 82, 288), lambda x, z, w: verge(x, z, w) and patchy(x, z, 11, 15) > .0, drift)
# Bougainvillea over the overlook's walls.
for x, z in ((land.OVERLOOK[0] - .2, 293.), (land.OVERLOOK[0] - .2, 304.4), (land.OVERLOOK[1] + .2, 298.8), (land.OVERLOOK[1] + .2, 292.6)):
    for _ in range(170):
        at = V((x + random.uniform(-.4, .4), .92 + random.gauss(0, .16) - .5 * random.random(), z + random.gauss(0, 1.1)))
        up = V((random.uniform(-.7, .7), 1, random.uniform(-.9, .1))).normalized()
        u = up.cross(V((0, 0, 1))).normalized()
        leaf(plants, at, u, up.cross(u), random.uniform(.09, .17), 1, random.choice(BLOOM if random.random() < .6 else IVY) * random.uniform(.85, 1.12))
print("plants", [m.tris() for m in plants.parts], len(trees), flush=True)

# Left on the sand by the tide: wrack, driftwood, shells.
for _ in range(80):
    x, z = random.choice(((random.uniform(32, 42), random.uniform(383, 393)), (random.uniform(50, 66), random.uniform(379, 394)), (random.uniform(52, 65), random.uniform(403.5, 416))))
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

# ---- the sea --------------------------------------------------------------------------------------------------------------------------------------------

random.seed(83)
SHALLOW, CLEAR, OPEN_, DEEP = lin("8fe0d4"), lin("49bcc6"), lin("2b8fc0"), lin("2269a8")
gx_, gz_ = np.arange(-90, 150, 1.), np.arange(44, 560, 1.)
FLOOR = height(*[a.ravel() for a in np.meshgrid(gx_, gz_)]).reshape(len(gz_), len(gx_))
away = np.pad(np.where(FLOOR > SEA - .1, 0., 99.), 28, constant_values=99.)
for _ in range(26):                                                     # how far each place is from land
    for axis, by in ((0, 1), (0, -1), (1, 1), (1, -1)):
        away = np.minimum(away, np.roll(away, by, axis) + 1)
    for by in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        away = np.minimum(away, np.roll(away, by, (0, 1)) + 1.41)
away = np.minimum(away[28:-28, 28:-28], 26.)
def lay_sea():
    xs = spread((-420, -90, 33), (-90, -46, 4), (-46, 80, 2.), (80, 150, 5), (150, 520, 37))
    zs = spread((-60, 60, 20), (60, 100, 4), (100, 480, 2.), (480, 560, 8), (560, 960, 40))
    x, z = np.meshgrid(xs, zs)
    rng = np.random.default_rng(7)
    fine = (x > -45) & (x < 79) & (z > 101) & (z < 479)
    x, z = x + np.where(fine, rng.uniform(-.6, .6, x.shape), 0), z + np.where(fine, rng.uniform(-.6, .6, x.shape), 0)
    swell = rough(x, z, 11, 91)
    home = (x > -90) & (x < 149) & (z > 44) & (z < 559)
    i, k = np.clip(x + 90, 0, 239).astype(int), np.clip(z - 44, 0, 515).astype(int)
    d = np.where(home, away[k, i], 26.)
    deep = np.where(home, SEA - FLOOR[k, i], 9.)
    def water(q):
        v = d[q] * .3 + swell[q] * .7
        return SHALLOW.lerp(CLEAR, clamp((v - .35) / 1.1)).lerp(OPEN_, clamp((v - 1.7) / 2.6 + swell[q] * .25)).lerp(DEEP, clamp((v - 5.) / 4 + swell[q] * .25))
    index, points, faces, colors = {}, [], [], []
    for k in range(len(zs) - 1):
        for i in range(len(xs) - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            if max(d[q] for q in ring) < 2 and max(deep[q] for q in ring) < -2.:
                continue
            tone = random.uniform(.985, 1.015)
            for q in ring:
                if q not in index:
                    index[q] = len(points)
                    points.append(V((x[q], SEA, z[q])))
            faces.append([index[q] for q in ring])
            colors.append([water(q) * tone for q in ring])
    sea.add(points, faces, colors)
lay_sea()
fx, fz = np.arange(-92, 76, .5), np.arange(70, 500, .5)
bottom = GROUND[::2, ::2][:len(fz), :len(fx)]
for level, wide, keep, y in ((SEA + .05, .42, .93, .035), (SEA - .75, .2, .5, .025), (SEA - 1.35, .13, .28, .02)):
    for a, b in contour(bottom - level, near.x[0, ::2][:len(fx)], near.z[::2, 0][:len(fz)]):     # foam, a broken white line where the sea meets the land
        mid = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
        d = V((b[0] - a[0], 0, b[1] - a[1]))
        if d.length < 1e-3 or near_rect(*mid, land.HARBOUR, 0) or noise.noise(V((mid[0] * .4, level, mid[1] * .4))) * .5 + .5 > keep:
            continue
        a_, b_, side = V((a[0], SEA + y, a[1])) - d * .08, V((b[0], SEA + y, b[1])) + d * .08, V((-d.z, 0, d.x)).normalized() * wide * random.uniform(.6, 1.2)
        sea.add([a_ - side, b_ - side, b_ + side, a_ + side], [[3, 2, 1, 0]], [FOAM])
for _ in range(620):                                                    # crests further out
    x, z = random.uniform(-110, 130), random.uniform(60, 540)
    if away[int(clamp(z - 44, 0, 515)), int(clamp(x + 90, 0, 239))] < 3:
        continue
    a, w = random.uniform(.6, 2.4), random.uniform(.03, .08)
    sea.add([V((x + p * a, SEA + .03, z + q * w + p * .1)) for p, q in ((-1, 0), (0, 1), (1, 0), (0, -1))], [[0, 1, 2, 3]], [FOAM.lerp(CLEAR, .25)])

# ---- the coast beyond: headlands one behind the other, paler and paler -----------------------------------------------------------------------------------

AIR = lin("a9cbe6")
def headland(points, top, back, fade, seed_):
    """A long cliff with a green back, seen from far off."""
    line_, rows = curve([(x, z, 0, 0) for x, z in points], 7.)[:, :2], []
    for j, (h, inland) in enumerate(((None, 0), (.55, 1.5), (.93, 4), (1., 9), (1.12, 30), (1.05, 70))):
        row = []
        for k, (x, z) in enumerate(line_):
            taper = min(1, 3 * k / len(line_), 3 * (len(line_) - 1 - k) / len(line_)) ** .6
            lift = top * taper * (1 + .3 * noise.noise(V((x * .021, seed_, z * .021))) + .1 * noise.noise(V((x * .09, seed_, z * .09))))
            y = SEA - 1 if h is None else SEA + (lift - SEA) * h + (noise.noise(V((x * .05, seed_ + j, z * .05))) * 2.5 if j > 3 else 0)
            row.append(V((x + back[0] * inland + random.uniform(-1, 1), y, z + back[1] * inland + (3 * noise.noise(V((x * .12, seed_ + 5, z * .12))) if j < 3 else 0))))
        rows.append(row)
    n, faces, colors = len(line_), [], []
    for j in range(len(rows) - 1):
        for k in range(n - 1):
            q = [j * n + k, (j + 1) * n + k, (j + 1) * n + k + 1, j * n + k + 1]
            c = (CHALK[(j + k * 7 // 3) % 5] if j < 3 else TURF[(k + j) % 3]).lerp(AIR, fade) * random.uniform(.95, 1.03)
            faces += [q, q[::-1]]; colors += [c, c]
    far.add([p for row in rows for p in row], faces, colors)
headland([(-92, 420), (-104, 470), (-128, 520), (-170, 548), (-214, 540)], 20, (.2, 1.), .34, 1)
headland([(-150, 640), (-90, 612), (-20, 600), (60, 604), (130, 588), (190, 606), (240, 660)], 27, (0, 1.), .46, 2)
headland([(-330, 700), (-240, 676), (-180, 690), (-120, 742)], 34, (0, 1.), .58, 3)
headland([(150, 720), (240, 690), (330, 700), (420, 760)], 32, (0, 1.), .56, 4)
print("sea and far", sea.tris(), far.tris(), flush=True)

# ---- behind the start -------------------------------------------------------------------------------------------------------------------------

kept = random.getstate()                                                # nothing after it changes
for line in strung(START):
    dry_wall(stepped(line, .42), .74)
random.setstate(kept)

# ---- out ----------------------------------------------------------------------------------------------------------------------------------

modules = [m for p in (ground, rocks_, stones, paves, plants) for m in p.parts] + [camp, houses, sea, far, rail]
modules = [m for m in modules if m.faces]
print("[land]", digest(modules), {m.name: m.tris() for m in modules}, "together", sum(m.tris() for m in modules), flush=True)
OUT = next((Path(a[4:]) for a in sys.argv if a.startswith("out=")), ROOT / "FBX")   # elsewhere: to compare before anything changes
OUT.mkdir(parents=True, exist_ok=True)
objects = export(OUT, modules)
objects["SC2_Rail"].hide_render = objects["SC2_Rail"].hide_viewport = True
bpy.ops.wm.save_as_mainfile(filepath=str((ROOT if OUT == ROOT / "FBX" else OUT) / "SaltcoastLand2.blend"), compress=True)
