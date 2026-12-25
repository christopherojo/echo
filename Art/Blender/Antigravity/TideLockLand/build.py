"""Builds TideLock's D51 sculpted Saltcoast coastal cove (Art/Blender/Antigravity/TideLockLand).

Frames the Tide Lock bridge (Z=339.5..343.5), twin-bell court (X=6.46..17.54, Z=343.5..355.2),
portal/gate (Z=356), and exit passage (Z=355.2..359.4) at Y=0.0 inside a sunlit stratified chalk
and mossy limestone cove with sea-stacks, coastal rock arches, moss-capped harbour pilings, grounded
masonry abutments, golden coastal straw tufts, wildflowers, and a multi-depth turquoise/cobalt sea
at Y=-2.2 with crisp white foam rings.

Zero colliders are added in Unity; all TideLock floors, curbs, stands, bells, and gate stay 100% untouched.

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
from mathutils import Vector as V, Matrix, noise
from math import sin, cos, pi, radians, degrees

from landkit import smooth, rough, ridged, spread
from scenekit import (
    Module, material, lin, hull, stone, box, tube, lump,
    flower, leaf, tuft, frame, digest, SUN, FOAM,
)
from terrain_helpers import (
    clamp, signed_rect_np, sightline_cap, terrace_beds,
    boulder_cluster, grass_sheaf,
)

random.seed(5109)
bpy.ops.wm.read_factory_settings(use_empty=True)

# ---- Constants (matching TideLockSceneBuilder.cs, floor at Y = 0.0) ----
SEA_LEVEL = -2.2
FLOOR_Y = 0.0
SLAB_BOTTOM_Y = -0.48

BRIDGE_RECT = (9.54, 14.46, 339.5, 343.5)
COURT_RECT = (6.00, 18.00, 343.5, 355.5)
EXIT_RECT = (9.54, 14.46, 355.2, 359.5)
LOCK_RECTS = (BRIDGE_RECT, COURT_RECT, EXIT_RECT)

# ---- Saltcoast / WarFront Harmonized Palette ----
CLIFF = [lin(h) for h in ("e6d8c4", "ede3d3", "d6c5ae", "dfd0ba", "c8b69e")]
OCHRE = lin("cca676")
WARM_SAND = lin("dac59f")
WET_ROCK = lin("6b655a")
TIDAL_MOSS = lin("4d5f3c")
SEABED = lin("3c7880")

GRASS_BASE = lin("788940")
GRASS_LIT = lin("9ea852")
GRASS_DARK = lin("586c34")
STRAW_TINTS = [lin(h) for h in ("8e8c45", "cca958", "ebd28c")]

QUAY_STONE = [lin(h) for h in ("dfd1bd", "d3c2ac", "e6d9c6", "c5b49f")]
QUAY_FOOT = [lin(h) for h in ("8d8476", "7d7569", "998f80")]
TIMBER_PILING = [lin(h) for h in ("75533e", "654533", "876148", "593e2e")]
ROPE_TINT = lin("ccb388")
IRON_DARK = lin("4b4750")

IVY_TINTS = [lin(h) for h in ("68843a", "829c46", "4f6830")]
BOUG_TINTS = [lin(h) for h in ("d44a96", "e66bb0", "be3d84", "ed8cc2")]
DAISY_WHITE = lin("faf4e8")
DAISY_GOLD = lin("f0c85c")
THRIFT_PINK = lin("e88fb4")
COAST_LAVENDER = lin("b99ee6")

SEA_SHALLOW = lin("74dbd3")
SEA_CLEAR = lin("3cb2bd")
SEA_COBALT = lin("287bb2")
SEA_DEEP = lin("1c5490")

# ---- Materials & Modules ----
ground_mat = material("TL_land_ground", "ffffff")
painted_mat = material("TL_land_painted", "ffffff")
leafy_mat = material("TL_land_leafy", "ffffff")
sea_mat = material("TL_sea", "3cb2bd")
foam_mat = material("TL_foam", "eef8fa")

terrain_mod = Module("TL_Terrain", ground_mat)
struct_mod = Module("TL_Structures", painted_mat)
plants_mod = Module("TL_SculptedPlants", leafy_mat)
sea_mod = Module("TL_SeaSurface", sea_mat)
foam_mod = Module("TL_SeaFoam", foam_mat)


# ---- Cove Shoreline Geometry ----
def along_np(pairs, z):
    z = np.asarray(z, float)
    out = np.full_like(z, pairs[-1][1], dtype=float)
    for (z0, x0), (z1, x1) in reversed(list(zip(pairs, pairs[1:]))):
        t = smooth(z0, z1, z)
        out = np.where(z <= z1, x0 + (x1 - x0) * t, out)
    return out


def west_shore_x(z):
    """Western Saltcoast cove shoreline plunging to Y=-2.2 sea (always X < 5 near court!)."""
    base = along_np((
        (316.0, -24.0),
        (328.0, -14.0),
        (335.0, -3.5),
        (341.0, 1.8),
        (345.0, 1.6),
        (351.0, 1.2),
        (357.0, 0.2),
        (364.0, -2.8),
        (374.0, -8.8),
        (386.0, -14.8),
        (398.0, -22.0),
        (422.0, -30.0),
    ), z)
    return base + rough(np.zeros_like(base), z, 6.2, 31, 2) * 1.15


def east_shore_x(z):
    """Eastern Saltcoast cove shoreline plunging to Y=-2.2 sea (always X > 19 near court!)."""
    base = along_np((
        (316.0, 48.0),
        (328.0, 38.0),
        (335.0, 27.5),
        (341.0, 22.2),
        (345.0, 22.4),
        (351.0, 22.8),
        (357.0, 23.8),
        (364.0, 26.8),
        (374.0, 33.2),
        (386.0, 39.2),
        (398.0, 47.0),
        (422.0, 56.0),
    ), z)
    return base + rough(np.zeros_like(base), z, 6.2, 37, 2) * 1.15


# Sea stacks, rock arches, and harbour piling clusters (referenced by terrain, structures, plants & foam!).
SEA_STACKS = (
    # (cx, cz, radius, top_y)
    (1.0, 367.5, 1.75, 3.6),       # NW cove sentinel stack framing left of gate (summit visible in 29° view!)
    (-4.2, 371.5, 1.35, 3.0),      # Companion NW reef stack
    (22.6, 366.0, 1.55, 3.4),      # NE mid-cove stack
    (28.0, 370.5, 1.95, 4.4),      # NE cliff flank stack
    (6.2, 381.0, 1.85, 3.4),       # Outer NW bay stack visible through the arch/gate vista
    (18.0, 383.5, 1.65, 2.8),      # Outer NE low sea stack
    (-0.6, 342.0, 1.05, 1.6),      # Low west foreground skerry (below sightline)
    (24.7, 343.2, 1.10, 1.8),      # Low east foreground skerry
    (-11.5, 388.0, 2.7, 6.4),      # Far west headland stack
    (36.0, 391.0, 2.6, 6.2),       # Far east headland stack
)

# Coastal rock arches: (cx, cz, span_x, span_z, arch_top_y, pier_r, yaw_deg)
# Sized & positioned so the FULL sunlit limestone arch spans read cleanly inside the 29° gameplay camera!
ROCK_ARCHES = (
    (22.2, 372.5, 6.4, 2.4, 3.15, 1.42, -12.0),   # Dramatic eastern arch clearly framed in 29° gate view
    (-0.2, 373.0, 6.2, 2.4, 3.00, 1.38, 14.0),    # Balancing western arch across the northern cove
)

# Harbour piling clusters (cx, cz, count, max_top_y, has_rope)
PILING_CLUSTERS = (
    # Bridge south-west & south-east flanking clusters (kept short so zero camera obstruction)
    (8.15, 340.6, 3, 0.35, True),
    (15.85, 340.6, 3, 0.38, True),
    # West cove channel moorings
    (4.35, 345.2, 3, 0.85, True),
    (4.20, 353.8, 3, 1.05, True),
    # East cove channel moorings
    (19.65, 345.6, 3, 0.88, True),
    (19.80, 353.6, 3, 1.02, True),
    # Exit passage outer fenders
    (8.05, 358.8, 2, 0.72, False),
    (15.95, 358.8, 2, 0.76, False),
)

# Distant headland islands flanking the open horizon sea (keep X=6..18 channel open to horizon!).
HEADLAND_RANGES = (
    (-26.0, 405.0, 18.0, 13.0, 10.5),   # Distant west bluff
    (48.0, 408.0, 19.0, 14.0, 11.8),    # Distant east bluff
    (-6.0, 422.0, 11.0, 8.0, 6.8),      # Far NW sea ridge
    (31.0, 425.0, 12.0, 8.5, 7.4),      # Far NE sea ridge
)


class CoveField:
    """Analytical heightfield across X -48..72, Z 318..434."""
    X0, X1 = -48.0, 72.0
    Z0, Z1 = 318.0, 434.0
    STEP = 0.45

    def __init__(self):
        xs = np.arange(self.X0, self.X1 + 0.01, self.STEP)
        zs = np.arange(self.Z0, self.Z1 + 0.01, self.STEP)
        self.x, self.z = np.meshgrid(xs, zs)
        self.measure()

    def measure(self):
        x, z = self.x, self.z
        w_sh = west_shore_x(z)
        e_sh = east_shore_x(z)
        macro = rough(x, z, 18.0, 101, 3)
        mid = rough(x, z, 7.5, 107, 3)
        fine = rough(x, z, 2.5, 113, 2)
        crag = ridged(x, z, 16.0, 127, 3)

        # Positive = inland beyond cove cliffs; negative = open cove water.
        west_in = w_sh - x
        east_in = x - e_sh
        land_in = np.maximum(west_in, east_in)

        # Steep stratified chalk sea-cliffs climbing straight from seabed -3.8m to +5.8..+12m headlands!
        climb = smooth(-1.2, 4.4, land_in)
        cliff_top = 4.6 + np.minimum(9.5, np.maximum(0.0, land_in - 3.0) * 0.34)
        cliff_top += macro * 1.9 + mid * 0.85 + crag * smooth(4.0, 20.0, land_in) * 3.6
        # Taper southern headland rim slightly down so side framing reads naturally from the 29° camera.
        south_taper = smooth(320.0, 342.0, z)
        cliff_top = cliff_top * (0.48 + 0.52 * south_taper)

        seabed = SEA_LEVEL - 1.55 + 0.25 * mid
        h = seabed + (cliff_top - seabed) * climb
        h = terrace_beds(h, x, z, 1.55, 149, 0.58 * smooth(0.08, 0.35, climb) * smooth(0.98, 0.72, climb))
        h += fine * 0.14 * climb

        # Distant northern headland bluffs framing open sea horizon (channel X=6..18 stays open turquoise sea!).
        for cx, cz, rx, rz, peak in HEADLAND_RANGES:
            d = np.hypot((x - cx) / rx, (z - cz) / rz)
            mound = (1.0 - smooth(0.32, 1.05, d)) * (peak + mid * 1.4 + crag * 1.6)
            mound = terrace_beds(mound, x, z, 1.7, 173, 0.45 * smooth(0.2, 0.9, 1.0 - d))
            h = np.maximum(h, seabed + mound)

        # Protect the TideLock bridge/court/exit & south camera corridor from ANY cliff occlusion!
        walk_mask = np.full_like(x, -1e9)
        for r in LOCK_RECTS:
            walk_mask = np.maximum(walk_mask, signed_rect_np(x, z, r))
        # Also keep camera sightline open in front of the court (south).
        cap = sightline_cap(x, z, walk_mask, np.zeros_like(h), clearance=0.45, slope=0.47, side_pad=1.6)
        h = np.minimum(h, cap)

        # Keep clear moat of water right under and immediately around the bridge, court & exit slabs!
        moat = np.full_like(x, -1e9)
        for r in LOCK_RECTS:
            moat = np.maximum(moat, signed_rect_np(x, z, (r[0] - 2.6, r[1] + 2.6, r[2] - 2.8, r[3] + 2.6)))
        in_moat = smooth(-0.6, 0.4, moat)
        h = h * (1.0 - in_moat) + (SEA_LEVEL - 1.45) * in_moat

        self.ground = h
        self.land_in = land_in
        self.west_shore = w_sh
        self.east_shore = e_sh

    def sample(self, field, x, z):
        i = np.clip((np.asarray(x, float) - self.X0) / self.STEP, 0, field.shape[1] - 1.001)
        k = np.clip((np.asarray(z, float) - self.Z0) / self.STEP, 0, field.shape[0] - 1.001)
        a, b = i.astype(int), k.astype(int)
        u, v = i - a, k - b
        return (field[b, a] * (1 - u) + field[b, a + 1] * u) * (1 - v) + (field[b + 1, a] * (1 - u) + field[b + 1, a + 1] * u) * v


F = CoveField()
h_at = lambda x, z: float(F.sample(F.ground, x, z))
shore_dist_at = lambda x, z: float(max(float(west_shore_x(z)) - x, x - float(east_shore_x(z))))


def rock_color_at(px, py, pz, b=0.0, p=0.0, f=0.0):
    """Stratified warm chalk & ochre limestone with wet tidal dark band & sea-moss waterline."""
    layer = py / 1.05 + b * 1.45 + 0.18 * noise.noise(V((px * 0.42, py * 1.25, pz * 0.42)))
    idx = int(math.floor(layer)) % len(CLIFF)
    frac = layer - math.floor(layer)
    c = CLIFF[idx].lerp(CLIFF[(idx + 1) % len(CLIFF)], clamp((frac - 0.62) / 0.38))
    c = c.lerp(OCHRE, clamp(p * 0.85 + 0.16, 0.0, 0.54))
    c = c.lerp(WARM_SAND, clamp(f * 0.45 + 0.1, 0.0, 0.32))
    # Wet rock band just above water & green tidal moss right along the splash line.
    wet = clamp((SEA_LEVEL + 1.05 - py) / 1.05, 0.0, 0.88)
    c = c.lerp(WET_ROCK, wet)
    moss_line = clamp(1.0 - abs(py - (SEA_LEVEL + 0.22)) / 0.38, 0.0, 1.0)
    c = c.lerp(TIDAL_MOSS, moss_line * clamp(0.45 + f * 0.55) * 0.72)
    return c


# ---- 1. Continuous Sculpted Cove Terrain (TL_Terrain) ----
def lay_terrain():
    xs = spread((-48, -14, 2.4), (-14, 0, 1.1), (0, 24, 1.0), (24, 38, 1.1), (38, 72, 2.4))
    zs = spread((318, 336, 2.0), (336, 376, 1.05), (376, 404, 1.8), (404, 434, 2.8))
    x, z = np.meshgrid(xs, zs)

    # Organic jitter off the court area so cliffs never form grid rows.
    rng = np.random.default_rng(5111)
    step_min = np.minimum(np.gradient(xs)[None, :], np.gradient(zs)[:, None])
    free = (x < 3.0) | (x > 21.0) | (z > 362.0) | (z < 337.0)
    jitter = np.where(free, 0.26, 0.0) * step_min
    x = np.clip(x + rng.uniform(-1.0, 1.0, x.shape) * jitter, xs[0], xs[-1])
    z = np.clip(z + rng.uniform(-1.0, 1.0, z.shape) * jitter, zs[0], zs[-1])

    y = F.sample(F.ground, x, z)
    broad = rough(x, z, 9.5, 201, 2)
    patch = rough(x, z, 3.2, 203, 2)
    fine = rough(x, z, 1.0, 209, 2)

    m, n = x.shape
    pts = [V((float(x[k, i]), float(y[k, i]), float(z[k, i]))) for k in range(m) for i in range(n)]
    faces, colors = [], []

    def paint_corner(k, i, up, tone):
        px, py, pz = float(x[k, i]), float(y[k, i]), float(z[k, i])
        b, p, f = float(broad[k, i]), float(patch[k, i]), float(fine[k, i])
        if py < SEA_LEVEL - 0.6:
            return SEABED.lerp(WET_ROCK, clamp(0.4 + p * 0.4)) * tone
        if up < 0.78 or py < SEA_LEVEL + 1.15:
            return rock_color_at(px, py, pz, b, p, f) * tone
        # Sunlit mossy olive-green cliff tops blending into warm golden straw patches!
        grass = GRASS_BASE.lerp(GRASS_LIT, clamp(0.5 + p * 0.8 + b * 0.45))
        grass = grass.lerp(GRASS_DARK, clamp(-b * 0.85 - f * 0.3))
        straw_mix = clamp((py - 3.6) / 4.2, 0.0, 0.55) * clamp(0.35 + p * 0.9)
        grass = grass.lerp(STRAW_TINTS[1], straw_mix)
        # Expose pale limestone right along steep cliff edges!
        edge_rock = clamp((0.90 - up) * 4.5, 0.0, 0.78)
        c = grass.lerp(rock_color_at(px, py, pz, b, p, f), edge_rock)
        return c * tone

    for k in range(m - 1):
        for i in range(n - 1):
            ring = [(k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1)]
            # Skip deep submerged flats below water except shoreline band.
            if max(y[q] for q in ring) < SEA_LEVEL - 1.35:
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
                nrm.normalize()
                if nrm.y < 0.0:
                    nrm = -nrm
                    ids = ids[::-1]
                    q = q[::-1]
                tone = 0.83 + 0.17 * max(0.0, nrm.dot(SUN)) + random.uniform(-0.024, 0.024)
                faces.append(ids)
                colors.append([paint_corner(p[0], p[1], nrm.y, tone) for p in q])
    terrain_mod.add(pts, faces, colors)


# ---- 2. Stratified Rock Helper (shares exact bedding colors with terrain) ----
def add_stratified_rock(at, size, yaw=0.0, pitch=0.0, roll=0.0, n=18, flat=0.66, moss=0.45, bevel=0.055):
    """Natural flat-bedded Saltcoast limestone boulder/block with wet tidal darkening."""
    put = frame(at, yaw, pitch, roll)
    pts = []
    for _ in range(n):
        d = V([random.gauss(0, 1) for _ in range(3)]).normalized()
        p = V([math.copysign(abs(c) ** 0.56, c) for c in d]) * random.uniform(0.86, 1.05)
        if abs(p.y) > flat:
            p.y = math.copysign(flat + random.uniform(0.0, 0.05), p.y)
        pts.append(put(V((p.x * size[0] * 0.5, p.y / flat * size[1] * 0.5, p.z * size[2] * 0.5))))
    # Build convex hull with per-vertex rock stratification coloring!
    import bmesh
    bm = bmesh.new()
    for p in pts:
        bm.verts.new(p)
    res = bmesh.ops.convex_hull(bm, input=bm.verts)
    bmesh.ops.delete(bm, geom=list({g for g in res["geom_interior"] + res["geom_unused"] if isinstance(g, bmesh.types.BMVert)}), context="VERTS")
    bmesh.ops.dissolve_limit(bm, angle_limit=radians(3.2), verts=bm.verts, edges=bm.edges)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bevel > 0:
        sharp = [e for e in bm.edges if e.is_manifold and e.calc_face_angle(0) > radians(28)]
        worn = set(bmesh.ops.bevel(bm, geom=sharp, offset=bevel, segments=1, affect="EDGES", clamp_overlap=True)["faces"])
    else:
        worn = set()
    bm.normal_update()
    v_pts = [v.co.copy() for v in bm.verts]
    v_idx = {v: i for i, v in enumerate(bm.verts)}
    faces, colors = [], []
    for f in bm.faces:
        ring = [l.vert for l in f.loops]
        tone = 0.82 + 0.18 * max(0.0, f.normal.dot(SUN)) + random.uniform(-0.008, 0.008)
        if f in worn:
            tone += 0.06
        row = []
        for v in ring:
            p = v.co
            b_n = noise.noise(V((p.x * 0.08, 1.3, p.z * 0.08)))
            p_n = noise.noise(V((p.x * 0.25, 4.1, p.z * 0.25)))
            f_n = noise.noise(V((p.x * 0.7, 7.2, p.z * 0.7)))
            c = rock_color_at(p.x, p.y, p.z, b_n, p_n, f_n)
            if f.normal.y > 0.62 and p.y > SEA_LEVEL + 1.1:
                m_amt = clamp(moss * f.normal.y + 0.35 * f_n)
                c = c.lerp(GRASS_BASE.lerp(GRASS_LIT, clamp(0.4 + p_n * 0.6)), m_amt * 0.82)
            row.append(c * tone)
        faces.append([v_idx[v] for v in ring])
        colors.append(row)
    struct_mod.add(v_pts, faces, colors)
    bm.free()


# ---- 3. Grounded Stone Masonry Abutments, Cliff Strata, Sea-Stacks, Arches & Pilings ----
def lay_abutments():
    """Stepped limestone quay walls descending from TideLock's Y=-0.48 slab down to seabed -3.8m."""
    for x0, x1, z0, z1 in LOCK_RECTS:
        # Upper dressed masonry course (-1.55 .. -0.44) inset slightly beneath the curb overhang.
        cx, cz = (x0 + x1) * 0.5, (z0 + z1) * 0.5
        w, d = (x1 - x0) - 0.18, (z1 - z0) - 0.18
        box(struct_mod, (cx, -0.98, cz), (w, 1.12, d), tint=QUAY_STONE[0], bevel=0.04, ao=0.22)
        # Mid chamfered stone string-course shelf (-1.62 .. -1.42)
        box(struct_mod, (cx, -1.52, cz), (w + 0.24, 0.20, d + 0.24), tint=QUAY_STONE[3], bevel=0.03, ao=0.18)
        # Lower battered tidal masonry foundation (-3.65 .. -1.58)
        box(struct_mod, (cx, -2.62, cz), (w + 0.52, 2.12, d + 0.52), tint=QUAY_FOOT[0], bevel=0.05, ao=0.28, moss=0.45)

    # Corner stone pilasters & arched drain niches along the visible west, east & south faces of the court & bridge!
    for px, pz in (
        (6.02, 343.6), (6.02, 349.5), (6.02, 355.4),
        (17.98, 343.6), (17.98, 349.5), (17.98, 355.4),
        (9.58, 339.55), (14.42, 339.55),
        (9.58, 359.45), (14.42, 359.45),
    ):
        stone(struct_mod, (px, -1.02, pz), (0.68, 1.16, 0.68), random.uniform(-2, 2), rough=0.03, chips=1, tint=random.choice(QUAY_STONE), bevel=0.035)
        stone(struct_mod, (px, -2.18, pz), (0.94, 1.48, 0.94), random.uniform(-2, 2), rough=0.04, chips=2, tint=random.choice(QUAY_FOOT), bevel=0.04, moss=0.58)

    # Individual dressed ashlar blocks peeking slightly along bridge & court flanks for hand-built character.
    for side_x in (5.92, 18.08):
        for z_b in np.arange(344.6, 354.6, 1.4):
            stone(struct_mod, (side_x, -0.78 + random.uniform(-0.08, 0.06), float(z_b)),
                  (0.28, 0.42, random.uniform(0.95, 1.25)), random.uniform(-1.5, 1.5),
                  rough=0.025, chips=random.choice((0, 1)), tint=random.choice(QUAY_STONE), bevel=0.025)
    # Stone water-level steps on the south bridge abutment corners.
    for side in (-1.0, 1.0):
        for s in range(3):
            stone(struct_mod, (12.0 + side * (2.62 + s * 0.28), -0.95 - s * 0.48, 341.0 + s * 0.15),
                  (0.62, 0.44, 1.55), 0.0, rough=0.02, chips=1, tint=random.choice(QUAY_STONE if s < 2 else QUAY_FOOT), bevel=0.03, moss=0.35 if s == 2 else 0.05)


