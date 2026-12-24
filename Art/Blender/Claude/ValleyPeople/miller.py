"""The miller: older and broad, flour on his apron and arms, a flat cap. His right hand reaches for a crank that isn't there."""
begin("MI", 63)
rig = skeleton(BONES)
SHIRT, SHIRT_DARK, APRON, TROUSER, CAP, SCARF, BOOT = lin("a493a0"), lin("5e4c5e"), lin("e3d8cc"), lin("6b5058"), lin("86706a"), lin("94606a"), lin("5c4340")
FLOUR = lin("f4ede6")
rnd = random.uniform
def floury(tint, size=14, much=.7, z0=None, z1=None):
    """Cloth with flour on it, in clouds."""
    def f(p):
        k = clamp(noise.noise(V(p) * size) * 1.6 + .5 * noise.noise(V(p) * size * 2.7) + .15)
        c = (tint * (1 + .2 * noise.noise(V(p) * 9))).lerp(FLOUR, much * k)
        return c.lerp(VEIL, .5 * clamp((z1 - p.z) / (z1 - z0)) ** 1.6) if z0 else c
    return f
face_ = Head(wide=1.06, jaw=1.10, nose=1.25, cheeks=1.10)
TEAR = ((-12, 44), (-2, 33), (8, 42), (17, 29), (30, 36), (38, 24), (58, 27), (50, 12), (71, 5), (52, -2), (66, -14), (46, -18), (54, -30), (35, -31), (32, -43), (19, -41), (9, -49), (-6, -47), (-18, -43), (-30, -45), (-34, -32), (-56, -28), (-46, -18), (-72, -8), (-53, 0), (-70, 12), (-50, 16), (-55, 30), (-34, 29), (-25, 39))
face_.build([(a, e + .12 * a * clamp((e + 45) / 40)) for a, e in TEAR], .056)
c = face_.c
face_.flames((.034, [(26, 4, .006), (56, 6, .012), (88, 12, .036), (112, 20, .062), (126, 28, .094)], 0), (.036, [(30, -20, .006), (62, -14, .010), (94, -4, .030), (116, 5, .056)], 1), (.034, [(-26, 8, .006), (-56, 4, .012), (-88, 0, .032), (-108, -6, .046)], 1), (.036, [(-24, -16, .006), (-56, -22, .010), (-88, -30, .024), (-110, -38, .044)], 0))
count("head")
hair = Hair(lin("5f5560"), lin("948894"), lin("c9bfc6"), 1.06)
hair.cap(between(((0, 60), (60, 34), (80, 2), (100, -22), (140, -42), (180, -46))), .006, 16)
for i, phi in enumerate((-172, -148, -124, -102, 104, 128, 152, 176)):
    e = (-44 if abs(phi) > 130 else -30) + rnd(-5, 7)
    hair.lock([(phi, 14, .010), (phi + rnd(-4, 4), -14, .020), (phi + rnd(-6, 6), e, .014), (phi + rnd(-14, 14), e - 14, .014)], .050, .011, (.2, .6, .4)[i % 3], n=1, taper=.5)
for q in (1, -1):
    hair.lock([(q * 84, 10, .010), (q * 80, -16, .014), (q * 78, -44, .010), (q * 74, -58, .004)], .036, .010, .7, n=1, taper=.6)
for i, a in enumerate((-78, -62, -46, -31, -16, 0, 16, 31, 46, 62, 78)):
    # A short grey beard round the jaw, below the light.
    e = lerp(-50, -28, abs(a) / 78)
    p, o = face_.on(a, e, .004), (face_.on(a, e, 1.) - face_.on(a, e)).normalized()
    lock([p + Z * .012 - o * .004, p + o * .012 - Z * .012, p + o * .010 - Z * .036 + Y * .006, p + o * .002 - Z * lerp(.062, .040, abs(a) / 78) + X * rnd(-.006, .006)], .034, .011, hair.paint(.45 + .5 * (i % 2)), head, out=lambda p_: p_ - face_.c, n=1, taper=.45, root=.7)
