"""The Snarebloom's poses, clips, export and pictures. build.py runs this in its own scope, after the model."""
import foekit, toonkit

# ---- where the roots can lie ------------------------------------------------------------------------------------------------------------
LEG = .175                                           # half the thickness of the leg it holds
def winding(k, tight=1., slip=0.):
    """Round the leg: from its foot in to the leg, then round and up. One goes the other way."""
    a0, way = 38 + 120 * k, (1, 1, -1)[k]
    z0, z1 = ((.13, .30), (.27, .47), (.18, .60))[k]
    out, r = [RESTING[k][0]], (LEG + .080) * tight
    for j in range(1, LINKS + 1):
        t = (j - 1) / (LINKS - 1)
        out.append(compass(a0 + way * (30 + (LINKS - 1) * t * 50 + slip)) * (r + .02 * (1 - ramp(j, 0, 2))) + Z * lerp(z0, z1, t))
    return out
def reaching(k):
    """Thrown up out of the slab, tips bent in."""
    o, s = compass(38 + 120 * k), compass(128 + 120 * k)
    return [RESTING[k][0]] + [o * (.34 + .16 * sin(pi * t)) * (1 - .55 * t ** 3) + s * .22 * t + Z * (.07 + 1.02 * t ** .9) for t in steps(1 / LINKS, 1, LINKS - 1)]
def lying(k):
    """Slack on the ground, out between two leaves."""
    o, s = compass(37 + 120 * k), compass(127 + 120 * k)
    a, way = RESTING[k][0], 1 if k != 1 else -1
    return along([a + o * (.95 * t) + s * way * (.13 * sin(t * 7.5) * ramp(t, .15, .5) + .22 * t * t) - Z * .024 * ramp(t, 0, .25) for t in steps(0, 1.6, 160)])
def along(curve):
    """Joints one link apart on a finely drawn curve."""
    out = [curve[0]]
    for v in curve:
        if len(out) <= LINKS and (v - out[-1]).length >= LINK:
            out.append(out[-1] + (v - out[-1]).normalized() * LINK)
    return out
WINDING, REACHING, LYING = [winding(k) for k in range(3)], [reaching(k) for k in range(3)], [lying(k) for k in range(3)]
def fixed(line):
    """The same line with links of the right length."""
    out = [line[0]]
    for v in line[1:]:
        out.append(out[-1] + (v - out[-1]).normalized() * LINK)
    return out

# ---- poses ---------------------------------------------------------------------------------------------------------------------------------
BASE = dict(z=-.045, lean=3.2, side=-2.0, yaw=0.,                                # it lies a little askew
            big=0., small=0., out_b=0., out_s=0., up_b=0., up_s=0., tongue=0.,
            curl=0., front=0., grow=0., leaf=0., cup=0., glim=0., wind=0., reach=0., lie=0., tight=1., slip=0., wag=0., phase=0.,
            size=.30, bloom=.30, lx=0., ly=0., lz=-.045, tip=0., **{f"p{k}": 0. for k in range(PETALS)}, **{f"off{k}": 0. for k in range(PETALS)})
