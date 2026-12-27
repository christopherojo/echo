"""Before the last fight: what everybody remembers, and what was. After it: what may become of the crown. And the two endings."""
import numpy as np

import inkkit as ink
from drawing import finish
from inkkit import F
from journey import from_behind, middle, PLACES, shard, shine, stand
from plants import ball, flowers, tree
from memories import his_lantern, remembered_as, veil
from opening import blow, candles, chamber, country, kite_in, murder, on_map, spread_map, VALLEY
from scenes import absent, crown, faced, friend, GOLD, golden, guard, hood, king, lit, look, lost, put_on, scene, sheet, sky, slung, stick, thorns, turned, V, VIOLET, wield
from stagekit import bpy, lin, Matrix, toon


# ---- things of these pages ----------------------------------------------------------------------------------------------
def mask(s, at, turn=(0, 0, 0), size=1., half=0):
    """Your mask by itself, a hollow shell with slits and the crack. half: -1 or 1 for only one side of the crack."""
    line = [(0, .44), (.14, .44), (.24, .34), (.28, .18), (.28, .02), (.22, -.16), (.13, -.32), (0, -.42)]
    crack = [(.0, .44), (.05, .30), (-.02, .16), (.05, .04), (-.01, -.12), (.03, -.28), (0, -.42)]
    m = Matrix.Translation(V(at)) @ Matrix.Rotation(np.radians(turn[2]), 4, "Z") @ Matrix.Rotation(np.radians(turn[0]), 4, "X") @ Matrix.Rotation(np.radians(turn[1]), 4, "Y") @ Matrix.Scale(size, 4)
    out = []
    for side in ((half,) if half else (-1, 1)):
        data, n = bpy.data.meshes.new("Mask"), len(line)
        ys = [y for _, y in line]
        inner = [(np.interp(-y, [-c[1] for c in crack], [c[0] for c in crack]), y) for y in ys]
        rows = [[(i[0] + (side * abs(x) - i[0]) * t, -.20 * np.cos(np.pi / 2 * min(abs(i[0] + (side * abs(x) - i[0]) * t) / .30, 1)) * np.cos(np.pi / 2 * min(abs(y) / .52, 1)) ** .5, y) for t in np.linspace(0, 1, 6)] for (x, y), i in zip(line, inner)]
        verts = [v for r in rows for v in r]
        data.from_pydata(verts, [], [(a * 6 + b, a * 6 + b + 1, a * 6 + b + 7, a * 6 + b + 6) for a in range(n - 1) for b in range(5)])
        mat = bpy.data.materials.new("Mask")
        toon(mat, s.look, lin("f1ebe0"))
        data.materials.append(mat)
        o = s.link(bpy.data.objects.new("Mask", data))
        o.matrix_world = m
        eye = sheet(s, "Eye", "1a1018", [(side * x, -.212 * np.cos(np.pi / 2 * x / .30) - .012, z) for x, z in ((.06, .02), (.15, .07), (.225, .10), (.20, .0), (.12, -.05), (.07, -.04))])
        eye.matrix_world = m
        out += [o, eye]
    deep = lambda x, y: -.20 * np.cos(np.pi / 2 * abs(x) / .30) * np.cos(np.pi / 2 * min(abs(y) / .52, 1)) ** .5 - .010
    for (a, b), (c, d) in zip(crack, crack[1:]):
        w = (half or 1) * .013
        k = sheet(s, "Crack", "1a1018", [(a, deep(a, b), b), (a + w, deep(a + w, b), b), (c + w, deep(c + w, d), d), (c, deep(c, d), d)])
        k.matrix_world = m
        out.append(k)
    bpy.context.view_layer.update()
    return out


def web(s, points, r, seed=0):
    """Gold that has grown over something: a root with thorns, all of it shining."""
    return thorns(s, points, r, seed, "d9982c", "ffe08a")


# ---- LastWatch ----------------------------------------------------------------------------------------------------------
def you(s):
    return guard(s, sword=False).clip("Guard_Idle")


def unmasked(s):
    """The friend, without his pole; the hat, the grey hair and the lamp are enough."""
    k = friend(s, lantern=False)
    for o in k.meshes:
        if o.name.startswith("LK_SmallLamp"):
            o.hide_render = True                            # it would hang before his face
    return k


@scene("LastWatch", "remembered", "Room")
def remembered(p, s):
    """What the world believes: you stood behind him."""
    h = murder(p, s, you, remembered_as)
    p.glow(VIOLET, (h.spot("Head"), .12, .5), alpha=(.2, 1))
    p.drift("splinter", 40, "d7b6ff", .010, 5)
    veil(p, 11, .10)


@scene("LastWatch", "truly", "Room")
def truly(p, s):
    """The same moment as it was. First as one saw it in the beginning; then the hood is gone, and it is he."""
    h = murder(p, s, hood)
    p.glow("ffcf70", (h.spot("heart"), .04, .55))
    candles(p)
    s.clear()
    h = murder(p, s, unmasked, lambda a: ink.grade(a, expose=1.12, sat=1.1), when=(.34, .50))
    candles(p, (.34, .50))
    p.glow("ffc24a", (h.spot("heart"), .055, .9), (h.spot("heart"), .20, .50), when=(.30, .52))


@scene("LastWatch", "refused", "Room")
def refused(p, s):
    """Why. He is down on his knees with his hat before him; and the king, his hand up, has turned to the window."""
    p.eye(s, (-.25, -2.05, 2.25), (.10, 2.9, 1.02), 51)
    chamber(s, "Sky_Dusk", moon=1.3, fire=.7)
    s.without("Room_Table", "Room_Candles")
    s.lamp((-.9, .2, 2.4), "ffd0a0", 60, .3)
    s.lamp((1.4, 5.6, 3.2), "ffb080", 130, .4)
    k, c = king(s)
    k.at(1.20, 3.05, 0, yaw=-28).bow(4).nod(10, -8)          # his back to him, and the flat hand: no
    k.reach("_l", k.spot("chest") + V((-.66, -.50, .14)), (-.3, -.4, -1)).palm("_l", (0, -.1, 1), (-1, -.3, 0), own=False).fingers("_l", .04)
    k.reach("_r", k.spot("pelvis") + V((.18, .36, .22)), (.8, -.2, -.5)).fingers("_r", .6)
    put_on(k, c)
    f = friend(s, lantern=False).clip("KneelHold", share=.5).at(-1.15, 2.35, 0).look((1.1, 2.9, 0)).nod(-20)
    f.reach("_l", f.spot("chest") + f._axes() @ V((-.10, .62, .08)), (-.5, -.2, -1)).fingers("_l", .12)
    f.reach("_r", f.spot("chest") + f._axes() @ V((.16, .60, .02)), (.5, -.2, -1)).fingers("_r", .12)
    # The map lies between them: the valley, crossed out in red.
    from reign import on_paper, tide_of, weak_ring
    at = on_paper((.02, 2.95, .05), 1.)
    m = spread_map(s, 1).at(.02, 2.95, .05, size=1.0)
    violet = tide_of(s, 2.75, .55, at)
    x = [s.cast("Map").show(f"Map_X{i}").at(.02, 2.95, .05, size=1.0) for i in (1, 2)]
    p.back([k, c, f, m, *x, *violet], come=(0, 0, 1.05))
    p.people([m, *violet, *x], come=(0, 0, 1.05))
    p.painting(weak_ring(p, at), come=(0, 0, 1.05))
    p.people([k, c], lambda q: ink.grade(q, expose=1.02, contrast=1.08), come=(.025, 0, 1.04))
    p.people([f], lambda q: ink.grade(q, expose=1.08), come=(-.015, 0, 1.04))
    p.glow("ffcf70", (f.spot("heart"), .035, .8), (f.spot("heart"), .12, .30), alpha=(.3, 1), come=(-.015, 0, 1.04))


