"""The memory of the dodge lesson, told anew (N292): the assassin's thrust is the old one, frame for frame; the guard turns aside and
ROLLS out of it, with the players' own roll. Blender 4.2, 30 frames a second, metres; the guard starts at the origin facing +Y, its
right hand on +X, which is where it rolls to.

  blender -b --python-exit-code 1 -P Art/Blender/Claude/DodgeLesson/build.py             solve, check, write FBX/DodgeLesson.fbx, timeline.json
  ... build.py -- strips <folder> [first last step] [close] [yaw <degrees>]              pictures from the game's camera (or close by)

The figures, the thrust and the library's roll come from Art/Blender/OpeningCast (read only), the bones' arithmetic from LostBattle.
"""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion, Vector

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.parent / "LostBattle"))
from figure import FINGERS, Feet, Skeleton, Track, V, move   # noqa: E402
from fight import LOW, READY, ease                           # noqa: E402

CAST = HERE.parents[1] / "OpeningCast"
TAKE, FPS, LAST = "DodgeRoll", 30, 75
TELL, ROLL, MISS = 9, 15, 29      # his blade flashes, the guard dives, the thrust is at its longest
FAR = 3.3                         # as far as a player's roll goes, less what the crouch already gives
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

bpy.ops.wm.open_mainfile(filepath=str(CAST / "OpeningDuel.blend"))
scene = bpy.context.scene
scene.render.fps = FPS
rigs = [bpy.data.objects["Armature"], bpy.data.objects["AssassinRig"]]
library = {}
for file, names in ((CAST / "echo_guard.blend", ("Roll", "Sword_Idle")), (CAST / "Tutorial/Tutorial.blend", ("DodgeAssassin",))):
    with bpy.data.libraries.load(str(file)) as (src, dst):
        dst.actions = [a for a in src.actions if a.split("|")[-1] in names]
    library.update({n: a for a in dst.actions for n in names if a.name.split("|")[-1].split(".")[0] == n})


def sample(action, f, moving=("pelvis",)):
    """The bones' own turns (and some bones' places) in a clip."""
    rows = {}
    for c in action.fcurves:
        part = c.data_path.split('"')
        if len(part) != 3:
            continue
        row = rows.setdefault(part[1], [1, 0, 0, 0, 0, 0, 0])
        if part[2] == "].rotation_quaternion":
            row[c.array_index] = c.evaluate(f)
        elif part[2] == "].location" and part[1] in moving:
            row[4 + c.array_index] = c.evaluate(f)
    return {n: (Quaternion(v[:4]).normalized(), Vector(v[4:])) for n, v in rows.items()}


idle = sample(library["Sword_Idle"], 1)
body = Skeleton(rigs[0], {n: q for n, (q, _) in idle.items()})
still = {n: (Quaternion(), Vector()) for n in body.names}
assassin = [body.world(dict(still, **sample(library["DodgeAssassin"], f, ("root", "pelvis")))) for f in range(LAST + 1)]

# ---- The guard ----------------------------------------------------------------------------------------------------
OUT = FAR + .30                   # where it comes to stand
G = [
    (0, dict(READY)),
    (TELL, dict(drop=.14, bend=13)),
    (ROLL - 3, dict(yaw=-38., drop=.30, bend=26, twist=-10, x=.10, l_dir=V(-.4, .8, -.2), r_dir=V(.5, .7, -.4))),
    (ROLL, dict(yaw=-90., x=.30, drop=.36, bend=36, twist=0)),
    (ROLL + 27, dict(LOW, x=OUT, yaw=-90., drop=.38, bend=28, twist=20)),
    # Up, and round to face him again.
    (ROLL + 33, dict(x=OUT + .04, yaw=-30., drop=.24, bend=16, twist=-6)),
    (ROLL + 40, dict(READY, x=OUT, yaw=50., drop=.15, bend=12)),
    (LAST - 8, dict(drop=.11)),
    (LAST, dict()),
]
track = Track(G)
feet_ = Feet(track)


def roll_travel(u):
    """How much of the way is done at clip frame u: a push, one speed through the air and over the back, at rest once both feet are down."""
    a, b, c, d = 1.5, 5., 25.5, 27.3
    full = (b - a) / 2 + (c - b) + (d - c) / 2
    if u <= a:
        return 0.
    if u <= b:
        return (u - a) ** 2 / (2 * (b - a)) / full
    if u <= c:
        return ((b - a) / 2 + u - b) / full
    return 1 - (max(0., d - u) ** 2 / (2 * (d - c))) / full


def rolling(f):
    """(clip frame, weight, x) while it rolls, or None."""
    u = f - ROLL
    if u <= -3 or u >= 34:
        return None
    clip = min(29., max(1., u + 1.))
    return clip, ease((u + 3) / 5) * (1 - ease((u - 26) / 8)), .30 + FAR * roll_travel(clip)


def rolled(clip):
    local = dict(still, **sample(library["Roll"], clip))
    for n, (q, _) in idle.items():
        if n.endswith("_r") and n.split("_")[0] in FINGERS:
            local[n] = (q, Vector())
    return local


