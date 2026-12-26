"""The Lantern Keeper thrown aside by his own echo: he crawls out of the ring, lies down on his face and is dead. On the same rig as the fight's clips.

Blender 4.2, background:  blender -b --python-exit-code 1 -P dying.py [-- preview <folder> [only=<clips>] [frames=6] [yaw=60]]
Like onway.py: the man is built by build.py's own steps, and this makes only LanternKeeper_Dying.fbx (the rig with the clips below, 30 frames
a second). It looks to -Z in the FBX like the others. Used by Editor/LanternKeeperBuilder.cs; the metres of a stroke are KeeperMoves.Stroke.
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
WEARS = ("LK_Body", "LK_FightFace", "LK_FightCloak", "LK_FightLight", "LK_Lantern")
for step in ("figure.py", "things.py", "solver.py"):
    exec(compile((ROOT / step).read_text(encoding="utf-8"), step, "exec"))
# Of the fight's clips only what the poses here start from: how he goes down on his hands.
exec(compile((ROOT / "poses.py").read_text(encoding="utf-8"), "poses.py", "exec"))
exec(compile((ROOT / "poses2.py").read_text(encoding="utf-8").split('make("TripEnd"')[0], "poses2.py", "exec"))
theirs = list(TRACK)

# ==== he crawls ========================================================================================================================
# On his belly almost: a hand goes ahead and holds, he draws himself up to it, a knee pushes, the other leg drags. Two strokes in the loop,
# STROKE metres each. What is on the floor goes back evenly: the game moves him by the clip's place, so nothing slides however slow he gets.
N, STROKE, HOLDS = 60, .42, .66
LOW = {**down_, "z": -.600, "y": -.05, "tilt": 47., "lean": 42., "twist": 0., "look": 0., "nod": 14., "shrug": 9., "side": 0.,
       "rs": (-.93, .30, .05), "rk": (.18, .97, -.05), "re": (.80, -.35, .55), "rf": .30, "ls": (.93, .30, .05), "lk": (-.18, .97, -.05), "le": (-.80, -.35, .55), "lf": .30,
       "rp": (.290, .700, .075), "lp": (-.290, .700, .075), "fr": (.175, -.760, 0., -16., 78.), "fl": (-.175, -.760, 0., 16., 78.), "go": 0., "weight": 2.6, "apart": 0., "droop": 0., "crook": 0., "crooky": 0., "cp": (0., 0., 0.)}
def stroke(f, late):
    """Where a hand or a knee is on its way: (metres ahead of its middle, how high it is lifted 0 to 1)."""
    t, run = (f / N - late) % 1, 2 * STROKE * HOLDS
    if t < HOLDS:
        return run * (.5 - t / HOLDS), 0.
    u = (t - HOLDS) / (1 - HOLDS)
    return run * (-.5 + u * u * (3 - 2 * u)), sin(pi * u)
def crawling(f):
    (ry, rh), (ly, lh) = stroke(f, 0.), stroke(f, .5)
    (ay, ah), (by, bh) = stroke(f, .44), stroke(f, .94)                        # the knee on the other side comes with the hand
    s = lambda shift=0., k=1: sin(2 * pi * (k * f / N + shift))
    return dict(rp=(.05 * rh, ry, .075 * rh), lp=(-.05 * lh, ly, .060 * lh), fr=(.09 * ah, ay * 1.05 + .06, .0, 0., 0.), fl=(-.03 * bh, by * .60 - .12, .0, 0., 0.),
                twist=11 * s(.16), yaw=-5 * s(.16), side=5 * s(.10), roll=6 * s(.42), x=.020 * s(.30), z=.022 * s(.05, 2), lean=3.5 * s(.30, 2), nod=11 * s(.55, 2), look=6 * s(.2), tip=5 * s(.4),
                rf=.35 * (1 - rh), lf=.35 * (1 - lh))
make("Crawl", LOW, (N, "line", {}), loop=True, also=crawling)
# From where he fell on his hands into the crawl's first frame.
first = {k: plus(LOW[k], v) for k, v in crawling(0).items()}
CRAWL0 = {**LOW, **first}
make("ToCrawl", down_, (20, "inout", dict(nod=10., z=-.50, lean=50., tilt=36., side=6., tip=8.)), (44, "inout", CRAWL0), settle=False)

# ==== and lies down ====================================================================================================================
# One more hand goes out, takes hold, and pulls nothing any more: the arms give way, he comes down on his breast and his brow, the fingers open.
FLAT = dict(z=-.842, y=-.02, x=.015, tilt=88., lean=6., twist=4., yaw=5., side=5., roll=0., look=0., nod=60., tip=12., shrug=6., aim=1., aimv=(.86, -.36, -.36), calm=1.,
            fr=(.190, -.905, .020, -24., 104.), fl=(-.150, -.950, .020, 30., 108.))
make("LieDown", {**CRAWL0, "aimv": FLAT["aimv"]}, (20, "inout", dict(rp=(.200, .990, .150), rf=.05, lean=30., nod=-16., twist=-12., side=-4.)), (30, "in", dict(rp=(.190, 1.010, .060), rf=.10, nod=-10.)), (42, "inout", dict(rf=.75, nod=-18., lean=34., twist=-8.)),
     (62, "inout", dict(rf=.55, z=-.66, tilt=62., lean=26., nod=22., lp=(-.44, .56, .070), y=-.06)),
     (74, "in", {**FLAT, "rf": .50, "lf": .30, "rp": (.200, 1.040, .060), "lp": (-.620, .430, .050), "le": (-.35, -.90, .0), "ls": (.20, .95, .05), "lk": (-.95, .20, -.05), "re": (.95, -.10, .20), "z": -.835}), (80, "out", dict(z=-.846, nod=66.)), (112, "inout", dict(rf=.12, lf=.18, nod=60., z=-.842)))
make("Dead", {**CRAWL0, **FLAT, "rf": .12, "lf": .18, "rp": (.200, 1.040, .060), "lp": (-.620, .430, .050), "le": (-.35, -.90, .0), "ls": (.20, .95, .05), "lk": (-.95, .20, -.05), "re": (.95, -.10, .20)}, (30, "line", {}))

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
    view = Look(rig, made, (560, 400), .008)
    option = lambda key, other: next((a[len(key) + 1:] for a in sys.argv if a.startswith(key + "=")), other)
    count, yaw = int(option("frames", 6)), float(option("yaw", 60))
    for c in [c for c in MINE if not ONLY or c in ONLY]:
        last = len(TRACK[c]) - 1
        for f in sorted({round(i * last / (count - 1)) for i in range(count)}):
            view.show(*WEARS)
            view.pose(c, f + 1)
            view.shot(f"c_{c}_{f:03d}", yaw, (0, .0, .40), 2.6, .30)
            if c == "Dead" and f in (0,):
                for k, (turned, lift) in enumerate(((90, .02), (0, .3), (60, 3.))):
                    view.shot(f"d_{c}_{k}", turned, (0, .0, .40), 2.6, lift)
else:
    with tempfile.TemporaryDirectory() as t:
        finish_parts(Path(t), "Dying", rig, PARTS_ALL, actions=MINE)
        shutil.copy(Path(t) / "Dying_Animations.fbx", ROOT / "LanternKeeper_Dying.fbx")
