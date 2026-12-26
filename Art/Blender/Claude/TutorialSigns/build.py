"""What stands in the way during the lessons (docs notes N012, N017, N018, N021, N023): each thing looks like the blow that
breaks it, stands right across the road, and leaves something behind once it is broken.

  TL_Bramble  / TL_BrambleRest             dead thorn canes over the narrow street (6 m): any blow cuts them
  TL_Planks   / TL_PlanksHurt / _PlanksRest a barricade across the village road (3.6 m): only a heavy blow goes through
  TL_Block    / TL_BlockRest               a walled-up gateway bound with brass, cracked through the middle (4 m): a charged one
  TL_Stand, TL_Disc                        a standing stone and the disc in it that rings when it is struck
  TL_Gate, TL_GateLight                    the grate in the pear gate (4.8 m) with two empty eyes, one for each disc
  TL_Basin                                 a stone bowl that something hovers over
  TL_Wing                                  1.4 m of old wall beside a barricade or a gate post, up to the edge of the land; low end toward +x

Every module has its own origin in the middle of its foot, its south side toward -z. Blender 4.2:
  blender -b --factory-startup --python-exit-code 1 -P build.py -- [folder for pictures]
"""
import math
import random
import sys
from math import cos, pi, radians, sin
from pathlib import Path

ROOT = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(ROOT.parent))

import bpy   # noqa: E402
from mathutils import Vector as V   # noqa: E402
from scenekit import Module, box, digest, export, hull, lin, lump, material, preview, stone, tube, tuft   # noqa: E402

random.seed(1207)
bpy.ops.wm.read_factory_settings(use_empty=True)
painted = material("AW_painted", "ffffff")

LIMESTONE = [lin(h) for h in ("c4b6ab", "b7a8a2", "cfc3b5", "aba0a1", "bdafb0")]
CEDAR = [lin(h) for h in ("7b5542", "6b4838", "89624c", "5d3e30")]
OAK = [lin(h) for h in ("9c7453", "8d6647", "a87f5d", "7d593e")]
CANE = [lin(h) for h in ("8a6a58", "75574c", "9c7c62", "654a45")]
STRAW = [lin(h) for h in ("c9a864", "b8924f", "d8bd7c")]
LEAF = [lin(h) for h in ("b4633f", "c98a4a", "93553f")]
BRASS, IRON, DARK = lin("c89840"), lin("4a4650"), lin("3a2f3c")
SPLIT = lin("d9b98a")


def cane(m, a, b, high, r, tint, n=7, thorns=2):
    """One dead shoot in an arch from a to b, with its thorns and a few dry leaves."""
    a, b = V(a), V(b)
    side = V((0, 0, 1)) * random.uniform(-.22, .22)
    at = lambda t: a.lerp(b, t) + V((0, sin(pi * min(1, t * 1.06)) * high, 0)) + side * sin(pi * t)
    last = at(0)
    for i in range(1, n + 1):
        t = i / n
        here = at(t)
        thick = r * (1 - .62 * t)
        tube(m, last, here, thick * 1.12, thick, tint, n=5, bevel=0, ao=.1, jitter=.05)
        d = (here - last).normalized()
        for _ in range(thorns):
            out = V((random.gauss(0, 1), random.gauss(.2, 1), random.gauss(0, 1)))
            out = (out - d * out.dot(d)).normalized()
            foot = last.lerp(here, random.random())
            tube(m, foot, foot + out * random.uniform(.07, .12), .016, .002, SPLIT, n=3, bevel=0, ao=0, jitter=0)
        if random.random() < .55:
            foot, u = last.lerp(here, random.random()), V((random.gauss(0, 1), random.uniform(-.8, .3), random.gauss(0, 1))).normalized()
            w, s = u.cross(V((0, 1, 0))).normalized(), random.uniform(.07, .13)
            tip = [foot, foot + u * s + w * s * .5, foot + u * s * 2.1, foot + u * s - w * s * .5]
            c = random.choice(LEAF)
            m.add(tip * 2, [[0, 1, 2, 3], [7, 6, 5, 4]], [c, c])   # each side has its own points, or Blender keeps only one
        last = here


