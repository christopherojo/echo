"""The Cablewright itself: bones, head, beard, work coat, wheel, arms, boots, and the bridge pin. Run by build.py; not a script of its own.

Modelled facing +Y with its right at +X, standing straight with both arms down. All bones hang from Root; build.py says where each is.
Made toward docs/gameplay/guard-boss/DESIGN.md: an old rigger, broad above narrow legs, with a bridge's pulley wheel on the back.
"""
SKIN, SKIN_LIT, SKIN_DEEP, LIP = lin("b07a58"), lin("d49a70"), lin("6a3f33"), lin("8a4f45")
HAIR, HAIR_LIT, HAIR_DEEP = lin("b9b4b6"), lin("efeae4"), lin("74707f")
BLUE, BLUE_LIT, BLUE_DEEP = lin("2c4a78"), lin("4d76ab"), lin("182a4e")
QUILT, QUILT_LIT, QUILT_DEEP = lin("d8c39c"), lin("f3e5c4"), lin("8f7658")
RUST, RUST_LIT, RUST_DEEP = lin("b2492c"), lin("dc7a45"), lin("6c2a24")
HIDE, HIDE_LIT, HIDE_DEEP = lin("6d4a35"), lin("98694a"), lin("3a2826")
TROUSER, SHIRT, INK = lin("4a4048"), lin("cdbfa9"), lin("241b26")
BRONZE, BRONZE_LIT, BRONZE_DEEP = lin("b07b3a"), lin("f0c676"), lin("694325")
GREEN, GREEN_LIT = lin("4f9a88"), lin("8fcdb6")                      # what the weather makes of bronze
IRON_, IRON_LIT, CABLE, CABLE_LIT = lin("565264"), lin("8b8a9c"), lin("6f6a78"), lin("b9b6c0")

# ---- where things are in the pose it is bound in --------------------------------------------------------------------------------
HIPS, WAIST, NECK_ = V((0, 0, 1.10)), V((0, 0, 1.20)), V((0, .03, 1.80))
SHO, ELB, FIST = V((.355, 0, 1.690)), V((.355, 0, 1.320)), V((.355, 0, .960))
LEG, KNE, ANK = V((.150, 0, 1.10)), V((.150, 0, .630)), V((.150, 0, .165))
HUB = V((0, -.390, 1.770))                                            # the middle of the wheel
LEANS = radians(14)                                                    # its top is further back than its foot
side = lambda q: "_r" if q > 0 else "_l"
m_ = lambda v, q: V((v.x * q, v.y, v.z))
KNUCKLE, JOINT_, THUMB_ = V((.050, 0, -.022)), V((.028, 0, -.066)), V((.034, .042, .034))
CHAIN = [180 + (4 - i) * 30 for i in range(9)]
TOP, MIDDLE, HEM = 1.20, .86, .50

LEVELS = ((1.800, .110, .100, .010), (1.770, .190, .135, .004), (1.730, .285, .172, .000), (1.660, .312, .205, .004), (1.560, .305, .225, .010), (1.440, .270, .215, .012), (1.320, .238, .196, .008),
          (1.220, .222, .184, .004), (1.120, .248, .206, .000), (.980, .292, .240, -.006), (.800, .335, .285, -.014), (.620, .380, .330, -.020), (.420, .430, .380, -.026))
def coat_at(a, z, out=0.):
    """The coat at an angle (0 ahead, 90 its right, 180 behind) and a height: a point, and which way is out."""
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

rest_ = {"Root": V((0, 0, 0)), "Hip": HIPS, "Torso": WAIST, "Head": NECK_, "Wheel": HUB, "Pin": FIST.copy(), "PinB": V((-.30, -.10, 1.10))}
for q in (1, -1):
    s = side(q)
    rest_.update({"Boot" + s: V((q * LEG.x, 0, 0)), "Thigh" + s: m_(LEG, q), "Shin" + s: m_(KNE, q), "Upper" + s: m_(SHO, q), "Lower" + s: m_(ELB, q), "Hand" + s: m_(FIST, q),
                  "Fingers" + s: m_(FIST + KNUCKLE, q), "Tips" + s: m_(FIST + JOINT_, q), "Thumb" + s: m_(FIST + THUMB_, q), "Braid" + s: V((q * .055, .165, 1.80)), "BraidLow" + s: V((q * .075, .215, 1.62))})
for i in range(9):
    rest_["Tail%d" % i], rest_["TailLow%d" % i] = tail_at(i, TOP), tail_at(i, MIDDLE)
rig = skeleton([(n, p, p + V((0, .15, 0)), None if n == "Root" else "Root") for n, p in rest_.items()])

head, hips, chest, wheel = only("Head"), only("Hip"), only("Torso"), only("Wheel")
of = lambda p: side(p.x)
def trunk(p):
    return mix({"Hip": 1}, {"Torso": 1}, ramp(p.z, 1.14, 1.32))
def sleeve(p):
    s = of(p)
    w = mix({"Torso": 1}, {"Upper" + s: 1}, ramp(p.z, SHO.z + .07, SHO.z - .07) * clamp((abs(p.x) - .20) / .10))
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
    return mix({"Torso": 1}, {"Upper" + s: .72, "Torso": .28}, ramp(abs(p.x), .23, .40))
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
    return trunk(p) if p.z > 1.25 else mix(tails(p), {"Hip": .7, "Torso": .3}, ramp(p.z, 1.08, 1.20))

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
def aged(tint=None, much=1.):
    """Bronze as it hangs in the rain: bright where hands and cable rub it, green in what lies low."""
    base = tint or BRONZE
    def f(p):
        k = noise.noise(p * 7.) + .5 * noise.noise(p * 19.)
        return base.lerp(GREEN, clamp((k - .02) * 2.4 * much, 0, .85)).lerp(BRONZE_LIT, clamp((-k - .28) * 1.6, 0, .5))
    return f

# ---- the head, worked on in a size of its own and then set on its neck -------------------------------------------------------------
face_from = len(BODY)
def skull(p):
    x = V((abs(p.x), p.y, p.z))
    d = egg(x, (0, -.012, 1.830), (.096, .112, .108))
    d = melt(d, egg(x, (0, .030, 1.760), (.076, .074, .092)), .040)
    d = melt(d, pill(x, (.070, -.006, 1.750), (.036, .066, 1.690), .0190, .0190), .030)
    d = melt(d, egg(x, (.058, .066, 1.778), (.025, .024, .0165)), .020)
    d = melt(d, pill(x, (.012, .097, 1.8150), (.056, .078, 1.8170), .0125, .0105), .016)
    d = -melt(-d, egg(x, (.0365, .112, 1.793), (.021, .018, .0125)), .016)
    d = melt(d, pill(x, (0, .096, 1.808), (.004, .124, 1.764), .0090, .0125), .014)
    d = melt(d, egg(x, (0, .1235, 1.7575), (.0165, .0160, .0130)), .008)
    d = melt(d, egg(x, (.0195, .1080, 1.7550), (.0110, .0130, .0095)), .006)
    return melt(d, egg(x, (0, .088, 1.7220), (.032, .015, .0180)), .016)
