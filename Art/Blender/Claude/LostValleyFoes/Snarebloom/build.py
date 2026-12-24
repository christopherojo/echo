"""Claude's Snarebloom: a flower of cracked stone that passes for a stepping stone (docs/splashart/29-snarebloom.png).

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=looks]]
Shut, ten broken wedges lie together as one pale slab. Open, they stand up as petals with dark red breaks round a brass cup in
which a violet blossom burns. Three roots lie coiled under the slab: they whip out and wind round a leg that stands in the middle.
While it holds, the leg pushes the blossom out to the front, over three petals that hang down there: that is where to hit it.
The game never moves it. It faces +Y with Z up; petal_00 is the one in front, and they count on towards its right.
Writes Snarebloom.fbx, Snarebloom_Animations.fbx, Snarebloom.materials.json, Snarebloom.blend and contact.json. Poses are in poses.py.
"""
import sys
sys.dont_write_bytecode = True
from pathlib import Path
_claude = Path(__file__).resolve().parents[2]
sys.path[:0] = [str(_claude), str(_claude / "HighmarchFoes"), str(_claude / "FenlightFoes")]
from fenkit import *

ROOT = Path(__file__).resolve().parent
start("SB", "e4c8ff", 29)
STONE, STONE_LIT, STONE_OLD, INNER = lin("d3c6bb"), lin("ece2d8"), lin("a99a92"), lin("958786")
MOSS_, MOSS_LIT, BREAK = lin("6d6a2e"), lin("8f8a40"), lin("ad2429")
GOLD, GOLD_LIT, GOLD_DARK = lin("93703a"), lin("c9a052"), lin("553d24")
ROOT_, ROOT_LIT, ROOT_DARK = lin("4c3d3d"), lin("7f6a62"), lin("2c2226")
LILAC, LILAC_LIT = lin("9a66dc"), lin("d3b0ff")
ramp = lambda x, a, b: clamp((x - a) / (b - a))
smooth = lambda t: t * t * (3 - 2 * t)
brass = dict(bevel=0, tone=(.52, 1.30), jitter=.03)
wood = dict(bevel=0, tone=(.52, 1.24), jitter=.06)
stone = dict(bevel=0, tone=(.80, 1.05), jitter=.022)
compass = lambda deg: V((sin(radians(deg)), cos(radians(deg)), 0))
spin = lambda c, deg, axis: move(c) @ Matrix.Rotation(radians(deg), 4, V(axis)) @ move(-V(c))

# ---- the slab: how high its top lies at each ring, from the point of a petal out and down to its foot ------------------------------
RINGS = ((.146, .205), (.204, .230), (.272, .243), (.335, .246), (.395, .240), (.455, .226), (.515, .203), (.570, .170), (.612, .127), (.628, .078), (.606, .030))
FOOT = .60                                          # the hinge: this far out
PETALS, EACH = 10, 36                                # large and small by turns
HINGE = [compass(EACH * k) * FOOT + Z * .035 for k in range(PETALS)]
BIG, SMALL = 21.5, 14.5                              # half the width of a large and of a small petal, in degrees
def broken(i):
    """One break between two petals: how far it strays to the side at each ring, in metres."""
    if i % 2:                                        # every other one is a clean crack, a little bowed
        bow = random.uniform(-.004, .012)
        return [bow * sin(pi * j / 10) + random.uniform(-.004, .004) for j in range(len(RINGS))]
    # The rest are torn: they run out slowly and jump back, two or three times.
    saw = random.choice(((.0, .036, -.026, .012, .054, -.028, .010, .038, -.014, .0, .0), (.0, .016, .050, -.030, .002, .034, .058, -.022, .014, .004, .0), (.0, .040, -.020, .026, -.026, .016, .050, -.026, .006, .004, .0)))
    return [v * random.uniform(.85, 1.2) for v in saw]
BREAKS = [broken(i) for i in range(PETALS)]
def border(i, j):
    """Compass angle of break i (it follows petal i) at ring j."""
    k = i % PETALS
    return EACH * i + (BIG if k % 2 == 0 else SMALL) + math.degrees(BREAKS[k][j] / RINGS[j][0])

# ---- skeleton: ten petals, six low leaves, three roots of six links -----------------------------------------------------------------
LINKS, LINK = 6, .222
LANES = (.300, .385, .470)                           # under the slab each root lies along a ring of its own
def rest_line(k):
    step = 2 * math.degrees(math.asin(LINK / 2 / LANES[k]))
    return [compass(38 + 120 * k + step * j) * LANES[k] + Z * .058 for j in range(LINKS + 1)]
