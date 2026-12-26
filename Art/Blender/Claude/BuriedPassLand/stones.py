"""What falls and rolls in the Buried Pass, each with its own origin, apart from the land so that build.py need not run again.
Blender 4.2, background:  blender -b --python-exit-code 1 -P stones.py [-- preview <folder>]

  BP_Boulder   a piece of the mountain, 5.4 m long east and west and 2.7 m high: it falls into the ram's court and gives shelter
  BP_Rock      a smaller one, 1.9 m, its middle at the origin: it breaks where it lands
  BP_Snowball  2 m wide, its middle at the origin: it comes down the slope across the gale road
"""
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
from highland import *
import highland

random.seed(104)
mats = {n: material("BP_" + n, "ffffff") for n in ("painted",)}
boulder, small, ball = (Module(n, mats["painted"]) for n in ("BP_Boulder", "BP_Rock", "BP_Snowball"))
VIOLET = lin("8f86c8")
wave = lambda seed: (lambda x, z: noise.noise(V((x * .5 + seed, 3, z * .5))))
highland.settle(patch_at=wave(1), fine_at=wave(7), cliffs=boulder)

def crag(module, at, size, yaw=0., pitch=0., roll=0., n=18, snow=.8):
    rock(at, size, yaw, pitch, roll, n=n, into=Bedrock(module, snow))

# One great slab that has split along its beds, and what is wedged at its foot. Longer than it is deep, like the walls it stands in for.
crag(boulder, (-.35, 1.2, 0), (4.3, 2.6, 2.3), 4, 0, -5, n=26)
crag(boulder, (1.55, .95, -.05), (2.5, 2.1, 2.2), -9, 0, 8, n=22)
crag(boulder, (-2.0, .7, .1), (1.6, 1.6, 1.9), 14, 0, 6, n=18)
crag(boulder, (-.2, 2.35, .05), (2.6, .7, 1.7), -6, 0, -6, n=18)
for x, z, s in ((-2.3, -.95, .6), (-1.1, -1.25, .5), (.7, -1.2, .7), (2.1, -.95, .55), (2.5, .5, .5), (-2.6, .5, .5), (.2, 1.2, .6), (1.7, 1.05, .45)):
    crag(boulder, (x, s * .3, z), (s * 1.5, s, s * 1.2), random.uniform(0, 180), n=12)
for x, z, s in ((-1.7, -1.2, .7), (1.5, -1.25, .8), (.1, -1.35, .6), (2.7, -.1, .6), (-2.8, -.2, .6)):
    lump(boulder, (x, .05, z), s, SNOW.lerp(SNOW_BLUE, random.uniform(0, .35)), squash=.35, n=10, bevel=0, ao=.12)

crag(small, (0, 0, 0), (1.9, 1.6, 1.7), 20, 8, 5, n=22, snow=.9)
crag(small, (.45, .35, -.3), (1., .9, 1.), -30, 0, 20, n=14, snow=.9)
crag(small, (-.5, -.2, .35), (.9, .9, .9), 50, 10, 0, n=14, snow=.9)

# Snow that has rolled up more snow: ridges round it, stones and a twig caught in it.
verts, faces = BALL
points = [v * (1 + .09 * noise.noise(v * 2.2) + .05 * abs(sin(v.y * 7 + 2 * noise.noise(v * 1.3)))) for v in verts]
shade = [SNOW.lerp(VIOLET, clamp(.34 - p.y * .24 + .5 * noise.noise(p * 2.1))) for p in points]
ball.add(points, faces, [[shade[i] for i in f] for f in faces])
for k in range(9):
    d = V([random.gauss(0, 1) for _ in range(3)]).normalized()
    crag(ball, d * .95, (.34, .26, .3), random.uniform(0, 180), random.uniform(0, 90), n=10, snow=2)
for k in range(3):
    d = V([random.gauss(0, 1) for _ in range(3)]).normalized()
    tube(ball, d * .8, d * 1.35 + V((.1, .1, 0)), .05, .02, BARK[k], n=5, bevel=0)

modules = [boulder, small, ball]
print("[stones]", {m.name: m.tris() for m in modules})
objects = export(ROOT / "FBX", modules)
if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    for name, x in (("BP_Boulder", 0), ("BP_Rock", 4.6), ("BP_Snowball", -4.8)):
        objects[name].location = (-x, 0, 0 if name == "BP_Boulder" else 1)
    preview(out, list(mats.values()), material("none", "4a9aa4"), [("stones", 0, 0, 34, 16), ("stones-low", 0, 0, 12, 14)])
