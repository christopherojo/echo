"""The Drum Captain herself: bones, head, iron cap, scale coat, fur mantle, standard, war drum and beaters. Run by build.py; not a script of its own.

Modelled facing +Y with her right at +X, standing straight with both arms down and the drum hung before her. All bones hang from Root;
build.py says where each is. Made toward docs/gameplay/guard-boss-drum/DESIGN.md: a cross from far away, a red drum across, a standard behind.
"""
SKIN, SKIN_LIT, SKIN_DEEP, LIP = lin("c08a66"), lin("e2ae84"), lin("7a4a3c"), lin("9a5148")
HAIR, HAIR_LIT, HAIR_DEEP = lin("8d8a97"), lin("d3d0d6"), lin("4f4c5e")
IRON_, IRON_LIT, IRON_DEEP = lin("3c4358"), lin("717d98"), lin("232739")
RED, RED_LIT, RED_DEEP = lin("a32f3f"), lin("d4535a"), lin("651c2c")
GILT, GILT_LIT, GILT_DEEP = lin("c8923f"), lin("f3cb78"), lin("7d4f28")
FELL, FELL_LIT, FELL_DEEP = lin("cfc8d6"), lin("f4f0f4"), lin("8f87a4")     # the mantle's fur
HIDE, HIDE_LIT, HIDE_DEEP = lin("6a4836"), lin("9b6d4e"), lin("38272a")
LINEN, LINEN_DEEP, OCHRE, OCHRE_DEEP = lin("dfd3bf"), lin("9f8f86"), lin("c79a45"), lin("83602f")
CLOTH, INK, HORN = lin("35303f"), lin("221b28"), lin("e6dac2")

# ---- where things are in the pose she is bound in --------------------------------------------------------------------------------
HIPS, WAIST, NECK_ = V((0, 0, 1.08)), V((0, 0, 1.18)), V((0, .03, 1.80))
SHO, ELB, FIST = V((.385, 0, 1.690)), V((.385, 0, 1.325)), V((.385, 0, .965))
LEG, KNE, ANK = V((.165, 0, 1.08)), V((.165, 0, .620)), V((.165, 0, .165))
DRUM_, WIDE, BELLY, MOUTH = V((0, .590, 1.120)), .500, .375, .318       # its middle, half its length, its radius in the middle and at a skin
POLE, BAR = V((0, -.300, 1.300)), 2.900                                 # where the standard sits on her back, how high its crossbar is
side = lambda q: "_r" if q > 0 else "_l"
m_ = lambda v, q: V((v.x * q, v.y, v.z))
KNUCKLE, JOINT_, THUMB_ = V((.050, 0, -.022)), V((.028, 0, -.066)), V((.034, .042, .034))
CHAIN = [180 + (4 - i) * 30 for i in range(9)]
TOP, MIDDLE, HEM = 1.16, .84, .50
FLAG = (V((0, POLE.y - .030, BAR - .03)), V((0, POLE.y - .055, 2.28)), V((0, POLE.y - .080, 1.62)))
TAIL_ = (V((0, -.060, 2.330)), V((0, -.200, 2.200)), V((0, -.240, 1.860)))
PLAIT = (V((-.105, .060, 1.790)), V((-.150, .265, 1.640)), V((-.150, .300, 1.420)))

LEVELS = ((1.800, .118, .108, .010), (1.770, .205, .148, .004), (1.725, .305, .188, .000), (1.650, .338, .222, .004), (1.550, .330, .242, .012), (1.430, .304, .242, .016), (1.310, .284, .232, .012),
          (1.200, .276, .224, .006), (1.100, .298, .238, .000), (.960, .336, .268, -.006), (.800, .372, .304, -.012), (.620, .412, .342, -.018), (.420, .456, .388, -.024))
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

rest_ = {"Root": V((0, 0, 0)), "Hip": HIPS, "Torso": WAIST, "Head": NECK_, "Drum": DRUM_, "Flag": FLAG[0], "FlagLow": FLAG[1], "Plume": TAIL_[0], "PlumeLow": TAIL_[1], "Plait": PLAIT[0], "PlaitLow": PLAIT[1]}
for q in (1, -1):
    s = side(q)
    rest_.update({"Boot" + s: V((q * LEG.x, 0, 0)), "Thigh" + s: m_(LEG, q), "Shin" + s: m_(KNE, q), "Upper" + s: m_(SHO, q), "Lower" + s: m_(ELB, q), "Hand" + s: m_(FIST, q),
                  "Fingers" + s: m_(FIST + KNUCKLE, q), "Tips" + s: m_(FIST + JOINT_, q), "Thumb" + s: m_(FIST + THUMB_, q), "Skin" + s: DRUM_ + X * q * WIDE, "Beater" + s: m_(FIST, q) + Y * .0})
for i in range(9):
    rest_["Tail%d" % i], rest_["TailLow%d" % i] = tail_at(i, TOP), tail_at(i, MIDDLE)
rig = skeleton([(n, p, p + V((0, .15, 0)), None if n == "Root" else "Root") for n, p in rest_.items()])

head, hips, chest, drum_ = only("Head"), only("Hip"), only("Torso"), only("Drum")
of = lambda p: side(p.x)
def trunk(p):
    return mix({"Hip": 1}, {"Torso": 1}, ramp(p.z, 1.12, 1.30))
def sleeve(p):
    s = of(p)
    w = mix({"Torso": 1}, {"Upper" + s: 1}, ramp(p.z, SHO.z + .07, SHO.z - .07) * clamp((abs(p.x) - .22) / .10))
    return mix(w, {"Lower" + s: 1}, ramp(p.z, ELB.z + .055, ELB.z - .055))
def forearm(p):
    s = of(p)
    return mix({"Lower" + s: 1}, {"Hand" + s: 1}, ramp(p.z, FIST.z + .115, FIST.z + .070))
def leg_(p):
    s = of(p)
    w = mix({"Shin" + s: 1}, {"Thigh" + s: 1}, ramp(p.z, KNE.z - .07, KNE.z + .07))
    return mix(w, {"Hip": 1}, ramp(p.z, LEG.z - .13, LEG.z + .06) * (1 if abs(p.x) > .05 else 1.2))
def boot(p):
    s = of(p)
    return mix({"Boot" + s: 1}, {"Shin" + s: 1}, ramp(p.z, .13, .215))
def pad(p):
    s = of(p)
    return mix({"Torso": 1}, {"Upper" + s: .70, "Torso": .30}, ramp(abs(p.x), .25, .42))
def mantle(p):
    s = of(p)
    return mix({"Torso": 1}, {"Upper" + s: .55, "Torso": .45}, ramp(abs(p.x), .24, .46))
turned = lambda p: math.degrees(math.atan2(p.x, p.y + .01)) % 360
def tails(p):
    i = clamp((300 - turned(p)) / 30, 0, 8)
    lo = min(7, int(i))
    k = (i - lo) ** 2 * (3 - 2 * (i - lo))
    low = clamp(ramp(p.z, MIDDLE + .10, MIDDLE - .10))
    w = {}
    for n, share in ((lo, 1 - k), (lo + 1, k)):
        w["Tail%d" % n], w["TailLow%d" % n] = share * (1 - low), share * low
    return {n: v for n, v in w.items() if v > .001}
def coat(p):
    return trunk(p) if p.z > 1.22 else mix(tails(p), {"Hip": .7, "Torso": .3}, ramp(p.z, 1.05, 1.17))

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
def rubbed(tint, lit_, deep, much=1.):
    """Metal that is oiled and used: pale where it is rubbed, dark in what lies low."""
    def f(p):
        k = noise.noise(p * 8.) + .5 * noise.noise(p * 21.)
        return tint.lerp(deep, clamp((k - .05) * 1.8 * much, 0, .8)).lerp(lit_, clamp((-k - .22) * 1.8 * much, 0, .6))
    return f
gilt = rubbed(GILT, GILT_LIT, GILT_DEEP)
iron = rubbed(IRON_, IRON_LIT, IRON_DEEP)

