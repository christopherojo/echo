# Saltcoast · Broken Shore traversal prototype

[Route sketch](Routes.svg) · [Terrain](Coast.png) · [Fork](Junction.png) · [West](Basin.png) · [East](SaltRacks.png) · [Raised crossing](Crossing.png) · [Editable scene](Landscape.blend)

Replaces RiftFork for future layout work. The previous 26 m fork is a prop and encounter study only. This is a Blender terrain proposal. Do not overwrite Claude’s active Saltcoast or assume any enemy, collision, checkpoint or interaction is integrated.

## Scale before dressing

PlayerMovement.asset specifies 7 m/s max run. Centreline travel only, measured in 3D. Entry 203 m. West 337 m or east 407 m. Headland 357 m. Total roughly 897 or 967 m, 128 or 138 seconds. The viewpoint adds 122 m out and back. The grotto adds 113 m. These numbers do not predict first-play time.

[Mesh traversal](traversal.json) follows triangle edges using an assumed maximum rise of 0.65 per horizontal metre and minimum world elevation −0.6. A 652 m walk via the west shoulder reaches the end without touching the winch. It is an approximate route, not a guaranteed shortest player time. Ignores jump, colliders, acceleration, props, camera, enemies and combat. Preserve that optional bypass. Check cliff lips and navigability in the actual controller before committing more detail.

## Handoff

Use a separate scene. Ground and placements are in Landscape.fbx. Ground uses vertex colours under Ground. Use a material reading vertex colour, then add a low-frequency rock and turf blend with slope masks. Do not add square decals. Check axis alignment against landmarks before importing the rest. Blender coordinates are X across, Y north, Z up. [paths.json](paths.json) routes use X, north, height, shoulder radius. Instances use name, X, height, north, yaw, scale. For gameplay use X across, Y up and Z north. Verify the northern arch at (0,0.55,332). Set the Pans assembly offset to (−0.8,0,315.25) so its entry seam meets that arch. Trim the terrain apron under the Pans at the seam or use a scene transition there. Transfer the same offset to Ray world tracks. Keep all actors and paths on one coordinate convention.

1. From (0,3,0), follow the road around a bluff to the drying yard at (28,9,67). Let the high overlook show a Ray pass beneath the distant arches. An optional outward trail ends at (78,16,40). First opposition is a pair of sword echoes between racks.
2. At (−52,14,110) frame the silent hoists across the channel. West drops to a sheltered basin. A growth bends in the wake before a sword echo follows it in. Let players bait a strike through reeds. The grotto spur has a return view to the viaduct. East climbs to the high works at (84,33,190). Cross the outer shelf or cut between racks to break the sightline of a second patrol. Keep partners together through their chosen route. Do not require simultaneous actions on separate islands.
3. From the far winch at (−48,14,175), raise FBX/Lift.fbx at X−52 Z142.5 from Y−11 through f18 to 14.06 at f140, settling at 14 on f148 at 30 fps. Enable passage on settlement. The 65 m span is an optional route back to the lower district. Save its state separately. The terrain under the bridge must not provide walkable water.
4. A final yard at (94,7,265) overlooks the receding road. Put one patrol behind the arch, another along the shore. Leave the final descent quiet. Regroup and checkpoint immediately before the Ray. Never make a defeated party run the coast again.

## Next art pass

The geometry and planting are provisional. Give the eastern lift house a recognisable broken roof, replace the repeated west arches with fractured buttresses and expose salt bands in the rock. Keep these three features visible from the approach before detailing crates. Add sightline-specific background islands, vegetation clumps rooted to slope, foam and cliff erosion. The sky and sea are placeholders. The two guards in Junction are scale stand-ins. For future regions map the route, measure run distance and shortcuts, then sculpt the terrain and reuse modules locally.

Process references — [Runic on designing transformations](https://www.runicgames.com/blog/2016/04/28/building-the-world/), [Patrick Blank on modular art and scale](https://www.gamedeveloper.com/design/inside-the-ever-shifting-levels-of-runic-games-i-hob-i-), [Dark Souls Design Works interview translation](https://www.barnardtranslations.com/post/dark-souls-design-works).
