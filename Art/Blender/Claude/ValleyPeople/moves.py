"""From a few numbers to all the bones, and from poses to clips. Run by build.py; not a script of its own. After the Lantern Keeper's solver.

A pose is BASE with some values changed. A hand: where its middle is, where its fingers point, where its palm looks, how shut it is.
A foot: ankle to the side, ahead, up, turned out, heel up. Skirts and coat tails, ribbons and shreds are worked out frame by frame.
"""
BASE = dict(x=0., y=0., z=0., yaw=0., tilt=0., roll=0.,                                                  # hips; tilt: pelvis forward
            lean=0., twist=0., side=0., look=0., nod=0., tip=0., shrug=-5., reach_r=0., reach_l=0.,        # spine: forward, left shoulder on, to the right; head: right, down, to the right; a shoulder up
            rh=(.222, .050, .782), rf=(.10, .22, -.97), rn=(-1., .12, .0), rc=.30, re=(.35, -.90, -.1),
            lh=(-.222, .050, .782), lf=(-.10, .22, -.97), ln=(1., .12, .0), lc=.30, le=(-.35, -.90, -.1),
            fr=(.100, -.020, 0., 9., 0.), fl=(-.100, .010, 0., -9., 0.),
            tr=0., trp=(0., .30, 1.), tru=(0., 0., 1.), trf=(0., 1., 0.),                                  # what the right hand carries: 0 in the hand, 1 at a place of its own (middle, its long side, its flat side's up)
            tl=0., tlp=(0., .30, 1.), tlu=(0., 0., 1.), tlf=(0., 1., 0.),
            wind=0., fade=0.)
SIDE_ = {"r": 1, "l": -1}
REST_HAND = {s: Matrix((m_(THUMB, q), m_(ALONG, q), m_(THUMB, q).cross(m_(ALONG, q)))).transposed() for s, q in SIDE_.items()}
def hand_turn(s, fingers, palm):
    f = V(fingers).normalized()
    n = V(palm)
    n = (n - f * n.dot(f)).normalized()
    u = f.cross(n) if s == "r" else n.cross(f)
    return Matrix((u, f, u.cross(f))).transposed() @ REST_HAND[s].transposed()
def limb(a, b, c, start_, goal, pole, what):
    """Two bones from a to c with the joint b; gives their matrices and where the end got to."""
    la, lb = (b - a).length, (c - b).length
    to = goal - start_
    gap = max(abs(la - lb) * 1.02, min(to.length, (la + lb) * .998))
    if to.length - gap > .006:
        fault(what, to.length - gap)
    e = to.normalized()
    pole = V(pole)
    pole = (pole - e * pole.dot(e)).normalized()
    along = (la * la - lb * lb + gap * gap) / (2 * gap)
    k = start_ + e * along + pole * math.sqrt(max(0, la * la - along * along))
    end = start_ + e * gap
    frame = lambda d, n: Matrix((d, n, d.cross(n))).transposed()
    rest_n = (b - a).cross(c - b).normalized()
    now_n = (k - start_).cross(end - k).normalized()
    swing = lambda d0, d1, at0, at1: move(at1) @ (frame(d1.normalized(), now_n) @ frame(d0.normalized(), rest_n).transposed()).to_4x4() @ move(-at0)
    return swing(b - a, k - start_, a, start_), swing(c - b, end - k, b, k), end

