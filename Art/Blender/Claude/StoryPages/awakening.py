"""Awakening, three pages: one hill in three ages; the night the king fell; and the morning you woke."""
import numpy as np

from cuts import get
from inkkit import F, behind, bits, blur, crop, light, lum, paint, polygon, rays, rgb, smooth, vignette
from telling import GOLD, Panel, arcs, out_of, panel, tone

WARM = dict(sat=.72, contrast=1.05, dark="3a2230", light="ffe2b0", tone=.34)
FAIR = dict(sat=.95, contrast=1.05, expose=1.04, dark="3b1f3c", light="fff0c4", tone=.18)
LOST = dict(sat=.85, contrast=1.08, dark="1d1038", light="e6ccff", tone=.38)
NIGHT = dict(sat=.85, contrast=1.1, dark="120a28", light="e8d8ff", tone=.3)
MORN = dict(sat=.92, contrast=1.08, dark="1b1038", light="ffe3d2", tone=.22)
PAIR = polygon([(1330, 400), (1660, 400), (1674, 660), (1330, 670)], (941, 1671))      # the two watchers in 38


# ---- page one: a dead valley is planted, blooms under a crown, and is given up ---------------------------------------------
@panel("Awakening")
def dead():
    p = Panel("dead", [(40, 40), (598, 40), (573, 392), (40, 420)], view=(400, 640, 730), enter="fade", seconds=2.8, sound="HighWind")
    seed = get("seedling")
    p.put(vignette(tone(p.look(behind("36", seed[1])), **WARM), .3), come=(.02, 0, 1.0))
    p.put(tone(p.look_cut(seed), **{**WARM, "sat": .9}), come=(-.035, -.02, 1.05))
    return p.put(bits(p.w, p.h, "dust", 60, "ffdca8", .006, 3, alpha=.5), come=(-.05, .02, 1.05), add=True)


@panel("Awakening")
def planted():
    p = Panel("planted", [(40, 436), (572, 409), (538, 1040), (40, 1040)], view=(1330, 560, 590), enter="up", seconds=2.8, sound="Reform")
    how = dict(sat=.92, contrast=1.05, dark="33202e", light="ffe6b8", tone=.2)
    k, s = get("kneeler"), get("standers")
    root = np.clip(lum(paint("36")) * 1.5 - .55, 0, 1) * polygon([(760, 940), (900, 820), (1080, 640), (1200, 640), (1360, 800), (1360, 900), (1000, 942)], paint("36").shape[:2])
    p.put(vignette(tone(p.look(behind("36", k[1], s[1], patch=True)), **how), .35, at=(.4, .7)), come=(.02, 0, 1.0))
    p.put(tone(p.look_cut(s), **how), come=(.045, 0, 1.0))
    p.put(tone(p.look_cut(k), **how), come=(-.03, -.01, 1.04))
    p.put(np.dstack([p.look(paint("36") * rgb(GOLD)), p.look(blur(root, 1.2))]), alpha=(0, .8), add=True)
    return p.put(light(p.w, p.h, GOLD, [(.24, .67, .5, .7), (.24, .67, .14, .5)]), alpha=(0, .55), come=(0, 0, .7), add=True)


@panel("Awakening")
def crowned():
    p = Panel("crowned", [(613, 40), (1341, 40), (1355, 430), (588, 391)], view=(470, 262, 880), enter="right", seconds=2.8, sound="BellWest")
    r = get("ruler")
    p.put(tone(p.look(behind("02", r[1], patch=True)), **FAIR), come=(.03, 0, 1.0))
    p.put(rays(p.w, p.h, "f0d8ff", (.44, .36), range(-170, 0, 24), .06, .7, .5), alpha=(0, .5), come=(0, 0, .8), add=True)
    p.put(tone(p.look_cut(r), **FAIR), come=(-.03, -.045, 1.05))
    return p.put(light(p.w, p.h, "ffe9b0", [(.44, .3, .3, .6)]), alpha=(0, .38), add=True)


