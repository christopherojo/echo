"""Claude's Old Capital, first shape: ground, water, great roots, bridges and the city's outlines, without small things (D51).

Modelled toward docs/splashart/20-old-capital.png; docs/design/levels/old-capital.md says what each piece is for.
Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py
The shape of the ground is in land.py; views.py takes the pictures. Nothing of ChatGPT's Old Capital is used.

Coordinates are Unity's own (x east, y up, z north, metres) and every module is placed at the origin:
  OC_Land    the bluff, the town's terraces and the rock islands         OC_Bridge  every bridge you walk on
  OC_Root    the great roots and the trunk                               OC_City    the town as it is now, broken
  OC_Night   the town as it was, already upside down under the lake      OC_Gold    gold in the floors and under the water
  OC_Water   the lake's surface                                          OC_Sky     the sky, and the same sky under the lake
The camera never sees the sky, so the lake shows it: everything above the water is drawn a second time below it, turned over (scale y
-1), except OC_City, whose place OC_Night takes. So nothing that belongs above may reach below 0.
Pieces that move: OC_Isle (its floor as it lies in the end; raise it by land.HANGS), OC_IsleKeel (what hangs under it; hide it once it is
down), OC_Pan (17 m across, its top at 0), OC_Ropes (its ropes, for level pans), OC_Coil0 to 2 (the root's turns round the bollard),
OC_Finger0 to 4, OC_Wrist, OC_Pillar0 to 4 and OC_Gate0 to 4 (the hand; pillars and gates stand only in the water), OC_HawserA/B/C_0 to 2
(the roots that hold the isle, for each height it hangs at).
"""
import json
import sys
from pathlib import Path
sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parent
for folder in (ROOT, ROOT.parent):
    sys.path.insert(0, str(folder))
from highland import *
from land import *

random.seed(120)
mats = {n: material("OC_" + n, "ffffff") for n in ("painted", "soft", "night", "sky", "water", "gold")}
ground, bridge, city = Module("OC_Land", mats["painted"]), Module("OC_Bridge", mats["painted"]), Module("OC_City", mats["painted"])
roots, sky = Soft("OC_Root", mats["soft"]), Soft("OC_Sky", mats["sky"])
night, inlay, lake = Module("OC_Night", mats["night"]), Module("OC_Gold", mats["gold"]), Module("OC_Water", mats["water"])
pieces = {}
def piece(name, stuff="painted", kind=Module):
    pieces[name] = kind("OC_" + name, mats[stuff])
    return pieces[name]

MARBLE = [lin(h) for h in ("dccadb", "d2bdd3", "e5d6e2", "c8b2cb", "d8c4d6")]
WALLS = [lin(h) for h in ("dcc5cc", "d1b8bf", "e7d6d6", "c6acb8")]
STONES = [lin(h) for h in ("6f5b7e", "7e698c", "604d70", "8b7599", "756084")]
DARK, HEATH, HEATH_LIT, HEATH_DARK = lin("463653"), lin("a88dbe"), lin("c3a9d3"), lin("86699f")
ROOT_LIT, ROOT_MID, ROOT_DARK = lin("e6d0ee"), lin("bd9dd1"), lin("7a5f9c")
SHADE, WARMTH, GOLD_, GOLD_DEEP = lin("6b5088"), lin("ffdc96"), lin("d9a951"), lin("a87a38")
HORIZON, LOW_, MIDDLE_, ZENITH = lin("f3dcf0"), lin("cfaee2"), lin("9a7fc4"), lin("57457f")

near = Survey(-120, 124, -52, 276, .5)
INSIDE, PATH = walk(near.x, near.z)
ONLAND, _ = on_land(near.x, near.z)
GROUND = height(near.x, near.z)
PATCH, FINE = rough(near.x, near.z, 7, 673), rough(near.x, near.z, 1.6, 677, 2)
at_ = lambda field: (lambda x, z: near.at(field, x, z))
inside_at, path_at, land_at, ground_at, patch_at, fine_at = (at_(f) for f in (INSIDE, PATH, ONLAND, GROUND, PATCH, FINE))
roof_at = lambda x, z: float(cap_at(np.array(x), np.array(z)))
def low_enough(x, z, top, r=0.):
    """Whether something this tall leaves the way behind it in the camera's view."""
    return all(top <= roof_at(x + a, z + b) for a in (-r, 0, r) for b in (-r, 0, r))
plain = dict(bevel=0, ao=.12, jitter=.03)

# ---- the ground ----------------------------------------------------------------------------------------------------------------------------

def pull(x, z, reach, field, free):
    """Moves the corners of a grid that lie close to a field's zero line onto it, so that the line is drawn clean."""
    f = lambda a, b: field(a.ravel(), b.ravel()).reshape(x.shape)
    for _ in range(2):
        w = f(x, z)
        gx, gz = (f(x + .06, z) - w) / .06, (f(x, z + .06) - w) / .06
        g = gx * gx + gz * gz + 1e-9
        close = free & (np.abs(w) / np.sqrt(g) < reach)
        x, z = np.where(close, x - w * gx / g, x), np.where(close, z - w * gz / g, z)
    return x, z, close

def lay_ground(xs, zs):
    x, z = np.meshgrid(xs, zs)
    cell, rng = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None]), np.random.default_rng(120)
    inner = np.ones(x.shape, bool); inner[[0, -1]] = False; inner[:, [0, -1]] = False
    x, z, rim = pull(x, z, cell * .54, lambda a, b: on_land(a, b)[0], inner)
    x, z, shore = pull(x, z, cell * .4, height, inner & ~rim)
    loose = .28 * cell * (inner & ~rim & ~shore & (on_land(x.ravel(), z.ravel())[0].reshape(x.shape) < -.7))
    x, z = x + rng.uniform(-1, 1, x.shape) * loose, z + rng.uniform(-1, 1, x.shape) * loose
    y, inside = height(x.ravel(), z.ravel()).reshape(x.shape), on_land(x.ravel(), z.ravel())[0].reshape(x.shape)
    dry = (y > .04) & ~shore
    y = np.maximum(y, -.02)
    n, index, points, faces, colors = len(xs), {}, [], [], []
    def corner(q):
        if q not in index:
            index[q] = len(points)
            points.append(V((x[q], y[q], z[q])))
        return index[q]
    def paint(q, up, tone, floor):
        px, py, pz = x[q], y[q], z[q]
        bit = fine_at(px, pz)
        if floor:
            return MARBLE[0].lerp(MARBLE[3], clamp(.4 + .7 * patch_at(px, pz))) * (.8 + .2 * tone)
        if up < .74:
            t = py / 2.3 + patch_at(px, pz) * 1.4
            c = STONES[int(math.floor(t)) % 5].lerp(STONES[(int(math.floor(t)) + 1) % 5], clamp((t % 1 - .6) / .4))
            return c.lerp(DARK, clamp(.25 - bit * .5 + (1.6 - py) * .2, 0, .6)) * tone
        return HEATH.lerp(HEATH_DARK, clamp(.45 + patch_at(px, pz) * .9 - bit * .4)).lerp(HEATH_LIT, clamp(bit * .7 - .1)) * tone
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            if not any(dry[q] for q in ring):
                continue
            even = (rim[ring[0]] and rim[ring[2]]) or not (rim[ring[1]] and rim[ring[3]]) and abs(y[ring[0]] - y[ring[2]]) <= abs(y[ring[1]] - y[ring[3]])
            for tri in ((0, 1, 2), (0, 2, 3)) if even else ((0, 1, 3), (1, 2, 3)):
                q = [ring[t] for t in tri]
                if not any(dry[p] for p in q):
                    continue
                a, b, c = (V((x[p], y[p], z[p])) for p in q)
                normal = (b - a).cross(c - a).normalized()
                tone = .78 + .22 * max(0, normal.dot(SUN)) + random.uniform(-.02, .02) * (1 if normal.y > .7 else 2.2)
                faces.append([corner(p) for p in q])
                floor = sum(inside[p] for p in q) / 3 > -.02
                colors.append([paint(p, normal.y, tone, floor) for p in q])
    ground.add(points, faces, colors)
