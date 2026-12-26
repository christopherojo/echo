"""Before Awakening: the good king, the valley he had to give up, the murder, and what became of the crown."""
import numpy as np

import inkkit as ink
from drawing import finish
from inkkit import F, smooth
from scenes import crown, faced, flatly, GOLD, golden, hood, friend, king, lit, look, lost, moon, MOON, put_on, scene, sheet, sky, skyline, slung, stick, thorns, turned, V, wield


# ---- the king's chamber -------------------------------------------------------------------------------------------------
def chamber(s, sky="Sky_Night", moon=1., fire=1.):
    """The king's room. moon: what comes through the windows, fire: the candles."""
    s.without("Sky_").also(sky)
    s.air("5a62b8" if sky == "Sky_Night" else "b08fb8", .55 * moon)
    for x, y, z, p in ((-1.1, 2.68, 1.28, 26), (1.18, 2.66, 1.24, 20), (-3.0, 4.9, 1.95, 60), (3.0, 4.9, 1.95, 60)):
        s.lamp((x, y, z), "ffb060", p * fire, .05)
    return s


def spread_map(s, stage):
    """The map on the table with the tangle as far as it has come."""
    m = s.cast("Map")
    m.show("Map_Sheet", *(f"Map_{n}" for n in ("Coast", "Pans", "Wood", "March", "Pass", "Forge", "Fen", "Capital", "Valley")), *(f"Map_{k}_{i + 1}" for i in range(stage) for k in ("Tangle", "Stain")))
    return m.at(0, 2.02, .925, size=1.22)


@scene("Awakening", "spreads", "Room")
def spreads(p, s):
    p.eye(s, (.10, -.12, 2.32), (.04, 1.80, .93), 54)
    chamber(s, moon=.8)
    m = spread_map(s, 0)
    s.lamp((-.2, .9, 2.3), "ffce90", 34, .3)
    k = king(s, crowned=False)
    k.at(.05, 3.12, 0, yaw=180).bow(30)
    k.reach("_r", (-.62, 2.42, .985), (.8, -.4, .3)).reach("_l", (.66, 2.40, .985), (-.8, -.4, .3)).palm("_r", (0, 1, -.1), (0, 0, -1)).palm("_l", (0, 1, -.1), (0, 0, -1))
    p.back([k], come=(0, .0, 1.05), outer=1.3)
    p.people([m, k], come=(0, 0, 1.05))
    for i in range(4):
        t = s.cast("Map").show(*(f"Map_{q}_{j + 1}" for j in range(i + 1) for q in ("Tangle", "Stain")), *(["Map_Valley", "Map_Capital"] if i < 3 else [])).at(0, 2.02, .925, size=1.22)
        p.people([t], come=(0, 0, 1.05), when=(.10 + .22 * i, .22 + .22 * i))
    p.glow("8f45ff", ((0, 1.53, 1.0), .26, .30), when=(.3, 1.))
    p.glow("ffb060", ((-1.1, 2.68, 1.25), .17, .45), ((1.18, 2.66, 1.2), .15, .40))


@scene("Awakening", "cross", "Room")
def cross(p, s):
    p.eye(s, (-.55, -1.30, 2.45), (.08, 2.20, 1.36), 50)
    chamber(s, "Sky_Dusk", moon=1.3, fire=.8)
    s.lamp((.5, .7, 2.2), "ffc890", 40, .3)
    s.lamp((1.6, 5.8, 3.2), "ffb080", 160, .4)
    m = spread_map(s, 3)
    k, c = king(s)
    k.at(.02, 3.02, 0, yaw=180).bow(27, 4).nod(20, -4)
    tip = V((-.12, 1.62, 1.03))
    k.reach("_r", tip + V((.02, .36, .17)), (.9, -.3, .2)).reach("_l", (.62, 2.45, .985), (-.8, -.4, .3)).palm("_l", (0, 1, -.1), (0, 0, -1)).fingers("_r", .8)
    k.palm("_r", (.1, 1, -.35), (-.4, 0, -1))
    put_on(k, c)
    h = k.spot("hand_r")
    b1 = stick(s, [tip + V((.0, .02, .03)), h + V((.03, .02, .06)), h + V((.06, .16, .22))], .013, "7a4a30", r1=.008)
    b2 = stick(s, [tip, tip + V((.0, .025, .035)), tip + V((.004, .06, .06))], .003, "b01c28", r1=.019)
    everybody = [k, c, m, b1, b2]
    p.back(everybody, come=(0, 0, 1.03))
    p.people([m], come=(-.008, 0, 1.03))
    for i, name in enumerate(("X1", "X2")):
        x = s.cast("Map").show(f"Map_{name}").at(0, 2.02, .925, size=1.22)
        p.people([x], come=(-.008, 0, 1.03), when=(.16 + .30 * i, .36 + .30 * i))
        p.layers[-1]["drawn"] = True
    p.people([k, c, b1, b2], come=(-.030, .012, 1.05), end=(.026, -.008, 1.05))         # his whole weight goes with the brush
    p.glow("8f45ff", ((0, 1.53, 1.0), .26, .34))
    p.glow("ffb060", ((-1.1, 2.68, 1.25), .13, .35), ((1.18, 2.66, 1.2), .13, .35))


