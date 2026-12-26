"""What the friend on the way (LanternKeeper/onway.py) needs round him in the kingdoms: lamps like his own, and what he works to help.
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Unity's axes (x east, y up, z north), front to -z. Used by Editor/LamplighterBuilder.cs, which knows the places marked with * below.

  LF_Lamp, LF_LampGlass    his lantern, .52 m tall; origin: the ring it hangs by
  LF_Stand                 a crooked staff in the ground; a lamp hangs at (.30, 1.52, 0)*
  LF_Rack                  a long beam on two posts with six hooks, at x -1.9 to 1.9 every .76 m, 1.98 m up*
  LF_GateFoot, LF_Boom     a road gate of the war: its post, and the beam with stakes, 8 m along -x from its hinge 1.05 m up*
  LF_WinchFoot, LF_Drum    a small winch: its frame, and the drum with its crank round x, 1.06 m up*
  LF_Mast                  a mast with a wheel for a rope, 3.2 m up*
  LF_Basket                a carrier's basket; origin: the wheel it runs on the rope with, .95 m above its floor*
  LF_Rope                  a metre of rope along z
  LF_FirePlace, LF_Flame   logs in a ring of stones with a pot on three legs over them; the flame
  LF_Broth                 what glows in the pot
  LF_Seat                  a log to sit on, .44 m high
  LF_Drift                 snow that the wind has laid across the road, 3 m wide
"""
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
from highland import *

random.seed(203)
mats = {n: material("LF_" + n, "ffffff") for n in ("painted", "glow")}
MODULES = []
def new(name, mat="painted"):
    MODULES.append(Module("LF_" + name, mats[mat]))
    return MODULES[-1]
OAK, INDIGO, CREAM_, CORD = [lin(h) for h in ("6b4a35", "5c3f2e", "77543c", "523729")], lin("3c3576"), lin("efe2c6"), lin("c9b083")
ring = lambda r, y, n=6, turn=0.: [V((cos(2 * pi * k / n + turn) * r, y, sin(2 * pi * k / n + turn) * r)) for k in range(n)]

# ---- his lantern --------------------------------------------------------------------------------------------------------------------
lamp_, glass = new("Lamp"), new("LampGlass", "glow")
for a, b in zip(ring(.05, 0, 8), ring(.05, 0, 8)[1:] + ring(.05, 0, 8)[:1]):
    tube(lamp_, (a.x, a.z - .05, 0), (b.x, b.z - .05, 0), .010, .010, GOLD, n=5, bevel=0, ao=0)
hull(lamp_, ring(.035, -.10) + ring(.165, -.20), INDIGO, bevel=.008)
hull(lamp_, ring(.180, -.20) + ring(.180, -.225), GOLD, bevel=.006)
for k in range(6):
    a = 2 * pi * k / 6
    tube(lamp_, (cos(a) * .135, -.22, sin(a) * .135), (cos(a) * .118, -.46, sin(a) * .118), .011, .011, GOLD_LIT, n=5, bevel=0, ao=0)
hull(lamp_, ring(.140, -.455) + ring(.110, -.50), GOLD, bevel=.006)
hull(lamp_, ring(.05, -.50) + [V((0, -.545, 0))], GOLD_LIT, bevel=0)
hull(glass, ring(.098, -.228) + ring(.112, -.34) + ring(.088, -.452), LAMP, bevel=0, ao=0, edge=0, jitter=0)

# ---- a staff with a crook -----------------------------------------------------------------------------------------------------------
stand = new("Stand")
line = [V((0, -.25, 0)), V((.02, .6, 0)), V((-.03, 1.25, 0)), V((-.01, 1.62, 0)), V((.08, 1.78, 0)), V((.22, 1.78, 0)), V((.30, 1.66, 0)), V((.30, 1.53, 0))]
for i, (a, b) in enumerate(zip(line, line[1:])):
    tube(stand, a, b, .046 - .004 * i, .042 - .004 * i, OAK[i % 4], n=7, bevel=0)
lashing(stand, (-.015, 1.3, 0), (0, 1, 0), .046, 4)
for a in range(5):
    stone(stand, (cos(a * 1.26) * .15, .05, sin(a * 1.26) * .15), (.16, .13, .14), a * 50, tint=ROCK[a % 4])

