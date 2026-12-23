"""Claude's Kiln Pangolin: Ashforge's boss, a machine animal in a coat of kiln-fired blades that rolls itself into a ball.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=looks]]
It follows docs/gameplay/ashforge/02-pangolin.png: a long pointed ivory head with narrow white eyes, overlapping cream blades over
back and tail that lift off in rows, dark woven cable under them, a violet flower burning in each open flank, ivory greaves
with bronze joints, long dark claws.
Writes KilnPangolin.fbx, KilnPangolin_Animations.fbx, KilnPangolin.materials.json, KilnPangolin.blend, and two models without
bones: PangolinBall.fbx (it, rolled up; radius .80) and PangolinBlade.fbx (one thrown blade, its point along +Y).
Drawn 1.35 high at the back; the game shows it 2.3 times as large.
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1] / k) for k in (".", "HighmarchFoes")]
from foekit import *
from math import degrees

ROOT = Path(__file__).resolve().parent
start("KP", "c08cff", 77)
CREAM, SHADE, RUST, GOLD, BRONZE, BRIGHT = lin("f0e3d0"), lin("b9a08c"), lin("a5623c"), lin("c79c50"), lin("85602f"), lin("f1d48c")
CABLE, DARK, CLAW, VIOLET, PALE = lin("6a4637"), lin("33211f"), lin("5a4440"), lin("8a52e6"), lin("e9dcff")
UNDER, BURNT = lin("6d4f49"), lin("a8795a")
BALL = .80
clamp = lambda v, a=0., b=1.: max(a, min(b, v))
metal = dict(bevel=.004, tone=(.62, 1.14), edge=.20, jitter=.05)
shell = dict(bevel=.006, tone=(.70, 1.08), edge=.14, jitter=.03)
def fired(p, k=1.):
    """Ivory with a kiln's marks: rust that has bloomed in patches, fine dark cracks."""
    p = V(p)
    bloom = clamp((noise.noise(p * 5.5) + .55 * noise.noise(p * 13) - .34) * 2.6)
    crack = clamp(1 - abs(noise.noise(p * 7 + V((4, 0, 9)))) * 34)
    return (CREAM * (.95 + .12 * noise.noise(p * 4))).lerp(RUST, .62 * bloom).lerp(CABLE, .42 * crack) * k
bark = lambda p: CABLE * (1 + .7 * noise.noise(V((p.x * 22, p.y * 9, p.z * 22))))
worn = lambda tint, size=12: (lambda p: tint * (1 + .36 * noise.noise(V(p) * size)))
wood = dict(bevel=0, tone=(.52, 1.18))

# ---- skeleton -------------------------------------------------------------------------------------------------------
CHEST, WAIST, HIPS, NECK, SKULL = V((0, .34, .74)), V((0, .06, .80)), V((0, -.34, .76)), V((0, .70, .72)), V((0, 1.02, .62))
JAW = V((0, 1.10, .53))
LEGS = {}
for n, h, k, s in (("f", (.34, .46, .66), (.560, .330, .400), (.555, .570, .125)), ("b", (.32, -.52, .62), (.530, -.340, .400), (.500, -.600, .115))):
    for side, q in (("r", 1), ("l", -1)):
        LEGS[n + side] = tuple(V((q * v[0], v[1], v[2])) for v in (h, k, s))
TAIL_ = [V(p) for p in ((0, -.78, .66), (0, -1.10, .52), (0, -1.45, .37), (0, -1.82, .25), (0, -2.22, .16))]
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("body", CHEST, CHEST + Y * .3, "root"), ("mid", WAIST, WAIST - Y * .3, "body"), ("rump", HIPS, HIPS - Y * .35, "mid"),
         ("neck", NECK, SKULL, "body"), ("head", SKULL, SKULL + Y * .4, "neck"), ("jaw", JAW, JAW + Y * .3, "head")]
for i in range(4):
    bones.append((f"tail_{i}", TAIL_[i], TAIL_[i + 1], "rump" if i == 0 else f"tail_{i - 1}"))
# Six rows of blades on its back can stand up. Each row turns about a line across the spine.
ROWS = [(.50, "body"), (.30, "body"), (.10, "mid"), (-.12, "mid"), (-.34, "rump"), (-.58, "rump")]
TOP = lambda y: 1.13 - .30 * (y + .02) ** 2
for i, (y, parent) in enumerate(ROWS):
    bones.append((f"row_{i}", (0, y, TOP(y)), (0, y - .18, TOP(y) + .02), parent))
for n, (h, k, s) in LEGS.items():
    bones += [(f"leg_{n}_a", h, k, "body" if n[0] == "f" else "rump"), (f"leg_{n}_b", k, s, f"leg_{n}_a"), (f"leg_{n}_c", s, s - Z * .1, f"leg_{n}_b")]
rig = skeleton(bones)

def trunk(p):
    w = mix({"rump": 1}, {"mid": 1}, ramp(p.y, -.42, -.18))
    w = mix(w, {"body": 1}, ramp(p.y, .02, .24))
    w = mix(w, {"neck": 1}, ramp(p.y, .60, .80))
    w = mix(w, {"head": 1}, ramp(p.y, .95, 1.08))
    for i in range(4):
        w = mix(w, {f"tail_{i}": 1}, ramp(-p.y, -TAIL_[i].y - .09, -TAIL_[i].y + .09))
    return w
brow, chin = only("head"), only("jaw")

