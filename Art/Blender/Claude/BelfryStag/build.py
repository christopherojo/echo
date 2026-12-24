"""Claude's Belfry Stag: Greenwood's boss, a machine deer that carries the wood's bells and lanterns in its antlers.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=looks]]
It follows docs/gameplay/greenwood/02-stag.png: ivory plates mended with gold over dark root sinew, moss lying on its back and
hanging from its neck, gold wheels for joints, a violet star that burns in a wheel in its flank, wooden hooves, and antlers like
two old trees with bells in them. The poses are in poses.py.
Writes BelfryStag.fbx, BelfryStag_Animations.fbx, BelfryStag.materials.json and BelfryStag.blend.
Drawn 1.75 high at the withers; the game shows it twice as large.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1] / k) for k in (".", "HighmarchFoes", "FenlightFoes", "GreenwoodFoes")]
from woodfoes import *

ROOT = Path(__file__).resolve().parent
start("BS", "c79bff", 23)
IVORY, IVORY_LIT, IVORY_OLD = lin("ece2d0"), lin("fbf5e8"), lin("bfae94")
GOLD, GOLD_LIT, GOLD_DARK = lin("c79a4a"), lin("f2d288"), lin("7d5a2c")
SINEW, DARK, VIOLET = lin("5c3d35"), lin("2f2024"), lin("9560ee")
ANTLER, ANTLER_LIT, ANTLER_DARK = lin("bf9c68"), lin("ead6a8"), lin("73553a")
HOOFWOOD, NOSE = lin("7d553a"), lin("3a2b36")
GREEN, GREEN_LIT, GREEN_DARK = lin("76923a"), lin("a9bf56"), lin("465f2c")
metal = dict(bevel=.004, tone=(.62, 1.14), edge=.2, jitter=.05)
plate_ = dict(bevel=.006, tone=(.76, 1.05), edge=.10, jitter=.02)
wood = dict(bevel=0, tone=(.55, 1.18))
ramp = lambda x, a, b: clamp((x - a) / (b - a))
bark = lambda p: SINEW * (1 + .8 * noise.noise(V((p.x * 22, p.y * 9, p.z * 22))))
ivory = lambda p: IVORY.lerp(IVORY_OLD, .35 * ramp(noise.noise(p * 4.5), .05, .5)) * (1 + .05 * noise.noise(p * 19))
def green(p):
    k = noise.noise(p * 17)
    return (GREEN.lerp(GREEN_LIT, ramp(k, .05, .55)) if k > 0 else GREEN.lerp(GREEN_DARK, ramp(-k, .05, .5))) * (1 + .18 * noise.noise(p * 47))

# ---- skeleton -------------------------------------------------------------------------------------------------------
HUB, WAIST, NECK, MID, SKULL = V((0, .06, 1.36)), V((0, -.13, 1.40)), V((0, .60, 1.52)), V((0, .80, 1.84)), V((0, .95, 2.14))
LEGS = {}
for n, h, k, s in (("f", (.200, .45, 1.25), (.226, .525, .72), (.214, .465, .16)), ("b", (.185, -.52, 1.31), (.232, -.80, .71), (.222, -.655, .16))):
    for side, q in (("r", 1), ("l", -1)):
        LEGS[n + side] = tuple(V((q * v[0], v[1], v[2])) for v in (h, k, s))
F, U = V((0, .80, -.60)).normalized(), V((0, .60, .80)).normalized()     # along the muzzle, and up from the brow
on_head = lambda x, d, h: SKULL + X * x + F * d + U * h

def curve(points, n=6):
    """A smooth line through points, n steps to each stretch."""
    q = [V(p) for p in points]
    q = [q[0] * 2 - q[1]] + q + [q[-1] * 2 - q[-2]]
    out = []
    for i in range(1, len(q) - 2):
        for k in range(n):
            t = k / n
            out.append(.5 * (2 * q[i] + (q[i + 1] - q[i - 1]) * t + (2 * q[i - 1] - 5 * q[i] + 4 * q[i + 1] - q[i + 2]) * t * t + (3 * q[i] - q[i - 1] - 3 * q[i + 1] + q[i + 2]) * t ** 3))
    return out + [q[-2]]

# The antlers: a beam that goes out, back and round to the front again, and tines like the boughs of an old tree.
BEAM = [(.050, -.03, .09), (.150, -.15, .27), (.330, -.29, .50), (.540, -.32, .79), (.700, -.18, 1.07), (.730, .05, 1.30), (.640, .27, 1.47)]
TINES = [  # where on the beam, how the tine bends, its point, how thick at its foot
    (.05, (.05, .22, .00), (.12, .46, .17), .040), (.20, (.11, .20, .05), (.21, .43, .31), .044), (.36, (.17, .02, .10), (.36, .10, .38), .042), (.45, (.05, -.19, .06), (.17, -.38, .28), .038),
    (.57, (-.08, .08, .13), (-.15, .16, .38), .034), (.66, (.13, -.09, .11), (.27, -.17, .38), .036), (.80, (.14, .03, .10), (.28, .08, .36), .032), (.90, (-.05, -.02, .13), (-.13, -.07, .30), .026)]
beam_at, tine_at = {}, {}
for s in (1, -1):
    line = [SKULL + V((x * s, y, z)) for x, y, z in curve(BEAM, 6)]
    beam_at[s] = line
    for i, (t, bend, tip, r) in enumerate(TINES):
        k = 1 + random.uniform(-.1, .1)
        a = line[round(t * (len(line) - 1))]
        tine_at[s, i] = curve([a, a + V((bend[0] * s, bend[1], bend[2])) * k, a + V((tip[0] * s, tip[1], tip[2])) * k], 5)
# What hangs in them: bells, and on each side a lantern (tine, how far along it, length of its cord, size).
HANG = {}
for q, s in (("r", 1), ("l", -1)):
    for i, (tine, along, cord, big) in enumerate(((1, 6, .055, .150), (2, 6, .075, .175), (5, 5, .060, .130), (3, 6, .070, .190))):
        HANG[f"bell_{q}{i + 1}"] = (tine_at[s, tine][along], cord * (1.25 if s < 0 and i == 1 else 1), big, i == 3)

TAIL_ = [(0, -.76, 1.55), (0, -.98, 1.62), (0, -1.17, 1.56), (0, -1.34, 1.66)]
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("body", HUB, HUB + Y * .3, "root"), ("rump", WAIST, WAIST - Y * .35, "body"),
         ("neck", NECK, MID, "body"), ("nape", MID, SKULL, "neck"), ("head", SKULL, SKULL + F * .36, "nape")]
bones += [(f"tail_{i + 1}", TAIL_[i], TAIL_[i + 1], "rump" if i == 0 else f"tail_{i}") for i in range(3)]
bones += [(name, at, at - Z * .1, "head") for name, (at, _, _, _) in HANG.items()]
for n, (h, k, s) in LEGS.items():
    bones += [(f"leg_{n}_a", h, k, "body" if n[0] == "f" else "rump"), (f"leg_{n}_b", k, s, f"leg_{n}_a"), (f"leg_{n}_c", s, s - Z * .1, f"leg_{n}_b")]
rig = skeleton(bones)

trunk = lambda p: mix({"rump": 1}, {"body": 1}, ramp(p.y, -.28, .02))
def throat(p):
    along = (p - NECK).dot((SKULL - NECK).normalized())
    w = mix({"body": 1}, {"neck": 1}, ramp(along, -.10, .10))
    w = mix(w, {"nape": 1}, ramp(along, .27, .47))
    return mix(w, {"head": 1}, ramp(along, .60, .74))
brow, rump, chest = only("head"), only("rump"), only("body")

# ---- the barrel -----------------------------------------------------------------------------------------------------
GIRTH = ((-.84, .070, .080, 1.530), (-.74, .170, .190, 1.480), (-.56, .235, .265, 1.435), (-.30, .200, .215, 1.420), (-.02, .190, .215, 1.405), (.22, .225, .275, 1.410), (.44, .255, .325, 1.430), (.62, .205, .275, 1.480), (.76, .090, .125, 1.520))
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

rings([[hide(th, y, -.030)[0] for th in range(0, 360, 24)] for y in steps(-.82, .74, 11)], DARK, trunk, bevel=0)
for i in range(44):
    # Root sinew wound round it in two layers.
    th0, twist = i * 360 / 44 + random.uniform(-4, 4), random.uniform(30, 62) * (1 if i % 2 else -.6)
    fat, deep = random.uniform(.016, .027), -.020 if i % 3 == 0 else -.006
    path = [hide(th0 + twist * y * 1.3, y, deep + .010 * sin(y * 15 + i))[0] for y in steps(-.82, .73, 11)]
    tube(path, [fat * (.5 if k in (0, 11) else 1) for k in range(12)], bark, trunk, n=5, rough=.08, **wood)
for i in range(11):
    # Rootlets that hang from its belly.
    y = random.uniform(-.45, .42)
    a = hide(180 + random.uniform(-34, 34), y, .004)[0]
    tube([a, a + V((random.uniform(-.03, .03), random.uniform(-.03, .03), -.07)), a + V((random.uniform(-.05, .05), random.uniform(-.07, .03), -.13 - .09 * random.random()))], (.012, .009, .001), bark, trunk, n=4, **wood)

# The star in its flank: a deep wheel on each side, cogs round it, ribs of light, and what burns in the middle.
for s in (1, -1):
    out, c = X * s, V((s * .135, -.035, 1.405))
    wheel = lambda q, a, h: c + out * h + (Y * cos(a) + Z * sin(a)) * q
    circle = [2 * pi * k / 28 for k in range(28)]
    rings([[wheel(q, a, h) for a in circle] for q, h in ((.262, -.02), (.262, .085), (.246, .100), (.214, .100), (.204, .080), (.196, .020), (.05, -.005))], lambda p: SINEW.lerp(GOLD_DARK, .55) * (1 + .3 * noise.noise(p * 24)), trunk, bevel=0, tone=(.62, 1.16))
    teeth = [2 * pi * k / 72 for k in range(72)]
    rings([[wheel(q + (.024 if e and k % 4 < 2 else 0), a, h) for k, a in enumerate(teeth)] for q, h, e in ((.232, .098, 0), (.244, .098, 1), (.244, .118, 1), (.232, .124, 0))], GOLD, trunk, closed=True, bevel=0, smooth=False, tone=(.62, 1.18))
    band(wheel(0, 0, .072), out, .140, .158, .010, GOLD_LIT, trunk, 26, bevel=.002)
    band(wheel(0, 0, .046), out, .098, .110, .008, GOLD, trunk, 22, bevel=.002)
    for k in range(12):
        # Ribs, bent the way it turns: every other one burns.
        a, glows = 2 * pi * k / 12, k % 2 == 0
        tube([wheel(q, a + turn_, h) for q, turn_, h in ((.078, 0, .040), (.125, .16, .092), (.176, .26, .094), (.206, .30, .066))], (.006, .013, .012, .004), GLOW if glows else VIOLET, trunk, n=4, bevel=0, **(dict(mat="glow", tone=(1, 1), jitter=0) if glows else dict(tone=(.75, 1.15))))
    lathe(wheel(0, 0, -.01), out, ((0, .060), (.035, .078), (.070, .072), (.098, .040)), GLOW, trunk, 12, mat="glow", tone=(1, 1), jitter=0)
    for k in range(8):
        # Its points.
        a = 2 * pi * (k + .5) / 8
        hull([wheel(.060, a - .30, .056), wheel(.060, a + .30, .056), wheel(.060, a, .078), wheel(.150 if k % 2 else .112, a, .064)], GLOW, trunk, bevel=0, mat="glow", tone=(1, 1), jitter=0)

# ---- the shell: ivory plates over shoulders and haunches, mended with gold ---------------------------------------------------
chips = {}
chip = lambda key, k, size: chips.setdefault((key, k), size * random.uniform(-1, 1))
def flank(s, front, back, top, low, key, out, points, thick=.030, flare=.024, tint=ivory):
    """One side's plate. front/back: y of its edges by how far down it is (0 to 1); points push the hind edge out."""
    m = len(points) - 1
    def ys(v):
        i = round(v * m)
        y0, y1 = back(v) + chip(key + "b", i, .018) - points[i], front(v) + chip(key + "f", i, .014)
        return [y0 + (y1 - y0) * k / 8 for k in range(9)]
    patch(lambda v, y: hide(s * lerp(top, low, v), y, out + flare * v), steps(0, 1, m), ys, tint, trunk, thick, holes=(), **plate_)
