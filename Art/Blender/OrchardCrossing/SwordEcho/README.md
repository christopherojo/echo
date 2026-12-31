# 003-enemy-motion-v1 · Orchard sword echo

[Wall release](WallRelease.mp4) · [Broken fall](BrokenFall.mp4) · [Two animation takes](SwordEcho.fbx) · [Editable scene](SwordEcho.blend) · [Reimport](verified.json)

Both clips use the current 65-bone Generic rig at 30 fps. They blend the existing attack, movement and reaction poses with a staggered spine and head turn. The previews are in place. Unity owns displacement, afterimages, fragments and combat cancellation.

- **WallRelease** runs from 0 to 44. Reserve a clear short path from a doorway or just inside the wall. Leave an afterimage at frame 0, then separate the actor as the upper body unwinds through 10. Accelerate along the clear path over 10–16, move through 35 and brake by 44. Match Move speed to avoid skating. Finish at Idle frame 0. Keep the spawn counted but harmless until the full first warning. Never pass through a collider to reach a target.
- **BrokenFall** runs from 0 to 52. Disable attacks, trails and damage immediately. Crossfade from the actual interrupted pose over the first three frames. Recoil at 4, failed recovery at 10, fall through 36. Break the cloak silhouette into fading fragments from 36–52. Fade the weapon with the hand. Clear the afterimage on pooling or wipe. No uniform shrinking.

Rebuild with Blender 4.2 background build.py. The verifier checks the rest skeleton against the live animation FBX and compares all joint positions on every sample. Test root movement, ground contact and sword clearance at runtime.