def outward(p, e=.0012):
    return V((skull(p + X * e) - skull(p - X * e), skull(p + Y * e) - skull(p - Y * e), skull(p + Z * e) - skull(p - Z * e))).normalized()
def face_at(x, z, out=.0009):
    p = trace(skull, (x, .24, z), (0, -1, 0), .32)
    n = outward(p)
    return p + n * out, n
def skin(p):
    x = abs(p.x)
    c = SKIN.lerp(SKIN_LIT, clamp((p.z - 1.74) / .11) * .45)
    c = c.lerp(SKIN_LIT, .60 * clamp(1 - abs(x - .056) / .024) * clamp(1 - abs(p.z - 1.783) / .015) * (p.y > .04))
    c = c.lerp(LIP, .40 * clamp(1 - x / .022) * clamp(1 - abs(p.z - 1.757) / .016) * (p.y > .10))    # a nose that has seen weather
    c = c.lerp(SKIN_DEEP, .70 * clamp(1 - abs(x - .038) / .030) * clamp(1 - abs(p.z - 1.799) / .016) * (p.y > .06))
    c = c.lerp(SKIN_DEEP, .60 * clamp((x - .042) / .022) * clamp(1 - abs(p.z - (1.744 + (x - .05) * .5)) / .022) * (p.y > .02))
    return c.lerp(SKIN_DEEP, .85 * clamp((1.683 - p.z) / .010))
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
# Eyes: tired, narrowed by wind, drooping outward.
X0, Z0, WIDE = .0370, 1.7930, .0190
upper = lambda u: Z0 - .0022 * u + .0056 * (1 - abs(u) ** 2.3)
lower = lambda u: Z0 - .0022 * u - .0046 * (1 - abs(u) ** 2.)
us = steps(-1, 1, 8)
on_face([(X0 + WIDE * u, upper(u)) for u in us] + [(X0 + WIDE * u, lower(u)) for u in us[::-1][1:-1]], lin("efe6da"), .0010)
iris = [((cos(a) * .0078 - .0010) / WIDE, Z0 + .0006 + sin(a) * .0078) for a in [2 * pi * k / 14 for k in range(14)]]
on_face([(X0 + WIDE * u, max(lower(u) + .0002, min(upper(u) - .0002, z))) for u, z in iris], lin("5b8fb0"), .0021)
on_face([(X0 - .0010 + cos(a) * .0036, Z0 + .0002 + sin(a) * .0036) for a in steps(0, 2 * pi, 8)[:-1]], INK * .5, .0026)
on_face([(X0 + .0018 + cos(a) * .0018, Z0 + .0026 + sin(a) * .0014) for a in steps(0, 2 * pi, 6)[:-1]], V((1, 1, 1)), .0031)
line_on([(X0 - WIDE - .0010, Z0 - .0006), (X0 - WIDE * .5, upper(-.5) + .0007), (X0 + WIDE * .2, upper(.2) + .0010), (X0 + WIDE + .0040, upper(1) - .0010)], (.0016, .0038, .0046, .0014), INK, .0032)
line_on([(X0 - WIDE * .6, lower(-.6) - .0004), (X0 + WIDE * .2, lower(.2) - .0005), (X0 + WIDE * .95, lower(.95))], (.0006, .0016, .0012), INK, .0018)
for dz, w in ((.0130, .0018), (.0185, .0013)):
    line_on([(X0 - .014, Z0 - dz), (X0 + .003, Z0 - dz - .0030), (X0 + .019, Z0 - dz + .0010)], (.0004, w, .0004), SKIN_DEEP * .85, .0014)
for k in (-1, 0, 1):
    line_on([(X0 + WIDE + .007, Z0 - .003 + k * .004), (X0 + WIDE + .019, Z0 - .003 + k * .009)], (.0014, .0004), SKIN_DEEP * .9, .0014)
line_on([(.0240, 1.7600), (.0360, 1.7490), (.0410, 1.7350)], (.0006, .0024, .0008), SKIN_DEEP * .9, .0010)
line_on([(-.032, 1.8330), (0, 1.8365), (.032, 1.8330)], (.0004, .0015, .0004), SKIN_DEEP * .95, .0010, twice=False)
line_on([(.0560, 1.7850), (.0610, 1.7700), (.0590, 1.7560)], (.0010, .0034, .0006), lin("e2ab86"), .0014)
for q in (1, -1):
    # Heavy brows that hang over the eyes, a big ear.
    brow = spline([(x, 0, z) for x, z in ((.0070, 1.8110), (.021, 1.8190), (.040, 1.8240), (.058, 1.8190), (.0740, 1.8040))], 4)
    rows = []
    for i, p in enumerate(brow):
        t = i / (len(brow) - 1)
        w = .0092 * (sin(pi * (.20 + .80 * t) ** .8) ** .55) + .0006
        rows.append([face_at(q * p.x, p.z + w * v, o) for v, o in ((-1, .0010), (-.3, .0085), (.5, .0070), (1, .0008))][::q])
    sheet(rows, HAIR_LIT, head, .0015, False, tone=(.80, 1.06), jitter=.03)
    E = V((q * .092, -.010, 1.780))
    rim = [E + V((q * x, y, z)) for x, y, z in ((.004, .012, .028), (.015, .004, .036), (.022, -.010, .034), (.025, -.019, .016), (.020, -.018, -.004), (.013, -.010, -.022), (.006, .002, -.036), (.001, .009, -.026))]
    hull(rim + [p - V((q * .012, -.003, 0)) for p in rim], SKIN, head, bevel=.0025, tone=(.86, 1.05), edge=.04)
    fan([E + V((q * (x + .0025), y, z)) for x, y, z in ((.010, .006, .020), (.019, -.008, .023), (.0205, -.012, .006), (.014, -.006, -.012), (.007, .003, -.016))], E + V((q * .0165, -.002, .006)), (q, .3, 0), SKIN_DEEP * .9, head)
    band(E + V((q * .009, .000, -.037)), (0, 1, .1), .006, .0105, .004, BRONZE_LIT, head, 9, bevel=0)
