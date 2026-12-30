"""A small inked picture of every stage's boss, for the page between the stages: whoever gave the last blow has it with a cross over it.

  blender -b --python-exit-code 1 -P portraits.py [-- name ...]           all of them, or these: <boss>.png
  blender -b --python-exit-code 1 -P portraits.py -- test <folder> [name ...]   whole figures, to choose VIEWS by

From the models the game gets (their FBX and materials.json; the later guards from their .blend, in a pose of one of their takes), in two bands of light with a thick line round them, for it is seen small,
and cut round. cross.py draws the cross.
"""
import bpy, json, sys
from math import atan, cos, radians, sin, tan
from pathlib import Path
import numpy as np
from mathutils import Vector as V

ROOT = Path(__file__).resolve().parent
CLAUDE = ROOT.parent
TEST = Path(sys.argv[sys.argv.index("test") + 1]) if "test" in sys.argv else None
ONLY = sys.argv[sys.argv.index("test") + 2:] if TEST else sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
GUARD_LORD = dict(bark="4c3330", brass="dca956", bright="ffe097", bronze="905a33", chalk="c3ada4", ink="48384c", lime="f4d8ac", navy="2b4a86", pearl="efe2cd", skin="ad6d47", turquoise="238e99", wood="744636", vein="d3a1ff")
# file, which way we look at it (degrees round, up), how much there is to see (m), and what we take of that: middle from left and top, and size, as shares;
# then, for somebody who stands with hanging arms in the FBX, a take and how far into it, and what of the model is not to be seen
VIEWS = {
    "MillHare": ("MillHare/MillHare", 30, 8, 4., (.37, .42, .78)),
    "GuardLord": ("GuardLord/GuardLord", 30, 8, 3., (.70, .27, .44)),
    "MirrorRay": ("MirrorRay/MirrorRay", 210, 40, 18., (.51, .55, .84)),
    "BelfryStag": ("BelfryStag/BelfryStag", 210, 8, 4.2, (.38, .27, .66)),
    "ClockhornRam": ("ClockhornRam/ClockhornRam", 210, 8, 3.2, (.40, .42, .52)),
    "KilnPangolin": ("KilnPangolin/KilnPangolin", 210, 8, 4.4, (.46, .54, .70)),
    "LanternHeron": ("LanternHeron/LanternHeron", 210, 8, 15., (.45, .31, .36)),
    "ValleyHounds": ("ValleyHounds/HoundDawn", 210, 8, 3.4, (.39, .42, .44)),
    "LanternKeeper": ("LanternKeeper/LanternKeeper", 210, 8, 3., (.545, .235, .42)),
    "DrumCaptain": ("DrumCaptain/DrumCaptain", 205, 8, 4.4, (.50, .47, .55), "StrokeR", .42, ()),
    "Cablewright": ("Cablewright/Cablewright", 210, 8, 3.6, (.53, .33, .45), "Guard", .5, ()),
    "FerryWarden": ("FerryWarden/FerryWarden", 200, 8, 4., (.47, .43, .60), "Guard", .5, ("FW_Yoke",)),
}


