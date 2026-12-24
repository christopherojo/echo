"""The Belfry Stag's movements and its export. Run by build.py once the body is there; not a script of its own."""
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0., arch=0., bend=0.,       # the body (pitch: nose up); rump bent down, aside
            neck=0., arc=0., nyaw=0., head=0., hyaw=0., hroll=0.,                # neck and head: down, right, tipped right; arc bends the neck forward first
            tail=0., twag=0., splay=0., ring=0., clock=0.,                       # ring: how far its bells swing, clock: where in their swing
            **{k + n: 0. for n in LEGS for k in ("fwd_", "up_", "out_", "hoof_", "air_")})   # feet; air=1 hangs from the body
CHAINS = {n: Chain(h, k, s, (0, 1 if n[0] == "f" else -1, 0)) for n, (h, k, s) in LEGS.items()}
def solve(p):
    d = {"root": Matrix()}
    d["body"] = P = move((p["x"], p["y"], p["z"])) @ turn(HUB, -p["yaw"], "Z") @ turn(HUB, p["pitch"], "X") @ turn(HUB, p["roll"], "Y")
    d["rump"] = R = P @ turn(WAIST, -p["bend"], "Z") @ turn(WAIST, p["arch"], "X")
    d["neck"] = P @ turn(NECK, -p["nyaw"] * .55, "Z") @ turn(NECK, -p["neck"] * .55 - p["arc"], "X")
    d["nape"] = d["neck"] @ turn(MID, -p["nyaw"] * .45, "Z") @ turn(MID, -p["neck"] * .45 + p["arc"], "X")
    d["head"] = H = d["nape"] @ turn(SKULL, -p["hyaw"], "Z") @ turn(SKULL, -p["head"], "X") @ turn(SKULL, p["hroll"], "Y")
    for i, (name, (at, _, _, _)) in enumerate(HANG.items()):
        a = radians(p["clock"]) + i * 1.9
        d[name] = move(H @ at) @ Matrix.Rotation(radians(p["ring"] * sin(a)), 4, "Y") @ Matrix.Rotation(radians(p["ring"] * .6 * cos(a)), 4, "X") @ move(-at)
    up = R
    for i in range(3):
        up = d[f"tail_{i + 1}"] = up @ turn(HEAD[f"tail_{i + 1}"], -p["tail"] * (1, .7, .6)[i], "X") @ turn(HEAD[f"tail_{i + 1}"], p["twag"], "Z")
    for n, (h, k, s) in LEGS.items():
        q, up = (1 if h.x > 0 else -1), P if n[0] == "f" else R
        stood = s + V((q * (p["splay"] + p["out_" + n]), p["fwd_" + n], p["up_" + n]))
        goal = up.inverted() @ stood.lerp(up @ stood, p["air_" + n])
        a, b, ankle = CHAINS[n].solve(goal)
        if p["air_" + n] == 0 and p["up_" + n] == 0:
            fault("hoof off its mark", (ankle - goal).length)
        d[f"leg_{n}_a"], d[f"leg_{n}_b"] = up @ a, up @ b
        level = (up.to_3x3().to_quaternion().slerp(Matrix.Identity(3).to_quaternion(), 1 - p["air_" + n])).to_matrix().to_4x4()
        d[f"leg_{n}_c"] = move(up @ ankle) @ level @ Matrix.Rotation(radians(-p["hoof_" + n]), 4, "X") @ move(-s)
    return d

every = lambda k, v, legs=LEGS: {k + n: v for n in legs}
FORE, HIND = ("fr", "fl"), ("br", "bl")
both = lambda *parts: {k: sum(p.get(k, 0) for p in parts) for k in set().union(*parts)}
def make(name, *keys, also=None, beat=12):
    """beat: degrees its bells go on in each frame."""
    return clip(name, BASE, solve, *keys, also=lambda f: both({"clock": beat * f}, also(f) if also else {}))