lay_ground(spread((-118, -74, 1.6), (-74, 74, .5), (74, 120, 1.6)), spread((-50, -36, 1.6), (-36, 98, .5)))
lay_ground(spread((-118, -74, 1.6), (-74, 74, 1.2), (74, 120, 1.6)), spread((98, 272, 1.3)))

# ---- walls, arches, domes: the town's outlines ----------------------------------------------------------------------------------------------

class Turned:
    """Writes into another module upside down, as the lake shows it."""
    def __init__(self, module):
        self.module = module
    def add(self, points, faces, colors, uvs=None):
        keep = [i for i, f in enumerate(faces) if max(abs(points[q][1]) for q in f) > .02]
        self.module.add([V((p[0], -p[1], p[2])) for p in points], [faces[i][::-1] for i in keep], [colors[i] if isinstance(colors[i], V) else list(colors[i])[::-1] for i in keep], uvs)
under = Turned(night)

def opening(m, x, y, z, w, h, tint, face=(0, -1)):
    """A round-topped window or door on a wall that looks along face."""
    fx, fz = face
    r = w / 2
    ring = [(-r, 0), (-r, h - r)] + [(-cos(t) * r, h - r + sin(t) * r) for t in np.linspace(0, pi, 5)[1:-1]] + [(r, h - r), (r, 0)]
    pts = [V((x - fz * u + fx * .06, y + v, z + fx * u + fz * .06)) for u, v in ring]
    f = list(range(len(pts)))
    if (pts[1] - pts[0]).cross(pts[2] - pts[0]).dot(V((fx, 0, fz))) < 0:
        f = f[::-1]
    m.add(pts, [f], [tint])

def dome(m, x, y, z, r, tint=GOLD_):
    rows = [[V((x + cos(a) * r * cos(e), y + sin(e) * r * .82, z + sin(a) * r * cos(e))) for a in np.linspace(0, 2 * pi, 13)] for e in np.linspace(0, pi / 2 - .03, 5)]
    shade = lambda p: tint * (.62 + .5 * clamp(.5 + .5 * V((p.x - x, p.y - y, p.z - z)).normalized().dot(SUN)))
    sheet(m, rows, shade, lambda c: c - V((x, y - r * .2, z)))
    tube(m, (x, y + r * .8, z), (x, y + r * 1.25, z), r * .09, r * .015, GOLD_, n=5, **plain)

def spire(m, x, y, z, w, h, lit, stages=3):
    """A tower in stages, each with an open arch, under a small dome."""
    for k in range(stages):
        s, tall = w * (1 - .2 * k), h / stages * (1.1 - .1 * k)
        box(m, (x, y + tall / 2, z), (s, tall, s), tint=random.choice(WALLS), **plain)
        box(m, (x, y + tall, z), (s * 1.12, .35, s * 1.12), tint=GOLD_DEEP, **plain)
        for face in ((0, -1), (1, 0), (-1, 0)):
            opening(m, x + face[0] * s / 2, y + tall * .28, z + face[1] * s / 2, s * .42, tall * .58, lit, face)
        y += tall
    dome(m, x, y + .1, z, w * .32)

def hall_(m, x, y, z, w, d, h, lit, top="dome"):
    """A long house: a row of arches below, small windows above, a gold band, and a dome or a stepped roof."""
    box(m, (x, y + h / 2, z), (w, h, d), tint=random.choice(WALLS), **plain)
    box(m, (x, y + h, z), (w + .7, .45, d + .7), tint=GOLD_DEEP, **plain)
    n = max(2, int(w / 2.7))
    for i in range(n):
        u = x - w / 2 + (i + .5) * w / n
        opening(m, u, y + .1, z - d / 2, w / n * .62, h * .56, SHADE)
        opening(m, u, y + h * .7, z - d / 2, w / n * .28, h * .17, lit)
    rows_ = max(1, int(d / 3))
    for e in (-1, 1):
        for i in range(rows_):
            opening(m, x + e * w / 2, y + .1, z - d / 2 + (i + .5) * d / rows_, 1.5, h * .56, SHADE, (e, 0))
    if top == "dome":
        r = min(w, d) * .36
        tube(m, (x, y + h, z), (x, y + h + r * .5, z), r * 1.06, r * 1.04, random.choice(WALLS), n=12, **plain)
        dome(m, x, y + h + r * .5, z, r)
    else:
        box(m, (x, y + h * 1.18, z), (w * .7, h * .36, d * .7), tint=random.choice(WALLS), **plain)
        box(m, (x, y + h * 1.36, z), (w * .76, .35, d * .76), tint=GOLD_DEEP, **plain)

def ruin(m, x, y, z, w, d, h):
    """What is left of one: walls broken off at a slant, no roof."""
    lean = random.choice((-1, 1))
    top = {(sx, sz): h * (random.uniform(.5, 1.) if sx == lean else random.uniform(.2, .55)) for sx in (-1, 1) for sz in (-1, 1)}
    tint, thick = random.choice(WALLS) * .94, min(.6, w * .2)
    for one, two in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
        out = V((0, 0, one[1])) if one[1] == two[1] else V((one[0], 0, 0))
        pts = [V((x + e[0] * w / 2, y + t, z + e[1] * d / 2)) - out * k for e, tall in ((one, top[one]), (two, top[two])) for t in (0, tall) for k in (0, thick)]
        f = random.uniform(.3, .7)                                      # one tooth or gap in the broken edge
        pts += [V((x + (one[0] + (two[0] - one[0]) * f) * w / 2, y + (top[one] + (top[two] - top[one]) * f) * 1.25, z + (one[1] + (two[1] - one[1]) * f) * d / 2)) - out * k for k in (0, thick)]
        hull(m, pts, tint, **plain)
    box(m, (x, y + .1, z), (w - .3, .16, d - .3), tint=DARK, **plain)
    n = max(1, int(w / 2.7))
    for i in range(n):
        u = (i + .5) / n
        side = top[-1, -1] + (top[1, -1] - top[-1, -1]) * u
        if side > 3:
            opening(m, x - w / 2 + u * w, y + .1, z - d / 2, w / n * .56, min(h * .5, side * .7), SHADE)

# ---- bridges ----------------------------------------------------------------------------------------------------------------------------------

def beside_(p, q, r):
    d = V((q[0] - p[0], 0, q[1] - p[1])).normalized()
    return V((-d.z, 0, d.x)) * r

def span(m, a, b, n, top_a, top_b, wide, pier, foot=0., tints=MARBLE):
    """One arch between two piers; n points across the bridge."""
    size = (b - a).length
    r = max(.6, size / 2 - pier / 2)
    arch_, lid = [], []
    for t in np.linspace(pi, 0, 9):
        f = .5 + cos(t) * r / size
        top, at = top_a + (top_b - top_a) * f - .9, a.lerp(b, f)
        arch_.append(V((at.x, max(foot, top - .5 - r * .95 + sin(t) * r * .95), at.z)))
        lid.append(V((at.x, top + .1, at.z)))
    for s in (-1, 1):
        o = n * wide * .94 * s
        sheet(m, [[p + o for p in arch_], [p + o for p in lid]], lambda p: tints[3] * .92, lambda c: n * s)
    sheet(m, [[p - n * wide * .94 for p in arch_], [p + n * wide * .94 for p in arch_]], lambda p: SHADE, lambda c: V((0, -1, 0)))

