"""The cross over a fallen boss: two pulls of the brush. cross.png is it, cross_edge.png the same a little fatter, to lie dark below it.

  python cross.py        (Python 3 with Pillow and numpy)
"""
import sys
from pathlib import Path
from PIL import Image

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "InterfaceKit"))
from glyphs import Sheet

for name, more in (("cross", 0.), ("cross_edge", 3.6)):
    s = Sheet()
    s.brush([(9, 7), (46, 47), (93, 93)], 6.6 + more, press=(.8, .25), seed=1)
    s.brush([(92, 9), (54, 45), (6, 91)], 6.2 + more, press=(.7, .3), seed=4)
    alpha = s.ink()
    white = Image.new("L", alpha.size, 255)
    Image.merge("RGBA", (white, white, white, alpha)).save(HERE / f"{name}.png")
