"""The Lantern Keeper's last fight: how he falls and is pulled up again, the kick that throws him out of his own echo, and what the great echo
(and he himself as the king) does with its hands and feet. On the same rig as the fight's clips.

Blender 4.2, background:  blender -b --python-exit-code 1 -P echo.py [-- preview <folder> [only=<clips>] [frames=6] [yaw=35]]
Like dying.py: the man is built by build.py's own steps, and this makes only LanternKeeper_Echo.fbx (the rig with the clips below, 30 frames a
second). It looks to -Z in the FBX like the others. Used by Editor/LanternKeeperBuilder.cs; the times are in Runtime/Bosses/KeeperMoves.cs.
"""
import shutil
import sys
import tempfile
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from keeperkit import *

ROOT = Path(__file__).resolve().parent
start("LK", "a86bff", 71)
lights()
ONLY = next((a[5:].split(",") for a in sys.argv if a.startswith("only=")), None)
WEARS = ("LK_Body", "LK_FightFace", "LK_FightCloak", "LK_FightShreds", "LK_FightLight", "LK_Lantern", "LK_Crown")
AS_WELL = {"SpinPole": ("LK_Pole",), "SpinHooks": ("LK_Hooks",), "HooksKneeDown": ("LK_Hooks",), "HooksKnee": ("LK_Hooks",), "HooksKneeUp": ("LK_Hooks",)}
for step in ("figure.py", "things.py", "solver.py"):
    exec(compile((ROOT / step).read_text(encoding="utf-8"), step, "exec"))
# Of the fight's clips only what the poses here start from: how he floats, and how he hangs there struck open.
exec(compile((ROOT / "poses.py").read_text(encoding="utf-8"), "poses.py", "exec"))
exec(compile((ROOT / "poses2.py").read_text(encoding="utf-8").split('make("Kneel"')[0], "poses2.py", "exec"))
# And how he lies there dead (dying.py), so that his going down can end in exactly that.
dying = (ROOT / "dying.py").read_text(encoding="utf-8")
exec(compile(dying.split("# ==== he crawls")[1].split("\n", 1)[1].split('make("ToCrawl"')[0], "dying.py", "exec"))
exec(compile("FLAT = " + dying.split("\nFLAT = ")[1].split('make("LieDown"')[0], "dying.py", "exec"))
theirs = list(TRACK)

SWAP = {"rp": "lp", "rs": "ls", "rk": "lk", "rf": "lf", "re": "le", "fr": "fl", "hr": "hl"}
SWAP.update({v: k for k, v in SWAP.items()})
def mirrored(p):
    """The same pose the other way round."""
    out = {}
    for k, v in p.items():
        if k in ("fr", "fl"):
            v = (-v[0], v[1], v[2], -v[3], v[4])
        elif isinstance(v, tuple):
            v = (-v[0], *v[1:])
        elif k in ("x", "yaw", "roll", "twist", "side", "look", "tip", "crooky", "wheel"):
            v = -v
        out[SWAP.get(k, k)] = v
    return out
def flat_hand(a, r, z=.070, at=(0., 0.)):
    """The right hand flat on the floor, a degrees to his right and r metres off, the fingers pointing on outward."""
    d = (sin(radians(a)), cos(radians(a)))
    return dict(rp=(at[0] + d[0] * r, at[1] + d[1] * r, z), rk=(d[0], d[1], -.04), rs=(-d[1], d[0], .04))
STANDS = {"fr": (.165, -.110, 0., -14., 0.), "fl": (-.160, .080, 0., 12., 0.)}

# ==== the hand over the floor ==========================================================================================================
# He goes down on one knee, the arm far back; the palm lies on the floor and waits there. From frame 36 to 67 it goes across, never leaving
# the floor. The game turns him so that the hand lies where its light is. SweepL the same with the left hand, the other way.
DOWN = dict(rise=0., z=-.50, y=-.08, tilt=30., lean=52., flare=5., weight=.7, gust=0., nod=-14., cp=(0., .06, .16), rf=.05,
            lp=(-.300, .360, .560), ls=(.90, .30, .20), lk=(-.20, .80, -.55), le=(-.90, -.20, .40), lf=.4)
