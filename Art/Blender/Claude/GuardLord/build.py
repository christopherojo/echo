"""The Guard-lord on the move: ChatGPT's model and six takes (Art/Blender/Saltcoast/GuardLord), plus Claude's takes with real footwork.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Opens ../../Saltcoast/GuardLord/GuardLord.blend without changing it. Model, colours, rig and the takes Guard, Ward, BellBreak
and Disarm are theirs; Walk, Side, Lunge, Reap, ReapBack, Dash, Leap, Backstep and Call are new, because hers all had planted feet.
All in place: the game moves her. Blender -Y is ahead, +X her left. 30 fps, frame 1 is time 0.
Writes GuardLord.fbx, GuardLord.blend and contact.json (per frame: lateral, height, forward of the bend of the hook).
"""
import bpy, json, sys
from math import pi, sin, cos, radians
from pathlib import Path
from mathutils import Matrix, Vector as V

ROOT = Path(__file__).resolve().parent
SOURCE = ROOT.parents[1] / "Saltcoast/GuardLord"
PREVIEW = Path(sys.argv[sys.argv.index("preview") + 1]) if "preview" in sys.argv else None
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.open_mainfile(filepath=str(SOURCE / "GuardLord.blend"))
rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
mesh = next(o for o in bpy.data.objects if o.type == "MESH" and o.parent == rig)
scene = bpy.context.scene
scene.render.fps = 30
TIP = V((.17, -2.13, 0))
rz, rx, ry = (lambda t: Matrix.Rotation(t, 3, "Z")), (lambda t: Matrix.Rotation(t, 3, "X")), (lambda t: Matrix.Rotation(t, 3, "Y"))

# down: crouch. off: hips aside, ahead. yaw: chest, + to her left. hand: right fist. swing: shaft, - to her right. lift: tip up.
# lean: forward. trail: coat. two: left hand on the shaft. left/right foot: x, y, height, turned out, heel up.
GUARD = dict(down=0., off=(0., 0.), yaw=-.34, hand=(-.38, -.39, 1.2), swing=.19 - .53, lift=.19, lean=.04, trail=0., two=0.,
             left=(.31, -.26, 0., .23, 0.), right=(-.31, .26, 0., -.23, 0.))
GUARD["swing"] = .19 * 0 - .34 * 0 + -.34   # her own guard: shaft follows the chest
def pose(base=GUARD, **changes):
    assert set(changes) <= set(GUARD), changes
    return {**base, **changes}

def mix(a, b, u):
    return {k: tuple(p + (q - p) * u for p, q in zip(a[k], b[k])) if isinstance(a[k], tuple) else a[k] + (b[k] - a[k]) * u for k in a}

EASE = {"smooth": lambda u: u * u * (3 - 2 * u), "in": lambda u: u * u, "out": lambda u: 1 - (1 - u) ** 2, "line": lambda u: u,
        "snap": lambda u: 1 - (1 - u) ** 3}

frame = 1
def setbone(name, at, turn=Matrix.Identity(3), stretch=1.):
    b = rig.pose.bones[name]
    b.rotation_mode = "QUATERNION"
    q = turn.to_quaternion()
    if q.dot(b.rotation_quaternion) < 0:
        q.negate()
    b.rotation_quaternion, b.location, b.scale = q, at, (1, 1, stretch)
    for path in ("location", "rotation_quaternion", "scale"):
        b.keyframe_insert(data_path=path, frame=frame)

def limb(a, b, pole, l1, l2, upper, lower):
    d = b - a
    reach = min(d.length, (l1 + l2) * .999)
    d.normalize()
    b = a + d * reach
    along = (reach * reach + l1 * l1 - l2 * l2) / (2 * reach)
    mid = a + d * along + (pole - d * pole.dot(d)).normalized() * max(0, l1 * l1 - along * along) ** .5
    for p, q, name, length in ((a, mid, upper, l1), (mid, b, lower, l2)):
        setbone(name, p, V((0, 0, -1)).rotation_difference(q - p).to_matrix(), (q - p).length / length)
    return b