# Moustache, and a beard that covers jaw and throat and ends in two braids.
for q in (1, -1):
    lock([(q * .002, .128, 1.7420), (q * .022, .126, 1.7390), (q * .046, .108, 1.7260), (q * .062, .092, 1.7020), (q * .066, .088, 1.6760)], .030, .017, lambda p: HAIR_LIT.lerp(HAIR, clamp((1.735 - p.z) / .05)), head, out=lambda p: V((p.x * 2, 1, .2)), n=4, root=.6, taper=.6)
    for k, (x, z, w) in enumerate(((.094, 1.768, .030), (.088, 1.742, .036), (.074, 1.720, .040), (.052, 1.706, .042), (.026, 1.700, .042))):
        y = .010 + .022 * k
        lock([(q * x, y, z), (q * x * 1.04, y + .020, z - .030), (q * x * .92, y + .030, z - .066), (q * x * .66, y + .036, z - .100 - .006 * k)], w, .022, lambda p: HAIR.lerp(HAIR_LIT, clamp((p.z - 1.62) / .10) * .8), head, out=lambda p: V((p.x, p.y - .02, -.02)), n=3, root=.8, taper=.55)
hull([V((x, y, z)) for x, y, z in ((-.080, .02, 1.735), (.080, .02, 1.735), (-.050, .094, 1.712), (.050, .094, 1.712), (-.062, .060, 1.655), (.062, .060, 1.655), (-.030, .105, 1.650), (.030, .105, 1.650), (0, .080, 1.615), (-.05, .0, 1.66), (.05, .0, 1.66))], HAIR * .8, head, bevel=.004, tone=(.72, 1.05))
hull([V((x, y, z)) for x, y, z in ((-.024, .108, 1.7070), (.024, .108, 1.7070), (-.013, .118, 1.7010), (.013, .118, 1.7010), (-.020, .112, 1.6930), (.020, .112, 1.6930))], LIP, head, bevel=0)
# Grey hair behind, tied in a short tail; over it a rigger's cap of hide with goggles pushed up on it.
for a in steps(98, 262, 11):
    r = radians(a)
    p = lambda k, z: V((sin(r) * .104 * k, -.014 + cos(r) * .118 * k, z))
    lock([p(.96, 1.835), p(1.08, 1.79), p(1.06, 1.74), p(.92 if abs(a - 180) > 50 else 1.0, 1.695)], .056, .020, lambda q_: HAIR.lerp(HAIR_DEEP, clamp((1.79 - q_.z) / .10)), head, out=lambda q_: V((q_.x, q_.y + .014, .1)), n=3, root=.8)
def cap_at(a, e, out=0.):
    r, u = radians(a), radians(e)
    d = V((sin(r) * cos(u), cos(r) * cos(u), sin(u)))
    low = .006 * math.cos(r * 2)
    return V((0, -.012, 1.838 + low * (1 - e / 90))) + V((d.x * .110, d.y * .128, d.z * .104)) + d * out, d
sheet([[cap_at(a, e, .004) for a in steps(0, 360, 28)[:-1]] for e in (-6, 6, 20, 36, 52, 68, 82)], lambda p: HIDE.lerp(HIDE_LIT, clamp(.4 + .9 * noise.noise(p * 22) + (p.z - 1.88) * 4)), head, .008, True, tone=(.66, 1.16), jitter=.03)
hull([cap_at(a, 84, .004)[0] for a in steps(0, 360, 10)[:-1]] + [V((0, -.012, 1.950))], HIDE_LIT, head, bevel=.003, tone=(.7, 1.15))
stud(V((0, -.012, 1.951)), Z, .014, BRONZE_LIT, head)
for a in (0, 60, 120, 180, 240, 300):
    line_of([cap_at(a, e, .0062) for e in steps(8, 80, 6)], .006, HIDE_DEEP, head)
rings([[cap_at(a, e, o)[0] for a in steps(0, 360, 28)[:-1]] for e, o in ((-10, .006), (-9, .017), (4, .018), (6, .006))], lambda p: HIDE_DEEP.lerp(HIDE, clamp(.5 + noise.noise(p * 20))), head, bevel=0, tone=(.7, 1.14))
for a in steps(0, 360, 14)[:-1]:
    if 40 < a < 320:
        c, n = cap_at(a, -2.5, .018)
        stud(c, n, .0062, BRONZE_LIT, head)
rings([[cap_at(a, 19 + e, o)[0] for a in steps(0, 360, 28)[:-1]] for e, o in ((-5, .005), (-4, .012), (4, .012), (5, .005))], RUST_DEEP, head, bevel=0, tone=(.7, 1.1))
for q in (1, -1):
    c, n = cap_at(q * 23, 21, .012)
    lathe(c - n * .004, n, ((0, .030), (.006, .036), (.020, .036), (.024, .030)), aged(), head, 14, **metal)
    lathe(c + n * .012, n, ((0, .029), (.009, .024), (.011, .012)), lin("86c6cf"), head, 12, tone=(.80, 1.18), jitter=0)
    fan([c + n * .0245 + (X * cos(t) + Z * sin(t)) * .008 + V((-.008, 0, .008)) for t in steps(0, 2 * pi, 6)[:-1]], c + n * .0245 + V((-.008, 0, .008)), n, V((1, 1, 1)), head)
HEAD_AT, BIG = V((0, .040, NECK_.z + .020)), 1.22
for o in BODY[face_from:]:
    for v in o.data.vertices:
        v.co = HEAD_AT + (v.co - V((0, 0, 1.690))) * BIG
# The braids hang over its breast, wound with cord, a bronze ring at each end.
for q in (1, -1):
    s = side(q)
    path = spline([(q * .050, .150, 1.815), (q * .066, .196, 1.740), (q * .080, .222, 1.640), (q * .086, .236, 1.540), (q * .086, .240, 1.455)], 4)
    w = lambda p, s=s: mix(mix({"BraidLow" + s: 1}, {"Braid" + s: 1}, ramp(p.z, 1.58, 1.66)), {"Head": 1}, ramp(p.z, 1.775, 1.825))
    for i in range(len(path) - 1):
        a, b = path[i], path[i + 1]
        d = (b - a).normalized()
        c = (a + b) / 2 + X * .010 * (1 if i % 2 else -1)
        r = lerp(.040, .025, i / len(path))
        loops = [[c + d * h + (d.cross(Y).normalized() * cos(t) + d.cross(d.cross(Y)).normalized() * sin(t) * .8) * r * k for t in [2 * pi * j / 8 for j in range(8)]] for h, k in ((-.030, .45), (-.012, .95), (.010, 1.), (.030, .5))]
        rings(loops, lambda p, i=i: (HAIR_LIT if i % 2 else HAIR) * (1 + .2 * noise.noise(p * 40)), w, bevel=0, tone=(.66, 1.10))
    lathe(path[-1] + Z * .030, -Z, ((0, .024), (.006, .033), (.030, .033), (.036, .024)), aged(BRONZE_LIT, .5), w, 10, **metal)
    lock([path[-1], path[-1] - Z * .045, path[-1] - Z * .085 + Y * .006], .036, .020, HAIR, w, out=lambda p: Y, n=2, taper=.3)
