"""What grows, stands and lies on the combat arena's land; run by build.py, with its names."""
# ---- small tools ---------------------------------------------------------------------------------------------------------------

def quad(module, points, colors, out):
    """One face that looks the way out points; colors: one or one per corner."""
    a, b, c, d = points[0], points[1], points[2], points[-1]
    row = list(colors) if isinstance(colors, (list, tuple)) else [colors] * len(points)
    if ((c - a).cross(d - b) if len(points) > 3 else (b - a).cross(c - a)).dot(out) < 0:
        points, row = points[::-1], row[::-1]
    module.add(points, [list(range(len(points)))], [row])

def block(module, at, size, yaw, tint, bevel=.045, top=True, low=.74, moss=0., pitch=0., roll=0.):
    """A hewn block that stands against something: no back, no underside. Its front looks along local z."""
    put = frame(at, yaw, pitch, roll)
    turn = frame((0, 0, 0), yaw, pitch, roll)
    w, h, d, b = size[0] / 2, size[1] / 2, size[2] / 2, bevel
    j = lambda: random.uniform(-.012, .012)
    tone = tint * random.uniform(.93, 1.05)
    green = GRASS[0][1]
    p = lambda x, y, z: put(V((x + j(), y + j(), z + j())))
    F = [p(-w + b, -h, d), p(w - b, -h, d), p(w - b, h - b, d), p(-w + b, h - b, d)]
    L, R_ = [p(-w, -h, -d), p(-w, -h, d - b), p(-w, h - b, d - b), p(-w, h - b, -d)], [p(w, -h, -d), p(w, -h, d - b), p(w, h - b, d - b), p(w, h - b, -d)]
    T = [p(-w + b, h, d - b), p(w - b, h, d - b), p(w - b, h, -d), p(-w + b, h, -d)]
    front, side, up = turn(V((0, 0, 1))), turn(V((1, 0, 0))), turn(V((0, 1, 0)))
    mossy = lambda c, k: c.lerp(green, clamp(moss * k + .7 * moss * n3(at[0], at[1], at[2], 1.3)))
    lit, dim, edge = mossy(tone, .2), mossy(tone * low, .8), mossy(tone * 1.16, .5)
    quad(module, F, [dim, dim, lit * .95, lit * .95], front)
    quad(module, L, [dim * .9, dim * .9, lit * .84, lit * .84], -side)
    quad(module, R_, [dim * .9, dim * .9, lit * .84, lit * .84], side)
    quad(module, [F[0], F[3], L[2], L[1]], edge * .9, front - side)
    quad(module, [F[1], F[2], R_[2], R_[1]], edge * .9, front + side)
    quad(module, [F[3], F[2], T[1], T[0]], edge, front + up)
    if top:
        quad(module, T, [mossy(tone * 1.05, .9)] * 2 + [mossy(tone, 1.2)] * 2, up)
        quad(module, [T[0], T[3], L[3], L[2]], edge, up - side)
        quad(module, [T[1], T[2], R_[3], R_[2]], edge, up + side)
        quad(module, [F[3], T[0], L[2]], edge, front + up - side)
        quad(module, [F[2], T[1], R_[2]], edge, front + up + side)

def blob(module, c, r, tints, squash=.8, rough_=.3, leaves=0, size=.2, under=.0):
    """A cloud of leaves: dark beneath, lit from the south-west."""
    c = V(c)
    dark, mid, light = tints
    verts, faces = highland.SMALL
    points, shade = [], []
    for v in verts:
        d = V((v.x, v.y * squash, v.z))
        k = 1 + rough_ * noise.noise(v * 1.7 + c) + rough_ * .6 * noise.noise(v * 4.1 + c)
        points.append(c + d * r * k)
        t = clamp(.46 + .5 * v.y - .2 * v.x - .16 * v.z + .35 * noise.noise(v * 2.3 + c) - under)
        shade.append(dark.lerp(mid, clamp(t * 2)).lerp(light, clamp(t * 2 - 1)))
    module.add(points, faces, [[shade[i] for i in f] for f in faces])
    for _ in range(leaves):
        d = V([random.gauss(0, 1) for _ in range(3)])
        d.y = abs(d.y) * .9 - .25
        d.normalize()
        at = c + V((d.x, d.y * squash, d.z)) * r * random.uniform(.98, 1.16)
        u = d.cross(UP if abs(d.y) < .9 else V((1, 0, 0))).normalized()
        w = (d.cross(u) + d * random.uniform(-.7, .9)).normalized()
        leaf(module, at, u, w, size * random.uniform(.7, 1.3), .55, random.choice((mid, light, light, dark)) * random.uniform(.95, 1.1))

def stroke(module, at, right, up, p, q, wide, tint, out):
    a, b = (at + right * u[0] + up * u[1] for u in (p, q))
    d = (b - a).normalized()
    n = d.cross(out).normalized() * wide / 2
    quad(module, [a - n, a + n, b + n, b - n], tint, out)

def mark(module, at, right, up, s, kind, tint, out):
    """The kingdoms' signs, and two older ones, cut out of flat pieces."""
    line = lambda *pts, w=.15: [stroke(module, at, right, up, (p[0] * s, p[1] * s), (q[0] * s, q[1] * s), w * s, tint, out) for p, q in zip(pts, pts[1:])]
    face = lambda *pts: quad(module, [at + right * p[0] * s + up * p[1] * s for p in pts], tint, out)
    ring = lambda r, w, a=0., b=2 * pi, n=16: line(*[(cos(t) * r, sin(t) * r) for t in np.linspace(a, b, n + 1)], w=w)
    if kind == "sun":
        ring(.42, .13)
        for k in range(12):
            t = k * pi / 6
            long = 1. if k % 2 == 0 else .78
            face((cos(t - .13) * .56, sin(t - .13) * .56), (cos(t) * long, sin(t) * long), (cos(t + .13) * .56, sin(t + .13) * .56))
    elif kind == "tide":
        for y in (-.42, .02, .46):
            line(*[(x, y + .17 * sin(x * 5.2)) for x in np.linspace(-.85, .85, 9)], w=.15)
    elif kind == "wood":
        for e in (-1, 1):
            face((e * .05, -.75), (e * .52, -.1), (e * .4, .45), (e * .05, .95))
        line((0, -1), (0, -.7), w=.1)
    elif kind == "peak":
        line((0, -1), (0, .95)); line((0, -.4), (-.5, .1), (-.5, .7)); line((0, -.05), (.5, .4), (.5, .9))
    elif kind == "forge":
        face((-.6, -.8), (-.72, 0), (-.2, .35), (0, -.3)); face((0, -.3), (-.2, .35), (.12, 1.), (.4, .3)); face((0, -.3), (.4, .3), (.66, -.2), (.55, -.8)); face((-.6, -.8), (0, -.3), (.55, -.8))
    elif kind == "fen":
        ring(.72, .14); face((-.3, 0), (0, .36), (.3, 0), (0, -.36))
    elif kind == "crown":
        face((-.8, -.6), (-.9, .55), (-.35, -.05), (-.1, -.6)); face((-.1, -.6), (-.35, -.05), (0, .8), (.35, -.05), (.1, -.6)); face((.1, -.6), (.35, -.05), (.9, .55), (.8, -.6))
        line((-.8, -.82), (.8, -.82), w=.16)
    elif kind == "spiral":
        line(*[(cos(t) * (.1 + t * .052), sin(t) * (.1 + t * .052)) for t in np.linspace(0, 15.4, 34)], w=.13)
SIGNS = ["sun", "wood", "fen", "forge", "crown", "spiral", "peak", "tide"]     # on AR_Stone1 to 8
DYES = {**{k: v for k, v in KINGDOMS.items()}, "sun": some("c28f45", "8a5f38", "efcf87"), "spiral": some("a5636f", "744656", "d9a79c")}

# ---- the floor's paving: rings of stones cut to the circle, cut again round the eight that move --------------------------------------

