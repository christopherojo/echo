"""The things to find: one small keepsake for every stage, and the star for those who found them all (docs/design/things-to-find.md).

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Coordinates are Unity's own (x east, y up, z north, metres). Each piece has its origin in its middle, since it hovers and turns:
  TF_Whirligig (Awakening), TF_Boat (the coast), TF_Float (Salt Pans), TF_Owl (Greenwood), TF_Parcel (Highmarch),
  TF_Bell (Buried Pass), TF_Salamander (Ashforge), TF_Jar (Fenlight), TF_Kite (Lost Valley), TF_Knight (Old Capital), TF_Pulley (Last Span),
  TF_Star
The box some of them lie in is TF_Box, standing on its foot.
"""
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
from scenekit import *

random.seed(12)
bpy.ops.wm.read_factory_settings(use_empty=True)
painted = material("TF_painted", "ffffff")
modules = []
def new(name):
    modules.append(Module(name, painted))
    return modules[-1]
RED, CREAMY, TEAL, GOLD, DARK, NAVY = lin("c8453f"), lin("f1e2c4"), lin("3f9f9a"), lin("e9b553"), lin("453a4c"), lin("3b4f8a")

def round_(m, stations, tint, n=12, at=(0, 0, 0), **kw):
    """A turned body: (height, radius[, tint]) from the foot up."""
    kw = dict(dict(bevel=0, ao=.12, jitter=.02), **kw)
    at = V(at)
    for a, b in zip(stations, stations[1:]):
        tube(m, at + V((0, a[0], 0)), at + V((0, b[0], 0)), max(a[1], .004), max(b[1], .004), b[2] if len(b) > 2 else tint, n=n, **kw)

def slab(m, outline, thick, tint, put=lambda p: V(p), **kw):
    """A flat piece cut from a board; the outline (x, y) may bend inward, so it goes in convex parts."""
    hull(m, [put((x, y, z)) for x, y in outline for z in (-thick / 2, thick / 2)], tint, **kw)

# ---- the village: a whirligig on a stick ----------------------------------------------------------------------------------------------
m = new("TF_Whirligig")
tube(m, (0, -.46, .06), (0, .14, .05), .024, .02, WOOD[2], n=7, bevel=0)
for k in range(4):
    a = k * pi / 2 + .3
    u, w = V((cos(a), sin(a), 0)), V((-sin(a), cos(a), 0))
    c = V((0, .15, 0))
    tint = RED if k % 2 else CREAMY
    hull(m, [c + u * .03 + V((0, 0, -.015)), c + u * .34 + V((0, 0, -.01)), c + u * .30 + w * .17 + V((0, 0, -.015)), c + u * .12 + w * .16 + V((0, 0, -.09)), c + u * .06 + w * .03 + V((0, 0, -.05))], tint, bevel=.006, ao=.05)
    hull(m, [c + u * .12 + w * .16 + V((0, 0, -.092)), c + u * .30 + w * .17 + V((0, 0, -.018)), c + V((0, 0, -.10)), c + u * .05 + V((0, 0, -.10))], tint * .78, bevel=.004, ao=0)
tube(m, (0, .15, -.13), (0, .15, .06), .045, .045, GOLD, n=9, bevel=.01)
for s in (-1, 1):
    hull(m, [(0, -.12, .05), (s * .16, -.04, .05), (s * .2, -.12, .05), (s * .06, -.2, .05), (0, -.12, .07)], IVY[1], bevel=0)

# ---- the coast: a toy boat ------------------------------------------------------------------------------------------------------------
m = new("TF_Boat")
for y0, y1, w0, w1, l0, l1, tint in ((-.28, -.16, .07, .15, .26, .36, lin("2f6f95")), (-.16, -.07, .15, .18, .36, .42, CREAMY)):
    hull(m, [(x, y, z) for y, w, l in ((y0, w0, l0), (y1, w1, l1)) for x, z in ((0, l), (w, l * .35), (w, -l * .7), (-w, -l * .7), (-w, l * .35))], tint, bevel=.012)