# The flat cap: a band, a soft crown that hangs over it, a short peak.
K0 = Hair.C + V((0, 0, 0))
ring = lambda rx, ry, cy, z, tilt_: [K0 + V((sin(radians(a)) * rx, cy + cos(radians(a)) * ry, z - tilt_ * cos(radians(a)) + .004 * sin(radians(a * 3)))) for a in steps(0, 360, 18)[:-1]]
cap_paint = floury(CAP, 16, .5)
rings([ring(.099, .118, .000, .040, -.012), ring(.102, .121, .000, .062, -.012), ring(.126, .146, -.004, .070, -.010), ring(.130, .152, -.004, .088, -.004), ring(.112, .134, .000, .110, .002), ring(.062, .076, .002, .122, .004)], cap_paint, head, bevel=0, tone=(.66, 1.12), jitter=.03)
rows = []
for r, dz in ((1.0, .014), (1.18, .010), (1.32, -.004)):
    rows.append([(K0 + V((sin(radians(a)) * .100 * (1 + (r - 1) * .55), cos(radians(a)) * .119 * r, .040 + dz - .012 * (abs(a) / 62) ** 2)), V((0, .25, 1)).normalized()) for a in steps(-64, 64, 8)])
sheet(rows, floury(CAP * .85, 16, .4), head, .008, False, tone=(.7, 1.1))
ball(K0 + V((0, .002, .124)), .012, CAP * .8, head, 6)
count("hair and cap")

body = Round((.83, .152, .132, .012), (.90, .162, .150, .022), (.965, .166, .160, .028), (1.05, .170, .163, .031), (1.16, .177, .148, .021), (1.265, .176, .122, .004), (1.33, .142, .094, -.004), (1.377, .094, .072, -.009), (1.40, .064, .058, -.011))
body.skin(patchy(SHIRT, 13, .22), trunk, 20, low=.94)
Round((.985, .150, .138, .018), (.90, .154, .138, .014), (.82, .144, .124, .008)).skin(TROUSER, hips, 16)
for q in (1, -1):
    for pts, w in (([(96, 1.24), (84, 1.15), (88, 1.05)], .013), ([(128, 1.18), (116, 1.08), (120, 1.0)], .013), ([(150, 1.10), (166, 1.03), (176, .98)], .012)):
        crease(lambda a, z, o: body.at(a, z, o), [(q * a, z) for a, z in pts], w, SHIRT_DARK * .6, trunk)
lap = Round((.985, .168, .162, .029), (.90, .172, .167, .032), (.78, .180, .176, .032), (.62, .188, .180, .026), (.46, .196, .182, .016), (.34, .204, .188, .012), fold=lambda a, z: clamp((.92 - z) * 2.4) * (.009 * sin(radians(a * 6 + 30)) + .004 * sin(radians(a * 11))))
torn_ = {}
lap.cloth(-74, 74, (.975, .88, .75, .60, .44), floury(APRON, 10, .8, .40, .70), skirt_, 13, .007, .010, lambda a: torn_.setdefault(round(a, 1), rnd(-.014, .016)))
body.cloth(lambda z: -lerp(50, 33, clamp((z - .97) / .30)), lambda z: lerp(50, 33, clamp((z - .97) / .30)), (1.290, 1.20, 1.09, .970), floury(APRON, 11, .8), trunk, 8, .007, .014)
rings([[body.at(a, .972 + h + .006 * sin(radians(a * 2)), o)[0] for a in steps(0, 360, 16)[:-1]] for h, o in ((-.016, .006), (-.010, .024), (.012, .024), (.018, .006))], APRON * .80, hips, caps=(False, False), bevel=0, tone=(.66, 1.1))
for q in (1, -1):
    # The straps go over his shoulders and cross behind.
    path = [body.at(q * a, z, .016)[0] for a, z in ((33, 1.285), (46, 1.335), (70, 1.375), (112, 1.372), (142, 1.29), (163, 1.17), (180, 1.06), (194, .985))]
    tatter(path, .034, APRON * .92, chest, (q * .9, -.1, .1), ragged=0)
    for a, z0, z1, w in ((16, .90, .52, .016), (40, .92, .50, .018), (60, .90, .56, .015)):
        crease(lambda a, z, o: lap.at(a, z, .011 + o), [(q * (a + 4 * t), lerp(z0, z1, t)) for t in (0, .33, .66, 1)], w, APRON * .40, skirt_)