def lay_cliff_strata():
    """Chunky stratified limestone rock faces bolted onto both cove walls so cliffs look truly sculpted!"""
    for side, shore_fn, inward_sign in ((-1, west_shore_x, -1.0), (1, east_shore_x, 1.0)):
        zc = 329.0
        while zc < 394.0:
            step = random.uniform(2.1, 3.3)
            sh = float(shore_fn(zc))
            base_top = h_at(sh + inward_sign * 3.8, zc)
            # Stack 2–3 recessed stratified limestone beds plunging from cliff rim into the turquoise sea!
            tiers = 2 if zc < 338.0 else 3
            for t in range(tiers):
                frac = t / max(1, tiers - 1)
                bx = sh + inward_sign * (0.25 + frac * 2.2) + random.uniform(-0.35, 0.35)
                by = SEA_LEVEL - 0.5 + frac * max(1.8, base_top - SEA_LEVEL) * 0.72 + random.uniform(-0.2, 0.35)
                if zc < 340.0 and abs(bx - 12.0) < 11.5:
                    by = min(by, 0.8)  # Keep south sightline clean!
                bw = random.uniform(2.4, 4.4)
                bh = random.uniform(1.6, 2.8)
                bd = step * random.uniform(0.92, 1.38)
                add_stratified_rock((bx, by, zc + random.uniform(-0.5, 0.5)), (bw, bh, bd),
                                    yaw=random.uniform(-18, 18), pitch=random.uniform(-6, 6), roll=random.uniform(-6, 6),
                                    n=15, moss=0.62)
            # Shoreline reef boulders sitting right at the waterline (foam rings wrap around these!).
            if random.random() < 0.72:
                rx = sh - inward_sign * random.uniform(0.4, 1.5)
                ry = SEA_LEVEL + random.uniform(-0.35, 0.45)
                rr = random.uniform(0.75, 1.65)
                add_stratified_rock((rx, ry, zc + random.uniform(-0.8, 0.8)), (rr * 1.9, rr * 1.15, rr * 1.6),
                                    yaw=random.uniform(0, 180), n=12, moss=0.35, bevel=0.04)
            zc += step


