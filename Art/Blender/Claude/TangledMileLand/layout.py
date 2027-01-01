"""Writes docs/gameplay/tangled-mile/layout.json: every place the game's code needs on this land.  <Blender>/4.2/python/bin/python layout.py"""
import json
import sys
from math import atan2, cos, degrees, hypot, radians, sin
from pathlib import Path
ROOT = Path(__file__).resolve().parent
sys.path[:0] = [str(ROOT), str(ROOT.parent)]
import numpy as np
import land
OUT = ROOT.parents[3] / "docs/gameplay/tangled-mile/layout.json"

def floor(x, z):
    g, gy = (float(v) for v in land.walk(x, z))
    f, fy = (float(v) for v in land.in_air(x, z)[:2])
    return fy if f > g else gy
r2 = lambda v: [round(float(k), 2) for k in v]
def at(x, z, up=0.):
    return r2((x, floor(x, z) + up, z))
yaw = lambda dx, dz: round(degrees(atan2(dx, dz)) % 360, 1)              # Unity's: 0 north, 90 east
def along(nodes, x=None, z=None):
    """The place on a line where it crosses this x or z, and the way it goes there (unit x, z)."""
    line = land.curve(nodes, .1)
    k = int(np.argmin(np.abs(line[:, 0] - x) if x is not None else np.abs(line[:, 1] - z)))
    k = min(max(k, 1), len(line) - 2)
    d = line[k + 1] - line[k - 1]
    n = hypot(d[0], d[1])
    return line[k], (d[0] / n, d[1] / n)
def pair(nodes, off, **where):
    p, d = along(nodes, **where)
    left, right = (p[0] - d[1] * off, p[1] + d[0] * off), (p[0] + d[1] * off, p[1] - d[0] * off)
    return {"at": r2((p[0], p[2], p[1])), "yaw": yaw(*d), "left": r2((left[0], p[2], left[1])), "right": r2((right[0], p[2], right[1]))}
def box(x0, x1, z0, z1, **more):
    return {"min": [x0, z0], "max": [x1, z1], **more}

