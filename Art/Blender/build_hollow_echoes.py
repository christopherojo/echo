"""
Builds the hollow-echo enemies (docs/design/enemies/): the Lunger and the Bulwark. Both are echoes of people, so both
start from the reshaped Quaternius base body (D28) with its rig: the Lunger gaunt and hunched with a long blade, the
Bulwark broad and armoured with a two-handed maul (Unity scales it up 1.65x). Every attack clip is keyed from readable
poses with the sword rig (sword_swings.py) and baked; death comes from the Universal Animation Library.

Run headless from the repo root, once per enemy:
    blender -b --factory-startup -P Art/Blender/build_hollow_echoes.py -- Art/Blender/out lunger [--no-render]
    blender -b --factory-startup -P Art/Blender/build_hollow_echoes.py -- Art/Blender/out bulwark [--no-render]

Blender axes: Z up, the character faces +Y, so its right hand is on +X.
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector
from mathutils.geometry import intersect_point_line

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import echo_art as art  # noqa: E402
import enemy_common as ec  # noqa: E402
import sword_swings as sw  # noqa: E402
from echo_art import glow, loft, prim, rng, segment, slab, strip, toon  # noqa: E402
from reshape_base_body import ROOT, build_body  # noqa: E402
from sword_swings import V  # noqa: E402

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = os.path.abspath(next((a for a in ARGS if not a.startswith("--") and a not in ("lunger", "bulwark")),
                           os.path.join(ROOT, "Art/Blender/out")))
WHICH = next((a for a in ARGS if a in ("lunger", "bulwark")), "lunger")
RENDER = "--no-render" not in ARGS
ANIMATIONS = os.path.join(ROOT, "Art/ThirdParty/Quaternius/UAL1_Standard.fbx")
os.makedirs(OUT, exist_ok=True)

ARM_CHAIN = ("upperarm", "lowerarm", "hand", "index", "middle", "ring", "pinky", "thumb")


# ================================================================ body
def reshape(armature, body, keep, shoulder_out=0.0, head_scale=1.0):
    """
    Pushes the flesh toward (keep < 1) or away from (keep > 1) each bone, moves the arms out from the spine and
    scales the head, keeping the rig. keep: [(bone prefix, factor)].
    """
    bones = {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in armature.data.bones}
    groups = {g.index: g.name for g in body.vertex_groups}
    head_pivot = bones["Head"][0]

    def factor(name):
        for prefix, k in keep:
            if name.startswith(prefix):
                return k
        return 1.0

    def shift(name):
        if not (name.startswith(ARM_CHAIN) or name.startswith("clavicle")):
            return Vector()
        k = 1.0 if name.startswith(ARM_CHAIN) else 0.5
        side = 1.0 if bones[name][0].x > 0 else -1.0
        return Vector((side * shoulder_out, 0, shoulder_out * 0.15)) * k

    for v in body.data.vertices:
        p = v.co.copy()
        total, k, head_w = 0.0, 0.0, 0.0
        target, move = Vector(), Vector()
        for g in v.groups:
            name = groups.get(g.group)
            if name not in bones or g.weight <= 0.0:
                continue
            h, t = bones[name]
            closest, f = intersect_point_line(p, h, t)
            closest = h if f < 0.0 else t if f > 1.0 else closest
            target += closest * g.weight
            k += factor(name) * g.weight
            move += shift(name) * g.weight
            head_w += g.weight if name == "Head" else 0.0
            total += g.weight
        if total <= 0.0:
            continue
        target, k, move, head_w = target / total, k / total, move / total, head_w / total
        p = target + (p - target) * k
        p = p.lerp(head_pivot + (p - head_pivot) * head_scale, head_w)
        v.co = p + move

    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.mode_set(mode="EDIT")
    for b in armature.data.edit_bones:
        s = shift(b.name)
        b.head += s
        b.tail += s
    bpy.ops.object.mode_set(mode="OBJECT")


armature, body = build_body()
scene = bpy.context.scene
for o in (armature, body):
    art.link(o)
if WHICH == "lunger":
    # Gaunt: thinner limbs and chest than the player's lean build.
    reshape(armature, body, [("upperarm", 0.82), ("lowerarm", 0.8), ("thigh", 0.85), ("calf", 0.82),
                             ("spine", 0.9), ("neck", 0.85)])
else:
    # Broad: heavy chest, arms and legs, shoulders set wide, a small head under the helm.
    reshape(armature, body, [("upperarm", 1.45), ("lowerarm", 1.4), ("hand", 1.15), ("thigh", 1.3), ("calf", 1.25),
                             ("spine_03", 1.35), ("spine_02", 1.3), ("spine_01", 1.25), ("pelvis", 1.15),
                             ("neck", 1.5), ("clavicle", 1.3)], shoulder_out=0.06, head_scale=0.8)
bpy.context.view_layer.update()
body.data.materials.clear()
body.data.materials.append(toon("husk"))

BONES = {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in armature.data.bones}
GROUPS = {g.index: g.name for g in body.vertex_groups}
binder = ec.Binder(armature, body)


def verts_of(bone, min_weight=0.5):
    index = body.vertex_groups[bone].index
    return [v.co for v in body.data.vertices for g in v.groups if g.group == index and g.weight >= min_weight]


head_pts = verts_of("Head")
HEAD_MIN = Vector((min(p.x for p in head_pts), min(p.y for p in head_pts), min(p.z for p in head_pts)))
HEAD_MAX = Vector((max(p.x for p in head_pts), max(p.y for p in head_pts), max(p.z for p in head_pts)))
HEAD_C = (HEAD_MIN + HEAD_MAX) / 2
HEAD_R = (HEAD_MAX - HEAD_MIN) / 2


TORSO = {i for i, n in GROUPS.items() if n.startswith(("spine", "pelvis", "neck", "clavicle"))}


def section(z, band=0.025, x_limit=0.3):
    """Half width, half depth and centre (y) of the torso (no arms) at height z."""
    pts = [v.co for v in body.data.vertices if abs(v.co.z - z) < band and abs(v.co.x) < x_limit
           and sum(g.weight for g in v.groups if g.group in TORSO) > 0.5]
    xs, ys = [abs(p.x) for p in pts], [p.y for p in pts]
    return max(xs), (max(ys) - min(ys)) / 2, (max(ys) + min(ys)) / 2


def fragments(count, anchors, size=0.02, spread=0.06):
    """Network-glow flakes peeling off the edges, each riding a bone."""
    for i in range(count):
        bone, offset = anchors[i % len(anchors)]
        base = BONES[bone][0].lerp(BONES[bone][1], rng.uniform(0.2, 0.8)) + Vector(offset)
        p = base + Vector((rng.uniform(-spread, spread), rng.uniform(-spread, spread), rng.uniform(-spread, spread)))
        s = size * rng.uniform(0.7, 1.3)
        frag = prim("cube", f"Fragment{i}", p, (s, s, s), rot=(rng.uniform(0, 90), rng.uniform(0, 90), 0),
                    mat=glow("network", 2.2))
        binder.bind(frag, bone)


def mask(center, half, crack_side=1):
    """The blank, cracked face plate every hollow echo wears."""
    plate = prim("sphere", "Mask", center, half, mat=toon("husk_mask"), subdiv=1)
    binder.bind(plate, "Head")
    front = center.y + half[1] * 0.92
    for side in (-1, 1):
        slit = prim("cube", "EyeSlit", (center.x + side * half[0] * 0.42, front, center.z + half[2] * 0.12),
                    (half[0] * 0.22, 0.006, half[2] * 0.06), rot=(0, side * -8, 0), mat=toon("husk_dark"))
        binder.bind(slit, "Head")
    x, z = center.x + crack_side * half[0] * 0.2, center.z + half[2] * 0.9
    for k in range(4):
        nx, nz = x + crack_side * rng.uniform(-0.01, 0.025), z - half[2] * rng.uniform(0.35, 0.5)
        crack = segment("Crack", (x, front + 0.002, z), (nx, front + 0.002, nz), 0.004 - k * 0.0006,
                        glow("network", 3.0), 6)
        binder.bind(crack, "Head")
        x, z = nx, nz


# ================================================================ weapons, held like the player's sword
WEAPON = bpy.data.objects.new("WeaponHolder", None)
scene.collection.objects.link(WEAPON)


def hold(parts):
    """Parents weapon parts (built with the grip at z = -0.13 and the edge along +X) to the right hand."""
    knuckles = [BONES[f"{f}_01_r"][0] for f in ("index", "middle", "ring", "pinky")]
    grip = sum(knuckles, Vector()) / 4 + Vector((-0.035, 0.0, -0.035))
    rot = Matrix.Identity(3)
    rot.col[0], rot.col[1], rot.col[2] = Vector((1, 0, 0)), Vector((0, 0, -1)), Vector((0, 1, 0))
    for p in parts:
        p.parent = WEAPON
    WEAPON.parent = armature
    WEAPON.parent_type = "BONE"
    WEAPON.parent_bone = "hand_r"
    bpy.context.view_layer.update()
    WEAPON.matrix_world = Matrix.Translation(grip - rot @ Vector((0, 0, -0.13))) @ rot.to_4x4()
    return parts


def long_blade():
    """A militia blade worn thin: long, straight-backed, notched, with a danger-red cutting edge."""
    taper = lambda x: 0.35 + 0.65 * min(1.0, max(0.0, (0.03 - x) / 0.07))
    outline = [(-0.03, 0.0), (0.04, 0.0), (0.046, 0.25), (0.052, 0.5), (0.05, 0.64), (0.032, 0.74), (0.0, 0.8),
               (-0.022, 0.72), (-0.028, 0.56), (-0.045, 0.52), (-0.03, 0.48), (-0.03, 0.3), (-0.042, 0.27),
               (-0.03, 0.24)]
    parts = [slab("Blade", outline, 0.022, toon("husk_metal"), taper=taper)]
    edge = [(0.042, 0.03), (0.047, 0.25), (0.053, 0.5), (0.051, 0.64), (0.033, 0.74), (0.002, 0.795)]
    for (x0, z0), (x1, z1) in zip(edge, edge[1:]):
        parts.append(segment("Edge", (x0, 0, z0), (x1, 0, z1), 0.009, toon("danger"), 6))
    parts.append(prim("cube", "Guard", (0.005, 0, -0.01), (0.07, 0.022, 0.014), mat=toon("husk_dark"), subdiv=1))
    parts.append(segment("Grip", (0, 0, -0.02), (0, 0, -0.22), 0.019, toon("husk_dark"), 10))
    for k in range(4):
        z = -0.04 - k * 0.045
        parts.append(segment("Wrap", (0, 0, z), (0, 0, z - 0.018), 0.022, toon("husk_cloth"), 10))
    parts.append(prim("sphere", "Pommel", (0, 0, -0.235), (0.026, 0.026, 0.022), mat=toon("husk_metal")))
    for i in range(3):
        parts.append(prim("cube", "Shard", (-0.05 - 0.02 * i, 0, 0.5 + 0.05 * i), (0.006, 0.003, 0.009),
                          rot=(0, rng.uniform(0, 90), 0), mat=glow("network", 2.0, 0.6)))
    return parts


def maul():
    """A siege captain's two-handed maul: a long haft, a heavy head whose striking face (+X) is danger red."""
    parts = [segment("Haft", (0, 0, -0.52), (0, 0, 0.62), 0.026, toon("husk_dark"), 12)]
    for z in (-0.5, -0.2, 0.25):
        parts.append(segment("Band", (0, 0, z), (0, 0, z + 0.03), 0.03, toon("brass"), 12))
    for k in range(5):
        z = -0.1 - k * 0.07
        parts.append(segment("Wrap", (0, 0, z), (0, 0, z - 0.03), 0.029, toon("husk_cloth"), 12))
    parts.append(prim("cube", "Head", (0.0, 0, 0.68), (0.19, 0.11, 0.11), mat=toon("plate"), subdiv=1))
    parts.append(prim("cube", "Face", (0.19, 0, 0.68), (0.018, 0.1, 0.1), mat=toon("danger"), subdiv=1))
    parts.append(prim("cone", "Spike", (-0.26, 0, 0.68), (0.06, 0.06, 0.1), rot=(0, -90, 0), mat=toon("husk_metal"),
                      vertices=8))
    for x in (-0.12, 0.12):
        parts.append(prim("cube", "Collar", (x, 0, 0.68), (0.02, 0.12, 0.12), mat=toon("brass")))
    for side in (-1, 1):
        y = side * 0.113
        pts = [(-0.08, 0.74), (-0.03, 0.7), (0.0, 0.66), (0.05, 0.64), (0.09, 0.6)]
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
            parts.append(segment("Seam", (x0, y, z0), (x1, y, z1), 0.006, glow("network", 3.0), 6))
    parts.append(prim("sphere", "Pommel", (0, 0, -0.55), (0.04, 0.04, 0.035), mat=toon("brass")))
    return parts