@panel("Awakening")
def kingdom():
    p = Panel("kingdom", [(587, 408), (1356, 447), (1378, 1040), (553, 1040)], view=(1236, 440, 800), enter="ink", seconds=3.4, sound="Harbour")
    king = get("king")
    p.put(tone(p.look(behind("37", king[1], patch=True)), **FAIR), come=(.03, .01, 1.0))
    p.put(light(p.w, p.h, "fff0c0", [(.71, .07, .42, .6)]), alpha=(.1, .4), add=True)
    p.put(tone(p.look_cut(king), **FAIR), come=(-.04, -.03, 1.07))
    return p.put(bits(p.w, p.h, "petal", 26, "fff1ea", .011, 5), come=(-.12, .1, 1.1))


@panel("Awakening")
def given():
    p = Panel("given", [(1361, 40), (1880, 40), (1880, 655), (1388, 684)], view=(1405, 405, 505), enter="cut", seconds=3.0, shake=.3, sound="Alarm")
    p.put(vignette(tone(p.look(behind("38", extra=PAIR, reach=2, patch=True)), **LOST), .3), come=(.02, .01, 1.0))
    p.put(light(p.w, p.h, "c58bff", [(.45, .3, .7, .7), (.1, .55, .4, .5)]), alpha=(0, .45), come=(-.2, 0, .8), add=True)
    p.put(tone(p.look_cut(get("king")), sat=.55, expose=.5, contrast=1.1, dark="140a26", light="b98cff", tone=.45), come=(-.05, -.02, 1.06))
    return p.put(bits(p.w, p.h, "splinter", 46, "f0dcff", .013, 8, lean=-.7), come=(.2, -.18, 1.1), alpha=(0, 1))


@panel("Awakening")
def lost():
    p = Panel("lost", [(1389, 700), (1880, 671), (1880, 1040), (1403, 1040)], view=(585, 392, 850), enter="up", seconds=3.0, sound="Dissolve")
    a, b = get("pears"), get("kite")
    p.put(tone(p.look(behind("04", a[1], b[1], patch=True, deep=0), (760, 420, 850)), **LOST), come=(.02, 0, 1.0))
    p.put(tone(p.look_cut(b, (1185, 455, 850)), **LOST), come=(.04, 0, 1.0))
    p.put(tone(p.look_cut(a), **LOST), come=(-.04, -.01, 1.05))
    return p.put(bits(p.w, p.h, "splinter", 40, "ffffff", .02, 4, lean=-.6), come=(.15, -.12, 1.0), alpha=(0, 1))


# ---- page two: the king falls, one with your mask stands over him, and the crown flies apart over the land -----------------
@panel("Awakening", 1)
def fallen():
    p = Panel("fallen", [(40, 40), (1196, 40), (1130, 596), (40, 566)], view=(1100, 575, 1140), enter="cut", seconds=3.4, shake=.8, sound="ShieldCrack")
    f, l, r = get("fallen"), get("crown_l"), get("crown_r")
    p.put(tone(p.look(behind("03", f[1], l[1], r[1])), **NIGHT), come=(.015, 0, 1.0))
    p.put(light(p.w, p.h, "e2c6ff", [(*p.at(1240, 830), .32, .8)]), alpha=(1, .35), come=out_of(.6, .82, .5), add=True)
    p.put(tone(p.look_cut(f), **NIGHT), come=(-.03, 0, 1.03))
    p.put(tone(p.look_cut(l), sat=1.1, expose=1.1), come=(.035, .05, .97))
    p.put(tone(p.look_cut(r), sat=1.1, expose=1.1), come=(-.045, .07, .95))
    return p.put(bits(p.w, p.h, "splinter", 34, "ffe9c0", .008, 11, lean=-.9), come=(0, -.1, .72), alpha=(1, .9))


