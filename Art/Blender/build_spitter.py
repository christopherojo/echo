"""
Builds the Spitter (docs/design/enemies/spitter.md), a network growth: a plated bulb on four root legs, a stalk ending
in a vent of five ceramic plates round a glowing core. Never human. It has its own small rig; every clip is keyed from
a few readable poses (lean, aim, how far the plates are open, how swollen the bulb is, the legs) and baked.

Run headless from the repo root:
    blender -b --factory-startup -P Art/Blender/build_spitter.py -- Art/Blender/out [--no-render]

Blender axes: Z up, it faces +Y.
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import echo_art as art  # noqa: E402
import enemy_common as ec  # noqa: E402
from echo_art import glow, prim, rng, segment, toon  # noqa: E402
from reshape_base_body import ROOT  # noqa: E402

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = os.path.abspath(next((a for a in ARGS if not a.startswith("--")), os.path.join(ROOT, "Art/Blender/out")))
RENDER = "--no-render" not in ARGS
os.makedirs(OUT, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

# ================================================================ rig
FWD = Vector((0, 1, 0))
UP = Vector((0, 0, 1))
VENT = Vector((0, 0.3, 1.3))       # centre of the vent opening
PLATES = 5
LEGS = [math.radians(a) for a in (45, 135, 225, 315)]


def radial(i):
    a = 2 * math.pi * i / PLATES + math.pi / 2
    return Vector((math.cos(a), 0, math.sin(a)))  # in the plane facing +Y


arm_data = bpy.data.armatures.new("SpitterRig")
armature = bpy.data.objects.new("Armature", arm_data)
scene.collection.objects.link(armature)
bpy.context.view_layer.objects.active = armature
bpy.ops.object.mode_set(mode="EDIT")
eb = arm_data.edit_bones


def bone(name, head, tail, parent=None):
    b = eb.new(name)
    b.head, b.tail = Vector(head), Vector(tail)
    b.roll = 0.0
    if parent:
        b.parent = eb[parent]
    return b


bone("root", (0, 0, 0), (0, 0, 0.2))
bone("pelvis", (0, 0, 0.42), (0, 0, 0.75), "root")
bone("stalk_01", (0, 0, 0.75), (0, 0.04, 0.98), "pelvis")
bone("stalk_02", (0, 0.04, 0.98), (0, 0.1, 1.2), "stalk_01")
bone("head", (0, 0.1, 1.2), VENT, "stalk_02")
for i in range(PLATES):
    r = radial(i)
    base = VENT + r * 0.1 - FWD * 0.03
    bone(f"plate_{i}", base, base + FWD * 0.16 - r * 0.07, "head")
for i, a in enumerate(LEGS):
    d = Vector((math.sin(a), math.cos(a), 0))
    hip = Vector((0, 0, 0.5)) + d * 0.2
    knee = Vector((0, 0, 0.72)) + d * 0.48
    foot = d * 0.78
    bone(f"leg_{i}_a", hip, knee, "pelvis")
    bone(f"leg_{i}_b", knee, foot, f"leg_{i}_a")
bpy.ops.object.mode_set(mode="OBJECT")
REST = {b.name: b.matrix_local.copy() for b in arm_data.bones}
art.link(armature)

# ================================================================ body
binder = ec.Binder(armature)
bulb_c = Vector((0, -0.02, 0.6))
pieces = [prim("sphere", "Bulb", bulb_c, (0.4, 0.38, 0.27), mat=toon("root"), subdiv=1)]
pieces[-1]["bone"] = "pelvis"
# Ceramic plates armouring the top of the bulb, overlapping like scales, with glowing seams between them.
for i in range(7):
    a = 2 * math.pi * i / 7 + 0.3
    p = bulb_c + Vector((math.cos(a) * 0.27, math.sin(a) * 0.25, 0.14))
    plate = prim("sphere", f"BulbPlate{i}", p, (0.16, 0.12, 0.04), rot=(math.degrees(-math.sin(a) * 0.6),
                 math.degrees(math.cos(a) * 0.6), math.degrees(a)), mat=toon("ceramic"), subdiv=1)
    plate["bone"] = "pelvis"
    pieces.append(plate)
    seam = segment("Seam", bulb_c + Vector((math.cos(a + 0.45) * 0.2, math.sin(a + 0.45) * 0.19, 0.2)),
                   bulb_c + Vector((math.cos(a + 0.45) * 0.38, math.sin(a + 0.45) * 0.36, 0.02)), 0.012,
                   glow("network", 2.6), 6)
    seam["bone"] = "pelvis"
    pieces.append(seam)
# Roots and wire wound round the stalk.
for name, a, b, r in (("Stalk1", (0, 0, 0.7), (0, 0.04, 0.99), 0.075), ("Stalk2", (0, 0.04, 0.97), (0, 0.1, 1.21), 0.065)):
    s = segment(name, a, b, r, toon("root"), 12)
    s["bone"] = "stalk_01" if name == "Stalk1" else "stalk_02"
    pieces.append(s)
    for k in range(3):
        t = 0.2 + 0.3 * k
        p = Vector(a).lerp(Vector(b), t)
        band = prim("torus", "Wire", p, (1, 1, 1), mat=toon("wire"), major_radius=r + 0.005, minor_radius=0.009)
        band["bone"] = s["bone"]
        pieces.append(band)
# The vent: a collar facing forward, a hot core inside, five plates round it.
collar = segment("Collar", (0, 0.08, 1.2), VENT - FWD * 0.01, 0.12, toon("root_dark"), 16)
collar["bone"] = "head"
core = prim("sphere", "Core", VENT - FWD * 0.04, (0.085, 0.07, 0.085), mat=glow("network", 3.5))
core["bone"] = "head"
ring = prim("torus", "CoreRing", VENT - FWD * 0.01, (1, 1, 1), rot=(90, 0, 0), mat=toon("danger"), major_radius=0.1,
            minor_radius=0.014)
ring["bone"] = "head"
pieces += [collar, core, ring]
for i in range(PLATES):
    b = arm_data.bones[f"plate_{i}"]
    h, t = b.head_local, b.tail_local
    plate = prim("sphere", f"VentPlate{i}", (h + t) / 2, (0.075, 0.1, 0.014), mat=toon("ceramic"), subdiv=1)
    plate.rotation_mode = "QUATERNION"
    plate.rotation_quaternion = b.matrix_local.to_quaternion()
    plate["bone"] = f"plate_{i}"
    tip = prim("cone", f"PlateTip{i}", t, (0.03, 0.03, 0.05), mat=toon("ceramic"), vertices=6)
    tip.rotation_mode = "QUATERNION"
    tip.rotation_quaternion = Vector((0, 0, 1)).rotation_difference((t - h).normalized())
    tip["bone"] = f"plate_{i}"
    pieces += [plate, tip]
# Four root legs, tapering to points, wire at the knees.
for i in range(len(LEGS)):
    a, b = arm_data.bones[f"leg_{i}_a"], arm_data.bones[f"leg_{i}_b"]
    upper = segment(f"Leg{i}a", a.head_local, a.tail_local, 0.055, toon("root"), 10)
    upper["bone"] = f"leg_{i}_a"
    lower = prim("cone", f"Leg{i}b", (b.head_local + b.tail_local) / 2, (0.05, 0.05, b.length / 2),
                 mat=toon("root_dark"), vertices=10)
    lower.rotation_mode = "QUATERNION"
    lower.rotation_quaternion = Vector((0, 0, -1)).rotation_difference((b.tail_local - b.head_local).normalized())
    lower["bone"] = f"leg_{i}_b"
    knee = prim("sphere", f"Knee{i}", a.tail_local, (0.065, 0.065, 0.065), mat=toon("ceramic"), subdiv=1)
    knee["bone"] = f"leg_{i}_a"
    pieces += [upper, lower, knee]
# Network flakes drifting off the bulb.
for i in range(8):
    a = rng.uniform(0, 2 * math.pi)
    p = bulb_c + Vector((math.cos(a) * 0.42, math.sin(a) * 0.4, rng.uniform(-0.05, 0.2)))
    frag = prim("cube", f"Fragment{i}", p, (0.022,) * 3, rot=(rng.uniform(0, 90), rng.uniform(0, 90), 0),
                mat=glow("network", 2.2))
    frag["bone"] = "pelvis"
    pieces.append(frag)
for p in pieces:
    binder.bind(p, p["bone"])

# ================================================================ poses
# lean: stalk forward (+) or reared back (-), degrees. aim: vent pitch, up (+). turn: stalk yaw. open: plates, 0 shut,
# 1 wide open. swell: bulb scale. bob: bulb height (m). lift_a / lift_b: the diagonal leg pairs raised (degrees).
# swing_a / swing_b: the pairs swung round (degrees). splay: every leg lowered flat (degrees, collapse).
BASE = dict(lean=8.0, aim=-4.0, turn=0.0, open=0.12, swell=1.0, bob=0.0, lift_a=0.0, lift_b=0.0, swing_a=0.0,
            swing_b=0.0, splay=0.0)


def apply(p):
    def set_rot(name, *turns):
        """turns: (axis in the rest pose's armature space, degrees), turned into the bone's own frame."""
        rest = REST[name].to_3x3().inverted()
        q = Quaternion()
        for axis, deg in turns:
            q = Quaternion((rest @ Vector(axis)).normalized(), math.radians(deg)) @ q
        armature.pose.bones[name].rotation_quaternion = q

    for pb in armature.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.location = (0, 0, 0)
        pb.scale = (1, 1, 1)
    pelvis = armature.pose.bones["pelvis"]
    pelvis.location = (0, p["bob"], 0)  # the pelvis bone points up, so its own Y is up
    s = p["swell"]
    pelvis.scale = (s, 1 + (s - 1) * 0.6, s)
    set_rot("pelvis", (UP, p["turn"] * 0.3))
    # The stalk and the vent keep their size when the bulb swells.
    inv = 1.0 / s
    armature.pose.bones["stalk_01"].scale = (inv, 1 / (1 + (s - 1) * 0.6), inv)
    set_rot("stalk_01", (UP, p["turn"] * 0.4), (Vector((1, 0, 0)), -p["lean"] * 0.5))
    set_rot("stalk_02", (UP, p["turn"] * 0.3), (Vector((1, 0, 0)), -p["lean"] * 0.5))
    set_rot("head", (Vector((1, 0, 0)), p["aim"] + p["lean"] * 0.6))
    for i in range(PLATES):
        set_rot(f"plate_{i}", (FWD.cross(radial(i)), p["open"] * 70.0))
    for i, a in enumerate(LEGS):
        d = Vector((math.sin(a), math.cos(a), 0))
        pair = "a" if i % 2 == 0 else "b"
        lift, swing = p[f"lift_{pair}"], p[f"swing_{pair}"]
        set_rot(f"leg_{i}_a", (UP, swing), (d.cross(UP), lift + p["splay"]))
        set_rot(f"leg_{i}_b", (d.cross(UP), -lift * 0.6 - p["splay"] * 0.4))
    bpy.context.view_layer.update()


def bake(name, keys):
    poses, current = [], dict(BASE)
    for frame, changes, curve in keys:
        current = dict(current, **changes)
        poses.append((frame, current, curve))

    def at(frame):
        for (f0, p0, _), (f1, p1, curve) in zip(poses, poses[1:]):
            if frame <= f1:
                t = (frame - f0) / (f1 - f0)
                t = t * t if curve == "in" else 1 - (1 - t) ** 2 if curve == "out" else t * t * (3 - 2 * t) \
                    if curve == "inout" else t
                return {k: p0[k] + (p1[k] - p0[k]) * t for k in p0}
        return poses[-1][1]

    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    armature.animation_data.action = action
    for frame in range(int(math.ceil(poses[-1][0])) + 1):
        apply(at(frame))
        for pb in armature.pose.bones:
            pb.keyframe_insert("rotation_quaternion", frame=frame)
            pb.keyframe_insert("location", frame=frame)
            pb.keyframe_insert("scale", frame=frame)
    for fc in action.fcurves:
        for k in fc.keyframe_points:
            k.interpolation = "LINEAR"
    armature.animation_data.action = None
    return action


def key(frame, curve="inout", **changes):
    return (frame, changes, curve)


AIMED = dict(lean=-24.0, aim=8.0, open=1.0, swell=1.22, bob=0.03, splay=8.0)
CLIPS = {
    "Idle": [key(0), key(20, lean=11.0, aim=-6.0, open=0.2, swell=1.04, turn=4.0), key(40)],
    # The diagonal leg pairs step in turn; the body bobs and sways.
    "Move": [key(0, lift_a=22.0, swing_a=10.0, swing_b=-10.0, bob=0.03, turn=6.0),
             key(3, lift_a=0.0, swing_a=0.0, swing_b=0.0, bob=0.0),
             key(6, lift_b=22.0, swing_a=-10.0, swing_b=10.0, bob=0.03, turn=-6.0),
             key(9, lift_b=0.0, swing_a=0.0, swing_b=0.0, bob=0.0),
             key(12, lift_a=22.0, swing_a=10.0, swing_b=-10.0, bob=0.03, turn=6.0)],
    # 0.7 s: rears back, the plates fold open like a flower, the bulb swells; it holds, trembling, just before firing.
    "Aim": [key(0), key(6, "out", lean=-12.0, aim=4.0, open=0.45, swell=1.08, splay=4.0),
            key(15, **AIMED), key(18, swell=1.26, open=1.08), key(21, swell=1.23, open=1.0)],
    # 0.5 s: snaps forward and spits, the bulb squeezes, the plates flare; then it settles and the plates close.
    "Fire": [key(0, **AIMED), key(2, "out", lean=28.0, aim=-12.0, open=1.25, swell=0.86, bob=-0.03),
             key(6, lean=-6.0, aim=2.0, open=0.9, swell=1.02, bob=0.0, splay=2.0),
             key(15, lean=8.0, aim=-4.0, open=0.12, swell=1.0, splay=0.0)],
    # Hit, 0.4 s: plates slam shut, the stalk whips back, the bulb flinches small.
    "Stagger": [key(0), key(2, "out", lean=-22.0, aim=-18.0, open=0.0, swell=0.9, turn=-10.0, lift_a=10.0),
                key(6, lean=14.0, aim=-8.0, swell=0.96, turn=4.0, lift_a=0.0), key(12)],
    "Stagger_Heavy": [key(0), key(2, "out", lean=-34.0, aim=-26.0, open=0.0, swell=0.85, turn=-16.0, lift_a=18.0,
                                 lift_b=12.0, bob=0.06),
                      key(7, lean=20.0, aim=-12.0, swell=0.95, turn=6.0, lift_a=0.0, lift_b=0.0, bob=0.0), key(12)],
    # Dies: the legs give way, the stalk droops to the ground, the plates hang open.
    "Death": [key(0), key(6, "out", lean=-20.0, aim=10.0, open=0.6, swell=1.1),
              key(20, "in", lean=70.0, aim=-40.0, open=0.9, swell=0.75, splay=40.0, bob=-0.22),
              key(26, lean=66.0, splay=38.0, bob=-0.2)],
}

armature.animation_data_create()
actions = {name: bake(name, keys) for name, keys in CLIPS.items()}
print("[Echo] spitter clips:", ", ".join(actions))
if RENDER:
    preview = ec.Previewer((0, 0.1, 0.7), 2.4)
    rows = [(actions["Idle"], (0, 20)), (actions["Move"], (0, 3, 6, 9)), (actions["Aim"], (0, 6, 15, 21)),
            (actions["Fire"], (0, 2, 6, 15)), (actions["Stagger"], (0, 2, 6)), (actions["Stagger_Heavy"], (0, 2, 7)),
            (actions["Death"], (0, 6, 20, 26))]
    preview.sheet(armature, rows, os.path.join(OUT, "spitter_clips.png"), views=((35, 12),))
    preview.turnaround(armature, actions["Idle"], 0, os.path.join(OUT, "spitter_turnaround.png"),
                       ((0, 8), (45, 8), (90, 8), (180, 8), (200, 50)))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "spitter.blend"))
ec.export("Spitter", armature, pieces, actions=actions.values())
