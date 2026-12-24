"""The man himself: bones, face, hair, clothes, both cloaks. Run by build.py; not a script of its own."""
# ---- colours, picked from the picture -----------------------------------------------------------------------------------------
SKIN, SKIN_LIT, SKIN_DEEP = lin("c08a5c"), lin("d9a674"), lin("8a5638")
GREY, GREY_LIT, GREY_DEEP = lin("918a92"), lin("c9c3c2"), lin("5d5667")
BEARD, BEARD_LIT, BROW = lin("918989"), lin("c2bab5"), lin("4a4046")
INK, LIP = lin("241b26"), lin("9a5a48")
INDIGO, INDIGO_LIT, INDIGO_DEEP = lin("3a3070"), lin("564990"), lin("241d48")
NAVY, NAVY_LIT, PLUM = lin("2f2b5c"), lin("423d7c"), lin("4a2f5e")
CREAM, CREAM_OLD, GOLD, GOLD_LIT, GOLD_DEEP = lin("e6dccb"), lin("b9ab98"), lin("c99a45"), lin("f1d28a"), lin("84602c")
ROPE, ROPE_LIT, LEATHER, LEATHER_LIT = lin("7c2f3a"), lin("a5484a"), lin("3d2a2c"), lin("5a3d38")
SAGE, WHITE_, STUBBLE = lin("a9b08c"), lin("f2ecdf"), lin("8f7468")
VIOLET_, VIOLET_LIT = lin("7a45d8"), lin("c7a2ff")

# ---- bones ----------------------------------------------------------------------------------------------------------------------
m_ = lambda v, q: V((v.x * q, v.y, v.z))
SHO, ELB, WRI = V((.205, -.010, 1.515)), V((.352, -.030, 1.243)), V((.455, .035, .996))
HIP, KNE, ANK, BALL, TOE = V((.098, 0, .965)), V((.112, .022, .525)), V((.120, -.020, .095)), V((.128, .105, .030)), V((.134, .195, .024))
ALONG = (WRI - ELB).normalized()                                     # down the forearm, over the back of the hand
PALM = (V((-1, 0, 0)) + ALONG * ALONG.x).normalized()                # where the palm looks
THUMB = PALM.cross(ALONG).normalized()
THUMB = THUMB if THUMB.y > 0 else -THUMB
KNUCKLE, JOINT_ = WRI + ALONG * .092, WRI + ALONG * .134
GRIP = WRI + ALONG * .084 + PALM * .031                              # what his right hand holds runs through here along THUMB
NAPE = V((0, -.122, 1.735))
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("hips", (0, 0, 1.0), (0, 0, 1.12), "root"), ("spine", (0, 0, 1.12), (0, 0, 1.28), "hips"), ("chest", (0, 0, 1.28), (0, 0, 1.52), "spine"),
         ("neck", (0, -.012, 1.565), (0, 0, 1.675), "chest"), ("head", (0, 0, 1.675), (0, 0, 1.92), "neck"), ("hat", (0, -.02, 1.93), (0, -.05, 2.08), "head")]
BRAID = [NAPE, V((0, -.150, 1.585)), V((0, -.165, 1.425)), V((0, -.170, 1.265))]
bones += [(f"braid_{i + 1}", BRAID[i], BRAID[i + 1], "head" if i == 0 else f"braid_{i}") for i in range(3)]
for s, q in (("r", 1), ("l", -1)):
    bones += [(f"shoulder_{s}", m_(V((.035, 0, 1.49)), q), m_(SHO, q), "chest"), (f"arm_{s}", m_(SHO, q), m_(ELB, q), f"shoulder_{s}"), (f"fore_{s}", m_(ELB, q), m_(WRI, q), f"arm_{s}"),
              (f"hand_{s}", m_(WRI, q), m_(KNUCKLE, q), f"fore_{s}"), (f"fing_{s}", m_(KNUCKLE, q), m_(JOINT_, q), f"hand_{s}"), (f"tip_{s}", m_(JOINT_, q), m_(JOINT_ + ALONG * .045, q), f"fing_{s}"),
              (f"thumb_{s}", m_(WRI + ALONG * .030 + THUMB * .026, q), m_(WRI + ALONG * .078 + THUMB * .050 + PALM * .012, q), f"hand_{s}"),
              (f"leg_{s}", m_(HIP, q), m_(KNE, q), "hips"), (f"shin_{s}", m_(KNE, q), m_(ANK, q), f"leg_{s}"), (f"foot_{s}", m_(ANK, q), m_(BALL, q), f"shin_{s}"), (f"toe_{s}", m_(BALL, q), m_(TOE, q), f"foot_{s}")]

def cloak_at(a, z):
    """The cloak over his shoulders and arms at an angle (0 ahead, 90 his right, 180 behind) and a height: point and which way is out."""
    levels = ((1.612, .090, .082, -.022), (1.596, .140, .108, -.022), (1.572, .214, .134, -.020), (1.530, .272, .156, -.018), (1.46, .306, .176, -.016), (1.32, .334, .200, -.018),
              (1.12, .366, .236, -.028), (.86, .412, .290, -.044), (.60, .468, .352, -.064), (.34, .528, .420, -.086))
    for (z0, *u), (z1, *w) in zip(levels, levels[1:]):
        if z >= z1 or z1 == levels[-1][0]:
            t = clamp((z0 - z) / (z0 - z1), -.5, 1.4)
            rx, ry, cy = (lerp(i, j, t) for i, j in zip(u, w))
            slope = math.atan2((w[0] - u[0]) + (w[1] - u[1]), 2 * (z0 - z1))
            break
    r = radians(a)
    c = V((sin(r) * rx, cy + cos(r) * ry, z))
    n = V((sin(r) * ry, cos(r) * rx, 0)).normalized()
    return c, (n * cos(slope) + Z * sin(slope)).normalized()
CHAINS = {f"{k}_{s}": a * q for s, q in (("r", 1), ("l", -1)) for k, a in (("cf", 62), ("cs", 104), ("cb", 156))}
for n, a in CHAINS.items():
    at = [cloak_at(a, z)[0] for z in (1.16, .78, .38)]
    bones += [(f"{n}1", at[0], at[1], "chest"), (f"{n}2", at[1], at[2], f"{n}1")]
BIG = 1.085                                                              # how much larger the head is than its bones say
MASK, HEART = V((-.118, .150, 1.035)), V((.0, .148, 1.452))
bones += [("mask", MASK, MASK - Z * .16, "hips"), ("tassel", V((-.030, .158, 1.045)), V((-.030, .165, .82)), "hips"), ("heart", HEART, HEART - Z * .10, "chest")]
# A plait over his right shoulder (the kind one's), and two flaps of cloak that shut over the breast (the other one's).
PLAIT = [V((.162, .050, 1.590)), V((.158, .150, 1.480)), V((.146, .196, 1.250))]
bones += [("plait_1", PLAIT[0], PLAIT[1], "chest"), ("plait_2", PLAIT[1], PLAIT[2], "plait_1")]
for s, q in (("r", 1), ("l", -1)):
    bones += [(f"flap_{s}", V((q * .172, .070, 1.500)), V((q * .172, .070, 1.300)), "chest")]
# His things: the pole through his right fist, two links that carry the lantern, the hooks, a small lamp, the crown.
HOLD, UP_, FORE_ = GRIP, THUMB, ALONG                                # along the pole, and to the side its crescent looks
POLE_UP, POLE_DOWN, CRESCENT = 1.02, 1.02, .175                      # how much of the pole is over and under his right hand
TOP = HOLD + UP_ * POLE_UP
bow = lambda a, r=CRESCENT: TOP + FORE_ * CRESCENT + (FORE_ * cos(radians(a)) + UP_ * sin(radians(a))) * r
LINK = bow(4, CRESCENT - .012)
LINKS, LAMP_TALL = .135, .40
bones += [("pole", HOLD, HOLD + UP_ * .25, "hand_r"), ("chain", LINK, LINK - Z * LINKS, "pole"), ("lamp", LINK - Z * LINKS, LINK - Z * (LINKS + LAMP_TALL), "chain"),
          ("hook_r", HOLD, HOLD + UP_ * .22, "hand_r"), ("hook_l", m_(HOLD, -1), m_(HOLD + UP_ * .22, -1), "hand_l")]
CROWN, CROWN_R = V((0, -.010, 2.120)), .250
bones += [("crown", CROWN, CROWN + Z * .12, "chest")]
for i in range(6):
    a = radians(30 + 60 * i)
    c = CROWN + V((sin(a), cos(a), 0)) * CROWN_R
    bones += [(f"crown_{i + 1}", c, c + Z * .12, "crown")]
SMALL = m_(GRIP, -1)
bones += [("small", SMALL, SMALL - Z * .30, "hand_l")]
rig = skeleton(bones)

# ---- how cloth and skin go with the bones ---------------------------------------------------------------------------------------------
head, hips, chest = only("head"), only("hips"), only("chest")
side_of = lambda p: "r" if p.x > 0 else "l"
def trunk(p):
    w = mix({"hips": 1}, {"spine": 1}, ramp(p.z, 1.04, 1.16))
    return mix(w, {"chest": 1}, ramp(p.z, 1.20, 1.34))
