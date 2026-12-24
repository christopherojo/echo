"""One Hound's body. Run by build.py, which has set DAWN and the palette; not a script of its own. hair.py comes after it.

After docs/gameplay/menus/19-hounds.png: a long-haired sighthound over the network's own body. Between its hair lie plates of
porcelain (dark stone on Dusk) at brow, shoulder, hip and shins; the ribs with the light stay open.
"""
P_, LITE, OLD, SEAM, HOOP, HOOP_LIT, HOOP_DARK, SINEW, DARK, NOSE, FUR, FUR_DEEP, FUR_LIT, RIM, CLAW = (lin(PALETTE[k]) for k in ("plate", "lite", "old", "seam", "hoop", "hoop_lit", "hoop_dark", "sinew", "dark", "nose", "fur", "fur_deep", "fur_lit", "rim", "claw"))
glaze = lambda p: P_.lerp(OLD, .30 * ramp(noise.noise(V(p) * 3.4), .05, .6)).lerp(LITE, .35 * ramp(-noise.noise(V(p) * 2.6 + V((7, 0, 0))), .1, .6)) * (1 + .03 * noise.noise(V(p) * 21))
fur = lambda p: FUR.lerp(FUR_DEEP, .55 * ramp(noise.noise(V((p.x * 7, p.y * 4, p.z * 7))), -.1, .6))
bark = lambda p: SINEW * (1 + .7 * noise.noise(V((p.x * 20, p.y * 9, p.z * 14))))
hoop = lambda p: HOOP * (1 + .28 * noise.noise(V(p) * 16))
shine = dict(bevel=0, tone=(.62, 1.18), jitter=.03)
coat = dict(bevel=0, tone=(.74, 1.05), jitter=.006)
FIRE = dict(mat="glow", bevel=0, tone=(1, 1), jitter=0, into=HEART)
HAIR.update(base=fur, rim=RIM, lit=FUR_LIT, glow=.90 if DAWN else .45, burns=not DAWN)
trunk = lambda p: mix(mix({"rump": 1}, {"body": 1}, ramp(p.y, -.50, -.34)), {"chest": 1}, ramp(p.y, -.26, -.08))
chest, rump, brow = only("chest"), only("rump"), only("head")

# ---- the trunk: sinew where the light is, a coat before and behind it -----------------------------------------------------------
def slim(y):
    return .90 - .54 * soft(ramp(y, -.36, -.17)) * (1 - soft(ramp(y, .12, .27)))
rings([[hide(th, y, 0, slim(y))[0] for th in range(0, 360, 30)] for y in steps(-.34, .30, 8)], DARK, trunk, bevel=0, tone=(.75, 1.1))
for i in range(13):
    th0, way, fat = i * 360 / 13, random.uniform(26, 50) * (1 if i % 2 else -.6), random.uniform(.017, .024)
    ys = steps(-.34, .30, 7)
    tube([hide(th0 + way * y * 1.4, y, .004 if i % 3 else -.006, slim(y))[0] for y in ys], [fat * (.55 + .45 * slim(y) / .9) for y in ys], bark, trunk, n=4, rough=.05, bevel=0, tone=(.55, 1.18))
skin = lambda p: fur(p) * lerp(.80, 1., ramp(p.z, .95, 1.25))
rings([[hide(th, y, .012, k)[0] for th in range(0, 360, 20)] for y, k in ((.212, .70), (.222, 1.), (.30, 1.), (.40, 1.), (.50, 1.), (.60, 1.02), (.665, 1.05), (.700, .9))], skin, chest, **coat)
rings([[hide(th, y, .012, k)[0] for th in range(0, 360, 20)] for y, k in ((-.805, .9), (-.77, 1.05), (-.68, 1.), (-.57, 1.), (-.46, 1.), (-.36, 1.), (-.268, 1.), (-.258, .7))], skin, trunk, **coat)

