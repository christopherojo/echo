"""Claude's training ground: a spring valley just above the opening village, as one sculpted land (the owner's notes N383 to N390).

Six round pads, each with its colour, broad ways between them, grass hills with ledges to jump up and off, a brook with two falls and a
pond, a crag, a ravine and a hill top for the obstacle course, dry walls, blossom, flags and straw.
Blender 4.2, background:  blender -b --factory-startup --python-exit-code 1 -P build.py [-- fast <file.blend>]
The shape of the ground is in land.py, and check.py walks over it; rock, floors and roofs are ../highland.py's. "fast" writes only that .blend.
Pictures: views.py. How the scene takes it in: Assets/Echo/Scripts/Editor/TrainingGroundSceneBuilder.cs.

Coordinates are Unity's own (x east, y up, z north, metres) and every module is placed at the origin:
  TG_Land    the ground, its own floor          TG_Cliff   rock broken from it
  TG_Stone   everything built                   TG_Trees   trees and bushes               TG_Cloth  flags and pennants
  TG_Plants  grass, flowers, petals: they throw no shadow
  TG_Water   brook and pond                     TG_Falls   the brook's two falls
  TG_Far, TG_Sky, TG_Cloud                      TG_Rail    never shown: where nobody gets further
The large ones are cut into tiles (TG_Land_0 ...). FBX/places.json has the boxes of what nobody walks through.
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
from mathutils.geometry import delaunay_2d_cdt
from land import *

random.seed(12)
FAST = "fast" in sys.argv
mats = {n: material("TG_" + n, "ffffff") for n in ("ground", "painted", "leafy", "far", "sky", "cloud", "water", "falls", "unseen")}
ground, cliffs, stones = Module("TG_Land", mats["ground"]), Module("TG_Cliff", mats["painted"]), Module("TG_Stone", mats["painted"])
woods, plants, cloth, far = Module("TG_Trees", mats["leafy"]), Module("TG_Plants", mats["leafy"]), Module("TG_Cloth", mats["leafy"]), Module("TG_Far", mats["far"])
sky, clouds = Soft("TG_Sky", mats["sky"]), Soft("TG_Cloud", mats["cloud"])
water, falls, rail = Module("TG_Water", mats["water"]), Module("TG_Falls", mats["falls"]), Module("TG_Rail", mats["unseen"])
SOLIDS = []
def block(x, y, z, w, h, d, yaw=0.):
    """Something nobody walks through: a box that stands on y."""
    SOLIDS.append({"at": [round(float(k), 3) for k in (x, y + h / 2, z)], "size": [round(float(k), 3) for k in (w, h, d)], "yaw": round(float(yaw), 2)})

# ---- the land measured once -------------------------------------------------------------------------------------------------------

WEST, EAST, SOUTH, NORTH = -74, 80, -72, 78
near = Survey(WEST - 1, EAST + 1, SOUTH - 1, NORTH + 1)
_key = ROOT / "__pycache__" / (hashlib.sha1((ROOT / "land.py").read_bytes() + (ROOT.parent / "landkit.py").read_bytes()).hexdigest()[:12] + ".npz")
if _key.exists():
    GROUND, INSIDE, PATH, RIMS = (np.load(_key)[k] for k in ("ground", "inside", "path", "rims"))
else:
    GROUND, INSIDE, PATH, RIMS = (a.reshape(near.x.shape) for a in height(near.x.ravel(), near.z.ravel(), True))
    _key.parent.mkdir(exist_ok=True)
    np.savez_compressed(_key, ground=GROUND, inside=INSIDE, path=PATH, rims=RIMS)
PATCH, FINE = rough(near.x, near.z, 6, 673), rough(near.x, near.z, 1.4, 677, 2)
at_ = lambda field: (lambda x, z: near.at(field, x, z))
inside_at, path_at, ground_at, patch_at, fine_at, rim_at = (at_(f) for f in (INSIDE, PATH, GROUND, PATCH, FINE, RIMS))
LEVELS = np.full(near.x.shape, -99.)                                    # the height of the water over a place, if it has any
for _line, _ in WATERS:
    _w, _level = trail(near.x, near.z, [_line])
    LEVELS = np.where((_w > -1.) & (GROUND < _level + .02) & (RIMS < .4), np.maximum(LEVELS, _level), LEVELS)
LEVELS = np.where((near.x > 30.5) & (near.x < 42.2) & (near.z > 5.8) & (near.z < 18.2) & (GROUND < WATER), WATER, LEVELS)
def wet(x, z, by=0.):
    i, k, n = int(round((x - near.x0) / near.step)), int(round((z - near.z0) / near.step)), max(0, int(by / near.step))
    return bool((LEVELS[max(0, k - n):k + n + 1, max(0, i - n):i + n + 1] > -50).any())
free = lambda x, z, by=0.: True

# What the camera must see: it looks north, 29 degrees down, from 18 m south of the party.
_seen = (RIMS > .5)
SEEN, SEEN_Y = np.stack([near.x[_seen], near.z[_seen]], -1)[::16], GROUND[_seen][::16]
def veils(x, z, half, top, deep=0.):
    """How many square metres of the valley something this wide and high hides."""
    back = SEEN[:, 1] - z - deep
    return int(((np.abs(SEEN[:, 0] - x) < half + .5) & (back > 0) & (back < 20.5) & (SEEN_Y + 1. + .554 * back < top)).sum())
highland.hides = lambda x, z, top, inside_at=None: veils(x, z, .8, top) > 0

# ---- colours ----------------------------------------------------------------------------------------------------------------------

MASONRY = [lin(h) for h in ("d8c7b0", "c9b7a4", "e3d4bd", "bcab9c", "d0bfa9")]
PAVERS = [lin(h) for h in ("dccbb4", "cdbca8", "e6d8c2", "c2b2a2", "d6c5b2")]
CRAG_ = [lin(h) for h in ("b7a6a2", "c5b3a8", "a4949c", "d0bfb0", "ad9ca0")]
MEADOW, MEADOW_DARK, MEADOW_LIT = lin("8dab52"), lin("6a8f4b"), lin("bcc765")
LAWN, LAWN_LIT = lin("8ab456"), lin("add06c")
EARTH, SAND, SILT = lin("b89f80"), lin("e2cfaa"), lin("7d8a94")
MOSS_, MOSS_LIT_ = lin("7f9a48"), lin("a8bd5c")
WHITE_ = [lin(h) for h in ("fbf4ee", "f4e6e6", "fffaf4", "ecd8de")]
ROSE_ = [lin(h) for h in ("f59db4", "f7b3c4", "ee8aa8", "fbcfd8", "f4a6bd")]
LILAC = [lin(h) for h in ("a98bd8", "8f74c8", "c3a8ea")]
BUTTER = [lin(h) for h in ("f4d768", "eec64c", "f9e593")]
LEAVES = [lin(h) for h in ("6d8f42", "82a84c", "587d38")]
TRUNK = [lin(h) for h in ("6a4a40", "573b38", "77574a")]
TIMBERS = [lin(h) for h in ("7d5a42", "6d4c38", "8c674c", "5f4232")]
PLANK = [lin(h) for h in ("a37e5c", "936f50", "b38d69", "8a664a")]
STRAW = [lin(h) for h in ("e0bd68", "d3ac55", "ebcc80")]
TERRA = [lin(h) for h in ("c4714f", "b56247", "d08260", "a9583f")]
CREAM_, LINEN, AIR = lin("f6ead2"), lin("f6ecdc"), lin("a9b8e2")
# Each place's own colour, on its ground, its posts and its flags.
DYE = {"hub": lin("e8d3a6"), "strikes": lin("b8553b"), "leaps": lin("4f9bd2"), "echo": lin("8a62c8"), "timing": lin("d99e22"), "ring": lin("56637c"), "course": lin("e2792f")}
def aired(c, x, z):
    return c.lerp(AIR, .88 * (1 - math.exp(-max(0, math.hypot(x, z) - 82) / 210)))
settle(inside_at=inside_at, path_at=path_at, ground_at=ground_at, patch_at=patch_at, fine_at=fine_at, built_at=inside_at, free=free, aired=aired, near=near,
       cliffs=cliffs, stones=stones, plants=plants, lights=stones, far=far, clouds=clouds,
       CRAG=CRAG_, WARM=lin("d6bea6"), DEEP=lin("7a7096"), SNOW=MEADOW_LIT, SNOW_BLUE=MOSS_, PACKED=EARTH, GROUT=EARTH, MIST=lin("c9d3f0"), PAVE=PAVERS, MASON=MASONRY,
       TILE=TERRA, GOLD=lin("c49a45"), GOLD_LIT=lin("ecca7c"), LAMP=lin("ffd58a"))
bedrock, distant = highland.bedrock, highland.distant
def rock_at(x, y, z, bit=0.):
    """The valley's rock lies in broad beds, some paler, darker and more violet the deeper it goes."""
    patch = patch_at(clamp(x, WEST, EAST), clamp(z, SOUTH, NORTH))
    layer = y / 1.1 + patch * .5 + .35 * noise.noise(V((x * .18, y * .4, z * .18)))
    k, t = int(math.floor(layer)), layer - math.floor(layer)
    c = CRAG_[(k * 3) % 5].lerp(CRAG_[(k * 3 + 3) % 5], clamp((t - .8) / .2)) * (1.05 - .2 * clamp(1 - t * 3.2))
    c = c.lerp(highland.WARM, clamp(patch * .8 - .05 + bit * .25, 0, .5))
    return c.lerp(highland.DEEP, clamp(.4 * noise.noise(V((x * .5, y * .35, z * .5))) + clamp((1.5 - y) / 12) * .4, 0, .6))
settle(rock_at=rock_at)
rows_ = lambda n: np.linspace(0, 1, n)

# ---- what is painted on the ground -------------------------------------------------------------------------------------------------
# Every mark has its outline cut into the ground's mesh, so that its edge is a clean one: loops, a test for many places, its colour, how strong.

MARKS = []
def densified(poly, step=.7, shut=True):
    out, ring = [], list(poly) + ([poly[0]] if shut else [])
    for a, b in zip(ring, ring[1:]):
        n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / step + .5))
        out += [(a[0] + (b[0] - a[0]) * t / n, a[1] + (b[1] - a[1]) * t / n) for t in range(n)]
    return out if shut else out + [ring[-1]]
