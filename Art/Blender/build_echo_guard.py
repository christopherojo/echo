"""
Builds the player character (the outcast echo guard, D27) on the reshaped Quaternius base body (D28): fits the
clothes to the body, binds everything to the base rig, puts the broken greatsword in the right hand, plays animations
from the Universal Animation Library and renders a turnaround, a pose sheet and a close-up.

Run headless from the repo root:
    blender -b --factory-startup -P Art/Blender/build_echo_guard.py -- Art/Blender/out [--no-render]

It also exports the rigged character for Unity to Assets/Echo/Art/Characters/EchoGuard/: EchoGuard.fbx (one skinned
mesh, the sword as a child of the right hand bone, no animation) and EchoGuard.materials.json (what each material
slot is, so the Unity builder can make matching toon materials).

Blender axes: Z up, the character faces +Y, so its right hand is on +X.
"""
import json
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.kdtree import KDTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import echo_art as art  # noqa: E402
from echo_art import glow, loft, prim, rng, segment, strip, toon  # noqa: E402
from reshape_base_body import ROOT, build_body  # noqa: E402
from sword_swings import build_swings  # noqa: E402

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = os.path.abspath(next((a for a in ARGS if not a.startswith("--")), os.path.join(ROOT, "Art/Blender/out")))
RENDER = "--no-render" not in ARGS
EXPORT_DIR = os.path.join(ROOT, "Assets/Echo/Art/Characters/EchoGuard")
OPENING = "--opening" in ARGS
if OPENING:
    import OpeningCast.cast as cast
    OUT = os.path.join(ROOT, "Art/Blender/OpeningCast")
    EXPORT_DIR = os.path.join(OUT, "FBX")
    RENDER = False
os.makedirs(OUT, exist_ok=True)
ANIMATIONS = os.path.join(ROOT, "Art/ThirdParty/Quaternius/UAL1_Standard.fbx")

armature, body = build_body()
scene = bpy.context.scene
guard_col = bpy.data.collections.new("EchoGuard")
scene.collection.children.link(guard_col)
art.set_target(guard_col)
for o in (armature, body):
    art.link(o)

BONES = {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in armature.data.bones}
GROUPS = {g.index: g.name for g in body.vertex_groups}
EYES = [Vector(body["eye_r"]), Vector(body["eye_l"])]
RIGHT_FINGERS = [n for n in BONES if n.endswith("_r") and n.split("_")[0] in ("index", "middle", "ring", "pinky", "thumb")]


