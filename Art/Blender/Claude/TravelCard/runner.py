"""The guard in their own colours, inked, for the road between two stages: running (run_00.png ...) and then standing and
breathing (stand_00.png ...), each with a dye for the player's colour (run_dye_00.png ..., see InterfaceKit/dye.py).

  blender -b --python-exit-code 1 -P runner.py [-- dye]      dye: only the dyes, for the pictures that are there

The same eye and frame as build.py's run, so the road pictures and their road.json stay as they are.
"""
import sys
from math import radians, tan
from pathlib import Path

import bpy
from mathutils import Vector as V

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parent / "InterfaceKit"))
import dye

ONLY_DYE = "dye" in sys.argv[sys.argv.index("--"):] if "--" in sys.argv else False
EYE, LOOK = (54, 31, 222), (2, 0, 243)
BELOW, FRAME = .23, 2.36
# action, name, frames, picture width: the standing one is wider, for the sword sticks out
LOOPS = (("Armature|Armature|Sprint_Loop", "run", 10, 256), ("Armature|Armature|Guard_Idle", "stand", 12, 336))


def at(x, y, z):
    return V((-x, -z, y))


def lin(c):
    v = [int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in v) + (1,)


bpy.ops.wm.open_mainfile(filepath=str(ROOT.parent / "EchoGuard" / "EchoGuard.blend"))
scene = bpy.context.scene
for o in list(scene.objects):
    if o.type not in ("ARMATURE", "MESH"):
        bpy.data.objects.remove(o)
rig = next(o for o in scene.objects if o.type == "ARMATURE")
rig.animation_data_create()
for track in rig.animation_data.nla_tracks:
    track.mute = True
for bone in rig.pose.bones:
    bone.matrix_basis.identity()
bpy.context.view_layer.update()
dye.mark_cloth(bpy.data.objects["EchoGuard"])


def material(name, lit):
    """The model's own paint in two or three steps of light; its echo cracks simply shine."""
    m = next(x for x in bpy.data.materials if x.name.startswith(name))
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    new, link = nt.nodes.new, nt.links.new
    out, light = new("ShaderNodeOutputMaterial"), new("ShaderNodeEmission")
    link(light.outputs[0], out.inputs[0])
    if not lit:
        light.inputs[0].default_value = lin("ffe9b8")
        return light
    paint, diffuse, rgb, steps, mix, lift = (new(n) for n in ("ShaderNodeVertexColor", "ShaderNodeBsdfDiffuse", "ShaderNodeShaderToRGB", "ShaderNodeValToRGB", "ShaderNodeMix", "ShaderNodeGamma"))
    paint.layer_name = "Shade"
    ramp = steps.color_ramp
    ramp.interpolation = "EASE"
    ramp.elements[0].position, ramp.elements[0].color = .16, lin("7a7ca6")
    ramp.elements[1].position, ramp.elements[1].color = .50, lin("fff3df")
    mix.data_type, mix.blend_type = "RGBA", "MULTIPLY"
    mix.inputs[0].default_value = 1
    lift.inputs[1].default_value = .72
    link(diffuse.outputs[0], rgb.inputs[0]); link(rgb.outputs[0], steps.inputs[0]); link(steps.outputs[0], mix.inputs[6])
    link(paint.outputs[0], lift.inputs[0]); link(lift.outputs[0], mix.inputs[7]); link(mix.outputs[2], light.inputs[0])
    return dye.mask_material(m)


show = material("EG_painted", True)
glow = material("EG_echo", False)
ink = bpy.data.materials.new("Ink")
ink.use_nodes = True
ink.node_tree.nodes.clear()
line, end = ink.node_tree.nodes.new("ShaderNodeEmission"), ink.node_tree.nodes.new("ShaderNodeOutputMaterial")
line.inputs[0].default_value = lin("1a1220")
ink.node_tree.links.new(line.outputs[0], end.inputs[0])
ink.use_backface_culling = ink.use_backface_culling_shadow = True
for o in (bpy.data.objects["EchoGuard"], bpy.data.objects["Greatsword"]):
    o.data.materials.append(ink)
    m = o.modifiers.new("Ink", "SOLIDIFY")
    m.thickness, m.offset, m.use_flip_normals, m.material_offset, m.use_rim = -.030, -1, True, 5, False

cam, sun = bpy.data.objects.new("Eye", bpy.data.cameras.new("Eye")), bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
cam.data.sensor_fit, cam.data.angle, cam.data.clip_end = "VERTICAL", radians(8), 600
sun.data.energy, sun.data.angle = 3.4, radians(6)
for o in (cam, sun):
    scene.collection.objects.link(o)
scene.camera = cam
view = (at(*LOOK) - at(*EYE)).normalized()
view = V((-view.x, -view.y, view.z))
cam.location = V((0, 0, FRAME / 2 - BELOW)) - view * (FRAME / 2 / tan(radians(4)))
cam.rotation_euler = view.to_track_quat("-Z", "Y").to_euler()
side = view.cross(V((0, 0, 1))).normalized()
sun.rotation_euler = (view * .8 + side * .5 - V((0, 0, .9))).to_track_quat("-Z", "Y").to_euler()
scene.world = bpy.data.worlds.new("World")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.2, .2, .24, 1)
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.eevee.taa_render_samples = 64
scene.render.film_transparent, scene.render.dither_intensity = True, 0
scene.view_settings.view_transform = "Standard"
scene.render.image_settings.color_mode = "RGBA"
for action, name, frames, wide in LOOPS:
    loop = bpy.data.actions[action]
    rig.animation_data.action = loop
    scene.render.resolution_x, scene.render.resolution_y = wide, 256
    first, last = (int(v) for v in loop.frame_range)
    for k in range(frames):
        scene.frame_set(first + round(k * (last - first) / frames))
        picture, mask = ROOT / f"{name}_{k:02}.png", ROOT / "mask.png"
        for path, is_mask in ((picture, False), (mask, True)):
            if ONLY_DYE and not is_mask:
                continue
            show(is_mask)
            glow.inputs[0].default_value = (0, 1, 0, 1) if is_mask else lin("ffe9b8")
            line.inputs[0].default_value = (0, 0, 0, 1) if is_mask else lin("1a1220")
            scene.view_settings.view_transform = "Raw" if is_mask else "Standard"
            scene.render.filepath = str(path)
            bpy.ops.render.render(write_still=True)
        dye.compose(picture, mask, ROOT / f"{name}_dye_{k:02}.png")
        mask.unlink()
print("RUNNER", [(n, f) for _, n, f, _ in LOOPS])
