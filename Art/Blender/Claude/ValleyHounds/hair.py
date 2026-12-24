"""One Hound's hair, in broad pointed locks laid over each other. Run by build.py after body.py; not a script of its own.

Nothing here may hang over the open ribs between y -.22 and .20: that is where the players hit. clips.py measures it.
"""
# ---- tail ---------------------------------------------------------------------------------------------------------------------------
def tail(p):
    w, y = {"rump": 1}, -p.y
    for i in range(5):
        w = mix(w, {f"tail_{i + 1}": 1}, ramp(y, -TAIL_[i].y - .035, -TAIL_[i].y + .035))
    return w
line = curve([V((0, -.70, 1.360))] + TAIL_, 3)
m = len(line) - 1
tube(line, [lerp(.046, .010, (k / m) ** .8) for k in range(m + 1)], fur, tail, n=7, **coat)
def on_tail(t):
    k = min(int(t * m), m - 1)
    c, d = line[k].lerp(line[k + 1], t * m - k), (line[k + 1] - line[k]).normalized()
    return c, d, -(Z - d * d.z).normalized()
for i in range(15):
    # The plume: long silky locks that leave along the tail, hang over and curl up at their ends.
    t = .10 + .84 * i / 14
    c, d, low = on_tail(t)
    side = X * (1 if i % 2 else -1)
    long = .30 + .25 * sin(pi * min(1, t * .98) ** 1.1)
    drop_ = (.52, .36, .62)[i % 3]
    bones = along(tail, f"tail_{min(5, 2 + int(t * 4.2))}")
    lock([c + side * .006, c + d * long * .30 + low * long * .16 + side * .026, c + d * long * .62 + low * long * drop_ * .82 + side * .040, c + d * long * .90 + low * long * drop_ + side * .024, c + d * long * 1.08 + low * long * (drop_ - .10)], side - low * .25, .066 + .07 * long, bones, n=7, shade=1 if i % 3 else .88)
    if i % 3 == 0 and t > .2:
        lock([c - low * .010, c + d * long * .45 - low * .020 - side * .012, c + d * long * .95 + low * long * .02 - side * .026], -low - side * .5, .062, bones, n=5, shade=1.04, flame=.5, bright=False)
tip, d, low = on_tail(1.)
for x, z, long in ((.030, -.05, .34), (-.034, .02, .40), (.004, .09, .32)):
    lock([tip - d * .08, tip + d * long * .35 + V((x * .8, 0, z * .2)), tip + d * long * .72 + V((x, 0, z - .03)), tip + d * long + V((x * .6, 0, z * 1.5 + .05))], (x * 20, 0, .4), .078, along(tail, "tail_5"), n=7)
mark("tail")

# ---- mane and ruff ----------------------------------------------------------------------------------------------------------------------
def nape(a, q, out=0.):
    """a: degrees from the middle; q: 0 at the skull, 1 at the withers, and on along the back."""
    if q <= .74:
        return on_neck(a, 1 - q, out)
    p, n_ = hide(a * .8, .42 - (q - .85) * LONG, out + .012)
    if q >= .98:
        return p, n_
    k = soft(ramp(q, .74, .98))
    b, o = on_neck(a, 1 - q, out)
    return b.lerp(p, k), o.lerp(n_, k).normalized()
for i, q in enumerate((.01, .13, .25, .38, .51, .64, .77, .90)):
    # Down the nape only: the sides of the neck stay slim, and the collar shows.
    for j, a in enumerate(((-30, 6, 44) if i < 3 else (-20, 16)) if i % 2 == 0 else ((-46, -10, 28) if i < 4 else (-14, 24))):
        long, wild = random.uniform(.38, .46) if i < 5 else random.uniform(.26, .32), random.uniform(-9, 9)
        to = lambda k: q + long * k / LONG
        lock([nape(a, q, -.004)[0], nape(a * 1.05 + wild * .4, to(.30), .026)[0], nape(a * 1.12 + wild * 1.4, to(.62), .030)[0], nape(a * 1.10 + wild * .8, to(.86), .044)[0], nape(a * 1.05 + wild * .2, to(1.04), .072)[0]], nape(a, to(.4))[1],
             random.uniform(.080, .100), along(throat if q < .8 else chest, "mane_1" if q < .30 else "mane_2" if q < .60 else "mane_3", a=.18, b=.95), n=7, shade=1 if (i + j) % 3 else .88, flame=.5 if i < 5 else .9, bright=j != 1)