def sleeve(p):
    s = side_of(p)
    q = V((abs(p.x), p.y, p.z))
    along = (q - SHO).dot((ELB - SHO).normalized())
    w = mix({"chest": .35, f"shoulder_{s}": .65}, {f"arm_{s}": 1}, ramp(along, -.05, .05))
    return mix(w, {f"fore_{s}": 1}, ramp((q - ELB).dot((ALONG + (ELB - SHO).normalized()).normalized()), -.045, .045))
def leg_(p):
    s = side_of(p)
    w = mix({f"shin_{s}": 1}, {f"leg_{s}": 1}, ramp(p.z, .45, .60))
    return mix(w, {"hips": 1}, ramp(p.z, .78, .98) * (1 if abs(p.x) > .05 else 1.2))
def skirt_(p):
    """Panels from the belt: they go with the hips, and lower down with whichever leg is nearer."""
    k = clamp(p.x / .11, -1, 1)
    low = {"hips": .30, "leg_r": .35 * (1 + k), "leg_l": .35 * (1 - k)}
    return mix(low, {"hips": 1}, ramp(p.z, .74, 1.0))
def boot(p):
    s = side_of(p)
    w = mix({f"foot_{s}": 1}, {f"toe_{s}": 1}, ramp(p.y, .075, .135))
    return mix(w, {f"shin_{s}": 1}, ramp(p.z, .085, .150))
def turned(p):
    return math.degrees(math.atan2(p.x, p.y + .02))
def cloak_(p):
    """Over the shoulders with the arms, below them on six chains that hang."""
    a, x = turned(p), abs(p.x)
    s = side_of(p)
    over = mix({"chest": 1}, {f"shoulder_{s}": .35, f"arm_{s}": .65}, ramp(x, .10, .25) * clamp(1.25 - abs(abs(a) - 90) / 90))
    parts, near = {}, sorted((abs((a - c + 180) % 360 - 180), n) for n, c in CHAINS.items())[:2]
    whole = sum(1 / (d + 4) ** 1.6 for d, _ in near)
    low = ramp(p.z, .86, .70)
    for d, n in near:
        k = 1 / (d + 4) ** 1.6 / whole
        parts[n + "1"], parts[n + "2"] = k * (1 - clamp(low)), k * clamp(low)
    return mix({k: v for k, v in parts.items() if v > .001}, over, ramp(p.z, 1.00, 1.22))

# ---- the face --------------------------------------------------------------------------------------------------------------------------------
def skull(p):
    x = V((abs(p.x), p.y, p.z))
    d = egg(x, (0, -.014, 1.832), (.092, .113, .112))
    d = melt(d, egg(x, (0, .032, 1.764), (.066, .074, .098)), .040)
    d = melt(d, pill(x, (.060, -.008, 1.742), (.024, .072, 1.686), .0165, .0165), .030)
    d = melt(d, pill(x, (0, .086, 1.682), (.013, .083, 1.680), .016, .014), .018)
    d = melt(d, egg(x, (.050, .066, 1.773), (.021, .023, .014)), .024)
    d = -melt(-d, egg(x, (.069, .072, 1.738), (.020, .026, .022)), .030)
    d = melt(d, pill(x, (.012, .094, 1.8135), (.048, .076, 1.8175), .0105, .0095), .016)
    # Eyes lie back under the brow.
    d = -melt(-d, egg(x, (.0335, .111, 1.795), (.020, .017, .0125)), .016)
    d = melt(d, pill(x, (0, .094, 1.808), (0, .118, 1.760), .0062, .0082), .014)
    d = melt(d, egg(x, (0, .1185, 1.7565), (.0108, .0140, .0096)), .008)
    d = melt(d, egg(x, (.0118, .106, 1.7545), (.0074, .011, .0070)), .006)
    d = melt(d, egg(x, (0, .089, 1.729), (.026, .013, .015)), .016)
    d = melt(d, pill(x, (0, .1005, 1.7255), (.017, .092, 1.7245), .0040, .0026), .006)
    d = melt(d, pill(x, (0, .0995, 1.7170), (.014, .092, 1.7185), .0052, .0030), .006)
    d = -melt(-d, pill(x, (.0, .110, 1.7215), (.022, .099, 1.7230), .0012, .0008), .003)
    return d
def outward(p, e=.0012):
    g = V((skull(p + X * e) - skull(p - X * e), skull(p + Y * e) - skull(p - Y * e), skull(p + Z * e) - skull(p - Z * e)))
    return g.normalized()
def face_at(x, z, out=.0009):
    p = trace(skull, (x, .22, z), (0, -1, 0), .3)
    n = outward(p)
    return p + n * out, n
def skin(p):
    """Painted like the drawing: lit planes, a warm shade under cheek, brow and jaw, the beard's shadow round the mouth."""
    c = SKIN.lerp(SKIN_LIT, clamp((p.z - 1.74) / .12) * .55)
    x = abs(p.x)
    c = c.lerp(SKIN_DEEP, .42 * clamp(1 - abs(x - .036) / .026) * clamp(1 - abs(p.z - 1.798) / .014) * (p.y > .06))
    c = c.lerp(SKIN_DEEP, .40 * clamp((x - .040) / .022) * clamp(1 - abs(p.z - (1.742 + (x - .05) * .5)) / .018) * (p.y > .02))
    c = c.lerp(STUBBLE, .50 * clamp((1.716 - p.z) / .018) * clamp((p.y - .015) / .05))
    c = c.lerp(SKIN_DEEP, .85 * clamp((1.681 - p.z) / .010))
    return c
CENTRE = V((0, .012, 1.782))
half = [0, 2.5, 5, 7.5, 10, 13.5, 17, 21, 25, 30, 36, 43, 52, 64, 80, 105, 140, 180]
around = [-a for a in half[1:-1]][::-1] + half
rise = [86, 55, 35, 26, 21, 17.5, 15, 12.5, 10, 7.5, 5, 2.5, 0, -2.5, -5, -7.5, -10, -12.5, -15, -17.5, -20, -22.5, -25, -27.5, -30, -32.5, -35, -38.5, -43, -50, -58]
loops = []
for e in rise:
    row = []
    for a in around:
        d = V((sin(radians(a)) * cos(radians(e)), cos(radians(a)) * cos(radians(e)), sin(radians(e))))
        row.append(trace(skull, CENTRE + d * .24, -d, .3))
    loops.append(row)
rings(loops, skin, head, bevel=0, tone=(.97, 1.03), jitter=0, edge=0)
for q in (1, -1):
    # Ears: a rim, a hollow, a gold drop.
    E = V((q * .087, -.012, 1.782))
    rim = [E + V((q * x, y, z)) for x, y, z in ((.004, .012, .026), (.013, .004, .033), (.019, -.010, .031), (.021, -.019, .016), (.017, -.018, -.002), (.010, -.010, -.018), (.005, .002, -.030), (.001, .009, -.024))]
    hull(rim + [p - V((q * .012, -.003, 0)) for p in rim], SKIN, head, bevel=.0025, tone=(.86, 1.05), edge=.04)
    fan([E + V((q * (x + .0025), y, z)) for x, y, z in ((.010, .006, .020), (.017, -.008, .021), (.0175, -.012, .006), (.012, -.006, -.010), (.007, .003, -.012))], E + V((q * .0145, -.002, .006)), (q, .3, 0), SKIN_DEEP * .9, head)
    ball(E + V((q * .006, .004, -.038)), .0062, GOLD_LIT, head, 7)
tube([(0, -.012, 1.52), (0, -.010, 1.60), (0, .004, 1.72)], (.066, .057, .058), lambda p: (SKIN * .90).lerp(SKIN_DEEP * .55, clamp((p.z - 1.600) / .055) * clamp(.5 + p.y / .05)), lambda p: mix(mix({"chest": 1}, {"neck": 1}, ramp(p.z, 1.54, 1.60)), {"head": 1}, ramp(p.z, 1.63, 1.70)), n=14, bevel=0, tone=(.80, 1.02), jitter=0)

def on_face(points, tint, out, into=None, **kw):
    """A flat painted shape on the face, given as (x, z) from his middle; done for both sides unless told otherwise."""
    for q in (1, -1):
        rim = [face_at(q * x, z, out)[0] for x, z in points]
        cx, cz = sum(x for x, _ in points) / len(points), sum(z for _, z in points) / len(points)
        c, n = face_at(q * cx, cz, out)
        fan(rim, c, n, tint, head, into=into, **kw)
def line_on(points, wide, tint, out, into=None, twice=True, n=4, **kw):
    for q in ((1, -1) if twice else (1,)):
        flat = spline([(x, 0, z) for x, z in points], n)
        path = [face_at(q * p.x, p.z, out) for p in flat]
        w = [lerp(wide[int(i * (len(wide) - 1) / (len(path) - 1) - 1e-6)], wide[min(len(wide) - 1, int(i * (len(wide) - 1) / (len(path) - 1) - 1e-6) + 1)], (i * (len(wide) - 1) / (len(path) - 1)) % 1 if i < len(path) - 1 else 1) for i in range(len(path))]
        strip(path, w, None, tint, head, into=into, **kw)
