"""Looks at the Old Capital as the game does, and checks that nothing hides the players.

blender -b OldCapitalLand.blend --python-exit-code 1 -P views.py -- <folder> [only=01,02] [check]
The camera is the campaign's: 29 degrees down, 20.5 m away (18 m south, 11 m up), field of view 40. "check" sends a ray from every metre
of the ways to that camera and counts what stands between.
The light and the colours are what OldCapitalSceneBuilder and AtmosphereBuilder.ApplyCapital make of them: a cold low sun, everything
faded, and haze that begins at the players and has swallowed the town 60 m off.
"""
import json, sys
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
PLACES = json.loads((ROOT / "FBX" / "places.json").read_text(encoding="utf-8"))
scene = bpy.context.scene
PITCH, BACK, EYE = 29., 20.5, .9
to_blender = lambda x, y, z: V((-x, -z, y))
UNSEEN, ONLY_THERE, NEVER_THERE = ("Rail", "Boards", "IsleFloor", "PanFloor"), ("Night",), ("City", "Gold", "Ring", "Water", "Glass")
kind = lambda name: name[3:].split("_")[0]
is_a = lambda name, kinds: any(kind(name).startswith(k) for k in kinds)
for name, o in objects.items():
    if is_a(name, UNSEEN):
        o.hide_render = True