KNEELS = [("l", 2, 14, (-.300, .260, 22.), .08), ("r", 6, 18, (.200, -.520, -26.), .06), ("r", 70, 84, (*STANDS["fr"][:2], -14.), .05), ("l", 74, 88, (*STANDS["fl"][:2], 12.), .05)]
BACK = dict(DOWN, yaw=36., twist=26., side=6., look=-4., re=(.35, -.45, .85), **flat_hand(118, .52, at=(.32, .22)))
sweeping = [(f, "flow", dict(DOWN, yaw=yaw, twist=tw, side=sd, look=-lk_, re=(.55, -.45, .85), **flat_hand(a, r, at=(.40 * sin(radians(yaw)), .36 * cos(radians(yaw))))))
            for f, a, r, yaw, tw, sd, lk_ in ((42, 98, .56, 30., 18., 4., 0.), (48, 66, .60, 18., 8., 0., 4.), (54, 24, .60, 4., -6., -2., 8.), (60, -16, .56, -10., -18., -4., 12.))]
def make_sweep(name, turn_):
    make(name, turn_({**AIR, **STANDS, "rise": 0.}), (11, "inout", turn_(dict(DOWN, z=-.26, lean=30., yaw=30., twist=40., side=8., rp=(.80, -.36, .74), rs=(-.3, .1, .95), rk=(.9, -.3, .1), re=(.6, -.6, .3)))),
         (24, "in", turn_(BACK)), (36, "line", turn_({**BACK, "yaw": 39., "twist": 30., **flat_hand(124, .52, at=(.32, .20))})), *[(f, how, turn_(p)) for f, how, p in sweeping],
         (67, "out", turn_(dict(DOWN, yaw=-24., twist=-38., side=-6., look=-12., re=(.55, -.35, .85), **flat_hand(-46, .50, at=(-.12, .34))))), (72, "line", {}),
         (92, "inout", turn_({**{k: v for k, v in AIR.items() if k not in ("fr", "fl")}, "rise": 0.})), steps_=[(s if turn_ is same else {"r": "l", "l": "r"}[s], a, b, p if turn_ is same else (-p[0], p[1], -p[2]), h) for s, a, b, p, h in KNEELS])
same = lambda p: p
make_sweep("Sweep", same)
make_sweep("SweepL", mirrored)

# ==== the foot =========================================================================================================================
# The knee comes up to his breast and stays there; down at frame 27.
make("Stomp", {**AIR, **STANDS}, (16, "inout", dict(rise=0., z=-.03, y=-.05, x=-.07, lean=-9., nod=10., side=-5., fr=(.170, .270, .560, -8., 12.), rp=(.66, .10, 1.62), rs=(.2, .2, .95), rk=(.9, .3, 0.), re=(.6, -.5, -.6), rf=.9, lp=(-.66, .02, 1.52), ls=(-.2, .2, .95), lk=(-.9, .3, 0.), le=(-.6, -.5, -.6), lf=.9, flare=9.)),
     (23, "line", dict(y=-.07, lean=-12., fr=(.170, .250, .610, -8., 14.))), (27, "in", dict(x=0., z=-.24, y=.12, lean=30., nod=2., side=4., fr=(.190, .340, 0., -10., 0.), rp=(.52, .34, .82), rs=(.3, .7, .6), rk=(.5, .4, -.8), lp=(-.52, .22, .86), ls=(-.3, .7, .6), lk=(-.5, .4, -.8), gust=12., flare=20.)),
     (31, "out", dict(z=-.29, lean=35.)), (38, "line", {}), (58, "inout", {**AIR, "fr": STANDS["fr"], "fl": STANDS["fl"], "rise": .02}))

