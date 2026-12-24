"""The washer: the woman of the picture, without her basket of pears. She hangs cloths on a line that isn't there."""
begin("WA", 52)
rig = skeleton(BONES)
CAPE, CAPE_DARK, TUNIC, SKIRTS, SKIRT_DARK, SASH = lin("8a5a68"), lin("5a3848"), lin("553b52"), lin("976a5c"), lin("5e3f45"), lin("835f5a")
RIB, RIB_BACK, SLEEVE = lin("9a7666"), lin("cdbcab"), lin("e2d6c8")
rnd = random.uniform
face_ = Head(wide=.93, jaw=.88, nose=.85, cheeks=1.02)
TEAR = ((-10, 46), (2, 34), (14, 43), (24, 27), (40, 29), (40, 14), (60, 13), (48, 1), (66, -5), (48, -13), (60, -25), (41, -26), (45, -41), (29, -41), (25, -54), (9, -60), (-8, -61), (-23, -54), (-29, -43), (-46, -39), (-41, -27), (-62, -20), (-49, -10), (-64, 3), (-46, 7), (-52, 24), (-34, 21), (-28, 36), (-17, 32))
face_.build([(a, e + .15 * a * clamp((e + 45) / 40)) for a, e in TEAR], .040)
# The wind comes from behind her: long shreds go back over her ear, and the light leaves her face forward and up.
c = face_.c
face_.flames((.036, [(26, 8, .006), (56, 6, .011), (86, 8, .030), (112, 6, .046), (128, 2, .060)], 1), (.046, [(28, -14, .006), (60, -18, .009), (92, -26, .020), (116, -32, .040), (132, -35, .066)], 0),
             (.034, [(-26, 6, .006), (-56, 4, .011), (-86, 4, .030), (-114, 0, .048), (-132, -6, .064)], 0), (.044, [(-28, -16, .006), (-60, -22, .009), (-92, -30, .022), (-118, -37, .046)], 2),
             (.040, [(18, 14, .005), (10, 24, .014), c + V((.030, .165, .098)), c + V((.055, .255, .172))], 0), (.044, [(-18, 2, .005), (-6, 4, .016), c + V((.010, .185, .036)), c + V((.040, .300, .110))], 1), (.026, [(12, -26, .005), (8, -24, .016), c + V((.030, .170, -.024)), c + V((.055, .235, .022))], 2),
             (.020, [(70, -44, .008), (96, -50, .014), (118, -56, .024)], 1))
count("head")

hair = Hair(lin("36242f"), lin("573b46"), lin("916663"), .97)
line = between(((0, 34), (24, 30), (44, 16), (62, 4), (80, -6), (100, -24), (125, -38), (180, -40)))
hair.cap(line, .012)
BUN = hw(0, -.152, 1.762)
KNOT = hw(0, -.148, 1.846)
way = lambda a, b: V((sin(radians(a)) * cos(radians(b)), cos(radians(a)) * cos(radians(b)), sin(radians(b))))
def swept(phi, e, wide, k, lift, over=0., n=1, start_=.004):
    """From the hairline back over the head into the bun."""
    pts, s = [], way(phi, e)
    g = way(180 - (1 if phi > 0 else -1) * 10, -20)
    m = (s.slerp(g, .5) + V((0, 0, .30 + over))).normalized()
    for t in (0, .25, .5, .75, 1):
        d = s.slerp(m, t * 2) if t < .5 else m.slerp(g, t * 2 - 1)
        pts.append(hair.at(math.degrees(math.atan2(d.x, d.y)), math.degrees(math.asin(d.z)), start_ + lift * sin(pi * min(1, .15 + t)) ** .6 + .006))
    hair.lock(pts, wide, .013, k, n=n, taper=.85, root=.6)
for q in (1, -1):
    for i, (phi, e, wide, k) in enumerate(((6, 36, .040, .75), (20, 33, .042, .30), (33, 26, .042, .85), (46, 16, .042, .35), (60, 6, .042, .60), (74, -2, .042, .15), (92, -14, .042, .45), (114, -30, .042, .10))):
        swept(q * (phi + rnd(-2, 2)), e, wide * 1.12, k, .022 - .001 * i + .006 * (i % 2), .10 if i < 3 else 0., 2 if i < 3 else 1)
