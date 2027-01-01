"""The guard's own moves as white silhouettes: glyphs.py cuts and arcs the signs of the ability guide out of them.

  blender -b --python-exit-code 1 -P moves.py [-- test <folder>]      writes moves/<clip>_<frame>.png

Seen from the side, all with the same eye.
"""
import sys
from math import atan2, cos, radians, sin
from pathlib import Path

import bpy
from mathutils import Vector as V

ROOT = Path(__file__).resolve().parent
POSES = [("Heavy", 7), ("Dash", 7), ("Lunge", 12), ("Aerial", 11), ("Plunge_Air", 14), ("Slash1", 11),
         ("Jump_Loop", 20), ("Roll", 8), ("Parry", 6), ("Heavy_Charge", 13), ("Finisher", 16), ("Finisher", 12)]
arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
out = Path(arguments[1]) if arguments else ROOT / "moves"
if arguments:
    POSES = [(clip, f) for clip, frames in (("Heavy_Charge", (7, 13)), ("Heavy", (4, 7)), ("Dash", (3, 5, 7, 9)), ("Lunge", (6, 9, 12)), ("Aerial", (5, 8, 11)),
                                            ("Plunge_Air", (6, 14)), ("Plunge_Land", (2, 4)), ("Slash1", (7, 9, 11)), ("Guard_Idle", (1,))) for f in frames]

bpy.ops.wm.open_mainfile(filepath=str(ROOT.parent / "EchoGuard" / "EchoGuard.blend"))
scene = bpy.context.scene
for o in list(scene.objects):
    if o.type not in ("ARMATURE", "MESH"):
        bpy.data.objects.remove(o)
rig = next(o for o in scene.objects if o.type == "ARMATURE")
rig.animation_data_create()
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
cam = bpy.data.objects.new("Eye", bpy.data.cameras.new("Eye"))
cam.data.type, cam.data.ortho_scale = "ORTHO", 3.6
scene.collection.objects.link(cam)
scene.camera = cam
turn = radians(-62)                                 # from the side and a little from the front; glyphs.py mirrors them, so they go to the right
eye = V((sin(turn) * 8, -cos(turn) * 8, 2.4))
cam.location = eye + V((0, 0, .1))
cam.rotation_euler = (V((0, 0, 1.15)) - cam.location).to_track_quat("-Z", "Y").to_euler()
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.render.film_transparent, scene.render.dither_intensity = True, 0
scene.view_settings.view_transform = "Standard"
scene.render.resolution_x = scene.render.resolution_y = 512
scene.render.image_settings.color_mode = "RGBA"
out.mkdir(exist_ok=True, parents=True)
for clip, frame in POSES:
    rig.animation_data.action = bpy.data.actions[f"Armature|Armature|{clip}"]
    scene.frame_set(frame)
    scene.render.filepath = str(out / f"{clip}_{frame:02}.png")
    bpy.ops.render.render(write_still=True)
print("MOVES", len(POSES))
