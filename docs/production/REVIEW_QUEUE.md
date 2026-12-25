# Independent review queue

Codex writes here. Claude reads before starting a task. Keep old findings, record resolution against new evidence. Only blockers return to the front of the board.

## 2026-12-24 · Antigravity Waves 5–6 (`gemini/integrated-wave6` @ `8955218`) · Built & automated-verified (awaiting owner playtest/sign-off)

- **Branch & build:** `gemini/integrated-wave6` (`8955218`; builds on `gemini/integrated-wave5` `5e4cea7`, `gemini/integrated-wave4` `fffa3b3`, and `main` `cfbfedd`).
- **Automated verification:** **918/918 tests green** (**818/818 EditMode** + **100/100 PlayMode**: `94` core regression + `6` Expanded 2P Campaign, Live Capture & Boss Edge-Case PlayMode tests), **0 C# compiler warnings, 0 shader warnings** (`EchoVignette._lightReach` wired + `EchoToon.shader` `Lamplit` fixed), and clean standalone Windows release build (`Builds/Windows/Echo.exe`). **No human sign-off yet.**
- **Resolution of Wave 4 Audit P0/P1 Visual & P2 Performance Items (`campaign-tour/REPORT.md`):**
  - **All P0 visual defects fixed & URP-verified ([`docs/playtests/p0-fixes/`](../playtests/p0-fixes/), `2a7c9d3`):**
    - `BuriedPass`: grounded west keep pier, smooth gradient snowfield eliminating checkerboard z-fighting, cleared banner.
    - `Ashforge`: removed stray origin molten cylinder, added 3D violet tree crests on all 13 banners.
    - `Awakening`: cleaned EditMode origin placeholders, fixed market stall dark roof patches, clad front plaza apron in mossy boulders & ferns, framed Mill Gate Ahead with gold keystone.
  - **All P1 visual defects fixed & URP-verified across all remaining stages:**
    - Wave 5 ([`docs/playtests/p1-fixes/`](../playtests/p1-fixes/), `657837f`): `SaltPans` (sculpted foreground limestone/salt boulders & cleaned curved stairs), `Highmarch` (forged iron wall brackets & floor sockets for yellow conduits, banner spear-finial bars, seated arch jamb).
    - Wave 6 ([`docs/playtests/w6-visual/`](../playtests/w6-visual/), `33ae007`): `Greenwood` (weathered cedar fallen trunk with buried mossy roots replacing camo log; warm golden-amber heartwood rings replacing neon pink pad near `StagArena`), `Fenlight` (planked iron-strapped dock crates, timber-ribbed canvas boat canopies, extended dusk fog `42–108m`, calm `HeronArena` water with no clipped foam over feet), `WarFront` (smooth meadow slopes eliminating brown flat-triangle cuts, cohesive flagstone curb spine with daisies).
  - **5-stage performance optimization (`ScenePerfOptimizer` + `PerformanceBudgetTests`, `795564d` & `0b32cd6`):**
    - Cut **`-1,689,711` shadow-pass triangles** and **`-393` shadow casters** across `Greenwood`, `WarFront`, `Fenlight`, `Awakening`, and `Ashforge`; enabled GPU instancing on **112+ environment materials** (`0` duplicate material groups across all 5 stages) with zero visual regression verified in [`docs/playtests/perf-pass/PERF_REPORT.md`](../playtests/perf-pass/PERF_REPORT.md) and [`docs/playtests/w6-perf/PERF_REPORT.md`](../playtests/w6-perf/PERF_REPORT.md).
