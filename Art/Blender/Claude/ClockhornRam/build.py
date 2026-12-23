"""Claude's Clockhorn Ram: Highmarch's boss, a machine animal whose horns are the spring that drives it.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=looks]]
It follows docs/gameplay/highmarch/02-ram.png and docs/splashart/15-highmarch-tangle.png: cream shell plates with gold drawn on
them, dark root sinew, a violet core in the open ribs, two great gold spiral horns with clockwork in them, a broken crown of light.
Writes ClockhornRam.fbx, ClockhornRam_Animations.fbx, ClockhornRam.materials.json and ClockhornRam.blend.
Drawn 1.35 high at the shoulder; the game shows it 2.6 times as large. The Ramkin is its small cousin and shares its joints.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1] / k) for k in (".", "HighmarchFoes")]
from foekit import *

ROOT = Path(__file__).resolve().parent
start("CR", "c8a2ff", 15)
CREAM, GOLD, BRONZE, BRIGHT = lin("efe5d6"), lin("c79c50"), lin("80592f"), lin("f1d48c")
SINEW, DARK, HOOF, SNOW, VIOLET, MOSS = lin("5e3d33"), lin("33211f"), lin("4a3530"), lin("f6faff"), lin("8a52e6"), lin("6f7d4c")
metal = dict(bevel=.004, tone=(.62, 1.12), edge=.20, jitter=.05)
plate_ = dict(bevel=.006, tone=(.74, 1.06), edge=.12, jitter=.02)
bark = lambda p: SINEW * (1 + .8 * noise.noise(V((p.x * 22, p.y * 9, p.z * 22))))
ivory = lambda p: CREAM * (.96 + .13 * noise.noise(p * 5) + .05 * noise.noise(p * 19))
worn = lambda tint, size=14: (lambda p: tint * (1 + .38 * noise.noise(p * size)))
wood = dict(bevel=0, tone=(.55, 1.18))

# ---- skeleton -------------------------------------------------------------------------------------------------------
HUB, WAIST, NECK, SKULL = V((0, .07, .90)), V((0, -.10, .94)), V((0, .56, 1.04)), V((0, .92, 1.17))
LEGS = {}
for n, h, k, s in (("f", (.235, .43, .86), (.285, .500, .490), (.270, .435, .150)), ("b", (.215, -.52, .90), (.270, -.740, .505), (.262, -.605, .150))):
    for side, q in (("r", 1), ("l", -1)):
        LEGS[n + side] = tuple(V((q * v[0], v[1], v[2])) for v in (h, k, s))
F, U = V((0, .74, -.67)).normalized(), V((0, .67, .74)).normalized()     # along the muzzle, and up from the brow
on_head = lambda x, d, h: SKULL + X * x + F * d + U * h

# A horn is a spiral on a leaning, slightly conical plane: it leaves the brow, goes up, back, under and in.
TURNS, FIRST, GROW, RADIUS, THICK, ASIDE = 2.05, radians(-12), .158, .500, .108, .270
def horn_plane(s):
    n = V((s * cos(radians(20)), 0, sin(radians(20))))
    return n, V((-s * sin(radians(20)), 0, cos(radians(20))))
HORN = {"r": on_head(.080, -.015, .075), "l": on_head(-.080, -.015, .075)}
EYE_OF = {}
for s in (1, -1):
    n, up = horn_plane(s)
    EYE_OF[s] = HORN["r" if s > 0 else "l"] + X * s * ASIDE - Y * cos(FIRST) * RADIUS - up * sin(FIRST) * RADIUS
def spiral(s, a, out=0.):
    """a: radians round from the brow. Gives the middle of the horn and its thickness."""
    n, up = horn_plane(s)
    r = RADIUS * math.exp(-GROW * a)
    leave = 1 - max(0, 1 - a / 2.0) ** 2
    return EYE_OF[s] + Y * cos(FIRST + a) * r + up * sin(FIRST + a) * r + n * (.013 * a + out) - X * s * (ASIDE * (1 - leave)), THICK * math.exp(-.115 * a)

OVER = SKULL + V((0, .06, .60))                                          # where the crown hangs
TAIL = [(0, -.84, 1.01), (0, -1.04, .95), (0, -1.21, .76), (0, -1.32, .52)]
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("body", HUB, HUB + Y * .3, "root"), ("rump", WAIST, WAIST - Y * .35, "body"),
         ("neck", NECK, SKULL, "body"), ("head", SKULL, SKULL + F * .36, "neck"), ("crown", OVER, OVER + Z * .1, "head")]
bones += [(f"tail_{i + 1}", TAIL[i], TAIL[i + 1], "rump" if i == 0 else f"tail_{i}") for i in range(3)]
for q, s in (("r", 1), ("l", -1)):
    n, _ = horn_plane(s)
    bones += [(f"horn_{q}", HORN[q], HORN[q] + Z * .1, "head"), (f"coil_{q}", EYE_OF[s], EYE_OF[s] + n * .1, f"horn_{q}")]
for n, (h, k, s) in LEGS.items():
    bones += [(f"leg_{n}_a", h, k, "body" if n[0] == "f" else "rump"), (f"leg_{n}_b", k, s, f"leg_{n}_a"), (f"leg_{n}_c", s, s - Z * .1, f"leg_{n}_b")]
rig = skeleton(bones)

trunk = lambda p: mix({"rump": 1}, {"body": 1}, ramp(p.y, -.24, .06))
throat = lambda p: mix(mix({"body": 1}, {"neck": 1}, ramp(p.y + (p.z - 1.03) * .6, .50, .68)), {"head": 1}, ramp(p.y + (p.z - 1.05) * .8, .84, 1.0))
brow, rump, chest = only("head"), only("rump"), only("body")

# ---- the barrel -----------------------------------------------------------------------------------------------------
GIRTH = ((-.88, .080, .090, 1.000), (-.77, .200, .215, .975), (-.57, .262, .285, .955), (-.31, .212, .235, .940), (-.03, .192, .215, .935), (.22, .245, .275, .940), (.45, .290, .330, .955), (.63, .235, .285, .985), (.78, .100, .130, 1.010))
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

GAP = (-.265, .150)
for lo, hi in ((-.84, GAP[0]), (GAP[1], .74)):
    rings([[hide(th, y, -.045)[0] for th in range(0, 360, 30)] for y in steps(lo, hi, 5)], DARK, trunk, bevel=0)
# Root sinew wound round the barrel in two layers; every fourth strand crosses the gap, bowed out round the core.
for i in range(46):
    th0, twist, across = i * 360 / 46 + random.uniform(-4, 4), random.uniform(34, 66) * (1 if i % 2 else -.6), i % 4 == 0
    fat, deep = random.uniform(.017, .029), -.022 if i % 3 == 0 else -.008
    spans = [(-.85, .75)] if across else [(-.85, GAP[0] + random.uniform(-.02, .05)), (GAP[1] - random.uniform(-.02, .05), .75)]
    for lo, hi in spans:
        path = [hide(th0 + twist * y * 1.3, y, deep + .045 * math.exp(-((y + .055) / .15) ** 2) * across + .011 * sin(y * 15 + i))[0] for y in steps(lo, hi, 15 if across else 7)]
        fats = [fat * (.5 if k in (0, len(path) - 1) else 1) * (.75 if across and GAP[0] < p.y < GAP[1] else 1) for k, p in enumerate(path)]
        tube(path, fats, bark, trunk, n=6, rough=.08, **wood)
# The core: a violet heart in ribbons of light, held in three tilted gold rings.
CORE = V((0, -.055, .945))
ball(CORE, .150, GLOW, chest, 14, mat="glow", tone=(1, 1), jitter=0)
for k in range(8):
    ax, u, w = frame_of(V((sin(k * 2.4), cos(k * 1.7), cos(k * 2.9) + .3)))
    tube([CORE + (u * cos(t) + w * sin(t)) * (.160 + .010 * sin(3 * t)) + ax * .06 * sin(t * 1.5 + k) for t in steps(0, 4.6, 18)], [.013 * sin(pi * (j + .6) / 19.2) + .002 for j in range(19)], VIOLET, chest, n=4, bevel=0, tone=(.8, 1.15))
for axis, r in (((.3, 1, .2), .198), ((1, .1, .5), .186), ((-.6, .5, 1), .176)):
    band(CORE, axis, r - .010, r + .006, .010, BRIGHT, chest, 24, bevel=.002)
for i in range(7):
    # Broken ends of root that reach for it.
    for y, turn_ in ((GAP[0] - .02, 1), (GAP[1] + .02, -1)):
        th = i * 51 + (20 if turn_ > 0 else 0)
        a, b = hide(th, y, -.02)[0], hide(th + 9, y + turn_ * random.uniform(.06, .12), .005)[0]
        tube([a, a.lerp(b, .6) + Z * .012, b], (.020, .013, .002), bark, trunk, n=5, **wood)

# ---- the shell: plates over shoulders and hips, chipped at their edges, with gold drawn on them ----------------------------
chips = {}
def chip(key, k, size):
    return chips.setdefault((key, k), size * random.uniform(-1, 1))
def flank(s, front, back, top, low, key, out, points, thick=.030, flare=.024, tint=ivory):
    """One side's plate. front/back: y of its edges by how far down it is (0 to 1); points push the hind edge out into fangs."""
    m = len(points) - 1
    rows = steps(0, 1, m)
    def ys(v):
        i = round(v * m)
        y0, y1 = back(v) + chip(key + "b", i, .020) - points[i], front(v) + chip(key + "f", i, .014)
        return [y0 + (y1 - y0) * k / 9 for k in range(10)]
    patch(lambda v, y: hide(s * lerp(top, low, v), y, out + flare * v), rows, ys, tint, trunk, thick, holes=(), **plate_)