def lin(c):
    v = [int(c.lstrip("#")[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in v) + (1,)


def flat(m, colour):
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    end, out = nt.nodes.new("ShaderNodeOutputMaterial"), nt.nodes.new("ShaderNodeEmission")
    nt.links.new(out.outputs[0], end.inputs[0])
    out.inputs[0].default_value = colour
    return nt, out


def toon(m, colour, painted):
    nt, out = flat(m, colour or (1, 1, 1, 1))
    diffuse, rgb, ramp, mult = (nt.nodes.new(n) for n in ("ShaderNodeBsdfDiffuse", "ShaderNodeShaderToRGB", "ShaderNodeValToRGB", "ShaderNodeMix"))
    ramp.color_ramp.interpolation = "CONSTANT"
    ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = lin("8f88ad"), (1, 1, 1, 1)
    ramp.color_ramp.elements[1].position = .18
    mult.data_type, mult.blend_type = "RGBA", "MULTIPLY"
    mult.inputs[0].default_value = 1
    mult.inputs[7].default_value = colour or (1, 1, 1, 1)
    if painted:
        paint = nt.nodes.new("ShaderNodeVertexColor")
        if colour:
            both = nt.nodes.new("ShaderNodeMix")
            both.data_type, both.blend_type = "RGBA", "MULTIPLY"
            both.inputs[0].default_value, both.inputs[7].default_value = 1, colour
            nt.links.new(paint.outputs[0], both.inputs[6])
            nt.links.new(both.outputs[2], mult.inputs[7])
        else:
            nt.links.new(paint.outputs[0], mult.inputs[7])
    for a, b in ((diffuse.outputs[0], rgb.inputs[0]), (rgb.outputs[0], ramp.inputs[0]), (ramp.outputs[0], mult.inputs[6]), (mult.outputs[2], out.inputs[0])):
        nt.links.new(a, b)


def posed(file, take, share, without):
    """The model out of its .blend, in one moment of a take."""
    with bpy.data.libraries.load(str(CLAUDE / f"{file}.blend")) as (there, here):
        here.objects, here.actions = list(there.objects), [take]
    parts = [o for o in here.objects if o.type == "ARMATURE" or o.parent and not o.name.startswith(without)]
    for o in parts:
        bpy.context.scene.collection.objects.link(o)
        o.hide_render = o.hide_viewport = False
        if o.type == "MESH":
            o.data.color_attributes.render_color_index = o.data.color_attributes.find("Shade")
    rig, take = next(o for o in parts if o.type == "ARMATURE"), here.actions[0]
    rig.animation_data_create().action = take
    a, b = take.frame_range
    bpy.context.scene.frame_set(round(a + (b - a) * share))


for name, (file, turn, up, tall, (across, down, share), *pose) in VIEWS.items():
    if ONLY and name not in ONLY:
        continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    if pose:
        posed(file, *pose)
    else:
        bpy.ops.import_scene.fbx(filepath=str(CLAUDE / f"{file}.fbx"), colors_type="LINEAR", use_anim=False)
    meshes = [o for o in scene.objects if o.type == "MESH"]
    paints = CLAUDE / f"{file}.materials.json"
    paints = json.loads(paints.read_text()) if paints.exists() else None
    ink = bpy.data.materials.new("Ink")
    flat(ink, lin("1a1220"))
    ink.use_backface_culling = ink.use_backface_culling_shadow = True
    corners = []
    for o in meshes:
        corners += [o.matrix_world @ V(c) for c in o.bound_box]
    least, most = (V([f(c[a] for c in corners) for a in range(3)]) for f in (min, max))
    size = most - least
    high = tall * share
    seen = set()
    for o in meshes:
        for m in o.data.materials:
            if m is None or m.name in seen:
                continue
            seen.add(m.name)
            key = m.name.split(".")[0]
            has = bool(o.data.color_attributes)
            if paints is not None and key in paints:
                p = paints[key]
                toon(m, lin(p["color"]), has and p.get("shade")) if p["kind"] == "toon" else flat(m, lin(p["color"]))
            else:
                known = GUARD_LORD.get(key.replace("TL_", ""))
                print("PAINT", name, key, known, has)
                toon(m, lin(known) if known else None, not known and has)
        slots = len(o.data.materials)
        if slots:
            o.data.materials.append(ink)
            line = o.modifiers.new("Line", "SOLIDIFY")
            line.thickness, line.offset, line.use_flip_normals, line.use_rim, line.material_offset = -high * .011 / max(o.matrix_world.to_scale()), -1, True, False, slots
    eye = V((sin(radians(turn)) * cos(radians(up)), -cos(radians(turn)) * cos(radians(up)), sin(radians(up))))
    aim = (least + most) / 2
    cam, sun = bpy.data.objects.new("Eye", bpy.data.cameras.new("Eye")), bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    for o in (cam, sun):
        scene.collection.objects.link(o)
    scene.camera = cam
    cam.data.angle, cam.data.clip_end = 2 * atan(tan(radians(8)) * share), 500
    cam.data.shift_x, cam.data.shift_y = (across - .5) / share, (.5 - down) / share
    cam.location = aim + eye * (tall / 2 / tan(radians(8)))
    cam.rotation_euler = (-eye).to_track_quat("-Z", "Y").to_euler()
    side = (-eye).cross(V((0, 0, 1))).normalized()
    sun.rotation_euler = (-(eye * .8 - side * .7 + V((0, 0, .9)))).to_track_quat("-Z", "Y").to_euler()
    sun.data.energy = 3.4
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.eevee.taa_render_samples = 32
    scene.render.film_transparent, scene.render.dither_intensity = True, 0
    scene.view_settings.view_transform = "Standard"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.resolution_x = scene.render.resolution_y = 256 if not TEST else 400
    scene.render.filepath = str((TEST or ROOT) / f"{name}.png")
    bpy.ops.render.render(write_still=True)
    picture = bpy.data.images.load(scene.render.filepath)
    wide = picture.size[0]
    a = np.array(picture.pixels[:], np.float32).reshape(wide, wide, 4)
    y, x = (np.mgrid[0:wide, 0:wide] + .5) / wide - .5
    a[..., 3] *= np.clip((.49 - np.hypot(x, y)) * wide, 0, 1)
    picture.pixels = a.ravel()
    picture.save()
    print("SIGN", name, [round(v, 2) for v in size])