def solve(p):
    d = {"root": Matrix()}
    H = V((0, 0, .90))
    d["hips"] = B = move((p["x"], p["y"], p["z"])) @ turn(H, -p["yaw"], "Z") @ turn(H, -p["tilt"], "X") @ turn(H, p["roll"], "Y")
    up = B
    for b, k in (("spine", .5), ("chest", .5)):
        up = d[b] = up @ turn(HEAD[b], -p["twist"] * k, "Z") @ turn(HEAD[b], -p["lean"] * k, "X") @ turn(HEAD[b], p["side"] * k, "Y")
    C = up
    # The head stays with what it looks at: it takes back most of the lean and all of the turn.
    for b, k in (("neck", .42), ("head", .58)):
        up = d[b] = up @ turn(HEAD[b], (p["twist"] + p["yaw"] - p["look"]) * k, "Z") @ turn(HEAD[b], (p["lean"] + p["tilt"]) * .75 * k - p["nod"] * k, "X") @ turn(HEAD[b], p["tip"] * k, "Y")
    for s, q in SIDE_.items():
        d[f"shoulder_{s}"] = C @ turn(HEAD[f"shoulder_{s}"], -q * (p["shrug"] + p["reach_" + s]), "Y")
        R = hand_turn(s, p[s + "f"], p[s + "n"])
        a, b, end = limb(m_(SHO, q), m_(ELB, q), m_(WRI, q), d[f"shoulder_{s}"] @ m_(SHO, q), V(p[s + "h"]) - R @ (m_(GRIP, q) - m_(WRI, q)), p[s + "e"], "hand " + s)
        d[f"arm_{s}"], d[f"fore_{s}"], d[f"hand_{s}"] = a, b, move(end) @ R.to_4x4() @ move(-m_(WRI, q))
        shut, t, ax = p[s + "c"], m_(THUMB, q), m_(ALONG, q)
        sign = 1 if (Matrix.Rotation(.1, 3, t) @ ax).dot(m_(PALM, q)) > 0 else -1
        f = d[f"fing_{s}"] = d[f"hand_{s}"] @ turn(HEAD[f"fing_{s}"], sign * lerp(4, 82, shut), t)
        d[f"tip_{s}"] = f @ turn(HEAD[f"tip_{s}"], sign * lerp(6, 98, shut), t)
        sg = 1 if (Matrix.Rotation(.1, 3, ax) @ t).dot(m_(PALM, q)) > 0 else -1
        d[f"thumb_{s}"] = d[f"hand_{s}"] @ turn(HEAD[f"thumb_{s}"], sg * lerp(2, 52, shut), ax) @ turn(HEAD[f"thumb_{s}"], sign * lerp(0, 26, shut), t)
        # What the hand carries.
        G = m_(GRIP, q)
        own, k = d[f"hand_{s}"], p["t" + s]
        if k > 0:
            u, f_ = V(p[f"t{s}u"]).normalized(), V(p[f"t{s}f"])
            f_ = (f_ - u * f_.dot(u)).normalized()
            free = Matrix((u, f_, u.cross(f_))).transposed() @ REST_HAND[s].transposed()
            at = (own @ G).lerp(V(p[f"t{s}p"]), k)
            own = move(at) @ own.to_quaternion().slerp(free.to_quaternion(), k).to_matrix().to_4x4() @ move(-G)
        d[f"hold_{s}"] = own
        x, y, z, out, heel = p["f" + s]
        ball, ank = m_(BALL, q), m_(ANK, q)
        flat = Matrix.Rotation(radians(-out), 3, "Z") @ (ball - ank)
        at = V((x + flat.x, y + flat.y, ball.z + z))
        hip_ = B @ m_(HIP, q)
        def set_down(heel):
            r = Matrix.Rotation(radians(-out), 3, "Z") @ Matrix.Rotation(radians(-heel), 3, "X")
            return r, at + r @ (ank - ball)
        far = lambda h: (set_down(h)[1] - hip_).length - ((m_(HIP, q) - m_(KNE, q)).length + (m_(KNE, q) - ank).length) * .990
        if far(heel) > 0:                                                    # a leg that is too short lifts its heel
            a, b = heel, 70.
            for _ in range(12):
                c = (a + b) / 2
                a, b = (c, b) if far(c) > 0 else (a, c)
            heel = b
        turn_, ankle = set_down(heel)
        knee = Matrix.Rotation(radians(-out * .7 - p["yaw"] * .5), 3, "Z") @ V((q * .10, 1, .15))
        a, b, end = limb(m_(HIP, q), m_(KNE, q), ank, hip_, ankle, knee, f"foot {s}")
        d[f"leg_{s}"], d[f"shin_{s}"], d[f"foot_{s}"] = a, b, move(end) @ turn_.to_4x4() @ move(-ank)
        d[f"toe_{s}"] = d[f"foot_{s}"] @ turn(HEAD[f"toe_{s}"], min(max(heel, 0), 62), "X")
    return d

