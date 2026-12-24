"""The baker: older, a headscarf, a wide apron, strong forearms. She holds a loaf out to somebody who never comes."""
begin("BA", 74)
rig = skeleton(BONES)
DRESS, DRESS_DARK, APRON, KERCHIEF, SCARF, SCARF_EDGE = lin("95788a"), lin("5a4256"), lin("e4d8ca"), lin("d9cbca"), lin("96606e"), lin("a87a76")
FLOUR = lin("f4ede6")
rnd = random.uniform
def floury(tint, size=14, much=.7, z0=None, z1=None):
    def f(p):
        k = clamp(noise.noise(V(p) * size) * 1.6 + .5 * noise.noise(V(p) * size * 2.7) + .10)
        c = (tint * (1 + .2 * noise.noise(V(p) * 9))).lerp(FLOUR, much * k)
        return c.lerp(VEIL, .5 * clamp((z1 - p.z) / (z1 - z0)) ** 1.6) if z0 else c
    return f
face_ = Head(wide=1.02, jaw=1.02, nose=.95, cheeks=1.15)
TEAR = ((-12, 50), (-1, 38), (11, 48), (20, 34), (36, 36), (39, 22), (58, 20), (48, 6), (68, 0), (49, -10), (62, -22), (42, -25), (46, -39), (30, -40), (26, -52), (9, -58), (-8, -59), (-23, -52), (-29, -41), (-46, -37), (-42, -25), (-64, -18), (-50, -8), (-68, 5), (-48, 10), (-54, 27), (-35, 26), (-27, 42), (-18, 36))
face_.build([(a, e + .13 * a * clamp((e + 45) / 40)) for a, e in TEAR], .047)
c = face_.c
face_.flames((.034, [(26, 6, .006), (56, 6, .012), (86, 8, .034), (110, 10, .056)], 1), (.040, [(28, -16, .006), (60, -20, .010), (92, -28, .026), (114, -36, .046)], 0), (.036, [(-26, 8, .006), (-56, 4, .012), (-88, 2, .036), (-112, -4, .060), (-126, -10, .084)], 0), (.036, [(-28, -18, .006), (-60, -24, .010), (-90, -32, .024), (-110, -40, .044)], 2),
             (.036, [(16, 14, .005), (6, 24, .016), c + V((-.030, .165, .100)), c + V((-.070, .235, .165))], 0), (.036, [(-14, -2, .005), (-14, 2, .016), c + V((-.060, .170, .040)), c + V((-.120, .255, .105))], 1))
count("head")
# Grey hair, parted and smooth, as much of it as the scarf leaves free; a knot of it at the nape.
hair = Hair(lin("63565f"), lin("9c8f99"), lin("cfc6cb"), 1.02)
for q in (1, -1):
    for i, (phi, e, a1, e1) in enumerate(((5, 54, 62, 12), (12, 46, 74, 2), (22, 38, 82, -10))):
        hair.lock([(q * phi, e, .006), (q * lerp(phi, a1, .4), lerp(e, e1, .30) + 4, .014), (q * lerp(phi, a1, .75), lerp(e, e1, .68), .014), (q * a1, e1 - 6, .008)], .036, .010, (.6, .9, .3)[i], n=1, taper=.85, root=.6)
    p = hair.at(q * 62, 8, .010)
    hair.lock([p, p + V((q * .016, .018, -.030)), p + V((q * .010, .022, -.074)), p + V((q * .026, .036, -.108))], .017, .006, .7, n=2, taper=.25, root=.7)
edge_ = between(((0, 62), (24, 52), (48, 34), (70, 12), (92, -14), (120, -36), (180, -46)))
folds = lambda a: .003 * sin(radians(a * 7)) + .002 * sin(radians(a * 12 + 40))
rows = []
for t, o in ((-.02, .008), (0, .021), (.12, .023), (.34, .024), (.62, .022), (.90, .018)):
    rows.append([hair.at(a, lerp(edge_(a), 90, t), o + folds(a) * (1 - t)) for a in steps(-180, 180, 24)[:-1]])
rings(rows, lambda p: patchy(KERCHIEF, 14, .2)(p), head, bevel=0, tone=(.72, 1.08), jitter=.025, caps=(False, True))
strip([(hair.at(a, edge_(a) + 7, .0255 + folds(a)), (hair.at(a, edge_(a) + 7, 1.) - hair.at(a, edge_(a) + 7)).normalized()) for a in steps(-168, 168, 24)], .011, SCARF_EDGE, head)
for a0, e0, a1, e1 in ((150, 60, 168, -10), (-140, 50, -166, -14), (110, 44, 150, -12), (-100, 40, -148, -18)):
    crease(lambda a, e, o: (hair.at(a, e, .0245 + folds(a) + o), (hair.at(a, e, 1.) - hair.at(a, e)).normalized()), [(lerp(a0, a1, t), lerp(e0, e1, t)) for t in (0, .5, 1)], .010, KERCHIEF * .42, head)
