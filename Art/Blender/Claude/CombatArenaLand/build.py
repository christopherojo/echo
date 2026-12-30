"""The combat arena's land: a round theatre older than the kingdoms, gone back to the hills, as one sculpted land (docs/DECISIONS.md D51).

Warm paving in rings, terraces that change their colour with their height (green, straw, heather), old masonry in the east, rock in the
west, red and gold woods all round, and six mouths in the colours of the kingdoms.
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=01,02]] [fast]
The shape of the ground is in land.py, what stands on it in dress.py, the previews in views.py; rock and sheets are ../highland.py's, in this land's own colours. "fast" writes no files.

Coordinates are Unity's own (x east, y up, z north, metres) and every module lies at the origin:
  AR_Land    the ground, solid                              AR_Land_Arch  the two arches, solid     AR_Land_Seats  rows of seats, solid
  AR_Paving  the floor's stones, 1 cm over the ground       AR_Wall  what holds the terraces up     AR_Cliff  rock
  AR_Stone   gateways, columns, the ring, poles             AR_Plants  trees, grass, leaves, banners
  AR_Far     the country beyond (its air is painted on)     AR_Sky, AR_Cloud
  AR_Rail    never shown: the edge of the walkable ground, straight up, as collision
AR_Stone1 to AR_Stone8 are the stones in the floor that move: the origin of each is the middle of its top.
places.json says where those go and what else is solid.
"""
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
from land import R, FLOOR, LEVELS, HOLLOW, HOLLOW_R, RAIL, MOUTHS, STONES, ARCHES, WAYS, RAMPS, tiers, level_of, ways, height, far_height

FAST = "fast" in sys.argv
random.seed(389)
some = lambda *hs: [lin(h) for h in hs]
def palette(**names):
    for n, v in names.items():
        setattr(highland, n, v)
        globals()[n] = v
palette(CRAG=some("b08a74", "c4a084", "9c7a70", "d0ae8c", "ab8574"), WARM=lin("d6a878"), DEEP=lin("5c4a68"),
        SNOW=lin("b3a052"), SNOW_BLUE=lin("8a8f49"), PACKED=lin("c9ab82"), GROUT=lin("8d7060"), MIST=lin("d9d0d8"),
        MASON=some("cdb195", "bea087", "d9c1a2", "b2947f", "c8a78e"), GOLD=lin("b0803f"), GOLD_LIT=lin("e4bd72"))
PAVE = some("cbb29a", "c0a58f", "d5bfa6", "b89b89", "c9ac97")
GRASS = [some("7f9446", "8fa34c", "6f843f", "9dab55"), some("8d9a48", "a3a851", "7e8c42", "b0ac57"), some("c2a552", "d1b663", "b09349", "d9c177"), some("94607a", "a8718a", "7f5068", "b98a94")]
EARTH, EARTH_DARK, LEAFMOULD = lin("b08a68"), lin("6d5148"), lin("a8643f")
MAPLE = some("a8403a", "c05a3e", "8c3238", "d07a48")
AMBER_ = some("d09a3e", "dfb352", "b97f34", "ead07a")
RUST = some("b8643a", "cd8246", "9a4d34", "dca35a")
OLIVE_ = some("7d8a40", "94a04c", "68773a", "adb35c")
KINGDOMS = {                                          # a colour, its shade and its light
    "tide": some("3e7f88", "2a5a66", "86b9b5"), "wood": some("5c7d46", "3f5a38", "a8bd74"), "peak": some("9e3a46", "6f2734", "d98f7a"),
    "forge": some("b3643c", "7d4130", "e0a468"), "fen": some("7d6aa6", "554878", "b9a8d6"), "crown": some("d8c08c", "a5854f", "f3e6c0"),
}
BY_MOUTH = ["wood", "fen", "forge", "crown", "peak", "tide"]            # in the order of land.MOUTHS
LINEN = lin("e9dcc6")
UP = V((0, 1, 0))

mats = {n: material("AR_" + n, "ffffff") for n in ("ground", "painted", "leafy", "far", "sky", "cloud", "unseen")}
module = lambda name, mat, kind=Module: kind("AR_" + name, mats[mat])
ground, paving, walls, cliffs = module("Land", "ground"), module("Paving", "ground"), module("Wall", "ground"), module("Cliff", "ground")
arch, seats, stones, plants = module("Land_Arch", "painted"), module("Land_Seats", "painted"), module("Stone", "painted"), module("Plants", "leafy")
far, sky, clouds, rail = module("Far", "far"), module("Sky", "sky", Soft), module("Cloud", "cloud", Soft), module("Rail", "unseen")
MOVING = [module(f"Stone{i + 1}", "painted") for i in range(len(STONES))]
PLACES = {"solids": [], "stones": []}
r3 = lambda *v: [round(float(x), 3) for x in v]
def solid(x, y, z, w, h, d, yaw=0.):
    """Something nobody walks through: a box standing on y."""
    PLACES["solids"].append({"at": r3(x, y + h / 2, z), "size": r3(w, h, d), "yaw": round(float(yaw), 1)})

