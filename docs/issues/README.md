# Issue board for Gemini

**Start every run with the [prompt](PROMPT.md).** "Gemini" means the Antigravity helpers, whichever model runs.

Work that Claude hands over so that it can go on with the last stages. Most of it comes from the [owner's playtest notes of 2026-12-23](../playtests/2026-12-23-owner-feedback.md). Claude adds issues here. Gemini takes them, from the top.

> **Integration status (2026-12-24):**
> - **2026-12-25 · Newest: the owner's notes on the joined version** (154 points) are on [their own board](PLAYTEST-2.md). Claude is working on them in `echo-merge`; please take nothing from it until "Working on now" is cleared.
> - **2026-12-25 · Wave 9 and `main` are joined** on the branch `merge/main-and-wave9` (D67). The owner plays it next ([playtest page](../playtests/2026-12-25-joined-version.md)) and chooses between the parts that exist twice. **Please start wave 10 from that branch, after the choice,** or the two versions have to be joined a second time. Until then PT-49 to PT-53 stay open, except the arrows and the speed setting (PT-49, done in `6ee9650`).
> - **NEW ACTIVE PRIORITY — Wave 10 Owner Feedback (`PT-49`–`PT-53`) & Honest Benchmark Gap Analysis (Echo vs. Dark Souls, Hades, Hyper Light Drifter & Hob):** [`docs/analysis/2026-12-24-benchmark-comparison-ds-hades-hld-hob.md`](../analysis/2026-12-24-benchmark-comparison-ds-hades-hld-hob.md) — **all AI agents must read this before Wave 10** (Testing speed + `<`/`>` arrow fix, removing stand-in hares in favor of Claude's Parcels/Salt Pans Floats, pruning excessive campfires, 2–3 wave trickle combat in 1P & 2P, and pivoting story from "chasing an assassin" to following the Crystal/Crown Shards).
> - **Wave 9 (`gemini/integrated-wave9` @ `338a92d`):** All 48 playtest issues (`PT-01`–`PT-48`) from [`2026-12-24-full-campaign-playtest.md`](../playtests/2026-12-24-full-campaign-playtest.md) implemented, verifier-audited, integrated (`906/906` EditMode, `116/116` PlayMode, `0` warnings), and built into `Builds/Windows/Echo.exe`.
> - **Wave 1 (Issues 1–16, 18, 19 + Small Faults #8–#11):** merged onto `main` (`cfbfedd`) & automated-verified.

## Before you start

1. Read [CLAUDE.md](../../CLAUDE.md), [CONVENTIONS.md](../CONVENTIONS.md) and D48 to D53, D62, D63 and D64 in [DECISIONS.md](../DECISIONS.md). Those rules hold for everybody. In short: no new packages or assets, no global player singletons, numbers in the configs under `Assets/Echo/Config/`, timing and state in plain C# with EditMode tests, and nothing from the "Undecided" list.
2. **Work in a folder of your own,** because Claude has unfinished work in the main one:
   `git worktree add ../echo-gemini -b gemini/issue-1 main`
   One branch per issue. Leave merging into `main` to the owner.
3. **Look at "Working on now"** at the top of [CLAUDE_STATUS.md](../gameplay/opening/CLAUDE_STATUS.md). The files named there are taken.
4. **Scenes and most prefabs are generated.** Change the builder in `Assets/Echo/Scripts/Editor/`, then run it. Changes made by hand in a `.unity` file are lost with the next build. The commands are in `CLAUDE.md`. Only one Unity can have a folder open.
5. Write your name and the date under **State** when you begin. When you are done, write the branch, what you changed and which tests ran. Say so if something was not checked.

An issue is done when its checks hold, all EditMode tests pass and the PlayMode tests of the stages it touches pass. How it feels is for the owner to say.

## Wave 1 — Merged onto `main` (`cfbfedd`)

All issues below are built, merged onto `main` (`cfbfedd`), and automated-verified (awaiting owner playtest/sign-off).

### 1 · A returning player can land outside the map
- **State:** merged onto `main` (`cfbfedd`) · Built & automated-verified (awaiting owner playtest/sign-off) · branch `gemini/issue-1` (2026-12-23). Added `RespawnPartner` + 8-direction and tight-offset search in `PlayerLife.ChooseRespawnPosition` with fallback to `LastSafeGround` and then checkpoint. `PlayerController` validates walkable slope, 4-point footprint, capsule clearance, dual-height wall checks, midpoint gap checks, and ignores moving platforms/airborne partners (requiring 3 stationary frames to update `LastSafeGround`). Tests: EditMode 653/653, PlayMode 19/19 (`RespawnSafetyTests` covering cliff edge, wall, narrow bridge, airborne partner, and Greenwood moving raft; plus `CoopSessionTests` and `LevelTests`); re-verified in `gemini/integrated-wave4` (`fffa3b3`, 791/791 EditMode, 94/94 PlayMode).
- **Where:** `PlayerLife.ChooseRespawnPosition`, `PlayerController.Respawn`
- **Done when:** they are only ever set down on walkable ground the partner could have walked to. Try several places around the partner, then the partner's last safe ground, then the checkpoint. Test it beside a cliff edge, beside a wall, on a narrow bridge, on a moving raft in Greenwood, and with the partner in the air.

### 2 · The two players can get too far apart
- **State:** merged onto `main` (`cfbfedd`) · Built & automated-verified (awaiting owner playtest/sign-off) · branch `gemini/issue-2` (`bc896b6`, 2026-12-23). Enabled `SeparationLimit.Soft` (`18 m` start / `28 m` stop) and tightened `CameraFarthestDistance` from `58 m` to `38 m` (`CameraFramingSize` `0.75`) in `PartyConfig` and `Party.asset`. Updated `CoopLeash.Constrain` with `grounded` awareness (`AirborneAllowance = 3 m`) so jumps started inside the limit keep their arc and never drop players off ledges or stall them in mid-air, and updated `PlayerController.ApplyLeash` to ignore dead partners and hit-stun/knockback. Wave 4 (`c97a8a1`) added subtle co-op leash tether shimmer VFX near max stretch. Tests: EditMode 652/652, PlayMode 27/27 (`CoopSessionTests`, `TwinBellsTests`, `HighmarchPartsTests`, `GreenwoodUpperTests`); re-verified in `gemini/integrated-wave4` (`fffa3b3`).
- **Where:** `Assets/Echo/Config/Party.asset`, `PartyConfig`, `CoopLeash`, `SharedCameraRig`
- **Done when:** both stay readable on screen. A soft limit already exists in the code, but it is not in use. Watch out for jobs that need the two apart, such as the levers on Greenwood's river, the bells and the winch: they must still work. Nobody may be dragged off a ledge or held in the air. Split screen is undecided, so don't build it.

### 3 · Attacks hold the player too long
- **State:** merged onto `main` (`cfbfedd`) · Built & automated-verified (awaiting owner playtest/sign-off) · branch `gemini/issue-3` (`7cfaa7b`, 2026-12-23). Added post-hit defense cancel (roll/parry breaks off recovery via `ComboState.CanDefenseCancel`), early press buffering (`ParryState.BufferPress`, `CharacterMotor.BufferRoll`, end-of-finisher/heavy attack queue, post-parry attack buffer), earlier walk-cancel (`MoveCancelDelay`, disabled on mash-dropped stumble), and shorter follow-through in `ComboConfig` + `SwordAttacks.asset` while keeping all wind-ups, mash lockout, and Plunging Smash landing commitment (D48). Tests: EditMode 617/617, PlayMode 87/87 (`CombatTests`, `DefenseTests`, `AttackPolishTests`, `EnemyTests`, `SaltcoastTests`, `TutorialTests`, `TutorialReviewTests`, `MillRunTests`); re-verified in `gemini/integrated-wave4` (`fffa3b3`).
- **Where:** `SwordAttacks.asset`, `ComboState`, `PlayerController` (`isLocked`, `ClearPendingPresses`)
- **Done when:** after the hit has landed, a roll or parry breaks off the rest, a press made slightly too early is remembered, and walking comes back sooner. The wind-up stays, so that a swing remains a decision. D48 must still hold: spamming the jumping heavy may not become the best answer. Mashing still drops the combo.

### 4 · Enemies arrive, leave and break apart
- **State:** merged onto `main` (`cfbfedd`) · Built & automated-verified (awaiting owner playtest/sign-off) · branch `gemini/issue-4` (2026-12-23). Added `GuardArrival` plain-C# proximity/safe-spot rules (`24 m` arrival range, `4.5 m` ambush clearance), `Enemy` pending/arriving shard-rise lifecycle + `Dissolve()` + `Shatter()` sampling each enemy's own mesh vertex colors & echo accent into settling body shards + accent sparks, `BossGround.FightStarted` event (fired by `BossGround`, `MillHareArena`, `GuardLordCourt`, and `CustomsYard`), and `GuardPost` arrival/boss-dismissal integration. Extended in Wave 3 (`e1bedad`) with archetype-matched Explode vs. Kneel deaths. Tests: EditMode 651/651, PlayMode 7/7 focused; re-verified in `gemini/integrated-wave4` (`fffa3b3`).
- **Where:** `GuardPost`, `Enemy`, `ShardBurst`
- **Done when:** a group appears when the party comes near, visibly and not right beside anybody. Whoever is left goes when a boss fight begins. Every ordinary enemy bursts into pieces in its own colours.

### 5 · Two players are swarmed
- **State:** merged onto `main` (`cfbfedd`) · Built & automated-verified (awaiting owner playtest/sign-off) · branch `gemini/issue-5-deswarm-coop` (`7381561`, 2026-12-23). Added plain-C# `GuardWavePlan` and integrated it into `GuardPost` so solo encounters stay unchanged while 2P groups cap simultaneous active enemies at 4–5 (never 9–13 at once), trim bloated extras while preserving archetype variety, build mixed-archetype opening waves first, and bring remaining reserves in via violet-shard reinforcement waves once two enemies fall (avoiding spawning on top of players). Tuned simultaneous attacker limits & 2P turn pacing across 12 enemy configs and 5 `*FoeBuilder` scripts (`Stumplash`/`Leafwing` down from 4 to 2 simultaneous attackers per player; `Rimebell`/`Slagtoad`/`Snuffwing` down from 3 to 2; `TurnGapTogether` `0.4 -> 0.65`, wider `AttackSpacing`). Tests: EditMode 653/653, PlayMode 14/14; re-verified in `gemini/integrated-wave4` (`fffa3b3`).
- **Where:** the groups in the stage builders (`*SceneBuilder`, `GreenwoodUpperBuilder`), `MaxAttackers` and `ExtraAttackersTogether` in the enemy configs
- **Done when:** fewer are there at once and there is room to move. It should still be hard for two very good players (D53), through better mixes and not through numbers or health. The next few may come once some have fallen.

### 6 · You can't see where to hit a boss
- **State:** merged onto `main` (`cfbfedd`) · Built & automated-verified (awaiting owner playtest/sign-off; superseded next by Claude's D64 Issue 24) · branch `gemini/issue-6` (2026-12-23). Added `BossMarkShapes` (closed steel-hex + iron-rib silhouette for shielded zones vs. hollow 4-bracket coral-amber diamond aperture + pulsing ivory core for open weak spots, readable by shape in greyscale, never ground marks per D49) and `BossBodyMarks` mounted directly on all 8 bosses (`CustomsMachine`, `GuardLord`, `MirrorRay`, `ClockhornRam`, `KilnPangolin`, `LanternHeron`, `BelfryStag`, `MillHare`). Tests: EditMode 651/651, PlayMode 3/3. Note: Claude's Issue 24 replaces hovering marks with body-native tells.
- **Where:** the bosses in `Runtime/Bosses/`
- **Done when:** a player who has never seen the boss can point to the open and the shielded places in a still picture. One language for all bosses, on the body itself, not only by colour. No marks on the ground (D49).

### 7 · Count what each player did
- **State:** merged onto `main` (`cfbfedd`) · Built & automated-verified (awaiting owner playtest/sign-off) · branch `gemini/issue-7` (2026-12-23). Added plain-C# `StageStats` (`DamageDone`, `DamageTaken`, `EnemiesBeaten`, `TimesDown`, `PartnersHelpedUp`, `GoldenHares` slot), wired `HitInfo.AttackerIndex` across `PlayerCombat`, `EchoGhost`, `Enemy`, `Woodcutter`, and all 8 bosses, tracked player damage/downs in `PlayerController`, and built non-blocking `StageSummaryPanel` displayed on `StageTravel`'s transition card and `StageExit`'s end-of-build overlay. Tests: EditMode 651/651, PlayMode 20/20 (`StageStatsPlayTests`, `StageFlowTests`). Note: `StageSummaryPanel` is now Claude's under Issue 23.
- **Done when:** damage done, damage taken, enemies beaten, times down and partners helped up are counted for each player, and compared side by side at the end of a stage. Leave a place for the golden hares.

### 12 · Your partner gets you up
- **State:** merged onto `main` (`cfbfedd`) · Built & automated-verified (awaiting owner playtest/sign-off) · branch `gemini/issue-12-partner-revive` (`0bf06bf`, 2026-12-23). Added D63 partner-revive tuning in `PlayerVitalsConfig` + `PlayerVitals.asset` (`ReviveDuration = 2 s`, `ReviveRadius = 2.4 m`, `ReviveHealthFraction = 0.5`, `ReviveProtection = 1 s`), plain-C# `PlayerLife.TickPartnerRevive` / `Revive` / `BeginAutoRespawn`, `PlayerController` proximity revive in place with `HitsTaken` hit-interruption reset and synchronized both-down checkpoint wipe, world-space `ReviveIndicator` + `PlayerHealthBars` revive progress, and `"Auto-return when down"` toggle in `GameSettings` + `SettingsPanel` (Title & Pause Settings). Wave 4 (`c97a8a1`, `27f65f1`) added a radial co-op ground ring (`ReviveRingVfx`) around the fallen player. Solo play unchanged. Tests: EditMode 653/653, PlayMode 42/42; re-verified in `gemini/integrated-wave4` (`fffa3b3`).
- **Where:** `PlayerLife`, `PlayerController`, `PlayerVitals.asset`, `PlayerHealthBars`, the pause menu
- **Done when:** D63 holds. Two seconds beside the fallen player bring them back with half their health, and both see how far it is. A hit interrupts it. Both down means the checkpoint. The menu has the automatic return as an option. Alone nothing changes.

### 13 · One shared level, a choice for each
- **State:** merged onto `main` (`cfbfedd`) · Built & automated-verified (awaiting owner playtest/sign-off) · branch `gemini/issue-13-shared-levelling` (`c7313de`, 2026-12-23). Added `ProgressionConfig` (`Assets/Echo/Config/Progression.asset` + `Resources/ProgressionLink.asset` via `ProgressionBuilder`), pure-C# `PlayerUpgrades` & `SharedProgression` (shared level bar, deterministic distinct 1-of-3 offers per player, late-joiner catch-up, independent per-player picks), `JourneyProgression`, `MemoryOrb` glowing flying shards dropped by every beaten `Enemy`, and non-blocking `ProgressionHud` (keyboard `1/2/3` or gamepad D-pad `←/↑/→`; Wave 2 `be889ec` added a toggleable `[Tab]` / `[D-pad ↓]` 2P upgrade side drawer, Wave 4 `14dce14` wired `JourneySave` persistence across quits, and Wave 6 `8861ad6` removed an undocumented `<Gamepad>/select` drawer binding that conflicted with P2's `Session/Leave`). Wired all 5 upgrades into live gameplay (`SwordDamage`, `MaxHealth`, `AttackSpeed`, `EchoLength`, `EchoCharge`). Tests: EditMode 653/653, PlayMode 32/32; re-verified in `gemini/integrated-wave6` (`8955218`, `918/918` green).
- **Done when:** D63 holds. Beaten enemies drop pieces of memory that fly to the players and fill one bar. At a level each player picks one of three upgrades with their own controller, without a menu that stops the other. The rules are plain C# with EditMode tests, all numbers are in a config.

### 14 · Tiny golden hares
- **State:** merged onto `main` (`cfbfedd`) · Built & automated-verified (awaiting owner playtest/sign-off) · branch `gemini/issue-14-golden-hares` (`6fa930f`, 2026-12-23). Added `GoldenHareConfig` (`Assets/Echo/Config/GoldenHare.asset`), pure-C# `GoldenHareBrain` (inverse-distance weighted flee, opposing-player cornering slowdown, `RoamRadius` tangential curving for solo cutoffs, calm hysteresis), `GoldenHareTracker`, `GoldenHare` (`IHittable` with `IsFoe => false`, tangential wall sliding, cliff probe, hop animation, gold shimmer, sparkle burst & toast), `GoldenHareBuilder` (`Assets/Echo/Resources/GoldenHare.prefab` using tiny 0.28× gold `MillHare.fbx`), and `GoldenHareStageCatalog` placing 3 hidden hares in `Awakening` (Plaza, Forgotten Village, Orchard Crossing). Wave 4 (`14dce14`) added a persistent `◆ Hares: N` badge on the Title screen via `JourneySave`. Tests: EditMode 658/658, PlayMode 25/25; re-verified in `gemini/integrated-wave4` (`fffa3b3`). Not checked: live feel and final custom model (from Claude).
- **Done when:** D63 holds in one stage first. The hare runs when it sees somebody, can be caught by one player or cornered by two, and counts for whoever catches it. New models come from Claude: use a small, gold Mill Hare until then.

### 15 · Explain each attack and ability as the player learns it
- **State:** merged onto `main` (`cfbfedd`) · Built & automated-verified (awaiting owner playtest/sign-off) · branch `gemini/issue-15` (2026-12-23). Added plain-C# `AbilityGuideState` and runtime `AbilityGuide` (auto-attached per stage by `PlayerJoinManager`, reset on `TitleMenu`, silent on Duel Street). Progressively explains Charged Heavy, Dash Slash, Rolling Lunge, Aerial Slash, Plunging Smash, and Planted Echo (+ charge-earning) with device-aware keyboard/controller/co-op bindings, confirms execution with floating text, and adds `"Charge I"` / `"Charge II"` cues on `PlayerController`. Wave 6 (`1900a21`) redesigned `AbilityGuide` into a feathered dark-ink & warm-gold editorial ribbon with automatic suppression during boss fights, boss entrances, pause, and stage travel. Tests: EditMode 652/652, PlayMode 34/34; re-verified in `gemini/integrated-wave6` (`8955218`, `918/918` green).
- **Where:** `TutorialDirector`, stage onboarding cues (`Caption`, `StageNotes`), early encounters (`Awakening`, `WarFront`)
- **Done when:** every attack and ability is introduced and explained in play (device-aware prompts + visual cue) right when the player first needs or unlocks it, so players know what they are capable of without dumping everything on the first street.

### 16 · Make sure enemies focus on each player attack and ability
- **State:** merged onto `main` (`cfbfedd`) · Built & automated-verified (awaiting owner playtest/sign-off) · branch `gemini/issue-16-enemy-moves` (`83cb22c`, 2026-12-23). Extended `ComboState` (`HitboxChargeLevel`), `HitInfo` (`ChargeLevel`, `IsEcho`, move helpers), `PlayerCombat`, and `EchoGhost`; added `ShieldGuard.Take(..., int heavyPower)` so Lv2 Charged Heavy cracks shields twice as fast (`CustomsMachine`, `ShieldedDummy`). Built plain-C# `HitMatchup` and neutral-default `EnemyConfig` matchup hooks integrated into `Enemy` + 16 enemy configs & 6 builders covering all 6 underserved moves while keeping every D48 neutral anti-plunge guard intact: **Aerial Slash** (`Snuffwing`, `Leafwing`, `PanSkate`, `Stumplash`), **Dash Slash** (`Spitter`, `Ramkin`, `Cinderfin`, `Wakeblade`, `Tollbell`), **Rolling Lunge** (`Wayguard`, `Hookhand`, `Raker`, `Rimebell`), **Lv2 Charged Heavy** (`QuayCrab`, `Falselight`, `CustomsMachine` 2-crack), **Open-Only Plunging Smash** (`Rimebell`, `QuayCrab` tipped, `Slagtoad`, `Stumplash`, `Falselight`), and **Planted Echo Crossfire** (`"ECHO BREAK!"` within 1.2 s). Wave 4 (`14dce14`) also fixed `Snuffwing` downward lure swoop while keeping its `1.9 m` hover height (`FenlightTests.ASnuffwing_GoesForTheLight_AndPutsItOut` 2/2 green). Tests: EditMode 660/660, PlayMode 41/41; re-verified in `gemini/integrated-wave4` (`fffa3b3`).
- **Where:** `Assets/Echo/Scripts/Runtime/Enemies/`, enemy configs (`Assets/Echo/Config/`), stage encounter mixes
- **Done when:** every player attack and ability has clear enemies or encounter roles where it is the best answer (without becoming the *only* answer or breaking D48), verified across solo and two-player fights.

### 18 · Wire audio system and sound design (Phase 1)
- **State:** merged onto `main` (`cfbfedd`) · Built & automated-verified (awaiting owner playtest & listening sign-off; expanded in Issue 22) · branch `gemini/issue-18-audio` (`6300f82`, 2026-12-23). Imported all 77 original procedural WAVs from `Art/Audio/` into `Assets/Echo/Audio/` with `AudioLibraryBuilder` generating `Assets/Echo/Resources/AudioLibrary.asset`. Built pure-C# `CueLimiter`, `VariantPicker`, `AmbienceState` and runtime `SoundPlayer` (16-source pool, screen-X pan, unscaled cooldowns) + `AmbienceRig` (1.5 s stereo crossfade, parry/bell ducking, irregular gull timer) attached via `PlayerJoinManager.Awake()`, wired across 27 gameplay scripts. Tests: EditMode 659/659, PlayMode 50/50. Expanded in Issue 22 (`gemini/integrated-wave4`, `fffa3b3`) to 91 clips with music, UI/Flask SFX, and surface footsteps.
- **Where:** `Assets/Echo/Audio/`, `Assets/Echo/Scripts/Runtime/Audio/`, `SettingsService`, `SettingsPanel`, player/enemy/world hooks
- **Done when:** a pooled `SoundPlayer` + `AmbienceRig` plays combat swings/hits/parry/echo, footsteps, bells/puzzles, boss tells, and stage ambience with pitch randomization and co-op voice limiting.

### 19 · Upgrade lighting, toon shading, and combat/tangled-zone VFX
- **State:** merged onto `main` (`cfbfedd`) · Built & automated-verified (awaiting owner playtest/sign-off) · branch `gemini/issue-19-vfx-early-zones` (`5bf6cb1`, 2026-12-23). Extended `EchoToon.shader` with daytime `SmallLight` additive bounce and subtle Fresnel rim light; added directional hit sparks, heavy/finisher `StarFlash` flares, scaled `CameraShake`, movement/roll/jump/plunge `DustCloud` puffs, parry gold bursts, and charge level-up bursts (`Enemy.cs`, `PlayerController.cs`); upgraded Awakening/DuelStreet/FracturedBridge/Village/Orchard materials to `Echo/Toon` + `Echo/Memory`; added `GorgeMist`, `LocalLampRig` + `SmallLight` pools, `TangleDrift`, camera-following `Tangle Motes`, 4 looping Awakening Plaza `MemoryEchoActor` memories, and Saltcoast Overlook `CameraOverlook`. Tests: EditMode 649/649, PlayMode 28/28 focused + 51/51 earlier pass; re-verified in `gemini/integrated-wave4` (`fffa3b3`).
- **Where:** `Assets/Echo/Shaders/EchoToon.shader`, `AtmosphereBuilder`, `AwakeningSceneBuilder`, `WarFrontSceneBuilder`, `PlayerController`, `Enemy`
- **Done when:** early zones use `Echo/Toon` + `Echo/Memory` with `GorgeMist`, ambient motes/petals, and local light pools; sword hits, parries, rolls, and plunges emit crisp sparks/flares/dust/shake.

## Waves 2–4 — Integrated on `gemini/integrated-wave4` (`fffa3b3`)

All issues below are **Built & automated-verified (awaiting owner playtest/sign-off)** on `gemini/integrated-wave4` (`fffa3b3`): **791/791 EditMode**, **94/94 PlayMode**, **1316 MB** Windows `Builds/Windows/Echo.exe`.

### 17 · The land of the early stages
- **State:** Built & automated-verified (awaiting owner playtest/sign-off) · integrated on `gemini/integrated-wave4` (`fffa3b3`; commits `83a4b3d`, `d272873`, `5049e63`).
  - Built continuous D51 sculpted landscapes replacing flat kit ground across **Awakening** (`-56.5%` enabled renderers), **WarFront / Saltcoast** (`Z=222..374`), AND **`TideLock.unity`** coastal cove (`5049e63`).
  - Added sculpted EarlyValley vista silhouettes and Orchard combat pacing (`83a4b3d`) while preserving every route, encounter, lesson, and checkpoint.
  - Real Unity `29°` gameplay-camera before/after comparison shots saved in [`docs/playtests/early-terrain/`](../playtests/early-terrain/) (8 pairs, before vs. after) and [`docs/playtests/tidelock-terrain/`](../playtests/tidelock-terrain/) (4 shots, before vs. after).
  - **Wave 5–6 follow-up complete:** All P0/P1 visual seams, Awakening plaza origin placeholders/market roof/apron, WarFront meadow/curb seams, and Awakening/WarFront shadow & material optimization targets from [`docs/playtests/campaign-tour/REPORT.md`](../playtests/campaign-tour/REPORT.md) are fixed and URP-verified on `gemini/integrated-wave6` (`8955218`). Early bosses remain Claude's (Issue 25).
- **Where:** `Art/Blender/Antigravity/`, `AwakeningSceneBuilder`, `WarFrontSceneBuilder`, `TideLockSceneBuilder`
- **Done when:** each stage is one sculpted landscape for its whole path (D51) that stands beside Greenwood's without looking older. Route, fights, lessons and checkpoints stay where they are.

### 20 · Visual story vignettes & boss entrances (Echo scenes inside the stages)
- **State:** Built & automated-verified (awaiting owner playtest/sign-off) · integrated on `gemini/integrated-wave4` (`fffa3b3`; commits `5671eed`, `3774aa2`, `a32f8ce`, `2e857aa`).
  - Built wordless 10 s articulated posed-silhouette **`EchoVignette` v2** (`ShatteredCrown`, `SplitCrest`, `EmptyTable`, `CrownShard`) that replay in the real world while players walk freely, leaving permanent world changes after playback (replacing ugly story captions per D63/D64).
  - Built non-blocking **`BossEntrance`** title/reveal cards and **`BossVictoryOverlay`** slow-mo victory cards (`2e857aa`).
  - Left Claude's `StageTravel.cs`, `StageSummaryPanel.cs`, `StageExit.cs`, and `Echo.Story` / `StoryPages` untouched.
  - **Unchecked:** live human visual & acting review of the 4 silhouettes in play; remaining later-stage vignettes beyond the initial set.
- **Where:** `World/EchoVignette*.cs`, `Bosses/BossEntrance*.cs`, `UI/BossVictory*.cs`, stage builders (not `StageTravel`, `StageSummaryPanel`, `StageExit`, `Echo.Story`)
- **Done when:** each finished stage has one violet echo scene in the real place (D63), 8 to 15 s, understood without a word, and the caption that said the same is gone. Awakening and WarFront first.

### 21 · Title screen, menus, testing cheats, per-stage previews & fault finding
- **State:** Built & automated-verified (awaiting owner playtest/sign-off) · integrated on `gemini/integrated-wave4` (`fffa3b3`; commits `be889ec`, `3fbc051`, `9d8d9a1`, `14dce14`).
  - Built living painted menus (`Title`, `Levels`, `Paused`, `Settings`, `Controls`) matching `docs/gameplay/menus/01-title`..`05-controls`, with smooth `0.35 s` per-stage painted background crossfading on `Levels`; verified with live Unity renders in [`docs/playtests/menus-live/`](../playtests/menus-live/) (`01_title_live.png`, `02_levels_awakening_preview.png`, `03_levels_ashforge_preview.png`, `04_levels_greenwood_preview.png`).
  - Tucked a compact bottom-right **`Testing`** menu on the Title screen holding `Levels` + live testing cheats (keeping `LevelsPanel` list order intact for Claude's Lost Valley / Old Capital).
  - Added toggleable `[Tab]` / `[D-pad ↓]` 2P upgrade side drawer on `ProgressionHud`.
  - Added persistent **`JourneySave`** + Title **`Continue`** / **`New Journey`** flow and **`◆ Hares: N`** Golden Hare badge (`14dce14`).
  - Fixed flying-bug hover height (`Snuffwing` downward lure swoop) and `FenlightTests.ASnuffwing_GoesForTheLight_AndPutsItOut` (`2/2` green!).
  - Authored OFL typography proposal in [`docs/design/FONT_PROPOSAL.md`](../design/FONT_PROPOSAL.md) (Option A *Cinzel* + *Inter* vs. Option B *Cormorant Garamond* + *Plus Jakarta Sans*; keeping `LegacyRuntime.ttf` until owner picks).
  - **Unchecked:** owner font pick (`FONT_PROPOSAL.md`) and live solo/2P controller feel across all menus.
- **Where:** `Runtime/Menus/`, `MenuSceneBuilder`, `Progression/`, `Session/JourneySave*`, `docs/design/FONT_PROPOSAL.md`
- **Done when:** the menus look like those paintings and work with controller and keyboard for either player, and every stage has been played to its end by a test with real input, alone and with two players. Each fault found gets a test.

### 22 · Sound, second round, and music
- **State:** Built & automated-verified (awaiting owner human listening sign-off!) · integrated on `gemini/integrated-wave4` (`fffa3b3`; commits `3e17341`, `0ea2369`, `27f65f1`).
  - Expanded `AudioLibrary.asset` to **91 original procedural clips** (all generated by scripts under `Art/Audio/Antigravity/`, zero external samples):
    - 12 upgraded metallic combat SFX (swings, heavy, parry, shield break, hits).
    - 7 original Echo-motif biome & boss looping stereo music tracks (`Music_Awakening`, `Music_Coast`, `Music_Snow`, `Music_Fire`, `Music_Dusk`, `Music_Grass`, `Music_Boss`) plus dedicated **`Music_Title.wav`**.
    - Bespoke UI SFX (`MenuFocus`, `MenuConfirm`, `MenuBack`) and Echo Flask / healing SFX (`FlaskDrink`, `FlaskRefill`, `HealthMote`).
  - Built **`MusicRig`** with smooth boss combat crossfades, independent **`SFX volume`** & **`Music volume`** controls in `SettingsPanel` / `SettingsService`, and surface-aware footsteps (`Stone` / `Deck` / `Shallows`).
  - **Measured objective checks:** all peaks `< -1.3 dBFS`, loop seam delta `0.00000` across every looping track.
  - **IMPORTANT — Unchecked:** **no human has listened to any of these 91 clips yet!** Owner listening review is required before treating audio as approved (listen-first checklist in [`docs/production/REVIEW_QUEUE.md`](../production/REVIEW_QUEUE.md)).
- **Where:** `Art/Audio/Antigravity/`, `Assets/Echo/Audio/`, `Runtime/Audio/`
- **Done when:** the weakest sounds are replaced, every stage has its own air, and music of our own follows the play. No outside samples without the owner's yes. Loudness and loops are measured.

## Wave 3–4 Soulslike Combat, HUD, Co-op & Audit Additions (`gemini/integrated-wave4` @ `fffa3b3`)

Built & automated-verified (awaiting owner playtest/sign-off) alongside Issues 17 & 20–22 (`791/791` EditMode, `94/94` PlayMode, `1316 MB` Windows `Echo.exe`):

- **Dark Souls / Hob healing loop** (`3fbc051`, `27f65f1`): `HealthOrb` enemy drops, world `FlaskPickup` shrines, and stackable **`EchoFlask`** bound to `Q` / `LB` (`JourneyFlasks` persists across stages; wired with `FlaskDrink` / `FlaskRefill` / `HealthMote` audio).
- **Enemy death choreography & zero turret-spinning** (`e1bedad`): Mill Hare–style shard explosions for agile/tangled foes vs. kneeling defeat for armored `Wayguard`/`Bulwark`; eliminated stationary spin-in-place turning (`CustomsMachine` ratchet-steps, `Bulwark` Slam lock & windup turn caps); polished alive `WarFront` soldiers, `AwakeningDirector`, `SentryCue`, footsteps, and checkpoints.
- **Soulslike combat HUD & game feel** (`2c65e23`, `bcaa028`, `2e857aa`): `BossBar` delayed chip-damage drain + phase notches + boss titles, enemy world chip health bars + light-hit flinch, directional camera shake & parry/plunge FOV punch, `LowHealthVignette`, and soft `MeleeMagnetism`.
- **Co-op visual readability** (`c97a8a1`, `27f65f1`): radial co-op revive ground ring (`ReviveRingVfx`), `EchoCrossfire` synergy arcs between player & echo/partner strikes, and subtle leash tether shimmer near max separation.
- **Automated 8-stage 29° visual & performance audit** (`4ae4e25`): 16 URP gameplay-camera captures + renderer/triangle/material/collider telemetry and Wave 5 P0/P1/P2 hitlist in [`docs/playtests/campaign-tour/REPORT.md`](../playtests/campaign-tour/REPORT.md).

## Waves 5–6 — Visual Fixes, Performance Pass, Atmosphere/VFX & Co-op Edge-Case QA (`gemini/integrated-wave6` @ `8955218`)

Built & automated-verified (awaiting owner playtest, human audio listening, and OFL font sign-off) on **`gemini/integrated-wave6` (`8955218`)**: **918/918 tests green** (`818` EditMode + `94` PlayMode core regression + `6` Expanded 2P Campaign, Live Capture & Boss Edge-Case PlayMode tests), **0 C# compiler warnings, 0 shader warnings** (`EchoVignette._lightReach` wired + `EchoToon.shader` `Lamplit` fixed), clean standalone Windows release build (`Builds/Windows/Echo.exe`).

- **All P0 & P1 visual defects fixed & URP-verified across all 8 campaign stages:**
  - **Wave 5 P0** (`2a7c9d3`, [`docs/playtests/p0-fixes/`](../playtests/p0-fixes/)): **BuriedPass** (grounded west keep pier, smooth gradient snowfield eliminating checkerboard z-fighting, cleared banner), **Ashforge** (removed stray origin molten cylinder, added 3D violet tree crests on all 13 banners), **Awakening** (cleaned EditMode origin placeholders, fixed market stall dark roof patches, clad front plaza apron in mossy boulders & ferns, framed Mill Gate Ahead with gold keystone).
  - **Wave 5 P1** (`657837f`, [`docs/playtests/p1-fixes/`](../playtests/p1-fixes/)): **SaltPans** (sculpted foreground limestone/salt boulders & cleaned curved stairs), **Highmarch** (forged iron wall brackets & floor sockets for yellow conduits, banner spear-finial bars, seated arch jamb).
  - **Wave 6 P1** (`33ae007`, [`docs/playtests/w6-visual/`](../playtests/w6-visual/)): **Greenwood** (weathered cedar fallen trunk with buried mossy roots replacing camo log; warm golden-amber heartwood rings replacing neon pink pad near `StagArena`), **Fenlight** (planked iron-strapped dock crates, timber-ribbed canvas boat canopies, extended dusk fog `42–108m`, calm `HeronArena` water with no clipped foam over feet), **WarFront** (smooth meadow slopes eliminating brown flat-triangle cuts, cohesive flagstone curb spine with daisies).
- **Wave 5 + Wave 6 Performance Optimization (`ScenePerfOptimizer` + `PerformanceBudgetTests`):**
  - Combined savings across 5 stages (`Greenwood`, `WarFront`, `Fenlight` in `795564d` + `Awakening`, `Ashforge` in `0b32cd6`): cut **`-1,689,711` shadow-pass triangles** and **`-393` shadow casters**, enabled GPU instancing on **112+ environment materials** (`0` duplicate material groups across all 5 stages), zero visual regression verified in [`docs/playtests/perf-pass/PERF_REPORT.md`](../playtests/perf-pass/PERF_REPORT.md) and [`docs/playtests/w6-perf/PERF_REPORT.md`](../playtests/w6-perf/PERF_REPORT.md).
- **Wave 5 + Wave 6 Atmosphere, UI & Co-op Combat Craft:**
  - `BiomeAtmosphereVfx` (9 biome air particle profiles), `SunShaftRig`, `CombatImpactVfx` (blade hit flashes, co-op dash ribbons, Wave 6 dual radial gold-white `GuardBreak` shockwaves), and `CheckpointRefugeVfx` (golden shrine spire + flask-refill shimmer) (`f2e0148`, `1900a21`).
  - Redesigned `AbilityGuide` into a feathered dark-ink & warm-gold editorial ribbon with auto-suppression during boss fights, boss entrances, pause, and stage travel (`1900a21`).
  - Zero-warning build hygiene (`1900a21`, `8955218`): wired `EchoVignette._lightReach` and fixed `EchoToon.shader` `Lamplit` warning (`0` C# compiler warnings, `0` shader warnings).
- **Wave 5 + Wave 6 Co-op Campaign QA & Live Gameplay Captures:**
  - Added `ExpandedCoopCampaignTests.cs` (`8b963b7`) and `CoopBossEdgeCaseTests.cs` (`8861ad6`, 4 PlayMode boss edge-case scenarios) + fixed real co-op input bug in `ProgressionHud.cs` (removed undocumented `<Gamepad>/select` drawer binding conflicting with P2's `Session/Leave`).
  - Captured 6 refreshed live 2P co-op gameplay PNGs with characters, HUD, Echo Flasks, Echo Vignettes, boss entrance, and VFX in [`docs/playtests/gameplay-live/`](../playtests/gameplay-live/) (`5e4cea7`, `8955218`).

## Small faults, whenever there is time

| # | What | Where |
|---|---|---|
| 8 | **Merged onto `main` (`cfbfedd`)** (`gemini/small-faults-8-9-11`): raised `FenlightGateView` pitch `12 -> 22°` (`Distance 19.5`, `Below 0.2`) so the gate roof stays clear of the lens. | `FenlightGateView.asset`, `FenlightSceneBuilder.cs` |
| 9 | **Merged onto `main` (`cfbfedd`)** (`gemini/small-faults-8-9-11`): `RamArena.Watched` tracks partway up the slope during `Leave`/`Above` and `BuriedPassCourtView` pulls to `Pitch 36°`, `Distance 31`, keeping the Ram in frame during avalanches. | `RamArena.cs`, `BuriedPassCourtView.asset`, `ClockhornRamBuilder.cs` |
| 10 | **Merged onto `main` (`cfbfedd`)** (`gemini/issue-10-blender-reexport`): re-exported `ClockhornRam`, `MirrorRay`, `FrontGold`, `FrontTide`, and `Sentry` in Blender 4.2 (`rebound 0`), re-imported via `BuriedPassSceneBuilder`, `SaltPansSceneBuilder`, and `WarFrontSceneBuilder`. Verified EditMode 712/712, PlayMode 6/6. | `Art/Blender/Claude/` |
| 11 | **Merged onto `main` (`cfbfedd`)** (`gemini/small-faults-8-9-11`): `HandsOnTests.Setup()` enables `IgnoreFocus` and `AllDeviceInputAlwaysGoesToGameView` so virtual PlayMode input stays reliable under batch load. | `TestControls.cs` |

## Waiting for the owner

1. **Human playtest & merge sign-off for `gemini/integrated-wave6` (`8955218`):** solo & 2P feel on the verified standalone Windows build (`Builds/Windows/Echo.exe`, **918/918 tests green**, **0 warnings**).
2. **Visual, perf & live-gameplay review:** [`docs/playtests/gameplay-live/`](../playtests/gameplay-live/) (6 live 2P captures), [`docs/playtests/p0-fixes/`](../playtests/p0-fixes/), [`docs/playtests/p1-fixes/`](../playtests/p1-fixes/), [`docs/playtests/w6-visual/`](../playtests/w6-visual/), [`docs/playtests/perf-pass/PERF_REPORT.md`](../playtests/perf-pass/PERF_REPORT.md), [`docs/playtests/w6-perf/PERF_REPORT.md`](../playtests/w6-perf/PERF_REPORT.md), [`docs/playtests/early-terrain/`](../playtests/early-terrain/), [`docs/playtests/tidelock-terrain/`](../playtests/tidelock-terrain/), [`docs/playtests/menus-live/`](../playtests/menus-live/), and [`docs/playtests/campaign-tour/REPORT.md`](../playtests/campaign-tour/REPORT.md).
3. **Human audio listening pass (Issue 22):** 91-clip `AudioLibrary.asset` has measured peaks (`< -1.3 dBFS`) and `0.00000` loop seams, but **no human has listened yet**.
4. **OFL font pairing pick:** Option A (*Cinzel* + *Inter*), Option B (*Cormorant Garamond* + *Plus Jakarta Sans*), or keep `LegacyRuntime.ttf` — see [`docs/design/FONT_PROPOSAL.md`](../design/FONT_PROPOSAL.md).

## Claude keeps

The Lost Valley, the Old Capital, new bosses and enemies, boss entrances, echo scenes, the customs machine, and showing progress in puzzles. Active since 2026-12-24 (D64):

- **23 · Between two maps, and the story pages:** the road picture, the ready-up, the page that compares the two players, and a page of wordless panels at the start of each stage. `StageTravel*`, `StageSummaryPanel`, `StageExit`, `Echo.Story`.
- **24 · Where to hit:** the hovering marks of issue 6 are replaced by something the body itself shows. `BossBodyMarks`, `BossMarkShapes`, the bosses in `Runtime/Bosses/`.
- **25 · The early bosses:** Mill Hare, customs machine and Guard-lord brought up to the later ones.