# ================================================================ the Lunger's gear
def dress_lunger():
    hx, hy, hz = HEAD_R
    c = HEAD_C
    neck = BONES["neck_01"][0]
    shoulder_z = BONES["upperarm_r"][0].z
    # Ragged hood over the head and shoulders, open at the face.
    rings = [(HEAD_MAX.z + 0.03, 0.02, 0.02, -c.y + 0.02), (HEAD_MAX.z - 0.01, hx * 0.9, hy * 0.95, -c.y + 0.01),
             (c.z + hz * 0.3, hx * 1.2, hy * 1.25, -c.y + 0.01), (c.z - hz * 0.4, hx * 1.2, hy * 1.2, -c.y + 0.02),
             (neck.z, hx * 1.3, hy * 1.2, -c.y + 0.03), (shoulder_z + 0.02, 0.23, 0.15, -c.y + 0.04),
             (shoulder_z - 0.1, 0.26, 0.17, -c.y + 0.04)]
    hood = facing_front_loft("Hood", rings, toon("husk_cloth"), gap=120, ragged=0.04, folds=6, fold_amp=0.06)
    binder.bind(hood, lambda co: {"Head": ec.smoothstep(neck.z - 0.02, c.z - 0.02, co.z) + 1e-4}
                | binder.nearest(co, ("spine_03", "clavicle", "neck")) if co.z < c.z - 0.02 else {"Head": 1.0})
    mask(Vector((c.x, c.y + hy * 0.72, c.z - hz * 0.05)), (hx * 0.78, hy * 0.38, hz * 0.72))
    # Tattered tabard front and back, hanging from the belt.
    pelvis = BONES["pelvis"][0]
    knee_z = BONES["calf_r"][0].z
    for name, y, normal in (("TabardFront", 0.12, (1, 0, 0)), ("TabardBack", -0.11, (1, 0, 0))):
        pts = [(0.0, pelvis.y + y, pelvis.z + 0.05), (0.0, pelvis.y + y * 1.15, pelvis.z - 0.15),
               (0.01, pelvis.y + y * 1.2, knee_z + 0.08), (-0.01, pelvis.y + y * 1.1, knee_z - 0.06)]
        cloth = strip(name, pts, [0.2, 0.2, 0.17, 0.12], 0.008, toon("husk_cloth"), normal=normal)
        binder.bind(cloth, lambda co: {"pelvis": 1 - ec.smoothstep(pelvis.z - 0.05, knee_z, co.z) * 0.6 + 1e-4,
                                       "thigh_l": ec.smoothstep(pelvis.z - 0.05, knee_z, co.z) * 0.3,
                                       "thigh_r": ec.smoothstep(pelvis.z - 0.05, knee_z, co.z) * 0.3})
    belt = prim("torus", "Belt", (pelvis.x, pelvis.y + 0.005, pelvis.z + 0.06), (1.0, 0.85, 1.6),
                mat=toon("husk_dark"), major_radius=section(pelvis.z + 0.06, x_limit=0.25)[0] + 0.01,
                minor_radius=0.014)
    binder.bind(belt, "pelvis")
    # Wrapped forearms and shins.
    for side in ("l", "r"):
        a, b = BONES[f"lowerarm_{side}"][0], BONES[f"hand_{side}"][0]
        wrap = segment(f"ArmWrap_{side}", a.lerp(b, 0.35), b.lerp(a, 0.05), 0.036, toon("husk_dark"), 10)
        binder.bind(wrap, f"lowerarm_{side}")
        a, b = BONES[f"calf_{side}"][0], BONES[f"foot_{side}"][0]
        wrap = segment(f"ShinWrap_{side}", a.lerp(b, 0.45), b.lerp(a, 0.05), 0.045, toon("husk_dark"), 10)
        binder.bind(wrap, f"calf_{side}")
    # One cracked shoulder plate on the blade side.
    sh = BONES["upperarm_r"][0]
    plate = prim("sphere", "Pauldron", sh + Vector((0.03, 0.0, 0.04)), (0.075, 0.08, 0.05), rot=(0, -20, 0),
                 mat=toon("husk_metal"), subdiv=1)
    binder.bind(plate, "upperarm_r")
    fragments(14, [("upperarm_l", (0, -0.04, 0.03)), ("spine_03", (0, -0.13, 0.05)), ("lowerarm_l", (0, 0, 0.03)),
                   ("Head", (0, -0.1, 0.05)), ("thigh_r", (0.06, -0.05, 0)), ("spine_02", (-0.15, -0.08, 0))])
    return hold(long_blade())