def eye(kind):
    """Kind: a little narrowed by a smile that is just going. Not kind: open, and lit from inside."""
    into = part("LK_KindFace" if kind else "LK_FightFace")
    top, low, tilt = (.0078, .0048, -.0014) if kind else (.0074, .0050, -.0008)
    X0, Z0, half_ = .0342, 1.7940, .0186
    up = lambda u: Z0 + tilt * u + top * (1 - abs(u) ** 2.3) * (1 - .18 * u)
    dn = lambda u: Z0 + tilt * u - low * (1 - abs(u) ** 2.0)
    us = steps(-1, 1, 8)
    ring = [(X0 + half_ * u, up(u)) for u in us] + [(X0 + half_ * u, dn(u)) for u in us[::-1][1:-1]]
    on_face(ring, WHITE_ * (1.0 if kind else .55), .0010, into)
    iris = []
    for k in range(14):
        a = 2 * pi * k / 14
        u = (cos(a) * .0078 - .0014) / half_
        z = Z0 + .0014 + sin(a) * .0080
        iris.append((X0 + half_ * u, max(dn(u) + .0002, min(up(u) - .0002, z))))
    if kind:
        on_face(iris, lin("4a3026"), .0021, into)
        on_face([(X0 - .0014 + cos(a) * .0037, Z0 + .0013 + sin(a) * .0037) for a in steps(0, 2 * pi, 8)[:-1]], INK * .6, .0026, into)
        on_face([(X0 + .0018 + cos(a) * .0020, Z0 + .0040 + sin(a) * .0017) for a in steps(0, 2 * pi, 6)[:-1]], V((1, 1, 1)), .0031, into)
    else:
        on_face(iris, GLOW, .0024, into, **lit("echo"))
    line_on([(X0 - half_ - .0012, Z0 - tilt - .0012), (X0 - half_ * .5, up(-.5) + .0006), (X0 + half_ * .2, up(.2) + .0008), (X0 + half_ + .0036, up(1) + .0006)], (.0014, .0030, .0032, .0012), INK, .0032, into)
    line_on([(X0 - half_ * .55, dn(-.55) - .0004), (X0 + half_ * .2, dn(.2) - .0005), (X0 + half_ * .92, dn(.92) - .0002)], (.0005, .0012, .0008), SKIN_DEEP * .55, .0018, into)
    line_on([(X0 - half_ * .85, up(-.6) + .0052), (X0, up(0) + .0050), (X0 + half_ * 1.05, up(.9) + .0052)], (.0006, .0012, .0006), SKIN_DEEP * .75, .0014, into)
    if kind:
        for dz, x1 in ((.0030, .0100), (-.0012, .0112), (-.0052, .0092)):
            line_on([(X0 + half_ + .0060, Z0 + dz * .55), (X0 + half_ + x1, Z0 + dz * 1.4)], (.0011, .0004), SKIN_DEEP * .8, .0014, into, n=2)
        line_on([(X0 - .012, Z0 - .0128), (X0 + .001, Z0 - .0150), (X0 + .013, Z0 - .0125)], (.0004, .0010, .0004), SKIN_DEEP * .9, .0014, into)
        brow = [(.0105, 1.8205), (.021, 1.8238), (.036, 1.8232), (.050, 1.8172), (.0615, 1.8070)]
    else:
        brow = [(.0098, 1.8165), (.020, 1.8198), (.036, 1.8215), (.050, 1.8180), (.0612, 1.8095)]
        line_on([(.0060, 1.8130), (.0070, 1.8210)], (.0014, .0005), SKIN_DEEP * .7, .0014, into, n=2)
    for q in (1, -1):
        # Thick black brows, with a body to them.
        flat = spline([(x, 0, z) for x, z in brow], 4)
        rows = []
        for i, p in enumerate(flat):
            t = i / (len(flat) - 1)
            w = .0052 * (1 - .15 * t) * (sin(pi * (.16 + .84 * t) ** .8) ** .55) + .0004
            row = [face_at(q * p.x, p.z + w * v, o) for v, o in ((-1, .0006), (-.3, .0032), (.5, .0030), (1, .0006))]
            rows.append([(c, n) for c, n in row][::q])
        sheet(rows, BROW, head, .0015, False, into=into, tone=(.80, 1.12), jitter=.03)
eye(True)
eye(False)
# The drawing's hard shadows: beside and under the nose, below the cheekbone, under the lip.
for q in (1, -1):
    fan([face_at(q * x, z, .0010)[0] for x, z in ((.0025, 1.7490), (.0085, 1.7470), (.0150, 1.7510), (.0165, 1.7555), (.0120, 1.7500), (.0060, 1.7500))], face_at(q * .0095, 1.7492, .0011)[0], Y, SKIN_DEEP * .55, head)
fan([face_at(x, z, .0010)[0] for x, z in ((.0062, 1.8030), (.0105, 1.7930), (.0125, 1.7760), (.0170, 1.7630), (.0105, 1.7600), (.0078, 1.7740), (.0060, 1.7900))], face_at(.0092, 1.7790, .0011)[0], Y, SKIN_DEEP * 1.05, head)
for q in (1, -1):
    fan([face_at(q * x, z, .0010)[0] for x, z in ((.0800, 1.7600), (.0700, 1.7560), (.0560, 1.7440), (.0480, 1.7300), (.0540, 1.7270), (.0640, 1.7330), (.0740, 1.7420))], face_at(q * .0640, 1.7430, .0011)[0], V((q, 1, 0)), SKIN.lerp(SKIN_DEEP, .30), head)
# Mouth: closed, a line that has smiled often and doesn't now.
line_on([(-.0215, 1.7224), (-.010, 1.7214), (.0, 1.7218), (.011, 1.7212), (.0222, 1.7230)], (.0007, .0019, .0016, .0018, .0007), lin("5a2f28"), .0010, twice=False)
line_on([(-.012, 1.7132), (0, 1.7112), (.012, 1.7134)], (.0004, .0012, .0004), SKIN_DEEP, .0010, twice=False)
for q in (1, -1):
    line_on([(q * .0125, 1.7585), (q * .023, 1.7480), (q * .0275, 1.7370)], (.0004, .0013, .0004), SKIN_DEEP * .85, .0010, twice=False)
# Old lines on his brow, and the pale scars at his left temple.
line_on([(-.030, 1.8440), (-.008, 1.8475), (.016, 1.8465), (.034, 1.8425)], (.0004, .0012, .0012, .0004), SKIN_DEEP * .95, .0010, twice=False)
line_on([(-.022, 1.8560), (.004, 1.8590), (.026, 1.8555)], (.0004, .0011, .0004), SKIN_DEEP * .95, .0010, twice=False)
for path in (((-.043, 1.858), (-.048, 1.842), (-.0505, 1.829)), ((-.053, 1.852), (-.059, 1.833)), ((-.057, 1.786), (-.050, 1.768), (-.047, 1.752))):
    line_on(path, (.0005, .0017, .0005), lin("ecc49c"), .0013, twice=False)
# A trimmed grey beard along the jaw, grown together with the moustache.
CB = V((0, .010, 1.760))
def curve(knots, a):
    for (x0, y0), (x1, y1) in zip(knots, knots[1:]):
        if a <= x1:
            return lerp(y0, y1, (a - x0) / (x1 - x0))
    return knots[-1][1]
BEARD_UP = ((0, -35), (10, -36), (15, -33), (21, -24), (34, -23), (48, -19), (62, -8), (76, 11), (90, 27), (100, 30))
BEARD_LOW = ((0, -66), (30, -64), (55, -56), (72, -44), (84, -26), (100, -6))
def in_beard(a, t, out):
    e = radians(lerp(curve(BEARD_UP, abs(a)), curve(BEARD_LOW, abs(a)), t))
    d = V((sin(radians(a)) * cos(e), cos(radians(a)) * cos(e), sin(e)))
    p = trace(skull, CB + d * .24, -d, .3)
    n = outward(p)
    return p + n * out, n
def grizzled(p):
    k = noise.noise(V((p.x * 170, p.y * 170, p.z * 38)))
    return BEARD.lerp(BEARD_LIT, clamp(.45 + k * 1.1)).lerp(GREY_DEEP, clamp((1.679 - p.z) / .02) * .5)
rows = []
for t, out in ((0, .0016), (.14, .0030), (.42, .0045), (.72, .0060), (1., .0016)):
    row = []
    for k, a in enumerate(steps(-98, 98, 28)):
        chin = clamp(1 - abs(a) / 34)
        row.append(in_beard(a, clamp(t + (.050 if k % 2 else -.01) * (t == 1.) + (.05 if k % 2 else 0) * (t == 0), 0, 1.06), out * (1 + .75 * chin * (t > .2)) * (1 if abs(a) < 84 else .6)))
    rows.append(row)
sheet(rows, grizzled, head, .002, False, tone=(.80, 1.10), jitter=.03)
for k, a in enumerate((-42, -28, -15, -3, 9, 21, 35)):
    # Short hairs that end below its edge.
    (p0, n0), (p1, n1) = in_beard(a, .55, .0042), in_beard(a, .86, .0078)
    lock([p0, p1, p1 + V((sin(radians(a)) * .002, .002 * cos(radians(a)), -.0100 - .004 * (k % 2)))], .0240, .0050, lambda p, k=k: BEARD.lerp(BEARD_LIT, .25 + .35 * (k % 3)), head, out=outward, n=1, root=.7, taper=.35, five=True)
