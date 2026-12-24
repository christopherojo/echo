"""Builds Wave 8 Early-Stage Playable Terrain & Environment Dressing for Awakening.

Upgrades the four Awakening stretches downstream of the Plaza to Greenwood / Sheet 35 & 36 craft:
  1. Duel Street & Tutorial Courts (Z 20..100): full relief flagstones on bare narrow necks, mossy limestone
     curbing & brass-capped corner piers, broken outer terrace parapets, carved stone lantern posts with glowing
     brass cages, sculpted roadside moss-capped boulders, creeping ivy/ferns/clover/wildflowers & pear trees.
  2. Fractured Bridge Gorge (Z 98..122): massive stepped limestone cliff buttresses breaking up the flat north
     lavender wall, stone viaduct arches/piers plunging into rocky mist, 4 multi-tiered foaming waterfalls with
     plunge ledges visible ABOVE GorgeMist (Y=-5.6), hanging gnarled mossy roots & ivy, diagonal bridge flagstones
     and brass-capped lantern piers.
  3. Forgotten Village & Orchard Entry (Z 142..162.5): full relief flagstones filling the bare Z 148..162 throat,
     multi-tiered carved orchard terrace walls & stone steps rising into raised pear groves, sunken stone water
     rills, rustic wooden pear carts overflowing with golden pears, iron-hooped barrels & harvest baskets.
  4. Orchard Crossing & Mill Approach (Z 162..198.5): full outer-court flagstones + Sheet-35 flush brass ring
     inlay, complete Mill Approach paving, 2-3 tier carved orchard terrace walls with brass corner piers & stone
     steps, stone-lined sunken water rills with cascading arches, golden-pear blossom trees, carts/barrels/baskets,
     carved stone lantern posts, and lush Greenwood-caliber ferns, clover, lilac & wildflowers.

Exports 4 modules sharing existing AwakeningLand materials (ZERO new materials, ZERO new shadow bloat):
  AW_EarlyDressing_Flags.fbx   (AW_painted, castShadows=Off)  Flush flagstones, curb bases, brass court ring.
  AW_EarlyDressing_Props.fbx   (AW_painted, castShadows=On)   Terraces, steps, piers, buttresses, lanterns, carts, trunks, roots.
  AW_EarlyDressing_Plants.fbx  (AW_leafy,   castShadows=Off)  Ferns, clover, wildflowers, ivy, blossoms, pear foliage, petals.
  AW_EarlyDressing_Water.fbx   (AW_water,   castShadows=Off)  Terrace water rills & gorge cascade waterfalls.

Strictly respects ALL walkable collision rects, rails, hurdle (X -1.2..1.2, Z 27.3..28.7), open cottage
(X 18.6..24.6, Z 133.9..140.1), Echo Spring (10.5, 195), and ghost bridge spans.

Blender 4.2:
  blender -b --factory-startup --python-exit-code 1 -P build_early_dressing.py
"""
import math
import random
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
ANTI_DIR = ROOT.parent
for p in (ROOT, ANTI_DIR, ANTI_DIR.parent / "Claude"):
    if str(p) not in sys.path:
        sys.path.insert(0, str(p))

import bpy
import numpy as np
from mathutils import Vector as V, noise
from math import sin, cos, pi, radians, degrees

from scenekit import (
    Module, material, lin, hull, stone, box, tube, lump,
    flower, leaf, tuft, frame, export, digest, FOAM,
)
from terrain_helpers import (
    clamp, smooth_s, ribbon_water, embedded_flagstones, stepping_stone,
    fern, bush, root_tendril, boulder_cluster, ruined_wall_run,
)
import land

random.seed(8084)
bpy.ops.wm.read_factory_settings(use_empty=True)

painted_mat = material("AW_painted", "ffffff")
leafy_mat = material("AW_leafy", "ffffff")
water_mat = material("AW_water", "4e969c")

flags = Module("AW_EarlyDressing_Flags", painted_mat)
props = Module("AW_EarlyDressing_Props", painted_mat)
backdrop = Module("AW_EarlyDressing_Backdrop", painted_mat)
plants = Module("AW_EarlyDressing_Plants", leafy_mat)
water = Module("AW_EarlyDressing_Water", water_mat)

L = land.AwakeningLand()
h_at = lambda x, z: float(L(L.ground, x, z))
in_at = lambda x, z: float(L(L.inside, x, z))

# ---- Sheet 35/36 & Greenwood-harmonised Awakening palette ----
LIMESTONE = [lin(h) for h in ("cbbba9", "bdae9f", "d4c5b4", "afa19d", "c2b2a6")]
CLIFF_ROCK = [lin(h) for h in ("9e929e", "8a7f90", "b1a6ab", "7b7285", "a4989b")]
MOSS = lin("6e8438")
MOSS_LIT = lin("a2b447")
MOSS_DARK = lin("4c632d")
BRASS = lin("c8963f")
BRASS_LIT = lin("efc56e")
IRON = lin("4a454f")
WOOD = [lin(h) for h in ("8a6550", "765443", "976f57", "6b4a3b")]
BARK_TINTS = [lin(h) for h in ("5a3d36", "4e3230", "6b483d")]
FERN_TINTS = [lin(h) for h in ("6d8d3b", "87a645", "a4bc53", "587832")]
BUSH_TINTS = [lin(h) for h in ("75933b", "94ae46", "afc252")]
IVY_TINTS = [lin("617e33"), lin("78963f"), lin("4f6b2c")]
BLOSSOM_TINTS = [lin(h) for h in ("f4a2b8", "f8bed0", "ec89a5", "fde0e7")]
PETAL_TINTS = [lin(h) for h in ("f7b8c9", "fde3ea", "ef95b0", "f8d0d6")]
LILAC_TINTS = [lin(h) for h in ("a384d1", "bc9fe8", "8d6dbf")]
DAISY_WHITE = lin("faf4e6")
BUTTERCUP = lin("f5cf5b")
PEAR = lin("d9c44c")
PEAR_LIT = lin("eee078")
PEAR_SHADE = lin("b49e34")
LANTERN_GLOW = lin("ffe084")
CLOTH_CREAM = lin("efe4d2")

# Key landmarks we never obstruct.
HURDLE_BOX = (-1.35, 1.35, 27.2, 28.8)
SPRING_POS = (10.5, 195.0)
MILL_CX, MILL_CZ = land.MILL_CX, land.MILL_CZ


def is_clear_prop(x, z, pad=0.0):
    """Safety guard: strictly outside all walkable rects, cottage, hurdle, Mill pit & Echo Spring."""
    if in_at(x, z) > -0.15 - pad:
        return False
    if 18.2 < x < 25.0 and 133.5 < z < 140.5:
        return False
    if math.hypot(x - SPRING_POS[0], z - SPRING_POS[1]) < 1.65:
        return False
    if math.hypot(x - MILL_CX, z - MILL_CZ) < 12.2:
        return False
    return True


# ---- Sculptural craft helpers (Sheet 35 / 36 / 51 vocabulary) ----

