"""Shared modelling helpers for Claude's characters (EchoGuard, Lunger, Spitter, Bulwark).

Everything is one white toon material times painted vertex colour ("Shade"), plus one glow material. Parts are built with
bmesh, painted facet by facet, bound to bones by a function of position, then joined into one body and one weapon.
Models face +Y with Z up, so a character's left is -X; the humanoids rest with their arms straight out along X.
"""
import bpy, bmesh, json, math, random, sys
from pathlib import Path
from mathutils import Vector as V, Matrix, noise
from mathutils.bvhtree import BVHTree
from math import sin, cos, pi, radians

PROJECT = Path(__file__).resolve().parents[3]
CHARACTERS = PROJECT / "Assets/Echo/Art/Characters"
PREVIEW = Path(sys.argv[sys.argv.index("preview") + 1]) if "preview" in sys.argv else None
HEAD, TAIL, BODY, WEAPON = {}, {}, [], []
LIT = V((.25, .45, .86)).normalized()
GLOW = V((1, 1, 1))
_m = {}

def lin(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return V([x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in c])

def start(prefix, glow, seed, clips=None):
    """A fresh scene with the two materials and, for a character that keeps its skeleton, the rig from its clips file."""
    random.seed(seed)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig = None
    if clips:
        bpy.ops.import_scene.fbx(filepath=str(CHARACTERS / clips))
        rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
        know(rig)
    bpy.context.scene.render.fps = 30
    for key, name, colour in (("painted", prefix + "_painted", "ffffff"), ("glow", prefix + "_echo", glow)):
        _m[key] = bpy.data.materials.new(name)
        _m[key].diffuse_color = (*lin(colour), 1)
    _m["colour"] = glow
    return rig

def know(rig):
    HEAD.update({b.name: b.head_local.copy() for b in rig.data.bones})
    TAIL.update({b.name: b.tail_local.copy() for b in rig.data.bones})

# ---- weights ------------------------------------------------------------------------------------------------------
def mix(a, b, t):
    t = max(0., min(1., t))
    t = t * t * (3 - 2 * t)
    out = {k: w * (1 - t) for k, w in a.items()}
    for k, w in b.items():
        out[k] = out.get(k, 0) + w * t
    return {k: w for k, w in out.items() if w > .001}

def ramp(x, a, b):
    return (x - a) / (b - a)

def tag(p):
    return "_r" if p.x > 0 else "_l"

def only(bone):
    return lambda p: {bone: 1}

def torso(p):
    w = mix({"pelvis": 1}, {"spine_01": 1}, ramp(p.z, .93, 1.02))
    w = mix(w, {"spine_02": 1}, ramp(p.z, 1.05, 1.14))
    return mix(w, {"spine_03": 1}, ramp(p.z, 1.16, 1.26))

def leg(p):
    s = tag(p)
    w = mix({"calf" + s: 1}, {"thigh" + s: 1}, ramp(p.z, .43, .57))
    return mix(w, {"pelvis": 1}, ramp(p.z, .74, .93) * (1. if abs(p.x) > .05 else 1.15))

def arm(p):
    s, x = tag(p), abs(p.x)
    shoulder, elbow, wrist = (abs(HEAD[b + s].x) for b in ("upperarm", "lowerarm", "hand"))
    w = mix({"spine_03": .4, "clavicle" + s: .6}, {"upperarm" + s: 1}, ramp(x, shoulder - .03, shoulder + .05))
    w = mix(w, {"lowerarm" + s: 1}, ramp(x, elbow - .037, elbow + .038))
    return mix(w, {"hand" + s: 1}, ramp(x, wrist - .016, wrist + .03))

def foot(p):
    s = tag(p)
    w = mix({"foot" + s: 1}, {"ball" + s: 1}, ramp(p.y, .02, .08))
    return mix(w, {"calf" + s: 1}, ramp(p.z, .085, .13))

def cape(p):
    """A short cape lies over the shoulders and goes with the arms."""
    s, x = tag(p), abs(p.x)
    return mix({"spine_03": 1}, {"upperarm" + s: .72, "clavicle" + s: .28}, ramp(x, .12, .27))

def cowl(p):
    return mix({"spine_03": 1}, {"neck_01": .6, "Head": .4}, ramp(p.z, 1.33, 1.43))

def cloak(p):
    w = mix({"pelvis": .75, "spine_01": .25}, {"spine_01": .4, "spine_02": .6}, ramp(p.z, .92, 1.12))
    w = mix(w, {"spine_03": 1}, ramp(p.z, 1.12, 1.27))
    # The hem gives a little with each leg, so it doesn't cut through a long stride.
    legs = {"pelvis": .5, "thigh_r": .25 * (1 + max(-1, min(1, p.x / .2))), "thigh_l": .25 * (1 - max(-1, min(1, p.x / .2)))}
    return mix(legs, w, ramp(p.z, .55, .92))

def tails(p):
    legs = {"pelvis": .45, "thigh_r": .275 * (1 + max(-1, min(1, p.x / .1))), "thigh_l": .275 * (1 - max(-1, min(1, p.x / .1)))}
    return mix(legs, {"pelvis": 1}, ramp(p.z, .7, .93))

# ---- geometry -----------------------------------------------------------------------------------------------------
def commit(bm, tint, weight, into=None, bevel=.004, tone=(.80, 1.), jitter=.035, edge=.10, ao=None, mat=None, smooth=True, keep=False):
    """Paints one part by facet (a lit top, a darker underside, a small random tone, pale worn edges) and binds it."""
    bm.normal_update()
    if not keep:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        # That guesses, and guesses wrong on thin shells that are nearly flat: inside out, a game draws only their black outline.
        if all(e.is_manifold for e in bm.edges) and bm.calc_volume(signed=True) < 0:
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
    worn = set()
    if bevel > 0:
        sharp = [e for e in bm.edges if e.is_manifold and e.calc_face_angle(0) > radians(24)]
        worn = set(bmesh.ops.bevel(bm, geom=sharp, offset=bevel, segments=1, affect="EDGES", clamp_overlap=True)["faces"])
    bm.normal_update()
    layer = bm.loops.layers.float_color.new("Shade")
    for f in bm.faces:
        up = f.normal.dot(LIT) * .5 + .5
        t = tone[0] + (tone[1] - tone[0]) * up + random.uniform(-jitter, jitter) + (edge if f in worn else 0)
        for l in f.loops:
            c = (tint(l.vert.co) if callable(tint) else tint) * (t * (ao(l.vert.co) if ao else 1))
            l[layer] = (*[max(0, min(1, x)) for x in c], 1)
        f.smooth = smooth
    me = bpy.data.meshes.new("part")
    bm.to_mesh(me)
    bm.free()
    me.materials.append(_m["glow" if mat == "glow" else "painted"])
    o = bpy.data.objects.new("part", me)
    bpy.context.scene.collection.objects.link(o)
    if weight:
        groups = {}
        for v in me.vertices:
            for bone, w in weight(v.co).items():
                if bone not in groups:
                    assert bone in HEAD, bone
                    groups[bone] = o.vertex_groups.new(name=bone)
                groups[bone].add([v.index], w, "REPLACE")
    (BODY if into is None else into).append(o)
    return o

def hull(points, tint, weight, **kw):
    bm = bmesh.new()
    for p in points:
        bm.verts.new(p)
    r = bmesh.ops.convex_hull(bm, input=bm.verts)
    bmesh.ops.delete(bm, geom=list({g for g in r["geom_interior"] + r["geom_unused"] if isinstance(g, bmesh.types.BMVert)}), context="VERTS")
    bmesh.ops.dissolve_limit(bm, angle_limit=radians(3), verts=bm.verts, edges=bm.edges)
    return commit(bm, tint, weight, **kw)

def rings(loops, tint, weight, caps=(True, True), closed=False, **kw):
    """Skins a stack of equal-length closed loops; closed joins the last to the first (a torus)."""
    bm = bmesh.new()
    made = [[bm.verts.new(p) for p in loop] for loop in loops]
    n = len(loops[0])
    for a, b in list(zip(made, made[1:])) + ([(made[-1], made[0])] if closed else []):
        for i in range(n):
            bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    if not closed:
        if caps[0]:
            bm.faces.new(made[0][::-1])
        if caps[1]:
            bm.faces.new(made[-1])
    return commit(bm, tint, weight, **kw)

def oval(c, rx, ry, n=10, spin=0., axis="z", rough=0.):
    """A loop round z (or x, for the arms); a little rough so facets differ."""
    c, out = V(c), []
    for i in range(n):
        a = spin + 2 * pi * i / n
        k = 1 + random.uniform(-rough, rough)
        p = V((cos(a) * rx * k, sin(a) * ry * k, 0))
        out.append(c + (p if axis == "z" else V((0, p.x, p.y))))
    return out

def tube(path, radii, tint, weight, n=8, flat=1., rough=0., **kw):
    """Loops square to a path of points."""
    path, loops = [V(p) for p in path], []
    for i, (p, r) in enumerate(zip(path, radii)):
        d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        u = d.cross(V((0, 0, 1)) if abs(d.z) < .9 else V((0, 1, 0))).normalized()
        w = d.cross(u)
        loops.append([p + (u * cos(a) + w * sin(a) * flat) * r * (1 + random.uniform(-rough, rough)) for a in [2 * pi * k / n for k in range(n)]])
    return rings(loops, tint, weight, **kw)

def band(c, axis, inner, outer, half, tint, weight, n=10, spin=0., squash=1., **kw):
    """A flat-sided metal ring round an axis."""
    c, d = V(c), V(axis).normalized()
    u = d.cross(V((0, 0, 1)) if abs(d.z) < .9 else V((0, 1, 0))).normalized()
    w = d.cross(u)
    loop = lambda r, h: [c + d * h + (u * cos(a) + w * sin(a) * squash) * r for a in [spin + 2 * pi * k / n for k in range(n)]]
    return rings([loop(inner, -half), loop(outer, -half), loop(outer, half), loop(inner, half)], tint, weight, closed=True, **kw)

def stud(c, out, r, tint, weight, high=.6, **kw):
    """A faceted rivet."""
    c, d = V(c), V(out).normalized()
    u = d.cross(V((0, 0, 1)) if abs(d.z) < .9 else V((0, 1, 0))).normalized()
    w = d.cross(u)
    return hull([c + d * h + (u * cos(a) + w * sin(a)) * q for q, h in ((r, -r * .3), (r * .62, r * high)) for a in [2 * pi * k / 6 for k in range(6)]], tint, weight, bevel=0, **kw)

def sides(make):
    for s in (-1, 1):
        make(s)

def torn(k, amount):
    return amount * (1 if k % 2 else .15) * random.uniform(.5, 1.1)

def sheet(grid, tint, weight, thick, closed, holes=(), bevel=0, **kw):
    """Double-sided cloth or plate from a grid of (point, outward normal); holes are (row, column) cells left out."""
    bm = bmesh.new()
    outer = [[bm.verts.new(p) for p, n in row] for row in grid]
    inner = [[bm.verts.new(p - n * thick) for p, n in row] for row in grid]
    count, tall = len(grid[0]), len(grid)
    cells = {(i, j) for i in range(tall - 1) for j in (range(count) if closed else range(count - 1))} - set(holes)
    for i, j in cells:
        k = (j + 1) % count
        bm.faces.new((outer[i][j], outer[i + 1][j], outer[i + 1][k], outer[i][k]))
        bm.faces.new((inner[i][j], inner[i][k], inner[i + 1][k], inner[i + 1][j]))
        # A wall wherever the neighbouring cell is missing: the hem, the sides and round every hole.
        for (ni, nj), (a, b) in (((i - 1, j), ((i, j), (i, k))), ((i + 1, j), ((i + 1, k), (i + 1, j))),
                                 ((i, (j - 1) % count if closed else j - 1), ((i + 1, j), (i, j))), ((i, k if closed else j + 1), ((i, k), (i + 1, k)))):
            if (ni, nj) not in cells:
                (ai, aj), (bi, bj) = a, b
                bm.faces.new((outer[ai][aj], outer[bi][bj], inner[bi][bj], inner[ai][aj]))
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context="VERTS")
    return commit(bm, tint, weight, bevel=bevel, **kw)

