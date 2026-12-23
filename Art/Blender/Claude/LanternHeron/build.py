"""Claude's Lantern Heron: Fenlight's boss, a bird of pale stone feathers over dark roots, on stilts in the drowned court.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=looks|Clip,Clip]]
It follows docs/gameplay/fenlight/02-heron.png: stone feathers cracked with gold, a trunk and neck of twisted root, gold hubs at every
joint, a violet flower burning in its breast, a long gold bill, and a broken gold crown that hangs over its head among petals.
ChatGPT's Art/Blender/Fenlight is not used or changed.
Drawn as large as it stands in the game: 6.6 m to the head, 15 m from tip to tip. It faces +Y with Z up; its right is +X.
Writes LanternHeron.fbx, LanternHeron_Animations.fbx, LanternHeron.materials.json, LanternHeron.blend and reach.json (where its bill
strikes the floor), and HeronSpear.fbx (a bill of water without bones, its point at the origin).
"""
import sys
from pathlib import Path
sys.path[:0] = [str(Path(__file__).resolve().parents[1] / k) for k in (".", "HighmarchFoes")]
from foekit import *
from math import degrees

ROOT = Path(__file__).resolve().parent
start("LH", "b884ff", 19)
PALE, STONE, SHADE, SLATE = lin("faf4ee"), lin("e6dde2"), lin("b3a5bd"), lin("8d80a3")
ROOTS, DARK = lin("6a4442"), lin("2f2032")
GOLD, BRIGHT, BRONZE, MOSS = lin("cf9f4c"), lin("f4d68c"), lin("7f5a34"), lin("7f9160")
clamp = lambda v, a=0., b=1.: max(a, min(b, v))
metal = dict(bevel=0, tone=(.62, 1.14), jitter=.05)
wood = dict(bevel=0, tone=(.52, 1.18), jitter=.05)
bark = lambda p: ROOTS * (1 + .75 * noise.noise(V((p.x * 7, p.y * 3, p.z * 7)))) if noise.noise(V((p.x * 4, p.y * 2, p.z * 4 + 7))) > -.28 else DARK
worn = lambda tint, size=5: (lambda p: tint * (1 + .30 * noise.noise(V(p) * size)))
def stone(p, k=1.):
    """Pale stone, uneven, violet-grey where it has weathered."""
    p = V(p)
    return PALE.lerp(STONE, clamp(.5 + noise.noise(p * 1.3))).lerp(SHADE, .75 * clamp((noise.noise(p * 2.6 + V((3, 1, 8))) - .12) * 2.4)) * (1 + .08 * noise.noise(p * 7)) * k

# ---- skeleton ---------------------------------------------------------------------------------------------------------------
HIPS = V((0, -.15, 3.75))
NECK_AT, NECK_REST, LINK = V((0, 1.42, 4.38)), (62, 84, 96, 84, 52, 16), .70
ahead = lambda a: V((0, cos(radians(a)), sin(radians(a))))
JOINTS = [NECK_AT]
for a in NECK_REST:
    JOINTS.append(JOINTS[-1] + ahead(a) * LINK)
SKULL, HEAD_REST = JOINTS[-1], -28
FORE, UP_ = ahead(HEAD_REST), ahead(HEAD_REST + 90)
on_head = lambda x, f, u: SKULL + X * x + FORE * f + UP_ * u
JAW, TIP, CROWN = on_head(0, .62, -.10), on_head(0, 3.35, -.02), on_head(0, -.10, 1.12)
TAIL_AT = V((0, -1.62, 3.52))
LEGS = {n: tuple(V((q * v[0], v[1], v[2])) for v in ((.52, .10, 3.30), (.74, -.78, 1.78), (.78, .06, .20))) for n, q in (("r", 1), ("l", -1))}
SHOULDER = {n: V((q * .74, .72, 4.42)) for n, q in (("r", 1), ("l", -1))}
SPAN = (1.25, 1.75, 1.05)
ARM_OPEN, ARM_SHUT = (20, -18, 12), (80, -80, 84)          # each piece of the arm: degrees from straight out toward the tail
# Feathers: piece of the arm, how far along it, length, width, angle when the wing is open, and when it is shut.
FEATHERS = [(0, .35, 1.75, .56, 90, 96), (0, .70, 1.95, .58, 87, 95), (1, .02, 2.15, .60, 83, 94), (1, .22, 2.30, .60, 79, 93), (1, .42, 2.42, .60, 74, 92), (1, .62, 2.55, .60, 68, 92), (1, .82, 2.68, .60, 62, 91),
            (2, .02, 2.82, .58, 54, 90), (2, .26, 2.98, .56, 45, 90), (2, .50, 3.10, .54, 35, 89), (2, .74, 3.12, .52, 24, 88), (2, .98, 3.00, .48, 12, 87)]
way = lambda n, a: V((cos(radians(a)) * (1 if n == "r" else -1), -sin(radians(a)), 0))
ARM = {}
for n in LEGS:
    p = [SHOULDER[n]]
    for a, l in zip(ARM_OPEN, SPAN):
        p.append(p[-1] + way(n, a) * l)
    ARM[n] = p
root_of = lambda n, k: ARM[n][FEATHERS[k][0]].lerp(ARM[n][FEATHERS[k][0] + 1], FEATHERS[k][1]) + Z * (.012 * (len(FEATHERS) - k))

bones = [("root", (0, 0, 0), (0, 0, .4), None), ("body", HIPS, HIPS + Y * .6, "root"), ("tail", TAIL_AT, TAIL_AT - Y * .5, "body")]
bones += [(f"neck_{i}", JOINTS[i], JOINTS[i + 1], f"neck_{i - 1}" if i else "body") for i in range(6)]
bones += [("head", SKULL, SKULL + FORE * .6, "neck_5"), ("jaw", JAW, JAW + FORE * .6, "head"), ("bill", on_head(0, .8, 0), TIP, "head"), ("crown", CROWN, CROWN + Z * .3, "head")]
for n, (h, k, s) in LEGS.items():
    bones += [(f"leg_{n}_a", h, k, "body"), (f"leg_{n}_b", k, s, f"leg_{n}_a"), (f"leg_{n}_c", s, s + Y * .3, f"leg_{n}_b")]
    bones += [(f"wing_{n}{i + 1}", ARM[n][i], ARM[n][i + 1], f"wing_{n}{i}" if i else "body") for i in range(3)]
    bones += [(f"feather_{n}{k}", root_of(n, k), root_of(n, k) + way(n, f[4]) * .5, f"wing_{n}{f[0] + 1}") for k, f in enumerate(FEATHERS)]
rig = skeleton(bones)
body, head, chin, beak, crown = (only(b) for b in ("body", "head", "jaw", "bill", "crown"))

