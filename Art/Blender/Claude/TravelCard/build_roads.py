"""
The pictures between the stages: each shows the real land of the coming stage from low in the air, painted over like road.png
(build.py), with one short, almost straight piece of its road on which two silhouettes can run and stand. The road begins in the land they
leave (`before`): a piece of that land is cut out along its own road, laid in front of the new one and grown together with it
(join.py), so that the ground, the stones and the trees turn from one into the other halfway.

  blender -b -P build_roads.py                                   all of them: <Stage>/road.png and road.json
  blender -b -P build_roads.py -- Highmarch Fenlight             only these
  blender -b -P build_roads.py -- draft=C:/some/folder Fenlight  small pictures there, with the way drawn in

"WarFront" writes road.png and road.json in this folder itself: it was the first road, and the builder looks for it here.
The lands are opened and never saved. A camera is not placed by hand: the road's two ends say where in the picture they want to
be (`left`, `right`), and the camera that sees them there is worked out from its tilt.
"""
import json
import sys
from math import atan2, cos, degrees, radians, sin, tan
from pathlib import Path

import bpy
from bpy_extras.object_utils import world_to_camera_view
import numpy as np
from mathutils import Vector as V

ROOT = Path(__file__).resolve().parent
sys.path += [str(ROOT), str(ROOT.parent)]
import join
import loosekit

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DRAFT = next((Path(a[6:]) for a in ARGS if a.startswith("draft=")), None)
FOV = 43
BELOW, FRAME, TALL = .23, 2.36, 1.85                        # the runner's own frame (m): under the feet, whole, the guard
SIZE = .09                                                  # that frame as a share of the picture's height, at the road's near end

