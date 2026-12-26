"""The Old Capital's own shapes: great roots, blossom, cut stone, and the houses of the town, whole or broken.

Used by build.py. Every maker writes into the module it is given. A house stands round (0, 0) with its front to -z; At() puts it in its
place, and breaks it off where it is broken. Faces that look due north are left out of the town: no camera of this game ever looks south.
What glows (the crown's gold, on its way) has uv.x = 1, and uv.y runs along it in metres.

The city is dead and never stopped breaking (the owner's note N218). Its damage is laid over the build without touching its chances, so
that the night in the lake stays the same to the last stone: own() lends a piece of work its own chances, and a Worn module breaks what
is put into it. Cracks draws the cracks in the floors.
"""
from highland import *

MARBLE = [lin(h) for h in ("dccad8", "d0bccf", "e6d8e0", "c6b1c9", "d7c5d3")]
WALLS = [lin(h) for h in ("dcc6cc", "d1b9c2", "e7d7d6", "c8afbc", "decfd0")]
IVORY = [lin(h) for h in ("dedae6", "cbc6d6", "e9e6ef", "b3acc1")]                 # the isle: pale and cold as bone
ASH = [lin(h) for h in ("b9b5c1", "c9c6cf", "a29dac", "8f899b", "d3d1d8")]         # what the blossom has turned to
DRY, DRY_DARK, ABYSS = lin("77707f"), lin("4f495a"), lin("1a1130")                 # dead wood, and what one sees in a crack
GLOOM = [lin(h) for h in ("6a5672", "5b4864", "776280", "4e3d58")]                  # the stones nearest to the beginning
ROOT_LIT, ROOT_MID, ROOT_DARK, ROOT_DEEP = lin("ecd4ec"), lin("c5a3d4"), lin("8465a2"), lin("5a4378")
PETALS = [lin(h) for h in ("e9c6f4", "f3dcf8", "d9aeec", "c994e4", "fbeefb")]
HEARTS, LEAF = lin("f1c667"), [lin(h) for h in ("7d6a96", "93799f", "6b5a86")]
SHADE, NIGHTFALL, WARMTH, WARM_LOW = lin("5b4478"), lin("3f2f58"), lin("ffdf9e"), lin("f2b673")
GILT, GILT_DEEP, FLOW = lin("d6a652"), lin("a1753f"), lin("ffd67c")
plain = dict(bevel=0, ao=.12, jitter=.03)
UP = V((0, 1, 0))

# ---- damage ----------------------------------------------------------------------------------------------------------------------------

class own:
    """Chances of its own for a piece of work: whatever happens in there, everything after it stands where it stood."""
    def __init__(self, seed):
        self.seed = seed
    def __enter__(self):
        self.kept = random.getstate()
        random.seed(self.seed)
    def __exit__(self, *_):
        random.setstate(self.kept)
def luck(p, k=0):
    """0 to 1, always the same for the same place."""
    q = sin(p[0] * 127.1 + p[1] * 269.5 + p[2] * 311.7 + k * 74.7) * 43758.5453
    return q - math.floor(q)
class Void:
    """Takes what is made and keeps nothing."""
    glow = None
    def add(self, *_):
        pass
class Worn(Module):
    """A module that breaks what is put into it. rule(lowest corner, highest corner) says what becomes of a piece: True leaves it as it is,
    None takes it away, (move, tint) sends every point through move and every colour through tint (either may be None)."""
    rule = None
    def add(self, points, faces, colors, uvs=None):
        if self.rule:
            points = [V(p) for p in points]
            low, high = (V([f(p[i] for p in points) for i in range(3)]) for f in (min, max))
            fate = self.rule(low, high)
            if fate is None:
                return
            if fate is not True:
                move, tint = fate
                if move:
                    points = [move(p) for p in points]
                if tint:
                    colors = [tint(c) if isinstance(c, V) else [tint(k) for k in c] for c in colors]
        super().add(points, faces, colors, uvs)
def tipped(mid, yaw=0., pitch=0., roll=0., by=(0, 0, 0)):
    """Turns a piece about its own middle and shifts it."""
    put = frame(V(mid) + V(by), yaw, pitch, roll)
    return lambda p: put(p - V(mid))
def ashen(c, pale=.6):
    """A colour that has died."""
    g = c.x * .3 + c.y * .59 + c.z * .11
    return c.lerp(V((g * .97, g * .94, g * 1.1)), pale)

class Cracks:
    """Cracks in the floors: jagged lines that fork, each a list of (x, z, how wide). inside says how far within the floor a place is."""
    def __init__(self, inside):
        self.lines, self.inside, self.marks = [], inside, None
    def run(self, x, z, turn, wide, long, fork=.3, wander=26., least=.05):
        """From a place on, turn degrees from east to north. Ends where the floor does."""
        line, aim, side, gone, first = [(x, z, wide)], turn, random.choice((-1, 1)), 0., long
        while gone < long:
            step = random.choice((random.uniform(.25, .6), random.uniform(.5, 1.5)))
            a = radians(aim + side * random.uniform(.25, 1.) * wander * 1.35)
            side = -side if random.random() < .66 else side
            aim += random.uniform(-7, 7) + (turn - aim) * .12
            x, z, gone = x + cos(a) * step, z + sin(a) * step, gone + step
            if gone > .9 and self.inside(x, z) < .04:
                line.append((x, z, max(least, line[-1][2] * .8)))
                break
            w = max(least, wide * (1 - .8 * (gone / long) ** 1.3)) * random.uniform(.7, 1.25)
            line.append((x, z, w))
            if random.random() < fork * step and long - gone > 1.6 and w > least * 1.3:
                self.run(x, z, aim + random.choice((-1, 1)) * random.uniform(28, 66), w * random.uniform(.45, .75), (long - gone) * random.uniform(.3, .7), fork * .75, wander, least)
        if len(line) > 2:
            line[-1] = (*line[-1][:2], .01)
            self.lines.append(line)
        self.marks = None
    def to(self, a, b, wide, wander=1.):
        """From one place to another, for the rings between the great cracks."""
        size = math.hypot(b[0] - a[0], b[1] - a[1])
        n = max(3, round(size / .7))
        nx, nz = -(b[1] - a[1]) / size, (b[0] - a[0]) / size
        self.lines.append([(a[0] + (b[0] - a[0]) * t + nx * o, a[1] + (b[1] - a[1]) * t + nz * o, wide * random.uniform(.6, 1.2)) for t in np.linspace(0, 1, n + 1) for o in (random.uniform(-.34, .34) * wander * (0 < t < 1),)])
        self.marks = None
    def near(self, x, z):
        """How far a place is from the edge of the nearest crack; negative inside it."""
        if self.marks is None:
            pairs = [(*p, *q) for line in self.lines for p, q in zip(line, line[1:])]
            self.marks = np.array(pairs) if pairs else np.full((1, 6), 1e6)
        x0, z0, w0, x1, z1, w1 = self.marks.T
        t = np.clip(((x - x0) * (x1 - x0) + (z - z0) * (z1 - z0)) / ((x1 - x0) ** 2 + (z1 - z0) ** 2 + 1e-9), 0, 1)
        return float(np.min(np.hypot(x - x0 - t * (x1 - x0), z - z0 - t * (z1 - z0)) - (w0 + (w1 - w0) * t) / 2))
    def draw(self, deep, pale, y_at, tints, lift=.036, chips=.6, calm=lambda x, z: 0.):
        """The gap itself into deep: black, and its northern wall, the one the camera sees, violet. Its broken edges into pale.
        calm: 1 where a crack must stay quiet, only a little darker than the floor and without broken edges."""
        for line in self.lines:
            rows = []
            for i, (x, z, w) in enumerate(line):
                (ax, az, _), (bx, bz, _) = line[max(0, i - 1)], line[min(len(line) - 1, i + 1)]
                size = math.hypot(bx - ax, bz - az) or 1
                nx, nz = -(bz - az) / size, (bx - ax) / size
                if nz < 0:
                    nx, nz = -nx, -nz                                   # n looks north, away from the camera
                end = i in (0, len(line) - 1)
                still = calm(x, z)
                far, near_ = (w * (.5 + random.uniform(-.16, .16) * (1 - still)) for _ in range(2))
                y = y_at(x, z)
                rows.append([V((x + nx * o, y, z + nz * o)) for o in (-near_, far - w * .42 * max(0, nz), far)] + [V((nx, 0, nz)), 0 if end else 1, still])
            for (a0, a1, a2, na, ea, qa), (b0, b1, b2, nb, eb, qb) in zip(rows, rows[1:]):
                if abs(a0.y - b0.y) > .3:                               # not over the edge of a floor
                    continue
                if na.dot(nb) < 0:                                      # the line turns: near and far change places
                    b0, b1, b2, nb = b2, b2.lerp(b0, .1), b0, -nb
                da, db, wa, wb = ABYSS.lerp(QUIET, qa), ABYSS.lerp(QUIET, qb), GLOOM_WALL.lerp(QUIET_WALL, qa), GLOOM_WALL.lerp(QUIET_WALL, qb)
                lying(deep, [a0, a1, b1, b0], [da, da, db, db], lift); lying(deep, [a1, a2, b2, b1], [da, wa, wb, db], lift)
                size = (b0 - a0).length
                for p, q, out in ((a0, b0, -(na + nb) / 2), (a2, b2, (na + nb) / 2)):
                    if size > .2 and random.random() < chips and max(qa, qb) < .5:
                        e = [random.uniform(.02, .12) + .2 * random.random() * (a2 - a0).length for _ in range(2)]
                        e[random.randrange(2)] *= random.random() ** 2       # slivers, thin at one end
                        t0, t1 = random.uniform(0, .25), random.uniform(.75, 1)
                        p, q = p.lerp(q, t0), p.lerp(q, t1)
                        lying(pale, [p, q, q + out * e[0] * eb, p + out * e[1] * ea], random.choice(tints), lift + .004)