def lay_sea_stacks_and_arches():
    """Weathered Saltcoast sea-stacks and twin dramatic coastal rock arches framing the northern cove."""
    for sx, sz, rad, top_y in SEA_STACKS:
        # Narrow waisted base in surf + layered wider stratified beds above + mossy turf cap!
        y_cur = SEA_LEVEL - 1.5
        while y_cur < top_y - 0.15:
            h_bed = random.uniform(0.95, 1.55)
            up = clamp((y_cur - SEA_LEVEL) / max(1.0, top_y - SEA_LEVEL))
            waist = 1.12 - 0.34 * sin(clamp(up, 0.0, 0.8) * pi) + (0.16 if up > 0.72 else 0.0)
            w = rad * 2.0 * waist * random.uniform(0.88, 1.10)
            add_stratified_rock(
                (sx + random.uniform(-0.18, 0.18) * rad, y_cur + h_bed * 0.5, sz + random.uniform(-0.18, 0.18) * rad),
                (w, h_bed * 1.42, w * random.uniform(0.78, 0.96)),
                yaw=random.uniform(0, 180), pitch=random.uniform(-5, 5), roll=random.uniform(-5, 5),
                n=16, moss=0.75 if y_cur + h_bed >= top_y - 0.3 else 0.12, bevel=0.06,
            )
            y_cur += h_bed
        # Lush grassy crown pad sitting squarely on the stack summit.
        lump(struct_mod, (sx, top_y + 0.18, sz), rad * 0.84, GRASS_BASE.lerp(GRASS_LIT, 0.45),
             squash=0.28, n=10, bevel=0.02, ao=0.14, jitter=0.05)

    for cx, cz, span_x, span_z, arch_top_y, pier_r, yaw_deg in ROCK_ARCHES:
        put = frame((cx, 0.0, cz), yaw_deg)
        # Two sturdy battered limestone piers plunging into deep turquoise water.
        for side in (-1.0, 1.0):
            y_cur = SEA_LEVEL - 1.7
            while y_cur < arch_top_y - 0.8:
                h_bed = random.uniform(1.1, 1.7)
                up = clamp((y_cur - SEA_LEVEL) / max(1.0, arch_top_y - SEA_LEVEL))
                scale_p = 1.16 - 0.25 * up
                lp = put((side * span_x * 0.5 + random.uniform(-0.22, 0.22), y_cur + h_bed * 0.5, random.uniform(-0.2, 0.2)))
                add_stratified_rock(lp, (pier_r * 2.1 * scale_p, h_bed * 1.45, span_z * 1.12 * scale_p),
                                    yaw=yaw_deg + random.uniform(-12, 12), n=16, moss=0.2, bevel=0.06)
                y_cur += h_bed
        # Sweeping sculpted limestone arch span bridging the piers with a mossy cap.
        segs = 7
        for s in range(segs):
            u = (s / (segs - 1)) * 2.0 - 1.0
            lx = u * span_x * 0.46
            ly = arch_top_y - 0.35 - (u * u) * 1.15
            tilt = degrees(math.atan2(-2.0 * u * 1.15, span_x * 0.46))
            lp = put((lx, ly, random.uniform(-0.12, 0.12)))
            add_stratified_rock(lp, (2.25, 1.25 + (1.0 - abs(u)) * 0.32, span_z * 0.96),
                                yaw=yaw_deg + random.uniform(-6, 6), roll=tilt * 0.65, n=18, moss=0.72, bevel=0.055)
            # Olive moss/grass crest along arch bridge top.
            top_p = put((lx, ly + 0.72 + (1.0 - abs(u)) * 0.18, 0.0))
            lump(struct_mod, top_p, 1.08, random.choice((GRASS_BASE, GRASS_LIT)), squash=0.26, n=9, bevel=0.02, ao=0.12)


