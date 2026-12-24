"""What the people of the Lost Valley share: one skeleton, a head whose face is torn open by light, hair, hands, cloth and shreds.

They are echoes of people who repeat their last morning (docs/design/levels/lost-valley.md). After docs/splashart/04-the-lost.png.
The shared toonkit, foekit and fenkit are used as they are; lock, spline, melt and trace come from the Lantern Keeper's kit.
Metres, Z up, they face +Y, so their right is +X. Rest pose: arms a little out from the sides.
"""
import sys
from pathlib import Path
_here = Path(__file__).resolve().parent
sys.path[:0] = [str(_here), str(_here.parent), str(_here.parent / "HighmarchFoes"), str(_here.parent / "FenlightFoes")]
import toonkit as tk
from fenkit import *

# ---- colours, picked from the picture -----------------------------------------------------------------------------------------
SKIN, SKIN_LIT, SKIN_DEEP = lin("c99a8e"), lin("e6bfae"), lin("7d5560")
CREAM, CREAM_OLD, CREAM_DEEP = lin("e0d3c4"), lin("bfae9f"), lin("8d7c7c")
GOLD, GOLD_LIT, GOLD_DEEP = lin("c1953f"), lin("efcd7c"), lin("7d5a2a")
VEIL, VEIL_LIT = lin("8f78cc"), lin("c9b4f4")                         # what cloth and skin turn into near the light
INK_ = lin("261a26")
LIGHT = []                                                              # everything that shines goes here and becomes a mesh of its own

def begin(prefix, seed):
    start(prefix, "e9dcff", seed)
    tk._m["glow"].name = prefix + "_glow"
shine = dict(mat="glow", tone=(1, 1), jitter=0, edge=0, bevel=0, into=LIGHT, keep=True)

# ---- bones: the same for all four -----------------------------------------------------------------------------------------------
m_ = lambda v, q: V((v.x * q, v.y, v.z))
SHO, ELB, WRI = V((.172, -.008, 1.340)), V((.306, -.029, 1.0945)), V((.398, .032, .870))
HIP, KNE, ANK, BALL, TOE = V((.088, 0, .850)), V((.098, .018, .455)), V((.104, -.018, .084)), V((.110, .092, .027)), V((.116, .168, .021))
ALONG = (WRI - ELB).normalized()                                     # down the forearm, over the back of the hand
PALM = (V((-1, 0, 0)) + ALONG * ALONG.x).normalized()                # where the palm looks
THUMB = PALM.cross(ALONG).normalized()
THUMB = THUMB if THUMB.y > 0 else -THUMB
KNUCKLE, JOINT_ = WRI + ALONG * .080, WRI + ALONG * .116
GRIP = WRI + ALONG * .073 + PALM * .027                              # what a hand holds has its middle here
CHIN = 1.452
HEAD_K = .92
hw = lambda x, y, z: V((x * HEAD_K, y * HEAD_K, CHIN + (z - 1.667) * HEAD_K))     # from the Lantern Keeper's head to theirs
NAPE = hw(0, -.125, 1.755)
SKIRT = {f"sk{f}_{s}": (q, y) for s, q in (("r", 1), ("l", -1)) for f, y in (("f", .10), ("b", -.10))}
BONES = [("root", (0, 0, 0), (0, 0, .2), None), ("hips", (0, 0, .88), (0, 0, .985), "root"), ("spine", (0, 0, .985), (0, 0, 1.126), "hips"), ("chest", (0, 0, 1.126), (0, 0, 1.34), "spine"),
         ("neck", (0, -.010, 1.377), (0, 0, 1.465), "chest"), ("head", (0, 0, 1.465), (0, 0, 1.69), "neck"), ("tail_1", NAPE, NAPE + V((0, -.05, -.13)), "head"), ("tail_2", NAPE + V((0, -.05, -.13)), NAPE + V((0, -.06, -.29)), "tail_1")]
for s, q in (("r", 1), ("l", -1)):
    BONES += [(f"shoulder_{s}", m_(V((.030, 0, 1.318)), q), m_(SHO, q), "chest"), (f"arm_{s}", m_(SHO, q), m_(ELB, q), f"shoulder_{s}"), (f"fore_{s}", m_(ELB, q), m_(WRI, q), f"arm_{s}"),
              (f"hand_{s}", m_(WRI, q), m_(KNUCKLE, q), f"fore_{s}"), (f"fing_{s}", m_(KNUCKLE, q), m_(JOINT_, q), f"hand_{s}"), (f"tip_{s}", m_(JOINT_, q), m_(JOINT_ + ALONG * .040, q), f"fing_{s}"),
              (f"thumb_{s}", m_(WRI + ALONG * .026 + THUMB * .023, q), m_(WRI + ALONG * .068 + THUMB * .044 + PALM * .010, q), f"hand_{s}"), (f"hold_{s}", m_(GRIP, q), m_(GRIP + THUMB * .10, q), f"hand_{s}"),
              (f"leg_{s}", m_(HIP, q), m_(KNE, q), "hips"), (f"shin_{s}", m_(KNE, q), m_(ANK, q), f"leg_{s}"), (f"foot_{s}", m_(ANK, q), m_(BALL, q), f"shin_{s}"), (f"toe_{s}", m_(BALL, q), m_(TOE, q), f"foot_{s}")]
for n, (q, y) in SKIRT.items():
    a, b, c = V((q * .088, y, .85)), V((q * .098, y * 1.5, .455)), V((q * .104, y * 1.9, .09))
    BONES += [(n + "1", a, b, "hips"), (n + "2", b, c, n + "1")]