# ---- what hangs ----------------------------------------------------------------------------------------------------------------------------
class Hang:
    """A chain of points that hangs from a moving anchor: weight, air, a will to keep its own shape, and a body to stay out of."""
    def __init__(self, bones, stiff=.12, air=.10):
        self.bones, self.stiff, self.air, self.p = bones, stiff, air, None
    def step(self, frame, wind, keep, dt=1 / 30, sub=4):
        rest_ = [HEAD[b] for b in self.bones] + [TAIL[self.bones[-1]]]
        want = [frame @ r for r in rest_]
        if self.p is None:
            self.p, self.q = [w.copy() for w in want], [w.copy() for w in want]
        from_, h = self.p[0].copy(), dt / sub
        for s in range(sub):
            self.p[0] = from_.lerp(want[0], (s + 1) / sub)
            for i in range(1, len(rest_)):
                v = (self.p[i] - self.q[i]) * (1 - self.air / sub * 2)
                self.q[i] = self.p[i].copy()
                self.p[i] = self.p[i] + v + (V((0, 0, -9.8)) + V(wind)) * h * h
                self.p[i] = self.p[i].lerp(self.p[i - 1] + (want[i] - want[i - 1]), self.stiff / sub)
            for _ in range(3):
                for i in range(1, len(rest_)):
                    d = keep(self.p[i]) - self.p[i - 1]
                    self.p[i] = self.p[i - 1] + d.normalized() * (rest_[i] - rest_[i - 1]).length
        out, turn_ = {}, frame.to_3x3()
        for i, b in enumerate(self.bones):
            was, now = turn_ @ (rest_[i + 1] - rest_[i]), self.p[i + 1] - self.p[i]
            turn_ = was.rotation_difference(now).to_matrix() @ turn_
            out[b] = move(self.p[i]) @ turn_.to_4x4() @ move(-rest_[i])
        return out