R = land.ROADS
L = {
    "about": "The Tangled Mile. Unity coordinates [x, y, z] in metres: x east, y up, z north; yaw in degrees, 0 looks north, 90 east. Written by Art/Blender/Claude/TangledMileLand/layout.py from land.py; what each entry means: LAYOUT.md.",
    "scene": {"name": "TangledMile", "fbx": "Art/Blender/Claude/TangledMileLand/FBX", "places": "Art/Blender/Claude/TangledMileLand/FBX/places.json"},
    "arrival": {"at": at(-54, -5.6), "yaw": 90, "spawns": [at(-53.4, -5), at(-53.4, -6.8), at(-55, -4.6), at(-55, -6.8)], "door": [-58.6, 7., -5.6]},
    "checkpoints": [
        {"name": "Hollow", "at": at(-30, 4.4), "yaw": 90, "area": {"at": at(-29, 0), "radius": 6.5}},
        {"name": "Court", "at": at(30.4, 25.4), "yaw": 0, "area": {"at": at(34.4, 21.6), "radius": 3.5}},
        {"name": "Start", "at": at(22.4, 31.2), "yaw": 270, "area": {"at": at(20.6, 34.4), "radius": 4.5}},
    ],
    "hollow": {"at": at(-26, 0), "radius": 7.6, "courier": [at(-30.5, 1.2), at(-24, 1.4), at(-18, 2), at(-12.5, 2), [-9.3, 2.3, 2.], at(-5.9, 2), at(-1, 2.6), at(3, 4.8), at(4.9, 9)],
               "courier_jump": {"from": 3, "pushed": 4, "lands": 5}, "starts_when_within": 7.},
    "gap": {"near": at(-12.05, 2), "far": at(-6.55, 2), "near_edge": [[-12., 0., -1.], [-12., 0., 5.]], "far_edge": [[-6.6, 1.5, 0.6], [-6.6, 1.5, 3.4]], "yaw": 90, "width": 5.4, "rise": 1.5,
            "spring": at(-16.2, 4.2), "sign": at(-14.2, 4.3, 2.6), "done": {"at": at(-3.4, 2), "radius": 3.2},
            "side_ledge": {"at": at(-12.4, 13.2), "radius": 2.1, "gap": 6.05, "spring": at(-13.5, 14.2)}},
    "snatchers": {"lane": [at(3.6, 5.6), at(4.7, 8), at(5, 12), at(5.3, 15), at(6.4, 18)], "half_width": 1.6, "pairs": [pair(land.TOLANE, 1.95, z=z) for z in (8.4, 11.1, 13.8)],
                  "stand": at(2.4, 4.4), "spring": at(-.6, 5.2), "sign": at(1.6, 6.4, 2.4), "done": {"at": at(8.6, 20), "radius": 3.2}, "holds_echo_seconds": 4},
    "knot": {"at": None, "yaw": None, "wide": 4.6, "tall": 2.6, "deep": 1.6, "stand": at(16.2, 18.1), "spring": at(13.4, 20.4), "sign": at(16.4, 20.2, 2.4), "solid": None, "done": {"at": at(23.6, 14.6), "radius": 2.2}},
    "hammers": {"plate": at(34, 11.2), "plate_radius": 1.3, "pair": [{"at": at(30.5, 11.2), "yaw": 90, "falls": "east"}, {"at": at(37.5, 11.2), "yaw": 270, "falls": "west"}],
                "up_degrees": -14, "down_degrees": 76, "strikes_at": [34., 8.75, 11.2], "spring": at(36.4, 7.9), "sign": at(34, 14.4, 2.7),
                "gate": {"at": at(34, 17.8), "yaw": 0, "wide": 3.5, "tall": 3.1, "sinks": 3.3}, "done": {"at": at(34.4, 21), "radius": 2.6}},
    "court": {"middle": at(37, 31), "radius": 11.5, "begins": {"at": at(37, 30), "radius": 7.5},
              "foes_from": [{"name": "post house door", "at": at(36.2, 41.2), "yaw": 180}, {"name": "broken stable, west", "at": at(28, 37.6), "yaw": 130}, {"name": "yard door, east", "at": at(47.4, 28.6), "yaw": 270},
                            {"name": "wagon, south-east", "at": at(43.6, 22.4), "yaw": 320}, {"name": "from the wall, north-east", "at": at(42.4, 37.2), "yaw": 220}],
              "foes_stand": [at(37, 35.5), at(32.4, 33), at(41.6, 32.6), at(39.8, 27.4), at(34.4, 27.6)], "spring": at(44.8, 32.8),
              "ways": {"in": {"at": at(34.3, 20.2), "yaw": 0, "wide": 4.6}, "on": {"at": at(26.4, 33.1), "yaw": 290, "wide": 5.4}}},
    "course": {
        "start": {"area": {"at": at(16.2, 34.5), "size": [4.2, 5.2]}, "waits_at": [at(15.1, 33.2), at(15.1, 35.8), at(16.9, 33.2), at(16.9, 35.8)], "gate": {"at": at(13.6, 34.5), "yaw": 270, "wide": 5.2, "tall": 1.5, "sinks": 1.7},
                  "lamps": [at(17.9, 38.1, 2.9), at(16.3, 38.3, 2.9), at(14.7, 38.4, 2.9)], "spring": at(22.6, 37.8), "mark_post": at(19.8, 30.3), "sign": at(20, 39, 3.)},
        "clock": {"main": at(14., 41.4, 3.), "at_bell": [14.2, 21.4, 56.4], "along": [[-4, 14.4, 40.6], [-31, 15.8, 41.6], [-56, 16.8, 42.4], [-74, 18.2, 51.], [-58, 19.4, 61.6], [-29, 21., 61.2], [-4, 22.6, 58.6]], "size": 1.6},
        "places": [], "ways": {}, "moving": [], "knot": None, "snatchers": [], "springs": [], "hurdles": [],
        "gaps": [],
        "fork": {"at": at(-62.2, 36.4), "short": "over Q1, two pushes in a row, each 5.6 m wide and 1.4 m up", "long": "round by the old post tower"},
        "bell": {"at": at(21., 51.6), "ring_from": {"at": at(19.6, 51.4), "radius": 2.2}, "swings": "TM_Bell under TM_BellPost"},
        "slide": {"path": [], "seconds": 3, "on": None},
    },
    "exit": {"gate": {"at": at(18.6, 59.4), "yaw": 0, "wide": 4.2, "tall": 3.4, "sinks": 3.6}, "seals": [], "arch": {"at": at(26.3, 70.8), "yaw": 32}, "trigger": {"at": at(28, 73.4), "size": [5, 3, 3], "yaw": 32}, "leads_to": "Ashforge"},
    "signs": {"note": "Middle of the picture; they look south. Same places as in the lessons above.", "move_6": None, "move_7": None, "move_8": None, "move_9": None},
    "camera": {"looks": "north (yaw 0), 29 degrees down, 20.5 m away, as on every stage", "views": [
        {"name": "Arrival", "at": at(-50, -6.6), "pitch": 9, "distance": 24, "below": .56, "inner": 2.5, "outer": 7.5, "why": "the whole course hangs over the basin, the three arches behind it"},
        {"name": "Hollow", "at": at(-22, 1), "pitch": 20, "distance": 23, "below": .5, "inner": 3.5, "outer": 9, "why": "the courier's run and the gap in one picture"},
        {"name": "Hammers", "at": at(34, 11.2), "pitch": 31, "distance": 21, "below": .3, "inner": 4, "outer": 8, "why": "both hammers and the gate"},
        {"name": "Court", "at": at(37, 31), "pitch": 36, "distance": 27, "below": .15, "inner": 8, "outer": 13, "why": "room for the fight"},
        {"name": "Start", "at": at(17, 34.5), "pitch": 16, "distance": 25, "below": .55, "inner": 3.5, "outer": 7, "why": "lamps, clock, and the bell right above"},
        {"name": "Fork", "at": at(-62.2, 37), "pitch": 33, "distance": 27, "below": .45, "inner": 4, "outer": 11, "why": "both ways at once"},
        {"name": "Bell", "at": at(18.5, 52), "pitch": 15, "distance": 23, "below": .5, "inner": 4, "outer": 8, "why": "the gate with its seals and the three arches"}],
        "pull_back": [box(-82, 12, 28, 62, distance=25, why="the whole course: a runner sees one piece further")]},
    "falls": {"note": "Whoever is inside a box and under its y has fallen. Boxes are tested in this order, the first that holds the place counts.",
              "boxes": [box(-100, 11, 27, 63, y=4.), box(10.5, 30, 41, 47.5, y=5.), box(-20, -5.6, 5.5, 20, y=-4.5), box(-100, 70, -40, 90, y=-5.)]},
    "seals_to_find": [
        {"name": "beside the gap", "at": at(-11.4, 13.8, .55), "needs": "a push over 6 m"},
        {"name": "behind the snatchers", "at": at(1.1, 19.9, .55), "needs": "to turn round once through"},
        {"name": "on the court's wall", "at": [42.9, 10.85, 40.1], "needs": "up over the crates and along the wall"},
        {"name": "behind the tower's wall", "at": at(-82.3, 47.5, .55), "needs": "a jump off the long way"},
        {"name": "the lost stone", "at": at(-74.3, 60.4, .55), "needs": "a jump off the long way"}],
    "lamps": {"warm": [], "violet": []},
    "modules": {},
}
p, d = along(land.TOKNOT, x=20.4)
L["knot"].update(at=r2((p[0], p[2], p[1])), yaw=yaw(*d) + 18, solid={"at": r2((p[0], p[2] + 1.4, p[1])), "size": [5.6, 2.8, 1.5], "yaw": yaw(*d) + 18})
S = L["signs"]
S["move_6"], S["move_7"], S["move_8"], S["move_9"] = L["gap"]["sign"], L["snatchers"]["sign"], L["knot"]["sign"], L["hammers"]["sign"]