SIZES = {}
def solve(p):
    d = {"root": Matrix()}
    B = d["base"] = move((0, 0, p["z"])) @ turn((0, 0, 0), p["lean"], "X") @ turn((0, 0, 0), p["side"], "Y") @ turn((0, 0, 0), p["yaw"], "Z")
    d["grip"] = B
    d["cup"] = B @ move((0, 0, p["cup"]))
    d["glimmer"] = B @ move((0, 0, p["glim"]))
    for k in range(PETALS):
        o, kind = compass(EACH * k), "b" if k % 2 == 0 else "s"
        angle = p["big" if kind == "b" else "small"] + p[f"p{k}"] + p["front"] * {0: 1, 1: .5, PETALS - 1: .5}.get(k, 0)
        near = p["tongue"] if k in (PETALS - 1, 0, 1) else 0.
        angle = lerp(angle, 139 if k == 0 else 122, near)
        off = p[f"off{k}"]
        angle = lerp(angle, 176, off)
        slide, up_ = lerp(p["out_" + kind], .05, max(near, off)), lerp(p["up_" + kind], .10, max(near, off))
        T = B @ move(o * slide + Z * up_) @ spin(HINGE[k], angle, Z.cross(o))
        s = 1 + p["grow"] * (0 if k == 0 else 1 if kind == "b" else .6)             # unfolded, the petals are a little longer
        SIZES[f"petal_{k:02}"] = (s,) * 3
        if angle > 100:                              # it never goes into the ground
            T = move((0, 0, max(0, .004 - min((T @ (HINGE[k] + (v - HINGE[k]) * s)).z for v in SAMPLES[k])))) @ T
        d[f"petal_{k:02}"] = T
        if k in CURLS:
            d[f"tip_{k:02}"] = T @ spin(CURLS[k], -p["curl"] * (1 - .6 * off), Z.cross(o))
    for k in range(6):
        o = compass(60 * k)
        d[f"leaf_{k}"] = B @ spin(o * .60 + Z * .02, -p["leaf"], Z.cross(o))
    d["light"] = d["halo"] = d["cup"] @ move((p["lx"], p["ly"], p["lz"])) @ turn(LIGHT, -p["tip"], "X")
    SIZES.update(light=(p["size"],) * 3, halo=(p["bloom"], p["bloom"], p["size"]))
    idle, up = 1 - p["wind"] - p["reach"] - p["lie"], 1 - p["lie"]
    C = move((0, 0, p["z"] * up)) @ turn((0, 0, 0), p["lean"] * up, "X") @ turn((0, 0, 0), p["side"] * up, "Y")      # slack roots stay on the ground
    for k in range(3):
        W = winding(k, p["tight"], p["slip"]) if p["wind"] else WINDING[k]
        line = []
        for j in range(LINKS + 1):
            t = j / LINKS
            v = RESTING[k][j] * idle + W[j] * p["wind"] + REACHING[k][j] * p["reach"] + LYING[k][j] * p["lie"]
            v += (compass(120 * k + 128) * sin(p["phase"] + k * 2.1 - t * 4.5) + Z * .5 * cos(p["phase"] + k - t * 4)) * p["wag"] * t
            if p["lie"] > .5:
                v.z = max(v.z, .032)
            out = math.hypot(v.x, v.y)
            if j and p["wind"] and out < LEG + .06:  # round the leg, never through it
                v.x, v.y = v.x * (LEG + .06) / out, v.y * (LEG + .06) / out
            line.append(v)
        line, R = fixed(line), Matrix.Identity(3)
        for j in range(LINKS):
            was = (RESTING[k][j + 1] - RESTING[k][j]).normalized()
            R = (R @ was).rotation_difference((line[j + 1] - line[j]).normalized()).to_matrix() @ R
            d[f"coil_{k}{j}"] = C @ move(line[j]) @ R.to_4x4() @ move(-RESTING[k][j])
    return d
def make(name, *keys, also=None):
    """foekit's clip, and with it the size of the light and of the petals."""
    was = []
    def with_sizes(p):
        d = solve(p)
        was.append(dict(SIZES))
        return d
    act = foekit.clip(name, BASE, with_sizes, *keys, also=also)
    for f, sizes in enumerate(was):
        for bone, s in sizes.items():
            b = rig.pose.bones[bone]
            b.scale = s
            b.keyframe_insert("scale", frame=f + 1)
    for c in act.fcurves:
        if c.data_path.endswith("scale"):
            for q in c.keyframe_points:
                q.interpolation = "LINEAR"
    return act
def of(*parts, **more):
    """One pose made of several; the later ones win."""
    out = {}
    for k in (*parts, more):
        out.update(k)
    return out