# ==== up and down on them ==============================================================================================================
# He is off the floor from frame 20 to 44 (the game carries him); the air is one pose that holds, so that it can stay up there longer.
CROUCH = dict(rise=0., z=-.44, y=-.06, lean=46., tilt=10., nod=-26., fr=(.200, -.130, 0., -20., 26.), fl=(-.200, .100, 0., 18., 14.), rp=(.46, -.36, .66), rs=(.1, .5, .8), rk=(.4, -.6, -.6), re=(.7, -.6, .2), rf=.9, lp=(-.46, -.36, .66), ls=(-.1, .5, .8), lk=(-.4, -.6, -.6), le=(-.7, -.6, .2), lf=.9, flare=3.)
FLIES = dict(z=0., y=0., lean=16., tilt=6., nod=14., fr=(.150, .020, .30, -14., 34.), fl=(-.150, .160, .42, 12., 20.), rp=(.62, -.02, 1.76), rs=(.3, -.2, .9), rk=(.6, .5, .4), re=(.7, -.4, -.4), lp=(-.62, -.02, 1.76), ls=(-.3, -.2, .9), lk=(-.6, .5, .4), le=(-.7, -.4, -.4), gust=-6., flare=16.)
# He comes down on one knee, bent low over it, the arms thrown out behind him: never on his hands.
LANDS = dict(z=-.47, y=-.04, lean=40., tilt=12., nod=-20., fr=(.210, -.500, 0., -20., 66.), fl=(-.260, .270, 0., 20., 0.), rp=(.66, -.20, .74), rs=(.5, .5, .7), rk=(.7, -.5, -.5), re=(.7, -.3, .6), rf=.7, lp=(-.62, .02, .80), ls=(-.5, .5, .7), lk=(-.7, -.1, -.6), le=(-.7, -.3, .6), lf=.7, gust=14., flare=24.)
make("Leap", {**AIR, **STANDS}, (12, "inout", CROUCH), (16, "line", dict(z=-.45, lean=49.)), (20, "in", dict(z=.02, lean=8., tilt=0., nod=-14., fr=(.150, -.060, .02, -14., 58.), fl=(-.150, .060, .02, 12., 58.), rp=(.50, .16, 1.70), rs=(.2, .1, .95), rk=(.4, .8, .3), re=(.8, -.4, -.3), lp=(-.50, .16, 1.70), ls=(-.2, .1, .95), lk=(-.4, .8, .3), le=(-.8, -.4, -.3))),
     (28, "out", FLIES), (38, "line", dict(nod=22.)), (44, "in", LANDS), (48, "out", dict(z=-.51, lean=60.)), (56, "line", {}), (78, "inout", {**AIR, "fr": STANDS["fr"], "fl": STANDS["fl"], "rise": .02}))

# The king's: the lantern comes out of the crown while he crouches, goes back over his shoulder in the air, and comes down with him at frame 33.
make("Pounce", {**AIR, **STANDS}, (9, "inout", {**CROUCH, "rp": (.24, .10, 1.50), "rs": (.3, .3, .9), "rk": (.1, .5, .85), "re": (.9, .2, -.3), "rf": 1., "lean": 34., "nod": -20.}), (12, "line", dict(carry=2.02, rp=(.52, -.24, 1.04), rs=(.3, .2, .9), rk=(.7, -.5, -.3), z=-.44, lean=42.)),
     (17, "in", dict(z=.02, lean=-8., tilt=0., nod=6., fr=(.150, -.080, .02, -14., 58.), fl=(-.150, .080, .02, 12., 50.), rp=(.36, -.06, 1.92), rs=(.1, -.5, .85), rk=(.2, .7, .6), re=(.9, .2, -.1), lp=(-.50, .34, 1.46), lk=(-.4, .8, -.2), out=.25)),
     (25, "inout", dict(lean=-16., nod=20., fr=(.150, -.120, .34, -14., 44.), fl=(-.150, .260, .40, 12., 10.), rp=(.30, -.20, 1.90), rs=(.1, -.8, .55), lp=(-.52, .44, 1.40), gust=-5., flare=16., aim=.8, aimv=(.1, -.7, .6), out=.45)),
     (30, "flow", dict(z=-.04, lean=14., rp=(.20, .46, 1.74), rs=(.05, .4, .9), rk=(0., .85, -.4), aim=1., aimv=(0., .75, .66), fr=(.200, -.220, .06, -20., 40.), fl=(-.190, .330, .06, 14., 0.))),
     (33, "flow", dict(z=-.30, y=.08, lean=42., nod=-4., rp=(.12, .66, .98), rs=(0., .95, -.2), rk=(0., -.3, -.95), aimv=(-.02, .92, -.42), fr=(.210, -.260, 0., -22., 34.), fl=(-.200, .380, 0., 14., 0.), lp=(-.60, .06, 1.12), gust=12., flare=22.)),
     (42, "out", dict(z=-.32, lean=44., aimv=(0., .8, -.62), rp=(.12, .64, .96))), (50, "inout", dict(z=-.14, lean=20., out=0., aim=.4, aimv=(0., .3, -.95), rp=(.30, .30, 1.30))), (58, "inout", dict(rp=(.16, .20, 2.06), rs=(.3, .3, .9), rk=(.1, .5, .85), re=(.9, .2, -.3), lean=0., z=0., aim=0.)),
     (60, "line", dict(carry=3.)), (74, "inout", {**AIR, "fr": STANDS["fr"], "fl": STANDS["fl"], "rise": .02}))