def ribbon(path, widths, thick, tint, weight, ragged=0, side=(1, 0, 0), **kw):
    """A strip of cloth along a path; the end can be torn."""
    n, side, grid = 4, V(side), []
    for i, (p, w) in enumerate(zip(path, widths)):
        p = V(p)
        d = (V(path[min(i + 1, len(path) - 1)]) - V(path[max(i - 1, 0)])).normalized()
        out = side.cross(d).normalized()
        out = -out if out.y < 0 else out
        grid.append([(p + side * w * (j / n - .5) - out * abs(j / n - .5) * .018 - d * (random.uniform(-ragged * .4, ragged) if i == len(path) - 1 else 0), out) for j in range(n + 1)])
    return sheet(grid, tint, weight, thick, False, **kw)

def fingers(s, tint, radius=1., thumb=1.):
    """Fingers along their own bones: 01 runs down inside the palm, so each leaves from the far end of it."""
    side = "_r" if s > 0 else "_l"
    for finger, r in (("index", .0125), ("middle", .0132), ("ring", .0125), ("pinky", .011)):
        r *= radius
        chain = [HEAD[f"{finger}_0{k}{side}"] for k in (1, 2, 3)] + [HEAD.get(f"{finger}_04_leaf{side}", TAIL[f"{finger}_03{side}"])]
        points = [chain[1] - V((s * .012, 0, 0)), chain[2], chain[3] + V((s * .008, 0, 0))]
        for k in range(2):
            a, b = points[k], points[k + 1]
            hull([p for q, rr in ((a, r), (b, r * (.94 if k == 0 else .78))) for p in oval(q, rr, rr, 6, .5, "x")] + ([b + V((s * .007 * radius, 0, 0))] if k else []),
                 tint * (1.02 if k else 1), only(f"{finger}_0{k + 2}{side}"), bevel=0, jitter=.03)
    points = [HEAD[f"thumb_0{k}{side}"] for k in (1, 2, 3)] + [HEAD.get(f"thumb_04_leaf{side}", TAIL[f"thumb_03{side}"])]
    for k in range(3):
        a, b, r = points[k], points[k + 1], (.0185, .0155, .0135)[k] * thumb
        d = (b - a).normalized()
        u = d.cross(V((0, 0, 1))).normalized()
        w = d.cross(u)
        hull([q + (u * cos(t) + w * sin(t)) * rr for q, rr in ((a - d * .006, r), (b, r * .86)) for t in [j * pi / 3 for j in range(6)]], tint, only(f"thumb_0{k + 1}{side}"), bevel=0, jitter=.03)