@scene("Awakening", "given", "Room")
def given(p, s):
    """Over the king's shoulder: his red brush is not down yet, and you two hold out your hands. Stop."""
    p.eye(s, (.62, -.72, 2.02), (-.14, 3.1, 1.28), 47)
    chamber(s, "Sky_Dusk", moon=1.3, fire=.6)
    s.lamp((1.6, .4, 2.6), "ffc890", 90, .3)
    m = spread_map(s, 3)
    k, c = king(s)
    k.at(.98, .72, 0, yaw=14).bow(10).nod(12, 6)
    tip = V((.12, 1.62, 1.16))
    k.reach("_l", tip + V((.16, -.30, .16)), (-.7, -.4, -.6)).fingers("_l", .8).palm("_l", (-.2, 1, -.3), (.4, 0, -1))
    put_on(k, c)
    h = k.spot("hand_l")
    brush = [stick(s, [tip + V((0, -.02, .03)), h + V((0, .02, .05)), h + V((.02, -.12, .16))], .015, "7a4a30", r1=.009), stick(s, [tip, tip + V((.01, -.025, .035)), tip + V((.02, -.06, .06))], .003, "b01c28", r1=.021)]
    from faces import bare
    them = []
    for i, (x, y, side) in enumerate(((-.98, 2.98, "_l"), (.12, 3.26, "_r"))):
        g = bare(s, bool(i), "shock").clip("Guard_Idle").at(x, y, 0).look((.5, .6, 0)).bow(16).nod(-6)
        way = (tip - g.spot("upperarm" + side)).normalized()
        g.reach(side, g.spot("upperarm" + side) + way * .56 + V((0, 0, .16)), (.5 if side == "_r" else -.5, -.3, -1)).palm(side, (0, .15, 1), (0, 1, 0)).fingers(side, .06)
        them.append(slung(s, g))
    f = friend(s, lantern=False)
    f.at(.84, 5.2, 0).look((.1, .8, 0)).nod(24, 12)
    f.reach("_r", f.spot("chest") + V((-.12, -.20, .03)), (.7, -.2, -1)).fingers("_r", .6)
    p.back([f, *them, k, c, m, *brush], come=(.015, 0, 1.06))
    p.people([f], come=(.02, 0, 1.03))
    p.glow("ffcf70", (f.spot("heart"), .04, .30), alpha=(.4, 1))
    p.people([m, *them], come=(-.01, 0, 1.02))
    for i, name in enumerate(("X1", "X2")):
        p.people([s.cast("Map").show(f"Map_{name}").at(0, 2.02, .925, size=1.22)], come=(-.01, 0, 1.02))
    p.people([k, c, *brush], come=(.05, -.02, 1.06), after=lambda a: ink.grade(a, expose=.72, sat=.9), outer=2.2)


def murder(p, s, who, after=None, when=None):
    """The king at his map, somebody behind him with your sword raised. The same picture whoever it is: hood, or a face."""
    p.eye(s, (-.55, -1.85, 1.74), (.20, 3.4, 1.70), 50)
    chamber(s)
    s.lamp((1.2, 6.0, 4.2), "9fb4ff", 420, .4)
    m = spread_map(s, 3)
    m.paint(tint=("8f86b8", .75, "MULTIPLY"))
    s.look = MOON
    k, c = king(s)
    k.at(-.42, 3.22, 0, yaw=180).bow(24).nod(16)
    k.reach("_r", (-.84, 2.66, .98), (.8, -.4, .3)).reach("_l", (.06, 2.60, .98), (-.8, -.4, .3)).palm("_r", (0, 1, -.1), (0, 0, -1)).palm("_l", (0, 1, -.1), (0, 0, -1))
    put_on(k, c)
    h = who(s)
    h.at(.66, 4.30, 0 if h.name != "Guard" else .12, yaw=166).nod(14 if h.name != "Guard" else -2, 8)
    w = s.cast("Sword")
    wield(h, w, (1.02, 4.16, 1.98), (.06, .42, 1.), flat=(0, -1, .2))
    p.back([k, c, h, w, m], after, come=(.012, 0, 1.06), when=when)
    p.people([h, w], after, come=(.025, 0, 1.04), when=when, dye=False)
    p.people([k, c, m], after, come=(-.012, 0, 1.015), when=when)
    return h


