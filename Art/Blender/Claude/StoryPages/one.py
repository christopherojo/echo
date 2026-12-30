"""Shows single finished panels in one picture.  <blender's python> one.py <picture.png> <Stage> <panel> ...  (add: t=.5 for a moment of it, big)"""
import json
import sys
import tempfile
from pathlib import Path

import numpy as np

from book import OUT, PAPER, Player
from inkkit import F, rgb, save

args = [a for a in sys.argv[3:] if "=" not in a and a != "big"]
moments = [float(a[2:]) for a in sys.argv[3:] if a.startswith("t=")] or [1.]
for a in sys.argv[3:]:
    if a.startswith("only="):                              # one of you alone: 1 or 2
        Player.THERE = a == "only=1", a == "only=2"
    if a.startswith("left="):                              # so many of the party are left: 1 to 4
        Player.THERE = tuple(i < int(a[5:]) for i in range(4))
player = Player.__new__(Player)
player.folder, player.cache = OUT / sys.argv[2], {}
out = []
for name in args:
    p = json.loads((Path(tempfile.gettempdir()) / "echo-comics" / "parts" / f"{sys.argv[2]}_{name}.json").read_text(encoding="utf-8"))
    xs, ys = [c[0] for c in p["shape"]], [c[1] for c in p["shape"]]
    for t in moments:
        player.W, player.H = (1920, 1080) if "big" in sys.argv else (1440, 810)
        a = np.zeros((player.H, player.W, 3), F) + rgb(PAPER)
        player.panel(a, p, t * p["seconds"], rgb(PAPER))
        y0, y1, x0, x1 = int((1 - max(ys)) * player.H), int((1 - min(ys)) * player.H), int(min(xs) * player.W), int(max(xs) * player.W)
        out.append(a[max(0, y0):y1, max(0, x0):x1])
w = max(a.shape[1] for a in out)
if sum(a.shape[1] for a in out) < 2000 and len(out) > 1:
    h = max(a.shape[0] for a in out)
    save(sys.argv[1], np.concatenate([np.pad(a, ((0, h - a.shape[0]), (0, 8), (0, 0))) for a in out], 1))
else:
    save(sys.argv[1], np.concatenate([np.pad(a, ((0, 8), (0, w - a.shape[1]), (0, 0))) for a in out], 0))
