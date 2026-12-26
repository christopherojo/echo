"""Claude's checkpoint marks: the same small flame everywhere, on a stand made of what its stage is made of (note N046).

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Coordinates are the game's (x east, y up, z north, metres), the foot at the origin. Writes FBX/CM_*.fbx and marks.json, which says
which stage each stand belongs to and where on it the flame burns. Copied in by CheckpointMarkBuilder.

  CM_Hearth  Awakening          a ring of hearth stones under a budding pear twig
  CM_Bollard The Saltcoast      a mooring post with its rope, a ship's lantern on the arm
  CM_Salt    The Dry Shallows   a raked cone of salt with a brine dish on top
  CM_Stump   Greenwood          a hollow stump, the flame in the hollow
  CM_Cairn   Highmarch          stacked flat stones with a niche, a wind cloth on a pole
  CM_Snow    The Buried Pass    a stone lantern under a cap of snow
  CM_Ladle   Ashforge           a caster's bowl on three iron legs
  CM_Pear    The Lost Valley    a paper lamp on a bent pear branch over a washing stone
  CM_Crown   The Old Capital    a broken column in a cracked ring of brass
"""
import json
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parent))
sys.dont_write_bytecode = True
from scenekit import *

bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(46)
paint, leafy, fire = (material("CM_" + n, "ffffff") for n in ("painted", "leafy", "flame"))
SNOW, SALT = lin("eef2fb"), [lin(h) for h in ("f4ece6", "e9dfdc", "fbf5ee")]
SLATE = [lin(h) for h in ("8b8794", "7b7787", "9a95a0", "6f6b7b")]
PALE = [lin(h) for h in ("cfc4bb", "c1b5ad", "d9cfc4")]
RED, BLUE, LEAF = lin("c8574a"), lin("5a7fb8"), [lin("7f9a44"), lin("98ae55"), lin("5f7a37")]
marks = []

class Stand:
    """One mark: its solid part, its leaves and cloth, and where its flame burns."""
    def __init__(self, name, scene, flame, size=1.):
        self.solid, self.soft = Module("CM_" + name, paint), Module("CM_" + name + "_soft", leafy)
        marks.append(self)
        self.entry = {"scene": scene, "model": "CM_" + name, "x": flame[0], "y": flame[1], "z": flame[2], "size": size}

def disc(m, y, r0, r1, h, tint, n=12, at=(0, 0), **kw):
    tube(m, (at[0], y, at[1]), (at[0], y + h, at[1]), r0, r1, tint, n=n, **kw)

def ring(m, y, r, thick, high, tint, n=14, start=0, end=360, at=(0, 0), tilt=0.):
    """A band round the axis, whole or broken."""
    step = (end - start) / n
    for k in range(n):
        a, b = polar(start + k * step, r), polar(start + (k + 1) * step, r)
        lift = lambda p: V((p.x + at[0], y + p.x * tilt, p.z + at[1]))
        mid = (a + b) / 2
        box(m, lift(mid), (thick, high, (b - a).length * 1.06), yaw=-(start + (k + .5) * step), tint=tint * random.uniform(.92, 1.05), roll=degrees(math.atan(tilt)) if tilt else 0, bevel=.008, jitter=.03)

def rope(m, y, r, turns, thick=.03, at=(0, 0)):
    for k in range(turns):
        ring(m, y + k * thick * 1.7, r, thick, thick * 1.6, ROPE * random.uniform(.85, 1.02), n=12, at=at)

def leaves(m, at, n, reach, size, tints):
    for _ in range(n):
        d = V([random.gauss(0, 1) for _ in range(3)]).normalized()
        u = d.cross(V((0, 1, .1))).normalized()
        leaf(m, V(at) + d * reach * random.uniform(.3, 1), u, u.cross(d), size * random.uniform(.7, 1.2), .5, random.choice(tints))

def cloth(m, a, b, drop, tint, waves=5, sway=.07):
    """Hangs from the line a-b, a little blown."""
    a, b = V(a), V(b)
    rows = []
    for j in range(4):
        t = j / 3
        rows.append([a.lerp(b, i / waves) + V((0, -drop * t * (1 - .12 * sin(i * 2.1)), sin(i * 1.7 + t * 2) * sway * t + .10 * t * t)) for i in range(waves + 1)])
    loft(rows, tint, m)

