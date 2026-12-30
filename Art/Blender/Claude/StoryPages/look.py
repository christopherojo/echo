"""Looks at finished pages: look.py <folder> <Stage> [strip] [only=1 | only=2 | left=1 to 4]  writes <Stage>_1.png (the page when it is done) and, with 'strip', six moments of it."""
import sys

from book import Player, finished, strip

folder, stage, alone = sys.argv[1], sys.argv[2], next((a[5:] for a in sys.argv if a.startswith("only=")), "")
one = f"_only{alone}" if alone else ""
if alone:
    Player.THERE = alone == "1", alone == "2"
left = next((int(a[5:]) for a in sys.argv if a.startswith("left=")), 0)       # so many of the party are left (the pages of the end)
if left:
    one, Player.THERE = f"_left{left}", tuple(i < left for i in range(4))
for i in range(len(Player(stage).data["pages"])):
    finished(stage, i, f"{folder}/{stage}_{i + 1}{one}.png", 1440 if "big" in sys.argv else 1280)
    if "strip" in sys.argv:
        strip(stage, i, f"{folder}/{stage}_{i + 1}_strip.png")