# ==== the kick =========================================================================================================================
# It looks down at him, draws the leg back, and he flies: at frame 18.
make("Kick", {**AIR, **STANDS, "nod": 14.}, (12, "inout", dict(rise=0., z=-.06, y=-.04, x=-.08, yaw=20., twist=-14., lean=14., side=-4., nod=16., fr=(.200, -.520, .22, -20., 60.), rp=(.50, .32, 1.30), rs=(.2, .5, .8), rk=(.6, .6, -.4), rf=.8, lp=(-.56, -.16, 1.22), ls=(-.2, .3, .9), lk=(-.8, .3, -.4), lf=.8)),
     (14, "line", {}), (18, "in", dict(yaw=-16., twist=18., lean=-16., y=.04, z=-.02, fr=(.060, .640, .52, -4., -8.), rp=(.62, -.18, 1.30), lp=(-.44, .40, 1.36), nod=22., gust=5.)), (22, "out", dict(fr=(.030, .600, .74, -2., -14.), lean=-22.)),
     (34, "inout", dict(yaw=0., twist=0., lean=10., side=0., x=0., y=.02, z=-.08, fr=(.180, .220, 0., -14., 0.), rp=(.50, .20, 1.20), lp=(-.50, .16, 1.20), nod=6.)), (52, "inout", {**AIR, "fr": STANDS["fr"], "fl": STANDS["fl"], "rise": .02}))

# ==== it looks like the end ============================================================================================================
# Struck open for the last time: he staggers, his knees go, he looks at the crown that rolls out of the air, and falls on his face. He lies as in
# "Dead", but the crown lies before him and the lantern beside him.
FACE_DOWN = dict(rise=0., z=-.842, y=-.02, x=.015, tilt=88., lean=6., twist=4., yaw=5., side=5., roll=0., look=0., nod=60., tip=12., shrug=6., weight=2.6, flare=0., gust=0., flap=0., apart=.10, droop=0.,
                 fr=(.190, -.905, .020, -24., 104.), fl=(-.150, -.950, .020, 30., 108.), rp=(.200, 1.040, .060), rs=(-.93, .30, .05), rk=(.18, .97, -.05), re=(.95, -.10, .20), rf=.12, lp=(-.620, .430, .050), ls=(.20, .95, .05), lk=(-.95, .20, -.05), le=(-.35, -.90, .0), lf=.18,
                 held=1., heldp=(-.10, 1.560, .085), crook=0., crooky=0., wheel=70., cp=(0., 0., 0.), carry=4., free=(.62, .62, .30), aim=1., aimv=(.45, .85, -.28), calm=1.)
STRUCK = {**AIR, "rise": 0., "yaw": 10., "twist": -6., "lean": -17., "side": -8., "x": -.03, "y": -.10, "z": -.13, "rp": (.655, .060, 1.150), "rs": (.35, .45, .82), "rk": (.85, .3, -.2), "re": (.5, -.8, -.4), "lp": (-.640, .020, 1.215), "ls": (-.55, .35, .75), "lk": (-.80, .25, .35), "le": (-.4, -.8, -.4),
          "rf": .12, "lf": .12, "flap": 1., "look": -14., "nod": -15., "tip": -10., "cp": (.04, -.27, -.20), "crook": 56., "crooky": -14., "wheel": 16., "apart": .75, "droop": .15, "carry": 4., "free": (.52, .58, .565), "calm": 1., "aim": 1., "aimv": (0., 0., -1.), "fr": (.215, -.300, 0., -30., 0.), "fl": (-.190, .110, 0., 16., 0.), "weight": 1., "gust": 0., "flare": 0.}
