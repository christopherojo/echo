"""The rest of what he does: the hooks, the crown, the end, and how he comes in. Run by poses.py."""
# ---- the pole breaks: what is left are the hooks -----------------------------------------------------------------------------------------------
HOOKS = {**BASE, **crown_, "apart": .30, "carry": 1., "z": -.095, "lean": 15., "twist": 6., "yaw": 0., "y": .0, "rp": (.205, .420, 1.190), "rs": (-.30, .30, .90), "rk": (.20, .95, -.20), "re": (.80, -.35, -.55), "rf": 1.,
         "lp": (-.245, .345, 1.085), "ls": (.25, .35, .90), "lk": (-.15, .95, -.25), "lf": 1., "le": (-.80, -.35, -.55), "fr": (.200, -.190, 0., -30., 0.), "fl": (-.170, .190, 0., 8., 0.), "nod": 6.}
snap_ = dict(yaw=0., twist=0., lean=6., y=0., z=-.07, rp=(.20, .46, 1.300), rs=(.99, .05, .10), rk=(.0, .95, -.2), hold=1., along=-.40, slide=.0, le=(-.8, -.2, -.6), look=0., nod=10.)
make("Part", POLE, (16, "inout", snap_), (28, "line", {**snap_, "rp": (.20, .43, 1.27), "nod": 13., "z": -.10, "along": -.42, "apart": .05}),
     (30, "snap", dict(hold=0., rp=(.36, .44, 1.28), rs=(.75, .1, .65), lp=(-.36, .44, 1.28), ls=(-.75, .1, .65), lk=(.0, .95, -.2), lf=1., le=(-.8, -.3, -.5), nod=0., lean=0., apart=.8, carry=.15)),
     (40, "out", dict(rp=(.60, .18, 1.52), rs=(.55, .0, .83), rk=(.60, .7, -.4), lp=(-.60, .18, 1.52), ls=(-.55, .0, .83), lk=(-.60, .7, -.4), lean=-10., nod=-8., carry=.80, z=-.06)),
     (52, "inout", dict(rp=(.52, .20, 1.35), lp=(-.52, .20, 1.35), carry=1., lean=0.)), (72, "inout", back_to(HOOKS)), steps_=[("r", 28, 36, (*HOOKS["fr"][:2], -30.), .05), ("l", 54, 64, (*HOOKS["fl"][:2], 8.), .05)])
NOTE["Part"] = "At frame 30 the pole snaps: LK_Pole off, LK_Hooks on. The lantern drops to his belt by 44."
make("HooksIdle", HOOKS, (48, "line", {}), loop=True, also=lambda f: dict(z=.014 * wave(f, 48, 2), x=.018 * wave(f, 48), roll=1.5 * wave(f, 48), lean=1.5 * wave(f, 48, 2, .2), twist=5 * wave(f, 48, 1, .2), rp=(.015 * wave(f, 48), .025 * wave(f, 48, 1, .2), .022 * wave(f, 48, 2, .1)),
     lp=(.015 * wave(f, 48), -.025 * wave(f, 48, 1, .2), .022 * wave(f, 48, 2, .35)), apart=.05 * wave(f, 48), wheel=10 * wave(f, 48, 1, .1), crook=3 * wave(f, 48, 1, .4), cp=(0, 0, .012 * wave(f, 48, 1, .3)), gust=2. * wave(f, 48, 2)))
SPEED["Run"] = 6.5
make("Run", {**HOOKS, **still, "z": -.135, "lean": 25., "nod": 4., "go": 5.5, "y": .02, "rp": (.36, .14, 1.02), "rs": (.15, .75, .62), "rk": (.35, .55, -.75), "lp": (-.36, .14, 1.02), "ls": (-.15, .75, .62), "lk": (-.35, .55, -.75), "crook": -14., "cp": (0., -.05, .0)}, (18, "line", {}), loop=True,
     also=walking(18, 6.5, .30, .20, bob=.035, sway=.010, turn_=9., heel=46., back=-.10, wide=.095, extra=lambda f: dict(rp=(-.05 * abs(wave(f, 18, 1, .25)), -.24 * wave(f, 18, 1, .25), -.10 * wave(f, 18, 1, .20)), lp=(.05 * abs(wave(f, 18, 1, .25)), .24 * wave(f, 18, 1, .25), .10 * wave(f, 18, 1, .20)), crook=3 * wave(f, 18, 2))))
