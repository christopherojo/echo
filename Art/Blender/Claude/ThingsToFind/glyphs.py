"""The same things as small white drawings, for the pages between the stages, with the brush of the interface kit.

  python glyphs.py        (Python 3 with Pillow and numpy) writes glyphs/<name>.png
"""
import sys
from math import cos, pi, sin
from pathlib import Path

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parent / "InterfaceKit"))
import glyphs as kit
from glyphs import Sheet, greatsword, hood, star

kit.ROOT = ROOT / "glyphs"


def whirligig():
    s = Sheet()
    s.brush([(50, 42), (51, 70), (49, 97)], 6, press=(1, .8))
    for k in range(4):
        a = k * pi / 2 + .35
        u, w = (cos(a), sin(a)), (-sin(a), cos(a))
        put = lambda f, g: (50 + u[0] * f + w[0] * g, 40 + u[1] * f + w[1] * g)
        s.shape([put(4, 0), put(40, -2), put(36, 21), put(15, 20)], smooth=False)
        s.brush([put(8, 3), put(27, 15)], 2.6, ink=False)
    s.dot(50, 40, 8, ink=False).dot(50, 40, 5.4)
    s.save("whirligig")

def boat():
    s = Sheet()
    s.shape([(8, 67), (92, 67), (80, 90), (24, 90)], smooth=False)
    s.brush([(18, 75.5), (84, 75.5)], 2.8, ink=False)
    s.brush([(48, 64), (48, 6)], 5, press=(1, .7), smooth=False)
    s.shape([(54, 9), (54, 60), (87, 60), (75, 34)], smooth=False)
    s.shape([(42, 18), (42, 60), (14, 60)], smooth=False)
    s.save("boat")

def float_():
    s = Sheet().dot(50, 53, 41)
    s.dot(50, 53, 41 * .55, ink=False).dot(50, 53, 41 * .55 - 4.4)
    for pts in ([(50, 8), (50, 98)], [(50, 10), (22, 28), (12, 53), (22, 78), (50, 97)], [(50, 10), (78, 28), (88, 53), (78, 78), (50, 97)], [(9, 53), (91, 53)]):
        s.brush(pts, 3, ink=False, press=(1, 1))
    s.shape([(40, 4), (60, 4), (57, 15), (43, 15)], smooth=False)
    s.brush([(24, 40), (30, 31), (38, 26)], 4.6, ink=False)
    s.save("float")

def owl():
    s = Sheet().shape([(50, 16), (70, 17), (85, 5), (85, 5), (84, 32), (84, 62), (72, 86), (50, 93), (28, 86), (16, 62), (16, 32), (15, 5), (15, 5), (30, 17)])
    for x in (34, 66):
        s.dot(x, 37, 13.5, ink=False).dot(x, 37, 6)
    s.shape([(45, 45), (55, 45), (50, 58)], ink=False, smooth=False)
    for y, xs in ((66, (36, 50, 64)), (77, (43, 57))):
        for x in xs:
            s.brush([(x - 5, y - 3), (x, y + 3), (x + 5, y - 3)], 2.8, ink=False, press=(.6, .6))
    s.brush([(24, 95), (42, 95)], 5).brush([(58, 95), (76, 95)], 5)
    s.save("owl")

def parcel():
    s = Sheet().shape([(10, 36), (90, 36), (90, 92), (10, 92)], smooth=False)
    s.brush([(50, 34), (50, 94)], 14, ink=False, press=(1, 1)).brush([(50, 34), (50, 94)], 8, press=(1, 1))
    s.brush([(8, 64), (92, 64)], 14, ink=False, press=(1, 1)).brush([(8, 64), (92, 64)], 8, press=(1, 1))
    for m in (-1, 1):
        s.brush([(50, 34), (50 + m * 20, 10), (50 + m * 33, 20), (50, 34)], 5.4, press=(.8, .8))
    s.save("parcel")

def bell():
    s = Sheet().shape([(50, 20), (66, 25), (73, 45), (77, 66), (88, 78), (88, 78), (12, 78), (12, 78), (23, 66), (27, 45), (34, 25)])
    s.brush([(20, 70.5), (80, 70.5)], 3, ink=False)
    s.dot(50, 87, 8.5)
    s.brush([(38, 18), (40, 6), (60, 6), (62, 18)], 6, press=(1, 1))
    s.brush([(38, 36), (34, 50), (33, 60)], 4, ink=False)
    s.save("bell")

