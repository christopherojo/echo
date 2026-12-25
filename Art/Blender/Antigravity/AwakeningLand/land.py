"""Sculpted height field for Awakening (Plaza -> Duel Street -> Fractured Bridge Gorge -> Village -> Orchard -> Mill Rim).

Follows Art/Blender/Claude/Greenwood/land.py (docs/DECISIONS.md D51): ONE continuous ground heightfield in Unity metres
(x east, y up, z north), right at Y = 0.0 under the walkable route so players walk directly on rich sculpted earth,
mossy flagstones, terraced orchard slopes, and cliff-rimmed bridge gorge with zero flat grey kit slabs.

Important landmarks:
- Plaza (X -8..8, Z -6..6) & Arch Road (X -2..2, Z 6..20), plus two sculpted cliff plinths at Y=-1.0 grounding
  the detached AW_Well island (-3.86, 10) and AW_HouseRuin/Table island (7, 10).
- Duel Street (Z 20..100): rocky mossy embankments rising immediately beside the road (clamped below 29° sightline).
- Fractured Bridge Gorge (Z 98..122): deep carved river canyon (Y=-12m) with rushing violet-tinted river below,
  supporting cliff abutments under the left broken deck and right diagonal village road.
- Forgotten Village (X 3..23, Z 120..152, open cottage X 18.6..24.6, Z 133.9..140.1).
- Orchard Crossing (Z 152..199): sunlit terraced pear-orchard slopes & eastern mill-feeder stream.
- Mill Court Pit (centre (13, 208), R=9.12): cleanly recessed basin inside r<12.15 so Claude's MC_Court sits inside
  mossy mill-race cliffs with zero z-fighting.
"""
import hashlib
import sys
import tempfile
from pathlib import Path
import numpy as np

ANTI_DIR = Path(__file__).resolve().parent.parent
if str(ANTI_DIR) not in sys.path:
    sys.path.insert(0, str(ANTI_DIR))
CLAUDE_DIR = ANTI_DIR.parent / "Claude"
if str(CLAUDE_DIR) not in sys.path:
    sys.path.insert(0, str(CLAUDE_DIR))

from landkit import smooth, rough, ridged
from terrain_helpers import signed_rect_np, signed_seg_np, signed_circle_np, sightline_cap, terrace_beds

# Exact walkable floor rects (x0, x1, z0, z1) from Awakening/TutorialStretch/VillageOrchard/MillToSaltcoast builders.
WALK_RECTS = (
    (-8.0, 8.0, -6.0, 6.0),        # Plaza
    (-2.0, 2.0, 6.0, 20.0),        # Road to First Arch
    (-3.0, 3.0, 20.0, 32.0),       # Pursuit Street
    (-7.0, 7.0, 32.0, 44.0),       # Combo Court
    (-3.0, 3.0, 44.0, 50.0),       # Connector
    (-7.0, 7.0, 50.0, 62.0),       # Dodge Court
    (-3.0, 3.0, 62.0, 68.0),       # Connector
    (-7.0, 7.0, 68.0, 80.0),       # Parry Court
    (-3.0, 3.0, 80.0, 84.0),       # Death Memory Neck
    (-6.0, 6.0, 84.0, 100.0),      # Fork
    (3.0, 23.0, 120.0, 152.0),     # Forgotten Village
    (18.6, 24.6, 133.9, 140.1),    # Open Cottage interior
    (9.0, 17.0, 152.0, 162.0),     # Orchard Entry
    (5.0, 21.0, 162.0, 182.0),     # Orchard Fight Court
    (11.0, 15.0, 182.0, 199.2),    # Mill Corridor south
    (11.0, 15.0, 216.8, 222.0),    # Mill Corridor north
    (9.0, 17.0, 222.0, 229.0),     # Landing overlooking War Front
)