def neck(p):
    """Smooth from one link of the neck to the next, from the breast up to the skull."""
    p = V(p)
    best = min(range(6), key=lambda i: (p - (JOINTS[i] + (JOINTS[i + 1] - JOINTS[i]) * clamp((p - JOINTS[i]).dot(JOINTS[i + 1] - JOINTS[i]) / LINK ** 2))).length)
    t = best + clamp((p - JOINTS[best]).dot(JOINTS[best + 1] - JOINTS[best]) / LINK ** 2, -.5, 1.5)
    w = mix({"body": 1}, {"neck_0": 1}, ramp(t, -.35, .30))
    for i in range(1, 6):
        w = mix(w, {f"neck_{i}": 1}, ramp(t, i - .32, i + .32))
    return mix(w, {"head": 1}, ramp(t, 5.8, 6.2))

# ---- small makers -----------------------------------------------------------------------------------------------------------
def plume(c, d, n, long, wide, weight, tint=stone, k=1., droop=.05, camber=.05, thick=.045, ragged=.05, shaft=None, rows=6, blunt=.0):
    """A stone feather from c along d, its face to n."""
    c, d, n = V(c), V(d).normalized(), V(n).normalized()
    s = d.cross(n).normalized()
    n = s.cross(d)
    shape = lambda t: (.36 + .64 * min(1, t / .42) ** .8) * (1 if t < .55 else max(0, 1 - ((t - .55) / .45) ** 1.7)) + blunt * (t > .95)
    grid = []
    for i in range(rows + 1):
        t = i / rows
        half = wide / 2 * shape(t)
        row = []
        for q in (-1, -.45, .45, 1):
            nick = random.uniform(-ragged, ragged) * long * .5 if abs(q) == 1 and 0 < i < rows else 0
            row.append((c + d * (long * t + nick * .5) + s * half * q * (1 + (random.uniform(-.10, .06) if abs(q) == 1 else 0)) - n * (camber * q * q * wide + droop * long * t * t), n))
        grid.append(row)
    sheet(grid, lambda p: tint(p, k), weight, thick, False, tone=(.74, 1.06), jitter=.025)
    if shaft:
        top = lambda t: c + d * long * t - n * (droop * long * t * t) + n * .012
        tube([top(t) for t in (.04, .35, .65, .93)], (shaft, shaft * .8, shaft * .55, .004), GOLD, weight, n=4, **metal)

def hub(c, axis, r, weight, deep=.10, studs=6):
    """A gold joint: a drum, a ring round it, and pins."""
    c, d = V(c), V(axis).normalized()
    d, u, w = frame_of(d)
    lathe(c, d, ((-deep, r * .86), (-deep * .8, r), (deep * .6, r), (deep, r * .82), (deep, r * .52), (deep * 1.5, r * .40), (deep * 1.5, r * .10)), worn(GOLD), weight, 16, **metal)
    band(c + d * deep * 1.02, d, r * .60, r * .74, deep * .22, BRIGHT, weight, 16, **metal)
    for k in range(studs):
        a = 2 * pi * k / studs
        stud(c + d * deep * .9 + (u * cos(a) + w * sin(a)) * r * .87, d, r * .085, BRIGHT, weight, tone=(.7, 1.1))

# ---- the trunk --------------------------------------------------------------------------------------------------------------
# y, half width, half height, middle height
GIRTH = [(-2.10, .08, .08, 3.44), (-1.70, .34, .26, 3.50), (-1.10, .64, .50, 3.60), (-.40, .86, .70, 3.74), (.30, .92, .78, 3.88), (.90, .80, .74, 4.02), (1.35, .54, .58, 4.20), (1.70, .30, .34, 4.40)]
def hide(th, y, out=0.):
    """th: degrees from the spine down its right side."""
    y = clamp(y, GIRTH[0][0], GIRTH[-1][0])
    a, b = next((a, b) for a, b in zip(GIRTH, GIRTH[1:]) if y <= b[0])
    t = clamp(ramp(y, a[0], b[0]))
    w, h, c = (lerp(a[k], b[k], t) for k in (1, 2, 3))
    s, k = sin(radians(th)), cos(radians(th))
    n = V((s / w, 0, k / h)).normalized()
    return V((s * w, y, c + k * h)) + n * out, n
rings([[hide(th, y, -.09)[0] for th in range(0, 360, 24)] for y in (-2.0, -1.7, -1.3, -.9, -.5, -.1, .3, .7, 1.05, 1.35, 1.62)], DARK, body, bevel=0)
for i in range(34):
    # Roots lie along flanks and belly, twisting round one another.
    th0, turn_, fat = 58 + 244 * i / 33, random.uniform(-34, 34), random.uniform(.055, .10)
    ys = steps(-1.95 + random.uniform(0, .5), 1.55, 11)
    tube([hide(th0 + turn_ * (y + .3) / 2 + 7 * sin(y * 3 + i), y, -.02 + .045 * sin(i * 2.1 + y * 2.4))[0] for y in ys], [fat * (.45 if k in (0, 11) else 1) for k in range(12)], bark, body, n=6, rough=.08, **wood)

def shingle(th, y, long, wide, lift=.05, k=1., shaft=None, up=.12):
    """A feather of the coat: it lies on the trunk and points at the tail."""
    c, n = hide(th, y, lift)
    far, _ = hide(th, max(-2.05, y - long), lift)
    d = (far - c).normalized() + n * up
    plume(c, d, n, long, wide, body, k=k, droop=.02, camber=.10, thick=.05, shaft=shaft, rows=4)
for r, y in enumerate((-1.15, -.72, -.28, .16, .58, .98, 1.30)):
    count = 7 if r < 6 else 5
    for j in range(count):
        th = (j - (count - 1) / 2) * (31 if r < 6 else 34) + (0 if r % 2 else 8 * (-1) ** j * 0)
        if abs(th) > 80 and y > .35:
            continue                                                  # its shoulders and its breast are open
        shingle(th, y, .92 - .05 * r + random.uniform(-.06, .06), .62 - .035 * r, .045 + .02 * r * .3, random.uniform(.94, 1.03), .016 if (j + r) % 3 == 0 else None)
for y, th in ((-.55, 4), (.10, -8), (.72, 6)):
    # Moss on its back, and light between the feathers of its spine.
    c, n = hide(th * 3, y, .13)
    hull([c + V((random.uniform(-.20, .20), random.uniform(-.26, .26), random.uniform(-.03, .05))) for _ in range(12)], worn(MOSS), body, bevel=0, tone=(.6, 1.15))
    c, n = hide(0, y - .22, .12)
    hull([c + V((q * .055, 0, 0)) for q in (-1, 1)] + [c + V((0, .16, .02)), c - V((0, .20, -.02)), c + n * .13, c - n * .05], GLOW, body, bevel=0, mat="glow", tone=(.9, 1.05))
sides(lambda s: [tube([hide(s * th, y + .10 * sin(radians(th - 20) * 2), .15)[0] for th in steps(24, 122, 9)], [.012, .035, .045, .05, .052, .05, .045, .04, .03, .008], worn(GOLD), body, n=6, **metal) for y in (-.50, .42)])