def bramble():
    m = Module("TL_Bramble", painted)
    for k in range(46):   # the thick of it, low and dark, so that nobody thinks of squeezing through
        x = random.uniform(-3, 3)
        end = max(-3.05, min(3.05, x + random.choice((-1, 1)) * random.uniform(.4, 1.1)))
        cane(m, (x, -.05, random.uniform(-.25, .25)), (end, random.uniform(.0, .3), random.uniform(-.25, .25)), random.uniform(.25, .7), random.uniform(.03, .045), CANE[3] * random.uniform(.55, .8), n=5, thorns=1)
    for k in range(34):
        x = -3 + 6 * (k + .5) / 34 + random.uniform(-.1, .1)
        way = random.choice((-1, 1)) * random.uniform(.7, 1.9)
        end = max(-3.05, min(3.05, x + way))
        cane(m, (x, -.05, random.uniform(-.2, .2)), (end, random.uniform(.05, .5), random.uniform(-.22, .22)), random.uniform(.75, 1.3), random.uniform(.028, .05), random.choice(CANE))
    for k in range(20):
        tuft(m, (random.uniform(-2.95, 2.95), 0, random.uniform(-.25, .25)), random.uniform(.35, .6), 7, STRAW, back=True)
    rest = Module("TL_BrambleRest", painted)
    for k in range(44):
        x = random.uniform(-3, 3)
        tall = random.uniform(.05, .14) if abs(x) < 2.3 else random.uniform(.2, .6)
        foot = V((x, -.03, random.uniform(-.24, .24)))
        top = foot + V((random.uniform(-.08, .08), tall, random.uniform(-.06, .06)))
        tube(rest, foot, top, .034, .026, random.choice(CANE), n=5, bevel=0)
        tube(rest, top, top + V((0, .008, 0)), .025, .02, SPLIT, n=5, bevel=0, ao=0)
    for k in range(14):
        a, x = random.uniform(0, pi), random.uniform(-2.8, 2.8)
        c = V((x, .03, random.uniform(-.8, .8)))
        d = V((cos(a), 0, sin(a))) * random.uniform(.15, .4)
        tube(rest, c - d, c + d, .022, .012, random.choice(CANE), n=4, bevel=0)
    return m, rest


def board(m, a, b, wide, tint, thick=.075, nails=True, z=0.):
    """A plank from a to b seen from the south, its ends nailed."""
    a, b = V(a), V(b)
    mid, d = (a + b) / 2, b - a
    roll = math.degrees(math.atan2(d.y, d.x))
    stone(m, (mid.x, mid.y, mid.z), (d.length, wide, thick), 0, rough=.02, chips=1, tint=tint, roll=roll, bevel=.012, ao=.12)
    if nails:
        for end in (a.lerp(b, .06), a.lerp(b, .94)):
            for up in (-.25, .25):
                p = end + V((0, up * wide, -thick * .55))
                tube(m, p, p + V((0, 0, -.025)), .026, .018, IRON, n=6, bevel=0, ao=0)


def jag(m, a, way, wide, tint, z):
    """What is left of a plank: a piece from a, broken off slantwise and pale inside."""
    a, long = V(a), abs(way)
    s = 1 if way > 0 else -1
    pts, half, t = [], wide / 2, .036
    ends = [long * random.uniform(.6, .75), long, long * random.uniform(.7, .85), long * random.uniform(.85, 1)]
    for k, e in enumerate(ends):
        y = -half + wide * k / 3
        pts += [a + V((s * e, y, dz)) for dz in (-t, t)]
    pts += [a + V((0, y, dz)) for y in (-half, half) for dz in (-t, t)]
    hull(m, pts, tint, bevel=.008, ao=.12)
    for k in range(4):
        p = a + V((s * ends[k] * .92, -half + wide * k / 3, 0))
        tube(m, p, p + V((s * random.uniform(.06, .16), random.uniform(-.03, .03), 0)), .02, .003, SPLIT, n=4, bevel=0, ao=0)