def smoothstep(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def lerp_table(table, x):
    """Piecewise-linear lookup in [(x, y), ...] sorted by x."""
    if x <= table[0][0]:
        return table[0][1]
    for (x0, y0), (x1, y1) in zip(table, table[1:]):
        if x <= x1:
            return y0 + (y1 - y0) * (x - x0) / (x1 - x0)
    return table[-1][1]


def weight_sum(w, *prefixes):
    return sum(v for k, v in w.items() if k.startswith(prefixes))


def dominant(w):
    return max(w.items(), key=lambda kv: kv[1])[0] if w else ""


def bone_axis(name):
    h, t = BONES[name]
    return h, (t - h).normalized(), (t - h).length


def around(p, origin, axis):
    """Position along an axis and the angle around it."""
    d = p - origin
    t = d.dot(axis)
    radial = d - axis * t
    ref = Vector((0, 0, 1)) if abs(axis.z) < 0.7 else Vector((0, 1, 0))
    u = (ref - axis * ref.dot(axis)).normalized()
    v = axis.cross(u)
    return t, math.atan2(radial.dot(v), radial.dot(u)), radial


# ================================================================ clothes fitted from the body itself
# Each garment is a copy of the body's own surface, cut to shape and pushed outward, so it keeps the base rig's
# weights and deforms with the body exactly.
covered = set()


def body_weights(bm, v, deform):
    return {GROUPS[i]: w for i, w in v[deform].items() if i in GROUPS and w > 0.0}


def extract(name, keep, displace, mat, cuts=0, solidify=0.006, subdiv=1, hide_body=True, smooth=0):
    """
    keep(co, normal, weights) chooses body vertices; displace(co, normal, weights) -> (new co, shade 0..1).
    The body underneath is removed later so it cannot poke through.
    """
    bm = bmesh.new()
    bm.from_mesh(body.data)
    deform = bm.verts.layers.deform.active
    bm.verts.ensure_lookup_table()
    bm.normal_update()
    kept = {v.index for v in bm.verts if keep(v.co, v.normal, body_weights(bm, v, deform))}
    if hide_body:
        inner = {i for i in kept if all(e.other_vert(bm.verts[i]).index in kept for e in bm.verts[i].link_edges)}
        covered.update(inner)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in kept], context="VERTS")
    if cuts:
        bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=cuts, use_grid_fill=True)
    if smooth:
        boundary = [v for v in bm.verts if v.is_boundary]
        inner_verts = [v for v in bm.verts if not v.is_boundary]
        for _ in range(smooth):
            bmesh.ops.smooth_vert(bm, verts=inner_verts, factor=0.5, use_axis_x=True, use_axis_y=True,
                                  use_axis_z=True)
        bmesh.ops.smooth_vert(bm, verts=boundary, factor=0.3, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.normal_update()
    shade_layer = bm.loops.layers.color.new("Shade")
    shades = {}
    moved = {}
    for v in bm.verts:
        co, shade = displace(v.co.copy(), v.normal.copy(), body_weights(bm, v, deform))
        moved[v] = co
        shades[v] = shade
    for v, co in moved.items():
        v.co = co
    for f in bm.faces:
        for loop in f.loops:
            s = shades[loop.vert]
            loop[shade_layer] = (s, s, s, 1.0)
    bm.verts.index_update()
    vertex_weights = [body_weights(bm, v, deform) for v in bm.verts]
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    obj = body.copy()
    obj.data = mesh
    obj.name = name
    # Vertex group names live on the mesh in Blender 4: restore them in the body's order so the weights line up.
    obj.vertex_groups.clear()
    for i in range(len(GROUPS)):
        obj.vertex_groups.new(name=GROUPS[i])
    for index, ws in enumerate(vertex_weights):
        for bone, wt in ws.items():
            obj.vertex_groups[bone].add([index], wt, "REPLACE")
    art.link(obj)
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    for p in obj.data.polygons:
        p.use_smooth = True
    if solidify:
        sol = obj.modifiers.new("Solidify", "SOLIDIFY")
        sol.thickness = solidify
        sol.offset = -1
    if subdiv:
        sub = obj.modifiers.new("Subdivision", "SUBSURF")
        sub.levels = subdiv
        sub.render_levels = subdiv
    return obj


def wrap_bump(t, phi, pitch):
    """Bandage turns: a spiral of slightly domed strips with darker seams between them."""
    frac = (t / pitch + phi / (2 * math.pi)) % 1.0
    return math.sin(math.pi * frac) ** 0.6


# ---- plain sleeveless undershirt (tank top), loose at the belly
def shirt_keep(co, n, w):
    if not (0.9 < co.z < 1.43) or weight_sum(w, "upperarm") > 0.3:
        return False
    if co.y > 0.0 and co.z > 1.36 - 0.25 * max(0.0, 0.07 - abs(co.x)):  # scooped neckline
        return False
    return weight_sum(w, "spine", "pelvis", "clavicle", "neck") > 0.5


def shirt_displace(co, n, w):
    loose = 0.012 + 0.012 * smoothstep(1.2, 0.98, co.z) * max(0.0, n.y)
    ang = math.atan2(co.y, co.x)
    fold = math.sin(ang * 9 + co.z * 25) * smoothstep(1.08, 0.95, co.z)
    return co + n * (loose + 0.004 * fold), 0.9 + 0.1 * fold


extract("Shirt", shirt_keep, shirt_displace, toon("shirt", shade=True), cuts=1)


# ---- very baggy trousers, gathered into a cuff above the bandaged shins
BAG = [(0.27, 0.012), (0.31, 0.05), (0.4, 0.075), (0.52, 0.07), (0.7, 0.055), (0.88, 0.03), (1.0, 0.012)]


def trousers_keep(co, n, w):
    if not (0.265 < co.z < 1.0) or weight_sum(w, "foot", "ball") > 0.3:
        return False
    return weight_sum(w, "thigh", "calf", "pelvis", "spine_01") > 0.5


def trousers_displace(co, n, w):
    side = "l" if co.x < 0 else "r"
    leg = f"thigh_{side}" if co.z > BONES[f"calf_{side}"][0].z else f"calf_{side}"
    origin, axis, length = bone_axis(leg)
    t, phi, radial = around(co, origin, axis)
    if leg.startswith("thigh"):
        t = min(max(t, 0.0), length)
    bag = lerp_table(BAG, co.z)
    inward = radial.x * (1 if side == "r" else -1) < 0  # facing the other leg
    if inward:
        bag *= 0.35 + 0.65 * smoothstep(0.75, 0.45, co.z)
    if co.z > 0.86 and weight_sum(w, "spine", "pelvis") > 0.5:
        bag *= 0.5
    # Folds: diagonal pulls around the knee, stacked bunching above the cuff.
    knee = math.sin(co.z * 48 + phi * 1.6) * smoothstep(0.75, 0.55, co.z) * smoothstep(0.32, 0.45, co.z)
    bunch = abs(math.sin((co.z - 0.27) * 80)) * smoothstep(0.42, 0.3, co.z)
    hip = math.sin(phi * 5 + co.z * 30) * smoothstep(0.6, 0.85, co.z) * 0.5
    fold = 0.6 * knee + bunch + hip
    out = co + n * (bag + 0.009 * fold)
    return out, 0.8 + 0.2 * max(-1.0, min(1.0, fold))


extract("Trousers", trousers_keep, trousers_displace, toon("trousers", shade=True), cuts=1)


# ---- bandages: shins and feet, forearms and hands, a loose turn on the left upper arm
def leg_wrap_keep(co, n, w):
    if weight_sum(w, "calf") > 0.5:
        return co.z < 0.34
    return weight_sum(w, "foot", "ball") > 0.5 and co.y < 0.085


def leg_wrap_displace(co, n, w):
    side = "l" if co.x < 0 else "r"
    if dominant(w).startswith(("foot", "ball")):
        origin, axis, _ = bone_axis(f"foot_{side}")
        axis = Vector((0, 1, 0))
        pitch = 0.03
    else:
        origin, axis, _ = bone_axis(f"calf_{side}")
        pitch = 0.034
    t, phi, _ = around(co, origin, axis)
    bump = wrap_bump(t, phi, pitch)
    return co + n * (0.005 + 0.004 * bump), 0.68 + 0.32 * bump


extract("LegWraps", leg_wrap_keep, leg_wrap_displace, toon("bandage", shade=True), cuts=2, solidify=0.0)


def arm_wrap_keep(co, n, w):
    lower = weight_sum(w, "lowerarm")
    if lower > 0.5:
        origin, axis, length = bone_axis(dominant(w))
        return (co - origin).dot(axis) > length * 0.18
    if weight_sum(w, "hand") > 0.5:
        return True
    return weight_sum(w, "index_01", "middle_01", "ring_01", "pinky_01", "thumb_01", "thumb_02") > 0.5


def arm_wrap_displace(co, n, w):
    side = "l" if co.x < 0 else "r"
    origin, axis, _ = bone_axis(f"lowerarm_{side}")
    t, phi, _ = around(co, origin, axis)
    bump = wrap_bump(t, phi, 0.03)
    return co + n * (0.004 + 0.0035 * bump), 0.68 + 0.32 * bump


extract("ArmWraps", arm_wrap_keep, arm_wrap_displace, toon("bandage", shade=True), cuts=2, solidify=0.0)


def upper_wrap_keep(co, n, w):
    if weight_sum(w, "upperarm_l") < 0.6:
        return False
    origin, axis, length = bone_axis("upperarm_l")
    return 0.45 < (co - origin).dot(axis) / length < 0.8


def upper_wrap_displace(co, n, w):
    origin, axis, _ = bone_axis("upperarm_l")
    t, phi, _ = around(co, origin, axis)
    bump = wrap_bump(t, phi, 0.032)
    return co + n * (0.008 + 0.004 * bump), 0.7 + 0.3 * bump


extract("UpperArmWrap", upper_wrap_keep, upper_wrap_displace, toon("bandage_dark", shade=True), cuts=2, solidify=0.0,
        hide_body=False)


# ---- red guard sash wound round the waist
def sash_keep(co, n, w):
    return 0.935 < co.z < 1.03 and weight_sum(w, "spine", "pelvis") > 0.5


def sash_displace(co, n, w):
    ang = math.atan2(co.y, co.x)
    twist = math.sin(ang * 6 + co.z * 90)
    return co + n * (0.03 + 0.005 * twist), 0.85 + 0.15 * twist


extract("Sash", sash_keep, sash_displace, toon("scarf", shade=True), cuts=1, solidify=0.008, hide_body=False)


# Remove the body under the clothes so it cannot poke through, and put the head in the hood's shadow.
bm = bmesh.new()
bm.from_mesh(body.data)
bm.verts.ensure_lookup_table()
bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(v.index in covered for v in f.verts)], context="FACES_ONLY")
bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
bm.to_mesh(body.data)
body.data.materials.clear()
body.data.materials.append(toon("skin"))
body.data.materials.append(toon("void"))
head_group = body.vertex_groups["Head"].index
for p in body.data.polygons:
    ws = [next((g.weight for g in body.data.vertices[i].groups if g.group == head_group), 0.0) for i in p.vertices]
    p.material_index = 1 if sum(ws) / len(ws) > 0.5 else 0
    p.use_smooth = True


