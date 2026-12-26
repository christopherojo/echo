"""The fight itself: who stands where, swings what, and when. Poses are said from the figure's own side (+X its right, +Y ahead);
places are on the court (y runs from the guard to the assassin, x towards the camera), yaw 0 looks along +y."""
from figure import GUARD, Feet, Track, V

LAST = 430
# Beats (frames).
CUT, BACK, SWEEP, TURNED, SLAM, BIND, SHOVE, CHARGE, BLOW, OUT, KNEE, KNEES, FALL, STILL = (
    30, 48, 72, 104, 130, 160, 172, 230, 252, 274, 316, 342, 378, 400)
G_ROLL, A_ROLL = 62, 118                              # when each dives
ROLLS = [(G_ROLL, 3.05, .74), (A_ROLL, 2.88, .74)]    # when, how far, how far aside (towards the camera)
MEET = 1.35                                           # where on the court the blade goes in
PROP = (290, 397)                                     # the guard leans on its sword: the point stays where the first frame has it
STRIKE = (SLAM, SLAM + 11, SLAM + 17, 1.16)           # the heavy blow bites the stone this far ahead: when, held till, out again
# (frame, held till, let go by): both blades are led through one point.
MEETS = [(CUT, CUT + 2, CUT + 6), (BACK, BACK + 2, BACK + 6), (TURNED, TURNED + 2, TURNED + 7), (BIND, SHOVE - 1, SHOVE + 4)]
BEATS = dict(cut=CUT, back=BACK, guardRolls=G_ROLL, sweep=SWEEP, turned=TURNED, assassinRolls=A_ROLL, slam=SLAM, bind=BIND, apart=SHOVE,
             charge=CHARGE, blow=BLOW, bladeOut=OUT, knee=KNEE, knees=KNEES, falls=FALL, still=STILL)


def ease(t):
    t = min(1., max(0., t))
    return t * t * (3 - 2 * t)


# ---- Poses --------------------------------------------------------------------------------------------------------
REST = {k: GUARD[k] for k in ("tilt", "roll", "hips", "twist", "bend", "side", "look", "nod", "r_dir", "r_reach", "r_elbow", "blade", "edge",
                              "l_dir", "l_reach", "l_elbow", "two", "shift")}
READY = dict(REST, drop=.10, bend=10, twist=-14, r_dir=V(.45, .55, -.70), r_reach=.80, blade=V(.10, .80, .55), edge=V(0, .5, -.8),
             l_dir=V(-.45, .45, -.77), l_reach=.80)
LOW = dict(REST, drop=.15, bend=17, twist=-24, r_dir=V(.62, -.20, -.76), r_reach=.86, blade=V(.45, -.60, -.40), edge=V(.5, .1, -.8),
           l_dir=V(-.38, .62, -.68), l_reach=.80)
HIGH_R = dict(twist=-46, bend=2, drop=.09, r_dir=V(.50, -.22, .84), r_reach=.70, r_elbow=V(.8, -.2, -.3), blade=V(.25, -.62, .74), edge=V(0, 1, .5),
              l_dir=V(-.25, .80, -.35), l_reach=.88, two=0.)
FALL_L = dict(twist=38, bend=17, drop=.17, r_dir=V(-.45, .55, -.70), r_reach=.93, r_elbow=V(.2, -.5, -.85), blade=V(-.70, .05, -.70),
              edge=V(-.1, -.9, -.4), l_dir=V(-.6, -.5, -.55), l_reach=.9)
HIGH_BLOCK = dict(twist=-6, bend=0, drop=.15, two=1., r_dir=V(.30, .72, .52), r_reach=.70, r_elbow=V(.8, -.1, -.5), blade=V(-.86, .22, .44),
                  edge=V(.2, .9, .3), l_elbow=V(-.8, -.1, -.5))
LOW_BLOCK = dict(twist=16, bend=8, drop=.15, two=1., r_dir=V(-.05, .85, -.42), r_reach=.68, r_elbow=V(.7, -.3, -.7), blade=V(-.42, .35, .84),
                 edge=V(-.5, .8, 0), l_elbow=V(-.7, -.3, -.6))
OVER = dict(twist=-10, bend=-12, drop=.05, two=1., r_dir=V(.20, -.05, .98), r_reach=.72, r_elbow=V(.9, 0, -.3), blade=V(.10, -.80, .55),
            edge=V(0, .6, .8), l_elbow=V(-.9, 0, -.3))
