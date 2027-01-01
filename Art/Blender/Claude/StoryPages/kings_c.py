"""
The comics before the Muster Ground, the Buried Pass, the Tangled Mile and Ashforge, as one story (docs/design/story-between.md, 5 to 8): everybody does a
small thing because the king said so, and together it shuts the lost one in; and a letter goes out of the valley that arrives only now.
The letter is folded out of the kite's own paper. It and the kite are the only things in these memories that keep their whole colour.
"""
import numpy as np

import inkkit as ink
from drawing import finish
from endings import kite, only_arm, sits
from journey import drummer, of_snow, shard, shine
from kings_a import box, broken_road, chair, courier, cup, curve, grip_strip, log, satchel, scarf_ends, Set
from kings_b import arm, away, bare, cloaks, flames, grate, opened_hand, Place
from memories import as_an_echo, remembered_as, veil
from opening import chamber
from plants import ball
from scenes import BOOK, crown, faced, GOLD, golden, guard, king, lit, look, lost, put_on, scene, sheet, sky, slung, stick, V
from stagekit import bpy, lin, Matrix, toon

PAPER, PINK, RIBBON = "f8ecec", "dd8fa8", "f0667c"           # the kite's paper, its blossom and its tail
ITSELF = lambda a: ink.grade(a, expose=1.10, sat=1.22)      # the kite and the letter: no violet on them
MEN = lambda a: ink.grade(a, expose=1.15, sat=.5, tint="c8b0ff")
GUARDS = lambda a: ink.grade(a, expose=1.18, sat=.62, tint="dcc4ff")
KINGLY = lambda a: ink.grade(a, expose=1.2, sat=.80, tint="e2ccff")


# ---- the letter -----------------------------------------------------------------------------------------------------------
def folded(s, at, right, up, size=.11, sealed=True):
    """The letter, folded: a small flat packet of the kite's paper, its blossom on it, tied with a bit of its tail. right, up: how it lies (world). size: half its width. -> its parts"""
    at, r, u = V(at), V(right).normalized(), V(up)
    u = (u - r * u.dot(r)).normalized()
    n = r.cross(u)
    on = lambda a, b, c=0.: at + (r * a + u * b + n * c) * size
    out = []
    for k in (-1, 1):                                       # both sides alike: one never knows which one sees
        out.append(sheet(s, "Letter", PAPER, [on(a, b, .05 * k) for a, b in ((-1, -.68), (1, -.68), (1, .68), (-1, .68))]))
        for i in range(5):
            w = np.pi / 2 + i * 2 * np.pi / 5
            c = .50 + np.cos(w) * .24, .0 + np.sin(w) * .24
            out.append(sheet(s, "Petal", PINK, [on(c[0] + np.cos(q) * .125, c[1] + np.sin(q) * .125, .08 * k) for q in np.linspace(0, 6.283, 11)[:-1]]))
        if sealed:
            out.append(stick(s, [on(-.38, -.68, .08 * k), on(-.38, .68, .08 * k)], size * .075, RIBBON))
            out.append(stick(s, [on(-1, .0, .07 * k), on(.18, .0, .07 * k)], size * .055, RIBBON))
    for a, b in ((-1, -.68), (1, -.68)):                    # its two narrow sides
        out.append(sheet(s, "Side", "e3cfd6", [on(a, b, -.05), on(a, -b, -.05), on(a, -b, .05), on(a, b, .05)]))
    if sealed:                                              # the bow
        for k in (-1, 1):
            out.append(stick(s, [on(-.38, 0, .10), on(-.38 + .17 * k, .20, .22), on(-.38 + .26 * k, .02, .14), on(-.38, 0, .10)], size * .06, RIBBON))
            out.append(stick(s, [on(-.38, 0, .10), on(-.38 + .14 * k, -.30, .18)], size * .055, RIBBON, r1=size * .04))
    return out


def palm_at(f, side, at, way, palm, curl=.3, pole=None, reach=.085):
    """The hand lies with its middle on a place of the world: fingers along `way`, its inside towards `palm`."""
    q = 1 if side == "_r" else -1
    way = V(way).normalized()
    f.reach(side, V(at) - way * reach * f.root.matrix_world.to_scale().x, pole or (.6 * q, -.4, -1))
    return f.palm(side, way, palm, own=False).fingers(side, curl)


def scroll(s, at, way, size=.15, open_=False):
    """One of the king's orders: rolled up, a red seal on it."""
    at, w = V(at), V(way).normalized()
    o = w.cross(V((0, 0, 1))).normalized()
    return [stick(s, [at - w * size, at + w * size], size * .26, "f0e2c0"), stick(s, [at - w * size * 1.02, at - w * size * .96], size * .30, "d9c391"), stick(s, [at + w * size * .96, at + w * size * 1.02], size * .30, "d9c391"),
            stick(s, [at - w * size * .12, at + w * size * .12], size * .30, "b8342e"), ball(s, at - o * size * .30, size * .22, "c8382e", detail=2)]


# ---- before the muster ground: everybody takes an order, and goes -----------------------------------------------------------
SEATS = ((-.70, .62, 4, "4f8f6a"), (.62, .50, -14, "5f7fc8"), (-1.78, 1.95, -86, "c9b28a"), (1.80, 1.80, 98, "8a5fc0"), (-.62, 3.30, 176, "a8474f"))      # as in kings_a.nobody_comes: the same table, the same evening
CUPS = ((-.68, 1.45, 0), (.60, 1.42, 1), (-1.05, 2.02, 0), (1.05, 1.90, 0), (-.60, 2.62, 0))


@scene("MusterGround", "leave", "Room")
def they_go(p, s):
    """The council is over: one guard after the other takes an order out of the king's hand and goes. Behind them the chairs are empty."""
    p.eye(s, (-3.7, -1.5, 2.10), (1.62, 3.0, 1.20), 46)
    chamber(s, "Sky_Dusk", moon=1.9, fire=.5)
    s.without("Room_Candles", "Room_Stands")
    s.lamp((-1.8, -1.0, 3.4), "c4b4ff", 210, .6)
    s.lamp((3.6, 2.0, 3.2), "b4a4ff", 130, .5)
    s.lamp((5.6, 3.5, 2.2), "ffd8a0", 60, .3)
    bow = [(3.5 + .80 * k * np.cos(w) ** .8, 1.85 + 1.25 * np.sin(w)) for k, ws in ((-1, np.linspace(0, np.pi / 2, 9)), (1, np.linspace(np.pi / 2, 0, 9)[1:])) for w in np.clip(ws, 0, np.pi / 2 - 1e-6)]
    light = [sheet(s, "Light", "ffe6b4", [(6.22, 2.70, .02), *((6.22, y, z) for y, z in bow), (6.22, 4.30, .02)], 1.5)]
    things = []
    for x, y, yaw, cloth in SEATS:
        things += chair(s, x, y, yaw, cloth)
    for x, y, over in CUPS:
        things += cup(s, x, y, .925, over)
    k, c = king(s, age=3)
    k.at(.60, 3.70, 0).look((1.6, 1.9, 0)).nod(4, 6)
    w = s.cast("Wright").clip("Guard", share=.5).hide("BridgePin").at(1.72, 3.42, 0).look((.2, 3.0, 0))
    give, way = V((1.08, 3.24, 1.26)), V((.95, -.12, -.04)).normalized()
    palm_at(k, "_l", give - way * .13 - V((0, 0, .03)), way, (0, 0, 1), .75)
    k.reach("_r", k.spot("pelvis") + V((-.16, -.16, .12)), (.9, -.5, -.3)).fingers("_r", .5)
    arm(w, "_r", give + way * .19 - V((0, 0, .03)), (.5, -.3, -1), -way)
    put_on(k, c)
    orders = scroll(s, give, way, .17)
    f = s.cast("Ferrywoman").clip("Walk", share=.3).hide("FW_Oar", "FW_Yoke").at(3.50, 3.62, 0).look((6.5, 3.5, 0))
    l = s.cast("Lady").clip("Walk", share=.55).at(5.45, 3.06, 0).look((9, 3.2, 0))
    orders += scroll(s, f.spot("Hand_r") + V((.03, 0, -.06)), (.3, .2, 1))
    everybody = [k, c, w, f, l, *things, *orders, *light]
    p.back(everybody, lambda q: ink.grade(remembered_as(q), expose=1.10), come=(0, 0, 1.05))
    p.people(light, lambda q: ink.grade(q, expose=1.1, tint="ffe8c8"), come=(0, 0, 1.05), outer=0, inner=0)
    p.glow("ffd8a0", ((6.0, 3.5, 1.4), .12, .5), alpha=(.6, 1), come=(0, 0, 1.05))
    p.people([l], GUARDS, come=(-.010, 0, 1.05), end=(.006, 0, 1.), outer=1.3)
    p.people([f], GUARDS, come=(-.014, 0, 1.045), end=(.006, 0, 1.), outer=1.5)
    p.people([w], GUARDS, come=(.006, 0, 1.04))
    p.people([k], KINGLY, come=(-.004, 0, 1.04))
    p.people([c], golden, come=(-.004, 0, 1.04))
    p.people(orders, lambda q: ink.grade(q, expose=1.25, sat=.8, tint="f0e0ff"), come=(0, 0, 1.04), outer=1.2)
    p.people(things, lambda q: ink.grade(q, expose=1.12, sat=.55, tint="ccb2ff"), come=(-.010, .004, 1.03))
    p.drift("mote", 40, "d9ccff", .005, 5, come=(.03, .04, 1.08))
    veil(p, 41, .10)