RESTING = [rest_line(k) for k in range(3)]
CUP, LIGHT = V((0, 0, .16)), V((0, 0, .205))
bones = [("root", (0, 0, 0), (0, 0, .2), None), ("base", (0, 0, .02), (0, .2, .02), "root"), ("cup", CUP, CUP + Y * .1, "base"), ("glimmer", (0, 0, .10), (0, .1, .10), "base"),
         ("light", LIGHT, LIGHT + Z * .1, "root"), ("halo", LIGHT + Z * .001, LIGHT + Z * .08, "root"), ("grip", (0, 0, .33), (0, 0, .43), "base")]
bones += [(f"petal_{k:02}", HINGE[k], HINGE[k] - compass(EACH * k) * .2, "base") for k in range(PETALS)]
CURLS = {k: compass(EACH * k) * .40 + Z * .215 for k in (2, 4, 6, 8)}       # the large ones, but for the front one, bend in the middle
bones += [(f"tip_{k:02}", c, c - compass(EACH * k) * .2, f"petal_{k:02}") for k, c in CURLS.items()]
bones += [(f"leaf_{k}", compass(60 * k) * .60 + Z * .03, compass(60 * k) * .75 + Z * .08, "base") for k in range(6)]
for k in range(3):
    bones += [(f"coil_{k}{j}", RESTING[k][j], RESTING[k][j + 1], f"coil_{k}{j - 1}" if j else "base") for j in range(LINKS)]
rig = skeleton(bones)
base = only("base")

# ---- petals ------------------------------------------------------------------------------------------------------------------------
def rock(p):
    n1, n2 = noise.noise(p * 5.5), noise.noise(p * 13 + V((3, 1, 7)))
    c = STONE.lerp(STONE_LIT, ramp(n1, 0, .45)).lerp(STONE_OLD, .75 * ramp(-n1 - .3 * n2, .12, .5))
    return c
class Skin:
    """The outside of a piece as a grid of points, to lay moss and cracks on. a runs over the rows, b over the columns."""
    def __init__(self, rows, out):
        self.rows, self.out = rows, V(out)
    def __call__(self, a, b, lift=0.):
        a, b = clamp(a, 0, len(self.rows) - 1.001), clamp(b, 0, len(self.rows[0]) - 1.001)
        i, j = int(a), int(b)
        p, q, r, s = self.rows[i][j], self.rows[i][j + 1], self.rows[i + 1][j], self.rows[i + 1][j + 1]
        n = (s - p).cross(r - q).normalized()
        n = -n if n.dot(self.out) < 0 else n
        return p.lerp(q, b - j).lerp(r.lerp(s, b - j), a - i) + n * lift, n
def moss_on(skin, weight, a, b, wide, high):
    """One tuft: a flat ragged patch with a hard edge. wide and high in steps of the grid."""
    tuft = [skin(a + sin(t) * high * k, b + cos(t) * wide * k, .0035)[0] for t, k in ((2 * pi * i / 7 + random.uniform(-.25, .25), random.uniform(.55, 1.15)) for i in range(7))]
    mid, n = skin(a, b, .006)
    bm = bmesh.new()
    c, ring = bm.verts.new(mid), [bm.verts.new(p) for p in tuft]
    for i in range(7):
        f = bm.faces.new((c, ring[i], ring[(i + 1) % 7]))
        f.normal_update()
        if f.normal.dot(n) < 0:
            f.normal_flip()
    tone = random.random()
    commit(bm, lambda p: MOSS_.lerp(MOSS_LIT, clamp(tone + .5 * noise.noise(p * 31))), weight, bevel=0, keep=True, tone=(.78, 1.12), jitter=.05)
def repaint(o, kinds, paints):
    layer = o.data.color_attributes["Shade"].data
    for f, kind in zip(o.data.polygons, kinds):
        if kind in paints:
            t = random.uniform(.92, 1.06)
            for i in f.loop_indices:
                c = paints[kind]
                c = c(o.data.vertices[o.data.loops[i].vertex_index].co) if callable(c) else c
                layer[i].color = (*[min(1, x * t) for x in c], 1)
def top(j, deg, out=0.):
    """Point and normal of the slab's top at ring j."""
    r, z = RINGS[j]
    (r0, z0), (r1, z1) = RINGS[max(0, j - 1)], RINGS[min(len(RINGS) - 1, j + 1)]
    o = compass(deg)
    n = (o * -(z1 - z0) + Z * (r1 - r0)).normalized()
    return o * r + Z * z + n * out, n
