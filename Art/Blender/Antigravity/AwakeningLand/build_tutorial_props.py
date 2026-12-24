"""Builds sculpted Blender 4.2 props & architectural modules for Wave 9 Awakening (PT-14, PT-15, PT-16).

Uses the exact same scenekit.py + terrain_helpers.py + AW_painted / AW_leafy pipeline as AwakeningLand & Greenwood
so every tutorial station, bridge terrace, post-Hare ruin, and village cottage interior shares Awakening's cohesive
hand-crafted mossy limestone, weathered cedar, and burnished bronze/brass craft bar (ZERO raw Unity primitives!).

Exports into Art/Blender/Antigravity/AwakeningLand/FBX/:
  AW_HurdleFlanks.fbx         Weathered carved stone flank ruins blocking both sides of the Jump Hurdle (world coords)
  AW_TrialBays.fbx            Sculpted stone paving & low mossy wall framing the Post-Combo Heavy Ward bay (world coords)
  AW_PracticeWard.fbx         Carved limestone-and-brass sentinel anvil for Heavy & Charged Heavy (local origin)
  AW_PracticeWardShield.fbx   Riveted bronze kite shield with recessed amber fissures (local origin, hides on shatter)
  AW_ResonanceBellFrame.fbx   Carved mossy stone plinth + mortised cedar/stone bell gantry arch (local origin)
  AW_ResonanceBellBody.fbx    Turned 12-sided flanged bronze temple bell + clapper (local origin at pivot, swings)
  AW_PlungeMedallion.fbx      Carved octagonal limestone collar + segmented bronze sun-seal (local origin)
  AW_PlungeCore.fbx           Revealed carved glowing sun-basin core under the Jump-Slam seal (local origin)
  AW_ChimeArch.fbx            Graceful carved limestone & weathered cedar hanging chime shrine arch (local origin)
  AW_ChimePendant.fbx         Burnished bronze-and-ivory wind chime pendant (local origin)
  AW_SanctuaryPedestal.fbx    Carved scalloped limestone sanctuary basin with brass rim (local origin)
  AW_BridgeTerrace.fbx        Stratified cliff buttresses, broken arches & east lookout terrace + balustrade (world coords)
  AW_BridgeTerracePlants.fbx  Ferns, flowering bushes, and grass tufts dressing the bridge terrace & hurdle (world coords)
  AW_PostHareRuins.fbx        Weathered boundary obelisks, broken arch stumps & dry-stone walls north of Mill (world coords)
  AW_CottageFloor.fbx         Warm sculpted oak-plank floor deck + woven hearth rug (local origin, stays 100% opaque!)
  AW_CottageFurniture.fbx     Four-legged timber table, wooden bench, stone hearth + clay amphorae (local origin)

Blender 4.2:
  blender -b --factory-startup --python-exit-code 1 -P build_tutorial_props.py
"""
import math
import random
import sys
from pathlib import Path
from math import sin, cos, pi, radians, degrees

ROOT = Path(__file__).resolve().parent
ANTI_DIR = ROOT.parent
for p in (ROOT, ANTI_DIR, ANTI_DIR.parent / "Claude"):
    if str(p) not in sys.path:
        sys.path.insert(0, str(p))

import bpy
from mathutils import Vector as V
from scenekit import (
    Module, material, lin, hull, stone, box, tube, lump,
    tuft, frame, export, digest,
    STONE, WOOD, BRASS, BRASS_LIT, MOSS, MOSS_LIT, TIMBER,
)
from terrain_helpers import fern, bush, root_tendril, boulder_cluster, ruined_wall_run

random.seed(9015)
bpy.ops.wm.read_factory_settings(use_empty=True)

painted_mat = material("AW_painted", "ffffff")
leafy_mat = material("AW_leafy", "ffffff")

# Harmonised Awakening palette matching AwakeningLand/build.py
LIMESTONE = [lin(h) for h in ("c4b6ab", "b7a8a2", "cfc3b5", "aba0a1", "bdafb0")]
CLIFF = [lin(h) for h in ("9b909c", "897e8f", "aea3a8", "7c7386")]
BRONZE = lin("634935")
BRONZE_DARK = lin("463327")
AGED_BRASS = lin("c89840")
GOLD_GLOW = lin("f0c864")
IVORY = lin("efe6d4")
CEDAR = [lin(h) for h in ("7b5542", "6b4838", "89624c", "5d3e30")]
OAK = [lin(h) for h in ("9c7453", "8d6647", "a87f5d", "7d593e")]
RUG_PLUM = lin("6e4268")
RUG_GOLD = lin("c69d52")
CLAY = lin("b86f54")
EMBER = lin("e87c35")
FERN_TINTS = [lin(h) for h in ("6d8d3b", "87a645", "a2ba52", "5a7a34")]
BUSH_TINTS = [lin(h) for h in ("76943c", "95ae47", "b0c253")]
SNOW_FLOWER = lin("faf4e6")
BLOSSOM_PINK = lin("f8bed0")
VEIN_ROOT = lin("4d3659")


