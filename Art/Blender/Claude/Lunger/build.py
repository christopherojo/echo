"""Claude's Lunger: shaped from docs/gameplay/45-lunger.png on the game's existing skeleton, so its clips are unchanged.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Writes Lunger.fbx (body "LungerBody", curved sword "Blade" in the right hand) and Lunger.materials.json.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from toonkit import *

ROOT = Path(__file__).resolve().parent
rig = start("LG", "e8504a", 45, "Enemies/Lunger/Lunger_Animations.fbx")

CLOAK, HOOD, HUSK, TUNIC = lin("7c6078"), lin("745a74"), lin("4c4850"), lin("5b5560")
WRAP, GLOVE, BOOT, BELT = lin("a58d86"), lin("6a5352"), lin("5f4b4d"), lin("8f5f4c")
MASK, GOLD, RAG, DARK, IRON, GRIP = lin("ece3d6"), lin("a9875a"), lin("d8cdc0"), lin("241d25"), lin("4d4854"), lin("74507a")
RED = lin("e0484c")
cloth = lambda c, k=1.: (lambda p: c * (k * (.94 + .32 * noise.noise(V((p.x * 9, p.y * 6, p.z * 4))))))

# ---- legs: lean, bunched trousers over the knee, wrapped shins, heavy boots -----------------------------------------
def one_leg(s):
    x = lambda v: s * v
    rings([oval((x(cx), cy, z), rx, ry, 9, spin, rough=.03) for z, cx, cy, rx, ry, spin in (
        (.95, .058, -.036, .082, .096, 0), (.84, .088, -.036, .092, .104, .2), (.70, .100, -.034, .086, .094, 0), (.58, .102, -.030, .080, .086, .2),
        (.50, .102, -.026, .092, .096, 0), (.435, .102, -.034, .084, .086, .2), (.405, .102, -.040, .060, .062, 0))], HUSK, leg, bevel=.006, tone=(.72, 1.08))
    # A bound pad over the knee.
    hull([V((x(.102) + dx, y, z)) for dx, y, z in ((-.058, .040, .545), (.058, .040, .545), (-.066, .044, .47), (.066, .044, .47), (-.044, .030, .415), (.044, .030, .415), (0, .082, .50), (0, .062, .43), (-.03, .074, .52), (.03, .074, .52))],
         HUSK * 1.25, leg, bevel=.004)
    for k in range(6):
        z, r = .405 - k * .036, .054 - .0015 * k
        cy = -.043 - .03 * ramp(.42 - z, 0, .3)
        loop = lambda g, dz: [V((x(.102) + cos(a) * (r + g), cy + sin(a) * (r + g) * 1.05, z + dz + sin(a + k * 1.9) * .010)) for a in [2 * pi * j / 9 for j in range(9)]]
        rings([loop(-.004, .024), loop(.004, .013), loop(.004, -.013), loop(-.004, -.024)], WRAP * (1. if k % 2 else .88), leg, bevel=0, jitter=.06)
    for z, r, h, k in ((.205, .064, .024, 1.05), (.165, .058, .022, .92)):
        band((x(.102), -.066, z), (0, 0, 1), r * .8, r, h, BOOT * k, foot, 8, .3, bevel=.004)
    fx = x(.105)
    rings([oval((fx, -.072, z), rx, ry, 8, .39) for z, rx, ry in ((.18, .050, .052), (.11, .050, .056), (.05, .054, .064))], BOOT, foot, bevel=.005)
    hull([V((fx + sx * w, y, z)) for y, w, z in ((-.142, .034, .0), (-.135, .040, .085), (-.05, .050, .125), (.03, .050, .098), (.09, .056, .070), (.165, .050, .050), (.190, .034, .018), (.185, .036, .0), (.08, .060, .0), (.08, .060, .035), (-.06, .048, .0)) for sx in (-1, 1)],
         BOOT * 1.05, foot, bevel=.007, tone=(.7, 1.08))
    hull([V((fx + sx * w, y, z)) for y, w, z in ((.095, .057, .066), (.165, .051, .052), (.194, .035, .020), (.10, .060, .02)) for sx in (-1, 1)], BOOT * 1.3, foot, bevel=.004)
sides(one_leg)
hull([V((sx * w, -.032 + sy * d, z)) for z, w, d in ((.96, .112, .094), (.80, .098, .092), (.68, .040, .055)) for sx in (-1, 1) for sy in (-1, 1)], HUSK * .9,
     lambda p: mix({"pelvis": .5, "thigh_r": .25, "thigh_l": .25}, {"pelvis": 1}, ramp(p.z, .68, .86)), bevel=.010)

# ---- body, belt and hanging strips ----------------------------------------------------------------------------------
rings([oval((0, cy, z), rx, ry, 10, .3, rough=.03) for z, rx, ry, cy in ((.94, .112, .092, -.028), (1.02, .110, .086, -.020), (1.12, .122, .094, -.016), (1.23, .140, .100, -.024), (1.31, .124, .086, -.036), (1.38, .060, .060, -.03))],
      TUNIC, torso, bevel=.006, tone=(.70, 1.05))
for k in range(4):
    # Ribs of the tunic: overlapping bound cloth.
    z = 1.075 + k * .058
    r = .116 + .009 * k
    loop = lambda g, dz: [V((cos(a) * (r + g), -.018 + sin(a) * (r * .76 + g), z + dz + abs(cos(a)) * .02)) for a in [2 * pi * j / 12 for j in range(12)]]
    rings([loop(-.008, .03), loop(.006, .012), loop(.008, -.022), loop(-.006, -.032)], TUNIC * (1.12 if k % 2 else .92), torso, bevel=.002)
band((0, -.024, .985), (0, 0, 1), .10, .128, .024, BELT, torso, 12, 0, .82, bevel=.004)
band((0, -.024, .948), (0, 0, 1), .10, .124, .010, BELT * .75, torso, 12, 0, .82, bevel=.002)
hull([V((-.02 + dx, .082 + dy, .985 + dz)) for dx in (-.026, .026) for dy, k in ((0, 1), (.018, .7)) for dz in (-.030 * k, .030 * k)], GOLD, only("pelvis"), bevel=.004, edge=.2)
def strip(x, y, top, bottom, wide, lean, tint, out=1):
    n, grid = 5, []
    for i in range(n):
        t = i / (n - 1)
        w = wide * (.75 + .45 * t if i < n - 1 else .08)
        c = V((x + lean * t, y + out * (.018 * sin(t * pi) + .02 * t), top + (bottom - top) * t))
        grid.append([(c + V((w * u, -out * abs(u) * .012, 0)), V((u * .4, out, 0)).normalized()) for u in (-.5, 0, .5)])
    sheet(grid, cloth(tint), tails, .008, False, tone=(.74, 1.05))
for x, y, bottom, wide, lean, tint in ((-.085, .066, .66, .075, -.05, CLOAK), (.080, .066, .64, .080, .045, CLOAK), (-.030, .084, .55, .078, -.012, CLOAK * .92), (.036, .080, .70, .060, .014, CLOAK * 1.12)):
    strip(x, y, .965, bottom, wide, lean, tint)
for x, bottom, wide, lean, tint in ((-.075, .62, .09, -.04, CLOAK * .85), (.075, .66, .09, .04, CLOAK * .8), (0, .54, .10, 0, CLOAK * .9)):
    strip(x, -.112, .965, bottom, wide, lean, tint, -1)

# ---- arms: dark sleeves, wrapped forearms, long gloves ----------------------------------------------------------------
def one_arm(s):
    side = "_r" if s > 0 else "_l"
    z = lambda x: 1.299 - .014 * ramp(x, .159, .352) if x < .352 else 1.285
    rings([oval((s * x, -.061, z(x)), r, r * k, 8, .2, "x", rough=.03) for x, r, k in ((.130, .050, 1.1), (.175, .056, 1.08), (.22, .049, 1.), (.265, .046, 1.), (.285, .052, 1.), (.30, .040, 1.))][::s], HUSK, arm, bevel=.005)
    for k in range(7):
        x, r = .295 + k * .026, .041 - .0006 * k
        loop = lambda g, dx: [V((s * (x + dx + sin(a + k * 1.7) * .009), -.061 + cos(a) * (r + g), z(x) + sin(a) * (r + g))) for a in [2 * pi * j / 8 for j in range(8)]]
        rings([loop(-.004, -.019), loop(.004, -.010), loop(.004, .010), loop(-.004, .019)][::s], WRAP * (1. if k % 2 else .86), arm, bevel=0, jitter=.06)
    # The glove flares over the wraps and is bound twice.
    rings([oval((s * x, -.060, 1.285), r, r, 8, .2, "x") for x, r in ((.452, .040), (.455, .054), (.475, .052), (.52, .043), (.575, .036), (.60, .034))][::s], GLOVE, arm, bevel=.004, tone=(.7, 1.08))
    for x, r in ((.466, .057), (.545, .044)):
        band((s * x, -.060, 1.285), (1, 0, 0), r * .8, r, .010, GLOVE * .72, arm, 8, .2, bevel=.002)
    hull([V((s * x, y, zz)) for x, y0, y1, z0, z1 in ((.570, -.090, -.034, 1.266, 1.308), (.635, -.106, -.022, 1.264, 1.314), (.712, -.102, -.014, 1.267, 1.302)) for y in (y0, y1) for zz in (z0, z1)], GLOVE * 1.05, arm, bevel=.008)
    fingers(s, GLOVE * 1.12, 1.05, 1.)
sides(one_arm)

# ---- cloak: a short layer over the arms and one long layer in tatters down the back -----------------------------------
count, grid = 30, []
hem = [torn(k, .11) for k in range(count)]
for v in (0., .3, .62, 1.):
    row = []
    for k in range(count):
        a = 2 * pi * k / count
        c, s = cos(a), sin(a)
        out = V((c * (.112 + .215 * v + hem[k] * (v == 1.) * abs(c)), -.045 + s * (.092 + .070 * v), 0))
        fall = ((.150 if s > 0 else .20) * v ** 1.2 + hem[k] * (v == 1.)) * abs(s) ** 1.2 + .024 * v * abs(c)
        out.z = 1.375 - fall + .008 * (k % 2) * (v > 0) + (.012 * abs(c) if v < .5 else 0)
        row.append((out, V((c * .3, s * .8, .5 + .5 * abs(c))).normalized()))
    grid.append(row)
sheet(grid, cloth(CLOAK, 1.06), cape, .010, True, tone=(.72, 1.06))

count, rows, grid = 25, 9, []
drop = [.08 * cos(k * 1.05) - torn(k, .20) for k in range(count)]
for i in range(rows):
    v, row = i / (rows - 1), []
    for k in range(count):
        u = k / (count - 1) * 2 - 1
        fold = .020 * sin(u * 14 + v * 2) * min(1, v * 2.2)
        x = u * (.185 + .215 * v) + .012 * sin(v * 6 + u * 4)
        y = -.130 - .06 * v - .17 * v ** 2 + .10 * abs(u) ** 2.4 * (1 - .3 * v) + fold
        # Splits run up between the tatters.
        row.append((V((x, y, 1.345 - v * .66 + drop[k] * v ** 3.2)), V((u * .35, -1, .1)).normalized()))
    grid.append(row)
sheet(grid, lambda p: CLOAK * ((.96 + .30 * noise.noise(V((p.x * 10, p.y * 3, p.z * 2.2)))) * (1 - .25 * max(0, min(1, ramp(.9 - p.z, 0, .4))))), cloak, .011, False,
      holes=((5, 5), (6, 11), (5, 18), (6, 20)), tone=(.70, 1.05), jitter=.04)

def roll(centre, rx, ry, thick, tall, tilt, lean, phase, tint):
    loops = []
    for k in range(16):
        a = 2 * pi * k / 16
        fat = 1 + .28 * sin(a * 2 + phase) + random.uniform(-.08, .08)
        c, out = V(centre) + V((cos(a) * rx, sin(a) * ry, sin(a) * tilt + cos(a) * lean)), V((cos(a), sin(a), 0))
        loops.append([c + out * cos(q) * thick * fat + V((0, 0, sin(q) * tall * fat)) for q in [2 * pi * j / 6 + .4 for j in range(6)]])
    rings(loops, tint, cowl, closed=True, bevel=.004, tone=(.66, 1.06), jitter=.05)
roll((0, -.034, 1.338), .140, .122, .046, .040, -.050, .022, .4, CLOAK * 1.04)
roll((0, -.030, 1.385), .116, .112, .042, .036, -.034, -.024, 2.1, CLOAK * .92)
# A gold clasp at the throat with two pale rags tied to it.
band((.0, .142, 1.262), (0, 1, .15), .0, .044, .009, GOLD * .8, only("spine_03"), 10, bevel=.004, edge=.2)
stud((.0, .148, 1.263), (0, 1, .15), .030, GOLD * 1.15, only("spine_03"), high=.35)
for x, lean, end in ((-.012, -.030, 1.10), (.014, .022, 1.125)):
    ribbon([(x, .140, 1.232), (x + lean * .6, .142, 1.17), (x + lean, .132, end)], (.016, .030, .040), .006, RAG, only("spine_03"), ragged=.022)

# ---- hood: deep, with a horn of cloth trailing from the crown -----------------------------------------------------------
half = [(0, 1.690), (.060, 1.672), (.116, 1.612), (.146, 1.530), (.150, 1.455), (.120, 1.400), (.060, 1.374), (0, 1.366)]
face = half + [(-x, z) for x, z in half[-2:0:-1]]
def hood_ring(y, scale, lift=0., lean=0., narrow=1.):
    return [V((x * scale * narrow, y + (z - 1.52) * lean, 1.52 + (z - 1.52) * scale + lift)) for x, z in face]
def gauge(p):
    a, best = V((p.x, p.z - 1.52)), 0
    for (x0, z0), (x1, z1) in zip(face, face[1:] + face[:1]):
        n = V((z1 - z0, x0 - x1)).normalized()
        best = max(best, n.dot(a) / n.dot(V((x0, z0 - 1.52))))
    return best
rings([hood_ring(-.205, .42, .045), hood_ring(-.140, .82, .020, -.08), hood_ring(-.030, 1.0, .004), hood_ring(.080, 1.0, .0, .08), hood_ring(.135, .95, -.006, .14), hood_ring(.138, .84, -.004, .14), hood_ring(.090, .78, .0, .08), hood_ring(.020, .68)],
      lambda p: DARK if p.y > 0 and gauge(p) < .81 else HOOD * (1.02 + .2 * noise.noise(p * 6)), only("Head"), bevel=.005, tone=(.66, 1.10), jitter=.05)
tube([(0, -.050, 1.640), (0, -.140, 1.660), (.004, -.215, 1.668), (.010, -.285, 1.655), (.014, -.345, 1.668)], (.098, .088, .060, .034, .004), HOOD * 1.03, only("Head"), n=7, flat=.8, rough=.06, bevel=.004, tone=(.66, 1.10))
for s in (-1, 1):
    # Folds pressed into the cloth.
    tube([(s * .108, .060, 1.632), (s * .140, .010, 1.570), (s * .146, -.040, 1.500), (s * .128, -.080, 1.430)], (.006, .012, .013, .004), HOOD * 1.12, only("Head"), n=5, bevel=0)
mask = Mask((0, .088, 1.515), .104, .142, .062, .26, .0)
mask.build(MASK, count=14, levels=(0., .45, .80, 1.), smooth=False, tone=(.84, 1.02), jitter=.02)
for s in (-1, 1):
    dot = lambda r: [(s * .045 + cos(a) * r, 1.506 + sin(a) * r * 1.22) for a in [2 * pi * k / 10 for k in range(10)]]
    mask.decal(dot(.0215), MASK * .62, .0016)
    mask.decal(dot(.0170), DARK * .7, .0030)
mask.crack([(.0, 1.432), (.001, 1.400), (.0, 1.378)], MASK * .55, .0016)

# ---- the curved sword -------------------------------------------------------------------------------------------------
# Sheet pixels along the blade; across it, positive toward the cutting edge (+X in the hand).
K, AT = .001300, V((.650, -.04, 1.268))
at = lambda px, py, up=0.: AT + V(((py - 783) * K, (px - 582) * K, up))
def blade_strip(top, bottom, thick, edge_thin, tint, **kw):
    """A long curved piece: matching lists of (px, py) for its two long sides."""
    grid = []
    for (ax, ay), (bx, by) in zip(top, bottom):
        grid.append([at(ax, ay, thick), at(bx, by, edge_thin), at(bx, by, -edge_thin), at(ax, ay, -thick)])
    rings(grid, tint, None, into=WEAPON, bevel=0, **kw)
back = [(690, 766), (726, 755), (800, 760), (900, 760), (1000, 761), (1090, 766), (1170, 774), (1240, 785), (1300, 797)]
spine = [(690, 769), (726, 759), (800, 766), (900, 767), (1000, 768), (1090, 773), (1170, 780), (1240, 789), (1299, 797)]
line = [(690, 800), (726, 803), (800, 800), (900, 797), (1000, 794), (1090, 793), (1170, 793), (1240, 794), (1299, 798)]
edge = [(690, 804), (726, 808), (790, 811), (900, 808), (1000, 806), (1090, 805), (1170, 803), (1240, 800), (1300, 798)]
blade_strip(spine, line, .0145, .0125, IRON * .72, tone=(.8, 1.05))
blade_strip([(x, y - 3) for x, y in back], [(x, y + 1) for x, y in spine], .004, .0148, RED, tone=(.88, 1.05), jitter=.02)
blade_strip([(x, y - 1) for x, y in line], [(x, y + 3) for x, y in edge], .0128, .002, RED * 1.05, tone=(.88, 1.05), jitter=.02)
for i in range(1, 7):
    # A thread of heat along the ground edge.
    (x0, y0), (x1, y1) = line[i], line[i + 1]
    for up in (-1, 1):
        bm = bmesh.new()
        f = bm.faces.new([bm.verts.new(at(x, y + d, up * .0135)) for x, y, d in ((x0, y0, -2.), (x1, y1, -2.), (x1, y1, 1.), (x0, y0, 1.))])
        f.normal_update()
        if f.normal.z * up < 0:
            f.normal_flip()
        commit(bm, GLOW, None, into=WEAPON, bevel=0, tone=(1, 1), jitter=0, mat="glow", keep=True)
spool = lambda px0, px1, r0, r1, tint, n=6, **kw: hull([at(px, 783 + cos(a) * r / K, sin(a) * r) for px, r in ((px0, r0), (px1, r1)) for a in [2 * pi * j / n + pi / 6 for j in range(n)]], tint, None, into=WEAPON, **kw)
for k in range(7):
    spool(518 + k * 16, 535 + k * 16, .0175 if k % 2 else .0200, .0200 if k % 2 else .0175, GRIP * (1. if k % 2 else .82), bevel=.0015)
spool(628, 650, .026, .024, WRAP * .8, bevel=.003)
for (a, ra), (b, rb), (c, rc) in ((((474, .004), (492, .030), (520, .017))),):
    spool(a, b, ra, rb, IRON * 1.1, bevel=.002)
    spool(b, c, rb, rc, IRON * .9, bevel=.002)
for sgn in (-1, 1):
    # Two dark gems either side of the guard, and a gold one at its heart.
    c = lambda q, r, up: at(672 + q, 783 + sgn * r, up)
    hull([c(-10, 14, -.014), c(10, 14, -.014), c(-10, 14, .014), c(10, 14, .014), c(-21, 38, 0), c(21, 38, 0), c(0, 38, .021), c(0, 38, -.021), c(0, 60, 0)], IRON * 1.12, None, into=WEAPON, bevel=.002, tone=(.66, 1.15))
hull([at(672, 783, .030), at(672, 783, -.030), at(646, 783), at(698, 783), at(672, 757), at(672, 809)], GOLD, None, into=WEAPON, bevel=.003, edge=.2)

body, blade = finish(ROOT, "Lunger", rig, "LungerBody", "Blade")
if PREVIEW:
    view = Preview(rig, (body, blade))
    blade.hide_render = True
    view.lower_arms(48)
    view.shot("a_front", 0)
    view.shot("b_side", 90)
    blade.hide_render = False
    for name, clip, frame, yaw in (("c_idle", "Idle", 10, 20), ("d_windup", "Windup", 17, 0), ("e_side", "Windup", 17, 270), ("f_back", "Windup", 17, 180), ("g_move", "Move", 5, 40), ("h_strike", "Strike", 5, 40)):
        view.pose(clip, frame)
        view.shot(name, yaw, (0, .1, .8), 2.3, .15)
    body.hide_render = True
    view.weapon("l_blade", (.65, .40, 1.27), 1.3)