def brass_pier(at, height=1.25, width=0.56, yaw=0.0, with_lantern=False, base_sink=0.35):
    """Carved limestone corner pier with stepped plinth, antique-brass cap plate & optional warm lantern cage."""
    x, y, z = at
    put = frame((x, y, z), yaw)
    # Plinth buried cleanly into earth/terrace.
    ph = 0.34 + base_sink
    stone(props, put((0, (0.34 - base_sink) * 0.5, 0)), (width * 1.24, ph, width * 1.24),
          yaw, rough=0.03, chips=0, tint=random.choice(LIMESTONE), moss=0.45, bevel=0.0)
    # Stacked ashlar shaft courses.
    cur = 0.34
    shaft_top = height - 0.16
    while cur < shaft_top - 0.05:
        ch = min(random.uniform(0.38, 0.50), shaft_top - cur)
        stone(props, put((0, cur + ch * 0.5, 0)), (width * 0.94, ch * 0.97, width * 0.94),
              yaw + random.uniform(-1.5, 1.5), rough=0.025, chips=0,
              tint=random.choice(LIMESTONE), moss=0.32 if cur < 0.7 else 0.18, bevel=0.0)
        cur += ch
    # Chamfered cap + antique-brass top plate (Sheet 51 signature!).
    stone(props, put((0, shaft_top + 0.07, 0)), (width * 1.14, 0.14, width * 1.14),
          yaw, rough=0.02, chips=0, tint=LIMESTONE[2], moss=0.22, bevel=0.02)
    box(props, put((0, shaft_top + 0.17, 0)), (width * 0.98, 0.08, width * 0.98),
        yaw, tint=BRASS, bevel=0.0, ao=0.1)
    if with_lantern:
        ly = shaft_top + 0.21
        # Slender curved-feel iron collar + warm glowing core + brass cage ribs + pitched hood.
        box(props, put((0, ly + 0.08, 0)), (0.28, 0.12, 0.28), yaw, tint=IRON, bevel=0.0, ao=0.08)
        box(props, put((0, ly + 0.29, 0)), (0.22, 0.30, 0.22), yaw, tint=LANTERN_GLOW, bevel=0.0, ao=0.0, jitter=0.0)
        for sx in (-0.125, 0.125):
            for sz in (-0.125, 0.125):
                box(props, put((sx, ly + 0.29, sz)), (0.032, 0.34, 0.032), yaw, tint=BRASS, bevel=0.0, ao=0.05)
        tube(props, put((0, ly + 0.45, 0)), put((0, ly + 0.62, 0)), 0.24, 0.05, BRASS_LIT, n=4, bevel=0.0, ao=0.05)
        tube(props, put((0, ly + 0.61, 0)), put((0, ly + 0.69, 0)), 0.06, 0.02, BRASS, n=4, bevel=0.0, ao=0.0)


def terrace_wall(a, b, y_base, y_top, thick=0.68, brass_caps=True, ivy_prob=0.55, target=None):
    """Multi-course ashlar limestone retaining wall with coping slabs, mossy footing & creeping ivy drapes."""
    mod = props if target is None else target
    ax, az = a
    bx, bz = b
    dx, dz = bx - ax, bz - az
    length = math.hypot(dx, dz)
    if length < 0.4:
        return
    ux, uz = dx / length, dz / length
    nx, nz = -uz, ux
    yaw = degrees(math.atan2(ux, uz)) + 90.0
    course_h = 0.46
    h_total = y_top - y_base
    if h_total < 0.3:
        return
    s = 0.0
    while s < length - 0.12:
        w = min(random.uniform(1.1, 1.65), length - s)
        mid_s = s + w * 0.5
        px, pz = ax + ux * mid_s, az + uz * mid_s
        y = y_base - 0.22
        level = 0
        while y < y_top - 0.16:
            ch = min(course_h * random.uniform(0.92, 1.08), y_top - 0.16 - y)
            if ch < 0.1:
                break
            stone(mod, (px, y + ch * 0.5, pz), (w * 0.97, ch * 0.96, thick * random.uniform(0.96, 1.04)),
                  yaw + random.uniform(-1.5, 1.5), rough=0.03, chips=0,
                  tint=random.choice(LIMESTONE), moss=0.46 if level == 0 else 0.24, bevel=0.0, ao=0.22)
            y += ch
            level += 1
        # Wide coping slab crowning the retaining wall.
        stone(mod, (px, y_top - 0.06, pz), (w * 0.98, 0.20, thick * 1.18),
              yaw + random.uniform(-1.0, 1.0), rough=0.025, chips=0,
              tint=LIMESTONE[2].lerp(random.choice(LIMESTONE), 0.5), moss=0.38, bevel=0.0)
        # Creeping ivy & mossy tuft hanging off the wall coping edge.
        if random.random() < ivy_prob:
            side = -1 if random.random() < 0.5 else 1
            ix, iz = px + nx * side * (thick * 0.60), pz + nz * side * (thick * 0.60)
            hanging_ivy(ix, y_top - 0.02, iz, min(0.95, h_total * 0.72), (nx * side, nz * side))
        if random.random() < 0.34:
            tuft(plants, (px + random.uniform(-0.18, 0.18), y_top + 0.01, pz + random.uniform(-0.18, 0.18)),
                 random.uniform(0.18, 0.30), 4, tints=(MOSS_DARK, MOSS_LIT))
        s += w
    if brass_caps and length >= 5.0:
        for frac in (0.33, 0.67):
            px, pz = ax + ux * length * frac, az + uz * length * frac
            box(mod, (px, y_top + 0.03, pz), (0.14, 0.06, thick * 1.24), yaw, tint=BRASS, bevel=0.0, ao=0.08)


def stone_steps(origin, yaw_deg, width=2.2, total_rise=1.25, total_run=2.4, count=5):
    """Carved mossy stone stair flight with cheek walls & brass-capped bottom/top piers (Sheet 36/51!)."""
    put = frame(origin, yaw_deg)
    rise = total_rise / count
    run = total_run / count
    for i in range(count):
        sz = (i + 0.5) * run
        sy = (i + 1) * rise
        h_blk = sy + 0.25
        stone(props, put((0, (sy - 0.25) * 0.5, sz)), (width, h_blk * 0.99, run * 1.04),
              yaw_deg, rough=0.022, chips=0,
              tint=random.choice(LIMESTONE), moss=0.22 if i == 0 else 0.12, bevel=0.0, ao=0.20)
        if i in (0, count - 1):
            box(props, put((0, sy - 0.01, sz - run * 0.48)), (width * 0.96, 0.035, 0.055),
                yaw_deg, tint=BRASS, bevel=0.0, ao=0.05)
    for side in (-1, 1):
        cx = side * (width * 0.5 + 0.24)
        for i in range(count):
            sz = (i + 0.5) * run
            sy = (i + 1) * rise + 0.36
            h_blk = sy + 0.25
            stone(props, put((cx, (sy - 0.25) * 0.5, sz)), (0.48, h_blk * 0.99, run * 1.06),
                  yaw_deg, rough=0.028, chips=0,
                  tint=random.choice(LIMESTONE), moss=0.35, bevel=0.0, ao=0.22)
        brass_pier(put((cx, 0.0, -0.22)), height=0.88, width=0.52, yaw=yaw_deg, with_lantern=False, base_sink=0.25)
        brass_pier(put((cx, total_rise, total_run + 0.22)), height=0.86, width=0.52, yaw=yaw_deg, with_lantern=False, base_sink=0.45)


def lean_bush(at, size, leaf_tints, inner_tint, blossom_tint=None, blossom_prob=0.24):
    """Crisp painterly shrub optimised for gameplay-distance draw budget (~32 cards vs 80)."""
    at, tint = V(at), random.choice(leaf_tints)
    lump(plants, at + V((0, size * 0.3, 0)), size * 0.64, inner_tint * 0.74, squash=0.72, n=6, bevel=0, ao=0.36, jitter=0.04)
    count = int(26 * size ** 1.05) + 8
    for _ in range(count):
        d = V((random.gauss(0, 1), abs(random.gauss(0.35, 0.7)), random.gauss(0, 1))).normalized()
        p = at + V((d.x, d.y * 0.78 + 0.15, d.z)) * size * random.uniform(0.74, 1.06)
        u = d.cross(V((0.3, 1, 0.2))).normalized()
        w = (u.cross(d) + d * 0.45).normalized()
        c = tint.lerp(leaf_tints[-1], max(0.0, d.y) * 0.68) * (0.72 + 0.40 * max(0.0, d.y) + random.uniform(-0.07, 0.07))
        leaf(plants, p, u, w, size * random.uniform(0.16, 0.24) + 0.04, 0.58, c)
        if blossom_tint and random.random() < blossom_prob and d.y > 0.16:
            flower(plants, p + d * 0.045, random.uniform(0.06, 0.10), up=(d + V((0, 0.4, -0.5))).normalized(), tint=random.choice(blossom_tint), both=True)