def build_hurdle_flanks():
    """Carved mossy limestone ruin piers flanking both sides of the Jump Hurdle at Z = 28 (world coords)."""
    m = Module("AW_HurdleFlanks", painted_mat)
    # West flank (X = -3.0..-1.55) and East flank (X = 1.55..3.0), centered at Z = 28.0
    for side in (-1, 1):
        cx = side * 2.30
        cz = 28.0
        # Stepped plinth base
        stone(m, (cx, 0.22, cz), (1.42, 0.44, 1.02), side * 3.0, rough=0.05, chips=2, tint=LIMESTONE[1], moss=0.52, bevel=0.04)
        # Main lower & upper ashlar courses
        stone(m, (cx + side * 0.04, 0.78, cz), (1.26, 0.72, 0.88), -side * 2.0, rough=0.05, chips=2, tint=LIMESTONE[0], moss=0.38, bevel=0.04)
        stone(m, (cx + side * 0.08, 1.44, cz), (1.14, 0.64, 0.82), side * 4.0, rough=0.06, chips=3, tint=LIMESTONE[2], moss=0.45, bevel=0.04)
        # Carved overhanging cornice cap (broken/angled slightly for authentic ruin silhouette)
        stone(m, (cx + side * 0.14, 1.88, cz), (1.30, 0.28, 0.96), side * 2.5, rough=0.05, chips=2, tint=LIMESTONE[2], moss=0.62, bevel=0.035, roll=-side * 4.0)
        # Secondary weathered side buttress & tumbled cobbles sealing right against the street wall
        stone(m, (cx + side * 0.42, 0.56, cz - 0.36), (0.64, 1.12, 0.52), side * 12.0, rough=0.06, chips=2, tint=LIMESTONE[3], moss=0.55, bevel=0.035)
        stone(m, (cx - side * 0.48, 0.24, cz + 0.30), (0.48, 0.44, 0.46), side * 28.0, rough=0.07, chips=3, tint=LIMESTONE[4], moss=0.48, bevel=0.03)
        stone(m, (cx - side * 0.44, 0.18, cz - 0.34), (0.42, 0.34, 0.40), -side * 19.0, rough=0.06, chips=2, tint=LIMESTONE[1], moss=0.44, bevel=0.03)
        # Small bronze lantern bracket accent on inner pier face
        box(m, (cx - side * 0.54, 1.38, cz - 0.26), (0.14, 0.22, 0.14), 0.0, tint=AGED_BRASS, bevel=0.015)
    return m


def build_trial_bays():
    """Sculpted mossy stone paving & low ruin enclosure for the Post-Combo Heavy Ward bay (X 3..6.4, Z 44.3..49.7)."""
    m = Module("AW_TrialBays", painted_mat)
    # Beveled stone flags extending east of the Z 44..50 connector neck into the dedicated Heavy Ward bay.
    for ix in range(4):
        for iz in range(5):
            fx = 3.15 + ix * 0.85 + random.uniform(-0.04, 0.04)
            fz = 44.75 + iz * 1.08 + random.uniform(-0.04, 0.04)
            stone(m, (fx, -0.05, fz), (0.80, 0.14, 1.00), random.uniform(-4, 4), rough=0.03, chips=1,
                  tint=random.choice(LIMESTONE), moss=0.30, bevel=0.025)
    # Low weathered limestone sanctuary curb framing the bay's north, east, and south edges.
    for fz in (44.35, 49.65):
        for ix in range(4):
            stone(m, (3.25 + ix * 0.88, 0.34, fz), (0.84, 0.72, 0.46), random.uniform(-3, 3), rough=0.05, chips=2,
                  tint=random.choice(LIMESTONE), moss=0.48, bevel=0.035)
    for iz in range(5):
        fz = 44.9 + iz * 1.05
        h_blk = 0.78 + 0.32 * sin(iz * 1.1)
        stone(m, (6.45, h_blk * 0.5, fz), (0.50, h_blk, 1.00), random.uniform(-3, 3), rough=0.05, chips=2,
              tint=random.choice(LIMESTONE), moss=0.52, bevel=0.035)
    # Corner plinth posts framing the bay entrance cleanly.
    for fz in (44.35, 49.65):
        stone(m, (6.42, 0.62, fz), (0.72, 1.24, 0.72), 4.0, rough=0.05, chips=2, tint=LIMESTONE[2], moss=0.50, bevel=0.04)
        stone(m, (6.42, 1.28, fz), (0.84, 0.16, 0.84), 4.0, rough=0.03, chips=1, tint=LIMESTONE[0], moss=0.60, bevel=0.03)
    return m


