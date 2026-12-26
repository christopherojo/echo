"""Before Awakening: the good king, the valley he had to give up, the murder, and what became of the crown."""
import numpy as np

import inkkit as ink
from drawing import finish
from inkkit import F, smooth
from scenes import crown, faced, flatly, GOLD, golden, hood, friend, king, lit, look, lost, moon, MOON, put_on, scene, sheet, sky, skyline, slung, stick, thorns, turned, V, wield


# ---- the crown's light --------------------------------------------------------------------------------------------------
def _bow(points, n):
    """Points of the map as a closed or open curve, rounded, n places evenly along it."""
    q = np.array(points, float)
    more = np.vstack([2 * q[0] - q[1], q, 2 * q[-1] - q[-2]])
    t = np.linspace(0, len(q) - 1, n * 4)
    i = np.minimum(t.astype(int), len(q) - 2)
    u = (t - i)[:, None]
    a, b, c, d = (more[i + k] for k in range(4))
    out = .5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3)
    far = np.r_[0, np.cumsum(np.hypot(*np.diff(out, axis=0).T))]
    s = np.linspace(0, far[-1], n)
    return np.c_[np.interp(s, far, out[:, 0]), np.interp(s, far, out[:, 1])]


# How far the crown's light reaches on the king's map: round the whole land but the valley, before which it stands like a wall.
SHORE = _bow([(.40, -.475), (.62, -.385), (.755, -.17), (.70, .02), (.72, .235), (.585, .465), (.32, .545), (.04, .575), (-.255, .545), (-.535, .455), (-.705, .235), (-.725, .02), (-.60, -.21), (-.665, -.435), (-.42, -.460), (-.335, -.475)], 420)
WALL = _bow([(-.335, -.475), (-.33, -.33), (-.235, -.195), (-.115, -.125), (.02, -.105), (.155, -.125), (.285, -.195), (.395, -.33), (.40, -.475)], 190)


def curtain(p, points, high, strength=1., colour="ffb21e", core="fff2bd", thick=.0030):
    """A wall of golden light that stands up from points of the world, `high` metres, dense at its foot. -> a picture with alpha"""
    a, c = np.zeros((p.h, p.w), F), np.zeros((p.h, p.w), F)
    up = np.linspace(0, 1, 46)
    feet = np.array([(*p.on(V(q)), *p.on(V(q) + V((0, 0, high)))) for q in points])
    n = max(2, int(3 * p.w / len(feet)))
    for (x0, y0, x1, y1), (u0, v0, u1, v1) in zip(feet, feet[1:]):
        if max(abs(u0 - x0), abs(v0 - y0)) > .2:            # where the light is broken off
            continue
        k = np.linspace(0, 1, n)[:, None]
        x, y = (x0 + (u0 - x0) * k) + ((x1 + (u1 - x1) * k) - (x0 + (u0 - x0) * k)) * up, (y0 + (v0 - y0) * k) + ((y1 + (v1 - y1) * k) - (y0 + (v0 - y0) * k)) * up
        i, j = (y * p.h).astype(int), (x * p.w).astype(int)
        ok = (i >= 0) & (i < p.h) & (j >= 0) & (j < p.w)
        np.maximum.at(a, (i[ok], j[ok]), np.broadcast_to((1 - up) ** 1.2, x.shape)[ok].astype(F))
        ok &= np.broadcast_to(up < .001, x.shape)
        np.maximum.at(c, (i[ok], j[ok]), 1)
    a = ink.blur(a, 1.4 * p.fine)
    w = thick * p.w
    line = np.clip(ink.blur(c, w * .5) * w * 1.5, 0, 1)
    soft = np.clip(ink.blur(c, w * 2.6) * w * 3.4, 0, 1)
    m = 1 - (1 - a * .62) * (1 - line) * (1 - soft * .62)
    return np.dstack([ink.rgb(colour) + (ink.rgb(core) - ink.rgb(colour)) * line[..., None], np.clip(m * strength, 0, 1)]).astype(F)


def ablaze(a):
    """The crown while it shines."""
    return ink.grade(np.clip(a, 0, 1) ** .55, sat=1.55, tint="ffdf8c", expose=1.12)


def on_table(points, high=.004):
    return [(x * 1.22, 2.02 + y * 1.22, .925 + high * 1.22) for x, y in points]


