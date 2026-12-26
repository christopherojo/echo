"""Looks at Awakening's land as the game does, and checks that nothing hides the players.

blender -b AwakeningLand.blend --python-exit-code 1 -P views.py -- <folder> [only=01,02] [check] [small]
The camera is the campaign's: 29 degrees down, 20.5 m away (18 m south, 10 m up), field of view 40. Light, shade and haze follow Echo/Toon
and AtmosphereBuilder.Apply() as they are written; bloom and the vignette are left out. "check" sends a ray from every metre of the ways to that
camera and counts what stands between.
"""
import sys
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
import json
import bpy
import numpy as np
from math import sin, cos, pi, radians
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree
from land import *

args = sys.argv[sys.argv.index("--") + 1:]
OUT = Path(args[0]); OUT.mkdir(parents=True, exist_ok=True)
only = [a[5:].split(",") for a in args if a.startswith("only=")]
scene = bpy.context.scene
to_blender = lambda x, y, z: V((-x, -z, y))
lin = lambda h: [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))]
PITCH, BACK = 29., 20.5

# The mill court as it is, for how the two meet.
COURT = ROOT.parent / "MillCourt"
placed = json.loads((COURT / "placement.json").read_text(encoding="utf-8"))
def bring(name, x, y, z, yaw=0., scale=1.):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(COURT / "FBX" / f"{name}.fbx"), colors_type="LINEAR")
    for o in [o for o in bpy.data.objects if o not in before]:
        turned = Matrix.Rotation(-radians(yaw), 3, "Z") @ o.rotation_euler.to_matrix()
        o.location, o.scale = to_blender(x, y, z), o.scale * scale
        o.rotation_mode, o.rotation_euler = "XYZ", turned.to_euler()
cx, cy, cz = placed["centre"]
for n in ("MC_Court", "MC_Plants", "MC_Water"):                          # its path and meadow give way to the new land
    bring(n, cx, cy, cz)
w = placed["wheel"]; bring("MC_Wheel", cx + w["x"], cy + w["y"], cz + w["z"], w["yaw"], w["scale"])
for t in placed["trees"][:5] + placed["trees"][6:]:                    # the sixth would stand before the climb
    bring("MC_Blossom", cx + t["x"], cy + t["y"], cz + t["z"], t["yaw"], t["scale"])
bpy.context.view_layer.update()