def candles(p, when=None):
    p.glow("ffb060", ((-1.1, 2.68, 1.25), .16, .42), ((1.18, 2.66, 1.2), .15, .38), ((-3, 4.9, 1.9), .12, .35), ((3, 4.9, 1.9), .12, .35), alpha=(.7, 1), when=when)
    p.glow("8fa8ff", ((1.05, 9., 4.15), .26, .40), when=when)


@scene("Awakening", "behind", "Room")
def behind(p, s):
    h = murder(p, s, hood)
    p.glow("ffcf70", (h.spot("heart"), .035, .4))
    candles(p)


@scene("Awakening", "blow")
def blow(p, s, who=hood, seen=False):
    """One stroke, two colours. seen: he is no shadow any more, one sees who it is."""
    p.eye(s, (0, -6.2, 1.15), (0, 0, 1.32), 41)
    s.sun(3, "ffffff", 40, 40)
    black = "14081a"
    h = who(s)
    h.at(.86, 0, 0, yaw=82).bow(26).nod(12)
    w = s.cast("Sword")
    wield(h, w, (.02, -.05, 1.36), (-1., 0, .02), flat=(0, -1, .5), poles=((.6, .4, -1), (-.6, .4, -1)))
    k = king(s, crowned=False)
    k.at(-.95, .1, .06, yaw=84, tip=-14).bow(-16).nod(-16)
    k.reach("_r", k.spot("Head") + V((-.66, .3, -.30)), (.5, -.5, -1)).reach("_l", k.spot("Head") + V((-.60, -.3, .24)), (-.5, -.5, -1)).fingers("_r", .15).fingers("_l", .15)
    c = crown(s)
    c.at(-.62, 0, 2.38, yaw=20, tip=24, lean=30, size=1.4)
    # Red all round, a white moon behind them, the way of the blade cut into it.
    yy, xx = np.mgrid[0:p.h, 0:p.w].astype(F)
    a = np.ones((p.h, p.w, 3), F) * ink.rgb("a3162a")
    a = a * (1 - .55 * smooth(np.hypot(xx / p.w - .5, (yy / p.h - .5) * p.h / p.w), .18, .62))[..., None]
    mx, my = p.on((-.05, 0, 1.55))
    d = np.hypot(xx - mx * p.w, yy - my * p.h) / p.h
    moon = np.clip((.44 - d) * p.h * .5 + .5, 0, 1)[..., None]
    a = a * (1 - moon) + ink.rgb("fff0dd") * moon
    p.painting(a, come=(0, 0, 1.08))
    p.painting(ink.rays(p.w, p.h, "ffe9dc", p.on((-.85, 0, 1.40)), [15, 38, 62, 88, 112, 131, 152, 171, 193, 214, 236, 262, 287, 311, 338], .035, .75, .55, 4), add=True, when=(0, .06), come=(0, 0, 1.))
    shot = finish(s.shoot(p.w, p.h, only=[w, k] if seen else [h, w, k]), outer=0, inner=0)
    p.painting(flatly(shot, black), come=(.02, 0, 1.03))
    if seen:
        s.sun(2.2, "ffd8c8", 60, 30)
        s.air("c86a78", .6)
        p.people([h], lambda q: ink.grade(q, contrast=1.15, expose=.95, tint="ffd0c4"), come=(.02, 0, 1.03), land=False, outer=2.2)
        p.glow("ffcf70", (h.spot("heart"), .05, .8), come=(.02, 0, 1.03))
    shot = finish(s.shoot(p.w, p.h, only=[c]), outer=2.2 * p.fine, inner=p.fine)
    p.painting(shot, come=(.05, -.05, .95))
    p.glow(GOLD, (c.root.matrix_world.translation, .16, .5))


def fallen_king(s):
    k = king(s, crowned=False)
    k.paint(look())
    k.at(2.0, -1.0, .16, yaw=-83, tip=88).nod(-4, 24)
    head = k.spot("Head")
    return k.reach("_r", head + V((.35, .72, -.10)), (0, 0, 1)).reach("_l", head + V((.10, -.70, -.10)), (0, 0, 1)).fingers("_r", .35).fingers("_l", .35)


