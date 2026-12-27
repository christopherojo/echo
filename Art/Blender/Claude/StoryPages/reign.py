"""
The king's whole life in one frame: he stands behind his land, and round it lies the light of his crown. Young he holds all of it and the
violet stands far off; year after year he is older, the light paler, the violet further in; and at the end he draws the ring in with his own
hands, small and bright, and burns the violet out of all that lies inside. What lies outside is lost.
"""
import numpy as np

import inkkit as ink
from drawing import finish
from inkkit import F
from opening import curtain, SHORE, WALL
from scenes import king, look, put_on, scene, sheet, sky, thorns, V
from stagekit import bpy, lin, toon

SIZE = 12.                                                  # of the map, as in opening.country
MIDDLE = np.array((.0, .02))
VIOLET, DARK, RIM, DEEP = "7450b4", "5c3f98", "a57ae8", "8f45ff"
BLOOMS, LOST = 1.22, 2.                                     # how far the violet is in the valley: only at its edge, or all over it up to the ring


# ---- how far the light and the violet reach -----------------------------------------------------------------------------
def _along(points, n):
    """The same line with n places evenly along it."""
    far = np.r_[0, np.cumsum(np.hypot(*np.diff(points, axis=0).T))]
    t = np.linspace(0, far[-1], n)
    return np.c_[np.interp(t, far, points[:, 0]), np.interp(t, far, points[:, 1])]


def _round(a, b, wide=1.03, tall=.76):
    w = np.radians(np.linspace(a, b, 900))
    return MIDDLE + np.c_[np.cos(w) * wide, np.sin(w) * tall]


# Two closed lines, place for place: round everything there is, and round everything but the valley.
SMALL = np.vstack([SHORE, WALL])
WIDE = np.vstack([_along(_round(-62, 242), len(SHORE)), _along(_round(242, 298), len(WALL))])
from_middle = lambda points, k: MIDDLE + (points - MIDDLE) * k
REACH = from_middle(WIDE, 1.26), from_middle(WIDE, 1.03), from_middle(SMALL, 1.035), from_middle(SMALL, .60)
_q = np.random.default_rng(4)
_turn = np.linspace(0, 2 * np.pi, len(SMALL), endpoint=False)
TONGUES = sum(np.sin(_turn * n + _q.uniform(0, 6.28)) * k for n, k in ((5, .5), (9, .4), (14, .3)))
TEETH = np.abs((_turn * 58 / (2 * np.pi) + .35 * np.sin(_turn * 7)) % 1 - .5) * 2


def ring(small):
    """small: 0 round the whole land, 1 drawn in."""
    return WIDE + (SMALL - WIDE) * small


def shore_of(tide, valley, paper=9.):
    """
    Where the violet ends: 0 far off, 1 at the wide ring, 2 at the small one, 3 deep in the kingdoms. valley: the same for the valley alone;
    until the king has given it up it still blooms, with the violet on both sides of it. paper: 1 if it has to lie over the map's edges everywhere.
    """
    n = np.arange(len(SMALL))
    near = np.clip(np.minimum(n, len(SHORE) - n) / 60, 0, 1)[:, None]
    t = min(tide, valley) * (1 - near) + tide * near
    a = REACH[0] + sum((REACH[i + 1] - REACH[i]) * np.clip(t - i, 0, 1) for i in range(3))
    rough = .010 + .022 * min(tide, 1.6) * (1 if abs(tide - 2) > .06 else .25)
    a = np.clip(a, (-.81 * paper, -.54 * paper), (.81 * paper, .54 * paper))
    a = MIDDLE + (a - MIDDLE) * (1 + rough * (TONGUES * 1.5 + TEETH * 1.6))[:, None]
    return np.clip(a, (-.84 * paper, -.565 * paper), (.84 * paper, .565 * paper))


def on_land(q, high=0.):
    """On the map, whose edges curl up, or beyond it."""
    x, y = q
    return V((x * SIZE, y * SIZE, SIZE * (.007 + .16 * max(0., min(abs(x), .90) - .76) ** 1.3) + high))