@panel("Awakening", 1)
def over_him():
    p = Panel("over_him", [(1218, 40), (1880, 40), (1880, 616), (1150, 597)], view=(1135, 330, 850), enter="down", seconds=2.8, sound="RearBell")
    w, h = p.w, p.h
    gone = polygon([(800, 20), (1215, 20), (1290, 330), (1610, 530), (1600, 570), (1250, 420), (1190, 580), (1020, 580), (800, 500)], paint("03").shape[:2])
    p.put(tone(p.look(behind("03", extra=gone, patch=True), (1330, 330, 640)), expose=.5, **NIGHT), come=(.02, 0, 1.0))
    y, x = np.mgrid[0:h, 0:w].astype(F)
    mx, my = p.at(1165, 265)
    d = np.hypot(x - mx * w, y - my * h) / (.27 * w)
    moon = crop(paint("03"), (985, 0, 1060, 75), w, h)
    p.put(np.dstack([moon * .3 + rgb("e8d6ff") * .66, smooth(1 - d, 0, .015)]), come=(.012, .02, 1.0))
    p.put(light(w, h, "a98aff", [(mx, my, .8, .7)]), alpha=(.4, .7), add=True)
    q = p.look_cut(get("double"))
    c, a = q[..., :3], q[..., 3]
    # Night on him: dark against the moon, with a thin violet edge; only the mask still catches light.
    dark = tone(c, expose=.34, sat=.5, contrast=1.15, dark="0c0620", light="8a62d8", tone=.5)
    fx, fy = p.at(1105, 300)
    face = np.exp(-(((x / w - fx) / .055) ** 2 + ((y / h - fy) / .085) ** 2) ** 1.5)[..., None]
    rim = np.clip(a - blur(a, 5), 0, 1)[..., None] * 1.3
    p.put(np.dstack([np.clip(dark * (1 - face) + tone(c, expose=.8, sat=.6) * face + rgb("a47cff") * rim, 0, 1), a]), come=(.05, -.04, 1.05))
    return p.put(bits(w, h, "splinter", 20, "caa4ff", .010, 14, lean=-.8), come=(.1, -.14, 1.0), alpha=(0, 1))


@panel("Awakening", 1)
def mask():
    p = Panel("mask", [(40, 588), (706, 606), (664, 1040), (40, 1040)], view=(1130, 300, 430), enter="cut", seconds=2.8, shake=.5, sound="EchoBreak")
    d = get("double")
    p.put(tone(p.look(behind("m20", d[1])), expose=.6, **NIGHT), come=(.02, 0, 1.0))
    p.put(light(p.w, p.h, "9a5cff", [(.2, .5, .7, .8), (.95, .3, .5, .6)]), alpha=(.3, .9), add=True)
    p.put(tone(p.look_cut(d), sat=.8, contrast=1.15, dark="1a0c36", light="f2e6ff", tone=.4), come=(-.03, -.03, 1.12))
    return p.put(bits(p.w, p.h, "splinter", 18, "d9b4ff", .014, 21, clear=(.47, .5, .4)), come=(.1, -.1, 1.0), alpha=(0, 1))


@panel("Awakening", 1)
def scattered():
    p = Panel("scattered", [(728, 607), (1880, 638), (1880, 1040), (686, 1040)], view=(945, 325, 1420), enter="ink", seconds=3.4, sound="Shard")
    night = dict(expose=.62, sat=.8, contrast=1.1, dark="0c0a2a", light="b7a4ff", tone=.4)
    p.put(vignette(tone(p.look(behind("38", extra=PAIR, reach=2, patch=True)), **night), .3, at=(.8, .3)), come=(0, .02, 1.05))
    r, g = p.shows(), p.at(1400, 170)
    at = (1400 - r[0]) / (r[2] - r[0]), (170 - r[1]) / (r[3] - r[1])
    p.put(light(p.w, p.h, "ffdf9a", [(*g, .3, .7), (*g, .08, .8)]), come=out_of(*at, .5), alpha=(1, .6), add=True)
    ends = [(.02, .30), (.10, .72), (.33, .92), (.56, .80), (.76, .93), (.97, .55)]
    return p.put(arcs(p.w, p.h, at, ends, "ffc860", .0055, bend=.18, seed=4), come=out_of(*at, .12), add=True)