def seam(s, line, out, wide=.0058):
    """Gold in a crack: points of (degrees down the side, y)."""
    tube([hide(s * th, y, out)[0] for th, y in line], [wide * (.55 if k in (0, len(line) - 1) else random.uniform(.8, 1.25)) for k in range(len(line))], GOLD_LIT if wide > .005 else GOLD, trunk, n=4, bevel=0, tone=(.85, 1.15), edge=0)
def crack(s, th, y, dth, dy, count_, out, wide=.0060, fork=True):
    """It runs on in short straight bits and forks."""
    line = [(th, y)]
    for k in range(count_):
        th, y = th + dth * random.uniform(.6, 1.3) + random.uniform(-7, 7), y + dy * random.uniform(.6, 1.3) + random.uniform(-.022, .022)
        line.append((th, y))
        if fork and k in (1, 3):
            crack(s, th, y, dth * .4 + random.choice((-9, 9)), dy * .3 + random.choice((-.035, .035)), 2, out, wide * .62, False)
    seam(s, line, out, wide)
for s in (-1, 1):
    flank(s, lambda v: .64 - .06 * v ** 2, lambda v: .245 + .02 * sin(v * 9), 10, 132, f"su{s}", .026, (0, .01, .02, .0, .03, .01, .03, .0, .02, .0), tint=lambda p: ivory(p) * .80)
    flank(s, lambda v: .690 - .11 * v ** 2, lambda v: .285 + .10 * (v - .45) ** 2, 4, 104, f"sh{s}", .054, (0, .012, .030, .012, .045, .012, .040, .014, .030, .010, .0))
    crack(s, 34, .60, 13, -.045, 5, .086, .0072)
    crack(s, 70, .64, 7, -.060, 5, .092, .0066)
    flank(s, lambda v: -.335 - .05 * v ** 2, lambda v: -.700 + .05 * v, 10, 124, f"hu{s}", .026, (0, .01, .02, .0, .03, .01, .04, .0, .02, .0), tint=lambda p: ivory(p) * .80)
    flank(s, lambda v: -.300 - .10 * (v - .5) ** 2, lambda v: -.735 + .07 * v, 4, 100, f"hp{s}", .054, (0, .016, .034, .010, .040, .015, .046, .016, .030, .010, .0))
    crack(s, 40, -.34, 12, -.045, 5, .088, .0072)
    crack(s, 60, -.68, 9, .040, 4, .090, .0066)
    for y, w in ((.268, .036), (-.330, .036)):
        # A narrow rib before and behind the wheel, and three under it.
        patch(lambda v, u, y=y, w=w: hide(s * v, y + u * w - .03 * sin(radians(v)) * (1 if y > 0 else -1), .034), steps(20, 158, 9), (-1, -.4, .4, 1), ivory, trunk, .022, **plate_)
    for y, w in ((.10, .038), (-.01, .040), (-.12, .038)):
        patch(lambda v, u, y=y, w=w: hide(s * v, y + u * w, .032), steps(146, 180, 3), (-1, -.4, .4, 1), ivory, trunk, .020, **plate_)
    # Pale strips that trail from the haunch, like the bark that comes off a birch.
    for th, y, long, fall in ((44, -.70, .34, .10), (72, -.69, .40, .20)):
        p, _ = hide(s * th, y, .046)
        rows = [[(p + V((s * (.02 * t + .025 * sin(t * 5 + th)), -long * t, -fall * t ** 1.6 + e * .030 * (1 - .8 * t) + .015 * sin(t * 6 + th))), X * s) for e in (-1, 1)] for t in steps(0, 1, 7)]
        sheet(rows, ivory, rump, .008, False, tone=(.72, 1.05))
