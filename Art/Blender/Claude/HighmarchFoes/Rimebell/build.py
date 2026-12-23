"""Claude's Rimebell: a growth of the network frozen into Highmarch's snow, with its own skeleton and clips.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Dark roots in a mound of snow, a crown of blue ice plates, a stalk jointed in gold, and a pale bell of six petals that
opens on a violet heart and three shards of ice. Its colours are those of docs/splashart/15-highmarch-tangle.png.
Writes Rimebell.fbx, Rimebell_Animations.fbx, Rimebell.materials.json, Rimebell.blend and RimeShard.fbx (one shard, for the game
to throw). The bone "roots" stays put while the rest turns to its target; "muzzle" is before the open bell.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[k]) for k in (1, 2)]
from foekit import *

ROOT = Path(__file__).resolve().parent
start("RB", "c8a2ff", 33)
SINEW, DARK, SNOW = lin("5a3b35"), lin("2e2022"), lin("f6faff")
ICE, DEEP, PALE, FROST = lin("6fb1e6"), lin("3f78bd"), lin("eef6ff"), lin("cfe6fa")
BELL, LILAC, GOLD, BRONZE, BRIGHT = lin("f1ece8"), lin("a98ce0"), lin("c79c50"), lin("80592f"), lin("f1d48c")
metal = dict(tone=(.66, 1.10), edge=.18, jitter=.04)
bark = lambda p: SINEW * (1 + .75 * noise.noise(V((p.x * 14, p.y * 14, p.z * 7))))
worn = lambda tint, size=14: (lambda p: tint * (1 + .35 * noise.noise(p * size)))

# ---- skeleton -------------------------------------------------------------------------------------------------------
FOOT, KNEE, NAPE = V((0, -.02, .12)), V((0, -.10, .68)), V((0, -.02, 1.14))
C = V((0, .10, 1.24))                                    # the collar; at rest the bell points straight ahead
SHARDS = {n: C + V((x, .20, z)) for n, x, z in (("l", -.045, -.018), ("m", 0, .042), ("r", .045, -.018))}
around = lambda a: V((cos(a), 0, sin(a)))
PETALS = [pi / 2 + 2 * pi * k / 6 for k in range(6)]
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("roots", (0, 0, .02), (0, -.2, .02), "root"),
         ("stalk_1", FOOT, KNEE, "root"), ("stalk_2", KNEE, NAPE, "stalk_1"), ("bell", NAPE, C, "stalk_2"), ("heart", C, C + Y * .12, "bell"),
         ("muzzle", C + Y * .46, C + Y * .56, "bell")]
bones += [(f"petal_{k}", C + Y * .03 + around(a) * .105, C + Y * .25 + around(a) * .18, "bell") for k, a in enumerate(PETALS)]
bones += [(f"shard_{n}", v, v + Y * .15, "bell") for n, v in SHARDS.items()]
rig = skeleton(bones)
still, bell, heart = only("roots"), only("bell"), only("heart")
stem = lambda p: mix(mix({"stalk_1": 1}, {"stalk_2": 1}, ramp(p.z, .60, .78)), {"bell": 1}, ramp(p.z + p.y * .5, 1.08, 1.20))

# ---- the mound, the roots and the crown of ice, none of which move ------------------------------------------------------------
def heap(radius, high, seed, n=16):
    out = []
    for q, h in ((1., -.03), (.94, .16), (.74, .52), (.46, .84), (.16, 1.)):
        out.append([V((cos(a) * radius * q * (1 + .16 * sin(a * 3 + seed) * q + .07 * sin(a * 5 + seed * 2)), sin(a) * radius * q * (1 + .14 * cos(a * 2 + seed) * q), high * h * (1 + .15 * sin(a * 2 + seed)))) for a in [2 * pi * k / n for k in range(n)]])
    return out
rings(heap(.72, .25, 1.3), lambda p: SNOW * (.97 + .08 * noise.noise(p * 5)), still, bevel=0, tone=(.80, 1.02), jitter=.012)
for k in range(10):
    # Roots push out through the crust, wander over it and dive back in.
    a = 2 * pi * k / 10 + random.uniform(-.22, .22)
    o, t = V((cos(a), sin(a), 0)), V((-sin(a), cos(a), 0))
    long, high, bow, late = random.uniform(.52, .92), random.uniform(.015, .075), random.uniform(.05, .13) * random.choice((-1, 1)), random.uniform(0, 1)
    crust = lambda q: .25 * max(0, 1 - (q / .72) ** 1.7)
    path, fat = [o * .05 + Z * .34, o * .11 + Z * .30], [.050, .052]
    for i, q in enumerate(steps(.20, long, 6)):
        path.append(o * q + t * bow * sin((q / long) * 5.2 + late) + Z * (crust(q) - .045 * min(1, i / 2) + high * (1 + .8 * sin(i * 1.9 + late * 4)) - .16 * max(0, (q / long - .72) / .28)))
        fat.append(lerp(.050, .012, i / 6) * (1.12 if i % 2 else .92))
    tube(path, fat, bark, still, n=6, rough=.12, bevel=0, tone=(.58, 1.15))
    if k % 3:
        # A rootlet off the side of it.
        c = path[4]
        tube([c, c + t * .07 * (1 if k % 2 else -1) + o * .06 + Z * .03, c + t * .15 * (1 if k % 2 else -1) + o * .10 - Z * .02, c + t * .19 * (1 if k % 2 else -1) + o * .16 - Z * .12], (.024, .021, .015, .004), bark, still, n=5, rough=.1, bevel=0, tone=(.58, 1.15))
    c = path[3 + k % 3] + Z * fat[3 + k % 3] * .55
    hull([c + V((cos(q) * r * 1.35, sin(q) * r, h)) for r, h in ((.066, -.012), (.050, .022), (.018, .034)) for q in [2 * pi * j / 8 for j in range(8)]], SNOW, still, bevel=0, tone=(.86, 1.02), jitter=.015)
def crystal(base, top, wide, deep, side, weight, n=6):
    """A plate of ice: flat, six-sided, with a slanted point, darkest at its foot."""
    base, top, side = V(base), V(top), V(side).normalized()
    d = (top - base).normalized()
    side = (side - d * side.dot(d)).normalized()
    face_ = d.cross(side)
    outline = lambda q, w: [base.lerp(top, q) + side * x * w * wide + face_ * y * deep * (.6 + .4 * w) for x, y in ((-1, 0), (-.62, 1), (.55, 1), (1, 0), (.62, -1), (-.55, -1))]
    slant = [p + d * (side.dot(p - base) / wide) * .10 * (top - base).length for p in outline(.80, .92)]
    def tint(p):
        q = max(0, min(1, (p - base).dot(d) / (top - base).length))
        near = abs((p - base).dot(side)) / wide
        return (DEEP.lerp(ICE, min(1, q * 1.7)).lerp(PALE, max(0, q - .55) * 1.7 + .28 * (near > .7)))
    hull(outline(0, .80) + outline(.35, 1.) + slant + [top + side * wide * .30], tint, weight, bevel=.006, tone=(.74, 1.12), edge=.38, jitter=.05)
for a, r, lean, high, wide in ((-92, .25, .30, .66, .125), (-128, .27, .36, .50, .110), (-54, .28, .36, .56, .108), (-165, .28, .38, .60, .112), (-18, .29, .40, .48, .105), (-110, .40, .44, .40, .085), (-72, .41, .44, .36, .085),
                               (150, .30, .40, .46, .100), (24, .30, .40, .55, .108), (118, .33, .42, .36, .090), (60, .34, .42, .32, .085), (-36, .43, .46, .32, .075), (170, .44, .46, .30, .075), (92, .44, .46, .24, .070)):
    a = radians(a + random.uniform(-4, 4))
    o = V((cos(a), sin(a), 0))
    crystal(o * r + Z * .02, o * (r + lean * high) + Z * (high + .10), wide, wide * .30, V((-sin(a), cos(a), random.uniform(-.12, .12))), still)

# ---- the stalk: a rope of roots with plates of ice and two gold joints ---------------------------------------------------------------
SPINE = [FOOT - Z * .06, V((0, -.045, .29)), V((0, -.085, .49)), KNEE, V((0, -.095, .85)), V((0, -.065, 1.01)), NAPE, C - Y * .045]
def along(t):
    t = max(0, min(.9999, t)) * (len(SPINE) - 1)
    i = int(t)
    return SPINE[i].lerp(SPINE[i + 1], t - i)
tube(SPINE, [.066, .060, .054, .050, .048, .048, .054, .062], DARK, stem, n=8, bevel=0)
for k in range(7):
    a0 = 2 * pi * k / 7
    path = []
    for t in steps(0, 1, 13):
        c, d = along(t), (along(t + .03) - along(t - .03)).normalized()
        u = d.cross(X).normalized()
        a = a0 + t * 5.2
        path.append(c + (X * cos(a) + u * sin(a)) * lerp(.066, .052, t))
    tube(path, [random.uniform(.021, .031) for _ in path], bark, stem, n=6, rough=.07, bevel=0, tone=(.58, 1.15))
for t, wide, long, turn_ in ((.20, .085, .15, .5), (.33, .080, .15, 2.7), (.55, .072, .14, .9), (.66, .070, .13, 2.3), (.80, .062, .12, 1.4)):
    # Ice plates grown on it like scales, their points standing off.
    c, d = along(t), (along(t + .05) - along(t - .05)).normalized()
    u = d.cross(X).normalized()
    o = (X * cos(turn_) + u * sin(turn_) * -1).normalized()
    side = d.cross(o).normalized()
    crystal(c + o * .062 - d * long * .35, c + o * .125 + d * long, wide * .72, .016, side, stem)
for c, d, r in ((KNEE, V((0, .02, 1)), .078), (V((0, -.058, 1.03)), V((0, .3, 1)), .070)):
    lathe(c, d, ((-.026, r * .78), (-.022, r), (-.006, r * 1.08), (.006, r * 1.08), (.022, r), (.026, r * .78)), worn(GOLD), only("stalk_1") if c is KNEE else stem, 12, **metal)
    for s in (-1, 1):
        stud(V(c) + X * s * r * 1.06, X * s, .020, BRIGHT, only("stalk_1") if c is KNEE else stem)

# ---- the bell --------------------------------------------------------------------------------------------------------------------------
# A toothed collar, like a clock wheel, and a throat behind it.
teeth = [2 * pi * j / 32 for j in range(32)]
rings([[C + around(t) * r_(j) + Y * y for j, t in enumerate(teeth)] for r_, y in ((lambda j: .100, -.022), (lambda j: .128 + (.020 if j % 4 < 2 else 0), -.018), (lambda j: .128 + (.020 if j % 4 < 2 else 0), .012), (lambda j: .100, .016))], worn(GOLD, 10), bell, bevel=0, smooth=False, **metal)
lathe(C, Y, ((-.080, .058), (-.060, .082), (-.026, .098), (.020, .106), (.045, .098)), worn(BRONZE, 10), bell, 14, caps=(True, False), **metal)
for a in PETALS:
    stud(C + around(a + pi / 6) * .114 + Y * .012, Y, .013, BRIGHT, bell)
lathe(C, Y, ((.010, .094), (.012, .040)), DARK, bell, 14, bevel=0)
BUD = ((0, .108), (.10, .150), (.24, .186), (.42, .194), (.60, .168), (.78, .112), (.92, .050), (1., .012))
LONG = .44
def petal(a, u, v, out=0.):
    """v along from the hinge, u across. At rest the six close into a bud."""
    (v0, r0), (v1, r1) = next((p, q) for p, q in zip(BUD, BUD[1:]) if v <= q[0])
    r = lerp(r0, r1, ramp(v, v0, v1))
    b = a + u * .62 * (1 if v < .5 else 1 - .35 * ramp(v, .5, 1.))
    slope = (r1 - r0) / ((v1 - v0) * LONG)
    n = (around(b) - Y * slope).normalized()
    # A soft keel down the middle, and edges that curl.
    p = C + Y * (.03 + v * LONG) + around(b) * (r + .012 * (1 - abs(u)) + .010 * abs(u) ** 3)
    return p + n * out, n
for k, a in enumerate(PETALS):
    on = only(f"petal_{k}")
    lift = .009 * (k % 2)
    vs = (0, .10, .24, .42, .60, .78, .90, 1.)
    grid = [[petal(a, u, v, lift) for u in steps(-1, 1, 6)] for v in vs]
    def tint(p, a=a):
        v = ramp(p.y, C.y + .03, C.y + .03 + LONG)
        return BELL.lerp(FROST, max(0, 1 - v * 2.4) * .8).lerp(ICE, max(0, v - .72) * 1.3) * (.98 + .10 * noise.noise(V((p.x * 8, p.y * 5, p.z * 8))))
    sheet(grid, tint, on, .009, False, tone=(.76, 1.05), jitter=.02)
    inner = [[(p - n * .0105, n) for p, n in (petal(a, u * .90, v, lift) for u in steps(-1, 1, 4))] for v in vs[:-1]]
    sheet(inner, lambda p: LILAC.lerp(BELL, max(0, min(1, ramp(p.y, C.y + .14, C.y + .42)))), on, .003, False, tone=(.86, 1.05), jitter=.02)
    # A gold vein with two branches, as on the keep's banners.
    tube([petal(a, 0, v, lift + .001)[0] for v in (.02, .2, .4, .6, .74)], (.007, .007, .006, .005, .002), GOLD, on, n=4, bevel=0, tone=(.8, 1.1))
    for s, v0 in ((1, .26), (-1, .40)):
        tube([petal(a, u * s, v, lift + .002)[0] for u, v in ((0, v0), (.38, v0 + .10), (.40, v0 + .24))], (.0055, .0055, .003), GOLD, on, n=4, bevel=0, tone=(.8, 1.1))
        stud(*petal(a, .40 * s, v0 + .26, lift), .009, BRIGHT, on, high=.5)
    # Hoarfrost along the tip.
    for u, v, long in ((-.35, .90, .040), (.30, .93, .034), (0, .985, .052)):
        p, n = petal(a, u, v, lift)
        tube([p - Y * .02, p + n * .012 + Y * long * .4, p + n * .020 + Y * long], (.009, .006, .001), PALE, on, n=4, bevel=0)
# The heart: a light in a cage of rootlets.
ball(C + Y * .075, .062, GLOW, heart, 9, mat="glow", tone=(1, 1), jitter=0)
for k in range(6):
    a = 2 * pi * k / 6 + .3
    tube([C + around(a) * .055 + Y * .012, C + around(a) * .078 + Y * .075, C + around(a) * .048 + Y * .135], (.012, .009, .005), DARK * 1.6, heart, n=5, bevel=0)
    ball(C + around(a) * .046 + Y * .142, .011, BRIGHT, heart, 6)

def shard(c, weight, long=.15, wide=.036, into=None):
    c = V(c)
    ring_ = lambda y, r, spin: [c + Y * y + around(q + spin) * r for q in [2 * pi * j / 5 for j in range(5)]]
    def tint(p):
        return ICE.lerp(PALE, max(0, min(1, ramp(p.y - c.y, -long * .6, long * .9))))
    hull([c - Y * long * .72] + ring_(-long * .30, wide, 0) + ring_(long * .10, wide * .86, .5) + [c + Y * long], tint, weight, into=into, bevel=.004, tone=(.80, 1.12), edge=.35, jitter=.06)
for n, c in SHARDS.items():
    shard(c, only(f"shard_{n}"))
drape = lambda c, r, h, weight: hull([V(c) + V((cos(a) * r * k, sin(a) * r * k * 1.3, h * j)) for k, j in ((1, -.4), (.85, .5), (.4, 1)) for a in [2 * pi * q / 9 + k for q in range(9)]], SNOW, weight, bevel=0, tone=(.86, 1.02), jitter=.015)
drape((0, .055, 1.352), .072, .034, bell)
drape((.01, -.072, 1.10), .048, .026, only("stalk_2"))

# ---- poses -----------------------------------------------------------------------------------------------------------------------------
BASE = dict(low=0., mid=0., side=0., twist=0., nod=0., roll=0.,             # the stalk's two bends (forward), sideways; the bell: down, tipped
            open=0., ripple=0., wave=0., heart=0., out=0., fan=0., drop=0., **{f"p{k}": 0. for k in range(6)})
def solve(p):
    d = {"root": Matrix(), "roots": Matrix()}
    d["stalk_1"] = move((0, 0, p["drop"])) @ turn(FOOT, -p["low"], "X") @ turn(FOOT, p["side"], "Y") @ turn(FOOT, -p["twist"], "Z")
    d["stalk_2"] = d["stalk_1"] @ turn(KNEE, -p["mid"], "X") @ turn(KNEE, p["side"] * .7, "Y") @ turn(KNEE, -p["twist"], "Z")
    d["bell"] = B = d["stalk_2"] @ turn(NAPE, -p["nod"], "X") @ turn(C, p["roll"], "Y")
    d["heart"], d["muzzle"] = B @ move(Y * p["heart"]), B
    for k, a in enumerate(PETALS):
        o, h = around(a), HEAD[f"petal_{k}"]
        wide = p["open"] + p[f"p{k}"] + p["ripple"] * sin(p["wave"] * 2 * pi + k * pi * .72)
        d[f"petal_{k}"] = B @ move(h) @ Matrix.Rotation(radians(wide), 4, Y.cross(o)) @ move(-h)
    for n, s in (("l", -1), ("m", 0), ("r", 1)):
        # Out through the mouth, each turned the way it will fly.
        d[f"shard_{n}"] = B @ move(Y * p["out"] + X * s * p["out"] * .55 + Z * (.0 if s else .02) * p["out"]) @ turn(SHARDS[n], -s * p["fan"], "Z")
    return d

make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)
REST_ = dict(low=5., mid=16., nod=34., open=3., wave=0., ripple=2.)
WIDE = dict(low=-15., mid=-26., nod=20., open=84., ripple=4., heart=.05, out=.24, fan=24., roll=0.)
def tremble(f0, f1, much):
    """It shakes harder and harder."""
    def add(f):
        k = max(0, min(1, ramp(f, f0, f1))) ** 1.5 * much
        return {"side": 1.1 * k * sin(f * 2.4), "roll": 3.5 * k * sin(f * 2.9), "nod": 1.6 * k * sin(f * 2.1 + 1), "open": 3 * k * sin(f * 2.6)}
    return add
sway = lambda f: {"side": 3.2 * sin(2 * pi * f / 90), "low": 1.4 * sin(4 * pi * f / 90 + 1), "mid": 2.2 * sin(4 * pi * f / 90), "nod": 4.5 * sin(4 * pi * f / 90 - .9), "roll": 5 * sin(2 * pi * f / 90 - .7), "twist": 3 * sin(2 * pi * f / 90 + .5), "heart": .006 * sin(4 * pi * f / 90),
                  "open": 2.5 * sin(4 * pi * f / 90 - 1.2)}
petals = lambda *v: {f"p{k}": x for k, x in enumerate(v)}
CLIPS = [
    make("Idle", (0, "line", REST_), (90, "line", dict(REST_, wave=1.)), also=sway),
    # It gathers downward, then rears back while the petals peel away one after another and the shards slide out and spread.
    make("Aim", (0, "line", REST_), (4, "out", dict(low=13., mid=30., nod=48., open=-2.)), (9, "inout", dict(low=-4., mid=0., nod=26., open=26., out=.05, heart=.02, **petals(34, 12, -6, -14, -6, 12))),
         (15, "out", dict(WIDE, low=-17., mid=-30., open=92., wave=.6, **petals(0, 0, 0, 0, 0, 0))), (20, "inout", dict(WIDE, wave=1.)), (27, "line", dict(WIDE, low=-18., mid=-29., wave=1.8)), also=tremble(14, 27, 1.)),
    # Whips forward; the shards are gone with the first frame; the petals stream back, then close slowly.
    make("Fire", (0, "line", dict(WIDE, out=.0, fan=0.)), (2, "out", dict(low=20., mid=34., nod=4., open=112., heart=.09)), (6, "inout", dict(low=25., mid=40., nod=22., open=78., heart=.03, ripple=14.)), (12, "inout", dict(low=2., mid=6., nod=26., open=66., wave=1.2, heart=.0)),
         (18, "inout", dict(low=9., mid=22., nod=40., open=44., ripple=8., wave=1.8)), (30, "inout", dict(REST_, wave=3.))),
    make("Stagger", (0, "line", REST_), (2, "out", dict(low=-12., mid=-14., side=7., nod=8., roll=16., open=24., ripple=12., wave=.3)), (6, "inout", dict(low=12., mid=24., side=-4., nod=44., roll=-8., open=8., wave=.8)), (12, "spring", dict(REST_, wave=1., side=0., roll=0.))),
    make("Stagger_Heavy", (0, "line", REST_), (3, "out", dict(low=-26., mid=-36., side=16., twist=12., nod=-14., roll=34., open=62., ripple=22., wave=.4)), (8, "inout", dict(low=20., mid=34., side=-10., twist=-6., nod=48., roll=-16., open=30., wave=1.)),
         (13, "inout", dict(low=-3., mid=8., side=4., twist=0., nod=26., roll=8., open=14., wave=1.5)), (20, "spring", dict(REST_, wave=2., side=0., roll=0.))),
    # Thrown back, the petals burst; the stalk gives way at its joints and lays the bell in the snow.
    make("Death", (0, "line", REST_), (4, "out", dict(low=-24., mid=-30., nod=-12., side=8., roll=20., open=104., ripple=10., wave=.4, heart=.07)), (9, "inout", dict(low=-10., mid=-6., nod=10., side=2., open=88., wave=.8, heart=.02)),
         (19, "in", dict(low=48., mid=62., nod=-88., side=10., roll=30., twist=8., open=44., ripple=16., wave=1.5)), (22, "out", dict(low=45., mid=58.)), (25, "in", dict(low=48., mid=62.)), (42, "inout", dict(open=28., ripple=14., wave=1.9, nod=-84., heart=-.03)), (48, "line", {})),
]
plant, _ = finish(ROOT, "Rimebell", rig, "RimebellBody", actions=CLIPS, strength=2.4)
span = plant.data.vertices
print("SIZE x", [round(f(v.co.x for v in span), 3) for f in (min, max)], "y", [round(f(v.co.y for v in span), 3) for f in (min, max)], "z", [round(f(v.co.z for v in span), 3) for f in (min, max)])

if PREVIEW:
    view = Preview(rig, (plant,), (640, 640))
    snow_ground()
    HIGH = 1.2
    view.pose("Idle", 1)
    for name, yaw, scale, lift in (("a_front34", 35, 2.1, .30), ("a_side", 90, 2.1, .15), ("a_front", 0, 2.1, .2), ("a_high", 40, 2.2, HIGH)):
        view.shot(name, yaw, (0, .05, .68), scale, lift)
    view.pose("Aim", 24)
    for name, yaw, scale, lift in (("b_front34", 35, 2.1, .30), ("b_side", 90, 2.1, .15), ("b_front", 0, 2.1, .2), ("b_high", 40, 2.2, HIGH), ("b_game", 40, 7.5, HIGH)):
        view.shot(name, yaw, (0, .05, .75) if scale < 5 else (0, 0, .4), scale, lift)
    for name, clip_, frames in (("d_aim", "Aim", (4, 9, 15)), ("e_fire", "Fire", (0, 2, 6, 12, 18)), ("f_stagger", "Stagger", (2,)), ("g_heavy", "Stagger_Heavy", (3, 8)), ("h_death", "Death", (4, 14, 19, 48))):
        for f in frames:
            view.pose(clip_, f + 1)
            view.shot(f"{name}{f:02d}", 55, (0, .15, .68), 2.5, .30)

lowest(rig, plant, CLIPS, -.20, skip=("roots",))

# ---- one shard on its own, pointing ahead ------------------------------------------------------------------------------------------------
bpy.ops.object.select_all(action="DESELECT")
one = []
shard((0, 0, 0), None, .21, .060, into=one)
one = joined(one, "RimeShard")
one.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(ROOT / "RimeShard.fbx"), use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL", bake_anim=False, mesh_smooth_type="FACE", colors_type="LINEAR")

reopened(ROOT, "Rimebell", ("root", "roots", "bell", "muzzle", "petal_5"), ("Idle", "Aim", "Fire", "Stagger", "Stagger_Heavy", "Death"))
