# Echo • Awakening from title to first arch

[Visual walkthrough](awakening.html) · [Opening target](escape-01.png) · [Blender assembly](../../../Art/Blender/Awakening/Expansion/AwakeningPopulated.png) · [Next shot](escape-02.png)

**First playtest question** — Can a new player recognise their own guard in the past, follow it through the broken arch and tell a friend what was strange about the village?

Build this in a new Awakening scene. Replace Level01 as the campaign entry. Its layout and encounters have no role in the opening. See the [asset audit and migration checklist](READINESS.md). This brief proposes a playable first room within the existing [30-minute plan](index.html). It ends before the first attack lesson. The guide and all other figures here are harmless. Keep the assassin fragmentary in the next room. No new combat rules, dialogue, quest log or progression.

## What the player experiences

Choose **Begin** on the title screen. Hear a pear hit stone in the dark. The scene fades up on a guard beneath a tree with blossoms on one side and dead fruit on the other. The water alongside the roots hangs in the air. Across the plaza a woman lifts the same bucket twice. A table is being set inside a house whose roof has already fallen in.

The guard gets a hand under them. Across the brass flower, another guard has already stood up. Same hood, torn cloak, broken blade. It runs through the gate. The villagers repeat their chores exactly where they were. This echo is the only one going anywhere.

At the threshold, the guard ahead snaps into a defensive stance. A second blade rings against theirs. The memory cuts out. The path continues into the duel street.

## First frame and cue order

Times below are tuning proposals measured from scene ready, excluding loading. Progress depends on action. Never hold someone in the plaza to fill the earlier three-minute estimate.

| When | Picture and sound | Implementation |
|---|---|---|
| Begin to 0.6 s | One dry impact. Fade from black directly into the gameplay lens. Tree at left, resting guard low left, seal low middle, broken arch above it. | Consume the menu confirm so it cannot swing the sword. Accept movement on the first playable frame. Skip the rise on input. Use idle if a rise clip is unavailable. No camera fly-through. |
| From first visible frame | The previous guard is already readable at the far edge of the seal. Thin suspended water and faint villagers move at the sides. | Ivory translucent guard, intact silhouette, trailing hem, no foot ring. Keep player rings solid. Show only joined players in the HUD. Use the equipped sword for the first build so there is no false pickup. |
| First deliberate movement or 1.5 s idle | A foot scrape and two distinct steps. The past guard runs north. A short wave of loose petals follows. | Start once for the party. Use an in-place jog on a scene-owned path from (0,0,1.5) through (0,0,6) to (0,0,10). Try 5 m/s. Keep the guide visible at the arch if the players catch it. No targets, damage, collision, camera weight or echo charges. |
| If players linger | The carrier resets at the well. The same pear falls again. One Pipback noses the fruit. | Give the west edge a small discovery, the toy hare by the roots. Keep it optional, with no interact icon. Stagger background loops. Keep rising water and memory ribbons outside the path. |
| No progress after 6 s | The guard reforms ahead and repeats only the remaining route. | Use the trailing player's furthest north progress. Restart the timer on meaningful forward progress, not stick noise. After another missed pass, offer a short device-aware movement hint. Hide it on progress. Never require audio, colour, or seeing the first replay. |
| First arrival at arch | Footsteps stop. The echo raises its blade. | If a player runs past the guide, dissolve it into the arch pose immediately. If a partner lags, hold the pose there and repeat a faint approach for the partner. No forced camera cut. |
| Party through arch | A single metal strike. The central street comes into view. | Trigger once after all active players have crossed. For this slice stop at a safe landing with a replayable pose and developer completion flag. The next production beat is the [last duel](escape-02.png). No automatic load of Level01. |

## Why this room is short

[PlayerMovement.asset](../../../Assets/Echo/Config/PlayerMovement.asset) sets top speed to 7 m/s. From (−3,0,−2) to the arch is about 12.4 m, roughly 1.8 seconds at full speed. A player can clear it before a conventional introduction finishes. Design the fastest pass first. A curious player gets extra stories at the edges. If the full opening needs more playtime, give the next stretch a meaningful traversal decision and retest. Avoid stretching this room with locks.

## Spatial contract

Use [the base kit](../../../Art/Blender/Awakening/README.md) and [expansion](../../../Art/Blender/Awakening/Expansion/README.md). Unity metres, Y up, +Z toward the arch. This table takes precedence over earlier suggested spawn and timing notes.

| Element | Unity placement | Treatment |
|---|---|---|
| Plaza | Centre (0,−0.2,0), size (16,0.4,12) | One continuous collider. Keep the flower flush. |
| Tree / P1 | Trunk (−5.48,0,0.8), feet (−3,0,−2) | Trunk capsule only. No collision on blossoms, fruit, petals or animal. Keep canopy clear of P1. |
| P2 | Existing join beside P1, initially about (−1,0,−2) with camera right along +X | The old +3 pose was a composition study. Retain the existing 2 m offset when safe. Validate ground and capsule clearance on both sides, then behind on the path. Never spawn outside rails. |
| Road | Centre (0,−0.2,13), size (4,0.4,14) | Flat from Z 6 to 20. Block shoulders at Z 6 outside the 4 m opening. Mark drops with rubble or low parapets. Keep the house and well islands inaccessible. |
| Crossing | Z 10, inside the path | Record each player's previous and current position. Detect crossing even on a long frame. Treat a join already beyond the line as present. Re-evaluate on leave. A single party event, never a simultaneous pressure plate. |
| Landing | Z 10–20 | Add a visible temporary end at Z 19 for the test. Checkpoint on open paving near Z 12 once everyone clears. Keep the way back open. |

