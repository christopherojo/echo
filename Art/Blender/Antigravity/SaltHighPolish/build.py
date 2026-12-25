"""Wave 5 Track 5: Pixel-verified P1 visual polish meshes for SaltPans and Highmarch.

Generates three collider-free overlay FBX modules in Unity world coordinates (via scenekit.Module):
  - SP_Polish_Stone.fbx : SaltPans foreground coastal limestone & salt-crust rock rim (z ~= -8.0),
                          far-right RayPool aqueduct pier stone bases/weathering bands/capitals,
                          and stepped limestone + cobalt-tile stair cheek-curb coping along DOWN.
  - SP_Polish_Foam.fbx  : SaltPans unoutlined lacy coastal surf-foam ribbons along the foreground
                          shoreline water strip and subtle waterline collars around aqueduct bases.
  - HM_Polish_Gate.fbx  : Highmarch gatehouse dark wrought-iron wall brackets, lower conduit stems,
                          and carved stone floor sockets for both yellow zigzag rods, plus forged
                          wrought-iron banner mounting rods, brackets, and finials for both banners.

Blender 4.2, background:
  blender -b --python-exit-code 1 -P Art/Blender/Antigravity/SaltHighPolish/build.py
"""
import math
import random
import sys
from math import cos, degrees, pi, radians, sin
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector as V, noise

ROOT = Path(__file__).resolve().parent
CLAUDE_DIR = ROOT.parent.parent / "Claude"
sys.path.insert(0, str(CLAUDE_DIR))

from scenekit import (
    IRON,
    Module,
    WHITE,
    box,
    export,
    hull,
    lin,
    lump,
    material,
    stone,
    tube,
)
import landkit

sys.path.insert(0, str(CLAUDE_DIR / "SaltPansLand"))
import land as sp_land  # noqa: E402

random.seed(505)
bpy.ops.wm.read_factory_settings(use_empty=True)

# ---- Shared palettes (matching SaltPansLand & HighmarchLand exactly) ------------------------------------

SP_MASON = [lin(h) for h in ("e4d5c6", "d6c5b7", "ece0d2", "cbb9ae", "ddccbd")]
SP_STAINED = [lin(h) for h in ("a98f8c", "9c8386", "b39a92")]
SP_TILE = [lin(h) for h in ("3a5bb0", "456bc6", "3150a0", "5278cc")]
SP_CLIFF = [lin(h) for h in ("d9ccc4", "c9bab9", "e4d8cd", "b9a9b0")]
SP_SALT = lin("eee3e8")
SP_SALT_ROSE = lin("e3bccd")
SP_SALT_SHADE = lin("a99bcc")
SP_LILAC = [lin(h) for h in ("cfa3e4", "e3c0f2", "b98bd8", "d9b0ec")]
SP_FOAM_CORE = lin("fcf8ff")
SP_FOAM_EDGE = lin("8ca0dc")

HM_MASON = [lin(h) for h in ("8f8890", "7f7986", "9f9798", "767080", "968c88")]
HM_SNOW = lin("e3eaf6")
HM_SNOW_BLUE = lin("b9c6df")
HM_GOLD_LIT = lin("f3cb78")
HM_IRON_DARK = lin("302e38")
HM_IRON_MID = lin("464350")
HM_IRON_BOLT = lin("5e5a68")

mat_sp_stone = material("SP_painted", "ffffff")
mat_sp_foam = material("SP_polish_foam", "ffffff")
mat_hm_gate = material("HM_painted", "ffffff")

sp_stone = Module("SP_Polish_Stone", mat_sp_stone)
sp_foam = Module("SP_Polish_Foam", mat_sp_foam)
hm_gate = Module("HM_Polish_Gate", mat_hm_gate)


def sp_height(x, z):
    return float(sp_land.height(x, z)[0])


def sp_stained(tint, y):
    if y < 0.9:
        return tint.lerp(random.choice(SP_STAINED), 0.58)
    if y < 1.25:
        return tint.lerp(SP_SALT, 0.48)
    return tint