def scales(at, us, rows, weight, tint=None, n=2, into=None, laced=True, trim=True, closed=False):
    """Rows of iron scales sewn one over the other: at(u, v) gives a point and which way is out, v runs down. Each row lies over the next one's top."""
    tint = tint or IRON_
    for r in range(len(rows) - 1):
        v0, v1 = rows[r], rows[r + 1]
        long_ = (v1 - v0) * 1.16
        cells = []
        for i in range(len(us) - 1):
            u0, u1 = us[i], us[i + 1]
            wide = (u1 - u0)
            odd = random.uniform(.82, 1.16)
            grid = []
            for t, w, o in ((0., .96, .002), (.55, 1., .011), (.86, .96, .016), (1., .56, .014)):
                row = []
                for x in (-1, -.35, .35, 1):
                    p, d = at((u0 + u1) / 2 + wide * .5 * w * x * .96, v0 + long_ * t)
                    row.append((p + d * (o + .005 * (1 - x * x) + .004 * (r % 2)), d))
                grid.append(row)
            sheet(grid, lambda p, c=tint * odd: c.lerp(IRON_LIT, clamp(noise.noise(p * 26) * .5)), weight, .006, False, into=into, tone=(.62, 1.22), jitter=.03)
            if laced:
                for x in (-.30, .30):
                    a, b = at((u0 + u1) / 2 + wide * x, v0 + long_ * .28), at((u0 + u1) / 2 + wide * x, v0 + long_ * .60)
                    line_of([(p + d * .0155, d) for p, d in (a, b)], .011, RED_LIT, weight, into=into)

# ---- the head, worked on in a size of its own and then set on its neck -------------------------------------------------------------
face_from = len(BODY)
def skull(p):
    x = V((abs(p.x), p.y, p.z))
    d = egg(x, (0, -.012, 1.830), (.094, .110, .108))
    d = melt(d, egg(x, (0, .026, 1.758), (.072, .070, .088)), .040)
    d = melt(d, pill(x, (.066, -.004, 1.752), (.030, .066, 1.686), .0185, .0185), .030)      # a square jaw
    d = melt(d, egg(x, (.056, .064, 1.781), (.026, .024, .0170)), .020)                        # high cheekbones
    d = melt(d, pill(x, (.012, .096, 1.8150), (.054, .078, 1.8190), .0105, .0090), .016)
    d = -melt(-d, egg(x, (.0360, .112, 1.794), (.021, .018, .0130)), .016)
    d = melt(d, pill(x, (0, .096, 1.806), (.003, .121, 1.766), .0080, .0110), .014)            # a straight nose, broken once
    d = melt(d, egg(x, (0, .1200, 1.7600), (.0145, .0145, .0115)), .008)
    d = melt(d, egg(x, (.0170, .1055, 1.7580), (.0100, .0120, .0085)), .006)
    d = melt(d, egg(x, (0, .092, 1.7230), (.027, .016, .0150)), .016)
    return melt(d, egg(x, (0, .078, 1.6880), (.022, .018, .0160)), .014)
def outward(p, e=.0012):
    return V((skull(p + X * e) - skull(p - X * e), skull(p + Y * e) - skull(p - Y * e), skull(p + Z * e) - skull(p - Z * e))).normalized()
def face_at(x, z, out=.0009):
    p = trace(skull, (x, .24, z), (0, -1, 0), .32)
    n = outward(p)
    return p + n * out, n
def skin(p):
    x = abs(p.x)
    c = SKIN.lerp(SKIN_LIT, clamp((p.z - 1.72) / .12) * .5)
    c = c.lerp(LIP, .42 * clamp(1 - abs(x - .054) / .026) * clamp(1 - abs(p.z - 1.772) / .018) * (p.y > .04))    # cheeks and nose red with cold
    c = c.lerp(LIP, .34 * clamp(1 - x / .020) * clamp(1 - abs(p.z - 1.760) / .014) * (p.y > .10))
    c = c.lerp(SKIN_DEEP, .62 * clamp(1 - abs(x - .037) / .030) * clamp(1 - abs(p.z - 1.800) / .015) * (p.y > .06))
    c = c.lerp(SKIN_DEEP, .50 * clamp((x - .042) / .022) * clamp(1 - abs(p.z - (1.740 + (x - .05) * .5)) / .020) * (p.y > .02))
    return c.lerp(SKIN_DEEP, .85 * clamp((1.676 - p.z) / .010))
CENTRE = V((0, .012, 1.782))
half = [0, 2.5, 5, 7.5, 10, 13.5, 17, 21, 25, 30, 36, 43, 52, 64, 80, 105, 140, 180]
rise = [86, 55, 35, 26, 21, 17.5, 15, 12.5, 10, 7.5, 5, 2.5, 0, -2.5, -5, -7.5, -10, -12.5, -15, -17.5, -20, -25, -30, -37, -47, -58]
loops = []
for e in rise:
    row = []
    for a in [-a for a in half[1:-1]][::-1] + half:
        d = V((sin(radians(a)) * cos(radians(e)), cos(radians(a)) * cos(radians(e)), sin(radians(e))))
        row.append(trace(skull, CENTRE + d * .26, -d, .32))
    loops.append(row)
rings(loops, skin, head, bevel=0, tone=(.95, 1.04), jitter=0, edge=0)

def on_face(points, tint, out, sides_=(1, -1), **kw):
    for q in sides_:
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
# Eyes: narrow and pale, under straight brows. She looks past what is before her.
X0, Z0, HALF = .0365, 1.7940, .0190
upper = lambda u: Z0 + .0016 * u + .0058 * (1 - abs(u) ** 2.4)
lower = lambda u: Z0 + .0016 * u - .0046 * (1 - abs(u) ** 2.)
us = steps(-1, 1, 8)
on_face([(X0 + HALF * u, upper(u)) for u in us] + [(X0 + HALF * u, lower(u)) for u in us[::-1][1:-1]], lin("f0e8de"), .0010)
iris = [((cos(a) * .0078 - .0010) / HALF, Z0 + .0008 + sin(a) * .0078) for a in [2 * pi * k / 14 for k in range(14)]]
on_face([(X0 + HALF * u, max(lower(u) + .0002, min(upper(u) - .0002, z))) for u, z in iris], lin("8f9ab4"), .0021)
on_face([(X0 - .0010 + cos(a) * .0034, Z0 + .0004 + sin(a) * .0034) for a in steps(0, 2 * pi, 8)[:-1]], INK * .5, .0026)
on_face([(X0 + .0018 + cos(a) * .0018, Z0 + .0028 + sin(a) * .0014) for a in steps(0, 2 * pi, 6)[:-1]], V((1, 1, 1)), .0031)
line_on([(X0 - HALF - .0010, Z0 - .0020), (X0 - HALF * .5, upper(-.5) + .0007), (X0 + HALF * .2, upper(.2) + .0010), (X0 + HALF + .0050, upper(1) + .0024)], (.0016, .0040, .0050, .0014), INK, .0032)
line_on([(X0 - HALF * .6, lower(-.6) - .0004), (X0 + HALF * .2, lower(.2) - .0005), (X0 + HALF * .95, lower(.95))], (.0006, .0016, .0012), INK, .0018)
line_on([(X0 - .014, Z0 - .0135), (X0 + .003, Z0 - .0165), (X0 + .019, Z0 - .0120)], (.0004, .0018, .0004), SKIN_DEEP * .85, .0014)
for k in (-1, 0, 1):
    line_on([(X0 + HALF + .007, Z0 + .001 + k * .004), (X0 + HALF + .018, Z0 + .001 + k * .009)], (.0014, .0004), SKIN_DEEP * .9, .0014)
line_on([(.0215, 1.7600), (.0330, 1.7470), (.0360, 1.7300)], (.0006, .0022, .0006), SKIN_DEEP * .9, .0010)
for dz in (.0, .0065):
    line_on([(-.028, 1.8330 + dz), (0, 1.8350 + dz), (.028, 1.8330 + dz)], (.0004, .0014, .0004), SKIN_DEEP * .95, .0010, twice=False)
