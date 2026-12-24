"""The Gleaner's movements and its export. Run by build.py once the body is there; not a script of its own."""
import bisect
# ---- a pose in numbers. Hands and feet are where they really are, in metres; the head looks where it is told, whatever the back does -----------
BASE = dict(x=0., y=0., z=0., yaw=0., tilt=0., roll=0.,                        # the hips: where, turned right, bent forward, dipped to the right
            lean=0., twist=0., side=0., look=0., nod=16., tip=0., hatp=0., hatr=0.,   # back: bent forward, turned right, right shoulder down; head: right, down, tilted
            bp=0., br=0., by=0., blow=0.,                                       # basket: tipped back, to the right, turned; the blossom in it bends back
            rx=.300, ry=.400, rz=.710, ay=-6., ap=-9., ar=12., s=.30,          # right fist; the handle points right by ay and up by ap; blade turned by ar (90: its point leads left); s: how far up the handle he holds
            px=0., py=0., pz=-1., ex=.35, ey=-.80, ez=-.50,                     # the way his right fingers point, and his right elbow
            lx=-.265, ly=.330, lz=.640, qx=0., qy=.25, qz=-1., tx=.2, ty=1., tz=.2, gx=-.45, gy=-.80, gz=-.40,   # left hand: where, fingers, thumb, elbow
            hold=0., off=.30,                                                   # the left hand on the handle, and how far up from the right
            flare=0., wind=0., wave=0., phase=0.,                               # rags: out all round, back, swaying
            fxl=0., fyl=0., fzl=0., fwl=0., fhl=0., fxr=0., fyr=0., fzr=0., fwr=0., fhr=0., knee=0.)   # feet: right, forward, up, toes turned right, heel up; knees down
ARM = {s: Chain(m_(SHO, q), m_(ELB, q), m_(WRI, q), (.3 * q, -.8, -.4)) for s, q in (("r", 1), ("l", -1))}
LEG = {s: Chain(m_(HIPJ, q), m_(KNEE, q), m_(ANK, q), (.1 * q, 1, 0)) for s, q in (("r", 1), ("l", -1))}
rot = lambda deg, axis: Matrix.Rotation(radians(deg), 4, axis)
GRIP = .085
KNEE_HIGH = .125

def fist_turn(k, a):
    """The hand's turn: fingers' roots along k, thumb along a."""
    return Matrix((k, a, k.cross(a))).transposed() @ Matrix((-Z, Y, X))
def reach(side, up, goal, a, fingers, pole):
    """An arm whose fist lands on goal with its thumb along a; the wrist bends no more than it must."""
    c = ARM[side]
    back_ = up.inverted()
    c.pole = back_.to_3x3() @ V(pole)
    e = (goal - up @ c.h).normalized()
    for _ in range(4):
        k = (e - a * e.dot(a)) + (V(fingers) - a * V(fingers).dot(a)) * .35
        k.normalize()
        one, two, wrist = c.solve(back_ @ (goal - k * GRIP))
        e = (up @ wrist - up @ (one @ c.k)).normalized()
    return up @ one, up @ two, up @ wrist, k, (up @ wrist - (goal - k * GRIP)).length

# The outermost points of the rags on each of their bones, so that no corner of them goes into the ground.
RAGS = {}
for o_ in BODY:
    name_ = {g.index: g.name for g in o_.vertex_groups}
    for v_ in o_.data.vertices:
        g_ = max(v_.groups, key=lambda g: g.weight)
        if g_.weight > .45 and name_[g_.group].split("_")[0] in ("front", "right", "left", "back"):
            RAGS.setdefault(name_[g_.group], []).append(v_.co.copy())
for b_, all_ in RAGS.items():
    ways = [V((cos(a), sin(a), h)) for a in [k * pi / 4 for k in range(8)] for h in (-1.5, -.4)]
    RAGS[b_] = list({tuple(q): q for q in [max(all_, key=lambda q: q.dot(w)) for w in ways]}.values())

def torso(p):
    P = move((p["x"], p["y"], p["z"])) @ turn(HIP, -p["yaw"], "Z") @ turn(HIP, -p["tilt"], "X") @ turn(HIP, p["roll"], "Y")
    S = P @ turn(WAIST, -p["twist"] * .45, "Z") @ turn(WAIST, -p["lean"] * .5, "X") @ turn(WAIST, p["side"] * .4, "Y")
    return P, S, S @ turn(CHEST, -p["twist"] * .55, "Z") @ turn(CHEST, -p["lean"] * .5, "X") @ turn(CHEST, p["side"] * .6, "Y")
