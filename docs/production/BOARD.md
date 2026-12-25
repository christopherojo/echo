# Echo production board

## Current state · 24 December 2026

**Goal — Finish a playable solo and local co-op campaign with dependable sword combat, from Begin to credits.** Progress means another playable route, a combat decision that works, or a reproducible blocker removed. Screenshots, measurements, and passing tests are evidence, never human sign-off.

**ACTIVE MASTER PLAYTEST ISSUE LIST (2026-12-24 · `PT-01`–`PT-48` + 9 Screenshots):** [`docs/playtests/2026-12-24-full-campaign-playtest.md`](../playtests/2026-12-24-full-campaign-playtest.md) — compiled from the owner's full 10-stage playthrough for all AI agents; Wave 9's 6 parallel tracks are fixing all 48 items.

**Latest verified integrated build (`gemini/integrated-wave6` @ `8955218`):** **918/918 automated tests green** (**818/818 EditMode** + **100/100 PlayMode**: `94` core regression + `6` Expanded 2P Campaign, Live Capture & Boss Edge-Case tests), **0 C# compiler warnings, 0 shader warnings**, verified standalone Windows release build (`Builds/Windows/Echo.exe`). **Built & automated-verified (awaiting owner playtest, human audio listening, and OFL font sign-off).** All 8 campaign stages (`Awakening`, `WarFront`/Saltcoast, `SaltPans`, `Highmarch`, `BuriedPass`, `Ashforge`, `Fenlight`, `Greenwood`) plus `TideLock`, `Training`, and `Arena` are playable end-to-end with living painted menus, 91-clip procedural audio & music, persistent `JourneySave`/`Continue`, Echo Flasks (`Q`/`LB`), partner revive, shared levelling, all P0 & P1 visual defects fixed & URP-verified, `-1,689,711` shadow-pass triangles & `-393` shadow casters cut across 5 stages (`112+` GPU-instanced environment materials, `0` duplicate material groups), biome atmosphere & combat/shrine VFX, and an editorial auto-suppressing `AbilityGuide` ribbon.

### Active parallel tracks (24 Dec 2026)

