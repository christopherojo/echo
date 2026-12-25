# Wave 6 Track 3 — Awakening & Ashforge Performance Optimization Report

- **Branch:** `gemini/w6-perf-awakening-ashforge`
- **Unity:** `6000.3.10f1` (URP `PC_RPAsset`, `m_UseSRPBatcher: 1`, `m_ShadowDistance: 50`)
- **Disjoint Scope:** Only `Awakening` and `Ashforge` builders/scenes/environment materials, `ScenePerfOptimizer.cs`, `PerformanceBudgetTests.cs`, and this report + verification PNGs. `Greenwood`, `Fenlight`, `WarFront`, and Claude's reserved files (`LostValley*`, `OldCapital*`, `LevelsPanel.cs`, `StageTravel*.cs`, `StageSummaryPanel.cs`, `StageExit.cs`, `Runtime/Bosses/*`) were left untouched.

## Before / After Metrics

Measured directly with `Echo.Editor.ScenePerfOptimizer.MeasureScene` (baseline via `AuditWave6Targets`, post-optimization during each builder's clean batchmode rebuild).

| Stage | Metric | Before | After | Delta |
|---|---|---:|---:|---:|
| **Awakening** | Enabled Renderers (Mesh / Skin) | 684 (671 / 13) | 684 (671 / 13) | `0` |
| **Awakening** | Total Triangles | 1,679,940 | 1,679,940 | `0` |
| **Awakening** | **Shadow Casters** | **464** | **307** | **`-157` (`-33.8%`)** |
| **Awakening** | **Shadow-Pass Triangles** | **1,310,830** | **1,066,683** | **`-244,147` (`-18.6%`)** |
| **Awakening** | **Unique Materials** | **59** | **58** | **`-1` (`0` dup groups)** |
| **Awakening** | **GPU-Instanced Materials** | **1** | **44** | **`+43`** |
| **Awakening** | **Static-Batched Renderers** | **8** | **29** | **`+21`** |
| **Ashforge** | Enabled Renderers (Mesh / Skin) | 144 (143 / 1) | 144 (143 / 1) | `0` |
| **Ashforge** | Total Triangles | 1,350,764 | 1,350,764 | `0` |
| **Ashforge** | **Shadow Casters** | **114** | **58** | **`-56` (`-49.1%`)** |
| **Ashforge** | **Shadow-Pass Triangles** | **1,183,575** | **906,459** | **`-277,116` (`-23.4%`)** |
| **Ashforge** | **Unique Materials** | **13** | **12** | **`-1` (`0` dup groups)** |
| **Ashforge** | **GPU-Instanced Materials** | **1** | **10** | **`+9`** |
| **Ashforge** | Static-Batched Renderers | 104 | 104 | `0` |

### Combined Savings (Awakening + Ashforge)
- **Shadow Casters:** `578 → 365` (**`-213` casters, `-36.9%`**)
- **Shadow-Pass Triangles:** `2,494,405 → 1,973,142` (**`-521,263` triangles, `-20.9%`**)
- **Unique Materials (sum across 2 scenes):** `72 → 70` (**`0` remaining identical duplicate groups**)
- **GPU-Instanced Materials (sum across 2 scenes):** `2 → 54` (**`+52`**)
- **Static-Batched Renderers (sum across 2 scenes):** `112 → 133` (**`+21`**)

## Optimization Details

1. **`ScenePerfOptimizer.cs` Extensions (no breaking changes to existing methods)**
   - Extended `CollectDynamicRoots` and `IsDynamicHost` to protect Awakening & Ashforge dynamic/moving/animated hierarchies from static batching: `TangleDrift`, `MemoryEchoActor`, `LoopingActor`, `AwakeningGuide`, `GoldenHare`, `KilnPangolin`, `MillHareArena` (`_southGate`, `_northGate`, `_shard`, `_wheelGhost`, `_wheel`), `SlagField` (`_wheels`, `_crusts`), `CastingYard` (`_arm`, `_ladle`, `_metal`, `_stream`, `_moulds`), `CastGear` (`_model`, `_bars`), `PressWalk` (`_presses`), `Hoist` (`_sled`, `_gateBelow`, `_gateAbove`, `_railsBelow`, `_railsAbove`), and `HandWheel` (`_wheel`).
   - Added `AuditWave6Targets()` and `CaptureWave6VerificationShots()` mirroring `CampaignVisualAudit` spawn + landmark framing.

2. **Awakening (`AwakeningSceneBuilder.cs` + `Awakening.unity`)**
   - Disabled shadow casting (`ShadowCastingMode.Off`) on 157 tiny foliage/chasm/ground-shell renderers: `FB_Daisies` (67), `FV_Roses` (13), `AX_NetworkFlower` (11), `MC_Plants` (1), `FB_ValleyHouse` (23), `AX_Undercroft` (12), `AX_Aqueduct` (13), `AX_Splinters` (16), and `AW_SculptedGround` (1), plus guards for `AW_Petals`, `AW_ApronPlants`, `AW_SculptedPlants`, and `AW_SculptedWater`.
   - Preserved hero plaza pear tree/canopy, wall, ruined stall, boulder (`AW_SculptedProps`/`AW_ApronProps`), Mill Court blossom/wheel, Golden Hare, and Mill Hare shadows.
   - Deduplicated `SP_painted.mat == WF_painted.mat` (`7` material slots reassigned → `58` unique materials, `0` duplicates).
   - Enabled GPU instancing on Awakening-owned environment folders (`Awakening/`, `AwakeningLand/`, `FracturedBridge/`, `MillCourt/` → `44` active instanced materials; `WarFront/` and `TideLock/` material assets untouched).
   - Marked `29` safe non-dynamic static scenery renderers with `BatchingStatic` (leaving `CameraOccluderFade._sceneryRoots` and all `TangleDrift`/memory/arena/boss objects unbatched).

3. **Ashforge (`AshforgeSceneBuilder.cs` + `Ashforge.unity`)**
   - Disabled shadow casting on 56 backdrop/ground renderers (`AF_Cliff` 26, `AF_Land` 30, plus guards for `AF_Plants`, `AF_Far`, `AF_Sky`, `AF_Cloud`, `AF_Glow`, `AF_Light`, `AF_Slag`, `AF_Water`, `AF_BannerCrests`).
   - Preserved all playable `AF_Stone_*` walls/pillars, `Works` mechanisms, and `Kiln Court` boss shadows.
   - Deduplicated `AF_ground.mat == AF_leafy.mat` (`21` material slots reassigned → `12` unique materials, `0` duplicates).
   - Enabled GPU instancing on `AshforgeLand/` (`10` active instanced materials; `Characters/KilnPangolin/` untouched).
   - Verified all `Works` dynamic mechanisms remain free of `BatchingStatic` while `Ashforge Land` stays static-batched (`104`).

> **Cleanup Note:** Reverted unrelated serializer churn on `Characters/KilnPangolin/Materials/KP_painted.mat`, unused `AshforgeLand/AF_leafy.mat`, and `AshforgeLand/AF_spark.mat`, and preserved `_SrcBlend: 5` on `Awakening/Materials/AW_water.mat` (keeping only `m_EnableInstancingVariants: 1`).

## Visual Verification (URP `1280x720`, FOV `40`, Gameplay Offset `(0, 11, -18)`)

Every capture was inspected at high resolution against `docs/playtests/p0-fixes/{01_awakening,06_ashforge}_{spawn,landmark}.png` with zero visual regression:

- `01_awakening_spawn.png` — Pear tree & blossom dappled shadows, ruined stall, cart, seal, boulders, apron flora, memory house, and Golden Hare shadows match baseline.
- `01_awakening_landmark.png` — Mill Hare shadow, waterwheel & afterimage, outer blossom shadows, stone wall, and waterfalls match baseline.
- `06_ashforge_spawn.png` — Stone rampart walls, crates, barrels, torch braziers, banner crests, quay valve, and canyon shadows match baseline.
- `06_ashforge_landmark.png` — Kiln Pangolin shadow, inlaid dial floor, gears, stone pillars, torches, and north rim canyon shadows match baseline.

![Awakening Spawn](01_awakening_spawn.png)
![Awakening Landmark](01_awakening_landmark.png)
![Ashforge Spawn](06_ashforge_spawn.png)
![Ashforge Landmark](06_ashforge_landmark.png)

## Automated Tests

- **Command:** `Unity.exe -batchmode -nographics -runTests -testPlatform EditMode -assemblyNames Echo.Tests.EditMode`
- **Result:** **`809 / 809 Passed`** (`0 failed`, `0 skipped`, `0 inconclusive`).
- Added to `PerformanceBudgetTests`:
  - `Awakening_MeetsShadowInstancingAndMaterialBudgets`
  - `Ashforge_MeetsShadowInstancingAndMaterialBudgets`