def add_double_ribbon(module, rows, colors_rows):
    """Flat upward-facing ribbon strip (with subtle wave lift) for unoutlined surf foam."""
    n = len(rows[0])
    points = [V(p) for row in rows for p in row]
    c_flat = [c for row in colors_rows for c in row]
    faces, colors = [], []
    for k in range(len(rows) - 1):
        for i in range(n - 1):
            a = k * n + i
            b = (k + 1) * n + i
            c = (k + 1) * n + i + 1
            d = k * n + i + 1
            # Clockwise viewed from +Y in Unity left-handed space:
            faces.append([a, b, c, d])
            colors.append([c_flat[a], c_flat[b], c_flat[c], c_flat[d]])
    module.add(points, faces, colors)


# =========================================================================================================
# 1. SALTPANS FOREGROUND COASTAL LIMESTONE & SALT-CRUST ROCK RIM (fixes 03_saltpans_spawn.png hard seam)
# =========================================================================================================

def build_saltpans_foreground_rim():
    """Organic low coastal limestone & salt-crust rock clusters breaking up SP_Land's straight z=-8.0 seam
    while keeping the coastal blue water & lacy surf foam visible along the bottom edge of the frame."""
    # Walk from x = -17.0 to +17.0 along the southern lip (z ~= -8.0) using organic low boulders & salt-crust outcrops.
    x = -17.0
    while x < 17.2:
        # Gentle organic meandering shoreline with rocky promontories & small open water coves.
        wave = 0.28 * sin(x * 0.48 + 0.5) + 0.14 * cos(x * 1.05 - 0.3)
        cove = 0.5 + 0.5 * sin(x * 0.65 + 0.4)  # 0 in shallow cove, 1 on low rocky outcrop

        # Cluster of 2-3 overlapping low organic limestone/salt-crust boulders (lump -> rounded coastal stone)
        n_rocks = 3 if cove > 0.45 else 2
        for k in range(n_rocks):
            rx = x + random.uniform(-0.48, 0.48)
            # Tightly hug z = -8.0 ([-8.18, -7.45]) so rocks mask the straight seam cleanly WITHOUT burying the water strip!
            rz = -7.88 + wave * 0.75 + random.uniform(-0.24, 0.28)
            rz = max(-8.22, min(-7.20, rz))
            y_ground = sp_height(rx, max(-8.0, rz))

            radius = random.uniform(0.36, 0.74) * (0.78 + 0.36 * cove) * (1.0 if k == 0 else 0.72)
            squash = random.uniform(0.34, 0.56)
            # Sit right across the apron lip: bottom ~0.20-0.32m below y_ground, top ~0.08-0.30m above y_ground.
            ry = y_ground - radius * squash * 0.28 + random.uniform(-0.04, 0.06)

            # Warm weathered coastal limestone + salt-crust palette with subtle rose/lilac variation
            tint = random.choice(SP_CLIFF).lerp(random.choice(SP_MASON), random.uniform(0.2, 0.6))
            if k == 0 and random.random() < 0.45:
                tint = tint.lerp(SP_STAINED[2], random.uniform(0.18, 0.38))
            else:
                tint = tint.lerp(SP_SALT, random.uniform(0.22, 0.50))
            if random.random() < 0.24:
                tint = tint.lerp(SP_SALT_ROSE, random.uniform(0.15, 0.32))

            lump(
                sp_stone,
                (rx, ry, rz),
                radius,
                tint,
                squash=squash,
                n=random.choice((7, 8, 9)),
                bevel=0.025,
                ao=0.28,
                jitter=0.04,
            )

        # Small low salt-crust cobbles scattered slightly inland (z in [-7.4, -6.85]) to feather apron into rocks
        if random.random() < 0.70:
            px = x + random.uniform(-0.55, 0.55)
            pz = min(-6.85, -7.25 + random.uniform(-0.25, 0.35))
            py = sp_height(px, pz)
            lump(
                sp_stone,
                (px, py + 0.04, pz),
                random.uniform(0.22, 0.44),
                SP_SALT.lerp(random.choice(SP_CLIFF), random.uniform(0.25, 0.55)),
                squash=random.uniform(0.28, 0.44),
                n=7,
                bevel=0.018,
                ao=0.16,
                jitter=0.03,
            )

        x += random.uniform(0.58, 0.96)

    # Delicate pale rose-salt crystal accents tucked beside two outer coastal rock clusters
    for cx, cz in ((-9.4, -7.55), (-5.2, -7.65), (6.2, -7.60), (10.2, -7.50)):
        cy = sp_height(cx, max(-8.0, cz))
        for _ in range(4):
            a = random.uniform(0, 2 * pi)
            lean = random.uniform(0.15, 0.48)
            tall = random.uniform(0.22, 0.44)
            p0 = V((cx + cos(a) * random.uniform(0.04, 0.24), cy - 0.03, cz + sin(a) * random.uniform(0.04, 0.20)))
            p1 = p0 + V((cos(a) * tall * lean, tall, sin(a) * tall * lean))
            c_tint = random.choice((SP_SALT, SP_SALT_ROSE, SP_LILAC[1]))
            tube(sp_stone, p0, p1, random.uniform(0.05, 0.09), 0.014, c_tint, n=5, bevel=0, ao=0.12)


