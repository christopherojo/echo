# Campaign Visual & Performance Audit (All 8 Stages)

- **Unity:** `6000.3.10f1`
- **Camera:** `1280x720`, FOV `40`, offset `(0, 11, -18)` (pitch `31.4°`, matching `TerrainPreviewCapture.cs`), URP batchmode render with 2 warmup frames per scene.
- **EditMode Lighting Parity:** `GorgeMist`, `CameraHaze`, `Dusk`, and `LocalLampRig` shader globals are applied per shot from serialized scene data. `MirrorView` planar reflections and dynamic `CavePassage` volumes are inactive in EditMode (flagged below).
- **UI:** All `Canvas` components hidden for unobstructed environment inspection.

## Scene Performance & Landmark Summary

| # | Stage | Enabled Renderers (Mesh / Skin) | Triangles | Shadow Casters | Active RT Lights (Dir / Local) | Active Colliders | Unique Mats | Spawn Target | Landmark Target |
|---|---|---:|---:|---:|---:|---:|---:|---|---|
| 01 | **Awakening** | 681 (663 / 18) | 1,943,000 | 461 | 1 (1 / 0) | 404 | 60 | `(-3.0, 0.1, -2.0)` | `(13.0, 0.0, 208.0)` — MillHareArena._centre |
| 02 | **WarFront** | 223 (214 / 9) | 1,068,690 | 175 | 1 (1 / 0) | 143 | 70 | `(13.0, 0.1, 225.0)` | `(24.5, 5.5, 418.0)` — Checkpoint (Terrace Checkpoint, order 7) |
| 03 | **SaltPans** | 37 (34 / 3) | 982,519 | 25 | 1 (1 / 0) | 129 | 14 | `(-0.4, 6.1, 0.0)` | `(6.0, 0.0, 107.0)` — BossGround._ray (RayPool) |
| 04 | **Highmarch** | 50 (50 / 0) | 1,029,310 | 41 | 1 (1 / 0) | 54 | 9 | `(-0.6, 0.1, 0.4)` | `(32.0, 25.5, 123.0)` — Checkpoint (Gate Checkpoint, order 6) |
| 05 | **BuriedPass** | 30 (29 / 1) | 774,511 | 22 | 1 (1 / 0) | 30 | 11 | `(-4.2, 0.1, 2.0)` | `(30.0, 13.5, 138.0)` — BossGround._ram (RamArena) |
| 06 | **Ashforge** | 145 (144 / 1) | 1,345,300 | 114 | 1 (1 / 0) | 120 | 13 | `(-1.0, 0.1, 0.0)` | `(-40.0, 22.0, 114.0)` — BossGround._pangolin (KilnArena) |
| 07 | **Fenlight** | 175 (174 / 1) | 1,353,645 | 113 | 1 (1 / 0) | 107 | 15 | `(0.0, 1.1, 0.0)` | `(2.0, 0.0, 168.0)` — BossGround._heron (HeronArena) |
| 08 | **Greenwood** | 470 (466 / 4) | 4,220,651 | 310 | 1 (1 / 0) | 97 | 42 | `(-16.0, 6.4, -21.0)` | `(13.0, 15.0, 194.0)` — BossGround._stag (StagArena) |

## Atmosphere, Systems & Geometry Hotspots