C = L["course"]
C["snatchers"] = [pair(R["R1"], 2.3, x=x) for x in (.4, -2.4, -5.2, -8.)]
p, d = along(R["R2"], x=-20.2)
C["knot"] = {"at": r2((p[0], p[2], p[1])), "yaw": yaw(*d) + 32, "wide": 4.8, "tall": 2.6, "deep": 1.6, "solid": {"at": r2((p[0], p[2] + 1.4, p[1])), "size": [5.8, 2.8, 1.5], "yaw": yaw(*d) + 32}}
def place(name, x, z, way, size, short=True, long=True):
    C["places"].append({"name": name, "at": at(x, z), "yaw": yaw(*way), "radius": size, "short": short, "long": long})
place("start", 15.1, 34.5, (-1, 0), 2.6); place("R1", 2.2, 34., (-1, -.2), 2.6); place("R2", -16.2, 35., (-1, .3), 2.4); place("R2 behind the knot", -24.2, 35.6, (-1, 0), 2.2)
place("R3", -38.8, 34.5, (-1, -.2), 2.5); place("R4", -51.2, 35.2, (-1, .2), 2.5); place("fork", -62.2, 36.4, (0, 1), 2.8)
place("Q1", -62.4, 46.5, (0, 1), 1.8, long=False); place("R5", -69.2, 37.6, (-1, .6), 2.2, short=False); place("tower", -76, 46, (0, 1), 3.4, short=False); place("R6", -74.6, 53, (.7, .7), 2., short=False)
place("ledge", -62.2, 56.4, (1, 0), 2.8); place("R7", -43.2, 56.7, (1, -.2), 2.4); place("R8", -20, 53.6, (1, -.2), 2.4); place("R9", -4.8, 52.8, (1, .1), 2.4); place("headland", 10.4, 52.2, (1, 0), 2.6); place("bell", 18.5, 51.5, (1, 0), 3.)
def way(*names):
    out = []
    for n in names:
        nodes = R.get(n) or getattr(land, n, None)
        out += [r2((q[0], q[2], q[1])) for q in land.curve(nodes, 2.2)] if nodes else [r2((n[0], n[1], n[2]))]
    return out
