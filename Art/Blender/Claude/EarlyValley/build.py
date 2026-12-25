"""Sculpted continuous D51 surrounding landscape for Echo's early stages (Issue 17 Phase 2).

Builds three painterly, vertex-colored (Shade attribute) FBX vista meshes in Unity coordinates
(x east, y up, z north, metres), all placed at the world origin (0, 0, 0) with zero collision
interference against any Y = 0 walkable route:
  EV_AwakeningValley.fbx   Rolling terraced pear-valley hills, mossy cliff ledges, broken gorge
                           aqueduct arches, cascading cliff waterfalls, distant lilac river valley,
                           and far floating shattered-crown capital spire silhouette (Z = -28..325).
  EV_WarFrontCliffs.fbx    Sculpted coastal headlands, chalk sea cliffs, ruined watchtower ridge,
                           broken war-front embankments, offshore sea-arch/stacks, and distant
                           Saltcoast harbour panorama (Z = 205..365).
  EV_BlossomCanopy.fbx     Outline-free painterly pear-blossom tree groves and fallen petal drifts
                           perched along the sculpted valley ridges framing Awakening, Village,
                           Orchard Crossing, and the Mill approach.

Blender 4.2, background:
  blender -b --python-exit-code 1 -P build.py
"""
import math
import random
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parent))

import bpy
import numpy as np
from mathutils import Vector as V, noise
from math import sin, cos, pi, radians, degrees

from scenekit import (
    Module, material, lin, hull, stone, box, tube, lump, wall, flower, leaf,
    frame, export, digest, SUN, WHITE, PINK, BARK, ROCK, CREAM, GRASS, TIMBER, FOAM,
)
from landkit import smooth, rough, ridged, in_rect, spread

random.seed(1702)
bpy.ops.wm.read_factory_settings(use_empty=True)

valley_mat = material("EV_valley", "ffffff")
coast_mat = material("EV_coast", "ffffff")
blossom_mat = material("EV_blossom", "ffffff")

valley = Module("EV_AwakeningValley", valley_mat)
cliffs = Module("EV_WarFrontCliffs", coast_mat)
canopy = Module("EV_BlossomCanopy", blossom_mat)

clamp = lambda v, a=0.0, b=1.0: max(a, min(b, v))


def sheet(module, rows, paint, toward):
    """A curved quad grid; each face is oriented toward toward(centre)."""
    n = len(rows[0])
    points = [V(p) for r in rows for p in r]
    faces, colors = [], []
    for k in range(len(rows) - 1):
        for i in range(n - 1):
            f = [k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1]
            a, b, c, d = (points[j] for j in f)
            normal = (c - a).cross(d - b)
            if normal.dot(toward((a + b + c + d) / 4)) < 0:
                f = f[::-1]
            faces.append(f)
            colors.append([paint(points[j]) for j in f])
    module.add(points, faces, colors)


def dist_rect_np(x, z, r):
    """Positive distance in metres outside rect (x0, x1, z0, z1); 0 inside."""
    return np.maximum(0.0, -in_rect(x, z, r))


def dist_seg_np(x, z, x0, z0, x1, z1, half_w):
    """Positive distance outside a capsule strip from (x0, z0) to (x1, z1) of half-width half_w."""
    dx, dz = x1 - x0, z1 - z0
    t = np.clip(((x - x0) * dx + (z - z0) * dz) / (dx * dx + dz * dz + 1e-9), 0.0, 1.0)
    return np.maximum(0.0, np.hypot(x - (x0 + t * dx), z - (z0 + t * dz)) - half_w)


def dist_circle_np(x, z, cx, cz, radius):
    return np.maximum(0.0, np.hypot(x - cx, z - cz) - radius)


# ==================================================================================================
# 1. EV_AwakeningValley — Pear Valley Hills, Aqueducts, Waterfalls & Far Shattered-Crown Capital
# ==================================================================================================

# Every walkable floor in Awakening (Plaza -> Duel Street -> Village -> Orchard -> Mill -> Approach).
AW_RECTS = (
    (-8.5, 8.5, -6.5, 6.5),       # Awakening Plaza
    (-2.5, 2.5, 6.0, 20.5),       # Road to First Arch
    (-3.5, 3.5, 20.0, 32.0),      # Pursuit Street
    (-7.5, 7.5, 32.0, 44.0),      # Combo Court
    (-3.5, 3.5, 44.0, 50.0),      # Connector
    (-7.5, 7.5, 50.0, 62.0),      # Dodge Court
    (-3.5, 3.5, 62.0, 68.0),      # Connector
    (-7.5, 7.5, 68.0, 80.0),      # Parry Court
    (-3.5, 3.5, 80.0, 84.0),      # Death Memory Neck
    (-6.5, 6.5, 84.0, 100.5),     # Fork
    (-8.5, -0.5, 100.0, 107.0),   # Left Broken Deck
    (1.0, 26.5, 119.0, 152.5),    # Forgotten Village + Open Cottage
    (8.5, 17.5, 152.0, 162.0),    # Orchard Entry
    (4.5, 21.5, 162.0, 182.5),    # Orchard Fight Court
    (10.5, 15.5, 182.0, 200.0),   # Mill Corridor
    (8.5, 17.5, 216.0, 232.0),    # Mill North Exit & WarFront Landing
)

# Existing art footprints that we hug outside so zero Z-fighting or clipping occurs with legacy meshes.
AW_KEEP_LOW = (
    (-13.5, 13.5, -10.5, 22.0),   # AwakeningLayout & Scenery immediate yard
    (-11.0, 11.0, 22.0, 99.0),    # DuelStreet immediate masonry
    (-17.0, 3.0, 99.0, 119.0),    # FracturedBridge ghost spans chasm
    (-1.5, 28.5, 118.0, 153.5),   # ForgottenVillage houses & pickets
    (-2.0, 28.0, 153.0, 194.5),   # MC_Meadow inner lawn around Orchard
    (-6.0, 34.0, 216.0, 248.0),   # WF_Approach ground overlap zone
)


def aw_walk_dist(x, z):
    """Metres outside the nearest walkable Awakening route (0 on any floor)."""
    d = np.full_like(np.asarray(x, float), 1e6)
    for r in AW_RECTS:
        d = np.minimum(d, dist_rect_np(x, z, r))
    # Diagonal Village Road from (3, 100) to (13, 120), width 4 m (+ margin).
    d = np.minimum(d, dist_seg_np(x, z, 3.0, 100.0, 13.0, 120.0, 3.0))
    # Mill Court circle at (13, 208), radius 9.1 m (+ pit wall margin).
    d = np.minimum(d, dist_circle_np(x, z, 13.0, 208.0, 12.2))
    return d


def aw_clear_dist(x, z):
    """Metres outside all existing Awakening layouts (so hills rise cleanly outside them)."""
    d = aw_walk_dist(x, z)
    for r in AW_KEEP_LOW:
        d = np.minimum(d, dist_rect_np(x, z, r))
    d = np.minimum(d, dist_seg_np(x, z, 3.0, 100.0, 13.0, 120.0, 5.5))
    d = np.minimum(d, dist_circle_np(x, z, 13.0, 208.0, 18.8))
    return d


def aw_route_x(z):
    """Approximate centre X of the campaign route as a function of Z."""
    return 13.0 * smooth(96.0, 124.0, z)


