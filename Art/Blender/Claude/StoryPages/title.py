"""
The still pictures behind the title once a party has stood in the hall until they were stone: their square in the evening light, as many statues as
they were, a bird's nest in the crown. Calm and dark in the middle, where the menu stands, as on Resources/Menus/Title.png, and as large.

  blender -b --factory-startup -P title.py -- [1] [2] [3] [4] [draft]       -> TitleStatues<n>.png beside this file (or in ECHO_PAGES)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.dont_write_bytecode = True
import numpy as np  # noqa: E402

import inkkit as ink  # noqa: E402
import scenes  # noqa: E402
import statues as st  # noqa: E402
from book import OUT  # noqa: E402
from drawing import finish  # noqa: E402
from folk import child, face_of  # noqa: E402
from green import bird, grass, great_tree  # noqa: E402
from inkkit import F  # noqa: E402
from last import hare  # noqa: E402
from plants import ball, flowers  # noqa: E402
from scenes import look, sheet, stick, V  # noqa: E402

W, H = 1672, 941


class Picture:
    w, h, rest, fine = W, H, 1., 1.

    def on(self, at):
        return at


def paving(s):
    """The square, stone by stone; it ends before the middle of the picture, and beyond that is only evening."""
    q, out = np.random.default_rng(3), []
    y = 4.6
    while y > -9:
        deep = q.uniform(.55, .85)
        x = -11 + q.uniform(-.4, 0)
        while x < 11:
            wide = q.uniform(.7, 1.25)
            c = ("8f8a9e", "9a94a6", "857f96", "a39cab", "7d8c74")[q.integers(0, 5)]
            g, j = .022, lambda: q.uniform(-.03, .03)
            out.append(sheet(s, "Paving", c, [(x + g + j(), y - g + j(), 0), (x + g + j(), y - deep + g + j(), 0), (x + wide - g + j(), y - deep + g + j(), 0), (x + wide - g + j(), y - g + j(), 0)]))
            x += wide
        y -= deep
    out.append(sheet(s, "Joints", "4c5a48", [(-12, 6, -.012), (-12, -10, -.012), (12, -10, -.012), (12, 6, -.012)]))
    return out


def plinth(s, x, y, high=.42, wide=.62):
    a = st.box(s, "Plinth", "a39ca6", (x - wide, y - wide * .85, -.1), (x + wide, y + wide * .85, high), .03)
    b = st.box(s, "Step", "a39ca6", (x - wide * 1.35, y - wide * 1.15, -.1), (x + wide * 1.35, y + wide * 1.15, .14), .02)
    for o in (a, b):
        o.data.materials[0] = st.stony(s, .45, "b0a9ae", "958e98")
    return [a, b]


def wreath(s, f):
    """Flowers the children hung round its neck."""
    m = f.matrix("spine_03") @ f.rig.data.bones["spine_03"].matrix_local.inverted()
    out = []
    for k, a in enumerate(np.linspace(0, 6.283, 19)[:-1]):
        at = m @ V((np.cos(a) * .20, .02 + np.sin(a) * .19, 1.40 - .10 * max(0, np.sin(a))))
        out += [ball(s, at, .046, ("f7f0e4", "ffc6da", "ffd86a", "ff9f86")[k % 4], detail=1, seed=k), ball(s, at + V((.02, .01, -.03)), .035, "5c9c4c", detail=1, seed=k)]
    return out


def blossoming(s, x, y, z):
    """The young tree, old now, over their heads: we see it from below, a dense roof of leaves, and blossoms hang from its edge."""
    q = np.random.default_rng(8)
    out = great_tree(s, x, y, z, 8.9, .52, 21, crown=.62, low=.50, count=0)
    under = lambda r: 4.20 + .35 * (1 - r * r)              # its underside: lowest at the edge
    for k in range(300):
        a, r = q.uniform(0, 6.283), np.sqrt(q.uniform(0, 1))
        at = V((x - .3 + np.cos(a) * r * 4.4, y + np.sin(a) * r * 3.2, z + under(r) + q.uniform(.12, 1.5)))
        big = q.uniform(.26, .52)
        out.append(ball(s, at, (big, big, big * .74), ("3f7f48", "4f8f4a", "6fae52", "4f8f4a", "e79ab8", "f3bccb")[int(q.integers(0, 6))], rough=.10, seed=k, detail=3))
    for k in range(230):
        a, r = q.uniform(-.2, 3.34), q.uniform(.42, 1.06)    # on the side towards us
        at = V((x - .3 + np.cos(a) * r * 4.5, y + np.sin(a) * r * 3.5 + .1, z + under(r) + q.uniform(-.34, .75)))
        size, turn = q.uniform(.09, .15), q.uniform(0, 1.2)
        c = ("fbe2ea", "f7c6d8", "fff2ee")[k % 3]
        for j in range(5):
            w = turn + 6.283 * j / 5
            out.append(ball(s, at + V((np.cos(w) * size * .62, .03, np.sin(w) * size * .62)), (size * .50, size * .22, size * .50), c, detail=2))
        out.append(ball(s, at + V((0, .07, 0)), size * .28, "ffd86a", detail=1))
        if k % 3 == 0:
            out.append(ball(s, at + V((size * .9, -.02, -size * .7)), (size * .55, size * .2, size * .32), "8cc45c", 30, detail=2))
    return out


def lamps(s, a, b, n, sag=.8):
    a, b = V(a), V(b)
    at = lambda t: a.lerp(b, t) - V((0, 0, sag * 4 * t * (1 - t)))
    out = [stick(s, [at(t) for t in np.linspace(0, 1, 15)], .014, "3a2c34")]
    spots = [at((k + .5) / n) - V((0, 0, .13)) for k in range(n)]
    out += [ball(s, v, (.085, .085, .105), ("ffd27a", "ffb870", "ffe6a8")[k % 3], glow=1.5, detail=2) for k, v in enumerate(spots)]
    return out, spots


def draw(n):
    s, p = scenes.opened(None), Picture()
    s.clear()
    s.look = look(edge=1.0, rim="ffc890", shade="4a4a86")
    s.eye((0, 9.2, 1.55), (0, 0, 2.02), 62)
    s.air("6a78b8", .58)
    s.sun(2.5, "ffb878", -74, 20)
    ground = paving(s)
    # The town: near on both sides, and in the middle only far away.
    town = [*st.house(s, (9.2, -8.6, 0), 34, 4.4, 4., 2.6, 2, wall="ead6bc", roof="b84f3c", seed=1, lit_=True), *st.house(s, (8.6, -38, -2.2), 10, 4.4, 4., 2.6, 1, wall="dccfc4", roof="5a6a8a", seed=5, lit_=True),
            *st.house(s, (-8.9, -7.6, 0), -36, 4.4, 4., 2.6, 2, wall="e8dccb", roof="a8483a", seed=2, lit_=True), *st.house(s, (-6.3, -13.0, 0), -20, 4.2, 4., 2.6, 2, wall="dccfc4", roof="5a6a8a", seed=4, lit_=True), *st.house(s, (-9.6, -17, 0), -24, 4.6, 4., 2.6, 3, wall="e6d2b8", roof="b84f3c", seed=6, lit_=True)]
    tree = blossoming(s, 6.0, -2.4, 0)
    lines = [lamps(s, (4.6, -2.6, 4.05), (7.4, -6.6, 4.9), 7), lamps(s, (-7.6, -5.9, 5.2), (-5.4, -11.2, 5.6), 9)]
    lights = [o for l, _ in lines for o in l]
    # They.
    spots = (((3.15, 1.1), 1.42), ((-3.15, 1.1), 1.42), ((5.0, -.9), 1.36), ((-5.0, -.9), 1.36))
    who = {1: (0,), 2: (0, 1), 3: (0, 1, 2), 4: (0, 1, 2, 3)}[n]
    stones, green = [], []
    for i in who:
        (x, y), size = spots[i]
        stones += plinth(s, x, y)
        q = 1 if i % 2 == 0 else -1
        f = st.quarrel(s, i, "spring", spot=(x, y), z=.42, size=size)[0]
        if i < 2:
            st.pointing(f, "_l" if q > 0 else "_r", V((x + 4 * q, y - .8, 4.5)))
            st.pointing(f, "_r" if q > 0 else "_l", V((x - 4 * q, y + .5, 2.30)))
        stones += [f, *st.mossy(s, f, 9., .5)]
        if i == 0:
            stones += st.nested(s, f, True, dull=True)
            h = f.spot("Head")
            green += bird(s, h + V((-.62, .10, .82)), .17, 25, "f2c24c", True, "d8963a", .8)
        green += wreath(s, f)
        green += [*flowers(s, x, y + .85, .95, .14, 16, 3 + i, z=0.), *grass(s, x, y + .8, 1.0, .2, 26, 5 + i, z=0.)]
    if n == 1:                                              # nobody to quarrel with: a child stands in for him
        x, y = -3.15, 1.1
        stones += plinth(s, x, y)
        c = child(s, 4, x, y, .42, size=1.42).look((6, y + 1.7, 0))
        c.bow(10).nod(-12, 0)
        m = c.root.matrix_world.copy()
        c.reach("_l", m @ V((-.10, .62, 1.62)), (-.6, -.3, -1)).fingers("_l", .5)
        c.reach("_r", m @ V((.62, -.42, 1.72)), (.5, -.3, -1)).fingers("_r", .5)
        face_of(s, c, "laugh")
        green += [c, *flowers(s, x, y + .85, .95, .14, 14, 4, z=0.)]
    if 0 in who:
        s.lamp(h + V((.35, .95, .35)), "ffd890", 26, .25)
    animals = hare(s, -2.0, 2.0, 1.0, 150)
    sides = [*flowers(s, 5.6, 2.3, 1.4, .5, 40, 7, z=0.), *flowers(s, -5.6, 2.4, 1.4, .5, 36, 8, z=0.), *grass(s, 5.6, 2.2, 1.6, .6, 60, 7, z=0.), *grass(s, -5.6, 2.3, 1.6, .6, 60, 8, z=0.)]
    for at in (V((3.4, 2.6, 2.6)), V((-3.4, 2.6, 2.6))):
        s.lamp(at, "ffc890" if at.x > 0 else "b8c8ff", 90, .5)
    everything = [*ground, *town, *tree, *lights, *stones, *green, *animals, *sides]
    a = finish(s.shoot(W, H, only=everything), brush=1.5, outer=1.35, inner=.6, ink="141a30", haze=("4a5288", .90, 10, 17), bloom=.35)

    # The evening behind them: warm where the sun went down, dark blue in the middle.
    yy, xx = np.mgrid[0:H, 0:W].astype(F)
    u, v = xx / W, yy / H
    base = scenes.sky(p, "4a5490", "141d3c", "5a6098", .35, .62, 12)
    warm = np.exp(-((u - .27) / .155) ** 2 - ((v - .60) / .30) ** 2)[..., None]
    base = base * (1 - .95 * warm) + (ink.rgb("ff8f5c") * (1 - warm) + ink.rgb("ffd08a") * warm) * .95 * warm
    base = scenes.skyline(p, base.astype(F), .70, "343d6c", 11, .11, 60)
    base = base.astype(F)
    out = ink.over(base, a)
    dusk = np.where(u < .5, 1 - ink.smooth(u, .20, .46), ink.smooth(u, .60, .84) * .75)[..., None]
    out = ink.grade(out, expose=.93, contrast=1.06, sat=1.02) * (ink.rgb("a8b4e8") * (1 - dusk) + ink.rgb("fff0dc") * dusk)
    mid = np.exp(-(np.abs(u - .5) / .185) ** 3.2)[..., None]  # calm where the menu stands
    calm = ink.rgb("1b2850") * (1.05 - .35 * np.abs(v - .45))[..., None]
    out = out * (1 - .80 * mid) + calm * .80 * mid
    low = (ink.smooth(v, .80, 1.06) * (.35 + .5 * mid[..., 0]))[..., None]
    out = out * (1 - low) + ink.rgb("141c38") * low
    sparks = [s.on_screen(q) for _, line in lines for q in line]
    glow = ink.light(W, H, "ffb860", [(*xy[:2], .035, .55) for xy in sparks])
    out = np.clip(out + glow[..., :3] * (glow[..., 3:] if glow.shape[2] == 4 else 1), 0, 1)
    r = np.random.default_rng(6)
    flies = ink.light(W, H, "ffe6a0", [(x, r.uniform(.45, .95), .006, r.uniform(.4, .9)) for x in np.r_[r.uniform(.02, .32, 20), r.uniform(.70, .98, 16)]])
    out = np.clip(out + flies[..., :3] * (flies[..., 3:] if flies.shape[2] == 4 else 1), 0, 1)
    OUT.mkdir(parents=True, exist_ok=True)
    ink.save(OUT / f"TitleStatues{n}.png", out.astype(F))
    print(f"DRAWN TitleStatues{n}", flush=True)


if __name__ == "__main__":
    for n in [int(a) for a in sys.argv[sys.argv.index("--") + 1:] if a.isdigit()] or (1, 2, 3, 4):
        draw(n)
