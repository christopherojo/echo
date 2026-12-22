"""Poses and clips for Claude's people (Soldiers, Residents) on the game's humanoid skeleton.

A pose is a few numbers (BASE): where the hips, hands and feet are and how the spine leans; solve() turns them into bones.
keyed() runs between poses, clip() bakes the result. Call attach(rig) once the skeleton has its last bone.
"""
from toonkit import *

FIST = V((.650, -.040, 1.268))   # at rest, what the right hand holds runs through here along +Y
REST, PARENT, ORDER, _rig = {}, {}, [], []

def attach(rig):
    know(rig)
    _rig.append(rig)
    REST.update({b.name: b.matrix_local.copy() for b in rig.data.bones})
    PARENT.update({b.name: b.parent.name if b.parent else None for b in rig.data.bones})
    ORDER.extend(b.name for b in rig.data.bones)

move = lambda v: Matrix.Translation(V(v))
turn = lambda c, deg, axis: move(c) @ Matrix.Rotation(radians(deg), 4, axis) @ move(-V(c))
LEGS = ("pelvis", "thigh_l", "calf_l", "foot_l", "ball_l", "thigh_r", "calf_r", "foot_r", "ball_r")
BASE = dict(x=0., y=0., z=0., yaw=0., tilt=0.,                                # hips
            lean=0., twist=0., side=0., look=0., nod=0., shrug=0.,             # spine: lean forward, twist brings the left shoulder on
            grip=(.300, .130, 1.020), aim=(.02, .04, 1.), palm=(-.35, .93, 0.),  # right hand: where, along the shaft, knuckles
            fist=1., hold=0., along=.36, under=(.55, 0., -.83),                         # how shut the right hand is; left hand on the shaft, how far on, knuckles
            free=(-.250, .075, .930), knuckles=(.62, .42, -.66), thumb=(.45, .55, .70), point=0., curl=60.,
            left=(0., 0., 0., 8., 0.), right=(0., 0., 0., -8., 0.),            # each foot: x, y, z, yaw out, heel up
            cape=6., flow=0., wave=0., guard=(-.80, .56, .12))

def two_bone(d, a_, b_, start_, goal, pole):
    """Swings a limb's two bones so its end lands on goal, bending toward pole. Returns where the end really got to."""
    h, k, s = HEAD[a_], HEAD[b_], HEAD[{"upperarm": "hand", "thigh": "foot"}[a_[:-2]] + a_[-2:]]
    la, lb = (k - h).length, (s - k).length
    reach = goal - start_
    gap = max(abs(la - lb) * 1.02, min(reach.length, (la + lb) * .998))
    e = reach.normalized()
    pole = (V(pole) - e * V(pole).dot(e)).normalized()
    along = (la * la - lb * lb + gap * gap) / (2 * gap)
    mid = start_ + e * along + pole * math.sqrt(max(0, la * la - along * along))
    end = start_ + e * gap
    swing = lambda f, t, at0, at1: move(at1) @ f.normalized().rotation_difference(t.normalized()).to_matrix().to_4x4() @ move(-at0)
    d[a_], d[b_] = swing(k - h, mid - start_, h, start_), swing(s - k, end - mid, k, mid)
    return end

def hand_turn(s, shaft, knuckles):
    """The hand's turn when its fist is round a line: shaft along it, knuckles away from the wrist."""
    y = V(shaft).normalized()
    f = V(knuckles)
    f = (f - y * f.dot(y)).normalized()
    x = f * s
    return Matrix((x, y, x.cross(y))).transposed()