class Mask:
    """A smooth face plate: round at the brow, drawn in to the chin, with flat shapes laid on it."""
    def __init__(self, centre, wide, high, deep=.066, chin=.22, nose=.012):
        self.c, self.w, self.h, self.deep, self.chin, self.nose = V(centre), wide, high, deep, chin, nose

    def edge(self, a):
        return cos(a) * self.w * (1 - self.chin * max(0, -sin(a)) ** 1.6), self.c.z + sin(a) * self.h

    def point(self, x, z, out=0.):
        dx, dz = x / self.w, (z - self.c.z) / self.h
        d = min(1, math.hypot(dx * (1 + self.chin * 1.27 * max(0, -dz) ** 1.6), dz))
        return V((x, self.c.y + self.deep * (1 - d ** 2.2) + self.nose * max(0, 1 - abs(dx) * 4) * (dz < .15) + out, z))

    def build(self, tint, count=24, levels=(0., .30, .58, .82, 1.), smooth=True, **kw):
        bm, rim = bmesh.new(), [self.edge(2 * pi * k / count) for k in range(count)]
        rows = [[bm.verts.new(self.point(0, self.c.z))]]
        for q in levels[1:]:
            rows.append([bm.verts.new(self.point(x * q, self.c.z + (z - self.c.z) * q)) for x, z in rim])
        rows.append([bm.verts.new(V((x * .985, self.c.y - .03, self.c.z + (z - self.c.z) * .985))) for x, z in rim])
        for k in range(count):
            bm.faces.new((rows[0][0], rows[1][k], rows[1][(k + 1) % count]))
        for a, b in zip(rows[1:], rows[2:]):
            for k in range(count):
                bm.faces.new((a[k], b[k], b[(k + 1) % count], a[(k + 1) % count]))
        bm.faces.new(rows[-1])
        commit(bm, tint, only("Head"), bevel=0, smooth=smooth, **{"tone": (.88, 1.02), "jitter": .008, **kw})

    def decal(self, points, tint, out, mat=None):
        bm = bmesh.new()
        f = bm.faces.new([bm.verts.new(self.point(x, z, out)) for x, z in points])
        f.normal_update()
        if f.normal.y < 0:
            f.normal_flip()
        commit(bm, tint, only("Head"), bevel=0, tone=(1, 1), jitter=0, mat=mat, keep=True)

    def crack(self, path, tint, wide=.0026, taper=False):
        for i, ((x0, z0), (x1, z1)) in enumerate(zip(path, path[1:])):
            if taper and i == len(path) - 2:
                self.decal([(x0 - wide * .7, z0 + wide * .7), (x0 + wide * .7, z0 - wide * .7), (x1, z1)], tint, .0022)
            else:
                self.decal([(x0 - wide, z0 + .001), (x0 + wide, z0 + .001), (x1 + wide, z1 - .001), (x1 - wide, z1 - .001)], tint, .0022)

