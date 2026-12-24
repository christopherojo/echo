"""Claude's Pipback: a porcelain beetle the size of a pear basket (docs/splashart/27-pipbacks.png).

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=looks]]
Closed it is a cracked white egg, mended with gold and held by brass staples. On its feet the upper half is a dome on six thin
legs. Before a leap both halves spring open, and a red-tipped spike stands up out of violet works.
The egg is round about its long axis (+Y, the way it faces), so its lower plates slide up under the upper ones along that round.
The bone "body" sits in the middle of the egg: turn it about that point to let it roll. Clips stay in place. It faces +Y.
Writes Pipback.fbx, Pipback_Animations.fbx, Pipback.materials.json, Pipback.blend and contact.json.
"""
import sys
sys.dont_write_bytecode = True
from pathlib import Path
_claude = Path(__file__).resolve().parents[2]
sys.path[:0] = [str(_claude), str(_claude / "HighmarchFoes"), str(_claude / "FenlightFoes")]
from fenkit import *
import toonkit

ROOT = Path(__file__).resolve().parent
start("PB", "e3c4ff", 27)
CREAM, CREAM_LIT, CREAM_OLD, INSIDE, INSIDE_DARK = lin("ece0d2"), lin("faf3e9"), lin("d6c3af"), lin("77628a"), lin("4f3f63")
GOLD, GOLD_LIT, GOLD_DARK = lin("9f783a"), lin("cfa655"), lin("5f4325")
LEG_, LEG_LIT, LEG_DARK, CLAW = lin("6e5042"), lin("a47d62"), lin("40302d"), lin("c99a66")
WORKS, WORKS_DARK, RED, RED_LIT = lin("503070"), lin("251637"), lin("8f1720"), lin("d23a34")
ramp = lambda x, a, b: clamp((x - a) / (b - a))
china = dict(bevel=0, tone=(.87, 1.03), jitter=.012)
brass = dict(bevel=0, tone=(.52, 1.30), jitter=.03)
wood = dict(bevel=0, tone=(.52, 1.24), jitter=.06)

# ---- the egg: round about Y, a little narrower in front ---------------------------------------------------------------
L, R, HIGH = .32, .24, .075                      # half its length, its thickest radius, how far its feet lift it
C = V((0, 0, R))
girth = lambda ph: R * cos(radians(ph)) * (1 - .10 * sin(radians(ph))) / 1.0025
def egg(th, ph, out=0.):
    """th: degrees round from the top towards its right; ph: degrees from the thickest part to the front tip. Point and normal."""
    s, c, t = sin(radians(th)), cos(radians(th)), radians(ph)
    dr = R * (-sin(t) * (1 - .10 * sin(t)) - .10 * cos(t) * cos(t))
    n = V((s * L * cos(t), -dr, c * L * cos(t))).normalized()
    r = girth(ph)
    return C + V((s * r, L * sin(t), c * r)) + n * out, n
middle = lambda ph: 11 * sin(radians(ph * 2.1 + 20)) + 4 * sin(radians(ph * 5.3))      # where the two halves meet
gape = lambda ph: 2.6 + 8.5 * math.exp(-((ph - 26) / 17) ** 2) + (4.5 if -37 < ph < -12 else 0)       # how wide the crack stands there
split_r = lambda ph: 40 - 8 * sin(radians(ph * 2.4 - 30)) - 3 * sin(radians(ph * 7))
split_l = lambda ph: -65 - 9 * sin(radians(ph * 1.9 + 60)) - 3 * sin(radians(ph * 6))
hair = lambda ph, at: 1.4 + 6.6 * math.exp(-((ph - at) / 17) ** 2)
waist = lambda ph: 101 + 3 * sin(radians(ph * 4 + 40))
under = lambda ph: 178 + 0 * ph

# ---- skeleton ---------------------------------------------------------------------------------------------------------
HINGE = {1: V((.105, 0, R - .125)), -1: V((-.105, 0, R - .125))}
S0, SPRING, SPIKE = V((0, -.02, R + .060)), .185, .400          # foot of the spring, its length, the spike's
TIP = S0 + Z * (SPRING + SPIKE)
THIGH, SHIN = .175, .305
LEGS = {}
for n, (hx, hy), (fx, fy) in (("f", (.095, .125), (.30, .37)), ("m", (.115, .0), (.43, .03)), ("b", (.095, -.125), (.32, -.33))):
    for side, q in (("r", 1), ("l", -1)):
        h, s = V((q * hx, hy, R - .075)), V((q * fx, fy, .004 - HIGH))
        out = (s - h) * V((1, 1, 0))
        LEGS[n + side] = (h, s, V((out.x, out.y, 0)).normalized())
def knee(h, s, pole):
    e = s - h
    g = e.length
    e.normalize()
    along = (THIGH ** 2 - SHIN ** 2 + g * g) / (2 * g)
    pole = (pole - e * pole.dot(e)).normalized()
    return h + e * along + pole * math.sqrt(max(0, THIGH ** 2 - along ** 2))
ROD = {q: (C + V((q * .125, 0, -.035)), C + V((q * .200, 0, -.01))) for q in (1, -1)}      # from the body to the shell
bones = [("root", (0, 0, 0), (0, 0, .15), None), ("body", C, C + Y * .15, "root"), ("works", C + V((0, .02, .07)), C + V((0, .02, .15)), "body")]
for s, q in (("r", 1), ("l", -1)):
    bones += [(f"shell_{s}", HINGE[q], HINGE[q] + Y * .1, "body"), (f"low_{s}", C + X * q * .05, C + X * q * .05 + Y * .1, f"shell_{s}"),
              (f"rod_{s}", ROD[q][0], ROD[q][1], "body")]
bones += [("spring", S0, S0 + Z * .08, "body"), ("spike", S0 + Z * SPRING, S0 + Z * (SPRING + .15), "spring"), ("tip", TIP, TIP + Z * .05, "spike")]
CHAIN, FOLD = {}, {}
for n, (h, s, out) in LEGS.items():
    k = knee(h, s, Z + out * .25)
    bones += [(f"leg_{n}_a", h, k, "body"), (f"leg_{n}_b", k, s, f"leg_{n}_a")]
    CHAIN[n] = Chain(h, k, s, Z + out * .25)
    q = 1 if h.x > 0 else -1
    # Folded: the shins cross each other along the middle of the egg.
    FOLD[n] = {"f": (C - Y * .235, V((-q * .22, .95, .24))), "m": (C + Y * .215, V((-q * .8, .03, .6))), "b": (C + Y * .215, V((-q * .59, .64, .49)))}[n[0]]