def ring_of_light(p, come, shore=True, wall=True, high=.045, **how):
    """The crown's light on the map on the table."""
    if shore:
        p.painting(curtain(p, on_table(SHORE), high), come=come, **how)
    if wall:
        p.painting(curtain(p, on_table(WALL), high * 1.5, thick=.0042), come=come, **how)
    return p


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
    """The king's map: over the castle the crown, round the land its light, and what grows in the valley comes as far as that and no further."""
    come = (0, 0, 1.05)
    p.eye(s, (.02, .42, 2.62), (.02, 1.95, .93), 49.5)
    chamber(s, moon=.7, fire=.6)
    m = spread_map(s, 0)
    s.lamp((-.2, .9, 2.3), "ffce90", 17, .3)
    c = crown(s).at(.024, 2.05, 1.185, size=.72, tip=-14)
    s.lamp((.02, 1.90, 1.36), "ffc048", 2.2, .04)
    p.back([c], come=come, outer=1.3)
    p.people([m], come=come)
    p.glow("ffc04a", ((.02, 2.16, .95), .50, .26), alpha=(.6, 1))
    for i in range(3):
        t = s.cast("Map").show(*(f"Map_{q}_{j + 1}" for j in range(i + 1) for q in ("Tangle", "Stain")), *(["Map_Valley"] if i < 2 else [])).at(0, 2.02, .925, size=1.22)
        p.people([t], come=come, when=(.16 + .20 * i, .28 + .20 * i))
    ring_of_light(p, come)
    # Where the thorns touch the light they burn.
    p.glow("fff0b0", *(((x * 1.22, 2.02 + y * 1.22, .95), .055, .85) for x, y in WALL[14:-14:20]), when=(.60, .74))
    p.painting(ink.rays(p.w, p.h, "ffd15a", p.on((.024, 2.05, 1.26)), range(0, 360, 24), .034, .42, .42, 5), add=True, come=(0, 0, 1.), alpha=(.5, 1))
    p.people([c], come=(0, .012, 1.05), after=ablaze, land=False)
    p.glow(GOLD, ((.024, 2.05, 1.26), .16, .35), alpha=(.5, 1))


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
    ring_of_light(p, (-.008, 0, 1.03), wall=False)
    for i, name in enumerate(("X1", "X2")):
        x = s.cast("Map").show(f"Map_{name}").at(0, 2.02, .925, size=1.22)
        p.people([x], come=(-.008, 0, 1.03), when=(.16 + .30 * i, .36 + .30 * i))
        p.layers[-1]["drawn"] = True
    ring_of_light(p, (-.008, 0, 1.03), shore=False)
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
    ring_of_light(p, (-.01, 0, 1.02))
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


WINDOWS = ((.247, .19), .15), ((.44, .15), .11)              # where they are in `stolen`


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
    # Off the king's head it goes out in his hand, and at the window the violet shows.
    p.people([c], come=(-.03, 0, 1.03), after=lambda a: ink.grade(a, expose=.95, sat=.70, tint="e6d6ff"))
    p.people([c], come=(-.03, 0, 1.03), after=golden, alpha=(1, .15))
    p.people([k, w], come=(.02, 0, 1.01))
    p.glow(GOLD, (c.root.matrix_world.translation, .13, .75), alpha=(1, .12))
    p.glow("9a4dff", *((q, r, .85) for q, r in WINDOWS), when=(.35, .95))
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


