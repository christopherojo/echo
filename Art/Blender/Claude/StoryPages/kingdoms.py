"""The pages of the other stages. Each one: where are we, what is wrong here, what do we want here."""
import numpy as np

from cuts import get
from inkkit import F, behind, bits, blur, crop, grade, light, lum, paint, polygon, rays, rgb, rim, smooth, vignette
from telling import Panel, arcs, crown, panel, ring_panel, tone

SUN = dict(sat=1.0, contrast=1.04, dark="2a1c40", light="fff3d6", tone=.1)
CLEAR = dict(sat=1.0, contrast=1.08, dark="140e30", light="f6ecff", tone=.1)


# ---- 2 · War front and Saltcoast --------------------------------------------------------------------------------------------
@panel("WarFront")
def first():
    p = Panel("first", [(40, 40), (640, 40), (599, 566), (40, 576)], view=(1130, 378, 860), enter="fade", seconds=3.4, sound="Shard")
    h, s = get("holder"), get("shard")
    how = dict(sat=1.02, contrast=1.06, expose=1.12, dark="1b1233", light="fff0d8", tone=.12)
    p.put(tone(p.look(behind("m28", h[1], s[1])), **how), come=(.02, 0, 1.0))
    p.put(tone(p.look_cut(h), **how), come=(.03, -.01, 1.03))
    p.put(tone(p.look_cut(s), sat=1.05, expose=1.1), come=(0, -.07, .96))
    g = p.at(925, 370)
    return p.put(light(p.w, p.h, "ffc65e", [(*g, .3, .6), (*g, .07, .5)]), alpha=(0, .6), add=True)


@panel("WarFront")
def ring():
    return ring_panel([(58, 58), (318, 58), (307, 204), (58, 210)], 0)


@panel("WarFront")
def war():
    p = Panel("war", [(662, 40), (1880, 40), (1880, 546), (622, 566)], view=(740, 440, 1420), enter="right", seconds=3.4, shake=.3, sound="SoldierSweep")
    b = get("banner")
    how = dict(sat=.95, contrast=1.08, dark="1d1038", light="f4e4ff", tone=.2)
    p.put(tone(p.look(behind("09", b[1], patch=True)), **how), come=(.03, 0, 1.0))
    f = tone(p.look_cut(b), **how)
    p.put(f, come=(-.05, 0, 1.04))
    return p.put(bits(p.w, p.h, "splinter", 30, "ecd6ff", .008, 31, lean=-.5), come=(-.2, -.05, 1.05))


@panel("WarFront")
def she_sees():
    p = Panel("she_sees", [(40, 599), (838, 585), (786, 1040), (40, 1040)], view=(575, 185, 580), enter="cut", seconds=3.0, sound="Alarm")
    s = get("saltlord")
    how = dict(sat=.95, contrast=1.08, dark="24122e", light="ffeccc", tone=.15)
    p.put(tone(p.look(behind("10", s[1])), sat=.35, expose=.42, contrast=1.1, dark="150a2c", light="8c5cd6", tone=.75), come=(.02, 0, 1.0))
    # What she sees in you: the one with the mask.
    p.put(light(p.w, p.h, "8f4dff", [(.74, .42, .6, .8)]), alpha=(0, .8), add=True)
    p.put(tone(p.look_cut(get("double"), (880, 340, 1240)), sat=.35, contrast=1.1, dark="2a1058", light="eccfff", tone=.72), come=(.08, 0, 1.0), alpha=(0, .95))
    body = polygon([(-2, -2), (660, -2), (660, 380), (760, 700), (760, 942), (-2, 942)], paint("10").shape[:2])
    p.put(tone(p.look_cut((s[0], s[1] * blur(body, 26))), **how), come=(-.05, -.02, 1.06))
    return p.put(bits(p.w, p.h, "splinter", 16, "d9b4ff", .012, 33, clear=(.3, .45, .4)), come=(.14, -.1, 1.0), alpha=(0, 1))