@scene("LastWatch", "strikes")
def strikes(p, s):
    """The stroke from the beginning, and now one sees who it was."""
    blow(p, s, unmasked, True)


DUSK = lambda q: ink.grade(q, expose=.62, sat=.9, contrast=1.2, tint="b896ff")


def one_point(p, s, step):
    """With the one point that stayed in his hand he makes the lost one again. 0 it draws him, 1 all is well, 2 he comes apart, 3 gone."""
    x, y = -8.2, -31.2
    z = s.ground(x, y)
    wide = step in (0, 3)
    p.eye(s, *(((x + .1, y + 4.7, z + 1.25), (x, y - .3, z + 1.10), 52) if wide else ((x + .2, y + 3.5, z + 1.36), (x + .35, y - .2, z + 1.32), 46)))
    lit(s, "Valley", 60, 26, (.80, 1.0, .75, .62)[step])
    s.without("LV_Glow", "LV_Kite")
    k = friend(s, lantern=False).clip("KneelHold", share=.5).at(x + .92, y - .05, z)
    k.look((x - .7, y + .30, 0)).nod(-24, 4)
    a = lost(s, *(("KiteMaker_LookPast",) if step == 2 else ())).at(x - (.02 if step == 1 else .55), y - .10, z)
    a.look((x + .9, y + .75, 0) if step < 2 else (x + .2, y + 3, 0)).nod(*((10,) if step < 2 else (-8, 10)))
    if step == 1:                                           # hand in hand
        a.reach("_l", V((x + .40, y + .16, z + 1.10)), (-.2, .3, -1)).fingers("_l", .35)
        k.reach("_l", k.spot("chest") + k._axes() @ V((-.10, .34, .10)), (-.5, -.2, -1)).fingers("_l", .4)
    elif step == 0:
        a.reach("_l", a.spot("pelvis") + a._axes() @ V((-.36, .22, .10)), (-.6, -.2, -1)).fingers("_l", .2)
    faced(s, a, ("calm", "glad", "fear", "calm")[step])
    # What he holds: the last of the light.
    hand = V((x + .36, y + .42, z + 1.05)) if step != 3 else V((x - .02, y + .32, z + 1.12))
    if step == 1:
        hand = V((x + .46, y + .20, z + 1.06))
    k.reach("_r", hand, (.5, -.2, -1)).fingers("_r", (.25, .45, .10, .05)[step])
    c = shard(s, 9, V((x + .30, y + .46, z + 1.25)), 1.7) if step == 0 else None
    p.back([k, a, *([c] if c else [])], (DUSK, lambda q: ink.grade(q, expose=1.04, sat=1.1, tint="ffeccc"), DUSK, lambda q: ink.grade(q, expose=.50, sat=.8, contrast=1.2, tint="a890ff"))[step], come=(0, 0, 1.04))
    pale = lambda q: ink.grade(q, expose=1.2, sat=.55, tint="ecd0ff")
    mid = a.spot("chest")
    if step == 0:
        a0, a1 = V((x + .30, y + .46, z + 1.25)), V((x - .55 + .44, y + .20, z + .12))
        ways = [a0.lerp(a1, t) + V((.22 * np.sin(np.pi * t), 0, -.35 * np.sin(np.pi * t))) for t in np.linspace(0, .94, 9)]
        for i in range(48):                                 # its light winds round where he stood, from the feet to the head
            t = i / 47
            ways.append(V((x - .55 + .44 * np.cos(14 * t) * (1 - .45 * t), y + .20 + .16 * np.sin(14 * t), z + .12 + 1.72 * t)))
        p.glow("ffd890", (mid, .26, .60), alpha=(0, 1), when=(.25, .7))
        p.people([a], lambda q: ink.grade(q, expose=1.10, sat=1.0, tint="ffeed8"), land=False, come=(0, 0, 1.03), when=(.45, .92), outer=1.6)
        p.trail(ways, GOLD, .0050, steps=5, when=(.12, .62), strength=.85)
        p.people([k], lambda q: ink.grade(q, expose=1.08, tint="f0dcff"), come=(.012, 0, 1.04))
        shine(p, [c], V((x + .30, y + .46, z + 1.25)), .09, .9)
    elif step == 1:
        p.glow("ffe2b0", (mid, .34, .42), alpha=(.4, 1))
        p.people([k], lambda q: ink.grade(q, expose=1.12, sat=1.05, tint="fff0dc"), come=(.012, 0, 1.03))
        p.people([a], lambda q: ink.grade(q, expose=1.12, sat=1.05, tint="fff0dc"), land=False, come=(-.012, 0, 1.03))
        p.drift("petal", 24, "ffd6e4", .010, 5, come=(-.03, .12, 1.08))
    elif step == 2:
        p.glow("9a4dff", (mid, .30, .85), alpha=(.2, 1))
        for i, (dx, dy, o, t) in enumerate(((-.17, .03, .50, .10), (.14, -.02, .50, .24), (-.32, .06, .30, .38), (.27, .05, .30, .50))):
            p.people([a], lambda q: ink.grade(q, expose=1.25, sat=.15, tint="b46cff"), land=False, come=(dx * .15, 0, 1.03), end=(dx * .62, dy * .6, 1.02), when=(t, t + .06), alpha=(o, o), outer=1.4)
        p.people([a], lambda q: ink.grade(q, expose=1.15, sat=.60, tint="e8ccff"), land=False, come=(0, 0, 1.03), alpha=(1, .55))
        p.people([k], lambda q: ink.grade(q, expose=1.02, tint="dcc4ff"), come=(.02, 0, 1.03))
        p.drift("splinter", 50, "e4c0ff", .013, 5, come=(0, 0, .9))
    else:
        for i in range(3):                                  # what is left of him flies apart in echoes
            p.people([a], lambda q: ink.grade(q, expose=1.3, sat=.05, tint="a860ff"), land=False, come=((-.03, .02, .0)[i], 0, 1.02), end=((-.16, .13, -.02)[i], (.08, .10, .22)[i], (1.10, 1.08, 1.16)[i]), alpha=(.75, 0), outer=1.2)
        p.painting(ink.rays(p.w, p.h, "c08cff", p.on(mid), range(0, 360, 18), .035, .60, .60, 3), add=True, come=(0, 0, 1.), alpha=(1, .1))
        p.glow("d8b0ff", (mid, .30, .9), alpha=(1, .15))
        p.people([k], lambda q: ink.grade(q, expose=.92, tint="cdb8ff"), come=(.012, 0, 1.03))
        for i, (n, size, end) in enumerate(((60, .020, 1.30), (90, .012, 1.16))):
            p.drift("splinter", n, "d7a6ff", size, 7 + i, come=(0, 0, .80))
    p.glow("ffcf70", (k.spot("heart"), .04, (.7, .8, .55, .30)[step]))


