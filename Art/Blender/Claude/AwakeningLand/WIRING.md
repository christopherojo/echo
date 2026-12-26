# Awakening's new land: how to wire it in

Nothing here is in the scene yet. Unity x is east, z north, y up; metres. Line numbers are those of 25 December and may have moved, since
the tutorial events were being changed at the same time.

## 1. The files

| File | What |
|---|---|
| `land.py` | The shape: the ways, the rooms, the ground's height |
| `map.py` | A top view of the shape: `blender -b -P map.py -- out.png` |
| `build.py` | Builds everything: `blender -b --python-exit-code 1 -P build.py` (`-- fast x.blend` for a rough one). Writes `FBX/` and `AwakeningLand.blend` |
| `verge.py` | After `build.py`: puts garden walls, field stones, blossom and boulders wherever the hidden rail (`WK_Rail`) had nothing visible at it, and builds the wall to jump over (`WK_Hurdle`). Needs the Awakening scene built once, since it reads it. Writes `Verge/`; the builder copies that folder too |
| `walk.py` | Walks the finished land from where one wakes and says which places it reaches |
| `views.py` | 29 pictures from the game's camera, and a check of what hides the players |
| `FBX/places.json` | Solids, lamps, pieces, gates, lookouts, the exit |
| `Views/` | The pictures |

The models are also in `Assets/Echo/Art/Environments/AwakeningLand/`. **That folder already held the present land's `AW_*` files**, which the
scene still uses. All of mine start with `WK_`; none of the others was touched. After a new `build.py` run the builder should copy them, as
`LostValleySceneBuilder.Import` does (`MillToSaltcoastBuilder.ImportModel` copies from the source folder).

Modules: `WK_Land_*` (54), `WK_Cliff_*` (31), `WK_Stone_*` (19), `WK_Plants_*` (26), then `WK_Far, WK_Sky, WK_Cloud, WK_Glow, WK_Water, WK_Falls,
WK_Rail` and the pieces `WK_WestHouse, WK_WestRoof, WK_Cottage, WK_CottageRoof, WK_Tent, WK_Fire`. 1.33 million triangles: Land 194k, Cliff 48k,
Stone 441k, Plants 532k, Far 53k, the rest 37k.

## 2. The way

| z | Place | Ground | Notes |
|---|---|---|---|
| -13 to 9 | Waking garden, 23 x 22 m, round, walled | 0 | Great pear on the present tree's place (-5.48, 0.8) |
| 9 to 30 | Road over a rise, bending east | 0 to 1.1 | First view of the valley from (4.2, 18.2). Back to x 0, 6 m wide, where the hurdle is |
| 32 to 44 | Herb garden | 0 | Combo |
| 45 to 62 | Training ring, 25 x 16 m | 0 | Dodge |
| 63 to 80 | Water garden, 25 x 16 m; east of it the belvedere (18, 71.8) | 0; 1.7 | Parry |
| 80 to 97 | The dead tree's lawn, 21 x 17 m | 0 | Death memory |
| 95 to 120 | One stone bridge, 7 m wide, with a round refuge (10.6, 105.4) | 0 | Narrows to 3.9 m at the barricade |
| 91 to 117 | Below it: the brook, an islet, a waterfall, a tent, one fire | -4.4; islet -3.9 | The sub-area. Two ways down: a path in the west, stairs at (-5.6, 103) |
| 121 to 148 | Village square, 25 x 27 m | 0 | |
| 148 to 161 | Lane through blossom | 0 to 0.6 | |
| 162 to 182 | Orchard court, 28 x 19 m | 0 | Fight |
| 183 to 197 | Over a knoll in the west (7.8, 188.6) | 0 to 1.7 | View of the mill |
| 199 to 217 | Mill court, as it is | 0 | |
| 217 to 261 | Climb to the pass (28, 254) | 0 to 6.4 | View of the coast, Saltcoast, the way out |

Between the gardens stand walls. Their gates are not in a line, so the road winds: (0, 29.8), (-8, 44.5), (9, 62.3), (-9, 80.2), (13, 120.4),
(13, 148), (14.05, 161.7), (12.75, 182.3).

## 3. The builder

Follow `LostValleySceneBuilder.Build` / `Import` (lines 78-215); the parts are the same.

1. **Import.** `PaintedMaterial("WK_painted", outlined: true, folder)`; not outlined: `WK_ground, WK_leafy, WK_far, WK_cloud`; unshaded:
   `WK_sky` and `WK_glow`; `Echo/Water`: `WK_water` and `WK_falls`; `WK_unseen` takes the ground's. The material names in the FBX files are these.
   `WK_Land` uses `WK_ground` already, `WK_Falls` uses `WK_falls`. For Land and Cliff use the ground's material without outline, as the
   Lost Valley does. `_Haze` 0 on `WK_sky` and `WK_far`, .35 on `WK_cloud`.