@panel("WarFront")
def hook():
    p = Panel("hook", [(861, 585), (1880, 568), (1880, 1040), (809, 1040)], view=(925, 410, 1440), enter="right", seconds=3.4, shake=.9, sound="Hook")
    s = get("hooklord")
    p.put(tone(p.look(behind("m14", s[1], patch=True)), **SUN), come=(.04, 0, 1.0))
    p.put(tone(p.look_cut(s), **SUN), come=(-.07, .03, .97))
    return p.put(bits(p.w, p.h, "petal", 26, "ff5fa8", .016, 35), come=(-.25, .03, 1.05))


# ---- 3 · The Salt Pans ------------------------------------------------------------------------------------------------------
@panel("SaltPans")
def points():
    p = Panel("points", [(40, 40), (1030, 40), (974, 476), (40, 520)], view=(840, 330, 1240), enter="fade", seconds=3.0, sound="Gull1")
    s = get("saltlord")
    p.put(tone(p.look(behind("10", s[1], patch=True)), **SUN), come=(.03, 0, 1.0))
    return p.put(tone(p.look_cut(s), **SUN), come=(-.05, -.02, 1.05))


@panel("SaltPans")
def drowned():
    p = Panel("drowned", [(1052, 40), (1880, 40), (1880, 435), (997, 475)], view=(1250, 640, 780), enter="right", seconds=3.0, sound="TideDraw")
    a = paint("11")
    p.put(vignette(tone(p.look(a), expose=.86, sat=1.0, contrast=1.25, dark="1d1038", light="f0dcff", tone=.25), .3), come=(.03, .02, 1.04))
    glint = np.clip(lum(a) * 2.2 - 1.5, 0, 1) * smooth(np.arange(a.shape[0]) / a.shape[0], .78, .86)[:, None]
    p.put(np.dstack([p.look(a) * .5 + .5, p.look(blur(glint.astype(F), 1)) * .7]), come=(-.05, 0, 1.0), end=(.02, 0, 1.0), alpha=(0, .4), add=True)
    return p.put(bits(p.w, p.h, "splinter", 26, "f3e2ff", .010, 41, lean=-1.0), come=(.05, -.25, 1.0), alpha=(0, 1))


@panel("SaltPans")
def ray():
    p = Panel("ray", [(40, 542), (1880, 457), (1880, 1040), (40, 1040)], view=(920, 420, 1450), enter="ink", seconds=3.8, shake=.7, sound="RayDive")
    r = get("ray")
    p.put(tone(p.look(behind("m09", r[1], patch=True)), **CLEAR), come=(.025, 0, 1.0))
    p.put(tone(p.look_cut(r), **CLEAR), come=(-.09, -.07, .97))
    p.put(light(p.w, p.h, "c98bff", [(*p.at(1355, 305), .12, .8)]), alpha=(.1, .8), come=(-.09, -.07, .97), add=True)
    return p.put(bits(p.w, p.h, "snow", 60, "ffffff", .004, 43, alpha=.9), come=(-.14, -.12, .95), add=True)


@panel("SaltPans")
def ring():
    return ring_panel([(66, 770), (420, 752), (438, 1014), (66, 1014)], 1)


# ---- 4 · Greenwood ----------------------------------------------------------------------------------------------------------
@panel("Greenwood")
def village():
    p = Panel("village", [(40, 40), (1150, 40), (1102, 535), (40, 566)], view=(870, 450, 1540), enter="fade", seconds=3.2, sound="Harbour")
    s = get("woodlord")
    p.put(tone(p.look(behind("12", s[1], patch=True)), **SUN), come=(.03, 0, 1.0))
    p.put(tone(p.look_cut(s), **SUN), come=(-.045, -.02, 1.05))
    return p.put(rays(p.w, p.h, "fff0a0", (.78, -.1), (70, 95, 115, 135), .07, 1.2, .5, 3), alpha=(.2, .7), come=(.03, 0, 1.0), add=True)