cross = dict(yaw=0., twist=0., lean=6., y=-.06, z=-.13, rp=(-.150, .300, 1.360), rs=(-.65, .15, .75), rk=(-.55, .75, -.30), re=(.75, .15, -.60), lp=(.150, .340, 1.310), ls=(.65, .15, .75), lk=(.55, .75, -.30), le=(-.75, .15, -.60), nod=8.)
SPEED["HooksWalk"] = 2.4
make("HooksWalk", {**HOOKS, **still, "z": -.090, "lean": 13., "go": 2.4}, (24, "line", {}), loop=True, also=walking(24, 2.4, .54, .085, bob=.020, turn_=6., back=-.05, heel=14., extra=lambda f: floating(f, 24)))
for name, way in (("HooksTurnR", 1), ("HooksTurnL", -1)):
    TURNS[name] = 200 * way
    make(name, {**HOOKS, **still, "z": -.090}, (16, "line", {}), loop=True, also=turning(16, 200, way, stand_, high=.065, extra=lambda f: floating(f, 16)))
make("Both", HOOKS, (12, "inout", cross), (18, "inout", dict(look=22.)), (24, "inout", dict(look=-22., y=-.09, lean=2.)), (26, "line", dict(look=-10.)),
     (28, "flow", dict(look=0., rp=(.18, .50, 1.46), rs=(.30, .55, .78), rk=(.45, .85, .1), lp=(-.18, .50, 1.46), ls=(-.30, .55, .78), lk=(-.45, .85, .1), lean=14., y=.08)),
     (30, "flow", dict(rp=(.44, .50, 1.40), rs=(.35, .90, .15), rk=(.40, .40, -.80), lp=(-.44, .50, 1.40), ls=(-.35, .90, .15), lk=(-.40, .40, -.80), lean=20., y=.13)),
     (36, "out", dict(rp=(.52, .42, 1.30), lp=(-.52, .42, 1.30), lean=17.)), (44, "inout", dict(lean=-4., y=-.05, rp=(.36, .42, 1.24), lp=(-.36, .42, 1.24))), (56, "inout", back_to(HOOKS)), steps_=[("l", 20, 29, (-.200, .400, 12), .09), ("l", 40, 51, (*HOOKS["fl"][:2], 8.), .06)])
HITS["Both"] = [dict(what="both hooks", bone="hook_r, hook_l", tip="hook", frames=(28, 32), damage=20, reach=6.0)]
NOTE["Both"] = "The hooks leave his hands at frame 28. In the clip they stay in his fists: from 28 to 44 the game itself moves the bones hook_r and hook_l, after the animation, out to the two of you and back."
strung = {**HOOKS, "z": -.15, "lean": -13., "y": -.12, "twist": 0., "rp": (.560, .270, 1.330), "rs": (.40, .80, .10), "rk": (.70, .55, -.40), "re": (.4, -.5, -.8), "lp": (-.560, .270, 1.330), "ls": (-.40, .80, .10), "lk": (-.70, .55, -.40), "le": (-.4, -.5, -.8), "nod": -10., "flap": 1.,
          "apart": .75, "droop": .15, "crook": 58., "cp": (0., -.27, -.20), "fr": (.215, .050, 0., -24., 0.), "fl": (-.215, .110, 0., 24., 0.)}
make("Strung", strung, (40, "line", {}), loop=True, also=lambda f: dict(x=.035 * wave(f, 40), y=.03 * wave(f, 40, 2, .1), twist=9 * wave(f, 40), side=5 * wave(f, 40, 1, .1), nod=7 * wave(f, 40, 2, .3), tip=6 * wave(f, 40, 1, .3), rp=(.012 * wave(f, 40, 4), .02 * wave(f, 40), .02 * wave(f, 40, 2)),
     lp=(.012 * wave(f, 40, 4), -.02 * wave(f, 40), .02 * wave(f, 40, 2, .5)), crooky=6 * wave(f, 40), crook=4 * wave(f, 40, 1, .3)))
NOTE["Strung"] = "After Both, when both of you parried: he hangs between the two tight chains. Blend in over 5 frames; HooksRally ends it."
def cut(q, f0, y):
    """One cut with one hook, from outside and above to the other side and low; q 1 with the right."""
    a = "r" if q > 0 else "l"
    v = lambda x, y_, z: (x * q, y_, z)
    return [(f0, "flow", {a + "p": v(.50, .32, 1.62), a + "s": v(.45, .20, .87), a + "k": v(.2, .9, .4), "twist": 30. * q, "yaw": 10. * q, "lean": 8., "y": y - .06}),
            (f0 + 2, "flow", {a + "p": v(.24, .62, 1.38), a + "s": v(-.10, .75, .65), a + "k": v(-.55, .55, -.62), "twist": 4. * q, "yaw": 2. * q, "lean": 18., "y": y}),
            (f0 + 4, "flow", {a + "p": v(-.16, .54, 1.04), a + "s": v(-.70, .65, .05), a + "k": v(-.55, -.45, -.70), "twist": -26. * q, "yaw": -10. * q, "lean": 24., "y": y + .04})]