def lay_harbour_pilings():
    """Weathered moss-capped timber harbour pilings with cross-beams, rope lashings & draped hemp lines."""
    for cx, cz, count, max_top_y, has_rope in PILING_CLUSTERS:
        piling_tops = []
        for k in range(count):
            ang = k * (2.0 * pi / max(2, count)) + 0.35
            off_r = 0.42 if count == 3 else 0.52
            px = cx + cos(ang) * off_r
            pz = cz + sin(ang) * off_r
            top_y = max_top_y - k * random.uniform(0.14, 0.26)
            lean_x = random.uniform(-0.08, 0.08)
            lean_z = random.uniform(-0.08, 0.08)
            # Submerged/wet dark lower timber -> warm weathered upper post
            bot = V((px, SEA_LEVEL - 1.5, pz))
            mid = V((px + lean_x * 0.4, SEA_LEVEL + 0.38, pz + lean_z * 0.4))
            top = V((px + lean_x, top_y, pz + lean_z))
            tube(struct_mod, bot, mid, 0.22, 0.20, WET_ROCK.lerp(TIMBER_PILING[3], 0.45), n=8, bevel=0.0, ao=0.18)
            tube(struct_mod, mid, top, 0.20, 0.175, random.choice(TIMBER_PILING), n=8, bevel=0.014, ao=0.16)
            # Rope collar wrap near top + iron cap band
            tube(struct_mod, top - V((0, 0.24, 0)), top - V((0, 0.10, 0)), 0.208, 0.208, ROPE_TINT, n=8, bevel=0.008, ao=0.05)
            # Lush moss cap cushion sitting atop each weathered piling!
            lump(struct_mod, top + V((0, 0.05, 0)), 0.185, random.choice(IVY_TINTS), squash=0.38, n=7, bevel=0.01, ao=0.10)
            piling_tops.append(top - V((0, 0.18, 0)))

        # Cross lash rope connecting clustered pilings.
        if has_rope and len(piling_tops) >= 2:
            for i in range(len(piling_tops)):
                a = piling_tops[i]
                b = piling_tops[(i + 1) % len(piling_tops)]
                segs = 5
                for s in range(segs):
                    t0, t1 = s / segs, (s + 1) / segs
                    p0 = a.lerp(b, t0) - V((0, sin(t0 * pi) * 0.14, 0))
                    p1 = a.lerp(b, t1) - V((0, sin(t1 * pi) * 0.14, 0))
                    tube(struct_mod, p0, p1, 0.036, 0.036, ROPE_TINT, n=5, bevel=0.0, ao=0.04)

    # Subtle mooring rope drapes connecting channel pilings lightly to masonry? No — keep clear of court perimeter!
    # Add stone cliff-top boulder clusters for natural silhouette variation.
    for x, z, r in (
        (-1.2, 347.5, 0.95), (-2.0, 354.0, 1.15), (-4.5, 361.5, 1.2),
        (25.2, 346.5, 1.05), (26.4, 354.5, 1.25), (28.8, 362.5, 1.3),
        (-7.5, 369.0, 1.35), (31.5, 369.5, 1.45),
    ):
        if h_at(x, z) > SEA_LEVEL + 1.2:
            boulder_cluster(struct_mod, x, z, r, h_at, QUAY_STONE, moss_tints=IVY_TINTS[:2], sunk=0.45, tall=0.72, moss=0.42)


