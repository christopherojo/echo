# First War Front to Saltcoast

[Charge lanes](Front.png) · [Silent Road](Road.png) · [Sentry](Overlook.png)

Route.fbx is visual scenery in Unity world metres at identity. It begins at Z 217. Use [the route data](../../../docs/gameplay/opening/mill-to-saltcoast.json) for continuous flat floor colliders and side rails. Do not generate mesh colliders for individual tiles or distant scenery. Keep the centre clear at Z 228, 260, 274 and 290. Use simple blockers on stakes and arch piers. The last arch has a temporary stop at Z 308. The descending road, houses and ships beyond it are background only.

Use SC_ palette keys from modules.json. For individual edits the FBX folder contains the source modules. Choose either the layout or the modules. Batch repeated cliff tiles by area if needed. Do not include distant buildings in the shared camera targets.

## Separate actors

Use Generic rigs, 30 fps, nonlooping, no applied root motion. All three actors face local Blender −Y. Verify spear points along travel on the Unity wrapper. Keep the sentry opaque. Tint the Gold and Tide formations amber and blue, with distinct shield shapes. Give both an obvious ground cue before the charge.

| File under Actors | Placement | Action |
|---|---|---|
| Gold.fbx | X 5 to 21 at Z 238 | Charge east |
| Tide.fbx | X 21 to 5 at Z 250 | Charge west, 2.4 s later |
| Sentry.fbx | (10,0,303) facing the approach | Notice once over 1.2 s, hold final pose |

Spawn three instances in each rank at Z offsets −1, 0, 1. During each 4.8 s cycle play frames 0–36 stationary to raise and lower spears. Move the rank across the lane during frames 36–84 (1.6 s). Use one swept hazard per formation and resolve once per player per crossing. Disable damage during warning and reset. Fade out, reset hidden at the origin, restart on the next cycle. The Blender scene shows the two groups together for inspection. Their offsets and movement are controlled by Unity.

Run Blender 4.2 with -b --python-exit-code 1 -P followed by build.py then verify.py. Verification checks exported meshes, layout positions, rig bindings, take lengths and motion. These one-shot actions intentionally finish in a different pose.
