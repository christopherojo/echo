"""Everything they do. Run by build.py. 30 frames a second; a frame here counts from 0 (Blender's own count starts at 1).
Places are from the spot between the feet: to the right, ahead, up. NOTE and WHERE go into contact.json."""
NOTE, WHERE, SHOWN = {}, {}, {}
keep_ = lambda pose, *names: {k: pose[k] for k in names}
HANDS = ("rh", "rf", "rn", "rc", "re", "lh", "lf", "ln", "lc", "le")
def breath(n, k, much=1.):
    """Standing or sitting, alive: k breaths in n frames."""
    return lambda f: dict(z=.003 * much * wave(f, n, k), lean=.7 * much * wave(f, n, k, .55), shrug=1.5 * much * wave(f, n, k, .05), rh=(0, 0, .004 * much * wave(f, n, k, .05)), lh=(0, 0, .004 * much * wave(f, n, k, .05)))
def plus_all(*parts):
    out = {}
    for p in parts:
        for k, v in p.items():
            out[k] = plus(out[k], v) if k in out else v
    return out
bump = lambda f, a, b, c, d: EASE["soft"](clamp((f - a) / max(1, b - a))) * (1 - EASE["soft"](clamp((f - c) / max(1, d - c))))
to_ = lambda a, e=0.: (sin(radians(a)) * cos(radians(e)), cos(radians(a)) * cos(radians(e)), sin(radians(e)))      # 0 ahead, + to the right
between_ = lambda a, b, t: tuple(x + (y - x) * t for x, y in zip(a, b))