tally("head")

# ---- the scarf: rust, wound twice, one end over the shoulder --------------------------------------------------------------------------
for k, (z, r, h, tilt) in enumerate(((1.755, .150, .062, .05), (1.795, .128, .056, -.04))):
    rows = []
    for t, o in ((-.5, -.018), (-.30, .010), (.05, .020), (.35, .008), (.5, -.020)):
        rows.append([V((sin(a) * (r + .030 + o), .016 + cos(a) * (r + o), z + h * t + tilt * sin(a) * .4 - .020 * max(0, cos(a)) + .006 * sin(a * 5 + k * 2))) for a in [2 * pi * j / 26 for j in range(26)]])
    rings(rows, lambda p: RUST.lerp(RUST_LIT, clamp(.35 + noise.noise(V((p.x * 16, p.y * 16, p.z * 36))))), chest, bevel=0, tone=(.66, 1.14), jitter=.02)
rows = []
for t in steps(0, 1, 6):
    c = V((-.13 - .05 * t, .165 + .055 * sin(t * 1.6), 1.745 - .33 * t))
    rows.append([(c + X * .052 * (.8 + .3 * t) * u + Y * .014 * (1 - u * u) - Z * .03 * abs(u) * (t == 1), V((u * .3 - .2, 1, .1)).normalized()) for u in (-1, -.4, .4, 1)])
sheet(rows, lambda p: RUST.lerp(RUST_LIT, clamp(.3 + noise.noise(p * 18))), chest, .008, False, tone=(.66, 1.14))
line_of([(c + n * .003 + Z * .03, n) for c, n in rows[-1]], .014, QUILT, chest)

# ---- shirt, apron ------------------------------------------------------------------------------------------------------------------------
def body_at(a, z, out=0.):
    c, n = coat_at(a, z, -.018 + out)
    return c, n
rings([[body_at(a, z)[0] for a in steps(0, 360, 28)[:-1]] for z in (1.06, 1.12, 1.22, 1.32, 1.44, 1.56, 1.66, 1.73, 1.77, 1.80)], cloth_(SHIRT, .3), trunk, bevel=0, tone=(.70, 1.08), jitter=.02)
def ahead(x, z, out=0.):
    a = 0.
    for _ in range(12):
        a = clamp(a + (x - body_at(a, z)[0].x) * 160, -88, 88)
    return body_at(a, z, out)
def apron_w(p):
    if p.z > 1.10:
        return trunk(p)
    k = clamp(.5 + p.x / .26)
    return mix({"Hip": .30, "Thigh_r": .70 * k, "Thigh_l": .70 * (1 - k)}, {"Hip": 1}, ramp(p.z, .86, 1.10))
rows = []
for z, w in ((1.640, .105), (1.56, .130), (1.44, .150), (1.32, .165), (1.22, .172), (1.12, .180), (1.00, .186), (.88, .190), (.76, .190), (.66, .180)):
    row = []
    for u in steps(-1, 1, 8):
        if z >= 1.12:
            c, n = ahead(u * w, z, .012)
        else:
            c, n = ahead(u * w, 1.12, .012)
            c = V((c.x, c.y + .020 * (1.12 - z) + .012 * sin(u * 7 + z * 5) * (1.12 - z) * 2, z + .03 * abs(u) ** 3 * (z < .7)))
            n = V((n.x * .5, 1, .05)).normalized()
        row.append((c, n))
    rows.append(row)
sheet(rows, lambda p: HIDE.lerp(HIDE_LIT, clamp(.35 + .9 * noise.noise(V((p.x * 9, 3, p.z * 7))))).lerp(HIDE_DEEP, clamp((.86 - p.z) / .3) * .6), apron_w, .010, False, tone=(.68, 1.14), jitter=.03)
for col in (0, -1):
    line_of([(r[col][0] + r[col][1] * .003, r[col][1]) for r in rows], .014, HIDE_DEEP, apron_w)
line_of([(c + n * .003 + Z * .012, n) for c, n in rows[-1]], .014, HIDE_DEEP, apron_w)
for q in (1, -1):
    c, n = ahead(q * .085, 1.625, .024)
    stud(c, n, .017, BRONZE_LIT, trunk)
tally("apron")

# ---- the coat: long, indigo, weathered, open in front -------------------------------------------------------------------------------------
def edge_of(z):
    knots = ((1.80, 40), (1.70, 42), (1.55, 44), (1.40, 46), (1.20, 50), (1.05, 58), (.80, 64), (.45, 66))
    for (z0, a0), (z1, a1) in zip(knots, knots[1:]):
        if z >= z1:
            return lerp(a0, a1, clamp((z0 - z) / (z0 - z1)))
    return 66
def folds(a, z):
    k = clamp((1.16 - z) / .50) ** .8
    return k * (.030 * sin(radians(a * 7 + 24 * sin(radians(a * 2)) + 30)) + .010 * sin(radians(a * 15 + 60)))
def hem_of(a):
    far = abs(a - 180)
    return .47 + .22 * max(0, 1 - far / 14) + .030 * sin(radians(a * 9)) + .06 * clamp((far - 70) / 40)
def on_coat(a, z, out=0.):
    c, n = coat_at(a, z)
    return c + n * (folds(a, z) + out), n
def blue(p):
    a = turned(p)
    k = folds(a, p.z) / .030
    c = BLUE.lerp(BLUE_LIT, clamp(k * .75)) if k > 0 else BLUE.lerp(BLUE_DEEP, clamp(-k * 1.25))
    c = c.lerp(BLUE_LIT, .40 * clamp((p.z - 1.45) / .25))
    c = c.lerp(BLUE_DEEP, .55 * clamp((.86 - p.z) / .35))
    # Bleached by the sun in patches, dusty at the hem.
    c = c.lerp(QUILT_DEEP, .45 * clamp((.60 - p.z) / .14 + .5 * noise.noise(p * 9)))
    return c * (1 + .22 * noise.noise(V((p.x * 9, p.y * 9, p.z * 3.5))))
heights = [1.785, 1.765, 1.73, 1.67, 1.59, 1.49, 1.39, 1.29, 1.21, 1.14, 1.05, .95, .84, .72, .60, None]
grid = []
for z in heights:
    row = []
    for u in steps(0, 1, 50):
        zz = z or .5
        for _ in range(3):
            e = edge_of(zz)
            a = lerp(e, 360 - e, u)
            low = hem_of(a)
            zz = low if z is None else z if z > .95 else lerp(.95, low, (.95 - z) / (.95 - .52))
        row.append(on_coat(a, zz))
    grid.append(row)
