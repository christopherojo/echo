"""Highmarch's doors and its frozen winch, each piece with its own origin, apart from the land so that build.py need not run again.
Blender 4.2, background:  blender -b --python-exit-code 1 -P parts.py [-- preview <folder>]

  HM_IceLever  the ice round one winch lever, standing on the lever's plinth (origin: the lever's axle)
  HM_IceWheel  the ice that holds the winch's wheel (origin: the wheel's axle)
  HM_Puddle    what is left of either: a flat pool, 2 m wide
  HM_Chain     5 m of gate chain, hanging down from its origin
  HM_YardLeaf  a low heavy leaf of the yard's door, 2.6 m wide and 2.5 m high, from its hinge at the origin toward +x
  HM_YardPost  the stone post it hangs on
  HM_KeepLeaf  a leaf of the keep's door, 1.9 m wide and 4.4 m high, from its hinge at the origin toward +x
  HM_KeepBar   the beam that bars both, 4 m long, its middle at the origin
Leaves are seen from the south (-z): that side has the metal.
"""
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
from highland import *

random.seed(96)
mats = {n: material("HM_" + n, "ffffff") for n in ("painted",)}
names = ("HM_IceLever", "HM_IceWheel", "HM_Puddle", "HM_Chain", "HM_YardLeaf", "HM_YardPost", "HM_KeepLeaf", "HM_KeepBar")
lever, wheel, puddle, chain, yard, post, keep, bar = (Module(n, mats["painted"]) for n in names)
PALE_ICE, DEEP_ICE, RED = lin("d8f1fb"), lin("5fa6d2"), [lin(h) for h in ("7c2b36", "6b2430", "87323c")]

def ice(module, at, size, yaw=0., pitch=0., roll=0., n=16):
    """A clear-cut lump: bright on its edges, deep blue in its foot."""
    put, points = frame(at, yaw, pitch, roll), []
    for _ in range(n):
        d = V([random.gauss(0, 1) for _ in range(3)]).normalized()
        p = V([math.copysign(abs(c) ** .6, c) for c in d]) * random.uniform(.86, 1.04)
        points.append(put(V((p.x * size[0] / 2, p.y * size[1] / 2, p.z * size[2] / 2))))
    hull(module, points, random.choice(ICE).lerp(PALE_ICE, random.uniform(0, .5)), bevel=.05, ao=.34, jitter=.09, edge=.22)

def spike(module, foot, tip, r):
    tube(module, foot, tip, r, .015, random.choice(ICE).lerp(PALE_ICE, random.uniform(.1, .6)), n=6, bevel=.015, ao=.2, edge=.2)

# The lever leans toward whoever strikes it (-z); its red head and a hand's width of iron look out of the ice.
ice(lever, (0, -.1, -.05), (1.35, 1.35, 1.2), 10, n=22)
ice(lever, (.05, .42, -.5), (.95, .95, 1.0), -14, -38, n=20)
ice(lever, (-.42, .1, -.45), (.7, .9, .7), 30, -12, 12, n=14)
ice(lever, (.45, .0, -.4), (.7, .8, .75), -20, -10, -14, n=14)
for k in range(11):
    a = 2 * pi * k / 11 + random.uniform(-.2, .2)
    foot = V((cos(a) * .55, -.62, sin(a) * .5 - .15))
    spike(lever, foot, foot + V((cos(a) * random.uniform(.18, .45), random.uniform(.45, 1.), sin(a) * random.uniform(.18, .45))), random.uniform(.1, .17))
for k in range(6):
    x = -.4 + k * .16
    spike(lever, (x, .35, -.85 + .1 * sin(k * 2)), (x, .35 - random.uniform(.3, .65), -.88), .05)

# The wheel stands in a frozen fall: a great clump grips its foot, others its sides, and icicles hang from its rim.
ice(wheel, (0, -1.75, -.1), (2.9, 1.9, 1.5), 5, n=30)
ice(wheel, (-1.35, -1.0, -.12), (1.5, 1.9, 1.2), -10, 0, 16, n=20)
ice(wheel, (1.4, -.85, -.12), (1.4, 2.2, 1.2), 14, 0, -14, n=20)
ice(wheel, (.2, -.75, -.3), (1.3, 1.1, .8), 0, 0, 22, n=16)
ice(wheel, (-1.05, 1.05, -.1), (1., .8, .8), 0, 0, 40, n=14)
ice(wheel, (1.25, 1.0, -.05), (.7, .6, .7), 0, 0, -30, n=12)
for k in range(13):
    a = pi * (.12 + .76 * k / 12)
    x, y = cos(a) * 1.6, sin(a) * 1.6
    spike(wheel, (x, y, -.12), (x, y - random.uniform(.35, .95), -.14), random.uniform(.06, .11))
for k in range(9):
    x = -1.7 + k * .42
    spike(wheel, (x, -2.6, -.55), (x + random.uniform(-.2, .2), -2.6 + random.uniform(.5, 1.1), -.95), random.uniform(.12, .2))

rows = [[(cos(a) * s * (1 + .16 * sin(3 * a + 1) + .08 * sin(5 * a)), .02 if s > .9 else .035, sin(a) * s * .8 * (1 + .12 * cos(2 * a))) for a in np.linspace(0, 2 * pi, 28)] for s in (1, .86, .5, .01)]
sheet(puddle, rows, lambda p: lin("6fb2d8").lerp(lin("bfe6f6"), clamp(1.3 - math.hypot(p.x, p.z) * 1.1 + .3 * sin(p.x * 5))), lambda c: V((0, 1, 0)))