def solve(p, legs=None):
    d = {"root": Matrix()}
    hips = legs["pelvis"] if legs else Matrix()
    d["pelvis"] = move((p["x"], p["y"], p["z"])) @ hips @ turn(HEAD["pelvis"], p["yaw"], "Z") @ turn(HEAD["pelvis"], -p["tilt"], "X")
    spine = Matrix() if not legs else move(d["pelvis"] @ HEAD["spine_01"] - HEAD["spine_01"])
    up = spine if legs else d["pelvis"]
    for b in ("spine_01", "spine_02", "spine_03"):
        up = up @ turn(HEAD[b], -p["twist"] / 3, "Z") @ turn(HEAD[b], -p["lean"] / 3, "X") @ turn(HEAD[b], p["side"] / 3, "Y")
        d[b] = up
    for b, share in (("neck_01", .4), ("Head", .5)):
        up = up @ turn(HEAD[b], (p["lean"] * .85 + p["nod"]) * share, "X") @ turn(HEAD[b], (p["twist"] + p["look"]) * share, "Z")
        d[b] = up
    # Hands: the right leads the spear; the left takes the shaft or hangs free.
    aim = V(p["aim"]).normalized()
    grip = V(p["grip"])
    hold = p["hold"]
    turns = {"_r": hand_turn(1, aim, p["palm"])}
    held, loose = hand_turn(-1, aim, p["under"]).to_quaternion(), hand_turn(-1, p["thumb"], p["knuckles"]).to_quaternion()
    turns["_l"] = loose.slerp(held, hold).to_matrix()
    points = {"_r": grip, "_l": V(p["free"]).lerp(grip + aim * p["along"], hold)}
    for s, side in ((1, "_r"), (-1, "_l")):
        d["clavicle" + side] = d["spine_03"] @ turn(HEAD["clavicle" + side], -s * p["shrug"], "Y")
        t, fist = turns[side], V((s * FIST.x, FIST.y, FIST.z))
        wrist = points[side] + t @ (HEAD["hand" + side] - fist)
        shoulder = d["clavicle" + side] @ HEAD["upperarm" + side]
        end = two_bone(d, "upperarm" + side, "lowerarm" + side, shoulder, wrist, (.5, -.9, -.5) if s > 0 else (-.75, -.15, -1.))
        d["hand" + side] = move(end) @ t.to_4x4() @ move(-HEAD["hand" + side])
        for finger in ("index", "middle", "ring", "pinky"):
            up = d["hand" + side]
            for k, bend in ((1, 0.), (2, .95), (3, 1.05)):
                b = f"{finger}_0{k}{side}"
                shut = p["curl"] + (78 - p["curl"]) * (p["fist"] if s > 0 else hold)
                if s < 0 and finger != "index":
                    shut += (85 - shut) * p["point"]
                elif s < 0:
                    shut *= 1 - p["point"]
                up = up @ turn(HEAD[b], s * shut * bend, "Y")
                d[b] = up
        up = d["hand" + side]
        for k, bend in ((1, 10.), (2, 28.), (3, 34.)):
            b = f"thumb_0{k}{side}"
            up = up @ turn(HEAD[b], s * bend, "Y")
            d[b] = up
    if "shield" in HEAD:
        # It rides outside the left forearm, always turned to the enemy.
        n, hung = V(p["guard"]).normalized(), HEAD["shield"]
        high = (V((0, .25, 1)) - n * V((0, .25, 1)).dot(n)).normalized()
        d["shield"] = move(d["lowerarm_l"] @ hung + n * .02) @ Matrix((n.cross(high), n, high)).transposed().to_4x4() @ move(-hung)
    if "cape_01" in HEAD:
        up = d["spine_03"] @ turn(HEAD["cape_01"], p["lean"] * .7, "X")
        for i in range(3):
            b = f"cape_0{i + 1}"
            up = up @ turn(HEAD[b], -p["cape"] * (1., .55, .35)[i] - p["flow"] * (.35, .8, 1.3)[i] * sin(p["wave"] * 2 * pi - i * 1.25), "X") @ turn(HEAD[b], p["flow"] * .45 * sin(p["wave"] * 2 * pi - i * 1.1 + 1), "Z")
            d[b] = up
    if legs:
        for b in LEGS[1:]:
            d[b] = move((p["x"], p["y"], p["z"])) @ legs[b]
        return d
    for s, side, f in ((1, "_r", p["right"]), (-1, "_l", p["left"])):
        x, y, z, yaw, heel = f
        t = Matrix.Rotation(radians(yaw), 4, "Z") @ Matrix.Rotation(radians(-heel), 4, "X")
        ball = HEAD["ball" + side] + V((x, y, z))
        ankle = ball + t.to_3x3() @ (HEAD["foot" + side] - HEAD["ball" + side])
        end = two_bone(d, "thigh" + side, "calf" + side, d["pelvis"] @ HEAD["thigh" + side], ankle, (-sin(radians(yaw)) * 1.0, 1, 0))
        d["foot" + side] = move(end) @ t @ move(-HEAD["foot" + side])
        d["ball" + side] = d["foot" + side] @ turn(HEAD["ball" + side], heel, "X")
    return d

EASE = {"inout": lambda t: t * t * (3 - 2 * t), "in": lambda t: t ** 2.4, "out": lambda t: 1 - (1 - t) ** 3, "line": lambda t: t,
        "spring": lambda t: 1 - math.exp(-5.5 * t) * cos(t * 9.5)}
blend = lambda a, b, t: tuple(x + (y - x) * t for x, y in zip(a, b)) if isinstance(a, tuple) else a + (b - a) * t
def keyed(*keys):
    """keys: (frame, how it arrives, changes); values carry over. Gives the pose at any frame."""
    poses, now = [], dict(BASE)
    for f, how, changes in keys:
        assert set(changes) <= set(BASE), changes
        now = {**now, **changes}
        poses.append((f, how, now))
    def at(f):
        for (f0, _, a), (f1, how, b) in zip(poses, poses[1:]):
            if f <= f1:
                return {k: blend(a[k], b[k], EASE[how]((f - f0) / (f1 - f0))) for k in a}
    return at

def clip(name, frames, pose):
    """Bakes every frame; pose(frame) gives armature-space turns for every bone it moves."""
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    _rig[0].animation_data_create()
    _rig[0].animation_data.action = act
    last = {}
    for f in range(frames + 1):
        d = pose(f)
        for name_ in ORDER:
            up = PARENT[name_]
            if name_ not in d:
                d[name_] = d[up] if up else Matrix()
        for name_ in ORDER:
            b, up, r = _rig[0].pose.bones[name_], PARENT[name_], REST[name_]
            local = r.inverted() @ ((d[up].inverted() if up else Matrix()) @ d[name_]) @ r
            q = local.to_quaternion()
            if name_ in last and last[name_].dot(q) < 0:
                q.negate()
            last[name_] = q
            b.rotation_mode = "QUATERNION"
            b.location, b.rotation_quaternion = local.to_translation(), q
            b.keyframe_insert("location", frame=f + 1)
            b.keyframe_insert("rotation_quaternion", frame=f + 1)
    for c in act.fcurves:
        for k in c.keyframe_points:
            k.interpolation = "LINEAR"
    return act