| Stage | Fog (Spawn / Landmark) | Active Systems | Top-3 Triangle Roots | Top-3 Renderer Roots |
|---|---|---|---|---|
| **Awakening** | Linear `24-70m` / `24-70m` | CameraHaze, GorgeMist, LocalLampRig, SmallLight×20, Particles×3 | `Awakening Sculpted Land` (548,108), `Tutorial Stretch` (391,575), `Forgotten Village` (315,292) | `Duel Street` (181), `Fractured Bridge` (132), `Forgotten Village` (107) |
| **WarFront** | Linear `24-70m` / `35-81m` | CameraHaze, GorgeMist, LocalLampRig, SmallLight×2, Particles×1 | `Saltcoast Land` (401,366), `Saltcoast Market` (184,615), `War Front Field` (129,479) | `Saltcoast Upper` (62), `Saltcoast Market Pieces` (26), `War Front Pieces` (25) |
| **SaltPans** | Linear `45-150m` / `33-138m` | CameraHaze, MirrorView* | `Salt Pans Land` (882,419), `Mirror Ray Pool` (88,092), `Salt Pans Parts` (12,008) | `Salt Pans Parts` (20), `Salt Pans Land` (12), `Mirror Ray Pool` (5) |
| **Highmarch** | Linear `34-80m` / `83-129m` | CameraHaze, GorgeMist, Particles×2, CavePassage* | `Highmarch Land` (989,088), `Highmarch Goods` (24,232), `Highmarch Parts` (14,118) | `Highmarch Parts` (24), `Highmarch Land` (15), `Highmarch Goods` (9) |
| **BuriedPass** | Linear `32-78m` / `58-104m` | CameraHaze, GorgeMist, Particles×2 | `Buried Pass Land` (678,086), `Clockhorn Court` (85,715), `Gale Road` (10,710) | `Clockhorn Court` (11), `Gale Road` (10), `Buried Pass Land` (9) |
| **Ashforge** | Linear `32-78m` / `74-120m` | CameraHaze, GorgeMist, Particles×1 | `Ashforge Land` (1,230,466), `Kiln Court` (87,462), `Works` (27,372) | `Ashforge Land` (103), `Works` (37), `Kiln Court` (5) |
| **Fenlight** | Linear `32-78m` / `30-76m` | CameraHaze, Dusk, SmallLight×1, Particles×1, MirrorView* | `Fenlight Land` (1,280,431), `Drowned Court` (44,426), `Town` (28,788) | `Fenlight Land` (126), `Town` (46), `Drowned Court` (3) |
| **Greenwood** | Linear `40-98m` / `57-115m` | CameraHaze | `Land` (1,900,744), `Far Cedars` (1,328,176), `Cedars` (697,254) | `Far Cedars` (280), `Cedars` (84), `Hall Road` (32) |

> *`*` = runtime-only shader/camera effect (`MirrorView` planar water reflection texture and `CavePassage` indoor/gloom toggle) is not active in EditMode static captures.*

## Screenshots (16 URP Gameplay-Camera Captures)

### 01. Awakening
- **Spawn:** `PlayerJoinManager._spawnPoint (Player Spawn)` at `(-3.0, 0.1, -2.0)`
- **Landmark:** `MillHareArena._centre` at `(13.0, 0.0, 208.0)`

![Awakening Spawn](01_awakening_spawn.png)
![Awakening Landmark](01_awakening_landmark.png)

### 02. WarFront
- **Spawn:** `PlayerJoinManager._spawnPoint (Player Spawn)` at `(13.0, 0.1, 225.0)`
- **Landmark:** `Checkpoint (Terrace Checkpoint, order 7)` at `(24.5, 5.5, 418.0)`

![WarFront Spawn](02_warfront_spawn.png)
![WarFront Landmark](02_warfront_landmark.png)

### 03. SaltPans
- **Spawn:** `PlayerJoinManager._spawnPoint (Player Spawn)` at `(-0.4, 6.1, 0.0)`
- **Landmark:** `BossGround._ray (RayPool)` at `(6.0, 0.0, 107.0)`

![SaltPans Spawn](03_saltpans_spawn.png)
![SaltPans Landmark](03_saltpans_landmark.png)

### 04. Highmarch
- **Spawn:** `PlayerJoinManager._spawnPoint (Player Spawn)` at `(-0.6, 0.1, 0.4)`
- **Landmark:** `Checkpoint (Gate Checkpoint, order 6)` at `(32.0, 25.5, 123.0)`

![Highmarch Spawn](04_highmarch_spawn.png)
![Highmarch Landmark](04_highmarch_landmark.png)

### 05. BuriedPass
- **Spawn:** `PlayerJoinManager._spawnPoint (Player Spawn)` at `(-4.2, 0.1, 2.0)`
- **Landmark:** `BossGround._ram (RamArena)` at `(30.0, 13.5, 138.0)`

![BuriedPass Spawn](05_buriedpass_spawn.png)
![BuriedPass Landmark](05_buriedpass_landmark.png)