@panel("Greenwood")
def fled():
    p = Panel("fled", [(1172, 40), (1880, 40), (1880, 512), (1125, 535)], view=(900, 330, 880), enter="right", seconds=3.2, sound="DistantCall")
    f = get("fled")
    how = dict(sat=.62, contrast=1.08, expose=.8, dark="14213a", light="dfe6d0", tone=.35)
    p.put(vignette(tone(p.look(behind("ev", f[1], patch=True)), **how), .4, at=(.48, .5)), come=(.02, 0, 1.0))
    c = p.look_cut(f)
    c[..., :3] = grade(c[..., :3], expose=1.5, dark="7a4ae0", light="f2dcff", tone=.5)
    p.put(np.dstack([np.zeros(c.shape[:2] + (3,), F) + rgb("a86bff"), blur(c[..., 3], 16) * .9]), come=(0, -.05, 1.0), add=True)
    return p.put(c, come=(0, -.05, 1.0))


@panel("Greenwood")
def antlers():
    p = Panel("antlers", [(40, 588), (590, 572), (556, 1040), (40, 1040)], view=(720, 290, 600), enter="down", seconds=2.8, sound="BellEast")
    p.put(vignette(tone(p.look(paint("13")), sat=.95, contrast=1.1, dark="142036", light="fff0cc", tone=.18), .3), come=(0, .035, 1.05))
    a = p.look(paint("13"))
    lit = smooth(a[..., 0] - a[..., 2] * .7, .25, .5) * smooth(lum(a), .55, .8)
    p.put(np.dstack([np.zeros_like(a) + rgb("ffcf6e"), blur(lit, 6)]), come=(0, .035, 1.05), alpha=(0, .7), add=True)
    return p.put(bits(p.w, p.h, "petal", 20, "a8c46a", .014, 51), come=(-.1, .25, 1.05))


@panel("Greenwood")
def stag():
    p = Panel("stag", [(612, 571), (1880, 535), (1880, 1040), (578, 1040)], view=(960, 400, 1330), enter="cut", seconds=3.8, shake=.9, sound="RearBell")
    s = get("stag")
    p.put(tone(p.look(behind("m17", s[1], patch=True)), **CLEAR), come=(.03, 0, 1.0))
    p.put(tone(p.look_cut(s), **CLEAR), come=(-.05, -.04, .97))
    p.put(light(p.w, p.h, "c98bff", [(*p.at(930, 500), .1, .8)]), alpha=(.1, .8), come=(-.05, -.04, .97), add=True)
    return p.put(bits(p.w, p.h, "petal", 26, "b9cf7a", .009, 53), come=(-.22, .1, 1.05))


@panel("Greenwood")
def ring():
    return ring_panel([(1532, 788), (1866, 770), (1866, 1022), (1512, 1022)], 2)


# ---- 5 · Highmarch ----------------------------------------------------------------------------------------------------------
@panel("Highmarch")
def climb():
    p = Panel("climb", [(40, 40), (1250, 40), (1188, 640), (40, 610)], view=(960, 420, 1380), enter="fade", seconds=3.4, sound="HighWind")
    a, b = get("run_a22"), get("run_b22")
    p.put(tone(p.look(behind("m22", a[1], b[1], patch=True)), **SUN), come=(.025, 0, 1.0))
    p.put(tone(p.look_cut(b), **SUN), come=(-.03, -.05, 1.03))
    p.put(tone(p.look_cut(a), **SUN), come=(-.045, -.06, 1.04))
    return p.put(bits(p.w, p.h, "snow", 70, "ffffff", .004, 61, alpha=.8), come=(-.12, .12, 1.05), add=True)


@panel("Highmarch")
def shut():
    p = Panel("shut", [(1272, 40), (1880, 40), (1880, 1040), (1168, 1040)], view=(520, 470, 640), enter="right", seconds=3.2, shake=.4, sound="PlateClose")
    s = get("highlord")
    how = dict(sat=.92, contrast=1.08, dark="161a3a", light="f4f2ff", tone=.16)
    p.put(tone(p.look(behind("14", s[1], patch=True)), **how), come=(.05, 0, 1.0))
    p.put(tone(p.look_cut(s), **how), come=(-.04, -.03, 1.06))
    return p.put(bits(p.w, p.h, "snow", 40, "ffffff", .010, 63, alpha=.8, clear=(.42, .2, .16)), come=(-.2, .1, 1.05), add=True)