rig = skeleton(bones)
body = only("body")

# ---- the shells ---------------------------------------------------------------------------------------------------------
def porcelain(p):
    k = noise.noise(p * 7)
    return CREAM.lerp(CREAM_LIT, ramp(k, .05, .5)).lerp(CREAM_OLD, .55 * ramp(-k, .12, .5)).lerp(CREAM_OLD, .5 * ramp(.10 - (p.z - .0), 0, .2) * 0)
PHS = [-84, -74, -62, -49, -38, -36, -24, -13, -10, 3, 16, 29, 42, 55, 67, 77, 85]
FEW = [-84, -68, -46, -20, 8, 34, 56, 73, 85]
def chipped(edge, much=1.5):
    """The same edge with small chips; both sides of a crack share it."""
    chips = {ph: random.uniform(-much, much) for ph in PHS}
    return lambda ph: edge(ph) + chips[ph]
def plate(lo, hi, weight, n, out=0., thick=.013, rows=PHS):
    grid = [[egg(lerp(lo(ph), hi(ph), j / n), ph, out) for j in range(n + 1)] for ph in rows]
    o = sheet(grid, porcelain, weight, thick, False, **china)
    layer = o.data.color_attributes["Shade"].data
    for f in o.data.polygons:
        a = f.center - C
        ph = math.degrees(math.asin(clamp(a.y / L, -1, 1)))
        if abs(f.normal.dot(egg(math.degrees(math.atan2(a.x, a.z)), ph)[1])) < .5 and abs(math.degrees(math.atan2(a.x, a.z)) - middle(ph)) > 14:
            for i in f.loop_indices:                 # gold along the breaks, bare china where the halves meet
                layer[i].color = (*(GOLD_LIT * random.uniform(.8, .95)), 1)
        elif f.normal.dot(V((a.x, a.y * .3, a.z)).normalized()) < -.2:
            for i in f.loop_indices:
                p = o.data.vertices[o.data.loops[i].vertex_index].co
                c = INSIDE.lerp(INSIDE_DARK, clamp(.45 + 1.1 * noise.noise(p * 9)))
                layer[i].color = (*(c * random.uniform(.94, 1.04)), 1)
def ribbon_on(points, wide, tint, weight, out=.0030, **kw):
    """A flat painted line on the egg; points are (th, ph)."""
    bm = bmesh.new()
    at = [egg(th, ph, out) for th, ph in points]
    rows = []
    for i, (p, n) in enumerate(at):
        d = (at[min(i + 1, len(at) - 1)][0] - at[max(i - 1, 0)][0]).normalized()
        s = d.cross(n).normalized() * wide * (1 if 0 < i < len(at) - 1 else .7)
        rows.append((bm.verts.new(p - s), bm.verts.new(p + s)))
    for (a, b), (c, d) in zip(rows, rows[1:]):
        f = bm.faces.new((a, b, d, c))
        f.normal_update()
        if f.normal.dot(at[0][1]) < 0:
            f.normal_flip()
    commit(bm, tint, weight, bevel=0, keep=True, **{"tone": (.9, 1.1), "jitter": .06, **kw})
def crackle(lo, hi, weight, count_, out=.0030):
    """Gold in the glaze: the borders between scattered cells."""
    a0, a1 = min(lo(ph) for ph in PHS), max(hi(ph) for ph in PHS)
    tall = lambda ph: L * radians(ph) * .93
    seeds, tries = [], 0
    while tries < 3000:
        tries += 1
        th, ph = random.uniform(a0 - 12, a1 + 12), math.degrees(math.asin(random.uniform(-.985, .985)))
        apart = count_ * random.choice((.72, .85, 1.0, 1.25, 1.45))         # big cells and small ones
        if all(math.hypot(radians(th - t) * girth((ph + q) / 2), tall(ph) - tall(q)) > max(apart, w) for t, q, w in seeds):
            seeds.append((th, ph, apart * .9))
    flat = [(radians(t) * R * .86, tall(q)) for t, q, _ in seeds]
    for i in range(len(flat)):
        for j in range(i):
            (ax, ay), (bx, by) = flat[i], flat[j]
            mx, my, dx, dy = (ax + bx) / 2, (ay + by) / 2, ay - by, bx - ax
            t0, t1 = -9., 9.
            for k, (cx, cy) in enumerate(flat):
                if k in (i, j):
                    continue
                # Keep the part of the line that is nearer to i than to k.
                nx, ny = cx - ax, cy - ay
                off = nx * ((ax + cx) / 2 - mx) + ny * ((ay + cy) / 2 - my)
                den = nx * dx + ny * dy
                if abs(den) < 1e-9:
                    if off < 0:
                        t0, t1 = 1, 0
                elif den > 0:
                    t1 = min(t1, off / den)
                else:
                    t0 = max(t0, off / den)
            if t1 - t0 < 1e-4 or random.random() < .08:
                continue
            at = lambda t: (math.degrees((mx + dx * t) / (R * .86)), math.degrees((my + dy * t) / (L * .93)))
            inside_ = [t for t in steps(t0, t1, 12) if abs(at(t)[1]) < 82 and lo(at(t)[1]) + 1 < at(t)[0] < hi(at(t)[1]) - 1]
            if len(inside_) > 3:
                ribbon_on([at(inside_[0]), at(inside_[-1])], random.choice((.0012, .0016, .0021, .0030)), GOLD if random.random() < .7 else GOLD_LIT, weight, out)
def quantised(edge):
    """An edge as the plates really have it: straight between the rows."""
    def at(ph):
        ph = clamp(ph, PHS[0], PHS[-1])
        a, b = next((a, b) for a, b in zip(PHS, PHS[1:]) if ph <= b)
        return lerp(edge(a), edge(b), (ph - a) / (b - a))
    return at
def piece(lo, hi, bone, n, cells, out=0., thick=.013, rows=PHS):
    plate(lo, hi, only(bone), n, out, thick, rows)
    if cells:
        crackle(quantised(lo), quantised(hi), only(bone), cells, out + .0030)

