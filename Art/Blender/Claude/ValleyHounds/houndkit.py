"""What the two Hounds are made with: their skeleton, shells of glazed porcelain with a mended crack in them, and hair.

A shell is a smooth plate cut from any surface: it is thick, crowned in the middle and rounded at its edge. It gives back
a function that finds points on its outside, so that cracks lie exactly on the glaze. Hair is broad pointed locks (lock).
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1] / k) for k in (".", "HighmarchFoes", "FenlightFoes", "GreenwoodFoes")]
from woodfoes import *
import toonkit

ROOT = Path(__file__).resolve().parent
HEART = []       # what burns in the ribs: a mesh and a material of its own
FLAME = []       # Dusk's hair where it dissolves, its bright edges and the shards: a mesh of its own, see-through
ramp = lambda x, a, b: clamp((x - a) / (b - a))
soft = lambda t: t * t * (3 - 2 * t)

# ---- skeleton: shared by both dogs -----------------------------------------------------------------------------------------
HUB, FRONT, WAIST = V((0, -.10, 1.24)), V((0, -.17, 1.36)), V((0, -.42, 1.37))      # the body turns here; the back bends at the other two
NECK, MID, SKULL, JAW = V((0, .52, 1.37)), V((0, .75, 1.56)), V((0, .945, 1.705)), V((0, .975, 1.650))
F, U = V((0, .950, -.312)).normalized(), V((0, .312, .950)).normalized()      # along the muzzle, and up from the brow
on_head = lambda x, d, h: SKULL + X * x + F * d + U * h
FORE = dict(blade=(.095, .27, 1.445), arm=(.180, .505, 1.105), fore=(.184, .300, .815), wrist=(.164, .350, .245), toe=(.164, .430, .048), tip=(.164, .545, .012))
HIND = dict(thigh=(.130, -.545, 1.245), shank=(.188, -.320, .850), hock=(.168, -.765, .425), toe=(.168, -.700, .048), tip=(.168, -.585, .012))
at_ = lambda table, part, s: V((table[part][0] * s, table[part][1], table[part][2]))
TAIL_ = [V((0, -.775, 1.335)), V((0, -.960, 1.225)), V((0, -1.115, 1.095)), V((0, -1.260, 1.020)), V((0, -1.410, 1.035)), V((0, -1.580, 1.100))]
EAR = {s: (V((s * .080, .930, 1.768)), V((s * .150, .815, 1.670)), V((s * .172, .690, 1.540)), V((s * .182, .540, 1.450))) for s in (1, -1)}
TAG = V((0, .752, 1.352))
SCARF = [V((-.130, .560, 1.480)), V((-.215, .430, 1.500)), V((-.225, .280, 1.515)), V((-.205, .110, 1.525))]
MANE = [(V((0, .860, 1.755)), V((0, .640, 1.660)), "neck_2"), (V((0, .690, 1.640)), V((0, .460, 1.555)), "neck_1"), (V((0, .480, 1.510)), V((0, .230, 1.510)), "chest")]
RUFF = [V((0, .700, 1.300)), V((0, .745, 1.080)), V((0, .710, .860))]
BREECH = {s: (V((s * .165, -.600, 1.130)), V((s * .172, -.750, .880))) for s in (1, -1)}
CORE = V((0, -.020, 1.185))
SIDES = (("r", 1), ("l", -1))

BONES = [("root", (0, 0, 0), (0, 0, .2), None), ("body", HUB, HUB + Y * .2, "root"), ("chest", FRONT, FRONT + Y * .4, "body"), ("rump", WAIST, WAIST - Y * .3, "body"),
         ("neck_1", NECK, MID, "chest"), ("neck_2", MID, SKULL, "neck_1"), ("head", SKULL, SKULL + F * .4, "neck_2"), ("jaw", JAW, JAW + F * .3, "head"),
         ("heart", CORE, CORE + Z * .15, "chest"), ("tag", TAG, TAG - Z * .1, "neck_1"), ("shards", HUB + Z * .3, HUB + Z * .5, "body")]
for q, s in SIDES:
    BONES += [(f"ear_{q}_{i + 1}", EAR[s][i], EAR[s][i + 1], "head" if i == 0 else f"ear_{q}_{i}") for i in range(3)]
BONES += [(f"tail_{i + 1}", TAIL_[i], TAIL_[i + 1], "rump" if i == 0 else f"tail_{i}") for i in range(5)]
BONES += [(f"scarf_{i + 1}", SCARF[i], SCARF[i + 1], "neck_1" if i == 0 else f"scarf_{i}") for i in range(3)]
BONES += [(f"mane_{i + 1}", a, b, up) for i, (a, b, up) in enumerate(MANE)]
BONES += [(f"ruff_{i + 1}", RUFF[i], RUFF[i + 1], "chest" if i == 0 else "ruff_1") for i in range(2)]
for table, top in ((FORE, "chest"), (HIND, "rump")):
    names_ = list(table)
    for q, s in SIDES:
        for i, part in enumerate(names_[:-1]):
            name = part if part != "toe" else ("toe_f" if table is FORE else "toe_b")
            BONES.append((f"{name}_{q}", at_(table, part, s), at_(table, names_[i + 1], s), top if i == 0 else f"{names_[i - 1]}_{q}"))
BONES += [(f"breech_{q}", *BREECH[s], f"thigh_{q}") for q, s in SIDES]
# What swings after the body: bones, joints, whether it hangs (1) or keeps to the body (0), how far the wind takes it, how stiff it is (radians a second), how loose.
SWING = {f"ear_{q}": ([f"ear_{q}_{i}" for i in (1, 2, 3)], EAR[s], .55, 1.0, 19., .72) for q, s in SIDES}
SWING.update({"scarf": ([f"scarf_{i}" for i in (1, 2, 3)], SCARF, .75, 1.1, 16., .60), "tail": ([f"tail_{i}" for i in range(1, 6)], TAIL_, 0., .25, 24., .80),
              "ruff": (["ruff_1", "ruff_2"], RUFF, .60, .55, 20., .65), **{f"mane_{i + 1}": ([f"mane_{i + 1}"], (a, b), .62, .30, 20., .65) for i, (a, b, _) in enumerate(MANE)},
              **{f"breech_{q}": ([f"breech_{q}"], BREECH[s], .22, .45, 20., .65) for q, s in SIDES}})
SWINGING = {b for names, *_ in SWING.values() for b in names}

# ---- lines and surfaces -----------------------------------------------------------------------------------------------------
def curve(points, n=6):
    """A smooth line through points, n steps to each stretch."""
    q = [V(p) for p in points]
    q = [q[0] * 2 - q[1]] + q + [q[-1] * 2 - q[-2]]
    out = []
    for i in range(1, len(q) - 2):
        for k in range(n):
            t = k / n
            out.append(.5 * (2 * q[i] + (q[i + 1] - q[i - 1]) * t + (2 * q[i - 1] - 5 * q[i] + 4 * q[i + 1] - q[i + 2]) * t * t + (3 * q[i] - q[i - 1] - 3 * q[i + 1] + q[i + 2]) * t ** 3))
    return out + [q[-2]]

def closed(outline, n, aspect):
    """n points evenly along a smooth closed line; aspect: how long one step of u is against one of v."""
    q, m = [V((u * aspect, v)) for u, v in outline], len(outline)
    dense = []
    for i in range(m):
        a, b, c, d = q[i - 1], q[i], q[(i + 1) % m], q[(i + 2) % m]
        for k in range(12):
            t = k / 12
            dense.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    dense.append(dense[0])
    run = [0.]
    for a, b in zip(dense, dense[1:]):
        run.append(run[-1] + (b - a).length)
    out, j = [], 0
    for i in range(n):
        want = run[-1] * i / n
        while run[j + 1] < want:
            j += 1
        t = (want - run[j]) / max(1e-9, run[j + 1] - run[j])
        p = dense[j].lerp(dense[j + 1], t)
        out.append((p.x / aspect, p.y))
    return out

def spline(rows):
    """Smooth columns over the first one."""
    xs = [r[0] for r in rows]
    m = [[0.] * len(rows[0]) for _ in rows]
    for i in range(len(rows)):
        a, b = rows[max(0, i - 1)], rows[min(len(rows) - 1, i + 1)]
        for k in range(1, len(rows[0])):
            m[i][k] = (b[k] - a[k]) / (b[0] - a[0])
    def at(x):
        x = max(xs[0], min(xs[-1], x))
        i = max(0, min(len(xs) - 2, next((j for j in range(len(xs) - 1) if x <= xs[j + 1]), len(xs) - 2)))
        h = xs[i + 1] - xs[i]
        t = (x - xs[i]) / h
        a, b, c, d = 2 * t ** 3 - 3 * t * t + 1, t ** 3 - 2 * t * t + t, -2 * t ** 3 + 3 * t * t, t ** 3 - t * t
        return [a * rows[i][k] + b * h * m[i][k] + c * rows[i + 1][k] + d * h * m[i + 1][k] for k in range(1, len(rows[0]))]
    return at

# The trunk: y, half width, height of the back, height of the belly.
GIRTH = spline(((-.81, .045, 1.370, 1.235), (-.72, .115, 1.415, 1.150), (-.56, .155, 1.462, 1.105), (-.37, .125, 1.492, 1.165), (-.20, .145, 1.482, 1.060), (-.02, .186, 1.468, .945),
                (.17, .214, 1.480, .850), (.35, .206, 1.500, .805), (.50, .165, 1.470, .845), (.62, .105, 1.400, .950), (.71, .040, 1.310, 1.080)))
def round_(th, y, k=1.):
    w, top, low = GIRTH(y)
    s, c = sin(radians(th)), cos(radians(th))
    return V((s * w * k * (1 - .30 * max(0, -c) ** 1.4), y, (top + low) / 2 + c * (top - low) / 2 * k))
def hide(th, y, out=0., k=1.):
    """th: degrees from the spine down its right side. Gives a point on the trunk and the way out of it."""
    p = round_(th, y, k)
    n = (round_(th + 2, y, k) - round_(th - 2, y, k)).cross(round_(th, min(.70, y + .01), k) - round_(th, max(-.80, y - .01), k)).normalized()
    n = -n if n.dot(p - V((0, y, sum(GIRTH(y)[1:]) / 2))) < 0 else n
    return p + n * out, n

def bowl(c, out, up, ru, rv):
    """A cupped surface: u runs forward (or to the right, for a plate that looks ahead), v along up."""
    c, out, up = V(c), V(out).normalized(), V(up)
    up = (up - out * up.dot(out)).normalized()
    f = up.cross(out)
    f = -f if (f.y if abs(f.y) > .5 else f.x) < 0 else f
    return lambda u, v: (c + f * u + up * v - out * (u * u / (2 * ru) + v * v / (2 * rv)), (out + f * (u / ru) + up * (v / rv)).normalized())

# ---- parts --------------------------------------------------------------------------------------------------------------------
def commit_(bm, tint, weight, tone=(.80, 1.04), jitter=.006, into=None):
    """toonkit's paint without the patchwork: glaze is even, only its edge is worn."""
    bm.normal_update()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bm.calc_volume(signed=True) < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.normal_update()
    worn_, layer = bm.verts.layers.float["tone"], bm.loops.layers.float_color.new("Shade")
    for f in bm.faces:
        for l in f.loops:
            up = l.vert.normal.dot(LIT) * .5 + .5
            t = (tone[0] + (tone[1] - tone[0]) * up + random.uniform(-jitter, jitter)) * l.vert[worn_]
            c = (tint(l.vert.co) if callable(tint) else tint) * t
            l[layer] = (*[max(0, min(1, x)) for x in c], 1)
        f.smooth = True
    me = bpy.data.meshes.new("part")
    bm.to_mesh(me)
    bm.free()
    me.materials.append(toonkit._m["painted"])
    o = bpy.data.objects.new("part", me)
    bpy.context.scene.collection.objects.link(o)
    groups = {}
    for v in me.vertices:
        for bone, w in weight(v.co).items():
            if bone not in groups:
                assert bone in HEAD, bone
                groups[bone] = o.vertex_groups.new(name=bone)
            groups[bone].add([v.index], w, "REPLACE")
    (BODY if into is None else into).append(o)
    return o

