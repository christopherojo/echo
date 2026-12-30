"""
Pages, panels and layers in the game's own terms (page.json), and a preview that plays them.

A panel looks at one or more paintings through a `view`: the rectangle of the painting that the finished panel shows.
Every layer is written with a rim round that view (REST), and in the end all layers lie exactly where the painter put them.
Before that they come from a little to the side or nearer: that is the depth.
"""
import json
import os
from pathlib import Path

import numpy as np

from inkkit import F, HERE, bits, blur, crop, light, read, resize, rim, save, smooth, rgb, sample

PAPER, BONE = "141022", "e9dcc3"
OUT = Path(os.environ.get("ECHO_PAGES", HERE))      # where the finished pages go; somewhere else to try things out
PAGE = (1920, 1080)
WORN = (.95, .55, .20), (.20, .70, .85), (.80, .88, .25), (.95, .45, .66)     # CloakColours: what the players wear until they choose
CLOTH = .72         # how strongly the cloth takes the colour (StoryPagePlayer)
REST = 1.14         # scale of every layer when its panel has come to rest


class Panel:
    needs = lacks = 0       # who has to be there, and who away, for the layers that come now, where up to four may be (Panel.who)

    def __init__(self, name, corners, view=None, enter="fade", seconds=3., ink=.007, shake=0., sound="", rest=REST, big=2048, dense=1.3, asks=False):
        """corners: in a page of 1920 x 1080 from the top left, any turn. view: x, y (middle), width in the painting."""
        self.name, self.enter, self.seconds, self.ink, self.shake, self.sound, self.rest = name, enter, seconds, ink, shake, sound, rest
        self.asks = asks                                    # the page goes on only after somebody has pressed
        c = [(x / PAGE[0], 1 - y / PAGE[1]) for x, y in corners]
        area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(c, c[1:] + c[:1]))
        self.shape = c if area > 0 else c[::-1]
        xs, ys = [p[0] for p in c], [p[1] for p in c]
        self.box = min(xs), min(ys), max(xs), max(ys)
        w, h = (self.box[2] - self.box[0]) * PAGE[0], (self.box[3] - self.box[1]) * PAGE[1]
        k = min(dense, big / max(w, h))
        self.w, self.h = round(w * k), round(h * k)
        self.fine = k / 1.08                                # the ink was chosen for pictures of that density
        self.view = view
        self.layers = []

    # -- where the panel looks
    def rect(self, view=None):
        """The rectangle in the painting that a whole layer covers: the view and its rim."""
        x, y, w = view or self.view
        h = w * self.h / self.w
        return x - w * self.rest / 2, y - h * self.rest / 2, x + w * self.rest / 2, y + h * self.rest / 2

    def shows(self, view=None):
        x, y, w = view or self.view
        h = w * self.h / self.w
        return tuple(round(v) for v in (x - w / 2, y - h / 2, x + w / 2, y + h / 2))

    def at(self, x, y, view=None):
        """Where a point of the painting lies in a layer, as shares from the top left."""
        r = self.rect(view)
        return (x - r[0]) / (r[2] - r[0]), (y - r[1]) / (r[3] - r[1])

    def look(self, a, view=None, sharp=1.):
        return crop(a, self.rect(view), self.w, self.h, sharp)

    def look_cut(self, pair, view=None, sharp=1.):
        c, a = pair
        r = self.rect(view)
        return np.dstack([crop(c, r, self.w, self.h, sharp), smooth(crop(a, r, self.w, self.h), .06, .94)])

    # -- layers: a = picture in the panel's own size, with or without alpha
    def put(self, a, come=(0, 0, 1.), add=False, alpha=(1, 1), end=(0, 0, 1.), when=None, drawn=False, dye=0, only=0):
        """
        come: where the layer starts (x, y as shares of the panel, right and up; scale against its rest). end: the same for the end.
        when: it comes from this to that share of the panel's seconds; drawn: along the panel's longer side, as with a brush.
        dye: 1 to 4, the game gives it the colour that player wears.
        only: who has to be there for it. 0 nobody, 1 the first, 2 the second, 3 both, 4 the first alone, 5 the second alone.
        """
        # A light that starts so small or so far aside that its own edge is in sight ends softly before it.
        if add and max(abs(come[0]), abs(come[1])) > self.rest * come[2] / 2 - .5:
            a = rim(a, .14)
        self.layers.append(dict(a=a, come=come, end=end, add=add, alpha=alpha, when=when, drawn=drawn, dye=dye, only=only, needs=self.needs, lacks=self.lacks))
        return self

    def who(self, needs=0, lacks=0):
        """The layers that come now are only there if all of `needs` are and none of `lacks`; sums of 1 the first figure, 2 the second, 4 the third, 8 the fourth."""
        self.needs, self.lacks = needs, lacks
        return self

    def write(self, folder):
        out = []
        for i, l in enumerate(self.layers):
            a = l["a"]
            file = f"{self.name}_{chr(97 + i)}.png"
            if a.shape[2] == 4 and not l["add"] and a[..., 3].min() > .999:
                a = a[..., :3]
            if a.shape[2] == 4:
                a = a.copy()
                a[a[..., 3] < 1 / 400] = 0
            save(folder / file, a)
            frm = [round(l["come"][0], 4), round(l["come"][1], 4), round(self.rest * l["come"][2], 4)]
            to = [round(l["end"][0], 4), round(l["end"][1], 4), round(self.rest * l["end"][2], 4)]
            self.check(file, a, l["add"], frm, to)
            out.append({"file": file, "from": frm, "to": to, "blend": "add" if l["add"] else "normal", "alpha": list(l["alpha"])})
            if l["when"]:
                out[-1].update(when=list(l["when"]), drawn=l["drawn"])
            if l["dye"]:
                out[-1]["dye"] = l["dye"]
            if l["only"]:
                out[-1]["only"] = l["only"]
            for k in ("needs", "lacks"):
                if l[k]:
                    out[-1][k] = l[k]
        more = {"asks": True} if self.asks else {}
        return {**more, "name": self.name, "shape": [[round(x, 4), round(y, 4)] for x, y in self.shape], "enter": self.enter, "seconds": self.seconds,
                "ink": self.ink, "layers": out, "shake": self.shake, "sound": self.sound}

    def check(self, file, a, glow, frm, to):
        """No layer may show its own edge, also not when it drifts on by a third of its way."""
        if glow:
            return
        rim = 1. if a.shape[2] == 3 else max(a[0, :, 3].max(), a[-1, :, 3].max(), a[:, 0, 3].max(), a[:, -1, 3].max())
        if rim < .02:
            return
        for t in (0, 1, 1.33):
            x, y, s = (f + (g - f) * t for f, g in zip(frm, to))
            spare = (s - 1) / 2 - max(abs(x), abs(y))
            if spare < 0:
                side = [a[0, :, 3].max(), a[-1, :, 3].max(), a[:, 0, 3].max(), a[:, -1, 3].max()] if a.shape[2] == 4 else [1] * 4
                need = [(s - 1) / 2 + y, (s - 1) / 2 - y, (s - 1) / 2 - x, (s - 1) / 2 + x]     # top, bottom, left, right
                need = [(s - 1) / 2 - y * -1, (s - 1) / 2 - y, (s - 1) / 2 - x, (s - 1) / 2 + x]
                if any(k > .02 and n < -1e-4 for k, n in zip(side, need)):
                    print(f"   EDGE {self.name}/{file} at {t}: x {x:.3f} y {y:.3f} s {s:.3f}")