def loop_of(cx, cz, r, step=.55):
    n = max(12, int(2 * pi * r / step))
    return [(cx + cos(2 * pi * k / n) * r, cz + sin(2 * pi * k / n) * r) for k in range(n)]
def ring_mark(c, r0, r1, tint, much=.9):
    MARKS.append(([loop_of(*c, r) for r in (r0, r1) if r > .05], lambda x, z: (np.hypot(x - c[0], z - c[1]) - r0) * (r1 - np.hypot(x - c[0], z - c[1])) > 0, tint, much))
def poly_mark(poly, tint, much=.9):
    p = np.array(poly)
    def on(x, z):
        out = np.zeros(x.shape, bool)
        box_ = (x > p[:, 0].min()) & (x < p[:, 0].max()) & (z > p[:, 1].min()) & (z < p[:, 1].max())
        out[box_] = ring_distance(x[box_], z[box_], p) > 0
        return out
    MARKS.append(([densified(poly)], on, tint, much))
def turned(c, yaw, poly):
    """A shape drawn pointing north, set down at c and turned to a bearing (90 is north)."""
    a = radians(yaw - 90)
    return [(c[0] + x * cos(a) - z * sin(a), c[1] + x * sin(a) + z * cos(a)) for x, z in poly]
def arc_mark(c, r0, r1, a, b, tint, much=.9):
    n = max(2, int(radians(b - a) * r1 / .5))
    line_ = [radians(a + (b - a) * k / n) for k in range(n + 1)]
    poly_mark([(c[0] + cos(t) * r1, c[1] + sin(t) * r1) for t in line_] + [(c[0] + cos(t) * r0, c[1] + sin(t) * r0) for t in line_[::-1]], tint, much)
chevron = lambda w, d, t: [(-w, -d), (0, 0), (w, -d), (w, -d - t), (0, -t), (-w, -d - t)]

for name, (c, r, y) in PADS.items():
    dye = DYE[name]
    if name == "hub":
        ring_mark(c, 8.2, 8.75, CREAM_, .85)
        continue
    ring_mark(c, 0, r - .12, (lin("f1ebe2") if name in ("leaps", "echo") else SAND).lerp(dye, .30 if name != "ring" else .24), .92)                                   # the floor
    ring_mark(c, r - .95, r - .12, dye, .93)
    ring_mark(c, r - 1.35, r - 1.17, CREAM_, .85)
c, r, _ = PADS["strikes"]                                               # three blows
for k, long in ((-1, 2.6), (0, 3.6), (1, 2.6)):
    poly_mark(turned((c[0] + k * 1.35 * .8, c[1] - k * 1.35 * .6), 52, [(0, -long), (.42, -long * .3), (.3, long * .5), (0, long), (-.24, long * .3), (-.3, -long * .4)]), DYE["strikes"])
ring_mark(c, 5.1, 5.35, DYE["strikes"], .8)
c, r, _ = PADS["leaps"]                                                 # up, up, up
for k in range(3):
    poly_mark(turned((c[0], c[1] + 2.6 - 1.75 * k), 90, chevron(2.5 - .45 * k, 1.5 - .25 * k, .75)), DYE["leaps"], .93 - .12 * k)
ring_mark(c, 4.7, 4.95, DYE["leaps"], .8)
c, r, _ = PADS["echo"]                                                  # a ring, and its echo a little later
ring_mark((c[0] - 1.1, c[1]), 2.1, 2.6, DYE["echo"]); ring_mark((c[0] + 1.1, c[1]), 2.1, 2.45, DYE["echo"].lerp(CREAM_, .5)); ring_mark(c, 4.5, 4.72, DYE["echo"], .8)
c, r, _ = PADS["timing"]                                                # a clock
for k in range(12):
    a, long = k * 30, 1.25 if k % 3 == 0 else .7
    arc_mark(c, 6.3 - long, 6.3, a - (3.4 if k % 3 == 0 else 1.9), a + (3.4 if k % 3 == 0 else 1.9), DYE["timing"])
ring_mark(c, 6.45, 6.65, DYE["timing"], .8); ring_mark(c, 0, .55, DYE["timing"])
poly_mark(turned(c, 90, [(-.2, .5), (-.3, 2.6), (0, 3.9), (.3, 2.6), (.2, .5)]), DYE["timing"]); poly_mark(turned(c, 25, [(-.2, .5), (-.28, 1.7), (0, 2.6), (.28, 1.7), (.2, .5)]), DYE["timing"])
c, r, _ = PADS["ring"]                                                  # the great ring: whoever comes, comes to its middle
for k in range(8):
    arc_mark(c, 9.1, 12.5, 45 * k, 45 * k + 22.5, SAND.lerp(DYE["ring"], .48), .9)
ring_mark(c, 8.6, 9.1, DYE["ring"], .88); ring_mark(c, 3.1, 3.5, DYE["ring"], .88); ring_mark(c, 0, 1.1, DYE["ring"], .88)
for k in range(8):
    a = 22.5 + 45 * k
    poly_mark(turned((c[0] + cos(radians(a)) * 5.9, c[1] + sin(radians(a)) * 5.9), a, [(0, 1.9), (.42, -.4), (0, -1.9), (-.42, -.4)]), DYE["ring"], .85)
def dashes(a, b, first, second=None):
    """The colours of where a way leads, as strokes along its middle."""
    a, b = np.array(a[:2]), np.array(b[:2])
    long = np.hypot(*(b - a))
    u, n = (b - a) / long, max(2, int(long / 1.5))
    yaw = degrees(math.atan2(u[1], u[0]))
    for k in range(n):
        t = (k + .5) / n
        dye, look = (first, yaw) if second is None or t > .5 else (second, yaw + 180)
        poly_mark(turned(a + u * long * t, look, [(-.2, -.5), (-.2, .22), (0, .5), (.2, .22), (.2, -.5)]), dye, .85)
for a, b in WAYS:
    dashes(*way_ends(a, b), DYE[b], None if a == "hub" else DYE[a])
O = DYE["course"]
poly_mark([(11.2, -7.8), (16.8, -7.8), (16.8, -2.2), (11.2, -2.2)], SAND.lerp(O, .28))                              # the start, a chequered line before it
for k in range(8):
    for j in range(2):
        if (k + j) % 2 == 0:
            poly_mark([(15.6 + j * .6, -7.8 + k * .7), (16.2 + j * .6, -7.8 + k * .7), (16.2 + j * .6, -7.1 + k * .7), (15.6 + j * .6, -7.1 + k * .7)], O)
        else:
            poly_mark([(15.6 + j * .6, -7.8 + k * .7), (16.2 + j * .6, -7.8 + k * .7), (16.2 + j * .6, -7.1 + k * .7), (15.6 + j * .6, -7.1 + k * .7)], CREAM_, .85)
poly_mark(turned((13.9, -5), 0, chevron(1.5, 1.2, .7)), O)
for z in (-8.95, -5.4):                                                 # the lane: two lines and arrows between
    poly_mark([(18.2, z), (30.8, z), (30.8, z + .35), (18.2, z + .35)], O)
for k in range(4):
    poly_mark(turned((20.6 + k * 3., -7), 0, chevron(.95, .8, .45)), O, .85)
c = SWEEPS[0]
ring_mark(c, 0, 4.85, SAND.lerp(O, .28)); ring_mark(c, 4.2, 4.85, O)
for k in range(3):
    arc_mark(c, 2.2 + .0 * k, 2.7, 20 + k * 120, 95 + k * 120, O, .85); a = radians(95 + k * 120)
    poly_mark(turned((c[0] + cos(a) * 2.45, c[1] + sin(a) * 2.45), degrees(a) + 90, [(-.6, 0), (0, .9), (.6, 0)]), O, .85)
poly_mark([(33.7, 5.45), (40.3, 5.45), (40.3, 5.85), (33.7, 5.85)], O); poly_mark([(33.7, 18.12), (40.3, 18.12), (40.3, 18.5), (33.7, 18.5)], O)   # the pond's two banks
poly_mark([(34.3, 19.9), (39.7, 19.9), (39.7, 23.9), (34.3, 23.9)], SAND.lerp(O, .28)); poly_mark(turned((37, 23.2), 95, chevron(1.6, 1.2, .7)), O)
c = HILL                                                                # the top: a sun
ring_mark(c, 0, 3.4, SAND.lerp(O, .28)); ring_mark(c, 3.4, 3.8, O)
for k in range(5, len(SLIDE) - 9, 4):                                  # down the slide
    p, q = SLIDE[k], SLIDE[k + 1]
    poly_mark(turned(p[:2], degrees(math.atan2(q[1] - p[1], q[0] - p[0])), chevron(.85, .6, .38)), O, .85)
for k in range(12):
    a = k * 30 + 15
    poly_mark(turned((c[0] + cos(radians(a)) * 4.35, c[1] + sin(radians(a)) * 4.35), a, [(-.26, -.35), (0, .4), (.26, -.35)]), O)

# ---- the ground -------------------------------------------------------------------------------------------------------------------------

FRONTS = []
_fx, _fz = np.arange(-40, 48, .2), np.arange(-50, 50, .2)
_FX, _FZ = np.meshgrid(_fx, _fz)
_fh = height(_FX.ravel(), _FZ.ravel(), fronts=FRONTS).reshape(_FX.shape)
FRONTS = [(n, out.reshape(_FX.shape), wide.reshape(_FX.shape), np.broadcast_to(np.asarray(top, float).reshape(-1) if np.ndim(top) else np.full(_FX.size, top), (_FX.size,)).reshape(_FX.shape)) for n, out, wide, top in FRONTS]
def lines_of(pieces, step, least=5):
    """Short pieces joined to long lines, with points no closer than step."""
    key = lambda p: (round(p[0] * 40), round(p[1] * 40))
    ends, used, out = {}, set(), []
    for i, (a, b) in enumerate(pieces):
        for p in (a, b):
            ends.setdefault(key(p), []).append(i)
    for i in range(len(pieces)):
        if i in used:
            continue
        used.add(i)
        line = list(pieces[i])
        for end in (True, False):
            while True:
                tip = line[-1] if end else line[0]
                more = [j for j in ends[key(tip)] if j not in used]
                if not more:
                    break
                used.add(more[0])
                a, b = pieces[more[0]]
                nxt = b if key(a) == key(tip) else a
                line = line + [nxt] if end else [nxt] + line
        if len(line) >= least:
            thin = [line[0]]
            for p in line[1:-1]:
                if math.hypot(p[0] - thin[-1][0], p[1] - thin[-1][1]) >= step:
                    thin.append(p)
            out.append(thin + [line[-1]])
    return out