def court(x, y, yaw):
    m = body.rest["root"].inverted() @ move((x, y, 0)) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ body.rest["root"]
    return m.to_quaternion(), m.translation.copy()


# The turn into it is made on the ball of the right foot; after it the feet stand where the roll puts them down.
feet_.step("l", 9, 14, (.04, .02), at=ROLL, high=.07)
clip, _, x = rolling(ROLL + 27)
w = body.world(dict(rolled(clip), root=court(x, 0, -90.)))
for s, turn in (("l", 8), ("r", -22)):
    ball = w["ball_" + s].translation
    feet_.put(s, ROLL + 1, ROLL + 26, ball.x, ball.y, -90 + turn, .3)
feet_.step("r", ROLL + 28, ROLL + 34, at=ROLL + 35, high=.10)
feet_.step("l", ROLL + 32, ROLL + 39, at=ROLL + 40, high=.10)
feet_.step("r", ROLL + 37, ROLL + 43, at=ROLL + 44, high=.08)

short = {}


def pose(f, phi=None):
    p = track.at(f)
    feet = {s: feet_.at(s, f) for s in "lr"}
    r = rolling(f)
    if r:
        p["x"] += (r[2] - p["x"]) * r[1]
        p["yaw"] += (-90 - p["yaw"]) * r[1]
        feet = {s: (v[0], v[1], 0. if not v[3] else v[2], v[3]) for s, v in feet.items()}
    out = body.solve(p, feet, phi=phi)
    short[f] = body.short
    return out


def off_the_ground(w, least=.05):
    """The sword goes round with the hand: it is laid flat where it would go into the stones."""
    wrist, tip = w["hand_r"].translation, body.steel(w, .97)
    if tip.z >= least:
        return w
    v = tip - wrist
    flat = v.xy.normalized() * math.sqrt(max(0., v.length_squared - (least - wrist.z) ** 2))
    turn = v.rotation_difference(Vector((flat.x, flat.y, least - wrist.z))).to_matrix().to_4x4()
    about = move(wrist) @ turn @ move(-wrist)
    return {n: about @ m if n == "hand_r" or (n.endswith("_r") and n.split("_")[0] in FINGERS) else m for n, m in w.items()}


def on_the_back(w):
    """The clip rolls through the ground rather than over it: the body is lifted by as much as it is thick."""
    deep = max(.10 - w[n].translation.z for n in ("pelvis", "spine_01", "spine_03", "neck_01"))
    return w if deep <= 0 else {n: m if n == "root" else move((0, 0, deep)) @ m for n, m in w.items()}


def eased(rows):
    """An arm or a leg never turns faster than a person's: where it would, the turn is spread over the frames beside it."""
    limbs = [k + s for k in ("upperarm", "lowerarm", "hand", "thigh", "calf", "foot") for s in ("_l", "_r")]
    turns = [body.local(w) for w in rows]
    for n in limbs:
        leg = n[:-2] in ("thigh", "calf", "foot")
        free = [not leg or ROLL - 3 <= f <= ROLL + 24 for f in range(len(rows))]
        for f in range(5, len(rows) - 5):
            if free[f] and abs(turns[f - 1][n][0].dot(turns[f][n][0])) < .5:
                a, b = turns[f - 5][n][0].copy(), turns[f + 3][n][0].copy()
                for k in range(1, 8):
                    if free[f - 5 + k]:
                        turns[f - 5 + k][n] = (a.slerp(b, k / 8), turns[f - 5 + k][n][1])
        for _ in range(60):
            qs = [t[n][0] for t in turns]
            fast = {g for f in range(1, len(qs)) if math.degrees(2 * math.acos(min(1, abs(qs[f - 1].dot(qs[f]))))) > 38 for g in (f - 1, f)}
            if not fast:
                break
            for f in fast:
                if free[f] and 0 < f < len(qs) - 1:
                    turns[f][n] = (qs[f].slerp(qs[f - 1].slerp(qs[f + 1], .5), .6), turns[f][n][1])
    return [off_the_ground(body.world(t), .02) for t in turns]


asked = []
for f in range(LAST + 1):
    pose(f)
    asked.append(body.asked)
phi = [dict(r=r, l=l) for r, l in zip(body.easiest([q["r"] for q in asked]), body.easiest([q["l"] for q in asked]))]
guard = []
for f in range(LAST + 1):
    w = pose(f, phi[f])
    r = rolling(f)
    if r and r[1] > 0:
        mine, clip = body.local(w), rolled(r[0])
        mixed = {n: (mine[n][0].slerp(clip[n][0], r[1]), mine[n][1].lerp(clip[n][1], r[1])) for n in body.names}
        w = off_the_ground(on_the_back(body.world(dict(mixed, root=mine["root"]))))
    guard.append(w)
guard = eased(guard)
frames = [guard, assassin]

