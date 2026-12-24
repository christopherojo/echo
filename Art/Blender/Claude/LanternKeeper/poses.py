"""Everything he does. Run by build.py. 30 frames a second; a frame here is a frame in contact.json (Blender's own count starts at 1)."""
wave = lambda f, n, k=1, shift=0.: sin(2 * pi * (k * f / n + shift))
head_to = lambda a, up=0.: (sin(radians(a)) * cos(radians(up)), cos(radians(a)) * cos(radians(up)), sin(radians(up)))     # 0 ahead, + to his right
HITS, NOTE, SPEED = {}, {}, {}
CHANGE = {"Entrance": 108, "Part": 30, "Rise": 60}                            # when one look goes over into the next

# ==== the kind one ==============================================================================================================================
KIND = {**BASE, "flap": 1., "rp": (.400, .180, 1.105), "rs": (.02, .03, 1.), "rk": (.90, .42, 0.), "lp": (-.300, .110, .925)}
make("Idle", KIND, (96, "line", {}), loop=True,
     also=lambda f: dict(z=-.006 + .006 * wave(f, 96), x=.010 * wave(f, 96, 1, .2), roll=1.0 * wave(f, 96, 1, .2), lean=1.0 * wave(f, 96, 2), shrug=1.6 * wave(f, 96, 2, .1), look=7 * wave(f, 96, 1, .55), nod=-1. + 2 * wave(f, 96, 1, .3),
                         tip=2 * wave(f, 96, 1, .4), lp=(0, .012 * wave(f, 96, 1, .1), .006 * wave(f, 96, 2)), gust=.6 * wave(f, 96, 2)))
def gait(n, speed, duty, high, back=0., wide=.115, out=9., heel=0., way=(0, 1)):
    """Feet for going on the spot: what is on the ground moves back as fast as he goes."""
    run = speed * n / 30 * duty
    def foot(f, s):
        q, t = SIDE_[s], (f / n + (0 if s == "r" else .5)) % 1
        if t < duty:
            u = t / duty
            return (q * wide + way[0] * run * (.5 - u), way[1] * run * (.5 - u) + back, 0., -q * out, heel * max(0, u - .55) * 2)
        u = (t - duty) / (1 - duty)
        e = u * u * (3 - 2 * u)
        return (q * wide + way[0] * run * (-.5 + e), way[1] * run * (-.5 + e) + back, high * sin(pi * u) ** .8, -q * out, heel * .9 * (1 - u) ** .7 + (16 if heel else 8) * sin(pi * u))
    return foot
def walking(n, speed, duty, high, bob=.022, sway=.016, turn_=6., arm=.0, back=0., heel=0., extra=None, **kw):
    g = gait(n, speed, duty, high, back, heel=heel, **kw)
    def also(f):
        p = dict(x=sway * wave(f, n, 1, .02), z=bob * wave(f, n, 2, .40), yaw=-turn_ * wave(f, n, 1, .25), twist=turn_ * 1.8 * wave(f, n, 1, .25), roll=1.6 * wave(f, n, 1, .05), lean=1.2 * wave(f, n, 2, .3),
                 lp=(0, -arm * wave(f, n, 1, -.25), .02 * wave(f, n, 2)))
        for s in "rl":
            p["f" + s] = g(f, s)
        for k, v in (extra(f) if extra else {}).items():
            p[k] = plus(p[k], v) if k in p else v
        return p
    return also
still = {"fr": (0., 0., 0., 0., 0.), "fl": (0., 0., 0., 0., 0.)}
SPEED["Walk"] = 1.05
make("Walk", {**KIND, **still, "z": -.040, "lean": 4., "go": 1.0, "rp": (.40, .22, 1.17), "rs": (.02, .16, 1.), "lp": (-.31, .06, .93)}, (34, "line", {}), loop=True,
     also=walking(34, 1.05, .60, .075, arm=.13, back=-.06, extra=lambda f: dict(rp=(0, .02 * wave(f, 34, 1, .25), .012 * wave(f, 34, 2, .4)), nod=-1.)))