GLOOM_WALL = lin("7a5aa8")
QUIET, QUIET_WALL = lin("77708a"), lin("857d99")
def lying(m, ring, tint, lift=0.):
    """One sheet that lies in a floor, seen from above only."""
    ring = [p + UP * lift for p in ring]
    turn = (ring[1] - ring[0]).cross(ring[2] - ring[0]).y + (ring[2] - ring[0]).cross(ring[3] - ring[0]).y
    if abs(turn) < 1e-5:
        return
    f = [0, 1, 2, 3] if turn > 0 else [3, 2, 1, 0]
    m.add(ring, [f], [tint if isinstance(tint, V) else [tint[i] for i in f]])

# What hangs in the air as it hung when the crown broke. All of it takes its chances from random: give it own() ones.
def chunk(m, at, size, tints, under=None, turn=None):
    """A slab of a floor or a wall, torn out: cut stone above, and what it stood on still under it."""
    turn = turn or (random.uniform(0, 360), random.uniform(-38, 38), random.uniform(-38, 38))
    put, (w, h, d) = frame(at, *turn), size
    loop = [(x * w / 2 * random.uniform(.74, 1.), z * d / 2 * random.uniform(.74, 1.)) for x, z in ((-1, -.6), (-.3, -1), (.8, -.9), (1, .2), (.5, 1), (-.7, .8))]
    hull(m, [put(V((x * f, y, z * f))) for x, z in loop for y, f in ((h * .5, 1), (h * .12, 1.02))], random.choice(tints), bevel=.035, ao=.1)
    if under:
        hull(m, [put(V((x * .93, h * .1, z * .93))) for x, z in loop] + [put(V((x * random.uniform(.2, .6), -h * random.uniform(.5, 1.3), z * random.uniform(.2, .6)))) for x, z in loop[::2]], random.choice(under), bevel=0, ao=.3)
def splinters(m, at, reach, n, tints, size=.22):
    """What flew off: small sharp stones round a place."""
    for _ in range(n):
        d = V((random.gauss(0, 1), random.gauss(0, .7), random.gauss(0, 1))) * reach * .5
        r = size * random.uniform(.4, 1.3)
        hull(m, [V(at) + d + V((random.gauss(0, 1), random.gauss(0, 1), random.gauss(0, 1))).normalized() * r for _ in range(5)], random.choice(tints), bevel=0, ao=.1)
def loose_drums(m, at, r, n, lean, tints, gap=.3):
    """A pillar whose drums have come apart in the air, each a little farther than the last."""
    p, d = V(at), V(lean).normalized()
    for k in range(n):
        tall = random.uniform(.8, 1.2) * r * 1.5
        d = (d + V((random.uniform(-.12, .12), random.uniform(-.06, .06), random.uniform(-.12, .12)))).normalized()
        q = p + V((random.uniform(-.2, .2), 0, random.uniform(-.2, .2))) * k * r * .5
        tilt = (d + V((random.uniform(-.1, .1), 0, random.uniform(-.1, .1))) * k * .8).normalized()
        tube(m, q, q + tilt * tall, r, r * .98, random.choice(tints), n=9, bevel=.05, ao=.12)
        p = p + d * (tall + gap * (1 + .7 * k))
def loose_arch(m, mid, u, r, thick, deep, tints, t0, t1, n, apart=.3):
    """The stones of an arch, driven apart."""
    u = V(u).normalized()
    yaw = degrees(math.atan2(-u.z, u.x))
    for i in range(n):
        t, e = t0 + (t1 - t0) * (i + .5) / n, i / max(1, n - 1)
        q = (r + thick / 2) * (1 + apart * e * random.uniform(.6, 1.2))
        long = r * (t1 - t0) / n * 1.05
        c = V(mid) + u * cos(t) * q + UP * sin(t) * q + V((random.uniform(-.3, .3), random.uniform(-.3, .3), random.uniform(-.3, .3))) * e
        stone(m, c, (long, thick, deep), yaw + random.uniform(-26, 26) * e, pitch=random.uniform(-22, 22) * e, roll=degrees(t) - 90 + random.uniform(-24, 24) * e, rough=.05, chips=1, tint=random.choice(tints), bevel=.05, ao=.12)

# ---- roots ---------------------------------------------------------------------------------------------------------------------------

def smoothed(nodes, step):
    p = np.array([nodes[0]] + list(nodes) + [nodes[-1]], float)
    out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        n = max(2, int(np.linalg.norm((c - b)[:3]) / step))
        for t in np.arange(n) / n:
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out + [p[-1]])

def frames(line):
    """Two directions across a line of points that turn with it as little as they can, and how far along each point lies."""
    side, out, run = None, [], 0.
    for i, p in enumerate(line):
        d = (line[min(i + 1, len(line) - 1)] - line[max(i - 1, 0)]).normalized()
        side = d.cross(UP) if side is None else side - d * side.dot(d)
        if side.length < .05:
            side = d.cross(V((0, 0, 1)))
        side = side.normalized()
        out.append((side, side.cross(d).normalized(), run))
        run += (line[min(i + 1, len(line) - 1)] - p).length
    return out

def strand(m, line, radii, tint, n=4, glow=False, lit=.35):
    """A thin round thread through points."""
    if len(line) < 2:
        return
    points, colors, faces, uvs = [], [], [], []
    around = frames(line)
    for i, (p, (a, b, u)) in enumerate(zip(line, around)):
        r = radii[i] if isinstance(radii, (list, tuple)) else radii
        for k in range(n):
            o = a * cos(2 * pi * k / n) + b * sin(2 * pi * k / n)
            points.append(p + o * r); uvs.append((1. if glow else 0., u))
            colors.append(tint * (1 - lit + lit * 1.4 * clamp(.5 + .5 * o.dot(SUN))))
    for i in range(len(line) - 1):
        for k in range(n):
            f = [i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k]
            faces.append(f)
    f = faces[0]
    if (points[f[1]] - points[f[0]]).cross(points[f[2]] - points[f[0]]).dot((points[f[0]] + points[f[1]]) / 2 - line[0]) < 0:
        faces = [g[::-1] for g in faces]
    m.add(points, faces, [[colors[q] for q in g] for g in faces], uvs)