@panel("Highmarch")
def cave():
    p = Panel("cave", [(40, 632), (590, 646), (552, 1040), (40, 1040)], view=(525, 312, 360), enter="up", seconds=2.8, sound="UnderSalt")
    p.put(vignette(tone(p.look(paint("m22")), sat=1.05, contrast=1.1, dark="0d1838", light="e6fbff", tone=.12), .45), end=(0, 0, 1.10))
    return p.put(light(p.w, p.h, "4fe6ff", [(*p.at(515, 325), .32, .7)]), alpha=(0, .7), add=True)


@panel("Highmarch")
def beyond():
    p = Panel("beyond", [(612, 647), (1187, 662), (1146, 1040), (574, 1040)], view=(1395, 190, 520), enter="ink", seconds=3.4, sound="DistantCall")
    p.put(tone(p.look(paint("m22")), sat=.95, contrast=1.1, expose=.82, dark="141438", light="ffe6d8", tone=.2), come=(0, -.03, 1.04))
    g = p.at(1505, 70)
    p.put(light(p.w, p.h, "ffc65e", [(*g, .42, .8), (*g, .07, .9)]), alpha=(0, .9), add=True)
    return p.put(arcs(p.w, p.h, (1.15, -.35), [(.72, .20, .2)], "ffc860", .012, bend=.1), come=(.18, .14, 1.0), alpha=(0, 1), add=True)


# ---- 6 · The Buried Pass ----------------------------------------------------------------------------------------------------
@panel("BuriedPass")
def bridge():
    p = Panel("bridge", [(40, 40), (690, 40), (586, 1040), (40, 1040)], view=(370, 470, 590), enter="fade", seconds=3.2, sound="HighWind")
    m = get("wayfarer")
    how = dict(sat=.92, contrast=1.08, dark="141a40", light="eadfff", tone=.18)
    p.put(tone(p.look(behind("15", m[1], patch=True)), **how), come=(.03, .02, 1.0))
    p.put(tone(p.look_cut(m), **how), come=(-.05, 0, 1.02))
    return p.put(bits(p.w, p.h, "snow", 70, "ffffff", .008, 71, alpha=.85), come=(.02, -.16, 1.05), add=True)


@panel("BuriedPass")
def swept():
    p = Panel("swept", [(712, 40), (1300, 40), (1268, 430), (671, 430)], view=(478, 500, 360), enter="down", seconds=2.8, shake=.4, sound="Surge")
    how = dict(sat=1., contrast=1.1, expose=1.12, dark="120e30", light="efe6ff", tone=.14)
    p.put(tone(p.look(behind("m15", get("ram")[1], patch=True)), **how), come=(-.05, -.04, 1.04))
    return p.put(bits(p.w, p.h, "splinter", 60, "ffffff", .014, 73, lean=.9, alpha=.8), come=(-.22, -.3, 1.05))


@panel("BuriedPass")
def piece():
    p = Panel("piece", [(1322, 40), (1880, 40), (1880, 430), (1290, 430)], view=(890, 130, 420), enter="right", seconds=2.8, sound="Shard")
    p.put(vignette(tone(p.look(paint("15")), sat=.95, contrast=1.1, expose=.85, dark="141a40", light="f0e2ff", tone=.2), .4, at=(.5, .4)), come=(.03, 0, 1.03))
    g = p.at(905, 85)
    return p.put(light(p.w, p.h, "ffc65e", [(*g, .34, .6), (*g, .1, .3)]), alpha=(0, .5), add=True)


@panel("BuriedPass")
def ram():
    p = Panel("ram", [(669, 452), (1880, 452), (1880, 1040), (608, 1040)], view=(1020, 455, 1270), enter="cut", seconds=3.8, shake=1., sound="HareLand")
    r = get("ram")
    p.put(tone(p.look(behind("m15", r[1], patch=True)), **CLEAR), come=(.03, .02, 1.0))
    p.put(tone(p.look_cut(r), **CLEAR), come=(.05, .04, .97))
    p.put(light(p.w, p.h, "c98bff", [(*p.at(1410, 280), .1, .8)]), alpha=(.1, .8), come=(.05, .04, .97), add=True)
    return p.put(bits(p.w, p.h, "splinter", 46, "ffffff", .009, 75, lean=.8), come=(0, -.2, .9), alpha=(1, .9))


