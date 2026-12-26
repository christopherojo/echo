"""The Guard-lord herself: bones, face, curls, coat, gull-feather shoulders, bracers, boots, crook. Run by build.py; not a script of its own.

Modelled facing +Y with her right at +X, standing straight with both arms down; build.py turns it round to her rig (-Y ahead).
The rig is the old one by name and by what every bone does; only the pose it is bound in is new, so that cloth and skin can bend.
"""
# ---- colours, picked from docs/gameplay/saltcoast/06-guard-lord.png -------------------------------------------------------------
SKIN, SKIN_LIT, SKIN_DEEP, LIP = lin("94593a"), lin("b57650"), lin("5a3024"), lin("7b3f38")
CURL, CURL_LIT, CURL_DEEP = lin("d9d3d8"), lin("fbf7f0"), lin("8f879c")
GREEN, GREEN_LIT, GREEN_DEEP = lin("20624c"), lin("38906b"), lin("103a34")
LINING, LINING_LIT = lin("22335c"), lin("38558f")
VEST, VEST_LIT, TROUSER = lin("40333d"), lin("5d4a52"), lin("4a3e49")
SHIRT, NAVY, NAVY_LIT = lin("f1e9dc"), lin("2a4a94"), lin("4168bd")
GOLD, GOLD_LIT, GOLD_DEEP = lin("d09a3e"), lin("f7d88a"), lin("835a26")
STEEL, STEEL_LIT, STEEL_DEEP = lin("aab4c4"), lin("eef3f8"), lin("68728c")
LEATHER, LEATHER_LIT, INK = lin("463029"), lin("6d4a38"), lin("241b26")
FEATHER, FEATHER_LIT, FEATHER_DEEP = lin("e2dfe2"), lin("ffffff"), lin("8d94ac")

# ---- where things are in the pose she is bound in ----------------------------------------------------------------------------------
UP = .145                                                            # her legs are longer than her hips are high in the old numbers: here she stands up straight
HIPS, WAIST, NECK_ = V((0, 0, 1.036 + UP)), V((0, 0, 1.106 + UP)), V((0, 0, 1.622 + UP))
SHO, ELB, FIST = V((.26, 0, 1.651)), V((.26, 0, 1.301)), V((.26, 0, .971))
LEG, KNE, ANK = V((.136, 0, 1.181)), V((.136, 0, .661)), V((.136, 0, .161))
side = lambda q: "-1" if q > 0 else "1"                              # her rig calls her left 1 and her right -1
m_ = lambda v, q: V((v.x * q, v.y, v.z))
KNUCKLE, JOINT_, THUMB_ = V((.043, 0, -.018)), V((.024, 0, -.056)), V((.030, .036, .030))   # from the middle of her right fist
CHAIN = [180 + (4 - i) * 30 for i in range(9)]                       # how far round from her front each tail of the coat hangs
TOP, MIDDLE, HEM = 1.235, .84, .40

LEVELS = ((1.700, .088, .076, -.018), (1.675, .138, .097, -.016), (1.640, .200, .122, -.010), (1.580, .216, .144, .000), (1.500, .207, .152, .004), (1.400, .182, .138, .002), (1.300, .163, .124, .000),
          (1.235, .166, .127, .000), (1.160, .212, .168, -.006), (1.000, .268, .222, -.014), (.800, .318, .280, -.026), (.580, .400, .345, -.036), (.360, .490, .420, -.050))
def coat_at(a, z, out=0.):
    """The coat at an angle (0 ahead, 90 her right, 180 behind) and a height: a point, and which way is out."""
    for (z0, *u), (z1, *w) in zip(LEVELS, LEVELS[1:]):
        if z >= z1 or z1 == LEVELS[-1][0]:
            t = clamp((z0 - z) / (z0 - z1), -.3, 1.5)
            rx, ry, cy = (lerp(i, j, t) for i, j in zip(u, w))
            slope = math.atan2((w[0] - u[0]) + (w[1] - u[1]), 2 * (z0 - z1))
            break
    r = radians(a)
    n = V((sin(r) * ry, cos(r) * rx, 0)).normalized()
    n = (n * cos(slope) + Z * sin(slope)).normalized()
    return V((sin(r) * rx, cy + cos(r) * ry, z)) + n * out, n
tail_at = lambda i, z: coat_at(CHAIN[i], z)[0]

rest_ = {"Root": V((0, 0, 0)), "Hip": HIPS, "Torso": WAIST, "Head": NECK_, "Hook": FIST.copy()}
for q in (1, -1):
    s = side(q)
    rest_.update({"Boot" + s: V((q * .136, 0, 0)), "Thigh" + s: m_(LEG, q), "Shin" + s: m_(KNE, q), "Upper" + s: m_(SHO, q), "Lower" + s: m_(ELB, q), "Hand" + s: m_(FIST, q),
                  "Fingers" + s: m_(FIST + KNUCKLE, q), "Tips" + s: m_(FIST + JOINT_, q), "Thumb" + s: m_(FIST + THUMB_, q)})
for i in range(9):
    rest_["Mantle%d" % i], rest_["MantleLow%d" % i] = tail_at(i, TOP), tail_at(i, MIDDLE)
# Turned to face her rig's way, and let down until her waist is where the ground was: in the old model every bone was bound at the ground,
# and BossHitZones measures the light in her breast from her chest bone in the pose she is bound in.
around_ = lambda v: V((-v.x, -v.y, v.z - WAIST.z))
rig = skeleton([(n, around_(p), around_(p) + V((0, .15, 0)), None if n == "Root" else "Root") for n, p in rest_.items()])
rig.name = rig.data.name = "TideKeeperRig"

# ---- how cloth and skin go with the bones --------------------------------------------------------------------------------------------
head, hips, chest = only("Head"), only("Hip"), only("Torso")
of = lambda p: side(p.x)
def trunk(p):
    return mix({"Hip": 1}, {"Torso": 1}, ramp(p.z, 1.20, 1.36))
def sleeve(p):
    s = of(p)
    w = mix({"Torso": 1}, {"Upper" + s: 1}, ramp(p.z, SHO.z + .055, SHO.z - .055) * clamp((abs(p.x) - .13) / .09))
    return mix(w, {"Lower" + s: 1}, ramp(p.z, ELB.z + .045, ELB.z - .045))
def forearm(p):
    s = of(p)
    return mix({"Lower" + s: 1}, {"Hand" + s: 1}, ramp(p.z, FIST.z + .100, FIST.z + .062))
def leg_(p):
    s = of(p)
    w = mix({"Shin" + s: 1}, {"Thigh" + s: 1}, ramp(p.z, KNE.z - .07, KNE.z + .07))
    return mix(w, {"Hip": 1}, ramp(p.z, LEG.z - .13, LEG.z + .06) * (1 if abs(p.x) > .05 else 1.2))
def boot(p):
    s = of(p)
    return mix({"Boot" + s: 1}, {"Shin" + s: 1}, ramp(p.z, .115, .200))
def wing(p):
    """The feathers lie over the shoulder and lift with the arm."""
    s = of(p)
    return mix({"Torso": 1}, {"Upper" + s: .70, "Torso": .30}, ramp(abs(p.x), .17, .33))
