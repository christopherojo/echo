"""Claude's Raker: the hollow echo of somebody who worked the salt pans, on the game's humanoid skeleton with clips of its own.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
A broad reed hat caked with salt over a cracked white mask, an indigo work coat over a striped shirt, with a blue and white sash (the stripes of
docs/gameplay/saltcoast/05-salt-pans.png), a leather apron, bare wrapped shins, salt crystals that have grown over one shoulder and
down its back, and a salt rake much longer than it is tall. It trails the rake behind it, swings it over its head, and pulls.
Writes Raker.fbx (body, plus "Rake" in the right hand), Raker_Animations.fbx, Raker.materials.json, Raker.blend.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from posekit import *

ROOT = Path(__file__).resolve().parent
rig = start("RR", "c08aff", 31, "EchoGuard/EchoGuard_Animations.fbx")
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
CAPE = [V((0, -.140, 1.330)), V((0, -.175, 1.080)), V((0, -.200, .840)), V((0, -.215, .600))]
for i in range(3):
    b = rig.data.edit_bones.new(f"cape_0{i + 1}")
    b.head, b.tail, b.parent = CAPE[i], CAPE[i + 1], rig.data.edit_bones[f"cape_0{i}" if i else "spine_03"]
bpy.ops.object.mode_set(mode="OBJECT")
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)
attach(rig)

COAT, COAT_DARK, WHITE, BLUE = lin("4d5c96"), lin("35406e"), lin("efe9e0"), lin("3d63b8")
LEATHER, REED, REED_DARK, WRAP = lin("8a5a3c"), lin("d9b877"), lin("a57f48"), lin("d8cbb8")
SALT, SALT_DEEP, MASK, DARK = lin("fbf6ff"), lin("cdbdea"), lin("f5f0ea"), lin("1b1426")
GOLD, WOOD, WOOD_DARK, SKIN = lin("c99f55"), lin("9a7350"), lin("6b4c38"), lin("6d5a78")
trim = dict(bevel=.002, tone=(.70, 1.08), edge=.16)
weave = lambda c, k=1.: (lambda p: c * (k * (.94 + .30 * noise.noise(V((p.x * 9, p.y * 6, p.z * 4))))))
crust = lambda p: SALT.lerp(SALT_DEEP, max(0, min(1, .35 + .9 * noise.noise(p * 11))))
grain = lambda p: WOOD.lerp(WOOD_DARK, max(0, min(1, .4 + noise.noise(V((p.x * 40, p.y * 3, p.z * 40))))))
steps_ = lambda a, b, n: [a + (b - a) * k / n for k in range(n + 1)]
at_hips, head, chest_ = only("pelvis"), only("Head"), only("spine_03")

def crystal(root, way, long, wide, weight, tint=None, **kw):
    """A square crystal of salt with a slanted end."""
    way = V(way).normalized()
    u = way.cross(V((.3, .2, 1)) if abs(way.z) < .8 else V((1, .3, 0))).normalized()
    w = way.cross(u)
    q = random.uniform(0, 1.5)
    u, w = u * cos(q) + w * sin(q), w * cos(q) - u * sin(q)
    hull([root - way * wide * .4 + (u * a + w * b) * wide for a, b in ((1, 1), (1, -1), (-1, 1), (-1, -1))] +
         [root + way * long * k + (u * a + w * b) * wide * .82 for a, b, k in ((1, 1, 1.), (1, -1, .86), (-1, 1, .92), (-1, -1, .78))], tint or crust, weight, **{**dict(bevel=.0025, tone=(.76, 1.04), jitter=.03, edge=.14), **kw})

# ---- legs: rolled trousers, wrapped shins, rope sandals ---------------------------------------------------------------------
def one_leg(s):
    x = lambda v: s * v
    rings([oval((x(cx), cy, z), rx, ry, 9, spin, rough=.04) for z, cx, cy, rx, ry, spin in (
        (.95, .058, -.036, .088, .100, 0), (.84, .088, -.036, .108, .116, .2), (.70, .100, -.034, .108, .112, 0), (.58, .102, -.030, .104, .108, .2), (.50, .102, -.030, .112, .114, 0), (.475, .102, -.032, .094, .098, .2))],
          weave(COAT_DARK), leg, bevel=0, tone=(.70, 1.06))
    band((x(.102), -.031, .487), (0, 0, 1), .092, .118, .018, weave(COAT_DARK, 1.35), leg, 10, .2, bevel=.003)
    rings([oval((x(cx), cy, z), rx, ry, 8, .2) for z, cx, cy, rx, ry in ((.49, .102, -.036, .058, .062), (.36, .103, -.050, .062, .068), (.20, .104, -.068, .046, .050), (.09, .105, -.074, .046, .052))], SKIN, leg, bevel=0)
    for k in range(6):
        z = .415 - k * .052
        t = ramp(.44 - z, 0, .30)
        band((x(.103), -.044 - .026 * t, z), (s * .10 * (1 if k % 2 else -1), .06, 1), .040, .070 - .016 * t, .024, WRAP * random.uniform(.86, 1.05), leg, 9, k * .3, bevel=0, tone=(.72, 1.05))
    fx = x(.105)
    hull([V((fx + sx * w, y, z)) for y, w, z in ((-.142, .034, .012), (-.135, .038, .080), (-.05, .046, .110), (.03, .046, .088), (.10, .052, .058), (.170, .046, .040), (.185, .034, .014)) for sx in (-1, 1)], SKIN * 1.05, foot, bevel=.005, tone=(.7, 1.06))
    hull([V((fx + sx * w, y, z)) for y, w in ((-.155, .034), (-.06, .050), (.10, .058), (.195, .040)) for sx in (-1, 1) for z in (.0, .018)], REED_DARK, foot, bevel=.003)
    for y, h in ((.095, .075), (-.02, .108)):
        tube([(fx - .056, y, .012), (fx - .046, y, h * .8), (fx, y + .01, h), (fx + .046, y, h * .8), (fx + .056, y, .012)], [.009] * 5, REED, foot, n=5, bevel=0)
sides(one_leg)
hull([V((sx * w, -.032 + sy * d, z)) for z, w, d in ((.96, .118, .098), (.80, .104, .098), (.68, .040, .055)) for sx in (-1, 1) for sy in (-1, 1)], COAT_DARK * .9, lambda p: mix({"pelvis": .5, "thigh_r": .25, "thigh_l": .25}, {"pelvis": 1}, ramp(p.z, .68, .86)), bevel=0)

# ---- trunk: a wrapped coat with a skirt to the knee, apron, striped sash --------------------------------------------------------
BELL = ((.98, .130, .108, -.026), (1.06, .130, .106, -.020), (1.15, .146, .116, -.016), (1.24, .160, .122, -.022), (1.32, .142, .104, -.034), (1.385, .066, .066, -.030))
def chest(z, a, out=0.):
    a_, b_ = next((p, q) for p, q in zip(BELL, BELL[1:]) if z <= q[0] or q is BELL[-1])
    t = max(0, min(1, ramp(z, a_[0], b_[0])))
    rx, ry, cy = (a_[k] + (b_[k] - a_[k]) * t for k in (1, 2, 3))
    n = V((cos(a) / rx, sin(a) / ry, .0)).normalized()
    return V((cos(a) * rx, cy + sin(a) * ry, z)) + n * out, n
rings([oval((0, cy, z), rx, ry, 12, .26, rough=.015) for z, rx, ry, cy in BELL], weave(COAT), torso, bevel=0, tone=(.70, 1.05))
# A sailor's striped shirt under the coat, open to the belt.
for k in range(9):
    z = 1.070 + k * .034
    row = [chest(z + h, pi / 2 + t, .010) for h in (0, .034) for t in steps_(-.52, .52, 6)]
    sheet([row[:7], row[7:]], BLUE if k % 2 else WHITE, torso, .006, False, tone=(.76, 1.03))
for s in (-1, 1):
    ribbon([chest(z, pi / 2 + s * (.50 + .10 * sin(k)), .014)[0] for k, z in enumerate((1.375, 1.30, 1.21, 1.12, 1.05))], (.030, .040, .044, .040, .034), .012, weave(COAT_DARK, 1.1), torso, tone=(.74, 1.03))
def flap(a, top, bottom, wide, tint, lift=.0, tip=.8, r=1., ragged=0.):
    out, side, grid = V((cos(a) * .9, sin(a), 0)).normalized(), V((-sin(a), cos(a), 0)), []
    base = V((cos(a) * .130 * r, -.026 + sin(a) * .110 * r, 0))
    lift += .085 * abs(cos(a)) ** 1.5
    for i in range(5):
        t = i / 4
        w = wide * (1 + .30 * t) * (1 if i < 4 else tip)
        c = base + out * (.030 * t + .014 * sin(t * pi) + lift * t) + V((0, 0, top + (bottom - top) * t))
        grid.append([(c + side * w * u - out * abs(u) * .012 - V((0, 0, random.uniform(0, ragged) if i == 4 else 0)), (out + side * u * .5).normalized()) for u in (-.5, 0, .5)])
    sheet(grid, tint, tails, .010, False, tone=(.74, 1.05))
for k in range(10):
    a = 2 * pi * k / 10 + .28
    end = .55 + random.uniform(-.03, .03)
    # Salt has crept up its hem.
    flap(a, .985, end, .098, lambda p, end=end, k=k: (crust(p) if p.z < end + .055 + .03 * sin(p.x * 40 + k) else weave(COAT, 1.10 if k % 2 else .92)(p)), ragged=.05)
flap(pi / 2, .975, .47, .170, weave(LEATHER), .020, .92, 1.10)
for sx in (-1, 1):
    stud((sx * .066, .118, .955), (sx * .3, 1, 0), .012, GOLD, at_hips, high=.5)
for i, (z, r) in enumerate(((1.020, .146), (.992, .150), (.964, .152))):
    band((0, -.024, z), (.04, 0, 1), .10, r, .014, BLUE if i % 2 else WHITE, torso, 14, 0, .86, bevel=.003, tone=(.74, 1.04))
KNOT = V((.092, .092, .990))
hull([KNOT + V((cos(a) * .036, .022 * h + .012 * h, sin(a) * .030)) for a in [2 * pi * k / 7 for k in range(7)] for h in (-1, 1)], BLUE * 1.1, at_hips, bevel=.006)
for dx, lean, end, tint in ((.010, .060, .60, WHITE), (-.014, .020, .68, BLUE)):
    ribbon([KNOT + V((dx, .012, -.01)), KNOT + V((dx + lean * .3, .046, -.12)), V((KNOT.x + dx + lean, KNOT.y + .050, end))], (.028, .052, .060), .008, weave(tint, 1.05), tails, ragged=.04, tone=(.74, 1.05))
# A gourd at its hip.
for z, r in ((.885, .052),):
    rings([oval((-.165, .020, z + h), k, k, 9, .2) for h, k in ((-.055, .022), (-.030, .046), (.005, .050), (.036, .026), (.058, .030), (.078, .014))], REED_DARK, at_hips, bevel=0, tone=(.66, 1.1))
tube([(-.165, .020, .962), (-.150, .030, .985), (-.130, .050, .995)], [.006] * 3, WRAP, at_hips, n=5, bevel=0)

# ---- arms: wide sleeves tied back above the elbow ----------------------------------------------------------------------------------
def one_arm(s):
    z = lambda x: 1.299 - .014 * ramp(x, .159, .352) if x < .352 else 1.285
    rings([oval((s * x, -.061, z(x)), r, r * k, 9, .2, "x", rough=.03) for x, r, k in ((.130, .062, 1.1), (.175, .076, 1.06), (.24, .078, 1.), (.31, .082, 1.), (.345, .070, 1.))][::s], weave(COAT, 1.05),
          lambda p: mix({"spine_03": .25, "clavicle" + tag(p): .75}, {"upperarm" + tag(p): 1}, ramp(abs(p.x), .13, .20)), bevel=0, tone=(.70, 1.05))
    band((s * .322, -.061, 1.286), (1, 0, 0), .062, .088, .012, WHITE, only("upperarm" + ("_r" if s > 0 else "_l")), 11, .2, bevel=.002)
    rings([oval((s * x, -.061, 1.285), r, r, 8, .2, "x") for x, r in ((.330, .046), (.38, .046), (.44, .044), (.50, .038), (.575, .032))][::s], SKIN, arm, bevel=0)
    for k in range(5):
        band((s * (.425 + k * .034), -.060, 1.285), (1, .10 * (1 if k % 2 else -1), .08), .030, .050 - .003 * k, .016, WRAP * random.uniform(.86, 1.05), arm, 9, k * .4, bevel=0, tone=(.72, 1.05))
    hull([V((s * x, y, zz)) for x, y0, y1, z0, z1 in ((.570, -.090, -.034, 1.264, 1.310), (.635, -.106, -.022, 1.262, 1.316), (.712, -.102, -.014, 1.266, 1.304)) for y in (y0, y1) for zz in (z0, z1)], SKIN * 1.05, arm, bevel=.006)
    fingers(s, SKIN * 1.12, 1.05, 1.05)
sides(one_arm)

# ---- a short cape of reeds against the spray, and the salt that has grown on it -----------------------------------------------------
def cape_bones(p):
    w = mix({"spine_03": 1}, {"cape_01": 1}, ramp(1.34 - p.z, 0, .08))
    return mix(w, {"cape_02": 1}, ramp(1.10 - p.z, 0, .12))
def mantle(v, a):
    """v: 0 at the throat to 1 at its hem."""
    c, s = cos(a), sin(a)
    rx, ry = .080 + .190 * v ** .8, .078 + .125 * v ** .8
    return V((c * rx, -.045 + s * ry, 1.415 - .075 * v - (.26 if s < 0 else .10) * v ** 1.7 * (.35 + .65 * abs(s))))
for layer, (v0, v1, n) in enumerate(((.42, 1.08, 34), (.16, .74, 28), (.0, .42, 22))):
    for k in range(n):
        a = 2 * pi * (k + random.uniform(-.25, .25)) / n
        p, q = mantle(v0, a), mantle(v1 * random.uniform(.92, 1.06), a + random.uniform(-.05, .05))
        side, out = V((-sin(a), cos(a), 0)), V((cos(a) * .6, sin(a) * .8, .5)).normalized()
        w, mid = .026 + .010 * layer / 2, p.lerp(q, .6) + out * .014
        hull([p + side * w * .6 + out * .004, p - side * w * .6 + out * .004, p - out * .006, mid + side * w, mid - side * w, mid + out * .009, q + side * w * .35, q - side * w * .35, q + out * .003], REED.lerp(REED_DARK, random.uniform(0, .8)), cape_bones, bevel=0, tone=(.70, 1.06), jitter=.04)
for k in range(17):
    # Crystals: over the left shoulder and down behind it.
    t = k / 16
    a = pi + .1 + 1.15 * t + random.uniform(-.2, .2)
    p = mantle(.42 + .50 * random.random(), a)
    way = V((cos(a) * .7, sin(a) * .7, .9 - .7 * t)) + V((random.uniform(-.3, .3), random.uniform(-.3, .3), 0))
    crystal(p, way, random.uniform(.07, .19) * (1.1 - .45 * t), random.uniform(.016, .032), cape_bones, **(dict(tint=GLOW * .95, mat="glow", bevel=0, tone=(.6, 1.05)) if k % 3 == 1 else {}))

# ---- head --------------------------------------------------------------------------------------------------------------------------
tube([(0, -.030, 1.36), (0, -.022, 1.46)], (.054, .054), DARK * 1.6, lambda p: mix({"neck_01": 1}, {"Head": 1}, ramp(p.z, 1.40, 1.47)), n=9, bevel=0)
shell(((1.400, .080, .078), (1.460, .102, .102), (1.540, .110, .110), (1.610, .106, .108)), DARK * 1.4, n=10, bevel=0)
mask = Mask((0, .064, 1.498), .096, .128, .058, .30, .010)
mask.build(MASK, count=16, levels=(0., .45, .80, 1.), smooth=False, tone=(.86, 1.02), jitter=.015)
for s in (-1, 1):
    # Tired round eyes, a violet ember low in each.
    mask.decal([(s * x, z) for x, z in ((.020, 1.508), (.034, 1.526), (.056, 1.528), (.070, 1.512), (.060, 1.494), (.034, 1.490))], DARK, .0030)
    mask.decal([(s * x, z) for x, z in ((.034, 1.507), (.045, 1.514), (.057, 1.508), (.046, 1.497))], GLOW, .0046, mat="glow")
    # A stripe of blue under each, as salters paint against the glare.
    mask.decal([(s * x, z) for x, z in ((.034, 1.478), (.064, 1.482), (.062, 1.468), (.036, 1.464))], BLUE, .0030)
mask.crack([(-.018, 1.428), (.0, 1.424), (.018, 1.428)], DARK, .0034)
for path in ([(-.030, 1.620), (-.022, 1.582), (-.036, 1.556), (-.030, 1.530)], [(-.050, 1.490), (-.060, 1.456), (-.046, 1.428), (-.050, 1.402)]):
    mask.crack(path, GOLD, .0038, taper=True)
# The hat: rings of reed, turned down at the edge, one bite out of it, salt lying on top.
HAT = ((.000, 1.735), (.070, 1.722), (.120, 1.672), (.150, 1.640), (.220, 1.622), (.300, 1.596), (.355, 1.562))
bite = lambda a: 1 - .22 * max(0, 1 - abs(((a - 2.5 + pi) % (2 * pi)) - pi) / .30)
def brim(r, z, a, up=0.):
    k = bite(a) if r > .2 else 1
    return V((cos(a) * r * k, -.012 + sin(a) * r * k, z + up + .010 * sin(a * 3) * (r > .2) + .24 * (sin(a) * r * k)))    # pushed back off its forehead
count = 28
grid = [[(brim(max(r, .004), z, 2 * pi * k / count), V((cos(2 * pi * k / count) * .4, sin(2 * pi * k / count) * .4, 1)).normalized()) for k in range(count)] for r, z in HAT]
sheet(grid, lambda p: REED.lerp(REED_DARK, .5 + .5 * sin(math.hypot(p.x, p.y + .012) * 190)) * (1 + .12 * noise.noise(p * 14)), head, .014, True, tone=(.60, 1.08), jitter=.05)
band((0, -.012, 1.655), (0, -.24, 1), .112, .144, .014, BLUE, head, 18, 0, bevel=.002)
tube([brim(.352, 1.560, 2 * pi * k / 40) for k in range(41)], [.010] * 41, REED_DARK, head, n=5, bevel=0)
for k in range(12):
    a, r = random.uniform(1.8, 4.9), random.uniform(.16, .33)
    p = brim(r, 1.632 - .32 * max(0, r - .16) , a)
    crystal(p, (random.uniform(-.4, .4), random.uniform(-.4, .4), 1), random.uniform(.03, .10), random.uniform(.014, .026), head, **(dict(tint=GLOW * .95, mat="glow", bevel=0, tone=(.6, 1.05)) if k % 4 == 1 else {}))
for a0 in (2.1, 3.3, 4.3):
    hull([brim(r, 1.626 - .30 * max(0, r - .18), a0 + t, up) for r, t, up in ((.16, 0, .004), (.20, .34, .003), (.30, .26, .0), (.33, 0, .0), (.30, -.28, .0), (.20, -.30, .003), (.24, .05, .036), (.21, -.12, .032))], SALT, head, bevel=0, tone=(.86, 1.02), jitter=.02)
for s in (-1, 1):
    tube([(s * .118, .010, 1.625), (s * .106, .040, 1.520), (s * .050, .070, 1.400), (0, .076, 1.375)], [.0065] * 4, WHITE * .95, head, n=5, bevel=0)

# ---- the rake, along +Y through the right hand; its bar lies along Z and its teeth point to +X (the knuckles) ----------------------------
G, LONG = FIST, 2.05
def pole(y0, y1, r0, r1, tint, n=8, **kw):
    hull([G + V((cos(a) * r, y, sin(a) * r)) for y, r in ((y0, r0), (y1, r1)) for a in [2 * pi * j / n for j in range(n)]], tint, None, into=WEAPON, **{"bevel": 0, **kw})
pole(-.46, LONG, .0200, .0185, grain)
pole(-.52, -.44, .010, .025, GOLD, bevel=.003)
for k in range(7):
    pole(-.10 + k * .030, -.074 + k * .030, .0235, .0245, WRAP * (1. if k % 2 else .84))
    pole(.60 + k * .030, .626 + k * .030, .0230, .0240, WRAP * (1. if k % 2 else .84))
box = lambda y, x, z, dy, dx, dz: [G + V((x + a * dx, y + b * dy, z + c * dz)) for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)]
hull(box(LONG, .010, 0, .034, .040, .455), grain, None, into=WEAPON, bevel=.008, tone=(.66, 1.08), edge=.16)
for z in (-.40, 0, .40):
    hull(box(LONG, .010, z, .041, .046, .022 if z else .040), GOLD, None, into=WEAPON, **trim)
for s in (-1, 1):
    tube([G + V((0, LONG - .36, 0)), G + V((.0, LONG - .20, s * .10)), G + V((0, LONG - .02, s * .27))], (.013, .013, .013), WOOD_DARK, None, n=6, into=WEAPON, bevel=0)
for k in range(9):
    z = -.40 + .10 * k
    long = .165 + .012 * (k % 2)
    # Teeth of bronze, bent back toward whoever pulls.
    hull([G + V((x, LONG + y, z + dz)) for x, y, w in ((.040, -.014, .014), (.040, .014, .014), (long * .7, -.010, .012), (long * .7, .012, .012)) for dz in (-w, w)] + [G + V((long + .04, -.040 + LONG, z))], GOLD * random.uniform(.75, 1.), None, into=WEAPON, **trim)
for z, r in ((-.27, .040), (.16, .034), (.34, .030)):
    hull([G + V((-.036 - .4 * r * (j % 2), LONG + cos(q) * r, z + sin(q) * r * 1.6)) for j, q in enumerate([2 * pi * i / 8 for i in range(8)])] + [G + V((-.02, LONG, z))], crust, None, into=WEAPON, bevel=0, tone=(.84, 1.03))

# ---- clips -----------------------------------------------------------------------------------------------------------------------------
# It trails the rake: the shaft in its right hand, the bar on the ground behind it.
TRAIL = dict(grip=(.300, -.090, .905), aim=(.10, -.92, -.355), palm=(.12, 0., -.99), under=(.2, 0., -.98), along=.42, hold=0., free=(-.255, .120, .930), z=-.050, y=0., lean=13., twist=-14., nod=-3., shrug=1., cape=8.,
             left=(-.02, .130, 0, 10., 0), right=(.03, -.120, 0, -22., 0))
idle = keyed((0, "line", TRAIL), (22, "inout", dict(z=-.062, lean=16., flow=2., wave=.2, free=(-.250, .140, .915))), (44, "inout", dict(z=-.044, lean=11., look=9., nod=1., wave=.7)), (62, "inout", dict(look=-8., nod=-4., z=-.056, wave=.9)), (80, "inout", dict(TRAIL, look=0., flow=0., wave=1.)))
PACE, LOOP, STAND = 1.80, 24, 13
def march(f):
    """A heavy walk against the weight behind it."""
    p = dict(BASE, **TRAIL)
    step = PACE / 30
    for side, x, yaw, at, off in (("left", -.02, 8., 0, .04), ("right", .03, -14., LOOP / 2, -.02)):
        t = (f + at) % LOOP
        u = max(0, (t - STAND) / (LOOP - STAND))
        y = step * STAND / 2 - step * t if t <= STAND else step * STAND * (EASE["inout"](u) - .5)
        heel = 36 * max(0, ramp(t, STAND * .55, STAND)) * (1 - min(1, u * 1.6)) - 12 * sin(pi * max(0, u - .5) * 2)
        p[side] = (x, y + off, .095 * sin(pi * u), yaw, heel)
    a = 2 * pi * f / LOOP
    p.update(z=-.062 + .020 * cos(2 * a + 1.2), x=.020 * sin(a + .6), yaw=6 * cos(a), side=3. * sin(a), lean=19. + 2. * sin(2 * a), twist=-15. - 7 * cos(a), cape=15., flow=5., wave=f / LOOP * 2, free=(-.270, .130 + .13 * cos(a), .950), aim=(.10 + .03 * sin(a), -.92, -.352 + .012 * sin(2 * a)))
    p["grip"] = (.300, -.120 + .014 * sin(2 * a), .905 + .010 * cos(2 * a + .4))
    return p
RAISED = dict(hold=1., grip=(.150, -.020, 1.560), aim=(.05, -.42, .90), palm=(.10, .95, .30), under=(-.10, .95, .30), along=.36, z=-.020, y=-.130, lean=-17., twist=6., nod=6., shrug=9., cape=2., left=(-.03, .240, .06, 6., -14.), right=(.05, -.250, 0, -36., 0))
wind = keyed((0, "line", TRAIL),
             # The rake comes round at its side, off the ground...
             (7, "inout", dict(grip=(.360, .060, 1.080), aim=(.62, -.78, .06), palm=(.70, .60, -.40), hold=.2, lean=4., twist=-24., z=-.085, y=-.03)),
             # ...up over its head, and hangs there.
             (15, "out", dict(RAISED, y=-.100)), (20, "inout", dict(RAISED, aim=(.04, -.52, .85), lean=-21., y=-.150)), (25, "line", dict(RAISED, aim=(.04, -.58, .81), lean=-23., y=-.165, z=-.035)))
END = dict(RAISED, aim=(.04, -.58, .81), lean=-23., y=-.165, z=-.035)
DOWN = dict(hold=1., grip=(.085, .520, .900), aim=(.0, .945, -.330), palm=(0., -.33, -.945), under=(0., -.33, -.945), along=.34, z=-.235, y=.250, lean=37., twist=-6., nod=-14., shrug=0., cape=34., flow=8., wave=.6, left=(-.03, .520, 0, 4., 0), right=(.06, -.300, .02, -26., 42.))
strike = keyed((0, "line", END), (2, "in", dict(grip=(.110, .330, 1.500), aim=(.02, .55, .83), palm=(0., .83, -.55), under=(0., .83, -.55), lean=6., y=.06, left=(-.03, .420, .05, 4., -10.), cape=20.)), (4, "line", DOWN), (5, "out", dict(DOWN, z=-.250, lean=39.)))
# It hauls the rake in over the ground, hand and hip, then lets it swing round behind it again.
HAULED = dict(DOWN, grip=(.215, -.230, .900), aim=(.02, .935, -.330), y=-.110, z=-.150, lean=-12., twist=-26., nod=6., cape=-6., flow=4., wave=1.1, left=(-.03, .420, 0, 6., -8.), right=(.05, -.290, 0, -34., 0))
recover = keyed((0, "line", dict(DOWN, z=-.250, lean=39.)), (3, "inout", dict(lean=36.)), (11, "inout", HAULED), (17, "inout", dict(HAULED, lean=6., nod=-4., z=-.120, y=-.05)),
                (23, "inout", dict(hold=0., grip=(.390, .040, .960), aim=(.93, .20, -.30), palm=(.05, -.30, -.95), lean=14., twist=-4., z=-.080, y=0., left=(-.02, .200, .02, 8., 0))), (29, "inout", dict(grip=(.350, -.060, .920), aim=(.55, -.76, -.34))), (33, "inout", dict(TRAIL, flow=0., wave=2.)))
# The sweep: from behind its right hip, flat, all the way round to the left.
COILED = dict(hold=.0, grip=(.340, -.230, 1.060), aim=(.62, -.78, .02), palm=(.78, .62, -.12), free=(-.120, .340, 1.140), z=-.150, y=-.090, lean=9., twist=-50., yaw=-10., nod=-2., shrug=3., cape=6., left=(-.03, .260, 0, 2., 0), right=(.05, -.220, 0, -40., 0))
SWEPT = dict(grip=(-.020, .400, 1.000), aim=(-.80, .58, -.10), palm=(-.58, -.80, -.12), free=(-.420, -.040, 1.060), z=-.175, y=.130, lean=18., twist=50., yaw=12., nod=-4., shrug=0., cape=26., flow=9., wave=.8, left=(-.03, .400, 0, 14., 0), right=(.06, -.240, .01, -20., 36.))
cut_up = keyed((0, "line", TRAIL), (9, "inout", dict(COILED, z=-.110, twist=-40.)), (16, "inout", COILED), (20, "line", dict(COILED, twist=-55., y=-.105)))
cut = keyed((0, "line", dict(COILED, twist=-55., y=-.105)), (2, "in", dict(grip=(.370, .180, 1.030), aim=(.95, .30, -.06), palm=(-.30, .95, -.10), twist=-14., yaw=0., y=.02, lean=14.)), (4, "line", dict(grip=(.200, .390, 1.010), aim=(.30, .95, -.08), palm=(-.95, .30, -.12), twist=22., yaw=6., y=.10)), (6, "out", SWEPT))
cut_back = keyed((0, "line", SWEPT), (5, "out", dict(aim=(-.90, .40, -.12), twist=54., lean=20.)), (11, "inout", dict(grip=(.180, .330, .960), aim=(.20, .93, -.28), palm=(-.10, -.28, -.95), twist=20., yaw=0., lean=14., z=-.110)),
                 (17, "inout", dict(grip=(.380, .040, .950), aim=(.90, -.20, -.32), palm=(0., -.30, -.95), twist=-4., free=(-.260, .100, .960), y=.02)), (24, "inout", dict(TRAIL, flow=0., wave=1.)))
flinch = keyed((0, "line", TRAIL), (2, "out", dict(y=-.080, lean=-9., nod=10., twist=-2., free=(-.330, .200, 1.090), left=(-.02, .130, .03, 10., 10.), cape=-6.)), (6, "inout", dict(y=-.03, lean=18., nod=-4., z=-.085, left=(-.02, .130, 0, 10., 0), free=(-.260, .160, .960))), (12, "inout", TRAIL))
reel = keyed((0, "line", TRAIL), (3, "out", dict(y=-.200, x=.05, z=-.030, lean=-24., nod=16., twist=8., side=9., grip=(.420, -.030, 1.080), aim=(.55, -.72, -.32), free=(-.420, .180, 1.260), left=(-.04, .080, .10, 14., 22.), right=(.09, -.420, 0, -40., 0), cape=-14.)),
             (8, "inout", dict(y=-.250, z=-.150, lean=14., nod=0., side=-6., grip=(.400, -.160, .960), aim=(.40, -.84, -.33), free=(-.380, .260, 1.020), left=(-.06, -.020, 0, 14., 0), cape=20., wave=.8)), (13, "inout", dict(y=-.140, lean=18., side=2., z=-.110, left=(-.03, .100, .03, 10., 6.))), (20, "inout", dict(TRAIL, side=0., x=0., flow=0., wave=1.)))
# The rake is beaten up out of its hands' reach; it stumbles after it, wide open.
thrown = keyed((0, "line", dict(DOWN, z=-.200)), (3, "out", dict(hold=0., grip=(.440, .060, 1.600), aim=(.50, .10, .86), palm=(.60, .70, -.40), free=(-.500, .060, 1.300), y=-.190, z=.0, lean=-26., twist=-20., nod=14., left=(-.05, .120, .08, 16., 20.), right=(.10, -.430, 0, -44., 0), cape=-16., flow=8., wave=.3)),
               (9, "inout", dict(grip=(.540, -.080, 1.360), aim=(.88, -.30, .36), palm=(.30, .60, -.70), y=-.250, z=-.120, lean=-8., side=8., left=(-.07, -.060, 0, 18., 0), wave=.8)), (15, "inout", dict(grip=(.480, .020, 1.050), aim=(.92, -.20, -.28), palm=(.05, -.30, -.95), lean=22., side=-6., z=-.165, y=-.170, free=(-.380, .240, .960), left=(-.05, .080, 0, 14., 0))),
               (22, "inout", dict(lean=26., side=3., z=-.150, nod=6., wave=1.7, grip=(.390, -.040, .940), aim=(.60, -.72, -.34))), (30, "inout", dict(TRAIL, side=0., flow=0., wave=2.)))
# It sinks down on its rake like somebody at the end of a day, and the salt comes off it.
fall = keyed((0, "line", TRAIL), (4, "out", dict(y=-.120, lean=-14., nod=10., grip=(.380, .060, 1.160), aim=(.60, -.30, .74), palm=(.60, .60, -.40), free=(-.360, .200, 1.160), left=(-.03, .150, .03, 12., 12.), cape=-8., flow=6., wave=.3)),
             (13, "in", dict(y=.020, z=-.440, lean=20., twist=6., nod=-8., grip=(.330, .340, 1.060), aim=(.06, .06, 1.), palm=(-.35, .93, 0.), hold=.0, free=(-.120, .300, .640), left=(-.04, .280, 0, 12., 0), right=(.05, -.300, 0, -10., 62.), cape=24., wave=.9)),
             (17, "out", dict(z=-.420, lean=24.)), (28, "inout", dict(z=-.435, lean=32., nod=-26., grip=(.330, .340, 1.000), free=(-.160, .220, .460), wave=1.2, flow=2.)),
             (40, "in", dict(z=-.520, lean=52., nod=-30., side=-10., twist=-8., grip=(.420, .420, .700), aim=(.55, .30, .78), free=(-.200, .280, .260), left=(-.05, .250, 0, 14., 0), cape=30.)), (44, "out", dict(z=-.515, lean=49.)), (48, "line", {}))
CLIPS = [clip(name, n, lambda f, at=at: solve(at(f))) for name, n, at in (("Idle", 80, idle), ("Move", LOOP, march), ("Windup", 25, wind), ("Strike", 5, strike), ("Recover", 33, recover), ("Cut_Windup", 20, cut_up), ("Cut", 6, cut), ("Cut_Recover", 24, cut_back),
         ("Stagger", 12, flinch), ("Stagger_Heavy", 20, reel), ("Parried", 30, thrown), ("Death", 48, fall))]

body, rake = finish(ROOT, "Raker", rig, "RakerBody", "Rake", actions=CLIPS, strength=2.2)
for name, frame in (("Idle", 1), ("Move", 7), ("Windup", 26), ("Strike", 6), ("Recover", 12), ("Cut", 4), ("Cut", 7)):
    rig.animation_data.action = bpy.data.actions[name]
    bpy.context.scene.frame_set(frame)
    m = rig.pose.bones["hand_r"].matrix @ REST["hand_r"].inverted()
    print("RAKE", name, frame, "bar", [round(x, 2) for x in m @ (G + V((0, LONG, 0)))], "teeth", [round(x, 2) for x in m @ (G + V((.2, LONG, 0)))])

if PREVIEW:
    view = Preview(rig, (body, rake), (640, 640))
    bpy.ops.mesh.primitive_plane_add(size=30)
    pan = bpy.data.materials.new("Pan ground")
    pan.use_nodes = True
    pan.node_tree.nodes.clear()
    paint, end = pan.node_tree.nodes.new("ShaderNodeEmission"), pan.node_tree.nodes.new("ShaderNodeOutputMaterial")
    paint.inputs[0].default_value = (*lin("8f9fd8"), 1)
    pan.node_tree.links.new(paint.outputs[0], end.inputs[0])
    bpy.context.object.data.materials.append(pan)
    view.pose("Idle", 1)
    for name, yaw, scale, lift in (("a_front34", 35, 2.5, .20), ("a_front", 0, 2.4, .15), ("a_back", 200, 2.8, .35), ("a_side", 90, 3.4, .15), ("a_game", 40, 7.5, 1.2)):
        view.shot(name, yaw, (0, -.1, .90) if scale < 5 else (0, 0, .5), scale, lift)
    view.shot("a_face", 18, (0, .05, 1.52), .85, .10)
    for name, clip_, frames in (("c_move", "Move", (0, 6, 12, 18)), ("d_windup", "Windup", (7, 15, 25)), ("e_strike", "Strike", (2, 5)), ("f_recover", "Recover", (11, 23, 29)), ("g_cut", "Cut_Windup", (9, 20)), ("h_cut", "Cut", (2, 4, 6)), ("i_back", "Cut_Recover", (11, 17)),
                               ("k_stagger", "Stagger", (2,)), ("l_heavy", "Stagger_Heavy", (3, 8)), ("m_parried", "Parried", (3, 9, 15)), ("n_death", "Death", (4, 13, 28, 48))):
        for f in frames:
            view.pose(clip_, f + 1)
            view.shot(f"{name}{f:02d}", 62, (0, .35, .95), 4.6, .28)
