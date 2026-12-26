"""Claude's Awakening: the waking garden, three walled gardens, a brook's ravine, the village, the orchard and the road past the mill to
the coast's pass, as one sculpted land (docs/DECISIONS.md D51; the owner's notes N005, N011, N014, N016, N019).

Modelled toward docs/gameplay/opening/01-awakening.png to 08-mill.png and 36-orchard-traversal.png: cream houses with blue shutters under
terracotta, ochre stalls, white and rose blossom, warm pale stone, and the violet of the Tangle in everything that lies deep or far.
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- fast <file.blend>]
The shape of the ground is in land.py; rock, floors and roofs are ../highland.py's. "fast" is a rough look that writes only that .blend.
Pictures and checks: views.py. How the scene takes it in: WIRING.md.

Coordinates are Unity's own (x east, y up, z north, metres) and every module is placed at the origin:
  WK_Land    the ground, its own floor                 WK_Cliff   rock broken from it
  WK_Stone   everything built                          WK_Plants  trees, flowers, awnings, washing
  WK_Far     the country beyond, with the sea          WK_Sky, WK_Cloud, WK_Glow (lamps, windows, roots)
  WK_Water   river, brook and the garden's channel     WK_Falls   the brook's fall
  WK_Rail    never shown: where nobody gets further
Pieces with an origin of their own: WK_WestHouse, WK_WestRoof, WK_Cottage, WK_CottageRoof, WK_Tent, WK_Fire.
places.json says where they go, and where every other thing stands.
"""
import hashlib
import json
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
sys.dont_write_bytecode = True
from highland import *
import highland
from land import *

random.seed(8)
FAST = "fast" in sys.argv
mats = {n: material("WK_" + n, "ffffff") for n in ("ground", "painted", "leafy", "far", "sky", "cloud", "glow", "water", "falls", "unseen")}
ground, cliffs, stones = Module("WK_Land", mats["ground"]), Module("WK_Cliff", mats["painted"]), Module("WK_Stone", mats["painted"])
plants, far, glows = Module("WK_Plants", mats["leafy"]), Module("WK_Far", mats["far"]), Module("WK_Glow", mats["glow"])
sky, clouds = Soft("WK_Sky", mats["sky"]), Soft("WK_Cloud", mats["cloud"])
water, falls, rail = Module("WK_Water", mats["water"]), Module("WK_Falls", mats["falls"]), Module("WK_Rail", mats["unseen"])
pieces = {}
def piece(name, stuff="painted"):
    pieces[name] = Module("WK_" + name, mats[stuff])
    return pieces[name]
PLACES = {"solids": [], "lamps": [], "pieces": [], "gates": {}, "things": {}}
three = lambda *p: [round(float(k), 3) for k in p]
def block(x, y, z, w, h, d, yaw=0.):
    """Something nobody walks through: a box that stands on y."""
    PLACES["solids"].append({"at": three(x, y + h / 2, z), "size": three(w, h, d), "yaw": round(float(yaw), 2)})
def note(kind, x, y, z, yaw=0., **more):
    """Remembers where a thing stands, for WIRING.md and the scene."""
    PLACES["things"].setdefault(kind, []).append({"at": three(x, y, z), "yaw": round(float(yaw), 1), **more})

# ---- the land measured once -------------------------------------------------------------------------------------------------

SOUTH, NORTH, WEST, EAST = -56, 268, -104, 92
near = Survey(WEST, EAST, SOUTH, NORTH + 3)
# Where feet and hands have kept the grass away: x, z, height (unused), half width. Then round floors: x, z, radius.
PAVE = [[(0, -2, 0, 2.2), (0, 6, 0, 2.6), (.5, 11.6, 0, 2.9), (3.6, 16, 0, 3.2), (4.4, 19.6, 0, 3.2), (2.2, 23.6, 0, 3.1), (.2, 27, 0, 2.9), (0, 31.6, 0, 2.8), (-1.6, 35, 0, 2.2), (-5, 39, 0, 1.9), (-7.8, 42, 0, 2.4), (-8, 45, 0, 2.6), (-5.4, 48.6, 0, 2.2), (-1, 51.6, 0, 2)],
        [(7, 57, 0, 2), (9, 60, 0, 2.4), (9, 63, 0, 2.6), (6.4, 66.6, 0, 2.1), (0, 70.2, 0, 1.9), (-5.6, 74, 0, 1.9), (-8.8, 77.6, 0, 2.3), (-9, 81, 0, 2.6), (-6.4, 85, 0, 2.2), (-1.6, 89, 0, 2.2), (1.8, 93.6, 0, 2.8), (3.7, 100, 0, 3.7), (5.6, 104.4, 0, 3.6), (7.5, 109, 0, 2.2), (9.9, 114, 0, 3.6), (12, 117.6, 0, 3.4), (13, 120, 0, 2.6), (13, 126, 0, 3.4)],
        [(3.4, 70.4, 0, 1.4), (8, 71, 0, 1.6), (13.4, 71.8, 0, 2.2), (18, 71.8, 0, 3.6)],
        [(-3.4, 91, 0, 1.6), (-4.4, 98.6, 0, 1.9), (-5.6, 103.2, 0, 1.9), (-6, 105.4, 0, 1.6)], [(-3, 89.4, 0, 1.4), (-8, 92, 0, 1.6), (-11.2, 94.4, 0, 1.7), (-15.6, 98.6, 0, 1.6), (-16.6, 102, 0, 1.6)],
        [(13, 138, 0, 3.4), (13, 146, 0, 3.2), (13, 149, 0, 2.6), (15, 151, 0, 2.6), (18, 153.8, 0, 2.7), (16.6, 158.4, 0, 2.6), (13.4, 162, 0, 2.8), (13, 166, 0, 2.6), (13, 178, 0, 2.4), (13, 182.4, 0, 2.6), (11.2, 185, 0, 2.5), (7.8, 188.6, 0, 2.5), (8.4, 192, 0, 2.4), (11.4, 194.6, 0, 2.4), (13, 197, 0, 2.3), (13, 199.6, 0, 2.3)],
        [(13, 216.4, 0, 2.3), (13, 222, 0, 2.3), (13.6, 225, 0, 2.5), (18, 230, 0, 2.7), (25.4, 233.6, 0, 2.7), (31.4, 239, 0, 2.6), (31.6, 246, 0, 2.6), (29, 252, 0, 3)]]
SQUARE = (13.4, 134.8, 9.4)
HEART, RING, LAWN_TREE, ORCHARD_, BASIN = (0., -2., 6.), (2.6, 54., 6.4), (0., 88., 3.2), (13., 171.9, 5.6), (1.9, 65., 1.9)
ROUND = [HEART, RING, LAWN_TREE, ORCHARD_, BASIN, (18., 71.8, 3.4), (10.6, 105.4, 2.6), (28., 253.6, 5.)]
def paved_field(x, z):
    w = trail(x, z, [curve(p) for p in PAVE])[0]
    for cx, cz, r in ROUND:
        w = np.maximum(w, r - np.hypot(x - cx, z - cz))
    w = np.maximum(w, 10.6 - (np.abs(x - 13.4) ** 4 + (np.abs(z - 134.6) / 1.12) ** 4) ** .25)
    return w + .35 * rough(x, z, 4, 671, 2)
_key = ROOT / "__pycache__" / (hashlib.sha1((ROOT / "land.py").read_bytes() + (ROOT.parent / "landkit.py").read_bytes()).hexdigest()[:12] + ".npz")
if _key.exists():
    INSIDE, PATH, GROUND, BEDS = (np.load(_key)[k] for k in ("inside", "path", "ground", "beds"))
else:
    INSIDE, PATH = on_land(near.x, near.z)
    GROUND, BEDS = height(near.x.ravel(), near.z.ravel()).reshape(near.x.shape), beds(rise(near.x, near.z), near.x, near.z)
    _key.parent.mkdir(exist_ok=True)
    np.savez_compressed(_key, inside=INSIDE, path=PATH, ground=GROUND, beds=BEDS)
PAVED = paved_field(near.x, near.z)
PATCH, FINE = rough(near.x, near.z, 6, 673), rough(near.x, near.z, 1.4, 677, 2)
LEVELS_ = np.full(near.x.shape, -99.)                                   # the height of the water over a place, if it has any
for _line, _ in WATERS:
    _w, _level = trail(near.x, near.z, [_line])
    LEVELS_ = np.where((_w > -1.4) & (GROUND < _level + .02), np.maximum(LEVELS_, _level), LEVELS_)
at_ = lambda field: (lambda x, z: near.at(field, x, z))
inside_at, path_at, ground_at, patch_at, fine_at, paved_at = (at_(f) for f in (INSIDE, PATH, GROUND, PATCH, FINE, PAVED))
def wet(x, z, by=0.):
    i, k = int(round((x - near.x0) / near.step)), int(round((z - near.z0) / near.step))
    n = max(0, int(by / near.step))
    return bool((LEVELS_[max(0, k - n):k + n + 1, max(0, i - n):i + n + 1] > -50).any())
off_mill = lambda x, z: math.hypot(x - MILL[0], z - MILL[1])
free = lambda x, z, by=0.: off_mill(x, z) > 15.6 + by

# ---- colours ----------------------------------------------------------------------------------------------------------------

MASONRY = [lin(h) for h in ("d8c7b0", "c9b7a4", "e3d4bd", "bcab9c", "d0bfa9")]
PAVERS = [lin(h) for h in ("dccbb4", "cdbca8", "e6d8c2", "c2b2a2", "d6c5b2")]
CRAG_ = [lin(h) for h in ("b7a6a2", "c5b3a8", "a4949c", "d0bfb0", "ad9ca0")]
MEADOW, MEADOW_DARK, MEADOW_LIT = lin("93a556"), lin("728a4e"), lin("b9c06a")
LAWN, LAWN_LIT = lin("8fae58"), lin("adc56c")
EARTH, SAND, SILT = lin("b89f80"), lin("dfcba4"), lin("7d728c")
MOSS_, MOSS_LIT_ = lin("7f9148"), lin("a3b05c")
WHITE_ = [lin(h) for h in ("fbf4ee", "f4e6e6", "fffaf4", "ecd8de")]
ROSE_ = [lin(h) for h in ("f59db4", "f7b3c4", "ee8aa8", "fbcfd8", "f4a6bd")]
LILAC = [lin(h) for h in ("a98bd8", "8f74c8", "c3a8ea")]
LEAVES = [lin(h) for h in ("6d8a42", "82a04c", "587538")]
PEAR_ = [lin(h) for h in ("e3c257", "d6ad48", "efd67c")]
TRUNK = [lin(h) for h in ("6a4a40", "573b38", "77574a")]
TIMBERS = [lin(h) for h in ("7d5a42", "6d4c38", "8c674c", "5f4232")]
PLANK = [lin(h) for h in ("a37e5c", "936f50", "b38d69", "8a664a")]
PLASTER = [lin(h) for h in ("f3e6cc", "ead9bd", "f8efdb", "e6d2ba")]
TERRA = [lin(h) for h in ("c4714f", "b56247", "d08260", "a9583f")]
BLUE = [lin(h) for h in ("5f86a8", "4f7596", "7098b6")]
OCHRE, OCHRE_DARK, LINEN, CREAM_ = lin("e0a53a"), lin("c78a2c"), lin("f6ecdc"), lin("f3e3c0")
CRUST = lin("cf9250")
AIR = lin("ab9ad6")
def aired(c, x, z):
    d = math.hypot(x, z - 110)
    return c.lerp(AIR, .92 * (1 - math.exp(-max(0, d - 165) / 190)))
settle(inside_at=inside_at, path_at=path_at, ground_at=ground_at, patch_at=patch_at, fine_at=fine_at, built_at=paved_at, free=free, aired=aired, near=near,
       cliffs=cliffs, stones=stones, plants=plants, lights=glows, far=far, clouds=clouds,
       CRAG=CRAG_, WARM=lin("d3bba6"), DEEP=lin("77668c"), SNOW=MOSS_LIT_, SNOW_BLUE=MOSS_,
       PACKED=EARTH, GROUT=EARTH, MIST=lin("b9a2e0"), PAVE=PAVERS, MASON=MASONRY, TILE=TERRA, GOLD=lin("c49a45"), GOLD_LIT=lin("ecca7c"), LAMP=lin("ffd58a"))
GOLD_, GOLD_LIT_ = highland.GOLD, highland.GOLD_LIT
bedrock, distant = highland.bedrock, highland.distant
def rock_at(x, y, z, bit=0.):
    """The hill's rock lies in broad beds, some paler, darker and more violet the deeper it goes."""
    patch = patch_at(x, z)
    layer = y / 1.1 + patch * .5 + .35 * noise.noise(V((x * .18, y * .4, z * .18)))
    k, t = int(math.floor(layer)), layer - math.floor(layer)
    c = CRAG_[(k * 3) % 5].lerp(CRAG_[(k * 3 + 3) % 5], clamp((t - .8) / .2)) * (1.05 - .2 * clamp(1 - t * 3.2))
    c = c.lerp(highland.WARM, clamp(patch * .8 - .05 + bit * .25, 0, .5))
    return c.lerp(highland.DEEP, clamp(.4 * noise.noise(V((x * .5, y * .35, z * .5))) + clamp((-1 - y) / 12) * .6, 0, .7))
settle(rock_at=rock_at)
rows_ = lambda n: np.linspace(0, 1, n)

# ---- what the camera must see -------------------------------------------------------------------------------------------------
# It looks north, 29 degrees down, from 18 m south of the party: whatever stands higher than that line hides somebody.

_sx, _sz = np.meshgrid(np.arange(-24, 40, 1.), np.arange(-14, 262, 1.))
_in, _y = on_land(_sx, _sz)
_court = np.hypot(_sx - MILL[0], _sz - MILL[1]) < MILL_FLOOR
_keep = (_in > .5) | _court
SEEN, SEEN_Y = np.stack([_sx[_keep], _sz[_keep]], -1), np.where(_court, 0, _y)[_keep]
def veils(x, z, half, top, deep=0.):
    """How many square metres of the way something this wide and high hides."""
    back = SEEN[:, 1] - z - deep
    return int(((np.abs(SEEN[:, 0] - x) < half + .5) & (back > 0) & (back < 20.5) & (SEEN_Y + 1. + .554 * back < top)).sum())
highland.hides = lambda x, z, top, inside_at=None: veils(x, z, .8, top) > 0

# ---- the ground ---------------------------------------------------------------------------------------------------------------