# ================================================================ rigid and hanging pieces, bound by hand
body_tree = KDTree(len(body.data.vertices))
for v in body.data.vertices:
    body_tree.insert(v.co, v.index)
body_tree.balance()


def nearest_weights(co, allowed):
    """Weights of the nearest body vertices, limited to the allowed bones."""
    total = {}
    for _, index, dist in body_tree.find_n(co, 6):
        for g in body.data.vertices[index].groups:
            name = GROUPS.get(g.group)
            if name and name.startswith(allowed):
                total[name] = total.get(name, 0.0) + g.weight / (dist + 0.01)
    s = sum(total.values())
    return {k: v / s for k, v in total.items()} if s else {allowed[0]: 1.0}


def rig(obj, weights):
    """Binds obj to the armature. weights(world co) -> {bone: weight}, or a bone name for a rigid piece."""
    bpy.context.view_layer.update()  # matrix_world is stale right after setting scale or rotation
    mw = obj.matrix_world.copy()
    for v in obj.data.vertices:
        ws = weights if isinstance(weights, dict) else (
            {weights: 1.0} if isinstance(weights, str) else weights(mw @ v.co))
        for bone, wt in ws.items():
            group = obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
            group.add([v.index], wt, "REPLACE")
    obj.parent = armature
    obj.matrix_world = mw
    mod = obj.modifiers.new("Armature", "ARMATURE")
    mod.object = armature
    with bpy.context.temp_override(object=obj):
        bpy.ops.object.modifier_move_to_index(modifier=mod.name, index=0)
    return obj


