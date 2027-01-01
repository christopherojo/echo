"""The loose pieces of the Tangled Mile: what moves, breaks, opens or is found. Run by build.py, in its names.

Each lies round its own origin in the game's axes (x right, y up, z forward); what the pivot is and how it turns stands in layout.py.
"""
random.seed(4291)
def joints(m, nodes, lobes=4, veins=2, shoots=0, wraps=0, thread=1.6, lit=None):
    root(m, nodes, lobes=lobes, veins=veins, shoots=shoots, wraps=wraps, gold=lit or m, floor=-9, thread=thread)
def plate_ring(m, at, way, r, wide=.16, tint=None):
    """Plating that has grown round a root."""
    at, way = V(at), V(way).normalized()
    u = way.cross(V((0, 0, 1)) if abs(way.z) < .9 else V((1, 0, 0))).normalized()
    w = u.cross(way)
    for k in range(6):
        a, b = 2 * pi * (k + .06) / 6, 2 * pi * (k + .94) / 6
        hull(m, [at + way * e * wide / 2 + (u * cos(t) + w * sin(t)) * q for e in (-1, 1) for t in (a, (a + b) / 2, b) for q in (r, r * 1.22)], tint or random.choice(PLATING), bevel=.015, ao=.1)
def thorn(m, at, way, long, r, tint=None):
    at, way = V(at), V(way).normalized()
    tube(m, at, at + way * long, r, r * .12, tint or FROST, n=6, bevel=0, ao=0)

class Shaped:
    """Writes into a module after moving every point by a rule."""
    def __init__(self, module, rule):
        self.module, self.rule = module, rule
    def add(self, points, faces, colors, uvs=None):
        self.module.add([self.rule(V(p)) for p in points], faces, colors, uvs)
# ---- a snatcher: +x is where the lane is -----------------------------------------------------------------------------------------------------

m = piece("SnatcherBase", "painted", Soft)
joints(m, [(-1.5, -.9, .3, .2), (-.9, .1, .18, .34), (-.3, .3, 0, .38), (0, .3, 0, .33), (.16, .1, -.1, .2), (.3, -.5, -.2, .12)], shoots=2)
joints(m, [(-.7, -.6, -.9, .1), (-.4, .12, -.5, .2), (-.05, .24, 0, .22), (-.2, .1, .6, .17), (-.6, -.5, 1., .08)], lobes=3, veins=1)
joints(m, [(.5, -.5, .5, .06), (.2, .06, .34, .13), (-.1, .16, 0, .16)], lobes=2, veins=0)
plate_ring(m, (0, .32, 0), (0, 1, 0), .36, .2)
m = piece("SnatcherArm", "painted", Soft)
joints(m, [(0, -.12, 0, .3), (-.07, .3, .02, .33), (-.14, .75, 0, .28), (-.08, 1.2, 0, .24), (0, 1.5, 0, .2)], lobes=5, veins=3, wraps=1)
plate_ring(m, (-.1, .62, 0), (-.1, 1, 0), .3, .24); plate_ring(m, (-.06, 1.3, 0), (.15, 1, 0), .24, .16)
for y, r in ((.45, .1), (.9, .09)):
    thorn(m, (.14, y, .05), (1, .5, .2), .34, r); thorn(m, (.12, y + .18, -.1), (1, .4, -.5), .28, r * .85)
m = piece("SnatcherTip", "painted", Soft)
joints(m, [(0, -.1, 0, .2), (-.1, .35, 0, .22), (-.08, .8, 0, .17), (.1, 1.2, 0, .11), (.42, 1.5, 0, .03)], lobes=4, veins=2)
for z, s in ((.16, 1.), (-.16, 1.)):
    joints(m, [(-.08, .5, z * .5, .12), (-.1, .85, z * 2.2, .1), (.06, 1.15, z * 2.8, .07), (.34, 1.34, z * 2., .02)], lobes=2, veins=1)
for y in (.3, .62, .92):
    thorn(m, (.08, y, 0), (1, .35, random.uniform(-.3, .3)), .3, .085)
plate_ring(m, (-.08, .2, 0), (-.15, 1, 0), .22, .16)

