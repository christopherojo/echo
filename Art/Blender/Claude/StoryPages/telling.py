"""What all stages share: the register of panels, colours, lights that fly, and the crown's six pieces."""
import numpy as np

from book import Panel  # noqa: F401
from inkkit import F, bits, blur, grade, light, resize, rgb, sample, smooth  # noqa: F401

GOLD, VIOLET, TEAL, AMBER = "ffd27a", "b98cff", "7ff0e2", "ffb648"
BOOK = {}


def panel(stage, page=0):
    """Puts a panel into a stage's page; the order in the file is the order on the page."""
    def keep(make):
        pages = BOOK.setdefault(stage, [])
        while len(pages) <= page:
            pages.append([])
        pages[page].append((make.__name__, make))
        return make
    return keep


def tone(what, **how):
    """Grades a picture, a picture with alpha, or a cut (colours, alpha)."""
    if isinstance(what, tuple):
        return grade(what[0], **how), what[1]
    if what.shape[2] == 4:
        return np.dstack([grade(what[..., :3], **how), what[..., 3]])
    return grade(what, **how)


def out_of(x, y, k):
    """`come` for a layer that grows out of a point of the panel (x, y from the top left) from k of its size."""
    return (x - .5) * (1 - k), (.5 - y) * (1 - k), k


def arcs(w, h, start, ends, colour, width=.008, bend=.25, rest=1.14, strength=1., seed=0, tail=.0):
    """An add layer: lights that fly from one point to several, each with its trail. Points: shares of the finished panel, from the top left."""
    r = np.random.default_rng(seed)
    to = lambda p: np.array([((p[0] - .5) / rest + .5) * w, ((p[1] - .5) / rest + .5) * h])
    yy, xx = np.mgrid[0:h, 0:w].astype(F)
    a, white = np.zeros((h, w), F), np.zeros((h, w), F)
    o = to(start)
    for e in ends:
        turn = e[2] if len(e) > 2 else r.uniform(.5, 1.2) * (1 if e[0] < start[0] else -1)
        e = to(e)
        side = np.array([-(e - o)[1], (e - o)[0]]) * bend * turn
        for t in np.linspace(0, 1, 220):
            p = o + (e - o) * t + side * t * (1 - t) * 2
            s = width * w * (.25 + .75 * t) * (1.0 if t < .985 else 2.4)
            R = int(s * 5) + 2
            x0, x1, y0, y1 = max(0, int(p[0]) - R), min(w, int(p[0]) + R), max(0, int(p[1]) - R), min(h, int(p[1]) + R)
            if x1 <= x0 or y1 <= y0:
                continue
            d = ((xx[y0:y1, x0:x1] - p[0]) ** 2 + (yy[y0:y1, x0:x1] - p[1]) ** 2) / (s * s)
            f = tail + (1 - tail) * t ** 1.6
            a[y0:y1, x0:x1] = np.maximum(a[y0:y1, x0:x1], (np.exp(-d * .5) * .55 + np.exp(-d * 3) * .6) * f)
            white[y0:y1, x0:x1] = np.maximum(white[y0:y1, x0:x1], np.exp(-d * 3) * f)
    c = rgb(colour) + (1 - rgb(colour)) * np.clip(white, 0, 1)[..., None] * .8
    return np.dstack([c, np.clip(a * strength, 0, 1)])


# ---- the crown ------------------------------------------------------------------------------------------------------------
_MASTER = []


def _pieces():
    """
    The painted crown of 01 as six pieces, each on a canvas of the whole crown: its left half has three spikes, the right half
    is the same mirrored. The arch is bent so that both halves meet level, and the third spike is stood up.
    """
    if _MASTER:
        return _MASTER
    from cuts import get
    c, a = get("crown_half")
    k = 3.0                                                 # canvas pixels to one of the painting
    w2, h = int(186 * k), int(158 * k)                      # painting x 1214..1400, y 624..782
    yy, xx = np.mgrid[0:h, 0:w2].astype(F)
    x, y = 1214 + (xx + .5) / k, 624 + (yy + .5) / k
    y = y + 5.5 * np.clip((x - 1350) / 50, 0, 1) ** 2
    up = np.clip((716 - y) / 86, 0, 1.2) * smooth(x, 1326, 1342)
    x = x + 17 * up
    pic = np.dstack([sample(c, x, y), smooth(sample(a, x, y), .06, .6)])
    seams = [0, 1261.5, 1329.3, 1400]
    bend = 1.3 * np.sin(y * .34) + .5 * np.sin(y * .8)       # broken, not sawn
    for i in range(3):
        m = smooth(x + bend, seams[i] - .3, seams[i] + .3) if i else 1.0
        n = 1 - smooth(x + bend, seams[i + 1] - .3, seams[i + 1] + .3) if i < 2 else 1.0
        q = np.zeros((h, 2 * w2, 4), F)
        q[:, :w2, :3], q[:, :w2, 3] = pic[..., :3], pic[..., 3] * m * n
        _MASTER.append(q)
    _MASTER.extend([_MASTER[2][:, ::-1].copy(), _MASTER[1][:, ::-1].copy(), _MASTER[0][:, ::-1].copy()])
    return _MASTER