# ---- the row of lamps, one place empty ---------------------------------------------------------------------------------------------
rack = new("Rack")
for e in (-1, 1):
    tube(rack, (e * 2.3, -.1, 0), (e * 2.26, 2.35, 0), .085, .07, OAK[0], n=8, bevel=0)
    for f in (-1, 1):
        tube(rack, (e * 2.3, .02, f * .42), (e * 2.28, .75, 0), .045, .04, OAK[1], n=6, bevel=0)
    tube(rack, (e * 2.27, 1.55, 0), (e * 1.72, 2.14, 0), .04, .036, OAK[2], n=6, bevel=0)
    lump(rack, (e * 2.26, 2.42, 0), .1, GOLD_LIT, n=8)
for i in range(4):
    # A gentle bow, like a roof beam of the town.
    x0, x1 = -2.55 + i * 1.275, -1.275 + i * 1.275
    h = lambda x: 2.12 + .10 * (x / 2.55) ** 2
    tube(rack, (x0, h(x0), 0), (x1, h(x1), 0), .085, .085, OAK[(i + 1) % 4], n=8, bevel=0)
for i in range(6):
    x = -1.9 + .76 * i
    tube(rack, (x, 2.10, 0), (x, 2.02, 0), .016, .013, GOLD, n=6, bevel=0, ao=0)
    tube(rack, (x, 2.02, 0), (x + .035, 1.985, 0), .013, .011, GOLD, n=6, bevel=0, ao=0)
    tube(rack, (x + .035, 1.985, 0), (x + .02, 2.03, 0), .011, .008, GOLD, n=6, bevel=0, ao=0)
    # Each place has its cord with a slip of paper, also the empty one.
    box(rack, (x, 2.24 + .1 * (x / 2.55) ** 2, -.085), (.13, .16, .015), tint=CREAM_ if i != 5 else lin("b3a6c9"), bevel=0, ao=0)

# ---- the war's road gate -----------------------------------------------------------------------------------------------------------
foot, boom = new("GateFoot"), new("Boom")
for f in (-1, 1):
    box(foot, (0, 1.55, f * .27), (.24, 3.3, .2), 0, OAK[1], roll=f * .5, bevel=.03)
    tube(foot, (.9, 0, f * .5), (.06, 1.5, f * .3), .08, .07, OAK[2], n=6, bevel=0)
    box(foot, (0, 1.05, f * .39), (.3, .3, .06), tint=IRON, bevel=.02)
box(foot, (0, 3.16, 0), (.34, .22, .86), 0, OAK[0], bevel=.03)
tube(foot, (0, 1.05, -.42), (0, 1.05, .42), .07, .07, IRON, n=8, bevel=0)
tube(foot, (.02, 2.86, -.12), (.02, 2.86, .12), .17, .17, OAK[3], n=12, bevel=.01)
stone(foot, (.1, .12, -.05), (1.1, .3, 1.2), 6, tint=ROCK[1])
tube(boom, (1.1, .0, 0), (-8., .02, 0), .165, .105, OAK[0], n=9, bevel=0)
for x in (-.35, -2.4, -4.6, -6.8):
    tube(boom, (x - .13, 0, 0), (x + .13, 0, 0), .185, .18, IRON, n=10, bevel=.01)
stone(boom, (1.15, -.05, 0), (.62, .72, .7), 4, tint=ROCK[3])
for i in range(12):
    x, a = -1.0 - i * .6, (i % 2 * 2 - 1) * .62
    d = V((0, cos(a), sin(a) * (1 if i % 4 < 2 else -1)))
    for q in (1, -1):
        c = V((x + .03 * q, .02, 0))
        tube(boom, c, c + d * q * .74, .055, .045, OAK[(i + q) % 4], n=6, bevel=0)
        tube(boom, c + d * q * .74, c + d * q * .98, .045, .004, lin("c9a987"), n=6, bevel=0)
for x, c in ((-2.9, CRIMSON), (-5.6, lin("31598f"))):
    box(boom, (x, -.34, -.12), (.62, .62, .03), roll=4, tint=c, bevel=0)
    hull(boom, [V((x + p, q, r)) for p in (-.31, 0, .31) for q, r in ((-.62, -.105), (-.62, -.135), (-.84 + abs(p) * .5, -.12))], c, bevel=0)

# ---- the small winch, the mast, the basket and its rope ---------------------------------------------------------------------------
frame_, drum = new("WinchFoot"), new("Drum")
for e in (-1, 1):
    for f in (-1, 1):
        tube(frame_, (e * .42, -.05, f * .42), (e * .40, 1.12, f * .05), .06, .05, OAK[(e + f) % 4], n=6, bevel=0)
    tube(frame_, (e * .42, .28, -.32), (e * .42, .28, .32), .04, .04, OAK[1], n=6, bevel=0)
    box(frame_, (e * .41, 1.08, 0), (.1, .2, .24), tint=IRON, bevel=.02)
