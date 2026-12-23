"""Claude's Ramkin: a small cousin of the Clockhorn Ram, with its own skeleton and clips.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Cream shell plates over dark root sinew, a violet core in the open ribs, gold joints, two gold spiral horns with a clock
wheel in each, and snow lying on it. It follows docs/gameplay/highmarch/02-ram.png and docs/splashart/15-highmarch-tangle.png.
Writes Ramkin.fbx, Ramkin_Animations.fbx, Ramkin.materials.json and Ramkin.blend. 1.1 m at the shoulder.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[k]) for k in (1, 2)]
from foekit import *

ROOT = Path(__file__).resolve().parent
start("RK", "c8a2ff", 15)
CREAM, GOLD, BRONZE, BRIGHT = lin("efe5d6"), lin("c79c50"), lin("80592f"), lin("f1d48c")
SINEW, DARK, HOOF, SNOW, FROST, VIOLET = lin("5e3d33"), lin("33211f"), lin("4a3530"), lin("f6faff"), lin("bcd6f2"), lin("8a52e6")
metal = dict(bevel=.004, tone=(.66, 1.10), edge=.18, jitter=.04)
plate_ = dict(bevel=.005, tone=(.76, 1.05), edge=.10, jitter=.02)
bark = lambda p: SINEW * (1 + .75 * noise.noise(V((p.x * 16, p.y * 7, p.z * 16))))
ivory = lambda p: CREAM * (.97 + .14 * noise.noise(p * 6))
worn = lambda tint, size=14: (lambda p: tint * (1 + .35 * noise.noise(p * size)))

# ---- skeleton -------------------------------------------------------------------------------------------------------
HUB, WAIST, NECK, SKULL = V((0, .05, .80)), V((0, -.06, .84)), V((0, .46, .93)), V((0, .74, 1.13))
LEGS = {}
for n, h, k, s in (("f", (.170, .33, .80), (.215, .375, .455), (.205, .345, .125)), ("b", (.165, -.40, .82), (.205, -.585, .450), (.200, -.480, .125))):
    for side, q in (("r", 1), ("l", -1)):
        LEGS[n + side] = tuple(V((q * v[0], v[1], v[2])) for v in (h, k, s))
F, U = V((0, .76, -.65)).normalized(), V((0, .65, .76)).normalized()     # along the muzzle, and up from the brow
on_head = lambda x, d, h: SKULL + X * x + F * d + U * h

# A horn is a spiral on a leaning, slightly conical plane: it leaves the brow, goes up, back, under and in.
TURNS, FIRST, GROW = 1.95, radians(14), .170
def horn_plane(s):
    n = V((s * cos(radians(24)), 0, sin(radians(24))))
    return n, V((-s * sin(radians(24)), 0, cos(radians(24))))
HORN = {"r": on_head(.082, -.010, .075), "l": on_head(-.082, -.010, .075)}
RADIUS = .275
def spiral(s, a, out=0.):
    """a: radians round from the brow. Gives the middle of the horn and its thickness."""
    n, up = horn_plane(s)
    r = RADIUS * math.exp(-GROW * a)
    c = EYE_OF[s]
    leave = 1 - max(0, 1 - a / 2.3) ** 2
    return c + Y * cos(FIRST + a) * r + up * sin(FIRST + a) * r + n * (.012 * a + out) - X * s * (.105 * (1 - leave)), .070 * math.exp(-.125 * a)
EYE_OF = {}
for s in (1, -1):
    n, up = horn_plane(s)
    base = HORN["r" if s > 0 else "l"]
    EYE_OF[s] = base + X * s * .105 - Y * cos(FIRST) * RADIUS - up * sin(FIRST) * RADIUS

bones = [("root", (0, 0, 0), (0, 0, .2), None), ("body", HUB, HUB + Y * .3, "root"), ("rump", WAIST, WAIST - Y * .35, "body"),
         ("neck", NECK, SKULL, "body"), ("head", SKULL, SKULL + F * .36, "neck"),
         ("tail_1", (0, -.60, .90), (0, -.76, .84), "rump"), ("tail_2", (0, -.76, .84), (0, -.90, .66), "tail_1")]
for q, s in (("r", 1), ("l", -1)):
    n, _ = horn_plane(s)
    bones += [(f"horn_{q}", HORN[q], HORN[q] + Z * .1, "head"), (f"coil_{q}", EYE_OF[s], EYE_OF[s] + n * .1, f"horn_{q}")]
for n, (h, k, s) in LEGS.items():
    bones += [(f"leg_{n}_a", h, k, "body" if n[0] == "f" else "rump"), (f"leg_{n}_b", k, s, f"leg_{n}_a"), (f"leg_{n}_c", s, s - Z * .1, f"leg_{n}_b")]
rig = skeleton(bones)

trunk = lambda p: mix({"rump": 1}, {"body": 1}, ramp(p.y, -.17, .07))
throat = lambda p: mix(mix({"body": 1}, {"neck": 1}, ramp(p.y + (p.z - .93) * .6, .42, .56)), {"head": 1}, ramp(p.y + (p.z - 1.) * .8, .70, .83))
brow, rump, chest = only("head"), only("rump"), only("body")

# ---- the barrel -----------------------------------------------------------------------------------------------------
GIRTH = ((-.66, .070, .080, .885), (-.56, .165, .180, .865), (-.40, .205, .225, .855), (-.18, .165, .185, .845), (.02, .155, .175, .840), (.20, .190, .220, .845), (.36, .215, .250, .860), (.50, .165, .200, .885), (.60, .070, .090, .905))
def hide(th, y, out=0.):
    """th: degrees from the spine down its right side. Gives point and normal."""
    y = max(GIRTH[0][0], min(GIRTH[-1][0], y))
    a, b = next((a, b) for a, b in zip(GIRTH, GIRTH[1:]) if y <= b[0])
    t = ramp(y, a[0], b[0])
    t = t * t * (3 - 2 * t)
    w, h, c = (lerp(a[k], b[k], t) for k in (1, 2, 3))
    s, k = sin(radians(th)), cos(radians(th))
    n = V((s / w, 0, k / h)).normalized()
    return V((s * w, y, c + k * h)) + n * out, n

GAP = (-.150, .125)
for lo, hi in ((-.62, GAP[0]), (GAP[1], .57)):
    rings([[hide(th, y, -.035)[0] for th in range(0, 360, 36)] for y in steps(lo, hi, 4)], DARK, trunk, bevel=0)
# Root sinew wound round the barrel; every third strand crosses the gap, bowed out round the core.
for i in range(18):
    th0, twist, across = i * 20 + random.uniform(-5, 5), random.uniform(38, 70) * (1 if i % 2 else -.55), i % 3 == 0
    fat = random.uniform(.021, .033)
    spans = [(-.64, .58)] if across else [(-.64, GAP[0] + random.uniform(-.01, .03)), (GAP[1] - random.uniform(-.01, .03), .58)]
    for lo, hi in spans:
        path = [hide(th0 + twist * y * 1.4, y, -.012 + .030 * math.exp(-(y / .10) ** 2) * across + .010 * sin(y * 17 + i))[0] for y in steps(lo, hi, 12 if across else 6)]
        ends = [fat * (.55 if k in (0, len(path) - 1) else 1) * (.72 if across and GAP[0] < p.y < GAP[1] else 1) for k, p in enumerate(path)]
        tube(path, ends, bark, trunk, n=6, rough=.08, bevel=0, tone=(.60, 1.15))
# The core, in two tilted gold rings.
CORE = V((0, -.012, .845))
ball(CORE, .118, GLOW, chest, 10, mat="glow", tone=(1, 1), jitter=0)
for k in range(5):
    ax, u, w = frame_of(V((sin(k * 2.4), cos(k * 1.7), cos(k * 2.9) + .3)))
    tube([CORE + (u * cos(t) + w * sin(t)) * (.123 + .006 * sin(3 * t)) + ax * .05 * sin(t * 1.5 + k) for t in steps(0, 4.6, 14)], [.013 * sin(pi * (j + .6) / 15.2) + .002 for j in range(15)], VIOLET, chest, n=4, bevel=0, tone=(.8, 1.15))
for axis, r in (((.3, 1, .2), .142), ((1, .1, .5), .134)):
    band(CORE, axis, r - .010, r + .006, .009, BRIGHT, chest, 16, bevel=.002)

# ---- the shell: plates over shoulders and hips, chipped at their edges, with gold drawn on them ----------------------------
chips = {}
def chip(key, k, size):
    return chips.setdefault((key, k), size * random.uniform(-1, 1))
def flank(s, front, back, top, low, key, out, points=()):
    """One side's plate. front/back: y of its edges by how far down it is (0 to 1); points push the hind edge out into fangs."""
    rows = steps(0, 1, 7)
    def ys(v):
        i = round(v * 7)
        y0, y1 = back(v) + chip(key + "b", i, .018) - (points[i] if points else 0), front(v) + chip(key + "f", i, .012)
        return [y0 + (y1 - y0) * k / 7 for k in range(8)]
    def at(v, y):
        flare = .020 * v
        return hide(s * lerp(top, low, v), y, out + flare)
    patch(at, rows, ys, ivory, trunk, .024, holes=(), **plate_)