# Detached scenery islands sitting at Y = -1.0 beside the Plaza arch road (grounds AW_Well, AW_HouseRuin, AW_Table).
WELL_ISLAND = (-5.2, 10.2, 3.1)          # cx, cz, r
HOUSE_ISLAND = (2.8, 11.4, 7.4, 13.0)    # x0, x1, z0, z1

# Mill Court circle (keep recessed inside R=12.15 so MC_Court floor/channel/water are completely unobstructed).
MILL_CX, MILL_CZ, MILL_PIT_R = 13.0, 208.0, 12.15

# Gorge river centreline curving beneath Fractured Bridge (Z ~ 106..114) and sweeping east past Village/Orchard to Mill.
RIVER_NODES = [
    (-56.0, 100.0, 6.5, -11.2),
    (-36.0, 105.0, 6.2, -11.2),
    (-18.0, 110.5, 6.0, -11.2),
    (-6.0, 113.0, 5.4, -11.2),
    (5.0, 111.5, 5.2, -11.2),
    (17.0, 106.5, 5.2, -11.2),
    (30.0, 109.0, 5.5, -11.0),
    (40.0, 122.0, 5.0, -10.5),
    (41.0, 146.0, 4.4, -9.2),
    (36.0, 170.0, 4.0, -7.2),
    (32.0, 192.0, 3.6, -5.0),
    (29.0, 208.0, 3.8, -3.6),
    (33.0, 224.0, 4.2, -3.2),
    (44.0, 240.0, 5.0, -3.0),
]

# Stream feeding the western mill race into the eastern river (subtle shallow carved channel beside Orchard north).
MILL_RACE_NODES = [
    (-18.0, 193.0, 2.2, -1.6),
    (-4.0, 196.5, 2.0, -1.5),
    (3.5, 200.5, 2.0, -1.4),
    (13.0, 208.0, 1.8, -1.4),
]

def curve_pts(nodes, step=1.2):
    p = np.array([nodes[0]] + list(nodes) + [nodes[-1]], float)
    out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        n = max(2, int(np.hypot(*(c - b)[:2]) / step))
        for t in np.arange(n) / n:
            out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out + [p[-1]])

RIVER_CURVE = curve_pts(RIVER_NODES, 1.0)
RACE_CURVE = curve_pts(MILL_RACE_NODES, 0.9)


def walk_inside(x, z):
    """Signed distance: >0 on walkable Y=0 surfaces, <0 outside. Includes Plaza, DuelStreet, bridge decks, Village, Orchard, Landing."""
    x = np.asarray(x, float)
    z = np.asarray(z, float)
    d = np.full_like(x, -1e9)
    for r in WALK_RECTS:
        d = np.maximum(d, signed_rect_np(x, z, r))
    # Left broken deck: (-3, 100) -> (-5, 104), half-width 2.0 m.
    d = np.maximum(d, signed_seg_np(x, z, -3.0, 100.0, -5.0, 104.0, 2.0))
    # Right village road: (3, 100) -> (13, 120), half-width 2.0 m.
    d = np.maximum(d, signed_seg_np(x, z, 3.0, 100.0, 13.0, 120.0, 2.05))
    return d


def river_dist(x, z):
    """Distance from river edge (negative inside water), and water surface Y."""
    best = np.full_like(np.asarray(x, float), 1e9)
    surf = np.full_like(np.asarray(x, float), -11.2)
    for fx, fz, half_w, sy in RIVER_CURVE:
        d = np.hypot(x - fx, z - fz) - half_w
        near = d < best
        best = np.where(near, d, best)
        surf = np.where(near, sy, surf)
    return best, surf


def island_inside(x, z):
    """Signed distance to the two detached Y=-1.0 sanctuary plinths beside the Plaza arch road."""
    dw = WELL_ISLAND[2] - np.hypot(x - WELL_ISLAND[0], z - WELL_ISLAND[1])
    dh = signed_rect_np(x, z, HOUSE_ISLAND)
    return np.maximum(dw, dh)


