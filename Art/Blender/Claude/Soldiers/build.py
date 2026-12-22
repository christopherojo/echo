"""Claude's soldiers for the War Front and the sentry of Saltcoast, on the game's humanoid skeleton.

Shaped from docs/gameplay/49-war-echoes.png and docs/gameplay/opening/escape-08.png (the ghosts) and escape-10.png (the
sentry). Blender 4.2, background:
  blender -b --python-exit-code 1 -P build.py -- FrontGold|FrontTide|Sentry [preview <folder>]
Each writes <Name>.fbx (body, plus "Spear" in the right hand) and <Name>.blend. FrontGold also writes
Soldier_Animations.fbx, the clips all three share:
  Ready   1.2 s  the ghosts' warning: spear heaved up, swung level, a coil back onto the rear leg, then the first push
  Charge  loop   spear levelled at a dead run (the legs are the guard's sprint)
  Watch   loop   the sentry at ease       Notice  1.2 s  he starts, leans in and points; hold the last frame
Ghosts are painted in greys: the game's memory material gives them their colour. Gold carries a round shield and a brush
crest, Tide a kite shield and a crest from ear to ear, so they differ without the colour.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from toonkit import *

ROOT = Path(__file__).resolve().parent
WHO = next(a for a in sys.argv if a in ("FrontGold", "FrontTide", "Sentry"))
GHOST, TIDE = WHO != "Sentry", WHO == "FrontTide"
rig = start("SD", "f0c060", {"FrontGold": 8, "FrontTide": 9, "Sentry": 10}[WHO], "EchoGuard/EchoGuard_Animations.fbx")

# Three bones for the cape and one for the shield, so clips can stream and carry them.
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
CAPE = [V((0, -.150, 1.340)), V((0, -.175, 1.070)), V((0, -.195, .800)), V((0, -.205, .520))]
SHIELD = V((-.460, -.060, 1.285))
for i in range(3):
    b = rig.data.edit_bones.new(f"cape_0{i + 1}")
    b.head, b.tail, b.parent = CAPE[i], CAPE[i + 1], rig.data.edit_bones[f"cape_0{i}" if i else "spine_03"]
b = rig.data.edit_bones.new("shield")
b.head, b.tail, b.parent = SHIELD, SHIELD + V((0, .1, 0)), rig.data.edit_bones["lowerarm_l"]
bpy.ops.object.mode_set(mode="OBJECT")
know(rig)

grey = lambda k: V((k, k, k))
if GHOST:
    PLATE, EDGE, CLOTH, LINEN, LEATHER, DARK, STEEL, SHAFT, HAND, BOOT = (grey(k) for k in (.80, 1., .50, .62, .42, .06, .95, .55, .60, .46))
else:
    PLATE, EDGE, CLOTH, LINEN, LEATHER, DARK, STEEL, SHAFT, HAND, BOOT = (lin(h) for h in ("44659f", "d8a94a", "3d5b92", "e9dfcb", "7a5238", "2a2026", "a3a9b4", "8a6246", "e2ab84", "5d4434"))
weave = lambda c, k=1.: (lambda p: c * (k * (.94 + .30 * noise.noise(V((p.x * 9, p.y * 6, p.z * 4))))))
at_hips = only("pelvis")
def cloak_bones(p):
    w = mix({"spine_03": 1}, {"cape_01": 1}, ramp(1.36 - p.z, 0, .08))
    w = mix(w, {"cape_02": 1}, ramp(1.13 - p.z, 0, .12))
    return mix(w, {"cape_03": 1}, ramp(.86 - p.z, 0, .12))

# ---- legs -------------------------------------------------------------------------------------------------------------
def one_leg(s):
    x = lambda v: s * v
    rings([oval((x(cx), cy, z), rx, ry, 9, spin, rough=.03) for z, cx, cy, rx, ry, spin in (
        (.95, .058, -.036, .084, .096, 0), (.84, .088, -.036, .094, .104, .2), (.70, .100, -.034, .086, .092, 0), (.58, .102, -.030, .074, .080, .2),
        (.50, .102, -.028, .070, .076, 0), (.40, .102, -.044, .062, .068, .2), (.28, .102, -.058, .054, .060, 0), (.16, .102, -.070, .046, .050, .2))], CLOTH if GHOST else lin("4c4038"), leg, bevel=.005, tone=(.72, 1.06))
    if GHOST:
        # Greaves: a ridged plate over the shin, a cup over the knee, straps behind.
        for z0, z1, r0, r1, front in ((.465, .150, .074, .052, .040),):
            hull([V((x(.102) + dx * r, -.045 - .03 * ramp(.47 - z, 0, .33) + dy, z)) for z, r in ((z0, r0), (z0 - .16, .070), (z1, r1)) for dx, dy in ((-1, .000), (-.72, .052), (0, .052 + front), (.72, .052), (1, .000))], PLATE, leg, bevel=.005, edge=.16)
        hull([V((x(.102) + dx, y, z)) for dx, y, z in ((-.066, .034, .560), (.066, .034, .560), (-.074, .036, .490), (.074, .036, .490), (-.045, .034, .435), (.045, .034, .435), (0, .100, .520), (0, .086, .455), (0, .076, .575))], PLATE * 1.06, leg, bevel=.006, edge=.18)
        for z in (.385, .235):
            band((x(.102), -.054, z), (0, 0, 1), .046, .066, .013, LEATHER, leg, 9, .2, bevel=.002)
    else:
        rings([oval((x(.102), -.050 - .02 * ramp(.42 - z, 0, .3), z), r, r * 1.06, 9, .2) for z, r in ((.440, .070), (.452, .084), (.415, .082), (.30, .069), (.17, .062))], BOOT, leg, bevel=.005, tone=(.7, 1.05))
        band((x(.102), -.054, .392), (0, 0, 1), .062, .088, .014, LEATHER * .8, leg, 9, .2, bevel=.003)
    fx = x(.105)
    rings([oval((fx, -.072, z), rx, ry, 8, .39) for z, rx, ry in ((.18, .050, .054), (.11, .050, .058), (.05, .054, .066))], BOOT, foot, bevel=.005)
    hull([V((fx + sx * w, y, z)) for y, w, z in ((-.142, .034, .0), (-.135, .040, .085), (-.05, .050, .125), (.03, .050, .098), (.09, .056, .070), (.165, .050, .050), (.190, .034, .018), (.185, .036, .0), (.08, .060, .0), (.08, .060, .035), (-.06, .048, .0)) for sx in (-1, 1)],
         BOOT * 1.05, foot, bevel=.007, tone=(.7, 1.08))
sides(one_leg)
hull([V((sx * w, -.032 + sy * d, z)) for z, w, d in ((.96, .116, .096), (.80, .100, .094), (.68, .040, .055)) for sx in (-1, 1) for sy in (-1, 1)], (CLOTH if GHOST else lin("4c4038")) * .9,
     lambda p: mix({"pelvis": .5, "thigh_r": .25, "thigh_l": .25}, {"pelvis": 1}, ramp(p.z, .68, .86)), bevel=.010)

# ---- trunk ------------------------------------------------------------------------------------------------------------
rings([oval((0, cy, z), rx, ry, 12, .26, rough=.015) for z, rx, ry, cy in ((.94, .120, .098, -.028), (1.02, .118, .094, -.020), (1.12, .134, .106, -.014), (1.23, .156, .116, -.022), (1.31, .138, .098, -.034), (1.385, .062, .062, -.03))],
      weave(PLATE if not GHOST else PLATE * .86), torso, bevel=.007, tone=(.70, 1.05))
if GHOST:
    # A breastplate in two swells over three belly bands.
    for s in (-1, 1):
        hull([V((s * x, y, z)) for x, y, z in ((.006, .100, 1.300), (.120, .060, 1.300), (.150, .040, 1.220), (.118, .080, 1.158), (.006, .104, 1.150), (.062, .124, 1.225), (.010, .118, 1.215))], PLATE, torso, bevel=.007, edge=.18)
        hull([V((s * x, y, z)) for x, y, z in ((.012, -.150, 1.310), (.125, -.118, 1.300), (.140, -.110, 1.190), (.012, -.142, 1.150), (.060, -.158, 1.240))], PLATE * .94, torso, bevel=.007)
    for k in range(3):
        z, r = 1.128 - k * .046, .131 - .004 * k
        loop = lambda g, dz: [V((cos(a) * (r + g), -.018 + sin(a) * (r * .80 + g), z + dz)) for a in [2 * pi * j / 14 for j in range(14)]]
        rings([loop(-.010, .026), loop(.006, .018), loop(.010, -.018), loop(-.006, -.026)], PLATE * (1.04 if k % 2 else .92), torso, bevel=.002, edge=.18)
else:
    # A padded blue coat: a row of buttons, a pale shirt collar, a baldric and its pouch.
    for k in range(5):
        stud((0, .080 + .014 * (k > 1) + .006 * (k > 2), 1.04 + k * .058), (0, 1, .05), .013, EDGE, torso, high=.5)
    for s in (-1, 1):
        hull([V((s * x, y, z)) for x, y, z in ((.010, .075, 1.372), (.080, .040, 1.395), (.120, .030, 1.330), (.070, .092, 1.290), (.014, .098, 1.330), (.060, .070, 1.390))], LINEN, torso, bevel=.004)
    path = [V((cos(a) * .165, -.022 + sin(a) * .124, 1.185 + cos(a) * .155)) for a in [2 * pi * k / 18 for k in range(18)]]
    rings([[c + V((cos(q) * .010, sin(q) * .010, sin(q + .8) * .024)) * 1. for q in [2 * pi * j / 6 for j in range(6)]] for c in path], LEATHER, torso, closed=True, bevel=0)
band((0, -.024, .985), (0, 0, 1), .10, .138, .026, LEATHER, torso, 14, 0, .84, bevel=.004)
hull([V((dx, .090 + dy, .985 + dz * k)) for dx in (-.030, .030) for dy, k in ((0, 1), (.018, .7)) for dz in (-.034, .034)], EDGE, at_hips, bevel=.004, edge=.2)

def flap(a, top, bottom, wide, tint, lift=.0, tip=.35, r=1.):
    """One hanging strip at a bearing round the belt."""
    out, side, grid = V((cos(a) * .9, sin(a), 0)).normalized(), V((-sin(a), cos(a), 0)), []
    base = V((cos(a) * .126 * r, -.026 + sin(a) * .108 * r, 0))
    lift += .085 * abs(cos(a)) ** 1.5   # out over the hips
    for i in range(5):
        t = i / 4
        w = wide * (1 + .12 * t) * (1 if i < 4 else tip)
        c = base + out * (.022 * t + .012 * sin(t * pi) + lift * t) + V((0, 0, top + (bottom - top) * t))
        grid.append([(c + side * w * u - out * abs(u) * .012, (out + side * u * .5).normalized()) for u in (-.5, 0, .5)])
    sheet(grid, tint, tails, .010, False, tone=(.74, 1.05))
for k in range(11):
    a = 2 * pi * k / 11 + .28
    if GHOST:
        flap(a, .965, .70 + random.uniform(-.02, .02), .074, LEATHER * (1.25 if k % 2 else 1.05))
        stud(V((cos(a) * .168, -.026 + sin(a) * .156, .735)), (cos(a), sin(a), 0), .014, EDGE, tails, high=.4)
    else:
        # The skirts of the coat, with a pale hem.
        flap(a, .970, .655, .092, weave(CLOTH), tip=1.08)
        flap(a, .682, .655, .094, EDGE, tip=1., r=1.17)
if not GHOST:
    hull([V((.150 + dx, -.03 + dy, .900 + dz)) for dx in (0, .055) for dy in (-.055, .055) for dz in (-.060, .050)], LEATHER * 1.15, at_hips, bevel=.010)
    hull([V((.150 + dx, -.03 + dy, .930 + dz)) for dx in (.005, .066) for dy in (-.060, .060) for dz in (-.014, .026)], LEATHER * .9, at_hips, bevel=.008)

# ---- arms -------------------------------------------------------------------------------------------------------------
def one_arm(s):
    z = lambda x: 1.299 - .014 * ramp(x, .159, .352) if x < .352 else 1.285
    rings([oval((s * x, -.061, z(x)), r, r * k, 9, .2, "x", rough=.02) for x, r, k in ((.130, .056, 1.1), (.175, .062, 1.06), (.23, .054, 1.), (.30, .049, 1.), (.352, .050, 1.), (.42, .046, 1.), (.50, .040, 1.), (.565, .034, 1.))][::s], weave(CLOTH if GHOST else CLOTH * 1.05), arm, bevel=.005)
    if GHOST:
        # Three plates down the shoulder, a banded bracer, a buckled strap.
        shoulder = lambda p: mix({"spine_03": .25, "clavicle" + tag(p): .75}, {"upperarm" + tag(p): 1}, ramp(abs(p.x), .13, .20))
        for x0, x1, r, high, k in ((.095, .200, .084, .060, 1.05), (.165, .252, .076, .044, .94), (.220, .300, .066, .034, 1.)):
            hull([V((s * x, -.061 + cos(a) * rr, 1.300 + sin(a) * rr * .95 + h)) for x, rr, h in ((x0, r * .72, high * .25), ((x0 + x1) / 2, r, high * .28), (x1, r * .93, 0)) for a in [pi * j / 6 - .12 + .24 * j / 6 for j in range(7)]], PLATE * k, shoulder, bevel=.005, edge=.18)
        for k in range(4):
            x = .405 + k * .042
            r = .056 - .0035 * k
            rings([oval((s * (x + dx), -.060, 1.285), r + g, r + g, 9, .2, "x") for dx, g in ((-.022, -.008), (-.016, .004), (.014, .006), (.022, -.004))][::s], PLATE * (1.04 if k % 2 else .9), arm, bevel=.002, edge=.18)
    else:
        band((s * .545, -.060, 1.285), (1, 0, 0), .030, .050, .022, LINEN, arm, 9, .2, bevel=.004)
        band((s * .185, -.061, 1.297), (1, 0, 0), .050, .071, .012, EDGE, arm, 9, .2, bevel=.002)
    hull([V((s * x, y, zz)) for x, y0, y1, z0, z1 in ((.570, -.090, -.034, 1.264, 1.310), (.635, -.106, -.022, 1.262, 1.316), (.712, -.102, -.014, 1.266, 1.304)) for y in (y0, y1) for zz in (z0, z1)], HAND, arm, bevel=.008)
    fingers(s, HAND * 1.06, 1.08, 1.05)
sides(one_arm)

# ---- cape -------------------------------------------------------------------------------------------------------------
if GHOST:
    count, rows, grid = 21, 10, []
    drop = [.05 * cos(k * 1.3) - torn(k, .19) for k in range(count)]
    for i in range(rows):
        v, row = i / (rows - 1), []
        for k in range(count):
            u = k / (count - 1) * 2 - 1
            fold = .018 * sin(u * 13 + v * 2) * min(1, v * 2.4)
            row.append((V((u * (.150 + .170 * v) + .010 * sin(v * 6 + u * 4), -.150 - .050 * v + .075 * abs(u) ** 2.2 * (1 - .5 * v) + fold, 1.355 - v * .76 + drop[k] * v ** 3)), V((u * .35, -1, .1)).normalized()))
        grid.append(row)
    sheet(grid, lambda p: weave(LINEN)(p) * (1 - .22 * max(0, min(1, ramp(.9 - p.z, 0, .4)))), cloak_bones, .011, False, holes=((6, 4), (7, 9), (6, 15), (8, 16), (8, 5)), tone=(.72, 1.05))
def roll(centre, rx, ry, thick, tall, tilt, lean, phase, tint):
    loops = []
    for k in range(16):
        a = 2 * pi * k / 16
        fat = 1 + .24 * sin(a * 2 + phase) + random.uniform(-.06, .06)
        c, out = V(centre) + V((cos(a) * rx, sin(a) * ry, sin(a) * tilt + cos(a) * lean)), V((cos(a), sin(a), 0))
        loops.append([c + out * cos(q) * thick * fat + V((0, 0, sin(q) * tall * fat)) for q in [2 * pi * j / 6 + .4 for j in range(6)]])
    rings(loops, tint, cowl, closed=True, bevel=.004, tone=(.68, 1.05), jitter=.05)
if GHOST:
    roll((0, -.032, 1.352), .122, .108, .040, .036, -.040, .016, .4, LINEN * 1.05)
    roll((0, -.030, 1.392), .100, .096, .034, .030, -.026, -.018, 2.1, LINEN * .9)

# ---- head -------------------------------------------------------------------------------------------------------------
head = only("Head")
tube([(0, -.030, 1.36), (0, -.022, 1.46)], (.056, .056), HAND * .85, lambda p: mix({"neck_01": 1}, {"Head": 1}, ramp(p.z, 1.40, 1.47)), n=9, bevel=0)
def shell(profile, tint, n=14, cy=-.004, **kw):
    """Rings round the skull: (height, half width, half depth)."""
    rings([oval((0, cy, z), rx, ry, n, pi / n) for z, rx, ry in profile], tint, head, **{"bevel": .005, "edge": .18, **kw})
if GHOST:
    # A closed helm: a dome, a brow band, cheek guards round a pale face with two dark eyes.
    shell(((1.490, .134, .140), (1.560, .140, .148), (1.625, .128, .138), (1.680, .092, .102), (1.708, .040, .046)), PLATE)
    band((0, -.004, 1.560), (0, 0, 1), .12, .152, .016, EDGE, head, 14, pi / 14, 1.06, bevel=.004)
    hull([V((sx * w, y, z)) for w, y, z in ((.100, -.135, 1.500), (.122, -.080, 1.500), (.080, -.150, 1.395), (.104, -.085, 1.390), (.125, -.100, 1.470)) for sx in (-1, 1)], PLATE * .92, head, bevel=.006)
    for s in (-1, 1):
        hull([V((s * x, y, z)) for x, y, z in ((.134, -.070, 1.548), (.140, .040, 1.548), (.112, .108, 1.545), (.128, -.050, 1.420), (.106, .070, 1.392), (.060, .118, 1.400), (.082, .124, 1.470), (.110, .060, 1.385), (.118, .000, 1.390))], PLATE * 1.02, head, bevel=.006, edge=.2)
    hull([V((sx * w, y, z)) for w, y, z in ((.017, .138, 1.580), (.013, .158, 1.560), (.010, .152, 1.462), (.012, .120, 1.470)) for sx in (-1, 1)], EDGE, head, bevel=.003)
    mask = Mask((0, .066, 1.478), .098, .098, .060, .30, .0)
    mask.build(grey(.90), count=14, levels=(0., .45, .80, 1.), smooth=False, tone=(.86, 1.02), jitter=.02)
    for s in (-1, 1):
        mask.decal([(s * (.045 + dx), 1.500 + dz) for dx, dz in ((-.028, -.006), (-.014, .012), (.012, .017), (.027, .012), (.022, -.012), (.0, -.020), (-.018, -.017))], DARK, .0030)
    mask.crack([(-.030, 1.418), (-.010, 1.413), (.012, 1.414), (.030, 1.419)], DARK, .0030)
    # The crest: a stiff brush of blades, front to back for Gold, ear to ear for Tide.
    for k in range(13):
        a = radians(-52 + k * 13.0) if TIDE else radians(-34 + k * 12.6)
        long = (.105 + .050 * sin(pi * k / 12)) * random.uniform(.92, 1.08)
        d = V((sin(a), -.18, cos(a))) if TIDE else V((0, -sin(a), cos(a)))
        d.normalize()
        across = V((cos(a), 0, -sin(a))) if TIDE else V((0, -cos(a), -sin(a)))
        thin = V((0, 1, 0)) if TIDE else V((1, 0, 0))
        c = V((0, -.004, 1.560)) + V((d.x * .130, d.y * .142, d.z * .138))
        hull([c + d * h + across * w + thin * t for h, wide, t0 in ((-.012, .017, .016), (long * .7, .021, .013), (long, .010, .006)) for w in (-wide, wide) for t in (-t0, t0)], LINEN * (1.35 if k % 2 else 1.1), head, bevel=.003)
else:
    SKIN, HAIR = HAND, lin("4a3128")
    shell(((1.375, .046, .060), (1.405, .078, .088), (1.460, .102, .108), (1.530, .112, .118), (1.600, .108, .116), (1.650, .070, .078)), SKIN, cy=.006, edge=.04, tone=(.86, 1.04), jitter=.015)
    hull([V((sx * w, y, z)) for w, y, z in ((.010, .120, 1.548), (.020, .118, 1.478), (.014, .150, 1.490), (.007, .128, 1.545)) for sx in (-1, 1)], SKIN * 1.05, head, bevel=.004, edge=.05)
    for s in (-1, 1):
        hull([V((s * x, y, z)) for x, y, z in ((.108, .012, 1.540), (.108, -.022, 1.540), (.128, -.020, 1.545), (.126, .006, 1.535), (.110, .006, 1.478), (.116, -.016, 1.482))], SKIN * .96, head, bevel=.004, edge=.04)
        eye = lambda r, y, dz=0.: [V((s * .045 + cos(a) * r, y, 1.530 + dz + sin(a) * r * 1.15)) for a in [2 * pi * k / 8 for k in range(8)]]
        hull(eye(.019, .108) + eye(.017, .117), LINEN * 1.08, head, bevel=0, edge=0, tone=(1, 1), jitter=0)
        hull(eye(.0095, .114) + eye(.0085, .121), DARK, head, bevel=0, tone=(1, 1), jitter=0)
        hull([V((s * x, y, z)) for x, y, z in ((.020, .114, 1.562), (.022, .126, 1.570), (.072, .098, 1.580), (.070, .110, 1.590), (.046, .122, 1.586), (.045, .118, 1.572))], HAIR, head, bevel=0)
        tube([(s * .006, .128, 1.466), (s * .034, .126, 1.462), (s * .062, .108, 1.442)], (.011, .014, .004), HAIR, head, n=6, bevel=0)
    hull([V((sx * w, y, z)) for w, y, z in ((.030, .108, 1.446), (.026, .116, 1.424), (.024, .112, 1.446)) for sx in (-1, 1)], DARK, head, bevel=0)
    # A short beard round the jaw.
    hull([V((sx * w, y, z)) for w, y, z in ((.100, .010, 1.470), (.104, -.010, 1.440), (.074, .080, 1.425), (.060, .100, 1.412), (.040, .102, 1.372), (.062, .030, 1.366), (.034, .070, 1.352)) for sx in (-1, 1)], HAIR * 1.1, head, bevel=.006)
    # A kettle hat with a strap.
    shell(((1.580, .124, .130), (1.640, .122, .128), (1.700, .092, .098), (1.735, .040, .044)), STEEL, cy=-.002)
    rings([oval((0, -.002, z), rx, ry, 16, 0) for z, rx, ry in ((1.584, .120, .126), (1.560, .196, .204), (1.550, .198, .206), (1.572, .118, .124))], STEEL * .94, head, closed=True, bevel=.003, edge=.2)
    band((0, -.002, 1.594), (0, 0, 1), .112, .131, .011, LEATHER, head, 16, 0, 1.04, bevel=.002)
    hull([V((dx, y, z)) for dx in (-.006, .006) for y, z in ((.10, 1.665), (.134, 1.585), (.0, 1.740), (-.10, 1.690), (.04, 1.735), (-.134, 1.590))], STEEL * 1.1, head, bevel=.002)

# ---- shield -----------------------------------------------------------------------------------------------------------
if GHOST:
    on, C = only("shield"), SHIELD + V((0, .07, 0))
    if TIDE:
        # A long kite: a ridge down the middle, a rim, a wave across it.
        outline = [(0, .400), (.150, .375), (.235, .270), (.245, .100), (.190, -.140), (.095, -.360), (0, -.520), (-.095, -.360), (-.190, -.140), (-.245, .100), (-.235, .270), (-.150, .375)]
        bulge = lambda x, z: .055 * (1 - min(1, abs(x) / .25) ** 1.6)
    else:
        outline = [(cos(2 * pi * k / 16) * .325, sin(2 * pi * k / 16) * .325) for k in range(16)]
        bulge = lambda x, z: .075 * (1 - min(1, math.hypot(x, z) / .325) ** 2)
    ring_ = lambda q, lift: [C + V((x * q, bulge(x * q, z * q) + lift, z * q)) for x, z in outline]
    rings([ring_(.96, -.030), ring_(.96, .0), ring_(.62, .0), ring_(.28, .0), ring_(.04, .0)], PLATE * .88, on, bevel=0, smooth=not TIDE, tone=(.74, 1.04))
    rings([ring_(.93, -.034), ring_(1.04, -.026), ring_(1.04, .010), ring_(.93, .016)], EDGE, on, closed=True, bevel=.002)
    if TIDE:
        for dz in (.13, .0, -.13):
            for s in (-1, 1):
                tube([C + V((s * x, bulge(x, 0) + .010, .02 + dz + z)) for x, z in ((.008, .0), (.055, .034), (.105, .010), (.160, .040))], (.010, .016, .014, .003), EDGE, on, n=5, bevel=0)
    else:
        rings([[C + V((cos(a) * r, .070 + h, sin(a) * r)) for a in [2 * pi * k / 10 for k in range(10)]] for r, h in ((.075, -.01), (.066, .022), (.030, .040))], EDGE, on, bevel=.003)
        for k in range(8):
            a = 2 * pi * k / 8 + .2
            stud(C + V((cos(a) * .245, bulge(.245, 0) + .004, sin(a) * .245)), (0, 1, 0), .018, EDGE, on, high=.5)

# ---- spear, along +Y through the right hand ---------------------------------------------------------------------------------
G = V((.650, -.040, 1.268))
spool = lambda y0, y1, r0, r1, tint, n=8, **kw: hull([G + V((cos(a) * r, y, sin(a) * r)) for y, r in ((y0, r0), (y1, r1)) for a in [2 * pi * j / n for j in range(n)]], tint, None, into=WEAPON, **{"bevel": 0, **kw})
spool(-.92, 1.02, .0165, .0160, SHAFT)
spool(-1.03, -.92, .004, .021, STEEL * .8)
for y in (-.10, .30):
    spool(y - .07, y + .07, .0200, .0200, LEATHER, bevel=.002)
spool(.98, 1.09, .026, .020, EDGE, bevel=.003)
hull([G + V(p) for p in ((0, 1.05, .016), (0, 1.05, -.016), (.020, 1.06, 0), (-.020, 1.06, 0), (.058, 1.17, 0), (-.058, 1.17, 0), (0, 1.17, .017), (0, 1.17, -.017), (.034, 1.32, 0), (-.034, 1.32, 0), (0, 1.32, .011), (0, 1.32, -.011), (0, 1.47, 0))], STEEL, None, into=WEAPON, bevel=.002, edge=.12)
if GHOST:
    # A rag knotted under the blade.
    for s, long in ((1, .20), (-1, .15)):
        ribbon([G + V((s * .012, .985, -.012)), G + V((s * .030, .93, -.07)), G + V((s * .040, .90, -long))], (.020, .045, .058), .006, LINEN, None, ragged=.03, into=WEAPON)

# ---- posing ---------------------------------------------------------------------------------------------------------------
REST = {b.name: b.matrix_local.copy() for b in rig.data.bones}
PARENT = {b.name: b.parent.name if b.parent else None for b in rig.data.bones}
ORDER = [b.name for b in rig.data.bones]
move = lambda v: Matrix.Translation(V(v))
turn = lambda c, deg, axis: move(c) @ Matrix.Rotation(radians(deg), 4, axis) @ move(-V(c))
LEGS = ("pelvis", "thigh_l", "calf_l", "foot_l", "ball_l", "thigh_r", "calf_r", "foot_r", "ball_r")
BASE = dict(x=0., y=0., z=0., yaw=0., tilt=0.,                                # hips
            lean=0., twist=0., side=0., look=0., nod=0., shrug=0.,             # spine: lean forward, twist brings the left shoulder on
            grip=(.300, .130, 1.020), aim=(.02, .04, 1.), palm=(-.35, .93, 0.),  # right hand: where, along the shaft, knuckles
            hold=0., along=.36, under=(.55, 0., -.83),                         # left hand on the shaft, how far on, knuckles
            free=(-.250, .075, .930), knuckles=(.62, .42, -.66), thumb=(.45, .55, .70), point=0., curl=60.,
            left=(0., 0., 0., 8., 0.), right=(0., 0., 0., -8., 0.),            # each foot: x, y, z, yaw out, heel up
            cape=6., flow=0., wave=0., guard=(-.80, .56, .12))

def two_bone(d, a_, b_, start_, goal, pole):
    """Swings a limb's two bones so its end lands on goal, bending toward pole. Returns where the end really got to."""
    h, k, s = HEAD[a_], HEAD[b_], HEAD[{"upperarm": "hand", "thigh": "foot"}[a_[:-2]] + a_[-2:]]
    la, lb = (k - h).length, (s - k).length
    reach = goal - start_
    gap = max(abs(la - lb) * 1.02, min(reach.length, (la + lb) * .998))
    e = reach.normalized()
    pole = (V(pole) - e * V(pole).dot(e)).normalized()
    along = (la * la - lb * lb + gap * gap) / (2 * gap)
    mid = start_ + e * along + pole * math.sqrt(max(0, la * la - along * along))
    end = start_ + e * gap
    swing = lambda f, t, at0, at1: move(at1) @ f.normalized().rotation_difference(t.normalized()).to_matrix().to_4x4() @ move(-at0)
    d[a_], d[b_] = swing(k - h, mid - start_, h, start_), swing(s - k, end - mid, k, mid)
    return end

