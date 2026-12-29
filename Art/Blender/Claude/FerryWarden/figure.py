"""The Ferry Warden herself: bones, head, hat, plait, coat of reeds, arms, sea boots, the steering oar and the ballast yoke. Run by build.py; not a script of its own.

Modelled facing +Y with her right at +X, standing straight with both arms down. All bones hang from Root; build.py says where each is.
Made toward docs/gameplay/guard-boss-ferry/DESIGN.md: a massive old ferrywoman, a bell of golden reeds in three layers over wide sea boots.
"""
SKIN, SKIN_LIT, SKIN_DEEP, LIP = lin("a96f4e"), lin("cf9369"), lin("663b30"), lin("8c4a44")
HAIR, HAIR_LIT, HAIR_DEEP = lin("37303f"), lin("a7a0ab"), lin("1f1a26")
OIL, OIL_LIT, OIL_DEEP = lin("263f6e"), lin("4f76ad"), lin("152445")                          # the oilskin of her hat
WOOL, WOOL_LIT, WOOL_DEEP = lin("3b4a6b"), lin("5b6f96"), lin("232c47")
WINE, WINE_LIT, WINE_DEEP = lin("8c2f45"), lin("bd5560"), lin("521b30")
REEDS, REEDS_LIT, REEDS_OLD, REEDS_WET = lin("b08d4c"), lin("dfc684"), lin("75593f"), lin("43333f")
HIDE, HIDE_LIT, HIDE_DEEP = lin("5a3d33"), lin("8a5f45"), lin("2f2226")
ROPE_, ROPE_LIT, ROPE_DEEP, INK = lin("a8957a"), lin("d8c9a6"), lin("5d5049"), lin("221a26")
TROUSER = lin("3a3444")
WOOD_, WOOD_LIT, WOOD_DEEP = lin("8d6a5c"), lin("bd9680"), lin("553b41")
IRON_, IRON_LIT, IRON_DEEP = lin("565366"), lin("9492a6"), lin("35313f")
LEAD, LEAD_LIT, LEAD_DEEP = lin("6c7082"), lin("a3a8b8"), lin("414352")

# ---- where things are in the pose it is bound in --------------------------------------------------------------------------------
HIPS, WAIST, NECK_ = V((0, 0, .98)), V((0, 0, 1.12)), V((0, .035, 1.645))
SHO, ELB, FIST = V((.410, 0, 1.520)), V((.410, 0, 1.145)), V((.410, 0, .775))
LEG, KNE, ANK = V((.200, 0, .98)), V((.200, 0, .570)), V((.200, 0, .170))
side = lambda q: "_r" if q > 0 else "_l"
m_ = lambda v, q: V((v.x * q, v.y, v.z))
BIGHAND = 1.42
KNUCKLE, JOINT_, THUMB_ = V((.050, 0, -.022)) * BIGHAND, V((.028, 0, -.066)) * BIGHAND, V((.034, .042, .034)) * BIGHAND
GRIP = V((.004, 0, -.032)) * BIGHAND                                  # where a shaft runs through her fist, along the hand's Y
CHAIN = [40 + 35 * i for i in range(9)]                               # nine strands of reeds; the coat is open in front
MID_TOP, MID_HEM, TOP, MIDDLE, HEM = 1.34, .86, 1.00, .72, .42

BELL = {"ruff": ((0, 1.665, .165, .150, .020), (.18, 1.655, .310, .235, .010), (.42, 1.605, .475, .345, .0), (.72, 1.475, .590, .430, -.004), (1, 1.300, .655, .485, -.006)),
        "mid": ((0, 1.420, .425, .335, .0), (.30, 1.270, .515, .425, .0), (.65, 1.080, .600, .510, .0), (1, .860, .670, .580, .0)),
        "low": ((0, 1.020, .530, .465, .0), (.35, .830, .640, .575, .0), (.70, .630, .720, .655, .0), (1, .420, .785, .720, .0))}
def bell_at(tier, a, t, out=0.):
    """A place on one layer of the coat: angle (0 ahead, 90 her right, 180 behind), how far down, a point and which way is out."""
    knots = BELL[tier]
    for (t0, *u), (t1, *w) in zip(knots, knots[1:]):
        if t <= t1 or t1 == 1:
            k = (t - t0) / (t1 - t0)
            z, rx_, ry_, cy = (lerp(i, j, k) for i, j in zip(u, w))
            slope = math.atan2((w[1] - u[1]) + (w[2] - u[2]), 2 * (u[0] - w[0]))
            break
    r = radians(a)
    n = V((sin(r) * ry_, cos(r) * rx_, 0)).normalized()
    n = (n * cos(slope) + Z * sin(slope)).normalized()
    return V((sin(r) * rx_, cy + cos(r) * ry_, z)) + n * out, n
def strand_at(tier, i, z):
    """Where strand i hangs at a height."""
    knots = BELL[tier]
    for (t0, z0, *_), (t1, z1, *_) in zip(knots, knots[1:]):
        if z >= z1 or t1 == 1:
            return bell_at(tier, CHAIN[i], lerp(t0, t1, (z0 - z) / (z0 - z1)))[0]

rest_ = {"Root": V((0, 0, 0)), "Hip": HIPS, "Torso": WAIST, "Head": NECK_, "Oar": V((0, .60, 1.0)), "Yoke": V((0, -.215, 1.700))}
for q in (1, -1):
    s = side(q)
    rest_.update({"Boot" + s: V((q * LEG.x, 0, 0)), "Thigh" + s: m_(LEG, q), "Shin" + s: m_(KNE, q), "Upper" + s: m_(SHO, q), "Lower" + s: m_(ELB, q), "Hand" + s: m_(FIST, q), "Flap" + s: V((q * .30, 0, 1.590)),
                  "Fingers" + s: m_(FIST + KNUCKLE, q), "Tips" + s: m_(FIST + JOINT_, q), "Thumb" + s: m_(FIST + THUMB_, q), "Lead" + s: V((q * .90, -.215, 1.655))})
PLAIT = [V((-.120, .150, 1.690)), V((-.235, .420, 1.500)), V((-.262, .520, 1.270)), V((-.245, .540, 1.030))]
for i in range(3):
    rest_["Plait%d" % i] = PLAIT[i]
for i in range(9):
    rest_["Mid%d" % i] = strand_at("mid", i, MID_TOP)
    rest_["Reed%d" % i], rest_["ReedLow%d" % i] = strand_at("low", i, TOP), strand_at("low", i, MIDDLE)
rig = skeleton([(n, p, p + V((0, .15, 0)), None if n == "Root" else "Root") for n, p in rest_.items()])