def front_lines(k, by, step=.45):
    """A ledge's outline, by metres outside its edge (or, by None, at its foot), where it is one."""
    _, out, wide, top = FRONTS[k]
    field = out - (wide + .03 if by is None else by)
    def raised(p):
        i, j = int((p[0] - _fx[0]) / .2), int((p[1] - _fz[0]) / .2)
        part = _fh[max(j - 8, 0):j + 9, max(i - 8, 0):i + 9]
        return part.max() - part.min() > .3 and abs(part.max() - top[j, i]) < 1.6 and rim_at(*p) > -1.5
    return lines_of([q for q in contour(field, _fx, _fz) if raised(q[0])], step)
def lay_ground():
    verts, edges = [], []
    def add_line(line, shut):
        k = len(verts)
        verts.extend((float(p[0]), float(p[1])) for p in line)
        edges.extend((k + i, k + i + 1) for i in range(len(line) - 1))
        if shut:
            edges.append((k + len(line) - 1, k))
    bands = []                                                          # the painted lips of the crag's ledges
    for k, (name, out, wide, top) in enumerate(FRONTS):
        for line in front_lines(k, -.03) + front_lines(k, None):
            add_line(line, False)
        if name.startswith("ledge") or name in ("crown", "hill"):
            for line in front_lines(k, -.16) + front_lines(k, -.5):
                add_line(line, False)
            bands.append((out, top))
    for loops, *_ in MARKS:
        for loop in loops:
            add_line(loop, True)
    for c, r, _ in PADS.values():
        add_line(loop_of(*c, r + .02, .7), True)
    for (c, r, _) in (SWEEPS, (HILL, HILL_R, 0)):
        add_line(loop_of(*c, r + .02, .7), True)
    for a, b, half in [(*way_ends(*w), WIDE) for w in WAYS] + [r for r in RAMPS]:        # what is firm ends at a line, so that no triangle leans over it
        u = np.array([b[0] - a[0], b[1] - a[1]]) / math.hypot(b[0] - a[0], b[1] - a[1])
        for side in (-1, 1):
            o = np.array([-u[1], u[0]]) * side * (half + .02)
            add_line(densified([np.array(a[:2]) + o - u * .3, np.array(b[:2]) + o + u * .3], .8, False), False)
    add_line([tuple(p) for p in RIM[::1]], True)
    for rect in (START, LANE, (34, 40, 19.7, 24.4)):
        add_line(densified([(rect[0], rect[2]), (rect[1], rect[2]), (rect[1], rect[3]), (rect[0], rect[3])]), True)
    basin = pond_bed(_FX, _FZ)[0]
    for by in (0., .2):
        for line in lines_of(contour(basin - by, _fx, _fz), .5):
            add_line(line, False)
    rng = np.random.default_rng(12)
    gz_, gx_ = np.gradient(GROUND, near.step)
    steep_ = np.hypot(gx_, gz_)
    def sow(step, wanted):
        xs, zs = np.meshgrid(np.arange(WEST, EAST, step), np.arange(SOUTH, NORTH, step * .87))
        xs = xs + (np.arange(len(xs)) % 2)[:, None] * step / 2 + rng.uniform(-.22, .22, xs.shape) * step
        zs = zs + rng.uniform(-.22, .22, xs.shape) * step
        for x, z in zip(xs.ravel(), zs.ravel()):
            if WEST < x < EAST and SOUTH < z < NORTH and wanted(rim_at(x, z), near.at(steep_, x, z), inside_at(x, z)):
                verts.append((float(x), float(z)))
    coarse = 1.5 if FAST else 1.
    sow(.85 * coarse, lambda r, s, i: r > -3.5 and (i < .3 and (s > .12 or i > -5) or r < 0))
    sow(1.15 * coarse, lambda r, s, i: r > 0 and i >= .3)
    sow(1.35 * coarse, lambda r, s, i: -11 < r <= -3.5)
    sow(2.7 * coarse, lambda r, s, i: r <= -11)
    edge = densified([(WEST, SOUTH), (EAST, SOUTH), (EAST, NORTH), (WEST, NORTH)], 2.7)
    add_line(edge, True)
    co, _, tris, *_ = delaunay_2d_cdt([V(p).to_2d() if len(p) == 3 else __import__("mathutils").Vector(p) for p in verts], edges, [], 1, 1e-4)
    co = np.array([tuple(p) for p in co])
    y, inside, _, rims = height(co[:, 0], co[:, 1], True)
    tris = np.array([t for t in tris if len(t) == 3])
    cx, cz = co[tris, 0].mean(1), co[tris, 1].mean(1)
    face_paint, much = [None] * len(tris), np.zeros(len(tris))
    for _, on, tint, m in MARKS:
        for i in np.nonzero(on(cx, cz))[0]:
            face_paint[i], much[i] = tint, m
    i_, k_ = np.clip(((cx - _fx[0]) / .2).round().astype(int), 0, len(_fx) - 1), np.clip(((cz - _fz[0]) / .2).round().astype(int), 0, len(_fz) - 1)
    ym = y[tris].mean(1)
    for out, top in bands:
        lip = out[k_, i_]
        for i in np.nonzero((lip < -.16) & (lip > -.5) & (np.abs(ym - top[k_, i_]) < .05))[0]:
            face_paint[i], much[i] = O, .9
    points = [V((p[0], h, p[1])) for p, h in zip(co, y)]
    faces, colors = [], []
    pads = [(c, r) for c, r, _ in PADS.values()]
    shades = {}
    def sod(j, up, floor_):
        px, py, pz, w, r = points[j].x, points[j].y, points[j].z, inside[j], rims[j]
        bit, patch = fine_at(px, pz), patch_at(px, pz)
        if wet(px, pz):
            return SILT.lerp(EARTH, clamp(.45 + patch * .6 + bit * .2))
        if up < (.58 if r > .2 else .72):
            return rock_at(px, py, pz, bit).lerp(MOSS_, clamp(.5 * noise.noise(V((px * .2, py * .3, pz * .2))) + (up - .5), 0, .5))
        c = MEADOW.lerp(MEADOW_DARK, clamp(.42 + patch * .85 - bit * .3)).lerp(MEADOW_LIT, clamp(-patch * 1.3 - .1 + clamp((py - 1.5) * .12, 0, .35), 0, .8))
        if r > 0:
            c = c.lerp(LAWN.lerp(LAWN_LIT, clamp(.5 - patch * .7 + bit * .15)), .6)
        bloom = clamp(2.4 * (noise.noise(V((px * .5, 4, pz * .5))) + noise.noise(V((px * .06, 8, pz * .06))) - .5), 0, .14)
        c = c.lerp(WHITE_[1] if px < 6 else BUTTER[2], bloom * (w < 0))
        if w > -.9:                                                     # worn by feet
            worn = clamp((w + .45 - .55 * bit - .45 * noise.noise(V((px * .3, 6, pz * .3)))) * 1.4, 0, .9)
            c = c.lerp(EARTH.lerp(SAND, clamp(.55 - patch * .6)), worn)
        if -12.5 < px < -1 and 27 < pz < 41 and py > 1.4:                  # the slide: grass polished by many seats
            on_it = trail(np.array([px]), np.array([pz]), [SLIDE])[0][0]
            c = c.lerp(LAWN_LIT.lerp(SAND, .45), clamp(on_it * 1.6 + .3, 0, .85))
        d = pond_bed(np.array([px]), np.array([pz]))[0][0] if 29 < px < 43 and 4 < pz < 20 else -9
        if px < 34 and -2.6 < d < 1 and 8 < pz < 16.4:
            c = c.lerp(SAND, clamp(1.1 - abs(d) * .3 + bit * .3, 0, .9))
        return c
    for i, tri in enumerate(tris):
        a, b, c = (points[j] for j in tri)
        normal = (b - a).cross(c - a)
        if normal.y < 0:
            tri, (a, b, c), normal = tri[::-1], (c, b, a), -normal
        normal.normalize()
        tone = .82 + .18 * max(0, normal.dot(SUN)) + random.uniform(-.022, .022) * (1 if normal.y > .7 else 2.2)
        row = []
        for j in tri:
            base = sod(j, normal.y, False)
            if face_paint[i] is not None and normal.y > .72:
                x, z = points[j].x, points[j].z
                wear = clamp(much[i] - .34 * clamp(fine_at(x, z) + .55 * noise.noise(V((x * 1.7, 3, z * 1.7)))) - .06, 0, 1)
                base = EARTH.lerp(SAND, .6).lerp(face_paint[i], wear)
                base = base * (1 + .05 * patch_at(x, z))
            row.append(base * (.8 + .2 * tone if inside[j] > .3 else tone))
        faces.append([int(j) for j in tri]); colors.append(row)
    ground.add(points, faces, colors)
    print("[land] ground", len(faces), "triangles,", len(MARKS), "marks")
lay_ground()

def lay_rail():
    """One closed fence nobody sees, from under the ground to well over anybody's head."""
    ring = RIM[::2]
    heights = [near.at(GROUND, *p) for p in ring]
    n = len(ring)
    y = [max(heights[(i + k) % n] for k in (-2, -1, 0, 1, 2)) for i in range(n)]
    low = [min(min(heights), -1.) - 3.] * n                               # so deep that it closes the valley at every height
    inner = [max(near.at(GROUND, *(p + (np.array(c) - p) / np.hypot(*(np.array(c) - p)) * 1.5)) for c in ((0., 5.),)) for p in ring]
    for i in range(n):
        j = (i + 1) % n
        q = [V((*(ring[a][0],), h, ring[a][1])) for a, h in ((i, low[i]), (i, min(y[i], inner[i] + 3) + 8.5), (j, min(y[j], inner[j] + 3) + 8.5), (j, low[j]))]
        rail.add(q, [[0, 1, 2, 3]], [WHITE]); rail.add(q, [[3, 2, 1, 0]], [WHITE])   # solid from both sides, each with points of its own
