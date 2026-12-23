"""Claude's Wayguard: the hollow echo of a keep soldier, on the game's humanoid skeleton with clips of its own.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Dark lamellar over a dark coat, a pale spotted fur collar, a crimson sash and plume, a cracked white mask, and a lance much
longer than it is tall. It follows the guard-lord of docs/splashart/14-highmarch.png and the soldiers of 01-keep.png.
Writes Wayguard.fbx (body, plus "Lance" in the right hand), Wayguard_Animations.fbx, Wayguard.materials.json, Wayguard.blend.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from posekit import *

ROOT = Path(__file__).resolve().parent
rig = start("WG", "ff5a5a", 27, "EchoGuard/EchoGuard_Animations.fbx")
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
CAPE = [V((0, -.150, 1.340)), V((0, -.180, 1.070)), V((0, -.205, .800)), V((0, -.220, .520))]
for i in range(3):
    b = rig.data.edit_bones.new(f"cape_0{i + 1}")
    b.head, b.tail, b.parent = CAPE[i], CAPE[i + 1], rig.data.edit_bones[f"cape_0{i}" if i else "spine_03"]
bpy.ops.object.mode_set(mode="OBJECT")
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)
attach(rig)

SCALE, LACE, COAT, TROUSER = lin("4a4f60"), lin("8c2435"), lin("37323f"), lin("2f2b35")
SASH, FUR, SPOT, MASK = lin("b32a3d"), lin("efe7da"), lin("4a3f40"), lin("f3eee6")
GOLD, STEEL, SHAFT, DARK, GLOVE, BOOT = lin("c99f55"), lin("c6ccd8"), lin("3d3843"), lin("17131a"), lin("55464a"), lin("403640")
iron = dict(bevel=0, tone=(.62, 1.18), jitter=.07, edge=0)
trim = dict(bevel=.002, tone=(.70, 1.08), edge=.16)
weave = lambda c, k=1.: (lambda p: c * (k * (.94 + .34 * noise.noise(V((p.x * 9, p.y * 6, p.z * 4))))))
at_hips, head = only("pelvis"), only("Head")
def cloak_bones(p):
    w = mix({"spine_03": 1}, {"cape_01": 1}, ramp(1.36 - p.z, 0, .08))
    w = mix(w, {"cape_02": 1}, ramp(1.13 - p.z, 0, .12))
    return mix(w, {"cape_03": 1}, ramp(.86 - p.z, 0, .12))

def scales(rows, count, at, weight, span=(0, 2 * pi), closed=True, tint=SCALE, gap=.90, thick=.010, laced=True):
    """Lamellar: rows of little plates, each hanging over the next. at(row edge 0..rows, angle) gives point and outward normal."""
    step = (span[1] - span[0]) / count
    for i in range(rows):
        for k in range(count):
            a0 = span[0] + step * (k + (.5 if i % 2 and closed else 0))
            a = (a0 + step * (1 - gap) / 2, a0 + step * (1 + gap) / 2)
            pts = []
            for v, lift in ((i - .12, .002), (i + .98, .013)):
                for t in a:
                    p, n = at(v, t)
                    pts += [p + n * lift, p + n * (lift + thick)]
            hull(pts, tint * random.uniform(.88, 1.16), weight, **iron)
            if laced:
                (p0, n0), (p1, n1) = at(i + .10, a[0] + (a[1] - a[0]) * .3), at(i + .10, a[0] + (a[1] - a[0]) * .7)
                (q0, m0), (q1, m1) = at(i + .30, a[0] + (a[1] - a[0]) * .3), at(i + .30, a[0] + (a[1] - a[0]) * .7)
                sheet([[(p0 + n0 * (thick + .0085), n0), (p1 + n1 * (thick + .0085), n1)], [(q0 + m0 * (thick + .0105), m0), (q1 + m1 * (thick + .0105), m1)]], LACE, weight, .004, False, tone=(.8, 1.05))

def tufts(places, weight, long=.075, wide=.030):
    """Locks of fur: (root, way it lies, outward) each a flat leaf; some carry a dark spot."""
    for root, way, out in places:
        way, out = V(way).normalized(), V(out).normalized()
        side = way.cross(out).normalized()
        l, w = long * random.uniform(.8, 1.25), wide * random.uniform(.85, 1.2)
        way = (way + side * random.uniform(-.22, .22)).normalized()
        shade = FUR * random.uniform(.90, 1.05)
        hull([root - way * l * .2 + side * w * .7, root - way * l * .2 - side * w * .7, root + way * l * .35 + side * w + out * .012, root + way * l * .35 - side * w + out * .012, root + way * l + out * .002,
              root + way * l * .3 + out * .030, root - way * l * .1 + out * .020, root - out * .01], shade, weight, bevel=0, tone=(.74, 1.04), jitter=.03)
        if random.random() < .42:
            c = root + way * l * .28 + out * .0295
            hull([c + (side * cos(t) * .62 + way * sin(t)) * w * .62 + out * h for t in [2 * pi * j / 6 for j in range(6)] for h in (-.008, .0035)], SPOT, weight, bevel=0)

# ---- legs -------------------------------------------------------------------------------------------------------------
def one_leg(s):
    x = lambda v: s * v
    rings([oval((x(cx), cy, z), rx, ry, 9, spin, rough=.03) for z, cx, cy, rx, ry, spin in (
        (.95, .058, -.036, .086, .098, 0), (.84, .088, -.036, .098, .108, .2), (.70, .100, -.034, .092, .098, 0), (.58, .102, -.030, .082, .088, .2),
        (.50, .102, -.028, .080, .086, 0), (.42, .102, -.040, .066, .070, .2))], weave(TROUSER), leg, bevel=0, tone=(.72, 1.06))
    # Greaves of upright splints under a knee cup, fur at the top of the boot.
    for k in range(5):
        a = pi / 2 + (k - 2) * .62
        o = V((cos(a), sin(a), 0))
        t = V((-o.y, o.x, 0))
        top, low = V((x(.102), -.046, .440)), V((x(.102), -.070, .165))
        hull([c + o * (r + h) + t * w * q for c, r, w in ((top, .066, .022), (top.lerp(low, .5), .064, .021), (low, .052, .017)) for q in (-1, 1) for h in (0, .012)], SCALE * random.uniform(.95, 1.25), leg, **iron)
    for z, r in ((.385, .068), (.235, .061)):
        band((x(.102), -.050 - .03 * ramp(.44 - z, 0, .28), z), (0, 0, 1), r - .014, r + .016, .010, LACE, leg, 10, .2, bevel=0)
    hull([V((x(.102) + dx, y, z)) for dx, y, z in ((-.062, .036, .555), (.062, .036, .555), (-.070, .040, .490), (.070, .040, .490), (-.040, .036, .440), (.040, .036, .440), (0, .094, .520), (0, .080, .460))], SCALE * 1.2, leg, bevel=.005, tone=(.66, 1.15), edge=.16)
    fx = x(.105)
    rings([oval((fx, -.072, z), rx, ry, 8, .39) for z, rx, ry in ((.19, .054, .058), (.11, .052, .060), (.05, .056, .068))], BOOT, foot, bevel=0)
    tufts([(V((fx + cos(a) * .050, -.072 + sin(a) * .054, .195)), (cos(a) * .35, sin(a) * .35, -1), (cos(a), sin(a), .2)) for a in [2 * pi * k / 9 for k in range(9)]], foot, .060, .024)
    hull([V((fx + sx * w, y, z)) for y, w, z in ((-.142, .034, .0), (-.135, .040, .085), (-.05, .050, .125), (.03, .050, .098), (.09, .056, .070), (.165, .050, .050), (.190, .034, .018), (.185, .036, .0), (.08, .060, .0), (.08, .060, .035), (-.06, .048, .0)) for sx in (-1, 1)],
         BOOT * 1.05, foot, bevel=.006, tone=(.7, 1.08))
sides(one_leg)
hull([V((sx * w, -.032 + sy * d, z)) for z, w, d in ((.96, .116, .096), (.80, .100, .094), (.68, .040, .055)) for sx in (-1, 1) for sy in (-1, 1)], TROUSER * .9,
     lambda p: mix({"pelvis": .5, "thigh_r": .25, "thigh_l": .25}, {"pelvis": 1}, ramp(p.z, .68, .86)), bevel=0)

# ---- trunk ------------------------------------------------------------------------------------------------------------
BELL = ((.98, .126, .104, -.026), (1.06, .128, .102, -.020), (1.15, .142, .112, -.016), (1.24, .156, .118, -.022), (1.32, .138, .100, -.034), (1.385, .066, .066, -.030))
def chest(z, a, out=0.):
    a_, b_ = next((p, q) for p, q in zip(BELL, BELL[1:]) if z <= q[0] or q is BELL[-1])
    t = max(0, min(1, ramp(z, a_[0], b_[0])))
    rx, ry, cy = (a_[k] + (b_[k] - a_[k]) * t for k in (1, 2, 3))
    n = V((cos(a) / rx, sin(a) / ry, .0)).normalized()
    return V((cos(a) * rx, cy + sin(a) * ry, z)) + n * out, n
rings([oval((0, cy, z), rx, ry, 12, .26, rough=.015) for z, rx, ry, cy in BELL], weave(COAT), torso, bevel=0, tone=(.70, 1.05))
scales(5, 15, lambda v, a: chest(1.312 - v * .058, a, .004), torso)
# The coat's skirts, then two aprons and four tassets of lamellar over them.
def flap(a, top, bottom, wide, tint, lift=.0, tip=.35, r=1., ragged=0.):
    out, side, grid = V((cos(a) * .9, sin(a), 0)).normalized(), V((-sin(a), cos(a), 0)), []
    base = V((cos(a) * .126 * r, -.026 + sin(a) * .108 * r, 0))
    lift += .085 * abs(cos(a)) ** 1.5
    for i in range(5):
        t = i / 4
        w = wide * (1 + .22 * t) * (1 if i < 4 else tip)
        c = base + out * (.030 * t + .012 * sin(t * pi) + lift * t) + V((0, 0, top + (bottom - top) * t))
        grid.append([(c + side * w * u - out * abs(u) * .012 - V((0, 0, random.uniform(0, ragged) if i == 4 else 0)), (out + side * u * .5).normalized()) for u in (-.5, 0, .5)])
    sheet(grid, tint, tails, .010, False, tone=(.74, 1.05))
for k in range(11):
    flap(2 * pi * k / 11 + .28, .985, .50 + random.uniform(-.03, .03), .092, weave(COAT, 1.12 if k % 2 else .92), ragged=.05, tip=.55)
def tasset(a, wide, rows, r=1.10, drop=.066):
    out, side = V((cos(a) * .9, sin(a), 0)).normalized(), V((-sin(a), cos(a), 0))
    base = V((cos(a) * .126 * r, -.026 + sin(a) * .112 * r, .962))
    slope = .20 + .30 * abs(cos(a)) ** 1.5
    fall = V((0, 0, -1)) + out * slope
    n = (out + V((0, 0, slope))).normalized()
    at = lambda v, u: (base + fall * v * drop + side * u * wide * (1 + .07 * v) - out * abs(u) * abs(u) * .10 * wide, (n + side * u * .5).normalized())
    scales(rows, 4, at, tails, (-.5, .5), closed=False, thick=.009)
    (p0, _), (p1, _) = at(rows + .02, -.5), at(rows + .02, .5)
    hull([p + n * h + V((0, 0, z)) for p in (p0, p1) for h in (.002, .020) for z in (-.012, .012)], GOLD, tails, **trim)
for a, wide, rows in ((pi / 2 - .42, .110, 4), (pi / 2 + .42, .110, 4), (.12, .150, 4), (pi - .12, .150, 4), (-pi / 2 - .62, .125, 4), (-pi / 2 + .62, .125, 4)):
    tasset(a, wide, rows)

# The sash: wound twice, knotted on the left, its ends hanging past the knee.
for z, r, h, k in ((1.000, .142, .030, 1.), (.972, .148, .024, .84)):
    band((0, -.024, z), (.05, 0, 1), .10, r, h, weave(SASH, k), torso, 14, 0, .86, bevel=.003, tone=(.72, 1.05))
KNOT = V((-.088, .092, .985))
hull([KNOT + V((cos(a) * .040, .012 * h, sin(a) * .034)) + V((0, .022 * h, 0)) for a in [2 * pi * k / 7 for k in range(7)] for h in (-1, 1)], SASH * 1.12, at_hips, bevel=.006)
for dx, lean, end, wide in ((-.012, -.075, .46, .075), (.020, -.012, .55, .062), (-.030, -.020, .70, .050)):
    ribbon([KNOT + V((dx, .012, -.01)), KNOT + V((dx + lean * .3, .050, -.14)), KNOT + V((dx + lean * .7, .066, -.30)), V((KNOT.x + dx + lean, KNOT.y + .060, end))], (.030, wide, wide * 1.15, wide * 1.25), .008, weave(SASH, 1.05), tails, ragged=.05, tone=(.74, 1.06))
band(KNOT + V((.060, .020, -.012)), (.2, 1, 0), .020, .031, .007, GOLD, at_hips, 10, bevel=.002)

# ---- arms -------------------------------------------------------------------------------------------------------------
def one_arm(s):
    z = lambda x: 1.299 - .014 * ramp(x, .159, .352) if x < .352 else 1.285
    rings([oval((s * x, -.061, z(x)), r, r * k, 9, .2, "x", rough=.02) for x, r, k in ((.130, .058, 1.1), (.175, .066, 1.06), (.23, .060, 1.), (.30, .055, 1.), (.352, .055, 1.), (.40, .058, 1.), (.44, .046, 1.), (.50, .041, 1.), (.565, .035, 1.))][::s], weave(COAT, 1.1), arm, bevel=0)
    shoulder = lambda p: mix({"spine_03": .25, "clavicle" + tag(p): .75}, {"upperarm" + tag(p): 1}, ramp(abs(p.x), .13, .20))
    # Four rows of lamellar hanging off the shoulder.
    def spaulder(v, a):
        x, r = .150 + v * .044, .092 - .003 * v
        n = V((s * .15, cos(a), sin(a))).normalized()
        return V((s * x, -.061 + cos(a) * r * 1.05, 1.296 + sin(a) * r * .95 + .014)), n
    scales(4, 6, spaulder, shoulder, (-.25, pi + .25), closed=False)
    band((s * .330, -.061, 1.309), (1, 0, 0), .070, .090, .008, GOLD, only("upperarm" + ("_r" if s > 0 else "_l")), 12, .2, bevel=.002)
    # A long bracer with a gold branch on it.
    rings([oval((s * x, -.060, 1.285), r, r, 9, .2, "x") for x, r in ((.408, .050), (.412, .064), (.470, .060), (.560, .047), (.566, .038))][::s], SCALE * 1.05, arm, bevel=.003, tone=(.66, 1.12), edge=.16)
    for x, r in ((.420, .067), (.552, .052)):
        band((s * x, -.060, 1.285), (1, 0, 0), r * .8, r, .007, GOLD, arm, 9, .2, bevel=0)
    on = lambda x, a, r=.0635: V((s * x, -.060 + cos(a) * (r - .10 * (x - .47) * (x > .47)), 1.285 + sin(a) * (r - .10 * (x - .47) * (x > .47))))
    for line in (((.430, 1.5), (.480, 1.6), (.545, 1.5)), ((.465, 1.6), (.490, 1.15), (.520, 1.05)), ((.480, 1.6), (.505, 2.0), (.535, 2.1))):
        tube([on(x, a) for x, a in line], [.0045] * 3, GOLD, arm, n=4, bevel=0, tone=(.85, 1.1))
    hull([V((s * x, y, zz)) for x, y0, y1, z0, z1 in ((.570, -.090, -.034, 1.264, 1.310), (.635, -.106, -.022, 1.262, 1.316), (.712, -.102, -.014, 1.266, 1.304)) for y in (y0, y1) for zz in (z0, z1)], GLOVE, arm, bevel=.006)
    fingers(s, GLOVE * 1.1, 1.08, 1.05)
sides(one_arm)

# ---- a torn half cloak, and the collar of spotted fur over it ------------------------------------------------------------------
count, rows, grid = 19, 9, []
drop = [.05 * cos(k * 1.3) - torn(k, .17) for k in range(count)]
for i in range(rows):
    v, row = i / (rows - 1), []
    for k in range(count):
        u = k / (count - 1) * 2 - 1
        fold = .020 * sin(u * 12 + v * 2) * min(1, v * 2.4)
        row.append((V((u * (.165 + .150 * v) + .010 * sin(v * 6 + u * 4), -.158 - .055 * v + .075 * abs(u) ** 2.2 * (1 - .5 * v) + fold, 1.345 - v * .70 + drop[k] * v ** 3)), V((u * .35, -1, .1)).normalized()))
    grid.append(row)
sheet(grid, lambda p: (weave(SASH, .80)(p) if p.z < .74 + .05 * sin(p.x * 30) else weave(COAT, 1.25)(p)), cloak_bones, .011, False, holes=((6, 4), (6, 13), (7, 9)), tone=(.72, 1.05))
def mantle(v, a):
    """v: 0 at the throat to 1 at the points of the shoulders and down the back."""
    c, s = cos(a), sin(a)
    rx, ry = .088 + .190 * v, .080 + .105 * v
    z = 1.418 - .085 * v ** 1.3 - (.135 if s < 0 else .085) * v ** 1.6 * abs(s) ** 1.3
    return V((c * rx, -.042 + s * ry, z)), V((c * (.35 + .5 * v), s * (.5 + .5 * v), .75)).normalized()
rings([[mantle(v, 2 * pi * k / 18)[0] - V((0, 0, .012)) for k in range(18)] for v in (0, .3, .65, 1.)], FUR * .72, cape, bevel=0, caps=(False, False))
places = []
for v, n in ((1.02, 26), (.74, 23), (.46, 19), (.18, 15)):
    for k in range(n):
        a = 2 * pi * (k + (v < .8) * .5 + random.uniform(-.2, .2)) / n
        p, o = mantle(v, a)
        q, _ = mantle(v + .12, a)
        places.append((p, (q - p), o))
tufts(places, cape, .096, .040)
# A gold clasp with two crimson tassels.
band((0, .072, 1.318), (0, 1, .25), .0, .034, .010, GOLD, only("spine_03"), 6, bevel=.004, edge=.2)
stud((0, .080, 1.320), (0, 1, .25), .017, SASH * 1.1, only("spine_03"), high=.5)
for s in (-1, 1):
    tube([(s * .012, .084, 1.295), (s * .020, .100, 1.265), (s * .024, .104, 1.215)], (.006, .014, .017), SASH * 1.1, only("spine_03"), n=6, bevel=0)

# ---- head ----------------------------------------------------------------------------------------------------------------------
tube([(0, -.030, 1.36), (0, -.022, 1.46)], (.056, .056), DARK * 1.5, lambda p: mix({"neck_01": 1}, {"Head": 1}, ramp(p.z, 1.40, 1.47)), n=9, bevel=0)
# Nothing inside but dark; the mask hangs before it.
shell(((1.400, .080, .078), (1.460, .104, .104), (1.540, .112, .112), (1.600, .110, .112)), DARK * 1.3, n=10, bevel=0)
mask = Mask((0, .066, 1.500), .098, .132, .060, .34, .010)
mask.build(MASK, count=16, levels=(0., .45, .80, 1.), smooth=False, tone=(.86, 1.02), jitter=.015)
for s in (-1, 1):
    # Long, half-shut eyes under a frown, a red ember in each.
    mask.decal([(s * x, z) for x, z in ((.014, 1.507), (.034, 1.520), (.066, 1.528), (.080, 1.524), (.056, 1.505), (.030, 1.498))], DARK, .0030)
    mask.decal([(s * x, z) for x, z in ((.036, 1.509), (.052, 1.517), (.062, 1.515), (.046, 1.506))], GLOW, .0046, mat="glow")
    mask.decal([(s * x, z) for x, z in ((.012, 1.530), (.040, 1.548), (.074, 1.556), (.040, 1.555))], DARK * 1.6, .0028)
mask.crack([(-.022, 1.424), (.0, 1.430), (.022, 1.424)], LACE, .0036)
for path in ([(.030, 1.632), (.020, 1.590), (.034, 1.560), (.026, 1.532)], [(.020, 1.590), (.002, 1.572)], [(.050, 1.495), (.062, 1.460), (.050, 1.430), (.056, 1.404)], [(.062, 1.460), (.080, 1.448)]):
    mask.crack(path, GOLD, .0038, taper=True)
# The missing corner of the mask.
mask.decal([(-.090, 1.552), (-.062, 1.570), (-.054, 1.604), (-.078, 1.590), (-.098, 1.560)], DARK, .0036)
# Helm: eight splints drawn up to a spike, a gold rim, a lamellar neck guard, a crimson plume.
for k in range(10):
    a = [2 * pi * (k + t) / 10 + pi / 10 for t in (.03, .97)]
    prof = ((1.578, .128, .134), (1.640, .122, .128), (1.700, .092, .098), (1.752, .046, .050), (1.785, .016, .018))
    for (z0, x0, y0), (z1, x1, y1) in zip(prof, prof[1:]):
        hull([V((cos(t) * (x + h), -.004 + sin(t) * (y + h), z)) for z, x, y in ((z0, x0, y0), (z1, x1, y1)) for t in a for h in (-.010, .006)], SCALE * (1.18 if k % 2 else .98), head, **iron)
band((0, -.004, 1.580), (0, 0, 1), .120, .146, .013, GOLD, head, 16, pi / 16, 1.05, bevel=.003, edge=.2)
hull([V((sx * w, y, z)) for w, y, z in ((.026, .136, 1.566), (.030, .148, 1.600), (.010, .150, 1.648), (.022, .128, 1.600), (.006, .126, 1.650)) for sx in (-1, 1)], GOLD * 1.08, head, bevel=.003, edge=.2)
tube([(0, -.004, 1.776), (0, -.006, 1.815), (0, -.006, 1.850)], (.016, .021, .004), GOLD, head, n=8, bevel=0)
scales(3, 9, lambda v, a: (V((cos(a) * (.128 + .012 * v), -.004 + sin(a) * (.134 + .014 * v), 1.572 - v * .050)), V((cos(a), sin(a), .15)).normalized()), head, (pi + .25 - .55, 2 * pi - .25 + .55), closed=False)
def plume(p):
    return mix(mix({"Head": 1}, {"neck_01": .5, "spine_03": .5}, ramp(-p.y, .20, .36)), {"spine_03": .5, "cape_01": .5}, ramp(1.55 - p.z, 0, .25))
for i in range(9):
    a = (i - 4) * .22
    side = sin(a)
    end = 1.18 + .10 * abs(side) + random.uniform(-.05, .05)
    tube([(0, -.010, 1.815), (side * .030, -.075, 1.850 - abs(side) * .02), (side * .075, -.185, 1.780), (side * .105, -.262, 1.600), (side * .120 + random.uniform(-.02, .02), -.300, end)], (.010, .022, .030, .026, .002), SASH * random.uniform(.86, 1.16), plume, n=5, flat=.75, rough=.06, bevel=0, tone=(.70, 1.08))

# ---- the lance, along +Y through the right hand -----------------------------------------------------------------------------------
G = FIST
spool = lambda y0, y1, r0, r1, tint, n=8, **kw: hull([G + V((cos(a) * r, y, sin(a) * r)) for y, r in ((y0, r0), (y1, r1)) for a in [2 * pi * j / n for j in range(n)]], tint, None, into=WEAPON, **{"bevel": 0, **kw})
spool(-.52, 2.06, .0180, .0165, SHAFT)
spool(-.62, -.50, .006, .024, GOLD)
for y, half in ((.0, .10), (.62, .09)):
    for k in range(6):
        spool(y - half + k * half / 3, y - half + (k + .92) * half / 3, .0215, .0225, LACE * (1. if k % 2 else .82))
for y, r in ((1.98, .024), (2.045, .030)):
    spool(y - .014, y + .014, r, r, GOLD, bevel=.003)
spool(2.055, 2.13, .032, .020, GOLD * 1.05, bevel=.002)
hull([G + V(p) for p in ((0, 2.10, .020), (0, 2.10, -.020), (.024, 2.12, 0), (-.024, 2.12, 0), (.046, 2.23, 0), (-.046, 2.23, 0), (0, 2.23, .020), (0, 2.23, -.020), (.026, 2.45, 0), (-.026, 2.45, 0), (0, 2.45, .013), (0, 2.45, -.013), (0, 2.74, 0))], STEEL, None, into=WEAPON, bevel=.002, edge=.12)
for s, long in ((1, .30), (-1, .22), (.2, .38)):
    ribbon([G + V((s * .014, 1.965, -.012)), G + V((s * .040, 1.90, -.08)), G + V((s * .060, 1.86, -long))], (.022, .050, .062), .006, SASH * 1.05, None, ragged=.04, into=WEAPON)

# ---- clips --------------------------------------------------------------------------------------------------------------------------
UNDER = dict(palm=(-.35, 0., -.94), hold=1.)
GUARD = dict(UNDER, grip=(.250, -.150, 1.000), aim=(-.07, .90, .36), along=.55, z=-.065, y=0., lean=4., twist=28., nod=-2., cape=7., left=(-.02, .190, 0, 10., 0), right=(.03, -.170, 0, -30., 0))
idle = keyed((0, "line", GUARD), (22, "inout", dict(z=-.078, lean=6., aim=(-.06, .90, .33), flow=2., wave=.2)), (44, "inout", dict(z=-.062, lean=3., aim=(-.08, .90, .38), look=7., wave=.7)),
             (62, "inout", dict(look=-6., z=-.072, wave=.9)), (80, "inout", dict(GUARD, look=0., flow=0., wave=1.)))
PACE, LOOP, STAND = 1.70, 22, 12          # m/s in the model's own size; frames
def march(f):
    p = dict(BASE, **GUARD)
    step = PACE / 30
    for side, x, yaw, at, off in (("left", -.02, 8., 0, .07), ("right", .02, -16., LOOP / 2, -.03)):
        t = (f + at) % LOOP
        u = max(0, (t - STAND) / (LOOP - STAND))
        y = step * STAND / 2 - step * t if t <= STAND else step * STAND * (EASE["inout"](u) - .5)
        heel = 34 * max(0, ramp(t, STAND * .55, STAND)) * (1 - min(1, u * 1.6)) - 12 * sin(pi * max(0, u - .5) * 2)
        p[side] = (x, y + off, .085 * sin(pi * u), yaw, heel)
    a = 2 * pi * f / LOOP
    p.update(z=-.070 + .016 * cos(2 * a + 1.2), x=.014 * sin(a + .6), yaw=5 * cos(a), side=1.5 * sin(a), lean=8. + 1.5 * sin(2 * a), twist=26. - 5 * cos(a), cape=13., flow=5., wave=f / LOOP * 2, aim=(-.07, .95, .22 + .018 * sin(2 * a + 1)))
    p["grip"] = (.250, -.120 + .012 * sin(2 * a), 1.000 + .010 * cos(2 * a + .4))
    return p
DRAWN = dict(grip=(.300, -.520, 1.140), aim=(-.075, 1., -.045), along=.70, z=-.165, y=-.175, lean=-3., twist=52., nod=-3., look=0., shrug=3., cape=4., left=(-.03, .205, 0, 6., 0), right=(.05, -.260, 0, -42., 0))
THRUST = dict(grip=(.120, .560, 1.140), aim=(-.010, 1., -.050), along=.24, z=-.215, y=.300, lean=24., twist=-22., nod=-6., shrug=0., cape=34., flow=8., wave=1.2, left=(-.03, .560, 0, 4., 0), right=(.06, -.300, .02, -30., 46.))
wind = keyed((0, "line", GUARD),
             # The point comes down to your chest...
             (7, "out", dict(aim=(-.06, 1., .02), grip=(.255, -.170, 1.060), z=-.080, lean=8., twist=30.)),
             # ...and the whole body draws away behind it, onto the rear leg.
             (19, "inout", dict(DRAWN, grip=(.300, -.490, 1.130), y=-.155, left=(-.03, .205, .050, 6., -14.))), (23, "inout", DRAWN), (28, "line", dict(DRAWN, grip=(.300, -.545, 1.145), y=-.190, twist=55.)))
END = dict(DRAWN, grip=(.300, -.545, 1.145), y=-.190, twist=55.)
strike = keyed((0, "line", END), (1, "line", dict(y=.02, twist=22., grip=(.225, -.120, 1.150), lean=12., along=.50, left=(-.03, .420, .05, 4., -10.), right=(.06, -.280, 0, -34., 18.), cape=20.)), (3, "out", dict(THRUST, y=.315, grip=(.115, .590, 1.140))), (5, "inout", THRUST))
recover = keyed((0, "line", THRUST), (6, "inout", dict(z=-.235, lean=27., aim=(-.010, 1., -.105))), (12, "inout", dict(aim=(-.02, 1., -.190), grip=(.130, .500, 1.080), flow=3., wave=1.6, cape=22.)),
                (20, "inout", dict(y=.120, lean=17., twist=10., aim=(-.05, 1., -.120), grip=(.215, .150, .990), along=.46, left=(-.03, .420, .03, 6., -8.), right=(.05, -.240, 0, -32., 16.), z=-.150, cape=12.)), (30, "inout", dict(GUARD, flow=0., wave=2.)))
# The shove: the shaft drawn in across the chest, then both arms out.
CROSSED = dict(UNDER, palm=(-.20, .55, -.80), grip=(.330, .090, .985), aim=(-.80, .10, .60), along=.66, z=-.105, y=-.110, lean=-7., twist=-4., nod=4., shrug=6., cape=3., left=(-.03, .150, 0, 10., 0), right=(.04, -.200, 0, -26., 0))
SHOVED = dict(CROSSED, grip=(.300, .470, 1.090), aim=(-.86, .02, .50), z=-.140, y=.190, lean=19., twist=6., nod=-6., shrug=0., cape=26., flow=6., wave=.8, left=(-.03, .400, 0, 8., 0), right=(.05, -.260, .01, -26., 34.))
shove_up = keyed((0, "line", GUARD), (7, "out", dict(CROSSED, y=-.060, lean=-2.)), (12, "inout", CROSSED), (14, "line", dict(CROSSED, y=-.125, lean=-9.)))
shove = keyed((0, "line", dict(CROSSED, y=-.125, lean=-9.)), (3, "out", dict(SHOVED, y=.205)), (5, "inout", SHOVED))
shove_back = keyed((0, "line", SHOVED), (3, "inout", dict(z=-.165)), (7, "out", dict(GUARD, z=.030, y=-.020, lean=8., cape=-8., left=(-.03, .250, .10, 8., 18.), right=(.04, -.120, .09, -28., 22.), grip=(.290, .060, 1.080), aim=(-.40, .72, .55))),
                   (11, "in", dict(GUARD, z=-.150, lean=12., cape=16., aim=(-.10, .92, .16))), (22, "inout", dict(GUARD, flow=0., wave=1.)))
# Something comes down on it: the shaft goes up crosswise and takes it.
RAISED = dict(UNDER, palm=(-.10, -.45, .88), under=(.10, -.45, .88), grip=(.360, .235, 1.700), aim=(-1., .03, .05), along=.72, z=-.110, y=.020, lean=-9., twist=2., nod=-16., shrug=12., cape=2., left=(-.05, .200, 0, 14., 0), right=(.05, -.200, 0, -30., 0))
catch = keyed((0, "line", dict(GUARD, under=(.55, 0., -.83))), (3, "out", RAISED), (5, "out", dict(grip=(.360, .200, 1.590), z=-.225, lean=-3., cape=18., flow=5., wave=.3)), (9, "inout", dict(z=-.190, grip=(.360, .230, 1.640))),
              (12, "out", dict(grip=(.360, .400, 1.700), z=-.080, lean=8., cape=10., wave=.8)), (16, "inout", dict(GUARD, under=(.55, 0., -.83), flow=0., wave=1.)))
flinch = keyed((0, "line", GUARD), (2, "out", dict(y=-.080, lean=-12., nod=10., twist=16., grip=(.270, -.120, 1.090), aim=(-.02, .84, .54), left=(-.02, .190, .03, 10., 10.), cape=-6.)), (6, "inout", dict(y=-.03, lean=9., nod=-4., z=-.095, left=(-.02, .190, 0, 10., 0), aim=(-.08, .92, .26), cape=12.)), (12, "spring", GUARD))
reel = keyed((0, "line", GUARD), (3, "out", dict(y=-.200, x=.05, z=-.030, lean=-24., nod=16., twist=2., side=9., grip=(.420, -.030, 1.180), aim=(.40, .55, .74), hold=.0, free=(-.420, .180, 1.260), left=(-.04, .080, .10, 14., 22.), right=(.09, -.420, 0, -40., 0), cape=-14., flow=8., wave=.3)),
             (8, "inout", dict(y=-.250, z=-.170, lean=8., nod=0., side=-6., grip=(.400, -.100, 1.020), aim=(.30, .75, .52), free=(-.380, .260, 1.020), left=(-.06, -.020, 0, 14., 0), cape=20., wave=.8)), (13, "inout", dict(y=-.140, lean=14., side=2., z=-.130, wave=1.2)), (20, "inout", dict(GUARD, side=0., x=0., flow=0., wave=2., free=(-.250, .075, .930))))
# The lance is thrown up and away; it staggers behind it, wide open.
thrown = keyed((0, "line", GUARD), (3, "out", dict(hold=0., grip=(.460, .020, 1.660), aim=(.45, -.15, .90), free=(-.500, .060, 1.300), y=-.190, z=.0, lean=-26., twist=-26., nod=14., left=(-.05, .120, .08, 16., 20.), right=(.10, -.430, 0, -44., 0), cape=-16., flow=9., wave=.3)),
               (9, "inout", dict(grip=(.560, -.140, 1.420), aim=(.78, -.30, .56), y=-.250, z=-.120, lean=-12., side=8., left=(-.07, -.060, 0, 18., 0), wave=.8)), (15, "inout", dict(grip=(.540, .060, 1.120), aim=(.85, .30, .20), lean=16., side=-6., z=-.175, y=-.180, free=(-.420, .220, .980), wave=1.3, cape=20.)),
               (21, "inout", dict(lean=20., side=3., z=-.160, nod=6., wave=1.7)), (30, "inout", dict(GUARD, side=0., flow=0., wave=2., free=(-.250, .075, .930))))
# Goes down on one knee by its own lance, holds on to it, and lets go.
fall = keyed((0, "line", GUARD), (4, "out", dict(y=-.120, lean=-16., nod=10., hold=0., grip=(.380, .060, 1.260), aim=(.12, .30, .95), palm=(-.35, .93, 0.), free=(-.360, .200, 1.160), left=(-.03, .150, .03, 12., 12.), cape=-8., flow=6., wave=.3)),
             (13, "in", dict(y=.020, z=-.440, lean=14., twist=6., nod=-8., grip=(.340, .330, 1.180), aim=(.04, .02, 1.), hold=0., free=(-.180, .230, .560), left=(-.04, .280, 0, 12., 0), right=(.05, -.300, 0, -10., 62.), cape=24., wave=.9)),
             (17, "out", dict(z=-.420, lean=18.)), (28, "inout", dict(z=-.435, lean=24., nod=-26., grip=(.340, .330, 1.120), free=(-.170, .180, .420), wave=1.2, flow=2.)),
             (40, "in", dict(z=-.520, lean=46., nod=-30., side=-10., twist=-8., grip=(.430, .420, .760), aim=(.50, .20, .84), free=(-.200, .260, .250), left=(-.05, .250, 0, 14., 0), cape=30.)), (44, "out", dict(z=-.515, lean=43.)), (48, "line", {}))
CLIPS = [clip(name, n, lambda f, at=at: solve(at(f))) for name, n, at in (("Idle", 80, idle), ("Move", LOOP, march), ("Windup", 28, wind), ("Strike", 5, strike), ("Recover", 30, recover), ("Cut_Windup", 14, shove_up), ("Cut", 5, shove), ("Cut_Recover", 22, shove_back),
         ("Catch", 16, catch), ("Stagger", 12, flinch), ("Stagger_Heavy", 20, reel), ("Parried", 30, thrown), ("Death", 48, fall))]

body, lance = finish(ROOT, "Wayguard", rig, "WayguardBody", "Lance", actions=CLIPS, strength=2.2)
rig.animation_data.action = bpy.data.actions["Strike"]
bpy.context.scene.frame_set(6)
print("TIP at the end of the thrust", [round(x, 3) for x in rig.pose.bones["hand_r"].matrix @ REST["hand_r"].inverted() @ (G + V((0, 2.74, 0)))])

if PREVIEW:
    view = Preview(rig, (body, lance), (640, 640))
    bpy.ops.mesh.primitive_plane_add(size=30)
    snow = bpy.data.materials.new("Snow ground")
    snow.use_nodes = True
    snow.node_tree.nodes.clear()
    paint, end = snow.node_tree.nodes.new("ShaderNodeEmission"), snow.node_tree.nodes.new("ShaderNodeOutputMaterial")
    paint.inputs[0].default_value = (*lin("dfe8f4"), 1)
    snow.node_tree.links.new(paint.outputs[0], end.inputs[0])
    bpy.context.object.data.materials.append(snow)
    view.pose("Idle", 1)
    for name, yaw, scale, lift in (("a_front34", 35, 2.3, .20), ("a_front", 0, 2.3, .15), ("a_back", 200, 2.3, .35), ("a_side", 90, 2.6, .15), ("a_high", 40, 2.7, 1.2), ("a_game", 40, 7.5, 1.2)):
        view.shot(name, yaw, (0, .15, .95) if scale < 5 else (0, 0, .5), scale, lift)
    view.shot("a_face", 18, (0, .05, 1.52), .75, .10)
    for name, clip_, frames in (("c_move", "Move", (0, 6, 11, 17)), ("d_windup", "Windup", (7, 19, 28)), ("e_strike", "Strike", (1, 5)), ("f_recover", "Recover", (12, 20)), ("g_shove", "Cut_Windup", (12,)), ("h_shove", "Cut", (5,)), ("i_back", "Cut_Recover", (7, 11)),
                               ("j_catch", "Catch", (3, 5, 12)), ("k_stagger", "Stagger", (2,)), ("l_heavy", "Stagger_Heavy", (3, 8)), ("m_parried", "Parried", (3, 9, 15)), ("n_death", "Death", (4, 13, 28, 48))):
        for f in frames:
            view.pose(clip_, f + 1)
            view.shot(f"{name}{f:02d}", 62, (0, .55, .95), 3.6, .28)
