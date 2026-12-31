# Greenwood · cutting across the grain

Four optional Blender studies at 30 fps. Blender XY is Unity XZ, height maps to Unity Y. Use unit scale and zero yaw. Timing proposals await playtest. The two simple clearings are fit references only. Keep the village rescue and Root Hall bypass intact. No new speaking role, reward or route condition.

## [Last Cut](LastCut.blend) · stagger the two threats

Teach growth alone at world (30,4,58). Show the coils and let the player cut the root during a harmless first pull. Pair it with the hollow cutter at (−50,24,170). Leave the west lane at local X −5 clear. In Root Hall retain the [original lone echo](../Cutter/README.md).

| Frames | Read and response |
|---|---|
| 1–38 | Growth rises at (−3,−0.8). The worker hones the axe. Neither can hit. |
| 39–60 | Violet sap rises off the ground. Cut the vine to trigger Stagger_Heavy and cancel the pull, or cross early. |
| 61–72 | Growth travels 3.1 m towards the stump. Sweep only the low moving front, once per player. Jump or step out of its line. No spit. |
| 73–88 | Punish the stalled growth. The worker raises the axe at 90 and holds 99–105. |
| 106–114 | Sweep the existing Fell blade socket. Parry into Break or step behind. The cutter faces −Y throughout. |
| 115–192 | Safe return and Hone. Let either player pass. Recheck proximity before another pull. |

Solo can cut and then parry. In duo, one player can take the axe side while the other severs the root. One cut cancels for both. Never trigger a second pull because the partner arrived later.

## [Brake](Brake.blend) · timber machinery mini-boss

World (−32,10,100), 22 × 20 m. Keep the east and south edges open to arrivals and the east lane at X 8 clear to the north exit. The mechanism repeats a work cycle. A successful sword strike on the exposed brass handle advances a shared catch by one tooth. Two separate openings secure the brake. Stop the drum immediately on success, lower the load safely after checking the footprint and leave the rescue state alone.

| Frames | Mechanical cue and response |
|---|---|
| 1–42 | Ratchet winds backwards, holding 22–42. Step west of the spindle or jump the low beam. |
| 43–75 | Sweep only the bound log around (−4,2), centre height 0.48 m. Use continuous capsule contact with 0.38 m radius, once per player. |
| 76–119 | Recoil harmlessly. Handle extends west. Strike during 90–113. |
| 120–148 | Hoist crosses to (3,−2). The shade moves with the load. Hold through 165. |
| 166–177 | Drop onto the fixed 6 × 1.55 m patch. Step across its short side. Contact only at 177. |
| 178–229 | Bounce is safe. Strike the handle during 186–222. |
| 230–276 | Harmless rewind. Start a fresh wind before any next hit. |

Solo can remain near the pawl to solve both openings. A partner can cross under the lifted bundle or take the next opening. Count concurrent strikes once. Delay activation until all living players have a route off the entry. On retry restore frame 1, clear contacts, pending drops and partial catches.

## Root Hall · two alternatives after the familiar charge

Use the restored [Stag court](../Stag/README.md) at world (0,28,210), local centre (0,17). Start after both living players cross. Do not chain either attack into active falling boughs. Use the same target through each action. Test split corners as well as a pair standing together.

* [Hook](Hook.blend) lowers the rack and commits at 20. At 36 the right inner tine lifts a four-metre limb. The far end drags at 0.27 m. Sweep the limb during 37–71. Step behind a banded trunk or cut the pale split to drop the limb and cancel its hit for both players. A blocked pull enters Snag at the current position. In the full pull, the tine reaches the east post axis at 72. Cancel on first solid contact even if earlier. Expose the side through 113. The fallen branch is harmless. A miss uses Brake instead.
* [Vault](Vault.blend) is a separate late choice after canopy clearance. Use only with a low cut stump at (0,17) and both side lanes open. Scrape and face down the centre, lock by 20. Launch at 36, clear the stump at 54 and land at (0,12.8) on 72. Check a single 1.35 m ground disc then. Never damage in flight. Step sideways and attack the flank 73–97. Resume Listen at 98. Do not redirect toward the other player or proceed onto the bridge.

Cancel all queued hits on defeat, interruption or reset. Keep debug shapes out of gameplay. Human checks remain for tell visibility behind foliage, solo timing, paired escape and interrupt priority.

## Rebuild and evidence

Run Blender 4.2.1 with `--background --factory-startup --python-exit-code 1 --python build.py` here. [Source](build.py) reuses local actor actions and the restored court. [Measurements](verified.json) cover 736 reopened integer frames, selected mesh camera bounds, tether alignment, sweep bounds, bundle placement, tine attachment and vault vertex clearance. These are animation checks. They do not test runtime collision, game camera occlusion or human response. No export or Unity change.
