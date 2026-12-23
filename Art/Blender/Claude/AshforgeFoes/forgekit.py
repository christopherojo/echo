"""What Ashforge's foes share: their colours, scales of cooled slag that still glow at the edge, claws, and a chain."""
import sys
from pathlib import Path
_here = Path(__file__).resolve().parent
sys.path[:0] = [str(_here.parent), str(_here.parent / "HighmarchFoes")]
from foekit import *

BASALT, SOOT, CINDER = lin("6a5b59"), lin("3f3331"), lin("88756d")
HOT, FLAME, EMBER = lin("ffc24a"), lin("ff8f2c"), lin("e2652a")
COPPER, COPPER_LIT, RUST = lin("b9602f"), lin("e79a5e"), lin("7c3d27")
BRASS, BRASS_LIT, IRON, CLAW = lin("c08a3a"), lin("f0c873"), lin("5c4a4d"), lin("e6dccd")
HEAT = "ffa63c"                                                        # the glow material
metal = dict(bevel=.004, tone=(.62, 1.12), edge=.18, jitter=.04)
rocky = dict(bevel=.004, tone=(.62, 1.10), edge=.14, jitter=.05)
clamp = lambda v, a=0., b=1.: max(a, min(b, v))
worn = lambda tint, size=14, much=.35: (lambda p: tint * (1 + much * noise.noise(V(p) * size)))

def scale(c, d, n, long, wide, weight, tint=BASALT, lift=.35, rim=EMBER, **kw):
    """One pointed plate: c its middle on the skin, d the way it points, n off the skin. Its rim and underside still glow."""
    c, d, n = V(c), V(d).normalized(), V(n).normalized()
    n = (n - d * n.dot(d)).normalized()
    s = d.cross(n)
    high = wide * .42
    points = [c - d * long * .42 + s * wide * .30 * q for q in (-1, 1)] + [c + s * wide * .5 * q - n * high * .1 for q in (-1, 1)] \
        + [c - d * long * .30 + n * high * .75, c + d * long * .12 + n * (high + long * lift * .25), c + d * long * .58 + n * long * lift * .55] \
        + [c + d * long * .30 + s * wide * .30 * q + n * long * lift * .16 for q in (-1, 1)] + [c - n * high * .5]
    def paint(p):
        off = V(p) - c
        t = clamp(.55 - off.dot(n) / max(high, .001) * 1.1) * clamp(off.dot(d) / long * 2.2 + .1) + clamp(off.dot(d) / long * 3.4 - 1.35) * .8
        return tint.lerp(rim, clamp(t) * .9) * (1 + .3 * noise.noise(V(p) * 18))
    return hull(points, paint, weight, **{**rocky, **kw})

def claw(c, d, long, thick, weight, tint=CLAW, bend=(0, 0, -1)):
    c, d, b = V(c), V(d).normalized(), V(bend)
    tube([c, c + d * long * .45 + b * long * .06, c + d * long * .85 + b * long * .3, c + d * long + b * long * .5], (thick, thick * .85, thick * .45, thick * .04),
         lambda p: tint.lerp(SOOT, clamp(1 - (V(p) - c).length / long * 1.6) * .7), weight, n=5, bevel=0, tone=(.7, 1.1))

def link(c, d, side, long, thick, tint, weight, n=8):
    """One link of a chain: an oval ring lying along d, its flat toward side."""
    c, d = V(c), V(d).normalized()
    s = (V(side) - d * V(side).dot(d)).normalized()
    path = [c + d * cos(a) * long * .5 + s * sin(a) * long * .32 for a in [2 * pi * k / n for k in range(n)]]
    up = d.cross(s)
    loops = []
    for k, p in enumerate(path):
        t = (path[(k + 1) % n] - path[k - 1]).normalized()
        o = t.cross(up).normalized()
        loops.append([p + (o * cos(a) + up * sin(a)) * thick for a in [2 * pi * j / 5 for j in range(5)]])
    rings(loops, tint, weight, closed=True, bevel=0, tone=(.6, 1.2), jitter=.05)

def chain(path, weight, long=.105, thick=.013, tint=None):
    """Links along a path; every other one stands on its edge."""
    path = [V(p) for p in path]
    along = [0.]
    for a, b in zip(path, path[1:]):
        along.append(along[-1] + (b - a).length)
    n = max(1, round(along[-1] / (long * .78)))
    def at(s):
        s = clamp(s, 0, along[-1])
        k = next(k for k in range(1, len(along)) if s <= along[k] + 1e-6)
        return path[k - 1].lerp(path[k], (s - along[k - 1]) / max(1e-6, along[k] - along[k - 1]))
    for k in range(n):
        s = (k + .5) * along[-1] / n
        d = (at(s + .03) - at(s - .03)).normalized()
        ax, u, w = frame_of(d)
        link(at(s), d, u if k % 2 else w, long, thick, tint or worn(IRON, 20), weight)
