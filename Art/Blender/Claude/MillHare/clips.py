"""The Mill Hare's clips. Run by build.py (shares its names).

Each clip is a set of tracks (body height, lean, paw positions, ears...) keyed on frames at 30 fps with an easing into
every key. The legs are solved from the paw positions, so planted paws stay planted while the body moves over them.
Ears are springs that trail the head. The result is baked at 60 samples a second.
"""
from mathutils import Quaternion

REST = {name: V(p) for name, (p, _) in BONES.items()}
STEP = .5   # half frames: 60 samples a second, so a two-frame kick still has a curve

EASE = {
    "lin": lambda t: t,
    "io": lambda t: t * t * t * (t * (6 * t - 15) + 10),
    "in": lambda t: t ** 3,
    "in2": lambda t: t * t,
    "out": lambda t: 1 - (1 - t) ** 3,
    "out2": lambda t: 1 - (1 - t) ** 2,
    "snap": lambda t: 1 - (1 - t) ** 5,
    "back": lambda t: 1 + 2.4 * (t - 1) ** 3 + 1.4 * (t - 1) ** 2,
}
# h: height, f: forward, tilt: nose down, roll/yaw: radians; head: nose down; ear: laid back (0 is the sheet's sweep),
# spread: ears apart; fore/hind paws: (forward, up, out, pitch: toes down), added to where they stand at rest.
NEUTRAL = dict(h=0, f=0, tilt=0, roll=0, yaw=0, side=0, head=0, headyaw=0, headroll=0, ear=0, spread=0,
               foreL=(0, 0, 0, 0), foreR=(0, 0, 0, 0), hindL=(0, 0, 0, 0), hindR=(0, 0, 0, 0), shake=0)

def expand(tracks):
    out = {}
    for name, keys in tracks.items():
        for n in ({"fore": ("foreL", "foreR"), "hind": ("hindL", "hindR")}.get(name, (name,))):
            out.setdefault(n, keys)
    return out

def value(keys, t, default):
    if not keys:
        return default
    if t <= keys[0][0]:
        return keys[0][1]
    for a, b in zip(keys, keys[1:]):
        if t <= b[0]:
            k = EASE[b[2] if len(b) > 2 else "io"]((t - a[0]) / (b[0] - a[0]))
            if isinstance(b[1], tuple):
                return tuple(p + (q - p) * k for p, q in zip(a[1], b[1]))
            return a[1] + (b[1] - a[1]) * k
    return keys[-1][1]

def state(tracks, t):
    s = {k: value(tracks.get(k), t, d) for k, d in NEUTRAL.items()}
    if s["shake"]:   # a strained tremble, felt more than seen
        s["h"] += s["shake"] * sin(t * 4.3) * .012
        s["tilt"] += s["shake"] * sin(t * 5.1 + 1) * .008
        s["head"] += s["shake"] * sin(t * 4.7 + 2) * .02
    return s

X, Y, Z = V((1, 0, 0)), V((0, 1, 0)), V((0, 0, 1))
def rot(axis, a):
    return Quaternion(axis, a)

def solve(s, ear):
    """The pose as {bone: rotation relative to its parent}, all in armature axes, plus the body's offset."""
    body = rot(Z, s["yaw"]) @ rot(Y, s["roll"]) @ rot(X, s["tilt"])
    at = REST["Body"] + V((s["side"], -s["f"], s["h"]))
    pose = {"Body": body, "Head": rot(Z, s["headyaw"]) @ rot(Y, s["headroll"]) @ rot(X, s["head"])}
    for sign, tag in ((-1, "L"), (1, "R")):
        pose["Ear" + tag] = rot(Y, sign * s["spread"]) @ rot(X, -ear[tag])
        for kind in ("fore", "hind"):
            K = kind.capitalize()
            fwd, up, out, pitch = s[kind + tag]
            hip0, knee0, foot0 = REST[K + tag], REST[K + "Shin" + tag], REST[K + "Paw" + tag]
            target = foot0 + V((sign * out, -fwd, up))
            v = body.inverted() @ (target - (at + body @ (hip0 - REST["Body"])))   # hip to paw, in the body's frame
            lateral = (foot0 - hip0).x
            swing = max(-.7, min(.7, math.atan2(v.x - lateral, v.yz.length)))   # out to the side
            flat = V((lateral, v.y, v.z)) * (math.hypot(v.x - lateral, v.yz.length) / v.yz.length)
            l1, l2 = (knee0 - hip0).yz.length, (foot0 - knee0).yz.length
            d = max(abs(l1 - l2) + .02, min(l1 + l2 - .004, flat.yz.length))
            aim = math.atan2(flat.z, flat.y)
            bend = math.acos(max(-1, min(1, (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d))))
            # Both joints point backward (+Y): the elbow behind the arm, the hock behind the thigh. Turning from the aim
            # toward +Y is a positive turn while the paw is below the hip.
            a1 = aim + bend
            knee = V((0, math.cos(a1) * l1, math.sin(a1) * l1))
            end = V((0, math.cos(aim) * d, math.sin(aim) * d))
            a2 = math.atan2((end - knee).z, (end - knee).y)
            r1 = math.atan2((knee0 - hip0).z, (knee0 - hip0).y)
            r2 = math.atan2((foot0 - knee0).z, (foot0 - knee0).y)
            upper = rot(V((0, math.cos(aim), math.sin(aim))).cross(X), swing) @ rot(X, a1 - r1)
            shin = rot(X, (a2 - r2) - (a1 - r1))
            pose[K + tag] = upper
            pose[K + "Shin" + tag] = shin
            pose[K + "Paw" + tag] = (body @ upper @ shin).inverted() @ rot(X, pitch)
    return pose, at - REST["Body"]

