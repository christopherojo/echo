"""What the Gleaner needs beyond the shared kits: rags, blossom, wrapped limbs, a colour per facet, and an export with its hook on a bone of its own.

The shared files stay as they are. commit() below is toonkit's with one more option (by_face), put in its place for this run only.
"""
import sys
from pathlib import Path
_claude = Path(__file__).resolve().parents[2]
sys.path[:0] = [str(_claude), str(_claude / "HighmarchFoes")]
import toonkit
from foekit import *

clamp = lambda v, a=0., b=1.: max(a, min(b, v))

def commit(bm, tint, weight, into=None, bevel=.004, tone=(.80, 1.), jitter=.035, edge=.10, ao=None, mat=None, smooth=True, keep=False, by_face=None):
    """toonkit.commit, plus by_face(face) -> colour or factor for that facet."""
    bm.normal_update()
    bm.faces.index_update()
    own = [by_face(f) for f in bm.faces] if by_face else None
    if not keep:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if all(e.is_manifold for e in bm.edges) and bm.calc_volume(signed=True) < 0:
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
    worn = set()
    if bevel > 0:
        sharp = [e for e in bm.edges if e.is_manifold and e.calc_face_angle(0) > radians(24)]
        worn = set(bmesh.ops.bevel(bm, geom=sharp, offset=bevel, segments=1, affect="EDGES", clamp_overlap=True)["faces"])
        own = None
    bm.normal_update()
    layer = bm.loops.layers.float_color.new("Shade")
    for i, f in enumerate(bm.faces):
        up = f.normal.dot(LIT) * .5 + .5
        t = tone[0] + (tone[1] - tone[0]) * up + random.uniform(-jitter, jitter) + (edge if f in worn else 0)
        for l in f.loops:
            c = tint(l.vert.co) if callable(tint) else tint
            if own:
                c = own[i](l.vert.co) if callable(own[i]) else own[i] if isinstance(own[i], V) else c * own[i]
            c = c * (t * (ao(l.vert.co) if ao else 1))
            l[layer] = (*[max(0, min(1, x)) for x in c], 1)
        f.smooth = smooth
    me = bpy.data.meshes.new("part")
    bm.to_mesh(me)
    bm.free()
    me.materials.append(toonkit._m["glow" if mat == "glow" else "painted"])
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
toonkit.commit = commit

glowing = dict(mat="glow", tone=(1, 1), jitter=0, bevel=0)

def rag(path, widths, out, tint, weight, thick=.010, jag=.30, **kw):
    """A torn strip of cloth: flat, folded along its middle, uneven at both sides, ending in a point. Eight triangles a step."""
    path = [V(p) for p in path]
    bm, rows = bmesh.new(), []
    for i, (p, w) in enumerate(zip(path[:-1], widths)):
        d = (path[i + 1] - path[max(0, i - 1)]).normalized()
        o = V(out(p)) if callable(out) else V(out)
        side = d.cross(o).normalized()
        n = side.cross(d).normalized()
        n = -n if n.dot(o) < 0 else n
        a, b = (.5 + (random.uniform(-jag, jag) if i else 0) for _ in (0, 1))
        rows.append([bm.verts.new(q) for q in (p - side * w * a, p + n * thick, p + side * w * b, p - n * thick * .5)])
    tip = bm.verts.new(path[-1])
    for r, s in zip(rows, rows[1:]):
        for k in range(4):
            bm.faces.new((r[k], r[(k + 1) % 4], s[(k + 1) % 4], s[k]))
    for k in range(4):
        bm.faces.new((rows[-1][k], rows[-1][(k + 1) % 4], tip))
    bm.faces.new(rows[0][::-1])
    return commit(bm, tint, weight, **{"bevel": 0, "tone": (.70, 1.10), "jitter": .05, **kw})