def build_practice_ward():
    """Carved stone-and-brass Ancient Practice Ward sentinel bust + separate faceted bronze shield."""
    body = Module("AW_PracticeWard", painted_mat)
    shield = Module("AW_PracticeWardShield", painted_mat)

    # Stepped octagonal limestone plinth
    tube(body, (0, 0.0, 0), (0, 0.22, 0), 0.74, 0.68, LIMESTONE[1], n=8, bevel=0.03, moss=0.45)
    tube(body, (0, 0.22, 0), (0, 0.38, 0), 0.60, 0.56, LIMESTONE[2], n=8, bevel=0.025, moss=0.35)
    # Tapered carved limestone sentinel torso & broad sculpted shoulders
    tube(body, (0, 0.36, -0.05), (0, 1.48, -0.05), 0.40, 0.48, LIMESTONE[0], n=8, bevel=0.03, moss=0.22)
    stone(body, (0, 1.56, -0.04), (1.06, 0.28, 0.56), 0.0, rough=0.03, chips=1, tint=BRONZE, moss=0.12, bevel=0.03)
    # Riveted bronze shoulder pauldrons angled cleanly
    for s in (-1, 1):
        stone(body, (s * 0.54, 1.50, -0.02), (0.28, 0.36, 0.48), s * 10.0, rough=0.025, chips=1, tint=AGED_BRASS, bevel=0.025, roll=s * 18.0)
    # Carved faceted stone guardian helm with sweeping bronze crest horns
    tube(body, (0, 1.70, -0.04), (0, 2.12, -0.04), 0.24, 0.18, LIMESTONE[2], n=6, bevel=0.025, moss=0.18)
    box(body, (0, 1.92, 0.14), (0.22, 0.07, 0.08), 0.0, tint=GOLD_GLOW, bevel=0.01)  # visor slit
    for s in (-1, 1):
        tube(body, (s * 0.16, 1.98, -0.04), (s * 0.40, 2.38, 0.04), 0.075, 0.032, AGED_BRASS, n=6, bevel=0.015)
    # Exposed glowing brass core prism nested in chest cavity (revealed once shield shatters!)
    tube(body, (0, 0.90, 0.14), (0, 1.38, 0.14), 0.16, 0.04, GOLD_GLOW, n=6, bevel=0.01)
    tube(body, (0, 0.90, 0.14), (0, 0.66, 0.14), 0.16, 0.04, GOLD_GLOW, n=6, bevel=0.01)

    # Separate faceted bronze kite shield (local origin at shield center (0, 1.06, 0.44))
    pts_shield = [
        V((-0.56, 0.64, -0.07)), V((0.56, 0.64, -0.07)),
        V((-0.60, 0.12, -0.07)), V((0.60, 0.12, -0.07)),
        V((-0.40, -0.44, -0.07)), V((0.40, -0.44, -0.07)),
        V((0.0, -0.76, -0.07)),
        V((-0.48, 0.58, 0.11)), V((0.48, 0.58, 0.11)),
        V((-0.52, 0.12, 0.13)), V((0.52, 0.12, 0.13)),
        V((-0.34, -0.38, 0.10)), V((0.34, -0.38, 0.10)),
        V((0.0, -0.68, 0.08)),
    ]
    hull(shield, pts_shield, BRONZE, bevel=0.03, ao=0.22, jitter=0.04)
    # Forged brass border ribs & diamond boss medallion
    box(shield, (0, 0.62, 0.05), (1.06, 0.10, 0.14), 0.0, tint=AGED_BRASS, bevel=0.015)
    box(shield, (0, 0.08, 0.14), (0.30, 0.30, 0.08), 0.0, tint=BRASS_LIT, roll=45.0, bevel=0.015)
    # Recessed glowing amber crack chevrons across the face of the shield
    box(shield, (-0.18, 0.28, 0.14), (0.055, 0.52, 0.04), 0.0, tint=GOLD_GLOW, roll=26.0, bevel=0.008)
    box(shield, (0.18, -0.14, 0.14), (0.055, 0.56, 0.04), 0.0, tint=GOLD_GLOW, roll=-32.0, bevel=0.008)
    box(shield, (0.0, -0.32, 0.13), (0.46, 0.05, 0.04), 0.0, tint=GOLD_GLOW, roll=12.0, bevel=0.008)
    return body, shield


def build_resonance_bell():
    """Carved stone plinth + mortised cedar gantry arch + separate 12-sided flanged bronze temple bell."""
    frm = Module("AW_ResonanceBellFrame", painted_mat)
    bell = Module("AW_ResonanceBellBody", painted_mat)

    # Stepped mossy limestone plinth base
    tube(frm, (0, 0.0, 0), (0, 0.20, 0), 0.72, 0.66, LIMESTONE[1], n=8, bevel=0.03, moss=0.45)
    # Stone post shoes left & right
    for s in (-1, 1):
        stone(frm, (s * 0.52, 0.32, 0), (0.28, 0.42, 0.28), 0.0, rough=0.025, chips=1, tint=LIMESTONE[2], moss=0.35, bevel=0.025)
        # Chamfered cedar upright posts
        box(frm, (s * 0.52, 1.24, 0), (0.15, 1.68, 0.15), 0.0, tint=CEDAR[0], bevel=0.02)
        # Diagonal knee-braces supporting the top lintel
        box(frm, (s * 0.34, 1.84, 0), (0.10, 0.44, 0.10), 0.0, tint=CEDAR[1], roll=-s * 42.0, bevel=0.015)
        # Decorative brass cap collar
        box(frm, (s * 0.52, 2.04, 0), (0.20, 0.10, 0.20), 0.0, tint=AGED_BRASS, bevel=0.015)
    # Overhanging sculpted temple gable crossbeam & brass ridge cap
    box(frm, (0, 2.12, 0), (1.52, 0.18, 0.22), 0.0, tint=CEDAR[2], bevel=0.025)
    box(frm, (0, 2.24, 0), (1.64, 0.10, 0.28), 0.0, tint=LIMESTONE[2], bevel=0.02)
    box(frm, (0, 1.98, 0), (0.34, 0.12, 0.14), 0.0, tint=AGED_BRASS, bevel=0.015)

    # Separate bronze temple bell (origin at top suspension pivot (0, 1.92, 0))
    tube(bell, (0, 0.0, 0), (0, -0.14, 0), 0.08, 0.14, AGED_BRASS, n=8, bevel=0.015)   # crown loop
    tube(bell, (0, -0.14, 0), (0, -0.34, 0), 0.16, 0.26, BRONZE, n=12, bevel=0.015)    # upper shoulder
    tube(bell, (0, -0.34, 0), (0, -0.74, 0), 0.26, 0.34, AGED_BRASS, n=12, bevel=0.015)  # waist
    tube(bell, (0, -0.74, 0), (0, -0.92, 0), 0.34, 0.44, BRASS_LIT, n=12, bevel=0.018)   # flared sound-bow
    tube(bell, (0, -0.48, 0), (0, -0.54, 0), 0.31, 0.31, GOLD_GLOW, n=12, bevel=0.008)   # decorative chime band
    lump(bell, (0, -0.94, 0), 0.12, GOLD_GLOW, squash=0.9, n=8, bevel=0.01)             # clapper
    return frm, bell


