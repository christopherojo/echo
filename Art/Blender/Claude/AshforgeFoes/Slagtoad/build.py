"""Claude's Slagtoad: a crucible that got up and walked. No drawing exists; it wears the Cinderfin's slag plates and copper.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
The lower half is the pot, full of metal; the upper half is a lid with eyes. It sinks on its haunches, throws the lid open and
lobs a ladleful. The bone "muzzle" is over the open mouth. Waist-high, 1.3 m across.
Writes Slagtoad.fbx, Slagtoad_Animations.fbx, Slagtoad.materials.json and Slagtoad.blend.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1])]
from forgekit import *

ROOT = Path(__file__).resolve().parent
start("ST", HEAT, 58)
MID, HINGE = V((0, 0, .42)), V((0, -.44, .60))
LEGS = {}
for n, h, k, s in (("f", (.38, .26, .36), (.60, .30, .42), (.60, .46, .085)), ("b", (.40, -.24, .38), (.74, -.02, .52), (.68, -.34, .085))):
    for side, q in (("r", 1), ("l", -1)):
        LEGS[n + side] = tuple(V((q * v[0], v[1], v[2])) for v in (h, k, s))
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("body", MID, MID + Y * .3, "root"), ("lid", HINGE, HINGE + Y * .4, "body"), ("flue", (0, -.26, .84), (0, -.32, 1.06), "lid"),
         ("muzzle", (0, .18, .86), (0, .30, .92), "body")]
for n, (h, k, s) in LEGS.items():
    bones += [(f"leg_{n}_a", h, k, "body"), (f"leg_{n}_b", k, s, f"leg_{n}_a"), (f"leg_{n}_c", s, s - Z * .08, f"leg_{n}_b")]
rig = skeleton(bones)
pot, lid, flue = only("body"), only("lid"), only("flue")
POT = ((.140, .24), (.165, .35), (.240, .455), (.345, .515), (.450, .530), (.540, .505), (.585, .480))
def side_of(profile, z, th, out=0., deep=1.05):
    a, b = next((a, b) for a, b in zip(profile, profile[1:]) if z <= b[0] or b is profile[-1])
    r = lerp(a[1], b[1], clamp((z - a[0]) / (b[0] - a[0])))
    slope = (b[1] - a[1]) / (b[0] - a[0])
    s, c = sin(radians(th)), cos(radians(th))
    n = V((s, c, -slope)).normalized()
    return V((s * r, c * r * deep, z)) + n * out, n
crust = worn(BASALT * .92, 7, .4)
def scorched(p):
    """Hotter toward the lip."""
    return crust(p).lerp(EMBER, .55 * clamp((p.z - .43) / .16) ** 2)

# ---- the pot ---------------------------------------------------------------------------------------------------------------
n_ = 22
rings([[side_of(POT, z, 360 * k / n_)[0] * 1. for k in range(n_)][::-1] for z, _ in POT] + [[side_of(POT, .585, 360 * k / n_, -.05)[0] for k in range(n_)][::-1], [side_of(POT, .53, 360 * k / n_, -.075)[0] for k in range(n_)][::-1]],
      scorched, pot, bevel=0, tone=(.60, 1.12), jitter=.05)
rings([[V((sin(a) * r, cos(a) * r * 1.05, z)) for a in [2 * pi * k / 18 for k in range(18)]] for z, r in ((.545, .445), (.558, .30), (.570, .12))], GLOW, pot, mat="glow", tone=(1, 1), jitter=0, bevel=0)
for x, y, r in ((.16, .12, .055), (-.12, .22, .042), (-.20, -.06, .060), (.06, -.18, .045), (.25, -.10, .030)):
    ball((x, y, .560), r, HOT, pot, 8, tone=(.9, 1.1))
# Two copper hoops and their rivets, a lip, cracks with the heat behind them.
for z, high, out in ((.300, .026, .016), (.560, .030, .022)):
    rings([[side_of(POT, z + dz, 360 * k / 26, d)[0] for dz, d in ((-high, -.01), (-high, out), (high, out), (high, -.01))] for k in range(26)], worn(COPPER, 8), pot, closed=True, bevel=0, tone=(.6, 1.2))
    for k in range(13):
        p, n = side_of(POT, z, 360 * (k + .5) / 13, out)
        stud(p, n, .018, COPPER_LIT, pot)
random.seed(4)
for th in range(12, 360, 40):
    p, path = th + random.uniform(-9, 9), []
    for z in (.18, .22, .255, .335, .385, .43, .475, .515):
        p += random.uniform(-7, 7)
        if .262 < z < .338:
            continue
        path.append(side_of(POT, z, p, .001)[0])
    for part in (path[:3], path[3:]):
        if len(part) > 2:
            tube(part, [.003] + [.0125] * (len(part) - 2) + [.003], GLOW, pot, n=4, bevel=0, mat="glow", tone=(1, 1), jitter=0)
# Slag that ran over the lip and froze.
for th, long in ((38, .20), (52, .11), (-44, .16), (-31, .09), (118, .14), (-128, .18), (171, .12)):
    path = [side_of(POT, .60 - long * t, th + 3 * sin(t * 4), .030 - .012 * t)[0] for t in steps(0, 1, 5)]
    tube(path, [.034, .036, .031, .027, .031, .010], lambda p: FLAME.lerp(BASALT, clamp((.60 - p.z) * 7.)), pot, n=7, bevel=0, tone=(.7, 1.12))

# ---- the lid, a broad flat head -------------------------------------------------------------------------------------------------
DOME = ((.605, .525), (.660, .520), (.730, .455), (.790, .335), (.830, .180), (.842, .060))
rings([[side_of(DOME, .630, 360 * k / n_, -.05)[0] for k in range(n_)], [side_of(DOME, .605, 360 * k / n_, -.03)[0] for k in range(n_)]] + [[side_of(DOME, z, 360 * k / n_)[0] + Y * .045 * max(0, cos(2 * pi * k / n_)) * (1 if z < .7 else .3) for k in range(n_)] for z, _ in DOME],
      crust, lid, bevel=0, tone=(.58, 1.14), jitter=.05)
rings([[side_of(DOME, .650, 360 * k / 18, -.09)[0] for k in range(18)], [side_of(DOME, .700, 360 * k / 18, -.16)[0] for k in range(18)]], FLAME, lid, bevel=0, tone=(.8, 1.1))
# A copper lip that curls into a wide sour mouth.
rings([[side_of(DOME, .625 + .020 * (abs(sin(radians(th))) ** 3) - .012 * cos(radians(th)) + dz, th, d)[0] + Y * .045 * max(0, cos(radians(th))) for dz, d in ((-.026, -.012), (-.030, .018), (.020, .024), (.026, -.006))] for th in [360 * k / 30 for k in range(30)]], worn(COPPER, 8), lid, closed=True, bevel=0, tone=(.6, 1.2))
# Slag plates over the crown, pointing back.
for row, (y, count, reach, size) in enumerate(((.10, 3, .26, .20), (-.02, 4, .40, .21), (-.14, 5, .60, .22), (-.27, 5, .62, .21), (-.39, 4, .44, .19))):
    for j in range(count):
        x = reach * ((j + .5) / count - .5) * 2 * .78
        r = min(.50, math.hypot(x, y / 1.05))
        z = next((lerp(a[0], b[0], (a[1] - r) / (a[1] - b[1])) for a, b in zip(DOME[1:], DOME[2:]) if r >= b[1]), .842)
        n = V((x * 1.2, y * 1.1, .55)).normalized()
        if abs(x) < .09 and y < -.10 and y > -.36:
            continue
        scale(V((x, y, z)) + n * .008, (x * .5, -1, -.25 if y < -.2 else .12), n, size * random.uniform(.9, 1.1), .19, lid, (BASALT if (row + j) % 3 else CINDER) * random.uniform(.85, 1.05), lift=.42)
# Warts of slag, some of them still hot.
for th, z, r in ((62, .69, .030), (74, .665, .020), (-58, .70, .026), (-80, .67, .034), (28, .69, .018), (-20, .70, .020), (128, .68, .030), (-140, .67, .026)):
    p, n = side_of(DOME, z, th, .006)
    if th % 4 == 0:
        ball(p, r, GLOW, lid, 7, mat="glow", tone=(1, 1), jitter=0)
    else:
        ball(p, r, CINDER, lid, 7)
# Eyes like portholes: a copper ring, a slit of fire, a heavy lid.
for s in (-1, 1):
    c, look_ = V((s * .270, .205, .790)), V((s * .42, .80, .28)).normalized()
    ball(c, .118, crust, lid, 12, tone=(.6, 1.14))
    d, u, w = frame_of(look_)
    lathe(c + look_ * .070, look_, ((0, .098), (.034, .092), (.040, .070)), worn(COPPER, 9), lid, 14, tone=(.6, 1.2))
    lathe(c + look_ * .098, look_, ((0, .066), (.022, .046)), GLOW, lid, 12, mat="glow", tone=(1, 1), jitter=0)
    up = (Z - look_ * look_.z).normalized()
    across = look_.cross(up)
    f = c + look_ * .118
    hull([f + up * a * .044 + across * b * .012 + look_ * e for a in (-1, 1) for b in (-1, 1) for e in (-.01, .008)] + [f + across * b * .019 + look_ * .010 for b in (-1, 1)], SOOT * .5, lid, bevel=0)
    # The brow slopes down toward the middle.
    hull([c + look_ * a + up * b + across * e for a, b, e in ((.120, .066 - .020 * s, -.100), (.120, .066 + .020 * s, .100), (.128, .034 - .024 * s, -.084), (.128, .034 + .024 * s, .084), (.0, .125, -.085), (.0, .125, .085), (-.07, .100, 0), (.02, .050, -.115), (.02, .050, .115))], CINDER, lid, **rocky)
# A flue on its back, a little crooked.
F0, F1 = V((0, -.24, .82)), V((.02, -.33, 1.06))
fd = (F1 - F0).normalized()
lathe(F0 - fd * .04, fd, ((0, .085), (.05, .078), (.17, .066), (.27, .070)), worn(IRON, 9), flue, 12, tone=(.58, 1.18))
lathe(F0 + fd * .215, fd, ((0, .072), (.004, .090), (.045, .092), (.050, .058)), worn(COPPER, 9), flue, 12, tone=(.6, 1.2))
lathe(F0 + fd * .245, fd, ((0, .050), (.024, .046)), EMBER, flue, 10)
band(F0 + fd * .035, fd, .06, .098, .018, COPPER, flue, 12, bevel=.003)
for k in range(6):
    a = 2 * pi * k / 6
    _, u, w = frame_of(fd)
    stud(F0 + fd * .035 + (u * cos(a) + w * sin(a)) * .098, u * cos(a) + w * sin(a), .012, COPPER_LIT, flue)

# ---- legs ------------------------------------------------------------------------------------------------------------------------
for n, (h, k, s) in LEGS.items():
    a, b, c = (only(f"leg_{n}_{j}") for j in "abc")
    q, front = (1 if h.x > 0 else -1), n[0] == "f"
    fat = .105 if front else .150
    limb = lambda p: EMBER.lerp(HOT, clamp(.4 + noise.noise(V(p) * 9)))
    tube([h - X * q * .05, h.lerp(k, .5), k], (fat * .9, fat * .96, fat * .70), limb, a, n=9, bevel=0)
    tube([k, k.lerp(s, .45), s], (fat * .70, fat * .66, fat * .50), limb, b, n=9, bevel=0)
    for bone, p0, p1, r0, r1, rows in ((a, h, k, fat, fat * .82, 3), (b, k, s, fat * .84, fat * .56, 3)):
        d, u, w = frame_of(p1 - p0)
        for i in range(rows):
            t = (i + .30) / rows
            r = lerp(r0, r1, t)
            for j in range(6):
                o = u * cos(j * pi / 3 + i * .52) + w * sin(j * pi / 3 + i * .52)
                scale(p0.lerp(p1, t) + o * r * .90, d, o, (p1 - p0).length / rows * 1.55, r * 1.34, bone, (BASALT if (i + j) % 3 else CINDER) * random.uniform(.8, 1.04), lift=.30)
    scale(k + Z * fat * .5, (q * .5, .4 if front else .6, .25), (q * .3, .1, 1), fat * 2.1, fat * 1.8, a, CINDER, lift=.35)
    hull([s + V((q * x, y, z)) for x, y, z in ((-.06, -.06, .03), (.06, -.06, .03), (.07, .05, .02), (-.07, .05, .02), (-.075, -.07, -.075), (.075, -.07, -.075), (.085, .09, -.075), (-.085, .09, -.075))], crust, c, **rocky)
    for toe in (-40, 0, 40):
        d = V((q * sin(radians(toe + 14)), cos(radians(toe + 14)), 0))
        base = s + d * .055 - Z * .048
        tube([base, base + d * .065 + Z * .014, base + d * .125 - Z * .002], (.040, .036, .030), crust, c, n=6, bevel=0, tone=(.62, 1.1))
        ball(base + d * .135 - Z * .004, .034, CINDER, c, 7)
        claw(base + d * .150 + Z * .004, d, .050, .018, c)

# ---- poses --------------------------------------------------------------------------------------------------------------------------
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0., open=0., ltip=0., pipe=0., proll=0., **{k + n: 0. for n in LEGS for k in ("fwd_", "up_", "out_", "paw_", "air_")})
POLE = lambda h, k, s: ((k - h) - (s - h).normalized() * (k - h).dot((s - h).normalized())).normalized()
CHAINS = {n: Chain(h, k, s, POLE(h, k, s)) for n, (h, k, s) in LEGS.items()}
def solve(p):
    d = {"root": Matrix()}
    d["body"] = B = move((p["x"], p["y"], p["z"])) @ turn(MID, -p["yaw"], "Z") @ turn(MID, p["pitch"], "X") @ turn(MID, p["roll"], "Y")
    d["muzzle"] = B
    d["lid"] = B @ turn(HINGE, p["open"], "X") @ turn(HINGE, p["ltip"], "Y")
    d["flue"] = d["lid"] @ turn(F0, -p["pipe"], "X") @ turn(F0, p["proll"], "Y")
    for n, (h, k, s) in LEGS.items():
        q = 1 if h.x > 0 else -1
        stood = s + V((q * p["out_" + n], p["fwd_" + n], p["up_" + n]))
        goal = B.inverted() @ stood.lerp(B @ stood, p["air_" + n])
        a, b, ankle = CHAINS[n].solve(goal)
        if p["air_" + n] == 0 and p["up_" + n] == 0:
            fault("foot off its mark", (ankle - goal).length)
        d[f"leg_{n}_a"], d[f"leg_{n}_b"] = B @ a, B @ b
        level = (B.to_3x3().to_quaternion().slerp(Matrix.Identity(3).to_quaternion(), 1 - p["air_" + n])).to_matrix().to_4x4()
        d[f"leg_{n}_c"] = move(B @ ankle) @ level @ Matrix.Rotation(radians(-p["paw_" + n]), 4, "X") @ move(-s)
    return d
every = lambda k, v, legs=LEGS: {k + n: v for n in legs}
FORE, HIND, RIGHT, LEFT = ("fr", "fl"), ("br", "bl"), ("fr", "br"), ("fl", "bl")
make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)
def breathe(f):
    a = 2 * pi * f / 60
    pop = lambda at_, n: sin(pi * (f - at_) / n) ** 2 if at_ <= f <= at_ + n else 0
    return {"z": -.018 + .016 * cos(a), "open": 3 + 3 * sin(a - .6) + 11 * pop(20, 7) + 6 * pop(28, 6), "pipe": 5 * sin(a) + 12 * pop(21, 9), "proll": 4 * cos(a), "roll": 1.2 * sin(a), "ltip": 1.2 * cos(a)}
def waddle(f):
    out = {}
    for n in LEGS:
        t = (f + (0 if n in ("fr", "bl") else 12)) % 24
        u = max(0, (t - 13) / 11)
        out["fwd_" + n] = .30 * (.5 - t / 13) if t <= 13 else .30 * (EASE["inout"](u) - .5)
        out["up_" + n], out["paw_" + n] = .085 * sin(pi * u), 22 * sin(pi * min(1, u * 1.4)) * (u < .71)
    a = 2 * pi * f / 24
    return {**out, "z": .016 * cos(2 * a), "roll": 5.5 * sin(a), "yaw": 5 * cos(a), "x": .028 * sin(a), "open": 4 + 4 * cos(2 * a + .6), "proll": -9 * sin(a - .5), "pipe": 5 * sin(2 * a)}
SUNK = dict(z=-.135, y=-.09, pitch=14., open=16., **every("out_", .05), pipe=-8.)
GAPING = dict(SUNK, z=-.175, open=42., pitch=17.)
CLIPS = [
    make("Idle", (0, "line", {}), (60, "line", {}), also=breathe),
    make("Move", (0, "line", {}), (24, "line", {}), also=waddle),
    # Sinks onto its haunches while the metal comes to the boil, the lid rattling, and gapes: from then on the shot can come any moment.
    make("Aim", (0, "line", {}), (7, "out", dict(z=-.07, pitch=-4., open=2.)), (15, "inout", dict(SUNK, open=8.)), (20, "out", dict(open=46.)), (30, "line", GAPING), also=lambda f: {"open": 6 * abs(sin(f * 1.5)) * clamp((f - 7) / 8), "ltip": 4 * sin(f * 1.9) * clamp((f - 7) / 8), "pipe": 8 * sin(f * 1.1) * clamp((f - 5) / 9), "x": .007 * sin(f * 2.7) * clamp((f - 10) / 12)}),
    make("Fire", (0, "line", GAPING), (2, "out", dict(z=.10, y=.07, pitch=-11., open=78., pipe=30., **every("up_", .04, FORE))), (6, "inout", dict(z=.02, y=.02, pitch=-7., open=62., **every("up_", 0.))), (10, "in", dict(z=-.09, pitch=3., open=4., pipe=-14.)), (12, "out", dict(open=15., z=-.10)), (15, "in", dict(open=0.)), (24, "inout", BASE)),
    make("Stagger", (0, "line", {}), (2, "out", dict(y=-.07, z=-.03, pitch=9., open=24., ltip=8., pipe=20.)), (6, "inout", dict(y=-.02, z=-.05, pitch=-3., open=2., pipe=-12.)), (12, "spring", BASE)),
    # Rocked back on its hind legs, the metal slopping about.
    make("Stagger_Heavy", (0, "line", {}), (4, "out", dict(y=-.15, z=.07, pitch=27., roll=9., open=46., ltip=-14., pipe=34., **every("air_", 1., FORE), **every("up_", .05, FORE), **every("paw_", 30., FORE))), (9, "inout", dict(pitch=30., roll=-6., open=20.)), (13, "in", dict(BASE, y=-.05, z=-.15, pitch=-5., open=34., ltip=10., **every("out_", .06))), (15, "in", dict(open=0.)), (22, "spring", BASE)),
    # Its legs fold, the lid flies open and stays there: the pot runs out.
    make("Death", (0, "line", {}), (4, "out", dict(z=.10, y=-.06, pitch=12., open=84., ltip=10., pipe=30., **every("up_", .03))), (10, "in", dict(z=-.135, y=.0, pitch=-13., roll=10., open=52., **every("up_", 0.), **every("out_", .16))), (13, "out", dict(z=-.10, open=74.)), (17, "in", dict(z=-.140, pitch=-16., open=60., roll=12., pipe=-10.)), (50, "line", dict(z=-.150, open=66., **every("out_", .18)))),
]
beast, _ = finish(ROOT, "Slagtoad", rig, "SlagtoadBody", actions=CLIPS, strength=2.4)
span = beast.data.vertices
print("SIZE x", [round(f(v.co.x for v in span), 3) for f in (min, max)], "y", [round(f(v.co.y for v in span), 3) for f in (min, max)], "z", [round(f(v.co.z for v in span), 3) for f in (min, max)])
if PREVIEW:
    view = Preview(rig, (beast,), (640, 520), line=.004)
    snow_ground("b89a92")
    def look(name, clip_, frame, yaw, scale=2.2, focus=(0, 0, .48), lift=.35):
        view.pose(clip_, frame)
        view.shot(name, yaw, focus, scale, lift)
    look("a_front", "Idle", 1, 14)
    look("a_34", "Idle", 1, 45)
    look("a_side", "Idle", 1, 90, lift=.15)
    look("a_back", "Idle", 1, 205)
    look("a_open", "Fire", 3, 35, lift=.6)
    look("a_game", "Idle", 1, 30, 4.4, (0, 0, .4), 1.2)
    for k, (c, f) in enumerate((("Move", 1), ("Move", 6), ("Move", 13), ("Aim", 8), ("Aim", 23), ("Aim", 31), ("Fire", 7), ("Fire", 11), ("Stagger", 3), ("Stagger_Heavy", 6), ("Death", 5), ("Death", 11), ("Death", 50))):
        look(f"c_{k:02}{c}", c, f, 50, 2.6)
lowest(rig, beast, CLIPS, -.14)
reopened(ROOT, "Slagtoad", ("root", "lid", "muzzle", "flue"), ("Idle", "Move", "Aim", "Fire", "Stagger", "Stagger_Heavy", "Death"))