def shell(at, centre, outline, tint, weight, lift=.012, dome=.02, thick=.018, n=26, aspect=1., levels=(.38, .70, .90), wear=1.12, tone=(.80, 1.04), tip=0., deep=None):
    """A crowned plate on the surface at(u, v). tip: how much further out its hind edge stands (it lies over the next one). deep: how far in its back's middle lies, where the surface is hollow."""
    line, (cu, cv) = closed(outline, n, aspect), centre
    rise = lambda q, v: lift + dome * (1 - min(1, q) ** 2.3) - tip * (v - cv)
    bm = bmesh.new()
    layer = bm.verts.layers.float.new("tone")
    def vert(u, v, q, off, t):
        p, n_ = at(cu + (u - cu) * q, cv + (v - cv) * q)
        w = bm.verts.new(p + n_ * (rise(q, cv + (v - cv) * q) + off))
        w[layer] = t
        return w
    out, back = vert(cu, cv, 0, 0, 1), vert(cu, cv, 0, -(deep or thick), .5)
    rows = [[vert(u, v, q, 0, 1) for u, v in line] for q in levels]
    rows += [[vert(u, v, .975, 0, wear) for u, v in line], [vert(u, v, 1, -thick * .38, wear) for u, v in line], [vert(u, v, .985, -thick, .62) for u, v in line]]
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((out, rows[0][i], rows[0][j]))
        bm.faces.new((back, rows[-1][j], rows[-1][i]))
        for a, b in zip(rows, rows[1:]):
            bm.faces.new((a[i], b[i], b[j], a[j]))
    commit_(bm, tint, weight, tone)
    polar = sorted((math.atan2(v - cv, (u - cu) * aspect), math.hypot(v - cv, (u - cu) * aspect)) for u, v in line)
    polar = [(polar[-1][0] - 2 * pi, polar[-1][1])] + polar + [(polar[0][0] + 2 * pi, polar[0][1])]
    def on(u, v, over=.0):
        a, r = math.atan2(v - cv, (u - cu) * aspect), math.hypot(v - cv, (u - cu) * aspect)
        (a0, r0), (a1, r1) = next((p, q) for p, q in zip(polar, polar[1:]) if a <= q[0])
        q = r / (r0 + (r1 - r0) * (a - a0) / max(1e-9, a1 - a0))
        p, n_ = at(u, v)
        return p + n_ * (rise(q, v) + over - (thick * .3 if q > .985 else 0)), n_
    def edge(u, v):
        """How near the edge: 0 in the middle, 1 on it."""
        a, r = math.atan2(v - cv, (u - cu) * aspect), math.hypot(v - cv, (u - cu) * aspect)
        (a0, r0), (a1, r1) = next((p, q) for p, q in zip(polar, polar[1:]) if a <= q[0])
        return r / (r0 + (r1 - r0) * (a - a0) / max(1e-9, a1 - a0))
    on.line, on.centre, on.aspect, on.edge = line, centre, aspect, edge
    return on