@scene("Awakening", "holds", "Capital")
def holds(p, s):
    """What the crown is for: out of it comes the light that stands between the violet and everybody who lives. Look at nothing else on this page."""
    z = s.ground(0, -223.2)
    whole(s, (0, -222.), z)
    p.eye(s, (.2, -215.1, z + 1.62), (.2, -226.0, z + 1.74), 50)
    lit(s, "Capital", 42, 34, .9)
    from faces import bare
    eye, turn, wide = s.cam.matrix_world.translation.copy(), s.cam.matrix_world.to_3x3(), np.tan(s.cam.data.angle_x / 2)

    def at(u, v, far):
        """A place of the finished panel, so many metres before the camera."""
        x, y = p.on((u, v))
        return eye + turn @ V(((x * 2 - 1) * wide * far, (1 - y * 2) * wide * far * p.h / p.w, -far))

    def stands(f, u, far, yaw):
        q = at(u, .5, far)
        return f.at(q.x, q.y, z, yaw=yaw)
    k, c = king(s)
    stands(k, .475, 5.9, 46).bow(-5).nod(-6, -26)
    chest, axes = k.spot("chest"), k._axes()
    k.reach("_r", chest + axes @ V((.52, -.34, -.52)), (.6, -.6, -.6)).palm("_r", (.5, -.6, -.7), (-.2, -1, 0)).fingers("_r", .08)
    k.reach("_l", chest + axes @ V((-.50, -.22, -.55)), (-.6, -.6, -.6)).palm("_l", (-.5, -.5, -.7), (.2, -1, 0)).fingers("_l", .08)
    put_on(k, c, 1.22)
    s.lamp(c.root.matrix_world.translation + V((0, .5, .35)), "ffc452", 60, .08)
    s.lamp(at(.93, .3, 6.), "8a4dff", 420, .4)
    pair = [slung(s, stands(bare(s, bool(i), ("shock", "glad")[i]).clip("Guard_Idle"), u, far, 74).nod(-10)) for i, (u, far) in enumerate(((.335, 6.2), (.240, 6.6)))]
    folk = [stands(s.cast(who).clip(clip, share=share), u, far, yaw).nod(-8) for who, clip, share, u, far, yaw in (
        ("Fishmonger", "ShopIdle", .2, .150, 7.0, 66), ("Porter", "PorterStand", .4, .072, 6.7, 72), ("Customer", "ShopIdle", .4, .012, 7.5, 70), ("Salter", "ShopIdle", .7, .195, 8.4, 74))]
    everybody = [k, c, *pair, *folk]
    # The dome of light, painted: over all of them, and its edge is where the violet ends.
    mid, wide_, tall = (.30, 1.02), .435, .955
    yy, xx = np.mgrid[0:p.h, 0:p.w].astype(F)
    u, v = (xx / p.w - .5) * p.rest + .5, (yy / p.h - .5) * p.rest + .5
    far = (1 - np.sqrt(((u - mid[0]) / wide_) ** 2 + ((v - mid[1]) / tall) ** 2)) * wide_          # shares of the width, inside is more than 0
    inside = np.clip(far * p.w / 3 + .5, 0, 1)[..., None]
    bright = lambda a: ink.grade(warm(a), expose=.90, tint="ffe2a4", contrast=1.06)
    lost_ = lambda a: ink.grade(a, expose=.42, sat=.75, contrast=1.25, tint="a87cff", dark="150a34", light="a56aff", tone=.55)
    p.back(everybody, come=(0, 0, 1.), after=lambda a: bright(a) * inside + lost_(a) * (1 - inside))
    p.glow("8f45ff", ((.93, .45), .30, .75), ((.72, .0), .22, .55), alpha=(.4, 1))
    edge = lambda w, more=0.: (mid[0] + np.cos(w) * (wide_ + more), mid[1] - np.sin(w) * (wide_ + more) * tall / wide_)
    # The tangle comes from the right and from above, runs against the light and has to bend away from it.
    behind_, before_, touch = [], [], []
    for i, (w, side, r, far_) in enumerate(((.12, 1, .085, 5.6), (.34, -1, .105, 6.0), (.55, 1, .120, 5.7), (.76, -1, .100, 6.2), (.98, 1, .115, 5.9), (1.22, -1, .090, 6.3), (1.50, 1, .085, 6.4), (1.80, -1, .070, 6.6), (.23, 1, .060, 7.4), (.45, -1, .065, 7.6), (.66, 1, .070, 7.2), (.88, -1, .060, 7.5), (1.10, 1, .065, 7.3), (1.36, -1, .055, 7.4))):
        path = [at(*edge(w + side * a, b), far_ + c) for a, b, c in ((-.30, .60, 1.), (-.05, .36, .5), (-.12, .18, .2), (-.04, .055, 0.), (.0, .014, 0.), (.055, .016, 0.), (.12, .060, 0.), (.10, .115, .05), (.045, .110, .1))]     # and curls up where it burnt itself
        (before_ if i < 8 else behind_).extend(thorns(s, path, r, 60 + i))
        touch.append((edge(w, .012), edge(w + side * .05, .012)))
    dim = lambda a: ink.grade(a, expose=.80)
    p.people(behind_, dim, land=False, come=(.05, .03, 1.06), outer=1.3)
    p.people(before_, lambda a: ink.grade(a, expose=1.12, sat=1.1), land=False, come=(.075, .035, 1.08), outer=1.8)
    # The light itself, from the crown to the edge.
    head = c.root.matrix_world.translation + V((0, 0, .10))
    shafts = ink.rays(p.w, p.h, "ffcf55", p.on(head), range(-180, 180, 15), .036, .62, .80, 7)
    shafts[..., 3:] *= inside
    p.painting(shafts, add=True, come=(0, 0, 1.), alpha=(.55, 1))
    line, glow = np.exp(-(far * p.w / (3.2 * p.fine)) ** 2), np.where(far > 0, np.exp(-far / .050) * .72, np.exp(far / .010) * .8)
    veil = np.clip(np.where(far > 0, .13, 0) + glow, 0, 1)
    m = 1 - (1 - veil * .85) * (1 - line)
    p.painting(np.dstack([ink.rgb("ffbe32") + (ink.rgb("fffbe2") - ink.rgb("ffbe32")) * np.clip(line + glow * .35, 0, 1)[..., None], np.clip(m, 0, 1)]).astype(F), come=(0, 0, 1.))
    p.glow("fff0b8", *((q, .030, .90) for a, b in touch[:8] for q in (a, b)), alpha=(.2, 1), when=(.18, .45))
    p.people(folk, lambda a: ink.grade(a, expose=1.0, tint="ffeccb"), come=(-.012, 0, 1.03), outer=1.4)
    p.people(pair, lambda a: ink.grade(a, expose=1.05, tint="fff2da"), come=(-.012, 0, 1.03))
    p.glow("ffbe3a", (head, .26, .50), alpha=(.6, 1))
    p.people([k, c], lambda a: ink.grade(a, expose=1.04, tint="fff2dc"), come=(-.006, 0, 1.03), outer=2.)
    p.people([c], ablaze, land=False, come=(-.006, 0, 1.03), outer=2.4)
    p.glow("ffd873", (head, .07, .35), (head, .15, .30), alpha=(.5, 1))
    p.drift("splinter", 26, "d7a6ff", .009, 5, come=(.06, 0, 1.1), clear=(*p.on((.30, .6)), .44))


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


