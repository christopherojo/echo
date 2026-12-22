"""Claude's echo guard: a new mesh shaped from docs/gameplay/44-echo-guard.png on the game's existing skeleton.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
The skeleton and clips come from Assets/Echo/Art/Characters/EchoGuard/EchoGuard_Animations.fbx, so every animation in
the game plays on it unchanged. Proportions are measured off the sheet (650 px tall = 1.74 m).

Faces +Y, Z up, so its left hand is on -X; arms rest straight out along X. One white toon material times painted
vertex colour (EG_painted), plus the echo glow in the eyes and the sword's cracks (EG_echo), which takes each player's
colour in the game. Writes EchoGuard.fbx and EchoGuard.materials.json beside this file; the Unity builder copies them.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from toonkit import *

ROOT = Path(__file__).resolve().parent
rig = start("EG", "f2c14e", 44, "EchoGuard/EchoGuard_Animations.fbx")

CLOTH, SHIRT, WRAP, MASK = lin("d9c8ba"), lin("cdbcae"), lin("dccdbf"), lin("efe6dc")
TROUSERS, LEATHER, SASH, SKIN = lin("5b4d4e"), lin("5a4745"), lin("b8474b"), lin("cf9d84")
BRASS, BRASS_LIT, GRIP, STEEL, DARK = lin("c79a4b"), lin("e6bf72"), lin("8a5f55"), lin("ddccbd"), lin("2b2226")

# ---- legs ---------------------------------------------------------------------------------------------------------
def one_leg(s):
    x = lambda v: s * v
    # Baggy trousers: narrow at the sash, widest just above the knee, gathered hard into the cuff.
    shape = [(.95, .066, .078, .108, 0), (.86, .088, .104, .132, .3), (.74, .116, .128, .146, 0), (.62, .138, .150, .156, .3),
             (.525, .146, .162, .164, 0), (.455, .134, .136, .138, .3), (.40, .114, .094, .096, 0), (.355, .104, .068, .072, .3)]
    rings([oval((x(cx), -.034 - .012 * ramp(.95 - z, 0, .6), z), rx, ry, 10, spin, rough=.035) for z, cx, rx, ry, spin in shape],
          lambda p: TROUSERS * (.86 + .22 * max(0, min(1, ramp(p.z, .40, .85))) + noise.noise(p * 9) * .10), leg, bevel=.007, tone=(.72, 1.06))
    for a in range(9):
        # Gathers above the cuff.
        t = 2 * pi * a / 9 + .2
        c = V((x(.104), -.046, 0))
        hull([c + V((cos(t + d) * r, sin(t + d) * r, z)) for d, r, z in ((-.12, .066, .372), (.12, .066, .372), (-.05, .088, .372), (.05, .088, .372), (0, .100, .425))],
             TROUSERS * .92, leg, bevel=.002)
    # Brass cuff, eight flat sides with rivets.
    c = V((x(.103), -.052, 0))
    ring = lambda r, z: [c + V((cos(pi / 8 + k * pi / 4) * r, sin(pi / 8 + k * pi / 4) * r, z)) for k in range(8)]
    rings([ring(.066, .286), ring(.086, .282), ring(.088, .368), ring(.066, .372)], BRASS, only("calf" + tag(V((s, 0, 0)))), bevel=.005, tone=(.72, 1.08), edge=.22)
    for k in range(8):
        a = k * pi / 4
        out = V((cos(a), sin(a), 0))
        hull([c + out * d + V((-out.y, out.x, 0)) * cos(q) * r + V((0, 0, .325 + sin(q) * r)) for d, r in ((.078, .0125), (.0875, .008)) for q in [j * pi / 3 for j in range(6)]],
             BRASS_LIT, only("calf" + tag(V((s, 0, 0)))), bevel=0)
    # Bandaged shin, turn over turn.
    for k in range(7):
        z = .30 - k * .031
        r = .052 - .0016 * k
        cy = -.056 - .02 * ramp(.3 - z, 0, .2)
        loop = lambda grow, dz: [V((x(.102) + cos(a) * (r + grow), cy + sin(a) * (r + grow) * 1.06, z + dz + sin(a + k * 2.1) * .007)) for a in [2 * pi * j / 9 for j in range(9)]]
        rings([loop(-.004, .021), loop(.004, .012), loop(.004, -.012), loop(-.004, -.021)], WRAP * (1. if k % 2 else .9), foot, bevel=0, jitter=.05)
    # Foot, toes and sandal.
    fx = x(.106)
    hull([V((fx + sx * w, y, z)) for y, w, z in ((-.125, .034, .032), (-.12, .03, .085), (-.06, .044, .125), (.02, .043, .10), (.09, .052, .062), (.125, .053, .032), (.05, .052, .032)) for sx in (-1, 1)],
         SKIN, foot, bevel=.006, jitter=.02)
    for k in range(5):
        # Big toe on the inside.
        r = (.0195, .0145, .0135, .0125, .0115)[k]
        tx, ty = fx - s * (.036 - k * .0195), .152 - .008 * k * (1 + k * .22)
        hull([V((tx + cos(a) * r * q, ty + dy, .034 + r + sin(a) * r * q * .95)) for dy, q in ((-.04, .95), (.006, 1.), (.02, .55)) for a in [j * pi / 3 for j in range(6)]],
             SKIN * 1.04, only("ball" + tag(V((s, 0, 0)))), bevel=0, jitter=.02)
    outline = [(-.142, .022), (-.13, .046), (-.05, .052), (.05, .062), (.125, .066), (.168, .046), (.178, .012)]
    sole = [(fx + w, y) for y, w in outline] + [(fx - w, y) for y, w in outline[::-1]]
    rings([[V((px, py, z)) for px, py in sole] for z in (.0, .032)], LEATHER, foot, bevel=.005, tone=(.7, 1.1))
    for y, z, w, d, lean in ((.045, .088, .060, .030, .3), (-.03, .118, .052, .022, -.5)):
        # Straps over the instep.
        arch = lambda dy, grow: [V((fx + cos(a) * (w + grow), y + dy + sin(a) * lean * .03, .03 + sin(a) * (z - .022 + grow))) for a in [pi * j / 8 for j in range(9)]]
        rings([a + b[::-1] for a, b in ((arch(-d, .004), arch(-d, -.004)), (arch(d, .004), arch(d, -.004)))], LEATHER * 1.12, foot, bevel=.002)
    rings([[V((fx + cos(a) * (.045 + g), -.078 + sin(a) * (.054 + g), z)) for a in [2 * pi * j / 9 for j in range(9)]] for g, z in ((-.004, .084), (.004, .086), (.004, .106), (-.004, .108))], LEATHER * 1.12, foot, bevel=0)
sides(one_leg)
hull([V((sx * w, -.03 + sy * d, z)) for z, w, d in ((.95, .128, .104), (.80, .12, .11), (.66, .055, .07)) for sx in (-1, 1) for sy in (-1, 1)], TROUSERS * .9, lambda p: mix({"pelvis": .5, "thigh_r": .25, "thigh_l": .25}, {"pelvis": 1}, ramp(p.z, .66, .85)), bevel=.012)

# ---- body and sash ------------------------------------------------------------------------------------------------
rings([oval((0, cy, z), rx, ry, 12, .13, rough=.03) for z, rx, ry, cy in ((.98, .132, .102, -.022), (1.035, .150, .120, -.018), (1.09, .148, .116, -.014), (1.17, .152, .114, -.016), (1.25, .158, .108, -.026), (1.32, .128, .088, -.036), (1.38, .062, .062, -.03))],
      lambda p: SHIRT * (.90 + noise.noise(V((p.x * 7, p.y * 7, p.z * 3))) * .22), torso, bevel=.006, tone=(.74, 1.02))
rings([oval((0, -.022, z), r, r * .82, 14) for z, r in ((.945, .140), (.952, .151), (1.026, .151), (1.034, .140))], SASH * .82, torso, bevel=0)
for k, (z, tilt, h, grow) in enumerate(((.955, .02, .030, .004), (.985, -.03, .034, .008), (1.018, .025, .030, .004))):
    loop = lambda g, dz: [V((cos(a) * (.152 + grow + g), -.022 + sin(a) * (.124 + grow + g), z + dz + sin(a * 1. + k) * tilt * .5)) for a in [2 * pi * j / 14 for j in range(14)]]
    rings([loop(-.01, h * .7), loop(.006, h * .42), loop(.009, -h * .3), loop(-.01, -h * .7)], lambda p: SASH * (.92 + noise.noise(p * 14) * .25), torso, bevel=.002, tone=(.78, 1.08))
hull([V((-.018 + dx, .112 + dy, .992 + dz)) for dx, dy, dz in ((-.036, 0, -.012), (.036, 0, .012), (-.026, .034, -.022), (.03, .036, .022), (-.022, .03, .026), (.02, .032, -.026), (0, .002, .036), (0, .002, -.036), (0, .042, 0))], SASH * 1.06, only("pelvis"), bevel=.005)

shade_tail = lambda p: SASH * (.95 + .4 * noise.noise(V((p.x * 22, 0, p.z * 4))))
ribbon([(-.022, .118, .985), (-.034, .134, .90), (-.052, .140, .80), (-.078, .136, .665)], (.05, .066, .074, .078), .009, shade_tail, tails, ragged=.04)
ribbon([(-.008, .124, .985), (-.006, .140, .90), (-.002, .144, .78), (.006, .138, .615)], (.045, .064, .074, .082), .009, shade_tail, tails, ragged=.045)

# ---- arms ---------------------------------------------------------------------------------------------------------
def one_arm(s):
    side = "_r" if s > 0 else "_l"
    z = lambda x: 1.299 - .014 * ramp(x, .159, .352) if x < .352 else 1.285
    rings([oval((s * x, -.061, z(x)), r, r * k, 9, .2, "x", rough=.02) for x, r, k in ((.135, .046, 1.1), (.175, .055, 1.08), (.22, .049, 1.), (.285, .043, 1.), (.345, .041, 1.), (.375, .039, 1.))][::s],
          SKIN, arm, bevel=.004, jitter=.02, tone=(.82, 1.02))
    for k in range(9):
        # Forearm wraps: they bulge at the elbow and thin to the wrist, and the last turns cross the palm.
        x = .352 + k * .0272
        r = .0475 - .0019 * k + (.004 if k in (0, 3) else 0)
        loop = lambda g, dx: [V((s * (x + dx + sin(a + k * 1.7) * .006), -.060 + cos(a) * (r + g), z(x) + sin(a) * (r + g))) for a in [2 * pi * j / 9 for j in range(9)]]
        rings([loop(-.005, -.019), loop(.003, -.011), loop(.003, .011), loop(-.005, .019)][::s], WRAP * (1. if k % 2 else .9), arm, bevel=0, jitter=.05)
    ribbon([(s * .40, -.055, 1.245), (s * .405, -.052, 1.215), (s * .415, -.055, 1.18)], (.018, .016, .014), .004, WRAP * .95, arm, ragged=.012)
    # The palm, wrapped, then bare fingers along their own bones.
    palm = [V((s * x, y, zz)) for x, y0, y1, z0, z1 in ((.575, -.092, -.032, 1.266, 1.312), (.635, -.108, -.020, 1.262, 1.316), (.700, -.106, -.012, 1.264, 1.306)) for y in (y0, y1) for zz in (z0, z1)]
    hull(palm, WRAP * .96, arm, bevel=.008)
    hull([V((s * .688, y, zz)) for y in (-.104, -.014) for zz in (1.263, 1.305)] + [V((s * .716, y, zz)) for y in (-.100, -.014) for zz in (1.267, 1.299)], SKIN, only("hand" + side), bevel=.006, jitter=.02)
    fingers(s, SKIN)
sides(one_arm)

# ---- short cape, cowl and cloak -----------------------------------------------------------------------------------
# In the rest pose the arms are straight out, so the cape lies out along them and hangs only front and back.
count, grid = 28, []
hem = [torn(k, .062) for k in range(count)]
for v in (0., .3, .62, 1.):
    row = []
    for k in range(count):
        a = 2 * pi * k / count
        c, s = cos(a), sin(a)
        out = V((c * (.115 + .185 * v + hem[k] * (v == 1.) * abs(c)), -.045 + s * (.095 + .062 * v), 0))
        fall = ((.135 if s > 0 else .185) * v ** 1.25 + hem[k] * (v == 1.)) * (abs(s) ** 1.3) + .018 * v * abs(c)
        out.z = 1.372 - fall + .006 * (k % 2) * (v > 0) + (.012 * abs(c) if v < .5 else 0)
        row.append((out, V((c * .3, s * .8, .5 + .5 * abs(c))).normalized()))
    grid.append(row)
sheet(grid, lambda p: CLOTH * (.94 + .32 * noise.noise(V((p.x * 9, p.y * 9, p.z * 5)))), cape, .010, True, tone=(.74, 1.04))

def roll(centre, rx, ry, thick, tall, tilt, lean, phase, tint):
    """One turn of the cloth wound round the neck: a fat uneven ring."""
    loops = []
    for k in range(16):
        a = 2 * pi * k / 16
        fat = 1 + .28 * sin(a * 2 + phase) + random.uniform(-.08, .08)
        c = V(centre) + V((cos(a) * rx, sin(a) * ry, sin(a) * tilt + cos(a) * lean))
        out = V((cos(a), sin(a), 0))
        loops.append([c + out * cos(q) * thick * fat + V((0, 0, sin(q) * tall * fat)) for q in [2 * pi * j / 6 + .4 for j in range(6)]])
    rings(loops, lambda p: tint * (.95 + .3 * noise.noise(p * 8 + V((phase, 0, 0)))), cowl, closed=True, bevel=.004, tone=(.70, 1.04), jitter=.05)
roll((0, -.030, 1.325), .158, .132, .052, .044, -.062, .026, .4, CLOTH)
roll((0, -.026, 1.362), .138, .128, .048, .040, -.052, -.034, 2.1, CLOTH * 1.05)
roll((0, -.034, 1.408), .112, .104, .042, .032, -.012, .018, 3.9, CLOTH * .95)

count, rows, grid = 21, 9, []
drop = []
for k in range(count):
    u = k / (count - 1) * 2 - 1
    # Long tatters: deep near the middle and at both sides, bitten away between.
    drop.append(.10 * cos(u * 7.5) + .05 * cos(u * 3 + .6) - torn(k, .13) + (.05 if abs(u) > .8 else 0))
for i in range(rows):
    v = i / (rows - 1)
    row = []
    for k in range(count):
        u = k / (count - 1) * 2 - 1
        fold = .016 * sin(u * 13 + v * 2) * min(1, v * 2.2)
        wide = .175 + .105 * v
        x = u * wide + .01 * sin(v * 6 + u * 4)
        y = -.128 - .05 * v - .13 * v ** 2.2 + .085 * abs(u) ** 2.4 * (1 - .3 * v) + fold
        z = 1.345 - v * .69 + (drop[k] * v ** 4)
        row.append((V((x, y, z)), V((u * .35, -1, .1)).normalized()))
    grid.append(row)
sheet(grid, lambda p: CLOTH * (.93 + .30 * noise.noise(V((p.x * 10, p.y * 3, p.z * 2.2))) - .16 * max(0, ramp(.85 - p.z, 0, .3))), cloak, .011, False, tone=(.72, 1.03), jitter=.03)

# ---- hood and mask ------------------------------------------------------------------------------------------------
half = [(0, 1.742), (.062, 1.724), (.124, 1.668), (.170, 1.565), (.197, 1.468), (.166, 1.412), (.085, 1.384), (0, 1.374)]
face = half + [(-x, z) for x, z in half[-2:0:-1]]
def hood_ring(y, scale, lift=0., lean=0.):
    return [V((x * scale, y + (z - 1.545) * lean, 1.545 + (z - 1.545) * scale + lift)) for x, z in face]
def gauge(p):
    """How far out toward the hood's outline a point is: 1 on it, 0 at the middle."""
    a, best = V((p.x, p.z - 1.545)), 0
    for (x0, z0), (x1, z1) in zip(face, face[1:] + face[:1]):
        n = V((z1 - z0, x0 - x1)).normalized()
        d = n.dot(V((x0, z0 - 1.545)))
        best = max(best, n.dot(a) / d)
    return best