# The mouth, shut hard; two strokes of red on each cheek, and one down the chin: a drummer's marks.
line_on([(-.0240, 1.7220), (-.010, 1.7235), (0, 1.7228), (.010, 1.7235), (.0240, 1.7220)], (.0010, .0030, .0026, .0030, .0010), INK, .0016, twice=False)
on_face([(-.017, 1.7190), (0, 1.7200), (.017, 1.7190), (.009, 1.7120), (-.009, 1.7120)], LIP, .0012, (1,))
on_face([(-.015, 1.7262), (-.004, 1.7290), (0, 1.7280), (.004, 1.7290), (.015, 1.7262)], LIP * .9, .0012, (1,))
for dx in (0., .0135):
    line_on([(.0480 + dx, 1.7800 - dx * .3), (.0490 + dx, 1.7660), (.0470 + dx, 1.7480 + dx * .5)], (.0058, .0062, .0012), RED, .0015)
line_on([(0, 1.7030), (0, 1.6900), (0, 1.6780)], (.0060, .0054, .0020), RED, .0015, twice=False)
line_on([(.0300, 1.8290), (.0215, 1.8080), (.0165, 1.7990)], (.0008, .0026, .0010), lin("e8c0a4"), .0040, twice=False)       # an old scar through one brow
for q in (1, -1):
    brow = spline([(x, 0, z) for x, z in ((.0090, 1.8085), (.021, 1.8135), (.040, 1.8200), (.058, 1.8215), (.0720, 1.8130))], 4)
    rows = []
    for i, p in enumerate(brow):
        t = i / (len(brow) - 1)
        w = .0066 * (sin(pi * (.22 + .78 * t) ** .8) ** .55) + .0004
        rows.append([face_at(q * p.x, p.z + w * v, o) for v, o in ((-1, .0010), (-.3, .0068), (.5, .0056), (1, .0008))][::q])
    sheet(rows, HAIR, head, .0015, False, tone=(.76, 1.06), jitter=.03)
# Grey hair drawn back under the cap.
for a in steps(96, 264, 13):
    r = radians(a)
    p = lambda k, z: V((sin(r) * .102 * k, -.014 + cos(r) * .116 * k, z))
    lock([p(.96, 1.840), p(1.08, 1.79), p(1.07, 1.74), p(.86, 1.700)], .052, .020, lambda q_: HAIR.lerp(HAIR_DEEP, clamp((1.80 - q_.z) / .10)).lerp(HAIR_LIT, clamp(noise.noise(q_ * 40))), head, out=lambda q_: V((q_.x, q_.y + .014, .1)), n=3, root=.8)
for q in (1, -1):
    lock([(q * .070, .062, 1.846), (q * .088, .040, 1.815), (q * .094, .016, 1.775), (q * .090, .004, 1.730)], .030, .014, HAIR_LIT, head, out=lambda p: V((p.x, .01, 0)), n=3, root=.7)
# Linen wound round her ears: two turns, thick at the sides, tied behind.
def round_head(a, z, out=0.):
    r = radians(a)
    return V((sin(r) * (.100 + out), -.010 + cos(r) * (.118 + out), z)), V((sin(r), cos(r), 0))
for k, (z, tilt, high) in enumerate(((1.786, .040, .036), (1.806, -.010, .030))):
    rows = []
    for t, o in ((-.5, -.006), (-.36, .010), (.0, .016), (.36, .010), (.5, -.006)):
        rows.append([round_head(a, z + high * t + tilt * -cos(radians(a)) * .9 + (.092 if k == 0 else .040) * max(0, cos(radians(a))) ** 1.5, o + .013 * abs(sin(radians(a))) ** 3 + .005 * k)[0] for a in steps(0, 360, 30)[:-1]])
    rings(rows, lambda p: LINEN.lerp(LINEN_DEEP, clamp(.30 + noise.noise(V((p.x * 12, p.y * 12, p.z * 90))))), head, bevel=0, tone=(.74, 1.08), jitter=.02)
for q in (1, -1):
    c, n = round_head(q * 92, 1.790, .024)
    lathe(c - n * .010, n, ((0, .036), (.010, .034), (.018, .022), (.021, .006)), lambda p: LINEN.lerp(LINEN_DEEP, clamp(.2 + noise.noise(p * 40))), head, 12, tone=(.76, 1.08))
    lock([(q * .012, -.140, 1.780), (q * .030, -.166, 1.750), (q * .038, -.170, 1.690), (q * .046, -.164, 1.630)], .040, .010, LINEN, head, out=lambda p: -Y, n=3, taper=.9)
# The cap: round, of iron, ribbed, with fur round its foot and a socket for the horse tail.
def cap_at(a, e, out=0.):
    r, u = radians(a), radians(e)
    d = V((sin(r) * cos(u), cos(r) * cos(u), sin(u)))
    return V((0, -.014, 1.858 + .012 * d.y)) + V((d.x * .112, d.y * .128, d.z * .104)) + d * out, d
sheet([[cap_at(a, e, .004 + (.004 if int(round(a / 11.25)) % 4 == 0 else 0)) for a in steps(0, 360, 32)[:-1]] for e in (-4, 8, 22, 38, 54, 70, 84)], iron, head, .008, True, tone=(.62, 1.24), jitter=.03)
for a in range(0, 360, 45):
    line_of([cap_at(a, e, .0100) for e in steps(6, 82, 7)], .013, GILT_LIT, head, tone=(.74, 1.12))
rings([[cap_at(a, e, o)[0] for a in steps(0, 360, 32)[:-1]] for e, o in ((12, .004), (13, .014), (21, .014), (22, .004))], gilt, head, bevel=0, tone=(.64, 1.18))
for a in steps(0, 360, 16)[:-1]:
    c, n = cap_at(a + 11, 17, .013)
    stud(c, n, .0052, GILT_LIT, head)
c, n = cap_at(0, 20, .014)
hull([c + V((x, y, z)) for x, y, z in ((-.026, .004, -.012), (.026, .004, -.012), (0, .012, -.016), (-.020, .002, .018), (.020, .002, .018), (0, .000, .050), (0, .012, .010))], GILT_LIT, head, bevel=.003, tone=(.66, 1.16))   # a mountain, in gold, over her brow
for k, (e, n_, l) in enumerate(((-2, 30, .036), (5, 30, .034))):
    for j in range(n_):
        a = 360 * (j + .5 * k) / n_ + random.uniform(-3, 3)
        c, d = cap_at(a, e, .006)
        d = V((d.x, d.y, 0)).normalized()
        w = V((-d.y, d.x, 0)) * random.uniform(-.010, .010)
        lock([c + Z * .010, c + d * .020 + Z * .002 + w * .5, c + d * .024 - Z * l * .62 * (1 - .45 * max(0, d.y)) + w, c + d * .018 - Z * l * random.uniform(.9, 1.2) * (1 - .45 * max(0, d.y)) + w * 1.6], .030, .016, lambda p: FELL.lerp(FELL_LIT, clamp(.45 + noise.noise(p * 30))), head, out=lambda p: V((p.x, p.y + .01, .2)), n=2, root=.8, five=True)
lathe(V((0, -.014, 1.950)), Z, ((0, .034), (.010, .038), (.022, .026), (.050, .020), (.060, .028), (.070, .020)), gilt, head, 12, **metal)
HEAD_AT, BIG = V((0, .035, NECK_.z + .020)), 1.22
for o in BODY[face_from:]:
    for v in o.data.vertices:
        v.co = HEAD_AT + (v.co - V((0, 0, 1.690))) * BIG
# The horse tail, out of its socket and down behind.
def plume_w(p):
    return mix(mix({"PlumeLow": 1}, {"Plume": 1}, ramp(p.z, 2.12, 2.24)), {"Head": 1}, ramp(p.y, -.075, -.050))