turned = lambda p: math.degrees(math.atan2(p.x, p.y + .015)) % 360
def tails(p):
    """Between the two nearest of nine chains, and down them."""
    i = clamp((300 - turned(p)) / 30, 0, 8)
    lo = min(7, int(i))
    k = (i - lo) ** 2 * (3 - 2 * (i - lo))
    low = clamp(ramp(p.z, MIDDLE + .10, MIDDLE - .10))
    w = {}
    for n, share in ((lo, 1 - k), (lo + 1, k)):
        w["Mantle%d" % n], w["MantleLow%d" % n] = share * (1 - low), share * low
    return {n: v for n, v in w.items() if v > .001}
def coat(p):
    if p.z > 1.29:
        return trunk(p)
    return mix(tails(p), {"Hip": .7, "Torso": .3}, ramp(p.z, 1.12, 1.24))

def line_of(line, wide, tint, weight, **kw):
    """keeperkit's strip, but every piece faces its own way out, so that it can go all the way round something."""
    bm, rows, m = bmesh.new(), [], len(line) - 1
    for i, (p, o) in enumerate(line):
        d = line[min(i + 1, m)][0] - line[max(i - 1, 0)][0]
        s = d.cross(o).normalized() * (wide[i] if isinstance(wide, (list, tuple)) else wide) * .5
        rows.append([bm.verts.new(p + s), bm.verts.new(p - s)])
    for i, (a, b) in enumerate(zip(rows, rows[1:])):
        f = bm.faces.new((a[0], a[1], b[1], b[0]))
        f.normal_update()
        if f.normal.dot(line[i][1]) < 0:
            f.normal_flip()
    return commit(bm, tint, weight, **{"bevel": 0, "tone": (.86, 1.06), "jitter": .02, "edge": 0, "keep": True, **kw})
def place_all(objects, where):
    for o in objects:
        for v in o.data.vertices:
            v.co = where(v.co)

# ---- the face: worked on where the Lantern Keeper's is, then put on her neck ----------------------------------------------------------
face_from = len(BODY)
def skull(p):
    x = V((abs(p.x), p.y, p.z))
    d = egg(x, (0, -.014, 1.832), (.090, .110, .110))
    d = melt(d, egg(x, (0, .034, 1.768), (.063, .070, .094)), .040)
    d = melt(d, pill(x, (.059, -.010, 1.744), (.021, .073, 1.687), .0150, .0150), .028)
    d = melt(d, pill(x, (0, .085, 1.684), (.009, .083, 1.683), .0150, .0140), .018)
    d = melt(d, egg(x, (.051, .067, 1.777), (.021, .023, .0135)), .020)
    d = -melt(-d, egg(x, (.069, .073, 1.741), (.020, .024, .022)), .028)
    d = melt(d, pill(x, (.012, .092, 1.8135), (.048, .075, 1.8185), .0095, .0085), .016)
    d = -melt(-d, egg(x, (.0340, .110, 1.795), (.020, .017, .0130)), .016)
    d = melt(d, pill(x, (0, .093, 1.808), (0, .114, 1.764), .0062, .0086), .013)
    d = melt(d, egg(x, (0, .1155, 1.7590), (.0118, .0135, .0098)), .008)
    d = melt(d, egg(x, (.0150, .1035, 1.7565), (.0086, .0110, .0076)), .006)
    d = melt(d, egg(x, (0, .089, 1.7270), (.027, .013, .0165)), .016)
    d = melt(d, pill(x, (0, .1010, 1.7275), (.018, .092, 1.7250), .0058, .0034), .005)
    d = melt(d, pill(x, (0, .1010, 1.7155), (.0155, .092, 1.7178), .0070, .0040), .005)
    return -melt(-d, pill(x, (0, .112, 1.7215), (.023, .100, 1.7220), .0012, .0008), .003)
def outward(p, e=.0012):
    return V((skull(p + X * e) - skull(p - X * e), skull(p + Y * e) - skull(p - Y * e), skull(p + Z * e) - skull(p - Z * e))).normalized()
def face_at(x, z, out=.0009):
    p = trace(skull, (x, .22, z), (0, -1, 0), .3)
    n = outward(p)
    return p + n * out, n
def skin(p):
    """Lit planes, a deep shade beside the nose, under cheek and jaw, darker lips."""
    x = abs(p.x)
    c = SKIN.lerp(SKIN_LIT, clamp((p.z - 1.74) / .11) * .50)
    c = c.lerp(SKIN_LIT, .55 * clamp(1 - abs(x - .050) / .022) * clamp(1 - abs(p.z - 1.783) / .014) * (p.y > .04))
    c = c.lerp(SKIN_DEEP, .62 * clamp(1 - abs(x - .036) / .028) * clamp(1 - abs(p.z - 1.799) / .016) * (p.y > .06))
    c = c.lerp(SKIN_DEEP, .60 * clamp((x - .038) / .020) * clamp(1 - abs(p.z - (1.744 + (x - .05) * .5)) / .020) * (p.y > .02))
    if p.y > .082 and x < .0215 and 1.7075 < p.z < 1.7335:
        c = LIP * (1.0 if p.z < 1.7215 else .82)
    return c.lerp(SKIN_DEEP, .85 * clamp((1.683 - p.z) / .010))
CENTRE = V((0, .012, 1.782))
half = [0, 2.5, 5, 7.5, 10, 13.5, 17, 21, 25, 30, 36, 43, 52, 64, 80, 105, 140, 180]
rise = [86, 55, 35, 26, 21, 17.5, 15, 12.5, 10, 7.5, 5, 2.5, 0, -2.5, -5, -7.5, -10, -12.5, -15, -17.5, -20, -22.5, -25, -27.5, -30, -32.5, -35, -38.5, -43, -50, -58]
loops = []
for e in rise:
    row = []
    for a in [-a for a in half[1:-1]][::-1] + half:
        d = V((sin(radians(a)) * cos(radians(e)), cos(radians(a)) * cos(radians(e)), sin(radians(e))))
        row.append(trace(skull, CENTRE + d * .24, -d, .3))
    loops.append(row)
rings(loops, skin, head, bevel=0, tone=(.95, 1.04), jitter=0, edge=0)

def on_face(points, tint, out, **kw):
    for q in (1, -1):
        rim = [face_at(q * x, z, out)[0] for x, z in points]
        c, n = face_at(q * sum(x for x, _ in points) / len(points), sum(z for _, z in points) / len(points), out)
        fan(rim, c, n, tint, head, **kw)
def along(values, t):
    """A row of numbers read at 0..1."""
    i = min(len(values) - 2, int(t * (len(values) - 1)))
    return lerp(values[i], values[i + 1], t * (len(values) - 1) - i)
def line_on(points, wide, tint, out, twice=True, n=4):
    for q in ((1, -1) if twice else (1,)):
        flat = spline([(x, 0, z) for x, z in points], n)
        line_of([face_at(q * p.x, p.z, out) for p in flat], [along(wide, i / (len(flat) - 1)) for i in range(len(flat))], tint, head, tone=(1, 1), jitter=0)