def build_saltpans_surf_foam():
    """Lacy surf-foam collars & shoreline foam tongues visible along the foreground water strip."""
    # From spawn camera (-0.4, 17.1, -18), the blue coastal water visible below the low rock rim lies at
    # y=0.10, z in [-4.55, -2.75] (projecting right along the bottom 8% of the frame!).
    xs = np.linspace(-20.0, 20.0, 140)

    def foam_band(z_base, amp1, freq1, phase1, amp2, freq2, width_base, y_level, core_mix=1.0):
        rows = [[], [], []]
        c_rows = [[], [], []]
        for x in xs:
            z_mid = (
                z_base
                + amp1 * sin(x * freq1 + phase1)
                + amp2 * cos(x * freq2 - phase1 * 0.7)
                + 0.12 * noise.noise(V((x * 0.42, 1.7, z_base)))
            )
            # Scalloped lacy surf edge width
            lacy = 0.45 + 0.55 * sin(x * 1.65 + phase1 * 2.0) ** 2
            half_w = width_base * (0.45 + 0.70 * lacy)
            rows[0].append((x, y_level, z_mid + half_w * 0.72))
            rows[1].append((x, y_level + 0.012, z_mid))
            rows[2].append((x, y_level - 0.004, z_mid - half_w * 1.05))
            c_core = SP_FOAM_EDGE.lerp(SP_FOAM_CORE, core_mix)
            c_rows[0].append(SP_FOAM_EDGE.lerp(SP_FOAM_CORE, 0.30 * core_mix))
            c_rows[1].append(c_core)
            c_rows[2].append(SP_FOAM_EDGE.lerp(SP_FOAM_CORE, 0.16 * core_mix))
        add_double_ribbon(sp_foam, rows, c_rows)

    # Primary shoreline surf-foam collar hugging right below the coastal limestone rocks (z ~= -3.55)
    foam_band(z_base=-3.58, amp1=0.26, freq1=0.46, phase1=0.5, amp2=0.14, freq2=0.98, width_base=0.34, y_level=0.15, core_mix=0.98)
    # Secondary outer trailing surf-foam lace wave slightly further south in the foreground water (z ~= -4.18)
    foam_band(z_base=-4.18, amp1=0.20, freq1=0.52, phase1=2.1, amp2=0.11, freq2=1.18, width_base=0.18, y_level=0.142, core_mix=0.80)

    # Delicate lacy foam tongues / scalloped surf collars drifting between the two bands
    for fx in np.linspace(-17.5, 17.5, 32):
        fz = -3.86 + 0.24 * sin(fx * 0.46 + 0.6) + random.uniform(-0.16, 0.16)
        rx = random.uniform(0.32, 0.82)
        rz = random.uniform(0.12, 0.26)
        n_seg = 10
        ring_out = []
        ring_in = []
        for k in range(n_seg + 1):
            a = 2 * pi * k / n_seg
            bump = 0.82 + 0.30 * sin(a * 3 + fx)
            ring_out.append((fx + cos(a) * rx * bump, 0.144, fz + sin(a) * rz * bump))
            ring_in.append((fx + cos(a) * rx * 0.40 * bump, 0.154, fz + sin(a) * rz * 0.40 * bump))
        add_double_ribbon(
            sp_foam,
            [ring_in, ring_out],
            [[SP_FOAM_CORE] * (n_seg + 1), [SP_FOAM_EDGE.lerp(SP_FOAM_CORE, 0.22)] * (n_seg + 1)],
        )


# =========================================================================================================
# 2. SALTPANS FAR-RIGHT AQUEDUCT PILLAR DRESSINGS (fixes 03_saltpans_landmark.png flat cream boxes)
# =========================================================================================================

