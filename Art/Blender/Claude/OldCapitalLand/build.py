"""Claude's Old Capital: a broken city round a lake that shows it whole, great roots, and the crown's isle that comes down out of the sky
(docs/DECISIONS.md D51, docs/design/levels/old-capital.md).

Modelled toward docs/splashart/20-old-capital.png and docs/gameplay/menus/27-capital.png and 12-anchor.png.
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py
The shape of the ground is in land.py, roots and houses in parts.py; views.py takes the pictures and looks for what hides the players.

It is where the crown broke, and it never stopped breaking (the owner's note N218: "the worst form or most damaged and broken form of the
lost valley"). Cracks run through every floor, wider towards the hall; stones are gone, sunk or tipped; most houses are half down; what
flew off that night still hangs in the air; nothing grows but the young tree at the choice. All of it is laid over the older build with
chances of its own (own(), Worn): the night in the lake and places.json come out as before, and so do the floors people walk on
(OC_Land, OC_Boards, OC_IsleFloor, OC_PanFloor, OC_Rail).

Coordinates are Unity's own (x east, y up, z north, metres). Every module stands at the origin, except the pieces that move: those have an
origin of their own, and places.json says where they go ("pieces", and "placed" as a flat list). The lake shows everything through a reflecting camera, with two
exceptions: OC_Night* is seen only in the lake, OC_City* never there ("mirror").
  OC_Land, OC_Cliff, OC_Stone, OC_Plants, OC_Root, OC_Terrace   in tiles of 24 m near the ways, 72 m farther off
  OC_City         everything broken that stood whole that night: houses, bridges of the town, stumps of columns
  OC_Night        the same whole, and OC_NightGlow its lit windows. Upright, in its true place, nothing below 0
  OC_Water        the lake, one sheet at 0, left out where land stands; OC_WaterIsle the part under the isle, until it is down;
                  OC_Glass the part one walks on; OC_Kerb the stones at its edge
  OC_Gold         gold in the floors; OC_GoldA, B, C the lines that run to the three jobs. What glows has uv.x 1, uv.y runs along in metres
  OC_Far, OC_Sky, OC_Cloud, OC_Glow (flames), OC_Falls (red foam, green speed, uvs in metres)
  OC_Rail         never shown: where nobody gets further          OC_Boards, OC_IsleFloor, OC_PanFloor   never shown: bridges and water, isle, pan as floors
"""
import hashlib
import json
import sys
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
from parts import *
import highland
from land import *

random.seed(120)
mats = {n: material("OC_" + n, "ffffff") for n in ("painted", "soft", "leafy", "cloth", "far", "sky", "cloud", "glow", "gold", "night", "shard", "water", "unseen")}
ground, cliffs, stones, terrace, town = (kind("OC_" + n, mats["painted"]) for n, kind in (("Land", Module), ("Cliff", Module), ("Stone", Worn), ("Terrace", Module), ("City", Module)))
kerbs = Module("OC_Kerb", mats["painted"])
roots, plants, far = Soft("OC_Root", mats["soft"]), Worn("OC_Plants", mats["leafy"]), Module("OC_Far", mats["far"])
night, windows = Module("OC_Night", mats["night"]), Module("OC_NightGlow", mats["glow"])
gold_, gold_a, gold_b, gold_c = (Worn("OC_Gold" + n, mats["gold"]) for n in ("", "A", "B", "C"))
sky, clouds, glows = Soft("OC_Sky", mats["sky"]), Soft("OC_Cloud", mats["cloud"]), Module("OC_Glow", mats["glow"])
lake, lake_isle, glass, falls = (Module("OC_" + n, mats["water"]) for n in ("Water", "WaterIsle", "Glass", "Falls"))
rail, boards, isle_floor = (Module("OC_" + n, mats["unseen"]) for n in ("Rail", "Boards", "IsleFloor"))
pieces = {}
def piece(name, stuff="painted", kind=Module):
    pieces[name] = kind("OC_" + name, mats[stuff])
    return pieces[name]
class Shift:
    """Writes into a piece whose origin lies elsewhere."""
    def __init__(self, module, origin):
        self.module, self.by = module, V(origin)
    def add(self, points, faces, colors, uvs=None):
        self.module.add([V(p) - self.by for p in points], faces, colors, uvs)
three = lambda *p: [round(float(k), 3) for k in p]
PLACES = {"pieces": {}, "solids": []}
def block(x, y, z, w, h, d, yaw=0.):
    """Something nobody walks through: a box that stands on y."""
    PLACES["solids"].append({"at": three(x, y + h / 2, z), "size": three(w, h, d), "yaw": round(float(yaw), 2)})
def put_at(name, x, y, z, yaw=0., **more):
    PLACES["pieces"].setdefault("OC_" + name, []).append({"at": three(x, y, z), "yaw": round(float(yaw), 2), **more})

# ---- the land measured once ---------------------------------------------------------------------------------------------------------------

near = Survey(-124, 128, -56, 304, .5)
_key = ROOT / "__pycache__" / (hashlib.sha1((ROOT / "land.py").read_bytes()).hexdigest()[:12] + ".npz")
NAMES = ("INSIDE", "PATH", "ONLAND", "LANDPATH", "ONDECK", "OTHER", "GROUND")
if _key.exists():
    INSIDE, PATH, ONLAND, LANDPATH, ONDECK, OTHER, GROUND = (np.load(_key)[k] for k in NAMES)
else:
    (INSIDE, PATH), (ONLAND, LANDPATH), (ONDECK, _) = walk(near.x, near.z), on_land(near.x, near.z), on_deck(near.x, near.z)
    OTHER = np.maximum(np.maximum(ONDECK, on_pans(near.x, near.z)), np.maximum(on_glass(near.x, near.z), on_isle(near.x, near.z)[0]))
    GROUND = height(near.x.ravel(), near.z.ravel()).reshape(near.x.shape)
    _key.parent.mkdir(exist_ok=True)
    np.savez_compressed(_key, **{k: globals()[k] for k in NAMES})
PATCH, FINE = rough(near.x, near.z, 7, 673), rough(near.x, near.z, 1.6, 677, 2)
at_ = lambda field: (lambda x, z: near.at(field, x, z))
inside_at, path_at, land_at, landpath_at, deck_at, other_at, ground_at, patch_at, fine_at = (at_(f) for f in (INSIDE, PATH, ONLAND, LANDPATH, ONDECK, OTHER, GROUND, PATCH, FINE))
roof_at = lambda x, z: float(cap_at(np.array(x), np.array(z)))
def low_enough(x, z, top, r=0.):
    """Whether something this tall leaves the way behind it in the camera's view (north, 29 degrees down)."""
    return all(top <= roof_at(x + a, z + b) for a in (-r, 0, r) for b in (-r, 0, r))
highland.hides = lambda x, z, top, inside_at=None: not low_enough(x, z, top, .5)

# ---- colours ------------------------------------------------------------------------------------------------------------------------------------

PAVERS = [lin(h) for h in ("c5c0cf", "b2acbf", "d4d0dc", "9c95ab", "bbb5c6")]         # not paler: the sun bleaches it, and pale enemies stand on it
PAVE_LONG = [lin(h) for h in ("c1bcca", "aca6b8", "cfcbd6", "978fa6")]
PAVE_KING = [lin(h) for h in ("c9c4d0", "ada6b9", "bdb7c6", "8f87a0")]
HALLWAY = [lin(h) for h in ("c8c3d0", "b2acbe", "d5d1db", "9d96ac")]                    # the isle's floor: bone, and cold
HALL_EVEN = sum(HALLWAY, V((0, 0, 0))) / 4
MASONRY = [lin(h) for h in ("c4bfcd", "b1abbd", "d1cdd8", "9d97ac", "b9b3c4")]
CRAG_ = [lin(h) for h in ("8c869a", "78718a", "9f99ac", "665e77", "837c93")]
DEEP_, HEATH, HEATH_LIT, HEATH_DARK = lin("463659"), lin("8b8598"), lin("a5a0b0"), lin("6a6379")
EARTH, GROUT_ = lin("766f84"), lin("544c66")                              # what shows between the stones and where they are gone
AIR = lin("dcd8e4")
def aired(c, x, z, tint=None):
    d = math.hypot(x, z - 90)
    return c.lerp(tint or AIR, .78 * (1 - math.exp(-max(0, d - 105) / 150)))
NIGHT_AIR = lin("ead0d8")                                                # the air of that night was warmer: the town in the lake keeps it
def grade(m, dusk=1., air=True, tint=None):
    """The three distances of the picture: dark where the way begins, lilac in the middle, pale and warm far off."""
    seen, k, out = {}, 0, []
    for f in m.faces:
        for i in f:
            if i not in seen:
                v = m.verts[i]
                seen[i] = -v.x, -v.y, dusk * float(smooth(30, -14, -v.y))
            x, z, t = seen[i]
            c = m.colors[k]; k += 1
            if t > 0:
                c = V((c.x * (1 - .5 * t), c.y * (1 - .57 * t), c.z * (1 - .4 * t)))
            out.append(aired(c, x, z, tint) if air else c)
    m.colors = out
def rock_at(x, y, z, bit=0.):
    """Broad flat beds, some paler, dark where one lies on the next."""
    layer = y / 1.25 + patch_at(x, z) * .5 + .35 * noise.noise(V((x * .18, y * .4, z * .18)))
    k, t = int(math.floor(layer)), layer - math.floor(layer)
    c = CRAG_[(k * 3) % 5].lerp(CRAG_[(k * 3 + 3) % 5], clamp((t - .8) / .2)) * (1.06 - .34 * clamp(1 - t * 3.4))
    c = c.lerp(lin("a8a2b2"), clamp(patch_at(x, z) * .8 - .05 + bit * .25, 0, .4))
    return c.lerp(DEEP_, clamp(.6 * noise.noise(V((x * .5, y * .35, z * .5))) - .06 - bit * .15 + .3 * clamp((2.4 - y) * .3), 0, .45))
free = lambda x, z, by=0.: other_at(x, z) < -.2 - by
settle(inside_at=land_at, path_at=landpath_at, ground_at=ground_at, patch_at=patch_at, fine_at=fine_at, built_at=land_at, free=free, aired=aired, near=near, rock_at=rock_at,
       cliffs=cliffs, stones=stones, plants=plants, lights=glows, far=far, clouds=clouds, CRAG=CRAG_, WARM=lin("a8a2b2"), DEEP=DEEP_, SNOW=HEATH, SNOW_BLUE=HEATH_DARK,
       PACKED=EARTH, GROUT=GROUT_, MIST=lin("cbb0e2"), PAVE=PAVERS, MASON=MASONRY, GOLD=GILT, GOLD_LIT=FLOW)
bedrock = highland.bedrock
hx, hz = PALM

# ---- the ground -----------------------------------------------------------------------------------------------------------------------------------

def pull(x, z, reach, field, may):
    """Moves the corners of a grid that lie close to a field's zero line onto it, so that the line is drawn clean."""
    f = lambda a, b: field(a.ravel(), b.ravel()).reshape(x.shape)
    for _ in range(2):
        w = f(x, z)
        gx, gz = (f(x + .06, z) - w) / .06, (f(x, z + .06) - w) / .06
        g = gx * gx + gz * gz + 1e-9
        close = may & (np.abs(w) / np.sqrt(g) < reach)
        x, z = np.where(close, x - w * gx / g, x), np.where(close, z - w * gz / g, z)
    return x, z, close

def room_of(x, z):
    return max(((name, float(poly(np.array(x), np.array(z), q))) for name, (q, _) in ROOMS.items()), key=lambda r: r[1])[0]

def lay_ground(xs, zs):
    x, z = np.meshgrid(xs, zs)
    cell, rng = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None]), np.random.default_rng(120)
    inner = np.ones(x.shape, bool); inner[[0, -1]] = False; inner[:, [0, -1]] = False
    x, z, rim = pull(x, z, cell * .54, lambda a, b: on_land(a, b)[0], inner)
    x, z, shore = pull(x, z, cell * .4, height, inner & ~rim)
    loose = .28 * cell * (inner & ~rim & ~shore & (on_land(x.ravel(), z.ravel())[0].reshape(x.shape) < -.7))
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    y, inside = height(x.ravel(), z.ravel()).reshape(x.shape), on_land(x.ravel(), z.ravel())[0].reshape(x.shape)
    garden, streets = poly(x, z, ROOMS["garden"][0]), town_at(x, z)
    dry = (y > .04) & ~shore
    y = np.maximum(y, -.02)
    n, index, points, faces, colors = len(xs), {}, [], [], []
    def corner(q):
        if q not in index:
            index[q] = len(points)
            points.append(V((x[q], y[q], z[q])))
        return index[q]
    def paint(q, up, tone, floor):
        px, py, pz = x[q], y[q], z[q]
        bit, patch = fine_at(px, pz), patch_at(px, pz)
        heath = HEATH.lerp(HEATH_DARK, clamp(.45 + patch * .9 - bit * .4)).lerp(HEATH_LIT, clamp(bit * .7 - patch * .5 - .1))
        heath = heath * (.86 + .3 * clamp(.5 + noise.noise(V((px * .42, 9, pz * .42))) * 1.3))
        heath = heath.lerp(ASH[0], clamp(2.2 * (noise.noise(V((px * .5, 4, pz * .5))) + noise.noise(V((px * .07, 8, pz * .07))) - .4), 0, .6))
        if floor:
            if garden[q] > -.5:
                return heath.lerp(EARTH, clamp(.4 + patch)) * (.84 + .16 * tone)
            return GROUT_.lerp(EARTH, clamp(.5 + patch)) * (.84 + .16 * tone)
        if up < .84:
            return rock_at(px, py, pz, bit) * tone
        if streets[q] > .6:
            return MASONRY[1].lerp(MASONRY[3], clamp(.5 + patch - bit * .5)) * tone
        return heath * tone
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            if not any(dry[q] for q in ring):
                continue
            even = (rim[ring[0]] and rim[ring[2]]) or not (rim[ring[1]] and rim[ring[3]]) and abs(y[ring[0]] - y[ring[2]]) <= abs(y[ring[1]] - y[ring[3]])
            for tri in ((0, 1, 2), (0, 2, 3)) if even else ((0, 1, 3), (1, 2, 3)):
                q = [ring[t] for t in tri]
                if not any(dry[p] for p in q):
                    continue
                a, b, c = (V((x[p], y[p], z[p])) for p in q)
                normal = (b - a).cross(c - a).normalized()
                tone = .78 + .22 * max(0, normal.dot(SUN)) + random.uniform(-.02, .02) * (1 if normal.y > .7 else 2.2)
                faces.append([corner(p) for p in q])
                floor = sum(inside[p] for p in q) / 3 > -.02
                colors.append([paint(p, normal.y, tone, floor) for p in q])
    ground.add(points, faces, colors)
lay_ground(spread((-122, -78, 1.8), (-78, 78, .5), (78, 126, 1.8)), spread((-52, -36, 1.6), (-36, 98, .5)))
lay_ground(spread((-122, 126, 1.6)), spread((98, 300, 1.6)))
print("[land] ground", ground.tris())

# ---- where nobody gets further, and through which gaps one does ----------------------------------------------------------------------------------------

gx, gz = np.arange(-74, 72, .25), np.arange(-37, 240, .25)
WAYS, WAYS_Y = walk(*np.meshgrid(gx, gz))
EDGE = contour(WAYS + .06, gx, gz)
for a, b in EDGE:
    low = min(path_at(*a), path_at(*b))
    moves = 3. if float(on_pans(np.array((a[0] + b[0]) / 2), np.array((a[1] + b[1]) / 2))[0]) > -.2 else 0.      # round the pans it is high enough for all their heights
    points = [V((p[0], low + h, p[1])) for p in (a, b) for h in (-1.4 - moves, 4.2 + moves)]
    rail.add(points, [[0, 1, 3, 2]], [WHITE]); rail.add(points, [[2, 3, 1, 0]], [WHITE])
def opening(name, x, z, along, want, y, **more):
    """How wide the way is where one piece goes over into the next, measured where the rail runs."""
    a = radians(along)                                                  # the way's direction, degrees from north to east
    side, reach = V((cos(a), 0, -sin(a))), []
    for s in (-1, 1):
        r = 0.
        while r < 9 and float(walk(np.array(x + side.x * r * s), np.array(z + side.z * r * s))[0][0]) > -.06:
            r += .05
        reach.append(r - .05)
    wide, off = sum(reach), (reach[1] - reach[0]) / 2
    print("[open] %-26s %.2f m wide where the rail runs, way %.1f m%s" % (name, wide, want, "" if wide >= want - .05 else "  TOO NARROW"))
    PLACES.setdefault("openings", []).append({"name": name, "at": three(x + side.x * off, y, z + side.z * off), "yaw": along, "width": round(wide, 2), **more})
bearing = lambda a, b: round(degrees(math.atan2(b[0] - a[0], b[1] - a[1])), 1)
opening("forecourt to stub", -1.2, 5.2, bearing((-1.4, 4), (-.6, 10)), 6., LOOK)
opening("quay west", -51.8, 41., bearing(QUAYS[0][0], QUAYS[0][1]), 6.2, SCALES)
opening("quay west to pan", -56.2, 45.4, bearing(QUAYS[0][0], QUAYS[0][1]), 6.2, SCALES, when="pans level")
opening("quay east", -42.2, 41., bearing(QUAYS[1][0], QUAYS[1][1]), 6.2, SCALES)
opening("quay east to pan", -39.8, 45.3, bearing(QUAYS[1][0], QUAYS[1][1]), 6.2, SCALES, when="pans level")
opening("pan to the king's bridge", -27.3, 54.7, 90, 6.4, SCALES, when="job 1 done")
opening("bridge to the square", -11.6, 54.4, 100, 6.4, KING)
opening("square to the east bridge", 12., 51.7, 100, 6.4, KING)
opening("bridge to the bastion", 29.4, 54.1, 60, 6.4, SPUR)
opening("bastion to the ring", 40.6, 64.9, 32, 6.2, SPUR)
opening("square to the stair", 9.2, 62.7, 50, 5.6, KING)
opening("stair to the garden", 11.4, 82.2, -45, 5.6, GARDEN)
opening("garden to the ring", 11.8, 88.6, 80, 5.6, GARDEN)
opening("ring to the way down", 42.2, 89.8, -40, 6., RING, when="job 2 done")
opening("way down to the lake", 14.4, 115., -68, 6.2, .1)
opening("court to the night walk", -1., 132.4, -28, 6.2, 0., when="job 3 done")
opening("night walk to the isle", 0., 175.2, 0, 6.6, .1, when="job 3 done")
opening("isle's steps to the hall", 0., 180.2, 0, 7., HALL)
opening("hall to the choice", 0., 215.9, 0, 9.8, HALL)
# No step between two floors may be higher than a foot lifts by itself.
on = WAYS > .05
for axis in (0, 1):
    jump = np.where(np.minimum(np.roll(on, 1, axis), on), np.abs(WAYS_Y - np.roll(WAYS_Y, 1, axis)), 0)
    jump[0], jump[:, 0] = 0, 0
    print("[step] highest step between neighbouring places %.2f m" % jump.max())
    seen_ = []
    for k in np.argwhere(jump > .24):
        if all(math.hypot(gx[k[1]] - a, gz[k[0]] - b) > 3 for a, b in seen_):
            seen_.append((gx[k[1]], gz[k[0]])); print("[step]   TOO HIGH: %.2f m at (%.1f, %.1f)" % (jump[k[0], k[1]], gx[k[1]], gz[k[0]]))

# ---- rock --------------------------------------------------------------------------------------------------------------------------------------------------

def clad(x, z, by=2.4):
    """Where walls stand instead of rock."""
    return max(float(poly(np.array(x), np.array(z), ROOMS[r][0])) for r in ("square", "bastion")) > -by
def bluff():
    gz_, gx_ = np.gradient(GROUND, near.step)
    steep, count, level, spots = np.hypot(gx_, gz_), 0, .4, []
    dry = np.maximum(GROUND, -1)
    while level < 40:
        bed, here = random.uniform(1.5, 2.4), []
        for a, b in contour(dry[:270:2, ::2] - level, near.x[0, ::2], near.z[:270:2, 0]):
            x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
            if not (-84 < x < 84 and -40 < z < 76) or random.random() < .2 or clad(x, z):
                continue
            i, k = int((x - near.x0) / near.step), int((z - near.z0) / near.step)
            s = steep[k, i]
            if s < .95 or gz_[k, i] < -.72 * s:
                continue
            w = random.choice((random.uniform(1.6, 3.), random.uniform(3., 5.), random.uniform(4., 6.8)))
            if any(abs(x - p) < 5 and math.hypot(x - p, z - q) < (w + r) * .46 for p, q, r in here) or noise.noise(V((x * .15, level, z * .15))) > .3:
                continue
            nx, nz = -gx_[k, i] / s, -gz_[k, i] / s
            deep, tall = random.uniform(1.8, 3.2), bed * random.uniform(.9, 1.25)
            back = deep * .5 - random.uniform(.3, 1.)                   # it stands out over the bed below, and throws its shadow there
            cx, cz, cy = x - nx * back, z - nz * back, level + bed * .4 + random.uniform(-.3, .3)
            on_ = [(cx - nz * w * e + nx * deep * f, cz + nx * w * e + nz * deep * f) for e in (-.5, 0, .5) for f in (-.5, 0, .5)]
            if any(inside_at(*q) > -.4 and cy + tall * .56 > path_at(*q) - .5 for q in on_) or not low_enough(cx, cz, cy + tall / 2, w * .4):
                continue
            here.append((x, z, w)); count += 1; spots.append((x, z, nx, nz))
            rock((cx, cy, cz), (w, tall, deep), degrees(math.atan2(nx, nz)) + random.uniform(-9, 9), random.uniform(-4, 3), random.uniform(-4, 4), n=random.choice((12, 15, 18)))
        level += bed * .82
    # Columns that came loose from the edge, with gaps between them.
    stood = 0
    random.shuffle(spots)
    for x, z, nx, nz in spots:
        if stood > 46:
            break
        for k in range(random.randrange(3, 7)):
            r = random.uniform(.45, 1.05)
            px, pz = x + nx * random.uniform(-.4, 2.2) - nz * (k - 2) * 1.35, z + nz * random.uniform(-.4, 2.2) + nx * (k - 2) * 1.35
            foot = max(-.5, min(ground_at(px + e * .6, pz + f * .6) for e in (-1, 0, 1) for f in (-1, 0, 1)) - .5)
            top = min(ground_at(x - nx * 1.6, z - nz * 1.6) + random.uniform(-1.6, 1.9), foot + 9, roof_at(px, pz) - .1)
            if top - foot < 1.6 or inside_at(px, pz) > -r - .5 or clad(px, pz) or not low_enough(px, pz, top, r):
                continue
            turn, lean = random.uniform(0, 2), V((nx, 0, nz)) * random.uniform(0, .5)
            y, cut_ = foot, 0
            while y < top - .1:                                         # each breaks across in two or three places
                t = min(top - y, random.uniform(1.3, 3.4))
                q = r * (1 - .05 * cut_)
                ring = [V((px + cos(turn + j * pi / 3) * q * random.uniform(.88, 1.05), 0, pz + sin(turn + j * pi / 3) * q * random.uniform(.88, 1.05))) + lean * (y - foot) / max(1, top - foot) for j in range(6)]
                slant = random.uniform(-.25, .25) if y + t >= top - .1 else 0
                hull(bedrock, [p + UP * (y + h + (slant * (j - 2.5) if h else 0)) for j, p in enumerate(ring) for h in (.03, t)], highland.PLAIN, bevel=.06, ao=.3, jitter=.05, edge=.1)
                y, cut_, turn = y + t, cut_ + 1, turn + random.uniform(-.08, .08)
            stood += 1
    # Rubble where it ended up: in the hollows and along the water.
    placed, tries = 0, 0
    while placed < 420 and tries < 40000:
        tries += 1
        x, z = random.uniform(-80, 80), random.uniform(-36, 74)
        h, r = ground_at(x, z), random.uniform(.2, .7) if random.random() < .8 else random.uniform(.8, 1.6)
        near_foot = max(ground_at(x + e, z + f) for e in (-2.4, 0, 2.4) for f in (-2.4, 0, 2.4)) - h > 1.5
        if h < -1.4 or not near_foot and random.random() < .85 or inside_at(x, z) > -r - .35 or clad(x, z, 1.) or not low_enough(x, z, h + r * 1.2, r) or max(abs(ground_at(x + .8, z) - h), abs(ground_at(x, z + .8) - h)) > 1.1:
            continue
        rock((x, max(h, 0) + r * .2, z), (r * 2, r * random.uniform(1., 1.6), r * random.uniform(1.4, 2)), random.uniform(0, 180), random.uniform(-14, 14), random.uniform(-14, 14), n=11, bevel=.04)
        placed += 1
    print("[land] slabs", count, "columns", stood, "rubble", placed)
bluff()

# ---- what the breaking of the crown did to all of it --------------------------------------------------------------------------------------------

harm = lambda z: float(smooth(-60, 185, z))                              # it began in the hall, and is worst there
broken = Cracks(lambda x, z: max(land_at(x, z), deck_at(x, z)))
def crack_ways():
    for x, z, turn, wide, long in ((4.6, -22.6, 262, .11, 10), (9.6, -28, 190, .07, 7),                                                       # the hollow root
                                   (.6, 5, 262, .2, 15), (-8.6, 2, 305, .15, 11), (5.8, 0, 200, .13, 8), (-.4, 14.8, 268, .24, 9),             # the broken bridge
                                   (-36.8, 33.6, 196, .34, 21), (-46.4, 41, 262, .3, 23), (-37.6, 27, 214, .26, 14), (-58.6, 38, 296, .24, 15), (-53, 41, 236, .16, 8),    # the terrace
                                   (-.8, 63.4, 252, .42, 22), (8.4, 64.2, 236, .38, 21), (12.2, 56, 196, .32, 17), (-11.6, 60.4, 318, .28, 14), (-10.8, 47, 24, .16, 9),     # the king's square
                                   (4.2, 93.4, 262, .36, 14), (10.8, 90, 208, .3, 13), (-6, 90, 330, .26, 10),                                 # the garden
                                   (39.4, 64.6, 248, .36, 16), (43.6, 59, 206, .3, 14), (30.4, 60.6, 318, .2, 9)):                             # the bastion
        broken.run(x, z, turn, wide, long, fork=.24)
    for nodes in (DOWN, KING_WEST, KING_EAST, TO_ROUND, STAIR, BRANCH, TO_PALM):     # over the ways, from one side to the other
        line, since = curve(nodes, .7), 2.
        for p, q in zip(line, line[1:]):
            since += math.hypot(q[0] - p[0], q[1] - p[1])
            if since > 5.6 - 2.6 * harm(p[1]):
                since, side = random.uniform(-1.5, .5), random.choice((-1, 1))
                a = degrees(math.atan2(q[1] - p[1], q[0] - p[0]))
                n = V((-(q[1] - p[1]), 0, q[0] - p[0])).normalized() * (p[3] - .15) * side
                broken.run(p[0] + n.x, p[1] + n.z, a - 90 * side + random.uniform(-38, 38), .1 + .26 * harm(p[1]) * random.uniform(.5, 1.2), random.uniform(4, 9), fork=.2)
    for k in range(17):                                                 # and out of the bollard over the round bridge
        a = 360 * (k + random.uniform(-.3, .3)) / 17
        q = ROUND["r"] - ROUND["half"] + .15
        broken.run(ROUND["at"][0] + cos(radians(a)) * q, ROUND["at"][1] + sin(radians(a)) * q, a + random.uniform(-46, 46), random.uniform(.2, .58), random.uniform(7, 12), fork=.24)
