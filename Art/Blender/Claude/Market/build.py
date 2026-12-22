"""Claude's Saltcoast market: the street from the Overlook's gate to the salt gate, z 308 to 341.

Modelled toward docs/gameplay/41-saltcoast-market.png and docs/gameplay/saltcoast/01-market.png.
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
The floor plan (street x 4 to 18, steps at z 332.9, landing at y 0.75, gate at z 340) follows
Art/Blender/Saltcoast/Market/README.md; none of its models are used or changed.

Coordinates are Unity's own (x east, y up, z north, metres). Big modules are placed at the origin:
  SM_Street    paving, kerb and bollards, steps and landing      SM_Houses   the row of shops on the west side
  SM_Gate      the salt gate, its walls and banners              SM_Pans     salt pans and quay walls past the harbour
  SM_Plants    flowers, leaves, petals, weeds                    SM_Water    the harbour, 1.5 m below the quay
  SM_Town      houses above the street and beyond the pans
Pieces with their origin on the ground, placed by placement.json (see goods.py):
  SM_StallFish, SM_StallSalt, SM_Cart, SM_Table, SM_Baskets, SM_Barrels, SM_Pot, SM_Boat, SM_Winch, SM_Gull
A shop front, and every piece with a front, faces local -z.
"""
import sys, json
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
sys.path.insert(0, str(Path(__file__).resolve().parent))
from scenekit import *

ROOT = Path(__file__).resolve().parent
random.seed(41)
bpy.ops.wm.read_factory_settings(use_empty=True)
from parts import *
painted, leafy, water_mat = material("SM_painted", "ffffff"), material("SM_leafy", "ffffff"), material("SM_water", "1f8c93")
street, houses, gate, pans = (Module(n, painted) for n in ("SM_Street", "SM_Houses", "SM_Gate", "SM_Pans"))
plants, water, town = Module("SM_Plants", leafy), Module("SM_Water", water_mat), Module("SM_Town", painted)

# ---- the row of shops -----------------------------------------------------------------------------------------------
fishmonger = shop(houses, (4, 0, 309.8), 8.6, 6.6, 4.3, 2.4, chimney=(1.6, 2.2))
for x, y in ((1.2, 3.1), (3.0, 3.1), (6.9, 3.1)):
    window(fishmonger, x, y, box_=x > 5)
door(fishmonger, 7.55, 1.05, 2.25)
lantern(fishmonger, 6.65, 2.0)
window(Spot(houses, (.6, 0, 309.8)), 0, 2.7)   # on the gable, facing the Overlook
bare(fishmonger, (0, 0, 0), (1, 0, 0), ((.7, .5), (5.6, 2.9), (6.1, .5), (4.4, 3.6)))
bare(Spot(houses, (4, 0, 309.8)), (-6.6, 0, 0), (1, 0, 0), ((1.0, 1.2), (4.6, .8), (5.0, 3.4), (2.4, 3.2)))
weaver = shop(houses, (4, 0, 318.7), 6.2, 5.6, 3.5, 2.5, turned=True)
door(weaver, 4.65, 1.15, 2.4)
window(weaver, 3.1, 4.05, .7, .9, shutters=False)
bare(weaver, (0, 0, 0), (1, 0, 0), ((5.5, .5), (.5, 2.6), (3.9, 2.8)))
chandler = shop(houses, (4, 0, 325.2), 7.4, 6.4, 5.0, 2.2, chimney=(5.8, 2.6))
for x, y in ((1.3, 3.7), (3.6, 3.7), (5.9, 3.7), (5.9, 1.6)):
    window(chandler, x, y, .66, .95, box_=y > 3)
door(chandler, 1.6, 1.2, 2.45)
lantern(chandler, 2.65, 2.2)
bare(chandler, (0, 0, 0), (1, 0, 0), ((.4, 2.9), (4.4, .5), (6.9, 2.6), (2.6, 2.9)))
bare(chandler, (0, 0, 6.4), (0, 0, -1), ((4.2, 3.9), (5.2, 5.0)))
Spot(houses, (4, 0, 318.35), -90).box((.2, 1.5, 2.4), (.6, 3.0, 4.6), LIME[1], bevel=.03)

# ---- paving, kerb, bollards ----------------------------------------------------------------------------------------------
damp = lambda p: (.45 - min(p.x - 4, 18.2 - p.x)) / .8
paving([(3.8, 308.15), (18.3, 308.15), (18.3, 333.0), (3.8, 333.0)], False, tints=PAVE, size=(.5, 1.9), askew=10, module=street, damp=damp)
BED = DIRT.lerp(QUOIN[1], .35)
street.add([V((3.6 + 14.9 * i / 15, -.075, 308 + 25.4 * k / 26)) for k in range(27) for i in range(16)],
           [[k * 16 + i, (k + 1) * 16 + i, (k + 1) * 16 + i + 1, k * 16 + i + 1] for k in range(26) for i in range(15)], [BED] * 390)
z = 309.7
while z < 333.3:
    # The kerb along the water.
    d = min(random.uniform(.8, 1.35), 333.4 - z)
    stone(street, (18.42, .12, z + d / 2), (.62 * random.uniform(.95, 1.04), .48, d * .975), random.uniform(-1, 1), rough=.03, chips=random.choice((0, 1, 1, 2)), tint=random.choice(QUOIN), bevel=.035, moss=.05)
    z += d
