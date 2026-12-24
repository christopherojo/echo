"""Claude's Leafwing: a dark furry moth between four great holly leaves (docs/splashart/greenwood/underleaf.png).

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
The root is where its belly would touch the ground; the game carries it up into the leaves and drops it. Before it falls it stands
in the air with its wings spread. Writes Leafwing.fbx, Leafwing_Animations.fbx, Leafwing.materials.json and Leafwing.blend.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1])]
from woodfoes import *

ramp = lambda x, a, b: clamp((x - a) / (b - a))
ROOT = Path(__file__).resolve().parent
start("LW", "ff9a2e", 57)
FURRY, FUR_LIT, DARK = lin("4b3a37"), lin("8d7668"), lin("2a1f22")
PALE, GREEN, DEEPER, TIP, VEINY = lin("b5cf84"), lin("76a656"), lin("447a48"), lin("bf5a3a"), lin("dcd884")
MAROON, GOLDEN = lin("8a2f30"), lin("e9a83c")
MID, NECK = V((0, 0, .42)), V((0, .20, .48))
SHO, FAR, HIP = V((.10, .06, .53)), V((.66, .16, .60)), V((.09, -.10, .50))
m_ = lambda v, q: V((v.x * q, v.y, v.z))
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("body", MID, MID + Y * .2, "root"), ("head", NECK, NECK + Y * .14, "body"), ("tail", (0, -.12, .42), (0, -.42, .38), "body")]
for s, q in (("r", 1), ("l", -1)):
    bones += [(f"wing_{s}", m_(SHO, q), m_(FAR, q), "body"), (f"tip_{s}", m_(FAR, q), m_(V((1.25, .34, .64)), q), f"wing_{s}"), (f"hind_{s}", m_(HIP, q), m_(V((.60, -.44, .48)), q), "body"),
              (f"horn_{s}", m_(V((.05, .30, .55)), q), m_(V((.20, .52, .80)), q), "head"), (f"legs_{s}", m_(V((.08, .08, .34)), q), m_(V((.16, .12, .16)), q), "body")]
rig = skeleton(bones)
body, head, tail = only("body"), only("head"), only("tail")

# ---- body and head: tufts of dark fur, orange eyes, golden combs -----------------------------------------------------------------------
fur = worn(FURRY, 9, .35)
lathe((0, -.16, .42), (0, 1, .16), ((0, .10), (.08, .155), (.20, .180), (.30, .155), (.38, .10)), fur, body, 11, tone=(.60, 1.15))
tube([(0, -.10, .42), (0, -.24, .40), (0, -.38, .37), (0, -.50, .33)], (.15, .135, .10, .03), fur, lambda p: mix({"body": 1}, {"tail": 1}, ramp(-p.y, .10, .20)), n=9, bevel=0, tone=(.6, 1.1))
for k, y in enumerate((-.20, -.29, -.38)):
    band((0, y, .405 - .03 * k), (0, -1, -.2), .10 - .02 * k, .148 - .022 * k, .014, GOLDEN if k % 2 == 0 else FUR_LIT, tail, 10, bevel=0)
for row, (y, r, long, tint) in enumerate(((.20, .13, .13, FUR_LIT), (.13, .165, .15, FURRY), (.04, .18, .15, FURRY), (-.05, .165, .13, DARK))):
    for j in range(13):
        a = 2 * pi * (j + .5 * (row % 2)) / 13
        o = V((cos(a), 0, sin(a)))
        c = V((0, y, .45 + .1 * y)) + o * r * .85
        leaf(c, c + o * .075 - Y * long, o, .085, tint * random.uniform(.85, 1.15), body, bow=.012)
ball((0, .285, .505), .125, fur, head, 10, tone=(.64, 1.14))
for j in range(7):
    a = -.5 + j * (pi + 1) / 6
    o = V((cos(a), 0, sin(a)))
    c = V((0, .25, .51)) + o * .10
    leaf(c, c + o * .07 + Y * .05, o, .06, FUR_LIT * random.uniform(.8, 1.1), head)
hull([V((x, y, z)) for x, y, z in ((-.045, .385, .47), (.045, .385, .47), (0, .44, .425), (-.03, .37, .42), (.03, .37, .42))], DARK, head, bevel=0)
for q in (-1, 1):
    ball((q * .082, .345, .525), .062, GOLDEN, head, 9, mat="glow", tone=(1, 1), jitter=0)
    ball((q * .098, .392, .532), .024, DARK, head, 6, tone=(1, 1), jitter=0)
    leaf((q * .03, .37, .60), (q * .16, .33, .585), (0, .5, 1), .05, DARK, head, bow=.012)
    horn = only("horn_" + ("r" if q > 0 else "l"))
    path = [V((q * (.045 + .20 * t ** 1.3), .30 + .20 * t, .56 + .30 * sin(t * 1.5))) for t in steps(0, 1, 9)]
    tube(path, [.016 - .0011 * k for k in range(10)], GOLDEN * .8, horn, n=5, bevel=0)
    for k in range(1, 10):
        d = (path[k] - path[k - 1]).normalized()
        side = d.cross(V((0, -.8, .8))).normalized()
        long = .15 * sin(pi * (k + 1.) / 11.4) + .015
        for e in (-1, 1):
            leaf(path[k], path[k] + side * e * long + d * .07, d.cross(side), .034, GOLDEN * random.uniform(.85, 1.1), horn, thick=.006)
    legs = only("legs_" + ("r" if q > 0 else "l"))
    for y, back in ((.17, .10), (.08, .02), (-.02, -.07)):
        a = V((q * .08, y, .34))
        k_, e = a + V((q * .13, .03, -.05)), a + V((q * .11, back, -.21))
        tube([a, k_, e, e + V((q * .02, .04, -.05))], (.026, .021, .015, .004), DARK, legs, n=5, bevel=0, tone=(.7, 1.2))

# ---- four wings cut like holly: spikes between scallops, their points turned rust red ---------------------------------------------------
SPIKES = 6
def edge(t):
    """0 at the bottom of a scallop, 1 at a spike."""
    return abs(((t * SPIKES) % 1) * 2 - 1) ** 2.2
def fore(u, v):
    """u 0..1 along the span, v 0 the leading edge, 1 the trailing one."""
    span = 1.32
    x = .07 + span * u
    lead = .05 + .74 * u ** .95 + .07 * edge(u) * u
    trail = -.05 - .56 * sin(pi * min(1, u * .70 + .05)) + .86 * u ** 2.6 - .16 * edge(u) * (1 - u ** 3) * min(1, u * 5)
    y = lead + (trail - lead) * v
    return V((x, y, .54 + .10 * u - .06 * (v - .4) ** 2 + .020 * sin(v * 9 + u * 5) * u))
def hind(u, v):
    x = .06 + .84 * u - .14 * v * u
    a = -.05 - .20 * u
    b = -.20 - .74 * sin(pi * min(1, u * .66 + .16)) + .28 * u ** 3 - .13 * edge(u) * min(1, u * 5)
    return V((x, a + (b - a) * v, .50 - .07 * u - .06 * v + .014 * sin(v * 8)))
def leafy(shape):
    def paint(p):
        x = abs(p.x)
        if shape is fore:
            u = clamp((x - .07) / 1.32)
            lead, trail = shape(u, 0).y, shape(u, 1).y
        else:
            u = clamp((x - .06) / .74)
            lead, trail = shape(u, 0).y, shape(u, 1).y
        v = clamp((lead - p.y) / max(.02, lead - trail))
        rim = max(clamp((max(v, .55 - v * 1.6 if shape is fore else 0) - .80) * 6), clamp((u - .86) * 7))
        c = PALE.lerp(GREEN, clamp(.45 + .9 * noise.noise(V((x * 4, p.y * 4, 0))) + .35 * v)).lerp(DEEPER, clamp((.18 - u) * 5) * .6)
        return c.lerp(TIP, rim * .85)
    return paint
for s, q in (("r", 1), ("l", -1)):
    span_ = lambda p, s=s: mix({f"wing_{s}": 1}, {f"tip_{s}": 1}, ramp(abs(p.x), .55, .82))
    back = only(f"hind_{s}")
    for shape, weight, nu, nv in ((hind, back, 2 * SPIKES + 2, 5), (fore, span_, 4 * SPIKES, 6)):
        grid = [[(m_(shape(u, v), q), Z) for v in steps(0, 1, nv)] for u in steps(0, 1, nu)]
        sheet(grid, leafy(shape), weight, .016, False, tone=(.74, 1.14), jitter=.06)
        rib = [m_(shape(u, .42 if shape is fore else .5), q) + Z * .008 for u in steps(0, .97, 9)]
        tube(rib, [.026 - .0022 * k for k in range(10)], VEINY, weight, n=5, bevel=0, tone=(.8, 1.12))
        for k in range(1, 6):
            u = k / 6.6
            for v in ((.04, .96) if shape is fore else (.06, .94)):
                a, b = m_(shape(u, .42 if shape is fore else .5), q) + Z * .008, m_(shape(min(1, u + .13), v), q) + Z * .006
                m = a.lerp(b, .5) + Z * .006
                tube([a, m, b], (.013, .010, .003), VEINY, weight, n=4, bevel=0, tone=(.8, 1.1))
    # An eye on each great leaf.
    c = m_(fore(.52, .46), q)
    for r, high, tint in ((.185, .014, GOLDEN), (.155, .020, MAROON), (.100, .026, GOLDEN), (.068, .032, MAROON * .6)):
        pts = [c + V((cos(a) * r * 1.2, sin(a) * r * .86, h)) for a in [2 * pi * k / 16 for k in range(16)] for h in (-high - .008, high)]
        hull(pts, tint, span_, bevel=0, tone=(.92, 1.08), jitter=0)

# ---- poses -----------------------------------------------------------------------------------------------------------------------------------
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0., nod=0., look=0., curl=0., flap=0., tip=0., hind=0., sweep=0., horn=0., legs=0., open=0.)
def solve(p):
    d = {"root": Matrix()}
    B = d["body"] = move((p["x"], p["y"], p["z"])) @ turn(MID, -p["yaw"], "Z") @ turn(MID, p["pitch"], "X") @ turn(MID, p["roll"], "Y")
    d["head"] = B @ turn(NECK, -p["look"], "Z") @ turn(NECK, -p["nod"], "X")
    d["tail"] = B @ turn(V((0, -.12, .42)), p["curl"], "X")
    for s, q in (("r", 1), ("l", -1)):
        a = d[f"wing_{s}"] = B @ turn(m_(SHO, q), p["sweep"] * q, "Z") @ turn(m_(SHO, q), -(p["flap"] + p["open"] * q) * q, "Y")
        d[f"tip_{s}"] = a @ turn(m_(FAR, q), -p["tip"] * q, "Y")
        d[f"hind_{s}"] = B @ turn(m_(HIP, q), p["sweep"] * .7 * q, "Z") @ turn(m_(HIP, q), -(p["hind"] + p["open"] * q) * q, "Y")
        d[f"horn_{s}"] = d["head"] @ turn(m_(V((.05, .30, .55)), q), p["horn"], "X")
        d[f"legs_{s}"] = B @ turn(m_(V((.08, .08, .34)), q), -p["legs"] * q, "Y")
    return d
make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)
def flutter(beat, size=30., rest=14., bob=.05, more=None):
    def f_(f):
        a = 2 * pi * f / beat
        out = {"flap": rest + size * sin(a), "tip": -size * .6 * cos(a), "hind": rest * .4 + size * .7 * sin(a - .7), "z": -bob * sin(a), "legs": 4 * sin(a + 1)}
        for k, v in (more(f) if more else {}).items():
            out[k] = out.get(k, 0) + v
        return out
    return f_
sway = lambda loop, k=1.: (lambda f: {"x": .07 * k * sin(2 * pi * f / loop), "roll": 6 * k * sin(2 * pi * f / loop + .6), "look": 9 * k * sin(2 * pi * f / loop), "horn": 7 * sin(4 * pi * f / loop), "curl": 6 * sin(2 * pi * f / loop + 2)})
SPREAD = dict(pitch=-24., nod=-22., flap=22., tip=12., hind=16., sweep=8., legs=22., curl=14., z=.10)
DIVE = dict(pitch=-58., nod=8., flap=66., tip=16., hind=60., sweep=-14., legs=-12., curl=-14.)
FLAT = dict(z=-.24, pitch=4., nod=26., flap=-7., tip=-3., hind=-5., sweep=4., legs=64., curl=6.)
CLIPS = [
    make("Idle", (0, "line", dict(pitch=-6.)), (60, "line", {}), also=flutter(12, more=sway(60))),
    make("Move", (0, "line", dict(pitch=-20., nod=-14., curl=8.)), (36, "line", {}), also=flutter(9, 36., 14., more=sway(36, .6))),
    # It stands still in the air, every leaf spread to the sun, and shivers.
    make("Windup", (0, "line", dict(pitch=-6.)), (8, "out", dict(SPREAD, flap=40.)), (14, "inout", SPREAD), (36, "line", dict(SPREAD, z=.18, flap=27., pitch=-30.)), also=lambda f: {"flap": (2.4 * sin(f * 2.6) + (0 if f > 8 else 8 * sin(f))) * clamp(f / 6), "tip": 3 * sin(f * 2.6 + 1) * clamp((f - 8) / 5), "horn": 8 * sin(f * 1.7) * clamp((f - 10) / 5)}),
    make("Strike", (0, "line", dict(SPREAD, z=.18, flap=27., pitch=-30.)), (3, "out", DIVE), (9, "line", dict(DIVE, pitch=-64.))),
    # Flat on the ground, dazed; then it gathers its wings and beats itself free.
    make("Recover", (0, "line", dict(DIVE, z=-.10, pitch=-40.)), (3, "in", dict(FLAT, z=-.27, flap=-12., tip=-9.)), (6, "out", FLAT), (28, "line", dict(FLAT, nod=18.)), (32, "inout", dict(flap=52., hind=44., tip=12., z=-.18, pitch=-10., nod=-8., legs=30.)), (39, "inout", dict(BASE, pitch=-6.)),
         also=lambda f: {"horn": 14 * sin(f * .5) * clamp((f - 5) / 3) * clamp((30 - f) / 4), "look": 16 * sin(f * .42) * clamp((f - 5) / 3) * clamp((30 - f) / 4), "flap": 3.5 * sin(f * .8) * clamp((f - 5) / 3) * clamp((28 - f) / 4) + 26 * sin((f - 32) * 1.1) * clamp((f - 32) / 3) * clamp((40 - f) / 3)}),
    make("Stagger", (0, "line", FLAT), (2, "out", dict(FLAT, y=-.08, pitch=14., roll=12., flap=16., hind=10.)), (6, "inout", dict(FLAT, roll=-5.)), (12, "inout", dict(FLAT, roll=0.))),
    make("Stagger_Heavy", (0, "line", {}), (4, "out", dict(y=-.22, z=.02, pitch=40., roll=40., flap=58., hind=50., tip=24., nod=-20.)), (11, "in", dict(FLAT, y=-.10, roll=-10., yaw=24.)), (24, "inout", dict(FLAT, y=0., roll=0., yaw=0.)),
         also=lambda f: {"horn": 12 * sin(f * .8) * clamp((f - 10) / 3)}),
    make("Parried", (0, "line", DIVE), (4, "out", dict(BASE, y=-.24, z=.12, pitch=56., roll=36., flap=60., hind=50.)), (13, "in", dict(FLAT, y=-.06, roll=6., yaw=34.)), (40, "line", dict(FLAT, yaw=34.)), (48, "inout", dict(BASE, z=-.1)),
         also=lambda f: {"horn": 12 * sin(f * .6) * clamp((f - 12) / 4) * clamp((42 - f) / 4), "look": 14 * sin(f * .45) * clamp((f - 12) / 4) * clamp((42 - f) / 4)}),
    # Its leaves lose their colour's hold: it turns over once and settles.
    make("Death", (0, "line", FLAT), (5, "out", dict(BASE, z=.16, pitch=30., roll=24., flap=62., hind=56.)), (14, "inout", dict(x=.12, z=-.02, pitch=-8., roll=-40., yaw=70., flap=36., hind=34.)), (23, "in", dict(FLAT, x=0., roll=0., yaw=130., nod=34., flap=-9., tip=-6., horn=30.)), (50, "line", dict(flap=-11., tip=-9., hind=-9.))),
]
moth, _ = finish(ROOT, "Leafwing", rig, "LeafwingBody", actions=CLIPS, strength=1.7)
print("SIZE", [[round(f(v.co[i] for v in moth.data.vertices), 3) for f in (min, max)] for i in range(3)])
if PREVIEW:
    view = Preview(rig, (moth,), (760, 560), line=.005)
    forest_ground()
    def look(name, clip_, frame, yaw, scale=3.0, focus=(0, 0, .5), lift=.5):
        view.pose(clip_, frame)
        view.shot(name, yaw, focus, scale, lift)
    look("a_front", "Idle", 5, 12)
    look("a_34", "Idle", 2, 45)
    look("a_side", "Idle", 2, 90, lift=.2)
    look("a_top", "Windup", 18, 170, 3.2, lift=1.8)
    look("a_game", "Windup", 22, 180, 6, (0, 0, .4), .55)
    for k, (c, f) in enumerate((("Move", 4), ("Windup", 22), ("Strike", 6), ("Recover", 5), ("Recover", 18), ("Recover", 33), ("Stagger_Heavy", 5), ("Parried", 26), ("Death", 14), ("Death", 50))):
        look(f"c_{k:02}{c}", c, f, 150, 4.2, (0, 0, .4), .7)
lowest(rig, moth, CLIPS, -.35)
reopened(ROOT, "Leafwing", ("root", "head", "tail", "tip_r"), ("Idle", "Move", "Windup", "Strike", "Recover", "Stagger", "Stagger_Heavy", "Parried", "Death"))