hood = [hood_ring(-.236, .30, .056), hood_ring(-.168, .76, .022, -.10), hood_ring(-.040, 1.0, .004), hood_ring(.090, .99, -.002, .10),
        hood_ring(.150, .93, -.010, .17), hood_ring(.152, .815, -.006, .17), hood_ring(.100, .74, -.004, .10), hood_ring(.030, .66)]
hood_part = rings(hood, lambda p: DARK * 1.2 if p.y > .0 and gauge(p) < .775 else CLOTH * (1.02 + .14 * noise.noise(p * 5)), only("Head"), bevel=.005, tone=(.70, 1.07), jitter=.045)
# The seam down each side of the hood.
def seam(s):
    path = [(.030, 1.655), (.020, 1.615), (.044, 1.575), (.030, 1.530), (.052, 1.490), (.040, 1.445), (.050, 1.420)]
    bm, row = bmesh.new(), []
    for i, (y, z) in enumerate(path):
        w = .0024 * (1 - abs(i / 3 - 1) * .7)
        row.append([bm.verts.new(skin.ray_cast(V((s * .5, y + dy, z)), V((-s, 0, 0)))[0] + V((s * .0012, 0, 0))) for dy in (-w, w)])
    for a, b in zip(row, row[1:]):
        f = bm.faces.new((a[0], a[1], b[1], b[0]))
        f.normal_update()
        if f.normal.x * s < 0:
            f.normal_flip()
    commit(bm, DARK * 1.8, only("Head"), bevel=0, tone=(1, 1), jitter=0, keep=True)