# road: x, z, height in the game's axes, from the near end to the far one. tilt: how far the camera looks down, in degrees.
# haze: colour, how thick at most, where it starts and how deep it is (m). sun: strength, colour. air: the light from everywhere.
# before: the land they come from, the piece of its road that ends where the two meet, and how far along the new road that is (0-1).
# loose: the land has pieces that the game puts in place itself (loosekit.put).
# away: spots in the picture (from the left, from below, 0-1) where a loose piece shall go, with all that stands within so many metres of it.
# beyond: the far country begins no nearer to the camera than this (m).
# sea: more water where the land's own ends too early: its height, or with a place and a size (height, x, z, metres) only a piece of it.
LANDS = {
    "WarFront": dict(
        file="SaltcoastLand2/SaltcoastLand2", road=[(11, 125, 7.8), (8, 136, 9.2), (0, 145, 10.2), (-4, 153, 10.5)], tilt=23,
        haze=("dbe3f6", .95, 75, 300), sun=(3.4, "fff0d4"), air=("b9cdf0", .85), water="2b8fc3",
        before=dict(file="AwakeningLand/AwakeningLand", road=[(18, 230, 1.6), (25.4, 233.6, 3.3), (31.4, 239, 4.9), (31.6, 246, 6.2)], back=14)),
    "SaltPans": dict(
        file="SaltPansLand/SaltPansLand", road=[(1.9, 53.2, 1.3), (3.6, 57, 1.3), (6.7, 60.1, 1.3)], tilt=18, ends=((.35, .30), (.54, .375)),
        haze=("eadcf0", .62, 60, 300), sun=(3.2, "fff0dc"), air=("c9c6f0", .8), water="cfd8f4", mirror=.75,
        before=dict(file="SaltcoastLand2/SaltcoastLand2", road=[(19.5, 189, 3), (17.5, 199, 1.5), (14, 210, .1), (13, 217, 0), (13, 225, 0)])),
    "Greenwood": dict(
        file="Greenwood/Greenwood", road=[(-12.8, -12.4, 6.9), (-7.6, -8.6, 6.8), (-1.4, -7.4, 6.2), (4.8, -5.4, 4.9), (7.4, -4.2, 4.3)], tilt=20,
        haze=("dfe6c4", .75, 45, 110), sun=(3.6, "ffecb8"), air=("bfd2c0", .8), water="5f9f9a", part=("GD_Crown", "GD_Cedar", "GD_Ivy", "GD_Trunk"), aisle=(.34, .80, 60),
        before=dict(file="SaltPansLand/SaltPansLand", road=[(-19, 121.8, 1.3), (-25, 122.4, 1.3), (-34, 122.8, 1.3), (-42, 123.1, 1.3)], wet=True, at=.6)),
    "Highmarch": dict(
        file="HighmarchLand/HighmarchLand", road=[(4, 8, 0), (9, 12.5, 1.1), (16.5, 18, 3.2), (24, 23.5, 5.4)], tilt=15,
        haze=("ead9ea", .6, 70, 330), sun=(3.2, "ffe2c4"), air=("b4c0ee", .85), water="8fb8dc",
        before=dict(file="Greenwood/Greenwood", road=[(-12.8, -12.4, 6.9), (-7.6, -8.6, 6.8), (-1.4, -7.4, 6.2), (4.8, -5.4, 4.9)])),
    "MusterGround": dict(
        file="MusterGroundLand/MusterGroundLand", road=[(0, -27, -2.9), (.4, -20, -1.5), (0, -15.4, 0), (0, -7, 0)], tilt=17, beyond=165,
        haze=("d5dcf0", .6, 70, 330), sun=(3.2, "ffe2c4"), air=("b4c0ee", .85), water="8fb8dc",
        before=dict(file="HighmarchLand/HighmarchLand", road=[(4, 8, 0), (9, 12.5, 1.1), (16.5, 18, 3.2), (24, 23.5, 5.4)], gone=150, back=45)),
    "BuriedPass": dict(
        file="BuriedPassLand/BuriedPassLand", road=[(-1.4, 79, 7.9), (2.6, 86, 9), (10, 92.6, 10.2), (18.4, 96.8, 11.2)], tilt=17,
        haze=("cdc6ea", .62, 60, 280), sun=(2.8, "ffe4dc"), air=("a9aee6", .85), water="8fa8dc",
        before=dict(file="MusterGroundLand/MusterGroundLand", road=[(0, -6, 0), (0, 4, 0), (0, 12, 0), (0, 16, 0), (-.4, 21, .7), (0, 24, 1.3)], low=True, gone=150, back=45)),
    "TangledMile": dict(
        file="TangledMileLand/TangledMileLand", road=[(-33, -4, .7), (-28, -1, 0), (-22, 1, 0), (-15, 2, 0)], tilt=15,
        haze=("b9aee6", .6, 60, 300), sun=(3.0, "ffdcc8"), air=("a79ee6", .9), water="8fa8dc",
        before=dict(file="BuriedPassLand/BuriedPassLand", road=[(-1.4, 79, 7.9), (2.6, 86, 9), (10, 92.6, 10.2), (18.4, 96.8, 11.2)])),
    "Ashforge": dict(
        file="AshforgeLand/AshforgeLand", road=[(2, 42, 3), (9, 43, 3), (14.4, 45.4, 2.5), (19, 45.6, 1.8), (22, 45.2, 1.4)], tilt=14,
        haze=("f2d6cc", .8, 48, 170), sun=(3.3, "ffdcb0"), air=("d6b8d2", .75), water="6fa8b0",
        before=dict(file="TangledMileLand/TangledMileLand", road=[(18.6, 58, 18.7), (18.6, 61, 18.8), (21.4, 66, 19.1), (26, 70.4, 19.3), (28.6, 74.4, 19.2)], turn=-.1, at=.36)),
    "LastSpan": dict(
        file="LastSpanLand/LastSpanLand", loose=dict(land="LastSpan"), road=[(1, 86, 9.4), (.6, 89, 9.4), (0, 97.4, 10.5), (0, 108, 10.5)], tilt=15,
        haze=("dcc8c4", .6, 60, 300), sun=(3.2, "ffd8a8"), air=("c8b4d8", .85), water="6fa8b0",
        before=dict(file="AshforgeLand/AshforgeLand", road=[(1, 29, 3), (5, 21, 1.9), (5.4, 13, .9), (1, 6, .4)], shore=.5, turn=-.3, gone=150)),
    "Fenlight": dict(
        file="FenlightLand/FenlightLand", road=[(1.5, 4, 1), (5, 12, 1), (8.6, 20.5, 1), (11, 27, 1)], tilt=17, sea=-.03,
        haze=("8f8cc4", .6, 60, 300), sun=(2.8, "ffc08c"), air=("9a9ee0", 1.), water="6f86c8", mirror=.6,
        before=dict(file="LastSpanLand/LastSpanLand", loose=dict(land="LastSpan"), road=[(0, 140, 10.5), (0, 131, 10.5), (0, 122, 10.5), (0, 113, 10.5)], shore=.5, back=45, clear=.285)),
    "FenFerry": dict(
        file="FenFerry/FenFerry", loose=dict(land="FenFerry", down="west"), road=[(-38, 4, 1.3), (-34, 1.6, 1.4), (-28, 0, 1.6), (-19, 0, 1.6), (-10, 0, 1.6)], tilt=17, sea=-.03, away=((.461, .138, 3),), ends=((.275, .285), (.60, .385)),
        haze=("8f8cc4", .6, 60, 300), sun=(2.8, "ffc08c"), air=("9a9ee0", 1.), water="6f86c8", mirror=.6,
        before=dict(file="FenlightLand/FenlightLand", road=[(1.6, 6.4, 1), (6.4, 11.4, 1), (8.6, 17, 1), (9.6, 21.6, 1)], wet=True, at=.24, gone=10, clear=.25, over=3, front=42, posts=True)),
    "LostValley": dict(
        file="LostValleyLand/LostValleyLand", road=[(-12.6, 6, 15.1), (-12, 9, 14.8), (-5, 16, 13.6), (0, 24, 12.4)], tilt=17, sea=(12.1, 46, -8, 60), away=((.503, .493, 2.5), (.533, .385, 1)), ends=((.36, .285), (.60, .385)),
        haze=("e6d2ee", .5, 70, 330), sun=(3.6, "ffe2c0"), air=("c4b8ec", .8), water="6f9fc8",
        before=dict(file="FenFerry/FenFerry", loose=dict(land="FenFerry", x=60., down="east"), road=[(74, 0, 1.6), (84, 0, 1.6), (92, 1.5, 1.4), (99, 6, 1.3), (103, 9.5, 1.2)], wet=True, at=.68, clear=.36)),
    "OldCapital": dict(
        file="OldCapitalLand/OldCapitalLand", road=[(-1.6, -8, 20), (-1.7, -3, 20), (-1.1, 3, 20), (-.3, 9, 20)], tilt=5, ends=((.40, .17), (.50, .325)),
        haze=("b49ad6", .5, 70, 300), sun=(3., "fff0dc"), air=("b3a2ea", .8), water="7a68b8", mirror=.8,
        before=dict(file="LostValleyLand/LostValleyLand", road=[(-12.6, 6, 15.1), (-12, 9, 14.8), (-5, 16, 13.6), (0, 24, 12.4)])),
}


