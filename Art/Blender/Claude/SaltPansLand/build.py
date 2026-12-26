"""Claude's salt pans: the whole stage as one sculpted land (docs/DECISIONS.md D51).

Modelled toward docs/gameplay/saltcoast/07-mirror-ray.png, 05-salt-pans.png and docs/splashart/11-saltcoast-tangle.png: lilac
mirrors between stone causeways with blue tiles, floes of cracked salt, broken aqueducts that hang in the air, a wave that stopped.
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
The shape of the ground is in land.py. Nothing of ChatGPT's Art/Blender/Saltcoast is used or changed.

Coordinates are Unity's own (x east, y up, z north, metres) and every module is placed at the origin:
  SP_Land    the ground: what players stand on                       SP_Salt    cracked salt, floes, crystals
  SP_Stone   paving, kerbs with blue tiles, towers, the wreck, the mill, the ropeway's posts and cables
  SP_Plants  blossom, vines, sails, banners                          SP_Light   lanterns          SP_Glow   violet growth
  SP_Water   the mirror (its tints are painted on)                   SP_Far     the country beyond, with its distance painted on
  SP_Sky, SP_Cloud                                                   SP_Rail    never shown: the edge of everything, straight up
  SP_GateHouse, SP_GateGlow    the gate's wall, taken away while somebody is behind it
Pieces that move have their own origin: SP_Gate (in place), SP_Seal, SP_Basket, SP_Sails, SP_Bell, SP_Valve, SP_Lever, SP_Float.
places.json says where they go, and what is solid.
"""
import json
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
from scenekit import *
from landkit import *
import land
from land import WALL, HIGH, PAN, TOP, WATER, STERN, BOW, BEAM, DECK, SPANS, SPAN, ROPE_OUT, ROPE_BACK, VALVES, MILL, POOL

random.seed(71)
bpy.ops.wm.read_factory_settings(use_empty=True)

class Soft(Module):
    def build(self):
        o = super().build()
        o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
        return o

mats = {n: material("SP_" + n, "ffffff") for n in ("painted", "ground", "leafy", "light", "glow", "water", "far", "sky", "cloud", "unseen")}
ground, salt, stones = Module("SP_Land", mats["ground"]), Module("SP_Salt", mats["ground"]), Module("SP_Stone", mats["painted"])
plants, lights, glows = Module("SP_Plants", mats["leafy"]), Module("SP_Light", mats["light"]), Module("SP_Glow", mats["glow"])
water, far, sky = Soft("SP_Water", mats["water"]), Module("SP_Far", mats["far"]), Soft("SP_Sky", mats["sky"])
clouds, rail = Soft("SP_Cloud", mats["cloud"]), Module("SP_Rail", mats["unseen"])
gatehouse, gateglow = Module("SP_GateHouse", mats["painted"]), Module("SP_GateGlow", mats["light"])
PLACES = {"solids": [], "seals": [], "ropes": []}
def solid(x, y, z, w, h, d, yaw=0.):
    """Something nobody walks through: a box that stands on y."""
    PLACES["solids"].append({"at": [round(float(k), 3) for k in (x, y + h / 2, z)], "size": [round(float(k), 3) for k in (w, h, d)], "yaw": round(float(yaw), 2)})

near = Survey(-64, 70, -9, 137)
GROUND, ROOM = land.height(near.x, near.z), land.region(near.x, near.z)
DRY, _ = land.high(near.x, near.z)
DIKE, PAN_I, PAN_K = land.grid(near.x, near.z)
KIND = land.pan_kind(PAN_I, PAN_K)
IN_POOL = land.in_pool(near.x, near.z)
PATCH, FINE = rough(near.x, near.z, 6, 73), rough(near.x, near.z, 1.4, 77, 2)
ground_at, room_at, dry_at = (lambda x, z: near.at(GROUND, x, z)), (lambda x, z: near.at(ROOM, x, z)), (lambda x, z: near.at(DRY, x, z))
patch_at, fine_at, pool_at = (lambda x, z: near.at(PATCH, x, z)), (lambda x, z: near.at(FINE, x, z)), (lambda x, z: near.at(IN_POOL, x, z))
def kind_at(x, z):
    i, k = int(round((x - near.x0) / near.step)), int(round((z - near.z0) / near.step))
    return KIND[min(max(k, 0), KIND.shape[0] - 1), min(max(i, 0), KIND.shape[1] - 1)]
clamp = lambda v, a=0., b=1.: max(a, min(b, v))

# ---- colours --------------------------------------------------------------------------------------------------------------

PAVE = [lin(h) for h in ("dfcdbf", "d2bfb3", "e8d9cb", "c9b5ab", "dac7ba")]
MASON = [lin(h) for h in ("e4d5c6", "d6c5b7", "ece0d2", "cbb9ae", "ddccbd")]
STAINED = [lin(h) for h in ("a98f8c", "9c8386", "b39a92")]                # under the old flood line
TILE = [lin(h) for h in ("3a5bb0", "456bc6", "3150a0", "5278cc")]
ROOF = [lin(h) for h in ("3f63b4", "3656a2", "4b70c4", "2f4c94")]
SALT, SALT_ROSE, SALT_SHADE = lin("eee3e8"), lin("e3bccd"), lin("a99bcc")
SILT, SILT_ROSE, SILT_DEEP = lin("8c8ab8"), lin("b58bb2"), lin("5a62a0")
DIKE_TOP, GROUT, WET = lin("d2bdb2"), lin("a08a94"), lin("8b7f9c")
LILAC = [lin(h) for h in ("cfa3e4", "e3c0f2", "b98bd8", "d9b0ec")]
VINE, GOLD, GOLD_LIT = lin("c79a4a"), lin("d5a24e"), lin("f2cd82")
LAMP, VIOLET, VIOLET_LIT = lin("ffdca0"), lin("9a5cf0"), lin("d9b6ff")
CLIFF = [lin(h) for h in ("d9ccc4", "c9bab9", "e4d8cd", "b9a9b0")]
SAIL = [lin("efe6da"), lin("4a6bbd")]
SHIP = [lin(h) for h in ("6d5257", "7c5f5d", "5b444c", "8a6b62")]

def stained(tint, y):
    """Stone that has stood in salt water: dark below the flood line, with a white crust along it."""
    if y < land.CREST - .1:
        return tint.lerp(random.choice(STAINED), .55)
    return tint.lerp(SALT, .5 if y < land.CREST + .22 else 0)

def sheet(module, rows, paint, toward):
    """A curved surface through rows of points; every face is turned to look the way toward(centre) says."""
    n, points = len(rows[0]), [V(p) for r in rows for p in r]
    faces, colors = [], []
    for k in range(len(rows) - 1):
        for i in range(n - 1):
            f = [k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1]
            a, b, c, d = (points[j] for j in f)
            normal = (c - a).cross(d - b)
            if normal.dot(toward((a + b + c + d) / 4)) < 0:
                f = f[::-1]
            faces.append(f)
            colors.append([paint(points[j]) for j in f])
    module.add(points, faces, colors)

# ---- the ground --------------------------------------------------------------------------------------------------------------

