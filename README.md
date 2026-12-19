# Echo

A stylized 3D action-adventure built around fluid sword combat, timing, movement and local couch co-op. Currently a combat-arena prototype.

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

## Running tests from the command line
Close the project in the Editor first.
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults TestResults\editmode.xml
```

## Docs
- [Roadmap](docs/ROADMAP.md)
- [Decisions](docs/DECISIONS.md)
- [Architecture](docs/ARCHITECTURE.md)
- [Conventions](docs/CONVENTIONS.md)
- [Playtest template](docs/playtests/TEMPLATE.md)

## License
MIT — see [LICENSE](LICENSE).
