"""Claude's Lantern Keeper: Fenlight's guard-lord, the kind one, and the same man with the half-mended crown.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=looks,<clips>] [frames=6] [yaw=35] [check]]
After docs/gameplay/menus/21-keeper.png and docs/splashart/18-fenlight.png. One rig, two looks: the meshes whose names start with
LK_Kind and LK_Fight belong to one look only, see LOOKS below and in contact.json. README.md has the clips and what to know about them.
Faces +Y, Z up, his right is +X; in the FBX that is -Z ahead, Y up. True size: 1.98 to the top of his hair.
figure.py: the man. things.py: what he carries. solver.py: from a pose to all bones, and all that hangs. poses.py, poses2.py: the clips.
measure.py: contact.json. finish.py: export, pictures, checks. None of these is a script of its own. Double/build.py is one: the double.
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
