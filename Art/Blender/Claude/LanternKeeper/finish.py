"""Export, checks, pictures. Run by build.py after the clips."""
CLIPS = list(TRACK)
made = finish_parts(ROOT, "LanternKeeper", rig, PARTS_ALL, actions=CLIPS)
def look_of(name, f=0):
    """Which parts show in a clip at a frame."""
    if name in ("Idle", "Walk", "Greet", "HangLamp"):
        return LOOKS["kind"] + (("LK_SmallLamp",) if name == "HangLamp" and f >= 8 else ())
    if name == "Entrance":
        return LOOKS["pole"] if f >= CHANGE[name] else LOOKS["kind"] + (("LK_Crown",) if f >= 70 else ())
    if name == "Part":
        return LOOKS["hooks" if f >= CHANGE[name] else "pole"]
    if name == "Rise":
        return LOOKS["crown"] if f >= CHANGE[name] else LOOKS["hooks"] if f < 13 else tuple(k for k in LOOKS["hooks"] if k != "LK_Hooks")
    if name == "LetGo" and f >= 84:
        return tuple(k.replace("LK_FightLight", "LK_KindLight") for k in LOOKS["crown"])
    i = CLIPS.index(name)
    return LOOKS["pole" if i < CLIPS.index("Part") else "hooks" if i < CLIPS.index("Rise") else "crown"]
if PREVIEW:
    view = Look(rig, made, (420, 440), .008)
    option = lambda key, other: next((a[len(key) + 1:] for a in sys.argv if a.startswith(key + "=")), other)
    count, yaw = int(option("frames", 7)), float(option("yaw", 35))
    for c in [c for c in CLIPS if not ONLY or c in ONLY]:
        last = len(TRACK[c]) - 1
        marks = sorted({round(i * last / (count - 1)) for i in range(count)})
        if option("at", ""):
            marks = [int(x) for x in option("at", "").split(",") if int(x) <= last]
        for f in marks:
            view.show(*look_of(c, f))
            view.pose(c, f + 1)
            view.shot(f"c_{c}_{f:03d}", yaw, (0, .35, 1.40), 3.7, .16)
        print("SHOTS", *(f"c_{c}_{f:03d}" for f in marks))
if "check" in sys.argv:
    # Nothing that shows may sink into the ground.
    for c in CLIPS:
        low = (9, 0, "", "")
        rig.animation_data.action = bpy.data.actions[c]
        for f in range(0, len(TRACK[c]), 2):
            bpy.context.scene.frame_set(f + 1)
            deps = bpy.context.evaluated_depsgraph_get()
            for key in look_of(c, f):
                o = made[key]
                ev = o.evaluated_get(deps)
                me = ev.to_mesh()
                co = [0.] * (len(me.vertices) * 3)
                me.vertices.foreach_get("co", co)
                i = min(range(len(o.data.vertices)), key=lambda j: co[3 * j + 2])
                g = o.data.vertices[i].groups
                low = min(low, (round(co[3 * i + 2], 3), f, key, o.vertex_groups[max(g, key=lambda g: g.weight).group].name))
                ev.to_mesh_clear()
        print("LOWEST", c, *low)
if PREVIEW and "looks" in (ONLY or ()):
    def thin(k):
        """The ink line for a picture from closer by."""
        for o in made.values():
            o.modifiers["Ink"].thickness = -.0045 * k
    def big(name, look, clip, frame, yaw, focus, scale, lift, w=900, h=1100):
        thin(min(1., scale / 2.6))
        view.size(w, h)
        view.show(*LOOKS[look])
        view.pose(clip, frame + 1)
        view.shot(name, yaw, focus, scale, lift)
    big("s_kind", "kind", "Greet", 66, 12, (0, .1, 1.16), 2.6, .08)
    big("s_kind_face", "kind", "Idle", 0, -28, (0, .02, 1.72), .95, .02)
    big("s_pole", "pole", "FightIdle", 10, -24, (.35, .1, 1.20), 2.9, .10)
    big("s_pole_face", "pole", "FightIdle", 0, -28, (0, .05, 1.80), 1.05, .02)
    big("s_hooks", "hooks", "HooksIdle", 10, 22, (0, .1, 1.20), 2.7, .10)
    big("s_crown", "crown", "CrownIdle", 10, 15, (0, .1, 1.45), 3.2, .06)
    big("s_open", "pole", "Open", 10, 8, (0, .1, 1.20), 2.7, .10)
    big("s_kneel", "crown", "KneelHold", 10, 22, (0, .1, .95), 2.5, .14)
    big("s_back", "kind", "Idle", 0, 200, (0, 0, 1.16), 2.6, .12)
    big("s_face", "crown", "CrownIdle", 10, 24, (0, .05, 1.83), .62, .0)
    big("s_lamp", "kind", "Idle", 0, 0, tuple(V((.455, .08, 1.72))), .95, .0)
    big("s_ring", "pole", "FightIdle", 0, 10, (0, .05, 2.15), .75, .10)
    thin(1.)
    bpy.ops.mesh.primitive_plane_add(size=60)
    m = bpy.data.materials.new("Floor")
    m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs[0].default_value = (*lin("6f6a80"), 1)
    bpy.context.object.data.materials.append(m)
    for name, look, clip, frame, yaw in (("g_kind", "kind", "Idle", 0, 20), ("g_pole", "pole", "FightIdle", 10, 15), ("g_open", "pole", "Open", 10, 10), ("g_strung", "hooks", "Strung", 10, 0), ("g_crown", "crown", "CrownIdle", 10, 20)):
        # From the game's own place, brought closer; the last one is all that the game's camera sees.
        view.size(900, 1100)
        view.show(*LOOKS[look])
        view.pose(clip, frame + 1)
        view.game(name, yaw, (0, 0, 1.4), fov=13., down=27.6)
    view.size(1280, 720)
    view.show(*LOOKS["pole"])
    view.pose("Swing", 27)
    view.game("g_all", 20)