mark("trunk")
# ---- the light ------------------------------------------------------------------------------------------------------------------
heart = only("heart")
disc = lambda s, q, a, x: CORE + V((s * x, cos(a) * q, sin(a) * q * 1.02))
lathe(CORE, X, ((-.148, .050), (-.126, .084), (.126, .084), (.148, .050)), GLOW, heart, 10, **FIRE)
for s in (1, -1):
    if DAWN:
        # A pear blossom, wide open: five round petals.
        for k in range(5):
            a = pi / 2 + 2 * pi * k / 5
            hull([disc(s, q, a + w, x) for q, w, x in ((.070, -.40, .122), (.070, .40, .122), (.145, -.47, .106), (.145, .47, .106), (.204, -.38, .076), (.204, .38, .076), (.236, -.17, .052), (.236, .17, .052), (.140, 0, .134), (.10, -.3, .02), (.10, .3, .02), (.215, 0, .030))], GLOW, heart, **FIRE)
            tube([disc(s, q, a + pi / 5, x) for q, x in ((.070, .142), (.130, .120), (.200, .066))], (.004, .0065, .003), HOOP_LIT, heart, n=4, **shine)
        lathe(CORE + X * s * .128, X * s, ((0, .062), (.020, .060), (.030, .046), (.022, .034)), hoop, heart, 10, **shine)
        lathe(CORE + X * s * .140, X * s, ((0, .036), (.014, .030), (.022, .012)), GLOW, heart, 8, **FIRE)
    else:
        # The evening's star: eight points, long and short.
        for k in range(8):
            a, long = pi / 2 + 2 * pi * k / 8, .256 if k % 2 == 0 else .222
            hull([disc(s, .085, a - .46, .112), disc(s, .085, a + .46, .112), disc(s, .085, a, .138), disc(s, long * .68, a - .30, .086), disc(s, long * .68, a + .30, .086), disc(s, long, a, .046), disc(s, .09, a, .03)], GLOW, heart, **FIRE)
        lathe(CORE + X * s * .126, X * s, ((0, .070), (.018, .066), (.026, .050), (.016, .042)), hoop, heart, 8, **shine)
        lathe(CORE + X * s * .138, X * s, ((0, .044), (.016, .034), (.024, .010)), GLOW, heart, 8, spin=.39, **FIRE)
    # Light that runs off along the sinew, forward and back.
    for th, y1 in ((52, .185), (84, .200), (118, .190), (58, -.225), (92, -.245), (126, -.220)):
        ys = steps(CORE.y + (.12 if y1 > 0 else -.12), y1, 3)
        tube([hide(s * (th + 9 * sin(k * 1.7)), y, .016, slim(y))[0] for k, y in enumerate(ys)], (.012, .012, .007, .0015), GLOW, chest, n=4, **FIRE)
    # The wheel it sits in.
    teeth, r, x = 12, .238, .046
    loop = lambda q, h, e: [CORE + V((s * (x + h), cos(2 * pi * k / (teeth * 4)) * (q + (r * .09 if e and k % 4 < 2 else 0)), sin(2 * pi * k / (teeth * 4)) * (q + (r * .09 if e and k % 4 < 2 else 0)))) for k in range(teeth * 4)]
    rings([loop(r - .020, 0, 0), loop(r, 0, 1), loop(r, .014, 1), loop(r - .020, .014, 0)], hoop, chest, closed=True, smooth=False, **shine)

mark("light")
# ---- the ribs: hoops like a barrel's, wide enough apart to put a sword through --------------------------------------------------------------
def rib(y0, half, tint, out, thick, lean=.035, rivets=()):
    way = lambda th, dy, o: hide(th, y0 + lean * cos(radians(th)) + dy, o)[0]
    ths = range(0, 360, 20)
    rings([[way(th, dy, o) for th in ths] for dy, o in ((-half, out - thick), (-half * .92, out), (half * .92, out), (half, out - thick))], tint, chest, closed=True, **shine)
    for th in rivets:
        for s in (-1, 1):
            p, n_ = hide(s * th, y0 + lean * cos(radians(th)), out - .002)
            stud(p, n_, half * .42, HOOP_LIT, chest, high=.5)