# ---- the barrel: dark, wound with cable ------------------------------------------------------------------------------------
# y, half width, half height, middle height
GIRTH = [(-2.24, .030, .016, .158), (-2.00, .085, .034, .205), (-1.65, .140, .058, .300), (-1.30, .185, .088, .432), (-1.00, .235, .140, .562), (-.78, .290, .215, .660), (-.55, .375, .310, .735), (-.30, .420, .365, .775), (-.02, .430, .380, .785),
         (.28, .425, .365, .765), (.50, .365, .310, .745), (.70, .255, .225, .720), (.88, .175, .165, .670), (1.02, .135, .130, .625), (1.10, .120, .110, .605)]
def hide(th, y, out=0.):
    """th: degrees from the spine down its right side. Gives point and normal."""
    y = clamp(y, GIRTH[0][0], GIRTH[-1][0])
    a, b = next((a, b) for a, b in zip(GIRTH, GIRTH[1:]) if y <= b[0])
    t = clamp(ramp(y, a[0], b[0]))
    t = t * t * (3 - 2 * t) if abs(y) < .9 else t
    w, h, c = (lerp(a[k], b[k], t) for k in (1, 2, 3))
    s, k = sin(radians(th)), cos(radians(th))
    n = V((s / w, 0, k / h)).normalized()
    return V((s * w, y, c + k * h)) + n * out, n
def girth(y):
    a, b = next((a, b) for a, b in zip(GIRTH, GIRTH[1:]) if y <= b[0])
    return lerp(a[1], b[1], clamp(ramp(y, a[0], b[0])))
rings([[hide(th, y, -.030)[0] for th in range(0, 360, 24)] for y in [-2.2, -1.9, -1.6, -1.3, -1.05, -.85, -.65, -.45, -.25, -.05, .15, .35, .52, .68, .84, 1.0, 1.08]], DARK, trunk, bevel=0)
for i in range(38):
    # Cable lies along the flanks and the belly; the back is all blades.
    th0, sway, fat = 62 + 236 * i / 37, random.uniform(-9, 9), random.uniform(.017, .031)
    lo, hi = -.86 + random.uniform(-.05, .05), .84 + random.uniform(-.06, .06)
    path = [hide(th0 + sway * sin(y * 4 + i), y, -.012 + (.012 if i % 3 else 0))[0] for y in steps(lo, hi, 16)]
    tube(path, [fat * (.5 if k in (0, 16) else 1) for k in range(17)], bark, trunk, n=5, rough=.08, **wood)
for y in (-.62, .56):
    # Hoops that hold the cable together.
    for s in (-1, 1):
        tube([hide(s * th, y + .01 * sin(th), .012)[0] for th in steps(66, 178, 9)], [.020] * 10, worn(BRONZE), trunk, n=5, bevel=0, tone=(.6, 1.2))

# ---- the core: a violet flower in a gold frame, in each flank ---------------------------------------------------------------
CORE_TH, CORE_Y = 84, -.055
for s in (-1, 1):
    c, n = hide(s * CORE_TH, CORE_Y, -.055)
    along, up = Y, n.cross(Y).normalized() * s
    if up.z < 0:
        up = -up
    disc = lambda a, r, out=0.: c + (along * cos(a) + up * sin(a)) * r + n * out
    hull([disc(2 * pi * k / 14, .175, o) for k in range(14) for o in (-.05, .012)], DARK * .7, only("mid"), bevel=0)
    for k in range(6):
        a = 2 * pi * k / 6 + .26
        # Petals of light, and a dark vein in each.
        grid = [[(disc(a + e * w, r, .030 + .050 * sin(pi * clamp(r / .15))), n) for e in (-1, 0, 1)] for r, w in ((.022, .30), (.060, .42), (.105, .34), (.140, .17), (.162, .02))]
        sheet(grid, GLOW, only("mid"), .010, False, mat="glow", tone=(1, 1), jitter=0)
        tube([disc(a, .035, .078), disc(a, .080, .090), disc(a, .125, .070)], (.006, .005, .002), PALE, only("mid"), n=4, bevel=0)
        tube([disc(a + pi / 6, .040, .030), disc(a + pi / 6, .110, .050), disc(a + pi / 6, .172, .035)], (.008, .007, .005), VIOLET, only("mid"), n=5, bevel=0)
    ball(disc(0, 0, .070), .034, PALE, only("mid"), 9, tone=(.95, 1.05), jitter=0)
    band(c + n * .016, n, .165, .192, .014, worn(GOLD), only("mid"), 22, bevel=.003, tone=(.6, 1.2))
    for k in range(9):
        a = 2 * pi * k / 9 + .2
        r0, r1 = .185, random.uniform(.24, .31)
        p0, p1 = disc(a, r0, .02), hide(s * (CORE_TH - degrees(sin(a) * r1 / .40)), CORE_Y + cos(a) * r1, .018)[0]
        tube([p0, p0.lerp(p1, .5) + n * .018, p1], (.013, .011, .005), worn(GOLD), only("mid"), n=5, bevel=0, tone=(.6, 1.2))