def solve(p):
    d = {"root": Matrix()}
    d["pelvis"], d["spine"], d["chest"] = P, S, C = torso(p)
    face = (rot(-p["look"], "Z") @ rot(-p["nod"], "X") @ rot(p["tip"], "Y")).to_quaternion()
    d["neck"] = move(C @ NECK) @ C.to_quaternion().slerp(face, .5).to_matrix().to_4x4() @ move(-NECK)
    d["Head"] = move(d["neck"] @ SKULL) @ face.to_matrix().to_4x4() @ move(-SKULL)
    d["hat"] = d["Head"] @ turn(HEAD["hat"], p["hatp"], "X") @ turn(HEAD["hat"], p["hatr"], "Y")
    # It hangs from the straps, so it only half follows when he bends.
    d["basket"] = K = C @ turn(HINGE, p["bp"] + .55 * (p["tilt"] + p["lean"]), "X") @ turn(HINGE, p["br"] - .35 * (p["side"] + p["roll"]), "Y") @ turn(HINGE, -p["by"], "Z")
    d["blossom"], d["strap"] = K @ turn(HEAD["blossom"], p["blow"], "X"), K
    for i in range(5):
        d[f"pear_{i}"] = K
    # The hook leads; the hand goes round it wherever it is.
    fist = V((p["rx"], p["ry"], p["rz"]))
    way = rot(-p["ay"], "Z") @ rot(p["ap"], "X") @ rot(p["ar"], "Y")
    a = (way @ Y).normalized()
    one, two, wrist, k, short = reach("r", C, fist, a, (p["px"], p["py"], p["pz"]), (p["ex"], p["ey"], p["ez"]))
    fault("right hand short", short)
    d["arm_r"], d["fore_r"] = one, two
    d["hand_r"] = move(wrist) @ fist_turn(k, a).to_4x4() @ move(-WRI)
    d["hook"] = H = move(wrist + k * GRIP) @ way @ move(-(FIST + Y * p["s"]))
    held, free = H @ (FIST + Y * (p["s"] + p["off"])), V((p["lx"], p["ly"], p["lz"]))
    thumb = V((p["tx"], p["ty"], p["tz"])).normalized().lerp(a, p["hold"]).normalized()
    fingers = V((p["qx"], p["qy"], p["qz"]))
    fingers = (fingers - thumb * fingers.dot(thumb)).normalized()
    one, two, wrist, k, short = reach("l", C, free.lerp(held, p["hold"]), thumb, fingers * (1 + 2 * (1 - p["hold"])), (p["gx"], p["gy"], p["gz"]))
    fault("left hand short", short)
    d["arm_l"], d["fore_l"] = one, two
    d["hand_l"] = move(wrist) @ fist_turn(k, thumb).to_4x4() @ move(-m_(WRI, -1))
    thigh = {}
    for s, q in (("r", 1), ("l", -1)):
        t = rot(-p["fw" + s], "Z") @ rot(-p["fh" + s], "X")
        ball_ = m_(BALL, q) + V((p["fx" + s], p["fy" + s], p["fz" + s]))
        ankle = ball_ + t @ (m_(ANK, q) - m_(BALL, q))
        c, inv = LEG[s], P.inverted()
        w = radians(p["fw" + s] * .6 + p["yaw"] * .3)
        def bent(k):
            c.pole = inv.to_3x3() @ V((sin(w) + .12 * q, cos(w), -k))
            found = c.solve(inv @ ankle)
            return found, (P @ found[0] @ m_(KNEE, q)).z
        (one, two, end), high = bent(p["knee"])
        if high < KNEE_HIGH:
            # Kneeling, the knee lies on the ground, it doesn't go into it.
            lo, hi = -2.5, p["knee"]
            for _ in range(14):
                mid = (lo + hi) / 2
                lo, hi = (lo, mid) if bent(mid)[1] < KNEE_HIGH else (mid, hi)
            one, two, end = bent(lo)[0]
        fault("foot off its mark", (P @ end - ankle).length)
        d["thigh_" + s], d["calf_" + s] = P @ one, P @ two
        d["foot_" + s] = move(P @ end) @ t @ move(-m_(ANK, q))
        d["toe_" + s] = d["foot_" + s] @ turn(m_(BALL, q), max(0, p["fh" + s]), "X")
        v = P @ one @ m_(KNEE, q) - P @ m_(HIPJ, q)
        thigh[s] = math.degrees(math.atan2(v.y, max(.02, -v.z))) - 33
    heading = rot(-p["yaw"], "Z").to_quaternion().slerp(P.to_quaternion(), .35).to_matrix().to_4x4()
    for i, (n, (at, o, segs)) in enumerate(CHAINS.items()):
        axis, lift, stream = o.cross(Z), p["flare"], p["wind"]
        if n == "front":
            lift, stream = lift + .55 * max(0, max(thigh.values())), stream * .20
        elif n in ("right", "left"):
            stream = stream * .75 - .30 * thigh[n[0]]
        tip, all_ = P @ at, 0.
        for k, l in enumerate(segs):
            b = f"{n}_{k}"
            sway = p["wave"] * sin(radians(p["phase"]) - k * 1.15 + i * 1.9) * (k + 1) / len(segs)
            all_ += lift * (.6, .5, .35)[k] + sway
            whole = lambda more: heading @ rot(stream * (.55 + .30 * k), -X) @ rot(all_ + more, axis)
            def end(more):
                turned = whole(more)
                return min(tip.z + (turned @ (q - HEAD[b])).z for q in RAGS[b])
            more, floor_ = 0., .012 + .006 * (i % 3)
            if end(0) < floor_:
                # A rag lies on the ground, it doesn't go into it.
                lo, hi = 0., 150.
                for _ in range(14):
                    mid = (lo + hi) / 2
                    lo, hi = (mid, hi) if end(mid) < floor_ else (lo, mid)
                more = hi
            all_ += more
            d[b] = move(tip) @ whole(0) @ move(-HEAD[b])
            tip = d[b] @ TAIL[b]
    return d