# Vertebrae of ivory where the moss leaves them bare.
for y, w, th in ((.20, .070, 20), (.09, .066, 20), (-.02, .064, 20), (-.13, .064, 20), (-.24, .068, 21), (-.68, .070, 20)):
    patch(lambda u, v, y=y, w=w, th=th: (lambda p, n_: (p + n_ * (.026 * (1 - abs(u)) - .022 * v), n_))(*hide(u * th, y + v * w * (1 - .5 * abs(u) ** 2 * (v < 0)), .046)), steps(-1, 1, 6), (-1, -.2, .8), ivory, trunk, .024, **plate_)
# A breastplate with a gold boss.
hull([V((sx * x, y, z)) for x, y, z in ((.130, .655, 1.58), (.165, .625, 1.42), (.090, .680, 1.22), (.018, .735, 1.17), (.042, .785, 1.54), (.045, .790, 1.38), (.110, .70, 1.62)) for sx in (-1, 1)], ivory, chest, **{**plate_, "bevel": .012})
lathe((0, .780, 1.45), (0, 1, -.1), ((0, .066), (.016, .064), (.024, .047), (.024, .034), (.040, .028)), worn(GOLD), chest, 14, **metal)

# ---- moss: it lies on its shoulders and haunches and hangs down in beards --------------------------------------------------------
def heap(places, low=.070):
    for th, y, wide, high in places:
        at = lambda k, n_, q, h: hide(th + cos(2 * pi * k / n_) * wide * q * (180 + 30 * sin(k * 2.7)), y + sin(2 * pi * k / n_) * wide * q * 1.3 * (1 + .16 * sin(k * 1.9)), low + h)[0]
        hull([at(k, 12, 1., -.012) for k in range(12)] + [at(k, 9, .74, high * .72 * random.uniform(.8, 1.15)) for k in range(9)] + [at(k, 6, .36, high) for k in range(6)], green, trunk, bevel=.008, tone=(.72, 1.10), edge=.04, jitter=.06)