# ---- blades -----------------------------------------------------------------------------------------------------------------------
def blade(c, d, n, long, wide, weight, k=1., bend=.22, thick=.020, tint=None, covered=.78, **kw):
    """One kiln-fired blade: c its root on the skin, d the way it points, n off the skin. It swells, narrows to a point and dips."""
    c, d, n = V(c), V(d).normalized(), V(n).normalized()
    n = (n - d * n.dot(d)).normalized()
    s = d.cross(n)
    rows = ((0, .60, .0), (.20, .88, .35), (.45, 1., .62), (.68, .78, .60), (.86, .42, .30), (1., .03, -.30))
    grid = [[(c + d * long * t + s * wide * .5 * w * u + n * (bend * long * h * .30 + wide * .16 * (1 - u * u) * w), (n + s * u * .55).normalized()) for u in (-1, -.6, 0, .6, 1)] for t, w, h in rows]
    def shades(p):
        """Dark where the next blade covers it, burnt along its rims, palest down the middle."""
        off = V(p) - c
        t, aside = clamp(off.dot(d) / long), abs(off.dot(s)) / (wide * .5)
        i = next(i for i in range(5) if t <= rows[i + 1][0])
        rim = aside / max(.05, lerp(rows[i][1], rows[i + 1][1], (t - rows[i][0]) / (rows[i + 1][0] - rows[i][0])))
        burnt = clamp((rim - .62) * 2.2) * .50 + .30 * clamp((t - .86) * 6)
        return fired(p, k).lerp(UNDER, covered * clamp((.50 - t) * 2.6)).lerp(BURNT * k, burnt)
    paint = tint or shades
    sheet(grid, paint, weight, thick, False, **{**shell, "bevel": 0, **kw})
    # A ridge down the middle.
    tube([c + d * long * t + n * (bend * long * h * .30 + wide * .16 * w + .004) for t, w, h in rows[1:]], (wide * .035, wide * .045, wide * .04, wide * .025, .002), lambda p: CREAM * k * 1.04, weight, n=4, bevel=0, tone=(.8, 1.1))

# Rows that lie still, from the tail forward so that each lies over the next one behind it.
y, k = -2.16, 0
while y < .98:
    w = girth(y)
    long = clamp(w * .92, .10, .36)
    on_tail = y < -.86
    reach = 116 if on_tail else 98 if y < .62 else 92
    count = max(3, round(2 * w * pi * (reach / 180) / clamp(w * .62, .070, .225)))
    count += (count + k) % 2
    for j in range(count):
        th = -reach + 2 * reach * (j + .5) / count
        # The flank is open round the core; only a few broken ones hang there.
        dy, dt = (y - .16 - CORE_Y) / .33, (abs(th) - CORE_TH) / 32
        if dy * dy + dt * dt < 1.:
            continue
        p, n = hide(th, y + random.uniform(-.012, .012), .014)
        blade(p, (sin(radians(th)) * .10, -1, .06 if abs(th) < 50 else -.06), n + Y * .05, long * random.uniform(1.0, 1.14), 2 * w * pi * (reach / 180) / count * 1.42, trunk, random.uniform(.84, 1.02), bend=.30)
    y, k = y + long * .52, k + 1
# Along each side of the tail the blades stand out like a saw.
for s in (-1, 1):
    for i, y in enumerate(steps(-.98, -2.06, 7)):
        p, n = hide(s * 88, y, .0)
        blade(p, (s * .75, -1, .02), Z, .26 - .017 * i, .15 - .009 * i, trunk, random.uniform(.86, 1.), bend=.10)
blade(hide(0, -2.12)[0], (0, -1, -.10), Z, .28, .13, trunk, bend=.10)
# The six rows that stand up: the longest blades of all, five to a row.
for i, (y, _) in enumerate(ROWS):
    wide, long = (.24, .27, .285, .285, .27, .24)[i], (.40, .47, .52, .54, .52, .46)[i]
    for j in range(5):
        th = (j - 2) * (26 if i % 2 else 24) + (4 if i % 2 else -4)
        p, n = hide(th, y, .035 + .012 * (j % 2))
        blade(p, (sin(radians(th)) * .20, -1, .13), n, long * (1 - .10 * abs(j - 2)), wide * 1.02, only(f"row_{i}"), random.uniform(.94, 1.04), bend=.55, thick=.024)

# ---- head: a long ivory wedge -------------------------------------------------------------------------------------------------------
F, U = V((0, .93, -.37)).normalized(), V((0, .37, .93)).normalized()        # along the muzzle, and up from the brow
on_head = lambda x, d, h: SKULL + X * x + F * d + U * h
oval_h = lambda d, w, h, lift=0., n=12: [on_head(cos(a) * w, d, lift + sin(a) * h) for a in [2 * pi * (k + .5) / n for k in range(n)]]
rings([oval_h(d, w, h, l) for d, w, h, l in ((-.10, .110, .100, .0), (.0, .150, .125, .0), (.12, .145, .112, -.004), (.26, .110, .082, -.012), (.40, .078, .058, -.020), (.54, .053, .041, -.026), (.63, .036, .030, -.030), (.665, .018, .016, -.032))], fired, brow, **{**shell, "bevel": .004})
rings([oval_h(d, w, h, l) for d, w, h, l in ((.02, .088, .024, -.120), (.18, .080, .024, -.108), (.36, .052, .018, -.086), (.50, .030, .012, -.072), (.565, .012, .007, -.066))], lambda p: fired(p, .84), chin, **{**shell, "bevel": .003})
# Overlapping plates over the brow and the bridge, each pointing back.
for d, w, long, h in ((.52, .085, .17, .020), (.38, .125, .20, .042), (.24, .165, .23, .068)):
    blade(on_head(0, d, h), -F + U * .16, U, long, w, brow, bend=.22, thick=.014)
