"""Pictures of the Tangled Mile as the game shows it, with the loose pieces in their places (layout.json). Run by build.py, in its names,
or by itself on the saved .blend:  blender -b TangledMileLand.blend -P views.py -- preview <folder> [only=gap,court]"""
import bpy, json, math, sys
from math import cos, pi, radians, sin
from pathlib import Path
from mathutils import Matrix, Vector as V
VIEWS_ROOT = Path(__file__).resolve().parent if "objects" not in globals() else ROOT_
LAYOUT = json.loads((VIEWS_ROOT.parents[3] / "docs/gameplay/tangled-mile/layout.json").read_text(encoding="utf-8"))
SWAP = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))                          # the game's axes to Blender's

def set_pieces():
    """Every loose piece where the game has it."""
    used = set()
    def lay(name, at, yaw=0., pitch=0., roll=0., parent=None):
        o = bpy.data.objects["TM_" + name]
        if name in used:
            o = o.copy(); bpy.context.scene.collection.objects.link(o)
        used.add(name)
        # Unity turns z first, then x, then y.
        turn = Matrix.Rotation(radians(yaw), 3, "Y") @ Matrix.Rotation(radians(pitch), 3, "X") @ Matrix.Rotation(radians(roll), 3, "Z")
        here = Matrix.Translation(SWAP @ V(at)) @ (SWAP @ turn @ SWAP.inverted()).to_4x4()
        o.matrix_world = (parent @ here) if parent else here
        return o.matrix_world.copy()
    L, C = LAYOUT, LAYOUT["course"]
    for n, pair in enumerate(L["snatchers"]["pairs"] + C["snatchers"]):
        shut = n in (1, 5)
        for side, more in (("left", 0), ("right", 180)):
            at, yaw = pair[side], pair["yaw"] + more
            lay("SnatcherBase", at, yaw)
            arm = lay("SnatcherArm", (at[0], at[1] + .35, at[2]), yaw, roll=-38 if shut else 22)
            lay("SnatcherTip", (0, 1.45, 0), roll=-62 if shut else 30, parent=arm)
    for place, kind in ((L["knot"], "Knot"), (C["knot"], "Knot")):
        here = lay(kind, place["at"], place["yaw"])
        lay("KnotCore", (0, 1.35, -.15), parent=here)
    for hammer, turn in zip(L["hammers"]["pair"], (-14, -14)):
        at = hammer["at"]
        lay("HammerPost", at, hammer["yaw"]); lay("Hammer", (at[0], at[1] + 1.05, at[2]), hammer["yaw"], pitch=turn)
    lay("Plate", L["hammers"]["plate"])
    for name, g in (("HammerGate", L["hammers"]["gate"]), ("StartGate", C["start"]["gate"]), ("ExitGate", L["exit"]["gate"])):
        lay(name, g["at"], g["yaw"])
    for at in C["start"]["lamps"]:
        lay("StartLamp", at)
    for seal_ in L["exit"]["seals"]:
        lay(seal_["fbx"][3:], seal_["at"], seal_["yaw"])
    for move in C["moving"]:
        lay("Moving", move["from"])
    bell = C["bell"]["at"]
    lay("BellPost", bell); lay("Bell", (bell[0], bell[1] + 2.55, bell[2]))
    lay("MarkPost", C["start"]["mark_post"]); lay("ClockBoard", C["clock"]["main"])
    for found in L["seals_to_find"]:
        lay("CourierSeal", found["at"])
    for hurdle in C["hurdles"]:
        lay("Hurdle", hurdle["at"], hurdle["yaw"])
    foot = C["slide"]["path"][-1]
    lay("SlideLight", (foot[0], foot[1] + .5, foot[2] - .2))
    park = V((0, 0, -200))
    for name in ("RootBridge", "KnotBent", "KnotBroken", "KnotPiece", "Milestone", "PostHorn"):
        bpy.data.objects["TM_" + name].matrix_world = Matrix.Translation(park); bpy.data.objects["TM_" + name].hide_render = True

def people(places):
    """A man's size, in the players' colours."""
    for k, (x, y, z) in enumerate(places):
        bpy.ops.mesh.primitive_uv_sphere_add(radius=.38, location=(-x, -z, y + .95))
        o = bpy.context.object
        o.scale.z = 2.4
        o.data.materials.append(bpy.data.materials["Player%d" % (k % 2)])