def rounded(line, scale):
    q = [V((a, b * scale, 0)) for a, b in line]
    q = [q[0] * 2 - q[1]] + q + [q[-1] * 2 - q[-2]]
    return [(c.x, c.y / scale) for i in range(1, len(q) - 2) for c in [.5 * (2 * q[i] + (q[i + 1] - q[i - 1]) * t + (2 * q[i - 1] - 5 * q[i] + 4 * q[i + 1] - q[i + 2]) * t * t + (3 * q[i] - q[i - 1] - 3 * q[i + 1] + q[i + 2]) * t ** 3) for t in (0, .25, .5, .75)]] + [line[-1]]
def inlay(s, line, wide=.0062, out=.0, tint=GOLD, closed=False):
    """A raised gold line over the shell: points of (degrees down the side, y)."""
    line = line if closed else rounded(line, 210)
    pts = [hide(s * th, y, out)[0] for th, y in line]
    tube(pts + ([pts[0]] if closed else []), [wide] * (len(pts) + closed), tint, trunk, n=4, bevel=0, tone=(.80, 1.15), edge=0)
ring_on = lambda th, y, r, n=18: [(th + cos(a) * r * 200, y + sin(a) * r) for a in [2 * pi * k / n for k in range(n)]]
for s in (-1, 1):
    # An older, darker plate under each, then the great one, drawn back into points round the core.
    flank(s, lambda v: .66 - .10 * v ** 2, lambda v: .165 + .02 * sin(v * 9), 14, 126, f"su{s}", .030, (0, .01, .03, .0, .05, .01, .06, .0, .03, .0), tint=lambda p: ivory(p) * .82)
    flank(s, lambda v: .700 - .13 * v ** 2, lambda v: .205 + .035 * sin(v * 9), 5, 106, f"sh{s}", .058, (0, .012, .050, .012, .085, .020, .115, .030, .075, .015, .0))
    inlay(s, [(11, .63), (26, .61), (45, .54), (60, .45), (70, .34), (72, .25)], out=.076)
    inlay(s, [(16, .60), (32, .56), (50, .47), (62, .37), (64, .27)], .0040, out=.075)
    inlay(s, ring_on(34, .395, .058), out=.074, closed=True)
    inlay(s, ring_on(34, .395, .036), .0040, out=.074, closed=True)
    inlay(s, [(46, .395), (62, .40), (74, .47), (86, .56), (98, .58)], out=.080)
    inlay(s, [(74, .47), (84, .44), (94, .47)], .0048, out=.082)
    flank(s, lambda v: -.295 - .05 * v ** 2, lambda v: -.725 + .06 * v, 14, 118, f"hu{s}", .030, (0, .01, .02, .0, .03, .01, .05, .0, .02, .0), tint=lambda p: ivory(p) * .82)
    flank(s, lambda v: -.255 - .06 * v ** 2, lambda v: -.750 + .07 * v, 5, 102, f"hp{s}", .056, (0, .020, .055, .010, .065, .015, .080, .020, .050, .010, .0))
    inlay(s, [(14, -.30), (30, -.33), (46, -.41), (58, -.52), (52, -.62), (37, -.635), (28, -.56), (33, -.485), (42, -.50)], out=.073)
    inlay(s, [(10, -.36), (24, -.40), (20, -.52), (18, -.66)], .0045, out=.072)
    inlay(s, [(58, -.52), (74, -.50), (88, -.42)], .0050, out=.076)
    inlay(s, ring_on(74, -.595, .026), .0045, out=.077, closed=True)
    # Rib plates under the gap, hanging from the belly.
    for y, low, w in ((.118, 158, .042), (.022, 163, .045), (-.078, 163, .045), (-.182, 157, .043)):
        patch(lambda v, u, y=y, w=w: hide(s * v, y + u * w * (1 - .6 * ramp(122 - v, 0, 26) * (v < 122)), .034), steps(94, low, 6), (-1, -.4, .4, 1), ivory, trunk, .020, **plate_)
        lathe(hide(s * 128, y, .050)[0], hide(s * 128, y)[1], ((0, .016), (.008, .016), (.014, .009)), worn(GOLD), trunk, 8, **metal)
    # Pale strips that trail from the hip.
    for th, y, long, fall in ((30, -.70, .52, .10), (52, -.70, .60, .22), (74, -.68, .44, .30)):
        p, n_ = hide(s * th, y, .050)
        rows = [[(p + V((s * (.03 * t + .035 * sin(t * 5 + th)), -long * t, -fall * t ** 1.6 + e * .034 * (1 - .75 * t) + .02 * sin(t * 6 + th))), n_) for e in (-1, 1)] for t in steps(0, 1, 9)]
        sheet(rows, lambda q: ivory(q) * .96, lambda q: mix({"rump": 1}, {"tail_1": 1}, ramp(-q.y, .80, 1.05)), .008, False, tone=(.72, 1.05))
