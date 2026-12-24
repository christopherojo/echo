# Campaign Visual & Performance Audit (All 8 Stages)

> **Wave 5 & Wave 6 Resolution Status (`gemini/integrated-wave6` @ `8955218` — 2026-12-24):**
> - **All P0 & P1 visual defects below are FIXED and URP-verified across all 8 campaign stages:** see [`../p0-fixes/`](../p0-fixes/) (BuriedPass, Ashforge, Awakening), [`../p1-fixes/`](../p1-fixes/) (SaltPans, Highmarch), and [`../w6-visual/`](../w6-visual/) (Greenwood, Fenlight, WarFront).
> - **5-stage performance optimization complete (`ScenePerfOptimizer` + `PerformanceBudgetTests`):** cut **`-1,689,711` shadow-pass triangles** and **`-393` shadow casters** across `Greenwood`, `WarFront`, `Fenlight`, `Awakening`, and `Ashforge`, enabled GPU instancing on **112+ environment materials** (`0` duplicate material groups across all 5 stages), zero visual regression — see [`../perf-pass/PERF_REPORT.md`](../perf-pass/PERF_REPORT.md) and [`../w6-perf/PERF_REPORT.md`](../w6-perf/PERF_REPORT.md).
> - **Live 2P PlayMode captures (with characters, HUD, Echo Flasks, Echo Vignettes, boss entrance & VFX):** see [`../gameplay-live/`](../gameplay-live/) (6 PNGs).
> - **Automated verification:** **918/918 green** (`818` EditMode + `94` PlayMode core regression + `6` Expanded 2P Campaign, Live Capture & Boss Edge-Case PlayMode tests), **0 C# compiler warnings, 0 shader warnings**. **Awaiting owner playtest & visual sign-off.**
>
> *The baseline tables and 16 captures below are retained intact from the Wave 4 audit (`fffa3b3`) for before/after traceability.*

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

## Visual Defect & Next-Wave Polish Hitlist (Baseline vs. Wave 5–6 Resolution)

Greenwood sets the campaign's environmental craft bar (fern-lined edges, layered foliage silhouettes, dappled canopy shadows, warm streetlamps, rich boss arena framing). Every P0 and P1 defect logged in the Wave 4 baseline below has been **FIXED & URP-VERIFIED** on `gemini/integrated-wave6` (`8955218`), with after-shots linked per stage.

### P0 — Critical Visual / Geometry Defects (3/3 FIXED & URP-VERIFIED in Wave 5 · [`../p0-fixes/`](../p0-fixes/))
1. **BuriedPass (`05_buriedpass_spawn.png`) — FIXED (`2a7c9d3`, [`../p0-fixes/05_buriedpass_spawn.png`](../p0-fixes/05_buriedpass_spawn.png), [`../p0-fixes/05_buriedpass_landmark.png`](../p0-fixes/05_buriedpass_landmark.png)):**
   - **Floating gate tower/arch pier** on the left side -> **Resolved:** west keep pier grounded cleanly into the snow slope.
   - **Checkerboard shadow/triangle z-fighting** across the left snowfield -> **Resolved:** replaced with a smooth gradient snowfield eliminating checkerboard z-fighting.
   - Purple banner pennant clipping parapet/lantern -> **Resolved:** banner cleared cleanly from stonework and lanterns.
2. **Awakening (`01_awakening_spawn.png`) — FIXED (`2a7c9d3`, [`../p0-fixes/01_awakening_spawn.png`](../p0-fixes/01_awakening_spawn.png), [`../p0-fixes/01_awakening_landmark.png`](../p0-fixes/01_awakening_landmark.png)):**
   - **Overlapping `Mill Hare Echo` + `Remembered Guard` at `(0, 0, 0)`** -> **Resolved:** EditMode origin placeholders cleaned from the plaza seal.
   - Right-side market stall dark roof plank cutout patches -> **Resolved:** fixed market stall dark roof patches.
3. **Ashforge (`06_ashforge_spawn.png`) — FIXED (`2a7c9d3`, [`../p0-fixes/06_ashforge_spawn.png`](../p0-fixes/06_ashforge_spawn.png), [`../p0-fixes/06_ashforge_landmark.png`](../p0-fixes/06_ashforge_landmark.png)):**
   - Bare glowing orange **molten cylinder (`AF_molten`) on the spawn terrace** -> **Resolved:** removed stray origin molten cylinder.
   - Wall banners vertical sliver artifact -> **Resolved:** added 3D violet tree crests on all 13 Ashforge banners.

### P1 — Seams, Floating Props & Asset-Bar Gaps (6/6 FIXED & URP-VERIFIED in Waves 5–6)
4. **Highmarch (`04_highmarch_landmark.png`) — FIXED in Wave 5 (`657837f`, [`../p1-fixes/04_highmarch_landmark_after.png`](../p1-fixes/04_highmarch_landmark_after.png)):**
   - Floating yellow zigzag rods, unmounted red gate banners, and protruding arch jamb -> **Resolved:** added forged iron wall brackets & floor sockets for yellow conduits, banner spear-finial bars, and seated the arch jamb flush.
5. **WarFront (`02_warfront_spawn.png`, `02_warfront_landmark.png`) — FIXED in Wave 6 (`33ae007`, [`../w6-visual/02_warfront_spawn.png`](../w6-visual/02_warfront_spawn.png), [`../w6-visual/02_warfront_landmark.png`](../w6-visual/02_warfront_landmark.png)):**
   - Harsh brown flat-triangle slope cuts and isolated random flagstones -> **Resolved:** smooth meadow slopes eliminating brown flat-triangle cuts and a cohesive flagstone curb spine dressed with daisies.