mid, cut_l, cut_r = chipped(middle), chipped(split_l, 2.), chipped(split_r, 2.)
hem_r, hem_l = chipped(waist, 1.2), chipped(waist, 1.2)
piece(lambda ph: mid(ph) + gape(ph), lambda ph: cut_r(ph) - hair(ph, 8), "shell_r", 3, .056)
piece(lambda ph: cut_r(ph) + hair(ph, 8), lambda ph: hem_r(ph), "shell_r", 5, .056)
piece(lambda ph: cut_l(ph) + hair(ph, -18), lambda ph: mid(ph) - gape(ph), "shell_l", 5, .056)
piece(lambda ph: -hem_l(ph), lambda ph: cut_l(ph) - hair(ph, -18), "shell_l", 3, .056)
for s, bone in ((1, "low_r"), (-1, "low_l")):
    lo_, hi_ = (lambda ph: 97 + 2 * sin(ph)), (lambda ph: 177.5 - 2.5 * math.exp(-((ph + 10) / 25) ** 2))
    if s > 0:
        piece(lo_, hi_, bone, 5, .070, -.0165, .010, FEW)
    else:
        piece(lambda ph: -hi_(ph), lambda ph: -lo_(ph), bone, 5, .070, -.0165, .010, FEW)

def staple(a, b, weight, high=.017, thick=.0115):
    """A brass cramp over a crack, from (th, ph) to (th, ph): a square bar with a collar at each foot."""
    p, q = egg(*a, 0)[0], egg(*b, 0)[0]
    n = egg((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)[1]
    d = (q - p).normalized()
    s = d.cross(n).normalized()
    top = max((egg((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, high)[0] - p).dot(n), high)
    box = lambda c, w, h0, h1, l: [c + s * w * e + n * h + d * l * g for e in (-1, 1) for h in (h0, h1) for g in (-1, 1)]
    hull([v + s * thick * e + n * h - d * g for v, g in ((p, thick * .9), (q, -thick * .9)) for e in (-1, 1) for h in (-.004, top - .008)] + [v + s * thick * .8 * e + n * top for v in (p.lerp(q, .08), p.lerp(q, .92)) for e in (-1, 1)],
         GOLD_LIT * .95, weight, **brass)
    for v, e in ((p, a), (q, b)):
        m = egg(*e)[1]
        lathe(v - m * .003, m, ((0, thick * 1.75), (.0085, thick * 1.55)), GOLD * .92, weight, 7, caps=(False, True), tone=(.62, 1.1))
for ph in (42, -8, -50):
    c = split_r(ph)
    staple((c - 6 - hair(ph, 8), ph + 3), (c + 7 + hair(ph, 8), ph - 2), only("shell_r"))
for ph in (27, -34):
    c = split_l(ph)
    staple((c - 6 - hair(ph, -18), ph - 2), (c + 6 + hair(ph, -18), ph + 3), only("shell_l"))
for ph, s in ((56, 1), (0, -1), (-42, -1)):
    # Hooks that reach over the edge and take hold of the other half when it is shut.
    c = middle(ph)
    staple((c + s * (gape(ph) + 7), ph), (c - s * (gape(ph) + 4), ph + 4), only("shell_r" if s > 0 else "shell_l"))
for s in (1, -1):
    # Over the waist: they hold the lower plates in.
    for ph in (22 * s - 6,):
        staple((s * 93, ph), (s * 106, ph + 2), only("shell_r" if s > 0 else "shell_l"), .012, .0095)

# A brass boss at both ends, where all the plates meet.
for e in (1, -1):
    lathe(C + Y * (L - .010) * e, Y * e, ((0, .029), (.010, .024), (.015, .010)), GOLD, only("shell_r"), 7, caps=(False, True), tone=(.6, 1.2))
# Dark violet behind the long cracks, so that the plates put away under them don't show white.
for bone, line, at_ in (("shell_r", split_r, 8), ("shell_l", split_l, -18)):
    bm = bmesh.new()
    rows = [[bm.verts.new(egg(line(ph) + e * (hair(ph, at_) + 4), ph, -.0175)[0]) for e in (-1, 1)] for ph in PHS[2:-2]]
    for (a, b), (c, d) in zip(rows, rows[1:]):
        f = bm.faces.new((a, b, d, c))
        f.normal_update()
        if f.normal.dot(f.calc_center_median() - C) < 0:
            f.normal_flip()
    commit(bm, WORKS, only(bone), bevel=0, keep=True, tone=(.7, .9))
# Violet light behind the cracks, on the inside of each half.
def spark(path, weight, thick=.0036, deep=-.0145):
    tube([egg(th, ph, deep + random.uniform(-.006, .002))[0] for th, ph in path], [thick * (.5 if i in (0, len(path) - 1) else random.uniform(.8, 1.2)) for i in range(len(path))], GLOW, weight, n=3, bevel=0, mat="glow", tone=(1, 1), jitter=0)
for bone, line, a, b in (("shell_r", split_r, -34, 40), ("shell_l", split_l, -46, 12), ("shell_r", lambda ph: middle(ph) + 4, 2, 54), ("shell_l", lambda ph: middle(ph) - 3, -4, 46)):
    spark([(line(ph) + random.uniform(-5, 5), ph) for ph in steps(a, b, 5)], only(bone))
    m = (a + b) / 2
    spark([(line(m) + random.uniform(-3, 3), m), (line(m + 8) - 9, m + 9), (line(m + 16) + 8, m + 18)], only(bone), .0038)

# ---- the works ------------------------------------------------------------------------------------------------------------
inside = lambda th, y, k: C + V((sin(radians(th)) * k, y, cos(radians(th)) * k))
ys = steps(-.215, .125, 5)
fit = lambda y, q: q * girth(math.degrees(math.asin(clamp(y / L, -1, 1))))
# A trough of dark wood, brass at its brim, violet and tangled inside.
rings([[inside(th, y, fit(y, .74)) for th in range(84, 277, 24)] + [inside(276, y, fit(y, .74) * .5), inside(84, y, fit(y, .74) * .5)][:0] for y in ys], lambda p: LEG_DARK.lerp(LEG_, clamp(.4 + noise.noise(p * 14))), body, **wood)
rings([[C + V((sin(radians(th)) * fit(y, .70), y, cos(radians(th)) * (.062 + .014 * sin(th * .13 + y * 40)))) for th in (-84, -56, -28, 0, 28, 56, 84)] for y in ys], lambda p: WORKS.lerp(WORKS_DARK, clamp(.5 + 1.2 * noise.noise(p * 16))), body, **wood)
oval_ = lambda k, z: [V((cos(a) * .172 * k, sin(a) * .222 * k, R + z)) for a in [2 * pi * j / 14 for j in range(14)]]
rings([[V((p.x, min(p.y, .135), p.z)) for p in l] for l in (oval_(.90, -.028), oval_(1.01, -.030), oval_(1.02, .012), oval_(.88, .016))], GOLD, body, closed=True, **brass)
def hoop(y, r, wide, thick, a0, a1, n, tint, tilt=0.):
    """A brass bow over the works, like a horse's collar."""
    path = []
    for th in steps(a0, a1, n):
        o = V((sin(radians(th)), 0, cos(radians(th))))
        path.append([C + o * q + Y * (y + e + tilt * cos(radians(th))) for q, e in ((r - thick, -wide), (r, -wide), (r, wide), (r - thick, wide))])
    rings(path, tint, body, **brass)
def bow(y, rx, rz, deep, wide, a0, a1, n, tint, lean):
    """The horse's collar over its face: it leans forward and is wider than high."""
    path = []
    for th in steps(a0, a1, n):
        s, c = sin(radians(th)), cos(radians(th))
        at_ = lambda q, e: C + V((s * (rx - q), y + e + lean * c, c * (rz - q) - .055))
        path.append([at_(deep, -wide), at_(0, -wide), at_(-.004, 0), at_(0, wide), at_(deep, wide)])
    rings(path, tint, body, **brass)
bow(.140, .168, .150, .026, .021, -104, 104, 11, GOLD_LIT * .95, .022)
hoop(-.135, .165, .015, .020, -100, 100, 8, GOLD_DARK * 1.2)
for th in (-52, 0, 52):
    s, c = sin(radians(th)), cos(radians(th))
    stud(C + V((s * .172, .140 + .022 * c, c * .154 - .055)), (s, 0, c), .0105, GOLD_LIT, body, tone=(.7, 1.2))
# Behind, the works lie open too: a violet mouth under the back bow.
rings([[C + V((sin(radians(th)) * r, y, cos(radians(th)) * r * .92 - .004)) for th in steps(-140, 140, 9)] for y, r in ((-.213, .124), (-.236, .090), (-.242, .02))], lambda p: WORKS.lerp(WORKS_DARK, clamp(.4 + 1.3 * noise.noise(p * 22))), body, caps=(False, True), **wood)
# Its face: brass plates, one on the other, a slot for an eye.
FACE = V((0, .95, -.18)).normalized()
side_ = X
up_ = side_.cross(FACE).normalized()
def shield(at_, rx, rz, h, tint, n=10, top=.55):
    loops = []
    for q, d in ((1., 0.), (1., h * .6), (.86, h)):
        loops.append([at_ + side_ * cos(a) * rx * q * (1 + .12 * max(0, -sin(a))) + up_ * sin(a) * rz * q * (top if sin(a) > 0 else 1) + FACE * d for a in [2 * pi * (k + .5) / n for k in range(n)]])
    rings(loops, tint, body, **brass)
shield(C + V((0, .122, -.050)), .132, .100, .044, GOLD_DARK * 1.35, 12, 1.05)
shield(C + V((0, .164, -.056)), .090, .066, .022, GOLD, 8, .95)
shield(C + V((0, .185, -.060)), .060, .042, .015, GOLD_LIT, 8, .95)
for z in (.011, -.011):
    hull([C + V((0, .199, -.063)) + side_ * x + up_ * (z + e) + FACE * d for x in (-.026, .026) for e in (-.0035, .0035) for d in (-.01, .0065)], GOLD_DARK * .55, body, bevel=0, tone=(1, 1))
# Lightning: it stands up out of the trough and forks towards the shells.
def bolt(a, b, thick, forks=1, n=5):
    a, b = V(a), V(b)
    d = b - a
    pts = [a + d * t + (V((random.uniform(-1, 1), random.uniform(-1, 1), random.uniform(-.6, .6))) * d.length * .16 if 0 < i < n else V()) for i, t in enumerate(steps(0, 1, n))]
    tube(pts, [thick * lerp(1.1, .35, i / n) for i in range(n + 1)], GLOW, body, n=3, bevel=0, mat="glow", tone=(1, 1), jitter=0)
    for _ in range(forks):
        m = pts[random.choice((1, 2))]
        bolt(m, m + d * random.uniform(.45, .65) + V((random.uniform(-.03, .03), random.choice((-1, 1)) * random.uniform(.05, .08), random.uniform(-.02, .03))), thick * .7, 0, 2)
for q in (1, -1):
    for y0, y1, x1, z1, fork in ((.08, .115, .138, .125, 1), (.03, .035, .188, .085, 1), (-.03, -.055, .165, .125, 0), (-.08, -.120, .150, .080, 1)):
        bolt(C + V((q * .040, y0, .055)), C + V((q * x1, y1, z1)), .0066, fork)
    for x0, y0, x1, y1 in ((.12, .10, .05, -.09), (.13, -.03, .035, .10), (.10, -.12, .03, .03)):
        # And it crawls over the trough.
        lay = lambda x, y: C + V((q * x, y, .076 * math.sqrt(max(.02, 1 - (x / fit(y, .70)) ** 2)) + .006))
        bolt(lay(x0, y0), lay(x1, y1), .0064, 0, 4)
    bolt(C + V((q * .03, -.236, -.03)), C + V((q * .085, -.226, .055)), .0058, 0, 3)
# Telescopes that push the halves out.
for q, s in ((1, "r"), (-1, "l")):
    for y in (.075, -.085):
        a, b = (v + Y * y for v in ROD[q])
        tube([a, a.lerp(b, .55)], (.013, .013), GOLD_DARK * 1.2, body, n=5, **brass)
        tube([a.lerp(b, -1.2), a.lerp(b, .8), b], (.009, .009, .009), GOLD_LIT, lambda p, b=b, s=s: {f"shell_{s}": 1} if (p - b).length < .012 else {f"rod_{s}": 1}, n=4, **brass)

# ---- the spring and the spike ------------------------------------------------------------------------------------------------

def between(t):
    return lambda p: {"spring": 1 - t, "spike": t} if 0 < t < 1 else {"spring" if t <= 0 else "spike": 1}
lathe(S0 - Z * .02, Z, ((0, .055), (.018, .060), (.032, .040)), GOLD_DARK * 1.2, only("spring"), 9, **{k: v for k, v in brass.items() if k != "bevel"})
tube([S0, S0 + Z * SPRING * .5, S0 + Z * SPRING], (.021, .021, .021), LEG_DARK * 1.3, lambda p: between(ramp(p.z, S0.z, S0.z + SPRING))(p), n=6, **wood)
for i, (t, r) in enumerate(((.16, .064), (.42, .070), (.68, .070))):
    # Coils, each a little crooked.
    ax = V((.20 * (-1) ** i, .12, 1)).normalized()
    band(S0 + Z * SPRING * t, ax, r - .019, r, .0100, GOLD if i % 2 else GOLD_LIT * .92, between(t), 10, **brass)
spike_ = only("spike")
SP = S0 + Z * SPRING
band(SP + Z * .004, Z, .028, .070, .015, GOLD_LIT, spike_, 10, **brass)
band(SP + Z * .036, Z, .024, .050, .012, GOLD, spike_, 9, **brass)
def spike_tint(p):
    t = (p.z - SP.z) / SPIKE
    return LEG_LIT.lerp(GOLD, .6).lerp(RED, ramp(t, .36, .58)).lerp(RED_LIT, ramp(t, .66, .92)) * (1 + .15 * noise.noise(p * 20))
bend = lambda t: V((.014 * sin(t * pi * 1.2), .010 * sin(t * pi), 0))
rings([[SP + Z * (.04 + (SPIKE - .04) * t) + bend(t) + V((cos(a) * r * (1.12 if j % 2 else .92), sin(a) * r * (1.12 if j % 2 else .92), 0)) for j, a in enumerate([2 * pi * j / 8 for j in range(8)])] for t, r in ((0, .034), (.18, .036), (.40, .031), (.62, .023), (.84, .011), (1., .0012))], spike_tint, spike_, bevel=0, tone=(.60, 1.26), jitter=.03)
for t, a, long in ((.24, .4, .046), (.33, 3.4, .044), (.49, .1, .050), (.55, 2.9, .042)):
    o = V((cos(a), sin(a), 0))
    b = SP + Z * (.04 + (SPIKE - .04) * t) + bend(t) + o * lerp(.034, .018, t)
    s = V((-sin(a), cos(a), 0))
    hull([b + s * .009 - Z * .012, b - s * .009 - Z * .012, b + Z * .022 - o * .006, b - o * .012, b + o * long * .5 + Z * .003, b + o * long + Z * .026], lambda p, b=b: LEG_LIT.lerp(GOLD_LIT, clamp((p - b).length * 18)), spike_, bevel=0, tone=(.62, 1.2))

# ---- legs: bent twigs with knobs, a cuff where they leave the body, a hooked claw ------------------------------------------------
twig = lambda p: LEG_.lerp(LEG_LIT, clamp(.35 + 1.1 * noise.noise(p * 26))).lerp(LEG_DARK, .6 * ramp(-noise.noise(p * 12), .1, .4))
for n, (h, s, out) in LEGS.items():
    k = CHAIN[n].k
    a, b = only(f"leg_{n}_a"), only(f"leg_{n}_b")
    q = 1 if h.x > 0 else -1
    d, u, w = frame_of(k - h)
    band(h + d * .024, d, .020, .043, .017, LEG_, body, 7, **wood)
    tube([h - d * .03, h + d * .055, h.lerp(k, .72), k], (.023, .024, .020, .024), twig, a, n=5, rough=.08, **wood)
    e, _, _ = frame_of(s - k)
    lift = (V((out.x, out.y, .2)) - e * V((out.x, out.y, .2)).dot(e)).normalized()          # outwards, square to the shin
    ball(k, .0285, twig, b, 6, tone=(.6, 1.2))
    hull([k + lift * .020 + V((0, 0, .012)), k + e * .03 + lift * .02, k - e * .012 + lift * .012, k + lift * .044 + e * .004], twig, b, bevel=0, tone=(.6, 1.2))
    m = k.lerp(s, .46) + lift * .012
    tube([k, k.lerp(s, .24) + lift * .004, m, k.lerp(s, .54) + lift * .014], (.022, .0165, .0235, .0165), twig, b, n=6, rough=.08, **wood)
    hull([m + lift * .012 - e * .016, m + lift * .010 + e * .020, m + lift * .040 + e * .014, m + lift * .016 + frame_of(e)[1] * .010, m + lift * .016 - frame_of(e)[1] * .010], twig, b, bevel=0, tone=(.6, 1.2))
    tube([k.lerp(s, .53) + lift * .014, k.lerp(s, .74) + lift * .022, k.lerp(s, .90) + lift * .014, s], (.017, .0145, .010, .0012), lambda p, k=k, s=s: twig(p).lerp(CLAW, ramp((p - k).length, SHIN * .72, SHIN)), b, n=6, bevel=0, tone=(.6, 1.22))

# ---- poses -----------------------------------------------------------------------------------------------------------------
ALL = tuple(LEGS)
HALF = {q: [egg(q * th, ph, .002)[0] for th in range(4, 180, 8) for ph in range(-80, 81, 10)] for q in (1, -1)}
TRIPOD = {"fr": 0, "ml": 0, "br": 0, "fl": 1, "mr": 1, "bl": 1}
BASE = dict(x=0., y=0., z=HIGH, pitch=0., roll=0., yaw=0., open_r=0., open_l=0., splay=0., part=0., rise=0., tilt=0., nest=80., fold=0., air=0., up=0., aim=0., ext=-.115, slide=0.,
            sx=0., sy=0., sz=0., drop=0., rock_r=0., rock_l=0., **{f"{n}_{k}": 0. for n in ALL for k in ("x", "y", "z")})
STOW = (V((0, -.225, R + .012)), 91.)                # where the spring's foot lies and how far the spike leans when it is put away
def solve(p):
    d = {"root": Matrix()}
    B = d["body"] = move((p["x"], p["y"], p["z"])) @ turn(C, -p["yaw"], "Z") @ turn(C, p["pitch"], "X") @ turn(C, p["roll"], "Y")
    d["works"] = B
    for s, q in (("r", 1), ("l", -1)):
        S = B @ move((q * .078 * p["part"], 0, .115 * p["part"])) @ turn(HINGE[q], -q * p["splay"], "Z") @ turn(HINGE[q], q * (p[f"open_{s}"] + p[f"rock_{s}"]), "Y")
        if p["drop"] or p["sz"] or p["sx"]:
            # Broken off, each half lies where it falls, on its round back.
            low = min((S @ v).z for v in HALF[q])
            S = move((q * p["sx"], p["sy"] * q, p["sz"] - p["drop"] * low)) @ S
        d[f"shell_{s}"] = S
        # The rods slide out of the body towards the shell; broken off, they go with it.
        a, b = ROD[q]
        way = (S @ b - B @ a).normalized().lerp(S.to_3x3() @ (b - a).normalized(), ramp(p["drop"], .1, .7)).normalized()
        d[f"rod_{s}"] = move(S @ b) @ ((B.to_3x3() @ (b - a).normalized()).rotation_difference(way).to_matrix() @ B.to_3x3()).to_4x4() @ move(-b)
        shut = 1 - ramp(p["nest"], 0, 40)
        away = ramp(p["nest"], 10, 45)               # put away, it lies a little deeper
        d[f"low_{s}"] = S @ move((q * (.007 * shut - .010 * away), 0, -.012 * shut - .006 * away)) @ turn(C, -q * p["nest"], "Y")
    u = p["up"]
    foot_ = STOW[0].lerp(S0, u) + Y * p["slide"]
    J = d["spring"] = B @ move(foot_ - S0 + Z * p["rise"]) @ turn(S0, -p["tilt"], "Y") @ turn(S0, -lerp(STOW[1], p["aim"], u), "X")
    d["spike"] = J @ move((0, 0, p["ext"]))
    d["tip"] = d["spike"]
    inside_ = B.inverted()
    for n, (h, s, out) in LEGS.items():
        step = V((p[n + "_x"] * (1 if h.x > 0 else -1), p[n + "_y"], p[n + "_z"]))
        ground = inside_ @ (s + Z * HIGH + step)
        goal = ground.lerp(s + step, p["air"])
        f, pole = FOLD[n]
        g = p["fold"]
        goal = goal.lerp(f, g)
        CHAIN[n].pole = (Z + out * .25).lerp(pole, g)
        a, b, end = CHAIN[n].solve(goal)
        if g == 0 and p["air"] == 0 and step.z < .001:
            fault("foot_" + n, (end - goal).length)
        d[f"leg_{n}_a"], d[f"leg_{n}_b"] = B @ a, B @ b
    return d
every = lambda k, v, which=ALL: {f"{n}_{k}": v for n in which}
def of(*parts, **more):
    """One pose made of several; the later ones win."""
    out = {}
    for k in (*parts, more):
        out.update(k)
    return out
make = lambda name, *keys, also=None: clip(name, BASE, solve, *keys, also=also)
STEP = .085
def patter(f):
    """Two quick rounds of three and three in sixteen frames."""
    out = {"z": .010 * cos(4 * pi * f / 8), "roll": 3.5 * sin(2 * pi * f / 8), "yaw": 3. * cos(2 * pi * f / 8), "pitch": 1.5 * sin(4 * pi * f / 8), "open_r": 1.2 + 1.2 * sin(4 * pi * f / 8), "open_l": 1.2 + 1.2 * sin(4 * pi * f / 8 + 1)}
    for n in ALL:
        t = (f / 8 + .5 * TRIPOD[n]) % 1
        if t < .5:                                   # on the ground, going back
            out[n + "_y"] = STEP * (1 - 4 * t)
        else:
            k = (t - .5) * 2
            out[n + "_y"], out[n + "_z"] = -STEP * cos(pi * k), .060 * sin(pi * k)
    return out
def rest_a_while(f):
    out = {"z": .008 * sin(2 * pi * f / 40), "roll": 1.6 * sin(2 * pi * f / 40 + 1), "pitch": 1.6 * sin(4 * pi * f / 40), "open_r": 1.4 + 1.4 * sin(4 * pi * f / 40), "open_l": 1.4 + 1.4 * sin(4 * pi * f / 40)}
    for n, a in (("fr", 8), ("ml", 26)):             # now one foot taps, now another
        t = ramp(f, a, a + 6)
        out[n + "_z"], out[n + "_y"] = .035 * abs(sin(2 * pi * t)), .02 * sin(pi * t)
    return out
EGG = of(every("x", 0.), every("y", 0.), every("z", 0.), z=0., fold=1., nest=0., open_r=0., open_l=0., splay=0., part=0., rise=0., tilt=0., up=0., ext=-.115, air=0., pitch=0., roll=0., yaw=0.)
OPEN = dict(z=HIGH + .02, open_r=22., open_l=22., splay=19., part=1., nest=46., up=1., aim=20., tilt=26., ext=0., pitch=3.)
CROUCH = of(every("x", .03), z=.045, open_r=27., open_l=27., splay=22., part=1.05, nest=46., up=1., aim=4., tilt=30., ext=-.040, pitch=12., slide=-.01, fr_y=.05, fl_y=-.02, fl_z=.13, fl_x=-.10)
FLY = of(every("y", -.22), every("z", .06), every("x", -.03), z=.42, open_r=54., open_l=54., splay=34., part=.9, nest=60., up=1., aim=86., tilt=0., rise=.085, ext=.045, pitch=6., air=1., slide=.04, fr_y=-.10, fl_y=-.10)
DIVE = of(FLY, z=.20, pitch=-30., aim=94., ext=.03, fr_y=.0, fl_y=.0, mr_y=-.10, ml_y=-.10, fr_z=.06, fl_z=.06)
STUCK = of(z=.045, y=.0, pitch=-36., open_r=84., open_l=84., splay=16., part=.9, nest=60., aim=99., ext=-.03, slide=.04, air=0., fr_y=.05, fl_y=.05, fr_x=.06, fl_x=.06, fr_z=0., fl_z=0., mr_x=.02, ml_x=.02, mr_y=.05, ml_y=.05, mr_z=0., ml_z=0., br_x=0., bl_x=0., br_y=.05, bl_y=.05, br_z=.20, bl_z=.20)
def struggle(f):
    k = ramp(f, 1, 4) * (1 - ramp(f, 17, 20))
    return {"roll": 5 * sin(f * 1.3) * k, "yaw": 5 * sin(f * 1.3 + .7) * k, "br_z": .05 * sin(f * 1.9) * k, "bl_z": .05 * sin(f * 1.9 + pi) * k, "br_y": .05 * cos(f * 1.9) * k, "bl_y": .05 * cos(f * 1.9 + pi) * k, "open_r": 5 * sin(f * 1.3) * k, "open_l": -5 * sin(f * 1.3) * k}
CLIPS = [
    make("Idle", (0, "line", {}), (40, "line", {}), also=rest_a_while),
    make("Walk", (0, "line", {}), (16, "line", {}), also=patter),
    # An egg out of the air: it bounces once, then finds its feet.
    make("Appear", (0, "line", of(EGG, z=1.9, roll=-70., pitch=22.)), (6, "in", dict(z=0., roll=0., pitch=0.)), (9, "out", dict(z=.17, roll=24., pitch=-8.)), (12, "in", dict(z=0., roll=0., pitch=0.)),
         (15, "out", dict(nest=84., fold=.25, z=.05, open_r=9., open_l=9.)), (19, "out", dict(fold=0., z=HIGH + .035, open_r=14., open_l=14., **every("x", .02))), (24, "inout", BASE)),
    make("Curl", (0, "line", OPEN), (2, "out", dict(z=HIGH + .05, open_r=44., open_l=44.)), (5, "in", dict(z=.03, open_r=12., open_l=12., splay=0., part=.2, nest=60., up=.08, tilt=0., ext=-.11, fold=.75, pitch=0.)), (8, "out", of(EGG, open_r=3., open_l=3., z=-.0)), (10, "line", EGG)),
    make("Rolled", (0, "line", EGG), (30, "line", EGG)),
    # It opens the wrong way up in its head: sways, shakes, stands.
    make("Uncurl", (0, "line", EGG), (4, "out", dict(nest=84., fold=.2, z=.055, open_r=16., open_l=16., roll=12.)), (7, "out", dict(fold=0., z=HIGH + .02, roll=-13., pitch=7., open_r=8., open_l=20.)), (10, "inout", dict(roll=9., pitch=-4., open_r=12., open_l=4.)), (14, "inout", BASE)),
    # Down it goes, open spring the shells, up comes the spike and leans back.
    make("Ready", (0, "line", {}), (4, "out", dict(z=.025, pitch=-7., open_r=-1., open_l=-1., **every("x", .02))), (9, "out", dict(z=.14, pitch=4., open_r=32., open_l=32., splay=20., part=1.12, nest=44., up=1., aim=24., tilt=18., ext=.02, **every("x", .0))), (16, "inout", CROUCH), (24, "line", of(CROUCH, z=.030, aim=-4., tilt=33., ext=-.062, pitch=17., open_r=31., open_l=31.)),
         also=lambda f: {"roll": 1.6 * sin(f * 2.6) * ramp(f, 14, 18), "aim": 2.2 * sin(f * 2.9) * ramp(f, 14, 18), "open_r": 2.5 * sin(f * 2.4) * ramp(f, 12, 17), "open_l": 2.5 * sin(f * 2.4 + 1) * ramp(f, 12, 17)}),
    make("Leap", (0, "line", of(CROUCH, z=.030, aim=-4., tilt=33., ext=-.062, pitch=17., open_r=31., open_l=31.)), (4, "out", of(FLY, z=.30, pitch=16., aim=66.)), (9, "out", FLY), (16, "in", DIVE)),
    make("Land", (0, "line", DIVE), (2, "in", STUCK), (4, "out", dict(z=.025, pitch=-39.)), (17, "line", dict(z=.045, pitch=-35.)), (20, "in", of(OPEN, z=HIGH + .06, pitch=17., aim=0., tilt=8., rise=0., ext=.03, air=0., slide=0., **every("x", 0.), **every("y", 0.), **every("z", 0.))), (24, "inout", OPEN)),
    # It can only be hurt while it is open, so this one begins and ends open.
    make("Hit", (0, "line", OPEN), (2, "out", of(OPEN, y=-.06, z=.05, pitch=17., roll=9., open_r=52., open_l=40., aim=-22., tilt=44., ext=-.05, **every("x", .02))), (5, "inout", of(OPEN, y=-.01, pitch=-5., roll=-5., open_r=15., open_l=26., aim=36., tilt=12., ext=.02)), (10, "spring", OPEN)),
    # It bursts: the halves are thrown off to both sides and rock on their backs; what was inside sinks down between them.
    make("Fall", (0, "line", {}), (3, "out", dict(z=HIGH + .07, pitch=10., open_r=50., open_l=50., part=1., nest=40., up=.6, aim=0., ext=.02, sx=.03, sz=.06, drop=.15, **every("z", .03))),
         (10, "in", dict(z=-.045, pitch=-3., open_r=112., open_l=112., nest=0., sx=.33, sy=.05, sz=0., drop=1., up=1., aim=62., ext=-.02, **every("x", .07), **every("z", 0.))), (14, "out", dict(aim=88., ext=-.04, z=-.055)),
         (26, "line", dict(open_r=106., open_l=106., aim=93., **every("x", .03), **every("y", 0.))),
         also=lambda f: {"rock_r": 22 * sin((f - 10) * .75) * math.exp(-(f - 10) * .16) * ramp(f, 9, 11), "rock_l": 19 * sin((f - 10) * .68 + .4) * math.exp(-(f - 10) * .15) * ramp(f, 9, 11), **{f"{n}_z": .05 * ramp(f, 14, 26) for n in ("fr", "bl")}, **{f"{n}_x": -.21 * ramp(f, 2, 8) for n in ("mr", "ml")}}),
]
beetle, _ = finish(ROOT, "Pipback", rig, "PipbackBody", actions=CLIPS, strength=1.7)

# ---- what the game needs to know ---------------------------------------------------------------------------------------------
def posed(clip_, frame):
    rest(rig)
    rig.animation_data.action = next(a for a in bpy.data.actions if a.name == clip_)
    bpy.context.scene.frame_set(frame)
def path(clip_, bone):
    """[frame, to its right, up, ahead] for every frame of a clip."""
    out = []
    for f in range(1, int(next(a for a in bpy.data.actions if a.name == clip_).frame_range[1]) + 1):
        posed(clip_, f)
        h = rig.pose.bones[bone].head
        out.append([f, round(h.x, 3), round(h.z, 3), round(h.y, 3)])
    return out
tally = {}
for f in beetle.data.polygons:
    name = beetle.vertex_groups[beetle.data.vertices[f.vertices[0]].groups[0].group].name[:5]
    tally[name] = tally.get(name, 0) + len(f.vertices) - 2
print("WHERE", tally)
posed("Rolled", 1)
ev = beetle.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
co = [v.co.copy() for v in ev.vertices]
print("EGG size", [round(max(v[i] for v in co) - min(v[i] for v in co), 3) for i in range(3)], "middle", [round((max(v[i] for v in co) + min(v[i] for v in co)) / 2, 3) for i in range(3)])
# Shut, nothing may stick out of the shell.
worst = {}
for v, g in zip(co, beetle.data.vertices):
    name = beetle.vertex_groups[g.groups[0].group].name
    if name.startswith(("shell", "low")):
        continue
    q = v - C
    ph = math.degrees(math.asin(clamp(q.y / L, -1, 1)))
    over = math.hypot(q.x, q.z) - girth(ph) + .013
    worst[name] = max(worst.get(name, -9), over)
print("OUTSIDE THE SHELL", {k: round(v, 3) for k, v in worst.items() if v > -.004})
(ROOT / "contact.json").write_text(json.dumps({
    "about": "Metres and frames (30 a second, first frame 1). Paths are [frame, to its right, up, ahead of the root].",
    "strikes": {"Leap": {"bone": "tip", "frames": [5, 16], "radius": .06, "path": path("Leap", "tip")}, "Land": {"bone": "tip", "frames": [1, 3], "radius": .06, "path": path("Land", "tip")}},
    "weak": {"bone": "works", "radius": .17, "open": {"Ready": [7, 24], "Leap": [1, 16], "Land": [1, 24], "Curl": [1, 5]}},
    "closed": {"clips": ["Rolled"], "bone": "body", "middle_height": R, "radius": R, "half_length": L, "note": "Round about its long axis (the way it faces). Turn it about the bone body."},
    "walk": {"clip": "Walk", "ground_speed": round(4 * STEP / (8 / 30), 3)}}, indent=1) + "\n", encoding="utf-8")
print("BONES", len(rig.data.bones), "CLIPS", len(CLIPS), "walk speed", round(4 * STEP / (8 / 30), 3))

if PREVIEW:
    view = Preview(rig, (beetle,), (640, 640), line=.0035)
    snow_ground("a39a98")
    only_ = sys.argv[-1].split("=")[1].split(",") if sys.argv[-1].startswith("only=") else None
    def look(name, clip_, frame, yaw, scale=1.15, focus=(0, 0, .30), lift=.33, size=(640, 640)):
        if only_ and not any(name.startswith(k) for k in only_):
            return
        bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y = size
        view.pose(clip_, frame)
        view.shot(name, yaw, focus, scale, lift)
    def far(name, clip_, frame, yaw):
        """As big as on the player's screen: 18 m off, 11 m up, 29 degrees down, 1080 lines."""
        if only_ and not any(name.startswith(k) for k in only_):
            return
        view.pose(clip_, frame)
        cam, scene, a = view.cam, bpy.context.scene, radians(yaw)
        scene.render.resolution_x, scene.render.resolution_y = 1920, 1080
        cam.data.type, cam.data.sensor_fit, cam.data.angle = "PERSP", "VERTICAL", radians(40)
        cam.location = V((sin(a) * 18, cos(a) * 18, 11))
        cam.rotation_euler = V((-sin(a) * cos(radians(29)), -cos(a) * cos(radians(29)), -sin(radians(29)))).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = str(toonkit.PREVIEW / f"{name}.png")
        bpy.ops.render.render(write_still=True)
        cam.data.type, cam.data.sensor_fit = "ORTHO", "AUTO"
    for name, clip_, frame in (("idle", "Idle", 1), ("egg", "Rolled", 1), ("ready", "Ready", 24), ("land", "Land", 10)):
        far(f"f_{name}", clip_, frame, 45)
        far(f"f_{name}_away", clip_, frame, 215)
    look("a_open", "Curl", 1, 12, 1.25, (0, 0, .39), .27)
    look("a_walker", "Idle", 1, 52, .95, (0, 0, .26), .30)
    look("a_egg", "Rolled", 1, 62, .82, (0, 0, .24), .42)
    look("a_held", "Ready", 24, 12, 1.25, (0, 0, .39), .27)
    look("a_rear", "Land", 10, 205, 1.35, (0, 0, .30), .55)
    look("a_nose", "Rolled", 1, 10, .82, (0, 0, .24), .1)
    look("a_stuck", "Land", 10, 60, 1.35, (0, 0, .30), .15)
    look("a_leap", "Leap", 9, 50, 1.45, (0, .1, .7), .2)
    look("a_front", "Idle", 1, 0)
    look("a_side", "Idle", 1, 90)
    look("a_back", "Ready", 20, 180, 1.35, (0, 0, .36))
    look("a_top", "Ready", 20, 180, 1.35, (0, 0, .3), 3)
    look("a_under", "Rolled", 1, 62, .82, (0, 0, .24), -.6)
    for c, frames in (("Idle", 40), ("Walk", 16), ("Appear", 24), ("Curl", 10), ("Uncurl", 14), ("Ready", 24), ("Leap", 16), ("Land", 24), ("Hit", 10), ("Fall", 26)):
        for i in range(8):
            f = 1 + round(frames * i / 8) if c in ("Idle", "Walk") else 1 + round(frames * i / 7)
            tall = 1.0 if c in ("Appear", "Leap") else .4
            look(f"s_{c}_{i}_{f:02}", c, f, 90, 2.4 if tall > .5 else 1.6, (0, .1, tall * .85), .06, (300, 260))
            look(f"g_{c}_{i}_{f:02}", c, f, 215, 2.4 if tall > .5 else 1.6, (0, .1, tall * .7), .555, (300, 260))
lowest(rig, beetle, [c for c in CLIPS], -.05)
reopened(ROOT, "Pipback", ("root", "body", "works", "tip", "shell_l", "low_r"), ("Idle", "Walk", "Appear", "Curl", "Rolled", "Uncurl", "Ready", "Leap", "Land", "Hit", "Fall"))