sheet(grid, blue, coat, .014, False, tone=(.70, 1.12), jitter=.015)
sheet([[(c - n * .0165, -n) for c, n in row] for row in grid[8:]], lambda p: RUST_DEEP.lerp(RUST, clamp(.4 + noise.noise(p * 7))), coat, .001, False, tone=(.74, 1.04), jitter=.02)
for col, way in ((0, 1), (-1, -1)):
    line_of([(r[col][0] + r[col][1] * .004 + (r[col + way][0] - r[col][0]).normalized() * .015, r[col][1]) for r in grid], .030, QUILT, coat)
line_of([(c + n * .005 + (grid[-2][j][0] - c).normalized() * .020, n) for j, (c, n) in enumerate(grid[-1])], .034, QUILT_DEEP, coat)
line_of([(c + n * .005 + (grid[-2][j][0] - c).normalized() * .052, n) for j, (c, n) in enumerate(grid[-1])], .008, QUILT, coat)
for a, z, w, h, tint in ((112, .80, 13, .13, BLUE_LIT), (236, .70, 12, .12, RUST), (206, .98, 9, .10, QUILT_DEEP)):
    # Patches, sewn on with coarse stitches.
    sheet([[on_coat(a + w * u, z + h * v * .5, .006) for u in (-1, -.3, .3, 1)] for v in (1, .33, -.33, -1)], cloth_(tint, .3, 20), coat, .003, False, tone=(.74, 1.1))
    for u, v in [(-1, t) for t in (-.6, 0, .6)] + [(1, t) for t in (-.6, 0, .6)] + [(t, -1) for t in (-.5, .1, .6)] + [(t, 1) for t in (-.5, .1, .6)]:
        c, n = on_coat(a + w * u, z + h * v * .5, .008)
        line_of([(c - X * .012 * (abs(v) < 1) - Z * .012 * (abs(v) == 1), n), (c + X * .012 * (abs(v) < 1) + Z * .012 * (abs(v) == 1), n)], .005, QUILT_LIT, coat)
# Turned-up collar.
rows = []
for t in steps(0, 1, 4):
    row = []
    for a in steps(52, 308, 20):
        r = radians(a)
        row.append((V((sin(r) * (.150 + .075 * t ** 1.4), .010 + cos(r) * (.135 + .050 * t ** 1.4), 1.755 + (.050 + .060 * (.5 - .5 * cos(r))) * t)), V((sin(r), cos(r), -.35)).normalized()))
    rows.append(row)
sheet(rows, blue, chest, .012, False, tone=(.72, 1.12))
line_of([(c + n * .003 - Z * .010, n) for c, n in rows[-1]], .018, QUILT, chest)
tally("coat")

# ---- belts, with the tools of its trade ---------------------------------------------------------------------------------------------------
def belt_at(a, z, out=0.):
    c, n = coat_at(a, 1.19)
    n = V((n.x, n.y, 0)).normalized()
    return V((c.x, c.y, z)) + n * (.016 + out), n
waist = lambda p: {"Hip": .5, "Torso": .5}
for z, high, tint, sag in ((1.175, .066, HIDE_DEEP, .0), (1.115, .050, HIDE, .022)):
    rings([[belt_at(a, z + t * high - sag * cos(radians(a - 70)), o)[0] for a in steps(0, 360, 30)[:-1]] for t, o in ((-.5, -.012), (-.42, .012), (.42, .012), (.5, -.012))], cloth_(tint, .3, 20), waist, bevel=0, tone=(.66, 1.16), jitter=.03)
c, n = belt_at(0, 1.175, .012)
rings([[c + n * o + X * cos(t) * r * 1.15 + Z * sin(t) * r * .86 for t in [2 * pi * k / 4 + pi / 4 for k in range(4)]] for o, r in ((-.006, .070), (.010, .074), (.018, .066))], aged(BRONZE_LIT, .5), waist, bevel=.004, **{k: v for k, v in metal.items() if k != "bevel"})
lathe(c + n * .016, n, ((0, .034), (.006, .030), (.010, .010)), RUST, waist, 10)
for a, l, tint in ((64, .19, IRON_), (82, .15, BRONZE), (292, .17, IRON_)):
    # Marlinspikes and shackles.
    c, n = belt_at(a, 1.10, .026)
    lathe(c + Z * .03, -Z + n * .12, ((0, .014), (.012, .021), (.05, .019), (.06, .012), (l, .003)), aged(tint, .4), hips, 8, **metal)
c, n = belt_at(268, 1.085, .034)
hull([c + X * x + Y * y + Z * z for x in (-.050, .034) for y in (-.075, .075) for z in (-.15, .045)] , lambda p: HIDE_LIT.lerp(HIDE, clamp(.5 + noise.noise(p * 16))), hips, bevel=.012, tone=(.66, 1.15))
hull([c + X * x + Y * y + Z * z for x, y, z in ((-.060, -.082, .055), (-.060, .082, .055), (.040, -.082, .055), (.040, .082, .055), (-.068, -.080, -.02), (-.068, .080, -.02), (-.058, 0, -.055), (.040, -.08, .02), (.040, .08, .02))], HIDE, hips, bevel=.006, tone=(.66, 1.15))
stud(c + V((-.066, 0, -.03)), -X, .015, BRONZE_LIT, hips)
tally("belts")

