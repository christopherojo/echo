"""The Customs Machine's own moves for its slam, its spin, its charge and its shield throw. The body, its joints and its first five takes are ChatGPT's (Art/Blender/Saltcoast/CustomsMachine).

blender -b --factory-startup --python build.py
Writes CustomsMachine_Moves.fbx beside the model. Its parts are stiff, so a pose is only how each is turned about its joint, on top of what it hangs on:
  part: (tipped ahead, rolled, turned to its left[, x to its left, y ahead, z up])   degrees and metres
CustomsMachine.cs stretches every part of a take over the time its config gives it; the times below are those of the config today.
"""
import math, sys
from pathlib import Path
import bpy
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.parent / "PlayerMoves"))
from figure import FPS, fresh, load, smooth

FOLDER = HERE.parents[3] / "Assets/Echo/Art/Characters/Saltcoast"
PARENT = {"Body": None, "Leg1": None, "Leg-1": None, "Head": "Body", "Bell": "Body", "Arm1": "Body", "Arm-1": "Body", "Shield": "Arm1"}

# ---- The slam: the plate goes up over its head in both hands, hangs there, and comes down on its face. Lands at 0.78.
UP = {"Body": (-14, 0, 0, 0, -.06, .05), "Arm1": (-108, 0, 0), "Arm-1": (-118, 0, -16), "Shield": (0, 0, 0), "Head": (-14, 0, 0)}
DOWN = {"Body": (40, 0, 0, 0, .16, -.30), "Arm1": (-14, 0, 0), "Arm-1": (-26, 0, -10), "Shield": (44, 0, 0, 0, .10, -.24), "Head": (-22, 0, 0), "Bell": (-34, 0, 0)}
SLAM = [(0, {}), (.16, {"Body": (13, 0, 0, 0, 0, -.13), "Arm1": (8, 0, 0), "Arm-1": (14, 0, 0), "Shield": (-20, 0, 0, 0, 0, .10)}),
        (.46, UP), (.70, {**UP, "Body": (-19, 0, 0, 0, -.10, .07), "Arm1": (-116, 0, 0), "Bell": (16, 0, 0)}),
        (.78, DOWN), (.90, {**DOWN, "Body": (37, 0, 0, 0, .15, -.28), "Bell": (22, 0, 0)}), (1.10, {**DOWN, "Body": (38, 0, 0, 0, .15, -.29), "Bell": (-8, 0, 0)}), (1.55, {})]

# ---- The spin: wound up to its left, the plate behind that hip, the free hand pointing over the other shoulder. Lets go at 0.65, once round until 1.20.
WOUND = {"Body": (4, -8, 64, 0, 0, -.13), "Arm1": (-10, 0, 58), "Shield": (-6, 0, 14, 0, 0, .05), "Arm-1": (-58, 0, 34), "Head": (0, 0, -66)}
FLUNG = {"Body": (12, -10, -22, 0, 0, -.10), "Arm1": (0, 0, 52), "Shield": (-10, 0, 30, 0, 0, .06), "Arm-1": (-22, 0, -66), "Head": (0, 0, 8), "Bell": (-42, 0, 0)}
SPIN = [(0, {}), (.40, WOUND), (.65, {**WOUND, "Body": (5, -10, 76, 0, 0, -.16)}), (.77, FLUNG), (1.10, FLUNG), (1.20, {**FLUNG, "Body": (14, -16, -10, 0, 0, -.06)})]

# ---- The charge: down behind the plate like a ram, the free arm back. Off at 0.65, at a stop at 1.40, upright again at 2.75.
LOW = {"Body": (48, 0, -10, 0, -.30, -.30), "Arm1": (-46, 0, -6), "Shield": (-38, 0, 16, 0, .30, .10), "Arm-1": (96, 0, 0), "Head": (-40, 0, 8), "Leg1": (34, 0, 0, 0, -.16, .13), "Leg-1": (-22, 0, 0, 0, .10, .04)}
RUNS = {**LOW, "Body": (46, 0, -8, 0, .10, -.18), "Bell": (30, 0, 0)}
CHARGE = [(0, {}), (.38, LOW), (.65, {**LOW, "Body": (52, 0, -12, 0, -.38, -.33)}), (.74, RUNS), (1.40, RUNS),
          (1.55, {**RUNS, "Body": (6, 0, 0, 0, -.05, -.20), "Arm1": (-6, 0, 0), "Shield": (4, 0, 6, 0, .10, .06), "Arm-1": (-30, 0, -30), "Leg1": (-20, 0, 0, 0, .10, 0), "Leg-1": (-20, 0, 0, 0, .10, 0), "Bell": (-44, 0, 0)}),
          (1.95, {"Body": (14, 0, 0, 0, 0, -.12), "Shield": (-10, 0, 0, 0, 0, .06), "Bell": (18, 0, 0)}), (2.75, {})]

