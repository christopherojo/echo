"""
You two without your masks: who you were before the world had to remember you. The game's own guard, the hood back on the shoulders, and a
head with a face and hair of its own for each of you. The masks are here too: whole as they were put on, or cracked as they stay.

    blender -b --factory-startup -P faces.py -- <picture.png>        both of you, from the front and from the side, with every face they make
"""
import sys
from math import cos, pi, radians, sin
from pathlib import Path

import bmesh
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from scenes import CLOAKS, guard, V
from stagekit import bpy, lin, Matrix, toon

INK = "2a1820"
#          skin,     its shade, hair,     its light, brows,    eyes,     jaw,  how high the brow is
LOOKS = (("d9a486", "c08468", "8e4424", "bf6a34", "6e341d", "3a2418", 1.03, .000),
         ("c98f70", "ab7156", "26233a", "4a4668", "201d30", "1f2430", .95, .004))
# The head from chin to crown: height, half its width, front, back.
HEAD = ((1.424, .026, .092, .030), (1.436, .050, .108, .004), (1.456, .072, .118, -.026), (1.486, .092, .121, -.062), (1.522, .104, .122, -.092), (1.560, .110, .119, -.116),
        (1.600, .114, .118, -.130), (1.640, .111, .110, -.132), (1.676, .096, .088, -.114), (1.704, .066, .050, -.080), (1.718, .024, .008, -.034))


def table(z):
    zs = [r[0] for r in HEAD]
    return [float(np.interp(z, zs, [r[k] for r in HEAD])) for k in (1, 2, 3)]


def on_head(a, z, off=0., jaw=1.):
    """A place on the head: a degrees from straight ahead (to its right), at that height. -> place, outwards"""
    wide, front, back = table(z)
    wide *= jaw if z < 1.56 else 1.
    mid, deep = (front + back) / 2, (front - back) / 2
    s, c = sin(radians(a)), cos(radians(a))
    round_ = lambda v, k: np.sign(v) * abs(v) ** k
    p = V((round_(s, .86) * wide, mid + round_(c, .86) * deep, z))
    out = V((s / max(wide, .02), c / max(deep, .02), (z - 1.57) * 26)).normalized()
    return p + out * off, out


def made(s, g, name, verts, faces, colour, shade=None, bone="Head", kind="skin", smooth=True, weights=None):
    """A part of its own that goes with the guard's bones, in the rest pose's own places."""
    body = next(o for o in g.meshes if o.name.startswith("EchoGuard"))
    data = bpy.data.meshes.new(name)
    data.from_pydata([tuple(v) for v in verts], [], faces)
    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(data)
    bm.free()
    layer, dark = data.color_attributes.new("Shade", "FLOAT_COLOR", "CORNER"), lin(shade or colour)
    light = lin(colour)
    for f in data.polygons:
        f.use_smooth = smooth
        up = min(1., max(0., .62 + .55 * f.normal.z))
        for i in f.loop_indices:
            layer.data[i].color = (*(dark[k] + (light[k] - dark[k]) * up for k in range(3)), 1)
    m = bpy.data.materials.new(f"FC_{kind}")
    m["lit"] = 0.
    data.materials.append(toon(m, s.look))
    o = s.link(bpy.data.objects.new(name, data))
    o.parent, o.matrix_parent_inverse, o.matrix_basis = body.parent, body.matrix_parent_inverse.copy(), body.matrix_basis.copy()
    for b, w in (weights or {bone: 1.}).items():
        o.vertex_groups.new(name=b).add(range(len(verts)), w, "REPLACE")
    o.modifiers.new("Armature", "ARMATURE").object = g.rig
    g.objects, g.meshes = [*g.objects, o], [*g.meshes, o]
    return o


def rows_of(rows, closed=True, caps=True):
    n, verts = len(rows[0]), [v for r in rows for v in r]
    faces = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(rows) - 1) for j in range(n if closed else n - 1)]
    if caps and closed:
        faces += [tuple(range(n))[::-1], tuple(range((len(rows) - 1) * n, len(rows) * n))]
    return verts, faces