def planks():
    whole, hurt, rest = (Module(n, painted) for n in ("TL_Planks", "TL_PlanksHurt", "TL_PlanksRest"))
    for m in (whole, hurt, rest):
        for side in (-1, 1):
            stone(m, (side * 1.68, .85, .1), (.24, 1.9, .24), side * 4, rough=.03, chips=2, tint=CEDAR[1], moss=.2, bevel=.02, roll=-side * 2)
            stone(m, (side * 1.6, .14, .12), (.44, .34, .5), side * 14, rough=.06, chips=2, tint=LIMESTONE[1], moss=.5, bevel=.03)
    rows = [(.3, 2.5), (.68, -3.), (1.06, 1.5), (1.44, -2.)]
    for m in (whole, hurt):
        for k, (y, tilt) in enumerate(rows):
            up = math.tan(radians(tilt)) * 1.7
            if m is hurt and k in (1, 2):
                jag(m, (-1.72, y - up, -.05), random.uniform(.9, 1.15), .3, OAK[k], 0)
                jag(m, (1.72, y + up, -.05), -random.uniform(.8, 1.1), .3, OAK[k], 0)
                continue
            board(m, (-1.74, y - up, -.05), (1.74, y + up, -.05), .31, OAK[k])
        for side in (-1, 1):
            board(m, (side * 1.55, .12, -.15), (side * -.15, 1.62, -.15), .24, CEDAR[2 if side > 0 else 0])
        if m is hurt:
            for k in range(7):
                x = random.uniform(-.9, .9)
                board(m, (x, .05, -.4 - random.random() * .5), (x + random.uniform(.2, .45), .07, -.4 - random.random() * .5), .09, random.choice(OAK), .03, nails=False)
        # The great bolt of iron that no light blade will move.
        else:
            box(m, (0, .86, -.24), (.62, .16, .07), 0, tint=IRON, bevel=.015)
            for x in (-.22, .22):
                tube(m, (x, .86, -.26), (x, .86, -.32), .055, .04, IRON * 1.5, n=8, bevel=0)
    for side in (-1, 1):
        for k, (y, _) in enumerate(rows):
            jag(rest, (side * 1.74, y, -.05), -side * random.uniform(.22, .42), .3, OAK[k], 0)
    for k in range(10):
        x, z, a = random.uniform(-1.3, 1.3), random.uniform(.5, 1.7), random.uniform(0, 180)
        stone(rest, (x, .03, z), (random.uniform(.2, .55), .05, random.uniform(.07, .16)), a, rough=.02, chips=1, tint=random.choice(OAK), bevel=.008)
    return whole, hurt, rest


