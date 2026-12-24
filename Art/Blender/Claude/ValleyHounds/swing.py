"""What follows a moment after the body: ears, mane, ruff, breeches, tail and the torn collar. Run by clips.py; not a script of its own.

The body's pose of a whole clip is known first. Then every lock's joints are drawn to where they would hang or stream, on
damped springs, at 90 steps a second; they keep their length, stay outside neck and trunk and above the ground.
"""
# What a lock must not enter: from, to, the bone it goes with, how thick at most.
BODY_OF = [(NECK, MID, "neck_1", .17), (MID, SKULL, "neck_2", .16), (V((0, .45, 1.26)), V((0, -.10, 1.23)), "chest", .26), (V((0, -.10, 1.23)), V((0, -.62, 1.22)), "rump", .24)]
STEPS_, CARRIED = 3, .62      # steps in each frame; how much of its root's way a lock goes along at once
WIND = V((0, -1.25, .42))
def nearest(p, a, b):
    d = b - a
    return a + d * clamp((p - a).dot(d) / d.length_squared)

def on_ground(m, joint, tip, points, floor=0.):
    """A lock or the tail doesn't sink into the ground: it is bent up as far as it takes."""
    if not points:
        return m
    depth = lambda k: min((k @ q).z for q in points)
    if depth(m) >= floor + .004:
        return m
    at = m @ joint
    axis = (m @ tip - at).normalized().cross(Z)
    if axis.length < .05:
        axis = m.to_3x3() @ X
    lift = lambda a: move(at) @ Matrix.Rotation(radians(a), 4, axis.normalized()) @ move(-at) @ m
    a, b = 0., 120.
    best = max((depth(lift(6. * k)), -k) for k in range(21))
    if best[0] < floor + .004:
        return lift(-6. * best[1])
    b = next(6. * k for k in range(21) if depth(lift(6. * k)) >= floor + .004)
    a = b - 6.
    for _ in range(8):
        c = (a + b) / 2
        a, b = (c, b) if depth(lift(c)) < floor + .004 else (a, c)
    return lift(b)

