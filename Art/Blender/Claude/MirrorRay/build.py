"""Claude's Mirror Ray: the machine the network grew round, that flies over Saltcoast's pool of still water.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Modelled toward docs/splashart/11-saltcoast-tangle.png and docs/gameplay/saltcoast/07-mirror-ray.png: a beaked ivory shell
veined with gold over dark roots, lilac wings with ivory plates, two brass astrolabes on its flanks, a violet heart, a tail of
vertebrae with two streamers, and three pieces of a broken crown that hang over its head.
ChatGPT's Art/Blender/Saltcoast/MirrorRay is not used or changed.

It has bones and no clips: the game bends its wings and tail in code (RayBody), so that its flight and its poses always agree.
Metres, facing +Y with Z up, at rest on its belly on the water: 13 m from tip to tip. Its right is +X.
The astrolabes ("relays") are what a sword can hurt. Each has an ivory lid on a hinge (bones lid_l, lid_r).
Writes MirrorRay.fbx, MirrorRay.materials.json, MirrorRay.blend and joints.json (where the bones start, for the tests).
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1]), str(Path(__file__).resolve().parents[1] / "HighmarchFoes")]
from foekit import *

ROOT = Path(__file__).resolve().parent
start("MR", "b27bff", 11)
IVORY, CREAM, ASH = lin("f1e8df"), lin("dfd0c6"), lin("b8a7ae")
ROOTS, DARK = lin("6a4048"), lin("35232d")
SKIN, SKIN_DEEP, SKIN_PALE = lin("b48ad2"), lin("7d56a8"), lin("ecc9ee")
GOLD, BRIGHT, BRONZE = lin("cf9f4c"), lin("f4d68c"), lin("7f5a34")
metal = dict(tone=(.66, 1.10), edge=.18, jitter=.04)
bark = lambda p: ROOTS * (1 + .8 * noise.noise(V((p.x * 5, p.y * 2.2, p.z * 5)))) if noise.noise(V((p.x * 3, p.y * 1.4, p.z * 3 + 7))) > -.25 else DARK
worn = lambda tint: (lambda p: tint.lerp(CREAM, .5 + .5 * noise.noise(p * 1.7)) * (1 + .10 * noise.noise(p * 6)))

# ---- the shapes everything is laid on -----------------------------------------------------------------------------------------

STATIONS = [(-3.7, .30, 1.02, .66), (-2.7, .72, 1.34, .46), (-1.3, 1.16, 1.74, .30), (.3, 1.34, 1.96, .26), (1.7, 1.16, 1.86, .34), (2.9, .84, 1.60, .50), (3.9, .50, 1.32, .66), (4.8, .10, 1.02, .90)]
def station(y):
    """Half width, top and bottom of the body here."""
    y = max(STATIONS[0][0], min(STATIONS[-1][0], y))
    for a, b in zip(STATIONS, STATIONS[1:]):
        if y <= b[0]:
            t = (y - a[0]) / (b[0] - a[0])
            t = t * t * (3 - 2 * t) * .4 + t * .6
            return [p + (q - p) * t for p, q in zip(a[1:], b[1:])]

def skin(y, a, out=0.):
    """A point of the body: a in degrees from straight up, to the right. Its back is a ridge and its belly flat."""
    w, top, low = station(y)
    c, s = cos(radians(a)), sin(radians(a))
    mid = low + (top - low) * .42
    rise = (top - mid) if c > 0 else (mid - low)
    p = V((s * w * abs(s) ** -.12 if s else 0, y, mid + c * rise * (1 if c < 0 else abs(c) ** .25)))
    n = V((s / w, 0, c / max(rise, .05))).normalized()
    return p + n * out, n

# Along a wing: 0 where it leaves the body, 1 at its tip.
REACH, SHOULDER = 6.6, .95
def edge(s):
    front = 2.35 - .55 * s - 3.5 * s ** 2.3
    back = -1.75 + 1.75 * sin(pi * min(1, s * .93)) ** 1.1 * (1 - .35 * s) - .35 * s
    return front, min(back, front - .06)
def wing(side, s, c, out=0.):
    """A point of a wing: c 0 at its leading edge, 1 at its trailing edge. At rest it arches up a little and droops at the tip."""
    front, back = edge(s)
    x = SHOULDER + (REACH - SHOULDER) * s
    z = 1.22 + .62 * sin(s * pi * .62) - .30 * s ** 3 + .10 * (1 - (2 * c - 1) ** 2) * (1 - s)
    p = V((side * x, front + (back - front) * c, z))
    return p + V((side * -.12 * s, 0, 1)).normalized() * out, V((side * -.12 * s, 0, 1)).normalized()

# ---- skeleton -----------------------------------------------------------------------------------------------------------------------
JOINTS = [.0, .27, .53, .78]                           # where each piece of a wing begins, along it
name_of = lambda side: "r" if side > 0 else "l"
bones = [("root", (0, 0, 0), (0, .5, 0), None), ("body", (0, 0, 1), (0, 1, 1), "root"), ("head", (0, 2.4, 1.1), (0, 4.4, 1.1), "body"), ("crown", (0, 3.0, 2.75), (0, 3.0, 3.1), "head")]
for side in (-1, 1):
    n = name_of(side)
    starts = [wing(side, s, .45)[0] for s in JOINTS] + [wing(side, 1, .45)[0]]
    for k in range(4):
        bones.append((f"wing_{n}{k + 1}", starts[k], starts[k + 1], f"wing_{n}{k}" if k else "body"))
TAIL_AT = [V((0, -3.5 - .98 * k, .86 - .02 * k)) for k in range(7)]
bones += [(f"tail_{k + 1}", TAIL_AT[k], TAIL_AT[k + 1], f"tail_{k}" if k else "body") for k in range(6)]
STREAM = {side: [V((side * (.42 + .20 * k), -3.1 - 1.25 * k, .98 + .10 * k)) for k in range(5)] for side in (-1, 1)}
for side in (-1, 1):
    bones += [(f"stream_{name_of(side)}{k + 1}", STREAM[side][k], STREAM[side][k + 1], f"stream_{name_of(side)}{k}" if k else "body") for k in range(4)]
RELAY = {side: V((side * 1.62, -2.35, 1.18)) for side in (-1, 1)}
AXIS = {side: V((side * .80, -.22, .56)).normalized() for side in (-1, 1)}
HINGE = {side: RELAY[side] + (Z - AXIS[side] * Z.dot(AXIS[side])).normalized() * .80 for side in (-1, 1)}
bones += [(f"lid_{name_of(side)}", HINGE[side], HINGE[side] + Y * .4, "body") for side in (-1, 1)]
rig = skeleton(bones)

body, head = only("body"), only("head")
def wings(p):
    """Smooth from one piece of the wing to the next."""
    n, s = ("r" if p.x > 0 else "l"), (abs(p.x) - SHOULDER) / (REACH - SHOULDER)
    w = mix({"body": 1}, {f"wing_{n}1": 1}, ramp(s, -.06, .05))
    for k in range(1, 4):
        w = mix(w, {f"wing_{n}{k + 1}": 1}, ramp(s, JOINTS[k] - .08, JOINTS[k] + .08))
    return w
def neck(p):
    return mix({"body": 1}, {"head": 1}, ramp(p.y, 2.1, 2.9))
def tail(p):
    w = {"body": 1}
    for k in range(6):
        w = mix(w, {f"tail_{k + 1}": 1}, ramp(-p.y, -TAIL_AT[k].y - .16, -TAIL_AT[k].y + .16))
    return w

# ---- the body: roots, and the shell over them -------------------------------------------------------------------------------------------
ys = [-3.7 + k * 8.35 / 26 for k in range(27)]
rings([[skin(y, 360 * k / 20, -.09 - .035 * noise.noise(V((k * .9, y * 1.6, 2))))[0] for k in range(20)] for y in ys], bark, neck, bevel=0, tone=(.55, 1.12), jitter=.05)
for k in range(16):
    # Roots that run along it, in and out of the shell's gaps.
    a, y, path, fat = random.uniform(-150, 150), random.uniform(-3.3, .2), [], []
    turn_, long = random.uniform(-26, 26), random.uniform(2.2, 3.8)
    for i in range(9):
        t = i / 8
        path.append(skin(y + long * t, a + turn_ * t + 9 * sin(i * 1.7 + k), .02 + .035 * sin(i * 2.1 + k))[0])
        fat.append(.085 * (1 - .5 * abs(2 * t - 1)))
    tube(path, fat, bark, neck, n=6, rough=.1, bevel=0, tone=(.55, 1.15))

def plate(y0, y1, a0, a1, weight, lift=.05, cut=lambda u, v: 0, tint=IVORY, thick=.075, n=(5, 8), rim=True):
    """A plate of the shell between two stations and two angles; cut(u, v) pulls its rear edge forward."""
    def at(u, v):
        y = y0 + (y1 - y0) * u + cut(u, v)
        return skin(y, a0 + (a1 - a0) * v, lift + .05 * (1 - u))
    grid = [[at(i / n[0], j / n[1]) for j in range(n[1] + 1)] for i in range(n[0] + 1)]
    sheet(grid, worn(tint), weight, thick, False, tone=(.74, 1.05), jitter=.02, bevel=.012, edge=.10)
    if rim:
        tube([p + n_ * .01 for p, n_ in grid[0]], [.034] * len(grid[0]), GOLD, weight, n=5, bevel=0, **{k: v for k, v in metal.items()})

# Down its back, each over the next: the rear edges are pointed, and gold runs along them.
point = lambda much: (lambda u, v: -much * (1 - u) * (1 - abs(2 * v - 1)) ** .8)
plate(-3.45, -2.45, -62, 62, body, .035, point(.35))
plate(-2.75, -1.45, -58, 58, body, .055, point(.35))
for side in (-1, 1):
    # Round the opening over its heart.
    plate(-1.75, .15, side * 24, side * 84, body, .06, lambda u, v: -.2 * (1 - u) * v)
    plate(-.10, 1.55, side * 26, side * 88, body, .075, lambda u, v: -.25 * (1 - u) * (1 - v))
plate(1.05, 2.45, -80, 80, neck, .085, point(.45))
# The belly, for when it banks.
for y in (-2.4, -1.1, .2, 1.5):
    plate(y, y + 1.15, 116, 244, body, .03, tint=CREAM, n=(3, 8), rim=False)

# The head: one beaked shell, split by the mouth's line, with slits for eyes.
def beak(y, a, out=0.):
    p, n = skin(y, a, .10 + out)
    return p, n
grid = [[beak(2.05 + 2.78 * u, -104 + 208 * v, .02 * sin(u * 9)) for v in [j / 14 for j in range(15)]] for u in [i / 12 for i in range(13)]]
sheet([[(p + V((0, -.42 * (1 - abs(2 * j / 14 - 1)) ** .8 * (1 - i / 12) ** 3, 0)), n) for j, (p, n) in enumerate(row)] for i, row in enumerate(grid)], worn(IVORY), head, .09, False, tone=(.76, 1.06), jitter=.02, bevel=.012)
grid = [[beak(2.5 + 2.1 * u, 112 + 136 * v, -.03) for v in [j / 8 for j in range(9)]] for u in [i / 7 for i in range(8)]]
sheet(grid, worn(CREAM), head, .07, False, tone=(.72, 1.), bevel=.01)
hull([V((sin(q) * r, y, 1.0 + cos(q) * h)) for y, r, h in ((4.40, .34, .24), (4.86, .15, .13), (5.16, .03, .03)) for q in [2 * pi * k / 8 for k in range(8)]], GOLD, head, bevel=.015, **metal)
for side in (-1, 1):
    # An eye: a slit in a gold frame, lit from inside.
    path = [skin(3.0 + .16 * i, side * (74 - 3 * i + 2.5 * (i - 2) ** 2 * .6), .15)[0] for i in range(6)]
    tube(path, (.012, .05, .062, .056, .04, .01), GLOW, head, n=6, bevel=0, mat="glow")
    tube([p + Z * .062 for p in path], (.02, .035, .04, .04, .035, .02), GOLD, head, n=5, bevel=0, **metal)
    # Cracks mended with gold.
    for y, a, l in ((2.5, 22, .9), (3.1, 40, .8), (2.7, 58, .6)):
        path = [skin(y + l * t, side * (a + 7 * sin(t * 9 + y * 5)), .125)[0] for t in [i / 7 for i in range(8)]]
        tube(path, [.018] * 7 + [.004], BRIGHT, head, n=4, bevel=0, **metal)
for y, a, l in ((-2.2, 20, 1.1), (-2.4, -30, 1.3), (1.3, 30, .9), (1.35, -24, .9), (-1.4, 48, 1.3), (-1.2, -56, 1.2), (.2, 52, 1.1), (.1, -46, 1.2)):
    tube([skin(y + l * t, a + 6 * sin(t * 8 + a), .115)[0] for t in [i / 7 for i in range(8)]], [.018] * 7 + [.004], BRIGHT, neck, n=4, bevel=0, **metal)

# Its heart: a flower of violet crystal under a brass grid.
HEART = V((0, -.15, 1.80))
lathe(HEART, Z, [(-.18, .62), (.02, .66), (.10, .60)], BRONZE, body, 18, **metal)
for k in range(13):
    a, r = 2.399 * k, .10 + .035 * k
    o = V((cos(a), sin(a), 0))
    tip = HEART + o * (r + .10) + Z * (.50 - .028 * k)
    foot_, across = HEART + o * r * .5, V((-o.y, o.x, 0)) * .075
    hull([foot_ + across, foot_ - across, foot_ + o * .10, foot_ - o * .05, (foot_ + tip) * .5 + across * 1.2 + o * .03, (foot_ + tip) * .5 - across * 1.2 + o * .03, tip], GLOW * (1.05 - .03 * k), body, bevel=0, mat="glow", tone=(.55, 1.05))
band(HEART + Z * .14, Z, .60, .70, .05, GOLD, body, n=24, bevel=.008, **metal)
for k in range(4):
    a = pi * k / 4 + .2
    o = V((cos(a), sin(a), 0))
    tube([HEART + o * .65 * cos(t) + Z * (.14 + .44 * sin(t)) for t in [pi * i / 8 for i in range(9)]], [.022] * 9, GOLD, body, n=5, bevel=0, **metal)

# ---- wings ---------------------------------------------------------------------------------------------------------------------------------
for side in (-1, 1):
    spans, chords = [k / 22 for k in range(23)], [k / 8 for k in range(9)]
    def film(p, side=side):
        s = (abs(p.x) - SHOULDER) / (REACH - SHOULDER)
        front, back = edge(max(0, min(1, s)))
        c = max(0, min(1, (front - p.y) / max(.05, front - back)))
        return SKIN_DEEP.lerp(SKIN, min(1, c * 1.5)).lerp(SKIN_PALE, max(0, c - .55) * 1.7) * (1 + .12 * noise.noise(p * 2.4))
    def at(s, c, out=0., side=side):
        # The trailing edge hangs in scallops between the veins.
        p, n = wing(side, s, c, out)
        return p + V((0, .16 * c ** 6 * abs(sin(s * pi * 6)), 0)) * (1 if .04 < s < .97 else 0), n
    sheet([[at(s, c) for c in chords] for s in spans], film, wings, .05, False, tone=(.80, 1.06), jitter=.015)
    # A spar along the leading edge.
    tube([at(s, .015, -.01)[0] for s in spans], [.13 * (1 - s) ** .8 + .035 for s in spans], worn(IVORY), wings, n=8, bevel=0, tone=(.74, 1.06))
    # Ivory plates over the front of it, each rigid, each over the next one out.
    for k, (s0, s1) in enumerate(((.02, .285), (.25, .50), (.465, .70), (.665, .87), (.835, 1.))):
        middle = wings(at((s0 + s1) / 2, .3)[0])
        mostly = max(middle, key=middle.get)
        rigid = only(mostly)
        depth = lambda s, j: (.62 - .05 * k) * (.86 + .14 * cos((s - s0) / (s1 - s0) * 2 * pi)) * j
        us, vs = [i / 6 for i in range(7)], [j / 5 for j in range(6)]
        lift = lambda u: .075 + .055 * (u if k < 4 else .5) - .02 * k * .4
        sheet([[at(s0 + (s1 - s0) * u, .0 + depth(s0 + (s1 - s0) * u, v), lift(1 - u)) for v in vs] for u in us], worn(IVORY), rigid, .06, False, tone=(.76, 1.06), jitter=.02, bevel=.01)
        rim_ = [at(s0 + (s1 - s0) * u, depth(s0 + (s1 - s0) * u, 1), lift(1 - u) + .01)[0] for u in us]
        tube(rim_, [.030] * 7, GOLD, rigid, n=5, bevel=0, **metal)
        for t in (.35, .7):
            crack = [at(s0 + (s1 - s0) * (t + .06 * sin(i * 2.2 + k)), depth(s0 + (s1 - s0) * t, i / 5), lift(1 - t) + .012)[0] for i in range(6)]
            tube(crack, [.016] * 5 + [.004], BRIGHT, rigid, n=4, bevel=0, **metal)
    # Gold veins from the spar out to the trailing edge.
    for k in range(1, 12):
        s = k / 12
        tube([at(min(.99, s + .05 * (1 - t) * (1 if k > 2 else 0)), t, .02 + .01 * sin(t * 3))[0] for t in [.45 + .55 * i / 7 for i in range(8)]], [.024 - .002 * i for i in range(8)], GOLD, wings, n=5, bevel=0, **metal)
    for c in (.70, .86):
        tube([at(s, c + .03 * sin(s * 40), .025)[0] for s in [.05 + .90 * i / 26 for i in range(27)]], [.014] * 27, BRIGHT, wings, n=4, bevel=0, **metal)
    # The tip is a blade of gold and ivory. It is what cuts the water.
    tip = [at(s, .5, .03)[0] for s in (.90, .96, 1.)]
    end = V((side * (REACH + .62), tip[-1].y - .62, tip[-1].z - .06))
    hull([tip[0] + V((0, .34, 0)), tip[0] - V((0, .10, 0)), tip[0] + Z * .09, tip[0] - Z * .05, tip[-1] + V((0, .26, .06)), tip[-1] - V((0, .16, .02)), end], BRIGHT, only(f"wing_{name_of(side)}4"), bevel=.012, **metal)

    # The shoulder's hub, as if a wheel turned the wing.
    hub = skin(.75, side * 46, .12)[0]
    out = V((side * .55, .05, .84)).normalized()
    lathe(hub, out, [(-.12, .52), (.06, .56), (.12, .50), (.12, .40), (.17, .37), (.17, .24), (.25, .20), (.25, .06)], GOLD, body, 20, **metal)
    band(hub + out * .14, out, .42, .47, .05, BRIGHT, body, n=20, bevel=.006, **metal)
    for k in range(8):
        a = 2 * pi * k / 8
        d, u, w = frame_of(out)
        stud(hub + out * .13 + (u * cos(a) + w * sin(a)) * .31, out, .035, BRIGHT, body, **metal)
    # An ivory strap from the hub back to the relay.
    strap = [hub + out * .05, skin(-.35, side * 74, .20)[0], skin(-1.35, side * 78, .24)[0], RELAY[side] + Y * .62 + Z * .30]
    tube(strap, (.15, .13, .13, .11), worn(IVORY), body, n=6, flat=.5, bevel=0, tone=(.74, 1.05))

    # ---- a relay: a brass astrolabe over a violet lens, and its lid ------------------------------------------------------------------------------
    c, d = RELAY[side], AXIS[side]
    d, u, w = frame_of(d)
    lathe(c, d, [(-.42, .34), (-.22, .66), (-.05, .78), (.03, .78)], BRONZE, body, 20, **metal)
    band(c + d * .02, d, .70, .86, .07, GOLD, body, n=28, bevel=.012, **metal)
    band(c + d * .06, d, .40, .46, .035, BRIGHT, body, n=22, bevel=.006, **metal)
    for k in range(8):
        a = 2 * pi * k / 8 + .2
        o = u * cos(a) + w * sin(a)
        tube([c + d * .06 + o * .12, c + d * .07 + o * .74], (.018, .026), GOLD, body, n=5, bevel=0, **metal)
        stud(c + d * .08 + o * .78, d, .05, BRIGHT, body, **metal)
    lathe(c + d * .005, d, [(-.02, .68), (.03, .62), (.05, .40)], GLOW * .8, body, 22, mat="glow", tone=(.7, 1.), jitter=.02)
    lathe(c + d * .05, d, [(0, .13), (.10, .12), (.17, .07)], BRIGHT, body, 12, **metal)
    lid = only(f"lid_{name_of(side)}")
    dome = [[(c + d * (.10 + .27 * cos(q)) + (u * cos(a) + w * sin(a)) * .90 * sin(q), (d * cos(q) + (u * cos(a) + w * sin(a)) * sin(q)).normalized()) for a in [2 * pi * k / 20 for k in range(20)]] for q in (.06, .40, .78, 1.15, pi / 2)]
    sheet(dome, worn(IVORY), lid, .055, True, tone=(.74, 1.06), jitter=.02, bevel=.01)
    band(c + d * .10, d, .86, .93, .04, GOLD, lid, n=24, bevel=.008, **metal)
    lathe(c + d * .36, d, [(0, .20), (.05, .17), (.07, .06)], GOLD, lid, 12, **metal)
    for k in range(5):
        a = 2 * pi * k / 5 + .4
        path = [c + d * (.125 + .27 * cos(q)) + (u * cos(a + .12 * sin(q * 6)) + w * sin(a + .12 * sin(q * 6))) * .915 * sin(q) for q in (.25, .5, .75, 1., 1.25, 1.5)]
        tube(path, [.018] * 6, BRIGHT, lid, n=4, bevel=0, **metal)

# ---- tail, streamers, crown ------------------------------------------------------------------------------------------------------------------
tube([(0, -3.2, .86)] + [tuple(p) for p in TAIL_AT[1:]], (.24, .20, .17, .14, .11, .08, .04), bark, tail, n=8, rough=.1, bevel=0, tone=(.55, 1.12))
for k in range(11):
    y = -3.62 - .50 * k
    r = .30 * (1 - k / 14)
    bone = max((q for q in range(6) if -TAIL_AT[q].y <= -y + .02), default=0)
    z = .88 - .02 * (-y - 3.5)
    ring_ = lambda q, h, lift: [V((sin(a) * q, y + h, z + cos(a) * q * .9 + lift)) for a in [2 * pi * j / 8 for j in range(8)]]
    rings([ring_(r * .72, .24, 0), ring_(r, .06, .01), ring_(r * 1.12, -.20, .02)], worn(IVORY), only(f"tail_{bone + 1}"), tone=(.72, 1.05), bevel=.01)
    hull([V((-.03, y + .18, z + r * .8)), V((.03, y + .18, z + r * .8)), V((0, y - .24, z + r * 1.9)), V((-.03, y - .16, z + r * .9)), V((.03, y - .16, z + r * .9))], GOLD, only(f"tail_{bone + 1}"), bevel=.006, **metal)
last = TAIL_AT[-1]
for side in (-1, 1):
    hull([last + V((0, .22, .07)), last + V((0, .22, -.05)), last + V((side * .10, .0, 0)), last + V((side * .52, -.62, .04)), last + V((side * .16, -.30, .02)), last + V((0, -.22, 0))], BRIGHT, only("tail_6"), bevel=.01, **metal)
    n = name_of(side)
    points = STREAM[side]
    def stream(p, n=n, points=points):
        w = {"body": 1}
        for k in range(4):
            w = mix(w, {f"stream_{n}{k + 1}": 1}, ramp(-p.y, -points[k].y - .2, -points[k].y + .2))
        return w
    path = [points[0] + (points[1] - points[0]) * t for t in (-.25, .5)] + points[1:]
    ribbon(path, (.30, .34, .30, .24, .16, .05), .03, worn(IVORY), stream, tone=(.76, 1.05), jitter=.02)
    tube([p + Z * .02 for p in path], (.02, .03, .028, .024, .018, .006), GOLD, stream, n=5, bevel=0, **metal)
crown = only("crown")
C = V((0, 3.0, 2.75))
for k in range(3):
    a0 = 2 * pi * k / 3 + .25
    arc_ = [a0 + 1.35 * i / 6 for i in range(7)]
    on = lambda a, r, z: C + V((cos(a) * r, sin(a) * r, z))
    sheet([[(on(a, .46, z), V((cos(a), sin(a), 0))) for z in (-.09, .06)] for a in arc_], GOLD, crown, .05, False, bevel=.008, **metal)
    for i in (1, 3, 5):
        a = arc_[i]
        hull([on(a - .10, .45, .05), on(a + .10, .45, .05), on(a, .41, .05), on(a, .47, .30 if i == 3 else .20)], BRIGHT, crown, bevel=.006, **metal)
    a = a0 + 1.72
    hull([on(a, .44, -.10), on(a + .09, .50, .02), on(a - .09, .50, .02), on(a, .38, .02), on(a, .46, .17)], GLOW, crown, bevel=0, mat="glow", tone=(.6, 1.05))

ray, _ = finish(ROOT, "MirrorRay", rig, "MirrorRayBody", shadow=.62, strength=2.2)
span = ray.data.vertices
size = {axis: [round(f(v.co[i] for v in span), 3) for f in (min, max)] for i, axis in enumerate("xyz")}
print("SIZE", size)
# In Unity's axes: x right, y up, z ahead.
unity = lambda p: [round(c, 4) for c in (p[0], p[2], p[1])]
(ROOT / "joints.json").write_text(json.dumps({"bones": {b[0]: unity(b[1]) for b in bones}, "relays": {name_of(s): unity(RELAY[s]) for s in (-1, 1)},
                                              "axes": {name_of(s): unity(AXIS[s]) for s in (-1, 1)}, "size": size}, indent=1) + "\n", encoding="utf-8")

if PREVIEW:
    view = Preview(rig, (ray,), (900, 600), line=.02)
    for name, yaw, scale, lift in (("a_front34", 35, 15, .30), ("a_side", 90, 13, .10), ("a_front", 0, 15, .12), ("a_back34", 150, 15, .45), ("a_game", 25, 16, 1.2), ("a_game_back", 200, 16, 1.2), ("a_near", 40, 7, .35), ("a_relay", 125, 5, .5)):
        view.shot(name, yaw, (0, .5 if scale > 8 else 2.2 if "near" in name else -2.2, 1.1), scale, lift)