if WHO == "KiteMaker":
    # ---- the kite is always on hold_l: +Y its nose, +Z its painted side, its middle in the bone's head ----
    up_ = V((-.02, -.60, .80)).normalized()                                 # held at its lower end, nose up and back, as in the picture
    HAND = V((-.272, .150, .850))
    STAND = {**BASE, "lean": 2., "nod": 13., "look": -6., "lh": tuple(HAND), "lf": (.12, .50, -.86), "ln": (1., .08, .10), "lc": .82, "le": (-.80, -.60, .1), "rh": (.212, .040, .785),
             "tl": 1., "tlp": tuple(HAND + V((.016, 0, 0)) + up_ * .235), "tlu": tuple(up_), "tlf": (-.90, .42, .08)}
    SIT = {**BASE, "y": -.330, "z": -.262, "tilt": -6., "lean": 24., "nod": 20., "look": 6., "tip": 3., "shrug": -3., "fr": (.125, .040, 0., 8., 0.), "fl": (-.120, .110, 0., -10., 0.),
           "rh": (.150, .020, .735), "rf": (-.55, .55, -.40), "rn": (-.45, -.20, -.80), "rc": .62, "re": (.75, -.55, -.3), "lh": (.030, .045, .735), "lf": (.62, .50, -.35), "ln": (.30, -.25, -.85), "lc": .60, "le": (-.75, -.45, -.3),
           "tl": 1., "tlp": (-.120, -.090, .690), "tlu": (-.90, .10, .32), "tlf": (.30, .22, .93)}
    # He ties: the right hand goes round the left one, then both pull the knot tight; he looks up the road and waits; back to it.
    def tying(f):
        t = lambda a, b: clamp((f - a) / (b - a))
        on = bump(f, 4, 12, 48, 54) + bump(f, 146, 154, 168, 176)
        go = 2 * pi * (f - 4) / 22
        pull = bump(f, 54, 61, 64, 72)
        glide = bump(f, 76, 82, 84, 96)
        d = dict(rh=(.030 * sin(go) * on + .085 * pull, .018 * sin(go * 2) * on + .02 * pull, .034 * (1 - cos(go)) * .5 * on + .05 * pull), lh=(-.012 * sin(go) * on - .060 * pull, 0, .010 * on * sin(go + 1) + .040 * pull), nod=2.5 * sin(go * .5) * on + 3 * pull, tip=2 * sin(go * .5) * on, lean=2 * sin(go * .5) * on - 3 * pull)
        return plus_all(d, breath(180, 5, 1.2)(f))
    UP = dict(lean=9., tilt=-2., nod=-6., look=-34., tip=-3., shrug=0., rh=(.170, -.010, .690), lh=(.020, .040, .700), rc=.45)
    make("TieTail", SIT, (74, "line", {}), (92, "smooth", UP), (108, "soft", dict(look=-38., nod=-8., lean=7., shrug=3.)), (124, "soft", dict(look=-30., nod=-5.)), (132, "soft", dict(shrug=-7., nod=2., lean=11., look=-26.)),
         (150, "smooth", {k: SIT[k] for k in UP}), (180, "line", {}), loop=True, also=tying)
    NOTE["TieTail"] = "Sits on a wall 0.50 m high; the middle of the seat is 0.33 m behind the spot. Looks up along the road (to his left and ahead) from frame 88 to 132. The tail's knot is under his hands, about [0.09, 0.03, 0.73]."
    GO = [{k: SIT[k] for k in ("tlp", "tlu", "tlf")}, {k: STAND[k] for k in ("tlp", "tlu", "tlf")}]
    make("LookUp", SIT, (6, "soft", dict(rc=.4, nod=17.)), (13, "out", dict(nod=-15., look=0., tip=0., lean=10., shrug=4., rh=(.170, .000, .700), lh=(.010, .050, .715))), (19, "line", dict(nod=-16., shrug=5.)),
         (29, "inout", dict(y=-.160, z=-.170, lean=30., tilt=12., nod=-12., shrug=0., rh=(.190, .060, .640), rf=(-.10, .60, -.75), rn=(-1., 0., 0.), lh=(-.150, .200, .820), lf=(.30, .62, -.55), ln=(.95, -.1, -.3), lc=.82, tlp=(-.150, .110, .960), tlu=(-.45, -.35, .80), tlf=(-.35, .80, .45), fr=(.115, .015, 0., 9., 0.), fl=(-.112, .060, 0., -9., 0.))),
         (38, "inout", {**{k: STAND[k] for k in ("tlp", "tlu", "tlf", "lh", "lf", "ln", "le", "rh", "rf", "rn", "re", "rc", "fl", "fr")}, "y": 0., "z": 0., "tilt": 0., "lean": 4., "nod": -9., "shrug": 2.}), (45, "soft", {k: STAND[k] for k in ("lean", "shrug")} | dict(nod=-7., look=0.)))
    NOTE["LookUp"] = "Begins where TieTail begins. His head is up at frame 13, he stands from frame 38. Ends like Stand, but with his head up."
    def idle(f):
        w = dict(x=.008 * wave(f, 120), roll=1.0 * wave(f, 120), twist=1.5 * wave(f, 120, 1, .2), look=11 * wave(f, 120, 1, .05), nod=3 * wave(f, 120, 1, .35), tip=1.5 * wave(f, 120, 1, .1), lh=(.008 * wave(f, 120), 0, 0), rh=(.008 * wave(f, 120), .006 * wave(f, 120, 1, .3), 0),
                 tlp=(.008 * wave(f, 120), 0, .004 * wave(f, 120, 3, .05)), tlu=(0, .03 * wave(f, 120, 1, .4), 0))
        return plus_all(w, breath(120, 3)(f))
    make("Stand", STAND, (120, "line", {}), loop=True, also=idle)
    NOTE["Stand"] = "As in the picture: the kite at his left side, held at its lower end."
    KU, KF = V((0, -.34, .94)).normalized(), V((0, .94, .34)).normalized()
    def with_kite(mid, u=KU, f=KF, r=.205, **kw):
        """Both hands at the kite's side corners, the kite between them."""
        m, u, f = V(mid), V(u).normalized(), V(f).normalized()
        out = dict(tlp=tuple(m), tlu=tuple(u), tlf=tuple(f), rc=.45, lc=.45)
        for s, q in SIDE_.items():
            out[s + "h"] = tuple(m + X * q * r + u * .050 - f * .012)
            out[s + "f"], out[s + "n"] = tuple(V((-q * .35, .80, .30))), tuple(V((-q * .90, -.25, .20)))
            out[s + "e"] = (q * .55, -.45, -.70)
        return {**out, **kw}
    HELD = {**STAND, **with_kite((0, .435, 1.130)), "lean": 10., "nod": 4., "look": 0., "y": .012, "shrug": 1.}
    chest_ = with_kite((0, .270, 1.150), (-.25, -.25, .93), (-.10, .97, .25))
    make("HoldOut", STAND, (16, "inout", {**chest_, "lean": 4., "nod": 16., "look": 0.}), (24, "soft", dict(nod=17., shrug=-2.)), (44, "smooth", {k: HELD[k] for k in (*chest_, "lean", "nod", "y", "shrug")}), (60, "soft", dict(nod=3., lean=11.)))
    NOTE["HoldOut"] = "Held out from frame 44. The last pose can stand still; LookPast and LetFly begin in it."
    OUT = {**HELD, "nod": 3., "lean": 11.}
    make("LookPast", OUT, (12, "smooth", dict(look=25., nod=5., tip=4., twist=7.)), (28, "soft", dict(look=26., nod=3.)), (42, "smooth", dict(look=-25., nod=5., tip=-4., twist=-7.)), (57, "soft", dict(look=-26., nod=3.)),
         (70, "smooth", {**with_kite((0, .400, 1.090)), "look": 3., "nod": -13., "tip": 0., "twist": 0., "lean": 3., "shrug": 5., "y": 0.}), (80, "soft", dict(shrug=6., nod=-14.)), (90, "soft", dict(shrug=-4., nod=-11.)))
    NOTE["LookPast"] = "Looks at the one on his right from frame 12, at the one on his left from 42, and past them, a little higher, from 70 to the end. The two stand about 25 degrees to either side."
    DONE = {**OUT, **with_kite((0, .400, 1.090)), "look": 3., "nod": -11., "lean": 3., "shrug": -4., "y": 0.}
    low_ = {**with_kite((0, .380, .960), (0, -.10, 1.), (0, .98, .10)), "z": -.060, "lean": 13., "nod": 6., "shrug": 0.}
    top_ = {**with_kite((0, .330, 1.790), (0, -.25, .95), (0, .95, .25)), "z": .012, "lean": -7., "nod": -24., "shrug": 15.}
    for s, q in SIDE_.items():
        top_[s + "f"], top_[s + "n"] = (-q * .15, .45, .85), (-q * .85, .10, -.10)
    make("LetFly", DONE, (13, "inout", low_), (24, "in", top_), (28, "out", dict(rc=.05, lc=.05, rh=(.225, .340, 1.830), lh=(-.225, .340, 1.830), tlp=(.02, .46, 2.02), nod=-30.)),
         (46, "out", dict(rh=(.330, .330, 1.560), lh=(-.330, .330, 1.560), rf=(.25, .72, .55), lf=(-.25, .72, .55), rn=(-.3, -.35, .75), ln=(.3, -.35, .75), tlp=(.30, 1.25, 3.10), tlu=(.18, .10, .97), nod=-38., look=6., shrug=4., lean=-5., z=0.)),
         (75, "soft", dict(rh=(.262, .170, .950), lh=(-.262, .170, .950), rf=(.20, .70, -.35), lf=(-.20, .70, -.35), rn=(-.4, -.10, .75), ln=(.4, -.10, .75), re=(.35, -.90, -.1), le=(-.35, -.90, -.1), tlp=(.85, 2.50, 4.60), tlu=(.25, .30, .92), nod=-40., look=12., tip=3., shrug=-5., lean=-3.)))
    NOTE["LetFly"] = "The kite leaves his hands at frame 26: let go of it there. The bone flies on by itself to [0.85, 2.50, 4.60] so that his head follows it."
    WHERE.update(kite=dict(bone="hold_l", size=[.46, .58], note="Its middle in the bone's head; +Y of the bone is its nose, +Z its painted side. The tail begins 0.29 m below the middle."), seat=dict(height=.50, behind=.33))