go = ["SETOUT", "R1", "R2", ((-31.3, 11.1, 35)), "R3", "R4"]
back = ["ALONG", "R7", (-31.1, 16.1, 55.), (-25.3, 16.3, 54.5), "R8", "R9", "HOMEWARD", (19.6, 18.6, 51.4)]
def line(names):
    out = []
    for n in names:
        nodes = (R.get(n) or getattr(land, n)) if isinstance(n, str) else None
        out += [r2((q[0], q[2], q[1])) for q in land.curve(nodes, 2.2)] if nodes else [r2(n)]
    return out
short, long = line(go) + [at(-62.4, 38.6), at(-62.4, 46.5), at(-62.4, 54.4)] + [q for q in line(back) if not (q[0] < -61 and q[2] > 50)], line(go + ["R5", (-76, 12.8, 46), "R6"] + back)
C["ways"] = {"short": short, "long": long}
length = lambda w: round(sum(hypot(b[0] - a[0], b[2] - a[2]) for a, b in zip(w, w[1:])), 1)
C["length"] = {"short": length(short), "long": length(long)}
for name, (a, b, seconds, phase) in land.MOVING.items():
    C["moving"].append({"name": name, "from": r2(a), "to": r2(b), "seconds": seconds, "phase": phase, "size": [land.MOVING_SIZE[0], .9, land.MOVING_SIZE[1]], "fbx": "TM_Moving", "note": "the middle of its top; eased at both ends; sounds and starts with the start gate, so that every run is alike"})