def shell(profile, tint, n=14, cy=-.004, **kw):
    """Rings round the skull: (height, half width, half depth)."""
    rings([oval((0, cy, z), rx, ry, n, pi / n) for z, rx, ry in profile], tint, only("Head"), **{"bevel": .005, "edge": .18, **kw})

def face(skin, hair, white, dark, moustache=True):
    """A bare head: skull, nose, ears, open eyes, brows."""
    head = only("Head")
    shell(((1.375, .046, .060), (1.405, .078, .088), (1.460, .102, .108), (1.530, .112, .118), (1.600, .108, .116), (1.650, .070, .078)), skin, cy=.006, edge=.04, tone=(.86, 1.04), jitter=.015)
    hull([V((sx * w, y, z)) for w, y, z in ((.010, .120, 1.548), (.020, .118, 1.478), (.014, .150, 1.490), (.007, .128, 1.545)) for sx in (-1, 1)], skin * 1.05, head, bevel=.004, edge=.05)
    for s in (-1, 1):
        hull([V((s * x, y, z)) for x, y, z in ((.108, .012, 1.540), (.108, -.022, 1.540), (.128, -.020, 1.545), (.126, .006, 1.535), (.110, .006, 1.478), (.116, -.016, 1.482))], skin * .96, head, bevel=.004, edge=.04)
        eye = lambda r, y, dz=0.: [V((s * .045 + cos(a) * r, y, 1.530 + dz + sin(a) * r * 1.15)) for a in [2 * pi * k / 8 for k in range(8)]]
        hull(eye(.019, .108) + eye(.017, .117), white * 1.08, head, bevel=0, edge=0, tone=(1, 1), jitter=0)
        hull(eye(.0095, .114) + eye(.0085, .121), dark, head, bevel=0, tone=(1, 1), jitter=0)
        hull([V((s * x, y, z)) for x, y, z in ((.020, .114, 1.562), (.022, .126, 1.570), (.072, .098, 1.580), (.070, .110, 1.590), (.046, .122, 1.586), (.045, .118, 1.572))], hair, head, bevel=0)
        if moustache:
            tube([(s * .006, .128, 1.466), (s * .034, .126, 1.462), (s * .062, .108, 1.442)], (.011, .014, .004), hair, head, n=6, bevel=0)