skin = BVHTree.FromPolygons([v.co for v in hood_part.data.vertices], [tuple(p.vertices) for p in hood_part.data.polygons])
sides(seam)

mask = Mask((0, .128, 1.527), .112, .146)
mask.build(MASK)
def eye(s):
    lens = lambda grow: [(s * (.052 + a * (1 + grow)), 1.532 + b * (1 + grow * 1.5)) for a, b in ((-.026, -.006), (-.010, .0075), (.010, .013), (.027, .012), (.018, -.004), (.002, -.0115))]
    mask.decal(lens(.28), DARK * 1.3, .0018)
    mask.decal(lens(0), GLOW, .0034, "glow")
sides(eye)
mask.crack([(.002, 1.668), (-.006, 1.632), (.006, 1.600), (-.007, 1.566), (.008, 1.535), (-.004, 1.500), (-.014, 1.462), (.004, 1.430), (.001, 1.396)], DARK * 1.4)
for path in (((-.007, 1.566), (-.028, 1.548)), ((.008, 1.535), (.030, 1.512)), ((-.014, 1.462), (-.036, 1.452))):
    mask.crack(path, DARK * 1.4, taper=True)

# ---- the broken greatsword ----------------------------------------------------------------------------------------
# Drawn in the sheet's pixels: along the blade, and across it (positive toward the cutting edge).
K, GRIP_AT = .001534, V((.656, -.05, 1.268))
def at(px, py, up=0.):
    return GRIP_AT + V(((py - 797) * K, (px - 520) * K, up))