# Its heart, in the breast: a flower of violet light in a gold frame.
HEART, LOOKS = V((0, 1.50, 3.72)), V((0, .93, .10)).normalized()
_, hu, hw = frame_of(LOOKS)
disc = lambda a, r, out=0.: HEART + (hu * cos(a) + hw * sin(a)) * r + LOOKS * out
hull([disc(2 * pi * k / 16, r, o) for k in range(16) for r, o in ((.50, -.45), (.56, -.02))], DARK * .7, body, bevel=0)
for layer, (count, long, high, tint) in enumerate(((8, .50, .10, 1.), (8, .34, .19, .86), (5, .19, .27, 1.05))):
    for k in range(count):
        a = 2 * pi * k / count + layer * .4
        sheet([[(disc(a + e * w, r * long, high + .10 * sin(pi * r)), LOOKS) for e in (-1, 0, 1)] for r, w in ((.10, .30), (.38, .40), (.70, .30), (1., .03))], GLOW * tint, body, .02, False, mat="glow", tone=(.85, 1.05), jitter=.03)
band(HEART + LOOKS * .04, LOOKS, .52, .62, .05, worn(GOLD), body, 26, **metal)
for k in range(12):
    a = 2 * pi * k / 12
    long = .30 if k % 3 else .46
    hull([disc(a - .07, .60, .02), disc(a + .07, .60, .02), disc(a, .60, .09), disc(a, .58, -.03), disc(a + .10, .62 + long, -.10 - .16 * long)], BRIGHT if k % 3 else GOLD, body, **metal)
for s in (-1, 1):
    # Two gold crescents hold the breast, like the hoops of a lantern.
    tube([disc(s * a + pi / 2, .86 + .06 * sin(a * 2), -.24 - .10 * abs(a - 1.2)) for a in steps(.35, 2.2, 9)], (.01, .05, .07, .08, .085, .08, .07, .055, .035, .008), worn(GOLD), body, n=6, **metal)
    for th, y, long, wide in ((74, 1.42, .95, .56), (98, 1.20, .90, .52), (52, 1.55, .85, .50), (118, .92, .80, .46)):
        shingle(s * th, y, long, wide, .10, random.uniform(.96, 1.04), .018, up=.20)

# The tail: five long feathers.
for k in range(-2, 3):
    plume(TAIL_AT + V((.13 * k, .15, .05 - .03 * abs(k))), V((.20 * k, -1, -.16)), Z, 1.85 - .20 * abs(k), .52, only("tail"), k=1.02 - .03 * abs(k), shaft=.022, droop=.06)
    plume(TAIL_AT + V((.11 * k, .30, .13 - .03 * abs(k))), V((.16 * k, -1, -.12)), Z, 1.0, .46, only("tail"), k=1.04, droop=.04, rows=4)

# ---- the neck ----------------------------------------------------------------------------------------------------------------
def spine(t):
    """A point of the neck's middle line, 0 at the breast, 6 at the skull; its direction; and its outer side."""
    t = clamp(t, -.6, 6.)
    i = min(5, max(0, int(t)))
    smooth = lambda k: JOINTS[max(0, min(6, k))]
    a, b, c, d = smooth(i - 1), smooth(i), smooth(i + 1), smooth(i + 2)
    u = t - i
    p = .5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (3 * b - a - 3 * c + d) * u ** 3) if t >= 0 else b + (c - b).normalized() * t * LINK
    q = (c - b).normalized().lerp(((d - c) if i < 5 else (c - b)).normalized(), clamp(u - .5)).lerp((b - a).normalized() if i else (c - b).normalized(), clamp(.5 - u)).normalized()
    return p, q, V((0, -q.z, q.y))                                     # the last one looks back and up: the nape
thick_ = lambda t: lerp(.40, .19, clamp(t / 2.4) ** .7) - .02 * clamp((t - 3) / 3)
def collar(t, a, out=0.):
    """a: degrees round the neck from the nape, to its right."""
    p, d, nape = spine(t)
    n = nape * cos(radians(a)) + X * sin(radians(a))
    return p + n * (thick_(t) + out), n, d
rings([[collar(t, a, -.05)[0] for a in range(0, 360, 36)] for t in steps(-.5, 6., 26)], DARK, neck, bevel=0)
for i in range(9):
    # Roots wind up it.
    a0, turns, fat = 40 * i, (70 if i % 2 else -48), random.uniform(.05, .085)
    ts = steps(-.5, 5.95, 20)
    tube([collar(t, a0 + turns * t / 2 + 8 * sin(t * 2 + i), -.03 + .02 * sin(t * 3 + i * 2))[0] for t in ts], [fat * lerp(1.25, .66, clamp(t / 4)) for t in ts], bark, neck, n=5, rough=.08, **wood)
for k in range(15):
    # Feathers down the nape, each over the next one below it, and a pair beside it.
    t = .25 + 5.5 * k / 14
    for a in ((0,) if k % 2 else (-52, 52)):
        p, n, d = collar(t, a, .035)
        i = min(5, int(t))
        plume(p, -d * .9 + n * .22, n, lerp(1.05, .62, k / 14), lerp(.56, .36, k / 14), only(f"neck_{i}"), k=random.uniform(.95, 1.04), droop=.0, camber=.16, thick=.04, rows=4, shaft=.013 if a == 0 else None)
for t, r in ((1.0, .10), (2.9, .08), (4.7, .07)):
    # Gold collars.
    p, d, nape = spine(t)
    band(p, d, thick_(t) - .02, thick_(t) + r, .06, worn(GOLD), only(f"neck_{int(t)}"), 16, **metal)
    for s in (-1, 1):
        hub(p + X * s * (thick_(t) + r * .8), X * s, .13, only(f"neck_{int(t)}"), .04, 0)
for k in range(5):
    # A beard of thin feathers where the neck leaves the breast.
    a = 180 + (k - 2) * 34
    p, n, d = collar(.15 + .10 * abs(k - 2), a, .02)
    plume(p, -d * .7 + n * .5, n, .85 - .09 * abs(k - 2), .30, only("neck_0"), k=.97, droop=.02, camber=.1, rows=4)

# ---- the head ----------------------------------------------------------------------------------------------------------------
rings([[on_head(sin(a) * w, f, u + cos(a) * h) for a in [2 * pi * k / 12 for k in range(12)]] for f, w, h, u in ((-.30, .10, .10, .02), (-.16, .22, .23, .04), (.12, .29, .29, .05), (.42, .27, .25, .03), (.72, .18, .17, 0), (.92, .12, .12, -.01))], DARK, head, bevel=0)
def helm(f, a, out=0.):
    a = radians(a)
    w, h, u = [lerp(p, q, clamp(ramp(f, -.35, .95)) ** .9) for p, q in ((.30, .15), (.33, .15), (.06, .0))]
    bulge = 1 + .22 * sin(pi * clamp(ramp(f, -.35, .95)))
    return on_head(sin(a) * (w * bulge + out), f, u + cos(a) * (h * bulge + out)), X * sin(a) + UP_ * cos(a)