# ---- one mesh each, bound, exported and previewed -------------------------------------------------------------------
def joined(objects, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    if len(objects) > 1:
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = o.data.name = name
    # Crisp facets with soft corners.
    m = o.modifiers.new("Facets", "WEIGHTED_NORMAL")
    m.weight, m.keep_sharp = 100, True
    bpy.ops.object.modifier_apply(modifier=m.name)
    return o

def finish(root, name, rig, body_name, weapon_name=None, shadow=.6, strength=2.4, actions=None):
    """Joins, binds and writes <name>.fbx, <name>.materials.json and <name>.blend, plus <name>_Animations.fbx for a rig of our own."""
    guard = joined(BODY, body_name)
    blade = joined(WEAPON, weapon_name) if weapon_name else None
    loose = [v.index for v in guard.data.vertices if abs(sum(g.weight for g in v.groups) - 1) > .02 or len(v.groups) > 4]
    if loose:
        bpy.ops.object.select_all(action="DESELECT")
        guard.select_set(True)
        bpy.context.view_layer.objects.active = guard
        bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    guard.parent = rig
    guard.modifiers.new("Armature", "ARMATURE").object = rig
    if rig.animation_data:
        rig.animation_data.action = None
    rest(rig)
    if blade:
        world = blade.matrix_world.copy()
        blade.parent, blade.parent_type, blade.parent_bone = rig, "BONE", "hand_r"
        bpy.context.view_layer.update()
        blade.matrix_world = world
    pieces = [o for o in (guard, blade) if o]

    def export(path, objects, bake):
        bpy.ops.object.select_all(action="DESELECT")
        for o in objects:
            o.select_set(True)
        bpy.context.view_layer.objects.active = rig
        bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_ALL",
                                 add_leaf_bones=False, bake_anim=bake, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                                 bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0., mesh_smooth_type="FACE", colors_type="LINEAR",
                                 use_armature_deform_only=False, primary_bone_axis="Y", secondary_bone_axis="X")
    export(root / f"{name}.fbx", [rig] + pieces, False)
    if actions:
        export(root / f"{name}_Animations.fbx", [rig], True)
    (root / f"{name}.materials.json").write_text(json.dumps({
        _m["painted"].name: dict(kind="toon", color="#ffffff", shade=True, shadow=shadow),
        _m["glow"].name: dict(kind="glow", color="#" + _m["colour"], strength=strength, alpha=1.0)}, indent=2) + "\n", encoding="utf-8")
    tris = [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in pieces]
    print("MODEL", name, "tris", tris, "height", round(max(v.co.z for v in guard.data.vertices), 3), "rebound", len(loose))
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(root / f"{name}.blend"), compress=True)
    return guard, blade