def flat_line(rows, tint, weight, **kw):
    """A painted line on the slab: pairs of points."""
    bm = bmesh.new()
    rows = [(bm.verts.new(a), bm.verts.new(b)) for a, b in rows]
    for (a, b), (c, d) in zip(rows, rows[1:]):
        f = bm.faces.new((a, b, d, c))
        f.normal_update()
        if f.normal.z < 0:
            f.normal_flip()
    commit(bm, tint, weight, bevel=0, keep=True, **kw)
SAMPLES, GAP = [], .0045
def petal(k):
    name, n, J = f"petal_{k:02}", 5 if k % 2 == 0 else 3, len(RINGS)
    weight = (lambda p: mix({name: 1}, {f"tip_{k:02}": 1}, ramp(.465 - math.hypot(p.x, p.y), 0, .13))) if k in CURLS else only(name)
    claw = 1 if k % 4 < 2 else -1                    # its point leans over to one side
    bm, outer, middle, inner, kinds, faces_ = bmesh.new(), [], [], [], [], []
    lift = random.uniform(-.004, .005)
    for j, (r, z) in enumerate(RINGS):
        a, b = border(k - 1, j) + math.degrees(GAP / r), border(k, j) - math.degrees(GAP / r)
        if j < 3:                                    # the point
            side, wide = ((.30, .07), (.15, .29), (.03, .455))[j]
            m, w = (a + b) / 2 + claw * (b - a) * side, (b - a) * wide
            a, b = m - w, m + w
        thick, row = lerp(.030, .052, ramp(j, 0, 6)), []
        for i in range(n + 1):
            p, nn = top(j, lerp(a, b, i / n))
            rough = 0 if i in (0, n) else random.uniform(-.004, .005)
            crease = .012 * (1 - abs(i / n - .5) * 2) * ramp(j, 0, 3) * (1 if j < 9 else .4)      # a ridge down the middle
            row.append((p + nn * (rough + crease + lift), nn))
        faces_.append([p for p, nn in row])
        outer.append([bm.verts.new(p) for p, nn in row])
        inner.append([bm.verts.new(p - nn * thick) for p, nn in row])
        middle.append([bm.verts.new(p - nn * thick * .62) for p, nn in (row[0], row[n])])
    ends = [[middle[j][0]] + [bm.verts.new((outer[j][i].co + inner[j][i].co) / 2) for i in range(1, n)] + [middle[j][1]] for j in (0, J - 1)]
    def quad(kind, *vs):
        bm.faces.new(vs)
        kinds.append(kind)
    for j in range(J - 1):
        for i in range(n):
            quad("out", outer[j][i], outer[j + 1][i], outer[j + 1][i + 1], outer[j][i + 1])
            quad("in", inner[j][i], inner[j][i + 1], inner[j + 1][i + 1], inner[j + 1][i])
        for e, i in ((0, 0), (1, n)):
            quad("pale", outer[j][i], middle[j][e], middle[j + 1][e], outer[j + 1][i])
            quad("red" if j < J - 3 else "pale", middle[j][e], inner[j][i], inner[j + 1][i], middle[j + 1][e])
    for i in range(n):
        for j, line, kind in ((0, ends[0], "red"), (J - 1, ends[1], "in")):
            quad("pale", outer[j][i], outer[j][i + 1], line[i + 1], line[i])
            quad(kind, line[i], line[i + 1], inner[j][i + 1], inner[j][i])
    SAMPLES.append([v.co.copy() for v in bm.verts])
    o = commit(bm, rock, weight, **stone)
    repaint(o, kinds, {"pale": STONE_LIT * 1.02, "red": BREAK, "in": lambda p: INNER * (1 + .25 * noise.noise(p * 9))})
    # Old cracks across it, and moss that has crept up from the foot.
    skin = Skin(faces_, Z)
    for _ in range(3 if n == 5 else 2):
        a, b, rows = random.uniform(1.5, 4), random.uniform(1, n - 1), []
        for step in range(random.randint(4, 5)):
            p, _n = skin(a, clamp(b, .4, n - .4), .003)
            s = compass(EACH * k + 90) * random.choice((.0014, .0024, .0036))
            rows.append((p - s, p + s))
            a, b = a + random.uniform(.5, .9), b + random.uniform(-.7, .7)
        flat_line(rows, ROOT_ * .9, weight, tone=(.9, 1.1))
    for _ in range(2 if n == 5 else 1):
        a, b = random.uniform(5.8, 8.2), random.uniform(.6, n - .6)
        for _ in range(3):
            moss_on(skin, weight, a, b, random.uniform(.40, .85), random.uniform(.5, 1.0))
            a, b = a + random.uniform(-.9, .6), b + random.choice((-1, 1)) * random.uniform(.5, .9)
    if k % 3 == 0:
        moss_on(skin, weight, random.uniform(2, 4), random.uniform(1, n - 1), .4, .35)