if "check" in args:
    x, z = (a.ravel() for a in np.meshgrid(np.arange(-24, 40, 1.), np.arange(-14, 262, 1.)))
    inside, y = on_land(x, z)
    on = inside > .5
    x, y, z = x[on], y[on], z[on]
    a = radians(PITCH)
    way = V((0, cos(a), sin(a))).normalized()
    groups = {}
    for o in bpy.data.objects:
        if o.type == "MESH" and not any(k in o.name for k in ("Rail", "Sky", "Water", "Falls", "Cloud", "Glow", "Far")):
            groups.setdefault(o.name.split("_")[1], []).append(o)
    print("[check]", len(x), "square metres of way")
    for name, those in sorted(groups.items()):
        hidden = set()
        for o in those:
            m = o.matrix_world
            tree = BVHTree.FromPolygons([m @ v.co for v in o.data.vertices], [p.vertices for p in o.data.polygons])
            for px, py, pz in zip(x, y, z):
                if tree.ray_cast(to_blender(px, py + 1., pz), way, BACK)[0]:
                    hidden.add((int(px), int(pz)))
        if hidden:
            h = np.array(sorted(hidden))
            rows = {}
            for px, pz in hidden:
                rows.setdefault(pz // 10 * 10, []).append(px)
            print("[check] %-12s hides %3d:" % (name, len(h)), {k: (len(v), min(v), max(v)) for k, v in sorted(rows.items())})

# ---- light and paint, as Echo/Toon does it ----------------------------------------------------------------------------------------------------

SUNWARD = to_blender(-.55, .67, -.5).normalized()                       # AwakeningLook: Euler(42, 48, 0)
HAZE = [((.60, .49, .76)[i]) for i in range(3)]
linear = lambda c: [v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in c]
hazes = []
class Nodes:
    def __init__(self, m):
        m.use_nodes = True
        self.tree = m.node_tree
        self.tree.nodes.clear()
        self.end = self.new("OutputMaterial")
    def new(self, kind, **inputs):
        n = self.tree.nodes.new("ShaderNode" + kind)
        for k, v in inputs.items():
            n.inputs[int(k[1:])].default_value = v
        return n
    def link(self, a, b, i=0, o=0):
        self.tree.links.new(a.outputs[o], b.inputs[i])
        return b
def mixed(n, a, b, by, kind="MIX", o=(0, 0)):
    m = n.new("Mix"); m.data_type, m.blend_type = "RGBA", kind
    if isinstance(by, float):
        m.inputs[0].default_value = by
    else:
        n.tree.links.new(by.outputs[0], m.inputs[0])
    n.tree.links.new(a.outputs[o[0]], m.inputs[6]); n.tree.links.new(b.outputs[o[1]], m.inputs[7])
    return m
def toon(m, tint=None, haze=True, flat=False):
    n = Nodes(m)
    if tint:
        paint = n.new("RGB"); paint.outputs[0].default_value = (*lin(tint), 1)
    else:
        paint = n.new("VertexColor")
    colour, out = paint, 0
    if not flat:
        lit = n.link(n.link(n.new("BsdfDiffuse", _0=(1, 1, 1, 1)), n.new("ShaderToRGB")), n.new("SeparateColor"))
        band = n.link(lit, n.new("MapRange", _1=.17, _2=.19, _3=0., _4=1.))
        shade = n.new("RGB"); shade.outputs[0].default_value = (.68 * .9, .68 * .84, .68 * 1.05, 1)
        white = n.new("RGB"); white.outputs[0].default_value = (1, 1, 1, 1)
        colour, out = mixed(n, paint, mixed(n, shade, white, band), 1., "MULTIPLY", (0, 2)), 2
    if haze:
        away = n.new("MapRange", _1=22., _2=56., _3=0., _4=1.)
        n.link(n.new("CameraData"), away, 0, 1)
        hazes.append(away)
        air = n.new("RGB"); air.outputs[0].default_value = (*linear(HAZE), 1)
        colour, out = mixed(n, colour, air, away, "MIX", (out, 0)), 2
    n.link(n.link(colour, n.new("Emission", _1=1.22), 0, out), n.end)
for m in bpy.data.materials:
    key = m.name.split("_", 1)[-1].split(".")[0]
    if key == "water":
        toon(m, "6fb6c4", True, True)
    elif key == "falls":
        toon(m, "e6f0f8", True, True)
    elif key in ("sky", "far", "cloud"):
        toon(m, None, False, True)
    elif key == "glow":
        toon(m, None, False, True)
    else:
        toon(m)
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy, sun.data.angle = pi, radians(.5)
sun.rotation_mode, sun.rotation_quaternion = "QUATERNION", SUNWARD.to_track_quat("Z", "Y")
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
cam.data.sensor_fit, cam.data.angle, cam.data.clip_end = "VERTICAL", radians(40), 4000
for o in (sun, cam):
    scene.collection.objects.link(o)
scene.camera = cam
scene.world = bpy.data.worlds.new("World")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[0].default_value = (*linear(HAZE), 1)
scene.world.node_tree.nodes["Background"].inputs[1].default_value = 0.
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.eevee.taa_render_samples = 16
scene.view_settings.view_transform = "Standard"
scene.render.resolution_x, scene.render.resolution_y = (640, 360) if "small" in args else (1280, 720)
for o in bpy.data.objects:
    if o.type == "MESH" and any(k in o.name for k in ("Sky", "Far", "Cloud", "Glow")):
        o.visible_shadow = False
    if "Rail" in o.name:
        o.hide_render = True

def figure(tint, x, z, y=None):
    """A stand-in as tall as a player: cloak, hood, and the ring of light at the feet."""
    points, faces, colors = [], [], []
    def turned(profile, c, n=14):
        base = len(points)
        for h, r in profile:
            points.extend((cos(2 * pi * k / n) * r, sin(2 * pi * k / n) * r, h) for k in range(n))
        for a in range(len(profile) - 1):
            for k in range(n):
                faces.append([base + a * n + k, base + a * n + (k + 1) % n, base + (a + 1) * n + (k + 1) % n, base + (a + 1) * n + k]); colors.append(c)
    turned([(.02, .3), (.5, .34), (1.2, .22), (1.35, .1)], lin("efe4d6")); turned([(1.26, .1), (1.42, .2), (1.6, .18), (1.72, .02)], lin("f4ebe0")); turned([(.72, .315), (.86, .3)], lin("b03a48")); turned([(.05, .62), (.05, .78)], tint, 24)
    me = bpy.data.meshes.new("Figure")
    me.from_pydata(points, [], faces)
    paint = me.color_attributes.new("Shade", "FLOAT_COLOR", "CORNER")
    for p, c in zip(me.polygons, colors):
        for i in p.loop_indices:
            paint.data[i].color = (*c, 1)
    me.materials.append(bpy.data.materials["WK_painted"])
    o = bpy.data.objects.new("Figure", me)
    scene.collection.objects.link(o)
    return o
people = [figure(lin(c), 0, 0) for c in ("ffb347", "58d5e8")]
floor = lambda x, z: 0. if np.hypot(x - MILL[0], z - MILL[1]) < 16 else float(on_land(np.array([x]), np.array([z]))[1][0])
FOG = (2.6, 34.)                                                       # AwakeningLook: past the ground in the middle of the view, and how deep

# name, where the party stands, how far down the camera looks, how far off it is, what else
P_, B_ = PITCH, BACK
SHOTS = [("01-waking", 0, -2, P_, B_), ("02-gate-road", 1.5, 11, P_, B_), ("03-road", 3, 21, P_, B_), ("04-herb-garden", -4, 38, P_, B_), ("05-training-ring", 2.6, 54, P_, B_), ("06-water-garden", -4, 70, P_, B_), ("07-dead-tree", 0, 88, P_, B_),
         ("08-bridge", 5, 103, P_, B_), ("09-brook", -11, 109.6, P_, B_), ("10-village-gate", 12, 118, P_, B_), ("11-square", 13, 131, P_, B_), ("12-square-north", 13, 142, P_, B_), ("13-lane", 16, 155, P_, B_), ("14-orchard", 13, 171, P_, B_),
         ("15-knoll", 9, 188, P_, B_), ("16-mill-court", 13, 207, P_, B_), ("17-climb", 18, 230, P_, B_), ("18-pass", 29, 250, P_, B_), ("19-belvedere", 17, 71.8, P_, B_), ("20-stairs-down", -9, 95, P_, B_),
         ("21-view-valley", 4.2, 18.2, 13., 25.), ("22-view-belvedere", 18, 71.8, 12., 24.), ("23-view-brook", 3, 97, 16., 26.), ("24-view-mill", 7.8, 188.8, 13., 25.), ("25-view-coast", 28.5, 253, 13., 29.),
         ("26-whole-south", 6, 60, 40, 130), ("27-whole-north", 10, 175, 40, 130), ("28-waking-fog", 0, -2, P_, B_), ("29-in-the-house", 5, 125, P_, B_)]
for name, x, z, pitch, back in SHOTS:
    if only and name[:2] not in only[0]:
        continue
    y, a = floor(x, z), radians(pitch)
    for o, side in zip(people, (-1, 1)):
        o.location = to_blender(x + side * 1.1, floor(x + side * 1.1, z + side * .5) + .02, z + side * .5)
    cam.location = to_blender(x, y + 1, z) + V((0, cos(a), sin(a))) * back
    cam.rotation_euler = (radians(90) - a, 0, pi)
    ground_ = (cam.location.z - 0.) / sin(a)
    start, end = ground_ + FOG[0], ground_ + FOG[0] + FOG[1]
    if pitch < 20:
        start, end = back + 30, back + 330                              # CameraHaze.Further at a lookout
    elif back > 50:
        start, end = 900, 2000
    if "fog" in name:
        start, end = back - 5, back + 7                                 # CameraHaze.Storm while one wakes
    for h in hazes:
        h.inputs[1].default_value, h.inputs[2].default_value = start, end
    for o in bpy.data.objects:
        if o.name in ("WK_WestRoof", "WK_CottageRoof"):
            o.hide_render = "in-the-house" in name
    scene.render.filepath = str(OUT / f"{name}.png")
    bpy.ops.render.render(write_still=True)
