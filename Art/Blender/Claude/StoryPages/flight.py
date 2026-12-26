"""How you two died, so that the world had something to remember: everybody points at you, the masks, the roofs, the old round stone."""
import numpy as np

import inkkit as ink
from drawing import finish
from faces import bare, mask, masked
from inkkit import F, smooth
from opening import chamber, fallen_king, on_the_roof, over_town
from scenes import crown, flatly, GOLD, golden, hood, lit, look, MOON, scene, sky, slung, stick, turned, V, wield
from stagekit import bpy, lin, toon
from years import garden, HERE_, season

COLD = lambda a: ink.grade(a, expose=.74, sat=.80, contrast=1.16, tint="9fb0ff", dark="0c1030", light="dfe6ff", tone=.22)
MOONLIT = lambda a: ink.grade(a, expose=1.0, sat=.92, contrast=1.08, tint="c8d0ff")


# ---- who and what comes on these pages ----------------------------------------------------------------------------------
def royal(s, spear=True, **more):
    """One of the king's own guards."""
    f = s.cast("Gold", tint=("eeb052", .95, "MULTIPLY"), **more).clip("Watch", share=.5)
    return f if spear else f.hide("Spear")


def point(f, at, side="_r"):
    """The whole arm, and one finger: there!"""
    a = f.spot("upperarm" + side)
    way = (V(at) - a).normalized()
    f.reach(side, a + way * 2, (.5 if side == "_r" else -.5, 0, -1)).palm(side, way, (0, 0, -1), own=False).fingers(side, 1.)
    for k in (1, 2, 3):
        f.rig.pose.bones[f"index_0{k}{side}"].matrix_basis.identity()
    bpy.context.view_layer.update()
    return f


def blade(s, at, way, flat=(0, -1, 0), size=1.):
    """What the hooded one fights with: long, thin and dark, nobody's sword. Its grip lies at `at`."""
    data, outline = bpy.data.meshes.new("Blade"), [(-.020, .05), (-.030, .20), (-.034, .60), (-.026, 1.05), (.004, 1.34), (.020, 1.10), (.026, .60), (.022, .20), (.020, .05)]
    front, back = [(x, -.007, z) for x, z in outline], [(x, .007, z) for x, z in outline]
    n = len(outline)
    data.from_pydata(front + back, [], [tuple(range(n)), tuple(range(n, 2 * n))[::-1], *((i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n))])
    m = bpy.data.materials.new("Blade")
    m["flat"] = lin("8a90b8")
    data.materials.append(toon(m, s.look, lin("8a90b8")))
    o = s.link(bpy.data.objects.new("Blade", data))
    grip = stick(s, [V((0, 0, -.22)), V((0, 0, .05))], .020, "1c1826")
    guard_ = stick(s, [V((-.10, 0, .05)), V((.10, 0, .05))], .018, "2c2638")
    return [turned(q, at, way, flat, size) for q in (o, grip, guard_)]


def his(s, h, at, way, flat=(0, -1, 0), hands="rl", poles=((.6, -.5, -1), (-.6, -.5, -1))):
    """The hooded one with his blade in his hands. -> its parts"""
    parts = blade(s, at, way, flat)
    grip = bpy.data.objects.new("Grip", None)
    s.link(grip)
    wield(h, grip, at, way, flat, hands, poles)
    return parts


def stolen_crown(s, h, side=-1):
    """What he took, at his belt. Wherever he is, one sees it shine."""
    at = h.spot("hips") + h._axes() @ V((.20 * side, .16, .02))
    return turned(crown(s), at, (.35 * side, .2, 1), size=1.05)