def seam(on, path, wide, tint, weight, over=0.):
    """Metal run into a crack: a low ridge on the glaze."""
    points = [on(u, v, over)[0] for u, v in path]
    tube(points, [wide * (.35 if k == len(points) - 1 else .7 if k == 0 else random.uniform(.85, 1.25)) for k in range(len(points))], tint, weight, n=3, bevel=0, tone=(.86, 1.15), edge=0)

def crack(on, start_, way, count_, step_, wide, tint, weight, fork=2):
    """It runs on in short straight bits and forks. way in degrees: 0 along u, 90 along v."""
    (u, v), line, a = start_, [start_], way
    for k in range(count_):
        a += random.uniform(-34, 34)
        q = step_ * random.uniform(.6, 1.35)
        u, v = u + cos(radians(a)) * q / on.aspect, v + sin(radians(a)) * q
        if on.edge(u, v) > .93:
            break
        line.append((u, v))
        if fork and k in (1, 3):
            crack(on, (u, v), a + random.choice((-58, 58)), 2, step_ * .7, wide * .6, tint, weight, 0)
        a += (way - a) * .5
    if len(line) < 2:
        return
    seam(on, line, wide, tint, weight)

def hinge(c, axis, r, half, weight, metal_, dark, light, n=12):
    """A stepped wheel with a pin: every joint of the founders' animals has one."""
    d = V(axis).normalized()
    lathe(c, d, ((-half, r * .80), (-half * .82, r), (half * .82, r), (half, r * .80)), dark, weight, n, tone=(.6, 1.15))
    for q in (-1, 1):
        lathe(V(c) + d * q * half * .9, d * q, ((0, r * .90), (half * .22, r * .88), (half * .26, r * .66), (half * .10, r * .58), (half * .40, r * .34), (half * .48, r * .16)), metal_, weight, n, tone=(.62, 1.2))
        if q * V(c).x * d.x > 0:
            band(V(c) + d * q * half * 1.02, d, r * .70, r * .86, half * .14, light, weight, n, bevel=0)