mark("mane")
breast = bowl((0, .690, 1.130), (0, .97, -.12), Z, .085, .46)
for i, (v, long, us) in enumerate(((.225, .36, (-.055, .060)), (.150, .42, (-.135, .004, .130)), (.030, .40, (-.075, .080)), (-.060, .34, (-.130, .0, .125)))):
    # What hangs from its breast: a few long locks, one over the other, their ends turned out.
    for j, u in enumerate(us):
        far = long * random.uniform(.92, 1.08)
        at = lambda k, o, w=0.: (lambda r: r[0] + r[1] * o)(breast(u * (1 + .12 * k) + w, v - far * k))
        sway = .026 if (i + j) % 2 else -.026
        lock([at(0, -.014), at(.28, .036, sway), at(.62, .040, -sway * .5), at(.86, .054, sway * .3), at(1.02, .094, sway * 1.3)], breast(u, v - .06)[1], .122, along(throat if v > .15 else chest, "ruff_1", "ruff_2", a=.10, b=1.1 if v > 0 else .8), n=7, thick=.34, shade=1 if (i + j) % 2 else .84, flame=.5, bright=(i + j) % 2 == 0)
for s in (1, -1):
    # Short tufts at the root of the neck, under the collar, and one that runs down from the jaw.
    for a, t, long in ((132, .24, .30), (98, .20, .27), (66, .18, .24), (160, .26, .26), (120, .92, .20)):
        lock([on_neck(s * a, t, -.006)[0], on_neck(s * (a + 5), t - long * .4 / LONG, .030)[0], on_neck(s * (a + 12), max(-.18, t - long / LONG), .052)[0]], on_neck(s * a, t)[1], .092, along(throat), n=5, thick=.32, flame=0, shade=.92 if a in (98, 160) else 1)
    # Flat along the breast behind the shoulder, and on the loin between ribs and hip.
    for th, y, long in ((112, .655, .30), (134, .660, .32), (156, .640, .30), (122, .520, .27), (146, .500, .25)):
        lock([hide(s * th, y, -.002)[0], hide(s * (th + 3), y - long * .35, .030)[0], hide(s * (th + 7), y - long * .72, .030)[0], hide(s * (th + 9), y - long, .046)[0]], hide(s * th, y - .1)[1], .104, along(chest), n=5, thick=.28, flame=0, shade=.90 if th in (134, 122) else 1.)
    for th, y, long in ((34, -.300, .27), (58, -.315, .25), (46, -.440, .28), (74, -.330, .20)):
        lock([hide(s * th, y, -.002)[0], hide(s * (th + 3), y - long * .35, .026)[0], hide(s * (th + 7), y - long * .72, .028)[0], hide(s * (th + 10), y - long, .044)[0]], hide(s * th, y - .1)[1], .092, along(trunk), n=5, thick=.28, flame=.4 if y < -.4 else 0, shade=.90 if th in (58, 46) else 1.)
mark("ruff")

