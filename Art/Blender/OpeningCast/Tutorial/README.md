# Echo • The last pursuit

[Play the silent preview](Tutorial.mp4) · [Editable paired scene](Tutorial.blend) · [Animation FBX](FBX/TutorialMemories.fbx) · [Cue data](timeline.json)

The guard chases a figure who seems to be fleeing. The figure turns and catches all three blows. An early sidestep saves the guard from a thrust. After the parry, the assassin gives the same warning a second time. This time the guard hesitates. The repeated movement lets the player recognise what is coming before the memory ends.

The Blender file plays all five exchanges continuously at 30 fps. The street is a preview stage using the Awakening kit. The original combat controller, damage windows and player movement have not changed.

## Cue sheet

Frame ranges in the middle column refer to the combined scene. The last column counts from zero within each pair. Frame markers are included in the Blender timeline.

| Take | Scene frames | Local frames and visual beats |
|---|---|---|
| [Pursuit](Frame015.png) | 0–90 | At origin Z 25, the [assassin](Frame046.png) takes off at 36, crests at 46 and lands at 56. The [guard](Frame066.png) follows at 54, 64 and [74](Frame074.png). The next lesson resets the origin. |
| Combo | 91–181 | [Diagonal cut](Frame107.png) at 16, [rising return](Frame129.png) at 38, [turning finisher](Frame155.png) at 64. All three contacts are blocked. |
| [Dodge](Frame211.png) | 182–257 | Thrust wind-up at 9. The guard moves right at 18 and clears the committed blade by 29. |
| [Parry](Frame276.png) | 258–303 | Blades meet at 18 and stay bound through 21. This reuses the original exchange with placement baked into the root bones. |
| Death | 304–424 | Repeat the warning at 9. [Contact](Frame333.png) at 29. Optional memory interruption at 32. [Fall](Frame372.png) around 68 and [stillness](Frame413.png) from 105. |

## Claude • Unity integration

1. Import the FBX as animation only with Generic rig, Preserve Hierarchy, matching CharacterBuilder settings. Use the staged EchoGuard and Assassin meshes from the parent folder. Split take names at the last pipe if the importer adds prefixes. Each pair has a Guard and Assassin suffix, for example DodgeGuard and DodgeAssassin.
2. **Place both visual roots at the same position and rotation.** Give both the usual identical model-axis correction. The root bone keys already include travel, separation and the assassin's half-turn. Do not additionally rotate the opponent, apply the old parry offset, strip the root curves or drive these actors along a spline. Keep Animator Apply Root Motion off. Confirm the visible pursuit moves forward and the defender turns.
3. Put the shared origin on flat stone at the duel site. Reserve about 10 m behind it, 4 m ahead and 3 m on each side. Rotate the shared parent if the action is hard to read from the shared camera. Do not move real players or make memory actors camera targets.
4. Sample both takes from one clock, at the same speed and local time. Disable looping, damage, physics, root controllers, foot IK and gameplay hit events. Pause and rewind both together. Cue effects on a frame crossing, including if a frame is skipped. Use the local events in timeline.json. Let each lesson repeat independently while a player practises.
5. For the first visit, consider dropping the picture at Death frame 32 and leaving the impact audible. Keep the full fall for a later recovered memory. This is a narrative option. The supplied animation plays through the fall and keeps the assassin anonymous.
6. Test the silhouettes with the actual echo material, a second player, pause, late join, replay and low frame rates. Check for foot sliding, cloth clipping or compression drift, especially on the lateral recovery and fall. Keep the current combat clips for input timing. The memory combo is deliberately retimed for observation.

## Verification and rebuild

[Vault samples](vault.json) measure deformed mesh vertices over the 2.07 × 0.69 m footprint centred at Z 28 with top Y 0.63. The preview blocks stay out of the FBX. Check the runtime floor and camera separately.

[Re-import results](verified.json) cover the original 65-bone layout, clip lengths and the root, pelvis, head, both hands and both feet on every frame of both characters. Source checks measure three blade crossings, parry contact, the lateral gap between the guard torso and extended point, and the point against a chest target. These checks do not simulate colliders or prove Unity playback.

Run from the repository root in Blender 4.2. The build reads the earlier guard, duel, and Awakening sources, including the project's existing Quaternius locomotion and reaction library. It regenerates this directory’s outputs. Save any hand edits separately.

```text
blender -b -t 6 --python-exit-code 1 -P Art/Blender/OpeningCast/Tutorial/build.py
blender -b -t 6 --python-exit-code 1 -P Art/Blender/OpeningCast/Tutorial/verify.py
blender -b -t 6 --python-exit-code 1 -P Art/Blender/OpeningCast/Tutorial/check_vault.py
blender -b -t 6 --python-exit-code 1 -P Art/Blender/OpeningCast/Tutorial/movie.py
```