for q in (1, -1):
    path = [face_at(q * x, z, .0028)[0] for x, z in ((.0010, 1.7402), (.0105, 1.7380), (.0200, 1.7335), (.0282, 1.7258), (.0322, 1.7140))]
    lock(path, .0086, .0040, lambda p: BEARD.lerp(BEARD_LIT, .60 + .4 * noise.noise(p * 160)), head, out=outward, n=2, root=.62, taper=.6)
line_on([(0, 1.7098), (.0002, 1.7040), (0, 1.6975)], (.0036, .0072, .0115), BEARD_LIT * .90, .0034, twice=False, n=2)

tally("face")
# ---- hair: swept back from the brow, grey with lilac in it --------------------------------------------------------------------------------------
def scalp(phi, z, out=0.):
    a, h = radians(phi), clamp((z - 1.826) / .125, -.999, .999)
    k = math.sqrt(1 - h * h)
    p = V((sin(a) * .0985 * k, -.016 + cos(a) * .121 * k, 1.826 + .125 * h))
    n = V((p.x / .0985 ** 2, (p.y + .016) / .121 ** 2, (p.z - 1.826) / .125 ** 2)).normalized()
    return p + n * out
def hairline(phi):
    knots = ((0, 1.880), (14, 1.890), (32, 1.885), (50, 1.864), (64, 1.842), (80, 1.830), (96, 1.818), (110, 1.782), (128, 1.748), (180, 1.722))
    phi = abs(phi)
    for (a, y), (b, w) in zip(knots, knots[1:]):
        if phi <= b:
            return lerp(y, w, (phi - a) / (b - a))
away = lambda p: V((p.x, (p.y + .016) * .8, p.z - 1.80))
rows = []
for t in (0, .12, .3, .5, .7, .86, .97):
    rows.append([scalp(phi, lerp(hairline(phi), 1.9505, t) if t < .97 else 1.9508, .0015 if t == 0 else .005) for phi in steps(-180, 180, 28)[:-1]])
rings(rows, lambda p: GREY_DEEP * (1 + .3 * noise.noise(V((p.x * 90, p.y * 20, p.z * 40)))), head, bevel=0, tone=(.82, 1.05), jitter=.02, caps=(False, True))
silver = lambda k: (lambda p: GREY.lerp(GREY_LIT, clamp(k)) * (1 + .16 * noise.noise(V((p.x * 60, p.y * 25, p.z * 60)))))
# Thick and not long: from the brow it blows back over his head, from the crown it falls to the nape, and the wind has every end of it.
CROWN_OF, R3 = V((0, -.016, 1.826)), V((.0985, .121, .125))
WIND = V((-.022, -.008, .006))
def nape_(p):
    return mix({"head": 1}, {"braid_1": 1}, ramp(p.z, 1.715, 1.655) * ramp(p.y, -.04, -.08) * .8)
def wild(phi, theta, long, lift, flick, wide, shade, turn_=0., n=1, thick=.013, pts=6):
    """From a place on his head (degrees round, degrees down from the top) along it, then straight down, standing off at the end."""
    line, bend = [], radians(97)
    for t in steps(0, 1, pts - 1):
        a, l = radians(phi + turn_ * t), long * t
        th = radians(theta) + l / .112
        w = V((sin(a) * sin(min(th, bend)), cos(a) * sin(min(th, bend)), cos(min(th, bend))))
        p = CROWN_OF + V((w.x * R3.x, w.y * R3.y, w.z * R3.z)) - Z * max(0, th - bend) * .112
        flat = V((w.x, w.y, w.z * .8)).normalized()
        line.append(p + flat * (.003 + lift * sin(pi * min(1, t * .92 + .04)) ** .8 + flick * t ** 3) + WIND * t * t * (1.4 if phi % 360 > 180 else .8))
    lock(line, wide, thick, silver(shade), nape_, out=away, n=n, taper=.52, root=.62, five=True)
def swept(phi, lift, wide, shade, to=(-.42, -.62, .62), far=1., n=1):
    """From the hairline up and back, over to his left; the end stands up."""
    r_ = radians(phi)
    q0 = scalp(phi, hairline(phi) + .001, .002)
    a = (q0 - CROWN_OF).normalized()
    m = V((sin(r_) * .75 - .06, .10, .98)).normalized()
    b = V((sin(r_) * .55 + to[0] * .45, to[1], to[2])).normalized()
    line = [q0]
    for t in (.13, .32, .54, .78, 1.):
        w = a.slerp(m, t / .5) if t < .5 else m.slerp(b, (t - .5) / .5 * far)
        r = trace(lambda p: egg(p, CROWN_OF, R3), CROWN_OF + w * .2, -w, .3)
        line.append(r + w * (lift * sin(pi * min(1, t * .8 + .12)) ** .7 + .004 + .016 * t ** 4) + WIND * t * t)
    lock(line, wide, .015, silver(shade), head, out=away, n=n, taper=.55, root=.55, five=True)
# One mass first, that ends in points; then broad locks over it.
def mop(phi, t, k):
    """t: 0 near the crown, 1 the hem."""
    side_ = clamp(abs(phi - 180) / 118)
    low = lerp(1.668, 1.722, side_ ** 2) + (.030 if k % 2 else -.012) + .010 * sin(k * 1.7)
    a = radians(phi - 6 * t * t)
    z = lerp(1.925, low, t)
    h = clamp((z - 1.826) / .125, -.99, .99) if z > 1.80 else clamp(-.208 - (1.80 - z) * 1.2, -.99, 0)
    r = math.sqrt(1 - h * h)
    off = .010 + .016 * sin(pi * min(1, t * .85 + .1)) + .024 * t ** 4
    n = V((sin(a), cos(a), .1 if t < .5 else 0)).normalized()
    return V((sin(a) * R3.x * r, CROWN_OF.y + cos(a) * R3.y * r, z)) + n * off + WIND * t * t * (1.3 if phi > 180 else .7), n
grid = [[mop(phi, t, k) for k, phi in enumerate(steps(62, 298, 27))] for t in (0, .18, .40, .62, .82, 1.)]
sheet(grid, lambda p: GREY.lerp(GREY_DEEP, .30 + .5 * noise.noise(V((math.atan2(p.x, p.y) * 7, p.z * 5, 0)))).lerp(GREY_DEEP, clamp((1.74 - p.z) / .07) * .45), nape_, .006, False, tone=(.74, 1.08), jitter=.03)
for i, (phi, th, l, wide, turn_) in enumerate(((68, 24, .180, .060, 10), (92, 30, .196, .064, -6), (116, 26, .236, .062, -12), (140, 34, .238, .066, 6), (163, 24, .262, .064, -10), (186, 32, .250, .068, -14), (210, 26, .254, .064, 5), (234, 34, .226, .066, -12), (258, 26, .216, .062, -14), (282, 30, .184, .062, -6), (296, 22, .176, .052, -12),
                                               (104, 58, .150, .048, 8), (151, 60, .178, .050, -14), (198, 62, .180, .050, 8), (246, 60, .158, .050, -16))):
    wild(phi, th, l, .024 + .005 * (i % 2), .020 + .012 * (i % 3), wide, (.55, .15, .80, .35)[i % 4], turn_, pts=7)
for i, (phi, lift, wide, far, to) in enumerate(((-47, .022, .050, .80, (-.95, -.50, .40)), (-32, .034, .052, 1.0, (-.70, -.62, .55)), (-17, .026, .046, .74, (-.45, -.75, .50)), (-3, .040, .050, 1.0, (-.55, -.60, .60)), (11, .027, .046, .82, (-.10, -.80, .45)), (26, .037, .052, 1.0, (.30, -.75, .45)), (43, .023, .050, .84, (.75, -.55, .40)))):
    swept(phi, lift, wide, (.35, .85, .20, .70, .30, .90, .45)[i], to=to, far=far, n=2)
for i, (phi, lift, far, to) in enumerate(((-24, .043, .92, (-1.0, -.35, .70)), (5, .047, .84, (-.60, -.40, .85)), (34, .042, .90, (.75, -.50, .70)), (-40, .034, 1.0, (-1.1, -.40, .55)))):
    swept(phi, lift, .026, 1., to=to, far=far)
for q, phi, line in ((1, 50, ((.013, .018, .004), (.030, .024, -.036), (.026, .018, -.086), (.036, .010, -.124))), (1, 15, ((.012, .024, .010), (.034, .034, -.014), (.050, .024, -.050))),
                     (-1, 52, ((.014, .018, .004), (.034, .022, -.038), (.030, .014, -.090), (.046, .006, -.134))), (-1, 24, ((.014, .024, .010), (.038, .034, -.016), (.052, .018, -.058)))):
    # Strands that fall into his face and past his temples.
    a = scalp(q * phi, hairline(phi) + .004, .004)
    lock([a] + [a + V((q * x, y, z)) for x, y, z in line], .023 if phi > 30 else .016, .008, silver(.8), head, out=away, n=2, taper=.2, root=.5, five=True)
for phi, th, l in ((214, 22, .14), (264, 44, .15), (140, 40, .15)):
    wild(phi, th, l, .036, .046, .024, .9, -16, thick=.008)