THRUST = dict(twist=-4, bend=24, drop=.20, two=1., r_dir=V(.02, .97, -.12), r_reach=.97, r_elbow=V(.6, -.3, -.75), blade=V(0, 1, .06),
              edge=V(0, .1, -1), l_elbow=V(-.6, -.3, -.75))
CHAMBER = dict(twist=-40, bend=24, drop=.22, two=1., r_dir=V(.45, -.40, -.35), r_reach=.58, r_elbow=V(.5, -.7, -.5), blade=V(.02, 1, .02),
               edge=V(0, 0, -1), l_elbow=V(-.4, -.6, -.7))
STOOP = dict(REST, two=0., twist=10, bend=26, nod=24, r_dir=V(.42, .30, -.86), r_reach=.97, blade=V(.30, .62, -.72),
             l_dir=V(.42, .72, -.40), l_reach=.55, l_elbow=V(-.8, -.1, -.6))

G = [
    (0, dict(READY, y=-4.3)),
    (12, dict(y=-3.95)),
    (19, dict(HIGH_R, y=-3.5)),
    (23, dict(y=-3.20, twist=-50, r_dir=V(.42, -.30, .86))),
    (CUT, dict(y=-2.62, drop=.15, bend=14, twist=10, r_dir=V(.10, .93, .22), r_reach=.96, blade=V(-.18, .86, .42), edge=V(-.5, .2, -.8),
               l_dir=V(-.5, .3, -.6)), 'hit'),
    (CUT + 2, dict()),
    (37, dict(FALL_L, y=-2.56)),
    (41, dict(twist=48, y=-2.50, drop=.19, r_dir=V(-.50, .20, -.75), r_reach=.84, blade=V(-.55, -.62, -.45), edge=V(1, .2, .5))),
    (BACK, dict(y=-2.16, twist=-6, bend=12, drop=.15, r_dir=V(.22, .95, .02), r_reach=.97, r_elbow=V(.5, -.4, -.75), blade=V(.30, .90, .30),
                edge=V(1, 0, .45), l_dir=V(-.5, .2, -.6)), 'hit'),
    (BACK + 2, dict()),
    (55, dict(READY, y=-2.20, drop=.12)),
    (G_ROLL, dict(y=-2.18, drop=.34, bend=34, l_dir=V(-.4, .8, -.2), r_dir=V(.5, .7, -.4))),
    # The roll carries it from here to the far side of the assassin.
    (89, dict(LOW, y=1.02, x=.70, drop=.40, bend=30, twist=20)),
    (94, dict(y=1.00, x=.50, yaw=80., drop=.30, twist=-30, r_dir=V(.75, -.2, -.15), r_reach=.85, blade=V(.7, -.68, .1), edge=V(1, .4, 0))),
    (99, dict(y=1.02, x=.2, yaw=150., drop=.18, bend=12, twist=-42, r_dir=V(.78, .10, .15), blade=V(.90, -.30, .25))),
    (TURNED, dict(y=.70, x=0., yaw=180., twist=14, bend=12, drop=.16, r_dir=V(.05, .97, -.05), r_reach=.97, blade=V(-.10, .97, .12), edge=V(-1, 0, 0),
                  l_dir=V(-.6, -.1, -.5)), 'hit'),
    (TURNED + 2, dict()),
    (112, dict(twist=-10, l_dir=V(.10, .85, .30), l_reach=.62, l_elbow=V(-.8, 0, -.5), r_dir=V(.35, .55, .20), r_reach=.72, blade=V(.20, .15, .95), y=.70)),
    (120, dict(OVER, y=.66)),
    (124, dict(bend=-15, y=.55)),
    (SLAM, dict(y=.10, twist=4, bend=46, drop=.33, r_dir=V(.04, .74, -.67), r_reach=1., blade=V(.02, .72, -.70), edge=V(0, -.7, -.72)), 'hit'),
    (SLAM + 9, dict(bend=42, drop=.31)),
    (147, dict(REST, yaw=250., y=.12, drop=.20, bend=18, twist=-20, two=.4, r_dir=V(.45, .45, -.60), r_reach=.75, blade=V(.35, .80, .10))),
    (155, dict(HIGH_BLOCK, yaw=352., y=.15)),
    (BIND, dict(yaw=360., drop=.19, bend=-3, y=.22), 'hit'),
    (BIND + 4, dict(drop=.24, bend=2, r_reach=.62, y=.16)),
    (SHOVE - 4, dict(drop=.27, bend=8, r_reach=.58, y=.12)),
    (SHOVE, dict(drop=.13, bend=16, r_reach=.86, y=.13)),
    (SHOVE + 7, dict(LOW, drop=.17, bend=12, y=-.32)),
    (206, dict(LOW, y=-1.95, drop=.13, bend=14)),
    (215, dict(bend=20, drop=.16)),
    (224, dict(bend=12, drop=.12, twist=-28)),
    (CHARGE, dict(bend=30, drop=.27, twist=-34, r_dir=V(.62, -.42, -.55), blade=V(.45, -.85, -.10), y=-1.90, l_dir=V(-.25, .85, -.35))),
    (237, dict(y=-1.35, bend=36, drop=.22)),
    (244, dict(HIGH_R, bend=16, drop=.16, y=-.35, twist=-40)),
    (249, dict(bend=2, y=.30, drop=.08, twist=-20, r_dir=V(.35, .12, .93), r_reach=.92, blade=V(.20, -.35, .90))),
    (BLOW, dict(y=MEET - .62, twist=6, bend=20, drop=.17, shift=(0, .02, 0), r_dir=V(.45, .62, .62), r_reach=.92, blade=V(.35, .62, .68),
                l_dir=V(-.80, .35, .45), l_reach=.92, nod=28, floor=1.), 'hit'),
    (BLOW + 4, dict(bend=27, shift=(0, .05, 0), drop=.20, r_dir=V(.62, .55, .45), blade=V(.62, .45, .62))),
    (BLOW + 12, dict(bend=20, r_dir=V(.80, .35, -.10), r_reach=.94, blade=V(.60, .75, -.10), l_dir=V(-.35, .85, .05), l_reach=.80, nod=16)),
    (OUT - 5, dict(bend=17, r_dir=V(.55, .38, -.70), r_reach=.97, blade=V(.40, .80, -.45), l_dir=V(.12, .92, -.30), l_reach=.72)),
    (OUT, dict(bend=33, twist=6, shift=(0, .10, 0), drop=.24, nod=26), 'hit'),
    (OUT + 8, dict(STOOP, shift=(0, -.05, 0), y=MEET - .72, drop=.17, bend=22)),
    (298, dict(drop=.27, bend=28, shift=(0, .02, 0), side=6)),
    (KNEE, dict(drop=.43, bend=24, shift=(.02, .16, 0), side=9, twist=12, r_dir=V(.45, .62, -.60), r_reach=.92)),
    (KNEES, dict(r_dir=V(.45, .75, -.40), r_reach=.9, drop=.445, bend=20, shift=(0, .27, 0), side=0, twist=0, nod=30)),
    (356, dict(drop=.50, bend=34, shift=(0, .20, 0), nod=40)),
    (367, dict(drop=.49, bend=30, shift=(0, .21, 0))),
    (FALL, dict(drop=.47, bend=36, tilt=14, shift=(0, .34, 0), side=-4)),
    (387, dict(drop=.50, tilt=46, bend=26, shift=(-.04, .60, 0), l_dir=V(-.45, .75, -.2), r_dir=V(.6, .6, -.3), nod=10)),
    (393, dict(drop=.70, tilt=80, bend=8, shift=(-.08, .78, 0), l_dir=V(-.55, .70, .15), l_reach=.8, r_dir=V(.70, .66, -.10), r_reach=.95,
               blade=V(-.05, 1, -.10), edge=V(.7, .6, -.1), nod=-20), 'hit'),
    (397, dict(drop=.69, tilt=79)),
    (STILL, dict(drop=.715, tilt=83, bend=4)),
    (LAST, dict()),
]
A = [
    (0, dict(READY, yaw=180., y=-.55, twist=-22)),
    (12, dict(y=-.80)),
    (22, dict(y=-.92, drop=.13)),
    (CUT - 3, dict(HIGH_BLOCK, y=-1.02)),
    (CUT, dict(y=-1.02)),
    (CUT + 3, dict(drop=.22, bend=5, r_reach=.60, y=-.92)),
    (39, dict(LOW_BLOCK, y=-.72, r_dir=V(.1, .7, -.3))),
    (BACK - 2, dict(LOW_BLOCK, y=-.55)),
    (BACK, dict()),
    (BACK + 3, dict(twist=28, r_reach=.56, bend=2, y=-.42)),
    (58, dict(two=1., twist=-38, bend=16, drop=.20, y=-.40, r_dir=V(.62, .20, -.45), r_reach=.62, r_elbow=V(.5, -.6, -.6), blade=V(.75, -.62, .10),
              edge=V(1, .6, 0), l_elbow=V(-.3, .2, -.9))),
    (66, dict(twist=-52, bend=24, drop=.29, y=-.48, r_dir=V(.70, -.05, -.60), blade=V(.62, -.78, -.08))),
    (SWEEP, dict(twist=8, bend=34, drop=.33, two=.2, y=-.62, r_dir=V(.08, .80, -.58), r_reach=.97, blade=V(.02, .99, -.12), edge=V(-1, 0, 0),
                 l_dir=V(-.6, .3, -.5)), 'hit'),
    (75, dict(twist=44, r_dir=V(-.55, .55, -.55), blade=V(-.92, .30, -.05), edge=V(-.3, -1, 0), two=0., l_dir=V(-.7, -.4, -.4))),
    (81, dict(twist=56, bend=26, drop=.25, r_dir=V(-.62, .25, -.60), r_reach=.92, blade=V(-.80, -.55, -.05), edge=V(.3, -1, .1), y=-.66)),
    (90, dict(REST, yaw=100., y=-.72, twist=-10, bend=12, drop=.17, r_dir=V(.35, .55, -.45), r_reach=.72, blade=V(.15, .55, .70))),
    (TURNED - 4, dict(LOW_BLOCK, yaw=8., y=-.86, twist=-14, blade=V(-.10, .28, .95), r_dir=V(.12, .85, -.20))),
    (TURNED, dict(yaw=0.)),
    (TURNED + 3, dict(y=-.98, r_reach=.56, bend=0, drop=.19)),
    (112, dict(y=-1.02, drop=.18, bend=10)),
    (A_ROLL, dict(REST, y=-1.0, x=0., drop=.34, bend=34, l_dir=V(-.4, .8, -.2), r_dir=V(.5, .7, -.4), twist=0, two=0.)),
    # The roll carries it back past the guard.
    (145, dict(LOW, y=2.10, x=.72, drop=.38, bend=28, twist=22)),
    (150, dict(OVER, y=2.12, x=.45, yaw=95., drop=.17, bend=-2, twist=-24)),
    (155, dict(y=2.05, x=.1, yaw=172., drop=.08, bend=-10, twist=-12, r_reach=.82)),
    (BIND, dict(y=1.78, x=0., yaw=180., twist=4, bend=18, drop=.15, two=1., r_dir=V(.10, .93, .28), r_reach=.92, blade=V(.12, .92, .36),
                edge=V(0, .3, -1)), 'hit'),
    (BIND + 4, dict(bend=24, drop=.18, y=1.70)),
    (SHOVE - 4, dict(bend=29, drop=.20, y=1.65)),
    (SHOVE, dict(bend=8, r_reach=.72, y=1.76)),
    (SHOVE + 7, dict(LOW, twist=-20, bend=4, drop=.17, y=2.26)),
    (206, dict(LOW, y=4.45, drop=.13, bend=14, r_dir=V(.62, .05, -.78), blade=V(.62, .30, -.72))),
    (215, dict(bend=19, drop=.155)),
    (224, dict(CHAMBER, drop=.17, bend=14, y=4.48)),
    (CHARGE, dict(drop=.28, bend=28, y=4.42)),
    (237, dict(y=3.85, bend=36, drop=.23)),
    (245, dict(y=2.78, bend=34, drop=.21)),
    (BLOW, dict(THRUST, y=MEET + .54), 'hit'),
    (BLOW + 6, dict(bend=26, drop=.23, y=MEET + .52)),
    (OUT - 5, dict(bend=20, drop=.19, twist=-6)),
    (OUT, dict(bend=6, drop=.14, twist=-22, y=MEET + 1.02, r_reach=.72, r_dir=V(.25, .85, -.22)), 'hit'),
    (OUT + 6, dict(twist=-40, bend=5, y=MEET + 1.40, two=0., r_dir=V(.72, .30, -.40), r_reach=.92, blade=V(.80, .40, -.35), l_dir=V(-.4, .5, -.7))),
    (OUT + 13, dict(REST, drop=.05, twist=-16, bend=5, r_dir=V(.40, .38, -.80), blade=V(-.05, .60, -.80), nod=6)),
    (KNEES, dict(bend=8, nod=14)),
    (354, dict()),
    (367, dict(yaw=80., twist=-10)),
    (375, dict(yaw=12., twist=0, y=MEET + 1.56, nod=4, bend=9)),
    (410, dict(y=MEET + 3.0)),
    (LAST, dict(y=MEET + 3.1, bend=7)),
]
tracks = [Track(G), Track(A)]