def inlay(s, line, wide=.0065, out=.0, tint=GOLD, closed=False):
    """A raised gold line over the shell: points of (degrees down the side, y)."""
    if not closed:
        # Rounded through its points.
        q = [V((a, b * 260, 0)) for a, b in line]
        q = [q[0] * 2 - q[1]] + q + [q[-1] * 2 - q[-2]]
        line = [(c.x, c.y / 260) for i in range(1, len(q) - 2) for c in [.5 * (2 * q[i] + (q[i + 1] - q[i - 1]) * t + (2 * q[i - 1] - 5 * q[i] + 4 * q[i + 1] - q[i + 2]) * t * t + (3 * q[i] - q[i - 1] - 3 * q[i + 1] + q[i + 2]) * t ** 3) for t in (0, .33, .67)]] + [line[-1]]
    pts = [hide(s * th, y, out)[0] for th, y in line]
    tube(pts + ([pts[0]] if closed else []), [wide] * (len(pts) + closed), tint, trunk, n=4, bevel=0, tone=(.80, 1.1), edge=0)

ring_on = lambda th, y, r, n=14: [(th + cos(a) * r * 260, y + sin(a) * r) for a in [2 * pi * k / n for k in range(n)]]
for s in (-1, 1):
    # Shoulder: wide over the leg, drawn back into three points.
    flank(s, lambda v: .555 - .10 * v ** 2, lambda v: .165 + .03 * sin(v * 9), 6, 104, f"sh{s}", .046, points=(0, .010, .055, .005, .085, .015, .060, .0))
    inlay(s, [(12, .50), (30, .47), (52, .40), (66, .33), (72, .25)], out=.057)
    inlay(s, ring_on(38, .315, .050), out=.056, closed=True)
    inlay(s, [(52, .315), (70, .30), (84, .36), (92, .42)], out=.060)
    # Hip: a rounder plate with a curl on it.
    flank(s, lambda v: -.165 - .05 * v ** 2, lambda v: -.555 + .05 * v, 6, 100, f"hp{s}", .046, points=(0, .020, .0, .045, .005, .060, .010, .0))
    inlay(s, [(16, -.21), (34, -.24), (52, -.31), (62, -.40), (56, -.475), (40, -.48), (32, -.41), (38, -.355), (47, -.37)], out=.056)
    # Rib plates under the gap, hanging from the belly.
    for y, low, w in ((.070, 158, .046), (-.020, 160, .050), (-.112, 156, .044)):
        patch(lambda v, u, y=y, w=w: hide(s * v, y + u * w * (1 - .55 * ramp(118 - v, 0, 20) * (v < 118)), .030), steps(98, low, 4), (-1, -.4, .4, 1), ivory, trunk, .018, **plate_)