# The bun: thick strands wound round each other, low on the nape.
tilt_ = V((0, -.55, .83)).normalized()
_, bu, bw = frame_of(tilt_)
lathe(BUN - tilt_ * .040, tilt_, ((0, .030), (.018, .048), (.044, .053), (.068, .044), (.084, .022)), hair.paint(.1), head, 9, tone=(.74, 1.1))
for i in range(6):
    a0 = 2 * pi * i / 6
    lock([BUN + tilt_ * h + (bu * cos(a0 + t) + bw * sin(a0 + t)) * r for h, r, t in ((-.036, .040, 0), (-.012, .058, .6), (.018, .058, 1.3), (.040, .036, 2.1))], .044, .012, hair.paint((.2, .7, .4)[i % 3]), head, out=lambda p: p - BUN, n=2, taper=.6, root=.6)
# Strands that came loose: a parted fringe, a long curl before each ear, a few at the nape.
for q, phi, e, pts, wd, k in ((1, 12, 40, ((.012, .040, .008), (.032, .048, -.018), (.050, .032, -.050)), .028, .95), (-1, 10, 40, ((.012, .042, .006), (.036, .046, -.022), (.056, .026, -.060)), .030, .95), (1, 30, 33, ((.022, .030, .002), (.040, .022, -.036), (.040, .004, -.078)), .026, .8), (-1, 32, 31, ((.022, .028, -.002), (.038, .020, -.042), (.036, .004, -.084)), .026, .8),
                             (1, 52, 14, ((.026, .020, -.014), (.032, .036, -.056), (.014, .040, -.098), (.022, .058, -.138), (.046, .070, -.150)), .017, .75), (-1, 50, 14, ((.028, .022, -.014), (.034, .034, -.060), (.014, .036, -.108), (.024, .060, -.156), (.050, .076, -.168)), .018, .75),
                             (1, 150, -36, ((.010, -.014, -.030), (.018, -.010, -.062), (.002, -.026, -.086)), .015, .3), (-1, 146, -36, ((.012, -.012, -.030), (.012, -.020, -.070), (.028, -.032, -.090)), .015, .3)):
    p = hair.at(q * phi, e, .006)
    hair.lock([p] + [p + V((q * x, y, z)) for x, y, z in pts], wd, .006, k, n=2, taper=.25, root=.7)
for a in ((-150, 50, 26, 16, .024), (70, 50, 26, 14, .024)):
    hair.wisp(*a)
count("hair")
hang = lambda p: mix({"head": 1}, mix({"tail_1": 1}, {"tail_2": 1}, ramp(p.z, NAPE.z - .11, NAPE.z - .17)), ramp(p.z, NAPE.z + .055, NAPE.z - .005))
bow(KNOT + V((0, -.018, .004)), (1, 0, .30), (-.25, -.10, 1), (0, -1, .15), .132, patchy(RIB, 20, .3), RIB_BACK, head,
    ((((0, 0, .1), (.20, -.55, .46), (.36, -1.25, .52), (.30, -2.0, .62), (.52, -2.7, .60)), .50, hang, False), (((0, 0, .1), (-.24, -.50, .40), (-.40, -1.10, .46), (-.62, -1.75, .50)), .46, hang, True)), sweep=.75)
count("ribbon")