def facing_front(obj):
    """loft() builds facing -Y; turn it to face +Y like the base body."""
    obj.data.transform(Matrix.Rotation(math.pi, 4, "Z"))
    return obj


# ---- the mask: the guard's white ceremonial face plate, projected onto the face and smoothed, with a clean oval edge
from mathutils.bvhtree import BVHTree  # noqa: E402

body_bvh = BVHTree.FromPolygons([v.co for v in body.data.vertices], [p.vertices for p in body.data.polygons])
eye_z = EYES[0].z
mask_c = Vector((0, 0, eye_z - 0.022))
mask_top, mask_chin, mask_w = eye_z + 0.058, eye_z - 0.108, 0.07


def mask_outline(theta):
    up = math.cos(theta)
    height = (mask_top - mask_c.z) if up > 0 else (mask_c.z - mask_chin)
    jaw = 1.0 - 0.38 * max(0.0, -up) ** 2  # narrows toward the chin
    return Vector((mask_w * math.sin(theta) * jaw, 0, mask_c.z + height * up))


def project(x, z, out):
    hit, normal, _, _ = body_bvh.ray_cast(Vector((x, 0.6, z)), Vector((0, -1, 0)))
    if hit is None:
        return Vector((x, EYES[0].y, z))
    return hit + normal * out


RINGS, SEGS = 12, 40
bm = bmesh.new()
centre_v = bm.verts.new(project(0, mask_c.z, 0.006))
rings = []
for r in range(1, RINGS + 1):
    u = r / RINGS
    ring = []
    for k in range(SEGS):
        o = mask_outline(2 * math.pi * k / SEGS)
        ring.append(bm.verts.new(project(o.x * u, mask_c.z + (o.z - mask_c.z) * u, 0.006)))
    rings.append(ring)
for k in range(SEGS):
    bm.faces.new((centre_v, rings[0][k], rings[0][(k + 1) % SEGS]))
for a, b in zip(rings, rings[1:]):
    for k in range(SEGS):
        n = (k + 1) % SEGS
        bm.faces.new((a[k], b[k], b[n], a[n]))
# Replace the depth with a smooth surface fitted to the face: keeps its overall curve, loses the nose and lips.
def mask_terms(x, z):
    z = z - mask_c.z
    return [1, x * x, z, z * z, x * x * z, z ** 3, x ** 4, x * x * z * z]


coeffs = np.linalg.lstsq(np.array([mask_terms(v.co.x, v.co.z) for v in bm.verts]),
                         np.array([v.co.y for v in bm.verts]), rcond=None)[0]
fitted = [float(np.dot(coeffs, mask_terms(v.co.x, v.co.z))) for v in bm.verts]
clear = max(v.co.y - f for v, f in zip(bm.verts, fitted))  # push the plate out until it clears the nose
for v, f in zip(bm.verts, fitted):
    v.co = Vector((v.co.x, f + clear, v.co.z))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
mesh = bpy.data.meshes.new("Mask")
bm.to_mesh(mesh)
mask = bpy.data.objects.new("Mask", mesh)
bpy.context.scene.collection.objects.link(mask)
sol = mask.modifiers.new("Solidify", "SOLIDIFY")
sol.thickness = 0.008
sub = mask.modifiers.new("Subdivision", "SUBSURF")
sub.levels = sub.render_levels = 2
art.finish(mask, toon("mask"))
body_tree = KDTree(len(body.data.vertices))  # the body changed: rebuild the lookup used by nearest_weights
for v in body.data.vertices:
    body_tree.insert(v.co, v.index)
body_tree.balance()
mask_bvh = BVHTree.FromPolygons([v.co for v in mesh.vertices], [p.vertices for p in mesh.polygons])


def on_mask(x, z, out=0.0):
    hit, normal, _, _ = mask_bvh.ray_cast(Vector((x, 0.6, z)), Vector((0, -1, 0)))
    return (hit + normal * out) if hit else Vector((x, EYES[0].y + 0.03, z))


# Eye holes with echo light, a crack running down from the left eye, the guard crest scratched off.
mask_parts = [mask]
for eye, s in zip(EYES, (1, -1)):
    front = on_mask(eye.x * 1.05, eye.z + 0.002, 0.0)
    mask_parts.append(prim("sphere", "EyeHole", front, (0.024, 0.01, 0.013), rot=(0, -16 * s, 0), mat=toon("void"),
                           subdiv=1))
    mask_parts.append(prim("sphere", "EyeGlow", front + Vector((0, 0.009, -0.001)), (0.007, 0.002, 0.006),
                           mat=glow("echo", 3.0)))
