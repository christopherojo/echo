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

---

## Undecided — do not implement
Progression, stamina, cooldowns, perfect dodges, parries, invincibility frames, weapons beyond the sword, classes, story, visual direction, dynamic split-screen.