if "objects" in globals():
    objects["TM_Rail"].hide_render = objects["TM_Rail"].hide_viewport = True
    set_pieces()
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT_ / "TangledMileLand.blend"), compress=True)
if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    for m in list(bpy.data.materials):
        if not m.name.startswith("TM_"):
            continue
        m.use_nodes = True
        nt = m.node_tree
        nt.nodes.clear()
        attr, end = nt.nodes.new("ShaderNodeVertexColor"), nt.nodes.new("ShaderNodeOutputMaterial")
        attr.layer_name = "Shade"
        lit = m.name.split(".")[0] in ("TM_light", "TM_glow", "TM_core", "TM_sky")
        shader = nt.nodes.new("ShaderNodeEmission" if lit else "ShaderNodeBsdfDiffuse")
        if lit:
            shader.inputs[1].default_value = {"TM_light": 2.2, "TM_glow": 1.5, "TM_core": 1.3, "TM_sky": 1.}[m.name.split(".")[0]]
        nt.links.new(attr.outputs[0], shader.inputs[0]); nt.links.new(shader.outputs[0], end.inputs[0])
    for k, c in enumerate(((.95, .42, .08, 1), (.05, .55, .8, 1))):
        m = bpy.data.materials.new("Player%d" % k); m.use_nodes = True
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = c
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy, sun.data.color = 3.9, (.98, .86, .9)                      # AtmosphereBuilder.ApplyMile
    sun.rotation_euler = V((-.574, -.555, -.602)).to_track_quat("-Z", "Y").to_euler()
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.sensor_fit, cam.data.angle, cam.data.clip_end = "VERTICAL", radians(40), 2000
    for o in (sun, cam):
        scene.collection.objects.link(o)
    scene.camera, scene.world = cam, bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.52, .5, .78, 1)
    scene.world.node_tree.nodes["Background"].inputs[1].default_value = 1.05
    scene.render.engine, scene.view_settings.view_transform = "BLENDER_EEVEE_NEXT", "Standard"
    scene.render.resolution_x, scene.render.resolution_y = 1120, 630
    C = LAYOUT["course"]
    where = {p["name"]: p["at"] for p in C["places"]}
    def shot(name, at, pitch=29., back=20.5, below=0.):
        return name, at, pitch, back, below
    shots = [shot("00-arrival", LAYOUT["arrival"]["at"])] + [shot("v-" + v["name"].lower(), v["at"], v["pitch"], v["distance"], v["below"]) for v in LAYOUT["camera"]["views"]] + [
        shot("01-way-in", (-43, 4.4, -8)), shot("02-hollow", LAYOUT["hollow"]["at"]), shot("03-gap", (-10, .5, 2)), shot("04-far-bank", (-1, 1.5, 3)), shot("05-lane", (4.9, 2.8, 10)), shot("06-landing", (7, 4, 19.6)), shot("07-knot", (17, 4.9, 17.8)),
        shot("08-hammers", LAYOUT["hammers"]["plate"]), shot("09-court", (37, 8, 29), 29, 24), shot("10-court-wall", (43, 8, 34)), shot("11-start", (17, 8.6, 34.5)), shot("12-gap-a", (7, 8.6, 34.5), 29, 25), shot("13-snatchers", (-4, 9.3, 33), 29, 25),
        shot("14-knot", (-18, 10.5, 35.4), 29, 25), shot("15-moving", (-31, 11, 35), 29, 25), shot("16-r4", (-54, 11.8, 36), 29, 25), shot("17-short", (-62.4, 13, 46.5), 29, 25), shot("18-tower", (-75, 12.8, 46), 29, 25), shot("19-ledge", (-58, 14, 57), 29, 25),
        shot("20-gap-b", (-48, 14.5, 57), 29, 25), shot("21-rising", (-28, 16, 55), 29, 25), shot("22-r8", (-15, 17.2, 53), 29, 25), shot("23-head", (8, 18.3, 52.4), 29, 25), shot("24-bell", (18.5, 18.6, 51.5)), shot("25-exit", (20, 19, 63)),
        shot("30-over", (-14, 6, 24), 38, 105), shot("31-low", (-20, 4, 10), 14, 70), shot("32-slide", (22, 12, 42), 24, 24)]
    only = next((a[5:].split(",") for a in sys.argv if a.startswith("only=")), None)
    crowd = [(a[0], a[1], a[2]) for _, a, *_ in shots if True]
    for s in shots:
        people([(s[1][0] - .7, s[1][1], s[1][2]), (s[1][0] + .8, s[1][1], s[1][2] - .4)]) if s[0][0] in "012" and s[0][:2] not in ("03", "12", "15", "21", "23") else None
    for name, at, pitch, back, below in shots:
        if only and not any(name.startswith(k) or k in name for k in only):
            continue
        a = radians(pitch)
        cam.location = V((-at[0], -at[2], at[1] + 1.)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        cam.data.shift_y = below * .5
        scene.render.filepath = str(out / f"{name}.png")
        bpy.ops.render.render(write_still=True)