6. **SaltPans (`03_saltpans_spawn.png`, `03_saltpans_landmark.png`) — FIXED in Wave 5 (`657837f`, [`../p1-fixes/03_saltpans_spawn_after.png`](../p1-fixes/03_saltpans_spawn_after.png), [`../p1-fixes/03_saltpans_landmark_after.png`](../p1-fixes/03_saltpans_landmark_after.png)):**
   - Hard horizontal foreground salt-apron seam and blue curb slivers poking through curved stairs -> **Resolved:** sculpted foreground limestone/salt boulders and cleaned the curved stairs.
7. **Greenwood (`08_greenwood_spawn.png`, `08_greenwood_landmark.png`) — FIXED in Wave 6 (`33ae007`, [`../w6-visual/08_greenwood_spawn.png`](../w6-visual/08_greenwood_spawn.png), [`../w6-visual/08_greenwood_landmark.png`](../w6-visual/08_greenwood_landmark.png)):**
   - Blotchy camo fallen log with flat cut ends and clashing neon-pink ripple pad near `StagArena` -> **Resolved:** replaced camo log with a weathered cedar fallen trunk with buried mossy roots, and replaced the neon pink pad with warm golden-amber heartwood rings.
8. **Fenlight (`07_fenlight_spawn.png`, `07_fenlight_landmark.png`) — FIXED in Wave 6 (`33ae007`, [`../w6-visual/07_fenlight_spawn.png`](../w6-visual/07_fenlight_spawn.png), [`../w6-visual/07_fenlight_landmark.png`](../w6-visual/07_fenlight_landmark.png)):**
   - Untextured dock crates, flat boat canopy, tight dusk fog (`32–78m`), and foam ribbons slicing across the Heron's feet -> **Resolved:** planked iron-strapped dock crates, timber-ribbed canvas boat canopies, extended dusk fog (`42–108m`), and calm `HeronArena` water with no clipped foam over feet.
9. **Awakening (`01_awakening_spawn.png`, `01_awakening_landmark.png`) — FIXED in Wave 5 (`2a7c9d3`, [`../p0-fixes/01_awakening_spawn.png`](../p0-fixes/01_awakening_spawn.png), [`../p0-fixes/01_awakening_landmark.png`](../p0-fixes/01_awakening_landmark.png)):**
   - Exposed flat grey plaza apron slab and flat lavender Mill Gate exit wall -> **Resolved:** clad front plaza apron in mossy boulders & ferns, and framed Mill Gate Ahead with a gold keystone.

### P2 — Performance & Draw-Call Optimization Results (Waves 5–6 · `ScenePerfOptimizer` + `PerformanceBudgetTests`)

Combined verified savings across all 5 targeted campaign stages (**`-1,689,711` shadow-pass triangles**, **`-393` shadow casters**, **112+ newly GPU-instanced environment materials / 114 active**, **`0` duplicate material groups** across all 5 stages, **zero visual regression**):

| Stage | Wave & Report | Shadow Casters (Before → After) | Shadow-Pass Triangles (Before → After) | Unique Materials (0 Dup Groups) | GPU-Instanced Mats |
|---|---|---:|---:|---:|---:|
| **Greenwood** | Wave 5 ([`../perf-pass/PERF_REPORT.md`](../perf-pass/PERF_REPORT.md)) | `310 → 157` (**`-153`**, `-49.4%`) | `2,791,647 → 1,939,576` (**`-852,071`**, `-30.5%`) | `42 → 40` (`-2`) | `0 → 18` |
| **WarFront** | Wave 5 ([`../perf-pass/PERF_REPORT.md`](../perf-pass/PERF_REPORT.md)) | `175 → 172` (**`-3`**, `-1.7%`) | `811,493 → 557,650` (**`-253,843`**, `-31.3%`) | `70 → 46` (`-24`, `-34.3%`) | `0 → 30` |
| **Fenlight** | Wave 5 ([`../perf-pass/PERF_REPORT.md`](../perf-pass/PERF_REPORT.md)) | `113 → 89` (**`-24`**, `-21.2%`) | `1,006,383 → 943,849` (**`-62,534`**, `-6.2%`) | `15 → 14` (`-1`) | `0 → 12` |
| **Awakening** | Wave 6 ([`../w6-perf/PERF_REPORT.md`](../w6-perf/PERF_REPORT.md)) | `464 → 307` (**`-157`**, `-33.8%`) | `1,310,830 → 1,066,683` (**`-244,147`**, `-18.6%`) | `59 → 58` (`-1`) | `1 → 44` (`+43`) |
| **Ashforge** | Wave 6 ([`../w6-perf/PERF_REPORT.md`](../w6-perf/PERF_REPORT.md)) | `114 → 58` (**`-56`**, `-49.1%`) | `1,183,575 → 906,459` (**`-277,116`**, `-23.4%`) | `13 → 12` (`-1`) | `1 → 10` (`+9`) |
| **5-Stage Total** | **Waves 5 + 6** | **`1,176 → 783` (`-393`)** | **`7,103,928 → 5,414,217` (`-1,689,711`)** | **`0` dup groups** | **`2 → 114` (`+112`)** |

*Baseline reference stages (`BuriedPass`, `SaltPans`, `Highmarch`: 30–50 renderers, 9–14 materials) remain well within budget. Automated regression guards live in `Assets/Echo/Tests/EditMode/PerformanceBudgetTests.cs`.*
