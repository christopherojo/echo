"""
Renders painted Kuwahara aerial road travel cards (road.png, 1920x1080) and projected 2D runner paths (road.json)
for the remaining campaign stages: Highmarch, BuriedPass, Ashforge, Fenlight, and Greenwood.

Each card opens that stage's real Blender landscape, applies vertex-color matte shading + emission lights + mist haze
+ anisotropic Kuwahara painterly filtering (matching TravelCard/build.py and TravelCard/SaltPans/), and projects
the stage's actual road waypoints into normalised [0..1] screen coordinates with silhouette height scaling.

  blender -b --python-exit-code 1 -P build_all_roads.py
  blender -b --python-exit-code 1 -P build_all_roads.py -- draft          (960x540 quick pass)
  blender -b --python-exit-code 1 -P build_all_roads.py -- Highmarch      (render subset by name)
"""
import json
import sys
from math import radians
from pathlib import Path

import bpy
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Vector as V

ROOT = Path(__file__).resolve().parent
CLAUDE = ROOT.parent
EXTRA_ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DRAFT = "draft" in EXTRA_ARGS
ONLY = [a for a in EXTRA_ARGS if a != "draft"]

BELOW, FRAME, TALL = 0.23, 2.36, 1.85   # matches TravelCard/build.py runner silhouette framing


def at(x, y, z):
    """Unity (x east, y up, z north) -> Blender (-x, -z, y)."""
    return V((-x, -z, y))


