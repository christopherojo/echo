# Roadmap

Small playable increments. **A milestone from M1 onward is complete only after a human playtest** recorded in `docs/playtests/`.

| # | Milestone | Done when |
|---|-----------|-----------|
| M0 | Project setup | Unity project, packages, assemblies, empty arena scene; EditMode/PlayMode tests and a Windows build run from the command line. No gameplay. |
| M1 | Two-player movement | Run and jump; solo player uses keyboard or controller for one character; second player joins on another device; shared camera frames both. Playtested. |
| M2 | Dodge roll | Roll as a movement action with tunable distance/duration. Invincibility and perfect dodge stay undecided. Playtested. |
| M3 | First sword combo | 3-hit light combo with buffered input windows, hitboxes, training dummy with hit reaction. Rewards timing over mashing. Playtested. |
| M4 | Attack set | Heavy attack, aerial attack, attack out of a dodge. Playtested. |
| M5 | Enemies | Two complementary enemy archetypes, health/damage, player death and respawn. Playtested. |
| M6 | Arena + mini-boss | Wave arena and one mini-boss. Go/no-go review: is the core loop fun enough to expand into levels? |
| M7 | First level slice | A greybox level: jump section over pits, ledges, three fights with the existing enemies, checkpoints, falls back to the last checkpoint, and a boss room with the Bulwark. No Undecided items. Playtested. |
| M8 | Menus and settings | Basic title screen (Level 01, Arena, Settings, Quit), pause menu any player can open (Resume, Restart, Settings, Quit to title), and a settings screen: display mode, resolution, V-Sync, frame-rate cap, master volume, and a controls reference. Saved between runs. Works with mouse, keyboard and controller. Placeholder look. Playtested. |
| M9 | Training ground | A test scene with training dummies where you click to spawn enemies (Lunger, Spitter, Bulwark), plus clear-all. Reachable from the title screen. Playtested. |
| M10 | Defense | Hits only stagger you if you were mid-attack (then a short window to roll out); otherwise you keep control. Rolling never makes you invincible. Parry (L / B): a short window that negates a melee hit or a projectile and staggers the attacker; a missed parry leaves you briefly open. Controller roll moves to the left trigger. Playtested in the training ground. |
| M11 | Attack polish | Smoother aerial and dash slashes; aerial heavy becomes an overhead downward smash; dash heavy becomes a roll into a sword lunge. Playtested. |
| M12 | Player character | The outcast echo guard (D27) on the Quaternius base body and animations (D28), dressed and rigged in Blender from scripts in the repo, imported to Unity as a Generic rig (clips baked on its own skeleton), a URP toon shader, Unity Cloth on the cloak, runtime afterimages and shed echo fragments (particles in world space, replacing the modelled cubes) and per-player echo colours for co-op. Readable swings authored for every attack (D29), charged heavy, parry animation and swing trails. Playtested. |
| M13 | Enemy look and telegraphs | The Lunger, Spitter and Bulwark get real models and animated wind-ups you read from the body (a pose, a coil, a weapon raised), not from a colour change; the pink attack zones stay as a training-ground option only. First pass built 2026-12-21 (D32): models, a clip per attack phase, afterimage tells, tiered hit reactions; awaiting the user's review of the look and a playtest. |
| M14 | Answer enemies I | Shieldbearer (a front shield deflects light hits; a heavy knocks it aside) and Duelist (blocks everything from the front; opens up briefly after a parry). In the training ground's spawn menu and used in encounters. D26. Playtested. |
| M15 | Answer enemies II | Mender (its wounds close back up unless a full light combo lands), Flickers (fast packs that dodge a heavy's wind-up; lights win) and Warden (a caster that backs away and fires; a rolling lunge closes the gap). D26. Playtested. |
| M16 | Plunge enemies and planted echo | Phalanx (a shield line you jump over and smash into) and Burrower (jump its shockwave, plunge onto its mound). Then the planted echo: leave an echo that repeats your next combo (D25), with a Two-faced guardian that needs two angles. Trigger and limits decided with the user first. Playtested. |
| M17 | Parry echo | A successful parry leaves an echo that counterattacks (D25). Limits decided with the user first. Playtested. |
| M18 | Machine animal boss | The first of the founders' machine animals as a boss built around one or two player moves (D26). Playtested. |
| M19 | Tangled zone slice | The opening level rebuilt as the first tangled zone: a flickering world, the machine animal boss, the first shard. Story moments are placeholders until M21. Needs opening beats and names. Playtested. |
| M20 | First guard | A guard-lord's kingdom border and a guard boss fight with a guard who doesn't trust the player. Needs the user's pick of guard and fighting style. Playtested. |
| M21 | Echo scenes | Frozen or replaying echo moments of the past that the player walks into; the storytelling system, added to the levels once they exist (D30). Needs the user's call on wordless vs dialogue. Playtested. |

**Order (D30):** gameplay first. Enemies (M13-M18), then stages and levels (M19-M20), then story scenes last (M21): there is no point in scenes without a game to put them in.

**Names:** enemy, zone and boss names in this table are working names (D31).

**Pulled forward: planted echo test version (D34, built 2026-12-21, awaiting playtest).** Record 2 seconds, replay automatically. Checklist: `docs/playtests/2026-12-21-planted-echo.md`. Charges added as a trial (D35). Left for M16: puzzle looping, stagger limits, fading at closed doors.

**To do, hitboxes (user's note, 2026-12-21; details to settle with the user):** every attack still uses a plain box in front of the body, set before the real models and animations existed. Review them against the current blades, bodies and swings, for the player and the enemies, and decide what happens to the pink attack-zone boxes.

**Later (not scheduled):** player-chosen cloak colour and echo colour in Settings; the finisher's sword jitter after the spin (`docs/playtests/2026-12-21-M12.md`).

## Status
- **M0:** complete (2026-12-19). EditMode 3/3 and PlayMode 2/2 pass in batch mode; Windows build succeeds.
- **M1:** implemented 2026-12-19; EditMode 34/34 and PlayMode 6/6 pass. First playtest 2026-12-20: joining and leaving work; the hard separation limit felt restrictive. Separation made configurable with off-screen bubbles; playtest 2 chose **Free** (D13). **Complete (2026-12-20).**
- **M2:** implemented 2026-12-20 (D14); EditMode 62/62 and PlayMode 8/8 pass. Playtest 2026-12-20: roll feels good. **Complete (2026-12-20).**
- **M3:** implemented 2026-12-20 (D15). Playtest 1: camera too close by default and mashing still got a little through; fixed with a camera distance range and a drop stumble. EditMode 89/89 and PlayMode 15/15 pass. Playtest 2 accepted. **Complete (2026-12-20).**
- **M4:** implemented 2026-12-20 (D17); EditMode 107/107 and PlayMode 19/19 pass. Playtest accepted. **Complete (2026-12-20).**
- **M5:** implemented 2026-12-20 (D18); EditMode 131/131 and PlayMode 25/25 pass. Playtest accepted. **Complete (2026-12-20).**
- **M6:** implemented 2026-12-20 (D19); EditMode 148/148 and PlayMode 31/31 pass. Playtest accepted; go/no-go: **Go** (move on to M7). **Complete (2026-12-20).**
- **M7:** implemented 2026-12-20 (D20); EditMode 158/158 and PlayMode 36/36 pass. Playtest accepted ("fine for now"). **Complete (2026-12-20).**
- **M8:** implemented 2026-12-20 (D21); EditMode 167/167 and PlayMode 42/42 pass. Playtest accepted. **Complete (2026-12-20).**
- **M9:** implemented 2026-12-20 (D22); EditMode 173/173 and PlayMode 45/45 pass. Playtest accepted (`docs/playtests/2026-12-20-M9.md`). **Complete (2026-12-20).**
- **M10:** implemented 2026-12-20 (D23); EditMode 182/182 and PlayMode 51/51 pass. Playtest accepted (`docs/playtests/2026-12-20-M10.md`). **Complete (2026-12-20).**
- **M11:** implemented 2026-12-20 (D24); EditMode 191/191 and PlayMode 53/53 pass. Playtest accepted (`docs/playtests/2026-12-20-M11.md`). **Complete (2026-12-20).**