# ---- the preview ----------------------------------------------------------------------------------------------------------
def shown(only, first=True, second=True):
    """As StoryPageConfig.Layer.Shown: whether a layer is there, by who of you two is."""
    return (True, first, second, first and second, first and not second, second and not first)[only]


def asked(layer, there):
    """As StoryPageConfig.Layer.IsFor, for pictures of up to four. there: for each figure whether it is there."""
    are = sum(1 << i for i, yes in enumerate(there) if yes)
    return are & layer.get("needs", 0) == layer.get("needs", 0) and not are & layer.get("lacks", 0)


def ease(t):
    t = min(max(t, 0), 1)
    return 1 - (1 - t) ** 2.2


class Player:
    """Plays a page as the contract says. Panels come one after the other, each when the one before has played."""
    ENTER = .38
    THERE = True, True

    def __init__(self, stage, width=1280):
        self.folder = OUT / stage
        self.data = json.loads((self.folder / "page.json").read_text(encoding="utf-8"))
        self.W, self.H = width, round(width * 9 / 16)
        self.cache = {}

    def layer(self, file, w, h):
        if file not in self.cache:
            a = read(self.folder / file)
            if a.shape[2] == 3:
                a = np.dstack([a, np.ones(a.shape[:2], F)])
            k = min(1, 1.2 * w / a.shape[1])
            if k < .95:
                a[..., :3] *= a[..., 3:]
                a = resize(a, max(2, round(a.shape[1] * k)), max(2, round(a.shape[0] * k)), "triangle")
                a[..., :3] /= np.maximum(a[..., 3:], 1e-4)
            self.cache[file] = a
        return self.cache[file]

    def length(self, page):
        return sum(p["seconds"] for p in self.data["pages"][page]["panels"])

    def frame(self, page, time):
        W, H = self.W, self.H
        paper = rgb(self.data["paper"])
        out = np.zeros((H, W, 3), F) + paper
        start = 0
        for p in self.data["pages"][page]["panels"]:
            t = time - start
            start += p["seconds"]
            if t < 0:
                break
            self.panel(out, p, t, paper)
        return out

    def panel(self, out, p, t, paper):
        W, H = self.W, self.H
        c = [(x * W, (1 - y) * H) for x, y in p["shape"]]
        slide = 1 - ease(t / self.ENTER)
        ox, oy = {"left": (-1, 0), "right": (1, 0), "up": (0, -1), "down": (0, 1)}.get(p["enter"], (0, 0))
        ox, oy = ox * slide * W * .5, oy * slide * H * .6
        c = [(x + ox, y + oy) for x, y in c]
        X0, Y0, X1, Y1 = min(q[0] for q in c), min(q[1] for q in c), max(q[0] for q in c), max(q[1] for q in c)
        ix0, iy0, ix1, iy1 = max(0, int(X0)), max(0, int(Y0)), min(W, int(np.ceil(X1))), min(H, int(np.ceil(Y1)))
        if ix1 <= ix0 or iy1 <= iy0:
            return
        yy, xx = np.mgrid[iy0:iy1, ix0:ix1].astype(F) + .5
        d = np.full(xx.shape, 1e6, F)
        n = len(c)
        turn = sum(c[i][0] * c[(i + 1) % n][1] - c[(i + 1) % n][0] * c[i][1] for i in range(n))
        for i in range(n):
            (ax, ay), (bx, by) = c[i], c[(i + 1) % n]
            l = np.hypot(bx - ax, by - ay)
            e = ((bx - ax) * (yy - ay) - (by - ay) * (xx - ax)) / l * (1 if turn > 0 else -1)
            wob = .7 * np.sin(((xx - ax) * (bx - ax) + (yy - ay) * (by - ay)) / l * .021 + i * 2.1) * H / 720
            d = np.minimum(d, e + wob * (p["ink"] > 0))
        pic = np.zeros(xx.shape + (3,), F)
        k = ease(t / p["seconds"]) + max(0, t - p["seconds"]) * .01
        bw, bh = X1 - X0, Y1 - Y0
        for l in p["layers"]:
            if not shown(l.get("only", 0), *self.THERE[:2]) or not asked(l, self.THERE):
                continue
            a = self.layer(l["file"], bw, bh)
            x, y, s = (f + (g - f) * k for f, g in zip(l["from"], l["to"]))
            al = l["alpha"][0] + (l["alpha"][1] - l["alpha"][0]) * min(k, 1)
            if l.get("when"):
                a0, a1 = l["when"]
                come = min(max((t / p["seconds"] - a0) / (a1 - a0), 0), 1)
                if come <= 0:
                    continue
                if l.get("drawn"):
                    along = (xx - X0) / bw if bw > bh else (yy - Y0) / bh
                    al = al * np.clip((come * 1.1 - along) / .1, 0, 1)[..., None]
                else:
                    al = al * come * come * (3 - 2 * come)
            cover = max(bw / a.shape[1], bh / a.shape[0]) * s
            u = (xx - (X0 + X1) / 2 - x * bw) / cover + a.shape[1] / 2 - .5
            v = (yy - (Y0 + Y1) / 2 + y * bh) / cover + a.shape[0] / 2 - .5
            q = sample(a, u, v)
            if l.get("dye"):
                worn = np.array(WORN[l["dye"] - 1], F)
                q = np.dstack([q[..., :3] * (worn if l["blend"] == "add" else 1 + (worn - 1) * CLOTH), q[..., 3:]])
            m = q[..., 3:] * al * ((u > -1) & (u < a.shape[1]) & (v > -1) & (v < a.shape[0]))[..., None]
            pic = np.clip(pic + q[..., :3] * m, 0, 1) if l["blend"] == "add" else pic * (1 - m) + q[..., :3] * m
        ink = p["ink"] * H
        if ink > 0:
            line = max(1.1, H * .0021)
            pic = np.where((d < ink + line)[..., None], pic * .1 + rgb(BONE) * .9, pic)
            pic = pic + (paper - pic) * np.clip(ink - d + .5, 0, 1)[..., None]
        show = np.clip(d + .5, 0, 1)
        if p["enter"] == "fade":
            show = show * (1 - slide)
        if p["enter"] == "ink":
            along, reach = ((xx - X0) / bw, .12) if bw > bh else ((yy - Y0) / bh, .12)
            show = show * np.clip(((1 - slide) * (1 + reach) - along) / reach, 0, 1)
        if p["enter"] == "cut" and t < .04:
            pic = np.ones_like(pic)
        part = np.s_[iy0:iy1, ix0:ix1]
        out[part] = out[part] * (1 - show[..., None]) + pic * show[..., None]


def strip(stage, page, path, moments=6, width=640):
    """Six moments of a page in one picture, three across."""
    p = Player(stage, width)
    panels = p.data["pages"][page]["panels"]
    total = p.length(page)
    times, t = [], 0
    if moments == 6 and len(panels) == 6:
        for q in panels:
            times.append(t + q["seconds"] * .45)
            t += q["seconds"]
    else:
        times = [total * (i + .6) / moments for i in range(moments)]
    pics = [p.frame(page, x) for x in times]
    H, W = pics[0].shape[:2]
    out = np.ones(((H + 8) * -(-moments // 3), (W + 8) * 3, 3), F) * .5
    for i, a in enumerate(pics):
        r, c = divmod(i, 3)
        out[r * (H + 8):r * (H + 8) + H, c * (W + 8):c * (W + 8) + W] = a
    save(path, out)


def finished(stage, page, path, width=1280):
    p = Player(stage, width)
    save(path, p.frame(page, p.length(page) + .5))