for x, w in ((8.68, 1.36), (10.02, 1.28), (11.33, 1.30)):
    # The threshold, worn round, between the two pavings.
    stone(street, (x, -.105, 307.98), (w * .985, .28, .66), random.uniform(-.5, .5), rough=.02, chips=1, tint=random.choice(QUOIN), bevel=.04)
BOLLARDS = (311.4, 316.0, 320.8, 325.4, 330.0)
for z in BOLLARDS:
    s = Spot(street, (18.42, .36, z))
    for a, b, ra, rb, k in ((0, .07, .34, .32, 1.), (.06, .56, .25, .21, 1.25), (.54, .66, .29, .30, 1.3), (.66, .76, .28, .13, 1.45)):
        s.tube((0, a, 0), (0, b, 0), ra, rb, IRON * k, n=12, bevel=0 if b == .56 else .02, ao=.2 if b == .56 else 0)
    for level in range(3):
        s.coil((0, .13 + level * .075, 0), .285 - .012 * level, .045, 10)
line = Spot(street)
for z0, z1, sag in zip(BOLLARDS, BOLLARDS[1:], (.42, .55, .38, .5)):
    line.rope((18.70, .62, z0 + .1), (18.70, .62, z1 - .1), sag, .035, 10)
for z in (313.2, 322.6):
    # A free end thrown over the edge.
    line.rope((18.4, .37, z), (18.80, .30, z + .25), .02, .035, 3)
    line.rope((18.80, .30, z + .25), (18.84, -1.6, z + .3), 0, .035, 6)
for cx, cz in ((17.4, 326.4), (16.9, 310.6)):
    for level, r in enumerate((.36, .33, .26, .17)):
        line.coil((cx, .045 + level * .05, cz), r, .042, 12)

# ---- steps, landing and the walls beside them -------------------------------------------------------------------------------
for k in range(5):
    x = 9.0
    while x < 14.9:
        w = random.uniform(1.5, 2.4)
        w = 15 - x if 15 - x - w < .7 else w
        stone(street, (x + w / 2, .15 * (k + 1) - .16, 332.9 + .32 * k + .2), (w * .985, .32, .42), random.uniform(-.4, .4), rough=.018, chips=random.choice((0, 0, 1)), tint=random.choice(QUOIN) * random.uniform(.94, 1.03), bevel=.028, ao=.18)
        x += w
paving([(9, 334.42), (15, 334.42), (15, 340.4), (9, 340.4)], True, tints=PAVE, size=(.5, 1.7), askew=6, module=Moved(street, (0, .75, 0)), damp=lambda p: -1)
street.add([V((x, .67, z)) for z in (334.3, 341) for x in (9, 15)], [[0, 2, 3, 1]], [BED])
def cap(at, size, yaw=0.):
    stone(street, at, size, yaw + random.uniform(-.6, .6), rough=.012, chips=0, tint=QUOIN[2] * 1.03, bevel=.03, ao=0)
for x in (8.7, 15.3):
    # Stepped cheek walls with broad caps for the flowerpots.
    for z0, z1, top in ((332.55, 334.0, .62), (334.0, 339.7, 1.28)):
        z = z0
        while z < z1 - .1:
            d = min(random.uniform(.6, .95), z1 - z)
            y = 0
            while y < top - .05:
                h = min(random.uniform(.3, .42), top - y)
                stone(street, (x, y + h / 2 - .02, z + d / 2), (.62, h * .97, d * .97), random.uniform(-1, 1), rough=.02, chips=random.choice((0, 1)), tint=random.choice(LIME + QUOIN), bevel=.03, moss=.06 if y == 0 else 0)
                y += h
            cap((x, top + .07, z + d / 2), (.78, .17, d * .985))
            z += d
for x0, x1, tall in ((4.0, 8.45, .85), (15.55, 18.2, .62)):
    # Low walls close the sides of the street.
    wall(street, (x0, 0, 333.25), (x1, 0, 333.25), tall, deep=.5, tints=LIME + QUOIN, course=.34, broken=.2, long=(.5, .85), bevel=.03)
    at = x0
    while at < x1 - .1:
        w = min(random.uniform(.7, 1.1), x1 - at)
        cap((at + w / 2, tall + .05, 333.25), (w * .98, .16, .64))
        at += w
for k in range(11):
    # The stair to the upper town, behind the low wall.
    for x, w in ((5.3, 1.9), (7.05, 1.6)):
        stone(street, (x + random.uniform(-.03, .03), .24 * k + .06, 334.3 + .52 * k), (w, .36, .62), rough=.02, chips=random.choice((0, 1)), tint=random.choice(QUOIN) * random.uniform(.92, 1.0), bevel=.03)

