# Roadmap

Small playable increments. **A milestone from M1 onward is complete only after a human playtest** recorded in `docs/playtests/`. Automated test runs and builds prove stability, never human sign-off.

| # | Milestone | Done when |
|---|---|---|
| M0 | Project setup | Unity project, packages, assemblies, empty arena scene; EditMode/PlayMode tests and a Windows build run from the command line. No gameplay. |
| M1 | Two-player movement | Run and jump; solo player uses keyboard or controller for one character; second player joins on another device; shared camera frames both. Playtested. |
| M2 | Dodge roll | Roll as a movement action with tunable distance/duration. Invincibility and perfect dodge stay undecided. Playtested. |
| M3 | First sword combo | 3-hit light combo with buffered input windows, hitboxes, training dummy with hit reaction. Rewards timing over mashing. Playtested. |
| M4 | Attack set | Heavy attack, aerial attack, attack out of a dodge. Playtested. |
| M5 | Enemies | Two complementary enemy archetypes, health/damage, player death and respawn. Playtested. |
| M6 | Arena + mini-boss | Wave arena and one mini-boss. Go/no-go review: is the core loop fun enough to expand into levels? |
| M7 | First level slice | A greybox level: jump section over pits, ledges, three fights with the existing enemies, checkpoints, falls back to the last checkpoint, and a boss room with the Bulwark. No Undecided items. Playtested. |
| M8 | Menus and settings | Basic title screen, pause menu any player can open (Resume, Restart, Settings, Quit to title), and a settings screen: display mode, resolution, V-Sync, frame-rate cap, volume, and a controls reference. Saved between runs. Works with mouse, keyboard and controller. Playtested. |
| M9 | Training ground | A test scene with training dummies where you click to spawn enemies (Lunger, Spitter, Bulwark), plus clear-all. Reachable from the title screen. Playtested. |
| M10 | Defense | Hits only stagger you if you were mid-attack (then a short window to roll out); otherwise you keep control. Rolling never makes you invincible. Parry (L / B): a short window that negates a melee hit or a projectile and staggers the attacker; a missed parry leaves you briefly open. Controller roll moves to the left trigger. Playtested in the training ground. |
| M11 | Attack polish | Smoother aerial and dash slashes; aerial heavy becomes an overhead downward smash; dash heavy becomes a roll into a sword lunge. Playtested. |
| M12 | Player character | The outcast echo guard (D27) on the Quaternius base body and animations (D28), dressed and rigged in Blender from scripts in the repo, imported to Unity as a Generic rig (clips baked on its own skeleton), a URP toon shader, Unity Cloth on the cloak, runtime afterimages and shed echo fragments (particles in world space, replacing the modelled cubes) and per-player echo colours for co-op. Readable swings authored for every attack (D29), charged heavy, parry animation and swing trails. Playtested. |
| M13 | Enemy look and telegraphs | The Lunger, Spitter and Bulwark get real models and animated wind-ups you read from the body (a pose, a coil, a weapon raised), not from a colour change; the pink attack zones stay as a training-ground option only. |
| M14 | Answer enemies I | Shieldbearer/Customs Machine and directional-block archetypes where heavy blows and parries open defenses. D26. |
| M15 | Answer enemies II | Region-specific answer enemies across Saltcoast, Highmarch, Ashforge, Fenlight and Greenwood (Quay Crab, Raker, Pan Skate, Ramkin, Wayguard, Rimebell, Cinderfin, Hookhand, Slagtoad, Wakeblade, Snuffwing, Falselight, Stumplash, Leafwing, Tollbell). D26 / D48 / D53. |
| M16 | Plunge enemies and planted echo | Planted echo (record & replay, charge-earned) + puzzles (twin bells, valves, winches, beacon relays) + attack-matchup enemies covering Aerial Slash, Dash Slash, Rolling Lunge, Lv2 Charged Heavy, open-only Plunging Smash, and Echo Crossfire. |
| M17 | Parry echo & co-op combat loop | Defense cancels, early press buffering, partner revive (2 s beside fallen partner, D63), soft co-op leash, shared levelling with per-player 1-of-3 upgrades, Echo Flasks (`Q`/`LB`), and golden hares. |
| M18 | Machine animal bosses | Mill Hare, Customs Machine, Guard-lord, Mirror Ray, Clockhorn Ram, Kiln Pangolin, Lantern Heron, and Belfry Stag built around readable openings and player moves (D26, D48–D61). |
| M19 | Campaign regions (1–8) | Sculpted D51 stages for Awakening, WarFront/Saltcoast, SaltPans, Highmarch, BuriedPass, Ashforge, Fenlight, and Greenwood, plus TideLock coastal cove. |
| M20 | Finale regions & D64 polish | Lost Valley & Old Capital finale stages, D64 wordless story pages & stage-summary transitions (Issue 23), body-native boss hit tells (Issue 24), early boss upgrades (Issue 25), and Wave 5–6 visual/perf/atmosphere polish. |
| M21 | Echo scenes, menus & audio | Wordless 10 s silhouette `EchoVignette` scenes in-world (Issue 20), painted living menus with stage previews & persistent `JourneySave`/`Continue` (Issue 21), and 91-clip procedural SFX + Echo-motif biome/boss music (Issue 22). |