# ---- from pose to pose: smooth through every key, never past it --------------------------------------------------------------------------------------
def keyed(*keys, loop=False):
    """keys: (frame, changes); values carry over. free: the left hand seen from its shoulder, in place of lx, ly, lz. A value that turns round at a key comes to rest there; the rest flows through."""
    frames, poses, now = [], [], dict(BASE)
    for f, changes in keys:
        changes = dict(changes)
        free = changes.pop("free", None)
        assert set(changes) <= set(BASE), set(changes) - set(BASE)
        now = {**now, **changes}
        if free:
            now["lx"], now["ly"], now["lz"] = torso(now)[2] @ m_(SHO, -1) + V(free)
        frames.append(f)
        poses.append(now)
    curves = {}
    for name in BASE:
        y = [p[name] for p in poses]
        h = [b - a for a, b in zip(frames, frames[1:])]
        m = [(b - a) / q for a, b, q in zip(y, y[1:], h)]
        between = lambda m0, m1, h0, h1: 0. if m0 * m1 <= 0 else (3 * (h0 + h1)) / ((2 * h1 + h0) / m0 + (h1 + 2 * h0) / m1)
        ends = between(m[-1], m[0], h[-1], h[0]) if loop else 0.
        curves[name] = y, [ends] + [between(a, b, p, q) for a, b, p, q in zip(m, m[1:], h, h[1:])] + [ends]
    def at(f):
        i = min(max(bisect.bisect_right(frames, f) - 1, 0), len(frames) - 2)
        h = frames[i + 1] - frames[i]
        t = clamp((f - frames[i]) / h)
        a, b, c, e = (1 + 2 * t) * (1 - t) ** 2, t * (1 - t) ** 2 * h, t * t * (3 - 2 * t), t * t * (t - 1) * h
        return {n: a * y[i] + b * g[i] + c * y[i + 1] + e * g[i + 1] for n, (y, g) in curves.items()}
    return at
def plus(at, more):
    """Small motions laid over the keys."""
    def f_(f):
        p = at(f)
        for k, v in more(f).items():
            p[k] += v
        return p
    return f_

STAND_ = {"l": (-.03, .185, -6.), "r": (.045, -.215, 24.)}                      # his feet when he stands: right, forward, toes turned right
def footed(at, l=(), r=(), lift=.055, start=STAND_):
    """Feet that stand stay where they are; they only get anywhere by a step: (from frame, to frame, right, forward, turned)."""
    def f_(f):
        p = at(f)
        for s, way in (("l", l), ("r", r)):
            now, high = start[s], 0.
            for f0, f1, *there in way:
                t = clamp((f - f0) / (f1 - f0))
                e = t * t * (3 - 2 * t)
                now = tuple(lerp(a, b, e) for a, b in zip(now, there))
                high = max(high, lift * sin(pi * t))
            p["fx" + s], p["fy" + s], p["fw" + s], p["fz" + s] = *now, high
        return p
    return f_
HOME = lambda f0, f1, s: (f0, f1, *STAND_[s])

# ---- the stances -----------------------------------------------------------------------------------------------------------------------------------------
READY = dict(BASE, z=-.045, yaw=5., lean=5., twist=-3., nod=5., fxl=-.03, fyl=.185, fwl=-6., fxr=.045, fyr=-.215, fwr=24.)
# As the picture has him: a deep lunge, the arm straight down to the hook.
PICTURE = dict(READY, x=.02, y=.04, z=-.335, yaw=6., tilt=8., lean=24., twist=-16., side=5., nod=25., look=8., bp=8., rx=.330, ry=.720, rz=.440, ay=4., ap=-14., ar=14., s=.96, lx=-.300, ly=.470, lz=.480,
               fxl=-.10, fyl=.52, fwl=0., fxr=.36, fyr=-.72, fwr=66., wind=66., flare=8., wave=10., phase=40., blow=8.)
CLIPS_ = {}
# Idle: he bends, takes something up from the ground with his left hand, and looks at it.
pick = keyed((0, READY), (12, dict(lean=8., nod=22., look=-8., lx=-.250, ly=.420, lz=.520)),
             (22, dict(z=-.235, tilt=9., lean=31., side=-10., nod=34., look=-14., lx=-.235, ly=.590, lz=.205, qy=.35, bp=-2., rx=.330, rz=.640, ry=.480, s=.02, ex=1., ey=-.35, ez=.15)), (28, dict(z=-.240, lean=32., ly=.565, lz=.190)),
             (40, dict(z=-.060, tilt=0., lean=8., side=0., nod=20., look=-12., lx=-.170, ly=.430, lz=.780, qx=.35, qy=.60, qz=-.75, rx=.300, rz=.708, ry=.405, s=.26, ex=.35, ey=-.80, ez=-.50, bp=2.)), (48, dict(lean=6., nod=17., look=-6., lx=-.195, ly=.400, lz=.760)), (60, dict(READY)), loop=True)
idle = plus(pick, lambda f: {"wave": 7., "phase": 6. * f, "blow": 3 * sin(radians(6 * f)), "z": .006 * sin(radians(12 * f)), "ap": .8 * sin(radians(6 * f)), "hatp": .8 * sin(radians(6 * f + 90)), "wind": 5 + 4 * sin(radians(6 * f))})
CLIPS_["Idle"] = (60, idle, None)