for y0 in (.120, .035, -.050, -.135):
    rib(y0, .0125, hoop, .012, .013, rivets=(60,))
for y0, half in ((.205, .026), (-.222, .025)):
    rib(y0, half, glaze, .020, .020)
    rib(y0 + (half if y0 < 0 else -half), .0045, SEAM, .022, .010)
# The bar that the hoops stand on.
tube([hide(180, y, .016)[0] for y in steps(-.26, .24, 6)], [.020, .024, .026, .027, .027, .026, .022], hoop, chest, n=8, flat=.8, **shine)

mark("ribs")
# ---- plates at shoulder and hip, and the coat round them ---------------------------------------------------------------------------
for q, s in SIDES:
    blade, arm, thigh = only("blade_" + q), only("arm_" + q), only("thigh_" + q)
    # The shoulder: a shell like an egg that swings with the leg.
    face_ = bowl((s * .218, .385, 1.262), (s, .12, .14), (0, -.52, .85), .17, .46)
    on = shell(face_, (0, 0), [(-.01, .215), (.062, .188), (.108, .080), (.122, -.055), (.088, -.180), (.012, -.215), (-.066, -.160), (-.104, -.02), (-.086, .122)], glaze, blade, lift=.0, dome=.034, thick=.024, n=20, levels=(.45, .84))
    seam(on, [(u * .915, v * .915) for u, v in on.line + on.line[:1]], .0046, SEAM, blade)
    crack(on, (.08, .11), 238, 6, .056, .0066, SEAM, blade, 1)
    ring = lambda c, a, b, d: [c + X * cos(2 * pi * k / 9) * a + d.cross(X).normalized() * sin(2 * pi * k / 9) * b for k in range(9)]
    c0, c1 = at_(FORE, "arm", s), at_(FORE, "fore", s)
    way = (c1 - c0).normalized()
    rings([ring(c0.lerp(c1, t), a, b, way) for t, a, b in ((-.45, .030, .070), (-.15, .058, .110), (.25, .062, .105), (.62, .054, .080), (.92, .046, .056), (1.10, .030, .034))], fur, arm, **coat)
    # The hip: the largest shell, in two pieces that a crack parted and metal joined.
    c0, c1 = at_(HIND, "thigh", s), at_(HIND, "shank", s)
    way = (c1 - c0).normalized()
    rings([ring(c0.lerp(c1, t) + X * s * x, a, b, way) for t, a, b, x in ((-.30, .036, .070, 0), (0, .072, .138, .010), (.35, .072, .140, .008), (.68, .062, .108, 0), (.95, .050, .066, 0), (1.10, .032, .036, 0))], fur, thigh, **coat)
    face_ = bowl((s * .222, -.478, 1.100), (s, -.06, .10), c0 - c1, .22, .95)
    on = shell(face_, (0, -.01), [(-.03, .240), (.070, .212), (.136, .105), (.144, -.030), (.100, -.150), (.040, -.235), (-.022, -.240), (-.085, -.165), (-.148, -.050), (-.155, .095), (-.110, .198)], glaze, thigh, lift=.0, dome=.050, thick=.028, n=22, levels=(.42, .82))
    seam(on, [(u * .93, -.01 + (v + .01) * .93) for u, v in on.line + on.line[:1]], .0052, SEAM, thigh)
    seam(on, [(-.142, -.028), (-.095, -.030), (-.052, -.074), (-.018, -.060), (.022, -.104), (.060, -.092), (.110, -.118)], .0090, SEAM, thigh)
    crack(on, (.040, .06), 74, 4, .045, .0056, SEAM, thigh, 1)