tally("hair")
# ---- the trunk: a crossed robe with a pale lining, open at the neck ----------------------------------------------------------------------------------
TRUNK = ((.94, .150, .112, -.006), (1.02, .146, .110, -.004), (1.10, .138, .106, .0), (1.22, .152, .112, .004), (1.34, .172, .121, .006), (1.44, .176, .117, .002), (1.515, .150, .098, -.004), (1.565, .098, .076, -.010), (1.590, .066, .062, -.012))
def trunk_at(a, z, out=0.):
    """A point on the robe: angle from straight ahead to his right, height."""
    for (z0, *u), (z1, *w) in zip(TRUNK, TRUNK[1:]):
        if z <= z1:
            t = clamp((z - z0) / (z1 - z0))
            rx, ry, cy = (lerp(i, j, t) for i, j in zip(u, w))
            break
    r = radians(a)
    n = V((sin(r) * ry, cos(r) * rx, 0)).normalized()
    return V((sin(r) * rx, cy + cos(r) * ry, z)) + n * out, n
def ahead(x, z, out=0.):
    """The same, straight in front at a distance from his middle line."""
    a = 0.
    for _ in range(12):
        a += (x - trunk_at(a, z)[0].x) * 260
        a = clamp(a, -88, 88)
    return trunk_at(a, z, out)
breast_from = len(BODY)
robe = lambda c, k=.22: (lambda p: c * (1 + k * noise.noise(V((p.x * 11, p.y * 9, p.z * 3.4)))))
rings([[trunk_at(a, z)[0] for a in steps(0, 360, 26)[:-1]] for z, *_ in TRUNK], robe(NAVY), trunk, bevel=0, tone=(.76, 1.10), jitter=.02)
throat = [[(V((u * .052, -.010 + .046 * math.sqrt(1 - (u * .8) ** 2), 1.612)), V((u, 1, .3)).normalized()) for u in (-1, -.5, 0, .5, 1)]]
sheet(throat + [[(lambda c, n: (c + n * .0052, n))(*ahead(u * lerp(.064, .004, t ** .8), lerp(1.590, 1.440, t))) for u in (-1, -.5, 0, .5, 1)] for t in steps(0, 1, 5)],
      SKIN * .92, trunk, .002, False, tone=(.90, 1.02))
for q, z1, wide, out in ((-1, 1.13, .034, .010), (1, 1.13, .034, .015)):
    # Two edges that cross: lining, then the robe's own band.
    line = [(q * lerp(.066, -.074 if q > 0 else -.060, t ** .92), lerp(1.590, z1, t)) for t in steps(0, 1, 9)]
    for shift, w, tint, o in ((-.006, .052, CREAM, 0.), (-.040, .024, INDIGO * .85, .0035)):
        rows = [[ahead(x + q * (-shift) * 1. + e * w * .5 * 1., z, out + o) for e in (-1, 0, 1)] for x, z in line]
        sheet(rows, robe(tint, .12), trunk, .005, False, tone=(.82, 1.06))
    for e, w in ((-1, .0075), (1, .0060)):
        strip([ahead(x + q * .006 + e * .0225, z, out + .0015) for x, z in line], w, None, GOLD, trunk)
    # Worked in gold: a line that goes from edge to edge, a leaf in every bend.
    fine = [(q * lerp(.066, -.074 if q > 0 else -.060, t ** .92), lerp(1.590, z1, t)) for t in steps(.06, 1, 20)]
    strip([ahead(x + q * .006 + (.013 if i % 2 else -.013), z, out + .0014) for i, (x, z) in enumerate(fine)], .0034, None, GOLD_DEEP, trunk)

own(BODY[breast_from:], "breast")
tally("trunk")
# ---- legs: wide trousers, wound shins, boots ---------------------------------------------------------------------------------------------------------------
def one_leg(q):
    rows = []
    for z, cx, cy, rx, ry in ((.985, .066, .0, .088, .108), (.90, .096, .002, .104, .118), (.78, .108, .006, .112, .122), (.64, .116, .012, .122, .128), (.52, .122, .014, .134, .136), (.40, .126, .008, .142, .142), (.31, .126, -.002, .134, .134), (.265, .124, -.010, .104, .104)):
        rows.append([V((q * (cx + sin(a) * rx * f), cy + cos(a) * ry * f, z)) for a, f in [(2 * pi * k / 18, 1 + .055 * clamp((.95 - z) * 2.5) * cos(k * pi)) for k in range(18)]])
    rings(rows, robe(lin("3a3158"), .25), leg_, bevel=0, tone=(.66, 1.10), jitter=.03)
    down = (ANK - KNE).normalized()
    c = lambda t: m_(KNE.lerp(ANK, t), q)
    d = (c(1) - c(0)).normalized()
    tube([c(.45), c(.62), c(.80), c(1.0)], (.056, .058, .050, .044), lin("564a5c"), leg_, n=12, bevel=0)
    for i, t in enumerate((.56, .65, .74, .83, .92)):
        band(c(t), d + V((q * .10 * (-1) ** i, .16, 0)), .036, (.0625, .0625, .0585, .055, .052)[i], .0215, lin("6f6070") * (1 - .14 * (i % 2)), leg_, 8, bevel=0, tone=(.80, 1.06))
    band(c(.985), Z, .040, .062, .013, worn(GOLD), boot, 12, bevel=0, tone=(.62, 1.14))
    sole = lambda pts: [V((q * (.126 + sx * w), y, z)) for y, w, z in pts for sx in (-1, 1)]
    hull(sole(((-.082, .032, .022), (-.076, .036, .075), (-.020, .042, .105), (.030, .045, .092), (.085, .050, .066), (.150, .048, .052), (.200, .034, .040), (.212, .026, .022), (.150, .054, .022), (.06, .050, .022), (-.05, .038, .022))), LEATHER, boot, bevel=0, tone=(.70, 1.12))
    hull(sole(((-.088, .036, .0), (-.088, .036, .024), (.05, .053, .024), (.150, .058, .024), (.205, .040, .026), (.224, .026, .024), (.224, .026, .004), (.150, .058, .0), (.05, .053, .0))), LEATHER * .55, boot, bevel=0, tone=(.8, 1.1))
    for y, z, w in ((.055, .088, .052), (.115, .068, .054)):
        tube([V((q * .126 + sin(a) * (w + .001), y - (1 - cos(a)) * .012, .020 + cos(a) * (z - .012))) for a in steps(-pi / 2, pi / 2, 6)], (.0095,) * 7, LEATHER_LIT, boot, n=4, bevel=0)
sides(one_leg)

tally("legs")
# ---- panels over the trousers --------------------------------------------------------------------------------------------------------------------------------
def skirt_at(a, z, out=0.):
    t = max(0., (1.085 - z) / .62)
    r = radians(a)
    rx, ry = .150 + .135 * t ** .9, .118 + .125 * t ** .9
    n = V((sin(r) * ry, cos(r) * rx, 0)).normalized()
    return V((sin(r) * rx, -.002 + cos(r) * ry, z)) + n * out, (n + Z * .25).normalized()
def panel(a0, a1, hem, tint, out, lining=None, folds=3, point=0., trim=None, n=10):
    rows = []
    for i, t in enumerate(steps(0, 1, 6)):
        row = []
        for k, u in enumerate(steps(0, 1, n)):
            z = lerp(1.09, hem + point * (abs(u - .5) * 2) ** 1.5, t)
            c, o = skirt_at(lerp(a0, a1, u), z, out + .011 * t * sin(u * folds * 2 * pi))
            row.append((c, o))
        rows.append(row)
    fold = lambda p: tint * (1 + .22 * sin(turned(p) * folds * 2 * pi / abs(a1 - a0) + 1) * clamp((1.05 - p.z) * 2.4) + .15 * noise.noise(V((p.x * 9, p.y * 9, p.z * 3))))
    sheet(rows, fold, skirt_, .010, False, tone=(.72, 1.10))
    if trim:
        edge_ = [(c + o * .003, o) for c, o in rows[-1]]
        strip([(c + Z * .020, o) for c, o in edge_], .013, None, trim, skirt_)
panel(148, 212, .40, NAVY, .010, folds=4, trim=GOLD)
panel(-24, 24, .47, CREAM_OLD * .62, .000, folds=2)
panel(-9, 15, .39, PLUM * .9, .012, folds=1, n=5)
panel(30, 152, .43, INDIGO_DEEP * 1.15, .016, folds=5, point=-.02, trim=GOLD, n=16)
panel(-152, -30, .43, INDIGO_DEEP * 1.15, .016, folds=5, point=-.02, trim=GOLD, n=16)
panel(10, 52, .56, PLUM, .026, folds=2, point=.06, n=6)
panel(-52, -10, .50, PLUM, .026, folds=2, point=.06, n=6)

tally("panels")
# ---- the rope sash, the clasp, what hangs from it ----------------------------------------------------------------------------------------------------------------
def rope(line, r, tint, weight, turns=26, into=None, n=4):
    """Two strands wound round each other along a line."""
    m = len(line)
    for k in (0, 1):
        path = []
        for i, p in enumerate(line):
            d, u, w = frame_of(line[min(i + 1, m - 1)] - line[max(i - 1, 0)])
            a = i * turns / m * 2 * pi + pi * k
            path.append(p + (u * cos(a) + w * sin(a)) * r * .52)
        tube(path, [r * .62] * m, tint if k else tint.lerp(ROPE_LIT, .55), weight, n=n, bevel=0, tone=(.66, 1.12), into=into)