def lock(points, wide, thick, out, tip=.12, belly=.45):
    """One flat lock of hair along points, broadest at `belly` of its way. -> its corners and faces"""
    pts = [V(p) for p in points]
    t = np.linspace(0, len(pts) - 1, 9)
    line = []
    for u in t:                                             # rounded through its points
        i = min(int(u), len(pts) - 2)
        a, b, c, d = (pts[max(0, min(len(pts) - 1, i + k))] for k in (-1, 0, 1, 2))
        x = u - i
        line.append(.5 * (2 * b + (c - a) * x + (2 * a - 5 * b + 4 * c - d) * x * x + (3 * b - a - 3 * c + d) * x ** 3))
    rows = []
    for i, p in enumerate(line):
        u = i / (len(line) - 1)
        way = (line[min(i + 1, len(line) - 1)] - line[max(i - 1, 0)]).normalized()
        o = out(p) if callable(out) else V(out)
        o = (o - way * o.dot(way)).normalized()
        side = way.cross(o)
        w = wide * (.62 + .38 * sin(pi * min(1, u / belly) / 2) if u < belly else max(tip, cos(pi / 2 * (u - belly) / (1 - belly)) ** .8))
        h = thick * (.5 + .5 * w / wide)
        rows.append([p + side * w * .5, p + side * w * .22 + o * h, p - side * w * .22 + o * h, p - side * w * .5, p - o * h * .3])
    return rows_of(rows)


def add(parts):
    verts, faces = [], []
    for v, f in parts:
        n = len(verts)
        verts += v
        faces += [tuple(i + n for i in q) for q in f]
    return verts, faces


def hair_of(s, g, second):
    skin, shade, hair, light = LOOKS[second][:4]
    q = np.random.default_rng(5 + second)
    away = lambda p: V((p.x, p.y + .012, (p.z - 1.585) * 1.1))
    # What lies close to the head, down to the line where the hair begins.
    line = (lambda a: np.interp(abs(a), (0, 26, 52, 70, 84, 100, 130, 180), (1.668, 1.664, 1.640, 1.594, 1.560, 1.535, 1.478, 1.462))) if not second else \
           (lambda a: np.interp(abs(a), (0, 26, 52, 72, 88, 104, 130, 180), (1.676, 1.672, 1.650, 1.612, 1.578, 1.540, 1.500, 1.488)))
    turns = np.linspace(-180, 180, 37)[:-1]
    cap = [[on_head(a, z0 + (1.7175 - z0) * t, .007 + .008 * sin(pi * t) ** .5)[0] for a in turns for z0 in (line(a),)] for t in (0, .12, .3, .5, .7, .86, .96, 1.)]
    made(s, g, "Hair", *rows_of(cap), hair, None, kind="hair")
    at = lambda a, z, off=.012: on_head(a, z, off)[0]
    locks, bright = [], []
    if not second:                                          # short and swept up from the brow, in a wind of its own
        for i, (a, lean) in enumerate(((-52, -16), (-36, -10), (-21, -4), (-6, 6), (9, 14), (24, 20), (39, 22), (54, 20))):
            z = float(line(a)) + .004
            up = .052 + .016 * cos(radians(a * 1.5)) + q.uniform(-.006, .008)
            p0, p1 = at(a, z, .004), at(a + lean * .4, 1.688, .040 + .008 * q.random())
            p2 = at(a + lean, 1.712, .030) + V((0, -.052, up * (.40 + .45 * (i % 3) / 2)))
            (bright if i % 3 == 1 else locks).append(lock([p0, p1, p2 + V((.010 * np.sign(lean), -.030, .000))], .058, .016, away, .10))
        for a, b, z in ((-13, -30, 1.628), (3, -8, 1.640), (30, 44, 1.634)):       # and a few that never stay up
            locks.append(lock([at(a, 1.690, .034), at((a + b) / 2, 1.676, .036), at(b, z, .012)], .036, .011, away, .10, .3))
        for i in range(10):                                 # over the crown, to the back
            a, z = q.uniform(-70, 70), 1.700
            p0 = V((sin(radians(a)) * .070, .030 - .020 * (i % 3), 1.708 + .012 * cos(radians(a))))
            p1 = p0 + V((sin(radians(a)) * .030, -.070, .020))
            locks.append(lock([p0, p1, p1 + V((sin(radians(a)) * .022, -.060, -.034 + .02 * (i % 2)))], .054, .016, away, .12))
        for k in (-1, 1):                                   # the sides, short, and the nape
            for a, z0, z1 in ((72, 1.640, 1.560), (86, 1.640, 1.535), (102, 1.650, 1.520), (120, 1.655, 1.490), (140, 1.650, 1.470), (160, 1.650, 1.462), (176, 1.655, 1.458)):
                locks.append(lock([at(k * (a - 12), z0, .012), at(k * a, (z0 + z1) / 2, .018), at(k * (a + 7), z1, .008)], .048, .012, away, .16))
    else:                                                   # long, drawn back into a knot, with loose strands beside the face
        for k in (-1, 1):
            for i, a in enumerate((4, 17, 31, 46, 62, 78, 96, 116, 138, 160)):
                z = float(line(a)) + .002
                b = 178 - 6 * i / 9
                if a < 90:
                    way = [at(k * a, z, .004), at(k * (a + 26), min(1.706, z + .040), .020), at(k * (a + 78), 1.700, .020), at(k * 168, 1.690, .012)]
                else:
                    way = [at(k * a, z, .004), at(k * (a + b) / 2, (z + 1.68) / 2, .018), at(k * 172, 1.690, .014)]
                (bright if i % 3 == 1 else locks).append(lock(way, .046, .012, away, .55, .3))
        knot = V((0, -.150, 1.722))
        for i in range(9):
            w = 2 * pi * i / 9
            r = .044
            c = lambda e, o: knot + V((cos(w + e) * r * o, -.012 * sin(e * 2), sin(w + e) * r * o))
            (bright if i % 4 == 0 else locks).append(lock([c(0, .4), c(.5, 1.05), c(1.2, 1.15), c(1.9, .8)], .046, .022, lambda p: (p - knot) + V((0, -.03, 0)), .3))
        locks.append(lock([knot + V((.02, .0, -.03)), knot + V((.05, -.02, -.055)), knot + V((.058, -.030, -.115))], .026, .008, away, .10))
        for k, side in ((-1, ((-10, 1.678), (-34, 1.640), (-58, 1.590), (-62, 1.535), (-57, 1.478))), (1, ((9, 1.678), (36, 1.648), (62, 1.600), (69, 1.548), (66, 1.505)))):
            bright.append(lock([at(a, z, .016 if i else .006) for i, (a, z) in enumerate(side)], .030, .009, away, .10, .35))
        locks.append(lock([at(-6, 1.680, .006), at(-22, 1.655, .020), at(-40, 1.622, .016), at(-50, 1.598, .012)], .030, .009, away, .12, .35))
        s_ = [knot + V((cos(w) * .030, .024 + .006 * sin(w), sin(w) * .030)) for w in np.linspace(0, 2 * pi, 13)]
        rows = [[p + V((cos(w) * cos(t), sin(t) * .8, sin(w) * cos(t))) * .009 for t in np.linspace(0, 2 * pi, 7)[:-1]] for p, w in zip(s_, np.linspace(0, 2 * pi, 13))]
        made(s, g, "Band", *rows_of(rows, caps=False), "b8474b", kind="band")
    made(s, g, "Locks", *add(locks), hair, None, kind="hair", smooth=False)
    made(s, g, "LocksLit", *add(bright), light, hair, kind="hair", smooth=False)