2. **Place.** A root object called **"Awakening Land"** ("... Land" never turns see-through), then
   `HighmarchSceneBuilder.PlaceModules(land, modules, "WK_Land", "WK_Rail", lit, places.solids, folder)` with
   `lit = WK_Far, WK_Sky, WK_Cloud, WK_Glow, WK_Water, WK_Falls`. This makes the ground and the rail solid and adds the 105 boxes.
   Give it only those and the tiles of Land, Cliff, Stone and Plants, not the six pieces.
3. **Pieces** (`places.pieces`), under a second root, **"Awakening Houses"**, that `FadeOccluders` gets:

   | Piece | At | Yaw |
   |---|---|---|
   | `WK_WestHouse`, `WK_WestRoof` | (4.4, 0.03, 125) | 0 |
   | `WK_Cottage`, `WK_CottageRoof` | (21.6, 0.03, 137) | 0 |
   | `WK_Tent` | (-18.9, -4.30, 106) | -40 |
   | `WK_Fire` | (-15.7, -4.296, 105.2) | 0 |

   The two roofs and houses go into each house's `InteriorReveal`. Doors: west house (7.4, 125), cottage (18.6, 137). Their solids are in
   `places.solids`, with the door open. Furniture is part of the models.
4. `Physics.SyncTransforms()`, then take heights with `HighmarchSceneBuilder.OnLand(x, z, "Awakening Land")`. Inside the mill court
   (9 m round (13, 208)) there is none of my ground: `Blockout.Floor` of `BuildCourtCollision` stays there.
5. **Lookouts** with `HighmarchSceneBuilder.View(name, joinManager, at, pitch, distance, below, "Awakening")`. `below` is not tried out: start at .4.

   | Name | At | Pitch | Distance |
   |---|---|---|---|
   | Valley | (4.2, 1.14, 18.2) | 13 | 25 |
   | Belvedere | (18, 1.7, 71.8) | 12 | 24 |
   | Brook | (3, 0, 97) | 16 | 26 |
   | Mill | (7.8, 1.7, 188.8) | 13 | 25 |
   | Coast | (28.5, 6.4, 253) | 13 | 29 |

   `View` sets radius 2.5 / 7.5. The Valley one lies on the pursuit memory's road, and the Brook one near the death memory: if the turning
   camera disturbs them, let them start after the lesson, or leave them out.
6. **Exit:** `CreateExit(root, joinManager, hud, Rect.MinMaxRect(21, 255, 35, 259), SceneNames.WarFront, arena)`; `CreateExit` puts the
   object at y 0 and the ground there is 6.4: raise it if anything of it shows. Walkable to z 260.
7. **Air.** `GorgeMist._top` is -2 now and would drown the brook, where people walk at -4.4: set -7, `_depth` 6 (the river lies at -9 to -18).
   `CameraHaze._ground` can stay 0; my pictures use that.
8. **Waking in purple fog:** `CameraHaze.Storm = (0, 3, 1)`, strength going to 0 as they wake. Picture 28 shows it. Garden, tree and roots stand
   within 12 m of the seal, so the fog hides everything beyond. `WakingMusic` exists already.

## Wired in (2026-12-25): what differs from the plan below

- The hurdle's flanks are wider than planned (x -3.6 and 4.1): one could pass east of it at x 3.5.
- Only the roof and the upper half of the front fade over an open house; floor, walls and furniture stay.
- Checkpoints: (0, 52), (2, 96), (13, 150), (13, 197.5), (13, 219), orders 1 to 5; the landing (0, 12) is order 0.
- The dying memory is the `LostBattle` take from `Art/Blender/Claude/LostBattle`, in front of the remembered tree: origin (-4.5, 0, 85.9), yaw 90, in the middle of the view from the gate.
- Whirligig 2 stands on the belvedere, whirligig 4 on the islet.

## 4. What goes, and which lines

**AwakeningSceneBuilder.cs**
- 110-115: `ImportLayout` of layout and scenery, `ImportAwakening`, `ImportApronTrim` go.
- 125-130: `PlaceLayout` twice, `OrientLayouts`, `CutAqueductOverTheRoad`, `PlaceAwakening`, `PlaceApronTrim`, `FixRuinedRoofMaterials`,
  `CreateCollision` go; the new land takes their place. The great pear's trunk is not in my solids: keep the "Tree Trunk" capsule (860-869).
