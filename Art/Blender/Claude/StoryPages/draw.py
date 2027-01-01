"""
Draws panels and writes their layers.  blender -b --factory-startup -P draw.py -- <Stage> [panel ...] [draft]
Afterwards  <blender's python> pages.py <Stage>  puts them together into page.json.
"""
import json
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.dont_write_bytecode = True
import scenes
from boards import BOARDS
from book import OUT
from inkkit import HERE
from stagekit import TEMP

for module in ("opening", "reign", "years", "flight", "journey", "memories", "kings_a", "kings_b", "kings_c", "last", "endings", "statues"):
    if (HERE / f"{module}.py").exists():
        __import__(module)

args = [a for a in sys.argv[sys.argv.index("--") + 1:] if a != "draft"]
stages = [a for a in args if a in BOARDS]
names = [a for a in args if a not in BOARDS]
jobs = [(scenes.BOOK[stage, name][0] or "", stage, name) for stage in stages for page in BOARDS[stage] for name, _ in page if (stage, name) in scenes.BOOK and (not names or name in names)]
(TEMP / "parts").mkdir(parents=True, exist_ok=True)
now, s = None, None
for land, stage, name in sorted(jobs, key=lambda j: j[0]):
    t = time.time()
    if s is None or land != now or not land:
        s, now = scenes.opened(land or None), land
    s.clear()
    panel = scenes.Board(stage, name)
    scenes.BOOK[stage, name][1](panel, s)
    folder = OUT / stage
    folder.mkdir(parents=True, exist_ok=True)
    for old in folder.glob(f"{name}_?.png"):
        old.unlink()
    (TEMP / "parts" / f"{stage}_{name}.json").write_text(json.dumps(panel.write(folder)), encoding="utf-8")
    print(f"DRAWN {stage}/{name}: {len(panel.layers)} layers {panel.w}x{panel.h}, {time.time() - t:.0f} s", flush=True)