# Eyes: narrow, level, dark-lined; they look at you from under white brows.
X0, Z0, WIDE = .0345, 1.7945, .0192
upper = lambda u: Z0 + .0016 * u + .0068 * (1 - abs(u) ** 2.3) * (1 - .16 * u)
lower = lambda u: Z0 + .0016 * u - .0048 * (1 - abs(u) ** 2.)
us = steps(-1, 1, 8)
on_face([(X0 + WIDE * u, upper(u)) for u in us] + [(X0 + WIDE * u, lower(u)) for u in us[::-1][1:-1]], lin("f3eee6"), .0010)
iris = [((cos(a) * .0084 - .0010) / WIDE, Z0 + .0012 + sin(a) * .0084) for a in [2 * pi * k / 14 for k in range(14)]]
on_face([(X0 + WIDE * u, max(lower(u) + .0002, min(upper(u) - .0002, z))) for u, z in iris], lin("3f8f7a"), .0021)
on_face([(X0 - .0010 + cos(a) * .0040, Z0 + .0008 + sin(a) * .0040) for a in steps(0, 2 * pi, 8)[:-1]], INK * .5, .0026)
on_face([(X0 + .0020 + cos(a) * .0020, Z0 + .0034 + sin(a) * .0016) for a in steps(0, 2 * pi, 6)[:-1]], V((1, 1, 1)), .0031)
line_on([(X0 - WIDE - .0014, Z0 - .0030), (X0 - WIDE * .5, upper(-.5) + .0007), (X0 + WIDE * .2, upper(.2) + .0010), (X0 + WIDE + .0060, upper(1) + .0030)], (.0016, .0036, .0044, .0012), INK, .0032)
line_on([(X0 - WIDE * .6, lower(-.6) - .0004), (X0 + WIDE * .2, lower(.2) - .0005), (X0 + WIDE * .95, lower(.95))], (.0006, .0016, .0012), INK, .0018)
line_on([(X0 - WIDE * .85, upper(-.6) + .0054), (X0, upper(0) + .0052), (X0 + WIDE * 1.05, upper(.9) + .0054)], (.0006, .0013, .0006), SKIN_DEEP * .7, .0014)
line_on([(X0 - .013, Z0 - .0132), (X0 + .001, Z0 - .0156), (X0 + .015, Z0 - .0126)], (.0004, .0013, .0004), SKIN_DEEP * .85, .0014)
for q in (1, -1):
    brow = spline([(x, 0, z) for x, z in ((.0088, 1.8130), (.021, 1.8190), (.037, 1.8250), (.051, 1.8245), (.0635, 1.8140))], 4)
    rows = []
    for i, p in enumerate(brow):
        t = i / (len(brow) - 1)
        w = .0056 * (1 - .15 * t) * (sin(pi * (.18 + .82 * t) ** .8) ** .55) + .0004
        rows.append([face_at(q * p.x, p.z + w * v, o) for v, o in ((-1, .0006), (-.3, .0036), (.5, .0034), (1, .0006))][::q])
    sheet(rows, CURL_LIT, head, .0015, False, tone=(.84, 1.06), jitter=.02)
# Hard painted shadows: beside and under the nose; the lines round her mouth; an old cut through her left brow.
on_face([(.0025, 1.7480), (.0090, 1.7455), (.0170, 1.7490), (.0190, 1.7545), (.0130, 1.7490), (.0060, 1.7488)], SKIN_DEEP * .6, .0010)
fan([face_at(x, z, .0010)[0] for x, z in ((.0062, 1.8030), (.0105, 1.7930), (.0130, 1.7760), (.0190, 1.7630), (.0112, 1.7600), (.0080, 1.7740), (.0060, 1.7900))], face_at(.0094, 1.7790, .0011)[0], Y, SKIN_DEEP * 1.1, head)
line_on([(-.0225, 1.7212), (-.011, 1.7214), (0, 1.7206), (.011, 1.7214), (.0225, 1.7212)], (.0008, .0020, .0018, .0020, .0008), lin("3a1a1a"), .0011, twice=False)
line_on([(.0200, 1.7560), (.0275, 1.7460), (.0305, 1.7340)], (.0004, .0015, .0004), SKIN_DEEP * .9, .0010)
line_on([(-.030, 1.8390), (0, 1.8425), (.030, 1.8390)], (.0004, .0013, .0004), SKIN_DEEP * .95, .0010, twice=False)
line_on([(-.0385, 1.8450), (-.0440, 1.8260), (-.0465, 1.8120)], (.0006, .0030, .0010), lin("d9a07c"), .0050, twice=False)
line_on([(-.0500, 1.7850), (-.0530, 1.7720), (-.0520, 1.7600)], (.0010, .0030, .0006), lin("d9a07c"), .0014, twice=False)
for q in (1, -1):
    # Ears, each with a gold cuff and a drop.
    E = V((q * .085, -.012, 1.782))
    rim = [E + V((q * x, y, z)) for x, y, z in ((.004, .012, .026), (.013, .004, .033), (.019, -.010, .031), (.021, -.019, .016), (.017, -.018, -.002), (.010, -.010, -.018), (.005, .002, -.030), (.001, .009, -.024))]
    hull(rim + [p - V((q * .012, -.003, 0)) for p in rim], SKIN, head, bevel=.0025, tone=(.86, 1.05), edge=.04)
    fan([E + V((q * (x + .0025), y, z)) for x, y, z in ((.010, .006, .020), (.017, -.008, .021), (.0175, -.012, .006), (.012, -.006, -.010), (.007, .003, -.012))], E + V((q * .0145, -.002, .006)), (q, .3, 0), SKIN_DEEP * .9, head)
    band(E + V((q * .019, -.017, .016)), (0, .3, 1), .003, .0075, .005, GOLD_LIT, head, 7, bevel=0)
    lathe(E + V((q * .006, .004, -.030)), -Z, ((0, .004), (.004, .010), (.026, .013), (.044, .002)), worn(GOLD_LIT), head, 7, **metal)
tube([(0, -.018, 1.59), (0, -.012, 1.64), (0, .004, 1.72)], (.064, .053, .055), lambda p: (SKIN * .92).lerp(SKIN_DEEP * .7, clamp((p.z - 1.610) / .055) * clamp(.5 + p.y / .05)), lambda p: mix({"Torso": 1}, {"Head": 1}, ramp(p.z, 1.61, 1.70)), n=14, bevel=0, tone=(.80, 1.02), jitter=0)

# ---- short white curls ---------------------------------------------------------------------------------------------------------------------
CROWN_OF, R3 = V((0, -.018, 1.832)), V((.099, .117, .112))
def on_crown(w):
    """On the egg her hair grows from, in a direction given as a share of its radii."""
    p = CROWN_OF + V((w.x * R3.x, w.y * R3.y, w.z * R3.z))
    return p, V((w.x / R3.x, w.y / R3.y, w.z / R3.z)).normalized()
def hairline(a):
    a = abs((a + 180) % 360 - 180)
    knots = ((0, 1.884), (20, 1.886), (38, 1.874), (56, 1.850), (74, 1.826), (92, 1.806), (112, 1.768), (135, 1.742), (180, 1.730))
    for (p, y), (r, w) in zip(knots, knots[1:]):
        if a <= r:
            return lerp(y, w, (a - p) / (r - p))
# One soft mass of round curls, melted together so that no ink runs between them, and on each a painted coil.
puffs = []
for k in range(120):
    z = 1 - (k + .5) / 60
    a, r = radians(k * 137.508), math.sqrt(1 - z * z)
    p, n = on_crown(V((sin(a) * r, cos(a) * r, z)))
    over = p.z - hairline(math.degrees(math.atan2(p.x, p.y - CROWN_OF.y)))
    if over > .004:
        size = random.uniform(.0225, .0300) * (.70 + .30 * clamp(over / .05))
        puffs.append((p + n * size * .42, size, n))