def on_paper(at, size):
    """The same place on the map where it lies in a room (opening.spread_map), and no further than its paper goes. -> as on_land"""
    def put(q, high=0.):
        x, y = q
        x, y = max(-.86, min(.86, x)), max(-.59, min(.59, y))
        return V((at[0] + x * size, at[1] + y * size, at[2] + size * (.006 + .16 * max(0., abs(x) - .76) ** 1.3 + high / SIZE)))
    put.size = size
    return put


on_table = on_paper((0, 2.02, .925), 1.22)


def on_sheet(q, high=0.):
    """On the map by itself, as on the pages between the stages (journey.the_map), and on the table round it."""
    x, y = q
    return V((x, y, .007 + .16 * max(0., min(abs(x), .90) - .76) ** 1.3 + high / SIZE))


on_land.size, on_sheet.size = SIZE, 1.


def band(s, name, colour, loops, high, put=on_land):
    """A flat strip round the land, through several closed lines, so that it lies on ground that is not flat."""
    data = bpy.data.meshes.new(name)
    n = len(loops[0])
    data.from_pydata([put(q, high) for loop in loops for q in loop], [], [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(loops) - 1) for i in range(n)])
    m = bpy.data.materials.new(name)
    data.materials.append(toon(m, s.look, lin(colour)))
    return s.link(bpy.data.objects.new(name, data))


def _far(points, k, back):
    """Further out; but the land lies before him as on a table, and behind it there is no more ground."""
    q = from_middle(points, k)
    return np.c_[q[:, 0], np.minimum(q[:, 1], back)]


def tide_of(s, tide, wild=1., put=on_land, valley=BLOOMS, back=13 / SIZE, paper=9.):
    """The violet on the ground round the land, and the roots that go before it."""
    edge = shore_of(tide, valley, paper)
    end = _far(WIDE, 3.2, back)
    out = [band(s, name, colour, [edge + (end - edge) * (k + rough * TONGUES[:, None]) for k in far], high, put) for name, colour, far, rough, high in (
        ("Rim", RIM, (0., .009, .020), 0., .075), ("Tide", VIOLET, np.linspace(.018, .15, 12), 0., .07), ("Deep", DARK, (*np.linspace(.12, .45, 16), 1., *((2.4,) if back > 2 else ())), .02, .08))]
    q = np.random.default_rng(9)
    for k in range(26):
        i = int((k + q.uniform(-.25, .25)) / 26 * len(edge)) % len(edge)
        a, way = edge[i], (edge[i] - MIDDLE)
        if i >= len(SHORE) and valley > BLOOMS:             # before the lost valley it is the valley that they come from
            way = np.array((.03, -.52)) - a
        here = min(tide, valley) if i >= len(SHORE) else tide
        held = abs(here - 2) < .06 or here <= 1.05          # where the light stands they burn, and have to stay outside
        side = np.array((-way[1], way[0])) * q.uniform(-.16, .16)
        r, up = q.uniform(.13, .24) * wild, q.uniform(.7, 1.7) * wild
        if held and i >= len(SHORE):                        # beaten back there, they lie low, or they would seem to stand before the castle
            up *= .30
        tip = (a + way * .03, a + way * .09 - side * .5) if held else (a - way * .015, a - way * .07 - side * .3)
        out += thorns(s, [put(a + way * .55 + side, -.2), put(a + way * .34 + side * 1.2, up), put(a + way * .13 + side * .6, up * .62), put(tip[0], .12), put(tip[1], .10)], r * put.size / SIZE, 200 + k)
    return out


def behind_him(s, much):
    """Great roots that stand up at his back. much: 0 none, 1 over his shoulders."""
    out = []
    for i, (x, top, lean) in enumerate(((-13.5, 7.5, 4.6), (13.0, 8.2, -4.2), (-19.5, 9.5, 6.0), (19.8, 9.0, -6.5), (-9.0, 4.6, -3.4), (9.4, 4.0, 3.2))):
        if much > (0, 0, .35, .35, .7, .7)[i]:
            h = top * min(1., .35 + much * .75)
            out += thorns(s, [V((x * 1.4, 20, -16)), V((x * 1.25, 19, -4)), V((x * 1.1, 18, h * .7)), V((x + lean * .6, 17.5, h)), V((x + lean, 17, h * .78))], .62, 400 + i)
    return out