@panel("BuriedPass")
def ring():
    return ring_panel([(1530, 786), (1866, 768), (1866, 1022), (1508, 1022)], 3)


# ---- 7 · Ashforge -----------------------------------------------------------------------------------------------------------
@panel("Ashforge")
def city():
    p = Panel("city", [(40, 40), (1110, 40), (1072, 462), (40, 486)], view=(850, 370, 1560), enter="fade", seconds=3.2, sound="Harbour")
    l, s = get("forgelord"), get("smith")
    p.put(tone(p.look(behind("16", l[1], s[1], patch=True)), **SUN), come=(.03, 0, 1.0))
    p.put(tone(p.look_cut(s), **SUN), come=(0, -.02, 1.02))
    return p.put(tone(p.look_cut(l), **SUN), come=(-.05, -.02, 1.05))


@panel("Ashforge")
def empty():
    p = Panel("empty", [(1132, 40), (1880, 40), (1880, 443), (1095, 461)], view=(1130, 480, 1040), enter="right", seconds=3.2, sound="Chain")
    g = get("gondola")
    p.put(tone(p.look(behind("m23", g[1], patch=True)), **SUN), come=(.02, 0, 1.0))
    p.put(light(p.w, p.h, "ff9a4a", [(*p.at(700, 150), .22, .6), (*p.at(910, 170), .16, .5)]), alpha=(0, .7), add=True)
    return p.put(tone(p.look_cut(g), **SUN), come=(.10, .06, 1.03))


@panel("Ashforge")
def furnace():
    p = Panel("furnace", [(40, 508), (610, 495), (566, 1040), (40, 1040)], view=(640, 265, 560), enter="down", seconds=3.0, sound="Winch")
    p.put(vignette(tone(p.look(paint("17")), sat=1., contrast=1.1, expose=.9, dark="2a1030", light="ffe0b0", tone=.18), .35, at=(.6, .4)), come=(0, .03, 1.04))
    p.put(light(p.w, p.h, "ffb04a", [(*p.at(715, 130), .36, .8), (*p.at(700, 300), .2, .5)]), alpha=(.1, .85), add=True)
    return p.put(bits(p.w, p.h, "ember", 50, "ffb45a", .008, 81), come=(.02, .22, 1.0), add=True)


@panel("Ashforge")
def pangolin():
    p = Panel("pangolin", [(632, 494), (1880, 466), (1880, 1040), (588, 1040)], view=(1010, 500, 1290), enter="cut", seconds=3.8, shake=.9, sound="ShieldCrack")
    c = get("pangolin")
    how = dict(sat=1., contrast=1.08, dark="1c0c28", light="ffeccc", tone=.1)
    p.put(tone(p.look(behind("m16", c[1], patch=True)), **how), come=(.03, 0, 1.0))
    p.put(tone(p.look_cut(c), **how), come=(.05, .02, .97))
    p.put(light(p.w, p.h, "c98bff", [(*p.at(1295, 430), .09, .8)]), alpha=(.1, .8), come=(.05, .02, .97), add=True)
    return p.put(bits(p.w, p.h, "ember", 60, "ffa040", .006, 83), come=(.04, -.2, .92), add=True)


@panel("Ashforge")
def ring():
    return ring_panel([(1530, 786), (1866, 768), (1866, 1022), (1508, 1022)], 4)


# ---- 8 · Fenlight -----------------------------------------------------------------------------------------------------------
@panel("Fenlight")
def boat():
    p = Panel("boat", [(40, 40), (1000, 40), (1000, 500), (40, 500)], view=(1110, 470, 1080), enter="fade", seconds=3.4, sound="Shallows1")
    b = get("boat")
    p.put(tone(p.look(behind("m25", b[1], patch=True)), expose=1.08, **SUN), come=(.02, 0, 1.0))
    p.put(tone(p.look_cut(b), expose=1.08, **SUN), come=(.10, -.02, 1.0))
    return p.put(light(p.w, p.h, "ffc060", [(*p.at(1006, 665), .08, .7), (*p.at(1110, 562), .06, .7)]), alpha=(.2, .8), add=True)