# ---- What must hold -----------------------------------------------------------------------------------------------
trouble = []
# The thrust goes along x = 0: from where it could reach it the guard's body is out of its line.
gaps = {f: min((guard[f][n].translation - body.steel(assassin[f], .94)).xy.length for n in ("pelvis", "spine_03", "Head", "foot_l", "foot_r")) for f in range(22, 40)}
if min(gaps.values()) < .7:
    trouble.append(("the blade is too near", {f: round(g, 2) for f, g in gaps.items()}))
for f in range(LAST + 1):
    away = rolling(f)
    if short[f] > .012 and not away:
        trouble.append(("leg too short", f, round(short[f], 3)))
    if f and not (away and away[1] > .02):
        for s in "lr":
            if feet_.at(s, f)[3] and feet_.at(s, f - 1)[3]:
                slip = (guard[f]["ball_" + s].translation - guard[f - 1]["ball_" + s].translation).xy.length
                if slip > .012:
                    trouble.append(("slides", s, f, round(slip, 3)))
    if body.steel(guard[f], .97).z < -.03:
        trouble.append(("blade in the ground", f))
    low = min((guard[f][n].translation.z, n) for n in body.names if not n.startswith(("ball", "root")))
    if low[0] < -.02:
        trouble.append(("in the ground", low[1], f, round(low[0], 2)))
turns = [body.local(w) for w in guard]
for f in range(1, LAST + 1):
    for n in ("upperarm_r", "lowerarm_r", "hand_r", "upperarm_l", "lowerarm_l", "hand_l", "thigh_l", "calf_l", "thigh_r", "calf_r", "foot_l", "foot_r", "spine_02"):
        q = turns[f - 1][n][0].rotation_difference(turns[f][n][0])
        jump = math.degrees(min(q.angle, 2 * math.pi - q.angle))
        if jump > 48:
            trouble.append(("jerks", n, f, round(jump)))
for t in trouble:
    print("TROUBLE", *t)
flash = body.steel(assassin[TELL], .94)
end = guard[LAST]["pelvis"].translation
report = dict(fps=FPS, take=TAKE, last=LAST, beats=dict(tell=TELL, rolls=ROLL, miss=MISS, stands=ROLL + 27),
              flash=[round(c, 3) for c in flash], stands=[round(c, 3) for c in end], nearest=round(min(gaps.values()), 3),
              thrust=[round(c, 3) for c in body.steel(assassin[MISS], .94)])
print("DODGE", report)


def store(name, rows):
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    turns = [body.local(w) for w in rows]
    for n in body.names:
        keys = []
        for l in turns:
            q, v = l[n][0].copy(), l[n][1]
            if keys and q.dot(keys[-1][0]) < 0:
                q.negate()
            keys.append((q, v))
        for j, prop, size in ((0, "rotation_quaternion", 4), (1, "location", 3)):
            if j and n not in ("root", "pelvis"):
                continue
            for k in range(size):
                c = action.fcurves.new(f'pose.bones["{n}"].{prop}', index=k, action_group=n)
                c.keyframe_points.add(len(keys))
                c.keyframe_points.foreach_set("co", [v for at, row in enumerate(keys) for v in (float(at), row[j][k])])
                for key in c.keyframe_points:
                    key.interpolation = "LINEAR"
                c.update()
    return action


for ac in list(bpy.data.actions):
    bpy.data.actions.remove(ac)
actions = []
for rig, who, rows in zip(rigs, ("Guard", "Assassin"), frames):
    rig.animation_data_clear()
    rig.matrix_world = Matrix.Identity(4)
    for b in rig.pose.bones:
        b.rotation_mode = "QUATERNION"
        b.matrix_basis = Matrix.Identity(4)
    actions.append(store(TAKE + who, rows))
scene.frame_start, scene.frame_end = 0, LAST

if not args:
    rigs[0].animation_data_create()
    scene.frame_set(0)
    bpy.ops.object.select_all(action="DESELECT")
    rigs[0].select_set(True)
    bpy.context.view_layer.objects.active = rigs[0]
    (HERE / "FBX").mkdir(exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(HERE / "FBX/DodgeLesson.fbx"), use_selection=True, object_types={"ARMATURE"},
                             apply_scale_options="FBX_SCALE_ALL", add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True,
                             bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0., primary_bone_axis="Y", secondary_bone_axis="X")
    (HERE / "timeline.json").write_text(json.dumps(report, indent=2))
    print("[Echo] wrote", TAKE)
else:
    from strips import strips   # noqa: E402
    for rig, ac in zip(rigs, actions):
        rig.animation_data_create()
        rig.animation_data.action = ac
    if "yaw" in args:
        # As if the take were laid into the garden at another angle than 90.
        at = args.index("yaw")
        spun = Matrix.Rotation(math.radians(90 - float(args[at + 1])), 4, "Z")
        for rig in rigs:
            rig.matrix_world = spun
        frames = [[{"pelvis": spun @ w["pelvis"]} for w in rows] for rows in frames]
        del args[at:at + 2]
    strips(scene, frames, args[1:])