def turning(n, rate, way, feet, duty=.62, high=.055, turn_=5., extra=None):
    """Turning on the spot, way 1 to his right: the foot on the floor stays where it is while he turns over it, then steps ahead of him."""
    whole = rate * n / 30 * duty
    def also(f):
        p = dict(z=.012 * wave(f, n, 2, .4), x=.012 * wave(f, n, 1, .02), yaw=way * turn_, twist=-way * turn_ * .4, look=way * 14.)
        for s in "rl":
            x, y, out = feet[s]
            t = (f / n + (0 if s == "r" else .5)) % 1
            u = t / duty if t < duty else (t - duty) / (1 - duty)
            a = whole * (.5 - u) if t < duty else whole * (-.5 + u * u * (3 - 2 * u))
            c, d = cos(radians(way * a)), sin(radians(way * a))
            p["f" + s] = (x * c + y * d, y * c - x * d, 0. if t < duty else high * sin(pi * u) ** .8, out - way * a, 0. if t < duty else 10 * sin(pi * u))
        for k, v in (extra(f) if extra else {}).items():
            p[k] = plus(p[k], v) if k in p else v
        return p
    return also
TURNS = {}
for name, way in (("TurnR", 1), ("TurnL", -1)):
    TURNS[name] = 110 * way
    make(name, {**KIND, **still, "z": -.030, "rp": (.40, .20, 1.15)}, (24, "line", {}), loop=True, also=turning(24, 110, way, {"r": (.145, -.02, -10.), "l": (-.145, .02, 10.)}, extra=lambda f: dict(nod=-1.)))
make("Greet", KIND, (16, "inout", dict(lp=(-.06, .33, 1.33), ls=(-.45, .10, .89), lk=(.86, .32, .40), le=(-.75, .10, -.75), lf=.15)),
     (34, "inout", dict(lean=24., y=-.045, z=-.02, nod=20., lp=(-.045, .385, 1.240))), (46, "line", dict(lean=25., nod=21.)),
     (62, "inout", dict(lean=2., y=0., z=0., nod=-3., tip=5., lp=(-.19, .46, 1.16), ls=(-.75, .35, .55), lk=(-.10, .95, .20), lf=.05)),
     (74, "line", dict(tip=6., lp=(-.20, .475, 1.15))), (92, "inout", {k: KIND[k] for k in ("lean", "nod", "tip", "lp", "ls", "lk", "lf", "le")}))
NOTE["Greet"] = "The left hand goes to the little lamp on his breast, he bows, then it opens towards you."
# The hook is 2.10 m up, .36 m ahead of him and .26 m to his left.
make("HangLamp", KIND, (10, "inout", dict(lp=(-.17, .19, 1.02), lf=.9, ls=(.5, .8, .2), lk=(.3, .4, -.8), nod=16., look=-14.)),
     (26, "inout", dict(lp=(-.20, .42, 1.42), ls=(.35, .55, .75), lk=(-.25, .85, .50), le=(-.8, .0, -.6), nod=2., look=-16., lean=-2.)),
     (46, "inout", dict(lp=(-.26, .36, 2.095), ls=(.75, .20, .62), lk=(-.10, .30, .95), lean=-3., side=6., nod=-26., look=-24., y=.02, z=.035, hr=20., hl=24., shrug=7., roll=-2.)),
     (54, "line", dict(z=.040, small=1.)), (58, "inout", dict(lf=.15, lp=(-.262, .345, 2.075))),
     (76, "inout", dict(lp=(-.27, .30, 1.30), ls=(.10, .75, .65), lk=(-.2, .9, .2), z=0., y=0., hr=0., hl=0., lean=0., side=0., shrug=0., roll=0., nod=-22., look=-22.)), (100, "line", dict(nod=-20., tip=4.)),
     (120, "inout", {k: KIND[k] for k in ("lp", "ls", "lk", "le", "lf", "nod", "look", "tip")}))
NOTE["HangLamp"] = "LK_SmallLamp is on from frame 8: it comes out from under his cloak. From frame 54 it hangs still at 2.10 m; leave a lamp of the stage there and switch it off."