SHREDS = {"shred_1": (V((0, -.16, 1.25)), "chest"), "shred_2": (V((0, -.18, .80)), "hips"), "shred_3": (V((0, -.20, .35)), "hips")}
BONES += [(n, c, c + V((0, 0, .12)), up) for n, (c, up) in SHREDS.items()]

_plain = skeleton
def skeleton(bones):
    """foekit's, but the hold bones know which way is up: +Y towards the thumb, +Z where the fingers point."""
    rig = _plain(bones)
    bpy.ops.object.mode_set(mode="EDIT")
    for s, q in (("r", 1), ("l", -1)):
        rig.data.edit_bones["hold_" + s].align_roll(m_(ALONG, q))
    bpy.ops.object.mode_set(mode="OBJECT")
    REST.update({b.name: b.matrix_local.copy() for b in rig.data.bones})
    return rig

# ---- how cloth and skin go with the bones ----------------------------------------------------------------------------------------
head, hips, chest = only("head"), only("hips"), only("chest")
side_of = lambda p: "r" if p.x > 0 else "l"
turned = lambda p, cy=-.01: math.degrees(math.atan2(p.x, p.y - cy))
def trunk(p):
    w = mix({"hips": 1}, {"spine": 1}, ramp(p.z, .915, 1.02))
    return mix(w, {"chest": 1}, ramp(p.z, 1.055, 1.18))
def throat(p):
    return mix(mix({"chest": 1}, {"neck": 1}, ramp(p.z, 1.355, 1.41)), {"head": 1}, ramp(p.z, 1.44, 1.495))
def sleeve(p):
    s = side_of(p)
    q = V((abs(p.x), p.y, p.z))
    w = mix({"chest": .35, f"shoulder_{s}": .65}, {f"arm_{s}": 1}, ramp((q - SHO).dot((ELB - SHO).normalized()), -.045, .045))
    return mix(w, {f"fore_{s}": 1}, ramp((q - ELB).dot((ALONG + (ELB - SHO).normalized()).normalized()), -.04, .04))
def trouser(p):
    s = side_of(p)
    w = mix({f"shin_{s}": 1}, {f"leg_{s}": 1}, ramp(p.z, .39, .52))
    return mix(w, {"hips": 1}, ramp(p.z, .68, .86) * (1 if abs(p.x) > .045 else 1.2))
def boot(p):
    s = side_of(p)
    w = mix({f"foot_{s}": 1}, {f"toe_{s}": 1}, ramp(p.y, .066, .120))
    return mix(w, {f"shin_{s}": 1}, ramp(p.z, .075, .130))
def skirt_(p):
    """Below the hips on four pairs of bones: front and back, right and left."""
    r, f = clamp(.5 + p.x / .20), clamp(.5 + p.y / .16)
    low = clamp(ramp(p.z, .52, .39))
    parts = {}
    for n, (q, y) in SKIRT.items():
        k = (r if q > 0 else 1 - r) * (f if y > 0 else 1 - f)
        parts[n + "1"], parts[n + "2"] = k * (1 - low), k * low
    return mix({k: v for k, v in parts.items() if v > .001}, {"hips": 1}, ramp(p.z, .74, .90))
def over_shoulders(x0=.10, x1=.24, much=.68):
    """A cape or a hood: with the arms at the sides, with the chest in front and behind."""
    def f(p):
        s = side_of(p)
        return mix({"chest": 1}, {f"shoulder_{s}": 1 - much, f"arm_{s}": much}, ramp(abs(p.x), x0, x1) * clamp(1.25 - abs(abs(turned(p)) - 90) / 90))
    return f

# ---- shapes -----------------------------------------------------------------------------------------------------------------------
def spline(points, n):
    """Catmull-Rom through the points, n steps a piece."""
    p = [V(q) for q in points]
    p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]
    out = []
    for i in range(1, len(p) - 2):
        for k in range(n):
            t = k / n
            a, b, c, d = p[i - 1:i + 3]
            out.append((b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t * t + (b * 3 - a - c * 3 + d) * t ** 3) * .5)
    return out + [p[-2]]
def lock(points, wide, thick, tint, weight, out=None, n=2, taper=.7, root=.55, **kw):
    """One lock of hair along a line: a lens in section, pointed at the end. out(p): away from the head."""
    line = spline(points, n)
    section, m, loops = ((-1, -.1), (-.15, .95), (1, -.1), (0, -.5)), len(line) - 1, []
    for i, p in enumerate(line):
        t = i / m
        d = (line[min(i + 1, m)] - line[max(i - 1, 0)]).normalized()
        o = V(out(p)) if out else Z
        o = (o - d * o.dot(d)).normalized()
        s = d.cross(o)
        k = (root + (1 - root) * min(1, t * 3.2)) * (1 if t < taper else max(.03, (1 - t) / (1 - taper)) ** .75)
        loops.append([p + s * wide * .5 * k * x + o * thick * k ** .7 * y for x, y in section])
    return rings(loops, tint, weight, **{"bevel": 0, "tone": (.74, 1.12), "jitter": .02, **kw})