mark("plates")
# ---- neck -------------------------------------------------------------------------------------------------------------------------
spine = curve([(0, .38, 1.315), (0, .53, 1.405), (0, .69, 1.525), (0, .83, 1.635), (0, .930, 1.700)], 5)
LONG = sum((b - a).length for a, b in zip(spine, spine[1:]))
reach = lambda t: lerp(.150, .080, soft(clamp(t * 1.05)) * .55 + .45 * t) + .030 * max(0, 1 - t / .30) ** 1.5
throat = lambda p: (lambda t: mix(mix(mix({"chest": 1}, {"neck_1": 1}, ramp(t, .12, .32)), {"neck_2": 1}, ramp(t, .50, .70)), {"head": 1}, ramp(t, .90, 1.0)))(clamp((p - spine[0]).dot((SKULL - spine[0]).normalized()) / (SKULL - spine[0]).length))
def on_neck(a, t, out=0.):
    """a: degrees from its nape, down its right side; t: from the chest (0) to the skull (1)."""
    g = clamp(t) * (len(spine) - 1)
    i = min(int(g), len(spine) - 2)
    c, d = spine[i].lerp(spine[i + 1], g - i), (spine[min(i + 2, len(spine) - 1)] - spine[max(0, i - 1)]).normalized()
    up = (Z - d * d.z).normalized()
    r, n_ = reach(t), (up * cos(radians(a)) + X * sin(radians(a)) * .86).normalized()
    return c + d * (t - clamp(t)) * LONG + (up * cos(radians(a)) * 1.08 + X * sin(radians(a)) * .84) * r + n_ * out, n_
tuck = lambda a, t: -.075 * max(0, -cos(radians(a))) * (1 - soft(ramp(t, .04, .34)))      # its root lies behind the breast
rings([[on_neck(a, t, tuck(a, t))[0] for a in range(0, 360, 24)] for t in steps(0, 1, 8)], fur, throat, **coat)

mark("neck")
# ---- head ------------------------------------------------------------------------------------------------------------------------------------
SKULL_ = spline(((-.105, .030, .040, -.030), (-.082, .060, .070, -.052), (-.028, .090, .106, -.076), (.036, .099, .118, -.090), (.088, .090, .108, -.090), (.128, .074, .080, -.084), (.170, .059, .053, -.077), (.230, .051, .040, -.070), (.300, .049, .035, -.067), (.346, .044, .030, -.060), (.372, .028, .016, -.044)))
def on_skull(a, d, out=0.):
    """a: degrees from the top of its head, down its right side; d: along the muzzle."""
    def at(a, d):
        w, top, low = SKULL_(d)
        c, s = cos(radians(a)), sin(radians(a))
        return on_head(w * math.copysign(abs(s) ** .88, s), d, (top + low) / 2 + (top - low) / 2 * math.copysign(abs(c) ** (.92 if c > 0 else .72), c))
    p = at(a, d)
    n_ = (at(a + 3, d) - at(a - 3, d)).cross(at(a, d + .008) - at(a, d - .008)).normalized()
    w, top, low = SKULL_(d)
    n_ = -n_ if n_.dot(p - on_head(0, d, (top + low) / 2)) < 0 else n_
    return p + n_ * out, n_
MOUTH, IVORY = lin("6d3240"), lin("f4ecdc")
def face_tint(p):
    q = p - SKULL
    d, h = q.dot(F), q.dot(U)
    return MOUTH * .8 if h < SKULL_(d)[2] + .002 and .06 < d < .36 else fur(p).lerp(FUR_LIT, .35 * ramp(h, -.02, .06)) * (.88 if h < -.035 else 1)