stretched = []
def put(p, name):
    """Poses every bone for one frame; returns the bend of the hook."""
    hip = V((p["off"][0], -p["off"][1] - p["lean"] * .43, 1.036 - p["down"]))
    chest = rz(p["yaw"]) @ rx(p["lean"])
    up = hip + V((0, 0, .07))
    setbone("Hip", hip, rz(p["yaw"] * .55))
    setbone("Torso", up, chest)
    setbone("Head", up + chest @ V((0, 0, .516)), rz(p["yaw"] * .2) @ rx(p["lean"] * .3))
    for i in range(9):
        a = (4 - i) * .32
        setbone(f"Mantle{i}", hip + chest @ V((.24 * sin(a), .19 * cos(a), .46)), rz(-a + p["yaw"] * .45) @ rx(.16 + p["trail"] * .62 + .023 * sin(i + frame * .32)))
    grip = V(p["hand"])
    shaft = rz(p["swing"]) @ rx(-p["lift"])
    for s in (1, -1):
        side = str(s)
        x, y, z, out, heel = p["left"] if s == 1 else p["right"]
        turn = rz(out) @ rx(heel)
        # The boot turns about its toe, so a raised heel lifts the ankle.
        toe = V((x, y, z)) + rz(out) @ V((0, -.19, 0))
        boot = toe + turn @ V((0, .19, 0))
        setbone("Boot" + side, boot, turn)
        ankle = boot + turn @ V((0, 0, .161))
        joint = hip + rz(p["yaw"] * .55) @ V((s * .136, 0, 0))
        if (ankle - joint).length > 1.035:
            stretched.append((name, frame, side, round((ankle - joint).length, 3)))
        limb(joint, ankle, V((s * .3, -1, 0)), .52, .50, "Thigh" + side, "Shin" + side)
        shoulder = up + chest @ V((s * .26, 0, .4))
        free = shoulder + chest @ V((.12, -.41, -.23))
        target = grip if s == -1 else free.lerp(grip + shaft @ V((0, -.42, 0)), p["two"])
        if (target - shoulder).length > .675:
            target = shoulder + (target - shoulder).normalized() * .675
        if s == -1:
            grip = target.copy()
        limb(shoulder, target, V((s * .8, .38, -.76)), .35, .33, "Upper" + side, "Lower" + side)
        setbone("Hand" + side, target)
    setbone("Hook", grip, shaft)
    return grip + shaft @ TIP

