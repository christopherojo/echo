"""
The pictures of the credits that no story page has: the bosses whom nobody draws there, and you two side by side for the thanks. Drawn
as the pages are, with the same figures, lands, light and ink (StoryPages).

  blender -b --factory-startup -P bosses.py -- [name ...] [draft]

Writes the layers of <name> into Panels/ and what is in them into Panels/<name>.json. Then reel.py.
"""
import json
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE.parent / "StoryPages")]
sys.dont_write_bytecode = True

import numpy as np

import inkkit as ink
import scenes
import stagekit
from boards import BOARDS
from journey import stand, warmly
from memories import remembered_as
from scenes import GOLD, TEAL, VIOLET, crown, friend, guard, lit, look, scene, sky, slung, stick, V

stagekit.CAST["Machine"] = "../Saltcoast/CustomsMachine/CustomsMachine.blend"
scenes.LANDS["Mill"] = dict(file="MillCourt/MillCourt.blend", paint=dict(water="5fb0c8"), haze=("f0d8e4", .5, 20, 70), sun=(3.5, "ffe6c0"), air=("c0ccf0", .85))
scenes.LANDS["Customs"] = dict(file="SaltcoastLand2/SaltcoastLand2.blend", paint=dict(water="4fa3c4", mirror=.35), haze=("dfe8f6", .7, 40, 300), sun=(3.4, "ffe6c0"), air=("bcd0f2", .85))

NAMES = "hare", "machine", "heron", "hounds", "double", "keeper", "two"
BOARDS["Reel"] = [[(n, dict(corners=[(0, 0), (960, 0), (960, 540), (0, 540)], enter="fade", seconds=4., ink=0.)) for n in NAMES]]


@scene("Reel", "hare", "Mill")
def the_hare(p, s):
    """Up on its hind legs in its court, fists ready."""
    s.without("MC_LowWall", "MC_GatePost", "MC_Wheel")
    p.eye(s, (3.0, 8.0, 1.5), (0, 0, 2.05), 43)
    lit(s, "Mill", 50, 34, 1.05)
    h = stand(s, s.cast("Hare").clip("Box", share=.3), 0, 0)
    h.look((2.6, 7.6, 0), 16)
    p.back([h], sky=sky(p, "ffe2d2", "9cc4ee", "fff4ec", .6, .8, 4), haze=("f6d6e2", .6, 14, 44))
    p.glow("ffe6b8", ((-3, -9, 5), .40, .45))
    p.people([h], come=(0, 0, 1.05))
    p.drift("petal", 30, "ffc6e0", .012, 4)


@scene("Reel", "machine", "Customs")
def the_machine(p, s):
    """The bell in its chest, the plate before it."""
    x, y = -12., -365.5
    z = s.ground(x, y)
    p.eye(s, (x + 2.7, y + 6.1, z + 1.1), (x, y, z + 1.45), 42)
    lit(s, "Customs", 46, 34, 1.)
    m = stand(s, s.cast("Machine").clip("Brace", share=.6), x, y)
    m.look((x + 2.4, y + 6, 0), 20)
    p.back([m], sky=sky(p, "ffe6cc", "7fb4e6", "ffffff", .6, .8, 7))
    p.people([m], come=(0, 0, 1.05))
    p.drift("mote", 40, "ffe6b0", .006, 4, add=True)


@scene("Reel", "heron", "Fen")
def the_heron(p, s):
    """High over the lake, the lamp in its breast, wings open."""
    p.eye(s, (9, -2, 6.5), (-.8, -27, 7.6), 46)
    lit(s, "Fen", 62, 24, 1.05)
    h = s.cast("Heron").clip("Buffet", share=.45).at(-.5, -27.0, .2, size=1.15)
    h.look((10, 0, 0), 24)
    p.back([h])
    p.glow("ffc070", ((-10, -60, 5), .32, .28))
    p.people([h], come=(0, 0, 1.04))
    p.drift("mote", 60, "ffe08a", .006, 4, add=True)


@scene("Reel", "hounds", "Valley")
def the_hounds(p, s):
    """Both at once, dawn and dusk, coming."""
    x, y = -4., -204.
    z = s.ground(x, y)
    p.eye(s, (x + .2, y + 5.4, z + .75), (x, y, z + 1.05), 50)
    lit(s, "Valley", 40, 28, 1.0)
    a = stand(s, s.cast("Dawn").clip("Creep", share=.3), x - 1.25, y + .7)
    b = stand(s, s.cast("Dusk").clip("Run", share=.35), x + 1.25, y - .5, .1)
    a.look((x + .3, y + 7, 0), -18), b.look((x, y + 7, 0), 22)
    p.back([a, b], after=lambda q: ink.grade(q, expose=.92))
    p.glow("e8d8ff", ((x, y - 2, z + 1.6), .34, .45))
    p.people([b], come=(.01, 0, 1.03))
    p.people([a], come=(-.01, 0, 1.06))
    p.drift("petal", 26, "ffc6e8", .010, 4)