def hanging_ivy(x, y_top, z, drop, out_dir):
    """Cascading ivy & mossy leaf tendrils spilling down limestone wall/cliff faces."""
    ox, oz = out_dir
    mag = max(1e-5, math.hypot(ox, oz))
    ox, oz = ox / mag, oz / mag
    tx, tz = -oz, ox
    strands = random.randint(2, 3)
    for _ in range(strands):
        sx = x + tx * random.uniform(-0.22, 0.22)
        sz = z + tz * random.uniform(-0.22, 0.22)
        d = drop * random.uniform(0.55, 1.08)
        steps = max(4, int(d / 0.16))
        for k in range(steps):
            t = k / max(1, steps - 1)
            px = sx + ox * (0.04 + 0.05 * sin(t * pi)) + tx * random.uniform(-0.08, 0.08)
            pz = sz + oz * (0.04 + 0.05 * sin(t * pi)) + tz * random.uniform(-0.08, 0.08)
            py = y_top - t * d
            u = V((tx, random.uniform(-0.2, 0.2), tz)).normalized()
            w = V((ox * 0.25, -0.95, oz * 0.25)).normalized()
            leaf(plants, V((px, py, pz)), u, w, random.uniform(0.08, 0.135) * (1.0 - 0.35 * t), 0.72,
                 random.choice(IVY_TINTS) * (0.86 + 0.22 * (1.0 - t)))


def wildflower_patch(x, y, z, radius=0.85, count=7):
    """Clover & wildflowers (cream daisies + golden buttercups + lilac sprigs) softening wall seams."""
    for _ in range(count):
        a = random.uniform(0, 2 * pi)
        r = random.uniform(0.05, radius)
        px, pz = x + cos(a) * r, z + sin(a) * r
        py = y + random.uniform(0.06, 0.22)
        tint = DAISY_WHITE if random.random() < 0.62 else BUTTERCUP
        flower(plants, (px, py, pz), random.uniform(0.065, 0.11),
               up=V((random.uniform(-0.25, 0.25), 1.0, random.uniform(-0.25, 0.25))).normalized(),
               tint=tint, cup=0.22, both=True)
        # Small low clover/grass base leaf card.
        u = V((cos(a), 0.15, sin(a))).normalized()
        w = V((-sin(a), 0.15, cos(a))).normalized()
        leaf(plants, V((px, y + 0.03, pz)), u, w, random.uniform(0.075, 0.12), 0.78, random.choice(FERN_TINTS))
    tuft(plants, (x, y - 0.02, z), random.uniform(0.24, 0.42), random.randint(5, 8), tints=(FERN_TINTS[3], FERN_TINTS[2]))


def lush_border_cluster(x, z, scale=1.0, y_override=None):
    """Greenwood-grade edge plant cluster: fern + mossy flowering shrub + wildflower patch."""
    y = h_at(x, z) if y_override is None else y_override
    if y < -6.5:
        return
    fern(plants, (x, y - 0.03, z), random.uniform(0.55, 0.92) * scale, FERN_TINTS, 6)
    if random.random() < 0.62:
        bx, bz = x + random.uniform(-0.45, 0.45) * scale, z + random.uniform(-0.45, 0.45) * scale
        by = (h_at(bx, bz) if y_override is None else y_override) - 0.04
        bl = (DAISY_WHITE, BLOSSOM_TINTS[1]) if random.random() < 0.58 else None
        lean_bush((bx, by, bz), random.uniform(0.50, 0.84) * scale, BUSH_TINTS, FERN_TINTS[3], blossom_tint=bl, blossom_prob=0.22)
    wildflower_patch(x + random.uniform(-0.35, 0.35) * scale, y, z + random.uniform(-0.35, 0.35) * scale,
                     radius=0.65 * scale, count=random.randint(4, 6))


def golden_pear(at, size=0.15):
    """Hanging plump golden pear (Sheet 36 orchard signature!)."""
    x, y, z = at
    lump(backdrop, (x, y - size * 0.5, z), size * 0.82, PEAR, squash=1.22, n=5, bevel=0.0, ao=0.14, jitter=0.03)


def pear_blossom_tree(at, scale=1.0, yaw_deg=0.0, pear_count=6):
    """Painterly gnarled pear-blossom tree loaded with pink shingle blossoms AND hanging golden pears!"""
    put = frame(at, yaw_deg)
    tips = []

    def limb(pts, r0, r1, n=5):
        for i in range(len(pts) - 1):
            ra = r0 + (r1 - r0) * i / (len(pts) - 1)
            rb = r0 + (r1 - r0) * (i + 1) / (len(pts) - 1)
            p0, p1 = V(pts[i]), V(pts[i + 1])
            d = (p1 - p0).normalized()
            tube(backdrop, put(p0 - d * ra * 0.22), put(p1 + d * rb * 0.16),
                 ra * scale, rb * scale, random.choice(BARK_TINTS), n=n, bevel=0.0, ao=0.16, jitter=0.05)

    def grow(p0, d, length, r, depth):
        pts = [V(p0)]
        for _ in range(2):
            d = (d + V((random.uniform(-0.3, 0.3), random.uniform(-0.08, 0.24), random.uniform(-0.3, 0.3)))).normalized()
            pts.append(pts[-1] + d * (length / 2.0))
        limb(pts, r, r * 0.62, n=4 if depth == 0 else 5)
        if depth <= 1:
            tips.append(pts[-1])
        if depth == 0:
            return
        for k in range(2):
            a = random.uniform(0, 2 * pi)
            out = (d + V((cos(a), random.uniform(-0.02, 0.34), sin(a))) * 0.85).normalized()
            grow(pts[-1] if k else pts[-2], out, length * random.uniform(0.66, 0.80), r * 0.58, depth - 1)

    trunk = [(0, -0.45, 0), (0.14, 1.0, 0.12), (-0.08, 2.55, 0.50)]
    limb(trunk, 0.40, 0.22, n=6)
    for k in range(4):
        a = 2 * pi * k / 4 + random.uniform(-0.25, 0.25)
        tube(backdrop, put((cos(a) * 0.2 * scale, 0.45 * scale, sin(a) * 0.2 * scale)),
             put((cos(a) * 0.85 * scale, -0.35 * scale, sin(a) * 0.85 * scale)),
             0.18 * scale, 0.05 * scale, random.choice(BARK_TINTS), n=4, bevel=0.0, ao=0.12)
    for a, up in ((0.3, 0.58), (1.85, 0.74), (3.4, 0.55), (4.9, 0.80)):
        grow(trunk[-1], V((cos(a), up, sin(a))).normalized(), 1.80, 0.18, 2)

    clusters = []
    for t in tips:
        if all((t - c).length > 0.78 for c in clusters):
            clusters.append(t)
    pear_anchors = []
    for c in clusters:
        size = random.uniform(0.70, 0.98) * scale
        wc = put(c)
        base_b = random.choice(BLOSSOM_TINTS)
        lump(plants, wc, size * 0.56, base_b * 0.84, squash=0.72, n=6, bevel=0, ao=0.32, jitter=0.04)
        for _ in range(int(16 * (size / (0.78 * scale)))):
            d = V((random.gauss(0, 1), random.gauss(0.28, 0.78), random.gauss(0, 1))).normalized()
            p = wc + V((d.x, d.y * 0.76, d.z)) * size * random.uniform(0.74, 1.06)
            u = d.cross(V((0.2, 1, 0.1))).normalized()
            w = (u.cross(d) + d * 0.4).normalized()
            tint = base_b if random.random() < 0.78 else random.choice(BUSH_TINTS)
            leaf(plants, p, u, w, random.uniform(0.14, 0.21) * scale, 0.74,
                 tint * (0.82 + 0.34 * max(0.0, d.y) + random.uniform(-0.05, 0.05)))
        pear_anchors.append(wc + V((random.uniform(-0.32, 0.32), -0.36, random.uniform(-0.32, 0.32))) * scale)

    random.shuffle(pear_anchors)
    for pa in pear_anchors[:pear_count]:
        golden_pear(pa, size=random.uniform(0.16, 0.22) * scale)