**Order (D30):** gameplay first, then regions and bosses, then story scenes, presentation, and finale polish.

**Names:** enemy, zone and boss names in this table are working names (D31).

**Later / awaiting owner decision:** OFL font selection ([`docs/design/FONT_PROPOSAL.md`](design/FONT_PROPOSAL.md)), player-chosen cloak/echo colours in Settings, hitbox review against real blades, and final custom model for the tiny golden hares.

## Status

### Human-playtested milestones (M0–M11)
- **M0:** complete (2026-12-19). EditMode 3/3 and PlayMode 2/2 pass in batch mode; Windows build succeeds.
- **M1:** complete (2026-12-20). EditMode 34/34, PlayMode 6/6; playtest 2 chose configurable separation (later refined to `Soft` leash in Issue 2).
- **M2:** complete (2026-12-20, D14). EditMode 62/62, PlayMode 8/8.
- **M3:** complete (2026-12-20, D15). EditMode 89/89, PlayMode 15/15.
- **M4:** complete (2026-12-20, D17). EditMode 107/107, PlayMode 19/19.
- **M5:** complete (2026-12-20, D18). EditMode 131/131, PlayMode 25/25.
- **M6:** complete (2026-12-20, D19). EditMode 148/148, PlayMode 31/31; go/no-go: **Go**.
- **M7:** complete (2026-12-20, D20). EditMode 158/158, PlayMode 36/36.
- **M8:** complete (2026-12-20, D21). EditMode 167/167, PlayMode 42/42 (later upgraded to painted living menus in Issue 21).
- **M9:** complete (2026-12-20, D22). EditMode 173/173, PlayMode 45/45 (`docs/playtests/2026-12-20-M9.md`).
- **M10:** complete (2026-12-20, D23). EditMode 182/182, PlayMode 51/51 (`docs/playtests/2026-12-20-M10.md`).
- **M11:** complete (2026-12-20, D24). EditMode 191/191, PlayMode 53/53 (`docs/playtests/2026-12-20-M11.md`).

