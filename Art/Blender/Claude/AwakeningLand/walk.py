"""Walks Awakening's land without the game: from where one wakes, over the ground's own mesh, round every solid, stopped by the rail.

blender -b AwakeningLand.blend --python-exit-code 1 -P walk.py
Says which of the scene's places can be reached, how high the ground is there, and how much room a player has. It knows the player's
radius, step and slope; it knows nothing of enemies, triggers or the game's own colliders.
"""
import sys
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
import json, math
from collections import deque
import bpy
import numpy as np
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree

RADIUS, STEP, MILL, COURT = .45, .25, (13., 208.), 9.15
P = json.loads((ROOT / "FBX" / "places.json").read_text(encoding="utf-8"))
def tree(prefix):
    points, faces = [], []
    for o in bpy.data.objects:
        if o.type == "MESH" and o.name.startswith(prefix):
            k, m = len(points), o.matrix_world
            points += [m @ v.co for v in o.data.vertices]; faces += [[k + i for i in p.vertices] for p in o.data.polygons]
    return BVHTree.FromPolygons(points, faces)
LAND, RAIL = tree("WK_Land"), tree("WK_Rail")
solids = [(s["at"], s["size"], math.radians(s["yaw"])) for s in P["solids"]]

def ground(x, z):
    """The highest walkable surface of the land, or None."""
    if math.hypot(x - MILL[0], z - MILL[1]) < COURT:
        return 0.
    hit = LAND.ray_cast(V((-x, -z, 40)), V((0, 0, -1)))
    return hit[0].z if hit[0] is not None and hit[1].z > .7 else None
def blocked(x, y, z, r=RADIUS):
    for (sx, sy, sz), (w, h, d), a in solids:
        if sy + h / 2 < y + .3 or sy - h / 2 > y + 1.7:
            continue
        u, v = x - sx, z - sz
        p, q = u * math.cos(a) - v * math.sin(a), u * math.sin(a) + v * math.cos(a)
        if math.hypot(max(abs(p) - w / 2, 0), max(abs(q) - d / 2, 0)) < r:
            return True
    c = V((-x, -z, y + .9))
    near = RAIL.find_nearest(c, r)
    return near[0] is not None
def crosses(a, b):
    p, q = V((-a[0], -a[2], a[1] + .9)), V((-b[0], -b[2], b[1] + .9))
    return RAIL.ray_cast(p, (q - p).normalized(), (q - p).length)[0] is not None

key = lambda x, z: (round(x / STEP), round(z / STEP))
wake = P["wake"]; start = key(wake[0], wake[2])
seen = {start: ground(wake[0], wake[2])}
todo = deque([start])
while todo:
    k = todo.popleft(); y = seen[k]; a = (k[0] * STEP, y, k[1] * STEP)
    for d in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        n = (k[0] + d[0], k[1] + d[1])
        if n in seen:
            continue
        x, z = n[0] * STEP, n[1] * STEP
        h = ground(x, z)
        if h is None or abs(h - y) > max(.3, STEP) or blocked(x, h, z) or crosses(a, (x, h, z)):
            continue
        seen[n] = h; todo.append(n)
xs, zs = [k[0] * STEP for k in seen], [k[1] * STEP for k in seen]
print(f"[walk] {len(seen) * STEP ** 2:.0f} square metres can be reached, x {min(xs):.1f} to {max(xs):.1f}, z {min(zs):.1f} to {max(zs):.1f}, heights {min(seen.values()):.2f} to {max(seen.values()):.2f}")

def near(x, z, r=.6):
    best = [(math.hypot(k[0] * STEP - x, k[1] * STEP - z), h) for k, h in seen.items() if abs(k[0] * STEP - x) < r and abs(k[1] * STEP - z) < r]
    return min(best) if best else None
def room(x, z):
    """Metres to the nearest thing one cannot walk on."""
    for r in np.arange(.25, 9, .25):
        for t in np.arange(0, 6.3, .3):
            if key(x + math.cos(t) * r, z + math.sin(t) * r) not in seen:
                return r
    return 9.
PLACES = {
    "wake": (-3, -2), "guide 1": (0, 1.5), "guide 2": (0, 6), "guide 3": (0, 10), "checkpoint landing": (0, 12), "pursuit starts": (0, 25), "hurdle": (0, 27), "bramble": (0, 30.3), "checkpoint combo": (0, 34),
    "combo memory": (-1, 39), "combo notches": (0, 36.68), "seam one": (-8, 44.5), "checkpoint dodge": (0, 52), "dodge memory": (-1, 57), "seam two": (9, 62.3), "basin": (1.9, 65), "checkpoint parry": (0, 70), "parry memory": (-1, 75), "seam three": (-9, 80.2),
    "death memory": (-1, 88), "checkpoint bridge": (2, 96), "barricade": (7.5, 109), "relic (beside)": (10.2, 105.2), "belvedere": (18, 71.8), "stairs down": (-5.6, 103.2), "brook": (-8, 110), "isle": (-12.6, 113.6), "path down": (-16, 100),
    "checkpoint village": (12, 118), "walled gate": (13, 119.2), "well (beside)": (13, 127), "spring (beside)": (10.7, 137.6), "PearSeller": (9.88, 130.1), "Baker": (16.14, 129), "Gardener": (16.55, 141), "Host": (20.79, 137.73), "Visitor": (17.28, 137),
    "violet disc": (10.1, 144.6), "golden disc": (15.9, 144.6), "echo gate": (13, 146.8), "checkpoint orchard": (13, 150), "orchard in": (13, 161.7), "orchard fight": (13, 167), "spawn 1": (8, 177), "spawn 2": (18, 177), "spawn 3": (13, 179.5), "spawn 4": (10.5, 174),
    "orchard out": (13, 182.3), "checkpoint knoll": (13, 187), "new checkpoint knoll": (8.6, 187), "old mill spring": (10.5, 195), "checkpoint mill": (13, 197.5), "hare": (13, 210), "checkpoint after": (13, 219), "climb": (18, 230), "pass": (28, 253), "exit": (28, 257),
    "whirligig 1": (5.2, -2.5), "whirligig 2": (-5.8, 78.6), "whirligig 3": (4.3, 141.6), "whirligig 4": (8.6, 134), "whirligig 5": (19.2, 165), "west house": (4.4, 125), "cottage": (21.4, 137),
}
for name, (x, z) in PLACES.items():
    got = near(x, z)
    print(f"[walk] {name:22} ({x:6.2f}, {z:6.2f})", "NOT REACHED" if got is None else f"y {got[1]:5.2f}  {'beside, ' + format(got[0], '.2f') if got[0] > .2 else 'on it'}  room {room(x, z):.2f}")