head, hips, chest = only("Head"), only("Hip"), only("Torso")
of = lambda p: side(p.x)
def trunk(p):
    return mix({"Hip": 1}, {"Torso": 1}, ramp(p.z, 1.04, 1.24))
def sleeve(p):
    s = of(p)
    w = mix({"Torso": 1}, {"Upper" + s: 1}, ramp(p.z, SHO.z + .07, SHO.z - .08) * clamp((abs(p.x) - .24) / .12))
    return mix(w, {"Lower" + s: 1}, ramp(p.z, ELB.z + .06, ELB.z - .06))
def forearm(p):
    s = of(p)
    return mix({"Lower" + s: 1}, {"Hand" + s: 1}, ramp(p.z, FIST.z + .150, FIST.z + .090))
def leg_(p):
    s = of(p)
    w = mix({"Shin" + s: 1}, {"Thigh" + s: 1}, ramp(p.z, KNE.z - .07, KNE.z + .07))
    return mix(w, {"Hip": 1}, ramp(p.z, LEG.z - .13, LEG.z + .06) * (1 if abs(p.x) > .05 else 1.2))
def boot(p):
    s = of(p)
    return mix({"Boot" + s: 1}, {"Shin" + s: 1}, ramp(p.z, .15, .25))
def ruff(p):
    """The uppermost reeds lie on her shoulders and are lifted with her arms."""
    return mix({"Torso": 1}, {"Flap" + of(p): 1}, ramp(abs(p.x), .20, .42))
turned = lambda p: math.degrees(math.atan2(p.x, p.y + .01)) % 360
def near_strands(p):
    i = clamp((turned(p) - CHAIN[0]) / 35, 0, 8)
    lo = min(7, int(i))
    k = (i - lo) ** 2 * (3 - 2 * (i - lo))
    return (lo, 1 - k), (lo + 1, k)
def low_(p):
    k = clamp(ramp(p.z, MIDDLE + .10, MIDDLE - .10))
    w = {}
    for n, share in near_strands(p):
        w["Reed%d" % n], w["ReedLow%d" % n] = share * (1 - k), share * k
    w = {n: v for n, v in w.items() if v > .001}
    return mix(w, {"Hip": 1}, ramp(p.z, .93, 1.03))
def mid_(p):
    w = {"Mid%d" % n: share for n, share in near_strands(p) if share > .001}
    return mix(w, {"Torso": .75, "Hip": .25}, ramp(p.z, 1.22, 1.38))

