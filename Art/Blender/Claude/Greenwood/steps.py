"""Walking takes for the woodcutter's echo, on the rig of Art/Blender/Greenwood/Cutter (which only stands).

Blender 4.2, background:  blender -b --factory-startup --python-exit-code 1 -P steps.py
Writes FBX/CutterSteps.fbx: the same seventeen bones without a mesh. The arms and the axe are posed as in the kit's
"rest"; the legs take the steps. Each take is a loop, and moves nothing itself: the game moves him, and plays the take
faster or slower to match. At the speeds in TAKES (m/s; WoodcutterConfig has them too) the feet don't slide.
"""
import bpy, json, math
from math import pi, sin, cos
from pathlib import Path
from mathutils import Vector as V, Matrix

ROOT = Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system, scene.render.fps = "METRIC", 30
BONES = [("Root", None), ("Hip", "Root"), ("Torso", "Root"), ("Head", "Root")]
for i in ("-1", "1"):
    BONES += [(n + i, "Root") for n in ("Boot", "Thigh", "Shin", "Upper", "Lower", "Hand")]
BONES.append(("Axe", "Root"))
rig = bpy.data.objects.new("CutterRig", bpy.data.armatures.new("CutterRig"))
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
rig.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
for name, parent in BONES:
    b = rig.data.edit_bones.new(name)
    b.head, b.tail = (0, 0, 0), (0, .15, 0)
    if parent:
        b.parent = rig.data.edit_bones[parent]
bpy.ops.object.mode_set(mode="OBJECT")
rig.animation_data_create()

turn_z, turn_x = lambda t: Matrix.Rotation(t, 3, "Z"), lambda t: Matrix.Rotation(t, 3, "X")
def put(name, at, turn=Matrix.Identity(3), stretch=1.):
    b = rig.pose.bones[name]
    b.rotation_mode = "QUATERNION"
    q = turn.to_quaternion()
    if q.dot(b.rotation_quaternion) < 0:
        q.negate()
    b.rotation_quaternion, b.location, b.scale = q, at, (1, 1, stretch)
    for path in ("location", "rotation_quaternion", "scale"):
        b.keyframe_insert(data_path=path, frame=frame)
def limb(a, b, pole, l1, l2, upper, lower):
    d = (b - a).length
    v = (b - a) / d
    along = (d * d + l1 * l1 - l2 * l2) / (2 * d)
    joint = a + v * along + (pole - v * pole.dot(v)).normalized() * max(0, l1 * l1 - along ** 2) ** .5
    for p, q, n, l in ((a, joint, upper, l1), (joint, b, lower, l2)):
        put(n, p, V((0, 0, -1)).rotation_difference(q - p).to_matrix(), (q - p).length / l)

# He faces Blender's -Y; his left is +X, which is the game's -X.
FRAMES, FPS = 24, 30
TAKES = {"Stalk": (V((0, -1, 0)), 2.4), "Back": (V((0, 1, 0)), 1.7), "StepLeft": (V((1, 0, 0)), 1.7), "StepRight": (V((-1, 0, 0)), 1.7)}
longest = 0
for name, (way, speed) in TAKES.items():
    action = bpy.data.actions.new(name)
    action.use_fake_user, rig.animation_data.action = True, action
    reach = speed * FRAMES / FPS / 4   # half of what a foot travels on the ground
    for frame in range(1, FRAMES + 2):
        t = (frame - 1) / FRAMES
        # The kit's rest: height, lean, torso angle, lift, axe's yaw against the body, how far the grip is.
        bob, sway = .022 * cos(4 * pi * t), sin(2 * pi * t)
        height, lean, twist, lift, angle, grip = .925 + bob, .17, -.16 + .1 * sway * abs(way.y), .27 + .03 * cos(4 * pi * t + .6), -.7, .325
        hip = V((.03 * sway * abs(way.y), -.24 * lean, height))
        body = turn_z(twist) @ turn_x(lean)
        chest = hip + V((0, 0, .074))
        put("Hip", hip, turn_z(.46 * twist))
        put("Torso", chest, body)
        put("Head", chest + body @ V((0, 0, .54)), turn_z(-.2 * twist) @ turn_x(.3 * lean))
        handle = chest + body @ V((0, -grip, .24))
        hold = turn_z(twist + angle) @ turn_x(-lift)
        put("Axe", handle, hold)
        for i in (-1, 1):
            side = str(i)
            p = (t + (.5 if i > 0 else 0)) % 1
            if p < .5:
                along, up = reach * (1 - 4 * p), 0
            else:
                u = (p - .5) * 2
                along, up = reach * (2 * u * u * (3 - 2 * u) - 1), .17 * sin(pi * u)
            foot = V((i * (.21 if way.x == 0 else .27), -i * .06, 0)) + way * along + V((0, 0, up))
            toes = .32 * sin(2 * pi * p) * up / .17 * abs(way.y)
            put("Boot" + side, foot, turn_z(i * .16) @ turn_x(toes))
            hipside, ankle = hip + V((i * .134, 0, 0)), foot + V((0, 0, .153))
            longest = max(longest, (ankle - hipside).length)
            limb(hipside, ankle, V((i * .4, -1, 0)), .52, .5, "Thigh" + side, "Shin" + side)
            hand, shoulder = handle + hold @ V((0, i * .147, 0)), chest + body @ V((i * .258, 0, .376))
            limb(shoulder, hand, V((i * .82, .24, -.92)), .35, .33, "Upper" + side, "Lower" + side)
            put("Hand" + side, hand, hold)
assert longest < 1.02, f"legs too short for these steps: {longest}"
scene.frame_set(1)
(ROOT / "FBX").mkdir(exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(ROOT / "FBX" / "CutterSteps.fbx"), use_selection=True, object_types={"ARMATURE"}, apply_scale_options="FBX_SCALE_UNITS",
                         add_leaf_bones=False, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_simplify_factor=0)
print("STEPS", {n: s for n, (_, s) in TAKES.items()}, f"longest leg {longest:.3f} of 1.02 m")