def lay_ground():
    fine = 1.2 if FAST else .6
    xs = spread((WEST, -60, 2.2), (-60, -27.6, 1.2), (-27.6, 40.8, fine), (40.8, 64.8, 1.2), (64.8, EAST, 2.2))
    zs = spread((SOUTH, -36, 2), (-36, -17, 1.), (-17, 262, fine), (262, NORTH + 2, 1.5))
    x, z = np.meshgrid(xs, zs)
    inside, _ = on_land(x, z)
    step = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    loose, rng = np.where(inside < -.8, .3, 0) * step, np.random.default_rng(8)
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    y, (inside, _) = height(x.ravel(), z.ravel()).reshape(x.shape), on_land(x, z)
    ring = RING[2] - np.hypot(x - RING[0], z - RING[1])
    lawns = np.maximum.reduce([room(x, z, n) for n in ("waking", "herbs", "ring", "water", "tree", "orchard")])
    points = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())]
    n, m, faces, colors = len(xs), len(zs), [], []
    def paint(k, i, up, tone):
        px, py, pz, w = float(x[k, i]), float(y[k, i]), float(z[k, i]), float(inside[k, i])
        bit, patch = fine_at(px, pz), patch_at(px, pz)
        if wet(px, pz) and w < .3 or w > -.2 and py < -3.6:
            return SILT.lerp(EARTH, clamp(.45 + patch * .6 + bit * .2)) * tone
        c = MEADOW.lerp(MEADOW_DARK, clamp(.4 + patch * .85 - bit * .3)).lerp(MEADOW_LIT, clamp(-patch * 1.3 - .2, 0, .75))
        if lawns[k, i] > -.4:
            c = c.lerp(LAWN.lerp(LAWN_LIT, clamp(.5 - patch * .7 + bit * .15)), clamp(lawns[k, i] + .4) * .85)
        bloom = clamp(2.4 * (noise.noise(V((px * .5, 4, pz * .5))) + noise.noise(V((px * .06, 8, pz * .06))) - .5), 0, .5)
        c = c.lerp(ROSE_[3] if pz > 118 else WHITE_[1], bloom * (-14 < w < 0))
        if py < -2 and w < -.2:                                         # the deep: moss and violet earth
            c = c.lerp(lin("6f6a86"), clamp((-2 - py) * .1 + patch * .25, 0, .72))
        if up < .74 and w < .1:
            c = rock_at(px, py, pz, bit).lerp(MOSS_, clamp(.5 * noise.noise(V((px * .2, py * .3, pz * .2))) + (up - .5), 0, .5))
            return c * tone
        if ring[k, i] > -.5:
            c = c.lerp(SAND.lerp(EARTH, clamp(.15 + patch * .5 + bit * .2, 0, .5)), clamp(ring[k, i] * 2 + .8))
        elif w > -.4:
            sod = .5 * bit + .4 * noise.noise(V((px * .3, 6, pz * .3)))
            c = c.lerp(EARTH.lerp(SAND, clamp(.3 - patch)), clamp((paved_at(px, pz) + .35 - sod) * 1.3, 0, .92))
        return c * (.8 + .2 * tone if w > .3 else tone)
    for k in range(m - 1):
        for i in range(n - 1):
            ring_ = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            flat = abs(y[ring_[0]] - y[ring_[2]]) <= abs(y[ring_[1]] - y[ring_[3]])
            for tri in ((0, 1, 2), (0, 2, 3)) if flat else ((0, 1, 3), (1, 2, 3)):
                q = [ring_[t] for t in tri]
                a, b, c = (points[p[0] * n + p[1]] for p in q)
                normal = (b - a).cross(c - a).normalized()
                tone = .82 + .18 * max(0, normal.dot(SUN)) + random.uniform(-.022, .022) * (1 if normal.y > .7 else 2.2)
                faces.append([p[0] * n + p[1] for p in q])
                colors.append([paint(*p, normal.y, tone) for p in q])
    ground.add(points, faces, colors)
lay_ground()

gx, gz = np.arange(-26, 42, .25), np.arange(-18, 264, .25)
EDGE = contour(on_land(*np.meshgrid(gx, gz))[0] + .06, gx, gz)
for a, b in EDGE:
    if off_mill((a[0] + b[0]) / 2, (a[1] + b[1]) / 2) < MILL_FLOOR + .1:
        continue                                                       # the court has walls of its own
    low = min(path_at(*a), path_at(*b))
    points = [V((p[0], low + h, p[1])) for p in (a, b) for h in (-1.4, 4.4)]
    # Solid from both sides, each with points of its own: of two faces on the same points Blender keeps only one.
    rail.add(points, [[0, 1, 3, 2]], [WHITE])
    rail.add(points, [[2, 3, 1, 0]], [WHITE])

def chains():
    """The rim of the walkable land as long lines instead of single pieces."""
    key = lambda p: (round(p[0] * 50), round(p[1] * 50))
    ends, used, out = {}, set(), []
    for i, (a, b) in enumerate(EDGE):
        for p in (a, b):
            ends.setdefault(key(p), []).append(i)
    for i in range(len(EDGE)):
        if i in used:
            continue
        used.add(i)
        line = list(EDGE[i])
        for end in (True, False):
            while True:
                tip = line[-1] if end else line[0]
                more = [j for j in ends[key(tip)] if j not in used]
                if not more:
                    break
                used.add(more[0])
                a, b = EDGE[more[0]]
                nxt = b if key(a) == key(tip) else a
                line = line + [nxt] if end else [nxt] + line
        if len(line) > 12:
            out.append(line[::2] + [line[-1]])
    return out
CHAINS = chains()

# ---- rock ----------------------------------------------------------------------------------------------------------------------

on_wall = lambda x, z: ground_at(x, z) > .8 and float(orchard(np.array(x, float), np.array(z, float))) > .5 and -60 < x < 60 and off_mill(x, z) > 26

def rocks():
    gz_, gx_ = np.gradient(GROUND, near.step)
    steep, count, level = np.hypot(gx_, gz_), 0, -15.
    while level < 24:
        bed_, here = random.uniform(1.7, 2.6), []
        for a, b in contour(GROUND[::2, ::2] - level, near.x[0, ::2], near.z[::2, 0]):
            x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
            if not (-60 < x < 66 and -34 < z < NORTH - 4) or random.random() < .3 or not free(x, z, 2):
                continue
            i, k = int((x - near.x0) / near.step), int((z - near.z0) / near.step)
            s = steep[k, i]
            if s < 1. or gz_[k, i] < -.5 * s or on_wall(x, z) or wet(x, z, .8) and level > -5 or inside_at(x, z) > -1.6 and 98 < z < 119 and x > 1:
                continue
            w = random.choice((random.uniform(1.4, 2.4), random.uniform(2.2, 3.4), random.uniform(3., 4.4)))
            if any(abs(x - p) < 5 and math.hypot(x - p, z - q) < (w + r) * .48 for p, q, r in here) or noise.noise(V((x * .15, level, z * .15))) > .24:
                continue
            nx, nz = -gx_[k, i] / s, -gz_[k, i] / s
            deep, tall = random.uniform(1.5, 2.6), bed_ * random.uniform(1.05, 1.4)
            back = deep * .5 - random.uniform(.1, .6)
            cx, cz, cy = x - nx * back, z - nz * back, level + bed_ * .45 + random.uniform(-.4, .3)
            on = [(cx - nz * w * e + nx * deep * f, cz + nx * w * e + nz * deep * f) for e in (-.5, 0, .5) for f in (-.5, 0, .5)]
            if any(inside_at(*q) > -.35 and cy + tall * .56 > path_at(*q) - .4 for q in on) or veils(cx, cz, w / 2, cy + tall / 2):
                continue
            here.append((x, z, w)); count += 1
            rock((cx, cy, cz), (w, tall, deep), degrees(math.atan2(nx, nz)) + random.uniform(-10, 10), random.uniform(-5, 4), random.uniform(-4, 4), n=random.choice((16, 20)), bevel=.07 if inside_at(x, z) > -14 else 0)
        level += bed_ * .8
    placed, tries = 0, 0
    while placed < 190 and tries < 30000:
        tries += 1
        x, z = random.uniform(-34, 46), random.uniform(-28, 262)
        h, r = ground_at(x, z), random.uniform(.25, .7) if random.random() < .8 else random.uniform(.9, 1.5)
        if inside_at(x, z) > -r - .5 or inside_at(x, z) < -16 or not free(x, z, 1) or veils(x, z, r, h + r * 1.2) or max(abs(ground_at(x + 1, z) - h), abs(ground_at(x, z + 1) - h)) > 1.1:
            continue
        rock((x, h + r * .22, z), (r * 2, r * random.uniform(1.1, 1.7), r * random.uniform(1.4, 2)), random.uniform(0, 180), random.uniform(-14, 14), random.uniform(-14, 14), n=11, bevel=.05)
        placed += 1
    for _ in range(60):                                                # stones the brook has rounded, along its edges
        x, z, r = random.uniform(-22, 2), random.uniform(104, 118), random.uniform(.25, .6)
        if -2 < inside_at(x, z) < .2 and ground_at(x, z) < -2.6:
            rock((x, ground_at(x, z) + r * .2, z), (r * 2.2, r * 1.3, r * 1.8), random.uniform(0, 180), n=13, bevel=.08)
    print("[land] slabs", count, "boulders", placed)
rocks()

def dry_walls():
    """The terraces' walls: courses of field stone where the ground steps."""
    many = 0
    for level in range(-1, 16):
        for (a, b) in contour(BEDS[::2, ::2] - level - .93, near.x[0, ::2], near.z[::2, 0]):
            x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
            if not -46 < x < 52 or not -30 < z < 256 or not on_wall(x, z) or not -26 < inside_at(x, z) < -1.6 or wet(x, z, 1.) or random.random() < .3:
                continue
            gx1, gz1 = ground_at(x + .9, z) - ground_at(x - .9, z), ground_at(x, z + .9) - ground_at(x, z - .9)
            s = math.hypot(gx1, gz1)
            if s < 1. or gz1 < -.35 * s:
                continue
            nx, nz = -gx1 / s, -gz1 / s
            foot, top = ground_at(x + nx * .9, z + nz * .9), ground_at(x - nx * .8, z - nz * .8)
            y = foot - .1
            while y < min(top + .2, foot + 2.4):
                tall, w = random.uniform(.42, .66), random.uniform(.8, 1.3)
                out = .34 - .1 * (y - foot)
                p, q = x + nx * out + nz * random.uniform(-.2, .2), z + nz * out - nx * random.uniform(-.2, .2)
                if inside_at(p, q) < -.6 and not veils(p, q, w / 2, y + tall):
                    stone(stones, (p, y + tall / 2, q), (w, tall, .7), degrees(math.atan2(nx, nz)) + random.uniform(-5, 5), rough=.09, chips=0, tint=random.choice(MASONRY).lerp(CRAG_[2], random.uniform(.1, .5)), bevel=0, ao=.3, moss=.35)
                    many += 1
                y += tall
    print("[land] wall stones", many)
dry_walls()

# ---- water ----------------------------------------------------------------------------------------------------------------------

def stream(line, foamy=0., speed=.5, more=1.2):
    """A ribbon of water along a line: vertex red is foam, green how fast it runs; uvs are metres."""
    points, faces, colors, uvs, along, n = [], [], [], [], 0., 9
    for k, p in enumerate(line):
        q, r = line[min(k + 1, len(line) - 1)], line[max(k - 1, 0)]
        d = V((q[0] - r[0], 0, q[1] - r[1])).normalized()
        if k:
            along += math.hypot(p[0] - line[k - 1][0], p[1] - line[k - 1][1])
        for i in range(n):
            e = (i / (n - 1) * 2 - 1) * (p[3] + more)
            points.append(V((p[0] - d.z * e, p[2], p[1] + d.x * e))); uvs.append((e, along))
    for k in range(len(line) - 1):
        for i in range(n - 1):
            f = [k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1]
            a, b, c = (points[j] for j in f[:3])
            if (b - a).cross(c - a).y < 0:
                f = f[::-1]
            rim_ = lambda j: clamp(.5 - 1.3 * abs(points[j].y - ground_at(clamp(points[j].x, WEST + 1, EAST - 1), clamp(points[j].z, SOUTH + 1, NORTH))), 0, .5)
            faces.append(f); colors.append([V((clamp(foamy + rim_(j)), speed, 0)) for j in f])
    water.add(points, faces, colors, uvs)