ex, ez = EYES[1].x, EYES[1].z
crack = [on_mask(ex + dx, ez + dz, 0.0025) for dx, dz in ((0.004, 0.05), (0.012, 0.03), (0.002, 0.016),
                                                          (0.014, -0.022), (0.006, -0.045), (0.016, -0.07))]
for a, b in zip(crack, crack[1:]):
    if abs(a.z - ez) > 0.012 and abs(b.z - ez) > 0.012:  # not across the eye hole
        mask_parts.append(segment("MaskCrack", a, b, 0.0018, toon("void"), 6))
brow = on_mask(0, eye_z + 0.036, 0.002)
mask_parts.append(prim("cylinder", "MaskCrest", brow, (0.012, 0.012, 0.0012), rot=(-80, 0, 0), mat=toon("crest"),
                       vertices=6))
for a, b in (((-0.015, 0.009), (0.015, -0.009)), ((-0.013, -0.01), (0.014, 0.008))):
    mask_parts.append(segment("CrestScratch", on_mask(a[0], brow.z + a[1], 0.0025), on_mask(b[0], brow.z + b[1], 0.0025),
                              0.0016, toon("void"), 6))
for part in mask_parts:
    rig(part, "Head")

# ---- hood: deep and soft, slumping back like heavy cloth, never pointed (D27)
head_pts = [v.co for v in body.data.vertices if any(GROUPS.get(g.group) == "Head" and g.weight > 0.6 for g in v.groups)]
hmin = Vector([min(p[i] for p in head_pts) for i in range(3)])
hmax = Vector([max(p[i] for p in head_pts) for i in range(3)])
hc = (hmin + hmax) / 2
hr = (hmax - hmin) / 2
face_c = Vector((0, EYES[0].y, EYES[0].z - 0.025))
bm = bmesh.new()
bmesh.ops.create_uvsphere(bm, u_segments=40, v_segments=24, radius=1.0)
for v in bm.verts:
    x, y, z = v.co  # unit sphere; +y is the front
    if z > 0:
        z *= 0.8  # a softer, lower crown instead of a dome
    back = max(0.0, -y)
    low = max(0.0, -z)
    # The lower half flares into a cowl that settles on the shoulders, more at the back.
    flare = 1.0 + 0.55 * low * low * (0.5 + back)
    ang = math.atan2(x, y)
    fold = 0.035 * math.sin(ang * 6 + z * 4) * (0.3 + low)
    v.co = Vector((x * (hr.x + 0.022) * (flare + fold),
                   y * (hr.y + 0.026) * (flare + fold) + hc.y - 0.012 - back * 0.03,
                   z * (hr.z + 0.02) + hc.z + 0.01 - low * low * back * 0.06))
    if y > 0.55 and z > 0.15:  # the brim folds forward and down over the brow
        k = min(1.0, (y - 0.55) / 0.4) * min(1.0, (z - 0.15) / 0.5)
        v.co = v.co + Vector((0, 0.022 * k, -0.012 * k))


def in_opening(p):
    """An upright oval framing the mask, a little pointed at the top like a drawn hood."""
    dx = p.x / (0.090 if OPENING else 0.072)
    dz = (p.z - face_c.z) / ((0.108 if OPENING else 0.078) if p.z > face_c.z else 0.115)
    return p.y > hc.y + 0.02 and dx * dx + dz * dz < 1.0


face_open = [f for f in bm.faces if in_opening(f.calc_center_median())]
low = [f for f in bm.faces if f.calc_center_median().z < BONES["neck_01"][0].z - 0.03]
bmesh.ops.delete(bm, geom=list(set(face_open + low)), context="FACES")
rim = [v for v in bm.verts if v.is_boundary and v.co.z > BONES["neck_01"][0].z]
for _ in range(8):  # relax the stair-stepped edge of the face opening into a smooth curve
    bmesh.ops.smooth_vert(bm, verts=rim, factor=0.6, use_axis_x=True, use_axis_y=False, use_axis_z=True)
mesh = bpy.data.meshes.new("Hood")
bm.to_mesh(mesh)
hood = bpy.data.objects.new("Hood", mesh)
bpy.context.scene.collection.objects.link(hood)
hood.modifiers.new("Solidify", "SOLIDIFY").thickness = 0.014
sub = hood.modifiers.new("Subdivision", "SUBSURF")
sub.levels = sub.render_levels = 1
art.finish(hood, toon("cloak"))
neck_top = BONES["Head"][0].z
rig(hood, lambda co: {"Head": smoothstep(neck_top - 0.06, neck_top + 0.02, co.z),
                      "neck_01": 1.0 - smoothstep(neck_top - 0.06, neck_top + 0.02, co.z) + 1e-4})