C["springs"] = [at(11.4, 36.4), at(-10., 34.6), at(-24.6, 37.), at(-58.4, 38.4), at(-60.4, 58.4), at(-42.6, 58.1), at(-13.4, 54.2)]
C["hurdles"] = [{"at": at(-54.8, 36.1), "yaw": 280, "tall": .7, "long": 4.8}, {"at": at(-1., 53.2), "yaw": 88, "tall": .7, "long": 4.6}]
C["gaps"] = [
    {"name": "A", "from": at(10.05, 34.5), "to": at(3.85, 34.4), "width": 6.1, "rise": 0, "push": "quicker", "else": "over the stone A1 north of it"},
    {"name": "R1 R2", "from": at(-11.35, 33.4), "to": at(-14.45, 34.4), "width": 3.2, "rise": 0, "push": "no need"},
    {"name": "M1", "from": at(-25.45, 35.4), "to": at(-37.15, 34.8), "width": 11.6, "rise": .1, "push": "quicker", "else": "ride the moving piece M1"},
    {"name": "R3 R4", "from": at(-46.55, 34.2), "to": at(-49.65, 34.8), "width": 3.1, "rise": 0, "push": "no need"},
    {"name": "short 1", "from": at(-62.4, 39.05), "to": at(-62.4, 44.85), "width": 5.6, "rise": 1, "push": "only"},
    {"name": "short 2", "from": at(-62.4, 48.15), "to": at(-62.4, 53.95), "width": 5.6, "rise": 1, "push": "only"},
    {"name": "B", "from": at(-51.05, 57), "to": at(-44.85, 57), "width": 6.1, "rise": .1, "push": "quicker", "else": "over the great root W1 north of it"},
    {"name": "M2 M3", "from": at(-34.65, 55.2), "to": at(-21.55, 54), "width": 13., "rise": 1.4, "push": "quicker", "else": "over the two rising pieces M2 and M3"},
    {"name": "R8 R9", "from": at(-9.45, 52.4), "to": at(-6.35, 52.6), "width": 3., "rise": 0, "push": "no need"},
    {"name": "headland", "from": at(4.55, 52.8), "to": at(7.85, 52.4), "width": 3.3, "rise": .2, "push": "no need"}]
C["slide"]["path"] = [[22.4, 18.65, 47.4], [24.2, 17.2, 45.4], [25., 14.6, 43.2], [24.6, 11.8, 41.2], [23., 9.6, 39.2], [21.4, 8.65, 37.2]]
C["slide"]["light"] = {"at": [21.4, 9.15, 37.], "yaw": 0}
C["slide"]["on"] = {"at": at(22, 47.6), "radius": 1.5}
L["exit"]["seals"] = [{"name": n, "at": [x, 24.55, 58.35], "yaw": 0, "fbx": f"TM_Seal{n.title()}"} for n, x in (("bronze", 16.9), ("silver", 18.6), ("gold", 20.3))]
BUILT_ = ROOT / "FBX/places.json"                                       # the lanterns as build.py set them
L["lamps"]["warm"] = json.loads(BUILT_.read_text(encoding="utf-8"))["lamps"] if BUILT_.exists() else []
L["lamps"]["violet"] = [[-9.3, -3., 6.], [5, 3.4, 11.], [20.4, 6.4, 18.4], [-4, 6.5, 36.], [-20.2, 11.8, 37.4], [-31, 6, 37], [-52, 7.5, 38], [-62.4, 9.5, 46.5], [-76, 9.5, 47], [-48, 11.5, 60], [-28, 11.5, 55], [-8, 13, 54], [16, 13.6, 45], [27.5, 23, 73]]
M = L["modules"]
def module(name, what, pivot="0, 0, 0: lay it at the origin"):
    M[name] = {"what": what, "pivot": pivot}