root_ = V((0, .012, 2.205))
for k in range(22):
    a, r = random.uniform(0, 2 * pi), random.uniform(.2, 1) ** .6
    dx, dz = cos(a) * r, sin(a) * r
    long_ = random.uniform(.86, 1.06)
    path = [root_ + V((dx * .010, 0, .0)), root_ + V((dx * .030, -.026, .072 + dz * .018)), TAIL_[1] * .5 + TAIL_[0] * .5 + V((dx * .056, .0, .030 + dz * .030)), TAIL_[1] + V((dx * .075, -.02 - dz * .034, 0)), TAIL_[1].lerp(TAIL_[2], .55) + V((dx * .070, -.02 - dz * .034, 0)), TAIL_[1].lerp(TAIL_[2], long_) + V((dx * .044, -.01 - dz * .02, 0))]
    lock(path, .040, .020, lambda p, k=k: (RED if k % 3 else RED_LIT if k % 2 else RED_DEEP) * (1 + .25 * noise.noise(p * 14)), plume_w, out=lambda p: V((p.x * 4, -.6, .5)), n=3, root=.6, taper=.7, five=True, tone=(.68, 1.14))
lathe(root_ + V((0, -.004, .012)), V((0, -.35, 1)), ((0, .026), (.006, .032), (.026, .032), (.032, .026)), gilt, head, 12, **metal)
# The plait: thick as an arm, over her left breast, wound with red.
def plait_w(p):
    return mix(mix({"PlaitLow": 1}, {"Plait": 1}, ramp(p.z, 1.60, 1.68)), {"Head": 1}, ramp(p.z, 1.780, 1.835))
path = spline([(-.080, -.030, 1.850), PLAIT[0], (-.140, .185, 1.730), PLAIT[1], (-.154, .292, 1.535), PLAIT[2]], 3)
for i in range(len(path) - 1):
    a, b = path[i], path[i + 1]
    d = (b - a).normalized()
    s_ = d.cross(V((-.3, 1, .2))).normalized()
    c = (a + b) / 2 + s_ * .013 * (1 if i % 2 else -1)
    r = lerp(.050, .036, i / len(path))
    loops = [[c + d * h + (s_ * cos(t) + d.cross(s_) * sin(t) * .8) * r * k for t in [2 * pi * j / 8 for j in range(8)]] for h, k in ((-.036, .45), (-.014, .95), (.012, 1.), (.036, .5))]
    rings(loops, lambda p, i=i: (HAIR_LIT if i % 2 else HAIR) * (1 + .22 * noise.noise(p * 40)), plait_w, bevel=0, tone=(.66, 1.10))
lathe(path[-1] + Z * .030, -Z, ((0, .032), (.006, .042), (.046, .040), (.052, .030)), RED, plait_w, 10, tone=(.66, 1.12))
for dz in (.018, -.006):
    band(path[-1] + Z * dz, Z, .036, .046, .005, GILT_LIT, plait_w, 10, bevel=0)
lock([path[-1], path[-1] - Z * .05, path[-1] - Z * .095 + Y * .006], .050, .026, HAIR, plait_w, out=lambda p: Y, n=2, taper=.3)
tally("head")

# ---- the coat of scales, a red gown under it that falls to her boots, and a broad ochre sash -----------------------------------------
rings([[coat_at(a, z, -.012)[0] for a in steps(0, 360, 28)[:-1]] for z in (1.04, 1.12, 1.22, 1.32, 1.44, 1.56, 1.66, 1.73, 1.77, 1.80)], cloth_(CLOTH, .3), trunk, bevel=0, tone=(.70, 1.08), jitter=.02)
scales(lambda u, v: coat_at(u, v), steps(0, 360, 22), steps(1.755, 1.235, 7), trunk)
rows = []
for t in steps(0, 1, 4):
    # A high collar of red cloth with a gold edge.
    rows.append([(V((sin(radians(a)) * (.142 + .034 * t), .014 + cos(radians(a)) * (.128 + .026 * t), 1.745 + .090 * t - .034 * t * max(0, cos(radians(a))))), V((sin(radians(a)), cos(radians(a)), -.3)).normalized()) for a in steps(12, 348, 24)])
sheet(rows, cloth_(RED, .3), chest, .012, False, tone=(.70, 1.12))
line_of([(c + n * .003 - Z * .010, n) for c, n in rows[-1]], .020, GILT_LIT, chest)

def edge_of(z):
    return lerp(28, 46, clamp((1.16 - z) / .60))
def folds(a, z):
    k = clamp((1.12 - z) / .50) ** .8
    return k * (.026 * sin(radians(a * 8 + 24 * sin(radians(a * 2)) + 30)) + .009 * sin(radians(a * 17 + 60)))
hem_of = lambda a: .455 + .018 * sin(radians(a * 9))
def on_gown(a, z, out=0.):
    c, n = coat_at(a, z)
    return c + n * (folds(a, z) + out), n
def gown(p):
    a = turned(p)
    k = folds(a, p.z) / .026
    c = RED.lerp(RED_LIT, clamp(k * .55)) if k > 0 else RED.lerp(RED_DEEP, clamp(-k * 1.25))
    c = c.lerp(RED_DEEP, .60 * clamp((.80 - p.z) / .35))
    c = c.lerp(FELL_LIT, .85 * clamp((.505 - p.z) / .045 + .8 * noise.noise(p * 13)))        # snow has frozen into the hem
    return c * (1 + .20 * noise.noise(V((p.x * 9, p.y * 9, p.z * 3.5))))
heights = [1.18, 1.12, 1.05, .97, .88, .78, .68, .58, .51, None]
grid = []
for z in heights:
    row = []
    for u in steps(0, 1, 48):
        zz = z or .47
        e = edge_of(zz)
        a = lerp(e, 360 - e, u)
        row.append(on_gown(a, hem_of(a) if z is None else z))
    grid.append(row)
sheet(grid, gown, coat, .014, False, tone=(.70, 1.12), jitter=.015)
sheet([[(c - n * .0165, -n) for c, n in row] for row in grid[1:]], lambda p: RED_DEEP * .8, coat, .001, False, tone=(.74, 1.04), jitter=.02)
for col, way in ((0, 1), (-1, -1)):
    line_of([(r[col][0] + r[col][1] * .004 + (r[col + way][0] - r[col][0]).normalized() * .015, r[col][1]) for r in grid[1:-1]], .030, GILT, coat)
line_of([(c + n * .005 + (grid[-3][j][0] - c).normalized() * .085, n) for j, (c, n) in enumerate(grid[-1])], .016, GILT, coat)
# Over it, from the sash down, scales in four broad flaps.
def flap(a0, a1, low, count):
    at = lambda u, v: (lambda c, n, d: (c + n * d, n))(*on_gown(lerp(a0, a1, u), v), .020)
    scales(at, steps(0, 1, count), steps(1.14, low, 4), coat)
    edge = [at(u, low - .012) for u in steps(0, 1, 9)]
    line_of([(c + n * .018, n) for c, n in edge], .026, GILT, coat)
for a0, a1, low, count in ((50, 118, .82, 6), (126, 176, .78, 5), (184, 234, .78, 5), (242, 310, .82, 6)):
    flap(a0, a1, low, count)
def belt_at(a, z, out=0.):
    c, n = coat_at(a, 1.18)
    n = V((n.x, n.y, 0)).normalized()
    return V((c.x, c.y, z)) + n * (.022 + out), n
waist = lambda p: {"Hip": .5, "Torso": .5}
for z, high, o in ((1.215, .070, .0), (1.170, .078, .010), (1.120, .066, .004)):
    rings([[belt_at(a, z + t * high + .010 * sin(radians(a * 2 + z * 900)), o + p)[0] for a in steps(0, 360, 30)[:-1]] for t, p in ((-.5, -.018), (-.36, .010), (.0, .018), (.36, .010), (.5, -.018))], lambda p: OCHRE.lerp(OCHRE_DEEP, clamp(.30 + noise.noise(V((p.x * 8, p.y * 8, p.z * 70))))), waist, bevel=0, tone=(.68, 1.12), jitter=.02)