def bridge_deck_mask(x, z):
    """1.0 directly under the narrow Fractured Bridge village road / broken deck where canyon drops BELOW the road!"""
    # Keep the carved canyon open under Z = 101..118 except directly beneath narrow stone abutments.
    on_left = signed_seg_np(x, z, -3.0, 100.0, -5.0, 104.0, 2.1)
    on_right = signed_seg_np(x, z, 3.0, 100.0, 13.0, 120.0, 2.2)
    return np.maximum(on_left, on_right)


def route_center_x(z):
    return 13.0 * smooth(98.0, 124.0, z)


def natural_valley(x, z):
    """Continuous pear valley relief before cutting paths, gorge, and village terraces."""
    cx = route_center_x(z)
    side = np.abs(x - cx)
    macro = rough(x, z, 34.0, 13, 3)
    mid = rough(x, z, 12.0, 29, 3)
    fine = rough(x, z, 3.4, 43, 2)
    crest = ridged(x, z, 46.0, 59, 4)

    # Immediate flanking mossy embankments start rising gently close to the route so they fill the 29° camera frame!
    # Duel Street & Orchard sit in a scenic sunken valley corridor with rocky terraced hillsides.
    base_rise = np.clip((side - 6.5) * 0.28, 0.0, 12.0) + np.maximum(0.0, side - 24.0) * 0.24
    raw = -0.35 + base_rise + macro * 2.2 + mid * 0.95 + fine * 0.22
    raw = raw + crest * smooth(22.0, 58.0, side) * 10.5

    # Village/Orchard terraced hillside feel (Z = 118..205): distinct sculpted steps!
    terrace_mask = smooth(112.0, 128.0, z) * (1.0 - smooth(204.0, 224.0, z)) * smooth(10.0, 18.0, side) * (1.0 - smooth(42.0, 58.0, side))
    raw = terrace_beds(raw, x, z, 2.0, 71, 0.58 * terrace_mask)

    # Duel Street rocky strata banks (Z = 18..90).
    bank_mask = smooth(14.0, 22.0, z) * (1.0 - smooth(88.0, 98.0, z)) * smooth(4.5, 11.0, side) * (1.0 - smooth(22.0, 34.0, side))
    raw = terrace_beds(raw, x, z, 1.35, 83, 0.65 * bank_mask)

    # Plaza chasm moat around Z = -4..19: dramatic sunken gorge flanking the plaza edges & islands!
    plaza_chasm = smooth(-4.0, 4.0, z) * (1.0 - smooth(15.0, 23.0, z)) * (1.0 - smooth(22.0, 36.0, np.abs(x)))
    raw = raw * (1.0 - plaza_chasm * 0.85) + (-7.2 + mid * 0.9 + fine * 0.25) * (plaza_chasm * 0.85)

    # Keep the south camera zone (Z < -5) strictly low so nothing south of the Plaza ever occludes P1/P2.
    south_open = (1.0 - smooth(-10.0, 0.0, z)) * (1.0 - smooth(14.0, 30.0, np.abs(x)))
    raw = raw * (1.0 - south_open) + (-3.8 + fine * 0.22) * south_open

    return raw


