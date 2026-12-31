# Customs harbour · 006

[Approach](Approach.png) · [Winch](Wharf.png) · [Assembly](Customs.fbx) · [Local pivots](modules.json)

Add Customs.fbx at world zero alongside Upper. Disable only the east TL_Arcade at X 17.33 Z 365.5. Retain the curb and edge blocker. The initial render hid the hoist behind the roof. Opening this bay preserves the combat floor and exposes the mechanism. The pier stays outside the playable lane.

Static scenery. The drum has its own pivot for future rotation. No motion clips or interaction yet. Use box collision only for reachable cargo stacks at X 8 and X 16. Check the edge from both directions, keep the centre clear and watch for camera clipping. Replace the water plane if a shared ocean already exists. The Blender preview includes Upper for context. The FBX contains only the additions.

Rebuild with Blender 4.2 background mode and build.py alongside Upper/Upper.blend. Six modules passed triangle count checks and the assembly returned 18 placements.