# ---- Steps --------------------------------------------------------------------------------------------------------
g, a = walks = Feet(tracks[0]), Feet(tracks[1])
g.step("l", 1, 7, at=10)
g.step("r", 7, 13, at=17)
g.step("l", 13, 19, at=23)
g.step("r", 19, 25, (.02, -.14), at=CUT)
g.step("l", 24, CUT - 1, (0, .16), at=CUT, high=.12)
g.step("l", 33, 38, (-.02, .06), at=41)
g.step("r", 41, BACK - 1, (.02, .30), 14, at=BACK, high=.10)
g.step("l", 52, 58, (0, .04), at=G_ROLL)
a.step("r", 3, 10, at=12)
a.step("l", 10, 17, at=22)
a.step("r", 24, 28, (.05, -.16), at=CUT)
a.step("l", 32, 38, at=44)
a.step("r", 38, 44, (.04, -.14), at=BACK)
a.step("l", 50, 55, (0, .05), at=60)
a.step("r", 56, 63, (.08, -.18), -14, at=66)
a.step("l", 66, SWEEP - 1, (-.04, .24), at=SWEEP, high=.07)
a.step("r", 79, 85, at=88, turn=-20)
a.step("l", 84, 91, (0, .02), at=TURNED - 6)
a.step("r", 92, 98, (.04, -.12), at=TURNED)
a.step("l", 106, 111, (0, .08), at=113)