def facing_front_loft(name, rings, mat, **kw):
    return ec.facing_front(loft(name, rings, mat, **kw))


# ================================================================ the Bulwark's armour
def dress_bulwark():
    hx, hy, hz = HEAD_R
    c = HEAD_C
    helm = prim("sphere", "Helm", (c.x, c.y - 0.005, c.z + 0.01), (hx * 1.3, hy * 1.25, hz * 1.2),
                mat=toon("plate"), subdiv=1)
    binder.bind(helm, "Head")
    crest = slab("Crest", [(-0.01, 0.0), (0.01, 0.0), (0.012, 0.06), (0.0, 0.1), (-0.012, 0.06)], hy * 2.2,
                 toon("brass"), center=(0, 0, 0))
    crest.location = (c.x, c.y - 0.01, c.z + hz * 1.15)
    binder.bind(crest, "Head")
    mask(Vector((c.x, c.y + hy * 1.05, c.z - hz * 0.05)), (hx * 0.95, hy * 0.35, hz * 0.85), crack_side=-1)
    # Breastplate fitted from the chest's own cross-sections, a little proud of it.
    z0, z1 = BONES["spine_01"][0].z, BONES["neck_01"][0].z - 0.02
    rings = []
    for i in range(6):
        z = z0 + (z1 - z0) * i / 5
        rx, ry, cy = section(z, x_limit=0.2 if i > 3 else 0.24)
        rings.append((z, rx * 1.1 + 0.012, ry * 1.12 + 0.012, -cy))
    chest = facing_front_loft("Breastplate", rings[::-1], toon("plate"), thickness=0.02)
    binder.bind(chest, ("spine", "neck", "clavicle"))
    # Big pauldrons with brass rims.
    for side, sign in (("l", -1), ("r", 1)):
        sh = BONES[f"upperarm_{side}"][0]
        centre = sh + Vector((sign * 0.04, 0.0, 0.05))
        pad = prim("sphere", f"Pauldron_{side}", centre, (0.13, 0.13, 0.085), rot=(0, sign * -18, 0),
                   mat=toon("plate"), subdiv=1)
        rim = prim("torus", f"PauldronRim_{side}", centre - Vector((0, 0, 0.03)), (1, 1, 1), rot=(0, sign * -18, 0),
                   mat=toon("brass"), major_radius=0.125, minor_radius=0.014)
        for part in (pad, rim):
            binder.bind(part, f"upperarm_{side}")
        a, b = BONES[f"lowerarm_{side}"][0], BONES[f"hand_{side}"][0]
        guard = segment(f"Vambrace_{side}", a.lerp(b, 0.3), b.lerp(a, 0.02), 0.058, toon("plate"), 12)
        binder.bind(guard, f"lowerarm_{side}")
        a, b = BONES[f"calf_{side}"][0], BONES[f"foot_{side}"][0]
        greave = segment(f"Greave_{side}", a.lerp(b, 0.35), b.lerp(a, -0.02), 0.064, toon("plate"), 12)
        binder.bind(greave, f"calf_{side}")
        boot = prim("cube", f"Boot_{side}", BONES[f"ball_{side}"][0] + Vector((0, -0.03, -0.02)),
                    (0.06, 0.11, 0.045), mat=toon("husk_dark"), subdiv=1)
        binder.bind(boot, {f"foot_{side}": 1.0})
    # Belt and a ragged split skirt to the knee.
    pelvis = BONES["pelvis"][0]
    knee_z = BONES["calf_r"][0].z
    rx, ry, cy = section(pelvis.z + 0.04, x_limit=0.3)
    belt = prim("torus", "Belt", (0, cy, pelvis.z + 0.05), (1.0, ry / rx, 1.0), mat=toon("brass"),
                major_radius=rx + 0.02, minor_radius=0.022)
    binder.bind(belt, "pelvis")
    rings = [(pelvis.z + 0.06, rx + 0.025, ry + 0.025, -cy), (pelvis.z - 0.1, rx + 0.06, ry + 0.06, -cy),
             (knee_z + 0.05, rx + 0.1, ry + 0.09, -cy), (knee_z - 0.08, rx + 0.12, ry + 0.1, -cy)]
    skirt = facing_front_loft("Skirt", rings, toon("captain_cloth"), gap=40, ragged=0.05, folds=8, fold_amp=0.05)

    def skirt_weights(co):
        t = ec.smoothstep(pelvis.z, knee_z - 0.05, co.z) * 0.7
        s = ec.smoothstep(-0.08, 0.08, co.x)
        return {"pelvis": 1 - t + 1e-4, "thigh_r": t * s, "thigh_l": t * (1 - s)}
    binder.bind(skirt, skirt_weights)
    for i, x in enumerate((-0.12, 0.0, 0.12)):
        tasset = prim("cube", f"Tasset{i}", (x, cy + ry + 0.04, pelvis.z - 0.06), (0.06, 0.012, 0.09),
                      rot=(-8, 0, 0), mat=toon("plate"), subdiv=1)
        binder.bind(tasset, skirt_weights)
    fragments(18, [("upperarm_l", (0, -0.06, 0.06)), ("spine_03", (0, -0.2, 0.05)), ("Head", (0, -0.12, 0.06)),
                   ("spine_02", (0.2, -0.1, 0)), ("thigh_l", (-0.1, -0.06, 0)), ("upperarm_r", (0.05, -0.06, 0.05))],
              size=0.026, spread=0.08)
    return hold(maul())