while_ = lambda f, a, b: ramp(f, a, a + 2) * (1 - ramp(f, b - 2, b))
FULL = dict(z=0., lean=0., side=0., big=88., small=72., curl=30., front=24., grow=.30, out_b=-.12, out_s=-.23, up_b=.120, up_s=-.01, leaf=5., cup=.02, glim=-.30, size=1., bloom=1., lz=.035)
WIDE = of(FULL, big=94., small=78., front=27., leaf=12., lie=1., wag=.02, bloom=1.12, lz=.05)
BITE = of(FULL, big=36., small=36., curl=22., front=0., grow=.12, out_b=-.02, out_s=-.05, up_b=.06, up_s=.03, tongue=1., leaf=5., cup=-.19, wind=1., size=.95, bloom=.95, ly=.335, lz=.23, tip=34.)
def beat(f, n=20):
    """Two squeezes in forty frames: quick in, slow out."""
    t = (f % n) / n
    return smooth(ramp(t, 0, .22)) * (1 - smooth(ramp(t, .30, .95)))
def dying(f):
    """The petals drop off one after the other, right round; the light goes last."""
    out = {}
    for n, k in enumerate((0, 6, 3, 8, 1, 5, 9, 2, 7, 4)):
        out[f"off{k}"] = ramp(f, 3 + n * 2.1, 8 + n * 2.1) ** 2.2
        g = f - (8 + n * 2.1)
        if g > 0:                                    # one small bounce
            out[f"off{k}"] -= .055 * abs(sin(g * .8)) * math.exp(-g * .35)
    return out