### 06. Ashforge
- **Spawn:** `PlayerJoinManager._spawnPoint (Player Spawn)` at `(-1.0, 0.1, 0.0)`
- **Landmark:** `BossGround._pangolin (KilnArena)` at `(-40.0, 22.0, 114.0)`

![Ashforge Spawn](06_ashforge_spawn.png)
![Ashforge Landmark](06_ashforge_landmark.png)

### 07. Fenlight
- **Spawn:** `PlayerJoinManager._spawnPoint (Player Spawn)` at `(0.0, 1.1, 0.0)`
- **Landmark:** `BossGround._heron (HeronArena)` at `(2.0, 0.0, 168.0)`

![Fenlight Spawn](07_fenlight_spawn.png)
![Fenlight Landmark](07_fenlight_landmark.png)

### 08. Greenwood
- **Spawn:** `PlayerJoinManager._spawnPoint (Player Spawn)` at `(-16.0, 6.4, -21.0)`
- **Landmark:** `BossGround._stag (StagArena)` at `(13.0, 15.0, 194.0)`

![Greenwood Spawn](08_greenwood_spawn.png)
![Greenwood Landmark](08_greenwood_landmark.png)


---

## Visual Defect & Next-Wave Polish Hitlist (Compared Against Greenwood's Bar)

Greenwood sets the campaign's environmental craft bar (fern-lined edges, layered foliage silhouettes, dappled canopy shadows, warm streetlamps, rich boss arena framing). Below are concrete, pixel-verified defects and Wave 5 opportunities ordered by severity.

### P0 — Critical Visual / Geometry Defects
1. **BuriedPass (`05_buriedpass_spawn.png`):**
   - **Floating gate tower/arch pier** on the left side terminates sharply in mid-air above the snow slope with zero foundation skirt extending into the terrain.
   - **Checkerboard shadow/triangle z-fighting** across the left snowfield directly beneath the floating pier (coplanar/degenerate faces or shadow-bias self-intersection).
   - Purple banner pennant clips straight through the stone parapet/lantern; twin lanterns overlap behind the flagpole.
2. **Awakening (`01_awakening_spawn.png`):**
   - **Overlapping `Mill Hare Echo` (solid magenta-violet giant rabbit silhouette) + `Remembered Guard` (pure opaque black cutout)** sit dead-center on the plaza seal at `(0, 0, 0)`. Verify PlayMode frame-0 reveal/hiding and material shader (`AW_Memory` / `AwakeningGuide` vs unlit black fallback).
   - Right-side market stall's dark purple roof planks show **missing/black cutout patches** overlapping the translucent memory house behind them.
3. **Ashforge (`06_ashforge_spawn.png`):**
   - Bright glowing orange **molten cylinder (`AF_molten`) sits bare in the middle of the spawn terrace** with no iron cauldron, rim, tripod, or pedestal base — reads as an unseated placeholder prop.
   - Tall white/cream wall banners have a **single vertical blue/grey sliver artifact** in the center (looks like a broken UV or missing emblem texture).

### P1 — Seams, Floating Props & Asset-Bar Gaps
4. **Highmarch (`04_highmarch_landmark.png`):**
   - Left and right vertical **yellow zigzag rods float visibly off the masonry wall** at both frame edges, ending abruptly above the snow with no brackets or sockets.
   - Red gate banners lack mounting rods tying them flush to the stonework; right arch jamb has a single grey block protruding over the red door.
5. **WarFront (`02_warfront_spawn.png`, `02_warfront_landmark.png`):**
   - Left green slope has **harsh brown flat-triangle cuts** and a jagged shadow pit directly under the left rock/stakes.
   - Road paving breaks off into isolated random grey flagstones sitting in bare mud with no border curb or transition scatter.
   - `Terrace Checkpoint` foreground cliff wall drops into flat-shaded beige triangles with rim stones sitting slightly proud of the lip.