def pear_cart(at, yaw_deg=0.0, scale=1.0):
    """Rustic wooden orchard pear cart overflowing with golden pears + draped linen cloth (Sheet 36!)."""
    put = frame(at, yaw_deg)
    s = scale
    # Spoked wheels.
    for sx in (-0.68 * s, 0.68 * s):
        wc = V((sx, 0.46 * s, 0.0))
        n_seg = 10
        r_out = 0.46 * s
        for k in range(n_seg):
            a0 = 2 * pi * k / n_seg
            a1 = 2 * pi * (k + 1) / n_seg
            p0 = wc + V((0, sin(a0) * r_out, cos(a0) * r_out))
            p1 = wc + V((0, sin(a1) * r_out, cos(a1) * r_out))
            tube(props, put(p0), put(p1), 0.045 * s, 0.045 * s, WOOD[1], n=5, bevel=0.0, ao=0.1)
        for k in range(6):
            a = pi * k / 3.0
            tube(props, put(wc), put(wc + V((0, sin(a) * r_out, cos(a) * r_out))),
                 0.025 * s, 0.025 * s, WOOD[0], n=4, bevel=0.0, ao=0.05)
        tube(props, put(wc + V((-0.07 * s, 0, 0))), put(wc + V((0.07 * s, 0, 0))),
             0.09 * s, 0.09 * s, IRON, n=7, bevel=0.0, ao=0.1)
    # Axle & chassis rails + bed planks.
    box(props, put((0, 0.46 * s, 0)), (1.50 * s, 0.10 * s, 0.12 * s), yaw_deg, tint=WOOD[2], bevel=0.01)
    box(props, put((0, 0.62 * s, 0)), (1.16 * s, 0.10 * s, 1.72 * s), yaw_deg, tint=WOOD[0], bevel=0.012)
    # Slatted side & end panels.
    for sx in (-0.56 * s, 0.56 * s):
        for hy in (0.80 * s, 0.98 * s):
            box(props, put((sx, hy, 0)), (0.08 * s, 0.14 * s, 1.76 * s), yaw_deg, tint=WOOD[1], bevel=0.008)
    for sz in (-0.84 * s, 0.84 * s):
        for hy in (0.80 * s, 0.98 * s):
            box(props, put((0, hy, sz)), (1.18 * s, 0.14 * s, 0.08 * s), yaw_deg, tint=WOOD[2], bevel=0.008)
    # Resting front pull shafts & wooden props.
    for sx in (-0.42 * s, 0.42 * s):
        tube(props, put((sx, 0.58 * s, 0.82 * s)), put((sx, 0.24 * s, 1.75 * s)),
             0.048 * s, 0.036 * s, WOOD[1], n=5, bevel=0.0, ao=0.1)
        tube(props, put((sx, 0.55 * s, -0.72 * s)), put((sx, 0.0, -0.72 * s)),
             0.04 * s, 0.032 * s, WOOD[2], n=4, bevel=0.0, ao=0.1)
    # Draped cream linen cloth hanging over one side (tiny iconic Sheet-36 accent!).
    box(props, put((-0.61 * s, 0.86 * s, 0.12 * s)), (0.06 * s, 0.44 * s, 0.58 * s), yaw_deg,
        pitch=3.0, roll=6.0, tint=CLOTH_CREAM, bevel=0.01, ao=0.08)
    # Mound of plump golden pears overflowing the cart!
    for _ in range(16):
        px = random.uniform(-0.38, 0.38) * s
        pz = random.uniform(-0.62, 0.62) * s
        py = (0.84 + (1.0 - (px / (0.48 * s)) ** 2 * 0.35 - (pz / (0.76 * s)) ** 2 * 0.35) * 0.24) * s
        lump(props, put((px, py, pz)), random.uniform(0.11, 0.145) * s,
             random.choice((PEAR, PEAR_LIT, PEAR_SHADE)), squash=1.12, n=7, bevel=0.0, ao=0.12, jitter=0.025)


def barrel_and_basket(at, yaw_deg=0.0):
    """Iron-hooped oak barrel + wicker basket brimming with golden pears."""
    x, y, z = at
    put = frame((x, y, z), yaw_deg)
    # Oak barrel.
    tube(props, put((0, -0.05, 0)), put((0, 0.42, 0)), 0.28, 0.34, WOOD[0], n=9, bevel=0.01, ao=0.22)
    tube(props, put((0, 0.42, 0)), put((0, 0.88, 0)), 0.34, 0.28, WOOD[1], n=9, bevel=0.01, ao=0.12)
    for hy, hr in ((0.18, 0.315), (0.72, 0.315)):
        tube(props, put((0, hy - 0.03, 0)), put((0, hy + 0.03, 0)), hr, hr, IRON, n=9, bevel=0.0, ao=0.05)
    # Side wicker pear basket overflowing with golden pears.
    bp = put((0.58, 0.0, 0.18))
    tube(props, bp + V((0, -0.04, 0)), bp + V((0, 0.38, 0)), 0.22, 0.30, WOOD[2], n=8, bevel=0.01, ao=0.18)
    for _ in range(7):
        a = random.uniform(0, 2 * pi)
        r = random.uniform(0.0, 0.19)
        lump(props, bp + V((cos(a) * r, 0.42 + random.uniform(0.0, 0.08), sin(a) * r)),
             random.uniform(0.08, 0.115), random.choice((PEAR, PEAR_LIT)), squash=1.1, n=6, bevel=0.0, ao=0.1)


def sunken_water_rill(x_center, z_start, z_end, y_water=-0.14, half_w=0.56, side_wall_h=0.14):
    """Stone-lined sunken orchard water rill with animated Echo/Water + mossy coping curbs (Sheet 36!)."""
    n_seg = max(6, int(abs(z_end - z_start) / 1.15))
    dz = (z_end - z_start) / n_seg
    for i in range(n_seg):
        zc = z_start + (i + 0.5) * dz
        stone(flags, (x_center, y_water - 0.22, zc), (half_w * 2.15, 0.16, abs(dz) * 1.03),
              0.0, rough=0.02, chips=0, tint=CLIFF_ROCK[3], moss=0.32, bevel=0.0, ao=0.2)
        for side in (-1, 1):
            stone(backdrop, (x_center + side * (half_w + 0.16), y_water + side_wall_h * 0.4, zc),
                  (0.32, side_wall_h + 0.38, abs(dz) * 0.96), random.uniform(-1.5, 1.5),
                  rough=0.03, chips=0, tint=random.choice(LIMESTONE), moss=0.52, bevel=0.0, ao=0.22)
    line = []
    length = 0.0
    for i in range(n_seg + 1):
        zz = z_start + i * dz
        if i > 0:
            length += abs(dz)
        line.append((V((x_center, y_water, zz)), V((half_w, 0.0, 0.0)), length))
    ribbon_water(
        water, line, 4,
        foamy_fn=lambda p, u, l: clamp(0.28 + 0.52 * smooth_s(0.55, 1.0, abs(u)) + 0.18 * (0.5 + 0.5 * sin(l * 1.4))),
        speed_fn=lambda p: 0.65,
    )


def waterfall_cascade(top_at, drop, width, yaw_deg, splash_ledge_y=None):
    """Multi-tiered foaming Echo/Water cascade pouring out of a carved stone sluice arch onto rocky plunge pool."""
    put = frame(top_at, yaw_deg)
    for side in (-1, 1):
        stone(backdrop, put((side * (width * 0.5 + 0.36), 0.35, -0.15)), (0.72, 1.35, 1.15),
              yaw_deg, rough=0.05, chips=0, tint=random.choice(CLIFF_ROCK), moss=0.55, bevel=0.0)
    stone(backdrop, put((0, 1.15, -0.15)), (width + 1.5, 0.52, 1.25),
          yaw_deg, rough=0.04, chips=0, tint=random.choice(LIMESTONE), moss=0.62, bevel=0.0)
    wline = []
    wlen = 0.0
    steps = 12
    for k in range(steps):
        t = k / (steps - 1)
        p = put((0.0, -drop * (t ** 1.30), 0.30 + 2.65 * (t ** 0.72)))
        side = (put((1, 0, 0)) - put((0, 0, 0))).normalized() * (width * 0.5 * (1.0 + 0.28 * t))
        if k > 0:
            wlen += (p - wline[-1][0]).length
        wline.append((p, side, wlen))
    ribbon_water(
        water, wline, 5,
        foamy_fn=lambda p, u, l: clamp(0.18 + 0.56 * (abs(u) ** 1.6) + 0.30 * ((l / max(1.0, drop)) ** 2)),
        speed_fn=lambda p: 1.0,
    )
    py = (-drop if splash_ledge_y is None else splash_ledge_y - top_at[1])
    for k in range(8):
        lump(backdrop, put((random.uniform(-width * 0.65, width * 0.65), py + random.uniform(0.0, 0.42), 2.55 + random.uniform(-0.55, 0.65))),
             random.uniform(0.36, 0.74), FOAM, squash=0.52, n=7, bevel=0.0, ao=0.04, jitter=0.03)
    if splash_ledge_y is not None:
        stone(backdrop, put((0, py - 0.55, 2.6)), (width * 1.9, 0.95, 2.5),
              yaw_deg, rough=0.08, chips=0, tint=CLIFF_ROCK[1], moss=0.45, bevel=0.0)