def hand_turn(s, shaft, knuckles):
    """The hand's turn when its fist is round a line: shaft along it, knuckles away from the wrist."""
    y = V(shaft).normalized()
    f = V(knuckles)
    f = (f - y * f.dot(y)).normalized()
    x = f * s
    return Matrix((x, y, x.cross(y))).transposed()

def solve(p, legs=None):
    d = {"root": Matrix()}
    hips = legs["pelvis"] if legs else Matrix()
    d["pelvis"] = move((p["x"], p["y"], p["z"])) @ hips @ turn(HEAD["pelvis"], p["yaw"], "Z") @ turn(HEAD["pelvis"], -p["tilt"], "X")
    spine = Matrix() if not legs else move(d["pelvis"] @ HEAD["spine_01"] - HEAD["spine_01"])
    up = spine if legs else d["pelvis"]
    for b in ("spine_01", "spine_02", "spine_03"):
        up = up @ turn(HEAD[b], -p["twist"] / 3, "Z") @ turn(HEAD[b], -p["lean"] / 3, "X") @ turn(HEAD[b], p["side"] / 3, "Y")
        d[b] = up
    for b, share in (("neck_01", .4), ("Head", .5)):
        up = up @ turn(HEAD[b], (p["lean"] * .85 + p["nod"]) * share, "X") @ turn(HEAD[b], (p["twist"] + p["look"]) * share, "Z")
        d[b] = up
    # Hands: the right leads the spear; the left takes the shaft or hangs free.
    aim = V(p["aim"]).normalized()
    grip = V(p["grip"])
    hold = p["hold"]
    turns = {"_r": hand_turn(1, aim, p["palm"])}
    held, loose = hand_turn(-1, aim, p["under"]).to_quaternion(), hand_turn(-1, p["thumb"], p["knuckles"]).to_quaternion()
    turns["_l"] = loose.slerp(held, hold).to_matrix()
    points = {"_r": grip, "_l": V(p["free"]).lerp(grip + aim * p["along"], hold)}
    for s, side in ((1, "_r"), (-1, "_l")):
        d["clavicle" + side] = d["spine_03"] @ turn(HEAD["clavicle" + side], -s * p["shrug"], "Y")
        t, fist = turns[side], V((s * G.x, G.y, G.z))
        wrist = points[side] + t @ (HEAD["hand" + side] - fist)
        shoulder = d["clavicle" + side] @ HEAD["upperarm" + side]
        end = two_bone(d, "upperarm" + side, "lowerarm" + side, shoulder, wrist, (.5, -.9, -.5) if s > 0 else (-.75, -.15, -1.))
        d["hand" + side] = move(end) @ t.to_4x4() @ move(-HEAD["hand" + side])
        for finger in ("index", "middle", "ring", "pinky"):
            up = d["hand" + side]
            for k, bend in ((1, 0.), (2, .95), (3, 1.05)):
                b = f"{finger}_0{k}{side}"
                shut = p["curl"] + (78 - p["curl"]) * (1 if s > 0 else hold)
                if s < 0 and finger != "index":
                    shut += (85 - shut) * p["point"]
                elif s < 0:
                    shut *= 1 - p["point"]
                up = up @ turn(HEAD[b], s * shut * bend, "Y")
                d[b] = up
        up = d["hand" + side]
        for k, bend in ((1, 10.), (2, 28.), (3, 34.)):
            b = f"thumb_0{k}{side}"
            up = up @ turn(HEAD[b], s * bend, "Y")
            d[b] = up
    # The shield rides outside the left forearm, always turned to the enemy.
    n = V(p["guard"]).normalized()
    high = (V((0, .25, 1)) - n * V((0, .25, 1)).dot(n)).normalized()
    middle = d["lowerarm_l"] @ SHIELD
    d["shield"] = move(middle + n * .02) @ Matrix((n.cross(high), n, high)).transposed().to_4x4() @ move(-SHIELD)
    up = d["spine_03"] @ turn(HEAD["cape_01"], p["lean"] * .7, "X")
    for i in range(3):
        b = f"cape_0{i + 1}"
        up = up @ turn(HEAD[b], -p["cape"] * (1., .55, .35)[i] - p["flow"] * (.35, .8, 1.3)[i] * sin(p["wave"] * 2 * pi - i * 1.25), "X") @ turn(HEAD[b], p["flow"] * .45 * sin(p["wave"] * 2 * pi - i * 1.1 + 1), "Z")
        d[b] = up
    if legs:
        for b in LEGS[1:]:
            d[b] = move((p["x"], p["y"], p["z"])) @ legs[b]
        return d
    for s, side, f in ((1, "_r", p["right"]), (-1, "_l", p["left"])):
        x, y, z, yaw, heel = f
        t = Matrix.Rotation(radians(yaw), 4, "Z") @ Matrix.Rotation(radians(-heel), 4, "X")
        ball = HEAD["ball" + side] + V((x, y, z))
        ankle = ball + t.to_3x3() @ (HEAD["foot" + side] - HEAD["ball" + side])
        end = two_bone(d, "thigh" + side, "calf" + side, d["pelvis"] @ HEAD["thigh" + side], ankle, (-sin(radians(yaw)) * 1.0, 1, 0))
        d["foot" + side] = move(end) @ t @ move(-HEAD["foot" + side])
        d["ball" + side] = d["foot" + side] @ turn(HEAD["ball" + side], heel, "X")
    return d