def houses(s, rows, seed=1, base=-9.):
    """Roofs of the town. rows: x, y, width along the ridge, depth, height of the eaves, height of the ridge, 1 if the ridge runs away from us."""
    q = np.random.default_rng(seed)
    parts = dict(wall=([], [], "41477f"), roof=([], [], "3d4684"), lit=([], [], "4b5596"), edge=([], [], "565e9c"), warm=([], [], "ffcf72"), dark=([], [], "20264f"))

    def box(kind, corners):
        v, f, _ = parts[kind]
        n = len(v)
        v += [tuple(c) for c in corners]
        f += [tuple(n + i for i in face) for face in ((0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0))]

    for x, y, w, d, low, top, away in rows:
        turn = (lambda a, b, z: V((x - b, y + a, z))) if away else (lambda a, b, z: V((x + a, y + b, z)))
        box("wall", [turn(a, b, z) for z in (base, low) for a, b in ((-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2))])
        v, f, _ = parts["wall"]
        for a in (-w / 2, w / 2):
            n = len(v)
            v += [tuple(turn(a, b, z)) for b, z in ((-d / 2, low), (d / 2, low), (0, top))]
            f.append((n, n + 1, n + 2))
        rows_ = max(4, int(d / 2 / .55))
        out = d / 2 + .35
        for side in (-1, 1):
            for j in range(rows_):                          # course over course, each on the one below
                u0, u1 = j / rows_, (j + 1) / rows_ + .06
                at = lambda u: (side * out * (1 - u), low - .35 * (top - low) / (d / 2) + (top - low) * (1 + .35 / (d / 2)) * u)
                (b0, z0), (b1, z1) = at(u0), at(min(1, u1))
                cut = [-w / 2 - .30]
                while cut[-1] < w / 2 + .30:
                    cut.append(min(w / 2 + .30, cut[-1] + q.uniform(1.1, 2.2)))
                for a0, a1 in zip(cut, cut[1:]):
                    up = .10 + q.uniform(0, .03)
                    box("lit" if q.random() < .3 else "roof", [turn(a, b, z + h) for h in (0, up) for a, b, z in ((a0, b0, z0), (a1, b0, z0), (a1, b1, z1), (a0, b1, z1))])
        box("edge", [turn(a, b, z) for z in (top + .04, top + .22) for a, b in ((-w / 2 - .34, -.13), (w / 2 + .34, -.13), (w / 2 + .34, .13), (-w / 2 - .34, .13))])
        for k in range(int(w / 2.6)):                       # windows; here and there somebody is awake
            a, z = -w / 2 + 1.5 + 2.6 * k, low - 1.7
            box("warm" if q.random() < .30 else "dark", [turn(i, -d / 2 - j, h) for h in (z, z + 1.0) for i, j in ((a, .03), (a + .75, .03), (a + .75, 0), (a, 0))])
    out = []
    for name, (v, f, colour) in parts.items():
        if not v:
            continue
        data = bpy.data.meshes.new(name)
        data.from_pydata(v, [], f)
        m = bpy.data.materials.new(name)
        data.materials.append(toon(m, s.look, lin(colour), glow=1.6 if name == "warm" else 0.))
        out.append(s.link(bpy.data.objects.new(name, data)))
    return out


def chimney(s, x, y, z, tall=1.6):
    return [stick(s, [V((x, y, z - .8)), V((x, y, z + tall))], .34, "50568f"), stick(s, [V((x, y, z + tall - .05)), V((x, y, z + tall + .16))], .42, "6b74b4")]