def curls(p):
    d = egg(p, CROWN_OF, R3 * 1.05)
    for c, r, _ in puffs:
        e = (p - c).length - r
        if e < .03:
            d = melt(d, e, .0060)
    return d
def curled(w, start_=.26):
    d = V((w.x * R3.x, w.y * R3.y, w.z * R3.z)).normalized()
    return trace(curls, CROWN_OF + d * start_, -d, .3)
rows = []
for t in steps(0, 1, 25):
    row = []
    for a in steps(-180, 180, 68)[:-1]:
        low = clamp((hairline(a) + .004 + .007 * sin(radians(a * 11)) - CROWN_OF.z) / R3.z, -.96, .96)
        z = lerp(low, 1., sin(radians(90 * t)) * .9995)
        r = math.sqrt(max(0, 1 - z * z))
        row.append(curled(V((sin(radians(a)) * r, cos(radians(a)) * r, z))))
    rows.append(row)
rows.insert(0, [CROWN_OF + (p - CROWN_OF) * .84 + Z * .004 for p in rows[0]])
rings(rows, lambda p: CURL_DEEP.lerp(CURL, clamp((((p - CROWN_OF).length / max(1e-6, (p - CROWN_OF).length - egg(p, CROWN_OF, R3))) - 1.07) / .10)).lerp(CURL_LIT, clamp((((p - CROWN_OF).length / max(1e-6, (p - CROWN_OF).length - egg(p, CROWN_OF, R3))) - 1.19) / .08)),
      head, bevel=0, tone=(.84, 1.05), jitter=.01, caps=(False, True))
for k, (c, r, n) in enumerate(puffs):
    u = n.cross(V((.3, .5, 1)) if k % 2 else V((1, .2, -.4))).normalized()
    w, a0, way = n.cross(u), random.uniform(0, 6.28), 1 if k % 3 else -1
    line = []
    for t in steps(0, 1, 9):
        b = a0 + way * t * 2 * pi * 1.05
        q = c + (u * cos(b) + w * sin(b)) * r * lerp(.86, .22, t)
        d = (q + n * .012 - CROWN_OF).normalized()
        line.append((trace(curls, CROWN_OF + d * .26, -d, .3) + n * .0012, n))
    line_of(line, [r * .15 * sin(pi * (.12 + .80 * t)) for t in steps(0, 1, 9)], CURL_DEEP.lerp(CURL, .30), head, tone=(1, 1), jitter=0)
print("curls", len(puffs))
# Her rank: a thin brass circlet under the curls, with a breaking wave and one blue stone at the brow.
rows = []
for v, o in ((-.0052, .0020), (-.0045, .0060), (.0045, .0060), (.0052, .0020)):
    row = []
    for a in steps(-104, 104, 26):
        d = V((sin(radians(a)), cos(radians(a)), 0))
        z = 1.8620 - .034 * (abs(a) / 104) ** 1.7
        p = trace(skull, V((0, -.01, z + v)) + d * .22, -d, .3)
        row.append((p + d * (o + .003 * clamp((abs(a) - 45) / 40)), d))
    rows.append(row)
sheet(rows, worn(GOLD), head, .002, False, tone=(.66, 1.16))
c, n = face_at(0, 1.8640, .006)
wave = [(-.026, -.006), (-.020, .010), (-.008, .024), (.008, .029), (.018, .021), (.017, .012), (.009, .015), (.002, .009), (.008, -.002), (.022, -.006)]
rings([[c + X * x + n * o + Z * z for x, z in wave] for o in (.000, .006)], worn(GOLD_LIT), head, bevel=.0008, tone=(.72, 1.12))
stud(c + n * .006 + V((-.004, 0, .004)), n, .0062, NAVY_LIT * 1.25, head)
HEAD_AT, BIG = V((0, .004, NECK_.z - .012)), 1.12
place_all(BODY[face_from:], lambda p: HEAD_AT + (p - V((0, 0, 1.675))) * BIG)
tally("head")

# ---- waistcoat, neckcloth, the plate on her breast --------------------------------------------------------------------------------------------
def body_at(a, z, out=0.):
    c, n = coat_at(a, z, -.016 + out)
    f = clamp(1 - abs((a + 180) % 360 - 180) / 75) * math.exp(-((z - 1.515) / .060) ** 2)
    return c + Y * f * .022, n
cloth_ = lambda c, k=.22, sx=11., sz=3.4: (lambda p: c * (1 + k * noise.noise(V((p.x * sx, p.y * 9, p.z * sz)))))
rings([[body_at(a, z)[0] for a in steps(0, 360, 28)[:-1]] for z in (1.10, 1.17, 1.235, 1.30, 1.38, 1.45, 1.515, 1.58, 1.635, 1.672, 1.70)], cloth_(VEST), trunk, bevel=0, tone=(.74, 1.12), jitter=.02)
def ahead(x, z, out=0.):
    a = 0.
    for _ in range(12):
        a = clamp(a + (x - body_at(a, z)[0].x) * 240, -88, 88)
    return body_at(a, z, out)
line_of([ahead(.004, z, .002) for z in steps(1.62, 1.28, 9)], .006, VEST * .55, trunk)
for q in (1, -1):
    line_of([ahead(q * lerp(.046, .060, (1.60 - z) / .32), z, .002) for z in steps(1.60, 1.28, 9)], .007, GOLD_DEEP * 1.2, trunk)
    for z in steps(1.56, 1.31, 4):
        c, n = ahead(q * .030, z, .003)
        stud(c, n, .0095, GOLD_LIT, trunk, high=.7)
rows = [[(V((sin(radians(a)) * r, -.016 + cos(radians(a)) * r * .92, z + .010 * cos(radians(a)))), V((sin(radians(a)), cos(radians(a)), .2)).normalized()) for a in steps(0, 360, 16)[:-1]] for z, r in ((1.665, .092), (1.690, .080), (1.716, .073), (1.738, .070))]
sheet(rows, cloth_(SHIRT, .2, 30), chest, .006, True, tone=(.74, 1.04))
for k, (dx, w, l) in enumerate(((0, .100, .150), (.004, .074, .115), (-.004, .050, .080))):
    rows = []
    for t in steps(0, 1, 4):
        z = 1.690 - l * t
        row = []
        for u in steps(-1, 1, 6):
            c, n = ahead(dx + u * w * (.32 + .68 * t) * .5, z)
            row.append((c + n * (.010 + .007 * k + .008 * sin(u * 5 + k)), n))
        rows.append(row)
    sheet(rows, cloth_(SHIRT, .15, 30), chest, .005, False, tone=(.74, 1.05))