# ---- cloth wound round the neck under the hood
neck = BONES["neck_01"][0]
for i, (dz, r, minor) in enumerate(((0.035, 0.075, 0.034), (-0.005, 0.088, 0.03))):
    wrap = prim("torus", f"NeckWrap{i}", (neck.x, neck.y + 0.005, neck.z + dz), (1, 0.95, 1.4), rot=(-8 + 14 * i, 0, 0),
                mat=toon("cloak"), subdiv=1, major_radius=r, minor_radius=minor, major_segments=24, minor_segments=8)
    rig(wrap, lambda co: nearest_weights(co, ("neck_01", "spine_03", "Head")))

# ---- capelet over the shoulders and the long ragged back cloak
sh = BONES["clavicle_l"][1].z
capelet = facing_front(loft("Capelet", [(sh + 0.09, 0.1, 0.095, 0.02), (sh + 0.045, 0.18, 0.13, 0.02),
                                        (sh - 0.02, 0.245, 0.16, 0.015), (sh - 0.1, 0.27, 0.185, 0.015)],
                            toon("cloak"), folds=9, fold_amp=0.07, ragged=0.045))
rig(capelet, lambda co: {k: (v * 0.6 if k.startswith("upperarm") else v)
                         for k, v in nearest_weights(co, ("spine_03", "clavicle", "upperarm", "neck_01")).items()})
cloak = facing_front(loft("BackCloak", [(sh - 0.02, 0.23, 0.17, 0.035), (1.1, 0.25, 0.2, 0.045),
                                         (0.85, 0.28, 0.23, 0.06), (0.55, 0.3, 0.25, 0.08)],
                          toon("cloak"), segs=26, gap=200, folds=7, fold_amp=0.1, ragged=0.09))


def cloak_weights(co):
    upper = smoothstep(1.05, 1.25, co.z)
    mid = smoothstep(0.9, 1.05, co.z) * (1 - upper)
    return {"spine_03": upper + 1e-4, "spine_01": mid, "pelvis": 1.0 - upper - mid}


rig(cloak, cloak_weights)

# ---- sash knot and tails at the left hip
knot = prim("sphere", "SashKnot", (-0.1, 0.12, 0.975), (0.04, 0.028, 0.038), mat=toon("scarf"), subdiv=1)
tails = [strip("SashTail1", [(-0.1, 0.13, 0.965), (-0.125, 0.14, 0.85), (-0.13, 0.13, 0.7)], [0.06, 0.055, 0.045],
               0.01, toon("scarf")),
         strip("SashTail2", [(-0.085, 0.135, 0.965), (-0.07, 0.15, 0.87), (-0.05, 0.15, 0.78)], [0.05, 0.045, 0.035],
               0.01, toon("scarf"))]
for part in [knot] + tails:
    rig(part, "pelvis")

# ---- sandal soles under the wrapped feet, bandage tails
for side in ("l", "r"):
    foot, _ = BONES[f"foot_{side}"]
    ball, ball_tip = BONES[f"ball_{side}"]
    sole = prim("cube", f"Sole_{side}", ((foot.x + ball_tip.x) / 2, (foot.y - 0.06 + ball_tip.y) / 2, 0.006),
                (0.048, (ball_tip.y - foot.y + 0.09) / 2, 0.007), mat=toon("leather_dark"), subdiv=1)
    rig(sole, lambda co, s=side: {f"foot_{s}": smoothstep(ball.y + 0.02, ball.y - 0.02, co.y) + 1e-4,
                                  f"ball_{s}": 1 - smoothstep(ball.y + 0.02, ball.y - 0.02, co.y)})
hand_l = BONES["hand_l"][0]
tail = strip("BandageTail", [hand_l + Vector((0.03, 0.0, -0.01)), hand_l + Vector((0.035, -0.04, -0.06)),
                             hand_l + Vector((0.03, -0.06, -0.12))], [0.028, 0.024, 0.018], 0.005, toon("bandage"),
             normal=(1, 0, 0))
rig(tail, "lowerarm_l")
calf_r = BONES["calf_r"][1]
tail2 = strip("BandageTail2", [calf_r + Vector((0.03, -0.03, 0.1)), calf_r + Vector((0.07, -0.08, 0.07)),
                               calf_r + Vector((0.1, -0.12, 0.04))], [0.026, 0.022, 0.016], 0.005, toon("bandage"),
              normal=(0, 0, 1))
rig(tail2, "calf_r")

# ---- echo fragments shed from the cloak hem
for i in range(6):
    frag = prim("cube", f"Fragment{i}", (rng.uniform(-0.25, 0.25), rng.uniform(-0.4, -0.15), rng.uniform(0.15, 0.6)),
                (0.011, 0.011, 0.011), rot=(rng.uniform(0, 90), rng.uniform(0, 90), 0), mat=glow("echo", 2.0))
    rig(frag, "pelvis")

# ================================================================ the broken greatsword in the right hand
sword_col = bpy.data.collections.new("Greatsword")
scene.collection.children.link(sword_col)
art.set_target(sword_col)
parts = art.greatsword()
sword = bpy.data.objects.new("Greatsword", None)
sword_col.objects.link(sword)
for p in parts:
    p.parent = sword