| Track | Owner | Scope | State | Next gate |
|---|---|---|---|---|
| **Antigravity Wave 1** (`main` @ `cfbfedd`) | Antigravity | Issues 1–16, 18, 19 + Small Faults #8–#11 (respawn safety, soft leash, attack cancels, enemy arrival/shatter, 2P de-swarm, boss hit marks, stats, partner revive, shared levelling, golden hares, ability guide, attack matchups, Audio Phase 1, toon/VFX) | **Merged onto `main` · Built & automated-verified** | Owner playtest/sign-off |
| **Antigravity Waves 2–4** (`gemini/integrated-wave4` @ `fffa3b3`) | Antigravity | Issues 17 (D51 sculpted terrain: Awakening `-56.5%` renderers, WarFront/Saltcoast `Z=222..374`, `TideLock` cove), 20 (10s silhouette `EchoVignette` v2 + `BossEntrance`/`BossVictoryOverlay`), 21 (painted menus, `0.35 s` level preview crossfades, `Testing` cheats, `[Tab]`/`[D-pad ↓]` 2P drawer, `JourneySave`/`Continue`, Snuffwing fix, `FONT_PROPOSAL.md`), 22 (91-clip `AudioLibrary`, 7 biome/boss themes + `Music_Title`, UI/Flask SFX, surface footsteps), Soulslike healing (`HealthOrb`/`EchoFlask`), Explode vs. Kneel deaths, zero turret-spinning, `BossBar`/enemy chip drain, co-op revive ring/synergy arcs/tether shimmer, 8-stage visual/perf audit | **Built & automated-verified (rolled into `gemini/integrated-wave6`)** | Owner playtest, visual review, **human audio listening**, and font pick (`REVIEW_QUEUE.md`) |
| **Antigravity Wave 5** (`gemini/integrated-wave5` @ `5e4cea7`) | Antigravity | P0 visual fixes (`BuriedPass` grounded pier/snowfield/banner, `Ashforge` molten cylinder & 13 banner crests, `Awakening` plaza placeholders/roof/apron/mill keystone), P1 visual fixes (`SaltPans` boulders/stairs, `Highmarch` conduit brackets/spear bars/jamb), `ScenePerfOptimizer` + `PerformanceBudgetTests` on `Greenwood`/`WarFront`/`Fenlight`, `BiomeAtmosphereVfx` (9 biome profiles), `SunShaftRig`, `CombatImpactVfx`, `ExpandedCoopCampaignTests` + 6 live 2P gameplay PNGs | **Built & automated-verified (rolled into `gemini/integrated-wave6`)** | Verified in `p0-fixes/`, `p1-fixes/`, `perf-pass/`, `gameplay-live/` |
| **Antigravity Wave 6** (`gemini/integrated-wave6` @ `8955218`) | Antigravity | Final P1 visual polish (`Greenwood` cedar log & amber heartwood rings, `Fenlight` planked crates/canopies/dusk fog `42–108m`/calm `HeronArena`, `WarFront` smooth meadow & flagstone curb), `Awakening`/`Ashforge` perf pass (bringing 5-stage total to `-1,689,711` shadow-pass tris, `-393` shadow casters, `112+` GPU-instanced mats, `0` dup groups), editorial `AbilityGuide` ribbon with auto-suppression, dual radial gold-white `GuardBreak` shockwaves, `CheckpointRefugeVfx`, `CoopBossEdgeCaseTests` (4 scenarios) + `ProgressionHud` `<Gamepad>/select` fix, `EchoVignette._lightReach` + `EchoToon.shader` `Lamplit` 0-warning cleanup, refreshed live 2P captures | **Built & automated-verified (918/918 green, 0 C#/shader warnings, Windows `Echo.exe`)** | Owner playtest, visual/perf review, **human audio listening**, and font pick (`REVIEW_QUEUE.md`) |
| **Claude campaign finale & D64** | Claude | **Lost Valley** & **Old Capital** stages; D64 Issues **23** (`StageTravel*`, `StageSummaryPanel`, `StageExit`, `Echo.Story` wordless story pages), **24** (body-native boss hit tells replacing hovering marks), **25** (early boss upgrades: Mill Hare, Customs Machine, Guard-lord) | **In progress** (files reserved in `CLAUDE_STATUS.md`) | Claude status delivery + owner playtest |
| **Owner sign-off gates** | Owner | Playtest `Builds/Windows/Echo.exe`, review `gameplay-live/`, `p0-fixes/`, `p1-fixes/`, `w6-visual/`, `perf-pass/`, `w6-perf/`, `early-terrain/`, `tidelock-terrain/`, `menus-live/`, and `campaign-tour/REPORT.md`, **listen to Issue 22 audio/music** (0 humans have listened yet), pick OFL font in [`FONT_PROPOSAL.md`](../design/FONT_PROPOSAL.md), approve merges into `main` | **Awaiting owner** | Human sign-off |

---

## Historical board & Codex/Claude archive (22–24 December 2026)

**Ashforge** · [Riverworks terrain](../gameplay/ashforge/riverworks/README.md) supersedes the earlier layout. Keep both banks, one east loop open, no western prerequisites. Timing unproven.

**OC-03** · [Aftermath staging](../../Art/Blender/OldCapital/Aftermath/README.md) for later hall integration. Preview one branch after victory, fade to credits once and keep choice authority open. The first transition study is staged.

**Baseline · 22 December 2026.** The 19:04 build extends Saltcoast through the Guard-lord disarm. The shard is required for travel. Quitting still loses progress *(superseded on 24 Dec by `JourneySave` on `gemini/integrated-wave4`)*.

## Pick up here

[Campaign scale comparison](../gameplay/campaign-scale/README.md) · Seven route profiles on a common grid. East bank remains a proposal. Fast duo exploration still needs work.

**Owner scope correction** · [Exploration and enemy standard](STAGE_AUDIT.md). Greenwood, Ashforge and Fenlight are district studies. None demonstrates 15 minutes of exploration before combat. Codex next compares scaled 2D maps and exploration budgets before enemy concepts, objectives and greyboxes. Hold detailed models. Animation checks do not certify game feel.

**Current priority** — [Saltcoast from market to return](SALTCOAST_SLICE.md). Finish the slice and connect the campaign before the tutorial terrain pass.

**22 Dec 19:04** — [Play through the duel](../../Builds/Windows/Echo.exe). See [review](REVIEW_QUEUE.md). Continue 006.

**Owner feedback · 22 Dec** — [Current manual review list](PLAYTEST.md). Claude handles replay affordance, court lighting, hostile inventory and stage loading. Codex supplies the Hare emergence, missing motion and travel art. [Stage flow](tasks/003-stage-flow.md) supersedes walking directly from the mill to the War Front. Preserve combat and recovery checks.

**002 character upgrade** — [Cast checklist and archive](CAST.md). Claude stages the revised playable guard and checks motion in Unity. Codex builds the [queued character revisions](BLENDER_QUEUE.md). Continue combat and route checks in parallel.

| Order | Task | Owner | State | Next result |
|---|---|---|---|---|
| 1 | [002 Tutorial and shared combat](tasks/002-tutorial.md) | Claude | Built & automated-verified (awaiting owner playtest/sign-off) | Defence retries demonstrated; Issue 3 cancels + Issue 15 ability guide + Wave 3 combat juice integrated on `gemini/integrated-wave4`. |
| 2 | [003 Mill and route](tasks/003-mill.md) | Claude | Built & automated-verified (awaiting owner playtest/sign-off) | Shard prerequisite, repeat and cancellation verified; D51 Awakening terrain + EchoVignettes integrated on `gemini/integrated-wave4`. Claude Issue 25 upgrades Mill Hare. |
| 3 | [001 Opening through village](tasks/001-opening.md) | Claude | Built & automated-verified (awaiting owner playtest/sign-off) | Connected Awakening D51 terrain (`-56.5%` renderers), golden hares, and painted menus integrated; verify in owner playtest. |
| 4 | [004 Saltcoast market](tasks/004-market.md) | Claude | Built & automated-verified (awaiting owner playtest/sign-off) | WarFront/Saltcoast `Z=222..374` D51 sculpted terrain & alive soldiers integrated on `gemini/integrated-wave4`. |
| 5 | [005 Planted Echo and tide lock](tasks/005-lock.md) | Codex design → Claude prototype | Built & automated-verified (awaiting owner playtest/sign-off) | `TideLock.unity` upgraded with D51 coastal cove (`5049e63`); owner bypass & co-op check pending. |
| 6 | [006 Guard-lord and second shard](tasks/006-lord.md) | Codex + Claude | Built & automated-verified (awaiting owner playtest/sign-off) | Salt Pans & Mirror Ray built (23 Dec); Claude Issue 25 upgrades Customs Machine & Guard-lord. |
| 7 | [007 Persistence and campaign](tasks/007-campaign.md) | Claude / Antigravity | In progress | `JourneySave`/`Continue` built on `gemini/integrated-wave4` (`14dce14`); Claude building Lost Valley & Old Capital finale + Issue 23 story pages. |

**Codex now** — Heavy animation pair and [Heron fork](../gameplay/fenlight/README.md) delivered. [Ray and fork](../../Art/Blender/Saltcoast/RiftFork/README.md) staged. [Lost Valley return](../../Art/Blender/LostValley/Return/README.md) staged. Claude and owner continue Saltcoast integration. Codex delivered the [Salt road](../../Art/Blender/Transitions/CP01/README.md) and [return Hare study](../../Art/Blender/CombatStudies/CB01/README.md). [Fenlight ferry](../../Art/Blender/Transitions/CP02/README.md) staged. [Mill shortcut](../../Art/Blender/Greenwood/MillLink/README.md) and [west ferry](../../Art/Blender/Fenlight/ReedLink/README.md) staged. Both specialists finished their initial district studies. See [queue](BLENDER_QUEUE.md). Claude has the [stage review and Saltcoast rescue pilot](STAGE_AUDIT.md). Tutorial terrain deferred by owner. See [production sequence](GAME_PLAN.md). Owner and Claude handle Unity verification. The pursuit, lost battle and twin bells passed Blender checks. Check ART REQUEST entries from Claude and the [Blender queue](BLENDER_QUEUE.md) before authoring. Claude verifies playback and reports any mismatch. Build Blender stages ahead in BLENDER_QUEUE.md order while Unity integration proceeds independently.

**Claude now** — Working on Lost Valley, Old Capital, and D64 Issues 23–25 (`CLAUDE_STATUS.md` "Working on now"). Use [standing instructions](WORKFLOW.md) and [current implementation brief](../gameplay/opening/CLAUDE_NEXT.md). Log the task ID and evidence in [Claude status](../gameplay/opening/CLAUDE_STATUS.md). Move to the next ready increment while review is pending. If a choice is undecided, isolate the prototype or choose an independent task.

**Owner now** — Review the Wave 1–6 evidence in [review queue](REVIEW_QUEUE.md) and play `Builds/Windows/Echo.exe` (solo & 2P). Only the owner accepts play feel, audio quality, font choice, or canon. No administrative handoff between agents is needed while all tracks are active.

## Control

Codex maintains this file. Claude's newer implementation reports take precedence over a stale snapshot. Never infer an accepted playtest from a passing test. P0 is a stop or lost progress. P1 is an unreadable or broken core action. P2 is polish. P3 is an experiment. Defer P2 and P3 to [backlog](BACKLOG.md).

[Campaign and combat tracker](GAME_PLAN.md) · [Evidence workflow](CAPTURE.md) · [Art expectations](ART_DIRECTION.md) · [Decision index](DECISIONS.md) · [Playtest records](../playtests/) · [Issue board](../issues/README.md) · [Campaign 8-stage audit](../playtests/campaign-tour/REPORT.md)

[Ashforge return study](../gameplay/ashforge/dispatch/README.md) compares the lean route with a dispatch failure. Try the lean route first. [Greenwood layouts](../gameplay/greenwood/layouts/README.md) favour the river crossings on paper.

[Greenwood crossings](../gameplay/greenwood/crossings/README.md) · Fast solutions miss the target with camp shortcuts. [Fenlight alternative A](../gameplay/fenlight/layouts/README.md) and [wet and dry encounters](../gameplay/fenlight/roster/README.md) remain 2D proposals.

[Fenlight crossing](../gameplay/fenlight/channels/README.md) · Two-intake paper route estimates 15:22 fast but skipping the vent reduces it to 14:14. [Highmarch options](../gameplay/highmarch/layouts/README.md) and [cave studies](../gameplay/highmarch/roster/README.md) are proposals. Existing road roster takes precedence.

**Owner direction** · Prioritise splash illustrations and gameplay-camera mockups of ordinary enemies, activities and puzzles. [Greenwood visuals and level activities](../gameplay/ACTIVITIES.md). Keep Easter eggs simple. One shared clear star is a proposal. Defer the larger reward system.

[Ashforge visuals](../gameplay/ashforge/visuals/README.md) · Four illustrated references. Fenlight illustrations next. Old Capital guard poses and archive routes are staged in 2D.

**23 Dec** · [Claude status](../gameplay/opening/CLAUDE_STATUS.md) supersedes the 22 Dec baseline for standalone stages. Highmarch, Buried Pass, Ashforge and Fenlight reported. Greenwood complete on `main` (23 Dec 22:21). Campaign continuity and solo tuning remain open. [Activity references](../gameplay/ACTIVITIES.md).

**Menu art** · [Five backgrounds and sample layout](../gameplay/menus/index.html) ready for owner review. Unity menu integration built on `gemini/integrated-wave4` (live shots in `docs/playtests/menus-live/`).

**Story art** · [Eight new screens](../gameplay/menus/index.html#06-fall) staged for review. Endings provisional.

**Menu pass 3** · [29 screens](../gameplay/menus/index.html#14-guardlord) and [D63 choice preview](../gameplay/menus/upgrades.html). Concept only. Keep the Stag's original deer muzzle for animation. Finale tab contains spoilers.

**Campaign review** · [Story coverage and missing links](STORY_COVERAGE.md). Eight selectable journey entries across three chains. Lost Valley and Old Capital in progress. New scene ideas are proposals.

**Saltcoast** · [Interactive witness and seal routes](../gameplay/saltcoast/memory/README.md). Four proposed clues connect the accusation to the Ray. Route scale remains unproven.

**24 Dec** · [Roster review](STORY_COVERAGE.md#roster-correction--24-december) and [Greenwood crossing](../gameplay/greenwood/story/README.md). Three proposed rulers. Highmarch windbreak next. No change to Claude's active finale work.

**Highmarch proposal** · [Rescue and convoy recall](../gameplay/highmarch/story/README.md). The living lord stays inside the keep. Only his memory crosses into the tangled pass. Ashforge follows the maker's mark.

**Ashforge proposal** · [Bath and landing](../gameplay/ashforge/story/README.md). Supersedes the contested gear idea. The recorded smith lifts a broken collar, the gear proceeds automatically and the restored hoist reveals why the king severed the valley.

**Audio direction** · [Event priorities and boss cues](../../Art/Audio/Direction/README.md) · [77-file listening room](../../Art/Audio/Direction/index.html). Source review only. Unity 91-clip procedural audio + music built on `gemini/integrated-wave4` (human listening pending).

**[Rolling worklist](WORKLIST.md)** · [Opening animatic and placement notes](../gameplay/opening/story/README.md) staged. [Saltcoast bell lesson](../gameplay/saltcoast/lesson/README.md) and [Fenlight atlas](../gameplay/fenlight/story/README.md) staged. [Lost Valley story and Hound studies](../gameplay/lost-valley/story/README.md) staged. [Capital hall](../gameplay/old-capital/story/index.html) and [seven clue paths](../gameplay/old-capital/story/clues.html) staged against the current 18 m radius island. [Three boss escape studies](../gameplay/combat/escape/index.html) staged. [Fenlight traversal and spear timing](../gameplay/fenlight/routes/index.html) staged. [Saltcoast ward routes](../gameplay/saltcoast/ward/index.html) and [three valley home studies](../gameplay/lost-valley/homes/index.html) staged. [Capital roots](../gameplay/old-capital/roots/index.html) staged. [Three ordinary enemy groups](../gameplay/combat/groups/index.html) staged. [Gale road, wreck bell and high boards](../gameplay/traversal/index.html) staged. [Ashforge machinery](../gameplay/ashforge/machines/README.md) staged. Late escort may pause the gear under press three in the timing study. [Valley and pass encounters](../gameplay/combat/crossings/index.html) staged. [Keeper combat](../gameplay/old-capital/keeper/index.html) staged. Salt Pans encounters next. [Eight offline listening rooms](../../Art/Audio/Direction/index.html) staged. Listening pending.

**Audio reference** · Codex owns the [combat listening sprint](../../Art/Audio/Direction/SPRINT.md). [Ram timing prototype](../../Art/Audio/ClockhornRam/README.md) ready with placeholder audio.
