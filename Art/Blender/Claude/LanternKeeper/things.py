"""What he carries and wears: hat, stole, pole, lantern, hooks, the lamp on his breast, the crown. Run by build.py."""
# ---- the wide hat of split cane, pushed back a little so that you see who it is -------------------------------------------------------------
KH = part("LK_KindHat")
HAT, BRIM, HIGH = V((0, -.040, 1.945)), .440, .165
lean_ = Matrix.Rotation(radians(24), 3, "X")                                # far enough that the game, from above, sees his face
hat_ = only("hat")
def on_hat(t, a, out=0.):
    """t: 0 the top, 1 the brim."""
    z = HIGH * (1 - t ** 1.18) - .058 + .004 * sin(a * 5) * t
    n = lean_ @ V((cos(a) * .40, sin(a) * .40, .92)).normalized()
    return HAT + lean_ @ V((cos(a) * BRIM * t, sin(a) * BRIM * t, z)) + n * out, n
STRAWS = [STRAW, STRAW_LIT, lin("c9a869"), lin("a98a55")]
N = 20
for i, (t0, t1) in enumerate(((.0, .18), (.16, .38), (.36, .58), (.56, .79), (.77, 1.0))):
    # Rows of split cane, each lapping over the next.
    off, shade_ = random.random(), {k: random.choice(STRAWS) * random.uniform(.82, 1.05) for k in range(N)}
    pick = lambda p, sh=shade_: sh[int(math.atan2(p.y + .022, p.x) / (2 * pi) * N * .5) % N]
    rows = [[on_hat(t, 2 * pi * (k + off) / N, o) for k in range(N)] for t, o in ((t0, .000), (t1 - .012, .011), (t1, .008))]
    sheet(rows, pick, hat_, .012, True, into=KH, tone=(.72, 1.12), jitter=.05)
for k in range(12):
    # Ribs over it, bound at the brim.
    a = 2 * pi * (k + .5) / 12
    tube([on_hat(t, a, .013)[0] for t in (.05, .30, .55, .80, .985)], (.006, .008, .009, .009, .009), lin("d9bd80"), hat_, n=4, into=KH, bevel=0, tone=(.70, 1.12))
    c, n = on_hat(.965, a, .002)
    band(c, V((-sin(a), cos(a), 0)), .010, .0215, .011, lin("8a6b3f"), hat_, 5, into=KH, bevel=0)
for k in range(12):
    a = 2 * pi * k / 12
    strip([(on_hat(t, a, -.018)[0], -on_hat(t, a)[1]) for t in (.18, .55, .97)], .012, None, lin("8a6640"), hat_, into=KH)
sheet([[(lambda c, n: (c, -n))(*on_hat(t, 2 * pi * j / N, -.014)) for j in range(N)][::-1] for t in (.10, .45, .75, .97)], lambda p: lin("38261f") * (1 + .3 * sin(math.hypot(p.x, p.y) * 95)), hat_, .002, True, into=KH, tone=(.75, 1.05))
rings([[on_hat(1.0, 2 * pi * j / 30)[0] + (V((cos(2 * pi * j / 30), sin(2 * pi * j / 30), 0)) * cos(b) + Z * sin(b)) * .0125 for b in [2 * pi * i / 5 for i in range(5)]] for j in range(30)], lin("b48f56"), hat_, closed=True, into=KH, bevel=0, tone=(.68, 1.12))
lathe(HAT + lean_ @ V((0, 0, HIGH - .062)), lean_ @ Z, ((0, .030), (.014, .026), (.026, .010)), lin("8a6b3f"), hat_, 9, into=KH)

tally("hat")

# ---- the end of his stole, over the right shoulder (on the two bones that once carried a plait) --------------------------------------------------
stole_ = lambda p: mix(mix(cloak_(p), {"plait_1": 1}, ramp(p.z, 1.60, 1.53)), {"plait_2": 1}, ramp(p.z, 1.51, 1.42))
way = spline([V((.088, -.020, 1.632)), V((.118, .050, 1.622)), PLAIT[0] + V((-.022, .046, .004)), PLAIT[1] + V((-.022, .026, 0)), V((.128, .196, 1.360)), PLAIT[2] + V((-.018, .014, -.02))], 3)
rows = []
for i, c in enumerate(way):
    d = (way[min(i + 1, len(way) - 1)] - way[max(i - 1, 0)]).normalized()
    side_ = (X - d * d.x + Y * .25).normalized()
    side_ = (side_ - d * side_.dot(d)).normalized()
    o = side_.cross(d)
    o = o if o.y + o.z > 0 else -o
    rows.append([(c + side_ * .033 * u + o * .006 * (1 - u * u), o) for u in (-1, -.35, .35, 1)])
