# Saltcoast twin bells

[Preview](TideLock.png) · [Prototype 005](../../../../docs/production/tasks/005-lock.md) · [Concept](../../../../docs/gameplay/saltcoast/03-twin-bells.png)

This is a proposed isolated puzzle using the existing Market exit. Leave the campaign unlock undecided. Place TideLock.fbx at world zero, unit scale, or use the individual FBX files with modules.json. Positions use Unity X,Y,Z metres. Local mesh bounds use Blender X,Y,Z with Z up. TL_ colours match the market palette.

## Passage

- Enter from Market at (12,0.75,339.5) facing +Z. Remove the central temporary blocker when connected. Keep the sides blocked. Bridge spans X 10–14 to Z 343.5. Court spans X 6–18 to Z 355.5. Exit spans X 10–14 to Z 359.5. All floor tops at Y 0.75. Use flush box floors and full-height edge blockers along the curbs.
- Gate at (12,0.75,356) spans 4 m with 3.5 m headroom. Slide TL_LiftGate **down** 3.6 m into the quay on success. Keep a blocker until clear. Latch open for the whole party and restore on checkpoint load. Keep curbs, stands and portal solid. Use camera fade on the overhead beam.

## Strike test

- Bell pivots at (9.5,2.45,350) and (14.5,2.45,350). Give each its own sword trigger centred 0.59 m below the axle, radius 0.44 m. Swing only TL_Bell about local X. Keep triggers still. Allow one contact per swing. Leave the run across Z 349 open.
- Pulse the matching TL_Receiver and TL_Conduit on that side for 1.2 s. Use separate renderer overrides. Overlap opens the gate. Test a recorded strike replaying on the original bell while the player strikes the other, two simultaneous live players, and a clean retry after a miss or exhausted charges. No damage or charge farming from bells.
- Blender 4.2 background scripts build.py and verify.py rebuild and reimport all modules and the assembly. No Unity logic, colliders or baked clips included. Validate swing reach, timing, co-op camera and recovery in Unity.