def strip(line, wide, tint, weight, **kw):
    """A flat line of paint on a surface: line of (point, normal), wide per point."""
    bm, rows = bmesh.new(), []
    for i, (p, o) in enumerate(line):
        d = (line[min(i + 1, len(line) - 1)][0] - line[max(i - 1, 0)][0]).normalized()
        s = d.cross(o).normalized()
        w = wide[i] if isinstance(wide, (list, tuple)) else wide
        rows.append([bm.verts.new(p + s * w * .5), bm.verts.new(p - s * w * .5)])
    for i, (a, b) in enumerate(zip(rows, rows[1:])):
        f = bm.faces.new((a[0], a[1], b[1], b[0]))
        f.normal_update()
        if f.normal.dot(line[i][1]) < 0:
            f.normal_flip()
    return commit(bm, tint, weight, **{"bevel": 0, "tone": (1, 1), "jitter": 0, "edge": 0, "keep": True, **kw})
def melt(a, b, k):
    h = max(k - abs(a - b), 0.) / k
    return min(a, b) - h * h * k * .25
def egg(p, c, r):
    q = V(((p.x - c[0]) / r[0], (p.y - c[1]) / r[1], (p.z - c[2]) / r[2]))
    g = V((q.x / r[0], q.y / r[1], q.z / r[2])).length
    return q.length * (q.length - 1) / g if g > 1e-6 else -min(r)
def pill(p, a, b, ra, rb):
    a, b = V(a), V(b)
    d = b - a
    t = max(0., min(1., (p - a).dot(d) / d.length_squared))
    return (p - a - d * t).length - (ra + (rb - ra) * t)
def trace(field, start_, way, far):
    r, way = 0., V(way).normalized()
    for _ in range(60):
        g = field(V(start_) + way * r)
        r += g * .85
        if g < 1e-5 or r > far:
            break
    return V(start_) + way * r
def table_at(rows, z):
    """Reads (height, a, b, ...) rows, highest or lowest first."""
    rows = sorted(rows)
    if z <= rows[0][0]:
        return rows[0][1:]
    for (z0, *u), (z1, *w) in zip(rows, rows[1:]):
        if z <= z1:
            t = (z - z0) / (z1 - z0)
            return tuple(lerp(i, j, t) for i, j in zip(u, w))
    return rows[-1][1:]

class Round:
    """A body or a garment as ovals over height: rows of (height, half width, half depth, middle forward). fold(a, z) pushes it in and out."""
    def __init__(self, *rows, fold=None):
        self.rows, self.fold = rows, fold or (lambda a, z: 0.)
    def at(self, a, z, out=0.):
        rx, ry, cy = table_at(self.rows, z)
        up, dn = table_at(self.rows, z + .02), table_at(self.rows, z - .02)
        r = radians(a)
        slope = ((dn[0] - up[0]) + (dn[1] - up[1])) * .5 / .04
        n = V((sin(r) * ry, cos(r) * rx, 0)).normalized()
        n = (n + Z * clamp(slope, -2.5, 2.5)).normalized()
        return V((sin(r) * rx, cy + cos(r) * ry, z)) + n * (out + self.fold(a, z)), n
    def ahead(self, x, z, out=0.):
        """Straight in front, at a distance from the middle line."""
        a = clamp(math.degrees(math.asin(clamp(x / table_at(self.rows, z)[0], -.99, .99))), -88, 88)
        return self.at(a, z, out)
    def skin(self, tint, weight, n=22, top=None, low=None, caps=(True, True), **kw):
        zs = sorted(z for z, *_ in self.rows if (low is None or z >= low) and (top is None or z <= top))
        return rings([[self.at(a, z)[0] for a in steps(0, 360, n)[:-1]] for z in zs], tint, weight, caps=caps, **{"bevel": 0, "tone": (.74, 1.10), "jitter": .02, **kw})
    def cloth(self, a0, a1, zs, tint, weight, n=16, thick=.007, out=0., hem=None, closed=False, **kw):
        """A piece cut from it: zs from top to bottom; hem(a) may move the lowest row up or down. a0, a1: angles, or functions of the height."""
        grid = []
        for i, z in enumerate(zs):
            row = []
            b0, b1 = (e(z) if callable(e) else e for e in (a0, a1))
            for a in (steps(b0, b1, n)[:-1] if closed else steps(b0, b1, n)):
                zz = z + (hem(a) * (i / (len(zs) - 1)) ** 2 if hem else 0.)
                row.append(self.at(a, zz, out))
            grid.append(row)
        return sheet(grid, tint, weight, thick, closed, **{"tone": (.72, 1.10), "jitter": .025, **kw})
    def line(self, pts, r, tint, weight, out=.004, n=4, knots=(), step=2):
        """A raised thread along (angle, height) points: the gold roots. knots: which of its points carry a bead."""
        path = spline([V((a, z * 100, 0)) for a, z in pts], step)
        q = [self.at(p.x, p.y / 100, out)[0] for p in path]
        k = len(q) - 1
        tube(q, [r * (1 - .35 * i / k) for i in range(k + 1)], tint, weight, n=n, bevel=0, tone=(.62, 1.22), jitter=.05)
        for i in knots:
            p, o = self.at(*pts[i], out)
            bead(p, o, r * 2.3, weight)

def bead(p, o, r, weight, tint=GOLD_LIT):
    _, u, w = frame_of(o)
    hull([p + (u * cos(a) + w * sin(a)) * r for a in steps(0, 2 * pi, 5)[:-1]] + [p + V(o) * r * .8], tint, weight, bevel=0, tone=(.60, 1.2))