def dress_aqueduct_piers():
    """Add stepped stone plinths, weathering bands, blue-tile friezes, corner quoins, and capitals."""
    aqueducts = [
        ((24.0, 126.0), (40.0, 131.0), 9.0, -0.8, 2, 2.4, 1.1),
        ((30.0, 104.0), (44.0, 112.0), 11.0, -0.8, 1, 2.4, 1.1),
    ]

    for a_2d, b_2d, top, foot, bays, deep, thick in aqueducts:
        a = V((a_2d[0], 0.0, a_2d[1]))
        b = V((b_2d[0], 0.0, b_2d[1]))
        d = (b - a) / bays
        size = d.length
        u = d.normalized()
        n = V((-d.z, 0.0, d.x)).normalized()
        if n.z > 0:
            n = -n
        pier = size * 0.2
        yaw = degrees(math.atan2(-u.z, u.x))
        top_pier = top - thick * 0.5

        def pier_half_extents(y):
            t = max(0.0, min(1.0, (y - foot) / max(0.01, top_pier - foot)))
            hw = pier * (0.75 + (0.60 - 0.75) * t)
            hd = deep * (0.62 + (0.50 - 0.62) * t)
            return hw, hd

        for i in range(bays + 1):
            p = a + d * i
            px, pz = p.x, p.z

            # A. Two-tier weathered stone plinth & salt-crusted base footing
            hw0, hd0 = pier_half_extents(0.25)
            stone(
                sp_stone,
                (px, 0.14, pz),
                (hw0 * 2.0 + 0.62, 0.96, hd0 * 2.0 + 0.62),
                yaw=yaw,
                rough=0.05,
                chips=2,
                tint=SP_STAINED[0].lerp(SP_MASON[1], 0.35),
                bevel=0.05,
                ao=0.22,
                jitter=0.03,
            )
            hw1, hd1 = pier_half_extents(0.88)
            stone(
                sp_stone,
                (px, 0.84, pz),
                (hw1 * 2.0 + 0.38, 0.56, hd1 * 2.0 + 0.38),
                yaw=yaw,
                rough=0.04,
                chips=2,
                tint=SP_MASON[2].lerp(SP_SALT, 0.38),
                bevel=0.045,
                ao=0.16,
                jitter=0.03,
            )
            # Small fractured limestone/salt-crust rocks seated around the pier plinth
            for k in range(5):
                ang = k * (2 * pi / 5) + random.uniform(-0.25, 0.25)
                rx = px + (u.x * cos(ang) * (hw0 + 0.36) + n.x * sin(ang) * (hd0 + 0.36))
                rz = pz + (u.z * cos(ang) * (hw0 + 0.36) + n.z * sin(ang) * (hd0 + 0.36))
                stone(
                    sp_stone,
                    (rx, 0.24, rz),
                    (random.uniform(0.55, 0.95), random.uniform(0.35, 0.62), random.uniform(0.45, 0.85)),
                    yaw=yaw + random.uniform(-35, 35),
                    rough=0.09,
                    chips=3,
                    tint=random.choice(SP_CLIFF).lerp(SP_SALT, 0.45),
                    bevel=0.035,
                    ao=0.18,
                )

            # B. Horizontal weathering stone collar bands + cobalt-blue ceramic tile friezes
            band_heights = [1.85, 3.35, 5.15, 6.75]
            if top > 10.0:
                band_heights.append(8.35)
            for idx_b, by in enumerate(band_heights):
                if by >= top_pier - 1.1:
                    continue
                hwb, hdb = pier_half_extents(by)
                band_tint = SP_STAINED[1].lerp(SP_MASON[3], 0.55) if idx_b % 2 == 0 else SP_MASON[0].lerp(SP_STAINED[2], 0.35)
                box(
                    sp_stone,
                    (px, by, pz),
                    (hwb * 2.0 + 0.30, 0.26, hdb * 2.0 + 0.30),
                    yaw=yaw,
                    tint=band_tint,
                    bevel=0.035,
                    ao=0.15,
                    jitter=0.025,
                )
                # Recessed weathered mortar shadow band just below each collar
                box(
                    sp_stone,
                    (px, by - 0.17, pz),
                    (hwb * 2.0 + 0.16, 0.11, hdb * 2.0 + 0.16),
                    yaw=yaw,
                    tint=SP_STAINED[1] * 0.88,
                    bevel=0.015,
                    ao=0.1,
                    jitter=0.02,
                )
                # Cobalt-blue tile accent strip on the lower two weathering collars (highly visible behind RayPool)
                if idx_b in (0, 1):
                    # Wrap blue tiles along both visible faces (south face +n, west face -u, plus north/east)
                    tile_y = by + 0.17
                    for sign_n in (1.0, -1.0):
                        t_pos = -hwb + 0.16
                        while t_pos < hwb - 0.12:
                            q = p + u * t_pos + n * (sign_n * (hdb + 0.10))
                            box(
                                sp_stone,
                                (q.x, tile_y, q.z),
                                (0.26, 0.11, 0.16),
                                yaw=yaw,
                                tint=random.choice(SP_TILE) * random.uniform(0.92, 1.08),
                                bevel=0.014,
                                ao=0.04,
                                jitter=0.02,
                            )
                            t_pos += 0.32
                    for sign_u in (-1.0, 1.0):
                        t_pos = -hdb + 0.16
                        while t_pos < hdb - 0.12:
                            q = p + u * (sign_u * (hwb + 0.10)) + n * t_pos
                            box(
                                sp_stone,
                                (q.x, tile_y, q.z),
                                (0.16, 0.11, 0.26),
                                yaw=yaw,
                                tint=random.choice(SP_TILE) * random.uniform(0.92, 1.08),
                                bevel=0.014,
                                ao=0.04,
                                jitter=0.02,
                            )
                            t_pos += 0.32

            # C. Alternating carved corner quoin blocks up all four corners (breaks flat vertical silhouette)
            qy = 1.38
            course_idx = 0
            while qy < top_pier - 1.35:
                hwq, hdq = pier_half_extents(qy)
                long_u = (course_idx % 2 == 0)
                qu = 0.62 if long_u else 0.38
                qd = 0.38 if long_u else 0.62
                qh = 0.42
                q_tint = sp_stained(random.choice(SP_MASON), qy).lerp(SP_STAINED[2], 0.22 if course_idx % 2 else 0.08)
                for su in (-1.0, 1.0):
                    for sn in (-1.0, 1.0):
                        qc = p + u * (su * (hwq - qu * 0.5 + 0.09)) + n * (sn * (hdq - qd * 0.5 + 0.09))
                        stone(
                            sp_stone,
                            (qc.x, qy, qc.z),
                            (qu, qh, qd),
                            yaw=yaw,
                            rough=0.025,
                            chips=1,
                            tint=q_tint,
                            bevel=0.03,
                            ao=0.12,
                            jitter=0.025,
                        )
                qy += 0.54
                course_idx += 1

            # D. Stepped classical stone capital & cornice under the arch springing
            cap_base = top_pier - 1.15
            for tier_i, (dy, pad, th, tint_c) in enumerate([
                (0.00, 0.18, 0.22, SP_MASON[3]),
                (0.24, 0.32, 0.24, SP_MASON[0]),
                (0.50, 0.46, 0.28, SP_MASON[2]),
            ]):
                cy = cap_base + dy
                hwc, hdc = pier_half_extents(cy)
                box(
                    sp_stone,
                    (px, cy, pz),
                    (hwc * 2.0 + pad * 2.0, th, hdc * 2.0 + pad * 2.0),
                    yaw=yaw,
                    tint=tint_c,
                    bevel=0.035,
                    ao=0.14,
                    jitter=0.02,
                )

            # E. Subtle lacy water-foam collar around the pier plinth waterline (y=0.14)
            n_ring = 14
            r_in, r_out = [], []
            for k in range(n_ring + 1):
                ang = 2 * pi * k / n_ring
                wob = 1.0 + 0.10 * sin(ang * 4 + px)
                c_in = p + u * (cos(ang) * (hw0 + 0.32) * wob) + n * (sin(ang) * (hd0 + 0.32) * wob)
                c_out = p + u * (cos(ang) * (hw0 + 0.72) * wob) + n * (sin(ang) * (hd0 + 0.72) * wob)
                r_in.append((c_in.x, 0.148, c_in.z))
                r_out.append((c_out.x, 0.138, c_out.z))
            add_double_ribbon(
                sp_foam,
                [r_in, r_out],
                [[SP_FOAM_CORE] * (n_ring + 1), [SP_FOAM_EDGE.lerp(SP_FOAM_CORE, 0.22)] * (n_ring + 1)],
            )