rings([[on_skull(a, d)[0] for a in range(0, 360, 20)] for d in (-.105, -.085, -.040, .020, .066, .098, .128, .160, .205, .260, .320, .356, .374)], face_tint, brow, bevel=0, tone=(.80, 1.05), jitter=.006)
# The brow's plate, from between the eyes to the nape.
half = [(0, .160), (13, .138), (24, .092), (40, .058), (50, .010), (46, -.050), (24, -.088)]
on = shell(on_skull, (0, .02), half + [(0, -.100)] + [(-u, v) for u, v in half[:0:-1]], glaze, brow, lift=.006, dome=.007, thick=.012, n=22, aspect=.0014, levels=(.45, .85), deep=.030)
seam(on, [(u * .95, .02 + (v - .02) * .95) for u, v in on.line + on.line[:1]], .0030, SEAM, brow)
crack(on, (6, .10), 262, 5, .034, .0044, SEAM, brow, 1)
for q, s in SIDES:
    # The eye. Dawn's is calm under a heavy lid; Dusk's burns and slants down to the nose.
    c, n_ = on_skull(s * 64, .100)
    n_ = (n_ + F * .22).normalized()
    a = F * .95 - U * (.06 if DAWN else .34)
    a = (a - n_ * a.dot(n_)).normalized()
    b = n_.cross(a)
    b = -b if b.dot(U) < 0 else b
    almond = lambda k, long, high, flat=1.: c + a * (cos(k) * long) + b * sin(k) * abs(sin(k)) ** .25 * high * (flat if sin(k) > 0 else 1.)
    ks = [2 * pi * j / 14 for j in range(14)]
    hull([almond(k, .040 if DAWN else .046, .019, .85) + n_ * h for k in ks for h in (-.022, .0020)], DARK * .8, brow, bevel=0)
    hull([almond(k, .031 if DAWN else .037, .0145 if DAWN else .0130, .66 if DAWN else .50) + n_ * h for k in ks for h in (-.010, .0058)], GLOW, brow, bevel=0, mat="glow", tone=(1, 1), jitter=0)
    if DAWN:
        hull([c + n_ * h + a * cos(k) * .0062 + b * (sin(k) * .0090 - .001) for k in ks[::2] for h in (.002, .0072)], DARK * .6, brow, bevel=0)
    # The lid that runs over it, and the ridge of the brow.
    tube([almond(k, .044 if DAWN else .050, .021, .80) + n_ * .003 for k in steps(-.05 * pi, 1.05 * pi, 6)], [r * (.72 if DAWN else 1) for r in (.002, .0055, .0070, .0072, .0066, .0050, .002)], DARK, brow, n=4, bevel=0, tone=(.8, 1.1))
    if not DAWN:
        hull([c + n_ * h + a * x + b * y for x, y, h in ((.058, -.006, .006), (.054, .016, .002), (.014, .010, .020), (.006, .042, .004), (-.034, .024, .011), (-.046, .040, .000), (-.056, .020, .002), (.0, .012, .008))], fur, brow, bevel=0, tone=(.80, 1.05))
hull([on_head(sx * w, d, h) for w, d, h in ((.024, .350, .032), (.037, .364, .012), (.030, .394, .017), (.032, .388, -.008), (.016, .404, .005), (.018, .380, -.028), (.012, .347, .038)) for sx in (-1, 1)], NOSE, brow, bevel=.005, tone=(.7, 1.45))
JAW_ = spline(((-.020, .040, -.060, -.086), (.040, .056, -.064, -.108), (.100, .050, -.068, -.110), (.180, .042, -.066, -.103), (.260, .039, -.060, -.099), (.320, .035, -.056, -.090), (.348, .018, -.056, -.074)))
drop = turn(JAW, 0 if DAWN else -11, "X")      # Dusk shows its teeth: its jaw hangs lower
def on_jaw(a, d):
    w, top, low = JAW_(d)
    return drop @ on_head(w * cos(a), d, (top + low) / 2 + (top - low) / 2 * sin(a))
def jaw_tint(p):
    q = drop.inverted() @ p - SKULL
    return MOUTH if q.dot(U) > JAW_(q.dot(F))[1] - .002 else fur(p) * .90
