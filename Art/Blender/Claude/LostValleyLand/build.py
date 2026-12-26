"""Claude's Lost Valley: pear terraces round a deep middle, three homes, a broken aqueduct and the ring tower's hill, as one sculpted
land (docs/DECISIONS.md D51, docs/design/levels/lost-valley.md).

Modelled toward docs/splashart/04-the-lost.png and 05-first-tangle.png: pale stone with moss and gold in it, cream houses under slate,
blossom, washing lines, wheels and arches in a violet haze.
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=01,02]] [fast]
The shape of the ground is in land.py; rock, walls and floors are ../highland.py's. "fast" is a rough look without writing anything.

Coordinates are Unity's own (x east, y up, z north, metres) and every module is placed at the origin:
  LV_Land    the ground                                LV_Cliff   rock broken from it
  LV_Stone   everything built                          LV_Plants  trees, flowers, cloth that hangs still
  LV_Far     the country beyond                        LV_Sky, LV_Cloud, LV_Glow (memory panes, windows)
  LV_Water   river, mere and brooks                    LV_Falls   the flume's fall
  LV_Rail    never shown: where nobody gets further    LV_Boards  never shown: the jetty as a floor
  LV_Arch0 to 11   the twelve arches that the homes put back, south to north, each in its place
Pieces with an origin of their own: LV_Wheel (round z), LV_Seat (hangs from its pin), LV_Crank, LV_Brake, LV_Pole, LV_Cloths, LV_Bell,
LV_Kite, LV_Ribbon, LV_Oven's fire LV_Fire, LV_Loaf. places.json says where they go.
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
import land
from land import *

random.seed(121)
FAST = "fast" in sys.argv
mats = {n: material("LV_" + n, "ffffff") for n in ("painted", "leafy", "cloth", "far", "sky", "cloud", "glow", "water", "unseen")}
ground, cliffs, stones = Module("LV_Land", mats["painted"]), Module("LV_Cliff", mats["painted"]), Module("LV_Stone", mats["painted"])
plants, far, glows = Module("LV_Plants", mats["leafy"]), Module("LV_Far", mats["far"]), Module("LV_Glow", mats["glow"])
sky, clouds = Soft("LV_Sky", mats["sky"]), Soft("LV_Cloud", mats["cloud"])
water, falls = Module("LV_Water", mats["water"]), Module("LV_Falls", mats["water"])
rail, floor_ = Module("LV_Rail", mats["unseen"]), Module("LV_Boards", mats["unseen"])
pieces = {}
def piece(name, stuff="painted"):
    pieces[name] = Module("LV_" + name, mats[stuff])
    return pieces[name]
PLACES = {"solids": [], "lamps": []}
three = lambda *p: [round(float(k), 3) for k in p]
def block(x, y, z, w, h, d, yaw=0.):
    """Something nobody walks through: a box that stands on y."""
    PLACES["solids"].append({"at": three(x, y + h / 2, z), "size": three(w, h, d), "yaw": round(float(yaw), 2)})

# ---- the land measured once -------------------------------------------------------------------------------------------------

NORTH = 256
near = Survey(-104, 108, -46, NORTH + 3)
_key = ROOT / "__pycache__" / (hashlib.sha1((ROOT / "land.py").read_bytes() + (ROOT.parent / "landkit.py").read_bytes()).hexdigest()[:12] + ".npz")
if _key.exists():
    INSIDE, PATH, GROUND, BEDS = (np.load(_key)[k] for k in ("inside", "path", "ground", "beds"))
else:
    INSIDE, PATH = on_land(near.x, near.z)
    GROUND, BEDS = height(near.x.ravel(), near.z.ravel()).reshape(near.x.shape), beds(rise(near.x, near.z), near.x, near.z)
    _key.parent.mkdir(exist_ok=True)
    np.savez_compressed(_key, inside=INSIDE, path=PATH, ground=GROUND, beds=BEDS)
PATCH, FINE = rough(near.x, near.z, 6, 473), rough(near.x, near.z, 1.4, 477, 2)
LEVELS_ = np.full(near.x.shape, -99.)                                   # the height of the water over a place, if it has any
for _line, _ in WATERS:
    _w, _level = trail(near.x, near.z, [_line])
    LEVELS_ = np.where((_w > -1.6) & (GROUND < _level + .1), np.maximum(LEVELS_, _level), LEVELS_)
at_ = lambda field: (lambda x, z: near.at(field, x, z))
inside_at, path_at, ground_at, patch_at, fine_at = (at_(f) for f in (INSIDE, PATH, GROUND, PATCH, FINE))
def wet(x, z, by=0.):
    i, k = int(round((x - near.x0) / near.step)), int(round((z - near.z0) / near.step))
    n = max(0, int(by / near.step))
    return bool((LEVELS_[max(0, k - n):k + n + 1, max(0, i - n):i + n + 1] > -50).any())
MOUTHS = [((ARCHES["x"], PIERS[0]), 3.), ((ARCHES["x"], PIERS[-1] - 2.6), 3.6), (((JETTY[0] + JETTY[1]) / 2, 53.8), 2.9), ((-53.6, 46.2), 2.4), ((-50.6, 46.2), 2.4)]
opened = lambda x, z, by=0.: any(math.hypot(x - p, z - q) < r + by for (p, q), r in MOUTHS)
free = lambda x, z, by=0.: not opened(x, z, by - .5)

# ---- colours ----------------------------------------------------------------------------------------------------------------

MASONRY = [lin(h) for h in ("ddd0cc", "cdbfc4", "e8dcd2", "bfb0ba", "d5c7c6")]
PAVERS = [lin(h) for h in ("e6d9cf", "d6c8c5", "eee3d6", "c9bbbd", "dfd1ca")]
CRAG_ = [lin(h) for h in ("b9abc0", "c6b9c8", "a798b4", "d2c6cd", "b0a1ba")]
MEADOW, MEADOW_DARK, MEADOW_LIT = lin("b3b87c"), lin("8f9d72"), lin("d2cd97")
EARTH, SILT = lin("b39f9d"), lin("94869f")
MOSS_, MOSS_LIT_ = lin("98a162"), lin("b6b97c")
BLOSSOM = [lin(h) for h in ("f7e6f3", "eecbeb", "dcaee6", "fcf1f6", "cd9adf")]
LEAVES = [lin(h) for h in ("7e8f4e", "94a35c", "68793f")]
PEAR_ = [lin(h) for h in ("e3c257", "d6ad48", "efd67c")]
TRUNK = [lin(h) for h in ("5a4048", "4b343f", "684c50")]
TIMBERS = [lin(h) for h in ("5f4751", "523c49", "6f555a", "7d6163")]
PLANK = [lin(h) for h in ("8d6f6f", "7d6164", "9a7b77", "86696b")]
PLASTER = [lin(h) for h in ("efe4d3", "e5d8ca", "f6eddf", "dccdc3")]
SLATE = [lin(h) for h in ("766a90", "6a5e84", "83779b")]
LINEN, MAUVE, PLUM, ROSE = lin("f5edea"), lin("b98fae"), lin("7d4f73"), lin("d99db0")
VIOLET, PALE, HAZE = lin("8d62e6"), lin("e6d4ff"), lin("bda6e2")
AIR = lin("b8a2de")
def aired(c, x, z):
    d = math.hypot(x, z - 90)
    return c.lerp(AIR, 1 - math.exp(-max(0, d - 95) / 170))
settle(inside_at=inside_at, path_at=path_at, ground_at=ground_at, patch_at=patch_at, fine_at=fine_at, built_at=inside_at, free=free, aired=aired, near=near,
       cliffs=cliffs, stones=stones, plants=plants, lights=glows, far=far, clouds=clouds,
       CRAG=CRAG_, WARM=lin("d8c3bd"), DEEP=lin("7d6d98"), SNOW=MEADOW, SNOW_BLUE=MEADOW_DARK,
       PACKED=lin("c4b4ae"), GROUT=lin("a39390"), MIST=lin("c3b0e6"), PAVE=PAVERS, MASON=MASONRY, TILE=SLATE, CRIMSON=MAUVE, CRIMSON_DARK=TIMBERS[1], GOLD=lin("c49a45"), GOLD_LIT=lin("ecca7c"))
GOLD_, GOLD_LIT_ = highland.GOLD, highland.GOLD_LIT
bedrock, distant = highland.bedrock, highland.distant
def rock_at(x, y, z, bit=0.):
    """The valley's rock lies in broad flat beds, some paler, with moss on their upper edges."""
    patch = patch_at(x, z)
    layer = y / 1.15 + patch * .5 + .35 * noise.noise(V((x * .18, y * .4, z * .18)))
    k, t = int(math.floor(layer)), layer - math.floor(layer)
    c = CRAG_[(k * 3) % 5].lerp(CRAG_[(k * 3 + 3) % 5], clamp((t - .8) / .2)) * (1.05 - .2 * clamp(1 - t * 3.2))
    c = c.lerp(highland.WARM, clamp(patch * .8 - .05 + bit * .25, 0, .55))
    return c.lerp(highland.DEEP, clamp(.55 * noise.noise(V((x * .5, y * .35, z * .5))) - .1 - bit * .15, 0, .3))
settle(rock_at=rock_at)
rows_ = lambda n: np.linspace(0, 1, n)

# ---- what the camera must see -------------------------------------------------------------------------------------------------
# It looks north, 29 degrees down, from 18 m south of the party: whatever stands higher than that line hides somebody.

_sx, _sz = np.meshgrid(np.arange(-70, 74, 1.), np.arange(-28, 252, 1.))
_in, _y = on_land(_sx, _sz)
_keep = _in > .4
SEEN = np.concatenate([np.stack([_sx[_keep], _sz[_keep]], -1), [(x, z) for x in (-1.6, 0, 1.6) for z in np.arange(PIERS[0], PIERS[-1])], [(x, z) for x in (-54.4, -53, -51.6) for z in (49.6, 51, 52.4)]])
SEEN_Y = np.concatenate([_y[_keep], np.full(3 * len(np.arange(PIERS[0], PIERS[-1])), BELL), np.full(9, MILL)])
def veils(x, z, half, top, deep=0.):
    """How many square metres of the way something this wide and high hides."""
    back = SEEN[:, 1] - z - deep
    return int(((np.abs(SEEN[:, 0] - x) < half + .7) & (back > 0) & (back < 20.5) & (SEEN_Y + 1. + .554 * back < top)).sum())
highland.hides = lambda x, z, top, inside_at=None: veils(x, z, .8, top) > 0
hides = highland.hides

# ---- the ground ---------------------------------------------------------------------------------------------------------------