def gait(speed, loop, stand_, late, lift, curl):
    """Feet that stand still on ground passing by: speed in units a second, stand_ frames of each loop on the ground."""
    step = speed / 30
    def feet(f):
        out = {}
        for n in LEGS:
            t = (f - late[n] * loop) % loop
            u = max(0, (t - stand_) / (loop - stand_))
            out["fwd_" + n] = step * stand_ / 2 - step * t if t <= stand_ else step * stand_ * (EASE["inout"](u) - .5)
            out["up_" + n], out["hoof_" + n] = lift * sin(pi * u), curl * sin(pi * min(1, u * 1.35)) * (u < .74)
        return out
    return feet
# In the game it is twice as large: Walk goes 2.6 m/s, Trot 7.2 m/s and Drive 19 m/s.
WALK, TROT, DRIVE = 30, 16, 12
walk_feet = gait(1.3, WALK, 19, dict(bl=0, fl=.25, br=.5, fr=.75), .20, 40)
trot_feet = gait(3.6, TROT, 6, dict(fr=0, bl=0, fl=.5, br=.5), .30, 52)
def walk(f):
    a = 2 * pi * f / WALK
    return {**walk_feet(f), "z": -.105 + .012 * cos(2 * a), "roll": 2 * sin(a), "yaw": 1.4 * sin(a + .6), "neck": 12 + 5 * cos(2 * a - 1.), "head": -4 * cos(2 * a - 1.6), "nyaw": -2 * sin(a), "tail": 6 * sin(2 * a), "twag": 9 * sin(a)}
def trot(f):
    a = 2 * pi * f / TROT
    return {**trot_feet(f), "z": -.100 + .034 * cos(2 * a - 2.6), "pitch": 1.4 * sin(2 * a), "roll": 1.6 * sin(a), "neck": -4 + 5 * cos(2 * a - 1.4), "head": -4 * cos(2 * a - 2.), "tail": -14 + 9 * sin(2 * a - 1), "twag": 8 * sin(a)}
def gallop(f):
    out, step = {}, 9.5 / 30
    for n, late in (("bl", 0.), ("br", 1.), ("fl", 5.6), ("fr", 6.8)):
        t = (f - late) % DRIVE
        if t <= 2.2:
            y, z, turn_ = step * 1.4 - step * t, 0., 0.
        else:
            u = (t - 2.2) / (DRIVE - 2.2)
            y, z, turn_ = step * (2.2 * EASE["inout"](u) - .8), .40 * sin(pi * u) ** .8, 66 * sin(pi * min(1, u * 1.4)) * (u < .714)
        out["fwd_" + n], out["up_" + n], out["hoof_" + n] = y * .95, z, turn_
    a = 2 * pi * f / DRIVE
    return {**out, "z": .060 * sin(a - .4), "pitch": 6 * cos(a + .5), "arch": 11 * cos(a - .1), "neck": 4 * cos(a + 1.2), "tail": 12 * sin(a)}
RUN = dict(z=-.170, pitch=-4., neck=80., arc=6., head=20., tail=-30., ring=26.)

def breathe(f):
    a = 2 * pi * f / 60
    flick = lambda at, n: sin(pi * (f - at) / n) ** 2 if at <= f <= at + n else 0
    return {"z": -.045 + .010 * cos(a), "splay": .03, "fwd_fr": .06, "fwd_br": -.06, "neck": 6 + 3 * sin(a - .6), "tail": 5 * sin(a), "twag": 12 * flick(10, 9) - 12 * flick(19, 9), "nyaw": 9 * flick(16, 30) - 5 * flick(44, 16), "hyaw": 9 * flick(20, 24) - 6 * flick(42, 16)}
def dizzy(f, start_, stop, size=1., round_=24):
    k = max(0, min(1, (f - start_) / 6, (stop - f) / 6)) * size
    a = 2 * pi * (f - start_) / round_
    return {"hyaw": 10 * sin(a) * k, "head": 6 * cos(a) * k, "hroll": 9 * sin(a + .9) * k, "nyaw": 9 * sin(a - .5) * k, "roll": 4 * sin(a - .9) * k, "x": .024 * sin(a - 1.) * k}