@scene("Awakening", "stolen", "Room")
def stolen(p, s):
    p.eye(s, (-3.5, -5.8, 3.0), (1.45, 1.3, .86), 66)
    chamber(s, fire=.75)
    s.lamp((1.0, 6.0, 4.0), "9fb4ff", 500, .4)
    s.lamp((-2.6, -1.4, 2.6), "a8b4ff", 60, .4)
    s.lamp((6.6, 3.5, 2.6), "b8c4ff", 110, .3)
    s.look = MOON
    k = fallen_king(s)
    k.root.matrix_world.translation += V((-.10, 1.05, 0))
    w = turned(s.cast("Sword"), (-.25, -.15, 1.02), (-.14, .05, -1), front=(-.7, -1, 0))
    h = hood(s)
    h.clip("Walk", share=.3).at(4.75, 3.35, 0, yaw=-84).bow(20).nod(4, 64)
    c = crown(s)
    grip = h.spot("chest") + V((.12, -.40, -.16))
    h.reach("_r", grip, (.6, -.3, -1)).fingers("_r", .7)
    turned(c, grip + V((-.06, -.16, -.02)), (-.1, -.62, .75), size=1.7)
    p.back([k, w, h, c], come=(.02, 0, 1.06))
    p.people([h], come=(-.03, 0, 1.03))
    p.people([c], come=(-.03, 0, 1.03), after=golden)
    p.people([k, w], come=(.02, 0, 1.01))
    p.glow(GOLD, (c.root.matrix_world.translation, .10, .20), alpha=(.6, 1))
    p.glow("ffcf70", (h.spot("heart"), .035, .5))
    p.glow("ffb060", ((3, 4.9, 1.9), .10, .3))


# ---- the good king, and the valley --------------------------------------------------------------------------------------
def warm(a):
    """The Old Capital before all this: its violet turned to gold and blue."""
    a = np.clip(a * np.array([1.06, 1.12, .92], F), 0, 1)
    return ink.grade(a, expose=1.04, sat=1.12, contrast=1.08, dark="54527c", light="ffe9bf", tone=.22)


def whole(s, at, z):
    """The Old Capital as it stood before: the town that today only the lake shows, and a terrace of the king's without a crack."""
    from plants import ball
    s.without("OC_City", "OC_Root", "OC_Isle", "OC_Shard", "OC_Crown", "OC_Flame", "OC_Gold", "OC_Keel", "OC_Falls", "OC_Finger", "OC_Wrist", "OC_Stone", "OC_Kerb").also("OC_Night_")
    x, y = at
    q = np.random.default_rng(2)
    out = [sheet(s, "Floor", "c9b48e", [(x - 16, y - 9, z - .02), (x + 16, y - 9, z - .02), (x + 16, y + 9, z - .02), (x - 16, y + 9, z - .02)])]
    for j in range(12):                                     # paved, course by course
        cut = [-16.]
        while cut[-1] < 16:
            cut.append(cut[-1] + q.uniform(1.1, 2.1))
        for a, b in zip(cut, cut[1:]):
            v, w = y - 9 + 1.5 * j, y - 7.54 + 1.5 * j
            out.append(sheet(s, "Slab", ("f1e2c0", "e8d6b0", "f7ead0", "ddcaa2")[q.integers(4)], [(x + a + .03, v, z), (x + b - .03, v, z), (x + b - .03, w, z), (x + a + .03, w, z)]))
    back = y - 7.2                                          # the balustrade, and between its posts golden poles with the king's red cloth
    for k in range(-40, 41):
        out.append(stick(s, [V((x + .42 * k, back, z)), V((x + .42 * k, back, z + .34)), V((x + .42 * k, back, z + .82))], .115, "f3e6c8", r1=.075))
    out += [stick(s, [V((x - 17, back, z + h)), V((x + 17, back, z + h))], r, c) for h, r, c in ((.03, .17, "e2d0a8"), (.90, .15, "fff2d6"))]
    for k in (-3, -2, -1, 1, 2, 3):
        a = x + 3.9 * k - .6 * np.sign(k)
        out += [stick(s, [V((a, back, z)), V((a, back, z + 1.25))], .34, "efe0ba"), stick(s, [V((a, back, z + 1.25)), V((a, back, z + 1.40))], .42, "e6b34a"), ball(s, (a, back, z + 1.62), (.26, .26, .26), "e6b34a", detail=3)]
    for k in (-1, 1):
        a = x + 5.4 * k
        out += [stick(s, [V((a, back + .3, z)), V((a, back + .3, z + 6.4))], .07, "e0a83c"), stick(s, [V((a - .75, back + .3, z + 5.0)), V((a + .75, back + .3, z + 5.0))], .045, "e0a83c"),
                sheet(s, "Banner", "b3202e", [(a - .62, back + .36, z + 4.95), (a + .62, back + .36, z + 4.95), (a + .62, back + .36, z + 2.2), (a, back + .36, z + 1.8), (a - .62, back + .36, z + 2.2)])]
    return out