make("Dance", HOOKS, (8, "inout", dict(twist=36., yaw=14., lean=4., rp=(.52, .02, 1.60), rs=(.60, -.30, .74), rk=(.3, .8, .5), re=(.8, -.4, .2), y=-.05, z=-.11, look=0.)), (13, "line", dict(rp=(.52, .0, 1.62), twist=38.)), *cut(1, 14, .08),
     (24, "inout", dict(twist=-40., lp=(-.52, .02, 1.60), ls=(-.60, -.30, .74), lk=(-.3, .8, .5), le=(-.8, -.4, .2), lean=8., rp=(.02, .42, 1.06), rs=(-.45, .55, .70), rk=(-.2, .9, -.3), re=(.8, -.35, -.55))), *cut(-1, 25, .16),
     (36, "inout", dict(twist=0., yaw=0., lean=-9., y=.05, z=-.03, rp=(.34, .14, 1.98), rs=(.25, -.50, .83), rk=(.0, .85, .5), re=(.9, .3, -.1), lp=(-.34, .14, 1.98), ls=(-.25, -.50, .83), lk=(-.0, .85, .5), le=(-.9, .3, -.1), nod=-4.)), (47, "line", dict(lean=-13., y=.02, rp=(.34, .09, 1.985), lp=(-.34, .09, 1.985))),
     (49, "flow", dict(rp=(.26, .56, 1.72), rs=(.05, .62, .78), rk=(.0, .78, -.62), lp=(-.26, .56, 1.72), ls=(-.05, .62, .78), lk=(.0, .78, -.62), lean=12., y=.20, z=-.10)), (51, "flow", dict(rp=(.19, .72, 1.06), rs=(.0, .95, -.30), rk=(.0, -.30, -.95), lp=(-.19, .72, 1.06), ls=(.0, .95, -.30), lk=(.0, -.30, -.95), lean=36., y=.28, z=-.20, nod=8.)),
     (58, "out", dict(lean=33., rp=(.19, .68, 1.04), lp=(-.19, .68, 1.04))), (76, "inout", back_to(HOOKS)),
     steps_=[("r", 6, 14, (.190, .10, -20), .06), ("l", 18, 26, (-.180, .43, 10), .07), ("r", 28, 35, (.190, .19, -18), .05), ("l", 43, 51, (-.180, .56, 8), .10), ("l", 58, 68, (*HOOKS["fl"][:2], 8.), .07), ("r", 64, 74, (*HOOKS["fr"][:2], -30.), .06)])
HITS["Dance"] = [dict(what="right hook", bone="hook_r", tip="hook", frames=(14, 18), damage=12), dict(what="left hook", bone="hook_l", tip="hook", frames=(25, 29), damage=12), dict(what="both hooks", bone="hook_r, hook_l", tip="hook", frames=(48, 52), damage=20)]
make("Snatch", HOOKS, (12, "inout", dict(z=-.40, lean=44., y=-.10, twist=0., nod=12., rp=(.30, .44, .40), rs=(.80, .55, .05), rk=(-.50, .80, .10), re=(.8, -.5, .1), lp=(-.30, .44, .40), ls=(-.80, .55, .05), lk=(.50, .80, .10), le=(-.8, -.5, .1))), (17, "line", dict(z=-.43, lean=47.)),
     (20, "flow", dict(z=-.20, lean=16., y=-.07, rp=(.56, .22, .92), rs=(.75, .45, .45), rk=(.45, .3, -.8), lp=(-.56, .22, .92), ls=(-.75, .45, .45), lk=(-.45, .3, -.8), nod=2.)), (22, "flow", dict(z=-.08, lean=-6., rp=(.62, .02, 1.46), rs=(.55, .10, .83), rk=(.75, .5, -.2), lp=(-.62, .02, 1.46), ls=(-.55, .10, .83), lk=(-.75, .5, -.2), nod=-6.)),
     (28, "out", dict(lean=-9., rp=(.60, -.03, 1.52), lp=(-.60, -.03, 1.52))), (43, "inout", back_to(HOOKS)), steps_=[("r", 2, 10, (.250, -.120, -38), .05), ("l", 5, 13, (-.250, .120, 26), .05), ("r", 28, 36, (*HOOKS["fr"][:2], -30.), .05), ("l", 32, 41, (*HOOKS["fl"][:2], 8.), .05)])
HITS["Snatch"] = [dict(what="the chain in loops on the floor", bone=None, frames=(18, 22), damage=10, reach=2.3, height=.35)]
def whirl(f):
    """His right hand goes round over his head, faster and faster, up to frame 42."""
    k = clamp((f - 10) / 6) * clamp((44 - f) / 3)
    a = 2 * pi * 4.5 * clamp((f - 10) / 32) ** 1.55
    return dict(rp=(.10 * cos(a) * k, .10 * sin(a) * k, .02 * k * sin(a)), side=3 * cos(a) * k, lean=3 * sin(a) * k)
