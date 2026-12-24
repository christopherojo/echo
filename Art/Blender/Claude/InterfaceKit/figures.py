"""The two guards of the page between the stages: the game's own model, posed, inked and lit in each player's colour.

  blender -b --python-exit-code 1 -P figures.py                      all pictures: amber_00.png ... teal_10.png
  blender -b --python-exit-code 1 -P figures.py -- test <folder> [n ...]   small ones of the frames n, to look at

Player 1 stands on the left and looks right; player 2 is the mirror picture in the other light. Every picture has the same
frame, feet at the same height, so the game only swaps them. FRAMES says which is which; the game's StandingGuard uses the same numbers.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
_argv, sys.argv = sys.argv, [a for a in sys.argv if a != "preview"]
from posekit import *

ROOT = Path(__file__).resolve().parent
TEST = Path(sys.argv[sys.argv.index("test") + 1]) if "test" in sys.argv else None
ONLY = [int(a) for a in sys.argv[sys.argv.index("test") + 2:]] if TEST else []
TALL, WIDE, BELOW, ASIDE = 2.34, 1.755, .16, -.13      # the picture (m), how much of it is under the feet, how far its middle is beside them
SIZE = (480, 640) if TEST else (960, 1280)
SIDES = (("amber", "ffb14a"), ("teal", "4fd6e6"))
YAW = radians(27)

FLAT, UNDER = (-.62, .74, -.05), (.62, .74, -.10)      # knuckles, so that the blade shows us its flat
# The one ahead: sword over the shoulder, weight on one leg, chin up.
AHEAD = dict(x=.030, z=-.012, yaw=-6., side=3., lean=-5., twist=-4., look=8., nod=-3., grip=(.245, .215, 1.090), aim=(.36, -.52, .78), palm=(-.45, .55, .70),
             free=(-.262, .040, .955), knuckles=(.50, .30, -.60), thumb=(.45, .75, .45), curl=70.,
             left=(-.045, .055, 0, 24., 0), right=(.020, -.040, 0, -16., 0))
# The other: at ease, leaning on the sword that stands beside them, one foot crossed over.
BESIDE = dict(x=-.035, y=-.010, z=-.026, yaw=2., side=15., lean=5., twist=4., look=2., nod=-2., shrug=4., grip=(.365, .175, 1.135), aim=(.0, .03, -1.), palm=FLAT,
              free=(-.262, .040, .945), knuckles=(.50, .30, -.60), thumb=(.45, .75, .45), curl=66.,
              left=(.125, .160, .012, 4., 44.), right=(.015, -.035, 0, -14., 0))
# Ready: the sword driven into the ground in front, both hands on it, feet apart.
READY = dict(x=0., y=.0, z=-.030, yaw=0., side=0., lean=3., twist=0., look=6., nod=-7., shrug=2., grip=(.020, .300, 1.085), aim=(0., -.03, -1.), palm=FLAT,
             hold=1., along=-.105, under=UNDER, left=(-.095, .030, 0, 22., 0), right=(.095, .010, 0, -22., 0))
UP = dict(z=.010, lean=-9., nod=4., shrug=8., grip=(.060, .280, 1.480), aim=(.05, .10, -1.), palm=FLAT, hold=1., along=-.105, under=UNDER,
          left=(-.080, .040, 0, 20., 14.), right=(.080, 0., 0, -20., 14.))
DOWN = dict(READY, z=-.115, lean=17., nod=2., grip=(.020, .315, 1.065))
one = keyed((0, "line", AHEAD), (1, "line", dict(lean=-7., shrug=5., grip=(.290, .230, 1.210), aim=(.62, .06, .66), palm=(-.55, .75, .20), hold=0.)),
            (2, "line", UP), (3, "line", DOWN), (4, "line", dict(READY, z=-.075, lean=10.)), (5, "line", READY))
two = keyed((0, "line", BESIDE), (1, "line", dict(side=2., x=.02, grip=(.250, .270, 1.260), aim=(-.05, .02, -1.), hold=.3, left=(-.030, .080, .03, 12., 20.))), (2, "line", UP))
# 0 ahead, 1 beside, 2 ready; 3-6 from ahead to ready, 7 from beside (it joins the other's 4-6 there).
FRAMES = [one(0), two(0), one(5), one(1), one(2), one(3), one(4), two(1)]

bpy.ops.wm.open_mainfile(filepath=str(ROOT.parent / "EchoGuard" / "EchoGuard.blend"))
scene = bpy.context.scene
for o in list(scene.objects):
    if o.type not in ("ARMATURE", "MESH"):
        bpy.data.objects.remove(o)
rig = next(o for o in scene.objects if o.type == "ARMATURE")
body, sword = bpy.data.objects["EchoGuard"], bpy.data.objects["Greatsword"]
if rig.animation_data:
    rig.animation_data.action = None
    for track in rig.animation_data.nla_tracks:
        track.mute = True
rest(rig)
attach(rig)


def pose(p):
    d = solve({**BASE, **p})
    for n in ORDER:
        if n not in d:
            d[n] = d[PARENT[n]] if PARENT[n] else Matrix()
    for n in ORDER:
        up, r = PARENT[n], REST[n]
        local = r.inverted() @ ((d[up].inverted() if up else Matrix()) @ d[n]) @ r
        b = rig.pose.bones[n]
        b.rotation_mode = "QUATERNION"
        b.location, b.rotation_quaternion = local.to_translation(), local.to_quaternion()
    bpy.context.view_layer.update()


# ---- softer than the game's facets, as the paintings are ----------------------------------------------------------------
for o in (body, sword):
    mesh = o.data
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    if mesh.has_custom_normals:
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    for f in mesh.polygons:
        f.use_smooth = True
    mesh.set_sharp_from_angle(angle=radians(50 if o is body else 24))
    o.select_set(False)
soft = body.modifiers.new("Soft", "SUBSURF")
soft.levels = soft.render_levels = 2
soft.boundary_smooth = "PRESERVE_CORNERS"
soft.use_custom_normals = False

# ---- light ----------------------------------------------------------------------------------------------------------------
rgba = lambda c: (*lin(c), 1)
def material(name, tint):
    m = next(x for x in bpy.data.materials if x.name.startswith(name))
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    new, link = nt.nodes.new, lambda a, b: nt.links.new(a, b)
    out, light = new("ShaderNodeOutputMaterial"), new("ShaderNodeEmission")
    link(light.outputs[0], out.inputs[0])
    if tint is None:
        light.name = "Glow"
        return light
    paint, diffuse, rgb, steps = new("ShaderNodeVertexColor"), new("ShaderNodeBsdfDiffuse"), new("ShaderNodeShaderToRGB"), new("ShaderNodeValToRGB")
    paint.layer_name = "Shade"
    ramp_ = steps.color_ramp
    ramp_.interpolation = "EASE"
    ramp_.elements[0].position, ramp_.elements[0].color = .16, rgba("6a6f9c")
    ramp_.elements[1].position, ramp_.elements[1].color = .62, rgba("fff3df")
    for at_, c in ((.24, "8b8bb0"), (.33, "e6d6cf")):
        e = ramp_.elements.new(at_)
        e.color = rgba(c)
    mix_ = new("ShaderNodeMix")
    mix_.data_type, mix_.blend_type = "RGBA", "MULTIPLY"
    mix_.inputs[0].default_value = 1
    lift = new("ShaderNodeGamma")
    lift.inputs[1].default_value = .80
    link(diffuse.outputs[0], rgb.inputs[0]); link(rgb.outputs[0], steps.inputs[0]); link(steps.outputs[0], mix_.inputs[6]); link(paint.outputs[0], lift.inputs[0]); link(lift.outputs[0], mix_.inputs[7])
    # The rim: the player's colour on everything that turns away from us toward their echo behind them.
    geo, view, back, edge, side, both, sharp, strong, add = (new(n) for n in ("ShaderNodeNewGeometry", "ShaderNodeVectorMath", "ShaderNodeVectorMath", "ShaderNodeMath", "ShaderNodeMath", "ShaderNodeMath", "ShaderNodeMapRange", "ShaderNodeVectorMath", "ShaderNodeVectorMath"))
    view.operation = back.operation = "DOT_PRODUCT"
    back.name = "Back"
    link(geo.outputs["Normal"], view.inputs[0]); link(geo.outputs["Incoming"], view.inputs[1]); link(geo.outputs["Normal"], back.inputs[0])
    edge.operation, edge.inputs[0].default_value = "SUBTRACT", 1
    link(view.outputs["Value"], edge.inputs[1])
    side.operation, side.use_clamp = "MULTIPLY_ADD", True
    side.inputs[1].default_value, side.inputs[2].default_value = .9, .35
    link(back.outputs["Value"], side.inputs[0])
    both.operation = "MULTIPLY"
    link(edge.outputs[0], both.inputs[0]); link(side.outputs[0], both.inputs[1])
    sharp.inputs["From Min"].default_value, sharp.inputs["From Max"].default_value = .44, .60
    sharp.interpolation_type = "SMOOTHSTEP"
    link(both.outputs[0], sharp.inputs["Value"])
    strong.operation, strong.name = "SCALE", "Rim"
    link(sharp.outputs[0], strong.inputs["Scale"])
    add.operation = "ADD"
    link(mix_.outputs[2], add.inputs[0]); link(strong.outputs[0], add.inputs[1]); link(add.outputs[0], light.inputs[0])
    return m


painted, glow = material("EG_painted", True), material("EG_echo", None)
ink = bpy.data.materials.new("Ink")
ink.use_nodes = True
ink.node_tree.nodes.clear()
e, end = ink.node_tree.nodes.new("ShaderNodeEmission"), ink.node_tree.nodes.new("ShaderNodeOutputMaterial")
e.inputs[0].default_value = rgba("1a1220")
ink.node_tree.links.new(e.outputs[0], end.inputs[0])
ink.use_backface_culling = ink.use_backface_culling_shadow = True
for o in (body, sword):
    o.data.materials.append(ink)
    m = o.modifiers.new("Ink", "SOLIDIFY")
    m.thickness, m.offset, m.use_flip_normals, m.material_offset, m.use_rim = -.0085, -1, True, 5, False

sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy, sun.data.angle = 3.6, radians(6)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
for o in (sun, cam):
    scene.collection.objects.link(o)
scene.camera = cam
cam.data.angle = radians(14)
scene.world = bpy.data.worlds.new("World")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.16, .16, .20, 1)
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.eevee.taa_render_samples = 24 if TEST else 64
scene.render.film_transparent, scene.render.dither_intensity = True, 0
scene.view_settings.view_transform = "Standard"
scene.render.resolution_x, scene.render.resolution_y = SIZE
scene.render.image_settings.color_mode = "RGBA"
scene.use_nodes = True
comp = scene.node_tree
comp.nodes.clear()
layer, mirror, out = (comp.nodes.new(n) for n in ("CompositorNodeRLayers", "CompositorNodeFlip", "CompositorNodeComposite"))
mirror.axis = "X"

eye = V((sin(YAW), cos(YAW), .05)).normalized()
right = (-eye).cross(V((0, 0, 1))).normalized()
middle = right * ASIDE + V((0, 0, TALL / 2 - BELOW))
cam.location = middle + eye * (TALL / 2 / math.tan(radians(7)))
cam.rotation_euler = (-eye).to_track_quat("-Z", "Y").to_euler()
sun.rotation_euler = (-(eye * .75 + right * .75 + V((0, 0, .85)))).to_track_quat("-Z", "Y").to_euler()
painted.node_tree.nodes["Back"].inputs[1].default_value = (-eye * .5 - right * .85 + V((0, 0, .35))).normalized()
folder = TEST or ROOT
folder.mkdir(parents=True, exist_ok=True)
for name, colour in SIDES:
    painted.node_tree.nodes["Rim"].inputs[0].default_value = lin(colour) * 1.15
    glow.inputs[0].default_value = rgba(colour)
    comp.links.new(layer.outputs[0], mirror.inputs[0])
    comp.links.new((mirror if name == "teal" else layer).outputs[0], out.inputs[0])
    for k, p in enumerate(FRAMES):
        if ONLY and k not in ONLY:
            continue
        pose(p)
        scene.render.filepath = str(folder / f"{name}_{k:02}.png")
        bpy.ops.render.render(write_still=True)
print("FIGURES", len(FRAMES))