BANDS = {5.5: .42, 11.3: .5, 13.3: .55}
def lay_paving():
    def flagstone(loop, tint, edge=.86, y=None):
        if len(loop) < 3 or abs(area(loop)) < .035:
            return
        cx, cz = sum(p[0] for p in loop) / len(loop), sum(p[1] for p in loop) / len(loop)
        y, grime = y or random.uniform(-.001, .006), n3(cx, 3, cz, .3) * .12 + n3(cx, 8, cz, 1.1) * .06
        c = tint * (1 + grime)
        paving.add([V((cx, y, cz))] + [V((p[0], y - .001, p[1])) for p in loop], [], [])
        base = len(paving.verts) - len(loop) - 1
        for i in range(len(loop)):
            j_ = (i + 1) % len(loop)
            a, b, d = V((cx, y, cz)), V((loop[i][0], y, loop[i][1])), V((loop[j_][0], y, loop[j_][1]))
            quad(paving, [a, b, d], [c * 1.03, c * edge * random.uniform(.97, 1.03), c * edge], UP)
    # Round each of the eight a kerb, so that one learns which stones they are.
    for (sx, sz), q, sides in STONES:
        n = max(12, sides)
        count = n if n % sides == 0 else sides * 2
        poly = lambda r, t: r * cos(pi / sides) / cos((t % (2 * pi / sides)) - pi / sides) if sides < 20 else r
        for i in range(count):
            a, b = 2 * pi * (i + .03) / count, 2 * pi * (i + .97) / count
            pts = [(sx + cos(t) * poly(r_, t), sz + sin(t) * poly(r_, t)) for r_, t in ((q + .05, a), (q + .42, a), (q + .42, b), (q + .05, b))]
            flagstone(pts, (lin("a97a66"), lin("b98a73"))[i % 2], .9, .012)
    r = .3
    while r < R - .05:
        wide, band = min(random.choice((1.0, 1.15, 1.3)), R - r), None
        for b, w in BANDS.items():
            if abs(r - b) < .01:
                wide, band = w, b
            elif r < b < r + wide + .3:
                wide = b - r
        count = max(8, int(2 * pi * (r + wide / 2) / (.62 if band else random.uniform(1.15, 1.5))))
        spin = random.uniform(0, 1)
        for i in range(count):
            if r > 13 and random.random() < .16 or r > 12 and n3(cos(i / count * 6.283) * 4, 5, sin(i / count * 6.283) * 4) > .33:
                continue                                                  # grass has taken it
            a, b = 2 * pi * (i + spin + .018) / count, 2 * pi * (i + spin + .982) / count
            joint_ = .022
            loop = [(cos(t) * q_, sin(t) * q_) for q_, t in ((r + joint_, a), (r + joint_, b), (r + wide - joint_, b), (r + wide - joint_, (a + b) / 2), (r + wide - joint_, a))]
            if r < 2.2:
                loop = [loop[0], loop[1], loop[2], loop[4]]
            mx, mz = cos((a + b) / 2) * (r + wide / 2), sin((a + b) / 2) * (r + wide / 2)
            hit = next((((sx, sz), q) for (sx, sz), q, _ in STONES if math.hypot(mx - sx, mz - sz) < q + 1.75), None)
            if band:
                # The bands are of small painted stones, in the colour of the mouth they are nearest to; most of it is worn off.
                k = min(range(6), key=lambda m: math.hypot(mx - MOUTHS[m][0], mz - MOUTHS[m][1]))
                dye = KINGDOMS[BY_MOUTH[k]] if mz > -11 else DYES["sun"]
                worn = clamp(.42 + .5 * n3(mx, 2, mz, .5) + random.uniform(-.12, .12), .12, .85)
                tint = (dye[0] if i % 2 else LINEN).lerp(random.choice(PAVE), worn)
            else:
                tint = random.choice(PAVE)
                # Long feet have worn a light way from the hollow to the middle.
                tint = tint.lerp(lin("dfcab0"), clamp(1 - abs(mx) / 2.6) * (.5 if mz < 0 else .1))
            if hit is None:
                flagstone(loop, tint)
                continue
            # Beside a stone that moves they are cut smaller, to fit its kerb.
            (sx, sz), q = hit
            parts = 1 if band else 3
            for u in range(parts):
                for v in range(1 if band else 2):
                    a0, a1 = a + (b - a) * u / parts, a + (b - a) * (u + 1) / parts
                    r0, r1 = (r + joint_, r + wide - joint_) if band else (r + joint_ + (wide - 2 * joint_) * v / 2, r + joint_ + (wide - 2 * joint_) * (v + 1) / 2)
                    bit = [(cos(t) * w, sin(t) * w) for w, t in ((r0, a0), (r0, a1), (r1, a1), (r1, a0))]
                    if area(bit) < 0:
                        bit = bit[::-1]
                    px, pz = cos((a0 + a1) / 2) * (r0 + r1) / 2 - sx, sin((a0 + a1) / 2) * (r0 + r1) / 2 - sz
                    sides = next(n_ for at_, _, n_ in STONES if at_ == (sx, sz))
                    k_ = 2 * pi / sides                                   # the kerb's side that lies towards it
                    turn_ = (math.floor(math.atan2(pz, px) / k_) + .5) * k_ if sides < 20 else math.atan2(pz, px)
                    nx, nz, out_ = cos(turn_), sin(turn_), (q + .42) * (cos(pi / sides) if sides < 20 else 1) + .02
                    bit = clip(bit, (-nx, -nz), -(sx * nx + sz * nz + out_))
                    flagstone(bit, tint * (1 if u % 2 == v % 2 else .97), .95)
        r += wide
    # The hollow has a ring of its own, and stones lead from it to the floor.
    hx, hz = HOLLOW
    for r0, r1, count, tints in ((.25, 1.1, 7, PAVE), (1.1, 1.5, 14, None), (1.5, 2.6, 13, PAVE), (2.6, 3.4, 17, PAVE)):
        for i in range(count):
            a, b = 2 * pi * (i + .03) / count, 2 * pi * (i + .97) / count
            if r0 > 2 and random.random() < .22:
                continue
            tint = random.choice(PAVE) if tints else (DYES["sun"][0] if i % 2 else LINEN).lerp(PAVE[0], .45)
            lifted = [(hx + cos(t) * q, hz + sin(t) * q) for q, t in ((r0 + .025, a), (r0 + .025, b), (r1 - .025, b), (r1 - .025, a))]
            y = max(exact(*p) for p in lifted) + .006
            quad(paving, [V((p[0], y, p[1])) for p in lifted], [tint * 1.02, tint * 1.02, tint * .9, tint * .9], UP)
    for at in MOUTHS + [(0., -17.)]:
        size, u = math.hypot(*at), V((at[0], 0, at[1])).normalized()
        s_, d = V((-u.z, 0, u.x)), 14.6
        while d < min(size + 1.4, 23.6) if at[1] != -17. else d < 16.4:
            for e in np.arange(-1.7, 1.71, .95):
                if random.random() < .38 + .16 * abs(e):
                    continue
                c = u * (d + random.uniform(-.2, .2)) + s_ * (e + random.uniform(-.15, .15))
                if open_at(c.x, c.z) < .5:
                    continue
                t0, n = random.uniform(0, 6.28), random.choice((5, 6, 7))
                rx, rz = random.uniform(.3, .52), random.uniform(.26, .42)
                pts = [V((c.x + cos(t0 + k * 2 * pi / n) * rx * random.uniform(.85, 1.1), 0, c.z + sin(t0 + k * 2 * pi / n) * rz * random.uniform(.85, 1.1))) for k in range(n)]
                y, tint = max(ground_at(p.x, p.z) for p in pts) + .02, random.choice(PAVE) * random.uniform(.9, 1)
                quad(paving, [V((p.x, y, p.z)) for p in pts], [tint * random.uniform(.88, 1.02) for _ in pts], UP)
            d += .95
lay_paving()

# ---- the eight stones that move -----------------------------------------------------------------------------------------------------------