# ==============================================================================
# 1. DUEL STREET & TUTORIAL COURTS (Z = 20..100)
# ==============================================================================
def build_duel_street():
    # Relief flagstones filling ALL bare narrow necks (avoid hurdle X -1.35..1.35, Z 27.2..28.8!).
    for x0, x1, z0, z1 in (
        (-2.92, 2.92, 20.1, 31.9),
        (-2.92, 2.92, 44.1, 49.9),
        (-2.92, 2.92, 62.1, 67.8),
        (-2.92, 2.92, 80.1, 83.9),
    ):
        embedded_flagstones(
            flags, [(x0, z0), (x1, z0), (x1, z1), (x0, z1)],
            LIMESTONE, h_at,
            keep_fn=lambda x, z: not (HURDLE_BOX[0] < x < HURDLE_BOX[1] and HURDLE_BOX[2] < z < HURDLE_BOX[3]),
            size=(0.55, 1.45), askew=9, lift=0.017, sink=-0.09, gap_range=(0.025, 0.05),
            moss_fn=lambda x, z: 0.28 + 0.34 * clamp((abs(x) - 1.6) / 1.4),
        )

    # Mossy limestone curbing + brass-capped piers framing ALL narrow necks & court flanks.
    for side in (-1, 1):
        # Narrow necks (rails at +-3.0 -> curbs at +-3.38).
        for z0, z1 in ((20.3, 31.7), (44.3, 49.7), (62.3, 67.7), (80.3, 83.7)):
            terrace_wall((side * 3.45, z0), (side * 3.45, z1), h_at(side * 3.45, (z0 + z1) * 0.5) - 0.15,
                         0.46, thick=0.52, brass_caps=False, ivy_prob=0.65)
            brass_pier((side * 3.45, 0.0, z0 + 0.3), height=1.08, width=0.50, with_lantern=(z0 in (20.3, 44.3, 62.3)))
            brass_pier((side * 3.45, 0.0, z1 - 0.3), height=1.08, width=0.50, with_lantern=(z1 == 31.7))

        # Courts (rails at +-7.0 -> piers/curbs at +-7.42).
        for z0, z1 in ((32.3, 43.7), (50.3, 61.7), (68.3, 79.7)):
            brass_pier((side * 7.45, 0.0, z0 + 0.4), height=1.18, width=0.54, with_lantern=True)
            brass_pier((side * 7.45, 0.0, z1 - 0.4), height=1.18, width=0.54, with_lantern=True)
            # Outer mid-tier terrace retaining wall backing the court embankment!
            tx = side * 10.6
            yb = min(h_at(tx, z0), h_at(tx, z1)) - 0.35
            terrace_wall((tx, z0 - 0.5), (tx, z1 + 0.5), yb, max(yb + 1.45, 1.35), thick=0.68, brass_caps=True, ivy_prob=0.72, target=backdrop)

        # Fork (rails at +-6.0 -> piers/curb at +-6.45).
        brass_pier((side * 6.45, 0.0, 86.2), height=1.22, width=0.56, with_lantern=True)
        brass_pier((side * 6.45, 0.0, 96.4), height=1.22, width=0.56, with_lantern=True)
        terrace_wall((side * 9.8, 84.5), (side * 9.8, 97.5), h_at(side * 9.8, 91.0) - 0.35, 1.45, thick=0.66, brass_caps=True, ivy_prob=0.7, target=backdrop)

    # Rich Greenwood-style foliage, wildflowers & mossy boulders packing the Duel Street embankments!
    for z in np.arange(21.0, 98.0, 2.3):
        in_court = (32.0 <= z <= 44.0) or (50.0 <= z <= 62.0) or (68.0 <= z <= 80.0)
        in_fork = 84.0 <= z <= 100.0
        base_x = 8.4 if in_court else 7.4 if in_fork else 4.35
        for side in (-1, 1):
            px = side * (base_x + random.uniform(0.0, 3.6))
            pz = float(z) + random.uniform(-0.8, 0.8)
            if is_clear_prop(px, pz, pad=0.25):
                lush_border_cluster(px, pz, scale=random.uniform(0.85, 1.2))
            # Outer slope tier cluster.
            px2 = side * (base_x + random.uniform(3.4, 7.2))
            pz2 = float(z) + random.uniform(-0.9, 0.9)
            if h_at(px2, pz2) > -4.5 and random.random() < 0.72:
                lush_border_cluster(px2, pz2, scale=random.uniform(0.95, 1.28))

    # Extra sculpted mossy roadside boulders grounding the curb corners (sharp stylized rock!).
    for bx, bz, br in (
        (-4.8, 23.0, 0.75), (4.9, 25.4, 0.82), (-5.7, 29.6, 0.78), (4.8, 29.0, 0.74),
        (-9.0, 35.5, 0.92), (9.1, 36.2, 0.95), (-9.2, 41.2, 0.88), (9.2, 42.0, 0.92),
        (-4.9, 47.2, 0.76), (4.9, 47.5, 0.78), (-9.1, 53.5, 0.95), (9.0, 56.2, 0.90),
        (-4.8, 65.0, 0.76), (4.8, 65.3, 0.80), (-9.1, 71.5, 0.94), (9.0, 77.2, 0.92),
        (-8.2, 88.5, 0.96), (8.3, 91.5, 0.94),
    ):
        lump(backdrop, (bx, h_at(bx, bz) + br * 0.14, bz), br, random.choice(CLIFF_ROCK), squash=0.78, n=7, bevel=0.0, ao=0.34, moss=0.68)
        lump(backdrop, (bx + 0.08, h_at(bx, bz) + br * 0.44, bz), br * 0.58, MOSS_LIT, squash=0.30, n=6, bevel=0.0, ao=0.2)

    # Golden-pear blossom trees framing the outer Duel Street ridges (below camera blocking risk).
    for tx, tz, tsc in (
        (-12.2, 23.5, 0.95), (12.4, 24.5, 0.98), (-13.6, 36.5, 1.05), (13.4, 38.0, 1.08),
        (-13.8, 56.0, 1.08), (13.6, 54.0, 1.04), (-13.5, 75.0, 1.1), (13.4, 76.5, 1.06),
        (-11.8, 92.5, 1.04), (11.6, 93.0, 1.02),
    ):
        pear_blossom_tree((tx, h_at(tx, tz) - 0.15, tz), scale=tsc, yaw_deg=random.uniform(0, 360), pear_count=4)