# Where she can be hurt: a round brass plate with a blue ground and a bell on it, bright from far away.
c, n = ahead(0, 1.520, .034)
n = (n + Z * .25).normalized()
lathe(c - n * .022, n, ((0, .050), (.010, .060), (.018, .060), (.021, .052)), worn(GOLD), chest, 16, **metal)
lathe(c - n * .002, n, ((0, .046), (.004, .044)), NAVY_LIT, chest, 16)
u_ = X.cross(n).normalized()
u_ = u_ if u_.z > 0 else -u_
spot = lambda x, y, o=.0035: c + X * x + u_ * y + n * o
bell = ((0, .034), (.007, .033), (.008, .026), (.016, .021), (.019, .006), (.022, -.008), (.032, -.018), (.031, -.023), (.008, -.024), (.006, -.032), (0, -.034))
fan([spot(x, y) for x, y in bell] + [spot(-x, y) for x, y in bell[-2:0:-1]], spot(0, -.004, .009), n, GOLD_LIT, chest)
for k in range(8):
    stud(spot(cos(k * pi / 4) * .053, sin(k * pi / 4) * .053, -.002), n, .006, GOLD_LIT, chest)

tally("waistcoat")
# ---- the coat: long, bottle green, worked with gold, open in front ------------------------------------------------------------------------------------
def edge_of(z):
    knots = ((1.70, 34), (1.64, 32), (1.55, 34), (1.45, 36), (1.32, 36), (1.22, 42), (1.05, 54), (.80, 58), (.36, 58))
    for (z0, a0), (z1, a1) in zip(knots, knots[1:]):
        if z >= z1:
            return lerp(a0, a1, clamp((z0 - z) / (z0 - z1)))
    return 58
def folds(a, z):
    k = clamp((1.20 - z) / .62) ** .8
    return k * (.026 * sin(radians(a * 8 + 22 * sin(radians(a * 2)) + 40)) + .010 * sin(radians(a * 15 + 60)))
def hem_of(a):
    """Two long tails behind with a slit between them, shorter at the sides, pointed at its front corners."""
    far = abs(a - 180)
    return .36 + .30 * max(0, 1 - far / 15) + .10 * clamp((far - 55) / 60) - .07 * clamp((far - 92) / 18)
def on_coat(a, z, out=0.):
    c, n = coat_at(a, z)
    return c + n * (folds(a, z) + out), n
def green(p):
    a = turned(p)
    k = folds(a, p.z) / .026
    c = GREEN.lerp(GREEN_LIT, clamp(k * .75)) if k > 0 else GREEN.lerp(GREEN_DEEP, clamp(-k * 1.25))
    c = c.lerp(GREEN_LIT, .35 * clamp((p.z - 1.50) / .15))
    c = c.lerp(GREEN_DEEP, .55 * clamp((.80 - p.z) / .45))
    return c * (1 + .14 * noise.noise(V((p.x * 14, p.y * 14, p.z * 4))))
heights = [1.690, 1.672, 1.640, 1.585, 1.51, 1.42, 1.33, 1.26, 1.21, 1.15, 1.06, .95, .82, .68, .54, None]
grid = []
for z in heights:
    row = []
    for u in steps(0, 1, 52):
        zz = z or .4
        for _ in range(3):
            e = edge_of(zz)
            a = lerp(e, 360 - e, u)
            low = hem_of(a)
            # Below the hip the rows close up toward the hem, wherever it is.
            zz = low if z is None else z if z > .95 else lerp(.95, low, (.95 - z) / (.95 - .42))
        row.append(on_coat(a, zz))
    grid.append(row)
sheet(grid, green, coat, .012, False, tone=(.72, 1.10), jitter=.015)
# Its lining shows when the tails fly.
sheet([[(c - n * .0145, -n) for c, n in row] for row in grid[8:]], lambda p: LINING.lerp(LINING_LIT, clamp(.5 + noise.noise(p * 7))) * (.75 + .25 * clamp((p.z - .4) / .6)), coat, .001, False, tone=(.74, 1.04), jitter=.02)
def trimmed(rows, col, way, wide, lift, tint, weight, at=.5):
    line_of([(r[col][0] + r[col][1] * lift + (r[col + way][0] - r[col][0]).normalized() * wide * at, r[col][1]) for r in rows], wide, tint, weight)
trimmed(grid, 0, 1, .026, .004, GOLD, coat)
trimmed(grid, -1, -1, .026, .004, GOLD, coat)
for up_, wide, tint in ((.016, .030, GOLD), (.050, .009, GOLD_LIT)):
    line_of([(c + n * .005 + (grid[-2][j][0] - c).normalized() * up_, n) for j, (c, n) in enumerate(grid[-1])], wide, tint, coat)
def worked(points, wide, tint=GOLD_LIT, out=.006, n=5):
    """A line of gold thread on the coat, given as (angle, height)."""
    flat = spline([(a, 0, z) for a, z in points], n)
    m = len(flat) - 1
    line_of([on_coat(p.x, p.z, out) for p in flat], [wide * (.35 + .65 * sin(pi * min(1, .12 + i / m * .88)) ** .6) for i in range(m + 1)], tint, coat)
def scroll(a, z, size, way, turns=1.35, wide=.014):
    """One curling wave: up from the hem and rolled in."""
    pts = [(a - way * size * 170, z - size * 1.20)]
    for t in steps(0, 1, 12):
        b, r, at = radians(-70 + 360 * turns * t), size * (1 - .80 * t), coat_at(a, z)[0]
        pts.append((a + way * math.degrees(cos(b) * r / max(.2, math.hypot(at.x, at.y))), z + sin(b) * r))
    worked(pts, wide, n=2)
for q in (1, -1):
    far = lambda a: 180 + q * a
    # Up both tails a row of breakers that get smaller.
    for a, z, s_ in ((34, .60, .075), (62, .66, .066), (90, .70, .058), (36, .80, .055), (66, .84, .046), (38, .97, .038)):
        scroll(far(a), z, s_, q)
    worked([(far(20), .50), (far(17), .70), (far(20), .90), (far(16), 1.08)], .012)
    # Down the front edges a vine, and the seams of its back.
    worked([(far(180 - edge_of(z) - 9 - 4 * sin((1.16 - z) * 21)), z) for z in steps(1.16, .56, 10)], .011, n=3)
    line_of([on_coat(far(lerp(40, 24, t)), lerp(1.60, 1.26, t), .003) for t in steps(0, 1, 6)], .007, GOLD, coat)
# Lapels, turned out wide, and a high collar round her neck.
for q in (1, -1):
    rows = []
    for z, w in ((1.688, 20), (1.655, 27), (1.61, 31), (1.555, 29), (1.49, 22), (1.42, 13), (1.36, 3)):
        row = []
        for u in steps(0, 1, 4):
            c, n = coat_at(q * (edge_of(z) - 3 + w * u), z)
            row.append((c + n * (.012 + .012 * sin(pi * u)), n))
        rows.append(row)
    sheet(rows, lambda p: GREEN_LIT.lerp(GREEN, clamp(.4 + noise.noise(p * 12))) * 1.05, trunk, .008, False, tone=(.78, 1.10))
    line_of([(r[-1][0] + r[-1][1] * .004, r[-1][1]) for r in rows], .016, GOLD, trunk)
    line_of([(r[0][0] + r[0][1] * .004, r[0][1]) for r in rows], .014, GOLD, trunk)
    line_of([(r[2][0] + r[2][1] * .004 + Z * .010 * sin(i * 2.2), r[2][1]) for i, r in enumerate(rows[1:-1])], .009, GOLD_LIT, trunk)