def line_of(line, wide, tint, weight, **kw):
    """A flat strip on a surface, every piece facing its own way out."""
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
cloth_ = lambda c, k=.22, sx=11., sz=3.4: (lambda p: c * (1 + k * noise.noise(V((p.x * sx, p.y * 9, p.z * sz)))))
def rope_on(points, r, weight, into=None, n=6, closed=False, base=None, lit_=None, dark=None):
    """A twisted rope along a line: every third strand is dark, and they wind round it."""
    path = [V(p) for p in points]
    loops, shades = [], {}
    base, lit_, dark = base or ROPE_, lit_ or ROPE_LIT, dark or ROPE_DEEP
    key = lambda p: (round(p.x, 4), round(p.y, 4), round(p.z, 4))
    for i, p in enumerate(path):
        d = (path[(i + 1) % len(path)] - path[i - 1]).normalized() if closed or 0 < i < len(path) - 1 else (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        u = d.cross(Z if abs(d.z) < .9 else Y).normalized()
        w = d.cross(u)
        row = []
        for k in range(n):
            deep = (k + i) % 3 == 0
            q = p + (u * cos(2 * pi * k / n) + w * sin(2 * pi * k / n)) * r * (.82 if deep else 1.06)
            shades[key(q)] = dark if deep else lit_ if (k + i) % 3 == 2 else base
            row.append(q)
        loops.append(row)
    rings(loops, lambda p: shades.get(key(p), base), weight, into=into, closed=closed, bevel=0, tone=(.66, 1.12), jitter=.03, edge=0)

# ---- the head, worked on in a size of its own and then set on its neck -------------------------------------------------------------
face_from = len(BODY)
def skull(p):
    """Broad and heavy: full cheeks, a wide jaw, a strong nose, a chin that has made up its mind."""
    x = V((abs(p.x), p.y, p.z))
    d = egg(x, (0, -.012, 1.826), (.098, .110, .104))
    d = melt(d, egg(x, (0, .020, 1.752), (.086, .076, .088)), .040)
    d = melt(d, pill(x, (.070, -.006, 1.744), (.040, .058, 1.690), .0240, .0215), .030)
    d = melt(d, egg(x, (.056, .068, 1.768), (.030, .025, .0215)), .022)
    d = melt(d, pill(x, (.012, .096, 1.8130), (.056, .076, 1.8130), .0105, .0095), .016)
    d = -melt(-d, egg(x, (.0370, .110, 1.791), (.022, .018, .0125)), .016)
    d = melt(d, pill(x, (0, .095, 1.806), (.0, .119, 1.766), .0080, .0120), .014)
    d = melt(d, egg(x, (0, .1200, 1.7570), (.0165, .0150, .0125)), .009)
    d = melt(d, egg(x, (.0180, .1060, 1.7540), (.0110, .0120, .0090)), .007)
    d = melt(d, egg(x, (0, .0880, 1.7235), (.032, .0170, .0085)), .012)
    d = melt(d, egg(x, (0, .0860, 1.7130), (.026, .0165, .0070)), .010)
    return melt(d, egg(x, (0, .0760, 1.6870), (.030, .0200, .0190)), .020)
def outward(p, e=.0012):
    return V((skull(p + X * e) - skull(p - X * e), skull(p + Y * e) - skull(p - Y * e), skull(p + Z * e) - skull(p - Z * e))).normalized()
def face_at(x, z, out=.0009):
    p = trace(skull, (x, .24, z), (0, -1, 0), .32)
    n = outward(p)
    return p + n * out, n
def skin(p):
    x = abs(p.x)
    c = SKIN.lerp(SKIN_LIT, clamp((p.z - 1.73) / .11) * .40)
    c = c.lerp(lin("c9715a"), .50 * clamp(1 - abs(x - .058) / .026) * clamp(1 - abs(p.z - 1.768) / .022) * (p.y > .04))          # cheeks the wind has reddened
    c = c.lerp(LIP, .30 * clamp(1 - x / .022) * clamp(1 - abs(p.z - 1.757) / .016) * (p.y > .10))
    c = c.lerp(SKIN_DEEP, .60 * clamp(1 - abs(x - .038) / .030) * clamp(1 - abs(p.z - 1.797) / .015) * (p.y > .06))
    c = c.lerp(SKIN_DEEP, .45 * clamp((x - .044) / .022) * clamp(1 - abs(p.z - (1.734 + (x - .05) * .5)) / .020) * (p.y > .02))
    return c.lerp(SKIN_DEEP, .85 * clamp((1.672 - p.z) / .012))
CENTRE = V((0, .010, 1.776))
half = [0, 2.5, 5, 7.5, 10, 13.5, 17, 21, 25, 30, 36, 43, 52, 64, 80, 105, 140, 180]
rise = [86, 55, 35, 26, 21, 17.5, 15, 12.5, 10, 7.5, 5, 2.5, 0, -2.5, -5, -7.5, -10, -12.5, -15, -17.5, -20, -22.5, -25, -28, -32, -37, -44, -54, -66]
loops = []
for e in rise:
    row = []
    for a in [-a for a in half[1:-1]][::-1] + half:
        d = V((sin(radians(a)) * cos(radians(e)), cos(radians(a)) * cos(radians(e)), sin(radians(e))))
        row.append(trace(skull, CENTRE + d * .26, -d, .32))
    loops.append(row)
rings(loops, skin, head, bevel=0, tone=(.95, 1.04), jitter=0, edge=0)

def on_face(points, tint, out, **kw):
    for q in (1, -1):
        rim = [face_at(q * x, z, out)[0] for x, z in points]
        c, n = face_at(q * sum(x for x, _ in points) / len(points), sum(z for _, z in points) / len(points), out)
        fan(rim, c, n, tint, head, **kw)
def along(values, t):
    i = min(len(values) - 2, int(t * (len(values) - 1)))
    return lerp(values[i], values[i + 1], t * (len(values) - 1) - i)
def line_on(points, wide, tint, out, twice=True, n=4):
    for q in ((1, -1) if twice else (1,)):
        flat = spline([(x, 0, z) for x, z in points], n)
        line_of([face_at(q * p.x, p.z, out) for p in flat], [along(wide, i / (len(flat) - 1)) for i in range(len(flat))], tint, head, tone=(1, 1), jitter=0)
# Eyes: dark, steady, narrowed against the wind.
X0, Z0, WIDE = .0375, 1.7905, .0195
upper = lambda u: Z0 + .0004 * u + .0054 * (1 - abs(u) ** 2.4)
lower = lambda u: Z0 + .0004 * u - .0044 * (1 - abs(u) ** 2.)
us = steps(-1, 1, 8)
on_face([(X0 + WIDE * u, upper(u)) for u in us] + [(X0 + WIDE * u, lower(u)) for u in us[::-1][1:-1]], lin("efe6da"), .0010)
iris = [((cos(a) * .0080 - .0010) / WIDE, Z0 + .0006 + sin(a) * .0080) for a in [2 * pi * k / 14 for k in range(14)]]
on_face([(X0 + WIDE * u, max(lower(u) + .0002, min(upper(u) - .0002, z))) for u, z in iris], lin("6a4a34"), .0021)
on_face([(X0 - .0010 + cos(a) * .0040, Z0 + .0002 + sin(a) * .0040) for a in steps(0, 2 * pi, 8)[:-1]], INK * .5, .0026)
on_face([(X0 + .0018 + cos(a) * .0018, Z0 + .0026 + sin(a) * .0014) for a in steps(0, 2 * pi, 6)[:-1]], V((1, 1, 1)), .0031)
line_on([(X0 - WIDE - .0010, Z0 - .0006), (X0 - WIDE * .5, upper(-.5) + .0007), (X0 + WIDE * .2, upper(.2) + .0010), (X0 + WIDE + .0040, upper(1) - .0006)], (.0016, .0040, .0050, .0016), INK, .0032)
line_on([(X0 - WIDE * .6, lower(-.6) - .0004), (X0 + WIDE * .2, lower(.2) - .0005), (X0 + WIDE * .95, lower(.95))], (.0006, .0016, .0012), INK, .0018)
for dz, w in ((.0125, .0018), (.0175, .0012)):
    line_on([(X0 - .014, Z0 - dz), (X0 + .003, Z0 - dz - .0028), (X0 + .019, Z0 - dz + .0012)], (.0004, w, .0004), SKIN_DEEP * .9, .0014)
for k in (-1, 0, 1):
    line_on([(X0 + WIDE + .007, Z0 - .001 + k * .004), (X0 + WIDE + .019, Z0 - .001 + k * .009)], (.0015, .0004), SKIN_DEEP * .9, .0014)
line_on([(.0235, 1.7580), (.0370, 1.7450), (.0440, 1.7240)], (.0006, .0026, .0008), SKIN_DEEP * .9, .0010)
# A mouth pressed shut, its corners down.
on_face([(0, 1.7265), (.010, 1.7278), (.022, 1.7235), (.030, 1.7175), (.018, 1.7185), (0, 1.7190)], LIP, .0010)
on_face([(0, 1.7180), (.018, 1.7175), (.028, 1.7165), (.018, 1.7100), (0, 1.7085)], LIP * 1.15, .0010)
line_on([(-.034, 1.7150), (-.020, 1.7178), (0, 1.7186), (.020, 1.7178), (.034, 1.7150)], (.0008, .0026, .0028, .0026, .0008), INK * .8, .0022, twice=False)
line_on([(.0390, 1.7130), (.0410, 1.7040)], (.0020, .0004), SKIN_DEEP * .9, .0012)
for q in (1, -1):
    # Thick dark brows shot with grey, an ear with a small ring.
    brow = spline([(x, 0, z) for x, z in ((.0100, 1.8055), (.022, 1.8105), (.040, 1.8170), (.056, 1.8160), (.0720, 1.8060))], 4)
    rows = []
    for i, p in enumerate(brow):
        t = i / (len(brow) - 1)
        w = .0068 * (sin(pi * (.20 + .80 * t) ** .8) ** .55) + .0006
        rows.append([face_at(q * p.x, p.z + w * v, o) for v, o in ((-1, .0010), (-.3, .0062), (.5, .0052), (1, .0008))][::q])
    sheet(rows, lambda p: HAIR.lerp(HAIR_LIT, .35 + .4 * noise.noise(p * 160)), head, .0015, False, tone=(.80, 1.06), jitter=.03)
    E = V((q * .097, -.012, 1.776))
    rim = [E + V((q * x, y, z)) for x, y, z in ((.004, .012, .024), (.014, .004, .031), (.020, -.010, .029), (.022, -.018, .012), (.018, -.016, -.006), (.012, -.010, -.022), (.006, .002, -.032), (.001, .009, -.024))]
    hull(rim + [p - V((q * .012, -.003, 0)) for p in rim], SKIN, head, bevel=.0025, tone=(.86, 1.05), edge=.04)
    band(E + V((q * .009, .000, -.036)), (1, 0, 0), .007, .0115, .003, lin("f0c676"), head, 9, bevel=0)
# Hair: black, drawn back under the hat, grey at the temples.
for a in steps(66, 294, 13):
    r = radians(a)
    p = lambda k, z: V((sin(r) * .106 * k, -.014 + cos(r) * .118 * k, z))
    grey = .75 if abs(a - 180) > 85 else .12
    lock([p(.97, 1.835), p(1.07, 1.785), p(1.05, 1.735), p(.90, 1.690), p(.62, 1.655)], .058, .020, lambda q_, g=grey: HAIR.lerp(HAIR_LIT, g * clamp(.6 + noise.noise(q_ * 60))), head, out=lambda q_: V((q_.x, q_.y + .014, .1)), n=3, root=.8)
def hat_at(a, e, out=0.):
    r, u = radians(a), radians(e)
    d = V((sin(r) * cos(u), cos(r) * cos(u), sin(u)))
    return V((0, -.012, 1.842)) + V((d.x * .118, d.y * .134, d.z * .118)) + d * out, d
oilskin = lambda p: OIL.lerp(OIL_LIT, clamp(.15 + .9 * noise.noise(V((p.x * 13, p.y * 13, p.z * 24))) + (p.z - 1.90) * 4)).lerp(OIL_DEEP, clamp((1.80 - p.z) / .10) * .7)
sheet([[hat_at(a, e, .003 * cos(radians(a * 6)) ** 2) for a in steps(0, 360, 36)[:-1]] for e in (-5, 8, 22, 38, 54, 70, 83)], oilskin, head, .008, True, tone=(.66, 1.18), jitter=.02)
hull([hat_at(a, 82, .003)[0] for a in steps(0, 360, 10)[:-1]] + [V((0, -.012, 1.967))], OIL_LIT, head, bevel=.003, tone=(.7, 1.15))
stud(V((0, -.012, 1.968)), Z, .015, OIL_LIT, head)
for a in (0, 60, 120, 180, 240, 300):
    line_of([hat_at(a, e, .0070) for e in steps(6, 80, 6)], .008, OIL_DEEP, head)
def brim_at(a, t, out=0.):
    """The brim: short and turned up a little in front, behind a long flap down over the neck."""
    k = (.5 - .5 * cos(radians(a))) ** 1.5
    side_ = sin(radians(a)) ** 2
    wide, fall = .062 + .040 * side_ + .135 * k, lerp(-10, 46, k) + 10 * side_
    r = radians(a)
    o = V((sin(r), cos(r), 0))
    base = hat_at(a, -4, .002)[0]
    bend = radians(fall) * (.55 + .45 * t)
    c = base + (o * cos(bend) - Z * sin(bend)) * wide * t
    n = (o * sin(bend) + Z * cos(bend)).normalized()
    return c + n * out, n
sheet([[brim_at(a, t, .004 * sin(radians(a * 5)) * t) for a in steps(0, 360, 36)[:-1]] for t in (0, .35, .7, 1)], lambda p: oilskin(p).lerp(OIL_LIT, .12), head, .007, True, tone=(.66, 1.18), jitter=.02)
rim = [brim_at(a, 1., .004 * sin(radians(a * 5)) - .003)[0] for a in steps(0, 360, 36)[:-1]]
rings([[p + V((p.x, p.y + .012, 0)).normalized() * o + Z * h for p in rim] for o, h in ((-.002, -.006), (.006, 0), (-.002, .007), (-.010, 0))], OIL_LIT, head, closed=True, bevel=0, tone=(.74, 1.14), jitter=.02)
rope_on([hat_at(a, 5, .010)[0] for a in steps(0, 360, 40)[:-1]], .0095, head, closed=True)
# A reed's flower stuck behind the rope: Fenlight's own colour.
for k, (a, e) in enumerate(((62, 20), (70, 27), (55, 28))):
    c, n = hat_at(a, e, .010)
    tip = c + n * .030 + V((.020 - .02 * k, -.004, .050))
    lathe(c, (tip - c).normalized(), ((0, .003), (.012, .011), (.034, .013), (.056, .004)), lin("a48bd8").lerp(lin("d9c8f4"), .3 * k), head, 7, tone=(.74, 1.12))
HEAD_AT, BIG = V((0, .060, NECK_.z + .045)), 1.42
for o in BODY[face_from:]:
    for v in o.data.vertices:
        v.co = HEAD_AT + (v.co - V((0, 0, 1.678))) * BIG
# The plait: as thick as her wrist, over her left breast, bound with wine-red cord.
path = spline(PLAIT[:1] + PLAIT[1:], 6)
PLAITED = lin("4a4056")
def plait_w(p):
    w = mix({"Plait0": 1}, {"Plait1": 1}, ramp(p.z, 1.55, 1.45))
    return mix(mix({"Head": 1}, w, ramp(p.z, 1.70, 1.63)), {"Plait2": 1}, ramp(p.z, 1.32, 1.22))
for i in range(len(path) - 1):
    a, b = path[i], path[i + 1]
    d = (b - a).normalized()
    u = d.cross(Y).normalized()
    w = d.cross(u)
    for q in (1, -1):
        c = (a + b) / 2 + u * .026 * q + w * .006 * (1 if (i + (q > 0)) % 2 else -1)
        r = lerp(.056, .038, i / len(path))
        lean_ = (d + u * -.55 * q).normalized()
        u2 = lean_.cross(w).normalized()
        w2 = lean_.cross(u2)
        loops = [[c + lean_ * h + (u2 * cos(t) + w2 * sin(t) * .85) * r * k for t in [2 * pi * j / 7 for j in range(7)]] for h, k in ((-.040, .40), (-.018, .92), (.012, 1.), (.040, .40))]
        rings(loops, lambda p, i=i, q=q: PLAITED.lerp(HAIR_LIT, clamp((.34 if q > 0 else .04) + .5 * noise.noise(V((p.x * 60, p.y * 60, p.z * 14))))) * (1 + .3 * noise.noise(p * 50)), plait_w, bevel=0, tone=(.66, 1.16))
for k in (0, .020, .040):
    c = path[-1] + (path[-2] - path[-1]).normalized() * k
    band(c, path[-1] - path[-2], .022, .048, .010, WINE_LIT if k == .020 else WINE, plait_w, 9, bevel=0)
lock([path[-1], path[-1] - Z * .060, path[-1] - Z * .130 + Y * .006], .072, .036, HAIR.lerp(HAIR_LIT, .25), plait_w, out=lambda p: Y, n=2, taper=.3)
tally("head")

# ---- tunic: dark blue wool, a rope for a belt, a scarf the colour of wine -----------------------------------------------------------------
LEVELS = ((1.665, .150, .135, .030), (1.630, .260, .180, .012), (1.560, .355, .225, .0), (1.430, .365, .270, .008), (1.280, .365, .300, .014), (1.120, .380, .320, .010), (.980, .400, .335, .004), (.820, .415, .350, .0), (.660, .435, .370, .0))
def tunic_at(a, z, out=0.):
    for (z0, *u), (z1, *w) in zip(LEVELS, LEVELS[1:]):
        if z >= z1 or z1 == LEVELS[-1][0]:
            t = clamp((z0 - z) / (z0 - z1), -.3, 1.3)
            rx_, ry_, cy = (lerp(i, j, t) for i, j in zip(u, w))
            slope = math.atan2((w[0] - u[0]) + (w[1] - u[1]), 2 * (z0 - z1))
            break
    r = radians(a)
    n = V((sin(r) * ry_, cos(r) * rx_, 0)).normalized()
    n = (n * cos(slope) + Z * sin(slope)).normalized()
    fold = .012 * sin(radians(a * 11)) * clamp((1.02 - z) / .25) + .006 * sin(radians(a * 8 + z * 300)) * clamp((1.2 - abs(z - 1.2) * 6))
    return V((sin(r) * rx_, cy + cos(r) * ry_, z)) + n * (out + fold), n
def skirt(p):
    k = clamp(.5 + p.x / .40)
    return trunk(p) if p.z > 1.0 else mix({"Hip": .45, "Thigh_r": .55 * k, "Thigh_l": .55 * (1 - k)}, {"Hip": 1}, ramp(p.z, .74, 1.0))
def wool(p):
    c = WOOL.lerp(WOOL_LIT, clamp(.25 + .9 * noise.noise(V((p.x * 10, p.y * 10, p.z * 5)))) * .7).lerp(WOOL_DEEP, clamp((.95 - p.z) / .3) * .7)
    return c * (1 + .10 * sin(p.z * 260))
sheet([[tunic_at(a, z) for a in steps(0, 360, 44)[:-1]] for z in (1.66, 1.63, 1.56, 1.49, 1.42, 1.34, 1.26, 1.18, 1.10, 1.02, .94, .86, .76, .66)], wool, skirt, .012, True, tone=(.68, 1.12), jitter=.02)
hull([tunic_at(a, 1.66, -.01)[0] for a in steps(0, 360, 12)[:-1]] + [V((0, .035, 1.70)), V((.05, .04, 1.69)), V((-.05, .04, 1.69))], SKIN_DEEP, chest, bevel=0)
line_of([(tunic_at(a, .685, .004)) for a in steps(0, 360, 44)], .032, WINE_DEEP, skirt)
line_of([(tunic_at(a, .72, .004)) for a in steps(0, 360, 44)], .009, ROPE_, skirt)
waist = lambda p: {"Hip": .7, "Torso": .3}
for k, z in enumerate((1.055, 1.005)):
    rope_on([tunic_at(a, z - .016 * cos(radians(a)), .022)[0] for a in steps(0, 360, 52)[:-1]], .025, waist, closed=True)
# The rope's knot before her, two ends that hang.
c, n = tunic_at(8, 1.02, .05)
for d, r in ((V((-.03, .0, .012)), .036), (V((.03, .0, -.010)), .036), (V((0, .02, .0)), .034)):
    hull([c + d + V((cos(a) * cos(e), sin(e) * .8, sin(a) * cos(e))) * r for a in steps(0, 2 * pi, 8)[:-1] for e in (-1, 0, 1)], ROPE_LIT, waist, bevel=0, tone=(.7, 1.12))
for q, l in ((1, .30), (-1, .22)):
    rope_on(spline([c + V((q * .02, .0, -.02)), c + V((q * .05, .02, -.12)), c + V((q * .045, .015, -l))], 4), .017, waist)
    lathe(c + V((q * .045, .015, -l + .02)), -Z, ((0, .018), (.018, .030), (.050, .026), (.072, .006)), ROPE_LIT, waist, 7, tone=(.7, 1.1))
# A long knife and a wooden cleat on the rope.
c, n = tunic_at(330, 1.00, .055)
hull([c + X * x + Y * y + Z * z for x, y, z in ((-.03, -.02, .03), (.03, -.02, .03), (-.03, .02, .03), (.03, .02, .03), (-.022, -.015, -.22), (.022, -.015, -.22), (-.022, .015, -.22), (.022, .015, -.22), (0, 0, -.26))], lambda p: HIDE.lerp(HIDE_LIT, clamp(.5 + noise.noise(p * 20))), waist, bevel=.006, tone=(.66, 1.14))
lathe(c + Z * .03, Z, ((0, .020), (.012, .026), (.024, .017), (.090, .021), (.110, .014)), WOOD_LIT, waist, 8, tone=(.66, 1.14))
for k, (z, r, h, tilt) in enumerate(((1.648, .215, .070, .04), (1.690, .178, .056, -.04))):
    rows = []
    for t, o in ((-.5, -.022), (-.30, .012), (.05, .026), (.35, .010), (.5, -.024)):
        rows.append([V((sin(a) * (r + .030 + o), .032 + cos(a) * (r + o) * .94, z + h * t + tilt * sin(a) * .4 - .050 * max(0, cos(a)) + .007 * sin(a * 5 + k * 2))) for a in [2 * pi * j / 28 for j in range(28)]])
    rings(rows, lambda p: WINE.lerp(WINE_LIT, clamp(.35 + noise.noise(V((p.x * 16, p.y * 16, p.z * 36))))), chest, bevel=0, tone=(.66, 1.16), jitter=.02)
tally("tunic")

# ---- the glass floats: what she has fished out of the marsh. Here a blow goes home ----------------------------------------------------------
def float_at(c, n, r, weight):
    n = V(n).normalized()
    lit("float")
    lathe(c - n * r, n, [(r * (1 - cos(t)), max(.003, r * sin(t))) for t in steps(0, pi, 8)], GLOW, weight, 14, into=part("FW_Float"), mat="glow", tone=(1, 1), jitter=0, edge=0)
    d, u, w = frame_of(n)
    for k in range(4):
        a = pi * k / 4 + .2
        o = u * cos(a) + w * sin(a)
        tube([c + (o * cos(t) + d * sin(t)) * r * 1.03 for t in steps(-.2, pi + .2, 12)], [r * .070] * 13, ROPE_DEEP.lerp(ROPE_, .4), weight, n=4, bevel=0, tone=(.7, 1.1))
    for h in (.0, .62):
        q_ = max(.05, (1 - h * h)) ** .5
        tube([c + (u * cos(t) + w * sin(t)) * r * 1.05 * q_ + d * r * h * 1.05 for t in steps(0, 2 * pi, 20)], [r * .070] * 21, ROPE_DEEP.lerp(ROPE_, .4), weight, n=4, bevel=0, tone=(.7, 1.1))
    lathe(c + d * r * .98, d, ((0, r * .24), (r * .10, r * .26), (r * .16, r * .12)), ROPE_LIT, weight, 8, tone=(.7, 1.1))
FRONT, BACK_ = tunic_at(0, 1.385, .070)[0], V((0, -.525, 1.455))
float_at(FRONT, (0, 1, .15), .098, chest)
float_at(BACK_, (0, -1, .25), .125, chest)
for q in (1, -1):
    # The rope they hang on goes over her shoulders.
    over = [FRONT + V((q * .075, -.02, .05)), tunic_at(q * 22, 1.48, .045)[0], bell_at("ruff", q * 38, .38, .050)[0], bell_at("ruff", q * 62, .27, .050)[0], bell_at("ruff", q * 90, .24, .050)[0], bell_at("ruff", q * 120, .30, .050)[0], bell_at("ruff", q * 150, .52, .052)[0], BACK_ + V((q * .090, .02, .07))]
    rope_on(spline(over, 7), .017, chest)
tally("floats")

# ---- the coat of reeds: three layers of bundles that taper to a point, two rows to each -----------------------------------------------------
GREENISH = lin("8f9556")
def straw(tier, tone_, green=0.):
    knots = BELL[tier]
    z0, z1 = knots[0][1], knots[-1][1]
    def f(p):
        t = clamp((z0 - p.z) / (z0 - z1))
        c = REEDS.lerp(REEDS_LIT, clamp(.62 - 1.0 * abs(t - .38) + tone_ * 1.5)).lerp(REEDS_OLD, clamp((t - .62) * 1.6 - tone_ * 1.6))
        c = c.lerp(GREENISH, clamp(green - .25 * t))
        c = c * lerp(.62, 1., clamp(t / .30))                                                                   # in the shade of the layer above
        if tier == "low":
            c = c.lerp(REEDS_WET, .92 * clamp((t - .62) / .34))                                                # wet from the deck
        return c * (1 + .42 * noise.noise(V((p.x * 46, p.y * 46, p.z * 6))))
    return f
def layer(tier, weight, count, gap, rows_, wide):
    """gap: how far it is open in front, to each side, in degrees at its top and at its hem."""
    open_ = lambda t: lerp(gap[0], gap[1], t)
    body = [[bell_at(tier, lerp(open_(t), 360 - open_(t), u), t, -.030) for u in steps(0, 1, 30)] for t in (0, .25, .5, .72, .86)]
    sheet(body, lambda p: REEDS_OLD * .62, weight, .008, False, tone=(.62, 1.0), jitter=.03)
    for k, (t0, t1, out, off) in enumerate(rows_):
        for i in range(count + 1):
            u = (i + off) / count
            if u > 1.001:
                continue
            end = t1 * random.uniform(.93, 1.05)
            sway = random.uniform(-1.6, 1.6)
            line = []
            for t in (t0, lerp(t0, end, .35), lerp(t0, end, .70), end):
                a = lerp(open_(t), 360 - open_(t), u) + sway * (t - t0)
                line.append(bell_at(tier, a, t, out * (1 - .35 * t)))
            tone_ = random.uniform(-.36, .32)
            o = line[1][1]
            lock([p for p, _ in line], wide * random.uniform(.88, 1.16), .034, straw(tier, tone_, random.choice((0., 0., 0., .15, .55))), weight, out=lambda p, o=o: o, n=3, taper=.62, root=.9, five=True, tone=(.62, 1.16))
layer("low", low_, 27, (22, 30), ((.10, .92, .004, 0.), (.0, 1.0, .020, .5)), .175)
layer("mid", mid_, 25, (24, 25), ((.08, .92, .004, .5), (.0, 1.0, .020, 0.)), .150)
layer("ruff", ruff, 24, (20, 32), ((.10, .92, .004, 0.), (.02, 1.0, .018, .5)), .135)
for tier, weight, t, r, gap in (("low", low_, .02, .020, 22), ("mid", mid_, .03, .018, 24), ("ruff", ruff, .10, .017, 20)):
    # What binds each layer: a rope the reeds are knotted to.
    rope_on([bell_at(tier, lerp(gap, 360 - gap, u), t, .040)[0] for u in steps(0, 1, 54)], r, weight, base=WOOL_LIT, lit_=ROPE_LIT, dark=WOOL_DEEP)
tally("reeds")

# ---- arms: sleeves pushed up, bare forearms like a smith's ----------------------------------------------------------------------------------
def one_arm(q):
    s, x = side(q), q * SHO.x
    ringed = lambda z, rx_, ry_=None, cy=0., cx=0.: [V((x + q * cx + sin(a) * rx_, cy + cos(a) * (ry_ or rx_), z)) for a in [2 * pi * k / 14 for k in range(14)]]
    rings([ringed(1.62, .060, .070, 0, -.060), ringed(1.60, .105, .115, 0, -.026), ringed(1.54, .130, .135), ringed(1.45, .128, .134), ringed(1.36, .120, .126), ringed(1.29, .120, .124, -.004), ringed(1.245, .122, .126)], wool, sleeve, bevel=0, tone=(.68, 1.14), jitter=.02)
    for k, (z, r) in enumerate(((1.262, .124), (1.222, .120))):
        rings([ringed(z + dz, r + o, r + .004 + o) for dz, o in ((-.028, -.014), (-.022, .006), (.0, .014), (.022, .006), (.028, -.014))], lambda p: (WOOL_LIT if k else WOOL) * (1 + .2 * noise.noise(p * 24)), sleeve, bevel=0, tone=(.70, 1.12))
    rings([ringed(1.235, .098, .100, .0), ringed(1.17, .096, .100, .004), ringed(1.10, .108, .114, .010, .004), ringed(1.03, .104, .112, .010, .004), ringed(.965, .086, .092, .006), ringed(.910, .068, .072), ringed(.865, .062, .066)],
          lambda p: SKIN.lerp(SKIN_DEEP, clamp(.15 + noise.noise(p * 14))).lerp(SKIN_LIT, clamp((p.y + .02) / .10) * .55), lambda p: mix(sleeve(p), forearm(p), ramp(p.z, 1.06, 1.0)), bevel=0, tone=(.74, 1.10))
    # Wrapped wrists.
    for z, r in ((.945, .080), (.910, .075), (.875, .071)):
        rings([ringed(z + dz, r + o, r + .004 + o) for dz, o in ((-.021, -.006), (-.015, .008), (.015, .008), (.021, -.006))], lambda p, z=z: ROPE_LIT.lerp(ROPE_, clamp(.4 + noise.noise(p * 22))), forearm, bevel=0, tone=(.70, 1.10))
    hand, F, k = only("Hand" + s), m_(FIST, q), BIGHAND
    P = lambda a, b, c: F + V((q * a, b, c)) * k
    flesh = lambda p: SKIN.lerp(SKIN_LIT, clamp(.35 + noise.noise(p * 30)) * .7)
    glove = lambda p: HIDE.lerp(HIDE_LIT, clamp(.4 + noise.noise(p * 34)))
    tube([P(.004, 0, .070), P(.012, 0, .056), P(.026, .000, .040)], (.060, .062, .062), glove, forearm, n=10, flat=.95, bevel=0, tone=(.70, 1.14))
    hull([P(a, b, c) for a, b, c in ((.018, -.036, .055), (.018, .036, .055), (.046, -.034, .050), (.046, .034, .050), (.064, -.046, .012), (.064, .046, .012), (.058, -.046, -.026), (.058, .046, -.024), (.034, -.046, -.026), (.034, .046, -.024), (.026, -.040, .030), (.026, .044, .030))], glove, hand, bevel=.008, tone=(.70, 1.16))
    for b, r in ((.0355, .0142), (.0120, .0150), (-.0115, .0146), (-.0345, .0132)):
        K0, K1, K2, K3 = P(.046, b, -.014), P(.028, b, -.060), P(-.024, b * .97, -.056), P(-.044, b * .94, -.018)
        r *= k
        tube([K0, P(.046, b, -.042), K1], (r * 1.08, r * 1.10, r), glove, only("Fingers" + s), n=7, bevel=0, tone=(.70, 1.16))
        tube([K1, P(.002, b, -.066), K2, K3, K3 + V((q * .006, 0, .014))], (r, r, r * .98, r * .90, r * .45), flesh, only("Tips" + s), n=7, bevel=0, tone=(.74, 1.12))
    tube([P(.034, .030, .040), P(.006, .054, .034), P(-.026, .050, .018), P(-.044, .036, -.002), P(-.046, .026, -.014)], [r * k / 1.18 for r in (.0215, .0205, .0190, .0170, .010)], flesh, only("Thumb" + s), n=8, bevel=0, tone=(.74, 1.12))
sides(one_arm)
tally("arms")

# ---- legs and wide sea boots -----------------------------------------------------------------------------------------------------------------
def one_leg(q):
    x, shin = q * LEG.x, only("Shin" + side(q))
    ring = lambda z, cy, rx_, ry_, cx=0.: [V((x + q * cx + sin(a) * rx_, cy + cos(a) * ry_, z)) for a in [2 * pi * k / 16 for k in range(16)]]
    rings([ring(z, cy, rx_, ry_, cx) for z, cx, cy, rx_, ry_ in ((1.02, -.05, 0, .130, .160), (.94, -.03, 0, .140, .160), (.82, -.01, .004, .135, .148), (.70, 0, .008, .128, .138), (.60, 0, .010, .122, .130), (.50, 0, .0, .116, .120))], cloth_(TROUSER, .30, 9), leg_, bevel=0, tone=(.66, 1.16), jitter=.03)
    leather = lambda p: HIDE_DEEP.lerp(HIDE, clamp(.35 + noise.noise(V((p.x * 12, p.y * 12, p.z * 6))) + .6 * clamp((p.z - .3) / .2)))
    rings([ring(z, cy, rx_, ry_) for z, cy, rx_, ry_ in ((.150, -.014, .098, .110), (.22, -.016, .098, .108), (.30, -.012, .112, .120), (.38, -.008, .128, .136), (.46, -.004, .140, .146))], leather, boot, bevel=0, tone=(.66, 1.18), jitter=.03)
    # Their tops are turned down: pale inside.
    rings([ring(z, .0, r, r + .006) for z, r in ((.530, .128), (.535, .150), (.500, .168), (.440, .176), (.410, .172), (.412, .160), (.470, .148))], lambda p: ROPE_LIT.lerp(HIDE_LIT, clamp(.35 + noise.noise(p * 14) + (.44 - p.z) * 4)), shin, bevel=0, tone=(.68, 1.14))
    line_of([(V((x + sin(a) * .1775, cos(a) * .1835, .422)), V((sin(a), cos(a), 0))) for a in steps(0, 2 * pi, 18)], .012, HIDE, shin)
    band(V((x, -.014, .215)), Z, .095, .118, .020, HIDE_LIT, boot, 16, bevel=0, tone=(.66, 1.14))
    stud(V((x + q * .118, -.014, .215)), V((q, 0, 0)), .022, IRON_LIT, boot)
    sole = lambda pts: [V((x + sx * w, y, z)) for y, w, z in pts for sx in (-1, 1)]
    hull(sole(((-.140, .062, .040), (-.136, .070, .120), (-.09, .086, .220), (.060, .086, .220), (.120, .092, .165), (.220, .096, .130), (.280, .076, .098), (.300, .046, .066), (.220, .104, .042), (.06, .092, .042), (-.05, .080, .042))), lambda p: HIDE_DEEP.lerp(HIDE, clamp((p.z - .06) / .12) * .9), boot, bevel=.010, tone=(.68, 1.18))
    hull(sole(((-.150, .070, .0), (-.150, .070, .052), (-.03, .082, .052), (.06, .096, .044), (.220, .110, .044), (.285, .082, .050), (.318, .046, .054), (.318, .046, .022), (.262, .082, .002), (.220, .106, .0), (.06, .090, .0))), INK, boot, bevel=0, tone=(.8, 1.1))
sides(one_leg)
tally("legs")

# ---- the steering oar, along -Z from the place where it balances: longer than she is, its blade as wide as a door --------------------------------
OAR = rest_["Oar"]
BUTT, NECK, TIP, HALF = 1.06, -.88, -1.84, .305
def timber(p):
    return WOOD_.lerp(WOOD_LIT, clamp(.35 + 1.1 * noise.noise(V((p.x * 20, p.y * 20, p.z * 3.2))))).lerp(WOOD_DEEP, clamp(noise.noise(p * 5) * .9))
def shape_oar(at, into, weight):
    P = lambda x, y, z: at + V((x, y, z))
    tube([P(0, 0, z) for z in (BUTT - .03, .60, .20, -.20, -.60, NECK - .06)], (.036, .038, .042, .044, .046, .050), lambda p: timber(p - at), weight, n=9, into=into, bevel=0, tone=(.64, 1.16))
    lathe(P(0, 0, BUTT - .13), Z, ((0, .042), (.010, .054), (.075, .056), (.090, .066), (.130, .070), (.165, .050), (.175, .020)), worn(IRON_LIT), weight, 10, into=into, **metal)
    for z0, n in ((.40, 6), (-.42, 6)):
        rope_on([P(sin(t) * .050, cos(t) * .050, z0 + .030 * (t / (2 * pi) - n / 2)) for t in steps(0, 2 * pi * n, 10 * n)], .0155, weight, into=into, n=5)
    # The blade: planks held by two iron straps, painted once in the ferry's blue with a pale band; its lower edge shod with iron.
    outline = ((NECK, .055), (NECK - .06, .100), (NECK - .14, .205), (NECK - .24, .275), (NECK - .40, HALF), (-1.315, HALF), (-1.325, HALF), (-1.415, HALF), (-1.425, HALF), (-1.46, HALF), (-1.62, HALF * .985), (-1.74, HALF * .93), (TIP + .03, HALF * .82))
    def paint(p):
        v = p - at
        c = OIL.lerp(OIL_LIT, clamp(.4 + noise.noise(v * 9)))
        if -1.42 < v.z < -1.32:
            c = ROPE_LIT
        bare = clamp((noise.noise(V((v.x * 14, 3, v.z * 5))) - .20) * 5) + clamp((v.z - (NECK - .16)) / .06)
        return c.lerp(timber(v), clamp(bare))
    rows = []
    for z, w in outline:
        ridge = lerp(.050, .030, clamp((NECK - z) / .5))
        rows.append([P(x * w, y, z) for x, y in ((-1, -.014), (-.62, -.024), (-.16, -.028), (0, -ridge), (.16, -.028), (.62, -.024), (1, -.014), (1, .014), (.62, .024), (.16, .028), (0, ridge), (-.16, .028), (-.62, .024), (-1, .014))])
    rings(rows, paint, weight, into=into, bevel=0, tone=(.66, 1.14), jitter=.05)
    for x in (-.34, .34):
        # Seams between its planks.
        for y in (1, -1):
            line_of([(P(x * HALF * 1.0, y * .0285, z), V((0, y, 0))) for z in (NECK - .26, -1.3, -1.58)], .006, WOOD_DEEP * .7, weight, into=into)
    for z, w in ((-1.13, HALF), (-1.52, HALF)):
        rings([[P(x * (w + o), y * (.030 + o + .020 * (1 - abs(x))), z + dz) for x, y in ((-1, -.6), (-.55, -1), (0, -1.25), (.55, -1), (1, -.6), (1, .6), (.55, 1), (0, 1.25), (-.55, 1), (-1, .6))] for dz, o in ((-.030, .0), (-.024, .010), (.024, .010), (.030, .0))], worn(IRON_), weight, into=into, bevel=0, tone=(.60, 1.18))
        for x in (-.78, -.36, .36, .78):
            for y in (1, -1):
                stud(P(x * w, y * (.044 + .018 * (1 - abs(x))), z), V((0, y, 0)), .015, IRON_LIT, weight, into=into)
    shoe = ((-1.64, 1.02), (-1.66, 1.045), (-1.745, .985), (TIP + .01, .84), (TIP - .02, .60))
    rings([[P(x * HALF * w, y * lerp(.036, .008, clamp((-1.66 - z) / .20)), z) for x, y in ((-1, -.5), (-.6, -1), (.6, -1), (1, -.5), (1, .5), (.6, 1), (-.6, 1), (-1, .5))] for z, w in shoe], lambda p: worn(IRON_)(p - at).lerp(IRON_LIT, clamp((-1.74 - (p - at).z) / .08)), weight, into=into, bevel=.004, tone=(.58, 1.2), edge=.26)
shape_oar(OAR, part("FW_Oar"), only("Oar"))
tally("oar")

# ---- the ballast yoke: a beam over her shoulders, at each end a weight of lead ----------------------------------------------------------------
YOKE = rest_["Yoke"]
def shape_yoke(at, into, w_beam, w_lead):
    P = lambda x, y, z: at + V((x, y, z))
    rows = []
    for x in steps(-1, 1, 12):
        h = .046 * (1 - .25 * abs(x))
        z = -.035 * (1 - abs(x)) ** 2 + .010 * abs(x)
        rows.append([P(x * 1.02, y * h * 1.05, z + v * h * 1.25) for y, v in ((-1, -.6), (-.6, -1), (.6, -1), (1, -.6), (1, .6), (.6, 1), (-.6, 1), (-1, .6))])
    rings(rows, lambda p: timber(p - at) * .86, w_beam, into=into, bevel=0, tone=(.62, 1.16), jitter=.05)
    for q in (1, -1):
        for x in (.99, .60, .24):
            band(P(q * x, 0, -.035 * (1 - x) ** 2 + .010 * x), X, .030, .064 - .010 * x, .022, worn(IRON_), w_beam, 10, bevel=0, into=into, tone=(.6, 1.16), squash=1.15)
        L = P(q * .90, 0, -.045)
        w = lambda p, q=q: w_lead(q)
        band(L + Z * -.045, Y, .040, .064, .018, worn(IRON_LIT), w, 14, into=into, bevel=.004, tone=(.6, 1.18))
        rope_on([L + V((.030 * sin(t) , .030 * cos(t), -.085 - .012 * t / 6)) for t in steps(0, 6 * pi, 26)], .014, w, into=into, n=5)
        lathe(L + Z * -.110, -Z, ((0, .055), (.018, .085), (.050, .115), (.120, .165), (.330, .205), (.365, .200), (.385, .170)), lambda p: LEAD.lerp(LEAD_LIT, clamp(noise.noise(p * 9) * 1.3)).lerp(LEAD_DEEP, clamp(noise.noise(p * 5 + V((4, 0, 0))) * 1.2)), w, 12, into=into, tone=(.58, 1.18))
        for h, r in ((-.245, .170), (-.420, .200)):
            band(L + Z * h, Z, r - .02, r + .012, .016, worn(IRON_), w, 12, bevel=0, into=into, tone=(.6, 1.16))
shape_yoke(YOKE, part("FW_Yoke"), only("Yoke"), lambda q: {"Lead" + side(q): 1})
tally("yoke")