paving([(15.55, 333.5), (17.25, 333.5), (17.25, 340.2), (15.55, 340.2)], True, tints=PAVE, size=(.5, 1.2), askew=6, module=street, damp=lambda p: .1)
street.add([V((x, -.075, z)) for z in (333.3, 340.6) for x in (15.4, 17.4)], [[0, 2, 3, 1]], [BED])
# Earth behind the low wall and under the steps, so no sea shows between the stones.
street.add([V((x, -.075, z)) for z in (333.0, 341.0) for x in (2.6, 8.9)], [[0, 2, 3, 1]], [BED])
street.add([V((x, y, z)) for y, z in ((-.06, 332.9), (.69, 334.5)) for x in (8.9, 15.1)], [[0, 2, 3, 1]], [BED])
box(street, (8.12, .6, 336.9), (.6, 1.3, 6.6), tint=LIME[1], bevel=.03)
PLANTER = (17.15, 317.2, 319.0)   # x, and from z to z: a whitewashed box of flowers by the water
z = PLANTER[1]
while z < PLANTER[2] - .1:
    d = min(random.uniform(.5, .8), PLANTER[2] - z)
    for level in (0, 1):
        stone(street, (PLANTER[0], .17 + .34 * level, z + d / 2), (.92, .34, d * .98), random.uniform(-1, 1), rough=.02, chips=random.choice((0, 1)), tint=random.choice(LIME), bevel=.035, moss=.08 if level == 0 else 0)
    z += d

# ---- the salt gate -------------------------------------------------------------------------------------------------------------
g, CX, FRONT, OPENING, LAND = Spot(gate), 12., 340.0, 2.15, .75
SPRING, TOP = LAND + 2.7, 7.3
def underside(x):
    d = abs(x - CX)
    return SPRING + math.sqrt(max(0, OPENING ** 2 - d * d)) if d < OPENING else -.05
def limewash(x0, x1, foot, count):
    """The gate's face from x0 to x1, up from foot(x)."""
    points, tints = [], []
    for i in range(count + 1):
        x = x0 + (x1 - x0) * i / count
        low = foot(x)
        for j in range(13):
            y = low + (TOP - low) * j / 12
            n = noise.noise(V((x * .6, y * .8, 5)))
            points.append(V((x, y, FRONT)))
            tints.append(LIME[0].lerp(QUOIN[1], max(0, .7 - y) * .5 + max(0, n) * .3) * (.95 + n * .08))
    faces = [[i * 13 + j, i * 13 + j + 1, (i + 1) * 13 + j + 1, (i + 1) * 13 + j] for i in range(count) for j in range(12)]
    gate.add(points, faces, [[tints[k] for k in f] for f in faces])
limewash(4.0, CX - OPENING, lambda x: -.05, 11)
limewash(CX + OPENING, 17.0, lambda x: -.05, 6)
limewash(CX - OPENING, CX + OPENING, lambda x: max(SPRING, underside(x)), 24)
for x0, x1 in ((4.0, CX - OPENING), (CX + OPENING, 17.0)):
    g.box(((x0 + x1) / 2, TOP / 2, FRONT + .95), (x1 - x0, TOP, 1.8), LIME[1] * .92, bevel=0, ao=0)
g.box((CX, (SPRING + OPENING + TOP) / 2 + .1, FRONT + .95), (OPENING * 2, TOP - SPRING - OPENING - .2, 1.7), LIME[1] * .92, bevel=0, ao=0)
quoins(g, 16.85, FRONT + .1, TOP)
arch_at = lambda a, r, z: V((CX + cos(a) * r, SPRING + sin(a) * r, z))
for k in range(16):
    # A brass-clad arch in sixteen plates, with a strap over every other joint.
    a0, a1 = pi * k / 16, pi * (k + 1) / 16
    g.hull([arch_at(a, r, FRONT + dz) for a in (a0 + .01, a1 - .01) for r in (OPENING - .02, OPENING + .34) for dz in (-.16, .3)], BRASS * random.uniform(.88, 1.08), bevel=.025, ao=0, edge=.3)
    if k % 2:
        g.hull([arch_at(a, r, FRONT + dz) for a in (a0 - .035, a0 + .035) for r in (OPENING - .05, OPENING + .40) for dz in (-.21, .0)], BRASS_LIT, bevel=.015, ao=0, edge=.2)
for side in (-1, 1):
    x, y = CX + side * (OPENING + .16), LAND
    while y < SPRING - .05:
        h = min(.9, SPRING - y)
        g.box((x, y + h / 2, FRONT + .07), (.36, h * .985, .46), BRASS * random.uniform(.9, 1.06), bevel=.025, ao=.1, edge=.3)
        g.box((x, y + .03, FRONT + .04), (.44, .1, .50), BRASS_LIT, bevel=.015, ao=0)
        y += h
    for y, w in ((2.0, .95), (4.4, 1.1)):
        # Hinge plates let into the wall, riveted.
        x = CX + side * (OPENING + .55 + w / 2)
        g.box((x, y, FRONT - .05), (w, .42, .14), BRASS, bevel=.025, ao=0, edge=.3)
        g.box((x, y, FRONT - .13), (w * .8, .12, .04), BRASS_LIT, bevel=.01, ao=0)
        for dx in (-.38, .38):
            for dy in (-.13, .13):
                g.tube((x + dx * w, y + dy, FRONT - .11), (x + dx * w, y + dy, FRONT - .16), .04, .03, BRASS_LIT, n=7, bevel=0, ao=0)