def coil(a, b, r, wire, turns, tint, weight, n=9):
    """A spring."""
    d, u, w = frame_of(V(b) - V(a))
    m = turns * n
    tube([V(a).lerp(V(b), k / m) + (u * cos(2 * pi * k / n) + w * sin(2 * pi * k / n)) * r for k in range(m + 1)], [wire] * (m + 1), tint, weight, n=4, bevel=0, tone=(.60, 1.2))

def strands(line, reach, count_, tint, weight, fat=.018, wind=.9, deep=.004, n=4, seed=0.):
    """Root sinew wound along a line; reach(t) is how far from it."""
    m = len(line) - 1
    frames = [frame_of(line[min(k + 1, m)] - line[max(k - 1, 0)]) for k in range(m + 1)]
    for i in range(count_):
        a0, lie = 2 * pi * i / count_ + seed, (-1.6 if i % 3 == 0 else 0) * deep
        way = wind * (1 if i % 2 else -.55)
        tube([line[k] + (frames[k][1] * cos(a0 + way * k / m) + frames[k][2] * sin(a0 + way * k / m)) * (reach(k / m) + lie) for k in range(m + 1)],
             [fat * random.uniform(.8, 1.15) * (reach(k / m) / reach(0)) ** .5 * (.5 if k in (0, m) else 1) for k in range(m + 1)], tint, weight, n=n, rough=.06, bevel=0, tone=(.55, 1.18))