# Held in a fist: the grip runs through the curled fingers (pinky to index, +Y in the rest pose), the blade leaves on
# the thumb side and its cutting edge faces along the forearm.
knuckles = [BONES[f"{f}_01_r"][0] for f in ("index", "middle", "ring", "pinky")]
grip = sum(knuckles, Vector()) / 4 + Vector((-0.035, 0.0, -0.035))
rot = Matrix.Identity(3)  # sword X (edge) -> +X, sword Y -> -Z, sword Z (blade) -> +Y
rot.col[0] = Vector((1, 0, 0))
rot.col[1] = Vector((0, 0, -1))
rot.col[2] = Vector((0, 1, 0))
sword_world = Matrix.Translation(grip - rot @ Vector((0, 0, -0.13))) @ rot.to_4x4()
sword.parent = armature
sword.parent_type = "BONE"
sword.parent_bone = "hand_r"
bpy.context.view_layer.update()
sword.matrix_world = sword_world
art.set_target(guard_col)

# ================================================================ animations from the Universal Animation Library
before = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=ANIMATIONS)
for o in set(bpy.data.objects) - before:
    bpy.data.objects.remove(o)
actions = {a.name.split("|")[-1]: a for a in bpy.data.actions}
for act in actions.values():  # keep bone motion only: the library also keys a half turn on the armature object
    for fc in [fc for fc in act.fcurves if not fc.data_path.startswith("pose.")]:
        act.fcurves.remove(fc)
print("[Echo] animations:", len(actions))


def finger_bone(path):
    return any(f'"{b}"' in path for b in RIGHT_FINGERS)


grip_source = actions["Sword_Idle"]


def holding(name):
    """A copy of the action with the right hand's fingers locked round the grip, as in Sword_Idle."""
    src = actions[name]
    if src is grip_source:
        return src
    act = src.copy()
    act.name = f"{name}_Grip"
    for fc in [fc for fc in act.fcurves if finger_bone(fc.data_path)]:
        act.fcurves.remove(fc)
    for fc in grip_source.fcurves:
        if finger_bone(fc.data_path):
            new = act.fcurves.new(fc.data_path, index=fc.array_index)
            new.keyframe_points.insert(1, fc.evaluate(1))
    return act


if OPENING:
    cast.upgrade(globals())
    for item in guard_col.objects:
        if item.type == "MESH":
            item.hide_viewport = True
    if "--fit" in ARGS:
        import sword_swings
        sword_swings.SWINGS = {"Guard_Idle": dict(keys=[(0, {}, "linear")])}
armature.animation_data_create()
swings = build_swings(armature, actions["Sword_Idle"])
print("[Echo] swings:", ", ".join(swings))


def pose(action, frame):
    armature.animation_data.action = action
    scene.frame_set(frame)


# ================================================================ renders
art.setup_render(560, 800)
sun = bpy.data.objects.new("Key", bpy.data.lights.new("Key", "SUN"))
sun.data.energy = 3.0
scene.collection.objects.link(sun)
target = bpy.data.objects.new("CameraTarget", None)
scene.collection.objects.link(target)
cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
cam.data.type = "ORTHO"
scene.collection.objects.link(cam)
cam.constraints.new("TRACK_TO").target = target
scene.camera = cam


def shoot(path, yaw, focus, scale, size=(560, 800), lift=0.25):
    a = math.radians(yaw)
    scene.render.resolution_x, scene.render.resolution_y = size
    cam.data.ortho_scale = scale
    target.location = focus
    cam.location = (focus.x + 6 * math.sin(a), focus.y + 6 * math.cos(a), focus.z + lift)
    # Light from camera-left whatever the view.
    sun.rotation_euler = (math.radians(50), 0, math.radians(-35) - a - math.pi)
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return path


def stitch(files, path, labels=None):
    images = [bpy.data.images.load(f) for f in files]
    w, h = images[0].size
    sheet = np.ones((h, w * len(images), 4), dtype=np.float32)
    bg = np.array([0.86, 0.86, 0.84], dtype=np.float32)
    for i, img in enumerate(images):
        px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
        alpha = px[..., 3:4]
        sheet[:, i * w:(i + 1) * w, :3] = px[..., :3] * alpha + bg * (1 - alpha)
    out = bpy.data.images.new("sheet", w * len(images), h, alpha=False)
    out.pixels = sheet.ravel()
    out.filepath_raw = path
    out.file_format = "PNG"
    out.save()
    for f in files:
        os.remove(f)
    return path


centre = Vector((0, 0, 0.86))
idle = actions["Sword_Idle"]


