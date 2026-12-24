"""
Tools for Echo's story pages: load a painting, cut a figure out of it, fill the hole behind it, enlarge a crop without mush,
grade it, make light and drifting bits, write straight-alpha PNGs.

Runs with Blender's own Python (numpy and OpenImageIO are in it, nothing has to be installed):
  "C:/Program Files/Blender Foundation/Blender 4.2/4.2/python/bin/python.exe" pages.py Awakening
"""
import hashlib
import struct
import zlib
from functools import lru_cache
import tempfile
from pathlib import Path

import numpy as np
import OpenImageIO as oiio

HERE = Path(__file__).resolve().parent
DOCS = HERE.parents[3] / "docs"
CACHE = Path(tempfile.gettempdir()) / "echo-story-pages"
F = np.float32


# ---- files --------------------------------------------------------------------------------------------------------------
def where(name):
    """'03' a splash painting, 'm20' a menu painting, 'ev' the evacuation, or a path below docs."""
    if name == "ev":
        return DOCS / "gameplay/greenwood/story/06-evacuation.png"
    if "/" in name:
        return DOCS / name
    if name[0] == "m":
        return next((DOCS / "gameplay/menus").glob(name[1:] + "-*.png"))
    return next((DOCS / "splashart").glob(name + "-*.png"))


@lru_cache(None)
def paint(name):
    a = oiio.ImageBuf(str(where(name))).get_pixels(oiio.FLOAT)[..., :3].astype(F)
    a.flags.writeable = False
    return a


def _chunk(tag, data):
    return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))


def save(path, a):
    """8-bit sRGB PNG, straight alpha, written here so that nobody multiplies the colours by the alpha."""
    a = np.asarray(a)
    a = (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)
    h, w, c = a.shape
    up = np.vstack([np.zeros((1, w, c), np.uint8), a[:-1]]).astype(np.int16)
    left = np.concatenate([np.zeros((h, 1, c), np.uint8), a[:, :-1]], 1).astype(np.int16)
    corner = np.vstack([np.zeros((1, w, c), np.int16), left[:-1]])
    p = left + up - corner
    pa, pb, pc = abs(p - left), abs(p - up), abs(p - corner)
    guess = np.where((pa <= pb) & (pa <= pc), left, np.where(pb <= pc, up, corner))
    rows = (a.astype(np.int16) - guess).astype(np.uint8).reshape(h, -1)
    raw = np.concatenate([np.full((h, 1), 4, np.uint8), rows], 1).tobytes()
    Path(path).parent.mkdir(parents=True, exist_ok=True)
    Path(path).write_bytes(b"\x89PNG\r\n\x1a\n" + _chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6 if c == 4 else 2, 0, 0, 0))
                           + _chunk(b"sRGB", b"\0") + _chunk(b"IDAT", zlib.compress(raw, 7)) + _chunk(b"IEND", b""))


def read(path):
    conf = oiio.ImageSpec()
    conf.attribute("oiio:UnassociatedAlpha", 1)
    f = oiio.ImageInput.open(str(path), conf)
    a = f.read_image(oiio.FLOAT).astype(F)
    f.close()
    return a


# ---- filters --------------------------------------------------------------------------------------------------------------
def three(a):
    return a if a.ndim == 3 else a[..., None]


def resize(a, w, h, kind="lanczos3"):
    flat = a.ndim == 2
    a = np.ascontiguousarray(three(a).astype(F))
    b = oiio.ImageBuf(oiio.ImageSpec(a.shape[1], a.shape[0], a.shape[2], oiio.FLOAT))
    b.set_pixels(oiio.ROI(), a)
    r = oiio.ImageBufAlgo.resize(b, kind, 0, oiio.ROI(0, int(w), 0, int(h), 0, 1, 0, a.shape[2])).get_pixels(oiio.FLOAT)
    r = r.reshape(int(h), int(w), a.shape[2])
    return r[..., 0] if flat else r