def along(*bones, a=.12, b=.80):
    """Hair on several bones: the first at its root, the last at its end. A bone is a name, or a weight by place."""
    def weight(t, p):
        parts = [k(p) if callable(k) else {k: 1} for k in bones]
        x = ramp(t, a, b) * (len(parts) - 1)
        i = min(int(x), len(parts) - 2) if len(parts) > 1 else 0
        return parts[0] if len(parts) == 1 else mix(parts[i], parts[i + 1], x - i)
    return weight

def loft(rows, tip, mat="painted", into=None, cap=True):
    """Skins rows of (place, colour, weights) and closes them in one point: a lock, a flame, a bright edge."""
    bm = bmesh.new()
    layer, bones = bm.loops.layers.float_color.new("Shade"), []
    hair = bm.verts.layers.float.new("hair")
    tints = []
    def vert(p, tint, w):
        v = bm.verts.new(p)
        v[hair] = 1
        tints.append(tint)
        bones.append(w)
        return v
    made, end = [[vert(*q) for q in row] for row in rows], vert(*tip)
    n = len(rows[0])
    if cap:
        bm.faces.new(made[0][::-1])
    for a, b in zip(made, made[1:]):
        for i in range(n):
            bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    for i in range(n):
        bm.faces.new((made[-1][i], made[-1][(i + 1) % n], end))
    bm.verts.index_update()
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if cap and bm.calc_volume(signed=True) < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = True
        for l in f.loops:
            l[layer] = (*[max(0, min(1, x)) for x in tints[l.vert.index]], 1)
    me = bpy.data.meshes.new("lock")
    bm.to_mesh(me)
    bm.free()
    me.materials.append(toonkit._m[mat])
    o = bpy.data.objects.new("lock", me)
    bpy.context.scene.collection.objects.link(o)
    groups = {}
    for i, w in enumerate(bones):
        for bone, k in w.items():
            if k > .001:
                assert bone in HEAD, bone
                if bone not in groups:
                    groups[bone] = o.vertex_groups.new(name=bone)
                groups[bone].add([i], k, "REPLACE")
    (BODY if into is None else into).append(o)