if "check" in args:
    x, z = (a.ravel() for a in np.meshgrid(np.arange(-70, 72, 1.), np.arange(-34, 235, 1.)))
    inside, y = walk(x, z)
    on = inside > .5
    x, y, z = x[on], y[on], z[on]
    a = radians(PITCH)
    way = V((0, cos(a), sin(a))) * BACK                                # from the players to the camera, in Blender's axes
    late = lambda q: q > 131                                           # the night walk and the isle are entered when everything has come down
    print("[check]", len(x), "places on the ways")
    groups = {}
    for name, o in objects.items():
        if not is_a(name, UNSEEN + ONLY_THERE + ("Sky", "Water", "Glass", "Gold", "Cloud", "Glow", "Rope", "Falls")):
            groups.setdefault(kind(name), []).append(o)
    for name, those in groups.items():
        hidden = set()
        for o in those:
            tree = BVHTree.FromPolygons([v.co for v in o.data.vertices], [p.vertices for p in o.data.polygons])
            for spot in PLACES["pieces"].get(o.name, [{"at": [0, 0, 0], "yaw": 0.}]):
                sx, sy, sz = spot["at"]
                turn = Matrix.Rotation(radians(spot["yaw"]), 3, "Z")   # back into the piece's own axes
                w = turn @ way.normalized()
                for px, py, pz in zip(x, y, z):
                    if late(pz) and is_a(o.name, ("Hawser", "Wrist", "Finger")) or not late(pz) and is_a(o.name, ("Isle", "Keel", "Crown")) or is_a(o.name, ("IsleKeel", "Keel")) or is_a(o.name, ("Hawser",)) and o.name.endswith("_0") and kind(o.name) == "HawserC":
                        continue
                    if tree.ray_cast(turn @ to_blender(px - sx, py + 1. - sy, pz - sz), w, BACK)[0]:
                        hidden.add((px, pz))
        if hidden:
            h = np.array(sorted(hidden))
            print("[check] %-12s hides %4d places, x %.0f to %.0f, z %.0f to %.0f, for example %s" % (name, len(h), h[:, 0].min(), h[:, 0].max(), h[:, 1].min(), h[:, 1].max(), [tuple(int(k) for k in p) for p in h[::max(1, len(h) // 6)][:6]]))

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
SUNWARD = to_blender(-.498, .588, -.637).normalized()                    # as the game's: 36 degrees high, from the south-west
FADED = dict(painted=.86, far=.8, leafy=.88, cloth=.6, soft=.45)          # how much of its colours each material has lost in the game
def faded(n, key):
    """The painted colours after the shader's _Faded: bone where they are light, cold grey violet where they are dark."""
    paint = n.new("VertexColor")
    if key not in FADED:
        return paint
    grey = n.link(paint, n.new("VectorMath"))
    grey.operation, grey.inputs[1].default_value = "DOT_PRODUCT", (.3, .59, .11)
    tint = n.link(grey, n.new("ValToRGB"), 0, 1)
    tint.color_ramp.elements[0].position, tint.color_ramp.elements[0].color = .1, (.9, .88, 1.14, 1)
    tint.color_ramp.elements[1].position, tint.color_ramp.elements[1].color = .55, (.99, .99, 1.05, 1)
    pale = n.link(tint, n.new("VectorMath"))
    pale.operation = "SCALE"
    n.tree.links.new(grey.outputs[1], pale.inputs[3])
    out = n.new("Mix"); out.data_type = "RGBA"
    out.inputs[0].default_value = FADED[key]
    n.tree.links.new(paint.outputs[0], out.inputs[6]); n.tree.links.new(pale.outputs[0], out.inputs[7])
    cap = n.new("Gamma", _1=1.)
    n.tree.links.new(out.outputs[2], cap.inputs[0])
    return cap
hazes = []
def hazy(n, shade):
    """The distance fades into the sky's colour, as the game's fog does."""
    far = n.new("MapRange", _1=20., _2=62., _3=0., _4=.6)
    hazes.append(far)
    n.link(n.new("CameraData"), far, 0, 2)
    mix = n.new("MixShader")
    n.link(far, mix); n.link(shade, mix, 1); n.link(n.new("Emission", _0=(.71 ** 2.2, .69 ** 2.2, .8 ** 2.2, 1)), mix, 2)
    n.link(mix, n.end)
def lit(m):
    n = Nodes(m)
    hazy(n, n.link(faded(n, m.name[3:]), n.new("BsdfDiffuse")))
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
def glowing(m, strength=1.):
    n = Nodes(m)
    n.link(n.link(n.new("VertexColor"), n.new("Emission", _1=strength)), n.end)
def gilded(m):
    """Painted, but what has uv.x 1 glows."""
    n = Nodes(m)
    mask = n.link(n.new("UVMap"), n.new("SeparateXYZ"))
    mix, paint = n.new("MixShader"), faded(n, m.name[3:])
    n.link(mask, mix); n.link(n.link(paint, n.new("BsdfDiffuse")), mix, 1); n.link(n.link(paint, n.new("Emission", _1=1.05)), mix, 2)
    hazy(n, mix)
alive = bpy.data.materials["OC_leafy"].copy()                           # what lives round the young tree keeps its colours
alive.name = "OC_alive"
if "OC_IslePlants" in objects:
    objects["OC_IslePlants"].material_slots[0].link, objects["OC_IslePlants"].material_slots[0].material = "OBJECT", alive
for m in bpy.data.materials:
    key = m.name[3:]
    if key in ("painted", "soft", "leafy", "cloth", "gold", "alive"):
        gilded(m)
    elif key in ("sky", "glow", "cloud"):
        glowing(m)
    elif key == "shard":
        n = Nodes(m)
        veil = n.new("MixShader", _0=.86)
        n.link(n.new("BsdfTransparent"), veil, 1); n.link(n.link(n.new("VertexColor"), n.new("Emission", _1=1.)), veil, 2); n.link(veil, n.end)
        m.surface_render_method = "BLENDED"
    elif key == "far":
        lit(m)
    elif key == "night":
        mirrored(m)
below = bpy.data.materials.new("Below"); mirrored(below)
clear = bpy.data.materials.new("BelowIsle"); mirrored(clear, .04)     # the isle has to be seen from far away
bright = bpy.data.materials.new("BelowBright"); glowing(bright, .96)
water = bpy.data.materials["OC_water"]
n = Nodes(water)
veil = n.new("MixShader", _0=.17)
n.link(n.new("BsdfTransparent"), veil, 1); n.link(n.new("Emission", _0=(*lin("a78bd0"), 1)), veil, 2); n.link(veil, n.end)
water.surface_render_method = "BLENDED"
for o in ("OC_Water", "OC_WaterIsle", "OC_Glass"):
    objects[o].visible_shadow = False
fall = bpy.data.materials.new("Falling")
n = Nodes(fall); n.link(n.new("Emission", _0=(*lin("e9def8"), 1)), n.end)
objects["OC_Falls"].material_slots[0].link, objects["OC_Falls"].material_slots[0].material = "OBJECT", fall
for name, o in objects.items():
    if is_a(name, ("Sky", "Cloud", "Glow", "NightGlow", "Shard", "Flame")):
        o.visible_shadow = False

sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy, sun.data.color, sun.data.angle = 3.4, (.9, .93, 1.), radians(2)
sun.rotation_mode, sun.rotation_quaternion = "QUATERNION", SUNWARD.to_track_quat("Z", "Y")
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
cam.data.sensor_fit, cam.data.angle, cam.data.clip_end = "VERTICAL", radians(40), 4000
for o in (sun, cam):
    scene.collection.objects.link(o)
scene.camera = cam
scene.world = bpy.data.worlds.new("World")
scene.world.use_nodes = True
back = scene.world.node_tree.nodes["Background"]
back.inputs[0].default_value, back.inputs[1].default_value = (.46, .45, .6, 1), .62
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
        s.link, s.material = "OBJECT", clear if "Isle" in o.name or "Keel" in o.name or "Crown" in o.name else bright if is_a(o.name, ("Sky", "Cloud", "Glow", "NightGlow", "Shard", "Flame", "KnotHeart")) else fall if "Falls" in o.name else below
    c.visible_shadow = False
    return c
everything = []                                                         # name, the thing, its double, where it belongs, which of its kind
def set_up(name, o, spot, k):
    above, double = o, twin(o) if not is_a(name, NEVER_THERE) else None
    if is_a(name, ONLY_THERE):
        above.hide_render = True
        above = None
    for q, s in ((above, 1), (double, -1)):
        if q:
            x, y, z = spot["at"]
            q.location, q.rotation_mode, q.rotation_euler = to_blender(x, y * s, z), "XYZ", (0, 0, -radians(spot["yaw"]))
    everything.append((name, above, double, spot, k))
for name, o in list(objects.items()):
    if is_a(name, UNSEEN):
        continue
    spots = PLACES["pieces"].get(name)
    if not spots:
        set_up(name, o, {"at": [0, 0, 0], "yaw": 0.}, 0)
        continue
    copies = [o] + [o.copy() for _ in spots[1:]]
    for q in copies[1:]:
        scene.collection.objects.link(q)
    for k, (q, spot) in enumerate(zip(copies, spots)):
        set_up(name, q, spot, k)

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

def rope(o, top, end, s):
    """Turns and stretches a hanging rope from its top to where it holds."""
    a, b = to_blender(top[0], top[1] * s, top[2]), to_blender(end[0], end[1] * s, end[2])
    d = b - a
    o.location, o.rotation_mode, o.rotation_quaternion = a, "QUATERNION", V((0, 0, -1)).rotation_difference(d)
    o.scale = (1, 1, d.length / 10)
def stage(state=0, tilt=0., open_=0, down=0):
    """How far everything is: state 0 to 3 roots are off, the pans' tilt, how many fingers are open."""
    up = HANGS[state]
    for name, o, t, spot, k in everything:
        x, y, z = spot["at"]
        on, what = True, kind(name)
        if is_a(name, ("Isle", "Keel", "Crown")) or what == "Flame" and z > 180:
            y += up
            on = state < 3 if what in ("IsleKeel", "KeelRoots", "KeelPlants") else state > 2 if what == "Flame" else True
        elif what.startswith("Hawser"):
            on = state < 3 and name.endswith(str(state)) and what[6] in "ABC"[state:]
        elif what.startswith("Coil"):
            on = state < 2 and int(what[-1]) < 3 - down
        elif what.startswith("Finger"):
            on = state < 3 and int(what[-1]) >= open_
        elif what == "Wrist":
            on = state < 3
        elif what == "WaterIsle":
            on = state < 3
        elif what in ("NightPillar", "NightGate"):
            on = state < 3 and k >= open_
        elif what == "Ring":
            on = state > 2 or k < open_
        elif what == "Pan":
            y += (-tilt, tilt)[k]
        elif what.startswith("Strand") or what == "KnotHeart":
            on = state < 1
        elif what == "Rope":
            on = state < 1
            px, py, pz = PLACES["scales"]["pans"][spot["pan"]]
            hold = [px + spot["hold"][0], py + spot["hold"][1] + (-tilt, tilt)[spot["pan"]], pz + spot["hold"][2]]
            rope(o, spot["at"], hold, 1); rope(t, spot["at"], hold, -1)
        for q, s in ((o, 1), (t, -1)):
            if q:
                q.hide_render = not on
                if what != "Rope":
                    q.location = to_blender(x, y * s, z)

def look(name, at, players, pitch=PITCH, distance=BACK, night_=False, haze=.9, lens=40, **how):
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
look("01-hollow-root", (4, 21, -26), pair(4, 21, -26))
look("02-broken-bridge", (-1, 20, 4), pair(-1, 20, 4))
look("03-first-sight", (4.8, 28.6, 12), pair(-.2, 20, 11.4), pitch=-1.6, distance=29, haze=.55, lens=42)
look("04-terrace", (-47, 13, 30), [(-50, 13, 31), (-44, 13, 29)])
look("05-scales", (-48, 13, 52), [(-58, 11, 53), (-38, 15, 57.5)], tilt=2.)
look("06-kings-bridge", (-19, 12.6, 55), pair(-19, 12.6, 55), state=1)
look("07-kings-square", (0, 12, 53), [(-4, 12, 54), (4, 12, 52)], state=1)
look("08-hanging-garden", (4, 7, 86), pair(4, 7, 86), state=1)
look("09-bastion", (36.5, 8, 57), pair(36.5, 8, 57), state=1)
look("10-round-bridge", (52, 6.5, 76), [(45, 6.5, 70), (61.5, 6.5, 72.4)], state=1, down=1)
look("11-down-to-the-lake", (31, 3, 104), pair(31, 3.1, 104), state=2)
look("12-hand", (0, 0, 115), [(-5, 0, 112), (6, 0, 110)], state=2, open_=2)
look("13-night-walk", (-17, 0, 151), [(-19, 0, 150), (-16, 0, 152)], state=3, night_=True)
look("14-hall", (0, 1, 198), [(-5, 1, 197), (4, 1, 200)], state=3)
look("15-choice", (0, 2.2, 223.5), [(-7, 2.2, 227), (7, 2.2, 227)], state=3)
look("16-isle-comes-down", (0, 5, 128), pair(0, 0, 118), pitch=5., distance=27, haze=.55, state=2)
look("17-whole", (0, 0, 108), pair(0, 12, 53), pitch=40, distance=205, haze=.25)