# ---- the takes ----------------------------------------------------------------------------------------------------------
G = GUARD
# Lunge: weight back on the rear foot, hook high; then the front foot goes and everything follows it.
lu_back = pose(down=.10, off=(-.05, -.17), yaw=-.62, hand=(-.52, .10, 1.55), swing=-.20, lift=.36, lean=-.16, trail=.10, two=.0, left=(.30, -.20, .05, .1, -.20))
lu_hold = pose(lu_back, down=.13, off=(-.06, -.21), hand=(-.54, .15, 1.58), lift=.42)
lu_hit = pose(down=.30, off=(.02, .16), yaw=.42, hand=(-.16, -.98, 1.02), swing=.04, lift=-.06, lean=.42, trail=.62, two=.0, left=(.24, -.60, 0., .05, 0.), right=(-.26, .47, 0., -.45, .85))
lu_over = pose(lu_hit, down=.34, off=(.02, .20), hand=(-.14, -1.0, .94), lift=-.13, lean=.48, trail=.35)
# Reap: low and turned away, the hook dragging on her right; then all the way round to her left.
re_wind = pose(down=.24, off=(-.06, -.08), yaw=-1.12, hand=(-.68, .02, .78), swing=-1.72, lift=-.30, lean=.24, trail=.18, two=.0, left=(.30, -.34, 0., -.15, 0.), right=(-.34, .30, 0., -.5, 0.))
re_hold = pose(re_wind, down=.27, yaw=-1.26, swing=-1.90, lift=-.31)
re_mid = pose(down=.22, off=(0., .10), yaw=.05, hand=(-.18, -.76, .74), swing=-.10, lift=-.20, lean=.32, trail=.70, left=(.28, -.46, 0., .1, 0.), right=(-.30, .38, 0., -.4, .55))
re_end = pose(down=.17, off=(.04, .08), yaw=1.18, hand=(.24, -.58, .92), swing=1.32, lift=-.12, lean=.20, trail=.72, left=(.30, -.42, 0., .3, 0.), right=(-.28, .30, 0., -.2, .45))
re_over = pose(re_end, yaw=1.36, hand=(.30, -.50, .95), swing=1.60, lift=-.05, trail=.40)
# ReapBack: from there the other way, a step with the right foot.
rb_wind = pose(re_over, down=.23, off=(.05, -.02), yaw=1.46, hand=(.33, -.44, .98), swing=1.86, lift=.0, trail=.2)
rb_mid = pose(down=.20, off=(0., .12), yaw=.10, hand=(-.10, -.78, .86), swing=.08, lift=-.16, lean=.30, trail=.65, left=(.30, -.06, 0., .3, .3), right=(-.24, -.36, 0., -.05, 0.))
rb_end = pose(down=.18, off=(-.04, .08), yaw=-1.12, hand=(-.62, -.30, .92), swing=-1.36, lift=-.05, lean=.16, trail=.75, left=(.30, .12, 0., .4, .35), right=(-.28, -.34, 0., -.3, 0.))
rb_over = pose(rb_end, yaw=-1.28, swing=-1.62, lift=.03, trail=.4)
# Dash: wound down like a spring, the hook held out behind her right side; it stays out there all the way.
da_wind = pose(down=.36, off=(-.05, -.16), yaw=-.80, hand=(-.70, .20, .72), swing=-2.10, lift=-.16, lean=.52, trail=.10, left=(.26, -.36, 0., .0, 0.), right=(-.30, .46, 0., -.4, .5))
da_hold = pose(da_wind, down=.40, off=(-.05, -.20), lean=.58)
da_run = pose(down=.24, off=(0., .10), yaw=-.30, hand=(-.66, -.18, .86), swing=-1.40, lift=-.06, lean=.66, trail=1.45)
da_stop = pose(down=.30, off=(0., -.18), yaw=.10, hand=(-.50, -.52, .86), swing=-.80, lift=-.14, lean=-.10, trail=-.10, left=(.32, -.58, 0., .1, -.25), right=(-.32, .16, 0., -.4, 0.))
# Leap: down, up with both knees drawn in and the hook over her head, and the hook lands first.
le_down = pose(down=.42, off=(0., -.06), yaw=-.25, hand=(-.50, .02, .92), swing=-.45, lift=-.05, lean=.44, trail=.05, left=(.30, -.22, 0., .15, .25), right=(-.30, .24, 0., -.2, .45))
le_up = pose(down=-.02, off=(0., .06), yaw=-.45, hand=(-.44, .02, 1.78), swing=-.12, lift=1.05, lean=-.10, trail=.9, left=(.24, -.02, -.02, .1, .9), right=(-.24, .34, .02, -.1, 1.0))
le_top = pose(down=.02, off=(0., .04), yaw=-.35, hand=(-.36, .10, 1.86), swing=-.02, lift=1.45, lean=-.12, trail=1.1, left=(.24, -.26, .34, .1, .35), right=(-.26, .22, .22, -.1, .8))
le_hit = pose(down=.42, off=(0., .10), yaw=.30, hand=(-.14, -.78, .60), swing=.0, lift=-.26, lean=.62, trail=1.2, two=.0, left=(.32, -.36, 0., .1, 0.), right=(-.32, .36, 0., -.3, .5))
le_stuck = pose(le_hit, down=.46, off=(0., .06), lean=.56, trail=.3)
le_pull = pose(le_stuck, down=.32, off=(0., -.10), yaw=.05, hand=(-.26, -.66, .78), lift=-.24, lean=.24, trail=.05)
# Backstep: one hop away, hook across her.
ba_push = pose(down=.26, off=(0., .10), yaw=-.10, hand=(-.34, -.52, 1.06), swing=.10, lift=.12, lean=.24, trail=-.05, left=(.30, -.24, 0., .2, 0.), right=(-.30, .22, 0., -.2, 0.))
ba_air = pose(down=.06, off=(0., -.08), yaw=-.10, hand=(-.36, -.50, 1.18), swing=.24, lift=.30, lean=.10, trail=-.32, left=(.26, -.46, .10, .1, -.1), right=(-.28, .10, .12, -.2, .5))
ba_land = pose(down=.30, off=(0., .02), yaw=-.24, hand=(-.40, -.44, 1.02), swing=-.10, lift=.10, lean=.26, trail=.12, left=(.32, -.32, 0., .2, 0.), right=(-.32, .32, 0., -.3, .4))
# Call: the hook upright before her, raised and driven into the stones for every wave.
ca_hold = pose(down=.06, off=(0., .02), yaw=.05, hand=(-.10, -.54, 1.30), swing=0., lift=1.42, lean=.02, trail=.12, two=1.)
ca_high = pose(down=-.01, off=(0., -.03), yaw=.0, hand=(-.10, -.46, 1.66), swing=0., lift=1.46, lean=-.10, trail=.2, two=1., left=(.31, -.26, 0., .23, .1), right=(-.31, .26, 0., -.23, .25))
ca_hit = pose(down=.24, off=(0., .05), yaw=.05, hand=(-.10, -.60, 1.02), swing=0., lift=1.40, lean=.26, trail=.55, two=1.)

