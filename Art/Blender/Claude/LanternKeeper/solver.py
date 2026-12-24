"""From a few numbers to all his bones. Run by build.py; not a script of its own.

A pose is BASE with some values changed. Hands: where the middle of the fist is, along what the shaft runs (thumb side), where the
knuckles point. Feet: ankle x, y, height, turned out, heel up. The pole, the hooks and the lantern follow the hands; cloaks, hair,
plait, lantern and tassels hang and are worked out frame by frame.
"""
BASE = dict(x=0., y=0., z=0., yaw=0., tilt=0., roll=0., rise=0.,                                  # hips; rise lifts all of him off the floor
            lean=0., twist=0., side=0., look=0., nod=0., tip=0., shrug=0.,                         # spine: forward, right shoulder back, to his right; head
            rp=(.400, .200, 1.120), rs=(0., 0., 1.), rk=(.35, .94, 0.), rf=1., re=(.55, -.55, -.75),  # right hand, fist shut, elbow
            lp=(-.290, .100, .930), ls=(.25, .85, .30), lk=(-.18, .25, -.95), lf=.35, le=(-.55, -.55, -.75),
            hold=0., along=-.36,                                                                    # the left hand goes to the pole, this far from the right one
            slide=0., spin=0.,                                                                      # the pole through the right hand; turned about itself
            fr=(.150, -.070, 0., -14., 0.), fl=(-.140, .060, 0., 12., 0.),
            carry=0.,                                                                               # the lantern: 0 on the pole, 1 on the belt, 2 in the right hand
            flap=0., go=0., gust=0., weight=1., flare=0., calm=0.,
            out=0., aim=0., aimv=(0., 1., 0.),                                                      # the chain pays out as light, metres; the lantern led by hand along a direction
                                                                                                    # above: breast bared; his pace against the air; wind from below; how heavy cloth is; cloak blown outwards; lantern held back
            free=(.40, .60, .54),                                                                   # ... and 3 in the crown, 4 at this place of its own
            hr=0., hl=0.,                                                                           # heels up by hand
            hat=0., hatp=(-.30, .30, 1.10), hatn=(0., .3, .95),
            held=0., heldp=(0., .40, 1.20),                                                         # the crown: 0 over his head, 1 at this place
            cp=(0., 0., 0.), crook=0., crooky=0., wheel=0., apart=0., droop=0.,                     # crown: moved, tipped, turned; its pieces apart, hanging
            small=0., smallp=(-.26, .36, 2.10))                                                     # the small lamp: 0 in his left hand, 1 on its hook