# ---- Awakening ------------------------------------------------------------------------------------------------------
s = Stand("Hearth", "Awakening", (0, .3, 0), 1.05)
for k in range(8):
    p = polar(k * 45 + random.uniform(-6, 6), .43)
    stone(s.solid, (p.x, .12, p.z), (.32, random.uniform(.22, .32), .24), yaw=facing(k * 45), tint=random.choice(STONE), moss=.35, rough=.03)
disc(s.solid, 0, .4, .36, .12, lin("4d3c38"), bevel=.02)
for k in range(3):
    a = k * 120 + 20
    p, q = polar(a, .3, .13), polar(a + 180, .1, .36)
    tube(s.solid, p, q, .055, .045, random.choice(BARK), n=6)
twig = [V((-.42, .1, .22)), V((-.52, .6, .26)), V((-.44, 1.05, .2)), V((-.22, 1.36, .12)), V((.02, 1.46, .06))]
for k in range(len(twig) - 1):
    tube(s.solid, twig[k], twig[k + 1], .05 - k * .009, .041 - k * .009, BARK[0], n=6, bevel=.006)
for p in twig[2:]:
    for _ in range(4):
        flower(s.soft, p + V([random.uniform(-.12, .12) for _ in range(3)]), .085, up=(random.uniform(-.6, .6), .8, -.7), both=True)

# ---- The Saltcoast --------------------------------------------------------------------------------------------------
s = Stand("Bollard", "WarFront", (.44, 1.05, 0), .62)
disc(s.solid, 0, .4, .36, .14, STONE[1], n=10, bevel=.03)
disc(s.solid, .12, .2, .165, 1.5, TIMBER[0], n=9, bevel=.02)
disc(s.solid, 1.6, .22, .18, .1, IRON, n=9)
rope(s.solid, .36, .22, 5, .045)
lump(s.solid, (-.34, .1, -.3), .17, ROPE, squash=.6)
tube(s.solid, (0, 1.5, 0), (.5, 1.62, 0), .045, .04, IRON, n=6)
tube(s.solid, (.02, 1.2, 0), (.34, 1.56, 0), .026, .026, IRON, n=6)
tube(s.solid, (.44, 1.6, 0), (.44, 1.46, 0), .014, .014, IRON, n=5)
disc(s.solid, 1.38, .17, .04, .1, BRASS, n=8, at=(.44, 0))
disc(s.solid, .96, .15, .16, .06, BRASS, n=8, at=(.44, 0))
for k in range(6):
    p = polar(k * 60, .145)
    tube(s.solid, (.44 + p.x, 1.0, p.z), (.44 + p.x, 1.4, p.z), .012, .012, BRASS_LIT, n=5, bevel=0)

# ---- The Dry Shallows -----------------------------------------------------------------------------------------------
s = Stand("Salt", "SaltPans", (0, 1.08, 0), .85)
for k, (y, r) in enumerate(((0, .56), (.24, .44), (.48, .32), (.7, .22))):
    disc(s.solid, y, r, r * .76, .27, SALT[k % 3], n=11, bevel=.03, ao=.2, jitter=.03)
for k in range(9):
    p = polar(k * 40 + 8, random.uniform(.52, .64))
    lump(s.solid, (p.x, .05, p.z), random.uniform(.06, .12), random.choice(SALT), n=6)
disc(s.solid, .94, .13, .25, .11, lin("9a6b52"), n=12, bevel=.014)
ring(s.solid, 1.05, .235, .035, .035, lin("b98566"), n=14)
tube(s.solid, (.5, 0, -.12), (.2, 1.5, .24), .026, .022, TIMBER[2], n=6)
box(s.solid, (.2, 1.5, .24), (.46, .07, .05), yaw=20, tint=TIMBER[1])
for k in range(5):
    q = frame((.2, 1.5, .24), 20)(V((-.18 + k * .09, .07, 0)))
    tube(s.solid, q - V((0, .04, 0)), q + V((0, .06, 0)), .013, .01, TIMBER[0], n=5, bevel=0)

# ---- Greenwood ------------------------------------------------------------------------------------------------------
s = Stand("Stump", "Greenwood", (0, .42, -.1), .95)
for k in range(9):
    a = -56 + k * 41.5 - 10
    if 236 < a % 360 < 304:
        continue
    p, q = polar(a, .47), polar(a, .38, random.uniform(.8, 1.24))
    tube(s.solid, p, q, .17, .13, random.choice(BARK) * 1.12, n=7, bevel=.02)
    r = polar(a + random.uniform(-14, 14), .82)
    tube(s.solid, V((p.x, .13, p.z)), r, .11, .035, random.choice(BARK), n=6)