weapon_parts = dress_lunger() if WHICH == "lunger" else dress_bulwark()
skinned = [body] + [o for o in bpy.data.objects
                    if o.type == "MESH" and o.parent is armature and o is not body and o not in weapon_parts]
print(f"[Echo] {WHICH}: {len(skinned)} skinned pieces, {len(weapon_parts)} weapon pieces")

# ================================================================ animations
before = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=ANIMATIONS)
for o in set(bpy.data.objects) - before:
    bpy.data.objects.remove(o)
library = {a.name.split("|")[-1]: a for a in bpy.data.actions}
for act in library.values():
    for fc in [fc for fc in act.fcurves if not fc.data_path.startswith("pose.")]:
        act.fcurves.remove(fc)
RIGHT_FINGERS = [n for n in BONES if n.endswith("_r") and n.split("_")[0] in ("index", "middle", "ring", "pinky", "thumb")]


def holding(name, rename):
    """A copy of a library clip with the right hand's fingers locked round the grip, as in Sword_Idle."""
    src, grip = library[name], library["Sword_Idle"]
    act = src.copy()
    act.name = rename
    finger = lambda path: any(f'"{b}"' in path for b in RIGHT_FINGERS)
    for fc in [fc for fc in act.fcurves if finger(fc.data_path)]:
        act.fcurves.remove(fc)
    for fc in grip.fcurves:
        if finger(fc.data_path):
            act.fcurves.new(fc.data_path, index=fc.array_index).keyframe_points.insert(1, fc.evaluate(1))
    return act