make("Bind", HOOKS, (11, "inout", dict(z=-.05, lean=-4., y=-.03, rp=(.22, .10, 2.03), rs=(.30, .35, .88), rk=(.75, .30, -.35), re=(.9, .3, -.1), lp=(-.42, .42, 1.12), ls=(-.35, .55, .75), nod=-4., look=0.)), (39, "line", dict(z=-.09, lean=-8., y=-.07)),
     (42, "flow", dict(rp=(.22, .56, 1.70), rs=(.05, .85, .50), rk=(.1, .5, -.85), lean=14., y=.10, twist=-14.)), (45, "flow", dict(rp=(.10, .66, 1.34), rs=(-.05, .98, .0), rk=(.0, .0, -1.), lean=20., y=.12, twist=-22.)), (60, "inout", back_to(HOOKS)), also=whirl,
     steps_=[("l", 33, 42, (-.180, .400, 8), .09), ("l", 47, 57, (*HOOKS["fl"][:2], 8.), .05)])
HITS["Bind"] = [dict(what="the chain lands and ties you", bone="hook_r", tip="hook", frames=(42, 45), damage=0, reach=19.0)]
make("Hop", HOOKS, (5, "inout", dict(z=-.22, lean=20.)), (12, "out", dict(rise=.52, z=-.02, lean=12., rp=(.55, .16, 1.42), lp=(-.55, .16, 1.42), fr=(.16, -.02, .16, -18., 40.), fl=(-.15, .20, .22, 8., 24.), nod=18.)),
     (20, "in", dict(rise=0., z=-.12, lean=16., fr=HOOKS["fr"], fl=HOOKS["fl"])), (23, "out", dict(z=-.24, lean=24.)), (34, "inout", back_to(HOOKS)))
down_ = {**HOOKS, "z": -.425, "y": -.10, "lean": 62., "tilt": 24., "twist": 6., "rp": (.270, .660, .085), "rs": (-.30, .95, .03), "rk": (.95, .30, .02), "re": (.9, -.3, .2), "lp": (-.250, .580, .085), "ls": (.40, .90, .03), "lk": (-.90, .40, .02), "le": (-.9, -.3, .2), "nod": -12., "look": 10., "flap": 1.,
         "apart": .9, "droop": .2, "crook": 12., "crooky": 14., "cp": (.10, -.38, -.22), "fr": (.165, -.615, 0., -10., 72.), "fl": (-.155, -.540, 0., 8., 72.)}
make("Trip", HOOKS, (4, "out", dict(fr=(.17, -.36, .10, -16., 40.), fl=(-.15, -.16, .12, 8., 34.), lean=30., y=.06, z=-.10, rp=(.46, .52, 1.20), lp=(-.46, .52, 1.20), nod=-10., apart=.7)), (11, "in", {**down_, "z": -.38, "lean": 58.}), (15, "out", {**down_, "z": -.440, "lean": 65.}), (26, "inout", dict(down_)))
make("TripOpen", down_, (44, "line", {}), loop=True, also=lambda f: dict(z=.018 * wave(f, 44, 1), lean=4 * wave(f, 44, 1, .1), side=3 * wave(f, 44), nod=7 * wave(f, 44, 1, .4), tip=5 * wave(f, 44), crook=4 * wave(f, 44, 1, .2), cp=(.02 * wave(f, 44), 0, .015 * wave(f, 44, 1, .3))))
make("TripEnd", down_, (10, "inout", dict(lean=34., tilt=6., z=-.40, y=-.02, rp=(.38, .52, .62), rs=(-.1, .6, .8), rk=(.2, .9, -.2), lp=(-.38, .48, .62), ls=(.1, .6, .8), lk=(-.2, .9, -.2), fl=(-.170, .190, 0., 8., 0.), fr=(.18, -.42, 0., -20., 60.), nod=0., flap=.5, apart=.5, droop=.1)), (26, "inout", dict(HOOKS)))
NOTE["Trip"] = "Everything goes through from frame 11 on. Then TripOpen for as long as he is open, and TripEnd."
family("Hooks", HOOKS, 1)

# ==== third part: the crown ======================================================================================================================
AIR = {**BASE, "carry": 3., "rise": .16, "z": -.02, "lean": -2., "cp": (0., -.02, .50), "apart": .55, "crook": 0., "weight": .34, "flare": 15., "aimv": (0., 0., -1.), "flap": 0., "rp": (.420, .200, 1.180), "rs": (.15, .55, .80), "rk": (.35, .60, -.70), "re": (.6, -.6, -.6), "rf": .10,
       "lp": (-.420, .200, 1.180), "ls": (-.15, .55, .80), "lk": (-.35, .60, -.70), "lf": .10, "le": (-.6, -.6, -.6), "fr": (.105, -.120, 0., -8., 42.), "fl": (-.100, .035, .05, 8., 34.), "nod": -8., "gust": 1.5}