lay_rail()

# ---- rock ---------------------------------------------------------------------------------------------------------------------------------

def ledge_stones():
    """The ledges' and cliffs' fronts: blocks of the hill's own rock, a hand's breadth out of the ground."""
    many = 0
    for k, (name, out, wide, top) in enumerate(FRONTS):
        course = name.startswith("ledge") or name in ("crown", "hill")
        for line in front_lines(k, 0., .2):
            spots = np.array(line)
            along = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(spots, axis=0).T))])
            s = random.uniform(0, .4)
            while s < along[-1]:
                w = random.uniform(.95, 1.9)
                p = s + w / 2
                s += w * .93
                if p > along[-1]:
                    break
                x, z = np.interp(p, along, spots[:, 0]), np.interp(p, along, spots[:, 1])
                i, j = int(round((x - _fx[0]) / .2)), int(round((z - _fz[0]) / .2))
                g = np.array([out[j, min(i + 1, len(_fx) - 1)] - out[j, i - 1], out[min(j + 1, len(_fz) - 1), i] - out[j - 1, i]])
                if np.hypot(*g) < 1e-3 or rim_at(x, z) < -1:
                    continue
                nx, nz = g / np.hypot(*g)
                broad = wide[j, i]
                up, foot = ground_at(x - nx * .3, z - nz * .3), ground_at(x + nx * (broad + .35), z + nz * (broad + .35))
                drop = up - foot
                if drop < .4 or drop / max(broad, .3) < 1.4:
                    continue
                beds = max(1, round(drop / 1.45))
                if beds > 1:
                    w *= 1.35; s += w * .24
                for b in range(beds):
                    tall, deep = drop / beds, random.uniform(1., 1.3) + .3 * (beds > 1)
                    front = broad * (b + 1) / beds * (.93 if beds > 1 else .8) + (random.uniform(.05, .16) if beds == 1 else random.uniform(.16, .42))
                    y0 = up - tall * (b + .5) - (.1 if beds == 1 else .13 + tall * .06 if b == 0 else .05)
                    at = (x + nx * (front - deep / 2) + random.uniform(-.1, .1), y0, z + nz * (front - deep / 2))
                    rock(at, (w * (1.08 if beds == 1 else 1.2), tall * (1.02 if beds == 1 else 1.12) + .1, deep), degrees(math.atan2(nx, nz)) + random.uniform(-7, 7), random.uniform(-3, 3), random.uniform(-2.5, 2.5), n=20 if beds > 1 else 16, flat=.88, bevel=.05 if course and beds == 1 else 0)
                    many += 1
    print("[land] stones in the ledges", many)
ledge_stones()
def rocks():
    """Slabs standing in the steep ground beyond the rim, bed above bed; then boulders."""
    gz_, gx_ = np.gradient(GROUND, near.step)
    steep, count, level = np.hypot(gx_, gz_), 0, -5.
    while level < 17:
        bed_, here = random.uniform(1.7, 2.5), []
        for a, b in contour(GROUND[::2, ::2] - level, near.x[0, ::2], near.z[::2, 0]):
            x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
            if not (-52 < x < 60 and -20 < z < 66) or rim_at(x, z) > -.5 or rim_at(x, z) < -15 or random.random() < .12:
                continue
            i, k = int((x - near.x0) / near.step), int((z - near.z0) / near.step)
            s = steep[k, i]
            if s < 1. or gz_[k, i] < -.35 * s or wet(x, z, .8):
                continue
            w = random.choice((random.uniform(1.6, 2.6), random.uniform(2.4, 3.6), random.uniform(3.4, 4.8)))
            if any(abs(x - p) < 5 and math.hypot(x - p, z - q) < (w + r) * .44 for p, q, r in here) or noise.noise(V((x * .15, level, z * .15))) > .42:
                continue
            nx, nz = -gx_[k, i] / s, -gz_[k, i] / s
            deep, tall = random.uniform(1.5, 2.6), bed_ * random.uniform(1.05, 1.4)
            back = deep * .5 - random.uniform(.1, .6)
            cx, cz, cy = x - nx * back, z - nz * back, level + bed_ * .45 + random.uniform(-.4, .3)
            if any(rim_at(cx - nz * w * e + nx * deep * f, cz + nx * w * e + nz * deep * f) > -.12 for e in (-.5, 0, .5) for f in (-.5, 0, .5)) or veils(cx, cz, w / 2, cy + tall / 2):
                continue
            crest = max(ground_at(clamp(x - nx * e, WEST, EAST), clamp(z - nz * e, SOUTH, NORTH)) for e in (.6, 1.4, 2.4))
            cy = min(cy, crest - tall / 2 + .25)
            here.append((x, z, w)); count += 1
            rock((cx, cy, cz), (w, tall, deep), degrees(math.atan2(nx, nz)) + random.uniform(-10, 10), random.uniform(-3, 2), random.uniform(-2, 2), n=20, flat=.88, bevel=0)
        level += bed_ * .8
    placed = tries = 0
    while placed < 50 and tries < 30000:
        tries += 1
        x, z = random.uniform(-44, 52), random.uniform(-50, 52)
        h, r = ground_at(x, z), random.uniform(.25, .6) if random.random() < .8 else random.uniform(.8, 1.3)
        inner = rim_at(x, z) > 0
        if inner and r > .5 or -r - .4 < rim_at(x, z) < .3 or rim_at(x, z) < -12 or inside_at(x, z) > -1.1 or inner and h > 2.6 or veils(x, z, r, h + r * 1.2) or wet(x, z, .5) or max(abs(ground_at(x + 1, z) - h), abs(ground_at(x, z + 1) - h)) > (.35 if inner else 1.1):
            continue
        rock((x, h + r * .2, z), (r * 2, r * random.uniform(1.1, 1.7), r * random.uniform(1.4, 2)), random.uniform(0, 180), random.uniform(-14, 14), random.uniform(-14, 14), n=11, bevel=0)
        if inner:
            block(x, h - .2, z, r * 1.5, r * .9 + .2, r * 1.5)
        placed += 1
    shore = tries = 0
    while shore < 34 and tries < 9000:                                  # stones the water has rounded
        tries += 1
        x, z, r = random.uniform(30, 46), random.uniform(4, 42), random.uniform(.2, .5)
        if wet(x, z, .6) and not wet(x, z) and inside_at(x, z) < -.7:
            shore += 1; rock((x, ground_at(x, z) + r * .15, z), (r * 2.2, r * 1.2, r * 1.8), random.uniform(0, 180), n=13, bevel=.05)
    print("[land] slabs", count, "boulders", placed)
rocks()

# ---- water ----------------------------------------------------------------------------------------------------------------------------------

def stream(line, foamy=0., speed=.5, more=1.2):
    """A ribbon of water along a line: vertex red is foam, green how fast it runs; uvs are metres."""
    points, faces, colors, uvs, along, n = [], [], [], [], 0., 7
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
            shore = lambda j: clamp(.5 - 1.3 * abs(points[j].y - ground_at(points[j].x, points[j].z)), 0, .5)
            faces.append(f); colors.append([V((clamp(foamy + shore(j)), speed, 0)) for j in f])
    water.add(points, faces, colors, uvs)
stream(FEED[::2], .15, .9, .7); stream(BROOK[::2], .1, .8, .7)
stream([p for p in LEAVE[::2] if p[0] > 43.6], .04, .6, .9)
def pond():
    xs, zs = np.arange(30.6, 42.6, .6), np.arange(5.6, 18.6, .6)
    points = [V((x, WATER, z)) for z in zs for x in xs]
    deep = [WATER - ground_at(p.x, p.z) for p in points]
    foot = V((FALLS[1][1][0], WATER, FALLS[1][1][1]))
    foam = [clamp(.55 - 1.6 * abs(d), 0, .55) + clamp(1 - (p - foot).length / 2.4) * .6 for p, d in zip(points, deep)]
    faces, colors, n = [], [], len(xs)
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            f = [k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1]
            if max(deep[j] for j in f) > 0:
                faces.append(f); colors.append([V((clamp(foam[j]), .22, 0)) for j in f])
    water.add(points, faces, colors, [(p.x, -p.z) for p in points])