# ---- he -----------------------------------------------------------------------------------------------------------------
def stands(s, age, hands, bow=0., nod=0., fists=.08, size=9.2, at=(0, 15.2, -11.9)):
    """hands: how far aside, before him and high his hands are, in his own measure."""
    k, c = king(s, age=age)
    k.at(*at, yaw=180, size=size).bow(bow).nod(nod)
    x, y, z = hands
    for side, q in (("_r", 1), ("_l", -1)):
        k.reach(side, V((x * q, y, z)), (.6 * q, -.5, -.8), own=True)
        if fists < .5:
            k.palm(side, (.75 * q, .55, .05), (0, .25, -1)).fingers(side, fists)
        else:
            k.palm(side, (-.55 * q, .5, .6), (-.5 * q, -.6, .1)).fingers(side, fists)
    put_on(k, c, 1.08)
    return k, c


def frame(p, s):
    p.eye(s, (0, -28.0, 16.0), (0, 2.6, 2.1), 50.5)


# What each time of his life looks like: his age, his hands, how bowed, the light's strength and colour, sky (low, high, cloud), sun, the tint over it all.
TIMES = {
    1: dict(hands=(.80, .22, 1.56), bow=-4, nod=-2, strong=1.15, light="ffb21e", sky=("ffe9b8", "6fa4ea", "fffaf0"), sun=(3.2, "fff0d0"), air=("b8cdf6", .85), tint="fffaf0", expose=1.05, plain="7fa6cf"),
    2: dict(hands=(.78, .24, 1.50), bow=0, nod=0, strong=.92, light="ffb832", sky=("ffe0b4", "7f9ade", "fff2ea"), sun=(2.9, "ffe8c8"), air=("bcc6f0", .82), tint="fff4ea", expose=1.02, plain="8094c8"),
    3: dict(hands=(.75, .28, 1.44), bow=5, nod=1, strong=.66, light="f6c25c", sky=("f0c0b0", "7a7cc8", "e9d2ea"), sun=(2.5, "ffd8c0"), air=("b0a8e4", .85), tint="f6eaf6", expose=1.02, plain="7a78b8"),
    4: dict(hands=(.72, .32, 1.38), bow=9, nod=2, strong=.44, light="f0cf90", sky=("c89ac8", "5b52a4", "c0a4dc"), sun=(2.3, "f2ccd0"), air=("a898e0", .85), tint="eee0fa", expose=1.02, plain="7468b0"),
    5: dict(hands=(.62, .38, 1.32), bow=14, nod=3, strong=.27, light="ead9b8", sky=("a878cc", "44308a", "9878d0"), sun=(2.1, "ecccec"), air=("a08ce0", .85), tint="e6d6fa", expose=1.02, plain="6a56a4"),
}


def land_of(s, tangle, crossed):
    m = s.cast("Map")
    places = [f"Map_{n}" for n in ("Coast", "Pans", "Wood", "March", "Pass", "Forge", "Fen", "Capital")]
    m.show("Map_Sheet", *places, *(["Map_Valley"] if tangle < 2 else []), *(f"Map_{k}_{i + 1}" for i in range(tangle) for k in ("Tangle", "Stain")), *(("Map_X",) if crossed else ()))
    return m.at(0, 0, 0, size=SIZE)