# ---- The throw: the plate far back over its shoulder, the free arm straight at whoever it is meant for. Lets go at 0.60; from 0.90 an empty hand, waiting.
AIMED = {"Body": (-12, 0, 40, 0, -.10, -.02), "Arm1": (-160, 0, 0), "Shield": (0, 0, 0), "Arm-1": (-42, 0, -40, -.13, .16), "Head": (8, 0, -40)}
HURLED = {"Body": (30, 0, -34, 0, .22, -.20), "Arm1": (-30, 0, -14), "Arm-1": (50, 0, 0), "Head": (-24, 0, 30), "Bell": (-36, 0, 0)}
EMPTY = {"Body": (8, 0, -12, 0, .06, -.10), "Arm1": (-38, 0, 8), "Arm-1": (-6, 0, 0), "Head": (-6, 0, 10)}
THROW = [(0, {}), (.15, {"Body": (4, 0, 34, 0, -.04, -.10), "Arm1": (-52, 0, 62), "Arm-1": (-34, 0, -34), "Head": (0, 0, -34)}), (.33, AIMED), (.60, {**AIMED, "Body": (-18, 0, 46, 0, -.16, -.04), "Arm1": (-168, 0, 0), "Arm-1": (-36, 0, -46, -.17, .19), "Head": (12, 0, -46)}),
         (.70, HURLED), (.78, HURLED), (.95, EMPTY)]


def between(keys, t):
    for (a, one), (b, two) in zip(keys, keys[1:]):
        if t <= b + 1e-6:
            u = smooth((t - a) / (b - a))
            return {part: tuple(x + (y - x) * u for x, y in zip(full(one, part), full(two, part))) for part in PARENT}


def full(pose, part):
    return (tuple(pose.get(part, ())) + (0,) * 6)[:6]


def steps(t):
    """Short hard steps while it runs."""
    a = math.tau * (t - .65) / .25
    return {"Leg1": (30 * math.sin(a), 0, 0, 0, 0, .12 * abs(math.sin(a)) + .07 * max(0, math.cos(a))), "Leg-1": (-30 * math.sin(a), 0, 0, 0, 0, .12 * abs(math.sin(a)) + .07 * max(0, -math.cos(a)))}


fresh()
arm = next(o for o in load(FOLDER / "CustomsMachine.fbx") if o.type == "ARMATURE")
mesh = next(o for o in bpy.data.objects if o.type == "MESH")
for action in list(bpy.data.actions):
    bpy.data.actions.remove(action)
arm.animation_data_create()
rest = {part: arm.matrix_world @ arm.data.bones[part].matrix_local for part in PARENT}


def put(pose):
    moved = {}
    for part, above in PARENT.items():
        ahead, roll, left, x, y, z = pose[part]
        joint = Matrix.Translation(rest[part].translation)
        turn = Matrix.Rotation(math.radians(left), 4, "Z") @ Matrix.Rotation(math.radians(ahead), 4, "X") @ Matrix.Rotation(math.radians(roll), 4, "Y")
        moved[part] = (moved[above] if above else Matrix()) @ Matrix.Translation((x, -y, z)) @ joint @ turn @ joint.inverted()
        bone = arm.pose.bones[part]
        bone.rotation_mode = "QUATERNION"
        bone.matrix = arm.matrix_world.inverted() @ moved[part] @ rest[part]
        bpy.context.view_layer.update()
    # The plate never cuts into the ground: the hand gives.
    under = .02 - lowest(.02).get("Shield", .02)
    if under > .001:
        bone = arm.pose.bones["Shield"]
        bone.matrix = arm.matrix_world.inverted() @ Matrix.Translation((0, 0, under)) @ arm.matrix_world @ bone.matrix
        bpy.context.view_layer.update()


def lowest(floor=-.03):
    seen = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
    groups = {g.index: g.name for g in mesh.vertex_groups}
    low = {}
    for v, own in zip(seen.data.vertices, mesh.data.vertices):
        part = groups[own.groups[0].group]
        low[part] = min(low.get(part, 9), (seen.matrix_world @ v.co).z)
    return {part: z for part, z in low.items() if z < floor}


for name, keys in (("Slam", SLAM), ("Spin", SPIN), ("Charge", CHARGE), ("Throw", THROW)):
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    arm.animation_data.action = action
    for frame in range(round(keys[-1][0] * FPS) + 1):
        t = min(frame / FPS, keys[-1][0])
        pose = between(keys, t)
        if name == "Charge" and .70 < t < 1.38:
            pose.update(steps(t))
        put(pose)
        for part in PARENT:
            bone = arm.pose.bones[part]
            bone.keyframe_insert("location", frame=frame)
            bone.keyframe_insert("rotation_quaternion", frame=frame)
        if frame % 4 == 0 and lowest():
            print("CLIP", name, round(t, 2), "in the ground", {part: round(z, 2) for part, z in lowest().items()})

for bone in arm.pose.bones:
    bone.matrix_basis = Matrix()
bpy.ops.object.select_all(action="DESELECT")
arm.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=str(FOLDER / "CustomsMachine_Moves.fbx"), use_selection=True, object_types={"ARMATURE"}, apply_scale_options="FBX_SCALE_UNITS", add_leaf_bones=False,
                         bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_simplify_factor=0)
print("WROTE", FOLDER / "CustomsMachine_Moves.fbx")