hover = lambda f, n: dict(rise=.035 * wave(f, n), gust=3.0 * wave(f, n, 2, .1), wheel=12 * wave(f, n, 1, .2), apart=.08 * wave(f, n, 1, .4), crook=4 * wave(f, n, 1, .1), crooky=4 * wave(f, n, 1, .35))
make("Rise", HOOKS, (10, "inout", dict(lean=20., z=-.16, nod=22., rp=(.42, .22, .86), lp=(-.42, .22, .86), rs=(.1, .7, .6), ls=(-.1, .7, .6))), (15, "out", dict(rf=.1, lf=.1, lean=12., rp=(.44, .16, .90), lp=(-.44, .16, .90))),
     (28, "inout", dict(rp=(.36, -.02, 1.06), rs=(.2, .6, .75), rk=(.4, -.3, -.85), re=(.7, -.7, .1), rf=1., yaw=8., twist=22., look=20., nod=18., lp=(-.36, .20, 1.02))), (32, "line", dict(carry=1.96)),
     (48, "inout", dict(rp=(.10, .30, 2.02), rs=(.35, .2, .9), rk=(.2, .6, .75), re=(.9, .2, -.3), lp=(-.13, .30, 1.98), ls=(-.35, .2, .9), lk=(-.2, .6, .75), le=(-.9, .2, -.3), lf=.15, twist=0., yaw=0., look=0., nod=-22., lean=-6., z=-.01, y=0., cp=(0., .10, .42), hr=20., hl=20.)),
     (56, "inout", dict(carry=3., rp=(.12, .24, 2.05), lp=(-.14, .24, 2.03), apart=.05, crook=0.)),
     (60, "snap", dict(rise=.10, gust=20., flare=26., weight=.2, apart=1.5, rf=.05, lf=.05, rp=(.56, .20, 1.80), lp=(-.56, .20, 1.80), lean=-14., nod=-30., re=(.6, -.6, -.4), le=(-.6, -.6, -.4))),
     (74, "inout", {**back_to(AIR), "fr": AIR["fr"], "fl": AIR["fl"], "hr": 0., "hl": 0., "rise": .24, "gust": 6., "flare": 12., "rp": (.60, .12, 1.42), "lp": (-.60, .12, 1.42), "lean": -10., "nod": -18.}), (92, "inout", dict(AIR)))
NOTE["Rise"] = "He lets the hooks fall at frame 13 (LK_Hooks off; let two loose ones drop). He takes the lantern from his belt and hangs it into the crown. At frame 60 LK_FightShreds comes on."
make("CrownIdle", AIR, (90, "line", {}), loop=True, also=lambda f: {**hover(f, 90), "lean": 2 * wave(f, 90, 1, .3), "side": 2 * wave(f, 90, 1, .1), "rp": (.02 * wave(f, 90, 1, .2), .02 * wave(f, 90), .04 * wave(f, 90, 1, .15)), "lp": (-.02 * wave(f, 90, 1, .3), .02 * wave(f, 90, 1, .1), .04 * wave(f, 90, 1, .3)),
     "look": 6 * wave(f, 90, 1, .6), "nod": 3 * wave(f, 90, 1, .5), "fr": (0, .03 * wave(f, 90, 1, .2), 0, 0, 5 * wave(f, 90)), "fl": (0, .03 * wave(f, 90, 1, .6), .01 * wave(f, 90), 0, 5 * wave(f, 90, 1, .4))})
SPEED["CrownMove"] = 3.0
make("CrownMove", {**AIR, "lean": 15., "nod": -2., "go": 3.2, "rp": (.46, -.02, 1.08), "lp": (-.46, -.02, 1.08), "fr": (.105, -.330, .04, -8., 52.), "fl": (-.100, -.200, .02, 8., 46.)}, (60, "line", {}), loop=True,
     also=lambda f: {**hover(f, 60), "fr": (0, .05 * wave(f, 60), 0, 0, 0), "fl": (0, .05 * wave(f, 60, 1, .5), 0, 0, 0), "rp": (0, .02 * wave(f, 60), .03 * wave(f, 60, 1, .2)), "lp": (0, .02 * wave(f, 60, 1, .1), .03 * wave(f, 60, 1, .3))})