def block():
    whole, rest = Module("TL_Block", painted), Module("TL_BlockRest", painted)
    for m in (whole, rest):
        for side in (-1, 1):
            for k, (w, y, h) in enumerate(((.46, .3, .62), (.38, .86, .52), (.44, 1.36, .5))):
                stone(m, (side * (2.02 - w / 2), y, 0), (w, h, .78), side * random.uniform(-3, 3), rough=.05, chips=2, tint=LIMESTONE[k], moss=.45, bevel=.035)
    # Three great stones wedged in, their joints dark, one crack through all of them and two clasps of brass over it.
    stone(whole, (-.02, .92, .12), (3.1, 1.7, .4), 0, rough=.02, chips=0, tint=DARK, bevel=.02)
    for a, b, tint in (((-1.56, -.1), (.06, 1.02), 0), ((.0, 1.56), (.06, .86), 2), ((-1.56, .5), (1.08, 1.84), 3), ((.56, 1.56), (.92, 1.8), 4)):
        x0, x1, y0, y1 = a[0], a[1], b[0], b[1]
        stone(whole, ((x0 + x1) / 2, (y0 + y1) / 2, -.02), (x1 - x0 - .05, y1 - y0 - .05, .72), 0, rough=.05, chips=2, tint=LIMESTONE[tint], moss=.3, bevel=.045)
    line = [V((.34, 1.82, -.4)), V((.16, 1.5, -.41)), V((.3, 1.22, -.41)), V((-.04, .96, -.41)), V((.12, .66, -.41)), V((-.16, .38, -.41)), V((-.05, .08, -.4))]
    for a, b in zip(line, line[1:]):
        tube(whole, a, b, .035, .028, DARK, n=4, bevel=0, ao=0, jitter=0)
    for i, d in ((1, V((-.4, .16, 0))), (2, V((.42, .08, 0))), (3, V((-.44, -.1, 0))), (4, V((.38, -.2, 0)))):
        tube(whole, line[i], line[i] + d, .022, .005, DARK, n=4, bevel=0, ao=0, jitter=0)
    for x, y in ((.2, 1.44), (-.02, .5)):
        box(whole, (x, y, -.42), (.7, .14, .07), 0, tint=BRASS, bevel=.02, roll=-6)
        for s in (-1, 1):
            tube(whole, (x + s * .27, y - s * .03, -.44), (x + s * .27, y - s * .03, -.52), .055, .04, BRASS * 1.15, n=8, bevel=0)
    for k in range(15):
        x = random.choice((-1, 1)) * random.uniform(.5, 1.55) if k < 9 else random.uniform(-1.4, 1.4)
        s = random.uniform(.16, .34) if k < 9 else random.uniform(.06, .12)
        stone(rest, (x, s * .3, random.uniform(.5, 1.8)), (s * 1.3, s * .8, s), random.uniform(0, 180), rough=.05, chips=2, tint=random.choice(LIMESTONE), bevel=.02)
    return whole, rest


def stand():
    """A standing stone with a round eye for the disc, seen from the south."""
    m, disc = Module("TL_Stand", painted), Module("TL_Disc", painted)
    stone(m, (0, .16, 0), (1.25, .34, .85), 0, rough=.05, chips=2, tint=LIMESTONE[1], moss=.5, bevel=.04)
    for side in (-1, 1):
        stone(m, (side * .56, .98, .06), (.26, 1.5, .5), side * 3, rough=.04, chips=2, tint=LIMESTONE[0], moss=.3, bevel=.035)
    stone(m, (0, 1.82, .06), (1.5, .26, .6), 0, rough=.05, chips=2, tint=LIMESTONE[2], moss=.6, bevel=.035)
    stone(m, (0, .98, .2), (.96, 1.44, .2), 0, rough=.02, chips=0, tint=LIMESTONE[3] * .72, bevel=.02)
    for k in range(12):
        a, b = 2 * pi * k / 12, 2 * pi * (k + 1) / 12
        p, q = V((cos(a) * .44, 1.02 + sin(a) * .44, .02)), V((cos(b) * .44, 1.02 + sin(b) * .44, .02))
        tube(m, p, q, .05, .05, BRASS, n=5, bevel=0, ao=.05)
    # White, so that the material alone gives it its colour.
    white = V((1, 1, 1))
    tube(disc, (0, 0, .03), (0, 0, -.05), .36, .33, white, n=20, bevel=0, ao=0, jitter=0)
    tube(disc, (0, 0, -.05), (0, 0, -.11), .16, .1, white, n=12, bevel=0, ao=0, jitter=0)
    return m, disc