make("FallDown", STRUCK, (10, "out", dict(lean=-24., y=-.16, nod=-30., rp=(.62, .20, 1.40), lp=(-.60, .16, 1.42), apart=1.2, look=0.)),
     (30, "inout", dict(z=-.20, y=-.02, lean=8., nod=16., yaw=2., twist=0., side=0., tip=0., rp=(.36, .30, .92), lp=(-.36, .28, .92), fr=(.170, -.330, 0., -14., 46.), fl=(-.160, -.120, 0., 12., 24.), held=.4, heldp=(0., .62, 1.30), crook=10., crooky=0., apart=.5)),
     (42, "in", dict(z=-.365, lean=16., nod=28., fr=(.135, -.500, 0., -6., 72.), fl=(-.135, -.480, 0., 6., 72.), rp=(.270, .220, .640), rk=(.1, .3, -.95), lp=(-.270, .200, .640), lk=(-.1, .3, -.95), held=1., heldp=(-.02, .86, .30), apart=.15, droop=.1)),
     (48, "out", dict(z=-.360, lean=12., heldp=(-.04, 1.02, .20))), (70, "inout", dict(lean=20., nod=30., tip=6., heldp=(-.10, 1.50, .085), wheel=60., droop=0.)),
     (86, "in", {**FACE_DOWN, "z": -.835, "nod": 52., "rf": .45, "lf": .35}), (92, "out", dict(z=-.846, nod=64.)), (120, "inout", FACE_DOWN), settle=False)

# Everything that was his is torn out of the floor again, and him with it: by the breast, his arms and his head hang; then they are flung open.
make("Pulled", {**AIR, **FACE_DOWN}, (6, "snap", dict(z=-.815, nod=40., rf=.7, lf=.6)), (12, "inout", dict(z=-.842, nod=58.)), (16, "snap", dict(z=-.800, nod=30., rf=.9, lf=.9, shrug=12.)),
     (40, "inout", dict(z=-.10, rise=.14, y=-.04, tilt=26., lean=-24., twist=0., yaw=0., side=0., nod=44., tip=0., shrug=0., rp=(.300, .300, .700), rs=(-.2, .5, .85), rk=(.2, .2, -.95), re=(.6, -.6, -.4), lp=(-.300, .260, .700), ls=(.2, .5, .85), lk=(-.2, .2, -.95), le=(-.6, -.6, -.4), rf=.2, lf=.2,
                         fr=(.120, -.420, .06, -8., 70.), fl=(-.110, -.300, .04, 8., 66.), held=.35, heldp=(0., .70, 1.30), wheel=30., weight=.8, gust=8., free=(.44, .60, .90), aimv=(0., .2, -.98))),
     (56, "inout", dict(z=0., rise=.34, tilt=0., lean=-26., nod=-6., held=0., cp=(0., -.02, .50), apart=1.1, wheel=0., rp=(.50, .06, 1.02), lp=(-.50, .06, 1.02), fr=(.110, -.200, .02, -8., 58.), fl=(-.105, -.080, .05, 8., 52.), weight=.34, carry=3.6)),
     (66, "snap", dict(carry=3., lean=-30., nod=-32., rp=(.640, .060, 1.560), rs=(.2, -.1, .95), rk=(.9, .2, .1), lp=(-.640, .060, 1.560), ls=(-.2, -.1, .95), lk=(-.9, .2, .1), rf=.02, lf=.02, apart=1.5, gust=20., flare=26., calm=0., aim=0.)), (72, "line", dict(rise=.36, gust=10.)), settle=False)

# ==== down on one knee =================================================================================================================
# A blow has put him there: the knee is on the floor at frame 11. One hand on the other knee, the other arm hanging, the breast bare; and he
# fights for breath: the shoulders heave, the head sinks. Never on his hands (N285). One for the man with the hooks, one for the king and the echo.
def knee_of(base, **more):
    return {**base, "rise": 0., "x": .010, "y": -.050, "z": -.465, "yaw": 0., "tilt": 10., "roll": 0., "lean": 30., "twist": 10., "side": 4., "look": 0., "nod": 14., "tip": 5., "shrug": 6., "flap": 1., "gust": 0., "flare": 0., "weight": 1.2, "hold": 0.,
            "fr": (.190, -.520, 0., -12., 72.), "fl": (-.230, .300, 0., 12., 0.), "lp": (-.250, .330, .585), "ls": (.93, .30, .10), "lk": (-.10, .75, -.65), "le": (-.90, .10, .30), "lf": .45,
            "rp": (.430, .180, .430), "rs": (.15, .80, .45), "rk": (.25, .25, -.95), "re": (.75, -.60, .10), "rf": .30, "cp": (.02, -.10, -.06), "crook": 26., "crooky": -8., "apart": .45, "droop": .12, **more}
