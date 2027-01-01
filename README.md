# Echo

A stylized 3D action-adventure for one to four players on one screen: sword fights that live from timing, movement, memories told without words, and an echo of yourself that repeats what you did.

**Version 1.5.0** (1 January 2027). Fourteen stages from Awakening to the Old Capital with a boss in nearly every one, three endings, an endless Combat Arena and a Training Ground. Windows build: `Builds/Windows/Echo.exe`.

## Versions

Echo counts its versions as `MAJOR.MINOR.PATCH`, the usual way ([Semantic Versioning](https://semver.org)). There is one number for each build that is packed to be shared.

- **MAJOR** goes up for a big new release of the whole game, or when old saves no longer work.
- **MINOR** goes up for anything new: a stage, a boss, a mode, a setting. PATCH starts at 0 again.
- **PATCH** goes up when a build only repairs something.

The same number stands in the game, under Settings, and in `ProjectSettings` (`bundleVersion`).

| Version | Date | What it brought |
|---------|------|-----------------|
| **1.5.0** | 2027-01-01 | **Echoes that count:** four new echo moves (the echo pushes you, dodges with you, adds its blow to your sword, catches a blow for you), up to three echoes at once, and their blows hurt bosses. A new stage, **The Tangled Mile**, teaches them one by one and ends in a race against the clock with bronze, silver and gold. **Every boss is harder:** more health from the start, new attacks, attacks in rows, echoes of their own; the blows hit where you see them. The Drum Captain fights before full stands with a march and snowballs; the Cablewright hangs from its cables until they are struck loose; the last boss throws his chain. After every boss a comic of three pages: together they tell what happened that night, and none gives the next boss away. Each boss notices you before the first fight. Whoever falls off an edge lies near it and can be helped up there. |
| **1.4.0** | 2026-12-31 | A switch "No healing before bosses", always on with Impossible. The bells before the Customs Machine and the echo gates show a sword and a diamond for the two blows, in the colour of whoever they belong to; with two players each has a bell of their own. The upgrade stone in the Training Ground offers None, Some, All and Custom. Repaired: both lists there never showed which line was chosen, and its bows shot with nobody near. |
| **1.3.0** | 2026-12-30 | A sign, a sound and a buzz when somebody swings too fast. A well before every boss that heals and fills flasks. A new try always begins with a flask. The three guards give a part of the crown. A place to try upgrades out in the Training Ground. A cheat for attacks without a wait. The title begins with one player; the others hold Enter or Start to join. |
| **1.2.0** | 2026-12-29 | The endless Combat Arena, the new Training Ground with a place for every move, a course against the clock, and 22 foes and 10 bosses to call. |
| **1.1.0** | 2026-12-29 | Three new endings. Three guard bosses with stages of their own: the Drum Captain, the Cablewright and the Ferry Warden. Riddles and bosses for three and four players. PlayStation buttons. Reading speed of the comic pages. |
| **1.0.1** | 2026-12-28 | Repaired: players were hit while the camera held them still. |
| **1.0.0** | 2026-12-28 | The first version that was shared: the whole journey for one to four players, with difficulty by the number of players. |

Before that (19 to 28 December 2026, 0.x, never shared): movement, sword and echo; the first stages; the regions from Saltcoast to Fenlight; the Lost Valley and the Old Capital; the comic pages, saves and upgrades; four rounds of playtests.

## Requirements
- Windows 10/11
- Unity **6000.3.10f1** (Unity 6.3 LTS) via Unity Hub
- Git with **Git LFS**
- Optional: up to four controllers, Xbox or PlayStation (the keyboard alone is enough for one player)

## Setup
```powershell
git lfs install
git clone https://github.com/christopherojo/echo.git
```
Open the folder in Unity Hub (Add → project from disk) with Unity 6000.3.10f1.

For Unity scene/prefab merges, register UnityYAMLMerge once per clone:
```powershell
git config merge.unityyamlmerge.name "Unity SmartMerge"
git config merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/6000.3.10f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A"
```

## Playing
Open `Assets/Echo/Scenes/MainMenu.unity` and press Play (or run `Builds/Windows/Echo.exe` after a Windows build).

The game begins with one player: whoever presses Enter or A on the first page. Everybody else holds Start on their controller (or Enter on the keyboard) to join, on the title or in the middle of a stage. The title leads to **Play** / **Continue**, the journeys, **Levels**, **Settings**, **Controls** and a **Testing** page with cheats and every boss by itself.

| Action | Keyboard / mouse | Xbox controller |
|--------|------------------|-----------------|
| Move | WASD / arrow keys | Left stick |
| Jump (hold for higher) | Space | A |
| Dodge roll | Left Shift | LT |
| Parry | L | B |
| Attack (three in time; in the air; out of a roll) | J / left mouse | X |
| Heavy attack (hold to charge; in the air; out of a roll) | K / right mouse | Y |
| Echo (repeats what you do next) | E | RB |
| Flask (heals) | Q | LB |
| Stats | I | Press the left stick |
| Pause | Esc | Tap Start |
| Join | Hold Enter | Hold Start |
| Leave (whoever joined last) | Hold Backspace | Hold Back |

Keys and buttons can be changed under Settings and Controls.

- **Helping up:** stand beside a fallen partner to bring them back.
- **Growing:** beaten foes leave memory. Everybody shares one level and chooses their own upgrades.
- **Checkpoints** only remember; a well before each boss heals everybody and fills their flasks (not on Impossible, nor with "No healing before bosses" on the Testing page).

## Running tests & builds from the command line
Close the project in the Editor first.
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Echo.Tests.EditMode -testResults TestResults\editmode.xml
```
Use `PlayMode` and `Echo.Tests.PlayMode` for the PlayMode suite, and `-executeMethod Echo.Editor.BuildScript.BuildWindows` to build `Builds/Windows/Echo.exe`.

## Docs
- [Roadmap](docs/ROADMAP.md)
- [Issue board](docs/issues/README.md)
- [Production board](docs/production/BOARD.md) & [Review queue](docs/production/REVIEW_QUEUE.md), [status log](docs/gameplay/opening/CLAUDE_STATUS.md)
- [Decisions](docs/DECISIONS.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Conventions](docs/CONVENTIONS.md)
- [Typography / OFL font proposal](docs/design/FONT_PROPOSAL.md)
- [8-stage visual & performance audit](docs/playtests/campaign-tour/REPORT.md) (with Wave 5–6 P0/P1 & perf resolution)
- [Performance optimization reports](docs/playtests/perf-pass/PERF_REPORT.md) & [Wave 6 perf pass](docs/playtests/w6-perf/PERF_REPORT.md)
- [Live 2P co-op gameplay captures](docs/playtests/gameplay-live/)
- [Playtest template](docs/playtests/TEMPLATE.md)

## License
MIT — see [LICENSE](LICENSE).