TAKES = {
    "Lunge": [(1, G, ""), (12, lu_back, "out"), (18, lu_hold, "smooth"), (22, lu_hit, "snap"), (27, lu_over, "out"), (33, lu_over, "line"), (46, G, "smooth")],
    "Reap": [(1, G, ""), (13, re_wind, "out"), (20, re_hold, "smooth"), (24, re_mid, "in"), (28, re_end, "out"), (32, re_over, "out"), (36, re_over, "line"), (52, G, "smooth")],
    "ReapBack": [(1, re_over, ""), (10, rb_wind, "smooth"), (14, rb_mid, "in"), (18, rb_end, "out"), (22, rb_over, "out"), (27, rb_over, "line"), (44, G, "smooth")],
    "Dash": [(1, G, ""), (14, da_wind, "out"), (21, da_hold, "smooth"), (24, da_run, "snap"), (33, da_run, "line"), (37, da_stop, "out"), (43, da_stop, "line"), (56, G, "smooth")],
    "Leap": [(1, G, ""), (10, le_down, "out"), (15, le_down, "line"), (18, le_up, "snap"), (25, le_top, "out"), (30, le_top, "line"), (34, le_hit, "in"), (38, le_stuck, "out"), (47, le_stuck, "line"), (53, le_pull, "smooth"), (66, G, "smooth")],
    "Backstep": [(1, G, ""), (4, ba_push, "out"), (8, ba_air, "out"), (12, ba_land, "in"), (15, ba_land, "line"), (22, G, "smooth")],
    "Call": [(1, G, ""), (15, ca_hold, "smooth"), (33, ca_hold, "line"), (47, ca_high, "smooth"), (51, ca_high, "line"), (55, ca_hit, "in"), (59, ca_hit, "line"), (75, ca_hold, "smooth")],
}

def step(turn, reach, high):
    """A foot in a walk: along the way it goes, height, heel. Down half the time, sliding back under her."""
    turn %= 1.
    if turn < .5:
        u = turn * 2
        return reach * (1 - 2 * u), 0., max(0., u - .62) * 1.5
    u = (turn - .5) * 2
    s = u * u * (3 - 2 * u)
    return reach * (2 * s - 1), high * sin(pi * u), .57 * (1 - u) ** 2 - .16 * sin(pi * u) * u

def walk(ahead, aside, reach, cycle, lean):
    """One loop: at reach metres either way per foot, she covers reach * 4 in a cycle (frames)."""
    frames = []
    for f in range(cycle + 1):
        t = f / cycle
        p = dict(GUARD)
        for name, s, phase in (("left", 1, 0.), ("right", -1, .5)):
            x, y, _, out, _ = GUARD[name]
            along, z, heel = step(t + phase, reach, .10 if ahead else .07)
            p[name] = (x * (.62 if ahead else 1.) + aside * along, y * (.45 if ahead else 1.) - ahead * along, z, out * (.6 if ahead else 1.), heel * (1. if ahead else .35))
        bob = cos(4 * pi * t)
        p.update(down=.075 + .022 * bob, lean=lean, yaw=-.34 + .07 * sin(2 * pi * t) * (1 if ahead else .4), trail=.16 * abs(ahead) + .05 + .04 * sin(4 * pi * t),
                 hand=(-.38, -.39 + .025 * sin(2 * pi * t), 1.17 + .015 * bob), off=(.02 * sin(2 * pi * t) + .03 * aside, .02 * ahead))
        frames.append(p)
    return frames