# ---- the knot over the way: z the way one goes -----------------------------------------------------------------------------------------------

KNOT = []
def loop_(turns, flat, tall, wide, spin, r, lift=1.3):
    """One root that goes round and round inside the knot."""
    line = []
    for k in range(int(turns * 9) + 1):
        a = spin + k * 2 * pi / 9
        line.append((cos(a) * wide * (1 + .12 * sin(a * 1.7 + spin)), lift + sin(a * 1.0 + .3) * tall * (1 + .1 * cos(a * 2.3)), sin(a * flat + spin * 2) * .52, r * (1 + .2 * sin(k * .9))))
    return line
for args in ((1.5, 1.5, .95, 1.2, 0., .25), (1.3, 2., 1.05, .8, 1.3, .22), (1.4, 1., .7, 1.55, 2.4, .2), (1.2, 2.5, .9, 1., 3.9, .17)):
    KNOT.append(loop_(*args))
KNOT += [[(-3.1, -.7, .3, .26), (-2.4, .3, .1, .42), (-1.7, 1., -.1, .46), (-.8, 1.8, .1, .36), (.3, 2.4, 0, .28), (1.3, 1.9, .2, .22), (2., .9, .2, .18)], [(3.1, -.7, -.2, .28), (2.5, .4, 0, .44), (1.7, .7, .2, .46), (.9, 1.3, -.2, .36), (-.2, .6, -.3, .3), (-1.3, .3, 0, .24), (-2.2, -.4, .1, .18)],
         [(-2.8, -.6, -.5, .16), (-2., .9, -.5, .24), (-.8, .4, -.6, .26), (.5, .9, -.66, .24), (1.7, 1.7, -.4, .2), (2.5, 1.2, -.1, .12), (2.9, -.4, 0, .1)], [(-2.9, 2.5, .2, .06), (-2.3, 1.9, .2, .16), (-1.5, 1.6, .5, .22), (-.3, 1.1, .66, .25), (1., .5, .6, .22), (2., 1.3, .5, .18), (2.8, 2.3, .3, .06)]]
def knotted(m, bend=None, lit=None):
    """The whole knot; bend moves every point of its roots."""
    with own(77):
        for k, nodes in enumerate(KNOT):
            if bend:
                nodes = [(*bend(V(q[:3])), q[3]) for q in nodes]
            joints(m, nodes, lobes=3 if k < 4 else 5, veins=2, shoots=2 if k >= 4 else 0, thread=1.3)
        for (x, y, z), way, r in (((-1.9, .84, 0), (.7, .9, 0), .47), ((2.1, .55, .1), (-.9, .5, .2), .48), ((-.1, 2.24, 0), (1, .3, 0), .32)):
            p = bend(V((x, y, z))) if bend else V((x, y, z))
            plate_ring(m, p, way, r, .26)
        for x, y in ((-1.2, 1.5), (-.4, .5), (.7, 1.7), (1.5, 1.1), (.1, 1.9), (-1.9, 1.6)):
            p = V((x, y, -.55))
            thorn(m, bend(p) if bend else p, (random.uniform(-.5, .5), random.uniform(0, .6), -1), .42, .1)
knotted(piece("Knot", "painted", Soft))
def give(p):
    """A blow has hit its middle: it is thrown back there and hangs on by its feet."""
    k = clamp(1 - (p.x / 2.5) ** 2) * clamp((p.y + .2) / 1.4)
    return V((p.x * (1 + .05 * k), p.y * (1 - .16 * k), p.z + 1.1 * k))
knotted(piece("KnotBent", "painted", Soft), give)
m = piece("KnotBroken", "painted", Soft)
with own(78):
    for e, nodes in ((-1, KNOT[4][:4]), (1, KNOT[5][:3]), (-1, KNOT[6][:2] + [(-1.9, 1.6, -.4, .16)]), (1, [(3.1, 2.3, .3, .08), (2.5, 1.9, .4, .16), (2., 1.2, .5, .2)])):
        *_, a, b = nodes
        cutoff = V(b[:3]) if abs(b[0]) > 1.5 else V((e * 1.62, b[1] * .8, b[2]))
        path = nodes[:-1] + [(*cutoff, b[3])]
        joints(m, path, lobes=4, veins=1, shoots=1, thread=1.3)
        way = cutoff - V(a[:3])
        frayed(m, cutoff, way, b[3] * .9)
        lump(m, cutoff + way.normalized() * .05, b[3] * .42, CORE, squash=1, n=9, bevel=0, ao=0, jitter=.02)
