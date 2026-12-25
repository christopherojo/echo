"""Builds precision P0 visual fix meshes for BuriedPass, Ashforge, and Awakening (Art/Blender/Antigravity/p0_fixes).

Exports compact, palette-matched FBXs directly into Unity's coordinate convention (via scenekit.export):
  BP_KeepFoundation.fbx  Stepped ashlar stone foundation skirt & buttresses grounding BuriedPass's west keep wall/tower.
  BP_BannerClean.fbx     Clean purple banner placed clear of BuriedPass's parapet/lanterns (streamer trailing over open snow).
  AF_BannerCrests.fbx    Solid 3D royal-violet branching-tree banner emblems covering Ashforge's sub-pixel vertical slivers.
  AW_ApronProps.fbx      Sculpted organic mossy limestone cladding & anchor boulders grounding Awakening Plaza's front slab.
  AW_ApronPlants.fbx     Greenwood-bar edge ferns, bushes, lilac sprigs & grass tufts softening the plaza-meadow seam.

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
from mathutils import Vector as V
from math import sin, cos, pi, radians

from scenekit import (
    Module, material, lin, hull, stone, box, tube, lump,
    leaf, tuft, frame, export,
)
from terrain_helpers import clamp, fern, bush, boulder_cluster

random.seed(2026)
bpy.ops.wm.read_factory_settings(use_empty=True)

bp_painted = material("BP_painted", "ffffff")
bp_leafy = material("BP_leafy", "ffffff")
af_leafy = material("AF_leafy", "ffffff")
aw_painted = material("AW_painted", "ffffff")
aw_leafy = material("AW_leafy", "ffffff")

BP_MASON = [lin(h) for h in ("8f8890", "7f7986", "9f9798", "767080", "968c88")]
BP_DEEP = lin("454560")
BP_SNOW = lin("e3eaf6")
BP_SNOW_BLUE = lin("a5a4e2")
BP_CRIMSON = lin("6f4fa6")
BP_WHITE = lin("efe6da")
BP_GOLD = lin("d3a04a")
BP_GOLD_LIT = lin("f3cb78")

AF_BANNER_CENTERS = [
    (-5.472, 3.203, 4.430),
    (10.108, 4.540, 20.715),
    (-21.759, 0.024, 15.409),
    (-4.201, 6.225, 31.330),
    (5.297, 6.228, 31.168),
    (11.528, 5.951, 48.230),
    (-9.472, 6.269, 50.230),
    (46.528, 12.230, 104.430),
    (63.528, 12.227, 103.430),
    (25.798, 10.626, 84.539),
    (70.934, 7.904, 69.757),
    (5.528, 10.902, 107.030),
    (-6.872, 10.826, 101.830),
]
AF_VIOLET = lin("5e3694")
AF_GOLD = lin("f0c66c")

AW_ROCK = [lin(h) for h in ("9b909c", "897e8f", "aea3a8", "7c7386", "a29699")]
AW_MOSS = lin("6e8438")
AW_MOSS_LIT = lin("a3b348")
AW_FERN = [lin(h) for h in ("6d8d3b", "87a645", "a2ba52", "5a7a34")]
AW_BUSH = [lin(h) for h in ("76943c", "95ae47", "b0c253")]
AW_LILAC = [lin(h) for h in ("a384d1", "bc9fe8", "8d6dbf")]
AW_BLOSSOM = [lin(h) for h in ("f4a2b8", "f8bed0", "fde0e7")]
AW_SNOW_FLOWER = lin("faf4e6")


def sheet_2sided(module, rows, paint):
    """Double-sided curved cloth sheet with clean outward shading."""
    n = len(rows[0])
    pts = [V(p) for r in rows for p in r]
    for k in range(len(rows) - 1):
        for i in range(n - 1):
            f = [k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1]
            c_front = [paint(pts[j], 1.0) for j in f]
            c_back = [paint(pts[j], 0.78) for j in f]
            module.add([pts[j] for j in f], [[0, 1, 2, 3]], [c_front])
            module.add([pts[j] for j in f], [[3, 2, 1, 0]], [c_back])


def build_bp_keep_foundation():
    """Grounds BuriedPass's west keep wall & south tower (Ux -13.8..-7.05, Uz -4.63..8.99) deep into the snow slope."""
    m = Module("BP_KeepFoundation", bp_painted)

    # Main wall footing directly under BX=-8.4 (x -9.7..-7.2, z -4.7..9.0), descending from y=+0.15 to y=-13.2.
    bx = -8.55
    for k in range(18):
        y_top = 0.12 - k * 0.74
        y_mid = y_top - 0.37
        batter = min(0.95, k * 0.055)
        shade = clamp(k * 0.042, 0.0, 0.52)
        z = -4.65
        while z < 8.95:
            wide = min(random.uniform(1.0, 1.8), 9.05 - z)
            zz = z + wide * 0.5
            stone(
                m, (bx + batter * 0.35, y_mid, zz), (2.45 + batter, 0.73, wide * 0.99),
                rough=0.045, chips=random.choice((0, 1, 2)),
                tint=random.choice(BP_MASON).lerp(BP_DEEP, shade),
                bevel=0.055, ao=0.22,
            )
            z += wide

    # South & north heavy corner tower piers extending deep into the snow slope (-13.5..+0.25).
    for sz in (-2.9, 6.9):
        for k in range(19):
            y_top = 0.25 - k * 0.72
            y_mid = y_top - 0.36
            batter = min(1.25, k * 0.068)
            shade = clamp(k * 0.042, 0.0, 0.55)
            side = 1.95 + batter
            stone(
                m, (-8.5, y_mid, sz), (side, 0.71, side),
                rough=0.05, chips=2,
                tint=random.choice(BP_MASON).lerp(BP_DEEP, shade),
                bevel=0.06, ao=0.22,
            )
            if k in (1, 5, 10) and sz < 0:
                stone(
                    m, (-8.5, y_top + 0.06, sz), (side + 0.22, 0.16, side + 0.22),
                    rough=0.03, chips=1,
                    tint=BP_SNOW.lerp(BP_SNOW_BLUE, 0.28),
                    bevel=0.04, ao=0.1,
                )

    # Sloped masonry buttresses anchoring the south-west & south-east corners tightly into the snowfield.
    for cx, cz, bw, bd in ((-7.45, -3.55, 0.85, 0.85), (-9.40, -3.55, 0.95, 0.90), (-8.45, -4.05, 1.15, 0.90)):
        for k in range(12):
            y_mid = -0.35 - k * 0.85
            batter = k * 0.095
            stone(
                m, (cx + batter * 0.22, y_mid, cz - batter * 0.30), (bw + batter * 0.42, 0.84, bd + batter * 0.48),
                rough=0.045, chips=2,
                tint=random.choice(BP_MASON).lerp(BP_DEEP, clamp(k * 0.055, 0.0, 0.55)),
                bevel=0.05, ao=0.22,
            )
            if k == 0:
                stone(
                    m, (cx + 0.05, 0.12, cz - 0.05), (bw + 0.15, 0.14, bd + 0.15),
                    rough=0.03, chips=1, tint=BP_SNOW.lerp(BP_SNOW_BLUE, 0.22), bevel=0.04, ao=0.1,
                )

    # Tight inner backing core tucked INSIDE the masonry pier so zero dark flat box ever pokes into the snowfield.
    box(m, (-8.85, -6.5, 2.1), (1.9, 13.0, 11.4), tint=BP_DEEP, bevel=0.04, ao=0.25)

    return m


