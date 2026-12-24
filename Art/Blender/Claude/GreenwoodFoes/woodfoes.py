"""What Greenwood's creatures share: sun on wood, moss, crimson buds and old bronze (docs/splashart/greenwood/underleaf.png)."""
import sys
from pathlib import Path
_here = Path(__file__).resolve().parent
sys.path[:0] = [str(_here.parent), str(_here.parent / "HighmarchFoes"), str(_here.parent / "FenlightFoes")]
from fenkit import *

BARK, BARK_LIT, BARK_DARK = lin("7b5138"), lin("a4744e"), lin("4c3026")
WOOD, WOOD_LIT, RING = lin("d9ab6c"), lin("f0cc92"), lin("a8713f")
ROOT_, THORN, CLAW = lin("6e4634"), lin("b23a34"), lin("c4553c")
BUD, BUD_LIT, BUD_DARK = lin("a3203f"), lin("cf3f56"), lin("67132f")
LEAF, LEAF_LIT, LEAF_DARK = lin("6f9b3c"), lin("b0c95a"), lin("3f6a35")
MOSSY, SAWDUST, EARTH, EARTH_LIT = lin("7f9a3e"), lin("e6bd72"), lin("6a4630"), lin("9a6d47")
BRONZE_, BRONZE_LIT, BRONZE_DARK, PATINA = lin("a87a38"), lin("e8bd63"), lin("5f4427"), lin("5f9a84")

def thorn(at, out, long, weight, tint=THORN, wide=.35):
    """A five-sided spike with a dark foot."""
    at, out = V(at), V(out).normalized()
    _, u, w = frame_of(out)
    hull([at - out * long * .15 + (u * cos(a) + w * sin(a)) * long * wide for a in [2 * pi * k / 5 for k in range(5)]] + [at + out * long], tint, weight, bevel=0, tone=(.62, 1.16))

def frond(a, b, out, wide, tint, weight, vein=None, **kw):
    """A leaf with a rib."""
    a, b, out = V(a), V(b), V(out).normalized()
    leaf(a, b, out, wide, tint, weight, **{"bow": (b - a).length * .14, **kw})
    if vein is not None:
        m = a.lerp(b, .35) + out * (b - a).length * .15
        tube([a, m + out * .004, a.lerp(b, .92) + out * .01], (.009, .008, .002), vein, weight, n=4, bevel=0)

def forest_ground():
    snow_ground("9c7657")