for s in (-1, 1):
    for x, d, h, long, w in ((.060, .30, .050, .22, .11), (.095, .16, .066, .26, .15), (.070, .02, .100, .27, .16), (.142, .02, .020, .27, .15)):
        blade(on_head(s * x, d, h), -F + X * s * .22 + U * .10, U * .8 + X * s * (.4 if h > .03 else 1.4), long, w, brow, random.uniform(.92, 1.02), bend=.25, thick=.016)
    # Cheeks.
    hull([on_head(s * x, d, h) for x, d, h in ((.140, -.02, -.02), (.146, .08, -.02), (.118, .22, -.034), (.090, .34, -.040), (.120, .20, -.072), (.128, .02, -.084), (.09, .32, -.060))], fired, brow, **shell)
    # A narrow white eye in a dark cut.
    hull([on_head(s * (x + o), d, h) for x, d, h in ((.132, .120, .040), (.126, .185, .012), (.108, .255, -.012), (.112, .240, .020), (.128, .165, .044)) for o in (-.03, .004)], DARK * .6, brow, bevel=0)
    hull([on_head(s * (x + o), d, h) for x, d, h in ((.129, .140, .032), (.122, .190, .010), (.111, .240, -.004), (.114, .228, .010), (.125, .170, .034)) for o in (-.02, .009)], V((1, 1, 1)), brow, bevel=0, tone=(1, 1), jitter=0)
    hull([on_head(s * x, d, h) for x, d, h in ((.024, .640, -.018), (.034, .612, -.020), (.032, .632, -.036), (.018, .656, -.030))], DARK, brow, bevel=0)
    for k in range(3):
        # Gold in the cracks.
        tube([on_head(s * (.02 + .03 * k), .10 + .05 * k, .118 - .010 * k), on_head(s * (.05 + .03 * k), .05 + .05 * k, .116 - .014 * k), on_head(s * (.055 + .036 * k), -.02 + .05 * k, .118 - .016 * k)], (.003, .006, .003), GOLD, brow, n=4, bevel=0)

# ---- legs ------------------------------------------------------------------------------------------------------------------------------
def greave(c0, c1, r0, r1, bone, out, rows=2, k=1.):
    """Ivory shells round a limb: a broad one in front, two that close behind it."""
    c0, c1 = V(c0), V(c1)
    d, _, _ = frame_of(c1 - c0)
    o = (V(out) - d * V(out).dot(d)).normalized()
    w = d.cross(o)
    for i in range(rows):
        a, b = c0.lerp(c1, i / rows - .04), c0.lerp(c1, (i + 1) / rows + .03)
        ra, rb = lerp(r0, r1, i / rows), lerp(r0, r1, (i + 1) / rows)
        for mid_, half in ((0, 74), (128, 50), (-128, 50)):
            grid = [[(a.lerp(b, t) + (o * cos(radians(mid_ + half * u)) + w * sin(radians(mid_ + half * u))) * (lerp(ra, rb, t) * (1 + .10 * sin(pi * t)) + .010 * (i == 0)), o * cos(radians(mid_ + half * u)) + w * sin(radians(mid_ + half * u))) for u in steps(-1, 1, 5)] for t in (0, .33, .7, 1)]
            sheet(grid, lambda p, k=k: fired(p, k), only(bone), .018, False, **shell)
for n, (h, k, s) in LEGS.items():
    a, b, c = (f"leg_{n}_{j}" for j in "abc")
    q, front = (1 if h.x > 0 else -1), n[0] == "f"
    fat = .150 if front else .140
    for bone, p0, p1, r in ((a, h - X * q * .08, k, fat * .72), (b, k, s, fat * .60)):
        tube([p0, p0.lerp(p1, .5), p1], (r, r * .94, r * .74), DARK, only(bone), n=8, bevel=0)
        d, u, w = frame_of(p1 - p0)
        for i in range(9):
            o = u * cos(i * 2 * pi / 9) + w * sin(i * 2 * pi / 9)
            tube([p0.lerp(p1, t) + (u * cos(i * 2 * pi / 9 + t * 1.2) + w * sin(i * 2 * pi / 9 + t * 1.2)) * r * (1.02 - .22 * t) for t in (0, .35, .7, 1)], [r * .20] * 4, bark, only(bone), n=5, **wood)
    side = V((q, .15 if front else -.1, .35))
    greave(h.lerp(k, .06), h.lerp(k, .80), fat * 1.22, fat * .98, a, side, 2)
    greave(k.lerp(s, .24), k.lerp(s, .86), fat * .92, fat * .74, b, V((q * .5, 1, .2)), 1 if not front else 2, .98)
    # A cap over the shoulder or the hip.
    blade(h + V((q * .02, .10 if front else .12, .16)), k - h + V((q * .10, 0, -.02)), V((q, 0, .55)), .36, .34, only(a), bend=.55, thick=.026)
    # Bronze joints: drums at the elbow and the wrist, with gold rims.
    across = (k - h).cross(s - k).normalized()
    for at_, r, bone in ((k, fat * .82, b), (s, fat * .66, c)):
        lathe(at_ - across * r * .95, across, ((0, r * .55), (r * .10, r * .80), (r * .35, r * .86), (r * 1.55, r * .86), (r * 1.80, r * .80), (r * 1.90, r * .55)), worn(BRONZE), only(bone), 14, tone=(.58, 1.18))
        for e in (-.62, .62):
            band(at_ + across * r * e, across, r * .60, r * .98, r * .10, worn(GOLD), only(bone), 16, bevel=.002, tone=(.6, 1.2))
    # The paw, and its long dark claws.
    hull([s + V((q * x, y, z)) for x, y, z in ((-.07, -.07, .03), (.07, -.07, .03), (.08, .08, .02), (-.08, .08, .02), (-.085, -.08, -.10), (.085, -.08, -.10), (.10, .13, -.10), (-.10, .13, -.10), (0, .15, -.03))], worn(DARK * 1.7), only(c), bevel=.008, tone=(.6, 1.15))
    hull([s + V((q * x, y, z)) for x, y, z in ((-.075, .0, .045), (.075, .0, .045), (.095, .10, .010), (-.095, .10, .010), (.0, .165, -.012), (-.06, -.05, .055), (.06, -.05, .055), (0, .06, .070))], fired, only(c), **shell)
    for toe, x, long in ((-30, -.075, .28), (-9, -.026, .35), (9, .026, .35), (30, .075, .28)) if front else ((-24, -.06, .17), (0, 0, .20), (24, .06, .17)):
        d = V((q * sin(radians(toe)), cos(radians(toe)), 0))
        base = s + V((q * x, .11, -.045))
        band(base + d * .012, d, .012, .032, .012, worn(BRONZE), only(c), 9, bevel=.002)
        tube([base, base + d * long * .35 + Z * .024, base + d * long * .72 + Z * .000, base + d * long - Z * .062], (.027, .027, .018, .002), lambda p, base=base, long=long: CLAW.lerp(SHADE, .55 * clamp((V(p) - base).length / long)), only(c), n=6, bevel=0, tone=(.62, 1.2))