@scene("Awakening", "king", "Capital")
def good_king(p, s):
    z = s.ground(0, -223.2)
    whole(s, (0, -222.), z)
    p.eye(s, (-1.0, -215.6, 3.35), (.22, -226.0, 3.82), 49)
    lit(s, "Capital", 42, 34, 1.0)
    from faces import bare
    from flight import royal
    k, c = king(s)
    k.at(.10, -222.2, z + .20, yaw=4).nod(-2)
    k.reach("_l", k.spot("chest") + V((-.66, .34, -.04)), (-.5, -.6, -1)).palm("_l", (-.8, .7, .1), (0, .3, 1)).fingers("_l", .1)
    k.reach("_r", k.spot("chest") + V((.68, .34, -.04)), (.5, -.6, -1)).palm("_r", (.8, .7, .1), (0, .3, 1)).fingers("_r", .1)
    put_on(k, c)
    pair = []
    for i, x in enumerate((-1.62, 1.72)):                   # one of you on each side of him
        g = bare(s, bool(i), "glad").clip("Guard_Idle").at(x, -221.6, z, yaw=(-10, 10)[i])
        w = s.cast("Sword")
        wield(g, w, g.spot("pelvis") + V((.02, .42, .22)), (0, 0, -1), flat=(0, 1, 0))
        pair += [g, w]
    ring = []                                               # his guards stand round him in half a circle, and nobody nearer than you
    for a in (4, 24, 44, 64, 116, 136, 156, 176):
        x, y = .05 + 4.1 * np.cos(np.radians(a)), -222.7 - 2.3 * np.sin(np.radians(a))
        ring.append(royal(s).at(x, y, z).look((x * 1.5, -212, 0)))
    p.back([k, c, *pair, *ring], come=(.012, 0, 1.07), after=warm)
    p.people(ring, lambda a: ink.grade(a, expose=1.04, sat=1.05), come=(.006, 0, 1.05))
    p.people([k, c, *pair], come=(0, 0, 1.03))
    p.glow("ffdf9a", (c.root.matrix_world.translation, .16, .40), alpha=(.2, 1))
    p.drift("petal", 34, "ffd9e6", .007, 4)


VALLEY = (-13.5, -13.5, 20.4), (9.5, -95, 4.0), 44               # where everybody stands who looks at the valley


NEAR = (-9.7, -26.9, 13.55), (-3.0, -52.0, 12.9), 52              # and who stands close enough to see faces