def root(m, nodes, lobes=6, twist=.12, step=None, veins=2, shoots=0, wraps=0, air=None, tone=1., thread=1., floor=-.02, gold=None):
    """A great root: several strands grown into one, turning slowly, with dark bark where they meet, threads of gold on it, thinner roots
    wrapped round it and shoots that leave it. Nodes are (x, y, z, radius). Gives back the tips of its shoots and places on its upper side."""
    big = max(q[3] for q in nodes)
    line = smoothed(nodes, step or max(.28, big * .42))
    core, radii = [V(p[:3]) for p in line], [max(.015, p[3]) for p in line]
    turned, seat, n = frames(core), random.uniform(0, 90), lobes * 4
    phase = [2 * pi * (j + random.uniform(-.24, .24)) / lobes for j in range(lobes)]
    def ring(i):
        """Angles, how far out, and how deep in a crease, once round: a crease, then three places over each strand's back."""
        u = turned[i][2] / big
        middle = [phase[j] + twist * u + .5 * noise.noise(V((u * .12, j * 3.1, seat))) for j in range(lobes)]
        swell = [.98 + .2 * noise.noise(V((u * .17, j * 5.3, seat + 9))) for j in range(lobes)]
        out = []
        for j in range(lobes):
            before, after = middle[j - 1] - (2 * pi if j == 0 else 0), middle[(j + 1) % lobes] + (2 * pi if j == lobes - 1 else 0)
            a, b = (before + middle[j]) / 2, (middle[j] + after) / 2
            deep = .66 + .16 * noise.noise(V((u * .2, j * 2.7, seat + 4)))
            out += [(a, deep, 0.), (a + (b - a) * .2, swell[j] * .9, .72), (a + (b - a) * .5, swell[j], 1.), (a + (b - a) * .8, swell[j] * .9, .72)]
        return out
    def surface(i, turn, out=0.):
        """The place on its skin at this angle, for what lies on it."""
        rows = ring(i)
        near_ = [((q[0] - turn + pi) % (2 * pi) - pi, q[1]) for q in rows]
        low, high = max((q for q in near_ if q[0] <= 0), default=near_[0]), min((q for q in near_ if q[0] > 0), default=near_[-1])
        far = low[1] + (high[1] - low[1]) * clamp(-low[0] / max(1e-6, high[0] - low[0]))
        a, b, _ = turned[i]
        o = a * cos(turn) + b * sin(turn)
        return core[i] + o * (radii[i] * far + out), o, far
    points, colors, faces = [], [], []
    for i in range(len(core)):
        a, b, u = turned[i]
        u /= big
        for k, (turn, far, back) in enumerate(ring(i)):
            o = a * cos(turn) + b * sin(turn)
            p = core[i] + o * radii[i] * (far + .05 * noise.noise(V((k * 1.9, u * 1.4, seat))))
            sun, streak = o.dot(SUN), noise.noise(V((k * 1.7, u * .45, seat)))
            c = ROOT_DARK.lerp(ROOT_MID, clamp(back * .95 + .3 * sun + .25 * streak)).lerp(ROOT_LIT, clamp(sun * 1.05 + .05 + .5 * streak) * back)
            if not back:
                c = ROOT_DEEP.lerp(ROOT_DARK, clamp(.3 + .5 * sun + .5 * streak))
            c = c.lerp(ROOT_DEEP, clamp(-.15 - o.y, 0, .8) * .75) * tone
            points.append(V((p.x, max(p.y, floor), p.z)))
            colors.append(air(c, p.x, p.z) if air else c)
    for i in range(len(core) - 1):
        for k in range(n):
            f = [i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k]
            if max(points[q].y for q in f) > floor + .001:
                faces.append(f)
    if not faces:
        return [], []
    # Which way they look, by all of them: a single one in a crease of a twisted root can point inward and turn the whole root inside out.
    if sum((points[f[2]] - points[f[0]]).cross(points[f[3]] - points[f[1]]).dot((points[f[0]] + points[f[2]]) / 2 - (core[f[0] // n] + core[f[2] // n]) / 2) for f in faces) < 0:
        faces = [f[::-1] for f in faces]
    m.add(points, faces, [[colors[q] for q in f] for f in faces])
    for i, j in ((0, 1), (len(core) - 1, len(core) - 2)):               # where it is broken off: closed, or one looks into it
        rim, way = points[i * n:(i + 1) * n], (core[i] - core[j]).normalized()
        if radii[i] < .12 or core[i].y < floor + .05:
            continue
        cut, middle = Sheets(), core[i] + way * radii[i] * .06
        heart, bark = (air(c * tone, *middle.xz) if air else c * tone for c in (ROOT_MID, ROOT_DARK))
        for k in range(n):
            cut.face([middle, rim[k], rim[(k + 1) % n]], way, [heart, bark, bark])
        cut.into(m)
    # Threads of gold that wander over it, and fork.
    for s in range(veins):
        first, swing, rows = random.uniform(0, 2 * pi), random.uniform(.8, 1.5), [(0, len(core), 0.)]
        for _ in range(max(1, len(core) // 22)):
            a0 = random.randrange(len(core))
            rows.append((a0, min(len(core), a0 + random.randrange(7, 16)), random.choice((-1, 1)) * random.uniform(.09, .16)))
        for a0, a1, away in rows:
            path = []
            for i in range(a0, a1):
                u = turned[i][2] / big
                path.append(surface(i, first + twist * u + swing * noise.noise(V((u * .22, s * 7., seat))) + away * (i - a0), radii[i] * .015)[0])
            path = [V((p.x, max(p.y, floor), p.z)) for p in path]
            wide = [clamp(r * .036, .028, .17) * thread * (.7 if away else 1.) for r in radii[a0:a1]]
            if len(path) > 2 and max(p.y for p in path) > floor:
                strand(gold or m, path, wide, GILT.lerp(FLOW, .5), 4, True)
    tips, backs = [], []
    for s in range(shoots):
        i = random.randrange(max(1, int(len(core) * .06)), max(2, int(len(core) * .94)))
        turn = random.uniform(0, 2 * pi)
        p, o, f = surface(i, turn)
        if p.y < .3 or o.y < -.6:
            continue
        r, d = radii[i], (core[min(i + 1, len(core) - 1)] - core[i - 1]).normalized() * random.choice((1, 1, -1))
        far, thick, way = r * random.uniform(3., 7.5), r * random.uniform(.16, .36), random.uniform(-.5, .5)
        side = d.cross(o).normalized()
        path = [core[i] + o * r * (.5 + .9 * sin(t * 2.4)) + d * far * t + side * far * way * t * t - UP * far * .5 * t * t + side * r * .25 * sin(t * 7 + s) for t in np.linspace(0, 1, 7)]
        root(m, [(q.x, max(q.y, floor), q.z, max(.03, thick * (1 - t) ** .75)) for q, t in zip(path, np.linspace(0, 1, 7))], lobes=2 if thick < .4 else 3, twist=.3, veins=0, step=far / 10, air=air, tone=tone, floor=floor)
        tips.append(path[-2]); backs.append(p)
    for s in range(wraps):                                              # thinner ones that cling to it, leave it a little, and come back
        i0, long = random.randrange(max(1, int(len(core) * .5))), random.uniform(.35, .8)
        i1, turn, rate = min(len(core) - 1, i0 + max(8, int(len(core) * long))), random.uniform(0, 2 * pi), random.choice((-1, 1)) * random.uniform(.16, .34)
        path = []
        for i in range(i0, i1 + 1, 2):
            u, e = turned[i][2] / big, (i - i0) / (i1 - i0)
            loose = .92 + .3 * max(0, noise.noise(V((u * .35, s * 4., seat))))
            p, o, f = surface(i, turn + rate * (u - turned[i0][2] / big))
            path.append((*(core[i] + o * radii[i] * loose), radii[i] * .23 * (sin(pi * min(1, .06 + e * .94)) ** .4 + .02)))
        if len(path) > 3:
            root(m, path, lobes=3, twist=.1, veins=0, step=big * .5, air=air, tone=tone * 1.03, floor=floor)
    for _ in range(shoots // 2 + 1):
        i = random.randrange(len(core))
        p, o, f = surface(i, max(np.linspace(0, 2 * pi, 16), key=lambda t: surface(i, t)[1].y))
        backs.append(p)
    return tips, backs

class Severed:
    """Lets nothing through where a root was torn: between two places on its line."""
    def __init__(self, module, a, b, reach):
        self.module, self.a, self.b, self.reach = module, V(a), V(b), reach
    def add(self, points, faces, colors, uvs=None):
        d, keep = (self.b - self.a), []
        size = d.length
        d = d / size
        for i, f in enumerate(faces):
            c = sum((V(points[k]) for k in f), V((0, 0, 0))) / len(f)
            along = (c - self.a).dot(d) + .3 * self.reach * noise.noise(c * (1.7 / self.reach))
            if not (0 < along < size and (c - self.a - d * along).length < self.reach * 3.2):
                keep.append(i)
        if keep:
            self.module.add(points, [faces[i] for i in keep], [colors[i] for i in keep], uvs)
def frayed(m, at, way, r, air=None):
    """The end of a torn root: its strands stand apart, dry, split and thin."""
    at, way = V(at), V(way).normalized()
    u = way.cross(UP if abs(way.y) < .9 else V((1, 0, 0))).normalized()
    w = u.cross(way)
    paint = lambda c: air(c, at.x, at.z) if air else c
    s, rim = Sheets(), [at + (u * cos(t) + w * sin(t)) * r * random.uniform(.82, 1.) for t in np.linspace(0, 2 * pi, 13)[:-1]]
    for p, q in zip(rim, rim[1:] + rim[:1]):
        s.face([at - way * r * .5, p, q], way, [paint(ROOT_DEEP) * .6, paint(ROOT_DARK), paint(ROOT_DARK)])
    s.into(m)
    for k in range(11):
        t, far = 2 * pi * (k + random.uniform(-.3, .3)) / 11, r * random.uniform(1., 3.4)
        o = u * cos(t) + w * sin(t)
        bend = V((random.uniform(-.3, .3), random.uniform(-.5, .1), random.uniform(-.3, .3)))
        line = [at + o * r * .78 - way * r * .8 + (way * e + o * .3 * e * e + bend * e * e) * far * 1.2 for e in (0, .3, .55, .8, 1)]
        thick = r * random.uniform(.16, .3)
        strand(m, line, [thick * f for f in (1., .92, .66, .34, .03)], paint(random.choice((ROOT_MID, ROOT_DARK, ROOT_LIT)).lerp(DRY, .4)), 5)

def puff(m, at, r, tint, squash=.72):
    """A soft clump of blossom, lighter above."""
    points = []
    for k in range(15):                                                # evenly round, so that no clump has a long spike
        y = 1 - 2 * (k + .5) / 15
        a, q = k * 2.4 + random.uniform(-.3, .3), math.sqrt(1 - y * y)
        points.append(V(at) + V((cos(a) * q, y * squash, sin(a) * q)) * r * random.uniform(.86, 1.04))
    hull(m, points, tint, bevel=0, ao=.38, jitter=.05)

def bloom(m, at, r, flowers=7, up=UP, tints=PETALS):
    """Where a heap of blossom was. It takes the chances the blossom took; what is left are dry twigs, on some a few ash-pale petals."""
    at = V(at)
    _blossom(Void(), at, r, flowers, up, tints)
    with own(int(abs(at.x * 7919 + at.y * 104729 + at.z * 1299709)) % 1000003):
        for k in range(3 + int(r * 2.4)):
            a, long = random.uniform(0, 2 * pi), r * random.uniform(.8, 1.7)
            d = V((cos(a), random.uniform(.1, 1.2), sin(a))).normalized()
            knee = at + d * long * .5 + V((random.uniform(-.2, .2), random.uniform(-.1, .2), random.uniform(-.2, .2))) * long
            tip = knee + (d + V((random.uniform(-.7, .7), random.uniform(-.3, .5), random.uniform(-.7, .7)))).normalized() * long * .5
            strand(m, [at - d * r * .2, knee, tip], [.022 + .02 * r, .014 + .012 * r, .004], DRY.lerp(DRY_DARK, random.random()), 3)
            if random.random() < .3:
                for _ in range(3):
                    leaf(m, knee.lerp(tip, random.random()) + V((random.uniform(-.1, .1), .02, random.uniform(-.1, .1))), V((1, 0, 0)), V((0, .5, .86)), random.uniform(.06, .13), .6, random.choice(ASH))
def _blossom(m, at, r, flowers, up, tints):
    for k in range(3 + int(r * 2)):
        o = V((random.uniform(-.8, .8), random.uniform(-.25, .4), random.uniform(-.8, .8))) * r * (k > 0)
        puff(m, at + o, r * random.uniform(.46, .7), random.choice(tints[:4]))
    for _ in range(flowers):
        d = V((random.gauss(0, 1), abs(random.gauss(0, 1)) + .1, random.gauss(-.5, 1))).normalized()
        flower(m, at + d * r * random.uniform(.9, 1.1), random.uniform(.16, .3) * min(1.4, .6 + r * .5), d + up * .3, random.choice(tints), .3)
    for _ in range(flowers // 2):
        d = V((random.gauss(0, 1), random.gauss(0, .4), random.gauss(0, 1))).normalized()
        leaf(m, at + d * r * 1.05, d, d.cross(UP).normalized() if abs(d.y) < .95 else V((1, 0, 0)), r * .3, .4, random.choice(LEAF))

def big_flower(m, at, r, up, tint=None):
    """One of the large pale flowers of the picture: petals bent like spoons, gold in the middle."""
    at, up, tint = V(at), V(up).normalized(), tint or random.choice(PETALS)
    x = up.cross(V((0, 0, 1)) if abs(up.z) < .9 else V((1, 0, 0))).normalized()
    z, spin = up.cross(x), random.uniform(0, 6)
    for k in range(5):
        a = spin + 2 * pi * k / 5
        out, side = x * cos(a) + z * sin(a), z * cos(a) - x * sin(a)
        rows = [[at + out * r * t + side * r * w * e + up * r * (.16 * t + .24 * t * t - .1 * abs(e) * t) for e in (-1, 0, 1)] for t, w in ((.08, .06), (.35, .3), (.7, .42), (1., .12))]
        paint = lambda p: tint.lerp(PETALS[3], .55 * (1 - min(1, (p - at).length / r * 1.3)))
        sheet(m, rows, paint, lambda c: up); sheet(m, rows, lambda p: paint(p) * .78, lambda c: -up)
    for k in range(5):
        a = spin + 1 + 2 * pi * k / 5
        lump(m, at + (x * cos(a) + z * sin(a)) * r * .12 + up * r * .22, r * .06, HEARTS, squash=1, n=4, bevel=0, ao=0)

def blossom_tree(wood, leafy, at, tall, lean=0., heaps=9, gold=0):
    """A bent old tree that flowered once. Its wood is grey now and its branches are bare."""
    at, turn = V(at), random.uniform(0, 2 * pi)
    dead = lambda c, x, z: c.lerp(DRY, .72) * .8
    top = at + V((cos(turn) * tall * .22 + lean, tall * .62, sin(turn) * tall * .16))
    mid = at.lerp(top, .5) + V((-cos(turn) * tall * .12, 0, -sin(turn) * tall * .1))
    root(wood, [(*(at - UP * .5), tall * .1), (*(at + UP * .1), tall * .075), (*mid, tall * .055), (*top, tall * .035)], lobes=4, twist=.3, veins=gold, air=dead)
    for k in range(4):
        a = turn + k * pi / 2 + .4
        foot = at + V((cos(a), 0, sin(a))) * tall * .22
        root(wood, [(*(at + UP * tall * .1), tall * .05), (*(at.lerp(foot, .6) + UP * tall * .04), tall * .035), (*(foot - UP * .3), tall * .02)], lobes=2, veins=0, air=dead)
    for k in range(max(3, heaps // 2)):
        a = turn + 2.4 * k
        tip = top + V((cos(a) * tall * random.uniform(.24, .42), tall * random.uniform(.02, .3), sin(a) * tall * random.uniform(.2, .36)))
        root(wood, [(*mid.lerp(top, .4 + .5 * random.random()), tall * .03), (*(top.lerp(tip, .5) + UP * tall * .04), tall * .022), (*tip, tall * .01)], lobes=2, veins=0, air=dead)
        bloom(leafy, tip, tall * random.uniform(.17, .24), 7)
        if k % 2:
            bloom(leafy, top.lerp(tip, .5) + UP * tall * .1, tall * random.uniform(.15, .2), 5)

# ---- walls with openings ------------------------------------------------------------------------------------------------------------------

class Lit(V):
    """The colour of a window with light behind it."""
def shine(m, ring, toward, tint):
    s = Sheets()
    s.face(ring, toward, tint)
    s.into((getattr(m, "glow", None) or m) if isinstance(tint, Lit) else m)

class At:
    """Puts what is made round the origin in its place. broken: a height for every place on the plan above which nothing is left."""
    def __init__(self, module, at, yaw=0., broken=None, paint=None, north=False, holes=0., glow=None, lean=(0., 0.)):
        self.module, self.put, self.broken, self.paint, self.north, self.holes = module, frame(at, yaw, *lean), broken, paint, north, holes
        self.glow = At(glow, at, yaw, broken, None, north, holes) if glow else None
    def add(self, points, faces, colors, uvs=None):
        out_p, out_f, out_c, out_u = [], [], [], []
        P = [V(p) for p in points]
        for f, c in zip(faces, colors):
            ring = [(P[i], c if isinstance(c, V) else c[k], uvs[i] if uvs else (0, 0)) for k, i in enumerate(f)]
            twice = False
            if self.broken:
                mid = sum((q[0] for q in ring), V((0, 0, 0))) / len(ring)
                top = self.broken(mid.x, mid.z)
                if min(q[0].y for q in ring) >= top or self.holes and random.random() < self.holes and mid.y > top * .55:
                    continue
                if max(q[0].y for q in ring) > top:
                    cut_ = []
                    for (p, a, u), (q, b, w) in zip(ring, ring[1:] + ring[:1]):
                        if p.y <= top:
                            cut_.append((p, a, u))
                        if (p.y - top) * (q.y - top) < 0:
                            t = (top - p.y) / (q.y - p.y)
                            cut_.append((p.lerp(q, t), a.lerp(b, t), u))
                    ring = cut_
                    if len(ring) < 3:
                        continue
                twice = True                                            # a broken house is open: its walls have an inside
            Q = [self.put(q[0]) for q in ring]
            normal = (Q[1] - Q[0]).cross(Q[2] - Q[0])
            if normal.length < 1e-7:
                continue
            normal.normalize()
            if self.broken and normal.y > .9:                           # of a ledge that lies open one sees stone, not a sheet of its gold
                ring = [(p, WALLS[3] if c.x > 2.4 * c.z else c, u) for p, c, u in ring]
            for turn in (1, -1) if twice else (1,):
                if not self.north and normal.z * turn > .82:
                    continue
                base = len(out_p)
                out_p += Q
                out_f.append(list(range(base, base + len(Q)))[::turn])
                row = [(self.paint(q[1], p) if self.paint else q[1]) * (1 if turn > 0 else .62) for q, p in zip(ring, Q)]
                out_c.append(row[::turn]); out_u += [q[2] for q in ring]
        if out_f:
            self.module.add(out_p, out_f, out_c, out_u)

class Sheets:
    """Collects single faces, each turned to the side it is seen from."""
    def __init__(self):
        self.p, self.f, self.c = [], [], []
    def face(self, ring, toward, tint):
        base = len(self.p)
        f = list(range(base, base + len(ring)))
        self.p += ring
        n = sum(((ring[i] - ring[0]).cross(ring[i + 1] - ring[0]) for i in range(1, len(ring) - 1)), V((0, 0, 0)))
        flip = n.dot(toward) < 0
        self.f.append(f[::-1] if flip else f)
        self.c.append(tint if isinstance(tint, V) else tint[::-1] if flip else tint)
    def into(self, m):
        m.add(self.p, self.f, self.c)

def bay(m, o, u, w, y, h, ow, oh, wall, back, deep=.4, sill=0., steps=5, post=0., point=0.):
    """A piece of wall w wide from o along u, with a round-topped opening in it, as deep as it says. back is what one sees in there."""
    n, s = V((u.z, 0, -u.x)), Sheets()
    at = lambda a, b, d=0.: V((o.x + u.x * a - n.x * d, y + b, o.z + u.z * a - n.z * d))
    a, r = (w - ow) / 2, ow / 2
    spring = min(sill + oh - r, h - r * (1 + point) - .12)
    low, high = wall * .84, wall * 1.03
    curve_ = [(a, sill)] + [(w / 2 - cos(t) * r, spring + sin(t) * r * (1 + point)) for t in np.linspace(0, pi, steps + 1)] + [(a + ow, sill)]
    s.face([at(0, 0), at(0, h), at(a, h), at(a, 0)], n, [low, high, high, low]); s.face([at(a + ow, 0), at(a + ow, h), at(w, h), at(w, 0)], n, [low, high, high, low])
    if sill > .01:
        s.face([at(a, 0), at(a, sill), at(a + ow, sill), at(a + ow, 0)], n, low)
    for p, q in zip(curve_[1:-1], curve_[2:-1]):
        s.face([at(*p), at(p[0], h), at(q[0], h), at(*q)], n, [wall, high, high, wall])
    middle = V((o.x + u.x * w / 2, y + spring, o.z + u.z * w / 2))
    for p, q in zip(curve_, curve_[1:]):
        c = (at(*p) + at(*q)) / 2
        s.face([at(*p), at(*q), at(*q, deep), at(*p, deep)], middle - c, [wall * .7, wall * .7, wall * .42, wall * .42])
    if back is not None:                                               # without one it is a way through, and the wall as thick as deep
        shine(m, [at(*p, deep) for p in curve_], n, back)
    if post:                                                           # a flat pillar before the wall's edge
        for e, side in ((0, -1), (post, 1)):
            s.face([at(e, 0), at(e, h), at(e, h, -.14), at(e, 0, -.14)], u * side, wall * .8)
        s.face([at(0, 0, -.14), at(0, h, -.14), at(post, h, -.14), at(post, 0, -.14)], n, [low * 1.06, high * 1.06, high * 1.06, low * 1.06])
    s.into(m)

def facade(m, a, b, y, h, wide=2.6, ow=.56, oh=.7, wall=None, back=None, **kw):
    a, b = V((a[0], 0, a[1])), V((b[0], 0, b[1]))
    size = (b - a).length
    count, u = max(1, round(size / wide)), (b - a).normalized()
    w = size / count
    for i in range(count):
        bay(m, a + u * w * i, u, w, y, h, w * ow, h * oh, wall or random.choice(WALLS), back() if callable(back) else back or SHADE, **kw)

def shell(m, w, d, y, h, x=0., z=0., wide=2.6, ow=.56, oh=.7, sill=0., back=None, wall=None, trim=GILT, sides=True, deep=.4, post=.0, lid=.45, point=0.):
    """One storey: openings in front and at both sides, a plain back, and a ledge on top."""
    c = [(x - w / 2, z - d / 2), (x + w / 2, z - d / 2), (x + w / 2, z + d / 2), (x - w / 2, z + d / 2)]
    wall, kw = wall or random.choice(WALLS), dict(sill=sill * h, deep=deep, post=post, point=point)
    facade(m, c[0], c[1], y, h, wide, ow, oh, wall, back, **kw)
    if sides:
        facade(m, c[1], c[2], y, h, wide, ow, oh, wall, back, **kw); facade(m, c[3], c[0], y, h, wide, ow, oh, wall, back, **kw)
    s = Sheets()
    P = lambda p, t: V((p[0], y + t, p[1]))
    s.face([P(c[2], 0), P(c[2], h), P(c[3], h), P(c[3], 0)], V((0, 0, 1)), wall * .8)
    if not sides:
        s.face([P(c[1], 0), P(c[1], h), P(c[2], h), P(c[2], 0)], V((1, 0, 0)), wall * .9); s.face([P(c[3], 0), P(c[3], h), P(c[0], h), P(c[0], 0)], V((-1, 0, 0)), wall * .9)
    s.into(m)
    if lid:
        ledge(m, x, y + h, z, w + lid, d + lid, wall * 1.04, trim)

def ledge(m, x, y, z, w, d, tint, trim=None):
    """A ledge round the top of a storey, with a line of old gold on it."""
    if trim:
        box(m, (x, y + .05, z), (w - .14, .18, d - .14), tint=trim, **plain)
        y += .14
    box(m, (x, y + .16, z), (w, .24, d), tint=tint, **plain)

def fence(m, x, y, z, w, d, tint, gap=1.5):
    """A balustrade round a roof: posts, and a rail between them."""
    for (ax, az), (bx, bz) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((-1, 1), (-1, -1))):
        a, b = V((x + ax * w / 2, y, z + az * d / 2)), V((x + bx * w / 2, y, z + bz * d / 2))
        k, yaw = max(1, round((b - a).length / gap)), degrees(math.atan2(-(b - a).z, (b - a).x))
        box(m, (a + b) / 2 + UP * .62, ((b - a).length, .12, .16), yaw, tint=tint, **plain)
        for i in range(k):
            box(m, a.lerp(b, i / k) + UP * .36, (.2, .72, .2), yaw, tint=tint * .94, **plain)

def turned(m, x, y, z, prof, n, tint, spin=0.):
    """A round body from its outline, (radius, height) from below up."""
    rows = [[V((x + cos(a + spin) * r, y + h, z + sin(a + spin) * r)) for a in np.linspace(0, 2 * pi, n + 1)] for r, h in prof]
    low, high = prof[0][1], prof[-1][1]
    paint = tint if callable(tint) else (lambda p: tint * (.74 + .34 * clamp(.5 + .5 * V((p.x - x, .3, p.z - z)).normalized().dot(SUN)) + .06 * (p.y - y - low) / max(.1, high - low)))
    sheet(m, rows, paint, lambda c: V((c.x - x, .001, c.z - z)) + UP * .02)

def dome(m, x, y, z, r, ribs=10, tint=None, tall=.86, holes=0., finial=True, rib=GILT):
    """A ribbed dome under a finial. holes: how much of its skin has fallen in between the ribs."""
    tint = tint or lin("b08d8c")
    rows = [(cos(e) * r, sin(e) * r * tall) for e in np.linspace(0, pi / 2 - .06, 6)]
    skin, bones, wide = Sheets(), Sheets(), .16
    middle = V((x, y - r * .1, z))
    for k in range(ribs):
        a, b = 2 * pi * k / ribs, 2 * pi * (k + 1) / ribs
        half = (b - a) / 2
        for (r0, h0), (r1, h1) in zip(rows, rows[1:]):
            at = lambda t, q, h, o=0.: V((x + cos(t) * (q + o), y + h, z + sin(t) * (q + o)))
            lit = lambda p: clamp(.5 + .5 * (p - middle).normalized().dot(SUN))
            if random.random() >= holes:
                for t0, t1 in ((a, a + half), (a + half, b)):
                    ring = [at(t0, r0, h0), at(t0, r1, h1), at(t1, r1, h1), at(t1, r0, h0)]
                    skin.face(ring, ring[0] - middle, [tint * (.6 + .55 * lit(p)) for p in ring])
                    if holes:
                        skin.face(ring[::-1], middle - ring[0], tint * .4)
            ring = [at(a - wide * half, r0, h0, r * .03), at(a - wide * half, r1, h1, r * .03), at(a + wide * half, r1, h1, r * .03), at(a + wide * half, r0, h0, r * .03)]
            bones.face(ring, ring[0] - middle, [rib * (.6 + .6 * lit(p)) for p in ring])
            if holes:
                bones.face(ring[::-1], middle - ring[0], rib * .45)
    skin.into(m); bones.into(m)
    if finial:
        top = y + r * tall
        turned(m, x, top - .05 * r, z, [(r * .16, 0), (r * .13, r * .1), (r * .05, r * .16), (r * .09, r * .24), (r * .03, r * .34), (.005, r * .62)], 6, rib)

def drum(m, x, y, z, r, h, n, back=None, wall=None, ow=.5, oh=.72, trim=GILT):
    wall = wall or random.choice(WALLS)
    ring = [V((x + cos(a) * r, 0, z + sin(a) * r)) for a in np.linspace(0, 2 * pi, n + 1) + pi / n]
    for a, b in zip(ring, ring[1:]):
        u = (b - a).normalized()
        if u.z * (a.x - x) - u.x * (a.z - z) < 0:
            a, u = b, -u
        bay(m, a, u, (ring[0] - ring[1]).length, y, h, (ring[0] - ring[1]).length * ow, h * oh, wall, back() if callable(back) else back or SHADE, deep=.25, sill=h * .12, steps=3)
    turned(m, x, y + h, z, [(r * 1.09, 0), (r * 1.09, .22), (r * .96, .3)], n, trim or wall)

def column(m, x, y, z, r, h, tint=None, cap=None, n=8, base=True):
    tint = tint or random.choice(MARBLE)
    if base:
        box(m, (x, y + r * .3, z), (r * 2.9, r * .6, r * 2.9), tint=tint, **plain)
    turned(m, x, y, z, [(r * 1.25, r * .6), (r, r * 1.1), (r * .84, h - r * .9), (r * 1.2, h - r * .35)], n, tint)
    box(m, (x, y + h - r * .1, z), (r * 2.9, r * .5, r * 2.9), tint=cap or tint, **plain)

def spire(m, x, y, z, r, h, tint=None, rings=3, lamp_=None):
    """A slender tower, eight-sided, drawn out to a needle."""
    tint = tint or random.choice(WALLS)
    prof = [(r * 1.2, 0), (r * 1.2, h * .04), (r, h * .05), (r * .86, h * .4), (r * 1.04, h * .415), (r * 1.04, h * .44), (r * .66, h * .45), (r * .55, h * .66), (r * .7, h * .67), (r * .7, h * .69), (r * .34, h * .7), (.02, h)]
    turned(m, x, y, z, prof, 8, tint, pi / 8)
    for t, q in ((.43, 1.08), (.68, .74))[:rings]:
        turned(m, x, y + h * t, z, [(r * q, 0), (r * q, h * .012)], 8, GILT, pi / 8)
    if lamp_:
        for t, q in ((.12, .96), (.28, .9), (.52, .62)):
            for a in (-pi / 2, 0, pi):
                p = V((x + cos(a) * r * q * .95, y + h * t, z + sin(a) * r * q * .95))
                u = V((-sin(a), 0, cos(a)))
                w = r * .22
                o = V((cos(a), 0, sin(a))) * .05
                shine(m, [p + o - u * w, p + o - u * w + UP * r * .9, p + o + UP * r * 1.25, p + o + u * w + UP * r * .9, p + o + u * w], o, lamp_())

# ---- eleven kinds of houses ---------------------------------------------------------------------------------------------------------------
# lit() gives what is seen through a window, dim() through an open arcade; s is the house's size, about 1.

def basilica(m, s, lit, dim):
    shell(m, 13 * s, 8.4 * s, 0, 5.2 * s, wide=2.2, ow=.62, oh=.78, back=dim, post=.22, deep=.8)
    shell(m, 9.4 * s, 6.4 * s, 5.5 * s, 2.6 * s, wide=1.9, ow=.4, oh=.62, sill=.2, back=lit)
    drum(m, 0, 8.4 * s, 0, 3. * s, 2. * s, 12, lit); dome(m, 0, 10.7 * s, 0, 3.05 * s, 12)
    for x in (-1, 1):
        for z in (-1, 1):
            turned(m, x * 5.6 * s, 5.4 * s, z * 3.3 * s, [(.8 * s, 0), (.76 * s, 2.4 * s), (.95 * s, 2.5 * s), (.95 * s, 2.7 * s)], 8, random.choice(WALLS)); dome(m, x * 5.6 * s, 8.1 * s, z * 3.3 * s, .85 * s, 6)

def campanile(m, s, lit, dim):
    y, w = 0., 4.2 * s
    shell(m, w * 1.25, w * 1.25, 0, 3.4 * s, wide=2.4, ow=.5, back=dim)
    y = 3.8 * s
    for k in range(3):
        shell(m, w, w, y, 4.2 * s, wide=w / 2, ow=.36, oh=.6, sill=.16, back=lit, lid=.4)
        y, w = y + 4.6 * s, w * .9
    for x in (-1, 1):
        for z in (-1, 1):
            column(m, x * w * .38, y, z * w * .38, .26 * s, 2.7 * s, cap=GILT, n=6)
    ledge(m, 0, y + 2.7 * s, 0, w * 1.12, w * 1.12, WALLS[2], GILT); dome(m, 0, y + 3. * s, 0, w * .48, 8, tall=1.2)
    turned(m, 0, y + .9 * s, 0, [(.7 * s, 0), (.6 * s, .5 * s), (.3 * s, 1. * s), (.1 * s, 1.1 * s)], 8, GILT_DEEP)  # its bell

def palace(m, s, lit, dim):
    shell(m, 15 * s, 6.4 * s, 0, 4.4 * s, wide=2.1, ow=.66, oh=.8, back=dim, deep=1., post=.2)
    shell(m, 14.4 * s, 6. * s, 4.8 * s, 3.2 * s, wide=1.8, ow=.42, oh=.66, sill=.18, back=lit, post=.16)
    fence(m, 0, 8.3 * s, 0, 14.6 * s, 6.2 * s, WALLS[2])
    shell(m, 7.6 * s, 4.6 * s, 8.3 * s, 2.8 * s, z=.5, wide=1.8, ow=.5, oh=.7, sill=.12, back=lit)
    for x in (-1, 1):
        shell(m, 2.6 * s, 2.6 * s, 8.3 * s, 3.4 * s, x=x * 5.8 * s, wide=2.6, ow=.4, oh=.6, sill=.14, back=lit); dome(m, x * 5.8 * s, 12.1 * s, 0, 1.3 * s, 8)
    for k in range(5):
        turned(m, (k - 2) * 1.5 * s, 11.4 * s, -1.6 * s, [(.2 * s, 0), (.1 * s, .5 * s), (.18 * s, .7 * s), (.01, 1.5 * s)], 5, GILT)

def rotunda(m, s, lit, dim):
    turned(m, 0, 0, 0, [(6.4 * s, 0), (6.4 * s, .35), (6. * s, .36), (6. * s, .7), (5.6 * s, .71)], 20, MARBLE[0])
    for k in range(12):
        a = 2 * pi * (k + .5) / 12
        column(m, cos(a) * 5. * s, .7, sin(a) * 5. * s, .34 * s, 4.6 * s, cap=GILT, n=7)
    drum(m, 0, .7, 0, 3.7 * s, 6.2 * s, 10, lit, ow=.44, trim=None)
    turned(m, 0, .7 + 4.6 * s, 0, [(4.4 * s, 0), (5.5 * s, .01), (5.5 * s, .6 * s), (5.7 * s, .66 * s), (5.7 * s, .85 * s), (3.7 * s, 1.5 * s)], 20, WALLS[2])
    turned(m, 0, .7 + 5.3 * s, 0, [(5.56 * s, 0), (5.56 * s, .1 * s)], 20, GILT)
    dome(m, 0, .8 + 6.4 * s, 0, 3.95 * s, 12, tint=lin("c49f72"), tall=.7)

def steps_house(m, s, lit, dim):
    y = 0
    for k, (w, d, h) in enumerate(((12.4, 9.4, 3.7), (9.4, 6.8, 3.3), (6., 4.4, 3.))):
        z = (9.4 - d) * .42 * s
        shell(m, w * s, d * s, y, h * s, z=z, x=.7 * k * s, wide=2.2, ow=.5, oh=.7, sill=0 if k == 0 else .16, back=dim if k == 0 else lit)
        y += h * s + .36
        if k < 2:
            fence(m, .7 * k * s, y, z, w * s, d * s, WALLS[2], 1.7)
            for _ in range(4):
                lump(m, (random.uniform(-.44, .44) * w * s, y + .5, z - d * s * .43), random.uniform(.5, .9) * s, random.choice(PETALS), squash=.8, n=6, bevel=0, ao=.4)
    for k in range(9):                                                 # a stair up its side
        box(m, (-6.9 * s, (k + .5) * .41 * s, (-3.6 + k * .7) * s), (1.4 * s, (k + 1) * .41 * s * 2 if k == 0 else .41 * s * (k + 1), .72 * s), tint=MARBLE[k % 2], **plain)
    dome(m, 1.4 * s, y, (9.4 - 4.4) * .42 * s, 1.7 * s, 8, tall=.7)

def gatehouse(m, s, lit, dim):
    for x in (-1, 1):
        y = 0
        for k in range(3):
            shell(m, (3.6 - .2 * k) * s, (4. - .2 * k) * s, y, 3.7 * s, x=x * 4.5 * s, wide=3.8, ow=.34, oh=.56, sill=.2, back=lit)
            y += 3.7 * s + .36
        dome(m, x * 4.5 * s, y, 0, 1.75 * s, 8, tall=1.3)
    bay(m, V((-2.7 * s, 0, -1.4 * s)), V((1, 0, 0)), 5.4 * s, 0, 7.4 * s, 4. * s, 6.3 * s, WALLS[0], dim(), deep=2.4, steps=9)
    ledge(m, 0, 7.4 * s, 0, 5.4 * s, 3.4 * s, WALLS[2], GILT)
    for k in range(4):
        bay(m, V(((-2.7 + 1.35 * k) * s, 0, -1.3 * s)), V((1, 0, 0)), 1.35 * s, 7.8 * s, 1.9 * s, .8 * s, 1.5 * s, WALLS[1], lit(), steps=3)
    ledge(m, 0, 9.7 * s, 0, 5.6 * s, 3. * s, WALLS[2], GILT)

def needles(m, s, lit, dim):
    shell(m, 8.4 * s, 6. * s, 0, 4. * s, wide=2.1, ow=.5, oh=.76, back=dim, point=.6, post=.2)
    spire(m, 0, 4.2 * s, .4 * s, 1.5 * s, 17 * s, lamp_=lit)
    for x, z, r, h in ((-2.9, -1.4, .9, 10.5), (3., -1.2, .95, 12), (2.2, 2., .8, 9), (-2.4, 2., .8, 8)):
        spire(m, x * s, 4.2 * s, z * s, r * s, h * s, lamp_=lit)

def long_hall(m, s, lit, dim):
    w, d, h = 7.4 * s, 12 * s, 4.6 * s
    shell(m, w, d, 0, h, wide=2.4, ow=.44, oh=.7, sill=.12, back=lit, post=.3)
    rows = [[V((cos(t) * (w / 2 + .1), h + .3 + sin(t) * w * .44, z)) for t in np.linspace(0, pi, 11)] for z in np.linspace(-d / 2, d / 2, 7)]
    sheet(m, rows, lambda p: lin("9d8296") * (.66 + .5 * clamp(.5 + .5 * V((p.x, p.y - h, 0)).normalized().dot(SUN))), lambda c: V((c.x, c.y - h, 0)))
    for z in np.linspace(-d / 2, d / 2, 5):
        ring = [V((cos(t) * (w / 2 + .22), h + .3 + sin(t) * (w * .44 + .12), z)) for t in np.linspace(0, pi, 11)]
        strand(m, ring, .14 * s, GILT, 4)
    s_ = Sheets()
    s_.face([V((cos(t) * w / 2, h + .2 + sin(t) * w * .44, -d / 2 - .02)) for t in np.linspace(0, pi, 11)], V((0, 0, -1)), WALLS[0])
    s_.into(m); shine(m, [V((cos(t) * w * .26, h + 1.3 * s + sin(t) * w * .26, -d / 2 - .06)) for t in np.linspace(0, 2 * pi, 15)[:-1]], V((0, 0, -1)), lit())
    strand(m, [V((cos(t) * w * .27, h + 1.3 * s + sin(t) * w * .27, -d / 2 - .06)) for t in np.linspace(0, 2 * pi, 15)], .1 * s, GILT, 4)
    for x in (-1, 1):
        for z in np.linspace(-d * .4, d * .4, 4):
            hull(m, [V((x * (w / 2 + e), y, z + f)) for e, y in ((0, 0), (1.3 * s, 0), (0, h), (.5 * s, h * .8)) for f in (-.3, .3)], WALLS[3], **plain)

def courtyard(m, s, lit, dim):
    shell(m, 12.4 * s, 3.8 * s, 0, 5.6 * s, z=3 * s, wide=2.1, ow=.4, oh=.44, sill=.36, back=lit)
    for x in (-1, 1):
        shell(m, 3.4 * s, 7.4 * s, 0, 4.4 * s, x=x * 4.5 * s, z=-2.2 * s, wide=1.9, ow=.62, oh=.8, back=dim, deep=.8)
        fence(m, x * 4.5 * s, 4.75 * s, -2.2 * s, 3.4 * s, 7.4 * s, WALLS[2], 1.4)
    shell(m, 3.4 * s, 3.4 * s, 5.9 * s, 4.6 * s, x=-3.4 * s, z=3 * s, wide=1.7, ow=.42, oh=.6, sill=.2, back=lit); dome(m, -3.4 * s, 10.9 * s, 3 * s, 1.7 * s, 8, tall=1.1)
    turned(m, 0, 0, -2 * s, [(1.7 * s, 0), (1.7 * s, .5), (1.4 * s, .55), (.3 * s, .56), (.24 * s, 1.5 * s), (.8 * s, 1.7 * s), (.1 * s, 1.8 * s)], 10, MARBLE[2])

def arch_house(m, s, lit, dim):
    for k in range(2):
        bay(m, V(((-5 + 5 * k) * s, 0, -2.4 * s)), V((1, 0, 0)), 5 * s, 0, 5. * s, 3.8 * s, 4.7 * s, WALLS[k], dim(), deep=3.4, steps=8)
    ledge(m, 0, 5. * s, 0, 10.4 * s, 5.2 * s, WALLS[2], GILT)
    s_ = Sheets()
    for e in (-1, 1):
        s_.face([V((e * 5 * s, y, z * 2.4 * s)) for y, z in ((0, -1), (5. * s, -1), (5. * s, 1), (0, 1))], V((e, 0, 0)), WALLS[1] * .9)
    s_.into(m)
    shell(m, 9.4 * s, 4.6 * s, 5.4 * s, 3.2 * s, wide=1.9, ow=.42, oh=.62, sill=.2, back=lit, post=.16)
    shell(m, 4.6 * s, 3.8 * s, 9. * s, 2.6 * s, x=-1.8 * s, wide=1.6, ow=.46, oh=.66, sill=.12, back=lit)
    hull(m, [V((-1.8 * s + a * 2.5 * s, 12. * s, b * 2.1 * s)) for a in (-1, 1) for b in (-1, 1)] + [V((-1.8 * s + a * .4 * s, 14 * s, 0)) for a in (-1, 1)], lin("9d8296"), **plain)
    for k in range(3):
        dome(m, (1.6 + 1.3 * k) * s, 9. * s, 0, .62 * s, 6)

def narrow_house(m, s, lit, dim):
    y = 0
    for k in range(4):
        w = (5.6 - .3 * k) * s
        shell(m, w, 5. * s, y, 3. * s, wide=1.9, ow=.44, oh=.66, sill=.0 if k == 0 else .2, back=dim if k == 0 else lit, trim=GILT if k in (0, 3) else None)
        y += 3. * s + .38
        if k in (1, 2):                                                # a balcony
            box(m, ((-1) ** k * .9 * s, y - 3. * s - .1, -2.9 * s), (2.4 * s, .2, 1.1 * s), tint=MARBLE[0], **plain); fence(m, (-1) ** k * .9 * s, y - 3. * s, -2.9 * s, 2.3 * s, 1. * s, WALLS[2], .8)
    for k, w in enumerate((4., 2.7, 1.4)):                             # a stepped gable
        box(m, (0, y + .5 * s + k * .95 * s, 0), (w * s, 1. * s, 4.4 * s), tint=WALLS[k % 3], **plain)
    turned(m, 0, y + 2.9 * s, 0, [(.3 * s, 0), (.12 * s, .5 * s), (.24 * s, .8 * s), (.01, 1.9 * s)], 6, GILT)

# How much room each takes: width, depth, height, about, at size 1.
KINDS = dict(basilica=(basilica, 14, 9.4, 14.6), campanile=(campanile, 5.4, 5.4, 24), palace=(palace, 15.6, 7, 14), rotunda=(rotunda, 12.8, 12.8, 11.6), steps=(steps_house, 14, 9.8, 12.6), gate=(gatehouse, 13, 4.6, 15),
             needles=(needles, 9, 6.6, 21.5), hall=(long_hall, 10, 12.6, 8.6), court=(courtyard, 13, 9.8, 13.4), arches=(arch_house, 10.6, 5.4, 14), narrow=(narrow_house, 6, 6.4, 18))

# ---- cut stone near the players --------------------------------------------------------------------------------------------------------------

def voussoirs(m, mid, u, r, thick, deep, tints, t0=0., t1=pi, n=None, squash=1., gaps=0., rough_=.04, **kw):
    """An arch of cut stones round mid, in the plane of u and up."""
    n = n or max(5, int((r + thick / 2) * (t1 - t0) / .95))
    yaw = degrees(math.atan2(-u.z, u.x))
    for i in range(n):
        if random.random() < gaps:
            continue
        t = t0 + (t1 - t0) * (i + .5) / n
        q = r + thick / 2
        long = (r + thick * .62) * (t1 - t0) / n
        stone(m, V(mid) + u * cos(t) * q + UP * sin(t) * q * squash, (long * .985, thick * random.uniform(.96, 1.05), deep * random.uniform(.97, 1.02)), yaw, roll=degrees(t) - 90, rough=rough_, chips=random.choice((0, 1, 1)), tint=random.choice(tints), **{**dict(bevel=.05, ao=.12), **kw})

def pier(m, x, z, y0, y1, w, d, yaw, tints, course=.8, lean=0., **kw):
    """A pillar of courses, two stones to each."""
    y, put = y0, frame((x, 0, z), yaw)
    while y < y1 - .08:
        h = min(course * random.uniform(.85, 1.15), y1 - y)
        k = 1 + lean * (1 - (y - y0) / max(.1, y1 - y0))
        cut_ = random.uniform(-.2, .2) * w
        for a, b in ((-w * k / 2, cut_), (cut_, w * k / 2)):
            c = put(V(((a + b) / 2, 0, 0)))
            stone(m, (c.x, y + h / 2, c.z), ((b - a) * .985, h * .985, d * k), yaw, rough=.04, chips=random.choice((0, 0, 1)), tint=random.choice(tints), **{**dict(bevel=.05, ao=.1), **kw})
        y += h

def drums(m, x, y, z, r, h, tints, lying=None, n=10, cap=True):
    """A pillar of round drums, standing broken or lying where it fell (lying: the way it points, degrees from east)."""
    put = frame((x, y, z), 0, 0, 0) if lying is None else frame((x, y + r * .9, z), 90 - lying, 90, 0)
    at = 0.
    while at < h:
        tall = min(random.uniform(.8, 1.3), h - at)
        a, b = put(V((0, at + .015, 0))), put(V((0, at + tall - .015, 0)))
        if lying is not None and random.random() < .3:
            off = V((random.uniform(-.2, .2), -.05, random.uniform(-.2, .2))); a, b = a + off, b + off
        tube(m, a, b, r * (1 - .02 * at), r * (1 - .02 * (at + tall)), random.choice(tints), n=n, bevel=.05, ao=.12)
        at += tall
    if cap and lying is None:
        return
    if cap:
        a, b = put(V((0, h, 0))), put(V((0, h + .35, 0)))
        tube(m, a, b, r * 1.1, r * 1.35, GILT_DEEP, n=n, bevel=.03)