# Scales down the spine, leaving the core bare to the sky.
for y, w, th in ((.50, .075, 20), (.40, .090, 24), (.29, .085, 22), (-.24, .085, 22), (-.36, .090, 22), (-.47, .080, 20)):
    patch(lambda u, v, y=y, w=w, th=th: (lambda p, n: (p + n * (.018 * (1 - abs(u)) - .020 * v), n))(*hide(u * th, y + v * w * (1 - .45 * abs(u) ** 2 * (v < 0)), .066)), steps(-1, 1, 4), (-1, 0, .8), ivory, trunk, .022, **plate_)
# A breastplate with a gold boss.
hull([V((sx * x, y, z)) for x, y, z in ((.120, .500, .990), (.145, .470, .880), (.075, .520, .730), (.014, .575, .690), (.035, .600, .960), (.036, .605, .850), (.10, .54, 1.01)) for sx in (-1, 1)], ivory, chest, **{**plate_, "bevel": .010})
lathe((0, .595, .890), (0, 1, -.08), ((0, .052), (.014, .050), (.020, .036), (.030, .030)), worn(GOLD), chest, 10, **metal)

# Snow lying along the back, in drifts.
def drift(places, tint=SNOW, weight=trunk, low=.055):
    for th, y, wide, high in places:
        under = [hide(th + cos(a) * wide * 215, y + sin(a) * wide * 1.25, low) for a in [2 * pi * k / 11 for k in range(11)]]
        mid = [hide(th + cos(a) * wide * 160, y + sin(a) * wide * .95, low + high * .72 * random.uniform(.85, 1.1)) for a in [2 * pi * k / 9 for k in range(9)]]
        top = [hide(th + cos(a) * wide * 80, y + sin(a) * wide * .45, low + high) for a in [2 * pi * k / 6 for k in range(6)]]
        hull([p for p, _ in under + mid + top], tint, weight, bevel=.006, tone=(.86, 1.02), edge=.02, jitter=.015)
drift(((-8, .43, .085, .040), (14, .33, .075, .036), (-20, .26, .050, .026), (6, -.30, .085, .040), (-16, -.40, .080, .036), (22, -.44, .055, .028), (2, .52, .050, .024)))
# Icicles under the plates.
for s in (-1, 1):
    for th, y, long in ((101, .43, .085), (103, .36, .055), (103, .28, .10), (99, -.27, .070), (98, -.36, .105), (98, -.45, .06)):
        p, _ = hide(s * th, y, .055)
        tube([p + Z * .02, p - Z * long * .5, p - Z * long], (.014, .009, .001), FROST, trunk, n=5, bevel=0, tone=(.85, 1.1))

# ---- tail: a hank of roots --------------------------------------------------------------------------------------------
tail = lambda p: mix(mix({"rump": 1}, {"tail_1": 1}, ramp(-p.y, .58, .66)), {"tail_2": 1}, ramp(-p.y, .73, .83))
for i in range(9):
    a = 2 * pi * i / 9
    off = V((cos(a) * .045, 0, sin(a) * .045))
    end = V((cos(a) * .085 + random.uniform(-.03, .03), -.90 - random.uniform(0, .10), .62 + sin(a) * .08 - random.uniform(0, .12)))
    tube([V((0, -.55, .905)) + off, V((0, -.67, .905)) + off * .9, V((0, -.78, .82)) + off * 1.1, end.lerp(V((0, -.80, .80)), .35), end], (.026, .024, .021, .015, .003), bark, tail, n=5, rough=.08, bevel=0, tone=(.60, 1.15))
band((0, -.655, .905), (0, 1, .15), .050, .078, .018, worn(GOLD), only("tail_1"), 10, **metal)

# ---- neck -------------------------------------------------------------------------------------------------------------
tube([V((0, .42, .90)), V((0, .56, 1.0)), SKULL], (.125, .095, .070), DARK, throat, n=9, bevel=0)
for i in range(11):
    a = 2 * pi * i / 11
    def cord(t, a=a):
        c = V((0, .43, .92)).lerp(SKULL + Y * .01, t) + V((0, -.02, .05)) * sin(pi * t)
        r = lerp(.152, .086, t ** .8)
        b = a + t * 1.3
        return c + X * cos(b) * r + V((0, -.56, .83)) * sin(b) * r
    tube([cord(t) for t in steps(0, 1, 5)], [random.uniform(.026, .034) * (1 - .25 * t) for t in steps(0, 1, 5)], bark, throat, n=6, rough=.07, bevel=0, tone=(.60, 1.15))
for t, w, long in ((.18, .105, .085), (.45, .095, .080), (.72, .085, .075)):
    # Three plates down the mane.
    c = V((0, .43, .92)).lerp(SKULL, t) + V((0, -.62, .78)) * lerp(.175, .125, t)
    d = (SKULL - V((0, .43, .92))).normalized()
    up = V((0, -.56, .83))
    grid = [[(c + X * u * w + d * v * long - up * (abs(u) ** 2 * .060) + up * (.016 if v < 0 else 0) - d * (abs(u) * .02 if v < 0 else 0), (up + X * u * .8).normalized()) for v in (-1, 0, .8)] for u in steps(-1, 1, 4)]
    sheet(grid, ivory, throat, .020, False, **plate_)
