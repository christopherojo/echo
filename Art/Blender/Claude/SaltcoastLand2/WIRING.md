# Saltcoast's new land: how the scene takes it in

For the owner's notes N044, N047, N055 (also N057, N059, N064) and rule D51. Nothing here is wired yet and nothing has been run in Unity.
Line numbers are those of 2026-12-25; `SaltcoastUpperBuilder.cs` is still being changed by another helper, so look for the names there, not the lines.

Sources: `land.py` (the shape), `build.py` (the pieces), `views.py` (pictures and checks), `map.py` (a map from above), `views/` (pictures).
Models: `Assets/Echo/Art/Environments/SaltcoastLand2/SC2_*.fbx`, all placed at the origin, in Unity's coordinates.
Shape first: change `land.py`, then run `build.py`, then `views.py -- <folder> check only=...`, then copy `FBX/` to `Assets`.

## 1. What is new, and what kept its place

| Stretch | Where (x, z) | Height | Room |
|---|---|---|---|
| Walk: start | (-12, 92) | 4.1 | way 11-14 m wide, no enemies |
| Walk: brow, the front seen from afar | (-4, 153) | 10.5 | radius 9.5 |
| Walk: old camp | (19.5, 189) | 3 | radius 10.5 |
| Walk: muster ground | (13, 214) | 0 | radius 12.5 |
| Crossing | 4-22 x 226-260 | 0 | 18 m, as before: the ranks' own length |
| Behind the gate | about 4-22.5 x 260-274 | 0 | was 9.5 m wide, now 18 |
| Silent road | about 3.5-19 x 272-290 | 0 | was 10 m wide, now 16 |
| Overlook | -1.5-21.5 x 288-307.2 | 0 | was 16 m wide, now 23 |
| Market, steps, lock | unchanged | 0 / .75 | unchanged |
| Customs yard | 1-23 x 359.4-371.6 | .75 | was 16.8 m wide, now 22 |
| Cliff path, lookout, strand, channels, islet, beach | the same places | as before, lookout 4.4 | way 8.5 m; islet radius 9.4 |
| Headland | about 408-420 at x 45 | 3.05 | was about 6 m wide, now 12 |
| Terrace | (24.5, 415.6) | 5.5 | radius 8.6 |
| Guard-lord's court | 10.5-38.5 x 423.4-441.6 | 6.5 | was 20.4 x 14.2 m, now 28 x 18.2 |
| Way on | (24.5, 441.6) to (33, 487) | 6.5 to 8 | an open cut between cliffs, 45 m, for N064 |

