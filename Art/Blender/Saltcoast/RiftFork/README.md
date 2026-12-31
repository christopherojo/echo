# Rift fork and east wall pass

[Overview](Fork.png) · [West](West.png) · [East](East.png) · [Raised stair](Return.png). Staged Blender views. The two stationary guards indicate scale. No Unity changes.

Replace Rift in the separate route prototype. Keep the Pans assembly at world zero. Use RiftFork.fbx once or assemble modules from modules.json. TL_Ascent in the Fork folder has corrected tread surfaces. Do not substitute the original Rift stairs. Use simple floors only for the path below. Scenery arches, spill channels and suspended ruins beyond the rails have no navigation surfaces.

- Jump 1.25 m from the entry at Z2.5 onto the island centred at X0.8 Z6.25 Y−0.35. No damage until both players land. Allow a shared choice of direction. Prevent pulling the camera apart by holding the opposite encounter until regrouping.
- West goes over a timber deck to X−8.2 at the same height. Place a growth behind rushes and one sword echo on dry footing. Show the reeds leaning as a distant wake reaches the spillway. Climb north to Z14.25.
- East climbs 0.9 m toward X9.8. Two sword echoes engage in sequence between the awnings. Show wing spray toppling loose salt before the second crosses. A deck runs north. Side rooms are 6 by 5 m. All connectors are 4 m wide with 3 m of travel. Use smooth ramps for six steps.
- Either route turns inward to the arch at X0.8 Z14.25 Y0.55. Either capstan raises the return stair at (0.8,10.25) using lift.json at 30 fps. Animate separately from the static assembly. Enable its ramp at f42. Persist after activation and on wipe. First visit should teach a route, repeats should skip cleared encounters. The central gap is 3 m. If an advanced jump skips it, allow the shortcut and keep the arch usable.
- Join the original Pans at Z16.75. Retry on the shore at Z20. Recover only the fallen player on their last dry slab. Enemy placements, collapse, capstan behaviour and collision remain runtime work.

## East pass and interruptible wake

[Study](../RayRoutes/EdgePass.blend) · [Tracks](../RayRoutes/edge.json) · [Skim](../RayRoutes/Rebound81.png) · [Wall](../RayRoutes/Rebound228.png) · [Return](../RayRoutes/Rebound246.png) · [Interrupted](../RayRoutes/Interrupted246.png).

Alternative to TidalTurn. Use the existing MirrorRay local actions. Apply one parent track in world metres X,Y,Z. Frames start at one, 30 fps. Use the attack only when a player has lingered near the east wall. Never snap to a new target during release.

- 1–49 glide north. 50–106 sweep south. Resolve contact from the moving low fin between 79 and 85, deduplicated per player. Wing tip reaches X8.73 near the X8.8 wall. The inner turn is clear. 107–155 drift back. 156–220 breach with one body impact at 205.
- Place BrokenCrest.fbx at (wake.x,0.57,wake.z), scale (min(1,4h),h,min(1,5h)) where h is height. Use yaw in degrees. Outgoing foam is harmless. Water folds back on the wall at 225–232. The returning crest is active 233–262. Its width along Z is about 5.6 m. Avoid with a sidestep, a jump or the dry shelf. Never use the entire pool as a trigger.
- 221–278 expose both relays. A confirmed heavy on either relay before the crest passes cancels remaining damage immediately. The broken track demonstrates f237 cancellation and six frames of collapse. In play start the collapse on the actual hit. On defeat or wipe clear every pending hit. 279–327 recover. In Blender switch BrokenCrest from Interrupted to Rebound to see the unbroken version. No invulnerability timer or forced sequence.
- Both relay positions checked against the animated rig throughout. Standalone crest and fork meshes reimported. In-game camera, attack response and difficulty remain for Claude and the owner.