# ---- everybody points at you --------------------------------------------------------------------------------------------
@scene("Awakening", "accused", "Room")
def accused(p, s):
    """The king is dead, your sword lies at your feet, and all round you there is not one who does not point at you."""
    p.eye(s, (-.25, -6.2, 5.6), (-.02, -.02, .66), 46)
    chamber(s, fire=.35)
    s.without("Room_Table", "Room_Candles")
    s.lamp((0, .2, 5.6), "ffe6c0", 420, .5)
    s.lamp((5.0, 3.4, 2.7), "ffc070", 160, .3)
    s.lamp((-4.6, -3.0, 3.4), "8f9cff", 190, .4)
    middle_ = V((-.05, .30, 1.25))
    k = fallen_king(s)
    k.root.matrix_world.translation += V((-.70, -.42, 0))
    bpy.context.view_layer.update()
    w = turned(s.cast("Sword"), (-.72, -.40, .10), (.98, .14, .02), front=(0, 0, 1))
    g = bare(s, False, "shock").clip("Guard_Idle").at(-.42, .42, 0).look((-1.3, -4.5, 0)).bow(-4).nod(-16)
    b = bare(s, True, "shock").clip("Guard_Idle", share=.5).at(.36, .55, 0).look((1.7, -4.2, 0)).bow(-4).nod(-16)
    for f, q in ((g, -1), (b, 1)):                          # open hands: not us
        f.reach("_r", f.spot("spine_03") + f._axes() @ V((.36, .30, .10)), (.6, -.3, -1)).palm("_r", (.2, .3, 1), (0, 1, .1)).fingers("_r", .08)
        f.reach("_l", f.spot("spine_03") + f._axes() @ V((-.36, .30, .10)), (-.6, -.3, -1)).palm("_l", (-.2, .3, 1), (0, 1, .1)).fingers("_l", .08)
        slung(s, f)
    far, near = [], []
    q = np.random.default_rng(4)
    for i, a in enumerate((2, 26, 50, 74, 98, 122, 146, 170, 194, 218, 321, 344)):
        r = 2.30 + q.uniform(-.08, .08)
        x, y = middle_.x + np.cos(np.radians(a)) * r, middle_.y + np.sin(np.radians(a)) * r
        f = royal(s, spear=False).at(x, y, 0).look((middle_.x, middle_.y, 0), -14)
        far.append(point(f, middle_ + V((q.uniform(-.2, .2), 0, q.uniform(-.1, .2)))))
    for x, y in ((-1.20, -2.95), (1.25, -3.0)):            # and two so near that one looks past them
        f = royal(s, spear=False).at(x, y, 0).look((middle_.x, middle_.y, 0), -16)
        near.append(point(f, middle_ + V((0, 0, .1))))
    p.back([k, g, b, w, *far, *near], come=(0, 0, 1.05), after=lambda a: ink.grade(a, expose=.92, contrast=1.12))
    p.people([f for f in far if f.root.matrix_world.translation.y > .3], lambda a: ink.grade(a, expose=.98, contrast=1.12), come=(0, .03, 1.14))
    p.glow("ffe9c4", ((0, .3, .9), .20, .30), alpha=(.1, 1))
    p.people([k, g, b, w], lambda a: ink.grade(a, expose=1.10, sat=1.05), come=(0, 0, 1.03))
    p.people([f for f in far if f.root.matrix_world.translation.y <= .3], lambda a: ink.grade(a, expose=.92, contrast=1.15), come=(0, -.03, 1.20), land=False)
    p.people(near, lambda a: ink.grade(a, expose=.42, sat=.7, contrast=1.1, tint="c0b4ff"), come=(0, -.03, 1.20), land=False, outer=2.2)


