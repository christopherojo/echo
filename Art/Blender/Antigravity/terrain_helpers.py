"""Shared sculpted-terrain helpers for Antigravity's AwakeningLand and WarFrontLand (D51).

Built directly on Art/Blender/Claude/landkit.py and scenekit.py (read-only). Coordinates are Unity's
(x east, y up, z north, metres), vertex colour attribute is "Shade", exported via scenekit.export().
"""
import math
import random
import sys
from pathlib import Path

import numpy as np
from mathutils import Vector as V, Matrix, noise
from math import sin, cos, pi, radians, degrees

CLAUDE_DIR = Path(__file__).resolve().parent.parent / "Claude"
if str(CLAUDE_DIR) not in sys.path:
    sys.path.insert(0, str(CLAUDE_DIR))

import landkit
from scenekit import (
    Module, material, lin, hull, stone, box, tube, lump, wall,
    flower, leaf, tuft, frame, export, digest, clip, area, inset,
    SUN, WHITE, PINK, BARK, ROCK, CREAM, GRASS, TIMBER, IVY, BLOOM, FOAM,
)

clamp = lambda v, a=0.0, b=1.0: max(a, min(b, v))
smooth_s = lambda a, b, x: (lambda t: t * t * (3.0 - 2.0 * t))(clamp((x - a) / (b - a)))


def dist_rect_np(x, z, r):
    """Positive distance outside rect (x0, x1, z0, z1); 0 inside."""
    return np.maximum(0.0, -landkit.in_rect(x, z, r))


def signed_rect_np(x, z, r):
    """Signed distance: positive inside rect (x0, x1, z0, z1), negative outside."""
    return landkit.in_rect(x, z, r)


def signed_seg_np(x, z, x0, z0, x1, z1, half_w):
    """Signed distance: positive inside capsule segment of half-width half_w."""
    dx, dz = x1 - x0, z1 - z0
    t = np.clip(((x - x0) * dx + (z - z0) * dz) / (dx * dx + dz * dz + 1e-9), 0.0, 1.0)
    return half_w - np.hypot(x - (x0 + t * dx), z - (z0 + t * dz))


def signed_circle_np(x, z, cx, cz, radius):
    """Signed distance: positive inside circle."""
    return radius - np.hypot(x - cx, z - cz)


def in_polygon_np(x, z, poly):
    """Signed distance: positive inside polygon, negative outside."""
    best = np.full_like(x, 1e9, dtype=float)
    inside = np.zeros(x.shape, dtype=bool)
    for (ax, az), (bx, bz) in zip(poly, poly[1:] + poly[:1]):
        dx, dz = bx - ax, bz - az
        t = np.clip(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz + 1e-9), 0.0, 1.0)
        best = np.minimum(best, np.hypot(x - ax - t * dx, z - az - t * dz))
        crosses = (az > z) != (bz > z)
        with np.errstate(divide="ignore", invalid="ignore"):
            inside ^= crosses & (x < dx * (z - az) / (dz + 1e-12) + ax)
    return np.where(inside, best, -best)


def sightline_cap(x, z, inside, walk_y, clearance=0.55, slope=0.49, side_pad=1.1):
    """Max allowable ground height at each grid point so nothing south of a player hides them from the 29° camera."""
    cap = np.full_like(x, 1e9, dtype=float)
    dz = z[1, 0] - z[0, 0]
    limit = np.where(inside > 0.0, walk_y + clearance, 1e9)
    for k in range(len(z) - 2, -1, -1):
        cap[k] = np.minimum(cap[k + 1], limit[k + 1]) + slope * dz
    pad = max(1, round(side_pad / (x[0, 1] - x[0, 0])))
    out = cap.copy()
    for s in range(1, pad + 1):
        out[:, s:] = np.minimum(out[:, s:], cap[:, :-s])
        out[:, :-s] = np.minimum(out[:, :-s], cap[:, s:])
    return out


def terrace_beds(h, x, z, step_h, seed, mix_amt):
    """Organic stratified rock ledges across slopes."""
    q = h / step_h + 0.42 * landkit.rough(x, z, 7.5, seed, 2)
    frac = q - np.floor(q)
    step = (np.floor(q) + landkit.smooth(0.32, 0.92, frac) - (q - h / step_h)) * step_h
    return h + (step - h) * mix_amt


