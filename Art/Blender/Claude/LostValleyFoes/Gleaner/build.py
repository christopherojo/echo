"""Claude's Gleaner: the hollow echo of a pear picker, bent low under a basket (docs/splashart/30-gleaner.png).

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [what ...]] [-- trial]
It is modelled as it stands in the game, stooped, on a skeleton of its own. The basket hangs on its back by two straps and is a bone of
its own; four pears and a fifth lie loose in it. The hook ("GleanerHook") is a piece of its own on the bone "hook", which can slide
through the right hand. Its strokes and clips are in poses.py, the pictures in views.py.
Writes Gleaner.fbx, Gleaner_Animations.fbx, Gleaner.materials.json, Gleaner.blend and contact.json.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from gleankit import *

ROOT = Path(__file__).resolve().parent
TRIAL = "trial" in sys.argv
start("GN", "caa0ff", 30)

ROBE, ROBE_DARK, ROBE_LIT, SASH = lin("80596f"), lin("573c50"), lin("9d748a"), lin("ab8a9e")
TROUSER, TROUSER_DARK, PATCH, ROPE, ROPE_LIT = lin("705660"), lin("4d3d48"), lin("b49c90"), lin("977659"), lin("c4a27c")
HAT, HAT_LIT, HAT_DARK = lin("b58a62"), lin("d6ad80"), lin("6b4a3a")
BASKET, BASKET_LIT, BASKET_DARK, LEATHER = lin("835a42"), lin("a87a58"), lin("4c3329"), lin("5e3c33")
SKIN, WRAP, MASK, INK = lin("cba0a2"), lin("c9b8ae"), lin("f3ecf4"), lin("1c1424")
VIOLET, VIOLET_LIT = lin("a37ad4"), lin("cdb0f2")
PETAL, PINK, HEART, LEAF, LEAF_DARK = lin("fdf3f7"), lin("eda7bd"), lin("b9405c"), lin("949a4e"), lin("5e6d40")
PEAR, PEAR_GREEN, PEAR_BLUSH = lin("dcb252"), lin("a8a24c"), lin("c47c3c")
HANDLE, HANDLE_DARK, RED, RED_DARK, STEEL, KEEN = lin("744a42"), lin("452a2c"), lin("d42c38"), lin("7c1424"), lin("8e8088"), lin("f7ded8")

# ---- the skeleton: a grown man bent at the hip, his back and his head carried forward ---------------------------------------------------
HIP, WAIST, CHEST, NECK, SKULL = V((0, -.100, .840)), V((0, -.060, .965)), V((0, .065, 1.120)), V((0, .275, 1.275)), V((0, .345, 1.330))
SHO, ELB, WRI = V((.200, .175, 1.185)), V((.272, .165, .905)), V((.255, .325, .690))
HIPJ, KNEE, ANK, BALL = V((.095, -.100, .830)), V((.135, .135, .475)), V((.140, -.085, .100)), V((.142, .045, .030))
FIST = WRI + V((0, 0, -.085))                                            # the middle of the right fist; the handle runs along +Y
m_ = lambda v, q: V((v.x * q, v.y, v.z))
# The basket: its floor, the way it stands (leaning on the back), and the way it faces.
TILT = radians(21)
B0, BA, BF = V((0, -.405, .985)), V((0, sin(TILT), cos(TILT))), V((0, cos(TILT), -sin(TILT)))
TALL = .47
in_basket = lambda x, f, h: B0 + X * x + BF * f + BA * h
HINGE = V((0, -.150, 1.090))
PEARS = [in_basket(*p) for p in ((.095, .100, .515), (-.100, .085, .520), (-.005, -.020, .555), (.120, -.055, .500), (-.115, -.075, .505))]
# Rags hang in five chains from the waist.
CHAINS = {"front": (V((0, .030, .930)), Y, (.20, .20)), "right": (V((.165, -.075, .930)), V((1, -.15, 0)).normalized(), (.22, .22)), "left": (V((-.165, -.075, .930)), V((-1, -.15, 0)).normalized(), (.22, .22)),
          "back_r": (V((.085, -.215, .945)), V((.42, -1, 0)).normalized(), (.24, .25, .26)), "back_l": (V((-.085, -.215, .945)), V((-.42, -1, 0)).normalized(), (.24, .25, .26))}
FLARE = {"front": 8, "right": 11, "left": 11, "back_r": 17, "back_l": 17}
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("pelvis", HIP, WAIST, "root"), ("spine", WAIST, CHEST, "pelvis"), ("chest", CHEST, NECK, "spine"), ("neck", NECK, SKULL, "chest"),
         ("Head", SKULL, SKULL + V((0, .02, .20)), "neck"), ("hat", (0, .385, 1.485), (0, .385, 1.63), "Head"), ("basket", HINGE, HINGE + BA * .3, "chest"), ("blossom", in_basket(0, -.03, TALL), in_basket(0, -.10, TALL + .2), "basket")]
bones.append(("strap", in_basket(0, .22, .32), in_basket(0, .22, .42), "chest"))
bones += [(f"pear_{i}", p, p + Z * .08, "basket") for i, p in enumerate(PEARS)]
for s, q in (("r", 1), ("l", -1)):
    bones += [(f"arm_{s}", m_(SHO, q), m_(ELB, q), "chest"), (f"fore_{s}", m_(ELB, q), m_(WRI, q), f"arm_{s}"), (f"hand_{s}", m_(WRI, q), m_(FIST, q), f"fore_{s}"),
              (f"thigh_{s}", m_(HIPJ, q), m_(KNEE, q), "pelvis"), (f"calf_{s}", m_(KNEE, q), m_(ANK, q), f"thigh_{s}"), (f"foot_{s}", m_(ANK, q), m_(BALL, q), f"calf_{s}"), (f"toe_{s}", m_(BALL, q), m_(BALL, q) + Y * .08, f"foot_{s}")]
bones.append(("hook", FIST, FIST + Y * .3, "hand_r"))
for name, (at, o, segs) in CHAINS.items():
    a, up = at, "pelvis"
    for k, l in enumerate(segs):
        t = radians(FLARE[name])
        b = a + (o * sin(t) - Z * cos(t)) * l
        bones.append((f"{name}_{k}", a, b, up))
        a, up = b, f"{name}_{k}"
rig = skeleton(bones)

# ---- what moves with what ---------------------------------------------------------------------------------------------------------------
#        y      z      rx    ry
SPINE = ((-.100, .800, .150, .122), (-.095, .890, .158, .128), (-.068, .970, .146, .120), (-.008, 1.062, .156, .128), (.066, 1.140, .182, .146), (.146, 1.202, .202, .146), (.222, 1.256, .172, .116), (.285, 1.296, .098, .088))
def spine_at(t):
    i = int(clamp(math.floor(t), 0, 6))
    return [lerp(a, b, t - i) for a, b in zip(SPINE[i], SPINE[i + 1])]
def trunk(t, a, out=0.):
    """A point on the robe over the trunk: t from the seat (0) to the neck (7); a: 0 right, 90 the back, 180 left, 270 the front."""
    y, z, rx, ry = spine_at(t)
    y0, z0, _, _ = spine_at(max(0, t - .5))
    y1, z1, _, _ = spine_at(min(6.99, t + .5))
    d = V((0, y1 - y0, z1 - z0)).normalized()
    n, a = V((0, -d.z, d.y)), radians(a)
    k = 1 + .035 * sin(5 * a + t * 1.7) + .02 * sin(9 * a - t * 3)
    return V((0, y, z)) + X * cos(a) * (rx * k + out) + n * sin(a) * (ry * k + out)
def trunk_out(t, a):
    return (trunk(t, a, .05) - trunk(t, a)).normalized()
def back(p):
    """Along the bent back, by how far forward and up."""
    s = p.y * .55 + p.z * .83
    w = mix({"pelvis": 1}, {"spine": 1}, ramp(s, .72, .80))
    w = mix(w, {"chest": 1}, ramp(s, .88, .98))
    return mix(w, {"neck": 1}, ramp(s, 1.18, 1.26))
def limb(upper, lower, joint, soft=.05):
    """Two bones either side of a joint, blended square to the line between them."""
    def w(p, s=None):
        s = "_r" if p.x > 0 else "_l"
        j = m_(joint, 1 if s == "_r" else -1)
        d = ((m_(ELB if joint is ELB else KNEE, 1 if s == "_r" else -1) - HEAD[upper + s]).normalized() + (TAIL[lower + s] - j).normalized()).normalized()
        return mix({upper + s: 1}, {lower + s: 1}, ramp((p - j).dot(d), -soft, soft))
    return w
arm, leg = limb("arm", "fore", ELB), limb("thigh", "calf", KNEE, .06)
sleeve = lambda p: mix({"chest": 1}, arm(p), ramp((p - m_(SHO, 1 if p.x > 0 else -1)).dot(V((.45 if p.x > 0 else -.45, 0, -1)).normalized()), -.05, .06))
trouser = lambda p: mix(leg(p), {"pelvis": 1}, ramp(p.z - .55 * abs(p.y + .1), .74, .86))
hand = lambda p: {"hand_r" if p.x > 0 else "hand_l": 1}
def foot(p):
    s = "_r" if p.x > 0 else "_l"
    return mix({"foot" + s: 1}, {"toe" + s: 1}, ramp(p.y, .02, .07))
def skirt(p):
    """Each rag goes with the one or two chains nearest to it, further down the lower it hangs."""
    u = V((p.x, p.y + .09, 0))
    u = u.normalized() if u.length > .01 else Y
    near = sorted(((max(0, u.dot(o)) ** 4, n) for n, (_, o, _) in CHAINS.items()), reverse=True)[:2]
    whole, out = sum(w for w, _ in near), {}
    for w, n in near:
        if w / whole < .06:
            continue
        at, o, segs = CHAINS[n]
        down = (at.z - p.z) / cos(radians(FLARE[n]))
        part, reach = {"pelvis": 1}, 0
        for k, l in enumerate(segs):
            part = mix(part, {f"{n}_{k}": 1}, ramp(down, reach - (.02 if k == 0 else .06), reach + .06))
            reach += l
        for b, v in part.items():
            out[b] = out.get(b, 0) + v * w / whole
    whole = sum(out.values())
    return {b: v / whole for b, v in out.items()}
basket, hat, head = only("basket"), only("hat"), only("Head")

cloth = lambda c, k=1.: (lambda p: c * (k * (.96 + .34 * noise.noise(V((p.x * 8, p.y * 7, p.z * 5))))))
def fray(c, top, long, far=VIOLET):
    """Cloth that turns to violet toward its torn end."""
    return lambda p: c.lerp(far, clamp((top - p.z) / long) ** 1.6) * (.96 + .3 * noise.noise(V((p.x * 8, p.y * 7, p.z * 5))))

# ---- the trunk ------------------------------------------------------------------------------------------------------------------------------
N = 14
loops = [[trunk(t, 360 * k / N) for k in range(N)] for t in (.15, 1.1, 2., 3., 4., 5., 6., 6.95)]
rings(loops, lambda p: ROBE_DARK.lerp(ROBE, clamp((p.z - .80) / .3)) * (.94 + .34 * noise.noise(p * 7)), back, bevel=0, tone=(.66, 1.08))
# Torn layers over the shoulders and round the neck; their ends come loose.
for k in range(9):
    a = 360 * (k + .5) / 9
    t0 = 6.75
    p = [trunk(t0, a, .012), trunk(5.9, a + random.uniform(-6, 6), .030), trunk(5.0 + random.uniform(-.4, .3), a + random.uniform(-9, 9), .036)]
    rag(p, (.100, .125), trunk_out(5.8, a), cloth(ROBE_LIT if k % 2 else SASH, .95), back, thick=.012, jag=.25)
for q in (-1, 1):
    for a, t0, t1, w, c in ((8, 5.9, 3.9, .11, ROBE_LIT), (38, 5.7, 3.4, .12, ROBE), (-28, 5.6, 3.7, .10, ROBE)):
        a_ = a if q > 0 else 180 - a
        rag([trunk(t0, a_, .016), trunk((t0 + t1) / 2, a_, .030), trunk(t1, a_ + random.uniform(-6, 6), .046)], (w * .9, w), trunk_out((t0 + t1) / 2, a_), cloth(c), back, thick=.012)
# A hood he no longer wears lies bunched round his neck and fills the hollow behind it.
c0, n_, d_ = V((0, .262, 1.292)), V((0, -.66, .75)), V((0, .75, .66))
def hood(a, r, up):
    k = 1 + .10 * sin(3 * a + 1) + .06 * sin(7 * a)
    return c0 + (X * cos(a) * 1.12 + n_ * sin(a)) * r * k + d_ * up + Z * .030 * max(0, sin(a))
rings([[hood(2 * pi * k / 10, r, up) for k in range(10)] for r, up in ((.150, -.075), (.168, -.020), (.138, .035), (.082, .030))], lambda p: ROBE.lerp(ROBE_LIT, .4) * (.92 + .5 * noise.noise(p * 11)), back, caps=(False, True), bevel=0, tone=(.60, 1.10))
# Holes: a black torn edge, and the violet light that is all there is inside.
TEAR = ((-1.0, -.20), (-.60, -.70), (-.14, -.62), (.26, -.95), (.50, -.60), (.98, -.46), (.78, .10), (.95, .48), (.40, .64), (.12, .96), (-.30, .58), (-.84, .52))
def hole(at, way, w, h, weight, flip=1, up=1):
    """A torn place. at(x, y, out): a point on the cloth, x across and y along, in metres from the middle of the hole."""
    for shape, out, tint, kw in ([[(x * 1.12, y * 1.14) for x, y in TEAR], .012, INK, {}], [[(x * .84, y * .82) for x, y in TEAR], .017, GLOW, glowing], [((-.62, .60), (-.44, .66), (.60, -.52), (.48, -.62)), .021, ROBE_DARK, {}]):
        pts = [at(x * w * flip, y * h * up, out) for x, y in shape]
        c = sum(pts, V()) / len(pts)
        if sum(((a - c).cross(b - c) for a, b in zip(pts, pts[1:] + pts[:1])), V()).dot(way) < 0:
            pts = pts[::-1]
        decal(pts, tint, weight, **kw)
def in_trunk(t, a):
    return lambda x, y, out: trunk(t + y / .095, a - math.degrees(x / .175), out)
for q in (0, 1):
    for i, (t, a, w, h) in enumerate(((3.05, -4, .112, .080), (3.8, -48, .066, .050), (5.0, 28, .066, .050))):
        a = 180 - a if q else a
        hole(in_trunk(t, a), trunk_out(t, a), w, h, back, flip=1 if (i + q) % 2 else -1, up=-1 if i == 1 else 1)
for q in (0, 1):
    hole(in_trunk(6.0, 100 - 20 * q + (28 if q else -28)), trunk_out(6.0, 72 if not q else 108), .050, .045, back, flip=1 - 2 * q)
# ---- rope: a belt with a knot, and a line over the chest --------------------------------------------------------------------------------------
def cord(path, r, weight, closed=False, n=4):
    """Two plies: the tint goes over along it."""
    path = [V(p) for p in path]
    loops, count = [], len(path)
    for i, p in enumerate(path):
        d = (path[(i + 1) % count if closed else min(i + 1, count - 1)] - path[i - 1 if closed else max(i - 1, 0)]).normalized()
        _, u, w = frame_of(d)
        loops.append([p + (u * cos(a) + w * sin(a)) * r * (1.12 if i % 2 else .90) for a in [2 * pi * k / n + i * .5 for k in range(n)]])
    rings(loops, ROPE, weight, closed=closed, bevel=0, tone=(.66, 1.12), by_face=lambda f: ROPE_LIT if (f.index // n + f.index) % 2 else ROPE)
cord([trunk(1.85 + .12 * sin(radians(a)), a, .018) for a in range(0, 360, 24)], .021, back, closed=True)
cord([trunk(t, a, .022) for t, a in ((2.2, 62), (2.6, 30), (3.15, 4), (3.8, -26), (4.5, -58), (5.2, -96), (5.8, -140), (6.2, -178), (6.1, 150))], .019, back)
KNOT = trunk(1.8, -58, .040)
hull([KNOT + V((cos(a) * .040, .024 * h, sin(a) * .036)) for a in [2 * pi * k / 7 for k in range(7)] for h in (-1, 1)], ROPE_LIT, skirt, bevel=0, tone=(.6, 1.1))
for dx, dy, long in ((.030, .030, .30), (-.020, .040, .38)):
    e = KNOT + V((dx, dy, -long))
    cord([KNOT, KNOT + V((dx * .5, dy, -long * .45)), e], .014, skirt, n=3)
    lathe(e + Z * .02, -Z, ((0, .012), (.025, .024), (.095, .032)), ROPE_LIT, skirt, 5, tone=(.6, 1.1))

# ---- rags from the waist ------------------------------------------------------------------------------------------------------------------------
def flag(rows, out, tint, weight, thick=.010, teeth=(.4, 1., .55), **kw):
    """Cloth from rows of points, thin as a lens, its lower edge torn into one long tooth for each column (as a part of a row's height)."""
    bm = bmesh.new()
    wide, layers = len(rows[0]), []
    for row in rows:
        mid = [0 < j < wide - 1 for j in range(wide)]
        over = [bm.verts.new(p + out(p) * (thick if m else 0)) for p, m in zip(row, mid)]
        layers.append((over, [bm.verts.new(p - out(p) * thick * .5) if m else v for p, m, v in zip(row, mid, over)]))
    for (a, a_), (b, b_) in zip(layers, layers[1:]):
        for j in range(wide - 1):
            bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
            bm.faces.new((a_[j], a_[j + 1], b_[j + 1], b_[j]))
    over, below = layers[-1]
    for j in range(wide - 1):
        fall = (rows[-1][j] + rows[-1][j + 1] - rows[-2][j] - rows[-2][j + 1]) * .5 * teeth[j % len(teeth)]
        tip = bm.verts.new((rows[-1][j] + rows[-1][j + 1]) / 2 + fall + (rows[-1][j + 1] - rows[-1][j]) * random.uniform(-.3, .3))
        ring = [over[j], over[j + 1]] + ([below[j + 1]] if below[j + 1] is not over[j + 1] else []) + ([below[j]] if below[j] is not over[j] else [])
        for v, w in zip(ring, ring[1:] + ring[:1]):
            bm.faces.new((v, w, tip))
    ends = [layers[0][0][j] for j in range(wide)] + [layers[0][1][j] for j in range(wide - 2, 0, -1)]
    if len(ends) > 2:
        bm.faces.new(ends)
    return commit(bm, tint, weight, **{"bevel": 0, "tone": (.68, 1.10), "jitter": .05, **kw})
def hang(a, long, wide, tint, drift=0., out=.012, n=3, cols=2, top=.955, teeth=(1., .45), belly=.02):
    """A torn piece of the skirt. a: 0 right, 90 the front, 180 left, 270 behind; behind they stream away from him."""
    a = radians(a)
    o = V((cos(a), sin(a), 0))
    side = V((-o.y, o.x, 0))
    behind = clamp(-o.y)
    p0 = V((cos(a) * (.158 + out), -.082 + sin(a) * (.130 + out), top + (.012 if sin(a) < 0 else 0)))
    rows = []
    for k in range(n + 1):
        t = k / n * .82
        c = p0 + o * long * ((.13 + .24 * behind) * t + .10 * behind * t * t) + side * drift * t * t - Z * long * t * (1 - .06 * behind * t)
        w = wide * (.70 + .62 * t + (random.uniform(-.14, .14) if k else 0))
        # It lies round him above and falls in folds below.
        rows.append([c + side * w * u - o * (abs(u) * w * .45 * (1 - t) - (belly * (1 if j % 2 else -1) * t)) + Z * (random.uniform(-.03, .03) * long if k == n else 0) for j, u in enumerate([i / cols - .5 for i in range(cols + 1)])])
    flag(rows, lambda p: o, tint, skirt, thick=.012, teeth=teeth)
# An inner layer, dark; over it mauve pieces, the pale sash in front, and behind three long flags that stream when he moves.
for a, long, wide in ((25, .42, .23), (68, .38, .18), (112, .39, .18), (155, .43, .23), (212, .52, .24), (270, .60, .24), (328, .54, .24)):
    hang(a, long, wide, cloth(ROBE_DARK), out=-.004, n=2)
for a, long, wide, c, drift, teeth in ((0, .47, .20, ROBE, .02, (1., .4)), (40, .36, .15, ROBE_LIT, -.03, (.5, 1.)), (180, .46, .20, ROBE, -.02, (.4, 1.)), (142, .37, .15, ROBE_LIT, .03, (1., .5))):
    hang(a, long, wide, fray(c, .955 - long * .5, long * .60), drift, out=.012, teeth=teeth)
for a, long, wide, c, drift in ((82, .46, .105, SASH, .03), (58, .32, .085, SASH * .92, .02)):
    hang(a, long, wide, fray(c, .955 - long * .5, long * .7, VIOLET_LIT), drift, out=.026, n=3, teeth=(1., .35), belly=.012)
for a, long, wide, c, drift, teeth in ((236, .74, .22, ROBE_LIT, .07, (.35, 1., .5)), (304, .78, .22, ROBE_LIT, -.07, (.5, 1., .3)), (270, .70, .19, ROBE, .02, (1., .3, .8))):
    hang(a, long, wide, fray(c, .955 - long * .42, long * .60, VIOLET), drift, out=.020, n=4, cols=3, teeth=teeth, belly=.03)
# What has already come loose from him hangs in the air close by.
def flake(p, long, weight):
    p, d = V(p), V((random.uniform(-.6, .6), random.uniform(-1, .2), random.uniform(-.5, .8))).normalized()
    _, u, w = frame_of(d)
    hull([p - d * long * .5, p + d * long * .5, p + u * long * .20 + d * long * .1, p - u * long * .16 - d * long * .1, p + w * long * .04], GLOW, weight, **glowing)
for x, y, z, long in ((.21, -.40, .40, .085), (-.24, -.42, .34, .075), (.05, -.50, .30, .070), (-.05, -.46, .45, .055), (.27, -.24, .50, .055), (-.28, -.20, .52, .060)):
    flake((x, y, z), long, skirt)
# ---- legs: patched trousers to below the knee, bandaged shins, sandals of straw -----------------------------------------------------------------------
hull([V((sx * w, y, z)) for z, w, y0, y1 in ((.93, .135, -.205, .040), (.80, .150, -.220, .045), (.72, .075, -.150, .020)) for sx in (-1, 1) for y in (y0, y1)], cloth(TROUSER_DARK), only("pelvis"), bevel=0)
def one_leg(s):
    q = lambda v: m_(V(v), s)
    h, k, n = q(HIPJ), q(KNEE), q(ANK)
    down, low = (k - h).normalized(), (n - k).normalized()
    path = [h + Z * .045 - down * .02, h + down * .13, h + down * .28, k + V((0, .014, .0)), k + low * .10, k + low * .165]
    tube(path, (.112, .124, .122, .112, .108, .128), lambda p: TROUSER_DARK.lerp(TROUSER, clamp((p.z - .20) / .25)) * (.95 + .34 * noise.noise(p * 9)), trouser, n=8, rough=.05, bevel=0, tone=(.66, 1.08))
    # The hem has come to pieces.
    _, u, w = frame_of(low)
    for j in range(5):
        a = 2 * pi * j / 5 + .3
        o = u * cos(a) + w * sin(a)
        b = k + low * .145 + o * .112
        rag([b, b + low * .05 + o * .012, b + low * random.uniform(.09, .15) + o * .018], (.118, .090), o, cloth(TROUSER, 1.02 if j % 2 else .84), only("calf_r" if s > 0 else "calf_l"), thick=.010, jag=.18)
    tube([k + low * .08, k + low * .22, n + Z * .012], (.050, .054, .032), SKIN * .92, leg, n=6, bevel=0, tone=(.70, 1.05))
    wrapped([k + low * .262, n + Z * .030, n - Z * .012], (.060, .049, .048), WRAP, lambda p, s=s: mix({"calf_r" if s > 0 else "calf_l": 1}, {"foot_r" if s > 0 else "foot_l": 1}, ramp(.12 - p.z, -.02, .03)), turns=3, n=6, step=.010)
    # A bare foot on a sole of plaited straw.
    x = s * .141
    hull([V((x + sx * w, y, z)) for y, w, z in ((-.140, .026, .034), (-.130, .032, .085), (-.085, .038, .110), (-.02, .040, .092), (.045, .046, .062), (.100, .044, .048), (.128, .034, .034)) for sx in (-1, 1)], SKIN, foot, bevel=0, tone=(.70, 1.08))
    for j in range(3):
        # Toes.
        hull([V((x + s * (-.028 + .027 * j) + dx, y - .009 * j, z)) for dx in (-.0125, .0125) for y, z in ((.095, .026), (.100, .050), (.145, .026), (.138, .044))], SKIN * 1.04, foot, bevel=0, tone=(.7, 1.08))
    hull([V((x + sx * w, y, z)) for y, w in ((-.158, .034), (-.08, .049), (.04, .058), (.125, .050), (.160, .026)) for sx in (-1, 1) for z in (.0, .026)], ROPE, foot, bevel=0, tone=(.6, 1.06), by_face=lambda f: random.uniform(.82, 1.1))
    for y, z, wide in ((.078, .064, .053), (.0, .092, .050)):
        tube([(x - wide, y - .012, .016), (x - wide * .6, y, z * .92), (x + wide * .7, y, z * .90), (x + wide, y - .012, .016)], [.0085] * 4, ROPE_LIT, foot, n=3, bevel=0)
sides(one_leg)
# Patches, sewn on with big stitches.
def patch_on(c, out, up, pts, tint, weight, stitch=.016):
    c, out = V(c), V(out).normalized()
    u = V(up) - out * V(up).dot(out)
    u.normalize()
    r = u.cross(out)
    at = lambda x, y, h: c + r * x + u * y + out * (h - .55 * (x * x + y * y))
    ring = [at(x, y, .006) for x, y in pts]
    if (ring[1] - ring[0]).cross(ring[2] - ring[1]).dot(out) < 0:
        ring, pts = ring[::-1], pts[::-1]
    bm = bmesh.new()
    mid = bm.verts.new(c + out * .012)
    vs = [bm.verts.new(p) for p in ring]
    for a, b in zip(vs, vs[1:] + vs[:1]):
        bm.faces.new((mid, a, b))
    commit(bm, cloth(tint), weight, bevel=0, tone=(.90, 1.04), jitter=.03, keep=True)
    for (x0, y0), (x1, y1) in zip(pts, pts[1:] + pts[:1]):
        for t in (.30, .72):
            x, y = lerp(x0, x1, t), lerp(y0, y1, t)
            nx, ny = (y1 - y0), -(x1 - x0)
            l = math.hypot(nx, ny)
            nx, ny, tx, ty = nx / l * stitch, ny / l * stitch, (x1 - x0) / l * .0035, (y1 - y0) / l * .0035
            decal([at(x + a * nx + b * tx, y + a * ny + b * ty, .014) for a, b in ((-1, -1), (-1, 1), (1, 1), (1, -1))][::1], INK * 1.5, weight, keep=False)
patch_on(HIPJ.lerp(KNEE, .66) + V((.112, .012, .030)), (1, -.02, .30), KNEE - HIPJ, [(-.092, -.090), (-.100, .050), (-.030, .104), (.074, .092), (.096, -.030), (.040, -.108)], PATCH, trouser)
patch_on(m_(KNEE, -1) + V((-.020, .118, .010)), (-.2, 1, .25), Z, [(-.055, -.055), (-.060, .050), (.010, .066), (.060, .040), (.052, -.055)], PATCH * .86, trouser)

# ---- arms: wide torn sleeves, thin forearms in bandage --------------------------------------------------------------------------------------------------
def one_arm(s):
    q = lambda v: m_(V(v), s)
    a, b, c = q(SHO), q(ELB), q(WRI)
    d, e = (b - a).normalized(), (c - b).normalized()
    _, u, w = frame_of(d)
    ring = lambda p, r, zig=0., n=8: [p + (u * cos(t) + w * sin(t)) * r + d * (zig if j % 2 else -zig * .3) for j, t in enumerate([2 * pi * j / n for j in range(n)])]
    rings([ring(a - d * .070 - X * s * .070, .070), ring(a - d * .020 - X * s * .012, .104), ring(a + d * .08, .104), ring(a + d * .18, .106), ring(a + d * .245, .118, .030), ring(a + d * .235, .092), ring(a + d * .16, .055)],
          lambda p: (ROBE_LIT if (p - a).dot(d) < .20 else ROBE) * (.95 + .34 * noise.noise(p * 9)), sleeve, bevel=0, tone=(.66, 1.08), by_face=lambda f: INK if 32 <= f.index < 48 else 1.)
    for j, t in enumerate((.4, 1.9, 3.4, 4.9)):
        o = u * cos(t) + w * sin(t)
        p0 = a + d * .19 + o * .106
        long = random.uniform(.13, .21)
        rag([p0, p0 + d * long * .5 + o * .018, p0 + d * long + o * .016], (.100, .078), o, cloth(ROBE if j % 2 else ROBE_LIT), arm, thick=.010)
    # Its flesh is thin and pale; from the wrist up it is wound in cloth.
    tube([a + d * .15, b - d * .005, b + e * .13, c], (.048, .048, .043, .030), SKIN, arm, n=6, bevel=0, tone=(.68, 1.08))
    wrapped([b + e * .115, c - e * .005], (.047, .037), WRAP, arm, turns=3, n=6, step=.010)
    rag([c - e * .03 + u * .03, c + e * .01 + u * .055, c + e * .07 + u * .060], (.030, .026), u, WRAP, only("fore_r" if s > 0 else "fore_l"), thick=.006)
    wrapped([c - e * .02, c - Z * .018], (.034, .034), WRAP * .94, hand, turns=1, n=6, step=.006)
sides(one_arm)
for s in (-1, 1):
    # The light shows through his sleeves too, on the outer side.
    a, b = m_(SHO, s), m_(ELB, s)
    d = (b - a).normalized()
    out_ = (X * s + Y * .25 - d * (X * s + Y * .25).dot(d)).normalized()
    turn_ = d.cross(out_)
    at = lambda x, y, h, a=a, d=d, o=out_, u=turn_: a + d * (.105 + y) + (o * cos(x / .105) + u * sin(x / .105)) * (.1055 + h)
    hole(at, out_, .070, .066, arm, flip=s)
# The right hand is shut round the handle.
G = FIST
hull([G + V((x, y, z)) for y, k in ((-.044, .92), (.0, 1.04), (.044, .96)) for x, z in ((.020 * k, .072), (.036 * k, .030), (.034 * k, -.012), (-.006, .074), (.004, .020))], SKIN, hand, bevel=0, tone=(.70, 1.08))
for k in range(4):
    y = -.036 + .0235 * k
    tube([G + V((.034, y, .010)), G + V((.022, y, -.032)), G + V((-.020, y, -.030)), G + V((-.029, y, .006))], (.0135, .0140, .0135, .0100), SKIN * (1.05 if k % 2 else .98), hand, n=4, bevel=0, tone=(.70, 1.08))
tube([G + V((.004, .030, .052)), G + V((-.024, .052, .034)), G + V((-.026, .062, .006))], (.015, .0135, .010), SKIN * 1.04, hand, n=5, bevel=0, tone=(.70, 1.08))
# The left is half open, for picking.
L = m_(WRI, -1)
hull([L + V((x, y, z)) for z, y0, y1, k in ((.004, -.026, .026, .020), (-.045, -.042, .040, .022), (-.088, -.042, .038, .017)) for y in (y0, y1) for x in (-k, k * .7)], SKIN, hand, bevel=0, tone=(.70, 1.08))
for k in range(4):
    y = -.033 + .0225 * k
    long = (.040, .048, .050, .044)[k]
    tube([L + V((-.004, y, -.082)), L + V((.004, y * 1.05, -.086 - long)), L + V((.026, y * 1.05, -.092 - long * 1.55)), L + V((.048, y * 1.02, -.094 - long * 1.75))], (.0135, .0130, .0115, .0075), SKIN * (1.05 if k % 2 else .98), hand, n=4, bevel=0, tone=(.70, 1.08))
tube([L + V((.0, .030, -.030)), L + V((.020, .058, -.062)), L + V((.036, .066, -.096))], (.0150, .0135, .0085), SKIN * 1.04, hand, n=5, bevel=0, tone=(.70, 1.08))

# ---- the head: hollow and dark, a white mask on it with light in the cracks ------------------------------------------------------------------------------
tube([(0, .235, 1.262), (0, .310, 1.312), (0, .355, 1.360)], (.066, .058, .060), INK * 1.8, lambda p: mix({"chest": .5, "neck": .5}, {"Head": 1}, ramp(p.y, .24, .34)), n=8, bevel=0)
HC = V((0, .385, 1.405))
rings([oval((0, cy, z), rx, ry, 9) for z, rx, ry, cy in ((1.265, .046, .046, .418), (1.320, .080, .086, .392), (1.420, .100, .110, .378), (1.510, .092, .102, .374))], INK * 1.5, head, bevel=0)
class Face(Mask):
    """A long narrow plate with a straight nose, no mouth at all."""
face_ = Face((0, .432, 1.370), .103, .152, .078, .34, .018)
grow = lambda pts: [(x * 1.09, 1.370 + (z - 1.375) * 1.10) for x, z in pts]
face_.build(MASK, count=16, levels=(0., .42, .78, 1.), smooth=False, tone=(.84, 1.03), jitter=.012)
for s in (-1, 1):
    # Narrow eyes that rise outward: black, and a violet ember far in.
    face_.decal(grow([(s * x, z) for x, z in ((.012, 1.380), (.028, 1.402), (.054, 1.416), (.080, 1.418), (.066, 1.396), (.038, 1.381))]), INK, .0035)
    face_.decal(grow([(s * x, z) for x, z in ((.030, 1.391), (.047, 1.405), (.063, 1.408), (.052, 1.392))]), GLOW, .0052, mat="glow")
def crack(path, wide=.0026, tint=INK, out=.0028, **kw):
    for i, ((x0, z0), (x1, z1)) in enumerate(zip(path, path[1:])):
        end = i == len(path) - 2
        l = math.hypot(x1 - x0, z1 - z0)
        nx, nz = -(z1 - z0) / l * wide, (x1 - x0) / l * wide
        pts = [(x0 + nx, z0 + nz), (x0 - nx, z0 - nz)] + ([(x1, z1)] if end else [(x1 - nx, z1 - nz), (x1 + nx, z1 + nz)])
        face_.decal(grow(pts), tint, out, **kw)
# The light in it shows through a broken place at the temple and along the widest crack.
face_.decal(grow([(.040, 1.446), (.066, 1.458), (.084, 1.436), (.070, 1.420), (.052, 1.428)]), INK, .0032)
face_.decal(grow([(.047, 1.445), (.064, 1.451), (.077, 1.436), (.067, 1.426), (.053, 1.432)]), GLOW, .0050, mat="glow")
crack([(.052, 1.386), (.044, 1.362), (.058, 1.336), (.040, 1.306), (.046, 1.282)], .0040, GLOW, .0040, mat="glow")
for path in ([(.044, 1.362), (.020, 1.350), (.012, 1.330)], [(.058, 1.336), (.078, 1.344)], [(-.030, 1.505), (-.022, 1.470), (-.040, 1.444), (-.028, 1.420)], [(-.052, 1.384), (-.062, 1.352), (-.046, 1.322), (-.056, 1.300)], [(-.046, 1.322), (-.024, 1.312)]):
    crack(path)
for s in (-1, 1):
    # A few black strands beside it.
    for y, x, long in ((.408, .101, .15), (.368, .106, .20), (.330, .098, .17)):
        p = V((s * x, y, 1.440))
        rag([p, p + V((s * .008, -.004, -long * .5)), p + V((s * -.006, .010, -long))], (.050, .034), (s, .2, 0), INK * 1.7, head, thick=.008, jag=.2)

# ---- the hat: rows of plaited straw, turned down at the rim, its edge gone to straws ----------------------------------------------------------------------------
HATC, HAT_TILT = V((0, .372, 0)), Matrix.Rotation(radians(16), 3, "X")
ROWS = ((.012, 1.664), (.070, 1.655), (.124, 1.622), (.165, 1.576), (.226, 1.552), (.292, 1.532), (.356, 1.504), (.412, 1.464))
def straw(r, a, up=0.):
    """A point on the hat: distance from its middle, and way round (0 right, 90 the front)."""
    i = max(j for j in range(len(ROWS) - 1) if ROWS[j][0] <= r or j == 0)
    (r0, z0), (r1, z1) = ROWS[i], ROWS[i + 1]
    z = lerp(z0, z1, (r - r0) / (r1 - r0))
    far = clamp((r - .15) / .25)
    k = 1 + .045 * sin(3 * a + .6) * far + .035 * sin(7 * a) * far + .02 * sin(13 * a + 1) * far
    p = V((cos(a) * r * k, sin(a) * r * k, z - 1.545 + up + far * (.022 * sin(2 * a + 2.2) + .018 * sin(5 * a) + .085 * max(0, -sin(a)) ** 1.5)))
    return HATC + Z * 1.545 + HAT_TILT @ p
M = 24
bm, turned = bmesh.new(), []
for i in range(len(ROWS) - 1):
    # Each row lies over the next like a shingle, so a dark line runs round between them.
    a_ = [bm.verts.new(straw(ROWS[i][0] - (.010 if i > 1 else 0), 2 * pi * (k + .5 * (i % 2)) / M, .010 if i else 0)) for k in range(M)]
    b_ = [bm.verts.new(straw(ROWS[i + 1][0], 2 * pi * (k + .5 * (i % 2)) / M, .012)) for k in range(M)]
    for k in range(M):
        bm.faces.new((a_[k], b_[k], b_[(k + 1) % M], a_[(k + 1) % M]))
        turned.append((i, k))
count = len(bm.faces)
under = [[bm.verts.new(straw(r, 2 * pi * k / M, -.006)) for k in range(M)] for r in (.411, .150)]
for a_, b_ in zip(under, under[1:]):
    for k in range(M):
        bm.faces.new((a_[k], b_[k], b_[(k + 1) % M], a_[(k + 1) % M]))
def plait(f):
    if f.index >= count:
        return HAT_DARK * random.uniform(.62, .80)
    i, k = turned[f.index]
    c = (HAT_LIT if (k + 2 * i) % 3 == 0 else HAT.lerp(HAT_LIT, .35) if (k + 2 * i) % 3 == 1 else HAT) * random.uniform(.92, 1.05)
    r0, r1 = ROWS[i][0], ROWS[i + 1][0]
    # Each row is dark where it goes in under the one above.
    return lambda p: c.lerp(HAT_DARK, .55 * clamp(1.15 - ((p - HATC - Z * 1.545).length - r0) / (r1 - r0) * 1.6)) if i > 1 else c.lerp(HAT_DARK, .10)
commit(bm, HAT, hat, bevel=0, tone=(.70, 1.08), jitter=.03, keep=True, by_face=plait, smooth=False)
for k in range(36):
    # The edge has gone to loose straws, some broken off short.
    a = 2 * pi * (k + random.uniform(-.35, .35)) / 36
    p, o = straw(.388, a, .004), HAT_TILT @ V((cos(a), sin(a), 0))
    long, side = random.choice((.050, .062, .078, .100)) * random.uniform(.85, 1.15), HAT_TILT @ V((-sin(a), cos(a), 0))
    q = p + o * long + side * random.uniform(-.035, .035) - Z * long * random.uniform(.25, .55)
    w = random.uniform(.014, .024)
    hull([p + side * w, p - side * w, p + Z * .007, q], (HAT_LIT if k % 3 == 0 else HAT if k % 3 == 1 else HAT_DARK * 1.2) * random.uniform(.88, 1.05), hat, bevel=0, tone=(.7, 1.1))
for a, r, long in ((1.2, .36, .10), (2.9, .30, .09), (5.0, .34, .11), (4.1, .20, .07)):
    # Straws that stick up out of the weave.
    p = straw(r, a, .008)
    hull([p + X * .006, p - X * .006, p + Y * .008, p + V((cos(a) * long * .8, sin(a) * long * .8, long * .55))], HAT_LIT, hat, bevel=0)

# ---- the basket --------------------------------------------------------------------------------------------------------------------------------------------------
def wicker(h, a, out=0.):
    """A point on its side: height from 0 to 1, way round (0 right, 90 toward the back it leans on)."""
    r = .162 + .084 * max(0, h) ** .8 + .020 * sin(pi * h) - .012 * clamp((h - .85) / .15) + out
    return in_basket(cos(a) * r, sin(a) * r * .95, h * TALL)
COLS, RUNS = 18, 10
bm, cells = bmesh.new(), []
for j in range(RUNS):
    # Over one stake, behind the next; the row above does it the other way round.
    puff = lambda k: .013 if (j + k) % 2 else -.004
    lo = [bm.verts.new(wicker((j + .03) / RUNS, 2 * pi * k / COLS, puff(k))) for k in range(COLS)]
    hi = [bm.verts.new(wicker((j + .97) / RUNS, 2 * pi * k / COLS, puff(k))) for k in range(COLS)]
    for k in range(COLS):
        bm.faces.new((lo[k], lo[(k + 1) % COLS], hi[(k + 1) % COLS], hi[k]))
        cells.append((j, k))
wall = [[bm.verts.new(wicker(h, 2 * pi * k / COLS, -.012)) for k in range(0, COLS, 1)] for h in (0., 1.)]
for k in range(COLS):
    bm.faces.new((wall[0][k], wall[0][(k + 1) % COLS], wall[1][(k + 1) % COLS], wall[1][k]))
bm.faces.new(wall[0][::-1])
def cane(f):
    if f.index >= len(cells):
        return BASKET_DARK * (1.1 if f.index == len(cells) + COLS else .45)
    j, k = cells[f.index]
    return (BASKET_LIT if (j + k) % 2 else BASKET.lerp(BASKET_DARK, .25)) * random.uniform(.84, 1.08)
commit(bm, BASKET, basket, bevel=0, tone=(.66, 1.06), jitter=.03, keep=True, by_face=cane, smooth=False)
inner = [[wicker(h, 2 * pi * k / 10, -.022) for k in range(10)] for h in (1., .74)]
bm = bmesh.new()
a_, b_ = ([bm.verts.new(p) for p in r] for r in inner)
for k in range(10):
    bm.faces.new((a_[k], a_[(k + 1) % 10], b_[(k + 1) % 10], b_[k]))
commit(bm, BASKET_DARK * .7, basket, bevel=0, keep=True)
# What it gathers is light: it shines up between the fruit.
decal([wicker(.80, 2 * pi * k / 10, -.024) for k in range(10)], GLOW, basket, **glowing)
def braid(h, r, out, n, tint, lit):
    loops = []
    for i in range(n):
        a = 2 * pi * i / n
        c, o = wicker(h, a, out), (wicker(h, a, .1) - wicker(h, a)).normalized()
        k = 1.18 if i % 2 else .86
        loops.append([c + (o * cos(b) + BA * sin(b)) * r * k for b in [2 * pi * j / 4 + i * .7 for j in range(4)]])
    rings(loops, tint, basket, closed=True, bevel=0, tone=(.66, 1.12), by_face=lambda f: lit if (f.index // 4 + f.index) % 2 else tint)
braid(1.0, .025, .004, 22, BASKET, BASKET_LIT)
braid(.0, .018, .004, 12, BASKET_DARK, BASKET)
# Leather round it, and the two straps over the shoulders.
for q in (-1, 1):
    a = radians(90 - q * 58)
    rows = [wicker(h, a + q * t, .017) for h, t in ((-.02, .0), (.30, -.02), (.65, -.03), (1.03, .0))]
    side = V((q * .55, .83, 0)).cross(BA).normalized()
    loops = [[p + side * .019 * e + (wicker(.5, a, .1) - wicker(.5, a)).normalized() * .006 * g for e, g in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for p in rows]
    rings(loops, LEATHER, basket, bevel=0, tone=(.7, 1.1))
    over = lambda p: mix({"strap": 1}, back(p), ramp(p.y, -.10, .06))
    e = lambda a: a if q > 0 else 180 - a
    path = [wicker(.74, a, .016), trunk(5.1, e(60), .046), trunk(5.85, e(38), .040), trunk(6.1, e(4), .040), trunk(5.6, e(-38), .034), trunk(4.6, e(-52), .030), trunk(3.4, e(-46), .026), trunk(2.3, e(-20), .026)]
    loops = []
    for i, p in enumerate(path):
        d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        c = V((0, *spine_at((5, 5.1, 5.85, 6.1, 5.6, 4.6, 3.4, 2.3)[i])[:2]))
        o = (p - c).normalized()
        w = d.cross(o).normalized()
        loops.append([p + w * .019 * e_ + o * .007 * g for e_, g in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    rings(loops, LEATHER * 1.1, over, bevel=0, tone=(.66, 1.12))

# ---- pears and blossom ------------------------------------------------------------------------------------------------------------------------------------------------
def pear(c, up, size, weight, n=6, stalk=True, green=0.):
    c, (d, u, w) = V(c), frame_of(up)
    blush = random.uniform(0, 6)
    def skin(p):
        q = (p - c).normalized()
        return PEAR.lerp(PEAR_GREEN, clamp(green + .4 * q.dot(d))).lerp(PEAR_BLUSH, clamp(q.dot(u * cos(blush) + w * sin(blush)) * .9 - .25))
    lathe(c, d, [(h * size, r * size) for h, r in ((-.066, .026), (-.040, .056), (.004, .058), (.042, .032), (.074, .018))], skin, weight, n, tone=(.72, 1.10), jitter=.02)
    if stalk:
        tube([c + d * .072 * size, c + d * .098 * size + u * .008, c + d * .118 * size + u * .022], (.0075, .006, .007), HANDLE_DARK, weight, n=3, bevel=0)
for i, (p, up) in enumerate(zip(PEARS, ((.6, .5, .7), (-.7, .3, .7), (.1, -.2, 1), (.8, -.5, .4), (-.6, -.7, .5)))):
    pear(p, up, 1.16, only(f"pear_{i}"), green=(.1, .5, .0, .3, .15)[i])
    q = p + V(up).normalized() * .108
    leaflet(q, q + V((up[0] * .6 - .04, up[1] * .4 + .05, .035)).normalized() * .085, Z, .042, LEAF if i % 2 else LEAF_DARK, only(f"pear_{i}"))
for x, f, h, up in ((.02, .135, .470, (.2, 1, .4)), (.0, -.125, .475, (.3, -1, .4))):
    pear(in_basket(x, f, h), up, 1.12, basket, stalk=False, green=.35)
bough = lambda p: mix({"basket": 1}, {"blossom": 1}, ramp((p - B0).dot(BA), TALL - .02, TALL + .10))
def sprig(a, r0, out, rise, long, flowers, leaves, size=.062, sag=0.):
    """A twig out of the basket's rim (a: 0 right, 90 forward), blossom along it and at its end."""
    a = radians(a)
    o = X * cos(a) + BF * sin(a)
    p0 = in_basket(cos(a) * r0, sin(a) * r0, TALL - .05)
    way = (o * out + Z * rise).normalized()
    path = [p0 + way * long * t - Z * sag * t * t + X * .02 * sin(t * 5 + a) for t in (0, .5, 1.)]
    tube(path, (.010, .0075, .004), HANDLE_DARK * 1.2, bough, n=3, bevel=0)
    for k in range(flowers):
        t = 1 - k / max(1, flowers) * .72
        i = min(1, int(t * 2))
        p = path[i].lerp(path[i + 1], t * 2 - i)
        face = (o * random.uniform(.3, 1.) + Z * random.uniform(.6, 1.2) + X * random.uniform(-.7, .7)).normalized()
        flower(p + face * .030 + V((random.uniform(-.02, .02),) * 3), face, size * random.uniform(.86, 1.16), bough, PETAL, PINK, HEART)
    for k in range(leaves):
        t = .30 + .70 * (k + .5) / leaves
        i = min(1, int(t * 2))
        p = path[i].lerp(path[i + 1], t * 2 - i)
        d = (way * .8 + V((random.uniform(-1, 1), random.uniform(-1, 1), random.uniform(-.2, .6)))).normalized()
        leaflet(p, p + d * random.uniform(.07, .10), Z + o * .3, .034, LEAF if k % 2 else LEAF_DARK, bough)
for a, r0, out, rise, long, flowers, leaves, size, sag in (
        (-90, .20, .8, .9, .22, 1, 3, .074, .02), (-128, .20, 1., .7, .20, 1, 2, .070, .02), (-50, .20, 1., .7, .20, 1, 2, .070, .02), (40, .18, .4, 1., .20, 1, 3, .066, .0),
        (-68, .22, 1.6, .15, .34, 2, 2, .050, .14), (-112, .22, 1.6, .25, .30, 2, 2, .052, .12)):
    sprig(a, r0, out, rise, long, flowers, leaves, size, sag)
for a, r, h, size in ((-8, .235, .02, .082), (-34, .225, .035, .074), (188, .235, .02, .082), (214, .225, .035, .074), (-90, .238, .020, .080), (90, .205, .03, .066)):
    # The rest sits close on the rim.
    a = radians(a)
    o = X * cos(a) + BF * sin(a)
    flower(in_basket(cos(a) * r, sin(a) * r, TALL + h), o * .75 + BA * .8, size * 1.05, basket, PETAL, PINK, HEART)
# One small branch is stuck in the hatband.
stem = [straw(.145, 3.7, .0), straw(.165, 3.75, .055), straw(.190, 3.7, .110)]
tube(stem, (.008, .007, .004), HANDLE_DARK * 1.2, hat, n=3, bevel=0)
for p, o, r in ((stem[2], (-.4, -.4, .8), .050), (stem[1] + V((-.02, .035, .0)), (-.5, .3, .8), .046), (straw(.185, 3.45, .030), (-.6, -.1, .8), .054)):
    flower(p, o, r, hat, PETAL, PINK, HEART)
for d in ((-.5, .3, .8), (.3, -.6, .7)):
    leaflet(stem[1], stem[1] + V(d).normalized() * .075, Z, .030, LEAF, hat)

# ---- the pruning hook: a long worn handle along +Y through the right fist, and a red blade that comes back round on itself ------------------------------------------------
BUTT, SOCKET = -.24, 1.30
on = lambda y, x=0., z=0.: FIST + V((x, y, z))
grain = lambda p: HANDLE.lerp(HANDLE_DARK, clamp(.45 + noise.noise(V((p.x * 40, p.y * 5, p.z * 40)))))
bent = lambda y: .012 * sin((y - BUTT) / (SOCKET - BUTT) * pi * 1.4)                     # cut from a branch, not turned
ys = steps(BUTT, SOCKET, 7)
tube([on(y, 0, bent(y) * (abs(y) > .1)) for y in ys], [.0185] * 8, grain, None, n=5, into=WEAPON, bevel=0, tone=(.66, 1.1))
for y0, y1 in ((BUTT + .02, BUTT + .15), (SOCKET - .17, SOCKET - .03)):
    wrapped([on(y0, 0, bent(y0)), on(y1, 0, bent(y1))], (.020, .022), LEATHER * 1.15, None, turns=2, n=5, step=.007, slant=.2, into=WEAPON)
lathe(on(BUTT, 0, bent(BUTT)), -Y, ((-.02, .020), (.004, .030), (.030, .020)), HANDLE_DARK, None, 6, into=WEAPON)
lathe(on(SOCKET), Y, ((-.050, .024), (-.044, .034), (-.006, .031), (.040, .022)), STEEL, None, 6, into=WEAPON, tone=(.55, 1.15))
#        forward  down   half width  how red
CURVE = ((.000, .000, .022), (.090, -.006, .036), (.178, -.046, .050), (.240, -.118, .058), (.254, -.205, .058), (.214, -.290, .053), (.130, -.352, .043), (.022, -.384, .029), (-.090, -.382, .014), (-.172, -.362, .002))
def blade_at(i):
    return on(SOCKET + .02 + CURVE[i][0], 0, CURVE[i][1])
loops = []
for i, (f, dn, half) in enumerate(CURVE):
    c = blade_at(i)
    d = (blade_at(min(i + 1, len(CURVE) - 1)) - blade_at(max(i - 1, 0))).normalized()
    keen = V((0, d.z, -d.y))                                             # toward the hollow of the curve: the cutting side
    nick = random.uniform(-.006, .006) if 2 < i < 8 else 0
    loops.append([c - keen * half, c - keen * half * .35 + X * min(.012, half * .4), c + keen * half * .55 + X * min(.008, half * .3), c + keen * (half * 1.05 + nick), c + keen * half * .55 - X * min(.008, half * .3), c - keen * half * .35 - X * min(.012, half * .4)])
def tempered(f):
    i, k = divmod(f.index, 6)
    if f.index >= 6 * (len(CURVE) - 1):
        return STEEL
    red = clamp((i - .4) / 1.8)
    return STEEL.lerp((RED_DARK, RED, KEEN if i % 3 else RED * 1.2, KEEN if i % 3 else RED * 1.2, RED, RED_DARK)[k], red) * random.uniform(.92, 1.08)
rings(loops, RED, None, into=WEAPON, bevel=0, tone=(.74, 1.12), by_face=tempered)
TIP, BELLY = blade_at(len(CURVE) - 1), blade_at(4)

exec(compile((ROOT / "poses.py").read_text(encoding="utf-8"), str(ROOT / "poses.py"), "exec"))
exec(compile((ROOT / "views.py").read_text(encoding="utf-8"), str(ROOT / "views.py"), "exec"))