body = Round((.83, .124, .100, 0), (.90, .118, .092, 0), (.965, .106, .084, .002), (1.07, .114, .090, .006), (1.18, .134, .106, .012), (1.265, .140, .100, .006), (1.33, .122, .082, -.004), (1.377, .080, .063, -.009), (1.40, .054, .051, -.011))
body.skin(patchy(TUNIC, 14, .2), trunk, 16, low=.90)
# The skirt: long, in deep folds, open to a second layer in front; its hem goes over into violet.
pleats = lambda a, z: clamp((.96 - z) * 1.5) * (.022 * sin(radians(a * 9 + 20)) + .010 * sin(radians(a * 14 + 70)))
skirt = Round((.985, .108, .086, .002), (.93, .132, .108, .0), (.80, .172, .148, -.008), (.60, .214, .192, -.022), (.40, .246, .228, -.038), (.20, .274, .262, -.054), (.09, .286, .278, -.062), fold=pleats)
shade_ = lambda tint: (lambda p: tint.lerp(SKIRT_DARK, clamp(.5 - pleats(turned(p, -.02), p.z) / .022 * .8)) * (1 + .2 * noise.noise(V((p.x * 9, p.y * 9, p.z * 3)))))
veiled = lambda f, z0, z1, much=.55: (lambda p: f(p).lerp(VEIL, much * clamp((z1 - p.z) / (z1 - z0)) ** 1.6))
N = 27
loops = [[skirt.at(a, z)[0] for a in steps(0, 360, N)[:-1]] for z in (.985, .93, .80, .60, .40, .20)] + [[skirt.at(a, .085 + .016 * (1 if k % 2 else -.6))[0] for k, a in enumerate(steps(0, 360, N)[:-1])]]
loops += [[(p - V((0, -.04, 0))) * .90 + V((0, -.04, .045)) for p in loops[-1]]]
rings(loops[::-1], veiled(shade_(SKIRTS), .06, .46), skirt_, bevel=0, tone=(.74, 1.12), jitter=.02, caps=(True, False))
over = Round(*[(z, rx + .010, ry + .010, cy) for z, rx, ry, cy in skirt.rows], fold=pleats)
torn_ = {}
over.cloth(38, 322, (.975, .90, .74, .52, .30), veiled(shade_(SASH * 1.02), .20, .62, .45), skirt_, 16, .007, .008, lambda a: torn_.setdefault(round(a, 1), rnd(-.012, .018)) - .055 * cos(radians(a * 2)))
for a, z0, z1, wd in ((-20, .90, .30, .017), (4, .88, .22, .015), (24, .90, .36, .016)):
    crease(lambda a, z, o: skirt.at(a, z, o), [(a + 4 * t, lerp(z0, z1, t)) for t in (0, .33, .66, 1)], wd, SKIRT_DARK * .5, skirt_)
for a, z0, z1, wd in ((62, .90, .36, .018), (88, .86, .42, .015), (112, .88, .32, .018), (140, .74, .34, .016), (170, .72, .30, .018), (-64, .90, .38, .018), (-92, .86, .34, .016), (-118, .84, .40, .017), (-150, .72, .32, .017)):
    crease(lambda a, z, o: over.at(a, z, .009 + o), [(a + 4 * t, lerp(z0, z1, t)) for t in (0, .33, .66, 1)], wd, SKIRT_DARK * .45, skirt_)
for q in (1, -1):
    # A root in gold along the open edge.
    k = (lambda *p: [(q * a, z) for a, z in p])
    over.line(k((44, .84), (47, .72), (43, .60), (48, .48), (44, .38)), .0036, GOLD, skirt_, out=.012, n=3, knots=(1, 3))
    over.line(k((47, .72), (60, .66), (66, .57)), .0030, GOLD, skirt_, out=.012, n=3, knots=(1, 2))
    over.line(k((43, .60), (57, .52), (60, .43)), .0030, GOLD, skirt_, out=.012, n=3, knots=(2,))
count("skirt")
# Under the cape a dark tunic that ends in points behind, and a sash wound round twice with its knot behind.
flare = Round((.975, .114, .090, .002), (.90, .148, .124, -.004), (.80, .190, .170, -.020), (.70, .214, .204, -.044), fold=lambda a, z: clamp((.95 - z) * 3) * .012 * sin(radians(a * 8)))
flare.cloth(62, 298, (.975, .91, .84, .78), patchy(TUNIC, 10, .3, .60, .85, VEIL, .35), skirt_, 12, .006, .012, lambda a: -.11 * clamp((abs(a - 180) - 0) / 118 * -1 + 1) ** 1.2 + (.026 if round((a - 62) / 19.67) % 2 else -.010))
for i, (z0, w, r, t0) in enumerate(((.966, .044, .014, .4), (.928, .042, .019, 2.4))):
    rings([[body.at(math.degrees(a), z0 + .010 * sin(a + t0) + h, r + o)[0] for a in steps(0, 2 * pi, 15)[:-1]] for h, o in ((-w * .55, -.006), (-w * .3, .008), (w * .25, .010), (w * .55, -.004))], patchy(SASH.lerp(CAPE_DARK, .15 * i), 16, .3), hips, caps=(False, False), bevel=0, tone=(.62, 1.14))
