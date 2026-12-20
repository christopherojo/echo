# Coding Conventions

## C#
- Namespaces start with `Echo.` and follow the folder (`Echo.Player`, `Echo.Combat`, `Echo.CameraRig`, `Echo.Core`).
- `PascalCase` for types, methods, properties, public fields and constants. `_camelCase` for private fields. `camelCase` for locals and parameters.
- Inspector-exposed fields on MonoBehaviours are `[SerializeField] private`, not public. Exception: `ScriptableObject` config classes are plain data and use public fields with `[Tooltip]`s.
- One public type per file; file name matches type name.
- Prefer explicit types over `var` when the type is not obvious from the right-hand side.
- No `GameObject.Find`, `FindObjectOfType` or string-based lookups in gameplay code. Wire references in the inspector or pass them in.

## Co-op rules (non-negotiable)
- Gameplay code reads input only from its own player's `PlayerInputSource`. Never `Keyboard.current`, `Gamepad.current`, `Input.GetKey` or other global device state.
- No singletons or static mutable state for anything per-player. Every player's state lives on that player's objects.
- Systems that care about "the player" must handle 1 or 2 players (iterate a player list, do not assume index 0).

## Tuning
- Gameplay numbers (speeds, gravity, timing windows, combo data) live in `ScriptableObject` config assets under `Assets/Echo/Config/`, not in code or scattered inspector fields.
- Timings are in seconds; distances in Unity units (1 unit = 1 metre).

## Testability
- Timing and state logic (movement math, combo windows, input buffers) lives in plain C# classes with no `UnityEngine.Object` dependency where practical, tested in EditMode.
- MonoBehaviours stay thin: read input, call logic, apply results.
- PlayMode tests are for integration (components wired together in a scene). Keep them few and deterministic.

## Simplicity
- No interfaces, events buses, DI frameworks or base classes until there are two concrete uses.
- Undecided features (see `docs/DECISIONS.md`) are not stubbed or scaffolded.

## Unity assets
- Scenes and prefabs that can be generated from editor scripts should be, so changes are reviewable and repeatable.
- Placeholder geometry only until gameplay is validated.

## Git
- Small commits with imperative subject lines ("Add player jump buffering").
- Never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/` or IDE files.