HEAVES = 46
def heaving(f):
    """One breath in the loop, drawn quicker than it is let go."""
    t = f / HEAVES
    b = .5 - .5 * cos(2 * pi * (t ** .75))
    s = lambda k=1, shift=0.: sin(2 * pi * (k * t + shift))
    return dict(shrug=17 * b, lean=-15 * b, z=.032 * b, nod=-15 * b + 4 * s(1, .4), side=1.5 * s(1, .2), tip=2 * s(1, .1), twist=2 * s(), rp=(.020 * b, -.030 * b, .070 * b), lp=(0., 0., .012 * b), cp=(0., 0., .02 * b), crook=3 * s(1, .2), apart=.05 * b)
KNEE = {"Hooks": (HOOKS, knee_of(HOOKS, rf=1.)), "": ({**AIR, **STANDS}, knee_of(AIR, carry=4., free=(.62, .34, .565), aim=1., aimv=(0., 0., -1.), calm=1., lean=40., tilt=14., z=-.480, nod=6.))}
for name, (from_, knee) in KNEE.items():
    back = {k: v for k, v in from_.items() if k not in ("fr", "fl")}
    # The blow throws his breast back, the knee gives way, he catches himself.
    make(name + "KneeDown", from_, (4, "out", {**{k: knee[k] for k in ("carry", "free", "aim", "aimv", "calm")}, "rise": 0., "z": -.10, "lean": -14., "y": -.10, "nod": -16., "twist": -6., "flap": .8, "apart": .8, "rp": (.58, .10, 1.20), "lp": (-.56, .16, 1.24), "fr": (.185, -.330, .03, -14., 34.), "fl": (-.190, .150, 0., 12., 0.)}),
         (11, "in", {**knee, "z": -.455, "lean": 36., "nod": 24.}), (15, "out", {**knee, "z": -.485, "lean": 42., "nod": 26., "shrug": 2.}), (26, "inout", knee))
    make(name + "Knee", knee, (HEAVES, "line", {}), loop=True, also=heaving)
    # He pushes himself up off the knee.
    make(name + "KneeUp", knee, (8, "inout", dict(lean=44., z=-.40, y=.04, nod=0., lp=(-.250, .335, .600), flap=.4, shrug=0.)), (16, "inout", dict(z=-.16, lean=26., y=.02, flap=0., apart=.4, crook=6., rp=(.40, .22, .86), lp=(-.34, .30, .86))),
         (26, "inout", {**back, "rise": 0. if name else .10}), steps_=[("r", 7, 19, (*from_["fr"][:2], from_["fr"][3]), .07), ("l", 14, 24, (*from_["fl"][:2], from_["fl"][3]), .05)])

# ==== spent ============================================================================================================================
# Between two attacks, late in the fight: he drags himself along on his feet, bent, a hand on his side, and breathes hard. The game keeps pace.
SPENT = {**AIR, **still, "rise": 0., "z": -.115, "lean": 30., "side": 5., "nod": 12., "shrug": 5., "flare": 2., "weight": 1., "go": .8, "gust": 0., "apart": .30, "crook": 10., "cp": (0., .02, .30), "rp": (.250, .260, .930), "rs": (.60, .55, .55), "rk": (-.75, .25, -.45), "re": (.90, -.30, .10), "rf": .5, "lp": (-.420, .200, .640), "ls": (-.10, .85, .45), "lk": (-.30, .30, -.90), "le": (-.7, -.6, -.1), "lf": .3}
WEARY = 1.2
def breath(f, n, k=1):
    b = .5 - .5 * cos(2 * pi * k * f / n)
    return dict(shrug=12 * b, lean=-9 * b, nod=4 * wave(f, n, k, .2), cp=(0., 0., .02 * b))
SPEED["Weary"] = WEARY
make("Weary", SPENT, (44, "line", {}), loop=True, also=walking(44, WEARY, .64, .045, bob=.020, sway=.035, turn_=6., arm=.05, back=-.08, extra=lambda f: breath(f, 44)))
make("WearyStand", {**SPENT, "go": 0., "fr": (.185, -.170, 0., -16., 0.), "fl": (-.170, .110, 0., 10., 0.)}, (56, "line", {}), loop=True, also=lambda f: dict(breath(f, 56), z=.010 * wave(f, 56, 1, .1), x=.012 * wave(f, 56)))