with own(218):
    crack_ways()
print("[land] cracks", len(broken.lines))
def stained(p, by=.18):
    """Some stones have taken the damp of all these years, whole patches of them."""
    return 1. - by * clamp(.25 + 1.5 * noise.noise(V((p.x * .13, 11., p.z * .13))) + .9 * (luck(p, 5) - .5))
def weather(low, high):
    """What has become of one stone of the ways, their walls and bridges. Worn (parts.py) asks for each."""
    p, size = (low + high) / 2, high - low
    if max(size.x, size.z) > 3.6:
        return True
    inn = inside_at(p.x, p.z)
    if inn < -1.6:
        return True
    y, bad, k = path_at(p.x, p.z), harm(p.z), luck(p)
    top, dark = high.y - y, stained(p)
    shade = lambda c: c * dark
    if -.2 < top < .13 and size.y < .5 and inn > .12:                   # a paving stone
        d = broken.near(p.x, p.z)
        if k < (.62 if d < .02 else .3 if d < .3 else .02 + .07 * bad):
            return None
        if d < .9 and k < .85 or k > 1 - .05 - .14 * bad:
            lean = (1.6 + 3. * luck(p, 1)) * (.6 + .5 * bad) / max(.8, max(size.x, size.z))
            return tipped(p, 9 * (luck(p, 2) - .5), lean * (1 if luck(p, 3) < .5 else -1), lean * (1 if luck(p, 4) < .5 else -1), (0, -.012 + .02 * luck(p, 6), 0)), shade
        return None, shade
    if inn > .75:
        if .12 < top < .3 and .3 < size.y < .6 and k < .34:             # the rim of the fountain, the raised walk
            return tipped(p, 14 * (luck(p, 1) - .5), 7 * (luck(p, 2) - .5), 7 * (luck(p, 3) - .5), (0, -.05 - .1 * luck(p, 4), 0)), shade
        return None, shade
    if high.y > y + .04 and low.y > y - .6 and high.y < y + 1.5:        # what stands along the edge
        gap = noise.noise(V((p.x * .17, 3.1, p.z * .17))) + .35 * noise.noise(V((p.x * .6, 7.3, p.z * .6)))
        if gap > .2 - .3 * bad:
            if size.y > .5 and k < .5:                                  # a thick stone: half of it still stands
                return tipped(p, 8 * (luck(p, 1) - .5), 0, 9 * (luck(p, 2) - .5), (0, -.22 - .3 * luck(p, 3), 0)), shade
            return None if low.y > y + .04 or k < .55 else (None, shade)
        if gap > .06 - .3 * bad:
            out = V((*outward(p.x, p.z), 0)).xzy
            return tipped(p, 16 * (luck(p, 1) - .5), 15 * (luck(p, 2) - .5), 15 * (luck(p, 3) - .5), out * .16 * luck(p, 4) - UP * .05), shade
        return None, shade
    if top < -.3 and size.y > .12 and max(size) < 2.6:                  # and what carries it: arches and piers
        if k < .05 + .12 * bad:
            return None
        if k < .16 + .2 * bad:
            return tipped(p, 14 * (luck(p, 1) - .5), 10 * (luck(p, 2) - .5), 10 * (luck(p, 3) - .5), (.14 * (luck(p, 4) - .5), -.12 * luck(p, 5), .14 * (luck(p, 6) - .5))), shade
    return None, shade

# ---- floors ---------------------------------------------------------------------------------------------------------------------------------------------------

def paved(name, size, tints, along=0., keep=-.3):
    """A room's own paving: the stones hang over its broken edge here and there."""
    q = ROOMS[name][0]
    settle(PAVE=tints, SNOW=EARTH, inside_at=lambda x, z: min(land_at(x, z), float(poly(np.array(x), np.array(z), q)) + 1.1))
    xs, zs = [p[0] for p in q], [p[1] for p in q]
    road([(min(xs), min(zs)), (max(xs), min(zs)), (max(xs), max(zs)), (min(xs), max(zs))], along, size, keep)
stones.rule = weather
paved("root", (.6, 2.2), PAVERS, .5, -.2); paved("forecourt", (1.2, 3.4), PAVE_LONG, .2, -.42); paved("terrace", (1., 3.2), PAVE_LONG, .33, -.36)
paved("square", (.4, 1.1), PAVE_KING, .78, -.5); paved("garden", (.5, 1.5), PAVERS, 1., .14); paved("bastion", (.8, 2.), PAVERS, .6, -.4)
between = lambda x, z: land_at(x, z) if max(float(poly(np.array(x), np.array(z), q)) for q, _ in ROOMS.values()) < -1. else -1.
settle(PAVE=PAVE_LONG, inside_at=land_at, built_at=between)
for nodes in (ENTRY, DOWN):
    highland.steps(nodes, .62, (1.1, 2.3))
settle(built_at=land_at)
print("[land] paving", stones.tris())

def kerb(points, tall, deep, tints=MASONRY, skip=0., y=None):
    """Stones along a line of (x, z): their tops lie this much over the floor."""
    for a, b in zip(points, points[1:]):
        size = math.hypot(b[0] - a[0], b[1] - a[1])
        n = max(1, round(size / 1.25))
        for i in range(n):
            if random.random() < skip:
                continue
            x, z = a[0] + (b[0] - a[0]) * (i + .5) / n, a[1] + (b[1] - a[1]) * (i + .5) / n
            level = (path_at(x, z) if y is None else y)
            stone(stones, (x, level + tall - .22, z), (size / n * .97, .44, deep), degrees(math.atan2(-(b[1] - a[1]), b[0] - a[0])), rough=.02, chips=random.choice((0, 1, 1)), tint=random.choice(tints), bevel=.04, ao=.12)
fx, fz, fr = FOUNTAIN
octagon = lambda r: [(fx + cos(radians(22.5 + 45 * k)) * r / cos(radians(22.5)), fz + sin(radians(22.5 + 45 * k)) * r / cos(radians(22.5))) for k in range(9)]
stones.rule = lambda low, high: None if luck((low + high) / 2) < .1 else (tipped((low + high) / 2, 16 * (luck(low, 1) - .5), 9 * (luck(low, 2) - .5), 9 * (luck(low, 3) - .5), (0, -.07 * luck(low, 4), 0)), None) if luck((low + high) / 2) < .55 else True
kerb(octagon(fr + .5), .235, .84, [lin("d6d2de"), lin("c6c1d0"), lin("e2dfe8")], y=KING)
stones.rule = weather
kerb([(-7.8 - .14 * (z - 53), z) for z in (46.6, 50., 54., 58., 62.)], .235, .5, MASONRY, .1, KING)
for k in range(26):                                                     # what lies in the dry bed
    a, r = random.uniform(0, 6.3), random.uniform(0, fr - .5)
    leaf(plants, V((fx + cos(a) * r, KING + .01, fz + sin(a) * r)), V((1, 0, 0)), V((0, 0, 1)), random.uniform(.1, .2), .5, random.choice(ASH))

# ---- the rims: walls, ramparts, broken edges ---------------------------------------------------------------------------------------------------------------------

def chains(pieces_):
    """Short pieces of a line joined to long ones."""
    key = lambda p: (round(p[0] * 50), round(p[1] * 50))
    ends, used, out = {}, set(), []
    for i, (a, b) in enumerate(pieces_):
        for p in (a, b):
            ends.setdefault(key(p), []).append(i)
    for i in range(len(pieces_)):
        if i in used:
            continue
        used.add(i)
        line = list(pieces_[i])
        for end in (True, False):
            while True:
                tip = line[-1] if end else line[0]
                more = [j for j in ends[key(tip)] if j not in used]
                if not more:
                    break
                used.add(more[0])
                a, b = pieces_[more[0]]
                nxt = b if key(a) == key(tip) else a
                line = line + [nxt] if end else [nxt] + line
        if len(line) > 12:
            out.append(line)
    return out
LANDEDGE = contour(on_land(*np.meshgrid(gx[gx < 48], gz[gz < 100]))[0] + .02, gx[gx < 48], gz[gz < 100])

def rampart(line, level):
    """The side of a piece of the palace that stands in the lake: two rows of arches between pillars, and a balustrade in pieces above."""
    pts = [V((p[0], 0, p[1])) for p in line]
    run = np.cumsum([0] + [(b - a).length for a, b in zip(pts, pts[1:])])
    count = round(run[-1] / 4.1)
    marks = [pts[int(np.argmin(np.abs(run - run[-1] * i / count)))] for i in range(count)]
    marks.append(marks[0])
    out = [V((o[0], 0, o[1])) for o in (outward(p.x, p.z) for p in marks)]
    foot = [p + n * .62 for p, n in zip(marks, out)]
    high, low = level - .42, level * .46
    for i in range(count):
        a, b, n = foot[i], foot[i + 1], (out[i] + out[i + 1]).normalized()
        u = (b - a).normalized()
        if u.z * n.x - u.x * n.z < 0:
            a, b, u = b, a, -u
        w, yaw, mid = (b - a).length, degrees(math.atan2(-u.z, u.x)), (a + b) / 2
        n = V((u.z, 0, -u.x))
        fallen = random.random() < .2
        bay(stones, a, u, w, 0., low, w * .62, low * .86, MASONRY[i % 5] * .9, DEEP_, deep=1.3, steps=8)
        voussoirs(stones, a + u * w / 2 + UP * (low * .86 - w * .31) + n * .06, u, w * .31, .46, .34, MASONRY, n=9)
        if not fallen:
            bay(stones, a, u, w, low + .3, high - low - .3, w * .5, (high - low) * .76, MASONRY[(i + 2) % 5], SHADE, deep=.55, sill=.5, steps=6)
        else:                                                           # here the rock looks out, and has slid
            for k in range(6):
                rock(mid + u * random.uniform(-w * .4, w * .4) + UP * random.uniform(low + .8, high - .5) - n * random.uniform(-.1, .5), (random.uniform(1.4, 2.4), random.uniform(1., 1.7), 1.5), yaw, random.uniform(-12, 12), random.uniform(-12, 12), n=12)
        box(stones, mid + UP * (low + .15) + n * .12, (w + .1, .3, .5), yaw, tint=MASONRY[2], bevel=.04)
        box(stones, mid + UP * (low + .36) + n * .2, (w, .1, .3), yaw, tint=GILT_DEEP, bevel=0)
        pier(stones, a.x + n.x * .1, a.z + n.z * .1, 0, high, .82, .7, yaw, MASONRY, 1.05)
        e = mid - n * .3
        parts_ = 2
        for k in range(parts_):                                         # the stones that carry the edge of the floor
            c = e + u * w * ((k + .5) / parts_ - .5)
            if float(other_at(c.x + n.x * .4, c.z + n.z * .4)) > -.1:
                continue
            stone(stones, c + UP * (level - .2), (w / parts_ * .985, .4, 1.25), yaw, rough=.03, chips=random.choice((0, 1, 1)), tint=random.choice(MASONRY), bevel=.05)
            if random.random() < .74:
                balustrade(c - u * w / parts_ * .5 + n * .1, c + u * w / parts_ * .5 + n * .1, level)

def balustrade(a, b, y0, y1=None, tint=None, broken=.12):
    """Low, so that it never hides anybody: a sill, short posts, a rail on them. 0.48 m."""
    y1 = y0 if y1 is None else y1
    a, b = V((a[0], y0, a[2])), V((b[0], y1, b[2]))
    d, tint = b - a, tint or random.choice(MASONRY)
    size, yaw, tilt = d.length, degrees(math.atan2(-d.z, d.x)), degrees(math.asin(clamp(d.y / max(.01, d.length), -1, 1)))
    m = (a + b) / 2
    if size < .3:
        return
    box(stones, m + UP * .05, (size, .14, .36), yaw, tint=tint * .94, roll=tilt, bevel=.02, ao=.1)
    if random.random() < broken:
        return
    n = max(1, round(size / .52))
    for i in range(n):
        p = a.lerp(b, (i + .5) / n)
        box(stones, p + UP * .24, (.17, .26, .17), yaw, tint=tint * .9, **plain)
    box(stones, m + UP * .42, (size, .13, .3), yaw, tint=tint, roll=tilt, bevel=.025, ao=.1)

settle(SNOW=MASONRY[2], SNOW_BLUE=MASONRY[0])
for line in chains(LANDEDGE):
    cx_, cz_ = sum(p[0] for p in line) / len(line), sum(p[1] for p in line) / len(line)
    name = room_of(cx_, cz_)
    if name in ("square", "bastion"):
        rampart(line, ROOMS[name][1])
    elif name != "garden":
        settle(MASON=[c * .92 for c in MASONRY])
        # On the broken side of the terrace nothing is left of the wall.
        run = []
        for p in line[::3] + [line[-1]]:
            if poly(np.array(p[0]), np.array(p[1]), ROOMS["terrace"][0]) > -1.2 and p[0] > -45 and p[1] > 20.6:
                if len(run) > 4:
                    masonry(run, 9, parapet=.4, gap=4.7, lamps=0)
                run = []
            else:
                run.append(p)
        if len(run) > 4:
            masonry(run, 9, parapet=.4, gap=4.7, lamps=0)
settle(SNOW=HEATH, SNOW_BLUE=HEATH_DARK, MASON=MASONRY)
# The terrace's other half: it broke off along the diagonal and lies tilted in the water, its paving still on it.
def fallen_floor(at, size, yaw, pitch, roll, tints, thick=1.3):
    put = frame(at, yaw, pitch, roll)
    w, d = size
    for j in range(3):
        loop = [(x * w / 2 * random.uniform(.86, 1.02), z * d / 2 * random.uniform(.86, 1.02)) for x, z in ((-1, -.7), (-.4, -1), (.5, -1), (1, -.3), (.9, .8), (.1, 1), (-.8, .9))]
        hull(bedrock, [put(V((x * (1 - .12 * j), -.12 - thick * (j + h) / 3 * 1.02, z * (1 - .12 * j)))) for x, z in loop for h in (0, 1)], highland.PLAIN, bevel=.06, ao=.3)
    for cell_ in cut([(-w * .46, -d * .46), (w * .46, -d * .46), (w * .46, d * .46), (-w * .46, d * .46)], .2, (.8, 2.4)):
        if random.random() < .14:
            continue
        loop = inset(cell_, .035)
        if len(loop) > 2:
            hull(stones, [put(V((x, h, z))) for x, z in loop for h in (.02, -.16)], random.choice(tints), bevel=.03, ao=.06)
for at, size, yaw, pitch, roll in (((-29.8, 5.2, 27.4), (9, 7.6), 14, 7, -24), ((-27., 1.9, 36.2), (7.6, 6.4), -20, -11, -17), ((-33.4, 8.8, 24.4), (4.6, 5.2), 30, 4, -36), ((-21.4, .7, 33), (5, 4.2), 50, 14, 9)):
    if low_enough(at[0], at[2], at[1] + 1.2, 2.5):
        fallen_floor(at, size, yaw, pitch, roll, PAVE_LONG)

# ---- bridges ------------------------------------------------------------------------------------------------------------------------------------------------------------

def beside_(p, q, r):
    d = V((q[0] - p[0], 0, q[1] - p[1])).normalized()
    return V((-d.z, 0, d.x)) * r
