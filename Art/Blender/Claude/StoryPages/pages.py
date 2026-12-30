"""
Puts drawn panels together into <Stage>/page.json, in the order of boards.py.  <blender's python> pages.py <Stage> ...
"""
import json
import sys
import tempfile
from pathlib import Path

from boards import BOARDS
from book import OUT, PAPER

for stage in sys.argv[1:] or list(BOARDS):
    folder, have = OUT / stage, {}
    if (folder / "page.json").exists():
        have = {p["name"]: p for page in json.loads((folder / "page.json").read_text(encoding="utf-8"))["pages"] for p in page["panels"]}
    for part in (Path(tempfile.gettempdir()) / "echo-comics" / "parts").glob(f"{stage}_*.json"):
        p = json.loads(part.read_text(encoding="utf-8"))
        have[p["name"]] = p
    for page in BOARDS[stage]:                              # how it comes and how long it plays needs no new drawing
        for n, how in page:
            if n in have:
                have[n].update(enter=how["enter"], seconds=how["seconds"], shake=how.get("shake", 0.), sound=how.get("sound", ""))
                have[n].pop("asks", None)
                if how.get("asks"):
                    have[n]["asks"] = True
    missing = [n for page in BOARDS[stage] for n, _ in page if n not in have or not (folder / have[n]["layers"][0]["file"]).exists()]
    pages = [{"panels": [have[n] for n, _ in page if n not in missing]} for page in BOARDS[stage]]
    (folder / "page.json").write_text(json.dumps({"paper": PAPER, "pages": [p for p in pages if p["panels"]]}, indent=1), encoding="utf-8")
    used = {l["file"] for page in pages for p in page["panels"] for l in p["layers"]}
    if not missing:
        for f in folder.glob("*.png"):
            if f.name not in used:
                f.unlink()
    print(f"{stage}: {len(used)} layers, {sum((folder / f).stat().st_size for f in used) / 1e6:.1f} MB", f"MISSING {missing}" if missing else "")