for i_, name_ in enumerate(("made", "well", "splits", "gone")):
    scene("LastWatch", name_, "Valley")(lambda p, s, i=i_: one_point(p, s, i))


@scene("LastWatch", "now", "Capital")
def now(p, s):
    """That is why he wants all of it. He holds out his hand; and the eight points you have won pull from you to his."""
    x, y = 0., -219.5
    z = s.ground(x, y)
    p.eye(s, (x + .5, y + 5.2, z + 1.42), (x, y, z + 1.50), 50)
    lit(s, "Capital", 40, 34, .85)
    s.without("OC_Crown")
    k = friend(s, lantern=False).at(x, y, z).look((x + .5, y + 6, 0)).nod(-6)
    w = s.cast("Sword")
    wield(k, w, V((x + .56, y + .42, z + 1.02)), (.45, .30, -.80), flat=(0, 1, 0), hands="r")
    at = V((x - .66, y + .50, z + 1.44))
    k.reach("_l", at - V((0, .05, .12)), (-.4, -.2, -1)).palm("_l", (-.3, 1, .1), (0, 0, 1)).fingers("_l", .3)
    c = shard(s, 9, at + V((0, 0, .26)), 2.2)
    s.lamp(k.spot("heart") + V((0, .7, .2)), "ffc870", 24, .1)
    p.back([k, w])
    p.glow("8f45ff", ((x, y - 1, z + 1.2), .34, .50), alpha=(.1, 1))
    p.people([k, w], come=(0, 0, 1.05))
    p.glow("ffc24a", (k.spot("heart"), .05, .85), (k.spot("heart"), .15, .40))
    p.people(from_behind(p, s, ((.10, .62), (.90, .61)), far=3.0), land=False, come=(0, -.02, 1.08))
    shine(p, [c], at + V((0, 0, .26)), .10, .8)
    eye, turn, wide = s.cam.matrix_world.translation.copy(), s.cam.matrix_world.to_3x3(), np.tan(s.cam.data.angle_x / 2)
    for side in (0, 1):                                     # four over each of you
        spots = [((u if side == 0 else 1 - u), v) for u, v in ((.07, .30), (.19, .20), (.28, .34), (.245, .56))]
        points = []
        for i, q in enumerate(spots):
            u, v = p.on(q)
            points.append(shard(s, 1 + i + 4 * side, eye + turn @ V(((u * 2 - 1) * wide * 2.6, (1 - v * 2) * wide * 2.6 * p.h / p.w, -2.6)), 1.15, (-14, 8, 16, -8)[i]))
        lean = .05 if side == 0 else -.05
        p.glow(GOLD, *((q, .06, .55) for q in spots), come=(-lean * .6, -.01, 1.), alpha=(.3, 1))
        p.people(points, golden, land=False, come=(-lean, -.02, 1.02), end=(lean * .3, 0, 1.), outer=1.5)


# ---- LastChoice: he has gone out; what is to become of the crown? -------------------------------------------------------
TREE = V((-12.3, -231.6, 0))


@scene("LastChoice", "out", "Capital")
def gone_out(p, s):
    """His hat, his lantern without a light, and over them, whole again, the crown."""
    x, y = 0., -219.5
    z = s.ground(x, y)
    p.eye(s, (x + .1, y + 4.8, z + 1.15), (x, y, z + .62), 62)
    lit(s, "Capital", 60, 30, .72)
    s.without("OC_Crown")
    lamp = his_lantern(s, (x + 1.75, y - .1, z + .50), 1.6, out=True)
    hat = s.cast("Keeper").clip("Idle").show("LK_KindHat").at(0, 0, 0, tip=14)
    top = middle(next(o for o in hat.meshes if o.name.startswith("LK_KindHat")))
    hat.at(*(V((x - 1.75, y - .1, z + .24)) - top), tip=14)
    c = crown(s).at(x, y + .2, z + .58, size=2.4, tip=10)
    dark = lambda a: ink.grade(a, expose=.70, sat=.85, contrast=1.15, tint="cdbcff")
    p.back([lamp, hat, c], dark, come=(0, 0, 1.04))
    p.painting(ink.rays(p.w, p.h, "ffd060", p.on((x, y + .2, z + .82)), range(0, 360, 15), .030, .55, .55, 2), add=True, come=(0, -.05, 1.), alpha=(.1, 1))
    p.people([hat, lamp], lambda a: ink.grade(a, expose=.92, tint="ddd0ff"), come=(.006, 0, 1.03))
    p.glow("ffcf60", ((x, y + .2, z + .82), .20, .75), alpha=(.2, 1), come=(0, -.12, 1.))
    p.people([c], golden, come=(0, -.12, 1.0))
    p.drift("splinter", 40, "ffe0a0", .007, 6, come=(0, -.14, 1.05))


@scene("LastChoice", "keep", "Capital")
def keep(p, s):
    """On the throne: gold grips everything and everybody, and they stand for ever in the same day."""
    x, y, z = 13.5, -231.95, 2.86
    p.eye(s, (x + .1, y + 7.4, z + 1.75), (x, y, z + 1.62), 52)
    lit(s, "Capital", 40, 40, 1.0)
    s.without("OC_Crown")
    c = crown(s).at(x, y + .15, z + 1.42, size=3.0, tip=8)
    folk, roots = [], []
    for i, (who, clip, dx, dy) in enumerate((("Baker", "Baker_Give", -1.75, 2.2), ("Washer", "Washer_HangUp", 1.70, 2.2), ("Gold", "Watch", -2.45, .7), ("Miller", "Miller_Rest", 2.75, .9))):
        f = s.cast(who, ghost="e8b04a").clip(clip, share=.5).at(x + dx, y + dy, z).look((x + dx * .7, y + 6, 0))
        folk.append(f)
        a0 = 1.4 * i
        roots += web(s, [(x + dx + np.cos(a) * r, y + dy + np.sin(a) * r, z + h) for a, r, h in zip(np.linspace(a0, a0 + 5.6, 8), (.85, .50, .36, .34, .32, .30, .28, .26), (.0, .15, .38, .60, .82, 1.0, 1.16, 1.28))], .055, 10 + i)
    for i, (dx, dy) in enumerate(((-3.0, 3.8), (-1.0, 4.8), (.9, 4.9), (2.9, 3.9), (-3.6, 1.6), (3.7, 1.4))):
        roots += web(s, [(x + dx * .10, y + .5, z + 1.2), (x + dx * .28, y + .5 + dy * .25, z + .75), (x + dx * .6, y + .5 + dy * .5, z + .55), (x + dx, y + dy, z + .10), (x + dx * 1.15, y + dy * 1.2, z - .1)], .15, 30 + i)
    p.back([c, *folk, *roots], BRIGHT, come=(0, 0, 1.03))
    p.people(folk, lambda a: ink.grade(a, expose=1.0, sat=1.1, tint="ffe0a0"), come=(0, 0, 1.02))
    p.people(roots, golden, come=(0, 0, 1.03), when=(.10, .60), outer=1.2, inner=.4)
    p.glow(GOLD, ((x, y, z + 1.8), .30, .6), alpha=(.2, 1))
    p.people([c], golden, come=(0, 0, 1.03))