def lay_ground():
    fine = 1. if FAST else .5
    xs, zs = spread((-104, -72, 2), (-72, 74, fine), (74, 108, 2)), spread((-46, -30, 2), (-30, 250, fine), (250, NORTH + 2, 1))
    x, z = np.meshgrid(xs, zs)
    inside, path = on_land(x, z)
    step = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    loose, rng = np.where(inside < -.7, .3, 0) * step, np.random.default_rng(121)
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    y, (inside, path) = height(x.ravel(), z.ravel()).reshape(x.shape), on_land(x, z)
    n, m, index, points, faces, colors = len(xs), len(zs), {}, [], [], []
    def corner(k, i):
        if (k, i) not in index:
            index[k, i] = len(points)
            points.append(V((x[k, i], y[k, i], z[k, i])))
        return index[k, i]
    def paint(k, i, up, tone):
        px, py, pz, w = x[k, i], y[k, i], z[k, i], inside[k, i]
        bit, patch = fine_at(px, pz), patch_at(px, pz)
        if wet(px, pz) and w < 0:
            return SILT.lerp(EARTH, clamp(.4 + patch * .6)) * tone
        c = MEADOW.lerp(MEADOW_DARK, clamp(.42 + patch * .85 - bit * .3)).lerp(MEADOW_LIT, clamp(-patch * 1.3 - .25, 0, .7))
        c = c.lerp(BLOSSOM[1], clamp(2.4 * (noise.noise(V((px * .5, 4, pz * .5))) + noise.noise(V((px * .06, 8, pz * .06))) - .42), 0, .55))
        if py < -2 and w < -.2:                                         # the deep: moss and violet earth
            c = c.lerp(SILT, clamp((-2 - py) * .16 + patch * .3, 0, .75))
        if up < .74 and w < .1:
            c = rock_at(px, py, pz, bit).lerp(MOSS_, clamp(.5 * noise.noise(V((px * .2, py * .3, pz * .2))) + (up - .5), 0, .5))
            return c * tone
        if w > -.35:
            sod = noise.noise(V((px * .19, 6, pz * .19))) + .4 * bit        # where the paving is gone, grass has come back
            return c.lerp(highland.GROUT.lerp(EARTH, .88), clamp((w + .35) * 1.7 + bit * .4, 0, .9) * clamp(.95 - sod * 1.4, .3, 1)) * (.82 + .18 * tone)
        return c * tone
    for k in range(m - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            flat = abs(y[ring[0]] - y[ring[2]]) <= abs(y[ring[1]] - y[ring[3]])
            for tri in ((0, 1, 2), (0, 2, 3)) if flat else ((0, 1, 3), (1, 2, 3)):
                q = [ring[t] for t in tri]
                a, b, c = (V((x[p], y[p], z[p])) for p in q)
                normal = (b - a).cross(c - a).normalized()
                tone = .8 + .2 * max(0, normal.dot(SUN)) + random.uniform(-.025, .025) * (1 if normal.y > .7 else 2.2)
                faces.append([corner(*p) for p in q])
                colors.append([paint(*p, normal.y, tone) for p in q])
    ground.add(points, faces, colors)
lay_ground()

gx, gz = np.arange(-72, 74, .25), np.arange(-32, 252, .25)
EDGE = contour(on_land(*np.meshgrid(gx, gz))[0] + .06, gx, gz)
KEPT = [piece_ for piece_ in EDGE if not opened(*((p + q) / 2 for p, q in zip(*piece_)), -.6)]
for a, b in KEPT:
    low = min(path_at(*a), path_at(*b))
    points = [V((p[0], low + h, p[1])) for p in (a, b) for h in (-1.4, 4.2)]
    rail.add(points, [[0, 1, 3, 2]], [WHITE])
    rail.add(points, [[2, 3, 1, 0]], [WHITE])

# ---- rock ----------------------------------------------------------------------------------------------------------------------

def on_wall(x, z):
    """Where the orchard's dry walls stand instead of rock."""
    return ground_at(x, z) > 1.5 and float(orchard(np.array(x), np.array(z))) > .5 and abs(x) < 78

def rocks():
    faces = np.where(GROUND > -50, GROUND, 0)
    gz_, gx_ = np.gradient(GROUND, near.step)
    steep, count, level = np.hypot(gx_, gz_), 0, -9.
    while level < 36:
        bed, here = random.uniform(1.9, 3.), []
        for a, b in contour(faces[::2, ::2] - level, near.x[0, ::2], near.z[::2, 0]):
            x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
            if not (-98 < x < 102 and -28 < z < NORTH - 4) or random.random() < .25:
                continue
            i, k = int((x - near.x0) / near.step), int((z - near.z0) / near.step)
            s = steep[k, i]
            if abs(x + 53) < 8 and abs(z - 47.6) < 5.5 or s < 1. or gz_[k, i] < -.5 * s or on_wall(x, z) or wet(x, z, .8) and level > -5:
                continue
            w = random.choice((random.uniform(1.8, 3.2), random.uniform(3., 5.4), random.uniform(4., 6.4)))
            if any(abs(x - p) < 5 and math.hypot(x - p, z - q) < (w + r) * .48 for p, q, r in here) or noise.noise(V((x * .15, level, z * .15))) > .24:
                continue
            nx, nz = -gx_[k, i] / s, -gz_[k, i] / s
            deep, tall = random.uniform(1.6, 2.8), bed * random.uniform(1.05, 1.4)
            back = deep * .5 - random.uniform(.1, .6)
            cx, cz, cy = x - nx * back, z - nz * back, level + bed * .45 + random.uniform(-.4, .3)
            # It may reach in under a way, but not up through it.
            on = [(cx - nz * w * e + nx * deep * f, cz + nx * w * e + nz * deep * f) for e in (-.5, 0, .5) for f in (-.5, 0, .5)]
            if any(inside_at(*q) > -.35 and cy + tall * .56 > path_at(*q) - .5 for q in on) or veils(cx, cz, w / 2, cy + tall / 2) or opened(cx, cz, 1.5) and cy + tall / 2 > ground_at(x - nx, z - nz):
                continue
            here.append((x, z, w)); count += 1
            rock((cx, cy, cz), (w, tall, deep), degrees(math.atan2(nx, nz)) + random.uniform(-10, 10), random.uniform(-5, 4), random.uniform(-4, 4), n=random.choice((12, 15)))
        level += bed * .8
    placed, tries = 0, 0
    while placed < 260 and tries < 30000:
        tries += 1
        x, z = random.uniform(-80, 82), random.uniform(-28, 240)
        h, r = ground_at(x, z), random.uniform(.25, .8) if random.random() < .8 else random.uniform(.9, 1.7)
        if inside_at(x, z) > -r - .3 or veils(x, z, r, h + r * 1.2) or opened(x, z, r + 1) or max(abs(ground_at(x + 1, z) - h), abs(ground_at(x, z + 1) - h)) > 1.1:
            continue
        rock((x, h + r * .22, z), (r * 2, r * random.uniform(1.1, 1.7), r * random.uniform(1.4, 2)), random.uniform(0, 180), random.uniform(-14, 14), random.uniform(-14, 14), n=11, bevel=.05)
        placed += 1
    print("[land] slabs", count, "boulders", placed)
settle(SNOW=MOSS_LIT_, SNOW_BLUE=MOSS_)
rocks()

def dry_walls():
    """The terraces' walls: three or four courses of field stone where the ground steps."""
    many = 0
    for level in range(-1, 24):
        for (a, b) in contour(BEDS[::2, ::2] - level - .93, near.x[0, ::2], near.z[::2, 0]):
            x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
            if abs(x) > 76 or not -30 < z < 236 or not on_wall(x, z) or inside_at(x, z) > -1.2 or wet(x, z, 1.) or random.random() < .3:
                continue
            gx1, gz1 = ground_at(x + .9, z) - ground_at(x - .9, z), ground_at(x, z + .9) - ground_at(x, z - .9)
            s = math.hypot(gx1, gz1)
            if s < 1.1 or gz1 < -.35 * s:
                continue
            nx, nz = -gx1 / s, -gz1 / s
            foot, top = ground_at(x + nx * .9, z + nz * .9), ground_at(x - nx * .8, z - nz * .8)
            y = foot - .1
            while y < min(top + .2, foot + 2.6):
                tall, w = random.uniform(.42, .66), random.uniform(.7, 1.25)
                out = .34 - .1 * (y - foot)
                p, q = x + nx * out + nz * random.uniform(-.2, .2), z + nz * out - nx * random.uniform(-.2, .2)
                if inside_at(p, q) < -.6 and not veils(p, q, w / 2, y + tall):
                    stone(stones, (p, y + tall / 2, q), (w, tall, .7), degrees(math.atan2(nx, nz)) + random.uniform(-5, 5), rough=.09, chips=0, tint=random.choice(MASONRY).lerp(CRAG_[2], random.uniform(.1, .5)), bevel=0, ao=.3, moss=.35)
                    many += 1
                y += tall
    print("[land] wall stones", many)
dry_walls()

# ---- water ----------------------------------------------------------------------------------------------------------------------

def stream(line, foamy=0., speed=.5, first=0, last=None, more=1.2):
    """A ribbon of water along a line: vertex red is foam, green how fast it runs; uvs are metres."""
    line = line[first:last]
    points, faces, colors, uvs, along = [], [], [], [], 0.
    n = 7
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
            rim = lambda j: clamp(.55 - .5 * abs(points[j].y - ground_at(points[j].x, points[j].z)) * 2, 0, .55)
            faces.append(f); colors.append([V((clamp(foamy + rim(j)), speed, 0)) for j in f])
    water.add(points, faces, colors, uvs)
stream(FLOW, 0., .55, more=2.5); stream(STILL, 0., .05, more=3.); stream(RACE, .1, .8, last=-3, more=.7); stream(UNDERMILL, .15, .7, more=.8); stream(LAST, .2, .8, more=.8)

# ---- roads and walls ------------------------------------------------------------------------------------------------------------

def paved(nodes, first=0, last=None, keep=-.3):
    line = curve(nodes, 1.7)[first:last]
    for k in range(len(line) - 2):
        a, b, c = line[k], line[k + 1], line[k + 2]
        if any(math.hypot(b[0] - cx, b[1] - cz) < r - .4 for (cx, cz), r, _ in LEVELS):
            continue                                                   # a room has its own paving
        road([beside(a, b, a[3] * .96, 1), beside(b, c, b[3] * .96, 1), beside(b, c, b[3] * .96, -1), beside(a, b, a[3] * .96, -1)], math.atan2(b[1] - a[1], b[0] - a[0]), (.45, 1.5), keep)
settle(SNOW=MEADOW, SNOW_BLUE=MEADOW_DARK)
for (cx, cz), r, level in LEVELS:
    if (cx, cz) != MIDDLE and level != SHOAL:
        road([(cx + cos(t) * (r + .4), cz + sin(t) * (r + .4)) for t in np.linspace(0, 2 * pi, 25)[:-1]], random.uniform(0, 1), (.6, 2.), keep=-.2)
for nodes in (ENTRY, TO_MILL, UNDER, TO_WASH, BACK, HILL, ONWARD):
    paved(nodes)
settle(SNOW=MOSS_LIT_, SNOW_BLUE=MOSS_)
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
            out.append(line[::3] + [line[-1]])
    return out
for line in chains():
    if sum(p[1] for p in line) / len(line) < 47 and all(path_at(*p) < 0 for p in line[::6]):
        continue                                                       # nobody built a wall round the shoal
    masonry(line, 9, parapet=.46, gap=4.7, lamps=0)
CX, CZ = MIDDLE
ring_floor(CX, CZ, TOWER, RADIUS, PAVERS, ((5., .5), (11.4, .55)), MOSS_, .06)
for r in (5.08, 5.42, 11.48, 11.87, 16.4):
    inlaid(CX, CZ, TOWER, r)

# ---- what the homes are made of ---------------------------------------------------------------------------------------------------

GLASS, GLASS_LIT = lin("4a3c68"), lin("ecd9ff")
def window(x, y, z, w, h, lit=False):
    """A window that faces the camera, with shutters."""
    box(glows if lit else stones, (x, y, z - .02), (w, h, .1), tint=GLASS_LIT if lit else GLASS, bevel=0, ao=.2, jitter=.03)
    box(stones, (x, y, z - .08), (.06, h, .05), tint=TIMBERS[2], bevel=0, ao=0)
    box(stones, (x, y + h * .1, z - .08), (w, .06, .05), tint=TIMBERS[2], bevel=0, ao=0)
    for sy in (-1, 1):
        box(stones, (x, y + sy * (h / 2 + .06), z - .07), (w + .26, .13, .2), tint=TIMBERS[2], bevel=.015, ao=0)
    for sx in (-1, 1):
        box(stones, (x + sx * (w / 2 + .3), y, z - .06), (.46, h + .06, .07), roll=random.uniform(-3, 3), tint=random.choice((MAUVE, PLUM)) * random.uniform(.9, 1.05), bevel=.015, ao=.2)

def cottage(x, z, w, d, h, floors=1, y=None, chimney=True, lit=.35):
    """A cream house under slate on a foot of field stone. Its front looks at the camera."""
    corners = [ground_at(x + sx * w / 2, z + sz * d / 2) for sx in (-1, 0, 1) for sz in (-1, 0, 1)]
    y = max(corners) + .25 if y is None else y
    level = y
    while level > min(corners) - .4:
        s = 1 + (y - level) * .012
        at_x = x - w / 2 * s - .25
        while at_x < x + w / 2 * s + .1:
            long = random.uniform(.9, 1.7)
            stone(stones, (min(at_x + long / 2, x + w / 2 * s), level - .3, z - d / 2 * s - .12), (long, .6, .8), rough=.05, chips=random.choice((1, 2)), tint=random.choice(MASONRY).lerp(CRAG_[1], .2), bevel=.05, ao=.2, moss=.2)
            at_x += long
        for sx in (-1, 1):
            stone(stones, (x + sx * (w / 2 * s + .05), level - .3, z), (.7, .6, d * s + .3), rough=.04, chips=1, tint=random.choice(MASONRY).lerp(CRAG_[1], .2), bevel=.05, ao=.2)
        level -= .58
    base, wide, deep, tint = y, w, d, random.choice(PLASTER)
    for k in range(floors):
        box(stones, (x, base + h / 2, z), (wide, h, deep), tint=tint, bevel=.04, ao=.22, jitter=.02)
        for sx in (-1, 1):
            box(stones, (x + sx * (wide / 2 - .05), base + h / 2, z - deep / 2 + .03), (.24, h, .22), tint=TIMBERS[2], bevel=.02, ao=.1)
        for sy in (.03, .97):
            box(stones, (x, base + h * sy, z - deep / 2 - .02), (wide, .16, .12), tint=TIMBERS[2], bevel=.015, ao=0)
        n = max(2, int(wide / 1.9))
        door = random.randrange(n) if k == 0 else -1
        for i in range(n):
            cx = x - wide / 2 + (i + .5) * wide / n
            if i == door:
                box(stones, (cx, base + h * .4, z - deep / 2 - .03), (1., h * .8, .12), tint=TIMBERS[1], bevel=.03, ao=.3)
                box(stones, (cx, base + h * .82, z - deep / 2 - .08), (1.3, .16, .24), tint=TIMBERS[2], bevel=.02, ao=0)
            else:
                window(cx, base + h * .57, z - deep / 2, .72, h * .38, random.random() < lit)
        base += h
    tall = min(wide, deep) * .46
    roof(stones, (x, base, z), wide, deep, tall, .55, .16, max(.1, (wide - deep) / 2 + .35), steps_=6, sides=5, snow=9, tints=SLATE, eave=TIMBERS[1])
    if chimney:
        side = random.choice((-1, 1))
        for k in range(3):
            stone(stones, (x + side * wide * .27, base + tall * .5 + k * .5, z + .2), (.62, .5, .62), rough=.03, chips=1, tint=random.choice(MASONRY), bevel=.03)
        box(stones, (x + side * wide * .27, base + tall * .5 + 1.35, z + .2), (.8, .12, .8), tint=MASONRY[1], bevel=.03)
    block(x, min(corners) - .5, z, w + .3, base - min(corners) + 1, d + .3)

homes = []
def settle_in(x, z, w, d, h, floors=1, y=None, name=None, most=2, dry=True, **kw):
    foot = max(ground_at(x + sx * w / 2, z + sz * d / 2) for sx in (-1, 0, 1) for sz in (-1, 0, 1)) + .25 if y is None else y
    edge = max(inside_at(x + sx * (w * .5 + .5), z + sz * (d * .5 + .5)) for sx in (-1, 0, 1) for sz in (-1, 0, 1))
    hidden = veils(x, z, w / 2, foot + h * floors + min(w, d) * .46 + .2)
    if edge > -.2 or hidden > most or any(abs(x - p) < (w + s) / 2 + 1. and abs(z - r) < (d + t) / 2 + 1.4 for p, r, s, t in homes) or dry and wet(x, z, max(w, d) / 2 + .6):
        if name:
            print("[land]", name, "does not fit: edge %.1f, hides %d" % (edge, hidden))
        return False
    homes.append((x, z, w, d)); cottage(x, z, w, d, h, floors, y, **kw)
    return True
# The three homes themselves, then their neighbours.
settle_in(-63.4, 63., 6.4, 6., 2.9, 2, MILL + .1, "the mill", 9, False, lit=.7)
settle_in(-57.4, 81.4, 6., 4.6, 2.7, 1, None, "beside the mill"); settle_in(-61., 90.5, 5., 4.2, 2.6, 1, None, "above the mill")
settle_in(40.6, 82.6, 6.6, 4.8, 2.8, 1, None, "washing west", 4, lit=.7); settle_in(50.4, 84.4, 5.4, 4.6, 2.7, 2, None, "washing east", 4)
settle_in(69.5, 58., 5., 4.6, 2.7, 2, None, "washing upper", 4)
settle_in(14., 120.4, 6.4, 4.6, 2.8, 1, .1, "market west", 4, False, lit=.7); settle_in(23.6, 121., 6., 4.8, 2.8, 2, .1, "market middle", 4, False); settle_in(33.6, 119.6, 5.6, 4.6, 2.7, 1, .1, "market east", 4, False); settle_in(43.6, 113.4, 6., 4.6, 2.8, 2, None, "market road", 4, False)
tries = 0
while tries < 14000 and len(homes) < 30:
    tries += 1
    zone = random.choice(((-78, -58, 60, 128), (60, 82, 40, 112), (40, 70, 106, 118), (-30, -12, 158, 200), (18, 46, 160, 196), (18, 44, 10, 40), (-46, -20, 4, 30)))
    settle_in(random.uniform(*zone[:2]), random.uniform(*zone[2:]), random.uniform(4.2, 6.4), random.uniform(3.8, 4.8), random.uniform(2.5, 2.9), random.choice((1, 1, 2)))
print("[land] houses", len(homes))

# ---- the aqueduct -------------------------------------------------------------------------------------------------------------------

WIDE = 5.6                                                             # the masonry from side to side; the channel between its walls is 4.8
def course(module, y, z, tall, deep, wide=WIDE, tint=None, **kw):
    """One bed of a pier or a vault: two or three stones across."""
    at_x, n = -wide / 2, random.choice((2, 3))
    cuts = sorted([-wide / 2] + [(-.5 + (i + 1) / n + random.uniform(-.08, .08)) * wide for i in range(n - 1)] + [wide / 2])
    for a, b in zip(cuts, cuts[1:]):
        stone(module, ((a + b) / 2, y, z), ((b - a) * .985, tall * .99, deep), rough=.04, chips=random.choice((0, 1, 1, 2)), tint=tint or random.choice(MASONRY), bevel=.05, ao=.12, **kw)

def arch(k):
    """The k-th arch with half of each of its piers."""
    m, z0, z1 = piece(f"Arch{k}"), PIERS[k], PIERS[k + 1]
    great, y = z1 - z0 > 20, ARCHES["y"]
    half = 1.05 if great else .62
    r, mid = (z1 - z0) / 2 - half, (z0 + z1) / 2
    high = 8.2 if great else r                                         # how far the vault rises
    spring = y - .75 - .8 - high
    for z, side in ((z0, 1), (z1, -1)):
        foot = min(ground_at(x, z) for x in (-2, 0, 2)) - .3
        level = spring
        while level > foot:
            tall = random.uniform(.8, 1.1)
            course(m, level - tall / 2, z + side * half / 2, tall, half * (1 + (spring - level) * .006), WIDE * (1 + (spring - level) * .004), moss=.12)
            level -= tall
        course(m, spring + .02, z + side * (half / 2 + .06), .34, half + .26, WIDE + .3, MASONRY[2])
        fill = spring + .2                                              # the haunches
        while fill < y - .8:
            t = clamp((fill + .4 - spring) / high)
            inner = r * math.sqrt(max(0, 1 - t * t))
            deep = half + r - inner - .35
            course(m, fill + .4, z + side * max(deep, half) / 2, .8, max(deep, half), WIDE - .3)
            fill += .8
    n = max(9, int(pi * (r + high) / 2 / .85)) | 1
    for i in range(n):
        t = pi * (i + .5) / n
        c, u = V((0, spring + sin(t) * (high + .38), mid + cos(t) * (r + .38))), V((0, cos(t) * high, -sin(t) * r))
        long = u.length * pi / n * 1.07
        stone(m, c, (WIDE, .78, long), rough=.03, chips=random.choice((0, 1)), tint=random.choice(MASONRY) * (1.05 if i == n // 2 else 1), pitch=degrees(math.atan2(u.y, -u.z)) + 180, bevel=.05, ao=.1)
    z = z0
    while z < z1 - .05:                                                # the channel's floor and its low walls
        long = min(random.uniform(1., 1.6), z1 - z)
        if z1 - z - long < .5:
            long = z1 - z
        course(m, y - .4 + random.uniform(-.012, .012), z + long / 2, .78, long * .985, WIDE, random.choice(PAVERS))
        for sx in (-1, 1):
            stone(m, (sx * (WIDE / 2 - .22), y + .24, z + long / 2), (.46, .5, long * .97), rough=.03, chips=random.choice((0, 1, 1)), tint=random.choice(MASONRY), bevel=.04, moss=.25)
        z += long
    line = [V((-WIDE / 2 - .06, y + .1 + .1 * sin(q * 9 + k), z0 + (z1 - z0) * q)) for q in rows_(max(3, int((z1 - z0) / 2)))]
    for a, b in zip(line, line[1:]):                                   # the network's gold along its flank
        for sx in (1, -1):
            tube(m, V((a.x * sx, a.y, a.z)), V((b.x * sx, b.y, b.z)), .075, .075, GOLD_LIT_, n=6, bevel=0, ao=0)
            lump(m, V((b.x * sx, b.y, b.z)), .13, GOLD_LIT_, squash=1, n=7, bevel=0, ao=0)
for k in range(len(PIERS) - 1):
    arch(k)
PLACES["arches"] = [[PIERS[k], PIERS[k + 1]] for k in range(len(PIERS) - 1)]
for k, z in enumerate(PIERS[1:-1]):                                    # what is left of the piers before that
    deep = 2.1 if z in (77., 108.) else 1.24
    foot = min(ground_at(x, z) for x in (-2, 0, 2)) - .4
    top = foot + random.uniform(2.2, 7.5)
    if z == 108.:
        top = min(top, -1.2)                                            # beside the market road: nothing may hide it
    level = foot
    while level < top:
        tall = random.uniform(.8, 1.1)
        course(stones, level + tall / 2, z, tall, deep * .96, WIDE * .97 * (1 if level < top - 1.4 else random.uniform(.5, .9)), moss=.3)
        level += tall
    for _ in range(4):
        x, q = random.uniform(-6, 6), z + random.uniform(-3, 3)
        if inside_at(x, q) < -1.4 and not veils(x, q, .9, ground_at(x, q) + 1):
            stone(stones, (x, ground_at(x, q) + .2, q), (random.uniform(.8, 1.7), random.uniform(.6, .9), random.uniform(.7, 1.1)), random.uniform(0, 180), pitch=random.uniform(-20, 20), roll=random.uniform(-20, 20), tint=random.choice(MASONRY), rough=.07, bevel=.05, moss=.4)

def arch_gate(x, y, z, half, tall, thick=1.4, veined=True, tints=MASONRY):
    """Two piers and a round arch of cut stone, with the network's gold on it."""
    for e in (-1, 1):
        for k in range(int(tall / .7)):
            stone(stones, (x + e * (half + thick / 2), y + .35 + k * .7, z), (thick, .69, thick), rough=.04, chips=2, tint=random.choice(tints), bevel=.06, moss=.2)
        block(x + e * (half + thick / 2), y - .2, z, thick, tall + 2, thick)
    n, r = 13, half + thick / 2
    for i in range(n):
        t = pi * (i + .5) / n
        stone(stones, (x + cos(t) * r, y + tall + sin(t) * r, z), (pi * r / n * 1.06, thick, thick * .94), rough=.03, chips=1, tint=random.choice(tints), roll=degrees(t) - 90, bevel=.05, moss=.3)
    if veined:
        line_ = [(-half - thick / 2, .2), (-half - thick * .6, tall * .5), (-half - thick * .4, tall)] + [(cos(t) * (half + thick * .54), tall + sin(t) * (half + thick * .54)) for t in np.linspace(pi * .9, pi * .1, 9)] + [(half + thick * .5, tall * .4), (half + thick * .3, .1)]
        for p, q in zip(line_, line_[1:]):
            a, b = V((x + p[0], y + p[1], z - thick * .54)), V((x + q[0], y + q[1], z - thick * .54))
            tube(stones, a, b, .085, .085, GOLD_LIT_, n=6, bevel=0, ao=0)
            lump(stones, b, .14, GOLD_LIT_, squash=1, n=7, bevel=0, ao=0)
arch_gate(0, BELL, 45.4, 2.75, 2.8)
arch_gate(0, NORTH_BANK - .1, 153.6, 2.75, 2.1, veined=False)
PLACES["bell"] = three(0, BELL + 5.4, 45.4)

# ---- the mill: flume, great wheel, jetty -----------------------------------------------------------------------------------------------

WX, WY, WZ = WHEEL["at"]
for k in range(9):                                                     # the flume from the race to the wheel's crown
    x = -65.6 + k * .98
    box(stones, (x, 6.05, WZ), (1.02, .1, 1.9), tint=random.choice(PLANK), bevel=.015, ao=.1)
    for s in (-1, 1):
        box(stones, (x, 6.45, WZ + s * .95), (1.02, .8, .1), tint=random.choice(PLANK) * .92, bevel=.015, ao=.2)
    if k % 2 == 0:
        for s in (-1, 1):
            foot = ground_at(x, WZ + s * 1.05) - .4
            tube(stones, (x, foot, WZ + s * 1.25), (x, 6.9, WZ + s * 1.05), .16, .13, random.choice(TIMBERS), n=7, bevel=.02)
        box(stones, (x, 5.9, WZ), (.2, .2, 2.6), tint=TIMBERS[1], bevel=.02)
water.add([V(p) for p in ((-66.5, 6.55, WZ - .9), (-66.5, 6.55, WZ + .9), (-57.7, 6.5, WZ + .9), (-57.7, 6.5, WZ - .9))], [[0, 1, 2, 3]], [V((.12, .9, 0))], [(-.9, 0), (.9, 0), (.9, 9), (-.9, 9)])
rows = [[V((-57.7 - .1 * e * e - 1.2 * t ** .55 + (1.9 * t if t > .02 else 0) * 0, 6.5 - 12.2 * t ** 1.25, WZ + e * .85)) for e in (-1, -.4, .3, 1)] for t in rows_(10)]
pts = [p for r in rows for p in r]
for k in range(9):
    for i in range(3):
        f = [k * 4 + i, k * 4 + i + 1, (k + 1) * 4 + i + 1, (k + 1) * 4 + i]
        for g in (f, f[::-1]):
            falls.add([pts[j] for j in g], [[0, 1, 2, 3]], [V((.3 + .6 * (k > 6), 1, 0))], [((j % 4) * .6, (j // 4) * 1.35) for j in g])

x0, x1, z0, z1 = JETTY
for k in range(int((z1 - z0) / .42)):
    box(stones, ((x0 + x1) / 2, MILL - .05 + random.uniform(-.01, .01), z0 + .21 + k * .42), (x1 - x0 + random.uniform(-.1, .15), .12, .4), random.uniform(-.8, .8), tint=random.choice(PLANK), bevel=.018, ao=.05)
for x in (x0 + .25, x1 - .25):
    box(stones, (x, MILL - .24, (z0 + z1) / 2), (.22, .28, z1 - z0), tint=TIMBERS[1], bevel=.02)
    for z in (z0 + .3, z0 + 2.6):
        tube(stones, (x, ground_at(x, z) - .6, z), (x, MILL + 1.02, z), .15, .12, random.choice(TIMBERS), n=8, bevel=.02)
    rope((x, MILL + .86, z0 + .3), (x, MILL + .86, z0 + 2.6), .08, .035, 4)
floor_.add([V((x0, MILL, z0)), V((x0, MILL, z1)), V((x1, MILL, z1)), V((x1, MILL, z0))], [[0, 1, 2, 3]], [WHITE])
# Each side's rail goes on to the nearest end of the yard's: through the gap there one got out into the whole valley.
yard_end = lambda x, z: min((p for piece_ in KEPT for p in piece_ if path_at(*p) > MILL - 1), key=lambda p: math.hypot(p[0] - x, p[1] - z))
for a, b in [((x, z0), (x, z1 - 1.)) for x in (x0, x1)] + [((x, z1 - 1.), tuple(yard_end(x, z1 - 1.))) for x in (x0, x1)]:
    wall_pts = [V((p[0], MILL + h, p[1])) for p in (a, b) for h in (-.6, 3.6)]
    rail.add(wall_pts, [[0, 1, 3, 2]], [WHITE]); rail.add(wall_pts, [[2, 3, 1, 0]], [WHITE])

wheel, SEATS = piece("Wheel"), 6
R = WHEEL["reach"] - .5
for s in (-1, 1):
    for i in range(36):
        a, b = 2 * pi * i / 36, 2 * pi * (i + 1) / 36
        for r, thick in ((R, .34), (R * .66, .24)):
            p, q = V((cos(a) * r, sin(a) * r, s * 1.12)), V((cos(b) * r, sin(b) * r, s * 1.12))
            m = (p + q) / 2
            box(wheel, m, ((q - p).length * 1.04, thick, .16), roll=degrees((a + b) / 2) + 90, tint=random.choice(TIMBERS) * random.uniform(.95, 1.1), bevel=.02, ao=.05)
    for i in range(12):
        a = 2 * pi * i / 12
        box(wheel, (cos(a) * R / 2, sin(a) * R / 2, s * 1.12), (R - .1, .22, .13), roll=degrees(a), tint=random.choice(TIMBERS), bevel=.02, ao=.05)
    tube(wheel, (0, 0, s * .95), (0, 0, s * 1.32), .85, .8, GOLD_, n=14, bevel=.04)
    for i in range(6):
        a = 2 * pi * i / 6
        lump(wheel, (cos(a) * .6, sin(a) * .6, s * 1.34), .11, GOLD_LIT_, squash=1, n=6, bevel=0, ao=0)
for i in range(24):                                                    # buckets between the rims, between the seats
    if i % 4 == 0:
        continue
    a = 2 * pi * i / 24
    box(wheel, (cos(a) * (R - .28), sin(a) * (R - .28), 0), (.62, .08, 2.1), roll=degrees(a) + 24, tint=random.choice(PLANK), bevel=.015, ao=.1)
tube(wheel, (0, 0, -1.9), (0, 0, 2.6), .3, .3, TIMBERS[1], n=10, bevel=.03)
PLACES["wheel"] = {"at": three(WX, WY, WZ), "seats": SEATS, "reach": round(R, 3)}
seat = piece("Seat")                                                   # a swing between the rims: its pin at 0, its boards .55 below
for s in (-1, 1):
    tube(seat, (0, 0, s * .98), (0, 0, s * 1.2), .12, .12, GOLD_, n=8, bevel=0, ao=0)
    for e in (-1, 1):
        tube(seat, (0, 0, s * .98), (e * .92, -.55, s * .98), .055, .055, GOLD_, n=6, bevel=0, ao=0)
for k in range(5):
    box(seat, (-.88 + k * .44, -.6, 0), (.42, .1, 2.02), tint=random.choice(PLANK), bevel=.018, ao=.05)
for s in (-1, 1):                                                       # what carries the axle
    for e in (-1, 1):
        x, z = WX + e * 2.2, WZ + s * 1.75
        if s < 0:
            continue                                                    # in front only a low block, so that riders are seen
        tube(stones, (x, ground_at(x, z) - .5, z), (WX + e * .2, WY + .2, z), .24, .2, TIMBERS[1], n=8, bevel=.03)
box(stones, (WX, WY, WZ + 1.75), (1., .7, .5), tint=TIMBERS[2], bevel=.04)

brake = piece("Brake")                                                 # a lever on a post, turning at 0 round x; it leans to -z when let go
tube(brake, (0, 0, 0), (0, 1.35, 0), .07, .055, TIMBERS[2], n=8, bevel=.015)
lump(brake, (0, 1.42, 0), .13, GOLD_LIT_, squash=1, n=9, bevel=0, ao=0)
tube(brake, (-.24, 0, 0), (.24, 0, 0), .11, .11, GOLD_, n=10, bevel=.02)
PLACES["brake"] = {"at": three(-49.2, MILL + .45, 55.6), "yaw": 0.}
stone(stones, (-49.2, MILL + .16, 55.6), (.85, .6, .7), rough=.03, chips=1, tint=MASONRY[1], bevel=.04)
crank = piece("Crank")                                                 # the thing the mill lacks: an iron crank with a wooden grip
tube(crank, (-.45, .09, 0), (.35, .09, 0), .085, .075, GOLD_, n=8, bevel=.015)
tube(crank, (.35, .09, -.06), (.35, .09, .5), .075, .075, GOLD_, n=8, bevel=.015)
tube(crank, (.33, .09, .5), (.8, .09, .5), .07, .08, TIMBERS[3], n=8, bevel=.015)
lump(crank, (-.45, .09, 0), .15, GOLD_LIT_, squash=1, n=8, bevel=0, ao=0)
PLACES["crank"] = {"at": three(-51.6, SHOAL, 39.6), "home": three(-57.9, MILL + 1.1, 59.4)}
box(stones, (-58.6, MILL + .7, 59.4), (1.1, 1.5, 1.1), tint=MASONRY[0], bevel=.06, ao=.2); block(-58.6, MILL, 59.4, 1.1, 1.6, 1.1)
tube(stones, (-58.6, MILL + 1.62, 59.4), (-58.6, MILL + 1.46, 59.4), .66, .7, MASONRY[2], n=16, bevel=.03)
tube(stones, (-58., MILL + 1.1, 59.4), (-57.86, MILL + 1.1, 59.4), .2, .2, GOLD_, n=10, bevel=0, ao=0)
for x, z in ((-41, 45),):                                              # the culvert's mouth under the mill road
    d = V((-.78, 0, -.62)).normalized()
    s = V((-d.z, 0, d.x))
    c = V((x, BED - .2, z)) - d * .4
    hull(stones, [c + s * cos(t) * 1.5 + V((0, sin(t) * 2.1, 0)) + d * e for t in np.linspace(0, pi, 9) for e in (-.3, .12)], lin("2a2140"), bevel=0, ao=0, jitter=0)
    for i in range(9):
        t = pi * (i + .5) / 9
        stone(stones, c + s * cos(t) * 1.85 + V((0, sin(t) * 2.45, 0)) + d * .15, (.92, .66, .9), degrees(math.atan2(s.x, s.z)) - 90, roll=(degrees(t) - 90), rough=.04, chips=1, tint=random.choice(MASONRY), bevel=.05, moss=.3)

# ---- the washing terraces ----------------------------------------------------------------------------------------------------------------

def post(x, z, tall, y=None, r=.13):
    y = path_at(x, z) if y is None else y
    tube(stones, (x, y - .4, z), (x, y + tall, z), r * 1.15, r * .8, random.choice(TIMBERS), n=8, bevel=.02)
    lump(stones, (x, y + tall + .05, z), r * 1.1, GOLD_, squash=.8, n=7, bevel=0, ao=0)
def hung(module, a, b, sag, seed_, sizes=(.6, 1.5)):
    """A line with washing on it, from a to b."""
    rng = random.Random(seed_)
    a, b = V(a), V(b)
    line_ = lambda t: a.lerp(b, t) - V((0, sag * 4 * t * (1 - t), 0))
    for p, q in zip(rows_(13), rows_(13)[1:]):
        tube(module, line_(p), line_(q), .025, .025, ROPE, n=5, bevel=0, ao=0)
    length, along = (b - a).length, .7
    u = (b - a).normalized()
    n_ = u.cross(V((0, 1, 0))).normalized()
    while along < length - 1.4:
        w, tall, c = rng.uniform(*sizes), rng.uniform(.8, 1.7), rng.choice((LINEN, LINEN, MAUVE, ROSE, lin("cbb6d8"), PLUM))
        rows = [[line_((along + w * e) / length) - V((0, tall * v * (1 + .08 * sin(e * 5 + along)), 0)) + n_ * (.16 * sin(e * 4 + v * 2 + along) * v + .2 * v * v) for e in rows_(5)] for v in rows_(5)]
        dye = lambda p: c * (1.04 - .16 * clamp((a.y - p.y) / 2.2))
        sheet(module, rows, dye, lambda m: n_); sheet(module, rows, lambda p: dye(p) * .82, lambda m: -n_)
        for e in (.08, .92):
            box(module, line_((along + w * e) / length) - V((0, .03, 0)), (.05, .14, .05), tint=TIMBERS[3], bevel=0, ao=0)
        along += w + rng.uniform(.15, .8)
for x, z in ((39.4, 74.4), (59.6, 71.4), (38.4, 60.2)):
    post(x, z, 4.6)
hung(plants, (39.4, WASH + 4.5, 74.4), (40.6, WASH + 4.6, 80.2), .2, 3)
hung(plants, (59.6, WASH + 4.5, 71.4), (66.6, WASH + 4.9, 66.), .3, 4)
hung(plants, (36.4, ground_at(36.4, 78) + 4.4, 80.4), (28.5, ground_at(28.5, 80) + 3.4, 82.), .4, 9)
cloths = piece("Cloths", "cloth")                                      # the great line: along x, its ends at -10 and 10, height 0
hung(cloths, (-10, 0, 0), (10, 0, 0), .8, 11, (.9, 2.))
PLACES["line"] = {"at": three(49.5, WASH + 4.6, 72.9), "yaw": round(degrees(math.atan2(71.4 - 74.4, 59.6 - 39.4)) * -1, 2)}
pole = piece("Pole")                                                   # the missing pole: 5 m long, lying along x from its middle
tube(pole, (-2.5, .12, 0), (2.5, .12, 0), .12, .1, TIMBERS[3], n=8, bevel=.02)
for x in (-2.35, -1.6, 1.6, 2.35):
    tube(pole, (x - .06, .12, 0), (x + .06, .12, 0), .145, .145, GOLD_, n=9, bevel=0, ao=0)
box(pole, (2.6, .12, 0), (.12, .12, .7), tint=TIMBERS[1], bevel=.02)

# What the valley's people sit on, take from and hold (../ValleyPeople/contact.json); the dice stay as they were for everything after.
dice = random.getstate()
SEAT = (-4.976, -6.482)                                                # the kite maker's, beside the pear road
stone(stones, (SEAT[0], path_at(*SEAT) + .19, SEAT[1]), (1.5, .62, .62), 233, rough=.04, chips=2, tint=MASONRY[1], bevel=.05, moss=.3)
block(SEAT[0], path_at(*SEAT) - .1, SEAT[1], 1.5, .6, .62, 233)
tub = (46.69, 73.53)                                                   # the washer's basket
tube(stones, (tub[0], WASH, tub[1]), (tub[0], WASH + .42, tub[1]), .26, .32, lin("a5835a"), n=12, bevel=.02, ao=.3)
lump(plants, (tub[0], WASH + .4, tub[1]), .27, LINEN, squash=.5, n=11, bevel=0, ao=.3)
cloth = piece("Cloth", "cloth")                                        # hers: it hangs from the middle of its upper edge
rows = [[V(((e - .5) * .42 * (1 + .1 * v), -.62 * v, .03 * sin(e * 7 + v * 3) * v)) for e in rows_(7)] for v in rows_(6)]
sheet(cloth, rows, lambda p: LINEN, lambda m: V((0, 0, 1))); sheet(cloth, rows, lambda p: LINEN * .82, lambda m: V((0, 0, -1)))
random.setstate(dice)
PLACES["pole"] = {"at": three(65.4, path_at(65.4, 88.), 88.), "yaw": 70., "home": three(49.5, WASH, 72.6)}
stone(stones, (49.5, WASH + .12, 72.6), (1., .5, 1.), 20, rough=.05, chips=2, tint=MASONRY[2], bevel=.05)
for x, z, r in ((41., 63.4, .5), (42., 62.6, .42), (56.8, 60.2, .5)):   # tubs and baskets
    tube(stones, (x, WASH, z), (x, WASH + r * 1.1, z), r * .85, r, random.choice(PLANK), n=12, bevel=.03, ao=.3)
    lump(plants, (x, WASH + r * 1.15, z), r * .8, LINEN, squash=.5, n=11, bevel=0, ao=.3)
    block(x, WASH, z, r * 1.8, r * 1.4, r * 1.8)

# ---- the market -----------------------------------------------------------------------------------------------------------------------------

def basket(x, y, z, r, fill):
    tube(stones, (x, y, z), (x, y + r * .9, z), r * .78, r, lin("a5835a") * random.uniform(.85, 1.1), n=10, bevel=.02, ao=.3)
    for _ in range(9):
        a, q = random.uniform(0, 6.3), random.uniform(0, .72) * r
        lump(stones, (x + cos(a) * q, y + r * .95 + random.uniform(-.03, .06), z + sin(a) * q), r * .26, fill * random.uniform(.9, 1.1), squash=1.1, n=6, bevel=0, ao=.1)
CRUST = lin("cf9250")
def stall(x, z, w, tint, wares):
    y = path_at(x, z)
    for sx in (-1, 1):
        for sz, tall in ((-.8, 2.1), (1., 2.9)):
            tube(stones, (x + sx * w / 2, y - .2, z + sz), (x + sx * w / 2, y + tall, z + sz), .07, .06, TIMBERS[3], n=6, bevel=0)
    box(stones, (x, y + .45, z + .1), (w - .3, .9, .9), tint=random.choice(PLANK), bevel=.03, ao=.3)
    box(stones, (x, y + .94, z + .1), (w - .1, .1, 1.1), tint=PLANK[2], bevel=.02, ao=0)
    rows = [[V((x + (u - .5) * (w + .7), y + 3.02 - .95 * v - .12 * sin(pi * u), z + 1.1 - 2.5 * v)) for u in rows_(9)] for v in rows_(5)]
    dye = lambda p: LINEN if int((p.x - x + w) / (w / 6)) % 2 else tint
    sheet(plants, rows, dye, lambda c: V((0, 1, -.3))); sheet(plants, rows, lambda p: dye(p) * .6, lambda c: V((0, -1, .3)))
    for k in range(int(w / .8)):
        basket(x - w / 2 + .55 + k * .8, y + .98, z + .05, .3, random.choice(wares))
    block(x, y - .2, z + .2, w + .2, 3., 1.7)
FARE = [PEAR_[0], CRUST, lin("c98a9a"), lin("e9dcc4"), PEAR_[1]]
stall(14.4, 110.6, 3.4, MAUVE, FARE); stall(33.4, 109.6, 3., lin("9d8cc4"), FARE[1:])
OX, OZ = 24., 112.6                                                    # the baker's oven
stone(stones, (OX, .5, OZ), (3.6, 1.1, 2.8), rough=.05, chips=2, tint=MASONRY[1], bevel=.08, ao=.3)
rows = [[V((OX + cos(a) * 1.5 * cos(e), 1. + sin(e) * 1.45, OZ + sin(a) * 1.25 * cos(e))) for a in np.linspace(0, 2 * pi, 17)] for e in np.linspace(0, pi / 2 - .02, 7)]
sheet(stones, rows, lambda p: PLASTER[1].lerp(lin("a98a86"), clamp(.5 * noise.noise(p * 2) + .2)), lambda c: c - V((OX, .8, OZ)))
for i in range(7):
    t = pi * (i + .5) / 7
    stone(stones, (OX + cos(t) * .72, 1.12 + sin(t) * .72, OZ - 1.2), (.36, .3, .4), roll=degrees(t) - 90, rough=.02, chips=1, tint=random.choice(MASONRY), bevel=.03)
for k in range(5):
    stone(stones, (OX + .7, 2.1 + k * .5, OZ + .5), (.66, .5, .66), rough=.03, chips=1, tint=random.choice(MASONRY), bevel=.03)
block(OX, 0, OZ, 3.7, 3.2, 2.9)
fire = piece("Fire", "glow")
lump(fire, (0, 0, 0), .5, lin("ffd9a0"), squash=.6, n=11, bevel=0, ao=0)
PLACES["oven"] = three(OX, 1.35, OZ - .85)
box(stones, (OX - 1., .5, OZ - 4.4), (4.2, .12, 1.1), tint=PLANK[2], bevel=.03)
for sx in (-1.8, 1.8):
    box(stones, (OX - 1. + sx, .24, OZ - 4.4), (.16, .52, .9), tint=TIMBERS[2], bevel=.02)
block(OX - 1., 0, OZ - 4.4, 4.2, .6, 1.1)
loaf = piece("Loaf")
lump(loaf, (0, .16, 0), .3, CRUST, squash=.6, n=14, bevel=0, ao=.35)
for e in (-.1, .06):
    box(loaf, (e, .31, 0), (.05, .04, .26), 24, tint=lin("f0d5a4"), bevel=0, ao=0)
PLACES["guest"] = three(OX - 1., path_at(OX - 1., OZ - 6.6), OZ - 6.6); PLACES["loaf"] = three(OX - 1., .57, OZ - 4.5)
def crate(x, z, w, yaw):
    y = path_at(x, z)
    box(stones, (x, y + w / 2, z), (w, w, w), yaw, tint=random.choice(PLANK), bevel=.03, ao=.3)
    put = frame((x, y, z), yaw)
    for sx in (-1, 1):
        for h in (.08, w - .08):
            box(stones, put(V((0, h, sx * (w / 2 + .01)))), (w + .06, .14, .05), yaw, tint=TIMBERS[3], bevel=0, ao=0)
    block(x, y - .1, z, w, w + .1, w, yaw)
for x, z, w, yaw in ((13.9, 108.6, .9, 12), (35., 105.4, .9, 25), (34.4, 104., .7, 50), (-55.5, 69.0, .9, 10), (-55.6, 70.6, .7, 35), (-8.7, 38.2, .9, 18), (58.4, 60.9, .8, 40)):
    crate(x, z, w, yaw)
for x, z, r, c in ((14.1, 107.2, .45, PEAR_[0]), (36, 102.6, .42, CRUST), (-8.4, 37.0, .42, PEAR_[1]), (-5.4, -21.4, .5, PEAR_[0]), (-56.1, 67.4, .42, lin("e9dcc4"))):
    basket(x, path_at(x, z), z, r, c); block(x, path_at(x, z), z, r * 1.8, r * 1.2, r * 1.8)

# ---- bell and kite ----------------------------------------------------------------------------------------------------------------------------

bell = piece("Bell")                                                   # hangs from 0
prof = [(0, .1), (.12, .34), (.4, .46), (.8, .54), (1.05, .7), (1.16, .74)]
rows = [[V((cos(a) * r, -.3 - h, sin(a) * r)) for a in np.linspace(0, 2 * pi, 19)] for h, r in prof]
sheet(bell, rows, lambda p: GOLD_.lerp(GOLD_LIT_, clamp((p.y + 1.5) * .8)), lambda c: V((c.x, .1, c.z)))
sheet(bell, rows, lambda p: GOLD_ * .45, lambda c: V((-c.x, -.1, -c.z)))
tube(bell, (0, 0, 0), (0, -.34, 0), .07, .07, TIMBERS[1], n=6, bevel=0)
tube(bell, (0, -.5, 0), (0, -1.45, 0), .035, .035, GOLD_ * .6, n=6, bevel=0); lump(bell, (0, -1.5, 0), .13, GOLD_ * .7, squash=1, n=8, bevel=0)
kite = piece("Kite", "cloth")                                          # faces the camera, its middle at 0, 2.6 m tall
tips = [V((0, 1.3, 0)), V((1.05, .28, 0)), V((0, -1.35, 0)), V((-1.05, .28, 0))]
for i in range(4):
    a, b, m = tips[i], tips[(i + 1) % 4], V((0, .2, -.12))
    for f in ([m, a, b], [m, b, a]):
        kite.add(f, [[0, 1, 2]], [LINEN if i % 2 else lin("f3dfe6")])
for k in range(5):
    a = pi / 2 + k * 2 * pi / 5
    c = V((cos(a) * .4, .2 + sin(a) * .4, -.14))
    lump(kite, c, .23, ROSE, squash=1, n=9, bevel=0, ao=0)
for a, b in ((tips[0], tips[2]), (tips[1], tips[3])):
    tube(kite, a - V((0, 0, .03)), b - V((0, 0, .03)), .03, .03, TIMBERS[2], n=5, bevel=0, ao=0)
ribbon_ = piece("Ribbon", "cloth")                                     # one ribbon of its tail, 3 m long, hanging from 0
rows = [[V((e * .14 * (1 - .3 * t) + .22 * sin(t * 7), -3 * t, .12 * sin(t * 5 + 1))) for e in (-1, 1)] for t in rows_(13)]
sheet(ribbon_, rows, lambda p: WHITE, lambda c: V((0, 0, -1))); sheet(ribbon_, rows, lambda p: WHITE * .85, lambda c: V((0, 0, 1)))
PLACES["kite"] = three(1.6, BELL + 3.2, 44.4)

# ---- the ring tower's court ----------------------------------------------------------------------------------------------------------------------

def colonnade(first, last, r, bays, top, tumbled=.3):
    """Arches standing round the court; some have fallen."""
    for i in range(bays + 1):
        a = radians(first + (last - first) * i / bays)
        x, z = CX + cos(a) * r, CZ + sin(a) * r
        fallen, y = random.random() < tumbled, min(ground_at(x, z), TOWER) - .2
        n = int((TOWER + top - y) / .8) if not fallen else random.randrange(2, 5)
        if veils(x, z, .8, y + n * .8) or inside_at(x, z) > -.7:
            continue
        for k in range(n):
            stone(stones, (x, y + .4 + k * .8, z), (1.25 + .25 * (k == 0), .79, 1.25 + .25 * (k == 0)), 90 - degrees(a), rough=.05, chips=2 if k < n - 1 else 3, tint=random.choice(MASONRY), bevel=.06, ao=.15, moss=.25)
        block(x, y, z, 1.3, top + 1, 1.3, 90 - degrees(a))
        if i < bays and not fallen and random.random() > tumbled:
            b = radians(first + (last - first) * (i + 1) / bays)
            level = y + n * .8
            p, q = V((x, level, z)), V((CX + cos(b) * r, level, CZ + sin(b) * r))
            half, u, mid = (q - p).length / 2, (q - p).normalized(), (p + q) / 2
            for j in range(9):
                t = pi * (j + .5) / 9
                stone(stones, mid + u * cos(t) * half * .92 + V((0, sin(t) * half * .8 - .3, 0)), (pi * half / 9 * 1.05, .7, 1.1), degrees(math.atan2(-u.z, u.x)), rough=.03, chips=1, tint=random.choice(MASONRY), roll=degrees(t) - 90, bevel=.05, moss=.3)
            box(stones, mid + V((0, half * .8 + .25, 0)), ((q - p).length + 1.1, .5, 1.3), degrees(math.atan2(-u.z, u.x)), tint=MASONRY[2], bevel=.05)
colonnade(12, 62, 20.4, 5, 5.2); colonnade(96, 172, 20.4, 7, 5.2, .25); colonnade(184, 236, 20.2, 5, 2.4, .8); colonnade(-46, 2, 20.2, 5, 2.4, .8)

def ring_tower(x, z, s, module=None):
    """A slender tower that stands inside a great broken ring."""
    m, y = module or stones, ground_at(x, z) - 1 if module is None else 0
    for k in range(10):
        a = 2 * pi * k / 10
        tube(m, (x + cos(a) * 4 * s, y, z + sin(a) * 4 * s), (x + cos(a) * 3.4 * s, y + 9 * s, z + sin(a) * 3.4 * s), .75 * s, .6 * s, random.choice(MASONRY), n=8, bevel=.04)
    tube(m, (x, y + 9 * s, z), (x, y + 10.2 * s, z), 4.6 * s, 4.9 * s, MASONRY[2], n=20, bevel=.08)
    tube(m, (x, y, z), (x, y + 9 * s, z), 2.6 * s, 2.4 * s, MASONRY[3], n=14, bevel=.05)
    for tall, r, n in ((13, 2.4, 7), (21, 1.5, 5)):
        for k in range(n):
            a = 2 * pi * k / n + tall
            tube(m, (x + cos(a) * r * s, y + 10 * s, z + sin(a) * r * s), (x + cos(a) * r * .8 * s, y + (10 + tall * random.uniform(.75, 1.)) * s, z + sin(a) * r * .8 * s), .42 * s, .16 * s, random.choice(MASONRY), n=7, bevel=.03)
    tube(m, (x, y + 10 * s, z), (x, y + 38 * s, z), .8 * s, .12 * s, GOLD_LIT_, n=8, bevel=.02)
    n = 40
    for i in range(n):                                                 # the ring, with a piece gone
        if 27 <= i <= 31:
            continue
        a, b = 2 * pi * i / n, 2 * pi * (i + 1) / n
        c, r = V((x, y + 20 * s, z)), 9.4 * s
        m_, long = (a + b) / 2, 2 * pi * r / n * 1.03
        box(m, c + V((cos(m_) * r, sin(m_) * r, 0)), (long, .95 * s, 1.5 * s), roll=degrees(m_) + 90, tint=random.choice(MASONRY), bevel=.05)
        if i % 2:
            box(m, c + V((cos(m_) * (r + .5 * s), sin(m_) * (r + .5 * s), 0)), (long, .16 * s, 1.7 * s), roll=degrees(m_) + 90, tint=GOLD_LIT_, bevel=0, ao=0)
ring_tower(-17., 240., 1.)

# ---- plants -------------------------------------------------------------------------------------------------------------------------------------------

trees = []
def pear(x, z, tall, y=None, fruit=4, veined=False):
    """An old pear tree in blossom: a trunk that turns, limbs that reach out, clouds of petals with fruit under them."""
    y, turn = ground_at(x, z) if y is None else y, random.uniform(0, 6.3)
    lean = V((cos(turn), 0, sin(turn))) * tall * .1
    line_ = [V((x, y - .4, z)), V((x, y + tall * .16, z)) + lean * .7, V((x, y + tall * .32, z)) - lean * .2, V((x, y + tall * .46, z)) + lean * .5]
    for k, (p, q) in enumerate(zip(line_, line_[1:])):
        tube(plants, p, q, tall * (.062 - .012 * k), tall * (.052 - .012 * k), random.choice(TRUNK), n=8, bevel=0, ao=.2)
    trees.append((x, z))
    n = 6 if tall < 6 else 8
    for k in range(n):
        a = k * 2 * pi / n + turn + random.uniform(-.3, .3)
        out, up = tall * random.uniform(.3, .46), tall * random.uniform(.1, .3)
        tip = line_[3] + V((cos(a) * out, up, sin(a) * out))
        mid = line_[2 + k % 2].lerp(tip, .55) + V((0, tall * random.uniform(-.04, .05), 0))
        tube(plants, line_[2 + k % 2], mid, tall * .024, tall * .016, TRUNK[0], n=5, bevel=0); tube(plants, mid, tip, tall * .016, tall * .007, TRUNK[1], n=5, bevel=0)
        big = tall > 8
        for j in range(6 if big else 3):
            c = tip.lerp(mid, .3 * random.random() if big else 0) + V((random.gauss(0, .07), random.gauss(.03, .04), random.gauss(0, .07))) * tall
            lump(plants, c, tall * (random.uniform(.06, .1) if big else random.uniform(.1, .165)), random.choice(BLOSSOM), squash=.72, n=11, bevel=0, ao=.42, jitter=.07)
        if random.random() < .5:
            lump(plants, tip + V((0, -tall * .05, 0)), tall * .07, random.choice(LEAVES), squash=.7, n=8, bevel=0, ao=.4, jitter=.08)
        for _ in range(fruit if k % 2 else 0):
            c = tip + V((random.gauss(0, .1) * tall, -tall * random.uniform(.09, .14), random.gauss(0, .1) * tall))
            lump(plants, c, .13, random.choice(PEAR_), squash=1.35, n=7, bevel=0, ao=.2)
    for _ in range(16 if big else 5):
        lump(plants, line_[3] + V((random.gauss(0, .14), random.uniform(.2, .34), random.gauss(0, .14))) * tall, tall * (random.uniform(.07, .11) if big else random.uniform(.13, .19)), random.choice(BLOSSOM[:4]), squash=.7, n=12, bevel=0, ao=.4, jitter=.06)
    if veined:                                                          # the network has grown up the trunk
        for s in (-1, 1):
            path = [line_[0].lerp(line_[1], .4), line_[1], line_[2], line_[3]]
            gold_ = [p + V((s * tall * .05 * (1 + .3 * sin(i * 2)), 0, -tall * .055)) for i, p in enumerate(path)]
            for p, q in zip(gold_, gold_[1:]):
                tube(stones, p, q, .06, .06, GOLD_LIT_, n=6, bevel=0, ao=0); lump(stones, q, .11, GOLD_LIT_, squash=1, n=7, bevel=0, ao=0)
        lump(glows, line_[1] + V((0, 0, -tall * .075)), tall * .045, lin("b98cff"), squash=1.25, n=11, bevel=0, ao=0)
        for e in (-1, 1):
            tube(stones, line_[1] + V((0, e * tall * .055, -tall * .075)), line_[1] + V((0, e * tall * .066, -tall * .075)), tall * .026, tall * .02, GOLD_LIT_, n=9, bevel=0, ao=0)
pear(9.6, -19., 9., fruit=7, veined=True)                               # the great tree over the way in
pear(-9.6, 219.4, 8.6, fruit=7, veined=True); PLACES["rest"] = three(-6.6, TOWER, 214.6)
def clear(x, z, r):
    return all(math.hypot(x - p, z - q) > r for p, q in trees) and not any(abs(x - p) < w / 2 + r * .45 and abs(z - q) < d / 2 + r * .45 for p, q, w, d in homes) and math.hypot(x + 17, z - 240) > 9 and not (abs(x - WX) < 9 and abs(z - WZ) < 6)
tries, want = 0, 60 if FAST else 150
while len(trees) < want and tries < 60000:
    tries += 1
    x, z, tall = random.uniform(-84, 86), random.uniform(-28, 246), random.uniform(4.4, 7.4)
    h = ground_at(x, z)
    if h < 1. or inside_at(x, z) > -1.9 or abs(x) < 5 and 42 < z < 156 or not clear(x, z, 5.) or wet(x, z, 1.6) or max(abs(ground_at(x + .8, z) - h), abs(ground_at(x, z + .8) - h)) > .8 or veils(x, z, tall * .42, h + tall * .95) > 3:
        continue
    pear(x, z, tall, fruit=3 if inside_at(x, z) > -16 else 0)

def tuft(x, y, z, n, tall, tints):
    for _ in range(n):
        a, h = random.uniform(0, 6.3), tall * random.uniform(.6, 1.1)
        d, s, w = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a))), random.uniform(.03, .055)
        root, c = V((x, y - .03, z)) + d * random.uniform(0, .22), random.choice(tints) * random.uniform(.85, 1.12)
        tip = root + V((0, h, 0)) + d * h * random.uniform(.15, .6)
        plants.add([root - s * w, root + s * w, tip], [[0, 1, 2], [2, 1, 0]], [[c * .6, c * .6, c * 1.15], [c * 1.15, c * .6, c * .6]])
GRASS_ = [MEADOW, MEADOW_LIT, MEADOW_DARK, LEAVES[1]]
def bush(x, z, r, bloom):
    y = ground_at(x, z)
    for _ in range(int(4 + r * 3)):
        a, q = random.uniform(0, 6.3), random.uniform(0, r)
        lump(plants, (x + cos(a) * q, y + r * random.uniform(.2, .6), z + sin(a) * q), r * random.uniform(.34, .5), random.choice(LEAVES), squash=.8, n=9, bevel=0, ao=.4)
    for _ in range(int(6 + r * 7) if bloom else 0):
        a, q = random.uniform(0, 6.3), random.uniform(0, 1) ** .5 * r
        lump(plants, (x + cos(a) * q, y + r * (1.1 - .6 * (q / r) ** 2), z + sin(a) * q), random.uniform(.12, .24), random.choice(BLOSSOM), squash=.85, n=7, bevel=0, ao=.3)
bushes, tries = 0, 0
while bushes < (60 if FAST else 170) and tries < 50000:
    tries += 1
    x, z, r = random.uniform(-72, 74), random.uniform(-28, 246), random.uniform(.45, 1.1)
    h, w = ground_at(x, z), inside_at(x, z)
    if w > -r - .5 or w < -16 or opened(x, z, r + 1) or not clear(x, z, 1.5) or wet(x, z, .6) or veils(x, z, r, h + r * 1.4) or noise.noise(V((x * .1, 9, z * .1))) < -.05:
        continue
    bushes += 1; bush(x, z, r, random.random() < .7)
tufts, tries = 0, 0
while tufts < (500 if FAST else 2600) and tries < 90000:
    tries += 1
    x, z = random.uniform(-72, 74), random.uniform(-30, 248)
    w = inside_at(x, z)
    if w > .2 or w < -13 or wet(x, z, .3) or noise.noise(V((x * .16, 5, z * .16))) < -.12 or opened(x, z):
        continue
    tufts += 1; tuft(x, ground_at(x, z), z, random.randrange(5, 9), random.uniform(.25, .6), GRASS_)
petals, tries = 0, 0
while petals < (800 if FAST else 5200) and tries < 200000:              # petals lying on the ways, most under the trees
    tries += 1
    x, z = random.uniform(-72, 74), random.uniform(-30, 248)
    w = inside_at(x, z)
    if w < -7 or wet(x, z) or noise.noise(V((x * .22, 2, z * .22))) + .35 * noise.noise(V((x, 2, z))) < .02:
        continue
    petals += 1
    y, a, s = (path_at(x, z) if w > 0 else ground_at(x, z)) + .055, random.uniform(0, 6.3), random.uniform(.07, .15)
    d, e = V((cos(a), 0, sin(a))) * s, V((-sin(a), 0, cos(a))) * s * .6
    c = V((x, y, z))
    up = [c - d, c + e, c + d, c - e]
    if (up[1] - up[0]).cross(up[2] - up[0]).y < 0:
        up = up[::-1]
    plants.add(up, [[0, 1, 2, 3]], [random.choice(BLOSSOM)])
print("[land] trees", len(trees), "bushes", bushes, "tufts", tufts, "petals", petals)

def pane(c, w, h, yaw, tilt):
    """A piece of a memory, hanging in the air."""
    put, n = frame(c, yaw, tilt, random.uniform(-12, 12)), 7
    loop = [V((cos(t) * w * random.uniform(.8, 1.1), sin(t) * h * random.uniform(.8, 1.1), 0)) for t in np.linspace(.3, 2 * pi + .3, n + 1)[:-1]]
    pts = [put(p) for p in loop + [q * .92 for q in loop]]
    for i in range(n):
        j = (i + 1) % n
        for f in ([i, j, n + j, n + i], [n + i, n + j, j, i]):
            glows.add([pts[k] for k in f], [[0, 1, 2, 3]], [PALE])
    tone = lambda p: lin("8a63d2").lerp(lin("d8c0fa"), clamp((p.y - c[1] + h) / (2 * h)))
    for f in (list(range(n, 2 * n)), list(range(n, 2 * n))[::-1]):
        glows.add([pts[k] for k in f], [list(range(n))], [[tone(pts[k]) * .9 for k in f]])
for x, y, z, w, h, yaw in ((-20, 6, 78, 1.8, 1.2, 14), (16, 4, 70, 1.5, 1.1, -18), (28, 7, 134, 1.6, 1.1, -10), (-24, 8, 132, 1.7, 1.2, 16), (-24, 27, 214, 1.7, 1.2, 24), (32, 28, 214, 1.8, 1.3, -24)):
    pane((x, y, z), w, h, yaw, random.uniform(-12, 12))

# ---- the country beyond --------------------------------------------------------------------------------------------------------------------------------------

def far_height(x, z):
    side = np.minimum(np.abs(x), 400)
    h = 26 + 60 * ridged(x, z, 150, 461) * smooth(80, 260, side + .35 * (z - 250)) + 30 * smooth(300, 560, z) + 8 * rough(x, z, 60, 462)
    river = np.interp(x, FLOW[:, 0], FLOW[:, 1])
    return h * smooth(6, 60, np.abs(z - river)) + (-13) * (1 - smooth(6, 60, np.abs(z - river)))

def lay_far():
    xs, zs = spread((-380, -108, 10), (-108, 112, 4), (112, 384, 10)), spread((-60, NORTH, 6), (NORTH, 340, 5), (340, 660, 12))
    x, z = np.meshgrid(xs, zs)
    y = far_height(x, z)
    inner = (x > -100) & (x < 104) & (z < NORTH) & (z > -42)
    rim = height(np.clip(x, -103, 107).ravel(), np.clip(z, -45, NORTH + 2).ravel()).reshape(x.shape)
    off = np.maximum(np.maximum(-103 - x, x - 107), np.maximum(z - NORTH - 2, 0))
    blend = smooth(40, 0, off)
    y = np.where(inner, -60, y * (1 - blend) + (rim - .6) * blend)
    points, faces, colors, n = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())], [], [], len(xs)
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            for q in ([k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1], [k * n + i, (k + 1) * n + i + 1, k * n + i + 1]):
                a, b, c = (points[j] for j in q)
                if min(a.y, b.y, c.y) < -50:
                    continue
                normal, m = (b - a).cross(c - a).normalized(), (a + b + c) / 3
                rock_ = CRAG_[int(m.y / 5 + 3 * noise.noise(m * .02)) % 5]
                top = MEADOW.lerp(MEADOW_DARK, clamp(.5 + noise.noise(m * .02))).lerp(BLOSSOM[1], clamp(2.6 * noise.noise(m * .035) - .3, 0, .7))
                faces.append(q)
                colors.append(aired(rock_.lerp(top, clamp((normal.y - .62) * 5)) * (.76 + .3 * max(0, normal.dot(SUN)) + random.uniform(-.02, .02)), m.x, m.z))
    far.add(points, faces, colors)
lay_far()
settle(SNOW=lin("a9ab86"))
viaduct((74, 250), (190, 286), 42, 0, 9); viaduct((-70, 262), (-186, 300), 46, 0, 9); viaduct((190, 286), (330, 390), 42, 0, 11); viaduct((-20, 330), (96, 372), 58, 6, 8)
for x, z, s, y in ((112, 322, 1.7, 40), (-150, 372, 2., 48)):
    hold = Module("hold", mats["far"])
    ring_tower(0, 0, s, hold)
    base = len(far.verts)
    far.verts += [V((p.x - x, p.y - z, p.z + y)) for p in hold.verts]
    far.faces += [[base + i for i in f] for f in hold.faces]
    far.colors += [aired(c, x, z) for c in hold.colors]; far.uvs += hold.uvs

HORIZON, LOW_, MIDDLE_, ZENITH = lin("f0dcf0"), lin("d8c0ee"), lin("b49fe2"), lin("8f80cf")
def heaven(p):
    e = clamp((p.y + 10) / 420)
    c = HORIZON.lerp(LOW_, clamp(e * 6)).lerp(MIDDLE_, clamp((e - .1) * 3)).lerp(ZENITH, clamp((e - .35) * 1.8))
    return c.lerp(lin("fbeef6"), clamp(2.1 * noise.noise(V((p.x * .004, p.y * .02, p.z * .004))) - .15) * clamp(1.1 - e * 1.6) * .8)
dome = [[(sin(a) * cos(e) * 700, sin(e) * 700 - 30, 90 + cos(a) * cos(e) * 700) for a in np.linspace(-pi, pi, 61)] for e in np.radians([-8, 0, 2, 4, 6, 8, 11, 14, 18, 22, 27, 33, 41, 52, 66, 89])]
sheet(sky, dome, heaven, lambda c: V((0, 60, 90)) - c)
settle(MIST=lin("cdb8ec"))
for _ in range(34):
    z = random.uniform(270, 560)
    cloud(random.uniform(-1, 1) * (100 + z * .6), 18 + (z - 270) * .08 + random.uniform(-3, 5), z, 11 + (z - 200) * .06, 6, air=True)
for x, y, z, r in ((-190, 150, 500, 32), (140, 170, 520, 34), (250, 130, 480, 28), (-290, 180, 500, 30), (-40, 200, 540, 26)):
    cloud(x, y, z, r, 7, air=True)

# ---- out ------------------------------------------------------------------------------------------------------------------------------------------------------

def tiles(module, size=44.):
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
for it in PLACES["solids"]:                                              # a small one across the rail presses people out through it
    (sx, _, sz), (hx, _, hz) = it["at"], it["size"]
    if max(hx, hz) < 2 and inside_at(sx, sz) > -.4 and min(inside_at(sx + hx / 2 * i, sz + hz / 2 * k) for i in (-1, 1) for k in (-1, 1)) < .35:
        print("[land] across the rail:", it)
modules = [*tiles(ground), *tiles(cliffs), *tiles(stones), *tiles(plants), far, sky, clouds, glows, water, falls, floor_, rail, *pieces.values()]
print("[land]", len(modules), "modules, total", sum(m.tris() for m in modules), {m.name[3:]: m.tris() for m in (ground, cliffs, stones, plants, far, clouds, glows, water, *[pieces[k] for k in ("Arch0", "Arch4", "Wheel", "Cloths")])})
OUT = next((Path(a[4:]) for a in sys.argv if a.startswith("out=")), ROOT / "FBX")   # elsewhere: to compare before anything changes
if FAST:
    objects = {m.name: m.build() for m in modules}
else:
    OUT.mkdir(parents=True, exist_ok=True)
    for old in OUT.glob("LV_*_*.fbx"):
        old.unlink()
    objects = export(OUT, modules)
    (OUT / "places.json").write_text(json.dumps(PLACES, indent=1), encoding="utf-8")
for name in ("LV_Rail", "LV_Boards"):
    objects[name].hide_render = objects[name].hide_viewport = True

def put_at(name, at, yaw=0., copy=False):
    o = objects[name]
    if copy:
        o = o.copy()
        bpy.context.scene.collection.objects.link(o)
    o.location, o.rotation_euler = (-at[0], -at[2], at[1]), (0, 0, -radians(yaw))
put_at("LV_Wheel", PLACES["wheel"]["at"])
for k in range(SEATS):
    a = 2 * pi * k / SEATS + pi / 2
    put_at("LV_Seat", (WX + cos(a) * R, WY + sin(a) * R, WZ), 0, True)
for name in ("Brake", "Crank", "Pole"):
    put_at("LV_" + name, PLACES[name.lower()]["at"], PLACES[name.lower()].get("yaw", 0.))
put_at("LV_Cloths", PLACES["line"]["at"], PLACES["line"]["yaw"]); put_at("LV_Bell", PLACES["bell"]); put_at("LV_Kite", PLACES["kite"])
put_at("LV_Fire", PLACES["oven"]); put_at("LV_Loaf", PLACES["loaf"])
for name in ("LV_Seat", "LV_Ribbon", "LV_Cloth"):
    objects[name].hide_render = True
standing = [a[5:] for a in sys.argv if a.startswith("arch=")]          # arch=4 shows only the first four
for k in range(len(PIERS) - 1):
    objects[f"LV_Arch{k}"].hide_render = bool(standing) and k >= int(standing[0])
if not FAST:
    bpy.ops.wm.save_as_mainfile(filepath=str((ROOT if OUT == ROOT / "FBX" else OUT) / "LostValleyLand.blend"), compress=True)

if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    only = [a[5:].split(",") for a in sys.argv if a.startswith("only=")]
    preview(out, [m for n, m in mats.items() if n not in ("water", "unseen")], material("none", "4a9aa4"), [])
    for n in ("sky", "glow", "water"):
        mats[n].use_nodes = True
        nt = mats[n].node_tree
        if n == "water":
            nt.nodes.clear()
            glossy, end = nt.nodes.new("ShaderNodeBsdfPrincipled"), nt.nodes.new("ShaderNodeOutputMaterial")
            glossy.inputs["Base Color"].default_value, glossy.inputs["Roughness"].default_value = (*lin("7f8fd0"), 1), .15
            nt.links.new(glossy.outputs[0], end.inputs[0])
            continue
        emit = nt.nodes.new("ShaderNodeEmission")
        nt.links.new(next(k for k in nt.nodes if k.type == "VERTEX_COLOR").outputs[0], emit.inputs[0])
        nt.links.new(emit.outputs[0], next(k for k in nt.nodes if k.type == "OUTPUT_MATERIAL").inputs[0])
    bpy.data.lights["Sun"].energy, bpy.data.lights["Sun"].color = 3.2, (1., .95, .88)
    world = bpy.context.scene.world.node_tree.nodes["Background"].inputs
    world[0].default_value, world[1].default_value = (*lin("e2d8f2"), 1), .85
    scene, cam = bpy.context.scene, bpy.context.scene.camera
    cam.data.clip_end = 2000
    scene.render.resolution_x, scene.render.resolution_y = 960, 540
    # name, where the party stands, how far down the camera looks, how far off it is. 29 and 20.6 are the campaign's own.
    P_, B_ = 29, 20.6
    for name, x, y, z, pitch, back in (("01-entry", 0, PEAR, -20, P_, B_), ("02-first-view", 0, PEAR, -8, 14, 26), ("03-pear-road", -11, 15, 4, P_, B_), ("04-bell", 0, BELL, 34, P_, B_), ("05-to-mill", -31, 8.6, 42, P_, B_), ("06-mill", -46, MILL, 64, P_, B_),
                                       ("07-jetty", -53, MILL, 51, P_, B_), ("08-shoal", -51, SHOAL, 41, P_, B_), ("09-under", -28, -.6, 99, P_, B_), ("10-great-arch", 0, -2, 103.5, P_, B_), ("11-market", 23, 0, 103, P_, B_), ("12-up", 64, 8, 92, P_, B_),
                                       ("13-washing", 49, WASH, 66, P_, B_), ("14-back", 27, 13.8, 44, P_, B_), ("15-arches", 0, BELL, 62, P_, B_), ("16-arches-river", 0, BELL, 126, P_, B_), ("17-north-bank", 0, 12.4, 159, P_, B_), ("18-hill", -13, 17, 183, P_, B_),
                                       ("19-court", 4, TOWER, 203, P_, B_), ("20-court-low", 4, TOWER + 2, 206, 8, 34), ("21-onward", 9, 20, 230, P_, B_), ("22-whole", 0, 0, 78, 38, 190)):
        if only and name[:2] not in only[0]:
            continue
        a = radians(pitch)
        cam.location = V((-x, -z, y + 1)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(out / f"{name}.png")
        bpy.ops.render.render(write_still=True)