def box(a, r):
    """Mean over a square of 2r+1, edges clamped."""
    r = int(r)
    if r < 1:
        return a
    for axis in (0, 1):
        pad = [(0, 0)] * a.ndim
        pad[axis] = (r + 1, r)
        c = np.cumsum(np.pad(a, pad, mode="edge").astype(np.float64), axis)
        n = a.shape[axis]
        a = ((np.take(c, np.arange(2 * r + 1, 2 * r + 1 + n), axis) - np.take(c, np.arange(n), axis)) / (2 * r + 1)).astype(F)
    return a


def blur(a, sigma):
    if sigma <= .3:
        return a
    r = max(1, round((sigma * sigma * 12 / 3 + 1) ** .5 / 2 - .5 + .25))
    for _ in range(3):
        a = box(a, r)
    return a


def grow(m, r):
    """A mask made larger by about r pixels (smaller with a negative r), round corners, soft edge."""
    s = abs(r) / 1.2
    b = blur(m.astype(F), s)
    return np.clip((b - .12) / .12, 0, 1) if r > 0 else np.clip((b - .76) / .12, 0, 1)


def smooth(x, a=0., b=1.):
    x = np.clip((x - a) / (b - a), 0, 1)
    return x * x * (3 - 2 * x)


def fill(rgb, keep):
    """Carries the kept colours into the hole, coarse to fine, and evens them out like a stretched skin."""
    keep = np.clip(keep, 0, 1).astype(F)
    levels = []
    a, w = rgb * keep[..., None], keep
    while min(w.shape) > 2:
        levels.append((a, w))
        h, l = (w.shape[0] + 1) // 2, (w.shape[1] + 1) // 2
        q = np.pad(np.dstack([a, w]), ((0, h * 2 - w.shape[0]), (0, l * 2 - w.shape[1]), (0, 0)), mode="edge")
        q = q.reshape(h, 2, l, 2, 4).mean((1, 3))
        # A little colour counts as much as a lot: a cell on the rim keeps the rim's own colour.
        k = np.clip(q[..., 3:] * 4, 0, 1) / np.maximum(q[..., 3:], 1e-4)
        a, w = q[..., :3] * k, q[..., 3] * k[..., 0]
    out = a / np.maximum(w, 1e-4)[..., None]
    for a, w in reversed(levels):
        up = resize(out, w.shape[1], w.shape[0], "triangle")
        k = np.clip(w, 0, 1)[..., None]
        out = a + up * (1 - k)
        ys, xs = np.where(w < .99)
        if len(ys) and len(ys) < 400000:
            y0, y1, x0, x1 = max(0, ys.min() - 1), ys.max() + 2, max(0, xs.min() - 1), xs.max() + 2
            part, kk, aa = out[y0:y1, x0:x1], k[y0:y1, x0:x1], a[y0:y1, x0:x1]
            for _ in range(24):
                p = np.pad(part, ((1, 1), (1, 1), (0, 0)), mode="edge")
                part = aa + (p[:-2, 1:-1] + p[2:, 1:-1] + p[1:-1, :-2] + p[1:-1, 2:]) * .25 * (1 - kk)
            out[y0:y1, x0:x1] = part
    return np.clip(out, 0, 1)