- **Delivered Atmosphere, UI & Co-op Combat Craft:**
  - `BiomeAtmosphereVfx` (9 biome air particle profiles), `SunShaftRig`, `CombatImpactVfx` (blade hit flashes, co-op dash ribbons, Wave 6 dual radial gold-white `GuardBreak` shockwaves), and `CheckpointRefugeVfx` (golden shrine spire + flask-refill shimmer) (`f2e0148`, `1900a21`).
  - Redesigned `AbilityGuide` into a feathered dark-ink & warm-gold editorial ribbon with auto-suppression during boss fights, boss entrances, pause, and stage travel (`1900a21`).
  - Added `ExpandedCoopCampaignTests.cs` (`8b963b7`) and `CoopBossEdgeCaseTests.cs` (`8861ad6`, 4 PlayMode boss edge-case scenarios) and fixed a real co-op bug in `ProgressionHud.cs` (removed undocumented `<Gamepad>/select` drawer binding conflicting with P2's `Session/Leave`).

### Wave 5–6 visual, performance & live gameplay evidence awaiting owner review
1. **Live 2P co-op gameplay captures (6 PNGs with characters, HUD, Echo Flasks, Echo Vignettes, boss entrance & VFX):** [`docs/playtests/gameplay-live/`](../playtests/gameplay-live/) (`01_awakening_plaza_live.png` through `06_greenwood_live.png`).
2. **Wave 5 P0 visual fixes (BuriedPass, Ashforge, Awakening):** [`docs/playtests/p0-fixes/`](../playtests/p0-fixes/).
3. **Wave 5 P1 visual fixes (SaltPans, Highmarch):** [`docs/playtests/p1-fixes/`](../playtests/p1-fixes/).
4. **Wave 6 P1 visual polish (Greenwood, Fenlight, WarFront):** [`docs/playtests/w6-visual/`](../playtests/w6-visual/).
5. **Wave 5 & Wave 6 performance reports & zero-regression shots:** [`docs/playtests/perf-pass/PERF_REPORT.md`](../playtests/perf-pass/PERF_REPORT.md) (`Greenwood`, `WarFront`, `Fenlight`) & [`docs/playtests/w6-perf/PERF_REPORT.md`](../playtests/w6-perf/PERF_REPORT.md) (`Awakening`, `Ashforge`).
6. **Updated 8-stage audit tracker (all P0/P1 resolved):** [`docs/playtests/campaign-tour/REPORT.md`](../playtests/campaign-tour/REPORT.md).

### Owner decisions & human checks still pending (unchanged — human sign-off required)
- **Solo & 2P playtest of `Builds/Windows/Echo.exe` (`gemini/integrated-wave6` @ `8955218`)** and merge approval into `main`.
- **Human audio listening (Issue 22 — CRITICAL):** All 91 WAVs measure `< -1.3 dBFS` peak and `0.00000` loop seams, **but no human has listened to them yet** (see listen-first checklist below).
- **OFL font pairing sign-off:** Pick **Option A (*Cinzel* + *Inter*)**, **Option B (*Cormorant Garamond* + *Plus Jakarta Sans*)**, or **Keep `LegacyRuntime.ttf`** in [`docs/design/FONT_PROPOSAL.md`](../design/FONT_PROPOSAL.md).

---

## 2026-12-24 · Antigravity Waves 1–4 (`gemini/integrated-wave4` @ `fffa3b3`) · Built & automated-verified (superseded by Waves 5–6 above; awaiting owner playtest/sign-off)

- **Branch & build:** `gemini/integrated-wave4` (`fffa3b3`; builds on `main` `cfbfedd` which already merged Wave 1 Issues 1–16, 18, 19 & Small Faults #8–#11).
- **Automated verification:** **791/791 EditMode**, **94/94 PlayMode** (including `FenlightTests.ASnuffwing_GoesForTheLight_AndPutsItOut` 2/2 green), **1316 MB** Windows build (`Builds/Windows/Echo.exe`). **No human sign-off yet.**
- **Delivered scope:**
  - **Issue 17 (Early Terrain):** D51 continuous sculpted landscapes for Awakening (`-56.5%` enabled renderers, `d272873`), WarFront/Saltcoast (`Z=222..374`, `d272873`), and `TideLock.unity` coastal cove (`5049e63`).
  - **Issue 20 (Echo Vignettes & Boss Cards):** Wordless 10 s articulated posed-silhouette `EchoVignette` v2 (`ShatteredCrown`, `SplitCrest`, `EmptyTable`, `CrownShard`) with permanent world changes (`a32f8ce`) + non-blocking `BossEntrance` & `BossVictoryOverlay` slow-mo cards (`5671eed`, `2e857aa`). Claude's `StageTravel.cs`, `StageSummaryPanel.cs`, `StageExit.cs`, and `StoryPages` left untouched.
  - **Issue 21 (Menus, Save/Continue & Bugfixes):** Living painted menus with `0.35 s` per-stage background crossfading on `Levels`, tucked bottom-right `Testing` menu (`Levels` + cheats), `[Tab]`/`[D-pad ↓]` 2P upgrade drawer, persistent `JourneySave`/`Continue` + `◆ Hares: N` badge (`be889ec`, `3fbc051`, `9d8d9a1`, `14dce14`), and Snuffwing hover/lure fix.
  - **Issue 22 (Audio & Music):** 91-clip `AudioLibrary.asset` (`3e17341`, `0ea2369`, `27f65f1`) — 12 upgraded metallic combat SFX, 7 biome/boss looping stereo music tracks + `Music_Title.wav`, bespoke UI (`MenuFocus`/`MenuConfirm`/`MenuBack`) & Echo Flask (`FlaskDrink`/`FlaskRefill`/`HealthMote`) SFX, `MusicRig` boss crossfades, independent `SFX volume`/`Music volume`, surface footsteps (`Stone`/`Deck`/`Shallows`).
  - **Wave 3–4 Soulslike Combat, HUD & Co-op:** `HealthOrb`/`FlaskPickup`/stackable `EchoFlask` (`Q`/`LB`), Explode vs. Kneel enemy deaths, zero stationary turret-spinning (`CustomsMachine` ratchet-steps, `Bulwark` Slam lock & windup turn caps), alive `WarFront` soldiers/`AwakeningDirector`/`SentryCue`, `BossBar` chip drain & phase notches, enemy chip bars & light-hit flinch, co-op `ReviveRingVfx` + `EchoCrossfire` synergy arcs + leash tether shimmer, `LowHealthVignette`, and soft `MeleeMagnetism`.

### Visual evidence folders awaiting owner review
1. **Awakening & WarFront D51 terrain before/after (`29°` gameplay camera):** [`docs/playtests/early-terrain/`](../playtests/early-terrain/) (8 shots + `before/` baseline pairs: plaza, duel street, bridge, village/orchard, mill approach, War Front battlefield, Silent Road overlook).
2. **TideLock coastal cove before/after (`29°` gameplay camera):** [`docs/playtests/tidelock-terrain/`](../playtests/tidelock-terrain/) (`before_tidelock.png` vs. `after_tidelock.png`, `after_tidelock_gate.png`, `after_tidelock_overview.png`).
3. **Live Unity painted menus & stage preview crossfades:** [`docs/playtests/menus-live/`](../playtests/menus-live/) (`01_title_live.png`, `02_levels_awakening_preview.png`, `03_levels_ashforge_preview.png`, `04_levels_greenwood_preview.png`).
4. **Automated 8-stage visual & performance audit:** [`docs/playtests/campaign-tour/REPORT.md`](../playtests/campaign-tour/REPORT.md) (16 URP captures across all 8 campaign stages + renderer/triangle/material/collider hotspots).

### Owner decisions & human checks still pending
- **Human audio listening (Issue 22 — CRITICAL):** All 91 WAVs measure `< -1.3 dBFS` peak and `0.00000` loop seams, **but no human has listened to them yet.** Listen-first priority list:
  1. `Assets/Echo/Audio/Music/Music_Title.wav`, `Music_Awakening.wav`, `Music_Boss.wav` (loop smoothness, motif warmth, crossfade balance).
  2. Combat core: `Light1.wav`, `Light2.wav`, `Finisher.wav`, `EchoBreak.wav`, `ShellShatter.wav`, plus parry & shield-break cues in live 2P play (confirm two players don't turn combat into noise).
  3. UI & healing: `Assets/Echo/Audio/UI/MenuFocus.wav`, `MenuConfirm.wav`, `MenuBack.wav`, and `Assets/Echo/Audio/Combat/FlaskDrink.wav`, `FlaskRefill.wav`, `HealthMote.wav`.
  4. Surface footsteps (`Stone` / `Deck` / `Shallows`) and independent `SFX volume` / `Music volume` sliders in `Settings`.
- **OFL font pairing sign-off:** Review [`docs/design/FONT_PROPOSAL.md`](../design/FONT_PROPOSAL.md) and choose **Option A (*Cinzel* + *Inter*)**, **Option B (*Cormorant Garamond* + *Plus Jakarta Sans*)**, or **Keep `LegacyRuntime.ttf`**. No `.ttf` binaries imported yet.
- **Wave 5–6 visual & perf passes (RESOLVED on `gemini/integrated-wave6` @ `8955218`):** All P0/P1 defects and 5-stage shadow/material/instancing passes are verified above — see [`p0-fixes/`](../playtests/p0-fixes/), [`p1-fixes/`](../playtests/p1-fixes/), [`w6-visual/`](../playtests/w6-visual/), [`perf-pass/PERF_REPORT.md`](../playtests/perf-pass/PERF_REPORT.md), and [`w6-perf/PERF_REPORT.md`](../playtests/w6-perf/PERF_REPORT.md).

---

## 2026-12-22 · 19:11 · 005/006 Saltcoast · ready for owner playtest through disarm

[Windows build](../../Builds/Windows/Echo.exe) data dated 19:04. [Frames](../gameplay/opening/claude-status/2026-12-22-saltcoast/) 09–10 and 22–25 distinguish attack warnings from contact. 26–30 show ward break, disarm and the explicit build end. [Edit](../../TestResults/edit_salt6.xml) 417/417. Full play run had two failures. [Focused rerun](../../TestResults/saltf_1.xml) 34/34 covers both inputs, jump vs standing, parry, ward timeout, partner tide isolation and refuge reset. No measured shove/thrust/sweep contact or pending-hit cancellation trace yet. Ask for those alongside the next route test.

Against [03–06](../gameplay/saltcoast/), the twin bells and blue roofs orient well but pale paving and empty edges flatten depth. Keep the blue and turquoise rig with bone hook for now. Preserve shield blue with a contrasting wood edge later. Prioritize playable salt pans, Ray and return before dressing. Owner check whether the first safe wave teaches the next jump and whether either player can see the sweep from opposite bells.

## 2026-12-22 · 18:40 · 002 defence

[Lessons](../gameplay/opening/claude-status/2026-12-22-lessons/) show paired threats and a strong gold glint. Dodge miss 13.58, roll 16.39, clear 16.71. Parry cue 40.83 to active deflection 41.10 with health 100. Retry demonstrated. Training glints overlap the target at this scale. Verify in moving mixed combat before shrinking. No fresh combo dots, guide idle replay or vault sequence here. Retain prior findings.

## 2026-12-22 · 16:46 · 003 repeat resolved

[Frames and CSV](../gameplay/opening/claude-status/2026-12-22-hare-repeat/) show zero hits at 0.850 s and one at 0.950 s, P1 100 to 80, P2 unchanged. Defeat at 0.650 cancels through 2.217. Wipe cancellation covered by focused tests. Violet duplicate merges with the body but the ground ring remains visible. Defer separation. Owner transition feedback remains open for the next stage boundary.

## 2026-12-22 · 16:36 · 005 twin bells

[Lock and training](../gameplay/opening/claude-status/2026-12-22-bells/) show solo passage, paired strike and rear echo. Focused rerun covers keyboard and pad and charge-free bell strikes. Yellow fill obscures dial detail. Keep 9 m and 0.7 s provisionally. [Owner test](../playtests/2026-12-22-twin-bells.md) — try bypassing solo without replay. No proof that all shortcuts are impossible.

## 2026-12-22 · 003 shard follow-up · 13:55

[13:54 build](../../Builds/Windows/Echo.exe) includes the market. Close the prerequisite finding. [StageExit](../../Assets/Echo/Scripts/Runtime/World/StageExit.cs) returns before party travel if the mill arena has no collected shard, with a return prompt. [Focused tests](../../TestResults/shard1.xml) passed 26/26 including missing shard, collection, retry and four market cases. Earlier waiting view was staged. No new full campaign trace after the gate change. Hare delayed landing and interruption timing and R03 defence evidence remain open. Human sign-off pending.

## 2026-12-22 · 004 market · 13:43

Ready for [owner playtest](../playtests/2026-12-22-market.md) in the newer build. Reviewed all 19 [market images](../gameplay/opening/claude-status/2026-12-22-market/) against [41](../gameplay/41-saltcoast-market.png), [01](../gameplay/saltcoast/01-market.png) and the earlier Overlook. Striped awnings, boats, flowers and a clear central route carry the reference. The guard silhouettes and shop reaction are small at shared distance. Porter arm lift reads more clearly than the two head turns in close sequences. Gate, street and landing keep both players visible. The street is wider and less populated than the concepts. Keep this layout for now. The higher harbour fits a lock. Show its retaining wall and a water mark before the hazard. No extra market kit needed.

[Solo](../gameplay/opening/claude-status/2026-12-22-market/playtest-solo.txt) and [duo](../gameplay/opening/claude-status/2026-12-22-market/playtest-duo.txt) reached 34/34 with zero stuck events in 199 and 113 seconds. Solo died twice in the orchard. Check escape space by hand before tuning. Both logs predate the shard fix. PlayMode 130/131 across mfin_1–3. [Finisher charge test](../../TestResults/mfin_3.xml) failed then passed in [6/6 rerun](../../TestResults/rerun1.xml). Cause unresolved. Verify actual charge delivery during 005 with isolated controller and keyboard cases. No third full pass requested. Proceed to training.

## 2026-12-22 · Task 003 · First War Front · 05:10 handoff

[Windows build](../../Builds/Windows/Echo.exe) data updated 05:04 local. Ready for the [owner check](../playtests/2026-12-22-war-front.md). The 30 pictures reviewed below remain unchanged. Keep the travel card and its two visible runners for this build. The route and arrow direction read clearly. The more distant cliffs and harbour still lack the detail of escape-09 and 10. No additional card needed.

Reviewed revised [solo](../gameplay/opening/claude-status/2026-12-22-war-front/playtest-solo.txt) and [duo](../gameplay/opening/claude-status/2026-12-22-war-front/playtest-duo.txt) logs and [corridor-after](../gameplay/opening/claude-status/2026-12-22-war-front/corridor-after.txt) through 10:09:55 UTC. All four corner walks now reached Z 183. No stuck events in either bot run. Both reached waypoint 30 with one sentry cue. Runs predate the last village edge fix. Final XML confirms 356 EditMode and 127 PlayMode passes including the Overlook stop and stage recovery. Full test budget exhausted. The staged waiting view does not demonstrate ordinary play can bypass the reward. Keep the prerequisite check and delayed Hare evidence open. Continue 004.

## 2026-12-22 · 003 War Front · revised captures at 09:52:57 UTC

Rechecked all 24 replaced numbered views through 14_coop and both bot logs in the [same folder](../gameplay/opening/claude-status/2026-12-22-war-front/). New banners, stakes, arch and cliff dressing improve the route silhouette. The ranks advance with the directional markings. The staged waiting view still shows the live Hare. No new timing or trigger proof there.

The [solo trace](../gameplay/opening/claude-status/2026-12-22-war-front/playtest-solo.txt) flags a brief stall toward waypoint 18 at X 10.09, Z 181.59 at 71.58 s, between Cleared and Completed. Movement resumes by 72.32 s. This is not a softlock. The first Snag test failed on uninitialised gamepad state, so it cannot diagnose collision. Check the focused retry before changing geometry. Both runs finish with one sentry line and keep one shard and health across 3.8 s of travel (solo 64, duo 53 and 47). No owner action pending on this revision.

## 2026-12-22 · 003 War Front · 09:37 UTC evidence before status

Reviewed [30 JPGs through review_laser_game_0.69](../gameplay/opening/claude-status/2026-12-22-war-front/), [arrival trace](../gameplay/opening/claude-status/2026-12-22-war-front/arrival-trace.txt), [solo](../gameplay/opening/claude-status/2026-12-22-war-front/playtest-solo.txt) and [duo](../gameplay/opening/claude-status/2026-12-22-war-front/playtest-duo.txt). Latest status still 03:30. Associate these with the next identified build before requesting a playtest.

- Both bot runs collect one shard, transfer in 3.7 s with health unchanged (60 solo, 19 and 31 duo), start the front clock at zero, finish 30/30 waypoints near Z 300 and trigger the sentry once. Solo recovered from one wipe. No stuck events or successful parries logged. The trace shows P1 stationary at Z 229.042 as P2 moves independently. The route evidence does not prove the terminal barrier at 308.
- [Waiting](../gameplay/opening/claude-status/2026-12-22-war-front/00_waiting.jpg) shows an active boss behind the party. StageFlowTests teleport to the exit and StageExit counts shards without checking collection. The physical north gate normally blocks access. Treat this as a staged setup unless reproduced in play. Confirm capture context, verify the closed gate under knockback and guard against zero-shard departure. No ordinary-play bypass established.
- Travel silhouettes move along the painted route. Gold and blue ranks now carry spears and match directional chevrons. The wide front has much less cover and scarring than sheet 40. Keep the hazard lanes open. The sentry subtitle loses contrast on pale paving. Add a dark backing. Distant harbour detail from escape-10 can wait. The revised defeat burst no longer resembles the bright laser star. The wide pre-fire cue remains small. No new timed secondary Hare landing evidence.

## 2026-12-22 · 003 stage transfer · late test evidence at 09:26 UTC

Latest status remains the 03:30 delivery. No new camera folder. In TestResults/playmode_mill.xml at 09:18 UTC the independent controller check passed, but held skip, solo arrival and restart stopped at Z 225.01–225.40 before the expected 226–232 interval. The later TestResults/some_1.xml at 09:26:44 UTC passed all 13 StageFlowTests including those three, the new slow-first-frame case, both devices, disconnect, failed load and wipe recovery. Close the focused retest request. No additional full run needed. This covers the working tree. Verify the travel presentation and control handoff when the next build is identified.

## 2026-12-22 · Fights with weight and a new look · 03:30 delivery

Reviewed [status](../gameplay/opening/CLAUDE_STATUS.md), all 44 staged JPGs in [fight-and-look](../gameplay/opening/claude-status/2026-12-22-fight-and-look/) including orchard_corridor and swing_15_Recover, and sheets 39, 44–46, 48 and 50. The 03:23 Windows build is ready for a focused [owner check](PLAYTEST.md). Claude reports solo and duo bot arrivals at the Overlook. The staged captures alone cannot validate those runs.

- Keep the new campaign cast for current tests. The guard reads by hood and sash. Its cloak edge is less torn than 44. Compare the layered alternative in the same camera before a permanent pick. The sword echo stands more upright than 45, then drops into the strike. The ghost predicts its path. Swing steps 09–11 show the rapid extension but lack a damage clock. The armoured figure's long legs differ from 50 and need no campaign work. The flower plates and four feet read well. Keep the requested violet. The white beam core reads clearly, but the pre-fire star gets lost in the [wide view](../gameplay/opening/claude-status/2026-12-22-fight-and-look/laser_game_0.50.jpg). Increase minimum star size and add a dark keyline. Keep friendly echoes diffuse.
- The wheel, broken water ring and segmented Hare match 39 and 48 much better than the previous gate view. The approach still has a bare grass edge and flat terraces. The cyan co-op ring is easier to see than amber against brass. Test a dark outer edge. Prioritise combat over more set dressing.
- R04 kick sequence shows a coil at 0.60–0.90 s, [extension at 1.00](../gameplay/opening/claude-status/2026-12-22-fight-and-look/kick_1.00.jpg), displacement by 1.08, belly down at 1.37 and rising by 2.70. Retire frame 22 guidance. No timestamped damage count or full 3.2 s recovery here. Defeat falls, bursts by 1.60 and reveals the shard at 2.00. The star resembles the hostile laser cue. Prefer settling fragments on defeat. Keep the delayed echo/reset and R03 input checks open.
- Mixed PlayMode XML recorded the gamepad setup failure. Claude reports a corrected focused pass. Some XML files have since been overwritten. The newer 09:07 UTC StageFlowTests failure is separate from this build. Player one moved 0.298 m against a 0.10 m tolerance while only player two walked. Check residual run-in, motion and device ownership before attributing a cause. Require a focused retest.

## 2026-12-22 · Task 002 and R04 · 00:40 delivery

Reviewed [Claude status](../gameplay/opening/CLAUDE_STATUS.md), all 19 [staged camera renders](../gameplay/opening/claude-status/2026-12-22-task002-r1/) through pursuit_f85.png and [timings](../gameplay/opening/claude-status/2026-12-22-task002-r1/frames.csv). Compared previous crossing, defence and gate captures with tutorial studies 01–04 and art bible contrast guidance. This assessment supersedes the initial rows below.

- R01 resolved for the sampled lesson. At 4.3, 16, 38, 64 and 88 the backing shows 0, 1, 2, 3 and 3 pink dots. Fade clears them. The idle replay at 13.587 s starts empty. The CSV's 4.33 s interval starts at the after-fade screenshot. Clip end inferred from frame 88 is about 8.65 s, consistent with a five-second reminder. No evidence of the old 60-frame cutoff.
- R02 guard crossing and centre obstruction resolved. Samples 50, 60, 63, 68, 75 and 85 show clearance then settling. The first airborne pose of the leading assassin is outside the sequence. Check both bypasses and lead landing on the next connected run.
- R03 attacker restored. The submitted dodge trace jumps from 29 at lock back to 11.9 during thrust. Claude reports a subsequent phase reset fix. The earlier capture cannot establish a remaining defect. Parry contact image is frame 16, before 18. The pale ring blends into paving compared with study 04. Need one post-fix Game view sequence per defence with prompt, actual input, contact and result. Include a miss and retry. Owner judges timing readability.
- R04 gate obstruction resolved for the two-player tell. Both characters and the flat warning remain visible between posts. Side kick at frame 22, delayed second impact and cancellation on reset remain unverified. Keep those in 003.
- Local XML checked for 324 EditMode, 11 tutorial and 5 review passes. Mill XML contains 10 tests in the file, not a separate additional 10 to add to the reported subset. Full mixed run predates final fixes. No full rerun requested. [Windows build](../../Builds/Windows/Echo.exe) ready for focused owner feedback on the opening only. Staged views omit overlay prompts and do not establish continuous co-op progression. The old death cut remains in this delivery. The separate longer battle handoff still applies.

## 2026-12-21 · Initial checkpoint · 002 and 003

Reviewed Claude's [Stage 03 report](../gameplay/opening/CLAUDE_STATUS.md) through [image 10](../gameplay/opening/claude-status/2026-12-21-stage03/10_overlook_sentry.png), 11 PNGs numbered 00–10. Prior assessment is in that entry. The note that tutorial-review was missing is resolved. No further evidence request for these same files.

| ID | Severity and owner | Evidence | Close when |
|---|---|---|---|
| R01 | P1 Claude · 002 | [Solo](evidence/2026-12-21/solo-summary.md), [duo](evidence/2026-12-21/duo-summary.md). Both stop Combo at frame 60 despite a 3 s clip. Third contact is 64. Pursuit, Dodge and Parry also end around 60. | Correct clip durations after initial load and retry. Show all three pink indicators and reset. |
| R02 | P1 Claude · 002 | [The crossing](../gameplay/tutorial-review/current/jump12.png) has decorative geometry in the road. [Vault](../../Art/Blender/OpeningCast/Tutorial/README.md) verified in Blender, awaiting Unity import. | No false wall. Both guides land beyond the rubble. Both bypasses remain open. |
| R03 | P1 Claude · 002 | [Dodge](../gameplay/tutorial-review/current/idle50.png) and [parry](../gameplay/tutorial-review/current/cue68.png) lose the attacker. | Timed footage shows the threat, active input, feedback and a repeat after inactivity. |
| R04 | P1 Claude · 003 | [Two players at the gate](evidence/2026-12-21/f0946_z201.png) and [rear kick at 0.733 s](evidence/2026-12-21/f1055_z201.png). The gate masks the fight. | Both players and the affected area remain visible. Check kick from the side, delayed landing and reset. |
| R05 | P2 Codex · later | Empty backdrop, placeholders past the mill, short final memory. | Budget one quick contrast pass. Reuse supplied assets. Defer detailed effects. |

### Recorded evidence

- Unity 6000.3.10f1 on the working tree. [Solo rows](evidence/2026-12-21/solo-frames.csv) and [duo rows](evidence/2026-12-21/duo-frames.csv) each cover 1,155 samples. 67 solo and 70 duo stills were generated locally. Only representative images are retained here, including [combo contact two](evidence/2026-12-21/f0180_z35.png). The traces use UTC run IDs. They show runtime state, not a full playthrough or actual input success. Frames after leaving the boss station are route views, not further boss evidence.
- Inspected existing XML at setup. EditMode 321 passed. PlayMode A 39, B 37, mill file 10, scenery file 2 passed. Do not sum overlapping suites. These results predate the new capture fixture. The two new opt-in runs passed independently.
- No owner sign-off recorded for this delivery. Pending evidence is expected with the next handoff. Alert again only for changed evidence, a new failure or a decision.
- Delivery boundary checked. Stage 03's manifest includes an older hash of ProductionCapture.cs, without its .meta. Leave this Codex fixture out of Claude's delivery. Do not publish a mixed snapshot. Keep the existing hash guard intact. No release approval has been given by this review.
