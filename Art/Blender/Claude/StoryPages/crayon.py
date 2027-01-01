"""
The letter of the lost one, drawn with wax crayons on the paper of a kite (docs/design/story-between.md, 8: `reads`).
Above: you two, the lost one and the friend with the broad hat, hand in hand under the kite. Below: the great bridge, and on it one small figure who waits.
No words. Everything is drawn here out of numbers, no picture is loaded.

  "C:/Program Files/Blender Foundation/Blender 4.2/4.2/python/bin/python.exe" crayon.py      writes Figures/Letter.png
"""
from pathlib import Path

import numpy as np

import inkkit as ink
from inkkit import F

W, H = 1600, 1500
RED, CREAM, PETAL, TAIL = "c8342f", "fff8ec", "e58aa8", "ee5a78"
AMBER, TEAL, COPPER, BLACK, BROWN, BLUE = "f0992b", "1fa3b4", "b5572a", "2b2530", "7d5230", "3f63ae"
SKIN, GREEN, STONE, YELLOW, SEA, LINE = "e2a27c", "63a558", "8b8596", "f7c531", "4a8fc7", "3a2f3c"


def grain(w, h, seed=3):
    """Paper under a crayon: it takes the wax on its little hills only."""
    r = np.random.default_rng(seed)
    out = np.zeros((h, w), F)
    for cell, k in ((2.2, .50), (4.5, .34), (11, .16)):
        out += k * ink.resize(r.random((max(2, int(h / cell)), max(2, int(w / cell)))).astype(F), w, h, "cubic")
    some = np.sort(out.ravel()[::97])
    return np.interp(out, some, np.linspace(0, 1, len(some))).astype(F)


