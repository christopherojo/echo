"""What Fenlight's foes share: dusk colours, reeds, wet brass, and the town's lantern."""
import sys
from pathlib import Path
_here = Path(__file__).resolve().parent
sys.path[:0] = [str(_here.parent), str(_here.parent / "HighmarchFoes")]
from foekit import *

STRAW, STRAW_LIT, STRAW_OLD = lin("b9a06c"), lin("dcc68e"), lin("7d6a58")
REED, MOSS, MUD, MUD_WET = lin("5d7a55"), lin("6d8a5c"), lin("5b4c57"), lin("3d3347")
WATER, WATER_LIT, FOAM, DEEP = lin("5a6fd0"), lin("93aef0"), lin("dfe9ff"), lin("2c2f6e")
VOID, WRAP, BONE, FUR = lin("231c38"), lin("4b3f63"), lin("e9e2d8"), lin("cfc3e6")
BRASS, BRASS_LIT, IRON = lin("b98a3c"), lin("f0cd78"), lin("4e4560")
metal = dict(bevel=.004, tone=(.62, 1.14), edge=.2, jitter=.04)
clamp = lambda v, a=0., b=1.: max(a, min(b, v))
worn = lambda tint, size=12, much=.3: (lambda p: tint * (1 + much * noise.noise(V(p) * size)))

def leaf(a, b, out, wide, tint, weight, thick=.007, belly=.35, bow=.0, **kw):
    """One blade of reed from a to its point b, its flat turned to out. bow lifts its middle off the straight line."""
    a, b, out = V(a), V(b), V(out).normalized()
    d = (b - a).normalized()
    out = (out - d * out.dot(d)).normalized()
    s = d.cross(out)
    m = a.lerp(b, belly) + out * bow
    pts = [a + s * wide * .32 * q + out * thick * e for q in (-1, 1) for e in (-.5, .5)] + [m + s * wide * .5 * q for q in (-1, 1)] + [m + out * thick, m - out * thick * .5, b]
    return hull(pts, tint, weight, **{"bevel": 0, "tone": (.66, 1.14), "jitter": .07, **kw})

def lantern(c, tall, weight, wood=None, paper="glow", bars=6):
    """The town's paper lantern, hanging from c. What burns in it is the glow material."""
    c, r, wood = V(c), tall * .30, wood or IRON
    at = lambda h: c - Z * tall * h
    lathe(at(.86), Z, ((0, r * .62), (.10 * tall, r * .95), (.34 * tall, r * 1.06), (.56 * tall, r * .92), (.64 * tall, r * .60)), GLOW if paper == "glow" else paper, weight, 10, **(dict(mat="glow", tone=(1, 1), jitter=0) if paper == "glow" else {}))
    for h, q, high in ((.90, .74, .05), (.24, .78, .05)):
        lathe(at(h), Z, ((-high * tall, r * q * .8), (-high * tall * .6, r * q * 1.1), (high * tall * .5, r * q * 1.1), (high * tall, r * q * .7)), worn(BRASS), weight, 10, tone=(.6, 1.2))
    for k in range(bars):
        o = V((cos(2 * pi * k / bars), sin(2 * pi * k / bars), 0))
        tube([at(h) + o * r * q for h, q in ((.88, .74), (.74, 1.02), (.52, 1.13), (.32, 1.0), (.24, .80))], [.011 * tall / .5] * 5, wood, weight, n=4, bevel=0, tone=(.7, 1.1))
    lathe(at(.20), Z, ((0, r * .8), (.05 * tall, r * .55), (.12 * tall, r * .12)), worn(wood), weight, 10, tone=(.6, 1.15))
    band(at(.04), Y, tall * .035, tall * .062, tall * .016, BRASS_LIT, weight, 8, bevel=0)
    tube([at(.95), at(1.12)], [.012 * tall / .5, .003], BRASS, weight, n=5, bevel=0)

def dusk(view_ground="4b4a78"):
    snow_ground(view_ground)
