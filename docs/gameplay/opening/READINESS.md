# Awakening • What is ready to build?

[New guard, mask, cloth panels, assassin and paired animation handoff](../../../Art/Blender/OpeningCast/README.md). The source inventory script below covers the environment and current live player. Use the separate OpeningCast verifier for staged candidates.

Scope is [Begin through the arch](AWAKENING.md). The campaign starts in the Tangle. Use [the target frame](escape-01.png) for art direction and the [actual assembled environment](../../../Art/Blender/Awakening/Expansion/AwakeningPopulated.png) for placement. Run `python docs/gameplay/opening/check_assets.py` from the project root to repeat the source check. Presence alone cannot establish that something works in a build.

| Deliverable | Evidence at audit | Owner and next check |
|---|---|---|
| Plaza, props and Tangle | 20 base and 33 extra modules plus two assembled FBXs under Art/Blender/Awakening | Unity imports both layouts once. Check metre scale, tree left, arch ahead, collision and both camera extremes. |
| Seven civilians, Pipback and Bellwing | Nine FBXs with in-place motion under Expansion/Actors | Unity applies materials, path movement and staggered loops. Place the carrier, merchant and Pipback first. |
| Playable guard | Player.prefab references EchoGuard.fbx. Existing controller handles locomotion and combat. | Use one skeleton for both players. Compare cloak, hood, sword and hands against the v2 study at gameplay size. Preserve attachment points, clip timing and hierarchy if revising the skin. |
| Kneeling and standing | WakeHold and WakeRise are exported on the game rig. | Wire interruptible Unity states. Check the sword grip, feet and knees. Keep the sword equipped. |
| Past guard | EchoGhost.prefab shares the model. EchoGhost.cs also replays sword hits. | Unity creates a visual-only guide with jog, hold and fade. No input, charge cost, hit registration, player ring or camera membership. Check that its path is legible in grayscale and co-op. |
| Assassin and duel | Staged faceless model and paired strike and deflect clips. | For [the duel](escape-02.png), verify placement, contact and silhouette on a shared clock in Unity. No damage. |
| Effects, sound, startup | No Awakening scene or WAV/OGG/MP3 files under Assets at audit. | Unity wires menu, camera, replay, safe joining, checkpoint, ghost materials and effects. Source or create pear impact, footsteps, water, village loop and blade contact before presentation review. |

## Retiring Level01

The old map has no required story or visual content. Switch the menu, SceneNames and generated build list to Awakening. Keep Arena and Training. Update the following together before removing obsolete dependencies.

- **ProjectSetupTests and MenuTests** check exact scene names, build order, loading and restart. Point them at the new entry and the intended scene list.
- **LevelGeometryTests** depends on old step and jump constants. Replace those assertions with checks against the new playable surfaces where relevant.
- **LevelTests** directly loads Level01. Move useful fall and checkpoint checks to suitable test setups. Use small dedicated test setups for the ambush and boss gate if those systems remain. Do not import those encounters into the plaza to satisfy old tests.
- Check builder commands in CLAUDE.md and remaining references to LevelSceneBuilder before retiring that builder. Verify menu regeneration, EditMode and PlayMode tests. Removing old files is separate from switching the campaign entry.

## Acceptance checklist

- [ ] Begin opens the Tangle in an actual build. Restart works. Both layout roots appear only once.
- [ ] Capture solo and co-op at spawn, the arch, and maximum separation. Players stay visible and distinguishable from the guide at every tested distance.
- [ ] Immediate movement, waiting for a repeat, rolling ahead, late join near the edge, leave and retry all work. No tutorial actor causes damage.
- [ ] A fresh player follows the guard without coaching. Ask who they thought it was and what was repeating.
- [ ] Before showing the finished opening, review the rise, ghost shader, sound and transition. Before expanding into combat, check paired sword contact and whether the assassin stays unrecognisable.