# ---- legs: narrow under all that, in heavy boots with iron toes ---------------------------------------------------------------------------
def one_leg(q):
    x, shin = q * LEG.x, only("Shin" + side(q))
    rows = [[V((q * (cx + sin(a) * rx * f), cy + cos(a) * ry * f, z)) for a, f in [(2 * pi * k / 16, 1 + .04 * cos(k * pi)) for k in range(16)]]
            for z, cx, cy, rx, ry in ((1.15, .076, -.002, .098, .120), (1.07, .104, -.004, .108, .126), (.96, .132, .000, .106, .118), (.84, .146, .004, .100, .108), (.74, .150, .008, .094, .102), (.65, .150, .012, .092, .098), (.57, .150, .004, .094, .098), (.50, .150, -.002, .098, .104), (.44, .150, -.004, .080, .084))]
    rings(rows, cloth_(TROUSER, .30, 9), leg_, bevel=0, tone=(.66, 1.16), jitter=.03)
    sheet([[(V((x + sin(a) * (.100 + .004), .012 + cos(a) * .110, z)), V((sin(a), cos(a), 0))) for a in steps(-.8, .8, 5)] for z in (.735, .69, .63, .575)], lambda p: HIDE_LIT.lerp(HIDE, clamp(.5 + noise.noise(p * 15))), leg_, .012, False, tone=(.66, 1.16))
    ring = lambda z, cy, rx, ry: [V((x + sin(a) * rx, cy + cos(a) * ry, z)) for a in [2 * pi * k / 16 for k in range(16)]]
    rings([ring(z, cy, rx, ry) for z, cy, rx, ry in ((.150, -.012, .066, .076), (.21, -.012, .067, .078), (.30, -.012, .078, .088), (.40, -.010, .088, .096), (.470, -.006, .094, .100))],
          lambda p: HIDE_DEEP.lerp(HIDE, clamp(.35 + noise.noise(V((p.x * 14, p.y * 14, p.z * 6))) + .5 * clamp((p.z - .3) / .2))), boot, bevel=0, tone=(.66, 1.18), jitter=.03)
    rings([ring(z, -.006, r, r + .006) for z, r in ((.452, .090), (.456, .110), (.496, .112), (.502, .092))], HIDE_LIT, shin, bevel=0, tone=(.66, 1.16))
    for z, r in ((.385, .092), (.300, .083)):
        rings([ring(z + dz, -.011, r + o, r + .008 + o) for dz, o in ((-.017, -.004), (-.013, .007), (.013, .008), (.017, -.004))], HIDE_LIT * .8, shin, bevel=0, tone=(.66, 1.16))
        stud(V((x + q * (r + .006), .03, z)), V((q, .3, 0)), .016, BRONZE_LIT, shin)
    sole = lambda pts: [V((x + sx * w, y, z)) for y, w, z in pts for sx in (-1, 1)]
    hull(sole(((-.112, .044, .034), (-.108, .050, .100), (-.072, .060, .180), (.050, .060, .180), (.095, .062, .135), (.180, .066, .100), (.222, .050, .074), (.236, .030, .050), (.180, .072, .036), (.06, .064, .036), (-.05, .054, .036))), lambda p: HIDE_DEEP.lerp(HIDE, clamp((p.z - .06) / .10) * .9), boot, bevel=.008, tone=(.68, 1.18))
    hull(sole(((-.120, .050, .0), (-.120, .050, .046), (-.03, .058, .046), (.06, .068, .034), (.180, .078, .034), (.226, .056, .038), (.250, .032, .042), (.250, .032, .018), (.212, .056, .002), (.180, .076, .0), (.06, .064, .0))), INK, boot, bevel=0, tone=(.8, 1.1))
    hull(sole(((.160, .074, .036), (.160, .070, .112), (.210, .056, .088), (.244, .034, .064), (.252, .034, .040))), worn(IRON_LIT), boot, bevel=.004, tone=(.60, 1.14), edge=.22)
sides(one_leg)
tally("legs")

# ---- arms: indigo sleeves rolled up over big forearms; on its right one a bronze guard ----------------------------------------------------
def one_arm(q):
    s, x, low = side(q), q * SHO.x, only("Lower" + side(q))
    ringed = lambda z, rx, ry=None, cy=0., cx=0.: [V((x + q * cx + sin(a) * rx, cy + cos(a) * (ry or rx), z)) for a in [2 * pi * k / 14 for k in range(14)]]
    rings([ringed(1.765, .055, .066, 0, -.060), ringed(1.745, .092, .104, 0, -.026), ringed(1.69, .112, .122), ringed(1.60, .110, .118), ringed(1.50, .100, .106), ringed(1.41, .096, .100, -.004), ringed(1.345, .096, .099, -.006), ringed(1.30, .094, .097, -.004)],
          lambda p: BLUE.lerp(BLUE_DEEP, clamp(.30 + .9 * sin(p.z * 50 + p.y * 16) * clamp((1.58 - p.z) / .2))).lerp(BLUE_LIT, clamp((p.z - 1.48) / .2) * .5), sleeve, bevel=0, tone=(.68, 1.14), jitter=.02)
    for k, (z, r) in enumerate(((1.300, .100), (1.262, .096))):
        rings([ringed(z + dz, r + o, r + .004 + o) for dz, o in ((-.026, -.012), (-.020, .006), (.0, .012), (.020, .006), (.026, -.012))], lambda p: (BLUE_LIT if k else QUILT) * (1 + .25 * noise.noise(p * 24)), low, bevel=0, tone=(.70, 1.12))
    rings([ringed(1.260, .074, .080, .004), ringed(1.205, .082, .088, .008), ringed(1.140, .076, .080, .006), ringed(1.070, .060, .064), ringed(1.020, .052, .056), ringed(.995, .050, .054)], lambda p: SKIN.lerp(SKIN_DEEP, clamp(.2 + noise.noise(p * 14))).lerp(SKIN_LIT, clamp((p.y + .02) / .09) * .5), forearm, bevel=0, tone=(.74, 1.10))
    if q > 0:
        # Bronze plates down the arm that throws, scored by the cable.
        for z0, z1, r0, r1 in ((1.255, 1.165, .102, .100), (1.180, 1.095, .098, .088), (1.110, 1.030, .086, .074)):
            rows = [[(V((x + sin(a) * r * (1 + .14 * max(0, cos(a - pi / 2)) ** 6), .004 + cos(a) * r, z)), V((sin(a), cos(a), 0))) for a in [2 * pi * k / 16 for k in range(16)]] for z, r in ((z0, r0 + .002), (lerp(z0, z1, .5), (r0 + r1) / 2 + .001), (z1, r1 + .004))]
            sheet(rows, aged(), forearm, .010, True, tone=(.62, 1.16))
            line_of([(c + n * .003 + Z * .008, n) for c, n in rows[-1] + rows[-1][:1]], .013, BRONZE_LIT, forearm)
        for a in (.9, 1.6, 2.2):
            line_of([(V((x + sin(a + t * .5) * .108, cos(a + t * .5) * .104, 1.20 - .05 * t)), V((sin(a), cos(a), 0))) for t in (0, .5, 1)], .006, BRONZE_DEEP, forearm)
    else:
        for z, r in ((1.165, .083), (1.125, .078), (1.085, .069), (1.045, .060)):
            rings([ringed(z + dz, r + o, r + .004 + o) for dz, o in ((-.022, -.004), (-.016, .008), (.016, .008), (.022, -.004))], lambda p, z=z: QUILT.lerp(QUILT_DEEP, clamp(.3 + noise.noise(p * 22))), forearm, bevel=0, tone=(.70, 1.10))
    hand, F, k = only("Hand" + s), m_(FIST, q), 1.18
    P = lambda a, b, c: F + V((q * a, b, c)) * k
    glove = lambda p: HIDE.lerp(HIDE_LIT, clamp(.4 + noise.noise(p * 34)))
    tube([P(.004, 0, .096), P(.010, 0, .074), P(.026, .000, .050)], (.050, .048, .047), glove, forearm, n=10, flat=.95, bevel=0, tone=(.70, 1.14))
    band(P(.006, 0, .086), Z, .042, .058, .012, aged(BRONZE_LIT, .4) if q > 0 else HIDE_DEEP, forearm, 12, bevel=.002, tone=(.66, 1.14))
    hull([P(a, b, c) for a, b, c in ((.018, -.036, .062), (.018, .036, .062), (.046, -.034, .056), (.046, .034, .056), (.064, -.046, .012), (.064, .046, .012), (.058, -.046, -.026), (.058, .046, -.024), (.034, -.046, -.026), (.034, .046, -.024), (.026, -.040, .030), (.026, .044, .030))], glove, hand, bevel=.007, tone=(.70, 1.16))
    hull([P(a, b, c) for a, b, c in ((.052, -.030, .046), (.052, .030, .046), (.068, -.042, .014), (.068, .042, .014), (.064, -.044, -.018), (.064, .044, -.018), (.074, 0, .012))], HIDE_DEEP, hand, bevel=.003, tone=(.66, 1.14), edge=.2)
    for b, r in ((.0355, .0140), (.0120, .0148), (-.0115, .0144), (-.0345, .0130)):
        K0, K1, K2, K3 = P(.046, b, -.014), P(.026, b, -.056), P(-.024, b * .97, -.052), P(-.044, b * .94, -.016)
        r *= k
        tube([K0, P(.044, b, -.040), K1], (r * 1.08, r * 1.10, r), glove, only("Fingers" + s), n=7, bevel=0, tone=(.70, 1.16))
        tube([K1, P(.002, b, -.062), K2, K3, K3 + V((q * .006, 0, .014))], (r, r, r * .98, r * .90, r * .45), glove, only("Tips" + s), n=7, bevel=0, tone=(.70, 1.16))
    tube([P(.034, .030, .040), P(.006, .054, .038), P(-.026, .050, .022), P(-.044, .036, .002), P(-.046, .026, -.012)], (.0205, .0195, .0178, .0160, .009), glove, only("Thumb" + s), n=8, bevel=0, tone=(.70, 1.16))