# ---- 4. Coastal Flora: Golden Straw Sheaves, Wildflowers, Bougainvillea & Cliff-Rim Cypresses ----
def lay_plants():
    wind = V((0.84, 0.0, 0.25))

    # Sweeping golden coastal straw sheaves & olive grass tufts crowning both cove cliffs (biased toward visible rim!).
    for _ in range(560):
        side = random.choice((-1, 1))
        pz = random.uniform(334.0, 386.0)
        sh = float(west_shore_x(pz)) if side < 0 else float(east_shore_x(pz))
        px = sh + side * random.uniform(0.9, 17.0)
        py = h_at(px, pz)
        if py < SEA_LEVEL + 1.8:
            continue
        if random.random() < 0.72:
            grass_sheaf(plants_mod, px, pz, py, random.uniform(0.60, 1.28), wind, STRAW_TINTS, random.randint(6, 8))
        else:
            tuft(plants_mod, (px, py - 0.02, pz), random.uniform(0.24, 0.48), random.randint(5, 7), tints=(GRASS_DARK, GRASS_LIT))

    # Lush ledge tufts & wildflowers right along the court-facing terraced limestone cliff rims visible in the 29° view!
    for side in (-1, 1):
        for z_l in np.arange(340.5, 369.0, 1.15):
            sh = float(west_shore_x(float(z_l))) if side < 0 else float(east_shore_x(float(z_l)))
            px = sh + side * random.uniform(0.8, 2.8)
            py = max(SEA_LEVEL + 2.5, h_at(px, float(z_l)))
            grass_sheaf(plants_mod, px, float(z_l) + random.uniform(-0.35, 0.35), py,
                        random.uniform(0.65, 1.22), wind, STRAW_TINTS, 6)
            if random.random() < 0.65:
                flower(plants_mod, (px + side * 0.18, py + 0.24, float(z_l) + random.uniform(-0.3, 0.3)),
                       random.uniform(0.11, 0.16), up=V((0, 1, 0)),
                       tint=random.choice((DAISY_WHITE, DAISY_GOLD, THRIFT_PINK, COAST_LAVENDER)), cup=0.18, both=True)

    # Wildflower drifts across sunny cliff rims & ledges (white daisies, golden buttercups, sea-thrift pink, coastal lavender).
    flower_palette = (DAISY_WHITE, DAISY_GOLD, THRIFT_PINK, COAST_LAVENDER)
    for _ in range(95):
        side = random.choice((-1, 1))
        cz = random.uniform(339.0, 376.0)
        sh = float(west_shore_x(cz)) if side < 0 else float(east_shore_x(cz))
        cx = sh + side * random.uniform(0.9, 10.5)
        if h_at(cx, cz) < SEA_LEVEL + 1.9:
            continue
        drift_col = random.choice(flower_palette)
        for _ in range(random.randint(3, 6)):
            fx, fz = cx + random.gauss(0, 0.52), cz + random.gauss(0, 0.44)
            fy = h_at(fx, fz)
            if fy > SEA_LEVEL + 1.8:
                flower(plants_mod, (fx, fy + 0.14, fz), random.uniform(0.09, 0.15), up=V((0, 1, 0)), tint=drift_col, cup=0.18, both=True)

    # Signature Saltcoast magenta bougainvillea: tight clinging flowering shrubs anchored directly on mossy vine cushions!
    for side, z_pos in (
        (-1, 342.8), (-1, 346.2), (-1, 350.0), (-1, 354.4), (-1, 359.0), (-1, 364.0),
        (1, 343.2), (1, 346.8), (1, 350.8), (1, 355.0), (1, 359.8), (1, 364.5),
    ):
        sh = float(west_shore_x(z_pos)) if side < 0 else float(east_shore_x(z_pos))
        bx = sh + side * 0.95
        by = max(1.6, h_at(bx + side * 1.1, z_pos))
        for v_i in range(4):
            vx = bx - side * random.uniform(-0.25, 0.45)
            vy = by - 0.30 - v_i * 0.42
            vz = z_pos + random.uniform(-0.72, 0.72)
            rad_v = random.uniform(0.42, 0.62)
            lump(plants_mod, (vx, vy, vz), rad_v, random.choice(IVY_TINTS) * 0.78,
                 squash=0.60, n=7, bevel=0.0, ao=0.28, jitter=0.04)
            # Anchor petals tightly onto the surface of each mossy cushion (zero floating confetti!).
            for _ in range(18):
                d = V((random.gauss(-side * 0.4, 0.75), random.gauss(0.25, 0.65), random.gauss(0, 0.85))).normalized()
                at = V((vx + d.x * rad_v * 0.95, vy + d.y * rad_v * 0.58, vz + d.z * rad_v * 0.95))
                u = d.cross(V((0, 1, 0.2))).normalized()
                leaf(plants_mod, at, u, u.cross(d), random.uniform(0.11, 0.16), 0.78,
                     random.choice(BOUG_TINTS if random.random() < 0.74 else IVY_TINTS))

    # Golden grass tufts & wildflowers perched on sea-stack crowns and rock-arch crests!
    for sx, sz, rad, top_y in SEA_STACKS:
        for _ in range(random.randint(5, 9)):
            a = random.uniform(0, 2 * pi)
            rr = random.uniform(0.0, rad * 0.56)
            grass_sheaf(plants_mod, sx + cos(a) * rr, sz + sin(a) * rr, top_y + 0.16,
                        random.uniform(0.55, 1.02), wind, STRAW_TINTS, 6)
        for _ in range(random.randint(2, 4)):
            a = random.uniform(0, 2 * pi)
            rr = random.uniform(0.0, rad * 0.52)
            flower(plants_mod, (sx + cos(a) * rr, top_y + 0.32, sz + sin(a) * rr),
                   random.uniform(0.10, 0.15), up=V((0, 1, 0)), tint=random.choice((DAISY_WHITE, THRIFT_PINK, DAISY_GOLD)), cup=0.18, both=True)

    for cx, cz, span_x, _, arch_top_y, _, yaw_deg in ROCK_ARCHES:
        put = frame((cx, 0.0, cz), yaw_deg)
        for _ in range(14):
            u = random.uniform(-0.82, 0.82)
            lp = put((u * span_x * 0.44, arch_top_y + 0.35 - (u * u) * 1.02, random.uniform(-0.65, 0.65)))
            grass_sheaf(plants_mod, lp.x, lp.z, lp.y, random.uniform(0.65, 1.12), wind, STRAW_TINTS, 6)
        # Hanging bougainvillea trailing from arch flank!
        for _ in range(42):
            u = random.choice((-0.52, 0.52)) + random.uniform(-0.20, 0.20)
            lp = put((u * span_x * 0.44, arch_top_y + 0.12 - (u * u) * 1.02 - random.random() * 1.15, random.uniform(-1.05, 1.05)))
            up = V((0, 1, -0.45)).normalized()
            u_v = up.cross(V((1, 0, 0))).normalized()
            leaf(plants_mod, lp, u_v, up.cross(u_v), random.uniform(0.13, 0.22), 0.92,
                 random.choice(BOUG_TINTS if random.random() < 0.70 else IVY_TINTS))

    # Slender coastal cypress silhouettes perched high back on the flanking cliff rims (never near camera!).
    for cx, cz, tall in (
        (-9.5, 352.0, 4.4), (-11.8, 358.5, 5.1), (-13.5, 366.0, 4.8), (-18.0, 374.0, 5.6),
        (33.5, 351.0, 4.6), (36.2, 358.0, 5.3), (38.8, 367.0, 4.9), (42.5, 376.0, 5.8),
        (-22.0, 404.0, 6.2), (46.0, 407.0, 6.4),
    ):
        cy = h_at(cx, cz)
        if cy < SEA_LEVEL + 3.0:
            continue
        tube(struct_mod, (cx, cy - 0.35, cz), (cx, cy + tall * 0.18, cz), 0.13, 0.10, TIMBER_PILING[0], n=6, bevel=0.0)
        dark = random.choice((lin("47683c"), lin("52723e"), lin("3f5f37")))
        for k, (low, high, r_f) in enumerate(((0.12, 0.50, 0.50), (0.35, 0.76, 0.42), (0.60, 1.0, 0.28))):
            n_pts, spin = 8, random.uniform(0, 1.0)
            pts = [V((cx + cos(spin + 2 * pi * j / n_pts) * r_f * w * tall * 0.23 * random.uniform(0.88, 1.1),
                      cy + tall * h_f,
                      cz + sin(spin + 2 * pi * j / n_pts) * r_f * w * tall * 0.23 * random.uniform(0.88, 1.1)))
                   for j in range(n_pts) for h_f, w in ((low, 0.75), (low + (high - low) * 0.35, 1.0))] + [V((cx, cy + tall * high, cz))]
            hull(plants_mod, pts, dark * (1.0 + 0.10 * k), bevel=0.0, ao=0.32, jitter=0.08)


