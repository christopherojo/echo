"""Claude's Wakeblade: a hollow swordsman of reed and water. No drawing exists; the idea is in ChatGPT's fenlight/roster notes.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
A raincoat and a hat of plaited reed hold a shape of water that has no legs: it stands on its own ripple. Both hands are on a long
curved blade. The blade ("WakebladeBlade", in the right hand) is a piece of its own, for the trail and the glint.
Writes Wakeblade.fbx, Wakeblade_Animations.fbx, Wakeblade.materials.json and Wakeblade.blend.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1])]
from fenkit import *

ROOT = Path(__file__).resolve().parent
start("WB", "a9c6ff", 52)
CORE, COLLAR, CROWN = V((0, 0, 1.06)), V((0, 0, 1.47)), V((0, .02, 1.72))
SHO, ELB, WRI = V((.215, 0, 1.40)), V((.42, -.06, 1.20)), V((.30, .20, 1.06))
GRIP = WRI + V((0, .055, 0))                                             # the middle of the right fist; the blade runs along +Y
FLOW = [V((0, 0, .92)), V((.0, -.03, .62)), V((0, -.02, .30)), V((0, 0, .04))]
FLAP = {"front": V((0, .17, .98)), "back": V((0, -.17, .98)), "right": V((.21, -.02, .98)), "left": V((-.21, -.02, .98))}
m_ = lambda v, q: V((v.x * q, v.y, v.z))
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("body", CORE, CORE + Z * .25, "root"), ("hood", COLLAR, CROWN, "body")]
for n, c in FLAP.items():
    out = V((c.x, c.y, 0)).normalized()
    bones += [(f"{n}_0", c, c - Z * .22 + out * .05, "body"), (f"{n}_1", c - Z * .22 + out * .05, c - Z * .46 + out * .10, f"{n}_0")]
bones += [("flow_0", FLOW[0], FLOW[1], "body"), ("flow_1", FLOW[1], FLOW[2], "flow_0"), ("flow_2", FLOW[2], FLOW[3], "root")]
for s, q in (("r", 1), ("l", -1)):
    bones += [(f"arm_{s}", m_(SHO, q), m_(ELB, q), "body"), (f"fore_{s}", m_(ELB, q), m_(WRI, q), f"arm_{s}"), (f"hand_{s}", m_(WRI, q), m_(WRI, q) + Y * .12, "root")]
rig = skeleton(bones)
core, hood = only("body"), only("hood")

def skirt(p):
    a = V((p.x / .24, p.y / .19, 0))
    a = a.normalized() if a.length > .01 else Y
    parts = {"front": max(0, a.y) ** 2, "back": max(0, -a.y) ** 2, "right": max(0, a.x) ** 2, "left": max(0, -a.x) ** 2}
    down, low = ramp(1.02 - p.z, 0, .10), ramp(.80 - p.z, 0, .12)
    down, low = clamp(down), clamp(low)
    out = {"body": 1 - down}
    for n, w in parts.items():
        if w > .02:
            out[n + "_0"], out[n + "_1"] = w * down * (1 - low), w * down * low
    whole = sum(out.values())
    return {k: v / whole for k, v in out.items() if v / whole > .004}
def stream(p):
    w = mix({"body": 1}, {"flow_0": 1}, ramp(.94 - p.z, 0, .10))
    w = mix(w, {"flow_1": 1}, ramp(.68 - p.z, 0, .14))
    return mix(w, {"flow_2": 1}, ramp(.34 - p.z, 0, .16))
def wet(p):
    """Deep above, light where it runs thin, foam at the foot."""
    c = DEEP.lerp(WATER, clamp((.98 - p.z) / .5))
    c = c.lerp(WATER_LIT, clamp(.35 + 1.1 * noise.noise(V((p.x * 7, p.y * 7, p.z * 3)))) * clamp((1.0 - p.z) * 1.6))
    return c.lerp(FOAM, clamp((.10 - p.z) / .09) * .85)

# ---- the water it is made of ------------------------------------------------------------------------------------------------------
def pour(z):
    t = clamp((.98 - z) / .98)
    return .165 - .085 * sin(pi * clamp(t * 1.15)) ** 1.2 + .30 * max(0, t - .80) ** 1.1 * 3.2
loops = []
for z in (.012, .030, .060, .11, .19, .30, .42, .55, .68, .80, .92, 1.02, 1.15, 1.30, 1.42):
    r, tw = pour(min(z, .98)) if z < 1 else .165 + .02 * sin((z - 1) * 5), z * 5.2
    loops.append([V((cos(a) * r * (1 + .13 * cos(4 * (a - tw)) * (1 if z < 1 else .3)), sin(a) * r * .86 * (1 + .13 * cos(4 * (a - tw))), z)) + V((0, -.04 * sin(pi * clamp(z)), 0)) for a in [2 * pi * k / 24 for k in range(24)]])
rings(loops, wet, stream, bevel=0, tone=(.74, 1.12), jitter=.03)
for j in range(6):
    # Strands that run off and fall outside it.
    a0, path = j * pi / 3 + .3, []
    for t in steps(0, 1, 14):
        z = .96 - .92 * t
        a, r = a0 + 5.2 * z * .8 + t * .8, pour(z) * 1.05 + .10 * sin(pi * t) ** 2
        path.append(V((cos(a) * r, sin(a) * r * .9 - .02, z)))
    tube(path, [max(.004, .026 * sin(pi * (k + .6) / 15.4)) for k in range(15)], (FOAM if j % 2 else WATER_LIT), stream, n=6, bevel=0, tone=(.84, 1.08))
for k, (r, h, tint) in enumerate(((.44, .016, WATER_LIT), (.335, .026, FOAM))):
    # The ripple it stands on.
    rings([[V((cos(a) * (r + dr) * (1 + .03 * sin(a * 5 + k)), sin(a) * (r + dr), dz)) for dr, dz in ((-.030, .004), (0, h), (.030, .004))] for a in [2 * pi * i / 34 for i in range(34)]], tint, only("flow_2"), closed=True, bevel=0, tone=(.86, 1.08))
for k in range(9):
    a = k * 2.4
    ball((cos(a) * (.30 + .05 * (k % 3)), sin(a) * (.30 + .04 * (k % 2)), .07 + .06 * (k % 4)), .012 + .005 * (k % 3), FOAM, only("flow_2"), 6)

# ---- the raincoat: tier on tier of reed blades --------------------------------------------------------------------------------------
def coat(z):
    """The body under the straw: half widths at a height."""
    return (.30 - .06 * clamp((z - 1.2) / .25), .225 - .04 * clamp((z - 1.2) / .25)) if z > 1.2 else (.255 + .16 * clamp((1.0 - z) / .5), .195 + .16 * clamp((1.0 - z) / .5))
for tier, (z, long, count, lift, weight) in enumerate(((.98, .44, 25, .36, skirt), (1.08, .40, 24, .28, skirt), (1.22, .33, 23, .30, core), (1.34, .28, 21, .46, core), (1.45, .24, 18, .72, core))):
    for k in range(count):
        a = 2 * pi * (k + .5 * (tier % 2) + random.uniform(-.2, .2)) / count
        rx, ry = coat(z)
        if tier == 4:
            rx, ry = .135, .115
        o = V((cos(a), sin(a), 0))
        root_ = V((cos(a) * rx * .86, sin(a) * ry * .86, z))
        l = long * random.uniform(.82, 1.12)
        way = (o * lift - Z).normalized()
        tint = (STRAW if (k + tier) % 3 else STRAW_LIT if tier > 1 else STRAW_OLD) * random.uniform(.80, 1.04)
        if tier < 2:
            # Soaked below.
            base, low = tint, z
            tint = lambda p, b=base: b.lerp(WRAP * 1.3, .75 * clamp((.86 - p.z) / .26))
        leaf(root_, root_ + way * l, o + Z * .3, .088 if tier < 4 else .080, tint, weight, thick=.013, bow=.030)
        if k % 4 == 1 and tier in (0, 2, 3):
            leaf(root_ + way * l * .5, root_ + way * l * 1.22 + o * .03, o, .030, STRAW_LIT, weight, thick=.006)
# Plaited cords at the neck and the waist, a knot with a glass float.
for z, rx, ry, r in ((1.455, .150, .130, .020), (1.03, .272, .212, .024)):
    for turn_ in (0, 1):
        n = 44
        rings([[V((cos(a) * (rx + sin(a * 14 + pi * turn_) * r * .45), sin(a) * (ry + sin(a * 14 + pi * turn_) * r * .45), z + cos(a * 14 + pi * turn_) * r * .55)) + (V((cos(a), sin(a), 0)) * cos(b) + Z * sin(b)) * r * .62 for b in [2 * pi * j / 5 for j in range(5)]] for a in [2 * pi * i / n for i in range(n)]],
              STRAW_LIT if turn_ else STRAW, core, closed=True, bevel=0, tone=(.6, 1.12))
FLOAT = V((-.215, .175, .915))
ball(FLOAT, .066, lin("7fd0c4"), skirt, 10, tone=(.7, 1.25))
for a in (0, pi / 3, 2 * pi / 3):
    rings([[FLOAT + (V((cos(a), sin(a), 0)) * cos(b) + Z * sin(b)) * (.069 + .006 * e) + V((-sin(a), cos(a), 0)) * .006 * f for e, f in ((1, -1), (1, 1), (-1, 1), (-1, -1))] for b in [2 * pi * i / 14 for i in range(14)]], STRAW, skirt, closed=True, bevel=0)
tube([FLOAT + Z * .066, FLOAT + V((.01, .01, .115))], (.010, .012), STRAW_LIT, skirt, n=5, bevel=0)

# ---- the hat ---------------------------------------------------------------------------------------------------------------------------
TOP = V((0, .02, 1.875))
def hat(t, a, out=0.):
    r = .385 * t
    z = 1.875 - .255 * t ** 1.12 + .010 * sin(a * 3 + 1) * t ** 2
    return V((cos(a) * r, .02 + sin(a) * r, z)) + V((cos(a) * .55, sin(a) * .55, .83)) * out, V((cos(a) * .55, sin(a) * .55, .83)).normalized()
n = 32
for k in range(n):
    a = 2 * pi * k / n
    pts = []
    for t, q in ((.05, .4), (.55, 1.), (1.0 + random.uniform(-.02, .06), 1.)):
        for e in (-1, 1):
            p, o = hat(t, a + e * q * pi / n * 1.05)
            pts += [p + o * (.011 if k % 2 else .004), p - o * .010]
    hull(pts, (STRAW if k % 3 else STRAW_LIT if k % 2 else STRAW_OLD) * random.uniform(.86, 1.04), hood, bevel=0, tone=(.64, 1.14), jitter=.05)
for t, r in ((.34, .007), (.66, .008), (.965, .012)):
    rings([[hat(t, a, .012)[0] + (V((cos(a), sin(a), 0)) * cos(b) + Z * sin(b)) * r for b in [2 * pi * j / 5 for j in range(5)]] for a in [2 * pi * i / 32 for i in range(32)]], (BRASS_LIT if t == .66 else STRAW_OLD), hood, closed=True, bevel=0, tone=(.7, 1.15))
lathe(TOP - Z * .02, Z, ((0, .040), (.030, .030), (.050, .008)), STRAW_OLD, hood, 9)
for s_ in (-1, 1):
    tube([V((s_ * .19, .05, 1.70)), V((s_ * .125, .10, 1.56)), V((s_ * .03, .13, 1.475))], (.008, .008, .008), lin("8a4bb0"), lambda p: mix({"body": 1}, {"hood": 1}, ramp(p.z, 1.46, 1.58)), n=5, bevel=0)
# Under it there is only dark water, and two lights.
rings([oval((0, .02, z), rx, ry, 12) for z, rx, ry in ((1.40, .085, .080), (1.48, .092, .092), (1.57, .120, .125), (1.66, .125, .130), (1.74, .080, .085))], lambda p: VOID.lerp(DEEP, clamp((1.60 - p.z) * 3)), lambda p: mix({"body": 1}, {"hood": 1}, ramp(p.z, 1.42, 1.52)), bevel=0, tone=(.8, 1.1))
for s_ in (-1, 1):
    hull([V((s_ * .050 + x, .140 + y, 1.612 + z)) for x, y, z in ((-.030, .006, -s_ * -.006), (.030, .0, s_ * .006), (0, .014, .012), (0, .014, -.011), (0, .02, 0), (0, -.01, 0))], GLOW, hood, bevel=0, mat="glow", tone=(1, 1), jitter=0)

# ---- arms: water in wrapped sleeves ------------------------------------------------------------------------------------------------------
for s_, q in (("r", 1), ("l", -1)):
    a, b, c = (m_(v, q) for v in (SHO, ELB, WRI))
    sleeve = lambda p, s_=s_, b=b: mix({f"arm_{s_}": 1}, {f"fore_{s_}": 1}, ramp((p - b).dot((m_(WRI, 1 if s_ == "r" else -1) - b).normalized()), -.05, .05))
    tube([a, a.lerp(b, .5), b, b.lerp(c, .5), c], (.075, .066, .058, .054, .042), lambda p: WRAP * (1 + .25 * noise.noise(V(p) * 16)), sleeve, n=9, bevel=0, tone=(.66, 1.1))
    d = (c - b).normalized()
    for t in (.28, .52, .76):
        band(b.lerp(c, t), d, .040, .060 - .008 * t, .013, STRAW if t != .52 else STRAW_OLD, only(f"fore_{s_}"), 10, bevel=0)
    down = (b - a).normalized()
    for ring_, (t, count) in enumerate(((.02, 9), (.36, 9))):
        _, u, w = frame_of(down)
        for k in range(count):
            o = u * cos(2 * pi * (k + .5 * ring_) / count) + w * sin(2 * pi * (k + .5 * ring_) / count)
            p0 = a.lerp(b, t) + o * .060
            leaf(p0, p0 + down * .20 + o * .050 - Z * .03, o, .070, (STRAW if (k + ring_) % 3 else STRAW_LIT) * random.uniform(.84, 1.04), only(f"arm_{s_}"), thick=.011, bow=.014)
    hand = only(f"hand_{s_}")
    g = c + V((0, .055, 0))
    # A fist round a hilt that runs along Y.
    hull([g + V((x, y, z)) for y in (-.050, .050) for x, z in ((-.044, -.018), (-.030, .038), (.030, .038), (.044, -.018), (.0, -.044))], WRAP * 1.35, hand, bevel=.008, tone=(.7, 1.12))
    for k in range(4):
        y = -.036 + .024 * k
        tube([g + V((-q * .040, y, .020)), g + V((-q * .046, y, -.012)), g + V((-q * .020, y, -.040))], (.013, .013, .010), WRAP * 1.6, hand, n=5, bevel=0)

# ---- the blade: long, curved, water held to an edge ------------------------------------------------------------------------------------------
HILT = dict(into=WEAPON)
tube([GRIP - Y * .30, GRIP - Y * .10, GRIP + Y * .10], (.020, .019, .020), worn(WRAP, 30), None, n=7, bevel=0, **HILT)
for k in range(9):
    y = -.28 + .042 * k
    band(GRIP + Y * y, Y + X * (.35 if k % 2 else -.35), .017, .026, .006, STRAW if k % 2 else STRAW_OLD, None, 7, bevel=0, **HILT)
band(GRIP + Y * .125, Y, .015, .070, .009, BRASS, None, 14, squash=.72, bevel=.003, tone=(.6, 1.2), **HILT)
band(GRIP + Y * -.31, Y, .010, .028, .010, BRASS_LIT, None, 9, bevel=.002, **HILT)
LONG = 1.34
def cut_(t):
    """The line of the back; the edge is under it, and it curves up toward the point."""
    return GRIP + V((0, .13 + LONG * t, .150 * t * t))
loops = []
for t in steps(0, 1, 14):
    c = cut_(t)
    wide = .082 * (1 - .10 * t) if t < .86 else .074 * (1 - (t - .86) / .14) ** .7
    wide = max(.003, wide)
    loops.append([c + V((x * wide, 0, z * wide)) for x, z in ((.0, .22), (.16, .02), (.12, -.42), (0, -.78), (-.12, -.42), (-.16, .02))])
rings(loops, lambda p: DEEP.lerp(WATER_LIT, clamp((p.y - GRIP.y) / LONG * 1.5)).lerp(FOAM, clamp(((p.y - GRIP.y) / LONG - .55) * 1.6)), None, bevel=0, tone=(.86, 1.16), jitter=.02, **HILT)
tube([cut_(t) - Z * (.062 if t < .9 else .062 * (1 - t) * 8) for t in steps(.02, .985, 13)], [.0065] * 13 + [.002], GLOW, None, n=4, bevel=0, mat="glow", tone=(1, 1), jitter=0, **HILT)

# ---- poses ------------------------------------------------------------------------------------------------------------------------------------
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0., nod=0., look=0., tip=0., sway=0., flare=0., lag=0., swirl=0., spread=1.,
            hx=.30, hy=.20, hz=1.06, sy=0., sp=0., sr=0., off=-.19, free=0., lx=-.42, ly=.10, lz=.92)
POLE = lambda h, k, s: ((k - h) - (s - h).normalized() * (k - h).dot((s - h).normalized())).normalized()
ARMS = {s_: Chain(m_(SHO, q), m_(ELB, q), m_(WRI, q), POLE(m_(SHO, q), m_(ELB, q), m_(WRI, q))) for s_, q in (("r", 1), ("l", -1))}
def solve(p):
    d = {"root": Matrix()}
    d["body"] = B = move((p["x"], p["y"], p["z"])) @ turn(CORE, -p["yaw"], "Z") @ turn(CORE, p["pitch"], "X") @ turn(CORE, p["roll"], "Y")
    d["hood"] = B @ turn(COLLAR, -p["look"], "Z") @ turn(COLLAR, -p["nod"], "X") @ turn(COLLAR, p["tip"], "Y")
    for n, c in FLAP.items():
        o = V((c.x, c.y, 0)).normalized()
        axis = "X" if n in ("front", "back") else "Y"
        out = p["flare"] * (o.y if axis == "X" else -o.x)
        swing = -p["lag"] if axis == "X" else 0
        wave = p["sway"] * (1 if n in ("front", "right") else -.7)
        a = d[f"{n}_0"] = B @ turn(c, out * .6 + swing * .5 + wave * .4, axis)
        d[f"{n}_1"] = a @ turn(c - Z * .22, out * .5 + swing * .7 + wave, axis)
    s = d["flow_0"] = B @ turn(FLOW[0], -p["lag"] * .4 - p["pitch"] * .4, "X") @ turn(FLOW[0], p["swirl"], "Z")
    # The foot stays on the water under it; the middle hangs between the two.
    foot = move((p["x"] * .75, p["y"] * .75 - .003 * p["lag"], 0)) @ turn(V((0, 0, 0)), p["swirl"] * 2.4, "Z") @ Matrix.Diagonal((p["spread"], p["spread"], 1, 1)).to_4x4()
    d["flow_2"] = foot
    top, low = s @ FLOW[1], foot @ FLOW[2]
    d["flow_1"] = move(top) @ (FLOW[2] - FLOW[1]).normalized().rotation_difference((low - top).normalized()).to_matrix().to_4x4() @ turn(V((0, 0, 0)), p["swirl"] * 1.7, "Z") @ move(-FLOW[1])
    aim = Matrix.Rotation(radians(-p["sy"]), 4, "Z") @ Matrix.Rotation(radians(p["sp"]), 4, "X") @ Matrix.Rotation(radians(p["sr"]), 4, "Y")
    want = V((p["hx"], p["hy"], p["hz"])) + V((p["x"], p["y"], p["z"]))
    a, b, wrist = ARMS["r"].solve(B.inverted() @ (want - aim @ (GRIP - WRI)))
    d["arm_r"], d["fore_r"] = B @ a, B @ b
    fist = B @ wrist + aim @ (GRIP - WRI)
    fault("right hand short", (fist - want).length)
    d["hand_r"] = R = move(B @ wrist) @ aim @ move(-WRI)
    # The left hand holds the end of the hilt, or lets go.
    held = R @ (GRIP + Y * p["off"])
    goal = held.lerp(V((p["lx"], p["ly"], p["lz"])) + V((p["x"], p["y"], p["z"])), p["free"])
    a, b, wrist = ARMS["l"].solve(B.inverted() @ (goal - aim @ (GRIP - WRI)))
    d["arm_l"], d["fore_l"] = B @ a, B @ b
    if p["free"] == 0:
        fault("left hand off the hilt", (B @ wrist + aim @ (GRIP - WRI) - goal).length)
    d["hand_l"] = move(B @ wrist) @ aim @ move(-m_(WRI, -1))
    return d
make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)
def hover(loop, k=1.):
    def f_(f):
        a = 2 * pi * f / loop
        return {"z": .022 * k * sin(a), "roll": 1.4 * sin(a + .6), "sway": 5 * sin(a - .8), "swirl": 9 * sin(a), "hz": .014 * sin(a - .6), "sp": 1.5 * sin(a - 1.), "tip": 2 * sin(a + 2), "spread": .06 * sin(a - .4)}
    return f_
# The blade trails behind it, low at its right side, the point in the water.
READY = dict(yaw=24., look=-20., pitch=-4., nod=4., hx=.27, hy=-.02, hz=.98, sy=148., sp=-26., sr=20.)
RAISED = dict(y=-.12, z=.08, yaw=-6., look=6., pitch=12., nod=6., hx=.05, hy=.05, hz=1.80, sy=4., sp=138., sr=0., flare=14., lag=-8.)
CHOPPED = dict(y=.20, z=-.18, yaw=0., look=0., pitch=-26., nod=10., hx=.04, hy=.47, hz=.92, sy=0., sp=-24., sr=0., flare=8., lag=24.)
# Over to its left hip as if into a sheath, low, its back half turned; from there the cut goes out to its right.
COCKED = dict(y=-.12, z=-.24, yaw=-66., look=58., pitch=-16., nod=2., hx=-.20, hy=.06, hz=1.00, sy=-158., sp=-10., sr=-90., flare=18., lag=-10.)
SWEPT = dict(y=.10, z=-.09, yaw=50., look=-36., pitch=-6., nod=6., hx=.38, hy=.18, hz=1.10, sy=112., sp=4., sr=-90., flare=26., lag=12.)
CLIPS = [
    make("Idle", (0, "line", READY), (70, "line", {}), also=hover(70)),
    make("Move", (0, "line", dict(READY, pitch=-13., nod=-6., lag=22., y=.03)), (36, "line", {}), also=hover(36, .8)),
    make("Windup", (0, "line", READY), (9, "inout", dict(yaw=10., look=-6., hx=.24, hy=.24, hz=1.22, sy=60., sp=60., sr=0., z=-.05)), (17, "inout", RAISED), (26, "line", dict(hz=1.84, sp=146., pitch=15., z=.11, lag=-12.)), also=lambda f: {"sway": 5 * sin(f * .5), "swirl": f * 1.4}),
    make("Strike", (0, "line", dict(RAISED, hz=1.84, sp=146.)), (4, "out", CHOPPED), (9, "line", dict(y=.22, hz=.90, sp=-27.)), also=lambda f: {"swirl": 36.4 + f * 2}),
    make("Recover", (0, "line", dict(CHOPPED, y=.22, hz=.90, sp=-27.)), (9, "out", dict(z=-.22, pitch=-30., nod=20., lag=6.)), (22, "inout", dict(z=-.12, pitch=-14., hx=.16, hy=.34, sy=40., sp=-26., yaw=12., nod=10.)), (36, "inout", READY), also=lambda f: {"swirl": 54.4 * (1 - f / 36)}),
    make("Cut_Windup", (0, "line", READY), (6, "inout", dict(yaw=-16., look=10., hx=.06, hy=.28, hz=1.24, sy=-10., sp=62., sr=-40., z=-.10)), (13, "inout", COCKED), (20, "line", dict(yaw=-72., z=-.27, sy=-164.)), also=lambda f: {"sway": 5 * sin(f * .5), "swirl": f * 1.2}),
    make("Cut", (0, "line", dict(COCKED, yaw=-72., z=-.27, sy=-164.)), (3, "in", dict(COCKED, z=-.14, yaw=0., look=0., hx=.04, hy=.43, hz=1.06, sy=-10., sp=0., lag=8., flare=24.)), (6, "out", SWEPT), also=lambda f: {"swirl": 24 - f * 12}),
    make("Cut_Recover", (0, "line", SWEPT), (5, "out", dict(yaw=58., hy=.10, sy=126., roll=8.)), (14, "inout", dict(yaw=40., look=-26., hx=.32, hy=.10, hz=.94, sy=136., sp=-18., sr=-20., roll=-3., flare=6., lag=0., nod=12.)), (24, "inout", READY), also=lambda f: {"swirl": -48 * (1 - f / 24)}),
    make("Stagger", (0, "line", READY), (2, "out", dict(y=-.13, pitch=16., roll=7., nod=-18., lag=-20., flare=16., hz=1.12)), (6, "inout", dict(y=-.05, pitch=-3., nod=10., lag=8., hz=1.0)), (12, "spring", READY)),
    # The water in it is knocked back out of the straw, and runs in again.
    make("Stagger_Heavy", (0, "line", READY), (4, "out", dict(y=-.26, z=.06, pitch=34., roll=14., nod=-34., tip=12., lag=-40., flare=46., hx=.34, hy=.16, hz=1.34, sy=80., sp=40., free=1., lx=-.50, ly=.10, lz=1.40, spread=1.5)), (10, "inout", dict(y=-.18, z=-.12, pitch=-18., roll=-6., nod=26., lag=18., flare=10., hx=.30, hy=.18, hz=.84, sp=-24., lx=-.34, ly=.24, lz=.80, spread=.8)), (20, "spring", READY)),
    make("Parried", (0, "line", CHOPPED), (4, "out", dict(y=-.18, z=.08, pitch=34., yaw=26., look=0., roll=-12., nod=-30., lag=-38., flare=36., hx=.40, hy=.06, hz=1.52, sy=70., sp=70., free=1., lx=-.46, ly=.06, lz=1.30, spread=1.6)), (12, "in", dict(y=-.05, z=-.42, pitch=-26., yaw=6., roll=5., nod=30., lag=10., flare=26., hx=.30, hy=.26, hz=.78, sy=30., sp=-14., lx=-.34, ly=.28, lz=.70, spread=1.3)),
         (15, "out", dict(z=-.36)), (34, "line", dict(z=-.38, nod=24.)), (48, "inout", READY), also=lambda f: {"look": 14 * sin(f * .5) * clamp((f - 12) / 5) * clamp((38 - f) / 6), "tip": 8 * sin(f * .5 + 1) * clamp((f - 12) / 5) * clamp((38 - f) / 6)}),
    # The blade is held up flat with both hands.
    make("Catch", (0, "line", dict(BASE, hx=.22, hy=.24, hz=1.70, sy=-84., sp=4., off=.0, free=1., lx=-.32, ly=.26, lz=1.76, pitch=6., nod=-10.)), (2, "out", dict(z=-.18, hz=1.60, lz=1.64, flare=28., spread=1.5)), (6, "out", dict(z=-.06, hz=1.70, lz=1.76)), (13, "inout", dict(READY, z=0., free=0., off=-.19, flare=0., spread=1.))),
    # The water lets go: the straw falls in on itself, and the hat comes down last.
    make("Death", (0, "line", READY), (4, "out", dict(y=-.12, z=.12, pitch=20., nod=-30., lag=-24., flare=40., free=1., hx=.36, hz=1.30, sy=70., sp=30., lx=-.44, lz=1.3, spread=1.3)), (12, "in", dict(z=-.40, pitch=-6., flare=40., spread=2.0, hx=.40, hy=.14, hz=.60, sp=-8., lx=-.40, lz=.60)),
         (19, "in", dict(z=-.80, pitch=-14., roll=7., nod=12., flare=74., spread=2.5, hx=.44, hy=.20, hz=.90, sy=60., sp=0., lx=-.42, ly=.16, lz=.90)), (23, "out", dict(z=-.76, tip=10.)), (50, "line", dict(z=-.82, spread=2.9, nod=16., tip=14.)), also=lambda f: {"swirl": f * 3.}),
]
body, blade = finish(ROOT, "Wakeblade", rig, "WakebladeBody", "WakebladeBlade", actions=CLIPS, strength=1.9)
span = body.data.vertices
print("SIZE", [[round(f(v.co[i] for v in span), 3) for f in (min, max)] for i in range(3)])
if PREVIEW:
    view = Preview(rig, (body, blade), (600, 600), line=.004)
    dusk()
    def look(name, clip_, frame, yaw, scale=2.9, focus=(0, 0, 1.0), lift=.25):
        view.pose(clip_, frame)
        view.shot(name, yaw, focus, scale, lift)
    look("a_front", "Idle", 1, 10)
    look("a_34", "Idle", 1, 45)
    look("a_side", "Idle", 1, 90)
    look("a_back", "Idle", 1, 200)
    look("a_head", "Idle", 1, 25, 1.1, (0, 0, 1.6), .1)
    look("a_game", "Idle", 1, 30, 4.2, (0, 0, .9), 1.2)
    for k, (c, f) in enumerate((("Move", 1), ("Windup", 10), ("Windup", 26), ("Strike", 6), ("Recover", 12), ("Cut_Windup", 19), ("Cut", 4), ("Cut", 7), ("Stagger_Heavy", 5), ("Parried", 5), ("Parried", 20), ("Catch", 1), ("Death", 13), ("Death", 50))):
        look(f"c_{k:02}{c}", c, f, 55, 3.6)
lowest(rig, body, CLIPS, -.75, skip=("flow_2", "front_1", "back_1", "left_1", "right_1"))
reopened(ROOT, "Wakeblade", ("root", "body", "hood", "hand_r", "hand_l", "flow_2"), ("Idle", "Move", "Windup", "Strike", "Recover", "Cut_Windup", "Cut", "Cut_Recover", "Stagger", "Stagger_Heavy", "Parried", "Catch", "Death"))