drift_at = lambda c, r, h, weight: hull([V(c) + V((cos(a) * r * k, sin(a) * r * k, h * j)) for k, j in ((1, 0), (.8, .6), (.4, 1)) for a in [2 * pi * q / 9 + k for q in range(9)]], SNOW, weight, bevel=.005, tone=(.86, 1.02), edge=.02, jitter=.015)
drift_at((.01, .50, 1.165), .070, .040, throat)

# ---- head: a long pale wedge ------------------------------------------------------------------------------------------
oval_h = lambda d, w, h, lift=0., n=10: [on_head(cos(a) * w, d, lift + sin(a) * h) for a in [2 * pi * (k + .5) / n for k in range(n)]]
rings([oval_h(d, w, h, l) for d, w, h, l in ((-.115, .060, .060, .000), (-.060, .098, .096, .004), (.030, .100, .100, .000), (.110, .080, .084, -.010), (.190, .060, .066, -.020), (.275, .050, .056, -.026), (.335, .044, .046, -.030), (.360, .026, .028, -.032))], ivory, brow, bevel=.004, tone=(.76, 1.05), edge=.08)
# A ridge from brow to nose, cheek plates, a dark mouth and nostrils.
hull([on_head(sx * w, d, h) for w, d, h in ((.030, -.02, .108), (.044, .07, .102), (.024, .20, .056), (.010, .30, .034), (.014, .06, .118), (.008, .20, .066)) for sx in (-1, 1)], ivory, brow, **{**plate_, "edge": .16})
for s in (-1, 1):
    hull([on_head(s * x, d, h) for x, d, h in ((.100, -.055, .020), (.108, .005, -.010), (.092, .090, -.050), (.074, .120, -.078), (.085, -.030, -.085), (.105, .020, -.060), (.070, .04, -.095))], ivory, brow, **{**plate_, "edge": .16})
    # The eye: a slanting violet slit in a dark socket.
    socket = [(.088, .010, .050), (.098, .048, .030), (.078, .112, .012), (.076, .108, .030), (.086, .055, .058)]
    hull([on_head(s * (x + o), d, h) for x, d, h in socket for o in (-.02, .003)], DARK * .6, brow, bevel=0)
    hull([on_head(s * (x * 1.0 + o), d, h) for x, d, h in ((.093, .024, .044), (.0975, .050, .034), (.083, .100, .018), (.084, .096, .026), (.092, .056, .048)) for o in (-.01, .0085)], GLOW, brow, bevel=0, mat="glow", tone=(1, 1), jitter=0)
    hull([on_head(s * x, d, h) for x, d, h in ((.036, .325, -.012), (.047, .300, -.020), (.044, .322, -.030), (.030, .345, -.022))], DARK, brow, bevel=0)
    tube([on_head(s * .050, .200, -.066), on_head(s * .047, .270, -.062), on_head(s * .034, .340, -.052)], (.004, .006, .003), DARK, brow, n=4, bevel=0)
    # Ears, laid out and back under the horns.
    grid = []
    for t in steps(0, 1, 4):
        c = on_head(s * (.092 + .150 * t), -.050 - .050 * t, .030 - .040 * t * t)
        w = .042 * sin(pi * (.18 + .82 * t) ** .8) + .002
        grid.append([(c + F * w * v + U * (.016 * abs(v)), (U + F * v * .5).normalized()) for v in (-1, 0, 1)])
    sheet(grid, ivory, brow, .012, False, tone=(.74, 1.04))
    tube([on_head(s * .055, -.015, .100), on_head(s * .068, .040, .088), on_head(s * .066, .115, .062), on_head(s * .046, .190, .046), on_head(s * .044, .260, .030)], (.004, .006, .006, .005, .002), GOLD, brow, n=4, bevel=0, tone=(.8, 1.1))
band(on_head(0, .035, .112), U, .021, .031, .008, GOLD, brow, 12, bevel=.002)
for i in range(6):
    # A small beard of rootlets.
    a = (i - 2.5) * .5
    tube([on_head(sin(a) * .040, .140 + .02 * (i % 2), -.075), on_head(sin(a) * .050, .135, -.13), on_head(sin(a) * .035, .15 + .02 * (i % 3), -.175 - .03 * (i % 2))], (.013, .010, .001), bark, brow, n=5, bevel=0, tone=(.6, 1.15))
c = on_head(0, -.060, .098)
hull([c + X * cos(a) * r * 1.15 + F * sin(a) * r + U * h for r, h in ((.062, -.016), (.052, .022), (.024, .038)) for a in [2 * pi * k / 9 + r for k in range(9)]], SNOW, brow, bevel=.005, tone=(.86, 1.02), edge=.02, jitter=.015)

# ---- horns --------------------------------------------------------------------------------------------------------------
def horn_ring(s, a, grow=1., n=9, out=0.):
    c, r = spiral(s, a, out)
    d = (spiral(s, a + .02, out)[0] - spiral(s, a - .02, out)[0]).normalized()
    side, _ = horn_plane(s)
    side = (side - d * side.dot(d)).normalized()
    v = d.cross(side)
    # Deeper than wide, with a keel along the outer edge.
    out = (c - EYE_OF[s]).normalized()
    v = v if v.dot(out) > 0 else -v
    return [c + (side * cos(q) * .88 + v * (sin(q) * (1.12 if sin(q) > .9 else 1.))) * r * grow for q in [2 * pi * k / n + pi / 2 for k in range(n)]]