def crown(w, h, found, at=(.5, .5), wide=.8, only=False, gap=.012):
    """
    The crown in its six pieces, centred on `at`, `wide` of the layer. Found ones are gold, counted from the left; the others
    are dark places with a violet edge. only=True: just the next one, in gold. gap: how far the pieces stand apart (0 = whole).
    """
    from inkkit import over
    out = np.zeros((h, w, 4), F)
    pw = int(wide * w)
    for i, q in enumerate(_pieces()):
        if only and i != found:
            continue
        ph = int(pw * q.shape[0] / q.shape[1])
        p = resize(np.dstack([q[..., :3] * q[..., 3:], q[..., 3]]), pw, ph)
        a = np.clip(p[..., 3], 0, 1)
        col = np.clip(p[..., :3] / np.maximum(a, .02)[..., None], 0, 1)
        if i < found or only:
            col = grade(col, expose=1.0, sat=1.2, contrast=1.12)
        else:
            s = max(1.2, pw * .006)
            soft = blur(a, s)
            edge = np.clip(soft * (1 - soft) * 4, 0, 1) ** 1.5
            col = rgb("24163f") * (1 - edge[..., None]) + rgb("a98bea") * edge[..., None]
            a = np.clip(a * .6 + edge * .55, 0, 1)
        x0 = int(at[0] * w - pw / 2 + (i - 2.5) * gap * w)
        y0 = int(at[1] * h - ph / 2 + abs(i - 2.5) * gap * w * .25)
        a0, b0, a1, b1 = max(0, -x0), max(0, -y0), min(pw, w - x0), min(ph, h - y0)
        if a1 <= a0 or b1 <= b0:
            continue
        z = np.s_[y0 + b0:y0 + b1, x0 + a0:x0 + a1]
        al = a[b0:b1, a0:a1]
        rest = out[z][..., 3] * (1 - al)
        total = al + rest
        out[z] = np.dstack([(col[b0:b1, a0:a1] * al[..., None] + out[z][..., :3] * rest[..., None]) / np.maximum(total, 1e-4)[..., None], total])
    # Colour carried on under the soft edge, so that nothing dark shines through it.
    if out[..., 3].max() > 0:
        k = blur(out[..., 3], 3)[..., None]
        near = np.dstack([blur(out[..., j] * out[..., 3], 3) for j in range(3)]) / np.maximum(k, 1e-3)
        out[..., :3] = np.where(out[..., 3:] > .02, out[..., :3], np.clip(near, 0, 1))
    return out


def ring_panel(corners, found, name="ring"):
    """The small panel that counts: these pieces of the crown we have, and this one is next."""
    p = Panel(name, corners, view=(0, 0, 1), enter="cut", seconds=2.6, sound="Shard", ink=.009, dense=1.5)
    w, h = p.w, p.h
    y, x = np.mgrid[0:h, 0:w].astype(F)
    k = smooth(np.hypot((x / w - .5) * w / h, y / h - .5), 0, .85)[..., None]
    p.put(rgb("49308a") * (1 - k) + rgb("150c2b") * k)
    p.put(crown(w, h, found, wide=.70), come=(0, -.02, .97))
    gx = .5 + (found - 2.5) * (.70 / 6.3 + .012)
    p.put(light(w, h, "ffb84a", [(gx, .47, .24, .8)]), alpha=(0, .75), add=True)
    p.put(crown(w, h, found, only=True, wide=.70), come=(0, .12, 1.05), alpha=(0, 1))
    return p.put(bits(w, h, "ember", 14, "ffd27a", .012, 5 + found), come=(0, -.14, 1.0), alpha=(.2, 1), add=True)