# Scales down the spine, leaving the core bare to the sky.
for y, w, th in ((.66, .070, 19), (.565, .085, 23), (.465, .092, 25), (.365, .090, 24), (.270, .080, 21), (-.335, .085, 22), (-.435, .092, 24), (-.535, .092, 24), (-.635, .085, 22), (-.725, .070, 18)):
    patch(lambda u, v, y=y, w=w, th=th: (lambda p, n: (p + n * (.026 * (1 - abs(u)) - .022 * v), n))(*hide(u * th, y + v * w * (1 - .5 * abs(u) ** 2 * (v < 0)), .084)), steps(-1, 1, 6), (-1, -.2, .8), ivory, trunk, .024, **plate_)
    tube([hide(0, y - w * .7, .128)[0], hide(0, y, .118)[0], hide(0, y + w * .55, .108)[0]], (.004, .008, .004), GOLD, trunk, n=4, bevel=0)
# A breastplate with a gold boss.
hull([V((sx * x, y, z)) for x, y, z in ((.150, .660, 1.09), (.185, .625, .950), (.100, .690, .760), (.018, .750, .700), (.045, .790, 1.05), (.048, .795, .900), (.13, .70, 1.12)) for sx in (-1, 1)], ivory, chest, **{**plate_, "bevel": .012})
lathe((0, .785, .955), (0, 1, -.08), ((0, .070), (.016, .068), (.024, .050), (.024, .036), (.040, .030)), worn(GOLD), chest, 14, **metal)
for a, b in (((0, .795, 1.02), (0, .765, 1.08)), ((0, .795, .89), (0, .757, .76))):
    tube([a, b], (.007, .004), GOLD, chest, n=4, bevel=0)

def heap(places, tint, low):
    """Snow, or moss, lying on its back in drifts."""
    for th, y, wide, high in places:
        under = [hide(th + cos(a) * wide * 180, y + sin(a) * wide * 1.25, low) for a in [2 * pi * k / 11 for k in range(11)]]
        mid = [hide(th + cos(a) * wide * 135, y + sin(a) * wide * .95, low + high * .72 * random.uniform(.85, 1.1)) for a in [2 * pi * k / 9 for k in range(9)]]
        top = [hide(th + cos(a) * wide * 70, y + sin(a) * wide * .45, low + high) for a in [2 * pi * k / 6 for k in range(6)]]
        hull([p for p, _ in under + mid + top], tint, trunk, bevel=.006, tone=(.84, 1.02), edge=.02, jitter=.015)
heap(((-9, .58, .085, .040), (13, .47, .090, .042), (-18, .36, .060, .030), (24, .60, .040, .022), (7, -.42, .095, .044), (-15, -.55, .090, .040), (20, -.62, .060, .030), (-6, -.70, .050, .026)), SNOW, .080)
green = lambda p: MOSS * (1 + .5 * noise.noise(p * 34))
heap(((-26, .50, .034, .018), (28, .40, .030, .016), (38, .24, .026, .016), (-34, .27, .030, .016), (30, -.33, .034, .018), (-28, -.36, .036, .018), (-32, -.66, .030, .016), (34, -.50, .026, .014)), green, .068)

# ---- tail: a hank of roots --------------------------------------------------------------------------------------------
tail = lambda p: mix(mix(mix({"rump": 1}, {"tail_1": 1}, ramp(-p.y, .80, .90)), {"tail_2": 1}, ramp(-p.y, .99, 1.09)), {"tail_3": 1}, ramp(-p.y, 1.16, 1.25))
for i in range(17):
    a = 2.4 * i
    off = V((cos(a) * .060, 0, sin(a) * .060)) * (.4 + .6 * (i % 3) / 2)
    end = V((cos(a) * .16 + random.uniform(-.04, .04), -1.27 - random.uniform(0, .24), .56 + sin(a) * .14 - random.uniform(0, .22)))
    tube([V((0, -.78, 1.01)) + off, V((0, -.92, 1.01)) + off * .95, V((0, -1.05, .93)) + off * 1.15, V((0, -1.16, .80)) + off * 1.5, end.lerp(V((0, -1.18, .76)), .35) + off * .4, end], (.027, .026, .023, .018, .012, .002), bark, tail, n=5, rough=.08, **wood)
for x, r in ((-.915, .092), (-.985, .080)):
    band((0, x, 1.0 + (x + .915) * .3), (0, 1, .15), r - .026, r, .016, worn(GOLD), only("tail_1"), 14, **metal)

# ---- neck -------------------------------------------------------------------------------------------------------------
N0, N1 = V((0, .50, 1.0)), SKULL + Y * .01
tube([N0 - Y * .03, N0.lerp(N1, .5) + V((0, -.02, .04)), SKULL], (.180, .130, .080), DARK, throat, n=10, bevel=0)
for i in range(22):
    a = 2 * pi * i / 22
    def cord(t, a=a, lift=-.010 if i % 3 == 0 else 0):
        c = N0.lerp(N1, t) + V((0, -.02, .05)) * sin(pi * t)
        r = lerp(.215, .098, t ** .8) + lift
        b = a + t * 1.4
        return c + X * cos(b) * r + V((0, -.40, .92)) * sin(b) * r
    tube([cord(t) for t in steps(0, 1, 6)], [random.uniform(.021, .030) * (1 - .25 * t) for t in steps(0, 1, 6)], bark, throat, n=6, rough=.07, **wood)
for t, w, long in ((.10, .130, .090), (.33, .118, .088), (.56, .104, .084), (.78, .088, .074)):
    # Four plates down the mane.
    c = N0.lerp(N1, t) + V((0, -.42, .90)) * lerp(.245, .140, t)
    d, up = (N1 - N0).normalized(), V((0, -.40, .92))
    grid = [[(c + X * u * w + d * v * long - up * (abs(u) ** 2 * .070) + up * (.018 if v < 0 else 0) - d * (abs(u) * .025 if v < 0 else 0), (up + X * u * .8).normalized()) for v in (-1, 0, .8)] for u in steps(-1, 1, 6)]
    sheet(grid, ivory, throat, .022, False, **plate_)
    tube([c + d * v * long + up * (.026 if v < 0 else .012) for v in (-.8, 0, .6)], (.004, .008, .004), GOLD, throat, n=4, bevel=0)