heap(((0, .50, .150, .050), (30, .44, .105, .040), (-28, .52, .115, .042), (-52, .42, .070, .030), (54, .50, .064, .030), (12, .33, .100, .038), (-20, .30, .080, .034),
      (0, -.47, .140, .046), (28, -.52, .100, .038), (-30, -.44, .105, .040), (50, -.42, .056, .028), (-54, -.54, .060, .028), (-6, -.63, .090, .036)))
def beard(a, out, long, wide, weight):
    """A hank of moss that hangs from a."""
    a, out = V(a), V(out).normalized()
    side = out.cross(Z).normalized() if abs(out.z) < .95 else Y
    for k in range(3):
        d = side * wide * (k - 1) * .42
        b = a + d - Z * long * random.uniform(.6, 1.) + out * .02
        leaf(a + d * .5 + out * .008, b, out, wide * random.uniform(.5, .72), green, weight, thick=.016, belly=.42, bow=.016, tone=(.66, 1.12))
for s in (-1, 1):
    for th, y, long in ((64, .56, .17), (68, .47, .22), (62, .38, .15), (66, .29, .11), (62, -.36, .13), (68, -.46, .19), (64, -.56, .16), (52, -.66, .12)):
        p, n_ = hide(s * th, y, .078)
        beard(p, n_, long * random.uniform(.8, 1.15), .075, trunk)
def flowers(at, out, count_, size, weight):
    """A sprig of the wood's violet blossom."""
    at, (d, u, w) = V(at), frame_of(out)
    for k in range(count_):
        a = 2.4 * k
        c = at + (u * cos(a) + w * sin(a)) * size * .85 * math.sqrt(k) + d * .012 * (k % 2)
        for j in range(4):
            b = pi * j / 2 + a
            leaf(c, c + (u * cos(b) + w * sin(b)) * size + d * size * .35, d, size * .9, lin("c9a4f4") if (j + k) % 2 else lin("e6d2ff"), weight, thick=.006, belly=.6, tone=(.85, 1.08))
        stud(c + d * size * .2, d, size * .2, GOLD_LIT, weight)
for s, th, y in ((1, 20, .56), (-1, 40, .38), (1, 34, -.40), (-1, 14, -.58)):
    flowers(*hide(s * th, y, .125), 4, .042, trunk)
for i in range(20):
    # Blades of grass and fern that found a hold there.
    p, n_ = hide(random.uniform(-46, 46), random.choice((.5, .42, -.48, -.55)) + random.uniform(-.09, .09), .09)
    leaf(p, p + n_ * random.uniform(.07, .13) + V((random.uniform(-.06, .06), -.06 + random.uniform(-.04, .04), .02)), V((random.uniform(-1, 1), 1, 0)), .024, green, trunk, thick=.005)