def build_bp_banner_clean():
    """Clean purple banner placed off the south-west parapet rim, clear of both lanterns & walkway.
    Streamer flies gently EAST-SOUTH-EAST (+X, -Z) along the open outer rim away from the lanterns.
    """
    m_stone = Module("BP_BannerCleanStone", bp_painted)
    m_cloth = Module("BP_BannerCleanCloth", bp_leafy)

    at = V((-3.05, -0.05, -5.18))
    tall = 4.65
    wide = 1.05
    yaw = 14.0
    right = V((cos(radians(yaw)), 0, -sin(radians(yaw))))
    away = V((sin(radians(yaw)), 0, cos(radians(yaw))))

    stone(m_stone, at + V((0, 0.22, 0)), (0.72, 0.65, 0.72), yaw, rough=0.04, chips=2, tint=random.choice(BP_MASON), bevel=0.05)
    tube(m_stone, at, at + V((0, tall + 0.52, 0)), 0.072, 0.055, BP_GOLD * 0.78, n=7, bevel=0)
    lump(m_stone, at + V((0, tall + 0.66, 0)), 0.14, BP_GOLD_LIT, squash=1.3, n=8, bevel=0, ao=0)
    bar = at + V((0, tall + 0.12, 0)) + right * (wide * 0.56)
    tube(m_stone, bar - right * (wide * 0.64), bar + right * (wide * 0.64), 0.045, 0.045, BP_GOLD, n=6, bevel=0)

    hang = lambda u, v: bar + right * (u - 0.5) * wide + V((0, -0.06 - v * tall * 0.62, 0)) - away * (0.04 + 0.07 * v * sin(1.1 + v * 3.8 + u * 2.0))
    rows = [[hang(u, v - (0.09 * (1 - abs(2 * u - 1)) if v == 1 else 0)) for u in np.linspace(0, 1, 7)] for v in np.linspace(0, 1, 9)]

    def dye(p, mult):
        is_trim = abs((p - bar).dot(right)) > wide * 0.40 or (bar.y - p.y) > tall * 0.54
        return (BP_WHITE if is_trim else BP_CRIMSON) * mult

    sheet_2sided(m_cloth, rows, dye)

    # Streamer flying cleanly SOUTH-EAST (+X, -Z) away from both lanterns and clear of the parapet!
    tip = at + V((0, tall + 0.42, 0))
    fly = V((0.88, -0.02, -0.47)).normalized()
    ribbon = [[tip + fly * (0.12 + 2.25 * t) + V((0, 0.18 * sin(0.8 + t * 5.0) * t - e * (0.36 - 0.24 * t), 0)) + away * (0.14 * sin(1.6 + t * 5.5) * t) for e in (0, 1)] for t in np.linspace(0, 1, 11)]
    sheet_2sided(m_cloth, ribbon, lambda p, mult: BP_CRIMSON * mult)

    return m_stone, m_cloth