sides(one_arm)
tally("arms")

# ---- shoulders: thick quilted pads the cable has worn, with a bronze guide on its right --------------------------------------------------
def one_pad(q):
    C = V((q * .300, -.006, 1.690))
    def on(u, v, out=0.):
        th, ph = radians(lerp(-52, 104, v)), radians(u * 74)
        d = V((q * sin(th), -sin(ph) * cos(th * .35), cos(th) * cos(ph * .55))).normalized()
        return C + V((d.x * .190, d.y * .196, d.z * .150)) + d * out, d
    cells = lambda u, v: abs(sin(u * pi * 3.0)) ** .5 * abs(sin(v * pi * 3.0)) ** .5
    sheet([[on(u, v, .006 + .030 * cells(u, v)) for u in steps(-1, 1, 24)] for v in steps(0, 1, 18)], lambda p: QUILT, pad, .012, False, tone=(.70, 1.08), jitter=.02,
          ao=lambda p: .62 + .38 * clamp(((V(((p.x - C.x) / .190, (p.y - C.y) / .196, (p.z - C.z) / .150)).length - 1.) * .19 - .006) / .018))
    for v in (1 / 3, 2 / 3):
        line_of([on(u, v, .010) for u in steps(-1, 1, 18)], .006, QUILT_DEEP * .7, pad)
    line_of([on(u, 1., .010) for u in steps(-1, 1, 18)], .034, HIDE, pad)
    line_of([on(u, .02, .012) for u in steps(-1, 1, 18)], .034, HIDE, pad)
    for u in (-.66, 0, .66):
        c, n = on(u, 1., .014)
        stud(c, n, .015, BRONZE_LIT, pad)
    # The strap that carries the wheel: over the shoulder and under the arm.
    line = [body_at(a, z, .040) for a, z in ((q * 158, 1.60), (q * 150, 1.72), (q * 60, 1.745), (q * 40, 1.68), (q * 38, 1.56), (q * 52, 1.42), (q * 84, 1.34), (q * 130, 1.36))]
    pts = spline([c for c, _ in line], 4)
    line_of([(p, (p - V((0, 0, p.z + (-.2 if p.z > 1.70 else 0)))).normalized()) for p in pts], .058, HIDE_DEEP, chest)
    c, n = body_at(q * 37, 1.585, .046)
    rings([[c + n * o + X * cos(t) * r + Z * sin(t) * r * .8 for t in [2 * pi * k / 4 + pi / 4 for k in range(4)]] for o, r in ((-.004, .056), (.010, .058), (.015, .048))], aged(BRONZE_LIT, .5), chest, bevel=.003, **{k: v for k, v in metal.items() if k != "bevel"})
sides(one_pad)
tally("shoulders")

# ---- the wheel ----------------------------------------------------------------------------------------------------------------------------
AXLE = V((0, -cos(LEANS), sin(LEANS)))                                # out of its back, a little up
UPRIGHT = V((0, sin(LEANS), cos(LEANS)))
RIM = .430
def wheel_at(a, r, h=0.):
    """A place on the wheel: how far round (0 on top, 90 to its right), how far out, how far behind its middle."""
    return HUB + (UPRIGHT * cos(a) + X * sin(a)) * r + AXLE * h
turns = [2 * pi * k / 40 for k in range(40)]
rings([[wheel_at(a, r, h) for a in turns] for r, h in ((RIM - .085, -.030), (RIM - .040, -.058), (RIM + .024, -.070), (RIM + .030, -.052), (RIM - .034, -.022), (RIM - .034, .022), (RIM + .030, .052), (RIM + .024, .070), (RIM - .040, .058), (RIM - .085, .030))],
      aged(), wheel, closed=True, bevel=0, tone=(.60, 1.18), jitter=.03)
for h, n in ((.0715, AXLE), (-.0715, -AXLE)):
    # The rubbed edge shines, and marks cut into it show how it turns.
    line_of([(wheel_at(a, RIM + .012, h), n) for a in turns + turns[:1]], .020, BRONZE_LIT, wheel)
    for k in range(20):
        a = 2 * pi * k / 20
        line_of([(wheel_at(a, r, (.0640 if r > .40 else .0600) * (1 if h > 0 else -1) + (.004 if h > 0 else -.004)), n) for r in (RIM - .052, RIM - .012)], .020 if k % 5 == 0 else .010, BRONZE_DEEP, wheel)
for k in range(6):
    # Six arched spokes with a waist.
    a = 2 * pi * k / 6 + .2
    s_ = (UPRIGHT * -sin(a) + X * cos(a))
    rows = []
    for r, w, h in ((.085, .052, .040), (.150, .036, .030), (.240, .032, .026), (.320, .044, .028), (RIM - .055, .078, .030)):
        c = wheel_at(a, r)
        rows.append([c + s_ * w * x + AXLE * h * y for x, y in ((-1, -.5), (-.4, -1), (.4, -1), (1, -.5), (1, .5), (.4, 1), (-.4, 1), (-1, .5))])
    rings(rows, aged(BRONZE, 1.2), wheel, bevel=0, tone=(.62, 1.16), jitter=.03)