# ---- head: a long pale wedge ------------------------------------------------------------------------------------------
oval_h = lambda d, w, h, lift=0., n=12: [on_head(cos(a) * w, d, lift + sin(a) * h) for a in [2 * pi * (k + .5) / n for k in range(n)]]
rings([oval_h(d, w, h, l) for d, w, h, l in ((-.120, .066, .066, .000), (-.060, .106, .104, .004), (.030, .108, .108, .000), (.115, .086, .090, -.010), (.200, .064, .070, -.022), (.300, .052, .058, -.030), (.375, .046, .048, -.035), (.402, .027, .029, -.037))], ivory, brow, bevel=.004, tone=(.74, 1.06), edge=.08)
hull([on_head(sx * w, d, h) for w, d, h in ((.032, -.02, .116), (.048, .07, .110), (.027, .21, .062), (.011, .33, .034), (.015, .06, .128), (.009, .21, .073)) for sx in (-1, 1)], ivory, brow, **{**plate_, "edge": .16})
for s in (-1, 1):
    hull([on_head(s * x, d, h) for x, d, h in ((.108, -.060, .024), (.118, .005, -.010), (.100, .095, -.054), (.080, .135, -.086), (.092, -.032, -.094), (.114, .020, -.066), (.076, .04, -.106))], ivory, brow, **{**plate_, "edge": .16})
    hull([on_head(s * x, d, h) for x, d, h in ((.076, .150, -.030), (.066, .260, -.046), (.055, .330, -.052), (.070, .170, -.078), (.052, .310, -.076), (.082, .160, -.055))], ivory, brow, **{**plate_, "edge": .14})
    # The eye: a slanting violet slit in a dark socket.
    hull([on_head(s * (x + o), d, h) for x, d, h in [(.095, .010, .054), (.106, .050, .033), (.084, .120, .012), (.082, .116, .033), (.093, .058, .063)] for o in (-.02, .003)], DARK * .6, brow, bevel=0)
    hull([on_head(s * (x + o), d, h) for x, d, h in ((.101, .024, .048), (.1055, .053, .037), (.090, .108, .019), (.091, .104, .028), (.100, .060, .052)) for o in (-.01, .0085)], GLOW, brow, bevel=0, mat="glow", tone=(1, 1), jitter=0)
    hull([on_head(s * x, d, h) for x, d, h in ((.038, .360, -.014), (.049, .332, -.022), (.046, .356, -.034), (.031, .384, -.026))], DARK, brow, bevel=0)
    tube([on_head(s * .054, .220, -.074), on_head(s * .049, .300, -.070), on_head(s * .035, .378, -.060)], (.004, .006, .003), DARK, brow, n=4, bevel=0)
    # Ears, laid out and back under the horns.
    grid = []
    for t in steps(0, 1, 6):
        c = on_head(s * (.098 + .165 * t), -.050 - .055 * t, .020 - .050 * t * t)
        w = .046 * sin(pi * (.18 + .82 * t) ** .8) + .002
        grid.append([(c + F * w * v + U * (.018 * abs(v)), (U + F * v * .5).normalized()) for v in (-1, 0, 1)])
    sheet(grid, ivory, brow, .012, False, tone=(.74, 1.04))
    for line, wide in (([(.060, -.015, .110), (.073, .040, .097), (.072, .120, .069), (.050, .200, .051), (.046, .285, .034)], (.0042, .006, .006, .0048, .0018)), ([(.100, .000, -.010), (.106, .060, -.034), (.092, .110, -.060)], (.0027, .0045, .0022))):
        tube([on_head(s * x, d, h) for x, d, h in line], wide, GOLD, brow, n=4, bevel=0, tone=(.8, 1.15))
band(on_head(0, .035, .122), U, .024, .035, .009, GOLD, brow, 16, bevel=.002)
for i in range(11):
    # A beard of rootlets.
    a = (i - 5) * .28
    chin = on_head(sin(a) * .046, .165 + .03 * (i % 2), -.075)
    tube([chin, chin + V((sin(a) * .014, .012, -.075)), chin + V((-sin(a) * .010, -.012, -.135 - .035 * (i % 3)))], (.013, .010, .001), bark, brow, n=5, **wood)

# The broken crown: five shards of light that hang above its brow.
for k, (a, tall, lean) in enumerate(((-2.45, .11, -6), (-1.55, .15, 8), (-.72, .20, -4), (.05, .24, 3), (.85, .17, 6), (1.75, .13, -9))):
    at = lambda b, r, h: OVER + X * sin(b) * r * 1.05 + V((0, cos(b) * r, h + .03 * (k % 2) + .02 * sin(k * 2.2)))
    lean_ = radians(lean) * .5
    pts = [at(a - .34, .175, -.030), at(a + .34, .175, -.030), at(a - .30, .180, .034), at(a + .32, .180, .028), at(a - .13 + lean_, .182, tall * .62), at(a + .10 + lean_, .182, tall * .58), at(a + lean_, .186, tall)]
    hull(pts + [p + (OVER - p) * .07 for p in pts[:6]], VIOLET.lerp(GLOW, .45), only("crown"), bevel=0, mat="glow", tone=(.9, 1.05), jitter=0)

# ---- horns --------------------------------------------------------------------------------------------------------------
def horn_ring(s, a, grow=1., n=11, out=0.):
    c, r = spiral(s, a, out)
    d = (spiral(s, a + .02, out)[0] - spiral(s, a - .02, out)[0]).normalized()
    side, _ = horn_plane(s)
    side = (side - d * side.dot(d)).normalized()
    v, away = d.cross(side), (c - EYE_OF[s]).normalized()
    v = v if v.dot(away) > 0 else -v
    # Deeper than wide, with a keel along the outer edge.
    return [c + (side * cos(q) * .90 + v * (sin(q) * (1.14 if sin(q) > .9 else 1.))) * r * grow for q in [2 * pi * k / n + pi / 2 for k in range(n)]]
