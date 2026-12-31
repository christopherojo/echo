# Saltcoast Guard-Lord · 006

[Shared camera film](Duel.mp4) · [Editable playback](Duel.blend) · [Actor](GuardLord.blend) · [FBX](GuardLord.fbx) · [Hook path](contact.json)

Stage at (12,0.75,393.5) facing arrivals. Wrapper controls yaw. Keep feet planted and turn between attacks. Stationary duel prototype. No locomotion clip. Blender -Y forward. Samples are [frame, lateral, height, forward] in metres. Check lateral sign and first action name on import. 30 fps, t = (frame − 1) / 30. The 26-bone rig and six durations passed reimport. Each reimported hook sample matched within 5 mm. Samples track the bend of the hook. Sweep the intervening shaft too. Never apply separate hits for overlapping pieces.

| Take | Timing to test | Player decision |
|---|---|---|
| Guard | 1–37, repeat | Let both players read the next target. |
| Thrust | Raise at 13, lock by 20, strike 23–25, recover by 56 | Sidestep or parry. The bend reaches 3.08 m. No homing after commitment. |
| Sweep | Low hook at 14, hold until 23, sweep 24–34, guard by 55 | Retreat or roll. No follow-up during recovery. |
| Ward | Brace 14–44, expire by 58 | Test the pair of bells at X 9 and 15. One overlap or a solo replay interrupts. Misses time out safely. |
| BellBreak | Enter from Ward hold. Open 7–27, recover by 46 | Disable active damage before transition. Check one partner cannot keep her stunned forever. |
| Disarm | Blend via Guard. Release hook at 18, rest by 30, hold frame 54 | Resolve exhausted. Leave her alive and stop damage, no reward duplication. Hook already animated in mesh. |

Film shows two stationary player stand-ins for scale and readable lane checks. No scripted damage or actual controller input. The weapon can blend into the compass at distance. Try a brief trail only on committed frames before modifying the model. Check sleeve stretch, plate gaps and dropped hook clipping. Build using build.py then preview.py with the existing SeaCourt and Recovery sources. Preserve the motion library notices for the player stand-ins.