HAIR = {}        # colours and whether the ends burn; build.py fills it
def lock(points, out, wide, bones, n=6, thick=.24, root=.50, belly=.30, shade=1., rim=1., flame=1., bright=True):
    """One broad pointed lock through points, its face turned to out. On Dusk its end is a flame with a bright edge; flame: how much of it."""
    line = curve(points, 5)
    run = [0.]
    for a, b in zip(line, line[1:]):
        run.append(run[-1] + (b - a).length)
    def at(t):
        want = run[-1] * t
        i = next((j for j in range(len(line) - 1) if run[j + 1] >= want), len(line) - 2)
        return line[i].lerp(line[i + 1], (want - run[i]) / max(1e-9, run[i + 1] - run[i]))
    out = V(out).normalized()
    def frame(t):
        d = (at(min(1, t + .06)) - at(max(0, t - .06))).normalized()
        side = d.cross(out).normalized()
        return at(t), side, side.cross(d).normalized()
    girth = lambda t: wide * .5 * (lerp(root, 1, soft(t / belly)) if t < belly else max(0, 1 - ((t - belly) / (1 - belly)) ** 1.35))
    own = shade * random.uniform(.94, 1.06)
    def section(t, k=1.):
        c, side, up = frame(t)
        w, h = girth(t) * k, girth(t) * thick * k
        dark = .66 + .34 * soft(min(1, t * 2.2))
        base = HAIR["base"](c) * own * dark
        edge = base.lerp(HAIR["rim"], rim * (.20 + .80 * soft(ramp(t, .10, .80))) * HAIR["glow"])
        return [(c - side * w - up * h * .5, edge, bones(t, c)), (c + up * h, base.lerp(HAIR["lit"], .25 + .3 * t), bones(t, c)), (c + side * w - up * h * .5, edge, bones(t, c)), (c - up * h * .9, base * .70, bones(t, c))]
    ends = HAIR["burns"] and flame > 0
    top = lerp(.92, .72, flame) if ends else 1.
    ts = [top * k / n for k in range(n)]
    if ends:
        keep = girth
        girth = lambda t: keep(min(1, t / top)) * .96
    loft([section(t) for t in ts], (at(top), HAIR["rim"] * (.8 if ends else 1.), bones(top, at(top))))
    if not ends:
        return
    girth = keep
    ts = (.62 - .10 * flame, .76 - .04 * flame, .89)
    paint = lambda q: (q[0], V((1, 1, 1)), q[2])
    rows = [[paint(q) for q in section(t, 1.22)] for t in ts]
    end = (at(1.), V((1, 1, 1)), bones(1., at(1.)))
    loft(rows, end, "flame", FLAME, cap=False)
    if bright:
        ts = (.34, .56, .78)
        rows = [[paint(q) for q in section(t, 1.20)] for t in ts]
        for e in (0, 2):
            strip = []
            for row, t in zip(rows, ts):
                c, side, up = frame(t)
                r = .0050 * (1.1 - .5 * t) * (.25 if t < .4 else 1)
                strip.append([(row[e][0] + side * r * cos(a) + up * r * sin(a), row[e][1], row[e][2]) for a in (.5, 2.6, 4.7)])
            loft(strip, end, "glow", FLAME)

# ---- one file each -----------------------------------------------------------------------------------------------------------
def heart_material(prefix, colour):
    m = toonkit._m["heart"] = bpy.data.materials.new(prefix + "_heart")
    m.diffuse_color = (*lin(colour), 1)
    toonkit._m["heart_colour"] = colour

FLAME_ALPHA = .42
def flame_material(prefix, colour):
    m = toonkit._m["flame"] = bpy.data.materials.new(prefix + "_flame")
    m.diffuse_color = (*lin(colour), FLAME_ALPHA)
    toonkit._m["flame_colour"] = colour

def bound(objects, name, rig):
    o = joined(objects, name)
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    o.parent = rig
    o.modifiers.new("Armature", "ARMATURE").object = rig
    return o

def export(path, rig, pieces, bake):
    bpy.ops.object.select_all(action="DESELECT")
    for o in [rig] + pieces:
        o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_ALL", add_leaf_bones=False, bake_anim=bake, bake_anim_use_all_actions=True,
                             bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0., mesh_smooth_type="FACE", colors_type="LINEAR", use_armature_deform_only=False,
                             primary_bone_axis="Y", secondary_bone_axis="X")