band((0, -.001, 1.095), Z, .100, .152, .050, robe(ROPE * .82, .3), hips, 20, squash=.118 / .152, bevel=0, tone=(.70, 1.08))
def wound(z, tilt_, r, phase):
    """One turn of the sash: twisted cloth, thicker here and thinner there."""
    loops = []
    for a in steps(0, 2 * pi, 18)[:-1]:
        fat = r * (1 + .22 * sin(a * 3 + phase))
        c, o = V((sin(a) * .150, -.001 + cos(a) * .118, z + tilt_ * sin(a + .6))), V((sin(a), cos(a), 0))
        loops.append([c + (o * cos(b) * .8 + Z * sin(b)) * fat for b in [2 * pi * j / 5 + a * 1.0 for j in range(5)]])
    rings(loops, robe(ROPE, .35), hips, closed=True, bevel=0, tone=(.66, 1.14), jitter=.03)
for z, tilt_, r, phase in ((1.126, .012, .0195, 0), (1.094, -.016, .0215, 2.), (1.062, .010, .0190, 4.)):
    wound(z, tilt_, r, phase)
C = V((.004, .148, 1.096))
hull([C + V(o) for o in ((-.030, .0, -.012), (.030, .0, .014), (-.020, .030, -.024), (.024, .032, .022), (-.022, .028, .024), (.020, .028, -.026), (0, .002, .034), (0, .002, -.034), (0, .040, 0))], ROPE_LIT, hips, bevel=.004, tone=(.72, 1.10))
for q, up in ((1, .020), (-1, .012)):
    # Its two loops.
    tube([C + V((q * x, y, z)) for x, y, z in ((.012, .016, 0), (.040, .022, up + .012), (.066, .008, up), (.056, .002, -.018), (.018, .010, -.010))], (.012, .0165, .0150, .0140, .010), robe(ROPE, .3), hips, n=6, flat=.7, bevel=0, tone=(.68, 1.12))
def loose_end(p):
    return mix({"tassel": 1}, skirt_(p), ramp(p.z, 1.00, .74) * .62)
for x0, x1, l, w in ((.010, .050, .47, .050), (-.006, -.026, .36, .046)):
    path = [V((lerp(C.x + x0, C.x + x1, t ** .8), .158 + .052 * t ** 1.2 + .006 * sin(t * 9 + x0 * 90), 1.086 - l * t)) for t in steps(0, 1, 6)]
    rows = [[(c + X * w * (.42 + .58 * min(1, t * 2.4)) * .5 * u + Y * .006 * (1 - abs(u)) + Z * .016 * u * (t == 1), V((u * .3, 1, .05)).normalized()) for u in (-1, 0, 1)] for t, c in zip(steps(0, 1, 6), path)]
    sheet(rows, lambda p: ROPE.lerp(ROPE_LIT, clamp(.5 + 1.2 * noise.noise(V((p.x * 40, 0, p.z * 5))))), loose_end, .005, False, tone=(.70, 1.12))
    strip([(c + n * .002 + Z * .020, n) for c, n in rows[-1]], .0085, None, GOLD, loose_end)
E_ = V((-.030, .182, 1.060))
tassel_ = only("tassel")
rope([C + V((-.010, .034, -.010)), E_ + Z * .012, E_], .006, ROPE_LIT, tassel_, 2)
lathe(E_, -Z, ((-.012, .006), (-.004, .013), (.006, .0135), (.012, .009), (.020, .0095), (.030, .019), (.052, .023), (.056, .0265), (.064, .0265), (.066, .020)), worn(GOLD_LIT), tassel_, 9, **metal)
lathe(E_ - Z * .060, -Z, ((0, .019), (.030, .0225), (.125, .0265), (.150, .020)), lambda p: ROPE.lerp(ROPE_LIT, clamp(.5 + 2 * noise.noise(V((p.x * 130, p.y * 130, 0))))), tassel_, 9, tone=(.66, 1.12))
def ginkgo(at, up, normal, size, tint, weight, vein=None, into=None, lift=.0, place=None):
    """The town's leaf: a fan on a stalk. place(x, y) puts it on a surface; otherwise it lies in a plane."""
    if place is None:
        n = V(normal).normalized()
        u = (V(up) - n * V(up).dot(n)).normalized()
        s = u.cross(n)
        place = lambda x, y, o=0.: at + s * x + u * y + n * (lift + o)
    rim = [(0, 0)] + [(sin(radians(a)) * size * r, cos(radians(a)) * size * r) for a, r in ((-72, .80), (-60, .95), (-40, 1.0), (-22, .98), (-6, .92), (0, .70), (6, .92), (22, .98), (40, 1.0), (60, .95), (72, .80))]
    pts = [place(x, y) for x, y in rim]
    mid = place(0, size * .5)
    fan(pts, mid, normal if normal is not None else mid - V((0, -.02, mid.z)), tint, weight, into=into)
    if vein:
        for a in (-55, -34, -14, 14, 34, 55):
            q = [place(sin(radians(a)) * size * r, cos(radians(a)) * size * r, .0008) for r in (.18, .55, .90)]
            nn = V(normal) if normal is not None else (mid - V((0, -.02, mid.z))).normalized()
            strip([(p, nn) for p in q], [size * .035, size * .028, size * .012], None, vein, weight, into=into)
def petals(at, up, normal, size, tint, weight, into=None, place=None, stone=None):
    """The king's leaf, in gold: four pointed petals, the upright ones longer. place(x, y) puts it on a surface."""
    n = V(normal).normalized()
    if place is None:
        u = (V(up) - n * V(up).dot(n)).normalized()
        s = u.cross(n)
        place = lambda x, y, o=0.: at + s * x + u * y + n * o
    for (dx, dy), l in (((0, 1), 1.12), ((1, 0), .86), ((0, -1), 1.0), ((-1, 0), .86)):
        q = lambda r, w, o=0., dx=dx, dy=dy, l=l: place((dx * r * l + dy * w) * size, (dy * r * l - dx * w) * size, o)
        fan([q(.10, 0), q(.34, .19), q(.60, .20), q(1., 0), q(.60, -.20), q(.34, -.19)], q(.48, 0, size * .05), n, tint, weight, into=into)
        strip([(q(.16, 0, .0010 + size * .03), n), (q(.80, 0, .0010), n)], [size * .055, size * .02], None, GOLD_DEEP, weight, into=into)
    fan([place(sin(k * pi / 2) * size * .13, cos(k * pi / 2) * size * .13, .0012) for k in range(4)], place(0, 0, .0012 + size * .06), n, stone or GOLD_LIT, weight, into=into)
# The guard's white mask, mended with gold: he doesn't wear it.
MC = MASK - Z * .092
face_mask = lambda x, z: V((x, .034 * (1 - (x / .056) ** 2 * .8 - ((z) / .082) ** 2 * .75) + .010 * max(0, 1 - abs(x) * 70) * clamp(1 - abs(z + .004) / .03), z))
rows = []
for t in steps(0, 1, 8):
    z = .076 - .156 * t
    w = .054 * (1 - max(0, (t - .42) / .58) ** 2.1 * .62) * (1 - max(0, (.20 - t) / .20) ** 2 * .42)
    rows.append([(MC + face_mask(w * u, z), V((u * .6, .8, 0)).normalized()) for u in steps(-1, 1, 8)])
sheet(rows, WHITE_, only("mask"), .007, False, tone=(.90, 1.02), jitter=.01)
mask_line = lambda pts, w, tint: strip([(MC + face_mask(x, z) + Y * .0022, Y) for x, z in pts], w, None, tint, only("mask"))
for q in (1, -1):
    mask_line([(q * .010, .012), (q * .021, .015), (q * .033, .009)], [.002, .0046, .001], INK)
    mask_line([(q * .008, .030), (q * .022, .036), (q * .038, .028)], [.001, .003, .001], CREAM_OLD)
mask_line([(-.013, -.038), (0, -.040), (.013, -.037)], [.001, .0050, .001], lin("b98a80"))
for pts in (((-.020, .074), (-.012, .052), (-.024, .036), (-.014, .016), (-.026, -.008), (-.018, -.030)), ((-.024, .036), (-.040, .022), (-.050, .024)), ((.012, .070), (.020, .050), (.036, .046)), ((-.026, -.008), (-.040, -.020)), ((.030, -.010), (.020, -.026), (.026, -.044))):
    mask_line(pts, [.0028] * (len(pts) - 1) + [.0010], GOLD_LIT)
rope([MASK + V((.03, -.012, .040)), MASK + V((.012, .006, .014)), MASK - Z * .014], .006, ROPE, only("mask"), 3)