if WHO == "Washer":
    # ---- the cloth is on hold_r: the middle of its upper edge, +Y up, +Z towards what is ahead; 0.42 wide ----
    LINE = V((0, .200, 2.100))
    BIN = V((.300, .400, 0))
    def cloth(mid, r=.200, up=(0, 0, 1), face=(0, 1, 0), **kw):
        """Both hands hold it by its upper corners."""
        m = V(mid)
        out = dict(tr=1., trp=tuple(m), tru=tuple(up), trf=tuple(face), rc=.72, lc=.72)
        for s, q in SIDE_.items():
            out[s + "h"] = tuple(m + X * q * r)
        return {**out, **kw}
    low_hands = dict(rf=(-.12, .62, -.75), rn=(-.95, .05, .1), lf=(.12, .62, -.75), ln=(.95, .05, .1), re=(.60, -.60, -.4), le=(-.60, -.60, -.4))
    mid_hands = dict(rf=(-.30, .86, .15), rn=(-.75, -.25, -.55), lf=(.30, .86, .15), ln=(.75, -.25, -.55), re=(.65, -.40, -.70), le=(-.65, -.40, -.70))
    high_hands = dict(rf=(-.10, .30, .92), rn=(-.55, .80, -.15), lf=(.10, .30, .92), ln=(.55, .80, -.15), re=(.80, .25, -.45), le=(-.80, .25, -.45))
    feet = dict(fr=(.125, -.030, 0., 12., 0.), fl=(-.125, .060, 0., -8., 0.))
    BENT = {**BASE, **feet, **low_hands, **cloth((.270, .400, .505), .105), "x": .030, "y": -.120, "z": -.190, "tilt": 26., "lean": 44., "twist": 16., "side": 5., "nod": 24., "look": 34., "shrug": 2., "rc": .55, "lc": .55}
    CHEST = {**BENT, **mid_hands, **cloth((.02, .330, 1.200)), "x": .0, "y": 0., "z": 0., "tilt": 0., "lean": 4., "twist": 0., "side": 0., "nod": 16., "look": 4., "shrug": 0.}
    REACH = {**CHEST, **high_hands, **cloth(LINE - V((0, 0, .055)), .205), "lean": -2., "nod": -30., "look": 0., "shrug": 23., "y": .062, "z": .076, "fr": (.125, -.030, 0., 12., 36.), "fl": (-.125, .060, 0., -8., 30.)}
    LOOKS = {**CHEST, **cloth((0, .325, 1.150)), "nod": 27., "look": 0., "lean": 9., "shrug": -5.}
    ch = lambda a, *leave: {k: v for k, v in a.items() if BASE[k] is not None and k not in leave}
    half_up = {**ch(CHEST), **cloth((.12, .400, .860)), "x": .02, "y": -.050, "z": -.070, "tilt": 10., "lean": 22., "nod": 20., "look": 18., "twist": 9.}
    away_ = bump
    make("ReachLine", BENT, (9, "soft", dict(rc=.80, lc=.80, nod=26., rh=(.370, .400, .480), lh=(.170, .400, .490), trp=(.270, .400, .485))), (22, "flow", half_up), (36, "inout", ch(CHEST)), (42, "soft", dict(nod=12.)), (62, "smooth", ch(REACH)),
         # Her hands look for the line, along it and a little to and fro, and close on nothing. They stay in the air.
         (70, "soft", dict(rh=(.245, .230, 2.040), rc=.15, x=.012)), (77, "soft", dict(rh=(.275, .185, 2.040), rc=.95, x=.022)), (84, "soft", dict(rh=(.235, .205, 2.040), rc=.20, x=.010)), (91, "soft", dict(rh=(.205, .200, 2.045), rc=.80, x=0.)), (104, "soft", dict(nod=-26., tip=5., shrug=17., z=.050, rh=(.202, .205, 2.005), lh=(-.202, .205, 2.005), trp=(0, .205, 2.005))),
         (126, "smooth", ch(LOOKS)), (150, "soft", dict(nod=31., lean=12., shrug=-8., trp=(0, .315, 1.125), rh=(.200, .315, 1.125), lh=(-.200, .315, 1.125))), (164, "inout", {**half_up, "nod": 26.}), (180, "inout", ch(BENT)), loop=True, also=breath(180, 5, .8))
    NOTE["ReachLine"] = "Reaches the height of the line (2.10 m, 0.20 m ahead) at frame 62, her hands stop there until 104, she looks at the cloth from 126 to 150. The cloth comes out of the basket at frame 9 and is back in it at 174."
    HUNG = {**ch(REACH), "tr": 1.}
    step_back = dict(rh=(.215, .130, .900), rf=(-.25, .55, -.75), rn=(-.85, -.35, .0), rc=.3, re=(.6, -.7, -.1), lh=(-.200, .140, .900), lf=(.25, .55, -.75), ln=(.85, -.35, .0), lc=.3, le=(-.6, -.7, -.1))
    make("HangUp", BENT, (9, "soft", dict(rc=.80, lc=.80, nod=26., rh=(.370, .400, .480), lh=(.170, .400, .490), trp=(.270, .400, .485))), (20, "flow", half_up), (32, "inout", ch(CHEST)), (50, "smooth", HUNG),
         (58, "soft", dict(rh=(.190, .200, 2.065), rc=.95)), (64, "soft", dict(rh=(.215, .200, 2.040), rc=.55, lh=(-.190, .200, 2.065), lc=.95)), (70, "soft", dict(lh=(-.215, .200, 2.040), lc=.40, rc=.30)), (74, "line", dict(trp=(0, .200, 2.080))),
         # It hangs. She smooths it down with both hands and stands and looks at it.
         (90, "inout", dict(rh=(.205, .185, 1.580), lh=(-.205, .185, 1.580), rf=(-.10, .62, .70), lf=(.10, .62, .70), rn=(0, .95, -.3), ln=(0, .95, -.3), rc=.08, lc=.08, z=0., y=0., fr=(.125, -.030, 0., 12., 0.), fl=(-.125, .060, 0., -8., 0.), nod=-18., shrug=3., lean=0.)),
         (108, "inout", {**step_back, "nod": -26., "tip": 5., "lean": -3., "shrug": -3.}), (118, "soft", dict(shrug=6., nod=-27., tip=6.)), (134, "soft", dict(shrug=-7., nod=-24., tip=7.)), (146, "line", dict(nod=-22.)), (147, "line", dict(trp=(.270, .400, .420))),
         (162, "flow", {k: half_up[k] for k in ("x", "y", "z", "tilt", "lean", "twist", "look", "nod")} | low_hands | dict(rh=(.340, .330, .760), lh=(.080, .330, .740), tip=0., shrug=0.)), (180, "inout", ch(BENT)), loop=True, also=breath(180, 5, .8))
    NOTE["HangUp"] = "The cloth hangs on the line from frame 74 (upper edge at 2.08 m, 0.20 m ahead): leave one there and hide hers until frame 172 of this round, when the next one comes out of the basket."
    # She has the fallen line by one hand and won't let it go; with the other she waves to whoever could help, over there to the right, and calls.
    HOLDS = {**BASE, "fr": (.150, .060, 0., 16., 8.), "fl": (-.130, -.060, 0., -10., 14.), "y": .020, "z": .020, "lean": -4., "side": -3., "twist": 10., "shrug": 8., "reach_l": 16., "nod": -8., "look": 44.,
             "lh": (-.200, .200, 1.980), "lf": (.10, .30, .92), "ln": (.55, .80, -.15), "le": (-.80, .25, -.45), "lc": .95,
             "rh": (.520, .240, 1.760), "rf": (.42, .15, .90), "rn": (.55, .80, -.10), "re": (.80, -.30, -.50), "rc": .05}
    left_, right_ = dict(rh=(.300, .270, 1.880), rf=(-.12, .20, .97), side=-5.), dict(rh=(.690, .200, 1.560), rf=(.80, .15, .58), side=-1.)
    calls = dict(rh=(.165, .180, 1.530), rf=(-.30, .55, .78), rn=(-.85, .10, .25), re=(.85, -.25, -.45), rc=.25, lean=3., nod=-14., twist=14., side=-1.)
    drags = lambda f: dict(lh=(0, 0, -.022 * max(0., wave(f, 60, 1))), y=.010 * wave(f, 60, 1, .1))    # it pulls at her
    make("HoldLine", HOLDS, (7, "soft", left_), (15, "soft", right_), (23, "soft", left_), (31, "soft", right_), (39, "soft", left_), (54, "inout", calls), (62, "soft", dict(nod=-20., lean=6.)), (74, "soft", dict(nod=-13.)), (82, "soft", dict(nod=-20.)), (96, "soft", dict(nod=-12.)),
         (112, "inout", ch(HOLDS)), (120, "soft", {}), loop=True, also=lambda f: plus_all(breath(120, 4, .8)(f), drags(f)))
    NOTE["HoldLine"] = "Her left hand holds the fallen line, 1.98 m high, 0.20 m ahead and 0.20 m to her left. She waves to her right until frame 39 and calls from 54 to 96."
    SEAT = {**BASE, "y": -.300, "z": -.335, "tilt": -8., "lean": 0., "nod": -22., "look": 0., "tip": 4., "shrug": -4., "fr": (.105, .150, 0., 6., 0.), "fl": (-.105, .110, 0., -8., 0.),
            "rh": (.035, .010, .655), "rf": (-.80, .50, -.10), "rn": (-.15, -.10, 1.), "rc": .25, "re": (.75, -.50, -.3), "lh": (-.030, .020, .630), "lf": (.80, .50, -.10), "ln": (.15, -.10, 1.), "lc": .25, "le": (-.75, -.50, -.3)}
    make("Rest", SEAT, (150, "line", {}), loop=True, also=lambda f: plus_all(breath(150, 3, 1.6)(f), dict(look=9 * wave(f, 150, 1, .1), tip=5 * wave(f, 150, 1, .3), nod=3.5 * wave(f, 150, 1, .55), side=1.5 * wave(f, 150, 1, .3), lean=1.5 * wave(f, 150, 1, .5))))
    NOTE["Rest"] = "Sits on the edge of a basket 0.42 m high; the middle of the seat is 0.30 m behind the spot."
    WHERE.update(cloth=dict(bone="hold_r", width=.42, note="The middle of its upper edge in the bone's head; +Y of the bone is up along the cloth, +Z looks ahead. Her hands hold its two upper corners."), line=dict(height=2.10, ahead=.20), basket=dict(at=[.30, .40, 0], rim=.42), seat=dict(height=.42, behind=.30))