pond()
def waterfall(top, foot, wide):
    """The brook comes over a lip of rock in three strands and breaks on the stones below."""
    a, b = V((top[0], top[2] + .05, top[1])), V((foot[0], foot[2] + .05, foot[1]))
    d = V((b.x - a.x, 0, b.z - a.z)); d.normalize()
    side = V((-d.z, 0, d.x))
    for off, w, out in ((0, wide * 1.5, 1.), (-wide * .8, wide * .5, .86), (wide * .8, wide * .6, .92)):
        rows = [[a.lerp(b, t ** DROP * out) * 1. + V((0, (a.y + (b.y - a.y) * t) - (a.y + (b.y - a.y) * t ** DROP * out), 0)) + side * (off + (e - .5) * w * (1 + .25 * t)) + d * .1 * sin(e * 5 + off) for e in rows_(6)] for t in rows_(9)]
        pts, fs, cs = [p for r in rows for p in r], [], []
        for k in range(8):
            for i in range(5):
                f = [k * 6 + i, (k + 1) * 6 + i, (k + 1) * 6 + i + 1, k * 6 + i + 1]
                q, r, s = (pts[j] for j in f[:3])
                if (r - q).cross(s - q).dot(d + V((0, .6, 0))) < 0:
                    f = f[::-1]
                fs.append(f); cs.append([V((.3 + .6 * (j // 6) / 8, 1., 0)) for j in f])
        falls.add(pts, fs, cs, [((p - a).dot(side), -p.y) for p in pts])
    for _ in range(7):
        t, r = random.uniform(0, 6.3), random.uniform(0, wide * 1.1)
        lump(clouds, b + V((cos(t) * r, random.uniform(-.05, .1), sin(t) * r * .7)), random.uniform(.12, .26), lin("eef6fb"), squash=.5, n=8, bevel=0, ao=.1, jitter=.02)
    for s in (-1, 1):
        for k in range(max(2, int((a.y - b.y) / 1.7))):
            p = a.lerp(b, .12) + side * s * (wide + random.uniform(.8, 1.2))
            if rim_at(p.x, p.z) < -.6:
                rock((p.x, b.y + .5 + k * 1.7, p.z), (1.6, 2.1, 1.6), random.uniform(0, 90), n=15)
for q in FALLS:
    waterfall(*q)

# ---- floors, ways and walls ---------------------------------------------------------------------------------------------------------------------

ring_floor(0., 0., 0., 5.4, PAVERS, ((2.2, .45), (4.95, .45)), MOSS_, .06)
for r in (2.22, 2.63):
    inlaid(0., 0., 0., r, gaps=.3)
for name in ("strikes", "echo", "timing", "ring"):                     # from the hub's middle a line of its own colour leads to each place
    (x0, z0, _), _ = way_ends("hub", name)
    d = V((x0, 0, z0)).normalized()
    side = V((-d.z, 0, d.x)) * .16
    for a, b in ((2.75, 4.85), (5.5, 8.1)):
        for k in range(3):
            p, q = d * (a + (b - a) * (k + .08) / 3), d * (a + (b - a) * (k + .92) / 3)
            y = V((0, .042, 0)) if a < 5 else V((0, .014, 0))
            gold([p - side + y, p + side + y, q + side + y, q - side + y], DYE[name] * 1.05)
for k in range(44):                                                     # a kerb round the hub's lawn, open where the ways leave
    a = 2 * pi * k / 44
    x, z = cos(a) * 9.25, sin(a) * 9.25
    if inside_at(x, z) < -.1:
        stone(stones, (x, ground_at(cos(a) * 9.1, sin(a) * 9.1) - .06, z), (1.24, .26, .42), 90 - degrees(a), rough=.03, chips=1, tint=random.choice(MASONRY), bevel=.035, ao=.1)
for name, (c, r, y) in PADS.items():                                    # every pad has a rim of long stones, some in its colour
    if name == "hub":
        continue
    n = int(2 * pi * r / 1.55)
    for k in range(n):
        a = 2 * pi * (k + .5) / n
        x, z = c[0] + cos(a) * (r + .24), c[1] + sin(a) * (r + .24)
        if inside_at(c[0] + cos(a) * (r + .5), c[1] + sin(a) * (r + .5)) > -.4:
            continue
        stone(stones, (x, y - .07, z), (1.5, .27, .44), 90 - degrees(a), rough=.03, chips=1, tint=DYE[name].lerp(MASONRY[0], .25) if k % 4 == 0 else random.choice(MASONRY), bevel=.035, ao=.1)
for a, b in WAYS:                                                       # stepping stones worn into the ways, clear of the strokes in their middle
    p, q = way_ends(a, b)
    long = math.hypot(q[0] - p[0], q[1] - p[1])
    d = ((q[0] - p[0]) / long, (q[1] - p[1]) / long)
    for s in (-1, 1):
        t = .5
        while t < long - .4:
            x, z = p[0] + d[0] * t - d[1] * s * random.uniform(1.1, 1.6), p[1] + d[1] * t + d[0] * s * random.uniform(1.1, 1.6)
            t += random.uniform(.9, 1.4)
            if random.random() < .72:
                r = random.uniform(.34, .52)
                loop = [(x + cos(e) * r * random.uniform(.85, 1.1), z + sin(e) * r * random.uniform(.75, 1.)) for e in np.arange(0, 6.2, .9)]
                hull(stones, [V((u, ground_at(u, v) + h, v)) for u, v in loop for h in (.02, -.12)], random.choice(PAVERS).lerp(MOSS_, random.uniform(0, .2)), bevel=.02, ao=.06, jitter=.05)

def dry_wall():
    """The field wall round the valley: a coping over rough courses, lower where the camera looks over it, built up where the land falls away; none where a hillside stands."""
    ring = np.concatenate([RIM, RIM[:1]])
    along = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(ring, axis=0).T))])
    total, many = along[-1], 0
    def spot(s):
        s = s % total
        x, z = np.interp(s, along, ring[:, 0]), np.interp(s, along, ring[:, 1])
        u = np.array([np.interp(s + .4, along, ring[:, 0]) - np.interp(s - .4, along, ring[:, 0]), np.interp(s + .4, along, ring[:, 1]) - np.interp(s - .4, along, ring[:, 1])])
        u = u / np.hypot(*u)
        o = np.array([u[1], -u[0]])
        if rim_at(x + o[0], z + o[1]) > 0:
            o = -o
        level, beyond = ground_at(x - o[0] * .3, z - o[1] * .3), [ground_at(x + o[0] * r, z + o[1] * r) for r in (.9, 1.8, 2.6)]
        if x > 36 and 19 < z < 38 or beyond[1] > level + 1.35 or wet(x + o[0] * .6, z + o[1] * .6, .4):
            return None
        tall = (.62 if o[1] < -.35 else 1.05 if o[1] < .5 else 1.3) * (1 + .3 * noise.noise(V((x * .12, 3, z * .12))))
        cx, cz = x + o[0] * .42, z + o[1] * .42
        while tall > .35 and veils(cx, cz, .5, level + tall + .1) > 1:
            tall -= .15
        return cx, cz, o, level, tall, max(min(min(beyond), level) - .15, level - 2.6), degrees(math.atan2(u[0], u[1])) + 90
    spots = {}
    at = lambda s: spots.setdefault(round(s / .35), spot(round(s / .35) * .35))
    for course in range(-6, 4):
        s = random.uniform(0, .8)
        while s < total:
            wide = random.uniform(.75, 1.45)
            q = at(s + wide / 2)
            s += wide
            if q is None:
                continue
            cx, cz, o, level, tall, foot, yaw = q
            low = course * .45
            high = min(.45, tall - low)
            if level + low + .45 < foot or high < .16:
                continue
            lean = max(0, -low) * .09
            stone(stones, (cx + o[0] * lean, level + low + high / 2, cz + o[1] * lean), (wide * .985, high * .99, .56 if low > -.3 else .8), yaw + random.uniform(-1.6, 1.6), rough=.05, chips=random.choice((0, 1, 1)) if low > -.3 else 0,
                  tint=random.choice(MASONRY).lerp(highland.DEEP, clamp(-low * .05, 0, .3)), bevel=0, ao=.18, moss=.3 if low < .2 else .06)
            many += 1
            if tall - low <= .45 + .16 and tall > .3:
                stone(stones, (cx, level + tall + .05, cz), (wide * 1.02, .14, .74), yaw, rough=.025, chips=1, tint=MASONRY[2] * random.uniform(.94, 1.03), bevel=.03, ao=.05, moss=.1)
    print("[land] stones in the wall", many)
dry_wall()
s_ = 0.
for p, q in zip(RIM, np.roll(RIM, -1, 0)):                              # beside the crag no wall but standing stones, a step higher with every ledge
    s_ += np.hypot(*(q - p))
    if p[0] > 36 and 21.6 < p[1] < 37.4 and s_ > 1.15:
        s_, u = 0., (q - p) / np.hypot(*(q - p))
        o = np.array([u[1], -u[0]]) * (1 if rim_at(p[0] + u[1], p[1] - u[0]) < rim_at(*p) else -1)
        x, z = p + o * .62
        level = ground_at(*(p - o * .4))
        low = min(level, ground_at(x + o[0], z + o[1])) - .4
        high = level + random.uniform(.7, 1.15)
        rock((x, (low + high) / 2, z), (random.uniform(1.5, 1.9), high - low, 1.1), degrees(math.atan2(o[0], o[1])) + random.uniform(-8, 8), random.uniform(-4, 4), random.uniform(-4, 4), n=18, bevel=.05)

# ---- flags, straw, posts ------------------------------------------------------------------------------------------------------------------------------

def pole_(x, z, tall, dye, y=None, solid_=True):
    y = ground_at(x, z) if y is None else y
    stone(stones, (x, y + .06, z), (.62, .34, .62), random.uniform(0, 90), rough=.03, chips=2, tint=random.choice(MASONRY), bevel=.04)
    tube(stones, (x, y, z), (x, y + tall, z), .075, .055, TIMBERS[2], n=7, bevel=0, ao=.1)
    for h in (.5, 1.1):
        tube(stones, (x, y + h, z), (x, y + h + .3, z), .1, .1, dye, n=8, bevel=0, ao=0)
    lump(stones, (x, y + tall + .1, z), .13, highland.GOLD_LIT, squash=1.2, n=8, bevel=0, ao=0)
    if solid_ and rim_at(x, z) > -.2:
        block(x, y - .2, z, .3, 3., .3)
    return y
def flag_(x, z, tall, dye, wide=1.7, high=1.05, away=1, y=None, stripe=None):
    """A flag in a place's colour, a cream stripe along its middle, forked at its end."""
    y, stripe = pole_(x, z, tall, dye, y), stripe or CREAM_
    phase = random.uniform(0, 6)
    hang = lambda u, v: V((x + away * (.06 + u * wide), y + tall - .08 - v * high * (1 - .28 * u) - .12 * u * u + .07 * sin(phase + u * 5), z + .2 * u * sin(phase + u * 4.6)))
    rows = [[hang(u - (.2 * (1 - abs(2 * v - 1)) if u == 1 else 0), v) for v in (0, .36, .64, 1)] for u in rows_(8)]
    for turn in (-1, 1):
        for i, tint in enumerate((dye, stripe, dye)):
            sheet(cloth, [[r[i], r[i + 1]] for r in rows], lambda p, t=tint: t * (1.04 if turn < 0 else .8) * (.94 + .1 * sin(phase + (p.x - x) * 3.4)), lambda c: V((0, 0, turn)))
def bunting(a, b, tints, sag=.55):
    """A line of pennants between two poles."""
    line = [V(a).lerp(V(b), t) - V((0, sag * 4 * t * (1 - t), 0)) for t in rows_(9)]
    for p, q in zip(line, line[1:]):
        tube(stones, p, q, .018, .018, ROPE, n=4, bevel=0, ao=0)
    long = (V(b) - V(a)).length
    d, n = (V(b) - V(a)).normalized(), int(long / .62)
    for k in range(n):
        t = (k + .5) / n
        p, tint, sway = V(a).lerp(V(b), t) - V((0, sag * 4 * t * (1 - t), 0)), tints[k % len(tints)], random.uniform(-.14, .14)
        tri = [p - d * .22, p + d * .22, p + V((sway * .4, -.55, sway))]
        cloth.add(tri, [[0, 1, 2]], [tint]); cloth.add(tri, [[2, 1, 0]], [tint * .82])
def bales(x, z, yaw, layers=1, wide=2):
    """Straw in bound bales, side by side and stacked: something to jump onto."""
    y, a = ground_at(x, z), radians(yaw)
    for j in range(layers):
        n = wide - j
        for k in range(n):
            o = (k - (n - 1) / 2) * 1.32
            c = V((x + cos(a) * o, y + .38 + j * .78, z - sin(a) * o))
            box(stones, c, (1.27, .78, .9), yaw + random.uniform(-3, 3), tint=random.choice(STRAW), bevel=.09, ao=.25, jitter=.08)
            for e in (-.32, .32):
                box(stones, c + V((cos(a) * e, 0, -sin(a) * e)), (.05, .81, .93), yaw, tint=TIMBERS[0], bevel=0, ao=0)
        block(x, y - .2 + j * .78, z, 1.3 * n, .98 if j == 0 else .78, .92, yaw)
open_ground = lambda x, z, by=.5: inside_at(x, z) < -by and rim_at(x, z) > by
def beside_pad(name, bearing, by=1.):
    c, r, _ = PADS[name]
    return c[0] + cos(radians(bearing)) * (r + by), c[1] + sin(radians(bearing)) * (r + by)
for name, bearings in (("strikes", (28, 62, 118, 152, -38)), ("leaps", (32, 62, 98, 140, 205)), ("echo", (42, 68, 112, 138)), ("timing", (55, 95, 140, 328)), ("ring", (62, 32, 118, 148, -20, 200)), ("hub", (128, 68, 205))):
    tall = 3.5
    for b in bearings:
        x, z = beside_pad(name, b, 1.05)
        if not open_ground(x, z, .45):
            print("[land] no room for a flag at", name, b)
            continue
        south = sin(radians(b)) < 0
        flag_(x, z, 2.1 if south else tall, DYE[name] if name != "hub" else CREAM_, 1.1 if south else 1.7, .7 if south else 1.05, 1 if cos(radians(b)) >= -.3 else -1, None, highland.GOLD if name == "hub" else None)
for a, b, names in ((("strikes", 62), ("strikes", 118), ("strikes", "hub")), (("leaps", 62), ("leaps", 98), ("leaps", "hub")), (("echo", 68), ("echo", 112), ("echo", "hub")), (("timing", 55), ("timing", 95), ("timing", "hub"))):
    p, q = (beside_pad(*e, 1.05) for e in (a, b))
    bunting((p[0], ground_at(*p) + 3.3, p[1]), (q[0], ground_at(*q) + 3.3, q[1]), [DYE[n] for n in names] + [CREAM_])
for x, z in ((10.4, -8.9), (17.5, -10.), (24.5, -10.), (31.4, -10.2), (32.4, 4.8), (41.6, 4.8), (32.7, 18.9), (40.8, 25.3)):     # the course's posts
    y, tall = ground_at(x, z), 1.5
    tube(stones, (x, y - .2, z), (x, y + tall, z), .13, .11, TIMBERS[2], n=8, bevel=0, ao=.15)
    for h, tint in ((.35, CREAM_), (.7, O), (1.05, CREAM_), (1.32, O)):
        tube(stones, (x, y + h, z), (x, y + h + .2, z), .15, .15, tint, n=8, bevel=0, ao=0)
    if rim_at(x, z) > 0:
        block(x, y - .2, z, .3, 1.9, .3)
for a, b in (((17.5, -10.), (24.5, -10.)), ((24.5, -10.), (31.4, -10.2))):
    rope((a[0], ground_at(*a) + 1.2, a[1]), (b[0], ground_at(*b) + 1.2, b[1]), .3, .03, 6)
for x, z, tall, away in ((33.1, 36.9, 2.9, 1), (28.6, 40.4, 3., 1), (12.4, 44.2, 3., -1), (6.6, 45.4, 3.2, 1), (-1.2, 44.8, 3.2, -1), (13.6, -1.4, 2.8, 1)):
    if rim_at(x, z) > .3:
        flag_(x, z, tall, O, 1.4, .85, away)
    else:
        print("[land] no room for the course's flag", x, z)
for x, z, yaw, layers, wide in ((-12.4, 3.6, 20, 1, 2), (-14., 5.6, 70, 2, 2), (-31.6, 16., 60, 2, 2), (-9.8, 19.2, -20, 1, 2), (17.4, 10.6, 30, 1, 2), (-5.4, -15.6, -25, 1, 2), (8.4, -12.4, 20, 2, 2), (17.4, 32.4, -12, 1, 2), (27.6, 11., 15, 1, 2), (-34.2, -6.4, 85, 1, 2), (26.4, -11.8, 12, 1, 2)):
    if open_ground(x, z, .95) and abs(ground_at(x + .8, z) - ground_at(x - .8, z)) < .7:
        bales(x, z, yaw, layers, wide)
    else:
        print("[land] no room for straw at", x, z, round(inside_at(x, z), 2), round(rim_at(x, z), 2))
def rack(x, z, yaw):
    """Staves and practice blades on a frame."""
    y, put = ground_at(x, z), frame((x, ground_at(x, z), z), yaw)
    for s in (-1, 1):
        box(stones, put((s * .9, .6, 0)), (.12, 1.3, .12), yaw, tint=TIMBERS[1], bevel=.02)
    box(stones, put((0, 1.1, 0)), (2., .1, .14), yaw, tint=TIMBERS[2], bevel=.02)
    for k in range(4):
        o = -.65 + k * .42
        tube(stones, put((o, .05, -.2)), put((o + .05, 1.75, 0)), .028, .028, PLANK[2], n=5, bevel=0); box(stones, put((o + .05, 1.86, .02)), (.07, .3, .03), yaw, tint=lin("c9ccd6"), bevel=.01, ao=0)
    block(x, y - .1, z, 2.1, 1.6, .5, yaw)
for x, z, yaw in ((-32.4, 6.6, 35), (17.6, -26., -60), (12.2, 28.6, 25)):
    if open_ground(x, z, .8):
        rack(x, z, yaw)
    else:
        print("[land] no room for a rack at", x, z)
def deck(x, z, w, d, tall, yaw=0., dye=None):
    """A platform of planks on posts, to leap up to and down from: tall above the ground under its middle."""
    y, put = ground_at(x, z), frame((x, ground_at(x, z) + tall, z), yaw)
    n = max(3, round(w / .42))
    for k in range(n):
        box(stones, put((-w / 2 + (k + .5) * w / n, -.05, random.uniform(-.03, .03))), (w / n * .95, .1, d), yaw, tint=random.choice(PLANK), bevel=.015, ao=0, jitter=.05)
    for s in (-1, 1):
        box(stones, put((0, -.17, s * (d / 2 - .16))), (w * .98, .16, .14), yaw, tint=TIMBERS[1], bevel=0, ao=0)
        box(stones, put((0, -.03, s * (d / 2 + .02))), (w, .12, .06), yaw, tint=dye or O, bevel=0, ao=0)
        for e in (-1, 1):
            a = put((e * (w / 2 - .16), -.1, s * (d / 2 - .16)))
            tube(stones, (a.x, ground_at(a.x, a.z) - .2, a.z), a, .13, .11, TIMBERS[2], n=7, bevel=0, ao=.25)
        a, b = put((-w / 2 + .16, -.2, s * (d / 2 - .16))), put((w / 2 - .16, -tall + .15, s * (d / 2 - .16)))
        tube(stones, a, b, .05, .05, TIMBERS[0], n=5, bevel=0, ao=0)
    block(x, y - .3, z, w, tall + .3, d, yaw)
for q in ((13.2, 4.2, 3., 2.4, 1.2, 8), (14.8, 7., 2.4, 2.2, 2.3, -6), (-8.6, -13.4, 2.6, 2.4, 1.2, -14), (-10.6, -10.9, 2.2, 2.2, 2.3, 10), (-27.2, 32., 2.8, 2.2, 1.2, 35)):
    if open_ground(q[0], q[1], 1.35):
        deck(*q)
    else:
        print("[land] no room for a deck at", q[:2], round(inside_at(*q[:2]), 2), round(rim_at(*q[:2]), 2))
def pavilion(x, z, s=1., y=None):
    """A roof on six posts where one sits and watches."""
    y = max(ground_at(x + a, z + b) for a in (-2, 0, 2) for b in (-2, 0, 2)) + .2 if y is None else y
    for k in range(3):
        n = 14 - 2 * k
        for i in range(n):
            a = 2 * pi * (i + .5 * (k % 2)) / n
            stone(stones, (x + cos(a) * (2.5 + .1 * k) * s, y - .25 - k * .5, z + sin(a) * (2.5 + .1 * k) * s), (1.2 * s, .5, .8), 90 - degrees(a), rough=.04, chips=1, tint=random.choice(MASONRY), bevel=0, ao=.2, moss=.2)
    hull(stones, [V((x + cos(a) * 2.6 * s, y + h, z + sin(a) * 2.6 * s)) for a in np.arange(0, 6.2, .4) for h in (.02, -.3)], PAVERS[0], bevel=.04, ao=.1)
    for i in range(6):
        a = pi / 6 + i * pi / 3
        tube(stones, (x + cos(a) * 2.1 * s, y, z + sin(a) * 2.1 * s), (x + cos(a) * 2.1 * s, y + 2.7 * s, z + sin(a) * 2.1 * s), .15 * s, .12 * s, TIMBERS[i % 3], n=7, bevel=0)
    roof(stones, (x, y + 2.7 * s, z), 4. * s, 4. * s, 2.1 * s, .7 * s, .3 * s, .1 * s, steps_=6, sides=5, snow=9, tints=TERRA, eave=TIMBERS[1])
    lump(stones, (x, y + 5. * s, z), .22 * s, highland.GOLD_LIT, squash=1.3, n=10, bevel=0, ao=0)
pavilion(-24.6, 41.4, 1.); pavilion(-40.6, 13., .95); pavilion(29.6, -20.4, .9)

# ---- plants -----------------------------------------------------------------------------------------------------------------------------------------------

trees = []
def tree(x, z, tall, bloom, y=None, real=0, wide=1.):
    """An old fruit tree: a trunk that turns, limbs that reach out, clouds of petals. real is how many single flowers it has."""
    y, turn = ground_at(x, z) if y is None else y, random.uniform(0, 6.3)
    lean = V((cos(turn), 0, sin(turn))) * tall * .08
    line_ = [V((x, y - .4, z)), V((x, y + tall * .16, z)) + lean * .7, V((x, y + tall * .32, z)) - lean * .2, V((x, y + tall * .46, z)) + lean * .5]
    for k, (p, q) in enumerate(zip(line_, line_[1:])):
        tube(woods, p, q, tall * (.06 - .012 * k), tall * (.05 - .012 * k), random.choice(TRUNK), n=7, bevel=0, ao=.2)
    trees.append((x, z))
    puffs, n = [], 6
    for k in range(n):
        a = k * 2 * pi / n + turn + random.uniform(-.3, .3)
        tip = line_[3] + V((cos(a) * tall * random.uniform(.3, .46) * wide, tall * random.uniform(.08, .28), sin(a) * tall * random.uniform(.3, .46) * wide))
        tube(woods, line_[2 + k % 2], tip, tall * .022, tall * .009, TRUNK[k % 2], n=4, bevel=0)
        for j in range(3):
            puffs.append((tip + V((random.gauss(0, .07), random.gauss(.03, .04), random.gauss(0, .07))) * tall, tall * random.uniform(.1, .15)))
        if random.random() < .5:
            lump(woods, tip + V((0, -tall * .05, 0)), tall * .08, random.choice(LEAVES), squash=.7, n=6, bevel=0, ao=.4, jitter=.08)
    for _ in range(6):
        puffs.append((line_[3] + V((random.gauss(0, .15) * wide, random.uniform(.18, .32), random.gauss(0, .15) * wide)) * tall, tall * random.uniform(.12, .17)))
    for c, r in puffs:
        lump(woods, c, r, random.choice(bloom), squash=.74, n=9, bevel=0, ao=.3, jitter=.035)
    for _ in range(real):                                              # single flowers on the side one sees
        c, r = random.choice(puffs)
        d = V((random.gauss(0, 1), abs(random.gauss(0, 1)) + .1, random.gauss(-.6, .8))).normalized()
        flower(woods, c + V((d.x, d.y * .74, d.z)) * r * .98, random.uniform(.11, .17), up=d, tint=random.choice(bloom) * 1.04, cup=.12)
    if rim_at(x, z) > -.6:
        block(x, y - .2, z, tall * .13, 3., tall * .13)
def cypress(x, z, tall):
    y = ground_at(x, z)
    tube(woods, (x, y - .3, z), (x, y + tall * .2, z), .14, .12, TRUNK[0], n=6, bevel=0)
    for k in range(5):
        t = k / 5
        lump(woods, (x, y + tall * (.2 + t * .75), z), tall * (.13 - .085 * t), LEAVES[2] * random.uniform(.82, 1.02), squash=1.7, n=9, bevel=0, ao=.35)
    trees.append((x, z))
def birch(x, z, tall):
    """A light green tree: what isn't in blossom."""
    y, tint = ground_at(x, z), random.choice(LEAVES[:2])
    tube(woods, (x, y - .3, z), (x + random.uniform(-.3, .3), y + tall * .5, z), tall * .035, tall * .025, lin("d9cdc0"), n=6, bevel=0, ao=.2)
    for k in range(7):
        a, r = k * 2.4 + x, tall * (.2 if k else 0)
        lump(woods, (x + cos(a) * r, y + tall * (.5 + .06 * k), z + sin(a) * r), tall * random.uniform(.16, .23) * (1.1 - .05 * k), tint * random.uniform(.92, 1.14), squash=.85, n=10, bevel=0, ao=.4)
    trees.append((x, z))
clear = lambda x, z, r: all(math.hypot(x - p, z - q) > r for p, q in trees)
level_ = lambda x, z, d=.8: max(abs(ground_at(x + d, z) - ground_at(x - d, z)), abs(ground_at(x, z + d) - ground_at(x, z - d))) / 2
# Those that frame a place, inside the valley.
FRAMES = [(15.4, 28.8), (26.6, 28.2), (21.6, 16.6), (23.2, 19.4)]        # there TrainingCourseBuilder hangs its lamps
inner = tries = 0
while inner < 11 and tries < 60000:                                     # some inside the valley, where they hide nobody
    tries += 1
    x, z, tall = random.uniform(-36, 45), random.uniform(-46, 46), random.uniform(3.6, 4.8)
    if rim_at(x, z) < .9 or inside_at(x, z) > -1.5 or not clear(x, z, 7) or level_(x, z) > .25 or wet(x, z, 1.4) or ground_at(x, z) > 3 or veils(x, z, tall * .36, ground_at(x, z) + tall * .85) > 4 \
            or any(math.hypot(x - p, z - q) < 3.6 for p, q in FRAMES) or any(math.hypot(x - q["at"][0], z - q["at"][2]) < 1.2 + q["size"][0] / 2 for q in SOLIDS) or any(abs(_h) < .7 for _h in (float(knoll(np.array([x]), np.array([z]), k)[0][0]) for k in range(len(KNOLLS)))):
        continue
    inner += 1; tree(x, z, tall, WHITE_ if noise.noise(V((x * .05, 1, z * .05))) > 0 else ROSE_, None, 0 if FAST else 50)
print("[land]", inner, "trees inside", [(round(p), round(q)) for p, q in trees])
def sow_trees(many, make, reach, low, high, apart, r=2.2, most=1):
    placed = tries = 0
    while placed < many and tries < 40000:
        tries += 1
        x, z, tall = random.uniform(-58, 64), random.uniform(-52, 64), random.uniform(low, high)
        w = rim_at(x, z)
        if not -reach < w < -r or not clear(x, z, apart) or level_(x, z) > .75 or wet(x, z, 1.6) or any(math.hypot(x - p, z - q) < 5 for p, q in ((-24.6, 41.4), (-40.6, 13.), (29.6, -20.4))) or veils(x, z, tall * .35, ground_at(x, z) + tall * .9) > most:
            continue
        placed += 1; make(x, z, tall)
    print("[land]", placed, "of", many, make.__name__)
def blossom(x, z, tall):
    tree(x, z, tall, WHITE_ if noise.noise(V((x * .04, 1, z * .04))) > 0 else ROSE_, None, 0)
sow_trees(16 if FAST else 24, blossom, 11, 4.4, 6.2, 5.2); sow_trees(20, birch, 22, 4.5, 7., 4.4); sow_trees(18, cypress, 18, 5., 8., 3.)

def tuft(x, y, z, n, tall, tints):
    for _ in range(n):
        a, h = random.uniform(0, 6.3), tall * random.uniform(.6, 1.1)
        d, s, w = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a))), random.uniform(.03, .055)
        root, c = V((x, y - .03, z)) + d * random.uniform(0, .22), random.choice(tints) * random.uniform(.9, 1.12)
        plants.add([root - s * w, root + s * w, root + V((0, h, 0)) + d * h * random.uniform(.15, .6)], [[0, 1, 2]], [[c * .7, c * .7, c * 1.15]])