module("TM_Land", "the ground: what one sees and stands on (MeshCollider)")
module("TM_Land_Road", "the road in the air, with its undersides (MeshCollider; named so that PlaceModules gives it one)")
module("TM_Cliff", "rock broken from the ground"); module("TM_Stone", "paving, walls, post house, arches, tower"); module("TM_Root", "the great roots and wires that carry the road"); module("TM_Plants", "grass, dead trees, cloth")
module("TM_Light", "lanterns"); module("TM_Glow", "the network's light: veins, pools in the basin"); module("TM_Far", "mountains beyond, Ashforge's smoke"); module("TM_Sky", "the sky"); module("TM_Cloud", "mist in the basin")
module("TM_Rail", "never shown: the edge of the ground as collision, for CliffEdgeBuilder; left open at every gap and along the course")
module("TM_SnatcherBase", "the stump of a snatcher, stays", "on the floor; +z along the lane, +x towards the lane's middle")
module("TM_SnatcherArm", "its lower half", "the hinge, 0.35 over the floor; +x towards the lane's middle, +y up. Turn it round z: +22 open (leans away), -38 shut")
module("TM_SnatcherTip", "its upper half with the claw, a child of the arm", "the second hinge, at (0, 1.45, 0) of the arm. Turn it round z: +30 open, -62 shut")
module("TM_Knot", "the knot over the way, whole", "on the floor in its middle; +z the way one goes, x across"); module("TM_KnotBent", "the same, bent by a blow (1.1 m along +z)", "as TM_Knot")
module("TM_KnotBroken", "what stays at both sides once it is broken; the way is free", "as TM_Knot"); module("TM_KnotPiece", "one torn piece with a small green core, to throw about (five of them, turned)", "its middle")
module("TM_KnotCore", "its green core; own glowing material", "its middle; sits at (0, 1.35, -0.15) of the knot, at (0, 1.15, 0.9) of the bent one")
module("TM_HammerPost", "the trestle a hammer hangs in, stays", "on the floor under its axle; +z towards the plate"); module("TM_Hammer", "the hammer: shaft and head", "its axle, 1.05 over the floor of the post; stands along +y, falls towards +z: turn it round x, -14 raised, +76 struck")
module("TM_Plate", "the plate one stands on", "on the floor, its middle; sinks 0.08"); module("TM_HammerGate", "the leaf of the gate behind the hammers", "on the floor, its middle; x across; sinks"); module("TM_StartGate", "the bar the runners wait behind", "on the floor, its middle; x across; drops")
module("TM_StartLamp", "one of the three start lamps, glass only", "its middle"); module("TM_ExitGate", "the leaf of the gate to Ashforge", "on the floor, its middle; x across; sinks")
module("TM_SealBronze", "seal over the exit gate", "its middle, its face to -z, 1.3 m wide"); module("TM_SealSilver", "the same in silver", "as TM_SealBronze"); module("TM_SealGold", "the same in gold", "as TM_SealBronze")
module("TM_Moving", "a moving piece of road, 3.6 by 3.4 (BoxCollider: size 3.6, 0.9, 3.4, centre y -0.45)", "the middle of its top"); module("TM_BellPost", "the post the bell hangs in, stays", "on the floor, its middle"); module("TM_Bell", "the couriers' bell", "its yoke, at (0, 2.55, 0) of the post; swings round z")
module("TM_MarkPost", "the post for the runners' marks: three rows of pegs, one row for each medal", "on the floor, its middle; its face to -z"); module("TM_Milestone", "a couriers' milestone", "on the floor"); module("TM_ClockBoard", "the frame the clock hangs in, 5.4 by 1.9", "the middle of the board; its face to -z")
module("TM_RootBridge", "roots grown side by side into a bridge: 6.7 long, 2.6 wide, flat on top, at most 0.6 below; made to be grown by scaling z from 0 to 1", "the near end, middle of the top; +z along the way")
module("TM_Hurdle", "one thick root across the road: 4.8 along x, 0.7 high and deep, both ends in the ground", "on the floor, its middle; +z the way one runs")
module("TM_SlideLight", "three green leaves above each other that point up: 1.2 high, 0.5 wide, all TM_core", "the lower end; its face to -z")
module("TM_CourierSeal", "what is to be found: a lead stamp on a ribbon, 0.5 high", "its middle"); module("TM_PostHorn", "a post horn, 0.6 wide", "its middle")
OUT.write_text(json.dumps(L, indent=1), encoding="utf-8")
print("length", C["length"], "->", OUT)
bad = [(n, v) for n, v in (("checkpoint " + c["name"], c["at"]) for c in L["checkpoints"]) if float(land.walk(v[0], v[2])[0]) < .5]
def inside(v): return max(float(land.walk(v[0], v[2])[0]), float(land.in_air(v[0], v[2])[0]))
for group, spots in (("checkpoints", [c["at"] for c in L["checkpoints"]]), ("spawns", L["arrival"]["spawns"]), ("foes", [f["at"] for f in L["court"]["foes_from"]] + L["court"]["foes_stand"]), ("places", [q["at"] for q in C["places"]]),
                     ("springs", C["springs"] + [L[k]["spring"] for k in ("gap", "snatchers", "knot", "hammers", "court")] + [C["start"]["spring"], L["gap"]["side_ledge"]["spring"]]), ("waits", C["start"]["waits_at"]), ("lamps", L["lamps"]["warm"]), ("seals", [q["at"] for q in L["seals_to_find"]]), ("post", [C["start"]["mark_post"], C["bell"]["at"]])):
    print(group, ["%.1f" % inside(v) for v in spots])