EASE = {"inout": lambda t: t * t * (3 - 2 * t), "in": lambda t: t ** 2.4, "out": lambda t: 1 - (1 - t) ** 3, "line": lambda t: t,
        "spring": lambda t: 1 - math.exp(-5.5 * t) * cos(t * 9.5)}
blend = lambda a, b, t: tuple(x + (y - x) * t for x, y in zip(a, b)) if isinstance(a, tuple) else a + (b - a) * t
def keyed(*keys):
    """keys: (frame, how it arrives, changes); values carry over. Gives the pose at any frame."""
    poses, now = [], dict(BASE)
    for f, how, changes in keys:
        assert set(changes) <= set(BASE), changes
        now = {**now, **changes}
        poses.append((f, how, now))
    def at(f):
        for (f0, _, a), (f1, how, b) in zip(poses, poses[1:]):
            if f <= f1:
                return {k: blend(a[k], b[k], EASE[how]((f - f0) / (f1 - f0))) for k in a}
    return at

def clip(name, frames, pose):
    """Bakes every frame; pose(frame) gives armature-space turns for every bone it moves."""
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = act
    last = {}
    for f in range(frames + 1):
        d = pose(f)
        for name_ in ORDER:
            up = PARENT[name_]
            if name_ not in d:
                d[name_] = d[up] if up else Matrix()
        for name_ in ORDER:
            b, up, r = rig.pose.bones[name_], PARENT[name_], REST[name_]
            local = r.inverted() @ ((d[up].inverted() if up else Matrix()) @ d[name_]) @ r
            q = local.to_quaternion()
            if name_ in last and last[name_].dot(q) < 0:
                q.negate()
            last[name_] = q
            b.rotation_mode = "QUATERNION"
            b.location, b.rotation_quaternion = local.to_translation(), q
            b.keyframe_insert("location", frame=f + 1)
            b.keyframe_insert("rotation_quaternion", frame=f + 1)
    for c in act.fcurves:
        for k in c.keyframe_points:
            k.interpolation = "LINEAR"
    return act