def tatter(line, wide, tint, weight, side, thick=.003, ragged=.02, **kw):
    """A narrow ribbon along a line, its end torn; side: across it."""
    side, k, rows = V(side).normalized(), len(line) - 1, []
    for i, p in enumerate(line):
        d = (V(line[min(i + 1, k)]) - V(line[max(i - 1, 0)])).normalized()
        o = side.cross(d).normalized()
        w = wide * (.55 + .45 * min(1, 2.5 * i / k))
        rows.append([(V(p) + side * w * v - o * abs(v) * wide * .25 + d * (ragged * (1 if v > .2 else -.6 if v > -.2 else .5) if i == k else 0), o) for v in (-.5, 0, .5)])
    return sheet(rows, tint, weight, thick, False, **{"tone": (.70, 1.12), **kw})
def patchy(tint, size=9, much=.22, z0=.0, z1=.0, turn_to=VEIL, amount=.0, stretch=2.4):
    """Cloth: uneven, and between z1 and its hem at z0 it turns into the valley's violet."""
    def f(p):
        c = tint * (1 + much * noise.noise(V((p.x * size, p.y * size, p.z * size / stretch))))
        if amount:
            c = c.lerp(turn_to, amount * clamp((z1 - p.z) / (z1 - z0)) ** 1.6)
        return c
    return f

# ---- light: the tear in the face and the shreds ----------------------------------------------------------------------------------------
EDGES = (((0, .30, .55, .95, .70, 1., .62, .40, .16, 0), (0, .45, .95, .60, .85, .45, .70, .30, .20, 0)),      # half widths left and right along a shred
         ((0, .22, .70, .50, 1., .80, .95, .45, .22, 0), (0, .60, .50, .90, .55, .75, .30, .45, .12, 0)),
         ((0, .18, .34, .80, 1., .62, .80, .60, .24, 0), (0, .25, .70, .48, .95, 1., .50, .28, .22, 0)))
def flame(points, wide, weight, out, kind=None):
    """One shred of light: thin, pointed at both ends, its edges torn. out(p) or a direction: where its flat side looks."""
    left, right = EDGES[(random.randrange(3) if kind is None else kind) % 3]
    line = spline(points, 12)
    m = len(left) - 1
    bm, rows = bmesh.new(), {1: [], -1: []}
    for i in range(m + 1):
        x = i / m * (len(line) - 1)
        k = min(int(x), len(line) - 2)
        p, d = line[k].lerp(line[k + 1], x - k), (line[k + 1] - line[k]).normalized()
        o = V(out(p) if callable(out) else out)
        o = (o - d * o.dot(d)).normalized()
        s = d.cross(o)
        for q in (1, -1):
            rows[q].append([bm.verts.new(c) for c in ((p,) if i in (0, m) else (p + s * wide * .5 * left[i], p - s * wide * .5 * right[i]))])
    for q in (1, -1):
        for a, b in zip(rows[q], rows[q][1:]):
            bm.faces.new([a[0], *b, *a[1:]][::q])
    return commit(bm, GLOW, weight, **shine)