@panel("Fenlight")
def keeper():
    # The kind one: his face, and beside it the lamp he holds up for you.
    p = Panel("keeper", [(1022, 40), (1880, 40), (1880, 500), (1022, 500)], view=(480, 215, 720), enter="right", seconds=3.4, sound="Refuge")
    l, g = get("fenlord"), get("greatlamp")
    how = dict(sat=.98, contrast=1.04, dark="12143c", light="ffe6b8", tone=.16)
    tool = polygon([(640, 160), (900, 160), (900, 480), (640, 480)], paint("18").shape[:2])
    p.put(tone(p.look(behind("18", l[1], extra=tool, patch=True)), expose=.8, **how), come=(.03, 0, 1.0))
    v = (268, 345, 1080)
    q = p.at(660, 220, v)
    p.put(light(p.w, p.h, "ffb450", [(*q, .5, .7)]), alpha=(0, .75), add=True)
    p.put(tone(p.look_cut(l), **how), come=(-.04, -.02, 1.04))
    p.put(tone(p.look_cut(g, v), sat=1.05, expose=1.12), come=(.05, -.12, 1.03))
    return p.put(light(p.w, p.h, "ffd890", [(*q, .16, .7), (*q, .06, .5), (*p.at(480, 170), .22, .3)]), alpha=(0, .75), add=True)


@panel("Fenlight")
def for_the_lost():
    p = Panel("for_the_lost", [(40, 522), (700, 522), (700, 1040), (40, 1040)], view=(1000, 470, 620), enter="up", seconds=3.8, sound="BellEast")
    w, h = p.w, p.h
    f = get("float")
    one = np.maximum(polygon([(1075, 530), (1145, 530), (1145, 612), (1075, 612)], paint("m25").shape[:2]), polygon([(960, 610), (1060, 610), (1060, 720), (960, 720)], paint("m25").shape[:2]))
    water = behind("m25", get("boat")[1], extra=one, patch=True)
    p.put(vignette(tone(p.look(water, (1120, 610, 500)), expose=.62, sat=.9, dark="0a1030", light="9fb0ff", tone=.35), .4, at=(.5, .7)), come=(0, .01, 1.0))
    # Everyone lost in the valley, pale over the water ...
    y = np.mgrid[0:h, 0:w][0] / h
    for who, v, x in (("kite", (1125, 420, 1000), .03), ("pears", (640, 440, 1000), -.03)):
        c = p.look_cut(get(who), v)
        soft = np.dstack([blur(c[..., j], 2.5) for j in range(3)])
        c[..., :3] = grade(soft, sat=.3, dark="7d63d6", light="d9ccff", tone=.9) * .55 + rgb("ab94f0") * .45
        c[..., 3] *= (1 - smooth(y, .40, .64)) * .9
        p.put(c, come=(x, 0, 1.0), alpha=(0, .8))
    # ... and for each of them a lamp.
    pic, al, glow = np.zeros((h, w, 3), F), np.zeros((h, w), F), []
    spots = [(.16, .60, .05), (.33, .575, .042), (.50, .59, .046), (.67, .57, .042), (.84, .60, .05), (.08, .70, .075), (.27, .68, .07),
             (.60, .69, .072), (.80, .71, .078), (.42, .77, .10), (.93, .80, .11), (.18, .83, .12), (.68, .85, .13)]
    for x, yy, s in spots:
        sw, sh = int(s * w), int(s * w * 1.35)
        part = np.dstack([crop(f[0], (986, 636, 1030, 695), sw, sh), smooth(crop(f[1], (986, 636, 1030, 695), sw, sh), .05, .9)])
        X, Y = int(x * w - sw / 2), int(yy * h - sh / 2)
        a0, a1, b1 = max(0, -X), min(sw, w - X), min(sh, h - Y)
        k = part[:b1, a0:a1, 3]
        z = np.s_[Y:Y + b1, X + a0:X + a1]
        pic[z] = np.where((k > .01)[..., None], part[:b1, a0:a1, :3], pic[z])
        al[z] = np.maximum(al[z], k)
        glow += [(x, yy, s * 1.8, .38), (x, yy + s * w / h * 1.4, s * 1.0, .2)]
    p.put(np.dstack([np.clip(pic * 1.1, 0, 1), al]), come=(0, -.03, 1.0), alpha=(0, 1))
    return p.put(light(w, h, "ffb450", glow), come=(0, -.03, 1.0), alpha=(0, .9), add=True)


