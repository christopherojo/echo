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
- The shared camera stays between 26 m (closest, e.g. solo) and 58 m (farthest) from the players; both are in `Party.asset` and tunable live.
- **Bug fixed 2026-12-20:** Cinemachine's group-framing dolly moves the camera *toward* the target for positive values (its tooltip says the opposite). Earlier builds therefore zoomed in far too close and could barely pull back. Covered by tests now.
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

## D15 — Light-attack combo baseline (M3)
- **Date:** 2026-12-20
- **Input:** J on keyboard (left mouse button as an optional alternative), X on the controller.
- **Combo:** three swings (Slash 1, Slash 2, Finisher). Each has startup, active and recovery phases, a short forward lunge, and a box hitbox that hits each target once per swing. Attacks start only on the ground and not mid-roll. Movement, jumping and rolling are locked during a swing; a roll or jump pressed near the end fires when it ends.
- **Timing over mashing:** each swing has a chain window near its end. A press inside it, or up to 0.1 s before it (buffered), continues the combo. With **Mash Lockout** on (default), an earlier press drops the combo, so mashing only lands the first swing. A drop also adds a 0.25 s **stumble** to that swing's recovery and shows "too early" (added after playtest 1, which found mashing still got a little through as repeated first swings). After a swing ends there is a 0.2 s grace in which a press still continues the combo.
- **Feel:** 0.06 s hit stop that freezes only the attacker and the target, never the other co-op player. The dummy flashes, wobbles and shows a damage number coloured by combo step.
- **Not included:** cancelling a swing into a roll, aerial attacks, heavy attacks, attacks out of a roll (M4); health, damage effects, enemies (M5).
- Tuning in `Assets/Echo/Config/SwordAttacks.asset` (named LightCombo.asset until M4). Damage values are placeholders until health exists.

## D16 — CharacterController minimum move distance is 0
- **Date:** 2026-12-20
- Unity's default (1 mm) silently drops the small per-frame ground-stick move at high frame rates, so `isGrounded` flickers and blocks attacks and rolls. The player prefab sets it to 0, and a test enforces that.

## D17 — Attack set baseline (M4)
- **Date:** 2026-12-20
- **Heavy attack:** its own button: K on keyboard (right mouse as an alternative), Y on the controller. One slow, wide swing (0.28 s wind-up, 30 damage, 0.12 s hit stop). Starts from the ground, or replaces the next light swing when pressed in a light swing's chain window (same timing rules: an early press drops the combo). Always ends the combo. Tap only: no charging.
- **Aerial attack:** the light button while airborne. One per jump. Sets a small upward hop and lightens gravity until its hitbox ends, so it hangs briefly. Keeps 60% of horizontal speed with no steering mid-swing. Landing after the hitbox cuts the recovery short. Ends the combo.
- **Dash slash (attack out of a dodge):** the light button during a roll, or within 0.15 s after one. A press in the first half of the roll waits; the roll is cut short at its halfway point into a long-lunging slash (1.8 m). It can chain into the second light swing or the heavy, so roll → slash → slash → finisher works. The heavy button does nothing during a roll.
- Each attack kind shows a different damage-number color on the dummy (heavy red, aerial blue, dash green).
- Not included (still undecided): cancelling attacks into rolls, charge attacks, aerial combos, i-frames.
- Tuning in `Assets/Echo/Config/SwordAttacks.asset` (renamed from LightCombo.asset now that it holds every attack).

