"""
The king's chamber, where the murder happened, for the story pages; and the guards' sword on its own.  blender -b --factory-startup -P room.py

x to the right, y to the back wall with its three windows, z up; the map's table stands at (0, 2). Behind the windows: Sky_Day, Sky_Dusk
or Sky_Night, one of them to be shown. The way out is an arch in the right wall.
"""
import random
import sys
from math import cos, pi, radians, sin
from pathlib import Path

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parents[1] / "LanternKeeper"))
from keeperkit import *

GOLD_, GOLD_HI, RED, RED_LO = lin("d9a445"), lin("ffdf92"), lin("a3202e"), lin("611428")
STONE, STONE_LO, WOOD, WOOD_HI = lin("a79bb0"), lin("7c7090"), lin("5a3528"), lin("85553a")
W, BACK, TALL = 6.2, 6.4, 6.4
flat_ = dict(bevel=0, jitter=0, tone=(1, 1), edge=0)


def keep(name, objects):
    return joined(objects, name)


def light_mat(name, colour, strength=1.):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*[c * strength for c in lin(colour)], 1)
    tk._m["glow"] = m


def block(into, a, b, tint, bevel=.018, tone=(.74, 1.10), **kw):
    hull([V((x, y, z)) for x in (a[0], b[0]) for y in (a[1], b[1]) for z in (a[2], b[2])], tint, None, into=into, bevel=bevel, tone=tone, **kw)


def arch(cx, half, low, spring, n=12):
    """The opening of a pointed window: from its left foot over the top to its right foot, as (x, z)."""
    r = half * 1.45
    top = [(cx - half + r - r * cos(t), spring + r * sin(t)) for t in steps(0, 1.2592, n)]
    left = [(x, z) for x, z in top if x <= cx + 1e-6]
    return [(cx - half, low)] + left + [(2 * cx - x, z) for x, z in reversed(left[:-1])] + [(cx + half, low)]