@panel("Fenlight")
def heron():
    p = Panel("heron", [(722, 522), (1880, 522), (1880, 1040), (722, 1040)], view=(1000, 545, 1280), enter="cut", seconds=3.8, shake=.8, sound="WakeReturn")
    c = get("heron")
    p.put(tone(p.look(behind("m18", c[1], patch=True)), **CLEAR), come=(.02, 0, 1.0))
    p.put(tone(p.look_cut(c), **CLEAR), come=(.03, .07, .99))
    return p.put(light(p.w, p.h, "ffb450", [(*p.at(1060, 790), .16, .9)]), alpha=(1, .35), add=True)


@panel("Fenlight")
def ring():
    return ring_panel([(1540, 790), (1862, 790), (1862, 1022), (1540, 1022)], 5)


# ---- 9 · The Lost Valley ----------------------------------------------------------------------------------------------------
@panel("LostValley")
def there():
    p = Panel("there", [(40, 40), (1240, 40), (1178, 622), (40, 592)], view=(1020, 420, 1270), enter="fade", seconds=3.6, sound="DistantCall")
    pair, k = get("pair26"), get("redkite")
    p.put(tone(p.look(behind("m26", pair[1], k[1], patch=True)), **SUN), come=(.025, 0, 1.0))
    p.put(tone(p.look_cut(k), **SUN), come=(-.05, -.06, 1.0))
    p.put(tone(p.look_cut(pair), **SUN), come=(-.02, -.03, 1.02))
    return p.put(bits(p.w, p.h, "petal", 26, "ffe2ee", .008, 91), come=(-.16, .1, 1.05))


@panel("LostValley")
def bread():
    p = Panel("bread", [(1262, 40), (1880, 40), (1880, 476), (1217, 460)], view=(325, 480, 590), enter="right", seconds=3.2, sound="Dissolve")
    b = get("bakers")
    how = dict(sat=.9, contrast=1.08, dark="1d1038", light="f2e2ff", tone=.25)
    p.put(tone(p.look(behind("32", b[1], patch=True)), **how), come=(.02, 0, 1.0))
    f = tone(p.look_cut(b), **how)
    for x, a in ((.13, .3), (.065, .5)):
        g = f.copy()
        g[..., :3] = grade(g[..., :3], sat=.3, dark="7a55c8", light="f4e4ff", tone=.6)
        p.put(rim(g, .3, "l"), end=(x, 0, 1.0), alpha=(0, a))
    return p.put(f, come=(-.05, 0, 1.0))


@panel("LostValley")
def waits():
    p = Panel("waits", [(40, 614), (1000, 640), (957, 1040), (40, 1040)], view=(1060, 432, 1120), enter="up", seconds=4.0, sound="HighWind")
    a, b = get("pears"), get("kite")
    how = dict(sat=1., contrast=1.05, dark="2a1846", light="ffeedd", tone=.18)
    p.put(tone(p.look(behind("04", a[1], b[1], patch=True, deep=0)), **how), come=(.03, 0, 1.0))
    p.put(tone(p.look_cut(b), **how), come=(-.025, 0, 1.02))
    return p.put(bits(p.w, p.h, "splinter", 26, "ffffff", .010, 93, lean=-.6, clear=(.75, .3, .2)), come=(.14, -.1, 1.0), alpha=(0, 1))


@panel("LostValley")
def hounds():
    p = Panel("hounds", [(1216, 482), (1880, 498), (1880, 1040), (979, 1040), (1021, 645)], view=(950, 452, 1390), enter="cut", seconds=3.8, shake=.6, sound="HareKick")
    c = get("hounds")
    how = dict(sat=1., contrast=1.06, dark="1a1030", light="fff0d6", tone=.1)
    p.put(tone(p.look(behind("m19", c[1], patch=True)), **how), come=(.03, 0, 1.0))
    p.put(tone(p.look_cut(c), **how), come=(-.04, -.05, .98))
    return p.put(bits(p.w, p.h, "petal", 18, "ffd9c8", .010, 95), come=(-.12, .14, 1.05))


