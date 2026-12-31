# Dry Tide · 006

[Approach](Before.png) · [Sweep](Sweep.png) · [Recovery](After.png)

Add DryTide.fbx at world zero over Upper. The 33 static placements include the Market skiff. Keep terraces decorative beyond the existing blockers. Use FBX/TL_RecalledTide.fbx instead of the old TL_Surge. The motion reference lives in DryTide.blend. Drive the mesh and hit volume from one Unity timer.

At 30 fps start X 8, Y 0.75, Z 379.5. Raise vertical scale from 0.01 to 1 over 0.6 seconds while the gauges warn. Translate X 8 to 16 over 1.6 seconds, then collapse over 0.4 seconds. Leave a safe crossing interval after this preview. Only activate the crest inside X 9–15 and Z 375.5–383.5. Demonstrate one harmless cycle. Reset each struck player independently. Test the dry interval at the slower player's speed.

Blender verified frames 1, 25, 43, 61 and 91, four module triangle counts and 33 assembly objects. Rebuild via build.py beside the Market and Upper folders.