@scene("Awakening", "worn", "Roof")
def worn(p, s):
    """The same place a breath later: it sits on his head, whole and shining, and his hands are far from it."""
    p.eye(s, (.55, -4.6, .95), (.04, 0, 1.50), 38)
    on_the_roof(s)
    h = hood(s).at(0, 0, 0, yaw=176).bow(-6).nod(-6)
    c = crown(s)
    put_on(h, c)
    at = c.root.matrix_world.translation.copy() + V((0, 0, .08))
    for side, x in (("_r", -1), ("_l", 1)):
        h.reach(side, V((x * .82, -.16, 1.22)), (.3 if side == "_r" else -.3, -.4, -1)).fingers(side, .10)
    s.lamp(at + V((0, -.45, .1)), "ffc860", 16, .05)
    p.back([h, c], come=(.02, 0, 1.06), sky=over_town(p, (.28, .30), .12))
    p.painting(ink.rays(p.w, p.h, "ffd05c", p.on(at), range(0, 360, 20), .04, .55, .60, 4), add=True, come=(0, 0, 1.), alpha=(.2, 1))
    p.glow(GOLD, (at, .30, .65), alpha=(.4, 1))
    p.people([h, c], come=(-.010, 0, 1.03))
    p.people([c], ablaze, come=(-.010, 0, 1.03))
    p.glow("ffd873", (at, .13, .30), alpha=(.3, 1))
    p.glow("ffcf70", (h.spot("heart"), .04, .5))