# Tied behind, two ends hanging.
c, n = belt_at(180, 1.165, .030)
hull([c + V((x, -y, z)) for x, y, z in ((-.050, .0, -.040), (.050, .0, -.040), (-.056, .0, .040), (.056, .0, .040), (-.034, .044, -.026), (.034, .044, -.026), (-.034, .044, .030), (.034, .044, .030))], OCHRE, waist, bevel=.012, tone=(.70, 1.14))
for q, long_ in ((1, .52), (-1, .43)):
    rows = []
    for t in steps(0, 1, 7):
        z = 1.150 - long_ * t
        c = on_gown(180 + q * (4 + 9 * t), z, .050)[0]
        rows.append([(c + X * .050 * (.8 + .3 * t) * u + V((0, .012 * u * u, .02 * abs(u) * (t == 1))), V((u * .2, -1, .08)).normalized()) for u in (-1, -.4, .4, 1)][::-1])
    sheet(rows, cloth_(OCHRE, .35, 18), coat, .008, False, tone=(.70, 1.12))
    line_of([(c + n * .003 + Z * .016, n) for c, n in rows[-1]], .014, RED, coat)
tally("coat")

# ---- shoulders: three broad plates of scales a side, gold at the edge -------------------------------------------------------------------
def one_pad(q):
    C = V((q * .318, -.004, 1.700))
    def on(u, v, out=0.):
        th, ph = radians(lerp(-30, 112, v)), radians(u * 78)
        d = V((q * sin(th), -sin(ph) * cos(th * .35), cos(th) * cos(ph * .55))).normalized()
        return C + V((d.x * .200, d.y * .214, d.z * .150)) + d * out, d
    sheet([[on(u, v, -.004) for u in steps(-1, 1, 14)][::-q] for v in steps(0, 1.04, 8)], RED_DEEP, pad, .010, False, tone=(.70, 1.08), jitter=.02)
    scales(lambda u, v: on(u, v), steps(-1, 1, 7), steps(.10, .96, 4), pad)
    line_of([on(u, 1.04, .018) for u in steps(-1, 1, 18)], .034, GILT_LIT, pad, tone=(.70, 1.14))
    line_of([on(u, .06, .018) for u in steps(-1, 1, 18)], .036, GILT, pad, tone=(.70, 1.14))
    for u in (-.75, -.25, .25, .75):
        stud(on(u, .06, .020)[0], on(u, .06)[1], .012, GILT_LIT, pad)
sides(one_pad)
# The straps the drum hangs from: over the shoulders, crossed behind, and down to its hoops.
strap_ = part("DC_Strap")
def strap(q):
    line = [(coat_at(180 + q * 14, 1.30, .034)), (coat_at(180 - q * 4, 1.46, .034)), (coat_at(180 - q * 24, 1.62, .034)), (coat_at(180 - q * 38, 1.735, .034))]
    top = [(V((q * .185, y, z)), V((0, n0, n1)).normalized()) for y, z, n0, n1 in ((-.06, 1.800, -.2, 1), (.04, 1.806, .1, 1), (.13, 1.775, .6, 1))]
    down = [(V((q * x, y, z)), V((0, .75, .66))) for x, y, z in ((.195, .245, 1.680), (.215, .345, 1.585), (.235, .445, 1.495))]
    pts = line + top + down
    curve_ = spline([p for p, _ in pts], 3)
    ns = spline([n for _, n in pts], 3)
    w = lambda p: mix({"Torso": 1}, {"Drum": 1}, ramp(p.y, .22, .44))
    line_of([(p, n.normalized()) for p, n in zip(curve_, ns)], .074, HIDE_DEEP, w, tone=(.72, 1.2), into=strap_)
    line_of([(p + n.normalized() * .005, n.normalized()) for p, n in zip(curve_, ns)], .044, HIDE_LIT, w, tone=(.72, 1.14), into=strap_)
    line_of([(p - n.normalized() * .006, -n.normalized()) for p, n in zip(curve_, ns)], .074, HIDE_DEEP, w, into=strap_)
    for t in (.12, .27, .42, .74, .88):
        i = int(t * (len(curve_) - 1))
        stud(curve_[i] + ns[i].normalized() * .006, ns[i], .014, GILT_LIT, w, into=strap_)
sides(strap)
# On her breast a round of gold with a light in it: shown when she has lost the beat.
heart_at = coat_at(0, 1.590, .030)
lathe(heart_at[0] - heart_at[1] * .024, heart_at[1], ((0, .070), (.010, .092), (.026, .092), (.032, .076)), gilt, chest, 18, **metal)
for k in range(9):
    d_ = X * cos(2 * pi * k / 9) + heart_at[1].cross(X) * sin(2 * pi * k / 9)
    stud(heart_at[0] + d_ * .084 + heart_at[1] * .003, heart_at[1], .010, GILT_LIT, chest)
lit("heart")
lathe(heart_at[0] - heart_at[1] * .002, heart_at[1], ((0, .070), (.014, .058), (.022, .032), (.024, .008)), GLOW, chest, 16, into=part("DC_Heart"), mat="glow", tone=(1, 1), jitter=0, edge=0)
tally("shoulders")

# ---- the mantle: a pale fell over both shoulders, thrown off after the first stage ---------------------------------------------------------
fell = part("DC_Mantle")
def mantle_at(a, v, out=0.):
    """Over the shoulders: a round the neck (0 ahead), v from the collar out and down."""
    r = radians(a)
    away = V((sin(r), cos(r), 0))
    reach_x, reach_y = .175 + .365 * v ** .8, .150 + .215 * v ** .8
    z = 1.850 - .050 * v - .300 * v ** 2.2 - .10 * v * max(0, cos(r)) ** 2
    return V((sin(r) * reach_x, .004 + cos(r) * reach_y, z)) + (away * .5 + Z).normalized() * out, (away * lerp(.25, 1.1, v) + Z * .8).normalized()
sheet([[mantle_at(a, v) for a in steps(36, 324, 30)] for v in steps(0, .92, 6)], FELL_DEEP, mantle, .016, False, into=fell, tone=(.70, 1.06))
for k, v in enumerate((.90, .72, .53, .33, .12)):
    many = (34, 30, 26, 22, 18)[k]
    for j in range(many):
        a = lerp(37, 323, (j + .5 * (k % 2) + random.uniform(-.2, .2)) / (many - .5))
        c, n = mantle_at(a, v, .010)
        out_, _ = mantle_at(a, v + .16, .010)
        d = (out_ - c).normalized()
        w = d.cross(n).normalized() * random.uniform(-.030, .030)
        l = random.uniform(.105, .150)
        lock([c - d * .03, c + d * l * .35 + n * .030, c + d * l * .72 + n * .026 - Z * .012 + w * .6, c + d * l * 1.08 + n * .006 - Z * .040 + w * 1.4], .084, .034,
             lambda p, s_=random.uniform(.1, .8): FELL.lerp(FELL_LIT, clamp(s_ + noise.noise(p * 16))).lerp(FELL_DEEP, clamp(-noise.noise(p * 9 + V((3, 0, 0))) * .9)), mantle, out=lambda p, n=n: n, n=2, root=.75, taper=.45, into=fell, tone=(.70, 1.08))
for q in (1, -1):
    c, n = mantle_at(q * 38, .36, .034)
    lathe(c - n * .010, n, ((0, .046), (.010, .056), (.026, .054), (.034, .036), (.038, .010)), gilt, mantle, 14, into=fell, **metal)
    stud(c + n * .026, n, .018, RED_LIT, mantle, into=fell)
a, b = mantle_at(38, .36, .050)[0], mantle_at(-38, .36, .050)[0]
for t in steps(0, 1, 8):
    c = a.lerp(b, t) + V((0, .05, -.050)) * sin(pi * t)
    band(c, X if int(t * 8) % 2 else Z, .010, .019, .006, GILT_LIT, chest, 8, bevel=0, into=fell)
tally("mantle")