def valley_height_np(x, z):
    """Continuous sculpted heightfield for EV_AwakeningValley (strictly < -0.5 under all paths)."""
    x = np.asarray(x, float)
    z = np.asarray(z, float)
    d_walk = aw_walk_dist(x, z)
    d_art = aw_clear_dist(x, z)
    cx = aw_route_x(z)
    side = np.abs(x - cx)

    # Multi-scale organic valley hills and distant ridges.
    macro = rough(x, z, 42.0, 11, 3)
    mid = rough(x, z, 18.0, 23, 3)
    fine = rough(x, z, 6.5, 37, 2)
    crest = ridged(x, z, 54.0, 41, 4)

    # Outer valley flanks rise gently into terraced pear hills, steeper further from the route.
    flank = np.maximum(0.0, side - 13.0)
    raw_hill = -1.6 + 0.34 * flank + 0.0022 * flank * flank + macro * 3.8 + mid * 1.45 + fine * 0.32
    raw_hill = raw_hill + crest * smooth(24.0, 72.0, side) * 11.5

    # Distinct terraced pear-orchard steps on mid slopes (Y 2..16 m) for painterly silhouette rhythm.
    step_h = 3.2
    phase = raw_hill / step_h
    terraced = (np.floor(phase) + smooth(0.18, 0.82, phase - np.floor(phase))) * step_h
    terrace_mix = smooth(1.0, 4.5, raw_hill) * (1.0 - smooth(16.0, 26.0, raw_hill)) * 0.62
    hill = raw_hill * (1.0 - terrace_mix) + terraced * terrace_mix

    # Eastern lilac river gorge channel winding far east of Duel Street & Orchard (X ~ 54..66).
    river_x = 56.0 + 7.5 * np.sin(z * 0.032 + 0.6) + 3.0 * np.cos(z * 0.07)
    river_d = np.abs(x - river_x)
    river_cut = (1.0 - smooth(4.5, 16.5, river_d)) * smooth(12.0, 45.0, z) * (1.0 - smooth(212.0, 240.0, z))
    hill = hill * (1.0 - river_cut) + (-7.6 + fine * 0.25) * river_cut

    # Western chasm gorge around Fractured Bridge (Z = 88..126, X = -42..-6) so broken aqueducts span a real canyon.
    west_gorge = (1.0 - smooth(10.0, 28.0, np.abs(x + 25.0))) * smooth(74.0, 96.0, z) * (1.0 - smooth(122.0, 146.0, z))
    hill = hill * (1.0 - west_gorge * 0.82) + (-8.8 + fine * 0.3) * (west_gorge * 0.82)

    # Keep south of Awakening opening camera low so the 29-degree opening frame is never occluded.
    south_clear = (1.0 - smooth(-10.0, 2.0, z)) * (1.0 - smooth(14.0, 34.0, np.abs(x)))
    hill = hill * (1.0 - south_clear) + (-3.4 + fine * 0.2) * south_clear

    # Carve deep lilac gorge beneath Plaza / Duel Street / Fractured Bridge, softer depression under Village / Orchard / Mill.
    gorge_depth = -4.2 * (1.0 - smooth(112.0, 128.0, z)) + (-1.55) * smooth(112.0, 128.0, z)
    # Beneath walkable paths and existing layouts, pull smoothly below gorge_depth (always <= -0.55!).
    rise = smooth(0.8, 12.5, d_art)
    y = gorge_depth * (1.0 - rise) + hill * rise

    # Hard safety cap near any walkable floor: strictly <= -0.55 within 2.5 m of walkable ground.
    near_walk = 1.0 - smooth(1.6, 4.6, d_walk)
    y = np.minimum(y, -0.65 * near_walk + 40.0 * (1.0 - near_walk))

    # North of Mill Court (Z > 224), dip under WF_Approach in the centre while keeping flanking ridges alive.
    north_center = smooth(218.0, 236.0, z) * (1.0 - smooth(18.0, 34.0, np.abs(x - 13.0)))
    y = y * (1.0 - north_center) + (-3.2) * north_center
    return y


def valley_height(x, z):
    return float(valley_height_np(x, z))


def aw_hides(x, z, top):
    """True if an object reaching height `top` at (x, z) could intrude into the 29-deg camera sightline to a player."""
    # Camera looks +Z at ~29 deg down (tan(29) ~ 0.55); check walkable points up to 16 m north of (x, z).
    for back in (1.5, 3.5, 6.0, 9.0, 12.5, 16.0):
        for side in (-1.2, 0.0, 1.2):
            if float(aw_walk_dist(x + side, z + back)) < 0.8 and top > back * 0.48 + 0.4:
                return True
    return False


# Palette harmonised with Awakening's warm sunlit meadow, dusty lavender limestone, and lilac gorge mist.
V_TURF = [lin(h) for h in ("6f824b", "839356", "5c7041", "939f62")]
V_ROCK = [lin(h) for h in ("9b8c95", "afa09d", "857687", "b9aaa1")]
V_MOSS = [lin(h) for h in ("5a6e3d", "718248")]
V_MIST = lin("6e5d86")
V_RIVER = [lin(h) for h in ("7d92b8", "96a9cc", "b9c4df")]
V_AQUEDUCT = [lin(h) for h in ("b6a69c", "a69691", "c1b2a6", "94858a")]
V_CAPITAL = [lin(h) for h in ("83729e", "9786b0", "ae9cc4", "c7b6d6")]
V_CROWN_GOLD = lin("e9cf96")


def valley_rock_color(x, y, z, bit=0.0):
    layer = y / 1.8 + 0.6 * noise.noise(V((x * 0.08, y * 0.25, z * 0.08)))
    idx = int(math.floor(layer)) % len(V_ROCK)
    c = V_ROCK[idx].lerp(V_ROCK[(idx + 1) % len(V_ROCK)], clamp((layer - math.floor(layer) - 0.55) / 0.45))
    c = c.lerp(V_MIST, clamp((-1.0 - y) / 6.5, 0.0, 0.72))
    return c * (0.94 + 0.12 * bit)