LANDS_WATER = {land["file"]: land for land in LANDS.values()}    # how a land's own water looks


def at(x, y, z):
    return V((-x, -z, y))


def lin(c):
    c = [int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in c)


def between(points, n):
    """n points evenly along the road, rounded (Catmull-Rom)."""
    p = [V(q) for q in points]
    p = [p[0] * 2 - p[1], *p, p[-1] * 2 - p[-2]]
    fine = []
    for i in range(1, len(p) - 2):
        for k in range(20):
            t = k / 20
            a, b, c, d = p[i - 1:i + 3]
            fine.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    fine.append(p[-2])
    far = [0]
    for a, b in zip(fine, fine[1:]):
        far.append(far[-1] + (b - a).length)
    out = []
    for k in range(n):
        want = far[-1] * k / (n - 1)
        i = min(range(len(far)), key=lambda j: abs(far[j] - want))
        out.append(fine[i])
    return out


def camera(near, far, tilt, left=(.30, .29), right=(.585, .385)):
    """
    Where the camera must stand to see `near` at `left` and `far` at `right`, looking down by `tilt`. Two things are free,
    its bearing and its distance; the best pair is searched for. -> (place, bearing)
    """
    up, side = tan(radians(FOV / 2)), tan(radians(FOV / 2)) * 16 / 9
    p, best = radians(tilt), None
    for b in range(-180, 180, 2):
        turn = radians(b)
        ahead = V((sin(turn) * cos(p), cos(turn) * cos(p), -sin(p)))            # x east, z north, height
        across = V((cos(turn), -sin(turn), 0))
        over = across.cross(ahead)
        d = far - near
        for deep in range(20, 80):
            away = deep + d.dot(ahead)
            if away < 5:
                continue
            x = ((left[0] - .5) * 2 * side * deep + d.dot(across)) / (2 * side * away) + .5
            y = ((left[1] - .5) * 2 * up * deep + d.dot(over)) / (2 * up * away) + .5
            miss = (x - right[0]) ** 2 + ((y - right[1]) * 1.5) ** 2
            if best is None or miss < best[0]:
                eye = near - ahead * deep - across * ((left[0] - .5) * 2 * side * deep) - over * ((left[1] - .5) * 2 * up * deep)
                best = miss, eye, turn, deep
    return best[1:]