tally("sash and mask")
# ---- arms: wide sleeves, a rolled pale cuff, wound forearms, hands with fingers -----------------------------------------------------------------------------------------
def one_arm(q):
    s = "r" if q > 0 else "l"
    a, b, c = m_(SHO, q), m_(ELB, q), m_(WRI, q)
    d0, d1 = (b - a).normalized(), (c - b).normalized()
    p = [a - d0 * .020 - X * q * .050, a - d0 * .005, a.lerp(b, .35), a.lerp(b, .72), b, b + d1 * .042]
    tube(p, (.040, .068, .078, .084, .094, .104), robe(INDIGO.lerp(INDIGO_DEEP, .45), .3), sleeve, n=12, rough=.035, bevel=0, tone=(.70, 1.10))
    e = b + d1 * .046
    rings([[e + d1 * h + (V(u) * cos(t) + V(w) * sin(t)) * r for t in steps(0, 2 * pi, 14)[:-1]] for (_, u, w) in (frame_of(d1),) for h, r in ((-.050, .088), (-.046, .104), (.008, .114), (.018, .104), (.004, .074))], lambda p: CREAM * (1 + .2 * noise.noise(p * 22)), sleeve, bevel=0, tone=(.78, 1.05), caps=(True, True))
    for h, r in ((-.042, .1065), (.004, .1150)):
        strip([(e + d1 * h + o * (r + .002), o) for o in [frame_of(d1)[1] * cos(t) + frame_of(d1)[2] * sin(t) for t in steps(0, 2 * pi, 14)]], .010, None, GOLD, sleeve)
    for turn_ in (0, 1.15):
        o = (m_(-PALM, q) * cos(turn_) + (m_(THUMB, q) * -1) * sin(turn_)).normalized()
        petals(e - d1 * .019 + o * .1115, d1, o, .021, GOLD, sleeve)
    tube([b + d1 * .02, b + d1 * .10, b + d1 * .19, c + d1 * .012], (.049, .051, .042, .032), SKIN, sleeve, n=11, bevel=0, tone=(.84, 1.04), jitter=.01)
    long = (c - b).length
    for i, t in enumerate((.42, .53, .64, .75, .86, .96)):
        band(b.lerp(c, t), d1 + V((.12 * (-1) ** i, .14, .1 * (-1) ** i)), .028, lerp(.0535, .0375, (t - .42) / .54), .0185, CREAM * (1 - .09 * (i % 2)), sleeve, 8, bevel=0, tone=(.80, 1.06))
    n, t_ = m_(PALM, q), m_(THUMB, q)
    hand = only(f"hand_{s}")
    at = lambda f, x, y: c + d1 * f + t_ * x + n * y
    hull([at(f, x, y) for f, x0, x1, y0, y1 in ((-.004, -.024, .024, -.015, .013), (.045, -.036, .036, -.018, .013), (.092, -.040, .038, -.014, .012)) for x in (x0, x1) for y in (y0, y1)] + [at(.050, -.02, -.021), at(.050, .02, -.021)], SKIN, hand, bevel=.007, tone=(.86, 1.05), jitter=.01, edge=.05)
    hull([at(.012, .020, .006), at(.012, .010, .018), at(.050, .040, .016), at(.060, .022, .018), at(.030, .040, .004), at(.055, .040, .000)], SKIN * .98, hand, bevel=.004, tone=(.86, 1.04), jitter=.01, edge=.04)
    wound = CREAM * .97
    band(at(.050, 0, -.002), d1 + t_ * .25, .030, .0405, .012, wound, hand, 12, squash=.52 if abs(frame_of(d1 + t_ * .25)[1].dot(t_)) > .5 else 1.9, bevel=.002)
    for k, (x, l, r) in enumerate(((.029, .078, .0105), (.0095, .088, .0112), (-.0105, .083, .0108), (-.030, .066, .0096))):
        k0, k1, k2 = at(.090, x, -.001), at(.134, x, -.001), at(.090 + l, x, .001)
        tube([k0 - d1 * .006, k0.lerp(k1, .5), k1], (r * 1.05, r, r * .95), SKIN * 1.02, only(f"fing_{s}"), n=7, bevel=0, tone=(.86, 1.05), jitter=.01)
        tube([k1 - d1 * .003, k1.lerp(k2, .6), k2 + d1 * .004], (r * .98, r * .90, r * .50), SKIN * 1.04, only(f"tip_{s}"), n=7, bevel=0, tone=(.86, 1.05), jitter=.01)
    k0, k1 = at(.026, .026, .006), at(.070, .050, .016)
    tube([k0, k0.lerp(k1, .55), k1, k1 + (k1 - k0) * .52 + n * .004], (.0145, .0135, .0120, .0065), SKIN * 1.02, only(f"thumb_{s}"), n=8, bevel=0, tone=(.86, 1.05), jitter=.01)
sides(one_arm)

tally("arms")
# ---- the kind one's cloak: whole, closed over his breast with two clasps, ginkgo in gold on it -------------------------------------------------------------------------------
KC, FC = part("LK_KindCloak"), part("LK_FightCloak")
def edge_of(z):
    """How far round from the middle its front edges are: they meet at the clasps and part below."""
    for (z0, a0), (z1, a1) in zip(((1.60, 24), (1.54, 17), (1.47, 13), (1.40, 15), (1.30, 27), (1.16, 44), (.90, 58), (.60, 66)), ((1.54, 17), (1.47, 13), (1.40, 15), (1.30, 27), (1.16, 44), (.90, 58), (.60, 66), (.30, 70))):
        if z >= z1:
            return lerp(a0, a1, clamp((z0 - z) / (z0 - z1)))
    return 70
def folds(a, z):
    """Depth of the folds: none at the neck, deep at the hem, sharper in the valleys."""
    k = clamp((1.50 - z) / .7)
    f = sin(radians(a * 9 + 25 * sin(radians(a * 2)))) * .55 + sin(radians(a * 14 + 60)) * .30
    return k * (.034 * f - .010 * abs(f))
def hem_of(a):
    return .52 - .24 * clamp((abs(a) - 60) / 100) + .022 * sin(radians(a * 7))
def on_cloak(a, z, out=0.):
    c, n = cloak_at(a, z)
    return c + n * (folds(a, z) + out), n
def cloth(p):
    a = turned(p)
    k = folds(a, p.z) / .030
    c = INDIGO.lerp(INDIGO_LIT, clamp(k * .9)) if k > 0 else INDIGO.lerp(INDIGO_DEEP, clamp(-k * 1.5))
    c = c.lerp(lin("5a3a9a"), .35 * clamp(noise.noise(V((p.x * 3.1, p.y * 3.1, p.z * 1.7))) + .15))
    if k < -.62:
        c = lin("1f1a48")
    return c * (1 + .12 * noise.noise(V((p.x * 26, p.y * 26, p.z * 7))))
heights = [1.612, 1.596, 1.572, 1.530, 1.46, 1.35, 1.22, 1.08, .92, .75, .58]
def cloak(into, a0, a1, tint, hem, n=42, thick=.011, edge=edge_of, torn_=0.):
    rows = []
    for i, z in enumerate(heights + [None]):
        row = []
        for k, u in enumerate(steps(0, 1, n)):
            zz = z
            a = lerp(a0, a1, u)
            low = hem(a)
            if z is None or z < low + .05:
                zz = low + (torn_ * (1 if k % 2 else -.6) * random.uniform(.3, 1.) if z is None and torn_ else 0) if z is None else low + .05
            if edge:
                e = edge(zz)
                a = lerp(e, 360 - e, u) if a1 - a0 > 200 else a
            row.append(on_cloak(a, zz))
        rows.append(row)
    sheet(rows, tint, cloak_, thick, False, into=into, tone=(.74, 1.08), jitter=.015)
    return rows
rows = cloak(KC, 0, 360, cloth, lambda a: hem_of((a + 180) % 360 - 180))
# Its edge is hemmed with gold, inside it shows a pale lining.
def hemmed(rows, into, tint=GOLD, wide=.016):
    for col, way in ((0, 1), (-1, -1)):
        strip([(r[col][0] + r[col][1] * .003 + (r[way][0] - r[col][0]).normalized() * .010, r[col][1]) for r in rows], wide, None, tint, cloak_, into=into)
    strip([(c + o * .003 + Z * .022, o) for c, o in rows[-1]], wide, None, tint, cloak_, into=into)
hemmed(rows, KC)
def collar(into, tint, inner, tall=.092, a0=30, flare=.036, torn_=False):
    """It stands up round his neck and opens in front."""
    rows, back = [], []
    for t in steps(0, 1, 3):
        row = []
        for k, a in enumerate(steps(a0, 360 - a0, 18)):
            r = radians(a)
            h = tall * (1 - .10 * abs(cos(r / 1.)) ) * (random.uniform(.55, 1.05) if torn_ and t == 1 else 1)
            rx, ry = .086 + flare * t ** 1.4, .080 + flare * .9 * t ** 1.4
            n = V((sin(r), cos(r), -.25)).normalized()
            row.append((V((sin(r) * rx, -.020 + cos(r) * ry, 1.590 + h * t)), n))
        rows.append(row)
    w = lambda p: mix({"chest": 1}, {"neck": .7, "chest": .3}, ramp(p.z, 1.60, 1.69))
    sheet(rows, tint, w, .008, False, into=into, tone=(.76, 1.08))
    sheet([[(c - n * .0085, -n) for c, n in row] for row in rows], inner, w, .002, False, into=into, tone=(.84, 1.02))
    strip([(c + n * .0012 - Z * .008, n) for c, n in rows[-1]], .011, None, GOLD, w, into=into)
    strip([(c - n * .0125 - Z * .008, -n) for c, n in rows[-1]], .009, None, GOLD, w, into=into)
    strip([(c - n * .0125 - Z * (.036 if k % 2 else .020), -n) for k, (c, n) in enumerate(rows[-1])], .0036, None, GOLD_DEEP, w, into=into)
