# Wave 5 Track 3 — Performance, Draw-Call & Shadow-Caster Optimization Report

- **Branch:** `gemini/perf-greenwood-awakening-warfront`
- **Unity:** `6000.3.10f1` (URP `PC_RPAsset`, `m_UseSRPBatcher: 1`, `m_ShadowDistance: 50`)
- **Tooling Added:**
  - `Assets/Echo/Scripts/Editor/ScenePerfOptimizer.cs` — reusable static helper callable from any campaign scene builder (`DisableBackdropShadows`, `DeduplicateIdenticalMaterials`, `EnableGpuInstancing`, `CollectDynamicRoots`, `MarkStaticBatchingSafe`, `MeasureScene`, `CaptureVerificationShots`).
  - `Assets/Echo/Tests/EditMode/PerformanceBudgetTests.cs` — unit tests for the optimizer helpers plus automated shadow-caster, shadow-pass triangle, material-count, deduplication, and GPU-instancing budget guards.
- **Disjoint Scope:** Only `Greenwood`, `WarFront`, and `Fenlight` builders/scenes/environment materials were modified. `Awakening`, `BuriedPass`, `Ashforge`, `TideLock`, `SceneFadeIn.cs`, `PlayerController.cs`, `Enemy.cs`, and shared shaders were left untouched.

## Before / After Metrics

Baseline measured directly via `Echo.Editor.ScenePerfOptimizer.AuditTargets` on the unmodified scenes (`perf_before`), and post-optimization metrics measured at save time during each scene builder's clean batchmode rebuild.

| Stage | Metric | Before | After | Delta |
|---|---|---:|---:|---:|
| **Greenwood** | Enabled Renderers (Mesh / Skin) | 470 (466 / 4) | 470 (466 / 4) | `0` |
| **Greenwood** | Total Triangles | 4,220,651 | 4,220,651 | `0` |
| **Greenwood** | **Shadow Casters** | **310** | **157** | **`-153` (`-49.4%`)** |
| **Greenwood** | **Shadow-Pass Triangles** | **2,791,647** | **1,939,576** | **`-852,071` (`-30.5%`)** |
| **Greenwood** | **Unique Materials** | **42** | **40** | **`-2` (`0` dup groups)** |
| **Greenwood** | **GPU-Instanced Materials** | **0** | **18** | **`+18`** |
| **Greenwood** | Static-Batched Renderers | 417 | 419 | `+2` |
| **WarFront** | Enabled Renderers (Mesh / Skin) | 223 (214 / 9) | 223 (214 / 9) | `0` |
| **WarFront** | Total Triangles | 1,068,690 | 1,068,690 | `0` |
| **WarFront** | **Shadow Casters** | **175** | **172** | **`-3` (`-1.7%`)** |
| **WarFront** | **Shadow-Pass Triangles** | **811,493** | **557,650** | **`-253,843` (`-31.3%`)** |
| **WarFront** | **Unique Materials** | **70** | **46** | **`-24` (`-34.3%`, `0` dup groups)** |
| **WarFront** | **GPU-Instanced Materials** | **0** | **30** | **`+30`** |
| **WarFront** | Static-Batched Renderers | 98 | 105 | `+7` |
| **Fenlight** | Enabled Renderers (Mesh / Skin) | 175 (174 / 1) | 175 (174 / 1) | `0` |
| **Fenlight** | Total Triangles | 1,353,645 | 1,353,645 | `0` |
| **Fenlight** | **Shadow Casters** | **113** | **89** | **`-24` (`-21.2%`)** |
| **Fenlight** | **Shadow-Pass Triangles** | **1,006,383** | **943,849** | **`-62,534` (`-6.2%`)** |
| **Fenlight** | **Unique Materials** | **15** | **14** | **`-1` (`0` dup groups)** |
| **Fenlight** | **GPU-Instanced Materials** | **0** | **12** | **`+12`** |
| **Fenlight** | Static-Batched Renderers | 126 | 127 | `+1` |

### Combined Savings (Greenwood + WarFront + Fenlight)
- **Shadow Casters:** `598 → 418` (**`-180` casters, `-30.1%`**)
- **Shadow-Pass Triangles:** `4,609,523 → 3,441,075` (**`-1,168,448` triangles, `-25.3%`**)
- **Unique Materials (sum across 3 scenes):** `127 → 100` (**`-27` duplicate material references, `-21.3%`; `0` remaining identical groups**)
- **GPU-Instanced Materials (sum across 3 scenes):** `0 → 60` (**`+60`**)

## Optimization Details by Stage

1. **Greenwood (`GreenwoodSceneBuilder.cs` + `Greenwood.unity`)**
   - Disabled shadow casting on `Far Cedars` (`148` shadow-casting `GD_Trunk` meshes = `100,048` shadow tris; `GD_Crown` was already `Off`) and `GD_Plants` / `GU_Plants` (`5` dense foliage meshes = `752,023` shadow tris).
   - Preserved `GD_Dapple` and `GU_Dapple` as `ShadowCastingMode.ShadowsOnly` (verified both visually and by EditMode test).
   - Deduplicated `GW_bronze`/`TL_bronze` and `GW_brass`/`TL_brass` (`26` material slots reassigned → `40` unique materials).
   - Enabled `enableInstancing = true` on `18` shared Greenwood environment materials (`GD_leafy`, `GD_painted`, `GD_ground`, `GW_bark`, etc.).