light = dict(rise=.26, lean=-7., nod=-20., rp=(.460, .160, 1.900), rs=(.55, -.25, .80), rk=(-.05, .10, 1.), re=(.8, -.3, -.4), lp=(-.460, .160, 1.900), ls=(-.55, -.25, .80), lk=(.05, .10, 1.), le=(-.8, -.3, -.4), rf=.05, lf=.05, apart=.95, cp=(0., -.02, .60), gust=3., flare=20.)
make("BeamStart", AIR, (14, "inout", dict(lean=12., nod=16., rp=(.16, .34, 1.34), lp=(-.16, .34, 1.34), rise=.10, apart=.1, cp=(0., -.02, .46))), (24, "line", dict(lean=14.)), (36, "out", light))
make("Beam", {**AIR, **light}, (60, "line", {}), loop=True, also=lambda f: {**hover(f, 60), "lean": 2 * wave(f, 60), "rp": (.02 * wave(f, 60), 0, .02 * wave(f, 60, 1, .2)), "lp": (-.02 * wave(f, 60), 0, .02 * wave(f, 60, 1, .3)), "nod": 3 * wave(f, 60, 1, .2)})
make("BeamEnd", {**AIR, **light}, (24, "inout", dict(AIR)))
HITS["Beam"] = [dict(what="the two beams, turned by the game", bone="lamp", tip="lamp", frames=(0, 60), damage=14, reach=19.0)]
make("LightLamp", AIR, (12, "inout", dict(lp=(-.06, .33, 1.33), ls=(-.45, .10, .89), lk=(.86, .32, .40), le=(-.75, .10, -.75), lf=.15, nod=0.)), (21, "inout", dict(lean=22., nod=18., lp=(-.045, .385, 1.240), rise=.10)), (25, "line", {}),
     (36, "inout", dict(lean=-6., nod=-18., rise=.20, lp=(-.24, .46, 1.80), ls=(-.60, -.10, .80), lk=(-.10, .55, .83), le=(-.8, .1, -.5), lf=.02)), (51, "inout", dict(AIR)))
HITS["LightLamp"] = [dict(what="the lamp goes up from his left hand", bone="hand_l", tip=None, frames=(34, 36), damage=0, reach=12.0)]
NOTE["LightLamp"] = "The bow is the one from Greet."
reach_ = dict(flare=22., rp=(.600, .330, 1.560), rs=(.25, -.15, .95), rk=(.62, .75, .20), re=(.7, -.2, -.7), lp=(-.600, .330, 1.560), ls=(-.25, -.15, .95), lk=(-.62, .75, .20), le=(-.7, -.2, -.7), rf=.0, lf=.0, lean=10., nod=-2., rise=.14, apart=.9)
def tremble(f, shift=0.):
    k = clamp((f - 27) / 8) * clamp((88 - f) / 8)
    return (.008 * wave(f, 7, 1, shift) * k, .03 * wave(f, 22, 1, shift * 1.6) * k, 0)
make("Grasp", AIR, (16, "inout", dict(rp=(.20, .26, 1.32), lp=(-.20, .26, 1.32), rf=.9, lf=.9, lean=-8., rise=.22, nod=2.)), (22, "line", {}), (27, "out", reach_), (60, "inout", dict(rp=(.53, .42, 1.46), lp=(-.53, .42, 1.46), lean=2., rf=.25, lf=.25, flare=8.)),
     (88, "inout", dict(rp=(.42, .44, 1.38), lp=(-.42, .44, 1.38), lean=-6., rf=.35, lf=.35, nod=4.)), (91, "line", dict(rp=(.52, .36, 1.40), lp=(-.52, .36, 1.40), rf=.0, lf=.0, lean=-10.)),
     (94, "out", dict(rp=(.09, .46, 1.36), rs=(-.1, .2, .97), rk=(-.55, .8, .1), lp=(-.09, .44, 1.30), ls=(.1, .2, .97), lk=(.55, .8, .1), rf=1., lf=1., lean=20., nod=8., apart=.1)), (102, "line", dict(lean=22.)), (123, "inout", dict(AIR)), also=lambda f: dict(rp=tremble(f), lp=tremble(f, .3)))
HITS["Grasp"] = [dict(what="the pull", bone="hand_r, hand_l", tip=None, frames=(27, 93), damage=4, reach=12.0), dict(what="his hands close", bone="hand_r, hand_l", tip=None, frames=(93, 96), damage=24, reach=2.6)]
def eight(f):
    """The lantern in an eight in front of him on a chain of light: four times through the middle, at 18, 30, 42 and 54."""
    k = clamp((f - 12) / 4) * clamp((62 - f) / 6)
    s = cos(pi * (f - 18) / 12 + pi / 2)                                       # 0 at 18, 30, 42, 54, the other way each time
    p = dict(rp=(.36 * s * k, .10 * (1 - abs(s)) * k, .16 * (s * s - .35) * k), twist=30 * s * k, yaw=10 * s * k)
    p["aim"] = k
    p["aimv"] = tuple(V(head_to(112 * cos(pi * (f - 18.6) / 12 + pi / 2), -8 + 34 * (s * s) * (1 if s > 0 else .8))))
    return p