whole, inner = 2 * pi * TURNS, 2 * pi * .98
for s, q in ((1, "r"), (-1, "l")):
    horn, coil = only(f"horn_{q}"), only(f"coil_{q}")
    a, k = -.10, 0
    while a < whole - .05:
        # Overlapping segments, each a little prouder at its near end.
        long = .335 + .10 * (a / whole)
        b = min(whole, a + long)
        part = horn if b <= inner + .02 else coil
        tint = GOLD * (1.06 if k % 2 else .90)
        if part is horn or a >= inner - .02:
            rings([horn_ring(s, a, .90), horn_ring(s, a + .015, 1.08), horn_ring(s, lerp(a, b, .55), 1.03), horn_ring(s, b + .04, .90)], worn(tint, 11), part, **{**metal, "bevel": 0})
        a, k = b, k + 1
    # The collar where the still part ends, and the tip of the coil.
    rings([horn_ring(s, inner - .05, 1.02), horn_ring(s, inner - .04, 1.28), horn_ring(s, inner + .06, 1.28), horn_ring(s, inner + .07, 1.0)], BRIGHT, horn, **metal)
    # The cuff on the brow.
    rings([horn_ring(s, -.12, 1.05), horn_ring(s, -.10, 1.26), horn_ring(s, .06, 1.24), horn_ring(s, .08, 1.05)], worn(BRONZE), brow, **metal)
    # The clock wheel behind the coil: a toothed rim, eight spokes and a hub, turning with it.
    n, up = horn_plane(s)
    c = EYE_OF[s] - n * .030
    at = lambda r, t, h: c + (Y * cos(t) + up * sin(t)) * r + n * h
    rim = [2 * pi * j / 24 for j in range(24)]
    rings([[at(.166 + (.020 if j % 4 < 2 else 0), t, -.010) for j, t in enumerate(rim)], [at(.166 + (.020 if j % 4 < 2 else 0), t, .010) for j, t in enumerate(rim)],
           [at(.140, t, .010) for t in rim], [at(.140, t, -.010) for t in rim]], BRONZE * 1.15, coil, closed=True, bevel=0, smooth=False, tone=(.66, 1.15))
    for j in range(8):
        t = 2 * pi * j / 8
        tube([at(.030, t, 0), at(.090, t + .12, 0), at(.148, t + .06, 0)], (.0105, .0080, .0095), BRONZE * 1.25, coil, n=5, bevel=0)
    lathe(c, n, ((-.022, .034), (.020, .034), (.034, .026), (.044, .012)), worn(BRIGHT), coil, 9, **metal)
    for a0, a1, wide in ((.85, 1.55, .80), (1.9, 2.35, .62)):
        # Snow along the top.
        n_ = 6
        crest = []
        for j, a in enumerate(steps(a0, a1, n_)):
            c, r = spiral(s, a)
            out, k = ((c - EYE_OF[s]) - horn_plane(s)[0] * (c - EYE_OF[s]).dot(horn_plane(s)[0])).normalized(), sin(pi * (j + .35) / (n_ + .7))
            out = (out + Z * .5).normalized()
            side = out.cross((spiral(s, a + .02)[0] - c).normalized()).normalized()
            crest.append([c + (out * cos(t) + side * sin(t) * wide) * r * (1.02 + (.42 * k if abs(t) < 1.2 else 0)) for t in (-1.35, -.8, 0, .8, 1.35)])
        rings(crest, SNOW, horn, bevel=0, tone=(.88, 1.02), jitter=.015)

# ---- legs ---------------------------------------------------------------------------------------------------------------
def shin(c0, c1, front, r0, r1, weight, spur):
    """Armour round the front of a leg, chipped at both ends."""
    d, _, _ = frame_of(c1 - c0)
    out = (V(front) - d * V(front).dot(d)).normalized()
    side = d.cross(out)
    grid = []
    for i, a in enumerate(steps(-118, 118, 6)):
        o = out * cos(radians(a)) + side * sin(radians(a))
        lift = (.050 if i == 3 else .022 if i in (1, 5) else 0) * spur
        grid.append([(c0.lerp(c1, t) - (d * lift if t == 0 else V()) + d * ((.030 if i % 2 else 0) if t == 1 else 0) + o * lerp(r0, r1, t) * (1.10 if t == .22 else 1), o) for t in (0, .22, .6, 1)])
    sheet(grid, ivory, weight, .017, False, **plate_)
def disc(c, axis, r, half, weight):
    """A gold joint: a stepped drum with a pin."""
    for q in (-1, 1):
        lathe(c, V(axis) * q, ((0, r * .9), (half * .5, r), (half * .85, r), (half, r * .86), (half, r * .58), (half * .86, r * .54), (half * .86, r * .30), (half * 1.15, r * .24)), worn(GOLD, 20), weight, 12, **metal)
