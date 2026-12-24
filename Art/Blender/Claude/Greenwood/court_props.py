"""What comes down on the Root Hall's court, and up through it, while the Belfry Stag fights there.

Blender 4.2, background:  blender -b --factory-startup --python-exit-code 1 -P court_props.py [-- preview FOLDER]
Pieces with an origin of their own, y up like the rest of this folder:
  GU_Bough       a cedar bough torn off with a lantern still in it, 3 m across, lying on the ground at 0
  GU_BoughLight  what burns in that lantern
  GU_Root        a claw of roots, 2.4 m high, that has broken through the floor at 0
"""
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parent))
from scenekit import *

random.seed(7)
bpy.ops.wm.read_factory_settings(use_empty=True)
painted, light = material("GD_painted", "ffffff"), material("GD_light", "ffd785")
bough, glow, root = Module("GU_Bough", painted), Module("GU_BoughLight", light), Module("GU_Root", painted)
BARK = [lin(h) for h in ("6b3f34", "7b4a3a", "5a3530")]
HEART = [lin(h) for h in ("e0b27a", "cf9c63", "efc992")]
LEAF = [lin(h) for h in ("5f7d33", "7c9a3c", "9bb54b", "48652c")]
SLATE, EARTH = [lin(h) for h in ("8d86a0", "7f7893", "746e88")], lin("54392f")
GLASS, BRASS_, GOLD_ = lin("ffd785"), lin("b98a3c"), lin("f0cd78")

def limb(module, path, r0, r1, tints, n=8):
    """A crooked limb: one short trunk after the other."""
    m = len(path) - 1
    for k in range(m):
        a, b = V(path[k]), V(path[k + 1])
        d = (b - a).normalized()
        tube(module, a - d * .03, b + d * .03, r0 + (r1 - r0) * k / m, r0 + (r1 - r0) * (k + 1) / m, tints[k % len(tints)] * random.uniform(.92, 1.08), n=n, bevel=.012, ao=.1)
def splinters(module, at, way, r):
    """Where it broke."""
    at, way = V(at), V(way).normalized()
    u = way.cross(V((0, 1, 0)) if abs(way.y) < .9 else V((1, 0, 0))).normalized()
    w = way.cross(u)
    for k in range(8):
        a = 2 * pi * k / 8
        c = at + (u * cos(a) + w * sin(a)) * r * .62
        hull(module, [c + (u * cos(b) + w * sin(b)) * r * .34 for b in (0, 2.1, 4.2)] + [c + way * r * random.uniform(.7, 2.1)], HEART[k % 3], bevel=0, ao=0)

# ---- the bough ----------------------------------------------------------------------------------------------------------------
line = [(-1.25, .34, -.18), (-.6, .42, -.02), (.1, .36, .1), (.75, .30, .02), (1.35, .24, -.2)]
limb(bough, line, .20, .09, BARK)
splinters(bough, line[0], (-1, .12, -.2), .20)
for a, b, c in (((-.5, .42, -.02), (-.3, .62, .62), (-.05, .5, 1.12)), ((.05, .37, .1), (.35, .66, -.5), (.5, .48, -1.05)), ((.7, .3, .02), (1.0, .5, .5), (1.05, .34, .95)), ((-.2, .4, .05), (-.55, .8, -.45), (-.75, .7, -.9))):
    limb(bough, (a, b, c), .085, .04, BARK, n=6)
for x, y, z, wide in ((-.05, .62, 1.08, .52), (.5, .60, -1.0, .54), (1.1, .46, .85, .48), (-.8, .84, -.85, .46), (1.35, .40, -.3, .50), (.3, .82, .25, .56), (-.35, .72, .55, .40), (.85, .66, -.45, .42), (.2, .98, -.25, .36)):
    # Cedar leaves in flat layers.
    for k in range(3):
        c = V((x + random.uniform(-.12, .12), y + .13 * k - .10, z + random.uniform(-.12, .12)))
        r = wide * (1 - .22 * k)
        hull(bough, [c + V((cos(a) * r * random.uniform(.82, 1.1), random.uniform(-.05, .0), sin(a) * r * random.uniform(.82, 1.1))) for a in [2 * pi * j / 9 for j in range(9)]] + [c + V((cos(a) * r * .5, .12, sin(a) * r * .5)) for a in [2 * pi * j / 5 for j in range(5)]], LEAF[(k + int(x * 7)) % 3] * random.uniform(.9, 1.1), bevel=.02, ao=.25)
    for k in range(7):
        a = 2 * pi * k / 7 + x
        c = V((x + cos(a) * wide * .8, y - .06, z + sin(a) * wide * .8))
        hull(bough, [c, c + V((-sin(a) * .07, .02, cos(a) * .07)), c + V((sin(a) * .07, .02, -cos(a) * .07)), c + V((cos(a) * .26, -.16, sin(a) * .26))], LEAF[k % 4], bevel=0, ao=0)