STEEL = [lin("6a6672"), lin("7a7684"), lin("5a5662")]
for k in range(12):
    # Link by link, each a flat ring turned against the last.
    y, side = -.2 - k * .41, k % 2
    corners = [(-.13, .22), (.13, .22), (.13, -.22), (-.13, -.22)]
    for (a, b), (c, d) in zip(corners, corners[1:] + corners[:1]):
        p, q = V((a, y + b, 0)), V((c, y + d, 0))
        if side:
            p, q = V((0, p.y, a)), V((0, q.y, c))
        tube(chain, p, q, .062, .062, STEEL[k % 3], n=6, bevel=0, ao=0, edge=.2)

def leaf(module, wide, tall, thick, tints, bands, boards):
    for k in range(boards):
        x = (k + .5) * wide / boards
        box(module, (x, tall / 2 + .04 * (k % 2), 0), (wide / boards * .97, tall - .04 * (k % 2), thick), tint=tints[k % len(tints)], bevel=.03)
    for y in bands:
        box(module, (wide / 2 + .02, y, -thick / 2 - .05), (wide - .06, .2, .12), tint=GOLD, bevel=.03)
        for k in range(boards):
            box(module, ((k + .5) * wide / boards, y, -thick / 2 - .12), (.15, .15, .1), 0, GOLD_LIT, bevel=.03)
        box(module, (wide / 2, y, thick / 2 + .05), (wide - .06, .18, .1), tint=lin("4c4652"), bevel=.03)

leaf(yard, 2.6, 2.4, .3, RED, (.55, 1.75), 5)
box(yard, (1.3, 2.52, 0), (2.62, .2, .42), tint=TIMBER[1], bevel=.04)
box(yard, (1.3, 2.66, 0), (2.6, .1, .44), tint=SNOW, bevel=.04)
tube(yard, (2.18, 1.15, -.24), (2.18, 1.15, -.14), .24, .24, GOLD_LIT, n=12, bevel=.03)
for k in range(4):
    stone(post, (0, .35 + k * .68, 0), (.86 - .03 * k, .68, .86 - .03 * k), random.uniform(-3, 3), rough=.035, chips=2, tint=random.choice(MASON), bevel=.05)
stone(post, (0, 2.86, 0), (1.05, .26, 1.05), 2, rough=.03, chips=1, tint=MASON[2], bevel=.05)
stone(post, (0, 3.04, 0), (1.0, .16, 1.0), 2, rough=.04, chips=1, tint=SNOW, bevel=.05, ao=.1)

leaf(keep, 1.9, 4.4, .26, [lin("8a2c3a"), lin("772433"), lin("96343f")], (.85, 2.2, 3.55), 4)
for k in range(9):
    # Half a sun on each leaf: shut, the two halves meet.
    a = pi / 2 + pi * k / 8
    c = V((1.88, 2.86, -.2))
    tube(keep, c + V((cos(a) * .34, sin(a) * .34, 0)), c + V((cos(a) * .62, sin(a) * .62, 0)), .05, .012, GOLD_LIT, n=5, bevel=0, ao=0)
half = [V((1.88 + cos(a) * .28, 2.86 + sin(a) * .28, z)) for a in np.linspace(pi / 2, 3 * pi / 2, 9) for z in (-.24, -.14)]
hull(keep, half, GOLD_LIT, bevel=.02, ao=0)
tube(keep, (1.6, 1.5, -.3), (1.6, 1.5, -.16), .19, .19, GOLD_LIT, n=12, bevel=.03)

box(bar, (0, 0, 0), (4.0, .34, .26), tint=TIMBER[0], bevel=.04)
for x in (-1.7, -.75, .75, 1.7):
    box(bar, (x, 0, 0), (.2, .42, .34), tint=STEEL[1], bevel=.03)
    box(bar, (x, 0, -.19), (.12, .12, .08), tint=GOLD_LIT, bevel=.02)

modules = [lever, wheel, puddle, chain, yard, post, keep, bar]
print("[parts]", {m.name: m.tris() for m in modules})
objects = export(ROOT / "FBX", modules)
if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    def stand(name, x, y, z, yaw=0.):
        objects[name].location, objects[name].rotation_euler = (-x, -z, y), (0, 0, -radians(yaw))
    # The real wheel and lever, to see how they look out of the ice.
    for name, x, y, z, pitch in (("HM_Wheel", 0, 2.7, 0, 0), ("HM_Lever", -4.6, .95, -2.4, -48)):
        bpy.ops.import_scene.fbx(filepath=str(ROOT / "FBX" / f"{name}.fbx"))
        o = bpy.context.selected_objects[0]
        o.data.materials.clear(); o.data.materials.append(mats["painted"])
        o.matrix_world = Matrix.Translation((-x, -z, y)) @ Matrix.Rotation(radians(pitch), 4, "X") @ o.matrix_world
    stand("HM_IceLever", -4.6, .95, -2.4); stand("HM_IceWheel", 0, 2.7, 0); stand("HM_Puddle", -4.6, 0, -4.6); stand("HM_Chain", 3.4, 5.2, 0)
    stand("HM_YardLeaf", 5.4, 0, 0); stand("HM_YardPost", 5., 0, 0); stand("HM_KeepLeaf", 9.2, 0, 0); stand("HM_KeepBar", 10.4, 1.95, -.4)
    preview(out, list(mats.values()), material("none", "4a9aa4"), [("parts", 2.6, 1, 22, 21), ("parts-ice", -2.4, -1, 30, 12)])