whole, inner = 2 * pi * TURNS, 2 * pi * 1.02
for s, q in ((1, "r"), (-1, "l")):
    horn, coil = only(f"horn_{q}"), only(f"coil_{q}")
    n, up = horn_plane(s)
    a, k = -.10, 0
    while a < whole - .05:
        # Overlapping segments, each a little prouder at its near end, with a dark joint between.
        b = min(whole, a + .215 + .10 * (a / whole))
        part = horn if b <= inner + .02 else coil
        if part is horn or a >= inner - .02:
            rings([horn_ring(s, a, .86), horn_ring(s, a + .012, 1.09), horn_ring(s, a + .035, 1.10), horn_ring(s, lerp(a, b, .6), 1.02), horn_ring(s, b + .02, .92), horn_ring(s, b + .03, .84)], worn(GOLD * (1.08 if k % 2 else .90), 10), part, **{**metal, "bevel": 0})
            if part is horn and k % 3 == 1:
                c, r = spiral(s, lerp(a, b, .45))
                lathe(c + n * r * .86, n, ((0, .017), (.008, .017), (.013, .009)), worn(BRIGHT, 20), part, 8, **metal)
        a, k = b, k + 1
    # The collar where the still part ends.
    rings([horn_ring(s, inner - .05, 1.02), horn_ring(s, inner - .04, 1.24), horn_ring(s, inner + .05, 1.24), horn_ring(s, inner + .06, 1.0)], BRIGHT, horn, **metal)
    # The cuffs on the brow.
    for a0, a1, grow, tint in ((-.13, .05, 1.26, BRONZE), (.075, .115, 1.20, BRIGHT)):
        rings([horn_ring(s, a0, 1.05), horn_ring(s, a0 + .015, grow), horn_ring(s, a1, grow - .02), horn_ring(s, a1 + .015, 1.05)], worn(tint), brow, **metal)
    # Clockwork in the open eye of it: a toothed rim with spokes, and a smaller wheel before it, all turning with the coil.
    for off, r, teeth, spokes, thick, tint in ((-.040, .235, 18, 12, .012, BRONZE * 1.15), (-.012, .120, 10, 6, .010, GOLD * .95)):
        c = EYE_OF[s] + n * off
        at = lambda r_, t, h: c + (Y * cos(t) + up * sin(t)) * r_ + n * h
        rim = [2 * pi * j / (teeth * 4) for j in range(teeth * 4)]
        out_ = [r + (.018 if j % 4 < 2 else 0) for j in range(len(rim))]
        rings([[at(o, t, -thick) for o, t in zip(out_, rim)], [at(o, t, thick) for o, t in zip(out_, rim)], [at(r - .022, t, thick) for t in rim], [at(r - .022, t, -thick) for t in rim]], tint, coil, closed=True, bevel=0, smooth=False, tone=(.62, 1.18))
        for j in range(spokes):
            t = 2 * pi * j / spokes
            tube([at(.030, t, 0), at(r * .55, t + .16, 0), at(r - .014, t + .06, 0)], (.011, .0075, .0095), tint * 1.08, coil, n=5, bevel=0)
    lathe(EYE_OF[s] - n * .05, n, ((0, .046), (.050, .046), (.066, .034), (.080, .034), (.092, .014)), worn(BRIGHT), coil, 12, **metal)
    for a0, a1, wide in ((.70, 1.15, .80), (1.45, 1.95, .70), (2.25, 2.55, .50)):
        # Snow along the top.
        crest = []
        for j, a in enumerate(steps(a0, a1, 6)):
            c, r = spiral(s, a)
            out = (c - EYE_OF[s]) - n * (c - EYE_OF[s]).dot(n)
            out, k = (out.normalized() + Z * .5).normalized(), sin(pi * (j + .35) / 6.7)
            side = out.cross((spiral(s, a + .02)[0] - c).normalized()).normalized()
            crest.append([c + (out * cos(t) + side * sin(t) * wide) * r * (1.05 + (.38 * k if abs(t) < 1.2 else 0)) for t in (-1.35, -.8, 0, .8, 1.35)])
        rings(crest, SNOW, horn, bevel=0, tone=(.88, 1.02), jitter=.015)

# ---- legs ---------------------------------------------------------------------------------------------------------------
def shin(c0, c1, front, r0, r1, weight, spur, thick=.020):
    """Armour round the front of a leg, chipped at both ends."""
    d, _, _ = frame_of(c1 - c0)
    out = (V(front) - d * V(front).dot(d)).normalized()
    side = d.cross(out)
    grid = []
    for i, a in enumerate(steps(-116, 116, 8)):
        o = out * cos(radians(a)) + side * sin(radians(a))
        lift = (.070 if i == 4 else .036 if i in (1, 7) else 0) * spur
        grid.append([(c0.lerp(c1, t) - (d * lift if t == 0 else V()) + d * ((.036 if i % 2 else 0) if t == 1 else 0) + o * lerp(r0, r1, t) * (1.10 if t == .22 else 1), o) for t in (0, .22, .6, 1)])
    sheet(grid, ivory, weight, thick, False, **plate_)
    mid = [c0.lerp(c1, t) + out * (lerp(r0, r1, t) * (1.10 if t == .22 else 1) + thick * .62) for t in (.08, .22, .6, .92)]
    tube(mid, (.004, .0075, .0065, .003), GOLD, weight, n=4, bevel=0, tone=(.8, 1.15))
def disc(c, axis, r, half, weight):
    """A gold joint: a stepped drum with a pin and a ring of studs."""
    for q in (-1, 1):
        d, u, w = frame_of(V(axis) * q)
        lathe(c, d, ((0, r * .9), (half * .5, r), (half * .85, r), (half, r * .88), (half, r * .66), (half * .84, r * .62), (half * .84, r * .36), (half * 1.10, r * .30), (half * 1.18, r * .16)), worn(GOLD, 18), weight, 16, **metal)
        for j in range(6):
            t = pi * j / 3
            lathe(c + d * half * .98 + (u * cos(t) + w * sin(t)) * r * .78, d, ((0, .0065), (.004, .0065), (.007, .003)), BRIGHT, weight, 6, **metal)
for n, (h, k, s) in LEGS.items():
    a, b, c = (only(f"leg_{n}_{j}") for j in "abc")
    q, front = (1 if h.x > 0 else -1), n[0] == "f"
    thigh = .108 if front else .124
    tube([h, h.lerp(k, .5), k, k.lerp(s, .5), s], (thigh * .8, thigh * .62, .040, .040, .034), DARK, lambda p, n=n, k=k: mix({f"leg_{n}_b": 1}, {f"leg_{n}_a": 1}, ramp(p.z, k.z - .05, k.z + .05)), n=8, bevel=0)
    for i in range(12):
        # Bundled roots, wound down the bone.
        t0, lift = 2 * pi * i / 12, .90 if i % 3 else .74
        d, u, w = frame_of(k - h)
        tube([h + d * -.04 + (u * cos(t0) + w * sin(t0)) * thigh * lift, h.lerp(k, .35) + (u * cos(t0 + .5) + w * sin(t0 + .5)) * thigh * lift, h.lerp(k, .72) + (u * cos(t0 + 1.) + w * sin(t0 + 1.)) * thigh * .66 * lift, k + (u * cos(t0 + 1.4) + w * sin(t0 + 1.4)) * .042],
             (thigh * .27, thigh * .27, .021, .015), bark, a, n=6, rough=.07, **wood)
    d, u, w = frame_of(s - k)
    for i in range(9):
        t0 = 2 * pi * i / 9
        tube([k + (u * cos(t0) + w * sin(t0)) * .038, k.lerp(s, .4) + (u * cos(t0 + .8) + w * sin(t0 + .8)) * .043, s + (u * cos(t0 + 1.6) + w * sin(t0 + 1.6)) * .038], (.018, .019, .017), bark, b, n=5, rough=.07, **wood)
    hip = V((q, 0, 0))
    shin(h.lerp(k, .26) + hip * .014, h.lerp(k, .95), (q * .9, .5 if front else .35, 0), thigh * 1.18, .078, a, 1.4, .024)
    shin(k.lerp(s, .06), k.lerp(s, .84), (q * .35, 1 if front else -.4, 0), .080, .064, b, 1.)
    disc(k, hip, .064, .084, a)
    if front:
        disc(h.lerp(k, .16) + hip * .100, hip, .070, .040, a)
    for z, r, tint in ((.040, .076, GOLD), (.004, .086, BRONZE * 1.2), (-.022, .080, BRIGHT)):
        band(s + Z * z, s - k, .036, r, .015, worn(tint), b if z > .01 else c, 14, .2, **metal)
    # A cloven hoof of dark root, flared at the ground.
    for t in (-1, 1):
        hull([s + V((t * x, y, z)) for x, y, z in ((.004, -.050, .0), (.060, -.042, .0), (.062, .030, .0), (.004, .050, .0), (.004, -.072, -.15), (.084, -.054, -.15), (.080, .072, -.15), (.030, .112, -.15), (.006, .096, -.15), (.072, .046, -.10), (.018, .090, -.095))],
             lambda p: HOOF * (1 + .55 * noise.noise(V((p.x * 30, p.y * 30, p.z * 6)))), c, bevel=.005, tone=(.60, 1.18))

