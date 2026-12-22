"""Claude's Bulwark: shaped from docs/gameplay/50-bulwark.png on the game's existing skeleton, so its clips are unchanged.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Authored at the player's height; the game stands it 1.65 times as tall. Writes Bulwark.fbx (body "BulwarkBody", stone
hammer "Maul" in the right hand) and Bulwark.materials.json.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from toonkit import *

ROOT = Path(__file__).resolve().parent
rig = start("BW", "e8504a", 50, "Enemies/Bulwark/Bulwark_Animations.fbx")

PLATE, PLATE_LIT, BRASS, STUD = lin("6d6370"), lin("7e7280"), lin("b08d55"), lin("cfac6c")
FLESH, BELT, CLOTH, MASK, DARK = lin("5f444b"), lin("5a4848"), lin("96617a"), lin("ecdfcb"), lin("221b22")
STONE, IRON, GRIP = lin("a68f88"), lin("574d5a"), lin("6f4b4c")
plate = dict(bevel=.007, tone=(.66, 1.10), edge=.16, jitter=.04)
brass = dict(bevel=.005, tone=(.70, 1.08), edge=.22, jitter=.04)

# ---- legs -------------------------------------------------------------------------------------------------------------
def one_leg(s):
    x, side = (lambda v: s * v), tag(V((s, 0, 0)))
    rings([oval((x(cx), -.034, z), rx, ry, 9, spin, rough=.04) for z, cx, rx, ry, spin in ((.93, .074, .104, .118, 0), (.80, .112, .112, .124, .2), (.66, .126, .112, .122, 0), (.56, .128, .104, .112, .2), (.46, .126, .094, .100, 0))],
          FLESH, leg, bevel=.010, tone=(.70, 1.08))
    # Greave: two plates of a tapering tube, brass at both ends and up the shin.
    c = V((x(.122), -.055, 0))
    ring = lambda rx, ry, z: [c + V((cos(a) * rx, sin(a) * ry, z)) for a in [2 * pi * k / 10 + .16 for k in range(10)]]
    rings([ring(.094, .096, .43), ring(.112, .116, .425), ring(.106, .110, .30), ring(.100, .104, .165), ring(.084, .088, .16)], PLATE, only("calf" + side), **plate)
    for z, r, h in ((.425, 1.0, .020), (.168, .92, .022)):
        rings([ring(.098 * r, .102 * r, z - h), ring(.123 * r, .127 * r, z - h), ring(.123 * r, .127 * r, z + h), ring(.098 * r, .102 * r, z + h)], BRASS, only("calf" + side), closed=True, **brass)
    for sx in (-1, 1):
        tube([c + V((sx * .050, .098, .20)), c + V((sx * .064, .092, .29)), c + V((sx * .050, .104, .405))], (.011, .011, .011), BRASS * .95, only("calf" + side), n=5, bevel=0)
    # Knee guard: a six-sided brass frame round a dark plate.
    hexa = lambda r, y: [c + V((cos(a) * r * .92, y, .505 + sin(a) * r)) for a in [pi / 6 + k * pi / 3 for k in range(6)]]
    hull(hexa(.104, .040) + hexa(.096, .098), BRASS, only("calf" + side), **brass)
    hull(hexa(.070, .090) + hexa(.056, .108) + [c + V((0, .124, .505))], PLATE_LIT, only("calf" + side), **{**plate, "bevel": .004})
    fx = x(.128)
    hull([V((fx + sx * w, y, z)) for y, w, z in ((-.150, .056, .03), (-.150, .064, .12), (-.06, .080, .175), (.03, .080, .145), (.10, .086, .100), (.170, .072, .062), (.180, .062, .03), (.07, .092, .03)) for sx in (-1, 1)], BELT * 1.15, foot, bevel=.010, tone=(.68, 1.08))
    outline = [(-.165, .040), (-.150, .070), (-.05, .088), (.07, .100), (.165, .082), (.195, .044)]
    rings([[V((px, py, z)) for px, py in [(fx + w, y) for y, w in outline] + [(fx - w, y) for y, w in outline[::-1]]] for z in (0., .038)], BELT * .75, foot, bevel=.006)
    tube([V((fx - .078, .045, .115)), V((fx - .040, .070, .150)), V((fx, .080, .160)), V((fx + .040, .070, .150)), V((fx + .078, .045, .115))], (.014,) * 5, BRASS, foot, n=5, bevel=0)
sides(one_leg)
hull([V((sx * w, -.032 + sy * d, z)) for z, w, d in ((.98, .165, .130), (.82, .150, .125), (.70, .060, .075)) for sx in (-1, 1) for sy in (-1, 1)], FLESH * .85,
     lambda p: mix({"pelvis": .5, "thigh_r": .25, "thigh_l": .25}, {"pelvis": 1}, ramp(p.z, .70, .86)), bevel=.012)

# ---- trunk --------------------------------------------------------------------------------------------------------------
rings([oval((0, cy, z), rx, ry, 12, .13, rough=.02) for z, rx, ry, cy in ((.93, .182, .142, -.030), (1.00, .186, .146, -.026), (1.08, .196, .152, -.022), (1.17, .218, .164, -.026), (1.27, .232, .168, -.036), (1.36, .196, .142, -.044), (1.42, .110, .105, -.040))],
      PLATE * .85, torso, **plate)
# Belly plates: three rows of crossed bands.
for k, (z, w, y) in enumerate(((1.045, .150, .128), (1.095, .162, .134), (1.145, .176, .140))):
    for s in (-1, 1):
        hull([V((s * a * w, y - abs(a) ** 2 * .075 + d, z + dz + s * 0 + a * .030)) for a in (0, .5, 1.) for d in (0, .016) for dz in (-.020, .020)], PLATE * (1.05 if k % 2 else .92), torso, **{**plate, "bevel": .004})
# Breastplate: two halves meeting on a raised keel, and the shield-shaped plate on the back.
for s in (-1, 1):
    hull([V(p) for p in ((0, .168, 1.165), (0, .172, 1.27), (0, .142, 1.375), (s * .10, .150, 1.150), (s * .205, .070, 1.185), (s * .222, .058, 1.28), (s * .165, .092, 1.375), (s * .11, .160, 1.27), (0, .10, 1.20), (s * .19, .02, 1.22), (s * .12, .03, 1.37), (0, .06, 1.37))], PLATE_LIT, torso, **{**plate, "bevel": .009})
hull([V((x, y, z)) for x, y, z in ((0, -.224, 1.10), (-.085, -.212, 1.19), (.085, -.212, 1.19), (-.100, -.206, 1.31), (.100, -.206, 1.31), (0, -.232, 1.24), (0, -.200, 1.36), (-.06, -.17, 1.2), (.06, -.17, 1.2), (0, -.16, 1.3))], PLATE_LIT, torso, **plate)
for s in (-1, 1):
    hull([V((s * x, y, z)) for x, y, z in ((.05, -.200, 1.10), (.19, -.140, 1.14), (.205, -.128, 1.10), (.05, -.196, 1.055), (.05, -.16, 1.08), (.18, -.10, 1.12))], PLATE, torso, **{**plate, "bevel": .005})
band((0, -.028, .985), (0, 0, 1), .170, .204, .036, BELT, torso, 14, 0, .80, bevel=.006, tone=(.7, 1.1))
band((0, .136, .985), (0, 1, 0), 0., .066, .014, BRASS, only("pelvis"), 10, **brass)
band((0, .150, .985), (0, 1, 0), .034, .050, .010, BRASS * .7, only("pelvis"), 10, bevel=.002)
stud((0, .150, .985), (0, 1, 0), .034, STUD, only("pelvis"), high=.5)
# Hip plates, two a side, hung from the belt.
def tasset(s):
    side = tag(V((s, 0, 0)))
    hang = lambda p: mix({"pelvis": .45, "thigh" + side: .55}, {"pelvis": 1}, ramp(p.z, .80, .93))
    for a0, a1, low, k in ((24, 74, .730, 1.05), (80, 132, .745, .92)):
        grid = []
        for z, r in ((.960, 1.04), (.86, 1.30), (low, 1.46)):
            row = []
            for q in range(4):
                a = radians(a0 + (a1 - a0) * q / 3)
                n = V((s * sin(a), cos(a), .25)).normalized()
                row.append((V((s * sin(a) * .190 * r, -.03 + cos(a) * .156 * r, z - .018 * (q in (0, 3)) * (z == low))), n))
            grid.append(row)
        sheet(grid, PLATE * k, hang, .020, False, bevel=.005, tone=(.66, 1.10), edge=.16)
sides(tasset)
# Loincloth, front and back, burnt through in places.
for out, y, low, holes in ((1, .128, .40, ((5, 3), (4, 1), (6, 3))), (-1, -.150, .41, ((5, 1), (3, 3)))):
    grid, n = [], 7
    drop = [torn(k, .10) + .03 * abs(k - 3) for k in range(n)]
    for i in range(9):
        v, row = i / 8, []
        for k in range(n):
            u = k / (n - 1) * 2 - 1
            row.append((V((u * (.082 + .030 * v), y + out * (.012 + .040 * v + .010 * sin(u * 7 + v * 3)), .945 - v * (.945 - low) + drop[k] * v ** 4)), V((u * .2, out, 0)).normalized()))
        grid.append(row)
    sheet(grid, lambda p: CLOTH * (1. + .30 * noise.noise(V((p.x * 12, 0, p.z * 3))) - .22 * max(0, min(1, ramp(.75 - p.z, 0, .3)))), tails, .011, False, holes=holes, tone=(.72, 1.05))

# ---- arms ---------------------------------------------------------------------------------------------------------------
def one_arm(s):
    side = "_r" if s > 0 else "_l"
    Z = 1.304
    up, fore = only("upperarm" + side), only("lowerarm" + side)
    rings([oval((s * x, -.060, Z), r, r * k, 9, .2, "x", rough=.04) for x, r, k in ((.17, .096, 1.15), (.24, .112, 1.12), (.32, .106, 1.05), (.40, .098, 1.), (.46, .084, 1.), (.52, .078, 1.))][::s], FLESH, arm, bevel=.010, tone=(.70, 1.10))
    # Gauntlet: a flared cylinder with brass at both ends.
    rings([oval((s * x, -.060, Z), r, r, 9, .2, "x") for x, r in ((.482, .080), (.486, .112), (.56, .108), (.655, .094), (.660, .070))][::s], PLATE, fore, **plate)
    for x, r, h in ((.492, .128, .021), (.650, .110, .017)):
        band((s * x, -.060, Z), (1, 0, 0), r * .78, r, h, BRASS, fore, 9, .2, **brass)
    hull([V((s * x, -.060 + y, Z + z)) for x, y, z in ((.50, -.05, .100), (.50, .05, .100), (.64, -.04, .092), (.64, .04, .092), (.53, 0, .132), (.61, 0, .118))], PLATE_LIT, fore, **{**plate, "bevel": .005})
    hull([V((s * x, y, z)) for x, y0, y1, z0, z1 in ((.655, -.125, .002, 1.250, 1.352), (.720, -.146, .024, 1.246, 1.360), (.790, -.142, .026, 1.256, 1.344)) for y in (y0, y1) for z in (z0, z1)], FLESH * 1.05, arm, bevel=.014)
    hull([V((s * x, y, z)) for x, y, z in ((.665, -.10, 1.350), (.665, -.02, 1.350), (.775, -.125, 1.340), (.775, .005, 1.340), (.70, -.06, 1.385), (.76, -.06, 1.372), (.665, -.10, 1.33), (.775, .005, 1.32))], PLATE, only("hand" + side), **{**plate, "bevel": .004})
    fingers(s, FLESH * 1.12, 2.1, 1.9)
    # Shoulder: two lobed shells over the top of the arm. In the rest pose the arm is straight out, so "down" is along X.
    lie = lambda p: mix({"spine_03": .35, "clavicle" + side: .65}, {"upperarm" + side: .82, "clavicle" + side: .18}, ramp(abs(p.x), .15, .29))
    def shell(profile, tint, spread, steps, thick, lobes, weight, **kw):
        grid = []
        for x, r in profile:
            row = []
            for q in range(steps + 1):
                a = radians(90 - spread + 2 * spread * q / steps)
                rr = r * (1 + (lobes if q % 2 else 0)) * 1.05 + .035 * max(0, sin(a))
                n = V((s * .35, cos(a), sin(a))).normalized()
                row.append((V((s * x, -.060 + cos(a) * rr * 1.06, Z - .012 + sin(a) * rr)), n))
            grid.append(row)
        sheet(grid, tint, weight, thick, False, **kw)
    shell(((.300, .150), (.360, .176), (.425, .186)), PLATE * .92, 104, 10, .022, .035, up, bevel=.004, tone=(.66, 1.1), edge=.16)
    shell(((.405, .184), (.440, .196)), BRASS, 106, 10, .030, .035, up, **brass)
    shell(((.130, .112), (.170, .176), (.240, .214), (.315, .222)), PLATE_LIT, 100, 10, .026, .045, lie, bevel=.005, tone=(.66, 1.1), edge=.18)
    shell(((.300, .218), (.342, .232)), BRASS, 103, 10, .036, .045, lie, **brass)
    shell(((.112, .138), (.146, .186)), BRASS, 96, 10, .034, .0, lie, **brass)
    # The boss that pins the shoulder to the chest.
    band((s * .182, .172, 1.290), (s * .35, 1, -.1), 0., .044, .020, BRASS, only("clavicle" + side), 8, **brass)
    stud((s * .188, .190, 1.289), (s * .35, 1, -.1), .028, STUD, only("clavicle" + side))
sides(one_arm)

# ---- head ----------------------------------------------------------------------------------------------------------------
band((0, -.036, 1.408), (0, .10, 1), .098, .150, .030, PLATE * .9, cowl, 12, 0, .92, **plate)
band((0, -.030, 1.382), (0, .10, 1), .110, .168, .018, BRASS, only("spine_03"), 12, 0, .92, **brass)
half = [(0, 1.722), (.050, 1.704), (.092, 1.655), (.112, 1.585), (.108, 1.510), (.082, 1.452), (.040, 1.426), (0, 1.420)]
face = half + [(-x, z) for x, z in half[-2:0:-1]]
helm = lambda y, scale, lift=0., lean=0.: [V((x * scale, y + (z - 1.56) * lean, 1.56 + (z - 1.56) * scale + lift)) for x, z in face]
rings([helm(-.150, .52, .0), helm(-.112, .86, .0), helm(-.030, 1.02, .0), helm(.052, 1.02, .0, -.05), helm(.088, .98, .0, -.05), helm(.088, .84, .0, -.05), helm(.040, .78)], PLATE * .82, only("Head"), **{**plate, "bevel": .006})
tube([(0, .085, 1.712), (0, .020, 1.740), (0, -.070, 1.728), (0, -.150, 1.640), (0, -.165, 1.560)], (.010, .020, .022, .018, .010), PLATE, only("Head"), n=5, bevel=0)
for s in (-1, 1):
    stud((s * .112, .010, 1.560), (s, 0, 0), .036, PLATE_LIT, only("Head"), high=.4)
    tube([(s * .098, .078, 1.50), (s * .070, .100, 1.445), (0, .112, 1.420)], (.018, .020, .020), PLATE, only("Head"), n=5, bevel=0)
mask = Mask((0, .062, 1.568), .088, .122, .056, .20, .0)
mask.build(MASK, count=16, levels=(0., .45, .80, 1.), smooth=False, tone=(.84, 1.02), jitter=.02)
for s in (-1, 1):
    slit = lambda r, h: [(s * .036 + cos(a) * r, 1.568 + sin(a) * h) for a in [2 * pi * k / 10 for k in range(10)]]
    mask.decal(slit(.0125, .0290), MASK * .6, .0016)
    mask.decal(slit(.0088, .0245), DARK * .6, .0030)
mask.crack([(.030, 1.676), (.022, 1.650), (.031, 1.628), (.012, 1.600), (.004, 1.580)], DARK * 1.6, .0020, taper=True)
mask.crack([(-.046, 1.545), (-.034, 1.520), (-.040, 1.500), (-.026, 1.478)], DARK * 1.8, .0018, taper=True)

# ---- the maul --------------------------------------------------------------------------------------------------------------
# The sheet's hammer is 660 px long; the head is at the far end of the shaft (+Y), the pommel behind the hand.
AT = V((.742, 0, 1.285))
def block(x, y, z, tint, **kw):
    return hull([AT + V((a, b, c)) for a in x for b in y for c in z], tint, None, into=WEAPON, **kw)
Y0, Y1, W, H = .505, .880, .222, .172
# Three slabs of stone, split and strapped back together.
for (y0, y1), k in (((Y0, .628), 1.), ((.631, .749), .95), ((.752, Y1), 1.04)):
    w, h = W - random.uniform(0, .008), H - random.uniform(0, .008)
    block((-w, w), (y0, y1), (-h, h), STONE * k, bevel=.015, tone=(.70, 1.08), edge=.12, jitter=.05)
for y0, y1 in ((.522, .582), (.806, .864)):
    # Iron straps right round the head.
    loop = lambda g, y: [AT + V((x * (W + g), y, z * (H + g))) for x, z in ((-1, -.84), (-.88, -1), (.88, -1), (1, -.84), (1, .84), (.88, 1), (-.88, 1), (-1, .84))]
    rings([loop(-.02, y0), loop(.014, y0), loop(.014, y1), loop(-.02, y1)], IRON, None, into=WEAPON, closed=True, bevel=.005, tone=(.68, 1.1), edge=.16)
    for face_ in (-1, 1):
        for x in (-.12, .12):
            stud(AT + V((x, (y0 + y1) / 2, face_ * (H + .014))), (0, 0, face_), .019, STUD, None, into=WEAPON)
        for z in (-.09, .09):
            stud(AT + V((face_ * (W + .014), (y0 + y1) / 2, z)), (face_, 0, 0), .019, STUD, None, into=WEAPON)
for face_ in (-1, 1):
    # A cross strap along both broad faces.
    block((-.036, .036), (.51, .875), (face_ * (H - .01), face_ * (H + .020)), IRON * .92, bevel=.005, tone=(.68, 1.1), edge=.16)
    for y in (.552, .625, .690, .760, .835):
        stud(AT + V((0, y, face_ * (H + .020))), (0, 0, face_), .017, STUD, None, into=WEAPON)
def spool(y0, y1, r0, r1, tint, n=8, **kw):
    hull([AT + V((cos(a) * r, y, sin(a) * r)) for y, r in ((y0, r0), (y1, r1)) for a in [2 * pi * j / n + pi / 8 for j in range(n)]], tint, None, into=WEAPON, **kw)
spool(.470, .515, .072, .092, IRON, bevel=.004)
spool(.395, .478, .060, .072, BRASS, **brass)
for a in [2 * pi * j / 8 for j in range(8)]:
    stud(AT + V((cos(a) * .064, .438, sin(a) * .064)), (cos(a), 0, sin(a)), .013, STUD, None, into=WEAPON)
for k in range(16):
    y = -.420 + k * .0515
    spool(y, y + .053, .0255 if k % 2 else .0285, .0285 if k % 2 else .0255, GRIP * (1. if k % 2 else .84), bevel=.002)
spool(-.018 + .20, .030 + .20, .036, .036, BRASS, **brass)
spool(-.500, -.415, .040, .046, BRASS, **brass)
spool(-.512, -.498, .024, .040, STUD, bevel=.002)

body, maul = finish(ROOT, "Bulwark", rig, "BulwarkBody", "Maul")
if PREVIEW:
    view = Preview(rig, (body, maul))
    maul.hide_render = True
    view.lower_arms(66)
    for name, yaw in (("a_front", 0), ("b_side", 90), ("c_back", 180)):
        view.shot(name, yaw)
    maul.hide_render = False
    for name, clip, frame, yaw in (("d_idle", "Idle", 10, 25), ("e_sweep", "Sweep_Windup", 24, 25), ("f_slam", "Slam_Windup", 14, 40), ("g_land", "Slam_Land", 4, 40), ("h_charge", "Charge", 4, 50)):
        view.pose(clip, frame)
        view.shot(name, yaw, (0, .1, .9), 2.7, .15)
    body.hide_render = True
    view.weapon("l_maul", (.742, .19, 1.285), 1.6)
