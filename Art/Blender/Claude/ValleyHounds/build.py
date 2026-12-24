"""Claude's two Hounds: the boss pair of the Lost Valley, the dogs of the person you lost. One build, two dogs.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py -- <dawn|dusk> [preview <folder>]
After docs/gameplay/menus/19-hounds.png: long-haired sighthounds, one gold in the morning light, one violet whose hair
dissolves into teal flames, both with the red collar and the golden pear. Underneath they are the founders' animals: the hare's
shells and open ribs (docs/splashart/05-first-tangle.png), the stag's mended plates. The ribs stay bare: that is where to hit.
houndkit.py: skeleton, shells and locks. body.py and hair.py: the model. clips.py: the movements. outline.py: the first outlines.
Writes HoundDawn or HoundDusk as .fbx, .materials.json and .blend. clips.py writes Hounds_Animations.fbx and contact.json.
Drawn at the size they have in the game: 1.5 high at the withers. Faces +Y, Z up; its right side is +X.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from houndkit import *

DAWN = "dusk" not in sys.argv
NAME = "HoundDawn" if DAWN else "HoundDusk"
PALETTE = dict(plate="f3efe8", lite="fffdf8", old="ddd0c0", seam="efbd58", hoop="a87634", hoop_lit="eec678", hoop_dark="6a4624", sinew="6a4539", dark="2e1f25", nose="4b333a", fur="e2cfb4", fur_deep="c9ae90", fur_lit="f7ead3", rim="ffcb66", claw="7d6450", glow="ffb648", heart="ffb255") if DAWN else \
          dict(plate="4a4c64", lite="6a6c88", old="363649", seam="b4dbe4", hoop="6f7f9c", hoop_lit="cfe4ee", hoop_dark="3b4560", sinew="3f3350", dark="1a1424", nose="231c30", fur="6f5b88", fur_deep="50406a", fur_lit="9079ac", rim="8fc4d2", claw="c9d6de", glow="62f0ea", heart="35dcd2")
STRAP, LEAF_, GOLD, BRASS, BRASS_LIT = (lin(k) for k in ("8c303b", "7f9a3e", "d9a02e", "a87634", "eec678"))
start("DA" if DAWN else "DU", PALETTE["glow"], 31)
heart_material("DA" if DAWN else "DU", PALETTE["heart"])
flame_material("DA" if DAWN else "DU", "2a9aa2")
rig = skeleton(BONES)
_cost, _seen = {}, [0]
def mark(label):
    made = BODY + FLAME + HEART
    _cost[label], _seen[0] = sum(len(p.vertices) - 2 for o in made for p in o.data.polygons) - _seen[0], sum(len(p.vertices) - 2 for o in made for p in o.data.polygons)
for part in ("body.py", "hair.py"):
    exec(compile((ROOT / part).read_text(encoding="utf-8"), part, "exec"))

for o in HEART:
    o.data.materials[0] = toonkit._m["heart"]
pieces = [bound(BODY, NAME + "Body", rig), bound(HEART, NAME + "Heart", rig)] + ([bound(FLAME, NAME + "Flame", rig)] if FLAME else [])
co = [v.co for v in pieces[0].data.vertices]
tris = [sum(len(p.vertices) - 2 for p in o.data.polygons) for o in pieces]
print("MODEL", NAME, "tris", tris, sum(tris), "bones", len(rig.data.bones), {k: [round(f(v[i] for v in co), 3) for f in (min, max)] for i, k in enumerate("xyz")})
known = {g.name for o in pieces for g in o.vertex_groups}
print("COST", _cost)
print("BONES WITH NOTHING ON THEM", [b.name for b in rig.data.bones if b.name not in known])
write(NAME, rig, pieces)
if PREVIEW:
    view, tag_ = Look(rig, pieces[:1], colours=colours_of(NAME)), "dawn" if DAWN else "dusk"
    for name, yaw, at, scale, lift in (("side", 90, (0, -.12, 1.0), 3.3, .10), ("front34", 42, (0, -.05, 1.0), 2.9, .30), ("front", 0, (0, 0, 1.0), 2.4, .16), ("back34", 215, (0, -.1, 1.0), 3.1, .45), ("left", 270, (0, -.12, 1.0), 3.3, .2),
                                       ("head", 58, on_head(0, .10, .0), 1.10, .16), ("flank", 90, (0, -.05, 1.2), 1.25, .12)):
        view.shot(f"{tag_}_{name}", yaw, at, scale, lift)