for s in (-1, 1):
    # The helmet's two halves, open round the eye, drawn out into points behind.
    grid = [[helm(f - (.10 + .34 * (1 - abs(v - .55) * 1.6)) * (i == 0), s * (2 + 92 * v), .03) for v in [j / 6 for j in range(7)]] for i, f in enumerate((-.34, -.12, .12, .36, .62, .94))]
    sheet(grid, stone, head, .05, False, holes=[(2, 4), (3, 4)] , tone=(.76, 1.07), jitter=.02, bevel=.008)
    tube([helm(f, s * (98 - 14 * clamp(f)), .035)[0] for f in (-.34, -.05, .25, .6, .96)], (.012, .032, .036, .03, .012), worn(GOLD), head, n=5, **metal)
    tube([helm(f, s * 5, .045)[0] for f in (-.40, -.05, .30, .65, 1.0)], (.006, .026, .030, .026, .012), BRIGHT, head, n=5, **metal)
    # The eye: a violet slit in a gold lid.
    eye = [helm(.18 + .10 * i, s * (72 - 5 * i + 2.2 * (i - 2) ** 2), .0)[0] for i in range(6)]
    tube(eye, (.015, .055, .075, .07, .05, .008), GLOW, head, n=6, bevel=0, mat="glow", tone=(1, 1), jitter=0)
    tube([p + UP_ * .085 for p in eye], (.008, .03, .036, .036, .03, .01), GOLD, head, n=5, **metal)
    hub(helm(.02, s * 88, .04)[0], X * s, .17, head, .05, 6)
    for f, a, long in ((-.18, 26, 1.05), (-.10, 58, .92), (-.05, 100, .75)):
        # Points of stone swept back over the neck.
        p, n = helm(f, s * a, .04)
        plume(p, -FORE + n * .26 + UP_ * .10, n, long, .30, head, k=1.03, droop=-.05, camber=.12, rows=4, shaft=.013)
plume(on_head(0, .02, .40), -FORE + UP_ * .34, UP_, 1.25, .34, head, k=1.05, droop=-.06, camber=.14, rows=5, shaft=.016)
def mandible(rows, weight, tint, n=8):
    rings([[on_head(sin(a) * w, f, u + cos(a) * h) for a in [2 * pi * k / n for k in range(n)]] for f, w, h, u in rows], tint, weight, tone=(.70, 1.12), jitter=.03)
mandible(((.70, .17, .15, .07), (1.05, .135, .12, .055), (1.7, .095, .085, .035), (2.5, .058, .052, .005), (3.1, .026, .026, -.015), (3.35, .004, .004, -.02)), beak, worn(GOLD))
mandible(((.62, .13, .085, -.115), (1.05, .10, .065, -.090), (1.7, .072, .048, -.065), (2.5, .044, .030, -.055), (3.12, .006, .006, -.045)), chin, worn(BRONZE))
for s in (-1, 1):
    tube([on_head(s * w, f, u) for f, w, u in ((.80, .165, .06), (1.4, .118, .045), (2.1, .080, .02), (2.8, .046, -.003))], (.018, .016, .012, .004), DARK, beak, n=4, bevel=0)
    for f, w in ((1.0, .14), (1.32, .122), (1.64, .10)):
        stud(on_head(s * w, f, .10), X * s + UP_ * .5, .024, BRIGHT, beak, tone=(.7, 1.1))

# The crown: a broken ring that hangs over it, four points, and petals.
on = lambda a, r, z=0.: CROWN + V((cos(a) * r, sin(a) * r, z))
for a0, a1 in ((.35, 3.30), (3.62, 5.90)):
    arc = steps(a0, a1, 12)
    sheet([[(on(a, .74 + .02 * sin(a * 5), z), V((cos(a), sin(a), 0))) for z in (-.09, .09)] for a in arc], worn(GOLD), crown, .07, False, tone=(.62, 1.14), bevel=.01)
    tube([on(a, .75, .10) for a in arc], [.022] * 13, BRIGHT, crown, n=4, **metal)
for a, high in ((.95, .34), (2.45, .42), (4.05, .38), (5.35, .30)):
    hull([on(a - .13, .72, .08), on(a + .13, .72, .08), on(a, .66, .08), on(a, .78, .08), on(a + .05, .80, .08 + high)], BRIGHT, crown, **metal)
for k in range(11):
    a, r, z = 2.399 * k, random.uniform(.55, 1.05), random.uniform(-.28, .42)
    c, d = on(a, r, z), V((random.uniform(-1, 1), random.uniform(-1, 1), random.uniform(-.4, .9))).normalized()
    _, u, w = frame_of(d)
    hull([c - d * .11, c + d * .11, c + u * .05, c - u * .05, c + w * .018, c - w * .018], GLOW, crown, bevel=0, mat="glow", tone=(.8, 1.05), jitter=.05)

# ---- legs ----------------------------------------------------------------------------------------------------------------------
for n, (h, k, s) in LEGS.items():
    q = 1 if n == "r" else -1
    a, b, c = (only(f"leg_{n}_{x}") for x in "abc")
    down = (k - h).normalized()
    front = X.cross(down) * -1
    front = front if front.y > 0 else -front
    # The thigh: roots under plates of stone.
    tube([h - down * .30 + V((-.04 * q, 0, 0)), h, h.lerp(k, .35), h.lerp(k, .75), k], (.20, .30, .25, .13, .10), bark, a, n=9, rough=.06, **wood)
    for i in range(4):
        out = (X * q * cos(i * 1.5 + .2) + front * sin(i * 1.5 + .2)).normalized()
        plume(h + out * .24 - down * .12, down + out * .02, out, 1.15 + .12 * (i % 2), .50, a, k=random.uniform(.95, 1.03), droop=-.04, camber=.12, rows=5, shaft=.016 if i % 2 == 0 else None)
    hub(k + X * q * .02, X * q, .19, b, .13, 6)
    hub(k - X * q * .10, -X * q, .15, b, .05, 0)
    shin = (s - k).normalized()
    # The stilt: pale stone, bound with gold.
    tube([k, k.lerp(s, .15), k.lerp(s, .55), k.lerp(s, .92), s], (.10, .105, .075, .085, .10), lambda p: stone(p, .98), b, n=8, rough=.05, tone=(.72, 1.06), bevel=0)
    plume(k + front * .10 - shin * .10, shin, front, .95, .24, b, k=1.03, droop=0, camber=.2, rows=4)
    for t in (.34, .62, .84):
        band(k.lerp(s, t), shin, .06, .115, .035, worn(GOLD), b, 10, **metal)
    # The foot: three toes ahead, one behind, on gold claws.
    hub(s + X * q * .02, X * q, .13, c, .11, 0)
    for deg, long in ((-32, .78), (0, .92), (32, .78), (180, .56)):
        d = V((sin(radians(deg)), cos(radians(deg)), 0))
        toe = [s + d * .04 - Z * .02, s + d * long * .35 + Z * .02, s + d * long * .75 - Z * .09, s + d * long - Z * .13]
        tube(toe, (.075, .062, .052, .040), lambda p: stone(p, .95), c, n=6, rough=.06, tone=(.68, 1.05), bevel=0)
        side = V((d.y, -d.x, 0))
        e = toe[-1]
        hull([e + side * .042, e - side * .042, e + Z * .05, e - d * .08, e + d * .26 - Z * .06], BRIGHT, c, **metal)