def painted(m, land):
    """The game's own vertex colours; what shines or is sky keeps its light."""
    kind = m.name.split(".")[0].split("_")[-1].rstrip("0123456789")
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    end = nt.nodes.new("ShaderNodeOutputMaterial")
    attr = nt.nodes.new("ShaderNodeVertexColor")
    attr.layer_name = "Shade"
    if kind == "water":
        s = nt.nodes.new("ShaderNodeBsdfPrincipled")
        s.inputs["Base Color"].default_value = (*lin(land["water"]), 1)
        s.inputs["Roughness"].default_value = .1
        s.inputs["Metallic"].default_value = land.get("mirror", .25)
        nt.links.new(s.outputs[0], end.inputs[0])
        return
    if kind == "molten":                                    # its colours are orders to the game's shader, not paint
        s, noise, ramp = (nt.nodes.new(n) for n in ("ShaderNodeEmission", "ShaderNodeTexNoise", "ShaderNodeValToRGB"))
        noise.inputs["Scale"].default_value = 9
        ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (*lin("d8552a"), 1), (*lin("ffc268"), 1)
        ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[1].position = .38, .68
        nt.links.new(noise.outputs[0], ramp.inputs[0])
        nt.links.new(ramp.outputs[0], s.inputs[0])
        nt.links.new(s.outputs[0], end.inputs[0])
        return
    if kind in ("sky", "cloud", "glow", "light", "fire"):
        s = nt.nodes.new("ShaderNodeEmission")
        s.inputs[1].default_value = dict(sky=1., cloud=.95, glow=1.6, light=2.2, fire=2.2)[kind]
    else:
        s = nt.nodes.new("ShaderNodeBsdfDiffuse")
    nt.links.new(attr.outputs[0], s.inputs[0])
    nt.links.new(s.outputs[0], end.inputs[0])


def take_away(scene, cam, spots):
    """The loose piece that is seen at a spot of the picture, and what stands around it."""
    for x, y, round_ in spots:
        a, b, c, _ = [cam.matrix_world @ v for v in cam.data.view_frame(scene=scene)]   # right top, right bottom, left bottom
        way = (c + (b - c) * x + (a - b) * y - cam.matrix_world.translation).normalized()
        spot, seen = cam.matrix_world.translation.copy(), None
        for _ in range(60):
            hit, spot, _, face, o, turn = scene.ray_cast(bpy.context.evaluated_depsgraph_get(), spot + way * .02, way)
            if not hit or not o.hide_render:
                seen = o if hit else None
                break
        print(f"    away at {x}, {y}: {seen and seen.name}")
        if not seen:
            continue
        place = lambda some: turn @ (sum((v.co for v in some), V()) / len(some))
        own = join.islands(seen.data)
        piece = own == own[seen.data.polygons[face].vertices[0]]
        middle = place([v for v, p in zip(seen.data.vertices, piece) if p])
        for o in list(scene.objects):
            if o.type != "MESH" or o.hide_render or not o.data.vertices or (o != seen and (join.is_ground(o) or not round_)):
                continue
            if o == seen and not round_:
                gone = piece
            else:
                own = join.islands(o.data)
                co, many = join.read(o.data), np.bincount(own)
                turned = np.array(o.matrix_world)
                co = co @ turned[:3, :3].T + turned[:3, 3]
                far = np.hypot(np.bincount(own, co[:, 0]) / many - middle.x, np.bincount(own, co[:, 1]) / many - middle.y)
                wide = np.zeros(len(many))
                np.maximum.at(wide, own, np.hypot(co[:, 0] - middle.x, co[:, 1] - middle.y))
                gone = ((far < round_) & (wide < round_ * 2.5))[own]
            if gone.any():
                o.data = o.data.copy() if o.data.users > 1 else o.data
                join.drop(o.data, gone)
        bpy.context.view_layer.update()