rings([[on_jaw(2 * pi * k / 11, d) for k in range(11)] for d in steps(-.02, .346, 7)], jaw_tint, only("jaw"), bevel=0, tone=(.80, 1.04), jitter=.006)
for s in (-1, 1):
    side_ = lambda d, k, h: on_head(s * SKULL_(d)[0] * k, d, SKULL_(d)[2] + h)
    if DAWN:
        tube([side_(d, .985, .003) for d in (.135, .190, .270, .345)], (.0003, .0008, .0008, .0003), DARK, brow, n=3, bevel=0, tone=(.8, 1))
        above, below, big = ((.318, .014), (.280, .009)), ((.300, .012),), .8
    else:
        # The lip is drawn up over the gums.
        tube([side_(d, 1., h) for d, h in ((.130, .002), (.200, .014), (.270, .016), (.325, .012), (.352, .002))], (.002, .008, .0085, .008, .002), MOUTH * 1.2, brow, n=4, bevel=0, tone=(.8, 1))
        tube([side_(d, 1.03, h) for d, h in ((.110, .006), (.200, .025), (.270, .028), (.325, .023), (.356, .008))], (.002, .0045, .005, .0045, .002), DARK, brow, n=3, bevel=0, tone=(.8, 1))
        above, below, big = ((.318, .042), (.286, .021), (.258, .021), (.230, .019), (.202, .017)), ((.302, .036), (.268, .016), (.238, .015), (.210, .013)), 1.35
    for d, long in above:
        leaf(side_(d, .40 if DAWN else .74, .010), side_(d - .004, .40 if DAWN else .70, .004 - long), X * s, .012 * big, IVORY, brow, thick=.006, tone=(.9, 1.05))
    for d, long in below:
        w, top, _ = JAW_(d)
        leaf(drop @ on_head(s * w * (.36 if DAWN else .66), d, top - .010), drop @ on_head(s * w * (.36 if DAWN else .70), d + .004, top + long), X * s, .012 * big, IVORY, only("jaw"), thick=.006, tone=(.9, 1.05))