# ---- the standard on her back -------------------------------------------------------------------------------------------------------------
tube([POLE + V((0, .010, -.18)), POLE + V((0, 0, .5)), V((0, POLE.y, BAR + .10))], (.026, .024, .020), lambda p: HIDE_DEEP.lerp(HIDE, clamp(.5 + noise.noise(V((p.x * 30, p.y * 30, p.z * 4))))), chest, n=8, bevel=0, tone=(.64, 1.18))
for z in (1.34, 1.62, 2.55, BAR - .10):
    lathe(V((0, POLE.y, z)), Z, ((0, .025), (.004, .034), (.030, .034), (.034, .025)), gilt, chest, 10, **metal)
for z in (1.32, 1.60):
    hull([V((x, y, z + h)) for x in (-.060, .060) for y in (-.215, POLE.y + .012) for h in (-.030, .030)], HIDE_DEEP, chest, bevel=.010, tone=(.66, 1.18))
tube([V((-.235, POLE.y - .030, BAR)), V((0, POLE.y - .034, BAR + .006)), V((.235, POLE.y - .030, BAR))], (.017, .020, .017), HIDE, chest, n=7, bevel=0, tone=(.64, 1.18))
for q in (1, -1):
    lathe(V((q * .225, POLE.y - .030, BAR)), X * q, ((0, .020), (.006, .030), (.026, .030), (.044, .016), (.060, .004)), gilt, chest, 10, **metal)
# On top two horns of gold round a peak.
lathe(V((0, POLE.y, BAR + .09)), Z, ((0, .022), (.012, .040), (.040, .040), (.052, .024)), gilt, chest, 12, **metal)
hull([V((x, POLE.y + y, BAR + z)) for x, y, z in ((-.030, 0, .14), (.030, 0, .14), (0, .016, .15), (0, -.016, .15), (0, 0, .34))], GILT_LIT, chest, bevel=.004, tone=(.62, 1.16))
for q in (1, -1):
    tube([V((q * .018, POLE.y, BAR + .13)), V((q * .090, POLE.y, BAR + .155)), V((q * .125, POLE.y, BAR + .225)), V((q * .108, POLE.y, BAR + .300))], (.020, .020, .014, .003), gilt, chest, n=7, bevel=0, tone=(.62, 1.18))
def flag_w(p):
    return mix(mix({"FlagLow": 1}, {"Flag": 1}, ramp(p.z, 2.16, 2.40)), {"Torso": 1}, ramp(p.z, BAR - .07, BAR - .02))
def flag_at(u, t, out=0.):
    z = lerp(BAR - .012, FLAG[2].z, t) + (.17 * (1 - abs(u)) if t == 1 else 0)
    y = lerp(FLAG[0].y, FLAG[2].y, t) - .022 * sin(t * 7 + u * 2.2) * t - .012 * cos(u * 5)
    return V((u * (.205 + .012 * sin(t * 5)), y - out, z)), V((.12 * cos(u * 5 + 1), -1, .1 * cos(t * 7))).normalized()
grid = [[flag_at(u, t) for u in steps(1, -1, 12)] for t in steps(0, 1, 16)]
flag_c = lambda p: RED.lerp(RED_DEEP, clamp(.15 + .9 * noise.noise(V((p.x * 7, 2, p.z * 2.4))))).lerp(RED_LIT, clamp(-noise.noise(V((p.x * 9, 5, p.z * 3))) * .9))
sheet(grid, flag_c, flag_w, .009, False, tone=(.72, 1.10), jitter=.012)
for out_, way in ((.004, 1), (-.0135, -1)):
    for u in (-.90, .90):
        line_of([(p, n * way) for p, n in [flag_at(u, t, out_) for t in steps(.01, .96, 14)]], .022, GILT_LIT, flag_w)
    line_of([(p, n * way) for p, n in [flag_at(u, .045, out_) for u in steps(-.92, .92, 10)]], .024, GILT_LIT, flag_w)
    # Her sign: a drum seen from the end, a peak above it, three strokes below.
    for t0, r in ((.36, .118), (.36, .070)):
        line_of([(p, n * way) for p, n in [flag_at(sin(a) * r / .205, t0 + cos(a) * r / 1.25, out_ * 1.2) for a in steps(0, 2 * pi, 22)]], .020 if r > .1 else .014, GILT_LIT, flag_w)
    line_of([(p, n * way) for p, n in [flag_at(x / .205, t, out_ * 1.2) for x, t in ((-.110, .235), (-.045, .165), (-.012, .195), (.040, .135), (.110, .235))]], .020, GILT_LIT, flag_w)
    for k, half_ in enumerate((.62, .46, .62)):
        line_of([(p, n * way) for p, n in [flag_at(u, .56 + .055 * k, out_ * 1.2) for u in (-half_, 0, half_)]], .024, GILT_LIT, flag_w)
tally("standard")

# ---- arms: red sleeves, iron on the forearms, hide gloves -----------------------------------------------------------------------------------
def one_arm(q):
    s, x, low = side(q), q * SHO.x, only("Lower" + side(q))
    ringed = lambda z, rx, ry=None, cy=0., cx=0.: [V((x + q * cx + sin(a) * rx, cy + cos(a) * (ry or rx), z)) for a in [2 * pi * k / 14 for k in range(14)]]
    rings([ringed(1.765, .058, .070, 0, -.060), ringed(1.745, .098, .110, 0, -.026), ringed(1.69, .120, .130), ringed(1.60, .122, .128), ringed(1.50, .114, .118), ringed(1.41, .110, .112, -.004), ringed(1.345, .108, .110, -.006), ringed(1.28, .108, .108, -.004), ringed(1.225, .100, .102)],
          lambda p: RED.lerp(RED_DEEP, clamp(.30 + .9 * sin(p.z * 50 + p.y * 16) * clamp((1.58 - p.z) / .2))).lerp(RED_LIT, clamp((p.z - 1.46) / .2) * .5), sleeve, bevel=0, tone=(.68, 1.14), jitter=.02)
    rings([ringed(1.27, .070, .076, .004), ringed(1.20, .080, .086, .008), ringed(1.10, .070, .074, .004), ringed(.995, .052, .056)], HIDE_DEEP, forearm, bevel=0, tone=(.74, 1.10))
    # Two long plates of iron round the forearm, a gold hoop at each end, a boss on the elbow.
    for a0, a1 in ((-1.35, 1.35), (1.75, 4.55)):
        rows = [[(V((x + q * sin(a) * r, .004 + cos(a) * r, z)), V((q * sin(a), cos(a), 0))) for a in steps(a0, a1, 7)][::q] for z, r in ((1.262, .108), (1.20, .102), (1.12, .092), (1.045, .080))]
        sheet(rows, iron, forearm, .010, False, tone=(.60, 1.24))
    for z, r in ((1.262, .110), (1.045, .083)):
        rings([ringed(z + dz, r + o, r + .004 + o) for dz, o in ((-.020, -.010), (-.014, .009), (.014, .009), (.020, -.010))], gilt, forearm if z < 1.2 else low, bevel=0, tone=(.64, 1.18))
    for k in range(3):
        c = V((x + q * (.104 - .008 * k), 0, 1.205 - .055 * k))
        stud(c, X * q, .012, GILT_LIT, forearm)
    lathe(V((x, -.092, 1.330)), -Y, ((0, .054), (.016, .058), (.032, .042), (.046, .012)), iron, low, 10, **metal)
    hand, F, k = only("Hand" + s), m_(FIST, q), 1.20
    P = lambda a, b, c: F + V((q * a, b, c)) * k
    glove = lambda p: HIDE.lerp(HIDE_LIT, clamp(.4 + noise.noise(p * 34)))
    tube([P(.004, 0, .096), P(.010, 0, .074), P(.026, .000, .050)], (.050, .048, .047), glove, forearm, n=10, flat=.95, bevel=0, tone=(.70, 1.14))
    hull([P(a, b, c) for a, b, c in ((.018, -.036, .062), (.018, .036, .062), (.046, -.034, .056), (.046, .034, .056), (.064, -.046, .012), (.064, .046, .012), (.058, -.046, -.026), (.058, .046, -.024), (.034, -.046, -.026), (.034, .046, -.024), (.026, -.040, .030), (.026, .044, .030))], glove, hand, bevel=.007, tone=(.70, 1.16))
    hull([P(a, b, c) for a, b, c in ((.052, -.030, .046), (.052, .030, .046), (.068, -.042, .014), (.068, .042, .014), (.064, -.044, -.018), (.064, .044, -.018), (.076, 0, .012))], iron, hand, bevel=.003, tone=(.62, 1.22), edge=.2)
    for b, r in ((.0355, .0140), (.0120, .0148), (-.0115, .0144), (-.0345, .0130)):
        K0, K1, K2, K3 = P(.046, b, -.014), P(.026, b, -.056), P(-.024, b * .97, -.052), P(-.044, b * .94, -.016)
        r *= k
        tube([K0, P(.044, b, -.040), K1], (r * 1.08, r * 1.10, r), glove, only("Fingers" + s), n=7, bevel=0, tone=(.70, 1.16))
        tube([K1, P(.002, b, -.062), K2, K3, K3 + V((q * .006, 0, .014))], (r, r, r * .98, r * .90, r * .45), glove, only("Tips" + s), n=7, bevel=0, tone=(.70, 1.16))
    tube([P(.034, .030, .040), P(.006, .054, .038), P(-.026, .050, .022), P(-.044, .036, .002), P(-.046, .026, -.012)], (.0205, .0195, .0178, .0160, .009), glove, only("Thumb" + s), n=8, bevel=0, tone=(.70, 1.16))