for n, (h, k, s) in LEGS.items():
    a, b, c = (only(f"leg_{n}_{j}") for j in "abc")
    q, front = (1 if h.x > 0 else -1), n[0] == "f"
    # Bundled roots: three over the thigh, two down the shin.
    thigh = .080 if front else .096
    for i in range(6):
        t0 = 2 * pi * i / 6
        d, u, w = frame_of(k - h)
        tube([h + d * -.03 + (u * cos(t0) + w * sin(t0)) * thigh * .62, h.lerp(k, .35) + (u * cos(t0 + .5) + w * sin(t0 + .5)) * thigh * .66, h.lerp(k, .72) + (u * cos(t0 + 1.) + w * sin(t0 + 1.)) * thigh * .46, k + (u * cos(t0 + 1.4) + w * sin(t0 + 1.4)) * .026],
             (thigh * .48, thigh * .46, .030, .020), bark, a, n=6, rough=.07, bevel=0, tone=(.60, 1.15))
    d, u, w = frame_of(s - k)
    for i in range(5):
        t0 = 2 * pi * i / 5
        tube([k + (u * cos(t0) + w * sin(t0)) * .022, k.lerp(s, .4) + (u * cos(t0 + .8) + w * sin(t0 + .8)) * .026, s + (u * cos(t0 + 1.6) + w * sin(t0 + 1.6)) * .024], (.024, .023, .021), bark, b, n=5, rough=.07, bevel=0, tone=(.60, 1.15))
    hip = V((q, 0, 0))
    shin(h.lerp(k, .30) + hip * .012, h.lerp(k, .94), (q * .9, .5 if front else .35, 0), thigh * 1.14, .062, a, 1.4)
    shin(k.lerp(s, .06), k.lerp(s, .86), (q * .35, 1 if front else -.4, 0), .060, .049, b, 1.)
    disc(k, hip, .047, .062, a)
    if front:
        disc(h.lerp(k, .16) + hip * .070, hip, .052, .030, a)
    band(s + Z * .006, s - k, .030, .062, .022, worn(GOLD), b, 10, .2, **metal)
    # A cloven hoof of dark root, flared at the ground.
    for t in (-1, 1):
        hull([s + V((t * x + q * 0, y, z)) for x, y, z in ((.004, -.036, .0), (.044, -.030, .0), (.046, .022, .0), (.004, .036, .0), (.004, -.054, -.125), (.060, -.040, -.125), (.056, .055, -.125), (.022, .082, -.125), (.005, .070, -.125), (.052, .035, -.085), (.014, .066, -.080))],
             lambda p: HOOF * (1 + .5 * noise.noise(V((p.x * 30, p.y * 30, p.z * 6)))), c, bevel=.004, tone=(.62, 1.15))

# ---- poses ---------------------------------------------------------------------------------------------------------------
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0., arch=0., bend=0.,       # the body (pitch: nose up); rump bent down, aside
            neck=0., nyaw=0., head=0., hyaw=0., hroll=0.,                        # neck and head: down, right, tipped right
            horn=0., wind=0., tail=0., twag=0., splay=0.,                        # horns tucked, wheels turned
            **{k + n: 0. for n in LEGS for k in ("fwd_", "up_", "out_", "hoof_", "air_")})   # feet; air=1 hangs from the body
CHAINS = {n: Chain(h, k, s, (0, 1 if n[0] == "f" else -1, 0)) for n, (h, k, s) in LEGS.items()}
def solve(p):
    d = {"root": Matrix()}
    d["body"] = P = move((p["x"], p["y"], p["z"])) @ turn(HUB, -p["yaw"], "Z") @ turn(HUB, p["pitch"], "X") @ turn(HUB, p["roll"], "Y")
    d["rump"] = R = P @ turn(WAIST, -p["bend"], "Z") @ turn(WAIST, p["arch"], "X")
    d["neck"] = P @ turn(NECK, -p["nyaw"], "Z") @ turn(NECK, -p["neck"], "X")
    d["head"] = d["neck"] @ turn(SKULL, -p["hyaw"], "Z") @ turn(SKULL, -p["head"], "X") @ turn(SKULL, p["hroll"], "Y")
    d["tail_1"] = R @ turn(HEAD["tail_1"], -p["tail"], "X") @ turn(HEAD["tail_1"], p["twag"], "Z")
    d["tail_2"] = d["tail_1"] @ turn(HEAD["tail_2"], -p["tail"] * .6, "X") @ turn(HEAD["tail_2"], p["twag"], "Z")
    for q, s in (("r", 1), ("l", -1)):
        n, _ = horn_plane(s)
        d[f"horn_{q}"] = d["head"] @ turn(HORN[q], -p["horn"], "X")
        d[f"coil_{q}"] = d[f"horn_{q}"] @ turn(EYE_OF[s], p["wind"] * s, n)
    for n, (h, k, s) in LEGS.items():
        q, up = (1 if h.x > 0 else -1), P if n[0] == "f" else R
        shift = V((q * (p["splay"] + p["out_" + n]), p["fwd_" + n], p["up_" + n]))
        stood = s + shift
        goal = up.inverted() @ stood.lerp(up @ stood, p["air_" + n])
        a, b, ankle = CHAINS[n].solve(goal)
        if p["air_" + n] == 0 and p["up_" + n] == 0:
            fault("hoof off its mark", (ankle - goal).length)
        d[f"leg_{n}_a"], d[f"leg_{n}_b"] = up @ a, up @ b
        level = (up.to_3x3().to_quaternion().slerp(Matrix.Identity(3).to_quaternion(), 1 - p["air_" + n])).to_matrix().to_4x4()
        d[f"leg_{n}_c"] = move(up @ ankle) @ level @ Matrix.Rotation(radians(-p["hoof_" + n]), 4, "X") @ move(-s)
    return d

every = lambda k, v, legs=LEGS: {k + n: v for n in legs}
FORE, HIND, RIGHT, LEFT = ("fr", "fl"), ("br", "bl"), ("fr", "br"), ("fl", "bl")
make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)

# Move: a high trot. At 3 m/s the ground passes .1 m a frame; each pair of hooves stands for 6 frames of 12.
SPEED, LOOP, STAND = 3., 12, 6
def trot(f):
    out = {}
    for n in LEGS:
        t = (f + (0 if n in ("fr", "bl") else LOOP / 2)) % LOOP
        u = max(0, (t - STAND) / (LOOP - STAND))
        step = SPEED / 30
        out["fwd_" + n] = step * STAND / 2 - step * t if t <= STAND else step * STAND * (EASE["inout"](u) - .5)
        out["up_" + n], out["hoof_" + n] = .125 * sin(pi * u), 38 * sin(pi * min(1, u * 1.35)) * (u < .74)
    a = 2 * pi * f / LOOP
    return {**out, "z": .022 * cos(2 * a - 2.6), "pitch": 1.4 * sin(2 * a), "roll": 1.6 * sin(a), "neck": 5 * cos(2 * a - 1.4), "head": -4 * cos(2 * a - 2.), "tail": 10 * sin(2 * a - 1), "twag": 12 * sin(a), "hroll": 2 * sin(a)}