def seal():
    """The couriers' seal: a stamp of lead with a notched rim on its ribbon, and their post horn in it."""
    s = Sheet()
    for m in (-1, 1):
        s.shape([(50 + m * 2, 26), (50 + m * 17, 1), (50 + m * 34, 1), (50 + m * 24, 30)], smooth=False)
        s.shape([(50 + m * 8, 70), (50 + m * 27, 64), (50 + m * 35, 95), (50 + m * 24, 90), (50 + m * 16, 99)], smooth=False)
    rim = [(50 + cos(a) * r, 49 + sin(a) * r) for a, r in ((2 * pi * k / 160, 35.5 + 1.7 * cos(2 * pi * k / 10)) for k in range(160))]
    s.under(Sheet().shape(rim, smooth=False), 2.8)
    # The horn as on the stamp itself: one turn, and its wide mouth to the left.
    s.dot(58, 44, 14.5, ink=False).dot(58, 44, 7.9)
    s.brush([(77, 55.4), (42, 55.4)], 6.4, ink=False, press=(1, 1), smooth=False)
    s.shape([(46, 52.2), (46, 58.6), (37, 61), (25.5, 68), (25.5, 42.5), (37, 49.5)], ink=False, smooth=False)
    s.save("seal")

def salamander():
    s = Sheet()
    s.brush([(69, 20), (56, 36), (49, 52), (55, 68), (60, 80), (47, 91), (31, 86)], 21, press=(.8, .1))
    s.dot(71, 17, 13, squash=.9)
    for pts in ([(58, 34), (38, 26), (27, 14)], [(60, 42), (78, 46), (90, 38)], [(50, 58), (30, 58), (19, 68)], [(57, 67), (76, 69), (87, 81)]):
        s.brush(pts, 6.5, press=(1, .7))
        x, y = pts[-1]
        for a in (-.8, 0, .8):
            d = (pts[-1][0] - pts[-2][0], pts[-1][1] - pts[-2][1])
            n = (d[0] ** 2 + d[1] ** 2) ** .5
            u = (d[0] / n * cos(a) - d[1] / n * sin(a), d[0] / n * sin(a) + d[1] / n * cos(a))
            s.brush([(x, y), (x + u[0] * 7.5, y + u[1] * 7.5)], 3.4, press=(1, .5))
    s.brush([(62, 30), (53, 45), (52, 60), (57, 74)], 3.6, ink=False)
    s.dot(77, 11, 2.6, ink=False).dot(64, 13, 2.6, ink=False)
    s.save("salamander")

def jar():
    s = Sheet().brush([(24, 40), (28, 8), (72, 8), (76, 40)], 4.4, press=(1, 1))
    s.shape([(32, 30), (68, 30), (78, 44), (80, 72), (74, 93), (50, 96), (26, 93), (20, 72), (22, 44)])
    s.shape([(34, 37), (66, 37), (72, 47), (74, 71), (69, 87), (50, 90), (31, 87), (26, 71), (28, 47)], ink=False)
    s.shape([(30, 18), (70, 18), (70, 31), (30, 31)], smooth=False)
    for x, y, r in ((42, 54, 8), (61, 66, 9.5), (41, 77, 7)):
        star(s, x, y, r, 4, .32, .2)
    s.save("jar")

def kite():
    s = Sheet().shape([(56, 3), (87, 34), (56, 74), (25, 34)], smooth=False)
    s.brush([(56, 0), (56, 76)], 3, ink=False, press=(1, 1), smooth=False).brush([(22, 34), (90, 34)], 3, ink=False, press=(1, 1), smooth=False)
    s.brush([(56, 74), (44, 82), (32, 80), (24, 88), (10, 90)], 3.4, press=(1, .6))
    for x, y in ((40, 81.5), (22, 88.5)):
        s.shape([(x, y), (x - 9, y - 8), (x - 5, y + 7)], smooth=False).shape([(x, y), (x + 9, y + 6), (x + 6, y - 8)], smooth=False)
    s.save("kite")

def knight():
    s = Sheet().shape([(20, 96), (20, 86), (80, 86), (80, 96)], smooth=False)
    s.shape([(30, 82), (30, 82), (41, 62), (47, 48), (30, 54), (17, 52), (13, 42), (30, 24), (36, 14), (38, 3), (38, 3), (47, 10), (64, 18), (74, 36), (75, 60), (71, 82), (71, 82)])
    s.dot(39, 27, 3.2, ink=False)
    s.brush([(56, 22), (65, 38), (66, 58), (63, 74)], 3.4, ink=False)
    s.brush([(17, 45), (27, 45)], 2.6, ink=False)
    s.save("knight")