m = piece("KnotPiece", "painted", Soft)
joints(m, [(-.5, 0, 0, .2), (-.2, .07, .04, .23), (.18, .04, -.04, .22), (.5, -.06, 0, .18)], lobes=4, veins=2, thread=1.4)
for e in (-1, 1):
    frayed(m, (e * .5, -.06 * (e > 0), 0), (e, -.2, 0), .18)
    lump(m, (e * .55, -.05 * (e > 0), 0), .1, CORE_LIT, squash=1, n=9, bevel=0, ao=0, jitter=0)
m = piece("KnotCore", "core")
lump(m, (0, 0, 0), .36, CORE, squash=1., n=16, bevel=.02, ao=0, jitter=.05)
for k in range(5):
    a = 2 * pi * k / 5
    lump(m, (cos(a) * .3, sin(a) * .3, -.08), .13, CORE_LIT, squash=1, n=8, bevel=0, ao=0, jitter=.03)

# ---- the two hammers: z towards the plate --------------------------------------------------------------------------------------------------------

AXLE = 1.05
m = piece("HammerPost")
for x in (-.62, .62):
    for z in (-.75, .75):
        box(m, (x, AXLE * .5, z * .52), (.24, 1.32, .24), pitch=-degrees(math.atan2(z * .8, AXLE)) * 1., tint=TIMBER[0], bevel=.03)
    box(m, (x, AXLE, 0), (.34, .4, .5), tint=random.choice(PLATING), bevel=.04)
    stone(m, (x, .08, .0), (.5, .3, 2.2), rough=.03, chips=1, tint=MASON[1], bevel=.05)
tube(m, (-.95, AXLE, 0), (.95, AXLE, 0), .12, .12, IRON, n=10, bevel=.02)
for e in (-1, 1):
    tube(m, (e * .84, AXLE, 0), (e * .96, AXLE, 0), .26, .24, GOLD.lerp(GREENED, .25), n=12, bevel=.03)
stone(m, (0, .12, -.9), (1.7, .4, .5), rough=.03, chips=1, tint=MASON[2], bevel=.05)
box(m, (0, .72, -.95), (1.5, .2, .24), tint=TIMBER[2], bevel=.03)                       # it leans on this while it is up
m = piece("Hammer")
tube(m, (0, -.45, 0), (0, 3.0, 0), .17, .14, TIMBER[1], n=10, bevel=.02)
tube(m, (-.3, 0, 0), (.3, 0, 0), .24, .24, IRON, n=12, bevel=.03)
for y in (.5, 1.3, 2.1):
    tube(m, (0, y, 0), (0, y + .14, 0), .2, .2, GOLD.lerp(GREENED, .35), n=10, bevel=.02)
tube(m, (0, 3.1, -.62), (0, 3.1, .5), .44, .5, TIMBER[3], n=14, bevel=.04)
tube(m, (0, 3.1, .44), (0, 3.1, .66), .56, .56, STEEL * 1.3, n=14, bevel=.05)                        # the face it strikes with
tube(m, (0, 3.1, -.74), (0, 3.1, -.58), .48, .48, STEEL * 1.2, n=14, bevel=.04)
tube(m, (0, 3.1, -.1), (0, 3.1, .08), .53, .53, GOLD_LIT.lerp(GREENED, .2), n=14, bevel=.03)
horn(m, (-.5, 3.12, -.2), .22, 90); horn(m, (.5, 3.12, -.2), .22, -90)
strand(m, [V((.16, .2, -.06)), V((-.1, .9, -.17)), V((.14, 1.6, -.1)), V((-.06, 2.3, -.16)), V((.1, 2.8, -.12))], [.05, .07, .06, .05, .04], ROOT_MID, 5)
box(m, (0, -.55, 0), (.6, .34, .5), tint=PLATING[1], bevel=.05)
m = piece("Plate")
tube(m, (0, -.2, 0), (0, .09, 0), 1.34, 1.28, STEEL * 1.25, n=24, bevel=.03)
tube(m, (0, .05, 0), (0, .12, 0), 1.12, 1.08, GOLD.lerp(GREENED, .2), n=24, bevel=.02)
tube(m, (0, .08, 0), (0, .135, 0), .94, .92, STEEL * 1.5, n=24, bevel=.02)
with own(5):
    horn(Put(Shaped(m, lambda p: V((p.x, .135 + (p.y - .15) * .12, p.z))), (0, .15, 0), 0, 90), (0, 0, 0), .55)       # beaten flat: one stands on it