# Walk: the left leg carries him, the right one is dragged after. In place; it fits ground passing at WALK_SPEED.
WALK, WALK_SPEED = 32, 1.15
def walk(f):
    p = dict(READY, yaw=0., twist=0., fxl=-.02, fxr=.02)
    for s, late, stand, lift, curl, mid in (("l", 0, 20, .105, 34, .02), ("r", 17, 18, .040, 46, -.06)):
        t = (f - late) % WALK
        go = WALK_SPEED / 30 * stand
        u = max(0, (t - stand) / (WALK - stand))
        e = u * u * (3 - 2 * u)
        # In the air the foot first keeps the speed of the ground, then overtakes it.
        p["fy" + s] = mid + (go / 2 - WALK_SPEED / 30 * t if t <= stand else lerp(-go / 2, go / 2, e) - WALK_SPEED / 30 * (WALK - stand) * u * (1 - u) * (1 - 2 * u))
        p["fz" + s] = lift * sin(pi * u) ** 1.2
        p["fh" + s] = curl * max(0, ramp(t, stand * .62, stand)) ** 1.5 if t <= stand else curl * (1 - min(1, u * 1.5)) ** 1.5 - 10 * sin(pi * clamp((u - .55) / .45)) * (s == "l")
        p["fw" + s] = -6 if s == "l" else 20
    a = 2 * pi * f / WALK
    # He dips when the bad leg has the weight.
    p.update(z=-.085 + .020 * cos(2 * a - 1.1) + .024 * sin(a - .55), x=-.022 * sin(a + .35), roll=-3.2 * sin(a + .1), yaw=-5 * cos(a - .3), tilt=3., lean=9. + 2.5 * sin(2 * a - .8), twist=8 * cos(a - .3), side=4.5 * sin(a - .2), nod=17 + 3 * sin(2 * a - 1.6), tip=-3 * sin(a),
             rx=.310, ry=.420 + .035 * cos(a - .2), rz=.690 + .018 * sin(2 * a), ay=-4 + 7 * sin(a - .7), ap=-8.5 + 1.2 * sin(2 * a - .5), ar=16., s=.26, lx=-.300, ly=.300 - .100 * cos(a - .2), lz=.610 + .02 * sin(2 * a),
             bp=2.2 * sin(2 * a - 1.9), br=4.5 * sin(a - .9), blow=5 * sin(2 * a - 2.4) + 3, hatp=1.2 * sin(2 * a - 2.2), wind=15 + 4 * sin(2 * a), wave=9., phase=2 * 360 * f / WALK, flare=2.)
    return p
CLIPS_["Walk"] = (WALK, walk, None)

# Appear: a hat, a basket and a heap of rags on the ground; then the heap gets up.
LOW = dict(READY, y=-.060, z=-.450, tilt=10., lean=32., twist=-4., nod=52., look=-6., rx=.340, ry=.560, rz=.170, ay=-16., ap=-1., ar=88., s=.30, lx=-.170, ly=.580, lz=.120, qy=.3, fhr=38., flare=14., bp=-6.)
appear = footed(plus(keyed((0, dict(LOW, z=-.460, nod=58.)), (6, dict(LOW, lx=-.190, ly=.620, lz=.105)), (11, dict(LOW, lx=-.160, ly=.530, lz=.170, nod=48.)), (16, dict(LOW, z=-.430, nod=40., lz=.200, rz=.220)),
                    (24, dict(LOW, y=-.020, z=-.170, tilt=6., lean=20., nod=28., bp=5., flare=4., rx=.320, ry=.460, rz=.600, ap=-5., ar=40., s=.32, lx=-.230, ly=.460, lz=.480, fhr=10., br=3.)),
                    (30, dict(READY, z=-.030, lean=2., nod=-1., bp=-3., flare=0., br=-2.)), (36, dict(READY, br=0., bp=0.))), lambda f: {"phase": 7. * f, "wave": 5. - 5 * f / 36, "blow": 6 * sin(f * .45) * (1 - f / 36)}),
                l=[HOME(15, 22, "l")], r=[HOME(21, 28, "r")], start={"l": (-.03, .060, -12.), "r": (.045, -.120, 20.)})
CLIPS_["Appear"] = (36, appear, None)

# Sweep: the hook goes out to his right and far behind him, he winds up low over his right leg, and mows from right to left.
WOUND = dict(READY, x=.060, y=-.110, z=-.265, yaw=26., tilt=4., lean=22., twist=42., side=13., look=0., nod=8., rx=.580, ry=-.170, rz=.540, ay=146., ap=-10., ar=82., s=-.13, ex=.4, ey=-.6, ez=.3, lx=-.040, ly=.620, lz=.760, qx=.1, qy=1., qz=-.3, tx=.6, ty=.0, tz=.8, gx=-.9, gy=-.3, gz=-.3,
             by=-8., br=5., bp=4., flare=5., wind=-8.)