def cycle(base, frames, stride, lift, bob, sway=0.0, arm=None, side_l=-0.0, side_r=0.0):
    """
    An in-place stepping loop: each foot slides back while planted and swings forward lifted, the hips bob at the
    passing poses. arm(phase) -> extra changes for the free arm (phase 0 or 1).
    """
    n = frames
    lx, rx = base["foot_l"][0] + side_l, base["foot_r"][0] + side_r
    by_l, by_r = base["foot_l"][1], base["foot_r"][1]
    steps = [
        ((lx, by_l + stride, 0.0), (rx, by_r - stride, 0.0), base["drop"] + bob, -sway),
        ((lx, by_l, 0.0), (rx, by_r, lift), base["drop"], 0.0),
        ((lx, by_l - stride, 0.0), (rx, by_r + stride, 0.0), base["drop"] + bob, sway),
        ((lx, by_l, lift), (rx, by_r, 0.0), base["drop"], 0.0),
    ]
    keys = []
    for i in range(5):
        fl, fr, drop, tw = steps[i % 4]
        changes = dict(foot_l=fl, foot_r=fr, drop=drop, twist=base["twist"] + tw)
        if arm:
            changes.update(arm(i % 2))
        keys.append((n * i / 4, changes, "inout"))
    return dict(loop=True, keys=keys)


def bake_clips(clips, base):
    """Bakes {name: dict(keys=[(frame, changes, easing)])} with the sword rig; every clip starts from base."""
    rig = sw.Rig(armature, library["Sword_Idle"])
    actions = {}
    for name, spec in clips.items():
        poses, current = [], dict(base)
        for frame, changes, curve in spec["keys"]:
            current = dict(current, **changes)
            poses.append((frame, current, curve))
        frames = []
        for arm in rig.arms.values():
            arm["phi"] = 0.0
        for frame in range(int(math.ceil(poses[-1][0])) + 1):
            rig.apply(sw.pose_at(poses, frame))
            frames.append(rig.capture())
        actions[name] = frames
    rig.remove()
    return {name: sw.bake(armature, name, frames) for name, frames in actions.items()}


def key(frame, curve="inout", **changes):
    return (frame, changes, curve)


# ---- the Lunger: hunched, blade low and forward, free hand clawing ahead
LUNGER = dict(
    spin=0.0, twist=-10.0, bend=38.0, drop=0.14, shift=(0.0, -0.05, 0.0),
    r_dir=V(0.35, 0.55, -0.75), r_reach=0.85, r_elbow=V(0.6, -0.3, -0.7),
    blade=V(0.1, 0.95, -0.3), edge=V(0.0, 0.2, -1.0),
    l_dir=V(-0.3, 0.6, -0.72), l_reach=0.8, l_elbow=V(-0.6, -0.3, -0.7), two=0.0,
    foot_l=(0.0, 0.06, 0.0), foot_r=(0.0, -0.06, 0.0),
)
COILED = dict(drop=0.29, bend=50.0, twist=-35.0, shift=(0.0, -0.08, 0.0), r_dir=V(0.5, -0.6, -0.55), r_reach=0.85,
              r_elbow=V(0.7, -0.5, -0.3), blade=V(0.05, 1.0, 0.0), edge=V(0.0, 0.0, -1.0), l_dir=V(-0.1, 0.95, 0.05),
              l_reach=0.95, foot_l=(0.0, 0.14, 0.0), foot_r=(0.02, -0.22, 0.0))
EXTENDED = dict(drop=0.25, bend=44.0, twist=18.0, shift=(0.0, 0.14, 0.0), r_dir=V(0.08, 1.0, -0.1), r_reach=1.0,
                r_elbow=V(0.6, 0.0, -0.8), blade=V(-0.04, 1.0, -0.08), edge=V(0.0, 0.0, -1.0),
                l_dir=V(-0.5, -0.7, -0.4), l_reach=0.95, foot_l=(0.0, 0.5, 0.0), foot_r=(0.0, -0.45, 0.0))
REARED = dict(drop=0.06, bend=2.0, twist=-66.0, shift=(0.0, -0.06, 0.0), r_dir=V(0.85, -0.4, 0.4), r_reach=0.95,
              r_elbow=V(0.6, -0.5, -0.4), blade=V(0.6, -0.7, 0.45), edge=V(0.7, 0.7, 0.0), l_dir=V(0.35, 0.85, 0.1),
              l_reach=0.9, foot_l=(-0.06, 0.24, 0.0), foot_r=(0.1, -0.18, 0.0))
SWEPT = dict(drop=0.24, bend=26.0, twist=54.0, shift=(0.0, 0.08, 0.0), r_dir=V(-0.6, 0.75, -0.2), r_reach=0.95,
             r_elbow=V(0.2, -0.4, -0.9), blade=V(-0.95, 0.2, -0.15), edge=V(-0.2, -1.0, 0.0), l_dir=V(-0.8, -0.4, -0.35),
             l_reach=0.95, foot_l=(-0.06, 0.3, 0.0), foot_r=(0.1, -0.24, 0.0))