def plate(outline, thick, tint, bevel=.004, ridge=None, mat=None, **kw):
    """A flat piece: an outline in pixels with thickness; ridge pulls the edge side thin, like a ground blade."""
    pts = []
    for px, py in outline:
        t = thick
        if ridge and py > ridge:
            t = thick * max(.12, 1 - (py - ridge) / (872 - ridge) * .9)
        pts += [at(px, py, t), at(px, py, -t)]
    if ridge:
        for (x0, y0), (x1, y1) in zip(outline, outline[1:] + outline[:1]):
            if (y0 - ridge) * (y1 - ridge) < 0:
                px = x0 + (x1 - x0) * (ridge - y0) / (y1 - y0)
                pts += [at(px, ridge, thick), at(px, ridge, -thick)]
    return hull(pts, tint, None, into=WEAPON, bevel=bevel, mat=mat, **kw)
steel = dict(tone=(.80, 1.02), jitter=.03, edge=.08)
for outline in ([(645, 757), (728, 757), (742, 762), (716, 800), (676, 822), (648, 836)],
                [(648, 846), (680, 826), (720, 806), (746, 764), (912, 757), (922, 768), (908, 800), (912, 818), (880, 836), (838, 866), (650, 870)],
                [(918, 822), (914, 800), (930, 766), (1058, 757), (1074, 766), (1046, 800), (1000, 812), (985, 838), (872, 866), (858, 862), (884, 840)],
                [(1004, 818), (1050, 804), (1082, 764), (1176, 760), (1218, 800), (1272, 862), (1080, 868), (884, 868), (990, 842)]):
    # Convex pieces that overlap a hair less than they touch: the dark lines between them are the breaks.
    plate(outline, .0195, STEEL, bevel=.0035, ridge=838, **steel)
