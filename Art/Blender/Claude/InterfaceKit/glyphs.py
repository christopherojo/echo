"""Every small picture of the interface, drawn by one hand: a brush, a broad pen and a knife that cuts lines back out.

  python glyphs.py [name ...]        (Python 3 with Pillow and numpy) writes glyphs/<name>.png; run moves.py before it

letters.png is the game's own handwriting, for the few words a menu cannot do without; letters.json says how wide each is.

White with alpha, so the game gives them their colour. Drawn on a sheet of 100 by 100, y down, four times as large as
they are saved, then softened and cut hard again: that rounds every corner as ink does.
"""
import json
import sys
from math import atan2, cos, hypot, pi, radians, sin
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent / "glyphs"
OVER = 4


def curve(points, closed=False, steps=26):
    """A smooth line through the points; a point given twice keeps its corner."""
    p = [np.array(q[:2], float) for q in points]
    n = len(p)
    if n < 3:
        return [p[0] + (p[-1] - p[0]) * t for t in np.linspace(0, 1, steps)]
    out = []
    for i in range(n if closed else n - 1):
        a, b = p[i], p[(i + 1) % n]
        if np.allclose(a, b):
            continue
        before = p[(i - 1) % n] if closed or i else a
        after = p[(i + 2) % n] if closed or i + 2 < n else b
        # Centripetal, so that it never loops at short distances.
        t0, t1 = 0., max(1e-3, np.linalg.norm(a - before) ** .5)
        t2 = t1 + max(1e-3, np.linalg.norm(b - a) ** .5)
        t3 = t2 + max(1e-3, np.linalg.norm(after - b) ** .5)
        for t in np.linspace(t1, t2, steps, endpoint=False):
            a1 = (t1 - t) / (t1 - t0) * before + (t - t0) / (t1 - t0) * a
            a2 = (t2 - t) / (t2 - t1) * a + (t - t1) / (t2 - t1) * b
            a3 = (t3 - t) / (t3 - t2) * b + (t - t2) / (t3 - t2) * after
            b1 = (t2 - t) / (t2 - t0) * a1 + (t - t0) / (t2 - t0) * a2
            b2 = (t3 - t) / (t3 - t1) * a2 + (t - t1) / (t3 - t1) * a3
            out.append((t2 - t) / (t2 - t1) * b1 + (t - t1) / (t2 - t1) * b2)
    if not closed:
        out.append(p[-1])
    return out


class Sheet:
    def __init__(self, wide=100, high=100, size=256):
        self.k = size / high * OVER
        self.size = (round(wide / high * size), size)
        self.im = Image.new("L", (self.size[0] * OVER, size * OVER), 0)

    def _paint(self, ink, draw):
        draw(ImageDraw.Draw(self.im), 255 if ink else 0)

    def at(self, points):
        return [(q[0] * self.k, q[1] * self.k) for q in points]

    def shape(self, points, ink=True, smooth=True):
        """A filled outline."""
        line = curve(points, True) if smooth else points
        self._paint(ink, lambda d, c: d.polygon(self.at(line), fill=c))
        return self

    def dot(self, x, y, r, ink=True, squash=1.):
        self._paint(ink, lambda d, c: d.ellipse([(x - r) * self.k, (y - r * squash) * self.k, (x + r) * self.k, (y + r * squash) * self.k], fill=c))
        return self

    def brush(self, points, width, ink=True, press=(.15, .15), smooth=True, seed=0):
        """A stroke that swells and thins: press is how much of its width it has at the start and the end."""
        line = curve(points) if smooth else [np.array(p, float) for p in points]
        ways = np.cumsum([0] + [np.linalg.norm(b - a) for a, b in zip(line, line[1:])])
        whole = max(ways[-1], 1e-6)
        left, right = [], []
        for i, p in enumerate(line):
            t = ways[i] / whole
            d = line[min(i + 1, len(line) - 1)] - line[max(i - 1, 0)]
            d = d / max(1e-6, np.linalg.norm(d))
            swell = press[0] + (1 - press[0]) * sin(min(1, t / .35) * pi / 2) if t < .35 else 1
            swell *= press[1] + (1 - press[1]) * sin(min(1, (1 - t) / .45) * pi / 2) if t > .55 else 1
            r = width / 2 * swell * (1 + .05 * sin(t * 17 + seed * 2.1))
            n = np.array((-d[1], d[0]))
            left.append(p + n * r)
            right.append(p - n * r)
        self._paint(ink, lambda d, c: d.polygon(self.at(left + right[::-1]), fill=c))
        for p, r in ((line[0], press[0]), (line[-1], press[1])):
            self.dot(p[0], p[1], width / 2 * r, ink)
        return self

    def nib(self, points, broad, thin=.24, angle=38, closed=False, start=1., end=1., slim=1.):
        """A broad pen held at one angle: thick down one way, thin the other. start and end are its pressure there."""
        line = curve(points, closed, 60)
        a = radians(-angle)
        u, w = np.array((cos(a), sin(a))), np.array((-sin(a), cos(a)))
        corners = [u * x * .5 + w * y * thin * .5 for x, y in ((1, 1), (-1, 1), (-1, -1), (1, -1))]
        last = None
        for i, p in enumerate(line):
            t = i / max(1, len(line) - 1)
            f = broad * (start + (1 - start) * min(1, t / .22)) * (end + (1 - end) * min(1, (1 - t) / .28)) * (1 + .03 * sin(t * 23))
            here = [p + c * f for c in corners]
            if last is not None:
                # The hull of the pen now and a moment ago.
                pts = np.array(last + here)
                c = pts.mean(0)
                order = hull(pts)
                self._paint(True, lambda d, col: d.polygon(self.at([pts[k] for k in order]), fill=col))
            last = here
        return self

    def under(self, other, gap):
        """Puts another sheet's drawing on top of this one, with a line cut round it."""
        self.im = ImageChops.subtract(self.im, grown(other.im, gap * self.k))
        self.im = ImageChops.lighter(self.im, other.im)
        return self

    def turned(self, degrees, centre=(50, 50), move=(0, 0)):
        new = Sheet.__new__(Sheet)
        new.k, new.size = self.k, self.size
        new.im = self.im.rotate(degrees, Image.BICUBIC, center=self.at([centre])[0], translate=self.at([move])[0])
        return new

    def ink(self, round_=.9):
        """As the paper takes it: soft, then hard, then small."""
        im = self.im.filter(ImageFilter.GaussianBlur(round_ * self.k * .5))
        g = np.asarray(im, float) / 255
        g = np.clip((g - .5) * 5 + .5, 0, 1)
        return Image.fromarray((g * 255).astype("uint8")).resize(self.size, Image.LANCZOS)

    def save(self, name, round_=.9):
        write(name, self.ink(round_))


def hull(pts):
    order = sorted(range(len(pts)), key=lambda i: (pts[i][0], pts[i][1]))
    cross = lambda o, a, b: (pts[a][0] - pts[o][0]) * (pts[b][1] - pts[o][1]) - (pts[a][1] - pts[o][1]) * (pts[b][0] - pts[o][0])
    def half(seq):
        out = []
        for i in seq:
            while len(out) > 1 and cross(out[-2], out[-1], i) <= 0:
                out.pop()
            out.append(i)
        return out[:-1]
    return half(order) + half(order[::-1])


def grown(im, by):
    im = im.filter(ImageFilter.GaussianBlur(by * .55))
    return im.point(lambda v: 255 if v > 26 else 0)


def write(name, alpha):
    white = Image.new("L", alpha.size, 255)
    ROOT.mkdir(exist_ok=True)
    Image.merge("RGBA", (white, white, white, alpha)).save(ROOT / f"{name}.png")


DRAWN = {}
def glyph(f):
    DRAWN[f.__name__.strip("_")] = f
    return f


