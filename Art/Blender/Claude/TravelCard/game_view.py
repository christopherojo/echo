"""
What the player sees on each road: the picture with two silhouettes on it at the start of the run, halfway and at its end, where
the view has gone in. The same sums as TravelRoad.cs and StageTravelConfig.RunAt.

  blender -b -P game_view.py -- <folder> [<Stage> ...]      <Stage>-1start.jpg, -2middle.jpg, -3end.jpg there
"""
import json
import sys
from math import pi, sin
from pathlib import Path

import bpy
import numpy as np

ROOT = Path(__file__).resolve().parent
OUT, *ONLY = sys.argv[sys.argv.index("--") + 1:]
STAGES = ["WarFront", "SaltPans", "Greenwood", "Highmarch", "MusterGround", "BuriedPass", "TangledMile", "Ashforge", "LastSpan", "Fenlight", "FenFerry", "LostValley", "OldCapital"]
CARD, FAR, GAP, ZOOM, REST = 2.6, .325, .034, 1.24, .185     # CardTime, RunDistance, RunnerGap; Zoom, RestHeight
W, H = 1280, 720


def load(path):
    image = bpy.data.images.load(str(path))
    w, h = image.size
    a = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(a)
    return a.reshape(h, w, 4)


def pick(a, u, v):
    h, w = a.shape[:2]
    return a[np.clip((v * h).astype(int), 0, h - 1), np.clip((u * w).astype(int), 0, w - 1)]


def run_at(path, seconds, place, count=2):
    steps = np.linalg.norm(np.diff(path[:, :2], axis=0), axis=1)
    way = np.concatenate([[0], np.cumsum(steps)])
    gone = max(0, min(way[-1], FAR) - GAP * (count - 1)) * sin(min(1, seconds / CARD) * pi / 2)
    return [np.interp(GAP * (count - 1 - place) + gone, way, path[:, k]) for k in range(3)]


for stage in ONLY or STAGES:
    folder = ROOT if stage == "WarFront" else ROOT / stage
    road = load(folder / "road.png")
    path = np.array([[p[k] for k in "xyz"] for p in json.loads((folder / "road.json").read_text())["path"]])
    for name, seconds, near in (("1start", .15, 0), ("2middle", .85, 0), ("3end", 3., 1)):
        size = np.array([W, H]) * (1 + (ZOOM - 1) * near)
        rest, free = run_at(path, 99, 0, 1), (size - (W, H)) / 2
        shift = np.clip([(.5 - rest[0]) * size[0], (.5 - rest[1]) * size[1] + (REST - .5) * H], -free, free) * near
        x, y = np.meshgrid(np.arange(W) + .5, np.arange(H) + .5)
        u, v = (x - W / 2 - shift[0]) / size[0] + .5, (y - H / 2 - shift[1]) / size[1] + .5
        seen = pick(road, u, v)[..., :3].copy()
        for i, colour in enumerate(((1, .62, .2), (.2, .75, 1))):
            at = run_at(path, seconds, i)
            tall = at[2]
            fx, fy = (u - at[0]) * size[0] / (tall * size[1]), (v - at[1]) / tall
            for wide, tint, much in ((1.7, colour, .75), (1., (.07, .05, .12), .85)):
                r = np.sqrt((fx / wide * 2) ** 2 + ((fy - .1) / wide / .36 * 2) ** 2)
                a = (np.clip(1 - r, 0, 1) ** 1.5 * much)[..., None]
                seen = seen * (1 - a) + np.array(tint) * a
            man = load(ROOT / (f"stand_{i:02}.png" if near else f"run_{(int(seconds * 16) + 3 * i) % 10:02}.png"))
            inside = (np.abs(fx) < .5) & (fy > 0) & (fy < 1)
            c = pick(man, fx + .5, fy) * inside[..., None]
            seen = seen * (1 - c[..., 3:]) + c[..., :3] * c[..., 3:]
        image = bpy.data.images.new("seen", W, H)
        image.pixels.foreach_set(np.dstack([seen, np.ones((H, W))]).astype(np.float32).ravel())
        image.filepath_raw, image.file_format = str(Path(OUT) / f"{stage}-{name}.jpg"), "JPEG"
        image.save()
