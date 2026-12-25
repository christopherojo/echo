"""
Echo's story pages. What each panel should say is in docs/design/story/PAGES.md.

  <blender's python> pages.py Awakening            makes <Stage>/page.json and its layers
  <blender's python> pages.py Awakening mask king  makes only these panels again
  <blender's python> look.py <folder> Awakening    shows the finished pages (add: strip, big)
"""
import json
import sys
from multiprocessing import Pool

from book import PAPER
from inkkit import HERE

import awakening  # noqa: F401
import endings  # noqa: F401
import kingdoms  # noqa: F401
from telling import BOOK


def make(job):
    stage, page, number, name = job
    folder = HERE / stage
    for old in folder.glob(f"??_{name}_*.png"):
        old.unlink()
    panel = BOOK[stage][page][number - 1 - sum(len(p) for p in BOOK[stage][:page])][1]()
    return panel.write(folder, number)


def main(stage, only):
    folder = HERE / stage
    folder.mkdir(exist_ok=True)
    jobs, n = [], 0
    for i, page in enumerate(BOOK[stage]):
        for name, _ in page:
            n += 1
            jobs.append((stage, i, n, name))
    have = {}
    if (folder / "page.json").exists():
        for page in json.loads((folder / "page.json").read_text(encoding="utf-8"))["pages"]:
            have.update({p["name"]: p for p in page["panels"]})
    # A panel is made again if it was asked for, if it is missing, or if its number changed.
    todo = [j for j in jobs if not only or j[3] in only or j[3] not in have or not have[j[3]]["layers"][0]["file"].startswith(f"{j[2]:02}_")]
    with Pool(min(6, len(todo))) as pool:
        have.update({j[3]: p for j, p in zip(todo, pool.map(make, todo, chunksize=1))})
    pages = [{"panels": [have[name] for name, _ in page]} for page in BOOK[stage]]
    (folder / "page.json").write_text(json.dumps({"paper": PAPER, "pages": pages}, indent=1), encoding="utf-8")
    used = {l["file"] for page in pages for p in page["panels"] for l in p["layers"]}
    for f in folder.glob("*.png"):
        if f.name not in used:
            f.unlink()
    print(f"{stage}: {n} panels, {len(used)} layers, {sum(f.stat().st_size for f in folder.glob('*.png')) / 1e6:.1f} MB")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2:])