# The guard's sprint gives the legs.
source = next(a for a in bpy.data.actions if a.name.split("|")[-1] == "Sprint_Loop")
rig.animation_data.action = source
SPRINT = []
for f in range(20):
    bpy.context.scene.frame_set(f + 1)
    SPRINT.append({b: rig.pose.bones[b].matrix @ REST[b].inverted() for b in LEGS})
rig.animation_data.action = None
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)
rest(rig)

LEVEL = dict(aim=(-.04, 1., -.03), palm=(-.35, 0., -.94), hold=1.)
STAND = dict(guard=(-.80, .56, .12), free=(-.300, .200, 1.050), knuckles=(.35, .55, -.76), thumb=(.5, .6, .62), curl=70.)
ready = keyed(
    (0, "line", dict(STAND, grip=(.300, .110, .980), cape=5.)),
    # Heaves the spear off the ground, up on his toes.
    (8, "out", dict(grip=(.300, .150, 1.260), z=.035, lean=-7., nod=6., shrug=7., free=(-.310, .160, 1.140), left=(0, 0, 0, 8., 16.), right=(0, 0, 0, -8., 16.), cape=10., flow=5., wave=.4)),
    # Swings it down level into both hands as the left foot stamps forward.
    (18, "in", dict(LEVEL, grip=(.235, -.120, 1.010), z=-.120, y=.020, lean=16., twist=30., nod=0., shrug=0., left=(-.02, .300, 0, 10., 0), right=(.03, -.220, 0, -28., 0.), cape=22., flow=9., wave=1., guard=(-.62, .78, .10))),
    # Coils: everything goes back onto the rear leg, the point barely moving.
    (28, "inout", dict(grip=(.250, -.270, .985), z=-.205, y=-.110, lean=9., twist=40., nod=-4., cape=9., flow=6., wave=1.7)),
    (31, "line", dict(grip=(.250, -.285, .980), z=-.215, y=-.122, wave=1.9)),
    # And goes: hips first, the back leg driving straight.
    (36, "in", dict(grip=(.225, -.060, 1.030), z=-.110, y=.170, lean=30., twist=26., right=(.03, -.250, .02, -14., 42.), left=(-.02, .330, .05, 6., -8.), cape=34., flow=8., wave=2.4)))
