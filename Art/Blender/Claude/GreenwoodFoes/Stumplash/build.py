"""Claude's Stumplash: a felled stump that has grown a crimson bud and one long clawed root (docs/splashart/greenwood/underleaf.png).

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
It stands rooted and faces +Y. The root lies on the ground and sweeps once all the way round, from its right hand side over the front;
or the whole thing screws itself down and a hump of torn earth wanders off with it. Writes Stumplash.fbx, Stumplash_Animations.fbx,
Stumplash.materials.json and Stumplash.blend.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1])]
from woodfoes import *

ramp = lambda x, a, b: clamp((x - a) / (b - a))

ROOT = Path(__file__).resolve().parent
start("SL", "ffd27a", 91)
N, FROM, LONG = 8, .42, 3.05
SEG = (LONG - FROM) / N
JOINT = [V((0, FROM + SEG * k, .20 - .05 * min(1, k / 3))) for k in range(N + 1)]
VINE = [V((0, -.10, .82)), V((-.05, -.34, 1.10)), V((.03, -.38, 1.42)), V((.02, -.18, 1.68)), V((0, .02, 1.72))]
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("stump", (0, 0, .02), (0, 0, .5), "root"), ("mound", (0, 0, .05), (0, .2, .05), "root")]
bones += [("arm_0", JOINT[0], JOINT[1], "root")] + [(f"arm_{k}", JOINT[k], JOINT[k + 1], f"arm_{k - 1}") for k in range(1, N)]
bones += [(f"vine_{k}", VINE[k], VINE[k + 1], f"vine_{k - 1}" if k else "stump") for k in range(4)] + [("bud", VINE[4], VINE[4] + V((0, .1, .3)), "vine_3")]
rig = skeleton(bones)
stump, mound = only("stump"), only("mound")

# ---- the stump: a fluted bark barrel, a sawn face with rings, one split side ---------------------------------------------------------
def girth(a, h):
    flute = .035 * sin(a * 7 + .6) + .020 * sin(a * 13 + 2)
    foot = .30 * max(0, 1 - h / .42) ** 1.8 * (1 + .55 * sin(a * 5 + 1))
    return .455 + flute + foot - .05 * h
def bark(p):
    a = math.atan2(p.y, p.x)
    c = BARK.lerp(BARK_DARK, clamp(.5 - 5 * (.035 * sin(a * 7 + .6) + .020 * sin(a * 13 + 2)) + .5 * noise.noise(p * 6)))
    mossy = clamp((noise.noise(V((p.x * 3.4, p.y * 3.4, p.z * 1.6 + 4))) + .22 * V((p.x, p.y, 0)).normalized().dot(V((-.7, .3, 0))) - .16) * 4)
    return c.lerp(MOSSY, mossy * .75)
levels = (0., .08, .2, .36, .55, .72, .86)
count = 30
def rim(a):
    """Its top was torn on the far side when the tree fell."""
    return .84 + .05 * sin(a * 9) + (.20 * max(0, sin(a - 3.9)) ** 3) * (1 if int(a * 9) % 2 else .45)
loops = [[V((cos(a) * girth(a, h) * (1 - .0 * h), sin(a) * girth(a, h), h if h < .8 else rim(a))) for a in [2 * pi * k / count for k in range(count)]] for h in levels]
rings(loops, bark, stump, caps=(True, False), bevel=0, tone=(.60, 1.16), jitter=.07)
for k, (r0, r1, tint) in enumerate(((.455, .385, BARK_LIT), (.385, .30, WOOD), (.30, .275, RING), (.275, .20, WOOD_LIT), (.20, .178, RING), (.178, .10, WOOD), (.10, .082, RING), (.082, .001, WOOD_LIT))):
    ring_ = lambda r, z: [V((cos(a) * r * (1 + .05 * sin(a * 3 + 1)), sin(a) * r * (1 + .05 * sin(a * 3 + 1)), z)) for a in [2 * pi * j / 24 for j in range(24)]]
    rings([ring_(r0, .80 + .004 * k), ring_(r0, .835 + .004 * k), ring_(r1, .835 + .004 * k), ring_(r1, .80)], tint, stump, caps=(False, False), bevel=0, tone=(.86, 1.08), jitter=.02)
for a in (3.5, 3.85, 4.2, 4.6, 5.0):
    b = V((cos(a) * .40, sin(a) * .40, .80))
    hull([b + V((cos(a + e) * .07, sin(a + e) * .07, z)) for e in (0, 2.1, 4.2) for z in (-.05, .0)] + [b + V((cos(a) * .05, sin(a) * .05, random.uniform(.20, .38)))], WOOD_LIT if a < 4.3 else WOOD, stump, bevel=0, tone=(.66, 1.12))
# Its feet: old roots that run into the ground all round.
for a in (.35, 1.05, 2.0, 2.75, 3.6, 4.4, 5.3, 5.95):
    o, s = V((cos(a), sin(a), 0)), V((-sin(a), cos(a), 0))
    far, bend = random.uniform(.80, 1.05), random.uniform(-.16, .16)
    tube([o * .40 + Z * .24, o * .56 + Z * .15 + s * bend * .3, o * (far - .1) + Z * .05 + s * bend, o * far + s * bend * 1.6 - Z * .05], (.125, .10, .062, .02), bark, stump, n=7, bevel=0, rough=.1, tone=(.6, 1.12))
for a, z, long in ((.9, .80, .24), (2.6, .82, .28), (1.7, .42, .20), (5.6, .5, .20), (3.1, .30, .22)):
    o = V((cos(a), sin(a), 0))
    b = o * (.43 if z > .7 else .50) + Z * z
    frond(b, b + o * long * .85 + Z * long * .45, Z - o * .4, long * .55, LEAF if int(a * 3) % 2 else LEAF_LIT, stump, vein=LEAF_LIT)
for a, z in ((1.25, .16), (1.45, .13), (4.9, .2)):
    c = V((cos(a) * .72, sin(a) * .72, z))
    for j in range(5):
        t = 2 * pi * j / 5
        leaf(c, c + V((cos(t) * .055, sin(t) * .055, .012)), Z, .045, lin("fbf4e4"), stump, thick=.006)
    ball(c + Z * .012, .017, lin("f2c14a"), stump, 6)

# ---- the vine and its bud --------------------------------------------------------------------------------------------------------------
def spline(points, t):
    k = min(len(points) - 2, int(t * (len(points) - 1)))
    f = t * (len(points) - 1) - k
    p = [points[max(0, k - 1)], points[k], points[k + 1], points[min(len(points) - 1, k + 2)]]
    return (p[1] * 2 + (p[2] - p[0]) * f + (p[0] * 2 - p[1] * 5 + p[2] * 4 - p[3]) * f * f + (p[1] * 3 - p[0] - p[2] * 3 + p[3]) * f ** 3) * .5
def along(p):
    t = min(steps(0, 1, 40), key=lambda t: (spline(VINE, t) - p).length) * 4
    k = min(3, int(t))
    f = ramp(t - k, .55, 1.) * .5 if k < 3 else 0
    b = ramp(1 - (t - k), .55, 1.) * .5 if k else 0
    return mix(mix({f"vine_{k}": 1}, {f"vine_{min(3, k + 1)}": 1}, f), {f"vine_{max(0, k - 1)}": 1}, b)
vine_tint = lambda p: ROOT_.lerp(BARK_LIT, clamp(.4 + noise.noise(p * 11)))
tube([VINE[0] + V((.05, .06, -.16))] + [spline(VINE, t) for t in steps(0, 1, 14)], [.155] + [.125 - .0052 * k for k in range(15)], vine_tint, along, n=8, bevel=0, rough=.06, tone=(.6, 1.14))
tube([VINE[0] + V((-.20, .02, -.10)), V((-.28, -.20, 1.02)), V((-.14, -.42, 1.20)), V((.10, -.46, 1.30)), V((.12, -.32, 1.46))], (.07, .058, .05, .042, .02), vine_tint, only("vine_1"), n=6, bevel=0, tone=(.6, 1.1))
for k, t in enumerate(steps(.08, .90, 9)):
    c, d = spline(VINE, t), (spline(VINE, t + .02) - spline(VINE, t - .02)).normalized()
    _, u, w = frame_of(d)
    a = k * 2.4
    o = u * cos(a) + w * sin(a)
    thorn(c + o * (.115 - .06 * t), o + d * .3, .115, along)
for t, a in ((.30, 1.), (.52, 3.4), (.72, 5.)):
    c, d = spline(VINE, t), (spline(VINE, t + .02) - spline(VINE, t - .02)).normalized()
    _, u, w = frame_of(d)
    o = u * cos(a) + w * sin(a)
    frond(c + o * .06, c + o * .32 + Z * .03, d, .17, LEAF_LIT if a < 3 else LEAF, along, vein=LEAF_LIT)
bud, up = only("bud"), V((0, .34, 1)).normalized()
base = VINE[4]
_, bu, bw = frame_of(up)
lathe(base - up * .03, up, ((0, .05), (.05, .125), (.12, .18), (.20, .198), (.30, .175), (.40, .115), (.48, .045)), lambda p: BUD.lerp(BUD_DARK, clamp(.4 - (p - base).dot(up) * 1.6)), bud, 9, tone=(.62, 1.2))
for layer, (n_, r, tall, wide, tint) in enumerate(((3, .175, .54, .30, BUD_LIT), (4, .200, .43, .29, BUD), (5, .206, .32, .26, BUD_DARK))):
    for j in range(n_):
        a = 2 * pi * (j + .37 * layer) / n_
        o = bu * cos(a) + bw * sin(a)
        s = up.cross(o)
        q = lambda x, h, r_: base + s * x * wide + o * r_ + up * h
        hull([q(-.5, .10, r * .80), q(.5, .10, r * .80), q(-.42, tall * .55, r * .80), q(.42, tall * .55, r * .80), q(0, .06, r), q(0, tall * .5, r * 1.10), q(0, tall, r * .20), q(0, tall * .5, r * .70)], tint, bud, bevel=0, tone=(.60, 1.24), jitter=.05)
for j in range(6):
    a = 2 * pi * j / 6 + .3
    o = bu * cos(a) + bw * sin(a)
    leaf(base + o * .05 - up * .03, base + o * (.23 + .05 * (j % 2)) + up * (.20 + .05 * (j % 2)), o - up * .2, .15, LEAF_LIT if j % 2 else LEAF, bud, bow=.05, thick=.012)

# ---- the root it strikes with ------------------------------------------------------------------------------------------------------------
def lash(p):
    t = clamp((p.y - FROM) / SEG, 0, N - .001)
    k = int(t)
    f = ramp(t - k, .5, 1.) * .5 if k < N - 1 else 0
    b = ramp(1 - (t - k), .5, 1.) * .5 if k else 0
    return mix(mix({f"arm_{k}": 1}, {f"arm_{min(N - 1, k + 1)}": 1}, f), {f"arm_{max(0, k - 1)}": 1}, b)
wave = lambda y: .045 * sin(y * 5.2)
thick_ = lambda y: .175 - .030 * (y - FROM) + .015 * sin(y * 9)
root_tint = lambda p: ROOT_.lerp(BARK_LIT, clamp(.35 + .9 * noise.noise(p * 8))).lerp(CLAW, ramp(p.y, 2.15, 2.6)).lerp(MOSSY, clamp((noise.noise(V((p.x * 4, p.y * 2.6, 9))) - .18) * 4) * (1 - ramp(p.y, 1.7, 2.2)))
ys = steps(.18, 2.45, 17)
tube([V((wave(y), y, .20 - .05 * min(1, max(0, (y - FROM) / SEG / 3)))) for y in ys], [thick_(y) for y in ys], root_tint, lash, n=9, bevel=0, rough=.07, tone=(.60, 1.16))
# A second strand winds about the first.
tube([V((wave(y) + cos(y * 4.4) * thick_(y) * .95, y, .18 + sin(y * 4.4) * thick_(y) * .8)) for y in steps(.3, 2.0, 16)], [.055 - .0022 * k for k in range(17)], lambda p: BARK_LIT.lerp(MOSSY, .35 + .3 * noise.noise(p * 7)), lash, n=6, bevel=0, tone=(.6, 1.12))
# The claw: a flat red sickle, its edge pale.
claw = [V((.02, 2.36, .14)), V((.05, 2.60, .20)), V((.02, 2.82, .24)), V((-.12, 3.02, .20)), V((-.36, 3.14, .08))]
for (a, b), (ra, rb) in zip(zip(claw, claw[1:]), zip((.15, .19, .16, .10), (.19, .16, .10, .006))):
    d = (b - a).normalized()
    s = d.cross(Z).normalized()
    hull([q + s * r * e * .55 for q, r in ((a, ra), (b, rb)) for e in (-1, 1)] + [q + Z * r * e for q, r in ((a, ra), (b, rb)) for e in (-.9, 1.05)], lambda p: CLAW.lerp(lin("7a2a2c"), clamp((p.y - 2.4) * .9)), lash, bevel=.006, edge=.3, tone=(.6, 1.2))
for k, y in enumerate(steps(.62, 2.3, 8)):
    a = (.55, 2.5, 1.5, .3, 2.8, 1.2, .8, 2.2, 1.6)[k]
    o = V((cos(a), 0, sin(a)))
    thorn(V((wave(y), y, .17)) + o * thick_(y) * .88, o + Y * .25, .15 - .008 * k, lash)
for y, q in ((.8, 1), (1.45, -1), (1.9, 1)):
    b = V((q * .1, y, .2))
    frond(b, b + V((q * .24, .06, .10)), Z, .13, LEAF_LIT if q > 0 else LEAF, lash, vein=LEAF_LIT)

# ---- what is to be seen of it under the ground: earth and boards broken open, thorns sticking out -----------------------------------------
for ring_no, (r, tall, n_) in enumerate(((.62, .20, 11), (.36, .36, 8), (.12, .46, 4))):
    for j in range(n_):
        a = 2 * pi * (j + .4 * ring_no) / n_ + random.uniform(-.15, .15)
        o, s = V((cos(a), sin(a), 0)), V((-sin(a), cos(a), 0))
        c = o * r * random.uniform(.9, 1.1)
        w = random.uniform(.15, .22)
        hull([c + s * w * e + o * w * .8 * q - Z * .12 for e in (-1, 1) for q in (-1, 1)] + [c + s * w * .55 * e - o * .06 + Z * (tall * random.uniform(.75, 1.1)) for e in (-1, 1)] + [c + o * .06 + Z * tall * .6], (EARTH, EARTH_LIT, SAWDUST * .8)[(j + ring_no) % 5 % 3], mound, bevel=0, tone=(.6, 1.16), jitter=.08)
for j in range(7):
    a = 2 * pi * j / 7 + .2
    o = V((cos(a), sin(a), 0))
    r = random.uniform(.12, .5)
    tube([o * r - Z * .05, o * (r + .06) + Z * .34, o * (r + .20) + Z * .50, o * (r + .33) + Z * .42], (.055, .048, .035, .004), ROOT_ if j % 2 else CLAW, mound, n=6, bevel=0, tone=(.6, 1.14))

# ---- poses -----------------------------------------------------------------------------------------------------------------------------------
DEEP = -2.6
BASE = dict(z=0., twist=0., lean=0., roll=0., arm=-38., curl=17., tipc=4., lift=0., rise=0., tiplift=0., armz=0., bend=0., sway=0., nod=0., look=0., mound=DEEP)
def solve(p):
    d = {"root": Matrix(), "mound": move((0, 0, p["mound"]))}
    S = d["stump"] = move((0, 0, p["z"])) @ turn((0, 0, 0), -p["twist"], "Z") @ turn((0, 0, 0), p["lean"], "X") @ turn((0, 0, 0), p["roll"], "Y")
    up_ = S
    for k in range(4):
        up_ = up_ @ turn(VINE[k], p["bend"] * (.5, .9, 1., 1.)[k], "X") @ turn(VINE[k], p["sway"] * (.4, .8, 1., 1.)[k], "Y") @ turn(VINE[k], -p["look"] * .25, "Z")
        d[f"vine_{k}"] = up_
    d["bud"] = up_ @ turn(VINE[4], p["nod"], "X")
    A = move((0, 0, p["z"] + p["armz"])) @ turn((0, 0, 0), -p["arm"] - p["twist"], "Z")
    for k in range(N):
        share = k / (N - 1)
        A = A @ turn(JOINT[k], -(p["curl"] * (1 if k else 0) + p["tipc"] * share), "Z") @ turn(JOINT[k], (p["rise"] if k == 0 else p["lift"]) + (p["tiplift"] if k >= N - 2 else 0), "X")
        d[f"arm_{k}"] = A
    return d
make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)
breathe = lambda f, n_, k=1.: {"bend": 3 * k * sin(2 * pi * f / n_), "sway": 5 * k * sin(2 * pi * f / n_ + 1), "nod": 5 * k * sin(2 * pi * f / n_ + 2), "curl": 2.2 * k * sin(2 * pi * f / n_), "tipc": 5 * k * sin(4 * pi * f / n_), "tiplift": 4 * k * max(0, sin(4 * pi * f / n_ + .6)), "roll": .8 * k * sin(2 * pi * f / n_)}
TAUT = dict(arm=104., curl=0., tipc=-1.5, lift=0., rise=0., bend=9., sway=-12., nod=-10., lean=3., roll=-5., twist=16.)
OPEN = dict(arm=-262., curl=5., tipc=9., bend=-15., nod=-46., sway=8., lean=-3., roll=4., twist=-10.)
UNDER = dict(z=DEEP, armz=0., twist=330., arm=20., curl=20., rise=30., lift=4., mound=0.)
CLIPS = [
    make("Idle", (0, "line", {}), (60, "line", {}), also=lambda f: breathe(f, 60)),
    # The root is drawn out straight to its right and strains; the bud leans away from it.
    make("Cut_Windup", (0, "line", {}), (9, "inout", dict(TAUT, arm=60., curl=-4., tiplift=5.)), (17, "out", TAUT), (27, "line", dict(TAUT, arm=108., bend=12., twist=20.)), also=lambda f: {"arm": .9 * sin(f * 2.7) * clamp((f - 13) / 5), "tipc": 1.2 * sin(f * 3.1) * clamp((f - 13) / 5), "sway": 2 * sin(f * 2.2) * clamp((f - 13) / 5)}),
    # Once all the way round, over the front, low.
    make("Cut", (0, "line", dict(TAUT, arm=108., bend=12., twist=20.)), (14, "line", dict(OPEN, arm=-252., curl=2., tipc=4., bend=-9., nod=-14.)), also=lambda f: {"curl": 5.5 * sin(pi * f / 14), "sway": 14 * sin(pi * f / 14)}),
    make("Cut_Recover", (0, "line", dict(OPEN, arm=-252., curl=2., tipc=4., bend=-9., nod=-14.)), (7, "out", OPEN), (24, "line", dict(OPEN, arm=-268., nod=-50.)), (34, "inout", dict(BASE, arm=-398.)), also=lambda f: {"sway": 9 * sin(f * .55) * clamp(1 - f / 24), "roll": 2.5 * sin(f * .55) * clamp(1 - f / 22)}),
    # Up goes the root, down into the ground, and it screws the rest in after it.
    make("Windup", (0, "line", {}), (5, "out", dict(arm=0., curl=2., tipc=0., rise=56., lift=7., bend=9., nod=-12., lean=4.)), (9, "in", dict(rise=16., lift=-17., bend=-9., nod=16., lean=-5., z=-.04, mound=-.45)), (20, "in", dict(UNDER, mound=-.02, bend=20., nod=0., lift=-12.))),
    make("Under", (0, "line", UNDER), (16, "line", UNDER), also=lambda f: {"mound": .055 * sin(2 * pi * f / 8) + .02 * sin(2 * pi * f / 4)}),
    # Bud first, its root thrown wide.
    make("Strike", (0, "line", dict(UNDER, twist=-60., arm=30., curl=6., rise=66., lift=6., bend=-6.)), (5, "out", dict(z=.42, twist=0., arm=-20., curl=10., rise=52., lift=1., tiplift=14., bend=10., nod=-20., mound=-.05)), (8, "in", dict(z=.10, rise=30., lift=-5., mound=-.3))),
    make("Recover", (0, "line", dict(z=.10, rise=30., lift=-5., tiplift=14., arm=-20., curl=10., bend=10., nod=-20., mound=-.3)), (4, "in", dict(z=-.03, rise=0., lift=0., tiplift=0., bend=-18., nod=-40., lean=-4., mound=-.5)), (8, "out", dict(z=0., lean=0.)), (26, "line", dict(nod=-46., arm=-30., mound=-1.2)), (36, "inout", BASE),
         also=lambda f: {"sway": 10 * sin(f * .5) * clamp((f - 4) / 4) * clamp((26 - f) / 8), "roll": 2 * sin(f * .5) * clamp((26 - f) / 8)}),
    make("Stagger", (0, "line", {}), (2, "out", dict(lean=7., bend=14., nod=18., curl=22., roll=3.)), (6, "inout", dict(lean=-2., bend=-6., nod=-8.)), (12, "spring", BASE)),
    make("Stagger_Heavy", (0, "line", {}), (3, "out", dict(lean=13., bend=24., nod=30., sway=16., curl=30., tiplift=12., roll=6.)), (10, "inout", dict(lean=-5., bend=-14., nod=-26., sway=-10., roll=-3.)), (24, "inout", BASE)),
    make("Parried", (0, "line", dict(TAUT, arm=60.)), (4, "out", dict(BASE, arm=80., curl=-18., rise=22., lift=5., lean=15., bend=26., nod=24., roll=-7.)), (12, "in", dict(arm=70., curl=-8., rise=0., lift=0., lean=-4., bend=-17., nod=-52.)), (36, "line", dict(arm=60., curl=-4.)), (48, "inout", BASE),
         also=lambda f: {"sway": 9 * sin(f * .45) * clamp((f - 10) / 4) * clamp((40 - f) / 6)}),
    # The bud falls open to the ground, the root curls up like a dry leaf, and the stump is a stump again.
    make("Death", (0, "line", {}), (4, "out", dict(lean=10., bend=22., nod=20., rise=30., lift=9., curl=26.)), (16, "in", dict(lean=0., bend=-34., nod=-50., sway=10., rise=4., lift=6., curl=40., tipc=14.)), (22, "out", dict(bend=-38., nod=-58.)), (50, "line", dict(curl=46., bend=-41., nod=-62., lift=4.))),
]
body, _ = finish(ROOT, "Stumplash", rig, "StumplashBody", actions=CLIPS, strength=1.6)
if PREVIEW:
    view = Preview(rig, (body,), (760, 560), line=.006)
    forest_ground()
    def look(name, clip_, frame, yaw, scale=3.2, focus=(0, .2, .9), lift=.4):
        view.pose(clip_, frame)
        view.shot(name, yaw, focus, scale, lift)
    look("a_front", "Idle", 3, 14)
    look("a_34", "Idle", 20, 50)
    look("a_side", "Idle", 1, 90)
    look("a_back", "Idle", 1, 200)
    look("a_game", "Idle", 2, 180, 8, (0, 0, .6), .55)
    for k, (c, f) in enumerate((("Cut_Windup", 10), ("Cut_Windup", 26), ("Cut", 4), ("Cut", 8), ("Cut", 12), ("Cut_Recover", 14), ("Windup", 6), ("Windup", 10), ("Windup", 15), ("Under", 4), ("Strike", 3), ("Strike", 6), ("Recover", 14), ("Stagger_Heavy", 4), ("Parried", 24), ("Death", 50))):
        look(f"c_{k:02}{c}", c, f, 160, 7.6, (0, 0, .6), .75)
reopened(ROOT, "Stumplash", ("root", "stump", "bud", "arm_7", "mound"), ("Idle", "Windup", "Under", "Strike", "Recover", "Cut_Windup", "Cut", "Cut_Recover", "Stagger", "Stagger_Heavy", "Parried", "Death"))
