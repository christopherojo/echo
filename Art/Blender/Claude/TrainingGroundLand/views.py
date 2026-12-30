"""Looks at the training ground's land as the game does.

blender -b TrainingGroundLand.blend --python-exit-code 1 -P views.py -- <folder> [only=01,02] [check] [small]
The camera is the campaign's: 29 degrees down, 20.5 m away (18 m south, 10 m up), field of view 40; its light, shade and haze follow
Echo/Toon and TrainingGroundSceneBuilder. "check" sends a ray from every metre of the valley to that camera and says what stands between.
"""
import sys
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
import bpy
import numpy as np
from math import sin, cos, pi, radians
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
from land import *

args = sys.argv[sys.argv.index("--") + 1:]
OUT = Path(args[0]); OUT.mkdir(parents=True, exist_ok=True)
only = [a[5:].split(",") for a in args if a.startswith("only=")]
scene = bpy.context.scene
to_blender = lambda x, y, z: V((-x, -z, y))
linear = lambda c: [v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in c]
lin = lambda h: linear([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])
PITCH, BACK = 29., 20.5
floor = lambda x, z: float(height(np.array([x]), np.array([z]))[0])

if "check" in args:
    x, z = (a.ravel() for a in np.meshgrid(np.arange(-38, 46, 1.), np.arange(-48, 48, 1.)))
    on = ring_distance(x, z, RIM) > .6
    x, z = x[on], z[on]
    y, inside, _, _ = height(x, z, True)
    way = V((0, cos(radians(PITCH)), sin(radians(PITCH)))).normalized()
    groups = {}
    for o in bpy.data.objects:
        if o.type == "MESH" and not any(k in o.name for k in ("Rail", "Sky", "Water", "Falls", "Cloud", "Far")):
            groups.setdefault(o.name.split("_")[1], []).append(o)
    print("[check]", len(x), "square metres")
    for name, those in sorted(groups.items()):
        hidden = set()
        for o in those:
            tree = BVHTree.FromPolygons([v.co for v in o.data.vertices], [p.vertices for p in o.data.polygons])
            for px, py, pz, i in zip(x, y, z, inside):
                if tree.ray_cast(to_blender(px, py + 1., pz), way, BACK)[0]:
                    hidden.add((int(px), int(pz), bool(i > 0)))
        print("[check] %-7s hides %3d, %d on firm ground:" % (name, len(hidden), sum(f for *_, f in hidden)), sorted((a, b) for a, b, f in hidden if f)[:40])

SUNWARD = to_blender(-.5, .7, -.5).normalized()
HAZE = (.70, .74, .92)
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
def toon(m, tint=None, haze=True, flat=False, foam=False):
    n = Nodes(m)
    if tint and foam:
        split = n.link(n.new("VertexColor"), n.new("SeparateColor"))
        a, b = n.new("RGB"), n.new("RGB")
        a.outputs[0].default_value, b.outputs[0].default_value = (*lin(tint), 1), (*lin("eef8fa"), 1)
        paint = mixed(n, a, b, split); start = 2
    elif tint:
        paint, start = n.new("RGB"), 0; paint.outputs[0].default_value = (*lin(tint), 1)
    else:
        paint, start = n.new("VertexColor"), 0
    colour, out = paint, start
    if not flat:
        lit = n.link(n.link(n.new("BsdfDiffuse", _0=(1, 1, 1, 1)), n.new("ShaderToRGB")), n.new("SeparateColor"))
        band = n.link(lit, n.new("MapRange", _1=.17, _2=.19, _3=0., _4=1.))
        shade, white = n.new("RGB"), n.new("RGB")
        shade.outputs[0].default_value, white.outputs[0].default_value = (.60, .60, .74, 1), (1, 1, 1, 1)
        colour, out = mixed(n, paint, mixed(n, shade, white, band), 1., "MULTIPLY", (start, 2)), 2
    if haze:
        away = n.new("MapRange", _1=22., _2=56., _3=0., _4=1.)
        n.link(n.new("CameraData"), away, 0, 1)
        hazes.append(away)
        air = n.new("RGB"); air.outputs[0].default_value = (*linear(HAZE), 1)
        colour, out = mixed(n, colour, air, away, "MIX", (out, 0)), 2
    n.link(n.link(colour, n.new("Emission", _1=1.18), 0, out), n.end)