def build_af_banner_crests():
    """Solid watertight 3D royal-violet branching-tree emblems covering the sub-pixel vertical slivers on Ashforge's 13 linen banners."""
    m = Module("AF_BannerCrests", af_leafy)
    s = 1.3 * 0.36

    # Solid 3D cylindrical tubes (n=6) never cull from any angle or distance, eliminating sub-pixel gaps completely!
    strokes = (
        ((0.0, -1.04), (0.0, 0.96), 0.135),      # central trunk
        ((0.0, -0.30), (-0.48, 0.14), 0.125),    # left diagonal branch
        ((-0.48, 0.14), (-0.48, 0.68), 0.115),   # left upright tip
        ((0.0, -0.02), (0.48, 0.40), 0.125),     # right diagonal branch
        ((0.48, 0.40), (0.48, 0.86), 0.115),     # right upright tip
        ((0.0, -0.68), (0.36, -0.36), 0.115),    # right root diagonal
        ((0.36, -0.36), (0.36, -0.02), 0.105),   # right root upright
    )

    for (ux, uy, uz) in AF_BANNER_CENTERS:
        # Place cleanly 0.04m proud of the old sliver (uz - 0.04) toward camera (-Z), staying totally clear of cloth (uz + 0.05..0.19).
        center = V((ux, uy + 0.04, uz - 0.040))
        for p, q, rad in strokes:
            a = center + V((p[0] * s, p[1] * s, 0.0))
            b = center + V((q[0] * s, q[1] * s, 0.0))
            tube(m, a, b, rad * s, rad * s * 0.92, AF_VIOLET, n=6, bevel=0, ao=0)
            lump(m, a, rad * s * 1.05, AF_VIOLET, squash=0.65, n=6, bevel=0, ao=0, jitter=0)
            lump(m, b, rad * s * 1.05, AF_VIOLET, squash=0.65, n=6, bevel=0, ao=0, jitter=0)

        # Kiln-gold diamond emblem heart centered at the fork
        d_c = center + V((0.0, 0.04 * s, -0.032))
        box(m, d_c, (s * 0.28, s * 0.28, 0.03), 0, tint=AF_GOLD, roll=45.0, bevel=0, ao=0, jitter=0)

    return m


