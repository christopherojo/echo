"""The lost battle, second telling: the guard and the assassin trade blows, each rolls out of one, they part, charge, and the
guard dies on the assassin's blade. Blender 4.2, 30 frames a second, metres; the guard starts facing +Y with its sword hand on +X,
which is the side the game's camera sees.

  blender -b --python-exit-code 1 -P Art/Blender/Claude/LostBattle/build.py                 solve, check, write FBX/LostBattle.fbx, timeline.json
  ... build.py -- strips <folder> [first last step] [close]                                  pictures from the game's camera (or close by)

The figures and the library's roll come from Art/Blender/OpeningCast (read only). The fight itself is in fight.py.
"""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion, Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from figure import FINGERS, Skeleton, move   # noqa: E402
from fight import *                          # noqa: E402,F403

CAST = HERE.parents[1] / "OpeningCast"
TAKE, FPS = "LostBattle", 30
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []

bpy.ops.wm.open_mainfile(filepath=str(CAST / "OpeningDuel.blend"))
scene = bpy.context.scene
scene.render.fps = FPS
rigs = [bpy.data.objects["Armature"], bpy.data.objects["AssassinRig"]]
with bpy.data.libraries.load(str(CAST / "echo_guard.blend")) as (src, dst):
    dst.actions = [a for a in src.actions if a.split("|")[-1] in ("Roll", "Sword_Idle")]
library = {a.name.split("|")[-1]: a for a in bpy.data.actions}


def sample(action, f):
    """The bones' own turns (and the hips' place) in a library clip."""
    rows = {}
    for c in action.fcurves:
        part = c.data_path.split('"')
        if len(part) != 3:
            continue
        row = rows.setdefault(part[1], [1, 0, 0, 0, 0, 0, 0])
        if part[2] == "].rotation_quaternion":
            row[c.array_index] = c.evaluate(f)
        elif part[2] == "].location" and part[1] == "pelvis":
            row[4 + c.array_index] = c.evaluate(f)
    return {n: (Quaternion(v[:4]).normalized(), Vector(v[4:])) for n, v in rows.items()}


idle = sample(library["Sword_Idle"], 1)
body = Skeleton(rigs[0], {n: q for n, (q, _) in idle.items()})
roll_clip = {}


# ---- The rolls ----------------------------------------------------------------------------------------------------
def roll_travel(u):
    """How much of the way is done at clip frame u: a push, one speed through the air and over the back, and at rest from the moment both feet are down."""
    a, b, c, d = 1.5, 5., 25.5, 27.3
    full = (b - a) / 2 + (c - b) + (d - c) / 2
    if u <= a:
        return 0.
    if u <= b:
        return (u - a) ** 2 / (2 * (b - a)) / full
    if u <= c:
        return ((b - a) / 2 + u - b) / full
    return 1 - (max(0., d - u) ** 2 / (2 * (d - c))) / full


def rolling(i, f):
    """(clip frame, weight, x, y, yaw) of a figure that is in its roll, or None."""
    start, far, aside = ROLLS[i]
    u = f - start
    if u <= -3 or u >= 34:
        return None
    clip = min(29., max(1., u + 1.))
    w = ease((u + 3) / 5) * (1 - ease((u - 26) / 8))
    p = tracks[i].at(start)
    way = math.cos(math.radians(p["yaw"]))
    return clip, w, p["x"] + aside * ease((u + 1) / 9), p["y"] + way * far * roll_travel(clip), p["yaw"]


def rolled(clip):
    if clip not in roll_clip:
        local = dict({n: (Quaternion(), Vector()) for n in body.names}, **sample(library["Roll"], clip))
        for n, (q, _) in idle.items():
            if n.endswith("_r") and n.split("_")[0] in FINGERS:
                local[n] = (q, Vector())
        roll_clip[clip] = local
    return roll_clip[clip]


def court(x, y, yaw):
    """The root's own turn and place for a figure standing somewhere on the court."""
    m = body.rest["root"].inverted() @ move((x, y, 0)) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ body.rest["root"]
    return m.to_quaternion(), m.translation.copy()


# After a roll the feet stand where the roll puts them down.
for i, feet in enumerate(walks):
    start = ROLLS[i][0]
    clip, _, x, y, yaw = rolling(i, start + 27)
    w = body.world(dict(rolled(clip), root=court(x, y, yaw)))
    for s, turn in (("l", 8), ("r", -22)):
        ball = w["ball_" + s].translation
        feet.put(s, start + 1, start + 26, ball.x, ball.y, yaw + turn, .3)
after_rolls()


# ---- Where steel meets --------------------------------------------------------------------------------------------
shortest = {}


