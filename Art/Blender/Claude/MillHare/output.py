"""Saves the blend, exports the FBX and material list, and renders previews. Run by build.py (shares its names).

  blender -b --python-exit-code 1 -P build.py                     export only
  ... -- sheet                                                    front, side and back like the concept sheet
  ... -- sheet bare | strip Box 0 9 bare                          without the armour it loses at half health
  ... -- strip BackKick 0 8 14 20 26 28 30 33 38 42 60 78 86      one clip as a row of side views
  ... -- strip Haymaker 24 39 42 right | game                     the same from its right, or from before it and above, as players see it
"""
GLOWS = ("MH2_core", "MH2_eye", "MH2_spark")
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
scene.frame_start, scene.frame_end = 1, TAKES["Idle"] + 1
scene.frame_set(1)
bpy.context.preferences.filepaths.save_version = 0

def export():
    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True); armour.select_set(True); rig.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=str(ROOT / "MillHare.fbx"), use_selection=True, object_types={"ARMATURE", "MESH"},
        add_leaf_bones=False, axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_UNITS", colors_type="LINEAR",
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_step=STEP, bake_anim_simplify_factor=0)
    used = [m.name for m in body.data.materials]
    (ROOT / "MillHare.materials.json").write_text(json.dumps({n: dict(kind="glow", color="#" + PALETTE[n], strength=2.0, alpha=1.0)
        if n in GLOWS else dict(kind="toon", color="#" + PALETTE[n], shade=True) for n in sorted(used)}, indent=2), encoding="utf-8")
    (ROOT / "takes.json").write_text(json.dumps(dict(fps=30, frames=TAKES, bones=list(BONES), triangles=tris), indent=2), encoding="utf-8")
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "MillHare.blend"), compress=True)

def look():
    """Preview shading close to the game's: two flat bands, the painted shade, and an ink line."""
    for name, m in mats.items():
        m.use_nodes = True
        nt = m.node_tree; nt.nodes.clear()
        out = nt.nodes.new("ShaderNodeOutputMaterial")
        em = nt.nodes.new("ShaderNodeEmission")
        nt.links.new(em.outputs[0], out.inputs[0])
        rgb = (*linear(PALETTE[name]), 1)
        if name in GLOWS:
            em.inputs[0].default_value = rgb; em.inputs[1].default_value = 1.6
            continue
        diff = nt.nodes.new("ShaderNodeBsdfDiffuse"); conv = nt.nodes.new("ShaderNodeShaderToRGB")
        ramp = nt.nodes.new("ShaderNodeValToRGB"); ramp.color_ramp.interpolation = "CONSTANT"
        ramp.color_ramp.elements[0].color = (.40, .36, .46, 1); ramp.color_ramp.elements[1].position = .22; ramp.color_ramp.elements[1].color = (1, 1, 1, 1)
        shade = nt.nodes.new("ShaderNodeVertexColor"); shade.layer_name = "Shade"
        m1 = nt.nodes.new("ShaderNodeMix"); m1.data_type = "RGBA"; m1.blend_type = "MULTIPLY"; m1.inputs[0].default_value = 1
        m2 = nt.nodes.new("ShaderNodeMix"); m2.data_type = "RGBA"; m2.blend_type = "MULTIPLY"; m2.inputs[0].default_value = 1
        nt.links.new(diff.outputs[0], conv.inputs[0]); nt.links.new(conv.outputs[0], ramp.inputs[0])
        nt.links.new(ramp.outputs[0], m1.inputs[6]); m1.inputs[7].default_value = rgb
        nt.links.new(m1.outputs[2], m2.inputs[6]); nt.links.new(shade.outputs[0], m2.inputs[7]); nt.links.new(m2.outputs[2], em.inputs[0])
    ink = bpy.data.materials.new("Ink"); ink.use_nodes = True; ink.use_backface_culling = True
    ink.node_tree.nodes.clear()
    e = ink.node_tree.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = (.025, .018, .03, 1)
    ink.node_tree.links.new(e.outputs[0], ink.node_tree.nodes.new("ShaderNodeOutputMaterial").inputs[0])
    for o in (body, armour):
        o.data.materials.append(ink)
        s = o.modifiers.new("Ink", "SOLIDIFY"); s.thickness = .011; s.offset = 1; s.use_flip_normals = True
        s.material_offset = len(o.data.materials) - 1; s.use_rim = False
    armour.hide_render = "bare" in args
    scene.world = bpy.data.worlds.new("W"); scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.46, .43, .44, 1)
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); scene.collection.objects.link(sun)
    sun.rotation_euler = (radians(38), radians(-24), radians(8)); sun.data.energy = 3
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.eevee.taa_render_samples = 16
    scene.view_settings.view_transform = "Standard"

def camera(pos, aim, scale):
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam)
    cam.data.type = "ORTHO"; cam.data.ortho_scale = scale
    cam.location = pos; cam.rotation_euler = (V(aim) - V(pos)).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam

def shot(name, w, h):
    scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = w, h, 100
    scene.render.filepath = str(OUT / f"{name}.png"); bpy.ops.render.render(write_still=True)

if not args or "export" in args:
    export()
else:
    import tempfile
    OUT = Path(args[-1]) if args[-1].startswith(("C:", "/")) else Path(tempfile.gettempdir())
    look()
    if args[0] == "sheet":
        rig.animation_data.action = None
        for b in rig.pose.bones:
            b.rotation_quaternion = (1, 0, 0, 0); b.location = (0, 0, 0)
        for name, pos, aim in (("front", (0, -8, 1.55), (0, 0, 1.55)), ("side", (-8, -.2, 1.55), (0, -.2, 1.55)), ("back", (0, 8, 1.55), (0, 0, 1.55)),
                               ("three", (-5, -6, 3.2), (0, -.2, 1.35)), ("game", (0, -7, 7.6), (0, 0, 1.2)), ("face", (-1.6, -5, 1.6), (0, -1.5, 1.35))):
            camera(pos, aim, 2.2 if name == "face" else 3.75)
            shot(name, 700, 700)
    else:
        plane = bpy.data.objects.new("Ground", bpy.data.meshes.new("Ground")); scene.collection.objects.link(plane)
        plane.data.from_pydata([(-9, -9, 0), (9, -9, 0), (9, 9, 0), (-9, 9, 0)], [], [(0, 1, 2, 3)])
        g = bpy.data.materials.new("G"); g.diffuse_color = (.3, .28, .3, 1); plane.data.materials.append(g)
        rig.animation_data.action = bpy.data.actions[args[1]]
        for f in [x for x in args[2:] if x.replace(".", "").isdigit()]:
            t = float(f); scene.frame_set(int(t) + 1, subframe=t % 1)
            camera((9, .1, 1.9) if "right" in args else (3.5, -7, 7) if "game" in args else (-9, .1, 1.9), (0, .1, 1.25), 5.4)
            shot(f"{args[1]}_{int(t * 10):04d}", 540, 380)