hull(m, [(x, y, z) for y in (-.075, -.055) for x, z in ((0, .36), (.13, .13), (.13, -.25), (-.13, -.25), (-.13, .13))], WOOD[2], bevel=0)
tube(m, (0, -.1, .04), (0, .46, .02), .02, .014, WOOD[0], n=7, bevel=0)
hull(m, [(0, .42, .0), (0, -.02, .0), (.09, .0, -.4), (.12, .1, -.2), (.06, .24, -.16)], RED, bevel=.004, ao=.06)
hull(m, [(0, .38, .06), (0, .0, .06), (-.12, .1, .14), (-.05, .01, .4)], CREAMY, bevel=.004, ao=.06)
hull(m, [(0, .47, .02), (0, .41, .02), (.01, .43, -.12)], GOLD, bevel=0)

# ---- the salt pans: a glass float in its net --------------------------------------------------------------------------------------------
m = new("TF_Float")
round_(m, [(-.33 * cos(t), .33 * sin(t)) for t in [k * pi / 9 for k in range(10)]], lin("4fb8b0"), n=16, ao=.16)
for k in range(3):
    a = k * pi / 3
    ring = [V((cos(t) * cos(a) * .35, sin(t) * .35, cos(t) * sin(a) * .35)) for t in [2 * pi * i / 16 for i in range(17)]]
    for p, q in zip(ring, ring[1:]):
        tube(m, p, q, .024, .024, ROPE, n=4, bevel=0, ao=0)
lump(m, (0, .36, 0), .08, ROPE, n=7, bevel=0, ao=0)

# ---- Greenwood: a little owl cut from cedar ------------------------------------------------------------------------------------------------
m = new("TF_Owl")
CEDAR, PALE = lin("a5663f"), lin("dcae74")
round_(m, [(-.34, .17), (-.24, .23), (-.02, .25), (.12, .2), (.2, .21), (.32, .17), (.37, .08)], CEDAR, n=9, bevel=.012, ao=.3, jitter=.05)
for s in (-1, 1):
    hull(m, [(s * .05, .30, -.08), (s * .19, .28, -.03), (s * .17, .47, -.02), (s * .12, .30, .06)], CEDAR, bevel=.01)
    tube(m, (s * .09, .22, -.17), (s * .09, .22, -.225), .09, .08, PALE, n=9, bevel=.008, ao=0)
    tube(m, (s * .09, .22, -.225), (s * .09, .22, -.24), .036, .03, DARK, n=8, bevel=0, ao=0, jitter=0)
    hull(m, [(s * .23, .1, -.08), (s * .27, -.05, .0), (s * .2, -.3, .04), (s * .2, -.05, .14), (s * .18, .1, .08), (s * .28, -.1, -.04)], CEDAR * .72, bevel=.012)
    hull(m, [(s * .05, -.34, -.12), (s * .13, -.34, -.12), (s * .13, -.38, -.24), (s * .04, -.38, -.24), (s * .09, -.28, -.14)], GOLD * .9, bevel=.006)
hull(m, [(-.035, .2, -.2), (.035, .2, -.2), (0, .11, -.27), (0, .1, -.19)], GOLD, bevel=.004, ao=0)
for row in range(3):
    for k in range(3 - row % 2):
        x = (k - (2 - row % 2) / 2) * .11
        hull(m, [(x - .045, .02 - row * .1, -.225 + abs(x) * .25), (x + .045, .02 - row * .1, -.225 + abs(x) * .25), (x, -.06 - row * .1, -.255 + abs(x) * .25), (x, .0 - row * .1, -.19)], PALE, bevel=0, ao=0)

# ---- Highmarch: a parcel the carriers lost -------------------------------------------------------------------------------------------------
m = new("TF_Parcel")
CRIMSON = lin("a8283c")
box(m, (0, 0, 0), (.62, .4, .48), tint=lin("c9a77a"), bevel=.03)
box(m, (0, 0, 0), (.12, .43, .51), tint=CRIMSON, bevel=.01)
box(m, (0, 0, 0), (.65, .43, .11), tint=CRIMSON, bevel=.01)
tube(m, (0, .2, 0), (0, .25, 0), .11, .11, GOLD, n=10, bevel=.01)
for e in (-1, 1):
    tube(m, (0, .23, 0), (e * .2, .36, .05), .05, .02, CRIMSON, n=6, bevel=0)

