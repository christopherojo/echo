# Belfry Stag · Root Hall

[Portrait](Stag.png) · [Actor](BelfryStag.fbx) · [Shared camera timeline](Encounter.blend) · [Measured paths](paths.json) · [Concept](../../../../docs/gameplay/greenwood/02-stag.png)

Use the separate Root Hall scene with the restored bridge. Place the two [banded timbers](FBX/ST_Catch.fbx) at (−4,0,21) and (4,0,13). These are separate from the stumps at the entry. Make the base solid. Keep the mill gate closed until the reward. Start after both living players enter. Do not let a charging animal reach the narrow bridge.

| Take at 30 fps | Gameplay |
|---|---|
| Return 1–47, Listen 1–55 | Reassemble on arrival and reset to the same listening pose. Let players see the rings before a live charge. |
| Scrape 1–36 | Scuff one front hoof and lower the rack. Commit to a lane by 20. Stop tracking. |
| Charge 1–19 | Loop in place with 4.8 m/s wrapper travel. The two diagonals alternate support. Cap travel by the safe arena boundary, even on a miss. |
| Brake 1–27 or Snag 1–62 | A miss gives a short opening. An inner tine striking a banded timber cancels damage immediately and holds the flank open through 42. Do not require a lure. |
| Rake 1–66 | Gather left by 16, hold to 24 and sweep across through 41. Test a roll and a retreat. Avoid a second hit on the way back. |
| Canopy 1–56 | Hooves slam at 32. Show [marks](FBX/ST_Shadow.fbx) at the slam before [boughs](FBX/ST_Bough.fbx) fall. Keep a route between the strips. |
| Kneel 1–66 | Cancel every pending bough and charge before blending from the current pose into defeat. Rest on the ground. Keep the shard separate. |

[Warning](Court96.png) · [Charge tell](Court207.png) · [Contact](Court246.png) · [Stagger](Court265.png) · [Defeat](Court372.png)

Timeline frames 210–246 cover 5.76 m. At frame 246 the right inner tine meets the near post at (4,1.477,13). The preview positions player silhouettes for scale and has no real damage. Initial branch centres at (1.3,16.6) and (−2.7,14.5) in XZ land on timeline frames 104 and 112. Test at ordinary co-op separation. Shift the second mark if a player is boxed in. Screen the hazard cues against the pink foliage.

Use paths.json rows [frame, nose, outer left, outer right, inner left, inner right] in metres [lateral, height, forward]. Check left/right in Unity. Nine takes, 21 bones, full rigid weights and nose and outer tip samples verified to 5 mm after FBX reimport. Three scenery modules reimported separately. Build via Blender 4.2 build.py then preview.py. Existing player preview licences still apply.
