"""Claude's Pan Skate: the Mirror Ray's young, small enough to lie on a table, that skims the salt pans.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
The same family as Art/Blender/Claude/MirrorRay, but rounder: a blunt ivory hood over dark roots, short lilac wings with one ivory
plate each, a single violet lens on its back under brass spokes, and a tail with a gold barb. 2.4 m from tip to tip.
Its body floats .4 m over the water; a charge lies flat on it, so that a jump clears it.
Writes PanSkate.fbx, PanSkate_Animations.fbx, PanSkate.materials.json and PanSkate.blend.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[2]), str(Path(__file__).resolve().parents[2] / "HighmarchFoes")]
from foekit import *

ROOT = Path(__file__).resolve().parent
start("PS", "b27bff", 23)
IVORY, CREAM, ROOTS, DARK = lin("f1e8df"), lin("dfd0c6"), lin("6a4048"), lin("35232d")
SKIN, SKIN_DEEP, SKIN_PALE = lin("b48ad2"), lin("7d56a8"), lin("ecc9ee")
GOLD, BRIGHT, BRONZE = lin("cf9f4c"), lin("f4d68c"), lin("7f5a34")
metal = dict(tone=(.66, 1.10), edge=.18, jitter=.04)
bark = lambda p: ROOTS * (1 + .8 * noise.noise(V((p.x * 16, p.y * 8, p.z * 16))))
worn = lambda tint: (lambda p: tint.lerp(CREAM, .5 + .5 * noise.noise(p * 7)) * (1 + .08 * noise.noise(p * 22)))
FLOAT = .40                                                            # its middle, over the ground

# ---- the shapes everything is laid on ------------------------------------------------------------------------------
STATIONS = [(-.62, .05, .06, -.03), (-.42, .15, .13, -.07), (-.12, .25, .20, -.11), (.18, .30, .235, -.12), (.44, .27, .20, -.10), (.64, .16, .12, -.06), (.76, .03, .04, -.02)]
def station(y):
    y = max(STATIONS[0][0], min(STATIONS[-1][0], y))
    for a, b in zip(STATIONS, STATIONS[1:]):
        if y <= b[0]:
            t = (y - a[0]) / (b[0] - a[0])
            return [p + (q - p) * t for p, q in zip(a[1:], b[1:])]
def skin(y, a, out=0.):
    """A point of its body: a in degrees from straight up, to the right."""
    w, top, low = station(y)
    c, s = cos(radians(a)), sin(radians(a))
    mid = low + (top - low) * .40
    rise = (top - mid) if c > 0 else (mid - low)
    n = V((s / w, 0, c / max(rise, .02))).normalized()
    return V((s * w, y, FLOAT + mid + c * rise)) + n * out, n
REACH, SHOULDER = 1.12, .20
def edge(s):
    front = .52 - .10 * s - .62 * s ** 2.2
    back = -.40 + .30 * sin(pi * min(1, s * .9)) - .10 * s
    return front, min(back, front - .015)
def wing(side, s, c, out=0.):
    """A point of a wing: s 0 at the body to 1 at the tip, c 0 at its leading edge to 1 at its trailing edge."""
    front, back = edge(s)
    n = V((side * -.10 * s, 0, 1)).normalized()
    return V((side * (SHOULDER + (REACH - SHOULDER) * s), front + (back - front) * c, FLOAT + .02 + .09 * sin(s * pi * .7) - .05 * s ** 3)) + n * out, n

# ---- skeleton -------------------------------------------------------------------------------------------------------
MID, JOINTS = V((0, .05, FLOAT)), (.02, .48)
TAIL_AT = [V((0, -.56 - .24 * k, FLOAT + .015 - .008 * k)) for k in range(5)]
bones = [("root", (0, 0, 0), (0, .2, 0), None), ("body", MID, MID + Y * .3, "root")]
WING_AT = {}
for q, side in (("r", 1), ("l", -1)):
    ends = [wing(side, s, .45)[0] for s in (*JOINTS, 1)]
    for k in range(2):
        WING_AT[f"{q}{k + 1}"] = ends[k]
        bones.append((f"wing_{q}{k + 1}", ends[k], ends[k + 1], f"wing_{q}1" if k else "body"))
bones += [(f"tail_{k + 1}", TAIL_AT[k], TAIL_AT[k + 1], f"tail_{k}" if k else "body") for k in range(4)]
rig = skeleton(bones)
body = only("body")
def wings(p):
    q, s = ("r" if p.x > 0 else "l"), (abs(p.x) - SHOULDER) / (REACH - SHOULDER)
    return mix(mix({"body": 1}, {f"wing_{q}1": 1}, ramp(s, -.10, .12)), {f"wing_{q}2": 1}, ramp(s, JOINTS[1] - .14, JOINTS[1] + .14))
def tail(p):
    w = {"body": 1}
    for k in range(4):
        w = mix(w, {f"tail_{k + 1}": 1}, ramp(-p.y, -TAIL_AT[k].y - .06, -TAIL_AT[k].y + .06))
    return w

# ---- body: roots under a hood -----------------------------------------------------------------------------------------
rings([[skin(y, 360 * k / 14, -.022 - .010 * noise.noise(V((k * .9, y * 6, 2))))[0] for k in range(14)] for y in steps(-.62, .74, 14)], bark, body, bevel=0, tone=(.55, 1.12), jitter=.05)
for k in range(9):
    a, y, turn_ = random.uniform(-140, 140), random.uniform(-.55, -.15), random.uniform(-30, 30)
    tube([skin(y + .62 * t, a + turn_ * t, .006 + .010 * sin(t * 13 + k))[0] for t in steps(0, 1, 6)], [.020 * (1 - .5 * abs(2 * t - 1)) for t in steps(0, 1, 6)], bark, body, n=5, rough=.1, bevel=0, tone=(.55, 1.15))
def plate(y0, y1, a0, a1, lift, back=.0, tint=IVORY, n=(4, 8)):
    """A plate of the shell; its rear edge runs to a point, and gold lies along it."""
    at = lambda u, v: skin(y0 + (y1 - y0) * u - back * (1 - u) * (1 - abs(2 * v - 1)) ** .8, a0 + (a1 - a0) * v, lift + .012 * (1 - u))
    grid = [[at(u, v) for v in steps(0, 1, n[1])] for u in steps(0, 1, n[0])]
    sheet(grid, worn(tint), body, .018, False, tone=(.74, 1.05), jitter=.02, bevel=.004, edge=.10)
    tube([p + m * .003 for p, m in grid[0]], [.010] * len(grid[0]), GOLD, body, n=5, bevel=0, **metal)
plate(-.58, -.34, -70, 70, .012, .08)
for side in (-1, 1):
    plate(-.36, .16, side * 38, side * 92, .016)
plate(.14, .74, -98, 98, .022, .09, n=(8, 12))                          # the hood
plate(-.30, .62, 118, 242, .010, tint=CREAM, n=(6, 6))
hull([V((sin(q) * r, y, FLOAT + .008 + cos(q) * h)) for y, r, h in ((.68, .085, .050), (.78, .040, .026), (.84, .006, .006)) for q in [2 * pi * k / 8 for k in range(8)]], GOLD, body, bevel=.004, **metal)
for side in (-1, 1):
    # Round eyes, wide apart: it is young.
    p, n = skin(.50, side * 62, .034)
    band(p, n, .034, .052, .012, GOLD, body, 12, bevel=.002, **metal)
    lathe(p, n, ((-.01, .036), (.008, .032), (.016, .016)), GLOW, body, 10, mat="glow", tone=(.7, 1.05))
    for y, a, l in ((.26, 18, .24), (.34, 44, .20)):
        tube([skin(y + l * t, side * (a + 8 * sin(t * 9 + y * 5)), .040)[0] for t in steps(0, 1, 6)], [.0055] * 6 + [.001], BRIGHT, body, n=4, bevel=0, **metal)
# The lens on its back: a small relay without a lid.
LENS = skin(-.10, 0, .0)[0]
lathe(LENS, Z, ((-.05, .11), (.012, .135), (.030, .125)), BRONZE, body, 16, **metal)
band(LENS + Z * .030, Z, .112, .140, .014, GOLD, body, 18, bevel=.003, **metal)
lathe(LENS, Z, ((.0, .11), (.040, .100), (.062, .055)), GLOW, body, 14, mat="glow", tone=(.7, 1.05))
for k in range(6):
    o = V((cos(pi * k / 3 + .3), sin(pi * k / 3 + .3), 0))
    tube([LENS + o * .025 + Z * .078, LENS + o * .075 + Z * .064, LENS + o * .125 + Z * .040], (.007, .008, .009), GOLD, body, n=5, bevel=0, **metal)
stud(LENS + Z * .070, Z, .028, BRIGHT, body, **metal)

# ---- wings -------------------------------------------------------------------------------------------------------------
for q, side in (("r", 1), ("l", -1)):
    def film(p):
        s = max(0, min(1, (abs(p.x) - SHOULDER) / (REACH - SHOULDER)))
        front, back = edge(s)
        c = max(0, min(1, (front - p.y) / max(.02, front - back)))
        return SKIN_DEEP.lerp(SKIN, min(1, c * 1.5)).lerp(SKIN_PALE, max(0, c - .55) * 1.7) * (1 + .12 * noise.noise(p * 9))
    def at(s, c, out=0., side=side):
        p, n = wing(side, s, c, out)
        return p + V((0, .040 * c ** 6 * abs(sin(s * pi * 4)), 0)) * (.05 < s < .97), n
    sheet([[at(s, c) for c in steps(0, 1, 6)] for s in steps(0, 1, 14)], film, wings, .014, False, tone=(.80, 1.06), jitter=.015)
    tube([at(s, .02, -.002)[0] for s in steps(0, 1, 10)], [.030 * (1 - s) ** .8 + .009 for s in steps(0, 1, 10)], worn(IVORY), wings, n=7, bevel=0, tone=(.74, 1.06))
    for (s0, s1), rigid, deep in (((.05, .52), only(f"wing_{q}1"), .60), ((.46, .86), only(f"wing_{q}2"), .52)):
        depth = lambda u, v: deep * (.84 + .16 * cos((u - .5) * 2 * pi)) * v
        grid = [[at(s0 + (s1 - s0) * u, depth(u, v), .020 + .014 * (1 - u)) for v in steps(0, 1, 4)] for u in steps(0, 1, 6)]
        sheet(grid, worn(IVORY), rigid, .014, False, tone=(.76, 1.06), jitter=.02, bevel=.003)
        tube([row[-1][0] for row in grid], [.009] * 7, GOLD, rigid, n=5, bevel=0, **metal)
    for k in range(1, 7):
        s = k / 7
        tube([at(min(.99, s + .04 * (1 - t)), t, .008)[0] for t in steps(.48, 1, 5)], [.008 - .001 * i for i in range(6)], GOLD, wings, n=4, bevel=0, **metal)
    a, b = at(.90, .5, .008)[0], at(1, .5, .008)[0]
    hull([a + V((0, .08, 0)), a - V((0, .05, 0)), a + Z * .024, a - Z * .016, b + V((side * .13, -.16, -.01))], BRIGHT, only(f"wing_{q}2"), bevel=.003, **metal)

# ---- tail ----------------------------------------------------------------------------------------------------------------
tube([(0, -.48, FLOAT + .02)] + [tuple(p) for p in TAIL_AT[1:]], (.058, .046, .036, .026, .014), bark, tail, n=7, rough=.1, bevel=0, tone=(.55, 1.12))
for k in range(8):
    y, r = -.58 - .115 * k, .064 * (1 - k / 11)
    bone = only(f"tail_{max(j for j in range(4) if -TAIL_AT[j].y <= -y + .03) + 1}")
    ring_ = lambda f, h: [V((sin(a) * r * f, y + h, FLOAT + .015 + cos(a) * r * f * .9)) for a in [2 * pi * j / 7 for j in range(7)]]
    rings([ring_(.72, .052), ring_(1, .012), ring_(1.12, -.045)], worn(IVORY), bone, tone=(.72, 1.05), bevel=0)
end = TAIL_AT[4]
hull([end + V(p) for p in ((0, .08, .016), (0, .08, -.016), (.030, .02, 0), (-.030, .02, 0), (0, -.26, .035))], BRIGHT, only("tail_4"), bevel=.003, **metal)
for side in (-1, 1):
    hull([end + V(p) for p in ((0, .05, .010), (0, .05, -.010), (side * .11, -.10, .0), (side * .02, -.02, 0))], BRIGHT, only("tail_4"), bevel=.002, **metal)

# ---- poses ------------------------------------------------------------------------------------------------------------------
# flap: wings up; tip: their outer half on top of that; bank: right wing up and left wing down; tail up, and aside.
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0., flap=0., tip=0., bank=0., sweep=0., tail=0., twag=0.)
def solve(p):
    d = {"root": Matrix()}
    d["body"] = P = move((p["x"], p["y"], p["z"])) @ turn(MID, -p["yaw"], "Z") @ turn(MID, p["pitch"], "X") @ turn(MID, p["roll"], "Y")
    for q, s in (("r", 1), ("l", -1)):
        h, e = WING_AT[q + "1"], WING_AT[q + "2"]
        d[f"wing_{q}1"] = P @ turn(h, -s * (p["flap"] + s * p["bank"]), "Y") @ turn(h, -s * p["sweep"], "Z")
        d[f"wing_{q}2"] = d[f"wing_{q}1"] @ turn(e, -s * (p["tip"] + s * p["bank"] * .6), "Y")
    up = P
    for k in range(4):
        up = d[f"tail_{k + 1}"] = up @ turn(TAIL_AT[k], -p["tail"] / 4 * (1 + .25 * k), "X") @ turn(TAIL_AT[k], p["twag"] / 4 * (1 + .3 * k), "Z")
    return d
make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)
def beat(length, size, rise=.02, tail_=6.):
    """Wings go down and up once in so many frames; the outer half follows late and the body rides on it."""
    def at(f):
        a = 2 * pi * f / length
        return {"flap": size * sin(a), "tip": size * 1.1 * sin(a - 1.1), "z": -rise * sin(a - .4), "pitch": 2 * cos(a), "tail": tail_ * sin(a - 1.6), "twag": 8 * sin(a - .7)}
    return at
wobble = lambda f, a, b, size=1.: {k: v * size * max(0, min(1, (f - a) / 3, (b - f) / 6)) for k, v in dict(roll=14 * sin((f - a) * .75), bank=10 * sin((f - a) * .75 - .8), twag=22 * sin((f - a) * .6)).items()}

FLAT = dict(z=-.250, pitch=0., flap=-3., tip=2., sweep=7., tail=4.)                             # lies on the water
REARED = dict(y=-.16, z=.34, pitch=62., flap=20., tip=16., sweep=-8., tail=-46.)                # shows its belly, wings wide
CLIPS = [
    make("Idle", (0, "line", dict(flap=2.)), (60, "line", {}), also=beat(30, 9, .018)),
    make("Move", (0, "line", dict(pitch=-5., z=-.03, flap=3., tail=6.)), (20, "line", {}), also=beat(20, 17, .035, 9.)),
    # It stands up on its tail with its wings spread, hangs there, and drops flat onto the water with its nose at you.
    make("Windup", (0, "line", {}), (7, "out", REARED), (12, "inout", dict(REARED, z=.37, pitch=68., flap=26., tip=22., tail=-54.)), (16, "in", dict(FLAT, y=-.20, flap=16., tip=14.)),
         (18, "out", dict(FLAT, y=-.24, z=-.265, flap=-6., tip=-4., sweep=14.)), (21, "line", dict(FLAT, y=-.27, sweep=16., tail=16.))),
    make("Charge", (0, "line", dict(FLAT, y=0., sweep=9.)), (10, "line", {}), also=lambda f: {"tip": 5 * sin(2 * pi * f / 5), "flap": 2 * sin(2 * pi * f / 5 + 1.2), "twag": 13 * sin(2 * pi * f / 10), "z": .008 * sin(2 * pi * f / 5)}),
    # Brakes with its wings up, comes round half sideways, and rocks on the water until it has its breath back.
    make("Recover", (0, "line", dict(FLAT, y=0.)), (4, "out", dict(z=-.10, pitch=30., flap=34., tip=26., sweep=-6., tail=-30., yaw=10.)), (9, "in", dict(z=-.245, pitch=0., flap=2., tip=6., yaw=26., tail=8.)), (21, "inout", dict(yaw=16., z=-.235)), (30, "inout", BASE),
         also=lambda f: wobble(f, 8, 26, .7)),
    # Into something hard: it goes over and lies on its back with its lens in the water, wings twitching.
    make("Dazed", (0, "line", dict(FLAT, y=0.)), (3, "out", dict(z=.10, y=-.10, pitch=40., flap=40., tip=30., tail=-40.)), (10, "in", dict(z=-.150, y=-.26, pitch=0., roll=180., flap=-10., tip=-14., tail=12., sweep=0.)), (13, "out", dict(z=-.110, flap=14., tip=12.)),
         (16, "in", dict(z=-.150, flap=-8., tip=-10.)), (44, "line", {}), (50, "inout", dict(z=.12, roll=300., flap=24., tip=16.)), (56, "inout", dict(BASE, roll=360.)),
         also=lambda f: {"bank": 7 * sin(f * .9) * (16 < f < 44), "tip": 9 * abs(sin(f * .45)) * (16 < f < 44), "twag": 20 * sin(f * .5) * (13 < f < 46)}),
    make("Stagger", (0, "line", {}), (2, "out", dict(y=-.08, z=.03, pitch=20., flap=24., tip=20., tail=-22., roll=9.)), (6, "inout", dict(y=-.03, z=-.05, pitch=-6., flap=-8., tip=-8., tail=10., roll=-5.)), (12, "spring", BASE)),
    make("Stagger_Heavy", (0, "line", {}), (4, "out", dict(y=-.20, z=.16, pitch=44., roll=38., flap=36., tip=30., tail=-50., yaw=-20.)), (9, "inout", dict(z=.02, pitch=10., roll=-34., flap=-14., tip=-16., yaw=-34., tail=20.)), (14, "inout", dict(z=-.10, roll=14., pitch=-4., flap=10., yaw=-14.)),
         (20, "spring", BASE)),
    # A smash from above finds only water: it is under before the blade comes down, and shoots up again behind its own splash.
    make("Catch", (0, "line", {}), (2, "out", dict(z=-.52, pitch=-8., flap=12., tip=16., tail=20.)), (8, "inout", dict(z=-.60, pitch=6., flap=4., y=-.10)), (12, "out", dict(z=.14, pitch=30., flap=-22., tip=-20., tail=-20.)), (18, "inout", BASE)),
    # Tumbles once, comes down on its back and goes under.
    make("Death", (0, "line", {}), (5, "out", dict(z=.30, y=-.10, pitch=50., roll=60., flap=36., tip=30., tail=-50.)), (12, "in", dict(z=-.150, pitch=6., roll=178., flap=-10., tip=-14., tail=14., yaw=30.)), (15, "out", dict(z=-.115, flap=10., tip=12.)), (19, "in", dict(z=-.155, flap=-4., tip=-6.)),
         (32, "inout", dict(z=-.190, flap=6., tip=10.)), (48, "in", dict(z=-.420, flap=30., tip=26., pitch=-16., tail=30.))),
]
beast, _ = finish(ROOT, "PanSkate", rig, "PanSkateBody", actions=CLIPS, strength=2.3)
span = beast.data.vertices
print("SIZE x", [round(f(v.co.x for v in span), 3) for f in (min, max)], "y", [round(f(v.co.y for v in span), 3) for f in (min, max)], "z", [round(f(v.co.z for v in span), 3) for f in (min, max)])
if PREVIEW:
    view = Preview(rig, (beast,), (720, 520))
    snow_ground("8f9fd8")
    view.pose("Idle", 1)
    for name, yaw, scale, lift in (("a_front34", 38, 2.6, .55), ("a_side", 90, 2.4, .15), ("a_front", 0, 2.6, .25), ("a_back", 215, 2.6, .7), ("a_game", 40, 7.5, 1.2)):
        view.shot(name, yaw, (0, -.1, .40) if scale < 5 else (0, 0, .3), scale, lift)
    for name, clip_, frames in (("b_move", "Move", (3, 8, 13, 18)), ("c_windup", "Windup", (7, 12, 16, 21)), ("d_charge", "Charge", (2, 6)), ("e_recover", "Recover", (4, 9, 18)), ("f_dazed", "Dazed", (3, 10, 28, 50)),
                               ("g_stagger", "Stagger", (2,)), ("h_heavy", "Stagger_Heavy", (4, 9)), ("i_catch", "Catch", (12,)), ("j_death", "Death", (5, 12, 32))):
        for f in frames:
            view.pose(clip_, f + 1)
            view.shot(f"{name}{f:02d}", 58, (0, 0, .45), 3., .45)

reopened(ROOT, "PanSkate", ("root", "body", "wing_r1", "wing_l2", "tail_4"), ("Idle", "Move", "Windup", "Charge", "Recover", "Dazed", "Stagger", "Stagger_Heavy", "Catch", "Death"))