CLIPS = [
    # Nearly still: the light in the breaks comes and goes like breath, and one petal is not quite down.
    make("Closed", (0, "line", {}), (60, "line", {}), also=lambda f: {"glim": -.013 * (.5 + .5 * cos(2 * pi * f / 60)), "size": .05 * sin(2 * pi * f / 60 - 1.2), "bloom": .05 * sin(2 * pi * f / 60 - 1.2), "p4": 1.6 + .5 * sin(2 * pi * f / 60), "p9": .8}),
    make("Appear", (0, "line", dict(z=-.42, lean=-9., side=7.)), (4, "out", dict(z=-.33, lean=6.)), (8, "inout", dict(z=-.30, lean=-7., side=-6.)), (15, "in", dict(z=.055, lean=5., side=5.)), (20, "in", dict(z=-.065, lean=2., side=-3.5)), (24, "out", dict(z=-.035)), (30, "inout", BASE),
         also=lambda f: {**{f"p{k}": 9 * max(0, sin(2 * pi * (f / 9 - k / PETALS))) * while_(f, 9, 24) for k in range(PETALS)}, "yaw": 2.5 * sin(f * 2.2) * while_(f, 1, 15)}),
    # Somebody is close: the wedges lift a finger's width, one after the other, and light runs round.
    make("Tremble", (0, "line", {}), (4, "out", dict(z=-.035, size=.42, bloom=.42, lz=-.03, glim=.004)), (14, "line", {}), (18, "inout", BASE),
         also=lambda f: {**{f"p{k}": while_(f, 0, 18) * (2.6 + 2.2 * sin(f * 2.4 + k * 2.6)) for k in range(PETALS)}, "side": .9 * sin(f * 2.7) * while_(f, 0, 18), "lean": .9 * cos(f * 2.3) * while_(f, 0, 18)}),
    # Up go all the petals at once, the roots with them; at frame 11 the points meet round the leg, and the roots pull tight.
    make("Snap", (0, "line", {}), (5, "out", of(FULL, z=.05, big=84., small=68., reach=1., size=.8, bloom=.6, lz=-.06)), (7, "line", dict(z=.055, big=88., small=72.)), (10, "in", of(BITE, z=0., big=29., small=30., curl=30., reach=.35, wind=.65, tight=1.35, tongue=.55, ly=.18, lz=.165, tip=15.)),
         (13, "out", dict(big=42., small=41., reach=0., wind=1., tight=1.12, tongue=1.1, ly=.35, lz=.255, tip=40.)), (17, "in", dict(big=32., small=32., tight=.97, tongue=.97)), (24, "inout", BITE),
         also=lambda f: {"side": 3 * sin(f * 1.9) * while_(f, 9, 22), "lean": 3 * cos(f * 1.7) * while_(f, 9, 22), "wag": .05 * while_(f, 3, 11), "phase": f * .8}),
    make("Hold", (0, "line", BITE), (40, "line", BITE),
         also=lambda f: {"big": -5 * beat(f), "small": -5 * beat(f), "tight": .035 - .055 * beat(f + 38), "slip": 7 * beat(f + 38), "size": .13 * beat(f + 34), "bloom": .16 * beat(f + 34), "lz": .012 * sin(2 * pi * f / 20), "tip": 3 * sin(2 * pi * f / 40), "side": .8 * sin(2 * pi * f / 20)}),
    # Missed: wide open, dazzled. The petals sway, the roots lie slack.
    make("Open", (0, "line", WIDE), (50, "line", WIDE), also=lambda f: {**{f"p{k}": 5.5 * sin(2 * pi * f / 50 + k * 1.9) for k in range(PETALS)}, "phase": 2 * pi * f / 50, "lz": .012 * sin(4 * pi * f / 50), "size": .07 * sin(4 * pi * f / 50), "bloom": .09 * sin(4 * pi * f / 50 + .5), "tip": 5 * sin(2 * pi * f / 50), "side": 1.2 * sin(2 * pi * f / 50 + 1)}),
    make("Release", (0, "line", BITE), (3, "out", dict(big=30., small=29., tight=.94)), (8, "out", of(FULL, z=.03, big=112., small=96., tongue=0., wind=.35, reach=.35, lie=.3, tight=1.6, leaf=16., size=.8, bloom=1.2, ly=.0, lz=.10, tip=0.)), (14, "in", dict(z=0., wind=0., reach=.0, lie=1., big=88., small=70.)), (24, "inout", WIDE),
         also=lambda f: {"wag": .06 * while_(f, 4, 20), "phase": f * .5}),
    # It gives up and lies down again, large petals last.
    make("Close", (0, "line", WIDE), (5, "out", dict(big=101., small=84., size=.7, bloom=.6, lz=-.03, tip=0.)), (12, "in", dict(small=0., out_s=0., up_s=0., lie=0., wag=0., big=50., curl=8., front=0., grow=.05, out_b=0., up_b=.03, size=.3, bloom=.3, lz=-.045, cup=0.)), (16, "in", of(BASE, z=-.065, lean=4.6)), (18, "out", dict(z=-.035, big=2.)), (22, "inout", BASE)),
    # Hurt: it flinches, light first.
    make("Hit", (0, "line", WIDE), (2, "out", dict(z=-.015, lean=-6., side=4., big=78., small=62., size=.62, bloom=.72, lz=.0, tip=-14., leaf=2.)), (5, "inout", dict(lean=4., side=-2., big=103., small=87., size=1.1, bloom=1.2, lz=.07, tip=8.)), (12, "inout", WIDE), also=lambda f: {"phase": 2 * pi * f / 12}),
    make("Hit_Holding", (0, "line", BITE), (2, "out", dict(lean=-6., side=4., big=45., small=50., tight=1.12, size=.6, bloom=.7, ly=.30, tip=18.)), (5, "inout", dict(lean=3., side=-2., big=27., small=32., tight=.97, size=1.05, bloom=1.1, ly=.35, tip=40.)), (12, "inout", BITE)),
    make("Fall", (0, "line", WIDE), (3, "out", of(WIDE, lean=-5., side=3., big=88., small=70., size=1.25, bloom=1.35, lz=.09)), (10, "inout", dict(lean=0., side=0., leaf=30., size=.9, bloom=1.)), (26, "line", dict(leaf=44., size=.55, bloom=.8, lz=.0, tip=30., wag=0.)), (31, "in", dict(size=.02, bloom=.02, lz=-.05)), (34, "line", {}), also=dying),
]
NAMES = tuple(c.name for c in CLIPS)
flower, _ = finish(ROOT, "Snarebloom", rig, "SnarebloomBody", actions=CLIPS, strength=1.7)