SIDE_ = {"r": 1, "l": -1}
REST_HAND = {s: Matrix((m_(UP_, q), m_(FORE_, q), m_(UP_, q).cross(m_(FORE_, q)))).transposed() for s, q in SIDE_.items()}
def fist(s, shaft, knuckles):
    u = V(shaft).normalized()
    f = V(knuckles)
    f = (f - u * f.dot(u)).normalized()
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
    d = {}
    lift = V((0, 0, p["rise"]))
    base = V((p["x"], p["y"], p["z"])) + lift
    H = HEAD["hips"]
    d["root"] = Matrix()
    d["hips"] = B = move(base) @ turn(H, -p["yaw"], "Z") @ turn(H, -p["tilt"], "X") @ turn(H, p["roll"], "Y")
    up = B
    for b, k in (("spine", .45), ("chest", .55)):
        up = d[b] = up @ turn(HEAD[b], -p["twist"] * k, "Z") @ turn(HEAD[b], -p["lean"] * k, "X") @ turn(HEAD[b], p["side"] * k, "Y")
    C = up
    # The head stays with what he looks at: it takes back most of the lean and the turn.
    for b, k in (("neck", .4), ("head", .6)):
        up = d[b] = up @ turn(HEAD[b], (p["twist"] + p["yaw"] - p["look"]) * k, "Z") @ turn(HEAD[b], (p["lean"] + p["tilt"]) * .75 * k - p["nod"] * k, "X") @ turn(HEAD[b], p["tip"] * k, "Y")
    HD = up
    R = fist("r", p["rs"], p["rk"])
    gr = V(p["rp"]) + lift
    for s, q in SIDE_.items():
        d[f"shoulder_{s}"] = C @ turn(HEAD[f"shoulder_{s}"], -q * p["shrug"], "Y")
    wrist = gr - R @ (GRIP - WRI)
    a, b, end = limb(SHO, ELB, WRI, d["shoulder_r"] @ SHO, wrist, p["re"], "right hand short")
    d["arm_r"], d["fore_r"], d["hand_r"] = a, b, move(end) @ R.to_4x4() @ move(-WRI)
    gr = d["hand_r"] @ GRIP
    d["pole"] = P = d["hand_r"] @ move(HOLD) @ Matrix.Rotation(radians(p["spin"]), 4, UP_) @ move(UP_ * p["slide"] - HOLD)
    L, gl = fist("l", p["ls"], p["lk"]), V(p["lp"]) + lift
    gw, ew, kw = m_(GRIP, -1), m_(ELB, -1), m_(WRI, -1)
    if p["hold"] > 0:
        shaft = (P.to_3x3() @ UP_).normalized()
        held = fist("l", shaft, p["lk"])
        L = L.to_quaternion().slerp(held.to_quaternion(), p["hold"]).to_matrix()
        gl = gl.lerp(gr + shaft * p["along"], p["hold"])
    a, b, end = limb(m_(SHO, -1), ew, kw, d["shoulder_l"] @ m_(SHO, -1), gl - L @ (gw - kw), p["le"], "left hand short")
    d["arm_l"], d["fore_l"], d["hand_l"] = a, b, move(end) @ L.to_4x4() @ move(-kw)
    for s, q in SIDE_.items():
        shut = p["rf"] if s == "r" else lerp(p["lf"], 1., p["hold"])
        t = m_(UP_, q)
        sign = 1 if (Matrix.Rotation(.1, 3, t) @ m_(FORE_, q)).dot(m_(PALM, q)) > 0 else -1
        f = d[f"fing_{s}"] = d[f"hand_{s}"] @ turn(HEAD[f"fing_{s}"], sign * lerp(8, 82, shut), t)
        d[f"tip_{s}"] = f @ turn(HEAD[f"tip_{s}"], sign * lerp(12, 98, shut), t)
        ax = m_(FORE_, q)
        sg = 1 if (Matrix.Rotation(.1, 3, ax) @ t).dot(m_(PALM, q)) > 0 else -1
        d[f"thumb_{s}"] = d[f"hand_{s}"] @ turn(HEAD[f"thumb_{s}"], sg * lerp(6, 52, shut), ax) @ turn(HEAD[f"thumb_{s}"], sign * lerp(0, 26, shut), t)
        d[f"hook_{s}"] = d[f"hand_{s}"]
        x, y, z, out, heel = p["fr" if s == "r" else "fl"]
        heel += p["h" + s]
        ball, ank = m_(BALL, q), m_(ANK, q)
        flat = Matrix.Rotation(radians(out), 3, "Z") @ (ball - ank)
        at = V((x + flat.x, y + flat.y, ball.z + z)) + lift
        hip_ = B @ m_(HIP, q)
        def set_down(heel):
            r = Matrix.Rotation(radians(out), 3, "Z") @ Matrix.Rotation(radians(-heel), 3, "X")
            return r, at + r @ (ank - ball)
        # A leg that is too short lifts its heel.
        far = lambda h: (set_down(h)[1] - hip_).length - ((m_(HIP, q) - m_(KNE, q)).length + (m_(KNE, q) - ank).length) * .985
        if far(heel) > 0:
            a, b = heel, 72.
            for _ in range(12):
                c = (a + b) / 2
                a, b = (c, b) if far(c) > 0 else (a, c)
            heel = b
        turn_, ankle = set_down(heel)
        knee = Matrix.Rotation(radians(out * .7 - p["yaw"] * .5), 3, "Z") @ V((q * .10, 1, .15))
        a, b, end = limb(m_(HIP, q), m_(KNE, q), ank, hip_, ankle, knee, f"foot {s} short")
        d[f"leg_{s}"], d[f"shin_{s}"], d[f"foot_{s}"] = a, b, move(end) @ turn_.to_4x4() @ move(-ank)
        d[f"toe_{s}"] = d[f"foot_{s}"] @ turn(HEAD[f"toe_{s}"], min(heel, 62), "X")
        d[f"flap_{s}"] = C @ turn(HEAD[f"flap_{s}"], -q * 128 * p["flap"], "Z")
    # Hat: on his head, or held out by the brim.
    off = HEAD["hat"]
    n = V(p["hatn"]).normalized()
    free = move(V(p["hatp"]) + lift) @ (lean_ @ Z).rotation_difference(n).to_matrix().to_4x4() @ move(-HAT)
    k = p["hat"]
    d["hat"] = HD if k == 0 else move(HD.to_translation().lerp(free.to_translation(), k)) @ HD.to_quaternion().slerp(free.to_quaternion(), k).to_matrix().to_4x4() if k < 1 else free
    # Crown: over his head, a little late; it is given in chest's place so that a blend of two clips keeps it there.
    top = HD @ V((0, 0, 1.93))
    at = V((top.x * .8, top.y * .8 + .0, top.z)) + V((0, 0, CROWN.z - 1.93)) + V(p["cp"])
    at = at.lerp(V(p["heldp"]) + lift, p["held"])
    K = d["crown"] = move(at) @ Matrix.Rotation(radians(p["crook"]), 4, "X") @ Matrix.Rotation(radians(p["crooky"]), 4, "Y") @ Matrix.Rotation(radians(p["wheel"]), 4, "Z") @ move(-CROWN)
    for i in range(6):
        a = radians(30 + 60 * i)
        o = V((sin(a), cos(a), 0))
        s_ = o.cross(Z)
        w = p["apart"]
        d[f"crown_{i + 1}"] = K @ move(o * .17 * w * (1 + .35 * sin(i * 2.4)) + Z * (.11 * w * sin(i * 2.9 + .8) - p["droop"] * (.16 + .10 * sin(i * 1.7)))) @ turn(HEAD[f"crown_{i + 1}"], w * 46 * sin(i * 1.9 + .4), s_) @ turn(HEAD[f"crown_{i + 1}"], (w * 26 + p["droop"] * 48) * (.7 + .5 * sin(i * 3.1)), o.cross(Z).cross(o))
    # The small lamp.
    k = p["small"]
    at = (d["hand_l"] @ gw).lerp(V(p["smallp"]) + lift, k)
    d["small"] = move(at - SMALL)
    # Where the lantern's chain begins.
    c = p["carry"]
    places = (P @ LINK, B @ V((.215, -.125, 1.085)), gr - Z * .03, K @ (CROWN + Z * .085), V(p["free"]) + lift)
    i = min(int(c), 3)
    d["link"] = places[i].lerp(places[i + 1], c - i)
    d["frames"] = (B, C, HD)
    return d