# ---- ears ---------------------------------------------------------------------------------------------------------------------------------
for q, s in SIDES:
    # A soft flap, and long hair that streams back from it.
    e1, e2, e3 = (f"ear_{q}_{i}" for i in (1, 2, 3))
    P = lambda *ps: [V((s * x, y, z)) for x, y, z in ps]
    lock(P((.070, .945, 1.782), (.128, .885, 1.742), (.160, .800, 1.650), (.166, .735, 1.560)), (s, .05, .25), .150, along(brow, e1, e2, a=.02, b=1.), n=5, thick=.16, root=.62, belly=.62, shade=.93, rim=.7, flame=False)
    for ps, wide in ((((.082, .930, 1.796), (.140, .800, 1.768), (.160, .640, 1.716), (.168, .490, 1.722), (.170, .350, 1.790)), .088), (((.112, .895, 1.760), (.170, .770, 1.690), (.186, .620, 1.612), (.186, .460, 1.600), (.184, .310, 1.660)), .104),
                     (((.138, .860, 1.700), (.184, .740, 1.600), (.198, .610, 1.500), (.196, .470, 1.468), (.190, .335, 1.500)), .108), (((.150, .825, 1.645), (.184, .720, 1.510), (.194, .625, 1.395), (.192, .520, 1.335), (.186, .410, 1.345)), .100),
                     (((.142, .880, 1.690), (.176, .815, 1.570), (.178, .745, 1.450), (.170, .670, 1.370), (.160, .600, 1.355)), .084)):
        lock(P(*ps), (s, .02, .30), wide, along(e1, e2, e3, a=.05, b=.95), n=8, thick=.20, flame=.6)
    # Behind the jaw.
    for a, d0, long in ((100, -.010, .15), (124, .035, .16)):
        p0 = on_skull(s * a, d0, -.004)[0]
        lock([p0, p0 + V((s * .018, -long * .5, -.012 - long * .10)), p0 + V((s * .012, -long, -.03 - long * .30))], on_skull(s * a, d0)[1], .062, along(brow, "neck_2", a=.5, b=1.6), n=4, flame=0)
mark("ears")

# ---- back and belly ------------------------------------------------------------------------------------------------------------------------
for i, y in enumerate((.18, .10, .01, -.09, -.19, -.29, -.39, -.49, -.59, -.68)):
    # Narrow along the spine, so that the light is not covered from above.
    s, long = 1 if i % 2 else -1, .15 if y > -.3 else .18
    lock([hide(s * 7, y, .006)[0], hide(s * 11, y - long * .4, .034)[0], hide(s * 13, max(-.79, y - long * .75), .040)[0], hide(s * 9, max(-.79, y - long), .062)[0]], hide(s * 9, y)[1], .075 if y > -.25 else .095, along(trunk), n=4, shade=1 if i % 3 else .90, flame=1. if i > 4 else 0, bright=i % 2 == 0)
for y in (.23, .12, .01, -.10, -.21, -.31, -.41):
    # Under the keel, behind the elbow and before the thigh.
    for s in (1, -1):
        c, long = hide(180 - s * 9, y, .004)[0], .12 if y > -.25 else .10
        lock([c, c + V((s * .006, -long * .45, -long * .42)), c + V((s * .002, -long * 1.05, -long * .82))], (s, 0, -.2), .062, along(trunk), n=4, shade=.90, flame=.4, bright=False)
mark("back")