# ---- the Buried Pass: a bell of the flock that never came through -----------------------------------------------------------------------------
m = new("TF_Bell")
round_(m, [(-.25, .27, BRASS_LIT), (-.2, .25), (-.06, .19), (.08, .165), (.16, .12), (.2, .05)], BRASS, n=14, ao=.2)
round_(m, [(-.13, .222), (-.09, .208, BRASS_LIT)], BRASS_LIT, n=14)
tube(m, (0, -.36, 0), (0, -.24, 0), .055, .03, IRON, n=8, bevel=.01)
box(m, (0, .24, 0), (.44, .1, .05), tint=lin("a03a34"), bevel=.015)
for s in (-1, 1):
    box(m, (s * .22, .33, 0), (.09, .24, .05), tint=lin("a03a34"), roll=s * 14, bevel=.012)
    tube(m, (s * .2, .24, -.035), (s * .2, .24, .035), .03, .03, GOLD, n=8, bevel=0)
hull(m, [(-.2, .24, .03), (-.12, .1, .12), (-.2, .0, .13), (-.24, .16, .06)], CREAMY, bevel=.02)

# ---- Ashforge: a salamander of bronze ----------------------------------------------------------------------------------------------------------
m = new("TF_Salamander")
BRONZE, EMBER = lin("b06a34"), lin("ff8a35")
spine = [(-.02 + .15 * sin(t * 2 * pi * .95 + .6), -.12 + .10 * max(0, t - .72) * 3, .42 - .9 * t) for t in [k / 13 for k in range(14)]]
wide = [.012, .022, .035, .05, .066, .088, .105, .108, .1, .085, .076, .1, .1, .05]
spine = spine[::-1]
wide = wide[::-1]
for i in range(13):
    tube(m, spine[i], spine[i + 1], wide[i], wide[i + 1], BRONZE, n=8, bevel=0, ao=.15, jitter=.03)
    if 1 < i < 12:
        p = V(spine[i])
        hull(m, [p + V((-.02, wide[i] * .85, .03)), p + V((.02, wide[i] * .85, .03)), p + V((0, wide[i] * .85 + .055, -.01)), p + V((0, wide[i] * .8, -.05))], EMBER, bevel=0, ao=0, jitter=0)
for i, s in ((4, -1), (4, 1), (7, -1), (7, 1)):
    p = V(spine[i])
    knee, foot = p + V((s * .19, .04, .03 if i == 4 else -.02)), p + V((s * .23, -.1, -.06 if i == 4 else .05))
    tube(m, p, knee, .045, .035, BRONZE, n=6, bevel=0)
    tube(m, knee, foot, .035, .028, BRONZE, n=6, bevel=0)
    for d in (-1, 0, 1):
        tube(m, foot, foot + V((d * .045 + s * .02, -.01, -.07)), .018, .01, BRONZE * 1.2, n=5, bevel=0, ao=0)
head = V(spine[1])
for s in (-1, 1):
    lump(m, head + V((s * .07, .07, 0)), .034, EMBER, squash=1, n=9, bevel=0, ao=0, jitter=0)

# ---- Fenlight: fireflies in a jar ----------------------------------------------------------------------------------------------------------------
m = new("TF_Jar")
round_(m, [(-.32, .19), (-.28, .22)], lin("88b7a0"), n=12)
round_(m, [(-.28, .22), (-.05, .235, lin("d9f08a")), (.1, .22, lin("bfe89a")), (.18, .15, lin("a9d9a8"))], lin("e9f58e"), n=12, ao=0)
round_(m, [(.18, .165), (.27, .165)], lin("8a5a3c"), n=10, bevel=.012)
round_(m, [(.27, .13), (.31, .06)], lin("a86f48"), n=10)
for k in range(7):
    a = k * 2.4
    lump(m, (cos(a) * .215, -.2 + k * .05, sin(a) * .215), .045, lin("fffbd0"), squash=1, n=7, bevel=0, ao=0, jitter=0)