# =========================================================================================================
# 3. SALTPANS CURVED STAIRS CHEEK-CURB COPING (cleans up poking blue curb slivers on DOWN in spawn shot)
# =========================================================================================================

def dress_curved_stair_curb():
    """Place clean stepped limestone cheek-curb blocks + level cobalt cap tiles along DOWN's inner curve."""
    line = landkit.curve(sp_land.DOWN, 0.46)
    # Cover the curving inner edge (side = +1, north/west side visible in 03_saltpans_spawn.png)
    # where the stepped treads meet the sloping blue curb.
    for idx in range(4, len(line) - 6):
        p = line[idx]
        q = line[idx + 1]
        dx, dz = q[0] - p[0], q[1] - p[1]
        seg_len = math.hypot(dx, dz)
        if seg_len < 1e-4:
            continue
        nx, nz = -dz / seg_len, dx / seg_len  # side = +1 (inner north/west edge)
        hw = float(p[3])
        cx = float(p[0]) + nx * (hw + 0.08)
        cz = float(p[1]) + nz * (hw + 0.08)
        # Sample highest tread elevation just inside the edge so the coping sits cleanly proud of every tread.
        y_in = sp_height(float(p[0]) + nx * (hw - 0.22), float(p[1]) + nz * (hw - 0.22))
        y_edge = sp_height(cx, cz)
        y_top = max(y_in, y_edge) + 0.13
        yaw = degrees(math.atan2(dx, dz)) + 90.0

        # Stepped limestone cheek-curb block masking clipped blue sliver edges
        stone(
            sp_stone,
            (cx, y_top - 0.14, cz),
            (seg_len * 1.12, 0.30, 0.36),
            yaw=yaw,
            rough=0.015,
            chips=1,
            tint=random.choice(SP_MASON),
            bevel=0.025,
            ao=0.14,
            jitter=0.02,
        )
        # Crisp level cobalt-blue cap tile seated cleanly on top of the limestone cheek-curb
        box(
            sp_stone,
            (cx, y_top + 0.035, cz),
            (seg_len * 0.92, 0.07, 0.26),
            yaw=yaw,
            tint=random.choice(SP_TILE) * random.uniform(0.93, 1.07),
            bevel=0.012,
            ao=0.02,
            jitter=0.02,
        )


