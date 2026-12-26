"""
The picture between the mill and the War Front: the real mill, field, cliffs and lighthouse from the air, painted over with
a Kuwahara filter, and the guard's sprint as white silhouettes to run along the road.

Old: road.png and road.json here are made by build_roads.py now ("WarFront", with the new lands), and the runner by runner.py.
Running this file would put the first picture back.

  blender -b -P build.py            writes road.png, road.json (where the road runs in the picture) and run_00.png ...
  blender -b -P build.py -- draft   a quick small picture only
"""
import json
import sys
from math import radians, tan
from pathlib import Path

import bpy
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Vector as V

ROOT = Path(__file__).resolve().parent
DRAFT = "draft" in sys.argv
EYE, LOOK, FOV = (54, 31, 222), (2, 0, 243), 43            # the game's axes: x east, y up, z north
ROAD = [(13, 223), (13, 229), (13, 235), (13, 241), (13, 246)]  # out from behind the last blossom tree, into the front
FIGURE = 3.4                                                # silhouettes this tall (m): larger than life, or they vanish
BELOW, FRAME, TALL = .23, 2.36, 1.85                        # the runner's own frame (m): under the feet, whole, the guard


def at(x, y, z):
    return V((-x, -z, y))


def lin(c):
    c = [int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in c)


GRASS = V(lin("7d9c36"))


def aim(cam, eye, look):
    cam.location = eye
    cam.rotation_euler = (look - eye).to_track_quat("-Z", "Y").to_euler()


def camera(fov):
    cam = bpy.data.objects.new("Eye", bpy.data.cameras.new("Eye"))
    cam.data.sensor_fit, cam.data.angle, cam.data.clip_end = "VERTICAL", radians(fov), 600
    bpy.context.scene.collection.objects.link(cam)
    bpy.context.scene.camera = cam
    return cam


# ---- the road from the air ---------------------------------------------------------------------------------------------
bpy.ops.wm.open_mainfile(filepath=str(ROOT.parent / "WarFront" / "WarFront.blend"))
with bpy.data.libraries.load(str(ROOT.parent / "MillCourt" / "MillCourt.blend")) as (source, wanted):
    wanted.objects = list(source.objects)
scene = bpy.context.scene
for o in wanted.objects:
    scene.collection.objects.link(o)
    o.location = V(o.location) + at(13, 0, 208)
for o in wanted.objects:
    # The orchard's shaded hills are mixed for its lilac light; out here in the sun they take the field's green.
    if o.name.split(".")[0] in ("MC_Court", "MC_Meadow"):
        paint, mesh = o.data.color_attributes["Shade"], o.data
        for face in mesh.polygons:
            if face.normal.z > .45 and face.center.xy.length > 11.2:
                for k in face.loop_indices:
                    c = V(paint.data[k].color[:3])
                    paint.data[k].color = (*c.lerp(GRASS * (.6 + c.length), .85), 1)
for m in bpy.data.materials:
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    attr, bsdf, end = (nt.nodes.new(n) for n in ("ShaderNodeVertexColor", "ShaderNodeBsdfDiffuse", "ShaderNodeOutputMaterial"))
    attr.layer_name = "Shade"
    nt.links.new(bsdf.outputs[0], end.inputs[0])
    if "sea" in m.name or "water" in m.name:
        split, ramp = nt.nodes.new("ShaderNodeSeparateColor"), nt.nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (*lin("2b8fa3"), 1), (1, 1, 1, 1)
        ramp.color_ramp.elements[1].position = .9
        nt.links.new(attr.outputs[0], split.inputs[0]); nt.links.new(split.outputs[0], ramp.inputs[0]); nt.links.new(ramp.outputs[0], bsdf.inputs[0])
    else:
        nt.links.new(attr.outputs[0], bsdf.inputs[0])