KC = part("LK_KindCloak")
sheet(rows, robe(CREAM, .12), stole_, .007, False, into=KC, tone=(.82, 1.08))
for col, way_ in ((0, 1), (-1, -1)):
    strip([(r[col][0] + (r[way_][0] - r[col][0]).normalized() * .0055 + r[col][1] * .0022, r[col][1]) for r in rows], .008, None, GOLD, stole_, into=KC)
strip([(c + n * .0022 - (rows[-1][0][0] - rows[-2][0][0]).normalized() * .008, n) for c, n in rows[-1]], .010, None, GOLD, stole_, into=KC)
strip([(r[1 + i % 2][0] + r[1][1] * .0026, r[1][1]) for i, r in enumerate(rows[3:-4])], .0036, None, GOLD_DEEP, stole_, into=KC)
petals(rows[-3][1][0].lerp(rows[-3][2][0], .5) + rows[-3][1][1] * .0030, Z, rows[-3][1][1], .027, GOLD, stole_, into=KC)
for k in range(5):
    c = rows[-1][0][0].lerp(rows[-1][3][0], (k + .5) / 5)
    lathe(c + Z * .004, -Z + Y * .06, ((0, .0050), (.012, .0065), (.040, .0050)), ROPE_LIT if k % 2 else ROPE, stole_, 5, into=KC, tone=(.7, 1.1))
tally("stole")
# ---- pole and lantern -------------------------------------------------------------------------------------------------------------------------------
def crescent(place, wide, tint, weight, into, a0=184, a1=-40, n=13, veins=True):
    """The blade of the picture: bone-white steel, broad in the bend, a point at the end, gold run into its cracks. place(angle, radius off)."""
    loops, side_ = [], (place(90, 0) - place(100, 0)).cross(place(0, 0) - place(90, 0)).normalized()
    for t in steps(0, 1, n):
        a = lerp(a0, a1, t)
        w = wide * (.42 + .58 * sin(pi * clamp(t * 1.15 + .04)) ** .8) * (1 if t < .62 else max(.02, (1 - t) / .38) ** .62)
        inner, outer, ridge = place(a, -w * .42), place(a, w * .58), place(a, w * .22)
        loops.append([inner, ridge + side_ * w * .16, outer, ridge - side_ * w * .16])
    rings(loops, tint, weight, into=into, bevel=0, tone=(.80, 1.12), jitter=.02, smooth=False)
    if veins:
        for q in (1, -1):
            for path in (((172, .10), (150, -.05), (128, .20), (104, .02), (80, .24), (56, .08)), ((128, .20), (118, .42)), ((80, .24), (66, .44)), ((104, .02), (92, -.22))):
                strip([(place(a, wide * r) + side_ * q * wide * (.17 - .10 * abs(r - .22)), side_ * q) for a, r in path], [wide * .070] * (len(path) - 1) + [wide * .02], None, GOLD_LIT, weight, into=into)
BLADE, DARKWOOD = lin("e4dccf"), lin("4d3733")
P_, pole = part("LK_Pole"), only("pole")
grain_ = lambda c: (lambda p: c * (1 + .35 * noise.noise(V((p.x * 40, p.y * 5, p.z * 40)))))
up_ = lambda h: HOLD + UP_ * h
tube([up_(-POLE_DOWN), up_(-.5), up_(0), up_(.5), up_(POLE_UP - .06)], (.0165, .018, .0185, .018, .017), grain_(DARKWOOD), pole, n=10, into=P_, bevel=0, tone=(.62, 1.14))
for h, r in ((-POLE_DOWN + .05, .026), (-.62, .0235), (-.30, .0225), (.30, .0225), (.62, .0235), (POLE_UP - .20, .024)):
    lathe(up_(h), UP_, ((-.022, .018), (-.018, r), (-.006, r), (0, r * 1.22), (.006, r), (.018, r), (.022, .018)), worn(GOLD), pole, 9, into=P_, **metal)