@scene("Reel", "double", "Capital")
def the_double(p, s):
    """Your own outline, all of it violet: what the land believes you did."""
    x, y = 0., -219.5
    z = s.ground(x, y)
    p.eye(s, (x + 1.2, y + 4.4, z + 1.05), (x, y, z + 1.20), 44)
    lit(s, "Capital", 60, 30, .8)
    s.without("OC_Crown")
    d = guard(s, ghost="8a4dff").clip("Heavy_Charge", share=.7).at(x, y, z)
    d.look((x + 1.2, y + 5, 0), 10)
    p.back([d], lambda q: ink.grade(remembered_as(q), expose=.95), come=(0, 0, 1.05))
    p.glow("8f45ff", ((x, y - 1, z + 1.3), .36, .60), alpha=(.1, 1))
    p.people([d], lambda q: ink.grade(q, expose=1.12), come=(0, 0, 1.06), outer=2.1)
    p.glow("e6d2ff", (d.spot("Head"), .07, .55), (d.spot("spine_03"), .16, .35))
    p.drift("splinter", 46, "d7b6ff", .012, 5)


@scene("Reel", "keeper", "Capital")
def the_keeper(p, s):
    """The last one: he, small, with his lantern, and over him the echo he has become."""
    x, y = 0., -219.5
    z = s.ground(x, y)
    p.eye(s, (x + .6, y + 6.4, z + .9), (x, y, z + 2.15), 50)
    lit(s, "Capital", 50, 30, .72)
    s.without("OC_Crown")
    s.sun(2.2, "c9a0ff", 165, 38)
    k = friend(s).clip("FightIdle", share=.3).at(x - .2, y + 1.2, z)
    k.look((x + .6, y + 7, 0), -14)
    e = friend(s, ghost="9a55ff").clip("CrownOpen", share=.75).at(x + .2, y - 2.6, z - .4, size=2.5)
    e.look((x + .6, y + 7, 0), 4)
    p.back([k], lambda q: ink.grade(remembered_as(q), expose=.80), come=(0, 0, 1.05))
    p.glow("8f45ff", ((x, y - 2, z + 3.2), .46, .85), alpha=(.2, 1))
    p.people([e], lambda q: ink.grade(q, expose=1.10), come=(0, .01, 1.03), alpha=(.2, .92), outer=2.1)
    p.glow("d9b8ff", (e.spot("chest"), .20, .30), alpha=(.2, 1))
    warmly(p, s, k, come=(0, 0, 1.06))
    p.drift("splinter", 50, "d7b6ff", .012, 5)


@scene("Reel", "two", "Waking")
def the_two(p, s):
    """You two, side by side, going on."""
    x, y = 0., -14.
    z = s.ground(x, y)
    p.eye(s, (x, y + 4.3, z + 1.05), (x, y, z + 1.22), 46)
    lit(s, "Waking", 130, 22, 1.05)
    s.sun(1.6, "ffe0c0", -30, 30)
    a = slung(s, guard(s).clip("Guard_Idle").at(x + .46, y, z).look((x, y + 6, 0), -8))
    b = slung(s, guard(s, True).clip("Guard_Idle", share=.5).at(x - .46, y - .05, z).look((x, y + 6, 0), 8))
    a.nod(0, 12), b.nod(0, -6)
    p.back([a, b])
    p.glow("ffe2b0", ((x, y - 6, z + 2.4), .46, .60))
    p.people([a, b], come=(0, 0, 1.05))
    p.drift("petal", 30, "ffd2e6", .010, 4)


if __name__ == "__main__":
    args = [a for a in sys.argv[sys.argv.index("--") + 1:] if a != "draft"] if "--" in sys.argv else []
    folder = HERE / "Panels"
    folder.mkdir(exist_ok=True)
    now, s = None, None
    for name in sorted(args or NAMES, key=lambda n: scenes.BOOK["Reel", n][0]):
        t = time.time()
        land, make = scenes.BOOK["Reel", name]
        if s is None or land != now:
            s, now = scenes.opened(land), land
        s.clear()
        p = scenes.Board("Reel", name)
        make(p, s)
        for old in folder.glob(f"{name}_?.png"):
            old.unlink()
        (folder / f"{name}.json").write_text(json.dumps(p.write(folder)), encoding="utf-8")
        print(f"DRAWN {name}: {len(p.layers)} layers, {time.time() - t:.0f} s", flush=True)