def valley(p, s, stage):
    """The same place three times: 0 in bloom, 1 falling ill, 2 gone. And the same one in the middle of it, whom somebody holds dear."""
    p.eye(s, *NEAR)
    lit(s, "Valley", (-28, 60, 60)[stage], (30, 40, 40)[stage], (1.12, .95, .8)[stage], (1., .9, .8)[stage])
    s.without("LV_Glow", "LV_Kite")
    x, y = (-8.35, -7.9, -8.2)[stage], (-30.7, -30.4, -29.9)[stage]
    ground = lambda a, b: s.ground(a, b)
    who, roots, loose = [], [], []
    if stage == 0:
        a = lost(s).at(x, y, ground(x, y)).look((-9.6, -27.0, 0), 4).nod(-3, 0, 5)
        a.reach("_l", V((x - .60, y + .02, ground(x, y) + 1.66)), (-.7, -.2, -1)).fingers("_l", .9)
        faced(s, a, "glad")
        kite = kite_in(s, (-10.15, -37.0, 15.45), .72)
        hand = a.spot("hand_l") + V((-.03, 0, .07))
        end = V((-10.25, -37.0, 14.95))
        line = stick(s, [hand.lerp(end, t) - V((0, 0, .9 * t * (1 - t))) for t in np.linspace(0, 1, 9)], .008, "f4ecd8")
        f = friend(s, lantern=False).at(x + 1.02, y - .42, ground(x + 1, y - .4)).look((-9.4, -27.0, 0), 18).nod(6, 12)
        f.reach("_l", a.spot("arm_r") + V((.05, -.06, .08)), (-.4, -.3, -1)).fingers("_l", .2)
        from faces import bare
        g = slung(s, bare(s).clip("Guard_Idle").at(x - 1.15, y - .45, ground(x - 1.2, y - .5)).look((-9.7, -27, 0), 40).nod(-4))
        b = slung(s, bare(s, True).clip("Guard_Idle").at(x + 1.95, y - .75, ground(x + 2.1, y - .9)).look((-9.7, -27, 0), -30).nod(-4))
        who = [f, g, b, a, *kite, line]
    else:
        s.without(*(("LV_Arch3", "LV_Arch6") if stage == 1 else ("LV_Arch2", "LV_Arch3", "LV_Arch4", "LV_Arch5", "LV_Arch6", "LV_Arch8", "LV_Land_17", "LV_Cliff_2", "LV_Plants_4", "LV_Stone_31", "LV_Water", "LV_Land_16", "LV_Stone_6", "LV_Plants_27", "LV_Cliff_1")))
        ways = [((9, -47, 4), (6.5, -44, 13), (1.5, -41, 16.5), (-3.5, -37, 13.2), (-6.2, -34.6, 13)), ((13, -40, 6), (11.5, -36, 14), (6.5, -34, 16.6), (1.5, -33, 14), (-3.5, -32.6, 12.1)), ((-15, -40, 11), (-13.5, -37, 15.5), (-11.6, -35, 16.0), (-9.6, -33.6, 13.4), (-8.9, -32.8, 12.1))]
        ways += [((22, -60, -2), (19, -56, 11), (13, -52, 15), (8, -46, 12.6), (6, -38, 12.8)), ((30, -90, -4), (24, -84, 16), (12, -80, 22), (2, -76, 15)), ((-20, -70, 4), (-16, -66, 18), (-8, -62, 23), (1, -62, 14))] if stage == 2 else []
        for i, w in enumerate(ways):
            roots += thorns(s, w, (.42, .40, .38, .75, 1.3, 1.0)[i] * (1 if stage == 2 else .62), i)
        z = ground(x, y)
        if stage == 1:                                      # it has them by the foot, and the kite is down
            a = lost(s, "KiteMaker_LookUp").at(x, y, z).look((-9.7, -26.9, 0), 38).nod(-6, 14)
            faced(s, a, "fear")
            hold = thorns(s, [(x + 2.6, y - 1.2, z - .2), (x + 1.5, y - .5, z + .45), (x + .5, y + .15, z + .12), (x - .15, y + .28, z + .28), (x - .22, y - .05, z + .5)], .11, 31)
            kite = kite_in(s, (x - 1.55, y - .35, z + .26), .40)
        else:                                               # and then only a hand is left of them
            a = lost(s, "KiteMaker_HoldOut").at(x + .15, y - .1, z - .34).look((-9.7, -26.9, 0), 4)
            faced(s, a, "fear")
            hold = [o for i in range(5) for o in thorns(s, [(x + .15 + np.cos(w) * r, y - .1 + np.sin(w) * r, z + h) for w, r, h in zip(np.linspace(1.26 * i, 1.26 * i + 4.6, 7), (2.0, 1.1, .55, .42, .38, .34, .30), (-.2, .22, .28, .45, .66, .84 + .05 * i, .94 + .06 * i))], .075, 50 + i)]
            kite = kite_in(s, (x - 1.45, y - .55, z + .24), .40)
        who, roots = [a, *kite], roots + hold
        if stage == 2:                                      # what is left of the bridge hangs in the air
            from stagekit import bpy, Matrix
            for i, (n, at, size) in enumerate((("LV_Arch3", (2.6, -58, 17.5), .8), ("LV_Arch5", (10, -66, 21), .8), ("LV_Stone_6", (-3.0, -50, 17.8), .9), ("LV_Arch8", (17, -70, 14), .8))):
                o = s.link(bpy.data.objects[n].copy())
                o.hide_render = False
                c = sum((V(q) for q in o.bound_box), V()) / 8
                wide = max(o.dimensions) or 1
                o.matrix_world = Matrix.Translation(V(at)) @ Matrix.Rotation(radians_(24 * (-1) ** i), 4, "Y") @ Matrix.Rotation(radians_(14 * i), 4, "X") @ Matrix.Scale(size * 9 / wide, 4) @ Matrix.Translation(-c)
                loose.append(o)
    bloom = lambda a: ink.grade(np.clip(a * np.array([.98, 1.16, .92], F), 0, 1), sat=1.32, contrast=1.10, expose=1.06)
    ill = lambda a: ink.grade(a, expose=.80, sat=.95, contrast=1.12, tint="d8c0ff")
    over = lambda a: ink.grade(a, expose=.60, sat=.8, contrast=1.25, tint="b48cff", dark="1a0f3c", light="d9a8ff", tone=.45)
    p.back(who + roots, come=(0, 0, 1.05), after=(bloom, ill, over)[stage])
    if loose:
        p.people(loose, lambda a: ink.grade(a ** .7, expose=1.1, tint="b48cff", dark="38207a", light="e2c4ff", tone=.6), come=(0, .06, 1.03), outer=1.2)
    if roots:
        p.glow("9a4dff", ((-3, -40, 14), .26, .40), ((2, -60, 13), .30, .45), alpha=(.2, 1))
        p.people(roots, come=(0, -.03, 1.02), after=lambda a: ink.grade(a, expose=(.95, .85)[stage - 1]))
    p.people(who, (lambda a: ink.grade(a, sat=1.12, expose=1.06), lambda a: ink.grade(a, expose=.98, tint="efe0ff"), lambda a: ink.grade(a, expose=.92, sat=.9, tint="d9b8ff"))[stage], come=(0, 0, 1.03))
    if stage == 2:
        p.people(hold, land=False, come=(0, -.03, 1.05), when=(.10, .60), after=lambda a: ink.grade(a, expose=1.05))
        p.drift("splinter", 46, "d7a6ff", .014, 5, come=(0, -.05, 1.1))
    if stage == 0:
        p.drift("petal", 40, "ffc6da", .010, 7)