bridged = []                                                            # lines already laid, so that no floor is laid twice
def bridge(nodes, every=8.6, closed=False, feet=True, tints=PAVERS, posts=True, joint=()):
    """A stone bridge along nodes of (x, z, height, half width): slabs, balustrades where nothing joins, arches of cut stone, piers in the lake.
    joint: 0 and/or -1, the ends that meet a pan; there it is cut to the pan's round, with a gap that lets the pan move."""
    line = nodes if isinstance(nodes, np.ndarray) else curve(nodes, 1.1)
    k = len(line)
    N = [beside_(line[max(0, i - 1)], line[min(k - 1, i + 1)], 1.) for i in range(k)]
    if closed:
        N[0] = N[-1] = beside_(line[-2], line[1], 1.)
    P, W = [V((p[0], p[2], p[1])) for p in line], [p[3] for p in line]
    def spot(i, s):
        """A place on its floor: s runs across from -1 to 1. At a pan it reaches exactly to the gap."""
        p = P[i] + N[i] * W[i] * s
        for e in joint:
            if i == (0 if e == 0 else k - 1):
                back_ = (P[1] - P[0]).normalized() if e == 0 else (P[-2] - P[-1]).normalized()
                back_.y = 0
                t = 0.
                if float(on_pans(p.x, p.z)[0]) > -.12:
                    while float(on_pans(p.x + back_.x * t, p.z + back_.z * t)[0]) > -.12:
                        t += .03
                else:
                    while t > -4 and float(on_pans(p.x + back_.x * t, p.z + back_.z * t)[0]) < -.12:
                        t -= .03
                p = p + back_ * t
        return p
    S = (-1, -.5, 0, .5, 1)
    grid = [[spot(i, s) for s in S] for i in range(k)]
    sheet(boards, grid, lambda p: WHITE, lambda c: UP)
    sheet(stones, [[p - UP * .07 for p in r] for r in grid], lambda p: GROUT_ * .8, lambda c: UP)
    under_ = lambda p: V((p.x, max(0., p.y - .95), p.z))
    sheet(stones, [[under_(p) for p in r[::2]] for r in grid], lambda p: SHADE, lambda c: -UP)
    for i in range(k - 1):                                              # slabs, row by row
        marks, s = [-1.], -1.
        while s < 1:
            s += random.uniform(1., 2.) / W[i]
            marks.append(1. if s > 1 - .55 / W[i] else s)
            s = marks[-1]
        for a, b in zip(marks, marks[1:]):
            c = (spot_between(grid, S, i, (a + b) / 2) + spot_between(grid, S, i + 1, (a + b) / 2)) / 2
            if land_at(c.x, c.z) > .1 or random.random() < .035 or any(float(trail(np.array(c.x), np.array(c.z), [o])[0]) > .1 for o in bridged):
                continue
            ring = [spot_between(grid, S, j, t) for j, t in ((i, a), (i, b), (i + 1, b), (i + 1, a))]
            m, up = sum(ring, V((0, 0, 0))) / 4, random.uniform(.012, .03)
            ring = [p.lerp(m, .032 / max(.3, (p - m).length)) for p in ring]
            hull(stones, [p + UP * h for p in ring for h in (up, -.3)], random.choice(tints), bevel=.035, ao=.08, jitter=.05)
    bridged.append(line)
    for e, s in ((0, -1), (-1, 1)):                                     # its sides
        rim = [r[e] for r in grid]
        sheet(stones, [rim, [under_(p) for p in rim]], lambda p: MASONRY[3], lambda c: min(zip(P, N), key=lambda q: (q[0] - c).length)[1] * s)
        for i in range(0, k - 1, 2):
            a, b, n = rim[i], rim[min(k - 1, i + 2)], N[min(k - 1, i + 1)] * s
            m = (a + b) / 2
            if (b - a).length < .3:
                continue
            yaw, tilt = degrees(math.atan2(-(b - a).z, (b - a).x)), degrees(math.asin((b - a).y / (b - a).length))
            box(stones, m - UP * .52 + n * .1, ((b - a).length, .34, .34), yaw, tint=MASONRY[2], roll=tilt, bevel=.03, ao=.1)
            if inside_at(m.x + n.x * .7, m.z + n.z * .7) > -.3:
                continue
            q0, q1 = a - n * .2, b - n * .2
            if posts:
                balustrade(q0, q1, a.y, b.y, broken=.1)
                if i % 6 == 0:
                    stone(stones, a - n * .2 + UP * .27, (.5, .56, .5), yaw, rough=.02, chips=1, tint=random.choice(MASONRY), bevel=.04)
            elif random.random() < .7:
                stone(stones, m - n * .2 + UP * .16, ((b - a).length * .97, random.uniform(.3, .46), .44), yaw, roll=tilt, rough=.04, chips=2, tint=random.choice(MASONRY), bevel=.05)
    if not feet:
        return
    run = np.cumsum([0] + [(b - a).length for a, b in zip(P, P[1:])])
    bays, wide = max(1, round(run[-1] / every)), 1.5
    marks = [int(np.argmin(np.abs(run - run[-1] * j / bays))) for j in range(bays + 1)]
    dry = lambda p: land_at(p.x, p.z) > .4
    for i in marks[:-1] if closed else marks:
        p, n = P[i], N[i]
        if dry(p) or p.y < 1.5 or float(on_pans(p.x, p.z)[0]) > -2.2:
            continue
        yaw = degrees(math.atan2(-n.z, n.x)) + 90
        pier(stones, p.x, p.z, 0, p.y - .9, wide, W[i] * 1.72, yaw, MASONRY, .95, .12)
        box(stones, (p.x, p.y - 1.1, p.z), (wide + .5, .3, W[i] * 1.9), yaw, tint=GILT_DEEP, bevel=.03)
    for i, j in zip(marks, marks[1:]):
        a, b, top = P[i], P[j], min(P[i].y, P[j].y, P[(i + j) // 2].y) - .95
        c = (a + b) / 2
        if top < 1.3 or dry(c):
            continue
        u = V((b.x - a.x, 0, b.z - a.z)); size = u.length; u.normalize()
        r = size / 2 - wide * .6
        rise = min(r, top - .5)
        n = V((-u.z, 0, u.x))
        ends = [V((a.x, 0, a.z)), V((b.x, 0, b.z))]
        arch_ = [V((c.x, 0, c.z)) + u * cos(t) * r + UP * (top - .42 - rise + sin(t) * rise) for t in np.linspace(pi, 0, 11)]
        half = min(W[i], W[j]) * .84
        for s in (-1, 1):
            sheet(stones, [[p + n * half * s for p in arch_], [V((p.x, a.y + (b.y - a.y) * ((p - ends[0]).dot(u)) / size - .8, p.z)) + n * half * s for p in arch_]], lambda p: MASONRY[1] * .92, lambda q: n * s)
            voussoirs(stones, V((c.x, top - .42 - rise, c.z)) + n * (half - .12) * s, u, r - .06, .5, .5, MASONRY, n=11, squash=rise / r)
        sheet(stones, [[p - n * half for p in arch_], [p + n * half for p in arch_]], lambda p: SHADE, lambda q: -UP)
        s = Sheets()
        for p, way in ((arch_[0], -1), (arch_[-1], 1)):                 # closed at both ends: where no pier stands one would see in between its sides
            q = V((p.x, a.y + (b.y - a.y) * ((p - ends[0]).dot(u)) / size - .8, p.z))
            s.face([p - n * half, p + n * half, q + n * half, q - n * half], u * way, MASONRY[1] * .8)
        s.into(stones)
def spot_between(grid, S, i, s):
    for (a, p), (b, q) in zip(zip(S, grid[i]), list(zip(S, grid[i]))[1:]):
        if s <= b + 1e-6:
            return p.lerp(q, (s - a) / (b - a))
    return grid[i][-1]
(cx, cz), rr = ROUND["at"], ROUND["r"]
bridge(np.array([(cx + cos(a) * rr, cz + sin(a) * rr, RING, ROUND["half"]) for a in np.linspace(0, 2 * pi, 71)]), every=8.6, closed=True, tints=PAVE_KING)
bridge(QUAYS[0], feet=False, posts=False, joint=(-1,), tints=PAVE_LONG); bridge(QUAYS[1], feet=False, posts=False, joint=(-1,), tints=PAVE_LONG)
bridge(KING_WEST, joint=(0,)); bridge(KING_EAST); bridge(TO_ROUND, every=7); bridge(STAIR, tints=PAVE_LONG); bridge(BRANCH); bridge(TO_PALM)
bridge(STUB, feet=False, tints=PAVE_LONG)
# The broken bridge's end: slabs hang over the drop, its arch breaks off, and its piers go on alone through the lake.
for k in range(7):
    long = random.uniform(.8, 2.9)
    stone(stones, (.4 + (k - 3) * .86, LOOK - .4, 15.4 + long / 2), (.84, .8, long), random.uniform(-3, 3), rough=.05, chips=3, tint=random.choice(MASONRY), bevel=.05)
    hull(stones, [V((.4 + (k - 3) * .86 + a * .36, LOOK - .7 + h, 15.6 + b * .5)) for a in (-1, 1) for b in (-1, 1) for h in (0,)] + [V((.4 + (k - 3) * .86 + random.uniform(-.2, .2), LOOK - random.uniform(1.4, 3.6), 15.5))], MASONRY[3] * .8, **plain)
for z in (6., 13.4):
    pier(stones, -.4 + z * .02, z, max(0, ground_at(0, z) - 1), LOOK - .95, 5., 1.8, 0, [c * .9 for c in MASONRY], 1.)
voussoirs(stones, (-3.3, LOOK - 3.6, 9.7), V((0, 0, 1)), 2.4, .6, .5, MASONRY, n=9); voussoirs(stones, (2.9, LOOK - 3.6, 9.7), V((0, 0, 1)), 2.4, .6, .5, MASONRY, n=9)
for x, z, top in ((.5, 23.5, 12.6), (.6, 31.6, 8.4), (.7, 38.4, 10.6)):
    top = min(top, roof_at(x, z) - .3)
    foot = max(0., ground_at(x, z) - .6)
    pier(stones, x, z, foot, top, 4.6, 1.9, 0, [c * .9 for c in MASONRY], 1., .1)
    for s in (-1, 1):                                                   # the beginning of an arch on each side
        voussoirs(stones, (x, top - 1.8, z + s * 3.2), V((0, 0, s)), 2.2, .8, 4., MASONRY, pi, pi * random.uniform(.6, .8), n=2)
stones.rule = None
def rise(x, z):
    """Steps lie on the slopes, a little higher than the paving."""
    return path_at(x, z) + .03 * (land_at(x, z) > .1 and max(float(poly(np.array(x), np.array(z), q)) for q, _ in ROOMS.values()) < 0)
with own(219):
    broken.draw(roots, stones, rise, MASONRY[2:3] + PAVERS[2:3] + MASONRY[:1])
print("[land] walls and bridges", stones.tris())

# ---- great roots ----------------------------------------------------------------------------------------------------------------------------------------------------------------

ROOT_LINES = []
def great(nodes, lobes=6, veins=2, shoots=5, wraps=2, bloomed=1., torn=None, **kw):
    """torn: from where to where, as shares of its length, a piece is missing."""
    ROOT_LINES.append(smoothed(nodes, 4.))
    into = roots
    if torn:
        fine = smoothed(nodes, .5)
        run_ = np.cumsum([0] + [np.linalg.norm((q - p)[:3]) for p, q in zip(fine, fine[1:])])
        at = lambda t: V([float(np.interp(t * run_[-1], run_, fine[:, i])) for i in range(4)][:3])
        a, b = at(torn[0]), at(torn[1])
        thick = [float(np.interp(t * run_[-1], run_, fine[:, 3])) for t in torn]
        into = Severed(roots, a, b, max(thick))
        with own(len(ROOT_LINES) + 400):
            for p, q, r in ((a, at(torn[0] - .01), thick[0]), (b, at(torn[1] + .01), thick[1])):
                frayed(roots, p, p - q, r)
    tips, backs = root(into, nodes, lobes=lobes, veins=veins, shoots=shoots, wraps=wraps, **kw)
    r = max(q[3] for q in nodes)
    for p in tips + backs:
        if random.random() < bloomed and p.y > .4:
            size = clamp(r * random.uniform(.24, .5), .5, 2.4)
            if low_enough(p.x, p.z, p.y + size, size) and inside_at(p.x, p.z) < -size - .2:
                bloom(plants, p, size, 4 if math.hypot(p.x, p.z - 80) > 110 else 7)
great([(-70, 0, 300, 23), (-62, 44, 300, 18), (-57, 90, 304, 15), (-53, 140, 310, 14), (-44, 205, 318, 15), (-20, 290, 326, 20), (-50, 380, 340, 26)], 9, 5, 0, 7)
great([(72, 0, 298, 21), (60, 40, 301, 17), (60, 88, 306, 14), (56, 138, 312, 14), (47, 205, 318, 15), (20, 290, 326, 20), (56, 380, 340, 26)], 9, 5, 0, 7)
great([(-50, 118, 306, 8), (-84, 128, 280, 6.5), (-112, 104, 240, 6), (-126, 84, 196, 6), (-150, 80, 150, 7)], 6, 3, 6, 3)
great([(52, 112, 308, 8), (88, 126, 282, 6.5), (118, 98, 238, 6), (132, 88, 190, 6), (156, 84, 140, 7)], 6, 3, 6, 3)
great([(-38, 4, 292, 9), (-54, 33, 266, 7), (-78, 26, 234, 6.4), (-97, 30, 194, 6), (-110, 46, 152, 6), (-126, 72, 104, 6)], 6, 3, 8, 3, torn=(.3, .37))
great([(42, 4, 292, 9), (56, 36, 264, 7), (80, 28, 230, 6.4), (92, 12, 194, 6), (80, -3, 166, 5.6), (74, -3, 152, 5.4), (84, 16, 130, 5.4), (106, 34, 112, 5.6), (130, 52, 92, 6)], 6, 3, 8, 3, torn=(.42, .5))
great([(-130, 46, 70, 5.4), (-102, 28, 78, 5), (-81, 14, 93, 4.6), (-66, 2, 108, 4.2), (-58, -4, 118, 4)], 6, 3, 7, 3, torn=(.5, .62))
great([(126, 36, 56, 5.2), (102, 25, 70, 5), (84, 15, 91, 4.6), (72, 5, 108, 4.2), (63, -4, 120, 4)], 6, 3, 7, 3, torn=(.46, .6))
great([(-54, 8, 286, 5), (-38, 22, 266, 4), (-41, 10, 244, 3.4), (-47, -3, 232, 3)], 5, 2, 4, 2)
great([(54, 8, 286, 5), (37, 22, 266, 4), (42, 9, 246, 3.4), (47, -3, 234, 3)], 5, 2, 4, 2)
great([(8, 16, -49, 6), (-4, 19.4, -45, 5), (-18, 29, -35, 5), (-32, 31, -24, 4.6), (-56, 25, -8, 4.4), (-84, 25, 12, 4.4), (-122, 32, 30, 5)], 6, 2, 9, 3, torn=(.52, .6))
great([(9, 14, -48, 5), (20, 23, -39, 4.6), (31, 28, -28, 4.4), (46, 22, -10, 4), (62, 18, 14, 3.8), (78, 23, 34, 3.8), (122, 36, 40, 5)], 6, 2, 9, 3)
great([(29, 27, -30, 3), (29, 22, -14, 2.8), (27, 17, 2, 2.6), (24, 14.4, 13, 2.4), (22, 9.8, 24, 2.2), (15, 2, 33, 2), (12, -3, 38, 1.8)], 5, 2, 7, 3, torn=(.44, .58))
# The mouth of the hollow root in which the way begins.
great([(-10, 17, -48, 3.4), (-7, 21, -36, 2.8), (-8.4, 20.4, -26, 2.3), (-13, 17.6, -14, 1.8), (-20, 13, -8, 1.4)], 5, 1, 0, 3, step=1.)
great([(18, 17, -48, 3.4), (15.4, 21.6, -36, 2.8), (15.6, 20.2, -26, 2.3), (18, 16.6, -14, 1.8), (22, 12, -5, 1.4)], 5, 1, 0, 3, step=1.)
# Roots that grip the bluff: each finds its own way down from an edge.
def grip(x, z, r, far_=14):
    nodes = []
    for k in range(far_):
        y = max(ground_at(x, z), -.2)
        nodes.append((x, y + r * .25, z, r * (1 - k / far_) ** .8 + .04))
        g = V((ground_at(x + .5, z) - ground_at(x - .5, z), 0, ground_at(x, z + .5) - ground_at(x, z - .5)))
        if g.length < .15 or y < .05:
            break
        g.normalize()
        turn = random.uniform(-.7, .7)
        g = V((g.x * cos(turn) - g.z * sin(turn), 0, g.x * sin(turn) + g.z * cos(turn)))
        x, z = x - g.x * .95, z - g.z * .95
        if inside_at(x, z) > -r - .2:
            break
    if len(nodes) > 4 and all(low_enough(q[0], q[2], q[1] + r) for q in nodes[::2]):
        root(roots, nodes, lobes=3, twist=.2, veins=1 if r > .45 else 0, shoots=2)
        return 1
    return 0
many, tries = 0, 0
while many < 64 and tries < 5000:
    tries += 1
    x, z = random.uniform(-72, 62), random.uniform(-26, 70)
    if -7 < inside_at(x, z) < -.7 and ground_at(x, z) > 2.5 and (abs(ground_at(x + 1.2, z) - ground_at(x - 1.2, z)) > 1.6 or abs(ground_at(x, z + 1.2) - ground_at(x, z - 1.2)) > 1.6):
        many += grip(x, z, random.choice((.25, .3, .4, .55, .8)))
# The garden has grown over its edge: roots and flowers hang from it down to the water.
q = ROOMS["garden"][0]
for k in range(30):
    a = random.randrange(len(q)); t = random.random()
    x, z = q[a][0] + (q[(a + 1) % len(q)][0] - q[a][0]) * t, q[a][1] + (q[(a + 1) % len(q)][1] - q[a][1]) * t
    ox, oz = outward(x, z)
    if other_at(x + ox, z + oz) > -.8:
        continue
    long, r = random.uniform(2.5, 7), random.uniform(.12, .42)
    root(roots, [(x - ox * 1.2, GARDEN - .15, z - oz * 1.2, r * .8), (x + ox * .3, GARDEN + .05, z + oz * .3, r), (x + ox * 1.1, GARDEN - 1.1, z + oz * 1.1, r * .9), (x + ox * 1.3 + random.uniform(-.6, .6), GARDEN - long * .6, z + oz * 1.3, r * .6), (x + ox * 1. + random.uniform(-1, 1), max(-.1, GARDEN - long), z + oz * 1.1, .05)], lobes=3, veins=k % 3 == 0, step=.5)
    if k % 2 == 0 and low_enough(x + ox * .9, z + oz * .9, GARDEN + .2, .4):
        bloom(plants, (x + ox * .9, GARDEN - .3, z + oz * .9), random.uniform(.45, .8), 6)
for k in range(34):                                                     # the rock it stands on
    a = 2 * pi * k / 34
    x, z = 2.6 + cos(a) * 8., 87.2 + sin(a) * 7.
    ox, oz = outward(x, z)
    d = -land_at(x, z)
    x, z = x + ox * (.9 - d), z + oz * (.9 - d)
    for y in (.9, 3., 4.9, 6.2):
        if other_at(x, z) > -.6:
            continue
        rock((x + ox * random.uniform(-.3, .5), y + random.uniform(-.5, .5), z + oz * random.uniform(-.3, .5)), (random.uniform(1.8, 3.2), random.uniform(1.6, 2.6) if y < 6 else .9, 2.2 if y < 6 else 1.6), degrees(math.atan2(ox, oz)) + random.uniform(-12, 12), random.uniform(-6, 6) * (y < 6), random.uniform(-6, 6) * (y < 6), n=14)
print("[land] roots", roots.tris(), "plants", plants.tris())

# ---- blossom, trees, grass ----------------------------------------------------------------------------------------------------------------------------------------------------------

def clear(x, z, top, r):
    return inside_at(x, z) < -r and low_enough(x, z, top, r)
trees, grown, tries = 0, [], 0
while len(grown) < 20 and tries < 9000:
    tries += 1
    x, z, tall = random.uniform(-74, 66), random.uniform(-26, 68), random.uniform(2.8, 5.4)
    y = ground_at(x, z)
    if y > 1.5 and -24 < inside_at(x, z) < -tall * .4 - .6 and all(math.hypot(x - a, z - b) > 7.5 for a, b in grown) and low_enough(x, z - .4, y + tall * 1.08, tall * .3) and not clad(x, z, 2) and max(abs(ground_at(x + 1, z) - y), abs(ground_at(x, z + 1) - y)) < 1.2:
        blossom_tree(roots, plants, (x, y, z), tall); grown.append((x, z))
for x, z, tall in ((-13.6, -16, 6), (12.5, -14, 6.5), (13.4, 1.6, 5.5), (-64.6, 24, 6), (-63.6, 38, 5), (-25, -9.6, 6), (-22, 12, 4.5), (-52, 11, 5.6), (47.6, 48.4, 5), (28, 41, 5.4), (17, -2, 5), (40, 30, 6), (-66, 12, 7), (58, 46, 6), (-70, 48, 6), (-10.6, 15.6, 4)):
    y = ground_at(x, z)
    if y > 1 and clear(x, z, y + tall * .5, 1.) and low_enough(x, z - .5, y + tall * 1.05, tall * .3):
        blossom_tree(roots, plants, (x, y, z), tall); trees += 1
blossom_tree(roots, plants, (-4.6, GARDEN - .1, 91.6), 3.4) if low_enough(-4.6, 91.6, GARDEN + 3.4, 1.) else None
for k in range(260):
    x, z = random.uniform(-74, 64), random.uniform(-32, 72)
    y, r = ground_at(x, z), random.uniform(.35, .95)
    if y > .8 and -16 < inside_at(x, z) < -r - .15 and low_enough(x, z, y + r, r) and max(abs(ground_at(x + .6, z) - y), abs(ground_at(x, z + .6) - y)) < .5 and not clad(x, z, .6) and noise.noise(V((x * .09, 3, z * .09))) > -.12:
        bloom(plants, (x, y + r * .2, z), r, 6)
thin = lambda left: lambda low, high: True if luck(low) < left else None  # so much of what grew there is left
plants.rule = thin(.5)
for k in range(1500):                                                   # dead cushions, and stones between them: nothing lies there like a cloth
    x, z = random.uniform(-74, 64), random.uniform(-32, 72)
    y, r = ground_at(x, z), random.uniform(.14, .42)
    if y < .6 or not -18 < inside_at(x, z) < -r - .1 or not low_enough(x, z, y + r * .9, r) or clad(x, z, .6) or max(abs(ground_at(x + .5, z) - y), abs(ground_at(x, z + .5) - y)) > .4:
        continue
    if noise.noise(V((x * .12, 13, z * .12))) > .02:
        puff(plants, (x, y + r * .15, z), r, random.choice((HEATH, HEATH_LIT, HEATH_DARK, DRY, ASH[2])), .6)
    elif k % 2:
        w = random.uniform(.6, 1.7)
        stone(stones, (x, y + .06, z), (w, .34, w * random.uniform(.6, .9)), random.uniform(0, 90), pitch=random.uniform(-9, 9), roll=random.uniform(-9, 9), rough=.06, chips=2, tint=random.choice(MASONRY) * .92, bevel=.05)
plants.rule = None
for k in range(46):                                                     # dry stalks along the garden's edge, where the flowers were
    q = ROOMS["garden"][0]
    a, t = random.randrange(len(q)), random.random()
    x, z = q[a][0] + (q[(a + 1) % len(q)][0] - q[a][0]) * t, q[a][1] + (q[(a + 1) % len(q)][1] - q[a][1]) * t
    if deck_at(x, z) < -.7 and low_enough(x, z, GARDEN + .4, .2):
        bloom(plants, (x, GARDEN + .02, z), random.uniform(.25, .5), 5)
plants.rule = thin(.42)
for k in range(3400):
    x, z = random.uniform(-74, 64), random.uniform(-32, 72)
    if ground_at(x, z) > .6 and inside_at(x, z) < -.1 and noise.noise(V((x * .16, 5, z * .16))) > .02 and low_enough(x, z, ground_at(x, z) + .5):
        tuft(plants, (x, ground_at(x, z) - .05, z), random.uniform(.25, .55), 3, (DRY_DARK, ASH[2]))
for k in range(420):                                                    # tufts and flowers between the garden's stones
    x, z = random.uniform(-6, 12), random.uniform(80, 95)
    if land_at(x, z) > .3:
        tuft(plants, (x, GARDEN - .03, z), random.uniform(.16, .34), 5, (DRY_DARK, ASH[2]))
        if k % 5 == 0:
            flower(Void(), (x, GARDEN + .08, z), .13, UP, random.choice(PETALS), .3)
# Fallen petals, turned to ash: a few at the edges.
plants.rule = thin(.3)
for k in range(5200):
    i = random.randrange(len(EDGE))
    p, inn = EDGE[i][0], abs(random.gauss(0, 1.5)) + .1
    ox, oz = random.uniform(-1, 1) * inn, random.uniform(-1, 1) * inn
    x, z = p[0] + ox, p[1] + oz
    if inside_at(x, z) < .1 or z > 100 or noise.noise(V((x * .3, 1, z * .3))) < -.1:
        continue
    a = random.uniform(0, 6.3)
    leaf(plants, V((x, path_at(x, z) + .045, z)), V((cos(a), random.uniform(-.15, .15), sin(a))), V((-sin(a), random.uniform(-.15, .15), cos(a))), random.uniform(.05, .11), .55, random.choice(ASH))
plants.rule = None
print("[land] trees", trees + len(grown), "plants", plants.tris())

# ---- the dark arch over the first look, and what tells of that night ---------------------------------------------------------------------------------------------------------------------------

def wire(m, pts, wide=.17, knots=(), out=V((0, 0, -1)), glow=True):
    """A flat band of gold on a wall, with ring knots where it turns."""
    for a, b in zip(pts, pts[1:]):
        a, b = V(a), V(b)
        d = (b - a).normalized()
        n = d.cross(out).normalized() * wide / 2
        ends = [a - d * wide * .5 - n, a - d * wide * .5 + n, b + d * wide * .5 + n, b + d * wide * .5 - n]
        s = Sheets()
        s.face([p + out * .07 for p in ends], out, FLOW * .92)
        for p, q in zip(ends, ends[1:] + ends[:1]):
            s.face([p, q, q + out * .07, p + out * .07], (p + q) / 2 - (a + b) / 2, GILT_DEEP)
        base = len(s.p)
        m.add(s.p, s.f, s.c, [(1. if glow and i < 4 else 0., 0.) for i in range(base)])
    for i in knots:
        c = V(pts[i])
        u = V((1, 0, 0)) if abs(out.z) > .5 else V((0, 0, 1))
        ring = lambda r, e: [c + (u * cos(t) + UP.cross(u).cross(u) * -sin(t)) * r + out * e for t in np.linspace(0, 2 * pi, 13)] if abs(out.y) < .5 else [c + (V((1, 0, 0)) * cos(t) + V((0, 0, 1)) * sin(t)) * r + out * e for t in np.linspace(0, 2 * pi, 13)]
        rows = [ring(wide * 1.7, .02), ring(wide * 1.55, .11), ring(wide * .85, .11), ring(wide * .75, .03)]
        sheet(m, rows, lambda p: FLOW * .9, lambda q: out + (q - c) * .2)
        s = Sheets(); s.face(ring(wide * .8, .04)[:-1], out, DEEP_); s.into(m)

BASE = [c * .8 for c in GLOOM]
for x, tall, wide in ((-13.6, 12.4, 3.2), (-6.2, 7.2, 2.8)):
    foot = ground_at(x, 8.) - 1.2
    pier(stones, x, 8., foot, LOOK + .9, wide + .8, 3.8, 0, BASE, 1.05)
    pier(stones, x, 8., LOOK + .9, LOOK + tall, wide, 3., 0, GLOOM, 1.05)
    box(stones, (x, LOOK + 1., 8.), (wide + .5, .4, 3.5), tint=GLOOM[2], bevel=.06)
    if tall > 10:
        for y, w in ((tall + .2, .5), (tall + .6, .9)):
            box(stones, (x, LOOK + y, 8.), (wide + w, .42, 3. + w), tint=GLOOM[2], bevel=.06)
        drums(stones, x + 1.7, LOOK + 1.2, 6.5, .52, 10.8, GLOOM, n=10); box(stones, (x + 1.7, LOOK + 12.1, 6.5), (1.5, .4, 1.5), tint=GLOOM[2], bevel=.05)
    else:
        for k in range(4):
            stone(stones, (x + random.uniform(-1, 1), LOOK + tall + random.uniform(0, .5), 8 + random.uniform(-.8, .8)), (1.3, .9, 1.2), random.uniform(0, 90), rough=.1, chips=3, tint=random.choice(GLOOM), bevel=.06)
voussoirs(stones, (-9.9, LOOK + 13.2, 8.), V((1, 0, 0)), 3.6, 1.7, 2.8, GLOOM, pi * .34, pi, n=9, rough_=.09)
voussoirs(stones, (-9.9, LOOK + 13.2, 7.9), V((1, 0, 0)), 5.3, .5, 3.2, [GLOOM[2]], pi * .42, pi, n=9)
f = 6.42
for pts, knots in (([(-14.7, LOOK + 1.4, f), (-14.7, LOOK + 4.4, f), (-13.7, LOOK + 5.4, f), (-13.7, LOOK + 8.2, f), (-14.6, LOOK + 9.1, f), (-14.6, LOOK + 12, f)], (1, 4)), ([(-13., LOOK + 1.6, f), (-13., LOOK + 7., f), (-13.7, LOOK + 7.7, f)], (0,)),
                   ([(-14.7, LOOK + 3., f), (-13.9, LOOK + 2.2, f), (-13.9, LOOK + 1.4, f)], ()), ([(-7.2, LOOK + 1.4, f), (-7.2, LOOK + 3.4, f), (-6.2, LOOK + 4.4, f), (-6.2, LOOK + 6.2, f)], (1,)), ([(-5.4, LOOK + 1.6, f), (-5.4, LOOK + 2.6, f), (-6.6, LOOK + 3.8, f)], (0,))):
    wire(stones, pts, .19, knots)
path = [V((-9.9 + cos(t) * 4.5, LOOK + 13.2 + sin(t) * 4.5, 6.56)) for t in np.linspace(pi, pi * .4, 9)]
wire(stones, path, .19, (4,))
for x, y, z, r in ((-16.6, 20.4, 5.6, 1.3), (-15.4, 21.6, 4.8, .9), (-9.9, 20, 9.6, 1.), (-4.4, 20.4, 8.6, .8), (-13.9, LOOK + 13.4, 6.4, .9), (-17.4, 19, 7.6, 1.5)):
    if low_enough(x, z, y + r, .6):
        bloom(plants, (x, y, z), r, 14)
plants.rule = lambda low, high: (None, lambda c: ashen(c, .9) * .8) if luck(V((round((low.x + high.x) / 2.4), 0, round((low.z + high.z) / 2.4)))) < .3 else None
for k in range(16):                                                     # of the large flowers at the foot of the arch a few are left, grey
    x, z = random.uniform(-17, -10.8), random.uniform(1.5, 6)
    y = max(ground_at(x, z), 17) + random.uniform(.5, 1.2)
    if inside_at(x, z) < -.7 and low_enough(x, z, y + .5, .4):
        big_flower(plants, (x, y, z), random.uniform(.4, .75), (random.uniform(-.5, .5), .7, -.8))
        strand(roots, [V((x, y, z)), V((x - .2, y - .5, z + .2)), V((x + .1, y - 1.6, z + .3))], .05, DRY_DARK, 4)
plants.rule = None
drums(stones, 9.4, ground_at(9.4, -5.2) - .3, -5.2, .8, 5.2, MASONRY, lying=205); drums(stones, 9.6, ground_at(9.6, 2.) - .6, 2., .75, 1.8, MASONRY)
for x, z, w in ((8., -8.4, 1.6), (10.6, -2.4, 1.2), (7.6, 4.4, 1.3), (-11.2, -8., 1.2)):
    if clear(x, z, ground_at(x, z) + 1., .7):
        stone(stones, (x, ground_at(x, z) + .25, z), (w, .9, w * .8), random.uniform(0, 90), pitch=random.uniform(-16, 16), roll=random.uniform(-16, 16), rough=.08, chips=3, tint=random.choice(MASONRY), bevel=.06)

TIMBER_, WINE, CLOTH, CLOTH_DARK = [lin(h) for h in ("6b5160", "5a4352", "7c6070")], lin("6e2f4c"), lin("7a4c86"), lin("56336a")
def torn(x, y, z, wide, tall, yaw=0., tint=CLOTH):
    """What is left of one of the king's banners: strips of different length, and his ring of gold on it."""
    right, away, phase = V((cos(radians(yaw)), 0, -sin(radians(yaw)))), V((sin(radians(yaw)), 0, cos(radians(yaw)))), random.uniform(0, 6)
    top = V((x, y, z))
    tube(stones, top - right * wide * .62, top + right * wide * .62, .055, .055, GILT, n=6, bevel=0)
    for e in (-1, 1):
        lump(stones, top + right * wide * .65 * e, .1, GILT, squash=1, n=6, bevel=0)
    strips = 6
    for k in range(strips):
        long = tall * random.choice((1, .9, .62, .45, .3)) * (1 if k not in (2, 3) else random.uniform(.8, 1.))
        rows = [[top + right * wide * ((k + e) / strips - .5) - UP * (.05 + long * v) - away * .14 * sin(phase + v * 4 + (k + e) * .8) * v for e in (0, 1)] for v in np.linspace(0, 1, 8)]
        shade = lambda p: tint.lerp(CLOTH_DARK, clamp((top.y - p.y) / tall)) * (.93 + .12 * sin(phase + (top.y - p.y) * 3 + k))
        sheet(plants, rows, shade, lambda c: -away); sheet(plants, rows, lambda p: shade(p) * .7, lambda c: away)
    ring = [top - UP * tall * .3 + (right * cos(t) + UP * sin(t)) * wide * .24 - away * .2 for t in np.linspace(.5, 2 * pi - .3, 11)]
    strand(plants, ring, .045, GILT, 4)
def standing(x, z, tall, y=None, r=.42, tint=MASONRY):
    y = ground_at(x, z) if y is None else y
    drums(stones, x, y - .3, z, r, tall + .3, tint, n=9)
# A row of columns at the square's far corner, with the banners of the feast still between them.
for (x0, z0), (x1, z1) in (((-12.9, 60.4), (-8.6, 65.9)),):
    n = 3
    for k in range(n + 1):
        x, z = x0 + (x1 - x0) * k / n, z0 + (z1 - z0) * k / n
        ox, oz = outward(x, z)
        d = land_at(x, z)
        x, z = x + ox * (d + .45), z + oz * (d + .45)
        tall = (4.4, 4.6, 4.5, 2.4)[k]
        standing(x, z, tall, KING)
        if k < 3:
            box(stones, (x, KING + tall + .1, z), (1.3, .34, 1.3), tint=MASONRY[2], bevel=.04)
        if k < 2:
            x2, z2 = x0 + (x1 - x0) * (k + 1) / n, z0 + (z1 - z0) * (k + 1) / n
            o2 = outward(x2, z2); d2 = land_at(x2, z2)
            x2, z2 = x2 + o2[0] * (d2 + .45), z2 + o2[1] * (d2 + .45)
            yaw = degrees(math.atan2(-(z2 - z), x2 - x))
            torn((x + x2) / 2, KING + 4.1, (z + z2) / 2, 1.15, 2.7, yaw)
            box(stones, ((x + x2) / 2, KING + 4.8, (z + z2) / 2), (math.hypot(x2 - x, z2 - z) + .9, .4, .9), yaw, tint=MASONRY[0], bevel=.05)
def table(x, y, z, yaw, over):
    put = frame((x, y, z), yaw, 0, over)
    top, up = [], .78 if not over else 0
    for k in range(3):
        c = put(V((0, .8, (k - 1) * .34)))
        box(stones, c, (2.7, .1, .33), yaw, tint=TIMBER_[k], roll=over, bevel=.02)
    for a in (-1, 1):
        for b in (-1, 1):
            tube(stones, put(V((a * 1.15, .02, b * .36))), put(V((a * 1.2, .78, b * .4))), .065, .055, TIMBER_[1], n=6, bevel=0)
def chair(x, y, z, yaw, over=0.):
    put = frame((x, y, z), yaw, 0, over)
    box(stones, put(V((0, .46, 0))), (.5, .08, .5), yaw, tint=TIMBER_[0], roll=over, bevel=.015); box(stones, put(V((0, .86, .24))), (.5, .74, .07), yaw, tint=TIMBER_[2], roll=over, bevel=.015)
    for a in (-1, 1):
        for b in (-1, 1):
            tube(stones, put(V((a * .2, 0, b * .2))), put(V((a * .2, .44, b * .2))), .035, .035, TIMBER_[1], n=5, bevel=0)
def goblet(x, y, z, yaw):
    put = frame((x, y + .09, z), yaw, 88, 0)
    for (r0, h0), (r1, h1) in zip(((.09, 0), (.02, .03), (.02, .13), (.08, .18)), ((.02, .03), (.02, .13), (.08, .18), (.09, .3))):
        tube(stones, put(V((0, h0, 0))), put(V((0, h1, 0))), r0, r1, GILT, n=7, bevel=0)
def dropped_lamp(x, y, z, yaw):
    put = frame((x, y + .2, z), yaw, 0, 82)
    for h in (0, .42):
        box(stones, put(V((0, h, 0))), (.32, .05, .32), yaw, tint=GILT_DEEP, roll=82, bevel=.01)
    for a in (-1, 1):
        for b in (-1, 1):
            tube(stones, put(V((a * .13, 0, b * .13))), put(V((a * .13, .42, b * .13))), .018, .018, GILT_DEEP, n=4, bevel=0)
    strand(stones, [put(V((cos(t) * .14, .45 + sin(t) * .16, 0))) for t in np.linspace(0, pi, 7)], .016, GILT_DEEP, 4)
    s = Sheets()
    s.face([V((x + .3 + cos(t) * .62 * random.uniform(.8, 1.1), y + .042, z - .2 + sin(t) * .4)) for t in np.linspace(0, 2 * pi, 13)[:-1]], UP, DEEP_); s.into(stones)
K = KING + .22
table(-9.9, K + .05, 50.6, 72, 74); chair(-10.4, K, 53.6, 30); chair(-9.7, K + .2, 55.8, 120, 86); chair(-10.6, K, 57.4, -60)
for k in range(6):
    goblet(-9.6 + random.uniform(-1, 1.), K, 52.6 + k * .9, random.uniform(0, 360))
dropped_lamp(-8.9, K, 48.6, 40)
block(-9.9, KING, 50.6, 1.7, 1.3, 2.9, 0)
table(9.6, KING + .02, 57.6, 95, 0); chair(10.7, KING, 57., 80); chair(9.4, KING + .2, 59.6, 40, 84); block(9.6, KING, 57.6, 1.3, 1., 2.8)
dropped_lamp(33.4, SPUR, 61.6, 100)
# The garden's small lamp, that burns: of the kind you know from Fenlight.
lamp_at = (-3.4, GARDEN, 90.4)
box(stones, (lamp_at[0], GARDEN + .22, lamp_at[2]), (.6, .44, .6), 20, tint=MASONRY[1], bevel=.05); block(lamp_at[0], GARDEN, lamp_at[2], .7, 1.1, .7, 20)
for a in (-1, 1):
    for b in (-1, 1):
        tube(stones, (lamp_at[0] + a * .13, GARDEN + .46, lamp_at[2] + b * .13), (lamp_at[0] + a * .13, GARDEN + .88, lamp_at[2] + b * .13), .02, .02, GILT_DEEP, n=4, bevel=0)
box(stones, (lamp_at[0], GARDEN + .92, lamp_at[2]), (.36, .07, .36), tint=GILT_DEEP, bevel=.01); lump(glows, (lamp_at[0], GARDEN + .64, lamp_at[2]), .12, WARMTH, squash=1.3, n=9, bevel=0, ao=0, jitter=0)

# ---- the town: terraces, houses now and that night, bridges between them ------------------------------------------------------------------------------------------------------------------------

def rim_point(turn, out):
    """The place at this bearing (degrees from east) that lies this far from the lake."""
    c, s = cos(radians(turn)), sin(radians(turn))
    low, high = .6, 1.8
    for _ in range(22):
        m = (low + high) / 2
        if float(shore_at(np.array(80 * c * m), np.array(143 + 118 * s * m))) < out:
            low = m
        else:
            high = m
    return V((80 * c * low, 0, 143 + 118 * s * low))
def rim_line(out, every, first=-33.5, last=213.5):
    """Places along the shore, this far from the lake and from each other."""
    pts, turn = [rim_point(first, out)], first
    while turn < last:
        turn += .4
        p = rim_point(turn, out)
        if (p - pts[-1]).length >= every:
            pts.append(p)
    return pts
FALLS = [(-8, 2.6), (24, 2.2), (152, 2.4), (189, 3.), (62, 2.4), (117, 2.6)]              # bearings of the waterfalls, and how wide
fall_at = [V((80 * cos(radians(a)), 0, 143 + 118 * sin(radians(a)))) for a, _ in FALLS]
def by_fall(p, reach):
    """Whether a place lies in a waterfall's bed: seen from the lake's middle."""
    a = degrees(math.atan2((p.z - 143) / 118, p.x / 80)) % 360
    return any(abs((a - f + 180) % 360 - 180) < (w / 2 + reach) / 1.75 for f, w in FALLS)
low_wall = 0
for out, low, high in ((.8, 0., TOWN[0]), (7.7, TOWN[0], TOWN[1]), (19.2, TOWN[1], TOWN[2]), (30.9, TOWN[2], TOWN[3])):
    pts = rim_line(out, 4.6 if low else 3.8)
    for b, a in zip(pts, pts[1:]):
        m, u, w = (a + b) / 2, (b - a).normalized(), (b - a).length
        if inside_at(m.x, m.z) > -4 or by_fall(m, .4):
            continue
        n, yaw = V((u.z, 0, -u.x)), degrees(math.atan2(-u.z, u.x))
        side = At(terrace, (0, 0, 0))
        if low:
            bay(side, a, u, w, low, high - low - .3, w * .66, (high - low) * .8, MASONRY[low_wall % 5], SHADE, deep=1.1, post=.55, steps=6)
        else:
            s = Sheets(); s.face([a, a + UP * (high - .3), b + UP * (high - .3), b], n, [MASONRY[3] * .6, MASONRY[3], MASONRY[3], MASONRY[3] * .6]); s.into(side)
        box(side, m + UP * (high - .15) - n * .25, (w + .1, .34, 1.1), yaw, tint=MASONRY[2], **plain)
        if low:
            box(side, m + UP * (high - .42) + n * .1, (w, .16, .4), yaw, tint=GILT_DEEP, **plain)
        if random.random() < .8:
            box(side, m + UP * (high + .55) + n * .02, (w, .13, .22), yaw, tint=MASONRY[0], **plain)
            for k in range(3):
                box(side, a.lerp(b, (k + .5) / 3) + UP * (high + .26) + n * .02, (.24, .5, .22), yaw, tint=MASONRY[1], **plain)
        low_wall += 1
def town_stair(turn, out, low, high):
    """A flight that runs along a terrace's wall, up to the next."""
    p, q = rim_point(turn, out - 1.1), rim_point(turn + 3.6, out - 1.1)
    u, size, yaw = (q - p).normalized(), (q - p).length, degrees(math.atan2(-(q - p).z, (q - p).x))
    n = 12
    for k in range(n):
        h = (high - low) * (k + 1) / n
        box(At(terrace, (0, 0, 0)), p + u * size * (k + .5) / n + UP * (low + h / 2), (size / n * 1.02, h, 1.9), yaw, tint=MASONRY[k % 2 * 2], **plain)
for turn in (-22, 8, 40, 74, 106, 134, 166, 203):
    town_stair(turn, 7.7, TOWN[0], TOWN[1]); town_stair(turn + 9, 19.2, TOWN[1], TOWN[2]); town_stair(turn - 7, 30.9, TOWN[2], TOWN[3])

lit = lambda: Lit(WARMTH) if (t := random.random()) < .5 else Lit(WARM_LOW) if t < .78 else NIGHTFALL
dim = lambda: NIGHTFALL.lerp(WARM_LOW, random.uniform(.15, .7))
dark = lambda: SHADE
warm = lambda c, p: V((c.x * 1.06, c.y * .98, c.z * .95))
def sunny(c, p):
    """The town as it is now: the colours have gone out of it, and its walls are streaked."""
    c = ashen(c, .6)
    return c * (1.06 - .4 * clamp(.2 + 1.3 * noise.noise(V((p.x * .45, p.y * .09, p.z * .45)))))
def through(line_, x, z, w, y0, y1):
    """Whether a great root goes through a house that would stand here."""
    return any(math.hypot(q[0] - x, q[2] - z) < q[3] + w * .5 and q[1] + q[3] > y0 and q[1] - q[3] < y1 for q in line_)
built = []
def house(kind, x, y, z, yaw, s, state):
    """Below as it was that night, above as it is now. state: how much of it is still there, 1 all of it."""
    make, w, d, h = KINDS[kind]
    here = random.getstate()
    make(At(night, (x, y, z), yaw, paint=warm, glow=windows), s, lit, dim)
    random.setstate(here)                                               # the same house: the same stones, the same bays
    if state <= 0 or any(through(q, x, z, max(w, d) * s, y, y + h * s) for q in ROOT_LINES):
        return
    chance = random.Random(int(x * 1009 + z * 9176))
    how = chance.choices(("third", "half", "split", "front", "leaning", "whole"), (30, 18, 18, 14, 13, 5))[0]
    seat, turn, full = chance.uniform(0, 99), chance.uniform(0, 2 * pi), h * s
    size, lean = max(w, d) * s, chance.uniform(.14, .38) * full
    left = dict(third=chance.uniform(.2, .36), half=chance.uniform(.4, .56), split=chance.uniform(.55, .85), front=.16, leaning=chance.uniform(.55, .8), whole=1.)[how]
    def top(a, b):
        """Up to where it still stands: jagged, and lower to one side."""
        jag = noise.noise(V((round(a / 1.3) * .9, round(b / 1.3) * .9, seat)))
        if how == "front" and b < -d * s * .5 + 1.2:                    # its face stands on alone
            return full * (.62 + .5 * noise.noise(V((round(a / 1.5) * .7, 0, seat))))
        return full * left + lean * (a * cos(turn) + b * sin(turn)) / size * 2 + 3. * s * jag
    if how == "split":                                                  # a cleft down to the ground, and the halves lean apart
        off, slant, tilt = chance.uniform(-.16, .16) * w * s, chance.uniform(-.5, .5), chance.uniform(3, 8)
        for side in (-1, 1):
            half = lambda a, b: top(a, b) if side * (a - off - slant * b - .9 * noise.noise(V((b * .8, 5, seat)))) > .3 else -1.
            random.setstate(here)
            make(At(town, (x + side * .5, y - .4, z), yaw, broken=half, paint=sunny, holes=.12, lean=(0, -side * tilt)), s, dark, dark)
    elif how == "whole":
        make(At(town, (x, y, z), yaw, paint=sunny), s, dark, dark)
    else:
        tilt = (chance.uniform(-5, 5), chance.choice((-1, 1)) * chance.uniform(6, 13)) if how == "leaning" else (0, 0)
        make(At(town, (x, y - .8 * (how == "leaning"), z), yaw, broken=top, paint=sunny, holes=.16, lean=tilt), s, dark, dark)
    if chance.random() < .3 and math.hypot(x, z - 90) < 120:            # and a piece of it that never came down
        OVER.append((x, y + full * max(.3, left) + chance.uniform(1.5, 5), z, s))
    random.setstate(here); random.random()
OVER = []
order, last, counts = [], [], {}
def choose(x, z, among):
    """Never the same house as one that stands close by."""
    taken = {k for k, a, b in built if math.hypot(a - x, b - z) < 34}
    left = [k for k in among if k not in taken] or [k for k in among if k not in [b[0] for b in built[-3:]]]
    k = min(left, key=lambda k: counts.get(k, 0) + random.random() * 1.6)
    counts[k] = counts.get(k, 0) + 1
    built.append((k, x, z))
    return k
ALL_KINDS = list(KINDS)
SMALL_KINDS = [k for k in KINDS if KINDS[k][2] < 9.5]
for out, level, among, sizes, first in ((4.3, TOWN[0], SMALL_KINDS, (.46, .56), -30), (13.6, TOWN[1], SMALL_KINDS + ["court", "rotunda", "steps"], (.72, .88), -31), (25.2, TOWN[2], ALL_KINDS, (.78, .94), -29), (39.5, TOWN[3], ALL_KINDS, (1.05, 1.45), -31)):
    turn = first
    while turn < 211:
        p = rim_point(turn, out)
        kind, s = None, random.uniform(*sizes)
        if inside_at(p.x, p.z) < -9 and not by_fall(p, 4):
            kind = choose(p.x, p.z, among)
            o = (rim_point(turn, out + 2) - p).normalized()
            w = KINDS[kind][1] * s
            house(kind, p.x, level - .05, p.z, degrees(math.atan2(o.x, o.z)) + random.uniform(-5, 5), s, random.choice((1.2, 1.2, .82, .7, .6, .5, .36)))
        step_ = (KINDS[kind][1] * s if kind else 7) + random.uniform(1.4, 4.4)
        turn += step_ / (p - V((0, 0, 143))).length * 180 / pi * (1.12 if abs(p.x) > 60 else .95)
def ruin(kind, x, z, yaw, s, state):
    """A house of the upper quarter on the bluff: so much of it is left as doesn't hide the way behind it."""
    make, w, d, h = KINDS[kind]
    w, d, h = w * s, d * s, h * s
    put = frame((x, 0, z), yaw)
    around = [put(V((a * w / 2, 0, b * d / 2))) for a in (-1, -.5, 0, .5, 1) for b in (-1, -.5, 0, .5, 1)]
    levels = [ground_at(p.x, p.z) for p in around]
    y, seat = min(levels) - .2, random.uniform(0, 99)
    if max(inside_at(p.x, p.z) for p in around) > -1. or y < 1 or max(levels) - y > 4.5 or min(roof_at(p.x, p.z) for p in around) - max(levels) < .9 or any(through(q, x, z, max(w, d), y, y + h) for q in ROOT_LINES):
        return False
    def top(a, b):
        p = put(V((a, 0, b)))
        return min(roof_at(p.x, p.z) - y - .3, h * state + 1.7 * noise.noise(V((round(a / 1.1) * .8, round(b / 1.1) * .8, seat))))
    here = random.getstate()
    make(At(night, (x, y, z), yaw, paint=warm, glow=windows), s, lit, dim); random.setstate(here)
    make(At(Void(), (x, y, z)), s, dark, dark); after = random.getstate()   # what follows takes its chances from after the dark house, whatever becomes of it
    chance = random.Random(int(x * 1009 + z * 9176))
    how, cleft = chance.choice(("low", "low", "front", "split")), chance.uniform(-.2, .2) * w
    def fallen(a, b):
        if how == "split" and abs(a - cleft - .4 * b) < .7:
            return .3
        if how == "front" and b < -d * .5 + 1.1:
            return top(a, b)
        return min(top(a, b), h * (.2 if how == "front" else .34) * state / .7 + 1.9 * noise.noise(V((round(a / 1.2) * .8, round(b / 1.2) * .8, seat + 5))))
    random.setstate(here)
    make(At(town, (x, y, z), yaw, broken=fallen, paint=lambda c, p: sunny(c, p) * .9, holes=.14), s, dark, dark)
    random.setstate(after)
    return True
stood, tries = [], 0
while len(stood) < 19 and tries < 6000:
    tries += 1
    x, z = random.uniform(-76, 68), random.uniform(-24, 62)
    if all(math.hypot(x - a, z - b) > 11.5 for a, b in stood) and ruin(ALL_KINDS[len(stood) * 4 % 11], x, z, random.uniform(-24, 24), random.uniform(.5, .74), random.uniform(.5, .9)):
        stood.append((x, z))
print("[land] ruins on the bluff", len(stood))
print("[land] houses round the lake", len(built), dict(counts))

# In the lake: above only the lowest courses are left, in the water every house stands.
EYES = [((-47.6, 24.6, 26), 0), ((-47.6, 24.6, 37), 0), ((0, 22.9, 39), 1), ((52, 17.4, 60), 1), ((52, 17.4, 70), 1), ((0, 10.9, 97), 2), ((0, 10.9, 104), 2)]
SUN_UP, SUN_WIDE = 21.5, 6.2                                            # the dark sun: how high it stands, half its width, degrees
def in_the_way(x, z, w, top):
    """From each place of work the isle must be seen in the lake, and the dark sun behind it."""
    for (ex, ey, ez), state in EYES:
        for tx, ty, tz, half in ((0, 12 - HANGS[state], 188, 26), (ex, ey - 300 * math.tan(radians(SUN_UP - SUN_WIDE)), ez + 300, 31)):
            t = (z - ez) / (tz - ez)
            if 0 < t < 1 and abs(x - ex - (tx - ex) * t) < w / 2 + half * t and -top < ey + (ty - ey) * t:
                return True
    return False
flowers_ = Module("OC_CityPlants", mats["leafy"])
def footings(x, z, w, d, yaw, town, flowers_, tall=1.):
    """Two or three courses of a house's walls over the water, a corner higher, a doorway."""
    put, high = frame((x, 0, z), yaw), random.uniform(.4, 1.1) * tall
    for (ax, az), (bx, bz) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
        a, b = put(V((ax * w / 2, 0, az * d / 2))), put(V((bx * w / 2, 0, bz * d / 2)))
        size, u = (b - a).length, (b - a).normalized()
        run, turn = 0., degrees(math.atan2(-u.z, u.x))
        while run < size - .4:
            long = min(random.uniform(1.4, 2.8), size - run)
            p = a + u * (run + long / 2)
            y, top = 0., high * (1.2 + 1.1 * noise.noise(V((p.x * .35, 2, p.z * .35)))) + (1.6 if min(run, size - run) < 1. and random.random() < .4 else 0)
            top = min(top, roof_at(p.x, p.z) - .15)
            while y < top - .15:
                stone(town, (p.x, y + .3, p.z), (long * .985, .59, .72), turn + random.uniform(-.8, .8), rough=.03, chips=random.choice((0, 1, 1)), tint=random.choice(WALLS), bevel=.04, ao=.12)
                y += .6
            run += long
        c = a.lerp(b, random.random())
        if random.random() < .4 and low_enough(c.x, c.z, 1.6, .7):
            bloom(flowers_, c + UP * .5, random.uniform(.5, 1.), 6)
placed, tries = [], 0
while len(placed) < 66 and tries < 24000:
    tries += 1
    x, z, s = random.uniform(-68, 68), random.uniform(68, 246), random.uniform(.56, .84)
    kind = random.choice(ALL_KINDS)
    _, w, d, h = KINDS[kind]
    w, d, h, wide = w * s, d * s, h * s, max(w, d) * s
    if float(shore_at(np.array(x), np.array(z))) > -wide * .6 - 2 or inside_at(x, z) > -(wide * .62 + 1.6) or any(math.hypot(x - p, z - q) < (wide + r) * .55 + 1.6 for p, q, r in placed):
        continue
    if poly(np.array(x), np.array(z), ISLE_RIM) > -wide * .6 - 3 or in_the_way(x, z, wide, h * 1.05) or any(k == kind and math.hypot(a - x, b - z) < 24 for k, a, b in built):
        continue
    if any(q[1] - q[3] < 5 and math.hypot(q[0] - x, q[2] - z) < q[3] + wide * .5 for line_ in ROOT_LINES for q in line_):
        continue
    placed.append((x, z, wide)); built.append((kind, x, z)); counts[kind] = counts.get(kind, 0) + 1
    yaw = random.uniform(-24, 24)
    house(kind, x, 0, z, yaw, s, 0)
    if math.hypot(x, z - 110) < 95:
        footings(x, z, w, d, yaw, Void(), Void())
        with own(len(placed) + 7000):
            footings(x, z, w, d, yaw, town, flowers_, random.choice((1.4, 2.6, 4.2)))
print("[land] houses in the lake", len(placed), "kinds", dict(counts))
with own(7999):
    bloom(flowers_, V((31, .3, 71)), .7, 6)
print("[land] town", town.tris(), "night", night.tris(), "windows", windows.tris())

# ---- what never came down: it hangs as it hung when the crown broke, thicker towards the hall -------------------------------------------------------

SLABS, UNDER = PAVERS[:3] + MASONRY[:3], [c * .8 for c in CRAG_]
HANGING = []
def hangs_free(x, z, foot, top, r, beside=2.6):
    """Far enough beside the ways or below them that nobody takes it for footing, before nobody, and not stuck in anything."""
    gap, y = -inside_at(x, z) - r, path_at(x, z)
    if gap < .5 or not (top < y - 1.8 or gap > beside) or foot < .5 or foot < ground_at(x, z) + .4 or float(on_pans(x, z)[0]) > -r - 1.6:
        return False
    if any(math.hypot(x - a, z - b) < (r + q) * 1.1 and abs((foot + top) / 2 - c) < r + q for a, b, c, q in HANGING) or not low_enough(x, z, top, r):
        return False
    return not any(through(line_, x, z, r * 2, foot, top) for line_ in ROOT_LINES) and not (r > .9 and in_the_way(x, z, r * 2, top))
def hang(x, y, z, size, kind):
    r = size * (.62 if kind != "drums" else 1.1)
    if not hangs_free(x, z, y - r, y + r, r):
        return 0
    HANGING.append((x, z, y, r))
    if kind == "floor":
        chunk(town, (x, y, z), (size, .34 + .1 * size, size * random.uniform(.6, .9)), SLABS, UNDER)
    elif kind == "stone":
        stone(town, (x, y, z), (size, size * random.uniform(.4, .6), size * random.uniform(.5, .8)), random.uniform(0, 360), pitch=random.uniform(-40, 40), roll=random.uniform(-40, 40), rough=.07, chips=3, tint=random.choice(MASONRY), bevel=.05)
    elif kind == "drums":
        loose_drums(town, (x, y - size * .8, z), size * .32, 3, (random.uniform(-.8, .8), 1, random.uniform(-.5, .5)), MASONRY)
    else:
        a = random.uniform(-.6, .6)
        loose_arch(town, (x, y - size * .6, z), (cos(a), 0, sin(a)), size, .55, .8, MASONRY, random.uniform(0, .6), random.uniform(2., 3.), 5)
    if random.random() < .6:
        splinters(town, (x, y, z), size * 1.5, 4, SLABS, .1 + .07 * size)
    return 1
def away(x, z):
    d = .5
    a, b = inside_at(x + d, z) - inside_at(x - d, z), inside_at(x, z + d) - inside_at(x, z - d)
    size = math.hypot(a, b) or 1
    return -a / size, -b / size
def never_landed():
    for k in range(9):                                                  # the bridge goes on in pieces, down towards its next pier
        hang(.4 + random.uniform(-2.4, 2.4), LOOK - 3. - .75 * k + random.uniform(-.5, .5), 18.6 + 1.9 * k, random.uniform(1.1, 2.1), "floor" if k % 3 else "stone")
    for k in range(60):                                                 # and the terrace along the line where it broke off
        t = random.random()
        hang(-36.4 + 1.6 * t + abs(random.gauss(0, 5)), SCALES - random.uniform(1., 8.), 22 + 20 * t, random.uniform(.8, 2.6), random.choice(("floor", "floor", "stone")))
        if len(HANGING) > 24:
            break
    tries = 0
    while len(HANGING) < 400 and tries < 30000:
        tries += 1
        p = EDGE[random.randrange(len(EDGE))][0]
        if p[1] > 176 or random.random() > .16 + .84 * harm(p[1]) ** 1.5:
            continue
        ox, oz = away(*p)
        far = 1.2 + abs(random.gauss(0, 4.6))
        x, z = p[0] + ox * far + random.uniform(-1, 1), p[1] + oz * far + random.uniform(-1, 1)
        y = path_at(*p) + (random.uniform(-8, -1.6) if random.random() < .62 else random.uniform(-1.6, 4.6))
        hang(x, y, z, random.uniform(.6, 1.5) if random.random() < .5 else random.uniform(1.5, 3.), random.choice(("floor", "floor", "stone", "stone", "drums", "arch") if far > 3 else ("floor", "stone")))
    for x, y, z, s in OVER:                                             # pieces of the houses, over what is left of them
        m = At(town, (x, y, z), random.uniform(-40, 40), broken=lambda a, b: 1e9, paint=sunny, lean=(random.uniform(-30, 30), random.uniform(-35, 35)))
        w, h = random.uniform(2.6, 4.4) * s, random.uniform(2.6, 4) * s
        bay(m, V((-w / 2, 0, 0)), V((1, 0, 0)), w, -h / 2, h, w * .5, h * .7, random.choice(WALLS), None, deep=.5, steps=4)
        for _ in range(3):
            stone(town, (x + random.uniform(-3, 3), y + random.uniform(-2, 2.6), z + random.uniform(-3, 3)), (random.uniform(.6, 1.6), random.uniform(.5, .9), random.uniform(.5, 1.2)), random.uniform(0, 360), pitch=random.uniform(-40, 40), roll=random.uniform(-40, 40), chips=2, tint=random.choice(MASONRY), bevel=0)
with own(9001):
    never_landed()
print("[land] pieces in the air", len(HANGING), "over houses", len(OVER), "town", town.tris())

def aqueduct(a, b, y, stop, wide=5., every=9.4, small=True):
    """A bridge of the town toward the crown, on tall arches with a row of small ones above. Now it breaks off; that night it arrived."""
    a, b = V((a[0], 0, a[1])), V((b[0], 0, b[1]))
    count, u = round((b - a).length / every), (b - a).normalized()
    size, east = (b - a).length / count, u.x > 0
    last_ = int(round(count * stop))
    def gone(x, z):
        """Some of its arches have fallen, others are bitten into."""
        i = int(((x - a.x) * u.x + (z - a.z) * u.z) // size)
        bite = 2.2 * noise.noise(V((round(x / 1.6) * .7, y, round(z / 1.6) * .7)))
        k = luck(V((round(a.x), i, round(a.z))))
        return 1e9 if i >= last_ - 1 or k > .62 else y * (.3 + .5 * k) + bite * 1.6 if k < .26 else y + .5 + bite
    for m, n_, whole in ((At(town, (0, 0, 0), paint=sunny, broken=gone), last_, False), (At(night, (0, 0, 0), paint=warm), count, True)):
        for i in range(n_):
            p, q = a + u * size * i, a + u * size * (i + 1)
            o, v = (p, u) if east else (q, -u)
            n = V((v.z, 0, -v.x))
            o = o + n * wide / 2
            foot = 0. if whole else max(0., min(ground_at(p.x, p.z), ground_at(q.x, q.z)) - .5)
            upper = 2.6 if small else .4
            bay(m, o, v, size, foot, y - upper - foot, size * .72, (y - upper - foot) * .93, WALLS[i % 5], None, deep=wide, steps=9, post=.0)
            if small:
                for k in range(4):
                    bay(m, o + v * size * k / 4, v, size / 4, y - upper + .3, upper - .6, size / 4 * .56, 1.6, WALLS[(i + 2) % 5], SHADE, deep=.5, steps=4)
            mid, yaw = (p + q) / 2, degrees(math.atan2(-v.z, v.x))
            for h, t, w2, c in ((y - upper + .12, .3, wide + .5, WALLS[2]), (y - upper + .34, .16, wide + .3, GILT), (y - .1, .5, wide + .7, WALLS[1])):
                box(m, mid + UP * h, (size, t, w2), yaw, tint=c, **plain)
            for e in (-1, 1):
                box(m, mid + UP * (y + .36) + n * e * wide / 2, (size, .5, .24), yaw, tint=WALLS[0], **plain); box(m, mid + UP * (y + .66) + n * e * wide / 2, (size, .12, .4), yaw, tint=GILT, **plain)
            turned(m, p.x + n.x * wide * .55, y + .7, p.z + n.z * wide * .55, [(.42, 0), (.3, .5), (.44, .9), (.1, 1.5), (.02, 2.6)], 6, GILT)
        if not whole:                                                   # the broken end: half an arch, stones that hang from it
            e, v = a + u * size * n_, u
            side = V((-u.z, 0, u.x))
            for k in range(9):
                long, off = random.uniform(1.4, 5.4), (k - 4) * wide / 9
                c = e + v * long / 2 + side * off
                yaw = degrees(math.atan2(-v.z, v.x))
                box(m, c + UP * (y - .5), (long, 1.5, wide / 9 * 1.02), yaw, tint=random.choice(WALLS), **plain)
                hull(m, [e + v * (long * f + g) + side * (off + h) + UP * (y - 1.2) for f in (random.random() * .7,) for g in (-.4, .4) for h in (-.3, .3)] + [e + v * long * .4 + side * off + UP * (y - random.uniform(2.6, 7.))], random.choice(WALLS), **plain)
            tip = e + UP * y, u
    return tip
AQUEDUCTS = [aqueduct(*q) for q in (((-90, 112), (-27, 182), 17, .6), ((90, 108), (27, 182), 17, .6), ((-98, 190), (-30, 202), 23, .56), ((98, 194), (30, 204), 23, .58), ((-72, 262), (-24, 236), 28, .5), ((72, 262), (24, 236), 28, .5))]
def pour(p, n, y1, wide, bow=1.2):
    """Water that falls from p to y1, out along n."""
    side, high = V((-n.z, 0, n.x)), p.y - y1
    rows = [[p + n * (.2 + bow * math.sqrt(t) * (.5 + high * .05)) - UP * high * t + side * wide / 2 * e * (1 + .25 * t) for e in np.linspace(-1, 1, 5)] for t in np.linspace(0, 1, max(5, int(high / 1.6)))]
    pts = [q for r in rows for q in r]
    uv = [(e * wide / 2, high * t) for t in np.linspace(0, 1, len(rows)) for e in np.linspace(-1, 1, 5)]
    faces, cols = [], []
    for k in range(len(rows) - 1):
        for i in range(4):
            f = [k * 5 + i, (k + 1) * 5 + i, (k + 1) * 5 + i + 1, k * 5 + i + 1]
            faces += [f, f[::-1]]; cols += [[V((clamp(.25 + .6 * (j // 5) / len(rows) + (.2 if j % 5 in (0, 4) else 0)), 1, 0)) for j in g] for g in (f, f[::-1])]
    falls.add(pts, faces, cols, uv)
    for k in range(5):                                                  # and where it lands
        a = 2 * pi * k / 5
        c = V((rows[-1][2].x + cos(a) * wide * .4, y1 + .1, rows[-1][2].z + sin(a) * wide * .4))
        lump(falls, c, wide * .3, V((1, .3, 0)), squash=.5, n=8, bevel=0, ao=0, jitter=0)
for (tip, u), w in zip(AQUEDUCTS[:4], (2.6, 2.4, 2., 2.2)):
    pour(tip + UP * .1, V((u.x, 0, u.z)), 0, w)
for a, w in FALLS:
    for out, high, low in ((30.9, TOWN[3], TOWN[2]), (19.2, TOWN[2], TOWN[1]), (7.7, TOWN[1], TOWN[0]), (.8, TOWN[0], 0.)):
        p = rim_point(a, out)
        n = (V((0, 0, 143)) - p).normalized()
        pour(p + UP * (high + .05) - n * .2, n, low + .05, w, .5)
        q = rim_point(a, out + 11 if out > 1 else 7)
        side = V((-n.z, 0, n.x)) * w / 2                               # its bed on the terrace above
        falls.add([p + side + UP * (high + .08), q + side + UP * (high + .08), q - side + UP * (high + .08), p - side + UP * (high + .08)], [[0, 1, 2, 3], [3, 2, 1, 0]], [V((.15, .6, 0))] * 2, [(w / 2, 11), (w / 2, 0), (-w / 2, 0), (-w / 2, 11)])
        for s in (-1, 1):
            m = (p + q) / 2 + side * (1 + .5 / w) * s
            box(At(terrace, (0, 0, 0)), m + UP * (high + .2), (.5, .6, (q - p).length), degrees(math.atan2((q - p).x, (q - p).z)), tint=MASONRY[2], **plain)

# ---- the scales ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

pan = piece("Pan", kind=Worn)                                                      # its floor at 0: a round square of the town, torn out with what was under it
settle(stones=pan)
split_ = Cracks(lambda x, z: PAN_R - .3 - math.hypot(x, z))
def crack_pan():
    for a, turn, wide, long in ((64, 236, .34, 17), (196, 24, .3, 12), (318, 128, .28, 11), (118, 280, .2, 8)):
        split_.run(cos(radians(a)) * (PAN_R - .5), sin(radians(a)) * (PAN_R - .5), turn, wide, long, fork=.24)
with own(906):
    crack_pan()
def worn_pan(low, high):
    q = (low + high) / 2
    d, k, dark = split_.near(q.x, q.z), luck(q), stained(q)
    if max(high.y, -low.y) > .4 or max(high.x - low.x, high.z - low.z) > 3:
        return True
    if high.y - low.y < .001:                                           # the gold in it
        return None if d < .06 or k < .16 else True
    if k < (.55 if d < .02 else .26 if d < .3 else .05):
        return None
    lean = (1.4 + 2.6 * luck(q, 1)) * (d < 1. or k > .84)
    return tipped(q, 0, lean * (1 if luck(q, 3) < .5 else -1), lean * (1 if luck(q, 4) < .5 else -1), (0, -.018 * luck(q, 6), 0)), lambda c: c * dark
pan.rule = worn_pan
ring_floor(0, 0, 0, PAN_R - .1, PAVE_KING, ((3.2, .4), (7., .45)), None)
inlaid(0, 0, 0, 3.4, .1, 2); inlaid(0, 0, 0, 7.22, .1, 2)
pan.rule = None
with own(907):
    split_.draw(pan, pan, lambda x, z: 0., PAVE_KING[:3], lift=.04)
settle(stones=stones)
turned(pan, 0, 0, 0, [(PAN_R - .02, -.12), (PAN_R - .02, -.02)], 48, MASONRY[2])
s = Sheets(); s.face([V((cos(t) * (PAN_R - .02), -.05, sin(t) * (PAN_R - .02))) for t in np.linspace(0, 2 * pi, 49)[:-1]], UP, GROUT_ * .8); s.into(pan)
prof = [(PAN_R - .02, -.02), (PAN_R + .1, -.1), (PAN_R + .1, -.34), (PAN_R - .1, -.4), (PAN_R - .1, -.7), (PAN_R + .02, -.76), (PAN_R + .02, -1.), (PAN_R * .93, -1.1)]
turned(pan, 0, 0, 0, prof[::-1], 48, lambda p: (GILT if -.68 < p.y < -.42 else MASONRY[2]) * (.8 + .3 * clamp(.5 + .5 * V((p.x, 0, p.z)).normalized().dot(SUN))))
for k in range(24):                                                     # small arches round it, under the floor's edge
    a, b = radians(15 * k), radians(15 * (k + 1))
    p, q = V((cos(a), 0, sin(a))) * PAN_R * .94, V((cos(b), 0, sin(b))) * PAN_R * .94
    bay(pan, q, (p - q).normalized(), (p - q).length, -3., 1.95, 1.6, 1.7, MASONRY[k % 5], SHADE, deep=.5, steps=5) if (p - q).normalized().z * p.x - (p - q).normalized().x * p.z > 0 else bay(pan, p, (q - p).normalized(), (p - q).length, -3., 1.95, 1.6, 1.7, MASONRY[k % 5], SHADE, deep=.5, steps=5)
turned(pan, 0, 0, 0, [(.2, -7.6), (2.4, -6.2), (5., -4.8), (7.6, -3.7), (PAN_R * .97, -3.1), (PAN_R * .97, -2.95), (PAN_R * .6, -2.94)], 24, lambda p: CRAG_[int(-p.y * 1.3) % 5] * .8)
for k in range(16):
    a, r = k * 2.4, random.uniform(2, 8.4)
    y = float(np.interp(r, [.2, 2.4, 5., 7.6, 9.7], [-7.4, -6., -4.6, -3.6, -3.]))
    hull(pan, [V((cos(a) * r + dx, y, sin(a) * r + dz)) for dx in (-.7, .7) for dz in (-.7, .7)] + [V((cos(a) * r, y - random.uniform(1.4, 2.6), sin(a) * r))], random.choice(CRAG_), bevel=0, ao=.2)
HOLDS = (0, 60, 120, 180)                                               # ropes on the far side and aside, never before the camera
for a in HOLDS:
    x, z = cos(radians(a)) * (PAN_R - .45), sin(radians(a)) * (PAN_R - .45)
    turned(pan, x, 0, z, [(.62, -.05), (.62, .1), (.46, .16), (.46, .34), (.56, .4), (.3, .52), (.02, .53)], 9, GILT)
pan_floor = piece("PanFloor", "unseen")                                 # its floor and its side: closed and convex, deep enough to be a wall when it is up
rim_ = [V((cos(a) * 10.08, 0, sin(a) * 10.08)) for a in np.linspace(0, 2 * pi, 49)[:-1]]
pan_floor.add(rim_ + [p - UP * 6.2 for p in rim_], [list(range(48))[::-1], list(range(48, 96))] + [[i, (i + 1) % 48, 48 + (i + 1) % 48, 48 + i] for i in range(48)], [WHITE] * 50)
rope_ = piece("Rope", "soft", Soft)                                     # hangs from 0 straight down, 10 m; the game turns and stretches it
root(rope_, [(0, 0, 0, .34), (.12, -2.5, .1, .3), (-.1, -5, -.08, .28), (.08, -7.5, .1, .28), (0, -10, 0, .3)], lobes=4, twist=.35, veins=1, step=.45, floor=-99)
BEAM = 27.4
for k, ((px, pz), _) in enumerate(PANS):
    put_at("Pan", px, SCALES, pz); put_at("PanFloor", px, SCALES, pz)
    top = (px, BEAM, pz + 8.6)
    for a in HOLDS:
        put_at("Rope", *top, hold=three(cos(radians(a)) * (PAN_R - .45), .4, sin(radians(a)) * (PAN_R - .45)), pan=k)
# Behind each pan a tower in ruins, and in its broken window the knot that holds the root: six strands round a heart of gold.
for k, (x, z) in enumerate(KNOTS):
    pier(stones, x - 2.9, z + 1.6, 0, SCALES + 7.6 - k, 2., 2.6, 0, MASONRY, 1.05); pier(stones, x + 2.9, z + 1.6, 0, SCALES + 4.4 + 2.6 * k, 2., 2.6, 0, MASONRY, 1.05)
    bay(stones, V((x - 1.95, 0, z + .5)), V((1, 0, 0)), 3.9, 0, SCALES + .4, 2.4, SCALES * .86, MASONRY[1], SHADE, deep=1.2, steps=7)
    box(stones, (x, SCALES + .55, z + 1.6), (4.6, .4, 2.9), tint=MASONRY[2], bevel=.05); box(stones, (x, SCALES + .8, z + 1.), (4., .12, 1.5), tint=GILT, bevel=0)
    voussoirs(stones, (x, SCALES + 5., z + 1.6), V((1, 0, 0)), 1.95, .8, 2.4, MASONRY, pi * (.55 if k == 0 else 0.), pi * (1. if k == 0 else .5), n=5)
    bloom(plants, (x - 3.4 + 7 * k, SCALES + 5.6, z + .4), 1., 10)
    root(roots, [(x - 3.4, SCALES + 9, z + 2.6, .5), (x - 3.9, SCALES + 5, z + .2, .55), (x - 3.2, SCALES + 1, z + .1, .5), (x - 3.8, SCALES - 5, z + .2, .4), (x - 3.2, 0, z + .3, .3)], lobes=3, veins=1, shoots=3, step=.6)
    put_at("KnotHeart", x, SCALES + 3.2, z + .7)
    for j in range(6):
        put_at(f"Strand{j % 3}", x, SCALES + 3.2, z + .7, 180 * (j > 2) + 14 * (j - 2.5))
heart = piece("KnotHeart", "glow")
lump(heart, (0, 0, 0), .52, FLOW, squash=1., n=16, bevel=0, ao=.1)
for j in range(3):
    m = piece(f"Strand{j}", "soft", Soft)                               # one strand of the knot: it goes round the heart, 0
    t = np.linspace(-1.25 * pi, 1.25 * pi, 13)
    tilt = radians((20, 75, -48)[j])
    nodes = []
    for a in t:
        e = abs(a) / (1.25 * pi)
        r = .82 + .12 * j + (2.2 * max(0, e - .72) / .28)
        p = V((cos(a) * r, sin(a) * r * .8, .2 * sin(a * 2)))
        nodes.append((p.x * cos(tilt) - p.y * sin(tilt), p.x * sin(tilt) + p.y * cos(tilt), p.z, .27 * (1 - .75 * max(0, e - .6) / .4)))
    root(m, nodes, lobes=3, twist=.3, veins=1, step=.24, floor=-99)

# ---- the bollard ------------------------------------------------------------------------------------------------------------------------------------------------------------------------

dr, dt = ROUND["drum"], ROUND["top"]
turned(stones, cx, 0, cz, [(dr * 1.34, 0), (dr * 1.34, .9), (dr * 1.2, 1.1), (dr * 1.2, 1.7), (dr * 1.04, 1.9), (dr * 1.04, 2.2)], 28, MASONRY[1])
turned(stones, cx, 0, cz, [(dr, 2.2), (dr, dt - 1.7)], 28, lambda p: MASONRY[int(degrees(math.atan2(p.z - cz, p.x - cx)) / 12.9 + 40) % 2 * 3] * (.75 + .3 * clamp(.5 + .5 * V((p.x - cx, 0, p.z - cz)).normalized().dot(SUN))))
turned(stones, cx, 0, cz, [(dr, dt - 1.7), (dr * 1.1, dt - 1.5), (dr * 1.1, dt - .9), (dr * 1.02, dt - .8), (dr * 1.02, dt - .6), (dr * 1.16, dt - .45), (dr * 1.16, dt - .12), (dr * 1.1, dt)], 28, lambda p: GILT if dt - 1.55 < p.y < dt - .85 else MASONRY[2])
settle(stones=stones, SNOW=EARTH)
ring_floor(cx, cz, dt - .03, dr * 1.1, PAVE_KING, ((2.6, .4),), None)
s = Sheets(); s.face([V((cx + cos(t) * dr * 1.1, dt - .08, cz + sin(t) * dr * 1.1)) for t in np.linspace(0, 2 * pi, 29)[:-1]], UP, GROUT_ * .8); s.into(stones)   # under its slabs, or one sees into the drum
for k in range(8):
    a = 2 * pi * k / 8
    turned(stones, cx + cos(a) * dr * .98, dt - .05, cz + sin(a) * dr * .98, [(.22, 0), (.22, .16), (.12, .24), (.2, .4), (.02, .62)], 6, GILT)
block(cx, 0, cz, dr * 2.3, dt + 1, dr * 2.3); PLACES["bollard"] = {"at": three(cx, RING, cz), "radius": round(dr * 1.16, 2), "top": dt}
for k in range(3):
    turn, y0 = np.linspace(0, 2 * pi, 25) + pi * .75, 2.3 + k * 1.95
    m = piece(f"Coil{k}", "soft", Soft)                                 # its own origin on the bollard's axis, at the height where it lies
    root(Shift(m, (cx, y0, cz)), [(cx + cos(a) * (dr + .95), y0 + 1.95 * i / 24, cz + sin(a) * (dr + .95), .95 * (1 if k < 2 else min(1, (25 - i) / 7))) for i, a in enumerate(turn)], lobes=5, veins=2, wraps=1, shoots=2, step=.7, twist=.2)
    put_at(f"Coil{k}", cx, y0, cz)

# ---- the hand: a drowned court, its slabs lifted by the roots ------------------------------------------------------------------------------------------------------------------------------------------

def slab(x, y, z, w, d, yaw, pitch=0., roll=0., thick=.32, tints=PAVE_KING):
    put = frame((x, y, z), yaw, pitch, roll)
    loop = [(-.5, -.5 + random.uniform(0, .2)), (-.5 + random.uniform(0, .25), .5), (.5 - random.uniform(0, .1), .5), (.5, -.5 + random.uniform(0, .25)), (.1, -.5)]
    hull(kerbs, [put(V((a * w, h, b * d))) for a, b in loop for h in (0, -thick)], random.choice(tints), bevel=.04, ao=.2, jitter=.05)
courtside = [((a[0] + b[0]) / 2, (a[1] + b[1]) / 2) for a, b in zip(COURT, COURT[1:] + COURT[:1])]
for k in range(150):                                                    # flat ones lie along the edge, just out of the water
    a = random.uniform(0, 2 * pi)
    r = random.uniform(9.4, 15.6)
    x, z = hx + cos(a) * r, hz + sin(a) * r
    e = float(poly(np.array(x), np.array(z), COURT))
    if not -.2 < e < 3.4 or deck_at(x, z) > -.6 or any(math.hypot(x - p, z - q) < (w + 1.) * .62 for p, q, w in order):
        continue
    if z > 128 and abs(x + 1) < 5:
        continue
    w = random.uniform(1.1, 2.2)
    order.append((x, z, w))
    slab(x, random.uniform(.02, .07), z, w, random.uniform(1., 1.7), degrees(a) * -1 + random.uniform(-14, 14), random.uniform(-1., 1.), random.uniform(-1., 1.))
for k in range(46):                                                     # and outside the roots have set them on edge
    a = random.uniform(0, 2 * pi)
    r = random.uniform(15.6, 21)
    x, z = hx + cos(a) * r, hz + sin(a) * r
    if inside_at(x, z) > -1.7 or abs(x) < 4.4 and z > hz or not low_enough(x, z, 1.5, .9):
        continue
    slab(x, random.uniform(.2, .8), z, random.uniform(1.4, 2.8), random.uniform(1.4, 2.4), degrees(-a) + 90 + random.uniform(-30, 30), random.uniform(12, 46) * (1 if random.random() < .8 else -1), random.uniform(-14, 14), .4)
for k, a in enumerate(FINGERS):
    d, s = V((cos(radians(a)), 0, sin(radians(a)))), V((-sin(radians(a)), 0, cos(radians(a))))
    t = .6 if d.z < 0 else .74                                          # the southern ones lie lower, so that they hide nobody
    at = lambda r, o, y: V((hx + d.x * r + s.x * o, y, hz + d.z * r + s.z * o))
    base = at(19, 1.5, 0)
    m = piece(f"Finger{k}", "soft", Soft)                               # its own origin at the root, where it comes over the rim
    nodes = [(19, 1.5, -.6, 1.6), (16.5, .8, .9, 1.45), (13.4, .3, 1., 1.2), (10.4, .9, .9, 1.02), (8.2, 1.5, .8, .86), (6.7, .5, .7, .7), (7., -.9, .7, .55), (8.3, -1.2, .8, .4), (9.3, -.6, .9, .1)]
    tips, _ = root(Shift(m, base), [(*at(r, o, y * t), w * t) for r, o, y, w in nodes], lobes=5, veins=2, wraps=1, shoots=3, step=.5, twist=.16)
    put_at(f"Finger{k}", *base)
    p = at(8.2, 0, 0)
    drums(town, p.x, 0, p.z, .72, .7, MASONRY, n=9)
    put_at("NightPillar", p.x, 0, p.z)
    put_at("NightGate", hx + cos(radians(a + 36)) * 1.9, 0, hz + sin(radians(a + 36)) * 1.9, -(a + 36), after=k)
    put_at("Ring", hx + d.x * 11.2, .05, hz + d.z * 11.2)
    hand = PLACES.setdefault("hand", {"at": three(hx, 0, hz), "well": WELL, "pillars": [], "fingers": []})
    hand["pillars"].append(three(p.x, 0, p.z)); hand["fingers"].append([[*three(*at(r, o, max(0, y * t))), round(w * t, 2)] for r, o, y, w in nodes])     # x, y, z, radius: where a closed one lies
    block(p.x, 0, p.z, 1.3, .7, 1.3, -a)
pillar = At(piece("NightPillar", "night"), (0, 0, 0), north=True)            # stands only in the lake
column(pillar, 0, 0, 0, .72, 7.4, WALLS[2], GILT, 12); turned(pillar, 0, 7.4, 0, [(1., 0), (1., .3), (.5, .5), (.7, 1.), (.1, 1.5)], 10, GILT)
gate = At(piece("NightGate", "night"), (0, 0, 0), north=True)                # only in the lake: 11.6 m along x from its hinge at 0
for x in np.arange(.2, 11.7, .95):
    tube(gate, (x, 0, 0), (x, 3.1, 0), .09, .07, GILT, n=5, **plain); tube(gate, (x, 3.1, 0), (x, 3.7, 0), .14, .01, FLOW, n=5, **plain)
for h in (.35, 1.7, 2.9):
    box(gate, (5.8, h, 0), (11.7, .14, .12), tint=GILT_DEEP, **plain)
for x in np.arange(1.15, 11, 1.9):
    strand(gate, [V((x + cos(t) * .42, 2.3 + sin(t) * .42, 0)) for t in np.linspace(0, 2 * pi, 13)], .05, FLOW, 4)
flat = piece("Ring", "gold")                                            # the ring of gold under a finger
for r0, r1, c in ((.5, .86, FLOW), (.86, .95, GILT_DEEP), (.2, .3, FLOW)):
    rows = [[V((cos(a) * r, 0, sin(a) * r)) for a in np.linspace(0, 2 * pi, 25)] for r in (r0, r1)]
    sheet(flat, rows, lambda p: c, lambda q: UP)
wrist = piece("Wrist", "soft", Soft)                                    # the fingers come out of one root, right across the way on
for k, a in enumerate(FINGERS):
    b0, far_ = a if a <= 270 else a - 360, 18.6 + .5 * k
    arc_ = np.linspace(b0, 90, max(2, int(abs(b0 - 90) / 18) + 1))
    root(Shift(wrist, (hx, 0, hz + 22)), [(hx + cos(radians(t)) * far_, -.2 + .5 * (i > 0), hz + sin(radians(t)) * far_, 1.05) for i, t in enumerate(arc_)] + [(hx, 1.2, hz + 22, 1.4)], lobes=5, veins=1, shoots=3, step=.8)
put_at("Wrist", hx, 0, hz + 22)
for k in range(12):                                                     # the well: a low sill in the water, level with the floor
    a = 2 * pi * (k + .5) / 12
    slab(hx + cos(a) * (WELL + .32), .05, hz + sin(a) * (WELL + .32), .86, .5, 90 - degrees(a), thick=.2, tints=[lin("cdb3ac"), lin("bda19f")])
# What is left of the walls round the court.
for k, a in enumerate(range(8, 360, 24)):
    x, z = hx + cos(radians(a)) * 17.6, hz + sin(radians(a)) * 17.6
    tall = min(random.uniform(1., 5.4), roof_at(x, z) - .2)
    if inside_at(x, z) > -1.4 or tall < .5 or abs(x) < 5 and z > hz:
        continue
    pier(stones, x, z, 0, tall, 1.3, 1.1, 90 - a, MASONRY, .8)

# ---- the night walk ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

glass_ = on_glass(*np.meshgrid(np.arange(-40, 40, .3), np.arange(100, 186, .3)))
for line in chains(contour(glass_, np.arange(-40, 40, .3), np.arange(100, 186, .3))):
    run, since = line, 0.
    for p, q in zip(line, line[1:]):
        since += math.hypot(q[0] - p[0], q[1] - p[1])
        if since < 1.3:
            continue
        x, z, yaw = p[0], p[1], degrees(math.atan2(-(q[1] - p[1]), q[0] - p[0]))
        since = random.uniform(-.5, .1)
        if deck_at(x, z) > -.4 or float(on_isle(x, z)[0][0]) > -.6 or poly(np.array(x), np.array(z), COURT) > -.8 or noise.noise(V((x * .3, 6, z * .3))) > .34:
            continue
        stone(kerbs, (x, random.uniform(-.06, .02), z), (random.uniform(.9, 1.4), .3, random.uniform(.4, .62)), yaw + random.uniform(-7, 7), pitch=random.uniform(-4, 4), rough=.05, chips=2, tint=random.choice(MASONRY), bevel=.04)
line, since, count = curve(NIGHT), 0., 0                                # columns and their lamps stand only in the lake; above, stumps
for p, q in zip(line, line[1:]):
    since += math.hypot(q[0] - p[0], q[1] - p[1])
    if since < 5.4:
        continue
    since, n = 0., beside_(p, q, p[3] + 1.5)
    for s in (-1, 1):
        x, z = p[0] + n.x * s, p[1] + n.z * s
        if inside_at(x, z) > -.9:
            continue
        drums(town, x, 0, z, .5, min(random.uniform(.35, 1.), max(.35, roof_at(x, z) - .1)), MASONRY, n=8)
        column(At(night, (0, 0, 0)), x, 0, z, .46, 6.4, WALLS[2], GILT, 9)
        lump(windows, (x, 5.1, z - .62), .3, WARMTH, squash=1.25, n=9, bevel=0, ao=0, jitter=0); count += 1
        PLACES.setdefault("night_lamps", []).append(three(x, 5.1, z - .62))
print("[land] stones with everything", stones.tris(), "columns of the night", count)

# ---- the isle -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

AT_ISLE = V((0, 0, MIDDLE[1]))
isle_, keel_ = piece("Isle", kind=Worn), piece("IsleKeel")                          # their origin under the hall's middle, at the lake's height
isle, keel = Shift(isle_, AT_ISLE), Shift(keel_, AT_ISLE)
isle_roots = piece("IsleRoots", "soft", Soft); keel_roots = piece("KeelRoots", "soft", Soft)
isle_plants = Shift(piece("IslePlants", "leafy", Worn), AT_ISLE)
IVORY_ROCK = [lin(h) for h in ("bdb7c7", "a29bb0", "cdc8d4", "898198")]
iso = Survey(-32, 32, 172, 254, .25)
ISO_IN, ISO_Y = on_isle(iso.x, iso.z)
ISO_TOP, ISO_DEEP = (f.reshape(iso.x.shape) for f in isle_top(iso.x.ravel(), iso.z.ravel()))
iso_in, iso_y, iso_top, iso_deep = ((lambda f: lambda x, z: iso.at(f, x, z))(f) for f in (ISO_IN, ISO_Y, ISO_TOP, ISO_DEEP))
def lay_isle():
    xs, zs = np.arange(-31, 31.1, .5), np.arange(173, 253.1, .5)
    x, z = np.meshgrid(xs, zs)
    x, z, rim = pull(x, z, .27, lambda a, b: on_isle(a, b)[0], np.ones(x.shape, bool))
    x, z, edge = pull(x, z, .27, lambda a, b: isle_top(a, b)[1], ~rim)
    y, deep = (f.reshape(x.shape) for f in isle_top(x.ravel(), z.ravel()))
    deep = np.where(edge, 0, deep)
    w = on_isle(x.ravel(), z.ravel())[0].reshape(x.shape)
    y, far_in = np.maximum(y, .02), np.clip(deep, 0, 40)
    shown = y - .075 * smooth(.02, .5, w) * np.where(z > 219, smooth(5.2, 4., x), 1.)      # what one sees lies lower than what one walks on: stones can sink into it
    low = -(1. + 1.02 * far_in ** .95 + 1.8 * rough(x, z, 5, 681) * smooth(.5, 4, far_in))
    n, wanted = len(xs), lambda k, i: 0 <= k < len(zs) - 1 and 0 <= i < len(xs) - 1 and deep[k:k + 2, i:i + 2].min() >= 0
    def tint_at(q, tone, floor):
        green = clamp(1.45 - math.hypot(x[q] - SAPLING[0], z[q] - SAPLING[1] - 2.2) / 3.4 + .7 * noise.noise(V((x[q] * .5, 1, z[q] * .5))))
        if floor:
            bare = lin("40384f").lerp(lin("6d6577"), float(smooth(4., 5.2, x[q]) * smooth(218, 220, z[q])))
            bare = bare.lerp(lin("928ba0"), float(smooth(16.2, 14.8, math.hypot(x[q] - MIDDLE[0], z[q] - MIDDLE[1]))))      # calm under the last fights
            return bare.lerp(lin("8f9a62"), green * .85) * tone               # round the young tree, and nowhere else, there is green grass
        return IVORY_ROCK[int(2 * noise.noise(V((x[q] * .2, 3, z[q] * .2))) + 6) % 4].lerp(lin("9aa56c"), green * .8) * tone
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            if not wanted(k, i):
                continue
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            up, down, seen_at = ([V((x[q], h[q], z[q])) for q in ring] for h in (y, low, shown))
            for tri in ((0, 1, 2), (0, 2, 3)) if not (rim[ring[1]] and rim[ring[3]]) else ((0, 1, 3), (1, 2, 3)):
                tone = .82 + .18 * max(0, (up[tri[1]] - up[tri[0]]).cross(up[tri[2]] - up[tri[0]]).normalized().dot(SUN))
                floor = sum(w[ring[t]] for t in tri) / 3 > -.02
                isle.add([seen_at[t] for t in tri], [[0, 1, 2]], [[tint_at(ring[t], tone, floor) for t in tri]])
                if floor:
                    isle_floor.add([up[t] - AT_ISLE for t in tri], [[0, 1, 2]], [WHITE])
            keel.add(down, [[3, 2, 1, 0]], [[IVORY_ROCK[int(-low[q] / 1.7 + noise.noise(V((x[q] * .2, 0, z[q] * .2))) * 1.5 + 8) % 4] * (1.08 - .012 * -low[q]) for q in ring][::-1]])
            for p, q, dk, di in ((0, 1, 0, -1), (1, 2, 1, 0), (2, 3, 0, 1), (3, 0, -1, 0)):
                if not wanted(k + dk, i + di):
                    keel.add([up[p], up[q], down[q], down[p]], [[3, 2, 1, 0]], [IVORY_ROCK[0]])   # looks outward; its other side is inside the rock
lay_isle()
put_at("IsleFloor", *AT_ISLE)
settle(stones=isle, inside_at=iso_in, path_at=iso_y, ground_at=iso_top, built_at=iso_in, free=lambda x, z, by=0.: True, cliffs=isle, MASON=IVORY, PAVE=HALLWAY, SNOW=lin("8a8496"), SNOW_BLUE=lin("6a6379"), rock_at=lambda x, y, z, bit=0.: IVORY_ROCK[int(y / 1.1 + 40) % 4] * (.94 + .1 * noise.noise(V((x, y, z)))))
MX, MZ = MIDDLE
def still(x, z):
    """1 inside the ring of the last two fights, 0 from the hall's rim on. The fights draw their own marks on this floor: it stays calm and
    even, and of the cracks only a few thin ones cross it. Whatever broke, broke round it."""
    return float(smooth(16.2, 14.8, math.hypot(x - MX, z - MZ)))
shattered = Cracks(lambda x, z: iso_deep(x, z) - .7)
def crack_isle():                                                       # here the crown broke: out of the hall's middle, and from the throne
    for a in (-66, 14, 82, 143, 214):                                   # five thin ones over the ring, and strong from its rim on
        a += random.uniform(-6, 6)
        shattered.run(MX + cos(radians(a)) * .1, MZ + sin(radians(a)) * .1, a, .24, 14.2, fork=.035, wander=19, least=.08)
        x, z, _ = shattered.lines[-1][-1]
        shattered.lines[-1][-1] = (x, z, .1)
        shattered.run(x, z, degrees(math.atan2(z - MZ, x - MX)), *((.36, 13, .12) if 60 < a < 100 else (random.uniform(.5, .66), 9, .3)), wander=24, least=.07)      # not so many on the steps
    for a in (-104, -30, 48, 101, 176, 246):                            # others begin at the rim
        a += random.uniform(-7, 7)
        shattered.run(MX + cos(radians(a)) * 15.6, MZ + sin(radians(a)) * 15.6, a, *((.3, 8, .1) if 90 < a < 110 else (random.uniform(.5, .7), 9, .3)), wander=24, least=.07)
    for a, long in ((-24, 11), (-58, 15), (-97, 9), (-140, 10), (196, 8)):
        shattered.run(THRONE[0] + cos(radians(a)) * 1.4, THRONE[1] - .2 + sin(radians(a)) * 1.4, a, random.uniform(.36, .56), long, fork=.24, least=.07)
    for a in (-128, -66, 8):
        shattered.run(CROWN[0], CROWN[1] - .2, a, .36, 7, fork=.2, least=.06)
with own(903):
    crack_isle()
def slim(x, z, w):
    """No crack is wider than 0.25 m in the ring's middle and 0.12 m farther out in it."""
    r = math.hypot(x - MX, z - MZ)
    return x, z, min(w, .25 - .13 * float(smooth(1., 4.5, r)) + .8 * float(smooth(14.8, 17.2, r)))
shattered.lines = [[slim(*p) for p in line] for line in shattered.lines]; shattered.marks = None
def shaken(low, high):
    """What has become of a stone of the isle's floors."""
    q = (low + high) / 2
    x, z, k = q.x, q.z + MZ, luck(q)
    if max(high.x - low.x, high.z - low.z) > 3.6 or iso_in(x, z) < .1:
        return True
    d, quiet = shattered.near(x, z), still(x, z)
    dark = stained(V((x, 0, z)), .3 - .22 * quiet)
    shade = lambda c: c.lerp(HALL_EVEN, .62 * quiet) * dark
    if quiet > .5:                                                      # in the ring: here and there one is gone or has sunk a little
        if k < .012:
            return None
        return (tipped(q, 0, .5 * (luck(q, 3) - .5), .5 * (luck(q, 4) - .5), (0, -.022 * luck(q, 6), 0)) if luck(q, 8) < .07 else None), shade
    if k < (.66 if d < .02 else .34 if d < .35 else .05):
        return None
    if d < 1. and k < .9 or luck(q, 8) < .2:                            # sunk, and tipped
        lean = (1. + 2.4 * luck(q, 1)) / max(.8, max(high.x - low.x, high.z - low.z)) * (1.4 if d < 1. else .6)
        return tipped(q, 8 * (luck(q, 2) - .5), lean * (1 if luck(q, 3) < .5 else -1), lean * (1 if luck(q, 4) < .5 else -1), (0, .004 - .05 * luck(q, 6), 0)), lambda c: c * dark * .9
    return None, shade
def parted(low, high):
    """The gold in the isle's floors lies in pieces."""
    q = (low + high) / 2
    if math.hypot(q.x - MX, q.z) < RADIUS:                              # the hall's rings stay rings
        return None if shattered.near(q.x, q.z + MZ) < .02 else True
    return None if shattered.near(q.x, q.z + MZ) < .05 or noise.noise(V((q.x * .32, 2., q.z * .32))) > .16 else True
SNAPS = [(MX + cos(radians(a)) * (RADIUS + .95), MZ + sin(radians(a)) * (RADIUS + .95), HALL + h) for a, h in ((24, 4.7), (48, 4.), (132, 3.7), (156, 5.5))] + [(-19.6, 243, 7.4), (-5.6, 243.4, 8.6), (26.6, 218, 4.6), (5.6, 243.4, 6.4)]
VAULTS = []                                                             # the pointed arches: middle, height, half width
def snapped(low, high):
    """What has become of what stands on it: pillars broken off, and what was above still in the air over them."""
    q, size = (low + high) / 2, high - low
    x, z, k = q.x, q.z + MZ, luck(q)
    for px, pz, h in SNAPS:
        if q.y > h and math.hypot(x - px, z - pz) < 1.6:
            over, out = q.y - h, V((px, 0, pz - 208)).normalized()
            way = out * (.3 + .3 * over) + UP * (.45 + .3 * over) + V((luck(q, 1) - .5, 0, luck(q, 2) - .5)) * .7
            if not low_enough(x + way.x, z + way.z, high.y + way.y + .3, max(size) / 2 + .5):
                return None                                             # it would hang between the camera and a player
            return tipped(q, 0, (7 + 5 * over) * (luck(q, 3) - .5) * 2, (7 + 5 * over) * (luck(q, 4) - .5) * 2, way), None
    if 18.4 < math.hypot(x - MX, z - MZ) < 19.5 and high.y < HALL + .7 and size.y < 1:                 # the low wall
        i = round(degrees(math.atan2(z - MZ, x - MX)) / 12)
        t = luck(V((i, 2, 5)))
        if i % 2 and t < .5:
            return None
        lean = (3 if i % 2 == 0 else 12) * (luck(V((i, 7, 1))) - .5)
        return tipped(q, lean, 0, lean, (0, -.2 * t * (i % 2), 0)), None
    for vx, vy, vz, half in VAULTS:
        if q.y > vy and abs(z - vz) < 1.6 and abs(x - vx) < half * 2.4:
            if max(size) > 3 or k < .14:
                return None
            if k < .62:
                out = (V((x, q.y, vz)) - V((vx, vy, vz))).normalized()
                return tipped(q, 26 * (luck(q, 1) - .5), 30 * (luck(q, 2) - .5), 40 * (luck(q, 3) - .5), out * (.25 + 1.5 * luck(q, 4))), None
    return True
isle_.rule = shaken
ring_floor(MX, MZ, HALL, RADIUS - .1, HALLWAY, ((5., .55), (11.8, .6), (17., .4)), None)
isle_.rule = parted
for r in (5.1, 5.46, 11.92, 12.3, 17.2):
    n = int(r * 8)
    for i in range(n):
        a, b = 2 * pi * i / n, 2 * pi * (i + 1) / n
        if noise.noise(V((cos(a) * 2.4, r, sin(a) * 2.4))) > -.42:
            isle.add([V((MX + cos(t) * q, HALL + .04, MZ + sin(t) * q)) for q, t in ((r - .08, a), (r + .08, a), (r + .08, b), (r - .08, b))][::-1], [[0, 1, 2, 3]], [FLOW], [(1, a * r), (1, a * r), (1, b * r), (1, b * r)])
isle_.rule = shaken
road([(-20, 221), (4.6, 221), (4.6, 236), (-20, 236)], .3, (.7, 2.), -.5); road([(4.6, 221), (13, 221), (13, 236), (4.6, 236)], .3, (.5, 1.4), .1)
highland.laid.clear()
for k in range(12):                                                     # broad steps up to the choice: 0.1 m each
    z = 215.9 + k * .47
    x = -4.7
    while x < 4.6:
        w = min(random.uniform(1.2, 2.4), 4.7 - x)
        y = iso_y(x + w / 2, z + .2)
        stone(isle, (x + w / 2, y - .12, z + .23), (w * .98, .3, .5), rough=.02, chips=random.choice((0, 1)), tint=random.choice(HALLWAY), bevel=.03, ao=.2)
        x += w
for k in range(8):
    z = 176. + k * .5
    for x in (-2.2, 0, 2.2):
        stone(isle, (x, iso_y(x, z + .2) - .12, z + .23), (2.15, .3, .54), rough=.02, chips=1, tint=random.choice(HALLWAY), bevel=.03, ao=.2)
flagged = []
isle_.rule = None
with own(904):
    shattered.draw(Shift(isle_roots, AT_ISLE), isle, lambda x, z: iso_top(x, z) + .05 * (iso_in(x, z) < 0), IVORY[:3], lift=.04, calm=still)
# Everything that stands on it. Nothing stands between the camera and a floor: low in the south, tall in the north and at the sides.
def on_top(x, z, top, r=.6):
    return all(top <= roof_at(x + a, z + b) for a in (-r, 0, r) for b in (-r, 0, r)) and iso_in(x, z) < -r * .6 and iso_deep(x, z) > .5
LAMPS = []
isle_.rule = snapped
for a in range(0, 360, 12):
    c, s = cos(radians(a)), sin(radians(a))
    x, z = MX + c * (RADIUS + .95), MZ + s * (RADIUS + .95)
    tall = {24: 9., 48: 5.4, 132: 4.8, 156: 9.4}.get(a)
    if abs(x) < 6.6 and (z > MZ or abs(x) < 4.4):
        continue
    if tall:
        drums(isle, x, HALL - .9, z, .92, tall + .9, IVORY, n=12)
        box(isle, (x, HALL + .25, z), (2.5, .5, 2.5), 90 - a, tint=IVORY[1], bevel=.05); turned(isle, x, HALL + tall, z, [(.95, 0), (1.2, .3), (1.2, .5), (1.4, .6), (1.4, .85), (.02, .86)], 12, GILT)
        LAMPS.append(three(x - c * 1.25, HALL + 2.3, z - s * 1.25))
        strand(isle, [V((x - c * .9, HALL + 2.7, z - s * .9)), V((x - c * 1.2, HALL + 2.85, z - s * 1.2)), V((x - c * 1.3, HALL + 2.6, z - s * 1.3))], .04, GILT, 4)
        if a == 48:
            PLACES["hook"] = three(x - c * 1.3, HALL + 2.6, z - s * 1.3)
    else:
        if random.random() < .86:
            stone(isle, (x, HALL + .12, z), (3.7, .74, .8), 90 - a, rough=.05, chips=2, tint=random.choice(IVORY), bevel=.06); box(isle, (x, HALL + .5, z), (3.5, .1, .95), 90 - a, tint=IVORY[2], bevel=.03)
        if a % 24 == 0:
            turned(isle, x, HALL + .5, z, [(.2, 0), (.1, .08), (.12, .2), (.26, .3), (.28, .36), (.02, .34)], 8, GILT)
            LAMPS.append(three(x, HALL + .98, z))
PLACES["hall_lamps"] = LAMPS
flame = piece("Flame", "glow"); turned(flame, 0, -.12, 0, [(.01, 0), (.1, .07), (.11, .15), (.05, .3), (.005, .44)], 7, WARMTH)
for p in LAMPS:
    put_at("Flame", *p)
def palace_arch(x, z, half, spring, thick, deep, tints=IVORY, first=0., last_=pi, point=.35, y=SHELF):
    """A pointed arch of the king's hall, gold along its edge."""
    for e in (-1, 1):
        if (e < 0 and last_ < pi * .7) or (e > 0 and first > pi * .3):
            tall = spring * random.uniform(.45, .7)
        else:
            tall = spring
        pier(isle, x + e * (half + thick / 2), z, y - 1.6, y + tall, thick, deep, 0, tints, 1.1)
        box(isle, (x + e * (half + thick / 2), y + .3, z), (thick + .5, .6, deep + .5), tint=tints[1], bevel=.05)
        if tall == spring:
            box(isle, (x + e * (half + thick / 2), y + spring + .1, z), (thick + .5, .4, deep + .5), tint=GILT, bevel=.04)
            wire(isle, [(x + e * (half + thick * .5), y + .9, z - deep / 2), (x + e * (half + thick * .5), y + spring * .4, z - deep / 2), (x + e * (half + thick * .28), y + spring * .4 + thick * .24, z - deep / 2), (x + e * (half + thick * .28), y + spring * .94, z - deep / 2)], .15, (1,))
    r = half * (1 + point)                                              # two arcs that meet in a point
    VAULTS.append((x, y + spring + .4, z, half + thick))
    for e in (-1, 1):
        c = V((x - e * (r - half), y + spring + .3, z))
        top = math.acos((r - half) / (r + thick / 2))
        a0, a1 = (0, top) if e > 0 else (pi - top, pi)
        a0, a1 = max(a0, first), min(a1, last_)
        if a1 - a0 > .1:
            voussoirs(isle, c, V((1, 0, 0)), r, thick * .9, deep * .92, tints, a0, a1)
            strand(isle, [c + V((cos(t) * (r + thick), sin(t) * (r + thick), -deep * .46)) for t in np.linspace(a0, a1, 9)], .13, FLOW, 4, True)
palace_arch(-12.5, 239.6, 4.2, 7.6, 1.7, 2.2); palace_arch(12.5, 239.4, 4.2, 6.8, 1.7, 2.2, first=pi * .36)
palace_arch(-22.6, 236., 2.4, 5., 1.3, 1.8, last_=pi * .62, y=.6); palace_arch(23.4, 233., 2.4, 5.4, 1.3, 1.8, first=pi * .5, y=.6)
for x, z, r, h, fell in ((-19.6, 243, .85, 11.5, 0), (-5.6, 243.4, .9, 13., 0), (5.6, 243.4, .9, 9.6, 1), (19.4, 241.6, .85, 7., 1), (-24.6, 226, .7, 6.4, 1), (-26, 214.6, .7, 5., 1), (-24.4, 201, .7, 4., 1), (24.6, 204.6, .7, 5.4, 1), (26.6, 218, .7, 6.6, 0), (24.4, 227, .7, 3.4, 1), (22, 193, .6, 2.4, 1), (-21.8, 194, .6, 2.8, 1)):
    y = iso_top(x, z) - .4
    if on_top(x, z, y + h, r):
        drums(isle, x, y, z, r, h, IVORY, n=11); box(isle, (x, y + .4, z), (r * 2.9, .7, r * 2.9), tint=IVORY[1], bevel=.05)
        if not fell:
            turned(isle, x, y + h, z, [(r, 0), (r * 1.3, .3), (r * 1.4, .6), (r * 1.4, .9), (r * .5, 1.1), (r * .7, 1.9), (r * .1, 2.7)], 10, GILT)
for x, z, r, h, way in ((-22.4, 208, .7, 4.4, 70), (21.4, 211, .7, 5., 110), (-18.6, 220.4, .6, 2.6, 20)):
    if on_top(x, z, 2.2, r):
        drums(isle, x, iso_top(x, z) - .1, z, r, h, IVORY, lying=way, n=11)
for k in range(70):
    x, z, w = random.uniform(-28, 28), random.uniform(182, 249), random.uniform(.5, 1.5)
    y = iso_top(x, z)
    if on_top(x, z, y + w, w * .7):
        stone(isle, (x, y + w * .16, z), (w, w * .66, w * .8), random.uniform(0, 90), pitch=random.uniform(-15, 15), roll=random.uniform(-15, 15), rough=.08, chips=2, tint=random.choice(IVORY), bevel=.05)
flags = 0
for k in range(5200):                                                   # broken paving over the ground at the sides, turned with the slope
    x, z, w = random.uniform(-28, 28), random.uniform(178, 248), random.uniform(.6, 1.5)
    if iso_in(x, z) > -w * .55 or iso_deep(x, z) < .7 or x > 7 and z > 219.6 or not on_top(x, z, iso_top(x, z) + .1, .3) or any(math.hypot(x - a, z - b) < (w + c) * .52 for a, b, c in flagged):
        continue
    flagged.append((x, z, w)); flags += 1
    y = iso_top(x, z)
    stone(isle, (x, y - .05, z), (w, .26, w * random.uniform(.6, .85)), 20 + random.uniform(-7, 7), pitch=degrees(math.atan(iso_top(x, z + .4) - iso_top(x, z - .4)) * -1.1), roll=degrees(math.atan(iso_top(x + .4, z) - iso_top(x - .4, z)) * 1.1), rough=.03, chips=random.choice((0, 1, 2)), tint=random.choice(HALLWAY + IVORY[3:]), bevel=.035, ao=.15)
for x0, x1 in ((-15.4, -5.3), (5.3, 15.2)):                             # the shelf's front: cut blocks
    x = x0
    while x < x1:
        w = random.uniform(1.3, 2.3)
        z = min((z_ for z_ in np.arange(219, 226, .1) if iso_in(x + w / 2, z_) > -.35 and math.hypot(x + w / 2 - MX, z_ - MZ) > RADIUS + 1), default=None)
        if z and iso_in(x + w / 2, z - .9) < 0 and random.random() < .9:
            stone(isle, (x + w / 2, SHELF - .72, z - .1), (w * .98, 1.7, .9), random.uniform(-3, 3), rough=.04, chips=2, tint=random.choice(IVORY), bevel=.06)
        x += w
print("[land] the isle's flags", flags)
isle_.rule = None
def isle_kerb():
    """Knee-high stones just outside the unseen wall: round the rim of the choice's floor and up beside its stairs, so that one sees what
    stops one. Not along its front: the camera looks over that."""
    kept, rng = random.getstate(), random.Random(221)                  # nothing after it changes
    random.seed(221)
    shown = lambda x, z: z > 213.9 and (abs(x) > 15.6 or z > 223 or abs(x) < 6.4 and z < 220.9)
    laid = 0
    for line in chains([(a, b) for a, b in EDGE if shown((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)]):
        run = np.cumsum([0] + [math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(line, line[1:])])
        at = lambda d: (float(np.interp(d, run, [p[0] for p in line])), float(np.interp(d, run, [p[1] for p in line])))
        s = 0.
        while s < run[-1] - .3:
            size = min(rng.uniform(.95, 1.5), run[-1] - s)
            (x0, z0), (x1, z1) = at(s), at(s + size)
            s += size
            wide = math.hypot(x1 - x0, z1 - z0)
            if wide < .3 or rng.random() < .3:                          # broken in places
                continue
            x, z, n = (x0 + x1) / 2, (z0 + z1) / 2, V((z1 - z0, 0, x0 - x1)) / wide
            if iso_in(x + n.x * .3, z + n.z * .3) > iso_in(x - n.x * .3, z - n.z * .3):
                n = -n
            low, high = iso_y(x0, z0), iso_y(x1, z1)
            tall, top = rng.uniform(.66, .78), rng.uniform(.4, .52)
            stone(isle, (x + n.x * .24, (low + high) / 2 + top - tall / 2, z + n.z * .24), (wide * .97, tall, .52), degrees(math.atan2(z0 - z1, x1 - x0)) + rng.uniform(-9, 9), pitch=rng.uniform(-7, 7), roll=degrees(math.atan2(high - low, wide)) + rng.uniform(-5, 5), rough=.04, chips=rng.choice((0, 1, 2)), tint=rng.choice(IVORY), bevel=.05, ao=.15)
            laid += 1
    random.setstate(kept)
    print("[land] stones round the isle's rim", laid)
isle_kerb()
def isle_debris():
    """Round the isle too it all hangs in the air, and comes down with it."""
    hung, tries = [], 0
    while len(hung) < 74 and tries < 9000:
        tries += 1
        a = random.uniform(0, 2 * pi)
        far = random.uniform(1.6, 13)
        x, z = 0., 212.
        while iso_deep(x, z) > 0:
            x, z = x + cos(a) * .5, z + sin(a) * .5
        x, z, size = x + cos(a) * far, z + sin(a) * far, random.uniform(.7, 1.6) if random.random() < .55 else random.uniform(1.6, 3.4)
        y, r = random.uniform(1.2, 7.5) if random.random() < .75 else random.uniform(7, 16), size * .65
        if y - r < .4 or inside_at(x, z) > -r - 2.8 or not low_enough(x, z, y + r, r) or z < 181 and y < 4 or any((V((x, y, z)) - p).length < (r + q) * 1.15 for p, q in hung):
            continue
        hung.append((V((x, y, z)), r))
        kind = random.random()
        if kind < .5:
            chunk(isle, (x, y, z), (size, .36 + .1 * size, size * random.uniform(.6, .9)), HALLWAY + IVORY, IVORY_ROCK)
        elif kind < .7:
            loose_drums(isle, (x, y - size * .5, z), size * .3, 2, (random.uniform(-.8, .8), 1, random.uniform(-.5, .5)), IVORY)
        else:
            stone(isle, (x, y, z), (size, size * random.uniform(.4, .6), size * random.uniform(.5, .8)), random.uniform(0, 360), pitch=random.uniform(-40, 40), roll=random.uniform(-40, 40), rough=.07, chips=3, tint=random.choice(IVORY), bevel=.05)
        if random.random() < .5:
            splinters(isle, (x, y, z), size * 1.6, 4, IVORY, .1 + .07 * size)
    tries = 0
    while len(hung) < 118 and tries < 9000:                             # and over its broken ground, beside the hall and behind it
        tries += 1
        x, z, size = random.uniform(-26, 26), random.uniform(196, 246), random.uniform(.6, 1.9)
        y, r = iso_top(x, z) + random.uniform(1.6, 5.4), size * .65
        if inside_at(x, z) > -r - 1.5 or iso_deep(x, z) < .3 or not low_enough(x, z, y + r, r) or any((V((x, y, z)) - p).length < (r + q) * 1.15 for p, q in hung) or math.hypot(x - SAPLING[0], z - SAPLING[1] - 3) < 6 or math.hypot(x - THRONE[0], z - THRONE[1] - 5) < 6:
            continue
        hung.append((V((x, y, z)), r))
        if random.random() < .5:
            chunk(isle, (x, y, z), (size, .3 + .1 * size, size * random.uniform(.6, .9)), HALLWAY + IVORY, IVORY_ROCK if size > 1.1 else None)
        else:
            stone(isle, (x, y, z), (size, size * random.uniform(.4, .6), size * random.uniform(.5, .8)), random.uniform(0, 360), pitch=random.uniform(-40, 40), roll=random.uniform(-40, 40), rough=.07, chips=3, tint=random.choice(IVORY), bevel=.05)
        if random.random() < .5:
            splinters(isle, (x, y, z), size * 1.6, 4, IVORY, .1 + .07 * size)
    print("[land] in the air round the isle", len(hung))
with own(905):
    isle_debris()
# Hold on: the throne, whole, all gold and ivory.
tx, tz = THRONE
for k, (w, d) in enumerate(((9.4, 5.6), (7.8, 4.6), (6.2, 3.6))):
    for i in range(4):
        stone(isle, (tx - w / 2 + (i + .5) * w / 4, SHELF + .02 + .22 * k, tz + 5.6 - d / 2), (w / 4 * .99, .4, d), rough=.015, chips=1, tint=IVORY[(k + i) % 3], bevel=.03)
    box(isle, (tx, SHELF + .16 + .22 * k, tz + 5.6 - d - .02), (w, .07, .06), tint=GILT, bevel=0)
seat = SHELF + .66
box(isle, (tx, seat + .55, tz + 4.1), (3., 1.1, 2.2), tint=IVORY[1], bevel=.06); box(isle, (tx, seat + 1.2, tz + 4.), (2.7, .2, 2.2), tint=WINE, bevel=.06)
for e in (-1, 1):
    box(isle, (tx + e * 1.75, seat + 1., tz + 3.9), (.7, 2., 2.5), tint=IVORY[2], bevel=.07); turned(isle, tx + e * 1.75, seat + 2., tz + 2.9, [(.42, 0), (.34, .12), (.2, .2), (.3, .5), (.16, .72), (.02, .95)], 8, GILT)
    pier(isle, tx + e * 1.95, tz + 5.3, seat, seat + 7.4, .8, .8, 0, IVORY, 1.2); turned(isle, tx + e * 1.95, seat + 7.4, tz + 5.3, [(.6, 0), (.62, .2), (.3, .5), (.42, 1.), (.06, 2.2)], 8, GILT)
    wire(isle, [(tx + e * 1.95, seat + .6, tz + 4.86), (tx + e * 1.95, seat + 6.8, tz + 4.86)], .16, (0, 1))
hull(isle, [V((tx + e * w, seat + h, tz + 5.4 + f)) for e in (-1, 1) for f in (-.25, .25) for w, h in ((1.6, .3), (1.6, 6.8), (1., 8.4), (.02, 9.4))], IVORY[2], bevel=.06)
for c, r in ((V((tx, seat + 6.1, tz + 5.08)), .62),):                   # four petals of gold, as on the king's things
    for k in range(4):
        a = pi / 4 + k * pi / 2
        strand(isle, [c + V((cos(a) * r * .8 + cos(t) * r * .62, sin(a) * r * .8 + sin(t) * r * .62, 0)) for t in np.linspace(0, 2 * pi, 13)], .07, FLOW, 4, True)
    lump(isle, c, .22, FLOW, squash=1, n=9, bevel=0)
for k in (-.8, 0, .8):
    wire(isle, [(tx + k, seat + 1.4, tz + 5.12), (tx + k, seat + 4.8 - abs(k), tz + 5.12)], .1)
for x in (tx - 6.4, tx + 5.8):                                          # two of the king's banners, torn, beside it
    stone_y = iso_top(x, tz + 6.4)
    tube(isle, (x, stone_y - .3, tz + 6.4), (x, stone_y + 6.6, tz + 6.4), .12, .09, GILT, n=7, bevel=0)
# Let go: a young tree in open earth, and grass.
sx, sz = SAPLING
sprig = Shift(isle_roots, AT_ISLE)
root(sprig, [(sx - 5, SHELF - .2, sz + 1.4, .42), (sx - 2, SHELF + .4, sz + 3., .6), (sx + .3, SHELF + .8, sz + 3.8, .75), (sx + 3, SHELF + .45, sz + 3.2, .6), (sx + 5.4, SHELF - .3, sz + 1.6, .4)], lobes=4, veins=1, shoots=4, step=.5)
TWIG, YOUNG = lin("8a6a6c"), [lin(h) for h in ("b9cc7e", "cfdd96", "9fb769", "e9f0c4")]
trunk = [V((sx, SHELF + .5, sz + 3.6)), V((sx + .35, SHELF + 2.1, sz + 3.7)), V((sx - .1, SHELF + 3.7, sz + 3.6)), V((sx + .25, SHELF + 5.2, sz + 3.6))]
strand(isle_plants, trunk, [.24, .19, .14, .07], TWIG, 7)              # all that lives here is in OC_IslePlants, so that it alone can keep its colours
for k in range(9):
    p = trunk[1 + k % 3].lerp(trunk[min(3, 2 + k % 3)], random.random() * .8)
    a = 2.4 * k
    q = p + V((cos(a) * random.uniform(1., 1.9), random.uniform(.6, 1.3), sin(a) * random.uniform(.8, 1.4)))
    strand(isle_plants, [p, p.lerp(q, .5) + UP * .15, q], [.09, .06, .03], TWIG, 5)
    puff(isle_plants, q, random.uniform(.6, .95), random.choice(YOUNG), .7); puff(isle_plants, q + V((random.uniform(-.5, .5), .35, random.uniform(-.4, .4))), random.uniform(.4, .7), YOUNG[3], .7)
    for _ in range(4):
        d = V((random.gauss(0, 1), random.gauss(.4, .6), random.gauss(-.6, .8))).normalized()
        flower(isle_plants, q + d * .85, .16, d, lin("fdf6f8"), .3)
def grass(low, high):
    """Only round the young tree is it green."""
    q = (low + high) / 2
    d = math.hypot(q.x - sx, q.z + MZ - sz - 2.2) + 1.6 * noise.noise(V((q.x * .5, 4, q.z * .5)))
    return True if d < 4.4 else None if luck(q) < .72 or max(high.y - low.y, high.x - low.x) > .6 else (None, lambda c: ashen(c, .95) * .8)
for i in range(26):                                                     # the turf round it
    for j in range(26):
        ring = [(sx - 6.5 + (i + a) * .5, sz - 4.3 + (j + b) * .5) for a, b in ((0, 0), (0, 1), (1, 1), (1, 0))]
        near_ = [4.1 - math.hypot(x - sx, z - sz - 2.2) + 1.7 * noise.noise(V((x * .5, 4, z * .5))) for x, z in ring]
        if min(near_) > 0 and min(iso_deep(x, z) for x, z in ring) > .6:
            lying(isle_plants, [V((x, iso_top(x, z), z)) for x, z in ring], [lin("7f9250").lerp(lin("9aac62"), clamp(.5 + noise.noise(V((x * .9, 2, z * .9))))).lerp(lin("6d6a6c"), clamp(1 - n * 1.1)) for (x, z), n in zip(ring, near_)], .02)
pieces["IslePlants"].rule = grass
for k in range(520):
    x, z = random.uniform(4.6, 22), random.uniform(219, 239)
    if iso_deep(x, z) > .6 and (iso_in(x, z) < 0 or noise.noise(V((x * .5, 2, z * .5))) > -.1) and (x > 6.5 or random.random() < .3):
        tuft(isle_plants, (x, iso_top(x, z) - .04, z), random.uniform(.16, .4) if iso_in(x, z) < .3 else random.uniform(.12, .22), 4, (lin("6f8450"), YOUNG[0]))
        if k % 6 == 0:
            flower(isle_plants, (x, iso_top(x, z) + .2, z), .12, UP, lin("fdf6f8"), .3)
pieces["IslePlants"].rule = None
# Between them the stand of the crown, and what is left of the crown, a piece of its own: of nine teeth three are missing.
qx, qz = CROWN
turned(isle, qx, SHELF - .1, qz + 1., [(1.35, 0), (1.35, .3), (1.15, .36), (.8, .5), (.62, .9), (.8, 1.05), (.9, 1.2)], 16, IVORY[2]); turned(isle, qx, SHELF + 1.1, qz + 1., [(.92, 0), (.92, .1), (.5, .11), (.02, .12)], 16, GILT)
block(qx, SHELF, qz + 1., 2.4, 1.6, 2.4); block(tx, SHELF, tz + 4., 6.4, 4., 4.4); block(sx, SHELF, sz + 3.7, 1.2, 4., 1.2)
crown = piece("Crown", "gold")
for k in range(9):
    a0, a1 = 2 * pi * k / 9, 2 * pi * (k + 1) / 9
    mid = (a0 + a1) / 2
    if k in (2, 7):
        continue                                                        # the band itself is broken here
    hull(crown, [V((cos(a) * r, h, sin(a) * r)) for a in (a0, mid, a1) for r in (.84, .96) for h in (0, .3)], FLOW, bevel=.02, ao=.1)
    if k not in (2, 3, 7):
        hull(crown, [V((cos(a) * r, h, sin(a) * r)) for a, h in ((a0 + .08, .3), (a1 - .08, .3), (mid, 1.05)) for r in (.86, .95)], FLOW, bevel=.015, ao=.1); lump(crown, (cos(mid) * .92, 1.1, sin(mid) * .92), .09, WARMTH, squash=1, n=7, bevel=0, ao=0)
put_at("Crown", qx, SHELF + 1.25, qz + 1.)
# The broken ring of gold that stood behind the crown: from afar, and in the lake, the isle is known by it.
RY, RZ, RR = SHELF + 11.4, 242.6, 7.4
def driven(low, high):
    """The ring's pieces have moved apart, each as a whole."""
    q = (low + high) / 2
    if max(high - low) > 5:
        return None
    i = math.floor(degrees(math.atan2(q.y - RY, q.x - qx)) / 18)
    a, t = radians(i * 18 + 9), luck(V((i, 3, 9)))
    c, out = V((qx + cos(a) * RR, RY + sin(a) * RR, RZ - MZ)), V((cos(a), sin(a), 0))
    if t < .4:
        return True
    return tipped(c, 16 * (t - .7), 30 * (luck(V((i, 1, 2))) - .5), 26 * (luck(V((i, 5, 2))) - .5), out * (.2 + 1.5 * (t - .4))), None
isle_.rule = driven
for k in range(20):
    if k in (3, 8, 9, 14, 15, 16):
        continue
    for j in range(3):
        a0, a1 = (2 * pi * (k + (j + f) / 3) / 20 for f in (0, 1.03))
        hull(isle, [V((qx + cos(a) * r, RY + sin(a) * r, RZ + f)) for a in (a0, a1) for r in (RR, RR + (.9 if k % 4 else 1.7)) for f in (-.32, .32)], FLOW, bevel=.03, ao=0, jitter=.03)
strand(isle, [V((qx + cos(t) * (RR - .5), RY + sin(t) * (RR - .5), RZ)) for t in np.linspace(-.2 * pi, .8 * pi, 26)], .11, FLOW, 4, True)
isle_.rule = None
for t0, t1 in ((-.18, .06), (.2, .34), (.5, .72)):                      # of its inner thread too only pieces
    strand(isle, [V((qx + cos(t) * (RR - .5), RY + sin(t) * (RR - .5), RZ)) for t in np.linspace(t0 * pi, t1 * pi, 9)], .11, FLOW, 4, True)
for k, (a, r, t) in enumerate(((160, 9., 25), (176, 7.8, 70), (268, 8.4, 10), (300, 8.8, 40))):      # pieces of it still hang in the air
    p = V((qx + cos(radians(a)) * r, RY + sin(radians(a)) * r, RZ - .4))
    box(isle, p, (1.5, .55, .5), 0, tint=FLOW, roll=t, bevel=.04)
for e in (-1, 1):
    pier(isle, qx + e * 3.1, RZ, SHELF - 1, SHELF + 4.2 + e, 1.5, 1.6, 0, IVORY, 1.); box(isle, (qx + e * 3.1, SHELF + 4.4 + e, RZ), (2., .4, 2.), tint=GILT, bevel=.05)
# The crown's power flows from its stand over the floor, and out over the rim.
def flow(m, pts, wide=.16, y=.045, edge=True, at_y=None):
    """A band of gold in a floor. uv.y counts the metres from where it begins."""
    pts = [V(p) for p in pts]
    run = np.cumsum([0] + [(b - a).length for a, b in zip(pts, pts[1:])])
    left, right = [], []
    for i, p in enumerate(pts):
        d = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]
        n = V((-d.z, 0, d.x)).normalized() * wide / 2
        left.append(p + n); right.append(p - n)
    for i in range(len(pts) - 1):
        for k, h, c, u in ((1.7, y - .008, GILT_DEEP, 0.), (1., y, FLOW, 1.)) if edge else ((1., y, FLOW, 1.),):
            ring = [pts[i].lerp(left[i], k), pts[i + 1].lerp(left[i + 1], k), pts[i + 1].lerp(right[i + 1], k), pts[i].lerp(right[i], k)]
            ring = [q + UP * h for q in ring]
            f = [0, 1, 2, 3] if (ring[1] - ring[0]).cross(ring[2] - ring[0]).y > 0 else [3, 2, 1, 0]
            m.add(ring, [f], [c], [(u, run[i]), (u, run[i + 1]), (u, run[i + 1]), (u, run[i])])
def knot(m, p, r=.36, y=.055):
    for r0, r1, h, c, u in ((0., r * 1.22, 0., GILT_DEEP, 0.), (r * .62, r, .012, FLOW, 1.), (0., r * .3, .012, FLOW, 1.)):
        rows = [[V((p[0] + cos(a) * q, p[1] + y + h, p[2] + sin(a) * q)) for a in np.linspace(0, 2 * pi, 17)] for q in (r0, r1)]
        pts = [q for r_ in rows for q in r_]
        for i in range(16):
            f = [i, i + 1, 17 + i + 1, 17 + i]
            f = f if (pts[f[2]] - pts[f[1]]).cross(pts[f[3]] - pts[f[1]]).y > 0 else f[::-1]   # not from its first corner: in a disc the first two are one place
            m.add([pts[j] for j in f], [[0, 1, 2, 3]], [c], [(u, 0)] * 4)
def isle_flow(nodes, wide=.16, turns=()):
    pts = []
    for a, b in zip(nodes, nodes[1:]):
        n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / .5))
        pts += [(a[0] + (b[0] - a[0]) * t / n, a[1] + (b[1] - a[1]) * t / n) for t in range(n)]
    pts.append(nodes[-1])
    flow(isle, [(x, iso_top(x, z) if iso_in(x, z) < 0 else iso_y(x, z), z) for x, z in pts], wide)
    for i in turns:
        x, z = nodes[i]
        knot(isle, (x, iso_y(x, z), z))
isle_.rule = parted
isle_flow([(0, 225.8), (0, 221), (0, 215.6), (0, 210.4)], .2, (3,)); isle_flow([(-1.6, 227.4), (-6, 227.4), (-7.4, 228.8), (-12.5, 228.8), (-12.5, 230)], .18, (1,)); isle_flow([(1.6, 227.4), (5.6, 227.4), (7.6, 229.4), (9.6, 229.4)], .14, (1,))
for e in (-1, 1):
    isle_flow([(e * 1.1, 226.2), (e * 3.2, 224), (e * 3.2, 216.4)], .13, (1,))
for a in range(20, 380, 40):                                            # between the hall's rings
    c, s = cos(radians(a)), sin(radians(a))
    isle_flow([(MX + c * 5.5, MZ + s * 5.5), (MX + c * 8, MZ + s * 8), (MX + cos(radians(a + 9)) * 9.6, MZ + sin(radians(a + 9)) * 9.6), (MX + cos(radians(a + 9)) * 11.8, MZ + sin(radians(a + 9)) * 11.8)], .11)
isle_.rule = None
# Under it hangs what the palace stood on: arches along its edge, foundations, points of gold, roots.
settle(stones=keel, cliffs=keel)
rim_ = chains(contour(ISO_DEEP[::2, ::2] - .15, iso.x[0, ::2], iso.z[::2, 0]))
rim_ = max(rim_, key=len)
pts, last_p = [], None
for p in rim_:
    if last_p is None or math.hypot(p[0] - last_p[0], p[1] - last_p[1]) > 3.3:
        pts.append(V((p[0], 0, p[1]))); last_p = p
for a, b in zip(pts, pts[1:] + pts[:1]):
    m = (a + b) / 2
    o = m - V((0, 0, 212))
    u = (b - a).normalized()
    if u.z * o.x - u.x * o.z < 0:
        a, b, u = b, a, -u
    n, w, yaw = V((u.z, 0, -u.x)), (b - a).length, degrees(math.atan2(-u.z, u.x))
    bay(keel, a + n * .1, u, w, -4.6, 3.9, w * .6, 3.3, random.choice(IVORY), lin("6d4f6e"), deep=1., steps=6)
    box(keel, m - UP * .5 + n * .2, (w + .2, .44, .9), yaw, tint=IVORY[2], bevel=.04); box(keel, m - UP * .86 + n * .3, (w + .1, .24, .8), yaw, tint=FLOW, bevel=.03)
    turned(keel, a.x + n.x * .3, -5.2, a.z + n.z * .3, [(.02, -2.6), (.3, -1.5), (.2, -.9), (.55, -.2), (.55, 4.4)], 7, lambda p: GILT if p.y < -5.6 else IVORY[1])
for k in range(78):
    x, z = random.uniform(-26, 26), random.uniform(177, 249)
    d = iso_deep(x, z)
    if d < 2.4:
        continue
    y0, long, r = -(.8 + 1. * d ** .95), random.uniform(4, 11) * (1 if d < 9 else 1.4), random.uniform(.8, 2.1)
    if k % 3 == 0:                                                      # a tower of the under-city, head down
        turned(keel, x, y0, z, [(.02, -long - 2.4), (r * .22, -long - .6), (r * .5, -long), (r * .5, -long * .74), (r * .72, -long * .72), (r * .72, -long * .4), (r, -long * .38), (r, 1.5)], 8, lambda p: GILT if p.y < y0 - long * .97 else IVORY_ROCK[int(-p.y / 2.2) % 4])
    else:
        hull(keel, [V((x + dx * r * f, y0 - long * g, z + dz * r * f)) for dx in (-1, 1) for dz in (-1, 1) for f, g in ((1, -.1), (.66, .5))] + [V((x, y0 - long, z))], random.choice(IVORY_ROCK), bevel=.08, ao=0)
# Never exported. 22 lines of gold once ran here; what they took from the chances is still taken, so that everything after them stands
# where it stood in the pictures that the lead approved.
scrap = Module("OC_Scrap", mats["painted"])
for k in range(22):
    strand(scrap, [V((0, 0, 0))] + [V((j, random.uniform(-.3, .3), 0)) for j in range(1, 13)], .12, FLOW, 4, True)
hung = Shift(keel_roots, AT_ISLE)
for k in range(30):
    p = pts[random.randrange(len(pts))]
    o = (p - V((0, 0, 212))).normalized()
    long, r = random.uniform(9, 24), random.uniform(.4, 1.15)
    q = p + o * 1.
    side = V((-o.z, 0, o.x)) * random.uniform(-3, 3)
    tips, _ = root(hung, [(*(p - o * 3 - UP * .9), r * .8), (*(q - UP * .6), r), (*(q + o * .8 - UP * long * .25), r * .9), (*(q + side * .5 - o * 1.4 - UP * long * .55), r * .65), (*(q + side - o * 2. - UP * long * .85), r * .35), (*(q + side * 1.3 - o * 1. - UP * long), .05)], lobes=4, veins=2, shoots=3, step=.9, floor=-99, thread=1.5)
    if k % 2:
        bloom(Shift(piece("KeelPlants", "leafy") if "KeelPlants" not in pieces else pieces["KeelPlants"], AT_ISLE), q - UP * .4, random.uniform(.8, 1.6), 7)
for k in range(24):                                                     # and over its top at the sides and behind
    p = pts[random.randrange(len(pts))]
    inn = (V((0, 0, 212)) - p).normalized()
    a, b = p + inn * 1.6, p + inn * 4. + V((-inn.z, 0, inn.x)) * random.uniform(-3, 3)
    if on_top(a.x, a.z, 2.2, .4) and on_top(b.x, b.z, 2.2, .4):
        root(sprig, [(p.x, .1, p.z, .5), (a.x, iso_top(a.x, a.z) + .3, a.z, .46), ((a.x + b.x) / 2, iso_top((a.x + b.x) / 2, (a.z + b.z) / 2) + .35, (a.z + b.z) / 2, .34), (b.x, iso_top(b.x, b.z), b.z, .08)], lobes=3, veins=1, step=.5)
        if k % 2:
            bloom(isle_plants, (a.x, iso_top(a.x, a.z) + .4, a.z), random.uniform(.6, 1.1), 8)
for name in ("Isle", "IsleRoots", "IslePlants", "IsleKeel", "KeelRoots", "KeelPlants"):
    put_at(name, *AT_ISLE)
settle(stones=stones, cliffs=cliffs, inside_at=land_at, path_at=landpath_at, ground_at=ground_at, built_at=land_at, free=free, MASON=MASONRY, PAVE=PAVERS, SNOW=HEATH, SNOW_BLUE=HEATH_DARK, rock_at=rock_at)
print("[land] isle", isle_.tris(), "keel", keel_.tris(), "its roots", isle_roots.tris() + keel_roots.tris())

# The three roots that hold it, for each height it hangs at.
for state, up in enumerate(HANGS[:3]):
    if state < 1:
        root(piece(f"HawserA_{state}", "soft", Soft), [(-94, 15, 52, 3.8), (-76, 25, 60, 3.6), (-59.4, 30, 65, 3.3), (-48, 30.6, 66, 3.2), (-35, 30.4, 68, 3.1), (-22, 31, 90, 2.8), (-15, up, 140, 2.5), (-15, up - 1, 184, 2.3), (-9, up - 9, 202, 1.6)], lobes=6, veins=4, wraps=4, shoots=8)
        put_at("HawserA_0", 0, 0, 0)
    if state < 2:
        root(piece(f"HawserB_{state}", "soft", Soft), [(cx - 3.8, 2.3, cz + 3.8, 1.), (cx - 4.4, 1.8, cz + 7., 1.05), (cx - 2.2, 1.6, cz + 12.2, 1.1), (cx - 5, 3., cz + 23, 1.4), (cx - 16, 2 + up * .36, cz + 45, 1.7), (cx - 31, up * .85, cz + 80, 1.9), (14, up - 1, 184, 1.9), (8, up - 9, 202, 1.4)], lobes=5, veins=3, wraps=3, shoots=6)
        put_at(f"HawserB_{state}", 0, 0, 0)
    root(piece(f"HawserC_{state}", "soft", Soft), [(0, .8, hz + 20, 1.5), (0, 3 + up * .1, hz + 27, 1.8), (-3, up * .4 + 2, hz + 42, 1.9), (-2, up * .8, hz + 55, 1.9), (0, up - 4, 182, 1.7), (0, up - 9, 202, 1.4)], lobes=5, veins=3, wraps=3, shoots=6)
    put_at(f"HawserC_{state}", 0, 0, 0)

# ---- gold in the floors: from every job to its root ------------------------------------------------------------------------------------------------------------------------------------------------------------

def circuit(m, nodes, off, wide=.15, jog=1., first=0, last_=None, every=12, knots=True, up=0.):
    """A line of gold along a way that now and then steps aside at a slant, with a ring where it does, like the ones in the picture."""
    line, o, pts, rings = curve(nodes, .7)[first:last_], off, [], []
    for i, (p, q) in enumerate(zip(line, line[1:])):
        turn = i % every == every - 2 and 2 < i < len(line) - 4
        n = beside_(p, q, o)
        pts.append(V((p[0] + n.x, float(walk(np.array(p[0] + n.x), np.array(p[1] + n.z))[1][0]) + up, p[1] + n.z)))
        if turn:
            o = off + (jog if o == off else 0)
            if knots and i // every % 2 == 0:
                rings.append(pts[-1])
    flow(m, pts, wide)
    for p in rings:
        knot(m, p)
def straight(m, pts, y, wide=.18, rings=()):
    out = []
    for a, b in zip(pts, pts[1:]):
        n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / .8))
        out += [(a[0] + (b[0] - a[0]) * t / n, y, a[1] + (b[1] - a[1]) * t / n) for t in range(n)]
    out.append((pts[-1][0], y, pts[-1][1]))
    flow(m, out, wide)
    for i in rings:
        knot(m, (pts[i][0], y, pts[i][1]))
def torn_by(cracks):
    """Where a crack runs through a line of gold a piece is missing, but never two in a row: one has to be able to follow it."""
    gaps = []
    def rule(low, high):
        q = (low + high) / 2
        if max(high.x - low.x, high.z - low.z) < .45 or cracks.near(q.x, q.z) > .03:
            return True                                                 # a ring, or whole
        if any(.1 < (q - g).length < 1.7 for g in gaps[-8:]):
            return True
        gaps.append(q)
        return None
    return rule
for m in (gold_, gold_a, gold_b, gold_c):
    m.rule = torn_by(broken)
circuit(gold_, ENTRY, -1.6, first=9, up=.03); circuit(gold_, ENTRY, 1.2, .12, -.8, first=9, knots=False, up=.03); circuit(gold_, STUB, -1.4); circuit(gold_, STUB, 1.1, .12, -.8, knots=False)
circuit(gold_a, DOWN, -1.5, up=.03); circuit(gold_a, DOWN, 1.3, .12, -.8, knots=False, up=.03)
straight(gold_a, [(-46.4, 21), (-46.4, 27), (-49.4, 30), (-49.4, 34), (-53, 37.6), (-55.4, 43.6)], SCALES, .2, (2, 3)); straight(gold_a, [(-49.4, 32), (-44, 37.4), (-40.8, 43.6)], SCALES, .16, (1,)); straight(gold_a, [(-49.4, 30), (-56, 30), (-57.6, 28.4), (-57.6, 25.6)], SCALES, .12, (3,))
for nodes in (KING_WEST, KING_EAST):
    circuit(gold_b, nodes, -1.5); circuit(gold_b, nodes, 1.2, .12, -.8, knots=False)
straight(gold_b, [(-9, 55.4), (-5.8, 55.4), (-3.6, 53.2), (-3.6, 50.6), (-1, 48), (3.6, 48), (6, 50.4), (9, 50.9)], KING, .2, (2, 4)); straight(gold_b, [(-3.6, 53), (-3.6, 60.6), (-1.4, 62.8), (5, 62.8)], KING, .13, (1,))
circuit(gold_b, TO_ROUND, -1.3); straight(gold_b, [(32, 54.1), (35, 54.1), (37.4, 56.5), (37.4, 60), (38.8, 61.9)], SPUR, .2, (2, 3))
flow(gold_b, [(cx + cos(a) * rr, RING, cz + sin(a) * rr) for a in np.linspace(0, 2 * pi, 120)], .2)
for k in range(6):
    a = radians(60 * k + 20)
    flow(gold_b, [(cx + cos(a) * r, RING, cz + sin(a) * r) for r in np.linspace(rr, rr - 2.7, 5)], .13); knot(gold_b, (cx + cos(a) * rr, RING, cz + sin(a) * rr), .42)
circuit(gold_b, STAIR, -1.2, .14); circuit(gold_c, BRANCH, 1.2, .14); circuit(gold_c, TO_PALM, -1.4); circuit(gold_c, TO_PALM, 1.1, .12, -.8, knots=False)
flow(gold_c, [(hx + cos(a) * (WELL + .02), .08, hz + sin(a) * (WELL + .02)) for a in np.linspace(0, 2 * pi, 40)], .24)
for a in FINGERS:                                                       # under the water's skin, from the well to each finger
    b = radians(a)
    flow(gold_c, [(hx + cos(b) * r, -.02, hz + sin(b) * r) for r in np.linspace(WELL + .3, 10.2, 12)], .13)
flow(gold_c, [(hx + cos(a) * 5.4, -.02, hz + sin(a) * 5.4) for a in np.linspace(0, 2 * pi, 60)], .1)
for off in (-1.9, 1.9):                                                 # in the drowned street only pieces of it are left
    line = curve(NIGHT, .7)[4:]
    i = 0
    while i < len(line) - 6:
        n = random.randrange(5, 13)
        pts = [V((p[0] + b.x, -.02, p[1] + b.z)) for p, q in zip(line[i:i + n], line[i + 1:i + n + 1]) for b in (beside_(p, q, off),)]
        if len(pts) > 2:
            flow(gold_, pts, .09)
            if n > 9:
                knot(gold_, pts[-1], .22, .0)
        i += n + random.randrange(3, 7)

# ---- pictures of that day that hang in the air ------------------------------------------------------------------------------------------------------------------------------------------------------------------

def shard(k):
    """A pane with a picture in pale violet, faces the camera, its middle at 0, about 3 m wide."""
    m, rng = piece(f"Shard{k}", "shard"), random.Random(40 + k)
    turn = radians((-9, 12, 7, -13)[k])
    ring = [V((x * cos(turn) - y * sin(turn), x * sin(turn) + y * cos(turn), .3 * x)) for x, y in ((-1.55, -.7), (-1.2, 1.15), (1.6, .8), (1.15, -1.2))]
    P0, P1, P2, P3, PALE_ = lin("7c56b4"), lin("a884d6"), lin("cdb0ee"), lin("ecdcfb"), lin("fdf4ff")
    def at(u, v, d=0.):
        return ring[0].lerp(ring[3], u).lerp(ring[1].lerp(ring[2], u), v) - V((0, 0, d))
    s = Sheets()
    toward = V((0, 0, -1))
    s.face([at(0, 0), at(0, 1), at(1, 1), at(1, 0)], toward, [P2, P1, P3, P2]); s.face([at(0, 0), at(0, 1), at(1, 1), at(1, 0)], -toward, P1)
    draw = lambda pts, c, d=.02: s.face([at(clamp(u), clamp(v), d) for u, v in pts], toward, c)
    def person(u, tall, c):
        draw([(u - .05, .1), (u - .025, .1 + tall * .7), (u + .025, .1 + tall * .7), (u + .05, .1)], c, .04); draw([(u + cos(t) * .024, .1 + tall * .82 + sin(t) * .045) for t in np.linspace(0, 2 * pi, 9)[:-1]], c, .04)
    if k == 0:                                                          # an arcade with people under it
        for i in range(4):
            u = .06 + i * .23
            draw([(u, .1), (u, .55)] + [(u + .09 - cos(t) * .09, .55 + sin(t) * .2) for t in np.linspace(0, pi, 7)] + [(u + .18, .55), (u + .18, .1)], P0)
        draw([(.03, .84), (.03, .9), (.97, .9), (.97, .84)], PALE_)
        person(.22, .42, PALE_); person(.5, .46, PALE_); person(.56, .4, PALE_); person(.8, .3, PALE_)
    elif k == 1:                                                        # a branch in flower, and a lamp on it
        draw([(0, .3), (0, .37), (.5, .6), (1, .72), (1, .68), (.5, .53)], P0)
        for u, v, r in ((.2, .5, .1), (.42, .68, .12), (.6, .48, .1), (.78, .8, .13), (.3, .28, .08)):
            for j in range(5):
                a = j * 2 * pi / 5 + u
                draw([(u, v), (u + cos(a - .4) * r * .5, v + sin(a - .4) * r * .8), (u + cos(a) * r * .7, v + sin(a) * r), (u + cos(a + .4) * r * .5, v + sin(a + .4) * r * .8)], PALE_ if j % 2 else P3)
        draw([(.66, .16), (.64, .36), (.76, .36), (.74, .16)], P0, .03); draw([(.68, .2), (.67, .32), (.73, .32), (.72, .2)], PALE_, .04)
    elif k == 2:                                                        # the town, and the ring over the crown when it was whole
        for u, h, w in ((.05, .4, .1), (.17, .56, .06), (.25, .36, .14), (.42, .5, .16), (.61, .38, .1), (.73, .6, .06), (.81, .42, .15)):
            draw([(u, .06), (u, h), (u + w / 2, h + w * .9), (u + w, h), (u + w, .06)], P0)
        for j in range(16):
            a, b = 2 * pi * j / 16, 2 * pi * (j + 1) / 16
            draw([(.5 + cos(a) * .17, .72 + sin(a) * .22), (.5 + cos(b) * .17, .72 + sin(b) * .22), (.5 + cos(b) * .135, .72 + sin(b) * .175), (.5 + cos(a) * .135, .72 + sin(a) * .175)], PALE_)
    else:                                                               # a long table, everybody at it
        draw([(.08, .3), (.1, .4), (.9, .4), (.92, .3)], PALE_, .05)
        for i in range(6):
            person(.16 + i * .135, .5 + .08 * (i % 2), P0 if i % 3 else P3)
    for u0, v0, u1, v1, u2, v2 in ((.7, 1, .62, .62, .8, .4), (0, .3, .26, .36, .4, .2)):     # cracks
        for (p, q), (p2, q2) in (((u0, v0), (u1, v1)), ((u1, v1), (u2, v2))):
            draw([(p, q), (p + .012, q), (p2 + .008, q2), (p2, q2)], PALE_, .055)
    s.into(m)
    def rim(ring, wide):
        for a, b in zip(ring, ring[1:] + ring[:1]):
            d = (b - a).normalized()
            n = V((-d.y, d.x, 0)) * wide
            for t in (1, -1):
                s2 = Sheets(); s2.face([p - V((0, 0, .05 * t)) for p in (a - n, a + n, b + n, b - n)], toward * t, PALE_); s2.into(m)
    rim(ring, .02)
    for j in range(5):                                                  # and what broke off it
        a, r, q = rng.uniform(0, 6.3), rng.uniform(1.7, 2.5), rng.uniform(.1, .32)
        c = V((cos(a) * r, sin(a) * r * .75, rng.uniform(-.5, .5)))
        small = [c + V((cos(t) * q, sin(t) * q * rng.uniform(.6, 1.2), .3 * cos(t) * q)) for t in (.3 + a, 2.2 + a, 4.4 + a)][::-1]
        s2 = Sheets(); s2.face(small, toward, P3); s2.face(small, -toward, P2); s2.into(m); rim(small, .012)
for k in range(4):
    shard(k)
for k, x, y, z, yaw in ((0, -16.4, 27, 13, 14), (1, -19.4, 30.5, 12, 24), (2, -13.6, 23.6, 17, 8), (3, 9.4, 24.6, 16, -16), (1, -27.6, 15.6, 14, 12), (0, -74, 15, 64, 30), (3, -16.8, 13.4, 70, 22), (2, 21.4, 11, 58, -20), (0, 25, 8.6, 74.6, -14),
                        (1, 69, 8.4, 92, -30), (2, -20.6, 4.2, 126, 26), (1, 20.8, 4.6, 128, -26), (3, -31.4, 3.8, 152, 28), (0, 26.4, 3.6, 161, -26), (2, 33, 8, 116, -24)):
    y = min(y, max(roof_at(x + e, z) for e in (-1.6, 0, 1.6)) - 1.7)
    if inside_at(x, z) > -1.8 or y < 1.6 or not low_enough(x, z, y + 1.3, 1.5):
        print("[land] a shard at", (x, z), "would hide somebody: left out", round(roof_at(x, z), 1))
        continue
    put_at(f"Shard{k}", x, y, z, yaw)

# ---- the lake, the sky and what lies far off -------------------------------------------------------------------------------------------------------------------------------------------------------------------------

def lay_lake():
    """One sheet, cut along the edges of what one walks on and of the isle."""
    x, z = np.meshgrid(spread((-122, -34, 4), (-34, 34, 1), (34, 126, 4)), spread((14, 100, 4), (100, 254, 1), (254, 302, 4)))
    x, z, on = pull(x, z, .56, on_glass, np.ones(x.shape, bool))
    x, z, _ = pull(x, z, .56, lambda a, b: isle_top(a, b)[1] - .6, ~on)
    w, under, ground_ = on_glass(x.ravel(), z.ravel()).reshape(x.shape), isle_top(x.ravel(), z.ravel())[1].reshape(x.shape) - .6, height(x.ravel(), z.ravel()).reshape(x.shape)
    for k in range(x.shape[0] - 1):
        for i in range(x.shape[1] - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            mid = height(np.array([sum(x[q] for q in ring) / 4]), np.array([sum(z[q] for q in ring) / 4]))[0] if min(ground_[q] for q in ring) > .05 else -1
            if mid > .05:
                continue                                                # land
            m = lake_isle if min(under[q] for q in ring) > -.05 else glass if min(w[q] for q in ring) > -.05 else lake
            m.add([V((x[q], 0, z[q])) for q in ring], [[0, 1, 2, 3]], [WHITE], [(x[q], z[q]) for q in ring])
lay_lake()
def glass_floor():
    xs, zs = np.arange(-30, 26, .5), np.arange(102, 178, .5)
    x, z = np.meshgrid(xs, zs)
    x, z, _ = pull(x, z, .3, on_glass, np.ones(x.shape, bool))
    w = on_glass(x.ravel(), z.ravel()).reshape(x.shape)
    for k in range(len(zs) - 1):
        for i in range(len(xs) - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            if min(w[q] for q in ring) > -.05:
                boards.add([V((x[q], 0, z[q])) for q in ring], [[0, 1, 2, 3]], [WHITE])
glass_floor()

settle(far=far)
distant_ = At(far, (0, 0, 0))
for k in range(26):                                                     # the rest of the city on its own rocks in the mist
    a = radians(-20 + 220 * (k + random.random() * .6) / 26)
    r = random.uniform(1.75, 2.6)
    x, z = 80 * cos(a) * r, 143 + 118 * sin(a) * r
    if abs(x) < 78 and z < 340:
        continue
    y, s, kind = random.uniform(22, 62), random.uniform(1.6, 2.9), ALL_KINDS[k * 3 % 11]
    make, w, d, h = KINDS[kind]
    top_, seat_ = h * s * luck(V((k, 1, 2))) * .7 + h * s * .25, k * 7.7
    make(At(far, (x, y, z), random.uniform(-25, 25), broken=lambda a, b: top_ + .3 * h * s * noise.noise(V((round(a / 3) * .8, round(b / 3) * .8, seat_)))), s, dark, dark)
    w = max(w, d) * s * .62
    hull(far, [V((x + cos(t) * w * f, y + g, z + sin(t) * w * f)) for t in np.arange(0, 6.2, .8) for f, g in ((1, .1), (1.08, -2.), (.8, -9), (.4, -20))] + [V((x, y - random.uniform(28, 44), z))], CRAG_[2], bevel=0, ao=0)
for k in range(4):                                                      # great roots beyond it
    x = (-190, -130, 150, 205)[k]
    root(far, [(x * 1.3, -10, 330, 12), (x * 1.1, 60, 350, 10), (x * .9, 130, 370, 9), (x * .7, 210, 380, 11), (x * .4, 320, 390, 16)], lobes=6, veins=2, step=9)

EYE = V((0, 0, 120))
SKY = 720.
HORIZON, LOW_, MIDDLE_, ZENITH = lin("f6e0ec"), lin("d3b4e4"), lin("9479c0"), lin("463768")
SUN_AT = V((0, sin(radians(SUN_UP)), cos(radians(SUN_UP))))
def heaven(p):
    d = (p - EYE).normalized()
    e = math.asin(clamp(d.y, -1, 1))
    c = HORIZON.lerp(LOW_, clamp(e / .17)).lerp(MIDDLE_, clamp((e - .13) / .3)).lerp(ZENITH, clamp((e - .4) / .6))
    # Banks of cloud, drawn round the dark sun as if it had pulled them in.
    off = d - SUN_AT
    r, turn = off.length, math.atan2(off.y, off.x)
    swirl = V((cos(turn + 1.1 * r) * r * 4.2, sin(turn + 1.1 * r) * r * 7.5, 3.))
    bank = noise.noise(swirl) + .5 * noise.noise(swirl * 2.3) + .26 * noise.noise(swirl * 5.1)
    t = clamp(bank * 2.6 + .08) * clamp((.95 - e) * 2.)
    lit_ = clamp(.5 + 1.4 * (noise.noise(swirl + V((.12, .3, 0))) - noise.noise(swirl)))
    c = c.lerp(lin("8a6cb4").lerp(lin("f8e2f2"), lit_), t * .85)
    return c.lerp(lin("ffe9d6"), clamp(1 - (r - .1) / .16) ** 2 * .6)
rises = np.radians(list(np.arange(0, 46, 1.)) + [47, 49, 52, 55, 59, 64, 70, 78, 89])
sheet(sky, [[EYE + V((sin(a) * cos(e), sin(e), cos(a) * cos(e))) * SKY for a in np.linspace(-pi, pi, 241)] for e in rises], heaven, lambda c: EYE - c)
c0, toward = EYE + SUN_AT * SKY * .95, -SUN_AT
u_, w_ = V((1, 0, 0)), V((1, 0, 0)).cross(toward).normalized()
RS = SKY * .95 * math.tan(radians(SUN_WIDE))
for r0, r1, a0, a1, off in ((0, .97, lin("3b2c58"), lin("1f1533"), 6), (.95, 1.05, lin("fff2da"), lin("fffaf0"), 8), (1.05, 1.13, lin("ffe3b4"), lin("e7b3c4"), 7), (1.13, 1.3, lin("d59cc4"), lin("a884c4"), 5)):
    wild = lambda t: 1 + (.07 * noise.noise(V((cos(t) * 3, sin(t) * 3, 1))) + .05 * noise.noise(V((cos(t) * 11, sin(t) * 11, 1)))) * (r1 > 1.2)
    rows = [[c0 + toward * off + (u_ * cos(a) + w_ * sin(a)) * RS * f * wild(a) for a in np.linspace(0, 2 * pi, 97)] for f in (r0, r1)]
    sheet(sky, rows, lambda p: a0 if (p - c0 - toward * off).length < RS * (r0 + r1) / 2 else a1, lambda m: toward)
settle(MIST=lin("bf9fdc"))
for k in range(46):
    a = radians(-30 + 240 * (k + random.random()) / 46)
    r = random.uniform(1.5, 2.9)
    x, z = 80 * cos(a) * r, 143 + 118 * sin(a) * r
    if z < 60:
        continue
    cloud(x, random.uniform(6, 30) + (r - 1.5) * 18, z, random.uniform(11, 24) * r * .6, 7)
for x, y, z, r in ((-120, 96, 470, 34), (150, 120, 480, 38), (-240, 130, 420, 40), (260, 90, 400, 36), (-30, 74, 520, 30), (60, 60, 500, 28)):
    cloud(x, y, z, r, 9)

# ---- colours by distance, tiles, out -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

for m in (ground, cliffs, plants, roots):
    grade(m, .8 if m in (ground, cliffs) else .4)
grade(stones, .3); grade(terrace, 0); grade(town, 0); grade(flowers_, 0); grade(night, 0, tint=NIGHT_AIR); grade(kerbs, 0)
for m in (far, clouds):
    k = 0
    for f in m.faces:
        for i in f:
            v = m.verts[i]
            d = math.hypot(v.x, v.y + 90)
            m.colors[k] = m.colors[k].lerp(lin("e6cbe8") if m is far else lin("ecd4ee"), .62 * (1 - math.exp(-max(0, d - 60) / 170))); k += 1

def dry_(m, least=-.01):
    """Nothing the lake shows a second time may reach below it: it would be seen through the water."""
    for i, v in enumerate(m.verts):
        if v.z < least:
            m.verts[i] = V((v.x, v.y, least))
    keep, faces, colors, uvs, k = [], [], [], [], 0
    for f in m.faces:
        if max(m.verts[i].z for i in f) > .001:
            faces.append(f); colors += m.colors[k:k + len(f)]; uvs += m.uvs[k:k + len(f)]
        k += len(f)
    m.faces, m.colors, m.uvs = faces, colors, uvs
for m in (ground, cliffs, stones, plants, roots, terrace, town, flowers_, kerbs):
    dry_(m)
for m in (night, windows, pieces["NightPillar"], pieces["NightGate"]):
    dry_(m, 0.)
def tiles(module, near_=24., far_=72.):
    """The module cut into squares, so that the game only draws those in view: small ones near the ways."""
    parts_, k, kinds = {}, 0, {}
    for f in module.faces:
        n = len(f)
        x, z = -sum(module.verts[i].x for i in f) / n, -sum(module.verts[i].y for i in f) / n
        cell_ = (math.floor(x / near_), math.floor(z / near_))
        if cell_ not in kinds:
            mx, mz = (cell_[0] + .5) * near_, (cell_[1] + .5) * near_
            kinds[cell_] = max(inside_at(mx + a * near_ / 2, mz + b * near_ / 2) for a in (-1, 0, 1) for b in (-1, 0, 1)) > -14
        key = ("n", *cell_) if kinds[cell_] else ("f", math.floor(x / far_), math.floor(z / far_))
        if key not in parts_:
            parts_[key] = (type(module)(f"{module.name}_{len(parts_)}", module.material), {})
        part, index = parts_[key]
        ring = []
        for i in f:
            if i not in index:
                index[i] = len(part.verts); part.verts.append(module.verts[i])
            ring.append(index[i])
        part.faces.append(ring); part.colors += module.colors[k:k + n]; part.uvs += module.uvs[k:k + n]
        k += n
    return [p for p, _ in parts_.values()]

for it in PLACES["solids"]:                                              # a small one across the rail presses people out through it
    (sx_, _, sz_), (w, _, d) = it["at"], it["size"]
    corners = [inside_at(sx_ + w / 2 * i, sz_ + d / 2 * k) for i in (-1, 1) for k in (-1, 1)]
    if max(w, d) < 3.2 and inside_at(sx_, sz_) > -.4 and min(corners) < .35:
        print("[land] across the rail:", it, "its corners are", [round(c, 2) for c in corners], "inside")
print("[land] solids", len(PLACES["solids"]))

room = lambda name, x, y, z, r: {"name": name, "at": three(x, y, z), "radius": r}
PLACES |= {
    "spawn": three(4, START, -28), "exit": three(0, SHELF, 224.6),
    "rooms": [room("hollow root", 4.3, START, -28, 5.8), room("broken bridge", -1.7, LOOK, -2.2, 7.4), room("terrace", -49.1, SCALES, 29.9, 11.1), *(room("pan " + n, *(p[0], SCALES, p[1]), PAN_R) for n, (p, _) in zip(("west", "east"), PANS)),
              room("king's square", -1.7, KING, 53, 10.6), room("hanging garden", 4.3, GARDEN, 86.3, 7.1), room("bastion", 37, SPUR, 58.1, 6.9), room("round bridge", cx, RING, cz, rr), room("hand", hx, 0, hz, 13.1),
              *(room("night " + str(i + 1), p[0], 0, p[1], r) for i, (p, r) in enumerate(STATIONS)), room("hall", MX, HALL, MZ, RADIUS), room("choice", 0, SHELF, 228, 6.4)],
    "checkpoints": [three(-47, SCALES, 23), three(36.4, SPUR, 56), three(11.6, .12, 116), three(0, HALL, 184), three(0, SHELF, 223)],
    "arena": {"at": three(MX, HALL, MZ), "radius": RADIUS, "keeper_ends": three(0, HALL, 212)},
    "hangs": list(HANGS),
    "scales": {"pans": [three(p[0], SCALES, p[1]) for p, _ in PANS], "radius": PAN_R, "travel": 3., "beam": BEAM, "knots": [three(x, SCALES + 3.2, z + .7) for x, z in KNOTS], "holds": [three(cos(radians(a)) * (PAN_R - .45), .4, sin(radians(a)) * (PAN_R - .45)) for a in HOLDS]},
    "ring": {"at": three(cx, RING, cz), "radius": rr, "half": ROUND["half"]},
    "night": [{"at": three(p[0], 0, p[1]), "radius": r} for p, r in STATIONS],
    "choice": {"hold_on": three(tx, SHELF, tz), "crown": three(qx, SHELF, qz), "let_go": three(sx, SHELF, sz)},
    "first_look": {"party": three(-.2, LOOK, 11.4), "camera": three(4.8, 28.8, -16.6), "aim": three(4.2, 32.6, 60), "fov": 42},
    # Closed until their job is done: boxes nobody gets through. Each spans its way.
    "closed": [{"until": "job 1", "at": three(-26.6, SCALES + 1.5, 54.7), "size": three(.6, 11, 8.4), "yaw": 0}, {"until": "job 2", "at": three(42.6, RING + 2, 89.4), "size": three(8., 5, .6), "yaw": -40}, {"until": "job 3", "at": three(-1.2, 2, 133.2), "size": three(8.4, 5, .6), "yaw": -28}],
    # What the reflecting camera sees that the other doesn't, and the other way round. Everything else both see.
    "mirror": {"only_there": ["OC_Night*"], "never_there": ["OC_City*"]},
    "lake": {"height": 0, "water": "OC_Water", "under_the_isle_until_it_is_down": "OC_WaterIsle", "walkable": "OC_Glass", "kerb": "OC_Kerb"},
}
# The deep water as boxes, corner to corner, and how high the lowest floor over each lies: none may reach up to one.
for (x0, x1, z0, z1) in ((-90, 90, 22, 104), (-90, 90, 104, 262)):
    over = [float(v) for v in WAYS_Y[(WAYS > 0) & (gx[None, :] > x0) & (gx[None, :] < x1) & (gz[:, None] > z0) & (gz[:, None] < z1)]]
    PLACES.setdefault("water", []).append({"from": three(x0, LAKE_BED, z0), "to": three(x1, -1.2, z1), "lowest_floor_over_it": round(min(over), 2)})
    print("[water] box x %d to %d, z %d to %d, top -1.2; the lowest floor over it lies at %.2f" % (x0, x1, z0, z1, min(over)))
# What moves must hang free: the ground under each pan, against how low the pan comes.
for (px, pz), r in PANS:
    worst = max(ground_at(px + cos(a) * q, pz + sin(a) * q) for a in np.linspace(0, 6.3, 60) for q in (0, 3, 6, 9, 10))
    beside__ = max(ground_at(px + cos(a) * 10.6, pz + sin(a) * 10.6) for a in np.linspace(0, 6.3, 90))
    print("[free] pan at (%.1f, %.1f): ground under it %.1f, beside it up to %.1f; its floor goes from %.0f to %.0f, its foot down to %.1f" % (px, pz, worst, beside__, SCALES - 3, SCALES + 3, SCALES - 3 - 9.8))

if "OC_Flame" in PLACES["pieces"]:
    PLACES["pieces"]["OC_Flame"].append({"at": three(lamp_at[0], GARDEN + .64, lamp_at[2]), "yaw": 0.})
# Between a quay and a pan that isn't level: shut, or one falls through the gap. Not in "closed": the game opens those one by one, a root each.
PLACES["pans_closed"] = [{"until": "pans level", "at": three(o["at"][0], SCALES + 1.5, o["at"][2]), "size": three(o["width"] + .4, 11, .5), "yaw": o["yaw"]} for o in PLACES["openings"] if o["name"].startswith("quay") and o.get("when") == "pans level"]
# The pieces once more as a flat list: JsonUtility reads no dictionaries. pan and after are -1 where they mean nothing.
PLACES["placed"] = [{"name": name, "at": s["at"], "yaw": s["yaw"], **({"hold": s["hold"]} if "hold" in s else {}), "pan": s.get("pan", -1), "after": s.get("after", -1)} for name, spots_ in PLACES["pieces"].items() for s in spots_]
print("[land] pieces placed", len(PLACES["placed"]))
cut_up = [*tiles(ground), *tiles(cliffs), *tiles(stones), *tiles(plants), *tiles(roots), *tiles(terrace, 72.), *tiles(town, 72.), *tiles(flowers_, 72.), *tiles(kerbs), *tiles(night, 72.), *tiles(windows, 72.)]
modules = [*cut_up, gold_, gold_a, gold_b, gold_c, far, sky, clouds, glows, lake, lake_isle, glass, falls, rail, boards, isle_floor, *pieces.values()]
for m in (ground, cliffs, stones, plants, roots, terrace, town, flowers_, kerbs, night, windows, lake, lake_isle, glass, gold_, gold_a, gold_b, gold_c, far, sky, clouds, falls, rail, boards, *pieces.values()):
    print("[land] %-14s %7d triangles" % (m.name, m.tris()))
print("[land] all", sum(m.tris() for m in modules), "triangles in", len(modules), "modules")
for old in (ROOT / "FBX").glob("OC_*.fbx"):
    old.unlink()
objects = export(ROOT / "FBX", modules)
(ROOT / "FBX" / "places.json").write_text(json.dumps(PLACES, indent=1), encoding="utf-8")
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "OldCapitalLand.blend"), compress=True)