stream(FLOW, 0., .5, 2.6); stream(FEED, .15, .9, .7); stream(STREAM, .04, .5, 2.6)
def waterfall():
    """The brook comes over a lip of rock in three strands and breaks on the stones below."""
    x0, z0 = FALL
    top, foot = SPRING[-1][2] + .05, BROOK_Y + .1
    for off, wide, out in ((0, 2.9, 1.9), (-2.3, .9, 1.3), (2.2, 1.1, 1.5)):
        rows = []
        for t in rows_(9):
            y = top + (foot - top) * (t + .16 * sin(2 * pi * t) * (t < .5) + .05 * sin(2 * pi * t))
            rows.append([V((x0 - 2.9 + out * (1.1 * t + .5 * float(smooth(.42, .56, t))) + .1 * sin(e * 5 + off), y, z0 + 1.2 + off * .9 - 1.4 * t + (e - .5) * wide * (1 + .25 * t))) for e in rows_(6)])
        n, pts, fs, cs = 6, [p for r in rows for p in r], [], []
        for k in range(8):
            for i in range(n - 1):
                f = [k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1]
                for q in (f, f[::-1]):
                    fs.append(q); cs.append([V((.5 + .5 * (j // n) / 8, 1., 0)) for j in q])
        falls.add(pts, fs, cs, [(p.z, -p.y) for p in pts])
    for _ in range(26):
        a, r = random.uniform(0, 6.3), random.uniform(0, 1.9)
        lump(clouds, (x0 + 1.2 + cos(a) * r, foot + random.uniform(0, .25), z0 + sin(a) * r * 1.2), random.uniform(.2, .5), lin("eef0fb"), squash=.5, n=9, bevel=0, ao=.1, jitter=.02)
    for s in (-1, 1):
        for k in range(4):
            rock((x0 - 2.7 + random.uniform(-.4, .4), foot + 1 + k * 2.2, z0 + .8 + s * (3.2 + random.uniform(-.3, .5))), (2.4, 2.7, 2.2), random.uniform(0, 90), n=15)
    PLACES["fall"] = three(x0, foot, z0)
waterfall()

# ---- roads ----------------------------------------------------------------------------------------------------------------------

for nodes in PAVE:
    line = curve(nodes, 1.6)
    for k in range(len(line) - 2):
        a, b, c = line[k], line[k + 1], line[k + 2]
        if any(math.hypot(b[0] - cx, b[1] - cz) < r - .6 for cx, cz, r in ROUND) or abs(b[0] - SQUARE[0]) < 9 and abs(b[1] - SQUARE[1]) < 10:
            continue
        road([beside(a, b, a[3] * 1.02, 1), beside(b, c, b[3] * 1.02, 1), beside(b, c, b[3] * 1.02, -1), beside(a, b, a[3] * 1.02, -1)], math.atan2(b[1] - a[1], b[0] - a[0]), (.4, 1.5), -.26)
road([(13.4 + math.copysign(abs(cos(t)) ** .5, cos(t)) * 10.7, 134.6 + math.copysign(abs(sin(t)) ** .5, sin(t)) * 12) for t in np.linspace(0, 2 * pi, 49)[:-1]], .2, (.7, 2.2), -.3)
def round_floor(c, y, bands, moss=.05, gilt=()):
    ring_floor(c[0], c[1], y, c[2], PAVERS, bands, MOSS_, moss)
    for r in gilt:
        inlaid(c[0], c[1], y, r, gaps=.3)
round_floor(HEART, 0, ((3., .45), (5.4, .5)), .12, (3.02, 3.44))
round_floor(LAWN_TREE, 0, ((2.6, .5),), .2)
round_floor(ORCHARD_, 0, ((2.4, .45), (5., .5)), .15)
round_floor((18., 71.8, 3.5), BELVEDERE_Y, ((2., .4),), .05, (2.02,)); round_floor((10.6, 105.4, 2.7), 0, ((1.6, .4),), .05); round_floor((28., 253.6, 5.), PASS_Y, ((2.6, .45),), .1, (2.62, 3.04))
# The training ring: sand inside a rim of long stones, with four stones to stand on.
for k in range(34):
    a = 2 * pi * k / 34
    stone(stones, (RING[0] + cos(a) * RING[2], -.06, RING[1] + sin(a) * RING[2]), (1.14, .22, .5), 90 - degrees(a), rough=.03, chips=1, tint=random.choice(MASONRY), bevel=.04, ao=.1)
for k in range(4):
    a = pi / 4 + k * pi / 2
    stone(stones, (RING[0] + cos(a) * 3.6, -.03, RING[1] + sin(a) * 3.6), (.8, .12, .8), 45, rough=.03, chips=1, tint=MASONRY[2], bevel=.03)
steps(STAIR); steps([(9.4, 71., .1, 2.2), (13.4, 71.8, 1.6, 2.1), (14.2, 71.8, 1.7, 2.1)], .5)
steps([(1.4, 13, .3, 3.2), (3.6, 16, 1., 3.3)], .62, (1., 2.)); steps([(4.4, 20.4, 1.05, 3.2), (2.4, 23.4, 0, 3.2)], .62, (1., 2.))

# ---- walls ----------------------------------------------------------------------------------------------------------------------

ZONES = [  # z from, to, how high the wall is in the south, at the sides, in the north; how broken (0 whole to 1 gone); how far down it is built up
    (-16, 9.5, .35, 1.5, 2.6, .34, 2.6), (9.5, 25, .4, .7, .9, .62, 1.2), (25, 32.2, .5, 1.9, 2., .08, 2.), (32.2, 44.4, .5, 1.75, 1.9, .1, 2.6), (44.4, 62.2, .5, 1.6, 1.9, .16, 2.6), (62.2, 80.1, .5, 1.9, 1.9, .06, 2.6), (80.1, 97, .4, .9, .6, .55, 1.6),
    (97, 119.4, .62, .62, .62, .3, 7.), (119.4, 149.2, .5, 1.5, 1.6, .16, 2.4), (149.2, 161, .45, .8, .8, .45, 1.6), (161, 182.4, .45, 1.1, 1.7, .3, 2.), (182.4, 196, .4, .6, .6, .6, 1.4), (196, 226, 0, 0, 0, 1., 0.), (226, 270, .5, .6, .7, .5, 3.4)]
def wall_wanted(x, z, ox, oz):
    south, side, north, broken, deep = next((q[2:] for q in ZONES if q[0] <= z < q[1]), (0, 0, 0, 1, 0))
    if 97 < z < 119.4 and path_at(x, z) < -.4:
        return 0., 0., 1.                                              # the brook's edges are nature's
    tall = side + (north - side) * clamp(oz * 1.5) if oz > 0 else side + (south - side) * clamp(-oz * 1.5)
    ruin = clamp((noise.noise(V((x * .16, 3, z * .16))) + .5 * noise.noise(V((x * .5, 5, z * .5)))) * 1.6 + broken * 2 - .62)
    return tall * (1 - ruin), deep, ruin
COURSE = .5
def rim(line):
    """A wall along the edge of the way: built up from below where the land falls, standing over it as high as it may."""
    pts = [V((p[0], 0, p[1])) for p in line]
    lengths = np.cumsum([0] + [(b - a).length for a, b in zip(pts, pts[1:])])
    total, spots = lengths[-1], []
    for s in np.arange(0, total + .01, .35):                             # what the wall is like, step by step
        i = max(0, min(int(np.searchsorted(lengths, s, "right")) - 1, len(pts) - 2))
        a, b = pts[i], pts[i + 1]
        p, d = a.lerp(b, (s - lengths[i]) / max(lengths[i + 1] - lengths[i], 1e-6)), (b - a).normalized()
        ox, oz = outward(p.x, p.z)
        if not free(p.x, p.z, -1.2) or inside_at(p.x + ox * 1.2, p.z + oz * 1.2) > -.4:
            spots.append(None)
            continue
        level = path_at(p.x - ox * .3, p.z - oz * .3)
        tall, deep, ruin = wall_wanted(p.x, p.z, ox, oz)
        beyond = min(ground_at(p.x + ox * r, p.z + oz * r) for r in (.9, 1.7))
        cx, cz = p.x + ox * .42, p.z + oz * .42
        while tall > .3 and veils(cx, cz, .5, level + tall + .1) > 1:
            tall -= .25
        foot = max(beyond, level - deep) if beyond < level - .3 else level
        spots.append(None if tall < .2 and foot > level - .5 else (cx, cz, ox, oz, level, tall, foot, ruin, degrees(math.atan2(d.x, d.z)) + 90, beyond, d))
    count, known = 0, [q for q in spots if q]
    if not known:
        return 0
    at = lambda s: spots[int(clamp(round(s / .35), 0, len(spots) - 1))]
    for course in range(int(min((q[6] - q[4]) for q in known) / COURSE) - 1, int(max(q[5] for q in known) / COURSE) + 1):
        s = random.uniform(-.7, 0)
        while s < total:
            wide = random.uniform(.75, 1.45)
            q = at(s + wide / 2)
            s += wide
            if not q or s - wide * .4 > total or s < wide * .4:
                continue
            cx, cz, ox, oz, level, tall, foot, ruin, yaw, beyond, d = q
            low, top = course * COURSE, tall
            high = min(COURSE, top - low)
            if level + low + COURSE < foot + .05 or high < .16:
                continue
            seen, lean = low > -.3, max(0, -low) * .09
            stone(stones, (cx + ox * lean, level + low + high / 2, cz + oz * lean), (wide * .985, high * .99, .56 if seen else .8), yaw + random.uniform(-1.2, 1.2), rough=.035, chips=random.choice((0, 1, 1, 2)) if seen else 0,
                  tint=random.choice(MASONRY).lerp(highland.DEEP, clamp(-low * .05, 0, .35)), bevel=.04 if seen else 0, ao=.16, moss=.3 if low < .2 else .08)
            count += 1
            if top - low <= COURSE + .16:                               # its top: a coping where it is whole, and what fell where it is not
                if ruin < .35 and tall > .3:
                    stone(stones, (cx, level + top + .05, cz), (wide * 1.02, .13, .72), yaw, rough=.025, chips=1, tint=MASONRY[2] * random.uniform(.94, 1.03), bevel=.035, ao=.05, moss=.12)
                elif ruin > .4 and random.random() < .3:
                    r = random.uniform(.24, .42)
                    stone(stones, (cx + ox * random.uniform(.6, 1.4), beyond + r * .4, cz + oz * random.uniform(.6, 1.4)), (r * 2.2, r * 1.4, r * 1.6), random.uniform(0, 180), rough=.06, chips=2, tint=random.choice(MASONRY), bevel=.04, moss=.4)
                if tall > 1.2 and random.random() < .2:                    # ivy over the top
                    for _ in range(6):
                        lump(plants, (cx - ox * .28 + random.uniform(-.6, .6) * d.x, level + top - random.uniform(0, tall * .75), cz - oz * .28 + random.uniform(-.6, .6) * d.z), random.uniform(.18, .32), random.choice(LEAVES), squash=.8, n=8, bevel=0, ao=.35)
    return count
print("[land] stones in the walls", sum(rim(line) for line in CHAINS))

def pier(x, z, tall, y=0., w=.86, ball=True):
    """A gate's pier: courses, a cap, and a stone ball."""
    k = y - .3
    while k < y + tall - .05:
        high = min(.56, y + tall - k)
        foot = .16 if k < y + .2 else 0
        stone(stones, (x, k + high / 2, z), (w + foot, high * .99, w + foot), random.uniform(-1, 1), rough=.03, chips=random.choice((1, 1, 2)), tint=random.choice(MASONRY), bevel=.05, ao=.14, moss=.2)
        k += high
    stone(stones, (x, y + tall + .08, z), (w + .3, .2, w + .3), rough=.02, chips=1, tint=MASONRY[2], bevel=.05)
    if ball:
        lump(stones, (x, y + tall + .5, z), .4, MASONRY[2], squash=1, n=26, bevel=0, ao=.25)
    block(x, y - .2, z, w + .1, tall + .4, w + .1)
for name, half in (("gate", 3.05), ("one", 3.), ("two", 3.), ("three", 3.), ("village", 2.2), ("echo", 2.6)):
    x, z = GATES[name]
    for s in (-1, 1):
        pier(x + s * (half + .5), z, {"gate": 2.5, "village": 2.9, "echo": 2.9}.get(name, 2.3))
    PLACES["gates"][name] = {"at": three(x, path_at(x, z), z), "width": round(half * 2, 2)}
for name in ("orchard in", "orchard out"):
    x, z = GATES[name]
    xs_ = [q for q in np.arange(x - 9, x + 9, .1) if inside_at(q, z) > 0]
    PLACES["gates"][name] = {"at": three((xs_[0] + xs_[-1]) / 2, path_at(x, z), z), "width": round(float(xs_[-1] - xs_[0]), 2)}
    for q, s in ((xs_[0], -1), (xs_[-1], 1)):
        pier(q + s * .5, z, 2.1, path_at(x, z))
for s in (-1, 1):                                                      # the garden's own gate, long broken on one side
    pier(s * 5., 9.6, 3.4 if s < 0 else 1.7, w=1.1, ball=False)
for i in range(5):                                                      # five stones of its arch still hold
    t = pi * (i + .5) / 13
    stone(stones, (-cos(t) * 4.9, 3.5 + sin(t) * 2.6, 9.6), (.72, .98, .95), roll=-(90 - degrees(t)), rough=.04, chips=1, tint=random.choice(MASONRY), bevel=.05, moss=.2)
for x, z, r in ((5.9, 11., .5), (6.6, 9., .42), (4.6, 11.8, .34)):
    stone(stones, (x, ground_at(x, z) + r * .5, z), (r * 2.2, r * 1.4, r * 1.7), random.uniform(0, 180), rough=.05, chips=2, tint=random.choice(MASONRY), bevel=.05, moss=.4)

# ---- houses --------------------------------------------------------------------------------------------------------------------

GLASS, GLASS_LIT = lin("4a5068"), lin("ffdf9c")
def window(m, x, y, z, w, h, blue, lit=False, flowers=True):
    """A window that faces the camera, with shutters and a box of flowers."""
    box(glows if lit and m is stones else m, (x, y, z - .02), (w, h, .1), tint=GLASS_LIT if lit else GLASS, bevel=0, ao=.2, jitter=.03)
    box(m, (x, y, z - .08), (.06, h, .05), tint=CREAM_, bevel=0, ao=0); box(m, (x, y + h * .1, z - .08), (w, .06, .05), tint=CREAM_, bevel=0, ao=0)
    box(m, (x, y + h / 2 + .08, z - .07), (w + .3, .15, .2), tint=MASONRY[2], bevel=.02, ao=0); box(m, (x, y - h / 2 - .06, z - .1), (w + .3, .12, .28), tint=MASONRY[2], bevel=.02, ao=0)
    for sx in (-1, 1):
        box(m, (x + sx * (w / 2 + .27), y, z - .06), (.44, h + .08, .08), tint=blue * random.uniform(.94, 1.05), bevel=.02, ao=.12)
        for k in (-.26, .26):
            box(m, (x + sx * (w / 2 + .27), y + k * h, z - .11), (.36, .07, .04), tint=blue * .8, bevel=0, ao=0)
    if flowers:
        box(m, (x, y - h / 2 - .22, z - .26), (w + .1, .24, .3), tint=TIMBERS[2], bevel=.02, ao=.2)
        for k in range(5):
            lump(plants if m is stones else m, (x + (k - 2) * w * .2, y - h / 2 - .05, z - .3), random.uniform(.12, .18), random.choice(ROSE_ if k % 2 else LEAVES), squash=.8, n=7, bevel=0, ao=.3)
def tiled(m, at, w, d, tall, out=.5, gable=None):
    """A gabled roof of terracotta tiles in courses that lie over one another; its ridge runs east and west."""
    x, y, z = at[0], at[1] + .13, at[2]
    half, rows = d / 2 + out, max(5, int((d / 2 + out) / .4))
    wide, cols = w + out * 1.3, max(6, int((w + out * 1.3) / .46))
    drop = tall * out / (d / 2)
    line = lambda t: (half * (1 - t), y - drop + (tall + drop) * t - .09 * sin(pi * t))   # it sags a little, as old roofs do
    for s in (-1, 1):
        points, faces, colors = [], [], []
        for r in range(rows):
            (z0, y0), (z1, y1) = line(r / rows), line((r + 1.12) / rows if r < rows - 1 else 1.)
            for c in range(cols):
                x0, x1 = x - wide / 2 + wide * c / cols, x - wide / 2 + wide * (c + 1) / cols
                m_, tint, lift = (x0 + x1) / 2, random.choice(TERRA) * random.uniform(.9, 1.08), .075 + random.uniform(0, .02)
                k = len(points)
                points += [V((x0 + .012, y0 + lift * .45, z + s * z0)), V((m_, y0 + lift * 1.35, z + s * z0)), V((x1 - .012, y0 + lift * .45, z + s * z0)), V((x0 + .012, y1 + .02, z + s * z1)), V((m_, y1 + .055, z + s * z1)), V((x1 - .012, y1 + .02, z + s * z1)),
                           V((x0 + .012, y0 - .03, z + s * z0)), V((x1 - .012, y0 - .03, z + s * z0))]
                for f, q in (([0, 3, 4, 1], 1.02), ([1, 4, 5, 2], .93), ([6, 0, 1, 2, 7], .62)):
                    f = [k + i for i in (f if s < 0 else f[::-1])]
                    faces.append(f); colors.append(tint * q)
        m.add(points, faces, colors)
        under = [V((x + e * wide / 2, line(t)[1] - .1, z + s * line(t)[0])) for t in (0, 1) for e in (-1, 1)]
        m.add(under * 2, [[0, 1, 3, 2], [6, 7, 5, 4]], [TIMBERS[1], TIMBERS[1]])   # each side has its own points, or Blender keeps only one
        box(m, (x, line(0)[1] - .07, z + s * (half - .03)), (wide, .16, .1), tint=TIMBERS[2], bevel=.02, ao=0)
        for e in (-1, 1):                                               # barge boards
            a, b = V((x + e * (wide / 2 - .02), line(0)[1] - .02, z + s * half)), V((x + e * (wide / 2 - .02), line(1)[1] - .02, z))
            tube(m, a, b, .1, .1, TIMBERS[2], n=5, bevel=0, ao=0)
    for c in range(int(wide / .5)):
        tube(m, (x - wide / 2 + c * .5, y + tall + .08, z), (x - wide / 2 + c * .5 + .54, y + tall + .1, z), .17, .14, random.choice(TERRA), n=8, bevel=0, ao=0)
    for e in (-1, 1):
        hull(m, [V((x + e * (w / 2 - i * .3), y + h, z + q)) for i in (0, 1) for h, q in ((-.05, -d / 2 + .05), (-.05, d / 2 - .05), (tall - .12, 0))], gable or PLASTER[0], bevel=0, ao=.08, jitter=.01)

def cottage(x, z, w, d, h, floors=1, y=None, lit=.3, blue=None):
    """A cream house with blue shutters under terracotta, on a foot of field stone. Its front looks at the camera."""
    m, blue = stones, blue or random.choice(BLUE)
    corners = [ground_at(x + sx * w / 2, z + sz * d / 2) for sx in (-1, 0, 1) for sz in (-1, 0, 1)]
    y = max(corners) + .2 if y is None else y
    level = y
    while level > min(corners) - .4:
        s, at_x = 1 + (y - level) * .012, x - w / 2 - .25
        while at_x < x + w / 2 + .1:
            long = random.uniform(.9, 1.7)
            stone(m, (min(at_x + long / 2, x + w / 2 * s), level - .3, z - d / 2 * s - .12), (long, .6, .8), rough=.05, chips=random.choice((1, 2)), tint=random.choice(MASONRY).lerp(CRAG_[1], .2), bevel=.05, ao=.2, moss=.2)
            at_x += long
        for sx in (-1, 1):
            stone(m, (x + sx * (w / 2 * s + .05), level - .3, z), (.7, .6, d * s + .3), rough=.04, chips=1, tint=random.choice(MASONRY).lerp(CRAG_[1], .2), bevel=.05, ao=.2)
        level -= .58
    base, tint = y, random.choice(PLASTER)
    for k in range(floors):
        box(m, (x, base + h / 2, z), (w, h, d), tint=tint, bevel=.04, ao=.16, jitter=.015)
        for sx in (-1, 1):                                               # quoins
            for j in range(int(h / .5)):
                box(m, (x + sx * (w / 2 - .12 - .07 * (j % 2)), base + .25 + j * .5, z - d / 2 + .02), (.34 + .14 * (j % 2), .46, .16), tint=random.choice(MASONRY), bevel=.02, ao=0)
        if k:
            box(m, (x, base, z - d / 2 - .03), (w + .06, .18, .14), tint=TIMBERS[2], bevel=.02, ao=0)
        n = max(2, int(w / 2.1))
        door = random.randrange(n) if k == 0 else -1
        for i in range(n):
            cx = x - w / 2 + (i + .5) * w / n
            if i == door:
                box(m, (cx, base + h * .4, z - d / 2 - .03), (1.05, h * .8, .12), tint=blue, bevel=.03, ao=.3)
                box(m, (cx, base + h * .83, z - d / 2 - .08), (1.4, .18, .26), tint=MASONRY[2], bevel=.02, ao=0)
                box(m, (cx, base + .02, z - d / 2 - .4), (1.4, .2, .7), tint=MASONRY[2], bevel=.03, ao=.1)
                lump(m, (cx + .34, base + h * .4, z - d / 2 - .12), .06, GOLD_, squash=1, n=7, bevel=0, ao=0)
            else:
                window(m, cx, base + h * .55, z - d / 2, .72, h * .38, blue, random.random() < lit)
        base += h
    tall, side = min(w, d) * .5, random.choice((-1, 1))
    tiled(m, (x, base, z), w, d, tall, gable=tint)
    for k in range(3):
        stone(m, (x + side * w * .27, base + tall * .5 + k * .5, z + .2), (.62, .5, .62), rough=.03, chips=1, tint=random.choice(MASONRY), bevel=.03)
    box(m, (x + side * w * .27, base + tall * .5 + 1.35, z + .2), (.82, .14, .82), tint=TERRA[1], bevel=.03)
    return y

homes = []                                                             # x, z, width, depth, foot, roof
def settle_in(x, z, w, d, h, floors=1, y=None, name=None, most=2, **kw):
    foot = max(ground_at(x + sx * w / 2, z + sz * d / 2) for sx in (-1, 0, 1) for sz in (-1, 0, 1)) + .2 if y is None else y
    edge = max(inside_at(x + sx * (w * .5 + .4), z + sz * (d * .5 + .4)) for sx in (-1, 0, 1) for sz in (-1, 0, 1))
    top = foot + h * floors + min(w, d) * .4
    hidden = veils(x, z, w / 2, top + .6)
    # No house may stand so close behind another that its lower half is hidden by it (N019).
    behind = any(abs(x - p) < (w + s) / 2 + .6 and ((d + t) / 2 + .6 > abs(z - r) or z > r and z - r - t / 2 - d / 2 < (high - foot - h * .5) / .554 or r > z and r - z - t / 2 - d / 2 < (top - low - h * .5) / .554) for p, r, s, t, low, high in homes)
    if edge > -.3 or hidden > most or behind or wet(x, z, max(w, d) / 2 + .6) or not free(x, z, 4):
        if name:
            print("[land]", name, "does not fit: edge %.1f, hides %d, behind another %s" % (edge, hidden, behind))
        return False
    homes.append((x, z, w, d, foot, top)); note("house", x, foot, z, size=[w, d], name=name or "")
    cottage(x, z, w, d, h, floors, y, **kw)
    return True

def open_house(name, x, z, w, d, side, door, blue):
    """A house one can go into: floor and walls as one piece, and the roof with the front's upper half as another that fades. side: 1, its door
    looks east; -1, west."""
    base, top = piece("Cottage" if name == "Cottage" else name + "House"), piece(name + "Roof")
    tint, tall, gap, dz = PLASTER[0], 2.8, 1.15, door - z               # half the doorway, and where it is
    solid_ = lambda cx, cz, sx, sz, high=tall + 1: block(x + cx, -.2, z + cz, sx, high, sz)
    for i in range(int(w / .8)):                                       # boards
        box(base, (-w / 2 + .4 + i * .8, -.01, 0), (.78, .1, d - .3), tint=random.choice(PLANK), bevel=.015, ao=0)
    runs = [(0, d / 2, w, .34), (-side * w / 2, 0, .34, d)] + [(side * w / 2, (a + b) / 2, .34, b - a) for a, b in ((-d / 2, dz - gap), (dz + gap, d / 2)) if b - a > .2]
    for cx, cz, sx, sz in runs:
        box(base, (cx, tall / 2, cz), (sx, tall, sz), tint=tint, bevel=.04, ao=.16, jitter=.015); solid_(cx, cz, sx, sz)
    for e in (-1, 1):
        box(base, (side * w / 2, 1.2, dz + e * (gap + .06)), (.5, 2.4, .2), tint=TIMBERS[2], bevel=.03, ao=.1)
    box(top, (side * w / 2, tall - .24, dz), (.36, .5, 2 * gap + .3), tint=tint, bevel=.03, ao=0); box(top, (side * w / 2, 2.36, dz), (.56, .22, 2 * gap + .5), tint=TIMBERS[2], bevel=.03, ao=0)
    box(base, (0, .5, -d / 2), (w, 1.05, .34), tint=tint, bevel=.04, ao=.16, jitter=.015); solid_(0, -d / 2, w, .34)
    box(top, (0, (1.03 + tall) / 2, -d / 2), (w, tall - 1.03, .34), tint=tint, bevel=.03, ao=.05, jitter=.015)
    for cx in (-w * .25, w * .25):
        window(top, cx, 1.75, -d / 2 - .17, .8, 1., blue, flowers=False)
    for s in (-1, 1):
        for j in range(5):
            box(base if j < 2 else top, (s * (w / 2 - .1 - .07 * (j % 2)), .28 + j * .52, -d / 2 - .1), (.36 + .14 * (j % 2), .48, .2), tint=random.choice(MASONRY), bevel=.02, ao=0)
    tiled(top, (0, tall, 0), w, d, 2.3, .5, tint)
    for k in range(3):
        stone(top, (-side * w * .3, tall + 1.3 + k * .5, d * .2), (.62, .5, .62), rough=.03, chips=1, tint=random.choice(MASONRY), bevel=.03)
    tx, tz = -side * .4, -d * .22                                      # a table with bread, two stools, a bed and a hearth
    box(base, (tx, .74, tz), (1.6, .1, .9), tint=PLANK[2], bevel=.03, ao=0)
    for sx in (-.65, .65):
        box(base, (tx + sx, .37, tz), (.12, .7, .7), tint=TIMBERS[1], bevel=.02)
    lump(base, (tx - .3, .88, tz), .2, CRUST, squash=.6, n=12, bevel=0); tube(base, (tx + .35, .79, tz), (tx + .35, 1.05, tz), .09, .07, BLUE[0], n=8, bevel=.01)
    for sx in (-1.2, 1.2):
        tube(base, (tx + sx, 0, tz), (tx + sx, .44, tz), .2, .24, TIMBERS[2], n=9, bevel=.02)
    bx = -side * (w / 2 - .9)
    box(base, (bx, .3, d * .22), (1.3, .4, 2.1), tint=TIMBERS[2], bevel=.03); box(base, (bx, .54, d * .22), (1.2, .2, 2.), tint=LINEN, bevel=.06, ao=.1); box(base, (bx, .6, d * .1), (1.24, .16, 1.3), tint=blue, bevel=.05, ao=.1); box(base, (bx, .68, d * .22 + .78), (.8, .18, .4), tint=LINEN, bevel=.06, ao=0)
    hx = side * w * .2
    stone(base, (hx, .55, d / 2 - .45), (1.7, 1.2, .8), rough=.03, chips=1, tint=MASONRY[1], bevel=.05); box(base, (hx, .45, d / 2 - .86), (.9, .7, .06), tint=lin("3a2c30"), bevel=0, ao=0); stone(base, (hx, 1.9, d / 2 - .36), (1.1, 1.6, .5), rough=.03, chips=1, tint=MASONRY[0], bevel=.05)
    lump(base, (hx, .28, d / 2 - .92), .2, lin("ffbd66"), squash=.8, n=9, bevel=0, ao=0)
    solid_(tx, tz, 1.7, 1., 1.1); solid_(bx, d * .22, 1.35, 2.1, 1.); solid_(hx, d / 2 - .45, 1.75, .85, 2.8)
    PLACES["pieces"] += [{"module": m.name, "at": three(x, .03, z), "yaw": 0} for m in (base, top)]
    note("hearth", x + hx, .35, z + d / 2 - .95, house=name)
    homes.append((x, z, w, d, 0, 4.6)); note("house", x, 0, z, size=[w, d], name=name + " (open)", door=three(x + side * w / 2, 0, door))
open_house("West", 4.4, 125., 6., 6., 1, 125., BLUE[0]); open_house("Cottage", 21.6, 137., 6., 6., -1, 137., BLUE[1])
settle_in(-2.8, 133.4, 6., 5., 2.7, 2, None, "above the pear stall", 3, lit=.6)
settle_in(29.8, 128.6, 5.6, 4.8, 2.7, 1, None, "behind the baker", 3); settle_in(30.2, 146.8, 5.4, 4.8, 2.7, 1, None, "south of the lane", 3, lit=.6)
settle_in(26.2, 158.6, 5., 4.4, 2.6, 1, None, "lane", 4)
settle_in(-24, 60, 5.6, 4.8, 2.7, 1, None, "the gardener's", 4, lit=.6); settle_in(-19.5, 24, 5.6, 4.6, 2.7, 1, None, "above the road", 4)
settle_in(-24.6, 89, 5.6, 4.6, 2.7, 2, None, "above the ravine", 4); settle_in(-12.4, 171, 5.6, 4.8, 2.7, 1, None, "the orchard's", 4, lit=.6)

def mill_house(x, z):
    """The mill itself stands on the bank behind the wheel: three storeys, a hoist, and the highest roof of the valley."""
    y = cottage(x, z, 8., 6.4, 3., 3, None, lit=.7, blue=BLUE[1])
    homes.append((x, z, 8., 6.4, y, y + 11)); note("house", x, y, z, size=[8., 6.4], name="the mill")
    box(stones, (x, y + 9.4, z - 3.9), (.3, .3, 2.4), tint=TIMBERS[1], bevel=.03); tube(stones, (x, y + 9.2, z - 4.9), (x, y + 5.6, z - 4.9), .03, .03, ROPE, n=5, bevel=0); lump(stones, (x, y + 5.3, z - 4.9), .45, CREAM_, squash=1.2, n=12, bevel=0, ao=.3)
    print("[land] the mill stands at", round(y, 1), "hides", veils(x, z, 4, y + 12))
mill_house(33., 212.6)
tries = 0
while tries < 9000 and len(homes) < 24:
    tries += 1
    zone = random.choice(((-46, -22, 10, 90), (-44, -14, 122, 200), (30, 44, 120, 200), (-14, 0, 150, 200), (36, 50, 200, 250)))
    settle_in(random.uniform(*zone[:2]), random.uniform(*zone[2:]), random.uniform(4.6, 6.2), random.uniform(4.2, 4.9), random.uniform(2.5, 2.8), random.choice((1, 1, 2)))
print("[land] houses", len(homes))

def ghost_house():
    """What is left of the third house: low walls open to the square."""
    x0, x1, z0, z1 = PLOTS["ghost"]
    for a, b, tall in (((x0 - .3, z0 - .3), (x1 - .4, z0 - .3), .75), ((x0 - .3, z1 + .3), (x1 - .2, z1 + .3), lambda t: 2.9 - 1.7 * t), ((x0 - .3, z0 - .3), (x0 - .3, z1 + .3), lambda t: .8 + 2. * t)):
        wall(stones, (a[0], 0, a[1]), (b[0], 0, b[1]), tall, .5, MASONRY, .5, bevel=.04)
        block((a[0] + b[0]) / 2, -.2, (a[1] + b[1]) / 2, abs(b[0] - a[0]) + .4, 3., abs(b[1] - a[1]) + .4)
    for k in range(4):
        box(stones, (x0 + .5 + k * 1.1, .02, (z0 + z1) / 2), (1., .08, 4.4 - k * .7), tint=random.choice(PLANK), bevel=.02, ao=0)
    note("ghost house", (x0 + x1) / 2, 0, (z0 + z1) / 2)
ghost_house()

# ---- the square, the lanes: what people use ------------------------------------------------------------------------------------------

def post(x, z, tall, y=None, r=.1):
    y = ground_at(x, z) if y is None else y
    tube(stones, (x, y - .4, z), (x, y + tall, z), r * 1.15, r * .8, random.choice(TIMBERS), n=8, bevel=.02)
    return V((x, y + tall, z))
def hung(a, b, sag, seed_, sizes=(.6, 1.3)):
    """A line with washing on it, from a to b."""
    rng = random.Random(seed_)
    a, b = V(a), V(b)
    line_ = lambda t: a.lerp(b, t) - V((0, sag * 4 * t * (1 - t), 0))
    for p, q in zip(rows_(11), rows_(11)[1:]):
        tube(plants, line_(p), line_(q), .022, .022, ROPE, n=4, bevel=0, ao=0)
    length, along = (b - a).length, .7
    n_ = (b - a).normalized().cross(V((0, 1, 0))).normalized()
    while along < length - 1.3:
        w, tall, c = rng.uniform(*sizes), rng.uniform(.8, 1.4), rng.choice((LINEN, LINEN, BLUE[2], OCHRE, ROSE_[3], lin("cfe0d8")))
        rows = [[line_((along + w * e) / length) - V((0, tall * v * (1 + .08 * sin(e * 5 + along)), 0)) + n_ * (.16 * sin(e * 4 + v * 2 + along) * v + .2 * v * v) for e in rows_(5)] for v in rows_(4)]
        sheet(plants, rows, lambda p: c, lambda m: n_); sheet(plants, rows, lambda p: c * .82, lambda m: -n_)
        along += w + rng.uniform(.15, .7)
def basket(x, y, z, r, fill, solid_=False):
    tube(stones, (x, y, z), (x, y + r * .9, z), r * .78, r, lin("b08a54") * random.uniform(.85, 1.1), n=10, bevel=.02, ao=.3)
    for _ in range(8):
        a, q = random.uniform(0, 6.3), random.uniform(0, .72) * r
        lump(stones, (x + cos(a) * q, y + r * .95 + random.uniform(-.03, .06), z + sin(a) * q), r * .28, fill * random.uniform(.9, 1.1), squash=1.1, n=6, bevel=0, ao=.1)
    if solid_:
        block(x, y, z, r * 1.8, r * 1.3, r * 1.8)
def stall(x, z, w, yaw, tint, wares, name="stall"):
    """A counter under a striped awning. Each of its four posts stands on the ground under it (N016)."""
    y = ground_at(x, z)
    put = frame((x, y, z), yaw)
    for sx in (-1, 1):
        for sz, tall in ((-.95, 2.2), (.95, 2.9)):
            p = put(V((sx * w / 2, 0, sz)))
            tube(stones, (p.x, ground_at(p.x, p.z) - .15, p.z), (p.x, y + tall, p.z), .075, .06, TIMBERS[2], n=7, bevel=0)
    box(stones, put(V((0, .45, .05))), (w - .25, .9, .95), yaw, tint=PLANK[0], bevel=.03, ao=.3)
    for k in range(int(w / .5)):
        box(stones, put(V((-w / 2 + .4 + k * .5, .45, -.45))), (.44, .82, .06), yaw, tint=random.choice(PLANK), bevel=.015, ao=.2)
    box(stones, put(V((0, .94, .05))), (w - .05, .1, 1.15), yaw, tint=PLANK[2], bevel=.02, ao=0)
    rows = [[put(V(((u - .5) * (w + .7), 3.05 - .92 * v - .1 * sin(pi * u), 1.15 - 2.6 * v))) for u in rows_(13)] for v in rows_(5)]
    rows.append([p - V((0, .26 + .1 * (i % 2), 0)) for i, p in enumerate(rows[-1])])
    middle = put(V((0, 0, 0)))
    side, front = put(V((1, 0, 0))) - middle, put(V((0, 0, -1))) - middle
    dye = lambda p: CREAM_ if int(((p - middle).dot(side) + w) / (w / 7)) % 2 else tint
    sheet(plants, rows, dye, lambda c: V((0, 1, 0)) + front * .6); sheet(plants, rows, lambda p: dye(p) * .6, lambda c: V((0, -1, 0)) - front * .6)
    for k in range(int(w / .75)):
        c = put(V((-w / 2 + .5 + k * .75, .99, -.05)))
        basket(c.x, c.y, c.z, .29, random.choice(wares))
    block(x, y - .2, z, w + .1, 3.2, 1.5, yaw); note(name, x, y, z, yaw, width=w)
FRUIT, BREAD = [PEAR_[0], PEAR_[1], lin("c8d06a")], [CRUST, lin("b9793c"), lin("e3b071")]
# The villagers of the scene keep their places: they stand behind or before these.
stall(8.7, 128.9, 4.2, 90, OCHRE, FRUIT, "pear stall"); stall(17.6, 129.2, 2.6, -90, OCHRE, BREAD, "baker's stall"); stall(18.4, 145.2, 3., 0, OCHRE, FRUIT + BREAD, "north stall")
def well(x, z):
    for row in range(2):
        for k in range(11):
            a = 2 * pi * (k + row * .5) / 11
            stone(stones, (x + cos(a) * 1.05, .2 + row * .42, z + sin(a) * 1.05), (.66, .42, .4), 90 - degrees(a), rough=.03, chips=1, tint=random.choice(MASONRY), bevel=.04, moss=.25)
    for k in range(12):
        a = 2 * pi * k / 12
        stone(stones, (x + cos(a) * 1.07, .9, z + sin(a) * 1.07), (.6, .12, .52), 90 - degrees(a), rough=.02, chips=1, tint=MASONRY[2], bevel=.03)
    tube(stones, (x, .3, z), (x, .5, z), .9, .9, lin("4d7f92"), n=14, bevel=0, ao=0)
    for s in (-1, 1):
        box(stones, (x + s * 1.05, 1.5, z), (.16, 1.9, .16), tint=TIMBERS[1], bevel=.02)
    tube(stones, (x - 1.2, 2.2, z), (x + 1.2, 2.2, z), .11, .11, TIMBERS[2], n=8, bevel=.02); tube(stones, (x + .2, 2.2, z), (x + .2, 1.3, z), .025, .025, ROPE, n=4, bevel=0); tube(stones, (x + .2, 1.05, z), (x + .2, 1.35, z), .15, .19, PLANK[1], n=9, bevel=.01)
    roof(stones, (x, 2.45, z), 2.3, 1.2, .8, .3, .05, .9, steps_=4, sides=3, snow=9, tints=TERRA, eave=TIMBERS[1])
    block(x, -.2, z, 2.5, 1.4, 2.5); note("well", x, 0, z)
well(13.3, 133.4)
def crate(x, z, w, yaw):
    y = ground_at(x, z)
    box(stones, (x, y + w / 2, z), (w, w, w), yaw, tint=random.choice(PLANK), bevel=.03, ao=.3)
    put = frame((x, y, z), yaw)
    for sx in (-1, 1):
        for h in (.08, w - .08):
            box(stones, put(V((0, h, sx * (w / 2 + .01)))), (w + .06, .14, .05), yaw, tint=TIMBERS[1], bevel=0, ao=0)
    block(x, y - .1, z, w, w + .1, w, yaw)
def bench(x, z, yaw, w=1.9):
    y = ground_at(x, z); put = frame((x, y, z), yaw)
    stone(stones, put(V((0, .44, 0))), (w, .14, .56), yaw, rough=.02, chips=1, tint=MASONRY[2], bevel=.035)
    for s in (-1, 1):
        stone(stones, put(V((s * w * .34, .2, 0))), (.34, .42, .46), yaw, rough=.02, chips=1, tint=MASONRY[1], bevel=.03)
    block(x, y, z, w, .55, .6, yaw)
def pot(x, z, r, bloom):
    y = ground_at(x, z)
    tube(stones, (x, y, z), (x, y + r * 1.3, z), r * .66, r, random.choice(TERRA), n=11, bevel=.03, ao=.2)
    for _ in range(6):
        a, q = random.uniform(0, 6.3), random.uniform(0, r)
        lump(plants, (x + cos(a) * q, y + r * 1.55 + random.uniform(-.1, .2), z + sin(a) * q), r * random.uniform(.34, .5), random.choice(LEAVES), squash=.9, n=8, bevel=0, ao=.35)
    for _ in range(9):
        a, q = random.uniform(0, 6.3), random.uniform(0, r * 1.1)
        lump(plants, (x + cos(a) * q, y + r * 1.95 + random.uniform(-.1, .15), z + sin(a) * q), r * .2, random.choice(bloom), squash=.9, n=7, bevel=0, ao=.2)
    block(x, y, z, r * 1.7, r * 2, r * 1.7)
for q in ((7.9, 132.1, .85, 8), (8.0, 133.2, .6, 30), (19.4, 131.4, .8, -14), (23.4, 128.6, .9, 5), (22.6, 127.8, .7, 40), (4.2, 147.0, .85, 12), (4.4, 164.6, .85, 14)):
    crate(*q)
for q in ((8.6, 144.0, -90), (17.4, 141.4, 0), (-7.6, -6.2, 60), (6.4, -8.2, -40), (20.6, 72.4, -90), (14.4, 48.9, 0), (-3.2, 58.4, 180), (-13.2, 67.4, 0)):
    bench(*q)
for x, z, r in ((9.8, 122.6, .42), (16.2, 122.6, .42), (17.9, 134.6, .4), (17.9, 139.4, .4), (8., 123.5, .36), (8., 126.5, .3), (10., 146.6, .42), (15.9, 146.6, .42), (-4.2, 33.6, .4), (4., 33.6, .4), (22.4, 124.4, .5), (24., 126., .45)):
    pot(x, z, r, ROSE_ if x > 9 else WHITE_)
for x, z, r, c in ((18.8, 127.4, .4, CRUST), (20.8, 164.6, .42, PEAR_[0]), (5.6, 165.4, .42, PEAR_[1]), (22.8, 178.2, .42, PEAR_[0]), (3.2, 177.6, .4, PEAR_[1]), (-13.8, 39.4, .4, LEAVES[1])):
    basket(x, ground_at(x, z), z, r, c, True)
def handcart(x, z, yaw):
    y = ground_at(x, z); put = frame((x, y, z), yaw)
    box(stones, put(V((0, .72, 0))), (1.3, .14, 2.), yaw, tint=PLANK[0], bevel=.03)
    for s in (-1, 1):
        box(stones, put(V((s * .62, .98, 0))), (.09, .42, 2.), yaw, tint=PLANK[1], bevel=.02)
        rimmed = [put(V((s * .78, .52 + sin(a) * .48, cos(a) * .48))) for a in np.linspace(0, 2 * pi, 13)]
        for p, q in zip(rimmed, rimmed[1:]):
            tube(stones, p, q, .06, .06, TIMBERS[1], n=6, bevel=0, ao=0)
        for k in range(3):
            tube(stones, rimmed[k * 2], rimmed[k * 2 + 6], .035, .035, TIMBERS[2], n=5, bevel=0)
        tube(stones, put(V((s * .5, .7, -1.))), put(V((s * .45, .5, -2.1))), .05, .045, TIMBERS[2], n=6, bevel=0)
    for _ in range(26):
        lump(stones, put(V((random.uniform(-.5, .5), .86 + random.uniform(0, .3), random.uniform(-.85, .85)))), .15, random.choice(PEAR_), squash=1.2, n=7, bevel=0, ao=.2)
    block(x, y, z, 1.8, 1.3, 2.2, yaw); note("handcart", x, y, z, yaw)
handcart(22.6, 131., 25); handcart(2., 172.6, 200)
hung(post(-1.4, 139.6, 4.2), post(2.2, 146.6, 4.6), .3, 3); hung(post(27, 141.4, 3.6), post(32.4, 141.8, 3.2), .3, 4); hung(post(27.4, 134.2, 3.2), post(33.4, 135., 3.), .3, 9)

def lantern(x, z, s=1.):
    y = ground_at(x, z)
    lamp(x, y - .02, z, s); PLACES["lamps"].append(three(x, y + 1.33 * s, z)); block(x, y - .1, z, .66 * s, 2. * s, .66 * s)
def beside_way(x, z):
    """The nearest spot to a place that stands just off the way."""
    spots = [(math.hypot(dx, dz), x + dx, z + dz) for dx in np.arange(-4, 4.1, .25) for dz in np.arange(-3, 3.1, .25) if -1.1 < inside_at(x + dx, z + dz) < -.75 or .45 < inside_at(x + dx, z + dz) < .7]
    return min(spots)[1:] if spots else None
for q in ((-1.8, 18.6), (-15.6, 43.), (15.4, 59.4), (-17.4, 77.6), (8.0, 98.2), (9.2, 122.), (17., 122.), (22.6, 151.4), (8.4, 163.), (4., 186.6), (20.6, 227.6), (25.4, 246.)):
    lantern(*beside_way(*q))

# ---- the brook's own place --------------------------------------------------------------------------------------------------------------

def broken_pier(x, z, tall, w=1.7):
    """What is left of the bridges before this one."""
    y, k = ground_at(x, z) - .4, 0
    while k * .62 < tall:
        s = 1 - .02 * k
        for i in (-1, 1):
            stone(stones, (x + i * w * .25 * s, y + .31 + k * .62, z), (w * .5 * s, .61, w * .8 * s), random.uniform(-2, 2), rough=.05, chips=2 if k * .62 < tall - .8 else 3, tint=random.choice(MASONRY).lerp(highland.DEEP, .12), bevel=.06, ao=.14, moss=.4)
        k += 1
    block(x, y, z, w * .95, tall, w * .8)
broken_pier(-8.6, 113.2, 2.); broken_pier(-18.6, 108.6, 1.3, 1.5)
for x, z in ((-16.8, 110.6), (-15.2, 111.2), (-13.8, 112.1), (-7.6, 107.8), (-7.2, 109.6), (-7.9, 111.3)):   # stones to cross dry on
    stone(stones, (x, path_at(x, z) + .12, z), (1.15, .38, 1.), random.uniform(0, 90), rough=.07, chips=2, tint=random.choice(MASONRY).lerp(MOSS_, .15), bevel=.08, ao=.2, moss=.35)
tent, fire = piece("Tent", "leafy"), piece("Fire", "glow")
def pitch_tent():
    """A wanderer's tent of ochre cloth: a ridge on two poles, 2.5 m wide, 2.7 deep, open to -z; it stands on 0."""
    ridge = lambda t: V((0, 1.75 - .12 * sin(pi * t), -1.3 + 2.6 * t))
    dye = lambda p: OCHRE if int((p.z + 1.4) / .39) % 2 else CREAM_
    for s in (-1, 1):
        rows = [[ridge(t).lerp(V((s * 1.25, .02, -1.35 + 2.7 * t)), v) - V((0, .1 * sin(pi * v), 0)) for t in rows_(7)] for v in rows_(6)]
        sheet(tent, rows, dye, lambda c: V((s, .6, 0))); sheet(tent, rows, lambda p: dye(p) * .55, lambda c: V((-s, -.6, 0)))
        tube(tent, (0, 1.75, s * 1.32), (0, 0, s * 2.3), .015, .015, ROPE, n=4, bevel=0); tube(tent, (0, -.1, s * 1.32), (0, 1.95, s * 1.32), .05, .04, TIMBERS[2], n=6, bevel=0)
    tent.add([V((-1.25, .02, 1.3)), V((0, 1.72, 1.28)), V((1.25, .02, 1.3))] * 2, [[0, 1, 2], [5, 4, 3]], [OCHRE_DARK, OCHRE_DARK * .6])
    box(tent, (.3, .1, .1), (.8, .16, 1.9), tint=BLUE[1], bevel=.05)
pitch_tent()
HEARTH = (-15.7, 105.2)
for k in range(9):
    a = 2 * pi * k / 9
    stone(fire, (cos(a) * .52, .08, sin(a) * .52), (.3, .24, .24), 90 - degrees(a), rough=.04, chips=1, tint=lin("8e7f86"), bevel=.03, ao=.1)
for k in range(4):
    a = 2 * pi * k / 4 + .4
    tube(fire, (cos(a) * .42, .06, sin(a) * .42), (-cos(a) * .06, .3, -sin(a) * .06), .07, .05, lin("5b4038"), n=6, bevel=0)
for r, h, c in ((.24, .5, "ff9b3d"), (.15, .62, "ffd36b")):
    hull(fire, [V((cos(a) * r, .14, sin(a) * r)) for a in np.arange(0, 6.2, .9)] + [V((.03, .14 + h, .02)), V((-.09, .14 + h * .7, 0))], lin(c), bevel=0, ao=0, jitter=0)
under = [ground_at(TENT[0] + sx, TENT[1] + sz) for sx in (-1.2, 0, 1.2) for sz in (-1.2, 0, 1.2)]
PLACES["pieces"] += [{"module": "WK_Tent", "at": three(TENT[0], max(under) - .02, TENT[1]), "yaw": -40}, {"module": "WK_Fire", "at": three(HEARTH[0], path_at(*HEARTH), HEARTH[1]), "yaw": 0}]
print("[land] the tent stands on ground between %.2f and %.2f, %.1f inside" % (min(under), max(under), inside_at(*TENT)), "| the fire on %.2f, %.1f inside" % (path_at(*HEARTH), inside_at(*HEARTH)))
block(TENT[0], max(under) - .2, TENT[1], 2.4, 1.8, 2.7, -40); note("camp fire", HEARTH[0], path_at(*HEARTH), HEARTH[1]); note("tent", TENT[0], max(under), TENT[1], -40)
PLACES["islet"] = three(-12.6, path_at(-12.6, 114.4), 114.4)

def vault(side):
    """The arch the brook runs through, seen on the bridge's flank."""
    d = V((.36, 0, .93)).normalized()                                   # the way the bridge runs
    out = V((d.z, 0, -d.x)) * side
    c = V((7.55, BROOK_Y - .3, 109.1)) + out * 2.5
    hull(stones, [c + d * cos(t) * 2.1 + V((0, sin(t) * 3.3, 0)) + out * e for t in np.linspace(0, pi, 11) for e in (-.8, .1)], lin("37304a"), bevel=0, ao=0, jitter=0)
    for i in range(11):
        t = pi * (i + .5) / 11
        stone(stones, c + d * cos(t) * 2.5 + V((0, sin(t) * 3.7, 0)) + out * .12, (.98, .74, .8), degrees(math.atan2(d.x, d.z)) - 90, roll=degrees(t) - 90, rough=.04, chips=1, tint=random.choice(MASONRY), bevel=.05, moss=.25)
vault(1); vault(-1)
for z, s in ((108.4, -1), (108.7, 1), (109.6, -1), (110., 1)):           # timber under its bitten middle, and planks over the hole
    x = 7.55 + s * 2.15
    tube(stones, (x, -4.6, z), (x, -.12, z), .13, .11, TIMBERS[1], n=7, bevel=.02)
for s in (-1, 1):
    box(stones, (7.55 + s * 2.2, -.2, 109.1), (.2, .22, 2.6), 14, tint=TIMBERS[2], bevel=.03)
for k in range(5):
    box(stones, (7.1 + k * .18, .03, 107.9 + k * .56), (4., .09, .5), random.uniform(-3, 3) + 18, tint=random.choice(PLANK), bevel=.02, ao=0)

def column(x, z, tall, r=.42, cap=False):
    """One of the garden's old columns, as much as is left of it: drums, each a little turned."""
    y = ground_at(x, z)
    stone(stones, (x, y + .1, z), (r * 3, .34, r * 3), random.uniform(-4, 4), rough=.03, chips=2, tint=MASONRY[1], bevel=.05, moss=.35)
    k = .26
    while k < tall:
        high = min(random.uniform(.62, .86), tall - k + .2)
        tube(stones, (x, y + k, z), (x + random.uniform(-.03, .03), y + k + high * .985, z), r * (1 - k * .02), r * (.985 - k * .02), random.choice(MASONRY), n=14, bevel=.045, ao=.1, moss=.12)
        k += high
    if cap:
        stone(stones, (x, y + k + .12, z), (r * 2.9, .26, r * 2.9), random.uniform(-4, 4), rough=.03, chips=2, tint=MASONRY[2], bevel=.05)
    block(x, y - .2, z, r * 2.4, tall + .5, r * 2.4)
column(8.4, 3.9, 2.7, cap=True); column(9.6, -.6, 1.2); column(-8.8, -4.4, 1.7); column(-9.4, 4.6, 2.9, cap=True); column(8.2, -6., .8)
for x, z, yaw in ((6.9, 5.4, 35), (-8., -7.2, -20)):                      # drums that rolled away
    d = V((sin(radians(yaw)), 0, cos(radians(yaw)))) * .4
    tube(stones, V((x, .36, z)) - d, V((x, .36, z)) + d, .42, .42, random.choice(MASONRY), n=14, bevel=.05, ao=.25, moss=.3); block(x, -.1, z, .9, .9, .9, yaw)

# ---- roots of the network ---------------------------------------------------------------------------------------------------------------

ROOT_ = [lin(h) for h in ("6b4d8f", "5b4080", "7d5da4")]
def network(nodes, r0, r1, bands=3):
    """A root as thick as an arm, dark violet with gold round it, lying on whatever is under it."""
    line = curve([(x, z, 0, 1) for x, z in nodes], .6)
    pts = [V((p[0], ground_at(p[0], p[1]) + .02, p[1])) for p in line]
    for k, (p, q) in enumerate(zip(pts, pts[1:])):
        t = k / max(1, len(pts) - 2)
        r, d = r0 + (r1 - r0) * t, (q - p) * .1
        tube(stones, p - d, q + d, r, r0 + (r1 - r0) * min(1, t + .05), ROOT_[k % 3], n=7, bevel=0, ao=.25)
        if k % max(3, len(pts) // (bands + 1)) == 2:
            tube(stones, p.lerp(q, .3), p.lerp(q, .55), r * 1.22, r * 1.22, GOLD_LIT_, n=9, bevel=0, ao=0)
        if k % 5 == 3:
            lump(glows, p + V((0, r * .8, 0)), r * .5, LILAC[2], squash=.7, n=8, bevel=0, ao=0, jitter=0)
network([(-9.6, 1.6), (-7.6, .6), (-6.2, .9)], .2, .3, 1); network([(-5.2, 2.6), (-4.9, 5.4), (-6.8, 8.4), (-10.4, 11.4)], .28, .12, 2); network([(-7.2, -.8), (-10.6, -4.6), (-14.6, -7.6), (-17, -13)], .3, .16, 3)
network([(8., 92.6), (10.8, 91.6), (14, 93.6), (18, 97)], .16, .34, 3); network([(-10, 90.6), (-13.4, 89), (-17, 91), (-21, 88)], .14, .3, 3); network([(-22, 111.4), (-19.4, 113.6), (-16.4, 115.2), (-13.4, 115.6)], .3, .14, 3)

# ---- plants -------------------------------------------------------------------------------------------------------------------------------------------

trees = []
def tree(x, z, tall, bloom, y=None, fruit=0, real=0, wide=1., solid_=False):
    """An old fruit tree: a trunk that turns, limbs that reach out, clouds of petals. real is how many single flowers it has."""
    y, turn = ground_at(x, z) if y is None else y, random.uniform(0, 6.3)
    lean = V((cos(turn), 0, sin(turn))) * tall * .08
    line_ = [V((x, y - .4, z)), V((x, y + tall * .16, z)) + lean * .7, V((x, y + tall * .32, z)) - lean * .2, V((x, y + tall * .46, z)) + lean * .5]
    for k, (p, q) in enumerate(zip(line_, line_[1:])):
        tube(plants, p, q, tall * (.064 - .012 * k), tall * (.054 - .012 * k), random.choice(TRUNK), n=8, bevel=0, ao=.2)
    for k in range(5 if tall > 5.5 else 0):
        a = turn + k * 2 * pi / 5
        tube(plants, line_[0] + V((0, .62, 0)), line_[0] + V((cos(a) * tall * .15, .3, sin(a) * tall * .15)), tall * .034, tall * .012, TRUNK[1], n=6, bevel=0, ao=0)
    trees.append((x, z))
    n, big, puffs, pears, tips = 6 if tall < 6 else 8, tall > 7.6, [], [], [line_[3]]
    for k in range(n):
        a = k * 2 * pi / n + turn + random.uniform(-.3, .3)
        out, up = tall * random.uniform(.3, .46) * wide, tall * random.uniform(.08, .28)
        if big and cos(a) > 0:                                         # the great pear keeps its crown off the road
            out *= 1 - .45 * cos(a)
        tip = line_[3] + V((cos(a) * out, up, sin(a) * out))
        tips.append(tip)
        mid = line_[2 + k % 2].lerp(tip, .55) + V((0, tall * random.uniform(-.04, .05), 0))
        tube(plants, line_[2 + k % 2], mid, tall * .024, tall * .016, TRUNK[0], n=5, bevel=0); tube(plants, mid, tip, tall * .016, tall * .007, TRUNK[1], n=5, bevel=0)
        for j in range(7 if big else 4):
            c = tip.lerp(mid, .35 * random.random() if big else 0) + V((random.gauss(0, .07), random.gauss(.03, .04), random.gauss(0, .07))) * tall
            puffs.append((c, tall * (random.uniform(.06, .095) if big else random.uniform(.085, .135))))
        if random.random() < .6:
            lump(plants, tip + V((0, -tall * .05, 0)), tall * .07, random.choice(LEAVES), squash=.7, n=8, bevel=0, ao=.4, jitter=.08)
        for _ in range(fruit if k % 2 else 0):
            c = tip + V((random.gauss(0, .1) * tall, -tall * random.uniform(.09, .14), random.gauss(0, .1) * tall))
            pears.append(c)
    for _ in range(20 if big else 7):
        puffs.append((line_[3] + V((random.gauss(0, .15) * wide, random.uniform(.18, .32), random.gauss(0, .15) * wide)) * tall, tall * (random.uniform(.07, .1) if big else random.uniform(.1, .15))))
    if big:
        puffs = [(c, r) for c, r in puffs if inside_at(c.x + r, c.z + (c.y - .9) / .554) < 1.2]
        for i, (c, r) in enumerate(puffs):                             # no cloud hangs in the air alone: each reaches a limb's end or another
            near = min([t for t in tips] + [q for j, (q, _) in enumerate(puffs) if j < i], key=lambda q: (q - c).length)
            if (near - c).length > r * 1.1:
                puffs[i] = (near + (c - near).normalized() * r * 1.1, r)
    for c in pears:                                                    # a pear hangs from the nearest cloud
        q, r = min(puffs, key=lambda u: math.hypot(u[0].x - c.x, u[0].z - c.z))
        off = V((c.x - q.x, 0, c.z - q.z)); off = off * min(1, r * .5 / max(off.length, 1e-6))
        lump(plants, q + off + V((0, -r * .74 * .86 - .1, 0)), .13, random.choice(PEAR_), squash=1.35, n=7, bevel=0, ao=.2)
    for c, r in puffs:
        lump(plants, c, r, random.choice(bloom), squash=.74, n=17 if real else 11, bevel=0, ao=.3, jitter=.035)
    for _ in range(real):                                              # single flowers on the side one sees
        c, r = random.choice(puffs)
        d = V((random.gauss(0, 1), abs(random.gauss(0, 1)) + .1, random.gauss(-.6, .8))).normalized()
        flower(plants, c + V((d.x, d.y * .74, d.z)) * r * .98, random.uniform(.11, .17), up=d, tint=random.choice(bloom) * 1.04, cup=.12)
    if solid_:
        block(x, y - .2, z, tall * .13, 3., tall * .13)
# The great pear one wakes under (TreeTrunk of the scene), then the ones that frame a place.
tree(-5.48, .8, 9.6, WHITE_, 0, 8, 1300, 1.15); note("great pear", -5.48, 0, .8)
for x, z, tall, bloom in ((-19., 40.6, 5.8, WHITE_), (-20.4, 69.2, 5.4, WHITE_), (-20.6, 75.6, 5., WHITE_), (17.8, 56.8, 5.6, WHITE_), (-22.4, 85., 4.8, WHITE_), (.2, 141.2, 5.2, ROSE_), (26.4, 150.6, 6., ROSE_), (24.6, 154.8, 5.6, ROSE_), (10.4, 156.6, 5., ROSE_),
                          (-2.8, 166.6, 5.8, ROSE_), (-3.4, 176., 5.8, ROSE_), (28.6, 168., 5.8, ROSE_), (29., 176.4, 5.6, ROSE_), (4.6, 184.4, 5., ROSE_), (17.6, 187.2, 5., ROSE_), (1.6, 192.6, 5.4, ROSE_), (-12.2, 115.4, 4.2, WHITE_), (10.6, 231.4, 5.4, ROSE_), (37.4, 234.4, 5.4, WHITE_), (18.6, 257.6, 5.6, WHITE_)):
    y = path_at(x, z) if inside_at(x, z) > 0 else ground_at(x, z)
    hid = veils(x, z, tall * .3, y + tall * .75)
    if hid > 14:
        print("[land] tree hides", hid, (x, z))
    tree(x, z, tall, bloom, y, 3, 260, 1., inside_at(x, z) > -.6)
def clear(x, z, r):
    return all(math.hypot(x - p, z - q) > r for p, q in trees) and not any(abs(x - h[0]) < h[2] / 2 + r * .45 and -(h[3] / 2 + r * .9) < z - h[1] < h[3] / 2 + r * .45 for h in homes)
tries, want = 0, 60 if FAST else 135
while len(trees) < want and tries < 60000:
    tries += 1
    x, z, tall = random.uniform(-50, 50), random.uniform(-26, 262), random.uniform(4., 6.4)
    h = ground_at(x, z)
    if h < (-9 if x > 14 else -.4) or inside_at(x, z) > -2.2 or not free(x, z, 3) or not clear(x, z, 4.6) or wet(x, z, 1.8) or max(abs(ground_at(x + .8, z) - h), abs(ground_at(x, z + .8) - h)) > .8 or veils(x, z, tall * .4, h + tall * .9) > 3:
        continue
    tree(x, z, tall, ROSE_ if noise.noise(V((x * .03, 1, z * .03))) + (z - 118) * .02 > 0 else WHITE_, None, 2 if inside_at(x, z) > -14 else 0, 110 if inside_at(x, z) > -9 else 0)
def cypress(x, z, tall):
    y = ground_at(x, z)
    tube(plants, (x, y - .3, z), (x, y + tall * .2, z), .14, .12, TRUNK[0], n=6, bevel=0)
    for k in range(5):
        t = k / 5
        lump(plants, (x, y + tall * (.2 + t * .75), z), tall * (.13 - .085 * t), LEAVES[2] * random.uniform(.82, 1.02), squash=1.7, n=11, bevel=0, ao=.35)
    trees.append((x, z))
tries = many = 0
while many < 26 and tries < 20000:
    tries += 1
    x, z, tall = random.uniform(-46, 46), random.uniform(-20, 258), random.uniform(5., 8.5)
    h = ground_at(x, z)
    if h < 0 or inside_at(x, z) > -2.4 or not free(x, z, 4) or not clear(x, z, 2.4) or wet(x, z, 1.5) or veils(x, z, .7, h + tall):
        continue
    many += 1; cypress(x, z, tall)

def tuft(x, y, z, n, tall, tints):
    for _ in range(n):
        a, h = random.uniform(0, 6.3), tall * random.uniform(.6, 1.1)
        d, s, w = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a))), random.uniform(.03, .055)
        root, c = V((x, y - .03, z)) + d * random.uniform(0, .22), random.choice(tints) * random.uniform(.9, 1.12)
        tip = root + V((0, h, 0)) + d * h * random.uniform(.15, .6)
        plants.add([root - s * w, root + s * w, tip], [[0, 1, 2], [2, 1, 0]], [[c * .7, c * .7, c * 1.15], [c * 1.15, c * .7, c * .7]])
GRASS_ = [MEADOW, MEADOW_LIT, LAWN_LIT, LEAVES[1]]
def blooms(x, y, z, r, n, tints, tall=.4):
    """Low flowers on stalks: beds and verges."""
    for _ in range(n):
        a, q = random.uniform(0, 6.3), random.uniform(0, 1) ** .5 * r
        p = V((x + cos(a) * q, y + tall * random.uniform(.6, 1.1), z + sin(a) * q))
        flower(plants, p, random.uniform(.08, .14), up=V((random.gauss(0, .3), 1, random.gauss(-.5, .3))), tint=random.choice(tints), both=True)
        tuft(p.x, y, p.z, 2, tall * .8, LEAVES)
def bush(x, z, r, bloom):
    y = ground_at(x, z)
    for _ in range(int(4 + r * 3)):
        a, q = random.uniform(0, 6.3), random.uniform(0, r)
        lump(plants, (x + cos(a) * q, y + r * random.uniform(.2, .6), z + sin(a) * q), r * random.uniform(.34, .5), random.choice(LEAVES), squash=.8, n=9, bevel=0, ao=.4)
    for _ in range(int(6 + r * 7) if bloom else 0):
        a, q = random.uniform(0, 6.3), random.uniform(0, 1) ** .5 * r
        lump(plants, (x + cos(a) * q, y + r * (1.1 - .6 * (q / r) ** 2), z + sin(a) * q), random.uniform(.12, .22), random.choice(bloom), squash=.85, n=7, bevel=0, ao=.3)
def bed(x0, x1, z0, z1, crop):
    """A kitchen garden's bed: a kerb of low stones, dark earth, rows of what grows there."""
    for a, b, at_, along in ((x0, x1, z0, 0), (x0, x1, z1, 0), (z0, z1, x0, 1), (z0, z1, x1, 1)):
        n = max(2, int((b - a) / 1.1))
        for i in range(n):
            c, long = a + (i + .5) * (b - a) / n, (b - a) / n * .97
            stone(stones, (at_, .08, c) if along else (c, .08, at_), (.24, .3, long) if along else (long, .3, .24), rough=.03, chips=1, tint=random.choice(MASONRY), bevel=.03, ao=.1)
    box(stones, ((x0 + x1) / 2, .02, (z0 + z1) / 2), (x1 - x0 - .2, .24, z1 - z0 - .2), tint=lin("7a5a48"), bevel=.02, ao=0)
    for x in np.arange(x0 + .55, x1 - .3, .74):
        for z in np.arange(z0 + .5, z1 - .3, .72):
            if crop == "cabbage":
                for k in range(4):
                    a = k * 1.6 + x
                    lump(plants, (x + cos(a) * .13, .28, z + sin(a) * .13), .2, random.choice((lin("9dbb6a"), lin("88ab74"), lin("b0c878"))), squash=.7, n=8, bevel=0, ao=.4)
            elif crop == "lavender":
                for _ in range(9):
                    p = V((x + random.uniform(-.25, .25), .12, z + random.uniform(-.25, .25)))
                    tube(plants, p, p + V((random.uniform(-.1, .1), .5, random.uniform(-.1, .1))), .02, .05, random.choice(LILAC), n=5, bevel=0, ao=.5)
            else:
                blooms(x, .12, z, .3, 5, crop, .34)
    block((x0 + x1) / 2, -.1, (z0 + z1) / 2, x1 - x0 + .2, .45, z1 - z0 + .2)
bed(-15.2, -12.4, 35.2, 37.4, "cabbage"); bed(-11.6, -9.4, 34., 36., "lavender"); bed(4., 6.4, 39.8, 41.4, "cabbage"); bed(4., 6.4, 35., 36.8, "lavender"); bed(-3.2, 1.4, 41.8, 42.8, WHITE_)
bed(3.4, 6.2, 129.6, 132.6, "cabbage"); bed(19.6, 24.2, 141.2, 144.4, ROSE_)
def hive(x, z):
    y = ground_at(x, z)
    box(stones, (x, y + .3, z), (.9, .1, .9), tint=PLANK[1], bevel=.02); box(stones, (x, y + .14, z), (.7, .3, .7), tint=TIMBERS[1], bevel=.02)
    for k in range(4):
        tube(stones, (x, y + .36 + k * .2, z), (x, y + .56 + k * .2, z), .42 - .02 * k * k, .42 - .02 * (k + 1) ** 2, lin("d9ac58") * (1 - .04 * (k % 2)), n=12, bevel=.03, ao=.1)
    box(stones, (x, y + .44, z - .41), (.16, .1, .04), tint=lin("3a2c30"), bevel=0, ao=0); block(x, y, z, .95, 1.3, .95)
hive(-14.4, 41.6); hive(-13.1, 42.2)
def channel(nodes):
    """Water in a stone trough edged with brass, along two walls of the water garden to the spring's basin."""
    for (x0, z0), (x1, z1) in zip(nodes, nodes[1:]):
        length = math.hypot(x1 - x0, z1 - z0)
        d, n = V((x1 - x0, 0, z1 - z0)) / length, int(length / 1.2)
        side, yaw, half = V((-d.z, 0, d.x)), degrees(math.atan2(d.x, d.z)), length / n / 2 + .02
        for i in range(n):
            c = V((x0, 0, z0)) + d * (i + .5) * length / n
            if math.hypot(c.x - BASIN[0], c.z - BASIN[1]) < 1.7 or inside_at(c.x, c.z) < .3:
                continue
            for s in (-1, 1):
                stone(stones, c + side * s * .52 + V((0, .06, 0)), (.34, .3, length / n * .98), yaw, rough=.025, chips=1, tint=random.choice(MASONRY), bevel=.035, ao=.1)
                gold([c + side * s * e + V((0, .215, 0)) + d * f * half for e, f in ((.37, -1), (.43, -1), (.43, 1), (.37, 1))])
            q = [c + side * e * .38 + d * f * half + V((0, .09, 0)) for e, f in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            if (q[1] - q[0]).cross(q[2] - q[0]).y < 0:
                q = q[::-1]
            water.add(q, [[0, 1, 2, 3]], [V((.06, .7, 0))], [(p.dot(side), p.dot(d)) for p in q])
channel([(-17., 76.), (-17., 67.), (-14.6, 65.), (.4, 65.)])
for x, z in ((-3.4, 78.4), (-.4, 78.2), (2.4, 77.4), (-14.2, 78.2)):       # pears trained flat along the garden's north wall
    tube(plants, (x, -.2, z), (x, 1.7, z), .09, .06, TRUNK[0], n=6, bevel=0)
    for h in (.7, 1.25, 1.75):
        for s in (-1, 1):
            tube(plants, (x, h, z), (x + s * 1.15, h + .16, z), .045, .025, TRUNK[1], n=5, bevel=0)
            for j in range(3):
                lump(plants, (x + s * (.35 + j * .36), h + .16, z - .06), random.uniform(.15, .24), random.choice(WHITE_ if j % 2 else LEAVES), squash=.8, n=8, bevel=0, ao=.3)
    block(x, -.1, z, 2.4, 2., .4)
for x, z in ((13.8, 52.4), (14.2, 54.8)):                                 # beside the training ring: practice posts and a rack
    tube(stones, (x, -.2, z), (x, 1.75, z), .17, .15, TIMBERS[2], n=9, bevel=.03); box(stones, (x, 1.25, z), (1.1, .14, .14), 14, tint=TIMBERS[1], bevel=.02)
    for h in (.8, 1.0, 1.5):
        tube(stones, (x, h, z), (x, h + .1, z), .19, .19, ROPE, n=9, bevel=.01, ao=0)
    block(x, -.2, z, .5, 2., .5)
RACK = (10.6, 47.)
for s in (-1, 1):
    box(stones, (RACK[0] + s * .9, .6, RACK[1]), (.12, 1.3, .12), tint=TIMBERS[1], bevel=.02)
box(stones, (RACK[0], 1.1, RACK[1]), (2., .1, .14), tint=TIMBERS[2], bevel=.02)
for k in range(4):
    x = RACK[0] - .65 + k * .42
    tube(stones, (x, .05, RACK[1] - .2), (x + .05, 1.75, RACK[1]), .028, .028, PLANK[2], n=5, bevel=0); box(stones, (x + .05, 1.86, RACK[1] + .02), (.07, .3, .03), tint=lin("c9ccd6"), bevel=.01, ao=0)
block(RACK[0], -.1, RACK[1], 2.1, 1.6, .5)

bushes, tries = 0, 0
while bushes < (50 if FAST else 150) and tries < 50000:
    tries += 1
    x, z, r = random.uniform(-34, 46), random.uniform(-20, 262), random.uniform(.45, 1.)
    h, w = ground_at(x, z), inside_at(x, z)
    if w > -r - .7 or w < -12 or not free(x, z, 2) or not clear(x, z, 1.4) or wet(x, z, .6) or veils(x, z, r, h + r * 1.4) or noise.noise(V((x * .1, 9, z * .1))) < -.05:
        continue
    bushes += 1; bush(x, z, r, random.choice((None, ROSE_ if z > 110 else WHITE_, LILAC)))
verge, tries = 0, 0
while verge < (120 if FAST else 420) and tries < 60000:                  # flowers at the feet of the walls, inside and out
    tries += 1
    x, z = random.uniform(-24, 40), random.uniform(-16, 262)
    w = inside_at(x, z)
    if not (.05 < w < .8 or -4 < w < -1.1) or paved_at(x, z) > -.6 or wet(x, z, .3) or not free(x, z, 1) or path_at(x, z) < -3 or noise.noise(V((x * .2, 11, z * .2))) < 0:
        continue
    verge += 1; blooms(x, ground_at(x, z), z, .5, random.randrange(3, 7), (WHITE_, LILAC, ROSE_)[int(abs(noise.noise(V((x * .07, 3, z * .07)))) * 9) % 3], .3)
border, tries = 0, 0
while border < 90 and tries < 9000:                                     # the waking garden grew over long ago, thickest along its wall
    tries += 1
    a, r = random.uniform(0, 6.3), random.uniform(8.6, 11.)
    x, z = cos(a) * r, sin(a) * r - 2
    if not .2 < inside_at(x, z) < 2.6 or paved_at(x, z) > -.8 or noise.noise(V((x * .3, 13, z * .3))) < -.05:
        continue
    border += 1
    blooms(x, 0, z, .55, random.randrange(4, 8), random.choice((WHITE_, LILAC)), random.uniform(.3, .55))
daisies, tries = 0, 0
while daisies < (300 if FAST else 1500) and tries < 90000:                # small flowers in the lawns, flat enough to fight on
    tries += 1
    x, z = random.uniform(-20, 30), random.uniform(-14, 184)
    if inside_at(x, z) < .3 or paved_at(x, z) > -.35 or path_at(x, z) < -.4 or noise.noise(V((x * .24, 17, z * .24))) < .08:
        continue
    daisies += 1
    flower(plants, (x, path_at(x, z) + .07, z), random.uniform(.07, .12), up=V((random.gauss(0, .15), 1, random.gauss(-.15, .15))), tint=random.choice(WHITE_ if z < 118 or random.random() < .4 else ROSE_), cup=.1)
tufts, tries = 0, 0
while tufts < (500 if FAST else 2600) and tries < 90000:
    tries += 1
    x, z = random.uniform(-34, 48), random.uniform(-26, 264)
    w = inside_at(x, z)
    if w < -12 or wet(x, z, .3) or not free(x, z, .6) or paved_at(x, z) > -.5 and w > 0 or w > 0 and path_at(x, z) < -3 or w > 1.2 and random.random() < .75 or noise.noise(V((x * .16, 5, z * .16))) < -.12:
        continue
    tufts += 1; tuft(x, ground_at(x, z), z, random.randrange(5, 9), random.uniform(.14, .24) if w > .5 else random.uniform(.25, .55), GRASS_)
petals, tries = 0, 0
while petals < (800 if FAST else 4200) and tries < 200000:              # petals lying about, most under the trees
    tries += 1
    x, z = random.uniform(-24, 40), random.uniform(-16, 262)
    w = inside_at(x, z)
    near_tree = min(math.hypot(x - p, z - q) for p, q in trees)
    if w < -5 or wet(x, z) or not free(x, z) or near_tree > 4.4 and random.random() < .84 or noise.noise(V((x * .22, 2, z * .22))) + .35 * noise.noise(V((x, 2, z))) < -.05:
        continue
    petals += 1
    y, a, s = (path_at(x, z) if w > 0 else ground_at(x, z)) + .055, random.uniform(0, 6.3), random.uniform(.07, .14)
    d, e, c = V((cos(a), 0, sin(a))) * s, V((-sin(a), 0, cos(a))) * s * .6, V((x, y, z))
    up = [c - d, c + e, c + d, c - e]
    if (up[1] - up[0]).cross(up[2] - up[0]).y < 0:
        up = up[::-1]
    plants.add(up, [[0, 1, 2, 3]], [random.choice(ROSE_ if z > 118 else WHITE_)])
print("[land] trees", len(trees), "bushes", bushes, "verges", verge, "tufts", tufts, "petals", petals)

# ---- the old aqueduct on the hill, and the country beyond ---------------------------------------------------------------------------------------------

highland.SNOW, highland.distant = MASONRY[2], stones                      # highland's arches, near and unfaded
viaduct((-46, 146), (-25.4, 121), 13., 3., 5, 2.2)
highland.distant = distant
SEA_Y, RIVER_Z, RIVER_X = -17.5, [-60, 262, 300, 350, 420], [44, 74, 92, 104, 120]
def far_height(x, z):
    """Hills in the west and the north, and the sea in the north-east."""
    h = 8 + 52 * ridged(x, z, 150, 661) * smooth(60, 260, -x + .3 * np.maximum(z - 260, 0) * smooth(60, -60, x)) + 20 * smooth(-60, -260, x) + 7 * rough(x, z, 60, 662)
    coast = (x - 30) * .5 + (z - 316) * .85 + 26 * rough(x, z, 120, 663, 2)     # positive toward the sea
    h = h + (SEA_Y - 5 - h) * smooth(-30, 46, coast)
    h = h + (34 * ridged(x, z, 60, 664) + 6) * smooth(38, 12, np.hypot((x - 190) / 1.6, z - 420)) + (30 * ridged(x, z, 50, 665) + 4) * smooth(30, 10, np.hypot((x - 60) / 2.2, z - 480))
    river = np.interp(z, RIVER_Z, RIVER_X)
    return h + (SEA_Y - 3 - h) * smooth(26, 6, np.abs(x - river)) * smooth(250, 280, z)
def lay_far():
    xs, zs = spread((-420, -112, 11), (-112, 112, 4.5), (112, 440, 11)), spread((-150, -56, 8), (-56, NORTH, 6), (NORTH, 340, 5), (340, 640, 11))
    x, z = np.meshgrid(xs, zs)
    y = far_height(x, z)
    inner = (x > WEST + 5) & (x < EAST - 5) & (z < NORTH - 2) & (z > SOUTH + 5)
    rim_ = height(np.clip(x, WEST + 1, EAST - 1).ravel(), np.clip(z, SOUTH + 1, NORTH + 1).ravel()).reshape(x.shape)
    off = np.maximum(np.maximum(WEST - x, x - EAST), np.maximum(z - NORTH, SOUTH - z))
    blend = smooth(44, 0, off)
    y = np.where(inner, -60, y * (1 - blend) + (rim_ - .7) * blend)
    points, faces, colors, n = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())], [], [], len(xs)
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            for q in ([k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1], [k * n + i, (k + 1) * n + i + 1, k * n + i + 1]):
                a, b, c = (points[j] for j in q)
                if min(a.y, b.y, c.y) < -50:
                    continue
                normal, m = (b - a).cross(c - a).normalized(), (a + b + c) / 3
                rock_ = CRAG_[int(m.y / 5 + 3 * noise.noise(m * .02)) % 5]
                top = MEADOW.lerp(MEADOW_DARK, clamp(.5 + noise.noise(m * .02))).lerp(ROSE_[3], clamp(2.4 * noise.noise(m * .035) - .5, 0, .5))
                faces.append(q)
                colors.append(aired(rock_.lerp(top, clamp((normal.y - .62) * 5)) * (.76 + .3 * max(0, normal.dot(SUN)) + random.uniform(-.02, .02)), m.x, m.z))
    far.add(points, faces, colors)
    sea = [[V((sx, SEA_Y, sz)) for sx in np.linspace(-60, 560, 32)] for sz in np.linspace(262, 700, 24)]
    glint = lambda p: aired(lin("6d9fc4").lerp(lin("e7d6ec"), clamp((p.z - 330) / 330)).lerp(lin("fff2dc"), clamp(1.6 * noise.noise(V((p.x * .012, 1, p.z * .06))) * clamp((p.z - 300) / 150))), p.x * .5, p.z * .6)
    sheet(far, sea, glint, lambda c: V((0, 1, 0)))
lay_far()
viaduct((-230, 300), (-96, 400), 40, 4, 9)
for _ in range(130):                                                    # trees on the slopes toward the sea
    x, z = random.uniform(-70, 60), random.uniform(270, 352)
    y = float(far_height(np.array([x]), np.array([z]))[0])
    off = max(z - NORTH, 0)
    y = y + (float(height(np.array([x]), np.array([NORTH + 1.]))[0]) - .7 - y) * float(smooth(44, 0, off))
    if y < SEA_Y + 2:
        continue
    tall, tint = random.uniform(3.6, 5.4), ROSE_ if noise.noise(V((x * .03, 1, z * .03))) > -.1 else LEAVES
    tube(distant, (x, y - 1.2, z), (x + random.uniform(-.3, .3), y + tall * .6, z), tall * .06, tall * .04, TRUNK[0], n=6, bevel=0, ao=.2)
    for k in range(6):
        a = k * 1.05 + x
        c = (x + cos(a) * tall * .24 * (k > 0), y + tall * (.62 + .1 * sin(k * 2.4) + .16 * (k == 0)), z + sin(a) * tall * .24 * (k > 0))
        lump(distant, c, tall * random.uniform(.17, .23), random.choice(tint), squash=.74, n=11, bevel=0, ao=.35)
def harbour(x, z):
    """Far off at the river's mouth: Saltcoast's roofs and its light."""
    y = SEA_Y + 2
    for k in range(18):
        px, pz = x + random.gauss(0, 13), z + random.gauss(0, 7)
        w, h = random.uniform(4, 7), random.uniform(3, 7)
        box(distant, (px, y + h / 2, pz), (w, h, w * .8), tint=random.choice(PLASTER), bevel=0, ao=.1); roof(distant, (px, y + h, pz), w, w * .8, w * .5, .5, .1, .3, steps_=3, sides=2, snow=9, tints=TERRA)
    x, z = x + 26, z + 4
    tube(distant, (x, y - 2, z), (x, y + 26, z), 3, 2, PLASTER[2], n=10, bevel=0); tube(distant, (x, y + 26, z), (x, y + 30, z), 2.6, 2.2, lin("ffe2a0"), n=10, bevel=0, ao=0, jitter=0); roof(distant, (x, y + 30, z), 4, 4, 4, .6, .1, .2, steps_=3, sides=2, snow=9, tints=TERRA)
harbour(122, 372)
def sail(x, z, s):
    y = SEA_Y
    hull(distant, [V((x + a * s, y + b * s, z + c * s)) for a, b, c in ((-3, 1.2, 0), (3.4, 1.4, 0), (-2, 0, .8), (2, 0, .8), (-2, 0, -.8), (2, 0, -.8), (0, 1.2, 1.1), (0, 1.2, -1.1))], TIMBERS[2], bevel=0)
    distant.add([V((x + .3 * s, y + 1.4 * s, z)), V((x + .3 * s, y + 8 * s, z)), V((x + 3.6 * s, y + 1.8 * s, z))], [[0, 1, 2], [2, 1, 0]], [LINEN, LINEN]); distant.add([V((x, y + 1.4 * s, z)), V((x, y + 7 * s, z)), V((x - 2.8 * s, y + 1.8 * s, z))], [[0, 1, 2], [2, 1, 0]], [OCHRE, OCHRE])
for q in ((160, 400, 1.6), (96, 440, 1.9), (214, 440, 2.), (60, 420, 1.5), (134, 480, 2.2)):
    sail(*q)

HORIZON, LOW_, MIDDLE_, ZENITH = lin("fbe6d8"), lin("eccbe2"), lin("b9a4e2"), lin("8f88d2")
def heaven(p):
    e = clamp((p.y + 10) / 420)
    c = HORIZON.lerp(LOW_, clamp(e * 6)).lerp(MIDDLE_, clamp((e - .1) * 3)).lerp(ZENITH, clamp((e - .35) * 1.8))
    return c.lerp(lin("fff4ea"), clamp(2.1 * noise.noise(V((p.x * .004, p.y * .02, p.z * .004))) - .15) * clamp(1.1 - e * 1.6) * .8)
dome = [[(sin(a) * cos(e) * 760, sin(e) * 760 - 30, 90 + cos(a) * cos(e) * 760) for a in np.linspace(-pi, pi, 61)] for e in np.radians([-8, 0, 2, 4, 6, 8, 11, 14, 18, 22, 27, 33, 41, 52, 66, 89])]
sheet(sky, dome, heaven, lambda c: V((0, 60, 90)) - c)
highland.MIST = lin("a78fd8")
for x, y, z, r in ((-26, -9, -34, 9), (-6, -13, -32, 9), (15, -14, -36, 10), (32, -14, -24, 9), (-14, -11, -22, 5), (8, -12, -21, 5), (38, -14, -4, 8)):
    cloud(x, y, z, r, 9)                                                # what is left of the night in the hollow under the garden
highland.MIST = lin("d6c0ec")
for _ in range(16):
    z = random.uniform(300, 560)
    cloud(random.uniform(-1, .25) * (100 + z * .6), 22 + (z - 270) * .08 + random.uniform(-3, 5), z, 11 + (z - 200) * .05, 5, air=True)
for x, y, z, r in ((-190, 150, 500, 32), (140, 170, 560, 34), (250, 130, 520, 28), (-40, 200, 580, 26), (60, 96, 600, 24), (200, 80, 610, 22)):
    cloud(x, y, z, r, 7, air=True)

# ---- where the party first sees something: the scene's CameraOverlook ----------------------------------------------------------------------------------

PLACES["lookouts"] = [dict(name=n, at=three(x, path_at(x, z), z), radius=r, pitch=p, distance=d) for n, x, z, r, p, d in
                      (("the valley", 4.2, 18.2, 4.5, 13., 25.), ("the belvedere", 18., 71.8, 4., 12., 24.), ("the brook", 3., 97., 4., 16., 26.), ("the mill", 7.8, 188.8, 4., 13., 25.), ("the coast", 28.5, 253., 6., 13., 29.))]
PLACES["wake"] = three(-3., 0, -2.); PLACES["exit"] = {"at": three(28., PASS_Y, 257.), "size": [14, 3, 4]}
PLACES["ways"] = {k: [three(p[0], p[2], p[1]) for p in v] for k, v in WAYS.items()}

# ---- out ------------------------------------------------------------------------------------------------------------------------------------------------------

def tiles(module, size=40.):
    """The module cut into squares, so that the game only draws those in view."""
    parts, k = {}, 0
    for f in module.faces:
        n = len(f)
        key = (round(-sum(module.verts[i].x for i in f) / n / size), round(-sum(module.verts[i].y for i in f) / n / size))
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
def touches(s):
    """How far a solid reaches into the walkable land."""
    a = radians(s["yaw"])
    return max(inside_at(s["at"][0] + cos(a) * i + sin(a) * k, s["at"][2] - sin(a) * i + cos(a) * k) for i in np.linspace(-.5, .5, 5) * s["size"][0] for k in np.linspace(-.5, .5, 5) * s["size"][2])
PLACES["solids"] = [s for s in PLACES["solids"] if touches(s) > 0]
def road_curbs():
    """A low wall where the last road goes level with the meadow beside it: one sees why one can't go over."""
    kept = random.getstate()                                           # nothing after it changes
    ZONES.insert(0, (222, 231, .5, .5, .5, .12, 1.))
    laid = 0
    for line in CHAINS:
        run = []
        for p in [*line, None]:
            if p is not None and 222 < p[1] < 230.6:
                run.append(p)
                continue
            if len(run) > 4:
                laid += rim(run)
            run = []
    ZONES.pop(0)
    random.setstate(kept)
    print("[land] stones along the last road:", laid)
road_curbs()
modules = [*tiles(ground), *tiles(cliffs), *tiles(stones), *tiles(plants), far, sky, clouds, glows, water, falls, rail, *pieces.values()]
print("[land]", len(modules), "modules, total", sum(m.tris() for m in modules), {m.name[3:]: m.tris() for m in (ground, cliffs, stones, plants, far, clouds, glows, water, *pieces.values())}, "solids", len(PLACES["solids"]))
OUT = next((Path(a[4:]) for a in sys.argv if a.startswith("out=")), ROOT / "FBX")   # elsewhere: to compare before anything changes
if FAST:
    objects = {m.name: m.build() for m in modules}
else:
    OUT.mkdir(parents=True, exist_ok=True)
    for old in OUT.glob("WK_*.fbx"):
        old.unlink()
    objects = export(OUT, modules)
    (OUT / "places.json").write_text(json.dumps(PLACES, indent=1), encoding="utf-8")
objects["WK_Rail"].hide_render = objects["WK_Rail"].hide_viewport = True
for p in PLACES["pieces"]:
    o = objects[p["module"]]
    o.location, o.rotation_euler = (-p["at"][0], -p["at"][2], p["at"][1]), (0, 0, -radians(p["yaw"]))
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=sys.argv[sys.argv.index("fast") + 1] if FAST else str((ROOT if OUT == ROOT / "FBX" else OUT) / "AwakeningLand.blend"), compress=True)
