"""Measures the built land, not the plan: blender -b TangledMileLand.blend -P measure.py
How wide each gap really is for somebody who walks (who can stand 0.3 m lower than the edge), lips on the way, and what solids stand on it."""
import bpy, json, math, sys
from pathlib import Path
import numpy as np
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent)]; sys.dont_write_bytecode = True
import land
def tree(name):
    o = bpy.data.objects[name]; o.data.calc_loop_triangles()
    return BVHTree.FromPolygons([tuple(v.co) for v in o.data.vertices], [tuple(t.vertices) for t in o.data.loop_triangles])
TREES = [tree("TM_Land"), tree("TM_Land_Road")]
def floor(x, z, top):
    """The highest floor under `top`, and how steep it is there (degrees)."""
    best = None
    for t in TREES:
        at, n, _, _ = t.ray_cast(V((-x, -z, top)), V((0, 0, -1)))
        if at and (best is None or at.z > best[0]):
            best = at.z, math.degrees(math.acos(min(1, abs(n.z))))
    return best
GAPS = (("lesson gap", (-14, 2), (-3, 2)), ("seal 1", (-12.4, 3), (-12.4, 13)), ("course A push", (12, 34.5), (2, 34.3)), ("A to stone", (10.6, 36.3), (7, 38.4)), ("stone to R1", (7, 38.4), (2, 35)), ("R1 R2", (-10, 33), (-16, 34.8)),
        ("R3 R4", (-45, 34.2), (-51, 35)), ("fork push 1", (-62.4, 37.5), (-62.4, 46.5)), ("fork push 2", (-62.4, 46.5), (-62.4, 56.2)), ("fork R5", (-63, 36.3), (-69, 37.6)), ("R5 tower", (-74.6, 41.5), (-76, 46)), ("tower R6", (-76, 46), (-75.6, 51)),
        ("R6 ledge", (-73.6, 54), (-66, 55.8)), ("seal 5", (-74, 54), (-74.2, 60.2)), ("seal 4", (-78, 46.4), (-82.2, 47.4)), ("course B push", (-53, 57.1), (-43, 57)), ("ledge root", (-53.4, 57), (-53, 59.4)), ("root R7", (-44, 60), (-43, 57)), ("R8 R9", (-11, 52.4), (-4.6, 52.6)), ("R9 head", (3, 52.8), (10, 52.3)))
for name, a, b in GAPS:
    a, b = np.array(a, float), np.array(b, float); d = (b - a) / np.hypot(*(b - a)); side = np.array([-d[1], d[0]])
    plan = lambda p: max((float(f[1]) for f in (land.walk(*p), land.in_air(*p)[:2]) if float(f[0]) > 0), default=None)
    ya, yb = plan(a), plan(b)
    out = []
    for off in (-1.2, -.6, 0, .6, 1.2) if "root" not in name and "seal 4" not in name else (-.4, 0, .4):
        ends = []
        for start, way, y in ((a, d, ya), (b, -d, yb)):
            last, level = 0, y
            for s in np.arange(0, np.hypot(*(b - a)), .05):
                f = floor(*(start + side * off + way * s), level + 1.5)
                if f is None or f[0] < level - .3:
                    break
                level, last = (f[0], s) if f[1] < 45 else (level, last)
            ends.append((last, level))
        out.append((np.hypot(*(b - a)) - ends[0][0] - ends[1][0], ends[1][1] - ends[0][1]))
    print("[gap] %-14s built %s  up %+.2f" % (name, " ".join("%.2f" % max(0, w) for w, _ in out), out[len(out) // 2][1]))
# The way itself: does the floor lie where the plan has it, without lips?
worst = []
x, z = np.meshgrid(np.arange(-82, 50, .5), np.arange(-12, 78, .5)); x, z = x.ravel(), z.ravel()
g, gy = land.walk(x, z); f, fy, which, names = land.in_air(x, z)
for inside, y, kind in ((g, gy, "ground"), (f, fy, "air")):
    bad = 0
    for px, pz, w, py in zip(x, z, inside, y):
        if w < .35:
            continue
        r = floor(px, pz, py + 1.2)
        if r is None or abs(r[0] - py) > .15 or r[1] > 40:
            bad += 1; worst.append((kind, round(float(px), 1), round(float(pz), 1), round(float(py), 2), None if r is None else (round(r[0], 2), round(r[1]))))
    print("[way]", kind, "places", int((inside > .35).sum()), "not as planned", bad)
print(worst[:30])
# Lips along the ways: how much the floor jumps from one 5 cm step to the next.
for name, line in [(k, v) for k, v in land.AIR.items()] + [("over the root", np.array([(-53.2, 57.5, 14.4), (-53.4, 59, 14.3), (-50.6, 61.2, 13.9), (-47.6, 61.8, 13.8), (-44.6, 60.6, 14.1), (-43.2, 58.4, 14.5), (-42.6, 56.8, 14.8)])), ("fork to tower to ledge", np.array([(-69, 37.6, 11.6), (-74, 41, 12.4), (-76, 46, 12.8), (-76, 50, 13.), (-74, 54, 13.6)]))]:
    worst_, before = (0, None), None
    for p, q in zip(line, line[1:]):
        for t in np.linspace(0, 1, max(2, int(math.hypot(q[0] - p[0], q[1] - p[1]) / .05))):
            c = p + (q - p) * t
            r = floor(c[0], c[1], c[2] + 1.)
            if r and before is not None and abs(r[0] - before) > abs(worst_[0]):
                worst_ = (round(r[0] - before, 2), (round(float(c[0]), 1), round(float(c[1]), 1)))
            before = r[0] if r else before
    print("[lip]", name, worst_)
L = json.loads((HERE.parents[3] / "docs/gameplay/tangled-mile/layout.json").read_text(encoding="utf-8"))
P = json.loads((HERE / "FBX/places.json").read_text(encoding="utf-8"))
def spots(o, path=""):
    if isinstance(o, dict):
        for k, v in o.items():
            yield from spots(v, path + "/" + k)
    elif isinstance(o, list):
        if len(o) == 3 and all(isinstance(v, (int, float)) for v in o):
            yield path, o
        else:
            for k, v in enumerate(o):
                yield from spots(v, f"{path}/{k}")
for path, (px, py, pz) in spots({k: v for k, v in L.items() if k in ("arrival", "checkpoints", "hollow", "gap", "snatchers", "court", "course")}):
    for s in P["solids"]:
        (sx, sy, sz), (w, h, d), a = s["at"], s["size"], math.radians(s["yaw"])
        dx, dz = px - sx, pz - sz
        lx, lz = dx * math.cos(a) - dz * math.sin(a), dx * math.sin(a) + dz * math.cos(a)
        if abs(lx) < w / 2 + .45 and abs(lz) < d / 2 + .45 and abs(py + .9 - sy) < h / 2 + .9:
            print("[solid]", path, (px, py, pz), "is in or beside the box at", s["at"])