for h0, h1 in ((-.13, .11), (.40, .56)):
    # Where his hands go it is wound with cord.
    for k in range(int((h1 - h0) / .034)):
        band(up_(h0 + k * .034), UP_ + FORE_ * .22, .015, .0215, .0145, ROPE * (.72 if k % 2 else .60), pole, 7, into=P_, bevel=0, tone=(.7, 1.1))
lathe(up_(-POLE_DOWN), -UP_, ((-.05, .022), (-.01, .028), (.02, .024), (.06, .010), (.075, .003)), worn(GOLD_DEEP), pole, 10, into=P_, **metal)
lathe(up_(POLE_UP - .10), UP_, ((0, .020), (.010, .034), (.035, .030), (.060, .026), (.080, .034), (.100, .030), (.112, .012)), worn(GOLD), pole, 10, into=P_, **metal)
crescent(lambda a, r: bow(a, CRESCENT + r), .098, BLADE, pole, P_)
hull([TOP + FORE_ * x + UP_ * y + PALM * z for x, y, z in ((-.02, -.03, .010), (-.02, .03, .010), (-.02, -.03, -.010), (-.02, .03, -.010), (-.105, .035, 0), (-.055, -.012, 0))], worn(GOLD), pole, into=P_, **metal)
band(bow(4, CRESCENT - .014), PALM, .010, .018, .005, GOLD_LIT, pole, 9, into=P_, bevel=0)
rope([bow(172) - UP_ * .05 - FORE_ * .02, bow(172) - UP_ * .09 - FORE_ * .035, bow(172) - UP_ * .19 - FORE_ * .040], .008, ROPE, pole, 4, into=P_)

tally("pole")
L_, lamp = part("LK_Lantern"), only("lamp")
def grand(top, tall, wide, weight, into):
    """His own lantern: eight tall panes in pointed arches, a dome with a small crown on it, a red tassel on either side."""
    at = lambda h: top - Z * tall * h
    ring = lambda h, r, n=8, spin=pi / 8: [at(h) + V((cos(2 * pi / n * k + spin), sin(2 * pi / n * k + spin), 0)) * wide * r for k in range(n)]
    brass, old = dict(tone=(.60, 1.18), edge=.2, jitter=.04, into=into, bevel=0), GOLD_DEEP.lerp(GOLD, .45)
    band(at(.022), PALM, wide * .10, wide * .19, wide * .045, GOLD_LIT, weight, 8, into=into, bevel=0)
    rings([ring(*q) for q in ((.040, .07), (.052, .17), (.070, .19), (.082, .10), (.100, .12), (.108, .30), (.128, .34), (.136, .24))], worn(GOLD_LIT), weight, **brass)
    for k in range(8):
        # The little crown.
        a = pi / 4 * k + pi / 8
        o, t_ = V((cos(a), sin(a), 0)), V((-sin(a), cos(a), 0))
        c = at(.112) + o * wide * .315
        fan([c + t_ * wide * .10, c - t_ * wide * .10, c + o * wide * .10 + Z * tall * (.075 if k % 2 else .050)], c + o * wide * .03 + Z * tall * .018, o, GOLD_LIT, weight, into=into)
    rings([ring(*q) for q in ((.120, .20), (.150, .44), (.185, .74), (.225, .93), (.262, 1.00), (.275, .84))], worn(INDIGO_DEEP * 1.25, 20), weight, smooth=False, **brass)
    rings([ring(*q) for q in ((.246, 1.02), (.252, 1.12), (.274, 1.14), (.290, 1.04), (.306, .94))], worn(GOLD_LIT), weight, **brass)
    rings([ring(*q) for q in ((.700, .78), (.712, .90), (.738, .96), (.756, .90), (.775, .70), (.815, .46), (.850, .36), (.870, .42), (.930, .50), (.985, .52), (1.0, .46))], worn(GOLD), weight, **brass)
    for k in range(8):
        a, b = pi / 4 * k + pi / 8, pi / 4 * (k + 1) + pi / 8
        o, p_ = V((cos(a), sin(a), 0)) * wide, V((cos(b), sin(b), 0)) * wide
        # A rib on the dome, a post between the panes, and the arch from post to post.
        strip([(at(h) + o * r, (o.normalized() + Z * .6).normalized()) for h, r in ((.140, .37), (.185, .765), (.225, .955), (.250, 1.02))], wide * .085, None, GOLD, weight, into=into)
        tube([at(h) + o * r for h, r in ((.290, .98), (.50, .95), (.715, .84))], [wide * .055] * 3, worn(old), weight, n=4, tone=(.6, 1.2), into=into, bevel=0)
        for u0, u1 in ((0, .5), (1, .5)):
            curve_ = [at(h) + o.lerp(p_, lerp(u0, u1, u)) * r for h, u, r in ((.455, .05, .965), (.385, .24, .985), (.325, 1., 1.03))]
            tube(curve_, [wide * .034, wide * .036, wide * .030], GOLD, weight, n=3, tone=(.6, 1.2), into=into, bevel=0)
    for q in (1, -1):
        s = lambda r, h: at(h) + FORE_FLAT * q * wide * r
        tube([s(*w) for w in ((1.02, .262), (1.26, .205), (1.50, .235), (1.52, .300), (1.40, .315))], [wide * .06, wide * .055, wide * .05, wide * .045, wide * .03], GOLD_LIT, weight, n=4, tone=(.6, 1.2), into=into, bevel=0)
        tube([s(1.50, .295), s(1.50, .420)], (wide * .02, wide * .02), GOLD, weight, n=3, into=into, bevel=0)
        ball(s(1.50, .350), wide * .085, GOLD_LIT, weight, 6, into=into)
        lathe(s(1.50, .405), -Z, ((0, wide * .05), (tall * .018, wide * .105), (tall * .040, wide * .10)), worn(GOLD), weight, 7, into=into, tone=(.6, 1.2))
        lathe(s(1.50, .440), -Z, ((0, wide * .085), (tall * .05, wide * .115), (tall * .215, wide * .145), (tall * .235, wide * .11)), lambda p: ROPE.lerp(ROPE_LIT, clamp(.55 + 2 * noise.noise(V((p.x * 150, p.y * 150, 0))))), weight, 7, into=into, tone=(.62, 1.15))