def shake(f, start_, stop, size=16):
    k = max(0, sin(pi * (f - start_) / (stop - start_))) if start_ <= f <= stop else 0
    return {"hroll": size * sin((f - start_) * 1.3) * k, "ring": 34 * k}

BRACED = dict(y=-.16, z=-.260, pitch=13., arch=-20., neck=6., head=4., tail=30., splay=.08, **every("fwd_", .34, FORE), **every("fwd_", .30, HIND), **every("hoof_", -14., FORE))
LAIN = dict(z=-.860, y=.0, pitch=0., arch=2., neck=84., arc=0., head=-58., nyaw=46., hyaw=12., tail=24., splay=.04, **every("fwd_", .05, FORE), **every("fwd_", .08, HIND), **every("hoof_", 0.))
REARED = dict(y=-.34, z=.250, pitch=46., arch=-10., neck=6., head=20., tail=34., ring=30., **every("air_", 1., FORE), **every("fwd_", .10, FORE), **every("up_", .20, FORE), **every("hoof_", 46., FORE), **every("fwd_", .05, HIND))
STRUCK = dict(BASE, y=.03, z=-.230, pitch=-10., arch=8., neck=44., head=2., splay=.03, ring=40.)
ENDS = dict(BASE, z=-.035, neck=6., ring=4.)
OUT = dict(yaw=22., nyaw=52., hyaw=14., neck=62., head=22., hroll=14., roll=-6., z=-.15, y=-.08, bend=-12., splay=.05, ring=20.)
ACROSS = dict(yaw=-24., nyaw=-56., hyaw=-14., hroll=-14., roll=7., bend=12., y=.10, neck=66., ring=50.)