disc(s.solid, 0, .44, .4, .3, lin("6d4f40"), n=11)
for a, y in ((150, .5), (170, .72), (20, .62)):
    p = polar(a, .55, y)
    tube(s.solid, p, p + V((0, .05, 0)), .15, .05, lin("d8a25a"), n=9, bevel=.01)
for a in (200, 215, 340, 352):
    p = polar(a, .62)
    tube(s.solid, p, p + V((0, .14, 0)), .025, .02, PALE[2], n=6, bevel=0)
    tube(s.solid, p + V((0, .13, 0)), p + V((0, .2, 0)), .075, .02, lin("8d6fc4"), n=9, bevel=.008)
for a in range(0, 360, 40):
    if not 230 < a < 310:
        tuft(s.soft, polar(a, .56), .24, 5, tints=(LEAF[2], LEAF[1]))
leaves(s.soft, (.26, 1.22, .16), 16, .22, .09, LEAF)
leaves(s.soft, (-.3, 1.12, .2), 12, .18, .08, LEAF)

# ---- Highmarch ------------------------------------------------------------------------------------------------------
s = Stand("Cairn", "Highmarch", (0, .5, -.12), .72)
for x in (-.34, .34):
    stone(s.solid, (x, .24, 0), (.26, .5, .62), yaw=random.uniform(-6, 6), tint=random.choice(SLATE))
stone(s.solid, (0, .22, .22), (.7, .5, .24), tint=SLATE[1])
stone(s.solid, (0, .4, -.04), (.5, .1, .5), tint=SLATE[2])
for x in (-.33, .32):
    stone(s.solid, (x, .72, .02), (.22, .5, .56), yaw=random.uniform(-7, 7), tint=random.choice(SLATE))
stone(s.solid, (0, .72, .24), (.6, .5, .2), tint=SLATE[3])
y = .98
for w, h in ((.98, .15), (.76, .14), (.56, .13), (.36, .12), (.2, .13)):
    stone(s.solid, (random.uniform(-.03, .03), y + h / 2, .02), (w, h, w * .74), yaw=random.uniform(-14, 14), tint=random.choice(SLATE), rough=.03)
    y += h * .97
pole(s.solid, (.44, 0, .3), (.54, 2.05, .34), .035)
lashing(s.solid, (.535, 1.95, .338), (0, 1, 0), .05)
for k, tint in enumerate((RED, PALE[2], BLUE)):
    cloth(s.soft, (.54 + k * .3, 1.98 - k * .05, .34), (.82 + k * .3, 1.93 - k * .05, .36), .26, tint, waves=3)
tube(s.solid, (.54, 1.99, .34), (1.5, 1.82, .37), .009, .009, ROPE, n=4, bevel=0)

# ---- The Buried Pass ------------------------------------------------------------------------------------------------
s = Stand("Snow", "BuriedPass", (0, .87, 0), .62)
for k in range(8):
    p = polar(k * 45, random.uniform(.36, .5))
    lump(s.solid, (p.x, .04, p.z), random.uniform(.2, .28), SNOW, squash=.55, ao=.12, jitter=.02)
disc(s.solid, 0, .3, .24, .22, SLATE[1], n=6, bevel=.02)
disc(s.solid, .2, .13, .12, .46, SLATE[2], n=6, bevel=.015)
disc(s.solid, .64, .17, .32, .12, SLATE[0], n=6, bevel=.02)
for k in range(6):
    p = polar(k * 60 + 30, .23)
    box(s.solid, (p.x, .95, p.z), (.075, .4, .075), yaw=facing(k * 60 + 30), tint=SLATE[2])
disc(s.solid, 1.13, .46, .2, .16, SLATE[3], n=6, bevel=.02)
disc(s.solid, 1.21, .47, .17, .2, SNOW, n=12, bevel=.05, ao=.12, jitter=.02)
lump(s.solid, (0, 1.42, 0), .13, SNOW, ao=.1, jitter=.02)
for k in range(4):
    p = polar(k * 90 + 25, .43)
    tube(s.solid, (p.x, 1.2, p.z), (p.x, 1.2 - random.uniform(.12, .22), p.z), .026, .004, lin("cfe2f6"), n=5, bevel=0)