for m in bpy.data.materials:
    key = m.name.split("_", 1)[-1].split(".")[0]
    if key in ("water", "falls"):
        toon(m, "55a9c4" if key == "water" else "bfe2ee", True, True, True)
    else:
        toon(m, None, key not in ("sky", "far", "cloud"), key in ("sky", "far", "cloud"))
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
    if o.type == "MESH" and any(k in o.name for k in ("Sky", "Far", "Cloud")):
        o.visible_shadow = False
    if "Rail" in o.name:
        o.hide_render = True

def figure(tint):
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
    me.materials.append(bpy.data.materials["TG_painted"])
    o = bpy.data.objects.new("Figure", me)
    scene.collection.objects.link(o)
    return o
people = [figure(lin(c)) for c in ("ffb347", "58d5e8")]
crag2, crag4 = bow_at(4.4), bow_at(10.5)
# name, where the party stands, how far down the camera looks, how far off it is
P_, B_ = PITCH, BACK
SHOTS = [("01-hub", 0, -5, P_, B_), ("02-hub-north", 0, 6, P_, B_), ("03-strikes", -23, -2, P_, B_), ("04-leaps", -21, 23, P_, B_), ("05-echo", 0, 25, P_, B_), ("06-timing", 21, 21, P_, B_), ("07-ring", 0, -31, P_, B_), ("08-ring-far", 0, -31, P_, 36),
         ("09-lane", 24, -7, P_, B_), ("10-sweeps", 37, 0, P_, B_), ("11-pond", 37, 12, P_, B_), ("12-landing", 37, 21, P_, B_), ("13-crag", *crag2, P_, B_), ("14-crag-top", *crag4, P_, B_), ("15-ravine", 20, 39, P_, 26), ("16-top", 3, 41, P_, B_), ("17-slide", -7, 35, P_, B_),
         ("18-ledges-east", 21, 3, P_, B_), ("19-ledges-west", -11, 11, P_, B_), ("20-ledges-ring", -15, -17, P_, B_), ("21-ravine-low", 20, 33, P_, B_), ("22-brook-bank", 31, 12, P_, B_),
         ("23-view-valley", 0, -3, 14, 27), ("24-view-crag", 34, 29, 22, 24), ("25-whole", 2, 2, 42, 104), ("26-whole-far", 0, 4, 24, 118), ("27-course", 28, 20, 36, 62), ("28-together", 0, 14, 29, 38), ("29-from-top", 4, 41, 55, 60)]
EYES = [("31-eyes-hub", (0, -9), (4, 30)), ("32-eyes-timing", (16, 14), (34, 32)), ("33-eyes-landing", (36.5, 19.4), (30, 37)), ("34-eyes-strikes", (-14, -4), (-34, 6)), ("35-eyes-ring", (3, -44), (-3, 0)), ("36-eyes-ravine", (20, 31), (17, 45)), ("37-eyes-pond", (33, 5), (41, 22)), ("38-eyes-top", (1, 44), (4, -30)), ("39-eyes-leaps", (-14, 20), (-4, 42))]
for name, *q in SHOTS + EYES:
    if only and name[:2] not in only[0]:
        continue
    if len(q) == 2:
        (x, z), (tx, tz) = q
        y = floor(x, z)
        for o in people:
            o.location = to_blender(0, -500, 0)
        cam.location = to_blender(x, y + 1.75, z)
        cam.rotation_euler = (to_blender(tx, floor(tx, tz) + 1.6, tz) - cam.location).to_track_quat("-Z", "Y").to_euler()
        start, end = 40, 300
    else:
        x, z, pitch, back = q
        y, a = floor(x, z), radians(pitch)
        for o, side in zip(people, (-1, 1)):
            o.location = to_blender(x + side * 1.1, floor(x + side * 1.1, z + side * .5) + .02, z + side * .5)
        cam.location = to_blender(x, y + 1, z) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        start = back + 9
        end = start + 62
        if pitch < 25 and back < 50:
            start, end = back + 30, back + 330
        elif back > 50:
            start, end = 900, 2000
    for h in hazes:
        h.inputs[1].default_value, h.inputs[2].default_value = start, end
    scene.render.filepath = str(OUT / f"{name}.png")
    bpy.ops.render.render(write_still=True)
