"""The buttons and small pictures the lessons need beside those of the InterfaceKit, drawn with its brush and pen.

  python signs.py        (Python 3 with Pillow and numpy) writes glyphs/<name>.png; TutorialSignsBuilder brings them into the game
"""
import sys
from math import cos, pi, sin
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.parent / "InterfaceKit"))
import glyphs as kit   # noqa: E402
from PIL import Image   # noqa: E402
from glyphs import LETTER, Sheet, curve, key, pad_buttons, pad_from_behind   # noqa: E402

kit.ROOT = HERE / "glyphs"


def pad_east():
    pad_buttons((81, 50)).turned(0, (50, 50), (-2, 0)).save("pad_east")


def pad_bumper():
    pad_from_behind(("shoulder", -1)).save("pad_bumper")


def pad_stick():
    """A stick seen from above, pushed, and the four ways it goes."""
    s = Sheet()
    s.dot(50, 50, 30).dot(50, 50, 25.5, ink=False).dot(50, 50, 17).dot(50, 50, 11.5, ink=False).dot(50, 50, 8)
    for k in range(4):
        a = k * pi / 2
        c, n = cos(a), sin(a)
        s.shape([(50 + c * x - n * y, 50 + n * x + c * y) for x, y in ((36, -9), (47, 0), (36, 9))], smooth=False)
    s.save("pad_stick")


def key_l():
    key().nib([(39, 25), (38, 46), (37, 67)], **LETTER).nib([(37, 67), (63, 66)], end=.7, **LETTER).save("key_l")


def key_q():
    key().nib([(50, 24), (36, 32), (34, 48), (42, 62), (54, 63), (65, 52), (64, 34)], closed=True, **LETTER) \
        .nib([(52, 54), (68, 70)], start=.7, **LETTER).save("key_q")


def small(s, x, y, size, lines):
    """One small key with its letter, its middle at (x, y)."""
    put = lambda pts: [(x + (a - 50) * size / 84, y + (b - 50) * size / 84) for a, b in pts]
    s.shape(put([(14, 10), (50, 8), (86, 10), (92, 16), (93, 50), (92, 84), (86, 91), (50, 92), (14, 91), (8, 84), (7, 50), (8, 16)]))
    s.shape(put([(19, 17), (50, 15.5), (81, 17), (85, 21), (85.5, 50), (85, 79), (81, 83), (50, 84.5), (19, 83), (15, 79), (14.5, 50), (15, 21)]), ink=False)
    for line in lines:
        s.nib(put(line), broad=LETTER["broad"] * size / 84 * 1.12, thin=.34, angle=36)


def keys_move():
    """W over A, S and D, as they lie under the hand."""
    s = Sheet(150, 100)
    small(s, 75, 27, 44, [[(24, 30), (36, 70)], [(36, 70), (50, 38)], [(50, 38), (63, 70)], [(63, 70), (77, 30)]])
    small(s, 28, 73, 44, [[(28, 72), (50, 28)], [(50, 28), (72, 72)], [(38, 58), (63, 58)]])
    small(s, 75, 73, 44, [[(67, 32), (50, 28), (36, 37), (50, 50), (66, 60), (52, 73), (33, 68)]])
    small(s, 122, 73, 44, [[(34, 29), (33, 71)], [(33, 29), (58, 32), (69, 50), (57, 68), (33, 71)]])
    s.save("keys_move", .6)


def life():
    """What the green motes give back."""
    s = Sheet()
    s.shape([(50, 88), (50, 88), (24, 66), (10, 44), (14, 24), (30, 15), (44, 21), (50, 32), (50, 32), (56, 21), (70, 15), (86, 24), (90, 44), (76, 66)])
    s.brush([(24, 42), (25, 33), (33, 27)], 4.6, ink=False, press=(.2, .2))
    s.save("life")


def flask():
    """The bottle at the belt: a round body, half full."""
    s = Sheet()
    s.shape([(40, 10), (60, 10), (62, 17), (58, 20), (58, 36), (74, 48), (81, 66), (74, 84), (58, 92), (42, 92), (26, 84), (19, 66), (26, 48), (42, 36), (42, 20), (38, 17)])
    s.shape([(47, 23), (53, 23), (53, 39), (68, 51), (74, 63), (62, 60), (50, 64), (38, 60), (26, 63), (32, 51), (47, 39)], ink=False)
    s.dot(42, 74, 3.6, ink=False).dot(56, 80, 2.8, ink=False).dot(58, 70, 2.2, ink=False)
    s.save("flask")


def roll():
    """Head first and over (roll.py), from left to right: nobody takes it for a step aside. Wider than high."""
    s = Sheet(174, 100)
    # The dive, and head over heels; of the second the sword would go into the ground.
    for frame, size, x, foot, cut in ((7, 165, 44, 90, 512), (19, 224, 120, 91, 430)):
        im = Image.open(HERE / "moves" / f"Roll_{frame:02}.png").split()[3].transpose(Image.FLIP_LEFT_RIGHT)
        im.paste(0, (0, cut, im.width, max(cut, im.height)))
        im = im.crop(im.getbbox())
        k = size / 512 * s.k
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        s.im.paste(im, (round(x * s.k - im.width / 2), round(foot * s.k - im.height)), im)
    s.brush([(86, 34), (102, 16), (126, 10), (148, 20), (157, 38)], 6.4, press=(.05, .9))
    s.shape([(145, 38), (168, 34), (158, 58)], smooth=False)
    s.brush([(6, 95.5), (80, 94.4), (164, 95)], 3.6, press=(.1, .1))
    s.save("roll", .6)


if __name__ == "__main__":
    for draw in (pad_east, pad_bumper, pad_stick, key_l, key_q, keys_move, life, flask, roll):
        draw()
        print("SIGN", draw.__name__)
