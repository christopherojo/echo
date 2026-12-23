"""Claude's Snuffwing: a moth that eats lights. Its tail ends in a brass candle snuffer. No drawing exists.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
It hangs in the air at chest height; the root stays on the ground below it. Before it strikes, the tail comes forward under it with
the bell open. Writes Snuffwing.fbx, Snuffwing_Animations.fbx, Snuffwing.materials.json and Snuffwing.blend.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1])]
from fenkit import *

ROOT = Path(__file__).resolve().parent
start("SW", "b79cff", 71)
WING, WING_DARK, WING_EDGE = lin("6f63a8"), lin("40386f"), lin("a79ad6")
MID, NECK = V((0, 0, 1.25)), V((0, .17, 1.30))
TAIL_ = [V((0, -.17, 1.22)), V((0, -.37, 1.15)), V((0, -.55, 1.05)), V((0, -.68, .96))]
SHO, FAR, HIP = V((.10, .05, 1.36)), V((.52, .10, 1.40)), V((.09, -.09, 1.32))
m_ = lambda v, q: V((v.x * q, v.y, v.z))
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("body", MID, MID + Y * .2, "root"), ("head", NECK, NECK + Y * .14, "body")]
bones += [("tail_0", TAIL_[0], TAIL_[1], "body"), ("tail_1", TAIL_[1], TAIL_[2], "tail_0"), ("bell", TAIL_[2], TAIL_[3], "tail_1")]
for s, q in (("r", 1), ("l", -1)):
    bones += [(f"wing_{s}", m_(SHO, q), m_(FAR, q), "body"), (f"tip_{s}", m_(FAR, q), m_(V((1.0, .06, 1.42)), q), f"wing_{s}"), (f"hind_{s}", m_(HIP, q), m_(V((.46, -.30, 1.30)), q), "body"),
              (f"horn_{s}", m_(V((.05, .30, 1.38)), q), m_(V((.20, .52, 1.52)), q), "head")]
rig = skeleton(bones)
body, head = only("body"), only("head")

# ---- the body: fur in rows, fat in front, thin behind -----------------------------------------------------------------------------
fur = worn(FUR, 9, .25)
lathe((0, -.20, 1.215), (0, 1, .12), ((0, .085), (.08, .135), (.20, .168), (.32, .150), (.40, .095)), fur, body, 12, tone=(.60, 1.12))
def spine(t):
    pts = [V((0, .16, 1.29))] + TAIL_
    k = min(3, int(t * 4))
    return pts[k].lerp(pts[k + 1], t * 4 - k)
def tail(p):
    w = mix({"body": 1}, {"tail_0": 1}, ramp(-p.y, .13, .22))
    w = mix(w, {"tail_1": 1}, ramp(-p.y, .33, .42))
    return mix(w, {"bell": 1}, ramp(-p.y, .52, .58))
tube([spine(t) for t in steps(.22, .96, 9)], [.10, .118, .115, .108, .098, .088, .076, .064, .050, .036], worn(WRAP * 1.5, 14), tail, n=10, bevel=0, tone=(.6, 1.1))
for i, t in enumerate(steps(.30, .84, 6)):
    c, d = spine(t), (spine(min(1, t + .02)) - spine(t - .02)).normalized()
    _, u, w = frame_of(d)
    r = .112 - .062 * (t - .3) / .54
    for j in range(9):
        a = 2 * pi * (j + .5 * (i % 2)) / 9
        o = u * cos(a) + w * sin(a)
        leaf(c + o * r * .9, c + o * r * 1.12 + d * .10, o, .075, (FUR if i % 2 else WING_EDGE) * random.uniform(.85, 1.05), tail, bow=.01)
# A ruff round the neck.
for row, (y, r, long) in enumerate(((.16, .125, .10), (.10, .155, .12), (.02, .168, .13))):
    for j in range(13):
        a = 2 * pi * (j + .5 * (row % 2)) / 13
        o = V((cos(a), 0, sin(a)))
        c = V((0, y, 1.285 - .02 * row)) + o * r * .86
        leaf(c, c + o * .055 - Y * long, o, .075, (BONE if row == 0 else FUR) * random.uniform(.88, 1.04), body, bow=.012)

# ---- the snuffer: brass, a cone open to the front, on the end of the tail ----------------------------------------------------------
d = (TAIL_[3] - TAIL_[2]).normalized()
bell = only("bell")
lathe(TAIL_[2] - d * .01, d, ((0, .030), (.02, .046), (.035, .036), (.055, .050), (.13, .088), (.20, .128), (.215, .142), (.222, .134), (.205, .118), (.10, .060)), worn(BRASS), bell, 14, caps=(True, True), tone=(.58, 1.24))
band(TAIL_[2] + d * .150, d, .096, .112, .008, BRASS_LIT, bell, 14, bevel=0)
lathe(TAIL_[2] + d * .10, d, ((0, .052), (.09, .104)), VOID, bell, 12, tone=(.8, 1))
for k in range(5):
    a = 2 * pi * k / 5
    _, u, w = frame_of(d)
    stud(TAIL_[2] + d * .212 + (u * cos(a) + w * sin(a)) * .136, u * cos(a) + w * sin(a), .012, BRASS_LIT, bell)

# ---- the head: a round face, eyes like dark glass, feathered horns, a curled tongue ------------------------------------------------
ball((0, .245, 1.315), .108, fur, head, 11, tone=(.64, 1.12))
for q in (-1, 1):
    ball((q * .068, .292, 1.330), .058, VOID, head, 9, tone=(.8, 1.3))
    ball((q * .082, .336, 1.345), .019, GLOW, head, 6, mat="glow", tone=(1, 1), jitter=0)
    leaf((q * .030, .325, 1.395), (q * .115, .300, 1.420), (0, .4, 1), .034, BONE, head, bow=.012)
    horn = only("horn_" + ("r" if q > 0 else "l"))
    path = [V((q * (.045 + .20 * t ** 1.2), .29 + .24 * t - .03 * t * t, 1.385 + .19 * sin(t * 1.9))) for t in steps(0, 1, 8)]
    tube(path, [.012 - .0009 * k for k in range(9)], STRAW_OLD, horn, n=5, bevel=0)
    for k in range(1, 9):
        along = (path[k] - path[k - 1]).normalized()
        side = along.cross(V((0, -.6, 1))).normalized()
        long = .115 * sin(pi * (k + .8) / 10.2) + .015
        for e in (-1, 1):
            leaf(path[k], path[k] + side * e * long + along * .045, along.cross(side), .020, STRAW_LIT * random.uniform(.85, 1.05), horn, thick=.004)
tube([V((0, .345, 1.270)) + V((0, .040 * sin(a) + .02, -.045 + .045 * cos(a) * (1 - a / 9))) for a in steps(0, 5.2, 10)], [.013 - .0009 * k for k in range(11)], WRAP, head, n=5, bevel=0)
# Legs folded under it.
for q in (-1, 1):
    for y, back in ((.12, .02), (.03, -.05), (-.06, -.12)):
        a = V((q * .07, y, 1.16))
        k_, e = a + V((q * .10, .02, -.05)), a + V((q * .035, back, -.17))
        tube([a, k_, e, e + V((0, -.03, -.03))], (.016, .014, .010, .004), WRAP, body, n=5, bevel=0)

# ---- the wings: a dusk sky with an eye on each ---------------------------------------------------------------------------------------
def fore(u, v):
    """u 0..1 along the span, v 0 the leading edge, 1 the trailing one."""
    x = .07 + .95 * u
    lead = .075 + .26 * u ** .8 - .07 * u ** 3
    trail = -.045 - .24 * sin(pi * min(1, u * .80 + .06)) + .16 * u ** 4 + .018 * sin(u * 26) * u
    y = lead + (trail - lead) * v
    return V((x, y, 1.365 + .055 * u - .045 * (v - .35) ** 2 + .014 * sin(v * 9) * u))
def hind(u, v):
    x = .06 + .56 * u
    a, b = -.05 - .10 * u, -.17 - .46 * sin(pi * min(1, u * .72 + .10)) + .22 * u ** 3 + .022 * sin(u * 20) * u
    return V((x, a + (b - a) * v, 1.325 - .05 * u - .05 * v + .010 * sin(v * 8)))
def night(edge_at):
    def paint(p):
        t = clamp(edge_at(p))
        c = WING.lerp(WING_DARK, clamp(.5 + .9 * noise.noise(V((abs(p.x) * 5, p.y * 4, 0)))))
        return c.lerp(WING_EDGE, clamp((t - .72) * 4))
    return paint
fore_paint = night(lambda p: max((abs(p.x) - .07) / .95, clamp((.05 - p.y) / .28)))
hind_paint = night(lambda p: clamp((-.12 - p.y) / .46))
for s, q in (("r", 1), ("l", -1)):
    span = lambda p, s=s: mix({f"wing_{s}": 1}, {f"tip_{s}": 1}, ramp(abs(p.x), .42, .62))
    back = only(f"hind_{s}")
    for shape, paint, weight, nu, nv in ((fore, fore_paint, span, 11, 6), (hind, hind_paint, back, 8, 6)):
        grid = [[(m_(shape(u, v), q), Z) for v in steps(0, 1, nv)] for u in steps(0, 1, nu)]
        sheet(grid, paint, weight, .012, False, tone=(.74, 1.12), jitter=.05)
        # Veins, and a pale hem of scales.
        for v in (.0, .22, .46, .72):
            tube([m_(shape(u, v), q) + Z * .004 for u in steps(0, .97, 8)], [.0125 - .0011 * k for k in range(9)] if v == 0 else [.007 - .0006 * k for k in range(9)], WING_EDGE if v else BONE, weight, n=4, bevel=0, tone=(.8, 1.1))
        for u in steps(.12, .98, 13 if shape is fore else 9):
            p, n_ = m_(shape(u, .97), q), m_(shape(u, 1.10), q)
            leaf(p, p + (n_ - p).normalized() * .055, Z, .070, (BONE if int(u * 40) % 2 else WING_EDGE) * random.uniform(.9, 1.04), weight, thick=.010)
    for (u, v, size), shape, weight in (((.60, .50, .092), fore, span), ((.58, .52, .080), hind, back)):
        c = m_(shape(u, v), q)
        for r, up_, tint, mat in ((size, .012, BRASS_LIT, None), (size * .76, .016, WING_DARK * .8, None), (size * .50, .020, BONE, None), (size * .30, .025, GLOW, "glow")):
            pts = [c + V((cos(a) * r * 1.12, sin(a) * r, h)) for a in [2 * pi * k / 14 for k in range(14)] for h in (-up_ - .008, up_)]
            hull(pts, tint, weight, bevel=0, tone=(.9, 1.06) if not mat else (1, 1), jitter=0, **({"mat": mat} if mat else {}))

# ---- poses -----------------------------------------------------------------------------------------------------------------------------
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0., nod=0., look=0., curl=8., bell=0., wag=0., flap=0., tip=0., hind=0., sweep=0., horn=0., open=0.)
def solve(p):
    d = {"root": Matrix()}
    B = d["body"] = move((p["x"], p["y"], p["z"])) @ turn(MID, -p["yaw"], "Z") @ turn(MID, p["pitch"], "X") @ turn(MID, p["roll"], "Y")
    d["head"] = B @ turn(NECK, -p["look"], "Z") @ turn(NECK, -p["nod"], "X")
    up = B
    for i, share in ((0, .8), (1, 1.), (2, 1.)):
        n = f"tail_{i}" if i < 2 else "bell"
        up = up @ turn(TAIL_[i], p["curl"] * share + (p["bell"] if i == 2 else 0), "X") @ turn(TAIL_[i], p["wag"] * share, "Z")
        d[n] = up
    for s, q in (("r", 1), ("l", -1)):
        a = d[f"wing_{s}"] = B @ turn(m_(SHO, q), -p["sweep"] * q, "Z") @ turn(m_(SHO, q), -(p["flap"] + p["open"] * q) * q, "Y")
        d[f"tip_{s}"] = a @ turn(m_(FAR, q), -p["tip"] * q, "Y")
        d[f"hind_{s}"] = B @ turn(m_(HIP, q), -p["sweep"] * .7 * q, "Z") @ turn(m_(HIP, q), -(p["hind"] + p["open"] * q) * q, "Y")
        d[f"horn_{s}"] = d["head"] @ turn(m_(V((.05, .30, 1.38)), q), p["horn"], "X")
    return d
make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)
def flutter(beat, size=34., rest=10., bob=.03, more=None):
    """Whole beats only fit a loop whose length they divide."""
    def f_(f):
        a = 2 * pi * f / beat
        out = {"flap": rest + size * sin(a), "tip": -size * .55 * cos(a), "hind": rest * .4 + size * .72 * sin(a - .7), "z": -bob * sin(a)}
        for k, v in (more(f) if more else {}).items():
            out[k] = out.get(k, 0) + v
        return out
    return f_
sway = lambda loop, k=1.: (lambda f: {"z": .06 * k * sin(2 * pi * f / loop), "x": .05 * k * sin(4 * pi * f / loop + 1), "roll": 5 * k * sin(4 * pi * f / loop), "wag": 9 * k * sin(2 * pi * f / loop + 2), "horn": 6 * sin(4 * pi * f / loop), "curl": 5 * sin(2 * pi * f / loop), "look": 8 * k * sin(2 * pi * f / loop + .5)})
UNDER = dict(curl=54., bell=8., pitch=26., nod=20., z=.10, y=-.10, sweep=-14.)
CLIPS = [
    make("Idle", (0, "line", {}), (56, "line", {}), also=flutter(7, more=sway(56))),
    make("Move", (0, "line", dict(pitch=-14., nod=-12., curl=-2., sweep=8.)), (30, "line", {}), also=flutter(6, 40., 14., more=sway(30, .7))),
    # It hangs back and up, folds its tail forward under itself and shows the open bell.
    make("Windup", (0, "line", {}), (10, "inout", dict(UNDER, z=.16)), (20, "line", dict(z=.20, y=-.14, curl=57.)), also=flutter(5, 26., 34., .015, lambda f: {"x": .012 * sin(f * 2.4) * clamp((f - 9) / 5), "bell": 7 * sin(f * 1.9) * clamp((f - 9) / 5)})),
    make("Strike", (0, "line", dict(UNDER, z=.20, y=-.14, curl=57., flap=60., hind=48.)), (4, "in", dict(y=.34, z=-.20, pitch=30., curl=60., bell=-6., flap=-34., hind=-30., tip=-16., sweep=18.)), (8, "out", dict(y=.30, z=-.16))),
    make("Recover", (0, "line", dict(UNDER, y=.30, z=-.16, pitch=30., curl=60., flap=-34., hind=-30., tip=-16., sweep=18.)), (10, "inout", dict(BASE, z=-.30, pitch=10., roll=10., curl=30.)), (22, "inout", dict(z=-.34, roll=-8., curl=14., nod=14.)), (34, "inout", BASE),
         also=lambda f: {k: v * clamp((f - 3) / 6) for k, v in flutter(9, 30., 4., .03)(f).items()}),
    make("Stagger", (0, "line", {}), (2, "out", dict(y=-.12, z=.06, pitch=24., roll=12., flap=40., hind=30., curl=20.)), (6, "inout", dict(y=-.05, z=-.06, pitch=-4., flap=-16., hind=-10.)), (12, "spring", BASE)),
    # Knocked out of the air, it catches itself just above the ground.
    make("Stagger_Heavy", (0, "line", {}), (4, "out", dict(y=-.24, z=.12, pitch=50., roll=34., flap=62., hind=54., tip=26., curl=36., nod=-20.)), (11, "in", dict(y=-.10, z=-.66, pitch=-8., roll=-22., yaw=30., flap=26., hind=12., curl=4.)), (14, "out", dict(z=-.58)), (24, "inout", BASE),
         also=lambda f: {k: v * clamp((f - 13) / 5) for k, v in flutter(5, 34., 10., .02)(f).items()}),
    make("Parried", (0, "line", dict(UNDER, y=.30, z=-.16)), (4, "out", dict(BASE, y=-.20, z=.10, pitch=60., roll=40., flap=60., hind=50., curl=30.)), (13, "in", dict(y=-.05, z=-.80, pitch=-4., roll=8., yaw=40., flap=20., hind=4., tip=-20., curl=-8., nod=18.)), (16, "out", dict(z=-.74)),
         (38, "line", dict(z=-.78)), (50, "inout", BASE), also=lambda f: {"flap": 8 * sin(f * 1.1) * clamp((f - 16) / 4) * clamp((40 - f) / 4) + (30 * sin(f * 1.2) + 10) * clamp((f - 38) / 5) * clamp((50 - f) / 3), "horn": 10 * sin(f * .7) * clamp((f - 16) / 4), "look": 12 * sin(f * .45) * clamp((f - 16) / 4) * clamp((42 - f) / 4)}),
    # Its light goes out; it comes down like a leaf.
    make("Death", (0, "line", {}), (5, "out", dict(z=.14, pitch=30., roll=20., flap=66., hind=60., curl=30.)), (13, "inout", dict(x=.16, z=-.30, pitch=-10., roll=-34., yaw=60., flap=40., hind=36.)), (21, "inout", dict(x=-.14, z=-.70, pitch=8., roll=30., yaw=130., flap=30., hind=26.)),
         (28, "in", dict(x=0., z=-.90, pitch=-6., roll=4., yaw=170., flap=6., hind=-4., tip=-8., curl=-6., nod=20.)), (50, "line", dict(flap=2., tip=-6.))),
]
moth, _ = finish(ROOT, "Snuffwing", rig, "SnuffwingBody", actions=CLIPS, strength=2.0)
span_ = moth.data.vertices
print("SIZE", [[round(f(v.co[i] for v in span_), 3) for f in (min, max)] for i in range(3)])
if PREVIEW:
    view = Preview(rig, (moth,), (640, 560), line=.004)
    dusk()
    def look(name, clip_, frame, yaw, scale=2.4, focus=(0, 0, 1.25), lift=.35):
        view.pose(clip_, frame)
        view.shot(name, yaw, focus, scale, lift)
    look("a_front", "Idle", 3, 12)
    look("a_34", "Idle", 1, 45)
    look("a_side", "Idle", 1, 90, lift=.15)
    look("a_top", "Idle", 1, 160, lift=1.6)
    look("a_game", "Idle", 2, 30, 4.4, (0, 0, .9), 1.2)
    for k, (c, f) in enumerate((("Move", 3), ("Windup", 12), ("Windup", 20), ("Strike", 5), ("Recover", 14), ("Stagger_Heavy", 5), ("Stagger_Heavy", 12), ("Parried", 25), ("Death", 14), ("Death", 50))):
        look(f"c_{k:02}{c}", c, f, 55, 3.0, (0, 0, 1.0))
lowest(rig, moth, CLIPS, -.12)
reopened(ROOT, "Snuffwing", ("root", "head", "bell", "tip_r"), ("Idle", "Move", "Windup", "Strike", "Recover", "Stagger", "Stagger_Heavy", "Parried", "Death"))