STRENGTH = 2.2
def write(name, rig, pieces):
    export(ROOT / f"{name}.fbx", rig, pieces, False)
    m = toonkit._m
    (ROOT / f"{name}.materials.json").write_text(json.dumps({
        m["painted"].name: dict(kind="toon", color="#ffffff", shade=True, shadow=.6),
        m["glow"].name: dict(kind="glow", color="#" + m["colour"], strength=STRENGTH, alpha=1.0),
        m["heart"].name: dict(kind="glow", color="#" + m["heart_colour"], strength=STRENGTH, alpha=1.0),
        **({m["flame"].name: dict(kind="glow", color="#" + m["flame_colour"], strength=1.4, alpha=FLAME_ALPHA)} if len(pieces) > 2 else {})}, indent=2) + "\n", encoding="utf-8")
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / f"{name}.blend"), compress=True)

def colours_of(name):
    """What each light material of a dog looks like, read from its materials file."""
    said = json.loads((ROOT / f"{name}.materials.json").read_text(encoding="utf-8"))
    return {bpy.data.materials[m]: v["color"][1:] for m, v in said.items() if v["kind"] == "glow"}

class Look(Preview):
    """toonkit's preview, with lights as bright as the game's own shader makes them, and the game's own camera."""
    def __init__(self, rig, pieces, size=(1000, 900), line=.005, ground="9d93a8", colours=None):
        toonkit._m.setdefault("colour", "ffffff")
        super().__init__(rig, pieces, size, line)
        for m, colour in (colours or {toonkit._m["glow"]: toonkit._m["colour"], toonkit._m["heart"]: toonkit._m["heart_colour"]}).items():
            (self.smoke if m.name.endswith("_flame") else self.light)(m, colour)
        bpy.context.scene.world.node_tree.nodes["Background"].inputs[0].default_value = (*lin("c9bfd4"), 1)
        if ground:
            snow_ground(ground)

    @staticmethod
    def smoke(m, colour):
        """See-through, as the game draws a glow with an alpha below one."""
        Look.light(m, colour)
        nt = m.node_tree
        e, end = (next(k for k in nt.nodes if k.type == t) for t in ("EMISSION", "OUTPUT_MATERIAL"))
        clear, both_ = nt.nodes.new("ShaderNodeBsdfTransparent"), nt.nodes.new("ShaderNodeMixShader")
        both_.inputs[0].default_value = FLAME_ALPHA
        for a, b in ((clear.outputs[0], both_.inputs[1]), (e.outputs[0], both_.inputs[2]), (both_.outputs[0], end.inputs[0])):
            nt.links.new(a, b)
        m.surface_render_method, m.use_backface_culling = "BLENDED", True

    @staticmethod
    def light(m, colour):
        m.use_nodes = True
        nt = m.node_tree
        nt.nodes.clear()
        e, end = nt.nodes.new("ShaderNodeEmission"), nt.nodes.new("ShaderNodeOutputMaterial")
        e.inputs[0].default_value = (*[min(1, x * (1 + .25 * (STRENGTH - 1))) for x in lin(colour)], 1)
        nt.links.new(e.outputs[0], end.inputs[0])

    def game(self, name, at=(0, 0, 0), size=(1920, 1080), yaw=0.):
        """18 m south and 11 m up, 29 degrees down, field of view 40 degrees; crop it, don't shrink it."""
        cam, scene = self.cam, bpy.context.scene
        kept = scene.render.resolution_x, scene.render.resolution_y
        cam.data.type, cam.data.sensor_fit, cam.data.angle = "PERSP", "VERTICAL", radians(40)
        a = radians(yaw)
        cam.location = V(at) + V((sin(a) * 18, -cos(a) * 18, 11))
        cam.rotation_euler = (radians(90 - 29), 0, a)
        s = V((-.55, -.5, .9)).normalized()
        self.sun.rotation_euler = (-s).to_track_quat("-Z", "Y").to_euler()
        scene.render.resolution_x, scene.render.resolution_y = size
        scene.render.filepath = str(PREVIEW / f"{name}.png")
        bpy.ops.render.render(write_still=True)
        cam.data.type = "ORTHO"
        scene.render.resolution_x, scene.render.resolution_y = kept