p, o = body.at(158, .945, .034)
bow(p, (1, 0, -.12), (0, 0, 1), o, .078, patchy(SASH, 18, .3), SASH * .8, hips, ((((0, 0, .1), (.30, -.9, .9), (.46, -2.1, 1.7), (.40, -3.4, 2.3), (.62, -4.6, 2.9)), .62, skirt_, False), (((0, 0, .1), (-.30, -.8, .8), (-.36, -1.9, 1.5), (-.60, -3.2, 2.1)), .56, skirt_, True)), sweep=.3)
count("sash")

for q in (1, -1):
    arm_cloth(q, ((.10, .046, .008), (.45, .062, .010), (.80, .076, .020), (1.10, .088, .030), (1.36, .090, .034), (1.54, .066, .018), (1.62, .040, .002)), patchy(SLEEVE, 16, .2), n=11, folds=.06)
    along = lambda t, a, o: ((lambda p, u, w, r: (p + (u * cos(radians(a)) + w * sin(radians(a))) * (r + o), u * cos(radians(a)) + w * sin(radians(a))))(m_(ELB, q).lerp(m_(WRI, q), t) - Z * .032, *frame_of(m_(WRI, q) - m_(ELB, q))[1:], .0935))
    for t0, t1, a0, a1, w in ((.50, .05, 200, 236, .014), (.48, -.05, 60, 30, .015), (.52, .10, 320, 300, .013), (.50, .12, 130, 118, .013)):
        crease(along, [(lerp(t0, t1, t), lerp(a0, a1, t)) for t in (0, .33, .66, 1)], w, SLEEVE * .36, sleeve)
    d1 = (m_(WRI, q) - m_(ELB, q)).normalized()
    band(m_(ELB, q).lerp(m_(WRI, q), .625), d1, .034, .043, .008, CREAM_OLD, sleeve, 10, bevel=0, tone=(.7, 1.1))
    bare_arm(q, .90)
    boots(q, worn(lin("5c4340"), 16), high=.19, wide=.90)
    tube([V((q * .102, .010, .42)), V((q * .104, -.012, .30)), V((q * .105, -.020, .17))], (.050, .050, .042), lin("6a5264"), trouser, n=8, bevel=0, tone=(.7, 1.1))
count("limbs")

