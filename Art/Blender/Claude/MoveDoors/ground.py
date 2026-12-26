"""Measures the ground each move door stands on, in the door's own axes, and writes ground.json for build.py.

blender -b <land>.blend --python-exit-code 1 -P ground.py -- <door> <part of the ground's names, comma separated>
"""
import sys, json
from pathlib import Path
from math import radians, sin, cos
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
import bpy
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
from places import DOORS

name, wanted = sys.argv[sys.argv.index("--") + 1], sys.argv[sys.argv.index("--") + 2].split(",")
(x, y, z), yaw = DOORS[name]["at"], DOORS[name]["yaw"]
turn = radians(yaw)
trees = []
for o in bpy.data.objects:
    if o.type == "MESH" and any(w in o.name for w in wanted):
        trees.append(BVHTree.FromPolygons([o.matrix_world @ v.co for v in o.data.vertices], [list(p.vertices) for p in o.data.polygons]))
rows = {}
for i in range(-24, 25):
    for k in range(-6, 13):
        u, v = i * .5, k * .5
        wx, wz = x + u * cos(turn) + v * sin(turn), z - u * sin(turn) + v * cos(turn)
        hits = [h[0].z for t in trees for h in [t.ray_cast(V((-wx, -wz, y + 4)), V((0, 0, -1)), 14)] if h[0]]
        rows[f"{i},{k}"] = round(max(hits) - y, 3) if hits else -10.
path = ROOT / "ground.json"
data = json.loads(path.read_text()) if path.exists() else {}
data[name] = rows
path.write_text(json.dumps(data))
print("GROUND", name, [rows[f"{i},0"] for i in range(-16, 17, 2)], "along", [rows[f"0,{k}"] for k in range(-6, 13, 2)])