def radians_(d):
    return d * 3.14159265 / 180


def kite_in(s, at, size):
    """The pear kite, up in the sky, with its tail."""
    from stagekit import bpy
    kite = s.link(bpy.data.objects["LV_Kite"].copy())
    kite.hide_render = False
    c = sum((V(q) for q in kite.bound_box), V()) / 8
    from stagekit import Matrix
    kite.matrix_world = Matrix.Translation(V(at)) @ Matrix.Rotation(radians_(-24), 4, "Y") @ Matrix.Scale(size, 4) @ Matrix.Translation(-c)
    a = V(at) - V((.42 * size, 0, .9 * size))
    return [kite, stick(s, [a + V((-.35 * k + .25 * np.sin(k * 1.4), 0, -.42 * k)) * size * .5 for k in range(9)], .05 * size * .5, "f0667c", r1=.02)]


@scene("Awakening", "before", "Valley")
def before(p, s):
    valley(p, s, 0)


@scene("Awakening", "worse", "Valley")
def worse(p, s):
    valley(p, s, 1)


@scene("Awakening", "gone", "Valley")
def gone(p, s):
    valley(p, s, 2)


# ---- the crown ----------------------------------------------------------------------------------------------------------
def over_town(p, at, r, base=.90, tall=.15):
    a = moon(p, sky(p, "5a5fb4", "141643", "6f74c4", .45, .9, 5), at, r)
    return skyline(p, skyline(p, a, base, "343a7c", 4, tall, 30), base + .05, "23265c", 9, tall * .8, 22)


def on_the_roof(s, strong=1.):
    s.air("5d66c0", .62)
    s.look = look(edge=1., rim="a9bcff")
    s.lamp((-2.4, 3.6, 5.2), "a9bcff", 700 * strong, .5)
    s.lamp((-3.0, -4.0, 3.4), "7f8cff", 240 * strong, .5)


@scene("Awakening", "tries", "Roof")
def tries(p, s):
    p.eye(s, (.55, -4.6, .95), (.12, 0, 1.52), 34)
    on_the_roof(s)
    h = hood(s).at(0, 0, 0, yaw=172).nod(-6, 4)
    c = crown(s)
    put_on(h, c)
    c.root.matrix_world.translation += V((0, 0, .15))
    at = c.root.matrix_world.translation.copy()
    for side, x in (("_r", -.20), ("_l", .20)):
        h.reach(side, at + V((x * 1.05, -.05, -.06)), ((.9, .1, -.4) if side == "_r" else (-.9, .1, -.4))).fingers(side, .35)
        h.palm(side, (-x * 2.2, 0, .9), (-x, 0, .1), own=False)
    s.lamp(at + V((0, -.35, -.05)), "ffc860", 9, .05)
    p.back([h, c], come=(.02, 0, 1.06), sky=over_town(p, (.36, .33), .155))
    p.people([h, c], come=(-.015, 0, 1.02))
    p.glow(GOLD, (at, .20, .42), alpha=(.2, 1))
    p.glow("ffcf70", (h.spot("heart"), .04, .5))


@scene("Awakening", "bursts", "Roof")
def bursts(p, s):
    p.eye(s, (.75, -5.6, 1.25), (.42, 0, 1.80), 44)
    on_the_roof(s, .8)
    h = hood(s).clip("Reel", share=.45).at(.10, 0, 0, yaw=176).bow(-14).nod(-16)
    head = h.spot("Head") + V((0, 0, .30))
    h.reach("_r", head + V((-.62, .10, -.06)), (.6, -.5, -1)).reach("_l", head + V((.60, .10, -.12)), (-.6, -.5, -1)).fingers("_r", .1).fingers("_l", .1)
    s.lamp(head + V((0, -.5, .2)), "ffe2a0", 130, .1)
    q = np.random.default_rng(11)
    bits = []
    for i in range(9):
        a = 2 * np.pi * (i + .5) / 9 + q.uniform(-.12, .12)
        far = q.uniform(.85, 1.35)
        c = s.cast("Crown").show(f"Crown_{i + 1}")
        middle = c.meshes[0]
        o = next(m for m in c.meshes if m.name.startswith(f"Crown_{i + 1}"))
        mid = sum((V(v) for v in o.bound_box), V()) / 8
        from stagekit import Matrix, bpy
        spot = head + V((np.cos(a) * far * 1.35, -q.uniform(.1, 1.2), np.sin(a) * far * .86 + .12))
        turn = Matrix.Rotation(a - np.pi / 2, 4, "Y").inverted() @ Matrix.Rotation(q.uniform(-.7, .7), 4, "X") @ Matrix.Rotation(np.arctan2(-mid.x, -mid.y), 4, "Z")
        c.root.matrix_world = Matrix.Translation(spot) @ turn @ Matrix.Scale(1.9, 4) @ Matrix.Translation(-mid)
        bits.append(c)
    bpy.context.view_layer.update()
    p.back([h], come=(0, 0, 1.08), sky=over_town(p, (.20, .30), .11))
    p.painting(ink.rays(p.w, p.h, "ffc552", p.on(head), range(0, 360, 14), .040, .85, .85, 2), add=True, come=(0, 0, 1.))
    p.glow("ffb63c", (head, .50, .80), alpha=(1, .8))
    p.people([h], come=(0, -.01, 1.02))
    p.glow("fff3d2", (head + V((0, 0, .05)), .15, 1.))
    p.people(bits, come=(0, 0, .72), after=lambda a: ink.grade(a ** .55, sat=1.5, tint="ffdc92", expose=1.12))