sweep = footed(keyed((0, READY), (8, dict(READY, x=.020, y=-.020, z=-.110, yaw=14., twist=16., lean=10., rx=.570, ry=.250, rz=.670, ay=62., ap=-10., ar=60., s=-.06, lx=-.170, ly=.480, lz=.700, by=4., look=0.)),
              (16, dict(WOUND, z=-.225, twist=34.)), (22, dict(WOUND, z=-.285, twist=46., yaw=29., ay=154., y=-.125, ry=-.195)),
              (24, dict(y=.060, z=-.275, yaw=10., tilt=7., twist=20., lean=26., side=8., rx=.720, ry=.480, rz=.500, ay=72., ap=-11., ar=88., s=-.17, ex=.8, ey=-.3, ez=.2, free=(-.30, .26, -.24), gx=-.75, gy=-.45, gz=-.30, qy=.6, qz=-.6, look=0., nod=9., by=0., wind=0.)),
              (26, dict(y=.190, z=-.275, yaw=-6., tilt=10., twist=-14., lean=31., side=5., rx=.262, ry=1.030, rz=.475, ay=6., ap=-10., ar=90., free=(-.42, -.08, -.25), gx=-.10, gy=-.95, gz=-.10, qx=-.3, qy=0., qz=-.9, by=10., bp=-3., wind=16., flare=9.)),
              (28, dict(y=.190, z=-.265, yaw=-16., twist=-36., lean=29., side=0., rx=-.290, ry=.960, rz=.500, ay=-62., ap=-10., ar=92., ex=.9, ey=.1, ez=-.1, free=(-.36, -.27, -.24), gx=-.35, gy=-.60, gz=.65, by=16., br=-6., wind=24.)),
              (33, dict(y=.130, z=-.235, yaw=-22., twist=-48., lean=24., rx=-.450, ry=.620, rz=.610, ay=-116., ap=-10., ar=88., free=(-.32, -.30, -.25), by=6., br=-9., wind=14., look=0., nod=10.)),
              (42, dict(READY, y=.050, z=-.125, yaw=-8., twist=-14., lean=12., rx=.050, ry=.640, rz=.690, ay=-42., ap=-11., ar=50., s=.08, lx=-.370, ly=.170, lz=.680, by=-4., br=3., wind=2., nod=8.)), (48, dict(READY, lean=8., z=-.065, rx=.280, ry=.470, s=.12, ay=-10.)), (54, dict(READY))),
              l=[(1, 8, -.05, .42, -4.), HOME(36, 43, "l")], r=[(8, 15, .09, -.36, 46.), HOME(43, 51, "r")])
CLIPS_["Sweep"] = (54, sweep, None)

# SweepBack: both hands carry it across to his left; the same stroke from the other end.
CROSSED = dict(READY, x=-.050, y=-.080, z=-.265, yaw=-22., tilt=4., lean=22., twist=-48., side=-9., look=0., nod=8., rx=-.360, ry=.370, rz=.665, ay=-140., ap=-13., ar=-82., s=-.13, ex=.7, ey=.5, ez=.1, hold=1., off=.24, gx=-.8, gy=-.5, gz=.2,
               by=10., br=-5., bp=4., flare=5., wind=-8.)
back_ = footed(keyed((0, READY), (8, dict(READY, x=-.020, y=-.020, z=-.110, yaw=-10., twist=-16., lean=13., rx=.080, ry=.500, rz=.670, ay=-62., ap=-10., ar=-40., s=.02, hold=.75, off=.20, ex=.6, ey=.1, ez=-.4, by=-4., look=0.)),
              (16, dict(CROSSED, z=-.225, twist=-42.)), (22, dict(CROSSED, z=-.285, twist=-52., yaw=-25., ay=-148., y=-.095, rx=-.385, ry=.335)),
              (24, dict(y=.060, z=-.275, yaw=-12., tilt=7., twist=-34., lean=27., side=-3., rx=-.280, ry=.880, rz=.500, ay=-72., ap=-11., ar=-88., s=-.17, ex=.8, ey=.1, ez=.0, hold=.25, free=(-.18, .36, -.27), gx=-.80, gy=-.40, gz=.10, qy=.3, qz=-.8, look=0., nod=9., by=0., wind=0.)),
              (26, dict(y=.190, z=-.275, yaw=-2., tilt=10., twist=-12., lean=31., side=4., rx=.270, ry=1.030, rz=.475, ay=-2., ap=-10., ar=-90., hold=0., free=(-.37, .18, -.27), gx=-.60, gy=-.70, gz=.0, by=-10., bp=-3., wind=16., flare=9.)),
              (28, dict(y=.160, z=-.265, yaw=12., twist=14., lean=28., side=8., rx=.640, ry=.640, rz=.505, ay=64., ap=-11., ar=-92., ex=.8, ey=-.4, ez=.2, free=(-.42, .03, -.26), gx=-.30, gy=-.90, gz=.0, by=-16., br=6., wind=24.)),
              (33, dict(y=.080, z=-.235, yaw=22., twist=38., lean=22., rx=.680, ry=.110, rz=.570, ay=120., ap=-10., ar=-88., free=(-.33, .10, -.36), by=-6., br=9., wind=14., look=0., nod=10.)),
              (42, dict(READY, y=.030, z=-.125, yaw=12., twist=14., lean=12., rx=.440, ry=.330, rz=.670, ay=44., ap=-11., ar=-30., s=.08, lx=-.270, ly=.430, lz=.680, by=4., br=-3., wind=2., nod=8.)), (48, dict(READY, lean=8., z=-.065, rx=.340, ry=.400, s=.24, ay=8., ar=0.)), (54, dict(READY))),
              l=[(1, 8, -.05, .42, -14.), HOME(36, 43, "l")], r=[(8, 15, .09, -.34, 26.), HOME(43, 51, "r")])
CLIPS_["SweepBack"] = (54, back_, None)