loop = [V((cos(t) * .2, .22 + sin(t) * .26, 0)) for t in [pi * k / 8 for k in range(9)]]
for p, q in zip(loop, loop[1:]):
    tube(m, p, q, .016, .016, IRON, n=5, bevel=0, ao=0)

# ---- the Lost Valley: a paper kite -----------------------------------------------------------------------------------------------------------------
m = new("TF_Kite")
top, left, right, low, mid = V((0, .46, 0)), V((-.31, .13, .05)), V((.31, .13, .05)), V((0, -.36, 0)), V((0, .13, -.05))
for tri, tint in (((top, left, mid), RED), ((top, mid, right), CREAMY), ((left, low, mid), CREAMY), ((mid, low, right), RED)):
    hull(m, [p + V((0, 0, d)) for p in tri for d in (-.006, .008)], tint, bevel=0, ao=.05)
tube(m, top + V((0, 0, -.02)), low + V((0, 0, -.02)), .014, .014, WOOD[2], n=5, bevel=0)
tube(m, left + V((0, 0, -.03)), mid + V((0, 0, -.01)), .012, .012, WOOD[2], n=5, bevel=0)
tube(m, right + V((0, 0, -.03)), mid + V((0, 0, -.01)), .012, .012, WOOD[2], n=5, bevel=0)
tail = [V((.05 * sin(k * 1.3), -.36 - k * .062, .02 * k * .5)) for k in range(6)]
for i, (p, q) in enumerate(zip(tail, tail[1:])):
    tube(m, p, q, .009, .009, ROPE, n=4, bevel=0, ao=0)
    if i % 2:
        for s in (-1, 1):
            hull(m, [q, q + V((s * .09, .04, 0)), q + V((s * .09, -.04, 0)), q + V((0, 0, .02))], TEAL, bevel=0, ao=0)

# ---- the Old Capital: a knight from the king's board ---------------------------------------------------------------------------------------------------
m = new("TF_Knight")
IVORY = lin("ece0c8")
round_(m, [(-.42, .22), (-.36, .22), (-.33, .17), (-.27, .19, GOLD), (-.23, .13), (-.12, .1)], IVORY, n=14, bevel=.006, ao=.2)
for part in ([(-.09, -.14), (.13, -.14), (.17, .08), (.12, .24), (-.03, .22), (-.03, .04)], [(-.03, .22), (.12, .24), (.05, .36), (-.06, .32)], [(-.02, .12), (-.06, .32), (-.2, .22), (-.27, .1), (-.22, .04), (-.12, .09)]):
    slab(m, part, .15, IVORY, bevel=.02, ao=.12)
hull(m, [(-.03, .33, .03), (.03, .33, .03), (-.01, .45, .05), (0, .33, .07)], IVORY, bevel=.004)
hull(m, [(-.03, .33, -.03), (.03, .33, -.03), (-.01, .45, -.05), (0, .33, -.07)], IVORY, bevel=.004)
for x, y in ((.09, .31), (.145, .2), (.17, .08), (.155, -.05)):
    slab(m, [(x - .03, y + .05), (x + .05, y + .02), (x + .04, y - .07), (x - .03, y - .05)], .06, GOLD, bevel=.008, ao=0)
for s in (-1, 1):
    lump(m, (-.085, .235, s * .076), .022, DARK, squash=1, n=8, bevel=0, ao=0, jitter=0)
    tube(m, (-.235, .115, s * .05), (-.235, .115, s * .078), .014, .012, DARK, n=6, bevel=0, ao=0)

# ---- the star -------------------------------------------------------------------------------------------------------------------------------------------------
m = new("TF_Star")
for k in range(5):
    a = pi / 2 + k * 2 * pi / 5
    tip, l, r = V((cos(a) * .5, sin(a) * .5, 0)), V((cos(a - pi / 5) * .22, sin(a - pi / 5) * .22, 0)), V((cos(a + pi / 5) * .22, sin(a + pi / 5) * .22, 0))
    for side, tint in ((l, lin("ffd873")), (r, lin("e9a83c"))):
        hull(m, [tip, side, V((0, 0, .13)), V((0, 0, -.13))], tint, bevel=0, ao=0, jitter=.02)

