# 002-battle-v1 · The lost battle

[Watch the duel](LostBattle.mp4) · [Editable scene](LostBattle.blend) · [Paired FBX](FBX/LostBattle.fbx) · [Cue data](timeline.json) · [Reimport report](verified.json)

The guard survives the first thrust by stepping aside. The assassin gives the same warning again. This time the guard hesitates. The exchange uses the existing tutorial poses, blended into one continuous court scene with a new opening recovery. The separate export leaves the short practice clips available.

| Local frames at 30 fps | Beat |
|---|---|
| 0–25 | The guard brakes and the assassin turns. |
| 41, 63, 89 | Three sword contacts. Use sound and small sparks. Keep practice dots off. |
| 134, 143, 154 | Thrust warning, sidestep, clean miss. |
| 230 | Blades bind. |
| 282, 302 | Same warning, then the fatal thrust. |
| 341, 378–393 | Fall and hold while the assassin turns away. |

## Unity handoff

Import separately alongside TutorialMemories. Assign LostBattleGuard and LostBattleAssassin only to the final death vision. Use the same court origin, facing, scale and clock for both. Keep the authored root movement. Play once through frame 393 (13.1 s), without the old frame 32 cutoff. Keep the pear tree and seal visible through the fall. Disable gameplay damage, practice scoring and idle retry for this story sequence.

Use one completion path for natural end and intentional skip. Stop both actors, clear pending effects and restore control and route progression once. Never dispatch skipped impact events. Verify a skip before impact, a normal finish and a checkpoint restart in solo and local co-op. Capture both blades at 230 and the difference between 154 and 302 from the gameplay camera. Report framing or contact failures with the sampled time and role.

## Rebuild

Run the parent folder's build.py, verify.py and movie.py in that order with Blender 4.2 in background mode, adding `-- --battle` to each command. The build checks all five contacts against authored targets and the dodge gap. Reimport checks seven landmarks per role across 394 samples. Unity collision, camera and playback still need testing.