make("Flail", {**AIR, "aimv": (0., 0., 0.)}, (8, "inout", dict(rp=(.16, .20, 2.06), rs=(.3, .3, .9), rk=(.1, .5, .85), re=(.9, .2, -.3), rf=.4, nod=-16.)), (10, "line", dict(rf=1., carry=2.02)),
     (16, "inout", dict(rp=(.12, .48, 1.42), rs=(.2, .6, .75), rk=(.3, .85, -.4), re=(.8, -.3, -.5), nod=2., lean=10., carry=2., lp=(-.50, .02, 1.30), rise=.12, out=.70)), (56, "line", {}), (64, "inout", dict(out=0., calm=1.)), (70, "inout", dict(rp=(.16, .20, 2.06), rs=(.3, .3, .9), rk=(.1, .5, .85), re=(.9, .2, -.3), lean=0.)),
     (72, "line", dict(carry=3.)), (86, "inout", {**AIR, "aimv": (0., 0., 0.)}), also=eight)
HITS["Flail"] = [dict(what=f"lantern, stroke {i + 1}", bone="lamp", tip="lamp", frames=(16 + 12 * i, 20 + 12 * i), damage=12) for i in range(4)]
family("Crown", AIR, 3, floats=True)

# ---- the end -----------------------------------------------------------------------------------------------------------------------------------------
knees = {**BASE, "flap": 1., "carry": 4., "free": (.62, .42, .565), "calm": 1., "aim": 1., "aimv": (0., 0., -1.), "z": -.365, "y": -.02, "lean": 15., "nod": 26., "apart": .10, "droop": .06, "held": 1., "heldp": (0., .335, 1.020), "crook": -24., "rp": (.215, .350, .985), "rs": (.05, .80, .60), "rk": (-.62, .70, -.30), "re": (.8, -.5, -.4), "rf": .55,
         "lp": (-.215, .350, .985), "ls": (-.05, .80, .60), "lk": (.62, .70, -.30), "le": (-.8, -.5, -.4), "lf": .55, "fr": (.135, -.500, 0., -6., 72.), "fl": (-.135, -.480, 0., 6., 72.)}
wide_open = {**AIR, "rise": 0., "carry": 4., "free": (.52, .58, .565), "yaw": 10., "twist": -6., "lean": -17., "side": -8., "x": -.03, "y": -.10, "z": -.13, "rp": (.655, .060, 1.150), "rs": (.35, .45, .82), "rk": (.85, .3, -.2), "re": (.5, -.8, -.4), "lp": (-.640, .020, 1.215), "ls": (-.55, .35, .75), "lk": (-.80, .25, .35), "le": (-.4, -.8, -.4),
             "rf": .12, "lf": .12, "flap": 1., "look": -14., "nod": -15., "tip": -10., "cp": (.04, -.27, -.20), "crook": 56., "crooky": -14., "wheel": 16., "apart": .75, "droop": .15, "fr": (.215, -.300, 0., -30., 0.), "fl": (-.190, .110, 0., 16., 0.), "weight": 1., "gust": 0., "flare": 0., "calm": 1., "aim": 1., "aimv": (0., 0., -1.)}
off = lambda *names: {k: v for k, v in knees.items() if k not in names}
make("Kneel", wide_open, (16, "inout", dict(lean=6., z=-.20, y=-.02, x=0., look=0., nod=14., side=0., tip=0., twist=0., yaw=0., rp=(.36, .46, 1.36), lp=(-.36, .46, 1.36), rs=(.05, .60, .80), rk=(-.5, .8, -.2), ls=(-.05, .60, .80), lk=(.5, .8, -.2), heldp=(0., .40, 1.42), held=.8, apart=.6, droop=.2, crook=0., crooky=0., wheel=0.)),
     (24, "inout", dict(held=1., heldp=(0., .44, 1.33), rp=(.235, .47, 1.29), lp=(-.235, .47, 1.29), rf=.55, lf=.55, apart=.35)),
     (31, "in", {**off("fr", "fl"), "z": -.33, "lean": 6., "nod": 16., "heldp": (0., .40, 1.10), "rp": (.215, .425, 1.065), "lp": (-.215, .425, 1.065), "fr": (.135, -.40, .03, -8., 60.), "fl": (-.135, -.38, .03, 8., 60.)}),
     (36, "out", dict(z=-.375, lean=12., fr=knees["fr"], fl=knees["fl"], heldp=(0., .36, 1.04), rp=(.215, .375, 1.005), lp=(-.215, .375, 1.005))), (60, "inout", dict(knees)))
