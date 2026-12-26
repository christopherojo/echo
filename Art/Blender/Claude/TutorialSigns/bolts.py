"""The bolts across what the players break together (docs notes N164): one for each of them, in the colour of their cloak.

  TL_Bolt      a bar with iron clasps, 2.6 m wide; white, so that the game's tint gives it a player's colour
  TL_BoltGem   the light in its middle, for the glowing material

Its origin is in its middle, its south side toward -z. Apart from build.py, so that nothing made there changes. Blender 4.2:
  blender -b --factory-startup --python-exit-code 1 -P bolts.py -- [folder for pictures]
"""
import random
import sys
from math import cos, pi, sin
from pathlib import Path

ROOT = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(ROOT.parent))

import bpy   # noqa: E402
from mathutils import Vector as V   # noqa: E402
from scenekit import Module, box, digest, export, hull, lin, material, preview, tube   # noqa: E402

random.seed(164)
bpy.ops.wm.read_factory_settings(use_empty=True)
painted = material("AW_painted", "ffffff")
CLOTH, PALE, IRON = V((.86, .86, .86)), V((1, 1, 1)), V((.2, .18, .22))


def bolt():
    m, gem = Module("TL_Bolt", painted), Module("TL_BoltGem", painted)
    box(m, (0, 0, 0), (2.5, .17, .12), 0, tint=CLOTH, bevel=.03)
    box(m, (0, .0, -.045), (2.34, .07, .06), 0, tint=PALE, bevel=.012)
    for side in (-1, 1):
        # Pointed ends, and the clasps that hold it.
        x = side * 1.25
        hull(m, [V((x + side * a, b, c)) for a, b, c in ((0, -.1, -.07), (0, .1, -.07), (0, -.1, .07), (0, .1, .07), (.17, 0, -.03), (.17, 0, .03))], PALE, bevel=.012, ao=.05)
        for at in (.52, .98):
            box(m, (side * at, 0, -.01), (.12, .25, .19), 0, tint=IRON, bevel=.02)
            tube(m, (side * at, 0, -.1), (side * at, 0, -.14), .04, .028, IRON * 1.7, n=8, bevel=0)
    # A setting like the diamonds under the signs.
    for r, z, tint in ((.2, -.055, IRON), (.155, -.085, PALE)):
        hull(m, [V((cos(pi / 2 * k) * r, sin(pi / 2 * k) * r, dz)) for k in range(4) for dz in (z, z + .09)], tint, bevel=.01, ao=0)
    hull(gem, [V((cos(pi / 2 * k) * .115, sin(pi / 2 * k) * .115, -.08)) for k in range(4)] + [V((0, 0, -.16))], PALE, bevel=0, ao=0)
    return m, gem


modules = [*bolt()]
objects = export(ROOT / "FBX", modules)
print("BOLTS", {m.name: m.tris() for m in modules}, "digest", digest(modules))
if "--" in sys.argv:
    preview(Path(sys.argv[sys.argv.index("--") + 1]), [painted], material("none", "4a9aa4"), [("bolt", 0, 0, 5, 9)])
