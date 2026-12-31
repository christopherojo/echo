# Greenwood · Root Hall

[Before](Before.png) · [Restored](Restored.png) · [Stag court](Stag.png) · [Mill exit](Mill.png) · [Animated scene](RootHall.blend) · [Static assembly](RootHall.fbx)

A separate level in local metres, +Z forward. Place the assembly at zero or instantiate the eight FBX modules from modules.json. The assembly shows the completed bridge and closed shortcut. Animate the three changes in Unity using the Blender preview at 30 fps. Rebuild with Blender 4.2 background build.py.

- Start (0,0,-1), between the two stumps. Collision floor X ±6 and Z −3 to 3. Show their growth rings before activating the memory with either player at the bank. Reveal both RH_Crown instances at X ±3.85 Z 1 by scaling from their cut faces at Y 1.03 from frames 12–64. Keep the stumps solid. Make obscuring foliage fade at maximum party spread.
- The old logging road reappears from the ravine. RH_LogRoad at (0,0,7) rises from Y −5 on frame 21, overshoots to 0.12 on frame 61 and settles to zero on frame 69. Hold the edge barrier until then. Use one flush floor X ±1.8 Z 3–11 and solid rails. Latch for both players including retries and late joins. Do not close it behind them.
- Court X ±6 Z 11–23 with painted ring at (0,0,17). No ring collision. Restore the latest safe bank individually on a fall. Keep the centre clear for the Belfry Stag. Test a player on either flank as the second crosses.
- After the shared reward, lower RH_Gate at (-10,0,20) to Y −3 over 30 frames (91–121). Exit terrace extends X −12 to −6 Z 17–23. Keep the outer edge solid. Both players regroup behind the arch before fading to the mill. Persist the shortcut in both directions.
- Check solo trigger, co-op split, reset while raising, landing seams and reverse travel. The FBX includes scenery only. Claude supplies camera, triggers, geometry collision, persistent flags and stage transition. The stag is a separate build.