# ---- wings ---------------------------------------------------------------------------------------------------------------------
for n in LEGS:
    q = 1 if n == "r" else -1
    arm = ARM[n]
    for i in range(3):
        a, b, w = arm[i], arm[i + 1], only(f"wing_{n}{i + 1}")
        fat = (.20, .15, .11)[i]
        d = (b - a).normalized()
        across = Z.cross(d)
        for j in range(4):
            o = across * cos(j * pi / 2 + .4) + Z * sin(j * pi / 2 + .4)
            tube([a.lerp(b, t) + o * fat * (.5 + .15 * sin(t * 7 + j)) for t in (0, .3, .65, 1)], [fat * x for x in (.62, .72, .62, .50)], bark, w, n=6, rough=.08, **wood)
        # Shields of stone along the front of the arm, above and below.
        for up in (1, -1):
            for j in range(2 if i else 1):
                c = a.lerp(b, .04 + .46 * j) + Z * up * fat * .80 + V((0, .06, 0))
                plume(c, d, Z * up, (b - a).length * (.62 if i else 1.02), .44 - .05 * i, w, k=1.02 if up > 0 else .9, droop=.02, camber=.2, rows=4, shaft=.016 if up > 0 else None)
    for i, r in ((0, .42), (1, .22), (2, .20), (3, .10)):
        hub(arm[i] + Z * (.17 if i == 0 else .12), Z + X * q * (.5 if i == 0 else 0), r, only("body") if i == 0 else only(f"wing_{n}{min(i, 3)}"), .10 if i == 0 else .07, 8 if i == 0 else 5)
    for k, (piece, t, long, wide, a, _) in enumerate(FEATHERS):
        c, d, w = root_of(n, k), way(n, a), only(f"feather_{n}{k}")
        plume(c - d * .08, d, Z, long, wide, w, k=random.uniform(.93, 1.02), droop=.035, camber=.07, ragged=.045, shaft=.026, rows=8)
        plume(c - d * .14 + Z * .075, d, Z, long * .46, wide * 1.06, w, k=random.uniform(.99, 1.06), droop=.03, camber=.10, ragged=.04, rows=5)
        plume(c - d * .10 - Z * .06, d, -Z, long * .36, wide * .98, w, tint=lambda p, k: stone(p, k).lerp(SLATE, .25), k=.92, droop=.03, camber=.08, rows=4)
        # Its star: a gold ring on every feather, and a bar toward the arm.
        at = c + d * long * (.56 if k % 2 else .66) + Z * .02
        band(at, Z, .05, .09, .025, BRIGHT, w, 8, **metal)
        tube([at - d * .09, c + d * long * .40 + Z * .07], (.020, .020), GOLD, w, n=4, **metal)

# ---- poses ----------------------------------------------------------------------------------------------------------------------------
CHAINS = {n: Chain(*LEGS[n], (0, -1, .30)) for n in LEGS}
spin = lambda c, deg, axis, back: move(c) @ Matrix.Rotation(radians(deg), 4, axis) @ move(-V(back))
def solve(p):
    d = {"root": Matrix()}
    d["body"] = B = move((p["x"], p["y"], p["z"])) @ turn(HIPS, p["yaw"], "Z") @ turn(HIPS, p["pitch"], "X") @ turn(HIPS, p["roll"], "Y")
    d["tail"] = B @ turn(TAIL_AT, -p["tail"], "X")
    # The neck's links are given as they stand to the horizon, whatever the trunk does.
    at = B @ NECK_AT
    for i in range(6):
        side = Matrix.Rotation(radians(p["yaw"] + p["nyaw"] + p["nbend"] * i), 4, "Z")
        rise = p["low"] * (i / 5) + p[f"n{i}"]
        d[f"neck_{i}"] = move(at) @ side @ Matrix.Rotation(radians(rise - NECK_REST[i]), 4, "X") @ move(-JOINTS[i])
        at = d[f"neck_{i}"] @ JOINTS[i + 1]
    side = Matrix.Rotation(radians(p["yaw"] + p["nyaw"] + p["nbend"] * 6 + p["hyaw"]), 4, "Z")
    d["head"] = H = move(at) @ side @ Matrix.Rotation(radians(p["hp"] - HEAD_REST), 4, "X") @ Matrix.Rotation(radians(p["hroll"]), 4, "Y") @ move(-SKULL)
    d["jaw"] = H @ turn(JAW, -p["jaw"], "X")
    d["bill"] = H
    d["crown"] = move(H @ on_head(0, 0, 0) + V((0, 0, p["cz"])) + (H @ CROWN - H @ SKULL)) @ Matrix.Rotation(radians(p["cspin"]), 4, "Z") @ Matrix.Rotation(radians(p["ctilt"]), 4, "X") @ move(-CROWN)
    for n, (h, k, s) in LEGS.items():
        q = 1 if n == "r" else -1
        stood = s + V((q * p["out_" + n], p["fwd_" + n], p["up_" + n]))
        air = p["air_" + n]
        goal = B.inverted() @ stood.lerp(B @ stood, air)
        a, b, ankle = CHAINS[n].solve(goal)
        if air == 0 and p["up_" + n] == 0:
            fault("foot off its mark", (ankle - goal).length)
        d[f"leg_{n}_a"], d[f"leg_{n}_b"] = B @ a, B @ b
        level = Matrix.Identity(3).to_quaternion().slerp(B.to_3x3().to_quaternion(), air).to_matrix().to_4x4()
        d[f"leg_{n}_c"] = move(B @ ankle) @ level @ Matrix.Rotation(radians(-p["toe_" + n]), 4, "X") @ move(-s)
        o = p["open_" + n]
        c = SHOULDER[n] + V((q * .24 * (1 - clamp(o * 1.6)), 0, .04 * (1 - o)))
        P = B @ move(c) @ Matrix.Rotation(radians(-q * p["lift_" + n]), 4, "Y") @ Matrix.Rotation(radians(q * p["sweep_" + n]), 4, "Z") @ Matrix.Rotation(radians(p["twist_" + n]), 4, "X") @ move(-SHOULDER[n])
        joint = [SHOULDER[n]]
        for i in range(3):
            a = lerp(ARM_SHUT[i], ARM_OPEN[i], o)
            d[f"wing_{n}{i + 1}"] = P @ spin(joint[-1], -q * (a - ARM_OPEN[i]), "Z", ARM[n][i])
            joint.append(joint[-1] + way(n, a) * SPAN[i])
        for j, (piece, t, long, wide, a1, a0) in enumerate(FEATHERS):
            c = joint[piece].lerp(joint[piece + 1], t) + Z * (root_of(n, j).z - SHOULDER[n].z)
            # Each feather gives a little: the outer ones lag behind the arm.
            flex = Matrix.Rotation(radians(p["flex_" + n] * (j / 11) ** 1.5), 4, way(n, 90 + lerp(a0, a1, o)))
            d[f"feather_{n}{j}"] = P @ move(c) @ flex @ Matrix.Rotation(radians(-q * (lerp(a0, a1, o) - a1)), 4, "Z") @ move(-root_of(n, j))
    return d

