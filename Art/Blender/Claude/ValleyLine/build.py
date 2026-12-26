"""What makes the Lost Valley's broken washing line plain (N248): small pieces that ../LostValleyLand/build.py doesn't have.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Coordinates are Unity's own (x east, y up, z north, metres). They go into the valley's own folder and are imported with it:
  LV_Hold    an empty hold on the pole, along x, standing off it from 0; it shines while nobody has it
  LV_Stake   a forked stake that the pole's upper end was blown against; the fork is 1.28 m high, open along x
  LV_Foot    four stones and a gold ring: where the pole's foot goes
"""
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(ROOT.parent))
from scenekit import *

bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(248)
painted, glow = material("LV_painted", "ffffff"), material("LV_glow", "ffffff")
GOLD_, GOLD_LIT_ = lin("c49a45"), lin("ecca7c")
TIMBER, STONE_ = [lin(h) for h in ("5f4751", "523c49", "6f555a")], [lin(h) for h in ("ddd0cc", "cdbfc4", "d5c7c6")]

hold = Module("LV_Hold", glow)
for s in (-1, 1):
    tube(hold, (s * .26, .10, 0), (s * .22, .34, 0), .035, .035, GOLD_, n=7, bevel=0, ao=0)
tube(hold, (-.25, .34, 0), (.25, .34, 0), .05, .05, GOLD_LIT_, n=8, bevel=0, ao=0)

stake = Module("LV_Stake", painted)
tube(stake, (.05, -.35, .04), (0, 1.10, 0), .11, .08, TIMBER[0], n=8, bevel=.02)
for s, tall in ((-1, 1.70), (1, 1.54)):
    tube(stake, (0, 1.04, 0), (0, 1.30, s * .17), .065, .05, TIMBER[1], n=7, bevel=.015)
    tube(stake, (0, 1.28, s * .165), (.02, tall, s * .21), .05, .025, TIMBER[2], n=7, bevel=.01)
for a, r in ((20, .24), (150, .26), (265, .22)):
    stone(stake, (cos(radians(a)) * .22, .04, sin(radians(a)) * .22), (r * 1.3, r, r), a, rough=.05, chips=2, tint=random.choice(STONE_), bevel=.03)

foot = Module("LV_Foot", painted)
for k in range(4):
    a = 45 + 90 * k
    stone(foot, (cos(radians(a)) * .33, .06, sin(radians(a)) * .33), (.34, .30, .26), 90 - a, rough=.04, chips=2, tint=STONE_[k % 3], bevel=.03)
ring_ = [V((cos(2 * pi * k / 14) * .19, .20, sin(2 * pi * k / 14) * .19)) for k in range(15)]
for p, q in zip(ring_, ring_[1:]):
    tube(foot, p, q, .03, .03, GOLD_LIT_, n=6, bevel=0, ao=0)

modules = [hold, stake, foot]
objects = export(ROOT.parent / "LostValleyLand" / "FBX", modules)
print("[line]", {m.name: m.tris() for m in modules})
if "preview" in sys.argv:
    for k, name in enumerate(("LV_Hold", "LV_Stake", "LV_Foot")):
        objects[name].location = (-(k - 1) * 1.1, 0, 0)
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    preview(out, [painted, glow], material("none", "4a9aa4"), [("line", 0, 0, 25, 3.4)])