# ---- poses ---------------------------------------------------------------------------------------------------------------
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0., arch=0., bend=0.,       # the body (pitch: nose up); rump bent down, aside
            neck=0., nyaw=0., head=0., hyaw=0., hroll=0.,                        # neck and head: down, right, tipped right
            horn=0., wind=0., tail=0., twag=0., splay=0., crown=0., spin=0.,     # horns tucked, wheels turned; the crown's height and turn
            **{k + n: 0. for n in LEGS for k in ("fwd_", "up_", "out_", "hoof_", "air_")})   # feet; air=1 hangs from the body
CHAINS = {n: Chain(h, k, s, (0, 1 if n[0] == "f" else -1, 0)) for n, (h, k, s) in LEGS.items()}
def solve(p):
    d = {"root": Matrix()}
    d["body"] = P = move((p["x"], p["y"], p["z"])) @ turn(HUB, -p["yaw"], "Z") @ turn(HUB, p["pitch"], "X") @ turn(HUB, p["roll"], "Y")
    d["rump"] = R = P @ turn(WAIST, -p["bend"], "Z") @ turn(WAIST, p["arch"], "X")
    d["neck"] = P @ turn(NECK, -p["nyaw"], "Z") @ turn(NECK, -p["neck"], "X")
    d["head"] = d["neck"] @ turn(SKULL, -p["hyaw"], "Z") @ turn(SKULL, -p["head"], "X") @ turn(SKULL, p["hroll"], "Y")
    d["crown"] = d["head"] @ move(Z * p["crown"] + OVER) @ Matrix.Rotation(radians(p["spin"]), 4, "Z") @ move(-OVER)
    up = R
    for i in range(3):
        up = d[f"tail_{i + 1}"] = up @ turn(HEAD[f"tail_{i + 1}"], -p["tail"] * (1, .7, .6)[i], "X") @ turn(HEAD[f"tail_{i + 1}"], p["twag"], "Z")
    for q, s in (("r", 1), ("l", -1)):
        n, _ = horn_plane(s)
        d[f"horn_{q}"] = d["head"] @ turn(HORN[q], -p["horn"], "X")
        d[f"coil_{q}"] = d[f"horn_{q}"] @ turn(EYE_OF[s], p["wind"] * s, n)
    for n, (h, k, s) in LEGS.items():
        q, up = (1 if h.x > 0 else -1), P if n[0] == "f" else R
        stood = s + V((q * (p["splay"] + p["out_" + n]), p["fwd_" + n], p["up_" + n]))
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
both = lambda *parts: {k: sum(p.get(k, 0) for p in parts) for k in set().union(*parts)}
def floats(f):
    """The crown never quite hangs still."""
    return {"crown": .016 * sin(2 * pi * f / 60), "spin": 9 * sin(2 * pi * f / 60 + 1)}
def make(name, *keys, also=None):
    return clip(name, BASE, solve, *keys, also=lambda f: both(floats(f), also(f) if also else {}))

def gait(speed, loop, stand_, late, lift, curl):
    """Feet that stand still on ground passing by: speed in units a second, stand_ frames of each loop on the ground."""
    step = speed / 30
    def feet(f):
        out = {}
        for n in LEGS:
            t = (f - late[n] * loop) % loop
            u = max(0, (t - stand_) / (loop - stand_))
            out["fwd_" + n] = step * stand_ / 2 - step * t if t <= stand_ else step * stand_ * (EASE["inout"](u) - .5)
            out["up_" + n], out["hoof_" + n] = lift * sin(pi * u), curl * sin(pi * min(1, u * 1.35)) * (u < .74)
        return out
    return feet
# In the game it is 2.6 times as large: Walk goes 2.6 m/s, Trot 6.5 m/s and Drive 17 m/s.
WALK, TROT, DRIVE = 32, 16, 12
walk_feet = gait(1.0, WALK, 21, dict(bl=0, fl=.25, br=.5, fr=.75), .13, 34)
trot_feet = gait(2.5, TROT, 7, dict(fr=0, bl=0, fl=.5, br=.5), .19, 44)
def walk(f):
    a = 2 * pi * f / WALK
    return {**walk_feet(f), "z": -.030 + .012 * cos(2 * a), "roll": 2.4 * sin(a), "yaw": 1.6 * sin(a + .6), "neck": 9 + 4 * cos(2 * a - 1.), "head": -3 * cos(2 * a - 1.6), "nyaw": -2 * sin(a), "tail": 6 * sin(2 * a), "twag": 9 * sin(a), "hroll": 1.6 * sin(a)}
def trot(f):
    a = 2 * pi * f / TROT
    return {**trot_feet(f), "z": -.026 + .026 * cos(2 * a - 2.6), "pitch": 1.6 * sin(2 * a), "roll": 1.8 * sin(a), "neck": 4 + 5 * cos(2 * a - 1.4), "head": -4 * cos(2 * a - 2.), "tail": -14 + 9 * sin(2 * a - 1), "twag": 9 * sin(a), "hroll": 2 * sin(a)}
def gallop(f):
    out, step = {}, 6.54 / 30
    for n, late in (("bl", 0.), ("br", 1.), ("fl", 5.6), ("fr", 6.8)):
        t = (f - late) % DRIVE
        if t <= 2.4:
            y, z, turn_ = step * 1.6 - step * t, 0., 0.
        else:
            u = (t - 2.4) / (DRIVE - 2.4)
            y, z, turn_ = step * (2.4 * EASE["inout"](u) - .8), .26 * sin(pi * u) ** .8, 62 * sin(pi * min(1, u * 1.4)) * (u < .714)
        out["fwd_" + n], out["up_" + n], out["hoof_" + n] = y * .95, z, turn_
    a = 2 * pi * f / DRIVE
    return {**out, "z": .050 * sin(a - .4), "pitch": 6 * cos(a + .5), "arch": 11 * cos(a - .1), "neck": 5 * cos(a + 1.2), "tail": 12 * sin(a), "wind": 30 * f}
RUN = dict(z=-.090, pitch=-3., neck=36., head=26., horn=14., tail=-38.)

def breathe(f):
    a = 2 * pi * f / 60
    flick = lambda at, n: sin(pi * (f - at) / n) ** 2 if at <= f <= at + n else 0
    return {"z": -.055 + .009 * cos(a), "splay": .045, "fwd_fr": .05, "fwd_br": -.05, "neck": 13 + 3 * sin(a - .6), "tail": 5 * sin(a), "twag": 12 * flick(10, 9) - 12 * flick(19, 9), "hyaw": 9 * flick(20, 24) - 6 * flick(42, 16), "hroll": 4 * flick(24, 14)}
def dizzy(f, start_, stop, size=1., round_=22):
    """The head goes round and round."""
    k = max(0, min(1, (f - start_) / 6, (stop - f) / 6)) * size
    a = 2 * pi * (f - start_) / round_
    return {"hyaw": 13 * sin(a) * k, "head": 7 * cos(a) * k, "hroll": 12 * sin(a + .9) * k, "nyaw": 8 * sin(a - .5) * k, "roll": 4 * sin(a - .9) * k, "x": .022 * sin(a - 1.) * k}