def burning(top, tall, wide, weight, into, light, flame):
    """What burns in it, a part of its own so that it can change: the glass, and a flame drawn on every pane."""
    at = lambda h: top - Z * tall * h
    ring = lambda h, r: [at(h) + V((cos(pi / 4 * k + pi / 8), sin(pi / 4 * k + pi / 8), 0)) * wide * r for k in range(8)]
    rings([ring(.285, .90), ring(.50, .905), ring(.715, .79)], GLOW, weight, into=into, smooth=False, **{**lit(light), "bevel": 0})
    for k in range(8):
        a = pi / 4 * (k + 1)
        o, t_ = V((cos(a), sin(a), 0)), V((-sin(a), cos(a), 0))
        lean = .05 if k % 2 else -.05
        on = lambda x, h: at(h) + o * wide * (lerp(.905, .79, clamp((h - .50) / .215)) * cos(pi / 8) + .012) + t_ * wide * x
        fan([on(-.13, .690), on(-.19, .625), on(-.10 + lean, .560), on(-.02 + lean * 2, .455), on(.07 + lean, .555), on(.18, .620), on(.12, .690)], on(0, .625), o, GLOW, weight, into=into, **{k_: v for k_, v in lit(flame).items()})
def cage(top, tall, wide, weight, into, light_into, light, marks=True, posts=True):
    """A six-sided glass lantern; what burns in it goes to another part, so that it can change."""
    at = lambda h: top - Z * tall * h
    six = lambda h, r, spin=0.: [at(h) + V((cos(pi / 3 * k + spin), sin(pi / 3 * k + spin), 0)) * wide * r for k in range(6)]
    rings([six(.30, .80), six(.42, .93), six(.62, .93), six(.80, .72)], GLOW, weight, into=light_into, bevel=0, smooth=False, **{k: v for k, v in lit(light).items()})
    brass = dict(tone=(.62, 1.16), edge=.2, jitter=.04)
    rings([six(.14, .16), six(.155, .42), six(.22, .72), six(.27, 1.18), six(.285, 1.18), six(.305, .86)], worn(INDIGO_DEEP * 1.2, 20), weight, into=into, bevel=0, smooth=False, **brass)
    rings([six(.262, 1.21), six(.272, 1.25), six(.292, 1.24), six(.300, 1.16)], worn(GOLD_LIT), weight, into=into, bevel=0, closed=False, **brass)
    rings([six(.785, .84), six(.80, .92), six(.84, .92), six(.87, .60), six(.93, .30), six(.955, .10)], worn(GOLD), weight, into=into, bevel=0, smooth=False, **brass)
    rings([six(.0, .06), six(.02, .16), six(.10, .20), six(.145, .20)], worn(GOLD), weight, into=into, bevel=0, **brass)
    for k in range(6):
        o = V((cos(pi / 3 * k), sin(pi / 3 * k), 0)) * wide
        tube([at(h) + o * r for h, r in (((.29, .86), (.42, 1.0), (.62, 1.0), (.80, .80)) if posts else ((.29, .86), (.52, 1.02), (.80, .80)))], [wide * .075] * (4 if posts else 3), worn(GOLD_DEEP.lerp(GOLD, .4)), weight, n=4, into=into, bevel=0, tone=(.6, 1.2))
        if posts:
            ball(at(.292) + o * 1.24, wide * .085, GOLD_LIT, weight, 6, into=into)
    if marks:
        rings([[at(h) + V((cos(pi / 3 * k), sin(pi / 3 * k), 0)) * wide * r for k in range(6)] for h, r in ((.505, .955), (.515, .985), (.530, .985), (.540, .955))], worn(GOLD_DEEP.lerp(GOLD, .4)), weight, into=into, bevel=0, caps=(False, False), smooth=False, **brass)