# ---- Ashforge -------------------------------------------------------------------------------------------------------
s = Stand("Ladle", "Ashforge", (0, .84, 0), .8)
RUST = [lin("5b4a4e"), lin("6a5452"), lin("4a4048")]
for k in range(3):
    p = polar(k * 120 + 90, .56)
    tube(s.solid, p, polar(k * 120 + 90, .22, .74), .045, .04, RUST[0], n=6)
    disc(s.solid, 0, .09, .075, .06, RUST[2], n=7, at=(p.x, p.z))
ring(s.solid, .3, .42, .035, .05, RUST[1], n=12)
disc(s.solid, .5, .16, .34, .2, RUST[1], n=12, bevel=.02)
disc(s.solid, .69, .34, .4, .16, RUST[0], n=12, bevel=.02)
ring(s.solid, .86, .385, .07, .07, BRASS, n=14)
for a in (0, 180):
    p = polar(a, .42, .84)
    tube(s.solid, p, polar(a, .6, .92), .035, .035, RUST[2], n=6)
    tube(s.solid, polar(a, .6, .9), polar(a, .56, 1.36), .028, .028, RUST[1], n=6)
tube(s.solid, (-.56, 1.36, 0), (.56, 1.36, 0), .032, .032, RUST[2], n=7)
tube(s.solid, (-.08, 1.36, 0), (.08, 1.36, 0), .05, .05, BRASS, n=8)
for k in range(6):
    p = polar(k * 60 + 15, random.uniform(.2, .44))
    lump(s.solid, (p.x, .05, p.z), random.uniform(.07, .12), lin("3b343d"), n=6)

# ---- The Lost Valley ------------------------------------------------------------------------------------------------
s = Stand("Pear", "LostValley", (.32, 1.08, 0), .6)
stone(s.solid, (0, .14, 0), (.95, .28, .7), tint=PALE[1], moss=.4)
stone(s.solid, (-.05, .33, 0), (.7, .14, .52), yaw=6, tint=PALE[2], moss=.15)
branch = [V((-.42, .2, .16)), V((-.5, .75, .2)), V((-.36, 1.28, .16)), V((-.02, 1.62, .06)), V((.32, 1.66, 0))]
for k in range(4):
    tube(s.solid, branch[k], branch[k + 1], .075 - k * .013, .062 - k * .013, BARK[2], n=7, bevel=.008)
tube(s.solid, (-.36, 1.28, .16), (-.66, 1.56, .22), .035, .016, BARK[2], n=6)
tube(s.solid, (.32, 1.66, 0), (.32, 1.42, 0), .009, .009, ROPE, n=4, bevel=0)
disc(s.solid, 1.36, .15, .05, .06, BRASS, n=10, at=(.32, 0))
disc(s.solid, .98, .1, .13, .05, BRASS, n=10, at=(.32, 0))
for k in range(8):
    p = polar(k * 45, .15)
    tube(s.solid, (.32 + p.x * .8, 1.02, p.z * .8), (.32 + p.x * 1.12, 1.2, p.z * 1.12), .009, .009, TIMBER[2], n=4, bevel=0)
    tube(s.solid, (.32 + p.x * 1.12, 1.2, p.z * 1.12), (.32 + p.x * .8, 1.37, p.z * .8), .009, .009, TIMBER[2], n=4, bevel=0)
for p in (branch[2], branch[3], V((-.62, 1.52, .2)), V((.14, 1.7, .02)), V((-.2, 1.5, .1))):
    for _ in range(5):
        flower(s.soft, p + V([random.uniform(-.13, .13) for _ in range(3)]), .085, up=(random.uniform(-.6, .6), .8, -.7), both=True)
cloth(s.soft, (-.3, .41, -.27), (.12, .41, -.29), .22, lin("e8d9c8"), waves=4, sway=.02)

# ---- The Old Capital ------------------------------------------------------------------------------------------------
s = Stand("Crown", "OldCapital", (0, .98, 0), .85)
stone(s.solid, (0, .1, 0), (.92, .2, .92), tint=PALE[0], chips=3)
disc(s.solid, .2, .34, .3, .1, PALE[2], n=14, bevel=.02)
for k in range(10):
    p = polar(k * 36, .225)
    tube(s.solid, (p.x, .28, p.z), (p.x * .94, .84 + (.05 if k % 3 else -.09), p.z * .94), .088, .082, PALE[k % 3], n=6, bevel=.014)
disc(s.solid, .28, .2, .19, .6, PALE[1], n=10)
ring(s.solid, .95, .37, .05, .11, BRASS, n=11, start=-62, end=236, tilt=.07)
for k in range(5):
    a = -40 + k * 62
    p = polar(a, .37)
    y = .95 + p.x * .07
    tube(s.solid, (p.x, y, p.z), (p.x * 1.12, y + .25, p.z * 1.12), .05, .008, BRASS_LIT, n=4, bevel=.005)