def deck(m, nodes, every=8.5, closed=False, feet=True):
    """A stone bridge along nodes of (x, z, height, half width): its walk, low walls where nothing joins, arches and piers down to the lake."""
    line = nodes if isinstance(nodes, np.ndarray) else curve(nodes, .7)
    k = len(line)
    normal = [beside_(line[max(0, i - 1)], line[min(k - 1, i + 1)], 1.) for i in range(k)]
    if closed:
        normal[0] = normal[-1] = beside_(line[-2], line[1], 1.)
    P = [V((p[0], p[2], p[1])) for p in line]
    left, right = [P[i] + normal[i] * line[i][3] for i in range(k)], [P[i] - normal[i] * line[i][3] for i in range(k)]
    under_ = lambda rim: [V((p.x, max(0., p.y - 1.), p.z)) for p in rim]        # nothing reaches into the lake, or its double would stick out
    sheet(m, [left, P, right], lambda p: MARBLE[0].lerp(MARBLE[3], clamp(.4 + patch_at(p.x, p.z) * .8)), lambda c: V((0, 1, 0)))
    sheet(m, [under_(left), under_(right)], lambda p: SHADE, lambda c: V((0, -1, 0)))
    def outward_of(c):
        q = min(P, key=lambda p: (p.x - c.x) ** 2 + (p.z - c.z) ** 2)
        return V((c.x - q.x, 0, c.z - q.z))
    for rim, s in ((left, 1), (right, -1)):
        sheet(m, [rim, under_(rim)], lambda p: MARBLE[3] * .9, outward_of)
        for i in range(0, k - 1, 3):
            a, b, n = rim[i], rim[min(k - 1, i + 3)], normal[min(k - 1, i + 1)] * s
            mid = (a + b) / 2
            if inside_at(mid.x + n.x, mid.z + n.z) > -.35:
                continue
            hull(m, [e - n * k + V((0, h, 0)) for e in (a, b) for k in (0, .42) for h in (-.1, .46)], MARBLE[(i // 3) % 2 * 2], **plain)
    if not feet:
        return
    run = np.cumsum([0] + [(b - a).length for a, b in zip(P, P[1:])])
    bays, pier = max(1, round(run[-1] / every)), 1.7
    marks = [int(np.argmin(np.abs(run - run[-1] * j / bays))) for j in range(bays + 1)]
    for i in marks[:-1] if closed else marks:
        p, n = P[i], normal[i]
        u = V((n.z, 0, -n.x))
        if land_at(p.x, p.z) > .5 or p.y < 1.4:
            continue
        for high, s in ((p.y - .8, 1.), (min(1.2, p.y * .3), 1.25)):
            hull(m, [V((p.x, h, p.z)) + u * e * pier / 2 * s + n * f * line[i][3] * .9 * s ** .4 for e in (-1, 1) for f in (-1, 1) for h in (0., high)], MARBLE[1], **plain)
    for i, j in zip(marks, marks[1:]):
        a, b = P[i], P[j]
        if min(a.y, b.y) < 2.2 or land_at((a.x + b.x) / 2, (a.z + b.z) / 2) > .5:
            continue
        span(m, V((a.x, 0, a.z)), V((b.x, 0, b.z)), beside_((a.x, a.z), (b.x, b.z), 1.), a.y, b.y, line[i][3], pier)

for nodes in QUAYS:
    deck(bridge, nodes, feet=False)
for nodes in (KING_WEST, KING_EAST, TO_ROUND, STAIR, BRANCH, TO_PALM):
    deck(bridge, nodes)
deck(bridge, STUB, feet=False)
(cx, cz), rr = ROUND["at"], ROUND["r"]
deck(bridge, np.array([(cx + cos(a) * rr, cz + sin(a) * rr, RING, ROUND["half"]) for a in np.linspace(0, 2 * pi, 109)]), every=8.6, closed=True)
# The broken bridge's end: teeth of stone over the drop, and its piers against the bluff.
for k in range(7):
    long = random.uniform(.6, 2.6)
    box(bridge, (.4 + (k - 3) * .9, LOOK - .5, 15.6 + long / 2), (.86, .95, long), random.uniform(-3, 3), tint=random.choice(MARBLE), **plain)
for z in (5., 12.5):
    foot = max(0, ground_at(0, z) - 1)
    hull(bridge, [V((e * 2.7 - .4, h, z + f * 1.6)) for e in (-1, 1) for f in (-1, 1) for h in (foot, LOOK - .8)], MARBLE[1], **plain)
span(bridge, V((-.8, 0, 5.)), V((0, 0, 12.5)), V((1, 0, 0)), LOOK, LOOK, 2.9, 3., foot=ground_at(0, 9) - .5)

# ---- roots ------------------------------------------------------------------------------------------------------------------------------------------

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
        side = d.cross(V((0, 1, 0))) if side is None else side - d * side.dot(d)
        if side.length < .05:
            side = d.cross(V((0, 0, 1)))
        side = side.normalized()
        out.append((side, side.cross(d).normalized(), run))
        run += (line[min(i + 1, len(line) - 1)] - p).length
    return out

def strand(m, line, radii, tone, n=7, wild=.08, golden=False):
    """A round strand through points; light on top, dark where it turns down, with streaks along it."""
    points, colors, faces, rows, middles = [], [], [], [], []
    for i, (p, (a, b, _)) in enumerate(zip(line, frames(line))):
        rows.append(range(len(points), len(points) + n)); middles.append(p)
        for k in range(n):
            o = a * cos(2 * pi * k / n) + b * sin(2 * pi * k / n)
            q = p + o * radii[i] * (1 + wild * noise.noise(V((k * 1.9, i * .4, radii[0]))))
            points.append(V((q.x, max(q.y, -.01), q.z)))
            streak, light = noise.noise(V((k * 2.3, i * .13, radii[0] * 5))), o.dot(SUN)
            colors.append(GOLD_ * (.75 + .35 * clamp(light)) if golden else ROOT_DARK.lerp(ROOT_MID, clamp(.55 + .6 * light + .25 * streak)).lerp(ROOT_LIT, clamp(light * 1.1 - .25 + .4 * streak)) * tone)
    for i, (a, b) in enumerate(zip(rows, rows[1:])):
        for k in range(n):
            f = [a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]]
            pts = [points[q] for q in f]
            if max(p.y for p in pts) <= 0:
                continue
            if (pts[1] - pts[0]).cross(pts[2] - pts[0]).dot(sum(pts, V((0, 0, 0))) / 4 - (middles[i] + middles[i + 1]) / 2) < 0:
                f = f[::-1]
            faces.append(f)
    m.add(points, faces, [[colors[q] for q in f] for f in faces])

def root(m, nodes, strands=5, twist=.11, step=None, veins=2):
    """A great root: strands twisted round each other, with a thread of gold on it. Nodes are (x, y, z, radius)."""
    big = max(n[3] for n in nodes)
    line = smoothed(nodes, step or max(.8, big * .7))
    core, turn0, rate = [V(p[:3]) for p in line], random.uniform(0, 2 * pi), twist * 4.4 / max(1, big)
    turned = frames(core)
    around = lambda phase, far, sway=0.: [p + (a * cos(phase + u * rate + sway * sin(u * .25)) + b * sin(phase + u * rate + sway * sin(u * .25))) * line[i][3] * far for i, (p, (a, b, u)) in enumerate(zip(core, turned))]
    for s in range(strands):
        strand(m, around(turn0 + 2 * pi * s / strands, .5), [p[3] * (.56 if strands > 3 else .62) for p in line], 1 - .1 * (s % 3))
    for s in range(veins):
        strand(m, around(turn0 + pi * s + 1., 1., .5), [max(.07, p[3] * .045) for p in line], 1, n=4, wild=0, golden=True)

# The trunk in the north, and what runs from it through the town into the lake and out again.
root(roots, [(-70, 0, 290, 23), (-62, 44, 290, 18), (-57, 90, 294, 15), (-53, 140, 300, 14), (-44, 205, 308, 15), (-20, 290, 316, 20), (-50, 380, 330, 26)], strands=7, twist=.1, veins=4)
root(roots, [(72, 0, 288, 21), (60, 40, 291, 17), (60, 88, 296, 14), (56, 138, 302, 14), (47, 205, 308, 15), (20, 290, 316, 20), (56, 380, 330, 26)], strands=7, twist=.1, veins=4)
root(roots, [(-38, 4, 278, 9), (-52, 27, 254, 7), (-74, 20, 226, 6.4), (-94, 26, 190, 6), (-108, 44, 150, 6), (-124, 70, 104, 6)], strands=6)
root(roots, [(42, 4, 278, 9), (52, 31, 252, 7), (78, 24, 222, 6.4), (92, 9, 190, 6), (80, -3, 164, 5.6), (74, -3, 150, 5.4), (82, 14, 130, 5.4), (104, 32, 112, 5.6), (128, 50, 92, 6)], strands=6)
root(roots, [(-128, 44, 70, 5.4), (-100, 26, 76, 5), (-80, 13, 92, 4.6), (-66, 2, 108, 4.2), (-58, -4, 118, 4)])
root(roots, [(124, 34, 56, 5.2), (100, 23, 70, 5), (83, 14, 90, 4.6), (72, 5, 108, 4.2), (63, -4, 120, 4)])
root(roots, [(-50, 8, 272, 5), (-36, 18, 250, 4), (-40, 8, 234, 3.4), (-46, -3, 226, 3)], strands=4)
root(roots, [(50, 8, 272, 5), (35, 18, 250, 4), (40, 7, 236, 3.4), (45, -3, 228, 3)], strands=4)
root(roots, [(8, 16, -49, 6), (-4, 19.4, -45, 5), (-18, 29, -35, 5), (-32, 31, -24, 4.6), (-56, 24, -8, 4.4), (-84, 24, 12, 4.4), (-122, 30, 30, 5)])
root(roots, [(9, 14, -48, 5), (20, 23, -39, 4.6), (31, 28, -28, 4.4), (46, 22, -10, 4), (62, 18, 14, 3.8), (78, 22, 34, 3.8), (122, 34, 40, 5)])
root(roots, [(29, 27, -30, 3), (29, 22, -14, 2.8), (27, 16.5, 2, 2.6), (24, 14, 13, 2.4), (22, 9.5, 24, 2.2), (15, 2, 33, 2), (12, -3, 38, 1.8)], strands=4)

# The mouth of the hollow root in which the way begins.
root(roots, [(-10, 17, -48, 3.4), (-7, 21, -36, 2.8), (-8.4, 20.4, -26, 2.3), (-13, 17.6, -14, 1.8), (-20, 13, -8, 1.4)], strands=5, step=1.6)
root(roots, [(18, 17, -48, 3.4), (15.4, 21.6, -36, 2.8), (15.6, 20.2, -26, 2.3), (18, 16.6, -14, 1.8), (22, 12, -5, 1.4)], strands=5, step=1.6)

# ---- the town, now and that night ---------------------------------------------------------------------------------------------------------------------

def building(x, z, y, w, d, h, kind, now="same"):
    """Above as it is now, below as it was."""
    make = {"spire": lambda m, l: spire(m, x, y, z, w, h, l), "dome": lambda m, l: hall_(m, x, y, z, w, d, h, l), "house": lambda m, l: hall_(m, x, y, z, w, d, h, l, "steps")}[kind]
    make(under, WARMTH)
    if now == "same" and low_enough(x, z, y + h * {"spire": 1.15, "dome": 1.6, "house": 1.4}[kind], w / 2):
        make(city, SHADE)
        return
    tall = min(h * random.uniform(.35, .8), min(roof_at(x + a, z) for a in (-w / 2, 0, w / 2)) - y - .3)
    if now == "stump":
        tall = min(tall, random.uniform(.7, 2.4))
    if tall > .4:
        ruin(city, x, y, z, w, d, tall)

placed = []
def clear_(x, z, w, d, gap=1.2):
    return all(abs(x - p) > (w + s) / 2 + gap or abs(z - q) > (d + t) / 2 + gap for p, q, s, t in placed)
def spot(x, z, w, d):
    hs = [ground_at(x + sx * w * .5, z + sz * d * .5) for sx in (-1, 0, 1) for sz in (-1, 0, 1)]
    return min(hs), max(hs)
# West, east and north: terraces full of houses.
count, tries = 0, 0
while count < 120 and tries < 9000:
    tries += 1
    side = random.choice((-1, -1, 1, 1, 0))
    x, z = (side * random.uniform(74, 112), random.uniform(62, 236)) if side else (random.uniform(-72, 72), random.uniform(240, 262))
    kind = random.choice(("spire", "house", "dome", "house"))
    w = random.uniform(3.6, 5.2) if kind == "spire" else random.uniform(7, 14)
    d = w if kind == "spire" else random.uniform(5, 8)
    h = random.uniform(13, 24) if kind == "spire" else random.uniform(5, 9)
    lo, hi = spot(x, z, w, d)
    if lo < 1.2 or hi - lo > 2.2 or not clear_(x, z, w, d) or inside_at(x, z) > -9 or (not side and abs(x) < 24):
        continue
    placed.append((x, z, w, d)); count += 1
    building(x, z, lo, w, d, h, kind, "same" if random.random() < .72 else "broken")
# From each place of work the isle must be seen in the lake, and the dark sun behind it: nothing in the water may stand before them.
EYES = [((-47.6, 24.6, 26), 0), ((-47.6, 24.6, 37), 0), ((0, 22.9, 39), 1), ((52, 17.4, 60), 1), ((52, 17.4, 70), 1), ((0, 10.9, 97), 2), ((0, 10.9, 104), 2)]
def in_the_way(x, z, w, top):
    for (ex, ey, ez), state in EYES:
        for tx, ty, tz, half in ((0, 12 - HANGS[state], 188, 21), (ex, ey - 300 * math.tan(radians(16)), ez + 300, 28)):
            t = (z - ez) / (tz - ez)
            if 0 < t < 1 and abs(x - ex - (tx - ex) * t) < w / 2 + half * t and -top < ey + (ty - ey) * t:
                return True
    return False
# In the lake: above only stumps are left, in the water everything stands.
drowned, tries = 0, 0
while drowned < 74 and tries < 20000:
    tries += 1
    x, z = random.uniform(-70, 70), random.uniform(66, 238)
    kind = random.choice(("spire", "house", "dome", "house"))
    w = random.uniform(3.2, 4.6) if kind == "spire" else random.uniform(6, 11)
    d = w if kind == "spire" else random.uniform(4.5, 7)
    h = random.uniform(10, 19) if kind == "spire" else random.uniform(4, 7.5)
    if spot(x, z, w, d)[1] > -2 or inside_at(x, z) > -(max(w, d) * .6 + 1.5) or not clear_(x, z, w, d, 2.5):
        continue
    if abs(x) < 25 and 168 < z < 238 or in_the_way(x, z, w, h * {"spire": 1.15, "dome": 1.6, "house": 1.4}[kind]):
        continue
    placed.append((x, z, w, d)); drowned += 1
    building(x, z, 0., w, d, h, kind, "stump")
print("[land] houses", count, "drowned", drowned)

# Bridges that run together at the crown. Above they break off; in the water they arrive.
def great_bridge(a, b, y, wide=2.6, bay=11., stop=.62):
    n, u = round(math.hypot(b[0] - a[0], b[1] - a[1]) / bay), V((b[0] - a[0], 0, b[1] - a[1])).normalized()
    side, yaw = beside_(a, b, 1.), degrees(math.atan2(u.x, u.z))
    for m, last in ((city, int(round(n * stop))), (under, n)):
        pts = [V((a[0] + (b[0] - a[0]) * i / n, 0, a[1] + (b[1] - a[1]) * i / n)) for i in range(last + 1)]
        for i, p in enumerate(pts):
            foot = max(0., ground_at(p.x, p.z) - .5)
            hull(m, [p + u * e * 1.1 + side * f * wide * .9 + V((0, h, 0)) for e in (-1, 1) for f in (-1, 1) for h in (foot, y - .8)], WALLS[i % 3], **plain)
            tube(m, p + V((0, y + .4, 0)), p + V((0, y + 2.4, 0)), .5, .12, GOLD_, n=5, **plain)
        for p, q in zip(pts, pts[1:]):
            span(m, p, q, side, y, y, wide, 2.2, tints=WALLS)
        end = pts[-1] + u * (4.2 if last < n else 0)
        c, size = (pts[0] + end) / 2, (end - pts[0]).length
        box(m, (c.x, y - .4, c.z), (wide * 2, .9, size), yaw, tint=WALLS[0], **plain)
        for s in (-1, 1):
            box(m, (c.x + side.x * wide * .95 * s, y + .35, c.z + side.z * wide * .95 * s), (.4, .6, size), yaw, tint=GOLD_DEEP, **plain)
        for k in range(5 if last < n else 0):
            long = random.uniform(.8, 3.2)
            t = end + side * (k - 2) * wide * .4 + u * long / 2
            box(m, (t.x, y - .4, t.z), (wide * .38, .85, long), yaw, tint=random.choice(WALLS), **plain)
great_bridge((-86, 108), (-24, 180), 15); great_bridge((86, 104), (24, 180), 15)
great_bridge((-92, 192), (-25, 200), 19, stop=.66); great_bridge((92, 196), (25, 202), 19, stop=.66)
great_bridge((-70, 250), (-25, 222), 22, stop=.55); great_bridge((70, 250), (25, 222), 22, stop=.55)

# The colonnade of the night walk: stumps above, columns and lamps below.
line, since = curve(NIGHT), 0.
for p, q in zip(line, line[1:]):
    since += math.hypot(q[0] - p[0], q[1] - p[1])
    if since < 5.2:
        continue
    since, n = 0., beside_(p, q, p[3] + 1.3)
    for s in (-1, 1):
        x, z = p[0] + n.x * s, p[1] + n.z * s
        if inside_at(x, z) > -.7:
            continue
        tube(city, (x, 0, z), (x, random.uniform(.35, .8), z), .62, .55, random.choice(MARBLE), n=8, **plain)
        tube(under, (x, 0, z), (x, 6.6, z), .6, .48, random.choice(WALLS), n=8, **plain)
        box(under, (x, 6.9, z), (1.7, .5, 1.7), tint=GOLD_, **plain)
        lump(under, (x, 5.2, z), .42, WARMTH, squash=1.2, n=7, bevel=0, ao=0, jitter=0)

# The broken arch on the bluff, with the gold on it that ran through everything.
for x, tall in ((-13.4, 13.), (-6.6, 6.)):
    foot = ground_at(x, 8.) - 1.
    box(city, (x, (foot + LOOK + tall) / 2, 8.), (2.8, LOOK + tall - foot, 3.2), tint=STONES[0], **plain)
    box(city, (x, LOOK + tall, 8.), (3.6, .7, 4.), tint=STONES[3], **plain)
for k in range(9):
    t = pi - (k + .5) / 13 * pi
    box(city, (-10 + cos(t) * 4.6, LOOK + 13 + sin(t) * 4.6, 8.), (1.7, 2.3, 3.), roll=degrees(t) - 90, tint=random.choice(STONES), **plain)
for line in ([(-14.6, 1), (-14.6, 5), (-13.2, 6.4), (-13.2, 12.4)], [(-12.4, 2), (-12.4, 9), (-13.9, 10.5)], [(-7.4, .5), (-7.4, 3), (-6., 4.2), (-6., 5.8)]):
    for a, b in zip(line, line[1:]):
        tube(city, (a[0], LOOK + a[1], 6.3), (b[0], LOOK + b[1], 6.3), .17, .17, GOLD_, n=5, **plain)

# ---- the scales -------------------------------------------------------------------------------------------------------------------------------------------

pan, PR = piece("Pan"), PANS[0][1]                                      # its top at 0; a round square, torn out of the town
def flat_ring(m, x, y, z, r0, r1, tint, n=48):
    rows = [[V((x + cos(a) * r, y, z + sin(a) * r)) for a in np.linspace(0, 2 * pi, n + 1)] for r in (r0, r1)]
    sheet(m, rows, lambda p: tint, lambda c: V((0, 1, 0)))
for r0, r1, c in ((0, 3., MARBLE[2]), (3., 3.3, GOLD_), (3.3, 7.2, MARBLE[0]), (7.2, 7.5, GOLD_), (7.5, PR, MARBLE[3])):
    flat_ring(pan, 0, 0, 0, r0, r1, c, 36)
prof = [(0, 1.), (-.9, 1.03), (-1., .9), (-2.6, .8), (-4., .52), (-5.6, .3), (-7.4, .06)]
sheet(pan, [[V((cos(a) * PR * s, y, sin(a) * PR * s)) for a in np.linspace(0, 2 * pi, 37)] for y, s in prof], lambda p: STONES[int(-p.y) % 5] if p.y < -.95 else MARBLE[3], lambda c: V((c.x, -.4, c.z)))
for a in range(10, 360, 30):
    p = V((cos(radians(a)) * PR * .82, -2., sin(radians(a)) * PR * .82))
    hull(pan, [p + V((dx, 0, dz)) for dx in (-.6, .6) for dz in (-.6, .6)] + [p + V((0, -random.uniform(2.4, 4.6), 0))], WALLS[a // 30 % 4], **plain)
HOLDS = (0, 60, 120, 180)                                               # the ropes hang on the far side and aside, never before the camera
for a in HOLDS:
    tube(pan, (cos(radians(a)) * PR * .95, 0, sin(radians(a)) * PR * .95), (cos(radians(a)) * PR * .95, .35, sin(radians(a)) * PR * .95), .5, .42, GOLD_, n=9, **plain)
hung = piece("Ropes", "soft", Soft)                                     # from the beam to the level pans; the game stretches them
for (px, pz), _ in PANS:
    for a in HOLDS:
        x, z = px + cos(radians(a)) * PR * .95, pz + sin(radians(a)) * PR * .95
        root(hung, [(x, SCALES, z, .3), (x + (px - x) * .25, SCALES + 5, z + 2., .3), (px + (x - px) * .3, SCALES + 13.4, 61.5, .36)], strands=2, veins=0, step=1.4)
for x, z in KNOTS:                                                      # a tower in ruins behind each pan, and the knot in its broken wall
    box(city, (x, (SCALES + .5) / 2, z + 2.4), (6.4, SCALES + .5, 4.4), tint=WALLS[1], **plain)
    ruin(city, x - 2.3, SCALES, z + 2.6, 1.9, 4., 5.4); ruin(city, x + 2.3, SCALES, z + 2.6, 1.9, 4., 4.6)
    root(roots, [(x - 2.6, SCALES + 2.6, z + 1.6, .7), (x - .8, SCALES + 3.6, z + .4, .9), (x + .8, SCALES + 3., z + .3, .9), (x + 2.6, SCALES + 4.6, z + 1.4, .7)], strands=3, veins=0, step=.6)
    lump(city, (x, SCALES + 3.3, z - .5), .85, GOLD_, squash=1., n=26, bevel=0)

# ---- the bollard ---------------------------------------------------------------------------------------------------------------------------------------------

dr, dt = ROUND["drum"], ROUND["top"]
for y0, y1, r, c in ((0, 1.2, dr * 1.25, STONES[0]), (1.2, dt - .9, dr, MARBLE[3]), (dt - .9, dt - .5, dr * 1.12, GOLD_DEEP), (dt - .5, dt, dr * 1.06, MARBLE[0])):
    tube(city, (cx, y0, cz), (cx, y1, cz), r, r, c, n=20, **plain)
for k in range(3):
    turn, y0 = np.linspace(0, 2 * pi, 25) + pi * .75, 2. + k * 1.95
    root(piece(f"Coil{k}", "soft", Soft), [(cx + cos(a) * (dr + .95), y0 + 1.95 * i / 24, cz + sin(a) * (dr + .95), .95 * (1 if k < 2 else min(1, (25 - i) / 7))) for i, a in enumerate(turn)], strands=4, veins=1, step=1.6, twist=.2)

# ---- the hand ----------------------------------------------------------------------------------------------------------------------------------------------------

hx, hz = PALM
for k, a in enumerate(FINGERS):
    d, s = V((cos(radians(a)), 0, sin(radians(a)))), V((-sin(radians(a)), 0, cos(radians(a))))
    at = lambda r, o, y: (hx + d.x * r + s.x * o, y, hz + d.z * r + s.z * o)
    t = .6 if d.z < 0 else .72                                          # the southern ones lie lower, so that they hide nobody
    # A finger comes over the rim, runs in, and closes round the stump of its pillar.
    nodes = [(19, 1.5, -.6, 1.5), (16.5, .8, .9, 1.35), (13.4, .3, 1., 1.15), (10.4, .9, .9, 1.), (8.2, 1.5, .8, .85), (6.7, .5, .7, .7), (7., -.9, .7, .55), (8.3, -1.2, .8, .4), (9.3, -.6, .9, .1)]
    root(piece(f"Finger{k}", "soft", Soft), [(*at(r, o, y * t), w * t) for r, o, y, w in nodes], strands=4, veins=1, step=.7, twist=.16)
    x, _, z = at(8.2, 0, 0)
    tube(city, (x, 0, z), (x, .8, z), .78, .7, MARBLE[1], n=9, **plain)
    pillar = Turned(piece(f"Pillar{k}", "night"))
    tube(pillar, (x, 0, z), (x, 7.4, z), .75, .6, WALLS[2], n=9, **plain)
    box(pillar, (x, 7.7, z), (2.2, .6, 2.2), tint=GOLD_, **plain); lump(pillar, (x, 5., z), .5, WARMTH, squash=1.3, n=8, bevel=0, ao=0, jitter=0)
    gate_, e = Turned(piece(f"Gate{k}", "night")), V((cos(radians(a + 36)), 0, sin(radians(a + 36))))   # between two pillars, only in the water
    for r in np.arange(2.1, 13.9, 1.3):
        q = V((hx, 0, hz)) + e * r
        tube(gate_, q, q + V((0, 3.4, 0)), .13, .1, GOLD_DEEP, n=5, **plain)
    for h in (.5, 2.8):
        tube(gate_, V((hx, h, hz)) + e * 1.9, V((hx, h, hz)) + e * 13.9, .12, .12, GOLD_DEEP, n=5, **plain)
for a in FINGERS:                                                       # the ring under each finger, bare only when it has let go
    flat_ring(inlay, hx + cos(radians(a)) * 11.2, .03, hz + sin(radians(a)) * 11.2, .5, .8, GOLD_, 20)
# The wrist: the fingers come out of one root, north of the floor, right across the way on.
wrist = piece("Wrist", "soft", Soft)
for k, a in enumerate(FINGERS):
    b0, far = a if a <= 270 else a - 360, 18.4 + .45 * k
    arc_ = np.linspace(b0, 90, max(2, int(abs(b0 - 90) / 18) + 1))
    root(wrist, [(hx + cos(radians(t)) * far, -.2 + .5 * (i > 0), hz + sin(radians(t)) * far, 1.05) for i, t in enumerate(arc_)] + [(hx, 1.2, hz + 22, 1.4)], strands=3, veins=1, step=1.4)

# ---- the isle ---------------------------------------------------------------------------------------------------------------------------------------------------------

isle, keel = piece("Isle"), piece("IsleKeel")
def lay_isle():
    xs, zs = np.arange(-24, 24.1, .5), np.arange(168, 242.1, .5)
    x, z = np.meshgrid(xs, zs)
    x, z, rim = pull(x, z, .27, lambda a, b: on_isle(a, b)[0], np.ones(x.shape, bool))
    x, z, edge = pull(x, z, .27, lambda a, b: isle_top(a, b)[1], ~rim)
    x, z, shore = pull(x, z, .27, lambda a, b: isle_top(a, b)[0], ~rim & ~edge)
    y, inside = (f.reshape(x.shape) for f in isle_top(x.ravel(), z.ravel()))
    inside = np.where(edge, 0, inside)
    w = on_isle(x.ravel(), z.ravel())[0].reshape(x.shape)
    y, deep = np.where(shore, 0, np.maximum(y, 0)), np.clip(inside, 0, 40)
    low = -(1.2 + 1.15 * deep ** .92 + 1.6 * rough(x, z, 5, 681) * smooth(.5, 4, deep))
    n, wanted = len(xs), lambda k, i: 0 <= k < len(zs) - 1 and 0 <= i < len(xs) - 1 and inside[k:k + 2, i:i + 2].min() >= 0 and y[k:k + 2, i:i + 2].max() > .03
    def tint_at(q, tone, floor):
        if floor:
            r = math.hypot(x[q] - MIDDLE[0], z[q] - MIDDLE[1])
            c = MARBLE[2] if r < 5 else MARBLE[0] if r < 12 else MARBLE[1]
            return c.lerp(HEATH_LIT, clamp((x[q] - 6) * .25) if z[q] > 219 else 0) * tone   # the side of letting go is earth and grass
        return (HEATH if x[q] > 6 and z[q] > 218 else STONES[3]) * tone
    for k in range(len(zs) - 1):
        for i in range(n - 1):
            if not wanted(k, i):
                continue
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            up, down = [V((x[q], y[q], z[q])) for q in ring], [V((x[q], low[q], z[q])) for q in ring]
            for tri in ((0, 1, 2), (0, 2, 3)) if not (rim[ring[1]] and rim[ring[3]]) else ((0, 1, 3), (1, 2, 3)):
                tone = .82 + .18 * max(0, (up[tri[1]] - up[tri[0]]).cross(up[tri[2]] - up[tri[0]]).normalized().dot(SUN))
                floor = sum(w[ring[t]] for t in tri) / 3 > -.02
                isle.add([up[t] for t in tri], [[0, 1, 2]], [[tint_at(ring[t], tone, floor) for t in tri]])
            keel.add(down, [[3, 2, 1, 0]], [[STONES[int(-low[q] / 2.4) % 5].lerp(DARK, .25) for q in ring][::-1]])
            for p, q, dk, di in ((0, 1, 0, -1), (1, 2, 1, 0), (2, 3, 0, 1), (3, 0, -1, 0)):
                if not wanted(k + dk, i + di):                         # the rim between top and keel, seen from both sides
                    keel.add([up[p], up[q], down[q], down[p]], [[0, 1, 2, 3], [3, 2, 1, 0]], [STONES[1]] * 2)
lay_isle()
# What hangs under it: the halls' own foundations, points down.
for _ in range(60):
    x, z = random.uniform(-19, 19), random.uniform(180, 235)
    q = float(isle_top(x, z)[1][0])
    if q < 1.5:
        continue
    y0, long, r = -(1. + 1.0 * q ** .92), random.uniform(3, 9), random.uniform(.8, 1.7)
    hull(keel, [V((x + dx * r * f, y0 - long * g, z + dz * r * f)) for dx in (-1, 1) for dz in (-1, 1) for f, g in ((1, 0), (.6, .5))] + [V((x, y0 - long, z))], random.choice(WALLS), **plain)
    tube(keel, (x, y0 - long * .9, z), (x, y0 - long * 1.2, z), .2, .03, GOLD_, n=5, **plain)
for r, wide in ((5., .12), (5.5, .05), (11.8, .12), (12.3, .05), (17.2, .1)):
    flat_ring(isle, MIDDLE[0], HALL + .03, MIDDLE[1], r, r + wide, GOLD_)
# Low walls round the hall in the south, tall broken pillars in the north; nothing stands between the camera and the floor.
for a in range(0, 360, 12):
    x, z = MIDDLE[0] + cos(radians(a)) * (RADIUS + .9), MIDDLE[1] + sin(radians(a)) * (RADIUS + .9)
    tall = {24: 9., 48: 5.4, 132: 4.8, 156: 9.4}.get(a)
    if tall:
        tube(isle, (x, HALL - 1, z), (x, HALL + tall, z), .95, .8, WALLS[2], n=9, **plain)
        box(isle, (x, HALL + tall, z), (2.3, .6, 2.3), 90 - a, tint=GOLD_, **plain)
    elif abs(x) > 6.4 and not 12 < a < 168:
        box(isle, (x, HALL + .1, z), (3.6, .9, .7), 90 - a, tint=MARBLE[a // 12 % 3], **plain)
# The seat in the north-west, a young tree in a bed of earth in the north-east, the crown's stand between them.
tx, tz = THRONE
for k, (w, d) in enumerate(((9.4, 6.4), (8., 5.2), (6.6, 4.))):
    box(isle, (tx, SHELF + .2 + .36 * k, tz + 2.6 + .5 * k), (w, .38, d), tint=MARBLE[k % 3], **plain)
hull(isle, [V((tx + e * w, SHELF + h, tz + 5.6 + f)) for e in (-1, 1) for f in (-.8, .8) for w, h in ((2.9, .4), (2.7, 11.2), (1.5, 14.6))], WALLS[0], **plain)
box(isle, (tx, SHELF + 1.9, tz + 4.2), (3.4, 1.3, 2.4), tint=WALLS[1], **plain)
for e in (-1, 1):
    box(isle, (tx + e * 2.3, SHELF + 2.2, tz + 4.), (1.1, 2.4, 3.), tint=WALLS[2], **plain)
    tube(isle, (tx + e * 1.9, SHELF + 2.4, tz + 4.7), (tx + e * 1.2, SHELF + 12.8, tz + 4.7), .13, .1, GOLD_, n=5, **plain)
sx, sz = SAPLING
root(isle, [(sx - 5, SHELF - .2, sz + 1, .5), (sx - 2, SHELF + .5, sz + 2.6, .7), (sx + .3, SHELF + 1.1, sz + 3.6, .9), (sx + 3, SHELF + .6, sz + 3., .7), (sx + 5.4, SHELF - .3, sz + 1.2, .5)], strands=3, veins=1, step=.8)
root(isle, [(sx, SHELF + .8, sz + 3.6, .34), (sx + .3, SHELF + 2.2, sz + 3.7, .26), (sx - .2, SHELF + 3.4, sz + 3.6, .2), (sx + .3, SHELF + 4.4, sz + 3.6, .12)], strands=2, veins=0, step=.5)
for k in range(9):
    lump(isle, (sx + random.gauss(0, .55), SHELF + 4.4 + random.gauss(0, .35), sz + 3.6 + random.gauss(0, .4)), random.uniform(.45, .8), random.choice((lin("d8e08e"), lin("f6ecf4"), lin("bccb74"))), squash=.7, n=8, bevel=0)
qx, qz = CROWN
tube(isle, (qx, SHELF - .1, qz + 1.), (qx, SHELF + .9, qz + 1.), 1.2, .8, MARBLE[2], n=10, **plain)
for k in (0, 1, 4, 5, 6, 8):                                             # of nine teeth three are still missing
    a = 2 * pi * k / 9
    hull(isle, [V((qx + cos(a + o) * r, SHELF + 1.5 + h, qz + 1. + sin(a + o) * r)) for o, h in ((-.3, 0), (.3, 0), (-.28, .3), (.28, .3), (0, 1.)) for r in (.95, 1.1)], GOLD_, **plain)

# The broken ring of gold that stood behind the crown: the isle is known by it from afar, and in the water.
for k in range(16):
    if k in (2, 7, 8, 11, 12, 13):
        continue
    for j in range(3):
        a0, a1 = (2 * pi * (k + (j + f) / 3) / 16 for f in (0, 1.02))
        hull(isle, [V((qx + cos(a) * r, SHELF + 8.6 + sin(a) * r, qz + 9.6 + f)) for a in (a0, a1) for r in (5.7, 6.6 if k % 3 else 7.1) for f in (-.35, .35)], GOLD_, **plain)
for e in (-1, 1):
    hull(isle, [V((qx + e * x, SHELF + y, qz + 9.6 + f)) for x, y in ((2.6, .2), (4.2, .2), (3.5, 4.4), (4.4, 3.9)) for f in (-.6, .6)], WALLS[0], **plain)

# The three roots that hold it, for each height it hangs at.
for state, up in enumerate(HANGS[:3]):
    if state < 1:
        root(piece(f"HawserA_{state}", "soft", Soft), [(-92, 14, 52, 3.6), (-74, 23, 59, 3.4), (-58, 27.4, 61.5, 3.2), (-47, 28.4, 62, 3.1), (-34, 28.6, 65, 3.), (-22, 30, 88, 2.7), (-14, up, 140, 2.4), (-13, up + 1, 186, 2.2), (-8, up - 8, 200, 1.6)])
    if state < 2:
        root(piece(f"HawserB_{state}", "soft", Soft), [(cx - 3.8, 2., cz + 3.8, 1.), (cx - 4.4, 1.7, cz + 7., 1.05), (cx - 2.2, 1.6, cz + 12.2, 1.1), (cx - 5, 3., cz + 23, 1.3), (cx - 16, 2 + up * .36, cz + 45, 1.6), (cx - 31, up * .85, cz + 80, 1.8), (13, up, 188, 1.8), (8, up - 8, 202, 1.4)], strands=4)
    root(piece(f"HawserC_{state}", "soft", Soft), [(0, .8, hz + 20, 1.5), (0, 3 + up * .1, hz + 27, 1.7), (-3, up * .4 + 2, hz + 42, 1.8), (-2, up * .8, hz + 58, 1.8), (0, up - 3, 186, 1.6), (0, up - 8, 202, 1.4)], strands=4)

# ---- gold in the floors, and the water ----------------------------------------------------------------------------------------------------------------------------------

def strip(points, wide, tint=GOLD_, y=.035):
    for a, b in zip(points, points[1:]):
        d = V((b.x - a.x, 0, b.z - a.z))
        if d.length < .01:
            continue
        n = V((-d.z, 0, d.x)).normalized() * wide / 2
        q = [a - n, a + n, b + n, b - n]
        up = (q[1] - q[0]).cross(q[2] - q[0]).y > 0
        inlay.add([p + V((0, y, 0)) for p in q], [[0, 1, 2, 3] if up else [3, 2, 1, 0]], [tint])
def circuit(nodes, off, wide=.2, jog=1.1):
    """A line of gold along a way that now and then steps aside, like the ones in the picture."""
    line, o, pts = curve(nodes, .7), off, []
    for i, (p, q) in enumerate(zip(line, line[1:])):
        for change in ((False, True) if i % 11 == 10 else (False,)):
            o = off + (jog if o == off else 0) if change else o
            n = beside_(p, q, o)
            pts.append(V((p[0] + n.x, p[2], p[1] + n.z)))
    strip(pts, wide)
for nodes in (ENTRY, DOWN, STUB, KING_WEST, KING_EAST, TO_ROUND, STAIR, BRANCH, TO_PALM):
    circuit(nodes, -1.6); circuit(nodes, 1.1, .13, -.8)
for (x, z), r, y in LAND_ROOMS[1:]:
    flat_ring(inlay, x, y + .035, z, r * .52, r * .52 + .18, GOLD_); flat_ring(inlay, x, y + .035, z, r * .84, r * .84 + .1, GOLD_)
# On the lake two lines of gold just under the surface show how far you can walk, and a flat kerb runs outside them.
gx_, gz_ = np.arange(-40, 40, .3), np.arange(100, 186, .3)
mesh_ = np.meshgrid(gx_, gz_)
glass = on_glass(mesh_[0].ravel(), mesh_[1].ravel()).reshape(mesh_[0].shape)
for by, wide, tint in ((0., .34, MARBLE[2]), (.75, .12, GOLD_)):
    for a, b in contour(glass - by, gx_, gz_):
        x, z = (a[0] + b[0]) / 2, (a[1] + b[1]) / 2
        if by == 0 and float(np.maximum(on_deck(x, z)[0], on_isle(x, z)[0])[0]) > -.2:
            continue
        strip([V((a[0], 0, a[1])), V((b[0], 0, b[1]))], wide, tint, .03 if by else .12)
flat_ring(inlay, hx, .03, hz, WELL, WELL + .3, GOLD_); flat_ring(inlay, hx, .03, hz, 5.6, 5.72, GOLD_)
for a in range(0, 360, 72):
    d = V((cos(radians(a + 126)), 0, sin(radians(a + 126))))
    strip([V((hx, 0, hz)) + d * WELL, V((hx, 0, hz)) + d * 13.2], .1)
lake.add([V((x, 0, z)) for z in np.linspace(14, 276, 12) for x in np.linspace(-122, 122, 12)], [[k * 12 + i, (k + 1) * 12 + i, (k + 1) * 12 + i + 1, k * 12 + i + 1] for k in range(11) for i in range(11)], [WHITE] * 121)

# ---- the sky, twice ------------------------------------------------------------------------------------------------------------------------------------------------------------

EYE = V((0, 0, 120))
def heaven(p):
    d = (p - EYE).normalized()
    e = abs(math.asin(clamp(d.y, -1, 1)))
    c = HORIZON.lerp(LOW_, clamp(e / .2)).lerp(MIDDLE_, clamp((e - .16) / .34)).lerp(ZENITH, clamp((e - .5) / .7))
    bank = clamp(2.6 * noise.noise(V((d.x * 3.1, abs(d.y) * 9, d.z * 3.1))) + .1) * clamp((.8 - e) * 2.4)
    return c.lerp(lin("f2dcf4"), bank * .8)
RISES = [0, 1.5, 3, 5, 7, 9, 11, 13, 15, 17, 19, 21, 23, 25, 27, 29, 31, 33, 35, 38, 41, 45, 50, 56, 64, 75, 89]
for sign in (1, -1):
    sheet(sky, [[EYE + V((sin(a) * cos(e), sin(e) * sign, cos(a) * cos(e))) * 1500 for a in np.linspace(-pi, pi, 145)] for e in np.radians(RISES)], heaven, lambda c: EYE - c)
    # The dark sun: a black disc before a burning ring, 21 degrees over the horizon.
    c, r = EYE + V((0, sin(radians(21)) * sign, cos(radians(21)))) * 1400, 118
    toward = (EYE - c).normalized()
    u, w = V((1, 0, 0)), V((1, 0, 0)).cross(toward).normalized()
    for r0, r1, c0, c1, off in ((0, .96, lin("4a3768"), lin("2c1f45"), 12), (.95, 1.06, lin("ffe2b8"), lin("fff6ea"), 14), (1.06, 1.2, lin("ffeeda"), lin("dfb9d6"), 13)):
        rows = [[c + toward * off + (u * cos(a) + w * sin(a)) * r * f for a in np.linspace(0, 2 * pi, 65)] for f in (r0, r1)]
        sheet(sky, rows, lambda p: c0 if (p - c - toward * off).length < r * (r0 + r1) / 2 else c1, lambda m: toward)

# ---- out ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------

modules = [ground, bridge, city, roots, night, inlay, lake, sky, *pieces.values()]
for m in modules:
    print("[land] %-14s %7d triangles" % (m.name, m.tris()))
print("[land] all", sum(m.tris() for m in modules), "triangles in", len(modules), "modules")
for old in (ROOT / "FBX").glob("OC_*.fbx"):
    old.unlink()
objects = export(ROOT / "FBX", modules)
(ROOT / "FBX" / "places.json").write_text(json.dumps({"hangs": HANGS, "pans": [[p[0], SCALES, p[1]] for p, _ in PANS], "pan_radius": PR, "knots": [[x, SCALES + 3.3, z] for x, z in KNOTS],
    "round": {"at": [cx, RING, cz], "radius": rr, "half": ROUND["half"]}, "well": [hx, 0, hz, WELL], "fingers": FINGERS, "hall": [MIDDLE[0], HALL, MIDDLE[1], RADIUS],
    "throne": [tx, SHELF, tz], "sapling": [sx, SHELF, sz], "crown": [qx, SHELF, qz], "night": [[x, 0, z, r] for (x, z), r in STATIONS]}, indent=1), encoding="utf-8")
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "OldCapitalLand.blend"))