plate([(650, 772), (1150, 774), (1200, 830), (650, 836)], .0125, DARK, bevel=0, jitter=0)
def crackle(path, wide, tint, up, mat=None):
    """A break drawn on both faces of the blade."""
    for face_ in (-1, 1):
        for i, (a, b) in enumerate(zip(path, path[1:])):
            a, b = V(a), V(b)
            n = V((b.y - a.y, a.x - b.x)).normalized()
            wa, wb = (wide * (1 - .75 * abs(2 * j / (len(path) - 1) - 1)) for j in (i, i + 1))
            bm = bmesh.new()
            thin = lambda q: up if q.y <= 838 else up - .0195 * (q.y - 838) / 34 * .9
            f = bm.faces.new([bm.verts.new(at(q.x, q.y, face_ * thin(q))) for q in (a + n * wa, a - n * wa, b - n * wb, b + n * wb)])
            f.normal_update()
            if f.normal.z * face_ < 0:
                f.normal_flip()
            commit(bm, tint, None, into=WEAPON, bevel=0, tone=(1, 1), jitter=0, mat=mat, keep=True)
for path in ([(744, 760), (728, 776), (718, 802), (684, 822), (650, 842)], [(918, 760), (928, 772), (910, 798), (914, 818), (880, 838), (852, 868)],
             [(1078, 760), (1062, 782), (1048, 802), (1002, 814), (984, 842)]):
    crackle(path, 6.4, DARK, .0202)
    crackle(path[:-1], 4.2, GLOW, .0207, "glow")