# ==== first part: the pole =======================================================================================================================
crown_ = dict(apart=.16, crook=-4.)
POLE = {**BASE, **crown_, "z": -.055, "lean": 7., "twist": 16., "yaw": 8., "y": -.01, "rp": (.250, .330, 1.120), "rs": (.56, .70, .44), "rk": (.34, .46, -.82), "re": (.75, -.45, -.55), "hold": 1., "along": -.38, "le": (-.75, -.10, -.75),
        "fr": (.185, -.150, 0., -26., 0.), "fl": (-.140, .185, 0., 6., 0.), "nod": 5.}
back_to = lambda base, *leave: {k: v for k, v in base.items() if k not in ("fr", "fl", *leave)}
make("FightIdle", POLE, (80, "line", {}), loop=True,
     also=lambda f: dict(z=.010 * wave(f, 80), lean=1.6 * wave(f, 80, 1, .1), twist=2.5 * wave(f, 80, 1, .3), rp=(.012 * wave(f, 80, 1, .2), .010 * wave(f, 80), .014 * wave(f, 80, 1, .05)), rs=(.03 * wave(f, 80, 1, .35), 0, .02 * wave(f, 80)),
                         look=4 * wave(f, 80, 1, .6), apart=.05 * wave(f, 80, 1), wheel=13 * wave(f, 80, 1, .1), crook=3 * wave(f, 80, 1, .4), crooky=3 * wave(f, 80, 1, .7), cp=(0, 0, .012 * wave(f, 80, 1, .3)), gust=2.2 * wave(f, 80, 2)))
SPEED["FightWalk"] = 1.6
make("FightWalk", {**POLE, **still, "z": -.075, "go": 1.6}, (30, "line", {}), loop=True,
     also=walking(30, 1.6, .60, .075, bob=.018, turn_=5., back=-.06, extra=lambda f: dict(rp=(0, .015 * wave(f, 30, 1, .25), .012 * wave(f, 30, 2, .4)), wheel=8 * wave(f, 30), crook=2 * wave(f, 30, 2), apart=.03 * wave(f, 30))))

stand_ = {"r": (.175, -.130, -22.), "l": (-.140, .160, 6.)}
floating = lambda f, n: dict(wheel=8 * wave(f, n), crook=2 * wave(f, n, 2), apart=.03 * wave(f, n))
SPEED["FightBack"] = -1.3
make("FightBack", {**POLE, **still, "z": -.080, "lean": 9., "go": -1.3}, (28, "line", {}), loop=True, also=walking(28, -1.3, .62, .060, bob=.014, turn_=4., back=-.02, extra=lambda f: floating(f, 28)))
SIDEWAYS = {}
for name, way in (("FightSideR", 1), ("FightSideL", -1)):
    # One foot passes before the other: they stand one ahead of the other as in his guard.
    SPEED[name], SIDEWAYS[name] = 1.2, "to his right" if way > 0 else "to his left"
    make(name, {**POLE, "z": -.085, "fr": (.030, -.165, 0., -12., 0.), "fl": (-.030, .185, 0., 4., 0.)}, (20, "line", {}), loop=True,
         also=walking(20, 1.2, .62, .055, bob=.014, sway=.010, turn_=3., way=(way, 0), extra=lambda f, way=way: dict(floating(f, 20), side=way * 2.5)))
for name, way in (("FightTurnR", 1), ("FightTurnL", -1)):
    TURNS[name] = 130 * way
    make(name, {**POLE, **still, "z": -.080}, (22, "line", {}), loop=True, also=turning(22, 130, way, stand_, extra=lambda f: floating(f, 22)))