# ---- 5. Multi-Depth Turquoise/Cobalt Cove Sea + Crisp White Foam Rings ----
def dist_to_rect(x, z, r):
    dx = max(0.0, r[0] - x, x - r[1])
    dz = max(0.0, r[2] - z, z - r[3])
    return math.hypot(dx, dz)


def dist_to_obstacle(x, z):
    """Minimum distance to TideLock abutments, cove cliffs, sea-stacks, rock arch piers & harbour pilings."""
    d_lock = min(dist_to_rect(x, z, (r[0] - 0.18, r[1] + 0.18, r[2] - 0.18, r[3] + 0.18)) for r in LOCK_RECTS)
    d_cliff = max(0.0, min(x - float(west_shore_x(z)), float(east_shore_x(z)) - x))
    d_stack = min(math.hypot(x - sx, z - sz) - rad * 1.02 for sx, sz, rad, _ in SEA_STACKS)
    d_arch = 99.0
    for cx, cz, span_x, _, _, pier_r, yaw_deg in ROCK_ARCHES:
        ang = radians(-yaw_deg)
        for side in (-1.0, 1.0):
            px = cx + cos(ang) * (side * span_x * 0.5)
            pz = cz + sin(ang) * (side * span_x * 0.5)
            d_arch = min(d_arch, math.hypot(x - px, z - pz) - pier_r * 1.02)
    d_piling = min(math.hypot(x - cx, z - cz) - 0.56 for cx, cz, _, _, _ in PILING_CLUSTERS)
    return min(d_lock, d_cliff, d_stack, d_arch, d_piling)