def build_plunge_medallion():
    """Carved octagonal limestone & bronze sun-medallion floor seal + revealed sun core underneath."""
    cap = Module("AW_PlungeMedallion", painted_mat)
    core = Module("AW_PlungeCore", painted_mat)

    # Recessed stone rim ring (8 beveled stone curb segments framing the seal!)
    for i in range(8):
        ang = i * pi / 4.0 + pi / 8.0
        px, pz = cos(ang) * 1.24, sin(ang) * 1.24
        stone(cap, (px, 0.07, pz), (0.98, 0.16, 0.34), -degrees(ang) + 90.0, rough=0.03, chips=1,
              tint=LIMESTONE[i % len(LIMESTONE)], moss=0.38, bevel=0.025)
    # 8 carved bronze pie-wedge relief plates with glowing golden fracture seams between them!
    for i in range(8):
        ang = i * pi / 4.0
        px, pz = cos(ang) * 0.58, sin(ang) * 0.58
        stone(cap, (px, 0.08, pz), (0.56, 0.12, 0.42), -degrees(ang), rough=0.02, chips=1,
              tint=BRONZE if i % 2 == 0 else BRONZE_DARK, bevel=0.02)
        # Radiant golden fracture ray between slabs
        ray_a = ang + pi / 8.0
        box(cap, (cos(ray_a) * 0.56, 0.135, sin(ray_a) * 0.56), (0.92, 0.03, 0.055), -degrees(ray_a), tint=GOLD_GLOW, bevel=0.006)
    # Raised carved brass sun boss at center
    tube(cap, (0, 0.06, 0), (0, 0.18, 0), 0.36, 0.28, AGED_BRASS, n=8, bevel=0.02)
    tube(cap, (0, 0.17, 0), (0, 0.22, 0), 0.18, 0.14, GOLD_GLOW, n=8, bevel=0.01)

    # Revealed sun-core basin (visible once Jump-Slam shatters the medallion!)
    for i in range(8):
        ang = i * pi / 4.0 + pi / 8.0
        px, pz = cos(ang) * 1.24, sin(ang) * 1.24
        stone(core, (px, 0.07, pz), (0.98, 0.16, 0.34), -degrees(ang) + 90.0, rough=0.03, chips=2,
              tint=LIMESTONE[i % len(LIMESTONE)], moss=0.38, bevel=0.025)
    tube(core, (0, 0.02, 0), (0, 0.09, 0), 1.02, 0.94, GOLD_GLOW, n=12, bevel=0.02)
    tube(core, (0, 0.08, 0), (0, 0.15, 0), 0.52, 0.42, BRASS_LIT, n=8, bevel=0.015)
    return cap, core


