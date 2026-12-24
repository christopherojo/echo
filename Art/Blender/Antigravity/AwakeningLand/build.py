"""Builds Awakening's true D51 sculpted landscape (Art/Blender/Antigravity/AwakeningLand).

Replaces the flat Y=0 kit flagstones and background skirt with ONE continuous, richly vertex-painted
landscape matching Greenwood's bar (Art/Blender/Claude/Greenwood/build.py):
  AW_SculptedGround.fbx   Continuous sculpted terrain mesh (Plaza -> Duel Street -> Bridge Gorge ->
                          Village -> Orchard -> Mill Rim) + far horizon mountain ridge & shattered-crown Old Capital.
  AW_SculptedProps.fbx    Embedded BSP flagstones, bridge viaduct masonry/piers, crumbling mossy garden &
                          terrace retaining walls, cliff boulders, ruined aqueducts, gnarled roots & tangle fissures,
                          pear-tree trunks, waterfall spray foam.
  AW_SculptedPlants.fbx   Double-sided outline-free ferns, bushes, lilac sprigs, grass tufts, fallen pear-blossom
                          petals, and painterly blossom tree canopies right beside the 29° gameplay path.
  AW_SculptedWater.fbx    Animated Echo/Water ribbon river flowing under Fractured Bridge Gorge + waterfalls.

Blender 4.2:
  blender -b --factory-startup --python-exit-code 1 -P build.py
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

from landkit import smooth, rough, ridged, spread
from scenekit import (
    Module, material, lin, hull, stone, box, tube, lump,
    flower, leaf, tuft, frame, export, digest, SUN, FOAM,
)
from terrain_helpers import (
    clamp, ribbon_water, embedded_flagstones, stepping_stone,
    fern, bush, blossom_tree, root_tendril, boulder_cluster, ruined_wall_run,
    signed_rect_np, signed_seg_np,
)
import land

random.seed(1711)
bpy.ops.wm.read_factory_settings(use_empty=True)

ground_mat = material("AW_ground", "ffffff")
painted_mat = material("AW_painted", "ffffff")
leafy_mat = material("AW_leafy", "ffffff")
water_mat = material("AW_water", "4e969c")

ground = Module("AW_SculptedGround", ground_mat)
props = Module("AW_SculptedProps", painted_mat)
plants = Module("AW_SculptedPlants", leafy_mat)
water = Module("AW_SculptedWater", water_mat)

L = land.AwakeningLand()
h_at = lambda x, z: float(L(L.ground, x, z))
in_at = lambda x, z: float(L(L.inside, x, z))
riv_at = lambda x, z: (float(L(L.river_edge, x, z)), float(L(L.river_surf, x, z)))

# ---- Harmonised Awakening palette (warm lit paths, cool lavender-slate cliffs, Greenwood lushness) ----
TURF = lin("637a3b")
TURF_LIT = lin("93a84a")
TURF_DARK = lin("4c6131")
MOSS = lin("6e8438")
MOSS_LIT = lin("a3b348")
SOIL = lin("6f523d")
PATH_WARM = lin("b8966e")
PATH_WORN = lin("cfc0a6")
PATH_DAMP = lin("8a705a")
STONE_PAVE = [lin(h) for h in ("c4b6ab", "b7a8a2", "cfc3b5", "aba0a1", "bdafb0")]
CLIFF_ROCK = [lin(h) for h in ("9b909c", "897e8f", "aea3a8", "7c7386", "a29699")]
AQUEDUCT_STONE = [lin(h) for h in ("bfb0a4", "b0a098", "cbbdae", "9b8e91")]
MIST_STONE = lin("6d5e87")
SILT = lin("5e5c6b")
VEIN_GLOW = lin("b88be8")     # restrained soft violet seam (zero neon blowout)
VEIN_ROOT = lin("4d3659")
BARK_TINTS = [lin(h) for h in ("593c36", "4d3230", "6b483d")]
FERN_TINTS = [lin(h) for h in ("6d8d3b", "87a645", "a2ba52", "5a7a34")]
BUSH_TINTS = [lin(h) for h in ("76943c", "95ae47", "b0c253")]
BLOSSOM_TINTS = [lin(h) for h in ("f4a2b8", "f8bed0", "eb89a5", "fde0e7")]
PETAL_TINTS = [lin(h) for h in ("f7b8c9", "fde3ea", "ef95b0", "f8d0d6")]
LILAC_TINTS = [lin(h) for h in ("a384d1", "bc9fe8", "8d6dbf")]
SNOW_FLOWER = lin("faf4e6")
CAPITAL_TINTS = [lin(h) for h in ("82739e", "9788b2", "afa0c7", "cbc0dc")]
CROWN_GOLD = lin("e6ca8e")


def lay_ground():
    """High-resolution sculpted ground mesh covering X -55..75, Z -28..244 (finer near playable corridor)."""
    xs = spread((-56, -24, 2.2), (-24, -10, 1.0), (-10, 26, 0.72), (26, 40, 1.15), (40, 76, 2.5))
    zs = spread((-28, -10, 2.2), (-10, 232, 0.88), (232, 245, 2.0))
    x, z = np.meshgrid(xs, zs)

    # Organic jitter off the walkable corridor so zero grid rows show on hills/cliffs.
    on_field = L(L.inside, x, z)
    step_min = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    rng = np.random.default_rng(1712)
    loose = np.where(on_field < -0.65, 0.30, 0.0) * step_min
    x = np.clip(x + rng.uniform(-1.0, 1.0, x.shape) * loose, xs[0], xs[-1])
    z = np.clip(z + rng.uniform(-1.0, 1.0, z.shape) * loose, zs[0], zs[-1])

    y = L(L.ground, x, z)
    on = L(L.inside, x, z)
    isl = L(L.island, x, z)
    r_edge = L(L.river_edge, x, z)
    r_surf = L(L.river_surf, x, z)

    broad = rough(x, z, 11.0, 71, 2)
    patch = rough(x, z, 3.6, 73, 2)
    fine = rough(x, z, 1.1, 79, 2)
    cracks = np.abs(rough(x, z, 1.9, 91, 2))

    m, n = x.shape
    points = [V((float(x[k, i]), float(y[k, i]), float(z[k, i]))) for k in range(m) for i in range(n)]
    faces, colors = [], []

    # Subtle fissure distances for Plaza seal & Death tree violet tangle cracks.
    plaza_seal_r = np.hypot(x, z)
    death_tree_r = np.hypot(x, z - 88.0)

    def paint_corner(k, i, up, tone):
        px, py, pz = float(x[k, i]), float(y[k, i]), float(z[k, i])
        b, p, f = float(broad[k, i]), float(patch[k, i]), float(fine[k, i])
        on_v = float(on[k, i])
        isl_v = float(isl[k, i])
        re, rs = float(r_edge[k, i]), float(r_surf[k, i])

        # Base lush Greenwood-style meadow turf.
        c = TURF.lerp(TURF_LIT, clamp(0.5 + p * 0.85 + b * 0.55))
        c = c.lerp(TURF_DARK, clamp(-b * 0.9 - f * 0.4))

        # Orchard slope pink-petal blush tint.
        orch = clamp(1.0 - abs(pz - 172.0) / 34.0) * clamp((py + 0.2) / 3.0)
        if orch > 0.05 and f > 0.18:
            c = c.lerp(PETAL_TINTS[0], orch * 0.28)

        # Stratified dusty lavender limestone on embankments & gorge cliff walls.
        if up < 0.83:
            layer = py / 0.95 + b * 1.6 + f * 0.22
            idx = int(math.floor(layer)) % len(CLIFF_ROCK)
            rock = CLIFF_ROCK[idx].lerp(CLIFF_ROCK[(idx + 1) % len(CLIFF_ROCK)], clamp(0.5 + f * 0.45))
            earth = SOIL.lerp(MOSS, clamp(0.35 + p * 0.5))
            steep_amt = clamp((0.85 - up) * 4.2)
            # Gorge cliff walls are mostly bare rock strata with moss ledges; gentle banks blend earth/moss.
            rock_share = clamp((0.76 - up) * 4.0 + (-py) * 0.12)
            c = c.lerp(earth.lerp(rock, rock_share), steep_amt)
            if up > 0.58 and py > -4.0:
                c = c.lerp(MOSS_LIT if p > 0.1 else MOSS, clamp(p * 0.7 + 0.35) * 0.45)

        # Dark wet silt near river shoreline.
        if re < 3.0:
            c = c.lerp(SILT, 1.0 - clamp((py - rs) / 0.9))

        # Worn warm path earth right along the walkable route & sanctuary islands.
        walk_edge = clamp((on_v + 0.45 + 0.42 * p + 0.28 * f) / 0.95)
        isl_edge = clamp((isl_v + 0.2 + 0.3 * p) / 0.7)
        worn = max(walk_edge, isl_edge)
        # Subtle mottled dirt/moss patches & damp ruts along walkable earth (Greenwood-style organic contrast).
        if worn > 0.0 and up > 0.68:
            center_light = clamp(on_v / 2.8 + f * 0.48 + p * 0.42)
            path_c = PATH_WARM.lerp(PATH_WORN, center_light * 0.72).lerp(PATH_DAMP, clamp(-b * 1.15 - 0.12 - f * 0.28))
            # Crisp mossy verge right at the path seam + scattered olive patches.
            path_c = path_c.lerp(MOSS, clamp((0.55 - on_v) / 0.85) * clamp(p + 0.5) * 0.62)
            c = c.lerp(path_c, worn)

            # Restrained violet tangle fissures near Plaza seal and Death tree.
            crk = float(cracks[k, i])
            seal_mix = clamp(1.0 - float(plaza_seal_r[k, i]) / 6.2) * (1.0 if crk < 0.085 else 0.0)
            death_mix = clamp(1.0 - float(death_tree_r[k, i]) / 5.5) * (1.0 if crk < 0.08 else 0.0)
            if seal_mix > 0.0 or death_mix > 0.0:
                c = c.lerp(VEIN_GLOW, max(seal_mix, death_mix) * 0.48)

        # Gorge atmospheric fade deep below Y = -2.8 so chasm shadows melt smoothly into GorgeMist.
        c = c.lerp(MIST_STONE, clamp((-2.8 - py) / 8.5, 0.0, 0.58))
        return c * tone

    for k in range(m - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            # Skip deep interior of Mill Court pit (covered by MC_Court).
            mx = 0.25 * sum(float(x[q]) for q in ring)
            mz = 0.25 * sum(float(z[q]) for q in ring)
            if math.hypot(mx - land.MILL_CX, mz - land.MILL_CZ) < 10.6:
                continue
            flat = abs(y[ring[0]] - y[ring[2]]) <= abs(y[ring[1]] - y[ring[3]])
            tris = ((0, 1, 2), (0, 2, 3)) if flat else ((0, 1, 3), (1, 2, 3))
            for tri in tris:
                q = [ring[t] for t in tri]
                ids = [p[0] * n + p[1] for p in q]
                a, b_pt, c_pt = (points[idx] for idx in ids)
                normal = (b_pt - a).cross(c_pt - a)
                if normal.length < 1e-6:
                    continue
                normal.normalize()
                if normal.y < 0.0:
                    normal = -normal
                    ids = ids[::-1]
                    q = q[::-1]
                tone = 0.84 + 0.16 * max(0.0, normal.dot(SUN)) + random.uniform(-0.025, 0.025) * (1.0 if normal.y > 0.78 else 1.8)
                faces.append(ids)
                colors.append([paint_corner(p[0], p[1], normal.y, tone) for p in q])
    ground.add(points, faces, colors)


def lay_far_horizon_and_capital():
    """Smooth distant mountain ridge + floating shattered-crown Old Capital ring (Z = 240..365)."""
    r_xs = spread((-145, 165, 8.0))
    r_zs = spread((240, 368, 8.0))
    rx, rz = np.meshgrid(r_xs, r_zs)
    ridge = ridged(rx, rz, 74.0, 211, 4) * 34.0 + rough(rx, rz, 36.0, 223, 2) * 7.5
    ry = -9.5 + ridge * smooth(240.0, 304.0, rz) * (0.42 + 0.58 * smooth(24.0, 86.0, np.abs(rx - 10.0)))
    rm, rn = rx.shape
    pts = [V((float(rx[k, i]), float(ry[k, i]), float(rz[k, i]))) for k in range(rm) for i in range(rn)]
    faces, cols = [], []
    for k in range(rm - 1):
        for i in range(rn - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            for tri in ((0, 1, 2), (0, 2, 3)):
                ids = [ring[t][0] * rn + ring[t][1] for t in tri]
                a, b_pt, c_pt = (pts[idx] for idx in ids)
                nrm = (b_pt - a).cross(c_pt - a)
                if nrm.length < 1e-6:
                    continue
                nrm.normalize()
                if nrm.y < 0:
                    nrm = -nrm
                    ids = ids[::-1]
                tone = 0.85 + 0.15 * max(0.0, nrm.dot(SUN))
                faces.append(ids)
                cols.append([CAPITAL_TINTS[0].lerp(CAPITAL_TINTS[3], clamp((pts[idx].y + 8.0) / 34.0)) * tone for idx in ids])
    ground.add(pts, faces, cols)

    # Shattered-crown citadel silhouette on the far horizon (visible from Awakening Plaza vista!).
    cap = frame((10.0, -4.0, 336.0), -8.0)
    for rad, y0, y1, col in ((28.0, -10.0, 3.5, CAPITAL_TINTS[0]), (20.5, 3.5, 11.0, CAPITAL_TINTS[1]), (13.5, 11.0, 17.5, CAPITAL_TINTS[2])):
        tube(ground, cap((0, y0, 0)), cap((0, y1, 0)), rad * 1.14, rad * 0.90, col, n=12, bevel=0.0, ao=0.14, jitter=0.03)
    for tx, tz, r_base, h_tower in ((-17.5, -4.0, 2.8, 24.0), (-10.0, -7.0, 2.2, 29.0), (10.5, -6.5, 2.4, 31.0), (18.0, -3.0, 3.0, 23.0)):
        tube(ground, cap((tx, 2.0, tz)), cap((tx, 2.0 + h_tower, tz)), r_base, r_base * 0.36, CAPITAL_TINTS[1], n=8, bevel=0.0, ao=0.1)
        tube(ground, cap((tx, 2.0 + h_tower, tz)), cap((tx, 8.5 + h_tower, tz)), r_base * 0.38, 0.22, CAPITAL_TINTS[3], n=6, bevel=0.0, ao=0.0)
    tube(ground, cap((0, 14.0, 0)), cap((0, 36.0, 0)), 5.8, 2.9, CAPITAL_TINTS[2], n=10, bevel=0.0, ao=0.08)
    tube(ground, cap((-1.0, 34.5, 0.3)), cap((-0.4, 44.0, 0.1)), 1.9, 0.35, CAPITAL_TINTS[3].lerp(CROWN_GOLD, 0.35), n=7, bevel=0.0, ao=0.0)
    ring_tilt = frame((10.0, 36.5, 336.0), -8.0, pitch=14.0, roll=7.0)
    for a_start, a_end in ((0.05, 0.72), (0.95, 1.92), (2.20, 3.05), (3.35, 4.35), (4.65, 5.75)):
        for s_i in range(5):
            t0 = a_start + (a_end - a_start) * s_i / 5.0
            t1 = a_start + (a_end - a_start) * (s_i + 1) / 5.0
            pts_r = [ring_tilt((cos(t) * r, dh, sin(t) * r)) for t in (t0, t1) for r in (11.2, 13.4) for dh in (-0.95, 0.95)]
            hull(ground, pts_r, CAPITAL_TINTS[3].lerp(CROWN_GOLD, 0.55), bevel=0.04, ao=0.04, jitter=0.02)


def lay_flagstones_and_bridge_masonry():
    """Real sculptural bevelled flagstones embedded directly into the Y=0 walkable earth, plus bridge abutments."""
    # Plaza radial/shattered paving (leaves seal at (0,0) clean and mossier around outer perimeter & pear tree).
    embedded_flagstones(
        props, [(-7.9, -5.9), (7.9, -5.9), (7.9, 5.9), (-7.9, 5.9)],
        STONE_PAVE, h_at,
        keep_fn=lambda x, z: math.hypot(x + 5.48, z - 0.8) > 1.35 and (math.hypot(x, z) > 1.85 or random.random() < 0.78) and (noise.noise(V((x * 0.25, 3.1, z * 0.25))) > -0.35 or math.hypot(x, z) < 5.6),
        size=(0.65, 1.95), askew=14, lift=0.018, moss_fn=lambda x, z: 0.28 + 0.35 * clamp((abs(x) - 4.5) / 3.5),
    )
    # Arch road flagstones (Z 6..20).
    embedded_flagstones(
        props, [(-1.95, 6.0), (1.95, 6.0), (1.95, 20.0), (-1.95, 20.0)],
        STONE_PAVE, h_at, keep_fn=lambda x, z: True, size=(0.55, 1.5), askew=9, lift=0.018, moss_fn=lambda x, z: 0.25,
    )
    # Duel Street courts & fork (Combo, Dodge, Parry, Fork).
    for x0, x1, z0, z1, keep_p in (
        (-6.8, 6.8, 32.0, 44.0, 0.72),
        (-6.8, 6.8, 50.0, 62.0, 0.72),
        (-6.8, 6.8, 68.0, 80.0, 0.75),
        (-5.8, 5.8, 84.0, 99.8, 0.78),
    ):
        embedded_flagstones(
            props, [(x0, z0), (x1, z0), (x1, z1), (x0, z1)],
            STONE_PAVE, h_at,
            keep_fn=lambda x, z, kp=keep_p: noise.noise(V((x * 0.28, 7.2, z * 0.28))) > (0.5 - kp) - 0.15,
            size=(0.75, 2.2), askew=10, lift=0.016, moss_fn=lambda x, z: 0.24 + 0.25 * clamp((abs(x) - 4.0) / 3.0),
        )
    # Forgotten Village worn courtyard flagstones (sparse center paving so warm cobbled dirt breathes between stones!).
    embedded_flagstones(
        props, [(3.4, 120.2), (22.6, 120.2), (22.6, 151.8), (3.4, 151.8)],
        STONE_PAVE, h_at,
        keep_fn=lambda x, z: noise.noise(V((x * 0.22, 11.4, z * 0.22))) > -0.18 or abs(x - 13.0) < 3.6,
        size=(0.8, 2.4), askew=8, lift=0.015, moss_fn=lambda x, z: 0.26 + 0.3 * clamp((abs(x - 13.0) - 5.0) / 5.0),
    )
    # Orchard Crossing fight court (weathered broken courtyard inset into warm earth & fallen petals).
    embedded_flagstones(
        props, [(5.5, 162.5), (20.5, 162.5), (20.5, 181.5), (5.5, 181.5)],
        STONE_PAVE, h_at,
        keep_fn=lambda x, z: math.hypot(x - 13.0, z - 172.0) < 8.5 and noise.noise(V((x * 0.3, 15.1, z * 0.3))) > -0.22,
        size=(0.7, 2.1), askew=12, lift=0.016, moss_fn=lambda x, z: 0.32,
    )
    # Stepping stones along Duel Street narrow necks, Orchard entry, and Mill corridor.
    for x0, x1, z0, z1, count in (
        (-2.6, 2.6, 20.2, 31.8, 38),
        (-2.6, 2.6, 44.2, 49.8, 18),
        (-2.6, 2.6, 62.2, 67.8, 18),
        (-2.6, 2.6, 80.2, 83.8, 12),
        (9.5, 16.5, 152.2, 162.0, 28),
        (11.4, 14.6, 182.2, 198.2, 44),
        (11.4, 14.6, 217.2, 222.0, 14),
    ):
        for _ in range(count):
            sx, sz = random.uniform(x0, x1), random.uniform(z0, z1)
            if abs(sx) < 1.25 and 27.3 < sz < 28.7:
                continue  # skip hurdle footprint
            stepping_stone(props, sx, sz, random.uniform(0.24, 0.56), h_at, STONE_PAVE, moss=0.28)

    # Diagonal Village Road stone bridge deck + masonry kerb parapets & piers plunging into Fractured Bridge river!
    bx0, bz0, bx1, bz1 = 3.0, 100.0, 13.0, 120.0
    dx, dz = bx1 - bx0, bz1 - bz0
    blen = math.hypot(dx, dz)
    ux, uz = dx / blen, dz / blen
    nx, nz = -uz, ux
    yaw_b = degrees(math.atan2(ux, uz))
    # Individual deck paving slabs + mossy kerb coping stones along both sides of the bridge road.
    n_seg = 15
    for k in range(n_seg):
        t = (k + 0.5) / n_seg
        cx, cz = bx0 + dx * t, bz0 + dz * t
        seg_l = blen / n_seg
        stone(props, (cx, -0.09, cz), (3.85, 0.24, seg_l * 0.96), yaw_b, rough=0.04, chips=1, tint=random.choice(STONE_PAVE), moss=0.22, bevel=0.03)
        for side in (-1, 1):
            kx, kz = cx + nx * side * 2.02, cz + nz * side * 2.02
            stone(props, (kx, 0.14, kz), (0.48, 0.42, seg_l * 0.94), yaw_b + random.uniform(-2, 2), rough=0.05, chips=2, tint=random.choice(AQUEDUCT_STONE), moss=0.45, bevel=0.03)
            # Bridge masonry spandrel face descending down into the canyon wall!
            if 0.08 < t < 0.92:
                stone(props, (kx + nx * side * 0.12, -2.6, kz + nz * side * 0.12), (0.65, 5.2, seg_l * 0.96), yaw_b, rough=0.08, chips=2, tint=random.choice(AQUEDUCT_STONE), moss=0.35, bevel=0.05)
    # Sturdy stone abutment piers descending straight to river bed (-12.5m) flanking the gorge crossing.
    for t in (0.28, 0.52, 0.76):
        px, pz = bx0 + dx * t, bz0 + dz * t
        for side in (-1, 1):
            ax, az = px + nx * side * 2.15, pz + nz * side * 2.15
            cur_y = -12.6
            while cur_y < -0.4:
                h_blk = min(random.uniform(1.6, 2.2), -0.4 - cur_y)
                stone(props, (ax, cur_y + h_blk * 0.5, az), (1.35, h_blk * 0.97, 1.85), yaw_b + random.uniform(-2, 2), rough=0.08, chips=2, tint=random.choice(AQUEDUCT_STONE), moss=0.38 if cur_y > -4.5 else 0.15, bevel=0.05)
                cur_y += h_blk

    # Left broken deck masonry kerb stones framing the shattered drop-off at (-5, 104).
    for k in range(4):
        t = (k + 0.5) / 4.0
        cx, cz = -3.0 - 2.0 * t, 100.0 + 4.0 * t
        for side in (-1, 1):
            stone(props, (cx + side * 1.9, -0.35, cz), (0.6, 1.1, 1.1), -26.5 + random.uniform(-3, 3), rough=0.06, chips=2, tint=random.choice(AQUEDUCT_STONE), moss=0.42, bevel=0.04)


def lay_walls_rocks_and_aqueducts():
    """Crumbling mossy garden/terrace walls, cliff outcrops, tumbled pillars, flanking aqueducts & roots."""
    # Crumbling low limestone garden walls flanking Plaza south/sides & Duel Street terraces.
    for a, b, tf in (
        ((-8.3, -5.8), (-8.3, 4.8), lambda t: 0.55 + 0.45 * sin(t * pi)),
        ((8.3, -5.8), (8.3, 4.8), lambda t: 0.65 + 0.35 * sin(t * pi * 1.4)),
        ((-3.6, 20.5), (-3.6, 31.2), lambda t: 0.5 + 0.3 * sin(t * 4.2)),
        ((3.6, 20.5), (3.6, 31.2), lambda t: 0.55 + 0.35 * cos(t * 3.8)),
        ((-7.6, 33.0), (-7.6, 43.0), lambda t: 0.72 + 0.42 * sin(t * 3.0)),
        ((7.6, 33.0), (7.6, 43.0), lambda t: 0.68 + 0.38 * sin(t * 2.5)),
        ((-7.6, 51.0), (-7.6, 61.0), lambda t: 0.72 + 0.38 * cos(t * 2.9)),
        ((7.6, 51.0), (7.6, 61.0), lambda t: 0.7 + 0.35 * sin(t * 3.4)),
        ((-7.6, 69.0), (-7.6, 79.0), lambda t: 0.78 + 0.36 * sin(t * 3.2)),
        ((7.6, 69.0), (7.6, 79.0), lambda t: 0.74 + 0.4 * sin(t * 2.7)),
        # Terraced stone retaining walls visible beside Forgotten Village & Orchard slopes!
        ((-1.8, 123.0), (-1.8, 150.0), lambda t: 0.95 + 0.45 * sin(t * 3.5)),
        ((26.5, 142.0), (26.5, 156.0), lambda t: 1.05 + 0.35 * sin(t * 2.8)),
        ((1.8, 159.0), (1.8, 185.0), lambda t: 1.05 + 0.45 * cos(t * 3.2)),
        ((24.2, 160.0), (24.2, 185.0), lambda t: 0.95 + 0.4 * sin(t * 3.6)),
        ((8.2, 186.0), (8.2, 198.0), lambda t: 0.8 + 0.3 * sin(t * 2.4)),
        ((17.8, 186.0), (17.8, 197.0), lambda t: 0.75 + 0.35 * cos(t * 2.6)),
    ):
        ruined_wall_run(props, a, b, h_at, tf, AQUEDUCT_STONE, deep=0.68, course=0.42, moss=0.44)

    # Tumbled broken aqueduct pillars embedded into the Duel Street & Orchard embankments!
    for px, pz, r_p, h_p, pitch, roll in (
        (-10.5, 25.0, 0.72, 3.8, 12, -16), (11.2, 29.0, 0.75, 4.2, -14, 11),
        (-11.8, 41.0, 0.68, 3.2, 18, 22), (10.6, 46.5, 0.7, 3.6, -9, -18),
        (-11.2, 59.0, 0.78, 4.0, 20, -10), (11.5, 73.0, 0.74, 3.9, -15, 14),
        (-10.5, 76.0, 0.72, 3.5, 10, 19), (26.0, 173.0, 0.76, 4.4, -12, 15),
        (-1.2, 169.0, 0.74, 4.1, 14, -12),
    ):
        py = h_at(px, pz) - 0.55
        put = frame((px, py, pz), random.uniform(0, 180), pitch, roll)
        tube(props, put((0, 0, 0)), put((0, h_p, 0)), r_p * 1.12, r_p * 0.92, random.choice(AQUEDUCT_STONE), n=10, bevel=0.04, ao=0.25)
        stone(props, put((0, h_p + 0.14, 0)), (r_p * 2.1, 0.34, r_p * 2.1), random.uniform(0, 90), rough=0.05, chips=2, tint=AQUEDUCT_STONE[2], moss=0.45, bevel=0.04)

    # Grand flanking ruined stone aqueduct arches framing the gorge & slopes (never crossing walkable path).
    def build_aqueduct(x0, x1, z_line, deck_y, spans, broken, yaw_deg):
        length = abs(x1 - x0)
        sw = length / spans
        put = frame(((x0 + x1) * 0.5, 0.0, z_line), yaw_deg)
        half = length * 0.5
        spring_y = deck_y - sw * 0.40
        for p_i in range(spans + 1):
            lx = -half + p_i * sw
            wp = put((lx, 0, 0))
            if in_at(wp.x, wp.z) > -2.5:
                continue
            foot = min(h_at(wp.x, wp.z) - 1.5, spring_y - 4.0)
            stump = (p_i - 1 in broken) and (p_i in broken)
            top = (spring_y - random.uniform(1.0, 2.5)) if stump else deck_y
            cur = foot
            while cur < top - 0.15:
                hb = min(random.uniform(1.2, 1.75), top - cur)
                stone(props, put((lx, cur + hb * 0.5, 0)), (1.7, hb * 0.97, 2.2), yaw_deg, rough=0.07, chips=2, tint=random.choice(AQUEDUCT_STONE), moss=0.38 if cur > top - 1.2 else 0.16, bevel=0.05)
                cur += hb
            if not stump:
                stone(props, put((lx, spring_y, 0)), (2.15, 0.36, 2.5), yaw_deg, rough=0.04, chips=1, tint=AQUEDUCT_STONE[2], moss=0.28, bevel=0.04)
        for s_i in range(spans):
            if s_i in broken:
                continue
            mx = -half + (s_i + 0.5) * sw
            wm = put((mx, 0, 0))
            if in_at(wm.x, wm.z) > -3.0:
                continue
            r_in = sw * 0.5 - 0.72
            for k in range(9):
                a0, a1 = pi * k / 9.0, pi * (k + 1) / 9.0
                pts = [put((mx + cos(a) * (r_in + ro), spring_y + sin(a) * (r_in * 0.85 + ro), dz))
                       for a in (a0 + 0.02, a1 - 0.02) for ro in (0.0, 0.9) for dz in (-1.0, 1.0)]
                hull(props, pts, random.choice(AQUEDUCT_STONE), bevel=0.04, ao=0.18, moss=0.15)
            stone(props, put((mx, deck_y + 0.18, 0)), (sw * 0.95, 0.8, 2.2), yaw_deg, rough=0.06, chips=2, tint=random.choice(AQUEDUCT_STONE), moss=0.45, bevel=0.05)

    build_aqueduct(-46.0, -14.0, 56.0, 6.2, spans=4, broken={2}, yaw_deg=12.0)
    build_aqueduct(-50.0, -13.0, 114.0, 5.2, spans=5, broken={1, 3}, yaw_deg=-9.0)
    build_aqueduct(18.0, 56.0, 74.0, 5.8, spans=4, broken={2}, yaw_deg=-13.0)
    build_aqueduct(29.0, 66.0, 174.0, 6.6, spans=4, broken={1}, yaw_deg=9.0)

    # Mossy boulder clusters embedded immediately beside paths, slopes, islands & river banks!
    moss_caps = [MOSS, MOSS_LIT]
    # Hand-placed hero boulders flanking Plaza, Arch road, Duel Street & Mill Rim.
    for x, z, r in (
        (-8.6, 2.2, 0.95), (9.0, -2.5, 0.85), (-7.2, 9.8, 0.9), (-3.2, 12.6, 0.65),
        (10.8, 9.2, 0.95), (3.4, 15.6, 0.68), (-3.6, 16.5, 0.72),
        (-4.5, 24.5, 0.82), (4.6, 26.8, 0.92), (-8.4, 37.5, 1.05), (8.6, 39.2, 0.98),
        (-8.8, 55.5, 1.1), (8.8, 58.0, 1.05), (-8.8, 74.0, 1.15), (8.6, 75.8, 1.05),
        (-7.4, 92.0, 1.15), (7.6, 94.0, 1.1), (-7.2, 102.5, 1.1),
        (1.6, 125.0, 1.2), (1.4, 138.0, 1.1), (24.5, 146.0, 1.2),
        (3.4, 165.0, 1.15), (22.6, 168.0, 1.1), (3.2, 179.0, 1.2), (22.8, 178.0, 1.15),
        (9.2, 190.5, 0.9), (16.8, 192.5, 0.95), (8.8, 196.2, 1.05),
    ):
        boulder_cluster(props, x, z, r, h_at, CLIFF_ROCK, moss_caps, sunk=0.38, tall=0.84, moss=0.68)

    # Organic scattered boulders across slopes & gorge cliff ledges.
    placed = 0
    for _ in range(1800):
        if placed >= 150:
            break
        bx, bz = random.uniform(-38.0, 52.0), random.uniform(-8.0, 224.0)
        d_in = in_at(bx, bz)
        if d_in > -1.3 or math.hypot(bx - land.MILL_CX, bz - land.MILL_CZ) < 12.6:
            continue
        if bz < 2.0 and abs(bx) < 14.0:
            continue  # keep camera south edge unobstructed
        by = h_at(bx, bz)
        r = random.uniform(0.55, 1.45) * (1.0 + clamp((-d_in - 6.0) / 14.0))
        boulder_cluster(props, bx, bz, r, h_at, CLIFF_ROCK, moss_caps, sunk=0.40, tall=0.78, moss=0.60)
        placed += 1

    # Worn earth/damp brush patches along Awakening walkable paths (Greenwood dirt richness!).
    def ground_patch(px, pz, rad, tint, squash=0.62):
        cnt = random.randint(7, 9)
        turn = random.uniform(0, pi)
        py = h_at(px, pz) + 0.004
        ring = []
        for k in range(cnt):
            a = 2 * pi * k / cnt
            r = rad * random.uniform(0.76, 1.08)
            dx, dz = cos(a) * r, sin(a) * r * squash
            ring.append(V((px + dx * cos(turn) - dz * sin(turn), py, pz + dx * sin(turn) + dz * cos(turn))))
        ground.add(ring, [list(range(cnt))[::-1]], [tint])

    for _ in range(420):
        px, pz = random.uniform(-8.0, 23.0), random.uniform(-5.5, 222.0)
        if in_at(px, pz) < 0.15 or (18.4 < px < 24.8 and 133.8 < pz < 140.2):
            continue
        dry = random.random() < 0.45
        tint = PATH_WORN if dry else PATH_WARM.lerp(PATH_DAMP, 0.42)
        ground_patch(px, pz, random.uniform(0.28, 0.72), tint * random.uniform(0.92, 1.04), random.uniform(0.45, 0.82))

    # River shoreline & in-stream boulders with foam wakes.
    for s in range(0, len(land.RIVER_CURVE) - 1, 3):
        rx, rz, half_w, ry = land.RIVER_CURVE[s]
        if not (-44 < rx < 48 and 95 < rz < 228):
            continue
        nx_p, nz_p = land.RIVER_CURVE[s + 1][0] - rx, land.RIVER_CURVE[s + 1][1] - rz
        mag = max(1e-5, math.hypot(nx_p, nz_p))
        sx, sz = -nz_p / mag, nx_p / mag
        for side in (-1, 1):
            qx, qz = rx + sx * side * (half_w + random.uniform(-0.3, 1.2)), rz + sz * side * (half_w + random.uniform(-0.3, 1.2))
            if in_at(qx, qz) < -1.0:
                boulder_cluster(props, qx, qz, random.uniform(0.55, 1.25), h_at, CLIFF_ROCK, moss_caps, sunk=0.42, moss=0.65)
        if random.random() < 0.35:
            qx, qz = rx + sx * random.uniform(-0.5, 0.5) * half_w, rz + sz * random.uniform(-0.5, 0.5) * half_w
            r = random.uniform(0.5, 0.9)
            lump(props, (qx, ry + r * 0.14, qz), r, random.choice(CLIFF_ROCK), squash=0.78, n=10, bevel=0.04, ao=0.35, moss=0.45)

    # Gorge & embankment rock strata beds (Greenwood beds() style: chunky mossy slabs packing every steep slope!).
    for x0 in np.arange(-28.0, 42.0, 2.1):
        for z0 in np.arange(-6.0, 220.0, 1.9):
            bx, bz = float(x0) + random.uniform(-0.7, 0.7), float(z0) + random.uniform(-0.6, 0.6)
            d_in = in_at(bx, bz)
            if d_in > -1.0 or math.hypot(bx - land.MILL_CX, bz - land.MILL_CZ) < 12.6:
                continue
            if bz < -1.0 and abs(bx) < 11.0:
                continue
            gx = h_at(bx + 0.6, bz) - h_at(bx - 0.6, bz)
            gz = h_at(bx, bz + 0.6) - h_at(bx, bz - 0.6)
            steep = math.hypot(gx, gz) / 1.2
            if steep < 0.55 or random.random() < 0.25:
                continue
            by = h_at(bx, bz)
            if by < -9.5:
                continue
            stone(props, (bx, by - 0.15, bz), (random.uniform(1.15, 2.2), random.uniform(0.55, 1.05), random.uniform(0.9, 1.55)),
                  degrees(math.atan2(gx, gz)) + random.uniform(-14, 14), rough=0.11, chips=2,
                  tint=random.choice(CLIFF_ROCK) * random.uniform(0.86, 1.06), moss=0.62, bevel=0.04, ao=0.32,
                  pitch=random.uniform(-6, 6), roll=random.uniform(-6, 6))

    # Ground-hugging short gnarled mossy roots ONLY at Pear Tree (-5.48, 0.8) and Death Tree (0, 88) — NO worm tubes crossing Plaza/Fork!
    for cx, cz, rad_base, count in ((-5.48, 0.8, 0.75, 4), (0.0, 88.0, 0.75, 3)):
        for k in range(count):
            ang = pi * 0.6 + k * 0.58 + random.uniform(-0.2, 0.2)  # curl outward off the main lane
            pts = []
            for s in range(5):
                r_s = rad_base + s * 0.42
                px, pz = cx + cos(ang) * r_s, cz + sin(ang) * r_s
                if in_at(px, pz) > 1.2:
                    break
                pts.append((px, h_at(px, pz) + 0.02 * (1.0 - s / 5.0), pz))
            if len(pts) >= 3:
                root_tendril(props, pts, 0.11, 0.03, VEIN_ROOT, vein_tint=None, n=6, moss=0.45)

    # Sculpted gnarled pear-blossom trees perched on flanking slopes (zero floating, never blocking 29° camera!).
    tree_spots = [
        # Plaza far sides
        (-13.5, 4.5, 1.05, 22), (14.2, 5.2, 0.95, 140),
        # Duel Street flanking ridges
        (-13.2, 26.0, 1.0, 55), (12.8, 30.0, 1.1, -35), (-14.8, 46.0, 1.15, 110),
        (14.5, 52.0, 1.05, -80), (-15.0, 68.0, 1.1, 15), (14.8, 72.0, 1.15, 195),
        (-14.2, 86.0, 1.1, 70), (13.8, 90.0, 1.05, -120),
        # Fractured Bridge canyon rim
        (-18.5, 102.0, 1.25, 30), (22.0, 106.0, 1.15, -60), (24.5, 119.0, 1.1, 145),
        # Forgotten Village & terraced Orchard Crossing slopes!
        (-4.5, 128.0, 1.15, 42), (-5.2, 142.0, 1.2, 132), (28.5, 126.0, 1.1, -48),
        (29.0, 148.0, 1.2, 88), (-3.8, 158.0, 1.15, 20), (27.2, 160.0, 1.2, -110),
        (-5.5, 174.0, 1.28, 160), (29.5, 176.0, 1.25, -25), (-4.0, 189.0, 1.18, 75),
        (27.0, 191.0, 1.15, 210), (-6.0, 204.0, 1.22, -70), (28.5, 214.0, 1.18, 40),
    ]
    for tx, tz, tsc, tyaw in tree_spots:
        ty = h_at(tx, tz) - 0.15
        if ty < -6.5:
            continue
        blossom_tree(props, plants, (tx, ty, tz), tsc, tyaw, BARK_TINTS, BLOSSOM_TINTS, BUSH_TINTS)


def lay_plants_and_petals():
    """Dense Greenwood-style edge dressing: ferns, flowering bushes, lilac sprigs, grass tufts & fallen blossom petals!"""
    # Tightly pack lush plants along EVERY corridor edge (d_in in -7.5..-0.20) so the 29° frame bursts with life!
    for _ in range(2800):
        px, pz = random.uniform(-24.0, 38.0), random.uniform(-7.0, 224.0)
        d_in = in_at(px, pz)
        if not (-8.5 <= d_in <= -0.18) or math.hypot(px - land.MILL_CX, pz - land.MILL_CZ) < 12.6:
            continue
        if pz < -2.0 and abs(px) < 10.5:
            continue
        if 18.4 < px < 25.0 and 133.5 < pz < 140.5:
            continue  # keep open cottage interior clear
        py = h_at(px, pz)
        if py < -6.5:
            continue
        roll = random.random()
        if roll < 0.34:
            tuft(plants, (px, py - 0.02, pz), random.uniform(0.24, 0.52), random.randint(6, 10), tints=(FERN_TINTS[3], FERN_TINTS[2]))
        elif roll < 0.64:
            fern(plants, (px, py - 0.03, pz), random.uniform(0.48, 0.98), FERN_TINTS, random.randint(7, 9))
        elif roll < 0.85:
            sz = random.uniform(0.42, 0.92)
            bl = (SNOW_FLOWER, BLOSSOM_TINTS[1]) if random.random() < 0.52 else None
            bush(plants, (px, py - 0.04, pz), sz, BUSH_TINTS, FERN_TINTS[3], blossom_tint=bl, blossom_prob=0.25)
        else:
            at = V((px, py - 0.03, pz))
            sz = random.uniform(0.46, 0.78)
            tint = random.choice(LILAC_TINTS)
            for _ in range(random.randint(4, 7)):
                lean = V((random.uniform(-0.32, 0.32), 1.0, random.uniform(-0.32, 0.32))).normalized()
                root = at + V((random.uniform(-0.2, 0.2), 0, random.uniform(-0.2, 0.2))) * sz
                for k in range(7):
                    t = 0.4 + 0.6 * k / 7.0
                    a = k * 2.4
                    out = V((cos(a), 0.25, sin(a))).normalized()
                    leaf(plants, root + lean * (sz * t) + out * 0.05, out.cross(lean).normalized(), lean, sz * 0.1 * (1.2 - t * 0.6), 0.72, tint * random.uniform(0.86, 1.15))
            tuft(plants, at, sz * 0.45, 6, tints=(FERN_TINTS[3], FERN_TINTS[1]))

    # Hand-dressed hero clusters framing the exact camera foregrounds of Plaza (01), Duel Street (02b), Bridge (02), Orchard (03b), and Mill Approach (04)!
    for hx, hz in (
        (-9.4, -3.5), (-9.6, 0.5), (-9.2, 4.2), (9.4, -3.2), (9.6, 1.2), (9.2, 4.5),
        (-4.8, 22.0), (4.8, 22.5), (-4.6, 29.0), (4.6, 29.5), (-8.8, 34.0), (8.8, 35.0), (-8.9, 41.5), (8.9, 41.5),
        (-8.6, 86.0), (8.6, 86.5), (-8.8, 92.0), (8.8, 92.0), (-8.2, 97.5), (8.2, 97.5),
        (2.8, 156.0), (22.8, 156.0), (2.8, 165.0), (22.8, 166.0), (2.8, 172.0), (22.8, 174.0), (2.8, 180.0), (22.8, 180.0),
        (8.6, 185.0), (17.4, 185.5), (8.4, 190.0), (17.6, 190.5), (8.6, 194.5), (17.4, 195.0),
    ):
        hy = h_at(hx, hz) - 0.04
        if hy < -4.5:
            continue
        bush(plants, (hx, hy, hz), random.uniform(0.75, 1.05), BUSH_TINTS, FERN_TINTS[3], blossom_tint=(SNOW_FLOWER, BLOSSOM_TINTS[1]), blossom_prob=0.28)
        fern(plants, (hx + random.uniform(-0.8, 0.8), hy, hz + random.uniform(-0.8, 0.8)), random.uniform(0.65, 0.95), FERN_TINTS, 8)
        tuft(plants, (hx + random.uniform(-0.6, 0.6), hy, hz + random.uniform(-0.6, 0.6)), random.uniform(0.28, 0.48), 8, tints=(FERN_TINTS[3], FERN_TINTS[2]))

    # Fraying grass tufts creeping gently onto path borders (never obscuring the centre lane!).
    for _ in range(720):
        px, pz = random.uniform(-9.0, 26.0), random.uniform(-5.8, 222.0)
        d_in = in_at(px, pz)
        if 0.04 < d_in < 0.85 and not (18.4 < px < 25.0 and 133.5 < pz < 140.5):
            tuft(plants, (px, h_at(px, pz) - 0.01, pz), random.uniform(0.12, 0.28), random.randint(4, 7), tints=(FERN_TINTS[3], FERN_TINTS[2]))

    # Fallen pear-blossom petal drifts warmly dotting Plaza, Duel Street, Village, Orchard & Mill approach!
    for _ in range(2400):
        px, pz = random.uniform(-11.0, 26.0), random.uniform(-6.0, 222.0)
        d_in = in_at(px, pz)
        if d_in < -2.0 or (18.6 < px < 24.6 and 133.9 < pz < 140.1):
            continue
        near_orchard = 152.0 < pz < 194.0
        near_tree = math.hypot(px + 5.48, pz - 0.8) < 6.0 or math.hypot(px, pz - 88.0) < 5.5
        if not near_orchard and not near_tree and d_in > 1.2 and random.random() < 0.62:
            continue
        py = h_at(px, pz) + 0.028
        a = random.uniform(0, 2 * pi)
        leaf(plants, V((px, py, pz)), V((cos(a), random.uniform(-0.08, 0.14), sin(a))), V((-sin(a), random.uniform(-0.08, 0.14), cos(a))),
             random.uniform(0.055, 0.125), 0.62, random.choice(PETAL_TINTS) * random.uniform(0.88, 1.08))


def lay_river_and_waterfalls():
    """Animated Echo/Water gorge river sweeping beneath Fractured Bridge and east of Village/Orchard/Mill."""
    line = []
    length = 0.0
    for i, (rx, rz, half_w, sy) in enumerate(land.RIVER_CURVE):
        a = land.RIVER_CURVE[max(0, i - 1)]
        b = land.RIVER_CURVE[min(len(land.RIVER_CURVE) - 1, i + 1)]
        d = V((b[0] - a[0], 0.0, b[1] - a[1])).normalized()
        if i > 0:
            length += math.hypot(rx - land.RIVER_CURVE[i - 1][0], rz - land.RIVER_CURVE[i - 1][1])
        line.append((V((rx, sy, rz)), V((d.z, 0.0, -d.x)) * (half_w + 0.85), length))
    ribbon_water(
        water, line, 10,
        foamy_fn=lambda p, u, l: max(0.28, 0.68 * smooth(0.58, 1.0, abs(u)), 0.72 * (1.0 - smooth(2.0, 7.0, abs(p.z - 110.0)))),
        speed_fn=lambda p: 0.52 + 0.25 * (1.0 - smooth(4.0, 12.0, abs(p.z - 110.0))),
    )

    # Two dramatic gorge waterfalls plunging into the river canyon!
    for top_at, drop, width, yaw_deg in (
        ((-23.5, h_at(-23.5, 104.0) + 0.5, 104.0), max(5.0, h_at(-23.5, 104.0) + 11.4), 2.5, 18.0),
        ((31.5, h_at(31.5, 104.0) + 0.5, 104.0), max(5.0, h_at(31.5, 104.0) + 11.2), 2.3, -24.0),
    ):
        put = frame(top_at, yaw_deg)
        wline = []
        wlen = 0.0
        for k in range(14):
            t = k / 13.0
            p = put((0.0, -drop * (t ** 1.5), 0.3 + 2.6 * (t ** 0.72)))
            side = (put((1, 0, 0)) - put((0, 0, 0))).normalized() * (width * 0.5 * (1.0 + 0.32 * t))
            if k > 0:
                wlen += (p - wline[-1][0]).length
            wline.append((p, side, wlen))
        ribbon_water(water, wline, 5, foamy_fn=lambda p, u, l: clamp(0.52 + 0.45 * abs(u) + 0.35 * (l / max(1.0, drop))), speed_fn=lambda p: 1.0)
        for k in range(10):
            lump(props, put((random.uniform(-width * 0.65, width * 0.65), -drop + 0.25, 2.8 + random.uniform(-0.6, 0.7))),
                 random.uniform(0.35, 0.75), FOAM, squash=0.58, n=7, bevel=0, ao=0.06, jitter=0.03)


lay_ground()
lay_far_horizon_and_capital()
lay_flagstones_and_bridge_masonry()
lay_walls_rocks_and_aqueducts()
lay_plants_and_petals()
lay_river_and_waterfalls()

modules = [ground, props, plants, water]
objects = export(ROOT / "FBX", modules)

up_area = sum(p.area * (1 if p.normal.z > 0 else -1) for p in objects["AW_SculptedGround"].data.polygons if abs(p.normal.z) > 0.7)
assert up_area > 5000, f"AW_SculptedGround faces should face up, got {up_area}"
print("AWAKENING_LAND", {m.name: m.tris() for m in modules}, "total", sum(m.tris() for m in modules), "digest", digest(modules), "up_area", round(up_area, 1))

bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "AwakeningLand.blend"), compress=True)