CLIPS = [
    make("Idle", (0, "line", dict(ring=4.)), (60, "line", {}), also=breathe),
    make("Walk", (0, "line", dict(ring=7.)), (WALK, "line", {}), also=walk),
    make("Trot", (0, "line", dict(ring=14.)), (TROT, "line", {}), also=trot, beat=22.5),
    # It lies asleep and might be a mossed log with dead boughs. It lifts its head; haunches first, then the shoulders; it shakes its bells awake.
    make("Wake", (0, "line", LAIN), (16, "inout", dict(neck=20., head=-6., nyaw=10., hyaw=0.)), (24, "line", dict(nyaw=-12.)), (40, "inout", dict(z=-.50, pitch=-20., arch=20., neck=34., nyaw=0., **every("fwd_", .05, HIND), **every("up_", 0.))), (54, "inout", dict(BASE, z=-.05, neck=12.)),
         (64, "inout", dict(neck=-14., head=-14., pitch=4., y=-.04, z=-.07, tail=20.)), (88, "line", {}), (98, "inout", ENDS), also=lambda f: shake(f, 60, 94, 15)),
    # A fore hoof scrapes twice while the rack comes down; at 20 its line is fixed, at 36 it is off.
    make("Scrape", (0, "line", {}), (5, "out", dict(z=-.06, neck=24., up_fr=.22, fwd_fr=.16, hoof_fr=34.)), (9, "in", dict(up_fr=0., fwd_fr=-.14, hoof_fr=10., neck=44., head=10.)), (14, "inout", dict(up_fr=.20, fwd_fr=.18, hoof_fr=34., y=-.08, neck=62., head=12.)), (19, "in", dict(up_fr=0., fwd_fr=-.10, hoof_fr=8., neck=76., head=20., ring=22.)),
         (28, "inout", dict(y=-.24, z=-.250, pitch=-6., arch=-8., neck=79., arc=6., head=20., tail=22., fwd_br=-.12, fwd_bl=-.02, fwd_fr=.10, fwd_fl=.22, hoof_fr=0.)), (32, "line", dict(y=-.26)), (36, "in", dict(y=-.12, z=-.20, tail=-20.))),
    make("Drive", (0, "line", RUN), (DRIVE, "line", {}), also=gallop, beat=30),
    # It missed: four stiff legs, haunches down; then it stands and blows with its rack too heavy for it.
    make("Brake", (0, "line", dict(BRACED, neck=60., head=26., ring=30.)), (5, "out", dict(BRACED, ring=44.)), (12, "inout", dict(z=-.24, pitch=11., y=-.10)), (20, "inout", dict(BASE, z=-.110, neck=52., head=-8., splay=.05, ring=20., fwd_fr=.08, fwd_br=-.08)), (40, "inout", dict(neck=58., ring=8.)), (52, "inout", ENDS),
         also=lambda f: dizzy(f, 14, 42, .8)),
    # A post has its rack. It shoves, it wrenches, and at 98 the wood gives.
    make("Snag", (0, "line", dict(RUN, y=.08, **every("fwd_", .05))), (3, "out", dict(y=.10, z=-.10, pitch=-12., arch=-18., neck=78., head=22., tail=46., ring=60., **every("air_", 1., HIND), **every("up_", .14, HIND))), (10, "in", dict(y=-.02, z=-.24, pitch=-2., arch=-4., neck=78., head=22., tail=8., splay=.08, ring=36., **every("air_", 0.), **every("up_", 0.), **every("fwd_", -.14, HIND), **every("fwd_", .20, FORE))),
         (88, "line", {}), (94, "in", dict(y=.07, z=-.27, neck=82.)), (100, "out", dict(y=-.18, z=-.20, pitch=16., arch=-14., neck=-6., head=-10., tail=30., ring=60., **every("fwd_", .14, FORE))), (120, "inout", ENDS),
         also=lambda f: {"y": -.07 * abs(sin((f - 12) * .16)), "roll": 5 * sin((f - 12) * .33), "nyaw": 7 * sin((f - 12) * .33), "hroll": 8 * sin((f - 12) * .66), "arch": 7 * sin((f - 12) * .16), "twag": 14 * sin((f - 12) * .3)} if 12 <= f <= 90 else {}, beat=20),
    # The rack goes out to the right by 14 and comes round to the left from 18 to 30.
    make("Rake", (0, "line", {}), (14, "out", OUT), (18, "line", dict(yaw=24., nyaw=55.)), (30, "in", ACROSS), (35, "out", dict(yaw=-27., nyaw=-60.)), (42, "line", dict(neck=62., y=.04)), (60, "inout", ENDS), beat=18),
    # And back again from 42 to 54.
    make("RakeTwice", (0, "line", {}), (14, "out", OUT), (18, "line", dict(yaw=24., nyaw=55.)), (30, "in", ACROSS), (34, "out", dict(yaw=-27., nyaw=-60.)), (42, "line", dict(y=.02)), (54, "in", dict(yaw=24., nyaw=56., hyaw=14., hroll=14., roll=-7., bend=-12., y=.12)), (59, "out", dict(yaw=27., nyaw=60.)), (66, "line", dict(neck=62.)), (82, "inout", ENDS), beat=18),
    # Up on its hind legs, so that the whole wood sees it; both fore hooves strike at 32.
    make("Slam", (0, "line", {}), (7, "inout", dict(z=-.14, pitch=-6., neck=28., y=-.04)), (20, "out", REARED), (28, "line", dict(pitch=49., head=28., neck=0.)), (32, "in", STRUCK), (37, "out", dict(z=-.26)), (56, "inout", ENDS), beat=20),
    # One fore hoof and then the other: at 20 the right, at 38 the left.
    make("Stomp", (0, "line", {}), (13, "out", dict(z=-.03, pitch=9., y=-.12, roll=-5., neck=16., air_fr=1., up_fr=.42, fwd_fr=.20, hoof_fr=60.)), (17, "line", dict(pitch=10.)), (20, "in", dict(BASE, z=-.150, pitch=-7., y=.04, roll=5., neck=34., fwd_fr=.10, ring=30.)), (31, "out", dict(z=-.03, pitch=9., y=-.12, roll=5., neck=16., fwd_fr=.0, air_fl=1., up_fl=.42, fwd_fl=.20, hoof_fl=60.)), (35, "line", dict(pitch=10.)),
         (38, "in", dict(BASE, z=-.150, pitch=-7., y=.04, roll=-5., neck=34., fwd_fl=.10, ring=30.)), (43, "out", dict(z=-.17)), (58, "inout", ENDS)),
    # Its head goes down and the whole rack comes up from below, at 11 to 15.
    make("Toss", (0, "line", {}), (8, "out", dict(z=-.20, pitch=-9., neck=76., head=26., y=-.06, ring=20.)), (10, "line", {}), (15, "in", dict(z=-.09, pitch=11., neck=-26., head=-22., y=.06, arch=-10., ring=60., **every("fwd_", .06, HIND))), (22, "out", dict(neck=-32., head=-26.)), (42, "inout", ENDS), beat=24),
    make("Kick", (0, "line", {}), (10, "out", dict(nyaw=40., hyaw=24., neck=-4., z=-.14, y=-.05, pitch=3., arch=-10., **every("fwd_", .10, HIND))), (13, "in", dict(nyaw=8., hyaw=8., neck=40., z=-.08, y=.05, pitch=-15., arch=-10., **every("air_", 1., HIND), **every("up_", .24, HIND), **every("fwd_", .14, HIND))),
         (16, "in", dict(nyaw=0., hyaw=0., neck=50., pitch=-24., arch=-16., z=-.09, y=.09, tail=-40., ring=40., **every("up_", .52, HIND), **every("fwd_", -.66, HIND), **every("hoof_", 74., HIND))), (19, "line", {}), (27, "in", dict(BASE, z=-.15, pitch=4., arch=-4., neck=12.)), (40, "inout", ENDS)),
    # Parried: it reels, a foreleg gives way, it gets up.
    make("Reel", (0, "line", {}), (5, "out", dict(**every("up_", .20, FORE), **every("air_", .6, FORE), y=-.18, z=-.05, pitch=17., roll=11., yaw=-12., nyaw=-20., neck=-12., head=-20., hroll=18., tail=34., ring=60.)), (14, "in", dict(**every("up_", 0., FORE), **every("air_", 0., FORE), y=-.03, z=-.36, pitch=-14., roll=-7., yaw=0., nyaw=0., neck=60., head=-14., hroll=-12., tail=8., fwd_fr=-.20, hoof_fr=40., fwd_fl=.20)),
         (42, "line", dict(neck=56., ring=14.)), (56, "inout", ENDS), also=lambda f: dizzy(f, 14, 42, .7), beat=18),
    # Off the ground with all four; the game carries it.
    make("Leap", (0, "line", {}), (7, "out", dict(z=-.30, pitch=-8., neck=30., arch=8.)), (12, "in", dict(z=.05, pitch=26., arch=-12., neck=-6., tail=-20., ring=40., **every("air_", 1.), **every("fwd_", .26, FORE), **every("up_", .40, FORE), **every("hoof_", 60., FORE), **every("fwd_", -.40, HIND), **every("up_", .06, HIND), **every("hoof_", 50., HIND))),
         (20, "inout", dict(pitch=2., **every("fwd_", .30, HIND), **every("up_", .34, HIND))), (27, "in", dict(pitch=-12., neck=28., **every("up_", .04, FORE), **every("fwd_", .16, FORE), **every("hoof_", 0.)))),
    # Its head up in the middle of the court, and all its bells.
    make("Peal", (0, "line", dict(z=-.05, neck=-16., head=-18., pitch=5., y=-.05, tail=20., ring=48., splay=.05)), (30, "line", {}), also=lambda f: {"hroll": 13 * sin(2 * pi * f / 30), "nyaw": 16 * sin(2 * pi * f / 30 - .5), "roll": 3 * sin(2 * pi * f / 30 - .9), "neck": 5 * cos(4 * pi * f / 30)}, beat=24),
    # It is over: it goes down on its knees and bows until its rack stands on the ground before them.
    make("Kneel", (0, "line", {}), (8, "out", dict(**every("up_", .16, FORE), **every("air_", .5, FORE), y=-.14, z=.0, pitch=15., neck=-10., head=-16., roll=7., hroll=12., tail=34., ring=60.)), (24, "inout", dict(BASE, z=-.16, pitch=-3., neck=22., ring=30.)), (46, "inout", dict(z=-.50, pitch=-26., arch=17., neck=20., splay=.04, fwd_fr=-.10, fwd_fl=.12, hoof_fr=30.)),
         (64, "line", {}), (92, "inout", dict(LAIN, neck=30., head=-20., nyaw=0., hyaw=0., ring=10.)), (120, "inout", dict(neck=72., head=-44., ring=0.)), also=lambda f: dizzy(f, 24, 44, .5)),
]
names = ("Idle", "Walk", "Trot", "Wake", "Scrape", "Drive", "Brake", "Snag", "Rake", "RakeTwice", "Slam", "Stomp", "Toss", "Kick", "Reel", "Leap", "Peal", "Kneel")
beast, _ = finish(ROOT, "BelfryStag", rig, "BelfryStagBody", actions=CLIPS, strength=2.6)
span = beast.data.vertices
print("SIZE", {k: [round(f(v.co[i] for v in span), 3) for f in (min, max)] for i, k in enumerate("xyz")})
if PREVIEW:
    view = Preview(rig, (beast,), (1000, 900))
    snow_ground("8a849c")
    only_ = next((a[5:] for a in sys.argv if a.startswith("only=")), None)
    view.pose("Idle", 1)
    if only_ in (None, "looks"):
        for name, yaw, scale, lift in (("a_front34", 40, 4.0, .30), ("a_side", 90, 4.0, .12), ("a_front", 0, 4.0, .2), ("a_back", 215, 4.0, .45), ("a_game", 60, 6.0, 1.0)):
            view.shot(name, yaw, (0, 0, 1.65), scale, lift)
        view.shot("a_head", 48, SKULL + V((0, .1, .2)), 1.7, .2)
        view.shot("a_flank", 90, (0, 0, 1.4), 1.9, .1)
    for name, clip_, frames in (("b_walk", "Walk", (0, 8, 15, 23)), ("c_trot", "Trot", (0, 4, 8, 12)), ("d_wake", "Wake", (0, 16, 40, 75)), ("e_scrape", "Scrape", (5, 14, 28, 36)), ("f_drive", "Drive", (0, 3, 6, 9)), ("h_brake", "Brake", (0, 5, 20, 40)), ("i_snag", "Snag", (3, 10, 40, 100)),
                                ("j_rake", "Rake", (14, 24, 30, 35)), ("k_slam", "Slam", (7, 20, 28, 32)), ("l_stomp", "Stomp", (13, 20, 31, 38)), ("m_toss", "Toss", (8, 13, 15, 22)), ("n_kick", "Kick", (10, 13, 16, 27)), ("o_reel", "Reel", (5, 14, 30, 45)), ("p_leap", "Leap", (7, 12, 20, 27)), ("q_peal", "Peal", (0, 8, 15, 22)), ("r_kneel", "Kneel", (8, 46, 92, 120))):
        if only_ is None or clip_ in only_.split(","):
            for f in frames:
                view.pose(clip_, f + 1)
                view.shot(f"{name}{f:03d}", 70, (0, .1, 1.3), 5.2, .30)

lowest(rig, beast, [c for c in CLIPS if c.name != "Leap"], -.14 if "loose" not in sys.argv else -9)
reopened(ROOT, "BelfryStag", ("root", "head", "nape", "bell_r1", "bell_l4", "tail_3", "leg_br_c"), names)