# ---- tail ---------------------------------------------------------------------------------------------------------------
tail = lambda p: mix(mix(mix({"rump": 1}, {"tail_1": 1}, ramp(-p.y, .74, .86)), {"tail_2": 1}, ramp(-p.y, .92, 1.04)), {"tail_3": 1}, ramp(-p.y, 1.11, 1.23))
for i in range(9):
    a = 2.4 * i
    off = V((cos(a) * .042, 0, sin(a) * .042)) * (.3 + .7 * (i % 3) / 2)
    end = V(TAIL_[3]) + V((cos(a) * .06, -random.uniform(.02, .16), .10 + sin(a) * .07))
    line = curve([V(TAIL_[0]) + V((0, .06, -.03)) + off, V(TAIL_[1]) + off * .95, V(TAIL_[2]) + off * .9, V(TAIL_[3]) + off * .8, end], 3)
    tube(line, [.024 * (1 - .92 * k / (len(line) - 1)) + .0015 for k in range(len(line))], ivory if i % 3 else bark, tail, n=5, rough=.08, **wood)
band((0, -.83, 1.585), (0, 1, -.25), .040, .070, .016, worn(GOLD), only("tail_1"), 14, **metal)
for y, long in ((-.92, .13), (-1.02, .17), (-1.12, .16), (-1.22, .12), (-1.31, .09)):
    i = next(k for k in range(3) if y >= TAIL_[k + 1][1] - .02)
    c = V(TAIL_[i]).lerp(V(TAIL_[i + 1]), ramp(-y, -TAIL_[i][1], -TAIL_[i + 1][1]))
    for s in (-1, 1):
        beard(c + V((s * .034, 0, .01)), (s, 0, .2), long, .070, tail)
    hull([c + V((cos(a) * .050, sin(a) * .062, .020 + h)) for a in [2 * pi * k / 8 for k in range(8)] for h in (0, .026)] + [c + Z * .062], green, tail, bevel=.006, tone=(.72, 1.1))

# ---- neck: sinew, a throat of ivory scales, a mane of moss ------------------------------------------------------------------------
spine = curve([(0, .47, 1.44), NECK + V((0, -.02, .02)), MID + V((0, -.035, .02)), SKULL + V((0, -.02, -.01))], 6)
def on_neck(t, a, out=0.):
    """t: from the chest (0) to the skull (1); a: degrees from its back, down its right side."""
    q = t * (len(spine) - 1)
    i = min(int(q), len(spine) - 2)
    c, d = spine[i].lerp(spine[i + 1], q - i), (spine[i + 1] - spine[i]).normalized()
    up = (Z - d * d.z).normalized()
    up = -up if up.y > 0 else up
    r = lerp(.215, .092, t ** .72)
    n_ = (up * cos(radians(a)) + X * sin(radians(a)) * .84).normalized()
    return c + (up * cos(radians(a)) * 1.12 + X * sin(radians(a)) * .84) * r + n_ * out, n_
rings([[on_neck(t, a, -.026)[0] for a in range(0, 360, 30)] for t in steps(0, 1, 8)], DARK, throat, bevel=0)
for i in range(20):
    a0, lift = 18 * i, -.014 if i % 3 == 0 else -.003
    tube([on_neck(t, a0 + 70 * t, lift)[0] for t in steps(0, 1, 8)], [random.uniform(.018, .025) * (1 - .3 * t) for t in steps(0, 1, 8)], bark, throat, n=5, rough=.07, **wood)
for k in range(8):
    # Scales down its throat, each over the next.
    t = .10 + .112 * k
    for s in (-1, 1):
        scale = lambda u, v, t=t, s=s: on_neck(clamp(t + v * .078), 180 - s * u * 74, .020 + (.020 if v < 0 else 0) * (1 - u * .4))
        sheet([[scale(u, v + .30 * u) for v in (-1, -.1, .9)] for u in steps(0, 1, 4)], lambda p, k=k: ivory(p) * (.94 + .05 * (k % 2)), throat, .018, False, **plate_)
    tube([on_neck(clamp(t + v * .07), 180, .046 if v < 0 else .036)[0] for v in (-.9, 0, .7)], (.003, .007, .003), GOLD_LIT, throat, n=4, bevel=0)
for k in range(9):
    # The mane.
    t = .06 + .098 * k
    hull([on_neck(clamp(t + sin(b) * .075), cos(b) * (62 - 12 * t), .012)[0] for b in [2 * pi * j / 10 for j in range(10)]] + [on_neck(clamp(t + sin(b) * .045), cos(b) * 34, .050 * random.uniform(.8, 1.1))[0] for b in [2 * pi * j / 7 for j in range(7)]], green, throat, bevel=.008, tone=(.72, 1.1), edge=.04, jitter=.06)
    for s in (-1, 1):
        for a, long in ((44, .17), (66, .23), (88, .16)):
            beard(on_neck(clamp(t + random.uniform(-.03, .03)), s * a, .024)[0], V((s, -.15, .05)), long * random.uniform(.75, 1.15) * (1.1 - .55 * t), .066, throat)
band(spine[1], spine[2] - spine[0], .205, .232, .020, worn(GOLD), chest, 22, squash=.9, **metal)