- 144-150: `HideLegacyAwakeningGround` goes.
- 75-78 `PlazaMemories`: Carrier (-3.39, -1, 8.81) and Merchant (6.55, -1, 8.41) stood in the old gorge. Put them on the ground, for example
  (-7.5, 0, 5) and (5.5, 0, -6). Pipback stays. Bellwing sat on the old tree at 2.04: check, or put it on the ground.
- 377 `_top`, see 3.7. 386-400 lamps: seal, pear root, death tree, mill ring stay; hearth to (20.4, 1.2, 139), stall lamp to (8.7, 1.8, 128.9);
  the ten lanterns give way to `places.lamps`:
  (-1.8, 1.91, 18.6), (-15.6, 1.71, 43.25), (15.15, .36, 59.4), (-17.65, 1.98, 77.85), (8, -1.07, 98.2), (9.2, 1.33, 122), (17, 1.33, 121.25),
  (22.85, 1.86, 151.15), (8.15, 1.33, 162.75), (4.5, 2.97, 186.85), (20.6, 3.13, 227.1), (25.4, 6.77, 246.25). Add the fire (-15.7, -3.6, 105.2).

**TutorialStretchBuilder.cs**
- 55-65 `Floors`, `BuildCollision` (450-508), `CleanDuelStreet`, `BuildHurdleFlankVisuals`, `DressBridge`, `SpanMaterial`, the placing of Duel Street
  and Fractured Bridge, and in `BuildBridgeDepthAndAlcove` the terrace models: all go. Of the collision keep the hurdle and its two flanks: the way is
  6.1 m wide there, so they close it. They need a model: `AW_HurdleFlanks` fits, `AW_TrialBays` does not.
- `DeathVision` takes its tree out of Duel Street: keep only those three objects (`AW_PearTree`, `AW_PearBloom`, `AW_PearSeal` at z 88) and
  delete the rest of the street. My land has a paved ring there and no tree.
- `Seam` (734): x is always 0. New: **-8 at z 44.5, 9 at 62.3, -9 at 80.2**; 6 m is the gates' exact width.
- The relic keeps (11.35, 0, 105.7); its plinth collider (506) too. The refuge's wall is solid (N015).
- `scenery` for `FadeOccluders`: "Awakening Houses" and the mill, not the land.

**TutorialDirector.cs 803**: `SeamPosition` returns x 0; it needs the same x values. **TutorialConfig**: `SeamZ` 44.5 / 62.3 / 80.2. Origins, triggers and
practice lines can stay. The dodge memory (-1, 57) stands 1.25 m from the wall: (3, 0, 55) has more room. `ReplaySeal`s are no longer placed.
Checkpoints: 187 to **(8.6, 1.37, 187)**; the others stay. `MatchConfigToLayout` copies a new config only when seams or the number of checkpoints
change, so it will take this one along only if it also compares their places.

**LessonBuilder.cs**: bramble, barricade, gate (13, 120.4), echo gate, discs, spring and basin can all stay; each stands on 0.
The bramble is 6 m wide, the way 6.1. The barricade (3.7 m, yaw 26.6) fits the 3.9 m gap; boards lie on the ground there.
`WalledGate` 4.2 in a 4.4 m opening; `EchoGate` 4.9 in 5.2. The barricade (3.7) stands at (8.1, 0, 109.6), yaw 18, where the bridge is 5.6 m wide: a
`TL_Wing` of old wall on each side of it, and one between the echo gate's right post and the edge.

**VillageOrchardBuilder.cs**
- `EnterableHouses` (51-57): only West 125 with `Area(1.7, 7.4, 122.3, 127.7)` and Open Cottage with `Area(18.6, 24.3, 134.3, 139.7)`. Interiors
  are only dressing. **This removes the house of N019**: nothing stands south of an open house now. All other houses are scenery on the slopes, on their
  own plinths.
- `DressVillage`: placing the village, floors, furniture and baskets go; the reveal stays, with my four pieces. `BuildVillageCollision` goes whole.
- Villagers: all five stand on free ground at 0. Gardener has a bench beside him; (16, 0, 141) is freer. The baker's stall is at (17.6, 129.2),
  the pear stall at (8.7, 128.9), the well at (13.3, 133.4), the ghost house open to the street at x 3-7.4, z 138.4-143.6 (N020).
- `Orchard` rects: only the fight's bounds are still needed, `Area(-1, 27, 162, 182)`. `BuildOrchard`: floors and outline go. Gates from
  `places.gates`: behind at x 14.05, z 161.7, **10.9 m** wide; ahead at x 12.75, z 182.3, **8.3 m** wide. The spawns stay.
