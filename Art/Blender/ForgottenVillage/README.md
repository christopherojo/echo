# Forgotten Village

Based on [the market](../../../docs/gameplay/opening/escape-04.png) and [the house](../../../docs/gameplay/opening/a-house.png). The market is still. People repeat short chores. The one impossible roof hangs over the western ruin.

Open ForgottenVillage.blend and play from frame 1. Market.png, Cottage.png, Stalls.png and Overview.png are Blender previews. The cottage preview hides the arch and roof. The FBX includes both.

## Unity

Use Village.fbx at world zero, identity rotation and unit scale. It includes the static layout only. Alternatively reconstruct from modules.json using Unity position and yaw, the 13 FV parts in FBX and the existing AW and FB kits. Load FV_ palette keys as well as AW_ and FB_. Preview transparency is Blender-only. Override the raised FV_Roof at X 7.4 Z 141 with a lavender memory material.

Ground spans X 3–23 and Z 120–152 at Y 0. Enter at (13,0,120). Keep X 11–15 open, close the exposed sides and block the backs of stalls. Use simple colliders. The open cottage is on the right at X 18.6 Z 137 with interior extending east to X 24.6. Extend its floor collider to the rear wall. Provide clearance around the table. Fade its FV_Roof and FV_BlueArch while either player is inside. Other homes can stay closed. Guide players through the pear baskets at (13,0,148) and into Orchard Crossing at Z 152.

Import Actors/*.fbx as Generic with looping enabled, preserve the animated Root bone and disable applied root motion. Place each on a stationary wrapper using actors.json positions and yaw. Local forward in Blender is −Y. Check the Visitor travels east into the doorway and back. Apply a shared shadowless lilac material. No gameplay colliders, camera weight, attacks or player rings.

| Actor | Loop | Seconds |
|---|---|---|
| PearSeller | Offers a pear at the west counter | 4 |
| Baker | Rolls dough opposite | 3 |
| Gardener | Tips a watering can over the roses | 5 |
| Visitor | Walks through the arch, turns and returns | 6 |
| Host | Raises a cup at a table set for four | 6 |

Run Blender 4.2 with -b --python-exit-code 1 -P followed by build.py then verify.py. Build requires the sibling Awakening and FracturedBridge blends. Verification reimports static parts and the layout, checks pivots, bounds, triangle and material counts, positions, armature binding, sampled motion and loop closure. Test actor facing, foot contact, shaders and collision separately in Unity.
