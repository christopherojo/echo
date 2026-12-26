"""From what the camera saw to a drawing: painted land, ink lines, haze, glow."""
import numpy as np

from inkkit import F, blur, box, resize, rgb, smooth


def srgb(a):
    a = np.clip(a, 0, None)
    return np.where(a <= .0031308, a * 12.92, 1.055 * np.maximum(a, 1e-9) ** (1 / 2.4) - .055).astype(F)


def brushed(a, r):
    """Kuwahara: every place takes the calmest of its four corners, as a brush would."""
    d = max(1, int(round(r / 2)))
    l = a[..., :3] @ np.array([.3, .59, .11], F)
    mean, lm, lq = box(a, d), box(l, d), box(l * l, d)
    var = np.maximum(lq - lm * lm, 0)
    best, out = 0, 0
    for dy, dx in ((-d, -d), (-d, d), (d, -d), (d, d)):
        w = 1 / (2e-5 + np.roll(var, (dy, dx), (0, 1))) ** 2
        best = best + w
        out = out + np.roll(mean, (dy, dx), (0, 1)) * w[..., None]
    return (out / best[..., None]).astype(F)


def spread(e, r):
    """Makes a line thicker, softly."""
    return e if r <= .5 else np.clip(blur(e, r * .55) * (1.5 + r * .9), 0, 1)


def lines(s, outer=1.5, inner=.8, far=None, crease=.55, tone=.16, detail=1.):
    """
    The ink: 0 to 1. outer: thickness (final pixels) where one thing ends before another; inner: folds, edges and changes of paint.
    far: where lines have faded to nothing (m), so that the distance stays painted.
    """
    k = s.k
    z = np.where((s.z <= 0) | (s.z > 1e5), 1e5, s.z)
    near, a, n = 1 / z, s.rgba[..., 3], s.normal
    d = max(1, round(k * .5))

    def beside(v):
        return np.roll(v, d, 1), np.roll(v, -d, 1), np.roll(v, d, 0), np.roll(v, -d, 0)

    def bend(v):                                            # flat things are straight lines in 1/z: what bends there is an edge
        l, r, u, o = beside(v)
        return np.maximum(np.abs(l + r - 2 * v), np.abs(u + o - 2 * v))
    big = np.maximum.reduce([near, *beside(near)])
    edge = np.maximum(smooth(bend(near) / big, .02, .06), smooth(bend(a), .3, .7))
    l, r, u, o = beside(n)
    turned = np.maximum(1 - (l * r).sum(-1), 1 - (u * o).sum(-1))
    fold = smooth(turned, crease * .7, crease * 1.5) * (np.abs(n).sum(-1) > .1) * (np.minimum(np.abs(l).sum(-1), np.abs(r).sum(-1)) > .1)
    l, r, u, o = beside(srgb(s.flat))
    paint = smooth(np.maximum(np.abs(l - r).max(-1), np.abs(u - o).max(-1)), tone, tone * 2.4)
    thick, thin = spread(edge, outer * k), spread(np.maximum(fold * .8, paint * .75) * detail, inner * k)
    if far:
        fade = 1 - smooth(z, far * .25, far)
        thick, thin = thick * fade, thin * fade
    ink = np.maximum(thick, thin * .85)
    m = max(2, int(3 * k))
    ink[:m], ink[-m:], ink[:, :m], ink[:, -m:] = 0, 0, 0, 0
    return ink


def finish(s, bg=None, brush=0., ink="1a1124", outer=1.5, inner=.8, far=None, crease=.55, tone=.16, detail=1., haze=None, bloom=0., expose=1.):
    """
    -> the picture at its final size, with alpha unless `bg`.
    haze: colour, most, start, depth (m). brush: how broad the paint is (final pixels), for lands.
    """
    a = np.clip(s.rgba[..., 3:], 0, 1)
    c = np.where(a > 0, s.rgba[..., :3] / np.maximum(a, 1e-4) * expose, 0)
    if haze:
        colour, most, start, depth = haze
        z = np.where((s.z <= 0) | (s.z > 1e5), 1e5, s.z)
        t = (np.clip((z - start) / depth, 0, 1) ** .8 * most)[..., None]
        c = c * (1 - t) + rgb(colour) ** 2.2 * t
    if bloom:
        hot = np.clip(c - 1.02, 0, 2) * a
        c = c + (blur(hot, 6 * s.k) * 1.2 + blur(hot, 26 * s.k) * 1.6) * bloom
    c = np.clip(srgb(c), 0, 1)
    if brush:
        c = brushed(c, brush * s.k)
    if outer or inner:
        i = lines(s, outer, inner, far, crease, tone, detail)[..., None]
        if a.min() < .5:                                    # a cut-out: what only cuts holes into it gets no ink of its own
            i = i * np.clip(blur(a[..., 0], outer * s.k * 1.1) * 12 - .2, 0, 1)[..., None]
        c = c * (1 - i) + rgb(ink) * i
        a = np.maximum(a, i) if a.min() < .5 else a
    c, a = resize(np.ascontiguousarray(c * a, F), s.w, s.h, "triangle"), resize(np.ascontiguousarray(a[..., 0], F), s.w, s.h, "triangle")[..., None]
    a = np.clip(a, 0, 1)
    c = np.clip(c / np.maximum(a, 1e-4), 0, 1)
    return c * a + rgb(bg) * (1 - a) if bg else np.dstack([c, a])