# ---- the masks ----------------------------------------------------------------------------------------------------------
def last_look(p, s, on):
    """The same picture twice: your faces, and then not any more."""
    p.eye(s, (0, -2.75, 1.50), (0, 0, 1.44), 42)
    on_the_roof(s, .7)
    s.lamp((0, 1.8, 2.6), "c8d4ff", 120, .3)
    s.lamp((.2, -2.4, 2.2), "ffe0c8", 34, .4)
    them, masks = [], []
    for i, k in enumerate((-1, 1)):
        second = i == 1
        f = (masked(s, second) if on else bare(s, second, "calm")).clip("Guard_Idle", share=.3 + .3 * i)
        f.at(.36 * k, 0, .02 if second else 0, yaw=(-126, 126)[i] if on else (-118, 118)[i])
        f.nod((-2, 2)[i] if on else 4)
        axes = f._axes()
        if on:                                              # the fingers leave the rim
            c = f.spot("Head") + axes @ V((0, .145, .085))
            for side, e in (("_r", 1), ("_l", -1)):
                f.reach(side, c + axes @ V((.170 * e, .00, -.315)), (.8 * e, -.2, -1)).palm(side, (-.35 * e, .25, 1), (-.8 * e, -.4, 0)).fingers(side, .30)
        else:
            c = f.spot("Head") + axes @ V((0, .235, -.215))
            yaw = (-118, 118)[i]
            masks += mask(s, c, (-24, 0, yaw), .96)
            for side, e in (("_r", 1), ("_l", -1)):
                f.reach(side, c + axes @ V((.145 * e, -.02, -.10)), (.7 * e, 0, -1)).palm(side, (-.45 * e, .35, .9), (-1 * e, 0, .1)).fingers(side, .55)
        them.append(slung(s, f))
    p.back([*them, *masks], come=(0, 0, 1.05), sky=over_town(p, (.50, .44), .23, 1.02, .22))
    p.people(them, lambda a: ink.grade(a, expose=1.04), come=(0, 0, 1.03), land=False, outer=2.1)
    if masks:
        p.people([*masks], lambda a: ink.grade(a, expose=1.08), come=(0, -.05, 1.03), land=False, outer=2.0)
    p.glow("cdd8ff", ((.5, .44), .30, .20), alpha=(.2, 1))


@scene("Awakening", "look", "Roof")
def look_(p, s):
    last_look(p, s, False)


@scene("Awakening", "masked", "Roof")
def masked_(p, s):
    last_look(p, s, True)


# ---- over the roofs -----------------------------------------------------------------------------------------------------
def runs(f, x, y, z, yaw, share, lean=14, clip="Sprint_Loop"):
    return f.clip(clip, share=share).at(x, y, z, yaw=yaw).bow(lean * .4)


@scene("Awakening", "flee")
def flee(p, s):
    """Away over the roofs, in the moonlight. Far behind, on another roof, somebody dark with something golden."""
    p.eye(s, (2.6, -13.6, 8.2), (.4, 2.2, 7.85), 55)
    s.air("8f97cc", .66)
    s.look = look(edge=.8, rim="b4c4ff", shade="7a7cb0")
    s.sun(1.25, "d0d8ff", 112, 40)
    s.lamp((0, -6, 11), "c4ccff", 420, .5)
    town = houses(s, ((-8.2, 0, 11.4, 6.0, 4.6, 7.0, 0), (6.9, .4, 11.0, 6.4, 3.3, 5.7, 0), (17.5, 2.5, 7.0, 6.0, 4.6, 7.4, 1), (-19.5, 12.5, 9., 7., 5.6, 8.6, 1), (-6.5, 13, 9.0, 7., 4.6, 7.4, 0), (6.5, 16, 9.0, 7., 4.0, 8.4, 1), (17.0, 15, 10., 8., 3.8, 6.8, 0), (-16, 27, 12., 9., 6.6, 10.2, 0), (0, 29, 11., 9., 5.0, 9.0, 1), (14, 30, 13., 9., 5.0, 8.6, 0)), 3)
    town += chimney(s, 9.6, 1.4, 5.2, 1.4) + chimney(s, -10.5, 13.6, 7.2, 1.5)
    # One in the air over the gap, the other just off the ridge behind.
    b = slung(s, runs(masked(s, True), 1.45, -.1, 7.30, -92, .32))
    b.reach("_r", b.spot("upperarm_r") + V((-.30, -.36, .20)), (.4, -.6, -1)).reach("_l", b.spot("upperarm_l") + V((.46, .10, .16)), (-.4, -.6, -1))
    g = slung(s, runs(masked(s), -2.35, -.05, 7.22, -90, .78))
    h = hood(s).clip("Run", share=.35).at(-20.3, 27.0, 10.42, yaw=-96, size=1.5)
    c = stolen_crown(s, h, 1)
    from scenes import moon, skyline
    a = moon(p, sky(p, "6f78d2", "11133a", "7f88dc", .42, .86, 5), (.62, .30), .115)
    a = skyline(p, a, .86, "2c3276", 7, .20, 34)
    p.back([*town, g, b, h], sky=a, come=(.02, 0, 1.04))
    p.people(town, come=(-.01, 0, 1.02), land=False, outer=1.4, inner=.7)
    p.people([h, c], come=(-.05, 0, 1.0), land=False, outer=1.5)
    p.glow(GOLD, (c.root.matrix_world.translation, .022, .95), (c.root.matrix_world.translation, .07, .40), alpha=(.3, 1), come=(-.05, 0, 1.0))
    p.people([g, b], MOONLIT, come=(-.10, -.02, 1.02), land=False, outer=2.)
    p.drift("splinter", 12, "c8d4ff", .004, 3)