if WHO == "Miller":
    # ---- the crank: its shaft comes out of the block towards him, its handle goes round before him ----
    HUB, THROW = V((.200, .400, 1.100)), .45
    WORK = {**BASE, "lean": 5., "nod": 8., "fr": (.175, -.060, 0., 16., 0.), "fl": (-.170, .080, 0., -12., 0.), "rh": (.262, .080, .800), "lh": (-.262, .080, .800)}
    grab = dict(rh=(.215, .440, 1.105), rf=(-.22, .95, .05), rn=(-.70, .05, -.70), re=(.70, -.35, -.65))
    see = dict(rh=(.120, .300, 1.180), rf=(-.55, .45, .70), rn=(.20, -.90, .45), re=(.55, -.25, -.85))
    make("ReachCrank", WORK, (14, "smooth", {**grab, "rc": .05, "lean": 13., "nod": 10., "look": 6., "twist": -10., "y": .020, "shrug": 0.}), (20, "in", dict(rc=.95, rh=(.215, .420, 1.095))), (25, "out", dict(rh=(.205, .385, 1.080), lean=10., nod=15.)), (38, "soft", dict(nod=17., shrug=-6.)),
         (54, "smooth", {**see, "rc": .55, "lean": 5., "nod": 20., "look": 5., "twist": 4., "y": 0.}), (62, "soft", dict(rc=.12)),
         (76, "smooth", dict(rf=(-.62, .62, .30), rn=(-.10, .30, -.95), nod=22., tip=4.)), (90, "smooth", dict(rf=(-.55, .50, .62), rn=(.22, -.80, .60), rc=.30, nod=21., tip=-3.)), (102, "soft", dict(shrug=-9., nod=25., tip=0.)),
         (118, "smooth", {**grab, "rc": .05, "lean": 14., "nod": 9., "look": 6., "twist": -12., "y": .025, "shrug": 0.}), (125, "in", dict(rc=.95)), (131, "out", dict(rh=(.200, .380, 1.080), lean=11., nod=15.)), (142, "soft", dict(rc=.75, shrug=-7., nod=19.)),
         (165, "smooth", {k: WORK[k] for k in ("rh", "rf", "rn", "re", "rc", "lean", "nod", "look", "twist", "y", "shrug", "tip")}), loop=True, also=breath(165, 5))
    NOTE["ReachCrank"] = "His hand is where the crank should be (0.21 to the right, 0.42 ahead, 1.10 up) at frames 14 and 118 and closes on nothing at 20 and 125. He looks at the hand from 54 to 102 and turns it over at 76."
    def cranking(f):
        a = 2 * pi * f / 60                                                 # 0 at the top, clockwise as he sees it
        at = HUB + V((sin(a), 0, cos(a))) * THROW
        s, c = sin(a), cos(a)
        return dict(rh=tuple(at - V(TURN["rh"])), trp=tuple(at - V(TURN["trp"])), x=.075 * s, z=-.040 * (1 - c), y=.010 * c, lean=9 - 11 * c, side=7 * s, twist=11 * s - 4 * c, roll=-2.5 * s, nod=-4 * c, look=9 * s, shrug=3 * c, reach_r=6 * c,
                    re=(0, .0, .30 * c), rf=(.20 * s, 0, .30 * c), lh=(.05 * s, .0, -.020 * (1 - c)))
    TURN = {**WORK, "z": -.055, "lean": 13., "nod": 12., "twist": -5., "rh": tuple(HUB), "rf": (-.55, .72, .0), "rn": (-.35, -.05, -.92), "rc": .92, "re": (.85, -.35, -.35), "fr": (.215, -.080, 0., 18., 0.), "fl": (-.200, .100, 0., -14., 0.),
            "lh": (-.235, .175, .720), "lf": (.30, .60, -.72), "ln": (.55, -.55, -.45), "lc": .20, "le": (-.85, -.45, .1), "tr": 1., "trp": tuple(HUB), "tru": (0, -1, 0), "trf": (0, 0, 1)}
    make("TurnCrank", TURN, (60, "line", {}), loop=True, also=cranking)
    NOTE["TurnCrank"] = "The hub is 0.20 to his right and 1.10 up, its axis points at him; the handle's middle runs 0.40 ahead of him on a circle of 0.45 m. At the top at frame 0, then clockwise as he sees it, 6 degrees a frame, evenly. His body weighs into it on the way down."
    LEAN = {**BASE, "y": -.150, "z": -.050, "tilt": -11., "lean": 3., "nod": 27., "look": -5., "tip": -3., "shrug": -3., "fr": (.125, .110, 0., 10., 0.), "fl": (-.100, .165, 0., -6., 0.),
            "rh": (-.115, .105, 1.150), "rf": (-.92, .16, .30), "rn": (-.05, -.98, .0), "rc": .35, "re": (.80, -.10, -.60), "lh": (.100, .150, 1.090), "lf": (.95, .10, -.05), "ln": (-.05, -.98, -.10), "lc": .55, "le": (-.80, -.05, -.60)}
    make("Rest", LEAN, (150, "line", {}), loop=True, also=lambda f: plus_all(breath(150, 3, 1.7)(f), dict(nod=2.5 * wave(f, 150, 1, .2), tip=2 * wave(f, 150, 1, .5), look=4 * wave(f, 150, 1, .1), lh=(0, 0, .004 * wave(f, 150, 3, .05)))))
    NOTE["Rest"] = "Leans with his back against the block: its face is 0.32 m behind the spot. Arms folded, head down."
    WHERE.update(crank=dict(bone="hold_r", hub=list(HUB), throw=THROW, axis="points at him; +Y of the bone runs along the handle towards him"), block=dict(behind=.32))