def build_chime_arch():
    """Graceful carved mossy limestone & weathered cedar shrine archway + warm bronze wind-chime pendant."""
    arch = Module("AW_ChimeArch", painted_mat)
    pendant = Module("AW_ChimePendant", painted_mat)

    # Tapered carved limestone pillar bases left & right (span 6.4 m wide, height 3.55 m)
    for s in (-1, 1):
        px = s * 3.15
        stone(arch, (px, 0.26, 0), (0.78, 0.52, 0.78), s * 2.0, rough=0.04, chips=2, tint=LIMESTONE[1], moss=0.50, bevel=0.035)
        stone(arch, (px, 0.72, 0), (0.62, 0.44, 0.62), -s * 2.0, rough=0.04, chips=2, tint=LIMESTONE[2], moss=0.40, bevel=0.03)
        # Weathered cedar main column slightly canted inward (torii/shrine grace!)
        tube(arch, (px, 0.90, 0), (px - s * 0.16, 3.38, 0), 0.19, 0.15, CEDAR[0], n=8, bevel=0.02)
        # Diagonal timber brackets & brass collar bands
        box(arch, (px - s * 0.46, 2.98, 0), (0.11, 0.68, 0.11), 0.0, tint=CEDAR[1], roll=-s * 42.0, bevel=0.015)
        box(arch, (px - s * 0.14, 3.22, 0), (0.36, 0.12, 0.36), 0.0, tint=AGED_BRASS, bevel=0.015)
        # Carved upturned timber finial tips at both ends of the top lintel
        box(arch, (s * 3.55, 3.58, 0), (0.68, 0.16, 0.26), 0.0, tint=CEDAR[2], roll=s * 11.0, bevel=0.02)
        box(arch, (s * 3.62, 3.70, 0), (0.64, 0.10, 0.30), 0.0, tint=LIMESTONE[2], roll=s * 11.0, bevel=0.018)
    # Graceful double-beam shrine lintel (lower tie-beam + upper stone-capped lintel)
    box(arch, (0, 3.12, 0), (6.50, 0.15, 0.18), 0.0, tint=CEDAR[1], bevel=0.02)
    box(arch, (0, 3.46, 0), (6.80, 0.20, 0.26), 0.0, tint=CEDAR[0], bevel=0.025)
    box(arch, (0, 3.60, 0), (6.95, 0.12, 0.32), 0.0, tint=LIMESTONE[2], moss=0.35, bevel=0.02)
    # Central carved brass keystone emblem
    box(arch, (0, 3.28, 0), (0.38, 0.42, 0.24), 0.0, tint=AGED_BRASS, bevel=0.02)
    box(arch, (0, 3.28, 0.13), (0.18, 0.18, 0.06), 0.0, tint=GOLD_GLOW, roll=45.0, bevel=0.008)

    # Separate hanging wind-chime pendant (centered at crystal hit point y=0, hanging cord extends +1.0m up to lintel!)
    tube(pendant, (0, 0.48, 0), (0, 1.02, 0), 0.022, 0.022, BRONZE_DARK, n=6, bevel=0.0)   # fine bronze chain up to beam
    tube(pendant, (0, 0.36, 0), (0, 0.50, 0), 0.16, 0.08, AGED_BRASS, n=8, bevel=0.012)   # carved brass cap bell
    # Central faceted ivory-gold chime lantern & 4 surrounding bronze wind-chime tubes!
    tube(pendant, (0, 0.0, 0), (0, 0.34, 0), 0.16, 0.06, GOLD_GLOW, n=6, bevel=0.01)
    tube(pendant, (0, 0.0, 0), (0, -0.32, 0), 0.16, 0.05, IVORY, n=6, bevel=0.01)
    for k in range(4):
        ang = k * pi * 0.5 + pi * 0.25
        cx, cz = cos(ang) * 0.20, sin(ang) * 0.20
        tube(pendant, (cx, 0.30, cz), (cx, -0.26 - 0.06 * (k % 2), cz), 0.032, 0.032, BRASS_LIT, n=6, bevel=0.006)
    return arch, pendant


def build_sanctuary_pedestal():
    """Carved scalloped octagonal limestone sanctuary basin with brass rim (for Heal Orb / Echo Spring / Flask Shrine)."""
    m = Module("AW_SanctuaryPedestal", painted_mat)
    # Stepped octagonal base
    tube(m, (0, 0.0, 0), (0, 0.14, 0), 0.86, 0.78, LIMESTONE[1], n=8, bevel=0.03, moss=0.45)
    tube(m, (0, 0.14, 0), (0, 0.48, 0), 0.50, 0.44, LIMESTONE[0], n=8, bevel=0.025, moss=0.30)
    # Flared carved bowl & antique brass collar
    tube(m, (0, 0.46, 0), (0, 0.68, 0), 0.44, 0.68, LIMESTONE[2], n=8, bevel=0.025, moss=0.25)
    tube(m, (0, 0.66, 0), (0, 0.74, 0), 0.72, 0.70, AGED_BRASS, n=8, bevel=0.015)
    # Four decorative carved stone buttress scrolls around the stem
    for k in range(4):
        ang = k * pi * 0.5
        px, pz = cos(ang) * 0.48, sin(ang) * 0.48
        stone(m, (px, 0.34, pz), (0.18, 0.38, 0.26), -degrees(ang) + 90.0, rough=0.02, chips=1, tint=LIMESTONE[2], moss=0.32, bevel=0.02)
    return m