# ==== all the way round ================================================================================================================
# Wound up far the other way by frame 18, and he waits there until 24; from 28 to 48 he only holds what flies out round him: the game turns him.
SPIN_FEET = dict(fr=(.230, -.120, 0., -26., 18.), fl=(-.220, .140, 0., 16., 18.))
def make_spin(name, start_, wound_, held_, last):
    make(name, start_, (10, "inout", {**wound_, "z": -.20}), (18, "inout", wound_), (24, "line", {**wound_, "twist": wound_["twist"] * 1.12, "z": wound_["z"] - .03}), (28, "flow", held_), (38, "line", {}), (48, "line", {}),
         (55, "out", {**held_, "lean": 16., "twist": held_["twist"] * .5, "out": 0., "z": -.16}), (72, "inout", last))
low = dict(z=-.30, side=0., look=0., **SPIN_FEET)
make_spin("SpinPole", POLE, dict(wound, **SPIN_FEET, z=-.30, y=-.06, twist=54., yaw=26., lean=14.), dict(low, y=-.04, twist=12., yaw=4., lean=4., rp=(.180, .430, 1.080), rs=head_to(8, -2), rk=head_to(-82, 0), slide=.56, along=-.42, out=.72, flare=26., nod=4.), dict(POLE))
make_spin("SpinHooks", HOOKS, dict(low, y=-.05, twist=48., yaw=20., lean=24., rp=(.560, -.260, .980), rs=(.70, -.60, .10), rk=(.3, .5, -.8), re=(.8, -.4, .3), lp=(-.120, .470, 1.120), ls=(.80, .45, .20), lk=(.40, .70, -.5), le=(-.85, .1, -.2), nod=0.),
          dict(low, y=-.06, twist=0., yaw=0., lean=-6., rp=(.170, .560, 1.200), rs=(.12, .99, .04), rk=(0., .04, -1.), re=(.8, -.3, -.5), lp=(-.170, .560, 1.200), ls=(-.12, .99, .04), lk=(0., .04, -1.), le=(-.8, -.3, -.5), flare=26., nod=8.), dict(HOOKS))
make_spin("SpinCrown", {**AIR, **STANDS}, dict(low, rise=0., y=-.05, twist=46., yaw=22., lean=22., carry=2.02, out=.30, aim=1., aimv=head_to(150, -8), rp=(.500, -.300, .960), rs=(.5, -.6, .5), rk=(.4, -.6, -.6), re=(.8, -.3, .3), rf=1., lp=(-.180, .440, 1.200), ls=(.6, .4, .6), lk=(.4, .8, -.3), le=(-.9, .1, -.2), nod=0.),
          dict(low, rise=.06, y=-.06, twist=0., yaw=0., lean=-6., carry=2., out=2.4, aim=1., aimv=head_to(0, -4), rp=(.080, .560, 1.260), rs=(.1, .3, .95), rk=(0., .97, -.1), re=(.8, -.3, -.5), rf=1., lp=(-.080, .540, 1.200), ls=(-.1, .3, .95), lk=(0., .97, -.1), le=(-.8, -.3, -.5), lf=1., flare=26., nod=8.),
          {**AIR, "fr": STANDS["fr"], "fl": STANDS["fl"], "rise": .02})

# ==== the man limps away ===============================================================================================================
# Out of the ring on his own feet: up off the knee, two steps in the loop, STROKE metres each (the game moves him by the clip's place), one leg
# dragging, a hand pressed on what is left of his breast; then the knee, the other knee, and his face.
LIMP = {**HOOKS, **still, "z": -.120, "y": 0., "lean": 34., "twist": 4., "side": -6., "nod": 16., "shrug": 6., "flap": 1., "apart": 0., "crook": 0., "weight": 1.4, "go": .4, "rp": (.090, .330, 1.020), "rs": (-.70, .35, .60), "rk": (-.55, -.65, -.2), "re": (.85, -.10, -.50), "rf": .5,
        "lp": (-.400, .230, .640), "ls": (-.05, .85, .45), "lk": (-.30, .30, -.90), "le": (-.7, -.6, -.1), "lf": .3}
def limping(f):
    p = walking(N, STROKE, .66, .045, bob=.012, sway=.045, turn_=5., arm=.04, back=-.06, wide=.125)(f)
    x, y, z, out, heel = p["fr"]
    p["fr"] = (x, y, z * .3, out - 14., heel + 10 * clamp(z / .03))                # that one drags
    return {**p, "z": p["z"] - .025 * max(0., wave(f, N, 1, .62)), "side": 5 * wave(f, N, 1, .10), "shrug": 7 * (.5 - .5 * cos(4 * pi * f / N)), "nod": 5 * wave(f, N, 2, .3)}
