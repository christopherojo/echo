"""The Lantern Keeper as the friend on the way: his greeting and what he does in the kingdoms, on the same rig as the fight's clips.

Blender 4.2, background:  blender -b --python-exit-code 1 -P onway.py [-- preview <folder> [only=<clips>] [frames=6] [yaw=25]]
The man and his things are built by build.py's own steps, and nothing of the fight is written again: this makes only LanternFriend_Animations.fbx
(the rig with the clips below, 30 frames a second). It looks to -Z in the FBX like the others. Used by Editor/LamplighterBuilder.cs;
the times in Runtime/World/LampGreeting.cs come from the frames here.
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
KINDLY = ("LK_Body", "LK_KindFace", "LK_KindCloak", "LK_KindHat", "LK_KindLight", "LK_Pole", "LK_Lantern")
for step in ("figure.py", "things.py", "solver.py"):
    exec(compile((ROOT / step).read_text(encoding="utf-8"), step, "exec"))
# Of the clips only the kind ones: what follows here starts from the same pose.
exec(compile((ROOT / "poses.py").read_text(encoding="utf-8").split("# ==== first part: the pole")[0], "poses.py", "exec"))
theirs = list(TRACK)

# ==== the greeting ==================================================================================================================
# Always this one, everywhere: the lamp goes up beside his face, he nods to you, the lamp stays up a moment, and down again.
UP = dict(rp=(.470, .270, 1.500), rs=(.10, .06, 1.), rk=(.93, .36, 0.), re=(.75, -.55, -.35), lean=-4., side=-3., nod=-8., shrug=4., lp=(-.330, .110, .940), tip=4.)
make("Hail", KIND, (13, "inout", UP), (18, "line", dict(rp=(.470, .272, 1.506))), (27, "inout", dict(nod=24., lean=15., y=-.030, side=0., tip=0.)), (31, "line", dict(nod=25., lean=15.5)),
     (42, "inout", dict(nod=-7., lean=-4., y=0., side=-3., tip=5.)), (51, "line", dict(tip=5.5)), (68, "inout", {k: KIND[k] for k in ("rp", "rs", "rk", "re", "lean", "side", "nod", "shrug", "lp", "tip", "y")}))
# He has greeted you before: he only stands with his lamp up.
make("LampUp", {**KIND, **UP, "nod": -4.}, (96, "line", {}), loop=True,
     also=lambda f: dict(z=-.006 + .006 * wave(f, 96), x=.008 * wave(f, 96, 1, .2), roll=.8 * wave(f, 96, 1, .2), lean=.8 * wave(f, 96, 2), look=6 * wave(f, 96, 1, .55), nod=1.5 * wave(f, 96, 1, .3), rp=(0, 0, .012 * wave(f, 96, 1, .1))))

# ==== what he does on the way =======================================================================================================
# Long strides, 2.6 m/s: ahead of the two of you, his lamp in front of him.
SPEED["Stride"] = 2.6
make("Stride", {**KIND, **still, "z": -.062, "lean": 9., "go": 1.6, "rp": (.40, .30, 1.20), "rs": (.02, .20, 1.), "lp": (-.31, .08, .95)}, (26, "line", {}), loop=True,
     also=walking(26, 2.6, .46, .13, bob=.030, turn_=9., arm=.20, back=-.10, heel=26., extra=lambda f: dict(rp=(0, .03 * wave(f, 26, 1, .25), .014 * wave(f, 26, 2, .4)), nod=-3.)))
BACK_TO = lambda *names: {k: KIND[k] for k in names}
# The lantern goes down to something in front of him and lights it: it touches from frame 16 to 34, .95 m ahead and .9 m up.
make("Reach", KIND, (16, "inout", dict(rp=(.360, .420, 1.060), rs=(-.06, .62, 1.), rk=(.62, .78, 0.), lean=16., nod=6., look=8., y=-.04, z=-.03, calm=1., lp=(-.33, -.02, .98))), (34, "line", dict(rp=(.360, .425, 1.055), nod=7.)),
     (56, "inout", BACK_TO("rp", "rs", "rk", "lean", "nod", "look", "y", "z", "lp", "calm")))
# One hand over the other at a chain that hangs .24 m to his left and .42 m ahead: down from frame 4 to 20, up again to 36.
HIGH = dict(lp=(-.240, .400, 1.760), ls=(0., .02, 1.), lk=(.10, .95, 0.), le=(-.80, .10, -.55), lf=1., lean=-3., side=2., nod=-12., look=-8., shrug=5., z=0., y=0.)
LOW = dict(lp=(-.240, .400, .960), lean=17., side=-4., nod=4., shrug=0., z=-.075, y=-.09, twist=-9.)
make("Haul", {**KIND, **HIGH}, (4, "line", {}), (20, "inout", LOW), (24, "line", dict(lf=.25)), (36, "inout", {**HIGH, "twist": 0.}), loop=True)
# ... and there he holds it.
make("Hold", {**KIND, **HIGH, **LOW, "lean": 12., "nod": -6.}, (60, "line", {}), loop=True, also=lambda f: dict(lean=1.2 * wave(f, 60, 2), z=.006 * wave(f, 60, 2, .2), look=5 * wave(f, 60, 1), lp=(0, 0, .010 * wave(f, 60, 2, .1))))
# A crank ahead of him, its axle .26 m to his left, .36 m ahead and 1.06 m up, its handle .12 m from that: once round in a second.
make("Crank", {**KIND, "ls": (-1., .05, .10), "lk": (0., .90, .30), "le": (-.80, -.10, -.60), "lf": 1., "lean": 9., "nod": 6., "look": -9., "lp": (-.260, .360, 1.060)}, (30, "line", {}), loop=True,
     also=lambda f: dict(lp=(0, .12 * sin(2 * pi * f / 30), .12 * cos(2 * pi * f / 30)), lean=3.5 * sin(2 * pi * f / 30), twist=-4 * sin(2 * pi * f / 30), z=.012 * cos(2 * pi * f / 30)))
# He sits, .44 m up, a hand to the fire; gets up; sits down again.
SAT = dict(z=-.480, y=-.080, tilt=-4., lean=12., rp=(.430, .300, .900), rs=(.05, .02, 1.), slide=.215, lp=(-.180, .470, .820), ls=(.45, .75, .10), lk=(-.05, .85, .45), lf=.15, nod=8., fr=(.170, .400, 0., -14., 0.), fl=(-.170, .360, 0., 14., 0.))
make("Sit", {**KIND, **SAT}, (96, "line", {}), loop=True, also=lambda f: dict(lean=1.2 * wave(f, 96, 2), nod=2. * wave(f, 96, 1, .3), look=8 * wave(f, 96, 1, .55), lp=(0, .015 * wave(f, 96, 1), .012 * wave(f, 96, 2, .2)), tip=2 * wave(f, 96, 1, .4)))
UPRIGHT = {k: KIND[k] for k in ("z", "y", "tilt", "lean", "rp", "rs", "slide", "lp", "ls", "lk", "lf", "nod")}
make("GetUp", {**KIND, **SAT}, (9, "inout", dict(lean=30., tilt=4., y=.06, nod=-6., rp=(.42, .34, .95), slide=.165)), (26, "inout", UPRIGHT), steps_=[("r", 0, 9, (.150, .12, -14.), .05), ("l", 3, 13, (-.140, .10, 12.), .05), ("r", 14, 24, (.150, -.070, -14.), .05), ("l", 18, 26, (-.140, .060, 12.), .03)])
make("SitDown", KIND, (12, "inout", dict(lean=26., tilt=2., z=-.20, y=.0, nod=4.)), (32, "inout", SAT), steps_=[("r", 0, 14, (.170, .400, -14.), .05), ("l", 6, 20, (-.170, .360, 14.), .05)])
# Something out of his cloak, held out to you: there from frame 18 to 40, let go at 40.
make("Give", KIND, (8, "inout", dict(lp=(-.17, .19, 1.02), lf=.9, ls=(.5, .8, .2), lk=(.3, .4, -.8), nod=12., look=-8.)), (20, "inout", dict(lp=(-.10, .56, 1.16), ls=(-.75, .35, .55), lk=(-.10, .95, .20), le=(-.75, .10, -.75), lf=.6, lean=13., nod=8., look=0.)),
     (40, "line", dict(lean=14., nod=10.)), (46, "inout", dict(lf=.05, tip=6.)), (66, "inout", BACK_TO("lp", "ls", "lk", "le", "lf", "lean", "nod", "look", "tip")))
# Out there: his left arm shows the way from frame 14 to 40.
make("Point", KIND, (14, "inout", dict(lp=(-.640, .400, 1.480), ls=(.20, .30, .93), lk=(-.80, .58, .05), le=(-.40, -.40, -.80), lf=.12, twist=-14., look=-42., nod=-4., side=-3.)), (40, "line", dict(look=-40., lp=(-.645, .405, 1.488))),
     (58, "inout", BACK_TO("lp", "ls", "lk", "le", "lf", "twist", "look", "nod", "side")))
# Alone, before the place that stays empty.
make("Mourn", {**KIND, "lp": (-.055, .300, 1.290), "ls": (-.45, .10, .89), "lk": (.86, .32, .40), "le": (-.75, .10, -.75), "lf": .2, "lean": 8., "nod": 24., "rp": (.39, .20, 1.10)}, (120, "line", {}), loop=True,
     also=lambda f: dict(z=-.008 + .006 * wave(f, 120), lean=1.4 * wave(f, 120, 2), nod=2 * wave(f, 120, 1, .3), shrug=1.5 * wave(f, 120, 2, .1)))

# ==== out =============================================================================================================================
MINE = [c for c in TRACK if c not in theirs]
for c in theirs:
    bpy.data.actions.remove(bpy.data.actions[c])
with tempfile.TemporaryDirectory() as t:
    made = finish_parts(Path(t), "LanternFriend", rig, PARTS_ALL, actions=MINE)
    shutil.copy(Path(t) / "LanternFriend_Animations.fbx", ROOT / "LanternFriend_Animations.fbx")
for c in MINE:
    d = TRACK[c]
    lamp = [f["lamp"] @ HEAD["lamp"] for f in d]
    print("LAMP", c, len(d) - 1, *(f"{i}:({p.x:.2f} {p.y:.2f} {p.z:.2f})" for i, p in enumerate(lamp) if i % 10 == 0 or i == len(d) - 1))
if PREVIEW:
    view = Look(rig, made, (420, 440), .008)
    option = lambda key, other: next((a[len(key) + 1:] for a in sys.argv if a.startswith(key + "=")), other)
    count, yaw = int(option("frames", 6)), float(option("yaw", 25))
    for c in [c for c in MINE if not ONLY or c in ONLY]:
        last = len(TRACK[c]) - 1
        for f in sorted({round(i * last / (count - 1)) for i in range(count)}):
            view.show(*KINDLY)
            view.pose(c, f + 1)
            view.shot(f"c_{c}_{f:03d}", yaw, (0, .35, 1.30), 3.9, .16)
