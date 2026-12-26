"""Looks at a door in its own stage as the game does. The camera is the campaign's: 29 degrees down, 20.5 m away, field of view 40.

blender -b <land>.blend --python-exit-code 1 -P view.py -- <folder> <door> [hide=<parts of names>]
Writes <door>-shut, -nudge, -mid and -open, a near one, and one from where the party comes in.
"""
import sys, json
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
import bpy
from math import radians, sin, cos, pi
from mathutils import Vector as V, Matrix
from scenekit import preview, material

args = sys.argv[sys.argv.index("--") + 1:]
out, name = Path(args[0]), args[1]
out.mkdir(parents=True, exist_ok=True)
hide = [w for a in args if a.startswith("hide=") for w in a[5:].split(",")]
door = next(d for d in json.loads((ROOT / "FBX/doors.json").read_text())["doors"] if d["name"] == name)
for o in bpy.data.objects:
    if any(w in o.name for w in hide):
        o.hide_render = True
names = [f"MD_{p['model']}" for p in door["pieces"]] + [f"MD_{door['rest']}"] + [f"MD_{s}" for s in door["stays"]]
with bpy.data.libraries.load(str(ROOT / "MoveDoors.blend")) as (src, dst):
    dst.objects = list(names)
models = dict(zip(names, dst.objects))
for o in models.values():
    bpy.context.scene.collection.objects.link(o)
preview(out, list(bpy.data.materials), material("none", "4a9aa4"), [])
for l in bpy.data.lights:
    l.energy = 3
scene, cam = bpy.context.scene, bpy.context.scene.camera
cam.data.clip_end = 2000
swap = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))       # the game's axes to Blender's
yaw = Matrix.Rotation(radians(door["yaw"]), 3, "Y")
at = V(door["at"])

def euler(t):
    return Matrix.Rotation(radians(t[1]), 3, "Y") @ Matrix.Rotation(radians(t[0]), 3, "X") @ Matrix.Rotation(radians(t[2]), 3, "Z")

def put(o, pos, turn=(0, 0, 0), pivot=(0, 0, 0)):
    m = swap @ yaw @ euler(turn) @ swap.inverted()
    o.matrix_world = Matrix.Translation(swap @ (yaw @ (V(pivot) + V(pos)) + at)) @ m.to_4x4()

def pose(state):
    for s in door["stays"]:
        put(models[f"MD_{s}"], (0, 0, 0))
    rest = models[f"MD_{door['rest']}"]
    put(rest, (0, 0, 0))
    rest.hide_render = state in ("shut", "nudge")
    for p in door["pieces"]:
        o = models[f"MD_{p['model']}"]
        t = {"shut": 0, "nudge": 0, "open": 1}.get(state)
        if t is None:
            x = max(0, min(1, (.36 - p["after"]) / p["time"]))
            t = x * x if p["falls"] else x * x * (3 - 2 * x)
        o.hide_render = p["gone"] and t >= 1
        n = state == "nudge"
        put(o, V(p["nudgeMove"]) * n + V(p["openMove"]) * t, V(p["nudgeTurn"]) * n + V(p["openTurn"]) * t, p["pivot"])

def shoot(label, target, pitch=29, back=20.5, wide=1280):
    a = radians(pitch)
    cam.location = swap @ (target + V((0, .9, 0))) + V((0, cos(a), sin(a))) * back
    cam.rotation_euler = (radians(90) - a, 0, pi)
    scene.render.resolution_x, scene.render.resolution_y = wide, wide * 9 // 16
    scene.render.filepath = str(out / f"{name}-{label}.png")
    bpy.ops.render.render(write_still=True)

before = at + yaw @ V((0, 0, -2.2))
for state in ("shut", "nudge", "mid", "open"):
    pose(state)
    shoot(state, before)
pose("shut"); shoot("near", at, 22, 8.5)
pose("open"); shoot("near-open", at, 22, 8.5)
