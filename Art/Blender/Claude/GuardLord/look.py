"""Pictures of an exported Guard-lord with the game's light: two bands, ink outline, the court's pale stone.

Blender 4.2, background:  blender -b --python-exit-code 1 -P look.py -- <model.fbx> <folder> [only=front,side,...] [frames=Reap:24:30,...]
Reads the FBX, not the source, so that what is seen is what the game gets. Writes one picture a view and Sheet.png with all of them.
"""
import bpy, sys
import numpy as np
from math import radians, sin, cos, pi
from pathlib import Path
from mathutils import Vector as V

args = sys.argv[sys.argv.index("--") + 1:]
SOURCE, OUT = Path(args[0]), Path(args[1])
ONLY = next((a[5:].split(",") for a in args if a.startswith("only=")), None)
OUT.mkdir(parents=True, exist_ok=True)
lin = lambda h: tuple(((int(h[i:i + 2], 16) / 255 + .055) / 1.055) ** 2.4 for i in (0, 2, 4))
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = 30
bpy.ops.import_scene.fbx(filepath=str(SOURCE), anim_offset=0, colors_type="LINEAR")
rig = next(o for o in scene.objects if o.type == "ARMATURE")
meshes = [o for o in scene.objects if o.type == "MESH"]
FLAT = dict(bark="4c3330", brass="dca956", bright="ffe097", bronze="905a33", chalk="c3ada4", ink="48384c", lime="f4d8ac", navy="2b4a86", pearl="efe2cd", skin="ad6d47", turquoise="238e99", wood="744636", vein="d3a1ff")

def nodes(m):
    m.use_nodes = True
    m.node_tree.nodes.clear()
    end, out = m.node_tree.nodes.new("ShaderNodeOutputMaterial"), m.node_tree.nodes.new("ShaderNodeEmission")
    m.node_tree.links.new(out.outputs[0], end.inputs[0])
    return m.node_tree, out

def toon(m, colour=None, shadow=(.612, .571, .714)):
    nt, out = nodes(m)
    diffuse, rgb, ramp, mult = (nt.nodes.new(n) for n in ("ShaderNodeBsdfDiffuse", "ShaderNodeShaderToRGB", "ShaderNodeValToRGB", "ShaderNodeMix"))
    ramp.color_ramp.interpolation = "CONSTANT"
    ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (*shadow, 1), (1, 1, 1, 1)
    ramp.color_ramp.elements[1].position = .18
    mult.data_type, mult.blend_type = "RGBA", "MULTIPLY"
    mult.inputs[0].default_value = 1
    if colour:
        mult.inputs[7].default_value = (*lin(colour), 1)
    else:
        paint = nt.nodes.new("ShaderNodeVertexColor")
        nt.links.new(paint.outputs[0], mult.inputs[7])
    for a, b in ((diffuse.outputs[0], rgb.inputs[0]), (rgb.outputs[0], ramp.inputs[0]), (ramp.outputs[0], mult.inputs[6]), (mult.outputs[2], out.inputs[0])):
        nt.links.new(a, b)

ink = bpy.data.materials.new("Ink")
nodes(ink)[1].inputs[0].default_value = (*lin("211721"), 1)
ink.use_backface_culling = True
for o in meshes:
    for m in o.data.materials:
        key = m.name.split(".")[0].replace("TL_", "")
        toon(m, FLAT.get(key))
        m.use_backface_culling = True
    while len(o.data.materials) < 16:
        o.data.materials.append(ink)
    for slot in range(16):
        if o.data.materials[slot] is None:
            o.data.materials[slot] = ink
    m = o.modifiers.new("Ink", "SOLIDIFY")
    m.thickness, m.offset, m.use_flip_normals, m.use_rim, m.material_offset = -.008, -1, True, False, 15

bpy.ops.mesh.primitive_plane_add(size=600)
floor = bpy.context.object
stone = bpy.data.materials.new("Stone")
toon(stone, "d8bba6")
floor.data.materials.append(stone)
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy, sun.data.angle = 3.14, 0
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
for o in (sun, cam):
    scene.collection.objects.link(o)
scene.camera = cam
scene.world = bpy.data.worlds.new("World")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[0].default_value = (*lin("b9aeb8"), 1)
scene.world.node_tree.nodes["Background"].inputs[1].default_value = .0
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.eevee.taa_render_samples = 16
scene.view_settings.view_transform = "Standard"

def shot(name, take, frame, yaw, lift, scale=None, focus=(0, 0, 1.05), size=(640, 760), fov=40., back=25.):
    """yaw: how far round from her front, to her left. scale: metres of picture height, or the game's lens at a distance of back."""
    act = next(a for a in bpy.data.actions if a.name.split("|")[-1] == take)
    rig.animation_data.action = act
    scene.frame_set(int(act.frame_range[0]) + frame - 1)
    a, b = radians(yaw), radians(lift)
    d = V((sin(a) * cos(b), -cos(a) * cos(b), sin(b)))
    cam.data.type = "ORTHO" if scale else "PERSP"
    cam.location = V(focus) + d * (12 if scale else back)
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    if scale:
        cam.data.ortho_scale = scale * max(1, size[0] / size[1])
    else:
        cam.data.sensor_fit, cam.data.angle = "VERTICAL", radians(fov)
    s = V((sin(a - .75), -cos(a - .75), 1.15)).normalized()
    sun.rotation_euler = (-s).to_track_quat("-Z", "Y").to_euler()
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = str(OUT / f"{name}.png")
    bpy.ops.render.render(write_still=True)

