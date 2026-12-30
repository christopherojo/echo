# Pictures of the land as the game shows it: the toon shader's two bands, its shadow colour, its field of view. Run by build.py.
out = Path(sys.argv[sys.argv.index("preview") + 1])
out.mkdir(parents=True, exist_ok=True)
only = next((a[5:].split(",") for a in sys.argv if a.startswith("only=")), None)
scene = bpy.context.scene

def toon(m, plain=False):
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    new, link = nt.nodes.new, nt.links.new
    attr, end, glow = new("ShaderNodeVertexColor"), new("ShaderNodeOutputMaterial"), new("ShaderNodeEmission")
    attr.layer_name = "Shade"
    if plain:
        link(attr.outputs[0], glow.inputs[0])
    else:
        white, seen, band, shade = new("ShaderNodeBsdfDiffuse"), new("ShaderNodeShaderToRGB"), new("ShaderNodeValToRGB"), new("ShaderNodeMix")
        white.inputs[0].default_value = (1, 1, 1, 1)
        link(white.outputs[0], seen.inputs[0]); link(seen.outputs[0], band.inputs[0])
        band.color_ramp.interpolation = "CONSTANT"
        band.color_ramp.elements[0].color, band.color_ramp.elements[1].color = (.67 * .92, .67 * .82, .67 * 1.14, 1), (1, 1, 1, 1)
        band.color_ramp.elements[1].position = .18
        shade.data_type, shade.blend_type = "RGBA", "MULTIPLY"
        shade.inputs[0].default_value = 1
        link(attr.outputs[0], shade.inputs[6]); link(band.outputs[0], shade.inputs[7]); link(shade.outputs[2], glow.inputs[0])
    link(glow.outputs[0], end.inputs[0])
for n in ("ground", "painted", "leafy"):
    toon(mats[n])
for n in ("far", "sky", "cloud"):
    toon(mats[n], True)
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy, sun.data.angle = pi, .002
sun.rotation_mode = "QUATERNION"
sun.rotation_quaternion = V((-.587, -.492, -.643)).to_track_quat("-Z", "Y")     # the game's: Euler(40, 50, 0)
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
cam.data.sensor_fit, cam.data.angle, cam.data.clip_end = "VERTICAL", radians(40), 2500
for o in (sun, cam):
    scene.collection.objects.link(o)
scene.camera = cam
scene.world = bpy.data.worlds.new("World")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[1].default_value = 0
for name in ("AR_Sky", "AR_Cloud", "AR_Far"):
    if name in objects:
        objects[name].visible_shadow = False
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.eevee.taa_render_samples = 24
scene.view_settings.view_transform, scene.view_settings.exposure = "Standard", .22
scene.render.resolution_x, scene.render.resolution_y = 1280, 720

figures = Module("Figures", mats["painted"])
def stand(x, z, tint, tall=1.8, y=None):
    y = exact(x, z) if y is None else y
    if math.hypot(x, z) < 14:
        y = max(y, 0)
    tube(figures, (x, y, z), (x, y + tall * .72, z), .36, .26, tint, n=10, bevel=0)
    lump(figures, (x, y + tall * .84, z), .24, tint * 1.1, squash=1.1, n=9, bevel=0)
    tube(figures, (x + .3, y + tall * .45, z - .1), (x + 1.0, y + tall * .3, z - .3), .05, .03, STEEL_, n=5, bevel=0)
STEEL_ = lin("c9c6d2")
ONE, TWO, FOE = lin("f28c33"), lin("33b2d9"), lin("4b3f5e")
for x, z in ((-1.2, -2.4), (-.8, -20), (12.0, -15.6), (-16.4, -15.2), (15.4, 6.4), (-2.2, 22.9)):
    stand(x, z, ONE)
for x, z in ((1.4, -3), (.9, -20.2), (-13.6, 16.8), (13.7, 10.4), (2.8, 17.6)):
    stand(x, z, TWO)
for x, z in ((-20, 8), (20, 8), (-20, -7), (20, -7), (-9, 21), (9, 21), (-5, 3.4), (3.6, 4.4)):
    stand(x, z, FOE, 2.0)
if "raised" in sys.argv:
    for i, lift in ((1, 1.2), (2, 2.4), (5, 3.1), (6, 1.2)):
        objects[f"AR_Stone{i + 1}"].location.z = lift
if "bare" not in sys.argv:
    figures.build()

# name, x, y, z of what is looked at, pitch, distance, how far below the middle it stands, turned to the right
VIEWS = [("01-floor", 0, .9, -2, 36, 23.5, .16), ("02-north", 0, 2, 12, 36, 21, .1), ("03-gate", 0, .9, -20, 14, 22, .5), ("04-hollow", 0, .9, -17, 36, 21, .1), ("05-east", 12, 2, 4, 36, 21, 0),
         ("06-west", -12, 2, 4, 36, 21, 0), ("07-south-east", 11, 2, -12, 36, 21, 0), ("08-south-west", -11, 2, -12, 36, 21, 0), ("09-north-east", 12, 3, 14, 36, 21, 0), ("10-far-camera", 0, .9, 0, 36, 38, 0),
         ("11-whole", 0, 0, 0, 58, 74, 0), ("12-from-the-floor", 0, 1.7, 4, 3, 9, 0), ("13-north-west", -12, 3, 14, 36, 21, 0),
         ("14-stand-east", 9, 1.9, 5, 2, 9, 0, 55), ("15-stand-west", -9, 1.9, 5, 2, 9, 0, -55), ("16-close", -1, .9, -3, 36, 14, 0), ("17-stand-south", 0, 1.9, -6, 4, 9, 0, 150), ("18-gate-close", 7.6, 2, 18, 12, 11, 0, 12), ("19-gate-close-w", -7.6, 2, 18, 12, 11, 0, -12),
         ("20-tower-west", -13.8, 1.2, 10, 14, 8, 0, -30), ("21-tower-east", 13.8, 1.2, 10, 14, 8, 0, 20), ("22-stand-north-west", -6, 1.8, 10, 3, 9, 0, -35), ("23-seats", 19, 2, 2, 24, 13, 0, 60)]
for name, x, y, z, pitch, back, below, *turn in VIEWS:
    if only and name[:2] not in only:
        continue
    a, yaw = radians(pitch), radians(turn[0] if turn else 0)
    look_ = V((sin(yaw) * cos(a), -sin(a), cos(yaw) * cos(a)))              # in the game's axes
    eye = V((x, y, z)) - look_ * back
    cam.rotation_mode = "QUATERNION"
    cam.rotation_quaternion = V((-look_.x, -look_.z, look_.y)).to_track_quat("-Z", "Y")
    cam.location = V((-eye.x, -eye.z, eye.y)) + cam.rotation_quaternion @ V((0, below * math.tan(radians(20)) * back, 0))
    scene.render.filepath = str(out / f"{name}.png")
    bpy.ops.render.render(write_still=True)
