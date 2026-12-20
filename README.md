# Echo

A stylized 3D action-adventure built around fluid sword combat, timing, movement and local couch co-op. Currently a greybox prototype: one level slice plus a combat arena.

## Requirements
- Windows 10/11
- Unity **6000.3.10f1** (Unity 6.3 LTS) via Unity Hub
- Git with **Git LFS**
- Optional: an Xbox-style controller (keyboard alone is fully playable)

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
Open `Assets/Echo/Scenes/MainMenu.unity` and press Play (or open `Level01.unity` / `Arena.unity` directly), or run `Builds/Windows/Echo.exe` after a build. The title screen leads to the level, the combat arena, the training ground (dummies plus click-to-place enemies), settings (display, V-Sync, frame-rate cap, volume) and a controls page. Pause in game with Esc or a tap of Start.

| Action | Keyboard | Xbox controller |
|--------|----------|-----------------|
| Move | WASD / arrow keys | Left stick / D-pad |
| Jump (hold for higher) | Space | A |
| Dodge roll | Left Shift | Left trigger (LT) |
| Parry | L | B |
| Attack (light combo) | J (or left mouse) | X |
| Heavy attack (in the air: plunging smash; after a roll: rolling lunge) | K (or right mouse) | Y |
| Pause | Esc | Tap Start (Menu) |
| Join as player 2 | Enter | Hold Start (Menu) |
| Leave (player 2 only) | Backspace | Back (View) |

Solo: keyboard and controller both control player 1. Co-op: the device that pressed Join becomes player 2's.

Training dummies stand just south of the spawn point. Step into the blue circle to the north to start the arena: three waves of Lungers (melee) and Spitters (ranged), then the Bulwark mini-boss. A dead player respawns after 4 seconds next to a living partner. If everyone is down at once, the arena resets.

**Level 01** heads north: jump the pit, climb the ledges, and fight through an ambush, a bridge sniper and a gauntlet to the Bulwark's room. Grey discs are checkpoints; they turn blue once reached. Falling into a pit costs 20 health and puts you back at the last checkpoint.

## Running tests from the command line
Close the project in the Editor first.
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Echo.Tests.EditMode -testResults TestResults\editmode.xml
```
Use `PlayMode` and `Echo.Tests.PlayMode` for the PlayMode suite.

## Docs
- [Roadmap](docs/ROADMAP.md)
- [Decisions](docs/DECISIONS.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Conventions](docs/CONVENTIONS.md)
- [Playtest template](docs/playtests/TEMPLATE.md)

## License
MIT — see [LICENSE](LICENSE).