if WHO == "Baker":
    # ---- the loaf is on hold_r: the middle of its underside, +Y its long side (to her left), +Z up ----
    def bread(mid, r=.125, **kw):
        m = V(mid)
        out = dict(tr=1., trp=tuple(m), tru=(-1., 0, 0), trf=(0, 0, 1.), rc=.22, lc=.22)
        for s, q in SIDE_.items():
            out[s + "h"] = tuple(m + V((q * r, -.02, -.012)))
            out[s + "f"], out[s + "n"], out[s + "e"] = (-q * .48, .85, .06), (-q * .35, -.12, .92), (q * .60, -.55, -.65)
        return {**out, **kw}
    TABLE = .57
    POISE = {**BASE, "fr": (.135, -.030, 0., 12., 0.), "fl": (-.135, .040, 0., -10., 0.), **bread((0, .330, 1.000)), "lean": 5., "nod": 12.}
    OFFER = {**POISE, **bread((0, .535, 1.020)), "lean": 18., "nod": -4., "y": .015, "shrug": 0.}
    SINK = {**OFFER, **bread((0, .460, .715)), "lean": 33., "tilt": 19., "nod": 12., "shrug": -8., "y": -.050, "z": -.045}
    turned_away = {**bread((0, .330, .960)), "yaw": 0.}
    def about(pose, deg, y=0.):
        """A pose with the hands and what they hold turned round with her."""
        r = Matrix.Rotation(radians(-deg), 3, "Z")
        out = dict(pose)
        for k in ("rh", "rf", "rn", "re", "lh", "lf", "ln", "le", "trp", "tru", "trf"):
            out[k] = tuple(r @ V(pose[k]))
        return out
    BACK = {**about({**POISE, **bread((0, .345, .980))}, 88), "yaw": 44., "twist": 34., "look": 104., "nod": 16., "lean": 9., "fr": (.073, .013, 0., 52., 10.), "fl": (-.181, .039, 0., 14., 14.)}      # she turns on the balls of her feet
    HALF = {**about({**POISE, **bread((0, .320, 1.010))}, 44), "yaw": 22., "twist": 17., "look": 50., "nod": 10., "lean": 6., "fr": (.100, -.014, 0., 32., 10.), "fl": (-.158, .037, 0., 2., 12.)}
    make("OfferBread", POISE, (18, "smooth", OFFER), (30, "soft", dict(nod=-7., shrug=3.)), (62, "soft", dict(nod=-3., look=-5., tip=3.)), (72, "soft", dict(shrug=-5.)), (96, "smooth", {**SINK, "look": 0., "tip": 0.}), (108, "soft", dict(nod=20.)),
         (120, "flow", {**HALF, "nod": 14., "tilt": 0.}), (132, "inout", BACK), (146, "soft", dict(nod=20., shrug=-6.)), (158, "flow", HALF), (172, "inout", POISE), (180, "line", {}), loop=True, also=breath(180, 5))
    NOTE["OfferBread"] = "Holds the loaf out from frame 18 to 72, lowers it to 0.15 m over the table until 96, is turned to the oven behind her right shoulder from 132 to 146. The loaf stays in her hands all the time; at the oven it could be changed for a fresh one (frame 139)."
    GIVEN = {**OFFER, **bread((0, .575, 1.000)), "lean": 22., "nod": 6.}
    OPEN = dict(rh=(.150, .420, .960), lh=(-.150, .420, .960), rf=(-.10, .95, -.10), lf=(.10, .95, -.10), rn=(-.55, .0, .80), ln=(.55, .0, .80), rc=.15, lc=.15)
    make("Give", OFFER, (10, "soft", dict(nod=-9., shrug=5.)), (24, "smooth", {k: GIVEN[k] for k in ("rh", "lh", "trp", "lean", "nod", "rf", "lf", "rn", "ln")} | dict(shrug=0.)), (42, "soft", dict(nod=10., lean=22.)),
         (52, "inout", {**OPEN, "lean": 10., "nod": 0.}), (60, "soft", dict(nod=2., tip=4., shrug=-3., rh=(.160, .300, .960), lh=(-.160, .300, .960), lean=5.)))
    NOTE["Give"] = "Begins like the held-out loaf (OfferBread, frame 18). The other one takes it at frame 24; both hands stay on it until 42, when it is gone: the bone stays there, at [0, 0.58, 1.00]."
    SEATED = {**BASE, "y": -.280, "z": -.192, "tilt": -6., "lean": 15., "nod": 9., "look": 0., "shrug": -4., "fr": (.150, .150, 0., 10., 0.), "fl": (-.150, .120, 0., -12., 0.),
              "rh": (.165, .085, .645), "rf": (-.22, .80, -.50), "rn": (-.10, -.45, -.88), "rc": .32, "re": (.85, -.35, .10), "lh": (-.165, .060, .650), "lf": (.22, .80, -.50), "ln": (.10, -.45, -.88), "lc": .32, "le": (-.85, -.35, .10)}
    make("Rest", SEATED, (150, "line", {}), loop=True, also=lambda f: plus_all(breath(150, 3, 1.7)(f), dict(look=16 * wave(f, 150, 1, .1), nod=4 * wave(f, 150, 1, .35), tip=2.5 * wave(f, 150, 1, .4), side=1.2 * wave(f, 150, 1, .2), lean=1.5 * wave(f, 150, 1, .6))))
    NOTE["Rest"] = "Sits on the edge of a table 0.57 m high; the middle of the seat is 0.28 m behind the spot. Hands on her knees."
    WHERE.update(loaf=dict(bone="hold_r", note="The middle of its underside in the bone's head; +Y of the bone is its long side, +Z is up."), table=dict(height=TABLE, near_edge=.36), seat=dict(height=.57, behind=.28), oven="behind her right shoulder")