# ---- poses -------------------------------------------------------------------------------------------------------------------------------
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0., arch=0., bend=0., neck=0., nyaw=0., head=0., hyaw=0., hroll=0., jaw=0., tail=0., curl=0., twag=0., wave=0., hook=0.,
            **{f"row{i}": 13. for i in range(6)}, **{k + n: 0. for n in LEGS for k in ("fwd_", "up_", "out_", "paw_", "air_")})
POLE = lambda h, k, s: ((k - h) - (s - h).normalized() * (k - h).dot((s - h).normalized())).normalized()
CHAINS = {n: Chain(h, k, s, POLE(h, k, s)) for n, (h, k, s) in LEGS.items()}
def solve(p):
    """arch bends the whole back, half at the waist and half at the hips: above 0 hollow, below 0 rounded."""
    d = {"root": Matrix()}
    d["body"] = B = move((p["x"], p["y"], p["z"])) @ turn(WAIST, -p["yaw"], "Z") @ turn(WAIST, p["pitch"], "X") @ turn(WAIST, p["roll"], "Y") @ turn(CHEST, p["arch"] * -.25, "X")
    d["mid"] = M = B @ turn(WAIST, -p["bend"] * .5, "Z") @ turn(WAIST, p["arch"] * .5, "X")
    d["rump"] = R = M @ turn(HIPS, -p["bend"] * .5, "Z") @ turn(HIPS, p["arch"] * .5, "X")
    d["neck"] = B @ turn(NECK, -p["nyaw"], "Z") @ turn(NECK, -p["neck"], "X")
    d["head"] = d["neck"] @ turn(SKULL, -p["hyaw"], "Z") @ turn(SKULL, -p["head"], "X") @ turn(SKULL, p["hroll"], "Y")
    d["jaw"] = d["head"] @ turn(JAW, -p["jaw"], "X")
    up = R
    for i in range(4):
        up = up @ turn(TAIL_[i], -p["tail"] / 4 - p["curl"] * i / 3, "X") @ turn(TAIL_[i], p["twag"] * (.5 + .2 * i) + p["wave"] * sin(1.1 * i) + p["hook"], "Z")
        d[f"tail_{i}"] = up
    for i, (y, parent) in enumerate(ROWS):
        d[f"row_{i}"] = d[parent] @ turn((0, y, TOP(y)), -p[f"row{i}"], "X")
    for n, (h, k, s) in LEGS.items():
        q, up = (1 if h.x > 0 else -1), B if n[0] == "f" else R
        stood = s + V((q * p["out_" + n], p["fwd_" + n], p["up_" + n]))
        goal = up.inverted() @ stood.lerp(up @ stood, p["air_" + n])
        a, b, ankle = CHAINS[n].solve(goal)
        if p["air_" + n] == 0 and p["up_" + n] == 0:
            fault("paw off its mark", (ankle - goal).length)
        d[f"leg_{n}_a"], d[f"leg_{n}_b"] = up @ a, up @ b
        level = (up.to_3x3().to_quaternion().slerp(Matrix.Identity(3).to_quaternion(), 1 - p["air_" + n])).to_matrix().to_4x4()
        d[f"leg_{n}_c"] = move(up @ ankle) @ level @ Matrix.Rotation(radians(-p["paw_" + n]), 4, "X") @ move(-s)
    return d
every = lambda k, v, legs=LEGS: {k + n: v for n in legs}
rows_ = lambda v, step_=0.: {f"row{i}": v + step_ * i for i in range(6)}
both = lambda *parts: {k: sum(p.get(k, 0) for p in parts) for k in set().union(*parts)}
FORE, HIND, RIGHT, LEFT = ("fr", "fl"), ("br", "bl"), ("fr", "br"), ("fl", "bl")
make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)
within = lambda f, a, b: sin(pi * (f - a) / (b - a)) if a <= f <= b else 0
def bristle(f, a, b, size):
    """The rows stand up one after the other and fall again."""
    return {f"row{i}": size * max(0, within(f, a + 2.2 * i, b + 2.2 * i)) for i in range(6)}
def rattle(f, a, b, size):
    return {f"row{i}": size * sin(f * 2.3 + i * 1.7) * max(0, within(f, a, b)) for i in range(6)}