def lay_water_and_foam():
    # Continuous sea surface stretching to the distant horizon so camera never sees a sea edge!
    xs = spread((-110, -28, 8.0), (-28, 52, 1.35), (52, 134, 8.0))
    zs = spread((292, 330, 5.0), (330, 396, 1.35), (396, 480, 6.0), (480, 560, 16.0))
    m, n = len(zs), len(xs)
    swell_grid = rough(*np.meshgrid(xs, zs), 11.0, 91, 2)

    pts, cols, uvs = [], [], []
    for k, zv in enumerate(zs):
        for i, xv in enumerate(xs):
            d_obs = dist_to_obstacle(float(xv), float(zv))
            sw = float(swell_grid[k, i])
            # Gentle rolling wave swell (subtle so foam rings stay flush on top!)
            wy = SEA_LEVEL + sw * 0.09
            pts.append(V((float(xv), wy, float(zv))))
            # Multi-depth gradient: luminous turquoise shallows -> Saltcoast aqua -> cobalt channel -> deep sapphire horizon!
            depth_t = clamp((d_obs * 0.55) + sw * 0.42, 0.0, 8.0)
            c = SEA_SHALLOW.lerp(SEA_CLEAR, smooth(0.45, 2.4, depth_t))
            c = c.lerp(SEA_COBALT, smooth(2.2, 5.8, depth_t + max(0.0, (zv - 356.0) * 0.09)))
            c = c.lerp(SEA_DEEP, smooth(392.0, 465.0, float(zv)))
            cols.append(c * random.uniform(0.985, 1.015))
            uvs.append((float(xv) * 0.34, float(zv) * 0.34))

    faces = [[k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1]
             for k in range(m - 1) for i in range(n - 1)]
    # Reverse winding so normals face +Y in Unity!
    sea_mod.add(pts, faces, [[cols[q] for q in f] for f in faces], uvs)

    # ---- Organic white foam rings (Echo/Water _Painted=0 -> animated lacy surf!) ----
    def foam_ring(cx, cz, rx, rz, inner_off, width, segs=22, y_lift=0.055, broken=False):
        v_pts, v_uvs, v_cols, v_faces = [], [], [], []
        for s in range(segs):
            a0 = 2.0 * pi * s / segs
            a1 = 2.0 * pi * (s + 1) / segs
            if broken and sin(a0 * 4.0 + cx * 0.7 + cz * 0.3) < -0.15:
                continue
            n0 = noise.noise(V((cx + cos(a0) * 1.7, 1.1, cz + sin(a0) * 1.7)))
            n1 = noise.noise(V((cx + cos(a1) * 1.7, 1.1, cz + sin(a1) * 1.7)))
            w0 = width * clamp(0.68 + 0.48 * n0 + 0.22 * sin(a0 * 3.0 + cx * 0.4), 0.25, 1.45)
            w1 = width * clamp(0.68 + 0.48 * n1 + 0.22 * sin(a1 * 3.0 + cx * 0.4), 0.25, 1.45)
            in0 = inner_off + 0.18 * n0
            in1 = inner_off + 0.18 * n1
            p0 = V((cx + cos(a0) * (rx + in0), SEA_LEVEL + y_lift, cz + sin(a0) * (rz + in0)))
            p1 = V((cx + cos(a1) * (rx + in1), SEA_LEVEL + y_lift, cz + sin(a1) * (rz + in1)))
            p2 = V((cx + cos(a1) * (rx + in1 + w1), SEA_LEVEL + y_lift - 0.015, cz + sin(a1) * (rz + in1 + w1)))
            p3 = V((cx + cos(a0) * (rx + in0 + w0), SEA_LEVEL + y_lift - 0.015, cz + sin(a0) * (rz + in0 + w0)))
            b = len(v_pts)
            v_pts += [p0, p1, p2, p3]
            v_uvs += [(s * 0.65, 0.0), ((s + 1) * 0.65, 0.0), ((s + 1) * 0.65, 1.0), (s * 0.65, 1.0)]
            r_in = 0.96 if not broken else 0.84
            r_out = clamp(0.45 + 0.32 * n0, 0.30, 0.72)
            v_cols.append([V((r_in, 0.46, 0.0)), V((r_in, 0.46, 0.0)), V((r_out, 0.46, 0.0)), V((r_out, 0.46, 0.0))])
            v_faces.append([b, b + 3, b + 2, b + 1])
        if v_faces:
            foam_mod.add(v_pts, v_faces, v_cols, v_uvs)

    # Organic foam rings hugging sea-stacks + broken outer ripple arcs (tightened to prevent overlap X's).
    for sx, sz, rad, _ in SEA_STACKS:
        foam_ring(sx, sz, rad * 1.00, rad * 0.94, 0.08, 0.58, segs=22, y_lift=0.072, broken=False)
        foam_ring(sx, sz, rad * 1.02, rad * 0.96, 0.68, 0.26, segs=24, y_lift=0.048, broken=True)

    # Foam rings hugging rock-arch piers!
    for cx, cz, span_x, span_z, _, pier_r, yaw_deg in ROCK_ARCHES:
        ang = radians(-yaw_deg)
        for side in (-1.0, 1.0):
            px = cx + cos(ang) * (side * span_x * 0.5)
            pz = cz + sin(ang) * (side * span_x * 0.5)
            foam_ring(px, pz, pier_r * 1.08, span_z * 0.60, 0.12, 0.78, segs=22, y_lift=0.072, broken=False)
            foam_ring(px, pz, pier_r * 1.12, span_z * 0.62, 0.96, 0.32, segs=22, y_lift=0.046, broken=True)

    # Crisp foam collars around every harbour piling cluster!
    for cx, cz, _, _, _ in PILING_CLUSTERS:
        foam_ring(cx, cz, 0.58, 0.58, 0.04, 0.46, segs=16, y_lift=0.068, broken=False)

    # Segmented, organically ruffled foam strips hugging stone abutments & cliff toes (zero straight-lane look!).
    def foam_strip(p0, p1, nx, nz, width=0.68, y_lift=0.072, segs=4, outer_r=0.42, wave_amp=0.22):
        ax, az = p0
        bx, bz = p1
        d = math.hypot(bx - ax, bz - az)
        for s in range(segs):
            t0, t1 = s / segs, (s + 1) / segs
            x0, z0 = ax + (bx - ax) * t0, az + (bz - az) * t0
            x1, z1 = ax + (bx - ax) * t1, az + (bz - az) * t1
            n0 = noise.noise(V((x0 * 0.55, 2.3, z0 * 0.55)))
            n1 = noise.noise(V((x1 * 0.55, 2.3, z1 * 0.55)))
            in0 = wave_amp * n0 * 0.45
            in1 = wave_amp * n1 * 0.45
            w0 = width * clamp(0.75 + 0.52 * n0, 0.32, 1.45)
            w1 = width * clamp(0.75 + 0.52 * n1, 0.32, 1.45)
            a = V((x0 + nx * in0, SEA_LEVEL + y_lift, z0 + nz * in0))
            b = V((x1 + nx * in1, SEA_LEVEL + y_lift, z1 + nz * in1))
            ao = a + V((nx * w0, -0.015, nz * w0))
            bo = b + V((nx * w1, -0.015, nz * w1))
            u0, u1 = d * t0 * 0.45, d * t1 * 0.45
            r_out0 = clamp(outer_r + 0.25 * n0, 0.24, 0.72)
            r_out1 = clamp(outer_r + 0.25 * n1, 0.24, 0.72)
            foam_mod.add([a, b, bo, ao], [[0, 3, 2, 1]],
                         [[V((0.98, 0.42, 0.0)), V((0.98, 0.42, 0.0)), V((r_out1, 0.42, 0.0)), V((r_out0, 0.42, 0.0))]],
                         [(u0, 0.0), (u1, 0.0), (u1, 1.0), (u0, 1.0)])

    # Court perimeter surf collars
    foam_strip((5.85, 343.35), (5.85, 355.65), -1.0, 0.0, 0.76, segs=12)
    foam_strip((18.15, 343.35), (18.15, 355.65), 1.0, 0.0, 0.76, segs=12)
    foam_strip((5.85, 343.35), (9.45, 343.35), 0.0, -1.0, 0.68, segs=4)
    foam_strip((14.55, 343.35), (18.15, 343.35), 0.0, -1.0, 0.68, segs=4)
    foam_strip((5.85, 355.65), (9.45, 355.65), 0.0, 1.0, 0.68, segs=4)
    foam_strip((14.55, 355.65), (18.15, 355.65), 0.0, 1.0, 0.68, segs=4)
    # Bridge & exit surf collars
    foam_strip((9.35, 339.35), (9.35, 343.5), -1.0, 0.0, 0.62, segs=5)
    foam_strip((14.65, 339.35), (14.65, 343.5), 1.0, 0.0, 0.62, segs=5)
    foam_strip((9.35, 339.35), (14.65, 339.35), 0.0, -1.0, 0.68, segs=6)
    foam_strip((9.35, 355.2), (9.35, 359.65), -1.0, 0.0, 0.62, segs=5)
    foam_strip((14.65, 355.2), (14.65, 359.65), 1.0, 0.0, 0.62, segs=5)
    foam_strip((9.35, 359.65), (14.65, 359.65), 0.0, 1.0, 0.72, segs=6)

    # Organic broken shoreline surf ribbons lapping both west & east chalk cliffs!
    for side_sign, shore_fn in ((-1.0, west_shore_x), (1.0, east_shore_x)):
        zs_sh = np.arange(328.0, 396.0, 1.8)
        for j in range(len(zs_sh) - 1):
            z0, z1 = float(zs_sh[j]), float(zs_sh[j + 1])
            x0, x1 = float(shore_fn(z0)) - side_sign * 0.25, float(shore_fn(z1)) - side_sign * 0.25
            nx = -side_sign
            foam_strip((x0, z0), (x1, z1), nx, 0.0, width=1.15, y_lift=0.072, segs=2, outer_r=0.46, wave_amp=0.55)
            # Scattered broken secondary wave crests further out in the cove channel
            if noise.noise(V((x0 * 0.25, 3.7, z0 * 0.25))) > 0.08:
                foam_strip((x0 + nx * (1.3 + 0.4 * sin(z0 * 0.4)), z0),
                           (x1 + nx * (1.3 + 0.4 * sin(z1 * 0.4)), z1),
                           nx, 0.0, width=0.48, y_lift=0.048, segs=1, outer_r=0.35, wave_amp=0.4)