sides(one_arm)
tally("arms")

# ---- the beaters: from the middle of the fist along +Y, like a stick held out ahead ---------------------------------------------------------
REACH, KNOB = .43, .112
def one_beater(q):
    w, F = only("Beater" + side(q)), m_(FIST, q) + V((0, 0, -.010))
    lathe(F - Y * .150, Y, ((0, .016), (.008, .030), (.030, .030), (.042, .020), (.080, .019), (.22, .020), (.40, .023), (.52, .026)), lambda p: HIDE_LIT.lerp(HIDE, clamp(.5 + noise.noise(V((p.x * 40, p.y * 6, p.z * 40))))), w, 9, tone=(.62, 1.2))
    for k in range(6):
        band(F + Y * (-.085 + .032 * k), Y, .018, .0255, .010, HIDE_DEEP if k % 2 else RED_DEEP, w, 9, bevel=0, tone=(.7, 1.14))
    lathe(F - Y * .158, Y, ((0, .018), (.006, .034), (.022, .034), (.028, .020)), gilt, w, 10, **metal)
    lathe(F + Y * (REACH - .135), Y, ((0, .026), (.008, .046), (.034, .052), (.044, .040)), gilt, w, 12, **metal)
    # The head: hide wound tight over felt, two gold hoops, a cap of iron.
    lathe(F + Y * (REACH - .110), Y, ((0, .046), (.018, .084), (.055, KNOB), (.110, KNOB * 1.05), (.165, KNOB), (.205, .082), (.222, .050)), lambda p: HIDE_LIT.lerp(LINEN, .35).lerp(HIDE, clamp(.45 + noise.noise(p * 24))), w, 16, tone=(.64, 1.16))
    for h, r in ((-.046, KNOB * 1.02), (.046, KNOB * 1.02)):
        band(F + Y * (REACH + h), Y, r - .010, r + .011, .013, gilt, w, 16, bevel=0, tone=(.62, 1.2))
        for a in steps(0, 2 * pi, 8)[:-1]:
            d = V((cos(a), 0, sin(a)))
            stud(F + Y * (REACH + h) + d * (r + .010), d, .010, GILT_LIT, w)
    for a in steps(0, 2 * pi, 9)[:-1]:
        d = lambda t: V((cos(a + t), 0, sin(a + t)))
        line_of([(F + Y * (REACH + h) + d(h * 3) * (KNOB * 1.05 + .003), d(h * 3)) for h in (-.030, 0, .030)], .009, HIDE_DEEP, w)
    lathe(F + Y * (REACH + .098), Y, ((0, .070), (.008, .066), (.022, .040), (.028, .010)), iron, w, 12, **metal)
sides(one_beater)
tally("beaters")

# ---- legs: narrow under the gown, in boots with fur at the top and iron toes ------------------------------------------------------------------
def one_leg(q):
    x, shin = q * LEG.x, only("Shin" + side(q))
    rows = [[V((q * (cx + sin(a) * rx * f), cy + cos(a) * ry * f, z)) for a, f in [(2 * pi * k / 16, 1 + .04 * cos(k * pi)) for k in range(16)]]
            for z, cx, cy, rx, ry in ((1.13, .082, -.002, .104, .124), (1.05, .114, -.004, .114, .130), (.95, .146, .000, .112, .122), (.83, .160, .004, .106, .112), (.73, .165, .008, .099, .106), (.64, .165, .012, .097, .102), (.56, .165, .004, .098, .102), (.49, .165, -.002, .102, .108), (.43, .165, -.004, .084, .088))]
    rings(rows, cloth_(CLOTH, .30, 9), leg_, bevel=0, tone=(.66, 1.16), jitter=.03)
    ring = lambda z, cy, rx, ry: [V((x + sin(a) * rx, cy + cos(a) * ry, z)) for a in [2 * pi * k / 16 for k in range(16)]]
    rings([ring(z, cy, rx, ry) for z, cy, rx, ry in ((.150, -.012, .074, .084), (.21, -.012, .075, .086), (.30, -.012, .084, .094), (.40, -.010, .092, .100), (.470, -.006, .096, .102))],
          lambda p: HIDE_DEEP.lerp(HIDE, clamp(.35 + noise.noise(V((p.x * 14, p.y * 14, p.z * 6))) + .5 * clamp((p.z - .3) / .2))), boot, bevel=0, tone=(.66, 1.18), jitter=.03)
    # A greave of iron up to the knee, gold at its edge.
    rows = [[(V((x + sin(a) * r, cy + cos(a) * (r + .008), z)), V((sin(a), cos(a), .05)).normalized()) for a in steps(-1.15, 1.15, 7)][::-1] for z, r, cy in ((.660, .098, .012), (.600, .112, .010), (.50, .112, -.002), (.36, .100, -.008), (.235, .090, -.010))]
    sheet(rows, iron, lambda p: mix({"Shin" + side(q): 1}, {"Thigh" + side(q): .4, "Shin" + side(q): .6}, ramp(p.z, .60, .68)), .012, False, tone=(.60, 1.24))
    line_of([(c + n * .003 - Z * .012, n) for c, n in rows[0]], .022, GILT_LIT, shin)
    line_of([(c + n * .003, n) for c, n in [r[4] for r in rows]], .020, GILT, shin)
    line_of([(c + n * .003 + Z * .012, n) for c, n in rows[-1]], .022, GILT, shin)
    for j in range(15):
        a = 2 * pi * (j + random.uniform(-.2, .2)) / 15
        d = V((sin(a), cos(a), 0))
        c = V((x, -.006, .505)) + V((d.x * .096, d.y * .104, 0))
        if d.y < .45:
            lock([c + Z * .02, c + d * .030, c + d * .034 - Z * .045, c + d * .020 - Z * random.uniform(.075, .10)], .050, .024, lambda p: FELL.lerp(FELL_DEEP, clamp(.2 + noise.noise(p * 20))), shin, out=lambda p, d=d: d, n=2, root=.8, five=True)
    sole = lambda pts: [V((x + sx * w, y, z)) for y, w, z in pts for sx in (-1, 1)]
    hull(sole(((-.118, .050, .034), (-.114, .056, .100), (-.076, .070, .185), (.056, .070, .185), (.100, .072, .140), (.190, .076, .104), (.232, .058, .076), (.246, .036, .050), (.190, .082, .036), (.06, .072, .036), (-.05, .062, .036))), lambda p: HIDE_DEEP.lerp(HIDE, clamp((p.z - .06) / .10) * .9), boot, bevel=.008, tone=(.68, 1.18))
    hull(sole(((-.126, .056, .0), (-.126, .056, .048), (-.03, .066, .048), (.06, .076, .036), (.190, .088, .036), (.236, .064, .040), (.262, .038, .044), (.262, .038, .018), (.222, .064, .002), (.190, .086, .0), (.06, .072, .0))), INK, boot, bevel=0, tone=(.8, 1.1))
    hull(sole(((.160, .084, .038), (.160, .080, .118), (.216, .064, .092), (.254, .040, .066), (.262, .040, .042))), iron, boot, bevel=.004, tone=(.60, 1.24), edge=.22)