def prowl(f):
    out, loop, step, stand = {}, 40, .52, 24
    for n, late in (("bl", 0), ("fl", 10), ("br", 20), ("fr", 30)):
        t = (f - late) % loop
        u = max(0, (t - stand) / (loop - stand))
        out["fwd_" + n] = step * (.5 - t / stand) if t <= stand else step * (EASE["inout"](u) - .5)
        out["up_" + n], out["paw_" + n] = .11 * sin(pi * u), 30 * sin(pi * min(1, u * 1.35)) * (u < .74)
    a = 2 * pi * f / loop
    return {**out, "z": -.030 + .014 * cos(2 * a), "roll": 3 * sin(a + .5), "yaw": 3.5 * cos(a), "bend": -8 * cos(a), "nyaw": -6 * cos(a), "neck": 6 + 3 * cos(2 * a), "head": -3 * cos(2 * a - .8), "twag": 9 * sin(a - .7), "wave": 10 * cos(a - .8), "tail": 6, **{f"row{i}": 3 + 3 * sin(2 * a - i * .8) for i in range(6)}}
def breathe(f):
    a = 2 * pi * f / 60
    return {"z": -.022 + .014 * cos(a), "neck": 4 * sin(a - .5) + 5, "hyaw": 12 * within(f, 8, 30) - 9 * within(f, 32, 54), "twag": 8 * sin(a), "wave": 8 * cos(a), "tail": 5, **{f"row{i}": 4 + 4 * sin(a - i * .7) for i in range(6)}}

# Rolled up: the back round, the head on the belly, the tail over it, the legs drawn in.
TUCKED = dict(z=-.02, y=.05, pitch=-14., arch=-146., neck=70., head=62., tail=-226., curl=-20., **rows_(-4.), **every("air_", 1.), **every("up_", .30), **every("out_", -.18), **every("fwd_", -.30, FORE), **every("fwd_", .34, HIND), **every("paw_", 40., FORE))
CROUCH = dict(z=-.13, pitch=-2., arch=-20., neck=8., head=4., tail=-10., **every("out_", .05), **rows_(10.))
REAR = dict(y=-.24, z=.20, pitch=40., arch=8., neck=4., head=22., jaw=16., tail=74., curl=18., **every("air_", 1., FORE), **every("up_", .10, FORE), **every("fwd_", .06, FORE), **every("paw_", 26., FORE), **every("fwd_", -.02, HIND))
# Claws: far back and up on its right, then across to the left; the second blow comes back with the other paw.
SWINGR = dict(y=-.10, z=.02, pitch=7., yaw=-15., roll=-9., neck=2., nyaw=16., air_fr=1., up_fr=.34, out_fr=.26, fwd_fr=-.06, paw_fr=-30., jaw=10.)
RAKEDR = dict(y=.10, z=-.10, pitch=-6., yaw=24., roll=8., neck=6., nyaw=-16., air_fr=1., up_fr=.20, out_fr=-.62, fwd_fr=.34, paw_fr=20., jaw=20.)
SWINGL = dict(y=-.02, z=.03, pitch=7., yaw=17., roll=9., neck=2., nyaw=-16., air_fr=0., up_fr=0., out_fr=.0, fwd_fr=.10, paw_fr=0., air_fl=1., up_fl=.36, out_fl=.28, fwd_fl=-.04, paw_fl=-30.)
RAKEDL = dict(y=.14, z=-.10, pitch=-6., yaw=-25., roll=-8., neck=6., nyaw=16., air_fl=1., up_fl=.20, out_fl=-.62, fwd_fl=.34, paw_fl=20.)
BACKED = dict(z=-.34, y=0., roll=178., pitch=0., arch=-16., neck=-20., head=-22., jaw=18., tail=-40., curl=-8., **every("air_", 1.), **every("up_", .16), **every("out_", .04), **every("paw_", 40.))
FELLED = dict(BASE, z=-.17, roll=94., arch=-34., neck=16., head=14., tail=-20., jaw=10., **every("air_", 1.), **every("up_", .12), **every("paw_", 34.))

def flail(f, a, b, size=1.):
    k = clamp((f - a) / 6) * clamp((b - f) / 8) * size
    return {**{"up_" + n: .13 * sin(f * .55 + j * 1.6) * k for j, n in enumerate(LEGS)}, **{"fwd_" + n: .15 * cos(f * .55 + j * 1.6) * k for j, n in enumerate(LEGS)}, "hyaw": 22 * sin(f * .32) * k, "twag": 14 * sin(f * .32 + 1) * k, "roll": 5 * sin(f * .32 + 2) * k}