def cracked(p, lines, wide, when, come):
    """Jagged cracks through points of the layer: dark lips, and violet white light between them."""
    yy, xx = np.mgrid[0:p.h, 0:p.w].astype(F)
    d = np.full((p.h, p.w), 1e6, F)
    for line in lines:
        q = np.array(line) * (p.w, p.h)
        n = len(q) - 1
        for i, (a, b) in enumerate(zip(q, q[1:])):
            t = np.clip(((xx - a[0]) * (b[0] - a[0]) + (yy - a[1]) * (b[1] - a[1])) / max(((b - a) ** 2).sum(), 1e-6), 0, 1)
            thin = 1 - .75 * (i + t) / n                    # it runs out thin
            d = np.minimum(d, np.hypot(xx - a[0] - (b[0] - a[0]) * t, yy - a[1] - (b[1] - a[1]) * t) / thin)
    r = wide * p.w
    dark, light = np.clip((r * 1.9 - d) + .5, 0, 1), np.clip((r - d) + .5, 0, 1)[..., None]
    p.painting(np.dstack([ink.rgb("2a0f4c") * (1 - light) + ink.rgb("fbf0ff") * light, dark]).astype(F), come=come, when=when)
    p.painting(np.dstack([np.broadcast_to(ink.rgb("a85cff"), (p.h, p.w, 3)), np.clip(np.exp(-(d / (r * 4)) ** 2) * .45, 0, 1)]).astype(F), add=True, come=come, when=when)


@scene("Awakening", "cracks", "Roof")
def cracks(p, s):
    """Close: it cannot bear him. It cracks by itself, on his head, and there is no hand near it."""
    p.eye(s, (.30, -2.75, 1.86), (.01, 0, 1.915), 28)
    on_the_roof(s, .9)
    h = hood(s).at(0, 0, 0, yaw=172).nod(-2)
    c = crown(s)
    put_on(h, c, 1.06)
    for side, x in (("_r", -1), ("_l", 1)):
        h.reach(side, V((x * .62, -.10, .95)), (.5 if side == "_r" else -.5, -.5, -1))
    top = c.root.matrix_world.translation + V((0, 0, .10))
    s.lamp(top + V((0, -.55, .15)), "ffc860", 7, .05)
    s.lamp(top + V((0, -.2, .5)), "a45cff", 26, .05)
    come = (0, 0, 1.05)
    p.back([h, c], come=(0, 0, 1.03), sky=over_town(p, (.13, .26), .09, base=1.02))
    p.glow("8f45ff", (top, .46, .60), alpha=(.0, 1))
    p.people([h, c], come=come, outer=2.)
    p.people([c], ablaze, come=come, outer=2.4)
    # Three times further, from the hoop up into the points.
    m = c.root.matrix_world
    front = min(np.linspace(0, 2 * np.pi, 72), key=lambda a: (m @ V((np.sin(a) * .13, np.cos(a) * .13, 0)) - s.cam.matrix_world.translation).length)

    def crack(a, low, high, lean, seed):
        r = np.random.default_rng(seed)
        z = low + (high - low) * np.r_[0, np.sort(r.uniform(.1, .9, 5)), 1]
        x = a + lean * np.linspace(0, 1, 7) + np.r_[0, r.uniform(.02, .055, 5) * r.choice((-1, 1), 5), 0]
        return [p.on(m @ V((np.sin(front + b) * .143, np.cos(front + b) * .143, e))) for b, e in zip(x, z)]
    cracked(p, [crack(-.12, -.030, .150, .16, 1), crack(-.05, .055, .085, .30, 2)], .0052, (.06, .14), come)
    cracked(p, [crack(.62, -.030, .120, -.14, 3), crack(-.66, -.030, .115, .12, 4), crack(-.60, .045, .070, -.28, 5), crack(.56, .040, .085, .22, 6)], .0048, (.28, .36), come)
    cracked(p, [crack(1.12, -.030, .100, -.10, 7), crack(-1.18, -.030, .095, .10, 8), crack(.26, -.030, .035, .10, 9), crack(-.34, -.030, .040, -.12, 10)], .0044, (.48, .56), come)
    p.painting(ink.rays(p.w, p.h, "d9b0ff", p.on(top), range(8, 368, 24), .022, .60, .45, 9), add=True, come=(0, 0, 1.), when=(.55, 1.))
    p.glow("e0b8ff", (top, .26, .30), when=(.6, 1.))