# ---- what hangs ----------------------------------------------------------------------------------------------------------------------------
class Drapery:
    def __init__(self):
        cl = lambda a, stiff: Hang([a + "1", a + "2"], stiff, .10)
        self.cloak = {n: cl(n, .10 if n[:2] == "cf" else .07) for n in CHAINS}
        self.hair = Hang(["braid_1", "braid_2", "braid_3"], .10, .10)
        self.plait = Hang(["plait_1", "plait_2"], .16, .16)
        self.odd = {b: Hang([b], .05, .10) for b in ("mask", "tassel", "heart")}
        def down(q, i):
            q.z = max(q.z, .02)
            return q
        self.lamp = Hang(["chain", "lamp"], 0., .035, keep=down)
        self.small = Hang(["small"], .0, .08)

    def step(self, d, p):
        B, C, HD = d.pop("frames")
        link = d.pop("link")
        wind = V((0, -p["go"] * 2.2, 0)) + V((0, 0, p["gust"]))
        stout = []
        for s, q in SIDE_.items():
            hip_, knee, ankle = B @ m_(HIP, q), d[f"leg_{s}"] @ m_(KNE, q), d[f"shin_{s}"] @ m_(ANK, q)
            stout += [(hip_, knee, .165), (knee, ankle, .165)]
        stout += [(B @ V((0, 0, 1.0)), C @ V((0, 0, 1.42)), .20)]
        def keep(q, i):
            for a, b, r in stout:
                e = b - a
                t = max(0., min(1., (q - a).dot(e) / e.length_squared))
                o = q - a - e * t
                if o.length < r:
                    q = a + e * t + (o.normalized() if o.length > 1e-5 else -Y) * r
            q.z = max(q.z, .19 if i == 2 else .10)                          # shreds hang below the last joint
            return q
        for n, h in self.cloak.items():
            h.keep, h.heavy = keep, p["weight"]
            arm_ = d["arm_" + n[-1]]
            k = {"cs": .42, "cf": .18, "cb": .06}[n[:2]]
            was = HEAD[n + "1"]
            f = C.copy()
            f.translation = C.translation + (arm_ @ was - C @ was) * k
            a = radians(CHAINS[n])
            d.update(h.step(f, wind + C.to_3x3() @ V((sin(a), cos(a), 0)) * p["flare"]))
        slim = [(HD @ V((0, -.02, 1.80)), HD @ V((0, -.02, 1.80)) + Z * .001, .125), (C @ V((0, .01, 1.02)), C @ V((0, .01, 1.42)), .185), (C @ V((-.17, -.01, 1.45)), C @ V((.17, -.01, 1.45)), .155)]
        def clear(q, i):
            for a, b, r in slim:
                e = b - a
                t = max(0., min(1., (q - a).dot(e) / e.length_squared))
                o = q - a - e * t
                if o.length < r:
                    q = a + e * t + o.normalized() * r
            return q
        self.hair.keep, self.hair.heavy = clear, p["weight"]
        d.update(self.hair.step(HD, wind * 1.3))
        d.update(self.plait.step(C, wind * .4))
        for b, h in self.odd.items():
            h.keep = None if b == "heart" else keep_front(B)
            # The lamp on his breast lies under the flaps as long as they are shut.
            d.update(h.step(C @ move((0, -.062 * (1 - p["flap"]), 0)) if b == "heart" else B, wind * .3))
        f = d["pole"].copy()
        f.translation = V()
        f = move(link - f @ LINK) @ f
        # The lantern has a will of its own: it only hangs. Turned the way he is, not the way the pole is.
        yaw = Matrix.Rotation(radians(-p["yaw"] - p["twist"]), 4, "Z")
        self.lamp.air = lerp(.035, .30, p["calm"])
        self.lamp.longer = {1: p["out"]}
        d.update(self.lamp.step(move(link) @ yaw @ move(-LINK), wind * .3))
        if p["aim"] > 0:
            way, far = V(p["aimv"]).normalized(), 0.
            for i, l in ((1, LINKS + p["out"]), (2, LAMP_TALL)):
                far += l
                self.lamp.p[i] = self.lamp.p[i].lerp(link + way * far, p["aim"])
            d.update(self.lamp.matrices(move(link) @ yaw @ move(-LINK)))
        d.update(self.small.step(d["small"], wind * .2))
        return d