CLIPS = [
    # Out of the ball: it opens, plants its paws, then rears and every row of blades stands up in turn.
    make("Wake", (0, "line", TUCKED), (12, "inout", dict(arch=-86., tail=-120., neck=48., head=40.)), (24, "out", dict(BASE, **CROUCH)), (32, "inout", dict(BASE, z=-.04, neck=8.)), (46, "inout", dict(BASE, **REAR, hyaw=0.)), (74, "line", dict(z=.22, jaw=30., head=12.)), (84, "in", dict(BASE, z=-.12, pitch=-6., neck=20.)), (94, "spring", BASE),
         also=lambda f: both(bristle(f, 44, 58, 74), rattle(f, 50, 78, 16), {"x": .012 * sin(f * 2.9) * max(0, within(f, 50, 76))})),
    make("Idle", (0, "line", {}), (60, "line", {}), also=breathe),
    make("Walk", (0, "line", {}), (40, "line", {}), also=prowl),
    make("Rake", (0, "line", dict(z=-.02)), (13, "inout", SWINGR), (17, "line", dict(up_fr=.37)), (22, "in", RAKEDR), (25, "out", dict(yaw=28., out_fr=-.68)), (36, "inout", SWINGL), (39, "line", dict(up_fl=.38)), (44, "in", RAKEDL), (47, "out", dict(yaw=-29., out_fl=-.68)), (64, "inout", dict(BASE, z=-.03)), also=lambda f: bristle(f, 2, 20, 16)),
    # Whips round once on its hind legs, the tail flat over the ground.
    make("Spin", (0, "line", {}), (14, "inout", dict(z=-.10, yaw=-15., bend=-34., tail=0., hook=-17., neck=6., nyaw=-24., **every("out_", .05))), (20, "line", dict(yaw=-17., hook=-19.)), (24, "in", dict(yaw=40., bend=22., hook=12., tail=-3., z=-.12)), (36, "line", dict(yaw=300., bend=26., hook=16.)), (42, "out", dict(yaw=366., bend=8., hook=4.)), (54, "inout", dict(BASE, yaw=360.)),
         also=lambda f: {**{"air_" + n: clamp((f - 20) / 2) * clamp((46 - f) / 3) for n in LEGS}, **{"up_" + n: .05 * clamp((f - 20) / 2) * clamp((46 - f) / 3) for n in LEGS}, **bristle(f, 6, 24, 30)}),
    make("Curl", (0, "line", {}), (7, "out", dict(BASE, **CROUCH)), (12, "in", dict(z=.16, arch=-60., neck=44., head=40., tail=-80., **every("air_", 1.), **every("up_", .16), **every("out_", -.10))), (18, "out", dict(BASE, **TUCKED)), (21, "line", {})),
    make("Uncurl", (0, "line", TUCKED), (6, "out", dict(z=.04, arch=-50., tail=-70., neck=34., head=30., **every("up_", .12), **every("out_", -.02), **every("fwd_", 0.))), (11, "in", dict(BASE, z=-.17, pitch=6., neck=10., head=2., jaw=18., hyaw=10., **every("out_", .07))), (16, "out", dict(z=-.12, hroll=10.)), (30, "inout", dict(z=-.08, hyaw=-10., hroll=-6.)), (40, "inout", BASE), also=lambda f: rattle(f, 9, 30, 12)),
    # The ball breaks open under a blow: thrown on its back, legs in the air, both flowers bare. It turns itself over in the end.
    make("Back", (0, "line", TUCKED), (5, "out", dict(BACKED, z=.10, roll=120.)), (10, "in", BACKED), (13, "out", dict(z=-.28)), (16, "in", dict(z=-.34)), (78, "line", {}), (88, "in", dict(roll=120., arch=-40., z=-.22)), (96, "in", dict(BASE, z=-.16, roll=0.)), (102, "spring", BASE), also=lambda f: both(flail(f, 12, 80), rattle(f, 3, 24, 14))),
    # Rears, rattles, and flings what stands on its back forward over its head.
    make("Throw", (0, "line", {}), (10, "inout", dict(REAR, y=-.16, z=.12, pitch=24., head=30.)), (23, "line", dict(pitch=30., z=.16)), (28, "in", dict(BASE, y=.12, z=-.10, pitch=-10., arch=-26., neck=8., head=6., tail=40., **every("out_", .06))), (33, "out", dict(z=-.12)), (48, "inout", dict(BASE)), also=lambda f: both({f"row{i}": 88 * EASE["inout"](clamp((f - 3 - i) / 9)) * clamp((36 - f) / 8) + (60 * EASE["in"](clamp((f - 24) / 4)) * clamp((36 - f) / 8)) for i in range(6)}, rattle(f, 9, 27, 9))),
    # Struck aside: the head flies round, it sits down on its haunches and shakes itself.
    make("Reel", (0, "line", RAKEDR), (4, "out", dict(BASE, y=-.14, z=.07, pitch=18., roll=-14., tail=44., neck=-22., nyaw=34., head=-18., jaw=34., air_fr=1., up_fr=.40, out_fr=.30, fwd_fr=-.10)), (11, "in", dict(BASE, y=-.14, z=-.18, pitch=13., roll=-5., tail=26., neck=22., nyaw=18., head=8., jaw=22., **every("out_", .07))), (14, "out", dict(z=-.17)), (44, "line", dict(z=-.18)), (56, "inout", BASE),
         also=lambda f: both(rattle(f, 1, 16, 26), {"hyaw": 16 * sin(f * .36) * clamp((f - 11) / 6) * clamp((46 - f) / 8), "hroll": 12 * sin(f * .36 + 1) * clamp((f - 11) / 6) * clamp((46 - f) / 8)})),
    # It tries to roll itself up once more, does not get there, and falls over on its side.
    make("Fold", (0, "line", {}), (6, "out", dict(REAR, z=.12, pitch=26., head=-20., jaw=36.)), (16, "in", dict(BASE, z=-.14, pitch=-3., neck=10., head=6.)), (34, "inout", dict(z=-.16, arch=-52., neck=30., head=26., tail=-46., curl=-10., roll=6., jaw=6.)), (40, "in", dict(z=-.10, roll=24., **every("air_", .6, LEFT), **every("up_", .06, LEFT))), (49, "in", dict(FELLED)), (53, "out", dict(z=-.13, roll=88.)), (57, "in", dict(z=-.17, roll=94.)), (78, "inout", dict(arch=-8., neck=4., head=-4., tail=-4., curl=0., hyaw=4., **every("up_", .02), **every("paw_", 26.))), (90, "line", {}),
         also=lambda f: both(rattle(f, 0, 30, 20), rattle(f, 48, 62, 16), {f"row{i}": -6 * clamp((f - 60) / 20) for i in range(6)})),
]
body, _ = finish(ROOT, "KilnPangolin", rig, "PangolinBody", actions=CLIPS, strength=2.2)
span = body.data.vertices
print("SIZE x", [round(f(v.co.x for v in span), 3) for f in (min, max)], "y", [round(f(v.co.y for v in span), 3) for f in (min, max)], "z", [round(f(v.co.z for v in span), 3) for f in (min, max)])

