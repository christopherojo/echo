# Echo

A stylized 3D action-adventure built around fluid sword combat, timing, movement, wordless echo memories, and local couch co-op.

**Current build status (`gemini/integrated-wave6` @ `8955218`):** Eight playable campaign stages (`Awakening`, `WarFront`/Saltcoast, `SaltPans`, `Highmarch`, `BuriedPass`, `Ashforge`, `Fenlight`, `Greenwood`) plus practice scenes (`TideLock`, `Training`, `Arena`, and the original `Level01` slice), living painted menus with persistent `Continue`/save, 91-clip procedural SFX and original Echo-motif biome/boss music, Dark Souls–inspired Echo Flask healing, partner revive, shared levelling, biome atmosphere VFX, sun shafts, combat impact/guard-break VFX, checkpoint shrine auras, and an editorial auto-suppressing `AbilityGuide` ribbon. All P0 & P1 visual defects are fixed and URP-verified across all 8 campaign stages, and the 5-stage performance pass cut `-1,689,711` shadow-pass triangles and `-393` shadow casters with `112+` GPU-instanced environment materials (`0` duplicate material groups). Verified with **918/918 automated tests green** (**818/818 EditMode** + **100/100 PlayMode**: `94` core regression + `6` Expanded 2P Campaign, Live Capture & Boss Edge-Case tests), **0 C# compiler warnings, 0 shader warnings**, and a clean standalone Windows release build (`Builds/Windows/Echo.exe`). **Built & automated-verified (awaiting owner playtest, human audio listening, and OFL font sign-off).** Lost Valley and Old Capital finale stages are in active development.

## Requirements
- Windows 10/11
- Unity **6000.3.10f1** (Unity 6.3 LTS) via Unity Hub
- Git with **Git LFS**
- Optional: one or two Xbox-style controllers (keyboard alone is fully playable; solo uses keyboard or controller, co-op joins on any second device)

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

The painted title screen offers **Play** (or **Continue** / **New Journey** once a run is saved), **Settings** (display mode, resolution, V-Sync, frame-rate cap, independent SFX & Music volume, Auto-return when down), **Controls**, and **Quit**, plus a compact bottom-right **Testing** menu holding the **Levels** selector (with painted per-stage previews across all 8 campaign stages and practice scenes) and live testing cheats. Pause in game with `Esc` or a tap of `Start`.

| Action | Keyboard / mouse | Xbox controller |
|--------|------------------|-----------------|
| Move | WASD / arrow keys | Left stick / D-pad |
| Jump (hold for higher) | Space | A |
| Dodge roll | Left Shift | Left trigger (LT) |
| Parry | L | B |
| Attack (light combo; air: aerial slash; out of roll: dash slash) | J / left mouse | X |
| Heavy attack (hold to charge; air: plunging smash; out of roll: rolling lunge) | K / right mouse | Y |
| Planted Echo (records & replays your next actions) | E | Right bumper (RB) |
| Echo Flask (heal) | Q | Left bumper (LB) |
| Toggle 2P upgrade side drawer | Tab | D-pad ↓ |
| Pick shared level-up upgrade (1 of 3) | 1 / 2 / 3 | D-pad ← / ↑ / → |
| Pause | Esc | Tap Start (Menu) |
| Join as player 2 | Enter | Hold Start (Menu) |
| Leave (player 2 only) | Backspace | Back (View) |

- **Solo & co-op:** In solo play, keyboard and controller both control player 1. In co-op, the device that presses Join becomes player 2.
- **Partner revive (D63):** Stand beside a fallen partner for 2 seconds to revive them at half health (a hit interrupts the channel; both down returns to the last checkpoint). An optional **Auto-return when down** toggle lives in Settings.
- **Healing & progression:** Beaten enemies drop Memory Orbs (filling one shared level bar with independent 1-of-3 upgrades per player) and Health Orbs; world shrines refill stackable Echo Flasks (`Q` / `LB`).

## Running tests & builds from the command line
Close the project in the Editor first.
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Echo.Tests.EditMode -testResults TestResults\editmode.xml
```
Use `PlayMode` and `Echo.Tests.PlayMode` for the PlayMode suite, and `-executeMethod Echo.Editor.BuildScript.BuildWindows` to build `Builds/Windows/Echo.exe`.

## Docs
- [Roadmap](docs/ROADMAP.md)
- [Issue board](docs/issues/README.md)
- [Production board](docs/production/BOARD.md) & [Review queue](docs/production/REVIEW_QUEUE.md)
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