def ribbon_water(module, line, wide, foamy_fn, speed_fn):
    """Animated Echo/Water mesh strip: UV=(across_m, along_m), vertex R=foam, G=speed."""
    points, uvs, colors, faces = [], [], [], []
    for at, side, length in line:
        for k in range(wide + 1):
            u = k / wide * 2.0 - 1.0
            p = at + side * u
            points.append(p)
            uvs.append((u * side.length, length))
            colors.append(V((clamp(foamy_fn(p, u, length)), clamp(speed_fn(p)), 0.0)))
    for s in range(len(line) - 1):
        for k in range(wide):
            a = s * (wide + 1) + k
            faces.append([a, a + 1, a + wide + 2, a + wide + 1])
    module.add(points, faces, [[colors[k] for k in f] for f in faces], uvs)


def embedded_flagstones(module, poly, tints, height_fn, keep_fn, size=(0.6, 1.8), askew=11,
                        lift=0.022, sink=-0.10, gap_range=(0.022, 0.048), moss_fn=None, bevel=0.018):
    """Irregular BSP flagstones seated flush onto height_fn(x, z) with crisp bevelled edges and moss."""
    def cut_poly(p_list, across):
        if area(p_list) < random.uniform(*size):
            return [p_list]
        turn = radians(random.uniform(-askew, askew)) + (pi * 0.5 if across else 0.0)
        n = (cos(turn), sin(turn))
        reach = [p[0] * n[0] + p[1] * n[1] for p in p_list]
        d = min(reach) + (max(reach) - min(reach)) * random.uniform(0.36, 0.64)
        out = []
        for half in (clip(p_list, n, d), clip(p_list, (-n[0], -n[1]), -d)):
            if len(half) >= 3 and area(half) > 0.04:
                w = max(p[0] for p in half) - min(p[0] for p in half)
                dp = max(p[1] for p in half) - min(p[1] for p in half)
                out += cut_poly(half, across=(dp * 1.3 > w))
        return out

    if area(poly) < 0:
        poly = poly[::-1]
    placed = 0
    for piece in cut_poly(poly, False):
        cx = sum(p[0] for p in piece) / len(piece)
        cz = sum(p[1] for p in piece) / len(piece)
        if not keep_fn(cx, cz):
            continue
        loop = inset(piece, random.uniform(*gap_range))
        if len(loop) < 3 or area(loop) < 0.045:
            continue
        top_loop = inset(loop, 0.042)
        if len(top_loop) != len(loop):
            mx = sum(p[0] for p in loop) / len(loop)
            mz = sum(p[1] for p in loop) / len(loop)
            top_loop = [(p[0] + (mx - p[0]) * 0.16, p[1] + (mz - p[1]) * 0.16) for p in loop]
        n = len(loop)
        stone_lift = lift + random.uniform(-0.008, 0.008)
        stone_var = random.uniform(0.80, 1.08)
        base_tint = random.choice(tints) * stone_var
        moss_amt = moss_fn(cx, cz) if moss_fn else 0.14
        pts = (
            [V((p[0], height_fn(p[0], p[1]) + stone_lift, p[1])) for p in top_loop]
            + [V((p[0], height_fn(p[0], p[1]) + stone_lift - 0.032, p[1])) for p in loop]
            + [V((p[0], height_fn(p[0], p[1]) + sink, p[1])) for p in loop]
        )
        c_mid = V((cx, height_fn(cx, cz) + stone_lift, cz))
        mid_idx = len(pts)
        pts.append(c_mid)
        faces, colors = [], []

        def shade(pt, dirt):
            grime = noise.noise(V((pt.x * 0.52, 2.5, pt.z * 0.52))) * 0.16
            c = base_tint * (1.0 + grime) * (1.0 - dirt)
            m = clamp(moss_amt + noise.noise(V((pt.x * 0.9, 7.1, pt.z * 0.9))) * 0.52)
            return c.lerp(lin("5c7032"), m * 0.48)

        for i in range(n):
            j = (i + 1) % n
            faces.append([mid_idx, j, i])
            colors.append([shade(c_mid, -0.04), shade(pts[j], 0.09), shade(pts[i], 0.09)])
            faces.append([i, j, n + j, n + i])
            colors.append([shade(pts[i], -0.08), shade(pts[j], -0.08), shade(pts[n + j], 0.42), shade(pts[n + i], 0.42)])
            faces.append([n + i, n + j, 2 * n + j, 2 * n + i])
            colors.append([shade(pts[n + i], 0.56)] * 2 + [shade(pts[n + i], 0.72)] * 2)
        module.add(pts, faces, colors)
        placed += 1
    return placed


