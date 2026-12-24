"""Looks at the Old Capital as the game does, and checks that nothing hides the players.

blender -b OldCapitalLand.blend --python-exit-code 1 -P views.py -- <folder> [only=01,02] [check]
The camera is the campaign's: 29 degrees down, 20.5 m away (18 m south, 11 m up), field of view 40. "check" sends a ray from every metre
of the ways to that camera and counts what stands between.
"""
import sys
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
import bpy, math
import numpy as np
from math import sin, cos, pi, radians
from mathutils import Vector as V, Matrix
from mathutils.bvhtree import BVHTree
from land import *

args = sys.argv[sys.argv.index("--") + 1:]
OUT = Path(args[0]); OUT.mkdir(parents=True, exist_ok=True)
only = [a[5:].split(",") for a in args if a.startswith("only=")]
objects = {o.name: o for o in bpy.data.objects if o.type == "MESH"}
scene = bpy.context.scene
PITCH, BACK, EYE = 29., 20.5, .9
to_blender = lambda x, y, z: V((-x, -z, y))

if "check" in args:
    x, z = (a.ravel() for a in np.meshgrid(np.arange(-70, 72, 1.), np.arange(-34, 235, 1.)))
    inside, y = walk(x, z)
    on = inside > .5
    x, y, z = x[on], y[on], z[on]
    a = radians(PITCH)
    way = V((0, cos(a), sin(a))) * BACK                                # from the players to the camera, in Blender's axes
    late = lambda q: q > 131                                           # the night walk and the isle are entered when everything has come down
    print("[check]", len(x), "places on the ways")
    for name, o in objects.items():
        if any(k in name for k in ("Night", "Pillar", "Gate", "Sky", "Water", "Gold")):
            continue
        tree = BVHTree.FromPolygons([v.co for v in o.data.vertices], [p.vertices for p in o.data.polygons])
        spots = [(0., 0.)] if name != "OC_Pan" else [p for p, _ in PANS]
        hidden = []
        for px, py, pz in zip(x, y, z):
            if late(pz) and ("Hawser" in name or "Wrist" in name or "Finger" in name) or not late(pz) and "Isle" in name:
                continue
            for sx, sz in spots:
                start = to_blender(px - sx, py + 1. - (SCALES if name == "OC_Pan" else 0), pz - sz)
                if tree.ray_cast(start, way.normalized(), BACK)[0]:
                    hidden.append((px, pz))
        if hidden:
            h = np.array(hidden)
            print("[check] %-14s hides %4d places, x %.0f to %.0f, z %.0f to %.0f, for example %s" % (name, len(h), h[:, 0].min(), h[:, 0].max(), h[:, 1].min(), h[:, 1].max(), [tuple(int(k) for k in p) for p in h[::max(1, len(h) // 6)][:6]]))

# ---- light and paint ---------------------------------------------------------------------------------------------------------------------------

def lin(h):
    return [x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))]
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
SUNWARD = to_blender(-.35, .85, -.4).normalized()
hazes = []
def hazy(n, shade):
    """The distance fades into the sky's colour, as the game's fog does."""
    far = n.new("MapRange", _1=60., _2=380., _3=0., _4=.6)
    hazes.append(far)
    n.link(n.new("CameraData"), far, 0, 2)
    mix = n.new("MixShader")
    n.link(far, mix); n.link(shade, mix, 1); n.link(n.new("Emission", _0=(*lin("dcc0e4"), 1)), mix, 2)
    n.link(mix, n.end)
def lit(m):
    n = Nodes(m)
    hazy(n, n.link(n.new("VertexColor"), n.new("BsdfDiffuse")))
def shown(m):
    n = Nodes(m)
    n.link(n.link(n.new("VertexColor"), n.new("Emission")), n.end)
def mirrored(m, near=.22):
    """What the lake shows: lit as the thing above it is, and lost in the sky's colour the higher it stands."""
    n = Nodes(m)
    turn = n.link(n.new("NewGeometry"), n.new("VectorMath"), 0, 1)
    turn.operation, turn.inputs[1].default_value = "MULTIPLY", (1, 1, -1)
    dot = n.link(turn, n.new("VectorMath"))
    dot.operation, dot.inputs[1].default_value = "DOT_PRODUCT", SUNWARD
    light = n.new("MapRange", _1=-.35, _2=1., _3=.5, _4=1.06)
    n.link(dot, light, 0, 1)
    colour = n.new("Mix"); colour.data_type, colour.blend_type = "RGBA", "MULTIPLY"
    colour.inputs[0].default_value = 1.
    n.tree.links.new(n.new("VertexColor").outputs[0], colour.inputs[6]); n.tree.links.new(light.outputs[0], colour.inputs[7])
    split = n.link(n.new("NewGeometry"), n.new("SeparateXYZ"))
    fade = n.new("MapRange", _1=-1., _2=-260., _3=near, _4=.97)
    n.link(split, fade, 0, 2)
    air = n.new("Mix"); air.data_type = "RGBA"
    air.inputs[7].default_value = (*lin("b799d6"), 1)
    n.tree.links.new(fade.outputs[0], air.inputs[0]); n.tree.links.new(colour.outputs[2], air.inputs[6])
    glow = n.new("Emission")
    n.tree.links.new(air.outputs[2], glow.inputs[0])
    hazy(n, glow)
for m in bpy.data.materials:
    if m.name in ("OC_painted", "OC_soft", "OC_gold"):
        lit(m)
    elif m.name == "OC_sky":
        shown(m)
    elif m.name == "OC_night":
        mirrored(m)
below = bpy.data.materials.new("Below"); mirrored(below)
clear = bpy.data.materials.new("BelowIsle"); mirrored(clear, .06)     # the isle has to be seen from far away
water = bpy.data.materials["OC_water"]
n = Nodes(water)
veil = n.new("MixShader", _0=.2)
n.link(n.new("BsdfTransparent"), veil, 1); n.link(n.new("Emission", _0=(*lin("b59ad6"), 1)), veil, 2); n.link(veil, n.end)
water.surface_render_method = "BLENDED"
objects["OC_Water"].visible_shadow = False

sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy, sun.data.color, sun.data.angle = 2.65, (1., .93, .85), radians(2)
sun.rotation_mode, sun.rotation_quaternion = "QUATERNION", SUNWARD.to_track_quat("Z", "Y")
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
cam.data.sensor_fit, cam.data.angle, cam.data.clip_end = "VERTICAL", radians(40), 4000
for o in (sun, cam):
    scene.collection.objects.link(o)
scene.camera = cam
scene.world = bpy.data.worlds.new("World")
scene.world.use_nodes = True
back = scene.world.node_tree.nodes["Background"]
back.inputs[0].default_value, back.inputs[1].default_value = (*lin("b39bd8"), 1), .42
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.eevee.taa_render_samples = 32
scene.view_settings.view_transform = "Standard"
scene.render.resolution_x, scene.render.resolution_y = 1280, 720

# ---- what moves ----------------------------------------------------------------------------------------------------------------------------------

def twin(o):
    """The same thing in the lake."""
    c = o.copy()
    scene.collection.objects.link(c)
    c.scale.z = -1
    for s in c.material_slots:
        s.link, s.material = "OBJECT", clear if "Isle" in o.name else below
    c.visible_shadow = False
    return c
objects["OC_Night"].visible_shadow = objects["OC_Sky"].visible_shadow = False
fixed = {k: twin(objects[k]) for k in ("OC_Land", "OC_Bridge", "OC_Root")}
moving = {k: (o, twin(o)) for k, o in objects.items() if any(t in k for t in ("Isle", "Hawser", "Coil", "Finger", "Wrist", "Ropes"))}
pans = []
for (px, pz), _ in PANS:
    o = objects["OC_Pan"] if not pans else objects["OC_Pan"].copy()
    if pans:
        scene.collection.objects.link(o)
    pans.append((o, twin(o), px, pz))

def figure(tint, ring=True, tall=1.72):
    """A stand-in as tall as a player: cloak, hood, and the ring of light at the feet."""
    points, faces, colors = [], [], []
    def turned(profile, c, n=12):
        base = len(points)
        for h, r in profile:
            points.extend((cos(2 * pi * k / n) * r, sin(2 * pi * k / n) * r, h) for k in range(n))
        for a in range(len(profile) - 1):
            for k in range(n):
                faces.append([base + a * n + k, base + a * n + (k + 1) % n, base + (a + 1) * n + (k + 1) % n, base + (a + 1) * n + k]); colors.append(c)
    turned([(.02, .3), (.5, .34), (1.2, .22), (1.35, .1)], lin("efe4d6") if ring else tint); turned([(1.26, .1), (1.42, .2), (1.6, .18), (tall, .02)], lin("f4ebe0") if ring else tint); turned([(.72, .315), (.86, .3)], lin("b03a48") if ring else tint)
    if ring:
        turned([(.05, .62), (.05, .78)], tint, 24)
    me = bpy.data.meshes.new("Figure")
    me.from_pydata(points, [], faces)
    paint = me.color_attributes.new("Shade", "FLOAT_COLOR", "CORNER")
    for p, c in zip(me.polygons, colors):
        for i in p.loop_indices:
            paint.data[i].color = (*c, 1)
    me.materials.append(bpy.data.materials["OC_painted"])
    o = bpy.data.objects.new("Figure", me)
    scene.collection.objects.link(o)
    return o
people = [(figure(c), None) for c in (lin("ffb347"), lin("58d5e8"))]
people = [(o, twin(o)) for o, _ in people]
keeper = twin(figure(lin("3c2c58"), ring=False, tall=1.9))                # the one whose steps you walk in, seen only in the water
bpy.data.objects["Figure.002"].hide_render = True
lamp = figure(lin("ffe2a0"), ring=False, tall=1.); lamp.scale = (.5, .5, .3)
lamp_ = twin(lamp); lamp_.scale = (.5, .5, -.3); lamp.hide_render = True

def stage(state=0, tilt=0., open_=0, down=0):
    """How far everything is: state 0 to 3 roots are off, the pans' tilt, how many fingers are open."""
    up = HANGS[state]
    for k, (o, t) in moving.items():
        lift, on = 0., True
        if "Isle" in k:
            lift, on = up, "Keel" not in k or state < 3
        elif "Hawser" in k:
            on = state < 3 and k.endswith(str(state)) and k[9] in "ABC"[state:]
        elif "Coil" in k:
            on = state < 2 and int(k[-1]) < 3 - down
        elif "Finger" in k:
            on = state < 3 and int(k[-1]) >= open_
        elif "Wrist" in k:
            on = state < 3
        elif "Ropes" in k:
            on = tilt == 0
        o.location.z, t.location.z = lift, -lift
        o.hide_render = t.hide_render = not on
    for (o, t, px, pz), s in zip(pans, (-1, 1)):
        o.location, t.location = to_blender(px, SCALES + s * tilt, pz), to_blender(px, -SCALES - s * tilt, pz)
    for k in range(5):
        objects[f"OC_Pillar{k}"].hide_render = objects[f"OC_Gate{k}"].hide_render = state > 2 or k < open_

def look(name, at, players, pitch=PITCH, distance=BACK, night_=False, haze=.6, lens=40, **how):
    if only and name.split("-")[0] not in only[0]:
        return
    stage(**how)
    for h in hazes:
        h.inputs[4].default_value = haze
    for (o, t), p in zip(people, players):
        o.location, t.location = to_blender(*p), to_blender(p[0], -p[1], p[2])
        t.hide_render = night_ or p[1] > .1
        o.hide_render = False
    keeper.hide_render = lamp_.hide_render = not night_
    if night_:
        p = players[0]
        keeper.location, lamp_.location = to_blender(p[0], 0, p[2]), to_blender(p[0] + .55, -.9, p[2] - .1)
    a, cam.data.angle = radians(pitch), radians(lens)
    cam.location = to_blender(at[0], at[1] + EYE, at[2]) + V((0, cos(a), sin(a))) * distance
    cam.rotation_euler = (radians(90) - a, 0, pi)
    scene.render.filepath = str(OUT / f"{name}.png")
    bpy.ops.render.render(write_still=True)

pair = lambda x, y, z, dx=2.4, dz=1.2: [(x - dx / 2, y, z - dz / 2), (x + dx / 2, y, z + dz / 2)]
look("01-out-of-the-root", (3, 20.8, -19), pair(3, 20.8, -19))
look("02-broken-bridge", (-.6, 20, 9), pair(-.6, 20, 9))
look("03-first-sight", (5, 28.6, 12), pair(-.2, 20, 11.4), pitch=-1., distance=29, haze=.45, lens=54)
look("04-scales", (-47, 13, 41), [(-54, 13, 41), (-41, 13, 40)])
look("05-scales-tilted", (-47.6, 13, 53), [(-56, 11, 54), (-38, 15, 57.5)], tilt=2.)
look("05b-kings-bridge", (-19, 12.6, 55), pair(-19, 12.6, 55), state=1)
look("06-kings-rest", (0, 12, 57), pair(0, 12, 57), state=1)
look("07-hanging-garden", (5, 7, 86), pair(5, 7, 86), state=1)
look("08-bollard", (52, 6.5, 74), [(45, 6.5, 70), (61.5, 6.5, 72.4)], state=1, down=1)
look("09-down-to-the-lake", (31, 3, 104), pair(31, 3.1, 104), state=2)
look("10-hand", (0, 0, 114), [(-5, 0, 112), (6, 0, 110)], state=2, open_=2)
look("11-night-walk", (-17, 0, 151), [(-19, 0, 150), (-16, 0, 152)], state=3, night_=True)
look("12-hall", (0, 1, 194), [(-5, 1, 192), (4, 1, 195)], state=3)
look("13-choice", (0, 2.2, 223.5), [(-7, 2.2, 227), (7, 2.2, 227)], state=3)
look("14-isle-comes-down", (0, 5, 128), pair(0, 0, 118), pitch=5., distance=27, state=2)
look("15-whole", (0, 0, 104), pair(0, 12, 53), pitch=42, distance=200, haze=.3)
look("16-whole-down", (0, 0, 130), pair(0, 12, 53), pitch=30, distance=190, state=3, haze=.3)