# ---- 10 · The Old Capital ---------------------------------------------------------------------------------------------------
@panel("OldCapital")
def six():
    p = Panel("six", [(40, 40), (610, 40), (572, 560), (40, 548)], view=(1130, 500, 800), enter="fade", seconds=3.4, sound="Reform")
    h, s = get("holder"), get("shard")
    p.put(tone(p.look(behind("m28", h[1], s[1])), expose=.7, sat=.7, dark="120a28", light="b99cff", tone=.4), come=(.02, 0, 1.0))
    p.put(tone(p.look_cut(h), sat=1., contrast=1.06, expose=1.05, dark="1b1233", light="fff0d8", tone=.14), come=(.03, -.02, 1.03))
    c = p.at(925, 380)
    p.put(light(p.w, p.h, "ffc65e", [(*c, .5, .7)]), alpha=(0, .7), add=True)
    p.put(crown(p.w, p.h, 6, at=c, wide=.42, gap=0), come=(0, -.08, .94))
    return p.put(bits(p.w, p.h, "ember", 24, "ffd27a", .010, 101), come=(0, -.16, 1.0), alpha=(0, 1), add=True)


@panel("OldCapital")
def capital():
    p = Panel("capital", [(632, 40), (1880, 40), (1880, 756), (580, 726)], view=(1000, 420, 1300), enter="ink", seconds=3.8, sound="Travel")
    a, b = get("run_a27"), get("run_b27")
    p.put(tone(p.look(behind("m27", a[1], b[1], patch=True)), **CLEAR), come=(.025, 0, 1.0))
    p.put(light(p.w, p.h, "b77bff", [(*p.at(1350, 230), .4, .6), (*p.at(1348, 45), .06, .8)]), alpha=(0, .7), add=True)
    p.put(tone(p.look_cut(b), **CLEAR), come=(-.035, -.05, 1.03))
    return p.put(tone(p.look_cut(a), **CLEAR), come=(-.05, -.06, 1.04))


@panel("OldCapital")
def before_you():
    # Steps to an empty throne, and on them a lamp that somebody has set down already.
    p = Panel("before_you", [(40, 570), (571, 582), (537, 1040), (40, 1040)], view=(1260, 545, 480), enter="up", seconds=3.6, sound="Refuge")
    how = dict(sat=.8, contrast=1.08, expose=.62, dark="0e0c2c", light="b9a8ff", tone=.3)
    gone = polygon([(1200, 240), (1380, 240), (1380, 355), (1200, 355)], paint("m12").shape[:2])
    p.put(vignette(tone(p.look(behind("m12", extra=gone, patch=True)), **how), .4, at=(.4, .7)), come=(.02, 0, 1.0))
    v = (362, 540, 330)
    q = p.at(317, 606, v)
    p.put(light(p.w, p.h, "ffa948", [(*q, .5, .6), (q[0], q[1] + .1, .2, .4)]), alpha=(0, .85), add=True)
    p.put(tone(p.look_cut(get("lamp"), v), expose=1.1, sat=1.))
    return p.put(light(p.w, p.h, "ffd890", [(*q, .08, .6)]), alpha=(.1, .6), add=True)


@panel("OldCapital")
def yourself():
    p = Panel("yourself", [(579, 748), (1880, 778), (1880, 1040), (559, 1040)], view=(1150, 300, 640), enter="cut", seconds=4.0, shake=.6, sound="EchoBreak")
    d = get("double")
    how = dict(sat=.75, contrast=1.15, dark="160a30", light="f2e6ff", tone=.38)
    p.put(tone(p.look(behind("m20", d[1])), expose=.4, **how), come=(.02, 0, 1.0))
    p.put(light(p.w, p.h, "8f4dff", [(.12, .5, .4, .8), (.9, .5, .4, .8)]), alpha=(.2, .9), add=True)
    p.put(tone(p.look_cut(d), **how), come=(-.025, 0, 1.08))
    return p.put(bits(p.w, p.h, "splinter", 26, "d9b4ff", .008, 103, clear=(.47, .5, .6)), come=(.08, -.2, 1.0), alpha=(0, 1))