for side in (-1, 1):
    # Brass beams from the crest, strapped to the wall.
    g.tube((CX + side * .8, SPRING + OPENING + .72, FRONT - .16), (CX + side * 2.75, SPRING + OPENING + .72, FRONT - .16), .10, .10, BRASS, n=8, bevel=.015, ao=0)
    for dx in (1.35, 2.35):
        g.box((CX + side * dx, SPRING + OPENING + .72, FRONT - .12), (.2, .42, .34), BRASS_LIT, bevel=.03, ao=0, edge=.2)
over = Spot(gate, (0, 2.64, FRONT))   # a door at the head of the side stair
door(over, 6.2, 1.1, 2.3)
lantern(over, 7.25, 1.75)
CREST_AT = (CX, SPRING + OPENING + .62, FRONT)
disc(g, CREST_AT, .92, -.08, BRASS * .92, .16, edge=.35)
disc(g, CREST_AT, .74, -.22, lin("5a4636"), .05)
for k in range(12):
    a = 2 * pi * k / 12
    p = (CX + cos(a) * .83, CREST_AT[1] + sin(a) * .83)
    g.tube((*p, FRONT - .23), (*p, FRONT - .28), .045, .035, BRASS_LIT, n=7, bevel=0, ao=0)
vee(g, CREST_AT, .72, -.26, BRASS_LIT)
for side in (-1, 1):
    # Striped banners on brass rods.
    x, y0, cols, down = CX + side * 3.75, 6.35, 10, 8
    g.pole((x - .72, y0, FRONT - .22), (x + .72, y0, FRONT - .22), .045, BRASS)
    for dx in (-.74, .74):
        g.lump((x + dx, y0, FRONT - .22), .09, BRASS_LIT, squash=1, bevel=0, ao=0)
        g.box((x + dx * .8, y0 + .08, FRONT - .1), (.09, .22, .26), BRASS, bevel=.012, ao=0)
    at = lambda i, j: V((x - .56 + 1.12 * i / cols, y0 - .02 - 2.75 * j / down - (.32 * (1 - abs(i / cols * 2 - 1)) if j == down else 0), FRONT - .20 - .05 * sin(i * 1.5 + j * .5) * min(1, j / 3)))
    faces = [[j * (cols + 1) + i, j * (cols + 1) + i + 1, (j + 1) * (cols + 1) + i + 1, (j + 1) * (cols + 1) + i] for j in range(down) for i in range(cols)]
    gate.add([at(i, j) for j in range(down + 1) for i in range(cols + 1)], faces,
             [(NAVY if (i // 2) % 2 == 0 else SAIL) * (1 - .12 * j / down + (.05 if i % 2 else -.03)) for j in range(down) for i in range(cols)])
BARS = [CX - OPENING + .24 + k * (2 * OPENING - .48) / 8 for k in range(9)]
for k, x in enumerate(BARS):
    # The portcullis, down.
    top = underside(x) + .1
    g.box((x, (LAND + top) / 2, FRONT + .45), (.10, top - LAND, .10), BRASS * .72 if k % 2 else IRON * 1.2, bevel=.012, ao=.15)
    g.hull([V((x + dx, LAND + .16, FRONT + .45 + dz)) for dx in (-.07, .07) for dz in (-.07, .07)] + [V((x, LAND - .02, FRONT + .45))], IRON * 1.3, bevel=0, ao=0)
for y in (LAND + .7, LAND + 1.55, LAND + 2.4, LAND + 3.25, LAND + 4.05):
    half = OPENING - .05 if y < SPRING else math.sqrt(max(0, OPENING ** 2 - (y - SPRING) ** 2)) - .05
    g.box((CX, y, FRONT + .42), (half * 2, .12, .12), BRASS * .8, bevel=.012, ao=0)
    for x in BARS:
        if abs(x - CX) < half:
            g.tube((x, y, FRONT + .37), (x, y, FRONT + .31), .05, .035, BRASS_LIT, n=6, bevel=0, ao=0)
# The street beyond, in shade.
g.box((CX, .70, 345.5), (5.4, .1, 11), QUOIN[1] * .55, bevel=0, ao=0)
for side in (-1, 1):
    g.box((CX + side * 3.0, 3.0, 346), (.5, 5.0, 9), LIME[1] * .42, bevel=0, ao=0)
    for z in (343.6, 347.4):
        g.hull([V((CX + side * x, y - dy, z + dz)) for x, y in ((2.75, 3.1), (1.5, 2.55)) for dy in (0, .08) for dz in (-1.1, 1.1)], (NAVY if z < 345 else SAIL) * .55, bevel=0, ao=0)
        g.box((CX + side * 2.1, 1.2, z), (.9, .85, 1.8), TIMBER[1] * .6, bevel=0, ao=0)
g.box((CX, 3.0, 351), (6, 5, .4), lin("5a5c78"), bevel=0, ao=0)
for k in range(15):
    # A coping along the top, with slates behind it.
    g.stone((4.15 + .95 * k, TOP + .1, FRONT + .6), (.93, .24, 1.9), rough=.02, chips=0, tint=QUOIN[2], bevel=.03, ao=0)
slates(g, (3.7, TOP + .95, FRONT + 1.0), (17.4, TOP + .95, FRONT + 1.0), (0, -.75, -1.3), 3)
bare(g, (4, 0, FRONT - .02), (1, 0, 0), ((3.7, 3.3), (11.4, 5.4), (12.0, 3.0), (.4, 5.6)))

# ---- harbour walls and salt pans ------------------------------------------------------------------------------------------------
def quay_wall(a, b, top):
    """Big weedy blocks down to the water."""
    a, b = V(a), V(b)
    length, d = (b - a).length, (b - a).normalized()
    yaw = degrees(math.atan2(d.x, d.z)) + 90
    for level in range(6):
        y, at = top - .52 * level - .26, -random.uniform(0, .5)
        while at < length:
            w = random.uniform(.9, 1.5)
            p = a + d * min(length, max(0, at + w / 2))
            wet = y < WATER_LEVEL + .55
            tint = random.choice(QUOIN) * (1 - .10 * level)
            stone(pans, (p.x, y, p.z), (w * .97, .5, .8), yaw + random.uniform(-1, 1), rough=.03, chips=random.choice((0, 1, 2)), tint=tint.lerp(MOSS, .35) if wet else tint, bevel=.035, moss=.3 if wet else .04)
            at += w
quay_wall((18.8, 0, 334.4), (34.2, 0, 334.4), .30)
quay_wall((33.9, 0, 309.6), (33.9, 0, 334.6), .12)
quay_wall((18.8, 0, 309.6), (34, 0, 309.6), .02)
for z in (314, 320, 326.5):
    s = Spot(pans, (33.9, .12, z))
    s.tube((0, 0, 0), (0, .6, 0), .24, .22, IRON * 1.2, n=10, bevel=.02, ao=.1)
    s.tube((0, .56, 0), (0, .72, 0), .30, .2, IRON * 1.4, n=10, bevel=.02, ao=0)
BRINE = [lin(h) for h in ("bcd0e6", "c9c8e6", "a9c6dc", "d6cde6")]
def pan(x0, x1, z0, z1, y, salt):
    """One bed: brine or crust inside a low kerb of blocks."""
    points, tints, tint = [], [], random.choice(BRINE)
    for j in range(8):
        for i in range(8):
            x, z = x0 + (x1 - x0) * i / 7, z0 + (z1 - z0) * j / 7
            n = noise.noise(V((x * .9, 2, z * .9))) + .5 * noise.noise(V((x * 2.3, 7, z * 2.3)))
            crust = max(0, min(1, (n + (.75 if salt else -.12)) * 2.2))
            points.append(V((x, y + .04 * crust, z)))
            tints.append(tint.lerp(SALT, crust) * random.uniform(.98, 1.02))
    faces = [[j * 8 + i, (j + 1) * 8 + i, (j + 1) * 8 + i + 1, j * 8 + i + 1] for j in range(7) for i in range(7)]
    pans.add(points, faces, [[tints[k] for k in f] for f in faces])
    for _ in range(random.randint(1, 3) if salt else 0):
        x, z, r = random.uniform(x0 + .9, x1 - .9), random.uniform(z0 + .9, z1 - .9), random.uniform(.45, .95)
        tall = r * random.uniform(.62, .78)
        hull(pans, ring_points((x, y, z), (x, y + tall * .5, z), r, r * .52, 11, spin=random.random()) + [V((x + r * .05, y + tall, z))], SALT, bevel=0, ao=.22, jitter=.03)
def rim(a, b, top, tall=.42):
    """A single course of pale blocks."""
    a, b = V(a), V(b)
    length, d, at = (b - a).length, (b - a).normalized(), 0
    while at < length - .05:
        w = min(random.uniform(.55, .95), length - at)
        p = a + d * (at + w / 2)
        stone(pans, (p.x, top - tall / 2, p.z), (w * .97, tall, .46), degrees(math.atan2(d.x, d.z)) + 90, rough=.02, chips=random.choice((0, 0, 1)), tint=random.choice(QUOIN) * 1.03, bevel=.03, ao=.14)
        at += w
TIERS, SPLIT = ((334.9, 340.6, .42), (341.2, 347.2, 1.15), (347.8, 354.4, 1.9)), (17.4, 21.8, 26.0, 30.4, 34.6)
for t, (z0, z1, top) in enumerate(TIERS):
    for k, (x0, x1) in enumerate(zip(SPLIT, SPLIT[1:])):
        pan(x0, x1, z0, z1, top - .16, (k + (t == 1)) % 2 == 0)
        if k:
            rim((x0, 0, z0), (x0, 0, z1), top)
    rim((SPLIT[0], 0, z0 - .2), (SPLIT[-1], 0, z0 - .2), top, .62 if t == 0 else .95)
    rim((SPLIT[0], 0, z0), (SPLIT[0], 0, z1), top, .7)
    for k in range(4 if t else 0):
        # Steps from tier to tier.
        stone(pans, (24.0, top - .73 + .19 * k, z0 - 1.0 + .24 * k), (1.5, .24, .34), rough=.015, chips=0, tint=QUOIN[2], bevel=.025)
wall(pans, (16.6, 1.2, 354.9), (35, 1.2, 354.9), 2.4, deep=.8, tints=LIME + QUOIN, course=.42)

# ---- the town above and beyond -----------------------------------------------------------------------------------------------------
above = shop(town, (-5.2, 0, 335.6), 8.9, 6.5, 6.4, 2.3, chimney=(2.0, 2.4), yaw=0)
for x in (2.2, 4.6, 7.4):
    window(above, x, 5.1, .7, 1.0)
bare(above, (0, 0, 0), (1, 0, 0), ((5.8, 5.4), (3.0, 3.6), (7.9, 3.8)))
side = Spot(town, (3.74, 0, 335.6), -90)   # its wall over the side stair
window(side, 2.4, 5.1, .7, 1.0, box_=True)
bare(side, (0, 0, 0), (1, 0, 0), ((3.6, 4.6), (.9, 3.2), (4.2, 2.6)))
far = shop(town, (-14.5, 0, 329.5), 8.2, 6.5, 4.6, 2.3, yaw=0)
for x in (2.0, 4.4, 6.6):
    window(far, x, 3.4, .7, 1.0)
for x, z, wide, deep, tall, roof in ((17.5, 357.0, 5.2, 5, 3.6, "slate"), (23.2, 358.2, 4.4, 5, 4.6, "dome"), (28.2, 356.8, 5.6, 5, 3.4, "slate"), (34.5, 358.0, 5.0, 5, 4.4, "flat"), (40.0, 356.6, 5.4, 5, 3.8, "slate")):
    # White houses beyond the pans, half lost in the haze.
    s = Spot(town, (x, 1.6, z))
    plaster(s, (0, 0, 0), (1, 0, 0), wide, tall)
    s.box((wide / 2, tall / 2, deep / 2 + .02), (wide, tall, deep - .02), LIME[1] * .95, bevel=0, ao=0)
    for k in range(2):
        s.box((wide * (.3 + .4 * k), tall * .55, -.02), (.62, .95, .08), DARK, bevel=0, ao=0)
        s.box((wide * (.3 + .4 * k) + .46, tall * .55, -.05), (.30, 1.0, .06), DOOR, bevel=.01, ao=0)
    if roof == "slate":
        slates(s, (-.25, tall + 1.6, 2.4), (wide + .25, tall + 1.6, 2.4), (0, -1.75, -2.7), 6, across=.6)
    elif roof == "dome":
        s.box((wide / 2, tall + .1, deep / 2), (wide + .3, .24, deep + .3), QUOIN[2], bevel=.03, ao=0)
        s.hull([V((wide / 2 + cos(a) * cos(b) * 1.75, tall + .2 + sin(b) * 1.75, deep / 2 + sin(a) * cos(b) * 1.75)) for a in [2 * pi * k / 14 for k in range(14)] for b in (0, .35, .7, 1.05, 1.35)], SLATE[1], bevel=0, ao=.1)
    else:
        s.box((wide / 2, tall + .1, deep / 2), (wide + .3, .3, deep + .3), QUOIN[2], bevel=.03, ao=0)
        s.box((wide / 2, tall + .9, deep / 2 + .6), (wide * .55, 1.5, 2.4), LIME[0], bevel=.03, ao=.1)
def cypress(x, y, z, tall):
    for k in range(4):
        a, b = k / 4.6, (k + 1.35) / 4.6
        r = tall * .15 * (.75, 1., .86, .5)[k]
        tube(town, (x, y + tall * a, z), (x + random.uniform(-.05, .05), y + tall * min(1.05, b), z), r, r * (.72 if k < 3 else .05), IVY[2] * random.uniform(.62, .8), n=9, bevel=0, ao=.25, jitter=.12)
for x, y, z, tall in ((-6.6, 0, 334.2, 7.6), (-7.9, 0, 336.0, 6.4), (22.3, 1.6, 356.6, 5.0), (27.6, 1.6, 356.4, 4.2), (33.9, 1.6, 356.8, 5.2), (39.5, 1.6, 356.0, 4.4), (-1.2, 0, 334.6, 5.2)):
    cypress(x, y, z, tall)
town.add([V((x, 1.62, z)) for z in (355.0, 366.0) for x in (15.0, 48.0)], [[0, 2, 3, 1]], [GRASS[1]])

# ---- the harbour -----------------------------------------------------------------------------------------------------------------
BOATS = ((21.9, 315.6, 4, 1.), (23.6, 326.6, 176, 1.), (29.6, 319.8, 24, .9))
points, colors, uvs = [], [], []
xs, zs = [18.5 + .62 * k for k in range(26)], [309.6 + .62 * k for k in range(41)]
for z in zs:
    for x in xs:
        edge = min(x - 18.8, 33.6 - x, z - 309.9, 334.0 - z)
        surf = max(0, 1 - edge / .9) * .75
        for bx, bz, _, k in BOATS:
            d = math.hypot((x - bx) / (1.8 * k), (z - bz) / (4.6 * k))
            surf = max(surf, 1.4 - d if d < 1.25 else 0)
        swell = max(0, noise.noise(V((x * .8, 21, z * .8)))) * .45
        points.append(V((x, WATER_LEVEL + noise.noise(V((x * .5, 20, z * .5))) * .05, z)))
        colors.append(V((max(.04, min(1, surf * .8 + swell * .4)), .22, 0)))
        uvs.append((z * .5, x * .46 + z * .06))
n = len(xs)
faces = [[k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1] for k in range(len(zs) - 1) for i in range(n - 1)]
water.add(points, faces, [[colors[k] for k in f] for f in faces], uvs)

import goods
pieces = goods.make(painted)

# ---- everything that grows --------------------------------------------------------------------------------------------------------
WHITE_BLOOM = [lin("fbf6ee"), lin("f3e6e4"), lin("fffdf7")]
def foliage(p, up, lit, bloom, tints, petal=(.085, .14)):
    """A flower or a leaf."""
    if bloom:
        flower(plants, p, random.uniform(*petal), up, random.choice(tints) * lit, cup=.35, both=True)
    else:
        u = up.cross(V((0, 0, 1))).normalized()
        leaf(plants, p, u, up.cross(u), random.uniform(.09, .16), .6, random.choice(IVY) * lit)
ball = lambda: V([random.gauss(0, 1) for _ in range(3)]).normalized()
def bush(at, size, leaves, blooms, tints=MAGENTA, core=True, petal=(.085, .14)):
    """A mound of leaves with flowers on the side the camera sees."""
    at, size = V(at), V(size)
    grow = lambda d, k: at + V((d.x * size.x, d.y * size.y, d.z * size.z)) * k
    if core:
        hull(plants, [grow(ball(), .80) for _ in range(18)], (tints[2] if blooms > leaves * 1.8 else IVY[2]) * .55, bevel=0, ao=.25)
    for k in range(leaves + blooms):
        d = ball()
        d = V((d.x, abs(d.y) if random.random() < .7 else d.y, -abs(d.z) if random.random() < .75 else d.z))
        lit = .74 + .36 * max(0, d.y) + random.uniform(-.06, .10)
        foliage(grow(d, random.uniform(.88, 1.14)), (d + V((random.uniform(-.4, .4), .35, random.uniform(-.5, .1)))).normalized(), lit, k >= leaves, tints, petal)
def trail(a, b, drop, spread, count, share=.66, tints=MAGENTA, out=(0, 0, -1)):
    """A plant grown along a-b, hanging down a wall."""
    a, b, out = V(a), V(b), V(out)
    for _ in range(count):
        t, fall = random.random(), abs(random.gauss(0, .5))
        p = a.lerp(b, t) + V((0, random.uniform(0, .22) - fall * drop * (.6 + .6 * abs(sin(t * 7))), 0)) + out * random.uniform(.04, spread)
        foliage(p, (out + V((random.uniform(-.6, .6), random.uniform(.2, 1.1), random.uniform(-.6, .3)))).normalized(), random.uniform(.78, 1.12) - fall * .1, random.random() < share, tints)
EAST = (1, 0, 0)
# The big bougainvillea over the first shop's corner and roof, others on the row and the gate.
for at, size, leaves, blooms in (((4.05, 4.4, 310.3), (.75, .75, .9), 90, 190), ((3.7, 5.0, 311.6), (.8, .45, .9), 60, 130), ((4.1, 3.5, 309.75), (.6, .8, .45), 60, 120),
                                 ((4.0, 3.9, 318.5), (.6, .6, .7), 60, 130), ((4.05, 5.2, 325.4), (.7, .7, .7), 70, 150), ((4.0, 5.35, 331.9), (.6, .5, .9), 60, 120),
                                 ((6.1, 6.6, 339.8), (1.5, .7, .6), 120, 260), ((5.1, 5.4, 339.7), (.8, .9, .45), 70, 150), ((16.6, 7.0, 339.8), (.8, .5, .5), 60, 120),
                                 ((4.0, 4.75, 313.6), (.75, .4, 1.3), 80, 170), ((4.2, 2.5, 310.35), (.35, .9, .6), 50, 110), ((4.4, 6.9, 339.8), (.8, .6, .5), 50, 120), ((8.7, 7.2, 339.85), (.9, .35, .4), 50, 110),
                                 ((17.15, .92, 318.1), (.62, .42, 1.05), 90, 190), ((4.3, .75, 326.0), (.4, .7, .45), 50, 100), ((1.2, 6.5, 335.5), (1.4, .5, .5), 60, 140)):
    bush(at, size, leaves, blooms)
for a, b, drop, spread, count, out in (((4.1, 4.4, 310.0), (4.1, 4.4, 314.6), 2.2, .22, 420, EAST), ((4.1, 3.7, 317.9), (4.1, 3.5, 319.5), 1.9, .2, 170, EAST),
                                       ((4.1, 5.0, 325.3), (4.1, 5.0, 327.0), 2.0, .2, 170, EAST), ((4.1, 5.0, 331.0), (4.1, 5.0, 332.5), 2.4, .2, 170, EAST),
                                       ((4.2, 6.8, 339.95), (8.0, 6.9, 339.95), 2.2, .24, 420, (0, 0, -1)), ((4.1, 5.2, 339.95), (5.3, 5.2, 339.95), 2.4, .24, 170, (0, 0, -1)), ((17.65, .75, 317.3), (17.65, .75, 318.9), .7, .2, 60, EAST), ((16.65, .75, 317.3), (16.65, .75, 318.9), .7, .16, 70, (-1, 0, 0)), ((15.9, 6.9, 339.95), (17.0, 6.7, 339.95), 2.4, .2, 150, (0, 0, -1))):
    trail(a, b, drop, spread, count, out=out)
for z, y in ((316.7, 2.52), (326.5, 3.05), (328.8, 3.05), (331.1, 3.05)):
    bush((4.22, y, z), (.22, .20, .42), 26, 34, WHITE_BLOOM if z < 330 else MAGENTA, core=False, petal=(.07, .10))
# Pots: x, y, z, size, white
POTS = ((8.7, .79, 333.2, 1.05, 0), (15.3, .79, 333.2, 1.05, 0), (8.7, 1.45, 338.9, .95, 0), (15.3, 1.45, 338.9, .95, 0), (4.75, 0, 318.35, .85, 1), (4.7, 0, 332.4, 1.1, 0), (5.75, 0, 332.6, .8, 1), (4.65, 0, 324.75, .9, 1),
        (7.0, 0, 308.95, .8, 0), (13.1, 0, 309.0, .85, 1))
for x, y, z, k, white in POTS:
    bush((x, y + 1.10 * k, z), (.52 * k, .42 * k, .52 * k), 46, 62, WHITE_BLOOM if white else MAGENTA)
for x, z, r, count in ((5.2, 311.4, 1.3, 60), (16.0, 318.0, .8, 30), (5.2, 318.8, .9, 26), (8.6, 332.0, 1.0, 26), (15.4, 332.0, .9, 20), (5.4, 326.4, .9, 22), (10.5, 336.5, 1.6, 24)):
    # Petals blown over the stones.
    for _ in range(count):
        px, pz = x + random.gauss(0, r * .6), z + random.gauss(0, r * .7)
        y = .757 if 9 < px < 15 and pz > 334.5 else .012
        if px > 4.1 and not (332.7 < pz < 334.5):
            leaf(plants, V((px, y, pz)), V((1, 0, 0)), V((0, 0, 1)), random.uniform(.03, .055), .7, random.choice(MAGENTA))
for _ in range(150):
    # Weeds in the joints, thickest along the walls and the kerb.
    side = random.random()
    x = 4.3 + abs(random.gauss(0, .25)) if side < .4 else 17.9 - abs(random.gauss(0, .22)) if side < .72 else random.uniform(5, 17.5)
    tuft(plants, (x, -.02, random.uniform(309, 332.6)), random.uniform(.08, .24) * (.7 if side >= .72 else 1), random.randint(4, 7), (GRASS[3], GRASS[2]))
for _ in range(60):
    tier = random.choice(TIERS)
    tuft(plants, (random.uniform(17.5, 34), tier[2] - .02, tier[0] - .2 + random.uniform(-.2, .2)), random.uniform(.12, .3), 6, (GRASS[3], GRASS[2]))

# ---- where the single pieces stand -------------------------------------------------------------------------------------------------
def place(kind, x, z, yaw=0., scale=1., y=0.):
    return dict(kind="SM_" + kind, x=x, y=round(y, 3), z=z, yaw=yaw, scale=scale, pitch=0., roll=0.)
PLACED = [place("StallFish", 5.45, 314.6, -90), place("StallSalt", 5.45, 321.4, -90), place("Cart", 16.5, 320.6, 152), place("Table", 16.75, 313.4, -82), place("Baskets", 16.9, 329.4, 20), place("Baskets", 17.0, 332.0, 200, .9),
          place("Barrels", 5.0, 311.4, -70), place("Barrels", 5.1, 329.9, -110), place("Winch", 17.0, 337.6, 0, 1.05),
          place("Gull", 18.42, 316.0, 250, 1.1, 1.12), place("Gull", 18.45, 327.6, 120, 1.1, .36), place("Gull", 18.42, 309.95, 200, 1.1, .36), place("Gull", 1.8, 311.4, 60, 1.15, 4.3 + 2.4 * (2.2 / 3.3) + 1.40)]
PLACED += [place("Boat", x, z, yaw, k, WATER_LEVEL) for x, z, yaw, k in BOATS] + [place("Pot", x, z, random.uniform(0, 360), k, y) for x, y, z, k, _ in POTS]

modules = [street, houses, gate, pans, town, plants, water, *pieces]
objects = export(ROOT / "FBX", modules)
print("MARKET", {m.name: m.tris() for m in modules}, "total", sum(m.tris() for m in modules))
for name, least in (("SM_Street", 300), ("SM_Water", 300), ("SM_Pans", 250)):
    up = sum(p.area * (1 if p.normal.z > 0 else -1) for p in objects[name].data.polygons if abs(p.normal.z) > .8)
    assert up > least, f"{name} faces up: {up}"
(ROOT / "placement.json").write_text(json.dumps(dict(pieces=PLACED), indent=1), encoding="utf-8")
set_out(objects, PLACED)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "Market.blend"), compress=True)

if "preview" in sys.argv:
    preview(Path(sys.argv[sys.argv.index("preview") + 1]), (painted, leafy), water_mat, (
        ("m1_entry", 11, 314, 29, 20.5), ("m2_middle", 11, 322, 29, 20.5), ("m3_gate", 12, 332, 29, 20.5), ("m4_landing", 12, 337.5, 29, 20.5), ("m5_shops", 6, 316, 24, 9), ("m6_quay", 17, 322, 24, 12), ("m7_plan", 14, 326, 62, 44)))
