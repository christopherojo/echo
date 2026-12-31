# Greenwood · The two mill roads

[Entry](Entry.png) · [Lodge](Village.png) · [Branch](Fork.png) · [Mill](Wheel.png) · [Plan with cedars hidden](Route.png) · [Assembly](Approach.fbx) · [Coordinates](modules.json)

First settlement pass based on [Greenwood](../../../../docs/splashart/12-greenwood.png). Use the assembly at zero OR individual FBXs, never both. Unity metres. Local Z is forward in Unity. Main road is 40 m long. Regroup in either 8 m square. The east loop overlooks the waterwheel so two players can inspect the mill together. The west door is a façade, and the stump at the second lodge foreshadows the logging path in Root Hall.

| Ground | X | Z | Floor Y |
|---|---|---|---|
| Entry | -2 to 2 | 0 to 8 | 0 |
| Log court | -4 to 4 | 8 to 16 | 0 |
| Main rise | -2 to 2 | 16 to 24 | 0 to 2 |
| East spur | 4 to 14 | 10 to 14 | 0 |
| Lower landing | 10 to 14 | 14 to 16 | 0 |
| Mill rise | 10 to 14 | 16 to 24 | 0 to 2 |
| Upper landing | 10 to 14 | 24 to 26 | 2 |
| Return | 4 to 14 | 26 to 30 | 2 |
| Stump court | -4 to 4 | 24 to 32 | 2 |
| Root Hall exit | -2 to 2 | 32 to 40 | 2 |

Use simple flush collider boxes and sloped proxies over both stair runs. Block exposed edges except signed crossings. Close the far end until the next stage connects. Place a checkpoint in the lower court and one on reaching the top. Do not advance a remote partner automatically. Test camera separation around the trunk at X6 Z22. If both routes can be occupied simultaneously fade obstructing cedars or gate divergence before splitting. Verify both routes in both directions and take a duo capture facing the rejoin. No mandatory combat on stairs.

The wheel is a static export with a local X axle. Drive its rotation in Unity. The wheel slows as the lift jams, inviting players onto the optional loop. This is a proposed cue. Lift, occupants, stream movement, tree fading and physical recovery remain separate work. The assembly has 51 placements. Rebuild with Blender 4.2 background build.py. Script checks individual mesh triangle counts and reimports the assembly.