The walk is 168 m: 24 s at a run from the start to the first strip. Nowhere on the ways, steps and channels aside, is the ground steeper than 24 degrees (limit of the player's controller: 45).
One sea at y -1.5 everywhere (today there are four, at -14, -1.5, -2.4 and WarFrontLand's own).

## 2. The land itself: `SaltcoastUpperBuilder`

- `LandSource`/`LandFolder`: to `Art/Blender/Claude/SaltcoastLand2` and `Assets/Echo/Art/Environments/SaltcoastLand2`.
- `Land` list: `SC2_GroundA..C, SC2_RockA..C, SC2_StoneA..C, SC2_PaveA..C, SC2_PlantsA..C, SC2_Camp, SC2_Town, SC2_Sea, SC2_Far, SC2_Rail`.
- `ImportLand`: five materials, named as the slots in the files: `SC2_ground` (painted, no outline: ground, far coast), `SC2_painted` (outlined, as SL_painted),
  `SC2_leafy`, `SC2_sea` (as SL_sea: `_Painted` 1, `_Speed` .35), `SC2_unseen`. No new kinds of material.
- `BuildLand`: `MeshCollider` on `SC2_GroundA..C` and `SC2_Rail` (its renderer off). Keep the root's name "Saltcoast Land": `OnLand` and `Lowest` look for it.
  Shadows off for `SC2_Sea`, `SC2_Far`, `SC2_Pave?`, `SC2_Plants?`. Call it before anything that asks `OnLand` (the army does now, too; see 3).
- `SeaHeight`: -1.5. Boats: (33, 376) and (40, 404.5) instead of (32, 377.5) and (37.5, 404.5). Leave out the third, (26.5, 406.8): the headland's cliff stands there now
  (in the pictures it is at (28.5, 405.4) and still sticks in the rock).
  Skiff (51.3, 399.8): y .1 instead of .75. Quay goods stay where they are.
- Drop both `Open(...)` calls ("Court"). `SC2_Rail` leaves out street, steps, lock, yard, court and court steps: those keep the rails of their builders.

Yard:
- `Yard` = 1-23 x 359.4-371.6; `YardGate`, `MachinePosition` unchanged. In `Lay` the shift 2.85 becomes 5.45; east-edge curbs x 20.6 becomes 23.2.
- Two more `TL_Curb` (yaw -90, z 371.27) at x 3.4 and 20.6, beside those at 8 and 16, and the same at z 359.73, or the new corners stand open to the eye.
- `BuildCollision`: Arcade West 0.25-2.15 and Arcade East 21.85-23.75.
- `BuildQuay`: drop the yard's slab and the court's wings, walls and flags: the land has the quay faces and both floors. Keep or drop the lock's slabs; the land has faces there, too.
- The machine's `RoamHalfExtents` (6.4, 5) can grow to about (8.6, 5): a balance question for whoever owns that fight.

Court (agree with the helper who has it now):
- `SeaCourt` = 10.5-38.5 x 423.4-441.6. `CourtSteps` unchanged. `LordPosition` (24.5, 6.5, 432.5). `LordGround` about 12-37 x 425-439.
- Bells (14.3, 440.2) and (34.7, 440.2): 20.4 m apart instead of 16.4. One player can't reach both, as before, but the pair has further to run: test it.
- Beacons in the corners (11.1 / 37.9, 424.6 / 440.6); balconies and curbs at x 10.3 and 38.7; `CourtDoor` z 441.4, `CourtWay` z 441.8, `BehindDoor` z 443.2.
  In `Lay` that is no longer one scale: better a short list of places than CourtScale and CourtWing.
- The fight's own ranges (dash lengths, wave reach, camera `TideLockCourtView` 31/24) were tuned for the smaller court and need another look.

Way on (N064), one of:
- **Open path (what the land is made for).** Drop `CaveWay.Build(... "Court Way" ...)`; `StageExit` area about 30-36.5 x 466-486; `_onward` (.12, .55).
  They run 25 m between the cliffs, then on by themselves while the picture fades. The rail closes the end at z 487.
- **The dark way that is there now.** `CourtWay` at z 441.8. Its heap of rock would then stand in an open cut 8 m wide. I have not tried how that looks.

Headland: the crabs' water barrier `OnLand(37.4, 415), 5.6` closes 5.6 m, and the way there is now 14 m wide (z 410.0-424.0).
It needs `OnLand(37.4, 417)` and a width of about 14.4, or people walk round it. **This one breaks the fight if it is forgotten.** Its two ends (-7.4, 6.4) grow with it.
The lookout's `CameraOverlook` at (18, 4.2, 395) can stay.

## 3. The front: `WarFrontSceneBuilder`, `WarFrontArmyBuilder`

- `SpawnPosition` (line 39): (-12, 4.15, 92). It feeds the camera's start as well.
- A checkpoint where people arrive today, (13, 0, 222), order 0 (the party's counter starts at -1), so that a fall at the front doesn't cost the whole walk.
- `Floors` (line 48): only the market's `Passage` and `Street`. The other five are the land's now. Their `Outline` goes with them.
- `Ground` (line 60): keep `WF_Arch, WF_Lighthouse, WF_GateWest, WF_GateEast`. Gone from this scene: `WF_Land, WF_Stones, WF_Timber, WF_Terrace, WF_Plants, WF_Straw, WF_Sea`.
- Lines 116-117: drop `SculptedEarlyLandBuilder.PlaceWarFront()` and `HideLegacyWarFrontGround(...)`; line 107 its import.
- `BuildCollision` (line 409): gate and stumps stay (gate solids 3.6-9.05 and 16.95-22.4, to be sure of the corners). The loop that lowers rails keeps only its harbour half;
  the overlook's is the land's (.92 m over the sea, 4.2 m elsewhere). Jars: (20.4, 305.7) and (-.3, 306.3), about 2 x 2 m each, instead of Jars East and Jar West.
- `BuildOceanHazard` (line 580): `_warFrontWaterY` -1.35, the same as the market's. `_splitZ` then does nothing.
- `GorgeMist` (line ~170): goes. The sea is where the mist was.
- `WF_Ship` and `WF_House?` come from WarFront/placement.json, which Awakening's end reads too, so move them in code: ships y -1.5 and x -16, houses x +1.5 and y +.6.
- Vista (10, 0, 297): stays, as it is. A second one on the brow: (-4, 10.5, 154), `Inner` 5, `Outer` 11, `Pitch` 13, `Distance` 25, `Below` .36, `ClearAir` 60, a config of its own.
- `BackdropShadowExclusions`: add `SC2_Plants, SC2_Pave, SC2_Sea, SC2_Far, SC2_Town`. `InstancedFolders`: add `SaltcoastLand2/`.
- `WarFrontArmyBuilder.OnLand` (line 365): look under "Saltcoast Land" instead of `WfRootName` (the pieces' names contain "Ground", so the rest works), and build the land before the army.
  It returns silently y 0 when it finds no land, so a wrong order shows as archers sunk in the bank, not as an error.
  Ranks, archers, guards and the gate fight keep their coordinates. Widening the crossing itself would mean longer ranks (their X 5 and 21).

## 4. The market: `SaltcoastMarketBuilder`

- `Ground`: drop `SM_Water` (the one sea is at the same height).
- `BuildHouseFoundations`: drop; the ground now lies under the houses. It also uses `SL_painted.mat`, which goes with the old land.

## 5. What goes from the scene

`WF_Land, WF_Stones, WF_Timber, WF_Terrace, WF_Plants, WF_Straw, WF_Sea`, all `WF_Sculpted*`, all `SL_*`, `SM_Water`, the cliff foundations, court wings and flags.
**Do not delete the WF files:** Awakening's end places `WF_Approach`, `WF_ApproachPlants` and pieces (`PlaceApproach`), and `ImportField` imports the whole list.
That end shows the old field to the north. The new start looks different, and what lies between them is the travel card.
`FlowingWaterBarrier.cs` line 346 only names SL_Rail in a comment.

## 6. Weight

| | Triangles |
|---|---|
| Ground A, B, C | 43,697 / 15,604 / 38,616 |
| Rock A, B, C | 29,920 / 26,084 / 108,648 |
| Stone A, B, C | 29,440 / 22,784 / 52,326 |
| Pave A, B, C | 9,972 / 14,378 / 34,065 |
| Plants A, B, C | 116,071 / 21,651 / 42,469 |
| Camp, Town, Sea, Far | 31,998 / 76,080 / 38,360 / 3,140 |
| **Seen, together** | **755,303** (and 18,748 of the unseen rail) |

What it replaces was about 730,000, so this is about the same, not less, for a land half as long again.
Budgets for this scene (`PerformanceBudgetTests`): 48 materials, 175 shadow casters, 600,000 triangles in the shadow pass.
With the exclusions above the land brings 10 casters and 399,000 triangles. The rest of the scene comes on top; measure it on the first build.
That leaves about 200,000 for everything else, which may be too little. Then take the shadows of `SC2_RockC` first (-109,000); its shapes are painted light and dark already.
If the scene is too heavy altogether, `SC2_PlantsA` and `SC2_Town` are the easiest to thin out (`sow` counts and `house` in build.py).

## 7. Tests that will notice

- `StageFlowTests` line 110 (arrival at z 226-232) and the place where a wiped party returns (z 223-230): the new start, and the new checkpoint.
- `WarFrontCrossingTests`, `ExpandedCoopCampaignTests`, `EarlyZonesVfxTests`, `FullCampaignPlaythroughTests`: whatever counts on arriving next to the front, or on time to reach it.
- `SaltcoastTests` lines ~500 (the walk's points may be .35 m off; three are further: (11.3, 391.2) is now 4.34, (34.7, 388.9) .75, (39.2, 414.6) 3.77) and ~762 (places in the court); `WaysOutTests`, if the way on becomes the open path.
- `CollisionIntegrityTests` (spawn capsule), `PerformanceBudgetTests`.
- Unchanged ground, should stay green: `TwinBellsTests`.

## 8. Order of work

1. Import, `BuildLand`, sea, hazard, front (2 without yard and court, 3, 4). Walk it from start to lock.
2. Yard and headland barrier.
3. Court and way on, once the other helper is done with the Guard-lord.
