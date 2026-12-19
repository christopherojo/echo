# Architecture

Kept deliberately small. Update this file when a milestone adds a real system.

## Assemblies
| Assembly | Path | References |
|----------|------|------------|
| `Echo.Runtime` | `Assets/Echo/Scripts/Runtime/` | Unity.InputSystem, Unity.Cinemachine |
| `Echo.Editor` | `Assets/Echo/Scripts/Editor/` | Echo.Runtime (Editor only) |
| `Echo.Tests.EditMode` | `Assets/Echo/Tests/EditMode/` | Echo.Runtime, test framework |
| `Echo.Tests.PlayMode` | `Assets/Echo/Tests/PlayMode/` | Echo.Runtime, test framework |

One runtime assembly until compile times or dependencies justify splitting.

## Folders
```
Assets/Echo/
  Scripts/Runtime/   Core/ Player/ Combat/ CameraRig/
  Scripts/Editor/    scene/asset builders, build script
  Tests/EditMode/    pure logic tests
  Tests/PlayMode/    scene integration tests
  Config/            ScriptableObject tuning assets
  Input/             Input Actions asset
  Prefabs/ Scenes/ Materials/
```

## Players and input (planned for M1)
- A `PlayerInputManager` spawns one player prefab per joined player. Each prefab has its own `PlayerInput`, motor and (later) combat components.
- Solo: Player 1 accepts both keyboard and controller. Co-op: a join press on an unused device creates Player 2 with that device. See D6 in `DECISIONS.md`.
- Control schemes: `Keyboard` (mouse buttons optional) and `Gamepad`.

## Camera (planned for M1)
- One Cinemachine camera at a fixed elevated three-quarter angle following a `CinemachineTargetGroup` that contains every active player.
- Player movement input is converted to world space using the camera's fixed yaw.

## Batch-mode automation
- Tests: `Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode|PlayMode -testResults <file>`
- Build: `Unity.exe -batchmode -quit -projectPath . -executeMethod Echo.Editor.BuildScript.BuildWindows`
- Batch mode cannot run while the project is open in the Editor.
