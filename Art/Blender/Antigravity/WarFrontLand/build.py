"""Builds WarFront's true D51 sculpted coastal battlefield landscape (Art/Blender/Antigravity/WarFrontLand).

Covers War Front Battlefield -> Silent Road -> Saltcoast Overlook -> Market/TideLock coastal flanks (Z 215..374),
stopping cleanly before Claude's SaltcoastLand (Z >= 373). Exports to FBX/:
  WF_SculptedGround.fbx   Continuous vertex-painted terrain (churned battlefield mud, olive/straw coastal grass,
                          blast-crater scars, stratified sunlit chalk/ochre sea cliffs, seabed).
  WF_SculptedProps.fbx    Embedded weathered battle-lane flagstones, broken stone barricades, mossy parapet ruins,
                          palisade timber stakes & abandoned spear shafts, chalk cliff boulders, offshore sea-arch
                          & sea stacks, ruined eastern headland watchtower.
  WF_SculptedPlants.fbx   Windswept golden straw sheaves, coastal grass tufts, daisies, cliff ivy & bougainvillea.
  WF_SculptedWater.fbx    Animated Echo/Water turquoise sea (Y = -14.0) with layered white surf foam around cliffs & stacks.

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

from landkit import smooth, rough, spread
from scenekit import (
    Module, material, lin, hull, stone, box, tube, lump,
    flower, leaf, tuft, frame, export, digest, SUN, FOAM,
)
from terrain_helpers import (
    clamp, smooth_s, embedded_flagstones, stepping_stone, boulder_cluster,
    ruined_wall_run, grass_sheaf,
)
import land

random.seed(1721)
bpy.ops.wm.read_factory_settings(use_empty=True)

class Soft(Module):
    """Smooth-shaded rolling coastal meadow where gentle, crisp flat rock on steep chalk cliffs."""
    def build(self):
        o = super().build()
        for p in o.data.polygons:
            p.use_smooth = p.normal.z > 0.62
        return o

ground_mat = material("WF_ground", "ffffff")
painted_mat = material("WF_painted", "ffffff")
leafy_mat = material("WF_leafy", "ffffff")
sea_mat = material("WF_sea", "1f8c93")

ground = Soft("WF_SculptedGround", ground_mat)
props = Module("WF_SculptedProps", painted_mat)
plants = Module("WF_SculptedPlants", leafy_mat)
sea = Module("WF_SculptedWater", sea_mat)

L = land.WarFrontLand()
h_at = lambda x, z: float(L(L.ground, x, z))
in_at = lambda x, z: float(L(L.inside, x, z))
coast_at = lambda z: float(land.coast_x(z))

# ---- Coastal Battlefield Palette (matching docs/splashart/09-war-front.png & 10-saltcoast.png) ----
GRASS_BASE = lin("788940")
GRASS_LIT = lin("9fa752")
GRASS_DARK = lin("596b34")
STRAW_TINTS = [lin(h) for h in ("8c8a44", "cca958", "ebd28c")]
MUD_BASE = lin("9e7552")
MUD_WORN = lin("c29b70")
MUD_SCORCH = lin("634d3e")
CHALK = [lin(h) for h in ("f0e8da", "e4daca", "f7f1e6", "d6c9b8")]
OCHRE = lin("cfab7d")
WET_ROCK = lin("6c675d")
FLAG_WAR = [lin(h) for h in ("bdb0a0", "afa294", "c7baaa", "9d938b")]
WALL_STONE = [lin(h) for h in ("c8bba8", "b9ac99", "d3c7b4", "a69b8e")]
TIMBER_DARK = [lin(h) for h in ("75543e", "654734", "866149")]
IRON_MUTED = lin("4d4a52")
IVY_TINTS = [lin(h) for h in ("6d883c", "88a14a", "546e32")]
BOUG_TINTS = [lin(h) for h in ("d44a96", "e66bb0", "be3d84", "ed8cc2")]
WHITE_DAISY = lin("faf4e8")

SEA_STACKS = (
    (-3.2, 266.0, 2.0, -4.5), (-7.2, 273.0, 1.5, -8.2), (-4.2, 280.0, 2.3, -3.5),
    (-10.5, 284.0, 1.8, -8.8), (-6.8, 291.0, 2.0, -6.4), (-14.8, 277.0, 2.1, -6.8),
    (-18.0, 289.0, 1.5, -9.2), (-6.2, 301.0, 1.6, -8.0), (-22.0, 270.0, 1.9, -8.2),
    (-18.5, 319.0, 2.4, -4.8), (-26.0, 332.0, 2.8, -2.5), (-14.5, 348.0, 2.1, -5.6),
)


def lay_ground():
    """Continuous terrain mesh from X -26..70, Z 215..374 with smooth per-vertex normals and seamless slope blending."""
    xs = spread((-26, -6, 1.5), (-6, 32, 0.56), (32, 54, 1.4), (54, 70, 2.8))
    zs = spread((215, 272, 0.62), (272, 300, 0.85), (300, 342, 1.15), (342, 374, 1.6))
    x, z = np.meshgrid(xs, zs)

    on_f = L(L.inside, x, z)
    step_min = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    rng = np.random.default_rng(1722)
    # Keep roadside slope grid clean and unskewed so meadow transitions smoothly without sliver triangles.
    loose = np.where(on_f < -2.0, 0.16, 0.0) * step_min
    x = np.clip(x + rng.uniform(-1.0, 1.0, x.shape) * loose, xs[0], xs[-1])
    z = np.clip(z + rng.uniform(-1.0, 1.0, z.shape) * loose, zs[0], zs[-1])

    y = L(L.ground, x, z)
    # Smooth analytic per-vertex normals from the continuous heightfield (eliminates per-triangle brown cuts!).
    eps = 0.55
    dhdx = (L(L.ground, x + eps, z) - L(L.ground, x - eps, z)) / (2.0 * eps)
    dhdz = (L(L.ground, x, z + eps) - L(L.ground, x, z - eps)) / (2.0 * eps)
    nlen = np.sqrt(dhdx * dhdx + 1.0 + dhdz * dhdz)
    vnx, vny, vnz = -dhdx / nlen, 1.0 / nlen, -dhdz / nlen
    v_sun = np.maximum(0.0, vnx * SUN.x + vny * SUN.y + vnz * SUN.z)

    worn = L(L.worn, x, z)
    broad = rough(x, z, 10.5, 201, 2)
    patch = rough(x, z, 3.4, 203, 2)
    fine = rough(x, z, 1.05, 209, 2)

    m, n = x.shape
    pts = [V((float(x[k, i]), float(y[k, i]), float(z[k, i]))) for k in range(m) for i in range(n)]
    faces, colors = [], []

    # Precompute smooth per-vertex colours so adjacent triangles share identical blended values at every shared vertex.
    v_cols = []
    for k in range(m):
        for i in range(n):
            px, py, pz = float(x[k, i]), float(y[k, i]), float(z[k, i])
            b, p, f = float(broad[k, i]), float(patch[k, i]), float(fine[k, i])
            w = float(worn[k, i])
            v_up = float(vny[k, i])
            tone = 0.85 + 0.15 * float(v_sun[k, i])
            is_sea_cliff = px < (float(land.coast_x(pz)) + 4.8)

            if v_up < 0.78 and is_sea_cliff:
                layer = py / 1.15 + b * 1.6 + f * 0.25
                idx = int(math.floor(layer)) % len(CHALK)
                c = CHALK[idx].lerp(CHALK[(idx + 1) % len(CHALK)], clamp(0.5 + f * 0.45))
                c = c.lerp(OCHRE, clamp(p * 0.85 + 0.12, 0.0, 0.56))
                c = c.lerp(WET_ROCK, clamp((-10.8 - py) / 3.4, 0.0, 0.88))
                v_cols.append(c * tone)
                continue

            # Base sunlit coastal olive grass blending into golden straw on Silent Road hillside.
            grass = GRASS_BASE.lerp(GRASS_LIT, clamp(0.5 + p * 0.85 + b * 0.5))
            grass = grass.lerp(GRASS_DARK, clamp(-b * 0.9 - f * 0.35))
            straw_mix = clamp((pz - 258.0) / 16.0) * clamp((px - 12.5) / 8.0) * 0.58 + clamp((py - 4.0) / 10.0) * 0.35
            grass = grass.lerp(STRAW_TINTS[1], clamp(straw_mix, 0.0, 0.65))

            # Smooth continuous slope-to-earth transition only on genuinely steep inland bluffs (zero flat-triangle cuts!).
            steep_mix = smooth_s(0.75, 0.44, v_up)
            if steep_mix > 0.001:
                slope_earth = GRASS_DARK.lerp(MUD_BASE, 0.55).lerp(WALL_STONE[3], clamp((0.64 - v_up) * 1.6))
                grass = grass.lerp(slope_earth, steep_mix * 0.82)

            # Churned mud road & trampled charge lanes.
            mud = MUD_BASE.lerp(MUD_WORN, clamp(0.4 + f * 0.45 + p * 0.4)).lerp(MUD_SCORCH, clamp(-b * 1.15 - 0.1))
            c = grass.lerp(mud, clamp(w, 0.0, 1.0))

            # Scorched dark earth inside blast craters.
            for cx, cz, rad, _ in land.CRATERS:
                cr = math.hypot(px - cx, pz - cz)
                if cr < rad * 1.18:
                    c = c.lerp(MUD_SCORCH, clamp(1.0 - cr / (rad * 1.18)) * 0.78)

            if py < -11.0:
                c = c.lerp(WET_ROCK, clamp((-11.0 - py) / 3.0, 0.0, 0.9))
            v_cols.append(c * tone)

    for k in range(m - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            if max(y[q] for q in ring) < land.SEA_LEVEL - 0.8:
                continue
            mx = 0.25 * sum(float(x[q]) for q in ring)
            mz = 0.25 * sum(float(z[q]) for q in ring)
            if 2.6 < mx < 17.4 and 290.5 < mz < 307.2:
                continue
            if 4.2 < mx < 33.4 and 309.5 < mz < 339.8:
                continue
            flat = abs(y[ring[0]] - y[ring[2]]) <= abs(y[ring[1]] - y[ring[3]])
            tris = ((0, 1, 2), (0, 2, 3)) if flat else ((0, 1, 3), (1, 2, 3))
            for tri in tris:
                q = [ring[t] for t in tri]
                ids = [p[0] * n + p[1] for p in q]
                a, b_pt, c_pt = (pts[idx] for idx in ids)
                nrm = (b_pt - a).cross(c_pt - a)
                if nrm.length < 1e-6:
                    continue
                if nrm.y < 0.0:
                    ids = ids[::-1]
                faces.append(ids)
                colors.append([v_cols[idx] for idx in ids])
    ground.add(pts, faces, colors)


def lay_battle_stones_and_props():
    """Weathered battle-lane flagstones, broken stone barricades, palisades, spears, chalk sea-cliffs & watchtower."""
    # Mottled damp/dry mud patches across WarFront battle road & Silent Road.
    for _ in range(340):
        pz = random.uniform(219.0, 289.2)
        px = float(land.road_mid_x(pz)) + random.gauss(0.0, 2.3)
        if in_at(px, pz) < 0.1:
            continue
        rad = random.uniform(0.24, 0.62)
        cnt = random.randint(7, 9)
        turn = random.uniform(0, pi)
        py = h_at(px, pz) + 0.004
        ring = []
        for k in range(cnt):
            a = 2 * pi * k / cnt
            r = rad * random.uniform(0.75, 1.08)
            dx, dz = cos(a) * r, sin(a) * r * 0.6
            ring.append(V((px + dx * cos(turn) - dz * sin(turn), py, pz + dx * sin(turn) + dz * cos(turn))))
        tint = (MUD_WORN if random.random() < 0.52 else MUD_BASE.lerp(MUD_SCORCH, 0.36)) * random.uniform(0.90, 1.04)
        ground.add(ring, [list(range(cnt))[::-1]], [tint])

    # Cohesive weathered flagstone roadbed along WarFront lane (no isolated orphan slabs in empty mud!).
    def road_flag_keep(x, z):
        if abs(z - 238.0) < 2.25 or abs(z - 250.0) < 2.25:
            return False
        # Stronger stone continuity down the road spine, fraying organically along the worn edges & charge approaches.
        edge_bias = 0.34 - 0.26 * clamp((abs(x - 13.0) - 1.35) / 1.45)
        charge_wear = min(1.0, min(abs(z - 238.0), abs(z - 250.0)) / 4.2)
        nval = noise.noise(V((x * 0.24, 3.3, z * 0.22)))
        return (nval + edge_bias * (0.45 + 0.55 * charge_wear)) > -0.02

    embedded_flagstones(
        props, [(10.1, 214.2), (15.9, 214.2), (15.9, 257.2), (10.1, 257.2)],
        FLAG_WAR, h_at,
        keep_fn=road_flag_keep,
        size=(0.62, 1.95), askew=10, lift=0.015, moss_fn=lambda x, z: 0.24 + 0.32 * clamp((abs(x - 13.0) - 1.7) / 1.4),
    )

    # Organic weathered curb / road-edge border stones framing both flanks of the cobblestone road!
    for side in (-1, 1):
        z_cur = 214.6
        while z_cur < 256.8:
            # Pause cleanly where the two remembered armies trample across the road.
            if abs(z_cur - 238.0) < 2.7 or abs(z_cur - 250.0) < 2.7:
                z_cur += 0.95
                continue
            gap_n = noise.noise(V((side * 3.7, 9.2, z_cur * 0.21)))
            if gap_n < -0.22:
                z_cur += random.uniform(0.75, 1.35)
                continue
            long_s = random.uniform(0.68, 1.18)
            wide_s = random.uniform(0.36, 0.52)
            cx = 13.0 + side * (3.18 + random.uniform(-0.14, 0.16) + 0.14 * sin(z_cur * 0.38))
            cz = z_cur + long_s * 0.5
            cy = h_at(cx, cz)
            stone(
                props,
                (cx, cy - 0.04, cz),
                (wide_s, 0.22, long_s * 0.94),
                yaw=random.uniform(-6.0, 6.0),
                rough=0.055,
                chips=random.choice((1, 2)),
                tint=random.choice(FLAG_WAR).lerp(WALL_STONE[0], 0.4) * random.uniform(0.88, 1.03),
                moss=random.uniform(0.28, 0.52),
                bevel=0.032,
                ao=0.18,
            )
            # Tuck 1-2 sunken cobble pebbles beside the curb stone to ground the mud-to-grass edge.
            if random.random() < 0.65:
                px = cx - side * random.uniform(0.28, 0.55)
                pz = cz + random.uniform(-0.35, 0.35)
                stepping_stone(props, px, pz, random.uniform(0.14, 0.26), h_at, FLAG_WAR, moss=0.35)
            z_cur += long_s + random.uniform(0.06, 0.24)
    # Sparse coastal stepping stones along Silent Road bend (Z 260..289).
    for _ in range(46):
        sz = random.uniform(260.5, 289.2)
        cx = float(land.road_mid_x(sz))
        sx = cx + random.gauss(0.0, 2.1)
        if in_at(sx, sz) > 0.3:
            stepping_stone(props, sx, sz, random.uniform(0.28, 0.62), h_at, FLAG_WAR, moss=0.14)

    # Half-buried stone barricades & broken field walls right beside the battlefield lane (Z 226..257)!
    for a, b, tf in (
        ((-6.0, 232.0), (4.2, 235.5), lambda t: 0.95 + 0.55 * sin(t * pi)),
        ((21.6, 233.0), (31.0, 236.5), lambda t: 1.05 + 0.45 * cos(t * 2.2)),
        ((-8.5, 255.0), (4.2, 257.6), lambda t: 1.15 + 1.05 * t),
        ((21.8, 257.6), (34.5, 254.0), lambda t: 2.1 - 1.0 * t),
        ((22.0, 243.5), (29.5, 245.5), lambda t: 0.9 + 0.5 * sin(t * 2.9)),
        ((2.2, 246.5), (4.3, 248.2), lambda t: 0.85 + 0.35 * t),
        # Silent Road mossy parapet ruin stones guarding the chalk cliff drop!
        ((6.4, 275.0), (6.4, 289.0), lambda t: 0.42 + 0.35 * (1.0 if sin(t * 14.0) > 0.1 else 0.0)),
    ):
        ruined_wall_run(props, a, b, h_at, tf, WALL_STONE, deep=0.72, course=0.44, moss=0.22)

    # Broken wooden palisade stakes & planted spears pushed outside existing WF_Stakes/WF_Banner* so zero clipping!
    for bx, bz, yaw_b, n_stk in (
        (-0.8, 231.0, 22, 5), (26.4, 231.2, -20, 5),
        (-1.2, 241.5, 26, 5), (26.8, 242.2, -24, 5),
        (-0.6, 252.8, 16, 4), (26.6, 253.8, -18, 5),
    ):
        put = frame((bx, h_at(bx, bz) - 0.15, bz), yaw_b)
        for k in range(n_stk):
            lx = (k - n_stk * 0.5) * 0.72 + random.uniform(-0.1, 0.1)
            tall = random.uniform(1.4, 2.35)
            lean_x = random.uniform(-0.22, 0.22)
            lean_z = random.uniform(-0.55, -0.25)
            tube(props, put((lx, -0.35, 0.0)), put((lx + lean_x, tall, lean_z)), 0.10, 0.032, random.choice(TIMBER_DARK), n=6, bevel=0.01)
        # Cross lash beam.
        tube(props, put((-n_stk * 0.34, 0.65, -0.18)), put((n_stk * 0.34, 0.55, -0.18)), 0.065, 0.055, TIMBER_DARK[0], n=6, bevel=0.01)

    # Scattered battlefield spears stuck in mud berms & craters (well outside playable floor!).
    for _ in range(28):
        side = random.choice((-1, 1))
        sx = (random.uniform(1.2, 4.4) if side < 0 else random.uniform(21.6, 26.8))
        sz = random.uniform(227.0, 256.5)
        sy = h_at(sx, sz)
        top = V((sx + random.uniform(-0.5, 0.5), sy + random.uniform(1.6, 2.5), sz + random.uniform(-0.5, 0.5)))
        tube(props, (sx, sy - 0.2, sz), top, 0.038, 0.032, random.choice(TIMBER_DARK), n=5, bevel=0.0)
        d = (top - V((sx, sy, sz))).normalized()
        tube(props, top, top + d * 0.38, 0.052, 0.008, IRON_MUTED, n=4, bevel=0.0)

    # Stratified chalk/ochre cliff columns plunging down to sea (warmer ochre bedding so never stark white!).
    def chalk_col(x0, z0, wide, top_y, foot_y, lean):
        cnt, spin, pts = 7, random.uniform(0, 1.0), []
        for cy, grow, off in ((top_y, 0.84, 0.0), (top_y - 0.6, 1.0, 0.12), (top_y + (foot_y - top_y) * 0.46, 1.1, 0.48), (foot_y, 1.48, 1.0)):
            for k in range(cnt):
                a = spin + 2 * pi * k / cnt
                r = wide * grow * random.uniform(0.8, 1.06)
                pts.append(V((x0 + cos(a) * r - lean * off, cy + random.uniform(-0.22, 0.1) * (cy < top_y - 0.1), z0 + sin(a) * r)))
        col_tint = random.choice(CHALK).lerp(OCHRE, random.uniform(0.08, 0.34))
        hull(props, pts, col_tint, bevel=0.06, ao=0.22, jitter=0.05, edge=0.09)

    zc = 248.0
    while zc < 372.0:
        step = random.uniform(1.7, 2.8)
        cx = coast_at(zc)
        chalk_col(cx + random.uniform(0.1, 0.7), zc, step * 0.85, h_at(cx + 0.9, zc) - 0.22, land.SEA_LEVEL - 0.8, random.uniform(0.8, 2.0))
        if random.random() < 0.72 and not (308 < zc < 340):
            ledge_y = random.uniform(-10.2, -2.8)
            w_s = random.uniform(0.95, 1.75)
            ax, az = cx - random.uniform(1.3, 2.6), zc + random.uniform(-0.5, 0.5)
            chalk_col(ax, az, w_s, ledge_y, land.SEA_LEVEL - 0.8, random.uniform(0.4, 1.2))
            if random.random() < 0.62:
                lump(props, (ax, ledge_y + 0.04, az), w_s * 0.85, GRASS_BASE, squash=0.22, n=9, bevel=0, ao=0)
        zc += step

    # Offshore chalk sea stacks + dramatic natural sea arch framing the Saltcoast Overlook vista!
    for sx, sz, rad, top_y in SEA_STACKS:
        for k in range(3):
            a = 2.1 * k
            chalk_col(sx + cos(a) * rad * 0.5 * (k > 0), sz + sin(a) * rad * 0.5 * (k > 0),
                      rad * (1.0 if k == 0 else 0.72), top_y - k * 1.5, land.SEA_LEVEL - 0.8, 0.0)
        lump(props, (sx, top_y + 0.03, sz), rad * 0.82, GRASS_LIT, squash=0.24, n=9, bevel=0, ao=0)

    ax, az = -36.0, 294.0
    for sx in (-5.8, 5.8):
        for tier in range(6):
            ya = -14.8 + tier * 2.5
            wa = 4.2 - tier * 0.2
            lump(props, (ax + sx, ya + 1.2, az), wa * 0.55, random.choice(CHALK).lerp(WET_ROCK, clamp((1 - tier) * 0.5, 0, 0.7)), squash=0.9, n=10, bevel=0.05, ao=0.18)
    for k in range(5):
        u = (k - 2) * 2.5
        ay = 1.6 + (1.0 - (u / 6.0) ** 2) * 2.1
        lump(props, (ax + u, ay, az), 2.1, random.choice(CHALK), squash=0.65, n=10, bevel=0.05, ao=0.15)
    lump(props, (ax, 3.8, az), 3.4, GRASS_BASE, squash=0.22, n=9, bevel=0, ao=0.04)

    # Ruined coastal watchtower silhouette on the eastern headland ridge overlooking Silent Road (X=40, Z=268)!
    tx, tz = 40.0, 268.0
    ty = h_at(tx, tz) - 0.8
    for tier in range(8):
        yc = ty + tier * 1.1
        for k in range(8):
            if tier >= 5 and k in (3, 4, 5):
                continue
            if tier >= 7 and k in (2, 6):
                continue
            ang = 2 * pi * k / 8.0
            rt = 3.2 - tier * 0.05
            stone(props, (tx + cos(ang) * rt, yc + 0.55, tz + sin(ang) * rt), (2.4, 1.08, 1.1), degrees(-ang) + 90.0,
                  rough=0.07, chips=2, tint=random.choice(WALL_STONE), moss=0.24 if tier < 2 or tier >= 5 else 0.06, bevel=0.05)

    # Boulders embedded right along the battlefield berms, crater rims & Silent Road slope!
    for x, z, r in (
        (3.1, 227.5, 1.15), (22.6, 227.2, 1.25), (3.4, 244.2, 0.9), (22.8, 243.8, 1.0),
        (2.8, 253.6, 1.15), (23.2, 253.4, 1.1), (18.8, 264.0, 1.25), (20.4, 267.5, 1.45),
        (16.6, 277.0, 1.25), (18.5, 280.5, 1.55), (16.4, 286.0, 1.15), (5.2, 279.0, 0.72),
    ):
        boulder_cluster(props, x, z, r, h_at, WALL_STONE, moss_tints=IVY_TINTS[:2], sunk=0.38, tall=0.80, moss=0.28)


def lay_coastal_plants():
    """Windswept golden straw sheaves, tufts, daisies, cliff ivy & Saltcoast bougainvillea."""
    wind = V((0.86, 0.0, 0.22))
    # Lush windswept golden grass sheaves along eastern hillside & cliff edge of Silent Road/Overlook!
    for _ in range(1650):
        px, pz = random.uniform(-6.0, 38.0), random.uniform(222.0, 314.0)
        if in_at(px, pz) > -0.35 or px < coast_at(pz) + 0.5:
            continue
        if 3.6 < px < 34.0 and 308.0 < pz < 340.0:
            continue
        py = h_at(px, pz)
        if py < -1.5:
            continue
        if pz > 258.0 or random.random() < 0.62:
            grass_sheaf(plants, px, pz, py, random.uniform(0.65, 1.32), wind, STRAW_TINTS, random.randint(8, 12))
        else:
            tuft(plants, (px, py - 0.02, pz), random.uniform(0.24, 0.48), random.randint(6, 9), tints=(GRASS_DARK, GRASS_LIT))

    # Battlefield edge grass fraying softly onto road borders & hugging the weathered road-edge curb stones!
    for _ in range(520):
        px, pz = random.uniform(2.0, 24.0), random.uniform(217.0, 289.5)
        d = in_at(px, pz)
        if 0.05 < d < 0.85:
            tuft(plants, (px, h_at(px, pz) - 0.015, pz), random.uniform(0.12, 0.24), random.randint(4, 7), tints=(GRASS_DARK, GRASS_LIT))

    # Intentional grass tufts & daisies grounding both cobblestone road margins (X ≈ 9.2..10.4 and 15.6..16.8).
    for side in (-1, 1):
        for _ in range(180):
            pz = random.uniform(217.2, 256.8)
            if abs(pz - 238.0) < 2.2 or abs(pz - 250.0) < 2.2:
                continue
            px = 13.0 + side * random.uniform(2.85, 4.15)
            py = h_at(px, pz)
            tuft(plants, (px, py - 0.015, pz), random.uniform(0.16, 0.34), random.randint(5, 9), tints=(GRASS_DARK, GRASS_LIT))
            if random.random() < 0.14:
                flower(plants, (px + random.uniform(-0.15, 0.15), py + 0.09, pz + random.uniform(-0.15, 0.15)),
                       random.uniform(0.06, 0.095), up=V((0, 1, 0)), tint=WHITE_DAISY, cup=0.14, both=True)

    # White coastal daisies clustered in sunny grass patches.
    for _ in range(85):
        cx, cz = random.uniform(-2.0, 28.0), random.uniform(220.0, 306.0)
        if in_at(cx, cz) > -0.2 or cx < coast_at(cz) + 0.8:
            continue
        for _ in range(random.randint(3, 7)):
            dx, dz = cx + random.gauss(0, 0.45), cz + random.gauss(0, 0.35)
            flower(plants, (dx, h_at(dx, dz) + 0.09, dz), random.uniform(0.065, 0.11), up=V((0, 1, 0)), tint=WHITE_DAISY, cup=0.14, both=True)

    # Bougainvillea cascading over the overlook cliff rim!
    for bx, bz in ((1.85, 297.0), (1.85, 303.5), (18.1, 296.0), (18.1, 301.5)):
        by = h_at(bx, bz)
        for _ in range(95):
            at = V((bx + random.uniform(-0.35, 0.35), by + 0.95 + random.gauss(0, 0.16) - 0.55 * random.random(), bz + random.gauss(0, 0.95)))
            up = V((random.uniform(-0.6, 0.6), 1.0, random.uniform(-0.8, 0.1))).normalized()
            u = up.cross(V((0, 0, 1))).normalized()
            leaf(plants, at, u, up.cross(u), random.uniform(0.08, 0.15), 1.0, random.choice(BOUG_TINTS if random.random() < 0.62 else IVY_TINTS))


def lay_sea():
    """Animated Echo/Water turquoise sea at Y = -14.0 west of the chalk cliffs, foamy around coast & sea stacks."""
    xs = [-76.0 + 1.8 * k for k in range(52)]
    zs = [218.0 + 2.0 * k for k in range(78)]
    pts, cols, uvs = [], [], []
    for z_val in zs:
        c_x = coast_at(z_val)
        for x_val in xs:
            shore = x_val - c_x + 2.4
            surf = max(
                [1.0 + shore / 3.6 if shore < 0.0 else 1.0]
                + [1.28 - math.hypot(x_val - sx, z_val - sz) / (rad * 2.25) for sx, sz, rad, _ in SEA_STACKS]
                + [1.25 - math.hypot(x_val + 36.0, z_val - 294.0) / 14.0]
            )
            swell = max(0.0, float(rough(np.array(x_val * 0.5), np.array(z_val), 2.5, 21, 1))) * 0.45
            pts.append(V((x_val, land.SEA_LEVEL + float(rough(np.array(x_val), np.array(z_val), 4.0, 20, 1)) * 0.22, z_val)))
            cols.append(V((clamp(surf * 0.88 + swell * 0.32, 0.05, 1.0), 0.24, 0.0)))
            uvs.append((z_val * 0.32, x_val * 0.28 + z_val * 0.06))
    n = len(xs)
    faces = [
        [k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1]
        for k in range(len(zs) - 1) for i in range(n - 1)
        if xs[i] < coast_at(zs[k]) + 5.0
    ]
    sea.add(pts, faces, [[cols[k] for k in f] for f in faces], uvs)


lay_ground()
lay_battle_stones_and_props()
lay_coastal_plants()
lay_sea()

modules = [ground, props, plants, sea]
objects = export(ROOT / "FBX", modules)

up_area = sum(p.area * (1 if p.normal.z > 0 else -1) for p in objects["WF_SculptedGround"].data.polygons if abs(p.normal.z) > 0.7)
assert up_area > 3500, f"WF_SculptedGround faces should face up, got {up_area}"
print("WARFRONT_LAND", {m.name: m.tris() for m in modules}, "total", sum(m.tris() for m in modules), "digest", digest(modules), "up_area", round(up_area, 1))

bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "WarFrontLand.blend"), compress=True)
