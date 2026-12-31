# A jammed timber lift

[Stalled](Stalled.png) · [Brake](Pull.png) · [Dock](Dock.png) · [Side](Profile.png) · [Editable](Rescue.blend)

Add [RescueMotion.fbx](RescueMotion.fbx) OR the static [Rescue.fbx](Rescue.fbx) with [individual transforms](modules.json) to the [Greenwood approach](../Approach/README.md) at its existing origin. Remove only any overlapping rail at the brake. Keep a solid edge. First test with no rideable collider and the worker on board.

At 30 fps, repeat 1–31 until either player releases the brake near (7.44,0.67,13.60). It turns by frame 44. The cradle at X 8.99 Z 14.905 rises from Y −1.18 to 0 by 106. The counterweight falls and the ropes change length. Wait through settling at 112 before treating it as docked. The miller acknowledges the rescue through frame 151 and remains aboard. Latch for both partners and restore this end state on retry. If the player walks past, leave the main road open.

[Motion samples](motion.json) contain frame, cradle and counterweight heights, wheel and brake angles in radians. Use one source of time. Show the two players split across the fork, one trigger, rider staying on deck and a late join after docking. Rebuild using build.py and preview.py in Blender 4.2.