def fallen_hood(s, g):
    """The hood lies behind the neck; it is cloth like the cloak and takes the chosen colour with it."""
    n, rows = 20, []
    for y, z, rx, ry, lift in ((-.052, 1.452, .098, .040, .020), (-.082, 1.470, .134, .064, .030), (-.122, 1.462, .156, .078, .022), (-.156, 1.420, .164, .080, .004), (-.178, 1.360, .154, .074, 0), (-.186, 1.296, .126, .062, 0), (-.182, 1.238, .078, .044, 0), (-.176, 1.206, .026, .020, 0)):
        rows.append([V((cos(w) * rx * (1 + .03 * sin(5 * w)), y + sin(w) * ry, z + abs(cos(w)) * lift * 1.0 + .010 * sin(3 * w + y * 60))) for w in np.linspace(0, 2 * pi, n + 1)[:-1]])
    made(s, g, "Hood back", *rows_of(rows), "ded0c4", "a9988e", kind="cloth", weights={"spine_03": .8, "neck_01": .2})
    folds = []
    for k in (-1, 1):
        for a, z0, z1 in ((.10, 1.468, 1.330), (.055, 1.452, 1.262)):
            folds.append(lock([V((k * a, -.150, z0)), V((k * a * 1.12, -.226, (z0 + z1) / 2 + .02)), V((k * a * .55, -.236, z1))], .030, .008, (0, -1, .2), .2))
    made(s, g, "Hood folds", *add(folds), "cbbbae", "9a8a80", kind="cloth", weights={"spine_03": .8, "neck_01": .2})