LUNGER_CLIPS = {
    "Idle": dict(loop=True, keys=[key(0), key(20, drop=0.16, bend=41.0, r_reach=0.82, l_reach=0.76), key(40)]),
    "Move": cycle(LUNGER, 14, 0.38, 0.12, 0.04, sway=8.0,
                  arm=lambda ph: dict(l_dir=V(-0.3, 0.75, -0.6) if ph else V(-0.3, -0.2, -0.93))),
    # 0.6 s: sinks into the coil by 0.45 s, then holds it, quivering.
    "Windup": dict(keys=[key(0), key(6, drop=0.22, bend=44.0, twist=-22.0, r_dir=V(0.55, -0.3, -0.75),
                                      blade=V(0.05, 1.0, 0.0), edge=V(0.0, 0.0, -1.0), l_dir=V(-0.2, 0.9, -0.3),
                                      l_reach=0.92, foot_l=(0.0, 0.1, 0.0), foot_r=(0.02, -0.16, 0.0)),
                         key(13, **COILED), key(15.5, drop=0.3, bend=51.0), key(18, drop=0.29, bend=50.0)]),
    # 0.15 s: explodes forward into a long low thrust; the body itself travels with the hitbox.
    "Strike": dict(keys=[key(0, **COILED), key(2, "out", drop=0.2, bend=28.0, twist=5.0, shift=(0.0, 0.06, 0.0),
                                                 r_dir=V(0.2, 0.95, -0.2), r_reach=0.98, blade=V(0.0, 1.0, -0.05),
                                                 l_dir=V(-0.6, -0.4, -0.6), foot_l=(0.0, 0.35, 0.05),
                                                 foot_r=(0.0, -0.35, 0.0)),
                         key(4, **EXTENDED), key(6, drop=0.26)]),
    # 0.8 s: stuck overextended with the tip sagging (the opening), then drags itself back into its crouch.
    "Recover": dict(keys=[key(0, **EXTENDED), key(9, drop=0.3, bend=52.0, r_dir=V(0.15, 0.85, -0.5),
                                                  blade=V(0.0, 0.8, -0.6), l_dir=V(-0.4, -0.3, -0.86)),
                          key(18, drop=0.2, bend=42.0, twist=0.0, shift=(0.0, 0.05, 0.0), foot_l=(0.0, 0.28, 0.0),
                              foot_r=(0.0, -0.2, 0.0), r_dir=V(0.3, 0.6, -0.72), blade=V(0.1, 0.95, -0.3),
                              edge=V(0.0, 0.2, -1.0)),
                          key(24, **{k: LUNGER[k] for k in LUNGER})]),
    # The wide cut, 0.75 s: the opposite of the coil. It rears up tall, turns its back shoulder round and hauls the
    # blade high out to the side, free arm swung across: tall and wide means back away, low and narrow means sidestep.
    "Cut_Windup": dict(keys=[key(0), key(8, drop=0.08, bend=10.0, twist=-45.0, r_dir=V(0.9, -0.1, 0.25), r_reach=0.9,
                                          r_elbow=V(0.6, -0.5, -0.4), blade=V(0.8, -0.3, 0.55), edge=V(0.4, 0.8, 0.0),
                                          l_dir=V(0.2, 0.85, 0.0), foot_l=(-0.04, 0.16, 0.0), foot_r=(0.08, -0.14, 0.0)),
                             key(16, **REARED), key(19, twist=-70.0, bend=1.0), key(22.5, twist=-66.0, bend=2.0)]),
    # 0.2 s: one flat arc from its right to its left at chest height, sinking into it.
    "Cut": dict(keys=[key(0, **REARED), key(3, "in", twist=-5.0, bend=20.0, drop=0.18, r_dir=V(0.35, 0.92, -0.1),
                                              r_reach=1.0, blade=V(0.25, 0.97, -0.05), edge=V(-1.0, 0.2, 0.0),
                                              l_dir=V(-0.7, 0.1, -0.4)),
                      key(6, "out", **SWEPT)]),
    # 0.7 s: the blade's weight drags it round, back half turned, before it gathers itself.
    "Cut_Recover": dict(keys=[key(0, **SWEPT), key(7, twist=66.0, bend=38.0, drop=0.27, r_dir=V(-0.55, 0.4, -0.7),
                                                  blade=V(-0.75, 0.2, -0.6), edge=V(-0.2, -0.95, 0.0)),
                              key(14, twist=20.0, bend=40.0, drop=0.2, r_dir=V(0.1, 0.65, -0.75),
                                  blade=V(-0.1, 0.9, -0.4), edge=V(0.0, 0.1, -1.0)),
                              key(21, **{k: LUNGER[k] for k in LUNGER})]),
    # Light hit, 0.4 s: head and chest snap back, blade tip flicks up, a short step back.
    "Stagger": dict(keys=[key(0), key(2, "out", bend=2.0, twist=12.0, drop=0.09, shift=(0.0, -0.12, 0.0),
                                       r_dir=V(0.6, -0.05, -0.55), r_reach=0.8, blade=V(0.3, 0.6, 0.6),
                                       l_dir=V(-0.75, 0.15, -0.4), l_reach=0.9, foot_r=(0.0, -0.18, 0.0)),
                          key(6, bend=14.0, twist=6.0, shift=(0.0, -0.08, 0.0)), key(12)]),
    # Heavy hit, 0.4 s: thrown upright, sliding back, then sags to catch its balance.
    "Stagger_Heavy": dict(keys=[key(0), key(2, "out", bend=-14.0, twist=24.0, drop=0.05, shift=(0.0, -0.24, 0.0),
                                             r_dir=V(0.75, -0.2, -0.3), r_reach=0.9, blade=V(0.4, 0.3, 0.85),
                                             l_dir=V(-0.85, 0.0, -0.2), l_reach=0.95, foot_l=(0.0, -0.08, 0.0),
                                             foot_r=(0.0, -0.36, 0.0)),
                                key(7, bend=22.0, drop=0.2, twist=10.0, shift=(0.0, -0.18, 0.0)), key(12)]),
    # Parried, 1 s: the blade arm is flung up and back, it reels two steps, then hunches to recover.
    "Parried": dict(keys=[key(0), key(3, "out", bend=-20.0, twist=-30.0, drop=0.05, shift=(0.0, -0.2, 0.0),
                                       r_dir=V(0.5, -0.3, 0.8), r_reach=0.9, r_elbow=V(0.8, 0.0, 0.0),
                                       blade=V(0.3, -0.6, 0.75), edge=V(0.0, 1.0, 0.3), l_dir=V(-0.85, 0.3, 0.15),
                                       l_reach=0.95, foot_r=(0.0, -0.3, 0.0)),
                          key(10, bend=-10.0, drop=0.12, shift=(0.0, -0.3, 0.0), foot_l=(0.0, -0.15, 0.0)),
                          key(20, bend=34.0, drop=0.2, twist=-10.0, r_dir=V(0.5, 0.3, -0.8), r_elbow=V(0.6, -0.3, -0.7),
                              blade=V(0.3, 0.6, -0.7), edge=V(0.0, 0.2, -1.0), l_dir=V(-0.3, 0.5, -0.8)),
                          key(30)]),
}