VIEWS = dict(
    front=("Guard", 1, 0, 6, 2.6), side=("Guard", 1, 90, 6, 2.6), back=("Guard", 1, 180, 6, 2.6), quarter=("Guard", 1, 38, 14, 2.6),
    lunge=("Lunge", 22, 55, 33, 4.2, (0, -.9, .9)), reap=("Reap", 20, 25, 33, 4.2, (0, -.3, .9)), leap=("Leap", 27, 40, 33, 4.2, (0, -.1, 1.5)), call=("Call", 47, 20, 33, 4.2, (0, -.3, 1.4)),
    dash=("Dash", 30, 70, 33, 4.2), walk=("Walk", 6, 40, 33, 3.4), disarm=("Disarm", 54, 30, 33, 3.4), stagger=("BellBreak", 16, 30, 33, 3.4),
    face=("Guard", 1, 12, 8, .62, None), face_side=("Guard", 1, 70, 8, .62, None), head_top=("Guard", 1, 25, 40, .9, None), chest=("Guard", 1, 0, 14, 1.1, (0, 0, 1.35)),
    game=("Guard", 1, 25, 33, None), game_reap=("Reap", 20, 25, 33, None), game_lunge=("Lunge", 22, 55, 33, None), game_dash=("Dash", 30, 70, 33, None))
for a in args:
    # frames=Reap:24:30,Dash:21:200  a take, a frame and how far round she is seen from
    if a.startswith("frames="):
        ONLY = []
        for k in a[7:].split(","):
            take, frame, yaw = k.split(":")
            VIEWS[f"{take}{int(frame):02d}_{yaw}"] = (take, int(frame), int(yaw), 25, 3.8, (0, -.2, 1.))
            ONLY.append(f"{take}{int(frame):02d}_{yaw}")
for name, v in VIEWS.items():
    if ONLY and name not in ONLY:
        continue
    focus = (0, 0, 1.05) if len(v) < 6 else v[5]
    if focus is None:
        act = next(a for a in bpy.data.actions if a.name.split("|")[-1] == v[0])
        rig.animation_data.action = act
        scene.frame_set(int(act.frame_range[0]))
        focus = rig.matrix_world @ rig.pose.bones["Head"].matrix.translation + V((0, 0, .13))
    shot(name, *v[:4], scale=v[4], focus=focus, size=(1920, 1080) if name.startswith("game") else (640, 760))

def crop(name, wide=400, high=300, times=2):
    """The middle of a picture at the game's size, every pixel as large as times pixels."""
    im = bpy.data.images.load(str(OUT / f"{name}.png"), check_existing=False)
    w, h = im.size
    px = np.empty(w * h * 4, dtype=np.float32)
    im.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)[(h - high) // 2:(h + high) // 2, (w - wide) // 2:(w + wide) // 2].repeat(times, 0).repeat(times, 1)
    im = bpy.data.images.new(name + "x", wide * times, high * times)
    im.pixels.foreach_set(px.ravel())
    im.filepath_raw, im.file_format = str(OUT / f"{name}x.png"), "PNG"
    im.save()
def sheet(names, columns, file):
    """Pictures side by side, as they are."""
    rows, row = [], []
    for n in names:
        if not (OUT / f"{n}.png").exists():
            continue
        im = bpy.data.images.load(str(OUT / f"{n}.png"), check_existing=False)
        px = np.empty(im.size[0] * im.size[1] * 4, dtype=np.float32)
        im.pixels.foreach_get(px)
        row.append(px.reshape(im.size[1], im.size[0], 4))
        if len(row) == columns:
            rows.append(np.concatenate(row, 1))
            row = []
    if row:
        rows.append(np.concatenate(row + [np.ones_like(row[0])] * (columns - len(row)), 1))
    if rows:
        whole = np.concatenate(rows[::-1], 0)
        im = bpy.data.images.new(file, whole.shape[1], whole.shape[0])
        im.pixels.foreach_set(whole.astype(np.float32).ravel())
        im.filepath_raw, im.file_format = str(OUT / f"{file}.png"), "PNG"
        im.save()
for name in VIEWS:
    if name.startswith("game") and (not ONLY or name in ONLY):
        crop(name)
sheet(("gamex", "game_reapx", "game_lungex", "game_dashx"), 2, "Game")
if any(a.startswith("frames=") for a in args):
    sheet(ONLY, 4, "Frames")
if not ONLY:
    sheet(("front", "side", "back", "quarter", "lunge", "reap", "leap", "call"), 4, "Sheet")
    sheet(("dash", "walk", "disarm", "stagger", "face", "face_side", "head_top", "chest"), 4, "Sheet2")