@scene("LastChoice", "give", "Capital")
def give(p, s):
    """In the earth under the young tree: the violet comes off everybody as petals, and it grows green."""
    x, y = TREE.x, TREE.y
    z = s.ground(x + .4, y + 2.4)
    p.eye(s, (x + .2, y + 8.4, z + 1.85), (x, y, z + 1.38), 52)
    lit(s, "Capital", 40, 40, 1.05)
    s.without("OC_Crown", "OC_Root", "OC_IsleRoots")
    a, b = x + .05, y + 2.9
    soil = [ball(s, (a + i, b + j, z - .02), (r, r * .8, r * .30), q, rough=.10, seed=n) for n, (i, j, r, q) in enumerate(((0, .0, .80, "5a4034"), (-.62, .10, .42, "664a3b"), (.66, .05, .40, "4d362d")))]
    c = crown(s).at(a, b + .05, z + .16, size=2.4, tip=12, lean=6)
    young = tree(s, x, y + .6, 4.3, 5, ("5fae4e", "86cc58", "a9dc6c"), z=z)
    green = flowers(s, x - 1.7, y + 3.4, 1.4, .7, 26, 3) + flowers(s, x + 1.8, y + 3.4, 1.4, .7, 26, 4) + [ball(s, (x + i, y + j, z - .05), (r, r * .7, r * .22), q, rough=.10, seed=20 + n) for n, (i, j, r, q) in enumerate(((-2.6, 2.4, 1.3, "6fb04e"), (2.6, 2.5, 1.3, "62a548"), (-1.5, 1.2, 1.2, "7cbc58"), (1.5, 1.1, 1.2, "6fb04e"), (0, 4.4, 1.6, "7cbc58")))]
    folk = [faced(s, lost(s, "KiteMaker_LookUp").at(x - 1.65, y + 2.5, z + .02).look((x + .3, y + 6.5, 0)), "calm"), s.cast("Washer").clip("Washer_Rest", share=.5).at(x + 1.75, y + 2.4, z).look((x, y + 7, 0))]
    p.back([*soil, c, *young, *green, *folk], lambda q: ink.grade(np.clip(q * np.array([.96, 1.12, .92], F), 0, 1), sat=1.15, contrast=1.08), come=(0, 0, 1.03))
    p.people(young, come=(0, 0, 1.03))
    p.people(folk, lambda q: ink.grade(q, expose=1.15, sat=.8, tint="e8d4ff"), come=(0, 0, 1.03), alpha=(1, .80))
    p.people(green, come=(0, -.01, 1.03), when=(.15, .60), outer=1.)
    p.people([*soil, c], lambda q: ink.grade(q, sat=1.1, expose=1.12), come=(0, 0, 1.03))
    p.glow(GOLD, ((a, b, z + .4), .12, .45), alpha=(1, .5))
    p.glow("eaffb8", ((x, y, z + 3.2), .36, .42), alpha=(.1, 1))
    p.drift("petal", 46, "a77cf0", .017, 5, come=(-.03, -.20, 1.05))
    p.drift("petal", 34, "ffc6de", .013, 8, come=(.03, -.14, 1.05))


# ---- EndHoldOn: the kingdom is bound to remember itself -----------------------------------------------------------------
BRIGHT = lambda a: ink.grade(np.clip(a * np.array([1.0, 1.08, .95], F), 0, 1), sat=1.25, contrast=1.12, expose=.94, tint="fff4dc")


@scene("EndHoldOn", "crowned", "Capital")
def crowned(p, s):
    """All hands on the crown, and out of the throne the gold comes for the hands."""
    x, y, z = 13.5, -231.95, 2.86
    p.eye(s, (x - .1, y + 4.6, z + 1.75), (x, y, z + 1.28), 52)
    lit(s, "Capital", 40, 40, 1.0)
    s.without("OC_Crown")
    c = crown(s).at(x, y + .80, z + 1.08, yaw=20, size=3.0, tip=10)
    them, bonds, roots = [], [], []
    for i, k in enumerate((-1, 1)):
        mine = []
        f = guard(s, bool(i), sword=False).clip("Guard_Idle").at(x + .88 * k, y + .85, z)
        f.look((x, y + 1.3, 0)).bow(10).nod(10)
        near, far = ("_r", "_l") if k < 0 else ("_l", "_r")
        f.reach(near, V((x + .40 * k, y + 1.02, z + 1.34)), (0, -.3, -1)).fingers(near, .35)
        f.reach(far, V((x + .36 * k, y + .55, z + 1.24)), (0, -.3, -1)).fingers(far, .35)
        them.append(slung(s, f))
        for j in range(3):                                  # round the body, up to the shoulders
            a0 = 2.1 * j + i
            mine += web(s, [(x + .88 * k + np.cos(a) * r, y + .85 + np.sin(a) * r, z + h) for a, r, h in zip(np.linspace(a0, a0 + 4.6, 7), (1.1, .60, .40, .36, .34, .32, .30), (-.1, .16, .34, .52, .70, .86 + .08 * j, .98 + .1 * j))], .055, 20 + 5 * i + j)
        mine += web(s, [(x + .10 * k, y + .55, z + .9), (x + .42 * k, y + 1.05, z + 1.10), (x + .56 * k, y + 1.0, z + 1.16), (x + .70 * k, y + 1.02, z + 1.24), (x + .84 * k, y + 1.12, z + 1.36)], .055, 40 + i)
        bonds.append(mine)
    for i, (dx, dy) in enumerate(((-2.2, 3.0), (-.7, 3.6), (.9, 3.5), (2.3, 2.9))):
        roots += web(s, [(x + dx * .1, y + .4, z + .8), (x + dx * .3, y + 1.0, z + .55), (x + dx * .7, y + dy * .7, z + .42), (x + dx, y + dy, z + .05)], .13, 50 + i)
    away = [*them, *bonds[0], *bonds[1]]                    # each of you may be the only one: then the other's half is left out
    p.back([c, *roots], BRIGHT, without=away)
    for i in (0, 1):
        there = absent([them[1 - i], *bonds[1 - i]])
        p.shade([them[i], *bonds[i]], [c, *roots], only=i + 1)
        there()
        p.people([them[i]], come=(0, 0, 1.04), only=i + 1)
    p.people([c], golden, come=(0, 0, 1.04))
    p.people(roots, golden, when=(.25, .80), come=(0, 0, 1.04), outer=1.1, inner=.4)
    for i in (0, 1):
        p.people(bonds[i], golden, when=(.25, .80), come=(0, 0, 1.04), outer=1.1, inner=.4, only=i + 1)
    p.glow(GOLD, ((x, y + .8, z + 1.5), .24, .5), alpha=(.2, 1))