# ---- the ball, and a single blade ------------------------------------------------------------------------------------------------------------
def alone(name, build):
    """Builds loose parts into one mesh of their own and exports it without a skeleton."""
    kept, BODY[:] = list(BODY), []
    build()
    made = joined(BODY, name)
    BODY[:] = kept
    bpy.ops.object.select_all(action="DESELECT")
    made.select_set(True)
    bpy.context.view_layer.objects.active = made
    bpy.ops.export_scene.fbx(filepath=str(ROOT / f"{name}.fbx"), use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", colors_type="LINEAR", bake_anim=False)
    print("MODEL", name, "tris", sum(len(p.vertices) - 2 for p in made.data.polygons))
    return made
def curled():
    """Its axis lies along X. Blades run round it the way it rolls; on each hub the flower shows through a gold rim."""
    ball(V(), BALL * .86, DARK, None, 20)
    count = 17
    for j in range(count):
        a0 = 2 * pi * j / count
        for lane, x in enumerate((-.60, -.36, -.12, .12, .36, .60)):
            a = a0 + (pi / count if lane % 2 else 0)
            out = V((0, cos(a), sin(a)))
            r = math.sqrt(max(.01, 1 - x * x * 1.18))
            n = (out * r + X * x * 1.08).normalized()
            c = n * BALL * .90
            along = V((0, sin(a), -cos(a)))
            blade(c - along * .10, along + n * .10, n, .40 * (.62 + .38 * r), .285, None, random.uniform(.86, 1.03), bend=.30, thick=.022)
    for s in (-1, 1):
        c, n = X * s * BALL * .80, X * s
        disc = lambda a, r, out=0.: c + V((0, cos(a) * r, sin(a) * r)) + n * out
        lathe(c - n * .10, n, ((0, .30), (.13, .27), (.15, .20)), DARK, None, 18)
        band(c + n * .055, n, .215, .262, .030, worn(GOLD), None, 22, bevel=.003, tone=(.6, 1.2))
        for k in range(6):
            a = 2 * pi * k / 6
            sheet([[(disc(a + e * w, r, .060 + .05 * sin(pi * clamp(r / .19))), n) for e in (-1, 0, 1)] for r, w in ((.03, .30), (.08, .42), (.13, .34), (.17, .17), (.20, .02))], GLOW, None, .010, False, mat="glow", tone=(1, 1), jitter=0)
        ball(c + n * .10, .042, PALE, None, 9, tone=(.95, 1.05), jitter=0)
rolled = alone("PangolinBall", curled)
rolled.location = (0, 0, -9)
single = alone("PangolinBlade", lambda: (blade((0, -.40, 0), Y, Z, .92, .34, None, 1.04, bend=.16, thick=.034, covered=0.), blade((0, -.40, -.012), Y, -Z, .90, .32, None, .94, bend=.10, thick=.02, covered=0.),
                                         lathe((0, -.50, 0), Y, ((0, .020), (.02, .050), (.12, .046), (.16, .030)), worn(BRONZE), None, 9)))
single.location = (0, 0, -9)

if PREVIEW:
    view = Preview(rig, (body, rolled, single), (900, 640), line=.004)
    snow_ground("7d6f7e")
    only_ = next((a[5:] for a in sys.argv if a.startswith("only=")), None)
    def look(name, clip_, frame, yaw, scale=4.1, focus=(0, -.35, .62), lift=.40):
        view.pose(clip_, frame)
        view.shot(name, yaw, focus, scale, lift)
    look("a_front", "Idle", 1, 38)
    look("a_side", "Idle", 1, 90, lift=.15)
    look("a_back", "Idle", 1, 150)
    look("a_head", "Idle", 1, 45, 1.5, (0, 1.05, .62), .25)
    look("a_core", "Idle", 1, 90, 1.5, (0, -.05, .75), .2)
    look("a_game", "Idle", 1, 40, 6.5, (0, -.3, .5), 1.2)
    rolled.location = (0, 0, BALL)
    body.hide_render = True
    view.shot("a_ball", 40, (0, 0, .75), 2.2, .35)
    rolled.location, single.location = (0, 0, -9), (0, 0, .3)
    view.shot("a_blade", 50, (0, 0, .3), 1.3, .7)
    single.location, body.hide_render = (0, 0, -9), False
    if only_ != "looks":
        for c, frames in (("Wake", (1, 13, 25, 47, 62, 85)), ("Walk", (1, 11, 21, 31)), ("Rake", (15, 21, 25, 37, 43, 47)), ("Spin", (18, 25, 30, 36)), ("Curl", (8, 13, 19)), ("Uncurl", (7, 12, 25)), ("Back", (6, 11, 40, 90)), ("Throw", (11, 23, 29, 34)), ("Reel", (5, 12, 30)), ("Fold", (7, 35, 45, 60, 90))):
            for f in frames:
                look(f"c_{c}{f:02}", c, f, 60, 4.6)
lowest(rig, body, CLIPS, -.30)
reopened(ROOT, "KilnPangolin", ("root", "body", "mid", "head", "jaw", "tail_3", "row_5", "leg_fr_c"), ("Wake", "Idle", "Walk", "Rake", "Spin", "Curl", "Uncurl", "Back", "Throw", "Reel", "Fold"))
