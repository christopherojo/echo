"""Claude's Tollbell: a knot of roots that has crept under one of the settlement's bells and walks about with it. No drawing exists;
bell, bands and leaf emblem are the ones in docs/gameplay/greenwood/02-stag.png.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
It faces +Y, its mallet in the right hand. To ring, it draws the mallet back in a wide arc and strikes its own bell. Writes
Tollbell.fbx, Tollbell_Animations.fbx, Tollbell.materials.json and Tollbell.blend.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1])]
from woodfoes import *

ramp = lambda x, a, b: clamp((x - a) / (b - a))
ROOT = Path(__file__).resolve().parent
start("TB", "ffb84a", 23)
MID, CROWN = V((0, 0, .62)), V((0, 0, 1.18))
HIP, KNEE, ANKLE = V((.17, 0, .46)), V((.25, .10, .27)), V((.24, -.02, .08))
SHO, ELB, HAND = V((.40, .06, .56)), V((.63, .06, .44)), V((.66, .30, .56))
GRIP = V((.10, .62, .52)).normalized()
m_ = lambda v, q: V((v.x * q, v.y, v.z))
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("body", (0, 0, .42), (0, 0, .7), "root"), ("bell", CROWN, CROWN - Z * .3, "body"), ("sprout", CROWN + Z * .10, CROWN + Z * .34, "bell")]
for s, q in (("r", 1), ("l", -1)):
    bones += [(f"thigh_{s}", m_(HIP, q), m_(KNEE, q), "body"), (f"shin_{s}", m_(KNEE, q), m_(ANKLE, q), f"thigh_{s}"), (f"foot_{s}", m_(ANKLE, q), m_(ANKLE, q) + Y * .15, f"shin_{s}"),
              (f"upper_{s}", m_(SHO, q), m_(ELB, q), "body"), (f"fore_{s}", m_(ELB, q), m_(HAND, q), f"upper_{s}")]
bones += [("mallet", HAND, HAND + GRIP * .3, "fore_r")]
rig = skeleton(bones)
body, bell = only("body"), only("bell")

# ---- the bell: old bronze, green where the rain runs, gold bands, a leaf in front ------------------------------------------------------
def metal_(p):
    a = math.atan2(p.y, p.x)
    run = clamp((noise.noise(V((cos(a) * 3.4, sin(a) * 3.4, p.z * .7))) + .12) * 3.2) * clamp((1.16 - p.z) * 3)
    return BRONZE_.lerp(BRONZE_DARK, clamp(.35 + .8 * noise.noise(p * 7))).lerp(PATINA, run * .85)
PROFILE = ((0, .10), (.015, .19), (.06, .245), (.16, .285), (.34, .325), (.50, .385), (.60, .455), (.655, .505), (.70, .52), (.725, .505))
lathe(CROWN, -Z, PROFILE, metal_, bell, 20, caps=(True, False), tone=(.58, 1.24), jitter=.04)
lathe(CROWN - Z * .725, Z, ((0, .505), (.03, .455), (.12, .37), (.34, .29), (.52, .22), (.56, .02)), lambda p: BRONZE_DARK * clamp(1.2 - (p.z - .45) * 2, .25, 1), bell, 20, caps=(False, True), tone=(.5, .9))
for h, r, wide, tint in ((.13, .283, .012, BRONZE_LIT), (.36, .342, .016, BRONZE_LIT), (.41, .352, .008, BRONZE_LIT), (.665, .522, .020, BRONZE_LIT)):
    band(CROWN - Z * h, Z, r - .03, r, wide, tint, bell, 20, bevel=0, tone=(.66, 1.2))
at = lambda x, h, out=0.: V((x, math.sqrt(max(0, (.29 + .13 * clamp(h / .55) + out) ** 2 - x * x)), CROWN.z - h))
leaf(at(0, .345, .03), at(0, .165, .02), Y, .125, BRONZE_LIT, bell, thick=.03, belly=.45)
for q in (-1, 1):
    leaf(at(0, .345, .035), at(q * .10, .235, .02), Y, .07, BRONZE_LIT, bell, thick=.026, belly=.5)
# A crack, and what grows in it.
tube([V((cos(a) * r, sin(a) * r, CROWN.z - h)) for a, r, h in ((2.35, .505, .72), (2.42, .462, .60), (2.30, .400, .50), (2.40, .352, .40), (2.33, .334, .30))], (.022, .018, .015, .011, .003), VOID, bell, n=5, bevel=0, tone=(1, 1))
for a, h, r in ((2.38, .56, .43), (2.33, .44, .37), (2.5, .62, .48)):
    o = V((cos(a), sin(a), 0))
    b = o * r + Z * (CROWN.z - h)
    frond(b, b + o * .13 + Z * .05, Z, .085, LEAF_LIT, bell, vein=LEAF_LIT)
band(CROWN + Z * .075, Y, .042, .082, .026, BRONZE_LIT, bell, 10, bevel=0)
for j in range(9):
    a = 2 * pi * j / 9 + .2
    o = V((cos(a), sin(a), 0))
    r = random.uniform(.05, .17)
    ball(o * r + Z * (1.175 - r * .25), random.uniform(.05, .08), MOSSY * random.uniform(.8, 1.15), bell, 6)
sprout = only("sprout")
tube([CROWN + Z * .05 + X * .06, CROWN + V((.08, 0, .16)), CROWN + V((.05, .02, .27))], (.017, .014, .009), LEAF_DARK, sprout, n=5, bevel=0)
for q, tint in ((-1, LEAF_LIT), (1, LEAF)):
    b = CROWN + V((.05, .02, .26))
    frond(b, b + V((q * .17, .04, .10)), V((-q * .4, 0, 1)), .10, tint, sprout, vein=LEAF_LIT)

# ---- who sits under it: a knot of roots, two eyes in the dark --------------------------------------------------------------------------
root_ = lambda p: ROOT_.lerp(BARK_LIT, clamp(.4 + noise.noise(p * 10))).lerp(MOSSY, clamp((noise.noise(p * 5 + Z * 3) - .2) * 3) * .7)
lathe((0, 0, .36), Z, ((0, .10), (.04, .20), (.12, .27), (.26, .26), (.42, .18), (.52, .05)), lambda p: root_(p) * .72, body, 12, tone=(.5, 1.05))
for j in range(7):
    a = 2 * pi * j / 7
    path = [V((cos(a + t * 1.4) * r, sin(a + t * 1.4) * r, .36 + .34 * t)) for t, r in zip(steps(0, 1, 5), (.17, .265, .285, .275, .23, .15))]
    tube(path, (.05, .055, .05, .045, .035, .02), root_, body, n=6, bevel=0, tone=(.56, 1.1))
for q in (-1, 1):
    ball((q * .120, .300, .425), .068, GLOW, body, 9, mat="glow", tone=(1, 1), jitter=0)
    ball((q * .110, .356, .420), .025, VOID, body, 6, tone=(1, 1), jitter=0)
    leaf((q * .03, .340, .475), (q * .20, .300, .505), (0, 1, .3), .045, BARK_DARK, body, bow=.012, thick=.02)
for q in (-1, 1):
    s = "r" if q > 0 else "l"
    limb = lambda a, b, name, t0=.38, t1=.62: (lambda p: mix({a: 1}, {b: 1}, ramp((p - name[0]).dot((name[1] - name[0]).normalized()) / (name[1] - name[0]).length, t0, t1)))
    H, K, A = m_(HIP, q), m_(KNEE, q), m_(ANKLE, q)
    tube([H + Z * .05, H.lerp(K, .5) + V((q * .02, .02, .01)), K], (.085, .085, .072), root_, only(f"thigh_{s}"), n=7, bevel=0, tone=(.6, 1.12))
    tube([K, K.lerp(A, .5), A], (.074, .066, .070), root_, only(f"shin_{s}"), n=7, bevel=0, tone=(.6, 1.12))
    foot = only(f"foot_{s}")
    ball(A + V((0, .01, -.005)), .085, root_, foot, 7)
    for turn_, long in ((-.55, .19), (0, .23), (.55, .19), (pi, .13)):
        o = V((sin(turn_), cos(turn_), 0))
        tube([A + o * .04 - Z * .01, A + o * long * .6 - Z * .035, A + o * long - Z * .062], (.052, .040, .008), root_, foot, n=6, bevel=0, tone=(.6, 1.12))
    S_, E_, W_ = m_(SHO, q), m_(ELB, q), m_(HAND, q)
    tube([S_ - X * q * .16, S_, S_.lerp(E_, .5), E_], (.045, .055, .050, .048), root_, only(f"upper_{s}"), n=7, bevel=0, tone=(.6, 1.12))
    fore = only(f"fore_{s}")
    tube([E_, E_.lerp(W_, .55), W_], (.050, .052, .042), root_, fore, n=7, bevel=0, tone=(.6, 1.12))
    thorn(E_ - Y * .02, V((q * .7, -.8, .2)), .10, fore)
    for k in range(3):
        d = V((q * (.02 - .03 * k), .06, .055 - .05 * k)) if q < 0 else V((.055 * cos(k * 2.1), .02, .055 * sin(k * 2.1)))
        tube([W_, W_ + d, W_ + d * 1.5 + Y * .03], (.026, .023, .006), root_, fore, n=5, bevel=0, tone=(.6, 1.1))
mallet = only("mallet")
end = HAND + GRIP * .60
tube([HAND - GRIP * .16, HAND + GRIP * .2, end], (.030, .027, .032), worn(BARK_LIT), mallet, n=7, bevel=0, tone=(.6, 1.14))
u = GRIP.cross(Z).normalized()
over = GRIP.cross(u).normalized()
lathe(end - over * .20, over, ((0, .115), (.02, .135), (.20, .125), (.38, .135), (.40, .115)), worn(BARK), mallet, 10, tone=(.6, 1.16))
for e in (-1, 1):
    lathe(end + over * .200 * e, over * e, ((0, .118), (.008, .112)), WOOD_LIT, mallet, 10)
    lathe(end + over * .207 * e, over * e, ((0, .070), (.004, .066)), RING, mallet, 10)
    band(end + over * .125 * e, over, .125, .148, .020, BRONZE_LIT, mallet, 10, bevel=0)

# ---- poses ---------------------------------------------------------------------------------------------------------------------------------
LEG = {s: Chain(m_(HIP, q), m_(KNEE, q), m_(ANKLE, q), m_(V((.3, 1, .1)), q)) for s, q in (("r", 1), ("l", -1))}
ARM = {s: Chain(m_(SHO, q), m_(ELB, q), m_(HAND, q), m_(V((.9, -.5, -.6)), q)) for s, q in (("r", 1), ("l", -1))}
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0., swing=11., rock=0., lift=.045, bob=0., rfy=0., rfz=0., lfy=0., lfz=0., rhx=0., rhy=0., rhz=0., lhx=0., lhy=0., lhz=0., mp=0., my=0., mr=0.)
def solve(p):
    d = {"root": Matrix()}
    c = V((0, 0, .42))
    B = d["body"] = move((p["x"], p["y"], p["z"])) @ turn(c, -p["yaw"], "Z") @ turn(c, p["pitch"], "X") @ turn(c, p["roll"], "Y")
    d["bell"] = B @ move((0, 0, p["lift"])) @ turn(CROWN, p["swing"], "X") @ turn(CROWN, p["rock"], "Y")
    d["sprout"] = d["bell"] @ turn(CROWN + Z * .1, p["bob"], "X")
    inside = B.inverted()
    for s, q in (("r", 1), ("l", -1)):
        goal = m_(ANKLE, q) + V((0, p[f"{s}fy"], p[f"{s}fz"]))
        a, b, end_ = LEG[s].solve(inside @ goal)
        fault(f"foot_{s}", (end_ - inside @ goal).length)
        d[f"thigh_{s}"], d[f"shin_{s}"] = B @ a, B @ b
        d[f"foot_{s}"] = move(goal - m_(ANKLE, q)) @ turn(m_(ANKLE, q), min(0, -p[f"{s}fz"] * 160), "X")
        a, b, end_ = ARM[s].solve(m_(HAND, q) + V((p[f"{s}hx"] * q, p[f"{s}hy"], p[f"{s}hz"])))
        d[f"upper_{s}"], d[f"fore_{s}"] = B @ a, B @ b
        if q > 0:
            d["mallet"] = B @ move(end_ - HAND) @ turn(HAND, -p["my"], "Z") @ turn(HAND, p["mp"], "X") @ turn(HAND, p["mr"], "Y")
    return d
make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)
def trot(n_, step=.13, high=.10):
    def f_(f):
        a = 2 * pi * f / n_
        return {"rfy": step * cos(a), "rfz": high * max(0, -sin(a)), "lfy": -step * cos(a), "lfz": high * max(0, sin(a)), "z": .030 * cos(2 * a) - .02, "roll": 7 * sin(a), "rock": -9 * sin(a - .9), "swing": 5 * sin(2 * a), "yaw": 5 * cos(a), "bob": 12 * sin(2 * a + 1), "rhy": .05 * cos(a), "lhy": -.06 * cos(a)}
    return f_
calm = lambda f: {"z": .012 * sin(2 * pi * f / 50), "rock": 4 * sin(2 * pi * f / 50), "swing": 2 * sin(4 * pi * f / 50), "bob": 7 * sin(4 * pi * f / 50 + 1), "roll": 1.5 * sin(2 * pi * f / 50 + .8), "mp": 3 * sin(2 * pi * f / 50), "lhz": .012 * sin(2 * pi * f / 50 + 2)}
BACK = dict(yaw=34., roll=9., pitch=5., z=-.02, rhx=.14, rhy=-.52, rhz=.34, my=118., mp=20., swing=8., rock=7., lhx=-.10, lhy=.16, lhz=.10)
HIT = dict(yaw=-14., roll=-5., pitch=-3., rhx=.10, rhy=.02, rhz=.22, my=-62., mp=12., swing=11., rock=-15., lhx=.05, lhy=-.05, lhz=.16)
OVER = dict(pitch=15., z=.02, yaw=14., rhx=-.10, rhy=-.12, rhz=.52, my=10., mp=74., swing=4., lhy=.12, lhz=.05, lfy=.07)
DOWN = dict(pitch=-20., z=-.09, y=.10, yaw=-6., rhx=-.22, rhy=.22, rhz=.02, my=-8., mp=-35., swing=17., lhy=-.10, lhz=.04, lfy=.12, rfy=-.06)
CLIPS = [
    make("Idle", (0, "line", {}), (50, "line", {}), also=calm),
    make("Move", (0, "line", dict(mp=14.)), (16, "line", {}), also=trot(16)),
    # The mallet goes a long way back, the eyes stay on whoever is coming; then it leans away from its own bell.
    make("Windup", (0, "line", {}), (12, "inout", dict(BACK, yaw=26.)), (24, "line", BACK), (33, "line", dict(BACK, yaw=40., my=128., roll=12.)), also=lambda f: {"rfz": .05 * abs(sin(f * .5)) * clamp((f - 10) / 4), "bob": 10 * sin(f * .8), "rhz": .012 * sin(f * 2.3) * clamp((f - 16) / 6)}),
    make("Strike", (0, "line", dict(BACK, yaw=40., my=128., roll=12.)), (3, "in", HIT), (8, "out", dict(HIT, rock=13., rhx=.26, my=-40.))),
    make("Recover", (0, "line", dict(HIT, rock=13., rhx=.26, my=-40.)), (6, "out", dict(rhx=.22, rhy=.06, rhz=-.12, mp=-24., yaw=-6., rock=0., roll=0., lhz=.02)), (26, "line", dict(yaw=0., rhz=-.18)), (34, "inout", BASE),
         also=lambda f: {"rock": 12 * cos(f * .75) * math.exp(-f * .07), "swing": 6 * sin(f * .62) * math.exp(-f * .07), "x": .012 * sin(f * 3.3) * math.exp(-f * .12), "bob": 22 * sin(f * .9) * math.exp(-f * .06)}),
    make("Cut_Windup", (0, "line", {}), (9, "out", OVER), (17, "line", dict(OVER, pitch=19., mp=82., rhz=.56)), also=lambda f: {"rfz": .03 * abs(sin(f * .9)) * clamp((f - 5) / 3)}),
    make("Cut", (0, "line", dict(OVER, pitch=19., mp=82., rhz=.56)), (4, "in", DOWN), (6, "out", dict(DOWN, z=-.07))),
    make("Cut_Recover", (0, "line", dict(DOWN, z=-.07)), (4, "out", dict(DOWN, pitch=-19.)), (15, "line", dict(DOWN, pitch=-17.)), (24, "inout", BASE), also=lambda f: {"rock": 7 * cos(f * .8) * math.exp(-f * .10), "swing": 6 * sin(f * .8) * math.exp(-f * .10)}),
    make("Stagger", (0, "line", {}), (2, "out", dict(y=-.06, pitch=13., rock=14., swing=9., rhy=-.10, lhy=.12)), (6, "inout", dict(pitch=-4., rock=-8., swing=-4.)), (12, "spring", BASE)),
    # Thrown on its heels, the bell comes down over its eyes.
    make("Stagger_Heavy", (0, "line", {}), (3, "out", dict(y=-.14, z=.05, pitch=30., roll=10., rock=20., swing=16., lift=.10, rhy=-.2, rhz=.2, lhz=.24, rfy=.08, rfz=.10)), (9, "in", dict(y=-.12, z=-.10, pitch=-8., roll=-4., rock=-10., swing=0., lift=-.12, rfz=0., rhz=-.1, lhz=0.)), (18, "line", dict(lift=-.10)), (24, "inout", BASE)),
    make("Parried", (0, "line", dict(DOWN, z=-.07)), (4, "out", dict(BASE, y=-.16, pitch=34., roll=12., rock=24., swing=18., rhx=.2, rhy=-.4, rhz=.5, my=70., mp=60., lhz=.3, rfy=.1, rfz=.08)), (11, "in", dict(y=-.14, z=-.14, pitch=-10., roll=-3., rock=0., swing=0., lift=-.13, rhx=.1, rhy=0., rhz=-.22, my=20., mp=-20., lhz=-.05, rfz=0.)), (38, "line", dict(lift=-.12)), (48, "inout", BASE),
         also=lambda f: {"rock": 7 * sin(f * .5) * clamp((f - 11) / 4) * clamp((42 - f) / 5), "roll": 3 * sin(f * .5 + 1) * clamp((f - 11) / 4) * clamp((42 - f) / 5)}),
    # The roots let go, and only a bell is left, rolling on its side.
    make("Death", (0, "line", {}), (4, "out", dict(z=.10, pitch=22., lift=.16, rock=18., rhy=-.3, rhz=.35, lhz=.35)), (12, "in", dict(z=-.24, pitch=-6., lift=-.10, rock=-10., rhx=.12, rhy=.1, rhz=-.34, lhy=.05, lhz=-.30, mp=-30.)), (15, "out", dict(lift=-.06)), (26, "inout", dict(roll=20., rock=26., lift=-.10, z=-.27)), (50, "line", dict(rock=22.))),
]
imp, _ = finish(ROOT, "Tollbell", rig, "TollbellBody", actions=CLIPS, strength=1.7)
print("SIZE", [[round(f(v.co[i] for v in imp.data.vertices), 3) for f in (min, max)] for i in range(3)])
if PREVIEW:
    view = Preview(rig, (imp,), (640, 640), line=.005)
    forest_ground()
    def look(name, clip_, frame, yaw, scale=1.9, focus=(0, .1, .62), lift=.35):
        view.pose(clip_, frame)
        view.shot(name, yaw, focus, scale, lift)
    look("a_front", "Idle", 3, 8, lift=.12)
    look("a_34", "Idle", 1, 40)
    look("a_side", "Idle", 1, 90, lift=.15)
    look("a_back", "Idle", 1, 205)
    look("a_game", "Idle", 2, 180, 5, (0, 0, .6), .55)
    for k, (c, f) in enumerate((("Move", 3), ("Move", 7), ("Windup", 24), ("Strike", 4), ("Recover", 10), ("Cut_Windup", 14), ("Cut", 5), ("Stagger_Heavy", 4), ("Parried", 22), ("Death", 50))):
        look(f"c_{k:02}{c}", c, f, 40, 2.5, (0, 0, .7), .4)
lowest(rig, imp, CLIPS[:-1], -.12)
reopened(ROOT, "Tollbell", ("root", "bell", "mallet", "foot_l"), ("Idle", "Move", "Windup", "Strike", "Recover", "Cut_Windup", "Cut", "Cut_Recover", "Stagger", "Stagger_Heavy", "Parried", "Death"))