def pulley():
    s = Sheet()
    s.dot(50, 14, 11).dot(50, 14, 5, ink=False)
    s.brush([(21, 52), (20, 74), (17, 95)], 6.5, press=(1, .8)).brush([(79, 52), (80, 70), (82, 84)], 6.5, press=(1, .8))
    s.dot(50, 54, 33).dot(50, 54, 26.5, ink=False).dot(50, 54, 23)
    s.shape([(41, 20), (59, 20), (63, 54), (58, 90), (42, 90), (37, 54)], ink=False)
    s.shape([(43.5, 21), (56.5, 21), (60, 54), (55.5, 87), (44.5, 87), (40, 54)])
    s.dot(50, 54, 6.4, ink=False).dot(50, 54, 3.2)
    s.save("pulley")

def star_():
    star(Sheet(), 50, 53, 48, 5, .45, -pi / 2).save("star")

def star_open():
    s = star(Sheet(), 50, 53, 48, 5, .45, -pi / 2)
    star(s, 50, 53, 38, 5, .45, -pi / 2, ink=False).save("star_open")

def last():
    """The last blow: the sword standing in what is left of a crowned mask."""
    s = Sheet().shape([(18, 58), (18, 58), (34, 67), (50, 61), (66, 67), (82, 58), (82, 58), (79, 79), (66, 95), (50, 99), (34, 95), (21, 79)])
    for x in (36, 64):
        s.dot(x, 80, 6, ink=False, squash=.8)
    s.under(greatsword(k=.78, x=50, y=38), 3)
    for x, y, a in ((14, 46, -.6), (86, 46, .6), (24, 34, -.3), (76, 34, .3)):
        s.brush([(x, y), (x + sin(a) * 13, y - cos(a) * 13)], 4, press=(.4, 1))
    s.save("last")

def heavy():
    """The hardest single blow: a sword coming down into a burst."""
    s = star(Sheet(), 50, 72, 27, 9, .5, .17, long=(1., .74, 1.12, .8))
    s.under(greatsword(k=.72, x=50, y=36), 2.6)
    for m in (-1, 1):
        s.brush([(50 + m * 25, 8), (50 + m * 25, 34)], 3.6, press=(.1, .8), smooth=False).brush([(50 + m * 36, 20), (50 + m * 36, 42)], 3, press=(.1, .8), smooth=False)
    s.save("heavy")

def found():
    """How many things somebody found, whatever they are: an open box, and what was in it shining over it."""
    s = Sheet().shape([(14, 60), (86, 60), (80, 96), (20, 96)], smooth=False)
    s.shape([(18, 57), (33, 47), (9, 36), (4, 48)], smooth=False).shape([(82, 57), (67, 47), (91, 36), (96, 48)], smooth=False)
    s.brush([(20, 72), (80, 72)], 3, ink=False, press=(1, 1))
    star(s, 50, 27, 23, 5, .45, -pi / 2)
    for x, y, a in ((20, 26, -1.2), (80, 26, 1.2), (27, 8, -.7), (73, 8, .7)):
        s.brush([(x, y), (x + sin(a) * 10, y - cos(a) * 10)], 3.6, press=(1, .4))
    s.save("found")

def streak():
    """Blow after blow without being hit: cuts one behind the other, each larger than the last, and the burst of the last one."""
    s = Sheet()
    for x, k in ((3, .5), (18, .74), (38, 1.)):
        y = lambda v: 94 - (94 - v) * k
        w = lambda v: x + v * k
        s.under(Sheet().shape([(w(0), y(92)), (w(15), y(56)), (w(42), y(12)), (w(42), y(12)), (w(30), y(58)), (w(9), y(94))]), 2.2)
    s.under(star(Sheet(), 79, 22, 20, 7, .4, .2), 2.6)
    s.save("streak")

def crowned():
    """Who came out ahead of the whole journey: a wreath, open at the top."""
    s = Sheet()
    for m in (-1, 1):
        s.brush([(50, 94), (50 + m * 24, 82), (50 + m * 32, 52), (50 + m * 24, 20)], 3.6, press=(.8, .3))
        for x, y, a in ((17, 87, 2.3), (27, 75, 1.9), (32, 59, 1.55), (33, 43, 1.3), (29, 28, 1.05), (23, 15, .8)):
            for turn, long in ((-.75, 15), (.75, 13)):
                b = a + turn
                u, w = (cos(b), -sin(b)), (sin(b), cos(b))
                p = lambda f, g: (50 + m * (x + u[0] * f + w[0] * g), y + u[1] * f + w[1] * g)
                s.shape([p(0, 0), p(0, 0), p(long * .5, 4.4), p(long, 0), p(long, 0), p(long * .5, -4.4)])
    s.save("wreath")

if __name__ == "__main__":
    for draw in (whirligig, boat, float_, owl, parcel, bell, seal, salamander, jar, kite, knight, pulley, star_, star_open, last, heavy, found, streak, crowned):
        draw()