def stepping_stone(module, x, z, r, height_fn, tints, moss=0.22):
    """Single natural polygon flat stone embedded into earth."""
    n = random.randint(5, 7)
    spin = random.uniform(0, 2 * pi)
    rim = [(cos(spin + 2 * pi * k / n) * r * random.uniform(0.76, 1.14),
            sin(spin + 2 * pi * k / n) * r * random.uniform(0.72, 1.04)) for k in range(n)]
    pts = [V((x + dx * s, height_fn(x + dx * s, z + dz * s) + h, z + dz * s))
           for s, h in ((1.0, -0.10), (0.86, 0.026 + random.uniform(-0.007, 0.01))) for dx, dz in rim]
    hull(module, pts, random.choice(tints) * random.uniform(0.86, 1.05), bevel=0.014, ao=0.12, moss=moss)


def fern(module, at, size, tints, fronds=8):
    """Arching fern fronds matching Greenwood's woodkit silhouette."""
    at = V(at)
    spin, tint = random.uniform(0, 2 * pi), random.choice(tints)
    for f in range(fronds):
        a = spin + 2 * pi * f / fronds + random.uniform(-0.24, 0.24)
        d, side = V((cos(a), 0, sin(a))), V((-sin(a), 0, cos(a)))
        long_ = size * random.uniform(0.8, 1.15)
        up = random.uniform(0.55, 0.85)
        spine = lambda t: at + d * (long_ * t) + V((0, long_ * up * (1.68 * t - 1.32 * t * t), 0))
        points, faces, colors, n = [], [], [], 6
        c = tint * random.uniform(0.9, 1.12)
        for k in range(n):
            t0, t1 = 0.1 + 0.86 * k / n, 0.1 + 0.86 * (k + 0.65) / n
            w = long_ * 0.27 * sin(pi * (0.16 + 0.8 * (k + 0.5) / n)) ** 0.8
            for s in (-1, 1):
                b = len(points)
                points += [spine(t0), spine(t1), spine(min(1.0, t1 + 0.1)) + side * (s * w) - V((0, w * 0.26, 0))]
                shade = c * (0.74 + 0.42 * (k + 1) / n)
                faces.append([b, b + 1, b + 2])
                colors.append([shade * 0.82, shade * 0.82, shade * 1.12])
        module.add(points, faces, colors)


def bush(module, at, size, leaf_tints, inner_tint, blossom_tint=None, blossom_prob=0.22):
    """Chunky painterly shrub with layered leaf cards & optional blossoms."""
    at, tint = V(at), random.choice(leaf_tints)
    lump(module, at + V((0, size * 0.3, 0)), size * 0.66, inner_tint * 0.74, squash=0.72, n=8, bevel=0, ao=0.38, jitter=0.05)
    count = int(68 * size ** 1.15) + 14
    for _ in range(count):
        d = V((random.gauss(0, 1), abs(random.gauss(0.35, 0.7)), random.gauss(0, 1))).normalized()
        p = at + V((d.x, d.y * 0.78 + 0.15, d.z)) * size * random.uniform(0.74, 1.06)
        u = d.cross(V((0.3, 1, 0.2))).normalized()
        w = (u.cross(d) + d * 0.45).normalized()
        c = tint.lerp(leaf_tints[-1], max(0.0, d.y) * 0.68) * (0.72 + 0.40 * max(0.0, d.y) + random.uniform(-0.07, 0.07))
        leaf(module, p, u, w, size * random.uniform(0.13, 0.20) + 0.032, 0.56, c)
        if blossom_tint and random.random() < blossom_prob and d.y > 0.12:
            flower(module, p + d * 0.045, random.uniform(0.055, 0.095), up=(d + V((0, 0.4, -0.5))).normalized(), tint=random.choice(blossom_tint), both=True)