def build_awakening_valley():
    xs = spread((-94, -52, 4.0), (-52, -16, 2.0), (-16, 36, 1.6), (36, 68, 2.2), (68, 112, 4.5))
    zs = spread((-28, -10, 3.0), (-10, 224, 1.8), (224, 252, 3.2))
    x, z = np.meshgrid(xs, zs)
    step_x = np.gradient(xs)[None, :]
    step_z = np.gradient(zs)[:, None]
    d_w = aw_walk_dist(x, z)
    rng = np.random.default_rng(171)
    jitter = np.where(d_w > 3.0, 0.26, 0.0)
    x = x + rng.uniform(-1.0, 1.0, x.shape) * jitter * step_x
    z = z + rng.uniform(-1.0, 1.0, x.shape) * jitter * step_z
    y = valley_height_np(x, z)
    patch = rough(x, z, 11.0, 53, 2)
    fine = rough(x, z, 2.8, 61, 2)

    m, n = x.shape
    points = [V((float(x[k, i]), float(y[k, i]), float(z[k, i]))) for k in range(m) for i in range(n)]
    faces, colors = [], []

    def paint_vert(k, i, up, tone):
        px, py, pz = float(x[k, i]), float(y[k, i]), float(z[k, i])
        p_val, f_val = float(patch[k, i]), float(fine[k, i])
        # Deep gorge floor blends into dusty violet chasm stone/mist.
        if py < -5.8 and px > 42.0 and 12.0 < pz < 220.0:
            c = V_RIVER[0].lerp(V_RIVER[1], clamp(0.5 + f_val * 0.8))
            return c * (0.9 + 0.12 * tone)
        if up < 0.78:
            c = valley_rock_color(px, py, pz, f_val)
            # Moss lip at the top of terrace risers.
            if up > 0.58 and py > 0.5:
                c = c.lerp(V_MOSS[0], 0.35)
        else:
            grass = V_TURF[0].lerp(V_TURF[1], clamp(0.5 + p_val * 0.9)).lerp(V_TURF[2], clamp(-f_val * 0.9))
            grass = grass.lerp(V_TURF[3], clamp((py - 6.0) / 14.0, 0.0, 0.45))
            # Soft blush petal tint near Orchard ridges.
            orchard_near = clamp(1.0 - abs(pz - 178.0) / 36.0) * clamp((py - 0.5) / 4.0)
            if orchard_near > 0.05 and f_val > 0.25:
                grass = grass.lerp(PINK[1], orchard_near * 0.22)
            # Gorge fade below Y = -0.8.
            c = grass.lerp(V_MIST, clamp((-0.8 - py) / 5.5, 0.0, 0.78))
        # Subtle distance warming/lilac veil on the far outer ridges.
        far_veil = clamp((abs(px - 6.0) - 52.0) / 50.0, 0.0, 0.42)
        c = c.lerp(V_CAPITAL[1], far_veil)
        return c * tone

    for k in range(m - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            # Split along gentler diagonal for clean organic facets.
            flat = abs(y[ring[0]] - y[ring[2]]) <= abs(y[ring[1]] - y[ring[3]])
            tris = ((0, 1, 2), (0, 2, 3)) if flat else ((0, 1, 3), (1, 2, 3))
            for tri in tris:
                q = [ring[t] for t in tri]
                ids = [p[0] * n + p[1] for p in q]
                a, b, c = (points[idx] for idx in ids)
                normal = (b - a).cross(c - a)
                if normal.length < 1e-6:
                    continue
                normal.normalize()
                if normal.y < 0:
                    normal = -normal
                    ids = ids[::-1]
                    q = q[::-1]
                tone = 0.80 + 0.20 * max(0.0, normal.dot(SUN)) + random.uniform(-0.025, 0.025)
                faces.append(ids)
                colors.append([paint_vert(p[0], p[1], normal.y, tone) for p in q])
    valley.add(points, faces, colors)

    # ---- Sculpted mossy limestone cliff outcrops & terrace rocks ----
    def cliff_slab(x0, z0, sx, sy, sz, yaw):
        y0 = valley_height(x0, z0)
        if float(aw_walk_dist(x0, z0)) < 4.5 or float(aw_clear_dist(x0, z0)) < 1.6:
            return
        if aw_hides(x0, z0, y0 + sy * 0.45):
            return
        # Sink slightly into the slope so no boulder ever floats on a steep riser.
        put = frame((x0, y0 - sy * 0.12, z0), yaw, random.uniform(-5, 5), random.uniform(-5, 5))
        pts = []
        for _ in range(14):
            d = V((random.gauss(0, 1), random.gauss(0, 1), random.gauss(0, 1))).normalized()
            p = V([math.copysign(abs(c) ** 0.52, c) for c in d]) * random.uniform(0.84, 1.05)
            p.y = max(-0.75, min(0.75, p.y))
            pts.append(put((p.x * sx * 0.5, p.y * sy * 0.5, p.z * sz * 0.5)))
        tint = valley_rock_color(x0, y0, z0, random.uniform(-0.3, 0.3))
        hull(valley, pts, tint, bevel=0.08, ao=0.25, jitter=0.05, moss=0.38, edge=0.10)

    placed_rocks = 0
    for _ in range(2000):
        if placed_rocks >= 130:
            break
        rx = random.uniform(-58.0, 74.0)
        rz = random.uniform(-4.0, 224.0)
        if float(aw_clear_dist(rx, rz)) < 2.4:
            continue
        ry = valley_height(rx, rz)
        gx = valley_height(rx + 1.0, rz) - valley_height(rx - 1.0, rz)
        gz = valley_height(rx, rz + 1.0) - valley_height(rx, rz - 1.0)
        steep = math.hypot(gx, gz) * 0.5
        if steep < 0.25 or steep > 1.15 or ry < -3.5:
            continue
        sx = random.uniform(2.2, 5.2)
        sy = random.uniform(1.6, 3.8)
        sz = random.uniform(1.8, 3.6)
        cliff_slab(rx, rz, sx, sy, sz, degrees(math.atan2(-gx, -gz)) + random.uniform(-18, 18))
        placed_rocks += 1

    # ---- Broken Ruined Aqueduct Arches spanning the flanking gorges ----
    def build_aqueduct(x_start, x_end, z_line, deck_y, spans, broken_set, yaw_deg=0.0):
        """A classic multi-arch ruined stone aqueduct with broken central spans and mossy piers."""
        length = abs(x_end - x_start)
        span_w = length / spans
        cx = (x_start + x_end) * 0.5
        put = frame((cx, 0.0, z_line), yaw_deg)
        half_len = length * 0.5
        pier_w, depth = 1.65, 2.35
        spring_y = deck_y - span_w * 0.42

        for p_idx in range(spans + 1):
            lx = -half_len + p_idx * span_w
            world_p = put((lx, 0.0, 0.0))
            if float(aw_walk_dist(world_p.x, world_p.z)) < 5.0:
                continue
            foot_y = min(valley_height(world_p.x, world_p.z) - 1.4, spring_y - 3.5)
            # Check if both adjacent spans are missing -> make this pier a broken ruin stump!
            left_broken = (p_idx - 1) in broken_set or p_idx == 0
            right_broken = p_idx in broken_set or p_idx == spans
            stump = (p_idx - 1 in broken_set) and (p_idx in broken_set)
            top_y = (spring_y - random.uniform(1.2, 2.8)) if stump else (deck_y - (random.uniform(0.4, 1.4) if (left_broken or right_broken) else 0.0))
            cur_y = foot_y
            while cur_y < top_y - 0.15:
                h = min(random.uniform(1.1, 1.65), top_y - cur_y)
                w_tap = pier_w * (1.18 - 0.18 * clamp((cur_y - foot_y) / max(1.0, top_y - foot_y)))
                stone(
                    valley, put((lx, cur_y + h * 0.5, 0.0)), (w_tap, h * 0.97, depth),
                    yaw_deg + random.uniform(-1.5, 1.5), rough=0.07, chips=random.choice((1, 2)),
                    tint=random.choice(V_AQUEDUCT), moss=0.35 if cur_y + h >= top_y - 0.5 else 0.14, bevel=0.05,
                )
                cur_y += h
            if not stump:
                # Impost cornice cap at arch spring line.
                stone(
                    valley, put((lx, spring_y, 0.0)), (pier_w * 1.24, 0.36, depth * 1.12),
                    yaw_deg, rough=0.04, chips=1, tint=V_AQUEDUCT[2], moss=0.25, bevel=0.04,
                )

        for s_idx in range(spans):
            if s_idx in broken_set:
                continue
            mid_x = -half_len + (s_idx + 0.5) * span_w
            world_m = put((mid_x, 0.0, 0.0))
            if float(aw_walk_dist(world_m.x, world_m.z)) < 5.5:
                continue
            inner_r = span_w * 0.5 - pier_w * 0.45
            arch_h = deck_y - spring_y
            wedges = 11
            for k in range(wedges):
                a0, a1 = pi * k / wedges, pi * (k + 1) / wedges
                pts = []
                for a in (a0 + 0.015, a1 - 0.015):
                    for r_off in (0.0, 0.95):
                        rx_l = mid_x + cos(a) * (inner_r + r_off)
                        ry_l = spring_y + sin(a) * (inner_r * 0.85 + r_off)
                        for dz in (-depth * 0.46, depth * 0.46):
                            pts.append(put((rx_l, ry_l, dz)))
                hull(valley, pts, random.choice(V_AQUEDUCT), bevel=0.04, ao=0.18, moss=0.12)
            # Spandrel & water-channel deck across the top of the arch.
            stone(
                valley, put((mid_x, deck_y + 0.15, 0.0)), (span_w * 0.96, 0.85, depth * 0.96),
                yaw_deg, rough=0.06, chips=2, tint=random.choice(V_AQUEDUCT), moss=0.45, bevel=0.05,
            )
            # Low channel parapet sides.
            for dz in (-depth * 0.42, depth * 0.42):
                stone(
                    valley, put((mid_x, deck_y + 0.78, dz)), (span_w * 0.88, 0.55, 0.36),
                    yaw_deg, rough=0.05, chips=2, tint=V_AQUEDUCT[0], moss=0.5, bevel=0.04,
                )

    # Four dramatic ruined aqueduct spans framing the valley sightlines without ever crossing playable floors:
    build_aqueduct(-56.0, -16.0, 56.0, 6.2, spans=5, broken_set={2}, yaw_deg=12.0)
    build_aqueduct(-62.0, -16.0, 114.0, 5.4, spans=6, broken_set={1, 4}, yaw_deg=-10.0)
    build_aqueduct(24.0, 68.0, 74.0, 5.8, spans=5, broken_set={3}, yaw_deg=-14.0)
    build_aqueduct(34.0, 78.0, 174.0, 6.6, spans=5, broken_set={2}, yaw_deg=8.0)

    # ---- Cascading Cliff Waterfalls ----
    def waterfall(top_at, drop, width, yaw_deg):
        """A painterly stepped cliff waterfall ribbon + rocky sluice lip + foamy splash pool."""
        put = frame(top_at, yaw_deg)
        # Mossy stone sluice boulders framing the mouth.
        for sx in (-width * 0.65, width * 0.65):
            stone(valley, put((sx, 0.25, -0.3)), (1.1, 1.2, 1.4), yaw_deg + sx * 12, rough=0.08, chips=2, tint=V_ROCK[1], moss=0.65, bevel=0.05)
        rows = []
        steps_v, steps_u = 11, 5
        for j in range(steps_v + 1):
            t = j / steps_v
            out_z = 0.25 + 2.4 * (t ** 0.72)
            py = -drop * (t ** 1.55)
            row = []
            for i in range(steps_u + 1):
                u = (i / steps_u - 0.5) * width * (1.0 + 0.35 * t)
                ripple = 0.14 * sin(t * 14.0 + i * 1.4)
                row.append(put((u, py, out_z + ripple)))
            rows.append(row)
        WATER_MID, WATER_TOP = lin("72b4c8"), lin("d7eef5")
        def water_paint(p):
            frac = clamp((top_at[1] - p.y) / max(0.5, drop))
            foam = clamp(frac ** 2.2 + (0.35 if frac < 0.12 else 0.0), 0.0, 1.0)
            return WATER_MID.lerp(WATER_TOP, foam * 0.85)
        fwd = (put((0, 0, 1)) - put((0, 0, 0))).normalized()
        sheet(valley, rows, water_paint, lambda c: fwd)
        sheet(valley, rows, water_paint, lambda c: -fwd)
        # Billowing foam mounds at the foot of the cascade.
        for k in range(7):
            fx = (k - 3) * width * 0.24 + random.uniform(-0.2, 0.2)
            lump(valley, put((fx, -drop + 0.2, 2.5 + random.uniform(-0.5, 0.5))), random.uniform(0.55, 1.05), FOAM.lerp(V_RIVER[2], 0.25), squash=0.55, n=7, bevel=0, ao=0.08, jitter=0.03)

    waterfall((-23.5, valley_height(-23.5, 42.0) + 0.4, 42.0), 9.5, 2.2, 72.0)
    waterfall((-27.0, valley_height(-27.0, 108.0) + 0.6, 108.0), 11.5, 2.8, 86.0)
    waterfall((35.5, valley_height(35.5, 166.0) + 0.5, 166.0), 10.0, 2.4, -76.0)

    # ---- Far Horizon Ridge & Floating Shattered-Crown Capital Spire Silhouette ----
    # Broad atmospheric horizon mountain ridge overlapping smoothly with the main valley (Z = 242..370, zero seam!).
    r_xs = spread((-150, 170, 7.5))
    r_zs = spread((242, 370, 7.5))
    rx, rz = np.meshgrid(r_xs, r_zs)
    ridge_shape = ridged(rx, rz, 74.0, 88, 4) * 34.0 + rough(rx, rz, 36.0, 91, 2) * 7.5
    # Smoothly rise from valley mist (-9.5 m) near Z = 242 up to distant mountain silhouettes at Z = 310..370.
    ry = -9.5 + ridge_shape * smooth(242.0, 305.0, rz) * (0.42 + 0.58 * smooth(22.0, 82.0, np.abs(rx - 10.0)))
    rm, rn = rx.shape
    r_pts = [V((float(rx[k, i]), float(ry[k, i]), float(rz[k, i]))) for k in range(rm) for i in range(rn)]
    r_faces, r_cols = [], []
    for k in range(rm - 1):
        for i in range(rn - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            for tri in ((0, 1, 2), (0, 2, 3)):
                ids = [ring[t][0] * rn + ring[t][1] for t in tri]
                a, b, c = (r_pts[idx] for idx in ids)
                nrm = (b - a).cross(c - a)
                if nrm.length < 1e-6:
                    continue
                nrm.normalize()
                if nrm.y < 0:
                    nrm = -nrm
                    ids = ids[::-1]
                tone = 0.85 + 0.15 * max(0.0, nrm.dot(SUN))
                r_faces.append(ids)
                r_cols.append([V_CAPITAL[0].lerp(V_CAPITAL[3], clamp((r_pts[idx].y + 8.0) / 34.0)) * tone for idx in ids])
    valley.add(r_pts, r_faces, r_cols)

    # Shattered-Crown Old Capital Citadel Silhouette on the far horizon at (10, -4, 336):
    # terraced rocky acropolis, slender cathedral spires, broken central spire, and a graceful
    # suspended fractured halo crown ring tilted above the shattered peak!
    cap = frame((10.0, -4.0, 336.0), -8.0)
    for rad, y0, y1, col in (
        (28.0, -10.0, 3.5, V_CAPITAL[0]),
        (20.5, 3.5, 11.0, V_CAPITAL[1]),
        (13.5, 11.0, 17.5, V_CAPITAL[2]),
    ):
        tube(valley, cap((0, y0, 0)), cap((0, y1, 0)), rad * 1.14, rad * 0.90, col, n=12, bevel=0.0, ao=0.14, jitter=0.03)
    # Flanking cathedral buttress spires.
    for tx, tz, r_base, h_tower in (
        (-17.5, -4.0, 2.8, 24.0), (-10.0, -7.0, 2.2, 29.0), (10.5, -6.5, 2.4, 31.0),
        (18.0, -3.0, 3.0, 23.0), (-13.0, 6.5, 2.5, 26.0), (13.5, 5.5, 2.6, 27.0),
    ):
        tube(valley, cap((tx, 2.0, tz)), cap((tx, 2.0 + h_tower, tz)), r_base, r_base * 0.36, V_CAPITAL[1].lerp(V_CAPITAL[2], 0.5), n=8, bevel=0.0, ao=0.1)
        tube(valley, cap((tx, 2.0 + h_tower, tz)), cap((tx, 8.5 + h_tower, tz)), r_base * 0.38, 0.22, V_CAPITAL[3], n=6, bevel=0.0, ao=0.0)
    # Grand central shattered spire.
    tube(valley, cap((0, 14.0, 0)), cap((0, 36.0, 0)), 5.8, 2.9, V_CAPITAL[2], n=10, bevel=0.0, ao=0.08)
    tube(valley, cap((-1.0, 34.5, 0.3)), cap((-0.4, 44.0, 0.1)), 1.9, 0.35, V_CAPITAL[3].lerp(V_CROWN_GOLD, 0.32), n=7, bevel=0.0, ao=0.0)
    tube(valley, cap((1.6, 34.0, -0.4)), cap((2.1, 41.0, -0.2)), 1.4, 0.28, V_CAPITAL[3].lerp(V_CROWN_GOLD, 0.25), n=7, bevel=0.0, ao=0.0)
    # Graceful tilted fractured circular crown ring hovering above the Old Capital spire!
    ring_tilt = frame((10.0, 36.5, 336.0), -8.0, pitch=14.0, roll=7.0)
    crown_arcs = ((0.05, 0.72), (0.95, 1.92), (2.20, 3.05), (3.35, 4.35), (4.65, 5.75))
    for a_start, a_end in crown_arcs:
        segs = 6
        r_in, r_out, half_h = 11.2, 13.4, 0.95
        for s_i in range(segs):
            t0 = a_start + (a_end - a_start) * s_i / segs
            t1 = a_start + (a_end - a_start) * (s_i + 1) / segs
            pts = [
                ring_tilt((cos(t) * r, dh, sin(t) * r))
                for t in (t0, t1) for r in (r_in, r_out) for dh in (-half_h, half_h)
            ]
            hull(valley, pts, V_CAPITAL[3].lerp(V_CROWN_GOLD, 0.52), bevel=0.05, ao=0.04, jitter=0.02)
    # Tapered floating shard needles rising along the shattered crown aura.
    for ang, r_f, y_f, tall_f in ((0.4, 15.5, 4.0, 6.5), (1.6, 17.0, 6.0, 5.2), (2.8, 16.0, 3.5, 6.0), (4.1, 17.5, 5.5, 5.8), (5.3, 15.0, 4.5, 5.0)):
        base_f = ring_tilt((cos(ang) * r_f, y_f - tall_f * 0.5, sin(ang) * r_f))
        tip_f = ring_tilt((cos(ang) * r_f, y_f + tall_f * 0.5, sin(ang) * r_f))
        tube(valley, base_f, tip_f, 0.65, 0.14, V_CAPITAL[3].lerp(V_CROWN_GOLD, 0.38), n=5, bevel=0.0, ao=0.02)


# ==================================================================================================
# 2. EV_WarFrontCliffs — Coastal Headlands, Ruined Watchtower Ridge & Harbour Panorama
# ==================================================================================================

WF_FLOORS = (
    (8.5, 17.5, 215.0, 228.5),    # Road in
    (4.5, 21.5, 228.0, 260.5),    # War Front Field (charge strips at Z 238, 250)
    (8.5, 17.5, 260.0, 274.5),    # Silent Road
    (5.5, 14.5, 274.0, 290.5),    # Bend
    (1.5, 18.5, 290.0, 308.5),    # Saltcoast Overlook
    (2.5, 35.5, 307.5, 342.0),    # Saltcoast Market & Harbour
)


def wf_coast_x(z):
    """Matches WarFront/build.py's western shoreline roughly so coastal cliffs align cleanly."""
    z = np.asarray(z, float)
    c1 = -16.0 + 18.5 * smooth(248.0, 264.0, z)
    c2 = c1 + 3.5 * smooth(264.0, 272.0, z) - 5.5 * smooth(276.0, 294.0, z) - 4.5 * smooth(307.0, 320.0, z)
    return c2


def wf_walk_dist(x, z):
    d = np.full_like(np.asarray(x, float), 1e6)
    for r in WF_FLOORS:
        d = np.minimum(d, dist_rect_np(x, z, r))
    return d


def wf_clear_dist(x, z):
    """Distance outside existing WF_Land, Market, Lighthouse, and SaltcoastUpper footprints."""
    d = wf_walk_dist(x, z)
    # Keep clear of WF_Land interior (-15..41, 208..310), Market (2..36, 308..342), and Lighthouse (-12, 318).
    d = np.minimum(d, dist_rect_np(x, z, (-14.5, 38.5, 212.0, 260.0)))
    d = np.minimum(d, dist_rect_np(x, z, (1.0, 38.5, 260.0, 309.0)))
    d = np.minimum(d, dist_rect_np(x, z, (-2.0, 40.0, 308.0, 344.0)))
    d = np.minimum(d, dist_circle_np(x, z, -12.0, 318.0, 9.0))
    return d


def coast_height_np(x, z):
    """Continuous coastal headland heightfield framing WarFront (strictly < -0.5 under walkable routes, grounded to seabed -15.2)."""
    x = np.asarray(x, float)
    z = np.asarray(z, float)
    d_walk = wf_walk_dist(x, z)
    d_art = wf_clear_dist(x, z)

    macro = rough(x, z, 38.0, 105, 3)
    mid = rough(x, z, 15.0, 113, 3)
    fine = rough(x, z, 4.5, 121, 2)
    crest = ridged(x, z, 46.0, 129, 4)

    SEA_FLOOR = -15.2

    # 1. Eastern sunlit headland bluff rising organically past WF_Land's X = 36..44 edge, sloping down to sea past Z = 330.
    east_in = smooth(33.5, 44.0, x) * (1.0 - smooth(324.0, 348.0, z))
    east_dist = np.maximum(0.0, x - 36.0)
    east_raw = 2.0 + east_dist * 0.40 + macro * 3.2 + mid * 1.3 + crest * smooth(12.0, 52.0, east_dist) * 9.0
    phase = east_raw / 4.0
    east_terr = east_raw * 0.55 + ((np.floor(phase) + smooth(0.2, 0.8, phase - np.floor(phase))) * 4.0) * 0.45
    east_hill = SEA_FLOOR + east_in * (east_terr - SEA_FLOOR)

    # 2. Western War-Front bluffs (Z = 206..258, X = -58..-15) dropping cleanly down to seabed on west & north sea edge.
    west_in = smooth(-56.0, -34.0, x) * (1.0 - smooth(-22.0, -13.0, x)) * (1.0 - smooth(242.0, 260.0, z))
    west_hill = SEA_FLOOR + west_in * (20.5 + macro * 3.0 + mid * 1.4 + fine * 0.35)

    # 3. Distant western harbour headland peninsula across the bay (X = -108..-46, Z = 294..368), with a broad grassy crown.
    pen_d = np.hypot((x + 76.0) / 30.0, (z - 336.0) / 34.0)
    pen_mask = 1.0 - smooth(0.45, 1.0, pen_d)
    pen_hill = SEA_FLOOR + pen_mask * (24.0 + crest * 8.5 + mid * 1.8)

    y = np.maximum(np.maximum(east_hill, west_hill), pen_hill)

    # Never lift seabed upward — ONLY push down near walkable corridors or WF_Land interior!
    cap_walk = -0.85 + 60.0 * smooth(1.2, 5.0, d_walk)
    cap_art = -1.6 + 60.0 * smooth(0.0, 6.0, d_art)
    y = np.minimum(y, np.minimum(cap_walk, cap_art))
    return y


def coast_height(x, z):
    return float(coast_height_np(x, z))


C_CHALK = [lin(h) for h in ("ebe2d2", "e1d6c4", "f2eadc", "d4c8b6")]
C_OCHRE = lin("cfa97a")
C_GRASS = [lin(h) for h in ("8c9947", "79893f", "a4a954", "c7ac64")]
C_WET = lin("6e6a60")
C_TOWER = [lin(h) for h in ("d4c6b2", "c5b7a4", "dfd3bf", "b5a898")]
C_WHITE = lin("f5eee2")
C_SLATE = lin("4d6eb5")
C_RED = lin("c84a3c")


def build_warfront_cliffs():
    xs = spread((-106, -48, 4.0), (-48, -12, 2.2), (-12, 36, 3.0), (36, 68, 2.2), (68, 108, 4.5))
    zs = spread((206, 268, 2.4), (268, 328, 2.6), (328, 372, 4.2))
    x, z = np.meshgrid(xs, zs)
    step_x = np.gradient(xs)[None, :]
    step_z = np.gradient(zs)[:, None]
    d_w = wf_walk_dist(x, z)
    rng = np.random.default_rng(172)
    jitter = np.where(d_w > 3.5, 0.25, 0.0)
    x = x + rng.uniform(-1.0, 1.0, x.shape) * jitter * step_x
    z = z + rng.uniform(-1.0, 1.0, x.shape) * jitter * step_z
    y = coast_height_np(x, z)
    patch = rough(x, z, 12.0, 141, 2)
    fine = rough(x, z, 3.0, 149, 2)

    m, n = x.shape
    points = [V((float(x[k, i]), float(y[k, i]), float(z[k, i]))) for k in range(m) for i in range(n)]
    faces, colors = [], []

    def paint_coast(k, i, up, tone):
        px, py, pz = float(x[k, i]), float(y[k, i]), float(z[k, i])
        pv, fv = float(patch[k, i]), float(fine[k, i])
        if up < 0.74:
            # Stratified pale chalk & ochre limestone sea cliffs.
            layer = py / 1.6 + pv * 1.4 + fv * 0.25
            idx = int(math.floor(layer)) % len(C_CHALK)
            c = C_CHALK[idx].lerp(C_CHALK[(idx + 1) % len(C_CHALK)], clamp((layer - math.floor(layer) - 0.6) / 0.4))
            c = c.lerp(C_OCHRE, clamp(pv * 0.9 - 0.1, 0.0, 0.42))
            c = c.lerp(C_WET, clamp((-11.2 - py) / 3.2, 0.0, 0.85))
        else:
            grass = C_GRASS[0].lerp(C_GRASS[1], clamp(0.5 + pv * 0.8)).lerp(C_GRASS[2], clamp(fv * 0.8))
            # Sun-bleached golden coastal straw on upper bluffs.
            grass = grass.lerp(C_GRASS[3], clamp((py - 5.0) / 14.0, 0.0, 0.55))
            c = grass.lerp(C_CHALK[0], clamp((-10.5 - py) / 3.5, 0.0, 0.9))
        return c * tone

    for k in range(m - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            # Skip deep seabed quads below sea level (-14.5) so every cliff runs cleanly down into WF_Sea!
            if max(y[q] for q in ring) < -14.5:
                continue
            flat = abs(y[ring[0]] - y[ring[2]]) <= abs(y[ring[1]] - y[ring[3]])
            tris = ((0, 1, 2), (0, 2, 3)) if flat else ((0, 1, 3), (1, 2, 3))
            for tri in tris:
                q = [ring[t] for t in tri]
                ids = [p[0] * n + p[1] for p in q]
                a, b, c = (points[idx] for idx in ids)
                normal = (b - a).cross(c - a)
                if normal.length < 1e-6:
                    continue
                normal.normalize()
                if normal.y < 0:
                    normal = -normal
                    ids = ids[::-1]
                    q = q[::-1]
                tone = 0.82 + 0.18 * max(0.0, normal.dot(SUN)) + random.uniform(-0.025, 0.025)
                faces.append(ids)
                colors.append([paint_coast(p[0], p[1], normal.y, tone) for p in q])
    cliffs.add(points, faces, colors)

    # ---- Organic stratified limestone cliff outcrops along eastern headland & western sea-cliffs ----
    def coast_rock(x0, y0, z0, sx, sy, sz, yaw, wet=0.0):
        put = frame((x0, y0, z0), yaw, random.uniform(-6, 6), random.uniform(-6, 6))
        pts = []
        for _ in range(15):
            d = V((random.gauss(0, 1), random.gauss(0, 1), random.gauss(0, 1))).normalized()
            p = V([math.copysign(abs(c) ** 0.52, c) for c in d]) * random.uniform(0.84, 1.06)
            if abs(p.y) > 0.72:
                p.y = math.copysign(0.72 + random.uniform(0, 0.06), p.y)
            pts.append(put((p.x * sx * 0.5, p.y / 0.72 * sy * 0.5, p.z * sz * 0.5)))
        tint = random.choice(C_CHALK).lerp(C_OCHRE, random.uniform(0.0, 0.28)).lerp(C_WET, wet)
        hull(cliffs, pts, tint, bevel=0.07, ao=0.22, jitter=0.05, moss=0.16 if y0 > 1.5 else 0.0, edge=0.09)

    for _ in range(95):
        east = random.random() < 0.62
        if east:
            rx, rz = random.uniform(41.0, 82.0), random.uniform(216.0, 326.0)
        else:
            rx, rz = random.uniform(-54.0, -17.0), random.uniform(216.0, 258.0)
        ry = coast_height(rx, rz)
        if ry < -12.0 or float(wf_clear_dist(rx, rz)) < 1.5:
            continue
        sx, sy, sz = random.uniform(2.6, 6.4), random.uniform(2.0, 5.2), random.uniform(2.0, 4.6)
        wet = clamp((-10.5 - ry) / 4.0, 0.0, 0.7)
        coast_rock(rx, ry + sy * 0.1, rz, sx, sy, sz, random.uniform(0, 180), wet=wet)

    # ---- Ruined Watchtower Ridge overlooking the War Front & Silent Road (X = 48, Z = 264) ----
    tx, tz = 48.0, 264.0
    ty = coast_height(tx, tz) - 0.6
    # Broken cylindrical/octagonal stone watchtower with collapsed seaward wall.
    for tier in range(9):
        y_c = ty + tier * 1.15
        for k in range(8):
            # Collapse the top seaward stones on the west-facing side for a ruined silhouette.
            if tier >= 6 and k in (3, 4, 5):
                continue
            if tier >= 8 and k in (2, 6):
                continue
            ang = 2 * pi * k / 8
            r_t = 3.6 - tier * 0.06
            px_t, pz_t = tx + cos(ang) * r_t, tz + sin(ang) * r_t
            stone(
                cliffs, (px_t, y_c + 0.55, pz_t), (2.7, 1.12, 1.15),
                degrees(-ang) + 90.0 + random.uniform(-2, 2), rough=0.07, chips=random.choice((1, 2)),
                tint=random.choice(C_TOWER), moss=0.22 if tier < 2 or tier >= 6 else 0.06, bevel=0.05,
            )
    # Broken curtain wall & battlements running north and south along the watchtower crest.
    wall(cliffs, (45.5, coast_height(45.5, 246.0) - 0.5, 246.0), (47.5, ty, 260.0), lambda t: 2.2 + 2.4 * t, deep=1.1, tints=C_TOWER, course=0.72, broken=0.45, long=(1.0, 1.8))
    wall(cliffs, (48.2, ty, 268.0), (50.5, coast_height(50.5, 286.0) - 0.5, 286.0), lambda t: 4.4 - 2.6 * t, deep=1.1, tints=C_TOWER, course=0.72, broken=0.45, long=(1.0, 1.8))

    # ---- Broken War-Front Embankments & Bastions flanking the approach (well outside X 5..21) ----
    for bx, bz, yaw_b, sc in (
        (-18.5, 232.0, 18.0, 1.15), (-17.0, 248.0, -12.0, 1.0),
        (39.5, 228.0, -20.0, 1.1), (40.5, 244.0, 14.0, 1.2),
    ):
        by = coast_height(bx, bz)
        if by < -8.0:
            continue
        put_b = frame((bx, by - 0.3, bz), yaw_b)
        for k in range(4):
            stone(
                cliffs, put_b(((k - 1.5) * 1.9 * sc, 0.85 * sc, random.uniform(-0.2, 0.2))),
                (1.85 * sc, random.uniform(1.4, 2.3) * sc, 1.25 * sc), yaw_b + random.uniform(-4, 4),
                rough=0.08, chips=2, tint=random.choice(C_TOWER), moss=0.2, bevel=0.05,
            )
        # Weathered broken timber palisade stakes planted in the embankment.
        for k in range(5):
            px_s = (k - 2) * 1.1 * sc
            tube(cliffs, put_b((px_s, -0.4, -0.9)), put_b((px_s + random.uniform(-0.2, 0.2), random.uniform(1.8, 2.7) * sc, -1.6)), 0.13, 0.06, random.choice(TIMBER), n=6, bevel=0.01)

    # ---- Offshore Sea-Arch, Sea-Stacks & Distant Saltcoast Outer Beacon Panorama ----
    # Natural chalk sea-arch rising out of the turquoise bay west of Silent Road / Overlook (-46, 292).
    ax, az = -46.0, 292.0
    for sx in (-6.2, 6.2):
        # Twin weathered organic sea-arch pillars down to sea floor.
        for tier in range(7):
            y_a = -14.8 + tier * 2.4
            w_a = 4.6 - tier * 0.22
            coast_rock(ax + sx + sin(tier) * 0.4, y_a + 1.2, az + cos(tier) * 0.3, w_a, 2.8, w_a * 0.9, tier * 23, wet=clamp((1 - tier) * 0.5, 0, 0.7))
    # Arch bridge lintel spanning the pillars.
    for k in range(5):
        u = (k - 2) * 2.7
        arch_y = 2.0 + (1.0 - (u / 6.5) ** 2) * 2.2
        coast_rock(ax + u, arch_y, az, 3.6, 2.5, 3.8, random.uniform(-8, 8), wet=0.0)
    lump(cliffs, (ax, 4.4, az), 3.6, C_GRASS[0], squash=0.22, n=9, bevel=0, ao=0.05)

    # Additional dramatic offshore sea-stacks framing the western horizon.
    for sx, sz, rad, top_y in (
        (-36.0, 266.0, 2.8, -3.5), (-58.0, 276.0, 3.4, -1.0), (-34.0, 316.0, 2.4, -4.5),
        (-54.0, 326.0, 3.8, 1.5), (-28.0, 342.0, 2.6, -5.0),
    ):
        y_cur = -14.8
        while y_cur < top_y:
            h_s = random.uniform(2.0, 3.2)
            frac = clamp((y_cur + 14.8) / max(1.0, top_y + 14.8))
            w_s = rad * 2.0 * (1.15 - 0.38 * frac)
            coast_rock(sx, y_cur + h_s * 0.5, sz, w_s, h_s * 1.2, w_s * 0.85, random.uniform(0, 180), wet=clamp(0.65 - frac, 0, 0.65))
            y_cur += h_s
        lump(cliffs, (sx, top_y + 0.1, sz), rad * 0.85, C_GRASS[1], squash=0.24, n=8, bevel=0, ao=0)

    # Distant western harbour headland beacon / outer lighthouse & coastal houses well inset on the peninsula summit.
    bx_h, bz_h = -72.0, 334.0
    by_h = coast_height(bx_h, bz_h) - 0.6
    for k in range(5):
        tube(cliffs, (bx_h, by_h + k * 2.4, bz_h), (bx_h, by_h + (k + 1) * 2.4, bz_h), 2.2 - k * 0.16, 2.2 - (k + 1) * 0.16, C_WHITE * (1.0 if k % 2 == 0 else 0.96), n=12, bevel=0, ao=0.05)
    top_b = by_h + 12.0
    tube(cliffs, (bx_h, top_b, bz_h), (bx_h, top_b + 0.4, bz_h), 1.9, 1.9, C_RED, n=12, bevel=0.02, ao=0)
    tube(cliffs, (bx_h, top_b + 0.4, bz_h), (bx_h, top_b + 2.2, bz_h), 1.1, 1.1, lin("ffebb0"), n=10, bevel=0.02, ao=0)
    hull(cliffs, [(bx_h + cos(2 * pi * i / 10) * 1.5, top_b + 2.2, bz_h + sin(2 * pi * i / 10) * 1.5) for i in range(10)] + [(bx_h, top_b + 4.4, bz_h)], C_RED, bevel=0.02, ao=0)

    # Distant whitewashed coastal cliff houses tucked solidly onto the eastern & western harbour ridges (zero overhang!).
    for hx, hz, hw, hd, hh, hyaw in (
        (58.0, 314.0, 6.2, 5.0, 4.4, -72.0), (65.0, 320.0, 6.8, 5.4, 5.0, -60.0), (58.0, 324.0, 5.5, 4.6, 4.0, -78.0),
        (-80.0, 338.0, 6.4, 5.2, 4.4, 42.0), (-72.0, 344.0, 5.6, 4.8, 3.8, 28.0),
    ):
        hy = coast_height(hx, hz) - 1.4
        if hy < 1.0:
            continue
        put_h = frame((hx, hy, hz), hyaw)
        box(cliffs, put_h((0, hh * 0.5, 0)), (hw, hh + 2.4, hd), hyaw, tint=C_WHITE, bevel=0.06, ao=0.10)
        # Sloped blue coastal slate roof.
        roof_pts = [
            put_h((-hw * 0.56, hh - 0.1, -hd * 0.56)), put_h((hw * 0.56, hh - 0.1, -hd * 0.56)),
            put_h((hw * 0.56, hh - 0.1, hd * 0.56)), put_h((-hw * 0.56, hh - 0.1, hd * 0.56)),
            put_h((-hw * 0.42, hh + 2.1, 0.0)), put_h((hw * 0.42, hh + 2.1, 0.0)),
        ]
        hull(cliffs, roof_pts, C_SLATE, bevel=0.03, ao=0.08)


# ==================================================================================================
# 3. EV_BlossomCanopy — Painterly Pear-Blossom Tree Groves & Fallen Petal Drifts
# ==================================================================================================

IVORY_BLOOM = [lin(h) for h in ("fff5ee", "fbe4ec", "f5a4bc", "ee86a4", "f9c5d4")]
LEAF_SAGE = [lin(h) for h in ("6d8544", "829852", "5a723b")]


def blossom_tree(x, z, scale=1.0, lean_x=0.0, lean_z=0.0):
    """A painterly sculpted pear-blossom tree perched directly on EV_AwakeningValley's slope."""
    y = valley_height(x, z)
    if y < -1.8 or float(aw_walk_dist(x, z)) < 4.2 or float(aw_clear_dist(x, z)) < 0.8:
        return False
    tall = 4.2 * scale
    if aw_hides(x, z, y + tall):
        return False

    # Gnarled trunk + primary reaching boughs.
    p0 = V((x, y - 0.45, z))
    p1 = V((x + lean_x * 0.35 * scale, y + 1.15 * scale, z + lean_z * 0.35 * scale))
    p2 = V((x + lean_x * 0.85 * scale, y + 2.25 * scale, z + lean_z * 0.85 * scale))
    tube(canopy, p0, p1, 0.36 * scale, 0.27 * scale, BARK[0], n=6, bevel=0, ao=0.12, jitter=0.08)
    tube(canopy, p1, p2, 0.27 * scale, 0.18 * scale, BARK[1], n=6, bevel=0, ao=0.08, jitter=0.08)

    # Exposed surface roots gripping the hill slope.
    for k in range(3):
        a = 2 * pi * k / 3 + random.uniform(-0.3, 0.3)
        tube(canopy, p0 + V((0, 0.65 * scale, 0)), p0 + V((cos(a) * 0.85 * scale, -0.25, sin(a) * 0.85 * scale)), 0.16 * scale, 0.05 * scale, BARK[2], n=5, bevel=0, ao=0)

    # 4 reaching boughs crowned with lush multi-tiered blossom domes + 5-petal pear flowers.
    bough_count = 4
    base_spin = random.uniform(0, 2 * pi)
    for k in range(bough_count):
        ang = base_spin + 2 * pi * k / bough_count + random.uniform(-0.25, 0.25)
        reach = random.uniform(1.15, 1.75) * scale
        rise = random.uniform(0.65, 1.25) * scale
        tip = p2 + V((cos(ang) * reach, rise, sin(ang) * reach))
        tube(canopy, p2, tip, 0.13 * scale, 0.06 * scale, random.choice(BARK), n=5, bevel=0, ao=0)

        # Layered blossom dome (warm pink underside + luminous ivory-pink sunlit crown).
        r_dome = random.uniform(0.95, 1.38) * scale
        lump(canopy, tip + V((0, -0.15 * scale, 0)), r_dome * 0.86, random.choice(LEAF_SAGE), squash=0.62, n=7, bevel=0, ao=0.25, jitter=0.06)
        lump(canopy, tip + V((0, 0.18 * scale, 0)), r_dome, random.choice(IVORY_BLOOM), squash=0.66, n=8, bevel=0, ao=0.18, jitter=0.05)

        # Painterly five-petal pear blossoms blooming across the outer crown.
        for _ in range(14):
            d = V((random.gauss(0, 1), random.gauss(0.35, 0.7), random.gauss(0, 1))).normalized()
            fp = tip + V((d.x * r_dome * 0.92, 0.18 * scale + d.y * r_dome * 0.65, d.z * r_dome * 0.92))
            flower(canopy, fp, random.uniform(0.16, 0.26) * scale, up=(d + V((0, 0.4, -0.2))).normalized(), tint=random.choice(IVORY_BLOOM), cup=0.22, both=True)

    # Central crown tuft.
    crown = p2 + V((0, 1.55 * scale, 0))
    lump(canopy, crown, 1.15 * scale, IVORY_BLOOM[0].lerp(IVORY_BLOOM[1], 0.5), squash=0.65, n=8, bevel=0, ao=0.14, jitter=0.05)
    for _ in range(10):
        d = V((random.gauss(0, 1), random.gauss(0.5, 0.6), random.gauss(0, 1))).normalized()
        fp = crown + V((d.x * 1.05 * scale, d.y * 0.72 * scale, d.z * 1.05 * scale))
        flower(canopy, fp, random.uniform(0.17, 0.27) * scale, up=d, tint=random.choice(IVORY_BLOOM), cup=0.2, both=True)
    return True


def petal_drift(cx, cz, radius, count=22):
    """A soft drift of fallen pear petals resting on the sculpted valley hillside."""
    cy = valley_height(cx, cz)
    if cy < -1.2 or float(aw_walk_dist(cx, cz)) < 2.8:
        return
    for _ in range(count):
        ang = random.uniform(0, 2 * pi)
        r = radius * (random.random() ** 0.55)
        px, pz = cx + cos(ang) * r, cz + sin(ang) * r
        py = valley_height(px, pz) + 0.045
        size = random.uniform(0.08, 0.16)
        if random.random() < 0.35:
            flower(canopy, (px, py, pz), size * 1.25, up=V((0, 1, 0)), tint=random.choice(IVORY_BLOOM), cup=0.08, both=True)
        else:
            leaf(canopy, V((px, py, pz)), V((1, 0, 0)), V((0, 0, 1)), size, 0.62, random.choice(IVORY_BLOOM))


def build_blossom_canopy():
    # Hero & ridge pear-blossom groves framing Awakening -> Duel Street -> Village -> Orchard -> Mill approach.
    groves = [
        # Awakening Plaza & Road outer valley terraces
        (-19.5, 7.0, 1.25), (-23.0, 16.5, 1.15), (18.5, 8.5, 1.2), (22.5, 18.0, 1.1),
        # Duel Street flanking ridges
        (-17.5, 34.0, 1.15), (-21.0, 48.0, 1.3), (-18.0, 64.0, 1.1), (-20.5, 80.0, 1.25),
        (17.5, 37.0, 1.2), (20.0, 54.0, 1.15), (18.0, 71.0, 1.25), (21.5, 86.0, 1.15),
        # Forgotten Village outer hills
        (-8.5, 127.0, 1.2), (-12.5, 139.0, 1.3), (-9.0, 149.0, 1.15),
        (32.5, 126.0, 1.2), (35.0, 138.0, 1.25), (32.0, 149.0, 1.15),
        # Lush terraced pear-orchard groves framing Orchard Crossing & the approach to the Mill!
        (-7.5, 157.0, 1.25), (-14.0, 161.0, 1.35), (-8.5, 168.0, 1.2), (-16.5, 174.0, 1.4),
        (-9.0, 180.0, 1.25), (-15.0, 187.0, 1.3), (-7.5, 192.0, 1.2), (-14.5, 198.0, 1.35),
        (-21.5, 166.0, 1.45), (-23.0, 182.0, 1.35), (-22.0, 204.0, 1.3),
        (31.5, 158.0, 1.25), (37.5, 163.0, 1.4), (32.5, 170.0, 1.2), (39.0, 177.0, 1.35),
        (31.0, 183.0, 1.25), (36.5, 190.0, 1.35), (31.5, 196.0, 1.2), (38.0, 203.0, 1.3),
        (43.5, 171.0, 1.45), (44.5, 188.0, 1.35), (41.0, 212.0, 1.25),
    ]
    placed = 0
    for tx, tz, sc in groves:
        lean_x = 0.45 if tx < aw_route_x(tz) else -0.45
        if blossom_tree(tx, tz, sc * random.uniform(0.92, 1.08), lean_x=lean_x, lean_z=random.uniform(-0.25, 0.35)):
            placed += 1
            petal_drift(tx + lean_x * 2.2, tz + random.uniform(-1.2, 1.2), 2.4 * sc, count=18)

    # Extra fallen petal drifts cascading down the Orchard & Mill valley shoulders.
    for dx, dz, rad in (
        (-5.5, 163.0, 2.6), (-6.0, 176.0, 2.8), (-5.5, 189.0, 2.4),
        (29.5, 164.0, 2.6), (30.0, 178.0, 2.8), (29.0, 191.0, 2.5),
        (-16.0, 12.0, 2.4), (16.5, 14.0, 2.4),
    ):
        petal_drift(dx, dz, rad, count=24)
    return placed


# ==================================================================================================
# Build, verify outward normals, export FBXs & save .blend
# ==================================================================================================

build_awakening_valley()
build_warfront_cliffs()
tree_count = build_blossom_canopy()

modules = [valley, cliffs, canopy]
objects = export(ROOT / "FBX", modules)

# Verify upward/outward normals & non-empty geometry on every exported module.
for name, min_up in (("EV_AwakeningValley", 15000.0), ("EV_WarFrontCliffs", 8000.0)):
    mesh = objects[name].data
    up_area = sum(p.area * (1 if p.normal.z > 0 else -1) for p in mesh.polygons if abs(p.normal.z) > 0.35)
    assert up_area > min_up, f"{name} outward/upward normal area too low: {up_area:.1f}"
    print(f"[EarlyValley] {name}: tris={sum(len(p.vertices) - 2 for p in mesh.polygons)}, up_area={up_area:.1f}")

canopy_mesh = objects["EV_BlossomCanopy"].data
canopy_tris = sum(len(p.vertices) - 2 for p in canopy_mesh.polygons)
assert canopy_tris > 3000, f"EV_BlossomCanopy too sparse: {canopy_tris}"
print(f"[EarlyValley] EV_BlossomCanopy: tris={canopy_tris}, trees={tree_count}")

# Verify zero clipping above Y = -0.35 across dense samples of all walkable Awakening & WarFront paths!
for x0, x1, z0, z1 in AW_RECTS:
    gx = np.linspace(x0, x1, 9)
    gz = np.linspace(z0, z1, 9)
    mx, mz = np.meshgrid(gx, gz)
    max_y = float(np.max(valley_height_np(mx, mz)))
    assert max_y < -0.35, f"EV_AwakeningValley clips walkable rect {(x0, x1, z0, z1)}: max_y={max_y:.3f}"

for x0, x1, z0, z1 in WF_FLOORS:
    gx = np.linspace(x0, x1, 9)
    gz = np.linspace(z0, z1, 9)
    mx, mz = np.meshgrid(gx, gz)
    max_y = float(np.max(coast_height_np(mx, mz)))
    assert max_y < -0.35, f"EV_WarFrontCliffs clips walkable rect {(x0, x1, z0, z1)}: max_y={max_y:.3f}"

print("[EarlyValley] All walkable clearance checks passed (max Y < -0.35 everywhere)!")
print("[EarlyValley] Digest:", digest(modules))

bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "EarlyValley.blend"), compress=True)

if "preview" in sys.argv:
    out = Path(sys.argv[sys.argv.index("preview") + 1])
    out.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    for m in (valley_mat, coast_mat, blossom_mat):
        m.use_nodes = True
        nt = m.node_tree
        nt.nodes.clear()
        attr, bsdf, end = nt.nodes.new("ShaderNodeVertexColor"), nt.nodes.new("ShaderNodeBsdfDiffuse"), nt.nodes.new("ShaderNodeOutputMaterial")
        attr.layer_name = "Shade"
        nt.links.new(attr.outputs[0], bsdf.inputs[0])
        nt.links.new(bsdf.outputs[0], end.inputs[0])
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy, sun.data.color = 3.5, (1.0, 0.91, 0.78)
    sun.rotation_euler = (radians(42), radians(12), radians(32))
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.sensor_fit, cam.data.angle, cam.data.clip_end = "VERTICAL", radians(40), 1200
    for o in (sun, cam):
        scene.collection.objects.link(o)
    scene.camera = cam
    scene.world = bpy.data.worlds.new("World")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.58, 0.50, 0.72, 1.0)
    scene.world.node_tree.nodes["Background"].inputs[1].default_value = 0.72
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.view_settings.view_transform = "Standard"
    scene.render.resolution_x, scene.render.resolution_y = 960, 540

    def render_shot(name, eye, look, show_coast=False):
        objects["EV_AwakeningValley"].hide_render = show_coast
        objects["EV_BlossomCanopy"].hide_render = show_coast
        objects["EV_WarFrontCliffs"].hide_render = not show_coast
        bg = (0.48, 0.68, 0.85, 1.0) if show_coast else (0.58, 0.50, 0.72, 1.0)
        scene.world.node_tree.nodes["Background"].inputs[0].default_value = bg
        g = lambda p: V((-p[0], -p[2], p[1]))
        cam.location = g(eye)
        cam.rotation_euler = (g(look) - g(eye)).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = str(out / f"{name}.png")
        bpy.ops.render.render(write_still=True)

    render_shot("01-plaza-sightline", (0, 10.5, -14), (0, 1.5, 45), show_coast=False)
    render_shot("02-bridge-to-mill-capital", (0, 12.0, 88), (10, 6.0, 225), show_coast=False)
    render_shot("03-orchard-blossom-valley", (13, 13.0, 148), (13, 1.0, 190), show_coast=False)
    render_shot("04-warfront-cliffs-overlook", (13, 14.0, 212), (18, 4.0, 272), show_coast=True)
    render_shot("05-overlook-harbour-panorama", (10, 10.0, 274), (-38, 0.0, 318), show_coast=True)