# ---- all four ----------------------------------------------------------------------------------------------------------------------------------
if not ALL:                                                                   # once is enough when all clips go into one file
    make("TurnHead", BASE, (9, "out", dict(nod=-7.)), (18, "smooth", dict(look=46., nod=-5., tip=4.)), (28, "soft", dict(look=48.)), (40, "smooth", {k: BASE[k] for k in ("look", "nod", "tip")}), only_bones=("neck", "head"))
    NOTE["TurnHead"] = "Only the bones neck and head move; the others carry keys of the rest pose, so play it through a mask for these two (or additive). To the right, 48 degrees, held from 18 to 28; mirror it for the left."
    FROM = {**BASE, "lean": 13., "nod": 20., "shrug": -3., "z": -.012, "rh": (.200, .150, .850), "rf": (-.10, .55, -.80), "lh": (-.200, .150, .850), "lf": (.10, .55, -.80)}
    END = {**BASE, "lean": -2., "nod": -9., "shrug": -8.}
    make("Fade", FROM, (22, "smooth", {**END, "shrug": 8., "nod": -14., "lean": -4., "z": .004, "fade": .10}), (30, "soft", dict(shrug=9., nod=-15., fade=.25)), (50, "smooth", {**END, "nod": 7., "fade": .85}), (60, "soft", dict(nod=8., fade=1.)))
    NOTE["Fade"] = "Straightens up, breathes in until 30, out until 50 and is still. The three shred bones go up from frame 22 on. Let the light brighten to 30 and go out by 60."
