# The end of upper.py when it is asked for pictures: sets the single pieces out as the game does and looks at the places that matter.
hidden = ("GU_Edge", "GU_Deck", "GU_Dapple", "GU_Shafts")
for n in hidden:
    objects[n].hide_render = True
def bring(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(path))
    return [o for o in bpy.data.objects if o not in before]
def put_out(o, x, y, z, yaw=0., scale=1.):
    # A copy of a piece made here: its mesh is already in Blender's axes.
    c = o.copy()
    bpy.context.scene.collection.objects.link(c)
    c.location, c.scale = (-x, -z, y), (scale,) * 3
    c.rotation_mode, c.rotation_euler = "XYZ", (0, 0, -radians(yaw))
    return c
forest = {n: bring(ROOT / "FBX" / f"GD_{n}.fbx")[0] for n in ("Trunk", "Cedar", "Ivy", "Crown", "LodgeSide", "LodgeMoss")}
for t in trees:
    for n in ("Cedar", "Ivy", "Crown") if t["near"] else ("Trunk", "Crown"):
        if n != "Crown" or t["crown"]:
            c = forest[n].copy()
            bpy.context.scene.collection.objects.link(c)
            c.location, c.scale = (-t["x"], -t["z"], t["y"]), forest[n].scale * t["scale"]
            c.rotation_mode, c.rotation_euler = "XYZ", (Matrix.Rotation(-radians(t["yaw"]), 3, "Z") @ forest[n].rotation_euler.to_matrix()).to_euler()
for p in standing:
    parts = bring(ROOT.parent.parent / "Greenwood" / "Approach" / "FBX" / f"{p['module']}.fbx")
    for o in parts:
        turned = Matrix.Rotation(-radians(p["yaw"]), 3, "Z") @ o.rotation_euler.to_matrix()
        o.location, o.scale = (-p["x"], -p["z"], p["y"]), o.scale * p["scale"]
        o.rotation_mode, o.rotation_euler = "XYZ", turned.to_euler()
    if p["yaw"]:
        for n in ("LodgeSide", "LodgeMoss"):
            c = forest[n].copy()
            bpy.context.scene.collection.objects.link(c)
            c.location = (-p["x"], -p["z"], p["y"])
for o in forest.values():
    o.hide_render = True
P = POINTS
for name, place, yaw in (("Door", "hingeWest", 0), ("Bar", "barWest", 0), ("Bar", "barEast", 180), ("Lift", "liftLow", 0), ("Drum", "drum", 0), ("Vines", "drum", 0), ("Arm", "leverWest", 0), ("Arm", "leverEast", 0),
                         ("Boom", "boomWest", 76), ("Boom", "boomEast", 104), ("Post", "post0", 0), ("Post", "post1", 0), ("Post", "post2", 0), ("Stub", "post3", 0)):
    put_out(objects["GU_" + name], *P[place], yaw)
for k, z in enumerate((150.6, 156.4, 153.2, 158.6, 151.8)):
    put_out(objects["GU_Raft"], 33.6 + k * 4.2, 6.2, z)
tree = put_out(objects["GU_Ringwood"], *P["tree"])
if "felled" in sys.argv:
    tree.location = (-P["treeLies"][0], -P["treeLies"][2], P["treeLies"][1])
    tree.rotation_euler = (0, pi / 2, 0)   # over to the west
for n in pieces:
    objects["GU_" + n].hide_render = True
if "inside" in sys.argv:
    objects["GU_Shell"].hide_render = True
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "GreenwoodUpper.blend"), compress=True)
if "preview" in sys.argv:
    folder = Path(sys.argv[sys.argv.index("preview") + 1])
    folder.mkdir(parents=True, exist_ok=True)
    scenekit.preview(folder, [m for n, m in mats.items() if n != "water"] + [m for m in bpy.data.materials if m.name.startswith("GD_") and m.name not in [x.name for x in mats.values()]], mats["water"], [])
    scene, cam = bpy.context.scene, bpy.context.scene.camera
    only = sys.argv[sys.argv.index("only") + 1].split(",") if "only" in sys.argv else None
    for name, x, z, back in (("gate", 3, 59.6, 20.5), ("hollow", 3.1, 73.4, 20.5), ("out", -9, 77, 20.5), ("bend", -21.6, 88, 20.5), ("yard", -14.4, 106, 20.5), ("lift", -13, 114, 24), ("deck", -13, 126, 20.5), ("ropes", -3, 128.7, 20.5), ("deck-east", 8, 132.6, 20.5),
                             ("chute", 17, 140, 20.5), ("west", 23.6, 154, 20.5), ("pond", 42, 153, 30), ("east", 57.4, 154, 20.5), ("climb", 65, 173, 20.5), ("ringwood", 51.4, 190, 20.5), ("trunk", 35, 190.3, 20.5), ("court", 13, 193, 24), ("court-south", 13, 184, 20.5), ("onward", 0, 215, 20.5),
                             ("river", 40, 128, 30)):
        if only and name not in only:
            continue
        a = radians(29)
        cam.location = V((-x, -z, path_y(x, z) + 1)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(folder / f"{name}.png")
        bpy.ops.render.render(write_still=True)
    if "map" in sys.argv:
        for name, x, z, wide in (("from-above", 18, 158, 150), ("from-above-south", 0, 95, 90)):
            cam.data.type, cam.data.ortho_scale, cam.data.clip_end = "ORTHO", wide, 900
            a = radians(60)
            cam.location = V((-x, -z, 10)) + V((0, cos(a), sin(a))) * 160
            cam.rotation_euler = (radians(90) - a, 0, pi)
            scene.render.filepath = str(folder / f"{name}.png")
            bpy.ops.render.render(write_still=True)