band(LINK, PALM, .008, .014, .0040, GOLD_LIT, only("chain"), 8, into=L_, bevel=0)
for k in range(5):
    c = LINK - Z * (.020 + .0235 * k)
    band(c, X if k % 2 else Y, .0075, .0130, .0034, worn(GOLD), only("chain"), 8, into=L_, bevel=0, squash=1.)
FORE_FLAT = V((FORE_.x, FORE_.y, 0)).normalized()
HANGS, HIGH_, WIDE_ = LINK - Z * (LINKS - .008), .430, .104                    # where the lantern begins, how tall and how wide it is
grand(HANGS, HIGH_, WIDE_, lamp, L_)
burning(HANGS, HIGH_, WIDE_, lamp, part("LK_KindLight"), "lamp_warm", "flame")
burning(HANGS, HIGH_, WIDE_, lamp, part("LK_FightLight"), "lamp", "ghost")
# The light that the chain pays out: at rest it is no longer than the last link, in a stroke it stretches from the chain to the lantern.
for a in (0, 2.1, 4.2):
    e = V((cos(a), sin(a), 0)) * .0075
    tube([LINK - Z * (LINKS - .012) + e, LINK - Z * (LINKS + .012) - e], (.0075, .0075), GLOW, lambda p: {"chain": 1} if p.z > LINK.z - LINKS else {"lamp": 1}, n=4, into=part("LK_FightLight"), **{**lit("echo"), "bevel": 0})
tally("lantern")
# The smallest lamp, on his breast, from the lower clasp's chain. In the fight it burns through his robe.
heart = only("heart")
for name, light in (("LK_KindLight", "heart_warm"), ("LK_FightLight", "heart")):
    into, big = part(name), 1. if light == "heart_warm" else 1.75
    lathe(HEART - Z * .046, -Z, ((0, .010 * big), (.012, .0205 * big), (.036, .0215 * big), (.052, .012 * big)), GLOW, heart, 8, into=into, **lit(light))
    for h, r in ((.034, .013), (.044, .017), (.099, .013)):
        lathe(HEART - Z * h, -Z, ((-.005, r * .7 * big), (0, r * big), (.005, r * .7 * big)), GOLD_LIT, heart, 9, into=into, tone=(.6, 1.2))
    tube([HEART + Z * .004, HEART - Z * .032], (.0030, .0030), GOLD_LIT, heart, n=5, into=into, bevel=0)
    for k in range(4):
        o = V((cos(pi / 2 * k + .78), sin(pi / 2 * k + .78), 0))
        tube([HEART - Z * h + o * r * big for h, r in ((.045, .015), (.066, .0225), (.099, .012))], (.0022,) * 3, GOLD, heart, n=4, into=into, bevel=0)