# ---- before the pass: the company leaves the valley, and one of them takes a letter along ------------------------------------
def marches(s, x, y, to, share=.3, lift=0.):
    """One of the company, as he was while he lived, on the way."""
    f = s.cast("Wayguard").clip("Move", share=share)
    return f.at(x, y, s.ground(x, y) + lift).look(to)


def drums(s, at, to, clip="StrokeR", share=.3, high=0.):
    """The Captain with her drum."""
    d = s.cast("Drummer").hide("WarDrum").clip(clip, share=share)
    return d.at(*at).look(to, high)


def flown(s, at, size, tail, r=.016):
    """The kite with its tail where one wants it. tail: places of the world from the kite down."""
    return [kite(s, at, size, 0)[0], stick(s, curve(tail, 6), r, RIBBON, r1=r * .6)]


@scene("BuriedPass", "retreat", "Valley")
def the_company_leaves(p, s):
    """She drums them out of the valley, through the arch and over the long bridge. Those who live there stand at the roadside and don't understand."""
    z = 12.
    p.eye(s, (4.2, -31.2, z + 2.3), (-.3, -45.0, z + 1.55), 56)
    lit(s, "Valley", 50, 30, 1.05)
    s.without("LV_Glow", "LV_Kite")
    men = [marches(s, .80 * k + .1 * np.sin(i), -39.6 - 2.3 * i, (0, -140, 0), (.28 * i + .5 * (k > 0)) % 1) for i in range(12) for k in (-1, 1)]
    d = drums(s, (-3.7, -40.2, z), (1.2, -36.0, 0))
    folk = [s.cast(who).clip(clip, share=.5).at(x, y, s.ground(x, y)).look((0, -43, 0)) for who, clip, x, y in (("Miller", "Miller_Rest", 3.55, -37.2), ("Baker", "Baker_Rest", 4.75, -38.0), ("Washer", "Washer_Rest", -4.9, -36.6))]
    m = folk[0]                                             # she holds out a hand after them
    m.reach("_r", m.spot("head") + m._axes() @ V((.10, .46, -.06)), (.7, -.2, -1)).palm("_r", (0, 1, .35), (0, 0, 1)).fingers("_r", .05)
    everybody = [d, *men, *folk]
    p.back(everybody, remembered_as, come=(0, 0, 1.05))
    p.people(men, MEN, come=(0, -.006, 1.05), end=(.003, .005, 1.), outer=1.1, inner=.5)
    p.people([d], GUARDS, come=(.006, 0, 1.04))
    p.people(folk, lambda q: ink.grade(q, expose=1.1, sat=.45, tint="ccb0ff"), come=(-.012, 0, 1.03), outer=1.5)
    p.drift("petal", 24, "e6ccff", .010, 3)
    veil(p, 42, .11)


@scene("BuriedPass", "letter", "Valley")
def the_letter_goes(p, s):
    """The lost one has run after the last soldier and gives him a letter, folded out of the kite's own paper. The Captain sees it, and drums on."""
    m = V((.55, -38.6, 12.))
    eye = m + V((1.5, 4.9, 1.45))
    on = Place(eye, m)
    p.eye(s, eye, on(.30, 0, 1.36), 57)
    lit(s, "Valley", 55, 30, 1.05)
    s.without("LV_Glow", "LV_Kite")
    here = lambda u, d=0.: (lambda q: V((q.x, q.y, s.ground(q.x, q.y))))(on(u, d))
    give = on(.02, -.14, 1.26)
    q = (on(1, 0) - on(0, 0)).normalized()
    a = lost(s).at(*here(-.66, .02), tip=-7).look(on(2, -1.25))
    a.aim("leg_r", "shin_r", (.06, .55, -1)).aim("leg_l", "shin_l", (-.06, -.45, -1)).aim("shin_l", "foot_l", (0, -.9, -.8))
    w = s.cast("Wayguard").clip("Idle", share=.1).at(*here(.70, .10)).look(on(-3, -1.5)).bow(8).nod(10).hide("Lance")
    post = folded(s, give, q + V((0, 0, .10)), V((0, 0, 1)) + on.d * .25, .15)
    palm_at(a, "_r", give - q * .125 - V((0, 0, .05)) + on.d * .03, q + V((0, 0, .15)), V((0, 0, 1)) - on.d, .55, reach=.06)
    palm_at(w, "_l", give + q * .130 - V((0, 0, .06)) + on.d * .03, -q + V((0, 0, .1)), V((0, 0, 1)) - on.d, .55, reach=.07)
    under = a.spot("chest") - q * .32 + V((0, 0, -.16)) - on.d * .18
    a.reach("_l", under + q * .05 + V((0, 0, -.05)), (-.7, -.6, -.6)).fingers("_l", .6)
    a.nod(-6, 4)
    faced(s, a, "glad")
    low = under + V((0, 0, .03)) - q * .13 - V((0, 0, .27))
    wind = flown(s, under + V((0, 0, .03)), .30, [low, low - q * .20 - V((0, 0, .10)), low - q * .34 - V((0, 0, .02)), low - q * .55 - V((0, 0, .13)), low - q * .74 - V((0, 0, .06))])
    d = drums(s, here(2.15, 2.6), on(2.5, -1.5))
    d.turn("Head", (0, 0, 1), -52).turn("Head", (1, 0, 0), -6)       # she sees it
    men = [marches(s, .80 * k, -44.2 - 2.3 * i, (0, -140, 0), (.28 * i + .5 * (k > 0)) % 1) for i in range(8) for k in (-1, 1)]
    everybody = [a, w, d, *men, *post, *wind]
    p.back(everybody, lambda q_: ink.grade(remembered_as(q_), expose=.97), come=(0, 0, 1.05))
    p.people(men, MEN, come=(0, -.004, 1.045), end=(.003, .004, 1.), outer=1.0, inner=.5)
    p.people([d], GUARDS, come=(.006, 0, 1.04), outer=1.4)
    p.glow("f4e4ff", (give, .20, .30), alpha=(.2, 1))
    p.people([w], lambda q_: ink.grade(q_, expose=1.25, sat=.6, tint="d4bcff"), come=(.010, 0, 1.03))
    as_an_echo(p, a, (-.010, 0, 1.03))
    p.people(wind, ITSELF, come=(-.010, 0, 1.03), outer=1.3)
    p.people(post, ITSELF, come=(-.010, 0, 1.03), outer=1.3)
    p.glow("ffe9f2", (give, .055, .40), alpha=(.1, 1))
    p.drift("petal", 20, "e6ccff", .010, 5)
    veil(p, 43, .10)


# ---- before the tangled mile: the letter gets through the bars, and is lost ---------------------------------------------------
def bars_of(s, x, y, half, ground, spring, n=8):
    """The gate from close by (kings_b.grate is made to be seen from afar): one can see and reach between its bars. -> its parts, where the bars are"""
    xs, out = np.linspace(x - half * .94, x + half * .94, n), []
    top = lambda q: spring + max(0., half * half - (q - x) ** 2) ** .5
    for q in xs:
        out += [stick(s, [(q, y, ground + .34), (q, y, top(q))], .050, "5a5270"), stick(s, [(q, y, ground + .36), (q, y, ground + .02)], .085, "d9a445", r1=.01)]
    for h in (.62, 2.25, 3.3):
        out.append(stick(s, [(xs[0], y + .03, ground + h), (xs[-1], y + .03, ground + h)], .045, "453e5a"))
    return out, xs


@scene("TangledMile", "bars", "Pass")
def through_the_bars(p, s):
    """The gate is down, and the soldier with the letter is on the wrong side of it. He reaches it through the bars, to a courier."""
    low = 13.42
    m = V((-30.0, -120.0, low))
    eye = V((-28.9, -116.15, low + 1.50))
    on = Place(eye, m)
    p.eye(s, eye, on(.10, 0, 1.40), 50)
    s.without("BP_Lump", "BP_Glow")
    lit(s, "Pass", 48, 32, .95)
    gate, xs = bars_of(s, -30., -120.6, 2.85, low, 17.4)
    gap = (xs[3] + xs[4]) / 2
    w = s.cast("Wayguard").clip("Idle", share=.1).at(gap + .30, -121.02, 13.5).look((gap - .75, -119.9, 0)).bow(10).nod(6).hide("Lance")
    f = courier(s, .10)
    f.clip("Guard_Idle", share=.3).at(gap - .78, -119.72, low).look((gap + .30, -120.95, 0)).bow(8).nod(4)
    give = V((gap - .16, -120.36, low + 1.36))
    way = V((-.80, .60, 0)).normalized()
    post = folded(s, give, way + V((0, 0, .06)), V((0, 0, 1)), .145)
    palm_at(w, "_l", give - way * .12 - V((0, 0, .05)), way, (0, 0, 1), .5)
    w.reach("_r", V((xs[4] + .01, -120.70, low + 1.36)), (.5, -.2, -1)).fingers("_r", .8)                 # the other hand is round a bar
    palm_at(f, "_r", give + way * .12 - V((0, 0, .05)), -way, (0, 0, 1), .5)
    palm_at(f, "_l", give + way * .16 - V((0, 0, .14)), -way, (0, 0, 1), .3)
    bag = satchel(s, f)
    others = [s.cast("Wayguard").clip("Idle", share=.3 + .2 * i).at(-30 + x, y, 13.5).look((-30 + x, -110, 0)) for i, (x, y) in enumerate(((1.55, -123.6),))]
    everybody = [w, f, *post, *bag, *gate, *others]
    p.back(everybody, lambda q: ink.grade(remembered_as(q), expose=.95), come=(0, 0, 1.05))
    p.people(others, lambda q: ink.grade(remembered_as(q), expose=.95), come=(.004, 0, 1.05), outer=1.1, inner=.5)
    behind = [*gate, f, *bag, *post]
    shot = lambda some, rest: finish(p.s.shoot(p.w, p.h, only=some, holdout=[*(o for o in s.land if not o.hide_render and o.type == "MESH"), *(q for r in rest for q in (r.objects if hasattr(r, "objects") else [r]))]), **p.finely(dict(outer=1.7, inner=.85)))
    for some, rest, tone, come in (([w], behind, lambda q: ink.grade(q, expose=1.2, sat=.6, tint="d4bcff"), (.004, 0, 1.04)), (gate, [w, f, *bag, *post], lambda q: ink.grade(remembered_as(q), expose=1.0), (.004, 0, 1.04)),
                                   ([f, *bag], [*post], lambda q: ink.grade(q, expose=1.15, sat=.62, tint="dcc4ff"), (-.006, 0, 1.035))):
        q = shot(some, rest)
        p.put(np.dstack([tone(q[..., :3]), q[..., 3]]), come)
    q = shot(post, [w, f])
    p.put(np.dstack([ITSELF(q[..., :3]), q[..., 3]]), (0, 0, 1.04))
    p.glow("ffe9f2", (give, .18, .28), (give, .05, .35), alpha=(.1, 1))
    p.drift("mote", 40, "f0ecff", .006, 6, come=(.06, -.06, 1.12))
    veil(p, 44, .10)