def blossom_tree(module_trunk, module_leaves, at, scale, yaw_deg, bark_tints, blossom_tints, leaf_tints):
    """Painterly gnarled pear-blossom tree (zero spheres/capsules — real curved branches + shingle petal clusters)."""
    put = frame(at, yaw_deg)
    tips = []

    def limb(pts, r0, r1, n=6):
        for i in range(len(pts) - 1):
            ra = r0 + (r1 - r0) * i / (len(pts) - 1)
            rb = r0 + (r1 - r0) * (i + 1) / (len(pts) - 1)
            p0, p1 = V(pts[i]), V(pts[i + 1])
            d = (p1 - p0).normalized()
            tube(module_trunk, put(p0 - d * ra * 0.25), put(p1 + d * rb * 0.18), ra * scale, rb * scale, random.choice(bark_tints), n=n, bevel=0.0, ao=0.14, jitter=0.08)

    def grow(p0, d, length, r, depth):
        pts = [V(p0)]
        for _ in range(3):
            d = (d + V((random.uniform(-0.32, 0.32), random.uniform(-0.08, 0.22), random.uniform(-0.32, 0.32)))).normalized()
            pts.append(pts[-1] + d * (length / 3.0))
        limb(pts, r, r * 0.62, n=5 if depth == 0 else 6)
        if depth == 0:
            tips.append(pts[-1])
            tips.append(pts[-2])
            return
        if depth == 1:
            tips.append(pts[-1])
        for k in range(3 if depth > 1 else 2):
            a = random.uniform(0, 2 * pi)
            out = (d + V((cos(a), random.uniform(-0.05, 0.35), sin(a))) * 0.85).normalized()
            grow(pts[-1] if k else pts[-2], out, length * random.uniform(0.62, 0.8), r * 0.58, depth - 1)

    trunk = [(0, -0.4, 0), (0.14, 0.8, 0.12), (-0.08, 1.9, 0.4), (0.12, 2.8, 0.65)]
    limb(trunk, 0.42, 0.24, n=8)
    for k in range(5):
        a = 2 * pi * k / 5 + random.uniform(-0.2, 0.2)
        tube(module_trunk, put((cos(a) * 0.22 * scale, 0.5 * scale, sin(a) * 0.22 * scale)),
             put((cos(a) * 0.9 * scale, -0.35 * scale, sin(a) * 0.9 * scale)), 0.19 * scale, 0.06 * scale, random.choice(bark_tints), n=6, bevel=0, ao=0.1)
    for a, up in ((0.2, 0.58), (1.7, 0.72), (3.1, 0.56), (4.7, 0.82)):
        grow(trunk[-1], V((cos(a), up, sin(a))).normalized(), 1.85, 0.19, 2)

    clusters = []
    for t in tips:
        if all((t - c).length > 0.68 for c in clusters):
            clusters.append(t)
    for c in clusters:
        size = random.uniform(0.62, 0.96) * scale
        wc = put(c)
        base_b = random.choice(blossom_tints)
        lump(module_leaves, wc, size * 0.58, base_b * 0.82, squash=0.72, n=7, bevel=0, ao=0.34, jitter=0.05)
        for _ in range(int(26 * (size / (0.7 * scale)))):
            d = V((random.gauss(0, 1), random.gauss(0.28, 0.78), random.gauss(0, 1))).normalized()
            p = wc + V((d.x, d.y * 0.76, d.z)) * size * random.uniform(0.75, 1.1)
            u = d.cross(V((0.2, 1, 0.1))).normalized()
            w = (u.cross(d) + d * 0.4).normalized()
            tint = base_b if random.random() < 0.78 else random.choice(leaf_tints)
            leaf(module_leaves, p, u, w, random.uniform(0.18, 0.30) * scale, 0.68, tint * (0.8 + 0.34 * max(0.0, d.y) + random.uniform(-0.06, 0.06)))


def root_tendril(module, pts, r0, r1, tint, vein_tint=None, n=8, moss=0.45):
    """Organic gnarled root creeping over earth or cliff faces, optionally with faint violet tangle seam."""
    p = [V(q) for q in pts]
    if len(p) < 2:
        return
    last = len(p) - 1
    verts, faces, colors = [], [], []
    for i, at in enumerate(p):
        d = (p[min(last, i + 1)] - p[max(0, i - 1)]).normalized()
        ref = V((0, 1, 0)) if abs(d.y) < 0.9 else V((1, 0, 0))
        side = d.cross(ref).normalized()
        up = side.cross(d).normalized()
        if up.y < 0:
            up = -up
        r = r0 + (r1 - r0) * (i / last) ** 0.75
        r *= 1.0 + 0.16 * noise.noise(at * 0.9 + V((2, 4, 6)))
        for k in range(n):
            a = 2 * pi * k / n
            q = r * (1.0 + 0.12 * sin(3 * a + i * 0.7))
            verts.append(at + side * (cos(a) * q) + up * (sin(a) * q * 0.78))
    for i in range(last):
        for k in range(n):
            a, b = i * n + k, i * n + (k + 1) % n
            def col_at(v):
                top = sin(2 * pi * (v % n) / n)
                c = tint * (0.78 + 0.24 * max(0.0, top))
                if vein_tint is not None and abs(top - 0.15) < 0.22 and noise.noise(verts[v] * 1.4) > 0.18:
                    return vein_tint
                return c.lerp(lin("6d7d3d"), clamp(moss * top + 0.3 * noise.noise(verts[v] * 1.1)) * 0.7)
            faces.append([a, a + n, b + n, b])
            colors.append([col_at(v) for v in (a, a + n, b + n, b)])
    faces.append([last * n + k for k in range(n)])
    colors.append(tint * 0.72)
    turn = (verts[n] - verts[0]).cross(verts[1] - verts[0]).dot(verts[0] - p[0])
    module.add(verts, [f[::-1] for f in faces] if turn < 0 else faces, colors)