FL, BURNT = part("LK_FightLight"), []
for path in (((0, 1.385), (.030, 1.402), (.052, 1.388), (.086, 1.412), (.110, 1.40)), ((0, 1.385), (-.026, 1.408), (-.058, 1.400), (-.084, 1.432)), ((.0, 1.38), (.014, 1.34), (-.006, 1.300), (.016, 1.255), (.004, 1.20)), ((.014, 1.34), (.044, 1.318), (.060, 1.28)), ((-.006, 1.300), (-.040, 1.282), (-.052, 1.236)), ((-.026, 1.408), (-.030, 1.438), (-.046, 1.458)), ((.052, 1.388), (.060, 1.352))):
    out_ = lambda x: .0225 if abs(x) < .075 else .008
    m_last = len(path) - 1
    # Light needs dark round it, also where the pale collar runs: every crack lies in a burnt one.
    strip([ahead(x, z, out_(x) - .0030) for x, z in path], [.066 * (1 - .60 * i / m_last) for i in range(m_last + 1)], None, lin("170c2a"), trunk, into=BURNT)
    strip([ahead(x, z, out_(x)) for x, z in path], [.0260 * (1 - .75 * i / m_last) for i in range(m_last + 1)], None, GLOW, trunk, into=FL, **lit("heart"))
FC = part("LK_FightCloak")
fan([ahead(sin(a) * .070, 1.378 + cos(a) * .078, .0185)[0] for a in steps(0, 2 * pi, 10)[:-1]], ahead(0, 1.378, .0190)[0], Y, lin("170c2a"), trunk, into=BURNT)
own(BURNT, "breast")
FL.extend(BURNT)
flaps_from = len(FC)
for s, q in (("r", 1), ("l", -1)):
    # The flaps that he draws over it: two folds of the cloak that cross like a robe, torn off below. Inside they are pale and lit.
    w, rows = only(f"flap_{s}"), []
    m = 8
    for t in steps(0, 1, 6):
        row = []
        for u in steps(0, 1, m):
            top = 1.578 - .150 * u ** .8                                 # from the shoulder down to where they cross
            low = 1.250 - .130 * u + (.034 if round(u * m) % 2 else -.030)
            z = lerp(top, low, t)
            x = lerp(.150 + .012 * t, -.066 if q > 0 else -.040, u) + .030 * sin(pi * t) * (1 - u)
            c, n = ahead(clamp(x, -.150, .150), min(z, 1.575), .026 + .008 * (q > 0) + .010 * sin(u * 15 - t * 3) * (.3 + t) + .012 * t)
            row.append((V((q * (max(x, c.x) if x > .14 else c.x), c.y, z)), V((q * n.x, n.y, n.z))))
        rows.append(row)
    def fold_(p, q=q):
        k = sin((q * p.x + .04) * 62 + (p.z - 1.4) * 9)
        c = (INDIGO * .95).lerp(INDIGO_LIT * .80, clamp(k)) if k > 0 else (INDIGO * .95).lerp(INDIGO_DEEP * .55, clamp(-k * 1.3))
        return c.lerp(VIOLET_ * .9, clamp((1.27 - p.z) / .16) * .75)
    sheet(rows, fold_, w, .010, False, into=FC, tone=(.76, 1.10), jitter=.02)
    sheet([[(c - n * .0115, -n) for c, n in r_] for r_ in rows], lambda p: lin("4a3a86").lerp(lin("9a86d6"), clamp((1.36 - p.z) / .20)), w, .002, False, into=FC, tone=(.85, 1.05))
    edge_ = [[(r_[k][0].lerp(r_[k - 1][0], f) + r_[k][1] * h, r_[k][1]) for k, f, h in ((-1, -.12, .0035), (-1, .5, .0050), (-2, .0, .0050), (-2, .75, .0035))] for r_ in rows]
    sheet(edge_, robe(CREAM, .12), w, .004, False, into=FC, tone=(.82, 1.06))
    for k, wide in ((0, .0085), (3, .0070)):
        strip([(r_[k][0] + r_[k][1] * .0016, r_[k][1]) for r_ in edge_], wide, None, GOLD, w, into=FC)
    strip([(a[0].lerp(b[0], t) + a[1] * .0014, a[1]) for r0, r1 in zip(edge_, edge_[1:]) for a, b, t in ((r0[1], r1[1], 0), (r0[2], r1[2], .5))], .0036, None, GOLD_DEEP, w, into=FC)
    strip([(c + n * .002 - Z * .008, n) for c, n in rows[0]], .011, None, GOLD_DEEP, w, into=FC)

own(FC[flaps_from:], "flaps")
tally("heart, flaps")
# ---- the small lamp he hangs up for somebody -----------------------------------------------------------------------------------------------------------
S_ = part("LK_SmallLamp")
small = only("small")
tube([SMALL + V((cos(a) * .040, 0, sin(a) * .040 - .035)) for a in steps(0, pi, 8)], (.0045,) * 9, GOLD, small, n=5, into=S_, bevel=0)
cage(SMALL - Z * .045, .22, .058, small, S_, S_, "small_light", marks=False, posts=False)