collar(KC, robe(INDIGO_DEEP * 1.1), CREAM)
def ground_of(o):
    """The real surface of a piece of cloth, to lay something on."""
    return BVHTree.FromPolygons([v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])
def leaf_on(into, tree, a, z, turn_, size, tint=GOLD_LIT, shape=None):
    """A leaf laid on the cloth at an angle round him and a height."""
    c, n = on_cloak(a, z)
    side_ = V((n.y, -n.x, 0)).normalized()
    up = n.cross(side_) if n.cross(side_).z > 0 else side_.cross(n)
    t = radians(turn_)
    u, w = up * cos(t) + side_ * sin(t), side_ * cos(t) - up * sin(t)
    def put_(px, py, o=0.):
        q = c + w * px + u * py
        hit = tree.ray_cast(q + n * .12, -n, .3)[0]
        return (hit or q) + n * (.0022 + o)
    (shape or petals)(None, None, n, size, tint, cloak_, into=into, place=put_)
def short_cape(into, tint, near, far):
    """The fold that lies over his shoulders: from the neck to the upper arm, open in front (near degrees at the neck, far at the hem)."""
    rows, off = [], (.010, .012, .014, .016, .019, .023)
    for i, t in enumerate((0, .12, .30, .55, .80, 1.)):
        row = []
        for u in steps(0, 1, 26):
            e = lerp(near, far, t ** .8)
            a = lerp(e, 360 - e, u)
            low = 1.408 - .050 * clamp((abs((a + 180) % 360 - 180) - 110) / 70) + .007 * sin(radians(a * 8))
            row.append(on_cloak(a, lerp(1.606, low, t), off[i] + .004 * sin(radians(a * 11)) * t))
        rows.append(row)
    cloth_ = ground_of(sheet(rows, tint, cloak_, .009, False, into=into, tone=(.76, 1.10), jitter=.015))
    up_hem = lambda k, f: (lambda p, q: (p[0].lerp(q[0], f % 1) + p[1] * .003, p[1]))(rows[-1 - int(f)][k], rows[-2 - int(f)][k])
    hem = range(len(rows[-1]))
    strip([up_hem(k, .20) for k in hem], .0135, None, GOLD, cloak_, into=into)
    strip([up_hem(k, 1.10) for k in hem], .0050, None, GOLD, cloak_, into=into)
    strip([up_hem(k, .88 if k % 2 else .52) for k in hem], .0042, None, GOLD_DEEP, cloak_, into=into)
    for col, way in ((0, 1), (-1, -1)):
        strip([(r[col][0] + r[col][1] * .003 + (r[way][0] - r[col][0]).normalized() * .008, r[col][1]) for r in rows], .012, None, GOLD, cloak_, into=into)
    for a, z, turn_, size in ((74, 1.512, 8, .043), (-74, 1.512, -8, .043), (132, 1.500, 0, .038), (-132, 1.500, 0, .038), (180, 1.500, 0, .044)):
        leaf_on(into, cloth_, a, z, turn_, size)
# Ginkgo on a gold twig, over his right shoulder and once more across his back.
def twig(points, wide, into, leaves, a_, z_):
    """points: (degrees round, metres up) from a_, z_."""
    place = lambda x, y, o=.0075: on_cloak(a_ + x, z_ + y, o)
    path = [place(*p) for p in [(q.x, q.z) for q in spline([(x, 0, y) for x, y in points], 4)]]
    strip(path, [wide * (1 - .75 * i / (len(path) - 1)) for i in range(len(path))], None, GOLD_LIT, cloak_, into=into)
    for x, y, turn_, size, tint in leaves:
        c, n = place(x, y)
        side_ = V((n.y, -n.x, 0)).normalized()
        up = n.cross(side_) if n.cross(side_).z > 0 else side_.cross(n)
        t = radians(turn_)
        u, w = up * cos(t) + side_ * sin(t), side_ * cos(t) - up * sin(t)
        def put_(px, py, o=0., c=c, u=u, w=w):
            q = c + w * px + u * py
            a = math.degrees(math.atan2(q.x, q.y + .02))
            return on_cloak(a, q.z, .0080 + o)[0]
        ginkgo(None, None, n, size, tint, cloak_, GOLD, into=into, place=put_)
twig([(-14, -.02), (-4, .08), (1, .17), (12, .26), (16, .36)], .013, KC, ((-9, .055, 55, .066, SAGE), (0, .15, -50, .078, lin("c9c2d8")), (10, .245, 60, .070, SAGE), (16, .36, -5, .072, lin("d9d2b0"))), -46, 1.015)
twig([(0, 0), (8, .16), (-2, .30), (6, .46), (-6, .60)], .015, KC, ((8, .16, 60, .090, SAGE), (-2, .30, -55, .100, lin("c9c2d8")), (6, .46, 50, .088, SAGE), (-6, .60, -20, .080, lin("d9d2b0")), (3, .08, -60, .070, lin("c9c2d8"))), 180, .62)
short_cape(KC, cloth, 36, 60)
for a in (64, 100, -100):
    leaf_on(KC, ground_of(KC[0]), a, 1.20, 0, .060)
# Two brass clasps and the chain between them.
for z in (1.505, 1.425):
    e = edge_of(z)
    a, b = (on_cloak(q * (e + 5), z, .012)[0] for q in (1, -1))
    tube([a, a.lerp(b, .5) + Y * .012, b], (.0055, .0070, .0055), GOLD_LIT, chest, n=7, bevel=0, tone=(.6, 1.2), into=KC)
    for c in (a, b):
        band(c, (c - V((0, 0, c.z))).normalized(), .006, .0155, .0045, worn(GOLD), chest, 9, into=KC, bevel=0, tone=(.62, 1.14))
        ball(c, .0065, GOLD_LIT, chest, 6, into=KC)

tally("kind cloak")
# ---- the other one's cloak: torn open, hanging from his shoulders, ending in shreds -----------------------------------------------------------------------------------------------------
def dusk_cloth(p):
    a = turned(p)
    k = folds(a, p.z) / .030
    c = (INDIGO * .62).lerp(INDIGO * 1.0, clamp(k * .9)) if k > 0 else (INDIGO * .62).lerp(INDIGO_DEEP * .45, clamp(-k * 1.5))
    low = clamp((.98 - p.z) / .52)
    return c.lerp(lin("2a1650"), low ** 1.3 * .85) * (1 + .15 * noise.noise(V((p.x * 26, p.y * 26, p.z * 7))))
def torn_edge(z):
    for (z0, a0), (z1, a1) in zip(((1.60, 34), (1.54, 40), (1.44, 52), (1.30, 68), (1.10, 84), (.8, 92)), ((1.54, 40), (1.44, 52), (1.30, 68), (1.10, 84), (.8, 92), (.3, 96))):
        if z >= z1:
            return lerp(a0, a1, clamp((z0 - z) / (z0 - z1)))
    return 96
rag = {k: random.uniform(-.09, .16) for k in range(60)}
def torn_hem(a):
    a = (a + 180) % 360 - 180
    return .46 + rag[int((a + 180) / 7) % 60] - .06 * clamp((abs(a) - 90) / 90)
rows = cloak(FC, 0, 360, dusk_cloth, torn_hem, n=46, edge=torn_edge, torn_=.13)
for col, way in ((0, 1), (-1, -1)):
    strip([(r[col][0] + r[col][1] * .003 + (r[way][0] - r[col][0]).normalized() * .010, r[col][1]) for r in rows[:-2]], .014, None, GOLD_DEEP, cloak_, into=FC)
collar(FC, robe(INDIGO_DEEP * .7), CREAM * .9, a0=42, flare=.046)
short_cape(FC, dusk_cloth, 46, 66)
for a, z, size in ((96, 1.20, .064), (-96, 1.20, .064), (128, .98, .055), (-128, .98, .055), (180, 1.12, .085)):
    leaf_on(FC, ground_of(FC[0]), a, z, 0, size)
FS = part("LK_FightShreds")
def shred(a, z0, long, wide, lift, into, light, sway=0.):
    """A flake of him that has already gone over into echo; it hangs where his cloak ends."""
    rows = []
    for t in steps(0, 1, 4):
        z = z0 - long * t
        c, n = cloak_at(a + sway * t * t * 18, max(.20, z))
        c.z = z
        s = V((n.y, -n.x, 0)).normalized()
        w = wide * (sin(pi * clamp(.12 + .88 * t)) ** .6 if t < 1 else .02)
        rows.append([(c + n * (lift * (.4 + t) + .02 * sin(t * 5 + a)) + s * w * .5 * u + Z * .02 * u * (1 if int(a) % 2 else -1), n) for u in (-1, 0, 1)])
    sheet(rows, GLOW, cloak_, .004, False, into=into, **lit(light))
for k in range(17):
    a = 100 + 160 * (k + .5) / 17 + random.uniform(-4, 4)
    shred(a, .78 + random.uniform(-.12, .16), random.uniform(.30, .52), random.uniform(.05, .10), random.uniform(.010, .05), FS, "shred", random.uniform(-1, 1))
FL = part("LK_FightLight")
for k in range(9):
    a = 104 + 152 * (k + .5) / 9 + random.uniform(-5, 5)
    shred(a, .70 + random.uniform(-.10, .10), random.uniform(.10, .18), random.uniform(.018, .034), .030, FL, "echo", random.uniform(-1, 1))
tally("torn cloak")