for k in range(PETALS):
    petal(k)
# Light in the breaks, a hair wide. It sits on a bone of its own and rises and sinks.
for i in range(PETALS):
    if i not in (2, 7):
        first, last = 2, random.choice((5, 6, 7, 8))
        for wide, up, paint in ((.0105, .003, dict(tone=(1, 1), jitter=0)), (.0052, .005, dict(mat="glow", tone=(1, 1), jitter=0))):
            rows = []
            for j in range(first, last + 1):
                p, _n = top(j, border(i, j), up)
                s = compass(border(i, j) + 90) * wide * (.3 if j in (first, last) else 1)
                rows.append((p - s, p + s))
            flat_line(rows, GLOW if "mat" in paint else lin("6a35b8"), only("glimmer"), **paint)

# ---- the low outer leaves, the hinges between them, the root it grows from -----------------------------------------------------------
for k in range(6):
    grid = []
    for u in steps(-1, 1, 6):
        o, q, peak = compass(60 * k + u * 26.5), max(0, 1 - abs(u) ** 1.9), max(0, 1 - abs(u) ** 1.25)
        low, high = o * lerp(.668, .598, q) + Z * lerp(.070, .004, q), o * lerp(.690, .772, peak) + Z * lerp(.092, .178, peak)
        n = (o * .75 - Z * .66).normalized()
        grid.append([(low, n), (low.lerp(high, .5) + n * .034 * q, n), (high, n)])
    sheet(grid, rock, only(f"leaf_{k}"), .034, False, **stone)
    skin = Skin([[row[j][0] for row in grid] for j in range(3)], n)
    b = random.choice((1.2, 4.6))
    for _ in range(3):
        moss_on(skin, only(f"leaf_{k}"), random.uniform(.35, 1.2), b, random.uniform(.5, .9), random.uniform(.25, .45))
        b += random.uniform(.5, .9) * (1 if b < 3 else -1)
    if k % 2:
        moss_on(skin, only(f"leaf_{k}"), 1.5, random.uniform(2.6, 3.4), .35, .22)
    o, t = compass(60 * k + 30), compass(60 * k + 120)
    c = o * .655 + Z * .100
    lathe(c - o * .055, o, ((0, .046), (.010, .060), (.060, .060), (.067, .046), (.094, .046), (.101, .035)), GOLD, base, 8, caps=(False, True), tone=(.52, 1.30))
    lathe(c + o * .045, o, ((0, .020), (.014, .015)), GOLD_LIT, base, 6, caps=(False, True), tone=(.6, 1.25))
    foot = o * .735 - Z * .06 + t * .012
    hull([c + o * (.012 + e) + t * w for e in (0, .020) for w in (-.024, .024)] + [foot + o * e + t * w for e in (-.01, .012) for w in (-.017, .017)], GOLD_LIT * .85, base, **brass)
gnarl = lambda p: ROOT_.lerp(ROOT_LIT, ramp(noise.noise(p * 19), -.1, .45)).lerp(ROOT_DARK, ramp(-noise.noise(p * 11), .1, .4))
lathe((0, 0, -.06), Z, ((0, .60), (.055, .585), (.085, .40), (.10, .16)), lambda p: gnarl(p) * .8, base, 12, tone=(.5, 1.1))
for k in range(7):
    # Old roots that run away under the paving.
    a = 51 * k + random.uniform(-9, 9)
    o, s, b, far = compass(a), compass(a + 90), random.uniform(-.09, .09), random.uniform(.86, 1.02)
    tube([o * .46 + Z * .025, o * .64 + s * b * .4 + Z * .022, o * (far - .12) + s * b + Z * .014, o * far + s * b * 1.6 - Z * .03], (.040, .032, .022, .006), gnarl, base, n=5, rough=.1, **wood)