tally("small lamp")
# ---- the two hooks that are left of the pole --------------------------------------------------------------------------------------------------------------------
HO = part("LK_Hooks")
for s, q in (("r", 1), ("l", -1)):
    w = only(f"hook_{s}")
    g, u, f, n = m_(HOLD, q), m_(UP_, q), m_(FORE_, q), m_(PALM, q)
    tube([g - u * .15, g, g + u * .17], (.0165, .0175, .0165), grain_(DARKWOOD), w, n=9, into=HO, bevel=0, tone=(.62, 1.14))
    for k in range(6):
        band(g + u * (-.082 + .034 * k), u + f * .22, .014, .0215, .0145, ROPE * (.72 if k % 2 else .60), w, 7, into=HO, bevel=0, tone=(.7, 1.1))
    lathe(g + u * .145, u, ((0, .018), (.010, .030), (.030, .026), (.055, .024), (.070, .031), (.085, .026)), worn(GOLD), w, 9, into=HO, **metal)
    lathe(g - u * .150, -u, ((-.02, .020), (0, .025), (.020, .022), (.030, .010)), worn(GOLD), w, 8, into=HO, **metal)
    R = .205
    mid = g + u * .215 + f * R
    crescent(lambda a, r, mid=mid, u=u, f=f, R=R: mid + (f * cos(radians(a)) + u * sin(radians(a))) * (R + r), .138, BLADE, w, HO, a0=188, a1=-14)
    hull([g + u * (.215 + y) + f * x + n * z for x, y, z in ((.01, -.03, .011), (.01, .03, .011), (.01, -.03, -.011), (.01, .03, -.011), (-.085, .050, 0), (-.04, -.012, 0))], worn(GOLD), w, into=HO, **metal)
    for k in range(6):
        band(g - u * (.190 + .024 * k), f if k % 2 else n, .0085, .0145, .0038, worn(GOLD), w, 8, into=HO, bevel=0)

tally("hooks")
# ---- the half-mended crown -----------------------------------------------------------------------------------------------------------------------------------------------
CR, CL = part("LK_Crown"), part("LK_CrownLight")
OLDGOLD, PEARL, STONE = lin("d4a350"), lin("efe6f6"), lin("8d5cf0")
def ring_at(deg, r=0., h=0.):
    a = radians(deg)
    return CROWN + V((sin(a) * (CROWN_R + r), cos(a) * (CROWN_R + r), h))
def petal(deg, low, tall, wide, lean, w, tint=None):
    """A gold petal that stands on the hoop: a keel in the middle, a point at the end. lean: degrees to the side."""
    o = (ring_at(deg, 1) - ring_at(deg)).normalized()
    s, l = o.cross(Z), radians(lean)
    up = (Z * cos(l) + s * sin(l)).normalized()
    side_ = (s * cos(l) - Z * sin(l)).normalized()
    base, loops = ring_at(deg, .004, low), []
    for h, k in ((0, .34), (.16, .80), (.36, 1.0), (.62, .70), (.84, .28), (1.0, .02)):
        c = base + up * tall * h + o * tall * (.10 * sin(pi * h) - .09 * h * h)
        loops.append([c + side_ * wide * k, c + o * wide * .42 * k, c - side_ * wide * k, c - o * wide * .16 * k])
    rings(loops, tint or worn(OLDGOLD, 25), w, into=CR, bevel=0, tone=(.60, 1.22), smooth=False, jitter=.05)