# ---- gates --------------------------------------------------------------------------------------------------------------------------------------------

def leaf_gate(m, wide, tall, sign=.5):
    """A gate of iron bars and plates that sinks into the ground."""
    n = int(wide / .42)
    for k in range(n + 1):
        x = -wide / 2 + .09 + (wide - .18) * k / n
        box(m, (x, tall / 2, 0), (.12, tall, .12), tint=STEEL * random.uniform(1.1, 1.3), bevel=.02)
        tube(m, (x, tall, 0), (x, tall + .26, 0), .09, .01, GOLD_LIT.lerp(GREENED, .2), n=6, bevel=0)
    for y in (.3, tall * .5, tall - .25):
        box(m, (0, y, -.02), (wide, .2, .2), tint=GOLD.lerp(GREENED, .35), bevel=.03)
    for x in (-wide * .5 + .2, wide * .5 - .2):
        box(m, (x, tall / 2, 0), (.24, tall, .22), tint=random.choice(PLATING), bevel=.03)
    tube(m, (0, tall * .5, -.1), (0, tall * .5, -.2), sign * 1.25, sign * 1.25, STEEL * 1.4, n=20, bevel=.03)
    horn(m, (0, tall * .5, -.27), sign)
leaf_gate(piece("HammerGate"), 3.6, 3.1, .5)
leaf_gate(piece("ExitGate"), 4.5, 3.4, .6)
m = piece("StartGate")
for y in (.42, 1.02):
    box(m, (0, y, 0), (5.1, .16, .14), tint=TIMBER[2], bevel=.03)
for k in range(9):
    box(m, (-2.45 + 4.9 * k / 8, .68, .03), (.13, 1.36, .1), tint=TIMBER[1 + k % 2], bevel=.02)
for k in range(8):
    box(m, (-2.14 + 4.28 * k / 7, 1.02, -.09), (.3, .2, .04), tint=(CRIMSON, PAVE[2])[k % 2], bevel=.01, ao=0)
m = piece("StartLamp", "light")
lump(m, (0, 0, 0), .21, WHITE, squash=1.15, n=12, bevel=0, ao=0, jitter=0)