# =========================================================================================================
# 4. HIGHMARCH GATEHOUSE CONDUIT BRACKETS, FLOOR SOCKETS & BANNER MOUNTING RODS (04_highmarch_landmark.png)
# =========================================================================================================

def build_highmarch_gate_anchors():
    """Anchor both yellow zigzag conduits and both red banners cleanly into Highmarch's masonry gate."""
    GX = 32.0
    FLOOR = 25.5
    GATE_Z = 118.4
    Z_ROD = GATE_Z + 0.58       # 118.98 (exact center of yellow zigzag tubes in HighmarchLand/build.py)
    Z_WALL_FACE = GATE_Z + 0.62 # 119.02 (front face of courses at GATE_Z + 0.9, deep = 0.6)
    Z_WALL_EMBED = GATE_Z + 1.02

    for e in (-1, 1):
        x_upper = GX + e * 8.6
        x_lower = GX + e * 9.6

        # --- A. Five forged wrought-iron wall brackets + masonry backplates + bolts ---
        bracket_specs = [
            (x_upper, FLOOR + 7.55, 0.0),   # upper straight segment near parapet
            (x_upper, FLOOR + 5.68, 0.0),   # upper bend anchor
            (x_lower, FLOOR + 4.52, 0.0),   # lower bend anchor
            (x_lower, FLOOR + 2.95, 0.0),   # mid lower vertical segment
            (x_lower, FLOOR + 1.35, 0.0),   # lower collar above extension stem
        ]
        for bx, by, _ in bracket_specs:
            # Masonry wall escutcheon backplate embedded firmly into the stone wall
            box(
                hm_gate,
                (bx, by, (Z_WALL_FACE + Z_WALL_EMBED) * 0.5 - 0.02),
                (0.42, 0.30, Z_WALL_EMBED - Z_WALL_FACE + 0.08),
                tint=HM_IRON_DARK,
                bevel=0.02,
                ao=0.18,
                jitter=0.02,
            )
            # Four forged iron bolt heads on the corners of the wall plate
            for sx in (-0.14, 0.14):
                for sy in (-0.09, 0.09):
                    box(
                        hm_gate,
                        (bx + sx, by + sy, Z_WALL_FACE - 0.045),
                        (0.06, 0.06, 0.06),
                        tint=HM_IRON_BOLT,
                        bevel=0.01,
                        ao=0.05,
                        jitter=0.02,
                    )
            # Stand-off forged iron neck linking wall plate to the conduit collar
            box(
                hm_gate,
                (bx, by, (Z_ROD + Z_WALL_FACE) * 0.5 + 0.02),
                (0.18, 0.16, 0.24),
                tint=HM_IRON_MID,
                bevel=0.018,
                ao=0.14,
                jitter=0.02,
            )
            # Heavy forged iron clamp ring wrapping tightly around the yellow conduit
            tube(
                hm_gate,
                (bx, by - 0.10, Z_ROD),
                (bx, by + 0.10, Z_ROD),
                0.105,
                0.105,
                HM_IRON_DARK,
                n=8,
                bevel=0.015,
                ao=0.12,
            )
            # Front clamp rib / bolt lug
            box(
                hm_gate,
                (bx, by, Z_ROD - 0.095),
                (0.11, 0.14, 0.06),
                tint=HM_IRON_BOLT,
                bevel=0.012,
                ao=0.05,
            )

        # --- B. Seamless conduit lower extension + forged iron ferrule + carved stone floor socket ---
        # Extend the yellow rod smoothly from its floating end (FLOOR + 1.2 = 26.70) into the socket (26.05)
        tube(
            hm_gate,
            (x_lower, FLOOR + 1.24, Z_ROD),
            (x_lower, FLOOR + 0.56, Z_ROD),
            0.062,
            0.062,
            HM_GOLD_LIT,
            n=6,
            bevel=0,
            ao=0,
        )
        # Flared wrought-iron socket ferrule / base flange
        tube(
            hm_gate,
            (x_lower, FLOOR + 0.50, Z_ROD),
            (x_lower, FLOOR + 0.74, Z_ROD),
            0.16,
            0.105,
            HM_IRON_DARK,
            n=10,
            bevel=0.018,
            ao=0.14,
        )
        box(
            hm_gate,
            (x_lower, FLOOR + 0.54, Z_ROD + 0.04),
            (0.38, 0.09, 0.42),
            tint=HM_IRON_MID,
            bevel=0.015,
            ao=0.10,
        )

        # Two-tier carved masonry stone floor socket seated solidly into ground/snow (y = 24.80..26.02)
        stone(
            hm_gate,
            (x_lower, FLOOR + 0.28, Z_ROD + 0.14),
            (0.66, 0.52, 0.76),
            rough=0.025,
            chips=2,
            tint=HM_MASON[2],
            bevel=0.04,
            ao=0.18,
            jitter=0.025,
        )
        stone(
            hm_gate,
            (x_lower, FLOOR - 0.30, Z_ROD + 0.16),
            (0.90, 0.88, 0.94),
            rough=0.03,
            chips=2,
            tint=HM_MASON[1],
            bevel=0.045,
            ao=0.22,
            jitter=0.025,
        )
        # Subtle snow cap dusting on the socket's front/outer shoulder matching Highmarch's snowy forecourt
        stone(
            hm_gate,
            (x_lower + e * 0.14, FLOOR + 0.16, Z_ROD - 0.14),
            (0.36, 0.11, 0.28),
            rough=0.02,
            chips=1,
            tint=HM_SNOW.lerp(HM_SNOW_BLUE, 0.22),
            bevel=0.025,
            ao=0.08,
        )

        # --- C. Wrought-iron banner mounting rods, cantilever wall brackets & finials ---
        # Matches HighmarchLand/build.py: at = (GX + e * 5.4, FLOOR + 7.6, GATE_Z + 0.38),
        # existing gold banner rod runs x in [xc - 1.1, xc + 1.1] at y = FLOOR + 7.66, z = GATE_Z + 0.30.
        xc = GX + e * 5.4
        y_bar = FLOOR + 7.66       # 33.16
        z_bar = GATE_Z + 0.30      # 118.70

        # Forged wrought-iron mounting crossbar seated snugly along/behind the gold banner bar
        tube(
            hm_gate,
            (xc - 1.30, y_bar + 0.03, z_bar + 0.05),
            (xc + 1.30, y_bar + 0.03, z_bar + 0.05),
            0.056,
            0.056,
            HM_IRON_DARK,
            n=8,
            bevel=0.01,
            ao=0.10,
        )
        # Forged iron spear/diamond finials capping both ends of the banner rod
        for end_s in (-1.0, 1.0):
            fx = xc + end_s * 1.30
            tube(
                hm_gate,
                (fx - end_s * 0.06, y_bar + 0.02, z_bar + 0.03),
                (fx + end_s * 0.05, y_bar + 0.02, z_bar + 0.03),
                0.095,
                0.095,
                HM_IRON_MID,
                n=8,
                bevel=0.015,
                ao=0.08,
            )
            tube(
                hm_gate,
                (fx + end_s * 0.04, y_bar + 0.02, z_bar + 0.03),
                (fx + end_s * 0.24, y_bar + 0.02, z_bar + 0.03),
                0.088,
                0.016,
                HM_IRON_DARK,
                n=6,
                bevel=0.01,
                ao=0.08,
            )

        # Two sturdy wrought-iron wall-mount cantilever brackets + diagonal struts + bolted wall plates
        for bx_off in (-0.94, 0.94):
            bx = xc + bx_off
            # Collar gripping the banner rod
            tube(
                hm_gate,
                (bx - 0.08, y_bar + 0.01, z_bar + 0.01),
                (bx + 0.08, y_bar + 0.01, z_bar + 0.01),
                0.102,
                0.102,
                HM_IRON_DARK,
                n=8,
                bevel=0.014,
                ao=0.10,
            )
            # Horizontal cantilever arm tying banner rod squarely back into the masonry wall
            box(
                hm_gate,
                (bx, y_bar + 0.02, (z_bar + Z_WALL_EMBED) * 0.5),
                (0.12, 0.13, Z_WALL_EMBED - z_bar + 0.06),
                tint=HM_IRON_DARK,
                bevel=0.016,
                ao=0.14,
            )
            # Diagonal forged iron brace strut beneath the cantilever arm into the stonework
            tube(
                hm_gate,
                (bx, y_bar - 0.02, z_bar + 0.08),
                (bx, y_bar - 0.44, Z_WALL_FACE + 0.08),
                0.045,
                0.052,
                HM_IRON_MID,
                n=6,
                bevel=0.008,
                ao=0.12,
            )
            # Bolted vertical masonry wall escutcheon plate
            box(
                hm_gate,
                (bx, y_bar - 0.18, Z_WALL_FACE + 0.04),
                (0.24, 0.64, 0.18),
                tint=HM_IRON_DARK,
                bevel=0.02,
                ao=0.16,
            )
            for sy in (0.04, -0.40):
                box(
                    hm_gate,
                    (bx, y_bar + sy, Z_WALL_FACE - 0.05),
                    (0.07, 0.07, 0.06),
                    tint=HM_IRON_BOLT,
                    bevel=0.01,
                    ao=0.05,
                )

        # Center forged iron keystone strap tying the middle of the banner rod cleanly back into the wall
        tube(
            hm_gate,
            (xc - 0.07, y_bar + 0.01, z_bar + 0.01),
            (xc + 0.07, y_bar + 0.01, z_bar + 0.01),
            0.098,
            0.098,
            HM_IRON_MID,
            n=8,
            bevel=0.012,
            ao=0.10,
        )
        box(
            hm_gate,
            (xc, y_bar + 0.02, (z_bar + Z_WALL_EMBED) * 0.5),
            (0.11, 0.11, Z_WALL_EMBED - z_bar + 0.04),
            tint=HM_IRON_DARK,
            bevel=0.014,
            ao=0.12,
        )


build_saltpans_foreground_rim()
build_saltpans_surf_foam()
dress_aqueduct_piers()
dress_curved_stair_curb()
build_highmarch_gate_anchors()

fbx_dir = ROOT / "FBX"
export(fbx_dir, [sp_stone, sp_foam, hm_gate])
print(
    f"[SaltHighPolish] Exported FBX to {fbx_dir}: "
    f"SP_Polish_Stone={sp_stone.tris()} tris, "
    f"SP_Polish_Foam={sp_foam.tris()} tris, "
    f"HM_Polish_Gate={hm_gate.tris()} tris"
)
