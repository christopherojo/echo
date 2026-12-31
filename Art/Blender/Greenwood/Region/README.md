# Greenwood · mill to Root Hall

[Scene](Greenwood.blend) · [Relief map](Map.svg) · [Six views](Review.jpg) · [Coordinates and measurements](Routes.json)

The existing village ended at 40 m and Root Hall stood alone. A single sculpted terrain now joins their decks through two settlements and a 32 m canopy crossing. The marked route to the return terrace measures 641.5 m, roughly 92 seconds moving at 7 m/s before combat, pauses or exploration. The lift adds 24 m. Brook cuts inside the eastern hairpin. Rim and Nest are optional overlooks, respectively 62 m and 51 m each way.

## Integration proposal

Unity XYZ metres, yaw 0, scale 1. Blender uses X east, Y north, Z up. Keep these assemblies local to the region.

| Anchor | Position | Playtest |
|---|---|---|
| [Mill](Mill.png) | (0,0,0) | Align Salt Road here. The miller signals from the jammed lift. The west stair stays open. |
| Lower clearing | (30,4,58) | Learn to approach a single growth from the side. Rejoin after Brook. |
| [Timber yard](Yard.png) | (−32,10,100) | Enter east, leave north. Centre the machine here with 22 × 20 m clear. Checkpoint on the approach at (−16,10,100). Look back at the banded posts from the [rim](Rim.png). |
| [Camp](Camp.png) | (60,16,130) | Rest and checkpoint. Stage a worker banding logs by the southern lodge and another carrying offcuts. Keep the yard peaceful. |
| [Canopy](Canopy.png) | (0,20,157) | Cross west. Keep the 5 m deck clear and restore a fall to the last bank individually. |
| West clearing | (−50,24,170) | Combine cutter and growth after both feet reach land. Leave the outer flank open. |
| [Root Hall](Hall.png) | (0,28,210) | Add this offset to the original hall coordinates. The Stag is at (0,28,227). Preserve the 12 m court, lure into banded timber and exit west through (−10,28,230) to [MillLink](../MillLink/) at (−12,28,230). |

**Shared actions.** At the mill, latch the brake at (7.44,0.67,13.6) and clear the drum from the adjacent dock within 4 m. Either player can finish alone. Together, split the lever and jam. Show the wheel responding before the lift moves. At the hall, let either player restore the road while the other distracts or bypasses the cutter within the same 6 m bank. Cancel the stroke when growth starts. Allow a solo bypass. Keep latches on disconnect, persist completed changes on retry and join, and checkpoint the safe bank. Open the two-way return only after the shared reward. No actor beyond the existing rescue assembly is baked into the regional environment.

**Checks.** Blender 4.2 runs `blender -b --factory-startup --python-exit-code 1 -P build.py -- --views` here. Omit the final two arguments to skip the six renders. Rebuild uses the neighbouring Rescue and RootHall studies. It samples the triangle surface about every 25 cm along terrain routes, verifies landings and machine clearance up to 5 m, then reopens the file and checks anchors. Main terrain peak rise/run is 0.247 and Brook reaches 0.418. Animated assemblies share preview time only. At frames 1, 72 and 121 the road is respectively below, flush and flush, while the gate lowers by 3 m at the end.

Check controller collision, shortcuts down banks, tree fading at wide separation and separate trigger timing in Unity. These are Blender sightlines and centreline estimates. Owner playtest remains open.