for i in range(6):
    w = only(f"crown_{i + 1}")
    mid = 30 + 60 * i
    cut0, cut1 = 24 + random.uniform(-3, 2), 24 + random.uniform(-3, 2)
    angles = steps(mid - cut0, mid + cut1, 8)
    loops = []
    for k, a in enumerate(angles):
        # A broad hoop with a raised rim above and below, broken off unevenly.
        skew = lambda h: (2.2 * sin(h * 110 + i)) * (1 if k == 0 else -1 if k == len(angles) - 1 else 0)
        loops.append([ring_at(a + skew(h), r, h) for h, r in ((-.034, -.006), (-.034, .009), (-.024, .009), (-.021, .004), (.021, .004), (.024, .009), (.034, .009), (.034, -.006))])
    rings(loops, worn(OLDGOLD, 25), w, into=CR, bevel=0, tone=(.60, 1.20), smooth=False, jitter=.05)
    strip([(ring_at(a, .0055, .013 if k % 2 else -.013), (ring_at(a, 1) - ring_at(a)).normalized()) for k, a in enumerate(steps(mid - cut0 + 3, mid + cut1 - 3, 9))], .0050, None, GOLD_DEEP, w, into=CR)
    tall = (.205, .175, .225, .165, .215, .185)[i]
    petal(mid, .010, tall, .0300, 0, w)
    for q in (1, -1):
        petal(mid + q * 3.0, .008, tall * .60, .0225, q * 34, w)
        petal(mid + q * (cut1 if q > 0 else cut0) * .74, .026, tall * .44, .0125, q * 6, w)
    petal(mid, .000, -.055, .0170, 0, w)
    o = (ring_at(mid, 1) - ring_at(mid)).normalized()
    s = o.cross(Z)
    c = ring_at(mid, .017, .006)
    hull([c + s * .0175, c - s * .0175, c + Z * .027, c - Z * .027, c + o * .013, c - o * .010], STONE, w, into=CR, bevel=.0015, tone=(.80, 1.30), smooth=False)
    for q, cut in ((-1, cut0), (1, cut1)):
        # Violet crystal grows out of the breaks.
        for k in range(3):
            c = ring_at(mid + q * (cut - .5), random.uniform(-.003, .007), (-.022, .003, .024)[k])
            t_ = (ring_at(mid + q * (cut + 4)) - ring_at(mid + q * cut)).normalized()
            way_ = (t_ + V((random.uniform(-.4, .4), random.uniform(-.4, .4), (-.5, .05, .55)[k]))).normalized()
            x_ = way_.cross(o).normalized()
            hull([c + x_ * .0075, c - x_ * .0075, c + o * .0075, c - o * .0065, c + way_ * random.uniform(.020, .034)], GLOW, w, into=CL, **{**lit("crown_light"), "bevel": 0})
    # Violet light where the next piece ought to join: it stretches as they part.
    a0, a1 = mid + cut1 - 2, mid + 60 - 24 + 2
    nxt = f"crown_{(i + 1) % 6 + 1}"
    seam = lambda p, a0=a0, a1=a1, w0=f"crown_{i + 1}", w1=nxt: (lambda t: mix({w0: 1}, {w1: 1}, t))(((math.degrees(math.atan2(p.x - CROWN.x, p.y - CROWN.y)) - a0 + 180) % 360 - 180) / (a1 - a0))
    for h0, amp, r in ((.022, .014, .0062), (-.016, -.012, .0075)):
        tube([ring_at(lerp(a0, a1, t), .012 * sin(t * 9 + i), h0 + amp * sin(t * 2 * pi + i)) for t in steps(0, 1, 4)], (r * .5, r * 1.3, r * .8, r * 1.4, r * .4), GLOW, seam, n=3, into=CL, **{**lit("crown_light"), "bevel": 0})
    for k in range(2):
        c = ring_at(lerp(a0, a1, .3 + .4 * k) + random.uniform(-3, 3), random.uniform(.02, .055), random.uniform(-.07, .10))
        hull([c + V((random.uniform(-1, 1), random.uniform(-1, 1), random.uniform(-1, 1))).normalized() * .017 for _ in range(5)] + [c + Z * .034], PEARL if k else GLOW, only(f"crown_{i + 1}"), into=CR if k else CL, **(dict(bevel=0, smooth=False) if k else {**lit("crown_light"), "bevel": 0}))

own(CR, "crown")
own(L_, "lantern")
own(S_, "small")
own(KC + FC, "cloak")
darker_below(BODY + KC + FC)
tally("crown")
# ---- all of it ----
PARTS_ALL = {"LK_Body": BODY, **PARTS}
# A head a touch larger than life: from the game's height it has to be somebody.
for key, objects in PARTS_ALL.items():
    for o in objects:
        names = {g.index: g.name for g in o.vertex_groups}
        for v in o.data.vertices:
            k = sum(g.weight for g in v.groups if names[g.group] in ("head", "hat"))
            if k:
                v.co = V(v.co).lerp(V((0, -.012, 1.690)) + (V(v.co) - V((0, -.012, 1.690))) * BIG, k)