p, o = body.at(182, .972, .030)
bow(p, (1, 0, .1), (0, 0, 1), o, .070, APRON * .95, APRON * .7, hips, ((((0, 0, .1), (.35, -.9, .7), (.40, -2.2, 1.0), (.70, -3.4, 1.2)), .42, skirt_, False), (((0, 0, .1), (-.3, -.9, .7), (-.5, -2.0, .9), (-.45, -3.0, 1.1)), .42, skirt_, True)), sweep=.2)
count("apron")
g = dict(tint=GOLD, n=3)
for pts, kn in (((-20, 1.01), (-12, 1.07), (-15, 1.13), (-5, 1.18), (-7, 1.245)), (1, 3)), (((-12, 1.07), (2, 1.09), (12, 1.07), (21, 1.10)), (1, 3)), (((-5, 1.18), (6, 1.19), (14, 1.23)), (2,)), (((2, 1.09), (9, 1.14), (19, 1.16)), (2,)), (((-15, 1.13), (-24, 1.16), (-23, 1.21)), (2,)):
    body.line(pts, .0038, weight=trunk, out=.022, knots=kn, **g)
for q in (1, -1):
    k = (lambda *p: [(q * a, z) for a, z in p])
    lap.line(k((62, .92), (52, .84), (57, .74), (48, .64), (52, .55)), .0038, weight=skirt_, out=.016, knots=(1, 2, 3), **g)
    lap.line(k((57, .74), (66, .68), (64, .60)), .0032, weight=skirt_, out=.016, knots=(1,), **g)
# A neckerchief.
roll(((.064, .062, -.012, 1.412), (.076, .076, -.015, 1.432), (.098, .092, -.018, 1.418), (.112, .098, -.018, 1.388), (.094, .084, -.016, 1.380)), patchy(SCARF, 16, .3), lambda p: mix({"chest": 1}, {"neck": 1}, ramp(p.z, 1.39, 1.44) * .6), 14, dip=.040)
for q in (1, -1):
    tatter([V((q * .004, .092, 1.348)), V((q * .020, .112, 1.318)), V((q * .038, .132, 1.268))], .046, SCARF * (1 if q > 0 else .85), chest, (1, 0, -.3 * q), ragged=.012)
bead(V((0, .096, 1.345)), Y, .022, chest, SCARF * .9)
count("gold")
for q in (1, -1):
    arm_cloth(q, ((-.24, .042, .010), (-.08, .062, .006), (.14, .072, .006), (.44, .070, .008), (.72, .070, .012), (.94, .066, .010)), patchy(SHIRT, 15, .22), n=11, folds=.045)
    along = lambda t, a, o: ((lambda p, u, w, r: (p + (u * cos(radians(a)) + w * sin(radians(a))) * (r + o), u * cos(radians(a)) + w * sin(radians(a))))(m_(SHO, q).lerp(m_(ELB, q), t) - Z * .010 * t, *frame_of(m_(ELB, q) - m_(SHO, q))[1:], .0745))
    for t0, t1, a0, a1, w in ((.15, .55, 200, 245, .013), (.35, .85, 20, 60, .013), (.30, .80, 290, 330, .013)):
        crease(along, [(lerp(t0, t1, t), lerp(a0, a1, t)) for t in (0, .33, .66, 1)], w, SHIRT_DARK * .55, sleeve)
    rolled(q, patchy(SHIRT * 1.08, 18, .2), .000, .062)
    bare_arm(q, 1.24, flour=.75)
    trousers(q, patchy(TROUSER, 12, .3), wide=1.12, low=.2)
    boots(q, floury(BOOT, 20, .45), high=.185, wide=1.12)
count("limbs")
out_ = lambda q, up=.35: (q * .8, -.35, up)
drifting((-.50, -.58, .56), ((-.190, -.030, 1.150), .28, .050, out_(-1)), ((.150, -.120, 1.060), .26, .046, (.2, -1, .4)), ((-.200, .040, .880), .36, .062, out_(-1)), ((.060, -.170, .860), .30, .054, (0, -1, .4)), ((-.200, -.040, .620), .20, .034, out_(-1)), ((.170, -.110, .620), .42, .074, (.3, -1, .4)),
         ((-.180, .060, .460), .46, .080, out_(-1)), ((-.030, -.140, .440), .40, .070, (0, -1, .5)), ((.200, .040, .400), .30, .052, (.5, -.8, .4)), ((-.300, -.260, 1.300), .14, .024, out_(-1)), ((-.200, -.420, 1.000), .17, .030, (0, -1, .4)), ((-.100, -.140, 1.260), .18, .032, (-.2, -1, .5)))
count("shreds")