def country(s, tangle=3, size=12., crossed=True):
    """The king's map as a land one can stand in: the same little houses and hills, as large as hills."""
    m = s.cast("Map")
    m.show("Map_Sheet", *(f"Map_{n}" for n in ("Coast", "Pans", "Wood", "March", "Pass", "Forge", "Fen", "Capital")), *(f"Map_{k}_{i + 1}" for i in range(tangle) for k in ("Tangle", "Stain")), *(("Map_X",) if crossed else ()))
    return m.at(0, 0, 0, size=size)


def on_map(place, size=12., high=.02):
    from journey import PLACES
    x, y = PLACES[place]
    return V((x * size, y * size, high * size))


@scene("Awakening", "scatter")
def scatter(p, s):
    p.eye(s, (.3, -15.8, 7.8), (.1, .6, -.6), 55)
    s.air("5d66c0", .55)
    s.sun(2.0, "a9bcff", -60, 38)
    m = country(s)
    a = moon(p, sky(p, "6a6cc4", "141643", "6f74c4", .4, .30, 5), (.80, .10), .05)
    shot = finish(s.shoot(p.w, p.h, only=[m]), outer=1.5 * p.fine, inner=.8 * p.fine)
    p.painting(ink.over(a, shot), come=(0, 0, 1.06))
    top = (.46, -.12)
    from journey import PLACES
    ends = [on_map(n) for n in ("Coast", "Pans", "Wood", "Pass", "Forge", "Fen")] + [on_map("Valley") + V((-1.6, .5, 0)), on_map("Valley") + V((1.3, 1.0, 0))]
    for i, e in enumerate(ends):
        x, y = p.on(e)
        x, y = (x - .5) * p.rest + .5, (y - .5) * p.rest + .5
        t = np.linspace(0, 1, 9)
        p.trail([(top[0] + (x - top[0]) * u + (.10 if x > .5 else -.10) * u * (1 - u), top[1] + (y - top[1]) * u ** 1.5) for u in t], GOLD, .0036, when=(.05 + .07 * i, .17 + .07 * i))
        p.glow("ffd27a", ((x, y), .05, .9), when=(.15 + .07 * i, .19 + .07 * i))
    # The ninth stays in his hand.
    from stagekit import Matrix, bpy
    s.look = look(edge=1., rim="a9bcff")
    h = hood(s)
    eye, ahead = s.cam.matrix_world.translation.copy(), s.cam.matrix_world.to_3x3()
    spot = eye + ahead @ V((.20, -.28, -1.45))
    way = ahead @ V((-.55, 0, -1))
    h.at(*(spot + ahead @ V((.55, 0, .52)) - V((0, 0, 1.30))), yaw=np.degrees(np.arctan2(-way.x, way.y)))
    h.reach("_r", spot, (.4, -.3, -1)).fingers("_r", .30).palm("_r", (-.25, 1, .22), (0, 0, 1))
    c = s.cast("Crown").show("Crown_9")
    o = next(m for m in c.meshes if m.name.startswith("Crown_9"))
    mid = sum((V(v) for v in o.bound_box), V()) / 8
    hand = h.spot("hand_r") + (h.spot("hand_r") - h.spot("lowerarm_r")).normalized() * .10 + V((0, 0, .13))
    c.root.matrix_world = Matrix.Translation(hand) @ Matrix.Rotation(.18, 4, "Y") @ (ahead.to_4x4() @ Matrix.Rotation(-np.pi / 2, 4, "X")) @ Matrix.Rotation(np.arctan2(-mid.x, -mid.y), 4, "Z") @ Matrix.Scale(1.3, 4) @ Matrix.Translation(-mid)
    bpy.context.view_layer.update()
    s.lamp(hand + ahead @ V((-.05, .05, .25)), "ffcf70", 3.5, .05)
    p.people([h, c], come=(-.03, -.06, 1.04), land=False, outer=2.2)
    p.glow(GOLD, (hand, .13, .5), alpha=(.3, 1))