def wrapped(path, radii, tint, weight, turns=5, n=7, step=.008, slant=.35, **kw):
    """Bandage wound round a limb: a tube whose turns overlap like scales, each a little askew."""
    path, loops, tints = [V(p) for p in path], [], []
    whole = sum((b - a).length for a, b in zip(path, path[1:]))
    def along(s):
        for i, (a, b) in enumerate(zip(path, path[1:])):
            l = (b - a).length
            if s <= l or i == len(path) - 2:
                t = min(1, s / l)
                return a.lerp(b, t), radii[i] + (radii[i + 1] - radii[i]) * t, (b - a).normalized()
            s -= l
    for k in range(turns):
        for t, extra in ((k / turns, step), ((k + .88) / turns, 0.)):
            p, r, d = along(t * whole)
            _, u, w = frame_of(d)
            lean = slant * (1 if k % 2 else -1)
            loops.append([p + (u * cos(a) + w * sin(a)) * (r + extra) + d * cos(a + k) * r * lean for a in [2 * pi * j / n for j in range(n)]])
    return rings(loops, tint, weight, **{"bevel": 0, "tone": (.72, 1.06), "by_face": (lambda f: .80 if (f.index // n) % 2 and f.index < n * (2 * turns - 1) else random.uniform(.93, 1.06)), **kw})

def flower(c, out, r, weight, white, pink, heart, spin=None):
    """Five round petals in a shallow cup, seen from above and below: 45 triangles."""
    c, (d, u, w) = V(c), frame_of(out)
    spin = random.uniform(0, 6) if spin is None else spin
    ring = lambda a, q, h: c + (u * cos(a) + w * sin(a)) * r * q + d * r * h
    bm = bmesh.new()
    mid, rim = bm.verts.new(c + d * r * .02), []
    for k in range(5):
        a = spin + 2 * pi * k / 5
        far = random.uniform(.94, 1.06)
        rim += [bm.verts.new(ring(a - .42, .84 * far, .23)), bm.verts.new(ring(a + .03, 1.02 * far, .29)), bm.verts.new(ring(a + .44, .83 * far, .21)), bm.verts.new(ring(a + pi / 5, .46, .09))]
    under = bm.verts.new(c - d * r * .10)
    n = len(rim)
    for k in range(n):
        bm.faces.new((mid, rim[k], rim[(k + 1) % n]))
    for k in range(5):
        # From below a petal is one plain facet.
        bm.faces.new((under, rim[4 * k + 3], rim[4 * k + 2], rim[4 * k + 1], rim[4 * k], rim[4 * k - 1]))
    commit(bm, lambda p: pink.lerp(white, clamp(((p - c).length / r - .18) * 1.9)), weight, bevel=0, tone=(.90, 1.06), jitter=.02, keep=True)
    bm = bmesh.new()
    top, foot_ = bm.verts.new(c + d * r * .30), [bm.verts.new(ring(spin + 2 * pi * k / 5 + .6, .20, .06)) for k in range(5)]
    for k in range(5):
        bm.faces.new((top, foot_[k], foot_[(k + 1) % 5]))
    commit(bm, heart, weight, bevel=0, tone=(.9, 1.1), keep=True)
def leaflet(a, b, out, wide, tint, weight):
    a, b, out = V(a), V(b), V(out).normalized()
    s = (b - a).cross(out).normalized()
    m = a.lerp(b, .42)
    hull([a, b, m + s * wide * .5 + out * wide * .18, m - s * wide * .5 + out * wide * .18, m - out * .002], tint, weight, bevel=0, tone=(.66, 1.12), jitter=.05)

def decal(points, tint, weight, **kw):
    """A flat patch of paint lying on a surface; the points run round it, seen from outside counter-clockwise."""
    bm = bmesh.new()
    f = bm.faces.new([bm.verts.new(p) for p in points])
    bmesh.ops.triangulate(bm, faces=[f])
    commit(bm, tint, weight, **{"bevel": 0, "tone": (1, 1), "jitter": 0, "keep": True, **kw})

def clip(name, frames, pose, sized=()):
    """Bakes every frame; pose(frame) gives armature-space matrices for every bone. Bones in sized may also change size."""
    rig = foekit_rig[0]
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = act
    FAULTS.clear()
    last = {}
    for f in range(frames + 1):
        d = pose(f)
        for bone in rig.pose.bones:
            up, r = PARENT[bone.name], REST[bone.name]
            local = r.inverted() @ ((d[up].inverted() if up else Matrix()) @ d[bone.name]) @ r
            at, q, size = local.decompose()
            if bone.name in last and last[bone.name].dot(q) < 0:
                q.negate()
            last[bone.name] = q
            bone.rotation_mode = "QUATERNION"
            bone.location, bone.rotation_quaternion = at, q
            bone.keyframe_insert("location", frame=f + 1)
            bone.keyframe_insert("rotation_quaternion", frame=f + 1)
            if bone.name in sized:
                bone.scale = size
                bone.keyframe_insert("scale", frame=f + 1)
    for c in act.fcurves:
        for k in c.keyframe_points:
            k.interpolation = "LINEAR"
    rest(rig)
    print("CLIP", name, frames, "frames", {k: round(v, 3) for k, v in FAULTS.items() if v > .006})
    return act

def finish(root, name, rig, body_name, weapon_name, hangs_on, shadow=.6, strength=2.2, actions=None, write=True):
    """toonkit.finish, with the weapon on a bone of its own. Writes <name>.fbx, <name>_Animations.fbx, <name>.materials.json, <name>.blend."""
    body, blade = joined(BODY, body_name), joined(WEAPON, weapon_name)
    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
    body.parent = rig
    body.modifiers.new("Armature", "ARMATURE").object = rig
    if rig.animation_data:
        rig.animation_data.action = None
    rest(rig)
    world = blade.matrix_world.copy()
    blade.parent, blade.parent_type, blade.parent_bone = rig, "BONE", hangs_on
    bpy.context.view_layer.update()
    blade.matrix_world = world
    tris = [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in (body, blade)]
    print("MODEL", name, "tris", tris, sum(tris), "bones", len(rig.data.bones), "height at rest", round(max(v.co.z for v in body.data.vertices), 3))
    if not write:
        return body, blade
    def export(path, objects, bake):
        bpy.ops.object.select_all(action="DESELECT")
        for o in objects:
            o.select_set(True)
        bpy.context.view_layer.objects.active = rig
        bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_ALL",
                                 add_leaf_bones=False, bake_anim=bake, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                                 bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0., mesh_smooth_type="FACE", colors_type="LINEAR",
                                 use_armature_deform_only=False, primary_bone_axis="Y", secondary_bone_axis="X")
    export(root / f"{name}.fbx", [rig, body, blade], False)
    if actions:
        export(root / f"{name}_Animations.fbx", [rig], True)
    m = toonkit._m
    (root / f"{name}.materials.json").write_text(json.dumps({
        m["painted"].name: dict(kind="toon", color="#ffffff", shade=True, shadow=shadow),
        m["glow"].name: dict(kind="glow", color="#" + m["colour"], strength=strength, alpha=1.0)}, indent=2) + "\n", encoding="utf-8")
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(root / f"{name}.blend"), compress=True)
    return body, blade

import foekit
foekit_rig = foekit._rig