def after_rolls():
    """The rest: it starts from where the rolls put the feet."""
    g.step("r", 90, 95, at=97, high=.10)
    g.step("l", 93, 99, at=101, high=.10)
    g.step("r", 97, TURNED - 2, (.03, -.04), at=TURNED)
    g.step("l", 99, TURNED, (-.02, .16), at=TURNED)
    g.step("r", 113, 118, (.03, -.06), at=122)
    g.step("l", 122, SLAM - 1, (-.04, .20), at=SLAM, high=.14)
    g.step("r", 140, 146, at=148, turn=20)
    g.step("l", 144, 151, at=154)
    g.step("r", 150, 157, (.06, -.18), at=BIND)
    g.step("l", 154, BIND, (0, .10), at=BIND)
    g.walk(SHOVE - 1, 206, 6, lead="l", high=.07)
    g.step("r", 224, 229, (.04, -.22), at=CHARGE)
    g.walk(CHARGE + 1, BLOW, 5, lead="r", high=.20, reach=.07, tail=-.36, front=.22)
    g.step("l", OUT + 1, OUT + 7, (-.03, .06), at=OUT + 8, high=.04)
    a.step("r", 146, 151, at=153, high=.10)
    a.step("l", 149, 154, at=156, high=.10)
    a.step("r", 152, 158, (.03, -.10), at=BIND)
    a.step("l", 155, BIND, (0, .16), at=BIND, high=.12)
    a.walk(SHOVE - 1, 206, 6, lead="l", high=.07)
    a.step("r", 222, 228, (.05, -.20), at=CHARGE)
    a.walk(CHARGE + 1, BLOW, 5, lead="r", high=.20, reach=.05, tail=-.44, front=.42)
    a.step("r", OUT - 5, OUT, at=OUT + 3)
    a.step("l", OUT - 1, OUT + 5, at=OUT + 8)
    a.step("r", OUT + 5, OUT + 11, at=OUT + 13)
    a.step("l", OUT + 10, OUT + 15, at=OUT + 16)
    a.step("r", 355, 362, at=369)
    a.step("l", 361, 370, at=375)
    a.walk(373, 412, 5, lead="r", high=.08)
