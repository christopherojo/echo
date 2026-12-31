# Orchard Crossing and Mill Hare

### Future playtest only · Three rapid bounds

After the base campaign works, try a rapid three-landing sequence. Compare a fixed zigzag, a triangle and three seeded random destinations. Start with 3–5 m per hop, no more than 13 m total. Keep all impacts inside the court and leave a continuous escape lane. Preview all three numbered landing shapes in order before launch. Lock the route, let the Hare bound once every 0.55 s, then give players a long punish window. Reuse Leap and compress the intermediate contacts. Disable delayed echoes during the chain. Reject unsafe random paths and fall back to a tested pattern. Check solo and maximum camera spread before tuning speed. No change to the current moveset.

[Study](Crossing.png) · [Mill](Mill.png) · [Face detail](Hare.png) · [Blender scene](MillRun.blend)

Based on escape-05 through escape-07. MillRun.fbx is a standalone scenery study at the original Z 152–198. Its study centre is (13,0,184). **Unity already has a longer orchard. Import the individual parts below, leaving the existing props and collision intact.**

| File | Unity placement |
|---|---|
| FBX/MH_Court.fbx | (13,0,208), radius 9.1 m. Use a flat gameplay floor. |
| FBX/MH_Race.fbx | Same centre. Water channel, low wall and spillways. Openings north and south. Use simple perimeter rails. |
| ../FBX/OC_MillWheel.fbx | (21.58,1.37,213), axle X. Optional translucent offset copy until the shard settles. |
| Actors/MillHare.fbx | Spawn near (13,0,210) facing the entrance. Generic rig, one skinned mesh. |
| FBX/MH_Shard.fbx | Spawn once at (13,0,208) after defeat. Separate from scenery. |

Use the MH_ palette in modules.json. Keep the red eyes and purple hip cores legible. The model faces Blender −Y. Verify the nose points toward the target on an unanimated wrapper. Disable applied root motion. The Blender airborne preview adds height outside the rig. Move the wrapper in Unity.

| Take at 30 fps | Duration | Gameplay cue |
|---|---|---|
| Idle | 40 frames | Only loop. Select a player. |
| Tell | 30 | Start a ground marker. Ears fold by frame 21. Lock the destination by then. |
| Leap | 24 | Carry the wrapper along the arc. One landing hit at the end. |
| Recover | 44 | Compress, hold vulnerable, return to idle. |
| BackKick | 54 | Brace on the forepaws, kick behind at frame 22, then settle. |
| Defeat | 50 | Cancel pending hits, collapse, hold the final pose. |

Frames above are elapsed from clip start. Take names may include FBX prefixes. The controller owns damage, targets, movement and reward persistence. No ordinary run or extra attacks are required for this pass.

Run Blender 4.2 background with --python-exit-code 1 -P build.py from this directory to regenerate using the parent OrchardCrossing.blend. Run verify.py the same way for static bounds, placements, binding, clip length, sampled motion, idle closure and Tell to Leap continuity. See Kick.png for rear extension. Use the scene to inspect the full model.