# ---- head -----------------------------------------------------------------------------------------------------------------
oval_h = lambda d, w, h, lift=0., n=12: [on_head(cos(a) * w, d, lift + sin(a) * h) for a in [2 * pi * (k + .5) / n for k in range(n)]]
rings([oval_h(d, w, h, l) for d, w, h, l in ((-.115, .052, .056, .004), (-.060, .084, .090, .006), (.020, .087, .097, .002), (.100, .068, .080, -.012), (.190, .050, .060, -.026), (.290, .042, .049, -.034), (.365, .040, .042, -.038), (.400, .026, .028, -.040))], ivory, brow, bevel=.004, tone=(.78, 1.05), edge=.08)
hull([on_head(sx * w, d, h) for w, d, h in ((.030, -.04, .104), (.044, .05, .100), (.024, .19, .046), (.010, .31, .020), (.014, .04, .114), (.008, .19, .056)) for sx in (-1, 1)], IVORY_LIT, brow, **{**plate_, "edge": .1})
hull([on_head(sx * w, d, h) for w, d, h in ((.030, .356, -.010), (.034, .372, -.034), (.024, .420, -.030), (.020, .414, -.052), (.012, .392, -.004)) for sx in (-1, 1)], NOSE, brow, bevel=.006, tone=(.7, 1.3))
for s in (-1, 1):
    hull([on_head(s * x, d, h) for x, d, h in ((.086, -.070, .010), (.094, -.010, -.020), (.080, .080, -.060), (.060, .125, -.085), (.074, -.040, -.090), (.090, .010, -.066), (.056, .03, -.106))], ivory, brow, **plate_)
    # The eye: a long violet slit in a dark socket.
    hull([on_head(s * (x + o), d, h) for x, d, h in ((.074, -.010, .050), (.086, .040, .036), (.066, .128, -.004), (.066, .110, .026), (.074, .040, .064)) for o in (-.02, .0035)], DARK * .7, brow, bevel=0)
    hull([on_head(s * (x + o), d, h) for x, d, h in ((.080, .010, .047), (.0855, .042, .033), (.070, .110, .004), (.071, .096, .022), (.079, .042, .053)) for o in (-.01, .0095)], GLOW, brow, bevel=0, mat="glow", tone=(1, 1), jitter=0)
    # Ears like great leaves.
    for wide, off, tint in ((.150, 0, ivory), (.088, .010, lin("8a6f86"))):
        rows = []
        for t in steps(0, 1, 7):
            c = on_head(s * (.070 + .285 * t), -.075 - .060 * t - .05 * t * t, .050 + .045 * sin(t * pi * .8)) + F * off
            w = wide * .5 * sin(pi * (.14 + .86 * t) ** .75) + .002
            rows.append([(c + U * w * v - F * (.020 * (1 - v * v)), (F + U * v * .5).normalized()) for v in (-1, 0, 1)])
        sheet(rows, tint, brow, .010 if off == 0 else .004, False, tone=(.74, 1.05))
    for line, wide in ((((.050, -.03, .098), (.060, .02, .086), (.040, .07, .078), (.048, .13, .050), (.030, .20, .038)), .0042), (((.040, .07, .078), (.022, .10, .084), (.020, .15, .068)), .0030), (((.094, .00, -.02), (.084, .06, -.045), (.074, .09, -.040), (.058, .16, -.050)), .0036)):
        tube([on_head(s * x, d, h) for x, d, h in line], [wide * (.6 if k in (0, len(line) - 1) else 1.1) for k in range(len(line))], GOLD_LIT, brow, n=4, bevel=0, tone=(.85, 1.15))
lathe(on_head(0, .000, .100), U, ((0, .034), (.010, .033), (.016, .024), (.026, .010)), worn(GOLD_LIT), brow, 10, **metal)
hull([on_head(cos(a) * .014, sin(a) * .020, .122 + h) for a in [2 * pi * k / 6 for k in range(6)] for h in (0, .012)], GLOW, brow, bevel=0, mat="glow", tone=(1, 1), jitter=0)
crown = on_head(0, -.080, .070)
hull([crown + V((cos(a) * .075 * (1 + .2 * sin(3 * a)), sin(a) * .075, 0)) for a in [2 * pi * k / 10 for k in range(10)]] + [crown + V((cos(a) * .045, sin(a) * .045, .050)) for a in [2 * pi * k / 6 for k in range(6)]], green, brow, bevel=.005, tone=(.72, 1.1))

# ---- antlers ----------------------------------------------------------------------------------------------------------------
def grain(p):
    """Old wood: dark at the brow, pale toward the points, with streaks along it."""
    far = (p - SKULL).length
    k = noise.noise(V((p.x * 26, p.y * 26, p.z * 9)))
    return ANTLER_DARK.lerp(ANTLER, ramp(far, .10, .55)).lerp(ANTLER_LIT, .75 * ramp(far, .75, 1.55)) * (1 + .42 * k)