def render_previews():
    pose(idle, 20)
    turn = [shoot(os.path.join(OUT, f"_turn{yaw}.png"), yaw, centre, 2.1) for yaw in (0, 40, 90, 180)]
    stitch(turn, os.path.join(OUT, "guard_turnaround.png"))
    shoot(os.path.join(OUT, "guard_closeup.png"), 25, Vector((0, 0, 1.36)), 0.62, size=(700, 700), lift=0.05)

    POSES = [("Sword_Idle", 20), ("Jog_Fwd_Loop", 8), ("Sword_Attack", 14), ("Sword_Attack", 24), ("Roll", 18),
             ("Jump_Loop", 30)]
    sheet = []
    for i, (name, frame) in enumerate(POSES):
        pose(holding(name), frame)
        sheet.append(shoot(os.path.join(OUT, f"_pose{i}.png"), 40, centre, 2.3, size=(480, 760)))
    stitch(sheet, os.path.join(OUT, "guard_poses.png"))


if RENDER:
    render_previews()
if OPENING:
    for item in guard_col.objects:
        item.hide_viewport = False
    cast.preview(globals())
    if "--fit" in ARGS:
        pose(idle, 1)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "Fitting.blend"))
        sys.exit(0)
pose(idle, 1)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "echo_guard.blend"))
print("[Echo] Rendered turnaround, close-up and poses to", OUT)


# ================================================================ export for Unity
def apply_modifiers(obj, keep=("ARMATURE",)):
    for mod in list(obj.modifiers):
        if mod.type in keep:
            continue
        with bpy.context.temp_override(object=obj, active_object=obj, selected_objects=[obj]):
            bpy.ops.object.modifier_apply(modifier=mod.name)


def ensure_shade(obj):
    """Every slot reads the Shade colour attribute; meshes without painted shading get plain white."""
    if "Shade" not in obj.data.color_attributes:
        attr = obj.data.color_attributes.new("Shade", "FLOAT_COLOR", "CORNER")
        for item in attr.data:
            item.color = (1.0, 1.0, 1.0, 1.0)


def join(objects, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    joined = bpy.context.view_layer.objects.active
    joined.name = name
    joined.data.name = name
    return joined


armature.animation_data.action = None
for bone in armature.pose.bones:
    bone.location = (0, 0, 0)
    bone.rotation_quaternion = (1, 0, 0, 0)
    bone.rotation_euler = (0, 0, 0)
    bone.scale = (1, 1, 1)
bpy.context.view_layer.update()

skinned = [o for o in guard_col.objects if o.type == "MESH"]
for o in skinned:
    ensure_shade(o)
    apply_modifiers(o)
guard = join([body] + [o for o in skinned if o is not body], "EchoGuard")

sword_parts = [o for o in sword.children if o.type == "MESH"]
for o in sword_parts:
    ensure_shade(o)
    apply_modifiers(o, keep=())
blade = join(sword_parts, "Greatsword")
world = blade.matrix_world.copy()
blade.parent = armature
blade.parent_type = "BONE"
blade.parent_bone = "hand_r"
bpy.context.view_layer.update()
blade.matrix_world = world
bpy.data.objects.remove(sword)

os.makedirs(EXPORT_DIR, exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
for o in (armature, guard, blade):
    o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(EXPORT_DIR, "EchoGuard.fbx"), use_selection=True,
                         object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_ALL",
                         add_leaf_bones=False, bake_anim=False, mesh_smooth_type="FACE", colors_type="LINEAR",
                         use_armature_deform_only=False, primary_bone_axis="Y", secondary_bone_axis="X")
used = {slot.material.name for o in (guard, blade) for slot in o.material_slots if slot.material}
with open(os.path.join(EXPORT_DIR, "EchoGuard.materials.json"), "w", encoding="utf-8", newline="\n") as f:
    json.dump({k: v for k, v in sorted(art.MATERIAL_INFO.items()) if k in used}, f, indent=2)
    f.write("\n")
print(f"[Echo] Exported {len(guard.data.polygons)} + {len(blade.data.polygons)} faces to", EXPORT_DIR)

# Every clip the game plays, as an armature-only file Unity imports as a Generic rig, so it plays the bones exactly as
# baked here (Humanoid retargeting clamps the wrist and turned the sword round): our sword swings (sword_swings.py) and
# the library clips used for moving, with the right hand gripping the sword.
GAME_CLIPS = ["Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop", "Jump_Loop", "Roll", "Hit_Chest", "Death01"]
bpy.ops.object.select_all(action="DESELECT")
armature.select_set(True)
bpy.context.view_layer.objects.active = armature
gripped = {name: holding(name) for name in GAME_CLIPS}
keep = set(swings) | {act.name for act in gripped.values()}
for act in list(bpy.data.actions):
    if act.name not in keep:
        bpy.data.actions.remove(act)
for name, act in gripped.items():
    act.name = name
bpy.ops.export_scene.fbx(filepath=os.path.join(EXPORT_DIR, "EchoGuard_Animations.fbx"), use_selection=True,
                         object_types={"ARMATURE"}, apply_scale_options="FBX_SCALE_ALL", add_leaf_bones=False,
                         bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                         bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
                         use_armature_deform_only=False, primary_bone_axis="Y", secondary_bone_axis="X")
print("[Echo] Exported clips:", ", ".join(list(swings) + GAME_CLIPS))