def room():
    start("RM", "ffc56a", 21)
    rnd = random.Random(4)
    floor = []
    n = 0
    for j, y in enumerate(steps(-6, BACK, 11)[:-1]):        # flagstones
        x = -W - (.6 if j % 2 else 0)
        while x < W:
            w = rnd.uniform(1.0, 1.7)
            c = lin("8f809c").lerp(lin("6f6286"), rnd.random()) if (j + n) % 2 else lin("a08fa6").lerp(lin("857792"), rnd.random())
            block(floor, (x + .012, y + .012, -.2), (min(W, x + w) - .012, y + 12.4 / 11 - .012, rnd.uniform(-.008, .008)), c, .02)
            x, n = x + w, n + 1
    keep("Room_Floor", floor)
    rug = []                                               # red, with a gold border and a root of gold in it
    for a, b, h, c in (((-2.5, -4.6), (2.5, 4.4), .020, GOLD_), ((-2.38, -4.48), (2.38, 4.28), .024, RED), ((-2.16, -4.26), (2.16, 4.06), .028, GOLD_), ((-2.10, -4.20), (2.10, 4.0), .032, RED_LO)):
        fan([V((a[0], a[1], h)), V((b[0], a[1], h)), V((b[0], b[1], h)), V((a[0], b[1], h))], V((0, 0, h)), Z, c, None, into=rug)
    for q in (1, -1):
        for k in range(6):
            y0 = -4.0 + k * 1.15
            strip([(V((q * (.05 + 1.7 * t ** .8), y0 + .9 * t + .2 * sin(t * 5), .036)), Z) for t in steps(0, 1, 10)], [.075 * (1 - .85 * t) for t in steps(0, 1, 10)], None, GOLD_, None, into=rug)
    strip([(V((.04 * sin(t * 14), -4.1 + 8.0 * t, .036)), Z) for t in steps(0, 1, 26)], .10, None, GOLD_, None, into=rug)
    keep("Room_Rug", rug)

    wall = []
    windows = [arch(x, .92, 1.15, 3.55) for x in (-3.7, 0, 3.7)]
    # The back wall in courses of stone, left out where the windows are.
    rows = steps(0, TALL, 13)
    for j, (z0, z1) in enumerate(zip(rows, rows[1:])):
        x = -W - (.35 if j % 2 else 0)
        while x < W:
            w = rnd.uniform(.55, .95)
            x0, x1 = max(-W, x), min(W, x + w)
            x += w
            pieces = [(x0, x1)]
            for win in windows:
                m = (z0 + z1) / 2
                span = [p[0] for p in win if p[1] >= m - .01] if m > 3.55 else [win[0][0], win[-1][0]]
                if m < 1.15 or not span or m > max(p[1] for p in win):
                    continue
                a, b = min(span) - .10, max(span) + .10
                pieces = [q for c, d in pieces for q in ((c, min(d, a)), (max(c, b), d)) if q[1] - q[0] > .03]
            for c, d in pieces:
                block(wall, (c + .008, BACK, z0 + .008), (d - .008, BACK + .5, z1 - .008), STONE.lerp(STONE_LO, rnd.random() * .8), .015)
    for win in windows:                                     # a moulding round every window, two mullions, a sill
        line = [V((x, BACK - .03, z)) for x, z in win]
        tube(line, [.12] * len(line), STONE.lerp(CREAM_, .35), None, n=6, into=wall, bevel=0, tone=(.7, 1.15))
        tube([p + V((0, -.06, 0)) for p in line], [.035] * len(line), GOLD_, None, n=5, into=wall, bevel=0, tone=(.7, 1.2))
        cx = (win[0][0] + win[-1][0]) / 2
        top = max(z for _, z in win)
        block(wall, (cx - 1.12, BACK - .28, 1.02), (cx + 1.12, BACK + .3, 1.16), STONE.lerp(CREAM_, .3))
        tube([V((cx, BACK + .08, 1.15)), V((cx, BACK + .08, top - .05))], (.035, .035), lin("4a4058"), None, n=6, into=wall, bevel=0)
        for z in (2.0, 2.85, 3.7):
            tube([V((cx - .92, BACK + .08, z)), V((cx + .92, BACK + .08, z))], (.022, .022), lin("4a4058"), None, n=5, into=wall, bevel=0)
    keep("Room_Wall", wall)
    # Side walls. The right one has the way out.
    for side, name in ((-1, "Left"), (1, "Right")):
        into = []
        for j, (z0, z1) in enumerate(zip(rows, rows[1:])):
            y = -6 - (.35 if j % 2 else 0)
            while y < BACK:
                w = rnd.uniform(.55, .95)
                y0, y1 = max(-6, y), min(BACK, y + w)
                y += w
                pieces = [(y0, y1)]
                if side > 0 and z1 < 3.35:
                    a, b = 2.55 + .12 * max(0, j - 4) ** 1.6, 4.45 - .12 * max(0, j - 4) ** 1.6
                    pieces = [q for c, d in pieces for q in ((c, min(d, a)), (max(c, b), d)) if q[1] - q[0] > .03]
                for c, d in pieces:
                    block(into, (side * W, c + .008, z0 + .008), (side * (W + .5), d - .008, z1 - .008), STONE.lerp(STONE_LO, .2 + rnd.random() * .8), .015)
        if side > 0:
            line = [V((W - .03, 2.5, 0)), V((W - .03, 2.5, 2.1)), V((W - .03, 2.72, 2.75)), V((W - .03, 3.12, 3.15)), V((W - .03, 3.5, 3.3)), V((W - .03, 3.88, 3.15)), V((W - .03, 4.28, 2.75)), V((W - .03, 4.5, 2.1)), V((W - .03, 4.5, 0))]
            tube(line, [.14] * 9, STONE.lerp(CREAM_, .35), None, n=6, into=into, bevel=0, tone=(.7, 1.15))
            tube([p + V((-.07, 0, 0)) for p in line], [.035] * 9, GOLD_, None, n=5, into=into, bevel=0)
            fan([V((W + .95, y, z)) for y, z in ((1.5, -.1), (5.5, -.1), (5.5, 4), (1.5, 4))], V((W + .95, 3.5, 2)), -X, lin("2c2748"), None, into=into)
        keep(f"Room_{name}", into)

    pillars = []
    for x in (-1.85, 1.85, -5.75, 5.75):                    # half columns between the windows, with banners on them
        lathe(V((x, BACK - .10, 0)), Z, ((0, .34), (.25, .34), (.32, .25), (5.2, .22), (5.4, .34), (5.7, .40)), STONE.lerp(CREAM_, .3), None, 12, into=pillars)
        for z in (.36, 5.16):
            band(V((x, BACK - .10, z)), Z, .22, .285, .045, GOLD_, None, 12, into=pillars, bevel=0)
    for x in (-1.85, 1.85):
        rows_ = [[(V((x + .42 * u, BACK - .46 - .03 * sin(u * 7 + v * 3), 4.75 - 2.75 * v - (.24 * (1 - abs(u)) if v == 1 else 0))), -Y) for u in steps(-1, 1, 6)] for v in steps(0, 1, 8)]
        sheet(rows_, lambda p: RED.lerp(RED_LO, clamp(.5 + noise.noise(p * 2))), None, .012, False, into=pillars, tone=(.8, 1.1), jitter=0)
        line = [(V((x, BACK - .53, 2.45 + 1.75 * t)), -Y) for t in steps(0, 1, 8)]
        strip(line, [.075 * (1 - .6 * t) for t in steps(0, 1, 8)], None, GOLD_HI, None, into=pillars)
        for q in (1, -1):
            for k in range(3):
                strip([(V((x + q * (.30 - .05 * k) * t ** .7, BACK - .53, 2.75 + .42 * k + .42 * t * t)), -Y) for t in steps(0, 1, 6)], [.05 * (1 - .8 * t) for t in steps(0, 1, 6)], None, GOLD_, None, into=pillars)
        tube([V((x - .52, BACK - .46, 4.78)), V((x + .52, BACK - .46, 4.78))], (.035, .035), GOLD_, None, n=6, into=pillars, bevel=0)
    keep("Room_Pillars", pillars)

    table = []                                              # the table the map lies on
    for k in range(5):
        block(table, (-1.32, 1.10 + .36 * k + .006, .84), (1.32, 1.10 + .36 * (k + 1) - .006, .92), WOOD.lerp(WOOD_HI, rnd.random()), .012)
    block(table, (-1.22, 1.20, .70), (1.22, 2.80, .84), WOOD, .012)
    for x in (-1.12, 1.12):
        for y in (1.28, 2.72):
            lathe(V((x, y, 0)), Z, ((0, .10), (.08, .10), (.12, .06), (.34, .09), (.52, .06), (.64, .10), (.72, .10)), WOOD_HI, None, 8, into=table)
    keep("Room_Table", table)
    light_mat("RM_flame", "ffc66a")
    candles = []
    for x, y, h in ((-1.16, 2.62, .20), (-1.05, 2.74, .12), (1.18, 2.66, .16)):
        lathe(V((x, y, .92)), Z, ((0, .075), (.012, .080), (.02, .03), (.03, .028), (h, .026)), lin("f1e4cc"), None, 9, into=candles)
        lathe(V((x, y, .92 + h + .008)), Z, ((0, .006), (.022, .017), (.05, .009), (.075, .001)), GLOW, None, 7, into=candles, mat="glow", tone=(1, 1), jitter=0, edge=0, bevel=0)
    keep("Room_Candles", candles)
    stand = []                                              # two tall candlesticks
    for x in (-3.0, 3.0):
        lathe(V((x, 4.9, 0)), Z, ((0, .24), (.04, .24), (.08, .05), (1.45, .035), (1.5, .15), (1.54, .16)), GOLD_, None, 10, into=stand)
        for a in (0, 2.1, 4.2):
            c = V((x + cos(a) * .10, 4.9 + sin(a) * .10, 1.54))
            lathe(c, Z, ((0, .032), (.20, .030)), lin("f1e4cc"), None, 8, into=stand)
            lathe(c + Z * .205, Z, ((0, .006), (.024, .019), (.055, .010), (.082, .001)), GLOW, None, 7, into=stand, mat="glow", tone=(1, 1), jitter=0, edge=0, bevel=0)
    keep("Room_Stands", stand)

    # What stands outside: a plate of sky with a moon or a low sun, and roofs in front of it.
    for name, (low, high, disc, dc) in dict(Day=("ffe9d2", "8fc4ea", None, None), Dusk=("ffb27a", "6f5fae", (1.3, 2.3, .55), "fff0c0"), Night=("5a63b0", "161a48", (1.05, 4.15, .52), "f6f0ff")).items():
        light_mat("RM_skylight", "ffffff")
        into = []
        grid = [[(V((x, BACK + 3, z)), -Y) for x in steps(-12, 12, 6)] for z in steps(-1, 8, 10)]
        sheet(grid, lambda p, a=lin(low), b=lin(high): a.lerp(b, clamp((p.z - .6) / 5)), None, .01, False, into=into, **{k: v for k, v in flat_.items() if k != "bevel"})
        if disc:
            x, z, r = disc
            fan([V((x + cos(a) * r, BACK + 2.9, z + sin(a) * r)) for a in steps(0, 2 * pi, 28)[:-1]], V((x, BACK + 2.9, z)), -Y, lin(dc), None, into=into)
        roofs = lin(dict(Day="b7a6c8", Dusk="7a4a78", Night="23234f")[name])
        for k in range(26):
            x, w, h = -11 + k * .88, rnd.uniform(.3, .5), rnd.uniform(1.2, 2.5)
            hull([V((x + sx * w, BACK + 2.7 + .1 * (k % 2), z)) for sx in (-1, 1) for z in (-1, h)] + [V((x + sx * w, BACK + 2.75 + .1 * (k % 2), z)) for sx in (-1, 1) for z in (-1, h)], roofs * rnd.uniform(.85, 1.1), None, into=into, **flat_)
            hull([V((x + sx * w * 1.25, BACK + 2.7 + .1 * (k % 2), h)) for sx in (-1, 1)] + [V((x, BACK + 2.75 + .1 * (k % 2), h + rnd.uniform(.5, 1.3))), V((x, BACK + 2.8, h))], roofs * .85, None, into=into, **flat_)
        o = keep(f"Sky_{name}", into)
        for i in range(len(o.data.materials)):
            o.data.materials[i] = tk._m["glow"]
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "Room.blend"), compress=True)
    print("ROOM", {o.name: len(o.data.polygons) for o in bpy.data.objects if o.type == "MESH"})


