"""Looks at Saltcoast's new land as the game does, and checks that nothing hides the players.

blender -b SaltcoastLand2.blend --python-exit-code 1 -P views.py -- <folder> [only=01,02] [kit=<kit.blend>] [check]
The camera is the campaign's: 29 degrees down, 20.5 m away (18 m south, 11 m up), field of view 40; the views from the brow and the lookout
are lower, as their CameraOverlooks will be. "check" sends a ray from every metre of the ways to that camera and says what stands between.
"""
import sys
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
import bpy, math
import numpy as np
from math import sin, cos, pi, radians
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
from land import *

args = sys.argv[sys.argv.index("--") + 1:]
OUT = Path(args[0]); OUT.mkdir(parents=True, exist_ok=True)
only = [a[5:].split(",") for a in args if a.startswith("only=")]
kit = [a[4:] for a in args if a.startswith("kit=")]
scene = bpy.context.scene
PITCH, BACK, EYE = 29., 20.5, .9
to_blender = lambda x, y, z: V((-x, -z, y))
rail = bpy.data.objects["SC2_Rail"]
rail.hide_render = True

if "check" in args:
    x, z = (a.ravel() for a in np.meshgrid(np.arange(-20, 70, 1.), np.arange(84, 488, 1.)))
    inside, y = walk(x, z)
    on = inside > .5
    x, y, z = x[on], y[on], z[on]
    a = radians(PITCH)
    way = V((0, cos(a), sin(a)))
    trees = {o.name: BVHTree.FromObject(o, bpy.context.evaluated_depsgraph_get()) for o in bpy.data.objects if o.type == "MESH" and o is not rail and "Sea" not in o.name and "Far" not in o.name}
    hidden = {}
    for p in zip(x, y, z):
        at = to_blender(p[0], p[1] + 1.1, p[2])
        for name, tree in trees.items():
            hit = tree.ray_cast(at, way, BACK - 1)
            if hit[0] is not None:
                hidden.setdefault(name, []).append((round(float(p[0])), round(float(p[2]))))
    print(f"CHECK {len(x)} places,", {k: (len(v), v[:: max(1, len(v) // 8)]) for k, v in hidden.items()} or "nothing hides anybody")
    ground = [t for n, t in trees.items() if "Ground" in n]
    off, holes = [], []
    for p in zip(x, y, z):
        hits = [t.ray_cast(to_blender(p[0], p[1] + 1.2, p[2]), V((0, 0, -1)), 3.) for t in ground]
        hits = [h for h in hits if h[0] is not None]
        built = any(in_rect(np.array(p[0]), np.array(p[2]), r) > -.6 for r in BUILT)
        if not hits:
            holes.append((round(float(p[0])), round(float(p[2]))))
        elif not built and abs(max(h[0].z for h in hits) - p[1]) > .12:
            off.append((round(float(p[0])), round(float(p[2]))))
    print("CHECK holes", len(holes), holes[:8], "ground off its height", len(off), off[:8])
    if not only:
        sys.exit()

if kit:
    with bpy.data.libraries.load(kit[0]) as (src, dst):
        dst.objects = src.objects
    for o in dst.objects:
        scene.collection.objects.link(o)

def shade(m, water=False, flat=False):
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    new = nt.nodes.new
    attr, bsdf, end, seen, mix, air, ramp = new("ShaderNodeVertexColor"), new("ShaderNodeBsdfDiffuse"), new("ShaderNodeOutputMaterial"), new("ShaderNodeCameraData"), new("ShaderNodeMixShader"), new("ShaderNodeEmission"), new("ShaderNodeMapRange")
    attr.layer_name = "Shade"
    air.inputs[0].default_value = (*HAZE, 1)
    ramp.inputs[1].default_value, ramp.inputs[2].default_value, ramp.inputs[4].default_value = 60, 520, .62
    nt.links.new(attr.outputs[0], bsdf.inputs[0]); nt.links.new(seen.outputs[1], ramp.inputs[0]); nt.links.new(ramp.outputs[0], mix.inputs[0])
    nt.links.new(bsdf.outputs[0], mix.inputs[1]); nt.links.new(air.outputs[0], mix.inputs[2]); nt.links.new(mix.outputs[0], end.inputs[0])
HAZE = (.4, .62, .84)
painted = bpy.data.materials.new("Preview")
for m in list(bpy.data.materials):
    shade(m)
for o in bpy.data.objects:
    if o.type == "MESH" and not o.data.materials:
        o.data.materials.append(painted)
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy, sun.data.color, sun.data.angle = 3.5, (1, .94, .84), radians(1)
sun.rotation_euler = (radians(42), radians(-8), radians(-40) + pi)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
cam.data.sensor_fit, cam.data.angle, cam.data.clip_end = "VERTICAL", radians(40), 1200
for o in (sun, cam):
    scene.collection.objects.link(o)
scene.camera = cam
scene.world = bpy.data.worlds.new("World")
scene.world.use_nodes = True
sky = scene.world.node_tree.nodes["Background"]
sky.inputs[0].default_value, sky.inputs[1].default_value = (.36, .58, .88, 1), .85
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.eevee.taa_render_samples = 16
scene.view_settings.view_transform = "Standard"
scene.render.image_settings.file_format, scene.render.image_settings.quality = "JPEG", 90
scene.render.resolution_x, scene.render.resolution_y = 1280, 720

# name, where the two players stand (x, z), pitch, distance, how far below the middle of the picture they are (a share of its height)
SHOTS = [("01-start", -12, 92, 29, 20.5, .1), ("02-up-the-downs", 8, 119, 29, 20.5, .1), ("03-before-the-brow", 4, 141, 29, 20.5, .1), ("04-the-front-from-afar", -4, 154, 13, 25, .36), ("05-down-from-the-brow", 8, 174, 29, 20.5, .1), ("06-old-camp", 20, 189, 29, 20.5, .1),
         ("07-muster-ground", 13, 213, 29, 20.5, .1), ("08-first-strip", 13, 228, 29, 20.5, .1), ("09-crossing", 13, 244, 29, 20.5, .1), ("10-gate-green", 13, 266, 29, 20.5, .1), ("11-silent-road", 11, 280, 29, 20.5, .1), ("12-overlook", 10, 297, 16, 24, .22),
         ("13-overlook-plain", 10, 299, 29, 20.5, .1), ("14-market", 11, 322, 29, 20.5, .1), ("15-twin-bells", 12, 349, 31, 24, .08), ("16-yard", 12, 365.5, 31, 24.5, .08), ("17-climb", 9, 383, 29, 20.5, .1), ("18-lookout", 17, 394.5, 11.5, 22, .4),
         ("19-strand", 38, 388, 29, 20.5, .1), ("20-islet", 58, 386, 29, 20.5, .1), ("21-beach", 58, 409, 29, 20.5, .1), ("22-headland", 45, 413.6, 29, 20.5, .1), ("23-terrace", 24.5, 416.5, 29, 20.5, .1), ("24-court", 24.5, 431, 31, 24, .08), ("25-way-out", 25, 452, 29, 20.5, .1),
         ("30-whole-south", 8, 165, 48, 150, 0), ("31-whole-north", 26, 372, 48, 150, 0)]
def ground_height(x, z):
    _, y = walk(np.array([float(x)]), np.array([float(z)]))
    return float(y[0])
for name, x, z, pitch, back, below in SHOTS:
    if only and not any(name.startswith(n) for n in only[0]):
        continue
    y = ground_height(x, z)
    for who, dx, dz in (("P1", -1.3, -.4), ("P2", 1.5, .5)):
        o = bpy.data.objects.get(who)
        if o:
            o.location = to_blender(x + dx, ground_height(x + dx, z + dz), z + dz)
    a = radians(pitch)
    at = to_blender(x, y + EYE, z) + V((0, cos(a), sin(a))) * back
    # The picture is shifted, not turned: the players stand lower in it, and more of the land ahead is seen.
    cam.location = at + V((0, -sin(a), cos(a))) * (2 * below * back * math.tan(radians(20)) * .5 if below > .15 else 0)
    cam.rotation_euler = (radians(90) - a, 0, pi)
    scene.render.filepath = str(OUT / f"{name}.jpg")
    bpy.ops.render.render(write_still=True)
    print("VIEW", name, flush=True)