GRASS_ = [MEADOW, MEADOW_LIT, LAWN_LIT, LEAVES[1]]
def blooms(x, y, z, r, n, tints, tall=.4):
    for _ in range(n):
        a, q = random.uniform(0, 6.3), random.uniform(0, 1) ** .5 * r
        p = V((x + cos(a) * q, 0, z + sin(a) * q))
        p.y = ground_at(p.x, p.z) + tall * random.uniform(.6, 1.1)
        flower(plants, p, random.uniform(.09, .15), up=V((random.gauss(0, .3), 1, random.gauss(-.5, .3))), tint=random.choice(tints))
        tuft(p.x, ground_at(p.x, p.z), p.z, 2, tall * .8, LEAVES)
def bush(x, z, r, bloom):
    y = ground_at(x, z)
    for _ in range(int(3 + r * 3)):
        a, q = random.uniform(0, 6.3), random.uniform(0, r)
        lump(woods, (x + cos(a) * q, y + r * random.uniform(.2, .6), z + sin(a) * q), r * random.uniform(.38, .55), random.choice(LEAVES), squash=.8, n=8, bevel=0, ao=.4)
    for _ in range(int(4 + r * 5) if bloom else 0):
        a, q = random.uniform(0, 6.3), random.uniform(0, 1) ** .5 * r
        lump(woods, (x + cos(a) * q, y + r * (1.1 - .6 * (q / r) ** 2), z + sin(a) * q), random.uniform(.12, .22), random.choice(bloom), squash=.85, n=6, bevel=0, ao=.3)