for path in ([(1120, 868), (1146, 832), (1176, 806)], [(1176, 806), (1216, 800)], [(1150, 806), (1176, 806)], [(800, 760), (788, 776)]):
    crackle(path, 1.5, DARK * 1.6, .0202)
for px in (799, 979):
    # Brass clasps holding it together: a strap across both faces, blocks over spine and edge.
    plate([(px - 12, 770), (px + 12, 770), (px + 14, 852), (px - 14, 852)], .0235, BRASS * .82, bevel=.002)
    for y0, y1 in ((746, 792), (830, 878)):
        plate([(px - 18, y0), (px + 18, y0), (px + 18, y1), (px - 18, y1)], .0285, BRASS, bevel=.004, tone=(.76, 1.1), edge=.2)
        for face_ in (-1, 1):
            m = (y0 + y1) / 2
            hull([at(px + cos(a) * r, m + sin(a) * r, face_ * z) for r, z in ((10, .028), (6.5, .0335)) for a in [j * pi / 4 for j in range(8)]], BRASS_LIT, None, into=WEAPON, bevel=0)
plate([(620, 772), (650, 762), (682, 800), (650, 836), (620, 826)], .030, BRASS, bevel=.005, tone=(.76, 1.1), edge=.2)
for tip in (((606, 720), (640, 716), (656, 762), (650, 800), (618, 800), (622, 764)), ((604, 890), (634, 896), (656, 838), (650, 796), (618, 796), (622, 832))):
    plate(tip, .0235, BRASS, bevel=.005, tone=(.76, 1.1), edge=.2)
for face_ in (-1, 1):
    hull([at(648 + cos(a) * r, 800 + sin(a) * r, face_ * z) for r, z in ((11, .029), (7, .036)) for a in [j * pi / 4 for j in range(8)]], BRASS_LIT, None, into=WEAPON, bevel=0)
def spool(px0, px1, r0, r1, tint, n=8, **kw):
    hull([at(px, 797 + cos(a) * r / K, sin(a) * r) for px, r in ((px0, r0), (px1, r1)) for a in [2 * pi * j / n + pi / 8 for j in range(n)]], tint, None, into=WEAPON, **kw)
for k in range(9):
    px = 432 + k * 19.5
    spool(px, px + 20.5, .0215 if k % 2 else .0232, .0232 if k % 2 else .0215, GRIP * (1 if k % 2 else .86), bevel=.0015)
spool(600, 624, .026, .028, GRIP * .7, bevel=.002)
spool(420, 434, .026, .026, GRIP * .7, bevel=.002)
spool(390, 421, .034, .034, BRASS, bevel=.004, tone=(.76, 1.1), edge=.2)
spool(379, 391, .022, .034, BRASS_LIT, bevel=.002)

guard, blade = finish(ROOT, "EchoGuard", rig, "EchoGuard", "Greatsword")

if PREVIEW:
    view = Preview(rig, (guard, blade))
    blade.hide_render = True
    view.lower_arms(48)
    for name, yaw in (("a_front", 0), ("b_side", 90), ("c_back", 180)):
        view.shot(name, yaw)
    view.shot("d_face", 24, (0, .05, 1.48), .75, .12)
    blade.hide_render = False
    for name, clip, frame, yaw in (("e_idle", "Guard_Idle", 10, 30), ("f_jog", "Jog_Fwd_Loop", 8, 60), ("g_slash", "Slash1", 9, 30), ("h_back", "Guard_Idle", 10, 205)):
        view.pose(clip, frame)
        view.shot(name, yaw, (0, .1, .85), 2.3, .25)
    guard.hide_render = True
    view.weapon("l_sword", (.66, .42, 1.27), 1.55)