def features(s, g, second, mood):
    """Eyes, brows, nose and mouth. glad, calm, shock, grim, asleep."""
    skin, shade, _, _, brow, eye = LOOKS[second][:6]
    jaw, high = LOOKS[second][6:]
    pat = lambda x, z, off=.002: on_head(np.degrees(np.arcsin(np.clip(np.sign(x) * (abs(x) / table(z)[0]) ** (1 / .86), -1, 1))), z, off, jaw)[0]
    disc = lambda x, z, rx, rz, off, turn=0., n=14: ([pat(x + cos(w) * rx * cos(turn) - sin(w) * rz * sin(turn), z + sin(w) * rz * cos(turn) + cos(w) * rx * sin(turn), off) for w in np.linspace(0, 2 * pi, n + 1)[:-1]], [tuple(range(n))])

    def stroke(points, w0, w1, off=.0035, colour=INK):
        pts = [pat(x, z, off) for x, z in points]
        pts = [a.lerp(b, t) for a, b in zip(pts, pts[1:]) for t in (0, .5)] + [pts[-1]]
        n, quads, verts = len(pts), [], []
        for i, p in enumerate(pts):
            u = i / (n - 1)
            way = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
            up = way.cross(V((0, 1, 0))).normalized() * (w0 + (w1 - w0) * u) * (.35 + .65 * sin(pi * min(1, max(0, u * .9 + .08))) ** .5) * .5
            verts += [p + up, p - up]
        quads = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(n - 1)]
        return verts, quads

    z = 1.562 + high * .5
    lines, dark, white, iris, brows = [], [], [], [], []
    for k in (-1, 1):
        x = .0465 * k
        if mood == "asleep":
            lines.append(stroke([(x - .022, z - .001), (x - .010, z - .008), (x + .010, z - .008), (x + .022, z - .001)], .0050, .0050))
        else:
            tall = dict(glad=.0160, calm=.0150, shock=.0200, grim=.0130)[mood]
            white.append(disc(x, z, .0205, tall * 1.02, .0018))
            iris.append(disc(x - .001 * k, z + .001, .0145 if mood != "shock" else .0125, min(tall * 1.02, .0165), .0026))
            dark.append(disc(x - .001 * k, z + .001, .0088 if mood != "shock" else .0065, min(tall * .64, .0105), .0032, n=10))
            white.append(disc(x - .001 * k + .0050, z + .006, .0040, .0044, .0040, n=8))
            lid = tall * 1.05
            lines.append(stroke([(x - .0225, z + lid * .30), (x - .013, z + lid * .92), (x + .000, z + lid * 1.10), (x + .013, z + lid * .92), (x + .0225, z + lid * .30)], .0062, .0062, .0046))
            out_ = x + .0225 * k
            if second:
                lines.append(stroke([(out_ - .002 * k, z + lid * .42), (out_ + .0065 * k, z + lid * .95)], .0055, .002, .0046))
            if mood == "glad":                              # the cheeks lift the lower lid
                lines.append(stroke([(x - .012, z - tall * 1.05), (x, z - tall * 1.16), (x + .012, z - tall * 1.05)], .0020, .0020, .003))
        inner, mid, outer = dict(glad=(.031, .040, .030), calm=(.030, .036, .028), shock=(.047, .049, .036), grim=(.021, .031, .034), asleep=(.030, .034, .026))[mood]
        brows.append(stroke([(.020 * k, z + inner), (.036 * k, z + mid), (.054 * k, z + mid - .001), (.072 * k, z + outer)], .0135 if not second else .0100, .0050, .0060))
    mouth, teeth = [], []
    m = 1.468
    if mood == "glad":
        up, low = [(-.030, m + .007), (-.016, m + .0005), (.0, m - .001), (.016, m + .0005), (.030, m + .007)], [(.022, m - .005), (.010, m - .014), (-.010, m - .014), (-.022, m - .005)]
        teeth.append(([pat(a, b, .0024) for a, b in up + low], [tuple(range(len(up + low)))]))
        lines += [stroke(up, .0042, .0042), stroke([up[0], *low[::-1], up[-1]], .0030, .0030)]
        lines += [stroke([(k * .033, m + .010), (k * .0355, m + .003)], .0032, .002) for k in (-1, 1)]
    elif mood == "shock":
        mouth.append(disc(0, m - .004, .0125, .0145, .0026))
        lines.append(stroke([(cos(w) * .0125, m - .004 + sin(w) * .0145) for w in np.linspace(0, 2 * pi, 12)], .003, .003))
    else:
        bend = dict(calm=.006, grim=-.004, asleep=.001)[mood]
        lines.append(stroke([(-.024, m + bend), (-.010, m), (.010, m), (.024, m + bend)], .0042, .0042))
        lines.append(stroke([(-.008, m - .0145), (.008, m - .0145)], .0022, .0022))
    lines.append(stroke([(.013, 1.500), (.004, 1.4965), (-.008, 1.4985)], .0034, .0024, .022))
    made(s, g, "Whites", *add([*white, *teeth]) if (white or teeth) else ([V((0, 0, 1.6))] * 3, [(0, 1, 2)]), "fbf4ea", kind="eye")
    if iris:
        made(s, g, "Iris", *add(iris), ("9a5a28", "2f8f9a")[second], kind="eye")
        made(s, g, "Pupil", *add(dark), "160e14", kind="eye")
    if mouth:
        made(s, g, "Mouth", *add(mouth), "6a2428", kind="eye")
    made(s, g, "Lines", *add(lines), INK, kind="eye")
    made(s, g, "Brows", *add(brows), brow, kind="eye")
    blush = [disc(k * .070, 1.516, .020, .011, .0014) for k in (-1, 1)]
    made(s, g, "Blush", *add(blush), ("e0957a", "c4785f")[second], kind="eye")
    if not second:
        q = np.random.default_rng(3)
        made(s, g, "Freckles", *add([disc(k * q.uniform(.030, .080), q.uniform(1.512, 1.538), .0026, .0024, .0022, n=6) for k in (-1, 1) for _ in range(6)]), "b06a48", kind="eye")