@scene("EndHoldOn", "back", "Valley")
def back_again(p, s):
    """The lost one is there again, as if nothing had been. Only the feet do not come free."""
    x, y = -8.2, -31.2
    z = s.ground(x, y)
    p.eye(s, (x + .1, y + 4.0, z + 1.30), (x, y, z + 1.16), 50)
    lit(s, "Valley", -28, 32, 1.1)
    s.without("LV_Glow")
    t = lost(s).at(x - .62, y - .05, z).look((x + .3, y + 2.6, 0), 4)
    goal = V((x + .0, y + .26, z + 1.12))
    t.reach("_r", goal - V((.07, 0, .02)), (.3, 0, -1)).fingers("_r", .4)
    faced(s, t, "glad")
    g = guard(s, sword=False).clip("Guard_Idle").at(x + .62, y - .02, z).look((x - .5, y + .9, 0))
    g.reach("_l", goal + V((.05, 0, 0)), (-.4, 0, -1)).fingers("_l", .4)
    b = guard(s, True, sword=False).clip("Guard_Idle").at(x + 1.62, y - .55, z).look((x - .4, y + 1.0, 0))
    lone = guard(s, True, sword=False).clip("Guard_Idle").at(x + .62, y - .02, z).look((x - .5, y + .9, 0))
    lone.reach("_l", goal + V((.05, 0, 0)), (-.4, 0, -1)).fingers("_l", .4)
    who = [slung(s, f) for f in (g, b, lone)]               # the first, the second beside him; or the second in his place
    p.back([t], BRIGHT, without=who)
    for f, only in zip(who, (1, 3, 5)):
        there = absent([o for o in who if o is not f])
        p.shade([f], [t], only=only)
        p.people([f], lambda a: ink.grade(a, sat=1.1, expose=1.05, tint="fff0d0"), come=(.01, 0, 1.03), only=only)
        there()
    p.people([t], lambda a: ink.grade(a, sat=1.1, expose=1.08, tint="fff0d0"), come=(0, 0, 1.04))
    p.glow("ffe9b0", (t.spot("head"), .12, .40), alpha=(0, 1))
    hold = [o for k in range(4) for o in web(s, [(x - .62 + np.cos(a) * r, y - .05 + np.sin(a) * r, z + h) for a, r, h in zip(np.linspace(1.6 * k, 1.6 * k + 4.6, 7), (1.3, .70, .38, .31, .29, .27, .25), (-.05, .12, .24, .42, .58, .74 + .05 * k, .86 + .07 * k))], .05, k)]
    p.people(hold, golden, when=(.45, .95), come=(0, 0, 1.04), outer=1., inner=.3)


def loaf(s, at, size=1.):
    """The bread. Always this one: a long loaf with three cuts in its crust."""
    at = V(at)
    long, wide, high = .27 * size, .098 * size, .092 * size
    top = lambda x, y: high * max(0., 1 - (x / long) ** 2 - (y / wide) ** 2) ** .5
    out = [ball(s, at, (long, wide, high), "c4853f", rough=.015, seed=3, detail=3), ball(s, at - V((0, 0, .022 * size)), (long * .985, wide * 1.03, high * .80), "96602e", detail=3)]
    for k in (-1, 0, 1):                                    # the cuts run aslant, and one sees the pale crumb in them
        cut = [(k * .125 * size + .055 * size * t, .070 * size * t) for t in np.linspace(-1, 1, 9)]
        for r, colour, up in ((.026, "e0a860", .000), (.015, "fbeecb", .012)):
            out.append(stick(s, [at + V((x, y, top(x, y) + (up - .006) * size)) for x, y in cut], r * size, colour, r1=r * .6 * size))
    return out


def again(p, s, k):
    """The same loaf from the same hands into the same hands, large in the middle. Only the light changes, and what binds them grows."""
    x, y = -23.5, -108.0
    z = s.ground(x, y)
    p.eye(s, (x - .1, y + 2.20, z + 1.66), (x, y, z + 1.18), 46)
    lit(s, "Valley", (62, 8, -66)[k], (26, 60, 16)[k], (1.0, 1.2, .95)[k])
    a = s.cast("Baker").clip("Baker_Give", share=.5).at(x + .66, y - .06, z).look((x - .9, y + .4, 0))
    b = s.cast("Miller").clip("Miller_Rest", share=.3).at(x - .72, y - .06, z).look((x + .9, y + .5, 0))
    at = V((x, y + .30, z + 1.12))
    for f, q in ((a, 1), (b, -1)):
        for side, d in (("_r", .09 * q), ("_l", -.09 * q)):
            f.reach(side, at + V(((.24 if q > 0 else .16) * q, d, -.07)), (.3 if side == "_r" else -.3, -.2, -1)).palm(side, (-q, 0, .15), (0, 0, 1), own=False).fingers(side, .25)
    bread = loaf(s, at + V((0, 0, .02)), 1.15)
    roots = []
    if k:
        for i in range((2, 4)[k - 1]):
            for q in (1, -1):                               # from hand to hand, round the loaf and the wrists
                roots += web(s, [at + V((q * .55, .10 * (-1) ** i, -.42 + .1 * i)), at + V((q * .40, .14 * (-1) ** i, -.12)), at + V((q * .27, .02, .03 + .02 * i)), at + V((q * .15, -.13 * (-1) ** i, .05)), at + V((-q * .10, .08 * (-1) ** i, .10))], (.018, .030)[k - 1], 10 * i + q + 5)
    if k == 2:
        for u in (x + .66, x - .72):
            roots += [o for i in range(3) for o in web(s, [(u + np.cos(w) * r, y - .06 + np.sin(w) * r, z + h) for w, r, h in zip(np.linspace(2 * i, 2 * i + 4.4, 6), (.60, .36, .31, .29, .27, .25), (.3, .55, .75, .95, 1.12, 1.26 + .06 * i))], .045, 60 + i)]
    tone = (lambda q: ink.grade(q, sat=1.1, contrast=1.08, expose=.98, tint="ffdcc8"), lambda q: ink.grade(q, sat=1.2, contrast=1.1, expose=1.10, tint="fffbe8"), lambda q: ink.grade(q, expose=.80, sat=1.15, contrast=1.15, tint="ff9c70"))[k]
    p.back([a, b, *bread, *roots], tone, come=(0, 0, 1.))
    p.people([a, b], tone)
    p.people(bread, tone, land=False)
    if roots:
        p.people(roots, golden, land=False, outer=1., inner=.3, come=(0, 0, 1.), when=(.2, .8))
    p.glow("ffe0a0", (at, .24, (.12, .22, .40)[k]))