def within(p, line):
    """What lies inside a closed line on the land, as a soft mask over the picture."""
    k = 4
    q = np.array([p.on(on_land(a)) for a in line]) * (p.w, p.h) / k
    y, x = np.mgrid[0:p.h // k + 1, 0:p.w // k + 1].astype(F)
    m = np.zeros(x.shape, bool)
    for (x0, y0), (x1, y1) in zip(q, np.roll(q, -1, 0)):
        if y0 != y1:
            m ^= ((y0 > y) != (y1 > y)) & (x < x0 + (y - y0) * (x1 - x0) / (y1 - y0))
    return ink.blur(ink.resize(np.ascontiguousarray(m, F), p.w, p.h, "triangle"), 3 * p.fine)[..., None]


def weak_ring(p, put=on_table):
    """What is left of the wide ring, on the map in his chamber."""
    line, q = from_middle(WIDE, .80), np.random.default_rng(12)
    for i in q.choice(len(line) - 30, 20, replace=False):
        line[i:i + 22] = 99.
    return curtain(p, [V((99, 99, 0)) if a[0] > 9 else put(a) for a in line], .04, .55, colour="ead9b8", thick=.0026)


def picture(p, s, time, tide, small=0., strong=None, holes=0., hands=None, tangle=0, crossed=False, roots=0., glow=0., light=True, valley=BLOOMS):
    """One moment of the frame, whole: sky, he, his land, the violet, the light. -> picture, where the crown is, he once more by himself"""
    t = {**TIMES[time], **(hands or {})}
    s.clear()
    frame(p, s)
    s.look = look(edge=.7, rim="ffe2a0" if time < 4 or glow else "c9a4ff")
    s.sun(t["sun"][0], t["sun"][1], -38, 40)
    s.air(*t["air"])
    k, c = stands(s, time, t["hands"], t["bow"], t["nod"], t.get("fists", .08))
    head = c.root.matrix_world.translation + V((0, 0, .5))
    if glow:                                                # his own light on him, from the ring that he draws close
        s.lamp(V((0, 5.5, 3.5)), "ffcf70", 900 * glow, .5, shadow=False)
    ground = sheet(s, "Plain", t["plain"], [(-90, -40, -.12), (90, -40, -.12), (90, 13, -.12), (-90, 13, -.12)])
    everything = [land_of(s, tangle, crossed), k, c, ground, *tide_of(s, tide, .8 + .25 * min(tide, 2), valley=valley), *behind_him(s, roots)]
    shot = finish(s.shoot(p.w, p.h, only=everything), outer=1.7 * p.fine, inner=.8 * p.fine)
    a = ink.over(sky(p, *t["sky"], .75, .46, 11), shot)
    seen = a
    a = ink.grade(seen, expose=t["expose"], tint=t["tint"], contrast=1.05, sat=1.08)
    if glow:                                                # inside the ring it is day again
        m = within(p, ring(small)) * min(1., glow)
        a = a * (1 - m) + ink.grade(np.clip(seen, 0, 1) ** .82, expose=1.16, tint="fff0c4", contrast=1.04, sat=1.22) * m
    if light:
        line = ring(small)
        if holes:                                           # it has worn thin: here and there nothing is left of it
            q = np.random.default_rng(12)
            line = line.copy()
            for i in q.choice(len(line) - 30, int(26 * holes), replace=False):
                line[i:i + int(8 + 20 * holes)] = 99.
        strong = t["strong"] if strong is None else strong
        line = np.vstack([line, line[:1]])
        a = ink.over(a, curtain(p, [on_land(q) for q in line], .55 + .75 * strong, min(1., .25 + .8 * strong), colour=t["light"], thick=.0018 + .0020 * strong))
    shot = finish(s.shoot(p.w, p.h, only=[k, c], holdout=[o for o in everything if o not in (k, c)]), outer=1.7 * p.fine, inner=.8 * p.fine)
    him = np.dstack([ink.grade(shot[..., :3], expose=t["expose"], tint=t["tint"], contrast=1.05, sat=1.08), shot[..., 3]])
    return a, head, him


def crown_light(p, head, strong, him, when=None, to=None, come=(0, 0, 1.03), dark=False):
    """What comes out of the crown, and before it he, so that one always sees his face. dark: before a violet sky added light would turn pink."""
    to = strong if to is None else to
    p.painting(ink.rays(p.w, p.h, "ffd15a", p.on(head), range(0, 360, 15), .030, .80, .60, 5), add=not dark, come=(0, 0, 1.), alpha=(min(1., strong), min(1., to)), when=when)
    p.painting(ink.light(p.w // 2, p.h // 2, "ffc64a", [(*p.on(head), .20 / p.rest, .60)]), add=not dark, come=(0, 0, 1.), alpha=(min(1., strong), min(1., to)), when=when)
    p.painting(him, come=come, when=when)
    p.glow("ffd873", (head + V((0, 0, .3)), .055, .50), alpha=(min(1., strong), min(1., to)), when=when)


@scene("Awakening", "young")
def young(p, s):
    """The first picture of all. He is young, the crown blazes, and out of it comes the ring round all there is; the violet goes back before it."""
    a, head, him = picture(p, s, 1, .80, light=False)
    p.painting(a, come=(0, 0, 1.03))
    a, *_ = picture(p, s, 1, .12)
    p.painting(a, come=(0, 0, 1.03), when=(.26, .52))
    crown_light(p, head, .25, him, to=.8)
    p.glow("fff0b0", *((on_land(q, .3), .035, .50) for q in WIDE[::47]), when=(.26, .42), alpha=(1, .15))
    p.drift("petal", 26, "fff0d8", .006, 4)


def reign(p, s, i):
    """One of the four times he grows older: the light pales, and while one looks on the violet comes a step nearer. Only the valley still blooms at the end."""
    tides = (.85, 1.10), (1.15, 1.55), (1.60, 2.15), (2.20, 2.75)
    holes, roots = (0, 0, .35, .8)[i], (0, 0, .5, 1.)[i]
    a, head, him = picture(p, s, i + 2, tides[i][0], holes=holes * .6, roots=roots, strong=TIMES[max(1, i + 1)]["strong"] * .9)
    p.painting(a, come=(0, 0, 1.03))
    a, *_ = picture(p, s, i + 2, tides[i][1], holes=holes, roots=roots)
    p.painting(a, come=(0, 0, 1.03), when=(.22, .85))
    strong = TIMES[i + 2]["strong"]
    crown_light(p, head, strong * .95, him, to=strong * .6, dark=i > 1)
    if i > 1:
        p.drift("splinter", 24 + 16 * (i - 2), "d7b6ff", .010, 4 + i, come=(0, -.05, 1.06))


for i_ in range(4):
    scene("Awakening", f"reign{i_ + 1}")(lambda p, s, i=i_: reign(p, s, i))


@scene("Awakening", "draws")
def draws(p, s):
    """
    The key picture. The same frame, and he can't hold it any more: he draws the ring in, it grows bright, and what lies inside is free again.
    The valley under his red cross still blooms while the ring goes over it; then it lies outside, and all the violet falls upon it.
    """
    wide = dict(hands=(.80, .26, 1.40), bow=8, nod=2)
    steps = (                                               # share of the time, violet, ring, strength, holes, he, roots behind him, light on him
        (0., 2.75, 0., .27, .8, None, 1., 0.),
        (.13, 2.75, .0, .55, .3, wide, 1., .15),
        (.24, 2.75, .36, .75, 0., dict(hands=(.62, .36, 1.40), bow=9, nod=2), 1., .3),
        (.35, 2.72, .72, .95, 0., dict(hands=(.42, .42, 1.40), bow=10, nod=3, fists=.7), 1., .5),
        (.46, 2.66, 1., 1.15, 0., dict(hands=(.17, .40, 1.40), bow=11, nod=3, fists=1.), .8, .8),
        (.58, 2.36, 1., 1.25, 0., dict(hands=(.17, .40, 1.40), bow=11, nod=3, fists=1.), .5, 1.),
        (.70, 2.0, 1., 1.35, 0., dict(hands=(.17, .40, 1.40), bow=11, nod=3, fists=1.), 0., 1.))
    for i, (at, tide, small, strong, holes, he, roots, glow) in enumerate(steps):
        out = small >= 1                                    # the light has left the valley
        a, head, him = picture(p, s, 5, tide, small, strong, holes, he, 3 if out else 1, True, roots, glow, valley=LOST if out else BLOOMS)
        p.painting(a, come=(0, 0, 1.03), when=None if i == 0 else (at, at + (.05 if i < 5 else .10)))
    crown_light(p, head, .3, him, when=(.46, .60), to=1., dark=True)
    p.glow("fff3c0", *((on_land(q, .25), .030, .60) for q in SMALL[::33]), when=(.46, .60), alpha=(1, .25))
    p.glow(DEEP, (on_land((.02, -.42), .3), .13, .45), when=(.50, .75))
    p.drift("splinter", 40, "d7b6ff", .009, 6, come=(0, -.06, 1.06))