def head_of(s, g, second, mood):
    skin, shade, *_, jaw, high = LOOKS[second]
    turns = np.linspace(-180, 180, 41)[:-1]
    zs = np.r_[np.linspace(1.424, 1.50, 7), np.linspace(1.52, 1.66, 8), np.linspace(1.68, 1.718, 5)]
    rows = [[on_head(a, z, 0., jaw)[0] for a in turns] for z in zs]
    parts = [rows_of(rows)]
    neck = [[V((cos(w) * r, y + sin(w) * r, z)) for w in np.linspace(0, 2 * pi, 15)[:-1]] for r, y, z in ((.062, -.030, 1.36), (.056, -.026, 1.41), (.058, -.022, 1.47))]
    made(s, g, "Neck", *rows_of(neck), shade, shade, weights={"neck_01": 1.})
    made(s, g, "Face", *add(parts), skin, shade)
    nose = [[V((x, table(z)[1] * .985 + y, z)) for x, y in ((-w, -.010), (-w * .55, d * .75), (0, d), (w * .55, d * .75), (w, -.010))] for z, w, d in ((1.566, .008, .002), (1.545, .010, .010), (1.522, .013, .019), (1.508, .017, .023), (1.500, .013, .012), (1.496, .006, -.004))]
    made(s, g, "Nose", *rows_of(nose, closed=False), skin, shade)
    ears = []
    for k in (-1, 1):
        c = V((k * .116, -.012, 1.548))
        ears.append(rows_of([[c + V((k * o, cos(w) * r * .72 - .010 * sin(w), sin(w) * r)) for w in np.linspace(0, 2 * pi, 11)[:-1]] for r, o in ((.026, -.010), (.033, .006), (.030, .014), (.017, .006))]))
    made(s, g, "Ears", *add(ears), skin, shade)


def _cut(g, keep):
    """Takes out of the guard's body whatever belongs to the head and is not wanted. keep(corner count, lowest, highest, broad): a loose part of the model stays"""
    body = next(o for o in g.meshes if o.name.startswith("EchoGuard"))
    head = {v.index for v in body.vertex_groups if v.name == "Head"}
    bm = bmesh.new()
    bm.from_mesh(body.data)
    deform = bm.verts.layers.deform.active
    left, gone = {v for v in bm.verts if set(v[deform].keys()) <= head}, []
    while left:
        piece, todo = [], [left.pop()]
        while todo:
            v = todo.pop()
            piece.append(v)
            near = {e.other_vert(v) for e in v.link_edges} & left
            left -= near
            todo += near
        if not keep(len(piece), max(v.co.y for v in piece)):
            gone += piece
    bmesh.ops.delete(bm, geom=gone, context="VERTS")
    bm.to_mesh(body.data)
    bm.free()
    return body