def patched(img, hole, avoid=None, passes=5, scales=4, r=3, seed=3):
    """
    Fills a hole with pieces of the same painting that fit the rim (PatchMatch), so that a field stays a field.
    hole, avoid: 0 to 1; no piece is taken from `avoid`. Worked out at half size, then copied over at full size.
    """
    rng = np.random.default_rng(seed)
    H, W = hole.shape
    full = fill(img, 1 - hole)
    ys, xs = np.where(hole > .01)
    m = 260
    Y0, Y1, X0, X1 = max(0, ys.min() - m), min(H, ys.max() + m), max(0, xs.min() - m), min(W, xs.max() + m)
    Y0, X0 = Y0 // 2 * 2, X0 // 2 * 2
    pic, hol = full[Y0:Y1, X0:X1], hole[Y0:Y1, X0:X1]
    bad = hol if avoid is None else np.maximum(hol, avoid[Y0:Y1, X0:X1])
    off = None
    o = np.stack(np.meshgrid(np.arange(-r, r + 1), np.arange(-r, r + 1), indexing="ij"), -1).reshape(-1, 2)
    for level in range(scales, 0, -1):
        k = 2 ** level
        h, w = pic.shape[0] // k, pic.shape[1] // k
        if min(h, w) < 4 * r:
            continue
        a = resize(pic, w, h, "box")
        hm, bm = resize(hol, w, h, "box") > .02, resize(bad, w, h, "box") > .02
        grown = box(hm.astype(F), r) > 1e-4
        ty, tx = np.where(grown[r:h - r, r:w - r])
        ty, tx = ty + r, tx + r
        good = box(bm.astype(F), r) < 1e-4
        good[:r], good[-r:], good[:, :r], good[:, -r:] = False, False, False, False
        gy, gx = np.where(good)
        if not len(gy) or not len(ty):
            continue
        index = np.full((h, w), -1)
        index[ty, tx] = np.arange(len(ty))
        pick = rng.integers(len(gy), size=len(ty))
        sy, sx = gy[pick], gx[pick]
        if off is not None:
            py, px = np.clip(ty // 2, 0, off.shape[0] - 1), np.clip(tx // 2, 0, off.shape[1] - 1)
            cy, cx = off[py, px, 0] * 2 + ty % 2 + 0, off[py, px, 1] * 2 + tx % 2
            ok = (off[py, px, 0] >= 0) & (cy < h) & (cx < w)
            ok[ok] = good[cy[ok], cx[ok]]
            sy, sx = np.where(ok, cy, sy), np.where(ok, cx, sx)
            fy, fx = np.where(hm)
            near = np.zeros((h, w, 2), int)
            near[ty, tx] = np.stack([sy, sx], 1)
            a[fy, fx] = a[near[fy, fx, 0], near[fy, fx, 1]]
        weight = np.where(hm, .45, 1.).astype(F)
        for turn in range(passes if level > 1 else 2):
            T = a[ty[:, None] + o[:, 0], tx[:, None] + o[:, 1]]
            Tw = weight[ty[:, None] + o[:, 0], tx[:, None] + o[:, 1]]

            def cost(y, x):
                return (((T - a[y[:, None] + o[:, 0], x[:, None] + o[:, 1]]) ** 2).sum(-1) * Tw).sum(-1)
            best = cost(sy, sx)
            for sweep in range(3 if level > 1 else 2):
                for dy, dx in ((0, 1), (1, 0), (0, -1), (-1, 0)):
                    n = index[np.clip(ty - dy, 0, h - 1), np.clip(tx - dx, 0, w - 1)]
                    cy, cx = np.where(n >= 0, sy[n] + dy, sy), np.where(n >= 0, sx[n] + dx, sx)
                    ok = (cy >= 0) & (cy < h) & (cx >= 0) & (cx < w)
                    ok[ok] = good[cy[ok], cx[ok]]
                    cy, cx = np.where(ok, cy, sy), np.where(ok, cx, sx)
                    c = cost(cy, cx)
                    win = c < best
                    sy, sx, best = np.where(win, cy, sy), np.where(win, cx, sx), np.where(win, c, best)
                reach = max(h, w)
                while reach > 1:
                    cy = np.clip(sy + rng.integers(-reach, reach + 1, len(sy)), 0, h - 1)
                    cx = np.clip(sx + rng.integers(-reach, reach + 1, len(sx)), 0, w - 1)
                    ok = good[cy, cx]
                    cy, cx = np.where(ok, cy, sy), np.where(ok, cx, sx)
                    c = cost(cy, cx)
                    win = c < best
                    sy, sx, best = np.where(win, cy, sy), np.where(win, cx, sx), np.where(win, c, best)
                    reach //= 3
            acc, sumw = np.zeros((h, w, 3), np.float64), np.zeros((h, w), np.float64)
            ww = np.exp(-best / (np.median(best) + 1e-5))[:, None] + .02
            for q in range(len(o)):
                yy, xx = ty + o[q, 0], tx + o[q, 1]
                np.add.at(sumw, (yy, xx), ww[:, 0])
                np.add.at(acc, (yy, xx), a[sy + o[q, 0], sx + o[q, 1]] * ww)
            mix = acc / np.maximum(sumw, 1e-6)[..., None]
            a = np.where(hm[..., None], mix, a).astype(F)
        off = np.full((h, w, 2), -1)
        off[ty, tx] = np.stack([sy, sx], 1)
    # At full size: every pixel comes from the place its patch was found.
    hh, ww_ = pic.shape[:2]
    yy, xx = np.mgrid[0:hh, 0:ww_]
    cy, cx = np.clip(yy // 2, 0, off.shape[0] - 1), np.clip(xx // 2, 0, off.shape[1] - 1)
    votes, total = np.zeros_like(pic), np.zeros((hh, ww_, 1), F)
    for dy, dx in ((0, 0), (1, 1), (1, -1), (-1, 1), (-1, -1)):
        qy, qx = np.clip(cy + dy, 0, off.shape[0] - 1), np.clip(cx + dx, 0, off.shape[1] - 1)
        fy, fx = off[qy, qx, 0], off[qy, qx, 1]
        ok = fy >= 0
        Yq, Xq = np.clip((fy - dy) * 2 + yy % 2, 0, hh - 1), np.clip((fx - dx) * 2 + xx % 2, 0, ww_ - 1)
        g = (ok * (1. if dy == 0 else .45)).astype(F)[..., None]
        votes, total = votes + pic[Yq, Xq] * g, total + g
    new = np.where(total > 0, votes / np.maximum(total, 1e-5), pic)
    k = smooth(blur(hol, 2), .1, .8)[..., None]
    out = full.copy()
    out[Y0:Y1, X0:X1] = pic * (1 - k) + new * k
    return np.clip(out, 0, 1)


def polygon(points, shape, over=4):
    """A polygon's coverage, 0 to 1, over^2 samples a pixel."""
    p = np.asarray(points, float)
    h, w = shape
    y0, y1 = int(max(0, np.floor(p[:, 1].min()))), int(min(h, np.ceil(p[:, 1].max()) + 1))
    m = np.zeros((h, w), F)
    xs = (np.arange(w * over) + .5) / over
    for y in range(y0, y1):
        row = np.zeros(w * over, F)
        for s in range(over):
            v = y + (s + .5) / over
            a, b = p, np.roll(p, -1, 0)
            hit = (a[:, 1] <= v) != (b[:, 1] <= v)
            x = np.sort(a[hit, 0] + (v - a[hit, 1]) * (b[hit, 0] - a[hit, 0]) / (b[hit, 1] - a[hit, 1]))
            for q in range(0, len(x) - 1, 2):
                row[np.searchsorted(xs, x[q]):np.searchsorted(xs, x[q + 1])] += 1
        m[y] = row.reshape(w, over).mean(1) / over
    return m


def rounded(points, turns=2):
    """Cuts the corners of a polygon: a few clicks become a curve."""
    p = np.asarray(points, float)
    for _ in range(turns):
        q = np.roll(p, -1, 0)
        p = np.stack([p * .78 + q * .22, p * .22 + q * .78], 1).reshape(-1, 2)
    return p


# ---- cutting out ----------------------------------------------------------------------------------------------------------
def _geodesic(seed, img, rounds):
    d = np.where(seed, 0, 1e6).astype(F)
    steps = [(0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (1, -1), (-1, 1), (-1, -1)]
    costs = []
    for dy, dx in steps:
        other = np.roll(img, (dy, dx), (0, 1))
        costs.append((np.abs(img - other).sum(-1) + .012) * (1.41 if dx and dy else 1))
    for _ in range(rounds):
        for (dy, dx), c in zip(steps, costs):
            n = np.roll(d, (dy, dx), (0, 1)) + c
            if dy == 1: n[0] = 1e6
            if dy == -1: n[-1] = 1e6
            if dx == 1: n[:, 0] = 1e6
            if dx == -1: n[:, -1] = 1e6
            d = np.minimum(d, n)
    return d


def _guided(guide, p, r, eps):
    m = lambda x: box(x, r)
    mi, mp = m(guide), m(p)
    cov = m(guide * p[..., None]) - mi * mp[..., None]
    S = np.empty(p.shape + (3, 3), F)
    for i in range(3):
        for j in range(3):
            S[..., i, j] = m(guide[..., i] * guide[..., j]) - mi[..., i] * mi[..., j] + (eps if i == j else 0)
    a = np.linalg.solve(S, cov[..., None])[..., 0]
    b = mp - (a * mi).sum(-1)
    return (m(a) * guide).sum(-1) + m(b)


def cut(name, *polys, band=9, holes=(), snap=True, soft=.8, loose=()):
    """
    A figure cut out of a painting: (colours carried on past the edge, alpha), both as large as the painting.
    polys: rough outlines in the painting's pixels; band: how far the true edge may lie from them; loose: outlines taken as drawn.
    """
    img = paint(name)
    key = hashlib.md5(repr((name, polys, band, holes, snap, soft, loose, 5)).encode()).hexdigest()[:16]
    path = CACHE / f"{name.replace('/', '_')}_{key}.npz"
    if path.exists():
        z = np.load(path)
        return z["rgb"].astype(F) / 255, z["a"].astype(F) / 255
    h, w = img.shape[:2]
    m = np.zeros((h, w), F)
    for p in polys:
        m = np.maximum(m, polygon(p, (h, w)))
    for p in holes:
        m = np.minimum(m, 1 - polygon(p, (h, w)))
    if snap:
        inside, outside = grow(m, -band) > .99, grow(m, band) < .01
        ys, xs = np.where(~outside)
        y0, y1, x0, x1 = max(0, ys.min() - 20), min(h, ys.max() + 21), max(0, xs.min() - 20), min(w, xs.max() + 21)
        box_ = np.s_[y0:y1, x0:x1]
        I, fg, bg = blur(img[box_], .6), inside[box_], outside[box_]
        # A painting's own rim counts as the figure's or not, whichever is nearer.
        near, far = _geodesic(fg, I, band * 5), _geodesic(bg, I, band * 5)
        geo = far / (near + far + 1e-6)
        s = band * 1.6
        like = []
        for k in (fg, bg):
            k = k.astype(F)
            n = blur(k, s) + 1e-5
            mean = blur(I * k[..., None], s) / n[..., None]
            var = blur(I * I * k[..., None], s) / n[..., None] - mean ** 2 + .004
            like.append(((I - mean) ** 2 / var + np.log(var)).sum(-1))
        colour = 1 / (1 + np.exp(np.clip((like[0] - like[1]) * .5, -20, 20)))
        p = geo * .62 + colour * .38
        p[fg], p[bg] = 1, 0
        p = smooth(_guided(I, p.astype(F), 4, 2e-3), .36, .64)
        p[fg], p[bg] = np.maximum(p[fg], .98), 0
        a = np.zeros((h, w), F)
        a[box_] = p
    else:
        a = m
    for p in loose:
        a = np.maximum(a, polygon(p, (h, w)))
    a = np.clip(blur(a, soft), 0, 1)
    rgb = fill(img, smooth(a, .9, 1))
    path.parent.mkdir(parents=True, exist_ok=True)
    np.savez_compressed(path, rgb=(rgb * 255 + .5).astype(np.uint8), a=(a * 255 + .5).astype(np.uint8))
    return rgb, a


def behind(name, *alphas, reach=7, soften=0., patch=False, avoid=None, extra=None, deep=90):
    """
    The painting without the figures: the holes take the colours round them, or pieces of the painting (patch=True).
    Behind a figure only a rim `deep` pixels wide is patched, more never shows. `extra` is removed altogether.
    """
    img = paint(name)
    m = np.zeros(img.shape[:2], F) if extra is None else extra.copy()
    for a in alphas:
        m = np.maximum(m, a)
    hole = np.clip(grow(m, reach), 0, 1)
    if patch:
        whole = hole
        if deep and alphas:
            core = grow(hole, -deep) if extra is None else np.minimum(grow(hole, -deep), 1 - grow(extra, reach))
            whole, hole = hole, np.where(core > .5, 0, hole).astype(F)
        key = hashlib.md5(hole.tobytes() + repr((name, 8)).encode() + (b"" if avoid is None else avoid.tobytes())).hexdigest()[:16]
        path = CACHE / f"behind_{name.replace('/', '_')}_{key}.npz"
        if path.exists():
            out = np.load(path)["rgb"].astype(F) / 255
        else:
            base = fill(img, 1 - whole) if whole is not hole else img
            out = patched(base, hole, np.maximum(whole, avoid) if avoid is not None else whole)
            path.parent.mkdir(parents=True, exist_ok=True)
            np.savez_compressed(path, rgb=(out * 255 + .5).astype(np.uint8))
    else:
        out = fill(img, 1 - hole)
    return blur(out, soften) if soften else out


# ---- enlarging ----------------------------------------------------------------------------------------------------------------
def sample(a, x, y):
    h, w = a.shape[:2]
    x, y = np.clip(x, 0, w - 1.001), np.clip(y, 0, h - 1.001)
    xi, yi = x.astype(np.int32), y.astype(np.int32)
    fx, fy = (x - xi).astype(F), (y - yi).astype(F)
    if a.ndim == 3:
        fx, fy = fx[..., None], fy[..., None]
    return (a[yi, xi] * (1 - fx) + a[yi, xi + 1] * fx) * (1 - fy) + (a[yi + 1, xi] * (1 - fx) + a[yi + 1, xi + 1] * fx) * fy


def crisp(a, zoom, amount=1.):
    """Draws the soft edges of an enlarged painting together again, then a little sharpening."""
    if zoom > 1.15 and amount > 0:
        g = a.mean(-1) if a.ndim == 3 else a
        e = blur(g, .5)
        gy, gx = np.gradient(e)
        mag = np.hypot(gx, gy)
        m = blur(mag, .6 * zoom)
        my, mx = np.gradient(m)
        n = np.hypot(mx, my) + 1e-3 * .5
        push = np.clip(m * 14, 0, 1) * .55 * (zoom - .6) * amount
        yy, xx = np.mgrid[0:g.shape[0], 0:g.shape[1]].astype(F)
        a = sample(a, xx - mx / n * push, yy - my / n * push)
    s = .7 * max(1, zoom)
    return np.clip(a + (a - blur(a, s)) * .35 * amount, 0, 1)


def crop(a, rect, w, h, sharp=1.):
    """rect = x0, y0, x1, y1 in the painting (may stick out a little: the edge is carried on)."""
    x0, y0, x1, y1 = rect
    flat = a.ndim == 2
    a = three(a)
    H, W = a.shape[:2]
    zoom = w / (x1 - x0)
    if zoom > 1:
        # Enlarge the neighbourhood by whole steps with a good filter, then take the exact place out of it.
        px0, py0, px1, py1 = int(np.floor(x0)) - 4, int(np.floor(y0)) - 4, int(np.ceil(x1)) + 4, int(np.ceil(y1)) + 4
        ix, iy = np.clip(np.arange(px0, px1), 0, W - 1), np.clip(np.arange(py0, py1), 0, H - 1)
        b = a[iy][:, ix]
        k = zoom
        bw, bh = round(b.shape[1] * k), round(b.shape[0] * k)
        b = resize(b, bw, bh)
        if a.shape[2] == 3:
            b = crisp(b, zoom, sharp)
        yy, xx = np.mgrid[0:h, 0:w].astype(F)
        out = sample(b, (x0 + (xx + .5) * (x1 - x0) / w - px0) * bw / (px1 - px0) - .5, (y0 + (yy + .5) * (y1 - y0) / h - py0) * bh / (py1 - py0) - .5)
    else:
        ix = np.clip(np.arange(int(round(x0)), int(round(x1))), 0, W - 1)
        iy = np.clip(np.arange(int(round(y0)), int(round(y1))), 0, H - 1)
        out = resize(a[iy][:, ix], w, h)
        if a.shape[2] == 3:
            out = crisp(out, 1, sharp * .7)
    out = np.clip(out, 0, 1)
    return out[..., 0] if flat else out


# ---- colour --------------------------------------------------------------------------------------------------------------------
def rgb(c):
    return np.array([int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)], F)


def lum(a):
    return a @ np.array([.3, .59, .11], F)


def grade(a, expose=1., sat=1., contrast=1., pivot=.45, dark=None, light=None, tone=.0, tint=None, gamma=1.):
    """dark and light: the colours the shadows and the lights lean to, `tone` how much of the picture becomes those two."""
    a = np.clip(a * expose, 0, 1) ** gamma
    a = np.clip((a - pivot) * contrast + pivot, 0, 1)
    l = lum(a)[..., None]
    a = l + (a - l) * sat
    if dark is not None:
        d, h = rgb(dark), rgb(light)
        t = smooth(l)
        a = a * (1 - tone) + (d + (h - d) * t) * tone
    if tint is not None:
        a = a * rgb(tint) * (1 / max(rgb(tint)))
    return np.clip(a, 0, 1)


def matched(a, like, amount=.5):
    """Leans a picture's mean and spread of colour to another one's."""
    m, s = a.reshape(-1, 3).mean(0), a.reshape(-1, 3).std(0) + 1e-3
    k, t = like.reshape(-1, 3).mean(0), like.reshape(-1, 3).std(0)
    return np.clip(a * (1 - amount) + ((a - m) / s * t + k) * amount, 0, 1)


def vignette(a, k=.35, at=(.5, .5), r=.75):
    h, w = a.shape[:2]
    y, x = np.mgrid[0:h, 0:w].astype(F)
    d = np.hypot((x / w - at[0]) * max(1, w / h) ** .5, (y / h - at[1]) * max(1, h / w) ** .5) / r
    return a * (1 - k * smooth(d, .35, 1.25))[..., None]


# ---- light and small things ---------------------------------------------------------------------------------------------------
def light(w, h, colour, spots):
    """An add layer: soft round lights. spots = x, y (0 to 1, from the top left), radius as a share of the width, strength."""
    y, x = np.mgrid[0:h, 0:w].astype(F)
    a = np.zeros((h, w), F)
    for sx, sy, r, s in spots:
        d = np.hypot(x - sx * w, y - sy * h) / (r * w)
        a = 1 - (1 - a) * (1 - s * np.exp(-(d * 2) ** 2 * .9))
    a = np.clip(a + (np.random.default_rng(1).random((h, w)).astype(F) - .5) / 255 * (a > .004), 0, 1)
    return np.dstack([np.broadcast_to(rgb(colour), (h, w, 3)), a])


def rays(w, h, colour, at, angles, width=.05, length=1.2, strength=.5, seed=0):
    """An add layer: shafts of light from a point."""
    y, x = np.mgrid[0:h, 0:w].astype(F)
    dx, dy = x - at[0] * w, y - at[1] * h
    ang, dist = np.degrees(np.arctan2(dy, dx)), np.hypot(dx, dy) / w
    r = np.random.default_rng(seed)
    a = np.zeros((h, w), F)
    for g in angles:
        k = width * r.uniform(.5, 1.3) * 60
        d = (ang - g + 180) % 360 - 180
        a = np.maximum(a, np.exp(-(d / k) ** 2) * r.uniform(.5, 1))
    a *= np.clip(1 - dist / length, 0, 1) * smooth(dist, 0, .08) * strength
    return np.dstack([np.broadcast_to(rgb(colour), (h, w, 3)), np.clip(a, 0, 1)])


def bits(w, h, kind, count, colour, size=.012, seed=0, clear=None, alpha=.9, lean=-.5, over=2, colours=None):
    """Drifting bits: 'petal', 'ember', 'dust', 'snow', 'splinter' (long diamonds of the network). clear = x, y, r kept free."""
    r = np.random.default_rng(seed)
    W, H = w * over, h * over
    rgb_, a = np.zeros((H, W, 3), F) + rgb(colour), np.zeros((H, W), F)
    made = 0
    while made < count:
        x, y, s = r.random(), r.random(), size * W * r.choice([.45, .7, 1, 1.5], p=[.35, .35, .22, .08])
        if clear is not None and np.hypot((x - clear[0]) * w / h, y - clear[1]) < clear[2]:
            made += .1
            continue
        made += 1
        t = r.uniform(-.7, .7) + lean
        c, q = np.cos(t), np.sin(t)
        R = int(s * 2.6) + 2
        X, Y = int(x * W), int(y * H)
        x0, x1, y0, y1 = max(0, X - R), min(W, X + R), max(0, Y - R), min(H, Y + R)
        if x1 <= x0 or y1 <= y0:
            continue
        yy, xx = np.mgrid[y0:y1, x0:x1].astype(F)
        u, v = ((xx - X) * c + (yy - Y) * q) / s, (-(xx - X) * q + (yy - Y) * c) / s
        if kind == "petal":
            d = np.clip((1 - (u ** 2 + (v / (.42 + .16 * u)) ** 2)) * s * .3, 0, 1)
        elif kind == "splinter":
            d = np.clip((1 - np.abs(u) - np.abs(v) * 3.4) * s * .35, 0, 1)
        elif kind == "ember":
            q2 = u ** 2 * 2 + v ** 2 * 9
            d = np.clip(np.exp(-q2 * 1.2) + np.exp(-q2 * 12), 0, 1)
        else:
            d = np.exp(-(u ** 2 + v ** 2) * (2.2 if kind == "snow" else 3.5))
        d = d * alpha * r.uniform(.55, 1)
        tone = rgb(colours[r.integers(len(colours))]) if colours else rgb(colour)
        part = np.s_[y0:y1, x0:x1]
        rgb_[part] = np.where((d > .02)[..., None], tone * (r.uniform(.86, 1) if kind == "petal" else 1), rgb_[part])
        a[part] = np.maximum(a[part], d)
    rgb_, a = (rgb_.reshape(h, over, w, over, 3).mean((1, 3)), a.reshape(h, over, w, over).mean((1, 3)))
    return rim(np.dstack([rgb_, a]), .02)


def rim(a, k, sides="ltrb"):
    """Lets a layer end softly before its own edge."""
    h, w = a.shape[:2]
    x, y = np.arange(w) / w, np.arange(h) / h
    m = np.ones((h, w), F)
    for side, d in (("l", x), ("r", 1 - x)):
        if side in sides:
            m *= smooth(d, 0, k).astype(F)
    for side, d in (("t", y), ("b", 1 - y)):
        if side in sides:
            m *= smooth(d, 0, k).astype(F)[:, None]
    return np.dstack([a[..., :3], a[..., 3] * m])


def flat(alpha, colour):
    return np.dstack([np.broadcast_to(rgb(colour), alpha.shape + (3,)), alpha]).astype(F)


def over(back, front):
    """Lays a picture with alpha on one without."""
    a = front[..., 3:]
    return back * (1 - a) + front[..., :3] * a


def add(back, front):
    return np.clip(back + front[..., :3] * front[..., 3:], 0, 1)