# ---- legs -----------------------------------------------------------------------------------------------------------------------------------
for q, s in SIDES:
    blade, arm, thigh = "blade_" + q, "arm_" + q, "thigh_" + q
    P = lambda *ps: [V((s * x, y, z)) for x, y, z in ps]
    # Round the shoulder's plate: over its foot and its hind edge, never as far as the first hoop.
    for ps, w in ((((.205, .470, 1.075), (.232, .425, 1.010), (.226, .372, .945)), .080), (((.222, .405, 1.055), (.244, .350, .995), (.232, .298, .925)), .080), (((.226, .335, 1.075), (.242, .290, 1.020), (.230, .250, .960)), .070), (((.205, .530, 1.140), (.225, .515, 1.050), (.215, .480, .975)), .075)):
        lock(P(*ps), (s, 0, .1), w, along(blade, arm, a=.3, b=1.3), n=4, flame=0)
    for z in (1.40, 1.30, 1.20, 1.10):
        lock(P((.196, .310, z), (.216, .278, z - .035), (.208, .243, z - .085)), (s, -.2, .1), .058, along(blade), n=4, flame=0, shade=.92)
    # The hip: under its plate, and the breeches that hang behind.
    for ps, w in ((((.210, -.420, .955), (.226, -.440, .885), (.210, -.470, .815)), .080), (((.214, -.500, .960), (.228, -.545, .890), (.208, -.595, .815)), .084), (((.200, -.350, .985), (.214, -.355, .915), (.200, -.375, .855)), .066)):
        lock(P(*ps), (s, 0, .1), w, along(thigh), n=4, flame=.3)
    for j, (y, z, long) in enumerate(((-.665, 1.275, .33), (-.650, 1.170, .36), (-.625, 1.060, .33), (-.585, .960, .25))):
        for x, k in ((.182, 1.), (.120, .86)):
            sway = .016 if j % 2 else -.012
            lock(P((x, y + .03, z), (x + .024 + sway, y - long * .20, z - long * .24), (x + .020 - sway, y - long * .46, z - long * .56), (x + .010, y - long * .74, z - long * .80), (x + .004, y - long * 1.02, z - long * .86)), (s, -.5, .2), .092, along(thigh, "breech_" + q, a=.15, b=1.), n=6, shade=k, bright=x > .15)
    # Feathers behind the forearm and above the hind foot.
    e, w_ = at_(FORE, "fore", s), at_(FORE, "wrist", s)
    for j, t in enumerate((-.06, .16, .36, .56, .74)):
        c, long, x = e.lerp(w_, t) + V((0, -.036 + .012 * t, 0)), lerp(.23, .10, clamp(t / .74)), s * (.014 if j % 2 else -.012)
        lock([c + X * x * .5, c + V((x * 1.4, -long * .30, -long * .34)), c + V((x * 1.3, -long * .56, -long * .78)), c + V((x * .8, -long * .84, -long * 1.02))], (s, -.3, 0), .070 - .022 * t, along(("arm_" if j == 0 else "fore_") + q), n=5, flame=.8, bright=j % 2 == 0)
    k, h = at_(HIND, "shank", s), at_(HIND, "hock", s)
    for t, long in ((.36, .17), (.62, .16), (.88, .14)):
        c = k.lerp(h, t) + V((0, -.030, .024))
        lock([c, c + V((s * .008, -long * .52, -long * .22)), c + V((s * .004, -long * .92, -long * .62))], (s, -.2, .2), .062, along("shank_" + q), n=5, flame=.8)
mark("legs' hair")

if not DAWN:
    # Splinters of its own light that keep it company: a see-through pane in a bright frame.
    white, held = V((1, 1, 1)), {"shards": 1}
    for x, y, z, r, a in ((-.40, .60, 1.72, .050, .4), (.46, .34, 1.62, .040, 1.3), (.34, -.46, 1.70, .055, .9), (-.44, -.30, 1.60, .042, 2.1), (.28, -1.00, 1.52, .046, .2), (-.26, -1.16, 1.42, .038, 1.7), (.42, .86, 1.44, .034, 2.6), (-.36, -.78, 1.78, .034, .8)):
        c, u, w = V((x, y, z)), V((cos(a), sin(a), .35)).normalized(), V((-.30 * cos(a), -.30 * sin(a), 1)).normalized()
        n_ = u.cross(w).normalized()
        pane = [c + w * r * 1.5, c + u * r * .72, c - w * r * 1.5, c - u * r * .72]
        loft([[(p, white, held) for p in pane]], (c + n_ * r * .16, white, held), "flame", FLAME)
        for p0, p1 in zip(pane, pane[1:] + pane[:1]):
            for p2, p3 in ((p0, p1), (p1, p0)):
                loft([[(p2 + (p2 - c).normalized() * r * .13 * cos(k) + n_ * r * .13 * sin(k), white, held) for k in (.5, 2.6, 4.7)]], (p3, white, held), "glow", FLAME)
    mark("shards")