near = Survey(-64, 64, -64, 66)
FIELDS = tiers(near.x, near.z)
LEVEL = level_of(FIELDS)
GROUND, OPEN = height(near.x, near.z, LEVEL), ways(near.x, near.z)[0]
RAMP = land.trail(near.x, near.z, RAMPS)[0]
PATCH, FINE = rough(near.x, near.z, 6, 73), rough(near.x, near.z, 1.4, 77, 2)
look = lambda field: (lambda x, z: near.at(field, x, z))
open_at, ramp_at, ground_at, patch_at, fine_at = look(OPEN), look(RAMP), look(GROUND), look(PATCH), look(FINE)
field_at = [look(f) for f in FIELDS]
inside_at = lambda x, z: RAIL - math.hypot(x, z)
exact = lambda x, z: float(height(x, z)[0])
n3 = lambda x, y, z, s=1.: noise.noise(V((x * s, y * s, z * s)))
free = lambda x, z, by=0: True
AIR = lin("dfc9cf")
def aired(c, x, z):
    return c.lerp(AIR, (1 - math.exp(-max(0, math.hypot(x, z) - 62) / 260)) * .93)
highland.settle(inside_at=inside_at, path_at=ground_at, ground_at=ground_at, patch_at=patch_at, fine_at=fine_at, built_at=lambda x, z: 1, free=free, aired=aired,
                cliffs=cliffs, stones=stones, plants=plants, lights=stones, far=far, clouds=clouds)
distant = highland.distant

def hides(x, z, top):
    """Whether something this tall would stand between the camera (looking north, 36 degrees down) and somebody walking."""
    return any(inside_at(x + side, z + back) > .3 and top - ground_at(x + side, z + back) > back * .72 + .7 for back in np.arange(.6, 16, .6) for side in (-.8, .8))

# ---- colours of the ground -------------------------------------------------------------------------------------------------

def tint_at(level, x, z):
    """What grows on a terrace: green below, straw on the second, heather on the third, so that one sees from above how high it is."""
    four, a, b = GRASS[level], n3(x, 1, z, .33), n3(x + 40, 7, z, .9)
    c = four[0].lerp(four[1], clamp(.5 + a * 1.5)).lerp(four[2], clamp(-b * 1.3 - .1))
    # Brush strokes: long, all combed the same way down the hill.
    r, t = math.hypot(x, z), math.atan2(x, z)
    stroke = noise.noise(V((t * 26, r * .8, level * 5.)))
    return c.lerp(four[3], clamp(stroke * 1.7 - .25))

def outside_tint(x, z, y):
    """The hills beyond: bracken, gold grass and green."""
    a, b = n3(x, 3, z, .13), n3(x, 9, z, .5)
    c = GRASS[2][0].lerp(GRASS[0][0], clamp(.45 + a * 2.2))
    return c.lerp(RUST[1], clamp(b * 1.4 - .05) * .75).lerp(GRASS[2][1], clamp(-b * 1.2 - .2))

def paint_ground(x, y, z, level, t, h, up, tone):
    r, open_, bit, patch = math.hypot(x, z), open_at(x, z), fine_at(x, z), patch_at(x, z)
    if up < .62 and r > 24:
        return highland.rock_at(x, y, z, bit) * tone
    if r < 13.9:
        c = EARTH_DARK.lerp(GRASS[0][2], clamp(.3 + patch * .9 + (r - 11) * .12)).lerp(tint_at(0, x, z), clamp((r - 12.5) / 1.1))
        for (sx, sz), q, _ in STONES:
            if math.hypot(x - sx, z - sz) < q + .3:
                c = EARTH_DARK * .55
        return c
    c = tint_at(level, x, z)
    ramp = ramp_at(x, z)
    if ramp > -.4 and level < 3:
        # A ramp takes on the colour of where it leads.
        c = c.lerp(tint_at(min(3, max(level, int(np.searchsorted(LEVELS, y - .05)))), x, z), clamp(ramp + .4) * .8)
    # Trodden: the ways out of the mouths, the hollow, and up every ramp.
    trod = max(clamp((open_ - .35 + bit * .9 + patch * .5) / 1.3) * (1 if r > 14 else 0), clamp((ramp - .35 + bit * .5) / .5) * .55)
    if level == 0 or ramp > 0:
        c = c.lerp(EARTH.lerp(PACKED, clamp(.5 + bit)), trod * .85)
    c = c.lerp(EARTH, clamp(bit * 1.6 - .75) * .5)
    if r > 24.3:
        c = c.lerp(outside_tint(x, z, y), clamp((r - 24.3) / 2.2))
    # In the corner under a wall it is dark; the edge above it catches the light.
    for k in range(3):
        rise = h[k + 1] - h[k]
        if rise > .3 and r < 26:
            if level <= k:
                c = c * (1 - .42 * clamp(1 + t[k] / .95) ** 1.5 * clamp(rise))
            if level == k + 1:
                c = c.lerp(LINEN, .30 * clamp(1 - t[k] / .55) * clamp(rise))
    return c * tone