def charge(f):
    legs = SPRINT[f % 20]
    hip = legs["pelvis"] @ HEAD["pelvis"] - HEAD["pelvis"]
    beat = 2 * pi * f / 10
    p = dict(BASE, **LEVEL)
    p.update(lean=30. + 2.5 * sin(beat), twist=26. + 5 * sin(beat / 2), nod=-3., z=-.03, cape=38., flow=8., wave=f / 20 * 2, guard=(-.62, .78, .10))
    p["grip"] = (.225, -.060 + hip.y + .018 * sin(beat + .8), 1.020 + hip.z * .7 - .03)
    p["aim"] = (-.04, 1., -.02 + .022 * sin(beat + 1.6))
    return solve(p, legs)
AT_EASE = dict(grip=(.345, .150, 1.080), aim=(.05, .03, 1.), z=-.010, x=.018, side=-2.5, left=(-.03, .02, 0, 22., 0), right=(.02, -.01, 0, -14., 0), look=-6.)
watch = keyed((0, "line", AT_EASE), (24, "inout", dict(z=-.004, lean=-2., shrug=2., look=4.)), (48, "inout", dict(x=-.004, z=-.012, lean=1., shrug=0., side=.5, look=12., nod=-2.)),
              (72, "inout", dict(z=-.004, lean=-2., shrug=2., x=.008, look=4., nod=0.)), (96, "inout", dict(AT_EASE, lean=0., shrug=0., nod=0.)))