sides(one_leg)
tally("legs")

# ---- the drum: staves lacquered red, gold hoops, cords from end to end, and a gap behind each hoop that its light comes out of ------------------
def on_drum(a, x, out=0.):
    """A place on the barrel: a round it (0 on top, 90 ahead), x along it, its right positive."""
    k = 1 - (x / WIDE) ** 2
    r = MOUTH + (BELLY - MOUTH) * k ** .75
    way = V((0, sin(radians(a)), cos(radians(a))))
    n = (way - X * (-.75 * (BELLY - MOUTH) * max(k, .02) ** -.25 * -2 * x / WIDE ** 2) * -1).normalized() if abs(x) < WIDE * .98 else way
    return DRUM_ + X * x + way * (r + out), n
def shape_drum(into, w, at=lambda p: p):
    kw = dict(into=into)
    xs = [-.405, -.38, -.30, -.20, -.10, 0, .10, .20, .30, .38, .405]
    staves = 20
    def lacquer(p):
        a = (math.degrees(math.atan2(p.y - DRUM_.y, p.z - DRUM_.z)) % 360) / 360 * staves
        seam = clamp((abs((a + .5) % 1 - .5) - .42) / .06)
        c = RED.lerp(RED_LIT, clamp(.25 + noise.noise(V((p.x * 5, a * 1.7 // 1, 3))) * 1.1)).lerp(RED_DEEP, clamp(.2 - noise.noise(V((p.x * 9, p.y * 9, p.z * 9))) * 1.2))
        worn_ = clamp((noise.noise(p * 11) + .5 * noise.noise(p * 31) - .42) * 5)
        return c.lerp(HIDE_LIT, worn_ * .8) * (1 - .35 * seam)
    rings([[on_drum(a, x)[0] for a in steps(0, 360, staves * 2)[:-1]] for x in xs], lacquer, w, bevel=0, tone=(.66, 1.16), jitter=.03, **kw)
    # In the middle a broad belt painted with peaks.
    for x in (-.115, .115):
        line_of([(p, n) for p, n in [on_drum(a, x, .004) for a in steps(0, 360, 40)]], .022, GILT_LIT, w, **kw)
    zig = []
    for k in range(17):
        zig.append(on_drum(k * 22.5, -.070 if k % 2 else .070, .005))
    line_of([z for a, b in zip(zig, zig[1:]) for z in (a, ((a[0] + b[0]) / 2 + (a[1] + b[1]).normalized() * .006, (a[1] + b[1]).normalized()))] + zig[-1:], .020, LINEN, w, **kw)
    for k in range(16):
        c, n = on_drum(k * 22.5, .042 if k % 2 else -.042, .004)
        stud(c, n, .013, GILT_LIT, w, **kw)
    for q in (1, -1):
        # The gap, dark behind the light.
        rings([[on_drum(a, q * x, o)[0] for a in steps(0, 360, 40)[:-1]] for x, o in ((.400, -.045), (.452, -.045))], INK, w, bevel=0, caps=(False, False), **kw)
        # Hoops.
        for x, wide, high in ((.388, .020, .016), (.478, .028, .026)):
            rings([[DRUM_ + X * q * (x + dx) + V((0, sin(radians(a)), cos(radians(a)))) * (MOUTH + (.012 if x < .4 else 0) + o) for a in steps(0, 360, 40)[:-1]] for dx, o in ((-wide, -.030), (-wide * .8, high), (wide * .8, high), (wide, -.030))], gilt, w, bevel=0, tone=(.60, 1.20), **kw)
        for k in range(12):
            a = k * 30 + 15
            d = V((0, sin(radians(a)), cos(radians(a))))
            stud(DRUM_ + X * q * .478 + d * (MOUTH + .026), d, .014, GILT_LIT, w, **kw)
            # Pegs of horn across the gap: they hold the skin.
            tube([DRUM_ + X * q * .500 + d * (MOUTH + .012), DRUM_ + X * q * .440 + d * (MOUTH + .040), DRUM_ + X * q * .372 + d * (MOUTH + .046)], (.010, .017, .007), lambda p: HORN.lerp(HIDE_LIT, clamp(.2 + noise.noise(p * 30))), w, n=6, bevel=0, tone=(.66, 1.14), **kw)
    # Cords between the pegs, there and back.
    for k in range(12):
        for q in (1, -1):
            pts = [on_drum(lerp(k * 30 + 15, k * 30 + 15 + q * 15, t), lerp(.372, .0, t) * q, .014 + (.018 if t < .2 else 0)) for t in steps(0, 1, 6)]
            tube([p for p, _ in pts], [.0085] * 7, lambda p: LINEN.lerp(LINEN_DEEP, clamp(.4 + noise.noise(p * 70))), w, n=5, bevel=0, tone=(.66, 1.12), **kw)
shape_drum(part("DC_Drum"), drum_)
def shape_skin(q, painted, light, w):
    """A skin with a slight bulge, and the light in it: the rim, and her sign painted on it, which the light shines through."""
    c, out_ = DRUM_ + X * q * WIDE, X * q
    at = lambda r, a, o=0.: c + V((0, sin(a), cos(a))) * r + out_ * (.004 + .034 * (1 - (r / MOUTH) ** 2) + o)
    turn_ = steps(0, 2 * pi, 36)[:-1]
    skin_c = lambda p: LINEN.lerp(FELL_LIT, .45).lerp(HIDE_LIT, clamp(((p - c).length / MOUTH - .55) * .9 + .5 * noise.noise(p * 12)))
    rings([[at(r, a, o) for a in turn_][::q] for r, o in ((MOUTH - .004, -.030), (MOUTH + .004, .0), (.26, 0), (.19, 0), (.11, 0), (.04, 0))], skin_c, w, bevel=0, into=painted, caps=(False, True), tone=(.84, 1.04), jitter=.012)
    lit("skin" + side(q))
    glow = dict(mat="glow", tone=(1, 1), jitter=0, edge=0, into=light)
    n = lambda p: out_
    line_of([(at(MOUTH - .024, a, .004), out_) for a in steps(0, 2 * pi, 36)], .022, GLOW, w, **glow)
    line_of([(at(.150, a, .004), out_) for a in steps(0, 2 * pi, 28)], .030, GLOW, w, **glow)
    for k in range(3):
        # Three strokes, bent round the middle.
        a0 = 2 * pi * k / 3
        line_of([(at(r, a0 + t * 1.15, .005), out_) for t, r in ((0, .030), (.35, .060), (.7, .092), (1., .118))], (.014, .034, .034, .010), GLOW, w, **glow)
        line_of([(at(r, a0 + .55 + t * .55, .005), out_) for t, r in ((0, .186), (.5, .214), (1., .252))], (.030, .036, .008), GLOW, w, **glow)
        line_of([(at(r, a0 + 1.60 + t * .55, .005), out_) for t, r in ((0, .186), (.5, .214), (1., .252))], (.030, .036, .008), GLOW, w, **glow)
    rings([[on_drum(a, q * x, -.020)[0] for a in steps(0, 360, 36)[:-1]] for x in (.404, .450)], GLOW, only("Drum") if w is not None else None, bevel=0, caps=(False, False), smooth=False, **{**glow, "into": light})
for q in (1, -1):
    shape_skin(q, part("DC_Skin" + side(q)), part("DC_Light" + side(q)), only("Skin" + side(q)))
tally("drum")