# ---- the ground --------------------------------------------------------------------------------------------------------------

RISERS = []                                                            # (p, q, level below, level above, towards the low side)

def lay_ground():
    step, half = .44, 26.4
    line = np.arange(-half, half + .01, step)
    n = len(line)
    x, z = np.meshgrid(line, line)
    rng = np.random.default_rng(72)
    r = np.hypot(x, z)
    loose = np.where((r > 14.6) & (np.abs(x) < half - .1) & (np.abs(z) < half - .1), .27 * step, 0)
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    t = tiers(x, z)
    t = np.where(np.abs(t) < 1e-4, 1e-4, t)
    h = np.stack([height(x, z, np.full(x.shape, k)) for k in range(4)])
    # The border lies on the straight lines of the coarse land outside.
    for k in range(4):
        for edge in (h[k][0], h[k][-1], h[k][:, 0], h[k][:, -1]):
            i = np.arange(n)
            edge[:] = np.interp(i, i[::4], edge[::4])
    index, points, faces, colors, cuts = {}, [], [], [], {}

    def corner(v, y):
        key = (round(v[0], 3), round(y, 3), round(v[1], 3))
        if key not in index:
            index[key] = len(points)
            points.append(V((v[0], y, v[1])))
        return index[key]

    def lay(poly):
        level = max([k + 1 for k in range(3) if sum(v[2 + k] for v in poly) > 0], default=0)
        ys = [v[5 + level] for v in poly]
        ring = [V((v[0], y, v[1])) for v, y in zip(poly, ys)]
        normal = sum(((p - ring[0]).cross(q - ring[0]) for p, q in zip(ring[1:], ring[2:])), V((0, 0, 0)))
        if normal.length < 1e-7:
            return
        normal.normalize()
        tone = .84 + .16 * max(0, normal.dot(SUN)) + random.uniform(-.022, .022)
        # Two corners can fall together where a cut runs through one; a face that names a corner twice would be lost in the export.
        ring = {}
        for v, y in zip(poly, ys):
            ring.setdefault(corner(v, y), (v, y))
        if len(ring) > 2:
            faces.append(list(ring))
            colors.append([paint_ground(v[0], y, v[1], level, v[2:5], v[5:9], normal.y, tone) for v, y in ring.values()])
        for i, p in enumerate(poly):
            q = poly[(i + 1) % len(poly)]
            if any(p[2 + k] == 0 and q[2 + k] == 0 for k in range(3)):
                key = tuple(sorted(((round(p[0], 3), round(p[1], 3)), (round(q[0], 3), round(q[1], 3)))))
                cuts.setdefault(key, []).append((level, p, q, V((sum(v[0] for v in poly) / len(poly), 0, sum(v[1] for v in poly) / len(poly)))))

    def split(poly, k):
        if k == 3:
            lay(poly)
            return
        f = [v[2 + k] for v in poly]
        if min(f) >= 0 or max(f) <= 0:
            split(poly, k + 1)
            return
        for side in (1, -1):
            out = []
            for i, p in enumerate(poly):
                q = poly[(i + 1) % len(poly)]
                if p[2 + k] * side >= 0:
                    out.append(p)
                if p[2 + k] * q[2 + k] < 0:
                    # The same point from both triangles beside an edge: always reckoned from the same end.
                    a, b = (p, q) if (p[0], p[1]) < (q[0], q[1]) else (q, p)
                    s = a[2 + k] / (a[2 + k] - b[2 + k])
                    m = [u + (w - u) * s for u, w in zip(a, b)]
                    m[2 + k] = 0.
                    out.append(tuple(m))
            if len(out) >= 3:
                split(out, k + 1)

    data = [[(float(x[k, i]), float(z[k, i]), *(float(t[j][k, i]) for j in range(3)), *(float(h[j][k, i]) for j in range(4))) for i in range(n)] for k in range(n)]
    big = {}
    for k in range(0, n - 1, 4):
        for i in range(0, n - 1, 4):
            if r[k:k + 5, i:i + 5].max() < 13.2:
                big[k, i] = True
                lay([data[k][i], data[k + 4][i], data[k + 4][i + 4], data[k][i + 4]])
    for k in range(n - 1):
        for i in range(n - 1):
            if (k // 4 * 4, i // 4 * 4) in big:
                continue
            a, b, c, d = data[k][i], data[k + 1][i], data[k + 1][i + 1], data[k][i + 1]
            lv = lambda v: v[5 + max([j + 1 for j in range(3) if v[2 + j] > 0], default=0)]
            for tri in ((a, b, c), (a, c, d)) if abs(lv(a) - lv(c)) <= abs(lv(b) - lv(d)) else ((a, b, d), (b, c, d)):
                split(list(tri), 0)
    for key, sides in cuts.items():
        if len(sides) != 2 or sides[0][0] == sides[1][0]:
            continue
        low, high = sorted(sides, key=lambda s: s[0])
        p, q = low[1], low[2]
        lo, hi = [p[5 + low[0]], q[5 + low[0]]], [p[5 + high[0]], q[5 + high[0]]]
        if max(hi[0] - lo[0], hi[1] - lo[1]) < .01:
            continue
        a, b, c, d = (V((p[0], lo[0], p[1])), V((q[0], lo[1], q[1])), V((q[0], hi[1], q[1])), V((p[0], hi[0], p[1])))
        away = low[3] - V((p[0], 0, p[1]))
        ring = [a, b, c, d]
        if (b - a).cross(d - a).dot(away) < 0 and (c - b).cross(d - b).dot(away) <= 0:
            ring = [b, a, d, c]
        shade = lambda v, up: highland.rock_at(v.x, v.y, v.z) * (.88 if up else .5)
        faces.append([len(points) + i for i in range(4)])
        points.extend(ring)
        colors.append([shade(v, i > 1) for i, v in enumerate(ring)])
        RISERS.append((V((p[0], 0, p[1])), V((q[0], 0, q[1])), low[0], high[0], away))
    # The land outside, four times as coarse.
    big_ = step * 4
    wide, deep = np.arange(-half - big_ * 22, half + big_ * 22 + .1, big_), np.arange(-half - big_ * 22, half + big_ * 24 + .1, big_)
    X, Z = np.meshgrid(wide, deep)
    Y = height(X, Z)
    for k in range(len(deep) - 1):
        for i in range(len(wide) - 1):
            mx, mz = (wide[i] + wide[i + 1]) / 2, (deep[k] + deep[k + 1]) / 2
            if max(abs(mx), abs(mz)) < half or mz < -48 or abs(mx) > 40 + max(0, mz + 20) * .5:
                continue
            q = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            flat = abs(Y[q[0]] - Y[q[2]]) <= abs(Y[q[1]] - Y[q[3]])
            for tri in ((0, 1, 2), (0, 2, 3)) if flat else ((0, 1, 3), (1, 2, 3)):
                a, b, c = (V((X[q[j]], Y[q[j]], Z[q[j]])) for j in tri)
                normal = (b - a).cross(c - a).normalized()
                tone = .84 + .16 * max(0, normal.dot(SUN)) + random.uniform(-.03, .03)
                faces.append([corner((v.x, v.z), v.y) for v in (a, b, c)])
                colors.append([paint_ground(v.x, v.y, v.z, 0, (-9, -9, -9), (0, 0, 0, 0), normal.y, tone) for v in (a, b, c)])
    ground.add(points, faces, colors)
lay_ground()

def lay_rail():
    turn = np.linspace(0, 2 * pi, 121)
    for a, b in zip(turn[:-1], turn[1:]):
        points = [V((sin(t) * RAIL, y, cos(t) * RAIL)) for t in (a, b) for y in (-2., 13.)]
        rail.add(points, [[0, 1, 3, 2]], [WHITE])        # one sheet for each side
        rail.add(points, [[2, 3, 1, 0]], [WHITE])
lay_rail()
exec(compile((ROOT / "dress.py").read_text(encoding="utf8"), str(ROOT / "dress.py"), "exec"))

# ---- out --------------------------------------------------------------------------------------------------------------------------------------------

modules = [ground, arch, seats, paving, walls, cliffs, stones, plants, far, sky, clouds, rail] + MOVING
modules = [m for m in modules if m.faces]
print("[land]", {m.name: m.tris() for m in modules}, "total", sum(m.tris() for m in modules))
if FAST:
    objects = {m.name: m.build() for m in modules}
else:
    objects = export(ROOT / "FBX", modules)
    (ROOT / "FBX" / "places.json").write_text(json.dumps(PLACES, indent=1), encoding="utf8")
for i, (at, _, _) in enumerate(STONES):
    objects[f"AR_Stone{i + 1}"].location = V((-at[0], -at[1], 0))
objects["AR_Rail"].hide_render = objects["AR_Rail"].hide_viewport = True
if not FAST:
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "CombatArenaLand.blend"), compress=True)
if "preview" in sys.argv:
    exec(compile((ROOT / "views.py").read_text(encoding="utf8"), str(ROOT / "views.py"), "exec"))
print("PASS")
