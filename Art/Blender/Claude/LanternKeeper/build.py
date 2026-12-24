"""Claude's Lantern Keeper: Fenlight's guard-lord, the kind one, and the same man with the half-mended crown.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=looks,<clips>]]
After docs/splashart/18-fenlight.png (the man on the left) with the crown of 03-regicide.png. One rig, two looks: the meshes whose
names start with LK_Kind and LK_Fight belong to one look only, see LOOKS below and in contact.json.
Faces +Y, Z up, his right is +X. True size: 1.93 to the top of his head. The figure is in figure.py, his things in things.py, the
movements in solver.py and poses.py; none of them is a script of its own.
Writes LanternKeeper.fbx, LanternKeeper_Animations.fbx, LanternKeeper.materials.json, LanternKeeper.blend and contact.json.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from keeperkit import *

ROOT = Path(__file__).resolve().parent
start("LK", "a86bff", 71)
lights()
ONLY = next((a[5:].split(",") for a in sys.argv if a.startswith("only=")), None)

LOOKS = {   # what is on in each of them; the pole breaks into the two hooks between the first and the second part of the fight
    "kind": ("LK_Body", "LK_KindFace", "LK_KindCloak", "LK_KindHat", "LK_KindLight", "LK_Pole", "LK_Lantern"),
    "pole": ("LK_Body", "LK_FightFace", "LK_FightCloak", "LK_FightLight", "LK_Pole", "LK_Lantern", "LK_Crown", "LK_CrownLight"),
    "hooks": ("LK_Body", "LK_FightFace", "LK_FightCloak", "LK_FightLight", "LK_Hooks", "LK_Lantern", "LK_Crown", "LK_CrownLight"),
    "crown": ("LK_Body", "LK_FightFace", "LK_FightCloak", "LK_FightLight", "LK_Lantern", "LK_Crown", "LK_CrownLight", "LK_FightShreds"),
}
for step in ("figure.py", "things.py", "solver.py", "poses.py", "measure.py", "finish.py"):
    if (ROOT / step).exists():
        exec(compile((ROOT / step).read_text(encoding="utf-8"), step, "exec"))
if "check" in sys.argv:
    reopened(ROOT, "LanternKeeper", list(HEAD), CLIPS)                       # the exported files open again with everything in them