@scene("TangledMile", "leap", "Early")
def it_is_lost(p, s):
    """He leaps over the broken road, and his own echo behind him pushes; he gets across. But the letter flies out of his bag."""
    m = V((0, -150., 29.))
    eye = m + V((-2.4, -8.4, 1.25))
    p.eye(s, eye, m + V((.05, 0, .98)), 66)
    lit(s, "Early", 52, 38, 1.05)
    on = Set(s, m, eye, m.z)
    a = (on.r * .95 - on.d * .30).normalized()
    b = V((-a.y, a.x, 0))
    at = lambda u, w, h: m + a * u + b * w + V((0, 0, h))
    road = broken_road(s, at, -2.05, -11., -1, 3) + broken_road(s, at, 2.35, 11., 1, 8)
    f = courier(s, .10)
    f.at(*at(.95, 0, .42), tip=10).look(at(9, 0, .42)).nod(-14)
    e = courier(s, .10)
    e.at(*at(-.05, 0, .24), tip=16).look(at(9, 0, .22)).nod(-8)
    back = f.spot("spine_03") - a * .17
    for side, k in (("_r", 1), ("_l", -1)):
        e.reach(side, back - b * .11 * k, (.6 * k, 0, -1)).palm(side, (0, 1, 0), (0, 0, 1)).fingers(side, .05)
    tips = (e.spot("middle_03_r") + e.spot("middle_03_l")) / 2
    e.root.matrix_world = Matrix.Translation(a * (f.spot("spine_03") - a * .21 - tips).dot(a)) @ e.root.matrix_world
    bpy.context.view_layer.update()
    f.reach("_l", f.spot("spine_03") + a * .8 + b * .1 + V((0, 0, .35)), (-.5, 0, -1)).fingers("_l", .15)
    f.reach("_r", f.spot("spine_03") - a * .10 - b * .42 + V((0, 0, .55)), (.3, 0, -1)).fingers("_r", .15)
    bag = satchel(s, f) + scarf_ends(s, f, -a, "3f8a4c")
    ends = scarf_ends(s, e, -a, "a574f8")
    there = at(-1.30, -.60, .95)
    post = folded(s, there, a * .9 + V((0, 0, .36)) - b * .2, V((0, 0, .9)) - a * .36 + on.d * .3, .30)
    p.back([f, e, *ends, *road, *bag, *post], lambda q: ink.grade(remembered_as(q), expose=1.02), sky=ink.grade(sky(p, "c9a0ea", "5a45b4", "e6ccff", .7, .62, 9), expose=1.), without=[e, *ends, *post])
    p.people(road, lambda q: ink.grade(remembered_as(q), expose=1.08), come=(0, 0, 1.035), outer=1.4)
    p.people([f, *bag], lambda q: ink.grade(q, expose=1.2, sat=.62, tint="dcc4ff"), come=(-.03, -.010, 1.04), end=(.006, 0, 1.))
    e.paint(ghost="9f6cf5")
    p.people([e, *ends], lambda q: ink.grade(q, expose=1.16, sat=1.05, contrast=1.05, tint="dcc4ff"), come=(-.03, -.010, 1.04), end=(.006, 0, 1.), alpha=(.5, .80))
    p.glow("c79bff", (e.spot("spine_03"), .10, .30), (back, .04, .42), when=(.15, .35))
    way = [at(u, w, h) for u, w, h in ((.62, -.35, 1.25), (.10, -.45, 1.62), (-.60, -.5, 1.62), (-1.10, -.55, 1.24))]
    p.trail(curve(way, 6), "ffd9ea", .0018, strength=.55)
    p.people(post, ITSELF, come=(.075, -.04, 1.03), end=(-.012, .012, 1.), outer=1.4)
    p.glow("ffe9f2", (there, .09, .40), alpha=(0, 1))
    p.drift("mote", 40, "e6ccff", .006, 6, come=(.03, -.06, 1.10))
    veil(p, 45, .10)