def keep_front(B):
    inv = B.inverted()
    def f(q, i):
        c = inv @ q
        c.y = max(c.y, .135 + max(0, (1.0 - c.z)) * .22)
        return B @ c
    return f

EASE.update({"snap": lambda t: 1 - (1 - t) ** 4, "smooth": lambda t: t * t * t * (t * (6 * t - 15) + 10), "hard": lambda t: t ** 3.4})
blend = lambda a, b, t: tuple(x + (y - x) * t for x, y in zip(a, b)) if isinstance(a, tuple) else a + (b - a) * t
def plus(a, b):
    return tuple(x + y for x, y in zip(a, b)) if isinstance(a, tuple) else a + b
TRACK, LOOPS = {}, set()                                                   # clip -> bone matrices of every frame; which clips go round
def make(name, start_, *keys, also=None, loop=False, settle=True, steps_=()):
    """start_: the pose at frame 0. keys: (frame, how it arrives, changes); values carry over. "flow" runs through its neighbours without
    stopping. also(f): small motions added on top. steps_: (foot, from, to, (x, y, turned out), height); feet stay down otherwise.
    loop: cloth comes round too."""
    poses, now = [(0, "line", start_)], dict(start_)
    for f, how, changes in keys:
        assert set(changes) <= set(BASE), set(changes) - set(BASE)
        now = {**now, **changes}
        poses.append((f, how, now))
    last = poses[-1][0]
    def flow(k, i, t):
        """A curve through the keys before and after, for the segment that ends at key i."""
        f0, _, a = poses[i - 1]
        f1, _, b = poses[i]
        n = f1 - f0
        def speed(j):
            if 0 < j < len(poses) - 1 and poses[j][1] == "flow" and poses[j + 1][1] == "flow":
                return lambda c: (poses[j + 1][2][k][c] - poses[j - 1][2][k][c] if c is not None else poses[j + 1][2][k] - poses[j - 1][2][k]) / (poses[j + 1][0] - poses[j - 1][0])
            return lambda c: 0.
        v0, v1 = speed(i - 1), speed(i)
        h = lambda x, y, c: (2 * t ** 3 - 3 * t * t + 1) * x + (t ** 3 - 2 * t * t + t) * n * v0(c) + (3 * t * t - 2 * t ** 3) * y + (t ** 3 - t * t) * n * v1(c)
        return tuple(h(x, y, c) for c, (x, y) in enumerate(zip(a[k], b[k]))) if isinstance(a[k], tuple) else h(a[k], b[k], None)
    def foot(f, s, start_):
        x, y, z, out, heel = start_
        for w, f0, f1, (x1, y1, o1), high in steps_:
            if w != s or f <= f0:
                continue
            if f >= f1:
                x, y, z, out, heel = x1, y1, 0., o1, 0.
            else:
                t = (f - f0) / (f1 - f0)
                e = EASE["inout"](t)
                return (lerp(x, x1, e), lerp(y, y1, e), high * sin(pi * t) ** .8, lerp(out, o1, e), 26 * sin(pi * t) * (1 - t))
        return (x, y, z, out, heel)
    def at(f):
        for i in range(1, len(poses)):
            (f0, _, a), (f1, how, b) = poses[i - 1], poses[i]
            if f <= f1:
                t = (f - f0) / (f1 - f0)
                p = {k: flow(k, i, t) if how == "flow" else blend(a[k], b[k], 1 if f == f1 else EASE[how](t)) for k in a}
                break
        if steps_:
            for s in "rl":
                p["f" + s] = foot(f, s, poses[0][2]["f" + s])
        for k, v in (also(f) if also else {}).items():
            p[k] = plus(p[k], v)
        return p
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = act
    FAULTS.clear()
    cloth, shown, turned_ = Drapery(), [], {}
    first = at(0)
    for k in range(70 if not loop else 0):
        cloth.step(solve(first), first)
    if loop:
        for k in range(last * max(1, round(90 / last))):
            p = at(k % last)
            cloth.step(solve(p), p)
    for f in range(last + 1):
        p = at(f)
        shown.append(cloth.step(solve(p), p))
    if not loop and settle:
        # The last frames run into cloth at rest, so that the next clip can begin there.
        calm, p = Drapery(), at(last)
        for k in range(70):
            end = calm.step(solve(p), p)
        n = min(12, last // 3)
        for i in range(n + 1):
            t, d = EASE["inout"](i / n), shown[last - n + i]
            for h in ([f"{c}{j}" for c in CHAINS for j in "12"] + ["braid_1", "braid_2", "braid_3", "plait_1", "plait_2", "mask", "tassel", "heart", "chain", "lamp"]):
                a, b = d[h], end[h]
                d[h] = move(a @ HEAD[h] * (1 - t) + b @ HEAD[h] * t) @ a.to_quaternion().slerp(b.to_quaternion(), t).to_matrix().to_4x4() @ move(-HEAD[h])
    for f, d in enumerate(shown):
        if loop and f == last:
            d = shown[0]
        for bone in rig.pose.bones:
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
    print("CLIP", name, last, f"{last / 30:.2f} s", "loop" if loop else "", {k: round(v, 3) for k, v in FAULTS.items() if v > .008})
    return act