def build_bridge_terrace_and_plants():
    """PT-16: Genuine Blender 4.2 sculpted Fractured Bridge cliff strata, broken arch ribs, east lookout terrace & foliage!"""
    m = Module("AW_BridgeTerrace", painted_mat)
    pl = Module("AW_BridgeTerracePlants", leafy_mat)

    # 1. Stratified mossy limestone cliff buttresses & broken bridge-arch ribs descending into the gorge mist!
    strata_clusters = [
        # West gorge chasm cliff shelves & broken piers
        (-11.2, -3.4, 106.0, 2.2, 18.0),
        (-13.8, -5.2, 111.2, 2.6, -24.0),
        (-7.6, -4.6, 115.2, 2.1, 32.0),
        (1.6, -3.8, 112.4, 1.8, 26.0),
        # East canyon flank supporting the lookout terrace
        (14.8, -3.2, 105.6, 2.3, -15.0),
        (16.6, -5.0, 109.2, 2.5, 20.0),
        (13.2, -2.4, 101.8, 1.7, -30.0),
    ]
    for sx, sy, sz, rad, yaw in strata_clusters:
        # Stacked organic chamfered rock strata shelves (never blocky cubes!)
        for tier in range(3):
            ty = sy - tier * 1.15
            sc = rad * (1.0 + tier * 0.28)
            stone(m, (sx + random.uniform(-0.4, 0.4), ty, sz + random.uniform(-0.4, 0.4)),
                  (sc * 1.45, random.uniform(0.85, 1.25), sc * 1.15),
                  yaw + random.uniform(-18, 18), rough=0.14, chips=3,
                  tint=random.choice(CLIFF), moss=0.62 if tier == 0 else 0.28, bevel=0.05,
                  pitch=random.uniform(-5, 5), roll=random.uniform(-5, 5))

    # Broken ruined stone bridge-arch rib jutting out of the west cliff into the violet chasm
    for k in range(6):
        t = k / 5.0
        ax = -6.2 - t * 4.8
        ay = -1.2 + sin(t * pi * 0.72) * 1.9 - t * 0.9
        az = 104.2 + t * 2.2
        stone(m, (ax, ay, az), (1.15, 0.72, 1.35), -24.0, rough=0.06, chips=2,
              tint=random.choice(LIMESTONE), moss=0.45, bevel=0.04, roll=16.0 - t * 34.0)

    # 2. East Lookout Terrace (X = 7.6..12.6, Z = 103.6..107.8) — stepped mossy masonry foundation + beveled paving!
    # Tapered stone foundation corbel pier plunging smoothly into the gorge
    for tier, (y0, h_t, w_x, w_z) in enumerate([
        (-0.42, 0.72, 5.2, 4.4),
        (-1.35, 1.25, 4.7, 4.0),
        (-2.75, 1.65, 4.2, 3.6),
        (-4.55, 2.05, 3.8, 3.3),
        (-6.60, 2.20, 3.6, 3.2),
    ]):
        for ix in (-1, 1):
            for iz in (-1, 1):
                stone(m, (10.1 + ix * w_x * 0.24, y0, 105.7 + iz * w_z * 0.24),
                      (w_x * 0.52, h_t, w_z * 0.52), random.uniform(-3, 3), rough=0.07, chips=2,
                      tint=random.choice(LIMESTONE if tier < 2 else CLIFF),
                      moss=0.52 if tier < 2 else 0.24, bevel=0.045)

    # Sculpted beveled paving flagstones across the terrace deck (flush at Y = 0.0!)
    for ix in range(6):
        for iz in range(5):
            fx = 7.85 + ix * 0.86 + random.uniform(-0.04, 0.04)
            fz = 103.95 + iz * 0.84 + random.uniform(-0.04, 0.04)
            stone(m, (fx, -0.05, fz), (0.82, 0.14, 0.80), random.uniform(-5, 5), rough=0.03, chips=1,
                  tint=random.choice(LIMESTONE), moss=0.28, bevel=0.025)

    # Carved mossy stone balustrade parapets + corner ruin columns framing the lookout!
    # South parapet (X = 7.8..12.6, Z = 103.55)
    for k in range(5):
        stone(m, (8.25 + k * 0.98, 0.38, 103.52), (0.94, 0.76, 0.42), random.uniform(-2, 2), rough=0.045, chips=2,
              tint=random.choice(LIMESTONE), moss=0.45, bevel=0.03)
    # North parapet (X = 8.8..12.6, Z = 107.88)
    for k in range(4):
        stone(m, (9.25 + k * 0.96, 0.38, 107.88), (0.92, 0.76, 0.42), random.uniform(-2, 2), rough=0.045, chips=2,
              tint=random.choice(LIMESTONE), moss=0.45, bevel=0.03)
    # East parapet overlooking the waterfall & chasm (X = 12.68, Z = 103.7..107.7)
    for k in range(4):
        stone(m, (12.68, 0.42, 104.2 + k * 1.00), (0.44, 0.84, 0.96), random.uniform(-2, 2), rough=0.045, chips=2,
              tint=random.choice(LIMESTONE), moss=0.48, bevel=0.03)

    # Carved broken lookout corner columns (SE & NE) with mossy capitals
    for pz, h_col in ((103.58, 2.35), (107.82, 1.72)):
        stone(m, (12.62, 0.25, pz), (0.76, 0.50, 0.76), 5.0, rough=0.04, chips=2, tint=LIMESTONE[1], moss=0.52, bevel=0.035)
        tube(m, (12.62, 0.46, pz), (12.62, h_col, pz), 0.28, 0.24, LIMESTONE[0], n=8, bevel=0.025, moss=0.32)
        stone(m, (12.62, h_col + 0.10, pz), (0.68, 0.22, 0.68), 8.0, rough=0.04, chips=2, tint=LIMESTONE[2], moss=0.60, bevel=0.03)

    # Carved sanctuary reliquary plinth at east focal point of the lookout (11.35, 0, 105.7)
    rx, rz = 11.35, 105.7
    tube(m, (rx, 0.0, rz), (rx, 0.16, rz), 0.78, 0.70, LIMESTONE[1], n=8, bevel=0.025, moss=0.40)
    tube(m, (rx, 0.16, rz), (rx, 0.64, rz), 0.46, 0.40, LIMESTONE[2], n=8, bevel=0.025, moss=0.28)
    tube(m, (rx, 0.62, rz), (rx, 0.72, rz), 0.56, 0.54, AGED_BRASS, n=8, bevel=0.015)

    # Gnarled hanging roots gripping the east lookout pier into the chasm
    for k in range(3):
        ang = -0.45 + k * 0.48
        pts = [
            (12.5 + cos(ang) * 0.2, -0.25, 104.5 + k * 1.1),
            (12.9 + cos(ang) * 0.4, -1.25, 104.6 + k * 1.1),
            (12.8 + cos(ang) * 0.3, -2.55, 104.4 + k * 1.1),
            (12.5 + cos(ang) * 0.2, -3.70, 104.5 + k * 1.1),
        ]
        root_tendril(m, pts, 0.11, 0.035, VEIN_ROOT, n=6, moss=0.42)

    # Lush ferns, flowering bushes & grass tufts dressing the bridge terrace corners AND jump hurdle flanks!
    foliage_spots = [
        # Bridge lookout terrace rim
        (12.35, 0.02, 103.95, 0.72), (12.30, 0.02, 107.45, 0.68), (8.35, 0.02, 103.85, 0.58),
        (9.55, 0.02, 107.55, 0.55), (14.4, -2.6, 105.2, 0.85), (-10.8, -2.8, 105.8, 0.90),
        # Jump hurdle flank stones
        (-2.85, 0.02, 27.45, 0.56), (2.85, 0.02, 27.45, 0.56), (-2.75, 0.02, 28.55, 0.52), (2.75, 0.02, 28.55, 0.52),
        # Post-Combo Heavy Ward bay corners
        (6.05, 0.02, 44.75, 0.62), (6.05, 0.02, 49.25, 0.62),
    ]
    for fx, fy, fz, sc in foliage_spots:
        fern(pl, (fx, fy, fz), sc, FERN_TINTS, 7)
        bush(pl, (fx + random.uniform(-0.25, 0.25), fy, fz + random.uniform(-0.25, 0.25)), sc * 0.72,
             BUSH_TINTS, FERN_TINTS[3], blossom_tint=(SNOW_FLOWER, BLOSSOM_PINK), blossom_prob=0.28)
        tuft(pl, (fx + random.uniform(-0.2, 0.2), fy, fz + random.uniform(-0.2, 0.2)), sc * 0.45, 6, tints=(FERN_TINTS[3], FERN_TINTS[2]))

    return m, pl