wound = dict(yaw=30., twist=44., lean=2., side=6., x=.05, y=-.07, z=-.10, rp=(.420, -.050, 1.270), rs=head_to(146, 12), rk=head_to(56, -20), slide=.46, along=-.44, le=(-.3, .6, -.75), look=-4., nod=4.)
def sweep(sign, f0):
    """The pole goes round him on a flat arc, from his right to his left (sign 1) or back; keys from frame f0 on."""
    out = []
    for df, a, r, tw, yw, far in ((0, 108, .36, 36, 24, .25), (2, 62, .44, 18, 14, .60), (4, 4, .50, -8, 0, .72), (6, -30, .50, -24, -8, .72), (9, -46, .47, -34, -14, .72)):
        a, tw, yw = a * sign, tw * sign, yw * sign
        c = (sin(radians(a)) * r * .80 + .10, cos(radians(a)) * r * .75 + .12, 1.20 - .02 * df)
        out.append((f0 + df, "flow", dict(rp=c, rs=head_to(a, -3 + df * .3), rk=head_to(a - 90 * sign, 0), twist=tw, yaw=yw, lean=13., side=0., x=0., y=.10, z=-.13, slide=.50, along=-.40, out=far)))
    return out
make("Swing", POLE, (13, "inout", wound), (19, "line", {**wound, "twist": 47., "rs": head_to(152, 14)}), *sweep(1, 21), (34, "out", dict(twist=-42., yaw=-18., rs=head_to(-62, 0), y=.08)), (40, "in", dict(out=0.)), (54, "inout", back_to(POLE)),
     steps_=[("l", 13, 21, (-.170, .360, 14), .07), ("l", 38, 48, POLE["fl"][:2] + (6.,), .06)], also=lambda f: dict(crook=-10 * max(0, 1 - abs(f - 24) / 8), wheel=26 * EASE["inout"](clamp((f - 18) / 14)) * (1 if f < 34 else clamp((54 - f) / 20))))
HITS["Swing"] = [dict(what="pole", bone="pole", tip="top", frames=(22, 26), damage=10), dict(what="lantern", bone="lamp", tip="lamp", frames=(24, 28), damage=18)]
left = dict(POLE, twist=-42., yaw=-18., lean=13., y=.08, z=-.13, rs=head_to(-62, 0), rk=head_to(-152, 0), rp=(-.170, .365, 1.02), slide=.50, out=.72, along=-.40, fl=(-.170, .360, 0., 14., 0.))
make("SwingBack", left, (10, "inout", dict(twist=-54., yaw=-28., rs=head_to(-126, 10), rk=head_to(144, 0), rp=(-.21, .06, 1.12), y=.02, lean=8., out=.05)), (14, "line", dict(rs=head_to(-134, 12), out=0.)), *sweep(-1, 15), (29, "out", dict(twist=42., yaw=18., rs=head_to(66, 2), y=.08)), (35, "in", dict(out=0.)), (48, "inout", back_to(POLE)),
     steps_=[("r", 9, 15, (.200, .05, -30), .05), ("r", 32, 41, POLE["fr"][:2] + (-26.,), .06), ("l", 36, 45, POLE["fl"][:2] + (6.,), .05)])
HITS["SwingBack"] = [dict(what="pole", bone="pole", tip="top", frames=(16, 20), damage=10), dict(what="lantern", bone="lamp", tip="lamp", frames=(18, 23), damage=18)]
NOTE["SwingBack"] = "Begins where Swing is at frame 33: go over there, without waiting for the end of Swing."
up_there = dict(yaw=0., twist=8., lean=-14., y=-.07, z=-.02, rp=(.150, -.020, 1.900), rs=(.10, -.78, .62), rk=(.05, .62, .78), slide=.40, along=-.46, le=(-.8, .4, -.2), re=(.9, .1, -.2), nod=-6., look=0.)
make("Drop", POLE, (15, "inout", {**up_there, "rs": (.08, .10, 1.), "rk": (.05, 1., -.1)}), (24, "inout", up_there), (26, "line", dict(rs=(.10, -.80, .60), y=-.08)),
     (28, "flow", dict(rp=(.12, .26, 1.84), rs=(.04, .05, 1.), rk=(0., 1., -.05), lean=6., y=.06, z=-.08)), (30, "flow", dict(rp=(.10, .54, 1.42), rs=(.02, .86, .50), rk=(0., .50, -.86), lean=26., y=.14, z=-.15, twist=2., out=.25)),
     (32, "flow", dict(rp=(.10, .58, 1.02), rs=(.0, 1., -.12), rk=(0., -.12, -1.), lean=36., y=.17, z=-.20, nod=8., out=.30)), (40, "out", dict(out=.0, lean=33., z=-.17, rp=(.10, .56, 1.03), rs=(.0, 1., -.14))), (57, "inout", back_to(POLE)),
     steps_=[("l", 22, 31, (-.150, .420, 8), .11), ("l", 42, 53, POLE["fl"][:2] + (6.,), .06)], also=lambda f: dict(crook=(10 if f < 27 else -14) * max(0, 1 - abs(f - (20 if f < 27 else 33)) / 7)))