for s in (1, -1):
    line = beam_at[s]
    m = len(line) - 1
    thick = [lerp(.066, .020, (k / m) ** .9) * (1.25 if k == 0 else 1) for k in range(m + 1)]
    thick[-1] = .003
    tube(line, thick, grain, brow, n=9, rough=.10, bevel=0, tone=(.58, 1.16))
    for j in range(3):
        # A second and third strand wound about it: it grew, nobody carved it.
        path = []
        for k in range(0, int(m * .72)):
            _, u, w = frame_of(line[min(k + 1, m)] - line[max(k - 1, 0)])
            a = k * .42 + 2.1 * j
            path.append(line[k] + (u * cos(a) + w * sin(a)) * thick[k] * .82)
        tube(path, [lerp(.026, .008, k / len(path)) for k in range(len(path))], lambda p: grain(p) * .84, brow, n=5, rough=.1, bevel=0, tone=(.58, 1.16))
    for i, (_, _, _, r) in enumerate(TINES):
        q = tine_at[s, i]
        tube(q, [lerp(r, .003, (k / (len(q) - 1)) ** 1.15) for k in range(len(q))], grain, brow, n=7, rough=.10, bevel=0, tone=(.58, 1.16))
        if i in (1, 2, 4, 6):
            # A twig of its own.
            a, d = q[5], (q[7] - q[4]).normalized()
            e = (d + V((s * random.uniform(-.7, .9), random.uniform(-.8, .8), .5))).normalized() * random.uniform(.12, .19)
            twig = curve([a, a + e * .5 + d * .03, a + e + Z * .04], 3)
            tube(twig, [lerp(.017, .002, k / (len(twig) - 1)) for k in range(len(twig))], grain, brow, n=5, bevel=0, tone=(.58, 1.16))
    for a, r0, r1, tint in ((0, .072, .092, GOLD), (1, .064, .078, GOLD_LIT)):
        band(line[a], line[a + 1] - line[a], r0 * .6, r1, .012, worn(tint), brow, 14, .2, **metal)
    band(line[9], line[10] - line[9], .030, .064, .013, worn(GOLD), brow, 12, .2, **metal)
    for k in (4, 7, 11, 15):
        # Moss along the top of the beam.
        c, r = line[k], thick[k]
        d = (line[k + 1] - line[k - 1]).normalized()
        up = (Z * .7 - Y * .6 - d * d.dot(Z * .7 - Y * .6)).normalized()
        w = d.cross(up)
        for off, big in ((0, 1.), (1.7, .72), (-1.5, .6)):
            e = c + d * r * off
            hull([e + d * sin(a) * r * 1.7 * big + (w * cos(a) + up * (.45 - .5 * abs(cos(a)))) * r * 1.12 for a in [2 * pi * j / 9 for j in range(9)]] + [e + d * sin(a) * r * .95 * big + w * cos(a) * r * .62 + up * r * (1.05 + .42 * big * random.uniform(.6, 1.2)) for a in [2 * pi * j / 6 for j in range(6)]], green, brow, bevel=.004, tone=(.72, 1.1))
        beard(c + V((s * r * .9, 0, 0)), (s, 0, 0), random.uniform(.08, .15), .045, brow)
    flowers(line[7] + Z * thick[7] * 1.9, (0, .4, 1), 3, .034, brow)
for name, (at, cord, big, lit) in HANG.items():
    # They hang from their own bones and keep hanging whatever the head does.
    w = only(name)
    band(at, (0, 1, .1), .017, .030, .007, GOLD, brow, 10, bevel=0)
    tube([at, at - Z * cord], (.0055, .0055), GOLD_DARK, w, n=5, bevel=0)
    top = at - Z * cord
    if lit:
        lantern(top - Z * big * .02, big, w, wood=GOLD_DARK)
    else:
        lathe(top - Z * big, Z, ((0, big * .50), (big * .07, big * .52), (big * .16, big * .42), (big * .50, big * .33), (big * .78, big * .27), (big * .92, big * .16), (big, big * .06)), worn(GOLD, 20), w, 12, **metal)
        for h, r in ((.10, .505), (.46, .352)):
            band(top - Z * big * (1 - h), Z, big * r * .8, big * (r + .035), big * .022, GOLD_LIT, w, 12, bevel=0)
        ball(top - Z * big * 1.07, big * .13, GOLD_DARK, w, 7)
        ribbon([top - Z * big * 1.12, top - Z * big * 1.5 + Y * .012, top - Z * big * 1.95 - Y * .008], (.020, .024, .028), .004, IVORY_LIT, w)

# ---- legs ---------------------------------------------------------------------------------------------------------------------
def shin(c0, c1, front, r0, r1, weight, spur, thick=.018, belly=1.10, wrap=118):
    """Armour round a leg, chipped at both ends, with a mended crack."""
    d, _, _ = frame_of(c1 - c0)
    out = (V(front) - d * V(front).dot(d)).normalized()
    side = d.cross(out)
    grid = []
    for i, a in enumerate(steps(-wrap, wrap, 8)):
        o = out * cos(radians(a)) + side * sin(radians(a))
        lift = (.060 if i == 4 else .030 if i in (1, 7) else 0) * spur
        grid.append([(c0.lerp(c1, t) - (d * lift if t == 0 else V()) + d * ((.030 if i % 2 else 0) if t == 1 else 0) + o * lerp(r0, r1, t) * (belly if t in (.22, .45) else 1), o) for t in (0, .22, .45, .72, 1)])
    sheet(grid, ivory, weight, thick, False, **plate_)
    a, line = random.uniform(-40, 40), []
    for t in (.06, .20, .34, .50, .66, .86):
        a += random.uniform(-22, 22)
        line.append(c0.lerp(c1, t) + (out * cos(radians(a)) + side * sin(radians(a))) * (lerp(r0, r1, t) * (belly if .1 < t < .6 else 1) + .004))
    tube(line, (.003, .006, .0055, .006, .005, .002), GOLD_LIT, weight, n=4, bevel=0, tone=(.85, 1.15))
