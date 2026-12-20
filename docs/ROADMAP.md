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
- **M9:** implemented 2026-12-20 (D22); EditMode 173/173 and PlayMode 45/45 pass. **Awaiting human playtest** (`docs/playtests/2026-12-20-M9.md`).