notice = keyed(
    (0, "line", AT_EASE),
    # Starts back, the spear jumping in his hand.
    (6, "out", dict(z=.012, y=-.050, x=0., side=0., lean=-13., nod=5., look=0., shrug=9., grip=(.345, .100, 1.150), free=(-.300, .120, 1.120), knuckles=(.1, .7, .3), right=(.02, -.03, 0, -14., 6.))),
    (11, "inout", dict(lean=-9., nod=-3., free=(-.330, .060, 1.300), knuckles=(-.25, .5, .8), thumb=(.95, .2, .1), point=.6)),
    # Leans in over a planted foot and throws his arm out at them.
    (18, "out", dict(z=-.095, y=.085, lean=15., twist=22., nod=2., shrug=4., free=(-.150, .560, 1.330), knuckles=(.02, 1., .02), thumb=(1., 0., .1), point=1., curl=20., left=(-.03, .290, 0, 10., 0), right=(.05, -.150, 0, -32., 0),
                       grip=(.400, .000, 1.050), aim=(.16, -.10, 1.))),
    (36, "spring", dict(z=-.080, y=.070, lean=11.)))
CLIPS = [clip("Ready", 36, lambda f: solve(ready(f))), clip("Charge", 20, charge), clip("Watch", 96, lambda f: solve(watch(f))), clip("Notice", 36, lambda f: solve(notice(f)))]

body, spear = finish(ROOT, WHO, rig, "SoldierBody", "Spear", actions=CLIPS if WHO == "FrontGold" else None)
(ROOT / f"{WHO}.materials.json").unlink()
if WHO == "FrontGold":
    (ROOT / "FrontGold_Animations.fbx").replace(ROOT / "Soldier_Animations.fbx")

if PREVIEW:
    view = Preview(rig, (body, spear), (620, 620))
    spear.hide_render = True
    view.lower_arms(48)
    view.shot("a_front", 0)
    view.shot("b_side", 90)
    view.shot("c_back", 180)
    spear.hide_render = False
    shots = [("Ready", f, 60) for f in (0, 8, 14, 18, 28, 36)] + [("Charge", f, 60) for f in (0, 5, 10)] if GHOST else [("Watch", 0, 25), ("Watch", 48, 25)] + [("Notice", f, 40) for f in (6, 11, 15, 18, 36)]
    for clip_, frame, yaw in shots:
        view.pose(clip_, frame + 1)
        view.shot(f"p_{clip_}_{frame:02d}", yaw, (0, .15, .95), 2.7, .35)
