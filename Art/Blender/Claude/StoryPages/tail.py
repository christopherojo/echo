"""The strip of the kite's tail at the first player's sword is red, whatever colour their cloak has.
It was drawn into the cloak's layer, and that one takes the player's colour. This lifts it out of every such layer into one of its
own right above, in the red it was drawn with. Run after install.py of a stage: python tail.py [look] <Stage> ... (any Python with Pillow and numpy)
A layer that has its strip already is left alone. look: changes nothing, only draws what it would lift."""
import json, os, re, string, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
WARM = {("Ashforge", "fire"), ("LastSpan", "gives")}    # lit by a fire, no strip to be seen: what is red there is the cloak
AMBER = 1 + (np.array((.95, .55, .2)) - 1) * .72    # what the game multiplies the first player's cloth with (StoryPagePlayer.Cloth)


def red_of(a):
    """-> how much of each pixel is the strip: strongly red, in pieces that are big enough, with their soft edge"""
    c, alpha = a[..., :3] / 255., a[..., 3] / 255.
    high, low = c.max(2), c.min(2)
    full = (high - low) / np.maximum(high, 1e-4)
    red = (c[..., 0] >= high) & (c[..., 1] < c[..., 0] * .62) & (c[..., 2] < c[..., 0] * .85) & (c[..., 1] <= c[..., 2] + .06)
    return np.clip((full - .30) / .12, 0, 1) * red * (high > .16) * (alpha > .02)


def main():
    look, stages = sys.argv[1] == "look", [x for x in sys.argv[1:] if x != "look"]
    shown = []
    for stage in stages:
        path = f"{HERE}/{stage}/page.json"
        text = open(path, encoding="utf-8").read()
        book, changed = json.loads(text), 0
        used = {l["file"] for p in book["pages"] for q in p["panels"] for l in q["layers"]}
        for panel in (q for p in book["pages"] for q in p["panels"]):
            out = []
            for l in panel["layers"]:
                out.append(l)
                if (stage, panel["name"]) in WARM or l.get("dye") != 1 or l.get("blend") == "add" or l.get("tail"):
                    continue
                a = np.asarray(Image.open(f"{HERE}/{stage}/{l['file']}").convert("RGBA")).astype(float)
                m = red_of(a)
                if (m > .5).sum() < .004 * (a[..., 3] > 128).sum():
                    continue
                b = a.copy()
                b[..., :3] *= AMBER
                b[..., 3] *= m
                shown.append((f"{stage} {l['file']}", a, b))
                if look:
                    continue
                stem = re.sub(r"_[a-z]+\.png$", "", l["file"])
                name = next(n for n in (f"{stem}_{x}.png" for x in string.ascii_lowercase) if n not in used and not os.path.exists(f"{HERE}/{stage}/{n}"))
                used.add(name)
                Image.fromarray(np.clip(b + .5, 0, 255).astype(np.uint8)).save(f"{HERE}/{stage}/{name}", optimize=True)
                l["tail"] = True
                out.append({**{k: v for k, v in l.items() if k not in ("dye", "tail")}, "file": name})
                changed += 1
            panel["layers"] = out
        if changed:
            open(path, "w", encoding="utf-8", newline="\n").write(json.dumps(book, indent=1, ensure_ascii=False) + "\n")
        print(stage, changed)
    return shown


if __name__ == "__main__":
    got = main()
    if sys.argv[1] == "look":
        w = Image.new("RGB", (8 * 230, (len(got) + 7) // 8 * 230), "#3a7")
        for k, (name, a, b) in enumerate(got):
            s = np.abs(b[..., 3]) > 20
            ys, xs = np.where(a[..., 3] > 20)
            box = (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)
            for i, q in enumerate((a, b)):
                t = Image.fromarray(q.astype(np.uint8)).crop(box); t.thumbnail((113, 220)); w.paste(t, (k % 8 * 230 + i * 115, k // 8 * 230), t)
            print(k, name, int(s.sum()))
        w.save(os.environ["LOOK"])