tube(frame_, (-.42, .3, .32), (.42, .3, .32), .045, .045, OAK[2], n=6, bevel=0)
tube(drum, (-.34, 0, 0), (.34, 0, 0), .15, .15, OAK[2], n=12, bevel=0)
for k in range(7):
    x = -.24 + k * .08
    tube(drum, (x - .035, 0, 0), (x + .035, 0, 0), .175, .175, CORD * (.9 if k % 2 else 1.), n=12, bevel=.01, ao=.1)
for e in (-1, 1):
    tube(drum, (e * .33, 0, 0), (e * .37, 0, 0), .24, .24, IRON, n=12, bevel=.01)
tube(drum, (.36, 0, 0), (.58, 0, 0), .035, .035, IRON, n=7, bevel=0)
tube(drum, (.58, 0, 0), (.58, .13, 0), .03, .03, IRON, n=6, bevel=0)
tube(drum, (.57, .13, 0), (.80, .13, 0), .032, .036, OAK[0], n=7, bevel=0)
mast = new("Mast")
tube(mast, (0, -.4, 0), (0, 3.35, 0), .12, .09, OAK[0], n=8, bevel=0)
for a in (45, 165, 285):
    tube(mast, (sin(radians(a)) * .8, 0, cos(radians(a)) * .8), (0, 1.5, 0), .06, .05, OAK[1], n=6, bevel=0)
tube(mast, (0, 3.2, -.09), (0, 3.2, .09), .2, .2, IRON, n=12, bevel=.015)
drift_top = [V((cos(a) * .15, 3.42 + (.1 if r else 0), sin(a) * .15)) * 1. for r in (0, 1) for a in (0, 1.3, 2.6, 3.9, 5.2)]
hull(mast, drift_top, SNOW, bevel=.02, ao=0)
basket = new("Basket")
tube(basket, (0, 0, -.06), (0, 0, .06), .13, .13, IRON, n=12, bevel=.01)
for x, z in ((-.42, -.3), (.42, -.3), (.42, .3), (-.42, .3)):
    tube(basket, (0, -.10, 0), (x, -.48, z), .018, .018, CORD, n=5, bevel=0, ao=0)
for k in range(4):
    y, r = -.92 + k * .125, .40 + .035 * k
    for i in range(12):
        a, b = 2 * pi * i / 12, 2 * pi * (i + 1) / 12
        tube(basket, (cos(a) * r * 1.15, y, sin(a) * r * .85), (cos(b) * r * 1.15, y, sin(b) * r * .85), .066, .066, (lin("b98b52"), lin("a97a45"), lin("c79a5e"))[(i + k) % 3], n=6, bevel=0, ao=.15)
hull(basket, [V((cos(a) * .46, -.97, sin(a) * .34)) for a in (k * pi / 5 for k in range(10))] + [V((cos(a) * .46, -.93, sin(a) * .34)) for a in (k * pi / 5 for k in range(10))], lin("8a6438"), bevel=0)
hull(basket, [V((x, y, z)) for x in (-.3, .25) for y in (-.62, -.44) for z in (-.2, .2)] + [V((0, -.38, 0))], lin("8f3140"), bevel=.04)
lump(basket, (.2, -.46, -.12), .14, lin("efe2c6"), n=9)
rope_ = new("Rope")
for i in range(8):
    tube(rope_, (0, 0, i / 8), (0, 0, (i + 1) / 8), .030, .030, CORD * (1. if i % 2 else .82), n=6, bevel=0, ao=0, edge=0)

# ---- the fire in the wood ------------------------------------------------------------------------------------------------------------
place, flame, broth, seat = new("FirePlace"), new("Flame", "glow"), new("Broth", "glow"), new("Seat")
for i in range(10):
    a = 2 * pi * i / 10
    stone(place, (cos(a) * .62, .09, sin(a) * .62), (.34, .26, .28), -degrees(a) + 90, tint=ROCK[i % 4], rough=.09)
for i in range(5):
    a = 2 * pi * i / 5 + .3
    tube(place, (cos(a) * .42, .06, sin(a) * .42), (cos(a + 2.6) * .10, .30, sin(a + 2.6) * .10), .065, .05, OAK[i % 4] * .8, n=7, bevel=0)