# Pull: he rears up with the hook over his shoulder, reaches out over the ground, sets the point down, and hauls it in with both hands.
REARED = dict(READY, y=-.130, z=-.100, yaw=16., tilt=-14., lean=-22., twist=26., side=4., look=0., nod=2., rx=.560, ry=.010, rz=1.230, ay=150., ap=52., ar=0., s=.00, px=0., py=.5, pz=.6, ex=.8, ey=-.5, ez=-.4, hold=0., lx=-.230, ly=.480, lz=.980, gx=-.90, gy=-.35, gz=-.10, qx=0., qy=1., qz=.1, tx=.3, ty=0., tz=1., bp=-7., flare=3., wind=-10.)
OUT = dict(READY, y=.240, z=-.265, yaw=-12., tilt=11., lean=34., twist=-18., side=4., look=0., nod=8., rx=.215, ry=1.130, rz=.545, ay=-2., ap=-5., ar=0., s=-.17, ex=.6, ey=-.5, ez=.3, free=(-.36, -.22, -.28), gx=-.35, gy=-.60, gz=.65, qx=-.4, qy=-.3, qz=-.8, fhr=16., bp=-6., wind=26., flare=7.)
HAULED = dict(READY, y=-.130, z=-.225, yaw=14., tilt=0., lean=6., twist=20., side=4., look=0., nod=9., rx=.330, ry=.060, rz=.610, ay=-3., ap=-8., ar=0., s=.10, ex=.5, ey=-.8, ez=.1, hold=1., off=.26, bp=6., wind=-14., flare=5.)
pull = footed(keyed((0, READY), (8, dict(READY, y=-.030, z=-.090, yaw=8., lean=-4., twist=10., rx=.500, ry=.280, rz=.900, ay=40., ap=36., ar=10., s=.02, py=.3, pz=-.4, lx=-.220, ly=.470, lz=.820, wind=0.)),
             (16, dict(REARED, ay=128., ap=74.)), (22, dict(REARED, y=-.150, lean=-25., ap=64.)),
             (25, dict(y=.050, z=-.160, yaw=0., tilt=0., lean=10., twist=4., rx=.560, ry=.560, rz=1.080, ay=40., ap=52., s=-.08, py=.8, pz=.1, free=(-.40, .16, -.26), gx=-.45, gy=-.85, gz=-.10, bp=0., wind=8.)),
             (28, dict(OUT, ap=-1., rz=.590, fhr=12.)), (31, OUT), (33, dict(OUT, y=.220, ry=1.090, lean=33., hold=0., free=(-.40, .02, -.32), gx=-.45, gy=-.85, gz=-.05)),
             (36, dict(OUT, y=.070, z=-.250, yaw=2., tilt=5., lean=20., twist=0., rx=.290, ry=.600, rz=.575, ap=-7., s=.00, hold=.6, off=.18, free=(.02, .36, -.32), gx=-.70, gy=-.65, gz=-.25, wind=8., bp=0., fhr=6.)), (40, HAULED), (43, dict(HAULED, y=-.150, twist=23., s=.13)),
             (52, dict(READY, y=-.030, z=-.095, lean=6., twist=4., rx=.350, ry=.340, rz=.690, s=.12, ap=-9.5)), (60, READY)),
             l=[(1, 8, -.04, .30, -2.), (22, 27, -.04, .50, -2.), HOME(43, 50, "l")], r=[(8, 15, .08, -.34, 40.), HOME(50, 57, "r")])
CLIPS_["Pull"] = (60, pull, None)
# Hit: a jolt he folds round.
hit = plus(keyed((0, READY), (2, dict(READY, y=-.075, z=-.040, lean=-9., nod=-4., twist=6., tip=8., hatp=5., bp=-9., rx=.330, ry=.430, rz=.790, lx=-.330, ly=.330, lz=.800, flare=10., wind=-20., blow=-10.)),
                 (6, dict(READY, y=-.030, z=-.090, lean=15., nod=27., tip=-3., hatp=-3., bp=8., wind=10., blow=8.)), (10, dict(READY, z=-.055, lean=7., bp=-2., hatp=1.)), (14, READY)), lambda f: {"wave": 5 * sin(pi * f / 14), "phase": 30. * f})
CLIPS_["Hit"] = (14, hit, None)

# Spill: struck in the basket. It pitches over his shoulders, the fruit goes, he stumbles after it and has to find his feet again.
DOWN = dict(READY, y=.100, z=-.390, tilt=12., lean=24., twist=-10., side=-5., nod=30., look=-10., rx=.420, ry=.700, rz=.330, ay=12., ap=4., ar=86., s=.02, ex=1., ey=-.35, ez=.15, lx=-.240, ly=.720, lz=.115, qx=0., qy=.9, qz=-.35, tx=1., ty=.2, tz=0., fxl=-.05, fyl=.430, fxr=.060, fyr=-.300, fhr=52., fwr=12., knee=.5, bp=-14., flare=8.)
spill = footed(plus(keyed((0, READY), (3, dict(READY, y=.080, z=-.060, tilt=6., lean=20., nod=16., hatp=-14., bp=-46., br=8., blow=-26., rx=.450, ry=.560, rz=.860, ay=6., ap=2., ar=40., s=.04, ex=1., ey=-.35, ez=.15, lx=-.360, ly=.520, lz=.980, qy=1., qz=-.2, wind=-24., flare=14.)),
                   (8, dict(DOWN, y=.130, z=-.200, tilt=12., lean=30., bp=-58., br=-6., blow=-34., lz=.340, ly=.740, rz=.500, ry=.740, fhr=30., wind=30., hatp=-18., nod=26.)), (14, dict(DOWN, z=-.420, bp=-34., br=9., blow=10., hatp=4., nod=38.)), (18, dict(DOWN, bp=-22., br=-5., blow=-6.)),
                   (27, dict(DOWN, z=-.375, lean=18., nod=20., look=-26., tip=-8., bp=-9., br=3., lx=-.330, ly=.640, lz=.150)), (36, dict(DOWN, z=-.370, lean=18., nod=24., look=20., tip=6., bp=-8., br=0., rx=.430, lx=-.200, ly=.700, lz=.130)),
                   (46, dict(READY, y=.050, z=-.200, tilt=5., lean=22., nod=28., look=0., rx=.430, ry=.540, rz=.600, ap=-4., ay=0., ar=40., s=.04, fhr=14., lx=-.260, ly=.480, lz=.440, bp=7.)), (53, dict(READY, z=-.030, lean=1., nod=2., bp=-4.)), (60, READY)),
             lambda f: {"wave": 6 * sin(pi * f / 60), "phase": 11. * f}), l=[(1, 6, -.05, .43, -4.), HOME(44, 50, "l")], r=[(5, 11, .06, -.24, 12.), HOME(50, 57, "r")])