### Campaign regions, combat & polish milestones (M12–M21)
- **M12–M19 (Cast, 8 Campaign Stages, 8 Bosses, Co-op & Wave 1 Issues 1–16/18/19):** **Built & automated-verified (awaiting full owner playtest/sign-off).** All 8 campaign stages (`Awakening`, `WarFront`/Saltcoast, `SaltPans`, `Highmarch`, `BuriedPass`, `Ashforge`, `Fenlight`, `Greenwood`) and Wave 1 issues + Small Faults #8–#11 are merged on `main` (`cfbfedd`). Owner partial feedback recorded in `docs/playtests/2026-12-23-owner-feedback.md` (D62–D64).
- **M19/M21 (Waves 2–4 on `gemini/integrated-wave4` @ `fffa3b3`):** **Built & automated-verified (awaiting owner playtest/sign-off).** Includes D51 sculpted early terrain (`Awakening`, `WarFront`/`Saltcoast`, `TideLock`), 10 s silhouette `EchoVignette` v2 + `BossEntrance`/`BossVictoryOverlay`, living painted menus + `0.35 s` level preview crossfades + `Testing` cheats + `[Tab]`/`[D-pad ↓]` 2P upgrade drawer + persistent `JourneySave`/`Continue` + Golden Hare badge, 91-clip procedural audio & Echo-motif music (peaks `< -1.3 dBFS`, `0.00000` loop seams; **no human has listened yet**), Dark Souls/Hob healing loop (`HealthOrb`, `FlaskPickup`, `EchoFlask` on `Q`/`LB`), Explode vs. Kneel deaths, zero turret-spinning, `BossBar`/enemy chip drain, co-op revive ring & synergy arcs, OFL font proposal ([`docs/design/FONT_PROPOSAL.md`](design/FONT_PROPOSAL.md)), and automated 8-stage visual/perf audit ([`docs/playtests/campaign-tour/REPORT.md`](playtests/campaign-tour/REPORT.md)).
- **M19–M21 Polish & Verification (Waves 5–6 on `gemini/integrated-wave6` @ `8955218`):** **Built & automated-verified (awaiting owner playtest, human audio listening, and OFL font sign-off).** **918/918 green** (`818` EditMode + `94` PlayMode core regression + `6` Expanded 2P Campaign, Live Capture & Boss Edge-Case PlayMode tests), **0 C# compiler warnings, 0 shader warnings** (`EchoVignette._lightReach` wired + `EchoToon.shader` `Lamplit` fixed), clean standalone Windows release build (`Builds/Windows/Echo.exe`).
  - **All P0 & P1 visual defects fixed & URP-verified across all 8 campaign stages:** `BuriedPass`, `Ashforge`, `Awakening` ([`p0-fixes/`](playtests/p0-fixes/)), `SaltPans`, `Highmarch` ([`p1-fixes/`](playtests/p1-fixes/)), and `Greenwood`, `Fenlight`, `WarFront` ([`w6-visual/`](playtests/w6-visual/)).
  - **5-stage performance pass (`ScenePerfOptimizer` + `PerformanceBudgetTests`):** Cut **`-1,689,711` shadow-pass triangles** and **`-393` shadow casters** across `Greenwood`, `WarFront`, `Fenlight`, `Awakening`, and `Ashforge`, enabled GPU instancing on **112+ environment materials** (`0` duplicate material groups), zero visual regression ([`perf-pass/PERF_REPORT.md`](playtests/perf-pass/PERF_REPORT.md), [`w6-perf/PERF_REPORT.md`](playtests/w6-perf/PERF_REPORT.md)).
  - **Atmosphere, UI & Co-op Combat Craft:** `BiomeAtmosphereVfx` (9 biome air particle profiles), `SunShaftRig`, `CombatImpactVfx` (blade hit flashes, co-op dash ribbons, dual radial gold-white `GuardBreak` shockwaves), `CheckpointRefugeVfx` (golden shrine spire + flask-refill shimmer), feathered dark-ink & warm-gold editorial `AbilityGuide` ribbon with auto-suppression during boss fights/entrances/pause/travel, `CoopBossEdgeCaseTests.cs` (4 PlayMode scenarios) + real co-op bug fix in `ProgressionHud.cs` (removed undocumented `<Gamepad>/select` conflict with P2's `Session/Leave`), and 6 live 2P co-op gameplay captures ([`gameplay-live/`](playtests/gameplay-live/)).
- **M20 (In flight):**
  - **Claude:** Lost Valley & Old Capital finale stages + D64 Issues 23–25 (`StageTravel*`/`Echo.Story` story pages, body-native boss hit tells, early boss upgrades).
  - **Antigravity Wave 7:** Docs/boards/audit sync and follow-on polish tracks building on `gemini/integrated-wave6` (`8955218`).