class Drapery:
    def __init__(self, cycle=45):
        self.tail, self.was, self.sway, self.speed, self.cycle, self.t = Hang(["tail_1", "tail_2"], .10, .12), None, V((0, 0, 0)), V((0, 0, 0)), cycle, 0
    def step(self, d, p, f):
        B, C, HD = d["hips"], d["chest"], d["head"]
        # Skirts and tails: with the legs when these fold, hanging when they stand, a little late when the hips move.
        at = B @ V((0, 0, .85))
        self.was = at if self.was is None else self.was
        push = (at - self.was) * 30
        self.was = at.copy()
        for _ in range(3):
            self.speed += ((-push * .55 - self.sway) * 60 - self.speed * 8) / 90
            self.sway += self.speed / 90
        a = 2 * pi * f / self.cycle
        air = V((.012 * sin(a), .016 * sin(a * 2 + 1), 0)) + V((0, -p["wind"], 0))
        for n, (q, y) in SKIRT.items():
            s = "r" if q > 0 else "l"
            leg, shin, hip_, kne = d[f"leg_{s}"], d[f"shin_{s}"], m_(HIP, q), m_(KNE, q)
            hq, lq = B.to_quaternion(), leg.to_quaternion()
            level = Matrix.Rotation(radians(-p["yaw"]), 3, "Z").to_quaternion()
            bent = math.degrees((leg.to_3x3() @ (kne - hip_)).angle(V((0, 0, -1))))
            k = EASE["inout"](clamp((bent - 10) / 38))
            hang = level.slerp(hq, .35)                                       # cloth hangs down, whatever the pelvis does
            r1 = hang.slerp(lq, k)
            off = (self.sway + air) * (1 - k * .8)
            tilt_ = lambda much: (Matrix.Rotation(clamp(off.y * much, -.35, .35), 3, "X") @ Matrix.Rotation(clamp(-off.x * much, -.35, .35), 3, "Y")).to_quaternion()
            r1 = tilt_(.5) @ r1
            pivot = B @ hip_
            m1 = move(pivot) @ r1.to_matrix().to_4x4() @ move(-hip_)
            r2 = tilt_(.9) @ hang.slerp(shin.to_quaternion(), k * .85)
            m2 = move(m1 @ kne) @ r2.to_matrix().to_4x4() @ move(-kne)
            foot_ = m2 @ V((q * .10, y * 2.4, .06))
            if foot_.z < .055:                                                # the hem does not sink into the ground
                m2 = move((0, 0, .055 - foot_.z)) @ m2
            d[n + "1"], d[n + "2"] = m1, m2
        def keep(q):
            for a_, b_, r in ((C @ V((0, -.01, 1.10)), C @ V((0, -.02, 1.33)), .150), (HD @ V((0, 0, 1.56)), HD @ V((0, 0, 1.60)), .118), (C @ V((0, -.01, 1.36)), HD @ V((0, 0, 1.48)), .085)):
                e = b_ - a_
                t = clamp((q - a_).dot(e) / e.length_squared)
                o = q - a_ - e * t
                if o.length < r:
                    q = a_ + e * t + (o.normalized() if o.length > 1e-5 else -Y) * r
            return q
        d.update(self.tail.step(HD, V((.5 * sin(a), 1.0 * sin(a * 2), .6 * sin(a + 2))) + V((0, -p["wind"] * 30, 0)), keep))
        # The shreds drift: out along the wind and back, each in its own time. fade: they go up and away.
        for i, (n, (c, up)) in enumerate(SHREDS.items()):
            b = a + i * 2.1
            go = V((.016 * sin(b), .030 * sin(b + .8) * (-1 if i != 1 else 1), .026 * sin(b + 1.4))) + V((0, 0, p["fade"] * (.22 + .10 * i)))
            w = V((c.x, 0, c.z))
            d[n] = d[up] @ move(go) @ turn(w, 5 * sin(b + 2.4), "Z") @ turn(w, 4 * sin(b + .4), "X")
        return d

EASE.update({"smooth": lambda t: t * t * t * (t * (6 * t - 15) + 10), "soft": lambda t: .5 - .5 * cos(pi * t)})
blend = lambda a, b, t: tuple(x + (y - x) * t for x, y in zip(a, b)) if isinstance(a, tuple) else a + (b - a) * t
plus = lambda a, b: tuple(x + y for x, y in zip(a, b)) if isinstance(a, tuple) else a + b
wave = lambda f, n, k=1, shift=0.: sin(2 * pi * (k * f / n + shift))
mirror_ = {"rh": "lh", "rf": "lf", "rn": "ln", "re": "le"}
clip_name = lambda n: n if n in ("TurnHead", "Fade") else f"{WHO}_{n}"      # as it is called in People_Animations.fbx
TRACK, LOOPS, POSES = {}, set(), {}                                          # clip -> bone matrices of every frame; which go round; the pose of every frame