class Head:
    """A smooth head without a face. wide, jaw, nose: how it differs from the next one's."""
    def __init__(self, wide=1., jaw=1., nose=1., cheeks=1., tint=(SKIN, SKIN_LIT, SKIN_DEEP)):
        self.wide, self.jaw, self.nose, self.cheeks, self.tint = wide, jaw, nose, cheeks, tint
        self.c = hw(0, .012, 1.782)
    def field(self, p):
        x = V((abs(p.x) / HEAD_K / self.wide, p.y / HEAD_K, (p.z - CHIN) / HEAD_K + 1.667))
        j, c, n = self.jaw, self.cheeks, self.nose
        d = egg(x, (0, -.014, 1.832), (.092, .113, .112))
        d = melt(d, egg(x, (0, .032, 1.764), (.066, .074, .098)), .040)
        d = melt(d, pill(x, (.058 * j, -.008, 1.742), (.022 * j, .070, 1.686), .0165 * j, .0155 * j), .030)
        d = melt(d, pill(x, (0, .086, 1.682), (.011 * j, .083, 1.680), .0155, .014), .018)
        d = melt(d, egg(x, (.050, .064, 1.773), (.022 * c, .023 * c, .016 * c)), .024)
        d = -melt(-d, egg(x, (.0345, .113, 1.795), (.022, .016, .014)), .018)
        d = melt(d, pill(x, (0, .094, 1.808), (0, .115 + .004 * n, 1.760), .0055, .0078 * n), .014)
        d = melt(d, egg(x, (0, .0935, 1.721), (.022, .010, .011)), .012)
        return d * HEAD_K * min(1, self.wide)
    def on(self, a, e, out=0.):
        """The skin seen from the head's middle: angle from straight ahead to the right, angle up."""
        a, e = radians(a), radians(e)
        d = V((sin(a) * cos(e), cos(a) * cos(e), sin(e)))
        p = trace(self.field, self.c + d * .24, -d, .3)
        return p + d * out
    def build(self, tear, throat_r=.047, ears=True):
        """The skull, and the tear: a closed line of (angle, up) round the face, sharp corners and all."""
        skin_, lit_, deep = self.tint
        around = [-140, -108, -84, -66, -50, -36, -24, -12, 0, 12, 24, 36, 50, 66, 84, 108, 140, 180]
        rise = [80, 48, 30, 18, 8, -2, -12, -22, -32, -41, -52, -64]
        middle = V((sum(x for x, _ in tear) / len(tear), sum(y for _, y in tear) / len(tear), 0))
        def near(p):
            d = p - self.c
            a, e = math.degrees(math.atan2(d.x, d.y)), math.degrees(math.atan2(d.z, math.hypot(d.x, d.y)))
            return min((V((a, e, 0)) - V((x0, y0, 0))).length for x0, y0 in tear)
        def paint(p):
            c = skin_.lerp(lit_, clamp((p.z - 1.50) / .10) * .4)
            c = c.lerp(deep, .75 * clamp((1.472 - p.z) / .012))
            c = c.lerp(deep, .35 * clamp((p.z - 1.585) / .03))
            return c.lerp(VEIL, .55 * clamp(1 - near(p) / 24))
        def inside(a, e):
            odd = False
            for (x0, y0), (x1, y1) in zip(tear, tear[1:] + tear[:1]):
                if (y0 > e) != (y1 > e) and a < x0 + (e - y0) * (x1 - x0) / (y1 - y0):
                    odd = not odd
            return odd
        tear = list(tear)
        rings([[self.on(a, e, -.007 if inside(middle.x + (a - middle.x) / 1.14, middle.y + (e - middle.y) / 1.14) else 0.) for a in around] for e in rise], paint, head, bevel=0, tone=(.86, 1.05), jitter=0, edge=0)
        tube([(0, -.012, 1.315), (0, -.012, 1.392), (0, .002, 1.500)], (throat_r * 1.18, throat_r, throat_r * 1.02), lambda p: skin_.lerp(deep, .85 * clamp((p.z - 1.392) / .05) * clamp(.55 + p.y / .05)), throat, n=12, bevel=0, tone=(.80, 1.04), jitter=0)
        for q in ((1, -1) if ears else ()):
            E = V((q * .087 * HEAD_K * self.wide, hw(0, -.012, 0).y, hw(0, 0, 1.782).z))
            rim = [E + V((q * x, y, z)) * HEAD_K for x, y, z in ((.004, .012, .026), (.013, .004, .033), (.019, -.010, .031), (.021, -.019, .016), (.017, -.018, -.002), (.010, -.010, -.018), (.005, .002, -.030), (.001, .009, -.024))]
            hull(rim + [p - V((q * .012, -.003, 0)) for p in rim], skin_.lerp(VEIL, .15), head, bevel=0, tone=(.80, 1.06), jitter=0)
            hull([E + V((q * (x + .003), y, z)) * HEAD_K for x, y, z in ((.010, .006, .018), (.019, -.008, .021), (.0195, -.012, .006), (.013, -.006, -.010))] + [E + V((q * .006, -.002, .006))], deep, head, bevel=0, tone=(.9, 1.), jitter=0)
        # The tear lies on the skin like a sheet of light and follows brow, nose, mouth and chin.
        bm, rows = bmesh.new(), []
        mid = bm.verts.new(self.on(middle.x, middle.y, .005))
        for k, o in ((.16, .005), (.32, .005), (.50, .005), (.74, .005), (1., .005), (1.0, -.011)):
            rows.append([bm.verts.new(self.on(lerp(middle.x, x, k), lerp(middle.y, y, k), o)) for x, y in tear])
        n = len(tear)
        for i in range(n):
            bm.faces.new((mid, rows[0][i], rows[0][(i + 1) % n]))
            for a, b in zip(rows, rows[1:]):
                bm.faces.new((a[i], b[i], b[(i + 1) % n], a[(i + 1) % n]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if sum((f.calc_center_median() - self.c).dot(f.normal) for f in bm.faces) < 0:
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
        commit(bm, GLOW, head, **shine)
    def flames(self, *lines):
        """Shreds that begin on the face: (width, points, which edge); a point is (angle, up, how far off the skin), or a place in space."""
        for w, pts, kind in lines:
            line = [p if isinstance(p, V) else self.on(p[0], p[1], p[2]) for p in pts]
            flame(line, w, head, lambda p: p - self.c + V((0, 0, .02)), kind)

# ---- hair: places on the scalp are given as (round, up, off it) from the head's middle -----------------------------------------------------
class Hair:
    C = hw(0, -.016, 1.826)
    R = V((.0985, .121, .125)) * HEAD_K
    def __init__(self, dark, mid, light, wide=1.):
        self.dark, self.mid, self.light, self.r = dark, mid, light, V((self.R.x * wide, self.R.y, self.R.z))
    def at(self, a, e, out=0.):
        a, e = radians(a), radians(e)
        d = V((sin(a) * cos(e), cos(a) * cos(e), sin(e)))
        r = 1 / math.sqrt((d.x / self.r.x) ** 2 + (d.y / self.r.y) ** 2 + (d.z / self.r.z) ** 2)
        return self.C + d * (r + out)
    def away(self, p):
        return p - self.C + V((0, 0, .03))
    def paint(self, k):
        """k 0 dark, 1 the lit strands."""
        c = self.dark.lerp(self.mid, clamp(k * 2)).lerp(self.light, clamp(k * 2 - 1))
        return lambda p: c * (1 + .18 * noise.noise(V((p.x * 60, p.y * 40, p.z * 40))))
    def cap(self, line, out=.004, n=20):
        """The dark ground under the locks, down to the hairline line(angle) in degrees up."""
        rows = []
        for t in (0, .25, .5, .75, .95):
            rows.append([self.at(a, lerp(line(a), 90, t), .001 if t == 0 else out) for a in steps(-180, 180, n)[:-1]])
        rings(rows, self.paint(.05), head, bevel=0, tone=(.80, 1.05), jitter=.02, caps=(False, True))
    def lock(self, pts, wide, thick=.009, k=.4, weight=head, **kw):
        line = [p if isinstance(p, V) else self.at(*p) for p in pts]
        lock(line, wide, thick, self.paint(k), weight, out=self.away, **kw)
    def comb(self, crown, phi, e, wide, k, lift=.030, flick=(0, 0, .02), t0=.10, t1=1., thick=.012, n=2, **kw):
        """A lock from the crown (round, up) over the head to (phi, e); flick: its end goes on (round, up, off)."""
        way = lambda a, b: V((sin(radians(a)) * cos(radians(b)), cos(radians(a)) * cos(radians(b)), sin(radians(b))))
        s, g, pts = way(*crown), way(phi, e), []
        for i, t in enumerate(steps(t0, t1, 2)):
            d = s.slerp(g, t)
            a, b = math.degrees(math.atan2(d.x, d.y)), math.degrees(math.asin(clamp(d.z, -1, 1)))
            pts.append(self.at(a, b, (.010, lift, lift * .85)[i]))
        a, b = math.degrees(math.atan2(d.x, d.y)), math.degrees(math.asin(clamp(d.z, -1, 1)))
        pts.append(self.at(a + flick[0], b + flick[1], lift * .5 + flick[2]))
        self.lock(pts, wide, thick, k, n=n, **kw)
    def wisp(self, phi, e, round_, up, off, wide=.017, k=.3):
        """A thin strand that leaves the head and curls over."""
        self.lock([(phi, e, .022), (phi + round_ * .45, e + up * .2, .030 + off * .5), (phi + round_ * .9, e + up * .75, .028 + off), (phi + round_ * 1.02, e + up * 1.15, .026 + off * .72)], wide, .007, k, n=2, taper=.12, root=.9)
def between(knots):
    def f(a):
        a = abs((a + 180) % 360 - 180)
        for (a0, y0), (a1, y1) in zip(knots, knots[1:]):
            if a <= a1:
                return lerp(y0, y1, (a - a0) / (a1 - a0))
        return knots[-1][1]
    return f

# ---- arms, hands, shoes ------------------------------------------------------------------------------------------------------------------
def bare_arm(q, thick=1., tint=(SKIN, SKIN_LIT, SKIN_DEEP), flour=0.):
    """Forearm and hand, four fingers on two bones and a thumb."""
    s, (skin_, lit_, deep) = "r" if q > 0 else "l", tint
    b, c = m_(ELB, q), m_(WRI, q)
    d1 = (c - b).normalized()
    def paint(p):
        return skin_.lerp(lit_, .45).lerp(CREAM * 1.05, flour * clamp(.4 + noise.noise(p * 30) * 1.6))
    tube([b - d1 * .01, b + d1 * .075, b + d1 * .165, c + d1 * .010], [r * thick for r in (.040, .043, .034, .027)], paint, sleeve, n=9, bevel=0, tone=(.80, 1.05), jitter=.01)
    n, t_ = m_(PALM, q), m_(THUMB, q)
    k = .88 * (1 + (thick - 1) * .6)
    at = lambda f, x, y: c + d1 * f * .88 + t_ * x * k + n * y * k
    hand = only(f"hand_{s}")
    hull([at(f, x, y) for f, x0, x1, y0, y1 in ((-.004, -.024, .024, -.015, .013), (.045, -.036, .036, -.018, .013), (.092, -.040, .038, -.014, .012)) for x in (x0, x1) for y in (y0, y1)] + [at(.050, -.02, -.021), at(.050, .02, -.021)], paint, hand, bevel=0, tone=(.82, 1.06), jitter=.01)
    hull([at(.012, .020, .006), at(.012, .010, .018), at(.050, .040, .016), at(.060, .022, .018), at(.030, .040, .004), at(.055, .040, .000)], paint, hand, bevel=0, tone=(.82, 1.04), jitter=.01)
    for x, l, r in ((.029, .078, .0112), (.0095, .088, .0118), (-.0105, .083, .0114), (-.030, .066, .0100)):
        r *= k
        k0, k1, k2 = at(.090, x, -.001), at(.132, x, -.001), at(.090 + l, x, .001)
        tube([k0 - d1 * .006, k1], (r * 1.05, r), paint, only(f"fing_{s}"), n=5, bevel=0, tone=(.80, 1.05), jitter=.01)
        tube([k1 - d1 * .003, k1.lerp(k2, .6), k2 + d1 * .004], (r * .98, r * .90, r * .45), paint, only(f"tip_{s}"), n=5, bevel=0, tone=(.80, 1.05), jitter=.01)
    k0, k1 = at(.026, .026, .006), at(.070, .050, .016)
    tube([k0, k0.lerp(k1, .55), k1, k1 + (k1 - k0) * .52 + n * .004], [r * k for r in (.0145, .0135, .0120, .0060)], paint, only(f"thumb_{s}"), n=6, bevel=0, tone=(.80, 1.05), jitter=.01)
def rolled(q, tint, at=.012, r=.058, rows=2, weight=sleeve):
    """The thick roll of a pushed-up sleeve, at metres below the elbow."""
    b, d1 = m_(ELB, q), (m_(WRI, q) - m_(ELB, q)).normalized()
    _, u, w = frame_of(d1)
    for k in range(rows):
        e, o = b + d1 * (at - k * .030) + V((0, 0, .004 * k)), r + .005 * k
        loops = [[e + d1 * (h + .008 * sin(3 * t + k * 2 + q)) + (u * cos(t) + w * sin(t)) * (o * f + .004 * sin(5 * t + k)) for t in steps(0, 2 * pi, 10)[:-1]] for h, f in ((-.022, .86), (-.006, 1.06), (.016, 1.0), (.014, .70))]
        rings(loops, tint, weight, bevel=0, tone=(.72, 1.10), caps=(True, True))
def boots(q, tint, sole=INK_, high=.17, wide=1.):
    x0 = ANK.x + .004
    at = lambda pts: [V((q * (x0 + sx * w * wide), y, z)) for y, w, z in pts for sx in (-1, 1)]
    hull(at(((-.072, .028, .018), (-.066, .032, .066), (-.018, .037, .096), (.026, .040, .082), (.074, .044, .058), (.130, .042, .046), (.170, .030, .036), (.180, .022, .020), (.130, .047, .018), (.05, .044, .018), (-.044, .033, .018))), tint, boot, bevel=0, tone=(.66, 1.14))
    hull(at(((-.077, .032, .0), (-.077, .032, .020), (.04, .046, .020), (.130, .051, .020), (.176, .035, .022), (.190, .022, .018), (.190, .022, .004), (.130, .051, .0), (.04, .046, .0))), sole, boot, bevel=0, tone=(.8, 1.1))
    c = V((q * x0, -.024, 0))
    tube([c + Z * .075, c + Z * (.075 + high * .5) + X * q * .001, c + Z * high], (.041 * wide, .046 * wide, .053 * wide), tint, boot, n=9, bevel=0, tone=(.66, 1.14))
    tube([c + Z * (high - .012), c + Z * (high + .012)], (.058 * wide, .056 * wide), lambda p: V(tint(p) if callable(tint) else tint) * 1.25, boot, n=9, bevel=0, tone=(.7, 1.1))

def arm_cloth(q, rows, tint, weight=sleeve, n=12, folds=.05, **kw):
    """A sleeve along the arm: (place, radius, how far it hangs); place 0 shoulder, 1 elbow, 2 wrist."""
    a, b, c = m_(SHO, q), m_(ELB, q), m_(WRI, q)
    d0, d1 = (b - a).normalized(), (c - b).normalized()
    loops = []
    for i, (t, r, sag) in enumerate(rows):
        p = a.lerp(b, t) if t < 1 else b.lerp(c, t - 1)
        d = d0.lerp(d1, clamp((t - .75) * 2)).normalized()
        u = d.cross(Y).normalized()
        w = d.cross(u)
        loops.append([p + Z * -sag + (u * cos(e) + w * sin(e)) * r * (1 + folds * (sin(3 * e + i * 1.7 + q) + .7 * sin(5 * e - i * 1.1))) for e in steps(0, 2 * pi, n)[:-1]])
    return rings(loops, tint, weight, **{"bevel": 0, "tone": (.70, 1.10), "jitter": .03, **kw})
def trousers(q, tint, wide=1., n=12, low=.165):
    rows = []
    for z, cx, cy, rx, ry in ((.955, .048, .0, .062, .080), (.88, .072, .0, .066, .088), (.76, .086, .004, .070, .084), (.60, .094, .012, .066, .075), (.46, .098, .018, .062, .067), (.32, .101, .0, .058, .062), (.21, .104, -.016, .061, .065), (.165, .105, -.020, .052, .056)):
        if z >= low:
            rows.append([V((q * (cx + sin(a) * rx * wide * f), cy + cos(a) * ry * wide * f, z)) for a, f in [(2 * pi * k / n, 1 + .05 * sin(3 * k + z * 30)) for k in range(n)]])
    rings(rows, tint, trouser, bevel=0, tone=(.66, 1.10), jitter=.03)
def crease(at, pts, wide, tint, weight, out=.0015):
    """A fold drawn in: a dark wedge on a surface. at(a, b, out) gives point and normal; pts are places on it; it runs out at both ends."""
    path = spline([V((a, z, 0)) for a, z in pts], 2)
    k = len(path) - 1
    strip([at(p.x, p.y, out) for p in path], [wide * max(.04, sin(pi * (i / k) ** .7)) for i in range(k + 1)], tint, weight)
def roll(rows, tint, weight, n=20, dip=.05, open_=0., fold=.005, waves=7, **kw):
    """Cloth laid round the neck: rows of (half width, half depth, middle forward, height) from inside over the top and down. dip: lower in front."""
    loops = []
    for i, (rx, ry, cy, z) in enumerate(rows):
        row = []
        for a in steps(-180, 180, n)[:-1]:
            r, k = radians(a), i / (len(rows) - 1)
            f = 1 + fold / rx * (sin(r * waves + i * .9) + .6 * sin(r * (waves + 4) - i))
            front = clamp(1 - abs(a) / 70)
            row.append(V((sin(r) * rx * f, cy + cos(r) * ry * f, z - dip * front ** 1.5 * (1.25 - .95 * k))))
        loops.append(row)
    return rings(loops, tint, weight, caps=(False, False), **{"bevel": 0, "tone": (.68, 1.12), "jitter": .025, **kw})
def drifting(way, *shreds, spread=.08):
    """Shreds that come off the clothes: (where, length, width, which way its flat side looks). Each goes with the nearest of the three bones."""
    way = V(way).normalized()
    for i, (p, long, wide, out) in enumerate(shreds):
        p, out = V(p), V(out).normalized()
        d = (way + V((spread * clamp(p.x / .12, -1, 1) + .10 * sin(i * 2.3), .12 * sin(i * 3.1), .16 * sin(i * 1.7)))).normalized()
        name = min(SHREDS, key=lambda n: abs(SHREDS[n][0].z - (p + d * long * .5).z))
        flame([p, p + d * long * .33 + out * long * .07, p + d * long * .68 - out * long * .04, p + d * long + out * long * .05], wide, only(name), out, i)

def bow(c, right, up, out, size, tint, back, weight, tails_=(), sweep=0.):
    """A tied ribbon: two loops, a knot, and tails given as (points, width, weight, its other side showing). right, up, out: how it sits."""
    c, right, up, out = V(c), V(right).normalized(), V(up).normalized(), V(out).normalized()
    for q in (1, -1):
        rows = []
        for t, w, h, o in ((0, .16, .0, .010), (.35, .40, .05, .030), (.75, .56, .10, .034), (1.0, .50, .06, .012), (.80, .44, .02, -.016), (.40, .28, .0, -.018), (.05, .12, .0, -.004)):
            mid = c + right * q * size * t + up * size * h + out * size * (o * 8 + sweep * t)
            rows.append([(mid + up * size * w * v + right * q * size * .10 * (1 - abs(v)) * t, out if o > 0 else -out) for v in (-.55, 0, .55)])
        sheet(rows, tint, weight, .004, False, tone=(.70, 1.12))
    hull([c + right * x * size * .13 + up * y * size * .15 + out * z_ * size * .14 for x in (-1, 1) for y in (-1, 1) for z_ in (-.5, 1.2)], tint, weight, bevel=size * .03, tone=(.75, 1.12))
    for pts, w, tail_weight, other in tails_:
        tatter(spline([c + right * x * size + up * y * size + out * z_ * size for x, y, z_ in pts], 2), w * size, back if other else tint, tail_weight, right, ragged=size * .16)

# ---- out they go ---------------------------------------------------------------------------------------------------------------------------
_cost = {"n": 0}
def count(what=""):
    now = sum(len(p.vertices) - 2 for o in BODY + LIGHT for p in o.data.polygons)
    print("COST", what, now - _cost["n"], "of", now)
    _cost["n"] = now
def export(path, rig, objects, bake):
    # From the rest pose: a file without a mesh has no other place that says how the bones lie.
    if rig.animation_data:
        rig.animation_data.action = None
    rest(rig)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_ALL",
                             add_leaf_bones=False, bake_anim=bake, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0., mesh_smooth_type="FACE", colors_type="LINEAR",
                             use_armature_deform_only=False, primary_bone_axis="Y", secondary_bone_axis="X")

def finish_person(folder, name, prefix, rig):
    """<name>.fbx with two meshes (<name>_Body and <name>_Light), .materials.json and .blend. The clips go out by themselves: export_clips."""
    made, draft = {}, "draft" in sys.argv
    for key, objects in ((name + "_Body", BODY), (name + "_Light", LIGHT)):
        o = made[key] = joined(objects, key)
        if any(abs(sum(g.weight for g in v.groups) - 1) > .02 or len(v.groups) > 4 for v in o.data.vertices):
            bpy.ops.object.select_all(action="DESELECT")
            o.select_set(True)
            bpy.context.view_layer.objects.active = o
            bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
            bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
        o.parent = rig
        o.modifiers.new("Armature", "ARMATURE").object = rig
    if not draft:
        export(folder / f"{name}.fbx", rig, [rig] + list(made.values()), False)
        (folder / f"{name}.materials.json").write_text(json.dumps({
            prefix + "_painted": dict(kind="toon", color="#ffffff", shade=True, shadow=.6),
            prefix + "_glow": dict(kind="glow", color="#e9dcff", strength=2.0, alpha=1.0)}, indent=2) + "\n", encoding="utf-8")
    tris = {k: sum(len(p.vertices) - 2 for p in o.data.polygons) for k, o in made.items()}
    print("MODEL", name, "tris", sum(tris.values()), tris, "bones", len(rig.data.bones), "height", round(max(v.co.z for v in made[name + "_Body"].data.vertices), 3))
    if not draft:
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=str(folder / f"{name}.blend"), compress=True)
    return made