for a, r in ((255, .62), (285, .55), (30, .66)):
    p = polar(a, r)
    stone(s.solid, (p.x, .1, p.z), (.24, .18, .2), yaw=a, tint=random.choice(PALE))
box(s.solid, (.12, .06, -.62), (.3, .06, .1), yaw=24, tint=BRASS)
tuft(s.soft, (-.5, 0, -.36), .24, 7)

# ---- The flame --------------------------------------------------------------------------------------------------------
def flame():
    """One licking tongue with two small ones: white below, so that the colour it is given burns out of it."""
    m = Module("CM_Flame", fire)
    def tongue(at, tall, wide, bend):
        rows, n = [(0, .5), (.12, .92), (.3, 1), (.5, .74), (.7, .42), (.88, .15)], 9
        points = [V(at)]
        for y, r in rows:
            off = V((sin(y * 3.2) * bend, y * tall, 0))
            points += [V(at) + off + V((cos(2 * pi * k / n + y * 1.4) * wide * r, 0, sin(2 * pi * k / n + y * 1.4) * wide * r)) for k in range(n)]
        points.append(V(at) + V((sin(3.2) * bend + bend * .4, tall, 0)))
        shade = lambda i: V((1, 1, 1)) * (1.0 - .42 * (0 if i == 0 else 1 if i == len(points) - 1 else rows[(i - 1) // n][0]))
        faces = [[0, 1 + k, 1 + (k + 1) % n] for k in range(n)]
        for j in range(len(rows) - 1):
            faces += [[1 + j * n + k, 1 + (j + 1) * n + k, 1 + (j + 1) * n + (k + 1) % n, 1 + j * n + (k + 1) % n] for k in range(n)]
        top = 1 + (len(rows) - 1) * n
        faces += [[top + k, len(points) - 1, top + (k + 1) % n] for k in range(n)]
        m.add(points, faces, [[shade(i) for i in f] for f in faces])
    tongue((0, 0, 0), .78, .17, .07)
    tongue((.11, .02, -.03), .44, .1, -.05)
    tongue((-.1, .02, .04), .36, .09, .04)
    return m

modules = [m for mark in marks for m in (mark.solid, mark.soft) if m.faces] + [flame()]
for m in modules:
    print(m.name, m.tris(), "triangles")
objects = export(ROOT / "FBX", modules)
(ROOT / "marks.json").write_text(json.dumps({"marks": [mark.entry for mark in marks]}, indent=1) + "\n")

for i, mark in enumerate(marks):
    for name in (mark.solid.name, mark.soft.name):
        if name in objects:
            objects[name].location = V((-(i - 4) * 2.1, 0, 0))
    e, glow = mark.entry, objects["CM_Flame"] if i == 0 else objects["CM_Flame"].copy()
    if i:
        bpy.context.scene.collection.objects.link(glow)
    glow.location = V((-(i - 4) * 2.1 - e["x"], -e["z"], e["y"]))
    glow.scale = (e["size"],) * 3
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "Checkpoints.blend"), compress=True)

if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    preview(out, [paint, leafy, fire], material("none", "4a9aa4"), [])
    fire.use_nodes = True
    nt = fire.node_tree
    emit = nt.nodes.new("ShaderNodeEmission")
    emit.inputs[0].default_value = (1, .55, .16, 1)
    emit.inputs[1].default_value = 1.6
    nt.links.new(emit.outputs[0], next(k for k in nt.nodes if k.type == "OUTPUT_MATERIAL").inputs[0])
    bpy.ops.mesh.primitive_plane_add(size=60)
    floor_ = bpy.context.object
    floor_.data.materials.append(material("floor", "8f8894"))
    scene, cam = bpy.context.scene, bpy.context.scene.camera
    scene.render.resolution_x, scene.render.resolution_y = 1500, 620
    for name, x, back in (("1", -6.3, 8.4), ("2", 0, 8.4), ("3", 6.3, 8.4)):
        a = radians(24)
        cam.location = V((-x, 0, .8)) + V((0, cos(a), sin(a))) * back
        cam.rotation_euler = (radians(90) - a, 0, pi)
        scene.render.filepath = str(out / f"marks-{name}.png")
        bpy.ops.render.render(write_still=True)