def make(name, start_, *keys, also=None, loop=False, only_bones=None):
    """start_: the pose at frame 0. keys: (frame, how it arrives, changes); values carry over. "flow" runs through its neighbours without
    stopping. also(f): small motions added on top. loop: skirts, ribbons and shreds come round too."""
    poses, now = [(0, "line", start_)], dict(start_)
    for f, how, changes in keys:
        assert set(changes) <= set(BASE), set(changes) - set(BASE)
        now = {**now, **changes}
        poses.append((f, how, now))
    last = poses[-1][0]
    def flow(k, i, t):
        (f0, _, a), (f1, _, b) = poses[i - 1], poses[i]
        n = f1 - f0
        def speed(j):
            if 0 < j < len(poses) - 1 and poses[j][1] == "flow" and poses[j + 1][1] == "flow":
                return lambda c: (poses[j + 1][2][k][c] - poses[j - 1][2][k][c] if c is not None else poses[j + 1][2][k] - poses[j - 1][2][k]) / (poses[j + 1][0] - poses[j - 1][0])
            return lambda c: 0.
        v0, v1 = speed(i - 1), speed(i)
        h = lambda x, y, c: (2 * t ** 3 - 3 * t * t + 1) * x + (t ** 3 - 2 * t * t + t) * n * v0(c) + (3 * t * t - 2 * t ** 3) * y + (t ** 3 - t * t) * n * v1(c)
        return tuple(h(x, y, c) for c, (x, y) in enumerate(zip(a[k], b[k]))) if isinstance(a[k], tuple) else h(a[k], b[k], None)
    def at(f):
        for i in range(1, len(poses)):
            (f0, _, a), (f1, how, b) = poses[i - 1], poses[i]
            if f <= f1:
                t = (f - f0) / (f1 - f0)
                p = {k: flow(k, i, t) if how == "flow" else blend(a[k], b[k], 1 if f == f1 else EASE[how](t)) for k in a}
                break
        for k, v in (also(f) if also else {}).items():
            p[k] = plus(p[k], v)
        return p
    act = bpy.data.actions.new(clip_name(name))
    act.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = act
    FAULTS.clear()
    worst = {}
    cloth, shown, turned_ = Drapery(last / max(1, round(last / 45)) if loop else 45), [], {}
    first = at(0)
    for k in range(60 if not loop else last * max(1, round(90 / last))):
        p = first if not loop else at(k % last)
        cloth.step(solve(p), p, 0 if not loop else k % last)
    FAULTS.clear()
    for f in range(last + 1):
        p, was = at(f), dict(FAULTS)
        shown.append(cloth.step(solve(p), p, f))
        worst.update({k: f for k, v in FAULTS.items() if v > was.get(k, 0)})
    POSES[name] = [at(f) for f in range(last + 1)]
    if loop:
        shown[last] = shown[0]
    for f, d in enumerate(shown):
        for bone in rig.pose.bones:
            if only_bones and bone.name not in only_bones:
                continue
            up, r = PARENT[bone.name], REST[bone.name]
            local = r.inverted() @ ((d[up].inverted() if up else Matrix()) @ d[bone.name]) @ r
            q = local.to_quaternion()
            if bone.name in turned_ and turned_[bone.name].dot(q) < 0:
                q.negate()
            turned_[bone.name] = q
            bone.rotation_mode = "QUATERNION"
            bone.location, bone.rotation_quaternion = local.to_translation(), q
            bone.keyframe_insert("location", frame=f + 1)
            bone.keyframe_insert("rotation_quaternion", frame=f + 1)
    for c in act.fcurves:
        for k in c.keyframe_points:
            k.interpolation = "LINEAR"
    TRACK[name] = shown
    if loop:
        LOOPS.add(name)
    print("CLIP", name, last, "loop" if loop else "", {k: (round(v, 3), worst.get(k)) for k, v in FAULTS.items() if v > .008})
    return act
def strike(p):
    """Puts the rig into a pose without a clip, for pictures."""
    cloth = Drapery()
    for k in range(40):
        d = cloth.step(solve(p), p, 0)
    if rig.animation_data:
        rig.animation_data.action = None
    for bone in rig.pose.bones:
        up, r = PARENT[bone.name], REST[bone.name]
        bone.rotation_mode = "QUATERNION"
        bone.matrix_basis = r.inverted() @ ((d[up].inverted() if up else Matrix()) @ d[bone.name]) @ r
    bpy.context.view_layer.update()
    return d