# ---- Run Build ----
lay_terrain()
lay_abutments()
lay_cliff_strata()
lay_sea_stacks_and_arches()
lay_harbour_pilings()
lay_plants()
lay_water_and_foam()

all_modules = [terrain_mod, struct_mod, plants_mod, sea_mod, foam_mod]
objects = {m.name: m.build() for m in all_modules}

out_dir = ROOT / "FBX"
out_dir.mkdir(exist_ok=True)


def export_group(fbx_name, group_names):
    bpy.ops.object.select_all(action="DESELECT")
    for nm in group_names:
        objects[nm].select_set(True)
    bpy.context.view_layer.objects.active = objects[group_names[0]]
    path = out_dir / f"{fbx_name}.fbx"
    bpy.ops.export_scene.fbx(
        filepath=str(path),
        use_selection=True,
        object_types={"MESH"},
        axis_forward="-Z",
        axis_up="Y",
        apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=True,
        colors_type="LINEAR",
        mesh_smooth_type="FACE",
        bake_anim=False,
    )
    return path


export_group("TL_SculptedLand", ["TL_Terrain", "TL_Structures"])
export_group("TL_SculptedPlants", ["TL_SculptedPlants"])
export_group("TL_SculptedWater", ["TL_SeaSurface", "TL_SeaFoam"])

up_area = sum(p.area * (1 if p.normal.z > 0 else -1) for p in objects["TL_Terrain"].data.polygons if abs(p.normal.z) > 0.7)
assert up_area > 2500, f"TL_Terrain faces should face up, got {up_area}"

print("TIDELOCK_LAND", {m.name: m.tris() for m in all_modules}, "total", sum(m.tris() for m in all_modules), "digest", digest(all_modules), "up_area", round(up_area, 1))

bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "TideLockLand.blend"), compress=True)