### Camera, values and effects

Start by matching the Blender view at (0,10,−14) looking at (0,0,3.9), around 29° down, 40° vertical FOV at 16:9. Compare with the existing arena's 50° pitch. Use an Awakening-specific offset or framing target so the camera holds the tree and arch on spawn, then advances smoothly as the group leaves the seal. Retain group framing and fixed north. A one-time transform assignment will be overwritten by Cinemachine. Avoid changing the shared Party asset globally.

Test the view with a player at the tree and another at the arch. If the guide is lost, reduce background motion, dim the house and fade obstructing masonry before enlarging the guide. Keep amber and cyan on players. The guard memory moves forward, civilians stay within short loops, and the physical floor has contact shadows. The ghost house has no collision or cast shadow. Use one local pulse of petals. Avoid full-screen flashes, refraction and forced shake. A reduced-motion pass can keep just the moving guard and an arch pose.

## Build order for Claude

1. **Boot and blockout.** Add AwakeningSceneBuilder, SceneNames.Awakening and Begin in TitleMenu. Keep MainMenu first. Replace the Level01 entry in ArenaSceneBuilder.RegisterBuildScenes because it rewrites the whole build list. Verify rerunning MenuSceneBuilder retains Awakening, Arena and Training. Pause restart already reloads the active scene.
2. **Players and lens.** Reuse ArenaSceneBuilder.CreatePartyCameraAndHud where practical, PlayerJoinManager and SharedCameraRig. Inspect PartyConfig and safe join placement near the narrow road. Drive input through each player's own source. Only the real players belong in the camera group. Check one- and two-player framing before decoration.
3. **Guide.** Reuse the EchoGuard visual rig and jog. Check the existing EchoGlow shader. A non-interactive visual actor can share the look of the combat ghost without running the planted-echo recorder. Keep timing and per-player crossing state in a plain C# class, settings in an Awakening ScriptableObject and scene references wired by the builder. Use scaled gameplay time. Pause freezes the demonstration. A fall before completion clears that player's crossing and re-arms their guide. Restart clears all progress. Joining after completion never resets it.
4. **Dress in passes.** Import AwakeningLayout.fbx once, then Expansion/Scenery.fbx aligned at identity. Check tree left, cart right and a 2 m flagstone. Start with carrier, merchant and one foraging Pipback. Add remaining villagers, Bellwing, water and distant architecture only after the guide is easy to follow. Actor paths, URP transparency, sound and the waking pose need Unity work. The Blender preview contains no playable controllers.
5. **Stop and test.** Deliver a playable title-to-arch build, screenshots of first control and split party, and a short capture of the replay and retry. Keep the broader duel tutorial separate.

## Playtest before expanding

| Test | Pass condition |
|---|---|
| Hold forward from start, then try a roll | Immediate control. No lost event, invisible barrier at the arch or replay behind the leader. |
| Stand still for two passes with sound off | Movement cue remains legible, a hint appears, no automatic completion. |
| One explores the tree while the other crosses | Both remain visible. No premature transition. Waiting player can walk back. |
| Join at each path edge, pause, disconnect and retry | No spawn in void, no duplicate guide, no deadlock. Check solo after a leave. |
| EditMode and PlayMode | Test timeout, fast crossing, join, leave, fall and one-shot completion in plain C#. Smoke-test menu load, pause restart, camera and floor in PlayMode. |
| Fresh eyes | Give no directions. Record first movement, wrong turns, time to arch and who players thought the runner was. Ask “What would you do next?” and “What was repeating?” Compare first with effects off, then on. |

## Research behind these choices

- Richard Lemarchand's GDC talk [Attention, Not Immersion](https://media.gdcvault.com/gdc2012/slides/Design%20Track/Lemarchand_Richard_Design_Attention_Not_Immersion.pdf#page=79) analyses how Journey introduces a nearby hill before the mountain. In Echo the arch is the immediate goal. Save the much larger Lost Valley reveal for the fractured bridge.
- Sucker Punch describes making wind particles convey direction in [How stunning visual effects bring Ghost of Tsushima to life](https://blog.playstation.com/2021/01/12/how-stunning-visual-effects-bring-ghost-of-tsushima-to-life/). Here the guard carries the instruction and petals reinforce the same direction.
- The Level Design Book cautions against assuming [composition](https://book.leveldesignbook.com/process/blockout/massing/composition) will reliably steer attention and recommends testing [metrics](https://book.leveldesignbook.com/process/blockout/metrics) in motion. Judge the arch with a moving shared camera and test the two-second sprint.
- Game Accessibility Guidelines recommends [interactive tutorials](https://gameaccessibilityguidelines.com/include-interactive-tutorials/) and [replayable instructions](https://gameaccessibilityguidelines.com/allow-all-narrative-and-instructions-to-be-replayed/). Let people try movement immediately and recover a missed demonstration.

The coordinates come from the local kit and project. Cue timings, sound, staging and acceptance checks are design proposals awaiting playtesting.