# Charge: a flat gallop, 10.5 m/s, .35 m a frame: hind hooves strike, then fore; two frames each on the ground.
GALLOP, ROUND = 10.5, 10
def gallop(f):
    out, step = {}, GALLOP / 30
    for n, late in (("bl", 0.), ("br", .8), ("fl", 4.6), ("fr", 5.6)):
        t = (f - late) % ROUND
        if t <= 2:
            y, z, turn_ = step - step * t, 0., 0.
        else:
            u = (t - 2) / (ROUND - 2)
            y, z, turn_ = step * (2 * EASE["inout"](u) - 1), .20 * sin(pi * u) ** .8, 62 * sin(pi * min(1, u * 1.4)) * (u < .714)
        out["fwd_" + n], out["up_" + n], out["hoof_" + n] = y * .92, z, turn_
    a = 2 * pi * f / ROUND
    return {**out, "z": .040 * sin(a - .4), "pitch": 7 * cos(a + .5), "arch": 13 * cos(a - .1), "neck": 6 * cos(a + 1.2), "tail": 16 * sin(a), "wind": 36 * f}
RUN = dict(z=-.075, pitch=-3., neck=34., head=30., horn=22., tail=-46.)

def breathe(f):
    a = 2 * pi * f / 60
    flick = lambda at, n: sin(pi * (f - at) / n) ** 2 if at <= f <= at + n else 0
    return {"z": -.007 + .007 * cos(a), "neck": 3 * sin(a - .6), "tail": 5 * sin(a * 2), "twag": 16 * flick(12, 6) - 16 * flick(18, 6) + 12 * flick(44, 5),
            "hyaw": 15 * flick(20, 22) - 9 * flick(40, 14), "hroll": 7 * flick(24, 12), "up_fl": .085 * flick(46, 6), "fwd_fl": .05 * flick(47, 8), "hoof_fl": 25 * flick(45, 7), "wind": 0}

WOUND = dict(y=-.215, z=-.135, pitch=-7., arch=-6., neck=50., head=34., horn=26., wind=120., tail=26., splay=.035, fwd_br=-.10, fwd_bl=-.02, fwd_fr=.10, fwd_fl=.17)
BRACED = dict(y=-.13, z=-.155, pitch=13., arch=-24., neck=-6., head=12., horn=8., tail=36., splay=.075, wind=0., **every("fwd_", .27, FORE), **every("fwd_", .24, HIND), **every("hoof_", -14., FORE))
def dizzy(f, start_, stop, size=1.):
    """The head goes round and round."""
    k = max(0, min(1, (f - start_) / 5, (stop - f) / 5)) * size
    a = 2 * pi * (f - start_) / 15
    return {"hyaw": 17 * sin(a) * k, "head": 8 * cos(a) * k, "hroll": 15 * sin(a + .9) * k, "nyaw": 9 * sin(a - .5) * k, "roll": 4 * sin(a - .9) * k, "x": .022 * sin(a - 1.) * k}
shake = lambda f, start_, stop: {"hroll": 24 * sin((f - start_) * 1.9) * max(0, sin(pi * (f - start_) / (stop - start_))) if start_ <= f <= stop else 0}
both = lambda *parts: {k: sum(p.get(k, 0) for p in parts) for k in set().union(*parts)}

