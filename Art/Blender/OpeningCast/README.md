# Opening cast • Blender to Unity

[Full tutorial choreography](Tutorial/README.md) · [Watch the continuous sequence](Tutorial/Tutorial.mp4). The new paired takes share a single origin. The separate staging offset below applies only to the original standalone parry.

[Mask](Mask.png) · [Full guard](Guard.png) · [Kneel](Wake.png) · [Blade contact](Contact.png) · [Elevated view](Overhead.png) · [Exports](FBX/)

## Prompt for Claude

> Build Awakening as the new campaign entry following docs/gameplay/opening/AWAKENING.md and READINESS.md. Replace Level01 in menu, build registration and relevant tests. Start with the existing guard and both environment layouts. Verify movement, safe joining, shared framing and a harmless guide from the tree to the arch. Leave the combat EchoGhost separate. Test a fast solo run, a lingering second player, late join, pause and restart. Then stage the new art from Art/Blender/OpeningCast/FBX in a separate Unity folder, following Art/Blender/OpeningCast/README.md. Compare the revised guard at gameplay distance, wire the cancellable wake-up, and test cloth on the back cloak first. Preview the paired duel in isolation before adding it beyond the arch. Return screenshots and any import, timing or clipping issues.

## Which model to use

- **EchoGuard.fbx** is the single-skinned-body candidate with a separate hand-bound greatsword. Use its materials JSON with the existing toon and glow shaders. Reuse the current Generic animation controller first. The staged EchoGuard_Animations file contains the 20 existing actions. Keep existing Unity metadata and references intact during comparison.
- **GuardPanels.fbx** is an alternative with a rigidly masked, skinned core and separate clothing renderers. Use the same material mapping. Instantiate one version only. Use a two-sided cloth material on the open shells. Preserve all bone paths. Check that the shared prefab builder handles multiple renderers before switching. The combat ghost records transforms by hierarchy, so its visual and the player must stay in sync. Test recording and replay after any swap.
- **Past guard** uses the same appearance with translucent ivory materials, no ring and no live Cloth or damage. Use a scene-owned visual actor for the jog and duel. The player retains solid shading and the amber or cyan cue.
- **Assassin.fbx** uses the same skeleton. Its broken dark blade is weighted directly to hand_r. Leave the mask, name and heraldry absent. The fragments are skinned shapes. Apply the flicker or partial dissolve in Unity, keeping the striking edge readable.

## Clips and staging

Import the animation-only files as Generic, preserve hierarchy, follow CharacterBuilder's clip naming and strip any Armature prefix. Use 30 fps, no root motion. These are staged clips, not controller states.

| File | Duration | Direction |
|---|---|---|
| WakeHold | 1.60 s | Loop on the first frame of control, guard already gripping the sword. |
| WakeRise | 1.40 s | Play once, blend into Guard_Idle. Allow movement to interrupt immediately. |
| MemoryGuard + MemoryAssassin | 1.50 s each | Drive both with one clock. Contact at frame 18 (0.60 s), hold through 21 (0.70 s). Strike sound once on crossing frame 18. No combat events or hitboxes. |

Use [OpeningDuel.blend](OpeningDuel.blend) at frame 18 as the alignment reference. Source guard faces Blender +Y. Relative to the guard's **visible** facing, place the assassin 0.292 m to the guard's right and 1.740 m forward at the same height, facing back along the opposite forward vector. Do not aim the models at one another after applying the lateral offset. Use sibling roots, unit scale and consistent model-axis compensation. Rotate the whole pair to stage them across the street. [blocking.json](blocking.json) records the bind-space blade samples and source measurements. The blade axes meet within 0.11 mm in Blender. Check actual rendered contact after Unity import.

## Cloth trial

Use [Unity 6.3 Cloth](https://docs.unity3d.com/6000.3/Documentation/Manual/class-Cloth.html) on the relevant Skinned Mesh Renderer. Start fully pinned, then paint a gradient of Max Distance. These are untested first-pass distances in metres. Assign a few torso and thigh capsules, then test rolling, turning, jumping, waking, respawning and two players together.

| Panel | Pin | First trial |
|---|---|---|
| BackCloak | Upper back and shoulders | Increase toward 0.12 at hem. Test first. |
| Capelet and sash tails | Collar and knot | 0.025 and 0.06 at free edges. |
| Hood | Crown, face opening and neck seam | Up to 0.012 on rear drape only. Keep eyes unobscured. |
| Trousers | Belt, seat, inner thighs and cuffs | Keep skinned by default. The source has 15,559 vertices here. Profile before trialling 0.008 on outer folds or using a lighter mesh. |

The mask and blade must stay fixed to their bones. Replace old hem cubes with optional world-space particles. All cloth simulation, constraints, collision assignments, runtime VFX and controller wiring remain Unity tasks.

## Sources and verification

[echo_guard.blend](echo_guard.blend) contains the editable guard. [OpeningDuel.blend](OpeningDuel.blend) contains both rigs and all four opening actions. Rebuild in the order below from the project root with Blender 4.2. Output files are regenerated. Keep hand edits separate. Running the old guard builder without the opening flag targets live Unity assets.

```text
blender -b --python-exit-code 1 -P Art/Blender/build_echo_guard.py -- --opening
blender -b --python-exit-code 1 -P Art/Blender/OpeningCast/memory.py
blender -b --python-exit-code 1 -P Art/Blender/OpeningCast/verify.py
```

The [test report](checks.json) records Blender FBX re-import checks against the current 65-bone guard. The verifier compares skeleton parentage and rest matrices, skin coverage, clip lengths, motion, wake loop and transition continuity, and contact holds. The source guard uses the project's existing Quaternius base and animations under D28. Keep the existing licence notices with distributed assets.