def tumble(start, v, floor_=.078, spin=520):
    """Thrown at v from start, it bounces twice, rolls a little and lies. Gives place and turn after t seconds."""
    x, y, z = start
    path, vz, t0 = [], v[2], 0.
    for bounce in range(3):
        land = (vz + math.sqrt(max(0, vz * vz + 2 * 9.81 * (z - floor_)))) / 9.81
        path.append((t0, land, z, vz, .62 ** bounce))
        t0, z, vz = t0 + land, floor_, (vz - 9.81 * land) * -.36
    def at(t):
        gone, high = 0., floor_
        for t1, long, z0, v0, k in path:
            u = clamp(t - t1, 0, long)
            gone += u * k
            if t1 <= t < t1 + long:
                high = z0 + v0 * u - 4.905 * u * u
        gone += .62 ** 3 * .30 * (1 - math.exp(-max(0, t - t0) / .30))
        return V((x + v[0] * gone, y + v[1] * gone, high)), spin * gone
    return at
# Each pear's outline from its middle, so that it lies on its side and doesn't go into the ground.
OUTLINE = {}
for o_ in BODY:
    name_ = {g.index: g.name for g in o_.vertex_groups}
    for v_ in o_.data.vertices:
        b_ = name_[max(v_.groups, key=lambda g: g.weight).group]
        if b_.startswith("pear_"):
            OUTLINE.setdefault(b_, []).append(v_.co - PEARS[int(b_[-1])])
AIM_ = [(.75, 1.65, 2.7), (-.95, 1.35, 3.0), (.10, 2.35, 2.3), (1.35, .55, 2.5), (-1.45, .35, 2.3)]
def spilled(at, first, gone=None, home=None, aim=AIM_):
    """The five loose pears leave one after the other. Gone: when they fade where they lie; home: when they are back in the basket."""
    flights = []
    for i in range(5):
        f0 = first + (0, 1, 1, 2, 3)[i]
        flights.append((f0, tumble(solve(at(f0))["basket"] @ PEARS[i], aim[i])))
    def post(f, d):
        for i, (f0, fly) in enumerate(flights):
            if f <= f0:
                continue
            axis = V((-aim[i][1], aim[i][0], .3 * (i - 2))).normalized()
            if home is not None and f >= home:
                size = clamp((f - home - i * .5) / 6)
                d[f"pear_{i}"] = d["basket"] @ move(PEARS[i]) @ Matrix.Scale(max(.002, size * size * (3 - 2 * size)), 4) @ move(-PEARS[i])
                continue
            place, turned_ = fly((f - f0) / 30)
            size = 1. if gone is None else 1 - clamp((f - gone - i * .7) / 5)
            whole = Matrix.Rotation(radians(turned_), 4, axis) @ Matrix.Scale(max(.002, size), 4)
            place.z = max(place.z, .004 - min((whole @ q).z for q in OUTLINE[f"pear_{i}"]))
            d[f"pear_{i}"] = move(place) @ whole @ move(-PEARS[i])
        return d
    return post
CLIPS_["Spill"] = (60, spill, spilled(spill, 3, gone=38, home=48))

# Fall: his knees go, his hands open, and what he carried comes off him piece by piece.
KNEEL = dict(READY, y=.010, z=-.400, tilt=2., lean=14., nod=30., twist=6., rx=.430, ry=.440, rz=.560, ay=-4., ap=-6., ar=70., s=-.10, ex=1., ey=-.35, ez=.15, lx=-.320, ly=.280, lz=.500, fxl=-.03, fyl=-.360, fhl=78., fwl=-6., fxr=.030, fyr=-.420, fhr=78., fwr=8., knee=1.4, flare=12., bp=4.)
fall = footed(plus(keyed((0, READY), (4, dict(READY, y=-.060, z=-.030, lean=-12., nod=-12., tip=8., hatp=8., rx=.380, ry=.420, rz=.860, ap=4., lx=-.360, ly=.300, lz=.860, bp=-8., flare=12.)),
                  (9, dict(READY, y=-.010, z=-.180, lean=6., nod=14., tip=0., bp=8., rx=.430, ry=.430, rz=.660, ap=-6., ar=40., s=.0, fyl=-.120, fzl=.060, fhl=40., fyr=-.330, fhr=52., fzr=.0, knee=.8, lx=-.350, ly=.280, lz=.650)),
                  (14, dict(KNEEL, z=-.425, bp=14.)), (18, dict(KNEEL, bp=0.)), (28, dict(KNEEL, y=.030, z=-.470, tilt=10., lean=34., nod=58., rx=.420, ry=.480, rz=.300, lx=-.300, ly=.400, lz=.260, bp=-6.)), (40, dict(KNEEL, y=.040, z=-.500, tilt=14., lean=44., nod=74., tip=-10., rx=.420, ry=.520, rz=.190, ap=0., ar=88., lx=-.290, ly=.470, lz=.130, bp=-10., flare=18.))),
            lambda f: {"wave": 6. * min(1, f / 6), "phase": 14. * f}), l=[(5, 11, -.03, -.36, -6.)], r=[(8, 13, .03, -.42, 8.)], lift=.03)