shake = lambda f, start_, stop, size=20: {"hroll": size * sin((f - start_) * 1.5) * max(0, sin(pi * (f - start_) / (stop - start_))) if start_ <= f <= stop else 0}

WOUND = dict(y=-.20, z=-.150, pitch=-6., arch=-6., neck=46., head=28., horn=12., tail=22., splay=.040, fwd_br=-.11, fwd_bl=-.02, fwd_fr=.10, fwd_fl=.18)
BRACED = dict(y=-.14, z=-.175, pitch=12., arch=-20., neck=-6., head=10., horn=4., tail=30., splay=.085, **every("fwd_", .27, FORE), **every("fwd_", .22, HIND), **every("hoof_", -14., FORE))
LAIN = dict(z=-.560, y=-.02, pitch=-1., arch=3., neck=34., head=16., tail=26., splay=.070, **every("fwd_", .16, FORE), **every("fwd_", .10, HIND), **every("up_", -.045), **every("hoof_", 0.))
REARED = dict(y=-.30, z=.200, pitch=44., arch=-10., neck=-6., head=18., horn=-3., tail=34., **every("air_", 1., FORE), **every("fwd_", .05, HIND))
STRUCK = dict(BASE, y=.03, z=-.150, pitch=-9., arch=8., neck=30., head=10., horn=6., splay=.03)
ENDS = dict(BASE, z=-.007, neck=6.)

def clicks(count_):
    """Its horns wind a notch at a time: a click at 30, 40 and 50, each a jerk of the whole beast. How many says how often it will run."""
    keys = []
    for i in range(count_):
        at = 30 + 10 * i
        keys += [(at - 3, "inout", dict(hroll=0.)), (at, "in", dict(horn=17. + i, wind=120. * (i + 1), y=-.205 - .025 * i, head=34., hroll=4. * (-1) ** i, z=-.165)), (at + 3, "out", dict(horn=12. + i, head=28., hroll=0., z=-.150))]
    return keys