lathe(HUB - AXLE * .085, AXLE, ((0, .070), (.012, .098), (.060, .110), (.110, .110), (.158, .098), (.170, .078)), aged(BRONZE_LIT, .7), wheel, 18, **metal)
for k in range(6):
    stud(wheel_at(2 * pi * k / 6 + .72, .088, .082), AXLE, .014, BRONZE_LIT, wheel)
# What carries it: a bracket of iron on its back that does not turn.
for q in (1, -1):
    tube([V((q * .13, -.200, 1.56)), V((q * .10, -.260, 1.64)), HUB - AXLE * .115 + X * q * .035], (.030, .028, .034), worn(IRON_), chest, n=7, bevel=0, tone=(.62, 1.16))
    tube([V((q * .16, -.190, 1.74)), V((q * .11, -.255, 1.765)), HUB - AXLE * .115 + X * q * .035], (.028, .026, .034), worn(IRON_), chest, n=7, bevel=0, tone=(.62, 1.16))
lathe(HUB - AXLE * .135, AXLE, ((0, .040), (.008, .060), (.040, .060), (.050, .040)), worn(IRON_), chest, 12, **metal)
rings([[V((x * k, -.222 - .012 * abs(x) + o, 1.40 + z * k)) for x, z in ((-.17, .0), (-.13, -.06), (.13, -.06), (.17, 0), (.15, .36), (-.15, .36))] for o, k in ((.020, .98), (-.014, 1.), (-.026, .94))], lambda p: HIDE.lerp(HIDE_DEEP, clamp(.5 + noise.noise(p * 12))), chest, bevel=.006, tone=(.68, 1.14))
# The heart of it, where a blow goes home: a glass-green light in the hub, seen from behind and past the head.
lit("hub")
lathe(HUB + AXLE * .080, AXLE, ((0, .062), (.014, .056), (.024, .034), (.027, .008)), GLOW, wheel, 14, into=part("CW_Hub"), mat="glow", tone=(1, 1), jitter=0, edge=0)
c, n = ahead(0, 1.500, .034)
n = (n + Z * .2).normalized()
lathe(c - n * .024, n, ((0, .062), (.010, .076), (.022, .076), (.027, .062)), aged(BRONZE_LIT, .5), chest, 16, **metal)
lathe(c - n * .002, n, ((0, .056), (.012, .048), (.020, .026), (.022, .006)), GLOW, chest, 14, into=part("CW_Hub"), mat="glow", tone=(1, 1), jitter=0, edge=0)
for k in range(8):
    stud(c + (X * cos(k * pi / 4) + n.cross(X) * sin(k * pi / 4)) * .069 + n * .001, n, .008, BRONZE_LIT, chest)
tally("wheel")

# ---- the cable: thick on the wheel and round the body while it is wound in ---------------------------------------------------------------
def rope_on(points, r, weight, into, n=8, closed=False):
    """A cable of twisted strands along a line: every other strand is dark, and they wind round it."""
    path = [V(p) for p in points]
    loops, shades = [], {}
    key = lambda p: (round(p.x, 4), round(p.y, 4), round(p.z, 4))
    for i, p in enumerate(path):
        d = (path[(i + 1) % len(path)] - path[i - 1]).normalized() if closed or 0 < i < len(path) - 1 else (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        u = d.cross(Z if abs(d.z) < .9 else Y).normalized()
        w = d.cross(u)
        row = []
        for k in range(n):
            deep = (k + i) % 4 == 0
            q = p + (u * cos(2 * pi * k / n) + w * sin(2 * pi * k / n)) * r * (.80 if deep else 1.06)
            shades[key(q)] = CABLE * .34 if deep else CABLE_LIT if (k + i) % 4 == 2 else CABLE * 1.15
            row.append(q)
        loops.append(row)
    rings(loops, lambda p: shades.get(key(p), CABLE), weight, into=into, closed=closed, bevel=0, tone=(.60, 1.16), jitter=.03, edge=0)
coil = part("CW_Coil")
for r, hs in ((RIM + .006, (-.030, .030)), (RIM + .046, (-.036, .024)), (RIM + .084, (-.004,))):
    for h in hs:
        rope_on([wheel_at(a, r + .004 * sin(a * 5 + h * 90), h) for a in [2 * pi * k / 56 for k in range(56)]], .0290, wheel, coil, closed=True)
for k in range(3):
    # Three turns across its breast, from the right shoulder to the left hip.
    pts = []
    for t in [2 * pi * j / 44 for j in range(44)]:
        a = math.degrees(t)
        z = 1.475 + .058 * k + .205 * sin(t) * 1.
        c, n = coat_at(a, z)
        pts.append(c + n * (.048 + .006 * (k % 2)))
    rope_on(pts, .0290, chest, coil, closed=True)
tally("coil")

# ---- the bridge pin, along -Z from its eye at the origin of its own bone ------------------------------------------------------------------
pin_parts = []
def pin_at(x, y, z):
    return V((x, y, z))
PIN_LONG = .98
def shape_pin(into, weight):
    lathe(V((0, 0, -.10)), -Z, ((0, .060), (.020, .092), (.075, .100), (.110, .098), (.130, .076)), aged(BRONZE_LIT, .6), weight, 10, into=into, **metal)   # its striking head
    band(V((0, 0, -.045)), Y, .036, .072, .030, aged(BRONZE, .8), weight, 14, bevel=.005, into=into, tone=(.60, 1.18))                                          # the eye the cable runs through
    rows = []
    for z, w, d in ((-.215, .062, .062), (-.30, .078, .058), (-.52, .070, .050), (-.74, .050, .036), (-.90, .024, .018), (-PIN_LONG, .004, .004)):
        rows.append([V((x * w, y * d, z)) for x, y in ((-1, 0), (-.55, -.9), (.55, -.9), (1, 0), (.55, .9), (-.55, .9))])
    rings(rows, lambda p: IRON_LIT.lerp(CABLE_LIT, clamp((-p.z - .55) / .35)).lerp(IRON_, clamp(noise.noise(p * 13) * 1.6)), weight, into=into, bevel=.004, tone=(.58, 1.18), edge=.24)
    for z, w in ((-.300, .084), (-.420, .080), (-.540, .074), (-.650, .064)):
        # Notches: how deep it has gone in can be counted.
        rings([[V((x * (w + o), y * (w * .74 + o), z + dz)) for x, y in ((-1, 0), (-.55, -.9), (.55, -.9), (1, 0), (.55, .9), (-.55, .9))] for dz, o in ((-.012, -.004), (-.008, .008), (.008, .008), (.012, -.004))], aged(BRONZE_LIT, .3), weight, into=into, bevel=0, tone=(.62, 1.16))