for k_ in range(3):
    scene("EndHoldOn", f"again{k_ + 1}", "Valley")(lambda p, s, k=k_: again(p, s, k))


@scene("EndHoldOn", "bound")
def bound(p, s):
    p.eye(s, (.0, -14.6, 9.6), (0, -.3, -.6), 60)
    s.air("ffe2b8", .85)
    s.sun(2.6, "ffdf9c", -50, 42)
    m = country(s, 0, crossed=False)
    m.show(*(o.name for o in m.meshes if not o.hide_render), "Map_Valley")
    home = on_map("Capital", high=.03)
    names = [n for n in PLACES if n != "Capital"]
    roots = []
    arch = lambda a, b, h: [a.lerp(b, t) + V((0, 0, h * 4 * t * (1 - t))) for t in np.linspace(0, 1, 7)]
    for i, n in enumerate(names):
        roots += web(s, arch(home, on_map(n), .9), .085, i)
    ring_ = sorted(names, key=lambda n: np.arctan2(PLACES[n][1], PLACES[n][0]))
    for i, n in enumerate(ring_):
        roots += web(s, arch(on_map(n), on_map(ring_[(i + 1) % len(ring_)]), .55), .06, 20 + i)
    c = crown(s).at(home.x, home.y, 2.9, size=4.6)
    p.painting(ink.over(sky(p, "fff0c0", "e8b45c", "fff8e0", .7, .42, 6), finish(s.shoot(p.w, p.h, only=[m]), outer=1.5 * p.fine, inner=.8 * p.fine)), come=(0, 0, 1.04))
    p.people(roots, land=False, when=(.05, .55), come=(0, 0, 1.04), outer=1., inner=.3, after=golden)
    p.glow("ffd98a", (home + V((0, 0, 3)), .26, .55), alpha=(.4, 1))
    p.people([c], land=False, after=golden, come=(0, 0, 1.04))
    s.look = look(edge=1., rim="ffe9a0")
    who = from_behind(p, s, ((.12, .60), (.88, .60)), far=3.3, sword=False)
    for i, g in enumerate(who):
        g.paint(tint=("e2ab4a", .55))
        at = g.root.matrix_world.translation
        roots_ = [o for k in range(4) for o in web(s, [at + V((np.cos(a) * .62, np.sin(a) * .5, h)) for a, h in zip(np.linspace(k * 1.6, k * 1.6 + 3.0, 6), np.linspace(-.1, .9 + .22 * k, 6))], .045, 40 + 10 * i + k)]
        p.people([g, *roots_], land=False, come=((-.02, .02)[i], -.01, 1.05), outer=1.8, only=i + 1)


# ---- EndLetGo: the land becomes its own again ---------------------------------------------------------------------------
def keel(f, x, y, z):
    """Down on both knees."""
    from years import wake_hold
    return wake_hold(f).at(x, y, z)


@scene("EndLetGo", "laid", "Capital")
def laid(p, s):
    """Under the young tree they give the crown to the earth, with their hands."""
    x, y = TREE.x + .1, TREE.y + 3.0
    z = s.ground(x, y)
    p.eye(s, (x + .3, y + 4.6, z + 1.35), (x, y - 1.2, z + 1.16), 54)
    lit(s, "Capital", 40, 40, 1.0)
    s.without("OC_Crown", "OC_IsleRoots")
    young = tree(s, TREE.x, TREE.y + .6, 3.6, 5, ("5fae4e", "86cc58", "a9dc6c"), z=z)
    soil = [ball(s, (x + i, y + j, z - .02), (r, r * .8, r * .32), q, rough=.10, seed=n) for n, (i, j, r, q) in enumerate(((0, .0, .72, "5a4034"), (-.58, .15, .34, "664a3b"), (.58, .12, .34, "664a3b"), (.1, .42, .34, "4d362d")))]
    c = crown(s).at(x, y, z + .20, tip=10, size=2.1)
    them = []
    for i, k in enumerate((-1, 1)):
        f = keel(guard(s, bool(i), sword=False), x + .76 * k, y - .10, z).look((x, y + .55, 0))
        f.nod(-4)
        near, far = ("_r", "_l") if k < 0 else ("_l", "_r")
        f.reach(near, V((x + .46 * k, y + .26, z + .26)), (0, -.3, -1)).fingers(near, .2)
        f.reach(far, V((x + .40 * k, y - .10, z + .30)), (0, -.3, -1)).fingers(far, .2)
        them.append(slung(s, f))
    p.back([c, *soil, *young], without=them)
    for i in (0, 1):
        there = absent([them[1 - i]])
        p.shade([them[i]], [c, *soil, *young], only=i + 1)
        there()
    p.people(young, come=(0, 0, 1.03))
    for i in (0, 1):
        p.people([them[i]], come=(0, 0, 1.04), only=i + 1)
    p.people([*soil, c], lambda a: ink.grade(a, sat=1.1, expose=1.06), come=(0, 0, 1.04))
    p.glow(GOLD, ((x, y, z + .4), .16, .6), alpha=(1, .6))
    p.drift("petal", 22, "ffd6e8", .008, 3)