@scene("Awakening", "follows")
def follows(p, s):
    """You look round. He is much nearer."""
    p.eye(s, (.35, -4.1, 7.05), (.0, 6, 7.55), 52)
    s.air("8f97cc", .66)
    s.look = look(edge=.8, rim="b4c4ff", shade="7a7cb0")
    s.sun(1.15, "d0d8ff", 128, 36)
    s.lamp((1.5, -5, 9.5), "a4b0ff", 60, .5)
    town = houses(s, ((0, 7.0, 26., 7.0, 4.3, 6.6, 1), (-9.5, 5, 9., 6., 3.4, 6.2, 1), (9.8, 6, 9., 6., 3.8, 7.0, 1), (-12., 19, 10., 8., 5.4, 9.8, 0), (12.5, 20, 11., 8., 5.0, 9.0, 0)), 8) + chimney(s, 2.3, 8.5, 5.9, 1.8) + chimney(s, -2.6, 12, 5.8, 1.7)
    g = slung(s, runs(masked(s), -.95, .30, 6.02, 172, .05))
    b = slung(s, runs(masked(s, True), .92, 1.10, 6.05, 190, .55))
    g.nod(0, 62), b.nod(-4, -58)
    h = hood(s).clip("Walk", share=.3).at(.02, 9.8, 6.80, yaw=180, size=1.75)
    h.reach("_r", h.spot("hips") + V((-.85, -.55, .30)), (.8, -.2, -1)).fingers("_r", .7)
    c = turned(crown(s), h.spot("hand_r") + V((-.10, -.25, -.12)), (-.2, -.45, .9), size=1.75)
    from scenes import moon
    a = moon(p, sky(p, "6f78d2", "11133a", "7f88dc", .42, .95, 9), (.5, .30), .20)
    p.back([*town, g, b, h], sky=a, come=(0, 0, 1.05))
    p.people(town, come=(0, 0, 1.05), land=False, outer=1.4, inner=.7)
    p.people([h], lambda q: ink.grade(q, expose=.80), come=(0, .02, .80), land=False, outer=1.9)
    p.people([c], golden, come=(0, .02, .80), land=False, outer=1.6)
    p.glow(GOLD, (c.root.matrix_world.translation, .07, .32), alpha=(.2, 1), come=(0, .02, .80))
    p.glow("ffcf70", (h.spot("heart"), .035, .8), come=(0, .02, .80))
    p.people([g, b], MOONLIT, come=(0, -.05, .94), land=False, outer=2.2)


# ---- at the old round stone ---------------------------------------------------------------------------------------------
def by_night(p, s, side=140, strong=.42):
    """The garden in which one wakes, long before that, by moonlight."""
    lit(s, "Waking", side, 40, strong, .55)
    season(s, "spring")
    s.look = look(edge=1., rim="a9bcff")
    return s


