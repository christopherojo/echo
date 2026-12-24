"""Looks at finished pages: look.py <folder> <Stage> [strip]  writes <Stage>_1.png (the page when it is done) and, with 'strip', six moments of it."""
import sys

from book import Player, finished, strip

folder, stage = sys.argv[1], sys.argv[2]
for i in range(len(Player(stage).data["pages"])):
    finished(stage, i, f"{folder}/{stage}_{i + 1}.png", 1440 if "big" in sys.argv else 1280)
    if "strip" in sys.argv:
        strip(stage, i, f"{folder}/{stage}_{i + 1}_strip.png")