rows = []
for t in steps(0, 1, 4):
    row = []
    for a in steps(38, 322, 22):
        r = radians(a)
        rx, ry = .100 + .036 * t ** 1.5, .090 + .034 * t ** 1.5
        row.append((V((sin(r) * rx, -.020 + cos(r) * ry, 1.672 + (.070 + .052 * (.5 - .5 * cos(r))) * t)), V((sin(r), cos(r), -.30)).normalized()))
    rows.append(row)
sheet(rows, green, chest, .010, False, tone=(.74, 1.10))
sheet([[(c - n * .0115, -n) for c, n in r] for r in rows], LINING, chest, .001, False, tone=(.70, 1.0))
line_of([(c + n * .003 - Z * .007, n) for c, n in rows[-1]], .016, GOLD_LIT, chest)
trimmed(rows, 0, 1, .013, .003, GOLD_LIT, chest)
trimmed(rows, -1, -1, .013, .003, GOLD_LIT, chest)

tally("coat")
# ---- the sash in the harbour's blue and white, its buckle and its ends ---------------------------------------------------------------------------------------
def sash_at(a, z, out=0.):
    c, n = coat_at(a, 1.25)
    n = V((n.x, n.y, 0)).normalized()
    return V((c.x, c.y, z)) + n * (.012 + out), n
waist = lambda p: {"Hip": .5, "Torso": .5}
for k, (z, high, tint) in enumerate(((1.212, .030, NAVY), (1.238, .024, SHIRT), (1.264, .030, NAVY), (1.290, .018, SHIRT))):
    loops = []
    for t, o in ((-.5, -.012), (-.38, .008), (0, .014), (.38, .008), (.5, -.012)):
        loops.append([sash_at(a, z + t * high * 1.15 + .010 * sin(radians(a + 30 + 25 * k)), o + .004 * sin(radians(a * 3 + k * 70)))[0] for a in steps(0, 360, 28)[:-1]])
    rings(loops, cloth_(tint, .3, 20), waist, bevel=0, tone=(.70, 1.12), jitter=.03)
c, n = sash_at(0, 1.250, .016)
lathe(c - n * .006, n, ((0, .038), (.008, .046), (.014, .044), (.015, .030)), worn(GOLD), waist, 12, **metal)
lathe(c + n * .006, n, ((0, .028), (.006, .020), (.009, .004)), GOLD_LIT, waist, 8, tone=(.7, 1.15))
def loose(p):
    return mix({"Hip": 1}, {"Hip": .45, "Thigh1": .55}, ramp(p.z, 1.14, .92))
for x0, x1, l, w, tint in ((-.075, -.120, .44, .070, NAVY), (-.050, -.060, .33, .060, SHIRT)):
    rows = []
    for t in steps(0, 1, 7):
        c = V((lerp(x0, x1, t), .150 + .070 * t ** .8 + .008 * sin(t * 8 + x0 * 50) + (.012 if tint is NAVY else 0), 1.225 - l * t))
        rows.append([(c + X * w * (.45 + .55 * min(1, t * 2)) * .5 * u + Y * .010 * (1 - u * u) - Z * .030 * abs(u + .4) * (t == 1), V((u * .3, 1, .1)).normalized()) for u in (-1, -.4, .4, 1)])
    sheet(rows, cloth_(tint, .3, 30, 5), loose, .006, False, tone=(.70, 1.12))
    line_of([(c + n * .003 + Z * .024, n) for c, n in rows[-1]], .018, GOLD, loose)
    line_of([(c + n * .003 + Z * .052, n) for c, n in rows[-1]], .008, GOLD, loose)

tally("sash")
# ---- legs: dark breeches, high boots with turned tops, a steel guard on the shin -----------------------------------------------------------------------------------------
def one_leg(q):
    x, shin = q * .136, only("Shin" + side(q))
    rows = [[V((q * (cx + sin(a) * rx * f), cy + cos(a) * ry * f, z)) for a, f in [(2 * pi * k / 16, 1 + .03 * cos(k * pi)) for k in range(16)]]
            for z, cx, cy, rx, ry in ((1.225, .066, -.002, .082, .104), (1.15, .090, -.004, .092, .112), (1.05, .116, .000, .092, .106), (.92, .130, .004, .086, .096), (.80, .136, .008, .078, .088), (.70, .136, .010, .070, .076), (.62, .136, .004, .068, .072), (.54, .136, .000, .064, .066))]
    rings(rows, cloth_(TROUSER, .28, 9), leg_, bevel=0, tone=(.68, 1.14), jitter=.03)
    rings([[V((x + sin(a) * rx, cy + cos(a) * ry, z)) for a in [2 * pi * k / 16 for k in range(16)]] for z, cy, rx, ry in ((.150, -.012, .052, .062), (.20, -.012, .053, .062), (.30, -.016, .062, .072), (.42, -.016, .072, .082), (.52, -.008, .073, .080), (.590, -.002, .077, .083))],
          lambda p: LEATHER.lerp(LEATHER_LIT, clamp(.35 + noise.noise(V((p.x * 14, p.y * 14, p.z * 6))) + .5 * clamp((p.z - .4) / .2))), boot, bevel=0, tone=(.66, 1.16), jitter=.03)
    # Turned down at the top, with a gold edge and a point in front.
    rows = []
    for t in steps(0, 1, 3):
        row = []
        for a in steps(0, 2 * pi, 18)[:-1]:
            r = .082 + .020 * sin(pi * (.25 + .6 * t))
            row.append((V((x + sin(a) * r, -.002 + cos(a) * (r + .005), .612 - (.070 + .035 * max(0, cos(a)) ** 3) * t)), V((sin(a), cos(a), .25)).normalized()))
        rows.append(row)
    sheet(rows, lambda p: LEATHER_LIT * (1 + .25 * noise.noise(p * 18)), shin, .010, True, tone=(.70, 1.16))
    line_of([(c + n * .003 + Z * .008, n) for c, n in rows[-1] + rows[-1][:1]], .016, GOLD, shin)
    rows = [[(V((x + sin(a) * (rx + .012), cy + cos(a) * (ry + .014 + .010 * cos(a * 2)), z + .030 * (abs(a) < .1) * (1 if z > .4 else -1))), V((sin(a), cos(a), 0))) for a in steps(-.95, .95, 6)] for z, cy, rx, ry in ((.500, -.008, .073, .080), (.42, -.016, .072, .082), (.32, -.016, .063, .073), (.225, -.012, .055, .064))]
    sheet(rows, lambda p: STEEL.lerp(STEEL_LIT, clamp((p.y - .04) / .03)), shin, .010, False, tone=(.62, 1.10))
    for col in (0, -1):
        line_of([(r[col][0] + r[col][1] * .003, r[col][1]) for r in rows], .012, GOLD, shin)
    for r in (rows[0], rows[-1]):
        line_of([(c + n * .003, n) for c, n in r], .012, GOLD, shin)
    sole = lambda pts: [V((x + sx * w, y, z)) for y, w, z in pts for sx in (-1, 1)]
    hull(sole(((-.098, .034, .030), (-.094, .040, .085), (-.060, .046, .165), (.040, .046, .165), (.075, .046, .115), (.150, .050, .078), (.186, .038, .056), (.202, .022, .042), (.150, .056, .030), (.05, .050, .030), (-.05, .042, .030))), lambda p: LEATHER.lerp(LEATHER_LIT, clamp((p.z - .06) / .10) * .8), boot, bevel=.006, tone=(.70, 1.14))
    hull(sole(((-.104, .038, .0), (-.104, .038, .042), (-.03, .046, .042), (.05, .054, .028), (.150, .062, .028), (.190, .042, .032), (.212, .024, .036), (.212, .024, .016), (.180, .044, .002), (.150, .060, .0), (.05, .050, .0))), LEATHER * .5, boot, bevel=0, tone=(.8, 1.1))
    hull(sole(((.152, .051, .032), (.152, .049, .082), (.188, .041, .063), (.210, .024, .050), (.215, .024, .034))), worn(GOLD), boot, bevel=.003, tone=(.66, 1.16), edge=.2)
    for y, z, w in ((.062, .135, .050), (.010, .180, .050)):
        tube([V((x + sin(a) * (w + .008), y - (1 - cos(a)) * .055, z - (1 - cos(a)) * .030)) for a in steps(-pi / 2, pi / 2, 6)], (.0100,) * 7, LEATHER_LIT * .9, boot, n=5, flat=1.4, bevel=0)
    stud(V((q * (.136 + .056), .040, .125)), V((q, .3, .1)), .014, GOLD_LIT, boot)