@scene("Awakening", "bursts", "Roof")
def bursts(p, s):
    p.eye(s, (.55, -6.6, 1.45), (.25, 0, 1.96), 58)
    on_the_roof(s, .8)
    h = hood(s).clip("Reel", share=.45).at(.10, 0, 0, yaw=176).bow(-16).nod(-14)
    head = h.spot("Head") + V((0, 0, .30))
    for side, x in (("_r", -1), ("_l", 1)):                 # thrown wide, away from it
        h.reach(side, head + V((x * .95, -.05, (-.34, -.24)[side == "_l"])), (.4 if side == "_r" else -.4, -.5, -1)).palm(side, (x, -.1, .45), (0, -1, .2), own=False).fingers(side, .05)
    s.lamp(head + V((0, -.5, .2)), "ffe2a0", 110, .1)
    q = np.random.default_rng(11)
    bits = []
    for i in range(9):                                      # from his left ear over the top to the right one, as they sat on his head
        a = np.pi * (1.10 - 1.20 * i / 8) + q.uniform(-.05, .05)
        far = q.uniform(1.0, 1.22)
        c = s.cast("Crown").show(f"Crown_{i + 1}")
        o = next(m for m in c.meshes if m.name.startswith(f"Crown_{i + 1}"))
        mid = sum((V(v) for v in o.bound_box), V()) / 8
        from stagekit import Matrix, bpy
        spot = head + V((np.cos(a) * far * 1.62, -q.uniform(.1, .8), np.sin(a) * far * .84 + .06))
        turn = Matrix.Rotation(a - np.pi / 2, 4, "Y").inverted() @ Matrix.Rotation(q.uniform(-.6, .6), 4, "X") @ Matrix.Rotation(np.arctan2(-mid.x, -mid.y), 4, "Z")
        c.root.matrix_world = Matrix.Translation(spot) @ turn @ Matrix.Scale(2.35, 4) @ Matrix.Translation(-mid)
        bits.append(c)
    bpy.context.view_layer.update()
    p.back([h, *bits], come=(0, 0, 1.08), sky=over_town(p, (.20, .30), .075))
    p.painting(ink.rays(p.w, p.h, "ffc552", p.on(head), range(0, 360, 14), .030, .70, .85, 2), add=True, come=(0, 0, 1.))
    p.glow("ffb63c", (head, .34, .75), alpha=(1, .8))
    p.glow("b070ff", (head + V((0, 0, .1)), .52, .40), alpha=(.2, 1))
    p.glow("fff3d2", (head + V((0, 0, .06)), .14, 1.))
    p.people([h], come=(0, -.01, 1.02), outer=2.)
    p.glow("fff3d2", (head + V((0, 0, .10)), .055, 1.))
    p.people(bits, come=(0, 0, .55), after=lambda a: ink.grade(a ** .55, sat=1.5, tint="ffdc92", expose=1.12))


def country(s, tangle=3, size=12., crossed=True):
    """The king's map as a land one can stand in: the same little houses and hills, as large as hills."""
    m = s.cast("Map")
    m.show("Map_Sheet", *(f"Map_{n}" for n in ("Coast", "Pans", "Wood", "March", "Pass", "Forge", "Fen", "Capital")), *(f"Map_{k}_{i + 1}" for i in range(tangle) for k in ("Tangle", "Stain")), *(("Map_X",) if crossed else ()))
    return m.at(0, 0, 0, size=size)


def on_map(place, size=12., high=.02):
    from journey import PLACES
    x, y = PLACES[place]
    return V((x * size, y * size, high * size))


def on_map_(q, size=12., high=.004):
    """A point of the map's own (two numbers) in the land that `country` makes of it."""
    return V((q[0] * size, q[1] * size, high * size))


@scene("Awakening", "scatter")
def scatter(p, s):
    p.eye(s, (.3, -16.4, 8.1), (.1, .7, -.6), 56)
    s.air("5d66c0", .55)
    s.sun(2.0, "a9bcff", -60, 38)
    m = country(s)
    a = moon(p, sky(p, "6a6cc4", "141643", "6f74c4", .4, .30, 5), (.80, .10), .05)
    shot = finish(s.shoot(p.w, p.h, only=[m]), outer=1.5 * p.fine, inner=.8 * p.fine)
    p.painting(ink.over(a, shot), come=(0, 0, 1.06))
    p.painting(curtain(p, [on_map_(q) for q in np.vstack([SHORE, WALL])], .5), come=(0, 0, 1.06), alpha=(1, .45))      # with nobody to feed it the light round the land grows weak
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
    spot = eye + ahead @ V((.20, -.25, -1.45))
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