def build_post_hare_ruins():
    """PT-14: Sculpted weathered boundary obelisks, broken archways & mossy dry-stone walls north of Mill Hare (Z 246..288)."""
    m = Module("AW_PostHareRuins", painted_mat)
    # Pair of weathered milestone obelisks framing the War Front approach road at Z = 250..254
    for ox, oz, h_o, yaw in ((6.6, 249.5, 3.2, 12.0), (19.6, 253.5, 3.5, -16.0)):
        stone(m, (ox, 0.15, oz), (1.45, 0.72, 1.45), yaw, rough=0.06, chips=2, tint=LIMESTONE[1], moss=0.55, bevel=0.04)
        tube(m, (ox, 0.45, oz), (ox, h_o, oz), 0.54, 0.34, LIMESTONE[0], n=6, bevel=0.03, moss=0.35)
        stone(m, (ox, h_o + 0.18, oz), (0.86, 0.42, 0.86), yaw + 15.0, rough=0.05, chips=2, tint=LIMESTONE[2], moss=0.50, bevel=0.035)
        # Fallen rubble stones around base
        stone(m, (ox + 0.95, 0.12, oz - 0.55), (0.68, 0.48, 0.58), yaw + 34.0, rough=0.07, chips=3, tint=CLIFF[0], moss=0.58, bevel=0.03)
    # Distant weathered ruin gateway piers & broken stone walls at Z = 274..282
    for rx, rz, yaw in ((4.8, 274.0, 22.0), (21.8, 278.0, -18.0)):
        stone(m, (rx, 0.45, rz), (1.85, 1.25, 1.35), yaw, rough=0.07, chips=3, tint=LIMESTONE[3], moss=0.45, bevel=0.04)
        stone(m, (rx, 1.75, rz), (1.45, 1.55, 1.15), yaw - 4.0, rough=0.08, chips=3, tint=LIMESTONE[1], moss=0.38, bevel=0.04)
        stone(m, (rx + (1.2 if rx < 13 else -1.2), 2.75, rz), (1.65, 0.55, 1.10), yaw, rough=0.06, chips=2, tint=LIMESTONE[2], moss=0.52, bevel=0.04, roll=-14.0 if rx < 13 else 14.0)
        # Low flanking mossy dry-stone wall segment
        for k in range(3):
            dx = (-1.6 - k * 1.1) if rx < 13 else (1.6 + k * 1.1)
            stone(m, (rx + dx, 0.42, rz + k * 0.4), (1.15, 0.95 - k * 0.18, 0.65), yaw + random.uniform(-6, 6),
                  rough=0.06, chips=2, tint=random.choice(LIMESTONE), moss=0.55, bevel=0.035)
    return m