KNOT = hair.at(180, -30, .030)
lathe(KNOT + V((0, .020, -.020)), V((0, -.8, -.6)), ((0, .036), (.020, .050), (.046, .044), (.064, .020)), patchy(KERCHIEF * .95, 16, .25), head, 9, tone=(.68, 1.08))
hang = lambda p: mix({"head": 1}, mix({"tail_1": 1}, {"tail_2": 1}, ramp(p.z, NAPE.z - .11, NAPE.z - .17)), ramp(p.z, NAPE.z + .02, NAPE.z - .03))
bow(KNOT + V((0, -.030, .000)), (1, 0, -.2), (0, -.2, 1), (0, -1, 0), .058, KERCHIEF, KERCHIEF * .8, head, ((((0, 0, .1), (.5, -1.0, .55), (.8, -2.3, .60), (.5, -3.7, .85)), .85, hang, False), (((0, 0, .1), (-.5, -.9, .5), (-1.0, -1.9, .55), (-1.0, -3.0, .75)), .80, hang, True)), sweep=.3)
count("scarf")

body = Round((.83, .146, .128, .006), (.90, .146, .126, .008), (.965, .138, .118, .012), (1.07, .146, .124, .018), (1.17, .160, .136, .022), (1.265, .158, .114, .008), (1.33, .132, .088, -.004), (1.377, .086, .068, -.009), (1.40, .058, .055, -.011))
body.skin(patchy(DRESS, 13, .22), trunk, 18, low=.93)
pleats = lambda a, z: clamp((.96 - z) * 1.5) * (.018 * sin(radians(a * 8 + 20)) + .008 * sin(radians(a * 13 + 70)))
skirt = Round((.985, .140, .120, .012), (.93, .158, .138, .008), (.80, .190, .170, .0), (.60, .222, .204, -.010), (.40, .246, .230, -.018), (.20, .264, .250, -.026), (.11, .270, .258, -.030), fold=pleats)
shade_ = lambda p: DRESS.lerp(DRESS_DARK, clamp(.5 - pleats(turned(p, 0), p.z) / .018 * .8)) * (1 + .2 * noise.noise(V((p.x * 9, p.y * 9, p.z * 3))))
veiled = lambda f, z0, z1, much=.55: (lambda p: f(p).lerp(VEIL, much * clamp((z1 - p.z) / (z1 - z0)) ** 1.6))
N = 28
loops = [[skirt.at(a, z)[0] for a in steps(0, 360, N)[:-1]] for z in (.985, .93, .80, .60, .40, .22)] + [[skirt.at(a, .115 + .014 * (1 if k % 2 else -.6))[0] for k, a in enumerate(steps(0, 360, N)[:-1])]]
loops += [[p * .90 + V((0, -.002, .055)) for p in loops[-1]]]
rings(loops[::-1], veiled(shade_, .08, .46), skirt_, bevel=0, tone=(.74, 1.12), jitter=.02, caps=(True, False))
for a, z0, z1, w in ((100, .86, .34, .017), (128, .88, .28, .018), (156, .82, .34, .016), (180, .88, .30, .016), (-104, .88, .32, .017), (-132, .84, .30, .018), (-158, .88, .36, .016)):
    crease(lambda a, z, o: skirt.at(a, z, o), [(a + 4 * t, lerp(z0, z1, t)) for t in (0, .33, .66, 1)], w, DRESS_DARK * .5, skirt_)
count("dress")
lap = Round(*[(z, rx + .012, ry + .012, cy) for z, rx, ry, cy in skirt.rows], fold=pleats)
torn_ = {}
lap.cloth(-80, 80, (.975, .88, .74, .56, .38, .27), floury(APRON, 9, .7, .24, .56), skirt_, 15, .007, .006, lambda a: torn_.setdefault(round(a, 1), rnd(-.012, .014)) + .05 * (abs(a) / 80) ** 3)
body.cloth(lambda z: -lerp(48, 30, clamp((z - .97) / .27)), lambda z: lerp(48, 30, clamp((z - .97) / .27)), (1.262, 1.18, 1.08, .968), floury(APRON, 11, .7), trunk, 8, .007, .014)
rings([[body.at(a, .968 + h + .006 * sin(radians(a * 2)), o)[0] for a in steps(0, 360, 16)[:-1]] for h, o in ((-.020, .008), (-.012, .028), (.014, .026), (.022, .006))], APRON * .82, hips, caps=(False, False), bevel=0, tone=(.66, 1.1))
for q in (1, -1):
    path = [body.at(q * a, z, .016)[0] for a, z in ((30, 1.258), (46, 1.32), (72, 1.372), (112, 1.370), (144, 1.27), (165, 1.12), (174, .985))]
    tatter(path, .034, APRON * .92, chest, (q * .9, -.1, .1), ragged=0)
    for a, z0, z1, w in ((14, .92, .42, .017), (36, .92, .36, .018), (60, .90, .40, .017)):
        crease(lambda a, z, o: lap.at(a, z, .008 + o), [(q * (a + 4 * t), lerp(z0, z1, t)) for t in (0, .33, .66, 1)], w, APRON * .40, skirt_)