def lin(hex_str):
    vals = [int(hex_str[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in vals)


def aim(cam, eye, look):
    cam.location = eye
    cam.rotation_euler = (look - eye).to_track_quat("-Z", "Y").to_euler()


def make_camera(fov, clip_end=2400.0):
    cam = bpy.data.objects.new("TravelEye", bpy.data.cameras.new("TravelEye"))
    cam.data.sensor_fit = "VERTICAL"
    cam.data.angle = radians(fov)
    cam.data.clip_start = 0.5
    cam.data.clip_end = clip_end
    bpy.context.scene.collection.objects.link(cam)
    bpy.context.scene.camera = cam
    return cam


def style_materials(stage):
    """Configures every material in the blend for clean painterly Eevee rendering."""
    emit_keys = stage.get("emit_keys", ("sky", "light", "glow", "fire", "molten"))
    water_deep = stage.get("water_deep", "2b6f8c")
    water_foam = stage.get("water_foam", "d8ecff")
    molten_boost = stage.get("molten_boost", 1.85)
    light_boost = stage.get("light_boost", 1.65)
    water_emit = stage.get("water_emit", False)

    # Check which materials are used on meshes that actually have a "Shade" color attribute.
    has_shade = set()
    for obj in bpy.data.objects:
        if obj.type == "MESH" and obj.data and "Shade" in obj.data.color_attributes:
            for mat in obj.data.materials:
                if mat:
                    has_shade.add(mat.name)

    for mat in bpy.data.materials:
        lname = mat.name.lower()
        if "unseen" in lname or "shaft" in lname:
            continue

        # Preserve pre-configured non-Shade materials (e.g., Greenwood kit GW_* materials).
        if mat.name not in has_shade:
            continue

        mat.use_nodes = True
        nt = mat.node_tree
        nt.nodes.clear()
        attr = nt.nodes.new("ShaderNodeVertexColor")
        attr.layer_name = "Shade"
        end = nt.nodes.new("ShaderNodeOutputMaterial")

        if any(k in lname for k in emit_keys):
            emit = nt.nodes.new("ShaderNodeEmission")
            if "sky" in lname:
                emit.inputs["Strength"].default_value = 1.0
                nt.links.new(attr.outputs[0], emit.inputs["Color"])
            elif "molten" in lname:
                # Ashforge molten slag uses vertex channels for heat/flow; map Red channel into fiery orange-gold.
                split = nt.nodes.new("ShaderNodeSeparateColor")
                ramp = nt.nodes.new("ShaderNodeValToRGB")
                ramp.color_ramp.elements[0].color = (*lin("d9480f"), 1.0)
                ramp.color_ramp.elements[0].position = 0.1
                ramp.color_ramp.elements[1].color = (*lin("ffb84d"), 1.0)
                ramp.color_ramp.elements[1].position = 0.85
                emit.inputs["Strength"].default_value = molten_boost
                nt.links.new(attr.outputs[0], split.inputs[0])
                nt.links.new(split.outputs[0], ramp.inputs[0])
                nt.links.new(ramp.outputs[0], emit.inputs["Color"])
            else:
                emit.inputs["Strength"].default_value = light_boost
                nt.links.new(attr.outputs[0], emit.inputs["Color"])
            nt.links.new(emit.outputs[0], end.inputs[0])
        elif "water" in lname:
            # Echo/Water stores foam/flow in vertex color channels (not literal RGB); map Red to deep->foam ramp.
            split = nt.nodes.new("ShaderNodeSeparateColor")
            ramp = nt.nodes.new("ShaderNodeValToRGB")
            ramp.color_ramp.elements[0].color = (*lin(water_deep), 1.0)
            ramp.color_ramp.elements[0].position = 0.15
            ramp.color_ramp.elements[1].color = (*lin(water_foam), 1.0)
            ramp.color_ramp.elements[1].position = 0.92
            nt.links.new(attr.outputs[0], split.inputs[0])
            nt.links.new(split.outputs[0], ramp.inputs[0])
            if water_emit:
                emit = nt.nodes.new("ShaderNodeEmission")
                emit.inputs["Strength"].default_value = 0.9
                nt.links.new(ramp.outputs[0], emit.inputs["Color"])
                nt.links.new(emit.outputs[0], end.inputs[0])
            else:
                bsdf = nt.nodes.new("ShaderNodeBsdfDiffuse")
                nt.links.new(ramp.outputs[0], bsdf.inputs[0])
                nt.links.new(bsdf.outputs[0], end.inputs[0])
        else:
            bsdf = nt.nodes.new("ShaderNodeBsdfDiffuse")
            nt.links.new(attr.outputs[0], bsdf.inputs[0])
            nt.links.new(bsdf.outputs[0], end.inputs[0])


def hide_unwanted(stage):
    hide_exact = {n.lower() for n in stage.get("hide", ())}
    hide_prefixes = tuple(p.lower() for p in stage.get("hide_prefix", ()))
    clip_trunks_south_of_z = stage.get("clip_trunks_south_of_z")

    # For Greenwood: locate crown positions so crownless foreground trunks blocking the camera are hidden.
    crown_xy = []
    if clip_trunks_south_of_z is not None:
        for obj in bpy.data.objects:
            if obj.name.startswith("GD_Crown.") and not obj.hide_render:
                crown_xy.append((obj.location.x, obj.location.y))

    for obj in bpy.data.objects:
        lname = obj.name.lower()
        if lname in hide_exact or (hide_prefixes and any(lname.startswith(p) for p in hide_prefixes)):
            obj.hide_render = True
        if obj.type == "MESH" and obj.data:
            if any(m and ("unseen" in m.name.lower() or "shaft" in m.name.lower()) for m in obj.data.materials):
                obj.hide_render = True
        if obj.type == "LIGHT" or obj.type == "CAMERA":
            obj.hide_render = True

        # Hide bare crownless trunks in front of the aerial camera in Greenwood.
        if clip_trunks_south_of_z is not None and (obj.name.startswith("GD_Trunk.") or obj.name.startswith("GD_Cedar.")):
            unity_z = -obj.location.y
            has_crown = any(abs(obj.location.x - cx) < 0.25 and abs(obj.location.y - cy) < 0.25 for cx, cy in crown_xy)
            if unity_z < clip_trunks_south_of_z or not has_crown:
                obj.hide_render = True


def render_stage(stage):
    name = stage["name"]
    blend_path = CLAUDE / stage["blend"]
    out_dir = ROOT / name
    out_dir.mkdir(parents=True, exist_ok=True)

    print(f"[TravelCard] Rendering {name} from {blend_path} ...")
    bpy.ops.wm.open_mainfile(filepath=str(blend_path))
    scene = bpy.context.scene

    for obj in list(scene.objects):
        if obj.type in ("LIGHT", "CAMERA"):
            bpy.data.objects.remove(obj, do_unlink=True)

    hide_unwanted(stage)
    style_materials(stage)

    if "floor_plane" in stage:
        fp = stage["floor_plane"]
        bpy.ops.mesh.primitive_plane_add(size=fp["size"], location=at(*fp["at"]))
        plane = bpy.context.object
        mat = bpy.data.materials.new(f"{name}_Floor")
        mat.use_nodes = True
        nt = mat.node_tree
        nt.nodes.clear()
        emit = nt.nodes.new("ShaderNodeEmission")
        emit.inputs["Color"].default_value = (*lin(fp["color"]), 1.0)
        emit.inputs["Strength"].default_value = 0.9
        end = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(emit.outputs[0], end.inputs[0])
        plane.data.materials.append(mat)

    sun = bpy.data.objects.new("TravelSun", bpy.data.lights.new("TravelSun", "SUN"))
    sun.data.energy = stage["sun_energy"]
    sun.data.color = stage["sun_color"]
    sun.data.angle = radians(4)
    sun.rotation_euler = tuple(radians(a) for a in stage["sun_rot"])
    scene.collection.objects.link(sun)

    fill = bpy.data.objects.new("TravelFill", bpy.data.lights.new("TravelFill", "SUN"))
    fill.data.energy = stage.get("fill_energy", 0.55)
    fill.data.color = stage.get("fill_color", (0.78, 0.84, 1.0))
    fill.data.use_shadow = False
    fill.rotation_euler = (radians(55), radians(10), radians(125))
    scene.collection.objects.link(fill)

    cam = make_camera(stage["fov"])
    aim(cam, at(*stage["eye"]), at(*stage["look"]))

    scene.world = bpy.data.worlds.new(f"{name}_World")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (*lin(stage["sky_color"]), 1.0)
    bg.inputs[1].default_value = stage.get("sky_energy", 0.85)
    scene.world.mist_settings.start = stage["mist_start"]
    scene.world.mist_settings.depth = stage["mist_depth"]
    scene.view_layers[0].use_pass_mist = True

    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.exposure = stage.get("exposure", 0.0)
    scene.render.resolution_x, scene.render.resolution_y = (960, 540) if DRAFT else (1920, 1080)
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"

    scene.use_nodes = True
    nt = scene.node_tree
    nt.nodes.clear()
    layers = nt.nodes.new("CompositorNodeRLayers")
    air = nt.nodes.new("CompositorNodeMath")
    haze = nt.nodes.new("CompositorNodeMixRGB")
    brush = nt.nodes.new("CompositorNodeKuwahara")
    out = nt.nodes.new("CompositorNodeComposite")

    air.operation = "MULTIPLY"
    air.inputs[1].default_value = stage.get("mist_amount", 0.52)
    haze.inputs[2].default_value = (*lin(stage["haze_color"]), 1.0)
    brush.variation = "ANISOTROPIC"
    brush.inputs["Size"].default_value = 4 if DRAFT else stage.get("brush_size", 6)

    nt.links.new(layers.outputs["Mist"], air.inputs[0])
    nt.links.new(air.outputs[0], haze.inputs[0])
    nt.links.new(layers.outputs["Image"], haze.inputs[1])
    nt.links.new(haze.outputs[0], brush.inputs["Image"])
    nt.links.new(brush.outputs[0], out.inputs[0])

    scene.render.filepath = str(out_dir / "road.png")
    bpy.ops.render.render(write_still=True)

    figure = stage.get("figure", 6.2)
    min_scale = stage.get("min_scale", 0.036)
    max_scale = stage.get("max_scale", 0.092)
    points = []
    for x, y, z in stage["road"]:
        foot = world_to_camera_view(scene, cam, at(x, y, z))
        head = world_to_camera_view(scene, cam, at(x, y + figure, z))
        whole = max(min_scale, min(max_scale, (head.y - foot.y) * FRAME / TALL))
        points.append({
            "x": round(float(foot.x), 4),
            "y": round(float(foot.y - whole * BELOW / FRAME), 4),
            "z": round(float(whole), 4),
        })

    (out_dir / "road.json").write_text(json.dumps({"path": points}, indent=1), encoding="utf-8")
    xs = [p["x"] for p in points]
    ys = [p["y"] for p in points]
    zs = [p["z"] for p in points]
    print(f"[TravelCard] {name} done: {len(points)} pts | x=[{min(xs):.3f}..{max(xs):.3f}] y=[{min(ys):.3f}..{max(ys):.3f}] z=[{min(zs):.3f}..{max(zs):.3f}]")


STAGES = [
    {
        "name": "Highmarch",
        "blend": "HighmarchLand/HighmarchLand.blend",
        "eye": (6, 68, -62),
        "look": (19, 13, 56),
        "fov": 44,
        "figure": 7.5,
        "hide": ("HM_Rail", "HM_Day", "HM_Board", "HM_Car", "HM_LiftFloor", "HM_Wheel", "HM_Lever", "HM_Parcel"),
        "sun_energy": 2.9,
        "sun_color": (1.0, 0.94, 0.84),
        "sun_rot": (46, -10, -45),
        "fill_energy": 0.65,
        "fill_color": (0.76, 0.86, 1.0),
        "sky_color": "bdd0ef",
        "sky_energy": 0.9,
        "haze_color": "d8e2f5",
        "mist_start": 125,
        "mist_depth": 300,
        "mist_amount": 0.45,
        "road": [
            (2, 0.0, 6),
            (10, 1.4, 13.5),
            (20, 4.2, 20.5),
            (31, 7.8, 30),
            (38, 10.0, 41.4),
            (28, 11.6, 49.5),
            (17, 13.3, 51.8),
            (5.5, 14.5, 57.5),
            (7.4, 15.5, 70.5),
            (13.5, 18.0, 82.8),
            (26.0, 18.0, 82.8),
            (32.0, 19.0, 89.0),
            (32.0, 22.8, 100.0),
            (32.0, 25.5, 113.0),
        ],
    },
    {
        "name": "BuriedPass",
        "blend": "BuriedPassLand/BuriedPassLand.blend",
        "eye": (20, 74, -52),
        "look": (19, 8, 72),
        "fov": 45,
        "figure": 7.8,
        "hide": ("BP_Rail", "BP_Wagon", "BP_Wall", "BP_Rubble", "BP_Lump", "BP_Bars"),
        "sun_energy": 2.6,
        "sun_color": (1.0, 0.85, 0.72),
        "sun_rot": (52, -8, -52),
        "fill_energy": 0.6,
        "fill_color": (0.8, 0.78, 1.0),
        "sky_color": "c4b5df",
        "sky_energy": 0.85,
        "haze_color": "dcd0ee",
        "mist_start": 125,
        "mist_depth": 310,
        "mist_amount": 0.48,
        "road": [
            (18, -1.2, 17),
            (29, -1.6, 26),
            (32, -1.6, 33),
            (21, 0.2, 44),
            (9, 2.8, 49),
            (2, 4.4, 59),
            (-1.8, 6.8, 72),
            (3, 9.0, 86),
            (14, 10.7, 94.5),
            (26, 11.4, 99),
            (31, 12.5, 112),
            (30, 13.5, 127),
        ],
    },
    {
        "name": "Ashforge",
        "blend": "AshforgeLand/AshforgeLand.blend",
        "eye": (8, 86, -58),
        "look": (14, 7, 62),
        "fov": 45,
        "figure": 8.6,
        "hide": ("AF_Rail", "AF_Bars", "AF_Sled", "AF_Arm", "AF_Brim", "AF_Mould3", "AF_Mould4", "AF_Mould5", "AF_Mould6", "AF_Wheel"),
        "sun_energy": 2.8,
        "sun_color": (1.0, 0.84, 0.65),
        "sun_rot": (48, -12, -55),
        "fill_energy": 0.58,
        "fill_color": (0.9, 0.76, 0.94),
        "sky_color": "d5b4b2",
        "sky_energy": 0.85,
        "haze_color": "e6c3b6",
        "mist_start": 135,
        "mist_depth": 320,
        "mist_amount": 0.45,
        "molten_boost": 1.65,
        "water_deep": "457a88",
        "water_foam": "dceef2",
        "road": [
            (2, 0.4, 8),
            (5.2, 1.5, 18),
            (1, 3.0, 32),
            (4, 3.0, 42),
            (16, 2.2, 45.4),
            (26, 1.4, 44.5),
            (38, 1.4, 54),
            (52.4, 1.4, 46),
            (62, 1.4, 60.4),
            (65, 5.2, 72),
            (57, 9.0, 87),
            (46, 9.0, 99),
            (30, 8.8, 103),
            (14, 8.3, 102.5),
            (1, 7.6, 100),
        ],
    },
    {
        "name": "Fenlight",
        "blend": "FenlightLand/FenlightLand.blend",
        "eye": (4, 80, -60),
        "look": (2, 1, 72),
        "fov": 45,
        "figure": 8.4,
        "hide": ("FL_Rail", "FL_Deck"),
        "sun_energy": 2.2,
        "sun_color": (0.86, 0.82, 1.0),
        "sun_rot": (44, -6, -40),
        "fill_energy": 0.75,
        "fill_color": (0.68, 0.74, 1.0),
        "sky_color": "7c7bb8",
        "sky_energy": 0.95,
        "haze_color": "9c96ce",
        "mist_start": 130,
        "mist_depth": 310,
        "mist_amount": 0.45,
        "light_boost": 2.0,
        "water_emit": True,
        "water_deep": "212a63",
        "water_foam": "9aa8eb",
        "road": [
            (2, 1.0, 7),
            (8.5, 1.0, 17),
            (12, 1.0, 30),
            (-4, 1.0, 38),
            (-24, 1.0, 40),
            (-36, 1.0, 44),
            (-30, -1.8, 66),
            (-14, -2.2, 68),
            (2, -2.2, 64),
            (11, 0.6, 85),
            (18, 1.0, 95),
            (34, 1.0, 99),
            (36, 1.0, 116),
            (20, 1.0, 121),
            (4, 1.0, 131),
        ],
    },
    {
        "name": "Greenwood",
        "blend": "Greenwood/Greenwood.blend",
        "eye": (-4, 46, -48),
        "look": (2, 3, 24),
        "fov": 43,
        "figure": 5.2,
        "hide": ("GD_Trunk", "GD_Cedar", "GD_Ivy", "GD_Crown", "GD_Dapple", "GD_Shafts", "GD_LodgeSide", "GD_LodgeMoss", "GD_Edge"),
        "clip_trunks_south_of_z": 4.0,
        "sun_energy": 3.0,
        "sun_color": (1.0, 0.92, 0.74),
        "sun_rot": (48, -10, -50),
        "fill_energy": 0.68,
        "fill_color": (0.82, 0.92, 0.85),
        "sky_color": "c9dccb",
        "sky_energy": 0.95,
        "haze_color": "dde8d6",
        "mist_start": 75,
        "mist_depth": 185,
        "mist_amount": 0.42,
        "water_deep": "377b7c",
        "water_foam": "d6f0ea",
        "floor_plane": {"size": 1200, "at": (0, -14, 40), "color": "8aa884"},
        "road": [
            (-15.0, 6.6, -17.0),
            (-11.8, 6.9, -11.4),
            (-6.8, 7.0, -8.2),
            (2.5, 5.4, -6.2),
            (11.5, 2.9, 0.4),
            (7.5, 1.1, 6.4),
            (0.2, 0.0, 10.5),
            (0.0, 0.0, 21.0),
            (-3.5, 1.4, 32.0),
            (-0.6, 3.2, 43.0),
            (2.2, 3.55, 55.0),
            (3.0, 3.7, 61.5),
        ],
    },
]

if __name__ == "__main__":
    targets = [s for s in STAGES if not ONLY or s["name"] in ONLY]
    for stage in targets:
        render_stage(stage)
    print(f"[TravelCard] Completed {len(targets)} stage(s).")