def star(s, x, y, r, points=8, inner=.42, turn=0., ink=True, long=()):
    out = []
    for k in range(points * 2):
        a = turn + pi * k / points
        q = r * (inner if k % 2 else long[k // 2 % len(long)] if long else 1)
        out.append((x + cos(a) * q, y + sin(a) * q))
    return s.shape(out, ink, smooth=False)


# ---- what each of them did ------------------------------------------------------------------------------------------------
def greatsword(size=256, k=1., x=50, y=50):
    """The guards' broken sword, standing on its point, its middle at (x, y)."""
    s = Sheet(size=size)
    put = lambda pts: [((px - 50) * k + x, (py - 50) * k + y) for px, py in pts]
    s.shape(put([(42.5, 34), (57.5, 34), (57.5, 88), (43, 99)]), smooth=False)
    s.shape(put([(30, 27), (50, 31), (70, 27), (70, 33.5), (57, 38), (43, 38), (30, 33.5)]), smooth=False)
    s.shape(put([(46.4, 9), (53.6, 9), (53.6, 30), (46.4, 30)]), smooth=False)
    s.dot(*put([(50, 7)])[0], 5.4 * k)
    for at in (52, 70):
        s.brush(put([(41, at + 4), (47, at - 1.5), (52, at + 2), (59, at - 4)]), 2.6 * max(k, .8), ink=False, press=(1, 1), smooth=False)
    return s

@glyph
def deal():
    """A blow dealt: the sword and the arc it leaves."""
    s = Sheet()
    outer = [(4, 63), (7, 38), (23, 16), (47, 6), (72, 8), (93, 22)]
    inner = [(93, 22), (71, 16.5), (48, 17), (29, 28), (15, 45), (4, 63)]
    s.shape(curve(outer) + curve(inner), smooth=False)
    s.brush([(15, 75), (22, 53), (37, 36), (57, 29)], 3.4, press=(.1, .1))
    s.under(greatsword(k=.94).turned(-137, (50, 50), (9, 11)), 1.8)
    star(s, 12, 86, 6.5, 4, .3, .4)
    star(s, 27, 92, 4, 4, .3, .1)
    s.save("deal")

def hood(s, tilt=0):
    """The guard's hood from the front with the mask in it."""
    s.shape([(50, 7), (50, 7), (67, 15), (80, 33), (86, 56), (88, 73), (76, 82), (50, 86), (24, 82), (12, 73), (14, 56), (20, 33), (33, 15)])
    s.shape([(50, 21), (65, 28), (73, 47), (71, 66), (60, 78), (50, 80), (40, 78), (29, 66), (27, 47), (35, 28)], ink=False)
    s.shape([(50, 27), (61, 32), (66.5, 47), (63, 63), (50, 77), (37, 63), (33.5, 47), (39, 32)])
    s.shape([(37.5, 48.5), (44, 46.2), (48, 51.5), (41, 52.6)], ink=False, smooth=False)
    s.shape([(62.5, 48.5), (56, 46.2), (52, 51.5), (59, 52.6)], ink=False, smooth=False)
    return s

@glyph
def guard():
    s = hood(Sheet())
    s.shape([(9, 76), (28, 86), (50, 90), (72, 86), (91, 76), (95, 88), (74, 97), (50, 99), (26, 97), (5, 88)])
    s.brush([(6, 86), (30, 92), (52, 93)], 1.8, ink=False)
    s.brush([(50, 27), (47.5, 37), (51.5, 45), (49, 55)], 1.8, ink=False, press=(1, .1), smooth=False)
    s.save("guard")

@glyph
def take():
    """A blow taken: the mask struck, the crack running from where it hit."""
    s = hood(Sheet()).turned(9, (50, 60), (-7, 6))
    hit = (75, 28)
    s.im = ImageChops.subtract(s.im, grown(star(Sheet(), *hit, 23, 9, .55, .2, long=(1., .8, 1.12, .85)).im, 2.4 * s.k))
    star(s, *hit, 23, 9, .5, .2, long=(1., .74, 1.12, .8))
    star(s, *hit, 9, 7, .5, .5, ink=False)
    s.brush([(61, 44), (54, 48), (55, 55), (45, 61), (46, 68), (39, 73)], 2.8, ink=False, press=(1, .1), smooth=False)
    s.save("take")

@glyph
def mask():
    """An enemy's mask in two halves."""
    s = Sheet()
    whole = Sheet()
    whole.shape([(50, 6), (68, 11), (80, 30), (78, 55), (66, 78), (55, 91), (50, 95), (45, 91), (34, 78), (22, 55), (20, 30), (32, 11)])
    for x in (36.5, 63.5):
        whole.dot(x, 46, 6.4, ink=False, squash=1.25)
    whole.brush([(29, 33.5), (38, 35), (45, 40)], 2.8, ink=False, press=(.2, .8))
    whole.brush([(71, 33.5), (62, 35), (55, 40)], 2.8, ink=False, press=(.2, .8))
    crack = [(57, 0), (54, 16), (46, 28), (55, 42), (47, 57), (54, 70), (48, 83), (50, 100)]
    for side, edge, turn, move in ((-1, 0, 2, (-4.6, -1.5)), (1, 100, -5, (5.6, 6))):
        cut = Image.new("L", whole.im.size, 0)
        ImageDraw.Draw(cut).polygon(whole.at(crack + [(edge, 100), (edge, 0)]), fill=255)
        half = Sheet()
        half.im = ImageChops.multiply(whole.im, cut)
        half = half.turned(turn, (50, 60), move)
        s.im = ImageChops.lighter(s.im, half.im)
    for pts in ([(85, 12), (91, 8), (90, 17)], [(93, 24), (98, 25), (94, 30)], [(8, 74), (14, 78), (9, 84)], [(18, 88), (22, 89), (20, 94)]):
        s.shape(pts, smooth=False)
    s.save("mask")

@glyph
def fall():
    """The guard on the ground, the sword still standing beside them."""
    s = Sheet()
    s.im = greatsword(k=.80, x=85, y=55).turned(-7, (85, 95)).im
    body = Sheet()
    # The cloak fallen in a heap over a knee, thin toward the feet.
    body.shape([(20, 93), (18, 78), (25, 67), (35, 63), (44, 56), (53, 52), (60, 58), (63, 72), (69, 84), (76, 92), (76, 92), (20, 93)])
    body.brush([(54, 57), (49, 68), (48, 80), (52, 91)], 2.6, ink=False, press=(.1, .5))
    body.brush([(39, 65), (35, 76), (37, 91)], 2.4, ink=False, press=(.1, .5))
    s.under(body, 2.4)
    head = hood(Sheet())
    k = .47
    small = head.im.resize((round(head.im.width * k), round(head.im.height * k)), Image.LANCZOS)
    down = Sheet()
    down.im.paste(small, (0, round(46 * down.k)))
    down = down.turned(48, (24, 70), (-2, 3))
    s.under(down, 2.2)
    s.brush([(1, 96.5), (30, 95.2), (70, 96.4), (99, 95.4)], 3.2, press=(.1, .1))
    s.save("fall")

@glyph
def hand():
    """The hand that helps: one from above, one from below, each round the other's wrist."""
    def arm(fingers):
        # Along x: the arm comes from the left, its hand closes over the other's wrist beyond 50.
        s = Sheet()
        s.shape([(-14, 40), (12, 41), (30, 42.5), (44, 39), (58, 40), (63, 49), (58, 60), (44, 62), (30, 58), (12, 60), (-14, 62)])
        for x in (4, 12, 20):
            s.brush([(x - 1, 38), (x + 2.4, 50), (x, 64)], 2.2, ink=False, press=(.8, .8))
        return s
    def grip(s_):
        g = Sheet()
        for k, (x, y0, y1) in enumerate(((52.5, 36, 60), (60., 34.5, 62), (67.5, 35.5, 61.5), (74.5, 38, 59))):
            g.brush([(x - 1.5, y0), (x + 1.2, (y0 + y1) / 2), (x - 1, y1)], 6.6, press=(.86, .8))
        return g
    low = arm(0).turned(47, (50, 50), (-3.5, 3.5))
    high = arm(0).turned(47 + 180, (50, 50), (3.5, -3.5))
    s = Sheet()
    s.im = low.im
    s.under(high, 2.)
    gap = 1.5
    four = Sheet()
    for k, (x, y0, y1) in enumerate(((50.5, 34, 58), (58., 32, 60), (65.5, 33, 60), (72.5, 36, 58))):
        one = Sheet()
        one.brush([(x - 1.8, y0), (x + 1.4, (y0 + y1) / 2), (x - 1.4, y1)], 7.4, press=(.86, .8))
        four.under(one, gap)
    s.under(four.turned(47, (50, 50), (-3.5, 3.5)), 1.8)
    thumb = Sheet()
    thumb.brush([(38, 40), (47, 33), (57, 30)], 8., press=(.9, .8))
    s.under(thumb.turned(47 + 180, (50, 50), (3.5, -3.5)), 1.8)
    s.save("hand")

@glyph
def hare():
    """The golden hare, sitting up."""
    s = Sheet()
    far = Sheet()
    far.shape([(56, 34), (57, 20), (66, 5), (73, 2), (73, 12), (67, 26), (62, 36)])
    s.im = far.im
    near = Sheet()
    near.shape([(49, 36), (43, 24), (42, 9), (46, 1), (52, 7), (56, 20), (57, 35)])
    s.under(near, 1.6)
    head = Sheet()
    head.shape([(45, 38), (52, 31), (63, 31), (74, 37), (82, 44), (81, 50), (73, 54), (62, 56), (52, 53)])
    body = Sheet()
    body.shape([(48, 45), (60, 52), (67, 62), (66, 74), (68, 88), (74, 94), (74, 97), (30, 97), (18, 90), (14, 76), (18, 62), (28, 50), (38, 44)])
    s.im = ImageChops.lighter(s.im, ImageChops.lighter(head.im, body.im))
    s.dot(66.5, 42, 2.9, ink=False)
    s.brush([(45, 95), (51, 86), (48, 74), (37, 68), (27, 72)], 2.6, ink=False, press=(.6, .1))
    s.brush([(58, 66), (59, 78), (57, 90)], 2.2, ink=False, press=(.1, .3))
    s.brush([(48.6, 32), (47, 22), (47, 11)], 2.4, ink=False, press=(.4, .1))
    s.under(Sheet().shape([(7, 84), (9, 77), (16, 77), (20, 83), (17, 90), (10, 91)]), 1.6)
    s.save("hare")


# ---- signs on the way ---------------------------------------------------------------------------------------------------------
@glyph
def shard():
    """The piece of the crown: a bent horn of gold with its stone."""
    s = Sheet()
    s.shape([(84, 3), (84, 3), (76, 20), (71, 40), (70, 58), (78, 68), (78, 68), (72, 72), (70, 80), (59, 84), (55, 92), (45, 90), (36, 99), (36, 99), (26, 88), (22, 74), (28, 57), (40, 38), (58, 20)])
    s.shape([(49, 45), (62, 57), (50, 75), (37, 63)], ink=False, smooth=False)
    s.shape([(49.3, 50.5), (57.2, 57.6), (49.7, 69), (41.8, 62)], smooth=False)
    s.brush([(76, 14), (62, 27), (50, 40)], 2.4, ink=False, press=(.1, .2))
    s.brush([(68, 72), (55, 78), (45, 82), (33, 80)], 2.4, ink=False, press=(.1, .3))
    s.save("shard")

@glyph
def arrow():
    """Points to the right, drawn with two strokes of the brush."""
    s = Sheet()
    s.shape([(4, 51), (4, 51), (30, 43.5), (62, 41), (62, 41), (55, 27), (47, 15), (47, 15), (70, 30), (97, 50), (97, 50), (70, 69), (47, 85), (47, 85), (55, 73), (62, 60), (62, 60), (30, 57)])
    s.save("arrow")


# ---- buttons ------------------------------------------------------------------------------------------------------------------------
def pad_buttons(lit):
    """The four buttons of a pad with one of them pressed: the same on every make."""
    s = Sheet()
    for x, y in ((50, 19), (19, 50), (81, 50), (50, 81)):
        if (x, y) != lit:
            s.dot(x, y, 14.5).dot(x, y, 10.6, ink=False)
    s.dot(*lit, 19)
    return s

@glyph
def pad_south():
    pad_buttons((50, 81)).turned(0, (50, 50), (0, -2)).save("pad_south")

@glyph
def pad_west():
    pad_buttons((19, 50)).turned(0, (50, 50), (2, 0)).save("pad_west")

@glyph
def pad_north():
    pad_buttons((50, 19)).turned(0, (50, 50), (0, 2)).save("pad_north")

def pad_from_behind(lit):
    """A pad seen over its top edge: triggers above, shoulder buttons below them. One is pressed."""
    s = Sheet()
    s.shape([(20, 60), (50, 57), (80, 60), (92, 74), (95, 93), (84, 96), (72, 84), (50, 82), (28, 84), (16, 96), (5, 93), (8, 74)])
    s.shape([(22, 64), (50, 61), (78, 64), (87, 76), (89, 90), (84, 90), (74, 79), (50, 77), (26, 79), (16, 90), (11, 90), (13, 76)], ink=False)
    for hand in (-1, 1):
        x = lambda v: 50 + hand * v
        for name, pts in (("trigger", [(15, 36), (17, 14), (27, 8), (38, 12), (42, 36)]), ("shoulder", [(12, 53), (14, 42), (30, 41), (44, 45), (46, 56), (30, 53)])):
            part = [(x(a), b) for a, b in pts]
            if lit == (name, hand):
                s.shape([(50 + (a - 50) * 1.05, (b - 32) * 1.1 + 32) for a, b in part])
            else:
                c = (sum(p[0] for p in part) / len(part), sum(p[1] for p in part) / len(part))
                s.shape(part).shape([(c[0] + (a - c[0]) * .66, c[1] + (b - c[1]) * (.72 if name == "trigger" else .42)) for a, b in part], ink=False)
    return s

@glyph
def pad_trigger():
    pad_from_behind(("trigger", -1)).save("pad_trigger")

@glyph
def pad_shoulder():
    pad_from_behind(("shoulder", 1)).save("pad_shoulder")

def key():
    s = Sheet()
    s.shape([(14, 10), (50, 8), (86, 10), (92, 16), (93, 50), (92, 84), (86, 91), (50, 92), (14, 91), (8, 84), (7, 50), (8, 16)])
    s.shape([(18, 16), (50, 14.5), (82, 16), (86, 20), (86.5, 48), (86, 74), (82, 79), (50, 80.5), (18, 79), (14, 74), (13.5, 48), (14, 20)], ink=False)
    return s

@glyph
def key_shift():
    s = key()
    s.shape([(50, 22), (73, 46), (61, 46), (61, 66), (39, 66), (39, 46), (27, 46)], smooth=False)
    s.save("key_shift")

LETTER = dict(broad=9.5, thin=.26, angle=36)

@glyph
def key_j():
    key().nib([(38, 26), (60, 26)], start=.6, **LETTER).nib([(56, 26), (56, 50), (50, 66), (36, 64)], end=.6, **LETTER).save("key_j")

@glyph
def key_k():
    key().nib([(37, 24), (36, 46), (35, 69)], **LETTER).nib([(64, 25), (52, 38), (38, 48)], start=.8, **LETTER).nib([(44, 45), (54, 57), (67, 68)], end=.7, **LETTER).save("key_k")

@glyph
def key_e():
    key().nib([(39, 25), (38, 46), (37, 68)], **LETTER).nib([(39, 26), (62, 25)], end=.6, **LETTER).nib([(38, 46), (57, 45)], end=.6, **LETTER).nib([(37, 68), (64, 67)], end=.7, **LETTER).save("key_e")

@glyph
def space():
    """The long key, wider than high."""
    s = Sheet(200, 100)
    s.shape([(12, 26), (12, 22), (18, 16), (100, 14), (182, 16), (188, 22), (190, 50), (188, 76), (182, 82), (100, 84), (18, 82), (12, 76), (10, 50)])
    s.shape([(18, 27), (24, 21), (100, 19.5), (176, 21), (182, 27), (183, 48), (181, 66), (176, 71), (100, 72.5), (24, 71), (19, 66), (17, 48)], ink=False)
    s.brush([(62, 57), (100, 57.6), (138, 57)], 6.4, press=(1, 1))
    for x in (62, 138):
        s.brush([(x, 43), (x, 50), (x, 57)], 6.4, press=(.8, 1))
    s.save("space")


# ---- moves ------------------------------------------------------------------------------------------------------------------------------
def pose(clip, size, x, y, turn=0.):
    """One of the guard's own moves (moves.py), going to the right: its picture as large as `size`, its middle at (x, y)."""
    s = Sheet()
    im = Image.open(ROOT.parent / "moves" / f"{clip}.png").split()[3].transpose(Image.FLIP_LEFT_RIGHT)
    w = round(size * s.k)
    s.im.paste(im.resize((w, w), Image.LANCZOS), (round((x - size / 2) * s.k), round((y - size / 2) * s.k)))
    return s.turned(turn, (x, y)) if turn else s

GROUND = [(6, 95.5), (35, 94.6), (70, 95.8), (94, 95)]

@glyph
def move_0():
    """Heavy, held until it flashes."""
    s = pose("Heavy_07", 150, 58, 53)
    star(s, 23, 17, 14, 8, .36, .2, long=(1., .55))
    star(s, 23, 17, 4.5, 6, .5, .5, ink=False)
    for k, (r, a0, a1) in enumerate(((27, 1.0, 2.3), (27, -.4, .5))):
        s.brush([(23 + cos(a) * r, 17 + sin(a) * r) for a in np.linspace(a0, a1, 6)], 2.8, press=(.1, .1))
    s.brush(GROUND, 3., press=(.1, .1)).save("move_0", .6)

def streaks(s, lines, width=3.4):
    for x0, x1, y in lines:
        s.brush([(x0, y), ((x0 + x1) / 2, y - .8), (x1, y)], width, press=(.05, .6))
    return s

@glyph
def move_1():
    """Out of the dodge, a slash."""
    s = pose("Dash_07", 138, 43, 55)
    streaks(s, ((1, 30, 48), (5, 24, 62), (0, 22, 76)))
    s.brush([(70, 26), (88, 34), (97, 50), (95, 68)], 6.5, press=(.05, .05))
    s.brush(GROUND, 3., press=(.1, .1)).save("move_1", .6)

@glyph
def move_2():
    """Out of the dodge, a long thrust."""
    s = pose("Lunge_12", 142, 43, 55)
    streaks(s, ((0, 24, 50), (3, 20, 64), (0, 19, 78)))
    s.brush([(66, 32), (82, 36.5), (98, 43)], 3.2, press=(.05, .05)).brush([(70, 57), (84, 55), (97, 50)], 3.2, press=(.05, .05))
    s.brush(GROUND, 3., press=(.1, .1)).save("move_2", .6)

@glyph
def move_3():
    """A slash in the air."""
    s = pose("Aerial_11", 140, 44, 42)
    s.brush([(60, 6), (82, 14), (93, 34), (86, 56)], 6.5, press=(.05, .05))
    for x in (30, 44, 58):
        s.brush([(x, 74), (x + .8, 80), (x, 88)], 2.8, press=(.6, .05))
    s.brush(GROUND, 3., press=(.1, .1)).save("move_3", .6)

@glyph
def move_4():
    """Down out of the air, onto the ground."""
    s = pose("Plunge_Air_14", 150, 47, 42)
    for x, y in ((18, 26), (30, 12), (44, 6)):
        s.brush([(x - 8, y - 12), (x - 3, y), (x + 1, y + 12)], 3.2, press=(.05, .6))
    for a in (-2.75, -2.2, -.95, -.4):
        s.brush([(66 + cos(a) * 9, 93 + sin(a) * 6), (66 + cos(a) * 26, 93 + sin(a) * 18)], 4.2, press=(1, .1))
    s.brush([(2, 96), (30, 94.6), (52, 95.2)], 3., press=(.1, .6)).brush([(80, 95.4), (90, 94.8), (99, 95.6)], 3., press=(.6, .1)).save("move_4", .6)

@glyph
def move_5():
    """The echo they leave does it again."""
    s = pose("Slash1_11", 118, 53, 57)
    echo = pose("Slash1_11", 118, 24, 57)
    line = Sheet()
    line.im = ImageChops.subtract(grown(echo.im, 2.2 * s.k), grown(echo.im, .5 * s.k))
    line.im = ImageChops.subtract(line.im, grown(s.im, 2.6 * s.k))
    s.im = ImageChops.lighter(s.im, line.im)
    for x, y, r in ((12, 16, 8), (32, 8, 5.5), (52, 14, 4)):
        s.shape([(x, y - r), (x + r * .5, y), (x, y + r), (x - r * .5, y)], smooth=False)
    s.brush(GROUND, 3., press=(.1, .1)).save("move_5", .5)

def with_echo(s, echo, gap=2.6):
    """The echo as an outline, behind the one who called it."""
    line = Sheet()
    line.im = ImageChops.subtract(grown(echo.im, 2.2 * s.k), grown(echo.im, .5 * s.k))
    line.im = ImageChops.subtract(line.im, grown(s.im, gap * s.k))
    s.im = ImageChops.lighter(s.im, line.im)
    return s

@glyph
def move_6():
    """In the air: the echo pushes them on."""
    s = with_echo(pose("Jump_Loop_20", 128, 66, 38), pose("Finisher_16", 122, 23, 62))
    streaks(s, ((36, 52, 14), (30, 49, 27)))
    for y, x in ((70, 62), (78, 72)):
        s.brush([(x, y), (x + 12, y - 4), (x + 26, y - 13)], 3., press=(.05, .6))
    s.brush(GROUND, 3., press=(.1, .1)).save("move_6", .5)

@glyph
def move_7():
    """Out of a roll: the echo stays there, and they roll on."""
    s = with_echo(pose("Roll_08", 128, 66, 68), pose("Finisher_12", 122, 21, 57))
    streaks(s, ((36, 50, 50), (38, 48, 84)))
    star(s, 34, 19, 12, 8, .36, .2, long=(1., .55))
    star(s, 34, 19, 4., 6, .5, .5, ink=False)
    s.brush([(66, 5), (55, 9), (45, 14.5)], 4., press=(.05, .7)).brush([(60, 22), (54, 21.5), (48, 20.5)], 3., press=(.05, .7))
    s.brush(GROUND, 3., press=(.1, .1)).save("move_7", .5)

@glyph
def move_8():
    """On a raised heavy: the echo strikes the blade."""
    s = with_echo(pose("Heavy_Charge_13", 134, 74, 56), pose("Parry_06", 126, 17, 57))
    star(s, 41, 25, 15, 8, .36, .2, long=(1., .55))
    star(s, 41, 25, 4.8, 6, .5, .5, ink=False)
    s.brush(GROUND, 3., press=(.1, .1)).save("move_8", .5)

@glyph
def move_9():
    """With the blade up: the echo holds its own up for them."""
    s = with_echo(pose("Finisher_12", 124, 25, 57), pose("Parry_06", 128, 60, 56))
    star(s, 88, 22, 13, 8, .36, .2, long=(1., .55))
    star(s, 88, 22, 4.2, 6, .5, .5, ink=False)
    s.brush(GROUND, 3., press=(.1, .1)).save("move_9", .5)


# ---- ornament ----------------------------------------------------------------------------------------------------------------------
def petal_points(scale=1., x=50, y=50, turn=0.):
    """One petal of the pear blossom, notched at its end, growing up from (x, y)."""
    out = []
    for px, py in ((0, 0), (-9, -8), (-15.5, -21), (-13, -34), (-5, -40.5), (0, -36), (5, -40.5), (13, -34), (15.5, -21), (9, -8)):
        px, py = px * scale, py * scale
        out.append((x + px * cos(turn) - py * sin(turn), y + px * sin(turn) + py * cos(turn)))
    return out

@glyph
def petal():
    """Its foot is in the middle of the sheet: five of them, turned, are a blossom."""
    s = Sheet()
    s.shape(petal_points(1.12))
    s.brush([(50, 43), (49.4, 32), (50, 20)], 1.6, ink=False, press=(.8, .1))
    s.save("petal")

@glyph
def heart():
    """The middle of a blossom: a ring of stamens."""
    s = Sheet()
    for k in range(9):
        a = 2 * pi * k / 9 + .2
        r = 25 if k % 2 else 21
        s.brush([(50 + cos(a) * 5, 50 + sin(a) * 5), (50 + cos(a) * r, 50 + sin(a) * r)], 2.4, press=(1, .8))
        s.dot(50 + cos(a) * r, 50 + sin(a) * r, 3.6)
    s.dot(50, 50, 7)
    s.save("heart")

def blossom_on(s, x, y, size, turn=0.):
    b = Sheet(s.size[0] / s.size[1] * 100, 100, s.size[1])
    for k in range(5):
        b.under(Sheet(s.size[0] / s.size[1] * 100, 100, s.size[1]).shape(petal_points(size / 42, x, y, turn + 2 * pi * k / 5)), size * .035)
    b.dot(x, y, size * .17, ink=False)
    for k in range(5):
        a = turn + 2 * pi * (k + .5) / 5
        b.dot(x + cos(a) * size * .10, y + sin(a) * size * .10, size * .045)
    s.under(b, 1.3)

def leaf_on(s, x, y, length, turn):
    pts = [(0, 0), (.22, -.17), (.55, -.21), (1, 0), (1, 0), (.55, .15), (.22, .13)]
    c, n = cos(turn), sin(turn)
    l = Sheet(s.size[0] / s.size[1] * 100, 100, s.size[1])
    l.shape([(x + (px * c - py * n) * length, y + (px * n + py * c) * length) for px, py in pts])
    l.brush([(x + c * length * .1, y + n * length * .1), (x + c * length * .8, y + n * length * .8)], 1.1, ink=False, press=(1, .1))
    s.under(l, 1.)

@glyph
def twig():
    """The branch over the page: from its middle outward to the right; the game mirrors it for the left. Four times as wide as high."""
    s = Sheet(400, 100)
    s.brush([(0, 58), (50, 52), (110, 60), (180, 50), (250, 57), (320, 49), (396, 53)], 3.4, press=(1, .05))
    s.brush([(118, 59), (142, 44), (166, 36)], 2., press=(1, .1))
    s.brush([(205, 52), (226, 66), (252, 74)], 1.8, press=(1, .1))
    s.brush([(285, 53), (304, 42), (322, 38)], 1.4, press=(1, .1))
    for x, y, l, a in ((58, 53, 26, -.7), (88, 57, 24, .75), (140, 45, 24, -1.1), (166, 36, 26, -.25), (190, 50, 22, .7), (230, 67, 20, 1.1), (252, 74, 24, .2), (272, 55, 18, -.8), (300, 51, 16, .7), (322, 38, 18, -.35), (340, 50, 14, .5)):
        leaf_on(s, x, y, l, a)
    blossom_on(s, 28, 52, 25, .2)
    blossom_on(s, 116, 50, 17, 1.)
    blossom_on(s, 214, 58, 13, .5)
    s.dot(362, 50, 3).dot(378, 52.5, 2.2)
    s.save("twig", .5)

@glyph
def blossom():
    s = Sheet()
    blossom_on(s, 50, 52, 46)
    s.save("blossom", .6)

@glyph
def seal():
    """The mark of somebody who is ready: a ring of the brush, the hood in it and five petals round it."""
    s = Sheet(size=384)
    for k in range(60):
        a0, a1 = 2 * pi * k / 60, 2 * pi * (k + 1.3) / 60
        w = 3.1 + 1.2 * sin(a0 * 2 + .8)
        s.brush([(50 + cos(a) * 40, 50 + sin(a) * 40) for a in (a0, (a0 + a1) / 2, a1)], w, press=(1, 1))
    for k in range(5):
        a = -pi / 2 + 2 * pi * k / 5
        p = Sheet(size=384).shape(petal_points(.30, 50 + cos(a) * 33.5, 50 + sin(a) * 33.5, a + pi / 2))
        s.under(p, 1.2)
    h = hood(Sheet(size=384))
    k = .50
    small = h.im.resize((round(h.im.width * k), round(h.im.height * k)), Image.LANCZOS)
    m = Sheet(size=384)
    m.im.paste(small, (round(25 * m.k), round(27 * m.k)))
    s.im = ImageChops.lighter(s.im, m.im)
    s.save("seal", .7)

@glyph
def too_fast():
    """Swinging faster than the sword can: an hourglass, wait for it."""
    s = Sheet()
    s.brush([(22, 9), (50, 8.4), (78, 9)], 9, press=(.8, .8)).brush([(22, 91), (50, 91.6), (78, 91)], 9, press=(.8, .8))
    s.shape([(27, 14), (73, 14), (71, 30), (54.5, 49), (54.5, 51), (71, 70), (73, 86), (27, 86), (29, 70), (45.5, 51), (45.5, 49), (29, 30)], smooth=False)
    s.shape([(34, 18.5), (66, 18.5), (64.5, 27), (35.5, 27)], ink=False, smooth=False)
    s.shape([(35, 71), (50, 56), (65, 71), (66, 77), (34, 77)], ink=False, smooth=False)
    s.save("too_fast", .5)

@glyph
def ring():
    """The thin line round a button; a second one, filled, is the holding."""
    s = Sheet()
    s.dot(50, 50, 48).dot(50, 50, 42.6, ink=False)
    s.save("ring", .4)

@glyph
def rule():
    """A thin line of the brush that thins out at both ends, eight times as wide as high."""
    s = Sheet(1600, 100, 64)
    s.brush([(4, 50), (400, 46), (800, 50), (1200, 54), (1596, 50)], 34, press=(.02, .02))
    s.save("rule", 2.)

@glyph
def stroke():
    """A bar: one pull of the brush, its dry tip at the right."""
    wide, high = 1600, 100
    s = Sheet(wide, high, 64)
    rng = np.random.default_rng(7)
    s.shape([(0, 14), (0, 86), (1500, 82), (1560, 70), (1590, 48), (1562, 28), (1500, 17)], smooth=False)
    for k in range(26):
        y = 14 + 72 * k / 25 + rng.uniform(-1, 1)
        reach = 1600 - rng.uniform(4, 130) - abs(y - 50) * 1.2
        start = reach - rng.uniform(90, 420)
        s.brush([(reach + 60, y), ((reach + start) / 2, y + rng.uniform(-1, 1)), (start, y)], rng.uniform(1.6, 3.6), ink=False, press=(1, .02))
    s.save("stroke", 1.2)

@glyph
def board():
    """A broad pull of the brush to stand several signs on, five times as wide as high, dry at both ends."""
    wide, high = 500, 100
    s = Sheet(wide, high, 200)
    rng = np.random.default_rng(23)
    s.shape([(48, 12), (150, 8), (360, 11), (450, 9), (466, 30), (458, 52), (468, 74), (446, 91), (300, 94), (120, 90), (44, 93), (34, 70), (42, 47), (32, 28)])
    for k in range(30):
        y = 9 + 82 * k / 29 + rng.uniform(-1, 1)
        for end, way in ((0, 1), (wide, -1)):
            reach = rng.uniform(3, 34) + abs(y - 50) * .25
            s.brush([(end + way * 70, y), (end + way * (70 + reach) / 2, y + rng.uniform(-1, 1)), (end + way * reach, y + rng.uniform(-1.5, 1.5))], rng.uniform(2.5, 5.5), press=(1, .1))
            start = rng.uniform(40, 110)
            if k % 3 == 0:
                s.brush([(end + way * 8, y), (end + way * start, y + rng.uniform(-1, 1))], rng.uniform(.8, 1.8), ink=False, press=(1, .05))
    s.save("board", 1.2)

@glyph
def diamond():
    """A crystal of echo light, as they drift round the guards in the paintings."""
    s = Sheet()
    s.shape([(50, 3), (74, 50), (50, 97), (26, 50)], smooth=False)
    s.brush([(50, 14), (50, 86)], 2.6, ink=False, press=(.1, .1))
    s.shape([(38, 50), (50, 47.5), (62, 50), (50, 52.5)], ink=False, smooth=False)
    s.save("diamond", .5)


# ---- soft things: light and air, not ink --------------------------------------------------------------------------------------------
@glyph
def glow():
    y, x = np.mgrid[0:256, 0:256]
    d = np.hypot(x - 127.5, y - 127.5) / 127.5
    write("glow", Image.fromarray((np.clip(1 - d, 0, 1) ** 2.2 * 255).astype("uint8")))

@glyph
def blot():
    """A dark patch of brushwork to stand a sign on; dense in the middle, its edge torn by the bristles."""
    s = Sheet()
    rng = np.random.default_rng(3)
    s.dot(50, 50, 41)
    for k in range(46):
        a = 2 * pi * k / 46 + rng.uniform(-.05, .05)
        r = rng.uniform(40, 48)
        s.brush([(50 + cos(a) * 30, 50 + sin(a) * 30), (50 + cos(a + .22) * 42, 50 + sin(a + .22) * 42), (50 + cos(a + .42) * r, 50 + sin(a + .42) * r)], rng.uniform(3, 8), press=(1, .1))
    s.save("blot", 1.6)

@glyph
def air():
    """The dark blue air the page lies in: thick above and at the sides, open below the middle where the road is."""
    w, h = 960, 540
    rng = np.random.default_rng(11)
    y, x = np.mgrid[0:h, 0:w]
    x, y = x / (w - 1) * 2 - 1, y / (h - 1)
    cloud = np.zeros((h, w))
    for step, weight in ((6, .5), (13, .3), (28, .2)):
        coarse = Image.fromarray((rng.random((max(2, step * h // w + 1), step + 1)) * 255).astype("uint8"))
        cloud += np.asarray(coarse.resize((w, h), Image.BICUBIC), float) / 255 * weight
    cloud = cloud - cloud.mean()
    hole = np.hypot(x / .62, (y - 1.02) / .50)                # 1 on the edge of the opening
    side = np.clip((np.abs(x) - .30) / .62, 0, 1)
    a = np.clip((hole - .62 + cloud * .55) / .75, 0, 1)
    a = a * a * (3 - 2 * a)
    a = np.maximum(a, side ** 1.5 * .9)
    a = .10 + .84 * a + cloud * .10
    noise = rng.random((h, w)) / 255
    write("air", Image.fromarray((np.clip(a + noise, 0, .955) * 255).astype("uint8")))


# ---- numerals ------------------------------------------------------------------------------------------------------------------------------
def numeral(k, size):
    """In a cell of 64 by 100. A pen with a broad nib, held at 38 degrees."""
    s = Sheet(64, 100, size)
    pen = dict(broad=13.5, thin=.22, angle=36)
    if k == 0:
        s.nib([(33, 10), (17, 22), (10.5, 50), (17, 79), (31, 90), (46, 79), (53.5, 50), (47, 21)], closed=True, **pen)
    elif k == 1:
        s.nib([(17, 29), (28, 22), (37, 9)], end=.9, start=.35, **pen)
        s.nib([(37, 9), (35.5, 45), (34, 88)], end=.9, **pen)
        s.nib([(20, 90), (34, 87.5), (49, 89)], start=.5, end=.4, **pen)
    elif k == 2:
        s.nib([(12, 27), (20, 13), (35, 9.5), (48, 19), (47, 36), (32, 60), (12, 87)], start=.55, **pen)
        s.nib([(12, 87), (26, 82.5), (40, 88), (55, 82)], end=.35, **pen)
    elif k == 3:
        s.nib([(13, 20), (28, 9.5), (44, 15), (44, 32), (27, 45)], start=.5, **pen)
        s.nib([(27, 45), (45, 49), (52.5, 67), (43, 84), (25, 91), (10, 82)], start=.8, end=.4, **pen)
    elif k == 4:
        s.nib([(37, 8), (24, 36), (8, 64)], start=.9, end=.8, **pen)
        s.nib([(8, 64), (30, 62.5), (57, 63)], end=.5, **pen)
        s.nib([(43, 38), (42, 64), (40, 92)], start=.7, end=.8, **pen)
    elif k == 5:
        s.nib([(19, 13), (16.5, 28), (14, 43)], **pen)
        s.nib([(14, 43), (30, 37), (46, 45), (52, 63), (43, 82), (26, 91), (10, 84)], start=.7, end=.4, **pen)
        s.nib([(19, 13), (33, 14.5), (51, 9)], start=.8, end=.6, **pen)
    elif k == 6:
        s.nib([(46, 9), (27, 25), (13, 52), (15, 78), (31, 90.5), (48, 79), (50, 61), (37, 48), (19, 54), (13, 66)], start=.6, end=.6, **pen)
    elif k == 7:
        s.nib([(10, 17), (30, 12.5), (54, 14)], start=.5, **pen)
        s.nib([(54, 14), (37, 44), (26, 91)], end=.85, **pen)
        s.nib([(22, 51), (34, 48.5), (47, 49)], start=.3, end=.3, **pen)
    elif k == 8:
        s.nib([(45, 19), (31, 9.5), (16, 19), (19, 36), (38, 50), (51, 67), (45, 84), (30, 91), (13, 81), (14, 64), (31, 49), (46, 34)], closed=True, **pen)
    elif k == 9:
        s.nib([(48, 24), (36, 9.5), (19, 14), (11, 34), (21, 50), (37, 46), (47, 32)], start=.9, end=.6, **pen)
        s.nib([(48, 24), (49, 46), (39, 74), (21, 91)], start=1., end=.45, **pen)
    return s.ink(.8)

@glyph
def numerals():
    """0 to 9 side by side, each in a cell of 64 by 100."""
    size = 200
    cell = round(size * .64)
    strip = Image.new("L", (cell * 10, size), 0)
    for k in range(10):
        strip.paste(numeral(k, size), (cell * k, 0))
    write("numerals", strip)


# ---- what a player carries ------------------------------------------------------------------------------------------------------------
FLASK = [(41, 7), (59, 7), (59, 7), (57, 24), (60, 35), (78, 52), (84, 71), (74, 90), (50, 96), (26, 90), (16, 71), (22, 52), (40, 35), (43, 24), (41, 7)]

@glyph
def flask():
    """The flask, empty: its glass, its cork, the cord round its neck."""
    s = Sheet()
    s.shape(FLASK)
    s.shape([(50, 38), (64, 50), (74, 62), (76, 73), (68, 84), (50, 88), (32, 84), (24, 73), (26, 62), (36, 50)], ink=False)
    s.shape([(38, 2), (62, 2), (62, 2), (60, 14), (60, 14), (40, 14), (40, 14), (38, 2)])
    s.brush([(36, 15.5), (50, 17), (64, 15.5)], 2., ink=False, press=(1, 1))
    s.brush([(38, 29), (50, 32), (62, 29)], 2., ink=False, press=(1, 1))
    s.brush([(30, 66), (32, 58), (39, 51)], 3., press=(.1, .1))
    s.save("flask", .6)

@glyph
def flask_full():
    """What is in it, alone: the game lets it sink."""
    s = Sheet()
    s.shape([(50, 42), (62, 52), (71, 63), (72.5, 72), (65, 81), (50, 84.5), (35, 81), (27.5, 72), (29, 63), (38, 52)])
    s.brush([(35, 70), (36, 62), (42, 55)], 3.4, ink=False, press=(.1, .1))
    s.dot(58, 66, 3.2, ink=False).dot(53, 75, 2., ink=False)
    s.save("flask_full", .5)


# ---- what one may choose, one for each kind of upgrade --------------------------------------------------------------------------------
@glyph
def gain_blade():
    """A harder blow."""
    s = Sheet()
    s.im = greatsword(k=.98, x=50, y=52).turned(-38, (50, 52)).im
    star(s, 22, 24, 13, 8, .34, .2, long=(1., .5))
    star(s, 84, 78, 6, 4, .3, .3)
    s.save("gain_blade")

@glyph
def gain_life():
    """A mask that holds longer: whole, in a ring of petals."""
    s = Sheet()
    for k in range(7):
        a = -pi / 2 + 2 * pi * k / 7
        s.under(Sheet().shape(petal_points(.52, 50 + cos(a) * 28, 50 + sin(a) * 28, a + pi / 2)), 1.4)
    m = hood(Sheet())
    k = .56
    small = m.im.resize((round(m.im.width * k), round(m.im.height * k)), Image.LANCZOS)
    h = Sheet()
    h.im.paste(small, (round(22 * h.k), round(23 * h.k)))
    s.under(h, 2.4)
    s.save("gain_life")

@glyph
def gain_speed():
    """Three cuts in the time of one."""
    s = Sheet()
    for k, (x, w) in enumerate(((0, 7.), (15, 8.5), (31, 10.5))):
        s.brush([(12 + x, 84 - k * 3), (30 + x, 60 - k * 4), (42 + x, 36 - k * 4), (50 + x, 12)], w, press=(.03, .12))
    star(s, 82, 80, 9, 4, .3, .2)
    s.save("gain_speed")

def crystal(s, x, y, tall):
    c = Sheet()
    w = tall * .52
    c.shape([(x, y - tall), (x + w, y), (x, y + tall), (x - w, y)], smooth=False)
    c.brush([(x, y - tall * .74), (x, y + tall * .74)], 2.2, ink=False, press=(.1, .1))
    c.shape([(x - w * .52, y), (x, y - 2), (x + w * .52, y), (x, y + 2)], ink=False, smooth=False)
    return s.under(c, 1.8)

@glyph
def gain_long():
    """An echo that stays longer: the crystal in the ring of its time."""
    s = Sheet()
    s.brush([(50 + cos(a) * 40, 50 + sin(a) * 40) for a in np.linspace(-1.35, 3.5, 30)], 6.5, press=(.9, .05))
    s.shape([(50 + 34, 50 - 44), (50 + 8, 50 - 47), (50 + 20, 50 - 25)], smooth=False)
    crystal(s, 50, 51, 27)
    s.save("gain_long")

@glyph
def gain_echo():
    """One echo more."""
    s = Sheet()
    crystal(s, 25, 60, 24)
    crystal(s, 75, 60, 24)
    crystal(s, 50, 46, 40)
    s.save("gain_echo")


@glyph
def gain_run():
    """Faster feet: a boot, and what it leaves behind."""
    s = Sheet()
    s.shape([(46, 10), (70, 9), (70, 9), (69, 34), (72, 52), (90, 62), (95, 74), (93, 80), (93, 80), (47, 82), (47, 82), (44, 62), (48, 36), (46, 10)])
    s.brush([(45, 24), (58, 27), (71, 23)], 2.6, ink=False, press=(1, 1))
    s.brush([(46, 70), (66, 73), (94, 71)], 2.4, ink=False, press=(1, 1))
    s.brush([(58, 58), (66, 54), (74, 55)], 2.2, ink=False, press=(.2, .2))
    for y, a, b in ((30, 14, 38), (50, 5, 36), (70, 13, 37)):
        s.brush([(b, y), ((a + b) / 2, y + 1.5), (a, y + 1)], 5.4, press=(.9, .04))
    s.brush([(24, 91), (55, 93), (92, 90)], 4.4, press=(.05, .3))
    s.save("gain_run")

@glyph
def gain_roll():
    """A longer roll: one turn, then the way it goes."""
    s = Sheet()
    s.brush([(42 + cos(a) * r, 46 + sin(a) * r) for a, r in zip(np.linspace(-.4, -6.4, 34), np.linspace(9, 34, 34))], 9., press=(.25, 1))
    s.brush([(75, 50), (71, 70), (54, 84), (74, 85)], 8.5, press=(1, .8))
    s.shape([(72, 72), (96, 85), (72, 98)], smooth=False)
    s.brush([(8, 85), (24, 88), (42, 87)], 4., press=(.05, .5))
    s.save("gain_roll")

@glyph
def gain_guard():
    """A steadier guard: a blade across, and the blow that breaks on it."""
    s = Sheet()
    s.im = greatsword(k=.9, x=50, y=56).turned(58, (50, 56)).im
    for a in np.linspace(-2.5, -.45, 5):
        s.brush([(52 + cos(a) * 20, 44 + sin(a) * 20), (52 + cos(a) * 39, 44 + sin(a) * 39)], 5.6, press=(.15, .5))
    s.save("gain_guard")

@glyph
def gain_drop():
    """Life back from every enemy: a drop with a petal's light in it."""
    s = Sheet()
    s.shape([(50, 5), (50, 5), (63, 27), (78, 48), (81, 68), (69, 87), (50, 93), (31, 87), (19, 68), (22, 48), (37, 27), (50, 5)])
    c = 63
    for k in range(5):
        a = -pi / 2 + 2 * pi * k / 5
        s.shape(petal_points(.36, 50 + cos(a) * 12.5, c + sin(a) * 12.5, a + pi / 2), ink=False)
    s.dot(50, c, 3.4)
    s.save("gain_drop")


# ---- more buttons ---------------------------------------------------------------------------------------------------------------------
@glyph
def key_q():
    s = key().nib([(50, 24), (38, 32), (34, 46), (39, 61), (51, 67), (62, 60), (66, 46), (61, 31)], closed=True, **LETTER)
    s.nib([(51, 55), (60, 64), (70, 71)], end=.6, **LETTER).save("key_q")

@glyph
def key_tab():
    s = key()
    s.brush([(24, 36), (44, 36), (60, 36)], 6., press=(1, 1)).shape([(56, 24), (75, 36), (56, 48)], smooth=False).brush([(79, 25), (79, 47)], 5., press=(1, 1))
    s.brush([(76, 62), (56, 62), (40, 62)], 6., press=(1, 1)).shape([(44, 50), (25, 62), (44, 74)], smooth=False).brush([(21, 51), (21, 73)], 5., press=(1, 1))
    s.save("key_tab")

def key_number(k):
    s = key()
    n = numeral(k, round(54 * s.k))
    s.im = ImageChops.lighter(s.im, ImageChops.offset(Image.new("L", s.im.size, 0), 0))
    s.im.paste(255, (round((50 - 17.3) * s.k), round(20 * s.k)), n)
    return s

@glyph
def key_1():
    key_number(1).save("key_1")

@glyph
def key_2():
    key_number(2).save("key_2")

@glyph
def key_3():
    key_number(3).save("key_3")

def cross(lit):
    """The cross of a pad, one of its arms pressed."""
    s = Sheet()
    w = 15.
    s.shape([(50 - w, 6), (50 + w, 6), (50 + w, 50 - w), (94, 50 - w), (94, 50 + w), (50 + w, 50 + w), (50 + w, 94), (50 - w, 94), (50 - w, 50 + w), (6, 50 + w), (6, 50 - w), (50 - w, 50 - w)], smooth=False)
    i = w - 4.4
    s.shape([(50 - i, 10.4), (50 + i, 10.4), (50 + i, 50 - i), (89.6, 50 - i), (89.6, 50 + i), (50 + i, 50 + i), (50 + i, 89.6), (50 - i, 89.6), (50 - i, 50 + i), (10.4, 50 + i), (10.4, 50 - i), (50 - i, 50 - i)], ink=False, smooth=False)
    arm = [(50 - w - 2, 3), (50 + w + 2, 3), (50 + w + 2, 32), (50, 48), (50 - w - 2, 32)]
    a = dict(up=0, right=90, down=180, left=270)[lit]
    turn = lambda p: (50 + (p[0] - 50) * cos(radians(a)) - (p[1] - 50) * sin(radians(a)), 50 + (p[0] - 50) * sin(radians(a)) + (p[1] - 50) * cos(radians(a)))
    s.shape([turn(p) for p in arm], smooth=False)
    return s

@glyph
def cross_up():
    cross("up").save("cross_up")

@glyph
def cross_down():
    cross("down").save("cross_down")

@glyph
def cross_left():
    cross("left").save("cross_left")

@glyph
def cross_right():
    cross("right").save("cross_right")

@glyph
def pad_bumper():
    """The left shoulder button."""
    pad_from_behind(("shoulder", -1)).save("pad_bumper")


# ---- handwriting -----------------------------------------------------------------------------------------------------------------------------
PEN = dict(broad=12.5, thin=.2, angle=36)
STEM = [(12, 11), (11, 50), (11.5, 90)]
BOWL = [(10, 13), (36, 9.5), (51, 28), (39, 48), (12, 53)]
ROUND = [(37, 9.5), (18, 21), (9, 50), (18, 80), (38, 90.5), (57, 79), (65, 50), (56, 20)]
OPEN = [(58, 22), (43, 9.5), (20, 20), (9, 50), (20, 80), (43, 90.5), (60, 76)]
def pulls(*lines):
    """Strokes of the pen; a number after a line is its pressure at the end."""
    return lines

LETTERS = {
    "A": pulls([(33, 9), (20, 50), (6, 90)], [(33, 9), (47, 50), (64, 90)], [(17, 63), (33, 60.5), (52, 62)]),
    "B": pulls(STEM, [(10, 13), (34, 9.5), (47, 26), (37, 44), (13, 48)], [(13, 48), (43, 50), (56, 68), (43, 87), (11, 90)]),
    "C": pulls(OPEN), "D": pulls(STEM, [(10, 13), (42, 13), (62, 48), (43, 85), (11, 90)]),
    "E": pulls(STEM, [(12, 13), (32, 12), (52, 10)], [(12, 49), (28, 47.5), (43, 48)], [(11, 89), (32, 88), (56, 84)]),
    "F": pulls(STEM, [(12, 13), (32, 12), (52, 10)], [(12, 49), (28, 47.5), (43, 48)]),
    "G": pulls(OPEN, [(60, 56), (60, 72), (59, 92)], [(40, 57), (50, 55.5), (62, 56)]),
    "H": pulls(STEM, [(60, 11), (59, 50), (59.5, 90)], [(12, 50), (35, 47.5), (59, 48)]),
    "I": pulls(STEM), "J": pulls([(34, 11), (34, 60), (26, 85), (6, 92)]),
    "K": pulls(STEM, [(55, 10), (36, 33), (13, 54)], [(27, 42), (43, 66), (66, 90)]),
    "L": pulls(STEM, [(11, 89), (32, 88), (55, 84)]),
    "M": pulls([(17, 10), (14, 50), (8, 90)], [(17, 10), (30, 44), (44, 78)], [(44, 78), (58, 44), (71, 10)], [(71, 10), (74, 50), (80, 90)]),
    "N": pulls([(12, 90), (13, 50), (13, 10)], [(13, 10), (36, 48), (61, 90)], [(61, 90), (61, 50), (61, 10)]),
    "O": pulls(ROUND + ["closed"]), "P": pulls(STEM, BOWL), "Q": pulls(ROUND + ["closed"], [(38, 68), (53, 84), (74, 96)]),
    "R": pulls(STEM, BOWL, [(28, 52), (44, 69), (65, 91)]),
    "S": pulls([(48, 21), (33, 9.5), (15, 18), (16, 36), (34, 50), (51, 65), (46, 84), (28, 91), (8, 79)]),
    "T": pulls([(3, 16), (32, 12), (64, 13)], [(33, 13), (32, 50), (32.5, 90)]),
    "U": pulls([(12, 11), (11, 58), (20, 83), (36, 90.5), (52, 82), (60, 58), (60, 11)]),
    "V": pulls([(6, 10), (20, 50), (34, 90)], [(34, 90), (48, 50), (62, 10)]),
    "W": pulls([(5, 10), (14, 50), (26, 89)], [(26, 89), (36, 54), (46, 18)], [(46, 18), (56, 54), (67, 89)], [(67, 89), (78, 50), (88, 10)]),
    "X": pulls([(8, 10), (32, 50), (60, 90)], [(57, 10), (32, 50), (6, 90)]),
    "Y": pulls([(6, 10), (20, 34), (33, 53)], [(61, 10), (48, 32), (33, 53)], [(33, 53), (32, 70), (32.5, 90)]),
    "Z": pulls([(9, 14), (32, 12), (57, 13)], [(57, 13), (33, 50), (8, 88)], [(8, 88), (34, 87), (60, 84)]),
    "'": pulls([(12, 10), (11, 20), (8, 32)]), "-": pulls([(8, 56), (22, 54), (36, 55)]), "/": pulls([(42, 6), (25, 50), (8, 96)]),
    "(": pulls([(28, 4), (13, 26), (9, 50), (13, 76), (28, 98)]), ")": pulls([(8, 4), (23, 26), (27, 50), (23, 76), (8, 98)]),
    "+": pulls([(8, 56), (26, 54), (44, 55)], [(27, 34), (26, 55), (26, 76)]), "!": pulls([(12, 9), (11.5, 40), (10, 66)]),
    "?": pulls([(9, 24), (22, 10), (40, 17), (40, 36), (25, 50), (23, 67)]), "%": pulls([(60, 8), (38, 50), (14, 92)]),
    "&": pulls([(62, 90), (40, 62), (20, 32), (28, 11), (42, 18), (36, 36), (14, 54), (10, 76), (28, 91), (48, 80), (62, 56)]),
}
DOTS = {".": [(10, 85, 6.4)], ",": [(11, 84, 6.4)], ":": [(10, 42, 6.2), (10, 85, 6.2)], "!": [(10, 86, 6.4)], "?": [(23, 86, 6.4)], "%": [(19, 26, 11), (56, 74, 11)]}
ORDER = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,:%/-'()+!?&"

def letter(c, high):
    """In a cell as wide as high, 10 units of air to its left."""
    s = Sheet(110, 110, high)
    if c.isdigit():
        n = numeral(int(c), round(100 * high / 110 * OVER))
        s.im.paste(n, (round(8 * s.k), round(4 * s.k)))
        return s.ink(.3)
    move = lambda p: (p[0] + 10, p[1] + 4)
    for line in LETTERS.get(c, ()):
        closed = line[-1] == "closed"
        s.nib([move(p) for p in (line[:-1] if closed else line)], closed=closed, start=1. if closed else .8, end=1. if closed else .6, **PEN)
    for x, y, r in DOTS.get(c, ()):
        s.dot(*move((x, y)), r)
        if c == "%":
            s.dot(*move((x, y)), r - 5.4, ink=False)
    if c == ",":
        s.brush([move(p) for p in ((13, 86), (12, 95), (5, 102))], 6., press=(1, .1))
    return s.ink(.7)

@glyph
def letters():
    high, across = 144, 10
    rows = -(-len(ORDER) // across)
    strip = Image.new("L", (high * across, high * rows), 0)
    wide = []
    for i, c in enumerate(ORDER):
        im = letter(c, high)
        strip.paste(im, (i % across * high, i // across * high))
        box = im.point(lambda v: 255 if v > 90 else 0).getbbox()
        wide.append([round(box[0] / high, 4), round(box[2] / high, 4)])
    write("letters", strip)
    (ROOT / "letters.json").write_text(json.dumps({"order": ORDER, "across": across, "rows": rows, "from": [w[0] for w in wide], "to": [w[1] for w in wide]}))

@glyph
def title():
    """The game's name. Every letter leaves its echo, the crack of the mask runs through it, and a branch grows out of its O."""
    wide, high, size = 460, 130, 520
    word = Sheet(wide, high, size)
    pen = dict(broad=13.5, thin=.17, angle=36)
    x = 26
    for c, step in (("E", 92), ("C", 102), ("H", 110), ("O", 90)):
        for line in LETTERS[c]:
            closed = line[-1] == "closed"
            word.nib([(p[0] * 1.02 + x, p[1] + 15) for p in (line[:-1] if closed else line)], closed=closed, start=1. if closed else .85, end=1. if closed else .5, **pen)
        x += step
    # The crack, from the mask: through the H and out below it.
    word.brush([(296, 8), (284, 34), (291, 52), (279, 68), (288, 86), (274, 104), (280, 124)], 2.4, ink=False, press=(.2, .2), smooth=False)
    word.brush([(279, 68), (262, 74), (250, 70)], 1.8, ink=False, press=(1, .1), smooth=False)
    word.brush([(288, 86), (300, 92)], 1.8, ink=False, press=(1, .1), smooth=False)
    word.save("title", .55)
    # The echo: the same word as a thin line, for the game to lay behind it, a little aside.
    line = Sheet(wide, high, size)
    line.im = ImageChops.subtract(grown(word.im, .9 * line.k), word.im.filter(ImageFilter.GaussianBlur(.5 * line.k)).point(lambda v: 255 if v > 200 else 0))
    line.save("title_echo", .3)


# ---- every key and button that can be chosen --------------------------------------------------------------------------------------------
SIGNS = {
    "[": [[(44, 8), (22, 9)], [(22, 9), (21, 50), (22, 92)], [(22, 92), (44, 91)]],
    "]": [[(16, 8), (38, 9)], [(38, 9), (39, 50), (38, 92)], [(38, 92), (16, 91)]],
    "\\": [[(12, 8), (30, 50), (50, 94)]], "`": [[(14, 12), (30, 30)]], "=": [[(10, 38), (32, 36), (54, 37)], [(10, 64), (32, 62), (54, 63)]],
    ";": [[(30, 78), (27, 92), (17, 104)]], "*": [[(32, 14), (32, 74)], [(8, 28), (56, 60)], [(56, 28), (8, 60)]],
}

def write_on(s, words, x, y, tall, wide, ink=True, bold=0):
    """A letter, a sign or a short word in the game's own handwriting, its middle at (x, y); without ink it is cut out."""
    high = 512
    line = Image.new("L", (high * len(words), round(high * 1.12)), 0)
    at = 0
    for c in words:
        if c in SIGNS:
            sheet = Sheet(110, 110, high)
            for stroke in SIGNS[c]:
                sheet.nib([(px + 10, py + 4) for px, py in stroke], start=.9, end=.7, **PEN)
            if c == ";":
                sheet.dot(41, 46, 7.)
            im = sheet.ink(.7)
        else:
            im = letter(c.upper(), high)
        box = im.getbbox()
        line.paste(im.crop((box[0], 0, box[2], im.size[1])), (at, 0))
        at += box[2] - box[0] + round(high * .07)
    top, low = round(high * .1), round(high * .94)
    line = line.crop((0, top, max(1, at - round(high * .07)), low))
    if bold:
        line = grown(line, bold)
    scale = min(tall * s.k / line.size[1], wide * s.k / line.size[0])
    line = line.resize((max(1, round(line.size[0] * scale)), max(1, round(line.size[1] * scale))), Image.LANCZOS)
    s.im.paste(255 if ink else 0, (round(x * s.k - line.size[0] / 2), round(y * s.k - line.size[1] / 2)), line)
    return s

def keycap(words):
    """A key with its letter, its sign or a short word on it."""
    return write_on(key(), words, 50, 47.5, 46. if len(words) == 1 else 30. if len(words) == 2 else 24., 46. if len(words) == 1 else 62.)

def pad_stick(right):
    """A pad from the front with one of its sticks pressed down."""
    s = Sheet()
    s.shape([(26, 24), (50, 27), (74, 24), (90, 34), (97, 66), (92, 82), (80, 78), (68, 66), (32, 66), (20, 78), (8, 82), (3, 66), (10, 34)])
    s.shape([(27, 28.5), (50, 31.5), (73, 28.5), (86.5, 37), (92.6, 66), (89.5, 76.5), (82, 74), (69.5, 61.5), (30.5, 61.5), (18, 74), (10.5, 76.5), (7.4, 66), (13.5, 37)], ink=False)
    for x in (35, 65):
        if (x > 50) == right:
            s.dot(x, 47, 15.5, ink=False).dot(x, 47, 13.5)
            s.shape([(x - 6, 14), (x + 6, 14), (x + 6, 1), (x - 6, 1)], smooth=False).shape([(x - 11, 12), (x + 11, 12), (x, 25)], smooth=False)
        else:
            s.dot(x, 47, 9).dot(x, 47, 6, ink=False)
    return s

WORDS = dict(leftCtrl="CTRL", rightCtrl="CTRL", leftAlt="ALT", rightAlt="ALT", capsLock="CAPS", insert="INS", delete="DEL", home="HOME", end="END",
             pageUp="PG+", pageDown="PG-", numLock="NUM", scrollLock="SCR", pause="PSE",
             leftBracket="[", rightBracket="]", backslash="\\", backquote="`", minus="-", equals="=", semicolon=";", quote="'", comma=",", period=".", slash="/",
             numpadEnter="ENT", numpadPlus="+", numpadMinus="-", numpadMultiply="*", numpadDivide="/", numpadPeriod=".", numpadEquals="=",
             escape="ESC", enter="ENT", backspace="BACK")
WORDS.update({c: c.upper() for c in "abcdefghijklmnopqrstuvwxyz0123456789"})
WORDS.update({f"numpad{i}": str(i) for i in range(10)})
WORDS.update({f"f{i}": f"F{i}" for i in range(1, 13)})

@glyph
def chosen_buttons():
    """One picture for each path of the input system, called press_<its name>; those drawn by hand above stay as they are there."""
    for name, words in WORDS.items():
        if name not in ("j", "k", "e", "q", "1", "2", "3"):
            keycap(words).save(f"press_{name}", .5 if len(words) > 1 else .7)
    pad_buttons((81, 50)).turned(0, (50, 50), (-2, 0)).save("press_buttonEast")
    pad_from_behind(("trigger", 1)).save("press_rightTrigger")
    pad_stick(False).save("press_leftStickPress")
    pad_stick(True).save("press_rightStickPress")
    for name, turn in (("upArrow", 0), ("rightArrow", 270), ("downArrow", 180), ("leftArrow", 90)):
        s, sign = key(), Sheet()
        sign.shape([(50, 24), (71, 46), (29, 46)], smooth=False).shape([(45, 44), (55, 44), (55, 69), (45, 69)], smooth=False)
        s.im = ImageChops.lighter(s.im, sign.turned(turn, (50, 47)).im)
        s.save(f"press_{name}")
    # The four arrow keys as one sign, for whoever walks with keys of their own: these always work.
    small = {}
    for name in ("upArrow", "rightArrow", "downArrow", "leftArrow"):
        small[name] = Image.open(ROOT / f"press_{name}.png").getchannel("A")
    s = Image.new("L", (256, 256), 0)
    for name, x, y in (("upArrow", 86, 36), ("leftArrow", 0, 124), ("downArrow", 86, 124), ("rightArrow", 172, 124)):
        s.paste(small[name].resize((84, 84), Image.LANCZOS), (x, y))
    write("keys_arrows", s)


# ---- the buttons of a PlayStation pad ----------------------------------------------------------------------------------------------------
def ps_face(sign):
    """One of the four round buttons, filled as every button that is to be pressed, its sign cut out of it with four strokes at most."""
    s = Sheet()
    s.shape([(50 + cos(a) * r, 50 + sin(a) * r) for a, r in zip(np.linspace(0, 2 * pi, 12, endpoint=False), (45, 44.4, 45.2, 44.8, 44.2, 45, 45.3, 44.6, 45, 44.5, 45.2, 44.6))])
    cut = lambda points, press, smooth=False: s.brush(points, 10.5, ink=False, press=press, smooth=smooth)
    if sign == "cross":
        cut([(27.5, 28), (49, 48.5), (73, 71.5)], (.7, .55), True)
        cut([(72.5, 27), (51, 50), (28, 73)], (.6, .5), True)
    elif sign == "circle":
        cut([(50 + cos(a) * 23.5, 50 + sin(a) * 23.5) for a in np.linspace(-2.1, -2.1 + 2 * pi * .99, 15)], (.6, .75), True)
    elif sign == "square":
        cut([(28.5, 30), (50, 28.6), (71.5, 29.5)], (.8, .9))
        cut([(71, 29), (71.6, 50), (70.6, 71)], (.9, .8))
        cut([(71.5, 70.6), (50, 71.4), (29, 70.4)], (.8, .9))
        cut([(29.4, 71), (28.6, 50), (29.6, 29)], (.9, .7))
    else:
        cut([(49.5, 21.5), (62, 44), (75.5, 66.5)], (.7, .9))
        cut([(75.5, 65.8), (50, 67), (25, 65.6)], (.9, .9))
        cut([(24.5, 66.4), (38, 43), (50.5, 21)], (.9, .6))
    return s

def ps_shoulder(name):
    """L1 is flat, L2 behind it is high; those on the right are the same in a mirror."""
    x = lambda v: 50 + (-v if name[0] == "L" else v)
    s = Sheet()
    if name[1] == "1":
        s.shape([(x(a), b) for a, b in ((-45, 27), (-20, 21), (12, 21), (34, 27), (44, 42), (46, 62), (40, 75), (10, 74), (-24, 76), (-44, 74), (-47, 50))])
        return write_on(s, name, x(0), 48.5, 41, 68, ink=False, bold=9)
    s.shape([(x(a), b) for a, b in ((-36, 16), (-14, 6), (12, 6), (30, 17), (39, 42), (43, 78), (38, 93), (6, 90), (-26, 94), (-38, 89), (-39, 52))])
    return write_on(s, name, x(1), 53, 43, 64, ink=False, bold=9)

def ps_stick(name):
    """A stick from above, pressed down."""
    s = Sheet().dot(50, 64, 34).dot(50, 64, 30.6, ink=False).dot(50, 64, 28)
    write_on(s, name, 50, 64, 30, 42, ink=False, bold=9)
    return s.under(Sheet().shape([(43.5, 1), (56.5, 1), (56.5, 12), (67, 12), (50, 27), (33, 12), (43.5, 12)], smooth=False), 2.4)

def ps_middle(strokes):
    """One of the two small buttons beside the middle, with the strokes over it that tell them apart."""
    s = Sheet().shape([(50, 40), (61, 43), (65, 54), (65, 80), (61, 92), (50, 96), (39, 92), (35, 80), (35, 54), (39, 43)])
    for a, b in strokes:
        s.brush([a, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 - .8), b], 6.6, press=(.55, .7))
    return s

def ps_cross(lit):
    """The four arms of the cross, each by itself, and one of them pressed."""
    s = Sheet()
    for name, turn in (("up", 0), ("right", 270), ("down", 180), ("left", 90)):
        arm = Sheet()
        if name == lit:
            arm.shape([(33.5, 4), (66.5, 4), (67.6, 27.1), (50, 44.7), (32.4, 27.1)], smooth=False)
        else:
            arm.shape([(35, 6), (65, 6), (66, 27), (50, 43), (34, 27)], smooth=False).shape([(39.4, 10.4), (60.6, 10.4), (61.4, 25), (50, 36.6), (38.6, 25)], ink=False, smooth=False)
        s.im = ImageChops.lighter(s.im, arm.turned(turn, (50, 50)).im)
    return s

@glyph
def playstation_buttons():
    """One picture for each button of a PlayStation pad, called ps_<the input system's name for it>, with _ where that has a /."""
    for path, sign in (("buttonSouth", "cross"), ("buttonEast", "circle"), ("buttonWest", "square"), ("buttonNorth", "triangle")):
        ps_face(sign).save(f"ps_{path}")
    for path, name in (("leftShoulder", "L1"), ("rightShoulder", "R1"), ("leftTrigger", "L2"), ("rightTrigger", "R2")):
        ps_shoulder(name).save(f"ps_{path}", .7)
    ps_stick("L3").save("ps_leftStickPress", .6)
    ps_stick("R3").save("ps_rightStickPress", .6)
    ps_middle([((27, y), (73, y + .4)) for y in (6, 17.5, 29)]).save("ps_start")
    ps_middle([((50, 29), (50, 5)), ((35, 32), (22, 13)), ((65, 32), (78, 13))]).save("ps_select")
    for way in ("up", "down", "left", "right"):
        ps_cross(way).save(f"ps_dpad_{way}")


if __name__ == "__main__":
    for name in sys.argv[1:] or DRAWN:
        DRAWN[name]()
        print("GLYPH", name)