# ---- the Bulwark: upright and wide, the maul held two-handed across the body, head low on the right
BULWARK = dict(
    spin=0.0, twist=-12.0, bend=10.0, drop=0.1, shift=(0.0, 0.0, 0.0),
    r_dir=V(0.35, 0.45, -0.8), r_reach=0.8, r_elbow=V(0.7, -0.3, -0.6),
    blade=V(0.55, 0.55, -0.6), edge=V(-0.3, 0.85, 0.3),
    l_dir=V(-0.3, 0.3, -0.9), l_reach=0.8, l_elbow=V(-0.6, -0.3, -0.7), two=1.0,
    foot_l=(-0.07, 0.08, 0.0), foot_r=(0.07, -0.06, 0.0),
)
BULWARK_KEYS = list(BULWARK)
SWEEP_BACK = dict(twist=-72.0, bend=6.0, drop=0.18, r_dir=V(0.75, -0.45, 0.35), r_reach=0.8, r_elbow=V(0.6, -0.5, -0.4),
                  blade=V(0.2, -0.9, 0.4), edge=V(0.0, 0.45, 0.9), foot_l=(-0.07, 0.3, 0.0), foot_r=(0.12, -0.12, 0.0))
SWEEP_END = dict(twist=62.0, bend=12.0, drop=0.17, r_dir=V(-0.55, 0.65, -0.3), r_reach=0.9, r_elbow=V(0.2, -0.6, -0.7),
                 blade=V(-0.85, 0.3, -0.25), edge=V(-0.3, -1.0, 0.0))
OVERHEAD = dict(twist=-4.0, drop=0.36, bend=28.0, r_dir=V(0.15, 0.1, 1.0), r_reach=0.88, r_elbow=V(0.8, -0.2, 0.2),
                blade=V(0.0, -0.92, 0.4), edge=V(0.0, 0.4, 0.92), foot_l=(-0.1, 0.12, 0.0), foot_r=(0.1, -0.1, 0.0))
SMASHED = dict(twist=-2.0, drop=0.36, bend=40.0, r_dir=V(0.05, 0.55, -0.83), r_reach=1.0, r_elbow=V(0.8, 0.1, -0.5),
               blade=V(0.0, 0.5, -0.87), edge=V(0.0, -0.87, -0.5), foot_l=(-0.1, 0.18, 0.0), foot_r=(0.1, -0.16, 0.0))
RAMMING = dict(twist=-34.0, bend=34.0, drop=0.2, r_dir=V(0.6, -0.5, -0.6), r_reach=0.85, r_elbow=V(0.8, 0.0, -0.5),
               blade=V(0.3, -0.9, -0.3), edge=V(0.0, -0.3, 0.95), foot_l=(-0.07, 0.12, 0.0), foot_r=(0.07, -0.28, 0.0))
KNEEL = dict(twist=-6.0, bend=48.0, drop=0.5, shift=(0.0, -0.05, 0.0), r_dir=V(0.3, 0.6, -0.75), r_reach=0.95,
             blade=V(0.35, 0.55, -0.76), edge=V(0.0, 0.8, -0.6), foot_l=(-0.07, 0.2, 0.0), foot_r=(0.08, -0.42, 0.0))