class Look(Preview):
    """toonkit's preview, but light has no ink line round it, on the valley's lilac; and the game's own camera."""
    def __init__(self, rig, made, size=(560, 900), line=.0042):
        body, light = made.values()
        super().__init__(rig, (body,), size, line)
        bpy.context.scene.world.node_tree.nodes["Background"].inputs[0].default_value = (*lin("b7a3d8"), 1)
        tk._m["glow"].node_tree.nodes["Emission"].inputs[0].default_value = (*(lin("e9dcff") * 1.25), 1)
        self.made = made
    def size(self, w, h):
        bpy.context.scene.render.resolution_x, bpy.context.scene.render.resolution_y = w, h
    def game(self, name, yaw=0., fov=40., back=18., up=11., down=29.):
        a = radians(yaw)
        side = V((sin(a), cos(a), 0))
        self.cam.data.type = "PERSP"
        self.cam.data.sensor_fit, self.cam.data.angle = "VERTICAL", radians(fov)
        self.cam.location = side * back + V((0, 0, up))
        d = (-side * cos(radians(down)) - V((0, 0, sin(radians(down)))))
        self.cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
        s = V((sin(a + .7), cos(a + .7), .9)).normalized()
        self.sun.rotation_euler = (-s).to_track_quat("-Z", "Y").to_euler()
        bpy.context.scene.render.filepath = str(PREVIEW / f"{name}.png")
        bpy.ops.render.render(write_still=True)
        self.cam.data.type = "ORTHO"