# The cape over her shoulders, longest behind, shut with a gold clasp; roots of gold grow over it.
over_ = over_shoulders(.08, .19, .90)
flow_ = lambda a, z: clamp((1.36 - z) * 4) * (.010 * sin(radians(a * 8 + 10)) + .005 * sin(radians(a * 13)))
cape = Round((1.430, .060, .060, -.012), (1.412, .084, .076, -.013), (1.390, .138, .098, -.014), (1.360, .200, .114, -.013), (1.310, .256, .128, -.012), (1.24, .304, .146, -.016), (1.16, .338, .166, -.026), (1.05, .350, .188, -.044), (.95, .350, .204, -.060), fold=flow_)
low = lambda a: -.145 * clamp(1 - abs(abs(a) - 180) / 85) ** 1.3 - .060 * clamp(1 - abs(a) / 60) + .010 * sin(radians(a * 6 + 40))
opening = lambda z: table_at(((.95, 26), (1.1, 22), (1.2, 15), (1.3, 7), (1.42, 5)), z)[0]
cape.cloth(opening, lambda z: 360 - opening(z), (1.424, 1.398, 1.358, 1.305, 1.245, 1.185), lambda p: CAPE.lerp(CAPE_DARK, clamp(.45 - flow_(turned(p, -.02), p.z) / .010 * .6)) * (1 + .24 * noise.noise(V((p.x * 10, p.y * 10, p.z * 5)))), over_, 20, .008, .004, lambda a: low((a + 180) % 360 - 180))
roll(((.056, .056, -.011, 1.412), (.066, .066, -.014, 1.444), (.084, .080, -.016, 1.436), (.098, .088, -.016, 1.402)), patchy(CAPE * 1.05, 14, .26), lambda p: mix({"chest": 1}, {"neck": 1}, ramp(p.z, 1.40, 1.46) * .7), 16, dip=.034)
for a, z0, z1, w in ((150, 1.34, 1.09, .016), (-160, 1.32, 1.06, .018), (118, 1.31, 1.20, .014), (-122, 1.32, 1.18, .014), (64, 1.33, 1.21, .014), (-60, 1.33, 1.20, .015), (178, 1.24, 1.04, .014), (30, 1.31, 1.17, .013)):
    crease(lambda a, z, o: cape.at(a, z, .005 + o), [(a + 6 * t, lerp(z0, z1, t)) for t in (0, .33, .66, 1)], w * .8, CAPE_DARK * .45, over_)
for q in (1, -1):
    k = (lambda *p: [(q * a, z) for a, z in p])
    w = 0 if q > 0 else .014
    cape.line(k((168, 1.375), (160, 1.32), (164, 1.25), (152, 1.18 + w), (155, 1.10)), .0042, GOLD, over_, out=.006, n=3, knots=(1, 3), step=3)
    cape.line(k((160, 1.32), (140, 1.30), (130, 1.24), (134, 1.18)), .0034, GOLD, over_, out=.006, n=3, knots=(1, 3))
    cape.line(k((152, 1.18 + w), (138, 1.125), (120, 1.135)), .0034, GOLD, over_, out=.006, n=3, knots=(1,))
    cape.line(k((66, 1.355), (78, 1.30), (72, 1.24), (84, 1.20)), .0038, GOLD, over_, out=.006, n=3, knots=(1, 3))
    cape.line(k((78, 1.30), (96, 1.27), (100, 1.215)), .0034, GOLD, over_, out=.006, n=3, knots=(1, 2))
    # Along the hem at the side, and a knotted cord that hangs from it.
    cape.line(k((58, 1.183), (84, 1.196), (108, 1.180)), .0038, GOLD, over_, out=.006, n=3)
p, o = cape.at(84, 1.190, .010)
s_arm = lambda q_: {"arm_r": .8, "shoulder_r": .2}
tube(spline([p, p + V((.012, .004, -.035)), p + V((.018, .004, -.075)), p + V((.028, .002, -.120))], 2), [.0045] * 7, GOLD, s_arm, n=3, bevel=0, tone=(.62, 1.22))
for t, r in ((.030, .010), (.058, .011), (.084, .010), (.122, .008)):
    bead(p + V((.028 * t / .12, .004, -t)) + o * .004, o, r, s_arm)
p, o = cape.at(0, 1.372, .016)
lathe(p - Y * .016, Y, ((0, .017), (.008, .019), (.013, .010)), worn(GOLD), chest, 9, **metal)
count("cape")

out_ = lambda q, up=.35: (q, .15, up)
drifting((.28, .74, .54), ((-.160, -.290, 1.080), .30, .054, out_(-1)), ((.270, -.260, 1.000), .36, .062, out_(1)), ((.330, -.080, 1.120), .20, .034, out_(1)), ((-.240, -.250, .800), .42, .074, out_(-1)), ((.250, -.330, .700), .50, .086, out_(1)), ((.060, -.400, .880), .28, .050, out_(1, .9)),
         ((-.230, -.360, .420), .54, .094, out_(-1)), ((.290, -.280, .340), .46, .080, out_(1)), ((.300, .000, .260), .34, .060, out_(1)),
         ((.120, .260, 1.180), .13, .024, out_(1)), ((.020, -.360, 1.300), .15, .026, out_(1, .8)))
count("shreds")