for i in range(3):
    a = 2 * pi * i / 3 + .5
    tube(place, (cos(a) * .86, 0, sin(a) * .86), (-cos(a) * .06, 1.62, -sin(a) * .06), .034, .028, OAK[i], n=6, bevel=0)
tube(place, (0, 1.52, 0), (0, 1.02, 0), .012, .012, IRON, n=5, bevel=0)
for a, b in (((.13, .62), (.25, .72)), ((.25, .72), (.27, .84)), ((.27, .84), (.22, .95)), ((.22, .95), (.25, .985))):
    tube(place, (0, a[1], 0), (0, b[1], 0), a[0], b[0], lin("54434e"), n=14, bevel=0)
pointed = lambda x, z, r, tall, lean: hull(flame, [V((x + cos(a) * r, .14, z + sin(a) * r)) for a in (0, 1.05, 2.1, 3.14, 4.2, 5.2)] + [V((x + cos(a) * r * 1.15, .14 + tall * .35, z + sin(a) * r * 1.15)) for a in (.5, 1.6, 2.6, 3.7, 4.7, 5.7)] + [V((x + lean, .14 + tall, z))], lin("ffc56a"), bevel=0, ao=0, edge=0, jitter=0)
pointed(0, 0, .19, .56, .05); pointed(-.17, .06, .11, .34, -.07); pointed(.17, -.05, .12, .38, .06)
hull(broth, [V((cos(a) * .215, .972, sin(a) * .215)) for a in (k * pi / 6 for k in range(12))] + [V((0, .985, 0))], lin("ffd98f"), bevel=0, ao=0, edge=0, jitter=0)
tube(seat, (-.85, .23, 0), (.85, .23, .06), .23, .215, OAK[1], n=11, bevel=.02)
for e in (-1, 1):
    tube(seat, (e * .852, .23, .03 + e * .03), (e * .862, .23, .03 + e * .03), .18, .17, lin("c9a271"), n=11, bevel=0)
hull(seat, [V((x, y, z)) for x in (-.34, .3) for y, z in ((.44, -.12), (.47, .05), (.42, .2), (.30, .24))], INDIGO, bevel=.01)

# ---- snow across the road ----------------------------------------------------------------------------------------------------------
drift_ = new("Drift")
for x, z, w, d, h in ((-.8, .1, 1.5, 1.2, .62), (.15, -.05, 1.8, 1.5, .92), (1.0, .12, 1.4, 1.1, .58), (.1, .45, 2.3, 1.0, .5)):
    points = [V((x + cos(a) * w * .5 * k, h * t - .06, z + sin(a) * d * .5 * k)) for t, k in ((0, 1.), (.38, .92), (.72, .66), (.95, .3)) for a in (i * pi / 7 + t for i in range(14))]
    hull(drift_, points, SNOW, bevel=.05, ao=.18, edge=.05)

print("[lamplighter]", {m.name: m.tris() for m in MODULES})
objects = export(ROOT / "FBX", MODULES)
if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1]); out.mkdir(parents=True, exist_ok=True)
    spots = {"Lamp": (0, 2.2, 0), "LampGlass": (0, 2.2, 0), "Stand": (1.4, 0, 0), "Rack": (5, 0, 0), "GateFoot": (18, 0, 0), "Boom": (18, 1.05, 0), "WinchFoot": (0, 0, -4), "Drum": (0, 1.06, -4), "Mast": (2.4, 0, -4), "Basket": (4.6, 1.6, -4), "Rope": (6.4, 1, -4),
             "FirePlace": (9, 0, -4), "Flame": (9, 0, -4), "Broth": (9, 0, -4), "Seat": (12, 0, -4), "Drift": (15.5, 0, -4)}
    for o in [bpy.data.objects[m.name] for m in MODULES]:
        x, y, z = spots[o.name[3:]]
        o.location = (-x, -z, y)
    s = bpy.context.scene
    s.render.engine = "BLENDER_WORKBENCH"; s.display.shading.color_type = "VERTEX"; s.display.shading.show_shadows = True; s.display.shading.light = "STUDIO"
    s.view_settings.view_transform = "Standard"; s.view_settings.gamma = 1.5
    cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); s.collection.objects.link(cam); s.camera = cam
    cam.data.angle = radians(38); cam.location = (-9, 19, 8.5); cam.rotation_euler = (V((-9, 1, .7)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    s.render.resolution_x, s.render.resolution_y = 1900, 800
    s.render.filepath = str(out / "things.png"); bpy.ops.render.render(write_still=True)