@scene("Awakening", "stand", "Waking")
def stand_(p, s):
    """The old round stone, and no way on. Back to back."""
    by_night(p, s)
    z = s.ground(0, -1.2)
    p.eye(s, (.55, 3.9, 1.95), (-.05, -1.6, 1.02), 52)
    s.lamp((-.4, 1.5, 3.4), "bccaff", 150, .4)
    g = masked(s, True).clip("Guard_Idle", share=.3).at(-.42, -1.35, z).look((-3.4, 2.2, 0)).bow(8)
    b = masked(s).clip("Guard_Idle", share=.7).at(.32, -1.45, z).look((2.4, 2.6, 0)).bow(8)
    blades = [s.cast("Sword"), s.cast("Sword")]
    wield(g, blades[0], g.spot("spine_02") + g._axes() @ V((.02, .40, .02)), g._axes() @ V((-.25, .35, 1.)), flat=(0, 1, 0))
    wield(b, blades[1], b.spot("spine_02") + b._axes() @ V((.02, .40, .02)), b._axes() @ V((.25, .35, 1.)), flat=(0, 1, 0))
    # He, dark and near, from behind.
    h = hood(s).at(1.02, 1.75, s.ground(1.2, 1.6) - .10, yaw=160)
    parts = his(s, h, h.spot("hips") + V((-.48, -.10, .02)), (-.55, -.35, -.72), hands="r")
    c = stolen_crown(s, h, 1)
    p.back([g, b, h, *blades], COLD, come=(0, 0, 1.05), haze=("4a58a8", .75, 6, 34), far=20)
    p.people([g, b, *blades], MOONLIT, come=(0, 0, 1.03))
    p.people([h, *parts], lambda a: ink.grade(a, expose=.50), come=(.05, -.03, 1.10), land=False, outer=2.4)
    p.people([c], golden, come=(.05, -.03, 1.10), land=False)
    p.glow(GOLD, (c.root.matrix_world.translation, .10, .5), alpha=(.4, 1), come=(.05, -.03, 1.10))
    p.drift("petal", 20, "c8d0ff", .007, 4)


@scene("Awakening", "battle", "Waking")
def battle(p, s):
    """Both at once, and steel on steel."""
    by_night(p, s, 160)
    z = s.ground(0, -1.2)
    p.eye(s, (.1, 3.3, 1.35), (.0, -1.2, 1.18), 50)
    s.lamp((0, 1.4, 3.0), "bccaff", 90, .4)
    hit = V((-.18, -.85, z + 1.62))
    h = hood(s).clip("FightIdle", share=.3).at(.52, -1.75, z).look((-.35, .4, 0)).bow(6)
    parts = his(s, h, V((.50, -1.18, z + 1.36)), (-.86, .30, .36), flat=(0, 1, 0))
    g = masked(s).clip("Slash1", share=.35).at(-1.10, -.55, z).look((.6, -1.7, 0)).bow(-4)
    w = s.cast("Sword")
    wield(g, w, V((-.78, -.70, z + 1.24)), (.72, -.16, .55), flat=(0, 1, 0))
    b = masked(s, True).clip("Lunge", share=.45).at(1.62, -.75, z).look((.4, -1.9, 0)).bow(8)
    w2 = s.cast("Sword")
    wield(b, w2, V((1.36, -.60, z + 1.10)), (.30, .20, .95), flat=(0, 1, 0))
    c = stolen_crown(s, h, -1)
    s.lamp(hit + V((0, .3, 0)), "ffe2b0", 60, .08)
    p.back([g, b, h, w, w2], COLD, come=(0, 0, 1.06), haze=("4a58a8", .8, 5, 30), far=16)
    p.people([h, *parts], lambda a: ink.grade(a, expose=.66), come=(-.05, 0, 1.04))
    p.people([c], golden, come=(-.05, 0, 1.04))
    p.people([g, w], MOONLIT, come=(.09, 0, 1.06))
    p.people([b, w2], MOONLIT, come=(-.12, 0, 1.06))
    p.painting(ink.rays(p.w, p.h, "fff0cc", p.on(hit), (8, 31, 58, 77, 101, 128, 149, 172, 197, 221, 249, 270, 296, 322, 347), .018, .30, .50, 5), add=True, when=(.18, .26), come=(0, 0, 1.))
    p.glow("fff4d8", (hit, .05, 1.), (hit, .16, .45), when=(.18, .26))