both = lambda k, v: {k + n: v for n in LEGS}
links = lambda *a: {f"n{i}": float(v) for i, v in enumerate(a)}
WINGS_SHUT = dict(**both("open_", 0.), **both("lift_", -74.), **both("sweep_", 4.), **both("twist_", 0.), **both("flex_", 0.))
BASE = dict(x=0., y=0., z=0., yaw=0., pitch=0., roll=0., tail=0., **links(52, 104, 132, 108, 58, 8), low=0., nyaw=0., nbend=0., hp=-24., hyaw=0., hroll=0., jaw=0., cz=0., cspin=0., ctilt=8.,
            **both("fwd_", 0.), **both("out_", 0.), **both("up_", 0.), **both("toe_", 0.), **both("air_", 0.), **WINGS_SHUT)
make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)
within = lambda f, a, b: sin(pi * (f - a) / (b - a)) if a <= f <= b else 0
add = lambda *parts: {k: sum(p.get(k, 0) for p in parts) for k in set().union(*parts)}
def alive(f, loop=60):
    """The crown turns and bobs in every clip that goes round."""
    a = 2 * pi * f / loop
    return {"cz": .07 * sin(a), "ctilt": 5 * sin(a + 1)}

DRAWN = dict(y=-.35, z=-.12, pitch=9., **links(82, 140, 156, 118, 44, -18), hp=-40., tail=-10., **both("open_", .30), **both("lift_", -46.), **both("sweep_", 16.))
STRUCK = dict(y=.85, z=-.62, pitch=-20., **links(-6, 2, -8, -26, -42, -54), hp=-62., tail=24., **both("open_", .62), **both("lift_", 14.), **both("sweep_", -26.), **both("flex_", 10.))
def tip(changes):
    d = solve({**BASE, **changes})
    return d["head"] @ TIP
low, high = -40., 40.
for _ in range(40):
    # How far the neck must bend for the bill to go half a metre into the floor.
    mid = (low + high) / 2
    if tip(dict(STRUCK, low=mid)).z > -.45:
        high = mid
    else:
        low = mid
STRUCK["low"] = mid
REACH = tip(STRUCK)
print("REACH", [round(c, 3) for c in REACH], "neck bent by", round(mid, 2))
assert abs(REACH.z + .45) < .02 and 5 < REACH.y < 9

FLIGHT = dict(z=.25, pitch=-6., **links(40, 118, 160, 128, 30, -8), hp=-12., tail=-4., **both("air_", 1.), **both("fwd_", -2.75), **both("up_", 2.55), **both("out_", -.42), **both("toe_", -70.), **both("open_", 1.), **both("sweep_", 4.))
UPBEAT, DOWNBEAT = dict(**both("lift_", 44.), **both("flex_", -10.), **both("twist_", 6.)), dict(**both("lift_", -30.), **both("flex_", 16.), **both("twist_", -8.))
ONE_LEG = dict(up_l=1.25, fwd_l=-.10, out_l=-.35, toe_l=-60., air_l=1.)
ASLEEP = dict(BASE, z=-.10, pitch=6., roll=-2., x=.30, **links(66, 138, 170, 124, -8, -66), hp=-84., tail=-8., cz=-.62, ctilt=24., **ONE_LEG)
HUDDLED = dict(z=-.62, pitch=-8., **both("open_", .25), **both("lift_", -60.))

def stride(f):
    """One round of its walk: 36 frames, and 1.5 m of ground under each foot."""
    out, loop, stand, step = {}, 36, 22, 1.5
    for n, late in (("r", 0), ("l", 18)):
        t = (f - late) % loop
        u = max(0, (t - stand) / (loop - stand))
        out["fwd_" + n] = step * (.5 - t / stand) if t <= stand else step * (EASE["inout"](u) - .5)
        out["up_" + n], out["toe_" + n] = .62 * sin(pi * u), -44 * sin(pi * min(1, u * 1.25)) * (u < .8)
        out["out_" + n] = -.14
    a = 2 * pi * f / loop
    return add(out, alive(f, 36), {"z": -.17 + .05 * cos(2 * a), "roll": 2.4 * sin(a + .6), "yaw": 3 * cos(a), "pitch": 1.5 * sin(2 * a), "n0": 7 * sin(2 * a), "n1": 5 * sin(2 * a - .5), "n4": -8 * sin(2 * a - .3), "hp": 5 * sin(2 * a), "tail": 5 * sin(2 * a),
                                   "nyaw": -3 * cos(a), "lift_r": 2 * sin(a), "lift_l": -2 * sin(a)})
def breathe(f):
    a = 2 * pi * f / 60
    return add(alive(f), {"z": -.03 + .025 * cos(a), "n1": 4 * sin(a), "n4": -4 * sin(a), "hyaw": 16 * within(f, 6, 30) - 13 * within(f, 32, 56), "nyaw": 5 * sin(a), "tail": 4 * sin(a + 1), **both("lift_", 2.5 * sin(a)), "hroll": 8 * within(f, 8, 28)})
def flap(f, loop=26):
    a = 2 * pi * f / loop
    return add(alive(f, 26), {**both("lift_", 7 + 34 * cos(a)), **both("flex_", -13 * sin(a) - 2), **both("twist_", 7 * sin(a)), "z": -.22 * cos(a + .5), "pitch": 2.5 * sin(a), "n1": 4 * sin(a), "tail": 6 * sin(a)})
def glide(low_, high_):
    """One wing over the water, the other to the sky."""
    q = 1 if low_ == "r" else -1
    return dict(FLIGHT, z=1.32, roll=q * 26., pitch=-2., nyaw=-q * 14., hyaw=-q * 10., hroll=-q * 14., **{"lift_" + low_: -12., "lift_" + high_: 34., "flex_" + low_: -9., "flex_" + high_: -6., "sweep_" + low_: 9., "sweep_" + high_: -4., "twist_" + low_: 7.})