CLIPS = [
    make("Idle", (0, "line", {}), (60, "line", {}), also=breathe),
    make("Walk", (0, "line", dict(z=-.020)), (WALK, "line", {}), also=walk),
    make("Trot", (0, "line", dict(z=-.030)), (TROT, "line", {}), also=trot),
    # It lies buried; it lifts its head, heaves itself up, shakes off the snow and bellows.
    make("Wake", (0, "line", LAIN), (14, "inout", dict(neck=4., head=-4.)), (26, "inout", dict(z=-.30, pitch=-16., arch=16., neck=10., **every("fwd_", .02, HIND), **every("up_", 0.))), (40, "inout", dict(BASE, z=-.03, neck=12.)),
         (58, "line", {}), (68, "out", dict(neck=-26., head=-14., pitch=5., y=-.04, z=-.05, tail=20.)), (84, "line", {}), (96, "inout", ENDS),
         also=lambda f: both(shake(f, 40, 58, 24), {"roll": 5 * sin(f * 1.5) * max(0, sin(pi * (f - 40) / 18)) if 40 <= f <= 58 else 0}, {"hroll": 3 * sin(f * 2.2) if 66 < f < 86 else 0})),
    # The head goes down, a hoof scrapes twice, and then the horns wind.
    make("Wind", (0, "line", {}), (7, "out", dict(y=-.060, z=-.060, pitch=-4., neck=36., head=22., tail=12., fwd_fl=.05, fwd_br=-.05)), (11, "inout", dict(up_fr=.15, fwd_fr=.14, hoof_fr=26.)), (14, "in", dict(up_fr=0., fwd_fr=-.10, hoof_fr=10.)),
         (18, "inout", dict(up_fr=.14, fwd_fr=.15, hoof_fr=26., y=-.12, neck=42.)), (21, "in", dict(up_fr=0., fwd_fr=-.06, hoof_fr=8.)), (26, "inout", dict(WOUND, hoof_fr=0., wind=20.)), *clicks(3), (60, "line", {})),
    make("Drive", (0, "line", RUN), (DRIVE, "line", {}), also=gallop),
    # Between two runs: down on its haunches, the forehand swings round and it is off again.
    make("Wheel", (0, "line", dict(BRACED, neck=20., head=18.)), (5, "out", dict(z=-.20, pitch=20., y=-.20, neck=6., **every("air_", 1., FORE), **every("up_", .06, FORE), **every("hoof_", 30., FORE))), (12, "inout", dict(pitch=12.)), (18, "in", dict(WOUND, **every("air_", 0.), **every("up_", 0.), **every("hoof_", 0.)))),
    # Skids on four stiff legs, haunches down; the spring has run out, its head swims.
    make("Skid", (0, "line", dict(BRACED, neck=18., head=18., wind=360.)), (6, "out", dict(BRACED, wind=280.)), (14, "inout", dict(z=-.190, pitch=13., y=-.10, wind=160.)), (22, "inout", dict(z=-.085, y=-.02, pitch=3., arch=-5., neck=24., head=6., splay=.055, wind=60., tail=6., **every("fwd_", .08), **every("hoof_", 0.))),
         (48, "inout", dict(neck=28., wind=0.)), (60, "inout", ENDS), also=lambda f: both(dizzy(f, 14, 48, .8), shake(f, 46, 58))),
    # Its horns go into the stone and stick. It shoves, it wrenches, and at 96 it tears itself free.
    make("Jam", (0, "line", dict(RUN, y=.10, **every("fwd_", .05))), (3, "out", dict(y=.06, z=-.03, pitch=-14., arch=-18., neck=40., head=34., horn=20., wind=-160., tail=46., **every("air_", 1., HIND), **every("up_", .10, HIND))), (9, "in", dict(y=.02, z=-.17, pitch=-3., arch=-4., neck=38., head=26., horn=10., tail=8., splay=.09, wind=-420., **every("air_", 0.), **every("up_", 0.), **every("fwd_", -.12, HIND), **every("fwd_", .16, FORE))),
         (86, "line", dict(wind=-1300.)), (92, "in", dict(y=.08, z=-.20, neck=44.)), (98, "out", dict(y=-.16, z=-.14, pitch=15., arch=-14., neck=-22., head=-14., horn=-3., tail=30., **every("fwd_", .10, FORE))), (112, "inout", dict(ENDS, wind=-1440.)),
         also=lambda f: {"y": -.05 * abs(sin((f - 12) * .19)), "roll": 5 * sin((f - 12) * .38), "nyaw": 7 * sin((f - 12) * .38), "hroll": 6 * sin((f - 12) * .76), "arch": 6 * sin((f - 12) * .19), "twag": 14 * sin((f - 12) * .3)} if 12 <= f <= 88 else {}),
    # Up on its hind legs; both fore hooves strike the ground at 24, and once more at 48.
    make("Stamp", (0, "line", {}), (6, "inout", dict(z=-.10, pitch=-6., neck=20., y=-.04)), (17, "out", REARED), (21, "line", dict(pitch=46., head=24.)), (24, "in", STRUCK), (28, "out", dict(z=-.175)), (33, "inout", dict(z=-.09, pitch=-4.)),
         (42, "out", {**REARED, "pitch": 38., "z": .17}), (45, "line", {}), (48, "in", STRUCK), (52, "out", dict(z=-.175)), (68, "inout", ENDS)),
    # The horns go right, low, and sweep across to the left at 18 to 24; then back at 39 to 45.
    make("Sweep", (0, "line", {}), (13, "out", dict(yaw=15., nyaw=30., hyaw=20., neck=34., head=6., hroll=12., roll=-6., z=-.09, y=-.05, bend=-10., splay=.04)), (17, "line", dict(yaw=17., nyaw=33.)), (24, "in", dict(yaw=-20., nyaw=-36., hyaw=-24., hroll=-14., roll=7., bend=12., y=.06, neck=38.)),
         (28, "out", dict(yaw=-23., nyaw=-40.)), (37, "line", dict(neck=36., y=0.)), (45, "in", dict(yaw=20., nyaw=36., hyaw=24., hroll=14., roll=-7., bend=-12., y=.06, neck=38.)), (49, "out", dict(yaw=22., nyaw=39.)), (66, "inout", ENDS)),
    # It looks round, its hindquarters bunch, and both hind hooves fly out at 16.
    make("Kick", (0, "line", {}), (10, "out", dict(nyaw=26., hyaw=26., head=-8., z=-.10, y=-.05, pitch=3., arch=-10., **every("fwd_", .09, HIND))), (13, "in", dict(nyaw=8., hyaw=8., neck=26., z=-.03, y=.05, pitch=-15., arch=-10., **every("air_", 1., HIND), **every("up_", .18, HIND), **every("fwd_", .12, HIND))),
         (16, "in", dict(nyaw=0., hyaw=0., neck=32., pitch=-24., arch=-16., z=-.02, y=.09, tail=-40., **every("up_", .36, HIND), **every("fwd_", -.50, HIND), **every("hoof_", 74., HIND))), (19, "line", {}), (27, "in", dict(BASE, z=-.10, pitch=4., arch=-4.)), (40, "inout", ENDS)),
    # Parried, or beaten to its knees between two blows: it reels, one foreleg gives way, it gets up.
    make("Reel", (0, "line", {}), (5, "out", dict(**every("up_", .14, FORE), y=-.16, z=-.02, pitch=16., roll=11., yaw=-10., neck=-26., head=-20., hroll=18., horn=-3., tail=34., wind=-120.)), (13, "in", dict(**every("up_", 0., FORE), y=-.03, z=-.24, pitch=-13., roll=-7., yaw=0., neck=34., head=14., hroll=-12., horn=4., tail=8., fwd_fr=-.16, hoof_fr=40., fwd_fl=.12, wind=-240.)),
         (42, "line", dict(neck=30., wind=-330.)), (56, "inout", dict(ENDS, wind=-360.)), also=lambda f: dizzy(f, 14, 42, .7)),
    # Off the ground with all four; the game carries it.
    make("Leap", (0, "line", {}), (7, "out", dict(z=-.21, pitch=-8., neck=20., arch=8.)), (12, "in", dict(z=.05, pitch=26., arch=-12., neck=-4., tail=-20., **every("air_", 1.), **every("fwd_", .20, FORE), **every("up_", .22, FORE), **every("hoof_", 40., FORE), **every("fwd_", -.30, HIND), **every("up_", .06, HIND), **every("hoof_", 50., HIND))),
         (20, "inout", dict(pitch=4., **every("fwd_", .30, HIND), **every("up_", .20, HIND))), (27, "in", dict(pitch=-10., neck=16., **every("up_", .04, FORE), **every("hoof_", 0.)))),
    # The spring runs down for good: its forelegs fold, it lies down where it stands and lays its head on the ground.
    make("Fold", (0, "line", {}), (8, "out", dict(**every("up_", .13, FORE), y=-.12, z=.0, pitch=15., neck=-26., head=-20., roll=8., hroll=12., tail=34., wind=-200.)), (24, "inout", dict(BASE, z=-.12, pitch=-3., neck=12., wind=-500.)), (40, "inout", dict(z=-.40, pitch=-19., arch=14., neck=16., splay=.05, fwd_fr=-.05, fwd_fl=.10, wind=-800.)),
         (58, "inout", dict(LAIN, neck=20., head=6.)), (82, "inout", dict(LAIN, neck=46., head=12., wind=-1250.)), (110, "out", dict(wind=-1440., crown=-.10)), also=lambda f: dizzy(f, 24, 44, .5)),
]
names = ("Idle", "Walk", "Trot", "Wake", "Wind", "Drive", "Wheel", "Skid", "Jam", "Stamp", "Sweep", "Kick", "Reel", "Leap", "Fold")
beast, _ = finish(ROOT, "ClockhornRam", rig, "ClockhornRamBody", actions=CLIPS, strength=2.4)
span = beast.data.vertices
print("SIZE x", [round(f(v.co.x for v in span), 3) for f in (min, max)], "y", [round(f(v.co.y for v in span), 3) for f in (min, max)], "z", [round(f(v.co.z for v in span), 3) for f in (min, max)], "tris", sum(len(p.vertices) - 2 for p in beast.data.polygons))
if PREVIEW:
    view = Preview(rig, (beast,), (900, 700))
    snow_ground()
    view.pose("Idle", 1)
    only_ = next((a[5:] for a in sys.argv if a.startswith("only=")), None)
    for name, yaw, scale, lift in (("a_front34", 40, 2.9, .30), ("a_side", 90, 2.9, .12), ("a_front", 0, 2.6, .2), ("a_back", 215, 2.9, .45), ("a_game", 60, 4.6, 1.2)):
        view.shot(name, yaw, (0, 0, .95), scale * 1.12, lift)
    if only_ != "looks":
        for name, clip_, frames in (("b_walk", "Walk", (0, 8, 16, 24)), ("c_trot", "Trot", (0, 4, 8, 12)), ("d_wake", "Wake", (0, 14, 26, 48, 75)), ("e_wind", "Wind", (11, 21, 30, 43)), ("f_drive", "Drive", (0, 3, 6, 9)), ("g_wheel", "Wheel", (5, 12)), ("h_skid", "Skid", (0, 6, 22, 36)), ("i_jam", "Jam", (3, 9, 40, 98)),
                                   ("j_stamp", "Stamp", (6, 17, 24, 28)), ("k_sweep", "Sweep", (13, 20, 24, 45)), ("l_kick", "Kick", (10, 13, 16)), ("m_reel", "Reel", (5, 13, 30)), ("n_leap", "Leap", (7, 12, 20, 27)), ("o_fold", "Fold", (8, 40, 58, 110))):
            for f in frames:
                view.pose(clip_, f + 1)
                view.shot(f"{name}{f:03d}", 70, (0, 0, .85), 3.9, .30)

lowest(rig, beast, [c for c in CLIPS if c.name != "Leap"], -.12)
reopened(ROOT, "ClockhornRam", ("root", "head", "crown", "horn_r", "horn_l", "coil_r", "tail_3"), names)