def sword():
    """The Greatsword out of the guard's own file: grip at the origin, blade up, flat side to the front."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(str(ROOT.parents[1] / "EchoGuard" / "EchoGuard.blend")) as (there, here):
        here.objects = ["Greatsword"]
    o = here.objects[0]
    bpy.context.scene.collection.objects.link(o)
    o.parent = None
    o.matrix_world = Matrix()
    xs, ys, zs = zip(*[v.co for v in o.data.vertices])
    c = V(((min(xs) + max(xs)) / 2, 0, (min(zs) + max(zs)) / 2))
    o.data.transform(Matrix.Rotation(radians(90), 4, "X") @ Matrix.Translation(-c))
    o.name = "Sword"
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "Sword.blend"), compress=True)
    print("SWORD z %.2f to %.2f" % (min(v.co.z for v in o.data.vertices), max(v.co.z for v in o.data.vertices)))


def roof():
    """A tower's top in the capital: battlements to the front, a slate cap behind to the right. He stands at the origin."""
    start("RF", "ffc56a", 5)
    rnd = random.Random(9)
    made = []
    slate, slate_lo = lin("4a5590"), lin("343a6c")
    for j, y in enumerate(steps(-2.2, 3.4, 7)[:-1]):
        x = -7.5 - (.5 if j % 2 else 0)
        while x < 7.5:
            w = rnd.uniform(.8, 1.3)
            block(made, (x + .01, y + .01, -.3), (x + w - .01, y + .79, rnd.uniform(-.01, .01)), STONE.lerp(STONE_LO, rnd.random()), .02)
            x += w
    for side in (-1,):                                     # battlements along the front, and a low wall behind him
        for k in range(10):
            x = -7.2 + k * 1.45
            for z0, z1 in ((-.3, .0), (.0, .32)):
                block(made, (x, -2.75, z0), (x + 1.43, -2.2, z1 - .01), STONE.lerp(STONE_LO, rnd.random()), .02)
            block(made, (x + .1, -2.80, .32), (x + .86, -2.15, .92), STONE.lerp(CREAM_, .15), .03)
            block(made, (x + .04, -2.86, .92), (x + .92, -2.09, 1.02), STONE.lerp(CREAM_, .35), .02)
    for k in range(16):
        block(made, (-7.4 + k * .93, 3.3, -.3), (-7.4 + k * .93 + .91, 3.75, .42 + rnd.uniform(-.03, .03)), STONE.lerp(STONE_LO, rnd.random()), .02)
    keep("Roof_Stone", made)
    cap = []
    c = V((4.6, 2.2, 0))
    lathe(c, Z, ((-.3, 1.7), (2.1, 1.62), (2.12, 1.78), (2.3, 1.80)), STONE.lerp(CREAM_, .1), None, 12, into=cap, smooth=False)
    for a in range(12):                                     # little windows, some still lit
        b = 2 * pi * a / 12 + pi / 12
        o = V((cos(b), sin(b), 0))
        t = V((-o.y, o.x, 0))
        m = c + o * 1.60 + Z * 1.1
        hull([m + t * x + Z * z + o * q for q in (0, .05) for x, z in ((-.17, -.35), (.17, -.35), (.17, .25), (0, .5), (-.17, .25))], lin("ffcf7a") if a in (7, 9) else lin("2a2448"), None, into=cap, bevel=0)
    rows = steps(0, 1, 9)
    for j, (u, v) in enumerate(zip(rows, rows[1:])):
        for a in range(18):
            b0, b1 = (2 * pi * (a + (.5 if j % 2 else 0) + q) / 18 for q in (.04, .96))
            r0, r1 = 2.05 * (1 - u) ** 1.12 + .10, 2.05 * (1 - v) ** 1.12 + .06
            z0, z1 = 2.3 + 4.6 * u - .06, 2.3 + 4.6 * v
            q = [c + V((cos(b0) * r0 * 1.04, sin(b0) * r0 * 1.04, z0)), c + V((cos(b1) * r0 * 1.04, sin(b1) * r0 * 1.04, z0)), c + V((cos(b1) * r1, sin(b1) * r1, z1)), c + V((cos(b0) * r1, sin(b0) * r1, z1))]
            m = sum(q, V()) / 4 - c
            m = V((m.x, m.y, 0)).normalized() * .08
            hull(q + [p - m for p in q], slate.lerp(slate_lo, rnd.random()), None, into=cap, bevel=0, tone=(.7, 1.2))
    tube([c + Z * 6.8, c + Z * 7.9], (.05, .012), GOLD_, None, n=6, into=cap, bevel=0)
    ball(c + Z * 7.0, .13, GOLD_HI, None, 9, into=cap)
    rows_ = [[(c + V((-.06 - 1.15 * t, .10 * sin(t * 6), 7.72 - .42 * u * (1 - .55 * t) - .12 * t - .05 * sin(t * 5))), -Y) for u in steps(0, 1, 3)] for t in steps(0, 1, 9)]
    sheet(rows_, RED, None, .01, False, into=cap, tone=(.8, 1.15), jitter=0)
    keep("Roof_Cap", cap)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "Roof.blend"), compress=True)
    print("ROOF", {o.name: len(o.data.polygons) for o in bpy.data.objects if o.type == "MESH"})


CREAM_ = lin("f4ecdd")
if __name__ == "__main__":
    room()
    roof()
    sword()