def build_aw_plaza_apron_trim():
    """Organic Greenwood-bar rocky trim & lush edge ferns/grass tufts dressing Awakening Plaza's front stone apron."""
    m_props = Module("AW_ApronProps", aw_painted)
    m_plants = Module("AW_ApronPlants", aw_leafy)
    moss_caps = [AW_MOSS, AW_MOSS_LIT]

    def apron_y(x, z):
        if z >= -6.0:
            return -0.02
        if z >= -6.5:
            return -0.02 + (-0.80 + 0.02) * ((z + 6.0) / -0.5)
        if z >= -7.0:
            return -0.80 + (-2.80 + 0.80) * ((z + 6.5) / -0.5)
        if z >= -7.5:
            return -2.80 + (-3.05 + 2.80) * ((z + 7.0) / -0.5)
        return -3.05 + (-3.72 + 3.05) * clamp((z + 7.5) / -2.0)

    # 1. Irregular natural mossy boulder strata wrapping the front cliff apron (organic heights & angles, zero boxy wall!).
    x = -8.7
    while x <= 8.8:
        rad_top = random.uniform(0.95, 1.45)
        z_face = -6.55 + random.uniform(-0.32, 0.22)
        boulder_cluster(
            m_props, x, z_face, rad_top,
            lambda px, pz: -0.95 + random.uniform(-0.20, 0.14),
            AW_ROCK, moss_caps, sunk=0.30, tall=0.82, moss=0.76,
        )
        # Stepped lower skirt boulder settling smoothly into the meadow at Y=-2.2..-3.9.
        z_toe = -7.35 + random.uniform(-0.35, 0.30)
        boulder_cluster(
            m_props, x + random.uniform(-0.4, 0.4), z_toe,
            random.uniform(0.88, 1.42), apron_y, AW_ROCK, moss_caps,
            sunk=0.46, tall=0.70, moss=0.78,
        )
        x += random.uniform(1.05, 1.55)

    for (bx, bz, br) in (
        (-8.8, -5.8, 1.15), (-9.4, -6.9, 1.35), (-7.9, -7.8, 0.95),
        (8.8, -5.8, 1.12), (9.3, -6.8, 1.30), (7.8, -7.7, 0.98),
        (-5.2, -8.3, 0.85), (-1.4, -8.6, 0.92), (2.6, -8.4, 0.88), (5.8, -8.1, 0.82),
    ):
        boulder_cluster(m_props, bx, bz, br, apron_y, AW_ROCK, moss_caps, sunk=0.44, tall=0.70, moss=0.78)

    # 2. Lush ferns, flowering bushes, lilac sprigs & grass tufts carpeting lip seam & lower meadow transition!
    for _ in range(78):
        px = random.uniform(-8.6, 8.6)
        pz = random.uniform(-6.50, -5.80)
        py = min(-0.06, apron_y(px, pz)) - 0.04
        r = random.random()
        if r < 0.56:
            tuft(m_plants, (px, py, pz), random.uniform(0.24, 0.42), random.randint(7, 10), tints=(AW_FERN[3], AW_FERN[2]))
        else:
            fern(m_plants, (px, py - 0.04, pz), random.uniform(0.40, 0.68), AW_FERN, random.randint(6, 8))

    for _ in range(135):
        px = random.uniform(-10.4, 10.4)
        pz = random.uniform(-9.4, -6.75)
        py = apron_y(px, pz) - 0.04
        roll = random.random()
        if roll < 0.34:
            tuft(m_plants, (px, py, pz), random.uniform(0.28, 0.56), random.randint(7, 10), tints=(AW_FERN[3], AW_FERN[2]))
        elif roll < 0.68:
            fern(m_plants, (px, py, pz), random.uniform(0.55, 1.08), AW_FERN, random.randint(7, 9))
        elif roll < 0.89:
            bl = (AW_SNOW_FLOWER, AW_BLOSSOM[1]) if random.random() < 0.55 else None
            bush(m_plants, (px, py, pz), random.uniform(0.45, 0.94), AW_BUSH, AW_FERN[3], blossom_tint=bl, blossom_prob=0.32)
        else:
            at = V((px, py, pz))
            sz = random.uniform(0.46, 0.72)
            tint = random.choice(AW_LILAC)
            for _ in range(random.randint(4, 6)):
                lean = V((random.uniform(-0.3, 0.3), 1.0, random.uniform(-0.3, 0.3))).normalized()
                rt = at + V((random.uniform(-0.18, 0.18), 0, random.uniform(-0.18, 0.18))) * sz
                for k in range(6):
                    t = 0.4 + 0.6 * k / 6.0
                    a = k * 2.4
                    out = V((cos(a), 0.25, sin(a))).normalized()
                    leaf(m_plants, rt + lean * (sz * t) + out * 0.04, out.cross(lean).normalized(), lean, sz * 0.11 * (1.2 - t * 0.5), 0.7, tint * random.uniform(0.88, 1.12))
            tuft(m_plants, at, sz * 0.4, 5, tints=(AW_FERN[3], AW_FERN[1]))

    for (hx, hz, hs) in ((-8.9, -6.5, 0.98), (-8.1, -7.2, 0.85), (8.9, -6.4, 0.95), (8.0, -7.3, 0.88), (-4.0, -7.7, 0.86), (4.2, -7.6, 0.86)):
        hy = apron_y(hx, hz) - 0.05
        bush(m_plants, (hx, hy, hz), hs, AW_BUSH, AW_FERN[3], blossom_tint=(AW_SNOW_FLOWER, AW_BLOSSOM[1]), blossom_prob=0.35)
        fern(m_plants, (hx + random.uniform(-0.6, 0.6), hy, hz - 0.35), 0.82, AW_FERN, 8)

    # Extra pear-root seating tufts around (-5.48, 0.8) so the root fins settle softly into stone/moss!
    for k in range(9):
        ang = 2 * pi * k / 9.0 + random.uniform(-0.18, 0.18)
        rx, rz = -5.48 + cos(ang) * random.uniform(0.95, 1.55), 0.8 + sin(ang) * random.uniform(0.95, 1.55)
        if k % 2 == 0:
            tuft(m_plants, (rx, -0.02, rz), random.uniform(0.18, 0.30), 6, tints=(AW_FERN[3], AW_FERN[2]))
        else:
            fern(m_plants, (rx, -0.03, rz), random.uniform(0.32, 0.50), AW_FERN, 6)

    return m_props, m_plants


bp_found = build_bp_keep_foundation()
bp_ban_st, bp_ban_cl = build_bp_banner_clean()
af_crests = build_af_banner_crests()
aw_props, aw_plants = build_aw_plaza_apron_trim()

modules = [bp_found, bp_ban_st, bp_ban_cl, af_crests, aw_props, aw_plants]
export(ROOT / "FBX", modules)
print("[p0_fixes]", {m.name: m.tris() for m in modules})