NOTE["Kneel"] = "Goes on from CrownOpen, after the last piece."
make("KneelHold", knees, (80, "line", {}), loop=True, also=lambda f: dict(z=.008 * wave(f, 80), lean=2 * wave(f, 80, 1, .1), nod=3 * wave(f, 80, 1, .3), shrug=3 * wave(f, 80, 1, .05), heldp=(0, 0, .008 * wave(f, 80, 1, .05)), rp=(0, 0, .008 * wave(f, 80, 1, .05)), lp=(0, 0, .008 * wave(f, 80, 1, .05))))
make("LetGo", knees, (18, "inout", dict(lean=4., nod=6., heldp=(0., .47, 1.10), rp=(.225, .470, 1.070), lp=(-.225, .470, 1.070))), (30, "line", dict(nod=4.)),
     (44, "inout", dict(rf=.0, lf=.0, rp=(.330, .450, 1.030), rk=(.20, .95, -.10), rs=(.55, .10, .83), lp=(-.330, .450, 1.030), lk=(-.20, .95, -.10), ls=(-.55, .10, .83), heldp=(0., .52, 1.02), crook=-6.)),
     (84, "inout", dict(heldp=(0., .640, .085), crook=0., apart=.0, droop=0., nod=30., lean=9., rp=(.320, .440, .900), lp=(-.320, .440, .900), wheel=60.)), (100, "line", {}), (126, "inout", dict(nod=14., lean=2., rp=(.235, .190, .690), rs=(-.25, .90, .30), rk=(.10, .30, -.95), lp=(-.235, .190, .690), ls=(.25, .90, .30), lk=(-.10, .30, -.95), rf=.25, lf=.25)))
NOTE["LetGo"] = "The crown leaves his hands at frame 40 and lies on the floor at 84, .64 m in front of him. The light on his breast turns warm there: LK_KindLight on, LK_FightLight off. He stays like the last frame."

released = {**knees, "lean": 2., "nod": 14., "heldp": (0., .640, .085), "crook": 0., "apart": 0., "droop": 0., "wheel": 60., "rp": (.235, .190, .690), "rs": (-.25, .90, .30), "rk": (.10, .30, -.95),
            "lp": (-.235, .190, .690), "ls": (.25, .90, .30), "lk": (-.10, .30, -.95), "rf": .25, "lf": .25}
make("LetGoHold", released, (90, "line", {}), loop=True, also=lambda f: dict(z=.006 * wave(f, 90), lean=1.8 * wave(f, 90, 1, .1), nod=2.5 * wave(f, 90, 1, .3), look=5 * wave(f, 90, 1, .6), shrug=2 * wave(f, 90, 1, .05)))
NOTE["LetGoHold"] = "After LetGo, for as long as you like: on his knees, breathing, the crown in front of him. LK_KindLight stays on."

# ==== how he comes in: the hat, the half crown, and then you know =================================================================================
hat0 = V((0, -.042, 1.966))
brim = V((-.350, .330, .055))
make("Entrance", KIND, (18, "inout", dict(lp=tuple(hat0 + brim), ls=(.60, .70, .10), lk=(.35, -.10, .95), le=(-.9, .0, -.4), lf=.2, nod=6., look=0.)), (22, "line", dict(lf=.85, hatp=tuple(hat0), hatn=(0., -.407, .914))), (23, "line", dict(hat=1.)),
     (40, "inout", dict(hatp=(-.10, .48, 1.50), hatn=(-.15, .55, .80), lp=(-.42, .70, 1.32), ls=(.75, .60, -.1), nod=12.)),
     (58, "inout", dict(hatp=(-.66, .30, .52), hatn=(-.20, .10, .97), lp=(-.44, .44, .78), ls=(.7, .6, .1), lk=(-.10, .3, -.95), lean=24., side=-10., z=-.12, nod=22., look=-20.)),
     (64, "in", dict(hatp=(-.80, .34, .085), hatn=(0., .02, 1.), lf=.1)), (76, "inout", dict(lean=8., side=0., z=-.03, lp=(-.05, .26, 1.18), ls=(.5, .5, .7), lk=(.8, .3, -.3), le=(-.8, -.2, -.6), nod=24., look=0., held=1., heldp=(-.02, .22, 1.16), apart=0.)), (77, "line", {}),
     (92, "inout", dict(lp=(-.24, .44, 1.64), ls=(.15, .3, .9), lk=(.5, .7, .4), lf=.6, heldp=(0., .44, 1.70), nod=-6., lean=0.)), (104, "inout", dict(lp=(-.20, .22, 2.04), ls=(.2, -.1, .95), lk=(.5, .5, .7), le=(-.9, .2, -.1), heldp=(0., .02, 2.175), nod=-10., lean=-3., z=0.)),
     (106, "line", {}), (110, "snap", dict(lf=0., apart=1.5, lp=(-.44, .16, 1.86), gust=16., flare=20., weight=.4, lean=-8., nod=-22., flap=0., held=0., z=-.05)), (124, "out", dict(apart=.5, gust=3., flare=0., weight=1., nod=4., lean=4., lp=(-.46, .18, 1.40))), (150, "inout", back_to(POLE, "hat", "hatp", "hatn")),
     steps_=[("r", 120, 131, (*POLE["fr"][:2], -26.), .06), ("l", 128, 140, (*POLE["fl"][:2], 6.), .06)])
NOTE["Entrance"] = "Hat off at 23, it lies on the floor from 64 (leave one of the stage there at the change). LK_Crown is on from 70: it comes out from under his cloak. The change is at 108, in a flash: everything LK_Kind off, everything of the look 'pole' on."