@scene("EndLetGo", "dark", "Capital")
def dark(p, s):
    x, y = TREE.x + .1, TREE.y + 3.0
    z = s.ground(x, y)
    p.eye(s, (x + .7, y + 2.3, z + 1.05), (x, y - .2, z + .30), 46)
    lit(s, "Capital", 50, 34, .75)
    s.without("OC_Crown")
    soil = [ball(s, (x + a, y + b, z - .02), (r, r * .9, r * .34), c, rough=.10, seed=i) for i, (a, b, r, c) in enumerate(((0, .05, .52, "5a4034"), (-.42, .10, .30, "664a3b"), (.45, .0, .28, "664a3b"), (.12, .30, .30, "4d362d")))]
    c = crown(s).at(x, y, z + .13, tip=8, lean=5, size=1.7)
    ways = [((x - .3, y - .1, z + .1), (x - .8, y - .1, z + .42), (x - 1.4, y - .5, z + .30), (x - 2.1, y - .8, z + .1)), ((x + .3, y - .1, z + .1), (x + .8, y - .3, z + .50), (x + 1.4, y - .7, z + .35), (x + 2.2, y - 1.1, z + .1)), ((x, y - .3, z + .1), (x - .2, y - .9, z + .55), (x + .3, y - 1.6, z + .6), (x + .1, y - 2.4, z + .2))]
    alive = [o for i, w in enumerate(ways) for o in thorns(s, w, .10, i)]
    dead = [o for i, w in enumerate(ways) for o in thorns(s, w, .10, i, "8d8478", "a49a8c")]
    p.back([*soil, c, *dead])
    p.people([*soil], come=(0, 0, 1.04))
    p.people(dead, come=(0, 0, 1.04))
    p.people(alive, come=(0, 0, 1.04), alpha=(1, 0))
    p.people([c], come=(0, 0, 1.04), after=lambda a: ink.grade(a, sat=.35, expose=.95))
    p.people([c], come=(0, 0, 1.04), after=golden, alpha=(1, 0))
    p.glow(GOLD, ((x, y, z + .3), .30, .8), alpha=(1, 0))
    p.glow("9a4dff", ((x - 1.2, y - .4, z + .3), .20, .4), ((x + 1.3, y - .6, z + .3), .20, .4), alpha=(1, 0))
    p.people(flowers(s, x - .66, y + .20, .20, .16, 7, 4, (.16, .30), z=z) + flowers(s, x + .68, y + .12, .20, .16, 7, 9, (.16, .30), z=z), when=(.72, .98), land=False, come=(0, .03, 1.04))


@scene("EndLetGo", "goes", "Valley")
def goes(p, s):
    x, y = -3.0, -35.5
    p.eye(s, (x - 1.1, y + 4.3, 13.35), (x + .5, y - .6, 13.72), 52)
    lit(s, "Valley", 60, 30, 1.1)
    s.without("LV_Kite")
    t = lost(s).at(x + .1, y - .15, 12.05)
    t.look((x - 1.5, y + 6, 0), -8).nod(-6, 0, 5)
    t.reach("_l", V((x - .52, y + .10, 13.75)), (-.7, -.2, -1)).fingers("_l", .1)
    faced(s, t, "glad")
    kite = kite_in(s, (x + 2.3, y - 1.8, 15.5), .62)
    warm = lambda a: ink.grade(np.clip(a * np.array([1.0, 1.05, .98], F), 0, 1), sat=1.15, contrast=1.08, tint="ffeede")
    p.back([t], warm)
    p.people([t], lambda a: ink.grade(a, expose=1.08, tint="fff0f0"), come=(0, 0, 1.03), alpha=(1, .62))
    p.people(kite, come=(-.03, .10, .96), outer=1.3)
    p.glow("fff0d8", ((x + .1, y - .3, 13.0), .14, .35), alpha=(.2, 1))
    p.drift("petal", 70, "ffb8d0", .016, 5, come=(-.10, .16, 1.05))
    p.drift("petal", 50, "ffe2ea", .010, 8, come=(-.05, .10, 1.05))


@scene("EndLetGo", "rest", "Front")
def rest(p, s):
    x, y = -14., -294.
    z = s.ground(x, y)
    p.eye(s, (x + 2.2, y + 6.9, z + 2.05), (x + .1, y, z + 1.0), 48)
    lit(s, "Front", 60, 30, 1.05)
    men = []
    for i, (who, dx, dy, tint, share) in enumerate((("Tide", 1.5, .4, "7fa8e8", .5), ("Gold", .1, .9, "ffc870", .5), ("Tide", -1.5, -.2, "7fa8e8", .2), ("Gold", 2.8, -1.0, "ffc870", .8), ("Gold", -2.9, .5, "ffc870", .3))):
        f = stand(s, s.cast(who, ghost=tint).clip("Watch", share=share), x + dx, y + dy)
        f.look((x + 2.2 + dx, y + 7, 0), (30, -24, 10, -30, 26)[i]).nod(24)
        f.hide("Spear")                                     # nobody holds one any more: the hands are open and hang down
        for side, k in (("_r", 1), ("_l", -1)):
            if side == "_r" or who == "Gold":
                f.reach(side, f.spot("upperarm" + side) + f._axes() @ V((.10 * k, .10, -.52)), (.3 * k, -.6, -1)).fingers(side, .12)
        men.append(f)
    down = []
    for i, (a, b, c, d) in enumerate(((-.75, 2.0, 1.25, 1.45), (1.05, 2.15, -.85, 1.35), (1.75, 1.35, 3.4, .55), (-3.2, 1.45, -1.40, .85))):
        e, g = V((x + a, y + b, s.ground(x + a, y + b) + .07)), V((x + c, y + d, s.ground(x + c, y + d) + .09 + .05 * (i == 1)))
        n = (g - e).normalized()
        down += [stick(s, [e, g], .030, "8a5a3c"), stick(s, [g - n * .02, g + n * .10, g + n * .34], .062, "dfe4ee", r1=.004), stick(s, [g - n * .06, g + n * .02], .045, ("6f8fd8", "e2ab4a")[i % 2])]
    grown = [o for i, (a, b) in enumerate(((-.3, 2.0), (.8, 1.6), (2.6, 1.2), (-2.3, 1.3))) for o in flowers(s, x + a, y + b, .55, .30, 9, 30 + i, (.14, .30))]
    p.back([*men, *down], sky=sky(p, "ffe6d0", "8fa8e6", "fff4ec", .8, .7, 9))
    p.people(men, come=(0, 0, 1.03), alpha=(1, .55))
    p.people(down, come=(0, 0, 1.03), outer=1.3)
    p.people(grown, come=(0, 0, 1.03), when=(.35, .9), outer=.9)
    for i, f in enumerate(men):
        p.glow("fff0d8", (f.root.matrix_world.translation + V((0, 0, 1.2)), .06, .22), alpha=(0, 1))
    p.drift("petal", 60, "ffd08a", .013, 5, come=(-.10, .14, 1.05))
    p.drift("petal", 60, "a8c8ff", .013, 11, come=(-.08, .16, 1.05))


RUIN = ("LV_Arch2", "LV_Arch3", "LV_Arch4", "LV_Arch5", "LV_Arch6", "LV_Kite")