## D18 — Enemies, health and respawn baseline (M5)
- **Date:** 2026-12-20
- **Lunger (melee):** 40 HP, walks at 3.5 m/s (players run at 7). Within 2.2 m it winds up for 0.6 s, glowing and pulsing faster. It stops turning for the last 0.25 s, so a late sidestep or roll makes it miss. Then a 1.4 m lunge for 15 damage, and 0.8 s standing still: the opening to punish.
- **Spitter (ranged):** 30 HP. Keeps 6–11 m away (backs off, walks closer). Aims for 0.7 s with a visible aim line (locks 0.2 s before firing), then fires a slow 9 m/s projectile for 10 damage. At most one shot per 2 s. The two complement each other: Lungers punish standing in front of them, the Spitter punishes standing still while you fight.
- **Hitting enemies:** every sword hit staggers an enemy for 0.4 s and cancels any wind-up or aim, with knockback (double for heavy). The light combo (42) kills a Lunger. Mini-boss armour can change this in M6.
- **Players:** 100 HP. An enemy hit takes control away for 0.3 s with knockback and interrupts attacks and rolls. No invincibility after a hit, since i-frames are undecided, so being hit by several enemies in a row is possible. Playtest will tell if that needs a decision.
- **Death and respawn:** a dead player lies flat for 4 s, then respawns at full health next to a living partner, or at the spawn point if nobody is alive. Enemies stay as they are. Enemies only target living players.
- **Arena:** two Lungers and one Spitter start north of the spawn point, outside their 9 m notice range, so the training dummies stay calm. Each enemy respawns 6 s after dying.
- Enemy pacing (wind-ups, recoveries, the Spitter's shot spacing) is enemy behaviour, not a player cooldown.
- Tuning: `Assets/Echo/Config/PlayerVitals.asset`, `Lunger.asset`, `Spitter.asset`. HUD health bars sit in the top corners in each player's colour.

## D19 — Wave arena and the Bulwark mini-boss (M6)
- **Date:** 2026-12-20
- **Encounter:** step into the blue circle north of the spawn point. Four waves: 2 Lungers; 2 Lungers + 1 Spitter; 3 Lungers + 2 Spitters; then the Bulwark. 2 s before the first wave, 3 s between waves. Wave enemies hunt you from anywhere. If every player is down at once, the arena fails, clears and resets; otherwise downed players respawn as usual (D18). Cleared or failed, the circle comes back after 4 s.
- **Replaces** M5's always-respawning enemies. The training dummies stay south of the spawn point for practice.
- **The Bulwark (original):** 320 HP, armoured. Hits don't interrupt it; they wear down a **guard** of 70 (heavy attacks count double), which refills after 2 s without being hit. When the guard breaks it is staggered for 2 s.
  - *Sweep* when you're within 3.5 m: 0.9 s wind-up, wide arc, 20 damage.
  - *Slam:* 0.5 s crouch, then leaps up to 10 m to where you stood, with a red circle marking the landing. 25 damage in a 3.2 m radius.
  - *Charge* at far targets: 0.8 s wind-up with a red strip showing its path (stops aiming 0.3 s before), 14 m at 14 m/s, 20 damage. **Charging into a wall or obstacle stuns it for 2.5 s**: bait it into walls.
  - Between attacks it walks toward you for 0.6 s. Slam and charge alternate at range.
  - **Phase two** at half health: wind-ups 25% faster, and it summons two Lungers once.
- HUD: wave status at the top, banners between waves and at the end, boss health and guard bars at the bottom.
- Tuning: `Assets/Echo/Config/Waves.asset`, `Bulwark.asset`.

---

## D20 — First level slice (M7)
- **Level 01** (`Assets/Echo/Scenes/Level01.unity`, generated by `LevelSceneBuilder`) runs north. It has a jump section over a pit (2.5 m gaps), ledges (1.2 m steps) up to a plateau ambush (2 Lungers), a ramp down to a narrow bridge covered by a Spitter on an island, a two-wave gauntlet, and a walled boss room with pillars for the Bulwark's charge.
- The level is the first build scene, so the Windows build starts there. The arena stays available as the second scene (open it in the Editor).
- **Encounters** reuse `WaveArena`. Each fight is a one-time encounter (`WaveConfig.RestartAfterClear` off): it starts when a living player walks into its invisible trigger, ends in the new `Completed` phase, and never starts again. A party wipe resets it, so walking back in restarts it.
- **Gates:** an encounter can show blockers while running. The boss room's red gate closes behind the party and opens when the Bulwark falls.
- **Checkpoints:** three, one before each later fight. When any living player reaches one, it becomes the party's spawn point (via `PlayerJoinManager.SetCheckpoint`). Checkpoints only move forward. Respawn still prefers a living partner (D18).
- **Pits:** falling below `FallKillHeight` (-10 m) returns the player to the last checkpoint (never to a partner) with 20 damage (`PlayerVitalsConfig.FallDamage`); that can kill. Enemies that fall die.
- Per-encounter wave configs are in `Assets/Echo/Config/Level01/`; checkpoint radius is in `Level.asset`. EditMode tests check the gaps and ledges against the movement config.
- Greybox only: no art, no level select, no progression, no saving.

## D21 — Menus and settings (M8)
- **Title screen** (`MainMenu.unity`, the first build scene): Play Level 01, Combat Arena, Settings, Controls, Quit.
- **Pause menu** in the level and the arena: Resume, Restart, Settings, Controls, Quit to title.
  - Pausing is game-wide (`GamePause`: time scale 0, gameplay input ignored, no joining or leaving while paused), not per player.
  - It opens from a joined player's own Pause action (per-player input, as the co-op rules require).
- **Pause and join bindings:**
  - Keyboard: Esc pauses; Enter still joins.
  - Controller: **tap Start** pauses, **hold Start (0.8 s)** joins player 2. This replaces "press Start to join". In solo the controller belongs to player 1, so one press would otherwise both pause and join.
- **Menu navigation** uses the Input System's default UI actions, so any device can navigate menus: stick or D-pad and A, arrow keys and Enter, or the mouse.
  - B or Esc goes back one screen.
  - Pointing at an item selects it, so mouse and controller share one highlight.
- **Settings:** display mode (fullscreen window / windowed), resolution, V-Sync, frame-rate cap (unlimited, 30, 60, 120, 144, 240), and master volume (0–100 % in steps of 10).
  - Changes apply immediately and are saved to PlayerPrefs (`Echo.Settings`).
  - Saved settings are applied at startup in every scene. Resolution and display mode only apply in the built game.
  - Volume uses the global listener volume; the game has no sounds yet.
- **Controls** is a read-only reference page. Key rebinding is not part of M8.
- The menus are built in code with the placeholder look (`Scripts/Runtime/Menus/`). The scene builder only places a `TitleMenu` or `PauseMenu`.

## D22 — Training ground (M9)
- **Training ground** (`Training.unity`, from `TrainingSceneBuilder`): a walled 36 m floor with three training dummies, two pillars for baiting the Bulwark's charge, and the pause menu. It opens from **Training Ground** on the title screen.
- **Placing enemies** (`TrainingSpawner`, panel at top right):
  - Pick Lunger, Spitter or Bulwark, then left-click flat ground to place one. You can place as many as you like.
  - A blue disc previews the spot. Right-click, or picking the same enemy again, stops placing.
  - **Clear enemies** removes them all. Placed enemies hunt the nearest player, and the Bulwark's phase-two Lungers are placed too.
- **Mouse use:** this is a mouse-only test tool, so it reads the mouse directly. It is not gameplay code, so the co-op input rule doesn't apply.
  - Its buttons are never selected, so a controller's A or Jump can't press them.
- **Clicks vs. the sword:** a mouse click doesn't count as an attack when the pointer is over UI or while placing enemies (`PointerGameplayBlock`). This applies everywhere, including the menus.
- Placeholder look; no saved layouts, no enemy toggles (passive enemies, invincible dummies and so on). Those can come later if testing needs them.

## D23 — Defense: when hits stagger, and parry (M10)
Settles two Undecided items: invincibility (only after a stagger, never on the roll) and parries (yes). Perfect dodges stay undecided. Supersedes the hit-stun rule in D18.

**When hits stagger**
- An enemy hit only staggers the player if they were **committed**: mid-attack (including its recovery) or recovering from a parry. A stagger is 0.3 s of no control with knockback, and it interrupts the attack.
- Any other hit just hurts: no stagger and no knockback. Rolls carry on, so you can always get away. This punishes greed, not just being hit, and avoids stunlocks without making the roll invincible.
- After a stagger, further enemy hits miss for **0.8 s from the hit** (the player flickers), so you get about half a second to roll out. **Attacking ends it immediately**, so it can't be used to trade hits.
- Falling into a pit ignores all of this.
- Tuning is in `PlayerVitals.asset`: `HitStunDuration`, `StaggerProtection`.

**The roll never gives invincibility.**

**Parry** (L on keyboard, B on controller)
- Only from neutral on the ground: not mid-attack, mid-roll or mid-air. The player stands still while parrying.
- **0.15 s window** (the player tints cyan). A parryable hit landing in it does no damage, gives a short hit stop to both sides, and shows "Parry!".
- After a success, 0.1 s before you can act, so you can counter. After a **whiff**, 0.4 s where you can't act and a hit staggers you. That cost, plus no restarting while busy, is what stops parry spam.
- **What it does to enemies:**
  - The Lunger is staggered for 1 s (`ParriedStaggerDuration`).
  - Spitter shots are blocked, not sent back.
  - The Bulwark's sweep costs it 35 poise (half its guard), which can break it. Its slam and charge can't be parried, so you have to roll.
- Tuning is in `PlayerVitals.asset` (Parry section), the enemy configs (`ParriedStaggerDuration`, `ParriedHitStop`) and `Bulwark.asset` (`ParryPoiseDamage`).

**Controls**
- Controller roll moves to the left trigger (LT); B is now parry.
- Keyboard: Left Shift rolls, L parries.

## D24 — Attack polish: plunging smash and rolling lunge (M11)
- **Aerial heavy (plunging smash):** press Heavy in the air, once per jump.
  - The player hangs for 0.14 s while raising the sword overhead, then dives at 20 m/s, keeping 30 % of their horizontal speed.
  - The hit lands **on landing**: a wide area in front, 30 damage. Then 0.42 s of recovery.
  - It can follow an aerial slash in the same jump. A dive that doesn't land within 1.5 s (e.g. over a pit) ends without a hit.
- **Dash heavy (rolling lunge):** press Heavy during a roll (it fires at the roll's cancel point, like the dash slash) or just after one.
  - A long, narrow lunge: 3.2 m and 26 damage, then 0.5 s of recovery.
  - The first press during a roll decides between dash slash and lunge.
- Both are finishers (no chaining). Like the heavy, they push harder and break the Bulwark's guard twice as fast (`HitInfo.IsHeavy`).
- **Smoother placeholder motion:**
  - The sword swings use eased wind-ups, fast-then-settling strikes and eased returns.
  - Swings now have a vertical angle too: the aerial slash arcs diagonally and the smash comes from overhead.
  - The body leans into the strike (`BodyLean` per attack).
  - A roll cut short into an attack finishes its tumble quickly instead of snapping upright, which was the main jerkiness in the dash slash.
- **Enemy attack zones:**
  - The Lunger's strike and the Bulwark's sweep and charge show a see-through light pink box exactly where they hit.
  - The box is faint during the wind-up and stronger while the hit is live.
  - The boxes are built from the same config values as the hit checks.
  - The Bulwark's slam keeps its red landing circle.
  - This is a readability aid during placeholder art. Hide it later by clearing `_attackZoneMaterial` on a prefab.
- Tuning is in `SwordAttacks.asset`: `AerialHeavy`, `PlungeSpeed`, `PlungeMomentumKeep`, `PlungeMaxTime`, `DashHeavy`, and the new pitch and lean fields on every attack.

## D25 — Story: Afterimage (2026-12-20, working draft)
**Theme:** holding on versus letting go. An afterimage is what lingers after the real thing is gone.

**The world**
- Long ago, founders grew a living machine into the land to remember a dying world and restore it.
- This **network** spread until nature and tech were one system, recording everything.
- Grown too large, it began leaking the past into the present: the **first echoing**, now a legend.
- A founder bonded their mind to it through the first **crown** and kept it in the present. That founder became the first ruler, and the crown has passed down since.
- Six royal **guards** are bonded to the crown to protect the ruler.

**Before the assassination**
- The king's bond was failing, and echoes began reappearing at the edges of the realm.
- To keep the rest stable, the king let one region go. The past swallowed it: the **first tangled zone**.
- The player (a guard) lost someone there and confronted the king publicly. Another guard also lost someone there.
- The guards split over the sacrifice and over succession.

**The assassination**
- That other guard kills the king and frames the player: a public motive, on watch that night, the player's blade.
- The crown shatters before any successor is bonded.
- The player flees, hunted. As far as anyone knows, a guard killed the king, so the guards stop trusting each other.

**The player's death**
- The player goes into the first tangled zone. The assassin is there too, for their own reasons tied to the person they lost.
- The assassin fears the player will piece together why they killed the king, and kills the player there.
- In the most tangled place in the world, the network keeps all of the player: a **whole echo**.
- The moment of death is fragmented, so the player doesn't remember who the killer was.

**The war, then peace**
- Shortly after the king falls, the realm breaks into kingdoms, each ruled by a guard, and a short war follows over borders and shards.
- It's peaceful now, with settled borders, but the network replays that war endlessly. The war's echoes are the main enemies.

**Shards**
- The guard-lords hold the few shards the living could reach. Nobody combines them, because whoever completes the crown rules all.
- The rest lie in tangled zones, where the past overwrites the living. Only an echo can survive there.

**The assassin**
- One of the guard-lords, unsuspected.
- Wants the whole crown to rewrite the past and bring back the person they lost.
- Stuck for years, until the player wakes.

**The player**
- Wakes years later as a whole echo, still blamed for the murder.
- Can reach the shards nobody else can.
- Motivation: clear their name, learn the truth, and find what remains of the person they lost.

**Player 2 (co-op)**
- Another echo of the same guard. The player's death in the tangled zone was fragmented, and the network kept them more than once.
- Solo play has one echo; a second player is the other.

**Echoes**
- *Hollow echoes* replay how someone moved and fought. Most enemies are these, which is why their attack patterns are readable.
- *Whole echoes* keep a bonded person's mind and will.

**Bosses**
- Guards (each a boss, ally, rival or the assassin), the founders' machine animals in the tangled zones, war echoes, war machines.

**Ending**
- With the whole crown, the player chooses:
  - **Hold on:** bond with the crown and keep the world in the present forever.
  - **Let go:** shut the network down. The echoes are laid to rest, the player included, and nature grows back from what survived.

**Planned ability**
- Echo powers that copy the player's own attacks, never a teleport back.
  - The **planted echo** is the main ability: leave an echo that repeats your next combo.
  - The **parry echo** is an extension: a successful parry leaves an echo that counterattacks.
  - Trigger, limits and unlock timing are undecided.

**Still open**
- Which guard is the assassin.
- Who the player and the assassin each lost.
- How the story is told (wordless vs dialogue).
- Names, script and level-by-level beats.

## D26 — Every move has a reason (2026-12-20)
- Each player move should have enemies or situations where it is the best answer: light, full light combo, heavy, parry, plunging smash, rolling lunge, and later the echo abilities.
- "Best answer", not "only answer": other moves should still work, just worse, so co-op partners with different habits can both contribute.
- New enemies are designed around which move they reward.
- **World and history (spine, 2026-12-20):**
  1. Long ago the land was dying. Founders grew a living machine into an old tree to remember a forest and regrow it exactly.
  2. That network spread through soil, rivers and cities until nature and tech were one system, recording everything.
  3. Grown too large, it began leaking the past into the present: the **first echoing**, now a legend.
  4. A founder bonded their mind to it through the first **crown** and told it what is *now*. The echoes stopped, and that founder became the first ruler. Rulership is a job: keep the world in the present.
  5. Six **guards** were bonded to the crown to protect the ruler.
  6. The beloved king is assassinated with no bonded successor. The network can't tell past from present and plays its memories back into the world as echoes. Over the years this ruins the world (the post-apocalyptic setting).
- **Echoes:**
  - *Hollow echoes* are replays of how someone moved and fought, looping their last orders. Most enemies are these, which is why their attack patterns are readable.
  - *Whole echoes* keep a bonded person's mind and will.
- **The player:**
  - One of the six guards, killed the night of the assassination. They wake years later as a whole echo, blamed for the murder.
  - The assassin framed them with a hollow echo made from the network's recordings of them.
  - The player's echo powers (planted and parry echo) are small hollow echoes of themselves.
- **Story structure:**
  - Each guard leads a region and fights in a style that calls for one of the player's moves (D26). The guards differ: some hunt the player, one knows the truth, one is only an echo, one is the assassin.
  - Echo scenes from the past reveal what happened (supports wordless storytelling).
  - The ending: someone becomes the new anchor, or the network is ended.
- Still open: the assassin's identity and motive, how the story is told (wordless vs dialogue), names, script and level-by-level beats.

## Undecided — do not implement
Progression, stamina, cooldowns, perfect dodges, weapons beyond the sword, classes, story beyond the D25 premise (delivery, characters, script), visual direction, dynamic split-screen.