def bare(x, z):
    """On the hill's painted top, or on the slide."""
    return math.hypot(x - HILL[0], z - HILL[1]) < 5.1 or -12 < x < 0 and 27 < z < 41 and trail(np.array([x]), np.array([z]), [SLIDE])[0][0] > .2
def scatter(many, box_, wanted, make):
    placed = tries = 0
    many = many // 3 if FAST else many
    while placed < many and tries < many * 120:
        tries += 1
        x, z = random.uniform(*box_[:2]), random.uniform(*box_[2:])
        if wanted(x, z):
            placed += 1; make(x, z)
    return placed
ALL = (-46, 54, -54, 56)
def bushes(x, z):
    r = random.uniform(.45, .95)
    return -9 < rim_at(x, z) < -1.7 and clear(x, z, 1.6) and not wet(x, z, .7) and level_(x, z) < .8 and not veils(x, z, r, ground_at(x, z) + r * 1.4) and noise.noise(V((x * .1, 9, z * .1))) > -.1
counts = [scatter(70, ALL, bushes, lambda x, z: bush(x, z, random.uniform(.45, .95), random.choice((None, ROSE_, WHITE_, LILAC)))),
          scatter(180, ALL, lambda x, z: (.15 < rim_at(x, z) < 1.3 or -3 < rim_at(x, z) < -1.1) and inside_at(x, z) < -.7 and not wet(x, z, .3) and level_(x, z) < .5 and not bare(x, z) and noise.noise(V((x * .2, 11, z * .2))) > -.05,
                  lambda x, z: blooms(x, 0, z, .5, random.randrange(3, 6), (WHITE_, LILAC, ROSE_, BUTTER)[int(abs(noise.noise(V((x * .07, 3, z * .07)))) * 12) % 4], .3)),
          scatter(620, ALL, lambda x, z: rim_at(x, z) > .3 and inside_at(x, z) < -.5 and not bare(x, z) and not wet(x, z, .2) and level_(x, z, .3) < .22 and noise.noise(V((x * .24, 17, z * .24))) > .05,
                  lambda x, z: flower(plants, (x, ground_at(x, z) + .08, z), random.uniform(.08, .13), up=V((random.gauss(0, .15), 1, random.gauss(-.15, .15))), tint=random.choice(WHITE_ if random.random() < .6 else BUTTER), cup=.1)),
          scatter(1750, ALL, lambda x, z: rim_at(x, z) > -8 and inside_at(x, z) < -.35 and not bare(x, z) and not wet(x, z, .25) and level_(x, z, .3) < .35 and noise.noise(V((x * .16, 5, z * .16))) > -.15,
                  lambda x, z: tuft(x, ground_at(x, z), z, random.randrange(5, 9), random.uniform(.18, .42), GRASS_))]