sides(one_leg)

tally("legs")
# ---- arms: green sleeves with turned-up gold cuffs, bright steel over the forearm, gloves ---------------------------------------------------------------------------------------
def one_arm(q):
    s, x = side(q), q * SHO.x
    ringed = lambda z, rx, ry=None, cy=0., cx=0.: [V((x + q * cx + sin(a) * rx, cy + cos(a) * (ry or rx), z)) for a in [2 * pi * k / 14 for k in range(14)]]
    rings([ringed(1.715, .040, .050, 0, -.040), ringed(1.695, .066, .076, 0, -.020), ringed(1.645, .080, .088), ringed(1.56, .078, .086), ringed(1.47, .074, .080), ringed(1.385, .072, .076, -.004), ringed(1.325, .073, .076, -.006), ringed(1.285, .070, .074, -.004), ringed(1.245, .066, .070)],
          lambda p: GREEN.lerp(GREEN_DEEP, clamp(.35 + .9 * sin(p.z * 55 + p.y * 18) * clamp((1.5 - p.z) / .2))).lerp(GREEN_LIT, clamp((p.z - 1.45) / .2) * .4), sleeve, bevel=0, tone=(.70, 1.12), jitter=.02)
    # The cuff stands away from the arm and ends in a point outside.
    low = only("Lower" + s)
    rows = []
    for t in steps(0, 1, 3):
        rows.append([(V((x + sin(a) * (.074 + .026 * t), cos(a) * (.078 + .026 * t), 1.205 + (.085 + .030 * max(0, q * sin(a)) ** 2) * t)), V((sin(a), cos(a), -.25)).normalized()) for a in [2 * pi * k / 16 for k in range(16)]])
    sheet(rows, lambda p: GREEN_LIT * (1 + .2 * noise.noise(p * 20)), low, .010, True, tone=(.74, 1.12))
    for r, o in ((rows[-1], -.009), (rows[0], .009)):
        line_of([(c + n * .003 + Z * o, n) for c, n in r + r[:1]], .018, GOLD_LIT if r is rows[-1] else GOLD, low)
    # Bracer: a plate of three laps, gold at the edges, a ridge outside.
    rings([ringed(1.225, .054, .056), ringed(1.12, .046, .048), ringed(1.055, .038, .040), ringed(1.030, .036, .038)], LEATHER, forearm, bevel=0, tone=(.7, 1.1))
    for z0, z1, r0, r1 in ((1.222, 1.150, .066, .062), (1.162, 1.095, .062, .056), (1.107, 1.045, .056, .051)):
        rows = [[(V((x + sin(a) * r * (1 + .16 * max(0, cos(a - q * pi / 2)) ** 6), cos(a) * r, z)), V((sin(a), cos(a), 0))) for a in [2 * pi * k / 16 for k in range(16)]] for z, r in ((z0, r0 + .002), (lerp(z0, z1, .5), (r0 + r1) / 2 + .001), (z1, r1 + .003))]
        sheet(rows, lambda p, q=q: STEEL.lerp(STEEL_LIT, clamp(.25 + .9 * (p.y / .055) + q * (p.x - x) * 5)).lerp(STEEL_DEEP, clamp(-p.y / .05) * .6), forearm, .007, True, tone=(.70, 1.08))
        line_of([(c + n * .003 + Z * .006, n) for c, n in rows[-1] + rows[-1][:1]], .012, GOLD, forearm)
    # Gloves: the back of the hand, a knuckle plate, four fingers in two parts and a thumb, closed round a shaft that runs ahead.
    hand, F = only("Hand" + s), m_(FIST, q)
    P = lambda a, b, c: F + V((q * a, b, c))
    glove = lambda p: LEATHER.lerp(LEATHER_LIT, clamp(.4 + noise.noise(p * 40)))
    tube([P(.004, 0, .100), P(.010, 0, .074), P(.026, .000, .050)], (.036, .038, .040), glove, forearm, n=10, flat=.9, bevel=0, tone=(.72, 1.12))
    band(P(.006, 0, .088), Z, .034, .045, .010, worn(GOLD), forearm, 12, bevel=.002, tone=(.66, 1.14))
    hull([P(a, b, c) for a, b, c in ((.018, -.036, .062), (.018, .036, .062), (.044, -.034, .056), (.044, .034, .056), (.062, -.046, .012), (.062, .046, .012), (.056, -.046, -.026), (.056, .046, -.024), (.034, -.046, -.026), (.034, .046, -.024), (.028, -.040, .030), (.028, .044, .030))], glove, hand, bevel=.006, tone=(.72, 1.14))
    hull([P(a, b, c) for a, b, c in ((.050, -.030, .050), (.050, .030, .050), (.066, -.042, .014), (.066, .042, .014), (.062, -.044, -.020), (.062, .044, -.020), (.072, 0, .012), (.058, 0, .054))], STEEL.lerp(STEEL_LIT, .5), hand, bevel=.003, tone=(.62, 1.10), edge=.2)
    for b, r in ((.0355, .0128), (.0120, .0135), (-.0115, .0132), (-.0345, .0118)):
        K0, K1, K2, K3 = P(.046, b, -.014), P(.026, b, -.056), P(-.024, b * .97, -.052), P(-.044, b * .94, -.016)
        tube([K0, P(.044, b, -.040), K1], (r * 1.08, r * 1.10, r), glove, only("Fingers" + s), n=7, bevel=0, tone=(.72, 1.14))
        tube([K1, P(.002, b, -.062), K2, K3, K3 + V((q * .006, 0, .014))], (r, r, r * .98, r * .90, r * .45), glove, only("Tips" + s), n=7, bevel=0, tone=(.72, 1.14))
    tube([P(.034, .030, .040), P(.006, .054, .038), P(-.026, .050, .022), P(-.044, .036, .002), P(-.046, .026, -.012)], (.0175, .0165, .0150, .0135, .007), glove, only("Thumb" + s), n=8, bevel=0, tone=(.72, 1.14))
sides(one_arm)