6. **SaltPans (`03_saltpans_spawn.png`, `03_saltpans_landmark.png`):**
   - **Hard horizontal seam** across the bottom foreground edge where the flat pale salt apron cuts abruptly into blue water with no rock skirt or foam transition.
   - Top-left ship boarding plank ends sharply over white salt rock mounds; top-right ropeway crate hovers sharply against water (verify cable anchoring in PlayMode); right curved stairs show **tiny blue curb triangle slivers** poking through treads.
   - Far-right pillars behind `RayPool` read as flat untextured cream boxes; white water decals clip slightly at the pool edges. *(Note: live `MirrorView` reflections are off in EditMode and should be re-checked in PlayMode.)*
7. **Greenwood (`08_greenwood_spawn.png`, `08_greenwood_landmark.png`):**
   - Foreground **fallen log/root crossing the spawn path** has blotchy green/brown camo paint and **flat cut cylindrical ends** visible in the bushes — feels pasted onto an otherwise cohesive fern-lined road.
   - Top-right hut near `StagArena` shows a **bright pink/purple concentric ripple pad** that visually clashes with the earthy cedar/moss palette (confirm intent vs placeholder FX).
   - Far-left/right cliff drop edges behind `StagArena` leak small pale snow/mist slivers under the outer fence line.
8. **Fenlight (`07_fenlight_spawn.png`, `07_fenlight_landmark.png`):**
   - Foreground wooden dock crates are **plain flat-shaded untextured cubes** with zero lids/straps (below Highmarch/Ashforge prop bar); left boat canopy is flat mustard-ochre.
   - Uniform white wavy foam ribbons slice straight across the **Lantern Heron's legs/feet** and the golden arena inlay rings in `HeronArena`.
   - Linear fog (`32–78m`) washes out the distant upper dock piers noticeably fast on the dusk indigo palette. *(Note: `MirrorView` reflections are inactive in EditMode.)*
9. **Awakening (`01_awakening_spawn.png`, `01_awakening_landmark.png`):**
   - Front plaza edge reveals a **tall flat grey slab apron** meeting bright green meadow at a jagged low-poly seam; pear tree root fins barely seat into the stone curb; foreground meadow lacks Greenwood's edge ferns/wildflowers.
   - `MillHareArena` translucent exit wall reads like a flat pale-lavender rectangle.

### P2 — Performance & Draw-Call Optimization Targets (Wave 5)
| Priority | Stage | Metric / Hotspot | Recommended Wave 5 Action |
|---|---|---|---|
| **#1 Poly Outlier** | **Greenwood** | **4,220,651 tris** (2.2× Awakening, 5.4× BuriedPass); `Far Cedars` = **1.33M tris / 280 renderers**, `Cedars` = **697k tris / 84 renderers**, `Land` = **1.90M tris**. **310 shadow casters.** | Add LODs / decimate `Far Cedars` (50–70% cut), disable shadows on distant backdrop trees, consider GPU instancing or mesh batching. |
| **#2 Draw-Call & Collider Outlier** | **Awakening** | **681 enabled renderers** (highest), **461 shadow casters** (highest), **404 colliders** (2.8× WarFront, 4.2× Greenwood), **60 mats**. Hotspots: `Duel Street` (181), `Fractured Bridge` (132), `Forgotten Village` (107). | Merge static street/bridge sub-meshes by palette material, turn off shadows on small trims/foliage, audit duplicate/legacy hidden-ground colliders. |
| **#3 Material Count Outlier** | **WarFront** | **70 unique materials** (highest across all 8 stages!) for only 223 renderers. | Deduplicate shared palette materials across `WarFront`, `Saltcoast Market`, and `Saltcoast Upper` to unlock SRP Batcher gains. |
| **#4 Heavy Land Meshes** | **Fenlight / Ashforge** | `Fenlight Land` = **1.28M tris** (126 renderers); `Ashforge Land` = **1.23M tris** (103 renderers). | Decimate far cliff/backdrop geometry outside playable path and keep shadow casting off on far sea/cliff shells. |
| **Baseline Reference** | **BuriedPass / SaltPans / Highmarch** | **30–50 renderers**, **9–14 mats**, **775k–1.03M tris**. | Strong batching discipline — reuse this static module/material consolidation model when cleaning Awakening, WarFront, and Greenwood. |