def tremble(f, low_):
    a = 2 * pi * f / 30
    return add(alive(f, 30), {"lift_" + low_: 1.6 * sin(a), "flex_" + low_: 3.5 * sin(2 * a), "z": .05 * sin(a), "roll": 1.2 * sin(a)})
def tug(f):
    """It pulls, three times, and beats its wings to help itself."""
    out = {}
    for a, b in ((12, 26), (34, 48), (56, 70)):
        k = max(0, within(f, a, b))
        out = add(out, {"pitch": 7 * k, "y": -.20 * k, "n0": 12 * k, "n1": 9 * k, "n2": -4 * k, "z": .10 * k, **both("lift_", 34 * within(f, a - 3, a + 7) - 26 * within(f, a + 6, b + 3)), **both("flex_", -10 * within(f, a - 3, a + 7) + 14 * within(f, a + 6, b + 3))})
    return add(out, {"cz": .05 * sin(f * .3), "cspin": 5 * sin(f * 1.9) * clamp(1 - f / 20)})

FALLEN = dict(BASE, z=-2.86, y=.10, pitch=-3., roll=5., **links(4, 6, -4, -10, -6, 0), nyaw=20., nbend=9., hp=-7., hyaw=6., hroll=36., jaw=9., tail=8., cz=-.95, ctilt=62., cspin=70.,
              fwd_r=1.15, out_r=.85, fwd_l=.75, out_l=.95, **both("up_", -.02), toe_r=6., toe_l=6., open_r=.95, open_l=.80, lift_r=-9., lift_l=-2., sweep_r=-8., sweep_l=-24., flex_r=1., flex_l=-2.)
CLIPS = [
    make("Sleep", (0, "line", ASLEEP), (60, "line", {}), also=lambda f: {"z": .02 * sin(2 * pi * f / 60), "n1": 1.5 * sin(2 * pi * f / 60), "cz": .04 * sin(2 * pi * f / 60), **both("lift_", 1.5 * sin(2 * pi * f / 60))}),
    # The bill comes off its breast, the crown rises, it opens both wings to the whole court, and calls.
    make("Wake", (0, "line", ASLEEP), (12, "inout", dict(**links(60, 120, 150, 112, 30, -30), hp=-50., cz=-.2)), (24, "inout", dict(BASE, z=-.08)), (32, "in", dict(HUDDLED)),
         (44, "out", dict(BASE, z=.10, y=-.2, pitch=17., **links(74, 88, 92, 84, 70, 58), hp=42., jaw=0., cz=.25, tail=-16., **both("open_", 1.), **both("lift_", 40.), **both("sweep_", 2.), **both("flex_", -8.))),
         (50, "out", dict(jaw=20., hp=50.)), (70, "line", dict(jaw=22., **both("lift_", 46.))), (90, "inout", BASE),
         also=lambda f: {"hroll": 5 * sin(f * 2.4) * clamp(within(f, 48, 72)), **both("flex_", 4 * sin(f * 1.7) * max(0, within(f, 46, 74))), "cspin": 180 * EASE["inout"](clamp((f - 30) / 50)) - 180 * (f >= 80)}),
    make("Idle", (0, "line", {}), (60, "line", {}), also=breathe),
    make("Walk", (0, "line", {}), (36, "line", {}), also=stride),
    # A hop to where it wants to stand, the neck drawn back like a bow, and down. Frame 30 strikes.
    make("Spear", (0, "line", {}), (4, "out", dict(z=-.62, pitch=-4., **both("open_", .35), **both("lift_", -40.))),
         (9, "out", dict(z=.95, pitch=6., **both("open_", .85), **both("lift_", 24.), **both("sweep_", 0.), **both("up_", .75), **both("toe_", -34.), **links(66, 122, 146, 114, 52, 0))),
         (15, "in", dict(BASE, **{**DRAWN, "z": -.50})), (20, "out", dict(DRAWN)), (27, "inout", dict(z=-.02, y=-.52, pitch=13., **links(92, 150, 164, 124, 42, -26), hp=-46.)), (30, "in", dict(STRUCK)), (34, "line", {}),
         (39, "out", dict(DRAWN, low=0., z=-.05, pitch=2.)), (48, "inout", BASE), also=lambda f: {"flex_r": 4 * sin(f * 1.8) * max(0, within(f, 17, 29)), "flex_l": 4 * sin(f * 1.8 + 1) * max(0, within(f, 17, 29)), "cz": .16 * within(f, 24, 40)}),
    # Struck aside: the bill flies up and its neck is drawn back again.
    make("Recoil", (0, "line", STRUCK), (5, "out", dict(DRAWN, low=0., hp=30., jaw=16., pitch=15., hroll=14.)), (13, "inout", dict(DRAWN, low=0., jaw=0., hroll=0.))),
    # The bill sits in the floor. It pulls until it is out (from frame 78 on).
    make("Stuck", (0, "line", STRUCK), (5, "out", dict(z=-.78, hroll=9., pitch=-23.)), (10, "inout", dict(z=-.62, hroll=-4., pitch=-20.)), (76, "line", {}), (81, "out", dict(DRAWN, low=0., y=-.7, z=-.18, pitch=20., hp=24., jaw=14., hroll=0., **both("open_", .8), **both("lift_", 24.))), (96, "inout", BASE), also=tug),
    # Both wings up, and down on whoever stands under it. Frame 18 strikes.
    make("Buffet", (0, "line", {}), (5, "out", dict(z=-.45, **both("open_", .5), **both("lift_", -20.))), (13, "out", dict(z=.12, pitch=12., y=-.15, **links(70, 126, 150, 118, 60, 4), hp=-34., **both("open_", 1.), **both("lift_", 62.), **both("sweep_", 10.), **both("flex_", -8.))),
         (18, "in", dict(z=-.50, pitch=-7., y=.1, **both("lift_", -24.), **both("sweep_", 24.), **both("flex_", 9.))), (23, "out", dict(z=-.30, **both("lift_", -28.), **both("flex_", 3.))), (38, "inout", BASE)),
    # One shoulder drops first (the wing that will be low); then up. The game lifts it.
    make("TakeOff", (0, "line", {}), (9, "inout", dict(z=-.80, pitch=-6., **both("open_", .55), **both("lift_", -20.), **links(44, 112, 146, 116, 48, 2))), (14, "out", dict(z=-.62, **both("open_", 1.), **both("lift_", 58.), **both("flex_", -10.))),
         (20, "in", dict(z=.30, pitch=4., **both("lift_", -34.), **both("flex_", 18.), **both("up_", .42), **both("toe_", -40.), **both("fwd_", -.3))), (28, "inout", dict(FLIGHT, z=.03, **both("lift_", 41.), **both("flex_", -2.), **both("twist_", 0.)))),
    make("Fly", (0, "line", dict(FLIGHT, **both("lift_", 0.))), (26, "line", {}), also=flap),
    make("SkimR", (0, "line", glide("r", "l")), (30, "line", {}), also=lambda f: tremble(f, "r")),
    make("SkimL", (0, "line", glide("l", "r")), (30, "line", {}), also=lambda f: tremble(f, "l")),
    # Wings up like a sail, feet ahead. Frame 13 touches.
    make("Land", (0, "line", dict(FLIGHT, **both("lift_", 20.))), (7, "out", dict(z=.10, pitch=26., **links(48, 100, 130, 108, 50, 2), hp=-22., **both("lift_", 56.), **both("flex_", -8.), **both("fwd_", .35), **both("up_", .30), **both("out_", 0.), **both("toe_", 24.), **both("air_", .6))),
         (13, "in", dict(z=-.35, pitch=10., **both("lift_", 6.), **both("flex_", 14.), **both("fwd_", 0.), **both("up_", 0.), **both("toe_", 0.), **both("air_", 0.))), (17, "out", dict(z=-.66, pitch=-3., **both("open_", .7), **both("lift_", -26.))), (28, "inout", BASE)),
    # It rises once more, its light goes out, its stilts give way, and it lies down on the water with its wings open.
    make("Fold", (0, "line", {}), (8, "out", dict(z=.12, y=-.25, pitch=20., **links(78, 96, 100, 96, 92, 84), hp=70., jaw=26., cz=.4, **both("open_", 1.), **both("lift_", 52.), **both("flex_", -8.))), (30, "line", dict(jaw=20., hp=60., **both("lift_", 34.))),
         (44, "in", dict(z=-1.35, y=0., pitch=2., roll=3., **links(56, 60, 52, 40, 24, 8), hp=-6., jaw=8., cz=.1, fwd_r=.5, out_r=.4, fwd_l=.3, out_l=.4, open_r=.95, open_l=.85, lift_r=16., lift_l=22., sweep_r=-4., sweep_l=-12.)),
         (58, "in", dict(FALLEN, z=-2.92)), (62, "out", dict(z=-2.82)), (67, "in", dict(z=-2.86)), (100, "line", dict(cspin=80.)), also=lambda f: {"hroll": 7 * sin(f * 2.2) * max(0, within(f, 8, 32)), **both("flex_", 5 * sin(f * 1.6) * max(0, within(f, 8, 34)))}),
]
bird, _ = finish(ROOT, "LanternHeron", rig, "HeronBody", actions=CLIPS, strength=2.4, shadow=.62)
span = bird.data.vertices
print("SIZE", *([round(f(v.co[i] for v in span), 2) for f in (min, max)] for i in range(3)))
(ROOT / "reach.json").write_text(json.dumps({"reach": round(REACH.y, 3), "strikes": 30, "buffet": 18, "touches": 13, "free": 78}, indent=1) + "\n", encoding="utf-8")