# ---- before ashforge: the letter arrives --------------------------------------------------------------------------------------
def unfolded(s, at, right, up, wide=.54, seed=2):
    """The letter open, drawn on the kite's paper by crayon.py (Figures/Letter.png), with the folds still in it. Its face looks along right x up. -> the sheet"""
    from stagekit import HERE, _aov
    at, r, u = V(at), V(right).normalized(), V(up)
    u = (u - r * u.dot(r)).normalized()
    n, tall, m = r.cross(u), wide * 1500 / 1600, 36
    bend = lambda a, b: wide * (.050 * (2 * a - 1) ** 2 - .016 * abs(((a * 3) % 1) - .5) + .030 * np.sin(b * 2.4 + .4) + .022 * max(0., b - .75) * (1 - a) * 4)
    data = bpy.data.meshes.new("LetterOpen")
    data.from_pydata([tuple(at + r * (i / m - .5) * wide + u * (j / m - .5) * tall + n * bend(i / m, j / m)) for j in range(m + 1) for i in range(m + 1)], [],
                     [(j * (m + 1) + i, j * (m + 1) + i + 1, (j + 1) * (m + 1) + i + 1, (j + 1) * (m + 1) + i) for j in range(m) for i in range(m)])
    uv = data.uv_layers.new(name="UV")
    for loop in data.loops:
        uv.data[loop.index].uv = (loop.vertex_index % (m + 1)) / m, (loop.vertex_index // (m + 1)) / m
    for q in data.polygons:
        q.use_smooth = True
    mat = bpy.data.materials.new("LetterOpen")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    end, out, image = (nt.nodes.new("ShaderNode" + k) for k in ("OutputMaterial", "Emission", "TexImage"))
    image.image = bpy.data.images.load(str(HERE / "Figures/Letter.png"))
    nt.links.new(image.outputs[0], out.inputs[0])
    nt.links.new(out.outputs[0], end.inputs[0])
    flat = nt.nodes.new("ShaderNodeRGB")                    # to the ink it is one plain sheet: no lines round the crayon's strokes
    flat.outputs[0].default_value = (*lin(PAPER), 1)
    _aov(nt, flat.outputs[0])
    data.materials.append(mat)
    return s.link(bpy.data.objects.new("LetterOpen", data))


def only_thumb(g, side):
    """Of an arm (endings.only_arm) nothing but the thumb: it lies before what the hand holds, everything else behind it."""
    import bmesh
    for o in g.meshes:
        if o.hide_render:
            continue
        names = {v.index: v.name for v in o.vertex_groups}
        o.data, b = o.data.copy(), bmesh.new()
        b.from_mesh(o.data)
        deform = b.verts.layers.deform.active
        bmesh.ops.delete(b, geom=[v for v in b.verts if not (v[deform] and names[max(v[deform].items(), key=lambda q: q[1])[0]].startswith("thumb"))], context="VERTS")
        b.to_mesh(o.data)
        b.free()
    return g


GATE = V((-20, -59.7, 18.6))                                   # the last gate of the Mile; one comes up to it along -y


@scene("Ashforge", "delivers", "Mile")
def it_arrives(p, s):
    """At the gate that you have just opened stands the courier, no more than an echo. He has kept one letter until now; you take it, and he fades."""
    s.without("TM_ExitGate")
    at = lambda x, y: V((GATE.x + x, GATE.y + y, s.ground(GATE.x + x, GATE.y + y)))
    m = at(.95, 3.9)
    eye = m + V((1.75, 3.95, 1.42))
    on = Place(eye, m)
    p.eye(s, eye, on(.0, 0, 1.38), 36)
    lit(s, "Mile", 52, 32, 1.1)
    here = lambda u, d=0.: (lambda q: V((q.x, q.y, s.ground(q.x, q.y))))(on(u, d))
    q = (on(1, 0) - on(0, 0)).normalized()
    f = courier(s, .10)
    f.clip("Guard_Idle", share=.3).at(*here(-.60, .12)).look(on(3, -.7)).bow(6).nod(4)
    g = guard(s, False).clip("Guard_Idle", share=.6).at(*here(.62, .0)).look(on(-3, -.5)).nod(8)
    give = on(.0, -.06, 1.22)
    post = folded(s, give, q + V((0, 0, .05)), V((0, 0, 1)) + on.d * .30, .135)
    palm_at(f, "_r", give - q * .11 - V((0, 0, .05)), q, (0, 0, 1), .5)
    palm_at(f, "_l", give - q * .16 - V((0, 0, .11)) + on.d * .05, q, (0, 0, 1), .25)
    palm_at(g, "_l", give + q * .11 - V((0, 0, .05)), -q, (0, 0, 1), .5)
    g.reach("_r", g.spot("spine_03") + on.r * -.22 - on.d * .10 + V((0, 0, .04)), (.7, -.2, -1)).fingers("_r", .5)
    sword_on(s, g)
    bag = satchel(s, f)
    p.back([f, g, *bag, *post], come=(0, 0, 1.06))
    p.people([g], come=(.016, 0, 1.03))
    f.paint(ghost="9f6cf5")
    p.glow("b98cff", (f.spot("spine_03"), .34, .34), alpha=(1, .25))
    p.people([f, *bag], lambda a: ink.grade(a, expose=1.14, sat=.95, tint="dcc4ff"), come=(-.016, 0, 1.03), alpha=(.92, .34))
    p.people(post, ITSELF, come=(0, 0, 1.03), outer=1.4)
    p.glow("ffe9f2", (give, .10, .45), alpha=(.2, 1))
    p.drift("mote", 26, "d9b8ff", .008, 8, come=(-.02, -.07, 1.06))


@scene("Ashforge", "reads", "Mile")
def the_letter(p, s):
    """What the lost one drew. Above: all of us under the kite. Below: the great bridge, and on it a small red one who waits there. Nobody needs to read anything."""
    s.without("TM_ExitGate")
    m = V((GATE.x + 1.6, GATE.y + 4.6, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((0, 0, 1.66))
    p.eye(s, eye, eye + V((-.10, -1, -.50)), 60)
    lit(s, "Mile", 52, 34, 1.05)
    w = s.cam.matrix_world.to_3x3()
    r, u, f = (w @ V((1, 0, 0))).normalized(), (w @ V((0, 1, 0))).normalized(), (w @ V((0, 0, -1))).normalized()
    c = eye + f * .60 + u * .004
    wide = .505
    page = unfolded(s, c, r + u * .035, u - r * .035 + f * .06, wide)
    ahead = V((f.x, f.y, 0)).normalized()
    arms = []
    for second, side, k in ((False, "_l", -1), (True, "_r", 1)):
        g = guard(s, second, sword=False).clip("Guard_Idle", share=.5)
        g.at(*(m + ahead * .10 + r * .17 * k - V((0, 0, .06)))).look(m + ahead * 9 + r * .17 * k)
        edge = c + r * k * (wide / 2 - .020) - u * (.128 + .008 * k)
        palm_at(g, side, edge + f * .020, -r * k * .9 + u * .42, -f, .12, pole=(1.3 * k, -.2, -1), reach=.075)       # the fingers behind the sheet, the thumb before it
        for n in ("thumb_01", "thumb_02", "thumb_03"):      # both thumbs the same: laid slantwise over the edge
            g.rig.pose.bones[n + side].matrix_basis = Matrix()
        g.turn("thumb_01" + side, (0, 1, 0), 16 * k)
        arms.append(only_arm(g, side))
    p.back([page, *arms], lambda a: ink.grade(a, expose=.80, sat=.72), come=(0, 0, 1.03), brush=9, outer=.7, inner=0)
    there, draw = (0, -.006, 1.03), lambda some, **how: finish(s.shoot(p.w, p.h, only=some), **p.finely(dict(outer=1.9, inner=.9, **how)))
    warm = lambda a, c: np.dstack([ink.grade(a[..., :3], expose=1.04, tint=c), a[..., 3]])
    for g, c in zip(arms, ("ffe2bc", "c6f0f2")):
        p.put(warm(draw([g]), c), there)
    p.people([page], lambda a: ink.grade(a, expose=1.03), come=there, land=False, inner=0, outer=1.5)
    for g, side, c in zip(arms, ("_l", "_r"), ("fff0dc", "fff0e6")):
        p.put(warm(draw([only_thumb(g, side)]), c), there)
    p.glow("fff0d8", ((.5, .30), .55, .10), alpha=(0, 1))


# ---- right after the fights: they come to themselves ---------------------------------------------------------------------------
DREAM = lambda a: ink.grade(a, expose=1.0, sat=.30, tint="a47cff", contrast=1.05)     # what the violet had made of them


def sword_on(s, *figs):
    """scenes.slung, for all of them, when they stand as they should."""
    for g in figs:
        slung(s, g)
    return figs


def wakes(p, figs, come=(0, 0, 1.04), **how):
    """In their own colours, and over that the violet, which goes away while one looks."""
    p.people(figs, come=come, **how)
    p.people(figs, DREAM, come=come, alpha=(1, 0), dye=False, **how)
    p.glow("9a5cff", (middle_of(figs[0]), .20, .40), alpha=(1, 0), come=come)
    return p


def middle_of(f):
    q = [o.matrix_world @ V(c) for o in f.meshes if not o.hide_render for c in o.bound_box]
    return sum(q, V()) / len(q)


DRUM = "DC_Drum", "DC_Skin_l", "DC_Skin_r", "DC_Strap", "DC_Light_l", "DC_Light_r"
STAYS = "Root", "Hip", "Thigh", "Shin", "Boot", "Drum", "Skin", "Beater"


def leans(d, down=0., head=0., side=0.):
    """The Captain bows (her bones all hang on the ground, one has to take along what belongs to her trunk). side: her head turned to the left."""
    def go(bone, axis, degrees, those):
        at, back, r = d.spot(bone), d.rig.matrix_world.inverted(), Matrix.Rotation(np.radians(degrees), 3, d._axes() @ V(axis)).to_4x4()
        r = Matrix.Translation(at) @ r @ Matrix.Translation(-at)
        for n, m in {b.name: back @ r @ d.matrix(b.name) for b in d.rig.pose.bones if those(b.name)}.items():
            d.rig.pose.bones[n].matrix = m
        bpy.context.view_layer.update()
    go("Torso", (1, 0, 0), -down, lambda n: not n.startswith(STAYS))
    go("Head", (1, 0, 0), -head, lambda n: n.startswith(("Head", "Plume")))
    go("Head", (0, 0, 1), side, lambda n: n.startswith(("Head", "Plume")))
    return d


def held_clasp(s, n, at, size=.20, tilt=9.):
    """kings_b.clasp at a place of the world, its front to the camera. size: how high it is."""
    c = s.cast("Clasps").show(f"Clasp_{n}")
    o = next(m for m in c.meshes if m.name.startswith(f"Clasp_{n}"))
    q = [o.matrix_world @ V(v) for v in o.bound_box]
    mid = sum(q, V()) / 8
    ahead = s.cam.matrix_world.to_3x3() @ V((0, 0, 1))
    yaw = np.arctan2(ahead.y, ahead.x) - np.arctan2(mid.y, mid.x)
    k = size / max(max(v[i] for v in q) - min(v[i] for v in q) for i in range(3))
    c.root.matrix_world = Matrix.Translation(V(at)) @ Matrix.Rotation(np.radians(tilt), 4, ahead) @ Matrix.Rotation(yaw, 4, "Z") @ Matrix.Scale(k, 4) @ Matrix.Translation(-mid)
    bpy.context.view_layer.update()
    return c


@scene("BuriedPass", "won", "Muster")
def the_drum_is_set_down(p, s):
    """She has set the drum down. The violet leaves her, and round the place stands her whole company, as it did when they lived."""
    m = V((1.9, -3.6, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((-1.3, 6.1, 1.55))
    on = Place(eye, m)
    p.eye(s, eye, on(.0, 0, 1.42), 24)
    lit(s, "Muster", 50, 32, 1.05)
    s.without("MG_Crowd")
    d = leans(drummer(s, "LetGo", 205).at(*on(-.10, .2)).look(on(-1.3, -5)), 0, -3)
    here = lambda q: V((q.x, q.y, s.ground(q.x, q.y)))
    men = []
    for u, far in ((-1.75, 3.0), (-1.05, 3.5), (1.20, 3.3), (1.95, 2.9), (-2.6, 4.6), (-1.55, 5.4), (-.55, 5.9), (.62, 5.8), (1.65, 5.2), (2.7, 4.6), (-3.2, 7.2), (-2.1, 7.8), (-1.0, 8.2), (1.1, 8.2), (2.2, 7.7), (3.3, 7.1)):
        f = s.cast("Wayguard", tint=("eef4ff", .96)).clip("Idle", share=(.35 * len(men)) % 1)
        men.append(f.at(*here(on(u, far))).look(on(-.3, -1)))
    p.back([d, *men], without=men, come=(0, 0, 1.06))
    p.glow(GOLD, ((0, -24, 4), .14, .45), alpha=(.1, 1))
    of_snow(p, men, alpha=(0, .96), come=(0, 0, 1.045))
    wakes(p, [d], (-.008, 0, 1.03))
    p.drift("mote", 60, "ffffff", .006, 6, come=(.04, -.10, 1.12))


def crowd_of(s, aside, groups=6, seed=4):
    """The people on the stands (one mesh in the land), in groups that go out one after the other. aside: along which way, more or less. -> the groups"""
    import bmesh
    o = next(o for o in s.land if o.name.startswith("MG_Crowd"))
    b = bmesh.new()
    b.from_mesh(o.data)
    b.verts.ensure_lookup_table()
    seen, spot, one = set(), {}, {}
    for v in b.verts:
        if v.index in seen:
            continue
        todo, part = [v], []
        seen.add(v.index)
        while todo:
            q = todo.pop()
            part.append(q)
            for e in q.link_edges:
                w = e.other_vert(q)
                if w.index not in seen:
                    seen.add(w.index)
                    todo.append(w)
        c = sum((o.matrix_world @ q.co for q in part), V()) / len(part)
        near = next((k for k, at in spot.items() if (at - c).xy.length < .42 and abs(at.z - c.z) < 1.3), None)      # head, arms and cloak are pieces of their own
        if near is None:
            near = len(spot)
            spot[near] = c
        for q in part:
            one[q.index] = near
    b.free()
    r = np.random.default_rng(seed)
    at = np.array([spot[k] @ V(aside) for k in range(len(spot))])
    order = np.argsort(np.argsort(at + r.normal(0, at.std() * .55, len(at))))
    belongs = order * groups // len(order)
    out = []
    for g in range(groups):
        data = o.data.copy()
        b = bmesh.new()
        b.from_mesh(data)
        bmesh.ops.delete(b, geom=[v for v in b.verts if belongs[one[v.index]] != g], context="VERTS")
        b.to_mesh(data)
        b.free()
        data.materials.clear()
        data.materials.append(toon(bpy.data.materials.new("Crowd"), s.look, lin("c9a8ff"), ghost="b48cff"))
        q = s.link(bpy.data.objects.new("Crowd", data))
        q.matrix_world = o.matrix_world
        out.append(q)
    o.hide_render = True
    return out


@scene("BuriedPass", "bows", "Muster")
def they_go_out(p, s):
    """She bows to those who have watched her for a hundred years, and up there they go out, one after the other, like candles."""
    m = V((1.6, 1.2, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((3.4, 3.4, 1.55))
    on = Place(eye, m)
    p.eye(s, eye, on(.55, 0, 1.95), 58)
    lit(s, "Muster", 50, 32, 1.)
    groups = crowd_of(s, on.r, 7)
    d = leans(drummer(s, "LetGo", 205).hide(*DRUM).at(*on(-.78, .1)).look(on(6, 3.2)), 34, 18)
    p.back([d, *groups], without=groups, come=(0, 0, 1.06))
    bare_ = p.layers[-1]["a"]
    there = (0, 0, 1.06)
    some = [finish(s.shoot(p.w, p.h, only=[g], holdout=[o for o in s.land if not o.hide_render and o.type == "MESH"]), **p.finely(dict(outer=.8, inner=0))) for g in groups]
    everyone = some[0]
    for q in some[1:]:
        everyone = np.dstack([np.where(q[..., 3:] > everyone[..., 3:], q[..., :3], everyone[..., :3]), np.maximum(q[..., 3], everyone[..., 3])])
    p.put(np.dstack([ink.grade(everyone[..., :3], expose=1.25, tint="e6d4ff"), everyone[..., 3] * .90]), there)
    for k, q in enumerate(some[:-2]):                       # the empty seats come back over them, one group after the other
        seat = np.clip(ink.blur(q[..., 3], 2.5 * p.fine) * 6, 0, 1)
        t = .22 + .13 * k
        p.put(np.dstack([bare_[..., :3], seat]), there, when=(t, t + .09))
        yy, xx = np.nonzero(q[..., 3] > .6)
        if len(yy):                                         # what is left of each of them: a spark that rises
            pick = np.random.default_rng(k).choice(len(yy), 9)
            p.glow("ffe2a8", *((((xx[i] / p.w - .5) * p.rest + .5, (yy[i] / p.h - .5) * p.rest + .5 - .035), .012, .9) for i in pick), when=(t, t + .09), come=there)
    p.people([d], come=(-.010, 0, 1.03))
    p.drift("mote", 60, "ffffff", .006, 7, come=(.04, -.10, 1.12))


@scene("BuriedPass", "gives", "Muster")
def her_clasp(p, s):
    """What she kept: she lays the clasp of her cloak into your hand."""
    m = V((1.9, -3.6, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((.5, 3.3, 1.62))
    on = Place(eye, m)
    p.eye(s, eye, on(.05, 0, 1.53), 56)
    lit(s, "Muster", 46, 34, 1.05)
    s.without("MG_Crowd")
    d = leans(drummer(s, "LetGo", 205).hide(*DRUM).at(*on(-.66, .10)).look(on(1.6, -1.1)), 8, 14)
    g = guard(s, True).clip("Guard_Idle", share=.5).at(*on(.72, -.20)).look(on(-2, .5)).nod(-6)
    give = on(.10, -.12, 1.26)
    q = (on(1, 0) - on(0, 0)).normalized()
    c = held_clasp(s, 10, give + V((0, 0, .14)), .27)
    palm_at(g, "_l", give + q * .07 - V((0, 0, .035)), -q, (0, 0, 1), .22)
    arm(d, "_l", give - q * .22 + V((0, 0, .0)) + on.d * .05, (-.5, -.4, -1), q)
    opened_hand(d, "_l")
    sword_on(s, g)
    p.back([d, g, c], come=(0, 0, 1.06))
    p.people([g], come=(.010, 0, 1.035))
    p.people([d], come=(-.008, 0, 1.035))
    shine(p, [c], give + V((0, 0, .14)), .055, .6, come=(0, 0, 1.035))
    p.drift("mote", 40, "ffffff", .006, 8, come=(.04, -.10, 1.12))


RING = V((-30, -133, 0))                                    # where the Ram was fought, inside the gate of the pass


@scene("TangledMile", "runs_down", "Pass")
def the_clock_stands(p, s):
    """The clockwork in its horns has run down and stands still; the violet leaves it. Behind it the gate is still shut."""
    m = RING + V((-.2, 1.0, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((1.9, -5.6, 1.25))
    on = Place(eye, m)
    p.eye(s, eye, on(.34, 0, 1.50), 33)
    s.without("BP_Lump", "BP_Glow")
    lit(s, "Pass", 128, 34, 1.05)
    gate = grate(s, -30., -120.6, 2.85, 0., 17.4, 13.5)
    r = bare(s.cast("Ram").clip("Idle", share=.1), "crown").at(*on(.05, .2)).look(on(-2.6, -4.2))
    r.turn("neck", (1, 0, 0), -14).turn("head", (1, 0, 0), -10)
    p.back([r, *gate], come=(0, 0, 1.06))
    p.people(gate, come=(0, 0, 1.06), outer=1.1, inner=.5)
    wakes(p, [r], (-.006, 0, 1.03))
    for side in ("coil_l", "coil_r"):                       # the last turns of the clockwork: arcs that grow faint
        c = r.spot(side)
        for k, (rad, a, b) in enumerate(((.47, 20, 105), (.56, 140, 215), (.52, 255, 320))):
            w = np.radians(np.linspace(a, b, 14))
            line = [c + on.r * np.cos(q) * rad + V((0, 0, np.sin(q) * rad)) for q in w]
            ring(p, line, alpha=(.95, .0 if k else .25))
    p.drift("mote", 50, "ffffff", .007, 9, come=(.04, -.08, 1.12))


def ring(p, line, colour="fff0c4", width=.0042, alpha=(1, 0), come=(-.006, 0, 1.03)):
    """A thin arc round something that turned a moment ago."""
    before = len(p.layers)
    p.trail(line, colour, width, comet=False, strength=.9)
    for q in p.layers[before:]:
        q["alpha"], q["come"] = alpha, come
    return p


@scene("TangledMile", "opens", "Pass")
def the_gate_springs_open(p, s):
    """And what it was wound up for is over: the gate of the pass goes up by itself, and daylight falls in."""
    m = V((-30.0, -126.5, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((1.3, -4.6, 1.5))
    on = Place(eye, m)
    p.eye(s, eye, on(.18, 4, 2.05), 60)
    s.without("BP_Lump", "BP_Glow")
    lit(s, "Pass", 128, 30, 1.)
    r = bare(s.cast("Ram").clip("Idle", share=.1), "crown").at(*on(-1.75, .6)).look(on(.6, 7))
    you = [guard(s, b).clip("Guard_Idle", share=.3 + .4 * b).at(*on(1.05 + .72 * b, .5 + .25 * b)).look(on(.4, 9)) for b in (False, True)]
    sword_on(s, *you)
    grip_strip(s, you[0], wind=(.3, .1))
    everybody = [r, *you]
    there = (0, 0, 1.05)
    for step, low in enumerate((0., 2.9)):
        gate = grate(s, -30., -120.6, 2.85, low, 17.4, 13.5)
        a = finish(s.shoot(p.w, p.h, behind=[*gate, *everybody]), **p.finely(dict(bg="000000", brush=3.2, outer=1.1, inner=.6, far=45, haze=s.haze)))
        q = finish(s.shoot(p.w, p.h, only=gate, holdout=[o for o in s.land if not o.hide_render and o.type == "MESH"]), **p.finely(dict(outer=1.5, inner=.8)))
        p.put(ink.over(a, q), there, when=None if step == 0 else (.28, .46))
        away(gate)
    out = V((-30, -119.5, 15.6))
    p.glow("fff0c4", (out, .30, .75), (out + V((0, 0, -1.6)), .22, .45), when=(.30, .60), come=there)
    p.people([r], come=(-.012, 0, 1.03))
    p.people(you, come=(.014, 0, 1.03))
    p.drift("mote", 50, "fff4dc", .007, 10, come=(.02, -.06, 1.12))


@scene("TangledMile", "gives", "Pass")
def it_bows_its_head(p, s):
    """It lays its heavy head down before you, and between the horns you find the point of the crown."""
    m = RING + V((.0, .6, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((1.2, -3.7, 1.30))
    on = Place(eye, m)
    p.eye(s, eye, on(.10, 0, 1.15), 52)
    s.without("BP_Lump", "BP_Glow")
    lit(s, "Pass", 118, 34, 1.05)
    gate = grate(s, -30., -120.6, 2.85, 2.9, 17.4, 13.5)
    r = bare(s.cast("Ram").clip("Idle", share=.1), "crown").at(*on(-1.25, .35)).look(on(3.0, -.9))
    r.turn("neck", (1, 0, 0), -22).turn("head", (1, 0, 0), -16)
    g = guard(s, False).clip("Guard_Idle", share=.5).at(*on(1.06, -.05)).look(on(-3, .2)).bow(10).nod(6)
    head = r.spot("head")
    give = head + on.r * .56 + V((0, 0, .36)) - on.d * .12
    c = shard(s, 5, give, 1.9)
    palm_at(g, "_l", give + on.r * .10 - V((0, 0, .16)), -on.r, (0, 0, 1), .25)
    palm_at(g, "_r", give + on.r * .10 - V((0, 0, .18)) - on.d * .10, -on.r, (0, 0, 1), .25)
    sword_on(s, g)
    p.back([r, g, c, *gate], come=(0, 0, 1.06))
    p.people(gate, come=(0, 0, 1.06), outer=1.1, inner=.5)
    p.people([r], come=(-.010, 0, 1.035))
    p.people([g], come=(.010, 0, 1.035))
    shine(p, [c], give, .09, come=(0, 0, 1.035))
    p.drift("mote", 50, "ffffff", .007, 11, come=(.04, -.08, 1.12))


# ---- you two, before the muster ground: his table ------------------------------------------------------------------------------
def forlorn(a):
    """The king's room after a hundred winters: hardly any colour, and cold light."""
    return ink.grade(a, expose=1.45, sat=.42, tint="d3e2ff")


def old_room(s):
    """His room as it is today: no candles, snow in the corners. -> what lies about"""
    chamber(s, "Sky_Day", moon=1.7, fire=0.)
    s.without("Room_Candles", "Room_Stands")
    s.lamp((-2.0, -.6, 3.6), "dfe8ff", 260, 1.)
    s.lamp((1.2, 5.6, 3.4), "f2f4ff", 300, .8)
    return []


def heap(s, at, wide, deep, high, seed=0, colour="eef3ff", n=26, hole=None):
    """Snow that lies on something: a lumpy cover that is thin at its rim. hole(x, y): how much of it is swept away there (0 to 1)."""
    r = np.random.default_rng(seed)
    at = V(at)
    lumps = [(r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(.25, .6), r.uniform(.4, 1.)) for _ in range(14)]
    verts, keep = [], []
    for j in range(n + 1):
        for i in range(n + 1):
            x, y = 2 * i / n - 1, 2 * j / n - 1
            edge = min(1., (1 - max(abs(x), abs(y))) * 5)
            h = .35 + sum(k * np.exp(-((x - a) ** 2 + (y - b) ** 2) / (q * q)) for a, b, q, k in lumps) * .32
            gone = hole(x, y) if hole else 0.
            jag = .045 * np.sin(9 * x + 5 * y + seed) * (1 - edge)
            verts.append(tuple(at + V((x * wide * (1 + jag), y * deep * (1 + jag), high * h * edge ** .6 * (1 - gone)))))
            keep.append(gone < .93)
    row = n + 1
    data = bpy.data.meshes.new("Snow")
    data.from_pydata(verts, [], [q for j in range(n) for i in range(n) for q in [(j * row + i, j * row + i + 1, (j + 1) * row + i + 1, (j + 1) * row + i)] if all(keep[v] for v in q)])
    for q in data.polygons:
        q.use_smooth = True
    data.materials.append(toon(bpy.data.materials.new("Snow"), look(shade="8f9cd0"), lin(colour)))
    return s.link(bpy.data.objects.new("Snow", data))


def tipped(parts, about, axis, degrees, shift=(0, 0, 0)):
    """Something that has fallen over."""
    m = Matrix.Translation(V(about) + V(shift)) @ Matrix.Rotation(np.radians(degrees), 4, axis) @ Matrix.Translation(-V(about))
    for o in parts:
        o.matrix_world = m @ o.matrix_world
    return parts


def his_map(s, *more):
    m = s.cast("Map")
    m.show("Map_Sheet", *(f"Map_{n}" for n in ("Coast", "Pans", "Wood", "March", "Pass", "Forge", "Fen", "Capital")), *(f"Map_{n}_{i + 1}" for i in range(3) for n in ("Tangle", "Stain")), *more)
    return m.at(0, 2.02, .925, size=1.22)


@scene("MusterGround", "table", "Room")
def the_same_table(p, s):
    """The same table today, under snow and dust in the empty hall. You two sweep it clean with your hands: his map, and the valley crossed out in red."""
    p.eye(s, (-.55, -1.10, 2.55), (.02, 2.35, 1.16), 46)
    lying = old_room(s)
    for x, y, yaw, cloth, axis, deg, shift in ((1.72, .95, 130, "7d7f92", "X", 92, (.25, -.1, .26)), (-1.95, 2.9, -60, "8a8494", "Y", -88, (-.2, .2, .26))):
        lying += tipped(chair(s, x, y, yaw, cloth, "6b5a58"), (x, y, 0), axis, deg, shift)
    lying += [heap(s, (-2.5, 4.6, 0), 1.5, .9, .42, 3), heap(s, (2.2, 4.9, 0), 1.7, .7, .36, 4), heap(s, (2.4, 1.2, 0), .9, .9, .16, 5), heap(s, (.05, 5.72, 1.52), .95, .16, .12, 6)]
    m = his_map(s, "Map_X")
    sweep = lambda x, y: float(np.clip(1.32 - ((x + .02) ** 2 / .86 ** 2 + (y + .02) ** 2 / .88 ** 2) ** 1.5 + .10 * np.sin(7 * x + 2) * np.sin(6 * y), 0, 1))
    full = heap(s, (0, 2.02, .93), 1.19, .74, .15, 8, n=84)
    draw = lambda: ink.over(finish(s.shoot(p.w, p.h, behind=[*lying, *you, m, *now]), **p.finely(dict(bg="000000", brush=3.2, outer=1.1, inner=.6))), np.dstack([(q := finish(s.shoot(p.w, p.h, only=[*lying, m, *now], holdout=[o for o in s.land if not o.hide_render and o.type == "MESH"]), **p.finely(dict(outer=1.3, inner=.7))))[..., :3], q[..., 3]]))
    you, now = [], [full]
    before = forlorn(draw())
    away([full])
    now = [heap(s, (0, 2.02, .93), 1.19, .74, .15, 8, n=84, hole=sweep)]
    for second, x, y, hands in ((False, -.50, 2.98, ((-.26, 2.16), (-.66, 2.22))), (True, .56, 3.00, ((.74, 2.24), (.36, 2.10)))):
        g = guard(s, second).clip("Guard_Idle", share=.3 + .3 * second).at(x, y, 0, yaw=180).bow(38, 4 - 8 * second).nod(4)
        for side, (hx, hy) in zip(("_r", "_l"), sorted(hands)):
            g.reach(side, (hx, hy + .08, 1.005), (.5 if side == "_r" else -.5, -.3, .6)).palm(side, (0, 1, -.05), (0, 0, -1)).fingers(side, .05)
        you += sword_on(s, g)
    grip_strip(s, you[0], wind=(-.3, .1))
    after = draw()
    top, paper = table_mask(p, s, now + [m], you), table_mask(p, s, [m], [*you, *now])[..., None]
    p.put(before, (0, 0, 1.03))
    clean = ink.grade(after, expose=1.12, sat=.92, tint="eef2ff") * paper + forlorn(after) * (1 - paper)      # the snow keeps its cold light, the map has its colours
    p.put(np.dstack([clean, top]), (0, 0, 1.03), when=(.14, .66), drawn=True)
    p.people(you, lambda a: ink.grade(a, expose=1.12), come=(.02, 0, 1.03), end=(0, 0, 1.))
    p.drift("mote", 60, "ffffff", .008, 12, come=(.03, -.07, 1.10))


def table_mask(p, s, things, others):
    """Where these things are seen, with soft edges."""
    a = finish(s.shoot(p.w, p.h, only=things, holdout=[*(o for o in s.land if not o.hide_render and o.type == "MESH"), *(o for f in others for o in (f.objects if hasattr(f, "objects") else [f]))]), **p.finely(dict(outer=0, inner=0)))[..., 3]
    return np.clip(ink.blur(np.maximum(a, 0), 3 * p.fine) * 1.6 - .1, 0, 1)


@scene("MusterGround", "pieces", "Room")
def half_a_crown(p, s):
    """Round the red cross you lay what you have won so far: four points stand in a bow, and it is half a crown."""
    p.eye(s, (.13, .36, 1.98), (-.02, 1.66, 1.02), 43)
    old_room(s)
    m = his_map(s, "Map_X")
    c = crown(s, pieces=4).at(.02, 1.53, .965, size=2.05)
    parts = {o.name.split(".")[0]: o for o in c.meshes if not o.hide_render}
    last = parts["Crown_4"]
    last_at = sum((last.matrix_world @ V(v) for v in last.bound_box), V()) / 8
    g = guard(s, False, sword=False).clip("Guard_Idle", share=.5).at(-.55, 1.04, 0).look((-.1, 1.7, 0)).bow(14)
    palm_at(g, "_r", last_at + V((-.030, -.045, .005)), (.62, .72, -.22), (.72, -.62, 0), .50, pole=(.9, -.2, .1), reach=.085)
    g = only_arm(g, "_r")
    rest = [o for n, o in parts.items() if n != "Crown_4"]
    p.back([m, g, *parts.values()], lambda a: ink.grade(a, expose=1.35, sat=.6, tint="e4ecff"), come=(0, 0, 1.03))
    p.people([m], lambda a: ink.grade(a, expose=1.1, sat=.95), come=(0, 0, 1.03), outer=1.5)
    at = V((.02, 1.53, 1.02))
    p.glow(GOLD, (at, .26, .40), alpha=(.2, 1))
    p.people(rest, golden, come=(0, 0, 1.03), outer=1.6)
    p.people([last], golden, come=(-.10, -.02, 1.06), outer=1.6)
    p.people([g], lambda a: ink.grade(a, expose=1.1), come=(-.10, -.02, 1.06))
    p.glow("fff0c0", (last_at, .05, .40), when=(.42, .55))
    p.glow("ffd27a", (at, .16, .35), when=(.5, .8))


# ---- you two, before the pass: one of you would rather stay ---------------------------------------------------------------------
@scene("BuriedPass", "quiet", "Muster")
def nobody_is_left(p, s):
    """Snow falls on empty stands. One of you has sat down on the drum and doesn't want to go on; the other holds out a hand."""
    m = V((.6, -2.0, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((2.3, 5.9, 1.45))
    on = Place(eye, m)
    p.eye(s, eye, on(.02, 0, 1.12), 47)
    lit(s, "Muster", 62, 30, .95)
    s.without("MG_Crowd")
    here = lambda q: V((q.x, q.y, s.ground(q.x, q.y)))
    d = drummer(s, "LetGo", 205).hide("DC_Body", "DC_Mantle", "DC_Heart", "DC_Strap").at(*here(on(.0, 0))).look(on(.9, -6))
    drum = next(o for o in d.meshes if o.name.startswith("DC_Drum"))
    mid = sum((drum.matrix_world @ V(c) for c in drum.bound_box), V()) / 8
    d.at(*(here(on(-.85, .1)) + d.root.matrix_world.translation - V((mid.x, mid.y, d.root.matrix_world.translation.z))))
    mid = sum((drum.matrix_world @ V(c) for c in drum.bound_box), V()) / 8
    b = guard(s, True, sword=False).clip("Guard_Idle", share=.5)
    way = on(.5, -3) - on(0, 0)
    yaw = np.degrees(np.arctan2(-way.x, way.y))
    seat = mid + way.normalized() * .10
    sits(b, seat.x, seat.y, m.z + .80, 1., yaw)
    b.bow(24).nod(22)
    for side, k in (("_r", 1), ("_l", -1)):
        b.reach(side, b.spot("calf" + side) + V((0, 0, .10)) + b._axes() @ V((-.10 * k, -.02, 0)), (.8 * k, .1, -.2)).palm(side, (-.45 * k, .6, -.5), (0, 0, -1)).fingers(side, .35)
    a = guard(s, False).clip("Guard_Idle", share=.3).at(*here(on(.50, -.22))).look(on(-1.9, .55)).bow(8).nod(8)
    offer = a.spot("spine_03") + (b.spot("Head") - a.spot("spine_03")).normalized() * .60 - V((0, 0, .16))
    palm_at(a, "_l", offer, (b.spot("spine_03") - offer).normalized(), (0, 0, 1), .12)
    sword_on(s, a)
    grip_strip(s, a, wind=(.5, .2))
    p.back([d, a, b], lambda q: ink.grade(q, expose=1.02, sat=.86), come=(0, 0, 1.06))
    p.people([d, b], come=(-.008, 0, 1.035))
    p.people([a], come=(.012, 0, 1.035))
    p.drift("mote", 150, "ffffff", .010, 13, come=(.03, .16, 1.10))
    p.drift("mote", 40, "ffffff", .015, 14, come=(.05, .24, 1.14))


# ---- you two, before the tangled mile: who waited here ----------------------------------------------------------------------------
def chalk_hand(s, at, right, up, size, colour, left=False, tilt=0., r=.0055):
    """A hand drawn round on a wall, as children do it. at: the middle of its palm; size: wrist to the middle finger's tip. -> its line"""
    at, a, b = V(at), V(right).normalized(), V(up).normalized()
    w = np.radians(tilt)
    a, b = a * np.cos(w) + b * np.sin(w), b * np.cos(w) - a * np.sin(w)
    out = [(-.17, -.42), (-.20, -.20), (-.24, -.02)]
    for x, y, lean, tall, wide in ((-.185, .06, 25, .30, .046), (-.066, .11, 8, .39, .050), (.062, .10, -9, .36, .048), (.172, .04, -27, .26, .040)):
        q = np.radians(lean)
        u, v = np.array([-np.sin(q), np.cos(q)]), np.array([np.cos(q), np.sin(q)])
        foot = np.array([x, y])
        out += [tuple(foot - v * wide), *(tuple(foot + u * tall + u * np.sin(e) * wide * 1.1 - v * np.cos(e) * wide) for e in np.linspace(0, np.pi, 6)), tuple(foot + v * wide)]
    out += [(.215, -.06), (.27, -.02), (.37, .09), (.425, .12), (.455, .075), (.41, -.01), (.31, -.15), (.19, -.27), (.16, -.42)]
    k = -1 if left else 1
    return stick(s, [at + a * x * k * size + b * y * size for x, y in out], r, colour)


def stone_wall(s, x0, x1, y, z0, z1, seed=3, colours=("8a8296", "7d768c", "958c9c", "857b8a")):
    """Large stones in rows, their fronts at y looking along -y. -> its parts"""
    q, out, z = np.random.default_rng(seed), [], z0
    while z < z1 - .05:
        h = min(q.uniform(.52, .66), z1 - z)
        x = x0 - q.uniform(0, .5)
        while x < x1 - .02:
            w = min(q.uniform(.75, 1.15), x1 - x)
            out.append(box(s, (x + w / 2, y + .25 + q.uniform(-.012, .012), z + h / 2), (w - .022, .5, h - .022), colours[q.integers(len(colours))]))
            x += w
        z += h
    return out


@scene("TangledMile", "hands", "Pass")
def who_waited_here(p, s):
    """You go out through the gate. On its inner side there are hands, drawn round in chalk, large and small, high and low: of all who waited here, and it stayed shut. One of you lays a hand on a small one."""
    low = 13.45
    wall = -121.95
    eye = V((-32.15, -125.6, low + 1.42))
    p.eye(s, eye, V((-33.35, wall, low + 1.40)), 47)
    s.without("BP_Lump", "BP_Glow")
    lit(s, "Pass", 138, 34, 1.05)
    stones = stone_wall(s, -37.4, -32.95, wall, low - .25, low + 3.3)
    gate = grate(s, -30., -120.6, 2.85, 3.0, 17.4, 13.5)
    chalks, q = [], np.random.default_rng(12)
    touched = V((-33.72, wall - .02, low + 1.13))
    spots = [(touched.x, touched.z - low, .135, "ffffff", True, -6)]
    for x, z, size in ((-33.36, 1.10, .145), (-33.30, .78, .125), (-34.62, 1.38, .17), (-33.42, 1.42, .175), (-34.95, 1.50, .20), (-33.18, 1.86, .215), (-33.72, 1.92, .225), (-34.38, 2.08, .22), (-35.05, 1.74, .205), (-34.92, 1.02, .15), (-33.66, .76, .12),
                       (-34.55, .66, .115), (-33.05, 1.44, .15), (-35.35, 1.30, .18), (-34.85, 2.32, .23), (-33.38, 2.32, .225), (-35.55, 2.02, .21), (-35.3, .72, .13), (-33.98, 2.42, .22)):
        spots.append((x, z, size, ("ffffff", "fff0d8", "ffdbe4", "dcecff")[q.integers(4)], bool(q.integers(2)), q.uniform(-16, 16)))
    for x, z, size, colour, left, tilt in spots:
        chalks.append(chalk_hand(s, (x, wall - .022, low + z), (1, 0, 0), (0, 0, 1), size, colour, left, tilt, .0055 + .016 * size))
    a = guard(s, False).clip("Guard_Idle", share=.3).at(-33.87, wall - .36, low).look((-33.20, wall + .25, 0)).bow(12).nod(12)
    palm_at(a, "_r", V((-33.86, wall - .16, low + 1.02)), (-.3, .05, 1), (0, 1, 0), .0, pole=(.3, -.2, -1))      # at first the hand is held back before the chest, where the body hides it
    b = guard(s, True).clip("Guard_Idle", share=.7).at(-32.15, wall - .15, low).look((-33.4, wall - .9, 0)).nod(2)
    sword_on(s, a, b)
    grip_strip(s, a, wind=(.4, .15))
    everybody = [a, b, *stones, *gate, *chalks]
    p.back(everybody, come=(0, 0, 1.05))
    p.glow("fff0c4", (V((-30.6, -119.5, low + 1.6)), .26, .55), come=(0, 0, 1.05))
    p.people(gate, come=(0, 0, 1.05), outer=1.1, inner=.5)
    p.people(stones, lambda c: ink.grade(c, expose=1.02, sat=.9), come=(0, 0, 1.05), outer=1.3, inner=.9)
    lines = finish(s.shoot(p.w, p.h, only=chalks, holdout=[]), **p.finely(dict(outer=0, inner=0)))
    from crayon import grain
    lines[..., 3] *= np.clip((.92 - grain(p.w, p.h, 5)) * 4 + .35, 0, 1)      # chalk takes on a rough stone only here and there
    p.put(lines, (0, 0, 1.05), alpha=(.55, 1))
    p.people([b], come=(.014, 0, 1.03))
    p.people([a], come=(-.010, 0, 1.03))
    palm_at(a, "_r", touched + V((-.015, -.030, -.075)), (.12, .05, 1), (0, 1, 0), .0, pole=(.8, -.3, -1))
    p.people([a], come=(-.010, 0, 1.03), alpha=(0, 1), when=(.24, .36))      # then it lies on the small one, and that one begins to shine
    p.glow("fff4dc", (touched, .07, .35), alpha=(0, 1), when=(.36, .7))
    p.drift("mote", 50, "ffffff", .007, 15, come=(.04, -.08, 1.12))


# ---- you two, before ashforge: the letter by the fire ------------------------------------------------------------------------------
@scene("Ashforge", "fire", "Mile")
def by_the_fire(p, s):
    """Night, a small fire. One of you holds the letter to the heart, the other has turned away. Then there is a hand on a shoulder."""
    s.without("TM_ExitGate")
    m = V((GATE.x + 2.4, GATE.y + 5.6, 0))
    m.z = s.ground(m.x, m.y)
    eye = m + V((1.3, 4.2, 1.30))
    on = Place(eye, m)
    p.eye(s, eye, on(.0, 0, .86), 46)
    s.sun(.9, "8fa4ff", 120, 46)
    s.air("4450a0", .55)
    hearth = on(.0, -.75)
    s.lamp(hearth + V((0, 0, .42)) + on.d * .1, "ff9a40", 46, .12)
    s.lamp(hearth + V((0, 0, .30)) - on.d * .5, "ff8a38", 18, .1, shadow=False)
    seat = log(s, on(-1.25, .62, .20), on(1.45, .62, .20), .21, bark="5a3a30")
    turn = np.degrees(np.arctan2(on.d.x, -on.d.y))
    wood = [stick(s, [hearth + on.r * np.cos(a) * .30 + on.d * np.sin(a) * .24 + V((0, 0, .03)), hearth + V((0, 0, .22))], .035, "5d3a2c") for a in np.linspace(0, 6.283, 7)[:-1]]
    stones = [ball(s, hearth + on.r * np.cos(a) * .40 + on.d * np.sin(a) * .32 + V((0, 0, .04)), .085, "6a6480", detail=1) for a in np.linspace(.3, 6.58, 10)[:-1]]
    fire = flames(s, hearth + V((0, 0, .06)), on, .20, .52, 4)

    def sitting(second, u, yaw):
        g = guard(s, second, sword=False).clip("Guard_Idle", share=.3 + .4 * second)
        return sits(g, *on(u, .50).xy, m.z + .42, 1., yaw)
    a = sitting(False, -.42, turn - 8).bow(10).nod(18, -6)
    heart = a.spot("spine_03") + a._axes() @ V((.02, .175, .02))
    post = folded(s, heart, a._axes() @ V((1, .12, .10)), a._axes() @ V((0, .22, 1)), .125, sealed=False)
    palm_at(a, "_r", heart + a._axes() @ V((.075, .030, -.045)), a._axes() @ V((-.80, .05, .45)), a._axes() @ V((0, -1, 0)), .15)
    palm_at(a, "_l", heart + a._axes() @ V((-.085, .030, -.075)), a._axes() @ V((.80, .05, .40)), a._axes() @ V((0, -1, 0)), .15)
    night = sky(p, "4a4fa0", "1a1c52", "3a3f8c", .5, .75, 6)
    from scenes import moon
    night = moon(p, night, (.86, .14), .035)
    dim = lambda q: ink.grade(q, expose=1.28, sat=1.0)

    def whole(b):
        back = finish(s.shoot(p.w, p.h, behind=[a, b, *post, *seat, *wood, *stones, *fire]), **p.finely(dict(brush=3.2, outer=1.1, inner=.6, far=45)))
        back = ink.over(night, back)
        for some, line in (([*seat, *wood, *stones, *fire], 1.2), ([a, b], 1.7), (post, 1.3)):
            rest = [o for t_ in ([a, b] if some is post else [*fire, *wood, *stones, *post] if line > 1.5 else [a, b]) for o in (t_.objects if hasattr(t_, "objects") else [t_])]
            holes = [o for o in s.land if not o.hide_render and o.type == "MESH"]
            back = ink.over(back, finish(s.shoot(p.w, p.h, only=some, holdout=holes + rest), **p.finely(dict(outer=line, inner=line / 2))))
        return dim(back)

    def own_colours(b, when=None):
        """The cloth once more, white for the players' own colours, as light as `whole` has made it."""
        put = p.put
        p.put = lambda cloth, *way, **how: put(np.dstack([dim(cloth[..., :3]), cloth[..., 3]]), *way, **how)
        cloaks(p, s, [a, b], [*wood, *stones, *fire, *post], when, outer=1.7)      # not the log: `whole` lays you two over it as well
        del p.put
    b = sitting(True, 1.02, turn - 62).bow(10).nod(8, -22)
    for side, k in (("_r", 1), ("_l", -1)):
        b.reach(side, b.spot("calf" + side) + V((0, 0, .09)) + b._axes() @ V((-.06 * k, -.06, 0)), (.9 * k, .1, -.2)).fingers(side, .35)
    p.put(whole(b), (0, 0, 1.05))
    own_colours(b)
    away([b])
    b = sitting(True, .34, turn + 14).bow(8).nod(8, 24)
    b.reach("_l", b.spot("calf_l") + V((0, 0, .09)) + b._axes() @ V((.06, -.06, 0)), (-.9, .1, -.2)).fingers("_l", .35)
    top = a.spot("upperarm_l" if (a.spot("upperarm_l") - b.spot("spine_03")).length < (a.spot("upperarm_r") - b.spot("spine_03")).length else "upperarm_r")
    near = "_r" if (b.spot("upperarm_r") - top).length < (b.spot("upperarm_l") - top).length else "_l"
    palm_at(b, near, top + V((0, 0, .060)) - on.d * .075 + on.r * .03, -on.r * .9 - on.d * .35 - V((0, 0, .25)), (0, 0, -1), .30, pole=(.9 if near == "_r" else -.9, -.5, -.6))
    p.put(whole(b), (0, 0, 1.05), when=(.48, .62))
    own_colours(b, (.48, .62))
    p.glow("ff9a40", (hearth + V((0, 0, .30)), .30, .55), (hearth + V((0, 0, .25)), .10, .6), come=(0, 0, 1.05))
    p.drift("ember", 24, "ffb060", .008, 16, come=(.02, -.10, 1.10), add=True)


# ---- before the muster ground: and he stays alone with his map ------------------------------------------------------------------------
@scene("MusterGround", "king", "Room")
def alone_with_his_map(p, s):
    """The same room, later: every chair is empty, and he bends over his map alone. On the next page you two stand where he stood, and it is the same map."""
    p.eye(s, (-1.95, -2.15, 2.45), (.08, 2.30, 1.22), 47)
    chamber(s, "Sky_Night", moon=1.25, fire=.0)
    s.without("Room_Candles", "Room_Stands")
    things = []
    for x, y, yaw, cloth in SEATS[:4]:
        things += chair(s, x, y, yaw, cloth)
    for x, y, over in ((-1.02, 1.42, 0), (.98, 1.30, 1), (1.08, 2.50, 0)):
        things += cup(s, x, y, .925, over)
    m = his_map(s, "Map_X")
    wax = V((.92, 1.98, .935))
    light = [stick(s, [wax, wax + V((0, 0, .20))], .035, "f2e6c8"), ball(s, wax + V((0, 0, .262)), (.018, .018, .042), "ffdf8a", glow=2.)]
    s.lamp(wax + V((-.05, -.05, .36)), "ffb060", 34, .06)
    k, c = king(s, age=3)
    k.at(.02, 3.10, 0, yaw=180).bow(28, 4).nod(-14, 14)
    for side, hx, hy in (("_r", -.40, 2.46), ("_l", .44, 2.40)):
        k.reach(side, (hx, hy + .08, 1.00), (.5 if side == "_r" else -.5, -.3, .4)).palm(side, (.1, 1, -.05), (0, 0, -1)).fingers(side, .12)
    put_on(k, c)
    everybody = [k, c, m, *things, *light]
    p.back(everybody, lambda q: ink.grade(remembered_as(q), expose=1.16), come=(0, 0, 1.05))
    p.people([m], lambda q: ink.grade(q, expose=1.05, sat=.70, tint="ecd0ff"), come=(0, 0, 1.05), outer=1.4)
    p.people([k], lambda q: ink.grade(q, expose=1.25, sat=.82, tint="eed4ff"), come=(0, 0, 1.045))
    p.people([c], golden, come=(0, 0, 1.045))
    p.people([*things, light[0]], lambda q: ink.grade(q, expose=1.45, sat=.65, tint="ccb2ff"), come=(-.008, .004, 1.035))
    p.people([light[1]], come=(-.008, .004, 1.035), outer=0, inner=0)
    p.glow("ffc060", (wax + V((0, 0, .28)), .20, .55), (wax + V((0, 0, .28)), .045, .6), come=(-.008, .004, 1.035))
    p.drift("mote", 30, "d9ccff", .005, 17, come=(.03, .04, 1.08))
    veil(p, 47, .10)


# ---- the land at the end of each comic: as it was, and now the strip of the kite's tail is on the sword ---------------------------------
def with_strip(make):
    """A picture of journey.py or kings_a.py in which you two are seen from behind: the first of you has the strip on the grip (kings_a.grip_strip)."""
    def drawn(p, s):
        names = make.__globals__
        before = names["from_behind"]

        def behind(*a, **how):
            you = before(*a, **how)
            grip_strip(s, you[0])
            return you
        names["from_behind"] = behind
        try:
            return make(p, s)
        finally:
            names["from_behind"] = before
    return drawn


for stage_ in ("MusterGround", "BuriedPass", "TangledMile", "Ashforge"):
    land_, make_ = BOOK[stage_, "land"]
    scene(stage_, "land", land_)(with_strip(make_))