def pose(i, f, **how):
    p = tracks[i].at(f)
    feet = {s: walks[i].at(s, f) for s in "lr"}
    r = rolling(i, f)
    if r:
        p["x"], p["y"], p["yaw"] = (p[k] + (v - p[k]) * r[1] for k, v in zip(("x", "y", "yaw"), r[2:]))
        feet = {s: (v[0], v[1], 0. if not v[3] else v[2], v[3]) for s, v in feet.items()}
    out = body.solve(p, feet, **how)
    shortest[i, f] = body.short
    return out


def nearest(m, n, lo=.30, hi=.84):
    """The two places along two blades where they come closest."""
    best = None
    rows = [lo + (hi - lo) * k / 36 for k in range(37)]
    ps, qs = [body.steel(m, l) for l in rows], [body.steel(n, l) for l in rows]
    for k, p in enumerate(ps):
        for j, q in enumerate(qs):
            d = (p - q).length + .10 * (abs(rows[k] - .60) + abs(rows[j] - .55))
            if best is None or d < best[0]:
                best = (d, rows[k], rows[j], (p + q) / 2, (p - q).length)
    return best


contacts, spots = [], {}
for first, held, gone in MEETS:
    _, l, r, at, apart = nearest(pose(0, first), pose(1, first))
    contacts.append(dict(frame=first, held=held, gone=gone, along=(l, r), at=at))
    print("MEET", first, "unled", round(apart, 3), "m apart; along", round(l, 2), round(r, 2), "at", [round(c, 2) for c in at])


def heart(guard):
    return guard["spine_03"] @ Vector((0, .09, -.01))


def led(i, f, guard=None, how=None, end=None):
    """What a blade is led through at a frame: (point, how far along the blade, how surely)."""
    for c in contacts:
        w = ease((f - c["frame"] + 5) / 5) if f <= c["frame"] else 1 - ease((f - c["held"]) / (c["gone"] - c["held"]))
        if w > 0:
            return c["at"], c["along"][i], w
    if i == 1 and BLOW - 4 < f < OUT + 3:
        # Through the chest, and then drawn out of it along its own line.
        return heart(guard), .50 + .50 * ease((f - OUT + 5) / 8), ease((f - BLOW + 4) / 4) * (1 - ease((f - OUT) / 3))
    if i == 0 and PROP[0] < f < PROP[1]:
        # It holds itself up on its sword, the point on the stones.
        if "prop" not in spots:
            tip = body.steel(pose(0, PROP[0], phi=how), .97)
            spots["prop"] = Vector((tip.x, tip.y, .03))
            tip = body.steel(pose(0, PROP[1], phi=end), .97)
            spots["away"] = Vector((tip.x, tip.y, .03))
        at = spots["prop"].lerp(spots["away"], ease((f - FALL) / (PROP[1] - 4 - FALL)))   # it slides off as the guard goes down
        return at, .97, ease((f - PROP[0]) / 8) * (1 - ease((f - PROP[1] + 4) / 4))
    if i == 0 and STRIKE[0] - 3 < f < STRIKE[2]:
        p = tracks[0].at(STRIKE[0])
        w = ease((f - STRIKE[0] + 3) / 3) * (1 - ease((f - STRIKE[1]) / (STRIKE[2] - STRIKE[1])))
        return Vector((p["x"], p["y"] + math.cos(math.radians(p["yaw"])) * STRIKE[3], .01)), .96, w
    return None


def off_the_ground(w, least=.05):
    """In the roll the sword goes round with the hand: it is laid flat where it would go into the stones."""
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


def eased(i, rows):
    """An arm or a leg never turns faster than a person's: where it would, the turn is spread over the frames beside it."""
    limbs = [k + s for k in ("upperarm", "lowerarm", "hand", "thigh", "calf", "foot") for s in ("_l", "_r")]
    fixed = {f for first, held, _ in MEETS for f in range(first, held + 1)} | set(range(BLOW, OUT - 4)) if i else {f for first, held, _ in MEETS for f in range(first, held + 1)}
    turns = [body.local(w) for w in rows]
    for n in limbs:
        free = [f not in fixed or not n.endswith("_r") for f in range(len(rows))]
        if n[:-2] in ("thigh", "calf", "foot"):
            # A leg only in the roll and as it comes out of it: elsewhere its foot must stay where it stands.
            free = [ROLLS[i][0] - 3 <= f <= ROLLS[i][0] + 24 for f in range(len(rows))]
        for f in range(5, len(rows) - 5):
            # From one side of a joint clean to the other: the shorter way round, over eight frames.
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


