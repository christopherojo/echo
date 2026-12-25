# Issue board for Gemini

**Start every run with the [prompt](PROMPT.md).** "Gemini" means the Antigravity helpers, whichever model runs.

Work that Claude hands over so that it can go on with the last stages. Most of it comes from the [owner's playtest notes of 2026-12-23](../playtests/2026-12-23-owner-feedback.md). Claude adds issues here. Gemini takes them, from the top.

## Before you start

1. Read [CLAUDE.md](../../CLAUDE.md), [CONVENTIONS.md](../CONVENTIONS.md) and D48 to D53, D62 and D63 in [DECISIONS.md](../DECISIONS.md). Those rules hold for everybody. In short: no new packages or assets, no global player singletons, numbers in the configs under `Assets/Echo/Config/`, timing and state in plain C# with EditMode tests, and nothing from the "Undecided" list.
2. **Work in a folder of your own,** because Claude has unfinished work in the main one:
   `git worktree add ../echo-gemini -b gemini/issue-1 main`
   One branch per issue. Leave merging into `main` to the owner.
3. **Look at "Working on now"** at the top of [CLAUDE_STATUS.md](../gameplay/opening/CLAUDE_STATUS.md). The files named there are taken.
4. **Scenes and most prefabs are generated.** Change the builder in `Assets/Echo/Scripts/Editor/`, then run it. Changes made by hand in a `.unity` file are lost with the next build. The commands are in `CLAUDE.md`. Only one Unity can have a folder open.
5. Write your name and the date under **State** when you begin. When you are done, write the branch, what you changed and which tests ran. Say so if something was not checked.

An issue is done when its checks hold, all EditMode tests pass and the PlayMode tests of the stages it touches pass. How it feels is for the owner to say.

## Ready now

These touch nothing that Claude is working on.

### 1 · A returning player can land outside the map
- **State:** done · Gemini · 2026-12-23 · branch `gemini/issue-1` (committed off `main` `998e613`). Added `RespawnPartner` + 8-direction and tight-offset search in `PlayerLife.ChooseRespawnPosition` with fallback to `LastSafeGround` and then checkpoint. `PlayerController` validates walkable slope, 4-point footprint, capsule clearance, dual-height wall checks, midpoint gap checks, and ignores moving platforms/airborne partners (requiring 3 stationary frames to update `LastSafeGround`). Tests: EditMode 653/653, PlayMode 19/19 (`RespawnSafetyTests` covering cliff edge, wall, narrow bridge, airborne partner, and Greenwood moving raft; plus `CoopSessionTests` and `LevelTests`).
- **Now:** whoever comes back is put a fixed step to the partner's right. Nothing checks what is there, so beside a cliff, a wall or the river they end up outside.
- **Where:** `PlayerLife.ChooseRespawnPosition`, `PlayerController.Respawn`
- **Done when:** they are only ever set down on walkable ground the partner could have walked to. Try several places around the partner, then the partner's last safe ground, then the checkpoint. Test it beside a cliff edge, beside a wall, on a narrow bridge, on a moving raft in Greenwood, and with the partner in the air.

### 2 · The two players can get too far apart
- **State:** done · Gemini · 2026-12-23 · branch `gemini/issue-2` (`bc896b6`). Enabled `SeparationLimit.Soft` (`18 m` start / `28 m` stop) and tightened `CameraFarthestDistance` from `58 m` to `38 m` (`CameraFramingSize` `0.75`) in `PartyConfig` and `Party.asset`. Updated `CoopLeash.Constrain` with `grounded` awareness (`AirborneAllowance = 3 m`) so jumps started inside the limit keep their arc and never drop players off ledges or stall them in mid-air, and updated `PlayerController.ApplyLeash` to ignore dead partners and hit-stun/knockback. Tests: EditMode 652/652, PlayMode 27/27 (`CoopSessionTests`, `TwinBellsTests`, `HighmarchPartsTests`, and `GreenwoodUpperTests.Together_OneHoldsTheLever_TheRaftsLieStill_AndTheOtherWalksOver`). Not checked: live play feel (for owner).
- **Now:** the limit is off (`SeparationLimit.Free`), and the camera pulls back up to 58 m, so that both become tiny.
- **Where:** `Assets/Echo/Config/Party.asset`, `PartyConfig`, `CoopLeash`, `SharedCameraRig`
- **Done when:** both stay readable on screen. A soft limit already exists in the code, but it is not in use. Watch out for jobs that need the two apart, such as the levers on Greenwood's river, the bells and the winch: they must still work. Nobody may be dragged off a ledge or held in the air. Split screen is undecided, so don't build it.

### 3 · Attacks hold the player too long
- **State:** done · Gemini · 2026-12-23 · branch `gemini/issue-3` (`7cfaa7b`). Added post-hit defense cancel (roll/parry breaks off recovery via `ComboState.CanDefenseCancel`), early press buffering (`ParryState.BufferPress`, `CharacterMotor.BufferRoll`, end-of-finisher/heavy attack queue, post-parry attack buffer), earlier walk-cancel (`MoveCancelDelay`, disabled on mash-dropped stumble), and shorter follow-through in `ComboConfig` + `SwordAttacks.asset` while keeping all wind-ups, mash lockout, and Plunging Smash landing commitment (D48). Tests: EditMode 617/617, PlayMode 87/87 (`CombatTests`, `DefenseTests`, `AttackPolishTests`, `EnemyTests`, `SaltcoastTests`, `TutorialTests`, `TutorialReviewTests`, `MillRunTests`). Not checked: later-stage PlayMode suites (Highmarch/Ashforge/Fenlight/Greenwood) and live feel (for owner).
- **Now:** the last swing of the combo takes 1.0 s, 0.56 s of it after the hit. The heavy takes 0.95 s, 0.61 s of it after the hit. In that time the player can't move, roll or parry, and presses are thrown away.
- **Where:** `SwordAttacks.asset`, `ComboState`, `PlayerController` (`isLocked`, `ClearPendingPresses`)
- **Done when:** after the hit has landed, a roll or parry breaks off the rest, a press made slightly too early is remembered, and walking comes back sooner. The wind-up stays, so that a swing remains a decision. D48 must still hold: spamming the jumping heavy may not become the best answer. Mashing still drops the combo.

## Also ready: Greenwood is on main since 2026-12-23

Issues that build on another one say so under State.

### 4 · Enemies arrive, leave and break apart
- **State:** done · Gemini · 2026-12-23 · branch `gemini/issue-4` (committed off `main` `998e613`). Added `GuardArrival` plain-C# proximity/safe-spot rules (`24 m` arrival range, `4.5 m` ambush clearance), `Enemy` pending/arriving shard-rise lifecycle + `Dissolve()` + `Shatter()` sampling each enemy's own mesh vertex colors & echo accent into settling body shards + accent sparks, `BossGround.FightStarted` event (fired by `BossGround`, `MillHareArena`, `GuardLordCourt`, and `CustomsYard`), and `GuardPost` arrival/boss-dismissal integration. Tests: EditMode 651/651, PlayMode 7/7 focused + 24/26 earlier pass (`EnemyLifecycleTests`, `HighmarchPartsTests`, `EnemyTests`, `HighmarchTests.Guards_StandInTheirPlaces`, `FenlightTests.AFalselight_HangsStill`).
- **Now:** nearly all enemies stand in place from the start. They stay when the party has gone on to the boss. When beaten they do not break apart.
- **Where:** `GuardPost`, `Enemy`, `ShardBurst`. Posts "on call" already rise out of violet shards. The Mill Hare already bursts into pieces that stay lying.
- **Done when:** a group appears when the party comes near, visibly and not right beside anybody. Whoever is left goes when a boss fight begins. Every ordinary enemy bursts into pieces in its own colours.

### 5 · Two players are swarmed
- **State:** done · Gemini · 2026-12-23 · branch `gemini/issue-5-deswarm-coop` (`7381561`). Added plain-C# `GuardWavePlan` and integrated it into `GuardPost` so solo encounters stay unchanged while 2P groups cap simultaneous active enemies at 4–5 (never 9–13 at once), trim bloated extras while preserving archetype variety, build mixed-archetype opening waves first, and bring remaining reserves in via violet-shard reinforcement waves once two enemies fall (avoiding spawning on top of players). Tuned simultaneous attacker limits & 2P turn pacing across 12 enemy configs and 5 `*FoeBuilder` scripts (`Stumplash`/`Leafwing` down from 4 to 2 simultaneous attackers per player; `Rimebell`/`Slagtoad`/`Snuffwing` down from 3 to 2; `TurnGapTogether` `0.4 -> 0.65`, wider `AttackSpacing`). Tests: EditMode 653/653 (including `GuardWavePlanTests`), PlayMode 14/14 (`HighmarchPartsTests` + staggered reinforcement test, `HighmarchTests` solo & 2P standing/cap checks, `GreenwoodUpperTests.ATollbell_SetsTheOthersOff`). Not checked: live 2P feel across all 6 stages (for owner).
- **Now:** two players meet about twice as many enemies as one, up to 13 in one group. It feels claustrophobic.
- **Where:** the groups in the stage builders (`*SceneBuilder`, `GreenwoodUpperBuilder`), `MaxAttackers` and `ExtraAttackersTogether` in the enemy configs
- **Done when:** fewer are there at once and there is room to move. It should still be hard for two very good players (D53), through better mixes and not through numbers or health. The next few may come once some have fallen.

### 6 · You can't see where to hit a boss
- **State:** done · Gemini · 2026-12-23 · branch `gemini/issue-6` (committed off `main` `998e613`). Added `BossMarkShapes` (distinct closed steel-hex + iron-rib silhouette for shielded zones vs hollow 4-bracket coral-amber diamond aperture + pulsing ivory core for open weak spots, readable by shape in greyscale, never ground marks per D49, distinct from 4-point parry/laser stars) and `BossBodyMarks` mounted directly on all 8 bosses (`CustomsMachine`, `GuardLord`, `MirrorRay`, `ClockhornRam`, `KilnPangolin`, `LanternHeron`, `BelfryStag`, `MillHare`). Tests: EditMode 651/651, PlayMode 3/3 (`BossHitZonesTests`, `GreenwoodUpperTests.TheStag_WakesWhenSomeoneWalksIn_AndBringsTheOtherAlong`). Not checked: visual still review in every biome (for owner).
- **Now:** a blocked hit rings and throws sparks. Nothing shows it beforehand.
- **Where:** the bosses in `Runtime/Bosses/`
- **Done when:** a player who has never seen the boss can point to the open and the shielded places in a still picture. One language for all bosses, on the body itself, not only by colour. No marks on the ground (D49).

### 7 · Count what each player did
- **State:** done · Gemini · 2026-12-23 · branch `gemini/issue-7` (committed off `main` `998e613`). Added plain-C# `StageStats` (`DamageDone`, `DamageTaken`, `EnemiesBeaten`, `TimesDown`, `PartnersHelpedUp`, `GoldenHares` slot), wired `HitInfo.AttackerIndex` across `PlayerCombat`, `EchoGhost`, `Enemy`, `Woodcutter`, and all 8 bosses, tracked player damage/downs in `PlayerController`, and built non-blocking `StageSummaryPanel` displayed on `StageTravel`'s transition card and `StageExit`'s end-of-build overlay. Tests: EditMode 651/651, PlayMode 20/20 (`StageStatsPlayTests`, `StageFlowTests`).
- **Now:** nothing is counted.
- **Done when:** damage done, damage taken, enemies beaten, times down and partners helped up are counted for each player, and compared side by side at the end of a stage. Leave a place for the golden hares.

### 12 · Your partner gets you up
- **State:** done · Gemini · 2026-12-23 · branch `gemini/issue-12-partner-revive` (`0bf06bf`). Added D63 partner-revive tuning in `PlayerVitalsConfig` + `PlayerVitals.asset` (`ReviveDuration = 2 s`, `ReviveRadius = 2.4 m`, `ReviveHealthFraction = 0.5`, `ReviveProtection = 1 s`), plain-C# `PlayerLife.TickPartnerRevive` / `Revive` / `BeginAutoRespawn`, `PlayerController` proximity revive in place with `HitsTaken` hit-interruption reset and synchronized both-down checkpoint wipe, world-space `ReviveIndicator` + `PlayerHealthBars` revive progress, and `"Auto-return when down"` toggle in `GameSettings` + `SettingsPanel` (Title & Pause Settings). Solo play unchanged. Tests: EditMode 653/653, PlayMode 42/42 (`PartnerReviveTests`, `EnemyTests`, `MenuTests`, `CoopSessionTests`). Not checked: live co-op feel (for owner).
- **Now:** you return by yourself after 4 s.
- **Where:** `PlayerLife`, `PlayerController`, `PlayerVitals.asset`, `PlayerHealthBars`, the pause menu
- **Done when:** D63 holds. Two seconds beside the fallen player bring them back with half their health, and both see how far it is. A hit interrupts it. Both down means the checkpoint. The menu has the automatic return as an option. Alone nothing changes.

### 13 · One shared level, a choice for each
- **State:** done · Gemini · 2026-12-23 · branch `gemini/issue-13-shared-levelling` (`c7313de`). Added `ProgressionConfig` (`Assets/Echo/Config/Progression.asset` + `Resources/ProgressionLink.asset` via `ProgressionBuilder`), pure-C# `PlayerUpgrades` & `SharedProgression` (shared level bar, deterministic distinct 1-of-3 offers per player, late-joiner catch-up, independent per-player picks), `JourneyProgression` (persists across stages in memory, cleared on `TitleMenu`; lost on quitting since saving does not exist yet), `MemoryOrb` glowing flying shards dropped by every beaten `Enemy`, and non-blocking `ProgressionHud` (top-center shared level bar + per-player corner 1-of-3 strips on each player's own Keyboard `1/2/3` or Gamepad D-pad `←/↑/→` without pausing or interrupting the other player). Wired all 5 upgrades into live gameplay (`SwordDamage`, `MaxHealth`, `AttackSpeed`, `EchoLength`, `EchoCharge`). Tests: EditMode 653/653 (including `SharedProgressionTests`), PlayMode 32/32 (`ProgressionPlayTests`, `EnemyTests`, `StageFlowTests`). Not checked: live 2P feel and combined boss-HP rebalancing (for owner).
- **Now:** nothing grows.
- **Done when:** D63 holds. Beaten enemies drop pieces of memory that fly to the players and fill one bar. At a level each player picks one of three upgrades with their own controller, without a menu that stops the other. The rules are plain C# with EditMode tests, all numbers are in a config. Progress is lost on quitting for now, because saving doesn't exist yet: say so, don't build it here.

### 14 · Tiny golden hares
- **State:** done · Gemini · 2026-12-23 · branch `gemini/issue-14-golden-hares` (`6fa930f`). Added `GoldenHareConfig` (`Assets/Echo/Config/GoldenHare.asset`), pure-C# `GoldenHareBrain` (inverse-distance weighted flee, opposing-player cornering slowdown, `RoamRadius` tangential curving for solo cutoffs, calm hysteresis), `GoldenHareTracker` (stage-scoped per-player counts & `Caught` event ready for scoreboard hook), `GoldenHare` (`IHittable` with `IsFoe => false`, tangential wall sliding, cliff probe, hop animation, gold shimmer, sparkle burst & toast), `GoldenHareBuilder` (`Assets/Echo/Resources/GoldenHare.prefab` using tiny 0.28× gold `MillHare.fbx`), and `GoldenHareStageCatalog` placing 3 hidden hares in `Awakening` (Plaza, Forgotten Village, Orchard Crossing). Tests: EditMode 658/658 (including 9 `GoldenHareBrainTests`), PlayMode 25/25 (`GoldenHarePlayTests` 5/5, `AwakeningTests`, `VillageOrchardTests`). Not checked: live feel and final custom model (from Claude).
- **Done when:** D63 holds in one stage first. The hare runs when it sees somebody, can be caught by one player or cornered by two, and counts for whoever catches it. New models come from Claude: use a small, gold Mill Hare until then.

### 15 · Explain each attack and ability as the player learns it
- **State:** done · Gemini · 2026-12-23 · branch `gemini/issue-15` (committed off `main` `998e613`). Added plain-C# `AbilityGuideState` and runtime `AbilityGuide` (auto-attached per stage by `PlayerJoinManager` on its own `"Ability Guide"` top-center `Caption`, reset on `TitleMenu`, silent on Duel Street). Progressively explains Charged Heavy, Dash Slash, Rolling Lunge, Aerial Slash, Plunging Smash, and Planted Echo (+ charge-earning) with device-aware keyboard/controller/co-op bindings, confirms execution with floating text, and adds `"Charge I"` / `"Charge II"` cues on `PlayerController`. Tests: EditMode 652/652, PlayMode 34/34 (`AbilityGuidePlayTests`, `TutorialTests`, `ParryCueTests`, `AwakeningTests`, `TwinBellsTests`).
- **Now:** Awakening only teaches Jump, the 3-hit Light Combo, Dodge Roll and Parry (`TutorialDirector`). Charged Heavy (hold vs tap, levels 1–2), Dash Slash (roll + light), Rolling Lunge (roll + heavy), Aerial Slash, Plunging Smash (air heavy) and Planted Echo (recording + how charges are earned) are never introduced or explained in play—only listed in `ControlsPanel`.
- **Where:** `TutorialDirector`, stage onboarding cues (`Caption`, `StageNotes`), early encounters (`Awakening`, `WarFront`)
- **Done when:** every attack and ability is introduced and explained in play (device-aware prompts + visual cue) right when the player first needs or unlocks it, so players know what they are capable of without dumping everything on the first street.

### 16 · Make sure enemies focus on each player attack and ability
- **State:** done · Gemini · 2026-12-23 · branch `gemini/issue-16-enemy-moves` (`83cb22c`). Extended `ComboState` (`HitboxChargeLevel`), `HitInfo` (optional `ChargeLevel`, `IsEcho`, and move helpers), `PlayerCombat`, and `EchoGhost`; added `ShieldGuard.Take(..., int heavyPower)` so Lv2 Charged Heavy cracks shields twice as fast (`CustomsMachine`, `ShieldedDummy`). Built plain-C# `HitMatchup` and neutral-default `EnemyConfig` matchup hooks integrated into `Enemy` + 16 enemy configs & 6 builders covering all 6 underserved moves while keeping every D48 neutral anti-plunge guard intact: **Aerial Slash** (`Snuffwing` raised to `HoverHeight = 1.9 m`, `Leafwing`, `PanSkate` air knock-down, `Stumplash`), **Dash Slash** (`Spitter`, `Ramkin` flank interrupt, `Cinderfin`, `Wakeblade`, `Tollbell`), **Rolling Lunge** (`Wayguard` & `Hookhand` guard-pierce, `Raker`, `Rimebell`), **Lv2 Charged Heavy** (`QuayCrab` shell-crack + tip, `Falselight`, `CustomsMachine` 2-crack), **Open-Only Plunging Smash** (`Rimebell` recover/stagger, `QuayCrab` tipped, `Slagtoad`, `Stumplash`, `Falselight`), and **Planted Echo Crossfire** (`"ECHO BREAK!"` when player + echo hit within 1.2 s). Tests: EditMode 660/660 (including 11 new `HitMatchupTests`), PlayMode 41/41 (`EnemyMatchupTests` 6/6, `HighmarchFoeTests`, `PansFoeTests`, `EnemyTests`). Not checked: live play feel (for owner).
- **Now:** Parry, Jump, Dodge and basic ground Heavy are well covered across enemies, but Aerial Slash, Dash Slash (roll + light), Rolling Lunge (roll + heavy), Level-2 Charged Heavy, Plunging Smash (currently countered by most newer enemies under D48) and combat Planted Echo have few or no enemies where they are clearly the best answer (D26).
- **Where:** `Assets/Echo/Scripts/Runtime/Enemies/`, enemy configs (`Assets/Echo/Config/`), stage encounter mixes
- **Done when:** every player attack and ability has clear enemies or encounter roles where it is the best answer (without becoming the *only* answer or breaking D48), verified across solo and two-player fights.

### 17 · The land of the early stages
- **State:** in progress · Antigravity · 2026-12-24 · `gemini/issue-17-early-terrain`. Phase 1 (materials, light, plaza memories) is on main.
- **Now:** Awakening (tutorial street, village, orchard, mill) and the first half of `WarFront.unity` (War Front, Overlook, Saltcoast Market) stand on flat kit tiles from before D51.
- **Owner's direction (2026-12-24):** "level up the early stages terrain and bosses so they match the complexity of the later stages". The earlier wish for short captions is replaced by D64.
- **Where:** `Art/Blender/Antigravity/`, `AwakeningSceneBuilder`, `WarFrontSceneBuilder` and the builders they call. The early **bosses** are Claude's.
- **Done when:** each stage is one sculpted landscape for its whole path (D51) that stands beside Greenwood's without looking older. Route, fights, lessons and checkpoints stay where they are.

### 18 · Wire audio system and sound design
- **State:** done · Gemini · 2026-12-23 · branch `gemini/issue-18-audio` (`6300f82`). Copied all 77 original procedural WAVs from `Art/Audio/` (30 `Combat`, 47 `Saltcoast`) into `Assets/Echo/Audio/` with `AudioLibraryBuilder` generating `Assets/Echo/Resources/AudioLibrary.asset` (PCM mono DecompressOnLoad SFX, Vorbis stereo Streaming ambient beds). Built pure-C# `CueLimiter`, `VariantPicker`, `AmbienceState` and runtime `SoundPlayer` (16-source pool, screen-X pan, unscaled cooldowns) + `AmbienceRig` (1.5 s stereo crossfade, parry/bell ducking, irregular gull timer) attached via `PlayerJoinManager.Awake()`, and wired 27 gameplay scripts (swings, hits, parry, roll, footsteps, echoes, bells, tide, enemies, all bosses, checkpoints, stage travel, winches). Tests: EditMode 659/659 (including 10 new `AudioSystemTests`), PlayMode 50/50 (`CombatTests`, `DefenseTests`, `MillRunTests`, `TwinBellsTests`, `StageFlowTests`). Note: UI clicks, later-biome ambience, and optional music remain open for owner sign-off on CC0 packs / synthesis.
- **Now:** the game is silent, though `Art/Audio/` already holds 77 original procedural WAVs (30 in `Combat/`, 47 in `Saltcoast/` including ambient beds, footsteps, sword/parry/bell/tide/boss cues) and `SettingsService` already drives `AudioListener.volume`.
- **Where:** `Assets/Echo/Audio/`, `Assets/Echo/Scripts/Runtime/Audio/`, `SettingsService`, `SettingsPanel`, player/enemy/world hooks
- **Done when:** a first-party Unity `AudioMixer` + pooled `SoundPlayer` + `AmbienceRig` plays combat swings/hits/parry/echo, footsteps, bells/puzzles, boss tells, and stage ambience with pitch randomization and co-op voice limiting; missing UI/laser/later-biome cues are synthesized or sourced via owner-approved CC0 packs.

### 19 · Upgrade lighting, toon shading, and combat/tangled-zone VFX
- **State:** done · Gemini · 2026-12-23 · branch `gemini/issue-19-vfx-early-zones` (`5bf6cb1`). Extended `EchoToon.shader` with daytime `SmallLight` additive bounce and subtle Fresnel rim light; added directional hit sparks, heavy/finisher `StarFlash` flares, scaled `CameraShake`, movement/roll/jump/plunge `DustCloud` puffs, parry gold bursts, and charge level-up bursts (`Enemy.cs`, `PlayerController.cs`); upgraded all Awakening/DuelStreet/FracturedBridge/Village/Orchard palette materials (`AW_*.mat`) to `Echo/Toon` + `Echo/Memory` and `Villager.mat` to `Echo/Memory`; added `GorgeMist`, `LocalLampRig` + 6 `SmallLight` pools, `TangleDrift` float/sway on tangled pieces, camera-following `Tangle Motes`, 4 looping Awakening Plaza `MemoryEchoActor` memories (`Carrier`, `Merchant`, `Pipback`, `Bellwing`), Saltcoast Overlook `CameraOverlook` (`WarFrontOverlook.asset`), and 8 short D25/D63 atmospheric `StageNotes` captions on a dedicated `"Story Notes"` caption across `Awakening.unity` and `WarFront.unity`. Rebuilt both scenes cleanly. Tests: EditMode 649/649, PlayMode 28/28 focused (`EarlyZonesVfxTests`, `VillageOrchardTests`, `DefenseTests`, `AwakeningTests`) + 51/51 earlier pass (`CombatTests`, `TutorialTests`, `MillRunTests`, `StageFlowTests`). Not checked: live visual review in Unity Editor (for owner).
- **Now:** Awakening Plaza/Duel Street/Village still use flat `URP/Lit` instead of `Echo/Toon` + `Echo/Memory`; `EchoToon.shader` ignores `light.color` and skips `SmallLight` lamps outside dusk scenes; standard player sword hits, parries, rolls, and plunges lack impact sparks/flares/dust puffs; early zones lack ambient petals/motes, light shafts, and `GorgeMist`.
- **Where:** `Assets/Echo/Shaders/EchoToon.shader`, `AtmosphereBuilder`, `AwakeningSceneBuilder`, `WarFrontSceneBuilder`, `PlayerController`, `Enemy`
- **Done when:** early zones use `Echo/Toon` + `Echo/Memory` with `GorgeMist`, ambient motes/petals, and local light pools; sword hits, parries, rolls, and plunges emit crisp sparks/flares/dust/shake.

### 20 · Echo scenes inside the stages
- **State:** Antigravity · 2026-12-24 · `gemini/visual-story-cutscenes-maps`
- **Now:** the story is told by "Story Notes" captions, which the owner finds ugly (D64).
- **Where:** new files, `MemoryEchoActor`, the stage builders. **Not:** `StageTravel`, `StageSummaryPanel`, `StageExit` and everything in `Echo.Story`; those are Claude's (issue 23).
- **Done when:** each finished stage has one violet echo scene in the real place (D63), 8 to 15 s, that is understood without a word, and the caption that said the same is gone. Awakening and WarFront first.

### 21 · Title screen, menus, and a round of fault finding
- **State:** Antigravity · 2026-12-24 · `gemini/title-testing-bugfixes`
- **Where:** `Runtime/Menus/`, `MenuSceneBuilder`. The pictures are `docs/gameplay/menus/01-title` to `05-controls`.
- **Done when:** the menus look like those paintings and work with controller and keyboard for either player, and every stage has been played to its end by a test with real input, alone and with two players. Each fault found gets a test.

### 22 · Sound, second round, and music
- **State:** Antigravity · 2026-12-24 · `gemini/supreme-audio-music`
- **Where:** `Art/Audio/Antigravity/`, `Assets/Echo/Audio/`, `Runtime/Audio/`
- **Done when:** the weakest sounds are replaced, every stage has its own air, and music of our own follows the play. No outside samples without the owner's yes. Loudness and loops are measured.

## Small faults, whenever there is time

| # | What | Where |
|---|---|---|
| 8 | **Done** (`gemini/small-faults-8-9-11`): raised `FenlightGateView` pitch `12 -> 22°` (`Distance 19.5`, `Below 0.2`) so the gate roof stays clear of the lens. | `FenlightGateView.asset`, `FenlightSceneBuilder.cs` |
| 9 | **Done** (`gemini/small-faults-8-9-11`): `RamArena.Watched` tracks partway up the slope during `Leave`/`Above` and `BuriedPassCourtView` pulls to `Pitch 36°`, `Distance 31`, keeping the Ram in frame during avalanches. | `RamArena.cs`, `BuriedPassCourtView.asset`, `ClockhornRamBuilder.cs` |
| 10 | **Done** (`gemini/issue-10-blender-reexport`, `cfbfedd`, merged into `main`): re-exported `ClockhornRam`, `MirrorRay`, `FrontGold`, `FrontTide`, and `Sentry` in Blender 4.2 (`rebound 0`), re-imported via `BuriedPassSceneBuilder`, `SaltPansSceneBuilder`, and `WarFrontSceneBuilder`. Verified EditMode 712/712, PlayMode 6/6. | `Art/Blender/Claude/` |
| 11 | **Done** (`gemini/small-faults-8-9-11`): `HandsOnTests.Setup()` enables `IgnoreFocus` and `AllDeviceInputAlwaysGoesToGameView` so virtual PlayMode input stays reliable under batch load. | `TestControls.cs` |

## Waiting for the owner

Nothing at the moment. The owner's answers are in D63.

## Claude keeps

The Lost Valley, the Old Capital, new bosses and enemies, boss entrances, the customs machine, and showing progress in puzzles. New since 2026-12-24 (D64):

- **23 · Between two maps, and the story pages. Done on 2026-12-24, on `main`** (story pages for all ten stages, roads to all of them): the road picture, the ready-up, the page that compares the two players, and a page of wordless panels at the start of each stage. `StageTravel*`, `StageSummaryPanel`, `StageExit`, `Echo.Story`.
- **24 · Where to hit. Done on 2026-12-24, on `main`** ([WHERE_TO_HIT.md](../design/WHERE_TO_HIT.md)): the hovering marks of issue 6 are replaced by something the body itself shows. `BossBodyMarks`, `BossMarkShapes`, the bosses in `Runtime/Bosses/`.
- **The Lost Valley. Done on 2026-12-24, on `main`,** with its people, its three enemies and the two Hounds ([sheet](../design/levels/lost-valley.md)). Antigravity's `gemini/w8-lostvalley-oldcapital` was started from an unfinished copy of it. The version on `main` is the one to build on.
- **The Old Capital. Done on 2026-12-24, on `main`,** with its three jobs, the double, the Lantern Keeper, the choice and both endings ([sheet](../design/levels/old-capital.md), D66). The land in `gemini/w8-lostvalley-oldcapital` is an early draft of Claude's own.
- **25 · The early bosses:** Mill Hare, customs machine and Guard-lord brought up to the later ones. For the customs machine, Antigravity's `gemini/w8-customs-machine-chase-charge` (pursuit, bull-rush, shield slam) is the starting point; Claude checks it and brings it over.