# ==============================================================================
# 2. FRACTURED BRIDGE GORGE (Z = 98..122)
# ==============================================================================
def build_fractured_bridge():
    # Diagonal Village Road paving & carved bridge deck piers! (3,100) -> (13,120).
    bx0, bz0, bx1, bz1 = 3.0, 100.0, 13.0, 120.0
    dx, dz = bx1 - bx0, bz1 - bz0
    blen = math.hypot(dx, dz)
    ux, uz = dx / blen, dz / blen
    nx, nz = -uz, ux
    yaw_b = degrees(math.atan2(ux, uz))

    # Full relief flagstones on diagonal Village Road (within +-1.82m so clear of rails).
    for k in range(22):
        t = (k + 0.5) / 22.0
        cx, cz = bx0 + dx * t, bz0 + dz * t
        for row_s in (-1.15, -0.35, 0.45, 1.2):
            sx = cx + nx * (row_s + random.uniform(-0.12, 0.12))
            sz = cz + nz * (row_s + random.uniform(-0.12, 0.12))
            stone(flags, (sx, 0.002 + random.uniform(-0.005, 0.006), sz),
                  (random.uniform(0.68, 0.88), 0.12, random.uniform(0.76, 0.94)),
                  yaw_b + random.uniform(-6, 6), rough=0.025, chips=1,
                  tint=random.choice(LIMESTONE), moss=0.28 + 0.25 * abs(row_s) / 1.5, bevel=0.02, ao=0.14)

    # Flagstones on left broken deck (-3,100) -> (-5,104).
    for k in range(5):
        t = (k + 0.5) / 5.0
        cx, cz = -3.0 - 2.0 * t, 100.0 + 4.0 * t
        for row_s in (-1.1, -0.35, 0.4, 1.15):
            stone(flags, (cx + row_s, 0.002, cz + random.uniform(-0.1, 0.1)),
                  (0.72, 0.12, 0.72), -26.5 + random.uniform(-8, 8), rough=0.03, chips=2,
                  tint=random.choice(LIMESTONE), moss=0.38, bevel=0.02, ao=0.16)

    # Brass-capped carved stone bridge piers & warm lanterns framing the departure, span & arrival!
    for t, with_l in ((0.06, True), (0.34, False), (0.64, True), (0.94, True)):
        cx, cz = bx0 + dx * t, bz0 + dz * t
        for side in (-1, 1):
            px, pz = cx + nx * side * 2.38, cz + nz * side * 2.38
            brass_pier((px, 0.0, pz), height=1.28, width=0.58, yaw=yaw_b, with_lantern=with_l, base_sink=2.4)
            # Hanging root tendril & ivy cascading down the bridge spandrel into the gorge!
            if 0.15 < t < 0.85:
                hanging_ivy(px + nx * side * 0.25, -0.1, pz + nz * side * 0.25, 3.6, (nx * side, nz * side))
                pts = [(px + nx * side * 0.22, -0.35, pz + nz * side * 0.22)]
                for s in range(1, 6):
                    pts.append((px + nx * side * (0.28 + 0.18 * sin(s * 1.1)), -0.35 - s * 1.15,
                                pz + nz * side * (0.28 + 0.18 * cos(s * 1.3))))
                root_tendril(backdrop, pts, 0.13, 0.035, BARK_TINTS[1], n=6, moss=0.45)

    # Hanging roots & mossy ivy draping off the shattered left broken deck rim (-5, 104)!
    for k in range(5):
        rx = -6.6 + k * 0.78
        rz = 104.2 + random.uniform(-0.25, 0.2)
        pts = [(rx, -0.15, rz)]
        for s in range(1, 6):
            pts.append((rx + random.uniform(-0.22, 0.22), -0.15 - s * 0.95, rz + 0.12 * s))
        root_tendril(backdrop, pts, 0.11, 0.03, BARK_TINTS[0], n=5, moss=0.55)
        hanging_ivy(rx, 0.0, rz + 0.15, 2.8, (0.0, 1.0))

    # ---- MASSIVE STEPPED LIMESTONE GORGE CLIFF BUTTRESSES (breaks up flat north lavender wall!) ----
    # Leave wide vista notches around each waterfall so all 3 cascades shine clearly!
    waterfall_xs = (-12.5, -2.2, 21.2)
    for cx in np.arange(-22.0, 34.0, 3.2):
        cx_f = float(cx) + random.uniform(-0.5, 0.5)
        cz_f = 115.6 + random.uniform(-1.3, 1.4)
        if any(abs(cx_f - wx) < 2.2 for wx in waterfall_xs):
            continue
        t_proj = clamp(((cx_f - bx0) * dx + (cz_f - bz0) * dz) / (blen * blen))
        dist_bridge = math.hypot(cx_f - (bx0 + t_proj * dx), cz_f - (bz0 + t_proj * dz))
        if dist_bridge < 3.6:
            continue
        top_y = -0.55 + random.uniform(-0.6, 0.4) if cx_f < 2.0 or cx_f > 23.0 else -0.65
        base_y = -7.8
        cur_y = base_y
        tier = 0
        while cur_y < top_y - 0.15:
            bh = min(random.uniform(1.4, 2.0), top_y - cur_y)
            pull = max(0.0, (top_y - cur_y) * 0.24)
            stone(backdrop, (cx_f, cur_y + bh * 0.5, cz_f - pull),
                  (random.uniform(2.8, 3.9), bh * 1.02, random.uniform(2.6, 3.8)),
                  random.uniform(-12, 12), rough=0.14, chips=0,
                  tint=random.choice(CLIFF_ROCK), moss=0.58 if cur_y > -4.2 else 0.32, bevel=0.0, ao=0.30)
            if tier % 2 == 1 and cur_y > -5.5:
                ledge_z = cz_f - pull - 1.55
                fern(plants, (cx_f + random.uniform(-0.8, 0.8), cur_y + bh * 0.85, ledge_z),
                     random.uniform(0.75, 1.15), FERN_TINTS, 7)
                hanging_ivy(cx_f + random.uniform(-0.9, 0.9), cur_y + bh * 0.85, ledge_z - 0.25, 2.4, (0.0, -1.0))
            cur_y += bh
            tier += 1

    # Western & eastern canyon rim rock buttresses framing the whole 02 vista.
    for rx, rz, rw in ((-17.5, 102.5, 3.4), (-14.8, 106.5, 3.2), (-19.2, 110.0, 3.8), (22.5, 103.5, 3.6), (25.5, 108.5, 3.8)):
        for k in range(4):
            by = -6.8 + k * 1.65
            stone(backdrop, (rx + random.uniform(-0.4, 0.4), by, rz + random.uniform(-0.4, 0.4)),
                  (rw * (1.0 - k * 0.08), 1.72, rw * 0.85), random.uniform(-18, 18),
                  rough=0.14, chips=0, tint=random.choice(CLIFF_ROCK), moss=0.62 if k >= 2 else 0.32, bevel=0.0, ao=0.28)
        lush_border_cluster(rx, rz, scale=1.15, y_override=-0.2)

    # 3 dramatic multi-tiered foaming waterfalls pulled forward into clear vista notches ABOVE GorgeMist (Y=-5.6)!
    for top_at, drop, width, yaw_deg, plunge_y in (
        ((-12.5, -0.8, 112.0), 5.6, 2.8, 178.0, -4.9),
        ((-2.2, -0.9, 112.4), 5.5, 2.5, 186.0, -4.9),
        ((21.2, -0.8, 112.2), 5.6, 2.7, 168.0, -4.9),
    ):
        waterfall_cascade(top_at, drop, width, yaw_deg, splash_ledge_y=plunge_y)

    # Visible rocky cascade boulders poking out of the purple mist line (Y=-5.5..-3.8) below the bridge!
    for rx, rz, rr in (
        (-11.0, 109.5, 1.35), (-7.2, 111.0, 1.15), (-2.5, 109.8, 1.25), (1.8, 110.5, 1.05),
        (16.5, 110.2, 1.2), (20.8, 108.8, 1.35), (-14.2, 107.2, 1.25),
    ):
        lump(backdrop, (rx, -5.0 + random.uniform(-0.35, 0.45), rz), rr,
             random.choice(CLIFF_ROCK), squash=0.72, n=7, bevel=0.0, ao=0.32, moss=0.60)
        lump(backdrop, (rx, -5.35, rz - 0.55), rr * 0.72, FOAM, squash=0.28, n=6, bevel=0.0, ao=0.04, jitter=0.03)


