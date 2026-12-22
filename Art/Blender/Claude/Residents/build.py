"""Claude's people of Saltcoast, on the game's humanoid skeleton: the first living crowd.

Shaped from docs/gameplay/saltcoast/01-market.png (fishmonger, porter, customer) and docs/gameplay/41-saltcoast-market.png
(the salt worker). Blender 4.2, background:
  blender -b --python-exit-code 1 -P build.py -- Fishmonger|Porter|Customer|Salter [preview <folder>]
Each writes <Name>.fbx (body, plus "Prop" in the right hand for the fishmonger's fish and the salter's rake) and
<Name>.blend. Fishmonger also writes Resident_Animations.fbx. Three people have a loop at work, a reaction played once
when the party comes by, and a loop to stay in; every clip starts on the pose the one before it ends on:
  FishServe / FishLook / FishStare      holds a fish out over the counter; lowers it and looks down the street
  PorterWait / PorterHail / PorterStand thumb in his belt by the cart; looks round, throws up an arm to the watch
  ShopIdle / ShopTurn / ShopStare       choosing fish, basket on her arm; turns and draws back a step
  Rake                                  the salter never looks up
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from posekit import *

ROOT = Path(__file__).resolve().parent
LOOKS = dict(
    Fishmonger=dict(seed=21, skin="d79d74", hair="b7b2ab", shirt="eee2cc", legs="57493f", belly=1.16),
    Porter=dict(seed=22, skin="b77c53", hair="33231d", shirt="eadcc1", legs="6a5745", belly=1.14),
    Customer=dict(seed=23, skin="c98d65", hair="33221d", shirt="f1e5cf", legs="57493f", belly=.93),
    Salter=dict(seed=24, skin="a66f4b", hair="2c211d", shirt="4f8a84", legs="75654f", belly=1.))
WHO = next(a for a in sys.argv if a in LOOKS)
LOOK = LOOKS[WHO]
FISH, PORTER, SHOP, SALT = (WHO == n for n in LOOKS)
rig = start("RD", "f0c060", LOOK["seed"], "EchoGuard/EchoGuard_Animations.fbx")

# A bone that hangs straight down from the left hand, for a basket.
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
CARRY = V((-FIST.x, FIST.y, FIST.z))
b = rig.data.edit_bones.new("carry")
b.head, b.tail, b.parent = CARRY, CARRY + V((0, .1, 0)), rig.data.edit_bones["hand_l"]
bpy.ops.object.mode_set(mode="OBJECT")
attach(rig)

SKIN, HAIR, SHIRT, LEGS_ = (lin(LOOK[k]) for k in ("skin", "hair", "shirt", "legs"))
WHITE, DARK, LEATHER, BRASS, BOOT = lin("f3ead8"), lin("2a2026"), lin("7a5238"), lin("d8a94a"), lin("54402f")
NAVY, RUST, STRAW, ROPE, STEEL = lin("2f4a86"), lin("ab4f34"), lin("dcb968"), lin("cdb488"), lin("cfd9e2")
weave = lambda c, k=1.: (lambda p: c * (k * (.94 + .26 * noise.noise(V((p.x * 9, p.y * 6, p.z * 4))))))
head, hips = only("Head"), only("pelvis")
FAT = LOOK["belly"]

# ---- legs, shoes, or a skirt over them -------------------------------------------------------------------------------------
def one_leg(s):
    x = lambda v: s * v
    if not SHOP:
        rings([oval((x(cx), cy, z), rx, ry, 9, spin, rough=.03) for z, cx, cy, rx, ry, spin in (
            (.95, .060, -.034, .090, .102, 0), (.84, .090, -.034, .100, .110, .2), (.70, .102, -.032, .094, .100, 0), (.58, .103, -.030, .084, .090, .2),
            (.50, .103, -.028, .080, .086, 0), (.42, .103, -.040, .080, .086, .2), (.355, .102, -.050, .066, .070, 0))], LEGS_, leg, bevel=.005, tone=(.72, 1.06))
        rings([oval((x(.102), -.050 - .02 * ramp(.42 - z, 0, .3), z), r, r * 1.06, 9, .2) for z, r in ((.350, .066), (.372, .078), (.340, .078), (.28, .068), (.17, .060))], BOOT, leg, bevel=.005, tone=(.7, 1.05))
    fx = x(.105)
    rings([oval((fx, -.072, z), rx, ry, 8, .39) for z, rx, ry in ((.18, .050, .054), (.11, .050, .058), (.05, .054, .066))], BOOT, foot, bevel=.005)
    hull([V((fx + sx * w, y, z)) for y, w, z in ((-.142, .034, .0), (-.135, .040, .085), (-.05, .050, .125), (.03, .050, .098), (.09, .056, .070), (.165, .050, .050), (.190, .034, .018), (.185, .036, .0), (.08, .060, .0), (.08, .060, .035), (-.06, .048, .0)) for sx in (-1, 1)],
         BOOT * 1.05, foot, bevel=.007, tone=(.7, 1.08))
sides(one_leg)
hull([V((sx * w, -.032 + sy * d, z)) for z, w, d in ((.96, .118, .098), (.80, .104, .098), (.68, .040, .055)) for sx in (-1, 1) for sy in (-1, 1)], LEGS_ * .9,
     lambda p: mix({"pelvis": .5, "thigh_r": .25, "thigh_l": .25}, {"pelvis": 1}, ramp(p.z, .68, .86)), bevel=.010)

def drape(levels, count, tint, weight, a0=0., a1=2 * pi, folds=.03, thick=.010, hem=lambda a: 0, **kw):
    """Cloth round the body: levels are (height, half width, half depth, middle y); the hem can hang unevenly."""
    grid, closed = [], a1 - a0 > 6.2
    for i, (z, rx, ry, cy) in enumerate(levels):
        t, row = i / (len(levels) - 1), []
        for k in range(count if closed else count + 1):
            a = a0 + (a1 - a0) * k / count
            r = 1 + folds * t * (1 if k % 2 else -1)
            row.append((V((cos(a) * rx * r, cy + sin(a) * ry * r, z + hem(a) * t)), V((cos(a), sin(a), .1)).normalized()))
        grid.append(row)
    sheet(grid, tint, weight, thick, closed, **{"tone": (.74, 1.05), **kw})
def skirts(p):
    """The top goes with the body, the rest swings with the legs."""
    return torso(p) if p.z > .93 else tails(p)
if SHOP:
    drape([(.985, .124, .102, -.026), (.88, .170, .148, -.026), (.66, .198, .182, -.024), (.40, .226, .212, -.022), (.105, .262, .246, -.020)], 32,
          lambda p: (WHITE if math.atan2(p.y + .02, p.x) * 32 / (2 * pi) % 4 < 2.6 else lin("9aa7bd")) * (.86 + .16 * ramp(p.z, .1, .9)), cloak, folds=.035)
    drape([(1.000, .136, .114, -.028), (.90, .190, .176, -.030), (.76, .216, .208, -.030), (.60, .234, .230, -.030)], 20, weave(NAVY), cloak, folds=.03, hem=lambda a: .10 * sin(a * 1. + .9))
if SALT:
    drape([(.985, .134, .114, -.026), (.91, .200, .172, -.022), (.76, .222, .214, -.010), (.62, .234, .240, .000)], 18, weave(SHIRT, .94), cloak, folds=.04)

# ---- trunk --------------------------------------------------------------------------------------------------------------------
swell = lambda z: 1 + (FAT - 1) * max(0, 1 - abs(z - 1.06) / .24)
TRUNK = ((.94, .122, .100, -.028), (1.02, .120, .096, -.020), (1.12, .134, .106, -.014), (1.23, .152, .114, -.022), (1.31, .136, .097, -.034), (1.385, .062, .062, -.03))
if SHOP:
    TRUNK = ((.94, .116, .098, -.028), (1.02, .112, .092, -.022), (1.12, .124, .106, -.012), (1.21, .138, .118, -.012), (1.31, .122, .092, -.034), (1.385, .056, .058, -.03))
rings([oval((0, cy + (swell(z) - 1) * .05, z), rx * swell(z), ry * swell(z) ** 1.6, 12, .26, rough=.015) for z, rx, ry, cy in TRUNK], weave(SHIRT), torso, bevel=.007, tone=(.74, 1.05))
def at_trunk(z, out):
    """Half width, half depth and middle of the trunk at a height, out by a finger or two."""
    for (z0, *a), (z1, *b_) in zip(TRUNK, TRUNK[1:]):
        if z0 <= z <= z1:
            rx, ry, cy = (p + (q - p) * (z - z0) / (z1 - z0) for p, q in zip(a, b_))
            return z, rx * swell(z) + out, ry * swell(z) ** 1.6 + out, cy + (swell(z) - 1) * .05
# An open collar over bare skin.
hull([V((sx * w, y, z)) for w, y, z in ((.050, .046, 1.375), (.034, .066, 1.335), (.004, .078, 1.285), (.030, .020, 1.385)) for sx in (-1, 1)], SKIN * .96, torso, bevel=.003, edge=.04)
for s in (-1, 1):
    hull([V((s * x, y, z)) for x, y, z in ((.034, .066, 1.392), (.074, .030, 1.398), (.092, .036, 1.352), (.052, .076, 1.318), (.010, .086, 1.268), (.030, .070, 1.330))], SHIRT * 1.04, torso, bevel=.004)
def belt(tint, buckle=None, wide=.026, out=.012):
    z, rx, ry, cy = at_trunk(.985, out)
    band((0, cy, z), (0, 0, 1), rx - .03, rx, wide, tint, torso, 14, 0, ry / rx, bevel=.004)
    if buckle:
        hull([V((dx, cy + ry - .004 + dy, z + dz * k)) for dx in (-.032, .032) for dy, k in ((0, 1), (.018, .7)) for dz in (-.036, .036)], buckle, hips, bevel=.004, edge=.2)

# ---- arms: sleeves rolled over the elbow, bare forearms -------------------------------------------------------------------------
def one_arm(s):
    z = lambda x: 1.299 - .014 * ramp(x, .159, .352) if x < .352 else 1.285
    slim = .92 if SHOP else 1.06 if PORTER or FISH else 1.
    rings([oval((s * x, -.061, z(x)), r, r * k, 9, .2, "x", rough=.02) for x, r, k in ((.120, .056, 1.1), (.170, .066, 1.08), (.23, .062, 1.04), (.30, .060, 1.02), (.355, .064, 1.), (.392, .056, 1.))][::s], weave(SHIRT), arm, bevel=.005)
    band((s * .392, -.061, 1.285), (1, 0, 0), .034, .064, .024, SHIRT * 1.05, arm, 9, .2, bevel=.006)
    rings([oval((s * x, -.061, z(x)), r * slim, r * slim, 9, .2, "x") for x, r in ((.360, .044), (.42, .047), (.50, .041), (.575, .032))][::s], SKIN, arm, bevel=.004, tone=(.80, 1.04), jitter=.02)
    hull([V((s * x, y, zz)) for x, y0, y1, z0, z1 in ((.570, -.090, -.034, 1.264, 1.310), (.635, -.106, -.022, 1.262, 1.316), (.712, -.102, -.014, 1.266, 1.304)) for y in (y0, y1) for zz in (z0, z1)], SKIN, arm, bevel=.008, edge=.05)
    fingers(s, SKIN * 1.04, 1.04 * slim, 1.05)
sides(one_arm)

# ---- head -----------------------------------------------------------------------------------------------------------------------
tube([(0, -.030, 1.36), (0, -.022, 1.46)], (.054, .056), SKIN * .88, lambda p: mix({"neck_01": 1}, {"Head": 1}, ramp(p.z, 1.40, 1.47)), n=9, bevel=0)
face(SKIN, HAIR, WHITE, DARK, moustache=FISH or PORTER)
hull([V((sx * w, y, z)) for w, y, z in ((.030, .108, 1.446), (.024, .115, 1.430), (.022, .112, 1.446)) for sx in (-1, 1)], DARK.lerp(lin("a4513f"), .6 if SHOP else .2), head, bevel=0)
def beard(tint, long, wide):
    hull([V((sx * w, y, z)) for w, y, z in ((.104, .000, 1.500), (.110 * wide, -.010, 1.440), (.082 * wide, .084, 1.432), (.060, .112, 1.420), (.052 * wide, .122, 1.380 - long * .4), (.066 * wide, .040, 1.360 - long * .3), (.022, .108, 1.352 - long)) for sx in (-1, 1)], tint, head, bevel=.008)
def back_hair(tint, low=1.415):
    shell(((low, .086, .080), (1.470, .114, .104), (1.560, .118, .108), (1.610, .112, .104)), tint, cy=-.030, tone=(.72, 1.0))
def headscarf(tint, dark=.9):
    """A cloth tied behind, its ends hanging."""
    rings([oval((0, -.004, z), rx, ry, 14, pi / 14, rough=.02) for z, rx, ry in ((1.560, .122, .128), (1.590, .128, .134), (1.640, .122, .130), (1.690, .090, .100), (1.712, .040, .046))], weave(tint), head, bevel=.006, edge=.10)
    band((0, -.004, 1.582), (0, 0, 1), .118, .137, .020, tint * dark, head, 14, pi / 14, 1.045, bevel=.004)
    hull([V((dx, y, z)) for dx in (-.030, .030) for y, z in ((-.128, 1.600), (-.165, 1.592), (-.165, 1.562), (-.128, 1.550))], tint * 1.05, head, bevel=.008)
    for s in (-1, 1):
        ribbon([V((s * .012, -.150, 1.575)), V((s * .034, -.172, 1.510)), V((s * .046, -.168, 1.430))], (.026, .046, .034), .007, tint, head, ragged=.02)
if FISH:
    back_hair(HAIR * .92)
    beard(HAIR * 1.06, .055, 1.06)
    # A soft cap with a short peak.
    CAP = lin("707682")
    rings([oval((0, cy, z), rx, ry, 14, pi / 14, rough=.02) for z, rx, ry, cy in ((1.578, .121, .127, 0), (1.604, .140, .146, .004), (1.646, .142, .150, .008), (1.684, .104, .112, .004), (1.700, .040, .046, 0))], weave(CAP), head, bevel=.006)
    hull([V((sx * w, y, z)) for w, y, z in ((.098, .070, 1.592), (.074, .160, 1.576), (.030, .184, 1.572), (.098, .070, 1.606), (.074, .158, 1.590), (.030, .182, 1.586)) for sx in (-1, 1)], CAP * .8, head, bevel=.004)
elif PORTER:
    back_hair(HAIR)
    beard(HAIR * 1.15, .030, 1.02)
    headscarf(RUST * 1.12)
elif SHOP:
    back_hair(HAIR)
    hull(oval((0, -.150, 1.500), .052, .040, 9) + oval((0, -.146, 1.460), .036, .030, 9) + oval((0, -.150, 1.535), .034, .028, 9), HAIR * 1.2, head, bevel=.004)
    headscarf(NAVY * 1.1)
    for s in (-1, 1):
        stud((s * .130, -.008, 1.470), (s, 0, 0), .011, BRASS, head)
else:
    back_hair(HAIR)
    # A broad straw hat, coil on coil.
    cone = ((1.588, .290), (1.612, .236), (1.640, .178), (1.672, .122), (1.710, .066), (1.735, .014))
    for (z0, r0), (z1, r1) in zip(cone, cone[1:]):
        rings([oval((0, -.006, z), r, r * 1.02, 18) for z, r in ((z0 - .012, r0 - .02), (z0, r0), (z1 + .004, r1), (z1 - .012, max(.004, r1 - .02)))], STRAW * random.uniform(.90, 1.06), head, bevel=.002, edge=.16)
    for s in (-1, 1):
        tube([(s * .112, .010, 1.590), (s * .098, .050, 1.440), (s * .012, .080, 1.366)], (.005, .005, .005), ROPE * .8, head, n=5, bevel=0)
    beard(HAIR * 1.2, -.022, .90)

# ---- what each wears over it ---------------------------------------------------------------------------------------------------
if FISH:
    # A navy apron: bib, strap, ties, and a skirt to the shins.
    levels = [at_trunk(z, .012) for z in (1.265, 1.18, 1.08, .985)] + [(.88, .172, .154, -.022), (.72, .180, .166, -.020), (.52, .186, .176, -.016)]
    grid = []
    for (z, rx, ry, cy), half in zip(levels, (.62, .74, .98, 1.18, 1.22, 1.16, 1.08)):
        grid.append([(V((sin(a) * rx, cy + cos(a) * ry, z)), V((sin(a), cos(a), .05)).normalized()) for a in [half * (k / 5 - 1) for k in range(11)]])
    sheet(grid, weave(NAVY), skirts, .009, False, tone=(.72, 1.05))
    for s in (-1, 1):
        tube([(s * .080, .076, 1.262), (s * .096, .040, 1.350), (s * .070, -.050, 1.402), (0, -.092, 1.402)], (.011, .011, .011, .011), NAVY * 1.15, torso, n=5, bevel=0)
    belt(NAVY * .85, wide=.014, out=.016)
    hull([V((dx, .150 + dy, z)) for dx, z in ((-.075, .900), (.075, .900), (-.068, .800), (.068, .800)) for dy in (-.02, .010)], NAVY * .8, lambda p: tails(p), bevel=.006)
if PORTER:
    # An open vest, a wide belt with a brass buckle, a pouch and a strap across.
    levels = [(1.352, .094, .078, -.034)] + [at_trunk(z, .018) for z in (1.30, 1.22, 1.12, 1.02)] + [(.93, .150, .130, -.024)]
    drape(levels, 18, weave(RUST), torso, a0=pi / 2 + .42, a1=pi / 2 + 2 * pi - .42, folds=.0, thick=.012, tone=(.70, 1.06), edge=.14)
    belt(LEATHER, BRASS, .034, .024)
    hull([V((-.168 + dx, .010 + dy, .900 + dz)) for dx in (-.050, .010) for dy in (-.060, .060) for dz in (-.065, .055)], LEATHER * 1.2, hips, bevel=.012)
    hull([V((-.172 + dx, .010 + dy, .935 + dz)) for dx in (-.056, .010) for dy in (-.064, .064) for dz in (-.016, .028)], LEATHER * .95, hips, bevel=.008)
    stud((-.232, .010, .925), (-1, 0, 0), .012, BRASS, hips)
if SHOP:
    belt(NAVY * .8, wide=.018, out=.016)
    # The end of the wrap comes up over one shoulder.
    path = [V((cos(a) * .150, -.018 + sin(a) * .122, 1.170 + cos(a) * .165)) for a in [2 * pi * k / 18 for k in range(18)]]
    rings([[c + V((cos(q) * .012, sin(q) * .012, sin(q + .8) * .040)) for q in [2 * pi * j / 6 for j in range(6)]] for c in path], weave(NAVY, 1.1), torso, closed=True, bevel=0)
    # Her basket.
    on = only("carry")
    drop = lambda z, r, n=12: oval(CARRY + V((-.01, 0, z)), r, r * .86, n)
    for k in range(6):
        z, r = -.330 + k * .030, .112 + .008 * k
        rings([drop(z, r - .012), drop(z, r + (.004 if k % 2 else 0)), drop(z + .032, r + .006), drop(z + .032, r - .010)], lin("c9a064" if k % 2 else "b0864e"), on, bevel=0)
    tube([CARRY + V((-.01 + cos(a) * .150, 0, -.150 + sin(a) * .160)) for a in [pi * k / 10 for k in range(11)]], [.009] * 11, lin("a87c48"), on, n=6, bevel=0)
    for a, tint in ((.3, "f0c23f"), (2.0, "f0c23f"), (3.6, "e9d3b0"), (5.0, "e9d3b0")):
        c = CARRY + V((-.01 + cos(a) * .055, sin(a) * .050, -.158))
        hull(oval(c, .042, .036, 7) + oval(c + V((0, 0, .030)), .022, .020, 7) + oval(c - V((0, 0, .03)), .02, .02, 7), lin(tint), on, bevel=0)
if SALT:
    belt(ROPE, wide=.016, out=.014)
    for k, (z, r, thick) in enumerate(((1.362, .098, .026), (1.388, .080, .020))):
        rings([[V((cos(a) * r, -.024 + sin(a) * r * .92, z)) + V((cos(a), sin(a), 0)) * cos(q) * thick + V((0, 0, sin(q) * thick * .8)) for q in [2 * pi * j / 6 for j in range(6)]] for a in [2 * pi * j / 14 for j in range(14)]], WHITE * (.96 - .06 * k), cowl, closed=True, bevel=0)

# ---- in the right hand ------------------------------------------------------------------------------------------------------------
G = FIST
RAKING = dict(palm=(-.35, .10, -.93), hold=1., along=.44, under=(.55, 0., -.83))
if FISH:
    loop = lambda y, w, h: [G + V((cos(a) * w, y, sin(a) * h)) for a in [2 * pi * k / 8 for k in range(8)]]
    BACK, tint = lin("60788f"), lambda p: (STEEL if p.z < G.z + .016 else lin("60788f"))
    rings([loop(-.045, .012, .017), loop(.06, .026, .044), loop(.18, .036, .062), loop(.29, .032, .054), loop(.385, .013, .022)], tint, None, into=WEAPON, bevel=0, tone=(.84, 1.06))
    hull([G + V((dx, y, z)) for dx in (-.004, .004) for y, z in ((-.04, .012), (-.04, -.012), (-.125, .070), (-.105, .0), (-.125, -.070))], BACK, None, into=WEAPON, bevel=0)
    hull([G + V((dx, y, z)) for dx in (-.003, .003) for y, z in ((.10, .050), (.17, .096), (.22, .058))], BACK, None, into=WEAPON, bevel=0)
    for s in (-1, 1):
        stud(G + V((s * .024, .335, .014)), (s, 0, 0), .009, DARK, None, into=WEAPON, high=.3)
if SALT:
    aim = V((-.04, .77, -.63)).normalized()
    # The rake's teeth must point at the ground when he holds it so: find that direction as the hand sees it.
    down = hand_turn(1, aim, RAKING["palm"]).transposed() @ (V((0, 0, -1)) - aim * V((0, 0, -1)).dot(aim)).normalized()
    across = down.cross(V((0, 1, 0))).normalized()
    WOOD, LONG = lin("8a6246"), 1.56
    tube([G + V((0, y, 0)) for y in (-.42, .5, LONG)], (.015, .016, .015), WOOD, None, n=7, into=WEAPON, bevel=0)
    hull([G + V((0, LONG + dy, 0)) + across * w + down * h for w in (-.30, .30) for dy in (-.022, .022) for h in (-.022, .022)], WOOD * .85, None, into=WEAPON, bevel=.005)
    for k in range(9):
        c = G + V((0, LONG, 0)) + across * (-.27 + .0675 * k)
        hull([c + across * dx + V((0, dy, 0)) + down * .01 for dx in (-.010, .010) for dy in (-.010, .010)] + [c + down * .105], WOOD * 1.1, None, into=WEAPON, bevel=0)

# ---- clips ---------------------------------------------------------------------------------------------------------------------------
rig.animation_data_create()
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)
rest(rig)
def held(p):
    """The pose, with the basket hanging straight down from the hand and turned with the hips."""
    d = solve(p)
    d["carry"] = move(d["hand_l"] @ CARRY - CARRY) @ turn(CARRY, p["yaw"], "Z")
    return d
def loop(start_, frames, *steps):
    """Leaves a pose and comes back to it; steps are the poses between, evenly spaced."""
    keys = [(0, "line", start_)]
    now = {**BASE, **start_}
    for k, change in enumerate(steps):
        keys.append((round(frames * (k + 1) / (len(steps) + 1)), "inout", {**now, **change}))
    return keyed(*keys, (frames, "inout", now))
SERVE = dict(z=-.045, y=.030, lean=15., twist=-14., look=-8., nod=-4., grip=(.240, .500, 1.190), aim=(-.42, .90, .10), palm=(-.3, .0, -.95),
             free=(-.290, .400, 1.075), knuckles=(.10, .95, -.18), thumb=(1., -.08, .05), curl=14., left=(-.02, .06, 0, 10., 0), right=(.02, -.10, 0, -16., 4.))
LOOKING = dict(z=-.012, y=-.040, lean=-3., twist=22., look=-46., nod=2., grip=(.300, .330, 1.120), aim=(-.30, .90, -.22), shrug=3.)
fish_look = keyed((0, "line", SERVE), (7, "out", dict(lean=7., look=-22., nod=2., grip=(.250, .450, 1.220))), (20, "inout", LOOKING), (36, "spring", dict(z=-.018)))
FISH_END = {**SERVE, **LOOKING, "z": -.018}

WAIT = dict(x=.022, z=-.012, side=-3., lean=-2., look=8., grip=(.200, .110, 1.010), aim=(.35, .50, .79), palm=(-.88, .32, -.35), fist=.55,
            free=(-.330, .080, .960), knuckles=(.35, .45, -.82), left=(-.05, .05, 0, 24., 0), right=(.02, -.02, 0, -14., 0))
UP = dict(z=.006, lean=-7., side=5., twist=-16., look=2., nod=7., shrug=6., free=(-.420, .200, 1.800), knuckles=(-.20, .12, .97), thumb=(.96, -.15, .20), curl=8.)
STAND = dict(z=-.008, x=-.014, lean=1., side=2., twist=10., look=34., nod=-2., shrug=0., free=(-.300, .070, 1.030), knuckles=(.88, .32, -.35), thumb=(-.35, .50, .79), curl=40.)
porter_hail = keyed((0, "line", WAIT),
    # Looks back over his shoulder at the two of them...
    (9, "out", dict(twist=-24., look=52., lean=2., nod=-3.)), (18, "inout", dict(look=56.)),
    # ...and up goes the arm, to the watch above the gate.
    (27, "out", UP), (33, "inout", dict(free=(-.300, .220, 1.830), knuckles=(.08, .10, .99))), (39, "inout", dict(free=(-.460, .190, 1.780), knuckles=(-.32, .12, .94))),
    (45, "inout", dict(free=(-.300, .220, 1.830), knuckles=(.08, .10, .99))), (51, "inout", dict(free=(-.460, .190, 1.780), knuckles=(-.32, .12, .94))), (57, "inout", dict(free=(-.380, .200, 1.810))),
    (72, "inout", STAND))
PORTER_END = {**WAIT, **UP, **STAND}

PICK = dict(z=-.010, x=-.014, lean=9., side=2., look=-6., nod=-9., grip=(.150, .330, 1.090), aim=(-.95, .10, .25), palm=(.05, .92, -.38), fist=.12,
            free=(-.330, .130, 1.010), knuckles=(.20, .30, -.93), thumb=(.10, .95, .28), curl=74., left=(.02, .02, 0, 10., 0), right=(-.01, -.03, 0, -12., 0))
DRAWN = dict(z=-.020, x=.010, y=-.120, lean=-5., side=-2., twist=-30., look=40., nod=1., shrug=5., grip=(.040, .150, 1.240), aim=(-.75, .10, .65), palm=(-.60, .25, .72), fist=.35, free=(-.300, .060, 1.050), right=(.03, -.260, 0, -26., 6.))
shop_turn = keyed((0, "line", PICK), (6, "out", dict(lean=2., look=14., nod=0., grip=(.130, .250, 1.120))), (20, "inout", DRAWN), (34, "spring", dict(z=-.026)))
SHOP_END = {**PICK, **DRAWN, "z": -.026}

def rake(f):
    """Reach, bite, and a long draw back."""
    t = f / 72
    pull = .5 - .5 * cos(2 * pi * (t ** .85))
    p = dict(BASE, **RAKING)
    y, z = .270 - .330 * pull, .980 + .055 * pull
    lift = .09 * max(0, sin(2 * pi * (t - .62) / .76)) if t > .62 else 0
    drop = -(z - .10 - lift) / LONG_REACH
    p.update(z=-.075 + .035 * pull, y=.060 - .120 * pull, lean=30. - 17. * pull, twist=22. + 10. * pull, nod=-8. + 4 * pull, look=-4., grip=(.215, y - .10, z), aim=(-.05, math.sqrt(1 - drop * drop), drop),
             left=(-.02, .200, 0, 10., 0), right=(.04, -.210, 0, -26., 16. - 12. * pull))
    return held(p)
LONG_REACH = 1.56

def baked(name, frames, pose):
    return clip(name, frames, lambda f: held(pose(f)))
CLIPS = [baked("FishServe", 96, loop(SERVE, 96, dict(lean=12., grip=(.245, .480, 1.225), nod=-1.), dict(lean=17., grip=(.235, .520, 1.180), look=-14.), dict(lean=13., nod=2., look=-3.))),
         baked("FishLook", 36, fish_look), baked("FishStare", 84, loop(FISH_END, 84, dict(lean=-1., z=-.024), dict(look=-50., lean=-3.5))),
         baked("PorterWait", 108, loop(WAIT, 108, dict(z=-.004, lean=-3.5, shrug=2.), dict(x=-.010, side=1., look=-12., z=-.012), dict(x=.006, z=-.004, side=-1., shrug=2., look=-4.))),
         baked("PorterHail", 72, porter_hail), baked("PorterStand", 96, loop(PORTER_END, 96, dict(z=-.002, lean=-.5, shrug=2.), dict(look=28., z=-.010))),
         baked("ShopIdle", 102, loop(PICK, 102, dict(look=10., grip=(.090, .350, 1.100)), dict(x=.010, side=-1., look=-14., lean=11., grip=(.220, .350, 1.080)), dict(look=-2., nod=-4., lean=7.))),
         baked("ShopTurn", 34, shop_turn), baked("ShopStare", 84, loop(SHOP_END, 84, dict(z=-.020, lean=-4., shrug=6.), dict(look=36., z=-.027))),
         clip("Rake", 72, rake)]

body, prop = finish(ROOT, WHO, rig, "ResidentBody", "Prop" if WEAPON else None, actions=CLIPS if FISH else None)
(ROOT / f"{WHO}.materials.json").unlink()
if FISH:
    (ROOT / "Fishmonger_Animations.fbx").replace(ROOT / "Resident_Animations.fbx")

if PREVIEW:
    view = Preview(rig, [o for o in (body, prop) if o], (560, 700))
    shots = {"Fishmonger": (("FishServe", 0), ("FishServe", 48), ("FishLook", 20), ("FishStare", 0)), "Porter": (("PorterWait", 0), ("PorterHail", 14), ("PorterHail", 33), ("PorterStand", 0)),
             "Customer": (("ShopIdle", 0), ("ShopIdle", 50), ("ShopTurn", 20), ("ShopStare", 0)), "Salter": (("Rake", 0), ("Rake", 18), ("Rake", 36), ("Rake", 58))}[WHO]
    for clip_, frame in shots:
        view.pose(clip_, frame + 1)
        for tag_, yaw in (("a", 32), ("b", 215)):
            view.shot(f"r_{WHO}_{clip_}_{frame:02d}{tag_}", yaw, (0, .12, .95), 2.35, .30)