p, o = body.at(180, .966, .034)
bow(p, (1, 0, .06), (0, 0, 1), o, .105, APRON * .97, APRON * .72, hips, ((((0, 0, .1), (.35, -.9, .6), (.42, -2.2, 1.1), (.70, -3.6, 1.5)), .46, skirt_, False), (((0, 0, .1), (-.35, -.9, .6), (-.6, -2.0, 1.0), (-.55, -3.1, 1.35)), .46, skirt_, True)), sweep=.2)
g = dict(tint=GOLD, n=3)
for q in (1, -1):
    k = (lambda *p: [(q * a, z) for a, z in p])
    lap.line(k((72, .90), (64, .80), (69, .68), (61, .56), (65, .45)), .0038, weight=skirt_, out=.012, knots=(1, 2, 3), **g)
    lap.line(k((69, .68), (56, .62), (50, .53)), .0032, weight=skirt_, out=.012, knots=(1, 2), **g)
for pts, kn in (((19, 1.00), (12, 1.06), (15, 1.12), (5, 1.17), (8, 1.225)), (1, 3)), (((12, 1.06), (-2, 1.075), (-12, 1.055), (-21, 1.085)), (1, 3)), (((5, 1.17), (-6, 1.175), (-14, 1.21)), (2,)), (((-2, 1.075), (-9, 1.12), (-19, 1.145)), (2,)):
    body.line(pts, .0038, weight=trunk, out=.022, knots=kn, **g)
# A small shawl crossed over her breast.
roll(((.060, .058, -.012, 1.410), (.072, .072, -.015, 1.432), (.104, .092, -.018, 1.414), (.146, .110, -.018, 1.374), (.176, .118, -.016, 1.336), (.160, .108, -.014, 1.330)), patchy(SCARF, 14, .28), over_shoulders(.09, .19, .5), 18, dip=.070)
for q in (1, -1):
    tatter([V((q * .006, .100, 1.318)), V((q * .026, .124, 1.285)), V((q * .046, .142, 1.232)), V((q * .058, .146, 1.180))], .062, SCARF * (1 if q > 0 else .86), chest, (1, 0, -.32 * q), ragged=.016)
bead(V((0, .108, 1.312)), Y, .026, chest, SCARF * .9)
count("apron")
for q in (1, -1):
    arm_cloth(q, ((-.22, .040, .010), (-.07, .058, .006), (.14, .068, .006), (.44, .070, .010), (.72, .070, .014), (.94, .064, .010)), patchy(DRESS, 15, .22), n=11, folds=.05)
    along = lambda t, a, o: ((lambda p, u, w, r: (p + (u * cos(radians(a)) + w * sin(radians(a))) * (r + o), u * cos(radians(a)) + w * sin(radians(a))))(m_(SHO, q).lerp(m_(ELB, q), t) - Z * .012 * t, *frame_of(m_(ELB, q) - m_(SHO, q))[1:], .0735))
    for t0, t1, a0, a1, w in ((.15, .55, 200, 245, .013), (.35, .85, 20, 60, .013), (.30, .80, 290, 330, .013)):
        crease(along, [(lerp(t0, t1, t), lerp(a0, a1, t)) for t in (0, .33, .66, 1)], w, DRESS_DARK * .6, sleeve)
    rolled(q, patchy(CREAM_OLD, 18, .2), .000, .059)
    bare_arm(q, 1.14, flour=.55)
    tube([V((q * .102, .010, .42)), V((q * .104, -.012, .30)), V((q * .105, -.020, .12))], (.054, .054, .044), lin("6a5264"), trouser, n=8, bevel=0, tone=(.7, 1.1))
    boots(q, worn(lin("6a4a3e"), 16), high=.14)
count("limbs")
out_ = lambda q, up=.35: (q * .8, .2, up)
drifting((-.46, .58, .56), ((-.150, -.150, 1.120), .28, .050, (-.6, -.8, .3)), ((.200, -.060, 1.060), .28, .050, out_(1)), ((-.200, -.100, .860), .36, .062, out_(-1)), ((.220, -.140, .780), .42, .074, out_(1)), ((-.040, -.260, .760), .32, .056, (0, -1, .5)), ((-.240, -.060, .520), .44, .078, out_(-1)),
         ((.260, -.120, .440), .46, .080, out_(1)), ((-.060, -.300, .420), .38, .066, (0, -1, .5)), ((.270, .060, .260), .30, .052, out_(1)), ((-.160, -.240, .240), .34, .060, (-.5, -.8, .4)), ((.260, -.300, 1.260), .15, .026, out_(1)), ((-.260, .160, 1.120), .14, .024, out_(-1)))
count("shreds")