def build(name):
    land = LANDS[name]
    bpy.ops.wm.open_mainfile(filepath=str(ROOT.parent / (land["file"] + ".blend")))
    scene = bpy.context.scene
    if land.get("loose"):
        loosekit.put(list(scene.objects), **land["loose"])
    points = between([(x, z, y) for x, z, y in land["road"]], 41)
    before = land.get("before")
    if before:
        joint = join.Joint(points, between(before["road"], 41), before.get("at", .5))
        points = joint.points
    points = between(points, 7)
    eye, turn, deep = camera(points[0], points[-1], land["tilt"], *land.get("ends", ()))
    figure = SIZE * 2 * tan(radians(FOV / 2)) * deep * TALL / FRAME
    cam = bpy.data.objects.new("Eye", bpy.data.cameras.new("Eye"))
    cam.data.sensor_fit, cam.data.angle, cam.data.clip_end = "VERTICAL", radians(FOV), 6000
    scene.collection.objects.link(cam)
    scene.camera = cam
    p = radians(land["tilt"])
    cam.location = at(eye.x, eye.z, eye.y)
    aim = V((sin(turn) * cos(p), cos(turn) * cos(p), -sin(p)))
    cam.rotation_euler = at(aim.x, aim.z, aim.y).to_track_quat("-Z", "Y").to_euler()
    scene.render.resolution_x, scene.render.resolution_y = (960, 540) if DRAFT else (2048, 1152)
    bpy.context.view_layer.update()

    if before:
        ahead = V((sin(turn), cos(turn)))
        joint.grow(ROOT.parent / (before["file"] + ".blend"), V((eye.x, eye.y)), ahead, deep, before, scene, cam)
        points = between(joint.points, 7)
    if "sea" in land:
        high, x, z, wide = land["sea"] if isinstance(land["sea"], tuple) else (land["sea"], 0, 0, 2400)
        bpy.ops.mesh.primitive_plane_add(size=wide, location=at(x, high, z))
        for o in scene.objects:                             # the sky stands on it all around
            if wide > 1000 and o.type == "MESH" and join.kind(o) == "sky":
                o.scale *= 3
        more = bpy.data.materials.new("Sea_water")
        bpy.context.object.data.materials.append(more)
        if before and joint.level is not None and wide < 1000:
            joint.old_paint.add(more)
    for m in bpy.data.materials:
        painted(m, LANDS_WATER.get(before["file"], land) if before and m in joint.old_paint else land)
    for o in scene.objects:
        if o.type != "MESH":
            continue
        # The sky is a painted dome: the sun has to come in through it.
        if any(m and m.name.split(".")[0].endswith(("_sky", "_cloud", "_far", "_glow", "_light")) for m in o.data.materials):
            o.visible_shadow = False
        corners = [o.matrix_world @ V(c) for c in o.bound_box]
        middle = sum(corners, V()) / 8
        if any(m and m.name.split(".")[0].endswith("unseen") for m in o.data.materials):
            o.hide_render = True
        # Parts that the game puts in place itself lie round the origin.
        elif name == "Ashforge" and max(c.xy.length for c in corners) < 13 and "_Land" not in o.name and "_Cliff" not in o.name:
            o.hide_render = True
        elif o.name.startswith(land.get("part", ("?",))):
            # Trees between us and the road step aside, and in the middle those behind it too: there the land has to be seen.
            reach = (middle - cam.location).dot(cam.matrix_world.to_quaternion() @ V((0, 0, -1)))
            x0, x1, far = land.get("aisle", (2, 2, 0))
            o.hide_render = o.hide_render or reach < deep + (far if x0 < world_to_camera_view(scene, cam, middle).x < x1 else 6)

    take_away(scene, cam, land.get("away", ()))
    for o in scene.objects:
        if "beyond" in land and o.type == "MESH" and join.kind(o) == "far":
            co = join.read(o.data) + np.array(o.matrix_world.translation)
            far = np.hypot(co[:, 0] - cam.location.x, co[:, 1] - cam.location.y)
            join.drop(o.data, far < land["beyond"])
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy, sun.data.color, sun.data.angle = land["sun"][0], lin(land["sun"][1]), radians(4)
    sun.rotation_euler = (radians(50), radians(-8), cam.rotation_euler.z + radians(land.get("sunward", 52)))
    scene.collection.objects.link(sun)
    scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    back = scene.world.node_tree.nodes["Background"]
    back.inputs[0].default_value, back.inputs[1].default_value = (*lin(land["air"][0]), 1), land["air"][1]
    colour, most, start, depth = land["haze"]
    scene.world.mist_settings.start, scene.world.mist_settings.depth = start, depth
    scene.view_layers[0].use_pass_mist = True
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.eevee.use_raytracing = True
    scene.eevee.taa_render_samples = 16 if DRAFT else 48
    scene.view_settings.view_transform = "Standard"

    scene.use_nodes = True
    nt = scene.node_tree
    nt.nodes.clear()
    layers, mix, air, brush, out = (nt.nodes.new(n) for n in ("CompositorNodeRLayers", "CompositorNodeMixRGB", "CompositorNodeMath", "CompositorNodeKuwahara", "CompositorNodeComposite"))
    air.operation = "MULTIPLY"
    air.inputs[1].default_value = most
    mix.inputs[2].default_value = (*lin(colour), 1)
    brush.variation = "ANISOTROPIC"
    brush.inputs["Size"].default_value = 4 if DRAFT else 8
    nt.links.new(layers.outputs["Mist"], air.inputs[0])
    nt.links.new(air.outputs[0], mix.inputs[0])
    nt.links.new(layers.outputs["Image"], mix.inputs[1])
    nt.links.new(mix.outputs[0], brush.inputs["Image"])
    nt.links.new(brush.outputs[0], out.inputs[0])

    path, hidden = [], []
    graph = bpy.context.evaluated_depsgraph_get()
    for q in points:
        foot, head = (world_to_camera_view(scene, cam, at(q.x, q.z + y, q.y)) for y in (0, figure))
        whole = (head.y - foot.y) * FRAME / TALL
        path.append(dict(x=round(foot.x, 4), y=round(foot.y - whole * BELOW / FRAME, 4), z=round(whole, 4)))
        goal = at(q.x, q.z + figure * .5, q.y)
        way = goal - cam.location
        spot, seen = cam.location.copy(), None
        for _ in range(60):                                 # past everything that isn't drawn
            hit, spot, _, _, o, _ = scene.ray_cast(graph, spot + way.normalized() * .02, way.normalized(), distance=(goal - spot).length)
            if not hit or not o.hide_render:
                seen = o.name if hit else None
                break
        hidden.append(seen)
    print(f"ROAD {name}: eye ({eye.x:.0f}, {eye.z:.0f}, {eye.y:.0f}) bearing {degrees(turn):.0f} away {deep} figure {figure:.1f} m; hidden by {hidden}")
    print("   ", [(q["x"], q["y"], q["z"]) for q in path])

    if DRAFT:
        for q in points:                                    # the way, drawn in
            bpy.ops.mesh.primitive_uv_sphere_add(radius=.35, location=at(q.x, q.z + .3, q.y))
            red = bpy.data.materials.new("Red")
            red.use_nodes = True
            red.node_tree.nodes["Principled BSDF"].inputs["Emission Color"].default_value = (1, 0, 0, 1)
            red.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"].default_value = 3
            bpy.context.object.data.materials.append(red)
        scene.render.filepath = str(DRAFT / f"road_{name}.png")
    else:
        folder = ROOT if name == "WarFront" else ROOT / name
        folder.mkdir(exist_ok=True)
        (folder / "road.json").write_text(json.dumps(dict(path=path), indent=1), encoding="utf-8")
        scene.render.filepath = str(folder / "road.png")
    bpy.ops.render.render(write_still=True)


for stage in [a for a in ARGS if a in LANDS] or LANDS:
    build(stage)
