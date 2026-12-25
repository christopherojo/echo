"""Sculpted height field for WarFront -> Silent Road -> Saltcoast Overlook -> Market/TideLock flanks (Z 216..374).

Strictly stops at Z = 373.5 and recesses cleanly beneath SaltcoastMarket (SM_Street, SM_Water, SM_Pans),
TideLock (TL_Court), and Customs Yard (Z 359.4..371.2) so ZERO overlap/z-fighting occurs with Claude's
SaltcoastLand (Z >= 373) or Market/Lock architecture.

Coordinates are Unity metres (x east, y up, z north). Walkable battlefield/road/overlook stay right at Y = 0.0
so players walk directly on rich churned mud, embedded flagstones, trampled grass, blast-crater berms, and
windswept chalk-cliff headlands plunging to Y = -14.0 turquoise sea.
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
from terrain_helpers import signed_rect_np, sightline_cap, terrace_beds

SEA_LEVEL = -14.0
LANDING_Y = 0.75

# Exact walkable floors on WarFront (WarFrontSceneBuilder.cs & SaltcoastMarketBuilder.cs).
WALK_RECTS = (
    (9.0, 17.0, 215.0, 228.0),      # Road in from mill exit
    (5.0, 21.0, 228.0, 260.0),      # War Front battlefield (charge lanes at Z=238, Z=250)
    (9.0, 17.0, 260.0, 274.0),      # Silent Road
    (6.0, 14.0, 274.0, 290.0),      # Bend along cliffs
    (2.0, 18.0, 290.0, 307.2),      # Saltcoast Overlook
)

# Areas with existing masonry paving/water/pans where our ground recedes cleanly underneath (zero z-fighting).
MARKET_PAVE = (3.6, 18.4, 307.2, 340.5)
MARKET_HARBOUR = (18.2, 34.0, 308.0, 355.0)
TIDELOCK_ZONE = (6.0, 18.0, 339.5, 359.5)
CUSTOMS_YARD = (6.2, 17.8, 359.2, 371.6)

# Shallow battlefield blast craters flanking the playable lane (cx, cz, radius, depth).
CRATERS = (
    (-1.4, 232.0, 2.3, 0.78),
    (27.0, 235.0, 2.6, 0.85),
    (-1.0, 244.0, 2.4, 0.82),
    (26.8, 246.5, 2.2, 0.72),
    (-1.8, 253.5, 2.1, 0.68),
    (27.4, 254.0, 2.5, 0.85),
)


def along_np(pairs, z):
    """Smooth piecewise interpolation of (z, x) shoreline/road pairs."""
    z = np.asarray(z, float)
    out = np.full_like(z, pairs[-1][1], dtype=float)
    for (z0, x0), (z1, x1) in reversed(list(zip(pairs, pairs[1:]))):
        t = smooth(z0, z1, z)
        out = np.where(z <= z1, x0 + (x1 - x0) * t, out)
    return out


def coast_x(z):
    """Western cliff edge plunging straight down to Y=-14 sea, safely supporting the west-row market houses."""
    base = along_np((
        (210.0, -22.0), (244.0, -16.0), (254.0, -5.0), (262.0, 3.2),
        (268.0, 6.2), (274.0, 5.4), (279.0, 3.5), (288.0, 2.6),
        (292.0, 0.6), (304.0, -1.8), (308.0, -4.4), (314.0, -5.2),
        (344.0, -5.8), (356.0, -4.0), (366.0, 1.4), (374.0, 6.8),
    ), z)
    quiet_edge = smooth(288.0, 294.0, z) * (1.0 - smooth(308.0, 344.0, z))
    return base + rough(np.zeros_like(base), z, 7.5, 19, 2) * (1.4 * (1.0 - quiet_edge) + 0.25)


def road_mid_x(z):
    return along_np(((215.0, 13.0), (262.0, 13.0), (272.0, 12.2), (280.0, 10.2), (291.0, 10.0)), z)


def walk_inside(x, z):
    d = np.full_like(np.asarray(x, float), -1e9)
    for r in WALK_RECTS:
        d = np.maximum(d, signed_rect_np(x, z, r))
    return d


def worn_amount(x, z):
    """0..1 mud/worn dirt mask along battle road + two trampled army charge strips at Z=238 and Z=250."""
    x = np.asarray(x, float)
    z = np.asarray(z, float)
    mid = road_mid_x(z)
    half = np.where(z < 261.0, 4.4, 3.4)
    d = np.abs(x - mid - rough(np.zeros_like(x), z, 6.5, 29, 2) * 0.9) + rough(x, z, 2.2, 31, 2) * 0.85
    road = smooth(0.0, 1.0, (half - d) / 1.25) * (1.0 - smooth(289.0, 293.0, z))
    # Wide mudded charge scars right across the battlefield strips.
    lanes = np.zeros_like(road)
    for lz in (238.0, 250.0):
        ld = np.abs(z - lz + rough(x, z, 3.2, 41, 2) * 0.65)
        lanes = np.maximum(lanes, (1.0 - smooth(1.2, 2.6, ld)) * (1.0 - smooth(7.8, 9.8, np.abs(x - 13.0))) * 0.88)
    return np.maximum(road, lanes)


class WarFrontLand:
    """Cached fine heightfield for WarFront -> Market -> TideLock flanks (X -74..72, Z 215..374, step 0.45 m)."""
    X = (-74.0, 72.0)
    Z = (215.0, 374.0)
    STEP = 0.45

    def __init__(self):
        mark = hashlib.sha1(Path(__file__).read_bytes()).hexdigest()[:16]
        kept = Path(tempfile.gettempdir()) / f"warfront-land-{mark}.npz"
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
        self.coast = coast_x(z)
        self.worn = worn_amount(x, z)

        macro = rough(x, z, 28.0, 101, 3)
        mid = rough(x, z, 11.0, 109, 3)
        fine = rough(x, z, 3.2, 113, 2)
        crest = ridged(x, z, 42.0, 127, 4)

        # Base coastal headland rising to the east of the battlefield & Silent Road!
        east_d = np.maximum(0.0, x - np.where(z < 260.0, 21.5, np.where(z < 292.0, 15.5, 34.0)))
        east_rise = east_d * 0.34 + 0.002 * east_d * east_d + macro * 2.1 + mid * 0.9 + fine * 0.22
        east_rise = east_rise + crest * smooth(14.0, 42.0, east_d) * 7.5
        # Stratified hillside ledges on the eastern coastal bluff.
        east_rise = terrace_beds(east_rise, x, z, 2.2, 131, 0.45 * smooth(4.0, 16.0, east_d))

        # Gentle earthen war berms pushed OUTSIDE placed banners/stakes/cartwheels (X < 0.8, X > 25.2) so nothing clips!
        in_war = smooth(220.0, 226.0, z) * (1.0 - smooth(256.5, 261.5, z))
        left_berm = (1.0 - smooth(1.2, 4.5, np.abs(x + 1.8))) * in_war * (0.72 + 0.35 * mid)
        right_berm = (1.0 - smooth(1.2, 4.5, np.abs(x - 27.6))) * in_war * (0.85 + 0.42 * mid)

        # Western headland bluff south of Silent Road (Z 215..256, X -18..3).
        west_war_bluff = (1.0 - smooth(-14.0, -4.0, x - self.coast)) * (1.0 - smooth(248.0, 260.0, z)) * (0.85 + 0.55 * mid)

        h = 0.08 + east_rise + left_berm + right_berm + west_war_bluff

        # Carve shallow battlefield blast craters with raised muddy rims right beside the players!
        for cx, cz, rad, depth in CRATERS:
            r = np.hypot(x - cx, z - cz)
            pit = (1.0 - smooth(0.25 * rad, 0.88 * rad, r)) * (-depth)
            rim = np.exp(-((r - rad * 1.02) / (rad * 0.28)) ** 2) * (depth * 0.36)
            h = h + pit + rim

        # Keep eastern town bluff cleanly risen ONLY behind Market harbour & houses (X 33..46, Z 308..349),
        # then dip cleanly below sea level for X > 44 or Z > 350 so ZERO terrain ever rises in front of the
        # Saltcoast crab-island camera (PT-28).
        in_market_band = smooth(304.0, 312.0, z)
        east_taper = 1.0 - smooth(44.0, 54.0, x)
        north_taper = 1.0 - smooth(348.0, 358.0, z)
        bluff_mask = east_taper * north_taper
        town_hill_raw = -0.05 + np.minimum(11.5, np.maximum(0.0, x - 33.4)) * 0.36 + mid * 0.55 * smooth(34.0, 42.0, x)
        town_hill = -4.2 + (town_hill_raw - (-4.2)) * bluff_mask
        h = h * (1.0 - in_market_band) + town_hill * in_market_band

        # Ensure the entire southeastern cove south of the crab island (X > 22, Z > 352) stays cleanly underwater.
        crab_cove = smooth(22.0, 32.0, x) * smooth(350.0, 360.0, z)
        h = h * (1.0 - crab_cove) + (-4.4) * crab_cove

        # Carve steep stratified chalk sea cliffs plunging west of coast_x(z) straight to seabed -15.4m!
        land_dist = x - self.coast
        cliff_run = 3.2 + 0.9 * rough(x, z, 5.5, 139, 2)
        climb = smooth(0.0, 1.0, np.clip(land_dist / cliff_run, 0.0, 1.0))
        cliff_face = (SEA_LEVEL - 1.4) + (h - (SEA_LEVEL - 1.4)) * climb
        cliff_face = terrace_beds(cliff_face, x, z, 1.85, 149, 0.65 * smooth(0.05, 0.3, climb) * smooth(1.0, 0.78, climb))
        h = np.where(land_dist < cliff_run, np.where(land_dist < -0.5, SEA_LEVEL - 1.4, cliff_face), h)

        # Distant rocky western headland peninsula across the bay? Only modest sea-stack shelf — keep bay vista open!
        # Clamp everything south of walkable points below 29° sightline.
        walk_y = np.zeros_like(h)
        h = np.minimum(h, sightline_cap(x, z, self.inside, walk_y, clearance=0.58, slope=0.49, side_pad=1.0))

        # Sculpt the walkable WarFront corridor right at Y = -0.01 (gentle mud micro-relief off-center).
        micro = 0.025 * rough(x, z, 2.6, 163, 2) * smooth(0.2, 1.6, -self.inside + 1.5)
        soft_edge = 2.45 + 0.35 * rough(x, z, 2.8, 167, 2)
        on_blend = smooth(0.0, 1.0, (self.inside + soft_edge) / soft_edge)
        # Keep cliff edge tight on Silent Road & Overlook west side so the sea cliff plunges right beside the road!
        west_tight = smooth(-0.3, 0.15, self.inside)
        is_cliff_west = (x < 10.0) & (z > 260.0) & (z < 308.0)
        blend = np.where(is_cliff_west, west_tight, on_blend)
        h = h + ((-0.01 + micro) - h) * blend
        hard = smooth(0.0, 0.3, self.inside)
        h = h * (1.0 - hard) + (-0.01 + micro * 0.35) * hard

        # Recess cleanly under WF_Terrace (Saltcoast Overlook paving), Saltcoast Market, TideLock, and Customs Yard!
        in_terrace = smooth(-0.3, 0.25, signed_rect_np(x, z, (2.4, 17.6, 290.3, 307.4)))
        in_mkt = smooth(-0.3, 0.4, signed_rect_np(x, z, MARKET_PAVE))
        in_harb = smooth(-0.3, 0.5, signed_rect_np(x, z, MARKET_HARBOUR))
        in_lock = smooth(-0.3, 0.4, signed_rect_np(x, z, TIDELOCK_ZONE))
        in_yard = smooth(-0.3, 0.4, signed_rect_np(x, z, CUSTOMS_YARD))
        h = h * (1.0 - in_terrace) + (-0.38) * in_terrace
        h = h * (1.0 - in_mkt) + (-0.45) * in_mkt
        h = h * (1.0 - in_harb) + (-3.4) * in_harb
        h = h * (1.0 - in_lock) + (0.35) * in_lock
        h = h * (1.0 - in_yard) + (0.32) * in_yard

        # Smoothly dip beneath SaltcoastLand right at the Z=371..374 seam so ZERO overlap occurs at Z >= 373!
        north_seam = smooth(370.8, 374.0, z)
        h = np.where(north_seam > 0.0, np.minimum(h, h * (1.0 - north_seam) + (-2.8) * north_seam), h)

        # Keep south end beneath Awakening's landing edge cleanly blended at Y = -0.02 inside road.
        south_open = (1.0 - smooth(215.0, 222.0, z)) * smooth(-1.5, 1.5, 10.0 - np.abs(x - 13.0))
        h = np.where(south_open > 0.0, np.minimum(h, -0.02), h)

        self.ground = h

    def __call__(self, field, x, z):
        x_a = np.asarray(x, float)
        z_a = np.asarray(z, float)
        i = np.clip((x_a - self.X[0]) / self.STEP, 0, field.shape[1] - 1.001)
        k = np.clip((z_a - self.Z[0]) / self.STEP, 0, field.shape[0] - 1.001)
        a, b = i.astype(int), k.astype(int)
        u, v = i - a, k - b
        return (field[b, a] * (1 - u) + field[b, a + 1] * u) * (1 - v) + (field[b + 1, a] * (1 - u) + field[b + 1, a + 1] * u) * v
