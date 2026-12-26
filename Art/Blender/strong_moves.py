"""The guard's two strong moves alone (Lunge and Plunge_Land from sword_swings.py), so that changing them leaves every other clip as it is.

blender -b <echo_guard.blend> --python-exit-code 1 -P Art/Blender/strong_moves.py
Writes Assets/Echo/Art/Characters/EchoGuard/EchoGuard_Strong.fbx; CharacterBuilder takes a clip there over one of the same name in EchoGuard_Animations.fbx.
"""
import os, sys
import bpy
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import sword_swings as sw

arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
idle = next(a for a in bpy.data.actions if a.name.endswith("Sword_Idle"))
sw.SWINGS = {name: sw.SWINGS[name] for name in ("Lunge", "Plunge_Land")}
arm.animation_data_create()
old = {name: bpy.data.actions.get(name) for name in sw.SWINGS}
for name, action in old.items():
    if action:
        action.name = name + "_before"
baked = sw.build_swings(arm, idle)
for action in list(bpy.data.actions):
    if action not in baked.values():
        bpy.data.actions.remove(action)
bpy.context.scene.render.fps = sw.FPS
bpy.ops.object.select_all(action="DESELECT")
arm.hide_set(False); arm.hide_viewport = False
arm.select_set(True)
bpy.context.view_layer.objects.active = arm
out = os.path.join(HERE, "../../Assets/Echo/Art/Characters/EchoGuard/EchoGuard_Strong.fbx")
bpy.ops.export_scene.fbx(filepath=os.path.normpath(out), use_selection=True,
                         object_types={"ARMATURE"}, apply_scale_options="FBX_SCALE_ALL", add_leaf_bones=False,
                         bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                         bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
                         use_armature_deform_only=False, primary_bone_axis="Y", secondary_bone_axis="X")
print("[Echo] strong moves:", {a.name: tuple(a.frame_range) for a in bpy.data.actions}, len(arm.pose.bones), "bones")