def cog(c, axis, r, half, weight, teeth=12):
    """A gold wheel for a joint: a toothed rim, a stepped drum and a pin, on both sides."""
    d, u, w = frame_of(V(axis))
    m = teeth * 4
    loop = lambda q, h, e: [c + d * h + (u * cos(2 * pi * k / m) + w * sin(2 * pi * k / m)) * (q + (r * .13 if e and k % 4 < 2 else 0)) for k in range(m)]
    rings([loop(r * .80, -half * .72, 0), loop(r, -half * .72, 1), loop(r, half * .72, 1), loop(r * .80, half * .72, 0)], worn(GOLD, 18), weight, closed=True, bevel=0, smooth=False, tone=(.62, 1.18))
    for q in (-1, 1):
        lathe(c, d * q, ((0, r * .84), (half * .78, r * .84), (half * .86, r * .74), (half * .86, r * .58), (half * .66, r * .54), (half * .66, r * .34), (half * 1.05, r * .30), (half * 1.15, r * .14)), worn(GOLD_DARK.lerp(GOLD, .45), 18), weight, 14, **metal)
        band(c + d * q * half * .88, d, r * .56, r * .70, half * .06, GOLD_LIT, weight, 16, bevel=0)
def hoofwood(p):
    return HOOFWOOD.lerp(ANTLER_LIT, .55 * ramp(noise.noise(V((p.x * 60, p.y * 60, p.z * 5))), .1, .4)) * (1 + .3 * noise.noise(V((p.x * 30, p.y * 30, 1))))
for n, (h, k, s) in LEGS.items():
    a, b, c = (only(f"leg_{n}_{j}") for j in "abc")
    q, front = (1 if h.x > 0 else -1), n[0] == "f"
    thigh = .098 if front else .128
    tube([h, h.lerp(k, .5), k, k.lerp(s, .5), s], (thigh * .8, thigh * .58, .034, .031, .028), DARK, lambda p, n=n, k=k: mix({f"leg_{n}_b": 1}, {f"leg_{n}_a": 1}, ramp(p.z, k.z - .05, k.z + .05)), n=8, bevel=0)
    d, u, w = frame_of(k - h)
    for i in range(11):
        t0, lift = 2 * pi * i / 11, .92 if i % 3 else .76
        tube([h - d * .05 + (u * cos(t0) + w * sin(t0)) * thigh * lift, h.lerp(k, .35) + (u * cos(t0 + .5) + w * sin(t0 + .5)) * thigh * .92 * lift, h.lerp(k, .72) + (u * cos(t0 + 1.) + w * sin(t0 + 1.)) * thigh * .58 * lift, k + (u * cos(t0 + 1.4) + w * sin(t0 + 1.4)) * .034],
             (thigh * .27, thigh * .26, .018, .012), bark, a, n=5, rough=.07, **wood)
    d, u, w = frame_of(s - k)
    for i in range(7):
        t0 = 2 * pi * i / 7
        tube([k + (u * cos(t0) + w * sin(t0)) * .030, k.lerp(s, .4) + (u * cos(t0 + .8) + w * sin(t0 + .8)) * .034, s + (u * cos(t0 + 1.6) + w * sin(t0 + 1.6)) * .030], (.015, .016, .014), bark, b, n=5, rough=.07, **wood)
    hip = V((q, 0, 0))
    if front:
        shin(h.lerp(k, .20) + hip * .012, h.lerp(k, .88), (q * .8, .6, 0), .118, .058, a, 1.2, .024, 1.12)
    else:
        shin(h.lerp(k, -.04) + hip * .020, h.lerp(k, .84), (q * .9, .30, 0), .152, .058, a, 1.3, .026, 1.10, 112)
    shin(k.lerp(s, .10), k.lerp(s, .86), (q * .3, 1 if front else -.5, 0), .056, .046, b, .9)
    cog(k, hip, .066, .062, a)
    cog(h.lerp(k, .02) + hip * (.085 if front else .115), hip, .082 if front else .092, .034, a, 14)
    cog(s + Z * .006, hip, .042, .050, b, 9)
    for z, r, tint in ((.052, .054, GOLD), (-.026, .060, GOLD_LIT)):
        band(s + Z * z, s - k if z > 0 else Z, .026, r, .010, worn(tint), b if z > 0 else c, 14, .2, **metal)
    for t in (-1, 1):
        # A cloven hoof, like two billets of split wood that widen to the ground.
        hull([s + V((t * x, y, z)) for x, y, z in ((.003, -.040, -.015), (.048, -.034, -.015), (.050, .028, -.015), (.003, .042, -.015), (.004, -.064, -.16), (.076, -.050, -.16), (.074, .070, -.16), (.032, .118, -.16), (.006, .104, -.16), (.066, .046, -.10), (.018, .092, -.095))],
             hoofwood, c, bevel=.005, tone=(.62, 1.18))
    if not front:
        beard(h.lerp(k, .30) + hip * .165, hip, .15, .09, a)

exec(compile((ROOT / "poses.py").read_text(encoding="utf-8"), "poses.py", "exec"))
