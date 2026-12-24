"""Pictures of the Gleaner. Run by build.py; does nothing without "preview <folder>". After the folder, name what to draw: look, picture, film, game, check."""
import numpy as np
WANT = set(sys.argv[sys.argv.index("preview") + 2:]) - {"trial"} if PREVIEW else set()
PICTURE_FILE = PROJECT / "docs/splashart/30-gleaner.png"

def pixels(path):
    im = bpy.data.images.load(str(path), check_existing=False)
    w, h = im.size
    a = np.empty(w * h * im.channels, dtype=np.float32)
    im.pixels.foreach_get(a)
    a = a.reshape(h, w, im.channels)[::-1, :, :3].copy()
    bpy.data.images.remove(im)
    return a
def shrunk(a, wide):
    """Smaller or larger by area, good enough for a contact sheet."""
    h, w, _ = a.shape
    high = max(1, round(h * wide / w))
    k = max(1, w // wide)
    if k > 1:
        a = a[:h // k * k, :w // k * k].reshape(h // k, k, w // k, k, 3).mean((1, 3))
        h, w, _ = a.shape
    return a[(np.arange(high) * h // high)][:, (np.arange(wide) * w // wide)]
def saved(a, path):
    h, w, _ = a.shape
    im = bpy.data.images.new("sheet", w, h)
    full = np.ones((h, w, 4), dtype=np.float32)
    full[..., :3] = a[::-1]
    im.pixels.foreach_set(full.ravel())
    im.filepath_raw, im.file_format = str(path), "PNG"
    im.save()
    bpy.data.images.remove(im)
def grid_of(pics, across, gap=6):
    h, w, _ = pics[0].shape
    rows = -(-len(pics) // across)
    out = np.full((rows * (h + gap) + gap, across * (w + gap) + gap, 3), .13, dtype=np.float32)
    for i, a in enumerate(pics):
        y, x = gap + (i // across) * (h + gap), gap + (i % across) * (w + gap)
        out[y:y + h, x:x + w] = a[:h, :w]
    return out

if PREVIEW:
    PREVIEW.mkdir(parents=True, exist_ok=True)
    view = Preview(rig, (body, hook), (640, 640), line=.0045)
    scene = bpy.context.scene
    snow_ground("8d7f86")
    bpy.context.object.scale = (9, 9, 1)
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (*lin("c9a9b8"), 1)
    def stand(d):
        """Puts the skeleton straight into a solved pose, without a clip."""
        rig.animation_data.action = None
        for bone in rig.pose.bones:
            up, r = PARENT[bone.name], REST[bone.name]
            at, q, size = (r.inverted() @ ((d[up].inverted() if up else Matrix()) @ d[bone.name]) @ r).decompose()
            bone.rotation_mode, bone.location, bone.rotation_quaternion, bone.scale = "QUATERNION", at, q, size
        bpy.context.view_layer.update()
    def draw(name, yaw, focus, scale, lift, size=(640, 640)):
        scene.render.resolution_x, scene.render.resolution_y = size
        view.shot(name, yaw, focus, scale, lift)
        return pixels(PREVIEW / f"{name}.png")
    # The camera of the game stands 18 m away and 11 m up and looks 29 degrees down: from that far it is as good as flat.
    GAME = .555
    if "look" in WANT:
        stand(solve(READY))
        pics = [draw(f"look_{n}", yaw, f, s, l) for n, yaw, f, s, l in (("front", 0, (0, .2, .85), 2.3, .12), ("34", 42, (0, .2, .85), 2.5, .22), ("side", 90, (0, .35, .85), 2.7, .12), ("back", 205, (0, 0, .85), 2.4, .30), ("game", 140, (0, .2, .7), 2.7, GAME), ("face", 24, (0, .45, 1.36), .95, .06))]
        saved(grid_of(pics, 3), PREVIEW / "sheet_look.png")
    if "near" in WANT:
        stand(solve(READY))
        pics = [draw(f"near_{n}", yaw, f, s, l) for n, yaw, f, s, l in (("hand", 50, (.29, .42, .72), .55, .30), ("knee", 40, (-.10, .20, .42), .75, .10), ("knee2", 120, (.10, .0, .42), .75, .10), ("left", -40, (-.27, .33, .72), .55, .20), ("basket", 160, (0, -.25, 1.25), .95, .45), ("chest", 20, (0, .20, 1.10), .85, .10), ("side", 90, (0, .15, 1.15), .95, .10), ("above", 200, (0, .20, 1.45), 1.2, 1.5))]
        saved(grid_of(pics, 4), PREVIEW / "sheet_near.png")
    if "picture" in WANT:
        stand(solve(PICTURE))
        # From near by, as the picture is drawn: what is close to us is larger and lower.
        view.cam.data.type = "PERSP"
        view.cam.data.sensor_fit, view.cam.data.angle = "HORIZONTAL", radians(41)
        eye, at = V((4.1, .62, 1.06)), V((0, .52, .62))
        view.cam.location, view.cam.rotation_euler = eye, (at - eye).to_track_quat("-Z", "Y").to_euler()
        view.sun.rotation_euler = V((-.55, .35, -.75)).to_track_quat("-Z", "Y").to_euler()
        scene.render.resolution_x, scene.render.resolution_y = 1200, 676
        scene.render.filepath = str(PREVIEW / "picture_pose.png")
        bpy.ops.render.render(write_still=True)
        pic = pixels(PREVIEW / "picture_pose.png")
        view.cam.data.type = "ORTHO"
        art = shrunk(pixels(PICTURE_FILE), 1200)
        n = min(len(pic), len(art))
        saved(np.concatenate([art[:n], np.zeros((8, 1200, 3), np.float32), pic[:n]]), PREVIEW / "sheet_picture.png")
    if "game" in WANT:
        # As large as on a screen 1080 high, and twice that; facing eight ways.
        stand(solve(READY))
        pics = [draw(f"game_{k}", yaw, (0, 0, .7), 3.4, GAME, (480, 480)) for k, yaw in enumerate(range(0, 360, 45))]
        saved(grid_of(pics, 4), PREVIEW / "sheet_game.png")
        saved(grid_of([shrunk(p, 240) for p in pics], 8), PREVIEW / "sheet_game_small.png")
    def film(name, frames, yaw, lift, tag, focus=(0, .55, .80), scale=4.6, size=(486, 340), across=4):
        pics = []
        for f in frames:
            view.pose(name, f + 1)
            pics.append(draw(f"_f_{name}_{tag}_{f:02d}", yaw, focus, scale, lift, size))
            (PREVIEW / f"_f_{name}_{tag}_{f:02d}.png").unlink()
        saved(grid_of(pics, across), PREVIEW / f"film_{name}_{tag}.png")
    for name in ORDER:
        if "film" in WANT or name in WANT:
            n = CLIPS_[name][0]
            frames = {"Sweep": (0, 8, 16, 22, 23, 24, 25, 26, 27, 28, 33, 44), "SweepBack": (0, 8, 16, 22, 23, 24, 25, 26, 27, 28, 33, 44), "Pull": (4, 8, 16, 22, 25, 28, 31, 33, 35, 37, 40, 50), "Hit": (0, 2, 4, 6, 9, 13), "Spill": (0, 3, 5, 8, 11, 14, 20, 27, 36, 42, 50, 56), "Fall": (0, 4, 9, 14, 18, 22, 25, 28, 31, 34, 37, 40)}.get(name, [round(n * k / 12) for k in range(12)])
            how = {"Pull": dict(focus=(0, .60, 1.05), scale=5.6), "Sweep": dict(focus=(0, .45, .70), scale=5.6), "SweepBack": dict(focus=(0, .45, .70), scale=5.6)}.get(name, {})
            film(name, frames, 90, .10, "side", **how)
            film(name, frames, 145, GAME, "game", **how)
            film(name, frames, 0, GAME, "front", **how)
if "spots" in WANT:
    pics = []
    for name, f in (("Idle", 24), ("Walk", 8), ("Fall", 15), ("Spill", 4), ("SweepBack", 22), ("Pull", 20), ("Pull", 40), ("Fall", 40)):
        view.pose(name, f + 1)
        for tag, yaw in (("a", 75), ("b", 20)):
            pics.append(draw("_spot", yaw, (0, .35, .75), 2.6, .35, (480, 420)))
    (PREVIEW / "_spot.png").unlink()
    saved(grid_of(pics, 4), PREVIEW / "sheet_spots.png")
if "echo" in WANT:
    # The echo strikes first and is only a violet shape: the wind-up and the stroke have to be known by their outline.
    ghost = bpy.data.materials.new("Ghost")
    ghost.use_nodes = True
    ghost.node_tree.nodes.clear()
    e_, o_ = ghost.node_tree.nodes.new("ShaderNodeEmission"), ghost.node_tree.nodes.new("ShaderNodeOutputMaterial")
    e_.inputs[0].default_value = (*lin("8a5fe0"), 1)
    ghost.node_tree.links.new(e_.outputs[0], o_.inputs[0])
    kept = [(o, list(o.data.materials)) for o in (body, hook)]
    for o, mats in kept:
        for i in range(len(mats)):
            o.data.materials[i] = ghost
    pics = []
    for name, frames in (("Sweep", (14, 22, 26)), ("SweepBack", (14, 22, 26)), ("Pull", (14, 22, 33))):
        for yaw in (0, 145):
            for f in frames:
                view.pose(name, f + 1)
                pics.append(draw("_echo", yaw, (0, .45, .85), 5.4, GAME, (420, 320)))
    (PREVIEW / "_echo.png").unlink()
    for o, mats in kept:
        for i, mat in enumerate(mats):
            o.data.materials[i] = mat
    saved(grid_of(pics, 6), PREVIEW / "sheet_echo.png")
if "contact" in WANT:
    # Everything on one sheet: the picture and the same pose, the figure from all sides, the strokes as the echo shows them.
    a, b, c = (pixels(PREVIEW / f"sheet_{n}.png") for n in ("picture", "look", "echo"))
    wide = max(a.shape[1] + b.shape[1] + 8, c.shape[1])
    high = max(a.shape[0], b.shape[0])
    whole = np.full((high + 8 + c.shape[0], wide, 3), .13, np.float32)
    whole[:a.shape[0], :a.shape[1]] = a
    whole[:b.shape[0], a.shape[1] + 8:a.shape[1] + 8 + b.shape[1]] = b
    left = (wide - c.shape[1]) // 2
    whole[high + 8:, left:left + c.shape[1]] = c
    saved(whole, PREVIEW / "gleaner_contact_sheet.png")
if "arms" in WANT:
    for name in ORDER:
        for f in range(CLIPS_[name][0] + 1):
            FAULTS.clear()
            pose_of(name)(f)
            if any(v > .02 for v in FAULTS.values()):
                print("SHORT", name, f, {k: round(v, 3) for k, v in FAULTS.items() if v > .02})
if "through" in WANT:
    # Where the hook goes into the body, by the bone that carries the spot; and where basket or hat go into head and back.
    from mathutils.bvhtree import BVHTree
    owner = []
    names = [g.name for g in body.vertex_groups]
    for v in body.data.vertices:
        owner.append(names[max(v.groups, key=lambda g: g.weight).group])
    sides = [tuple(p.vertices) for p in body.data.polygons]
    whose = [owner[p[0]] for p in sides]
    def posed(o):
        ev = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
        me = ev.to_mesh()
        # The drawn outline adds a second skin behind the real one; only the real one counts.
        n = len(o.data.vertices)
        pts, faces = [o.matrix_world @ v.co for v in list(me.vertices)[:n]], [tuple(p.vertices) for p in o.data.polygons]
        ev.to_mesh_clear()
        return pts, faces
    for act in CLIPS:
        rig.animation_data.action = act
        for f in range(CLIPS_[act.name][0] + 1):
            bpy.context.scene.frame_set(f + 1)
            pts, faces = posed(body)
            hpts, hfaces = posed(hook)
            tree = BVHTree.FromPolygons(hpts, hfaces)
            hits = {}
            for i, _ in BVHTree.FromPolygons(pts, faces).overlap(tree):
                b = whose[i]
                if b not in ("hand_r", "hand_l"):
                    hits[b] = hits.get(b, 0) + 1
            if hits:
                print("THROUGH", act.name, f, hits)
if "check" in WANT or not TRIAL:
    lowest(rig, body, CLIPS, -.035)
if not TRIAL:
    reopened(ROOT, "Gleaner", ("root", "pelvis", "chest", "Head", "hat", "basket", "hook", "hand_r", "hand_l", "pear_0", "pear_4"), ORDER)