frames = []
for i in (0, 1):
    guard = frames[0] if i else [None] * (LAST + 1)
    # Three passes: the elbows for the poses as they are written, then for the arms as the blades lead them.
    phi = None
    for lead in (False, True):
        asked = []
        for f in range(LAST + 1):
            pose(i, f, through=led(i, f, guard[f], phi[PROP[0]], phi[PROP[1]]) if lead else None, phi=phi and phi[f])
            asked.append(body.asked)
        phi = [dict(r=r, l=l) for r, l in zip(body.easiest([q["r"] for q in asked]), body.easiest([q["l"] for q in asked]))]
    rows = []
    for f in range(LAST + 1):
        w = pose(i, f, through=led(i, f, guard[f], phi[PROP[0]], phi[PROP[1]]), phi=phi[f])
        r = rolling(i, f)
        if r and r[1] > 0:
            mine, clip = body.local(w), rolled(r[0])
            mixed = {n: (mine[n][0].slerp(clip[n][0], r[1]), mine[n][1].lerp(clip[n][1], r[1])) for n in body.names}
            w = off_the_ground(on_the_back(body.world(dict(mixed, root=mine["root"]))))
        rows.append(w)
    frames.append(eased(i, rows))

# ---- What must hold -----------------------------------------------------------------------------------------------
report = {"fps": FPS, "take": TAKE, "last": LAST, "contacts": []}
trouble = []
for c in contacts:
    miss = max((body.steel(frames[i][c["frame"]], c["along"][i]) - c["at"]).length for i in (0, 1))
    report["contacts"].append(dict(frame=c["frame"], court=[round(v, 3) for v in c["at"]], miss=round(miss, 4)))
    if miss > .02:
        trouble.append(("blades miss", c["frame"], round(miss, 3)))
lands = next(f for f in range(SLAM, LAST) if body.steel(frames[0][f], .96).z < .06)
stone = body.steel(frames[0][lands], .96)
report["contacts"].append(dict(frame=lands, court=[round(v, 3) for v in stone], miss=round(abs(stone.z), 4)))
report["contacts"].sort(key=lambda c: c["frame"])
chest = heart(frames[0][BLOW])
report["blow"] = dict(frame=BLOW, court=[round(v, 3) for v in chest], miss=round((body.steel(frames[1][BLOW], .50) - chest).length, 4))
if report["blow"]["miss"] > .02:
    trouble.append(("the thrust misses", report["blow"]["miss"]))
for i, who in enumerate(("guard", "assassin")):
    for f in range(LAST + 1):
        w = frames[i][f]
        away = rolling(i, f)
        if shortest[i, f] > .012 and not away:
            trouble.append((who, "leg too short", f, round(shortest[i, f], 3)))
        if f and not (away and away[1] > .02):
            for s in "lr":
                if walks[i].at(s, f)[3] and walks[i].at(s, f - 1)[3]:
                    slip = (w["ball_" + s].translation - frames[i][f - 1]["ball_" + s].translation).xy.length
                    if slip > .012:
                        trouble.append((who, "slides", s, f, round(slip, 3)))
        tip = body.steel(w, .97).z
        if tip < -.03:
            trouble.append((who, "blade in the ground", f, round(tip, 2)))
        low = min((w[n].translation.z, n) for n in body.names if not n.startswith(("ball", "root")))
        if low[0] < -.02:
            trouble.append((who, "in the ground", low[1], f, round(low[0], 2)))
    turns = [body.local(w) for w in frames[i]]
    for f in range(1, LAST + 1):
        for n in ("upperarm_r", "lowerarm_r", "hand_r", "upperarm_l", "lowerarm_l", "hand_l", "thigh_l", "calf_l", "thigh_r", "calf_r", "foot_l", "foot_r", "spine_02"):
            q = turns[f - 1][n][0].rotation_difference(turns[f][n][0])
            jump = math.degrees(min(q.angle, 2 * math.pi - q.angle))
            if jump > 48:
                trouble.append((who, "jerks", n, f, round(jump)))
seen = {}
for t in trouble:
    seen.setdefault(tuple(x for x in t if isinstance(x, str)), []).append([x for x in t if not isinstance(x, str)])
for k, v in seen.items():
    print("TROUBLE", k, len(v), v[:16])
print("BLOW", report["blow"])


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
    bpy.ops.export_scene.fbx(filepath=str(HERE / "FBX" / (TAKE + ".fbx")), use_selection=True, object_types={"ARMATURE"},
                             apply_scale_options="FBX_SCALE_ALL", add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True,
                             bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0., primary_bone_axis="Y", secondary_bone_axis="X")
    report["beats"] = BEATS
    (HERE / "timeline.json").write_text(json.dumps(report, indent=2))
    print("[Echo] wrote", TAKE)
else:
    from strips import strips   # noqa: E402
    for rig, ac in zip(rigs, actions):
        rig.animation_data_create()
        rig.animation_data.action = ac
    strips(scene, frames, args[1:])