@scene("Awakening", "felled")
def felled(p, s):
    """One stroke, for both. As the one that took the king, but cold."""
    p.eye(s, (0, -6.4, 1.10), (0, 0, 1.22), 47)
    s.sun(3, "ffffff", 40, 40)
    black = "0b0d24"
    h = hood(s)
    h.at(0, .1, 0, yaw=178).bow(16).nod(16)
    parts = his(s, h, (.62, -.25, .86), (.95, 0, -.18), flat=(0, 0, 1), hands="r")
    h.reach("_l", h.spot("chest") + V((-.72, -.10, -.10)), (-.4, .3, -1)).fingers("_l", .2)
    them = []
    for i, k in enumerate((-1, 1)):
        g = masked(s, bool(i)).clip("Hit_Chest", share=.5).at(1.42 * k, -.2, (.05, .02)[i], yaw=-84 * k, tip=(-30, -24)[i])
        head = g.spot("Head")
        g.reach("_r", head + V((.42 * k, -.2, .34)), (.3, -.5, -1)).reach("_l", head + V((.52 * k, .2, .02)), (-.3, -.5, -1)).fingers("_r", .15).fingers("_l", .15)
        g.nod(-24)
        them.append(g)
    drop = [turned(s.cast("Sword"), (-2.36, 0, 1.62), (.55, 0, -.85), front=(0, -1, 0)), turned(s.cast("Sword"), (2.38, 0, 1.70), (-.45, 0, -.9), front=(0, -1, 0))]
    yy, xx = np.mgrid[0:p.h, 0:p.w].astype(F)
    a = np.ones((p.h, p.w, 3), F) * ink.rgb("2c3f9e")
    a = a * (1 - .60 * smooth(np.hypot(xx / p.w - .5, (yy / p.h - .5) * p.h / p.w), .16, .60))[..., None]
    mx, my = p.on((0, 0, 1.45))
    d = np.hypot(xx - mx * p.w, yy - my * p.h) / p.h
    disc = np.clip((.42 - d) * p.h * .5 + .5, 0, 1)[..., None]
    p.painting(a * (1 - disc) + ink.rgb("eef2ff") * disc, come=(0, 0, 1.08))
    p.painting(flatly(finish(s.shoot(p.w, p.h, only=[h, *parts]), outer=0, inner=0), black), come=(0, 0, 1.0))
    p.painting(flatly(finish(s.shoot(p.w, p.h, only=[*them, *drop]), outer=0, inner=0), black), come=(0, .02, .93))
    # The way of the blade, from one side to the other.
    x = (xx / p.w - .5)
    line = .47 + .035 * x - .22 * (x * x - .09)
    w = .017 * np.clip(1 - (np.abs(x) / .46) ** 2.4, 0, 1)
    cut = np.clip((w - np.abs(yy / p.h - line)) * p.h * .6 + .5, 0, 1) * (w > 0)
    p.painting(np.dstack([np.ones((p.h, p.w, 3), F) * ink.rgb("ffffff"), cut]).astype(F), when=(.04, .12), come=(0, 0, 1.))
    # Two masks go with it.
    m = mask(s, (-1.62, -.6, 2.16), (10, 38, 150), 1., cracked=True) + mask(s, (1.66, -.6, 2.08), (14, -34, 208), 1., cracked=True)
    p.people(m, land=False, come=(0, -.06, .92), outer=1.6)


GRAVE = (-1.0, 4.1, 1.30), (.62, -1.9, .92), 54             # where `kept` looks from, years later


