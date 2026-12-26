"""What shows how far Highmarch's winch is wound, apart from the land so that build.py need not run again.
Blender 4.2, background:  blender -b --python-exit-code 1 -P winch.py [-- preview <folder>]

  HM_WinchWeight  a stone block in a gold band on 12 m of chain that goes up through the rock (origin: the middle of its foot)
  HM_WinchSnow    a heavy load of snow, 2.7 m long, as it lies on the beam over the wheel (origin: the middle of its foot)
"""
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
from highland import *

random.seed(185)
mats = {n: material("HM_" + n, "ffffff") for n in ("painted",)}
weight, snow = (Module(n, mats["painted"]) for n in ("HM_WinchWeight", "HM_WinchSnow"))
STEEL = [lin("6a6672"), lin("7a7684"), lin("5a5662")]

# Broad below, narrower above, so that it looks as heavy as it is.
stone(weight, (0, .26, 0), (.86, .52, .7), 0, rough=.025, chips=2, tint=MASON[1], bevel=.05)
stone(weight, (0, .66, 0), (.72, .34, .58), 2, rough=.025, chips=2, tint=MASON[2], bevel=.05)
box(weight, (0, .3, 0), (.92, .16, .76), tint=GOLD, bevel=.03)
for e in (-1, 1):
    box(weight, (e * .24, .46, -.37), (.1, .9, .06), tint=GOLD, bevel=.02)
    lump(weight, (e * .24, .3, -.42), .07, GOLD_LIT, n=8, bevel=0, ao=0)
lump(weight, (0, .52, -.36), .13, CRIMSON, n=12, bevel=0, ao=.1)
tube(weight, (0, .8, 0), (0, 1., 0), .2, .12, GOLD, n=10, bevel=.03)
for k in range(28):
    y, side = 1.14 + k * .41, k % 2
    corners = [(-.12, .21), (.12, .21), (.12, -.21), (-.12, -.21)]
    for (a, b), (c, d) in zip(corners, corners[1:] + corners[:1]):
        p, q = V((a, y + b, 0)), V((c, y + d, 0))
        if side:
            p, q = V((0, p.y, a)), V((0, q.y, c))
        tube(weight, p, q, .055, .055, STEEL[k % 3], n=5, bevel=0, ao=0, edge=.2)

for x, wide, tall in ((-.95, .85, .5), (-.35, 1., .74), (.35, 1.05, .66), (.98, .8, .46)):
    # Round and sagging a little over the edge of the beam.
    points = []
    for _ in range(46):
        a, h = random.uniform(0, 2 * pi), random.random()
        r = math.sqrt(1 - h * h * .92)
        points.append(V((x + cos(a) * r * wide * .55, -.16 * r + h * tall + .06, sin(a) * r * .5)))
    hull(snow, points, SNOW, bevel=.05, ao=.12)
for k in range(9):
    x = -1.15 + k * .29 + random.uniform(-.05, .05)
    tube(snow, (x, -.04, -.42), (x + random.uniform(-.03, .03), -random.uniform(.22, .5), -.42), .055, .008, ICE[k % len(ICE)], n=5, bevel=0, ao=0)

modules = [weight, snow]
print("[winch]", {m.name: m.tris() for m in modules})
objects = export(ROOT / "FBX", modules)
if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    from mathutils import Matrix
    def bring(name, x, y, z, pitch=0., yaw=0.):
        bpy.ops.import_scene.fbx(filepath=str(ROOT / "FBX" / f"{name}.fbx"))
        o = bpy.context.selected_objects[0]
        o.data.materials.clear(); o.data.materials.append(mats["painted"])
        o.matrix_world = Matrix.Translation((-x, -z, y)) @ Matrix.Rotation(radians(yaw), 4, "Z") @ Matrix.Rotation(radians(pitch), 4, "X") @ o.matrix_world
    # Beside the real wheel, levers and frame: the left weight at rest, the right one half way.
    places = __import__("json").loads((ROOT / "FBX" / "places.json").read_text())["winch"]
    wx, wy, wz = places["wheel"]
    bring("HM_Stone", -wx, 2.7 - wy, -wz); bring("HM_Wheel", 0, 2.7, 0)
    for e in (-1, 1):
        bring("HM_Lever", e * 3.9, .95, -3.3, pitch=-48)
    o = objects["HM_WinchWeight"]; o.location = (2.9, 1.1, 1.15)
    bring("HM_WinchWeight", 2.9, 2.45, -1.1)
    o = objects["HM_WinchSnow"]; o.location = (1.45, -.2, 4.32)
    bring("HM_WinchSnow", 1.45, 4.32, .2, yaw=180)
    preview(out, list(mats.values()), material("none", "4a9aa4"), [("winch", 0, -1, 26, 14), ("winch-near", -1.6, -1, 12, 9)])
