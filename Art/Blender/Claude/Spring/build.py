"""Claude's echo spring: a low basin whose water gives a player one more echo. For the twin-bell test stage.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
SP_Basin is the stone and brass, SP_Water the pool, both with their origin on the ground at the middle. Game coordinates:
x east, y up, z north, metres. It uses the market's stone and brass, so it fits Saltcoast.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1]), str(Path(__file__).resolve().parents[1] / "Market")]
from scenekit import *

ROOT = Path(__file__).resolve().parent
random.seed(7)
bpy.ops.wm.read_factory_settings(use_empty=True)
from parts import *
painted, pool = material("SP_painted", "ffffff"), material("SP_water", "1f8c93")
basin, water = Module("SP_Basin", painted), Module("SP_Water", pool)

at = lambda a, r, y: V((cos(a) * r, y, sin(a) * r))
STONES = 11
for low, high, inner, outer, tint in ((0, .13, .66, 1.08, 1), (.11, .40, .70, .98, 0), (.38, .50, .64, 1.04, 2)):
    turn = random.random()
    for k in range(STONES):
        a, b = (2 * pi * (k + turn + e) / STONES for e in (.012, .988))
        ring = [at(t, r, y) for t in (a, (a + b) / 2, b) for r in (inner, outer) for y in (low, high)]
        hull(basin, ring, QUOIN[tint] * random.uniform(.93, 1.05), bevel=.022, moss=.25 if low == 0 else 0)
# A brass band under the rim, a floor, and a post the water rises round.
for k in range(24):
    a, b = 2 * pi * k / 24, 2 * pi * (k + 1.02) / 24
    hull(basin, [at(t, r, y) for t in (a, b) for r in (.96, 1.005) for y in (.30, .36)], BRASS * random.uniform(.95, 1.08), bevel=.006, ao=0)
tube(basin, (0, .0, 0), (0, .08, 0), .72, .72, SLATE[4], n=22, bevel=0, ao=0)
tube(basin, (0, .05, 0), (0, .46, 0), .15, .11, QUOIN[2], n=10, bevel=.012)
tube(basin, (0, .46, 0), (0, .54, 0), .10, .25, BRASS, n=14, bevel=.01, ao=0)
tube(basin, (0, .54, 0), (0, .58, 0), .25, .23, BRASS * 1.1, n=14, bevel=.008, ao=0)
# The pool, and what stands in the bowl. Red is foam, as in the harbour.
def pond(r, y, rings, n=26, foam=lambda q: 0):
    points, faces, colors = [V((0, y, 0))], [], []
    for i in range(1, rings + 1):
        points += [at(2 * pi * k / n, r * i / rings, y) for k in range(n)]
    shade = lambda i: V((foam(i / rings), 0, 0))
    for k in range(n):
        faces.append([0, 1 + (k + 1) % n, 1 + k]); colors.append([shade(0), shade(1), shade(1)])
        for i in range(rings - 1):
            p, q = 1 + i * n + k, 1 + i * n + (k + 1) % n
            faces.append([p, q, q + n, p + n]); colors.append([shade(i + 1), shade(i + 1), shade(i + 2), shade(i + 2)])
    water.add(points, faces, colors, [(p.x, p.z) for p in points])
pond(.70, .36, 5, foam=lambda q: max(0, q - .75) * 2 + max(0, .3 - q) * 1.6)
pond(.215, .592, 2, foam=lambda q: .35)

objects = export(ROOT / "FBX", [basin, water])
print("SPRING", {m.name: m.tris() for m in (basin, water)})
assert sum(p.area * (1 if p.normal.z > 0 else -1) for p in objects["SP_Water"].data.polygons) > 1, "the water faces up"
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "Spring.blend"), compress=True)
if "preview" in sys.argv:
    preview(Path(sys.argv[sys.argv.index("preview") + 1]), (painted,), pool, (("sp_play", 0, 0, 29, 20.5), ("sp_near", 0, 0, 32, 4.2)))