class Sheet:
    def __init__(self, seed=5):
        self.a = np.ones((H, W, 3), F) * ink.rgb("f8ecec")
        self.grain, self.r = grain(W, H), np.random.default_rng(seed)

    def line(self, points, colour, r=6., press=.72, wobble=2.2, closed=False):
        """One stroke of a crayon through the points (x, y), with a hand that isn't quite steady."""
        p = np.array(points, float)
        if closed:
            p = np.vstack([p, p[:1]])
        far = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]
        n = max(2, int(far[-1] / 9) + 1)
        t = np.linspace(0, far[-1], n)
        q = np.c_[np.interp(t, far, p[:, 0]), np.interp(t, far, p[:, 1])]
        m = max(2, int(far[-1] / 60) + 2)                   # slow shaking
        for k in (0, 1):
            q[:, k] += np.interp(t, np.linspace(0, far[-1], m), self.r.normal(0, wobble, m))
        x0, x1 = int(max(0, q[:, 0].min() - r - 4)), int(min(W, q[:, 0].max() + r + 5))
        y0, y1 = int(max(0, q[:, 1].min() - r - 4)), int(min(H, q[:, 1].max() + r + 5))
        if x1 <= x0 or y1 <= y0:
            return self
        d = np.full((y1 - y0, x1 - x0), 1e6, F)
        for a, b in zip(q[:-1], q[1:]):
            u0, u1 = int(max(x0, min(a[0], b[0]) - r - 3)), int(min(x1, max(a[0], b[0]) + r + 4))
            v0, v1 = int(max(y0, min(a[1], b[1]) - r - 3)), int(min(y1, max(a[1], b[1]) + r + 4))
            if u1 <= u0 or v1 <= v0:
                continue
            yy, xx = np.mgrid[v0:v1, u0:u1].astype(F)
            e = b - a
            s = np.clip(((xx - a[0]) * e[0] + (yy - a[1]) * e[1]) / max(1e-6, e @ e), 0, 1)
            box = np.s_[v0 - y0:v1 - y0, u0 - x0:u1 - x0]
            d[box] = np.minimum(d[box], np.hypot(xx - a[0] - s * e[0], yy - a[1] - s * e[1]))
        g = self.grain[y0:y1, x0:x1]
        body = np.clip((r - d) / (r * .45) + .2, 0, 1)      # thinner towards its edge
        k = np.clip((press * (.55 + .75 * body) - g) * 5 + .5, 0, 1) * np.clip((r - d) * .9 + .6, 0, 1) * .94
        c = ink.rgb(colour)
        part = self.a[y0:y1, x0:x1]
        wax = c * (.80 + .20 * part)                        # a little of what is below shows through
        self.a[y0:y1, x0:x1] = part * (1 - k[..., None]) + wax * k[..., None]
        return self

    def fill(self, outline, colour, slope=-58, gap=9., r=6.5, press=.62, over=3., times=1):
        """Scribbled full, to and fro in one go, a little over the edge here and there."""
        p = np.array(outline, float)
        for i in range(times):
            w = np.radians(slope + i * 74)
            u, v = np.array([np.cos(w), np.sin(w)]), np.array([-np.sin(w), np.cos(w)])
            a, b = p @ u, p @ v
            way, flip = [], False
            for s in np.arange(b.min() + gap * .4, b.max(), gap):
                cut = []
                for j in range(len(p)):
                    k = (j + 1) % len(p)
                    if (b[j] - s) * (b[k] - s) < 0:
                        cut.append(a[j] + (a[k] - a[j]) * (s - b[j]) / (b[k] - b[j]))
                if len(cut) < 2:
                    continue
                ends = [min(cut) - self.r.uniform(-over, over), max(cut) + self.r.uniform(-over, over)]
                way += [u * e + v * (s + self.r.normal(0, gap * .12)) for e in (ends[::-1] if flip else ends)]
                flip = not flip
            if len(way) > 1:
                self.line(way, colour, r, press, 1.2)
        return self

    def ring(self, x, y, rx, ry=None, colour=LINE, r=5., a=0, b=360, press=.75):
        w = np.radians(np.linspace(a, b, 30))
        return self.line(np.c_[x + np.cos(w) * rx, y + np.sin(w) * (ry or rx)], colour, r, press, 1.6)

    def disc(self, x, y, rx, ry=None, colour=LINE, **how):
        w = np.radians(np.linspace(0, 360, 31)[:-1])
        return self.fill(np.c_[x + np.cos(w) * rx, y + np.sin(w) * (ry or rx)], colour, **{"gap": 7., "r": 5.5, "over": 1.5, "press": .74, **how})

    def dot(self, x, y, r, colour=LINE, press=.95):
        return self.line([(x - 1, y), (x + 1, y + 1)], colour, r, press, .4)

    # -- what is on it
    def kite(self, x, y, k, tail, lean=10):
        """As in the game: a pale square on its corner, a dark cross, five pink petals, a tail with bows."""
        w = np.radians(lean)
        on = lambda a, b: (x + (a * np.cos(w) - b * np.sin(w)) * k, y + (a * np.sin(w) + b * np.cos(w)) * k)
        corners = [on(0, -1.05), on(.80, -.05), on(0, 1.25), on(-.80, -.05)]
        self.fill(corners, CREAM, gap=max(5, k * .07), r=max(4, k * .055), press=.95, over=0)
        self.line([on(0, -1.0), on(0, 1.2)], LINE, max(2.2, k * .022), .7, 1).line([on(-.76, -.05), on(.76, -.05)], LINE, max(2.2, k * .022), .7, 1)
        for i in range(5):
            q = np.radians(-90 + 72 * i)
            self.disc(*on(np.cos(q) * .30, np.sin(q) * .30 - .02), k * .15, colour=PETAL, r=max(3, k * .045), gap=max(4, k * .06), press=.92)
        self.line(corners, LINE, max(3, k * .040), .85, 1.2, closed=True)
        self.line(tail, TAIL, max(3.2, k * .045), .85, 1.5)
        t = np.array(tail, float)
        for i in range(2, len(t) - 1, max(1, len(t) // 4)):  # the bows in it
            for s in (-1, 1):
                self.line([t[i], t[i] + (k * .15 * s, -k * .09), t[i] + (k * .15 * s, k * .09), t[i]], TAIL, max(3, k * .035), .9, .8)
        return self

    def face(self, x, y, r, glad=1.):
        self.dot(x - r * .36, y - r * .05, r * .10).dot(x + r * .36, y - r * .05, r * .10)
        self.ring(x, y + r * .10, r * .46, r * .44, LINE, max(2.5, r * .075), 25, 155, .9)
        for s in (-1, 1):
            self.disc(x + s * r * .60, y + r * .30, r * .17, colour="f08f92", press=.5, r=3.5, gap=5)
        return self

    def person(self, x, foot, tall, cloth, trim=None, legs=BROWN, wide=.30):
        """A round head on a cloak like a bell, two legs. -> middle of the head, its radius, where the arms begin"""
        r = tall * .135
        head, neck, hem = foot - tall + r, foot - tall + 2 * r, foot - tall * .20
        for s in (-1, 1):
            self.line([(x + s * tall * .075, hem - 8), (x + s * tall * .080, foot - 4), (x + s * tall * .135, foot)], legs, tall * .026, .9, 1)
        bell = [(x - tall * .085, neck - 2), (x + tall * .085, neck - 2), (x + tall * wide * .62, hem), (x - tall * wide * .62, hem)]
        self.fill(bell, cloth, slope=-66, gap=tall * .026, r=tall * .021, press=.86).fill(bell, cloth, slope=-30, gap=tall * .05, r=tall * .018, press=.5)
        self.line(bell, LINE, 4.2, .8, 1.8, closed=True)
        if trim:
            self.line([(x - tall * wide * .58, hem - 10), (x + tall * wide * .58, hem - 10)], trim, 5, .85, 1.5)
        self.disc(x, head, r, colour=SKIN, press=.80, gap=6)
        self.ring(x, head, r, colour=LINE, r=3.8)
        return (x, head), r, [(x - tall * .11, neck + tall * .07), (x + tall * .11, neck + tall * .07)]

    def arm(self, a, b, cloth, bend=0.):
        m = (np.array(a) + b) / 2 + (0, bend)
        self.line([a, m, b], cloth, 13, .9, 1.5)
        return self.disc(*b, 12, colour=SKIN, r=5, gap=5, press=.9).ring(*b, 12, colour=LINE, r=2.8)


def draw():
    s = Sheet()
    # ---- above: all of us
    ground = 712
    hill = [(70, ground + 22), (70, ground - 22), (420, ground - 44), (800, ground - 30), (1180, ground - 46), (1530, ground - 16), (1530, ground + 26), (800, ground + 30)]
    s.fill(hill, GREEN, slope=-80, gap=13, r=8, press=.60, over=12)
    for x in np.r_[110:1500:74]:
        y = ground - 4 + s.r.uniform(-8, 16)
        if s.r.random() < .55:
            for i in range(5):
                w = np.radians(72 * i - 90)
                s.dot(x + np.cos(w) * 9, y + np.sin(w) * 9, 6, PETAL if s.r.random() < .8 else "b48be0", .85)
            s.dot(x, y, 4.5, YELLOW)
        else:
            s.line([(x - 9, y - 16), (x, y + 6), (x + 8, y - 18)], "3f8246", 4, .8)
    for x, y, k in ((190, 120, 1.), (1330, 105, 1.25)):     # clouds
        for q in (0, 1, 2):
            s.ring(x + (q - 1) * 52 * k, y - (q == 1) * 16 * k, 40 * k, 26 * k, "8fb7dd", 5.5, 170 if q == 0 else 190, 370 if q == 2 else 350, .6)
        s.line([(x - 92 * k, y + 4), (x + 92 * k, y + 2)], "8fb7dd", 5.5, .6)

    one, two, lost, friend = 395, 860, 628, 1160
    # the friend: tall, a broad brown hat, a blue cloak, a lamp
    fh, fr, fa = s.person(friend, ground + 4, 455, BLUE, wide=.34)
    s.line([(fh[0] - fr * .5, fh[1] + fr * .55), (fh[0], fh[1] + fr * 1.05), (fh[0] + fr * .5, fh[1] + fr * .55)], "c9c2c4", 9, .85)
    s.face(fh[0], fh[1] + 6, fr)
    brim = [(fh[0] - fr * 2.15, fh[1] - fr * .30), (fh[0] - fr * .2, fh[1] - fr * .62), (fh[0] + fr * 2.15, fh[1] - fr * .28), (fh[0] + fr * .1, fh[1] - fr * .22)]
    crown = [(fh[0] - fr * .80, fh[1] - fr * .50), (fh[0] - fr * .45, fh[1] - fr * 1.65), (fh[0] + fr * .40, fh[1] - fr * 1.70), (fh[0] + fr * .80, fh[1] - fr * .50)]
    s.fill(crown, BROWN, press=.92, gap=8).fill(brim, BROWN, press=.95, gap=7, slope=-20).line(crown, LINE, 4, .85).line(brim, LINE, 4, .85, closed=True)
    lamp = (friend + 178, ground - 205)
    s.arm(fa[1], lamp, BLUE, 12)
    s.disc(lamp[0], lamp[1] + 66, 52, colour="fbe08a", press=.42, r=8, gap=14, over=10)
    s.ring(lamp[0], lamp[1] + 26, 18, 16, LINE, 4, 180, 360)
    box = [(lamp[0] - 24, lamp[1] + 34), (lamp[0] + 24, lamp[1] + 34), (lamp[0] + 24, lamp[1] + 96), (lamp[0] - 24, lamp[1] + 96)]
    s.fill(box, YELLOW, press=.98, gap=6).line(box, LINE, 4.5, .9, closed=True)
    for i in range(7):
        w = np.radians(-150 + 50 * i)
        s.line([(lamp[0] + np.cos(w) * 50, lamp[1] + 66 + np.sin(w) * 50), (lamp[0] + np.cos(w) * 76, lamp[1] + 66 + np.sin(w) * 76)], YELLOW, 5, .8, .8)

    # the first of you: orange cloak, copper hair
    ah, ar, aa = s.person(one, ground + 2, 375, AMBER, "c9711a")
    for i in range(15):
        w = np.radians(-172 + 164 * i / 14)
        s.line([(ah[0] + np.cos(w) * ar * .74, ah[1] + np.sin(w) * ar * .74), (ah[0] + np.cos(w + .16) * ar * 1.34, ah[1] + np.sin(w + .16) * ar * 1.30)], COPPER, 7, .92, 1)
    s.face(*ah, ar)
    # the second: teal cloak, black knot of hair, red band
    bh, br, ba = s.person(two, ground + 6, 365, TEAL, "13707e")
    cap = [(bh[0] + np.cos(w) * br * 1.12, bh[1] + np.sin(w) * br * 1.12) for w in np.radians(np.linspace(-188, 8, 16))]
    s.fill([*cap, (bh[0] + br * .6, bh[1] - br * .42), (bh[0] - br * .6, bh[1] - br * .42)], BLACK, press=.95, gap=6)
    s.disc(bh[0] + br * .10, bh[1] - br * 1.42, br * .44, colour=BLACK, press=.97)
    s.line([(bh[0] - br * 1.02, bh[1] - br * .44), (bh[0], bh[1] - br * .58), (bh[0] + br * 1.02, bh[1] - br * .44)], RED, 7.5, .98, 1)
    s.line([(bh[0] + br * 1.0, bh[1] - br * .44), (bh[0] + br * 1.42, bh[1] - br * .15)], RED, 6, .95, 1)
    s.face(bh[0], bh[1] + 4, br)
    # and me: small, red coat, dark curls
    mh, mr, ma = s.person(lost, ground + 6, 285, RED, None, legs="4a4560", wide=.32)
    for i in range(3):
        s.dot(lost, ground - 168 + 26 * i, 5, YELLOW)
    for i in range(10):
        w = np.radians(-196 + 212 * i / 9)
        s.ring(mh[0] + np.cos(w) * mr * 1.02, mh[1] + np.sin(w) * mr * 1.0, 12, colour="40281f", r=5.5, press=.95)
    for i in range(5):
        s.ring(mh[0] + (i - 2) * mr * .42, mh[1] - mr * .80, 11, colour="40281f", r=5.5, press=.95)
    s.face(mh[0], mh[1] + 5, mr)
    # hand in hand
    for a, b, ca, cb, m in ((aa[1], ma[0], AMBER, RED, (512, ground - 148)), (ma[1], ba[0], RED, TEAL, (742, ground - 150)), (ba[1], fa[0], TEAL, BLUE, (1000, ground - 176))):
        s.arm(a, (m[0] - 7, m[1]), ca, 8).arm(b, (m[0] + 7, m[1] + 2), cb, 8)
    s.arm(aa[0], (one - 128, ground - 300), AMBER, 16)      # he waves
    # the kite over all of us; its string goes down to my hand
    s.line([(742, ground - 158), (752, 470), (778, 390), (768, 322)], LINE, 2.8, .8, 1.5)
    s.kite(765, 200, 138, [(737, 372), (690, 392), (640, 350), (588, 372), (540, 318), (490, 334), (446, 272), (392, 284)], 9)

    # ---- below: the bridge, and me
    horizon, left, right = 1128, (232, 430), (1322, 1412)
    for i, (c, y) in enumerate((("f6b24a", horizon - 24), ("f39a6a", horizon - 62), ("ee9a9a", horizon - 104), ("d9a3cc", horizon - 150))):       # evening behind it
        for q in range(3):
            x0 = s.r.uniform(470, 620) + i * 18
            s.line([(x0, y + q * 12 - 6), (s.r.uniform(1150, 1290) - i * 18, y + q * 12 - 6 + s.r.uniform(-5, 5))], c, 7, .46, 3)
    sun, sr = 905, 100
    w = np.radians(np.linspace(180, 360, 24))
    half = np.c_[sun + np.cos(w) * sr, horizon + np.sin(w) * sr]
    s.fill(half, "f9b233", press=.97, gap=7, r=7).fill(half, YELLOW, slope=20, press=.6, gap=12).line(half, "e8702a", 6, .9)
    for i in range(7):
        q = np.radians(192 + 26 * i)
        s.line([(sun + np.cos(q) * (sr + 20), horizon + np.sin(q) * (sr + 20)), (sun + np.cos(q) * (sr + 62), horizon + np.sin(q) * (sr + 62))], "f39a2c", 7, .85, 1.5)
    s.fill([(70, horizon + 4), (1530, horizon + 4), (1530, 1420), (70, 1420)], SEA, slope=-4, gap=21, r=9, press=.42, over=14)
    for i in range(24):                                     # waves
        x, y = s.r.uniform(100, 1440), s.r.uniform(1262, 1408)
        s.line([(x + 15 * j, y - 10 * np.sin(j * np.pi / 2) ** 2 * (1 if j % 4 < 2 else -.4)) for j in range(6)], "2f6fae", 4.5, .8, 1)
    for i in range(6):                                      # the sun in the water
        s.line([(sun - 74 + i * 9, horizon + 18 + i * 17), (sun + 74 - i * 9, horizon + 17 + i * 17)], "f9b233", 6, .74, 2)
    deck = lambda x: 1232 - (x - left[1]) * .060
    top = {left: 838, right: 944}
    # cables and hangers
    for a, b in ((left, right),):
        xs = np.linspace(a[1] - 20, b[0] + 15, 40)
        u = (xs - xs[0]) / (xs[-1] - xs[0])
        low = deck(905) - 30
        ys = top[a] + 34 + (top[b] + 26 - top[a] - 34) * u
        sag = (low - (top[a] + 34 + (top[b] + 26 - top[a] - 34) * .5)) * 4 * u * (1 - u)
        s.line(np.c_[xs, ys + sag], "6a4a3a", 6, .9, 1.5)
        for j in range(3, 38, 3):
            s.line([(xs[j], ys[j] + sag[j]), (xs[j], deck(xs[j]))], "6a4a3a", 3.2, .78, 1)
    s.line([(left[0] + 20, top[left] + 34), (74, 1040)], "6a4a3a", 6, .9).line([(right[1] - 8, top[right] + 26), (1530, 1070)], "6a4a3a", 5, .9)
    plank = [(74, deck(74) - 4), (1530, deck(1530) - 4), (1530, deck(1530) + 26), (74, deck(74) + 34)]
    s.fill(plank, "b98553", slope=-86, gap=12, r=7, press=.85).line(plank[:2], LINE, 5, .9).line(plank[2:], LINE, 5, .9)
    for (a, b), t, foot in ((left, top[left], 1410), (right, top[right], 1330)):      # the towers, each with its arch
        k = (b - a) / 198
        for x0, x1 in ((a, a + 60 * k), (b - 60 * k, b)):
            leg = [(x0, t + 40 * k), (x1, t + 40 * k), (x1 + 5, foot), (x0 - 5, foot)]
            s.fill(leg, STONE, gap=9, press=.84, slope=-70).line(leg, LINE, 4.5, .85, closed=True)
            for y in np.arange(t + 96 * k, foot - 20, 54 * k):
                s.line([(x0 + 4, y), (x1 - 4, y + 2)], LINE, 2.8, .6, 1)
        m, rr = (a + b) / 2, (b - a) / 2 - 60 * k
        w = np.radians(np.linspace(180, 360, 14))
        cap_ = [(a - 10 * k, t - 2), (b + 10 * k, t - 2), (b + 10 * k, t + 74 * k), (a - 10 * k, t + 74 * k)]
        s.fill(cap_, STONE, gap=9, press=.9, slope=-20).line(cap_, LINE, 5, .9, closed=True)
        s.line([(m + np.cos(q) * rr, t + 132 * k + np.sin(q) * rr * 1.1) for q in w], LINE, 5, .9)
    # me: small, alone, the kite up
    x = 540
    f = deck(x) - 3
    nh, nr, na = s.person(x, f, 128, RED, None, legs="4a4560", wide=.34)
    for i in range(7):
        w = np.radians(-196 + 212 * i / 6)
        s.ring(nh[0] + np.cos(w) * nr * .95, nh[1] + np.sin(w) * nr * .95, 5.5, colour="40281f", r=3.6, press=.95)
    s.dot(nh[0] - 6, nh[1] + 1, 2.6).dot(nh[0] + 6, nh[1] + 1, 2.6).line([(nh[0] - 5, nh[1] + 8), (nh[0] + 5, nh[1] + 8)], LINE, 2.2, .9, .3)
    s.line([na[0], (x - 24, f - 52)], RED, 6.5, .95, .6).line([na[1], (x + 26, f - 104)], RED, 6.5, .95, .6).dot(x + 27, f - 107, 6, SKIN)
    s.line([(x + 27, f - 108), (x + 52, f - 190), (x + 62, f - 236)], LINE, 2.4, .8, 1)
    s.kite(x + 66, f - 300, 60, [(x + 52, f - 226), (x + 88, f - 206), (x + 112, f - 228), (x + 146, f - 208), (x + 172, f - 232)], 8)

    # ---- the paper itself: a piece of the kite's blossom in one corner, and how it was folded
    a = s.a
    yy, xx = np.mgrid[0:H, 0:W].astype(F)
    for i in range(5):
        q = np.radians(200 + 72 * i)
        d = np.hypot(xx - (W - 6 + np.cos(q) * 78), yy - (H + 4 + np.sin(q) * 78)) - 52
        a *= 1 - np.clip(-d / 2.5, 0, 1)[..., None] * (1 - ink.rgb("e9a3b8"))
    for at, along in ((W * .335, 1), (W * .668, 1), (H * .512, 0)):
        d = (xx if along else yy) - at - 2.5 * np.sin((yy if along else xx) / 170)
        a *= (1 - .15 * np.exp(-(d / 3.0) ** 2) - .07 * np.exp(-np.maximum(d, 0) / 46) * (d > 0))[..., None]
        a += (.06 * np.exp(-((d + 5) / 4.0) ** 2))[..., None]
    a *= (.988 + .024 * s.grain)[..., None]
    return np.clip(a, 0, 1)


if __name__ == "__main__":
    ink.save(Path(__file__).resolve().parent / "Figures/Letter.png", draw())