WALKS = {"Walk": (walk(1, 0, .44, 22, .12), .44 * 4 / (22 / 30)), "Side": (walk(0, 1, .27, 22, .06), .27 * 4 / (22 / 30))}

def at(keys, f):
    for (t0, a, _), (t1, b, ease) in zip(keys, keys[1:]):
        if f <= t1:
            return mix(a, b, EASE[ease]((f - t0) / (t1 - t0)))
    return keys[-1][1]

contact = {}
theirs = json.loads((SOURCE / "contact.json").read_text())
KEEP = ("Guard", "Ward", "BellBreak", "Disarm")
for action in list(bpy.data.actions):
    if action.name in KEEP:
        contact[action.name] = theirs[action.name]
    else:
        bpy.data.actions.remove(action)
for name in list(TAKES) + list(WALKS):
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data.action = action
    poses = [at(TAKES[name], f) for f in range(1, TAKES[name][-1][0] + 1)] if name in TAKES else WALKS[name][0]
    contact[name] = []
    for frame, p in enumerate(poses, 1):
        tip = put(p, name)
        contact[name].append([frame] + [round(v, 4) for v in (tip.x, tip.z, -tip.y)])
    low = min(k[2] for k in contact[name])
    print(f"{name}: {len(poses)} frames, hook lowest {low:.2f}" + (f", keeps pace at {WALKS[name][1]:.2f} m/s" if name in WALKS else ""))
    assert low > -.03, f"{name}: the hook goes into the floor"
print("legs pulled past their length:", stretched[:12], len(stretched))
(ROOT / "contact.json").write_text(json.dumps(contact))

for o in bpy.data.objects:
    o.select_set(o in (rig, mesh))
bpy.context.view_layer.objects.active = rig
frame = 1
rig.animation_data.action = bpy.data.actions["Guard"]
scene.frame_set(1)
bpy.ops.export_scene.fbx(filepath=str(ROOT / "GuardLord.fbx"), use_selection=True, object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_UNITS",
                         add_leaf_bones=False, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_simplify_factor=0)
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "GuardLord.blend"), compress=True)

if PREVIEW:
    PREVIEW.mkdir(parents=True, exist_ok=True)
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light, scene.display.shading.color_type = "STUDIO", "MATERIAL"
    scene.display.shading.show_cavity = scene.display.shading.show_shadows = True
    scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = 420, 380, 100
    for o in bpy.data.objects:
        o.hide_render = o not in (rig, mesh)
    bpy.ops.mesh.primitive_plane_add(size=9)
    cam = bpy.data.objects.new("Look", bpy.data.cameras.new("Look"))
    scene.collection.objects.link(cam)
    cam.data.lens, scene.camera = 46, cam
    cam.location = V((3.6, -5.6, 3.6))
    cam.rotation_euler = (V((0, -.5, .95)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    shots = {"Lunge": (12, 18, 22, 27, 38), "Reap": (13, 20, 23, 25, 28, 34), "ReapBack": (10, 13, 15, 18, 24), "Dash": (14, 21, 25, 30, 38), "Leap": (12, 18, 25, 32, 34, 44, 53),
             "Backstep": (4, 8, 13), "Call": (20, 47, 55), "Walk": (1, 5, 9, 12, 16, 20), "Side": (1, 6, 12, 17)}
    for name, frames in shots.items():
        rig.animation_data.action = bpy.data.actions[name]
        for f in frames:
            scene.frame_set(f)
            scene.render.filepath = str(PREVIEW / f"{name}{f:02d}.png")
            bpy.ops.render.render(write_still=True)

# Read the export back: every take there, and the hook where contact.json says.
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 30
bpy.ops.import_scene.fbx(filepath=str(ROOT / "GuardLord.fbx"), anim_offset=0)
rig = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
worst = 0.
for name, path in contact.items():
    action = next(a for a in bpy.data.actions if a.name.endswith("|" + name))
    rig.animation_data.action = action
    for f, x, z, y in path:
        bpy.context.scene.frame_set(int(action.frame_range[0]) + f - 1)
        worst = max(worst, (rig.matrix_world @ rig.pose.bones["Hook"].matrix @ TIP - V((x, -y, z))).length)
assert worst < .006, worst
print(f"PASS {len(contact)} takes, hook within {worst * 1000:.1f} mm")
