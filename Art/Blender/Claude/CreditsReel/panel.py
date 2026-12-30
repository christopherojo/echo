"""
A finished panel of the story pages laid flat: all its layers in one picture, as the game's story shader lays them (in linear
light), and what a player's cloak adds kept apart, so that it can still take the colour they chose.
"""
import json
import sys
from pathlib import Path

import numpy as np

HERE = Path(__file__).resolve().parent
PAGES = HERE.parent / "StoryPages"
sys.path.insert(0, str(PAGES))

from inkkit import F, read, resize, sample  # noqa: E402


def linear(c):
    return np.where(c <= .04045, c / 12.92, ((np.maximum(c, 0) + .055) / 1.055) ** 2.4).astype(F)


def gamma(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055).astype(F)


def find(stage, name):
    """A panel of a story page, or with the stage "Reel" one of those drawn here (bosses.py)."""
    if stage == "Reel":
        return json.loads((HERE / "Panels" / f"{name}.json").read_text(encoding="utf-8")), HERE / "Panels"
    book = json.loads((PAGES / stage / "page.json").read_text(encoding="utf-8"))
    return next(p for page in book["pages"] for p in page["panels"] if p["name"] == name), PAGES / stage


def box(panel):
    xs, ys = [c[0] for c in panel["shape"]], [c[1] for c in panel["shape"]]
    return (max(xs) - min(xs)) * 1920, (max(ys) - min(ys)) * 1080


def is_for(layer, left):
    """
    What Layer.IsFor in StoryPageConfig says. left: 0 both players, else the number of the one who is left. In a picture for more than two
    (`needs`, `lacks`) whoever is left alone is its first figure, whatever their number.
    """
    if layer.get("needs", 0) or layer.get("lacks", 0):
        there = 1 if left else 3
        return there & layer.get("needs", 0) == layer.get("needs", 0) and not there & layer.get("lacks", 0)
    first, second = left != 2, left != 1
    return (True, first, second, first and second, first and not second, second and not first)[layer.get("only", 0)]


def flat(stage, name, width, height, zoom=1., at=(0., 0.), left=0):
    """The panel's box when everything has come, cut to width x height. zoom: closer; at: what lies in the middle (shares, right and up).
    Gives the picture, and for each player the light their cloth gives where it is painted white (all linear)."""
    panel, folder = find(stage, name)
    bw, bh = box(panel)
    # As large as the box covers the picture.
    k = max(width / bw, height / bh) * zoom
    yy, xx = np.mgrid[0:height, 0:width].astype(F) + .5
    # Points of the box, from its middle, right and down.
    px, py = (xx - width / 2) / k + at[0] * bw, (yy - height / 2) / k - at[1] * bh
    pic = np.zeros((height, width, 3), F)
    worn = [np.zeros_like(pic), np.zeros_like(pic)]
    alone = left and any(layer.get("needs", 0) for layer in panel["layers"]) or left and all(layer.get("dye", 0) < 2 for layer in panel["layers"])
    for layer in panel["layers"]:
        if not is_for(layer, left):
            continue
        a = read(folder / layer["file"])
        if a.shape[2] == 3:
            a = np.dstack([a, np.ones(a.shape[:2], F)])
        x, y, s = layer["to"]
        cover = max(bw / a.shape[1], bh / a.shape[0]) * s
        small = min(1., 1.4 * k * cover)
        if small < .95:
            a = a.copy()
            a[..., :3] *= a[..., 3:]
            a = resize(a, max(2, round(a.shape[1] * small)), max(2, round(a.shape[0] * small)), "triangle")
            a[..., :3] /= np.maximum(a[..., 3:], 1e-4)
        cover = max(bw / a.shape[1], bh / a.shape[0]) * s
        u, v = (px - x * bw) / cover + a.shape[1] / 2 - .5, (py + y * bh) / cover + a.shape[0] / 2 - .5
        q = sample(a, u, v)
        m = q[..., 3:] * layer["alpha"][1] * ((u > -1) & (u < a.shape[1]) & (v > -1) & (v < a.shape[0]))[..., None]
        c = linear(q[..., :3])
        dye = layer.get("dye", 0)
        if dye and alone:
            dye = left
        if layer["blend"] == "add":
            light = c ** .8 * m
            if dye:
                worn[dye - 1] += light
            else:
                pic += light
            continue
        pic *= 1 - m
        for w in worn:
            w *= 1 - m
        if dye:
            worn[dye - 1] += c * m
        else:
            pic += c * m
    return pic, worn


def tint(colour, cloth=.72):
    """What StoryPagePlayer.Dyed gives a cloth, linear."""
    return linear(1 + (np.array(colour, F) - 1) * cloth)