mark("head")
# ---- the red collar, its buckle, the golden pear and the torn end that streams from it ------------------------------------------------
g = .36 * (len(spine) - 1)
c, d = spine[int(g)].lerp(spine[int(g) + 1], g - int(g)), (spine[int(g) + 2] - spine[int(g) - 1]).normalized()
d = (d + V((0, .28, -.10))).normalized()
up = (Z - d * d.z).normalized()
r0 = reach(.36)
hoop_at = lambda a, out, along_=0.: c + d * along_ + (up * cos(a) * 1.10 + X * sin(a) * .90) * (r0 + out)
neck_1, tag = only("neck_1"), only("tag")
worn_ = lambda p: STRAP * (1 + .40 * noise.noise(V(p) * 26))
rings([[hoop_at(2 * pi * k / 22, out, w) for k in range(22)] for out, w in ((.012, -.056), (.032, -.052), (.034, .052), (.012, .056))], worn_, neck_1, closed=True, bevel=0, tone=(.70, 1.12), jitter=.012)
for k in range(12):
    a = pi + (1 if k % 2 else -1) * (.62 + .36 * (k // 2))
    stud(hoop_at(a, .032, .020 * (1 - 2 * (k // 2 % 2))), up * cos(a) + X * sin(a), .0105, STRAP * .35, neck_1, high=.2)
# A square brass frame with its tongue, lying on the strap.
o = (up * cos(pi) + X * sin(pi)).normalized()
t = d.cross(o).normalized()
at = hoop_at(pi, .040)
bent = lambda x: at + t * x - o * (r0 * (1 - math.sqrt(max(0, 1 - (x / (r0 + .05)) ** 2))))
frame_ = [bent(x * .072) + d * y * .074 for x, y in ((-1, -.84), (-.84, -1), (.84, -1), (1, -.84), (1, .84), (.84, 1), (-.84, 1), (-1, .84))]
tube(frame_ + frame_[:1], [.0125] * 9, BRASS, neck_1, n=6, **shine)
tube([bent(-.072) + o * .004, bent(0) + o * .012, bent(.078) + o * .006], (.0085, .0080, .006), BRASS_LIT, neck_1, n=5, **shine)
hung = TAG + V((0, .022, -.052))
band(TAG + V((0, .020, -.026)), X, .014, .022, .006, BRASS_LIT, tag, 9, bevel=0)
lathe(hung, -Z, ((0, .006), (.010, .019), (.036, .028), (.064, .045), (.094, .054), (.118, .043), (.130, .014)), lambda p: GOLD * (1 + .10 * noise.noise(V(p) * 22)), tag, 11, bevel=0, tone=(.66, 1.30), jitter=.01)
for x in (.070, -.058):
    leaf(hung - Z * .004, hung + V((x, .024, -.010)), (.2 * (1 if x > 0 else -1), .8, .5), .040, LEAF_, tag, thick=.005)
trail = lambda p: mix(mix({"scarf_1": 1}, {"scarf_2": 1}, ramp(-p.y, -.48, -.38)), {"scarf_3": 1}, ramp(-p.y, -.33, -.23))
def strip(points, wide, twist, tint, end):
    line = curve(points, 3)
    m, rows = len(line) - 1, []
    for i, p in enumerate(line):
        t, dd = i / m, (line[min(i + 1, m)] - line[max(i - 1, 0)]).normalized()
        side = (Z * cos(twist * t) + X * sin(twist * t))
        side = (side - dd * side.dot(dd)).normalized()
        n_ = side.cross(dd)
        n_ = -n_ if n_.x > 0 else n_
        w = wide * (.55 + .45 * min(1, t * 5)) * (1 - .25 * t)
        ragged = 1 - (.22 * (i % 2) if 0 < i < m else 0)
        rows.append([(p + side * w * v * (ragged if v > .3 else 1) + n_ * .012 * sin(t * 9 + v) - dd * (end * (1 if j % 2 else -.3) if i == m else 0), n_) for j, v in enumerate((-.5, -.17, .17, .5))])
    sheet(rows, tint, trail, .006, False, tone=(.76, 1.08), jitter=.012)
ball(SCARF[0] + V((.010, .004, 0)), .034, worn_, neck_1, 7)
strip(SCARF + [SCARF[3] + V((.020, -.130, .010))], .088, .6, worn_, .070)
strip([SCARF[0], SCARF[1] + V((.010, .010, -.070)), SCARF[2] + V((-.012, .010, -.085)), SCARF[2] + V((-.010, -.095, -.060))], .066, -.5, lambda p: worn_(p) * .84, .055)

mark("collar")
# ---- legs ------------------------------------------------------------------------------------------------------------------------------------
def greave(c0, c1, front, r0, r1, weight, wrap=84, belly=1.05, spur=.05, rows_=(0, .14, .5, .86, 1)):
    """A plate on the front of a slender leg: pointed at both ends, one mended crack."""
    d = (c1 - c0).normalized()
    out = (V(front) - d * V(front).dot(d)).normalized()
    side, long = d.cross(out), (c1 - c0).length
    def at(a, t):
        o = out * cos(radians(a)) + side * sin(radians(a))
        r = lerp(r0, r1, t) * (1 + (belly - 1) * sin(pi * min(1, t * 1.25)) if t < .8 else 1)
        lift = -spur * cos(radians(a) * 90 / wrap) * (1 - 4 * t) if t < .25 else (spur * .7 * cos(radians(a) * 90 / wrap) * (4 * t - 3) if t > .75 else 0)
        return c0 + d * (long * t + lift) + o * r, o
    sheet([[at(a, t) for t in rows_] for a in steps(-wrap, wrap, 5)], glaze, weight, .012, False, tone=(.78, 1.05), jitter=.008)
    a, path = random.uniform(-30, 30), []
    for t in (.04, .30, .56, .80):
        a += random.uniform(-24, 24)
        path.append(at(a, t)[0] + at(a, t)[1] * .002)
    tube(path, (.002, .0055, .0050, .0015), SEAM, weight, n=3, bevel=0, tone=(.86, 1.15))
def limb(points, radii, weight):
    """A leg's coat, a little deeper than it is wide."""
    line, rows = [V(p) for p in points], []
    for i, (p, r) in enumerate(zip(line, radii)):
        dd = (line[min(i + 1, len(line) - 1)] - line[max(i - 1, 0)]).normalized()
        w = dd.cross(X).normalized()
        rows.append([p + X * cos(2 * pi * k / 8) * r * .86 + w * sin(2 * pi * k / 8) * r * 1.08 for k in range(8)])
    rings(rows, fur, weight, **coat)
def joint(p, s, r, weight):
    """The wheel of a joint: it shows through the coat on the outside."""
    lathe(p + X * s * r * .55, X * s, ((0, r), (r * .42, r * .92), (r * .50, r * .62), (r * .40, r * .52), (r * .70, r * .20)), hoop, weight, 9, **shine)
def paw(p, weight, big):
    """Four arched toes with strong claws."""
    wide, high_ = big * 1.16, 1.18
    hull([V((p.x + x * wide, p.y + y * big, z * high_)) for x, y, z in ((-.044, -.062, .004), (.044, -.062, .004), (-.050, .030, .004), (.050, .030, .004), (-.034, -.054, .070), (.034, -.054, .070), (-.040, .020, .078), (.040, .020, .078))], fur, weight, bevel=0, tone=(.70, 1.04))
    for x, reach_, high in ((-.055, .084, .058), (-.0190, .116, .068), (.0190, .116, .068), (.055, .084, .058)):
        x, reach_, high = x * wide, reach_ * big, high * high_
        rings([[V((p.x + x * (1 + .10 * k) + cos(a) * w * wide, p.y + y, max(0., z + sin(a) * h))) for a in [2 * pi * j / 7 + .39 for j in range(7)]] for k, (y, z, w, h) in enumerate(((-.018, .046, .014, .022), (.020 + reach_ * .30, high * .56, .0225, high * .54), (reach_ * .80, .026, .0200, .027), (reach_, .018, .011, .015)))], fur, weight, bevel=0, tone=(.72, 1.05), jitter=.01)
        leaf(V((p.x + x * 1.4, p.y + reach_ * .88, .030)), V((p.x + x * 1.48, p.y + reach_ + .040, .003)), Z, .023, CLAW, weight, thick=.013, tone=(.75, 1.15))
        if not DAWN:
            # A bright line runs down every toe.
            tube([V((p.x + x * k, p.y + y, z)) for k, y, z in ((1., -.020, high + .012), (1.05, reach_ * .34, high * 1.12 + .004), (1.12, reach_ * .74, high * .72), (1.2, reach_ + .002, .036))], (.0012, .0042, .0042, .0012), GLOW, weight, n=3, mat="glow", bevel=0, tone=(1, 1), jitter=0, into=FLAME)
for q, s in SIDES:
    # Fore: elbow, a long slim forearm with its plate, wrist, pastern, paw.
    e, w, b = (at_(FORE, k, s) for k in ("fore", "wrist", "toe"))
    fore, wrist = only("fore_" + q), only("wrist_" + q)
    d_ = (w - e).normalized()
    limb([e - d_ * .05, e, e.lerp(w, .3), e.lerp(w, .7), w, w + d_ * .03], (.030, .056, .050, .038, .036, .024), fore)
    joint(e, s, .044, only("arm_" + q))
    greave(e.lerp(w, .16), e.lerp(w, .88), (s * .45, 1, 0), .056, .042, fore)
    limb([w - (b - w) * .12, w, w.lerp(b, .55), b - Y * .015], (.026, .036, .037, .042), wrist)
    paw(b, only("toe_f_" + q), 1.14)
    # Hind: knee, shank, hock, the long bone with its plate, paw.
    k, h, b = (at_(HIND, j, s) for j in ("shank", "hock", "toe"))
    shank, hock = only("shank_" + q), only("hock_" + q)
    d_ = (h - k).normalized()
    limb([k - d_ * .06, k, k.lerp(h, .25), k.lerp(h, .6), h, h + d_ * .03], (.032, .064, .066, .043, .036, .022), shank)
    joint(k, s, .048, only("thigh_" + q))
    joint(h, s, .034, shank)
    limb([h - (b - h) * .10, h, h.lerp(b, .5), b - Y * .015], (.028, .040, .035, .042), hock)
    greave(h.lerp(b, .12), h.lerp(b, .84), (s * .45, 1, 0), .043, .038, hock, belly=1.04, spur=.03)
    paw(b, only("toe_b_" + q), 1.12)

mark("legs")
