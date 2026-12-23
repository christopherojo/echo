"""Claude's Falselight: it lies in the mud under a lantern of its own, and waits. No drawing exists.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Buried, only its back shows (a hump of mud, moss and old paving) and the lantern on its stalk, which is violet and sways where the
town's hang still. Under that it is one wide mouth with the bars of a lantern for teeth. The bone "lamp" is the middle of its light.
Writes Falselight.fbx, Falselight_Animations.fbx, Falselight.materials.json and Falselight.blend.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1])]
from fenkit import *

ROOT = Path(__file__).resolve().parent
start("FL", "b070ff", 88)
MID, HINGE = V((0, 0, .34)), V((0, -.26, .34))
STALK = [V((0, -.12, .68)), V((0, -.16, 1.16)), V((0, .02, 1.60)), V((0, .34, 1.72))]
LEGS = {"fr": V((.52, .30, .22)), "fl": V((-.52, .30, .22)), "br": V((.50, -.32, .22)), "bl": V((-.50, -.32, .22))}
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("body", MID, MID + Y * .3, "root"), ("lid", HINGE, HINGE + Y * .4, "body"),
         ("stalk_0", STALK[0], STALK[1], "lid"), ("stalk_1", STALK[1], STALK[2], "stalk_0"), ("stalk_2", STALK[2], STALK[3], "stalk_1"),
         ("lamp", STALK[3], STALK[3] - Z * .3, "stalk_2"), ("tail", (0, -.62, .26), (0, -1.0, .20), "body")]
for n, c in LEGS.items():
    bones.append((f"leg_{n}", c, c + V((.30 if c.x > 0 else -.30, .10 if c.y > 0 else -.10, -.14)), "body"))
rig = skeleton(bones)
under, lid = only("body"), only("lid")
mud = lambda p: MUD.lerp(MUD_WET, clamp(.5 + 1.1 * noise.noise(V(p) * 4.5))).lerp(MOSS * .8, clamp((noise.noise(V((p.x * 3.4, p.y * 3.4, 7))) - .12) * 3) * clamp((p.z - .42) * 5))
skin = worn(lin("6b5a86"), 7, .35)

# ---- the lower half: a dish with a pale throat ------------------------------------------------------------------------------------------
def rim(a, k=1., z=0.):
    """The outline from above: broad in front, drawn in behind."""
    return V((sin(a) * .66 * k, (cos(a) * .62 + (.06 if cos(a) > 0 else -.06 * cos(a) ** 2)) * k, z))
n = 30
loop = lambda k, z: [rim(-2 * pi * i / n, k, z) for i in range(n)]
rings([loop(.50, .055), loop(.80, .085), loop(1.0, .20), loop(1.03, .285), loop(.985, .325), loop(.93, .300)], skin, under, bevel=0, tone=(.6, 1.1), jitter=.04)
rings([loop(.94, .306), loop(.70, .225), loop(.35, .180)], lin("b06a9a"), under, bevel=0, tone=(.7, 1.05), jitter=.03)
for k in range(3):
    # The light it has eaten glows down its throat.
    ball((.16 * (k - 1), -.02 + .10 * (k % 2), .215), .040, GLOW, under, 8, mat="glow", tone=(1, 1), jitter=0)
leaf((0, -.20, .235), (.03, .44, .285), Z, .26, lin("c987b4"), under, thick=.035, bow=.02)
# ---- the upper half: a hump that is all ground ---------------------------------------------------------------------------------------------
def dome(k, a, out=0.):
    p = rim(a, k)
    h = .335 + .365 * (1 - k ** 2.3) + .030 * noise.noise(V((p.x * 4, p.y * 4, 3)))
    e = .02
    g = lambda q: .335 + .365 * (1 - q ** 2.3)
    slope = (g(k + e) - g(max(0, k - e))) / ((k + e) - max(0, k - e)) / .64
    nrm = V((sin(a) * -slope, cos(a) * -slope, 1)).normalized()
    return V((p.x, p.y, h)) + nrm * out, nrm
rings([loop(.93, .345), loop(1.0, .318), loop(1.045, .345)] + [[dome(k, -2 * pi * i / n)[0] for i in range(n)] for k in (.98, .86, .70, .52, .34, .16)], mud, lid, bevel=0, tone=(.62, 1.14), jitter=.05)
rings([loop(.95, .340), loop(.66, .455), loop(.34, .500)], lin("a55f91"), lid, bevel=0, tone=(.62, 1.0))
# Paving stones that came along when it dug itself in, some still in a row.
random.seed(5)
for x, y, w, d_, tilt in ((-.18, .12, .20, .16, 5), (.05, .16, .21, .16, -4), (.27, .10, .18, .15, 8), (-.30, -.06, .18, .15, -10), (-.09, -.06, .17, .15, 3), (.36, -.12, .16, .15, 14), (.12, -.30, .20, .14, 7), (-.22, -.27, .17, .15, -6), (-.42, .16, .15, .13, -16), (.44, .22, .13, .12, 20)):
    k = min(.95, math.hypot(x / .66, y / .64))
    c, nrm = dome(k, math.atan2(x / .66, y / .64), .006)
    u = (X - nrm * nrm.x).normalized()
    v = nrm.cross(u)
    a = radians(tilt)
    u, v = u * cos(a) + v * sin(a), v * cos(a) - u * sin(a)
    hull([c + u * w * .5 * i * g + v * d_ * .5 * j * g + nrm * h for h, g in ((-.04, 1.05), (.030, 1.), (.042, .86)) for i in (-1, 1) for j in (-1, 1)], worn(lin("8b8ab0") * random.uniform(.80, 1.05), 9), lid, bevel=.006, tone=(.62, 1.14), edge=.2, jitter=.04)
# Reeds and moss on its back, thickest behind.
for k in range(34):
    a, q = random.uniform(1.9, 4.4), random.uniform(.35, .95)
    c, nrm = dome(q, a, -.01)
    tall = random.uniform(.13, .34)
    leaf(c, c + (Z + V((random.uniform(-.35, .35), random.uniform(-.5, .1), 0))) * tall, V((random.uniform(-1, 1), 1, 0)), .030, (REED if k % 3 else MOSS) * random.uniform(.8, 1.15), lid, thick=.006, bow=.012)
for k in range(16):
    c, nrm = dome(random.uniform(.55, .98), random.uniform(0, 2 * pi), .0)
    ball(c, random.uniform(.028, .055), MOSS * random.uniform(.75, 1.05), lid, 7, tone=(.7, 1.12))
# Eyes low on the edge, half shut, one pair on either side.
for q in (-1, 1):
    for a, r in ((.62, .060), (1.02, .042)):
        c, nrm = dome(.985, q * a, -.004)
        o = V((sin(q * a), cos(a), .25)).normalized()
        ball(c, r * 1.25, skin, lid, 9)
        ball(c + o * r * .62, r * .78, lin("f0d77e"), lid, 9, tone=(.9, 1.1))
        hull([c + o * r * 1.32 + V((0, 0, z)) + o.cross(Z) * x for z, x in ((-.022, 0), (.022, 0), (0, .007), (0, -.007))], VOID, lid, bevel=0)
        leaf(c + o * r * .6 + Z * r * 1.2 - o.cross(Z) * r, c + o * r * 1.05 + Z * r * .72 + o.cross(Z) * r * 1.3, o, r * 1.5, skin, lid, thick=.02)
# Teeth: the bars of a lantern, brass, from both jaws.
for j in range(15):
    a = lerp(-1.62, 1.62, j / 14)
    p = rim(a, .965)
    o = V((sin(a), cos(a), 0))
    for up, weight, z, long in ((1, under, .300, .175), (-1, lid, .345, .150)):
        q = p if up > 0 else rim(a + .115, .945)
        long *= 1 - .22 * abs(a) / 1.6
        tube([q + Z * z, q + Z * (z + up * long * .6) + o * .022, q + Z * (z + up * long) - o * .020], (.0215, .0175, .003), worn(BRASS, 14) if j % 4 else BONE, weight, n=6, bevel=0, tone=(.6, 1.2))
for weight, k, z in ((under, .985, .312), (lid, .985, .336)):
    tube([rim(a, k, z) for a in steps(-1.75, 1.75, 26)], [.019] * 27, worn(IRON, 14), weight, n=6, bevel=0, tone=(.6, 1.15))
# ---- paddles and tail ------------------------------------------------------------------------------------------------------------------------
for name, c in LEGS.items():
    q, f = (1 if c.x > 0 else -1), (1 if c.y > 0 else -1)
    w = only(f"leg_{name}")
    a, b, e = c - V((q * .10, 0, 0)), c + V((q * .20, f * .07, .03)), c + V((q * .36, f * .16, -.155))
    tube([a, b, e], (.105, .088, .062), skin, w, n=9, bevel=0, tone=(.6, 1.1))
    for t in (-38, -4, 30):
        d = Matrix.Rotation(radians(t), 3, "Z") @ V((q * .8, f * .45, 0)).normalized()
        tube([e, e + d * .10 + Z * .010, e + d * .185 - Z * .030], (.046, .036, .012), skin, w, n=6, bevel=0)
        leaf(e + d * .165 - Z * .018, e + d * .245 - Z * .045, Z, .030, BONE, w, thick=.012)
    leaf(e + V((q * .02, -f * .06, .015)), e + V((q * .17, f * .10, -.025)), Z, .19, lin("8d6f9f"), w, thick=.008)
tl = only("tail")
tube([V((0, -.50, .25)), V((0, -.70, .235)), V((.02, -.88, .20)), V((.05, -1.04, .15))], (.17, .11, .062, .02), skin, tl, n=9, bevel=0)
for k in range(5):
    leaf((.008 * k, -.60 - .09 * k, .34 - .035 * k), (.01 * k, -.72 - .09 * k, .42 - .04 * k), X, .11, MOSS, tl, thick=.012)
# ---- the stalk and its lantern -------------------------------------------------------------------------------------------------------------------
def pole(p):
    w = mix({"stalk_0": 1}, {"stalk_1": 1}, ramp(p.z, 1.08, 1.24))
    return mix(w, {"stalk_2": 1}, ramp(p.y, -.02, .08) * ramp(p.z, 1.4, 1.5) if p.z > 1.4 else 0)
S0, S1, S2, S3 = STALK
path = []
for t in steps(0, 1, 16):
    # A cubic through the four.
    k = min(2, int(t * 3))
    u = t * 3 - k
    p0, p1, p2, p3 = STALK[max(0, k - 1)], STALK[k], STALK[k + 1], STALK[min(3, k + 2)]
    path.append(.5 * ((2 * p1) + (p2 - p0) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u + (3 * p1 - p0 - 3 * p2 + p3) * u ** 3))
tube(path, [.052 - .0022 * k for k in range(17)], lambda p: lin("6b5a86").lerp(IRON, clamp((p.z - 1.0) * 2)), pole, n=8, bevel=0, tone=(.62, 1.15))
for k in range(1, 15, 2):
    d = (path[k + 1] - path[k]).normalized()
    band(path[k], d, .02, .060 - .0022 * k, .012, STRAW_OLD if k % 4 == 1 else MOSS * .9, pole, 8, bevel=0)
for k in (3, 6, 9):
    for q in (-1, 1):
        leaf(path[k], path[k] + V((q * .15, -.04, .02 - .05 * (k % 2))), Z, .060, REED * random.uniform(.8, 1.1), pole, thick=.007, bow=.02)
lantern(S3 + Z * -.02, .50, only("lamp"))
tube([S3 + V((0, -.02, .02)), S3 + V((0, .03, .02)), S3 + V((0, .035, -.02)), S3 + V((0, .0, -.035))], (.018, .016, .013, .008), IRON, only("stalk_2"), n=6, bevel=0)

# ---- poses ------------------------------------------------------------------------------------------------------------------------------------------
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0., open=0., ltip=0., s0=0., s1=0., s2=0., side=0., twist=0., hang=0., hside=0., tail=0., tside=0., **{k + n_: 0. for n_ in LEGS for k in ("sweep_", "lift_")})
def solve(p):
    d = {"root": Matrix()}
    B = d["body"] = move((p["x"], p["y"], p["z"])) @ turn(MID, -p["yaw"], "Z") @ turn(MID, p["pitch"], "X") @ turn(MID, p["roll"], "Y")
    d["lid"] = B @ turn(HINGE, p["open"], "X") @ turn(HINGE, p["ltip"], "Y")
    up = d["lid"]
    lean = Matrix()
    for i, k in enumerate(("s0", "s1", "s2")):
        up = up @ turn(STALK[i], -p[k] - (p["open"] * .75 if i == 0 else 0), "X") @ turn(STALK[i], p["side"] * (.5 + .4 * i), "Y") @ turn(STALK[i], p["twist"], "Z")
        d[f"stalk_{i}"] = up
    # The lantern hangs straight down whatever the stalk does.
    at_ = up @ STALK[3]
    d["lamp"] = move(at_) @ Matrix.Rotation(radians(p["hang"]), 4, "X") @ Matrix.Rotation(radians(p["hside"]), 4, "Y") @ move(-STALK[3])
    d["tail"] = B @ turn(V((0, -.55, .26)), p["tail"], "X") @ turn(V((0, -.55, .26)), p["tside"], "Z")
    for n_, c in LEGS.items():
        q = 1 if c.x > 0 else -1
        d[f"leg_{n_}"] = B @ turn(c, p["sweep_" + n_] * q, "Z") @ turn(c, -p["lift_" + n_] * q, "Y")
    return d
make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)
every = lambda k, v, which=LEGS: {k + n_: v for n_ in which}
SUNK = dict(z=-.46, open=0., s0=-6., s1=-4., s2=4., **every("lift_", 26.))
def lure(f):
    a = 2 * pi * f / 80
    return {"side": 7 * sin(a), "s1": 4 * sin(2 * a + .5), "hang": 5 * sin(2 * a - .6), "hside": 9 * sin(a - .7), "twist": 5 * sin(a + 1), "open": 1.2 * max(0, sin(a - 1)) ** 4}
def crawl(f):
    out, a = {}, 2 * pi * f / 26
    for n_, o in (("fr", 0), ("bl", 0), ("fl", pi), ("br", pi)):
        out["sweep_" + n_], out["lift_" + n_] = 26 * cos(a + o), 20 * max(0, sin(a + o))
    return {**out, "z": .03 * abs(sin(a)), "roll": 5 * sin(a), "yaw": 5 * cos(a), "side": -8 * sin(a - .4), "hang": 8 * sin(2 * a), "hside": 12 * sin(a - .8), "open": 4 + 4 * sin(2 * a), "tside": 14 * sin(a)}
GAPE = dict(z=.02, y=-.14, pitch=13., open=52., s0=-34., s1=-26., s2=-10., tail=-12., **every("lift_", -6.))
SNAP = dict(z=.02, y=.30, pitch=-7., open=2., s0=26., s1=14., s2=8., hang=30., tail=14., **every("sweep_", -24.))
CLIPS = [
    make("Idle", (0, "line", SUNK), (80, "line", {}), also=lure),
    make("Move", (0, "line", dict(z=.0, open=4., s0=4.)), (26, "line", {}), also=crawl),
    # The ground heaves, and it opens as wide as a door.
    make("Windup", (0, "line", SUNK), (5, "out", dict(z=-.10, pitch=6., open=14., s0=-18., **every("lift_", 0.))), (12, "out", GAPE), (18, "line", dict(open=58., y=-.18, pitch=15., s0=-38.)), also=lambda f: {"x": .014 * sin(f * 2.6) * clamp(f / 4), "hside": 14 * sin(f * .9), "hang": 10 * cos(f * .7)}),
    make("Strike", (0, "line", dict(GAPE, open=58., y=-.18, pitch=15., s0=-38.)), (4, "in", SNAP), (6, "out", dict(open=7.)), (8, "in", dict(open=1.))),
    # It chews on nothing, its lantern still swinging.
    make("Recover", (0, "line", dict(SNAP, open=1.)), (8, "inout", dict(BASE, y=.10, open=12., s0=8.)), (13, "in", dict(open=1.)), (19, "out", dict(open=9., y=.02)), (24, "in", dict(open=0.)), (40, "inout", BASE), also=lambda f: {"hang": 34 * cos(f * .42) * (1 - f / 40) ** 1.4 - (34 if f == 0 else 0), "hside": 12 * sin(f * .3) * (1 - f / 40)}),
    make("Stagger", (0, "line", {}), (2, "out", dict(y=-.08, z=.02, pitch=8., open=20., ltip=6., s0=-16., hang=-20.)), (6, "inout", dict(y=-.02, z=-.03, pitch=-3., open=3., s0=8., hang=14.)), (12, "spring", BASE)),
    make("Stagger_Heavy", (0, "line", {}), (4, "out", dict(y=-.18, z=.10, pitch=26., roll=10., open=44., s0=-40., s1=-24., side=16., hang=-34., **every("lift_", 22.))), (10, "in", dict(z=-.03, pitch=-5., roll=-5., open=14., s0=22., side=-10., hang=26., **every("lift_", 0.))), (13, "in", dict(open=0.)), (22, "spring", BASE)),
    make("Parried", (0, "line", dict(SNAP, open=20.)), (5, "out", dict(BASE, y=-.20, z=.14, pitch=34., roll=14., open=66., s0=-24., s1=-14., side=24., hang=-40., **every("lift_", 30.))), (12, "in", dict(z=-.03, y=-.08, pitch=0., roll=0., open=34., s0=38., s1=26., side=-14., hang=30., **every("lift_", 6.), **every("sweep_", 18.))),
         (38, "line", dict(open=30.)), (48, "inout", BASE), also=lambda f: {"side": 12 * sin(f * .4) * clamp((f - 12) / 5) * clamp((44 - f) / 6), "hside": 16 * sin(f * .4 - .7) * clamp((f - 12) / 5) * clamp((44 - f) / 6)}),
    # The lantern goes over last, and the mud takes it back.
    make("Death", (0, "line", {}), (4, "out", dict(z=.08, pitch=16., open=60., s0=-30., s1=-20., hang=-30., **every("lift_", 24.))), (11, "in", dict(z=-.05, pitch=-3., open=22., s0=10., s1=10., hang=20., **every("lift_", 2.), **every("sweep_", 26.))), (15, "in", dict(open=4.)), (27, "in", dict(s0=30., s1=34., s2=22., side=34., hang=12.)), (30, "out", dict(s0=27.)), (32, "in", dict(s0=30., hang=0.)), (50, "inout", dict(z=-.17))),
]
beast, _ = finish(ROOT, "Falselight", rig, "FalselightBody", actions=CLIPS, strength=2.3)
span = beast.data.vertices
print("SIZE", [[round(f(v.co[i] for v in span), 3) for f in (min, max)] for i in range(3)])
if PREVIEW:
    view = Preview(rig, (beast,), (640, 560), line=.004)
    dusk()
    def look(name, clip_, frame, yaw, scale=2.8, focus=(0, 0, .8), lift=.35):
        view.pose(clip_, frame)
        view.shot(name, yaw, focus, scale, lift)
    look("a_front", "Move", 1, 12)
    look("a_34", "Move", 1, 45)
    look("a_side", "Move", 1, 90, lift=.15)
    look("a_buried", "Idle", 1, 30)
    look("a_open", "Windup", 18, 20)
    look("a_game", "Idle", 1, 30, 4.4, (0, 0, .5), 1.2)
    for k, (c, f) in enumerate((("Move", 9), ("Windup", 6), ("Windup", 18), ("Strike", 5), ("Recover", 8), ("Stagger_Heavy", 5), ("Parried", 6), ("Parried", 24), ("Death", 28), ("Death", 50))):
        look(f"c_{k:02}{c}", c, f, 55, 3.4)
lowest(rig, beast, CLIPS, -.62, skip=("lamp",))
reopened(ROOT, "Falselight", ("root", "lid", "lamp", "stalk_2"), ("Idle", "Move", "Windup", "Strike", "Recover", "Stagger", "Stagger_Heavy", "Parried", "Death"))