- `DressOrchard` goes. Lantern pools (519-526) go, `places.lamps` has them. The spring (10.5, 195) stands on 0.64; the road runs through there, so
  the knoll's west side is better: (6, 1.56, 193), 1 m from the wall.

**MillToSaltcoastBuilder.cs**
- 138 and 142: **no `MC_Path`, no `MC_Meadow`**. They reach 54 and 69 m out and would come through the new ground.
- 151-158: skip the **sixth tree** (index 5, world (19.2, 223.8)): it hides the climb.
- 249-253: the four approach solids and `BuildHillCollision` go. Court floor and the two arcs stay.
- 740-753 `BuildLanding`: floors, outline, `PlaceApproach` and `BuildExtendedPostHareHorizon` go; the exit moves (3.6).

**StageCollectiblesCatalog.cs 37-42**: all five whirligigs can be reached where they are. 2 is .75 m from a wall and has a box: check it. Two are worth
more elsewhere: the islet (-12.6, -3.9, 113.6) and the belvedere (18, 1.7, 73).

The `AW_*` land files, `AW_PostHareHorizon.asset`, `MC_HillCollision.asset`, Duel Street, the Fractured Bridge and the Forgotten Village lose their use here,
except what `LessonBuilder` uses. Delete nothing before a search: other scenes may use them.

## 5. Tests that know the old land

| Test | What it knows |
|---|---|
| `ProjectSetupTests` 77-110, 159-166 | Layout and scenery roots, `AW_Flagstone1`, `AW_PearTree`, `AW_ArchLeft`, `AW_Well`, `AW_HouseMemory`, `RoadSize` |
| `PerformanceBudgetTests` 227-268 | `AW_PearTree` and `AW_PearBloom` under the layout; 320 casters, 1.12 million shadow triangles, 59 materials, at least 40 instanced |
| `CollisionIntegrityTests` | Audits the scene: spawn capsule, oversized colliders, hidden ones |
| `ThingsToFindTests` | No coordinates; check after moving whirligigs |
| `AwakeningTests` | (1.55, 14) and (7.4, -5.4) as edges of the old plaza and road (both free ground now); the tree and the arch (0, 2, 10) in view; the fall at z 12 |
| `TutorialTests`, `TutorialReviewTests` | Teleports to x 0, z 53/61/71/79; (0, 79) is now **inside a wall** and (0, 61) right at one: the seams are at x 9 and -9; (-7, 52), (3, 94), (2.2, 26.2) |
| `ExpandedTutorialPlayTests` | (0, 96), the basin, the walk (13, 145) to (13, 150) |
| `SceneryCollisionTests` 90-112 | `AX_Handcart`, `FB_MemoryPost`, `FV_Counter`, the village's `AW_PearTree`, `FV_Supper`; and straight walks north, which **now run into garden walls**: they need the gates of section 2 |
| `VillageOrchardTests` | Broken deck (-3, 99) (now the top of the stairs down), the five houses (152-156), roof names `FV_Roof`, ghost house, alcove (10, 105.75) |
| `MillRunTests` | (13, 185.5) and (13, 196.8) are free, (13, 192) is right at the knoll's edge: use (8.4, 1.5, 192), checkpoint (13, 219); the hill is now in the west |
| `StageFlowTests` 26-27, 167 | Landing (13, 221), way out (13, 226.5): now (28, 6.4, 257) |
| `WaysOutTests` 52 | Way: (13, 214), (13, 221), (18, 230), (25.4, 233.6), (31.4, 239), (31.6, 246), (28, 257) |
| `EarlyZonesVfxTests` | Memory actors, `GorgeMist`, lamps, `TangleDrift` pieces (these came from the old layout), "Awakening Layout" |
| `ExpandedCoopCampaignTests`, `AbilityGuidePlayTests` | Camera places; (13, 154) is at the lane's west edge; its middle is x 18 there |

Shadows: with all tiles casting, Land, Cliff, Stone and Plants alone are 1.22 million, over the budget. Turn them off for `WK_Land` and `WK_Cliff`
(add them to `BackdropShadowExclusions`) and it is .98 million, before the mill court and characters. If that is still too much, the Plants tiles
furthest from the way come next, not the Stone tiles.

## 6. Checked in Blender, and not checked

Checked: `walk.py` (player's radius .45, slope 45 degrees, steps, solids, rail) reaches every place named above, 4000 m2 in all. Of 4069 m2 of way,
about 85 are behind blossom and 75 behind walls or stones for the game camera; 85 to 100 behind each open house's roof and walls, partly their own rooms.

Not checked: anything in Unity. Import, colliders, frame rate, shadow count, the camera at the lookouts, enemies' ways round the solids, the lessons
in the wider rooms, falling and coming back.