def gate():
    m, light = Module("TL_Gate", painted), Module("TL_GateLight", painted)
    for k in range(9):
        x = -2.2 + 4.4 * k / 8
        stone(m, (x, 1.02, 0), (.17, 2.04, .15), 0, rough=.015, chips=1, tint=OAK[k % 4], bevel=.015)
        tube(m, (x, 2.0, 0), (x, 2.26, 0), .075, .008, IRON, n=6, bevel=0)
    for y in (.42, 1.16):
        box(m, (0, y, -.09), (4.7, .15, .06), 0, tint=IRON, bevel=.012)
        for k in range(9):
            x = -2.2 + 4.4 * k / 8
            tube(m, (x, y, -.11), (x, y, -.16), .04, .025, BRASS, n=6, bevel=0)
    for x in (-.72, .72):
        for k in range(12):
            a, b = 2 * pi * k / 12, 2 * pi * (k + 1) / 12
            tube(m, (x + cos(a) * .31, 1.62 + sin(a) * .31, -.12), (x + cos(b) * .31, 1.62 + sin(b) * .31, -.12), .045, .045, BRASS, n=5, bevel=0, ao=.05)
        tube(m, (x, 1.62, -.04), (x, 1.62, -.1), .29, .29, DARK, n=16, bevel=0, ao=0)
    tube(light, (0, 0, 0), (0, 0, -.06), .25, .2, V((1, 1, 1)), n=16, bevel=0, ao=0, jitter=0)
    return m, light


def basin():
    m = Module("TL_Basin", painted)
    tube(m, (0, 0, 0), (0, .16, 0), .5, .44, LIMESTONE[1], n=8, bevel=.03, moss=.5)
    tube(m, (0, .16, 0), (0, .62, 0), .2, .17, LIMESTONE[0], n=8, bevel=.02, moss=.25)
    tube(m, (0, .6, 0), (0, .84, 0), .22, .52, LIMESTONE[2], n=10, bevel=.02, moss=.2)
    for k in range(10):
        a = 2 * pi * k / 10
        lump(m, (cos(a) * .47, .86, sin(a) * .47), .11, LIMESTONE[k % 3], squash=.6, n=6, bevel=.01)
    tube(m, (0, .8, 0), (0, .845, 0), .4, .4, lin("4c8f6a"), n=12, bevel=0, ao=0)
    return m


def wing():
    """What is left of a wall: four courses at its high end, two at the other."""
    m = Module("TL_Wing", painted)
    for row, (left, right) in enumerate(((-.72, .72), (-.7, .7), (-.7, .34), (-.68, -.02))):
        x, k = left, 0
        while x < right - .1:
            wide = min(right - x, (.62, .44, .54, .4)[(row + k) % 4])
            if right - x - wide < .2:
                wide = right - x
            stone(m, (x + wide / 2, .19 + row * .37, 0), (wide * .98, .36, .62 - row * .03), random.uniform(-2, 2), rough=.035, chips=1 + (k + row) % 2,
                  tint=LIMESTONE[(row * 2 + k) % 5], moss=.4, bevel=.035)
            x, k = x + wide, k + 1
    for x, z, r in ((.5, -.42, .13), (.2, -.46, .09), (-.3, .44, .11)):
        lump(m, (x, r * .5, z), r, LIMESTONE[2], squash=.7, n=7, bevel=.012, moss=.4)
    return m


# New things go last: everything draws on the same random numbers.
modules = [*bramble(), *planks(), *block(), *stand(), *gate(), basin(), wing()]
objects = export(ROOT / "FBX", modules)
print("TUTORIAL_SIGNS", {m.name: m.tris() for m in modules}, "digest", digest(modules))

if "--" in sys.argv:
    out = Path(sys.argv[sys.argv.index("--") + 1])
    places = {"TL_Bramble": (0, 0), "TL_BrambleRest": (8, 0), "TL_Planks": (-1, -6), "TL_PlanksHurt": (4, -6), "TL_PlanksRest": (9, -6),
              "TL_Block": (-1, -12), "TL_BlockRest": (5, -12), "TL_Stand": (9, -12), "TL_Gate": (0, -18), "TL_Basin": (6, -18), "TL_Wing": (12, -6)}
    for name, o in objects.items():
        x, z = places.get(name, (40, 40))
        o.location = V((-x, -z, 0))
    objects["TL_Disc"].location = V((-9, 12.05, 1.02))
    preview(out, [painted], material("none", "4a9aa4"), [("a", 0, 0, 30, 9), ("b", 4, -6, 30, 14), ("c", 4, -12, 30, 14), ("d", 3, -18, 30, 12)])