CLIPS = [
    make("Idle", (0, "line", {}), (60, "line", {}), also=breathe),
    make("Move", (0, "line", dict(z=-.022, neck=-4., head=4., tail=-14.)), (LOOP, "line", {}), also=trot),
    # The head goes down first, the weight goes back; then the horns wind, click and click, and it hangs on its haunches.
    make("Windup", (0, "line", {}), (6, "out", dict(y=-.050, z=-.055, pitch=-4., neck=40., head=26., tail=12., fwd_fl=.05, fwd_br=-.04)),
         (8, "in", dict(neck=43., horn=13., wind=60., y=-.105, z=-.082, head=34., hroll=3.)), (9, "out", dict(horn=11., head=29., hroll=0.)), (12, "line", dict(up_fr=.12, fwd_fr=.09, hoof_fr=30.)),
         (14, "in", dict(WOUND, up_fr=0., hoof_fr=0., horn=29., head=40., hroll=-3.)), (16, "out", dict(horn=25., head=33., hroll=0.)), (21, "inout", WOUND)),
    make("Charge", (0, "line", RUN), (ROUND, "line", {}), also=gallop),
    # Skids on four stiff legs, haunches down; its head swims; it shakes itself.
    make("Recover", (0, "line", dict(BRACED, neck=16., head=20., wind=360.)), (4, "out", dict(BRACED, wind=300.)), (9, "inout", dict(z=-.175, pitch=15., y=-.10, wind=180.)),
         (14, "inout", dict(z=-.070, y=-.02, pitch=4., arch=-6., neck=14., head=4., splay=.050, wind=60., horn=3., tail=6., **every("fwd_", .08), **every("hoof_", 0.))), (22, "inout", dict(neck=18., wind=0., z=-.055)), (30, "inout", BASE),
         also=lambda f: both(dizzy(f, 9, 23, .8), shake(f, 22, 29))),
    # Runs its horns into something hard: they ring, the hindquarters go up behind it, and it sits down seeing stars.
    make("Dazed", (0, "line", dict(RUN, wind=0., **every("fwd_", .05))), (2, "out", dict(y=-.03, z=-.02, pitch=-19., arch=-20., neck=8., head=12., horn=34., wind=-200., tail=50., **every("air_", 1., HIND), **every("up_", .10, HIND), **every("fwd_", .02, FORE))),
         (6, "out", dict(y=-.19, z=.0, pitch=-12., horn=-8., wind=-420., neck=-22., head=-10.)), (11, "in", dict(y=-.24, z=-.235, pitch=30., arch=-30., neck=10., head=18., horn=0., wind=-520., tail=10., splay=.080, **every("air_", 0.), **every("up_", 0.), **every("fwd_", .06, FORE), **every("fwd_", .24, HIND), **every("hoof_", -10., HIND))),
         (14, "spring", dict(z=-.215, pitch=28.)), (42, "line", dict(wind=-700., neck=16.)), (50, "inout", dict(BASE, wind=-720., z=-.04, neck=12.)), (56, "inout", dict(BASE, wind=-720.)),
         also=lambda f: both(dizzy(f, 12, 44, 1.25), shake(f, 44, 53))),
    make("Stagger", (0, "line", {}), (2, "out", dict(y=-.075, z=-.030, pitch=7., neck=-22., head=-14., hroll=12., horn=-6., tail=30., wind=-30.)), (6, "inout", dict(y=-.02, z=-.045, pitch=-4., neck=16., head=12., hroll=-6., horn=4., tail=0., wind=0.)), (12, "spring", BASE)),
    # Thrown up onto its hind legs and round, then down hard.
    make("Stagger_Heavy", (0, "line", {}), (4, "out", dict(y=-.16, z=.065, pitch=34., roll=13., yaw=-14., neck=-26., head=-24., hroll=18., horn=-12., tail=44., wind=-90., **every("air_", 1., FORE), **every("up_", .10, FORE), **every("fwd_", -.06, FORE), **every("hoof_", 40., FORE))),
         (9, "inout", dict(pitch=38., roll=-6., neck=-12., head=6., hroll=-10., fwd_fr=.05)), (13, "in", dict(BASE, y=-.06, z=-.115, pitch=-7., neck=30., head=20., horn=8., splay=.05, wind=-90.)), (20, "spring", dict(BASE, wind=-90.))),
    # The forelegs fold, it goes down on its side, and the horns run down.
    make("Death", (0, "line", {}), (4, "out", dict(z=.03, pitch=12., neck=-24., head=-18., horn=-8., tail=36., wind=-40.)), (11, "in", dict(z=-.300, pitch=-15., arch=6., neck=20., head=22., horn=4., tail=0., wind=-160., roll=8., **every("fwd_", -.20, FORE), **every("up_", .05, FORE), **every("hoof_", 74., FORE))),
         (16, "line", dict(z=-.400, x=-.05, pitch=-6., arch=0., roll=48., neck=6., wind=-290., **every("air_", 1.), **every("up_", .42, RIGHT), **every("up_", .16, LEFT), **every("fwd_", .06), **every("hoof_", 45.))),
         (20, "in", dict(z=-.530, x=-.10, pitch=0., roll=79., neck=2., head=8., hroll=10., tail=-10., wind=-420., **every("up_", .42, RIGHT), **every("up_", .06, LEFT), **every("out_", -.10, RIGHT), **every("hoof_", 30.))),
         (23, "out", dict(z=-.500, roll=72.)), (26, "in", dict(z=-.530, roll=80.)), (44, "out", dict(wind=-780., neck=8., up_fl=-.02, up_bl=.02)), (48, "line", {})),
]
beast, _ = finish(ROOT, "Ramkin", rig, "RamkinBody", actions=CLIPS, strength=2.4)
span = beast.data.vertices
print("SIZE x", [round(f(v.co.x for v in span), 3) for f in (min, max)], "y", [round(f(v.co.y for v in span), 3) for f in (min, max)], "z", [round(f(v.co.z for v in span), 3) for f in (min, max)])
if PREVIEW:
    view = Preview(rig, (beast,), (720, 600))
    snow_ground()
    HIGH = 1.2
    view.pose("Idle", 1)
    only_ = next((a[5:] for a in sys.argv if a.startswith("only=")), None)
    for name, yaw, scale, lift in (("a_front34", 38, 2.0, .35), ("a_side", 90, 2.0, .15), ("a_front", 0, 2.0, .2), ("a_back", 215, 2.0, .45), ("a_high", 60, 2.2, HIGH), ("a_game", 60, 7.5, HIGH)):
        view.shot(name, yaw, (0, .1, .70) if scale < 5 else (0, 0, .3), scale, lift)
    if not only_:
        for name, clip_, frames in (("c_move", "Move", (0, 3, 6, 9)), ("d_windup", "Windup", (6, 9, 12, 14, 21)), ("e_charge", "Charge", (0, 2, 4, 6, 8)), ("f_recover", "Recover", (0, 4, 12, 18, 25)),
                                   ("g_dazed", "Dazed", (2, 6, 11, 22, 30, 48)), ("h_stagger", "Stagger", (2, 6)), ("i_heavy", "Stagger_Heavy", (4, 9, 13)), ("j_death", "Death", (4, 11, 16, 20, 48))):
            for f in frames:
                view.pose(clip_, f + 1)
                view.shot(f"{name}{f:02d}", 78, (0, .1, .62), 2.5, .30)

lowest(rig, beast, CLIPS, -.08)
reopened(ROOT, "Ramkin", ("root", "head", "horn_r", "horn_l", "coil_r"), ("Idle", "Move", "Windup", "Charge", "Recover", "Dazed", "Stagger", "Stagger_Heavy", "Death"))