def swing(D, P, loop, raised=None):
    """Adds the swinging bones to a clip's poses. D: a pose for each frame; P: what it was made from; raised: how high the game carries the dog."""
    last, high = len(D) - 1, raised or (lambda f: 0.)
    for name, (bones, joints, hang, blown, stiff, loose) in SWING.items():
        up, m = PARENT[bones[0]], len(bones)
        rest_ = [joints[i + 1] - joints[i] for i in range(m)]
        thick = [[(a, b, bone, min(9 if name == "ruff" and bone == "chest" else cap, .94 * (q - nearest(q, a, b)).length)) for a, b, bone, cap in BODY_OF if not (name == "tail" or name.startswith("breech"))] for q in joints]
        side_ = -1 if name.endswith("_l") else 1
        want = []
        for f in range(last + 1):
            d, p, rise = D[f][up], P[f], V((0, 0, high(f)))
            fwd = d.to_3x3() @ Y
            fwd.z = 0
            fwd = fwd.normalized() if fwd.length > .3 else Matrix.Rotation(radians(-p["yaw"]), 3, "Z") @ Y
            level = Matrix((fwd.cross(Z), fwd, Z)).transposed().to_quaternion()
            held, a, wind = d.to_quaternion().slerp(level, hang), radians(p["clock"]), p["wind"]
            if name.startswith("ear"):
                held = held @ Matrix.Rotation(radians(-.08 * p["ears"] - .7 * p["ear_" + name[-1]]), 3, "X").to_quaternion()
            quats, ways = [], []
            for i in range(m):
                q = D[f][bones[i]].to_quaternion() if name == "tail" else held
                v = q @ rest_[i].normalized()
                if name != "tail":
                    v = v + WIND * wind * blown + V((0, 0, -.55)) * hang * max(0, 1 - 2.2 * wind)
                wave = radians(p["wave"]) * (.4 + .6 * min(1, wind)) * (.35, .7, 1., 1.1, 1.2)[i] * min(1, blown + .1)
                v = v.normalized() + fwd.cross(Z) * wave * cos(a - i * 1.2 + side_) + Z * wave * sin(a - i * 1.3 + side_ * .7)
                quats.append(q)
                ways.append(v.normalized())
            want.append((d @ joints[0] + rise, quats, ways, [[(D[f][bone] @ a_ + rise, D[f][bone] @ b_ + rise, r) for a_, b_, bone, r in row] for row in thick]))
        # The springs. A loop goes round until it repeats itself; anything else starts at rest.
        rounds = [k % last for k in range(last * (3 if last > 24 else 6))] if loop else [0] * 45 + list(range(last + 1))
        x, seen = None, {}
        for k, f in enumerate(rounds):
            before = want[rounds[k - 1]] if k else want[f]
            now = want[f]
            for s_ in range(1, STEPS_ + 1):
                t = s_ / STEPS_
                root = before[0].lerp(now[0], t)
                if x is None:
                    x = [root.copy()]
                    for i in range(m):
                        x.append(x[-1] + now[2][i] * rest_[i].length)
                    v = [V((0, 0, 0)) for _ in x]
                x = [q + (root - x[0]) * CARRIED for q in x]
                old, x[0] = [q.copy() for q in x], root
                h = 1 / (30 * STEPS_)
                for i in range(m):
                    goal = x[i] + before[2][i].lerp(now[2][i], t).normalized() * rest_[i].length
                    v[i + 1] = v[i + 1] + ((goal - x[i + 1]) * stiff * stiff - v[i + 1] * 2 * loose * stiff) * h
                    x[i + 1] = x[i + 1] + v[i + 1] * h
                    for (a0, b0, r), (a1, b1, _) in zip(before[3][i + 1], now[3][i + 1]):
                        c = nearest(x[i + 1], a0.lerp(a1, t), b0.lerp(b1, t))
                        if (x[i + 1] - c).length < r:
                            x[i + 1] = c + (x[i + 1] - c).normalized() * r
                    x[i + 1] = x[i] + (x[i + 1] - x[i]).normalized() * rest_[i].length
                    if x[i + 1].z < .035:
                        x[i + 1].z = .035
                    v[i + 1] = (x[i + 1] - old[i + 1]) / h
                    if v[i + 1].length > 9:
                        v[i + 1] = v[i + 1].normalized() * 9
            seen[f] = [q.copy() for q in x]
        if loop:
            seen[last] = seen[0]
        for f in range(last + 1):
            rise, quats, up_raw, up_kept = V((0, 0, high(f))), want[f][1], None, None
            for i, bone in enumerate(bones):
                a, b = seen[f][i] - rise, seen[f][i + 1] - rise
                turn_ = (quats[i] @ rest_[i]).rotation_difference(b - a) @ quats[i]
                raw = move(a) @ turn_.to_matrix().to_4x4() @ move(-joints[i])
                kept = on_ground(raw if up_raw is None else up_kept @ up_raw.inverted() @ raw, joints[i], joints[i + 1], CLOUD.get(bone, ()), -high(f))
                D[f][bone], up_raw, up_kept = kept, raw, kept

def act_of(name, base, solve, keys, also, loop, raised=None):
    """foekit's clip with the swing in between: keys are (frame, how it arrives, changes) and values carry over."""
    poses, now = [], dict(base)
    for f, how, changes in keys:
        assert set(changes) <= set(base), set(changes) - set(base)
        now = {**now, **changes}
        poses.append((f, how, now))
    FAULTS.clear()
    P, D = [], []
    for f in range(poses[-1][0] + 1):
        for (f0, _, a), (f1, how, b) in zip(poses, poses[1:]):
            if f <= f1:
                t = 1 if f == f1 else EASE[how]((f - f0) / (f1 - f0))
                p = {k: a[k] + (b[k] - a[k]) * t for k in a}
                break
        for k, v in also(f).items():
            p[k] += v
        P.append(p)
        D.append(solve(p))
    swing(D, P, loop, raised)
    rig = foekit._rig[0]
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = act
    last = {}
    for f, d in enumerate(D):
        for bone in rig.pose.bones:
            up, r = foekit.PARENT[bone.name], foekit.REST[bone.name]
            local = r.inverted() @ ((d[up].inverted() if up else Matrix()) @ d[bone.name]) @ r
            q = local.to_quaternion()
            if bone.name in last and last[bone.name].dot(q) < 0:
                q.negate()
            last[bone.name] = q
            bone.rotation_mode = "QUATERNION"
            bone.location, bone.rotation_quaternion = local.to_translation(), q
            bone.keyframe_insert("location", frame=f + 1)
            bone.keyframe_insert("rotation_quaternion", frame=f + 1)
    for c in act.fcurves:
        for k in c.keyframe_points:
            k.interpolation = "LINEAR"
    print("CLIP", name, f"{poses[-1][0] / 30:.3f} s", {k: round(v, 3) for k, v in FAULTS.items() if v > .006})
    return act