# ---- what the game needs to know ---------------------------------------------------------------------------------------------------
def posed(clip_, frame):
    rest(rig)
    rig.animation_data.action = next(a for a in bpy.data.actions if a.name == clip_)
    bpy.context.scene.frame_set(frame)
def path(clip_, bone, tail=False):
    """[frame, to its right, up, ahead] for every frame of a clip."""
    out = []
    for f in range(1, int(next(a for a in bpy.data.actions if a.name == clip_).frame_range[1]) + 1):
        posed(clip_, f)
        h = rig.pose.bones[bone].tail if tail else rig.pose.bones[bone].head
        out.append([f, round(h.x, 3), round(h.z, 3), round(h.y, 3)])
    return out
def points():
    me = flower.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    return [(v.co.copy(), flower.vertex_groups[max(g.groups, key=lambda x: x.weight).group].name) for v, g in zip(me.vertices, flower.data.vertices)]
tally = {}
for f in flower.data.polygons:
    name = flower.vertex_groups[flower.data.vertices[f.vertices[0]].groups[0].group].name[:4]
    tally[name] = tally.get(name, 0) + len(f.vertices) - 2
print("WHERE", tally)
def size_of(clip_, frame):
    posed(clip_, frame)
    co = [p for p, _ in points()]
    return [round(max(math.hypot(v.x, v.y) for v in co if v.z > .03), 2), round(max(v.z for v in co), 2)]
print("SIZE (reach, height)", {f"{c} {f}": size_of(c, f) for c, f in (("Closed", 1), ("Open", 1), ("Hold", 1), ("Snap", 6), ("Snap", 11))})
near = {}
for f in (1, 6, 11, 16):
    posed("Hold", f)
    for v, name in points():
        if .06 < v.z < .62 and not name.startswith(("base", "cup", "glim")):
            near[name[:4]] = min(near.get(name[:4], 9), math.hypot(v.x, v.y))
print("NEAREST TO THE MIDDLE while it holds (the leg reaches", LEG, "):", {k: round(v, 3) for k, v in near.items()})
(ROOT / "contact.json").write_text(json.dumps({
    "about": "Metres and frames (30 a second, first frame 1). Paths are [frame, to its right, up, ahead of the root].",
    "strikes": {"Snap": {"what": "petals and roots shut round a leg in the middle", "frames": [10, 13], "contact": 11, "radius": .32, "from_height": 0., "to_height": .6, "bone": "grip", "path_of_petal_04_point": path("Snap", "petal_04", True)}},
    "grip": {"bone": "grip", "leg_radius": LEG, "leg_height": .6, "held_from": "Snap 14", "clips": ["Hold", "Hit_Holding"]},
    "weak": {"bone": "light", "radius": .22, "open": {"Open": [1, 51], "Hold": [1, 41], "Snap": [5, 25], "Release": [1, 25], "Hit": [1, 13], "Hit_Holding": [1, 13], "Close": [1, 9]},
             "place": {c: path(c, "light")[0][1:] for c in ("Open", "Hold")}},
    "shut": {"clips": ["Closed", "Tremble"], "radius": .75, "height": size_of("Closed", 1)[1]}}, indent=1) + "\n", encoding="utf-8")
print("BONES", len(rig.data.bones), "CLIPS", len(CLIPS))

