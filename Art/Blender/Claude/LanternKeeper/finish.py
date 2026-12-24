"""Export, checks, pictures. Run by build.py after the clips."""
CLIPS = list(TRACK)
made = finish_parts(ROOT, "LanternKeeper", rig, PARTS_ALL, actions=CLIPS)
def look_of(name, f=0):
    """Which parts show in a clip at a frame."""
    if name in ("Idle", "Walk", "TurnR", "TurnL", "Greet", "HangLamp"):
        return LOOKS["kind"] + (("LK_SmallLamp",) if name == "HangLamp" and f >= 8 else ())
    if name == "Entrance":
        return LOOKS["pole"] if f >= CHANGE[name] else LOOKS["kind"] + (("LK_Crown",) if f >= 70 else ())
    if name == "Part":
        return LOOKS["hooks" if f >= CHANGE[name] else "pole"]
    if name == "Rise":
        return LOOKS["crown"] if f >= CHANGE[name] else LOOKS["hooks"] if f < 13 else tuple(k for k in LOOKS["hooks"] if k != "LK_Hooks")
    if name == "LetGoHold" or name == "LetGo" and f >= 84:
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
    # As the game sees him, pixel for pixel at 1080 lines: 18 m off, 11 m up, 29 degrees down, fov 40, on the hall's pale floor. A cut from the middle.
    bpy.ops.mesh.primitive_plane_add(size=90)
    m = bpy.data.materials.new("Floor")
    m.use_nodes = True
    m.node_tree.nodes.clear()
    glow, end = m.node_tree.nodes.new("ShaderNodeEmission"), m.node_tree.nodes.new("ShaderNodeOutputMaterial")
    glow.inputs[0].default_value = (*lin("d3ccc9"), 1)
    m.node_tree.links.new(glow.outputs[0], end.inputs[0])
    bpy.context.object.data.materials.append(m)
    cut = lambda lines: 2 * math.degrees(math.atan(math.tan(radians(20)) * lines / 1080))
    for name, clip, frame, yaw in (("g_01", "Idle", 0, 20), ("g_02", "FightIdle", 10, 15), ("g_03", "Swing", 26, 20), ("g_04", "Shut", 34, 10), ("g_05", "Open", 10, 10), ("g_06", "HooksIdle", 10, -15),
                                   ("g_07", "Dance", 48, 0), ("g_08", "Strung", 10, 0), ("g_09", "CrownIdle", 10, 20), ("g_10", "Beam", 10, 0), ("g_11", "CrownOpen", 10, 15), ("g_12", "KneelHold", 10, 20)):
        view.size(400, 360)
        view.show(*look_of(clip, frame))
        view.pose(clip, frame + 1)
        view.game(name, yaw, fov=cut(360))
if "check" in sys.argv:
    # How big he is: from the ground to the top of the body, with what is over his head, and how wide.
    for look, clip in (("kind", "Idle"), ("pole", "FightIdle"), ("hooks", "HooksIdle"), ("crown", "CrownIdle")):
        rig.animation_data.action = bpy.data.actions[clip]
        bpy.context.scene.frame_set(1)
        deps, box = bpy.context.evaluated_depsgraph_get(), {}
        for key in LOOKS[look]:
            ev = made[key].evaluated_get(deps)
            me = ev.to_mesh()
            p = [v.co.copy() for v in me.vertices][:len(made[key].data.vertices)]
            box[key] = [(round(min(q[i] for q in p), 2), round(max(q[i] for q in p), 2)) for i in range(3)]
            ev.to_mesh_clear()
        print("SIZE", look, "tris", sum(sum(len(p.vertices) - 2 for p in made[k].data.polygons) for k in LOOKS[look]), "body", box["LK_Body"], "all", [(min(b[i][0] for b in box.values()), max(b[i][1] for b in box.values())) for i in range(3)])
