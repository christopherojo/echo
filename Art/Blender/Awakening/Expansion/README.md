# Awakening · The village remembers

[Blender scene](AwakeningExpanded.blend) · [Opening reference](../../../../docs/gameplay/opening/escape-01.png) · [Base kit](../README.md)

![Expanded plaza](AwakeningPopulated.png)

The Blender scene includes the original plaza. Press Space on the timeline to see the ambient loops. The greyed-out source collection holds the added modules east of the assembly. Reveal it to edit linked meshes. Select hidden armatures via the Outliner to edit poses.

## Unity handoff

1. Keep the original plaza, collision proxies and spawn points. Add [Scenery.fbx](Scenery.fbx) once as a sibling of the original layout at the same transform. It contains only the 67 new scenery placements. The handcart belongs on the right and the root heart on the left. For individual placement instead, use [FBX](FBX/) and the unity array in [modules.json](modules.json). Source bounds are Blender XYZ. Placements use Unity XYZ in metres with yaw in degrees.
2. Import [Actors](Actors/) separately with Generic rigs. One mesh, skeleton and clip per file. Set Loop Time on, root motion off. Use [actors.json](actors.json) for suggested positions, durations and headings. The heading is measured from south toward east. At zero the actor should look toward the camera. Verify the imported forward axis before applying a yaw offset. The Bellwing pivot is airborne.
3. Remap AX_ materials with the hex palette in modules.json. For villagers, use a faint lilac memory material on all slots, no collision, shadows, damage or player rings. Keep their value below the past guard. Use restrained pale violet emission for vein and a translucent material for memory architecture. The Blender preview nodes do not transfer to URP. These meshes use flat colours and need UV generation if baked.
4. Keep the original 4 m approach clear. Actors loop in place. Drive the three travelling motions down short paths in Unity and fade out before resetting. Stagger the loops. Test with one and two players before adding more characters or effects. The creatures have ambient motion only.

## Asset sheets

[Props](Props.png) · [Tangle](Tangle.png) · [Cast](Cast.png) · [Wildlife](Creatures.png)

Sheets run left to right, top to bottom. Small props are enlarged on the sheets. The cast sheet uses opaque colours to show the silhouettes.

| Sheet | Rows |
|---|---|
| Props | Pear, Harvest, Bucket, Barrel, Crate |
| | Wheel, Handcart, Bench, Fence, Lantern |
| | LanternPost, Cookfire, Stall, WashLine, Logs |
| | Bottles, Bowls, ToyHare, ToySword, Waypost |
| Tangle | Conduit, RootHeart, NetworkFlower, Undercroft |
| | Aqueduct, MemoryArch, MemoryFacade, RuinSteps |
| | Breach, RisingWater, MemoryThread, Splinters |
| | BoundWall |
| Cast | Farmer picking, carrier lifting, merchant sorting |
| | Elder nodding, child running, traveller walking |
| | Woodcutter hauling, Pipback foraging, Bellwing hovering |

## Rebuild

Run Blender 4.2 in background mode with `--python-exit-code 1 -P Art/Blender/Awakening/Expansion/build.py` from the repository root. The script reads the layout collection in the parent Awakening.blend and replaces the generated files here. Save hand edits under another name. Run the same command with verify.py to re-import the FBXs and check module bounds, origins, materials, triangle counts, placement positions, skin bindings, clip lengths, motion and loop closure. These checks do not test Unity.