def ears(tracks, frames, loop, start):
    """Spring the ears after their target: they lag when the head whips and keep swinging when it stops."""
    n = int(frames / STEP)
    dt = STEP / 30
    ang = {"L": start, "R": start}; vel = {"L": 0., "R": 0.}
    result = []
    sub = 4
    for lap in range(3 if loop else 1):
        result = []
        last = None
        for i in range(n + 1):
            s = state(tracks, i * STEP)
            carry = s["tilt"] + s["head"]
            lift = s["h"]
            if last is None:
                last = (carry, lift, 0., 0.)
            w = (carry - last[0]) / dt; vz = (lift - last[1]) / dt
            acc = (w - last[2]) / dt; az = (vz - last[3]) / dt
            for tag, stiff in (("L", 235.), ("R", 205.)):
                for _ in range(sub):
                    a = stiff * (s["ear"] - ang[tag]) - 15. * vel[tag] + max(-90, min(90, acc * .16)) + max(-70, min(70, az * .5))
                    vel[tag] += a * dt / sub
                    ang[tag] += vel[tag] * dt / sub
                ang[tag] = max(-.75, min(1.15, ang[tag]))
            last = (carry, lift, w, vz)
            result.append(dict(ang))
    if loop:   # close the last sixth of the loop onto its first frame
        k = max(1, n // 6)
        for i in range(n - k, n + 1):
            t = EASE["io"]((i - (n - k)) / k)
            for tag in "LR":
                result[i][tag] += (result[0][tag] - result[i][tag]) * t
    return result

# ---- the clips -----------------------------------------------------------------------------------------------------
COIL = dict(h=-.40, f=-.16, tilt=-.06, head=.12, ear=.72)
IDLE = 0
def K(*keys):
    return list(keys)

CLIPS = {}
CLIPS["Idle"] = (48, dict(
    h=K((0, 0), (24, -.045), (48, 0)), tilt=K((0, 0), (22, .022), (48, 0)), roll=K((0, -.012), (24, .018), (48, -.012)),
    head=K((0, 0), (8, -.05), (26, .05), (48, 0)), headyaw=K((0, 0), (10, .10), (22, .10, "lin"), (30, -.09), (42, -.09, "lin"), (48, 0)),
    ear=K((0, 0), (9, 0, "lin"), (11, .16, "out"), (15, 0), (30, .05), (48, 0))))

# Tell, 1.0 s: it pricks up, then sinks back onto its haunches like a drawn bow and holds there, straining.
CLIPS["Tell"] = (30, dict(
    h=K((0, 0), (4, .09, "out"), (17, -.40), (27, -.44, "lin"), (30, -.47, "in2")),
    f=K((0, 0), (4, .04, "out"), (17, -.26), (30, -.34, "out2")),
    tilt=K((0, 0), (4, -.10, "out"), (17, .06), (30, .10)),
    head=K((0, 0), (4, -.16, "out"), (16, .02), (30, -.06)),
    ear=K((0, 0), (4, -.22, "out"), (15, .62), (30, .74)), spread=K((0, 0), (4, .10, "out"), (15, -.05), (30, -.05)),
    fore=K((0, (0, 0, 0, 0)), (30, (0, 0, 0, 0))), hind=K((0, (0, 0, 0, 0)), (30, (0, 0, 0, 0))),
    shake=K((0, 0), (18, 0, "lin"), (24, 1), (30, 1.6))))

# Leap, 0.8 s (the wrapper carries it along the arc): legs drive straight, it stretches out, tucks, then reaches down.
CLIPS["Leap"] = (24, dict(
    h=K((0, -.47), (3, .10, "snap"), (12, .06), (20, -.02), (24, -.10, "in2")),
    f=K((0, -.34), (3, .16, "snap"), (12, .05), (24, 0)),
    tilt=K((0, .10), (4, -.34, "snap"), (13, -.02), (20, .26), (24, .16)),
    head=K((0, -.06), (4, .06, "out"), (13, .02), (20, -.22), (24, -.14)),
    ear=K((0, .74), (4, .86, "out"), (13, .66), (20, .30), (24, .12)),
    fore=K((0, (0, 0, 0, 0)), (5, (.62, .78, 0, .5), "snap"), (12, (.10, .56, 0, 1.1)), (19, (.42, .22, .02, -.25)), (24, (.12, 0, .04, 0), "in2")),
    hind=K((0, (0, 0, 0, 0)), (3, (-.70, .04, 0, 1.0), "snap"), (7, (-1.30, .70, 0, 1.9), "out"), (15, (.10, .62, 0, .7)), (24, (.30, .30, .02, .15), "in2")),
    ))

# Recover, 1.47 s: forepaws, then the whole weight; it squashes flat, rebounds, and sags heaving before it gets up.
CLIPS["Recover"] = (44, dict(
    h=K((0, -.10), (3, -.60, "out"), (8, -.36), (13, -.47), (19, -.41), (25, -.48), (31, -.42), (42, .03), (44, 0)),
    f=K((0, 0), (3, .10, "out"), (10, .02), (32, 0), (44, 0)),
    tilt=K((0, .16), (3, .10, "out"), (8, -.02), (13, .05), (31, .04), (38, -.06), (44, 0)),
    head=K((0, -.14), (3, .36, "out"), (8, .10), (14, .34), (19, .24), (25, .36), (31, .28), (37, -.10), (44, 0)),
    headroll=K((0, 0), (31, 0, "lin"), (34, .20), (37, -.20), (40, .12), (44, 0)),
    ear=K((0, .12), (3, -.30, "out"), (10, .30), (31, .34), (38, -.05), (44, 0)), spread=K((0, 0), (4, .22, "out"), (12, .12), (32, .10), (44, 0)),
    fore=K((0, (.12, 0, .04, 0)), (3, (.18, 0, .16, 0), "out"), (32, (.18, 0, .16, 0), "lin"), (36, (.09, .07, .08, .2)), (39, (0, 0, 0, 0))),
    hindL=K((0, (.30, .30, .02, .15)), (2, (.30, 0, .10, 0), "in2"), (35, (.30, 0, .10, 0), "lin"), (39, (.15, .08, .05, .2)), (42, (0, 0, 0, 0))),
    hindR=K((0, (.30, .30, .02, .15)), (2, (.30, 0, .10, 0), "in2"), (37, (.30, 0, .10, 0), "lin"), (41, (.15, .08, .05, .2)), (44, (0, 0, 0, 0)))))

# BackKick, 3.0 s. Glance back; lean onto the forelegs; hind legs leave the ground and coil under the belly; hold;
# both feet drive straight back (contact on frame 30); the forelegs give way and it slaps down on its tummy; it lies
# there winded for about a second, then gathers its legs and stands.
CLIPS["BackKick"] = (96, dict(
    h=K((0, 0), (4, .05, "out"), (13, -.16), (20, .02), (28, -.02), (30, .10, "snap"), (34, .14, "out"), (41, -.66, "in2"),
        (44, -.55, "out2"), (48, -.665, "in2"), (58, -.64), (68, -.665), (76, -.635), (82, -.36), (92, .025), (96, 0)),
    f=K((0, 0), (4, -.05, "out"), (13, .26), (20, .34), (28, .42), (30, .20, "snap"), (34, .24), (41, .36, "in2"), (44, .40, "out"), (76, .36), (92, 0), (96, 0)),
    tilt=K((0, 0), (4, -.05, "out"), (13, .16), (20, .44), (28, .54), (30, .36, "snap"), (34, .30), (41, -.02, "in2"), (44, .06, "out"), (48, 0), (76, 0), (82, -.14), (92, .02), (96, 0)),
    head=K((0, 0), (4, -.12, "out"), (13, .12), (20, -.22), (28, -.20), (30, .16, "snap"), (34, .0), (41, -.36, "in2"), (44, .24, "out"), (48, .10), (58, .02), (68, .12), (76, .04), (84, -.14), (96, 0)),
    headyaw=K((0, 0), (5, .55, "out"), (10, .55, "lin"), (16, 0), (50, 0, "lin"), (58, .10), (68, -.10), (76, 0)),
    headroll=K((0, 0), (5, .16, "out"), (10, .16, "lin"), (16, 0), (48, 0, "lin"), (56, .12), (66, -.10), (74, 0), (80, .16), (83, -.16), (86, .08), (90, 0)),
    ear=K((0, 0), (4, -.26, "out"), (14, .30), (22, .55), (28, .66), (30, .05, "snap"), (38, .10), (42, -.55, "out"), (50, .10), (62, .22), (76, .16), (84, -.10), (96, 0)),
    spread=K((0, 0), (14, 0, "lin"), (28, -.06), (31, .12, "out"), (42, .40, "out"), (60, .26), (76, .2), (90, 0)),
    foreL=K((0, (0, 0, 0, 0)), (6, (0, 0, 0, 0), "lin"), (9, (.08, .09, .04, .2), "out"), (12, (.14, 0, .10, 0), "in2"), (33, (.14, 0, .10, 0), "lin"), (41, (.48, 0, .30, 0), "in2"), (74, (.48, 0, .30, 0), "lin"), (78, (.24, .10, .16, .3)), (81, (.02, 0, .04, 0), "in2"), (96, (0, 0, 0, 0))),
    foreR=K((0, (0, 0, 0, 0)), (8, (0, 0, 0, 0), "lin"), (11, (.08, .09, .04, .2), "out"), (14, (.14, 0, .10, 0), "in2"), (34, (.14, 0, .10, 0), "lin"), (41, (.44, 0, .34, 0), "in2"), (76, (.44, 0, .34, 0), "lin"), (80, (.24, .10, .16, .3)), (83, (.02, 0, .04, 0), "in2"), (96, (0, 0, 0, 0))),
    hindL=K((0, (0, 0, 0, 0)), (12, (0, 0, 0, 0), "lin"), (16, (.02, .10, 0, .65), "in2"), (21, (.50, .78, 0, .9), "out"), (28, (.68, .92, 0, 1.15)), (30, (-1.62, 1.44, 0, 1.85), "in2"), (34, (-1.56, 1.38, .04, 1.8), "lin"),
             (42, (-.84, .02, .20, 2.6), "in2"), (77, (-.84, .02, .20, 2.6), "lin"), (84, (-.10, .16, .10, .7)), (88, (0, 0, .02, 0), "in2"), (96, (0, 0, 0, 0))),
    hindR=K((0, (0, 0, 0, 0)), (13, (0, 0, 0, 0), "lin"), (17, (.02, .10, 0, .65), "in2"), (22, (.50, .78, 0, .9), "out"), (28, (.68, .92, 0, 1.15)), (30, (-1.62, 1.44, 0, 1.85), "in2"), (34, (-1.56, 1.38, .04, 1.8), "lin"),
             (42, (-.78, .02, .28, 2.6), "in2"), (79, (-.78, .02, .28, 2.6), "lin"), (86, (-.10, .16, .10, .7)), (90, (0, 0, .02, 0), "in2"), (96, (0, 0, 0, 0))),
    shake=K((0, 0), (20, 0, "lin"), (24, 1.2), (28, 2.2), (30, 0)))
)

# Defeat, 1.67 s: thrown up and back, legs fold one after another, it rolls onto its side and the ears fall last.
CLIPS["Defeat"] = (50, dict(
    h=K((0, 0), (5, .20, "out"), (10, .14), (19, -.52, "in2"), (22, -.44, "out2"), (26, -.62, "in2"), (50, -.655)),
    f=K((0, 0), (5, -.16, "out"), (19, .10, "in2"), (50, .16)),
    tilt=K((0, 0), (5, -.32, "out"), (10, -.24), (19, .14, "in2"), (26, .02), (50, .02)),
    roll=K((0, 0), (8, -.06), (19, .16, "in2"), (28, .30), (50, .32)),
    head=K((0, 0), (5, -.42, "out"), (12, -.18), (20, .30, "in2"), (24, .06, "out"), (31, .26, "in2"), (50, .30)),
    headyaw=K((0, 0), (5, -.25, "out"), (20, .2), (34, .34), (50, .36)),
    headroll=K((0, 0), (12, 0), (30, .30), (50, .34)),
    ear=K((0, 0), (5, -.40, "out"), (18, .2), (24, -.30, "out"), (40, .55), (50, .62)), spread=K((0, 0), (6, .3, "out"), (30, .34), (50, .42)),
    foreL=K((0, (0, 0, 0, 0)), (4, (.10, .24, 0, .4), "out"), (12, (.16, .10, .06, .2)), (19, (.34, 0, .26, 0), "in2"), (50, (.38, 0, .30, 0))),
    foreR=K((0, (0, 0, 0, 0)), (5, (.02, .16, 0, .4), "out"), (15, (.10, 0, .10, 0), "in2"), (24, (.46, 0, .18, 0)), (50, (.46, 0, .18, 0))),
    hindL=K((0, (0, 0, 0, 0)), (14, (0, 0, 0, 0), "lin"), (24, (.24, 0, .24, 0)), (50, (.26, 0, .26, 0))),
    hindR=K((0, (0, 0, 0, 0)), (12, (0, 0, 0, 0), "lin"), (26, (-.42, .02, .20, .5)), (50, (-.46, .02, .20, .5)))))

# Emerge, 1.8 s: ears, eyes, a held look, then it hauls itself out of a burrow. Not used by the game yet.
CLIPS["Emerge"] = (54, dict(
    h=K((0, -3.1), (10, -2.10, "out"), (16, -2.02), (24, -1.30, "back"), (31, -1.30, "lin"), (35, -1.44), (42, .16, "snap"), (47, -.22), (54, 0)),
    f=K((0, -.3), (31, -.3), (42, .06, "out"), (54, 0)),
    tilt=K((0, -.55), (24, -.42), (35, -.50), (42, -.12, "out"), (47, .08), (54, 0)),
    head=K((0, .3), (24, .30), (31, .36), (42, .02), (47, .16), (54, 0)), headyaw=K((0, 0), (24, 0, "lin"), (28, .22), (32, -.12), (36, 0)),
    ear=K((0, .1), (10, -.1, "out"), (13, .25), (16, -.1), (36, .4), (42, .1), (54, 0)),
    fore=K((0, (.0, -2.9, 0, .6)), (24, (.12, -1.1, 0, .6)), (33, (.12, -1.1, 0, .6), "lin"), (38, (.26, .22, .06, -.2), "out"), (41, (.16, 0, .06, 0), "in2"), (54, (0, 0, 0, 0))),
    hind=K((0, (.0, -2.9, 0, .6)), (35, (.0, -1.5, 0, .6)), (42, (.2, .3, 0, .5), "out"), (46, (.05, 0, .02, 0), "in2"), (54, (0, 0, 0, 0)))))

# ---- bake ----------------------------------------------------------------------------------------------------------
rig.animation_data_create()
AXES = rig.data.bones["Body"].matrix_local.to_quaternion()   # every bone shares these axes
TAKES = {}
problems = []
for name, (frames, tracks) in CLIPS.items():
    tracks = expand(tracks)
    start = value(tracks.get("ear"), 0, 0)
    spring = ears(tracks, frames, name == "Idle", start)
    act = bpy.data.actions.new(name); act.use_fake_user = True
    curves, before = {}, {}
    for i in range(int(frames / STEP) + 1):
        t = i * STEP
        pose, move = solve(state(tracks, t), spring[i])
        for bone in BONES:
            q = AXES.inverted() @ pose.get(bone, Quaternion()) @ AXES
            if bone in before:
                q.make_compatible(before[bone])
            before[bone] = q
            path = f'pose.bones["{bone}"].rotation_quaternion'
            for c in range(4):
                curves.setdefault((path, c, bone), []).append((t + 1, q[c]))
        m = AXES.inverted() @ move
        for c in range(3):
            curves.setdefault(('pose.bones["Body"].location', c, "Body"), []).append((t + 1, m[c]))
    for (path, c, bone), keys in curves.items():
        fc = act.fcurves.new(path, index=c, action_group=bone)
        fc.keyframe_points.add(len(keys))
        fc.keyframe_points.foreach_set("co", [x for k in keys for x in k])
        for kp in fc.keyframe_points:
            kp.interpolation = "LINEAR"
        fc.update()
    TAKES[name] = frames
for b in rig.pose.bones:
    b.rotation_mode = "QUATERNION"
rig.animation_data.action = bpy.data.actions["Idle"]
CLIPS = {k: [(v, None)] for k, v in TAKES.items()}
