"""The people of the Lost Valley: the kite maker, the washer, the miller and the baker. Echoes that repeat their last morning.

Blender 4.2, background, one at a time:
    blender -b --python-exit-code 1 -P build.py -- KiteMaker|Washer|Miller|Baker [draft] [preview <folder> [looks] [clips] [game] [only=<clip>,..] [at=<frame>,..] [yaw=35]]
    blender -b --python-exit-code 1 -P build.py -- Clips
After docs/splashart/04-the-lost.png and 32-the-unfinished.png. Face +Y, Z up, their right is +X, like the Residents.
A person gives <Name>.fbx, <Name>.materials.json and <Name>.blend. All four have the same 43 bones; "Clips" writes what all of them do into
People_Animations.fbx and tells in contact.json what must stand where. "draft" only makes pictures and writes nothing here.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from peoplekit import *

ROOT = Path(__file__).resolve().parent
PEOPLE = {"KiteMaker": "KM", "Washer": "WA", "Miller": "MI", "Baker": "BA"}
option = lambda key, other="": next((a[len(key) + 1:] for a in sys.argv if a.startswith(key + "=")), other)
run = lambda step: exec(compile((ROOT / step).read_text(encoding="utf-8"), step, "exec"), globals())
ALL = {}

if "Clips" in sys.argv:
    begin("VP", 7)
    rig = skeleton(BONES)
    run("moves.py")
    places = {}
    for WHO in PEOPLE:
        for d in (TRACK, LOOPS, POSES):
            d.clear()
        run("clips.py")
        for c, shown in TRACK.items():
            last = len(shown) - 1
            ALL[clip_name(c)] = one = dict(frames=last, seconds=round(last / 30, 3), loop=c in LOOPS, what=NOTE[c])
            thing = next((v for v in WHERE.values() if isinstance(v, dict) and "bone" in v), None)
            hold = thing["bone"] if thing else ""
            if hold and c not in ("TurnHead", "Fade", "Rest", "ReachCrank"):
                s, q = hold[-1], SIDE_[hold[-1]]
                one["carries"] = hold
                one["carried"] = [[f, *(round(v, 3) for v in shown[f][hold] @ m_(GRIP, q))] for f in sorted({*range(0, last + 1, 6), last})]
        places[WHO] = dict(WHERE)
    export(ROOT / "People_Animations.fbx", rig, [rig], True)
    (ROOT / "contact.json").write_text(json.dumps(dict(
        about="Metres from the spot between the feet: to their right, ahead, up. Frames count from 0, 30 a second. carried: frame and the place of the carrying bone.",
        bones=dict(head=["neck", "head"], carry_right="hold_r", carry_left="hold_l", light_that_drifts=list(SHREDS)), people=places, clips=ALL), indent=1) + "\n", encoding="utf-8")
    print("CLIPS", len(ALL), sum(c["frames"] for c in ALL.values()), "bones", len(rig.data.bones))
else:
    WHO = next(a for a in sys.argv if a in PEOPLE)
    for step in (WHO.lower() + ".py", "moves.py", "clips.py"):
        run(step)
    made = finish_person(ROOT, WHO, PEOPLE[WHO], rig)
    if PREVIEW:
        PREVIEW.mkdir(parents=True, exist_ok=True)
        run("pictures.py")