# ---- the box something lies in: slats, iron corners, one board loose ------------------------------------------------------------------------------------------
m = new("TF_Box")
hull(m, [(x, y, z) for x in (-.4, .4) for y in (.03, .72) for z in (-.34, .34)], WOOD[1] * .5, bevel=0)
for y in (.13, .36, .59):
    for s in (-1, 1):
        box(m, (0, y, s * .36), (.86, .2, .05), tint=random.choice(WOOD), roll=random.uniform(-1.5, 1.5), bevel=.014)
        box(m, (s * .42, y, 0), (.05, .2, .72), tint=random.choice(WOOD), pitch=random.uniform(-1.5, 1.5), bevel=.014)
for i, x in enumerate((-.3, -.1, .1, .3)):
    box(m, (x, .76 + (.02 if i == 2 else 0), 0), (.185, .05, .8), tint=random.choice(WOOD), yaw=4 if i == 2 else 0, bevel=.014)
for x in (-1, 1):
    for z in (-1, 1):
        box(m, (x * .43, .38, z * .37), (.08, .76, .08), tint=IRON, bevel=.012)
box(m, (0, .37, -.395), (.86, .09, .03), tint=GOLD * .8, roll=38, bevel=.01)

# ---- the Last Span: a rigger's pulley, small enough for a pocket --------------------------------------------------------------------------------
m = new("TF_Pulley")
CHEEK, GREEN, LIT = lin("b5703c"), lin("6fae93"), lin("e8b04c")
for s in (-1, 1):
    hull(m, [(x, y, s * z) for x, y in ((0, .27), (.13, .2), (.2, .02), (.17, -.17), (0, -.3), (-.17, -.17), (-.2, .02), (-.13, .2)) for z in (.095, .145)], CHEEK, bevel=.014)
    tube(m, (0, 0, s * .14), (0, 0, s * .185), .085, .07, LIT, n=10, bevel=.008, ao=0)
round_wheel = [(-.075, .27), (-.045, .27), (-.018, .2), (.018, .2), (.045, .27), (.075, .27)]
for (z0, r0), (z1, r1) in zip(round_wheel, round_wheel[1:]):
    tube(m, (0, 0, z0), (0, 0, z1), r0, r1, GREEN if r0 == r1 == .27 else LIT, n=18, bevel=0, ao=.05)
ring_ = [V((sin(t) * .085, .37 + cos(t) * .085, 0)) for t in [2 * pi * k / 10 for k in range(11)]]
for p, q in zip(ring_, ring_[1:]):
    tube(m, p, q, .03, .03, IRON * 1.4, n=6, bevel=0, ao=0)
rope_ = [V((cos(t) * .215, sin(t) * .215, 0)) for t in [pi * k / 10 for k in range(11)]]
rope_ = [V((.23, -.42, .02))] + rope_ + [V((-.21, -.2, 0)), V((-.26, -.36, -.03))]
for p, q in zip(rope_, rope_[1:]):
    tube(m, p, q, .032, .032, lin("f0dfb4"), n=6, bevel=0, ao=0)
lump(m, (.23, -.43, .02), .055, lin("f0dfb4"), n=7, bevel=0, ao=0)

folder = ROOT / "FBX"
folder.mkdir(exist_ok=True)
objects = export(folder, modules)
for name in objects:
    print(name, sum(len(p.vertices) - 2 for p in objects[name].data.polygons))
for i, name in enumerate(objects):
    objects[name].location = (-(i % 6) * 1.3 + 3.3, 0, 1.6 - (i // 6) * 1.5)
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "ThingsToFind.blend"), compress=True)

if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    for name in objects:
        objects[name].rotation_euler = (0, 0, radians(24))
    preview(out, [painted], material("none", "4a9aa4"), [("things", 0, 0, 12, 7), ("from-the-game", 0, 0, 48, 7)])