def lay_ground():
    xs, zs = spread((-62, -50, 1.5), (-50, 49, .5), (49, 69, 1.25)), spread((-8, 128, .5), (128, 136, 1.25))
    x, z = np.meshgrid(xs, zs)
    room, high = land.region(x, z), land.high(x, z)[0]
    rng = np.random.default_rng(71)
    step = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    loose = np.where(np.abs(high) > .8, .26, 0) * step
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    y, high = land.height(x, z), land.high(x, z)[0]
    dike, i_, k_ = land.grid(x, z)
    kind, pool = land.pan_kind(i_, k_), land.in_pool(x, z)
    n, m, index, points, faces, colors = len(xs), len(zs), {}, [], [], []

    def corner(k, i):
        if (k, i) not in index:
            index[k, i] = len(points)
            points.append(V((x[k, i], y[k, i], z[k, i])))
        return index[k, i]

    def paint(k, i, up, tone):
        px, py, pz = x[k, i], y[k, i], z[k, i]
        bit, patch = fine_at(px, pz), patch_at(px, pz)
        if px > 50:
            q = py / 2.3 + patch
            return CLIFF[int(math.floor(q)) % 4].lerp(lin("8f9a5a"), clamp((up - .8) * 4 + patch) * .8) * tone
        if high[k, i] > -.15:
            return GROUT.lerp(DIKE_TOP, clamp(.5 + bit)) * tone if near_paved(px, pz) else SALT.lerp(SALT_ROSE, clamp(.35 + patch * .8 - bit * .5)) * tone
        if pool[k, i] > -.6:
            return SILT.lerp(SALT, clamp(1.1 - pool[k, i] * .7 + bit * .5)) * tone
        # Dikes of packed salt and stone; between them silt, crusted white where it is nearly dry.
        c = {0: SILT, 1: SALT.lerp(SALT_ROSE, clamp(.3 + patch * .9)), 2: SILT_ROSE}[int(kind[k, i])]
        c = c.lerp(SALT, clamp((py - .06) * 5 + bit * .5) * .6)
        c = c.lerp(SILT_DEEP, clamp(-(py + .05) * .5))
        crack = abs(noise.noise(V((px * .9, 3, pz * .9))))
        if kind[k, i] == 1 and crack < .06:
            c = c.lerp(SALT_SHADE, .6)
        # The dikes are trodden stone with salt in the joints, and dark where the water licks them.
        bank = DIKE_TOP.lerp(SALT if bit > 0 else GROUT, clamp(abs(bit) * 1.1)).lerp(WET, .7 * smooth(.3, .16, py))
        return c.lerp(bank, smooth(.98, .8, dike[k, i])) * tone

    for k in range(m - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            if max(y[q] for q in ring) < -.9 and max(room[q] for q in ring) < 0 or z[k, i] > 128 and x[k, i] < 50 and max(y[q] for q in ring) < 0:
                continue
            flat = abs(y[ring[0]] - y[ring[2]]) <= abs(y[ring[1]] - y[ring[3]])
            for tri in ((0, 1, 2), (0, 2, 3)) if flat else ((0, 1, 3), (1, 2, 3)):
                q = [ring[t] for t in tri]
                a, b, c = (V((x[p], y[p], z[p])) for p in q)
                normal = (b - a).cross(c - a).normalized()
                tone = .82 + .18 * max(0, normal.dot(SUN)) + random.uniform(-.015, .015)
                faces.append([corner(*p) for p in q])
                colors.append([paint(*p, normal.y, tone) for p in q])
    ground.add(points, faces, colors)

PAVED_LINES = land.ROADS + land.STAIRS
def paved(x, z):
    """How far inside what was built, rather than what the salt left, a place is."""
    d = trail(x, z, PAVED_LINES)[0]
    for x0, z0, r, _ in land.PAVED + land.TOWERS:
        d = np.maximum(d, r - np.hypot(x - x0, z - z0))
    return np.maximum(d, land.spans(x, z))
BUILT = paved(near.x, near.z)
built_at = lambda x, z: near.at(BUILT, x, z)
near_paved = lambda x, z: built_at(x, z) > -.3
lay_ground()

# The edge of everything. Inside it people may go anywhere, and fall where it is deep.
gx, gz = np.arange(-50, 50, .25), np.arange(-8, 131, .25)
mx, mz = np.meshgrid(gx, gz)
for a, b in contour(land.region(mx, mz) - .25, gx, gz):
    points = [V((p[0], h, p[1])) for p in (a, b) for h in (-3, 11)]
    rail.add(points, [[0, 1, 3, 2]], [WHITE])        # one sheet for each side
    rail.add(points, [[2, 3, 1, 0]], [WHITE])

# ---- paving, and kerbs with blue tiles: what never goes under -------------------------------------------------------------------

def cut(poly, across_, size, askew=10):
    """Like scenekit's paving, but gives the stones back."""
    if area(poly) < random.uniform(*size):
        return [poly]
    turn = radians(random.uniform(-askew, askew)) + across_
    n = (cos(turn), sin(turn))
    reach = [p[0] * n[0] + p[1] * n[1] for p in poly]
    d, out = min(reach) + (max(reach) - min(reach)) * random.uniform(.38, .62), []
    for half in (clip(poly, n, d), clip(poly, (-n[0], -n[1]), -d)):
        if len(half) >= 3 and area(half) > .03:
            a = [p[0] * cos(across_) + p[1] * sin(across_) for p in half]
            o = [-p[0] * sin(across_) + p[1] * cos(across_) for p in half]
            out += cut(half, across_ if max(a) - min(a) > (max(o) - min(o)) * 1.1 else across_ + pi / 2, size, askew)
    return out

laid = set()
def road(poly, turn, size=(.5, 1.5), keep=-.55, edge=.32):
    """Flagstones over whatever of this shape is built ground. Salt has blown in between them."""
    if area(poly) < 0:
        poly = poly[::-1]
    for piece in cut(poly, turn, size):
        cx, cz = sum(p[0] for p in piece) / len(piece), sum(p[1] for p in piece) / len(piece)
        spot = (round(cx * 1.6), round(cz * 1.6))
        if spot in laid or noise.noise(V((cx * .33, 7, cz * .33))) < keep or built_at(cx, cz) < edge:
            continue
        loop = inset(piece, random.uniform(.02, .045))
        if len(loop) < 3 or area(loop) < .06:
            continue
        laid.add(spot)
        up = random.uniform(.012, .035)
        tint = random.choice(PAVE).lerp(SALT, clamp(.1 + patch_at(cx, cz) * .5 - fine_at(cx, cz) * .5, 0, .6))
        hull(stones, [V((p, ground_at(cx, cz) * .4 + ground_at(p, q) * .6 + h, q)) for p, q in loop for h in (up, -.12)], tint, bevel=.022, ao=.05, jitter=.04)

def beside(p, q, r, side):
    dx, dz = q[0] - p[0], q[1] - p[1]
    size = math.hypot(dx, dz) or 1
    return p[0] - dz / size * r * side, p[1] + dx / size * r * side

def kerb(line, low=-.35, tiles=True, top=None):
    """The edge of a causeway: a stained footing, cut stones on it, and blue tiles along the top."""
    pts = [V((p[0], 0, p[1])) for p in line]
    s, lengths = 0, np.cumsum([0] + [(b - a).length for a, b in zip(pts, pts[1:])])
    def at(d):
        i = max(0, min(int(np.searchsorted(lengths, d, "right")) - 1, len(pts) - 2))
        return pts[i].lerp(pts[i + 1], (d - lengths[i]) / max(lengths[i + 1] - lengths[i], 1e-6)), (pts[i + 1] - pts[i]).normalized()
    while s < lengths[-1]:
        wide = random.uniform(.7, 1.25)
        p, d = at(min(s + wide / 2, lengths[-1]))
        s += wide
        b = built_at(p.x, p.z)
        if not -.4 < b < .5:
            continue                                                       # another road joins here
        gx_, gz_ = built_at(p.x + .3, p.z) - built_at(p.x - .3, p.z), built_at(p.x, p.z + .3) - built_at(p.x, p.z - .3)
        size = math.hypot(gx_, gz_) or 1
        ix, iz = gx_ / size, gz_ / size
        y = top if top is not None else ground_at(p.x + ix * .45, p.z + iz * .45)
        if ground_at(p.x - ix * .9, p.z - iz * .9) > y - .3:
            continue
        yaw = degrees(math.atan2(d.x, d.z)) + 90
        gone = noise.noise(V((p.x * .4, 11, p.z * .4))) > .42
        course, drop = y - .32, 0
        while course > low:
            tall = .5 if drop else .36
            if not (gone and not drop):
                stone(stones, (p.x + ix * (.1 - .05 * drop), course + tall / 2 - (0 if drop else .02), p.z + iz * (.1 - .05 * drop)), (wide * .985, tall, .56), yaw + random.uniform(-1, 1), rough=.03,
                      chips=random.choice((0, 1, 1, 2)), tint=stained(random.choice(MASON), course + tall / 2), bevel=.035, ao=.12)
            course, drop = course - .5, drop + 1
        if tiles and not gone:
            t = -wide / 2 + .1
            while t < wide / 2 - .06:
                if random.random() > .08:
                    q = p + d * t
                    box(stones, (q.x + ix * .12, y + .05, q.z + iz * .12), (.17, .07, .3), yaw, random.choice(TILE) * random.uniform(.9, 1.1), bevel=.012, ao=0, jitter=.02)
                t += .2

circle = lambda x, z, r, a=0., b=360.: [(x + cos(radians(t)) * r, z + sin(radians(t)) * r) for t in np.arange(a, b + 1, 4)]
for nodes in (land.ROAD_A, land.ROAD_B, land.ROAD_C, land.ROAD_D, land.WEST, land.PASSAGE, land.OUT):
    line, k = curve(nodes), 0
    while k < len(line) - 2:
        e = min(k + 3, len(line) - 1)
        a, b = line[k], line[e]
        c = line[min(e + 1, len(line) - 1)] if e < len(line) - 1 else 2 * b - line[e - 1]
        road([beside(a, line[k + 1], a[3], 1), beside(b, c, b[3], 1), beside(b, c, b[3], -1), beside(a, line[k + 1], a[3], -1)], math.atan2(b[1] - a[1], b[0] - a[0]), (.45, 1.3))
        k += 3
    for side in (1, -1):
        kerb([beside(p, q, p[3], side) for p, q in zip(line[:-1], line[1:])])
    for end, before in ((line[0], line[2]), (line[-1], line[-3])):
        kerb([beside(end, before, r, 1) for r in np.linspace(-end[3], end[3], 7)])
for x0, z0, r, level in land.PAVED:
    road([(x0 - r, z0 - r), (x0 + r, z0 - r), (x0 + r, z0 + r), (x0 - r, z0 + r)], random.uniform(-.3, .3), (.8, 2.4))
    if level == HIGH:
        kerb(circle(x0, z0, r))
for x0, z0, r in [land.CRANE_TOP, land.STORE] + land.RACKS:
    road([(x0 - r, z0 - r), (x0 + r, z0 - r), (x0 + r, z0 + r), (x0 - r, z0 + r)], .2, (.6, 1.8))
    kerb(circle(x0, z0, r), low=-.4, top=TOP)
# The tide house's floor: rings of tiles round the well.
for r, n in ((2.3, 40), (2.6, 44), (5.3, 84)):
    for k in range(n):
        if random.random() > .1:
            a = k * 2 * pi / n
            box(stones, (cos(a) * r, HIGH + .045, 47 + sin(a) * r), (.24, .06, .24), -degrees(a), random.choice(TILE), bevel=.012, ao=0)

def steps(nodes, tread=.42):
    line, since = curve(nodes, .11), tread
    for p, q in zip(line[:-1], line[1:]):
        since += math.hypot(q[0] - p[0], q[1] - p[1])
        if since < tread:
            continue
        since, yaw, s = 0, degrees(math.atan2(q[0] - p[0], q[1] - p[1])), -p[3]
        while s < p[3] - .15:
            wide = min(random.uniform(.8, 1.7), p[3] - s)
            x, z = beside(p, q, s + wide / 2, -1)
            stone(stones, (x, ground_at(x, z) - .12, z), (wide * .975, .32, tread * 1.06), yaw + random.uniform(-.8, .8), rough=.02, chips=random.choice((0, 1, 1)), tint=random.choice(PAVE), bevel=.028, ao=.28)
            s += wide
steps(land.DOWN); steps(land.CRANE)
for nodes in (land.DOWN, land.CRANE):
    line = curve(nodes)
    for side in (1, -1):
        kerb([beside(p, q, p[3], side) for p, q in zip(line[:-1], line[1:])], low=-.4)

# ---- salt -------------------------------------------------------------------------------------------------------------------------

def slabs(x0, z0, r, y, size, thick=.22, edge=.9, spare=0.):
    """Salt that dried and cracked: many-sided plates, thickest and most broken at the rim."""
    for piece in cut([(x0 + cos(a) * r, z0 + sin(a) * r) for a in np.linspace(0, 2 * pi, 15)[:-1]], random.uniform(0, 3), size, askew=42):
        cx, cz = sum(p[0] for p in piece) / len(piece), sum(p[1] for p in piece) / len(piece)
        loop = inset(piece, random.uniform(.03, .07))
        if len(loop) < 3 or area(loop) < .08 or random.random() < spare:
            continue
        base = y if y is not None else ground_at(cx, cz)
        if y is None and abs(base - HIGH) > .5:
            continue
        up, lean = random.uniform(.03, .1), (random.uniform(-.03, .03), random.uniform(-.03, .03))
        tint = SALT.lerp(SALT_ROSE, clamp(.3 + patch_at(cx, cz) * .8 + random.uniform(-.2, .2)))
        hull(salt, [V((p, base + h + (p - cx) * lean[0] + (q - cz) * lean[1], q)) for p, q in loop for h in (up, -thick)], tint, bevel=.05, ao=.35, jitter=.03, edge=.05)

def crystals(x, y, z, r, n, module=None, tints=None):
    for _ in range(n):
        a, out = random.uniform(0, 2 * pi), random.uniform(0, r)
        tall, lean = random.uniform(.25, .8) * (1.2 - out / r * .7), random.uniform(.1, .5)
        root = V((x + cos(a) * out, y - .08, z + sin(a) * out))
        tip = root + V((cos(a) * lean * tall, tall, sin(a) * lean * tall))
        tube(module or salt, root, root.lerp(tip, .75), tall * .2, tall * .17, (tints and random.choice(tints)) or SALT.lerp(SALT_ROSE, random.random() * .7), n=5, bevel=0, ao=.3)
        tube(module or salt, root.lerp(tip, .75), tip, tall * .17, .01, (tints and random.choice(tints)) or SALT, n=5, bevel=0, ao=0)

for f in land.FLOES:
    slabs(*f, None, (.5, 1.9))
    # Its rim: broken plates that lean on it, half in the water.
    for a in np.arange(0, 2 * pi, 1.05 / f[2]):
        a += random.uniform(-.15, .15)
        r = f[2]
        while dry_at(f[0] + cos(a) * r, f[1] + sin(a) * r) > .05 and r < f[2] + 1.5:
            r += .1
        while dry_at(f[0] + cos(a) * r, f[1] + sin(a) * r) < -.05 and r > 1:
            r -= .1
        w = random.uniform(.8, 1.5)
        x, z = f[0] + cos(a) * (r + .1), f[1] + sin(a) * (r + .1)
        for low, tall, out in ((-.25, .72, .16), (.42, .62, .05), (.92, .4, 0)):
            stone(salt, (x + cos(a) * out, low + tall / 2, z + sin(a) * out), (w * random.uniform(.8, 1.1), tall, .7), 90 - degrees(a) + random.uniform(-14, 14), rough=.1, chips=3,
                  tint=SALT.lerp(SALT_ROSE if low > .3 else SALT_SHADE, random.uniform(.15, .55)), bevel=.06, ao=.3, edge=.06)
    if random.random() < .5:
        a = random.uniform(.4, 2.7)
        crystals(f[0] + cos(a) * f[2] * .75, HIGH, f[1] + sin(a) * f[2] * .75, .6, 7)
mound = land.MOUND
slabs(*mound, None, (1.2, 4.2), spare=.35)
for a in np.arange(0, 2 * pi, .12):
    r = mound[2] + 1.6
    while dry_at(mound[0] + cos(a) * r, mound[1] + sin(a) * r) < 0 and r > 4:
        r -= .1
    x, z = mound[0] + cos(a) * r, mound[1] + sin(a) * r
    if land.wreck(np.array([x]), np.array([z]))[0][0] > -.4:
        continue
    for low, tall in ((-.25, .8), (.5, .8)):
        stone(salt, (x, low + tall / 2, z), (random.uniform(1, 1.7), tall, .8), 90 - degrees(a) + random.uniform(-14, 14), rough=.12, chips=3, tint=SALT.lerp(SALT_ROSE if low > 0 else SALT_SHADE, random.uniform(.15, .55)), bevel=.07, ao=.3, edge=.06)
for s in land.SHELVES:
    slabs(s[0], s[1], s[2], land.SHELF, (.5, 1.6), thick=.6)
    for a in np.arange(0, 2 * pi, .62):
        stone(salt, (s[0] + cos(a) * s[2], land.SHELF / 2 - .12, s[1] + sin(a) * s[2]), (1.2, land.SHELF + .1, .6), 90 - degrees(a) + random.uniform(-10, 10), rough=.1, chips=3, tint=SALT.lerp(SALT_ROSE, random.uniform(.1, .5)), bevel=.06, ao=.3)
# Plates that drift, and heaps the rakers left.
count = 0
while count < 150:
    x, z = random.uniform(-58, 48), random.uniform(10, 132)
    if dry_at(x, z) > -1 or pool_at(x, z) > 1.5 or ground_at(x, z) > .06 or -1.2 < room_at(x, z) < .6 or z < 14 and x > -20:
        continue
    count += 1
    slabs(x, z, random.uniform(.5, 1.5) * (1.8 if room_at(x, z) < 0 else 1), WATER - .04, (.35, 1.1), thick=.1, spare=.15)
def heap(x, z, r, tall, y):
    rows = [[(x + cos(a) * r * s * (1 + .12 * noise.noise(V((cos(a) * 2 + x, z, sin(a) * 2)))), y - .1 + tall * (1 - s) ** .85, z + sin(a) * r * s) for a in np.linspace(0, 2 * pi, 15)] for s in (1, .75, .5, .25, .02)]
    sheet(salt, rows, lambda p: SALT_ROSE.lerp(SALT, clamp((p.y - y) / tall * 1.6)), lambda c: V((0, 1, 0)))
    solid(x, y, z, r * 1.1, tall, r * 1.1, 20)
for x, z, r, tall in ((3.4, 20.6, .95, 1.05), (9.6, 16.4, .8, .85), (-36.8, 47.2, 1.5, 1.5), (-23.6, 44.8, 1.1, 1.2), (4.6, 45, .9, .95), (40.6, 70, 1.5, 1.6), (33.4, 63.6, 1.1, 1.2), (-28.6, 125.4, 1.1, 1.2), (2.2, 80.4, .9, 1.)):
    heap(x, z, r, tall, ground_at(x, z))

# ---- towers: the crane, the store, the racks between them, the aqueduct ---------------------------------------------------------------

def drum(x0, z0, r, top, low, batter=.05, module=None):
    """A round of masonry standing in the water."""
    y = top
    while y > low:
        tall, r_ = random.uniform(.5, .66), r + (top - y) * batter
        a = random.uniform(0, .4)
        end = a + 2 * pi
        while a < end - .02:
            wide = min(random.uniform(.9, 1.7) / r_, end - a)
            m = a + wide / 2
            # Nobody ever sees the side that looks north.
            if sin(m) < .72:
                stone(module or stones, (x0 + cos(m) * (r_ - .3), y - tall / 2, z0 + sin(m) * (r_ - .3)), (wide * r_ * .985, tall * .98, .62), 90 - degrees(m), rough=.035, chips=random.choice((0, 1, 1, 2)),
                      tint=stained(random.choice(MASON), y - tall / 2), bevel=.04, ao=.12)
            a += wide
        y -= tall
drum(*land.CRANE_TOP, TOP - .3, -.6)
drum(*land.STORE, TOP - .3, -.6, .03)
for r in land.RACKS:
    drum(*r, TOP - .3, -.6, .07)

def arches(module, a, b, top, low, bays, deep=2.6, tints=MASON, broken_=False, thick=1.1, paint=lambda c, p: c):
    """An aqueduct's bays from a to b. A broken one ends in stumps, and hangs in the air by nothing at all."""
    a, b = V((a[0], 0, a[1])), V((b[0], 0, b[1]))
    d = (b - a) / bays
    size, u = d.length, d.normalized()
    n = V((-d.z, 0, d.x)).normalized()
    n = n if n.z < 0 else -n
    pier, yaw = size * .2, degrees(math.atan2(-u.z, u.x))
    for i in range(bays + 1):
        p = a + d * i
        foot = low if not broken_ else low + random.uniform(0, (top - low) * .55)
        hull(module, [p + u * sx * pier * (.6 if y > foot else (.75 if not broken_ else .25)) + n * sz * deep * (.5 if y > foot else (.62 if not broken_ else .3)) + V((0, y, 0)) for sx in (-1, 1) for sz in (-1, 1) for y in (foot, top - thick * .5)],
             random.choice(tints), bevel=0, ao=.18, jitter=.03)
        box(module, (p.x, top - thick * .5 - .5, p.z), (pier * 1.6, .3, deep * 1.12), yaw, random.choice(tints) * .94, bevel=0, ao=0)
        if i < bays:
            r, mid = size / 2 - pier * .55, p + d / 2
            ring = [mid + u * cos(t) * r + V((0, top - thick - r + sin(t) * r, 0)) for t in np.linspace(pi, 0, 11)]
            lid = [V((q.x, top - .1, q.z)) for q in ring]
            tint, dark = random.choice(tints), random.choice(tints) * .58
            sheet(module, [[q + n * deep * .46 for q in ring], [q + n * deep * .46 for q in lid]], lambda q: tint, lambda c: n)
            sheet(module, [[q + n * deep * .46 for q in ring], [q - n * deep * .46 for q in ring]], lambda q: dark, lambda c: V((0, -1, 0)))
    m = (a + b) / 2
    box(module, (m.x, top - .19, m.z), ((b - a).length + pier * 1.4, .5, deep * 1.1), yaw, tints[2], bevel=0, ao=0)
    return u, n

for a, b in SPANS:
    u, n = arches(stones, a, b, TOP - .12, -.8, 1, deep=SPAN * 2 - .1, thick=.9)
    line = np.array([(*a, TOP, SPAN), *[((a[0] * (1 - t) + b[0] * t), (a[1] * (1 - t) + b[1] * t), TOP, SPAN) for t in (.33, .66)], (*b, TOP, SPAN)])
    road([beside(line[0], line[1], SPAN, 1), beside(line[-1], 2 * line[-1] - line[-2], SPAN, 1), beside(line[-1], 2 * line[-1] - line[-2], SPAN, -1), beside(line[0], line[1], SPAN, -1)], math.atan2(b[1] - a[1], b[0] - a[0]), (.4, 1.1), edge=.1)
    for side in (1, -1):
        kerb([beside(p, q, SPAN, side) for p, q in zip(line[:-1], line[1:])] + [beside(line[-1], 2 * line[-1] - line[-2], SPAN, side)], low=TOP - .5, top=TOP)
# What fell out of it.
for x, z in ((25.6, 73.2), (18, 75.4), (18.6, 77.4)):
    for _ in range(4):
        stone(stones, (x + random.uniform(-1.4, 1.4), random.uniform(-.2, .3), z + random.uniform(-1.2, 1.2)), (random.uniform(.6, 1.4), random.uniform(.6, 1), random.uniform(.6, 1.1)), random.uniform(0, 90), pitch=random.uniform(-25, 25), roll=random.uniform(-25, 25),
              rough=.08, chips=3, tint=stained(random.choice(MASON), .4), bevel=.05)

# ---- the ropeway ------------------------------------------------------------------------------------------------------------------------

CABLE = TOP + 3.4
def post(x, z, y, tall, reach):
    """A timber gallows with a brass wheel."""
    for e in (-1, 1):
        tube(stones, (x + e * reach, y - .3, z), (x + e * reach * .86, y + tall, z), .17, .14, random.choice(TIMBER), n=7, bevel=.02)
        solid(x + e * reach, y, z, .4, 2.4, .4)
    tube(stones, (x - reach * 1.05, y + tall - .3, z), (x + reach * 1.05, y + tall - .3, z), .15, .15, TIMBER[0], n=7, bevel=.02)
    for e in (-1, 1):
        tube(stones, (x + e * reach * .9, y + tall * .55, z), (x + e * reach * .35, y + tall - .3, z), .1, .1, TIMBER[2], n=6, bevel=0)
for end in (0, 1):
    ax, az = ROPE_OUT[end]
    bx, bz = ROPE_BACK[end]
    mx_, mz_ = (ax + bx) / 2, (az + bz) / 2
    inward = -2.4 if end == 0 else 2.6
    d = V((ax - ROPE_OUT[1 - end][0], 0, az - ROPE_OUT[1 - end][1])).normalized()
    cx, cz = mx_ + d.x * 2.1, mz_ + d.z * 2.1
    # The great wheel the rope runs round.
    r = math.hypot(ax - bx, az - bz) / 2
    ring = [V((cx + cos(a) * r, CABLE, cz + sin(a) * r)) for a in np.linspace(0, 2 * pi, 25)]
    for p, q in zip(ring, ring[1:]):
        tube(stones, p, q, .12, .12, GOLD, n=6, bevel=0, ao=0)
    for a in np.arange(0, 2 * pi, pi / 4):
        tube(stones, (cx, CABLE, cz), (cx + cos(a) * r, CABLE, cz + sin(a) * r), .07, .07, TIMBER[1], n=5, bevel=0, ao=0)
    base = TOP if end else TOP
    tube(stones, (cx, base - .4, cz), (cx, CABLE + .5, cz), .24, .2, TIMBER[3], n=8, bevel=.02)
    lump(stones, (cx, CABLE + .6, cz), .3, GOLD_LIT, n=9, bevel=0, ao=0)
    solid(cx, base, cz, .6, 3, .6)
    if dry_at(cx, cz) < .3:
        # Its foot stands in the water.
        tube(stones, (cx, -1, cz), (cx, base, cz), .34, .24, TIMBER[3], n=8, bevel=.02)
for a, b in (ROPE_OUT, ROPE_BACK):
    d = V((b[0] - a[0], 0, b[1] - a[1])).normalized()
    p, q = V((a[0], CABLE, a[1])) - d * 2.1, V((b[0], CABLE, b[1])) + d * 2.1
    tube(stones, p, q, .045, .045, IRON, n=5, bevel=0, ao=0)
PLACES["ropes"] = [{"from": [a[0], TOP, a[1]], "to": [b[0], TOP, b[1]]} for a, b in (ROPE_OUT, ROPE_BACK)]
PLACES["cable"] = CABLE

basket = Module("SP_Basket", mats["painted"])
box(basket, (0, -.09, 0), (2.3, .18, 2.3), tint=TIMBER[0], bevel=.03)
for k in range(8):
    box(basket, (-1.02 + k * .29, .012, 0), (.26, .04, 2.2), tint=random.choice(TIMBER), bevel=.01, ao=0)
for e in (-1, 1):
    for f in (0, 1):
        box(basket, *(((e * 1.13, .16, 0), (.1, .34, 2.36)) if f else ((0, .16, e * 1.13), (2.36, .34, .1))), tint=random.choice(TIMBER), bevel=.02)
        box(basket, *(((e * 1.14, .32, 0), (.14, .07, 2.4)) if f else ((0, .32, e * 1.14), (2.4, .07, .14))), tint=GOLD, bevel=.015, ao=0)
        tube(basket, (e * 1.08, .3, (2 * f - 1) * 1.08), (0, 3.2, 0), .035, .03, ROPE, n=5, bevel=0, ao=0)
lump(basket, (0, 3.3, 0), .17, GOLD_LIT, n=8, bevel=0, ao=0)

# The crane on the first tower: an arm out over the water, with its hook.
cx, cz = 25.6, 29.2
for e in (-1, 1):
    tube(stones, (cx + e * .8, TOP - .1, cz), (cx, TOP + 5.6, cz + .3), .18, .13, random.choice(TIMBER), n=7, bevel=.02)
tube(stones, (cx + .2, TOP + 1, cz - 1), (cx - 5.6, TOP + 6.6, cz + 5.4), .2, .13, TIMBER[2], n=7, bevel=.02)
tube(stones, (cx, TOP + 5.6, cz + .3), (cx - 5.6, TOP + 6.6, cz + 5.4), .04, .04, ROPE, n=5, bevel=0, ao=0)
tube(stones, (cx - 5.6, TOP + 6.6, cz + 5.4), (cx - 5.6, 3.4, cz + 5.4), .04, .04, ROPE, n=5, bevel=0, ao=0)
hull(stones, [(cx - 5.6 + x, 2.2 + y, cz + 5.4 + z) for x in (-.7, .7) for z in (-.7, .7) for y in (0, 1.1)], TIMBER[1], bevel=.05)
tube(stones, (cx - .9, TOP + .8, cz - .5), (cx + .9, TOP + .8, cz - .5), .42, .42, ROPE, n=12, bevel=.03)
solid(cx, TOP, cz, 2, 2.6, .9)

def lamp(x, y, z, s=1.):
    """A post with a brass lantern."""
    stone(stones, (x, y + .45 * s, z), (.5 * s, .95 * s, .5 * s), random.uniform(-3, 3), rough=.03, chips=2, tint=random.choice(MASON), bevel=.04)
    box(stones, (x, y + .96 * s, z), (.62 * s, .12 * s, .62 * s), tint=random.choice(TILE), bevel=.02)
    lump(lights, (x, y + 1.3 * s, z), .19 * s, LAMP, squash=1.2, n=9, bevel=0, ao=0, jitter=0)
    for dx in (-1, 1):
        for dz in (-1, 1):
            tube(stones, (x + dx * .2 * s, y + 1. * s, z + dz * .2 * s), (x + dx * .2 * s, y + 1.6 * s, z + dz * .2 * s), .03 * s, .03 * s, GOLD, n=5, bevel=0, ao=0)
    hull(stones, [(x + a * .32 * s, y + 1.6 * s, z + b * .32 * s) for a in (-1, 1) for b in (-1, 1)] + [(x, y + 1.95 * s, z)], GOLD, bevel=.02, ao=0)
    solid(x, y, z, .5 * s, 2 * s, .5 * s)

for x, z in ((-4.6, -1.6), (4.8, -2.2), (10.6, 20.4), (2.8, 20.8), (-4.4, 42.6), (5.4, 43.4), (1.4, 80.6), (10.8, 80.2), (3.2, 91.2), (8.9, 91.2), (-21.8, 119.4), (-29.4, 118.8), (24.7, 26), (41.6, 63.2), (31.8, 65)):
    lamp(x, ground_at(x, z) - .03, z)

# ---- the tide house: columns round a well, and what is left of its arcade -----------------------------------------------------------------

def column(x, y, z, tall, r=.42, module=None, broken_=False):
    module = module or stones
    stone(module, (x, y + .2, z), (r * 3, .45, r * 3), random.uniform(-6, 6), rough=.04, chips=2, tint=random.choice(MASON), bevel=.05)
    h = y + .4
    while h < y + tall:
        t = min(random.uniform(.7, 1.1), y + tall - h)
        tube(module, (x + random.uniform(-.02, .02), h, z), (x, h + t - .02, z), r, r * .97, random.choice(MASON), n=12, bevel=.03, ao=.1)
        h += t
    if not broken_:
        stone(module, (x, y + tall + .16, z), (r * 2.9, .36, r * 2.9), 0, rough=.03, chips=1, tint=random.choice(MASON), bevel=.05)
    solid(x, y, z, r * 2, tall, r * 2)

ring = [(cos(radians(a)) * 5.7, 47 + sin(radians(a)) * 5.7) for a in (28, 58, 90, 122, 152)]
for k, (x, z) in enumerate(ring):
    column(x, HIGH, z, 4.6 if 0 < k < 4 else 2.2, broken_=not 0 < k < 4)
for (ax, az), (bx, bz) in zip(ring[1:3], ring[2:4]):
    a, b = V((ax, HIGH + 4.9, az)), V((bx, HIGH + 4.9, bz))
    u, r = (b - a).normalized(), (b - a).length / 2
    m, k = (a + b) / 2, 9
    for i in range(k):
        t0, t1 = pi - pi * i / k, pi - pi * (i + 1) / k
        q = [m + u * cos(t) * s + V((0, sin(t) * s, 0)) for t in (t0, t1) for s in (r - .25, r + .3)]
        n = V((-u.z, 0, u.x)) * .34
        hull(stones, [p + n * e for p in q for e in (-1, 1)], random.choice(MASON), bevel=.03, ao=.05)
# The well: the tide's own measure stands in it, a brass ring over violet water.
for a in np.arange(0, 2 * pi, pi / 7):
    stone(stones, (cos(a) * 1.25, HIGH + .28, 47 + sin(a) * 1.25), (.6, .6, .42), 90 - degrees(a), rough=.03, chips=1, tint=random.choice(MASON), bevel=.04)
    box(stones, (cos(a) * 1.25, HIGH + .61, 47 + sin(a) * 1.25), (.54, .07, .4), 90 - degrees(a), random.choice(TILE), bevel=.015, ao=0)
sheet(glows, [[(cos(a) * r, HIGH + .42, 47 + sin(a) * r) for a in np.linspace(0, 2 * pi, 15)] for r in (.02, 1.05)], lambda p: VIOLET.lerp(VIOLET_LIT, .5 + .5 * noise.noise(p * 2)), lambda c: V((0, 1, 0)))
for a in np.linspace(0, 2 * pi, 21)[:-1]:
    b = a + 2 * pi / 20
    tube(stones, (cos(a) * .95, HIGH + 1.75 + sin(a) * .95, 47), (cos(b) * .95, HIGH + 1.75 + sin(b) * .95, 47), .06, .06, GOLD, n=6, bevel=0, ao=0)
tube(stones, (0, HIGH + .3, 47), (0, HIGH + .8, 47), .09, .07, GOLD, n=7, bevel=0, ao=0)
solid(0, HIGH, 47, 2.4, 2.4, 2.4)

# ---- the wreck -----------------------------------------------------------------------------------------------------------------------------

AX = V((BOW[0] - STERN[0], 0, BOW[1] - STERN[1]))
LONG = AX.length
AX.normalize()
SIDE = V((-AX.z, 0, AX.x))                                                # to the left of the way from stern to bow: north-west
def hull_at(s, off, y=0.):
    p = V((STERN[0], 0, STERN[1])) + AX * s + SIDE * off
    return V((p.x, DECK[0] + (DECK[1] - DECK[0]) * s / LONG + y, p.z))
def beam_at(s):
    t = clamp(s / LONG)
    return BEAM * (1 - .12 * ((.62 - t) / .62) ** 2 if t < .62 else 1 - ((t - .62) / .38) ** 2.1)
stations = list(np.linspace(0, LONG * .985, 23))
for side in (-1, 1):
    for level in range(8):
        # Strakes, with a few missing where the sea got in.
        for k in range(0, len(stations) - 1):
            s0, s1 = stations[k], stations[k + 1]
            if noise.noise(V((s0 * .3, level * .7, side * 9))) > .34 and level > 1:
                continue
            y0, y1 = .02 - level * .5, .02 - (level + 1) * .5
            curve_ = lambda s, y: beam_at(s) * (1.02 - .1 * (-y / 4) ** 2) + .1
            q = [hull_at(s, side * curve_(s, y), y) for s in (s0, s1) for y in (y0, y1)]
            inn = [p - SIDE * side * .14 for p in q]
            if max(p.y for p in q) < .7:
                continue
            hull(stones, q + inn, SHIP[(level + k // 5) % 4].lerp(SALT, clamp(.75 - (sum(p.y for p in q) / 4 - 1.2) * .7, 0, .8)), bevel=.015, ao=.05, jitter=.05)
s_ = 0.
while s_ < LONG - .3:
    # The deck, planked along.
    long_ = random.uniform(1.8, 3.2)
    b = beam_at(s_ + long_ / 2)
    for off in np.arange(-b + .14, b, .3):
        shift = random.uniform(-.5, .5)
        p, q = clamp(s_ + shift, 0, LONG - .4), clamp(s_ + long_ + shift - .03, 0, LONG - .3)
        if q - p < .3 or abs(off) > beam_at(q) - .05:
            continue
        hull(stones, [hull_at(s, off + e * .138, y) for s in (p, q) for e in (-1, 1) for y in (.035, -.05)], random.choice(SHIP).lerp(lin("b79c90"), .45).lerp(SALT, clamp(.25 + patch_at(hull_at(p, off).x, hull_at(p, off).z), 0, .6)), bevel=.012, ao=0, jitter=.05)
    s_ += long_
for side in (-1, 1):
    # Bulwarks: a rail on stanchions, gone where the mast fell across.
    for k in range(len(stations) - 1):
        s0, s1 = stations[k], stations[k + 1]
        mid = hull_at((s0 + s1) / 2, side * beam_at((s0 + s1) / 2))
        if side < 0 and math.hypot(mid.x + 27.4, mid.z - 40.6) < 2.6 or noise.noise(V((s0 * .5, 20, side))) > .3:
            continue
        a, b = hull_at(s0, side * beam_at(s0), .62), hull_at(s1, side * beam_at(s1), .62)
        tube(stones, a, b, .09, .09, SHIP[2], n=6, bevel=0, ao=0)
        tube(stones, a - V((0, .6, 0)), a, .07, .07, SHIP[0], n=6, bevel=0, ao=0)
        yaw = degrees(math.atan2((b - a).x, (b - a).z))
        solid((a.x + b.x) / 2, (a.y + b.y) / 2 - .62, (a.z + b.z) / 2, .16, .75, (b - a).length, yaw)
# Mast, yard and what is left of a sail; the other mast lies over the side and is the way up.
foot = hull_at(LONG * .44, .7)
tube(stones, foot - V((0, .4, 0)), foot + V((-.5, 9.6, .3)), .3, .17, SHIP[1], n=9, bevel=.02)
solid(foot.x, foot.y, foot.z, .7, 3, .7)
yard = foot + V((-.4, 7.6, .2))
tube(stones, yard - AX * 3.4 + V((0, -.5, 0)), yard + AX * 3.2 + V((0, .6, 0)), .11, .11, SHIP[3], n=7, bevel=0)
rows = [[yard + AX * u + V((.25 * sin(v * 3 + u), -v * (2.6 + 1.3 * noise.noise(V((u * .7, 4, 0)))) + u * .16, -.3 * sin(v * 2.4))) for u in np.linspace(-3.1, 1.6, 9)] for v in np.linspace(0, 1, 7)]
for turn in (1, -1):
    sheet(plants, rows, lambda p: SAIL[0] * (.98 if turn > 0 else .8), lambda c: V((0, 0, -turn)))
a, b = V((-21.6, HIGH + .2, 34.9)), V((-28.6, 3.62, 41.9))
for off in (-.62, 0, .62):
    d = (b - a).normalized()
    n = V((-d.z, 0, d.x)) * off
    tube(stones, a + n - V((0, .16, 0)), b + n - V((0, .16, 0)), .36, .3, SHIP[1 if off else 3].lerp(SALT, .15), n=9, bevel=.02)
for t in np.arange(.06, .98, .075):
    p = a.lerp(b, t)
    stone(stones, (p.x, ground_at(p.x, p.z) - .02, p.z), (2.3, .1, .24), degrees(math.atan2((b - a).x, (b - a).z)), rough=.02, chips=1, tint=random.choice(TIMBER), bevel=.015, ao=0)
# The bell hangs near the stern.
BELL = hull_at(2.8, 0)
for e in (-1, 1):
    p = BELL + SIDE * e * 1.15
    tube(stones, p - V((0, .2, 0)), p + V((0, 2.75, 0)), .15, .12, SHIP[2], n=8, bevel=.02)
    solid(p.x, p.y, p.z, .34, 2.6, .34)
tube(stones, BELL - SIDE * 1.4 + V((0, 2.7, 0)), BELL + SIDE * 1.4 + V((0, 2.7, 0)), .13, .13, SHIP[0], n=8, bevel=.02)
PLACES["bell"] = {"at": [round(k, 3) for k in (BELL.x, BELL.y + 2.55, BELL.z)], "yaw": round(degrees(math.atan2(AX.x, AX.z)), 2)}

bell = Module("SP_Bell", mats["painted"])
profile = [(.1, 0), (.26, -.1), (.36, -.3), (.42, -.62), (.5, -.95), (.66, -1.2), (.7, -1.3)]
for (r0, y0), (r1, y1), tint in zip(profile, profile[1:], (GOLD_LIT, GOLD, GOLD, GOLD * .9, TILE[1], GOLD_LIT)):
    sheet(bell, [[(cos(a) * r, y, sin(a) * r) for a in np.linspace(0, 2 * pi, 21)] for r, y in ((r0, y0), (r1, y1))], lambda p: tint, lambda c: V((c.x, .1, c.z)))
sheet(bell, [[(cos(a) * r, y, sin(a) * r) for a in np.linspace(0, 2 * pi, 21)] for r, y in ((.68, -1.3), (.63, -1.2), (.47, -.95), (.38, -.6))], lambda p: GOLD * .4, lambda c: V((-c.x, -.5, -c.z)))   # inside the skin: it must not show through
tube(bell, (0, -.2, 0), (0, -1.42, 0), .05, .07, IRON, n=7, bevel=0, ao=0); lump(bell, (0, -1.5, 0), .15, IRON, n=8, bevel=0, ao=0); tube(bell, (-.2, .02, 0), (.2, .02, 0), .09, .09, IRON, n=7, bevel=0)

# ---- the pump mill and its two valves ----------------------------------------------------------------------------------------------------------

MX, MZ = MILL
def mill(module, x, z, y, s=1., blue=ROOF):
    level = y
    while level < y + 9.6 * s:
        tall, t = .75 * s, (level - y) / (9.6 * s)
        r = (3.1 - 1. * t) * s
        a = random.uniform(0, .5)
        end = a + 2 * pi
        while a < end - .02:
            wide = min(random.uniform(1.1, 1.9) * s / r, end - a)
            m = a + wide / 2
            if sin(m) < .75:
                stone(module, (x + cos(m) * (r - .3 * s), level + tall / 2, z + sin(m) * (r - .3 * s)), (wide * r * .985, tall * .98, .66 * s), 90 - degrees(m), rough=.03 * s, chips=1, tint=stained(random.choice(MASON), level - y + tall / 2), bevel=.04 * s, ao=.1)
            a += wide
        level += tall
    for k in range(5):
        r0, r1 = (2.6 - .5 * k) * s, (2.6 - .5 * (k + 1)) * s
        y0 = level + k * .62 * s
        sheet(module, [[(x + cos(a) * r, h, z + sin(a) * r) for a in np.linspace(0, 2 * pi, 17)] for r, h in ((r0, y0), (max(r1, .05), y0 + .62 * s))], lambda p: blue[k % len(blue)], lambda c: V((c.x - x, 1, c.z - z)))
    box(module, (x, y + 1.2 * s, z - 3.05 * s), (1.2 * s, 2.3 * s, .3 * s), tint=lin("2f4c94"), bevel=.04)
    for h in (4.4, 6.6):
        box(module, (x + .3 * s, y + h * s, z - (2.72 - (h - 4.4) * .11) * s), (.7 * s, .95 * s, .3 * s), tint=lin("5a4a63"), bevel=.04)
    tube(module, (x, y + 8.6 * s, z - 1.2 * s), (x, y + 8.6 * s, z - 3.4 * s), .3 * s, .24 * s, TIMBER[1], n=8, bevel=.02)
    return V((x, y + 8.6 * s, z - 3.5 * s))
hub = mill(stones, MX, MZ, -.3)
solid(MX, 0, MZ, 5.4, 9, 5.4)
PLACES["sails"] = [round(k, 3) for k in hub]
sails = Module("SP_Sails", mats["leafy"])
def wings(module, at, s=1.):
    for k in range(4):
        a = k * pi / 2 + .3
        u, w = V((cos(a), sin(a), 0)), V((-sin(a), cos(a), 0))
        tube(module, at, at + u * 6.4 * s, .13 * s, .08 * s, TIMBER[1], n=6, bevel=0, ao=0)
        for q in np.arange(1.6, 6.3, .9):
            tube(module, at + u * q * s, at + (u * q + w * 1.5) * s, .045 * s, .045 * s, TIMBER[0], n=5, bevel=0, ao=0)
        for piece in range(3):
            if (k, piece) in ((1, 2), (3, 1)):
                continue                                                   # torn off
            q0, q1 = 1.6 + piece * 1.55, 1.6 + (piece + 1) * 1.55 - .08
            pts = [at + (u * q + w * e + V((0, 0, -.1 - .12 * e))) * s for q, e in ((q0, .06), (q1, .06), (q1, 1.45 - .3 * random.random()), (q0, 1.45))]
            module.add(pts * 2, [[3, 2, 1, 0], [4, 5, 6, 7]], [SAIL[piece % 2] * .98, SAIL[piece % 2] * .8])   # each side has its own points, or Blender keeps only one
    lump(module, at + V((0, 0, -.15 * s)), .34 * s, GOLD_LIT, n=9, bevel=0, ao=0)
wings(sails, V((0, 0, 0)))
for x, z in VALVES:
    # A paved ring on the low ground, and a pipe that goes to the mill.
    for r, n in ((2.5, 22), (1.95, 18)):
        for k in range(n):
            a = k * 2 * pi / n
            stone(stones, (x + cos(a) * r, .08, z + sin(a) * r), (2 * pi * r / n * .96, .2, .5), 90 - degrees(a), rough=.02, chips=1, tint=random.choice(PAVE), bevel=.025, ao=0)
    for k in range(30):
        a = k * 2 * pi / 30
        box(stones, (x + cos(a) * 1.62, .16, z + sin(a) * 1.62), (.22, .1, .16), 90 - degrees(a), random.choice(TILE), bevel=.012, ao=0)
    p, q = V((x, -.02, z)), V((MX, -.02, MZ - 2))
    d = (q - p).normalized()
    p += d * 2.7
    while (q - p).length > 1.2:
        tube(stones, p, p + d * 1.9, .2, .2, GOLD * .8, n=8, bevel=0, ao=.1)
        tube(stones, p + d * 1.86, p + d * 2.02, .27, .27, GOLD_LIT, n=8, bevel=0, ao=0)
        p += d * 2
PLACES["valves"] = [{"at": [x, .16, z]} for x, z in VALVES]
valve = Module("SP_Valve", mats["painted"])
tube(valve, (0, -.1, 0), (0, .05, 0), 1.42, 1.42, GOLD * .75, n=24, bevel=.02, ao=0)
for a in np.arange(0, 2 * pi, pi / 3):
    tube(valve, (cos(a) * .2, .07, sin(a) * .2), (cos(a) * 1.25, .07, sin(a) * 1.25), .07, .07, GOLD_LIT, n=6, bevel=0, ao=0)
ring = [V((cos(a) * 1.25, .07, sin(a) * 1.25)) for a in np.linspace(0, 2 * pi, 25)]
for p, q in zip(ring, ring[1:]):
    tube(valve, p, q, .08, .08, GOLD_LIT, n=6, bevel=0, ao=0)
lump(valve, (0, .06, 0), .3, TILE[1], squash=.4, n=10, bevel=0, ao=0)

# ---- the store: its counterweight and lever ------------------------------------------------------------------------------------------------------

SX, SZ, _ = land.STORE
for k, (w, x0) in enumerate(((3.2, -2.6), (2.6, 2.7))):
    # Two bays of the old store: a back wall and a bit of blue roof, behind which nobody goes.
    for c in range(6):
        s = -w / 2
        while s < w / 2 - .1:
            wide = min(random.uniform(.7, 1.3), w / 2 - s)
            if c < 5 - (k == 1 and s > 0) * 2:
                stone(stones, (SX + x0 + s + wide / 2, TOP + .3 + c * .56, SZ + 4.9 - abs(x0) * .3), (wide * .985, .55, .6), rough=.03, chips=1, tint=random.choice(MASON), bevel=.04)
            s += wide
    solid(SX + x0, TOP, SZ + 4.9 - abs(x0) * .3, w, 3, .6)
LEVER = V((SX - .2, TOP + .9, SZ + 3))
stone(stones, (LEVER.x, TOP + .4, LEVER.z), (1.3, .9, 1), rough=.03, chips=1, tint=MASON[0], bevel=.05)
for e in (-1, 1):
    box(stones, (LEVER.x + e * .34, TOP + 1, LEVER.z), (.16, .7, .6), tint=GOLD, bevel=.03)
for x in (-1.9, 1.9):
    tube(stones, (LEVER.x + x, TOP - .1, LEVER.z + 1.2), (LEVER.x + x, TOP + 5, LEVER.z + 1.2), .16, .13, random.choice(TIMBER), n=7, bevel=.02)
tube(stones, (LEVER.x - 2.2, TOP + 4.8, LEVER.z + 1.2), (LEVER.x + 2.2, TOP + 4.8, LEVER.z + 1.2), .16, .16, TIMBER[0], n=7, bevel=.02)
PLACES["lever"] = [round(k, 3) for k in LEVER]
lever = Module("SP_Lever", mats["painted"])
tube(lever, (0, 0, 0), (0, 1.5, 0), .09, .075, IRON, n=7, bevel=.01, ao=0)
lump(lever, (0, 1.6, 0), .2, lin("c8455a"), n=9, bevel=0, ao=0); tube(lever, (-.3, 0, 0), (.3, 0, 0), .15, .15, GOLD, n=8, bevel=.01, ao=0)

# ---- the gate -----------------------------------------------------------------------------------------------------------------------------------------

GX, GZ, HALF, SPRING = 6., 84.6, 2.7, 2.9
def opening(x, y):
    dx, dy = abs(x - GX), y - HIGH - SPRING
    return dx < HALF if dy < 0 else math.hypot(dx, dy) < HALF
y = -.4
while y < 9.4:
    tall, x = .66, -7.4 + random.uniform(-.5, 0)
    while x < 19.4:
        wide = random.uniform(.9, 1.8)
        m = x + wide / 2
        x += wide
        ragged = 9.2 - (abs(m - GX) > 5.6) * 2.4 - (abs(m - GX) > 9.5) * 1.6 + .8 * noise.noise(V((m * .5, 0, 3)))
        if y + tall / 2 > ragged or opening(m - wide * .42, y + tall / 2) or opening(m + wide * .42, y + tall / 2) or opening(m, y + tall / 2):
            continue
        stone(gatehouse, (m, y + tall / 2, GZ), (wide * .985, tall * .98, 1.6), rough=.035, chips=random.choice((0, 1, 1, 2)), tint=stained(random.choice(MASON), y + tall / 2), bevel=.045, ao=.14)
    y += tall
for i in range(13):
    t0, t1 = pi - pi * i / 13, pi - pi * (i + 1) / 13
    q = [(GX + cos(t) * s, HIGH + SPRING + sin(t) * s) for t in (t0, t1) for s in (HALF - .02, HALF + .62)]
    hull(gatehouse, [V((a, b, GZ + e)) for a, b in q for e in (-1.02, .7)], random.choice(TILE) if i % 2 else MASON[2], bevel=.035, ao=.05)
for e in (-1, 1):
    for k in range(5):
        stone(gatehouse, (GX + e * (HALF + .3), HIGH + .3 + k * .58, GZ - .1), (.66, .57, 1.9), rough=.02, chips=1, tint=MASON[2] if k % 2 else random.choice(TILE), bevel=.035, ao=.05)
    solid(GX + e * (HALF + 5.1), -.5, GZ, 10, 9, 1.8)
    column(GX + e * 4.7, HIGH, GZ - 1.6, 5.6, .5, gatehouse)
box(gatehouse, (GX, HIGH + 6.75, GZ - 1.2), (12, .5, 1.4), tint=MASON[2], bevel=.05)
for k, (dx, dy) in enumerate(((-2.7, 6.1), (0, 6.9), (2.7, 6.1))):
    # Three round sockets over the arch, one for each seal.
    at = V((GX + dx * 1.16, HIGH + dy + 1.1, GZ - .95))
    tube(gatehouse, at, at + V((0, 0, -.3)), 1.05, 1.0, GOLD, n=20, bevel=.03, ao=0)
    tube(gatehouse, at + V((0, 0, -.28)), at + V((0, 0, -.34)), .8, .8, lin("39406e"), n=20, bevel=0, ao=0)
    PLACES["seals"].append({"at": [round(c, 3) for c in at + V((0, 0, -.38))]})
gate = Module("SP_Gate", mats["painted"])
for k in range(9):
    x = GX - HALF + .3 + k * (2 * HALF - .6) / 8
    top = HIGH + SPRING + math.sqrt(max(0, HALF ** 2 - (x - GX) ** 2))
    box(gate, (x, (HIGH + top) / 2 - .1, GZ + .1), (.62, top - HIGH + .1, .34), tint=random.choice(ROOF), bevel=.03, ao=.1)
for y in (HIGH + .5, HIGH + 2, HIGH + 3.4):
    box(gate, (GX, y, GZ - .12), (2 * HALF - .1, .26, .2), tint=GOLD, bevel=.03, ao=0)
ring = [V((GX + cos(a) * 1.05, HIGH + 2.7 + sin(a) * 1.05, GZ - .22)) for a in np.linspace(0, 2 * pi, 25)]
for p, q in zip(ring, ring[1:]):
    tube(gate, p, q, .1, .1, GOLD_LIT, n=6, bevel=0, ao=0)
for e in (-1, 1):
    tube(gate, (GX, HIGH + 2.1, GZ - .24), (GX + e * .5, HIGH + 3.25, GZ - .24), .08, .08, GOLD_LIT, n=6, bevel=0, ao=0)
seal = Module("SP_Seal", mats["glow"])
sheet(seal, [[(cos(a) * r, sin(a) * r, -.02 - z_) for a in np.linspace(0, 2 * pi, 25)] for r, z_ in ((.02, .1), (.4, .07), (.72, 0))], lambda p: VIOLET_LIT.lerp(VIOLET, clamp(p.length / .7)), lambda c: V((0, 0, -1)))
for e in (-1, 1):
    lamp_at = V((GX + e * 3.6, HIGH + 3.6, GZ - 1.35))
    lump(gateglow, lamp_at, .24, LAMP, squash=1.2, n=9, bevel=0, ao=0, jitter=0)
    tube(gatehouse, lamp_at + V((0, .3, 0)), lamp_at + V((0, .5, .5)), .05, .05, GOLD, n=5, bevel=0, ao=0)
arches(gatehouse, (-8, GZ), (-24, GZ + 4), 7, -.8, 2, deep=1.9)
arches(gatehouse, (20, GZ), (44, GZ + 5), 7, -.8, 3, deep=1.9)

# ---- ruins that stand in the deep water round the field, and in it ------------------------------------------------------------------------------------

for a, b, top, bays in (((-54, 24), (-55, 34), 10, 1), ((-56, 52), (-53, 74), 12, 2), ((-20, 98), (-34, 104), 9, 1), ((30, 104), (44, 112), 11, 1), ((24, 126), (40, 131), 9, 2), ((-46, 100), (-52, 118), 13, 2)):
    arches(stones, a, b, top, -.8, bays, deep=2.4)
for x, z, tall in ((-8.6, 30.4, 1.4), (-24.6, 24, 2.4), (11, 38, 1.6), (-16.4, 42.4, 1.2), (-26.6, 66, 1.6), (9.6, 53.4, 2.2), (17.6, 62.4, 2.6), (-43.6, 40, 3), (-43, 64, 3.4), (-34.4, 81.6, 2.8), (-9.4, 72.2, 1.5), (18.4, 40, 1.4)):
    column(x, ground_at(x, z) - .1, z, tall, .4, broken_=True)
for x, z, yaw in ((-15.8, 32.4, 40), (-34, 63.4, 110), (12.2, 50, 75), (-4.6, 61.6, 20), (-27, 74.6, 60), (-41, 48.6, 150)):
    # Fallen columns: half in the salt, low enough to jump.
    d = V((sin(radians(yaw)), 0, cos(radians(yaw))))
    p = V((x, ground_at(x, z) + .22, z))
    for k in range(3):
        q = p + d * (k * 1.18 + random.uniform(0, .1))
        tube(stones, q, q + d * 1.08, .42, .41, stained(random.choice(MASON), .4), n=12, bevel=.03, ao=.15)
    solid(x + d.x * 1.7, 0, z + d.z * 1.7, .8, .72, 3.5, yaw)

# ---- what grows here -------------------------------------------------------------------------------------------------------------------------------------

def blossom(x, y, z, r, n=5, module=None, tints=LILAC):
    """Lilac blossom: a few soft clouds."""
    for _ in range(n):
        d = V([random.gauss(0, 1) for _ in range(3)]).normalized() * r * .55
        lump(module or plants, (x + d.x, y + d.y * .6, z + d.z), r * random.uniform(.4, .7), random.choice(tints), squash=.75, n=11, bevel=0, ao=.4, jitter=.09)
    for _ in range(n * 3):
        d = V([random.gauss(0, 1) for _ in range(3)]).normalized() * r * random.uniform(.85, 1.1)
        flower(module or plants, (x + d.x, y + abs(d.y) * .6, z + d.z), .13, up=d, tint=random.choice(tints).lerp(WHITE, .25))

def vine(points, module=None, r=.09):
    """The network's gold runners."""
    line = curve([(p[0], p[2], p[1], 0) for p in points], .35)
    for p, q in zip(line[:-1], line[1:]):
        tube(module or stones, (p[0], p[2], p[1]), (q[0], q[2], q[1]), r, r, GOLD_LIT if random.random() < .2 else VINE, n=5, bevel=0, ao=0)

for x, y, z, r in ((-7.4, 6.4, 1.4, 1.1), (-6.2, 6.2, -2.4, .8), (12, 1.5, 21.6, .8), (-5.8, 1.6, 51, .8), (6.2, 1.5, 51.4, .9), (1, 1.4, 82, .7), (11.4, 1.4, 82, .8), (43, 5.4, 69.4, 1), (30.4, 5.3, 70, .7), (-40.4, 1.5, 38.4, .9), (-23.4, 1.5, 49, .8),
                   (-31.4, 1.5, 126.6, 1), (-22.4, 1.4, 126.4, .8), (30.6, 5.3, 25.2, .7), (3.2, 1.4, 86, .6), (9.4, 1.4, 88, .6)):
    blossom(x, y, z, r)
for x, y, z, r in ((-54, 10.4, 26, 1.8), (-55, 12.4, 58, 2.2), (-53, 12.3, 72, 2), (-22, 9.3, 99, 1.6), (-30, 9.3, 102, 1.3), (33, 11.4, 105, 1.8), (43, 11.4, 111, 1.8), (28, 9.4, 128, 1.4), (-47, 13.4, 102, 2.2), (-51, 13.4, 115, 2), (-14, 7.4, 86, 1.6), (-22, 7.4, 88, 1.5), (26, 7.4, 86, 1.7), (40, 7.4, 89, 1.6)):
    blossom(x, y, z, r, 7, plants)
for path in ([(-53, 12, 73), (-54.4, 9, 71.4), (-53, 6, 70), (-54.6, 3, 68), (-53, -.5, 66)], [(-20.4, 9, 98), (-21.6, 6, 97), (-20, 3, 96), (-21, -.5, 95)], [(44, 11, 111), (43, 8, 109), (44.6, 4, 108), (43, -.5, 106)],
             [(2.2, 6, 50.4), (1.4, 4, 51.8), (.4, 5.4, 52.4), (-1.6, 6.8, 52.4), (-3, 4, 51.4), (-3.4, 1.4, 50.6)]):
    vine(path, r=.13)
for x, z, r in ((-24.4, 34.4, .7), (-14.8, 56.4, .6), (18, 53.4, .7), (-28, 60.4, .6), (12.4, 72.4, .6), (-38.4, 60, .8), (-2.6, 64.6, .5), (20.4, 106, 1.), (-9.4, 104, .9), (12, 119.4, .8)):
    # Where the tide keeps coming from: violet growths in the salt.
    crystals(x, max(ground_at(x, z), 0), z, r, 9, glows, [VIOLET, VIOLET_LIT, VIOLET.lerp(VIOLET_LIT, .5)])

def banner(x, y, z, tall=4.4, wide=1.):
    tube(stones, (x, y - .2, z), (x, y + tall + .4, z), .07, .055, TIMBER[0], n=6, bevel=0)
    lump(stones, (x, y + tall + .5, z), .13, GOLD_LIT, n=8, bevel=0, ao=0)
    phase = random.uniform(0, 6)
    rows = [[V((x + .08 + u * wide * 1.7, y + tall - v * .95 + .12 * sin(phase + u * 4), z + .16 * u * sin(phase + u * 5))) for u in np.linspace(0, 1, 9)] for v in np.linspace(0, 1, 6)]
    dye = lambda p: SAIL[1] if int((y + tall - p.y) / .2 + .1) % 2 else SAIL[0]
    for turn in (1, -1):
        sheet(plants, rows, lambda p: dye(p) * (1 if turn > 0 else .8), lambda c: V((0, 0, -turn)))
for x, z in ((-4.8, 3), (10.4, 14.6), (-5.6, 50.2), (0.8, 78.4), (11.2, 77.4), (30.6, 26), (42.4, 65.4), (-30.4, 120.6), (-22.6, 126.8)):
    banner(x, ground_at(x, z), z)

glass = Module("SP_Float", mats["painted"])
lump(glass, (0, 0, 0), .34, lin("4fb8b0"), squash=1, n=22, bevel=0, ao=.2, jitter=.03)
for a in (0, pi / 3, 2 * pi / 3):
    ring = [V((cos(t) * cos(a) * .355, sin(t) * .355, cos(t) * sin(a) * .355)) for t in np.linspace(0, 2 * pi, 17)]
    for p, q in zip(ring, ring[1:]):
        tube(glass, p, q, .025, .025, ROPE, n=4, bevel=0, ao=0)
lump(glass, (0, .37, 0), .08, ROPE, n=7, bevel=0, ao=0)

# ---- what flowers: bougainvillea in pots and over the walls, lilac on the old aqueducts (sheets 05 and 07) -------------------------------------------------

before = random.getstate()
random.seed(29)
BOUGAIN = [lin(h) for h in ("e8408c", "d92f7e", "f25a9d", "c9276f")]
CLAY = [lin(h) for h in ("c4663f", "b4572f", "d07a4e")]

def growth(p, up, lit, bloom, tints, petal):
    """One flower or one leaf, large enough for the shared camera."""
    if bloom:
        flower(plants, p, random.uniform(*petal), up, random.choice(tints) * lit, cup=.35, both=True)
    else:
        u = up.cross(V((0, 0, 1))).normalized()
        leaf(plants, p, u, up.cross(u), random.uniform(.16, .28), .6, random.choice(IVY) * lit)

def bush(at, size, leaves=36, blooms=64, tints=BOUGAIN, petal=(.15, .24)):
    """A mound of leaves, most of its flowers on the side the camera sees."""
    at, size = V(at), V(size)
    ball = lambda: V([random.gauss(0, 1) for _ in range(3)]).normalized()
    grow = lambda d, k: at + V((d.x * size.x, d.y * size.y, d.z * size.z)) * k
    hull(plants, [grow(ball(), .82) for _ in range(20)], IVY[2] * .6 if tints is BOUGAIN else tints[2] * .7, bevel=0, ao=.25)
    for k in range(leaves + blooms):
        d = ball()
        d = V((d.x, abs(d.y) if random.random() < .75 else d.y, -abs(d.z) if random.random() < .7 else d.z))
        growth(grow(d, random.uniform(.9, 1.14)), (d + V((random.uniform(-.4, .4), .4, random.uniform(-.5, .1)))).normalized(), .76 + .34 * max(0, d.y) + random.uniform(-.06, .1), k >= leaves, tints, petal)

def trail(a, b, drop, out, count, tints=BOUGAIN, share=.66, spread=.3, petal=(.14, .22)):
    """Grown along a-b, hanging down the wall that faces out."""
    a, b, out = V(a), V(b), V(out).normalized()
    for _ in range(count):
        t, fall = random.random(), abs(random.gauss(0, .5))
        p = a.lerp(b, t) + V((0, random.uniform(0, .25) - fall * drop * (.5 + .6 * abs(sin(t * 6 + a.x))), 0)) + out * random.uniform(.05, spread)
        growth(p, (out + V((random.uniform(-.6, .6), random.uniform(.2, 1.1), random.uniform(-.6, .3)))).normalized(), random.uniform(.8, 1.12) - fall * .1, random.random() < share, tints, petal)

for x, z, y, k in ((-5.6, -3.2, WALL, 1.15), (5.9, -3.9, WALL, 1.05), (3.2, 17.9, HIGH, .95), (9.4, 21.1, HIGH, .85), (-5., 46.6, HIGH, 1.), (5.2, 46.4, HIGH, .95), (2.3, 79.3, HIGH, 1.), (9.8, 79., HIGH, 1.), (3.5, 89.7, HIGH, .85), (8.7, 89.5, HIGH, .85),
                   (41.6, 69.6, TOP, 1.1), (32.9, 70.6, TOP, .9), (42., 64.6, TOP, .9), (25.3, 29., TOP, .85), (30.1, 25.4, TOP, .8), (-24., 126.2, HIGH, .9), (-30.6, 120., HIGH, .85)):
    # A clay pot, unless the ground is not what it should be here.
    if any(abs(ground_at(x + dx, z + dz) - y) > .35 for dx, dz in ((0, 0), (.5 * k, 0), (-.5 * k, 0), (0, .5 * k), (0, -.5 * k))):
        print("[pans] no pot at", x, z, round(float(ground_at(x, z)), 2))
        continue
    clay = random.choice(CLAY)
    tube(stones, (x, y - .03, z), (x, y + .5 * k, z), .27 * k, .44 * k, clay, n=12, bevel=.02, ao=.2)
    tube(stones, (x, y + .5 * k, z), (x, y + .68 * k, z), .5 * k, .48 * k, clay * 1.12, n=12, bevel=.02, ao=0)
    bush((x, y + 1.08 * k, z), (.72 * k, .55 * k, .68 * k))
    solid(x, y, z, .85 * k, 1.3 * k, .85 * k)

for x, z, r, y, turns in ((*land.CRANE_TOP, TOP, (205, 250, 300)), (*land.STORE, TOP, (208, 236, 292, 324)), (*land.RACKS[0], TOP, (235,)), (*land.RACKS[1], TOP, (290,))):
    for a in turns:
        # Over the towers' edges, on the sides one sees.
        p, q = ((x + cos(radians(a + e)) * (r + .05), y + .05, z + sin(radians(a + e)) * (r + .05)) for e in (-52 / r, 52 / r))
        trail(p, q, 2.6, (cos(radians(a)), 0, sin(radians(a))), 170)
for a, b in SPANS:
    u = V((b[0] - a[0], 0, b[1] - a[1])).normalized()
    side = V((u.z, 0, -u.x)) if -u.x < 0 else V((-u.z, 0, u.x))
    p, q = (V((a[0], TOP, a[1])).lerp(V((b[0], TOP, b[1])), t) + side * (SPAN + .05) for t in (.12, .62))
    trail(p, q, 2.4, side, 190)
for x, z in [(cos(radians(a)) * 5.7, 47 + sin(radians(a)) * 5.7) for a in (58, 90, 122)]:
    bush((x, HIGH + 5.35, z), (1., .6, .8), 40, 70)
    trail((x - .8, HIGH + 5.2, z - .55), (x + .8, HIGH + 5.2, z - .55), 2.6, (0, 0, -1), 110)
for x, y, z, r in ((-7.6, WALL + .5, -.6, 1.3), (7.8, WALL + .4, -1.6, 1.2)):
    bush((x, y, z), (r, r * .75, r * .9), 60, 110)
for x, y, z, r in ((-54, 10.6, 26, 2.6), (-55, 12.6, 58, 3.), (-53, 12.5, 72, 2.8), (-22, 9.5, 99, 2.2), (-30, 9.4, 102, 1.9), (33, 11.6, 105, 2.4), (43, 11.6, 111, 2.5), (-47, 13.6, 102, 3.), (-51, 13.6, 115, 2.8), (-14, 7.5, 86, 1.9), (26, 7.5, 86, 2.)):
    # Lilac crowns, and what hangs from them.
    bush((x, y + r * .3, z), (r, r * .62, r * .8), 14, 120, LILAC, (.26, .42))
    trail((x - r * .9, y, z - r * .55), (x + r * .9, y, z - r * .55), r * 1.5, (0, 0, -1), 80, LILAC, .92, .5, (.22, .36))
random.setstate(before)

# ---- the mirror ----------------------------------------------------------------------------------------------------------------------------------------------

SHALLOW, ROSE, DEEP_, OPEN = lin("7f90cc"), lin("b48fc6"), lin("3d55a4"), lin("8b9cd8")
def lay_water():
    xs, zs = spread((-420, -120, 30), (-120, -64, 7), (-64, 68, 1), (68, 140, 9), (140, 440, 30)), spread((-10, 136, 1), (136, 200, 8), (200, 700, 30))
    x, z = np.meshgrid(xs, zs)
    n, points = len(xs), []
    kind = land.pan_kind(*land.grid(x, z)[1:])
    deep = np.maximum(land.in_polygon(x, z, land.DEEP), -land.region(x, z))
    pool = land.in_pool(x, z)
    points = [V((a, WATER, b)) for a, b in zip(x.ravel(), z.ravel())]
    def tint(j):
        k, i = divmod(j, n)
        px, pz = x[k, i], z[k, i]
        if not (-64 < px < 69 and pz < 136):
            return OPEN.lerp(SHALLOW, .5 + .5 * noise.noise(V((px * .02, 0, pz * .02))))
        c = {0: SHALLOW, 1: SHALLOW, 2: ROSE}[int(kind[k, i])]
        c = c.lerp(DEEP_, float(smooth(-.5, 2.5, deep[k, i])) * float(1 - .75 * smooth(5, 9, deep[k, i]) * (land.region(np.array([px]), np.array([pz]))[0] < 0)))
        return c.lerp(OPEN, float(smooth(-.5, 1.5, pool[k, i])))
    shade = [tint(j) for j in range(len(points))]
    faces = [[k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1] for k in range(len(zs) - 1) for i in range(n - 1)]
    water.add(points, faces, [[shade[j] for j in f] for f in faces])
lay_water()

# ---- the country beyond ----------------------------------------------------------------------------------------------------------------------------------------

AIR = lin("c3bdea")
def aired(c, x, z):
    return c.lerp(AIR, 1 - math.exp(-max(0, math.hypot(x, z - 40) - 70) / 260))
class Distant:
    """Paints the air on whatever is built through it."""
    def add(self, points, faces, colors, uvs=None):
        out = []
        for f, c in zip(faces, colors):
            row = c if isinstance(c, list) else [c] * len(f)
            out.append([aired(k, points[i][0], points[i][2]) for k, i in zip(row, f)])
        far.add(points, faces, out)
distant = Distant()

def hanging(x, y, z, bays, s, yaw=0.):
    """A length of aqueduct that never came down."""
    d = V((cos(radians(yaw)), 0, sin(radians(yaw)))) * bays * 3.4 * s
    arches(distant, (x, z), (x + d.x, z + d.z), y, y - 8 * s, bays, deep=1.9 * s, broken_=True, thick=1.1 * s)
    for k in range(bays * 2):
        t = random.random()
        lump(distant, (x + d.x * t, y + .3 * s, z + d.z * t - .6 * s), random.uniform(.7, 1.5) * s, random.choice(LILAC), squash=.55, n=9, bevel=0, ao=.3)
for x, y, z, bays, s, yaw in ((-46, 40, 150, 3, 2.2, 8), (-16, 56, 190, 2, 2.6, -6), (-84, 62, 210, 3, 3, 14), (22, 44, 170, 2, 1.8, -12), (-30, 88, 260, 4, 3.6, 4), (44, 74, 240, 2, 3, 10), (-120, 36, 160, 2, 2.6, 24), (6, 30, 150, 1, 2, 0)):
    hanging(x, y, z, bays, s, yaw)
arches(distant, (-150, 150), (-40, 190), 26, 0, 9, deep=5, thick=2)
arches(distant, (40, 178), (120, 150), 22, 0, 7, deep=5, thick=2)

def house(x, y, z, w, d, h, roofed=True):
    box(distant, (x, y + h / 2, z), (w, h, d), tint=random.choice(MASON), bevel=0, ao=.12)
    if roofed:
        hull(distant, [(x + a * w * .56, y + h, z + b * d * .56) for a in (-1, 1) for b in (-1, 1)] + [(x + a * w * .3, y + h + w * .34, z) for a in (-1, 1)], random.choice(ROOF), bevel=0, ao=.1)
    for k in range(int(w / 2.4)):
        box(distant, (x - w * .36 + k * 2.4, y + h * .6, z - d / 2 - .05), (.7, 1.2, .2), tint=lin("6a5a86"), bevel=0, ao=0)
def dome(x, y, z, r):
    house(x, y, z, r * 2, r * 2, r * 2.2, False)
    sheet(distant, [[(x + cos(a) * cos(e) * r, y + r * 2.2 + sin(e) * r * 1.15, z + sin(a) * cos(e) * r) for a in np.linspace(0, 2 * pi, 13)] for e in np.linspace(0, pi / 2 - .01, 6)], lambda p: ROOF[int(p.y) % 4], lambda c: c - V((x, y + r * 2, z)))
def headland(x0, x1, z0, z1, top, seed):
    """White cliffs with a town on them."""
    xs, zs = np.linspace(x0, x1, 40), np.linspace(z0, z1, 22)
    x, z = np.meshgrid(xs, zs)
    d = np.minimum(np.minimum(x - x0, x1 - x), np.minimum(z - z0, z1 - z)) + 9 * rough(x, z, 22, seed) - 5
    y = -2 + (top + 2) * smooth(0, 13, d) + 9 * rough(x, z, 30, seed + 3) * smooth(5, 26, d) + top * .5 * smooth(18, 50, d)
    q = y / 6
    y = y + (np.floor(q) + smooth(.3, .9, q - np.floor(q)) - q) * 6 * .8
    points, n, faces, colors = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())], len(xs), [], []
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            for t in ([k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1], [k * n + i, (k + 1) * n + i + 1, k * n + i + 1]):
                a, b, c = (points[j] for j in t)
                normal = (b - a).cross(c - a).normalized()
                m = (a + b + c) / 3
                green = clamp((normal.y - .75) * 5 + noise.noise(m * .05))
                faces.append(t)
                colors.append(aired(CLIFF[int(m.y / 5 + 2 * noise.noise(m * .03)) % 4].lerp(lin("a9a870") if noise.noise(m * .04) > -.1 else LILAC[2], green * .8) * (.72 + .34 * max(0, normal.dot(SUN))), m.x, m.z))
    far.add(points, faces, colors)
    placed = 0
    while placed < (x1 - x0) * (z1 - z0) / 260:
        a, b = random.uniform(.12, .88), random.uniform(.12, .75)
        i, k = int(a * 39), int(b * 21)
        if y[k, i] < top * .7:
            placed += .2
            continue
        s = random.uniform(.8, 1.4)
        w = random.uniform(5, 9) * s
        if random.random() < .14:
            dome(xs[i], y[k, i] - 1, zs[k], 3 * s)
        else:
            house(xs[i], y[k, i] - 1.5, zs[k], w, random.uniform(5, 7) * s, random.uniform(5, 10) * s)
        if random.random() < .3:
            lump(distant, (xs[i] + w * .7, y[k, i] + 1, zs[k] - 3), 3 * s, random.choice(LILAC), squash=.7, n=9, bevel=0, ao=.3)
        placed += 1
headland(70, 210, 100, 190, 20, 31)
headland(66, 170, 20, 104, 13, 37)
headland(120, 330, 230, 330, 34, 41)
headland(-330, -190, 240, 330, 30, 43)
hub_ = mill(distant, 88, 128, 27, 1.5)
wings(distant, hub_, 1.5)

# ---- the sky, and the wave that stopped ------------------------------------------------------------------------------------------------------------------------------

HORIZON, MIDDLE, ZENITH = lin("e6d8f4"), lin("a9a8ea"), lin("6f86dc")
def heaven(p):
    e = clamp((p.y + 6) / 420)
    c = HORIZON.lerp(MIDDLE, clamp(e * 3)).lerp(ZENITH, clamp((e - .24) * 1.6))
    return c.lerp(lin("f3c9e2"), clamp(.5 - abs(e - .06) * 7) * .6)
dome_ = [[(sin(a) * cos(e) * 700, sin(e) * 700 - 12, 40 + cos(a) * cos(e) * 700) for a in np.linspace(-pi, pi, 61)] for e in np.radians([-4, 0, 2, 4, 7, 11, 16, 22, 30, 42, 58, 75, 89.9])]
sheet(sky, dome_, heaven, lambda c: V((0, 60, 40)) - c)

def breaker():
    """A sea that rose out of the west and never fell: a curl of blue and white across the sky."""
    rows, tints = [], []
    for u in np.linspace(0, 1, 46):
        x, z = 70 + 330 * u, 430 - 60 * u
        tall, row = 210 * (.35 + .65 * sin(pi * min(1, u * 1.15 + .12)) ** .7), []
        for v in np.linspace(0, 1, 30):
            # Up the back, over the top and round into the curl.
            a = -1.1 + v * 4.9
            r = tall * .42 * (1 - .52 * max(0, v - .45) / .55)
            row.append(V((x - 60 * v + r * sin(a) * -1.25 + 9 * noise.noise(V((u * 5, v * 6, 1))), tall * .5 + r * -cos(a) * 1.1 + 8 * noise.noise(V((u * 7, v * 5, 9))), z - 34 * sin(v * pi))))
        rows.append(row)
    def paint(k, i):
        v, u = i / 29, k / 45
        streak = noise.noise(V((v * 26, u * 5, 3))) + .5 * noise.noise(V((v * 60, u * 9, 7)))
        c = lin("7fa0e2").lerp(lin("b9c6f4"), clamp(.5 + streak * .8))
        return c.lerp(lin("fbf7ff"), clamp((v - .8) * 5 + streak * 1.3 - .2))
    n, points, faces, colors = 30, [p for r in rows for p in r], [], []
    for k in range(45):
        for i in range(29):
            f = [k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1]
            c = [paint(j // n, j % n) for j in f]
            faces.append(f)
            colors.append(c)
    sky.add(points, faces, colors)
    sky.add(points, [f[::-1] for f in faces], [c[::-1] for c in colors])   # its other side, with points of its own, or Blender keeps only one of the two
breaker()

bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1)
small = bpy.context.object
SMALL = [V((v.co.x, v.co.z, v.co.y)) for v in small.data.vertices], [list(f.vertices)[::-1] for f in small.data.polygons]
bpy.data.objects.remove(small)
def cloud(x, y, z, r, puffs):
    for _ in range(puffs):
        a, s = random.uniform(0, 2 * pi), random.uniform(0, 1) ** .7
        c = V((x + cos(a) * r * s * 2, y + r * .16 * (1 - s), z + sin(a) * r * s * .6))
        q = r * random.uniform(.3, .66) * (1.2 - .55 * s)
        points = [c + V((v.x, v.y * .52, v.z)) * q * (1 + .34 * noise.noise(v * 1.5 + c)) for v in SMALL[0]]
        shade = [lin("cbbcf0").lerp(lin("fff6fb"), clamp((p.y - c.y + q * .25) / (q * .8))) for p in points]
        clouds.add(points, SMALL[1], [[shade[i] for i in f] for f in SMALL[1]])
for x, y, z, r in ((-150, 66, 420, 26), (-40, 48, 460, 24), (-230, 100, 460, 30), (40, 120, 520, 28), (-90, 150, 540, 30), (200, 60, 480, 24), (-10, 22, 400, 18), (-300, 50, 420, 26), (110, 36, 420, 18)):
    cloud(x, y, z, r, 9)

# ---- out ------------------------------------------------------------------------------------------------------------------------------------------------------------------

modules = [ground, salt, stones, plants, lights, glows, water, far, sky, clouds, rail, gatehouse, gateglow, gate, seal, basket, sails, bell, valve, lever, glass]
print("[pans]", {m.name: m.tris() for m in modules}, "total", sum(m.tris() for m in modules))
objects = export(ROOT / "FBX", modules)
(ROOT / "FBX" / "places.json").write_text(json.dumps(PLACES, indent=1), encoding="utf-8")
objects["SP_Rail"].hide_render = objects["SP_Rail"].hide_viewport = True
def stand(name, at, yaw=0., pitch=0.):
    objects[name].location, objects[name].rotation_euler = (-at[0], -at[2], at[1]), (0, radians(pitch), -radians(yaw))
stand("SP_Seal", PLACES["seals"][0]["at"]); stand("SP_Sails", hub); stand("SP_Bell", PLACES["bell"]["at"]); stand("SP_Valve", PLACES["valves"][0]["at"]); stand("SP_Lever", LEVER, 0, 30)
stand("SP_Basket", (ROPE_OUT[0][0] + .9, TOP, ROPE_OUT[0][1] + 5)); stand("SP_Float", (-20, 2, 28.6))
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "SaltPansLand.blend"), compress=True)

if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    preview(out, list(mats.values())[:-1], material("none", "4a9aa4"), [])
    for n in ("sky", "light", "glow", "water"):
        nt = mats[n].node_tree
        emit = nt.nodes.new("ShaderNodeEmission")
        nt.links.new(next(k for k in nt.nodes if k.type == "VERTEX_COLOR").outputs[0], emit.inputs[0])
        nt.links.new(emit.outputs[0], next(k for k in nt.nodes if k.type == "OUTPUT_MATERIAL").inputs[0])
    bpy.data.lights["Sun"].energy = 2.6
    scene, cam = bpy.context.scene, bpy.context.scene.camera
    cam.data.clip_end = 2000
    scene.render.resolution_x, scene.render.resolution_y = 960, 540
    for name, x, y, z, pitch, back in (("01-first-view", 0, 8.4, 1, 6, 17), ("02-landing", 3, 6, 3, 50, 18), ("03-apron", 4, 1.3, 20, 50, 19), ("04-break", -2, 0, 34, 50, 18), ("05-hub", 0, 1.3, 47, 50, 19), ("06-west", -20, 0, 48, 50, 19), ("07-wreck", -31, 2.4, 41, 50, 20),
                                       ("08-valves", -25, 0, 71, 50, 22), ("09-crane", 26, 5, 27, 50, 19), ("10-rope", 31, 5, 44, 50, 20), ("11-store", 36, 5, 66, 50, 19), ("12-aqueduct", 21, 5, 75, 50, 18), ("13-gate", 6, 1.3, 78, 36, 19), ("14-pool", 6, 0, 106, 50, 25),
                                       ("15-quay", -22, 1.3, 121, 50, 19), ("16-hub-view", 0, 4, 47, 12, 22), ("17-pool-view", 6, 3, 96, 8, 22)):
        a = radians(pitch)
        for n in ("SP_GateHouse", "SP_GateGlow", "SP_Gate"):
            objects[n].hide_render = z > 84
        cam.location = V((-x, -z, y)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(out / f"{name}.png")
        bpy.ops.render.render(write_still=True)
