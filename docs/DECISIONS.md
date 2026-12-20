# Decision Log

Newest last. Each entry: date, decision, why, and status. Undecided topics live at the bottom so nobody implements them early.

## D1 — Engine: Unity 6.3 LTS (6000.3.10f1)
- **Date:** 2026-12-19
- **Why:** Current LTS; installed via Unity Hub. All collaborators must use this exact version (see `ProjectSettings/ProjectVersion.txt`).

## D2 — Render pipeline: URP
- **Date:** 2026-12-19
- **Why:** The game takes inspiration from stylized top-down action-adventures (Hob was named as a reference for feel, not for content or look). A stylized look is best served by URP: custom/toon shading, renderer features for outlines, good performance on a wide range of PCs. HDRP is unnecessary for a stylized game.
- **Note:** The actual visual direction is still undecided. Use default URP Lit materials on placeholder shapes until it is.

## D3 — Character movement: CharacterController-based kinematic motor
- **Date:** 2026-12-19
- **Why:** Precise, responsive platforming and combat movement (jumps, ledges, dodge rolls, attack lunges) need deterministic, designer-tunable motion. A Rigidbody-driven character fights the physics solver for this. Unity's `CharacterController` gives collision and slope/step handling while we own velocity, gravity and acceleration in code.
- **Implication:** Movement math lives in plain C# (testable in EditMode); a thin MonoBehaviour applies it via `CharacterController.Move`.

## D4 — Camera: shared elevated three-quarter camera with Cinemachine
- **Date:** 2026-12-19
- **Why:** A fixed-angle elevated camera suits top-down action-adventure readability and needs no player camera control. Cinemachine 3 target groups keep both players framed.
- **Implication:** Movement is camera-relative to this fixed angle. Players cannot orbit the camera. A leash or zoom limit keeps co-op players together (dynamic split-screen is undecided).

## D5 — Packages
- **Date:** 2026-12-19
- Unity first-party only: Input System, Cinemachine, Universal RP, ProBuilder (greyboxing arenas and platforming), Test Framework, Visual Studio Editor (IDE integration). Anything else needs approval.

## D6 — Input model
- **Date:** 2026-12-19
- **Devices:** Keyboard and Xbox-style controller are both first-class. **Keyboard alone must be fully playable** — the mouse is never required.
- **Mouse role:** none for aiming or camera. Mouse buttons are optional alternate bindings for attacks only, so a keyboard+mouse player and a keyboard-only player both work, and controller and keyboard have identical capabilities (no cursor-aim advantage).
- **Solo:** Player 1 can use the keyboard and the controller interchangeably for the same character, without menus.
- **Co-op:** A second player joins by pressing a join button on an unused device; that device then belongs to Player 2 and both players are controlled independently. Leaving returns the device to the pool.
- **Rule:** Gameplay code reads input only from its own player's `PlayerInput` / action map, never from global device state.

## D7 — Repository layout
- **Date:** 2026-12-19
- Unity project at the repository root. Git LFS for binary assets. Unity YAML assets saved as text with visible meta files.

## D8 — Placeholder art
- **Date:** 2026-12-19
- Simple primitive shapes only (capsules, cubes, ProBuilder meshes). Attack timing is communicated with code-driven motion and debug visuals until animation is needed.

## D9 — Editor automation
- **Date:** 2026-12-19
- Command-line (batch mode) automation only for now: tests, builds and editor scripts that generate scenes/assets. No third-party editor bridge. Revisit if batch mode becomes a bottleneck.

## D10 — Movement feel baseline (M1)
- **Date:** 2026-12-19
- Acceleration-based running, variable-height jumps (releasing early cuts the jump), faster falls, coyote time and jump buffering. All values live in `Assets/Echo/Config/PlayerMovement.asset`.
- **Why:** Standard responsiveness aids that make precise platforming fair. They reward timing (short vs full hops) without adding new mechanics.

## D11 — Join and leave controls (M1)
- **Date:** 2026-12-19
- **Join:** Start on a controller, or Enter on the keyboard. The joining device's group (one controller, or keyboard+mouse) moves from player 1 to the new player. Refused if player 1 would be left with no device.
- **Leave:** Back/View on player 2's controller, or Backspace on player 2's keyboard. Devices return to player 1. Player 1 cannot leave.
- A controller connected while both players are present waits until the game is back to solo.
- **Co-op separation:** see D13.

## D12 — Input System test fixture
- **Date:** 2026-12-19
- `com.unity.inputsystem` is listed under `testables` so tests can use `InputTestFixture` virtual devices. Not a new dependency. Test runs pass `-assemblyNames` so the Input System's own tests are not run.

## D13 — Co-op separation: Free
- **Date:** 2026-12-20
- **Playtest finding (M1):** the original hard 16 m limit felt restrictive. Each player should be able to move freely.
- **Now:** `SeparationLimit` in `Assets/Echo/Config/Party.asset` selects **Free** (default), **Soft** (moving apart slows from 18 m and stops at 30 m) or **Hard** (wall at 18 m). It can be switched during Play mode to compare.
- The shared camera can pull back far enough to fit the whole 40 m arena.
- In every mode, a coloured "P1/P2" bubble on the screen edge points at any player outside the camera view.
- **Decision (2026-12-20, playtest 2):** **Free**. Players are never blocked; the camera pulls back to frame both, and the edge bubble covers anyone outside the view. Soft and Hard remain as config options for later level testing.
- **Still open:** whether larger levels need dynamic split-screen (still Undecided).

## D14 — Dodge roll baseline (M2)
- **Date:** 2026-12-20
- **Input:** Left Shift on keyboard, B on the controller.
- **Behaviour:** ground-only roll in the stick direction (or facing, if the stick is near neutral). It starts fast and slows to 60% of run speed so it flows back into running. Fixed distance (3.5 m) and duration (0.42 s), no steering, no jumping mid-roll.
- **Buffering:** a press up to 0.15 s before landing or before the current roll ends is remembered, so landing rolls and chained rolls are reliable. A jump pressed near the end of a roll fires when it ends.
- **Not included (Undecided):** invincibility frames, perfect dodge, stamina, cooldowns. With no cooldown, chained rolls average about 8 m/s against 7 m/s running, so rolling everywhere gains little.
- **Placeholder visual:** the body tumbles forward once per roll.
- Tuning in `Assets/Echo/Config/PlayerMovement.asset` under "Dodge roll".

---

## Undecided — do not implement
Progression, stamina, cooldowns, perfect dodges, parries, invincibility frames, weapons beyond the sword, classes, story, visual direction, dynamic split-screen.