def bare(s, second=False, mood="glad", sword=False, hood=True):
    """One of you two before the masks. The hood lies back, the face is to be seen."""
    g = guard(s, second, sword=sword)
    _cut(g, lambda n, y: False)
    head_of(s, g, second, mood)
    features(s, g, second, mood)
    hair_of(s, g, second)
    if hood:
        fallen_hood(s, g)
    return g.paint(only=("cloth",), tint=(CLOAKS[second], 1., "MULTIPLY"))


def masked(s, second=False, sword=False, cracked=False):
    """In the mask, as it was put on: whole, and nothing glows in its eyes yet."""
    g = guard(s, second, sword=sword)
    if not cracked:                                         # the crack is eleven slivers of three and four corners
        _cut(g, lambda n, y: n > 5)
    for o in g.meshes:
        for m in o.data.materials:
            if m and m.get("lit") and "echo" in m.name:
                m["lit"], m["flat"] = 0., lin("150d1c")
    return g.paint(only=("echo",))


MIDDLE = V((0, .14, 1.527))                                 # of the mask on the guard's face


def mask(s, at, turn=(0, 0, 0), size=1., cracked=False, split=0.):
    """
    A guard's mask by itself, the one from the model. turn: about x, y, z (degrees); at 0 it stands upright and looks along +y.
    split: broken along its crack, the halves so far apart (m). -> its parts
    """
    kept = s.__dict__.setdefault("masks", {})
    for side in ((-1, 1) if split else (0,)):
        if (cracked, side) not in kept:
            before = list(s.mine)
            body = _cut(guard(s, sword=False), lambda n, y: n in (121, 6) or n < 5 and cracked)
            bm, head = bmesh.new(), {v.index for v in body.vertex_groups if v.name == "Head"}
            bm.from_mesh(body.data)
            deform = bm.verts.layers.deform.active
            bmesh.ops.delete(bm, geom=[v for v in bm.verts if not set(v[deform].keys()) <= head], context="VERTS")
            for v in bm.verts:
                v.co -= MIDDLE
            if side:
                bmesh.ops.bisect_plane(bm, geom=[*bm.verts, *bm.edges, *bm.faces], plane_co=(0, 0, 0), plane_no=(side, .0, .06), clear_inner=True)
            data = bpy.data.meshes.new("Mask")
            bm.to_mesh(data)
            bm.free()
            for m in body.data.materials:
                data.materials.append(m)
            data.use_fake_user = True
            kept[cracked, side] = data
            for o in [o for o in s.mine if o not in before]:
                s.mine.remove(o)
                bpy.data.objects.remove(o)
    m = Matrix.Translation(V(at)) @ Matrix.Rotation(radians(turn[2]), 4, "Z") @ Matrix.Rotation(radians(turn[0]), 4, "X") @ Matrix.Rotation(radians(turn[1]), 4, "Y") @ Matrix.Scale(size, 4)
    out = []
    for side in ((-1, 1) if split else (0,)):
        o = s.link(bpy.data.objects.new("Mask", kept[cracked, side].copy()))
        o.matrix_world = m @ Matrix.Translation((side * split / 2, 0, 0)) @ Matrix.Rotation(radians(side * split * 160), 4, "Y")
        for i, q in enumerate(o.data.materials):
            n = q.copy()
            o.data.materials[i] = toon(n, s.look, lin("150d1c") if "echo" in q.name else None, glow=.6 if "echo" in q.name else 0.)
        out.append(o)
    bpy.context.view_layer.update()
    return out


if __name__ == "__main__":
    from stagekit import Stage, look
    from drawing import finish
    from inkkit import save
    out = sys.argv[sys.argv.index("--") + 1]
    s = Stage()
    pics = []
    s.look = look(edge=.4)
    for side, moods in ((25, ("glad", "calm", "shock")), (-70, ("grim", "asleep", "glad"))):
        s.clear()
        s.look = look(edge=.4)
        for i, second in enumerate((False, True)):
            for j, mood in enumerate(moods):
                bare(s, second, mood).clip("Guard_Idle").at(j * .62 + i * 1.95, 0, 0, yaw=(side if j % 2 else -side * .3))
        s.eye((1.6, 5.2, 1.55), (1.6, 0, 1.45), 38)
        s.sun(3, "ffeedd", 40, 40)
        pics.append(finish(s.shoot(1900, 560), bg="b9b4d8"))
    save(out, np.concatenate(pics, 0))
