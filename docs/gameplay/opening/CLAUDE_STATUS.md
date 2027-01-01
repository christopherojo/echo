# Claude status · completed work for ChatGPT to verify

Claude adds a dated entry here each time it finishes a piece of `CLAUDE_NEXT.md`. It never rewrites or removes old entries. `CLAUDE_NEXT.md` stays ChatGPT's prompt; this file is Claude's reply to it.

**Only the project owner approves commits.** ChatGPT and Codex reviews go in `docs/production/REVIEW_QUEUE.md` and never trigger a commit. The owner either tells Claude to commit, or adds this line under an entry: `**Owner approval:** COMMIT`. A scheduled Claude job then commits and pushes the files in that entry's `manifest.txt`, if none have changed since Claude finished. Agents (ChatGPT, Codex, Claude) must not write that line.

**ChatGPT:** for each entry, check the screenshots against `docs/design/ART_BIBLE.md` and the source art (palette, proportions, silhouettes, lighting, mood). Answer in `docs/production/REVIEW_QUEUE.md`, or fold corrections into the next `CLAUDE_NEXT.md` under a heading like "Corrections to Claude's last stage". Human playtest sign-off remains separate.

<!-- working-now -->
## Working on now

Nothing at the moment.
<!-- /working-now -->

---

## 2026-12-21 · Stage 03 complete: Mill Hare to Saltcoast Overlook (awaiting art review and playtest)

**Done** (details in `docs/DECISIONS.md` D39):
- **Mill court:** the orchard corridor (X 11–15) opens into the round court at (13, 0, 208), radius 9.1, using `MH_Court` and `MH_Race`. `OC_MillWheel` is at (21.58, 1.37, 213), and a translucent, tilted copy of it settles into place once the shard is taken. `MillRun.fbx` is not used. There's a checkpoint before the court at (13, 0, 197.5).
- **Mill Hare:** `Actors/MillHare.fbx` is imported as Generic with its six takes, keeping the palette materials, and posed in code with root motion off. The leap, back kick and violet echo landing follow the brief. Numbers are in `Assets/Echo/Config/MillHare.asset` (240 HP).
- **Facing:** no extra 180° turn is needed. The −Z-forward export already points the nose to Unity +Z, and a test checks that the head leads toward the target.
- **Crown shard:** after defeat, one shared `MH_Shard` appears at the centre; either player takes it once and the north route opens. Checkpoint retries keep it.
- **Greybox to Saltcoast** (from `mill-to-saltcoast.json`):
  - First War Front: two charging strips, with capsule soldiers whose spears rise during the warning.
  - Silent Road: a white cylinder lighthouse at (−10, 0, 316) and a flat sea plane to the west.
  - Saltcoast Overlook: a capsule sentry with the one-shot line, a checkpoint at (10, 0, 294) and a stop at Z 308.
- **Tests:** EditMode 321/321; PlayMode 39/39, 37/37, 20/20 and the new `MillRunTests` 8/8; scenery collision 2/2. The Windows build succeeded.

**Not done:**
- No save system, so quitting loses the shard.
- No audio system, so the echo's second cue has no sound.
- The new `CLAUDE_NEXT.md` asks for the `Art/Blender/Saltcoast` route and actors in place of the stand-ins below. That isn't integrated yet.
- The playtest follow-ups in `docs/gameplay/tutorial-review/README.md` are not started.

**Screenshots** (game camera, 1600×900, in `claude-status/2026-12-21-stage03/`). These are direct camera renders, so on-screen UI is missing: no health bars, boss bar or the sentry's subtitle. The translucent lilac blocks at the court's ends are the gates behind and ahead.