# ---- page three: your last fight, your broken sword, a lamp somebody left, and two of you ----------------------------------
@panel("Awakening", 2)
def duel():
    p = Panel("duel", [(40, 40), (1010, 40), (974, 424), (40, 450)], view=(1110, 400, 900), enter="cut", seconds=3.0, shake=.6, sound="Parry")
    d = get("duel")
    p.put(vignette(tone(p.look(behind("21", d[1], patch=True, deep=0)), expose=.55, **MORN), .35), come=(.02, 0, 1.0))
    c = p.look_cut(d)
    p.put(tone(c, sat=1.25, expose=.8, contrast=1.3, dark="2a1058", light="ffffff", tone=.1), come=(0, -.015, 1.02))
    ghost = c.copy()
    ghost[..., 3] *= .6
    p.put(ghost, come=(-.10, 0, 1.0), end=(-.035, 0, 1.0), alpha=(.5, .06), add=True)
    g = p.at(1120, 325)
    return p.put(light(p.w, p.h, "e6c8ff", [(*g, .28, .8), (*g, .07, .9)]), come=out_of(.5, .45, .4), alpha=(1, .2), add=True)


@panel("Awakening", 2)
def broken():
    p = Panel("broken", [(1032, 40), (1880, 40), (1880, 399), (996, 423)], view=(990, 750, 1000), enter="right", seconds=2.8, sound="ShieldCrack")
    p.put(vignette(tone(p.look(paint("21")), **MORN), .35), come=(.03, 0, 1.04))
    g = p.at(1002, 750)
    p.put(light(p.w, p.h, "c48cff", [(*g, .2, .8), (*g, .06, .8)]), alpha=(1, .35), add=True)
    return p.put(bits(p.w, p.h, "petal", 16, "ffe6ee", .012, 17), come=(-.14, .22, 1.05))


@panel("Awakening", 2)
def asleep():
    p = Panel("asleep", [(40, 472), (720, 453), (676, 1040), (40, 1040)], view=(262, 560, 500), enter="fade", seconds=3.6, sound="Refuge")
    s = get("sleeper")
    how = dict(expose=1.3, sat=.95, dark="1b1636", light="ffe6bc", tone=.15)
    p.put(tone(p.look(behind("m03", s[1])), **how), come=(.015, 0, 1.0))
    p.put(tone(p.look_cut(s), **how), come=(-.02, 0, 1.03))
    g = p.at(317, 605)
    p.put(light(p.w, p.h, "ffb95e", [(*g, .42, .6), (*g, .1, .5)]), alpha=(.05, .75), add=True)
    return p.put(bits(p.w, p.h, "petal", 12, "ffd9dd", .016, 6), come=(-.1, .16, 1.05))


@panel("Awakening", 2)
def two():
    p = Panel("two", [(742, 453), (1880, 421), (1880, 1040), (698, 1040)], view=(870, 465, 1540), enter="left", seconds=4.2, sound="Record")
    a, b = get("amber"), get("teal")
    how = dict(sat=1., contrast=1.06, dark="1d1440", light="fff2dc", tone=.12)
    p.put(tone(p.look(behind("01", a[1], b[1], patch=True)), expose=.88, **how), come=(.02, 0, 1.0))
    p.put(tone(p.look_cut(b), **how), come=(.09, .05, .96), alpha=(0, 1))
    p.put(light(p.w, p.h, "6df0ff", [(*p.at(1500, 60), .16, .5), (*p.at(1145, 158), .03, .9)]), alpha=(0, .7), add=True)
    p.put(tone(p.look_cut(a), **how), come=(-.05, -.04, 1.05))
    p.put(light(p.w, p.h, "ffc25a", [(*p.at(650, 330), .03, .7), (*p.at(705, 328), .03, .7)]), alpha=(0, .8), add=True)
    return p.put(bits(p.w, p.h, "ember", 30, "ffc46a", .006, 9), come=(.12, .1, .9), alpha=(.3, 1), add=True)