HITS["Drop"] = [dict(what="pole and lantern", bone="lamp", tip="lamp", frames=(30, 33), damage=22)]
make("Prod", POLE, (9, "inout", dict(yaw=34., twist=26., lean=2., y=-.07, z=-.08, rp=(.330, .060, 1.240), rs=(.10, -.96, .22), rk=(.2, -.2, -1.), slide=-.22, along=-.30, look=0., le=(-.6, .5, -.7))), (12, "line", dict(y=-.09, rp=(.33, .04, 1.245))),
     (14, "flow", dict(yaw=10., twist=0., lean=14., y=.14, z=-.12, rp=(.17, .40, 1.17), rs=(.02, -.99, .10), along=-.20)), (16, "flow", dict(yaw=2., twist=-14., lean=18., y=.20, z=-.14, rp=(.13, .50, 1.14), rs=(.0, -1., .08), along=-.16)),
     (20, "out", dict(y=.18, rp=(.14, .47, 1.14))), (32, "inout", back_to(POLE)), steps_=[("l", 9, 15, (-.150, .400, 8), .06), ("l", 21, 30, POLE["fl"][:2] + (6.,), .05)])
HITS["Prod"] = [dict(what="foot of the pole", bone="pole", tip="foot", frames=(13, 16), damage=8)]
shut = dict(POLE, yaw=4., twist=4., lean=4., y=0., z=-.02, rp=(.300, .200, 1.600), rs=(.04, .62, .78), rk=(-1., .04, .0), re=(.9, -.35, -.35), slide=-.72, hold=0., nod=13., look=0., tip=-4.)
LAMP_UP = solve(shut)["link"] - Z * .30
press = dict(ls=(.10, .35, .93), lk=(.25, .90, -.10), lf=.10, le=(-.9, .1, -.5))
make("Shut", POLE, (20, "inout", {**back_to(shut), **press, "lp": tuple(LAMP_UP + V((-.22, -.02, .04)))}), (31, "inout", {"lp": tuple(LAMP_UP + V((-.085, .012, .02))), "nod": 17., "lean": 7.}), (35, "line", {"nod": 18.}),
     (38, "snap", dict(z=-.09, lean=12., nod=6., lf=.30, apart=.55)), (46, "line", dict(z=-.085, apart=.40)), (62, "inout", back_to(POLE)),
     steps_=[("r", 6, 16, (.150, -.03, -16), .05), ("l", 12, 20, (-.140, .08, 10), .04), ("r", 46, 55, POLE["fr"][:2] + (-26.,), .05), ("l", 50, 60, POLE["fl"][:2] + (6.,), .05)])
HITS["Shut"] = [dict(what="the arcs in the air, one every 6 frames from here on", bone=None, frames=(36, 36), damage=14)]
make("Ward", POLE, (6, "out", dict(rp=(.27, .24, 1.66), rs=head_to(80, 30), rk=(0., .85, .5), along=-.46, le=(-.8, .2, .1), z=-.12, lean=2., nod=-10., twist=6., yaw=0., cp=(0., 0., .16), apart=.0, crook=-2.)), (9, "line", dict(cp=(0., 0., .18), wheel=22.)), (24, "inout", {**back_to(POLE), "wheel": 0.}))
NOTE["Ward"] = "The answer to a blow from above (D48): the points of the crown go up at frame 2 and are highest from 6 to 9."