tally("arms")
# ---- shoulders: gull's feathers in four rows under a brass-bound edge ----------------------------------------------------------------------------------------------------------------
def one_wing(q):
    C = V((q * .235, -.004, 1.630))
    def on(u, v, out=0.):
        """u: from in front (-1) over the shoulder to behind (1). v: from beside the neck (0) down over the arm (1)."""
        th, ph = radians(lerp(-38, 112, v)), radians(u * 72)
        d = V((q * sin(th), -sin(ph) * cos(th * .35), cos(th) * cos(ph * .55))).normalized()
        return C + V((d.x * .148, d.y * .150, d.z * .110)) + d * out, d
    sheet([[on(u, v, .006) for u in steps(-1, 1, 10)] for v in steps(0, .80, 6)], FEATHER_DEEP.lerp(FEATHER, .4), wing, .008, False, tone=(.70, 1.0))
    for r, (v, k, long, wide) in enumerate(((1.0, 7, .190, .092), (.78, 7, .170, .086), (.56, 6, .145, .080), (.33, 5, .115, .076))):
        for j in range(k):
            u = lerp(-.96, .96, (j + (.5 if r % 2 else .25)) / (k - .25)) + random.uniform(-.03, .03)
            a, n = on(u, max(.07, v - .30), .012 + .004 * r)
            m, nm = on(u * 1.03, v, .026 + .006 * r)
            way = (m - a).normalized()
            tip = m + way * long * random.uniform(.40, .54) + nm * .006 - Z * .026
            s_, far = way.cross(nm).normalized(), (tip - a).length
            # A feather: bent, a quill down its middle, white at the end and shaded where the next row covers it.
            path = [(a, .55), (a.lerp(m, .55) + nm * .008, .95), (m, 1.), (m.lerp(tip, .55) + nm * .003, .78), (tip, .10)]
            rows = [[(c + s_ * wide * w * .5 * e - nm * abs(e) * .010, nm) for e in (-1, 0, 1)] for c, w in path]
            sheet(rows, lambda p, a=a, far=far: FEATHER_DEEP.lerp(FEATHER, clamp((p - a).length / far * 1.7)).lerp(FEATHER_LIT, clamp((p - a).length / far * 2.4 - 1.2)), wing, .007, False, tone=(.76, 1.06), jitter=.05)
            line_of([(g[1][0] + nm * .0015, nm) for g in rows[1:4]], .0070, FEATHER_DEEP * 1.1, wing)
    # The brass edge toward her neck, with four studs, holds them.
    us = steps(-1.02, 1.02, 12)
    sheet([[on(u, .045 + d, .046 + o) for u in us] for d, o in ((-.10, -.030), (-.07, .000), (.07, .006), (.11, -.014))], worn(GOLD), chest, .008, False, tone=(.64, 1.16))
    for u in (-.78, -.26, .26, .78):
        c, n = on(u, .045, .050)
        stud(c, n, .013, NAVY_LIT if abs(u) < .5 else GOLD_LIT, chest)
sides(one_wing)
# A chain from shoulder to shoulder over the waistcoat.
links = spline([(.150, .118, 1.655), (.085, .175, 1.605), (0, .195, 1.588), (-.085, .175, 1.605), (-.150, .118, 1.655)], 6)
for i, (a, b) in enumerate(zip(links, links[1:])):
    d = (b - a).normalized()
    band((a + b) / 2, d.cross(V((0, 1, .3)) if i % 2 else Z), .0050, .0125, .0040, GOLD_LIT if i % 2 else GOLD, chest, 7, bevel=0)

tally("shoulders")
# ---- the crook: a harbour hook in brass, long as a pike --------------------------------------------------------------------------------------------------------------------------------------------
hook = only("Hook")
H = lambda x, y, z=0.: FIST + V((-x, -y, z))                         # the same numbers as on her rig: -y toward the hook, its bend at (.17, -2.13)
tube([H(0, .50), H(0, .1), H(0, -.6), H(0, -1.2), H(0, -1.60)], (.030, .031, .031, .031, .034), lambda p: lin("6d4527") * (1 + .35 * noise.noise(V((p.x * 60, p.y * 5, p.z * 60)))), hook, n=10, bevel=0, tone=(.66, 1.2))
for y0, y1 in ((.36, -.20), (-.52, -.86)):
    # Wound with cord where she holds it.
    for k in range(int((y0 - y1) / .022)):
        band(H(0, y0 - .011 - k * .022), (.25, 1, 0), .028, .0385, .0095, (NAVY if k % 6 < 3 else SHIRT) * (1 - .08 * (k % 2)), hook, 9, bevel=0, tone=(.72, 1.1))
for y, r, h in ((.375, .048, .016), (-.235, .046, .016), (-.50, .044, .014), (-.89, .046, .016), (-1.22, .046, .018), (-1.50, .054, .026), (-1.62, .062, .030)):
    lathe(H(0, y + h), Y, ((0, r * .78), (h * .5, r), (h * 1.5, r), (h * 2, r * .78)), worn(GOLD), hook, 12, **metal)
lathe(H(0, .38), -Y, ((0, .034), (.04, .046), (.09, .056), (.14, .046), (.17, .020), (.22, .004)), worn(GOLD), hook, 12, **metal)
# The hook: thick at the bend, a bright ground edge inside, rolled in at its point like a wave.
bend = spline([(0, -1.60, 0), (-.030, -1.76, 0), (-.030, -1.93, 0), (.040, -2.075, 0), (.170, -2.130, 0), (.300, -2.085, 0), (.372, -1.965, 0), (.352, -1.835, 0), (.262, -1.790, 0), (.215, -1.850, 0)], 4)
m = len(bend) - 1
loops, inner = [], []
for i, p in enumerate(bend):
    t = i / m
    d = (bend[min(i + 1, m)] - bend[max(i - 1, 0)]).normalized()
    inward = V((-d.y, d.x, 0))                                       # to the left of the way, which is where it curls
    wide = lerp(.050, .066, clamp(t / .4)) if t < .4 else lerp(.066, .012, ((t - .4) / .6) ** 1.6)
    thick = lerp(.036, .030, t) * (1 if t < .75 else 1 - .7 * (t - .75) / .25)
    loops.append([H(*(p + inward * wide * a + Z * thick * b)) for a, b in ((-1, .45), (-1, -.45), (-.45, -1), (.35, -.9), (1.08, 0), (.35, .9), (-.45, 1))])
    inner.append((p, inward, wide, thick))
rings(loops, lambda p: GOLD.lerp(GOLD_LIT, clamp(.45 + .5 * noise.noise(p * 14))), hook, bevel=0, tone=(.70, 1.14), jitter=.03)
for z_ in (1, -1):
    line_of([(H(*(p + i_ * w * .72 + Z * z_ * (t_ * .50 + .0025))), V((0, 0, z_))) for p, i_, w, t_ in inner[3:-2]], [w * .60 for _, _, w, _ in inner[3:-2]], STEEL_LIT * 1.08, hook)
# A fin behind the bend, so that it reads as a weapon from above.
hull([H(-.060, -1.70, z) for z in (-.012, .012)] + [H(-.050, -1.92, z) for z in (-.014, .014)] + [H(-.150, -1.985, 0), H(-.105, -1.86, 0)], worn(GOLD_LIT), hook, bevel=.003, tone=(.66, 1.14), edge=.2)
tally("crook")