def pillar_stone(module, radius, sides, sign, spin=0.):
    """Its origin is the middle of its top; 3.2 m of it lie in the ground. Bands of paint show how far it stands out: one for each 1.2 m."""
    dye, segments = DYES[sign], sides if sides >= 10 else sides * 2
    def rim_(t, r):
        # A polygon with its corners at this radius.
        if sides >= 20:
            return r
        w = 2 * pi / sides
        return r * cos(w / 2) / cos((t - spin) % w - w / 2)
    angles = [spin + 2 * pi * i / segments for i in range(segments)]
    at = lambda i, r, y: V((cos(angles[i % segments]) * rim_(angles[i % segments], r), y, sin(angles[i % segments]) * rim_(angles[i % segments], r)))
    hewn = [random.choice(PAVE) * random.uniform(.96, 1.04) for _ in range(segments)]
    # The top: a middle, a painted ring, a worn edge.
    rings = [(0, None), (radius * .60, None), (radius * .68, "dye"), (radius * .94, None), (radius, "edge")]
    base = random.choice(PAVE) * 1.03
    for i in range(segments):
        quad(module, [V((0, 0, 0)), at(i, radius * .6, 0), at(i + 1, radius * .6, 0)], [base * 1.03, base * .95, base * .95], UP)
        quad(module, [at(i, radius * .6, 0), at(i + 1, radius * .6, 0), at(i + 1, radius * .69, 0), at(i, radius * .69, 0)], dye[0].lerp(base, .22 + .3 * abs(n3(i, radius, 1, .7))), UP)
        c = hewn[i // 2 if sides < 10 else i]
        quad(module, [at(i, radius * .69, 0), at(i + 1, radius * .69, 0), at(i + 1, radius * .955, 0), at(i, radius * .955, 0)], [c, c, c * .9, c * .9], UP)
        quad(module, [at(i, radius * .955, 0), at(i + 1, radius * .955, 0), at(i + 1, radius, -.07), at(i, radius, -.07)], LINEN.lerp(c, .3), at(i, 1, 0) + UP)
    mark(module, V((0, .004, 0)), V((1, 0, 0)), V((0, 0, 1)), radius * .5, sign, dye[1].lerp(base, .12), UP)
    # The sides, in courses. y, how far out, colour; what lay deep is still dark from the earth.
    pale = lin("d9c3a6")
    courses_ = [(-.07, -.46, "frieze"), (-.46, -.56, "line"), (-.56, -1.14, "stone"), (-1.14, -1.26, "line"), (-1.26, -1.78, "stone"), (-1.78, -2.34, "stone"), (-2.34, -2.46, "line"), (-2.46, -3.2, "deep")]
    for k, (y0, y1, kind) in enumerate(courses_):
        out_ = radius * (1.0 if kind != "line" else 1.025) - .012 * k
        for i in range(segments):
            a, b, c, d = at(i, out_, y0), at(i + 1, out_, y0), at(i + 1, out_ - .01, y1), at(i, out_ - .01, y1)
            normal = (a + b) / 2 * 1.
            normal.y = 0
            soil = clamp((-y0 - 1.9) / 1.3)
            if kind == "stone" or kind == "deep":
                tint = hewn[(i + k * 3) % segments].lerp(EARTH_DARK, .12 + .7 * soil if kind == "deep" else .1 + .35 * soil)
                gap = (i + k) % 2 == 0
                quad(module, [a, b, c, d], [tint * (.96 if gap else 1.04), tint, tint * .82, tint * .78], normal)
                if gap:                                                   # the joint between two blocks
                    s_, e_ = (b - a).normalized() * .035, normal.normalized() * .004
                    quad(module, [a + e_, a + s_ + e_, d + s_ + e_, d + e_], tint * .5, normal)
            elif kind == "line":
                tint = GOLD_LIT.lerp(dye[2], .35).lerp(EARTH, soil * .6)
                quad(module, [a, b, c, d], [tint * 1.05, tint * 1.05, tint * .8, tint * .8], normal)
            else:
                quad(module, [a, b, c, d], [dye[0]] * 2 + [dye[1].lerp(dye[0], .5)] * 2, normal)
                e_ = normal.normalized() * .006
                quad(module, [d + e_, (a + b) / 2 + e_ - UP * .05, c + e_], pale, normal)
    for i in range(segments):
        quad(module, [V((0, -3.2, 0)), at(i, radius - .1, -3.2), at(i + 1, radius - .1, -3.2)], EARTH_DARK * .6, -UP)
for i, ((x, z), radius, sides) in enumerate(STONES):
    pillar_stone(MOVING[i], radius, sides, SIGNS[i])
    PLACES["stones"].append({"name": f"AR_Stone{i + 1}", "at": r3(x, 0, z), "width": round(radius * 2, 2)})

# ---- what holds the terraces up -----------------------------------------------------------------------------------------------------------------

TOWERS = [(ax, az, ar, 3) for (ax, az), ar, _, _ in ARCHES] + [(bx, bz, br, 2) for _, _, (bx, bz), br in ARCHES]
FRIEZE = {1: some("a85f48", "e6cfae"), 2: some("4d7480", "e6d6b8"), 3: some("c79a4c", "8a4f5c")}
near_tower = lambda x, z, by=.3: any(math.hypot(x - tx, z - tz) < tr + by for tx, tz, tr, _ in TOWERS)

def chains(pieces):
    """Joins short pieces (p, q, ...) into lines."""
    key, ends, used, lines = (lambda p: (round(p.x, 2), round(p.z, 2))), {}, set(), []
    for i, s in enumerate(pieces):
        for p in s[:2]:
            ends.setdefault(key(p), []).append(i)
    def follow(p, line, front):
        while True:
            nxt = next((i for i in ends.get(key(p), []) if i not in used), None)
            if nxt is None:
                return
            used.add(nxt)
            a, b = pieces[nxt][:2]
            p = b if key(a) == key(p) else a
            line.insert(0, p) if front else line.append(p)
    for i, s in enumerate(pieces):
        if i not in used:
            used.add(i)
            line = [s[0], s[1]]
            follow(s[1], line, False); follow(s[0], line, True)
            lines.append((line, s))
    return lines

def runs(line, widths):
    """Goes along a line in pieces this wide: the middle of each, its direction, its width."""
    at = np.cumsum([0] + [(b - a).length for a, b in zip(line, line[1:])])
    def point(s):
        i = min(max(int(np.searchsorted(at, s, "right")) - 1, 0), len(line) - 2)
        return line[i].lerp(line[i + 1], (s - at[i]) / max(at[i + 1] - at[i], 1e-6))
    s = 0.
    while s < at[-1] - .2:
        w = min(random.uniform(*widths), at[-1] - s)
        a, b = point(s), point(s + w)
        s += w
        if (b - a).length > .1:
            yield (a + b) / 2, (b - a).normalized(), (b - a).length

EDGES = {k: chains([s for s in RISERS if s[3] == k and not near_tower(*((s[0] + s[1]) / 2).xz)]) for k in (1, 2, 3)}
def side_of(p, d, k):
    """Which way is down from here, and the two heights."""
    n = V((-d.z, 0, d.x))
    if near.at(FIELDS[k - 1], p.x + n.x * .3, p.z + n.z * .3) > near.at(FIELDS[k - 1], p.x - n.x * .3, p.z - n.z * .3):
        n = -n
    below = int(level_of(tiers(np.array([p.x + n.x * .15]), np.array([p.z + n.z * .15])))[0])
    high = float(height(p.x, p.z, np.array([k]))[0])
    low = min(float(height(p.x + n.x * .1, p.z + n.z * .1, np.array([min(below, k - 1)]))[0]), high)
    return n, low, high

def built(x, z, k):
    """Whether masons made this edge: in the north and east yes; the west has gone back to rock, the south is half and half."""
    off, wear = math.degrees(math.atan2(x, z)), n3(x, k * 4, z, .22)
    if -23 < off < 109:
        return wear < .42
    if off > 109:
        return wear > -.02
    return False

class Ledge:
    """Rock whose top wears what grows on the terrace it holds."""
    def __init__(self, module, level):
        self.module, self.level = module, level
    def add(self, points, faces, colors, uvs=None):
        points, out = [V(p) for p in points], []
        for f, c in zip(faces, colors):
            up, row = (points[f[1]] - points[f[0]]).cross(points[f[2]] - points[f[0]]).normalized().y, []
            for k, i in enumerate(f):
                p, shade = points[i], (c[k] if isinstance(c, list) else c)
                tint = highland.rock_at(p.x, p.y, p.z)
                if up > .55:
                    grown = tint_at(self.level, p.x, p.z) if self.level is not None else outside_tint(p.x, p.z, p.y)
                    tint, shade = tint.lerp(grown, .55 + .4 * clamp(up)), shade.lerp(WHITE, .5)
                row.append(V((tint.x * shade.x, tint.y * shade.y, tint.z * shade.z)))
            out.append(row)
        self.module.add(points, faces, out)
LEDGES = [Ledge(cliffs, None if k == 0 else k) for k in range(4)]

def wall_terraces():
    for k, lines in EDGES.items():
        for line, _ in lines:
            total = sum((b - a).length for a, b in zip(line, line[1:]))
            if total < .9:
                continue
            for p, d, w in runs(line, (.8, 1.45)):                             # the coping: one sees from above where the edge is
                n, low, high = side_of(p, d, k)
                if high - low < .16 or not built(p.x, p.z, k) or random.random() < .06:
                    continue
                yaw, c = degrees(math.atan2(n.x, n.z)), random.choice(MASON).lerp(LINEN, .22)
                block(walls, (p.x - n.x * .2, high - .10, p.z - n.z * .2), (w * .975, .28, .58), yaw + random.uniform(-1.5, 1.5), c, bevel=.05, moss=.12)
            for p, d, w in runs(line, (.7, 1.2)):
                n, low, high = side_of(p, d, k)
                if high - low < .3 or n.z > .42 or not built(p.x, p.z, k):
                    continue
                yaw, y, course = degrees(math.atan2(n.x, n.z)), high - .24, 0
                while y > low + .02 and course < 9:
                    tall = min(.40, max(.2, y - low + .08))
                    painted = course == 0 and n3(p.x, 5, p.z, .6) < .3
                    slip, sag = random.uniform(-.02, .045), random.uniform(-.012, .012)
                    tint = random.choice(MASON) if not painted else FRIEZE[k][1].lerp(MASON[0], .25)
                    at = V((p.x - n.x * (.16 - slip), y - tall / 2 + sag, p.z - n.z * (.16 - slip)))
                    block(walls, at, (w * .98, tall * .98, .42), yaw, tint, bevel=.035, top=False, low=.8 if course < 2 else .66, moss=.10 + .16 * (y - tall < low + .1))
                    if painted:
                        # A worn frieze: a row of triangles in this height's colour.
                        s_, f_ = d * w * .24, at + n * (.21 + .006)
                        for e in (-1, 1):
                            if random.random() < .85:
                                quad(walls, [f_ + s_ * e * .98 - s_ * .8 - UP * tall * .34, f_ + s_ * e * .98 + s_ * .8 - UP * tall * .34, f_ + s_ * e * .98 + UP * tall * .3], FRIEZE[k][0] * random.uniform(.92, 1.08), n)
                    y, course = y - tall, course + 1
            for p, d, w in runs(line, (1.1, 2.3)):                             # and where it is the hill's own rock
                n, low, high = side_of(p, d, k)
                if high - low < .22 or built(p.x, p.z, k):
                    continue
                tall = high - low + .5
                rock((p.x - n.x * .36, high + .05 - tall / 2, p.z - n.z * .36), (w * 1.16, tall, random.uniform(.9, 1.2)), degrees(math.atan2(n.x, n.z)) + random.uniform(-9, 9), random.uniform(-2.5, 2.5), random.uniform(-2, 2),
                     n=random.choice((13, 15, 18)), flat=.86, into=LEDGES[k], bevel=.06)
wall_terraces()

def drum_tower(cx, cz, radius, level):
    """The arches' feet: round, of hewn stone from the ground up, with two painted bands."""
    top = LEVELS[level]
    count = int(2 * pi * radius / .92)
    for i in range(count):
        a = 2 * pi * i / count
        n = V((sin(a), 0, cos(a)))
        block(walls, (cx + n.x * (radius - .2), top - .11, cz + n.z * (radius - .2)), (2 * pi * radius / count * 1.0, .30, .6), degrees(a), random.choice(MASON).lerp(LINEN, .3), bevel=.05, moss=.1)
    r0 = 0.
    for r1, pieces in ((radius * .30, 6), (radius - .5, 11)):
        for i in range(pieces):
            t0, t1 = 2 * pi * (i + .03) / pieces, 2 * pi * (i + .97) / pieces
            y, tint = top + .012 + random.uniform(0, .012), random.choice(PAVE)
            quad(walls, [V((cx + sin(t) * q, y, cz + cos(t) * q)) for q, t in ((r0 + .02, t0), (r0 + .02, t1), (r1 - .02, t1), (r1 - .02, t0))], [tint * 1.03, tint * 1.03, tint * .92, tint * .92], UP)
        r0 = r1
    y, course = top - .24, 0
    while y > 0:
        count = int(2 * pi * radius / random.uniform(.85, 1.05))
        for i in range(count):
            a = 2 * pi * (i + .5 * (course % 2)) / count
            n = V((sin(a), 0, cos(a)))
            if n.z > .55 or ground_at(cx + n.x * (radius + .5), cz + n.z * (radius + .5)) > y - .05:
                continue
            painted = course in (0, 3)
            tint = random.choice(MASON) if not painted else (FRIEZE[level][0] if i % 2 else FRIEZE[level][1]).lerp(MASON[0], random.uniform(.1, .4))
            block(walls, (cx + n.x * (radius - .17), y - .2, cz + n.z * (radius - .17)), (2 * pi * radius / count * .985, .395, .42), degrees(a), tint, bevel=.035, top=False, low=.8, moss=.12)
        y, course = y - .4, course + 1
for tower in TOWERS:
    drum_tower(*tower)

# Treads laid across every ramp: from above they say that here one walks up.
def treads():
    for line in RAMPS:
        since, w = .3, 1.
        for p, q in zip(line[:-1], line[1:]):
            gap = math.hypot(q[0] - p[0], q[1] - p[1])
            since += gap
            if since < .72 or q[2] - p[2] < .02:
                continue
            since = 0
            d = V((q[0] - p[0], 0, q[1] - p[1])).normalized()
            s_, yaw = V((-d.z, 0, d.x)), degrees(math.atan2(-d.x, -d.z))
            e = -w + random.uniform(-.1, .1)
            while e < w - .2:
                wide = random.uniform(.5, .95)
                c = V((p[0], 0, p[1])) + s_ * (e + wide / 2)
                e += wide + .03
                if random.random() < .1:
                    continue
                y = ground_at(c.x, c.z)
                block(walls, (c.x, y - .03, c.z), (wide * .96, .2, .36), yaw + random.uniform(-4, 4), random.choice(PAVE) * .98, bevel=.04, low=.7, moss=.12, pitch=0)
treads()

# ---- rows of seats ---------------------------------------------------------------------------------------------------------------------------------

def seat(x, z, yaw, wide, y=None, tilt=(0, 0)):
    y = exact(x, z) if y is None else y
    stone(seats, (x, y + .2, z), (wide * .98, .5, .56), yaw, rough=.03, chips=random.choice((0, 1, 1, 2)), tint=random.choice(MASON).lerp(LINEN, .1), bevel=.045, ao=.3, moss=.18, pitch=tilt[0], roll=tilt[1])
# Where the lamps for the night stand (Assets/Echo/Scripts/Editor/EndlessArenaBuilder.cs): nothing may lie there.
LAMPS = [(sin(radians(a)) * 15.3, cos(radians(a)) * 15.3) for a in (0, 46, 89, 130, 160, 200, 230, 271, 314)]
by_a_lamp = lambda x, z, by=1.15: any(math.hypot(x - p, z - q) < by for p, q in LAMPS)
def rows_of_seats():
    for r, first, last in ((15.35, -20, 104), (17.95, 28, 64), (20.45, 30, 62)):
        a = first
        while a < last:
            wide = random.uniform(.9, 1.7)
            half = degrees(wide / r) / 2
            a += half
            x, z = sin(radians(a)) * r, cos(radians(a)) * r
            gone = n3(x, 11, z, .28) > .12 or random.random() < .12
            clear = min(min(ramp_at(x + dx, z + dz), 9) for dx, dz in ((0, 0),)) < -1.05 and max(open_at(x + cos(radians(a)) * e, z - sin(radians(a)) * e) for e in (-wide / 2, wide / 2)) < -.75
            clear = clear and ramp_at(x + cos(radians(a)) * wide / 2, z - sin(radians(a)) * wide / 2) < -.5 and ramp_at(x - cos(radians(a)) * wide / 2, z + sin(radians(a)) * wide / 2) < -.5
            if clear and not gone and not near_tower(x, z, .5) and not by_a_lamp(x, z):
                seat(x, z, a, wide)
            a += half
    # Some have slid down the hill.
    for x, z, yaw, tilt in ((-15.0, 3.2, 70, (4, 9)), (-14.6, -10.9, 30, (-6, 12)), (13.3, -11.2, -30, (8, -7)), (8.2, -14.6, 12, (-5, 10)), (-7.4, -14.4, -20, (10, 6)), (-15.6, 4.6, 84, (0, -14)), (-12.2, 8.2, 40, (12, 5))):
        if open_at(x, z) < -.3 and not by_a_lamp(x, z):
            seat(x, z, yaw, random.uniform(1., 1.5), tilt=tilt)
rows_of_seats()

# ---- the arches -------------------------------------------------------------------------------------------------------------------------------------------

def bridge(a, ra, b, rb, broken):
    """From a tower of the third level over a way to one of the second. broken: how much of its middle is gone (from, to), or None: only half its width."""
    a, b = V((a[0], 0, a[1])), V((b[0], 0, b[1]))
    d = (b - a).normalized()
    a, b = a + d * (ra - .35), b - d * (rb - .35)
    long, s_ = (b - a).length, V((-d.z, 0, d.x))
    if s_.x < 0:
        s_ = -s_
    yaw = degrees(math.atan2(d.x, d.z))
    ya, yb, crown_, peak = LEVELS[3], LEVELS[2], 3.78, .36
    def deck(t):
        if t < peak:
            u = t / peak
            return ya + (crown_ - ya) * sin(u * pi / 2)
        u = (t - peak) / (1 - peak)
        return crown_ + (yb - crown_) * (u - .30 * sin(u * 2 * pi) / (2 * pi) * 1.0)
    spring, rise = .95, 2.25
    under = lambda t: spring + rise * math.sqrt(max(0, 1 - (2 * t - 1) ** 2 / 1.0)) ** .92
    half = 1.18
    def width(t):
        """How far the deck reaches to its two sides."""
        if broken:
            return -half, half
        gone = smooth(.30, .40, t) * smooth(.74, .62, t)
        return -half, half - 1.0 * float(gone) + .12 * n3(t * 9, 1, 1)
    skip = lambda t: broken and broken[0] < t < broken[1]
    # The barrel: wedges, side by side across it.
    n = 15
    for i in range(n):
        w0, w1 = pi * i / n, pi * (i + 1) / n
        t0, t1 = .5 - .5 * cos(w0), .5 - .5 * cos(w1)
        tm = (t0 + t1) / 2
        lo, hi = width(tm)
        for j_ in range(2):
            e0, e1 = (lo, (lo + hi) / 2) if j_ == 0 else ((lo + hi) / 2, hi)
            if e1 - e0 < .3 or skip(tm) or broken and random.random() < .5 and (skip(tm - .06) or skip(tm + .06)):
                continue
            points = []
            for t, w in ((t0, w0), (t1, w1)):
                c = a + d * long * t
                for up in (0, .52):
                    lean = V((0, sin(w), 0)) - d * cos(w) * .9
                    p = c + V((0, under(t), 0)) + lean * up
                    p.y = min(p.y, deck(t) - .06)
                    points += [p + s_ * (e + (.03 if up else 0) * (1 if e > 0 else -1)) for e in (e0 + .012, e1 - .012)]
            hull(arch, points, random.choice(MASON) * (1. if i % 2 else .93), bevel=.035, ao=.12, jitter=.04, moss=.08)
    # What fills it up to the road, and the road.
    m = 13
    for i in range(m):
        t0, t1 = i / m, (i + 1) / m
        tm = (t0 + t1) / 2
        if skip(tm):
            continue
        lo, hi = width(tm)
        bottom = [max(under(t) + .42, .9 if .12 < t < .88 else .0) for t in (t0, t1)]
        tops = [deck(t) - .17 for t in (t0, t1)]
        if min(tops[0] - bottom[0], tops[1] - bottom[1]) > .06:
            cut_ = max(1, int((tops[0] - bottom[0]) / .55))
            for c_ in range(cut_):
                points = [a + d * long * (t + e_) + s_ * e + V((0, y0 + (y1 - y0) * f, 0)) for t, e_, y0, y1 in ((t0, .0015, bottom[0], tops[0]), (t1, -.0015, bottom[1], tops[1])) for e in (lo + .06, hi - .06) for f in (c_ / cut_ + .012, (c_ + 1) / cut_ - .012)]
                hull(arch, points, random.choice(MASON), bevel=.03, ao=.12, jitter=.05, moss=.1)
        e = lo
        while e < hi - .1:
            wide = min(random.uniform(.6, 1.05), hi - e)
            if hi - e - wide < .3:
                wide = hi - e
            points = [a + d * (long * t + g) + s_ * q + V((0, deck(t) + y, 0)) for t, g in ((t0, .012), (t1, -.012)) for q in (e + .012, e + wide - .012) for y in (0, -.2)]
            hull(arch, points, random.choice(PAVE), bevel=.03, ao=.1, jitter=.05, moss=.16)
            e += wide
        # What is left of its walls.
        for side in (-1, 1):
            if (tm < .24 or tm > .80 or side < 0 and n3(i, 3, side) > -.05) and not (broken and (skip(tm - .12) or skip(tm + .12))) and random.random() < .85:
                c = a + d * long * tm + s_ * ((lo if side < 0 else hi) + side * .02)
                tall = random.uniform(.28, .62)
                stone(arch, (c.x, deck(tm) + tall / 2 - .05, c.z), (.32, tall + .1, long / m * .96), yaw, rough=.03, chips=random.choice((1, 2)), tint=random.choice(MASON), bevel=.04, moss=.15)
    return deck
for i, ((ax, az), ar, (bx, bz), br) in enumerate(ARCHES):
    bridge((ax, az), ar, (bx, bz), br, None if i == 0 else (.36, .69))

# ---- the mouths --------------------------------------------------------------------------------------------------------------------------------------------------

def pennon(at, right, wide, long, dye, sign, torn=.5, phase=None, both_=True):
    """Cloth that hangs from a bar at this point: folds, a torn hem, a kingdom's sign."""
    at, right = V(at), V(right).normalized()
    out, phase = right.cross(UP).normalized(), random.uniform(0, 6.28) if phase is None else phase
    if out.z > 0:
        out = -out
    n, m = 8, 10
    ragged = [1 - torn * random.uniform(0, .42) * (1 if k % 2 else .35) for k in range(n)]
    fold = lambda u, v: .07 * sin(phase + u * 9) * (.3 + v) + .16 * v * sin(phase * 2 + v * 3.6 + u * 1.7)
    hang = lambda u, v: at + right * (u - .5) * wide * (1 - .10 * v) - UP * v * long + out * (.05 + fold(u, v))
    rows = [[hang(u, v * (ragged[k] if v > .55 else 1)) for k, u in enumerate(np.linspace(0, 1, n))] for v in np.linspace(0, 1, m)]
    base, dark, light = dye
    def paint(p):
        v, u = (at.y - p.y) / long, (p - at).dot(right) / wide + .5
        c = base.lerp(dark, clamp(.5 + .5 * sin(phase + u * 9) - .2)).lerp(dark, clamp(v - .55) * .9)
        return c.lerp(LINEN, .85) if (abs(u - .5) > .40 or .03 < v < .075) else c
    sheet(plants, rows, paint, lambda c: out)
    s_ = min(wide * .32, long * .2)
    centre = at - UP * long * .36 + out * (.10 + fold(.5, .36))
    mark(plants, centre, right, UP, s_, sign, light.lerp(LINEN, .3), out)

def flagpole(x, z, tall, dye, sign, yaw=0., y=None, wide=1.25, long=None, lean=0.):
    y = ground_at(x, z) if y is None else y
    put = frame((x, y - .3, z), yaw, lean, lean * .6)
    foot, top = put(V((0, 0, 0))), put(V((0, tall + .3, 0)))
    right = put(V((1, 0, 0))) - foot
    for _ in range(3):
        rock((x + random.uniform(-.35, .35), y + .08, z + random.uniform(-.3, .3)), (.8, .6, .7), random.uniform(0, 90), n=11, into=LEDGES[0], bevel=.05)
    tube(stones, foot, top, .085, .06, TIMBER[1], n=7, bevel=0)
    lump(stones, top + UP * .1, .15, GOLD_LIT, squash=1.35, n=8, bevel=0, ao=0)
    bar = top - UP * .22
    tube(stones, bar - right * wide * .58, bar + right * wide * .58, .045, .045, TIMBER[0], n=6, bevel=0)
    for e in (-1, 1):
        lump(stones, bar + right * wide * .6 * e, .075, GOLD, n=6, bevel=0, ao=0)
    pennon(bar - UP * .05, right, wide, long or tall * .55, dye, sign)

def dark_inside(put, half, spring, z0, z1, floor=-.1):
    """What one sees of the way behind a mouth: walls that lose themselves in violet dark."""
    near_, deep_ = lin("5a4668"), lin("241a34")
    profile = [(-half, floor), (-half, spring)] + [(-cos(t) * half, spring + sin(t) * half) for t in np.linspace(.25, pi - .25, 7)] + [(half, spring), (half, floor)]
    mid = put(V((0, spring * .7, (z0 + z1) / 2)))
    rows = [[put(V((x, y, z))) for x, y in profile] for z in (z0, (z0 + z1) / 2, z1)]
    at0, at1 = put(V((0, 0, z0))), put(V((0, 0, z1)))
    way = (at1 - at0).normalized()
    sheet(cliffs, rows, lambda p: near_.lerp(deep_, clamp((p - at0).dot(way) / (at1 - at0).length) ** .6), lambda c: mid - c)
    quad(cliffs, [put(V((x, y, z1))) for x, y in profile], deep_, at0 - at1)

def round_gate(i, half=1.85, spring=2.0, tints=MASON, tall_side=2, sign=None, keyhole=False):
    x, z = MOUTHS[i]
    u = V((x, 0, z)).normalized()
    c, yaw = u * 24.6, degrees(math.atan2(u.x, u.z))
    c.y = exact(c.x, c.z) - .02
    put, dye, kind = frame(c, yaw), KINGDOMS[BY_MOUTH[i]], BY_MOUTH[i]
    turn = frame((0, 0, 0), yaw)
    def piece(px, py, pz, size, roll=0., tint=None, chips=1, moss=.12, bevel=.05):
        stone(stones, put(V((px, py, pz))), size, yaw + random.uniform(-.8, .8), rough=.03, chips=chips, tint=tint or random.choice(tints), roll=roll, bevel=bevel, moss=moss, ao=.2)
    course = .5
    for e in (-1, 1):
        for k in range(int(round(spring / course))):
            piece(e * (half + .5), course * (k + .5), 0, (1.0 + .08 * (k % 2), course * .985, 1.5), chips=random.choice((0, 1, 1, 2)), tint=(dye[0].lerp(MASON[0], .35) if k == 2 else None))
        piece(e * (half + .5), spring + .06, 0, (1.22, .2, 1.66), tint=LINEN.lerp(MASON[0], .4))
        # The wall it stood in steps down into the hill.
        for k in range(tall_side + 2):
            top = (spring + 1.9 - k * .75) + random.uniform(-.2, .2)
            y = 0.
            while y < top - .2:
                piece(e * (half + 1.55 + k * 1.02), y + .3, .25 + .12 * k, (1.04, .59, 1.0), chips=random.choice((1, 1, 2)))
                y += .6
        rock(put(V((e * (half + 3.3), .7, .1))), (2.6, 2.6, 2.2), yaw + random.uniform(-20, 20), random.uniform(-6, 6), random.uniform(-6, 6), n=18, into=LEDGES[0])
        w_ = put(V((e * (half + .5), 0, 0)))
        solid(w_.x, w_.y - .4, w_.z, 1.05, 5.2, 1.6, yaw)
    n = 11
    for k in range(n):
        t = pi * (k + .5) / n
        wide, key_ = pi * (half + .42) / n, k == n // 2
        piece(cos(t) * (half + (.47 if key_ else .40)), spring + sin(t) * (half + (.47 if key_ else .40)), -.08 if key_ else 0, (wide * 1.0, 1.0 if key_ else .8, 1.72 if key_ else 1.5), roll=degrees(t) - 90,
              tint=dye[0].lerp(MASON[0], .25) if k % 2 == 0 and not key_ else LINEN.lerp(MASON[0], .3) if key_ else None)
    # Over it a cornice, broken at one end, and the kingdom's sign.
    for k, px in enumerate(np.arange(-half - .4, half + .5, .92)):
        if k == 4 and i % 2:
            continue
        piece(px, spring + half + 1.02 + random.uniform(-.03, .03), .05, (.92, .34, 1.7), roll=random.uniform(-1.5, 1.5), tint=random.choice(MASON).lerp(LINEN, .25), moss=.35)
    right = turn(V((1, 0, 0)))
    right = right if right.x > 0 else -right
    face = put(V((0, spring + half + .42, -1.0)))
    mark(stones, face - turn(V((0, 0, 1))) * .02, right, UP, .30, kind, GOLD_LIT, -u)
    rock(put(V((0, spring + half + 1.25, 1.5))), (half * 2 + 3.4, 1.9, 2.9), yaw, 4, 0, n=26, into=LEDGES[0], bevel=.09)
    dark_inside(put, half + .02, spring, .5, 1.75)
    for e in (-1, 1):
        # Cloth down both sides.
        p = put(V((e * (half + .95), spring + 1.55, -1.0)))
        tube(stones, p - right * .62, p + right * .62, .045, .045, TIMBER[0], n=6, bevel=0)
        pennon(p, right, 1.02, 2.5, dye, kind)

round_gate(4)
round_gate(5, tints=some("d6c6ae", "c9b7a2", "e0d2bc", "bca994", "cfbfa9"))
round_gate(1, half=1.95, spring=1.6, tall_side=0, tints=some("c0a8b4", "b097a8", "cfb9c0", "a48c9f", "c6b0b6"))

def cleft(i):
    """The mouth in the west: the hill itself has split, and the roots hold it open."""
    x, z = MOUTHS[i]
    u = V((x, 0, z)).normalized()
    c, yaw = u * 24.5, degrees(math.atan2(u.x, u.z))
    c.y = exact(c.x, c.z)
    put, dye = frame(c, yaw), KINGDOMS[BY_MOUTH[i]]
    for px, py, pz, size, roll, pitch in ((-3.1, 2.2, .3, (3.0, 6.2, 3.0), -13, 3), (3.2, 1.9, .2, (3.2, 5.6, 2.8), 12, 2), (-5.2, 1.2, .5, (2.8, 4.0, 2.6), -8, 0), (5.3, 1.0, .4, (2.8, 3.6, 2.6), 9, 0), (.3, 5.0, 1.0, (5.4, 1.9, 3.2), 5, 3), (-1.6, 5.7, 1.6, (2.6, 1.5, 2.4), -8, 0)):
        rock(put(V((px, py, pz))), size, yaw + random.uniform(-10, 10), pitch, roll, n=22, into=LEDGES[0], bevel=.1)
    dark_inside(put, 2.05, 2.2, .9, 1.85)
    for e in (-1, 1):
        w_ = put(V((e * 3.0, 0, .2)))
        solid(w_.x, w_.y - .4, w_.z, 1.9, 5.2, 2.2, yaw)
    # Roots.
    for start, bend, end, r in (((-1.6, 5.4, -.4), (-2.3, 3.0, -1.35), (-2.7, .1, -1.9), .17), ((1.2, 5.3, -.5), (2.1, 3.4, -1.3), (2.35, .1, -1.8), .20), ((.2, 5.5, -.6), (.9, 4.3, -1.25), (1.85, 3.3, -1.2), .12), ((-.8, 5.5, -.6), (-1.5, 4.4, -1.2), (-2.1, 3.6, -1.1), .11)):
        a, b, d = (V(q) for q in (start, bend, end))
        line = [a.lerp(b, t).lerp(b.lerp(d, t), t) + V((random.uniform(-.06, .06), 0, random.uniform(-.06, .06))) for t in np.linspace(0, 1, 7)]
        for k, (p, q) in enumerate(zip(line, line[1:])):
            tube(stones, put(p), put(q), r * (1 - .06 * k), r * (1 - .06 * (k + 1)), BARK[k % 3], n=6, bevel=0)
    right = frame((0, 0, 0), yaw)(V((1, 0, 0)))
    right = right if right.x > 0 else -right
    for e, long in ((-1, 2.3), (1, 2.0)):
        p = put(V((e * 2.55, 3.75, -1.75)))
        tube(stones, p - right * .6, p + right * .6, .05, .05, BARK[0], n=6, bevel=0)
        pennon(p, right, .98, long, dye, "wood", torn=.8)
    return put
CLEFT = cleft(0)

def adit(i):
    """In the south-west an old mine: timbers, and iron-red cloth."""
    x, z = MOUTHS[i]
    u = V((x, 0, z)).normalized()
    c, yaw = u * 24.4, degrees(math.atan2(u.x, u.z))
    c.y = exact(c.x, c.z)
    put, dye = frame(c, yaw), KINGDOMS[BY_MOUTH[i]]
    for k, pz in enumerate((-.1, 1.1)):
        for e in (-1, 1):
            tube(stones, put(V((e * 2.35, -.3, pz))), put(V((e * 2.0, 3.0, pz))), .23, .2, TIMBER[k], n=8, bevel=.02)
        tube(stones, put(V((-2.75, 3.12, pz))), put(V((2.75, 3.12 + .1 * k, pz))), .24, .22, TIMBER[2 - k], n=8, bevel=.02)
    for e in (-1, 1):
        tube(stones, put(V((e * 1.95, 2.2, -.12))), put(V((e * 1.2, 3.0, -.12))), .12, .12, TIMBER[3], n=6, bevel=0)
        for k in range(4):
            box(stones, put(V((e * 2.42, .45 + k * .66, .55))), (.12, .6, 1.5), yaw, tint=TIMBER[k], roll=e * 6, bevel=.02)
        rock(put(V((e * 3.9, 1.5, .5))), (2.6, 4.0, 2.8), yaw + random.uniform(-15, 15), 0, -e * 7, n=20, into=LEDGES[0], bevel=.09)
        w_ = put(V((e * 2.6, 0, .4)))
        solid(w_.x, w_.y - .4, w_.z, .9, 4.6, 1.8, yaw)
    for k in range(7):
        box(stones, put(V((-2.4 + k * .8, 3.44 + random.uniform(-.03, .03), .6))), (.74, .12, 2.1), yaw + random.uniform(-3, 3), tint=TIMBER[k % 4], bevel=.02)
    rock(put(V((0, 4.1, 1.4))), (6.6, 1.5, 3.0), yaw, 5, 0, n=24, into=LEDGES[0], bevel=.09)
    dark_inside(put, 1.95, 1.1, .4, 1.9)
    right = frame((0, 0, 0), yaw)(V((1, 0, 0)))
    right = right if right.x > 0 else -right
    p = put(V((0, 3.05, -.42)))
    for e in (-1, 1):
        pennon(p + right * e * 1.45, right, 1.0, 1.35, dye, "forge", torn=.9)
adit(2)

def vault(i):
    """In the south-east a cellar with a front like a small temple's, half sunk."""
    x, z = MOUTHS[i]
    u = V((x, 0, z)).normalized()
    c, yaw = u * 24.4, degrees(math.atan2(u.x, u.z))
    c.y = exact(c.x, c.z)
    put, dye, ivory = frame(c, yaw), KINGDOMS[BY_MOUTH[i]], some("ddcfb4", "cfbfa4", "e8dcc4", "c4b197")
    def piece(px, py, pz, size, roll=0., tint=None, chips=1, moss=.12):
        stone(stones, put(V((px, py, pz))), size, yaw, rough=.025, chips=chips, tint=tint or random.choice(ivory), roll=roll, bevel=.045, moss=moss, ao=.2)
    for e in (-1, 1):
        piece(e * 2.35, .16, 0, (.95, .34, 1.2))
        for k in range(4):
            tube(stones, put(V((e * 2.35, .32 + k * .62, 0))), put(V((e * 2.35, .93 + k * .62, 0))), .36 - .015 * k, .345 - .015 * k, ivory[k % 4], n=12, bevel=.02, moss=.1)
        piece(e * 2.35, 2.92, 0, (.95, .3, 1.1), tint=dye[0].lerp(ivory[0], .3))
        for k in range(3):
            piece(e * (3.4 + k * .1), .35 + k * .72, .35, (1.15, .71, 1.0), chips=2)
        rock(put(V((e * 4.7, .9, .5))), (2.2, 2.8, 2.4), yaw + random.uniform(-15, 15), 0, -e * 7, n=18, into=LEDGES[0], bevel=.09)
        w_ = put(V((e * 2.5, 0, .1)))
        solid(w_.x, w_.y - .4, w_.z, 1.0, 4.4, 1.4, yaw)
    for k in range(4):
        piece(-2.1 + k * 1.4, 3.3, 0, (1.39, .48, 1.15), chips=random.choice((0, 1, 2)))
    front = put(V((0, 0, 0)))
    gable = [put(V((px, py, pz))) for pz in (-.5, .5) for px, py in ((-3.0, 3.55), (2.3, 3.55), (2.3, 3.95), (.1, 4.75), (-3.0, 3.72))]
    hull(stones, gable, ivory[2], bevel=.05, moss=.25, ao=.1)
    right = frame((0, 0, 0), yaw)(V((1, 0, 0)))
    right = right if right.x > 0 else -right
    mark(stones, put(V((-.05, 4.05, -.55))), right, UP, .34, "crown", GOLD, -u)
    rock(put(V((0, 3.9, 1.9))), (6.6, 1.5, 2.6), yaw, 6, 0, n=24, into=LEDGES[0], bevel=.09)
    dark_inside(put, 1.95, 1.05, .4, 1.9)
    for e in (-1, 1):
        p = put(V((e * 1.5, 3.02, -.42)))
        pennon(p, right, .92, 1.5, dye, "crown", torn=.8)
vault(3)

# ---- on the stage in the north: a ring older than the kingdoms, broken, and what stood beside it ---------------------------------------------------------------

def great_ring(cx, cz, foot, radius=3.15):
    n, gone = 24, (3, 4, 5, 6)
    y = foot + radius + .15
    for k in range(n):
        if k in gone:
            continue
        t = 2 * pi * (k + .5) / n
        wide = 2 * pi * (radius + .42) / n
        lean = random.uniform(-.03, .03)
        stone(stones, (cx + cos(t) * radius, y + sin(t) * radius, cz + lean), (wide * .985, .98, 1.15), 0, rough=.03, chips=random.choice((0, 1, 1, 2)), tint=random.choice(PAVE), roll=degrees(t) - 90, bevel=.05, moss=.16 + .2 * (sin(t) > .5), ao=.15)
        for r_, w in ((radius - .2, .09), (radius + .24, .05)):
            a, b = 2 * pi * (k + .04) / n, 2 * pi * (k + .96) / n
            quad(stones, [V((cx + cos(q) * s, y + sin(q) * s, cz - .60 + lean)) for s, q in ((r_ - w, a), (r_ + w, a), (r_ + w, b), (r_ - w, b))], GOLD_LIT.lerp(MASON[0], clamp(n3(k, r_, 1, .8))), V((0, 0, -1)))
    for x, z, size, yaw in ((cx + 4.4, cz - 1.0, (1.2, .95, 1.1), 24), (cx + 5.0, cz + .1, (1.0, .9, 1.05), 60)):
        stone(stones, (x, exact(x, z) + .32, z), size, yaw, rough=.04, chips=2, tint=PAVE[0], roll=18, bevel=.05, moss=.25)
great_ring(0, 25.0, 3.35)

def column(x, z, drums, y=None, capital=False, r=.46):
    y = exact(x, z) if y is None else y
    stone(stones, (x, y + .12, z), (1.25, .34, 1.25), random.uniform(-3, 3), rough=.02, chips=1, tint=MASON[2], bevel=.05, moss=.2)
    at = y + .28
    for k in range(drums):
        tall, shift = random.uniform(.72, .82), random.uniform(-.025, .025)
        tint = random.choice(MASON) if k not in (1,) else FRIEZE[3][1].lerp(MASON[0], .25)
        tube(stones, (x + shift, at, z), (x + shift, at + tall * .985, z), r * (1 - .025 * k), r * (1 - .025 * (k + 1)), tint, n=12, bevel=.03, moss=.12, ao=.14)
        at += tall
    if capital:
        stone(stones, (x, at + .11, z), (1.15, .24, 1.15), 0, rough=.02, chips=1, tint=LINEN.lerp(MASON[0], .4), bevel=.05, moss=.3)
    solid(x, y - .3, z, r * 1.8, at - y + .6, r * 1.8, 0)
column(-4.0, 23.3, 5, capital=True)
column(4.3, 23.2, 5, capital=True)
column(-5.9, 22.9, 2)
column(13.4, 19.4, 4, capital=True)
column(15.3, 18.0, 2)
column(17.0, 16.4, 4)
column(22.6, 3.1, 2)
column(-18.3, 14.9, 1)
# One lies where it fell.
for k in range(3):
    a = V((11.6 + k * .92, 1.2 + .42, -12.6 - k * .34))
    tube(seats, a, a + V((.80, .0, -.29)), .42, .41, MASON[k], n=12, bevel=.03, moss=.25)

# ---- banners over the hills ---------------------------------------------------------------------------------------------------------------------------------------

for x, z, tall, kind, yaw in ((-6.9, 24.6, 5.2, "peak", 8), (6.9, 24.6, 5.2, "tide", -8), (-13.4, 20.2, 4.9, "wood", -20), (13.4, 20.2, 4.9, "fen", 20), (23.2, -1.2, 3.6, "crown", 30), (-23.3, -1.0, 3.6, "forge", -30)):
    flagpole(x, z, tall, KINGDOMS[kind], kind, yaw=yaw, lean=random.uniform(-3, 3))

# ---- the rim's rock ----------------------------------------------------------------------------------------------------------------------------------------------------

def rim_rocks():
    placed = []
    for level, tall in ((1.2, 2.6), (2.9, 3.2), (4.8, 3.2)):
        a = -118.
        while a < 118:
            w = random.uniform(1.8, 4.2)
            a += degrees(w * .5 / 25.6)
            u = V((sin(radians(a)), 0, cos(radians(a))))
            r = next((q for q in np.arange(24.7, 28.5, .15) if ground_at(u.x * q, u.z * q) > level + .5), None)
            here = r is not None and open_at(u.x * 25, u.z * 25) < -1.6 and abs(a) > 11 and n3(u.x * 6, level, u.z * 6, .9) < .28
            if here:
                deep = random.uniform(1.6, 2.6)
                c = u * (max(r + .1, 24.6 + deep * .42))
                top = level + tall / 2 + random.uniform(-.3, .4)
                rock((c.x, top - tall / 2 + .3, c.z), (w * 1.05, tall * random.uniform(1.05, 1.4), deep), a + random.uniform(-14, 14), random.uniform(-6, 5), random.uniform(-7, 7), n=random.choice((14, 17, 20)), into=LEDGES[0], bevel=.09)
            a += degrees(w * .42 / 25.6)
    # A low wall behind the hollow, and stones along the southern rim.
    for a in np.arange(121, 240, 3.1):
        u = V((sin(radians(a)), 0, cos(radians(a))))
        q = RAIL + random.uniform(.25, .7)
        x, z = u.x * q, u.z * q
        if open_at(x, z) > -.05 and abs(x) > 6:
            continue
        if abs(x) < 4.4:
            continue
        s_ = random.uniform(.7, 1.6)
        rock((x, ground_at(x, z) + .12, z), (s_ * 1.4, s_ * .8, s_), a + random.uniform(-30, 30), n=13, into=LEDGES[0], bevel=.06)
rim_rocks()
for x in np.arange(-4.2, 4.3, 1.05):
    z = -math.sqrt(max(0, (HOLLOW_R + .55) ** 2 - x * x)) + HOLLOW[1]
    stone(seats, (x, .38, z), (1.02, .8, .62), degrees(math.atan2(x, z - HOLLOW[1])), rough=.04, chips=random.choice((1, 2)), tint=random.choice(MASON), bevel=.05, moss=.3)

# ---- woods, grass, flowers ------------------------------------------------------------------------------------------------------------------------------------------------

LEAVES = {"maple": (MAPLE[2], MAPLE[0], MAPLE[3]), "gold": (AMBER_[2], AMBER_[0], AMBER_[3]), "rust": (RUST[2], RUST[0], RUST[3]), "olive": (OLIVE_[2], OLIVE_[0], OLIVE_[3])}
def tree(x, z, tall, kind, y=None, fine=True):
    y = ground_at(x, z) if y is None else y
    lean, turn, tints = random.uniform(.03, .10) * tall, random.uniform(0, 6.28), LEAVES[kind]
    line = [V((x + cos(turn) * lean * sin(t * 2.4), y - .4 + tall * .62 * t, z + sin(turn) * lean * sin(t * 2.4))) for t in (0, .35, .7, 1)]
    bark = random.choice(BARK) if kind != "gold" else lin("9c8878")
    for k, (p, q) in enumerate(zip(line, line[1:])):
        tube(stones if fine else plants, p, q, tall * (.040 - .008 * k), tall * (.032 - .008 * k), bark, n=6, bevel=0)
    r = tall * .235
    tops = [line[-1] + UP * r * .75] + ([line[-1] + V((cos(turn + a) * r * 1.02, random.uniform(-.35, .25) * r, sin(turn + a) * r * 1.02)) for a in np.arange(0, 6.2, 6.2832 / random.choice((4, 5)))] if fine else [line[-1] + V((cos(turn) * r * .8, -.1 * r, sin(turn) * r * .8)), line[-1] - V((cos(turn) * r * .8, .2 * r, sin(turn) * r * .8))])
    for k, c in enumerate(tops):
        if fine and k:
            tube(stones, line[2], c, tall * .015, tall * .008, bark, n=5, bevel=0)
        blob(plants, c, r * random.uniform(.88, 1.12) * (1.1 if k == 0 else 1), [t * random.uniform(.94, 1.06) for t in tints], squash=.78, leaves=11 if fine else 0, size=tall * .034, under=0 if k == 0 else .06)
TREES = []
def woods():
    # The great maple over the north-west hill, and an old golden one across from it.
    for x, z, tall, kind in ((-17.4, 19.2, 8.6, "maple"), (18.0, 18.9, 7.8, "gold"), (-24.8, 13.4, 6.4, "rust"), (25.6, 12.8, 6.6, "maple"), (-10.8, 26.6, 6.6, "gold"), (11.6, 26.6, 6.2, "rust")):
        TREES.append((x, z, 3.))
        tree(x, z, tall, kind)
    tries, near_ones, far_ones = 0, 0, 0
    while tries < 26000 and (near_ones < 22 or far_ones < 62):
        tries += 1
        a, r = radians(random.uniform(-180, 180)), 25.6 + 34 * random.random() ** 1.25
        x, z = sin(a) * r, cos(a) * r
        off, fine = abs(degrees(a)), r < 33 and abs(degrees(a)) < 100
        if (near_ones if fine else far_ones) >= (22 if fine else 62) or abs(x) < 7 and z > 0 and r < 60 or open_at(x, z) > -1.7 or abs(z) > 58 or abs(x) > 58:
            continue
        y, tall = ground_at(x, z), random.uniform(3.8, 6.6) * (1 if fine else 1.15)
        if off > 128:
            tall = random.uniform(2.8, 4.)
            if y + tall * .9 > .2 + (r - 24) * .02 or r < 33:
                continue
        if n3(x, 4, z, .085) < -.22 or any(math.hypot(x - p, z - q) < (s + tall * .28) * .62 for p, q, s in TREES) or hides(x, z, y + tall) or max(abs(ground_at(x + .7, z) - y), abs(ground_at(x, z + .7) - y)) > 1.2:
            continue
        TREES.append((x, z, tall * .3))
        mood = n3(x, 14, z, .07) + random.uniform(-.25, .25)
        kind = "maple" if mood > .16 else "gold" if mood > -.06 else "rust" if mood > -.24 else "olive"
        tree(x, z, tall, kind, fine=fine)
        near_ones, far_ones = near_ones + fine, far_ones + (not fine)
    print("[land] trees", near_ones, far_ones, "tries", tries)
woods()

def level_at(x, z):
    return int(level_of(np.array([f(x, z) for f in field_at])))
def bushes():
    count, tries = 0, 0
    while count < 28 and tries < 6000:
        tries += 1
        a, r = random.uniform(-180, 180), random.uniform(17.5, 29)
        x, z = sin(radians(a)) * r, cos(radians(a)) * r
        s_ = random.uniform(.45, .95)
        if open_at(x, z) > -1.1 or ramp_at(x, z) > -1.4 or 19 < r < 23.6 and random.random() < .75 or abs(x) < 7 and abs(z) > 22 or near_tower(x, z, .9):
            continue
        walls_ = min(abs(field_at[k](x, z)) for k in range(3))
        y = ground_at(x, z)
        if r < RAIL and walls_ < s_ * .9 or hides(x, z, y + s_ * 1.2):
            continue
        kind = random.choice(("maple", "gold", "rust", "olive", "olive", "rust"))
        for k in range(random.choice((2, 3, 3))):
            t, off_ = random.uniform(0, 6.28), 0 if k == 0 else s_ * .75
            blob(plants, (x + cos(t) * off_, y + s_ * (.42 if k == 0 else .2), z + sin(t) * off_), s_ * (.8 if k == 0 else .55), LEAVES[kind], squash=.75, rough_=.5, leaves=12 if k == 0 else 7, size=.13)
        count += 1
bushes()

def grass():
    # Thick along the edges and at the foot of the walls; thin where people walk.
    for k, lines in EDGES.items():
        for line, _ in lines:
            for p, d, w in runs(line, (.5, .95)):
                n, low, high = side_of(p, d, k)
                if high - low < .3:
                    continue
                if random.random() < .62:
                    q = p - n * random.uniform(.3, .75)
                    tuft(plants, (q.x, high - .02, q.z), random.uniform(.26, .46), random.choice((3, 4, 5)), (GRASS[k][2], GRASS[k][3]))
                if n.z < .3 and random.random() < .55:
                    q = p + n * random.uniform(.12, .4)
                    tuft(plants, (q.x, low - .02, q.z), random.uniform(.24, .5), random.choice((3, 4)), (GRASS[k - 1][2], GRASS[k - 1][3]))
    count, tries = 0, 0
    while count < 620 and tries < 12000:
        tries += 1
        a, r = random.uniform(0, 6.283), random.uniform(14.2, 27.5)
        x, z = sin(a) * r, cos(a) * r
        if n3(x, 6, z, .3) + random.uniform(-.3, .3) < 0 or open_at(x, z) > .5 and random.random() < .85 or ramp_at(x, z) > .2 or near_tower(x, z, .1):
            continue
        level, y = level_at(x, z), ground_at(x, z)
        if abs(ground_at(x + .3, z) - y) > .3 or abs(ground_at(x, z + .3) - y) > .3:
            continue
        g = GRASS[level]
        if level == 3 or level == 2 and random.random() < .25:
            # Heather: upright sprigs, and pale plumes among the straw.
            tuft(plants, (x, y - .02, z), random.uniform(.3, .5), 5, (GRASS[3][2], GRASS[3][3]) if level == 3 else (lin("c9a07c"), lin("ecd2ae")))
        else:
            tuft(plants, (x, y - .02, z), random.uniform(.2, .42) * (1.25 if level == 2 else 1), random.choice((3, 4, 5)), (g[2], g[3]))
        count += 1
    for cx, cz, radius, _ in TOWERS:
        for _ in range(16):
            a = random.uniform(0, 6.283)
            x, z = cx + sin(a) * (radius + .22), cz + cos(a) * (radius + .22)
            tuft(plants, (x, ground_at(x + sin(a) * .2, z + cos(a) * .2) - .03, z), random.uniform(.24, .44), random.choice((3, 4)), (GRASS[0][2], GRASS[0][3]))
    # In the joints of the paving, out at its edge.
    for _ in range(150):
        a, r = random.uniform(0, 6.283), random.uniform(10.5, 14.4)
        x, z = sin(a) * r, cos(a) * r
        if r < 12.6 and random.random() < .7 or any(math.hypot(x - sx, z - sz) < q + .1 for (sx, sz), q, _ in STONES):
            continue
        tuft(plants, (x, -.02, z), random.uniform(.12, .24), 3, (GRASS[0][2], GRASS[0][3]))
grass()

def strokes():
    """The painter's brush: long dabs over the grass, a little lighter or darker than what they lie on."""
    count = 0
    while count < 780:
        a, r = random.uniform(0, 6.283), 14.3 + 10.4 * random.random()
        x, z = sin(a) * r, cos(a) * r
        level, bend = level_at(x, z), a + pi / 2 + random.uniform(-.35, .35) + .8 * n3(x, 2, z, .12)
        if near_tower(x, z, .1) or min(abs(f(x, z)) for f in field_at) < .5:
            continue
        count += 1
        d, long, wide = V((sin(bend), 0, cos(bend))), random.uniform(.25, .6), random.uniform(.05, .11)
        s_, g = V((-d.z, 0, d.x)), GRASS[level]
        on_way = open_at(x, z) > .3 or ramp_at(x, z) > 0
        tint = PACKED.lerp(EARTH, random.uniform(.2, .7)) * random.uniform(.95, 1.04) if on_way else random.choice((g[3], g[3] * 1.06, g[2], g[2] * .9, RUST[1].lerp(g[0], .5)))
        c = V((x, 0, z))
        ring = [c - d * long, c - s_ * wide, c + d * long, c + s_ * wide]
        if max(ground_at(p.x, p.z) for p in ring) - min(ground_at(p.x, p.z) for p in ring) > .22:
            continue
        quad(plants, [V((p.x, ground_at(p.x, p.z) + .016, p.z)) for p in ring], [tint] * 4, UP)
strokes()

def flowers():
    white, violet, yellow, rose = lin("f3ead8"), lin("9a84c4"), lin("ecc75c"), lin("d995a4")
    beds = 0
    while beds < 46:
        a, r = random.uniform(0, 6.283), random.uniform(14.6, 24)
        x, z = sin(a) * r, cos(a) * r
        level = level_at(x, z)
        if level == 3 or open_at(x, z) > .2 or ramp_at(x, z) > -.3 or near_tower(x, z, .8):
            continue
        beds += 1
        tint = random.choice((white, violet, violet, yellow) if level < 2 else (white, rose, violet))
        for _ in range(random.randint(4, 8)):
            px, pz = x + random.gauss(0, .5), z + random.gauss(0, .5)
            if level_at(px, pz) != level or math.hypot(px, pz) < 14.2:
                continue
            up = random.uniform(.12, .26)
            flower(plants, (px, ground_at(px, pz) + up, pz), random.uniform(.10, .16), up=V((random.uniform(-.3, .3), 1, random.uniform(-.7, .1))), tint=tint * random.uniform(.92, 1.04))
flowers()

def litter():
    """Fallen leaves: thick under the trees, blown into the corners, a few over the paving."""
    some_ = MAPLE[:2] + AMBER_[:2] + RUST[:2]
    for _ in range(950):
        a, r = random.uniform(0, 6.283), 24.2 * random.random() ** .5
        x, z = sin(a) * r, cos(a) * r
        gust = n3(x, 21, z, .22)
        near_tree = min((math.hypot(x - p, z - q) for p, q, _ in TREES), default=99)
        if gust + (.5 if near_tree < 6 else 0) + (.18 if r > 14 else -.12) + random.uniform(-.3, .3) < .2:
            continue
        y = max(ground_at(x, z), .0 if r < 14.2 else -9) + .022
        lean = V((random.uniform(-.25, .25), 1, random.uniform(-.25, .25))).normalized()
        u = lean.cross(V((0, 0, 1))).normalized()
        w = u.cross(lean)
        leaf(plants, V((x, y, z)), u, w if u.cross(w).y > 0 else -w, random.uniform(.07, .13), .6, random.choice(some_) * random.uniform(.9, 1.1))
litter()

def vines():
    """Creeper, gone red, down the masonry."""
    for k, lines in EDGES.items():
        for line, _ in lines:
            for p, d, w in runs(line, (1.5, 3.2)):
                n, low, high = side_of(p, d, k)
                if n.z > .2 or high - low < .8 or n3(p.x, 31, p.z, .35) < .08:
                    continue
                tints = (MAPLE[0], RUST[0], OLIVE_[0], MAPLE[1])
                for _ in range(11):
                    v = random.random() ** 1.6
                    at = p + d * random.uniform(-.55, .55) * (1 - .5 * v) + n * random.uniform(.10, .16) + UP * (high + .05 - v * (high - low) * .95)
                    leaf(plants, at, (d + UP * random.uniform(-.4, .4)).normalized(), (UP + n * random.uniform(.1, .6)).normalized(), random.uniform(.11, .18), .75, random.choice(tints) * random.uniform(.9, 1.12))
vines()

# ---- the country beyond, sky and cloud ------------------------------------------------------------------------------------------------------------------------------------------

def lay_far():
    xs, zs = spread((-420, -80, 17), (-80, 80, 8), (80, 420, 17)), spread((-160, 60, 14), (60, 220, 7.5), (220, 640, 16))
    x, z = np.meshgrid(xs, zs)
    y = far_height(x, z)
    y = np.where((np.abs(x) < 60) & (z < 62), -40, y)
    points, faces, colors, n = [V(p) for p in zip(x.ravel(), y.ravel(), z.ravel())], [], [], len(xs)
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            for q in ([k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1], [k * n + i, (k + 1) * n + i + 1, k * n + i + 1]):
                a, b, c = (points[j] for j in q)
                if max(a.y, b.y, c.y) < -24 or min(a.y, b.y, c.y) < -39 or min(a.z, b.z, c.z) < 0:
                    continue
                normal, m = (b - a).cross(c - a).normalized(), (a + b + c) / 3
                wood_ = noise.noise(m * .021)
                tint = GRASS[2][0].lerp(RUST[0], clamp(wood_ * 2.4)).lerp(OLIVE_[1], clamp(-wood_ * 2.2)).lerp(MAPLE[1], clamp(noise.noise(m * .034 + V((9, 9, 9))) * 1.6 - .2))
                bare = CRAG[int(m.y / 9 + 40) % 5].lerp(DEEP, .2)
                tint = tint.lerp(bare, clamp((.80 - normal.y) * 5)).lerp(lin("f0e8ea"), clamp((m.y - 92) / 22))
                faces.append(q)
                colors.append(aired(tint * (.70 + .38 * max(0, normal.dot(SUN)) + random.uniform(-.03, .03)), m.x, m.z))
    far.add(points, faces, colors)
lay_far()

# Woods over the nearer hills, and what is left of an aqueduct across the valley.
for _ in range(200):
    a, r = radians(random.uniform(-64, 64)), random.uniform(66, 190)
    x, z = sin(a) * r, cos(a) * r
    if z < 63 or noise.noise(V((x * .03, 5, z * .03))) < -.12:
        continue
    s_, y = random.uniform(2.6, 5.4), float(far_height(np.array([x]), np.array([z]))[0])
    tints = LEAVES[random.choice(("maple", "gold", "rust", "rust", "olive", "gold"))]
    c, points, ring = V((x, y + s_ * .5, z)), [], np.arange(0, 6.2, 6.2832 / 6)
    points = [c + V((0, s_ * .85, 0))] + [c + V((cos(t) * s_ * .9 * random.uniform(.8, 1.15), s_ * .15, sin(t) * s_ * .9 * random.uniform(.8, 1.15))) for t in ring] + [c + V((cos(t) * s_ * .6, -s_ * .8, sin(t) * s_ * .6)) for t in ring]
    for k in range(6):
        j_ = (k + 1) % 6
        quad(far, [points[0], points[1 + k], points[1 + j_]], [aired(tints[2] * (1.02 if sin(ring[k]) < 0 else .86), x, z)] + [aired(tints[1], x, z)] * 2, points[1 + k] - c + UP)
        quad(far, [points[1 + k], points[1 + j_], points[7 + j_], points[7 + k]], [aired(tints[1], x, z)] * 2 + [aired(tints[0], x, z)] * 2, points[1 + k] - c)
highland.viaduct((-66, 148), (58, 176), 21, -16, 9, 4.2)

HORIZON, MIDDLE, ZENITH = lin("f7dcc4"), lin("b9c6e2"), lin("6f9bd2")
def heaven(p):
    e = clamp((p.y + 6) / 520)
    warm = clamp(.5 - p.x / 900) * clamp(1 - e * 3)
    return HORIZON.lerp(MIDDLE, clamp(e * 3.6)).lerp(ZENITH, clamp((e - .2) * 1.6)).lerp(lin("ffd9a8"), warm * .5)
dome = [[(sin(a) * cos(e) * 800, sin(e) * 800 - 40, cos(a) * cos(e) * 800) for a in np.linspace(-pi, pi, 49)] for e in np.radians([-6, 0, 3, 6, 10, 15, 21, 28, 38, 52, 70, 89.9])]
sheet(sky, dome, heaven, lambda c: V((0, 60, 0)) - c)

def bank(x, y, z, r, puffs):
    for k in range(puffs):
        a, s_ = random.uniform(0, 2 * pi), random.uniform(0, 1) ** .7
        c = V((x + cos(a) * r * s_ * 1.9, y + r * .1 * (1 - s_), z + sin(a) * r * s_ * .5))
        q = r * random.uniform(.3, .6) * (1.2 - .6 * s_)
        verts, faces_ = highland.SMALL
        points = [c + V((v.x, max(v.y, -.25) * .6, v.z)) * q * (1 + .3 * noise.noise(v * 1.5 + c)) for v in verts]
        shade = [lin("d9c6d6").lerp(lin("fff4e6"), clamp((p.y - c.y + q * .2) / (q * .6))) for p in points]
        clouds.add(points, faces_, [[shade[i] for i in f] for f in faces_])
for x, y, z, r in ((-150, 92, 420, 42), (60, 118, 460, 50), (210, 84, 400, 38), (-300, 120, 360, 46), (330, 126, 380, 44), (-30, 70, 520, 34)):
    bank(x, y, z, r, 7)
for x, z, r in ((-30, 118, 13), (26, 126, 14), (-62, 132, 13), (66, 150, 15)):
    bank(x, -11, z, r, 6)