def upright(s, old=False, only_masks=False):
    """Two swords in the old stone, a cracked mask leaning at each. old: with the years on them."""
    from years import swords
    out = [] if only_masks else swords(s, old)
    for i, (x, y) in enumerate(HERE_):
        out += mask(s, (x + (-.22, .24)[i], y + .22, s.ground(x, y + .2) + .125), (24, (14, -10)[i], (4, -8)[i]), .92, cracked=True)
    return out


@scene("Awakening", "dead", "Waking")
def dead(p, s):
    """They lie there as if they slept, and do not get up."""
    by_night(p, s, 60, .5)
    z = s.ground(0, -1.0)
    p.eye(s, (.10, .75, 3.5), (.02, -1.42, z + .10), 50)
    s.lamp((1.6, .2, 3.6), "b4c4ff", 130, .5)
    them = []
    for i, k in enumerate((-1, 1)):
        g = bare(s, i == 0, "asleep", hood=False).clip("Guard_Idle", share=.4)
        g.at(.44 * k, -.30, z + .13, yaw=-8 * k, tip=88).nod(0, 20 * k, 0)
        near, far = ("_r", "_l") if k < 0 else ("_l", "_r")
        them.append((g, near, far, k))
    for g, near, far, k in them:                            # their hands have nearly found each other
        g.reach(near, V((.08 * k, -.98, z + .10)), (0, 1, 0)).palm(near, (-k, -.2, 0), (0, 0, 1), own=False).fingers(near, .35)
        g.reach(far, g.spot("pelvis") + V((.45 * k, -.10, -.04)), (0, 1, 0)).palm(far, (.3 * k, 1, 0), (0, 0, 1), own=False).fingers(far, .4)
    masks = mask(s, (-1.28, -2.02, z + .08), (-70, 0, 200), 1., cracked=True, split=.07) + mask(s, (1.30, -1.92, z + .08), (-74, 0, 150), 1., cracked=True, split=.09)
    steel = [turned(s.cast("Sword"), (-1.52, -.95, z + .05), (.18, -1, 0), front=(0, 0, 1)), turned(s.cast("Sword"), (1.50, -.80, z + .05), (-.30, -1, 0), front=(0, 0, 1))]
    figures = [t[0] for t in them]
    p.back([*figures, *masks, *steel], COLD, come=(0, 0, 1.12))
    p.people([*figures, *steel, *masks], lambda a: ink.grade(a, expose=.92, sat=.66, tint="ccd4ff"), come=(0, 0, 1.12))
    p.drift("petal", 34, "dfe4ff", .012, 5, come=(.02, .10, 1.10))


@scene("Awakening", "graves", "Waking")
def graves(p, s):
    """The two swords, two cracked masks. He goes, and takes the gold light with him."""
    by_night(p, s, 118, .45)
    p.eye(s, *GRAVE)
    w = upright(s)
    h = hood(s).clip("Walk", share=.3).at(1.55, -9.5, s.ground(1.55, -9.5), yaw=172)
    c = stolen_crown(s, h, 1)
    turned(c, (1.12, -9.35, h.spot("hips").z + .05), (-.3, .3, 1), size=1.35)
    bpy.context.view_layer.update()
    p.back([*w, h], COLD, come=(0, 0, 1.05), haze=("5564b4", .85, 6, 30), far=16)
    p.people([h], lambda a: ink.grade(a, expose=.62), come=(0, -.02, 1.10), outer=1.3)
    p.people([c], golden, come=(0, -.02, 1.10), outer=1.1)
    p.glow(GOLD, (c.root.matrix_world.translation, .05, .55), (c.root.matrix_world.translation, .16, .22), come=(0, -.02, 1.10))
    p.people(w, MOONLIT, come=(-.01, 0, 1.03))
    p.drift("petal", 26, "dfe4ff", .010, 3, come=(.04, .12, 1.10))