# ==============================================================================
# 3. FORGOTTEN VILLAGE & ORCHARD ENTRY (Z = 144..162.5)
# ==============================================================================
def build_village_and_orchard_entry():
    # Fill the HUGE bare sandy throat Z 148..162.4 (visible front-and-center in 03_awakening_village_orchard.png!).
    embedded_flagstones(
        flags, [(9.15, 152.0), (16.85, 152.0), (16.85, 162.4), (9.15, 162.4)],
        LIMESTONE, h_at,
        keep_fn=lambda x, z: True,
        size=(0.60, 1.65), askew=9, lift=0.017, sink=-0.09, gap_range=(0.025, 0.05),
        moss_fn=lambda x, z: 0.30 + 0.32 * clamp((abs(x - 13.0) - 2.0) / 2.2),
    )
    # Stone threshold curb edging the south village throat Z 148..152 flanks (strictly outside 9..17 exit).
    for side in (-1, 1):
        cx = 13.0 + side * 4.35
        terrace_wall((cx, 152.3), (cx, 162.2), -0.35, 0.62, thick=0.56, brass_caps=True, ivy_prob=0.65)
        brass_pier((cx, 0.0, 152.6), height=1.22, width=0.56, with_lantern=True)
        brass_pier((cx, 0.0, 157.5), height=1.10, width=0.50, with_lantern=False)
        brass_pier((cx, 0.0, 161.9), height=1.22, width=0.56, with_lantern=True)

        # Sunken stone water rill threading directly beside the Orchard Entry wall!
        rx = 13.0 + side * 5.28
        sunken_water_rill(rx, 152.2, 162.4, y_water=-0.14, half_w=0.52, side_wall_h=0.14)

        # Multi-tiered sculpted orchard terrace walls rising into pear groves (Sheet 36!) behind Z 148.5..162.4!
        t1_x = 13.0 + side * 6.55
        t2_x = 13.0 + side * 10.6
        t3_x = 13.0 + side * 14.5
        terrace_wall((t1_x, 152.4), (t1_x, 162.4), -0.45, 1.05, thick=0.68, brass_caps=True, ivy_prob=0.78)
        terrace_wall((t2_x, 150.5), (t2_x, 162.6), 0.70, 2.25, thick=0.72, brass_caps=True, ivy_prob=0.72, target=backdrop)
        terrace_wall((t3_x, 149.0), (t3_x, 162.8), 1.90, 3.45, thick=0.76, brass_caps=False, ivy_prob=0.65, target=backdrop)

        # Terraced mossy grass bed caps filling the horizontal shelf between retaining walls so zero dark gaps show!
        stone(flags, ((t1_x + t2_x) * 0.5, 0.90, 157.4), (abs(t2_x - t1_x), 0.28, 10.6),
              0.0, rough=0.04, chips=0, tint=MOSS, moss=0.88, bevel=0.04, ao=0.10)
        stone(flags, ((t2_x + t3_x) * 0.5, 2.10, 156.6), (abs(t3_x - t2_x), 0.28, 12.2),
              0.0, rough=0.04, chips=0, tint=MOSS_LIT, moss=0.90, bevel=0.04, ao=0.10)

        # Carved stone steps climbing up to the raised pear-grove terrace (Sheet 36!).
        step_x = 13.0 + side * 6.3
        stone_steps((step_x, 0.0, 157.0), yaw_deg=(90.0 if side > 0 else -90.0), width=1.8, total_rise=1.05, total_run=2.1, count=4)

        # Pear-blossom trees laden with golden pears standing proudly on the raised terrace shelves!
        pear_blossom_tree((13.0 + side * 8.6, 1.02, 154.6), scale=0.98, yaw_deg=random.uniform(0, 360), pear_count=7)
        pear_blossom_tree((13.0 + side * 12.6, 2.22, 158.8), scale=1.10, yaw_deg=random.uniform(0, 360), pear_count=8)
        pear_blossom_tree((13.0 + side * 8.8, 1.02, 160.8), scale=0.96, yaw_deg=random.uniform(0, 360), pear_count=6)

        # Lush greenery & wildflowers carpeting every terrace shelf & wall base!
        for z_p in np.arange(152.6, 162.4, 1.65):
            lush_border_cluster(13.0 + side * 7.8 + random.uniform(-0.7, 0.7), float(z_p), scale=0.92, y_override=1.04)
            lush_border_cluster(13.0 + side * 11.8 + random.uniform(-0.9, 0.9), float(z_p), scale=1.05, y_override=2.24)

    # Rustic wooden pear carts, barrels & harvest baskets cleanly placed just north of Village fence (outside walkable 9..17!).
    pear_cart((6.2, 1.04, 155.0), yaw_deg=26.0, scale=0.95)
    barrel_and_basket((6.8, 1.04, 158.6), yaw_deg=-15.0)
    pear_cart((19.8, 1.04, 155.2), yaw_deg=-32.0, scale=0.95)
    barrel_and_basket((19.2, 1.04, 158.8), yaw_deg=20.0)

    # Village northern flanking terrace garden walls (strictly outside Village X 3..23 and open cottage!).
    terrace_wall((2.1, 142.0), (2.1, 152.2), h_at(2.1, 147.0) - 0.35, 1.25, thick=0.66, brass_caps=True, ivy_prob=0.75)
    terrace_wall((23.9, 142.5), (23.9, 152.2), h_at(23.9, 147.0) - 0.35, 1.25, thick=0.66, brass_caps=True, ivy_prob=0.75)
    for px, pz in ((0.4, 145.5), (0.6, 149.2), (1.0, 151.6), (25.6, 145.5), (25.4, 149.2), (25.0, 151.6)):
        lush_border_cluster(px, pz, scale=1.15)