def petal(x, z):
    y, a, s = ground_at(x, z) + .035, random.uniform(0, 6.3), random.uniform(.07, .13)
    d, e, c = V((cos(a), 0, sin(a))) * s, V((-sin(a), 0, cos(a))) * s * .6, V((x, y, z))
    up = [c - d, c + e, c + d, c - e]
    if (up[1] - up[0]).cross(up[2] - up[0]).y < 0:
        up = up[::-1]
    plants.add(up, [[0, 1, 2, 3]], [random.choice(WHITE_ if noise.noise(V((x * .04, 1, z * .04))) > 0 else ROSE_)])
counts.append(scatter(1500, ALL, lambda x, z: rim_at(x, z) > -3 and not wet(x, z) and level_(x, z, .3) < .3 and (min(math.hypot(x - p, z - q) for p, q in trees) < 4.2 or random.random() < .16) and noise.noise(V((x * .22, 2, z * .22))) > -.1, petal))
for _ in range(16):                                                     # reeds where the pond is quiet
    x, z = random.choice(((31.9, 7.4), (32.4, 16.8), (41.9, 8.), (41.8, 12.5)))
    x, z = x + random.gauss(0, .4), z + random.gauss(0, .5)
    for _ in range(5):
        p = V((x + random.gauss(0, .15), ground_at(x, z), z + random.gauss(0, .15)))
        tall = random.uniform(.8, 1.3)
        tube(plants, p, p + V((random.gauss(0, .1), tall, random.gauss(0, .1))), .02, .012, LEAVES[2], n=3, bevel=0, ao=.3)
        if random.random() < .4:
            tube(plants, p + V((0, tall * .8, 0)), p + V((0, tall * .98, 0)), .045, .04, TRUNK[0], n=5, bevel=0, ao=0)
for x, z in ((34.4, 16.2), (39.8, 7.6), (35.2, 8.), (40.2, 12.8), (34.2, 13.4)):   # lily leaves, clear of the stepping stones' line
    for _ in range(4):
        px, pz, r = x + random.gauss(0, .45), z + random.gauss(0, .45), random.uniform(.18, .32)
        a0 = random.uniform(0, 6)
        plants.add([V((px, WATER + .03, pz))] + [V((px + cos(a0 - t) * r, WATER + .03, pz + sin(a0 - t) * r)) for t in np.linspace(.3, 6, 9)], [[0, i, i + 1] for i in range(1, 9)], [random.choice(LEAVES) * random.uniform(.95, 1.15)] * 8)
    flower(plants, (x, WATER + .1, z), .2, tint=ROSE_[3], cup=.5)
print("[land] trees", len(trees), "bushes, verges, daisies, tufts, petals", counts)

# ---- the country beyond ---------------------------------------------------------------------------------------------------------------------------------------

def lay_far():
    xs, zs = spread((-400, -100, 20), (-100, 106, 8.5), (106, 420, 20)), spread((-200, -96, 20), (-96, 100, 8.5), (100, 480, 17))
    x, z = np.meshgrid(xs, zs)
    y = far_height(x, z)
    inner = (x > WEST + 5) & (x < EAST - 5) & (z < NORTH - 5) & (z > SOUTH + 5)
    rim_ = height(np.clip(x, WEST + 1, EAST - 1).ravel(), np.clip(z, SOUTH + 1, NORTH - 1).ravel()).reshape(x.shape)
    off = np.maximum(np.maximum(WEST - x, x - EAST), np.maximum(z - NORTH, SOUTH - z))
    blend = smooth(46, 0, off)
    y = np.where(inner, -90, y * (1 - blend) + (rim_ - .7) * blend)
    points, faces, colors, n = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())], [], [], len(xs)
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            for q in ([k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1], [k * n + i, (k + 1) * n + i + 1, k * n + i + 1]):
                a, b, c = (points[j] for j in q)
                if min(a.y, b.y, c.y) < -60:
                    continue
                normal, m = (b - a).cross(c - a).normalized(), (a + b + c) / 3
                rock_ = CRAG_[int(m.y / 5 + 3 * noise.noise(m * .02)) % 5]
                top = MEADOW.lerp(MEADOW_DARK, clamp(.5 + noise.noise(m * .02))).lerp(LAWN_LIT, clamp(1.6 * noise.noise(m * .03), 0, .6)).lerp(ROSE_[3], clamp(2.4 * noise.noise(m * .035) - .7, 0, .5))
                top = top.lerp(lin("eef2fb"), clamp((m.y - 92) / 26 + .3 * noise.noise(m * .05)))
                faces.append(q)
                colors.append(aired(rock_.lerp(top, clamp((normal.y - .62) * 5)) * (.76 + .3 * max(0, normal.dot(SUN)) + random.uniform(-.02, .02)), m.x, m.z))
    far.add(points, faces, colors)
    for _ in range(90):                                                 # woods on the slopes
        px, pz = random.uniform(-150, 150), random.uniform(70, 190)
        if WEST + 4 < px < EAST - 4 and pz < NORTH - 4:
            continue
        i, k = np.searchsorted(xs, px) - 1, np.searchsorted(zs, pz) - 1
        py, r, tint = min(y[k, i], y[k + 1, i], y[k, i + 1], y[k + 1, i + 1]), random.uniform(3, 6), random.choice(LEAVES if random.random() < .7 else ROSE_)
        for _ in range(3):
            lump(distant, (px + random.gauss(0, 3), py + r * .6, pz + random.gauss(0, 3)), r * random.uniform(.6, 1), tint * random.uniform(.9, 1.1), squash=.8, n=6, bevel=0, ao=.35)
lay_far()
HORIZON, LOW_, MIDDLE_, ZENITH = lin("fdf0df"), lin("dbe4f6"), lin("a6c3ee"), lin("779ede")
def heaven(p):
    e = clamp((p.y + 10) / 420)
    c = HORIZON.lerp(LOW_, clamp(e * 6)).lerp(MIDDLE_, clamp((e - .1) * 3)).lerp(ZENITH, clamp((e - .35) * 1.8))
    return c.lerp(lin("ffffff"), clamp(2.1 * noise.noise(V((p.x * .004, p.y * .02, p.z * .004))) - .15) * clamp(1.1 - e * 1.6) * .8)
sheet(sky, [[(sin(a) * cos(e) * 760, sin(e) * 760 - 30, cos(a) * cos(e) * 760) for a in np.linspace(-pi, pi, 45)] for e in np.radians([-8, 0, 3, 6, 10, 15, 22, 33, 48, 66, 89])], heaven, lambda c: V((0, 60, 0)) - c)
highland.MIST = lin("c6d2f2")
for x, y, z, r in ((-210, 150, 430, 32), (120, 165, 520, 34), (250, 140, 440, 28), (-40, 190, 560, 26), (40, 110, 560, 24), (-330, 120, 260, 28), (330, 110, 200, 26)):
    cloud(x, y, z, r, 7, air=True)
for _ in range(7):
    cloud(random.uniform(-260, 260), random.uniform(34, 60), random.uniform(230, 380), random.uniform(14, 22), 5, air=True)

# ---- out ----------------------------------------------------------------------------------------------------------------------------------------------------------

def tiles(module, size=46.):
    """The module cut into squares, so that the game only draws those in view."""
    parts, k = {}, 0
    for f in module.faces:
        n = len(f)
        key = tuple(int(math.floor(-sum(module.verts[i][a] for i in f) / n / size + .5)) for a in (0, 1))
        key = tuple(max(-1, min(1, a)) for a in key)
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
def reach(s):
    """How far one of the boxes gets into the pads, the ways and the course."""
    a, (w, _, d) = radians(s["yaw"]), s["size"]
    return max(inside_at(s["at"][0] + cos(a) * u * w + sin(a) * v * d, s["at"][2] - sin(a) * u * w + cos(a) * v * d) for u in np.linspace(-.5, .5, 5) for v in np.linspace(-.5, .5, 5))
wrong = [s for s in SOLIDS if reach(s) > -.12]
if wrong:
    raise SystemExit(f"[land] boxes stand on firm ground: {wrong}")
whole = (ground, cliffs, stones, woods, plants, cloth, far, sky, clouds, water, falls, rail)
print("[land] triangles", sum(m.tris() for m in whole), {m.name[3:]: m.tris() for m in whole}, "solids", len(SOLIDS))
modules = [*tiles(ground), *tiles(cliffs), *tiles(stones), *tiles(woods), *tiles(plants), cloth, far, sky, clouds, water, falls, rail]
OUT = ROOT / "FBX"
if FAST:
    objects = {m.name: m.build() for m in modules}
else:
    OUT.mkdir(parents=True, exist_ok=True)
    for old in OUT.glob("TG_*.fbx"):
        old.unlink()
    objects = export(OUT, modules)
    (OUT / "places.json").write_text(json.dumps({"solids": SOLIDS}, indent=1), encoding="utf-8")
objects["TG_Rail"].hide_render = objects["TG_Rail"].hide_viewport = True
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=sys.argv[sys.argv.index("fast") + 1] if FAST else str(ROOT / "TrainingGroundLand.blend"), compress=True)