def rest(rig):
    for b in rig.pose.bones:
        b.matrix_basis = Matrix()
    bpy.context.view_layer.update()

class Preview:
    """Renders with the game's two-tone light and ink outline."""
    def __init__(self, rig, pieces, size=(560, 760), line=.005):
        self.rig = rig
        scene = bpy.context.scene
        for key in ("painted", "glow"):
            m = _m[key]
            m.use_nodes = True
            nt = m.node_tree
            nt.nodes.clear()
            end, glow = nt.nodes.new("ShaderNodeOutputMaterial"), nt.nodes.new("ShaderNodeEmission")
            nt.links.new(glow.outputs[0], end.inputs[0])
            if key == "glow":
                glow.inputs[0].default_value = (*lin(_m["colour"]), 1)
                continue
            diffuse, rgb, step_, attr, mult = (nt.nodes.new(n) for n in ("ShaderNodeBsdfDiffuse", "ShaderNodeShaderToRGB", "ShaderNodeValToRGB", "ShaderNodeVertexColor", "ShaderNodeMix"))
            attr.layer_name = "Shade"
            step_.color_ramp.interpolation = "CONSTANT"
            step_.color_ramp.elements[0].color, step_.color_ramp.elements[1].color = (.54, .50, .63, 1), (1, 1, 1, 1)
            step_.color_ramp.elements[1].position = .22
            mult.data_type, mult.blend_type = "RGBA", "MULTIPLY"
            mult.inputs[0].default_value = 1
            for a, b in ((diffuse.outputs[0], rgb.inputs[0]), (rgb.outputs[0], step_.inputs[0]), (step_.outputs[0], mult.inputs[6]), (attr.outputs[0], mult.inputs[7]), (mult.outputs[2], glow.inputs[0])):
                nt.links.new(a, b)
        ink = bpy.data.materials.new("Ink")
        ink.use_nodes = True
        ink.node_tree.nodes.clear()
        e, end = ink.node_tree.nodes.new("ShaderNodeEmission"), ink.node_tree.nodes.new("ShaderNodeOutputMaterial")
        e.inputs[0].default_value = (.012, .009, .012, 1)
        ink.node_tree.links.new(e.outputs[0], end.inputs[0])
        ink.use_backface_culling = True
        for o in pieces:
            o.data.materials.append(ink)
            m = o.modifiers.new("Ink", "SOLIDIFY")
            m.thickness, m.offset, m.use_flip_normals, m.material_offset, m.use_rim = -line, -1, True, 5, False
        self.sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
        self.sun.data.energy = 3.14
        self.cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
        for o in (self.sun, self.cam):
            scene.collection.objects.link(o)
        scene.world = bpy.data.worlds.new("World")
        scene.world.use_nodes = True
        scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.42, .39, .40, 1)
        scene.camera = self.cam
        self.cam.data.type = "ORTHO"
        scene.render.engine = "BLENDER_EEVEE_NEXT"
        scene.eevee.use_shadows = False
        scene.view_settings.view_transform = "Standard"
        scene.render.resolution_x, scene.render.resolution_y = size

    def shot(self, name, yaw, focus=(0, 0, .87), scale=1.95, lift=.06):
        a = radians(yaw)
        d = V((sin(a), cos(a), lift)).normalized()
        self.cam.location = V(focus) + d * max(6, scale)
        self.cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
        self.cam.data.ortho_scale = scale
        s = V((sin(a + .7), cos(a + .7), .9)).normalized()
        self.sun.rotation_euler = (-s).to_track_quat("-Z", "Y").to_euler()
        bpy.context.scene.render.filepath = str(PREVIEW / f"{name}.png")
        bpy.ops.render.render(write_still=True)

    def pose(self, clip, frame):
        rest(self.rig)
        self.rig.animation_data.action = next(a for a in bpy.data.actions if a.name.split("|")[-1] == clip)
        bpy.context.scene.frame_set(frame)

    def lower_arms(self, degrees):
        """The sheets' stance: rest pose with the arms brought down."""
        self.rig.animation_data.action = None
        rest(self.rig)
        for s, side in ((1, "_r"), (-1, "_l")):
            b = self.rig.pose.bones["upperarm" + side]
            r = b.bone.matrix_local.to_3x3()
            b.rotation_mode = "QUATERNION"
            b.rotation_quaternion = (r.inverted() @ Matrix.Rotation(s * radians(degrees), 3, "Y") @ r).to_quaternion()

    def weapon(self, name, centre, scale, size=(1120, 420)):
        """Straight down on the weapon, as the sheets draw it."""
        self.rig.animation_data.action = None
        rest(self.rig)
        self.cam.location = V(centre) + V((0, 0, 5))
        self.cam.rotation_euler = (0, 0, radians(90))
        self.cam.data.ortho_scale = scale
        self.sun.rotation_euler = (radians(25), radians(-30), 0)
        bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y = size
        bpy.context.scene.render.filepath = str(PREVIEW / f"{name}.png")
        bpy.ops.render.render(write_still=True)
