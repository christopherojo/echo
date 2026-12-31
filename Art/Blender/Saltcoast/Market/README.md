# Saltcoast fish market

[Gameplay reference](../../../../docs/gameplay/41-saltcoast-market.png) · [Quay](Quay.png) · [Stalls](Market.png) · [Exit](Gate.png)

Import Market.fbx at world zero with unit scale. Use the QM_ palette in modules.json. Individual modules in FBX are an alternative to the assembled layout. Actors are separate. This is the first playable street study. The gate is a proposed endpoint for the next district.

## Replace the old backdrop

Keep the approach, sentry, lighthouse and SC_Arch at Z 307. Open the temporary stop at Z 308 only when the market is loaded. On Route.fbx remove or disable the distant SC_Port houses, their supporting SC_Bluff tiles and descending SC_Paving at Z > 308 within the new street and waterfront (X ≥ 0). Keep the western beacon island. Leave the distant sea below the new local surface. Check the gate opening from both directions.

## Walkable route

- Flat paving X 4–18, Z 308–340, Y 0. Carry the passage through the arch at X 10. Keep X 8–14 clear to the steps. Use simple side rails and quay blockers. Keep water, rigging, boats and scenery out of collision and camera targeting.
- Block the shop fronts and counters with boxes. Leave enough standing space for the merchants. Keep canvas from hiding players with the existing camera fade.
- At X 12, run a 5 m wide ramp from Z 332.9 to 334.5, rising from Y 0 to 0.75. Landing X 9–15, Z 334.5–339.5. Block side drops and the end of the route, including the flat strips either side. Put the next checkpoint before the steps around (12,0,330).

## One-time reactions

Import Actors as Generic with applied root motion off. Read actors.json for wrapper positions and yaw. Both clips last 1.5 s at 30 fps. Face the counters across the street. Trigger Fishmonger LookUp near Z 312 and Porter Hail near Z 317. Trigger once per party and hold the final pose. Check swept crossings, checkpoint restore and late joins. Neither character should gate movement. They hear the sentry and notice the players. No looping echo shader or new combat.

Build and verify with Blender 4.2 background mode using --python-exit-code 1 -P followed by build.py then verify.py. Checks cover geometry, placement, rigging, motion and clip duration. Camera, collision and responses still need testing in Unity.