BULWARK_CLIPS = {
    "Idle": dict(loop=True, keys=[key(0), key(24, drop=0.12, bend=12.0, r_reach=0.78), key(48)]),
    "Move": cycle(BULWARK, 24, 0.28, 0.1, 0.035, sway=6.0),
    # 0.9 s: hauls the maul back over the right shoulder, winding the whole torso round, front foot planted.
    "Sweep_Windup": dict(keys=[key(0), key(10, twist=-55.0, bend=4.0, drop=0.14, r_dir=V(0.7, -0.3, 0.3),
                                         r_reach=0.75, r_elbow=V(0.6, -0.5, -0.4), blade=V(0.3, -0.8, 0.5),
                                         edge=V(0.0, 0.5, 0.85), foot_l=(-0.07, 0.25, 0.0), foot_r=(0.1, -0.1, 0.0)),
                               key(22, **SWEEP_BACK), key(27, twist=-75.0)]),
    # 0.2 s: one flat arc from right to left at waist height.
    "Sweep": dict(keys=[key(0, **SWEEP_BACK), key(3, "in", twist=0.0, drop=0.16, r_dir=V(0.3, 0.95, -0.1),
                                                   r_reach=0.95, blade=V(0.2, 1.0, -0.1), edge=V(-1.0, 0.0, 0.0)),
                        key(6, "out", **SWEEP_END)]),
    # 0.9 s: the head drags low on the left, then it hauls the maul back to its guard.
    "Sweep_Recover": dict(keys=[key(0, **SWEEP_END), key(8, twist=74.0, bend=18.0, drop=0.2, r_dir=V(-0.6, 0.3, -0.6),
                                                       blade=V(-0.6, 0.2, -0.8), edge=V(0.0, -1.0, 0.0)),
                                key(20, twist=20.0, bend=12.0, drop=0.13, r_dir=V(0.2, 0.5, -0.8),
                                    blade=V(0.3, 0.6, -0.7), edge=V(-0.3, 0.85, 0.3), foot_l=(-0.07, 0.15, 0.0)),
                                key(27, **BULWARK)]),
    # 0.5 s: drops into a deep crouch with the maul raised overhead in both hands.
    "Slam_Windup": dict(keys=[key(0), key(6, drop=0.24, bend=18.0, r_dir=V(0.2, 0.25, 0.95), r_reach=0.85,
                                        r_elbow=V(0.8, -0.2, 0.2), blade=V(0.0, -0.7, 0.7), edge=V(0.0, 0.7, 0.7)),
                              key(15, **OVERHEAD)]),
    # 0.8 s in the air: stretches tall with the maul cocked behind its head, tucks, then swings it down to land.
    "Slam_Air": dict(keys=[key(0, **OVERHEAD), key(5, "out", drop=-0.02, bend=-8.0, r_dir=V(0.12, 0.0, 1.0),
                                                    blade=V(0.0, -0.98, 0.15), foot_l=(-0.08, 0.12, 0.12),
                                                    foot_r=(0.08, -0.2, 0.18)),
                           key(16, bend=-14.0, drop=0.0), key(24, "in", bend=16.0, drop=0.08, r_dir=V(0.15, 0.8, 0.55),
                                                               blade=V(0.0, 0.55, 0.83), edge=V(0.0, 0.83, -0.55),
                                                               foot_l=(-0.1, 0.15, 0.05), foot_r=(0.1, -0.15, 0.08))]),
    # 1 s: the maul buried in the ground in front of it, then slowly heaved back up.
    "Slam_Land": dict(keys=[key(0, **SMASHED), key(3, drop=0.4, bend=44.0), key(16, drop=0.37, bend=42.0),
                            key(30, **BULWARK)]),
    # 0.8 s: head down, left shoulder forward, maul dragged low behind; the back foot scrapes twice.
    "Charge_Windup": dict(keys=[key(0), key(6, **RAMMING), key(10, foot_r=(0.07, -0.1, 0.07)),
                                key(14, foot_r=(0.07, -0.3, 0.0)), key(18, foot_r=(0.07, -0.12, 0.07)),
                                key(24, bend=37.0, foot_r=(0.07, -0.3, 0.0))]),
    "Charge": cycle(dict(BULWARK, **dict(RAMMING, foot_r=(0.07, -0.06, 0.0))), 10, 0.45, 0.16, 0.05, sway=5.0),
    # 0.8 s: skids to a stop, then straightens up.
    "Charge_Recover": dict(keys=[key(0, **RAMMING), key(4, "out", bend=6.0, drop=0.24, foot_l=(-0.07, 0.36, 0.0),
                                                         foot_r=(0.07, -0.2, 0.0)),
                                 key(14, bend=10.0, drop=0.16, twist=-20.0), key(24, **BULWARK)]),
    # Guard break or a wall: drops to one knee, the maul's head on the ground, head hanging. Holds the last pose.
    "Stunned": dict(keys=[key(0), key(5, "out", bend=-6.0, drop=0.12, twist=10.0, shift=(0.0, -0.12, 0.0)),
                          key(14, **KNEEL), key(20, bend=52.0, drop=0.52), key(24, bend=50.0, drop=0.51)]),
}

base, clips = (LUNGER, LUNGER_CLIPS) if WHICH == "lunger" else (BULWARK, BULWARK_CLIPS)
if WHICH == "bulwark":
    sw.HANDLE_GAP = 0.3  # hands far apart on the haft
    sw.STANCE_L, sw.STANCE_R = Vector((-0.08, 0.1, 0.0)), Vector((0.08, -0.1, 0.0))
armature.animation_data_create()
actions = bake_clips(clips, base)
actions["Death"] = holding("Death01", "Death")
print(f"[Echo] {WHICH} clips:", ", ".join(actions))

name = "Lunger" if WHICH == "lunger" else "Bulwark"
if RENDER:
    preview = ec.Previewer((0, 0.2, 0.8), 2.6)
    rows = [(actions[n], frames) for n, frames in (
        ("Idle", (0, 20)), ("Move", (0, 3.5, 7, 10.5)) if WHICH == "lunger" else ("Move", (0, 6, 12, 18)),
    )]
    order = {"lunger": [("Windup", (0, 6, 13, 18)), ("Strike", (0, 2, 4, 6)), ("Recover", (0, 9, 18, 24)),
                        ("Cut_Windup", (0, 8, 16, 22)), ("Cut", (0, 2, 4, 6)), ("Cut_Recover", (0, 7, 14, 21)),
                        ("Stagger", (0, 2, 6)), ("Stagger_Heavy", (0, 2, 7)), ("Parried", (3, 10, 20, 30)),
                        ("Death", (0, 20, 40))],
             "bulwark": [("Sweep_Windup", (0, 10, 22, 27)), ("Sweep", (0, 3, 6)), ("Sweep_Recover", (0, 8, 20, 27)),
                         ("Slam_Windup", (0, 6, 15)), ("Slam_Air", (0, 5, 16, 24)), ("Slam_Land", (0, 3, 16, 30)),
                         ("Charge_Windup", (0, 6, 10, 24)), ("Charge", (0, 2.5, 5, 7.5)),
                         ("Charge_Recover", (0, 4, 14, 24)), ("Stunned", (0, 5, 14, 24)), ("Death", (0, 20, 40))]}
    rows += [(actions[n], f) for n, f in order[WHICH]]
    half = (len(rows) + 1) // 2
    preview.sheet(armature, rows[:half], os.path.join(OUT, f"{WHICH}_clips_1.png"), views=((35, 12),))
    preview.sheet(armature, rows[half:], os.path.join(OUT, f"{WHICH}_clips_2.png"), views=((35, 12),))
    preview.turnaround(armature, actions["Idle"], 0, os.path.join(OUT, f"{WHICH}_turnaround.png"),
                       ((0, 8), (45, 8), (90, 8), (180, 8), (200, 50)))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, f"{WHICH}.blend"))
ec.export(name, armature, skinned, weapon_parts, "hand_r", "Blade" if WHICH == "lunger" else "Maul",
          actions.values())