def seal(name, metal):
    """A medal as broad as a wheel: a notched rim, a wreath, the couriers' horn. It looks south."""
    m = piece(name)
    plain_, lit, dark = metal
    n = 24
    for k in range(n):
        a, b = 2 * pi * (k + .05) / n, 2 * pi * (k + .95) / n
        hull(m, [V((cos(t) * r, sin(t) * r, z)) for t in (a, b) for r, z in ((.5, .07), (.5, -.1), (.63 + .03 * (k % 2), .07), (.63 + .03 * (k % 2), -.07))], plain_ if k % 2 else lit, bevel=.01, ao=0, jitter=.03)
    tube(m, (0, 0, .06), (0, 0, -.04), .52, .52, dark, n=n, bevel=0, ao=0)
    for k in range(16):
        a = pi * .5 + (k // 2 + .8) * pi / 9 * (1 if k % 2 else -1)
        c, d = V((cos(a) * .41, sin(a) * .41, -.06)), V((-sin(a), cos(a), 0)) * (1 if k % 2 == 0 else -1)
        s = d.cross(V((0, 0, 1)))
        hull(m, [c + d * .1, c - d * .08, c + s * .04, c - s * .04, c + V((0, 0, -.03))], lit, bevel=0, ao=0)
    horn(m, (0, .02, -.1), .34, tint=lit)
seal("SealBronze", BRONZE); seal("SealSilver", SILVER); seal("SealGold", MEDAL)

# ---- the moving piece, and what stands by the course ------------------------------------------------------------------------------------------------

m = piece("Moving")
w, d = 1.8, 1.7
hull(m, [V((x * w * k, y, z * d * k)) for x in (-1, 1) for z in (-1, 1) for y, k in ((-.02, .98), (-.34, 1.), (-.6, .92))], GROUT.lerp(PACKED, .4), bevel=.05, ao=.2)
flags([(-w, -d), (w, -d), (w, d), (-w, d)], .1, (.5, 1.1), lambda x, z: -.02, lambda x, z: True, keep=-9, into=m)
for side in ([(-w, -d), (w, -d)], [(w, -d), (w, d)], [(w, d), (-w, d)], [(-w, d), (-w, -d)]):
    (ax, az), (bx, bz) = side
    for k in range(4):
        t = (k + .5) / 4
        stone(m, ((ax + (bx - ax) * t) * .97, -.17, (az + (bz - az) * t) * .97), (.87, .36, .4), 0 if az == bz else 90, rough=.03, chips=random.choice((0, 1)), tint=PAVE[2].lerp(MASON[0], random.random() * .5), bevel=.04, ao=.2)
rock((0, -1.1, 0), (2.9, 1.5, 2.6), 10, 4, -3, n=18, bevel=.07, into=highland.Bedrock(m, 2.)); rock((.2, -1.9, .1), (1.6, 1.4, 1.5), 40, 0, 6, n=14, bevel=.06, into=highland.Bedrock(m, 2.))
for a in (.4, 2.3, 4.1, 5.4):
    joints(m, [(cos(a) * 1.98, -.25, sin(a) * 1.88, .06), (cos(a + .2) * 1.8, -.75, sin(a + .2) * 1.7, .16), (cos(a + .6) * 1.1, -1.5, sin(a + .6) * 1., .2), (cos(a + 1.2) * .4, -2.4, sin(a + 1.2) * .4, .13), (cos(a) * .3, -3.3, sin(a) * .3, .03)], lobes=3, veins=2, thread=2.2)

m = piece("BellPost")
for e in (-1, 1):
    stone(m, (e * 1.05, .14, 0), (.8, .42, .9), rough=.03, chips=1, tint=MASON[0], bevel=.05)
    box(m, (e * 1.05, 1.5, 0), (.26, 2.8, .28), roll=-e * 2, tint=TIMBER[0], bevel=.03)
    tube(m, (e * 1.03, 1.9, 0), (e * .5, 2.72, 0), .08, .08, TIMBER[2], n=6, bevel=.01)
    lashing(m, (e * 1.02, 2.62, 0), (0, 1, 0), .2)
box(m, (0, 2.84, 0), (3., .26, .3), tint=TIMBER[1], bevel=.04)
roof(m, (0, 2.98, 0), 2.6, .7, .62, .26, .1, 1., steps_=4, sides=4, snow=9, tints=ROOFED)
horn(m, (0, 3.9, 0), .34)
m = piece("Bell")
bell = ((.1, -.18), (.2, -.24), (.3, -.5), (.34, -.86), (.44, -1.1), (.54, -1.22), (.5, -1.24), (.38, -1.08))
ringed = [[V((cos(a) * r, y, sin(a) * r)) for a in np.linspace(0, 2 * pi, 21)] for r, y in bell]
sheet(m, ringed[:6], lambda p: GOLD_LIT.lerp(GOLD, clamp(.4 + .6 * noise.noise(p * 3))) * (.85 + .3 * clamp(.5 - p.z)), lambda c: V((c.x, .15, c.z)))
sheet(m, ringed[5:], lambda p: GOLD * .6, lambda c: V((-c.x, -1, -c.z)))
for y, r in ((-.52, .32), (-1.06, .44)):
    tube(m, (0, y, 0), (0, y - .05, 0), r, r, GOLD_LIT * 1.1, n=20, bevel=.01, ao=0)
tube(m, (0, 0, -.22), (0, 0, .22), .07, .07, IRON, n=8, bevel=.01); tube(m, (0, 0, 0), (0, -.22, 0), .08, .12, GOLD, n=8, bevel=.01)
tube(m, (0, -.3, 0), (0, -1.16, 0), .03, .04, IRON, n=6, bevel=0); lump(m, (0, -1.24, 0), .11, IRON, squash=1, n=9, bevel=0)
m = piece("MarkPost")
stone(m, (0, .12, 0), (1.5, .36, .8), rough=.03, chips=1, tint=MASON[2], bevel=.05)
for x in (-.66, .66):
    box(m, (x, 1.3, 0), (.18, 2.4, .2), tint=TIMBER[0], bevel=.025)
box(m, (0, 1.5, .03), (1.3, 1.7, .1), tint=TIMBER[3], bevel=.02)
for k, metal in enumerate((MEDAL, SILVER, BRONZE)):                                                  # gold on top
    y = 2.06 - k * .54
    box(m, (0, y - .2, -.05), (1.24, .05, .1), tint=TIMBER[2], bevel=.01)
    tube(m, (-.46, y, -.04), (-.46, y, -.1), .14, .14, metal[0], n=14, bevel=.01)
    for x in (-.12, .14, .4):
        tube(m, (x, y + .04, 0), (x, y + .06, -.2), .035, .03, GOLD, n=6, bevel=0)
roof(m, (0, 2.48, 0), 1.5, .5, .4, .2, .08, .5, steps_=3, sides=3, snow=9, tints=ROOFED)
milestone(piece("Milestone"), 0, 0, 0)
m = piece("ClockBoard")
box(m, (0, 0, .06), (5.4, 1.9, .14), tint=lin("2a2450"), bevel=.03, ao=.1, jitter=.02)
for y in (-.95, .95):
    box(m, (0, y, 0), (5.7, .18, .3), tint=TIMBER[2], bevel=.03); box(m, (0, y * .86, -.05), (5.2, .05, .06), tint=GOLD_LIT, bevel=0, ao=0)
for x in (-2.75, 2.75):
    box(m, (x, 0, 0), (.2, 2.1, .32), tint=TIMBER[1], bevel=.03)
horn(m, (0, 1.42, 0), .44)
for e in (-1, 1):
    joints(m, [(e * 2.9, -1.3, .1, .1), (e * 2.86, -.5, .05, .12), (e * 2.95, .4, -.02, .1), (e * 2.7, 1.05, -.1, .08), (e * 2., 1.12, -.1, .05), (e * 1.5, 1.2, -.05, .015)], lobes=3, veins=1)

# ---- what is found -----------------------------------------------------------------------------------------------------------------------------------------

m = piece("CourierSeal")
LEAD = some("a9b0c4", "d5dbe9", "7c8299")
for k in range(16):
    a, b = 2 * pi * k / 16, 2 * pi * (k + 1) / 16
    hull(m, [V((cos(t) * r, -.07 + sin(t) * r, z)) for t in (a, b) for r, z in ((.12, .03), (.12, -.045), (.17 + .012 * (k % 2), .025), (.17 + .012 * (k % 2), -.03))], LEAD[k % 2], bevel=.004, ao=0)
tube(m, (0, -.07, .025), (0, -.07, -.02), .125, .125, LEAD[2], n=16, bevel=0, ao=0)
horn(m, (0, -.065, -.045), .1, tint=GOLD_LIT, n=6)
for e in (-1, 1):
    for turn in (1, -1):
        sheet(m, [[V((e * (.015 + .07 * t) + s * .035, .08 + .2 * t + (-.03 if t == 1 and abs(s) < .5 else 0), .01 + .03 * sin(t * 5) + .004 * turn)) for s in (-1, 0, 1)] for t in np.linspace(0, 1, 6)], lambda p: CRIMSON * (1.25 if turn < 0 else .9), lambda c: V((0, 0, turn)))
        sheet(m, [[V((e * (.03 + .05 * t) + s * .03, -.22 - .15 * t - (.03 if t == 1 and abs(s) > .5 else 0), .01 + .02 * sin(t * 4 + e) + .004 * turn)) for s in (-1, 0, 1)] for t in np.linspace(0, 1, 5)], lambda p: CRIMSON * (1.15 if turn < 0 else .8), lambda c: V((0, 0, turn)))
m = piece("PostHorn")
horn(m, (0, 0, 0), .5, n=10)

# ---- what the code grows and lays: a bridge, two hurdles, the sign at the slide ------------------------------------------------------------------------------

m = piece("RootBridge", "painted", Soft)
LONG, HALF = 6.7, 1.3
def trodden(p):
    """Flat on top (within 2 cm of y 0), at most 0.6 below, and not longer or wider than it may be."""
    y = p.y if p.y < -.06 else -.06 + (p.y + .06) * .22
    return V((clamp(p.x, -HALF, HALF), clamp(y, -.6, 0), clamp(p.z, 0, LONG)))
flat = Shaped(m, trodden)
with own(61):
    for k in range(8):
        x0, r, turn = -HALF + .17 + k * (2 * HALF - .34) / 7, random.uniform(.19, .23), random.uniform(0, 6.28)
        rows = [(x0 + (.07 * sin(z * 1.9 + turn) if 0 < k < 7 else 0), -.13 + .03 * sin(z * 2.3 + turn * 2), z, r * (.94 + .1 * sin(z * 3.1 + turn))) for z in np.arange(0, LONG + .01, LONG / 12)]
        joints(flat, rows, lobes=3, veins=1 if k % 2 else 2, thread=1.)
    for k in range(5):                                                 # thin ones that wander below and hold them together
        turn, x0 = random.uniform(0, 6.28), -1 + k * .5
        rows = [(x0 + .42 * sin(z * 1.5 + turn), -.36 - .07 * cos(z * 2.2 + turn), z, .07 + .02 * sin(z * 4 + turn)) for z in np.arange(0, LONG + .01, LONG / 12)]
        joints(flat, rows, lobes=2, veins=0)
    for k in range(9):                                                 # and short ones across, from edge to edge under the floor
        z = .4 + k * (LONG - .8) / 8
        joints(flat, [(-1.24, -.14, z, .05), (-.9, -.34, z + .1, .065), (0, -.4, z - .06, .07), (.9, -.34, z + .08, .065), (1.24, -.14, z, .05)], lobes=2, veins=0)

m = piece("Hurdle", "painted", Soft)
with own(62):
    joints(m, [(-2.62, -.62, .04, .26), (-2.3, -.1, .05, .3), (-1.8, .27, .02, .33), (-1., .35, -.03, .35), (0, .345, .03, .345), (1., .35, -.02, .35), (1.8, .27, .03, .33), (2.3, -.1, -.02, .3), (2.62, -.62, 0, .26)], lobes=5, veins=3, wraps=1, thread=1.5)
    for x, e in ((-1.95, -1), (1.95, 1)):
        plate_ring(m, (x, .2, .02), (1, -e * .55, 0), .31, .22)
    for x, z in ((-2.1, .34), (-1.9, -.36), (2., .36), (2.15, -.32)):
        joints(m, [(x * .86, .2, z * .6, .1), (x, .06, z * 1.2, .08), (x * 1.08, -.2, z * 1.5, .05)], lobes=2, veins=0)

m = piece("SlideLight", "core")
for y, tall, wide in ((0, .52, .5), (.44, .42, .39), (.82, .38, .29)):          # three pairs of young leaves above each other; each pair meets in a point at the top
    for e in (-1, 1):
        hull(m, [V((e * px * wide, y + py * tall, z)) for px, py, z in ((0, 1., -.03), (0, 1., .03), (0, .5, -.05), (0, .5, .03), (.3, .32, -.04), (.5, .0, -.005), (.5, .0, .02), (.44, .36, -.03), (.44, .36, .02), (.22, .78, -.03), (.22, .78, .03))], CORE_LIT if e < 0 else CORE.lerp(CORE_LIT, .35), bevel=.006, ao=0, jitter=.02)
