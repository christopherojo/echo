# Echo — agent instructions

Original stylized 3D action-adventure in Unity 6000.3.10f1 (URP). Local couch co-op (1–2 players) is a foundational requirement. Read `docs/DECISIONS.md` before designing anything.

## Rules
- Follow `docs/CONVENTIONS.md`, especially the co-op rules: per-player input only, no per-player singletons.
- Do not implement anything listed under "Undecided" in `docs/DECISIONS.md`.
- Do not add packages, assets or third-party code without the user's approval. Record approved ones in `docs/DECISIONS.md`.
- Original content only. Other games are references for feel, never for characters, art, levels or names.
- Gameplay numbers go in ScriptableObject configs under `Assets/Echo/Config/`.
- Put timing/state logic in plain C# with EditMode tests.
- Gameplay milestones are not complete until the user playtests them (`docs/playtests/`).
- Small, playable increments. No abstractions without two concrete uses.

## Commands (project must be closed in the Editor)
```
UNITY="C:/Program Files/Unity/Hub/Editor/6000.3.10f1/Editor/Unity.exe"
"$UNITY" -batchmode -projectPath . -runTests -testPlatform EditMode -assemblyNames Echo.Tests.EditMode -testResults TestResults/editmode.xml -logFile Logs/editmode.log
"$UNITY" -batchmode -projectPath . -runTests -testPlatform PlayMode -assemblyNames Echo.Tests.PlayMode -testResults TestResults/playmode.xml -logFile Logs/playmode.log
"$UNITY" -batchmode -quit -projectPath . -executeMethod Echo.Editor.BuildScript.BuildWindows -logFile Logs/build.log
```
`-runTests` quits on its own; do not pass `-quit` with it. Always pass `-assemblyNames` (the Input System is a testable package and its own tests are flaky).
Regenerate the arena scene and shared prefabs with `-executeMethod Echo.Editor.ArenaSceneBuilder.Build`, Awakening (the campaign entry) with `-executeMethod Echo.Editor.AwakeningSceneBuilder.Build`, Level 01 (no longer in the build; a test setup only) with `-executeMethod Echo.Editor.LevelSceneBuilder.Build`, the title screen with `-executeMethod Echo.Editor.MenuSceneBuilder.Build`, and the training ground with `-executeMethod Echo.Editor.TrainingSceneBuilder.Build`, after changing a builder (run both if you change shared prefabs). They keep existing config assets.