# ---- a bill of water -----------------------------------------------------------------------------------------------------------------
kept, BODY[:] = list(BODY), []
rings([[V((sin(a) * r * (1 + .10 * sin(a * 3 + h * 2)), cos(a) * r * (1 + .10 * sin(a * 3 + h * 2)), h)) for a in [2 * pi * k / 10 + h * .5 for k in range(10)]] for h, r in ((-.3, .02), (.1, .10), (.7, .20), (1.5, .31), (2.5, .40), (3.4, .36), (4.1, .20), (4.6, .02))], GLOW, None, mat="glow", bevel=0, tone=(.55, 1.05), jitter=.06)
for k in range(7):
    a = 2 * pi * k / 7
    o = V((cos(a), sin(a), 0))
    hull([o * .30 + V((-o.y, o.x, 0)) * .14, o * .30 - V((-o.y, o.x, 0)) * .14, o * .55 + Z * .12, o * .24, o * (.95 + .2 * (k % 2)) + Z * (.75 + .3 * (k % 3))], GLOW, None, mat="glow", bevel=0, tone=(.7, 1.05))
spear = joined(BODY, "HeronSpear")
BODY[:] = kept
bpy.ops.object.select_all(action="DESELECT")
spear.select_set(True)
bpy.context.view_layer.objects.active = spear
bpy.ops.export_scene.fbx(filepath=str(ROOT / "HeronSpear.fbx"), use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", colors_type="LINEAR", bake_anim=False)
spear.location = (0, 0, -30)

if PREVIEW:
    view = Preview(rig, (bird, spear), (1000, 760), line=.02)
    snow_ground("565a94")
    only_ = next((a[5:] for a in sys.argv if a.startswith("only=")), "")
    def look(name, clip_, frame, yaw, scale=12, focus=(0, .8, 4.3), lift=.35):
        view.pose(clip_, frame)
        view.shot(name, yaw, focus, scale, lift)
    if not only_ or only_ == "looks":
        look("a_front", "Idle", 1, 38)
        look("a_side", "Idle", 1, 90, lift=.12)
        look("a_back", "Idle", 1, 150)
        look("a_head", "Idle", 1, 60, 4.2, (0, 2.6, 6.2), .15)
        look("a_heart", "Idle", 1, 25, 3.8, (0, 1.2, 3.7), .1)
        look("a_open", "Wake", 56, 25, 17, (0, 0, 4.6), .15)
        look("a_top", "Wake", 56, 150, 17, (0, 0, 4.6), 1.2)
        look("a_game", "Walk", 9, 200, 13, (0, .5, 2.8), 1.05)
        spear.location = (0, 0, 0)
        bird.hide_render = True
        view.shot("a_spear", 40, (0, 0, 2), 6, .3)
        spear.location, bird.hide_render = (0, 0, -30), False
    if only_ != "looks":
        for c, frames, scale in (("Sleep", (1,), 9.5), ("Wake", (14, 33, 45, 60), 15), ("Walk", (1, 10, 19, 28), 10), ("Spear", (5, 10, 16, 28, 31, 40), 13), ("Recoil", (6, 14), 12), ("Stuck", (6, 18, 24, 82), 13), ("Buffet", (6, 14, 19, 24), 15), ("TakeOff", (10, 15, 21, 29), 15), ("Fly", (1, 8, 14, 20), 16),
                                 ("SkimR", (1,), 16), ("SkimL", (1,), 16), ("Land", (8, 14, 18), 15), ("Fold", (9, 31, 45, 59, 100), 16)):
            if only_ and c not in only_.split(","):
                continue
            for f in frames:
                look(f"c_{c}{f:02}", c, f, 55, scale * 1.15, (0, 1.5, 3.6))
lowest(rig, bird, CLIPS, -.40, skip=("bill", "jaw", "head", "crown"))
reopened(ROOT, "LanternHeron", ("root", "body", "neck_5", "head", "crown", "leg_r_c", "wing_l3", "feather_r11"), [c.name.split("|")[-1] for c in CLIPS])