def family(prefix, base, carry, floats=False):
    """Struck, thrown open, open, and up again: the same for each of his three looks."""
    fr, fl = base["fr"], base["fl"]
    make(prefix + "Hit", base, (3, "out", dict(lean=base["lean"] - 13, twist=base["twist"] - 16, y=base["y"] - .04, nod=base["nod"] - 9, tip=7., apart=base["apart"] + .35, flap=.25)), (15, "inout", back_to(base)))
    wide = dict(yaw=10., twist=-6., lean=-17., side=-8., y=-.10, x=-.03, z=base["z"] - .075, hold=0., rp=(.655, .060, 1.150), rs=(.35, .45, .82) if carry else (.62, .10, .78), rk=(.85, .3, -.2) if carry else (.70, .10, -.5), re=(.5, -.8, -.4), slide=0.,
                lp=(-.640, .020, 1.215), ls=(-.55, .35, .75), lk=(-.80, .25, .35), le=(-.4, -.8, -.4), lf=1. if carry == 1 else .12, rf=.12 if carry == 3 else 1., look=-14., nod=-15., tip=-10., flap=1.,
                cp=(.04, -.27, -.20), crook=56., crooky=-14., apart=.75, droop=.15, wheel=16., carry=float(carry))
    if floats:
        wide.update(rise=0., carry=4., free=(.52, .58, .565), z=-.13, hr=0., hl=0., weight=1., gust=0., flare=0., calm=1., aim=1., aimv=(0., 0., -1.))
    else:
        first_steps = [("r", 3, 11, (.215, -.300, -30), .06), ("l", 9, 17, (-.190, .110, 16), .05)]
    first = {**wide, "lean": -25., "z": wide["z"] + .03, "y": -.15, "droop": .1, "apart": 1.4, "nod": -24.}
    low = dict(fr=(.215, -.300, 0., -30., 0.), fl=(-.190, .110, 0., 16., 0.))
    if floats:
        # The light goes out and he comes down on his feet.
        make(prefix + "Reel", base, (7, "out", {**first, "rise": .10, "free": (.44, .46, 1.30), "fr": (.19, -.24, .02, -20., 30.), "fl": (-.17, .06, .04, 12., 26.)}), (12, "in", {**first, "free": (.50, .56, .60), "z": -.10, **low}), (24, "inout", {**wide, **low}))
    else:
        make(prefix + "Reel", base, (6, "out", first), (20, "inout", wide), steps_=first_steps)
    here = {**base, **wide, **low}
    make(prefix + "Open", here, (44, "line", {}), loop=True, also=lambda f: dict(x=.030 * wave(f, 44), y=.018 * wave(f, 44, 1, .25), z=-.012 + .012 * wave(f, 44, 2), side=5 * wave(f, 44, 1, .1), lean=3 * wave(f, 44, 2, .2), nod=5 * wave(f, 44, 2, .4), tip=5 * wave(f, 44, 1, .3), rp=(.0, .02 * wave(f, 44), .03 * wave(f, 44, 1, .2)),
         lp=(0, .02 * wave(f, 44, 1, .5), .035 * wave(f, 44, 1, .6)), cp=(.02 * wave(f, 44, 1, .3), .02 * wave(f, 44), 0), crook=5 * wave(f, 44, 1, .2), crooky=5 * wave(f, 44, 1, .45)))
    gather = dict(z=-.17, lean=9., nod=8., flap=.6, apart=.5, droop=.1)
    if floats:
        make(prefix + "Rally", here, (10, "inout", {**gather, "rp": (.50, .42, .98), "rs": (.1, .5, .85), "rk": (.3, .8, -.5), "lp": (-.46, .36, 1.0)}), (12, "line", dict(carry=4.)), (24, "inout", {**base, "rise": .22, "calm": .6}), (32, "inout", dict(base)))
    else:
        make(prefix + "Rally", here, (9, "inout", gather), (24, "inout", back_to(base)), steps_=[("r", 6, 15, (*fr[:2], fr[3]), .06), ("l", 12, 20, (*fl[:2], fl[3]), .05)])
    NOTE[prefix + "Reel"] = f"Everything goes through from frame 4 on. Then {prefix}Open for as long as he is open, and {prefix}Rally."
family("", POLE, 0)

exec(compile((ROOT / "poses2.py").read_text(encoding="utf-8"), "poses2.py", "exec"))