# Open water to the horizon instead of the level's own patch of sea.
bpy.data.objects.remove(bpy.data.objects["WF_Sea"])
bpy.ops.mesh.primitive_plane_add(size=1200, location=at(-300, -14, 300))
deep = bpy.data.materials.new("Deep")
deep.use_nodes = True
deep.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*lin("2b8fa3"), 1)
deep.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 1
bpy.context.object.data.materials.append(deep)
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy, sun.data.color, sun.data.angle = 3.4, (1, .88, .72), radians(3)
sun.rotation_euler = (radians(48), radians(-8), radians(-60))
scene.collection.objects.link(sun)
cam = camera(FOV)
aim(cam, at(*EYE), at(*LOOK))
scene.world = bpy.data.worlds.new("World")
scene.world.use_nodes = True
back = scene.world.node_tree.nodes["Background"]
back.inputs[0].default_value, back.inputs[1].default_value = (*lin("b9c6ea"), 1), .8
scene.world.mist_settings.start, scene.world.mist_settings.depth = 62, 130
scene.view_layers[0].use_pass_mist = True
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.view_settings.view_transform = "Standard"
scene.render.resolution_x, scene.render.resolution_y = (960, 540) if DRAFT else (1920, 1080)

scene.use_nodes = True
nt = scene.node_tree
nt.nodes.clear()
layers, haze, air, brush, out = (nt.nodes.new(n) for n in ("CompositorNodeRLayers", "CompositorNodeMixRGB", "CompositorNodeMath", "CompositorNodeKuwahara", "CompositorNodeComposite"))
air.operation = "MULTIPLY"
air.inputs[1].default_value = .8
haze.inputs[2].default_value = (*lin("e6d9ea"), 1)
brush.variation = "ANISOTROPIC"
brush.inputs["Size"].default_value = 4 if DRAFT else 7
nt.links.new(layers.outputs["Mist"], air.inputs[0])
nt.links.new(air.outputs[0], haze.inputs[0])
nt.links.new(layers.outputs["Image"], haze.inputs[1])
nt.links.new(haze.outputs[0], brush.inputs["Image"])
nt.links.new(brush.outputs[0], out.inputs[0])
scene.render.filepath = str(Path(sys.argv[-1]) / "road.png" if DRAFT else ROOT / "road.png")
bpy.ops.render.render(write_still=True)

points = []
for x, z in ROAD:
    foot, head = (world_to_camera_view(scene, cam, at(x, y, z)) for y in (0, FIGURE))
    whole = (head.y - foot.y) * FRAME / TALL
    points.append(dict(x=round(foot.x, 4), y=round(foot.y - whole * BELOW / FRAME, 4), z=round(whole, 4)))
print("ROAD", points)
if DRAFT:
    sys.exit(0)
(ROOT / "road.json").write_text(json.dumps(dict(path=points), indent=1), encoding="utf-8")

# ---- the runner --------------------------------------------------------------------------------------------------------------
bpy.ops.wm.open_mainfile(filepath=str(ROOT.parent / "EchoGuard" / "EchoGuard.blend"))
scene = bpy.context.scene
for o in list(scene.objects):
    if o.type not in ("ARMATURE", "MESH"):
        bpy.data.objects.remove(o)
rig = next(o for o in scene.objects if o.type == "ARMATURE")
run = bpy.data.actions["Armature|Armature|Sprint_Loop"]
rig.animation_data_create()
rig.animation_data.action = run
for track in rig.animation_data.nla_tracks:
    track.mute = True
white = bpy.data.materials.new("White")
white.use_nodes = True
white.node_tree.nodes.clear()
glow, end = white.node_tree.nodes.new("ShaderNodeEmission"), white.node_tree.nodes.new("ShaderNodeOutputMaterial")
white.node_tree.links.new(glow.outputs[0], end.inputs[0])
for o in scene.objects:
    if o.type == "MESH":
        o.data.materials.clear()
        o.data.materials.append(white)
        o.hide_render = False
# The guard is modelled facing Blender +Y, south on the road: the picture's view, turned half round.
cam = camera(8)
view = (at(*LOOK) - at(*EYE)).normalized()
view = V((-view.x, -view.y, view.z))
middle = V((0, 0, FRAME / 2 - BELOW))
aim(cam, middle - view * (FRAME / 2 / tan(radians(4))), middle)
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.render.film_transparent = True
scene.view_settings.view_transform = "Standard"
scene.render.resolution_x = scene.render.resolution_y = 256
scene.render.image_settings.color_mode = "RGBA"
first, last = (int(v) for v in run.frame_range)
FRAMES = 10
for k in range(FRAMES):
    scene.frame_set(first + round(k * (last - first) / FRAMES))
    scene.render.filepath = str(ROOT / f"run_{k:02}.png")
    bpy.ops.render.render(write_still=True)
print("RUNNER", FRAMES, "of", last - first)