SPEED["Limp"] = STROKE
make("Limp", LIMP, (N, "line", {}), loop=True, also=limping)
LIMP0 = {k: plus(LIMP[k], v) for k, v in limping(0).items()}
LIMP0 = {**LIMP, **LIMP0}
KNEE_MAN = KNEE["Hooks"][1]
make("ToLimp", KNEE_MAN, (12, "inout", dict(lean=46., z=-.41, y=.05, nod=4.)), (18, "inout", dict(lean=40., z=-.47, y=-.02, nod=24.)), (32, "inout", dict(lean=42., z=-.20, y=.03, nod=10., rp=(.20, .34, .90), lp=(-.32, .32, .72))), (44, "inout", {k: v for k, v in LIMP0.items() if k not in ("fr", "fl")}),
     steps_=[("r", 20, 34, (LIMP0["fr"][0], LIMP0["fr"][1], LIMP0["fr"][3]), .05), ("l", 32, 43, (LIMP0["fl"][0], LIMP0["fl"][1], LIMP0["fl"][3]), .04)], settle=False)
DEAD = {**CRAWL0, **FLAT, "rf": .12, "lf": .18, "rp": (.200, 1.040, .060), "lp": (-.620, .430, .050), "le": (-.35, -.90, .0), "ls": (.20, .95, .05), "lk": (-.95, .20, -.05), "re": (.95, -.10, .20)}
make("GoDown", LIMP0, (10, "inout", dict(z=-.20, lean=40., nod=24.)), (18, "in", {**KNEE_MAN, "lean": 38., "nod": 24.}), (24, "out", {**KNEE_MAN, "z": -.485, "lean": 42., "nod": 28.}), (44, "inout", {**KNEE_MAN, "lean": 26., "nod": 6., "shrug": 14.}),
     (58, "inout", {**KNEE_MAN, "lean": 32., "nod": 30., "shrug": 0., "z": -.42, "y": -.02, "rp": (.300, .260, .600), "lp": (-.300, .240, .640), "fr": (.150, -.500, 0., -8., 72.), "fl": (-.140, -.200, .03, 8., 50.)}),
     (66, "in", dict(z=-.375, lean=26., nod=34., fl=(-.145, -.490, 0., 8., 72.))), (76, "inout", dict(z=-.40, lean=30., nod=36., tilt=16.)), (92, "in", {**DEAD, "z": -.835, "nod": 50., "rf": .45, "lf": .35}), (97, "out", dict(z=-.846, nod=64.)), (112, "inout", DEAD), settle=False)

# ==== out ==============================================================================================================================
MINE = [c for c in TRACK if c not in theirs]
for c in theirs:
    bpy.data.actions.remove(bpy.data.actions[c])
if PREVIEW:
    # A look at the poses; nothing is written.
    with tempfile.TemporaryDirectory() as t:
        made = finish_parts(Path(t), "LanternKeeper_", rig, PARTS_ALL)
    bpy.ops.mesh.primitive_plane_add(size=8)
    floor = bpy.data.materials.new("Floor")
    floor.diffuse_color = (.35, .33, .4, 1)
    bpy.context.object.data.materials.append(floor)
    view = Look(rig, made, (460, 400), .008)
    option = lambda key, other: next((a[len(key) + 1:] for a in sys.argv if a.startswith(key + "=")), other)
    count, yaw = int(option("frames", 6)), float(option("yaw", 35))
    for c in [c for c in MINE if not ONLY or c in ONLY]:
        last = len(TRACK[c]) - 1
        for f in sorted({round(i * last / (count - 1)) for i in range(count)}):
            view.show(*WEARS, *AS_WELL.get(c, ()))
            view.pose(c, f + 1)
            view.shot(f"c_{c}_{f:03d}", yaw, (0, .2, .90), 3.4, .30)
else:
    with tempfile.TemporaryDirectory() as t:
        finish_parts(Path(t), "Echo", rig, PARTS_ALL, actions=MINE)
        shutil.copy(Path(t) / "Echo_Animations.fbx", ROOT / "LanternKeeper_Echo.fbx")