if PREVIEW:
    view = Preview(rig, (flower,), (640, 640), line=.0045)
    snow_ground("8f8b7c")
    only_ = sys.argv[-1].split("=")[1].split(",") if sys.argv[-1].startswith("only=") else None
    # A leg to hold on to.
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=LEG, depth=.9, location=(0, 0, .45))
    limb = bpy.context.object
    m = bpy.data.materials.new("Leg")
    m.use_nodes = True
    m.node_tree.nodes.clear()
    paint, end = m.node_tree.nodes.new("ShaderNodeEmission"), m.node_tree.nodes.new("ShaderNodeOutputMaterial")
    paint.inputs[0].default_value = (*lin("c8997a"), 1)
    m.node_tree.links.new(paint.outputs[0], end.inputs[0])
    limb.data.materials.append(m)
    def look(name, clip_, frame, yaw, scale=2.0, focus=(0, 0, .25), lift=.27, size=(832, 530), leg=False):
        if only_ and not any(name.startswith(k) for k in only_):
            return
        limb.hide_render = not leg
        bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y = size
        view.pose(clip_, frame)
        view.shot(name, yaw, focus, scale, lift)
    def far(name, clip_, frame, yaw, leg=False):
        """As big as on the player's screen: 18 m off, 11 m up, 29 degrees down, 1080 lines."""
        if only_ and not any(name.startswith(k) for k in only_):
            return
        limb.hide_render = not leg
        view.pose(clip_, frame)
        cam, scene, a = view.cam, bpy.context.scene, radians(yaw)
        scene.render.resolution_x, scene.render.resolution_y = 1920, 1080
        cam.data.type, cam.data.sensor_fit, cam.data.angle = "PERSP", "VERTICAL", radians(40)
        cam.location = V((sin(a) * 18, cos(a) * 18, 11))
        cam.rotation_euler = V((-sin(a) * cos(radians(29)), -cos(a) * cos(radians(29)), -sin(radians(29)))).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = str(toonkit.PREVIEW / f"{name}.png")
        bpy.ops.render.render(write_still=True)
        cam.data.type, cam.data.sensor_fit = "ORTHO", "AUTO"
    far("f_closed", "Closed", 30, 180)
    far("f_open", "Open", 1, 20)
    far("f_hold", "Hold", 10, 20, True)
    look("a_open", "Open", 1, 8, 1.75, (0, 0, .27), .27)
    look("a_closed", "Closed", 30, 8, 1.75, (0, 0, .12), .27, (832, 330))
    look("a_hold", "Hold", 1, 8, 1.75, (0, 0, .30), .33, leg=True)
    look("a_hold34", "Hold", 1, 60, 1.75, (0, 0, .30), .33, leg=True)
    look("a_closedgame", "Closed", 30, 180, 1.9, (0, 0, .1), .555)
    look("a_opengame", "Open", 1, 180, 2.4, (0, 0, .2), .555)
    look("a_holdgame", "Hold", 1, 20, 2.0, (0, 0, .3), .555, leg=True)
    look("a_fall", "Fall", 35, 20, 2.6, (0, 0, .1), .555)
    for c, frames, leg in (("Closed", 60, 0), ("Appear", 30, 0), ("Tremble", 18, 0), ("Snap", 24, 1), ("Hold", 40, 1), ("Open", 50, 0), ("Release", 24, 1), ("Close", 22, 0), ("Hit", 12, 0), ("Hit_Holding", 12, 1), ("Fall", 34, 0)):
        for i in range(8):
            f = 1 + round(frames * i / 8) if c in ("Closed", "Hold", "Open") else 1 + round(frames * i / 7)
            look(f"s_{c}_{i}_{f:02}", c, f, 75, 2.5, (0, 0, .42), .06, (300, 200), bool(leg))
            look(f"g_{c}_{i}_{f:02}", c, f, 20, 2.5, (0, 0, .30), .555, (300, 200), bool(leg))
lowest(rig, flower, [c for c in CLIPS if c.name not in ("Closed", "Appear", "Tremble", "Close")], -.12, ("base", "glimmer", "cup"))
reopened(ROOT, "Snarebloom", ("root", "base", "light", "grip", "petal_00", "coil_25"), NAMES)