# To both sides: the hat will lie in front of him and the basket behind.
loose_pears = spilled(fall, 14, aim=[(.95, .50, 1.9), (-1.25, .85, 2.1), (-1.50, .25, 1.8), (1.20, -.20, 2.0), (-1.30, 1.45, 1.9)])
def undone(f, d):
    """From the twentieth frame on, hook, pears, basket and hat leave him, each in its own time."""
    d = loose_pears(f, d)
    def drop(bone, f0, f1, place, turned_, how=2.):
        """To lie at place (of the bone's head) with that turn, from f0 to f1."""
        t = clamp((f - f0) / (f1 - f0))
        if t <= 0:
            return
        now, then = d[bone], move(place) @ turned_ @ move(-HEAD[bone])
        a, b = now @ HEAD[bone], V(place)
        c = V((lerp(a.x, b.x, t), lerp(a.y, b.y, t), lerp(a.z, b.z, t ** how)))
        q = now.to_quaternion().slerp(then.to_quaternion(), t)
        d[bone] = move(c) @ q.to_matrix().to_4x4() @ move(-HEAD[bone])
    drop("hook", 19, 27, (.560, .560, .045), rot(-22, "Z") @ rot(88, "Y"))
    # The straps stay on his shoulders and hang down his back.
    s = clamp((f - 24) / 9)
    d["strap"] = d["chest"] @ turn(trunk(5.2, 90), 62 * s * s * (3 - 2 * s), "X") @ d["chest"].inverted() @ d["strap"]
    drop("basket", 25, 37, (-.330, -.330, .275), rot(24, "Z") @ rot(-86, "Y") @ rot(12, "X"))
    d["blossom"] = d["basket"]
    for i in range(5):
        if f <= 14 + (0, 1, 1, 2, 3)[i]:
            d[f"pear_{i}"] = d["basket"]
    drop("hat", 28, 38, (-.100, .800, .090), rot(14, "Z") @ rot(-6, "X") @ rot(5, "Y"))
    return d
CLIPS_["Fall"] = (40, fall, undone)

def pose_of(name):
    frames, at, post = CLIPS_[name]
    return lambda f: post(f, solve(at(f))) if post else solve(at(f))
ORDER = ("Idle", "Walk", "Appear", "Sweep", "SweepBack", "Pull", "Hit", "Spill", "Fall")
CLIPS = [clip(n, CLIPS_[n][0], pose_of(n), sized=[f"pear_{i}" for i in range(5)]) for n in ORDER]

# ---- where the hook is ---------------------------------------------------------------------------------------------------------------------------------------------
HITS = {"Sweep": (24, 28), "SweepBack": (24, 28), "Pull": (33, 40)}
def blade(name, f):
    m = pose_of(name)(f)["hook"]
    pts = [m @ blade_at(i) for i in range(len(CURVE))]
    return {"tip": m @ TIP, "belly": m @ BELLY, "socket": m @ on(SOCKET), "reach": max(math.hypot(p.x, p.y) for p in pts), "low": min(p.z for p in pts), "high": max(p.z for p in pts)}
r3 = lambda v: [round(x, 3) for x in v] if hasattr(v, "__len__") else round(v, 3)
contact = {"note": "Frames count from 0 at 30 a second; in the .blend and the .fbx the first pose lies on frame 1. Metres in Blender's axes: x to its right, y forward, z up, from the point it stands on.",
           "strikes_with": {"mesh": "GleanerHook", "bone": "hook", "part": "the red blade; tip and belly below"},
           "weak_spot": {"bone": "basket", "centre_at_rest": r3(in_basket(0, 0, TALL * .55)), "radius": .27, "height": TALL, "side": "behind; its loose fruit are the bones pear_0 to pear_4"},
           "walk": {"clip": "Walk", "fits_ground_speed": WALK_SPEED, "loop_frames": WALK}, "clips": {}}
for n in ORDER:
    entry = {"frames": CLIPS_[n][0], "loop": n in ("Idle", "Walk")}
    if n in HITS:
        a, b = HITS[n]
        rows = [(f, blade(n, f)) for f in range(a, b + 1)]
        entry.update(contact_frames=[a, b], contact_seconds=[round(a / 30, 3), round(b / 30, 3)], reach=[r3(min(r["reach"] for _, r in rows)), r3(max(r["reach"] for _, r in rows))], height=[r3(min(r["low"] for _, r in rows)), r3(max(r["high"] for _, r in rows))],
                     path=[{"frame": f, "tip": r3(r["tip"]), "belly": r3(r["belly"]), "socket": r3(r["socket"]), "reach": r3(r["reach"]), "low": r3(r["low"]), "high": r3(r["high"])} for f, r in rows])
        print("REACH", n, [(f, r3(r["reach"]), r3(r["low"]), r3(r["high"])) for f, r in rows])
    contact["clips"][n] = entry
contact["clips"]["Spill"]["pears"] = {"leave_basket": 3, "lie_still_by": 34, "fade_where_they_lie": [38, 46], "back_in_basket": [48, 56]}
contact["clips"]["Fall"]["comes_apart"] = {"pears": 14, "hook": 19, "basket": 25, "hat": 28}
body, hook = finish(ROOT, "Gleaner", rig, "GleanerBody", "GleanerHook", "hook", actions=CLIPS, write=not TRIAL)
if not TRIAL:
    (ROOT / "contact.json").write_text(json.dumps(contact, indent=1) + "\n", encoding="utf-8")