2. **WarFront (`WarFrontSceneBuilder.cs` + `WarFront.unity`)**
   - Disabled shadow casting on backdrop shells (`WF_SculptedPlants`, `WF_SculptedWater`, `WF_Plants`, `WF_Straw`, `WF_Sea`, `SM_Plants`, `SM_GatePlants`, `SM_Water`, `SM_Town`, `SL_Plants`, `SL_Sea`, `SL_Cliff`, `SL_Town`) — cutting `SL_Cliff` (`124,101` tris), `SL_Town` (`108,272` tris), and `SM_Town` (`21,470` tris) out of the shadow pass (`-253,843` shadow tris).
   - Deduplicated **16 identical material groups** (`180` material slots reassigned → `70 → 46` unique materials, `-34.3%`):
     - `WF_painted == SM_painted == SP_painted == SL_painted`
     - `WF_leafy == SM_leafy == SL_ground == SL_leafy`
     - `12` duplicate `TideLock/TL_* == Saltcoast/TL_*` pairs (plus matching `Characters/Saltcoast/SC_*` duplicates)
     - `SD_painted == RD_painted`
   - Enabled `enableInstancing = true` on `30` unique environment materials referenced in the scene (`32` newly enabled before inactive/approach filtering).
   - Marked `24` additional non-dynamic, non-faded static scenery objects (`+7` enabled static-batched renderers) with `StaticEditorFlags.BatchingStatic`.

3. **Fenlight (`FenlightSceneBuilder.cs` + `Fenlight.unity`)**
   - Disabled shadow casting on `FL_Far`, `FL_Sky`, `FL_Cloud`, `FL_Glow`, `FL_Water`, `FL_Pool`, `FL_Falls`, `FL_Afloat`, `FL_Cliff`, and `FL_Plants` (`24` shadow casters, `-62,534` shadow tris) while keeping dock/stone/crate shadows (`FL_Stone`, `FL_Land`, `Town`) intact.
   - Deduplicated `FL_leafy == FL_ground` (`32` material slots reassigned → `14` unique materials).
   - Enabled `enableInstancing = true` on `12` shared Fenlight environment materials (`FL_firefly.mat` reverted to avoid unrelated `_Color` copy diff).

> **Shader Batching Note:** `Echo/Toon` (`Assets/Echo/Shaders/EchoToon.shader`) uses `CBUFFER_START(UnityPerMaterial)` and is already SRP-Batcher compatible under `PC_RPAsset` (`m_UseSRPBatcher: 1`). Shared shaders were not edited in this track to keep Wave 5 disjoint across all 8 stages. `material.enableInstancing = true` is now set on all 60 active environment materials so instancing variants are ready if `#pragma multi_compile_instancing` is later added for non-SRP-batched or `MaterialPropertyBlock`-heavy passes.

> **Cleanup Note:** Unrelated re-serialized assets produced by FBX/animator re-imports during rebuild (`Assets/Echo/Art/Characters/**`, `HighmarchLand/HM_flake.mat`, and `FenlightLand/FL_firefly.mat`) were reverted cleanly. Only the 3 target builders, 3 rebuilt scenes, canonical environment `.mat` files, `ScenePerfOptimizer.cs`, `PerformanceBudgetTests.cs`, and this report + verification PNGs are kept.

## Visual Verification (URP `1280x720`, FOV `40`, Gameplay Offset `(0, 11, -18)`)

Compared pixel-by-pixel against `docs/playtests/campaign-tour/{08_greenwood,02_warfront,07_fenlight}_spawn.png`:

- **Greenwood:** Canopy dapples (`GD_Dapple`), fern/wildflower shading, cedar trunk/ivy shadows, warm streetlamps, and bridge/waterwheel vista are preserved with zero visual regression.
- **WarFront:** Flagstone path, banners, stakes, grass tufts, shadows, and coastal haze are preserved with zero visual regression.
- **Fenlight:** Dusk indigo atmosphere, glowing lanterns, willow/crate/pier shadows, boats, and water ripples are preserved with zero visual regression.

![Greenwood After](greenwood_after.png)
![WarFront After](warfront_after.png)
![Fenlight After](fenlight_after.png)

## Automated Tests

- **Command:** `Unity.exe -batchmode -nographics -runTests -testPlatform EditMode -assemblyNames Echo.Tests.EditMode`
- **Result:** **`797 / 797 Passed`** (`0 failed`, `0 skipped`, `0 inconclusive`).
- Includes `PerformanceBudgetTests`:
  - `DisableBackdropShadows_TurnsOffMatchingAncestors_AndPreservesShadowsOnly`
  - `DeduplicateIdenticalMaterials_MergesDuplicates_PreservesDistinctAndPropertyBlocks`
  - `MarkStaticBatchingSafe_FlagsStaticScenery_AndSkipsDynamicRootsAndComponents`
  - `Greenwood_MeetsShadowInstancingAndMaterialBudgets`
  - `WarFront_MeetsShadowInstancingAndMaterialBudgets`
  - `Fenlight_MeetsShadowInstancingAndMaterialBudgets`
