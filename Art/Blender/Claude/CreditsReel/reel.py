"""
The pictures beside the credits, for the game: panels of the story pages and those of bosses.py, each in one piece with a torn soft
edge, as Resources/CreditsReel/<name>.png. Where a cloak shows, <name>_1 and <name>_2 hold the light its cloth gives, white, for the
colour that player wears.

  <Blender's python> reel.py [name ...]      (first bosses.py; writes the .meta of a new picture too)

When each comes, and at which ending, stands in Resources/Credits.asset.
"""
import sys
import uuid
from pathlib import Path

import numpy as np

sys.dont_write_bytecode = True
from panel import F, flat, gamma  # noqa: E402
from inkkit import resize, save  # noqa: E402

GAME = Path(__file__).resolve().parents[4] / "Assets" / "Echo"
OUT = GAME / "Resources" / "CreditsReel"
META = GAME / "Art" / "Story" / "Ashforge" / "land_a.png.meta"
WIDE, TALL = (912, 512), (912, 608)

# name: stage, panel, size, closer, what lies in the middle (shares of the panel, right and up)
PICTURES = {
    "friends": ("Awakening", "before", TALL, 1., (0, 0)),
    "crossed": ("Awakening", "cross", WIDE, 1., (0, 0)),
    "blow": ("Awakening", "blow", TALL, 1., (0, 0)),
    "bursts": ("Awakening", "bursts", WIDE, 1., (0, 0)),
    "wakes": ("Awakening", "wakes", WIDE, 1., (0, 0)),
    "hare": ("Reel", "hare", TALL, 1.05, (0, -.01)),
    "coast": ("WarFront", "land", WIDE, 1., (0, 0)),
    "machine": ("Reel", "machine", TALL, 1.05, (-.01, 0)),
    "guardlord": ("WarFront", "waits", TALL, 1., (0, 0)),
    "lantern": ("SaltPans", "memory", TALL, 1., (0, 0)),
    "pans": ("SaltPans", "land", WIDE, 1., (0, 0)),
    "ray": ("SaltPans", "waits", TALL, 1., (.05, 0)),
    "afraid": ("Greenwood", "memory", WIDE, 1., (0, 0)),
    "wood": ("Greenwood", "land", WIDE, 1., (0, 0)),
    "stag": ("Greenwood", "waits", TALL, 1., (0, 0)),
    "march": ("Highmarch", "land", WIDE, 1., (0, 0)),
    "wayguards": ("Highmarch", "waits", TALL, 1., (0, 0)),
    "pass": ("BuriedPass", "land", WIDE, 1., (0, 0)),
    "ram": ("BuriedPass", "waits", TALL, 1., (.02, 0)),
    "ashforge": ("Ashforge", "land", WIDE, 1., (0, 0)),
    "pangolin": ("Ashforge", "waits", TALL, 1., (.05, 0)),
    "keeper": ("Fenlight", "waits", TALL, 1., (.05, 0)),
    "heron": ("Reel", "heron", TALL, 1.12, (.05, -.02)),
    "valley": ("LostValley", "land", WIDE, 1., (0, 0)),
    "hounds": ("Reel", "hounds", TALL, 1., (.02, 0)),
    "capital": ("OldCapital", "land", WIDE, 1., (0, 0)),
    "double": ("Reel", "double", TALL, 1.05, (-.02, 0)),
    "why": ("LastWatch", "well", WIDE, 1., (0, 0)),
    "lanternkeeper": ("Reel", "keeper", TALL, 1., (.03, 0)),
    "hold_back": ("EndHoldOn", "returns", WIDE, 1., (-.10, 0)),
    "hold_bound": ("EndHoldOn", "asks", WIDE, 1., (0, 0)),
    # Those of the two endings that begin their credits in the dark come after the shoot, and after the page that is told in their middle.
    # Of the swords and the statues they show the two in the middle: that is right for two, three and four.
    "let_goes": ("EndForest", "grown", WIDE, 1., (0, 0)),
    "let_morning": ("EndForest", "rest", TALL, 1., (0, 0)),
    "stone_still": ("EndTown", "still", TALL, 1.22, (0, -.06)),
    "stone_square": ("EndTown", "square", WIDE, 1.15, (-.05, -.06)),
    "two": ("Reel", "two", TALL, 1.06, (0, .02)),
}
# Of these there is one of its own for each player, for when only that one is left: <name>_alone1 and <name>_alone2.
ALONE = ("hold_back", "hold_bound", "let_morning", "stone_still", "stone_square")
# Here only the king is to be seen, whoever that is. The game wants two cloths for each picture with cloaks: the second is empty.
KING = ("hold_back", "hold_bound")
# "out" (his lamp has gone out, the crown rises) stays as it was painted: LastChoice has been drawn anew since, without that panel.


def edge(name, width, height, soft=46):
    """1 inside, gone at the border, as wide and as uneven as a dry brush leaves it."""
    rng = np.random.default_rng(sum(map(ord, name)) * 7919)
    yy, xx = np.mgrid[0:height, 0:width].astype(F)
    far = np.minimum(np.minimum(xx, width - 1 - xx), np.minimum(yy, height - 1 - yy))
    torn = 0
    for cells, much in (((7, 10), 20), ((20, 30), 11), ((60, 90), 5)):
        torn = torn + much * resize(rng.random((*cells, 1)).astype(F), width, height, "cubic")[..., 0].reshape(height, width)
    t = np.clip((far - torn - 2) / soft, 0, 1)
    return t * t * (3 - 2 * t)


def put(name, rgb, alpha):
    path = OUT / f"{name}.png"
    save(path, np.dstack([rgb, alpha]))
    meta = path.with_name(path.name + ".meta")
    if not meta.exists():
        lines = META.read_text(encoding="utf-8").split("\n")
        lines[1] = "guid: " + uuid.uuid4().hex
        lines = ["  userData: " if line.startswith("  userData:") else line for line in lines]
        meta.write_text("\n".join(lines), encoding="utf-8", newline="\n")


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True)
    for name in sys.argv[1:] or PICTURES:
        stage, panel, (width, height), closer, at = PICTURES[name]
        alpha = edge(name, width, height)
        for left in (0, 1, 2) if name in ALONE else (0,):
            picture, worn = flat(stage, panel, width, height, closer, at, left)
            file = f"{name}_alone{left}" if left else name
            put(file, gamma(picture), alpha)
            for i, cloth in enumerate(worn):
                if cloth.max() > .02 or (name in KING and not left):
                    # The story shader takes light to the power of .8.
                    put(f"{file}_{i + 1}", gamma(np.maximum(cloth, 0) ** 1.25), alpha)
            print(file, [round(float(c.max()), 2) for c in worn], flush=True)