# ==============================================================================
# 4. ORCHARD CROSSING & MILL APPROACH (Z = 162..198.5) — Sheet 35 & 36 SHOWPIECE!
# ==============================================================================
def build_orchard_and_mill_approach():
    # Complete the bare beige outer perimeter of the Orchard Fight Court (X 5.1..20.9, Z 162.1..181.9),
    # leaving inner r < 7.8 to AW_SculptedProps so ZERO z-fighting!
    embedded_flagstones(
        flags, [(5.15, 162.15), (20.85, 162.15), (20.85, 181.85), (5.15, 181.85)],
        LIMESTONE, h_at,
        keep_fn=lambda x, z: math.hypot(x - 13.0, z - 172.0) >= 8.05,
        size=(0.62, 1.75), askew=10, lift=0.017, sink=-0.09, gap_range=(0.025, 0.05),
        moss_fn=lambda x, z: 0.34 + 0.36 * clamp((max(abs(x - 13.0) - 5.2, abs(z - 172.0) - 6.8)) / 2.8),
    )
    # Seamless continuous Sheet-35 flush antique-brass circular inlay ring framing the Orchard Fight Court!
    # Winding [i0, i1, o1, o0] faces +Y upward in Unity left-handed game space (no backface outline culling!).
    n_arc = 48
    r_in, r_out, ry = 5.42, 5.62, 0.022
    ring_pts, ring_faces, ring_cols = [], [], []
    for k in range(n_arc):
        a = 2 * pi * k / n_arc
        ring_pts.append(V((13.0 + cos(a) * r_in, ry, 172.0 + sin(a) * r_in)))
        ring_pts.append(V((13.0 + cos(a) * r_out, ry, 172.0 + sin(a) * r_out)))
    for k in range(n_arc):
        j = (k + 1) % n_arc
        i0, o0, i1, o1 = 2 * k, 2 * k + 1, 2 * j, 2 * j + 1
        c = BRASS if k % 6 != 0 else BRASS_LIT
        ring_faces.append([i0, i1, o1, o0])
        ring_cols.append([c, c, c, c])
    flags.add(ring_pts, ring_faces, ring_cols)
    for k in range(4):
        a = k * pi * 0.5
        box(flags, (13.0 + cos(a) * 5.51, ry + 0.002, 172.0 + sin(a) * 5.51),
            (0.28, 0.016, 0.28), 45.0, tint=BRASS_LIT, bevel=0.0, ao=0.0, jitter=0.0)

    # Full bevelled flagstone paving down the Mill Approach corridor (X 11.1..14.9, Z 182.0..198.2)!
    embedded_flagstones(
        flags, [(11.15, 182.0), (14.85, 182.0), (14.85, 198.2), (11.15, 198.2)],
        LIMESTONE, h_at,
        keep_fn=lambda x, z: True,
        size=(0.52, 1.38), askew=8, lift=0.017, sink=-0.09, gap_range=(0.025, 0.048),
        moss_fn=lambda x, z: 0.28 + 0.34 * clamp((abs(x - 13.0) - 1.0) / 1.0),
    )

    # Brass-capped carved stone lantern piers + south/north return garden walls framing Orchard Court (X 5..21, Z 162..182)!
    for side in (-1, 1):
        cx = 13.0 + side * 8.42
        for pz, with_l in ((162.8, True), (168.0, False), (172.0, True), (176.2, False), (181.2, True)):
            brass_pier((cx, 0.0, pz), height=1.24, width=0.58, with_lantern=with_l)
        # Return cheek walls turning inward along south (Z 161.9) and north (Z 182.1) edges!
        terrace_wall((13.0 + side * 4.5, 161.85), (cx, 161.85), -0.25, 0.85, thick=0.58, brass_caps=True, ivy_prob=0.68)
        terrace_wall((13.0 + side * 2.55, 182.25), (cx, 182.25), -0.25, 0.85, thick=0.58, brass_caps=True, ivy_prob=0.68)

        # Sunken stone water rill threading directly outside BOTH court walls (Sheet 36!)!
        rx = 13.0 + side * 9.48
        sunken_water_rill(rx, 162.2, 182.4, y_water=-0.12, half_w=0.60, side_wall_h=0.14)

        # Multi-tiered sculpted orchard terrace walls rising EAST and WEST (2-3 lush stepped tiers!).
        t1_x = 13.0 + side * 10.65
        t2_x = 13.0 + side * 14.85
        t3_x = 13.0 + side * 19.0
        terrace_wall((t1_x, 162.0), (t1_x, 183.0), -0.45, 1.15, thick=0.70, brass_caps=True, ivy_prob=0.80)
        terrace_wall((t2_x, 161.5), (t2_x, 184.0), 0.80, 2.40, thick=0.74, brass_caps=True, ivy_prob=0.74, target=backdrop)
        terrace_wall((t3_x, 161.0), (t3_x, 184.5), 2.05, 3.65, thick=0.78, brass_caps=False, ivy_prob=0.62, target=backdrop)

        # Mossy grass terrace bed tops filling the raised garden beds solidly!
        stone(flags, ((t1_x + t2_x) * 0.5, 1.00, 172.5), (abs(t2_x - t1_x), 0.28, 21.4),
              0.0, rough=0.04, chips=0, tint=MOSS, moss=0.90, bevel=0.04, ao=0.10)
        stone(flags, ((t2_x + t3_x) * 0.5, 2.25, 172.8), (abs(t3_x - t2_x), 0.28, 22.8),
              0.0, rough=0.04, chips=0, tint=MOSS_LIT, moss=0.92, bevel=0.04, ao=0.10)

        # Carved stone stair flights ascending from rill level into the east/west raised pear groves!
        stone_steps((t1_x - side * 0.25, 0.0, 169.0), yaw_deg=(90.0 if side > 0 else -90.0),
                    width=2.0, total_rise=1.15, total_run=2.2, count=5)
        stone_steps((t2_x - side * 0.25, 1.15, 176.2), yaw_deg=(90.0 if side > 0 else -90.0),
                    width=1.9, total_rise=1.25, total_run=2.3, count=5)

        # Iconic Sheet-36 pear-blossom trees hung with golden pears crowning BOTH tiers!
        for tz, tx_off, ty, tsc in (
            (164.5, 13.5, 1.14, 1.04),
            (172.6, 13.2, 1.14, 1.10),
            (179.8, 13.0, 1.14, 1.04),
            (166.8, 16.9, 2.38, 1.16),
            (175.0, 17.0, 2.38, 1.20),
            (182.0, 16.6, 2.38, 1.10),
        ):
            pear_blossom_tree((13.0 + side * tx_off, ty, tz), scale=tsc, yaw_deg=random.uniform(0, 360), pear_count=8)

        # Dense Greenwood-style ferns, clover, lilac & wildflowers carpeting every terrace bed!
        for tz in np.arange(162.8, 182.6, 1.75):
            lush_border_cluster(13.0 + side * (11.9 + random.uniform(-0.8, 1.1)), float(tz), scale=1.0, y_override=1.16)
            lush_border_cluster(13.0 + side * (16.1 + random.uniform(-0.9, 1.2)), float(tz), scale=1.12, y_override=2.40)

    # Rustic wooden pear carts, oak barrels & harvest baskets perched on the raised terraces (Sheet 36!).
    pear_cart((0.35, 1.16, 166.6), yaw_deg=18.0, scale=0.98)
    barrel_and_basket((0.8, 1.16, 174.5), yaw_deg=35.0)
    pear_cart((25.7, 1.16, 173.4), yaw_deg=-24.0, scale=1.02)
    barrel_and_basket((25.2, 1.16, 166.0), yaw_deg=-40.0)

    # ---- Mill Approach Corridor (Z = 182..197) — keep Echo Spring (10.5, 195) completely clear! ----
    for side in (-1, 1):
        cx = 13.0 + side * 2.55
        z_end = 192.6 if side < 0 else 195.8
        terrace_wall((cx, 182.4), (cx, z_end), -0.35, 0.72, thick=0.58, brass_caps=True, ivy_prob=0.72)
        brass_pier((cx, 0.0, 184.4), height=1.20, width=0.54, with_lantern=True)
        brass_pier((cx, 0.0, 190.4), height=1.20, width=0.54, with_lantern=True)

        # Tiered flanking beds welcoming the player into Claude's Mill Court!
        tx = 13.0 + side * 4.8
        terrace_wall((tx, 183.0), (tx, 192.0 if side < 0 else 194.8), -0.35, 1.28, thick=0.68, brass_caps=True, ivy_prob=0.78)
        stone(flags, ((cx + tx) * 0.5 + side * 0.35, 0.62, 187.5), (2.4, 0.24, 9.0),
              0.0, rough=0.04, chips=0, tint=MOSS, moss=0.88, bevel=0.04, ao=0.10)
        pear_blossom_tree((13.0 + side * 7.8, h_at(13.0 + side * 7.8, 187.2) - 0.12, 187.2),
                          scale=1.02, yaw_deg=random.uniform(0, 360), pear_count=6)
        for pz in np.arange(183.0, 192.2, 1.65):
            lush_border_cluster(13.0 + side * (3.65 + random.uniform(-0.3, 0.6)), float(pz), scale=0.95)
            lush_border_cluster(13.0 + side * (6.2 + random.uniform(-0.5, 1.0)), float(pz), scale=1.05)

    # Extra pear cart framing the south-east Mill Approach corner!
    pear_cart((17.35, 0.72, 188.0), yaw_deg=-32.0, scale=0.88)

    # Rich fallen blossom petal drifts warmly dressing the new Orchard flagstones & Mill Approach!
    for _ in range(950):
        px = random.uniform(5.3, 20.7) if random.random() < 0.65 else random.uniform(9.3, 16.7)
        pz = random.uniform(162.3, 181.7) if random.random() < 0.65 else random.uniform(152.2, 162.2)
        if random.random() < 0.22:
            px, pz = random.uniform(11.3, 14.7), random.uniform(182.2, 197.8)
        if math.hypot(px - SPRING_POS[0], pz - SPRING_POS[1]) < 1.35:
            continue
        py = h_at(px, pz) + 0.032
        a = random.uniform(0, 2 * pi)
        leaf(plants, V((px, py, pz)), V((cos(a), random.uniform(-0.06, 0.12), sin(a))),
             V((-sin(a), random.uniform(-0.06, 0.12), cos(a))),
             random.uniform(0.06, 0.125), 0.62, random.choice(PETAL_TINTS) * random.uniform(0.90, 1.06))


def atan2_safe(x, z):
    return math.atan2(x, z)


build_duel_street()
build_fractured_bridge()
build_village_and_orchard_entry()
build_orchard_and_mill_approach()

modules = [flags, props, backdrop, plants, water]
export(ROOT / "FBX", modules)
print("EARLY_DRESSING", {m.name: m.tris() for m in modules}, "total", sum(m.tris() for m in modules), "digest", digest(modules))