def boulder_cluster(module, x, z, r, height_fn, tints, moss_tints=None, sunk=0.42, tall=0.78, moss=0.62):
    """Multi-stone mossy boulder cluster deeply sunk into sculpted slope (no floating moss pads)."""
    y = height_fn(x, z)
    count = 3 if r > 0.85 else 2 if r > 0.52 else 1
    for k in range(count):
        a = random.uniform(0, 2 * pi)
        s = r * (1.0 if k == 0 else random.uniform(0.45, 0.68))
        off = 0.0 if k == 0 else r * 0.72
        bx, bz = x + cos(a) * off, z + sin(a) * off
        by = (y if k == 0 else height_fn(bx, bz)) + s * tall * (0.45 - sunk)
        lump(module, (bx, by, bz), s, random.choice(tints), squash=tall, n=10 if s > 0.5 else 8,
             bevel=0.04 * min(1.0, s), ao=0.38, jitter=0.055, moss=moss)
        if moss_tints and s > 0.55 and random.random() < 0.52:
            lump(module, (bx + random.uniform(-0.10, 0.10) * s, by + s * tall * 0.36, bz + random.uniform(-0.10, 0.10) * s),
                 s * random.uniform(0.52, 0.66), random.choice(moss_tints), squash=0.28, n=8, bevel=0.02, ao=0.26, jitter=0.04)


def ruined_wall_run(module, a, b, height_fn, tall_fn, tints, deep=0.72, course=0.45, moss=0.32):
    """Crumbling low stone retaining wall sunk organically along height_fn(x, z)."""
    a2, b2 = (a[0], a[1]), (b[0], b[1])
    length = math.hypot(b2[0] - a2[0], b2[1] - a2[1])
    dx, dz = (b2[0] - a2[0]) / length, (b2[1] - a2[1]) / length
    yaw = degrees(math.atan2(dx, dz)) + 90.0
    s = 0.0
    while s < length - 0.15:
        w = min(random.uniform(0.65, 1.15), length - s)
        t = (s + w * 0.5) / length
        px, pz = a2[0] + dx * (s + w * 0.5), a2[1] + dz * (s + w * 0.5)
        base_y = height_fn(px, pz) - 0.28
        top_h = tall_fn(t) if callable(tall_fn) else tall_fn
        y_cur = 0.0
        level = 0
        while y_cur < top_h:
            h = min(course * random.uniform(0.88, 1.12), top_h - y_cur)
            if level > 0 and random.random() < 0.22 * (level / 2.5):
                break
            stone(module, (px, base_y + y_cur + h * 0.5, pz), (w * 0.96, h * 0.97, deep * random.uniform(0.9, 1.08)),
                  yaw + random.uniform(-3.0, 3.0), rough=0.055, chips=random.choice((1, 2, 3)),
                  tint=random.choice(tints), moss=moss if level == 0 else moss * 1.15, bevel=0.04)
            y_cur += h
            level += 1
        s += w


def grass_sheaf(module, x, z, y, size, wind, straw_tints, blades=9):
    """Windswept coastal grass sheaf leaning along wind vector."""
    base = V((x, y - 0.05, z))
    for _ in range(blades):
        a, r = random.uniform(0, 2 * pi), random.uniform(0, 0.32) * size
        root = base + V((cos(a) * r, 0, sin(a) * r))
        tall = size * random.uniform(0.7, 1.15)
        lean = random.uniform(0.55, 1.05)
        d = (wind + V((random.uniform(-0.24, 0.24), 0, random.uniform(-0.28, 0.28)))) * lean
        side = V((-d.z, 0, d.x)).normalized() * size * 0.028
        at = lambda t: root + V((0, tall * (t - 0.30 * t * t * lean), 0)) + d * tall * t * t * 0.8
        pts = [at(0) - side, at(0) + side, at(0.5) + side, at(0.5) - side, at(0.82) + side * 1.65, at(0.82) - side * 1.65, at(1.0)]
        tone = random.uniform(0.88, 1.1)
        shade = [straw_tints[0] * 0.78] * 2 + [straw_tints[1] * tone] * 2 + [straw_tints[2] * tone] * 3
        faces = [[0, 1, 2, 3], [3, 2, 4, 5], [5, 4, 6]]
        faces += [f[::-1] for f in faces]
        module.add(pts, faces, [[shade[k] for k in f] for f in faces])