class AwakeningLand:
    """Fine cached survey of Awakening's sculpted terrain (X -55..75, Z -28..245, step 0.4 m)."""
    X = (-58.0, 78.0)
    Z = (-28.0, 246.0)
    STEP = 0.4

    def __init__(self):
        mark = hashlib.sha1(Path(__file__).read_bytes()).hexdigest()[:16]
        kept = Path(tempfile.gettempdir()) / f"awakening-land-{mark}.npz"
        if kept.exists():
            with np.load(kept) as f:
                self.__dict__.update({k: f[k] for k in f.files})
            return
        self.measure()
        np.savez(kept, **self.__dict__)

    def measure(self):
        x, z = np.meshgrid(
            np.arange(self.X[0], self.X[1] + 0.01, self.STEP),
            np.arange(self.Z[0], self.Z[1] + 0.01, self.STEP),
        )
        self.x, self.z = x, z
        self.inside = walk_inside(x, z)
        self.island = island_inside(x, z)
        self.river_edge, self.river_surf = river_dist(x, z)

        # Base valley height.
        h = natural_valley(x, z)

        # Dramatic deep Fractured Bridge gorge (Z = 98..120) carved straight down to Y = -12.0 m!
        gorge_env = (1.0 - smooth(2.0, 12.0, self.river_edge))
        bank_noise = rough(x, z, 3.8, 101, 2)
        run = 4.2 + 0.9 * bank_noise
        climb = smooth(0.0, 1.0, np.clip(self.river_edge / run, 0.0, 1.0))
        shore = self.river_surf + 0.28 + 0.22 * rough(x, z, 2.2, 107, 2)
        gorge_wall = shore + (h - shore) * climb
        gorge_wall = terrace_beds(gorge_wall, x, z, 1.65, 113, 0.62 * smooth(0.05, 0.3, climb) * smooth(1.0, 0.78, climb))
        river_bed = self.river_surf - 1.25
        h = np.where(
            self.river_edge < run,
            np.where(self.river_edge < 0.0, river_bed + (shore - river_bed) * smooth(-1.6, 0.1, self.river_edge), gorge_wall),
            h,
        )

        # Dramatic chasm bowl directly beneath the Fractured Bridge fork's left broken spans (X=-26..-1, Z=99..118).
        left_chasm = (1.0 - smooth(6.0, 16.0, np.abs(x + 12.0))) * smooth(98.0, 104.5, z) * (1.0 - smooth(113.0, 122.0, z))
        h = h * (1.0 - left_chasm * 0.8) + (-11.6 + 0.5 * bank_noise) * (left_chasm * 0.8)

        # Sculpt subtle ground rise beside flat paths so every corridor edge reads as framed earth/rock, never a void.
        near_path_bank = (
            smooth(-0.35, -1.65, self.inside)
            * smooth(-7.5, -3.2, self.inside)
            * smooth(1.2, 3.0, self.river_edge)
            * (1.0 - smooth(116.0, 126.0, z) * smooth(18.0, 23.0, x))  # keep cottage east exterior clear
        )
        # Do NOT push up mounds in the Plaza islands chasm or on the south edge of Plaza.
        in_plaza_chasm = smooth(2.0, 7.0, z) * (1.0 - smooth(16.0, 21.0, z)) * (1.0 - smooth(10.0, 14.0, np.abs(x)))
        in_bridge_gap = smooth(98.0, 102.0, z) * (1.0 - smooth(116.0, 121.0, z)) * (1.0 - smooth(18.0, 24.0, np.abs(x - 2.0)))
        near_path_bank *= (1.0 - in_plaza_chasm) * (1.0 - in_bridge_gap) * smooth(-6.0, 2.0, z)
        h = h + (1.25 + 0.55 * rough(x, z, 3.2, 127, 2)) * near_path_bank * (1.0 - smooth(0.8, 2.2, np.abs(h)))

        # Clamp everything south of walkable points below the 29° camera sightline!
        walk_y = np.zeros_like(h)
        h = np.minimum(h, sightline_cap(x, z, self.inside, walk_y, clearance=0.55, slope=0.49, side_pad=1.0))

        # Ground the two detached Plaza sanctuary islands cleanly at Y = -1.0 (AW_Well, AW_HouseRuin, AW_Table).
        isl_blend = smooth(-1.8, 0.2, self.island)
        h = h + (-1.02 - h) * isl_blend

        # Sculpt the walkable corridor RIGHT AT Y = 0.0 (gentle micro-undulation off-centre, flat +-0.02m in play lane!).
        micro = 0.028 * rough(x, z, 2.8, 151, 2) * smooth(0.6, 2.0, -self.inside + 1.4)
        # Keep the village cottage floor and corridor seams dead flat.
        cottage_mask = smooth(-0.4, 0.6, signed_rect_np(x, z, (18.2, 25.0, 133.5, 140.5)))
        micro *= (1.0 - cottage_mask)
        # Transition smoothly from Y=0.0 at path edge into embankments over 0.9..1.8m (tighter over the bridge canyon!).
        soft_edge = np.where(in_bridge_gap > 0.3, 0.65, 1.35 + 0.35 * rough(x, z, 2.8, 157, 2))
        on_blend = smooth(0.0, 1.0, (self.inside + soft_edge) / soft_edge)
        # Exception: on the steep bridge road span (Z=101..117), drop steeply outside edge so it reads as a bridge abutment!
        is_bridge_span = smooth(100.5, 102.5, z) * (1.0 - smooth(116.0, 118.5, z))
        bridge_hard = smooth(-0.35, 0.15, self.inside)
        blend = np.where(is_bridge_span > 0.5, np.maximum(bridge_hard, on_blend * 0.25), on_blend)
        h = h + ((0.0 - 0.012 + micro) - h) * blend

        # Exact Y = -0.01 inside walkable floors so players' feet sit solidly ON our sculpted ground (never sinking or floating).
        hard_floor = smooth(0.0, 0.35, self.inside)
        h = h * (1.0 - hard_floor) + (-0.012 + micro * 0.35) * hard_floor

        # Carve circular Mill Court pit basin (centre (13, 208), R < 12.15) cleanly below MC_Court's channel bed (-0.72)!
        r_mill = np.hypot(x - MILL_CX, z - MILL_CZ)
        in_pit = 1.0 - smooth(11.6, 13.0, r_mill)
        # Keep the south and north entrance corridors at Y = 0.0 right up to R = 9.0.
        in_corr = smooth(0.0, 0.5, np.maximum(signed_rect_np(x, z, (10.7, 15.3, 195.0, 200.5)), signed_rect_np(x, z, (10.7, 15.3, 215.5, 222.5))))
        pit_mask = in_pit * (1.0 - in_corr)
        h = h * (1.0 - pit_mask) + (-1.95) * pit_mask

        # Slightly depress beneath WarFront's north transition (Z > 228.5) so zero seam with WarFrontLand.
        north_taper = smooth(228.5, 240.0, z) * (1.0 - smooth(10.0, 26.0, np.abs(x - 13.0)))
        h = h * (1.0 - north_taper) + np.minimum(h, -0.45) * north_taper

        # Gentle mossy bank hugging Mill Court rim (r = 12.6..20, east/west) framing the waterwheel & cliffs!
        rim_band = smooth(12.2, 14.2, r_mill) * (1.0 - smooth(18.5, 25.0, r_mill)) * (1.0 - in_corr) * (1.0 - smooth(218.0, 225.0, z))
        h = np.maximum(h, (0.95 + 0.65 * rough(x, z, 4.0, 173, 2)) * rim_band + (-30.0) * (1.0 - rim_band))
        # Re-apply sightline cap near south of mill court so players entering from Z=192..200 see Mill Hare clearly!
        h = np.minimum(h, sightline_cap(x, z, self.inside, walk_y, clearance=0.6, slope=0.49, side_pad=1.0))

        self.ground = h

    def __call__(self, field, x, z):
        x_a = np.asarray(x, float)
        z_a = np.asarray(z, float)
        i = np.clip((x_a - self.X[0]) / self.STEP, 0, field.shape[1] - 1.001)
        k = np.clip((z_a - self.Z[0]) / self.STEP, 0, field.shape[0] - 1.001)
        a, b = i.astype(int), k.astype(int)
        u, v = i - a, k - b
        return (field[b, a] * (1 - u) + field[b, a + 1] * u) * (1 - v) + (field[b + 1, a] * (1 - u) + field[b + 1, a + 1] * u) * v