# ---- the cup, and what burns in it ---------------------------------------------------------------------------------------------------
cup, rim = only("cup"), .196                          # its rim is the brass ring in the middle of the slab
lathe((0, 0, rim), -Z, ((-.016, .100), (-.036, .116), (-.042, .165), (-.030, .190), (-.012, .146), (.022, .142), (.034, .126), (.075, .120), (.105, .092), (.150, .055)), lambda p: GOLD.lerp(GOLD_DARK, ramp(.20 - p.z, 0, .08)), cup, 16, caps=(False, True), tone=(.55, 1.28), jitter=.03)
lathe((0, 0, rim - .004), -Z, ((0, .105), (.035, .098), (.060, .030)), GOLD_DARK * .6, cup, 12, caps=(False, True), tone=(.7, 1.1))
for j in range(8):
    # Its teeth, like a gear's, under the rim.
    o, s = compass(45 * j + 10), compass(45 * j + 100)
    hull([o * r + s * w + Z * z for r, w, z in ((.118, .024, .156), (.118, -.024, .156), (.146, .018, .152), (.146, -.018, .152), (.118, .024, .118), (.118, -.024, .118), (.138, .016, .124), (.138, -.016, .124))], GOLD_LIT * .9, cup, **brass)
# A stem lets the blossom be pushed about.
tube([LIGHT - Z * .10, LIGHT - Z * .05, LIGHT - Z * .005], (.030, .024, .034), GOLD_DARK * 1.3, lambda p: mix({"cup": 1}, {"light": 1}, ramp(p.z, .115, .185)), n=6, **wood)
def lotus(n, elev, long, wide, tint, bone, first=0., mat=None):
    for j in range(n):
        o, e = compass(360 / n * j + first), radians(elev + random.uniform(-4, 4))
        d, up = o * cos(e) + Z * sin(e), -o * sin(e) + Z * cos(e)
        a = LIGHT + o * .018
        leaf(a, a + d * long * random.uniform(.94, 1.06), up, wide, tint, only(bone), thick=.012, belly=.48, bow=-.020, **(dict(mat="glow", tone=(1, 1), jitter=0) if mat else dict(tone=(.86, 1.16), jitter=.04)))
lotus(8, 14, .215, .135, lambda p: LILAC.lerp(LILAC_LIT, ramp((p - LIGHT).length, .07, .20)), "halo")
lotus(7, 36, .205, .135, lambda p: LILAC_LIT.lerp(LILAC, .30), "halo", 20)
lotus(6, 57, .195, .125, GLOW, "light", 8, "glow")
lotus(4, 78, .205, .105, GLOW, "light", 30, "glow")

# ---- the roots that hold: two strands twisted, thick at the foot, thin at the tip --------------------------------------------------------
def chained(k):
    line = RESTING[k]
    def w(p):
        _, j, t = min(((p - (a + (b - a) * clamp((p - a).dot(b - a) / LINK ** 2))).length, j, clamp((p - a).dot(b - a) / LINK ** 2)) for j, (a, b) in enumerate(zip(line, line[1:])))
        f = ramp(t, .5, 1.) * .5 if j < LINKS - 1 else 0
        b = ramp(1 - t, .5, 1.) * .5 if j else 0
        return mix(mix({f"coil_{k}{j}": 1}, {f"coil_{k}{min(LINKS - 1, j + 1)}": 1}, f), {f"coil_{k}{max(0, j - 1)}": 1}, b)
    return w
for k in range(3):
    r, n = LANES[k], LINKS * 3
    round_ = LINKS * 2 * math.degrees(math.asin(LINK / 2 / r))
    out = lambda t: compass(38 + 120 * k + round_ * t)
    at = lambda t: out(t) * r + Z * .058
    fat = lambda t: lerp(.036, .013, t ** 1.6)
    tube([at(t) for t in steps(0, 1, n)], [fat(t) * (1 + .12 * sin(t * 40 + k)) for t in steps(0, 1, n)], gnarl, chained(k), n=5, rough=.08, **wood)
    tube([at(t) + (out(t) * cos(t * 26) + Z * sin(t * 26)) * fat(t) * .95 for t in steps(0, .9, n - 2)], [fat(t) * .48 for t in steps(0, .9, n - 2)], lambda p: gnarl(p).lerp(ROOT_LIT, .5), chained(k), n=4, **wood)

exec(compile((ROOT / "poses.py").read_text(encoding="utf-8"), str(ROOT / "poses.py"), "exec"))