def build_cottage_floor_and_furniture():
    """PT-16: Opaque sculpted oak-plank cottage floor + woven hearth rug, and rich timber/stone cottage furnishings!"""
    flr = Module("AW_CottageFloor", painted_mat)
    furn = Module("AW_CottageFurniture", painted_mat)

    # Sculpted oak floorboards (5.4 m x 5.6 m) flush at Y = 0.025 (stays 100% opaque when roof/walls fade!)
    for i in range(9):
        px = -2.40 + i * 0.60
        for seg in range(2):
            pz = -1.35 + seg * 2.70 + (0.12 if i % 2 == 0 else -0.12)
            box(flr, (px, 0.018, pz), (0.56, 0.04, 2.58), 0.0, tint=OAK[(i + seg) % len(OAK)], bevel=0.008, ao=0.14, jitter=0.03)
    # Cozy woven plum-and-gold rug right in the center of the cottage floor!
    box(flr, (0.0, 0.042, 0.0), (2.25, 0.025, 2.85), 0.0, tint=RUG_PLUM, bevel=0.008, ao=0.08, jitter=0.02)
    box(flr, (0.0, 0.048, 0.0), (1.92, 0.018, 2.52), 0.0, tint=RUG_GOLD, bevel=0.006, ao=0.05, jitter=0.02)
    box(flr, (0.0, 0.052, 0.0), (1.68, 0.014, 2.28), 0.0, tint=RUG_PLUM, bevel=0.006, ao=0.05, jitter=0.02)

    # Four-legged timber cottage dining table (centered at (0.4, 0, 0))
    tx, tz = 0.35, 0.0
    box(furn, (tx, 0.78, tz), (0.98, 0.09, 1.68), 0.0, tint=OAK[0], bevel=0.015)
    for lx in (-0.38, 0.38):
        for lz in (-0.68, 0.68):
            box(furn, (tx + lx, 0.37, tz + lz), (0.10, 0.74, 0.10), 0.0, tint=CEDAR[1], bevel=0.012)
    box(furn, (tx, 0.24, tz), (0.10, 0.08, 1.38), 0.0, tint=CEDAR[1], bevel=0.01)  # floor stretcher rail
    # Wooden dinner bowls & warm pitcher on tabletop
    tube(furn, (tx - 0.14, 0.82, tz - 0.28), (tx - 0.14, 0.90, tz - 0.28), 0.10, 0.15, CLAY, n=8, bevel=0.01)
    tube(furn, (tx + 0.16, 0.82, tz + 0.32), (tx + 0.16, 0.90, tz + 0.32), 0.10, 0.15, CLAY, n=8, bevel=0.01)
    tube(furn, (tx + 0.02, 0.82, tz + 0.02), (tx + 0.02, 1.06, tz + 0.02), 0.11, 0.07, IVORY, n=8, bevel=0.01)

    # Matching four-legged wooden bench tucked beside the table
    bx, bz = -0.42, 0.0
    box(furn, (bx, 0.44, bz), (0.38, 0.07, 1.34), 0.0, tint=OAK[2], bevel=0.012)
    for lz in (-0.52, 0.52):
        box(furn, (bx, 0.21, bz + lz), (0.30, 0.42, 0.09), 0.0, tint=CEDAR[0], bevel=0.01)

    # Carved stone hearth & glowing ember bed against the back wall (+X = 1.95)
    hx, hz = 1.95, 0.0
    stone(furn, (hx, 0.10, hz), (0.95, 0.20, 1.75), 0.0, rough=0.03, chips=1, tint=LIMESTONE[1], bevel=0.025)
    for sz in (-0.64, 0.64):
        stone(furn, (hx + 0.04, 0.62, hz + sz), (0.76, 0.92, 0.42), 0.0, rough=0.035, chips=2, tint=LIMESTONE[0], bevel=0.03)
    stone(furn, (hx + 0.02, 1.16, hz), (0.88, 0.24, 1.82), 0.0, rough=0.03, chips=1, tint=LIMESTONE[2], bevel=0.025)
    lump(furn, (hx - 0.04, 0.26, hz), 0.28, EMBER, squash=0.55, n=8, bevel=0.01)
    box(furn, (hx - 0.06, 0.28, hz - 0.14), (0.14, 0.12, 0.52), 25.0, tint=CEDAR[3], bevel=0.01)

    # Pair of stoneware amphorae & wooden supply crate in the corner
    stone(furn, (1.45, 0.32, 1.85), (0.64, 0.64, 0.64), 12.0, rough=0.02, chips=1, tint=CEDAR[0], bevel=0.02)
    tube(furn, (1.55, 0.0, -1.78), (1.55, 0.48, -1.78), 0.18, 0.24, CLAY, n=8, bevel=0.015)
    tube(furn, (1.55, 0.48, -1.78), (1.55, 0.68, -1.78), 0.22, 0.11, CLAY, n=8, bevel=0.012)
    tube(furn, (1.12, 0.0, -2.02), (1.12, 0.36, -2.02), 0.14, 0.18, CLAY, n=8, bevel=0.012)
    return flr, furn


hurdle_flanks = build_hurdle_flanks()
trial_bays = build_trial_bays()
ward_body, ward_shield = build_practice_ward()
bell_frame, bell_body = build_resonance_bell()
plunge_cap, plunge_core = build_plunge_medallion()
chime_arch, chime_pendant = build_chime_arch()
sanctuary_ped = build_sanctuary_pedestal()
bridge_terrace, bridge_plants = build_bridge_terrace_and_plants()
post_hare_ruins = build_post_hare_ruins()
cottage_floor, cottage_furn = build_cottage_floor_and_furniture()

modules = [
    hurdle_flanks,
    trial_bays,
    ward_body,
    ward_shield,
    bell_frame,
    bell_body,
    plunge_cap,
    plunge_core,
    chime_arch,
    chime_pendant,
    sanctuary_ped,
    bridge_terrace,
    bridge_plants,
    post_hare_ruins,
    cottage_floor,
    cottage_furn,
]

objects = export(ROOT / "FBX", modules)
print("W9_TUTORIAL_PROPS", {m.name: m.tris() for m in modules}, "total", sum(m.tris() for m in modules), "digest", digest(modules))