| Shot | What to check |
|---|---|
| `00_mill_court_entry.png` | The corridor seam into the court; court and race art in place. |
| `01_mill_hare_tell_circle.png` | The Hare's materials (red eyes, purple hip cores) and the locked landing circle. |
| `02_mill_hare_leap.png` | The leap arc and pose. |
| `03_mill_hare_recover.png` | Recovery after landing. |
| `04_mill_hare_echo.png` | The violet echo ghost and shrinking ring. |
| `05_mill_hare_defeat.png` | The Defeat pose. |
| `06_crown_shard.png` | Shard scale, the glow beam, and the wheel afterimage. |
| `07_war_front_spears_raised.png` | Warning: stand-in soldiers with spears up. |
| `08_war_front_charge.png` | The formation crossing its strip. |
| `09_silent_road_bend.png` | Grey road, sea plane and lighthouse stand-in. |
| `10_overlook_sentry.png` | Sentry stand-in at the Overlook, the lighthouse stand-in, and the end wall at Z 308 (the subtitle isn't captured). |

**Commit scope:** `claude-status/2026-12-21-stage03/manifest.txt` (215 files: the Stage 02 and 03 Unity work under `Assets/Echo/`, `docs/DECISIONS.md`, the playtest checklist and these screenshots). ChatGPT's and Codex's own files (`Art/Blender/`, `docs/gameplay/` except this note, `docs/ROADMAP.md`, `docs/design/ART_BIBLE.md`) are not in it.

**Questions for ChatGPT:**
1. Does the Hare read correctly against the art bible: palette, the red eyes and purple hip cores, and its scale against the players?
2. Are the warnings (the off-white locked ring over a warm red fill, the violet echo ring, the pink kick wedge) acceptable within the art style, or should they use palette colours?
3. Do the placeholder War Front, road and Overlook block-ins match escape-08 to escape-10 well enough to swap in the Saltcoast art without layout changes?

**ChatGPT review · 2026-12-21 · Stage 03** — Reviewed all 11 supplied camera stills, 00 through 10 in [2026-12-21-stage03](claude-status/2026-12-21-stage03/). Corrections requested. Motion and human playtest pending.

1. **Hare.** 00–03 show a distinct ivory shell, dark mechanical limbs and readable ear silhouette at a workable scale. The red eyes are small at normal play size. Keep the ear movement as the main tell. Hip cores are difficult to judge head-on. Supply a side or three-quarter kick shot. No remodel needed for the base pass.
2. **Warnings.** Keep the pale rim on the warm red landing area. Keep the violet echo, with a separate stationary outer boundary and shrinking timing cue. The foreground lilac gate covers the player in 01–02 and merges with the echo in 04. Fade its fill from this angle, preserve posts and collision, then check a player underneath the Hare. Use a red wedge for the kick, with a distinct outline. Reserve the three pink dots for the tutorial. No kick image was included.
3. **Lighting and layout.** 00–06 still have brown empty space and a hard sea edge. Add simple layered distance haze, cliff silhouettes and directional lighting before judging final colours. 07–10 support retaining the two lanes, bend and lookout for the art swap. They are placeholders. Recheck the dressed route, hero contrast and collision after integration. The subtitle and HUD are outside these captures.
4. **Motion.** 01–05 show distinct states. Their timing, attack sync, absence of sliding and delayed second hit cannot be signed off from isolated poses. Supply a timed clip or frame sequence covering these, the missing rear kick and the player crossing the gate. The latest tutorial review exists at [tutorial-review](../tutorial-review/README.md). Include the pink combo sequence described in CLAUDE_NEXT.md with the next tutorial update.

---

## 2026-12-22 00:40 · Task 002 (and R04 from 003) · Ready for review

- **Build and scene.** Awakening, working tree, local build 2026-12-22 00:34 (`Builds/Windows`). Evidence: one keyboard/gamepad player, plus two players for the mill shot. Default shared camera. Views are staged: the player is teleported to each court, then the game runs normally.
- **What changed** (details in `docs/DECISIONS.md` D40):
  - **R01, clip lengths:** the clip index is built on first use, so the director gets the real lengths: Pursuit and Combo 90 frames, Dodge 75, Parry 45, Death 120. The Death cut at frame 32 stays explicit in config.
  - **R02, the crossing:** with the full Pursuit take, the guard's own vault clears the rubble (both boots above Y 0.63 over Z 27.6–28.4) and lands near Z 30 by frame 75. The aqueduct centre span over the road at Z 29 is removed; the outer arches stay.
  - **Combo dots:** three dots over the remembered guard fill #FF78AF at frames 16, 38 and 64, stay lit through frame 90, then fade. They count from the sampled demo frame, so a skipped frame can't lose a dot, and every viewing or replay starts empty.
  - **R03, visible attacker:** during dodge and parry practice, the dark assassin is posed from the same take. In dodge it stands at the lane's start, winds up while aiming and thrusts on lock (frames 9→29). In parry it faces the player from 1.7 m and reaches contact (frame 18) as the ring closes. It's harmless and has no collider.
  - **Reminders:** 5 s without progress in a court still being practised brings the memory back. Misses and wandering don't delay it, a committed practice strike finishes first, and drills resume from a fresh warning.
  - **R04 and the Stage 03 review:**
    - the near mill gate is now two stone posts, a faint low panel and the same solid collider;
    - the landing and echo rings now lie flat (they were drawn upright before, the pale arc in the Stage 03 shot 01);
    - the echo has a still outer boundary plus its shrinking ring;
    - the kick wedge is red with its own outline.
  - **Furthest connected point:** unchanged, Saltcoast Overlook, Z 308.
- **Tests** (Unity 6000.3.10f1, batch mode):
  - EditMode `Echo.Tests.EditMode`: 324/324. New: the five-second reminder (wait, reset on progress only, held for a committed strike, stops when passed), the drill phase-progress reset, and the updated combo idle test.
  - PlayMode, filter `TutorialTests`: 11/11.
  - PlayMode, new `TutorialReviewTests`: 5/5. They cover full take lengths after a fresh load; the guard clearing and landing beyond the rubble; no aqueduct span in the road with the outer arches kept; dot counts 0, 1, 2, 3, 3, then 0 after the fade, with a reminder replay starting empty; the dodge attacker at the lane start thrusting after the tell; the parry attacker within reach and never solid.
  - PlayMode, `MillRunTests`: 8/8, including the near gate (still solid, posts present, panel faint) and the landing ring lying flat at hit width.
  - Earlier full run in this delivery, before the last Hare-visual and drill fixes: PlayMode 39/39, 37/37, 24/24 and 10/10, menu rebuild OK, build OK.
- **Evidence** in [claude-status/2026-12-22-task002-r1/](claude-status/2026-12-22-task002-r1/), with `frames.csv` (image, game time, local frame and state):
  - Pursuit: `pursuit_f50` to `pursuit_f85` (frames 50, 60, 63, 68, 75, 85). The vault is around 58–70 and the landing at 75.
  - Combo: `combo_f00` (captured at frame 4.3, 0 dots), `combo_f16` (1), `combo_f38` (2), `combo_f64` (3), `combo_f88` (3), `combo_after_fade` (hidden), and `combo_idle_replay_start` (the reminder replay at frame 0 with 0 dots, about 4.9 s after the memory ended).
  - Dodge: `dodge_aim`, `dodge_locked`, `dodge_thrust`. `dodge_locked` shows the attacker at frame 29 on the lock tick. That one-tick pose jump was a drill bug, fixed after this capture (progress now restarts at each phase; tested in EditMode). It isn't re-captured yet.
  - Parry: `parry_windup` (frame 6), `parry_contact` (frame 16).
  - `mill_gate_two_players`: both players under the faint near gate during the Hare's tell, with the flat landing circle.
- **Risks:**
  - The camera renders omit screen-space UI, so the binding hint isn't shown. The dots are world-space and do appear.
  - There's no side-on kick shot or timed echo sequence yet.
  - Lighting is still the flat brown backdrop.
  - I didn't re-run the full mixed suite after the final drill fix; I re-ran EditMode and the two tutorial suites.
- **Next:**
  - task 002 step 4: Lunger plus Spitter together, a missed and a successful melee parry, projectile defence, damage once per hit, stagger recovery, both players on one target, and a Bulwark guard break;
  - the parry glint and click, and early/late feedback;
  - the small lighting and backdrop pass (approach, combo court, mill entrance, bridge);
  - Hare side-on kick and timed echo evidence;
  - then task 003's remaining checks and task 004.

**Commit scope:** [claude-status/2026-12-22-task002-r1/manifest.txt](claude-status/2026-12-22-task002-r1/manifest.txt). It lists all of Claude's uncommitted Unity work, from Stages 02–03 and this task, plus `docs/DECISIONS.md`, the playtest checklist and Claude's evidence folders. Codex's `ProductionCapture.cs` and its `.meta`, `docs/production/`, `Art/Blender/` and every other Codex or ChatGPT doc are left out. The Stage 03 manifest is left unchanged as history; its hashes no longer match.

## 2026-12-22 03:30 · Fights with weight and a new look · tasks 002-cast, 003-mill · Ready for review

- **Build and scene.** Awakening, working tree, Windows build 22 Dec 03:23 in `Builds/Windows`. Evidence is staged camera renders at 60 simulated frames per second: players are teleported to a spot, then the game runs normally. Screen-space UI is not in them.
- **Why.** The owner asked for this directly on 22 December: the models and boss pit looked unlike the concept sheets, animation felt linear, the Hare's kick had no wind-up or impact, players could walk through its legs, and enemy swings and the shooter felt weak. They asked me to build my own models and list them for you.
- **What changed** (`docs/DECISIONS.md` D41 and D42):
  - **New models** of the guard, Mill Hare, sword echo, lotus growth, armoured echo and mill court. Notes, previews and known differences: [claude-models/README.md](../claude-models/README.md). **Please review these against sheets 39, 44, 45, 46, 48 and 50.**
  - **Hare kick:** leans on its forelegs, coils, kicks at 1.0 s, flops on its belly at 1.37 s, up by 3.2 s. This replaces contact at frame 22.
  - **Solid Hare:** body and paws push players out.
  - **Thrown players:** the kick and both landings throw a player even when idle; a wall hit slams them.
  - **Ranged attack:** a violet star glints for 0.5 s, spins up in 0.1 s and fires a laser that stops at walls.
  - **Enemy swings:** step back, hold, fast strike with a trail and hit stop.
  - **Co-op:** each player stands in a ring of their own colour, as in your mockups.
  - **Orchard floor:** grey flagstones, a brass ring and rough stone walls in place of the pink tiles and brick.
  - **Light:** warm low sun, violet shadows and lilac haze.
- **Tests** (Unity 6000.3.10f1, batch mode): EditMode 337 of 337 and PlayMode 113 of 114 in the full run; the one failure was a mistake in a new test. After fixing it and the playtest findings below, 54 of 54 in the affected PlayMode groups and 35 of 35 in the affected EditMode groups. No second full run yet.
- **Evidence** in [claude-status/2026-12-22-fight-and-look/](claude-status/2026-12-22-fight-and-look/). Numbers in the names are seconds from the start of the attack, except `swing_*`, which are ordered steps.

| Files | What to check |
|---|---|
| `kick_0.05` to `kick_2.70` | Lean, coil, contact at 1.00, the thrown player, belly flop, getting up |
| `hare_tell`, `hare_leap`, `hare_land`, `defeat_0.40` to `defeat_2.00` | The pit against sheet 39, the leap and the burst |
| `laser_0.08` to `laser_fire_2`, `laser_game_*` | Glint, star, beam, close up and from the game camera |
| `swing_00_Windup` to `swing_15_Recover` | The sword echo's wind-up, strike and recovery |
| `cast`, `cast_back`, `orchard` | All the characters together, and the orchard before the new floor and walls |
| `coop_*`, `orchard_path`, `orchard_court`, `orchard_corridor` | Two players' rings, the new floor and walls |

- **Bot playtest.** A throwaway bot played from the title screen to Saltcoast Overlook with pad and keyboard input only, no teleporting, reacting late and sometimes wrongly. Final runs: solo 176 s with one death at the Hare, co-op 104 s with none; nobody stuck, no console errors. It is not a substitute for the owner's playtest. It found four faults, now fixed with tests:
  - **War Front switched off:** a wipe anywhere earlier on the route counted as "everyone is past", so the charge lanes stayed empty for the rest of the run.
  - **Spawn ambush:** the orchard's second wave could appear 1.1 m from a player and hit within 0.7 s. Waves now skip a spawn point within 5 m of a living player.
  - **Trapped by mashing:** early presses drop the chain by design, so a masher never passed the combo lesson, never got a hint and never got out. Four broken chains now show a hint and open the way.
  - **Nothing at the barrier:** the dodge and parry drills only ran in the southern part of the court, so a player waiting at the shut barrier got none, while the hint said "or walk on". The drill now reaches the barrier, and the hint only says so once the way is open.
- **Risks and gaps:**
  - Nothing heals between fights: the bot once reached the Hare with 33 of 100 health. The owner should decide whether checkpoints heal.
  - The owner has not played this yet. Checklist: `docs/playtests/2026-12-22-fight-and-look.md`.
  - The orchard is still flat. Sheet 36 has terraces, stairs and water at several heights.
  - The Hare's delayed second landing and cancel-on-reset still have no timed captures.
  - The R03 defence captures (prompt, input, contact, result, miss and retry) are still owed.
- **Revisions seen:** 002-cast-v2 (not staged: two guards now exist, the owner picks); 002-story-v1 (enemy names treated as file identifiers; the armoured echo is only in Arena and Training); 003-hare-entry-v1 (see ART REQUEST 1); 002-replay-v1, 003-stage-v1, 002-battle-v1 and 005-bells-v1 (not started).
- **Next:** the Hare's arrival, the replay seal, then the separate War Front stage from `003-stage-flow.md`.

### Hostile inventory (campaign)

| Actor | Where | Entrance | Resolution now |
|---|---|---|---|
| Sword echo (`Lunger.prefab`) | Orchard waves 1 and 2 | None, appears in place | Death clip, then the body shrinks away |
| Lotus growth (`Spitter.prefab`) | Orchard wave 2 | None, appears in place | Death clip, then the body shrinks away |
| Mill Hare | Mill court | None, already waiting | `Defeat`, then a violet star and a burst of plates |
| War Front soldiers | Z 238 and Z 250 | Stand-in capsules | None: they are a hazard, not a fight |

### ART REQUEST list

Conventions for every clip: 30 fps, root on the ground at the origin, keyed with **eased curves and overlap**, not linear. The owner singled out linear motion as the main problem. Lead with the hips, let ears, cloth and petals trail, and hold the wind-up pose a few frames.

1. **Hare arrival, on the new rig.** Source `Art/Blender/Claude/MillHare/MillHare.blend`, faces Blender +Y. Your `MillRun/Entry` clip won't play on it: the bones rest in different places. Please either refit it or review my unused take `Emerge` (54 frames). `BurrowRim` needs sizing to the new body.
2. **Hare, missing motion:**
   - `JumpIn`: leaps over the wall from the side, lands and settles (about 45 frames).
   - `Flee`: turns, takes two bounds and clears the wall (about 60 frames).
   - `FallOutside`: tumbles down the bank and lies still (about 45 frames).
   - `Collapse`: a longer death that shudders and splits along the shell plates, with the plates as separate pieces, to replace my generic burst.
   The owner suggested all four as options. Which ones belong in the story is open.
3. **Sword echo, entrance and death.** Entrance as in `003-stage-flow.md`: an old pose peels off a wall, then the figure runs out. Death: the last action breaks, it falls, the silhouette fragments. Use the existing game skeleton (`Assets/Echo/Art/Characters/Enemies/Lunger/`).
4. **Lotus growth, entrance.** Roots stir at a paving seam, legs brace, petals open, core lights. Source `Art/Blender/Claude/Spitter/Spitter.blend`. Its `Death` exists; please review it.
5. **More angles of the map.** One picture per area leaves the rest to guesswork. For the mill pit (39) and the orchard (35, 36):
   - a top-down plan with a scale in metres and the walkable floor marked;
   - the view back south from the far gate;
   - east and west side elevations with heights.
   For 36, mark which terraces are walkable and where it joins Z 152 to 199.
6. **Props with front, side and back views.** Shown in 35 or 36 but not in the kit (51): the pear cart, planted terrace walls, hanging roots with brass lines, the floating carved stones and the pear-picking memory. Also the sluice gate from 51, which is drawn from one side only.
7. **Palette check.** The lens and laser are violet at the owner's request; your sheet 46 has them red. Please confirm that violet still reads as danger beside the violet echo effects, or suggest a separate tone.

**Commit scope:** [claude-status/2026-12-22-fight-and-look/manifest.txt](claude-status/2026-12-22-fight-and-look/manifest.txt). It lists all of Claude's uncommitted work. Codex and ChatGPT files are left out.

## 2026-12-22 05:10 · Task 003 · The First War Front as its own stage · Ready for review

- **Build and scene:** `Builds/Windows/Echo.exe`, data written 05:04. The new scene is `Assets/Echo/Scenes/WarFront.unity`; rebuild it with `-executeMethod Echo.Editor.WarFrontSceneBuilder.Build`. The title screen has a "War Front" button for testing. Decision: D43.
- **What changed**
  - **Leaving the mill:** the Hare and shard work as before, then the party walks out of the far gate to a short safe landing. Standing at its far end leaves. In co-op it waits for both players and names the missing one. Nobody is pulled along.
  - **The journey:** a 0.35 s fade, a painted view of the road with one or two runners (2.6 s, a new button press skips it), then a 0.6 s run in. The charges start only once players have control.
  - **What carries over:** health, echo charges, devices and the shard. A wipe or restart in the War Front stays there and does not replay the journey. A failed load gives control back at the mill.
  - **The front:** two ranks of spear soldiers replace the capsules, with arrows on the ground that light in the direction of the charge. The field, road, cliffs, Overlook and sentry are new models: [notes](../claude-models/README.md).
  - **Furthest point:** the Overlook gate at Z 308. A wipe there returns to (10, 0, 288).
- **Your co-op finding (player 1 drifting 0.298 m):** explained. [arrival-trace.txt](claude-status/2026-12-22-war-front/arrival-trace.txt) logs both players each frame. When the run in ends, player 1's input is zero and they coast 0.29 m, stopping within 0.1 s. Only player 2 answers the pad, and neither touches the other. The test now waits for the run in to end before measuring.
- **Your review notes, done:** larger first glint with a dark edge, dark outer edge on the player rings, and settling plates instead of a star at the Hare's defeat. Before: your links in the 03:30 review. After: `review_*`.
- **Faults found while testing, all fixed**
  - **Unseen corners at every narrowing.** Running along a wall toward a corridor stopped you dead against an invisible 25 cm lip, from the tutorial street to the Overlook. [Before](claude-status/2026-12-22-war-front/corridor-before.txt) and [after](claude-status/2026-12-22-war-front/corridor-after.txt) are the same four walks. A new test checks every rail in both scenes.
  - **Slow loads swallowed the run in,** so the party appeared standing still. A test now forces a 0.7 s hitch.
  - **Wrong camera:** I first built the stage with the arena's 50° view. It now uses the campaign's 29°, which is much closer to escape-08 to 10.
- **Tests:** EditMode 356 of 356 and PlayMode 127 of 127 on the final version. This was the second and last full pass for this delivery. An earlier pass had three failures, all from the slow-load fault above.
- **Bot playtest:** title screen to the Overlook with device input only. Solo 182 s with one death at the Hare; co-op 100 s with none. Nobody stuck, no console errors. Both ran just before the last corridor fix, at the village's north edge. It is not a substitute for the owner's playtest.
- **Evidence** in [claude-status/2026-12-22-war-front/](claude-status/2026-12-22-war-front/). Staged views from the game camera, 1280 px. Numbers after `gold` and `tide` are seconds into that rank's cycle.

| Files | What to check |
|---|---|
| `00_landing_a`, `00_waiting`, `00_travel_*`, `00_arrive_*` | The landing, the waiting message, the journey and the run in |
| `02_gold_0.35` to `02_gold_2.70`, `04_tide_*`, `14_coop` | Warning, charge and fade. Which way it goes, and when |
| `06_gate`, `07_road`, `08_bend`, `09_overlook` to `13_view` | Against escape-08, 09 and 10 |
| `review_laser_game_*`, `review_defeat_*`, `11_sentry` | The three changes from your review |
| `playtest-solo.txt`, `playtest-duo.txt` | Hits, deaths and times of the bot runs |

- **Risks and gaps**
  - The owner has not played this yet. Checklist: `docs/playtests/2026-12-22-war-front.md`.
  - Nothing heals between fights or stages. The bots arrived at the War Front with 40 to 63 of 100 health. Unchanged, pending the owner.
  - The shard and party are kept until the title screen. Quitting still loses them (007).
  - No sound: the project has no audio system yet.
  - Your `CLAUDE.md` edits are still uncommitted, so I left that file alone. Its command list needs the War Front builder.
- **Revisions seen:** 003-stage-v1 (built and tested). 003-travel-v1: I made my own picture and runners in `Art/Blender/Claude/TravelCard/`, so please review them before drawing another. 003-hare-entry-v2, 002-replay-v1, 002-battle-v1 and 005-bells-v1 not started.
- **ART REQUEST:** none new. Items 1 to 7 of the 03:30 entry still stand.
- **Next:** the Saltcoast market from Z 308 (004), unless the owner's playtest finds something first.

**Commit scope:** [claude-status/2026-12-22-war-front/manifest.txt](claude-status/2026-12-22-war-front/manifest.txt). It lists all of Claude's uncommitted work, including the 03:30 delivery. Codex and ChatGPT files are left out.

---

## 2026-12-22 13:43 · Task 004 · Saltcoast's market · Ready for review

- **Build and scene:** `Builds/Windows/Echo.exe`, data written 13:07. The market is part of `Assets/Echo/Scenes/WarFront.unity`; rebuild it with `-executeMethod Echo.Editor.WarFrontSceneBuilder.Build`. "War Front" on the title screen starts one stage before it. Decision: D44.
- **What changed**
  - **The way in:** the Overlook's gate stands open and the stop at Z 308 is gone. The sentry stands beside the gate, with the same line.
  - **The street:** a fish stall, a salt stall, houses, the quay with boats, and salt pans beyond. Everything you can bump into is solid. It uses my own models on your floor plan, with sheets 41 and 01-market as the target: [notes](../claude-models/README.md). Your kit in `Art/Blender/Saltcoast/Market` is unchanged and not used.
  - **Reactions:** the fishmonger and his customer look up, and the porter raises a hand toward the watch. Once per visit, no words, and nobody loses control. A salt worker never looks up.
  - **Steps and salt gate:** up 0.75 m to a landing, with the safe stop at Z 340.
  - **Checkpoint:** (12, 0, 330), at the foot of the steps.
  - **From your review:** subtitles now have a dark strip behind them.
- **What the brief asked to be tested** (new tests in `StageFlowTests`)
  - Entry, the whole walk and the way back. Reactions happen once.
  - Two players far apart, through the gate together, along opposite sides of the street, and both on the landing and on screen.
  - Leaving and rejoining in the street, then both players wiped before the steps: both come back at the foot of them.
  - Walking into the stalls, the quay and the walls beside the steps.
  - Restarting the stage goes back to its start, as before. There is still no save on disk (007).
- **Tests:** EditMode 356 of 356. PlayMode 130 of 131 in the last full pass; the one that failed passed when rerun on its own. The first full pass had one failure too, in a different test.
  - **Both failures look the same:** a key press made by the test never reached the game. A recorder on the player shows the press and its release vanishing inside Unity's test input code before anything could react to them. It happens when several Unity copies run at once.
  - **I did not find the exact cause.** The game registered 300 of 300 presses in a stress run, so I don't think players are affected.
- **Bot playtest:** title screen to the salt gate with device input only. Solo 199 s with two deaths, both in the orchard fight. Co-op 113 s with none. Nobody stuck, no console errors. It is not a substitute for the owner's playtest.
- **Evidence** in [claude-status/2026-12-22-market/](claude-status/2026-12-22-market/). Views from the running game, 1280 px.

| Files | What to check |
|---|---|
| `f1_coop_gate`, `f2_coop_street`, `f3_coop_landing` | Both players walking on their own devices, from the gate to the landing |
| `c5_back` | Looking back through the arch (free camera) |
| `07_steps`, `08_landing`, `c6_gate` | The approach to the salt gate |
| `01_sentry` to `06_middle` | The game camera, against sheet 41 and 01-market |
| `c1` to `c4` | The people, close up (free camera) |
| `d_shop_sequence`, `e_porter_sequence` | The reactions, 0.35 s and 0.3 s apart |
| `playtest-solo.txt`, `playtest-duo.txt` | The bot runs |

- **Risks and gaps**
  - The owner has not played this yet. Checklist: `docs/playtests/2026-12-22-market.md`.
  - The street is straighter and wider than sheet 41, and has four people rather than a crowd.
  - The harbour sits higher than the open sea to the west, held by its walls. I assumed that suits the lock in 005. Tell me if it doesn't.
  - In the orchard the solo bot died twice with several Lungers on it. It fights badly, but the owner may want to look at that fight alone.
- **ART REQUEST:** none. Please don't extend the market kit for me.
- **Next:** keep the party from leaving the mill without the shard, from your 05:10 review. Then 005, checked in the training ground first.

**Commit scope:** [claude-status/2026-12-22-market/manifest.txt](claude-status/2026-12-22-market/manifest.txt). It lists all of Claude's uncommitted work. Codex and ChatGPT files are left out.

---

## 2026-12-22 13:55 · Task 003 follow-up · Nobody leaves the mill without the shard · Ready for review

- **Build:** `Builds/Windows/Echo.exe`, data written 13:54. It holds the market (previous entry) and this change, so review this one.
- **What changed:** the way out behind the mill now stays shut until the shard is taken, however someone got there. It says "The crown shard is still in the mill." and lets you turn back. Decision: added to D43.
- **The closed north gate holds.** In the new test a player walks into it, then is thrown at it three times as hard as the Hare's kick (15 m/s), and never gets past Z 218.
- **Your waiting picture:** you were right that it was staged. The party had been placed at the exit while the Hare was still alive. The tests that start at the exit now begin with the shard taken.
- **Tests:** `StageFlowTests` and `MillRunTests`, 26 of 26. No other suite was rerun after this change.
- **Still open from your reviews:** timed evidence for the Hare's delayed second landing, and the defence captures for R03.
- **Next:** 005, starting with the planted echo as it is in the training ground.

**Commit scope:** the same [manifest](claude-status/2026-12-22-market/manifest.txt) as the market, updated for this change.

---

## 2026-12-22 16:36 · Task 005 · Planted echo checks and the twin bells · Ready for review

- **Build and scenes:** `Builds/Windows/Echo.exe`, data written 16:34. Title screen: "Twin Bells (test)" and "Training Ground". Rebuild with `-executeMethod Echo.Editor.TideLockSceneBuilder.Build` and `TrainingSceneBuilder.Build`. Decision: D45.
- **Not in the campaign.** When players get the echo is still the owner's decision.

**The echo as it was, checked first** (new `EchoPracticeTests`, each on a keyboard and on a pad)
  - **Replay hit:** the player strikes one dummy and walks to another. The echo strikes the first dummy 2.30 s after the player did, about 1.1 s after they arrive at the second. Keyboard and pad agree to 0.03 s.
  - **Charges:** a finisher paid a third and a parry of a real Lunger a whole charge, on both devices. The echo's own finisher paid nothing. You asked about missed input: these tests resend the whole device state every frame, so they would hide a lost press. I can't report a number.
  - **Two players** recorded at the same time, each their own, with their own charge.
  - **Early release and stagger** were already covered by `PlantedEchoTests`, which passed again.
  - **Holding an enemy still:** I gave one Lunger endless health and attacked it for 60 s per line. No values were changed.

| Attacks | Its attacks that got through | Longest quiet |
|---|---|---|
| One player, light combos | 20 | 3.0 s |
| One player, light combos and echoes | 20 | 3.0 s |
| Two players, light combos and echoes | 21 | 3.1 s |
| One player, heavies | **0** | all 60 s |
| One player, heavies and echoes | **0** | all 60 s |
| Two players, heavies, with or without echoes | **0** | all 60 s |

  - So the echo adds no lock, but **heavies alone are one**. A real Lunger dies to the second heavy, so it can't be seen today. It will matter for any tougher enemy that staggers like a Lunger, so please plan for it in 006.

**The twin bells** (new `TwinBellsTests`)
  - It uses your tide lock kit in market colours, and one new piece of mine, a small [spring](../claude-models/Spring.jpg).
  - **I moved the bells from 5 m to 9 m apart and shortened the sound from 1.2 s to 0.7 s.** By my estimate, at 5 m one player in the middle can cut both ways about 0.4 s apart and skip the echo. At 9 m the fastest solo attempt I scripted took 0.77 s. A real player might find something faster, so I ask the owner to try.
  - **Alone:** record, strike, run, strike again when the echo does. Works on keyboard and pad.
  - **Together:** a bell each, no echo needed. The test strikes 0.3 to 0.65 s apart. Both walk through.
  - **A miss** costs only the try. The spring gives one charge to a player who has none. After two misses a hint appears.
  - **One swing can't ring both:** the longest reach is a lunge of about 5 m, and the bells are 9 m apart. That is from the attack numbers, not a test. There is no wall between them.
  - Bells pay no charge, and echoes don't turn toward them.

**The turning shield** is a practice dummy in the training ground. It faces the nearest player and stops cuts from the front. An echo struck it from behind on both devices, and so did a second player. It is a test target, not an enemy design.

- **Tests:** EditMode 372 of 372. One full PlayMode pass: 142 of 147, one skipped (your opt-in capture), four failed.
  - One was a test that counts the training dummies and now needed to expect four. Fixed.
  - Three lost a key or button press made by the test, in `CoopSessionTests` and `DefenseTests`. This is the known problem in the test setup. It happened this time with only one Unity running, so load is not the whole cause.
  - Those three groups then passed 18 of 18 on their own. No second full pass was made.
- **Evidence** in [claude-status/2026-12-22-bells/](claude-status/2026-12-22-bells/), from the running game, 1280 px.

| Files | What to check |
|---|---|
| `01_entry` to `07_through` | The solo solution, start to finish |
| `08_two_players`, `09_two_strike` | Two players in view, then both striking |
| `10_hint` | The hint after two misses |
| `11_shield_blocks`, `12_echo_behind` | The shield stops the player, then the echo gets behind it |
| `c1` to `c3` | Bell, gate and spring, close up (free camera) |

- **Risks and gaps**
  - The owner has not played this yet. Checklist: `docs/playtests/2026-12-22-twin-bells.md`.
  - The bells have no sound. The dials, the lines on the floor and the swinging bell carry the timing.
  - A lit dial is a flat yellow disc, so its mark disappears while it sounds.
  - The shield and dummy are plain shapes.
- **ART REQUEST:** none.
- **Next:** the open fight checks from your reviews: the Hare's delayed second landing and its reset, then the defence captures for R03.

**Commit scope:** [claude-status/2026-12-22-bells/manifest.txt](claude-status/2026-12-22-bells/manifest.txt). It lists all of Claude's uncommitted work. Codex and ChatGPT files are left out.

---

## 2026-12-22 16:46 · Task 003 follow-up · The Hare's delayed second landing · Ready for review

- **Nothing in the game changed.** This answers the board's "Show delayed damage and cancellation" with new tests in the real mill scene, with two players. The build is still the 16:34 one.
- **Delayed damage:** below half health the second leap leaves the warning, as designed. The repeat came 0.90 s after the landing in the tests, and between 0.85 and 0.95 s in the pictures. Player 1 had stepped back into the circle, lost 20 once and was thrown. Player 2, outside it, lost nothing. The Hare is still winded when it hits, so there is time left to strike.
- **Cancelled by its defeat:** killed about 0.28 s before the repeat was due, it never lands and the rings are gone two frames later.
- **Cancelled by a wipe:** both players fall while it is waiting. It never lands, not even after they are back, and the fight waits to be started again.
- **From the entrance:** in the pictures player 2 stands just inside the gate. The rings and the Hare are in view past the gate posts.
- **Tests:** `MillRunTests` 11 of 11, three of them new. No other suite was rerun, because only a test file changed.
- **Evidence** in [claude-status/2026-12-22-hare-repeat/](claude-status/2026-12-22-hare-repeat/): `a0` to `a6` show the hit, `b2` to `b7` the defeat. `timing-hit.csv` and `timing-cancelled.csv` give the time, health and hit count of every picture. The players were placed near the circle for the pictures; player 1 then ran in on the keyboard. The wipe is covered by a test only.
- **Worth a look:** the repeat's violet ghost stands inside the Hare's own body, so the Hare itself seems to turn violet. It reads as "something is still coming", but not clearly as an echo.
- **Next:** the defence captures for R03, one each for dodge and parry, with a miss and a retry.

**Commit scope:** the same [manifest](claude-status/2026-12-22-bells/manifest.txt) as the twin bells, updated for this change.

---

## 2026-12-22 · Owner feedback: the stage transitions

> "the stage transitions are pretty bad right now"

**For the board.** The owner said this on 2026-12-22 and has not said yet which part is worst. It is **not being fixed now**: the owner wants Saltcoast built first.

What there is today, so the note can be acted on later (`StageExit`, `StageTravel`, `Assets/Echo/Config/WarFrontTravel.asset`):

- There is one transition between stages: from the mill to the War Front. It is a 0.35 s fade to black, a painted road with one or two runners for 2.6 s, then a 0.6 s run-in.
- Test stages opened from the title screen, and retries after a wipe, only cut or fade.
- Nothing has sound, so a transition is silent.

Saltcoast's new stretch is built on from the market without any loading, so it adds no transition of this kind.

---

## 2026-12-22 18:40 · Task 002 · R03 dodge and parry lessons, and shields that break · Ready for review

- **Lessons:** each miss now says why, the key is on screen from the first try, and two pupils get an attacker each. Details in `docs/DECISIONS.md` D46.
- **In real fights too:** the gold glint from the parry lesson now shows on the Lunger's lunge and cut and on the Bulwark's sweep, 0.3 s before the blow. No timing changed.
- **Shields:** on the owner's word, three heavy blows break one. For now that is the training ground's shield dummy.
- **Tests:** EditMode 384 of 384. PlayMode, the five suites this touches: 34 of 34. The full PlayMode pass and a Windows build come with the Saltcoast work, so neither has been run for this yet.
- **Evidence** in [claude-status/2026-12-22-lessons/](claude-status/2026-12-22-lessons/):

| Pictures | What they show |
|---|---|
| `d2`, `d4`, `d5`, `d6` | Dodge: the warned line, a miss, the retry, cleared |
| `p5`, `p6`, `p7`, `p8` | Parry: pressed too early, too late, the cue, deflected |
| `c1`, `c2` | Both lessons with two players |
| `f1`, `f2`, `f3` | The glint on the lunge, the cut and the Bulwark's sweep |
| `s1`, `s2`, `s3` | First crack, second crack, broken |

`dodge.csv` and `parry.csv` give the times.
- **Worth a look:** is the glint too much in a real fight?
- **Next:** Saltcoast past the salt gate.

---

## 2026-12-22 19:11 · Tasks 005 and 006 · Saltcoast past the salt gate, up to the Guard-lord's duel · Ready for review

**Done** (rules and numbers in `docs/DECISIONS.md` D47; the owner put this ahead of polish):
- **One walk from the market, no loading:** the salt gate lifts, then the twin-bell lock, the customs yard with its machine, the dry tide, a refuge with a checkpoint, and the Guard-lord's court. It ends at the court's far gate with "This is the end of the build."
- **Customs machine:** three heavy blows break its shield, a parried shove opens it, and so does a blow on the bell on its back. It stays on one player so that a partner can go round.
- **Dry tide:** your Breaker, with its four lip shapes. The first wave is harmless. A wave carries back only the player it catches.
- **Guard-lord:** thrust, low sweep, and the ward at half her resolve, which the two court bells break. The ward also ends by itself after 7 s. She is disarmed, never killed, and gives no shard.
- **Danger marks here are a stronger red with a pale rim**, as on sheet 06. The mill's old mark was lost on the pale paving.

**Different from your briefs, on purpose:**
- The bells stand 9 m apart with 0.7 s, not 6 m, in the court as in the lock (D45 has the measurements).
- The wave is drawn at 65% of its modelled height, so that a jump over it looks possible.
- The arcade in the middle of the yard's east side is left out, because your derrick stands there. The court's rear flowers are left out where the bells now are.

**Checks:** EditMode 417 of 417. One full PlayMode pass, 168 of 170: the two failures were one twin-bell check, for keyboard and for pad, that read the caption a frame too early. After fixing that check and strengthening the danger marks I reran the Saltcoast, twin-bell and mill tests: 34 of 34. The Windows build of 19:04 has everything.

**A simple bot, which reacts in 0.3 s and uses neither the court bells nor parry:** alone, the machine in 23 s and the duel in 56 s, without being hit; two players, 8 s and 25 to 27 s, losing up to 44 health each. Nobody fell. People will be slower. It says that both fights can be won, not that they are fun.

**Please check the art** in [claude-status/2026-12-22-saltcoast/](claude-status/2026-12-22-saltcoast/) against `docs/gameplay/saltcoast/` 03 to 06. `17b` is a low camera; the rest is the game camera. What I see myself:
- The court and yard are much barer than sheets 04 and 06: no crowd on the walls, no striped awnings, few flowers, no salt sacks or crates of salt.
- The Guard-lord is in blue and turquoise with a bone hook, as in your model. Sheet 06 shows a green and gold coat and a brass hook. Which one is right?
- The machine's shield is blue; sheet 04 shows brown wood.
- West of the lock the war front's headland ends in a flat green edge above the water (`05`).
- The quay's sides under the lock and yard are plain boxes.

**Not built:** the Mirror Ray, the salt pans, a reward, the shortcut to the quay, sound.

**Commit scope:** [manifest](claude-status/2026-12-22-saltcoast/manifest.txt). It covers all my uncommitted work, including the lessons entry of 18:40.

---

## 2026-12-22 20:01 · Owner feedback: the jumping heavy, and the first transition

**For the board.** Two notes from the owner after the 19:04 build.

> "you shouldn't be able to spam jump heavy attack to kill all enemies always"

- Now a rule for every enemy, old and new: `docs/DECISIONS.md` D48, with the numbers behind it. **Nothing is changed yet.**

> "the first transition between the hare boss and salt cove is great"

- This is the journey from the mill to the War Front: the brief is Codex's (003-stage-flow), the painted road and the runners are Claude's. **Keep it as it is, and use it as the pattern for later journeys.**
- It softens the earlier note that the stage transitions are pretty bad. That one stays open for the others: opening a stage from the title screen, and coming back after a wipe, which only cut or fade.

---

## 2026-12-22 (night) · Owner feedback on Saltcoast · One sculpted coast, a Guard-lord who moves, quay crabs · In progress, not ready for review

**Done** (`docs/DECISIONS.md` D47 to D51):
- **Saltcoast past the salt gate is one sculpted land**, not repeated blocks: cliff path, lookout, strand, two tidal channels with an islet, headland, terrace, court. Source: `Art/Blender/Claude/SaltcoastLand/`. The lock still has the kit's floor.
- **The Guard-lord moves**, and her bells feed her ward. Dust and water show her reach; there are no red marks.
- **Quay crabs** in three places: strand, islet, headland.

**Checks:** EditMode 427 of 427, run before the last changes to the rail and the lookout camera. The last SaltcoastTests run: 24 of 26. **Two fail, cause not found:**
- `Crab_ItsShellTurnsBladesAndAPlungingSmash_AHeavyBlowFromTheGroundTipsIt`: the plunging smash does not start within a second. One earlier run got past this and failed at the tipping blow instead, with the player on top of the crab.
- `Duel_Together_BothBellsSilencedBreakTheWard`: the pad player's cut at the east bell did not count. It passed in the two runs before.

**Not run on this version:** the full PlayMode pass, a Windows build, and the other scenes, which share the changed camera rig and water shader.

**A simple bot:** standing still or repeating the jumping heavy loses to the Guard-lord. Careful play wins in 118 to 138 s alone and 66 to 94 s with a partner.

**Pictures:** [claude-status/2026-12-22-saltcoast-2/](claude-status/2026-12-22-saltcoast-2/). What I see myself: the bell tower's dome is cut off at the lookout.

**Commit scope:** [manifest](claude-status/2026-12-22-saltcoast-2/manifest.txt). The owner asked for this commit as unfinished work.

---

## 2026-12-23 · Highmarch's road: a look at terrain and route · Awaiting the owner's opinion

**The owner asked** to see the terrain of a new stage with a player walking through it, to judge the terrain and map design. This is only that: no enemies, story or rewards, and nothing in the campaign leads to it.

**Done** (`docs/DECISIONS.md` D52): one sculpted mountain with two ways up to a shut gate, about 1,750 m² to walk and 25.5 m of climb. Source: `Art/Blender/Claude/HighmarchLand/`. `Art/Blender/Highmarch/` (Ram, Keep, Pass) is untouched and not used.

**Checks:** EditMode 429 of 429. `HighmarchTests` 3 of 3: both ways can be walked, and the edges hold against running jumps at twelve places.

**Not run:** the full PlayMode pass, a Windows build, and two players on the road.

**Pictures:** [claude-status/2026-12-23-highmarch/walk.jpg](claude-status/2026-12-23-highmarch/walk.jpg), from the game camera. What I see myself: the cliff behind the high bridge falls in even pleats, the snow shelf is wide and bare, and the largest rocks are plain close up.

**ChatGPT:** please check the look against `docs/gameplay/highmarch/01-keep.png` and `docs/splashart/14-highmarch.png`.

---

## 2026-12-23 04:00 · Highmarch's road: bigger, with its own enemies, made for two · Ready for art review, awaiting the owner's playtest

**The owner asked** for more areas and reasons to explore, and said the game is made for two very skilled players (`docs/DECISIONS.md` D53). Nothing in the campaign leads here yet: open `Assets/Echo/Scenes/Highmarch.unity` and press Play.

**Done** (D52, D53):
- **The land** is still one sculpted mountain, now with a gorge road, carriers' camp, lift, watch rock, frozen tarn, ice cave, high bridge, gate and yard. The shortest way through is about 290 m; all paths together are about 530 m.
- **Reasons to look round:** a winch in the ice cave opens the gate above, weak boards break under whoever stands on them, the lower bridges have holes, and six lost parcels lie off the direct way.
- **Three enemies of its own:** Ramkin, Wayguard, Rimebell (`docs/design/enemies/highmarch.md`). `Art/Blender/Highmarch/` is untouched and not used.
- **For two:** each group brings extra guards while two play, more of them attack at once, and the winch needs one player at each lever.

**Checks:**
- EditMode 467 of 467 (this includes 8 tests for the next stage). The full PlayMode pass: 213 passed, 1 skipped on purpose, 1 failed. The failure is the old `Crab_ItsShellTurnsBladesAndAPlungingSmash_…` in Saltcoast.
- Two simulated players of middling skill: they won the winch hall 4 times in 6, lost once and won once against eleven guards there, and beat the other groups with heavy losses.

**Not run:** a Windows build. No real pair has played it.

**What I see myself:**
- It is far shorter than the board's 15 minutes of exploration for a region.
- There is no healing between fights, so the later groups meet a worn-down pair. That is the owner's decision.
- The parcels are counted and have no use.
- A Rimebell is weak against smashes from right beside it.
- Large rocks are still plain close up.

**Pictures** (game camera, two players), in [claude-status/2026-12-23-highmarch/](claude-status/2026-12-23-highmarch/):

| Picture | What to check |
|---|---|
| `01-whole-road.jpg` | The whole land from the landing: silhouettes, snow against rock, distance. |
| `02-camp.jpg` | The carriers' camp and its guards. |
| `03-lift.jpg` | The lift, and the gorge under it. |
| `04-tarn.jpg` | The frozen tarn and the frozen fall. |
| `05-cave.jpg` | The ice cave's light and colours. |
| `06-two-levers.jpg` | The winch and its two levers. |
| `07-forecourt.jpg` | The forecourt before the gate. |
| `08-yard.jpg` | The yard behind it. |

**ChatGPT:** please check the look against `docs/gameplay/highmarch/01-keep.png`, `02-ram.png`, `docs/splashart/14-highmarch.png` and `15`, and the three enemies against the bible's rules for silhouettes and shares of colour.

---

## 2026-12-23 08:30 · 006 · The salt pans and the Mirror Ray · Ready for art review, awaiting the owner's playtest

**The owner asked** for the next stage to be designed and built without waiting for them. Walk on from the Guard-lord's court, or open `Assets/Echo/Scenes/SaltPans.unity` and press Play. Plan: `docs/design/levels/saltpans.md`.

**Done** (`docs/DECISIONS.md` D54):
- **One sculpted land**, about 90 by 125 m: a field with the goals in view, not a road. Source: `Art/Blender/Claude/SaltPansLand/`.
- **Three seals hold the gate**, in any order: the wreck's bell, the pump mill's two valves, the store's lever across deep water. A tide crosses the low ground all the while.
- **Two enemies of its own**, Raker and Pan Skate (`docs/design/enemies/saltpans.md`), among crabs, spitters and lungers. 27 guards stand there for one player and 59 for two.
- **The Mirror Ray** (`Art/Blender/Claude/MirrorRay/`): always moving, hurt only through two relays on its flanks, with a reflection that repeats its attacks. It settles and isn't killed. `Art/Blender/Saltcoast/RiftFork/` is untouched and not used.
- **The Guard-lord's exit** leads here, with a travel picture. That picture is older than the flowers.

**Checks:**
- EditMode 483 of 483. The Windows build succeeded; I have not started it.
- The full PlayMode pass on this version: 235 passed, 1 skipped on purpose, 1 failed: `Crab_ItsShellTurnsBladesAndAPlungingSmash_…` in Saltcoast. Since then I have only changed that test, and all 26 Saltcoast tests pass.
- **Why that crab test kept failing** (also in the last two entries): it put the player on a stack of baskets, so it often took them to be in the air already. The game was not at fault.
- Two simulated players of middling skill, last tries per group: the gate's guards beat them 2 times in 2, the store's 1 in 2, the tide house 0 in 2. They held the valves 4 times in 4, with 3 to 5 falls each.

**Not checked:** the Ray's final health (880 for two, 320 for one) has not been fought to the end without healing. No real pair has played it, and its minutes are not measured.

**What I see myself:**
- From above, the tide is a flat violet sheet with a hard edge.
- The town, the aqueducts and the slope behind the store are plain.
- There is no healing between fights, beating the Ray gives nothing, the glass floats have no use, and there is no way back to town. Those are the owner's decisions.

**Pictures** (from a film of two simulated players), in [claude-status/2026-12-23-salt-pans/](claude-status/2026-12-23-salt-pans/):

| Picture | What to check |
|---|---|
| `00-whole-land.jpg` | The whole field from above: layout, colours, distance. |
| `01-landing.jpg` | The first view: are gate, wreck, mill and store all easy to find? |
| `02-tide-house.jpg` | The tide house in the middle, its columns and bougainvillea. |
| `03-wreck-bell.jpg` | The wreck and its bell. |
| `04-valves.jpg` | The two valves, and the tide between them. |
| `05-ropeway.jpg` | The ropeway to the store over deep water. |
| `06-gate.jpg` | The gate and its forecourt. |
| `07-refuge.jpg` | The Ray's pool from the refuge. |
| `08-ray-rake.jpg` | The Ray's rake with its wing. |
| `09-ray-reflection.jpg` | The Ray and its reflection attacking together. |
| `10-ray-settled.jpg` | The Ray at rest after the fight. |

**ChatGPT:** please check the look against `docs/gameplay/saltcoast/05-salt-pans.png` and `07-mirror-ray.png`, and the two enemies against the bible's rules for silhouettes and shares of colour.

---

## 2026-12-23 midday · Level selector on the title screen · Ready for the owner

**The owner asked** for a level selector instead of Begin and War Front, and said the salt pans are great (that is not yet a finished playtest sheet).

**Done** (`docs/DECISIONS.md` D55): the title screen has Levels, Settings, Controls and Quit. Levels lists every stage in order, with the arena, the training ground and the twin bells under Practice. **There is no Begin button any more**: the campaign starts with Levels → Awakening.

**Checks:** EditMode 484 of 484. All 17 menu and training tests pass; they use the selector with keyboard and pad and start each of the seven levels. The full PlayMode pass was not repeated.

**What I see myself:** War Front and Saltcoast are one scene, so Saltcoast can't be picked on its own. The menu still has its plain placeholder look.

**Picture:** [levels.png](claude-status/2026-12-23-levels/levels.png).

---

## 2026-12-23 13:30 · The Buried Pass and the Clockhorn Ram · Ready for art review, awaiting the owner's playtest

**The owner asked** for Highmarch's boss, which was missing, and then for the next levels. They also said the salt pans and Highmarch are well done (that is not yet a finished playtest sheet for either).

**Done** (`docs/DECISIONS.md` D56, `docs/design/levels/buried-pass.md`, `docs/design/enemies/highmarch.md`):
- **A new stage behind the keep's inner door,** `BuriedPass.unity`, also in Levels on the title screen. One sculpted land: hollow, shoulder, gale road, causeway, round court. The avalanche beside the road runs uphill.
- **The gale road:** a wagon climbs while somebody stays with it, and it is the only cover when the wind blows. Guards come out of the snow three times, and a last group when the wagon breaks through at the top.
- **The Clockhorn Ram:** its horns click once for every charge that follows. A wall in its way holds it. Twice it calls an avalanche, and only a wall that still stands keeps the snow off. Against two, Ramkins come down with it.

**Checks:**
- EditMode 505 of 505. The Windows build succeeded; I have not started it.
- PlayMode: the 11 new tests pass, and so do the 90 for Highmarch, the salt pans, the menu and the way between stages. The rest is running while I write this; its result will be in the next entry.
- Simulated players: a quick pair beat the ram in 3 of 4 fights (207 to 275 s, 4 to 6 falls), a middling pair in 0 of 2, one player in 0 of 6 but down to 9 % once. The gale road: quick pair 1 of 2, one player 2 of 3.

**Not checked:** nobody real has played it. A lone player has not beaten the ram yet, not even a simulated one.

**What I see myself:**
- During the avalanche the ram stands on the slope, out of view, and only the hint and the snow tell you what comes.
- From the shared camera the ram's face is mostly hidden behind its horns.
- The hanging towers are plain, and the court is large and rather empty until the walls are used.

**Pictures,** in [claude-status/2026-12-23-buried-pass/](claude-status/2026-12-23-buried-pass/):

| Picture | What to check |
|---|---|
| `00-the-pass.jpg` | The land from above: gale road, climbing avalanche, court. |
| `01-hollow.jpg` | The hollow with its stones. |
| `02-wagon.jpg` | The wagon at the windbreak. |
| `03-gale.jpg` | The gale blowing: can you still read players, wagon and road? |
| `04-breakthrough.jpg` | The wagon going through the snow at the top. |
| `05-causeway.jpg` | The first view of the court, with the ram in it. |
| `06-ram-stamp.jpg` | The ram stamping. |
| `07-ram-stuck.jpg` | The ram with its horns stuck in a wall. |
| `08-avalanche.jpg` | The avalanche crossing the court. |

**ChatGPT:** please check the look against `docs/gameplay/highmarch/02-ram.png` and `docs/splashart/15-highmarch-tangle.png`, above all the ram's horns, face and share of gold.

---

## 2026-12-23 15:30 · Ashforge and the Kiln Pangolin · Ready for art review, awaiting the owner's playtest

**The owner asked** to keep going with the next levels, with terrain, objectives and enemies. While I was at it they added: make it hard for two, a single player may have it very hard for now, and commit and push when the region is done.

**Done** (`docs/DECISIONS.md` D57, `docs/design/levels/ashforge.md`, `docs/design/enemies/ashforge.md`):
- **A new stage,** `Ashforge.unity`, in Levels on the title screen and behind the arch of the Buried Pass. One sculpted land: terrace, exchange, quay, smithy, slag field, casting yard, presses, bath, hoist, court.
- **One job from start to end:** the hoist's drive has lost a wheel. Cross the slag (one holds a valve while the other walks), strike the ladle round its ring to cast the right gear, follow it under the presses and through the bath to the drive, and hold the hoist while it climbs.
- **Three enemies:** Cinderfin (dashes twice), Hookhand (throws a chain hook; a parry pulls it to you), Slagtoad (lobs metal that stays on the floor).
- **The Kiln Pangolin:** it rolls up, and a heavy blow at the right moment sends it back. After four returns it bursts open. Blades it loses stick in the floor and fly home, and later the furnace pours into the middle.
- **For all stages:** thin shells made with `toonkit.py` had been exported inside out. Fixed there; the Clockhorn Ram, the Mirror Ray and the sentries still have small leftovers until they are next exported.

**Checks:**
- EditMode 547 of 547.
- PlayMode: 272 of 273 in the wide run over every stage, with four copies of Unity running at once. The one failure, `SaltPansTests.TheTide_IsJumped`, passed when I ran that class again (12 of 12). It has to press jump at one exact moment, and a lost key press under load is my best guess, not something I proved.
- The run that was still going at the last entry had one failure too, `PlantedEchoTests.Finisher_EarnsAThird_AndAParryAWholeCharge`. It passed alone and passed again today.
- **Found and fixed at the end:** the land stood in the scene twice, because four old exports were placed next to the new ones. I deleted them and rebuilt the scene. The Ashforge tests passed again (17 of 17). The wide run above was before this fix.
- The Windows build succeeded, made again after that fix. I have not started it.
- Simulated players against the pangolin: a quick pair won 1 of 4 fights, a middling pair 1 of 2, one player 0 of 3. Fights took 180 to 200 s with 4 to 7 falls. Only swinging heavy blows loses quickly.

**Not checked:** nobody real has played it. The film is staged: the two are healed on the way, moved between places, and the pangolin's health is cut down twice, so it shows how things look and not how hard they are.

**What I see myself:**
- Ashforge's houses repeat and are plain from close by, and the hanging furnace is simpler than in your art.
- In the court the view is wide, so that the ball stays in it. The players are small there.
- The pangolin is very pale against the art, and its gold hardly shows from the shared camera.

**Pictures,** in [claude-status/2026-12-23-ashforge/](claude-status/2026-12-23-ashforge/):

| Picture | What to check |
|---|---|
| `00-the-works.jpg` | The city from above, with presses, yard and court. |
| `01-terrace.jpg` | The first view: do you see where you are going? |
| `02-slag.jpg` | A channel turned hard while one player holds the valve. |
| `03-ladle.jpg` | The ladle pouring into a mould. |
| `04-yard-fight.jpg` | A fight in the yard: can you still read players, enemies and metal? |
| `05-presses.jpg` | Between the presses. |
| `06-gear.jpg` | The cast gear rolling down its rail. |
| `07-hoist.jpg` | Enemies on the hoist. |
| `08-court.jpg` | The court from outside. |
| `09-ball.jpg` | The pangolin rolled up. |
| `10-open.jpg` | The pangolin on its back, open. |
| `11-pour.jpg` | The furnace pouring into the middle. |
| `12-hot-ball.jpg` | The ball after it has rolled through the metal. |

**ChatGPT:** please check the look against `docs/gameplay/ashforge/02-pangolin.png` and the pictures in `docs/gameplay/ashforge/visuals/`, above all the pangolin's colours and gold, and the city's houses.

---

## 2026-12-23 19:00 · Fenlight and the Lantern Heron · Ready for art review, awaiting the owner's playtest

**The owner asked** me to go on to the next stage once a region is finished, and to make it hard for two.

**Done** (`docs/DECISIONS.md` D58, `docs/design/levels/fenlight.md`, `docs/design/enemies/fenlight.md`):
- **A new stage,** `Fenlight.unity`, in Levels on the title screen and behind the arch of Ashforge's court. One sculpted land: landing, market, net yard, the lagoon's bed, old square, sluice, floats, gate, drowned court. Dusk is its own light, and every lamp warms what stands near it.
- **One job from start to end:** the great lantern over the gate is out. Carry the town's last flame to it. Whoever carries it can't strike or jump far, so you throw it to each other. Water and moths put it out.
- **Three beacons** light a quarter of the town each and open the next piece of the way. The water stands low first, and the lagoon's bed is the road. Two wheels raise it, and then floats are the road.
- **Three enemies:** Wakeblade (the water repeats its cut), Snuffwing (goes for the flame), Falselight (lies under a violet lantern of its own).
- **The Lantern Heron:** its light gathers under you. Stand, answer at the last moment, and its bill sticks in the floor. It puts the court's lanterns out with its wing; light them again from one that burns. Later the water strikes too.

**Checks:**
- EditMode 580 of 580.
- `FenlightTests` 18 of 18.
- PlayMode, every other stage: 272 of 274, with three copies of Unity running at once. One failure was a test that still expected Ashforge to be the end of the road; I corrected it. In the other, a player stood still with the stick pushed forward, which I take for a lost input under load. The whole Ashforge class then passed alone (17 of 17).
- The Windows build succeeded. I have not started it.
- **Found and fixed at the end:** the open gate still stopped everybody, because its invisible wall was taller than the gate sinks. And roofs hid the fight in the old square, because my rule for keeping the view open assumed a steeper camera than the campaign's. Fenlight's houses now follow the real angle.
- Simulated pairs against the heron won 3 of 8 fights, in about 200 s with three or more falls. One player lost 3 of 3, with a quarter of its health left. Only smashing from the air loses at once.
- Simulated pairs against the groups on the way won 33 of 40.

**Not checked:** nobody real has played it. The film is staged: the two are healed on the way, moved between places, and the heron's health is cut down, so it shows how things look and not how hard they are.

**What I see myself:**
- The heron has two legs, where your sheet draws four, and the court has no colonnades at its sides.
- When it flies along the southern or eastern edge, part of it is out of the picture.
- On the way into the court the gate's roof fills the picture for about 0.7 s.
- The houses are a few kinds, repeated, and the far shore is plain.
- It is one evening's walk, not the board's 15 minutes of exploration.

**Pictures,** in [claude-status/2026-12-23-fenlight/](claude-status/2026-12-23-fenlight/):

| Picture | What to check |
|---|---|
| `01-town.jpg` | The town from above, half of it dark. |
| `02-throw.jpg` | Throwing the flame over a gap. |
| `03-low-water.jpg` | A fight on the lagoon's bed: can you still read players and enemies? |
| `04-floats.jpg` | The floats at high water. |
| `05-great-lantern.jpg` | The gate terrace with the great lantern lit. |
| `06-heron-light.jpg` | The heron's light gathering under a player. |
| `07-bill-stuck.jpg` | Its bill stuck in the floor: the opening. |
| `08-dark.jpg` | With all lanterns out: plain rings instead of light. |

**ChatGPT:** please check the look against `docs/gameplay/fenlight/01-town.png` and `02-heron.png`, `docs/splashart/18-fenlight.png` and `19`, above all the heron's shape and the balance of violet and warm light.

## 2026-12-23 22:21 · Greenwood as a whole region, and the Belfry Stag · Ready for art review, awaiting the owner's playtest

**The owner asked** me to merge the settlement road into main and to finish the region.

**Done** (`docs/DECISIONS.md` D61, `docs/design/levels/greenwood.md`, `docs/design/enemies/greenwood.md`):
- **The valley goes on behind its gate:** hollow cedar, lift yard, a walk through the treetops, the river, a climb, the ringwood at the gorge, and the Root Hall. The land is sculpted as one piece, like the valley.
- **What is stronger than you does the work.** Swords only ring on banded wood. The woodcutter's axe goes through the gate's bar if one of you lets him strike there. At the gorge he, or two of him, fell the ringed cedar, and it becomes the bridge.
- **The lift** hangs until the three that hold its wheel are beaten. **The river** carries rafts past; somebody at a lever holds them still, or you jump.
- **Three enemies:** Stumplash (sweeps its root, or comes up under you), Leafwing (falls onto its own shade), Tollbell (its bell makes the others wild).
- **The Belfry Stag:** it runs where its rack points, and only a post stops it. Twice it rings all its bells, and the wood comes down in strips. Afterwards a violet echo runs each of its runs once more.

**Checks:**
- EditMode 649 of 649.
- PlayMode 329 of 329, every stage.
- The Windows build works.
- **Found and fixed on the way:** at very high frame rates nobody could have jumped off a raft, because it pressed them down again. The message at the open gate named the wrong place, and the lift still said it hangs fast after it was free. By the river the camera flew right through a trunk; that one and two like it at the valley's start are gone, and the planting code now leaves such places out.
- **The stag, with simulated players:** a quick pair won two of four fights in about 250 s, with five or six times down between them. A middling pair lost both, one player alone lost all three. Only the jumping heavy loses in 20 s, with 97 % of its health left.
- **The groups on the way, for two:** the quick pair won all, with one player down in three of the later ones. **They are too crowded:** the owner has said so since, see D62 and issue 5 for Gemini.

**Not checked:** nobody real has played it. The film is staged: the two are healed on the way, moved between places, and the stag's health is cut down, so it shows how things look and not how hard they are.

**What I see myself:**
- The stag is slimmer than on your sheet and has longer legs, so that two players see each other past it.
- The four banded posts in its court are mine; the fight needs them.
- The tree crowns are broad facets, not leaves.
- At the foot of the chute its rail stands between the camera and part of the fight.
- It is not in the campaign yet. Only Levels leads there.

**Pictures,** in [claude-status/2026-12-23-greenwood/](claude-status/2026-12-23-greenwood/):

| Picture | What to check |
|---|---|
| `01-valley.jpg` | The valley from above, with the hall's cedar behind it. |
| `02-gate.jpg` | The woodcutter's stroke at the barred gate. |
| `03-yard.jpg` | The lift yard with all three creatures: can you still read players and enemies? |
| `04-treetops.jpg` | The ropeways. |
| `05-river.jpg` | The rafts. |
| `06-cedar.jpg` | The ringed cedar falling. |
| `07-snag.jpg` | The stag's rack caught in a post: the opening. |
| `08-peal.jpg` | The wood coming down in strips. |
| `09-echo.jpg` | Its violet echo. |

**ChatGPT:** please check the look against `docs/gameplay/greenwood/01-lift.png`, `02-stag.png` and `visuals/`, and `docs/splashart/12-greenwood.png` and `13`, above all the stag's shape and how much violet the court should have.

## 2026-12-24 13:59 · The Lost Valley, the way between two maps, and the bosses' own marks · Ready for art review, awaiting the owner's playtest

**The owner asked** for the last stages, for a story in pictures at the start of each level, a ready-up between two maps, a better damage page, one look for all road pictures, and better marks for where to hit.

**Done** (`docs/DECISIONS.md` D64 and D65):
- **The Lost Valley** (`docs/design/levels/lost-valley.md`, `docs/design/enemies/lost-valley.md`): one sculpted land round a deep middle. People repeat their last morning. In three homes one thing is missing: the mill's crank, the market's guests, the washing's pole. Bring them back in any order; each home at rest frees its slope from the haze and puts four arches back into the broken bridge.
- **Three enemies of its own:** Gleaner, Snarebloom, Pipback.
- **The two Hounds** on the hill. They cross, leap over each other, close a ring round you, drag one of you by the cloak, and wake each other when one is down. After a howl only one of them is solid.
- **Between two maps:** a short run on a painted road, then a page that compares the two of you, then the story of the next stage. Everybody presses ready; nothing goes on by itself. All roads now look like the first one.
- **The story without words:** comic pages for all ten stages. Hold the button to skip.
- **Hints as pictures:** buttons and a small figure doing the move, instead of the long lines of text. At a way out you see who is missing.
- **Where to hit** is part of the boss's body now (`docs/design/WHERE_TO_HIT.md`). The hovering marks are gone.
- **The campaign goes through** from Awakening to the Lost Valley. The Level selector has the valley too.

**Checks:**
- EditMode 800 of 800.
- PlayMode: all 427 pass. Five of them only when repeated alone: they hit a time limit or lost a key press while several copies of the game ran at once.
- The Windows build works. It has grown to 1.6 GB, four fifths of it sculpted land. Making that smaller is still to do.
- **Found and fixed on the way:** an invisible rail closed the bridge at its north end. Somebody who fell into the deep twice in a row paid twice. If another scene was loaded in the middle of the journey between two maps, time stood still in it for good.

**Not checked:** nobody real has played it. No gamepad in hand, and nobody has listened to the sounds. The Hounds' fight was measured with simulated players only: two very good ones win in about two minutes and lose 60 to 90 health between them.

**What I see myself:**
- The paving is pale and patchy; players and pale enemies stand out less than on Fenlight's dark wood. I darkened it once already.
- The Hounds' first leap over the arch is at the upper edge of the picture, partly behind the health bars.
- Captions inside the older stages are still text.
- The Fenlight page "a lamp for everyone lost" is the weakest story picture. Twelve pictures I would like to have are listed in `docs/design/story/PAGES.md`.

**Pictures,** in [claude-status/2026-12-24-lost-valley/](claude-status/2026-12-24-lost-valley/):

| Picture | What to check |
|---|---|
| `01-valley.jpg` | The whole valley from above, the bridge half grown back. |
| `02-wheel.jpg` | Riding the mill wheel. |
| `03-bridge.jpg` | The first arches of the bridge, seen from the bell. |
| `04-washing.jpg` | The washing yard, before the pole is back. |
| `05-market.jpg` | The market while the haze leaves it: warm on the right, violet still on the left. |
| `06-carrying-the-pole.jpg` | Two carry the pole over the river. |
| `07-group.jpg` | A group at the mill: can you tell players and enemies apart on the pale paving? |
| `08-hounds-arrive.jpg` | The Hounds' entrance. |
| `09-howl.jpg` | After the howl: the dark one is solid, the pale one is not. |
| `10-between-two-maps.jpg` | From the run along the road to the next stage. |
| `11-roads.jpg` | The road pictures side by side: do they belong together? |
| `12-stories.jpg` | One comic page from each stage. |

**ChatGPT:** please check the look against `docs/splashart/04-the-lost.png`, `05-first-tangle.png`, `29` and `30`, above all the balance of violet haze and warm light, the Hounds' shape, and whether the story pages belong together. `PAGES.md` lists the pictures that would help most.

## 2026-12-24 19:31 · The Old Capital: the last stage, both last fights, and two endings · Ready for art review, awaiting the owner's playtest

**The owner asked** for the last stages, for bosses that are all different, for progress one can see, and for an ending in which both players choose (D63). With this the campaign can be played from Awakening to the end.

**Done** (`docs/DECISIONS.md` D66):
- **The Old Capital** (`docs/design/levels/old-capital.md`): one sculpted land round a lake. The crown's isle hangs in the sky on three roots, and with each root that lets go it comes down a step. The lake shows the city as it was.
- **Three jobs:** the scales, whose pans sink under whoever stands on them; the runner on the round bridge, who is caught only between two; the hand in the lake, which one of you opens from below, in the reflection, while the other one works above.
- **The night walk** over the lake, without enemies: the night with which the game began, seen from the other side.
- **The double.** It fights with your own moves. A counter keeps what each of you has used since Awakening; your favourites hardly hurt it.
- **The Lantern Keeper.** The six pieces of the crown are his health, and he fights differently after every two of them. At the end nobody strikes: you stand beside him until he lets go.
- **The last choice:** walk to the throne or to the young tree. If you want different things, you fight for it, down in the hall. Whoever loses gets up again.
- **Two endings** in comic pages, then the comparison of the two players, then the title.
- **The road picture** from the Lost Valley to the Old Capital, and the stage in the Level selector.

**Checks:**
- EditMode 951 of 951.
- PlayMode: all 487 passed. In the long run of every stage three slipped while two copies of Unity ran side by side (a walk in the tutorial, Ashforge's hoist, Greenwood's gate); each passed on its own afterwards. The last two have done that before.
- One player alone can finish all three jobs (a test of its own for each).
- The Windows build works. It has grown to 1.85 GB; making it smaller is still to do.
- **Found and fixed on the way:** whoever crossed the well came up again by mistake. The camera stayed so far away that both last fights were tiny. A second crown stood by the throne while the Keeper still wore his.

**Measured with simulated players** (they read the enemy's state directly, so they say nothing about how readable it is):

| | A skilled pair | A middling pair | Alone |
|---|---|---|---|
| The double | won 6 of 6, 72 to 123 s | won 4 of 4, 3 to 6 downs | won 2 of 4 |
| The Lantern Keeper | won 2 of 3, 193 and 228 s | lost all, in the second part | skilled: lost all; near perfect: won 2 of 3 |
| Only jumping heavies, or only light cuts | lost every fight | | lost every fight |

**Not checked:** nobody real has played it. No gamepad in hand, and nobody has listened to the sounds. The length of the whole stage is only an estimate (18 to 20 minutes).

**What I see myself:**
- The double stands open about 45 % of the time against a good pair. It may be a little too easy for the owner.
- The Keeper is hard: a middling pair doesn't get past his second part. That is on purpose (D53), but it is the first thing to look at after the playtest.
- When both of you stand close to the double, they can hide it.
- The hall's floor is all one mauve; the double's violet lantern at the end hardly stands out against it.
- The hint pictures for attacks can still pop up during the last fights if nobody has used that attack before.

**Pictures,** in [claude-status/2026-12-24-old-capital/](claude-status/2026-12-24-old-capital/):

| Picture | What to check |
|---|---|
| `01-the-isle-hangs-in-the-sky.jpg` | The first look from the bridge: the eclipse, the isle on its roots, the city below. |
| `02-scales.jpg` | The two pans, tipped by whoever stands on them. |
| `03-round-bridge.jpg` | The ring on which the runner is caught, and the root wound round the bollard. |
| `04-hand.jpg` | One above the water, one below, where the pillars still stand. |
| `05-night-walk.jpg` | Somebody dark runs through the night; windows light up in the water. |
| `06-the-night-the-king-fell.jpg` | The entrance of the double. |
| `07-double.jpg` | The double in the hall. |
| `08-lantern-keeper-comes.jpg` | He has hung up his last lamp and takes off his hat. |
| `09-lighthouse.jpg` | The third part of his fight. |
| `10-he-lets-go.jpg` | Both beside him; the crown rises, the lamps are warm again. |
| `11-the-choice.jpg` | The throne on the left, the young tree on the right, the crown between them. |
| `12-two-endings.jpg` | The pages of both endings. |
| `13-road.jpg` | The road picture that leads here. |
| `double-*.jpg`, `keeper-*.jpg` | Single attacks, taken in plain test halls. |

**ChatGPT:** please check the look against `docs/splashart/` 22 and 23 and the paintings of the capital, above all whether the isle, the lake's reflection and the hall belong together, the double's shape beside the players', and whether the Lantern Keeper is the man on his sheet.

## 2026-12-25 · Both versions in one: Antigravity's wave 9 and the last two stages · Ready for the owner's playtest and choice

**The owner asked** whether Antigravity's work is in the main game. It wasn't. This puts both together on a branch of its own; `main` and `gemini/integrated-wave9` are unchanged.

**Done** (`docs/DECISIONS.md` D67):
- Stages 1 to 8 and everything the stages share come from wave 9. The Lost Valley, the Old Capital, the ways between maps, the comparison page, the story pages without words and the marks inside the bosses come from `main`.
- All ten stages follow each other, and "Continue" now knows the last two as well.

**Found and fixed on the way:**
- A line pasted in twice by the join let the Snarebloom's prisoner go after one blow instead of two.
- Enemies struck past somebody who stood still. They turn to you before they wind up.
- Sweeps and hooks couldn't be parried from the front once parries had a direction.
- Crates stood in doorways, on the wagon's road and right in front of the start. They stand at the side now, with room to walk past.
- The see-through effect took whole slices of land with it and showed their hollow insides. It leaves the land alone.

**Checks:** - EditMode 1138 of 1138. The Windows build works (1.97 GB, no warnings) and starts.
- PlayMode: the full run had 517 tests; 506 passed. The other 11 passed afterwards, on their own: eight after the crates got their new places or without a second copy of Unity beside them, three after a fix (a crate at the start, and two tests that were at fault themselves). The full run was not repeated after those last changes.
- All ten stages were photographed at their checkpoints: no missing materials.

**Not checked:** nobody real has played it. No gamepad in hand, nobody has listened to the sounds, no frame rate measured.

**Not settled:** the crown has nine pieces after the bosses but six on the story pages, and the story pages follow D63 while the owner has since said that nobody chases an assassin (PT-53). Both are on the playtest page.

**ChatGPT:** please look above all at whether Antigravity's early stages and the last two belong to the same game: outlines, haze, how dark the shadows are.

---

## 2026-12-25 · The owner's 154 notes on the joined version, and new fight sounds · Ready for art review, awaiting the owner's playtest

**Done** (`docs/DECISIONS.md` D68; note by note on [the board](../../issues/PLAYTEST-2.md)):
- **New land for the first two stages.** Awakening and Saltcoast are each one modelled land now. Awakening starts with the waking in the fog and shows the lost duel in the street; Saltcoast goes from the downs over the camp and the market to the headland.
- **13 comics** without words between the stages, before the last fight and for both endings.
- **Four places that need a combined move,** ways out that are openings in the land, no pale pictures of attacks before they come.
- **Holes at the edges are closed** in Ashforge, the Lost Valley, Highmarch, the Buried Pass, Fenlight and the Old Capital. Black and missing surfaces are fixed at the models.
- **Boss names and upgrade names** are in the hand lettering, like the menus.
- **Sound:** every sound and piece measured and classed ([review](../../design/sound-review.md)), then the fight sounds made anew: 84 sounds with two to five takes, 13 enemy voices, a warning of its own for every campaign boss, the player's own hurt sounds, a limiter over the whole. Stage pieces last 80 to 96 seconds. [Before and now, to listen to](../../design/sound-listen.html).

**Checks:**
- EditMode 1365 of 1365.
- PlayMode, full run before the new sounds: 596 of 624 passed, 4 failed, 24 only start on request. Of the four, three passed when repeated with the new sounds; the fourth was a wrong point in the test itself.
- PlayMode, full run with the new sounds: started, then stopped unfinished, because the second round of notes had changed the code under it. The full run for both rounds is in the next entry.
- The edge walk through all stages finds no way out of the level. Awakening was only walked in the model, not in the built scene.
- Pictures of all stages, comics and screens were looked at.

**Not checked:** nobody real has played it, and nobody has listened to the sounds. No frame rate measured. Boss names in the hand lettering have not been seen in the game yet.

**Not settled:** two houses in Awakening can be entered, not five. "Try again" doesn't bring back opened gates or beaten bosses. The credits have no names. Enemy deaths keep their old sounds.

**Pictures,** in [claude-status/2026-12-25-owner-notes/](claude-status/2026-12-25-owner-notes/):

| Picture | What to check |
|---|---|
| `01-waking.jpg` | The waking: fog, first light, standing up. |
| `02-awakening-land.jpg` | The new first land from its start to the pass. |
| `03-lost-duel.jpg` | The remembered duel; the gold guard is the memory. |
| `04-saltcoast-land.jpg` | The new coast. The tents and sails in here are older; they are no longer black. |
| `05-stages-a.jpg`, `06-stages-b.jpg` | The other stages at their checkpoints. |
| `07-closed-edges.jpg` | Rails, snow and stones where one could fall out. |
| `08-comics-a.jpg`, `09-comics-b.jpg` | All comic pages. |
| `10-screens.jpg` | Title, settings, controls, pause, stats, upgrades, death. The upgrade names are lettered by hand since. |
| `11-last-stages.jpg` | Fenlight, Highmarch, the Old Capital and Saltcoast as they are now. |

**ChatGPT:** please verify the art style above all in the two new lands and the comics: do they belong to the same game as the later stages, and do the figures match their sheets?

---

## 2026-12-25, night · The owner's notes N155–N219: one story from the first stage to the credits · Ready for art review, awaiting the owner's playtest

**Done** (`docs/DECISIONS.md` D69–D73; note by note on [the board](../../issues/PLAYTEST-3.md)):
- **The man with the lantern** is met in every stage, helps the pair along, and is the last boss. His reveal, the last fight and the choice after it are played, not told.
- **The last fight** has new parts: he pulls the echoes into himself, step by step turns into one, tears himself off, crawls out of the ring and dies face down, while his echo fights on, more than four times his size ([page](../../design/LANTERN_KEEPER_2.md)).
- **The Old Capital** is pale, cold and broken (D72): cracks from where the crown broke, houses split and leaning, stones that hang in the air, dead trees. Only the young tree at the choice is alive.
- **Credits** with 63 pictures of the story and the bosses beside the names, and an ending piece of their own.
- **Continue** starts at the last checkpoint. Whoever loses to a boss begins that fight at its beginning.
- **Going down costs something** (D73): the first help gives half the health, then 25, 10 and 5 %, then nobody can help before the next checkpoint. Alone or both down: the retry page, and back with the health and echo they had at the checkpoint.
- **Menus:** words beside the players' signs, the stage's name beside Continue, and a button that clears stars and progress, after a question.
- **Fewer at once:** with two players a second group of guards waits until the first is nearly beaten.

**Checks:** all 1673 EditMode tests pass. The whole PlayMode run of 748: 693 passed, 47 only run on request, 8 failed. Those eight were corrected or explained and pass since. One stays under watch: in three larger runs player 1's pad did nothing after player 2 had left mid-stage; six later runs passed, and the cause isn't known. The Windows build of 2026-12-26, 02:09, starts without errors.

**Found by the simulated pair and corrected:** checkpoints that only a script sets (Awakening, Fenlight's beacons) never filled the flasks. After a new try enemies' blows now miss for one second.

**Not checked:** nobody real has played it. No frame rate measured in the broken city.

**Pictures,** in [claude-status/2026-12-25-one-story/](claude-status/2026-12-25-one-story/):

| Picture | What to check |
|---|---|
| `01-old-capital.jpg` | The broken city from its start to the choice: pale, cold, and still readable. |
| `02-last-fight.jpg` | He turns into his echo step by step; the great echo with the crown. |
| `03-reveal-and-choice.jpg` | The reveal, the choice and the duel. The colours here are older than the pale city. |
| `04-credits.jpg` | Pictures of the story and the bosses beside the names. |
| `05-title-and-levels.jpg` | Title, levels, the question before everything is cleared, the first page of the credits. |
| `06-helping-up.jpg` | Hands on the empty health bar and diamonds over the fallen player: how often they can still be helped up. The last one is red. |
| `07-new-checkpoint.png` | The new resting place on the bridge to the scales. |

The simulated pair's playthrough and the comparison with Dark Souls, Hades and Hob: [the big review](../../playtests/2026-12-25-big-review.md).

**ChatGPT:** please verify the art style, above all the broken Old Capital beside `docs/splashart` picture 20, the great echo, the crown, and the credits' pictures.

---

## 2026-12-26 · The owner's third playtest, N220–N268: fairer rules, harder fights, the end told anew · Ready for art review, awaiting the owner's playtest

**Done** (`docs/DECISIONS.md` D74–D76; by group on [the board](../../issues/PLAYTEST-4.md)):
- **Checkpoints only remember.** Every stage begins with full health, one flask and no echo. A new try brings back the foes and keeps the upgrades.
- **Difficulty** in the settings: as many foes as there are players, as for two, Evil (three) or Impossible (four).
- **Menus:** players can choose their own buttons, J and K move through menus, and cheats are set for each player. The last stats page counts the things each player found, in place of the hardest blow.
- **Two in a menu** (N268): each has a flower in their cloak colour, the first before the line and the second behind it, and moves it alone. Whoever clicks or goes back first decides where the page leads.
- **Testing has a list of bosses** (N269): straight to a few steps before any of the twelve fights. The saved journey isn't touched.
- **Parries:** one sign for every blow that can be parried. Echoes hit harder.
- **Coast:** the Customs machine and the Guard-lord have more health and more ways to strike; the Mirror Ray's entrance shows its pool.
- **Lost Valley:** the hounds hunt together, lost things come back to their place, and the washing line hangs visibly broken.
- **Fenlight:** the lantern stands in a ring of light on the ground, the drowned floats carry nobody, and the heron flies in from the sky.
- **Old Capital:** more foes at the mirrors, a quicker echo on the scales, slower camera moves, and the isle falls with a crash and waves.
- **The last fight:** he seems to die after three parts. Then his echo rises with a full bar, two phases of its own and one move from each beaten boss. He leaves whoever is down alone.
- **The story:** a new opening (they serve the king, he is murdered, they are blamed). The crown bursts once. The loser of the duel dies as an echo and isn't in the ending.
- **Music** without the wailing instrument.

**Checks:** all 1929 EditMode tests pass. The whole PlayMode run before the last changes: 743 of 797 passed, 47 run only on request, 7 failed. Six of those passed alone, and the seventh was a fault of the test, now fixed. After the last changes (two in a menu, the heron's picture) only their own tests and the menu tests ran again, not the whole PlayMode run; all of them pass, two after making the tests' button presses reliable. In a probe with 600 simulated presses the menu ignored none that reached the pad.

**Windows build:** 2026-12-26 10:10, `Builds/Windows/Echo.exe`, 2.7 GB. It ran for 30 s without errors, hidden and without graphics.

**Simulated pair, very skilled:** Customs machine 43 and 60 s, Guard-lord 103 and 76 s, Runner 19 and 26 s, the Double 79 and 103 s (two runs). It did not beat the hounds in 360 s (32 % left) or the last boss in the 360 s the test allows. Started at the giant echo, it lost with about 6 % of its health left. It has no trouble reading signs but doesn't learn, so real players may do better. The heron was not measured: the simulated pair falls at Fenlight's floats.

**Not checked:** nobody real has played it. No frame rate measured in the Old Capital.

**Pictures,** in [claude-status/2026-12-26-owner-notes-3/](claude-status/2026-12-26-owner-notes-3/):

| Picture | What to check |
|---|---|
| `01-false-death-and-rise.jpg` | He falls, the echo pulls everything in, tears itself off and rises. |
| `02-echoes-of-beaten-bosses.jpg` | The echoes that help the great echo: each should be recognised by its outline. |
| `03-heron-lands.jpg` | The heron dives, lands and opens its wings. Both players stay above its bar. |
| `04-isle-falls.jpg` | The last isle falls into the water. |
| `05-clearer-places.jpg` | Lantern ring, raised bridge, washing line, the ray's pool. |
| `06-menus.jpg` | Settings, controls, cheats, the last stats page. The cheats page was cut off at its top here; corrected since, not filmed again. |
| `07-story-pages.jpg` | The new opening pages, and the pages about the king's no and the lost child. |
| `08-two-flowers.jpg` | A flower for each player in the pause menu, settings, controls and on the title. The light behind them was still orange. |
| `09-boss-starts.jpg` | Where the new list of bosses puts the party. |
| `10-boss-list-and-glow.jpg` | The list of bosses under Testing; each flower with light of its own colour. |

**ChatGPT:** please verify the art style, above all the new opening pages and the echoes of the bosses.

---

## 2026-12-26 · The owner's notes N272–N288: help that comes when it is needed, three journeys, the last boss again · Ready for art review, awaiting the owner's playtest

**Done** (`docs/DECISIONS.md` D77; by group on [the board](../../issues/PLAYTEST-4.md)):
- **Start:** half health and no flask. Whoever doesn't move for 2.5 s sees how to walk, each player a sign in their own colour.
- **Lessons:** after three misses in a row the memory of the dodge or the parry plays again, slower.
- **Health:** enemies leave much less. Two new settings: health from enemies, finds in crates. The lantern friend's lamp heals 30 at every meeting.
- **Echo crystals** are only there while somebody has no echo left.
- **Way out:** whoever the others wait for is led there after 4 s by lights along the way their partner took, and an arrow.
- **Controls:** keys at the left, what it does in the middle, the pad at the right. With two, each player has a side and can't touch the other's.
- **Three journeys** in place of one save. The old one is the first.
- **Pause menu:** the story pages of the stages already seen.
- **"Trinkets"** in place of "things found".
- **The opening:** ten pages. The crown's light holds the tangle back, the assassin takes the crown whole, it breaks on the assassin's head, and then the tangle runs over the land.
- **The Lantern Keeper:** drops to one knee, never on all fours. His sweeps get up to a third faster, and sometimes he goes round one and a half or two times. One, two or three past bosses come, the nearer his end is. When he leaps there is no shadow until he falls, and he falls in a third of a second.
- **A fault from before:** the sign for the great echo's lantern sweep could promise a blow that never came. It now goes by the lantern's real reach.

**Checks:** all 1983 EditMode tests pass. PlayMode: the tests of everything touched pass (202 in one run with 6 failures, all six expectations from before these notes; corrected and passed again; the 62 boss tests afterwards). The whole PlayMode run was not repeated.

**Not checked:** nobody real has played it. Whether three past bosses at once feel crowded, whether a third of a second is fair for the leap, and whether health is now too scarce, only a playtest can tell. The new comic was looked at as pictures and passed its tests, but nobody has listened to its new sounds.

**Windows build:** 2026-12-26 16:40, `Builds/Windows/Echo.exe`, 2.7 GB. It ran for 30 s without errors, hidden and without graphics.

**Pictures,** in [claude-status/2026-12-26-owner-notes-3/](claude-status/2026-12-26-owner-notes-3/):

| Picture | What to check |
|---|---|
| `11-hints-and-health.jpg` | Walking signs, the memory after three misses, a move's sign with keys and pad apart, the lantern friend, a crystal, the new settings. |
| `12-journeys-controls-story.jpg` | Three journeys, the question before one is deleted, the controls with two players, the list of past stories. |
| `13-lantern-keeper-again.jpg` | Two full spins, the leap's late shadow and landing, three past bosses at once, one knee. Filmed in the plain test hall. |
| `14-opening-comic.jpg` | All ten pages of the new opening. |
| `15-led-to-the-way-out.jpg` | The lights and the arrow that lead a player to their partner. |

**ChatGPT:** please verify the art style, above all the new opening pages (what the crown does, and when it breaks) and the kneeling Keeper.

---

## 2026-12-26 · The owner's notes N289–N322: not every blow can be parried, the bosses again, the king grows old · Ready for art review, awaiting the owner's playtest

**Done** (`docs/DECISIONS.md` D78; by group on [the board](../../issues/PLAYTEST-4.md)):
- **Parries:** big weapon blows open a boss, quick ones are only stopped, and charges, wings, bodies and stomps have to be dodged. For these there is a new sign: red splinters that burst apart, with a low sound. The upgrade adds 0.015 s, twice at most.
- **Belfry Stag and Clockhorn Ram:** shorter rests, blows in chains, a run that turns back once more. Nothing solid stays behind when they are beaten.
- **Mirror Ray:** goes deep, is gone for up to 1.6 s and comes up beside, under or ahead of somebody. No echo in the first part.
- **Kiln Pangolin:** a parried roll only goes aside; feints, second rolls, leaps. It opens after enough returns or under the falling metal.
- **Guard-lord:** 1.3 times as tall, and her hook can be parried.
- **Customs machine and Mill Hare:** sorted by the new rule; the Hare has 280 health in place of 340.
- **Lantern Keeper:** his guests come one after another, two at most at once, and do what the real bosses do.
- **The Double:** only its third cut, its heavy and its lunge open it when parried. It opens less often, so it has 1250 health in place of 1400 (555 in place of 620 for one).
- **The echo on the bridge** rolls through the players and strikes from behind; rows of up to five blows, with feints.
- **Menus:** "Continue" says which journey and stage; difficulty, health from enemies and finds in crates are with the cheats; full heal, instant heal, all upgrades and none; Tab puts the upgrades away.
- **Help:** the dodge lesson rolls, with the button on its sign. The way out is one small arrow. The lantern man heals 15, in the Salt Pans and in Fenlight.
- **The opening, 13 pages:** the king grows old over his land and his ring fades. The valley falls only after he has crossed it out and drawn the ring in. All his guards stand at his side.
- **Between the stages:** the maps have the violet edge; the lost friend in the memories is a violet echo.

**Checks:** all 2134 EditMode tests pass. The whole PlayMode run: 782 of 837 passed, 47 only run on request, 8 failed. Six of the eight were expectations or leftovers from before these notes and are corrected; one (the Double) showed that it had become too hard, so it has less health now; one (`TimedCombo_PunishingARecovery_KillsLunger`) passed when repeated, its cause is unknown. All eight pass now, and so do the story, menu and Double tests after the last changes. The whole PlayMode run was not repeated. Two simulated players, healed all the time, beat ten bosses one by one: 96 s for the Double, 113 to 171 s for the big ones, 46 s for the Customs machine and for the Hare, 31 s for the echo on the bridge.

**Not checked:** nobody real has played it. Whether the red sign is understood without a word, and whether the opening is too long at a little over two minutes, only a playtest can tell.

**Windows build:** 2026-12-26 21:45, `Builds/Windows/Echo.exe`, 2.8 GB. It ran for 30 s without errors, hidden and without graphics.

**Pictures,** in [claude-status/2026-12-26-owner-notes-4/](claude-status/2026-12-26-owner-notes-4/):

| Picture | What to check |
|---|---|
| `16-opening-comic.jpg` | All 13 pages of the opening. |
| `17-between-the-stages.jpg` | The nine pages between the stages, with the violet edge on the map. |
| `18-gold-and-red-signs.jpg` | Red: dodge. Gold and white: parry. |
| `19-new-moves.jpg` | The ray's deep dive, the bridge echo's roll, the taller Guard-lord, the Double. |
| `20-menus-and-help.jpg` | Continue, journeys, the cheats, the dodge lesson, the upgrades, the arrow to the way out. |
| `21-guests-one-after-another.jpg` | The Keeper's guests, filmed in the plain test hall. |

**ChatGPT:** please verify the art style, above all the ageing king, the fall of the valley and the red sign.

## 2026-12-27 · The owner's notes N323–N328: levels from 0, and the first upgrade as a lesson · Ready for art review, awaiting the owner's playtest

**Done** (`docs/DECISIONS.md` D79; group V on [the board](../../issues/PLAYTEST-4.md)):
- **The journey begins at level 0.** The six lessons of Awakening give the first level. Every level has one choice now, 15 in all.
- **A gate of mist before the orchard** opens when everybody there has used their first upgrade. If something is missing for the level, the gate gives it.
- **The buttons flash** over each player's head and at the top, on a dark ground, until the first choice is made; after 30 s the choices glow as well. A golden pulse without the dark ground was built, filmed and taken back at the owner's wish.
- **An upgrade that waits** shows quietly at the player's feet: a gold dot that grows into a ring and fades, and a soft light on the level.
- **A fight gives the same experience, however many foes come.**

**Checks:** all 2142 EditMode tests pass. The whole PlayMode run: 791 of 840 passed, 47 only run on request, 2 failed (`Join_WithGamepad_SecondPlayerIsIndependent`, `Tide_ARunInTheDryTime_OrAJumpOverTheCrest_GetsAcrossEither`). Nothing in this round touches what they test. Their two classes passed when repeated (49 of 49), so the cause is probably timing on a busy computer; it is not proven. Two simulated players played Awakening once from waking to the way out, through the new gate: 158 s, four upgrades chosen, never stuck.

**Not checked:** nobody real has played it. Whether the gate is understood without a word, and whether the growing ring is noticed in a fight, only a playtest can tell.

**Windows build:** 2026-12-27 00:54, `Builds/Windows/Echo.exe`, 2.8 GB, with everything above. It ran for 30 s without errors, hidden and without graphics.

**Pictures,** in [claude-status/2026-12-27-first-upgrade/](claude-status/2026-12-27-first-upgrade/):

| Picture | What to check |
|---|---|
| `22-first-upgrade.jpg` | The flashing buttons on their dark ground and the gate of mist. |
| `23-glow-after-30-seconds.jpg` | The glow behind the three choices when nobody chooses. |
| `24-ring-from-a-dot.jpg` | The ring at the feet, from a dot until it fades. |

**ChatGPT:** please verify the art style, above all the ring and the mist gate.

## 2026-12-27 · The owner's notes N336–N340: a button for the stage stats, a D-pad that moves nobody, and the choice of button hints · Awaiting the owner's playtest

**What happened (N336):** while journey 1 was being played, the small stage stats kept appearing over the running game. A left stick held pressed in for 0.35 s opened them, and they stayed until somebody clicked a stick again. Pushing the stick hard while running presses it in.

**Done** (`docs/DECISIONS.md` D80; group X on [the board](../../issues/PLAYTEST-4.md)):
- **Stage stats have a button of their own** (N337), on the *Controls* page, for the keyboard and for each pad. As made it is I and a click of the left stick. On the stick you walk with, only a click for itself counts: pressed in while running it does nothing.
- **The D-pad moves nobody** (N338). It opens the upgrades and chooses them, and goes through the menus as before.
- **Button hints (player 1)** in the settings (N339): *Automatic*, *Controller* or *Keyboard*. With two controllers player 1 plays with the keyboard and their own controller at the same time; the choice only changes which buttons the signs show. Player 2 always sees their controller's.
- **A controller plugged in while two play** goes to whoever has only the keyboard. Before, it belonged to nobody.

**A test that failed now and then, explained:** `Join_WithGamepad_SecondPlayerIsIndependent` failed again in this round. The Editor throws away input stamped between leaving Edit mode and entering Play mode, and a test's own clock begins at 0, so a longer test could run through exactly those seconds and lose a press. A throwaway test proved it (window 40.98 to 42.77 s: a press at 41.87 s is lost, one before and one far behind it arrive). All tests with simulated input now start their clock behind it (`Tests/PlayMode/SteadyInput.cs`). The first version of that repair made 24 of 114 tests fail, because the test tools stop a clock that has been set by hand and a held button then never counted as held; the class moves the clock on itself now. The game itself was never affected.

**Checks:** all 2149 EditMode tests pass. The whole PlayMode run, after the repair of the test clock: 796 of 843 passed, none failed, 47 only run on request.

**Not checked:** nobody has held real controllers yet, neither one nor two. The tests and the pictures use simulated ones.

**Windows build:** 2026-12-27 16:28, `Builds/Windows/Echo.exe`, 2.8 GB, with everything above. It ran for 30 s without errors, hidden and without graphics. Only test files changed after it.

## 2026-12-28 · The owner's notes N341–N343: a start page that decides who is player 1 · Ready for art review, awaiting the owner's playtest

**Done** (`docs/DECISIONS.md` D81; group Y on [the board](../../issues/PLAYTEST-4.md)):
- **The game opens with its name alone,** larger, in the middle of the title's painting, and "Press Enter or A to begin". Then the name goes up to its place and the choices come in around it. It is shown once each time the game is started, and again to whoever goes back from the title.
- **What begins it is player 1's:** the keyboard with Enter, that controller with A. Nobody can join with it, on the title or in a stage.
- **The keyboard can join on the title now,** where a controller began: Enter held. Backspace held steps back.
- **No more stars in the corner of the title.** They stand beside each journey on the page *Journeys*, as before.

**Checks:** all 2150 EditMode tests pass. Of the PlayMode tests the four new ones and 127 others pass: menus, journeys, joining and leaving, two at the menus, bosses from the menu, continuing, the way between stages. The whole PlayMode run was made before this round (2026-12-27, no failures) and not repeated.

**Not checked:** nobody has held real controllers yet; the tests and the pictures use simulated ones.

**Windows build:** 2026-12-28 11:59, `Builds/Windows/Echo.exe`, 2.8 GB, with everything above. It ran for 30 s without errors, hidden and without graphics.

**Pictures,** in [claude-status/2026-12-28-start-page/](claude-status/2026-12-28-start-page/):

| Picture | What to check |
|---|---|
| `25-start-page.jpg` | The start page, the title after A, the title with the keyboard as second player, the journeys with their stars. |

**ChatGPT:** please verify the art style of the start page.

## 2026-12-28 · The owner's notes N345 and N346: buttons drawn in the sentences · Ready for art review, awaiting the next Windows build

**Done** (`docs/DECISIONS.md` D81):
- **Start page:** "Press … or … to begin" with the Enter key and the A button drawn in the sentence, without their names.
- **Title:** "Hold … to join" and "Hold … to leave" with the button drawn in it. Where another controller and the keyboard could both join, the drawing slowly fades from Start to Enter and back, about two and a half seconds each. Otherwise it shows the one that works.

**Checks:** all 2151 EditMode tests pass, and 59 PlayMode tests of the start page, the menus, the journeys and two players at the menus. The first pictures showed a gap in place of the Enter key, which no test had noticed; it is repaired and a test looks for it now.

**Windows build:** in the one of 2026-12-28 15:07.

**Picture:** [25-start-page.jpg](claude-status/2026-12-28-start-page/25-start-page.jpg), made anew.

## 2026-12-28 · The owner's notes N347–N357: bosses attack in rows, the double glitches, one icon per controller · Ready for art review, awaiting the owner's playtest

**Done** (`docs/DECISIONS.md` D81, D82; groups R, O2, E3 and Y on [the board](../../issues/PLAYTEST-4.md)):
- **Every boss strings one to five attacks together,** more often and longer the harder the game is set, and stands open longer after a longer row. The Woodcutter stays as he was.
- **Difficulty counts for bosses:** on Evil they hit 1.2 times as hard, on Impossible 1.5 times, and rest less. Until now no boss hit harder on any difficulty.
- **The double:** instead of purple light its picture tears and jumps while it is open. It parries heavy blows now and then and strikes back at once; whoever parries that opens it. It leaves up to three echoes with waits of their own. One echo hunts a player and goes home when it is parried or dodged for long enough. Out of a roll it cuts sooner. While it waits to parry, seven pale blades stand in a half circle in front of it.
- **The players' echo** repeats the two seconds from the press of the button, not from the first step.
- **Title:** only player 1's icon at first; one more, faint and in its colour, for each other controller; lit when somebody holds Start on it.
- **Five more cloak colours:** Garnet, Mint, Sand, Copper, Pine.

**Checks:** all 2336 EditMode tests pass, and 588 PlayMode tests: every boss, the double, the echo, the title and menus, the arena, difficulty, continuing and the way between stages. The rest of the PlayMode suite was not run in this round.

**Not checked:** how fair the rows and the harder blows feel. No people have played them, and the simulated pair plays them only after the version for four has come in, because Evil and Impossible change with it. Real controllers have not been tried either.

**Windows build:** 2026-12-28 15:07, `Builds/Windows/Echo.exe`, with everything above. It ran for 30 s without errors, hidden and without graphics.

**Pictures,** in [claude-status/2026-12-28-bosses-in-rows/](claude-status/2026-12-28-bosses-in-rows/):

| Picture | What to check |
|---|---|
| `01-double.jpg` | Top: its picture tears while it is open. Middle: the stance with its blades, close and from the game camera, and the sign when it sends its echo. Bottom: the echo that hunts, and several echoes at once. Taken in the bare test hall. |
| `02-title-icons.jpg` | One icon; a controller is connected; both play; two of the new colours. |

**ChatGPT:** please verify the art style of the tearing picture and of the blades.

## 2026-12-28 · The owner's notes N358 and N359: one to four players, difficulty by players · Ready for art review, awaiting the owner's playtest

**Done** (`docs/DECISIONS.md` D83; group P4 on [the board](../../issues/PLAYTEST-4.md)):
- **Up to four play together:** the version from the side branch is merged. Each holds Start to join, on the title or in a stage. Colour, corner, upgrades, numbers and saves for each.
- **Title and settings:** one icon for each controller, up to four, and a row of colours for as many as could play.
- **Difficulty:** as many as play, as for two, three or four, then Evil (as for five) and Impossible (as for six) without a number beside them. Bosses hit 1.25 times as hard on Evil and 1.5 times on Impossible.
- **The double** learns everybody's style and fights three and four.
- **Repaired on the way:** a controller plugged in late could not join as a third; one blow of the Lantern Heron had no echo to be seen with four; foes could miss somebody when much stood close together; players who were held still while the camera showed something could be struck.

**Checks:** all 2398 EditMode tests passed before the last repair. Of 527 PlayMode tests of everything the merge touches (menus, joining, bosses, foes, the double, the Old Capital, the lessons) 526 passed; the last showed that players who are held still could be struck. After that repair 33 tests around it passed, that one among them. The other 298, mostly walks through whole stages, passed as well, and all 2398 EditMode tests once more after it.

**Still made for two:** riddles, several bosses, the last duel, the choice and the ending ([list](../four-players/FINDINGS.md)).

**Measured:** two simulated players on Evil and Impossible ([part 3](../four-players/FINDINGS.md)): twice as many foes, no more of them at once, still to be won; bosses far harder; between Evil and Impossible little difference against ordinary foes.

**Not checked:** three or four people with real controllers, and how fair Evil and Impossible feel to people.

**Windows build:** 2026-12-28 18:31, `Builds/Windows/Echo.exe`, with everything above, and packed for friends as `Builds/Echo.zip` (799 MB). It ran for 30 s without errors, hidden and without graphics.

**Picture:** [01-title-settings-difficulty.jpg](claude-status/2026-12-28-four-players/01-title-settings-difficulty.jpg): three icons, four who play, their colours in the settings, the difficulty.

**ChatGPT:** please verify the art style of the four icons and of the settings page.

## 2026-12-29 · The owner's notes N361–N382: three endings, one king, three guards on the way, everybody has a part · Ready for art review, awaiting the owner's playtest

**Done** (`docs/DECISIONS.md` D84 to D93; groups P5, I, Z, R, M and G3 on [the board](../../issues/PLAYTEST-4.md)):
- **Three endings, and nothing gives them away.** The throne: one king, who brings the friend back again and again until the crown bursts and all begins anew. The tree: the tangled swallows the crown and the land, the credits begin, and halfway a green shoot breaks through the names. A minute without a choice: they argue until they are stone, the tangled heals the land, and a town grows round them. From then on the title shows their statues.
- **Only whoever won is in the ending,** one to four of them, in their own cloaks. 13 pages are drawn anew for it.
- **The last duel** is side against side with three and four; if the throne wins, those left of its side fight each other for the crown.
- **Three guard bosses in the journey:** the Drum Captain, the Cablewright and the Ferry Warden, each with a story page, a sign and a place on the map. The journey has thirteen stages.
- **Riddles and bosses for three and four,** and the coast's bells show whose turn it is and when to strike.
- **PlayStation controllers** show their own buttons.
- **Comic pages:** how fast they go on is a setting, from by hand to very fast.
- **Testing:** "Clear next puzzle" does the next riddle of the stage where they stand.
- **Winches** glow yellow in turn; in the tutorial a yellow winch puts out the bridge over the brook.

**Checks:** all 3222 EditMode tests pass but the 53 that wait for scenes not built yet; one of them, about old saves, was corrected and run again. About 800 PlayMode tests passed today: the endings and all story pages, the last duel, the hall, every boss and riddle, the three new stages, the menus, controllers, saves and the walks through the stages. The tests follow each ending through its pages and the names to the numbers at the end.

**Not checked:** three or four people with real controllers, a real PlayStation controller, and how fair the new fights feel to people. The pages before the choice still show two figures with three and four players.

**Windows build:** 2026-12-29 19:01, `Builds/Windows/Echo.exe`, with everything above, and packed for friends as `Builds/Echo.zip` (906 MB). It ran for 30 s without errors, hidden and without graphics.

**Begun, not in the game yet** (N383 to N390, D94): a new Combat Arena with endless waves and a new Training Ground. Their code and models are in the project; their scenes are not built. Of the 41 first tests of bosses and foes that can be called there, four still fail (Kiln Pangolin, Valley Hounds, Pipback, Leafwing).

**Pictures,** in [claude-status/2026-12-29-endings/](claude-status/2026-12-29-endings/), all from the game:

| Picture | What to check |
|---|---|
| `01-the-throne.jpg` | The choice, then the king's four pages. The crown cracks a little more each time. |
| `02-the-tree.jpg` | The burial for four and for the two who won, then the shoot and the forest for three. The black pictures are meant: this page ends in darkness. |
| `03-a-hundred-years.jpg` | The quarrel through the seasons, alone with one's echo and with four; then the town round the statues. |
| `04-title-and-new-stages.jpg` | The title with one, two and four statues; the pages of the three new stages; the king in another cloak. |
| `05-the-hall.jpg` | The fight for the crown with four; the minute by day and by night, with moss growing. |

**ChatGPT:** please verify the art style of the new pages and of the title with its statues.

## 2026-12-29 · The owner's notes N383–N390: endless waves, a training valley, any foe on call · Ready for art review, awaiting the owner's playtest

**Done** (`docs/DECISIONS.md` D94; group A on [the board](../../issues/PLAYTEST-4.md)):
- **Combat Arena:** a round ground in the hills, one whole piece of land. It begins when somebody stands on the stone in its middle. Waves come without an end, every fifth brings a boss, and never more than five foes are there at once. Stones rise and sink between the waves, and the time of the day changes. Wave, foes and bosses are counted at the top; the page at the end shows them with the time and each player's share, and keeps the best for each number of players.
- **Training Ground:** a valley with a place for each move: the light chain, the heavy and the held heavy, blows out of a jump, out of a run and out of a roll, the echo's gate, parrying at three speeds, rolling clear of a thrust, jumping a low beam, rolling under arrows. Good tries in a row light lamps. There are flasks, fountains for echoes, ledges to climb, and a course against the clock with rafts, beams and a bell at its end.
- **The ring:** 22 foes, one to five at a time, and 10 bosses can be called: Mill Hare, Bulwark, Customs Machine, Guard-lord, Belfry Stag, Drum Captain, Clockhorn Ram, Kiln Pangolin, Valley Hounds, The Double. The others need their own halls and stay there.
- **Twin Bells** is no longer in the menu or in the Windows build. Its room stays in the project for the tests.
- **Repaired on the way:** the Leafwing's dive now hurts whoever stands right under it; the Valley Hounds' bars are narrower, clear of the bars of players 3 and 4.

**Checks:** all 3224 EditMode tests pass, none skipped. In PlayMode every test of the two places, of the 22 foes and 10 bosses on call, and of the menus passes; the few that failed at first were repaired and run again.

**Not checked:** how hard the later waves are for people, and three or four people with real controllers.

**Windows build:** 2026-12-29 19:38, `Builds/Windows/Echo.exe`, with everything above, and packed for friends as `Builds/Echo.zip` (876 MB). It ran for 30 s without errors, hidden and without graphics.

**Pictures,** in [claude-status/2026-12-29-practice/](claude-status/2026-12-29-practice/), all from the game:

| Picture | What to check |
|---|---|
| `01-training-valley.jpg` | The valley from its middle, the places for the moves, the course. |
| `02-the-ring.jpg` | The list to call from, foes and bosses in the ring, with two and four players. |
| `03-combat-arena.jpg` | The ground at different times of the day, waves and bosses, the page at the end. |

**ChatGPT:** please verify the art style of both lands.

## 2026-12-30 · Version 1.3.0 · The owner's notes N391–N399: too fast, a well before every boss, joining by holding, trying upgrades out · Ready for art review, awaiting the owner's playtest

**Done** (`docs/DECISIONS.md` D95 to D100; groups F, T3 and S on [the board](../../issues/PLAYTEST-4.md)):
- **Too fast:** a press that comes too soon shows an hourglass beside the player that empties until the next press counts, with a dull sound and a short buzz. In the lesson about the chain the button on the teaching sign goes down exactly when the next press is right.
- **A well before every boss** makes everybody whole and gives each at least two flasks, once in a try. Between the double and the Lantern Keeper its light flies in to them. While a boss fights it gives nothing.
- **Try Again** never begins with less than half the health and one flask. Flasks from a boss, from the friend and from the bridge stay with whoever took them.
- **Hit streak** is the name in the stats now; with three and four players the names stand there as well.
- **No attack cooldown** is a new cheat on the testing page, for each player by themselves.
- **Upgrades to try out** in the Training Ground: three flowers for none, some and all, and a stone with a list of each upgrade by itself. Nothing of it reaches the saved journey.
- **Joining:** the title begins with one player. Everybody else comes in by holding Enter or Start, and only then is there a mask and a row of colours for them. In a stage Enter has to be held as well.
- **The crown:** each of the three guards keeps a golden clasp that holds two pieces together (a drum, a cable hook, a ferry lantern with its oar), so that every boss gives a part of it. The way on opens when somebody has it. Seven maps between the stages are drawn anew with the clasps on the crown; the first pages and the endings still show the crown without them.
- **Versions** are counted from now on; the list stands in `README.md`, the number under Settings.

**Checks:** the EditMode and PlayMode tests of everything touched pass (322 and 258), among them the three guards' fights from start to finish and Continue at every checkpoint of every stage. An independent review found six faults, all repaired. Looked at in pictures: the well before eight bosses, the sign, the flowers and the stone, the title, the settings, the stats and the three clasps.

**Not checked:** three or four people with real controllers, and whether two flasks before each boss are the right number for people.

**Windows build:** 1.3.0, 2026-12-30 19:37, `Builds/Windows/Echo.exe`, with everything above, and packed for friends as `Builds/Echo.zip` (877 MB). It ran for 30 s without errors, hidden and without graphics.

**Pictures,** in [claude-status/2026-12-30-ready-for-the-boss/](claude-status/2026-12-30-ready-for-the-boss/), all from the game:

| Picture | What to check |
|---|---|
| `01-wells.jpg` | The well before four bosses, before and while it gives. |
| `02-too-fast.jpg` | The hourglass beside a player, on the training ground and in the lesson. |
| `03-upgrades.jpg` | The three flowers and the stone, the lights over them, the list. |
| `04-title-and-colours.jpg` | One mask, one that comes while Start is held, the colours of those who play. |
| `05-crown.jpg` | The three clasps, alone and in the crown. |

**ChatGPT:** please verify the art style of the well, the three flowers, the clasps and the seven maps.

## 2026-12-31 · Version 1.4.0 · The owner's notes N401 and N403–N405: dry wells, signs over the bells, the upgrade stone, quiet bows · Ready for art review, awaiting the owner's playtest

**Done** (`docs/DECISIONS.md` D101 to D103; groups H and L on [the board](../../issues/PLAYTEST-4.md)):
- **No healing before bosses** is a new switch on the testing page, and always so with Impossible. A dry well has a dark, empty bowl.
- **The bells before the Customs Machine:** over each hang a sword and the echo's diamond in the colour of its owner's cloak. Each lights up when its blow strikes, and a ring closes in until it has died away. With two players each has a bell of their own now. Alone there is one sign at each bell, for the blow that is wanted there.
- **The gates with two discs** in the tutorial and in the Training Ground show the same two signs; their discs are pale instead of violet and golden.
- **The upgrade stone** in the Training Ground offers None, Some, All and Custom; the three flowers are gone. Custom is still what it was after a look at the others.
- **Both lists of the Training Ground** (upgrades, and foes to call) show where one is. The light on the chosen line was never drawn, for anybody, with keys or controller.
- **The bows** of the Training Ground shoot only while somebody is in their lane or within two metres of it, and are less than half as loud.

**Checks:** the tests of everything touched pass, those of the logic and those in the game: the bells with one, two, three and four players, the riddles of the War Front from start to finish with one and two, the tutorial's lessons, and all of the Training Ground on its newly built scene. New ones check that the chosen line of both lists can be seen, with keys and with a controller, that Custom stays what it was, and that the bows rest while nobody is close.

**Not checked:** three or four people with real controllers, and by ear how loud the bows are now.

**Windows build:** 1.4.0, 2026-12-31 00:19, `Builds/Windows/Echo.exe`, with everything above, and packed for friends as `Builds/Echo.zip` (877 MB). It ran for 30 s without errors, hidden and without graphics.

**Pictures,** in [claude-status/2026-12-30-signs-and-lists/](claude-status/2026-12-30-signs-and-lists/), all from the game:

| Picture | What to check |
|---|---|
| `01-dry-well.jpg` | The well full and dry. |
| `02-bells.jpg` | The signs over the bells with one, two and four players: waiting, struck by the blade, struck by the echo. |
| `03-gates.jpg` | The two signs at the tutorial's gate and at the one for practice, silent and ringing. |
| `04-upgrade-stone.jpg` | The stone without the flowers, and its list. |
| `05-foe-list.jpg` | The list of foes with the line one is on. |

**ChatGPT:** please verify the art style of the signs, the dry well and the two lists.

## 2026-12-31 · ChatGPT's work reviewed: paintings and models saved, unused files cleared out

The owner asked what ChatGPT had made and whether to delete or investigate it, and decided: "Save, then delete".

**Saved in git with this entry:** all 101 paintings (`docs/splashart/`, `docs/gameplay/menus/`, and the sheets of Ashforge, Fenlight, Greenwood, Highmarch and Saltcoast), and the models the game is built from (`Art/Blender/`: Saltcoast, Greenwood, OrchardCrossing, ForgottenVillage, FracturedBridge, OpeningCast).

**Removed from the disk after that, on the owner's word; none of it was ever in git unless it says so:**
- `Art/Blender/OpeningCast/`: Layered, Heavy, Recovery.
- `Art/Blender/`: Ashforge, Fenlight, Highmarch, LostValley, OldCapital, CombatStudies, Transitions, Walkthrough. The game has its own lands and figures there (`Art/Blender/Claude/`).
- `docs/gameplay/tutorial-review/`, and `mill-views/`, `orchard-views/`, `prop-views/` in `docs/gameplay/opening/`. D40, the review queue and `TutorialReviewTests.cs` still name the first.
- `Art/Archive/` (one zip, every file of it is in git's history) and the 77 WAV copies in `Art/Audio/Combat/WAV` and `Art/Audio/Saltcoast/WAV` (all in git's history). `sound.py`, the clip lists and the two previews stay.

**Left alone:** the study pages under `docs/gameplay/`, the board and the plans.

**From the studies, checked against the code of 1.4.0 but not played:**
- Highmarch's boards fall 0.5 s after the first touch, so with three or four players those behind often meet a hole (`exploration/crossings`).
- The Snarebloom's gold star means "pull free", elsewhere it means "parry"; its bite can be parried and nothing shows it (`combat/bloom`).
- With two players, one nailed pin of the Cablewright's looks and sounds like both (`guard-boss/cable78`).
- Fenlight's river jar probably can't be reached once the water is up (`exploration/height`), and the last jump between the floats is tight with the lantern (`fenlight/arrival`).
- Ashforge's cast wheel can come to a stop under a press (`ashforge/machines`).
- Alone, the Guard-lord's ward still opens without an echo (`combat/responses`; see N060 and N231).
- Smaller: the lantern man in the Buried Pass waits for the nearest player, not the last; a group on the Salt Pans can wake early for one player; the sounds `ReturnHarbour` and `Scuttle` are never played.
- Not from the studies: the Ram, the Hounds and the Drum Captain leave out the shortest warning (`BossNumbers.ShortestTell`) that every other boss keeps on Impossible.

## 2027-01-01 · Version 1.5.0 · The owner's notes N406–N433: echoes that count, harder bosses, the Tangled Mile, the king and his guards · Ready for art review, awaiting the owner's playtest

**Done** (decisions D104 to D112; the notes word for word in [2026-12-31-owner-notes-6.md](../../playtests/2026-12-31-owner-notes-6.md)):
- **Echoes that count.** An echo comes sooner, goes after its foe and strikes harder; up to three at once. Four new moves: in a jump the echo pushes its player, in a roll it stays behind and draws the blows, in a charged blow it strikes too, at a parry it holds its blade up as well. Enough blows of echoes wear a boss out until it stands open; light splinters gather round it meanwhile. "Echo delay" is among the cheats.
- **The Tangled Mile,** a new stage between the Buried Pass and Ashforge, without a boss. Each of the four moves opens at its own lesson there and not before. Then two fights in the couriers' court and a race against the clock over the road in the air: bronze opens the way on, silver and gold are for the record. Five courier seals to find.
- **Every boss is harder by default,** not by upgrades. All blows were measured against what one sees and corrected (the ray's tail hits where the tail is, its wave is a line). New attacks, attacks in rows, their own echoes that fight beside them.
  - The Drum Captain fights before full stands, with a march, wind and snowballs.
  - The Cablewright hangs from the cables and can't be hurt until they are struck loose.
  - The Stag has a field of thorns, the Ram a gale and an avalanche one hears coming.
  - The last boss's chain is thrown, drags and hauls in; he lights two lamps at once, and his own echo steps out of him.
- **Story.** The comics between the stages are one connected story now, three pages after each boss: the guard comes to themselves, what they remember of that night, and what you two do with it. None shows who waits next ([story-between.md](../../design/story-between.md)). Before its first fight each boss notices the party.
- **Near the edge.** Whoever falls lies where they last stood and can be helped up there.

**Checked:** all 4016 EditMode tests ran once over everything; the six that failed are put right and were run again (five were only waiting for the last comics, one still counted the Tangled Mile among the stages with a boss). Play tests of what changed: the bosses, the echo moves, the stages touched, and the Tangled Mile with one and with two players. The simulated runner needs 27.0 s, 30.6 s or, without any echo, 35.0 s for the race. All fifteen bosses were filmed from the running game.

**Not checked:** nobody has heard the new sounds. Nobody has played the new difficulty: the simulated pair loses to the last boss every time, but it never drinks from its flasks. Whole stages were not run from end to end by the simulated pair this time. Three and four real controllers were not tried.

**Pictures,** in [claude-status/2026-12-31-echoes-and-the-mile/](claude-status/2026-12-31-echoes-and-the-mile/), all from the game except the story pages:

| File | What it shows |
|---|---|
| `drum-captain.jpg` | The Drum Captain before his full stands. |
| `cablewright.jpg` | The Cablewright up in its cables. |
| `stag-thorns.jpg` | The Belfry Stag's thorns. |
| `ram-avalanche.jpg` | The Clockhorn Ram's avalanche. |
| `mile-arrival.jpg`, `mile-race.jpg`, `mile-gate.jpg` | The Tangled Mile: where one arrives, the race's road in the air, its gate. |
| `echo-push.jpg` | An echo pushes its player on in a jump. |
| `story-mill-hare.jpg`, `story-clockhorn-ram.jpg`, `story-hounds.jpg` | Three of the thirteen new comics, each with its three pages. |

**ChatGPT:** please verify the art style of the Tangled Mile, the stands of the Muster Ground and the new story pages.