def years(p, s, k):
    """The frame in which the valley was lost, in the first year, and again and again: violet, then green, then a wood over the old stones."""
    p.eye(s, *VALLEY)
    lit(s, "Valley", 60, 40, (.75, 1.05, 1.15)[k], (.85, 1., 1.)[k])
    s.without("LV_Glow", *RUIN, *(("LV_Bell",) if k == 2 else ()))
    ways = [((9, -47, 4), (6.5, -44, 13), (1.5, -41, 16.5), (-3.5, -37, 13.2), (-7, -34.6, 13)), ((13, -40, 6), (11.5, -36, 14), (6.5, -31, 16.6), (1.5, -27, 14), (-.5, -26, 13)), ((-15, -36, 11), (-13.5, -34, 15.5), (-10.6, -32, 16.4), (-8.6, -30, 13.4), (-7.6, -29, 13))]
    roots = [o for i, w in enumerate(ways[:3 - k]) for o in thorns(s, w, .6, i, ("766c80", "8d8478")[k], ("8f86a0", "a49a8c")[k])] if k < 2 else []
    q = np.random.default_rng(5)
    green = []
    if k:
        spots = [(-9.8, -31), (-3.2, -33.5), (4.6, -36), (.2, -39), (8.8, -33), (-6.2, -38.5), (-12.6, -27.5), (2.4, -29.6)][:(4, 8)[k - 1]]
        for i, (a, b) in enumerate(spots):
            green += tree(s, a, b, (1.6, 6.4)[k - 1] * q.uniform(.8, 1.15), i, z=12.0)
        for i in range((16, 40)[k - 1]):
            a, b = q.uniform(-13, 9), q.uniform(-42, -25)
            green.append(ball(s, (a, b, 12.05), (q.uniform(.4, 1.0) * (.7, 1.2)[k - 1], q.uniform(.4, .9), q.uniform(.35, .80)), ("5c9c4c", "78b356", "4a8650")[i % 3], detail=2, rough=.14, seed=i))
    tone = (lambda a: ink.grade(a, expose=.66, sat=.8, contrast=1.2, tint="b48cff"),
            lambda a: ink.grade(np.clip(a * np.array([.95, 1.14, .92], F), 0, 1), expose=.98, sat=1.1, contrast=1.1),
            lambda a: ink.grade(np.clip(a * np.array([.88, 1.20, .84], F), 0, 1), expose=1.0, sat=1.35, contrast=1.12))[k]
    p.back(roots + green, tone, come=(0, 0, 1.))
    if roots:
        p.people(roots)
    if green:
        p.people(green, outer=1.)
    if k == 0:
        p.glow("c9b4f0", ((-3, -40, 14), .26, .22))
    p.drift(*((("splinter", 26, "c9a0ff"), ("petal", 20, "fff0f4"), ("petal", 34, "ffc6da"))[k]), .012, 4 + k)


for k_ in range(3):
    scene("EndLetGo", f"year{k_ + 1}", "Valley")(lambda p, s, k=k_: years(p, s, k))


def hare(s, x, y, size=1., turn=0.):
    """A small brown hare that sits up; a real one."""
    z, fur, pale = s.ground(x, y), "a0764f", "e8d6bc"
    before = len(s.mine)
    B = lambda a, b, c, size_, colour, lean=0.: ball(s, (a, b, c), size_, colour, lean, detail=3)
    B(.0, .0, .17, (.17, .13, .17), fur, 12), B(.10, .0, .30, (.10, .095, .15), fur, 14), B(.13, -.0, .24, (.07, .07, .11), pale, 10)
    B(.17, .0, .47, (.095, .072, .075), fur, 10), B(.24, .0, .455, (.045, .045, .038), pale)
    B(-.17, 0, .13, .05, "f4ece0"), B(-.02, -.10, .10, (.11, .05, .10), "8f6844"), B(-.02, .10, .10, (.11, .05, .10), "8f6844"), B(.10, -.09, .03, (.09, .035, .03), pale), B(.18, -.04, .10, (.025, .025, .11), fur), B(.18, .04, .10, (.025, .025, .11), fur)
    for side in (-1, 1):
        B(.10, .035 * side, .64, (.030, .022, .15), fur, -14 - 6 * side), B(.108, .035 * side - .012, .64, (.016, .018, .11), "e0a898", -14 - 6 * side)
    B(.205, -.062, .49, .016, "1a1018"), B(.284, 0, .465, .011, "1a1018")
    made = s.mine[before:]
    m = Matrix.Translation(V((x, y, z))) @ Matrix.Rotation(np.radians(turn), 4, "Z") @ Matrix.Scale(size, 4)
    for o in made:
        o.matrix_world = m @ o.matrix_world
    bpy.context.view_layer.update()
    return made


@scene("EndLetGo", "morning", "Early")
def morning(p, s):
    x, y = 3.6, -178.6
    z = s.ground(x, y)
    p.eye(s, (x + 1.0, y + 4.6, z + 1.0), (x + .2, y - 4, z + .85), 56)
    lit(s, "Early", 70, 24, 1.15)
    s.look = look(edge=.8, rim="ffe2b0")
    w = turned(s.cast("Sword"), (x + .75, y, z + .86), (.10, .04, -1), front=(.1, 1, 0))
    masks = mask(s, (x + .74, y + .26, z + .94), (-8, 8, 184), .46)
    second = mask(s, (x + 1.22, y + .35, z + .33), (-24, -16, 172), .46)
    vine = stick(s, [V((x + .75 + .11 * np.sin(k * 1.5), y + .09 * np.cos(k * 1.5), z + .07 * k)) for k in range(13)], .017, "4d8a44", r1=.006)
    leaves = [ball(s, (x + .75 + .16 * np.sin(k * 1.5), y + .13 * np.cos(k * 1.5) + .02, z + .07 * k), (.05, .02, .04), "6fae52", 30 * k, 1) for k in range(2, 13)]
    h = hare(s, x - .55, y + .35, 1.15, -4)
    near, far = flowers(s, x + .6, y + .75, 2.9, .75, 46, 2), flowers(s, x + .6, y - 1.6, 4.2, 1.2, 40, 6)
    wood = [o for i, (a, b, t) in enumerate(((-7.6, -9, 6.4), (-5.2, -14, 5.2), (9.0, -10, 5.8), (-10.5, -16, 7.0), (-3.0, -20, 4.8), (12.5, -17, 6.8), (6.6, -21, 4.6))) for o in tree(s, x + a, y + b, t, i, ("5c9c4c", "f0a8c4", "8cc45c", "f7c6d8"))]
    w2 = turned(s.cast("Sword"), (x + 1.62, y - .30, z + .84), (-.16, .06, -1), front=(-.1, 1, 0))
    second.append(w2)                                       # one sword and one mask, or two, as many as you were
    p.back([w, *masks, vine, *leaves, *h, *near, *far, *wood], without=second, come=(0, 0, 1.05), sky=sky(p, "ffe6b8", "86aee8", "fff6e8", .8, .52, 3), after=lambda a: ink.grade(a, sat=1.2, contrast=1.06, expose=1.03))
    p.people(wood, come=(0, 0, 1.03), outer=1.3)
    p.glow("ffd886", ((.42, .30), .36, .42), ((.42, .30), .11, .4), alpha=(.4, 1))
    p.people(far, come=(0, 0, 1.0), outer=.9)
    p.people(second, come=(0, 0, 1.0), only=3)
    p.people([w, *masks, vine, *leaves, *h], come=(0, 0, 1.0))
    p.people(near, come=(0, 0, 1.0), outer=.9)
    p.drift("petal", 34, "ffc3d6", .008, 7, come=(.10, -.04, 1.1))
    p.drift("mote", 40, "fff0b0", .004, 9, add=True)