# The lantern it tore down with it.
c = V((-.62, .30, .42))
tube(bough, c + V((0, -.30, 0)), c + V((0, -.22, 0)), .20, .20, BRASS_, n=8, bevel=.012, ao=0)
tube(glow, c + V((0, -.22, 0)), c + V((0, .14, 0)), .155, .17, GLASS, n=8, bevel=0, ao=0, jitter=0)
tube(bough, c + V((0, .14, 0)), c + V((0, .30, 0)), .22, .07, BRASS_, n=8, bevel=.012, ao=0)
for k in range(8):
    o = V((cos(k * pi / 4), 0, sin(k * pi / 4))) * .175
    tube(bough, c + o + V((0, -.22, 0)), c + o + V((0, .16, 0)), .018, .018, GOLD_, n=4, bevel=0, ao=0)

# ---- the roots ------------------------------------------------------------------------------------------------------------------
for k in range(9):
    a, first = 2 * pi * k / 8, k == 8
    d = V((cos(a), 0, sin(a)))
    tall, lean = (2.4, .10) if first else (random.uniform(1.0, 1.7), random.uniform(.25, .5))
    foot = d * (0 if first else random.uniform(.30, .46))
    path = [foot - V((0, .7, 0)), foot + V((0, tall * .12, 0)), foot + d * lean * .55 + V((0, tall * .42, 0)), foot + d * lean * .9 + V((0, tall * .72, 0)), foot + d * lean * (.35 if k % 2 else .7) + V((0, tall, 0))]
    limb(root, path[:-1], .21 if first else .14, .09 if first else .055, BARK)
    p, q = path[-2], path[-1]
    tube(root, p, q, .09 if first else .055, .008, HEART[k % 3] * .8, n=6, bevel=0, ao=0)
    for j in range(2, 4):
        # Thorns.
        at, out = V(path[j]), V((cos(a + j * 2.2), .5, sin(a + j * 2.2)))
        hull(root, [at + V((.05, -.05, 0)), at + V((-.05, -.05, .03)), at + V((0, .06, -.03)), at + out * .26], HEART[2], bevel=0, ao=0)
for k in range(13):
    # The floor it came through.
    a, r = 2 * pi * k / 13 + random.uniform(-.1, .1), random.uniform(.55, .85)
    stone(root, (cos(a) * r, random.uniform(.02, .12), sin(a) * r), (random.uniform(.3, .5), .16, random.uniform(.24, .4)), yaw=-degrees(a), pitch=random.uniform(-30, 30), roll=random.uniform(14, 40), tint=SLATE[k % 3])
for k in range(7):
    a = 2 * pi * k / 7
    lump(root, (cos(a) * .36, .04, sin(a) * .36), random.uniform(.2, .3), EARTH, squash=.6, n=7, bevel=.02)

objects = export(ROOT / "FBX", [bough, glow, root])
print("PROPS", {m.name: m.tris() for m in (bough, glow, root)})
if "preview" in sys.argv:
    folder = sys.argv[sys.argv.index("preview") + 1]
    objects["GU_Root"].location.x += 4
    scene = bpy.context.scene
    camera = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    scene.collection.objects.link(camera)
    camera.location = V((2, -9, 5.4))
    camera.rotation_euler = (V((2, 0, .9)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy, sun.rotation_euler = 3, (.7, .3, .4)
    scene.collection.objects.link(sun)
    scene.camera = camera
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.color_type = "VERTEX"
    scene.render.resolution_x, scene.render.resolution_y = 1200, 700
    scene.render.filepath = folder + "/props.png"
    bpy.ops.render.render(write_still=True)
