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
- The shared camera stays between 16 m (closest, e.g. solo) and 58 m (farthest) from the players; both are in `Party.asset` and tunable live. (Closest was 26 m for the capsule placeholder; brought in to 16 m once the detailed character arrived, after playtest feedback that solo was too far out.)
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
- **Readable swings (revised with the character model, M12):** each light swing lasts 0.7 s (0.2 s wind-up, 0.1 s cut, 0.4 s follow-through) and the next one chains from 0.42 s; the finisher lasts 1.0 s and the heavy 1.2 s (0.45 s wind-up). Slower than the first prototype on purpose, after playtest feedback that the swings looked rushed and spammable: you see every swing coming, and the combo flows right to left, left to right, then an overhead chop, each follow-through ending where the next wind-up starts. The animations are authored at these timings (`Art/Blender/sword_swings.py`), so retuning the config speeds or slows the clips to match.
- **Feel:** 0.06 s hit stop that freezes only the attacker and the target, never the other co-op player. The dummy flashes, wobbles and shows a damage number coloured by combo step.
- **Not included:** cancelling a swing into a roll, aerial attacks, heavy attacks, attacks out of a roll (M4); health, damage effects, enemies (M5).
- Tuning in `Assets/Echo/Config/SwordAttacks.asset` (named LightCombo.asset until M4). Damage values are placeholders until health exists.

## D16 — CharacterController minimum move distance is 0
- **Date:** 2026-12-20
- Unity's default (1 mm) silently drops the small per-frame ground-stick move at high frame rates, so `isGrounded` flickers and blocks attacks and rolls. The player prefab sets it to 0, and a test enforces that.

## D17 — Attack set baseline (M4)
- **Date:** 2026-12-20
- **Heavy attack:** its own button: K on keyboard (right mouse as an alternative), Y on the controller. One slow, wide swing (0.28 s wind-up, 30 damage, 0.12 s hit stop). Starts from the ground, or replaces the next light swing when pressed in a light swing's chain window (same timing rules: an early press drops the combo). Always ends the combo. Tap only: no charging. *(Superseded 2026-12-20 by the charged heavy in D29.)*
- **Aerial attack:** the light button while airborne. One per jump. Sets a small upward hop and lightens gravity until its hitbox ends, so it hangs briefly. Keeps 60% of horizontal speed with no steering mid-swing. Landing after the hitbox cuts the recovery short. Ends the combo.
- **Dash slash (attack out of a dodge):** the light button during a roll, or within 0.15 s after one. A press in the first half of the roll waits; the roll is cut short at its halfway point into a long-lunging slash (1.8 m). It can chain into the second light swing or the heavy, so roll → slash → slash → finisher works. The heavy button does nothing during a roll.
- Each attack kind shows a different damage-number color on the dummy (heavy red, aerial blue, dash green).
- Not included (still undecided): cancelling attacks into rolls, aerial combos, i-frames. (Charge attacks: decided in D29.)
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
  - The player hangs for 0.32 s, raising the sword and swinging it down in front, then dives after it sword-first at 20 m/s, keeping 30 % of their horizontal speed. (The hang was 0.14 s; lengthened after playtest feedback that he dropped with the sword instead of swinging first and following it.)
  - The hit lands **on landing**: a wide area in front, 30 damage. Then 0.42 s of recovery.
  - It can follow an aerial slash in the same jump. A dive that doesn't land within 1.5 s (e.g. over a pit) ends without a hit.
- **Dash heavy (rolling lunge):** press Heavy during a roll (it fires at the roll's cancel point, like the dash slash) or just after one.
  - A long, narrow lunge: 3.2 m and 26 damage, then 0.5 s of recovery.
  - *(Both recoveries replaced by D68: 0.7 s after the smash, 0.62 s after the lunge.)*
  - The first press during a roll decides between dash slash and lunge.
- Both are finishers (no chaining). Like the heavy, they push harder and break the Bulwark's guard twice as fast (`HitInfo.IsHeavy`).
- **Smoother placeholder motion:**
  - The sword swings use eased wind-ups, fast-then-settling strikes and eased returns.
  - Swings now have a vertical angle too: the aerial slash arcs diagonally and the smash comes from overhead.
  - The body leans into the strike (`BodyLean` per attack).
  - A roll cut short into an attack finishes its tumble quickly instead of snapping upright, which was the main jerkiness in the dash slash.
- **Enemy attack zones:** *(replaced by D49 and D68: there are none any more)*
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
- Motivation: clear their name, learn the truth, and find what remains of the person they lost. *(Replaced by D68: they follow the shards, and nobody chases an assassin through the stages.)*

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
  - Charges are on trial (D35); unlock timing is undecided. The planted echo now records 2 seconds of anything you do (D34).

**The map (agreed 2026-12-21)**
- Five guard kingdoms (six guards, minus the player, who died) in a broken ring around the **old capital**, where the king died and the crown shattered.
- **Tangled zones** lie between and inside the kingdoms, each holding shards only an echo can reach. **War fronts** along the borders replay the war; their soldier echoes are most of the enemies.
- **Progression:**
  1. **The first tangled zone (opening):** you wake where you died. You died fighting the assassin, and the echoes of that fight replay around you: they are the combat tutorial (you watch and copy your own past moves), while the assassin's figure stays too broken to recognise. Ends with the first machine animal boss and the first shard.
  2. **Into the living world:** cross a war front into the nearest kingdom; the living blame you; the first guard-lord doesn't trust you.
  3. **The middle:** kingdoms in any order, each with a living region, its guard-lord, a war front and a tangled zone with a shard. Echo powers open new routes. Each tangled zone restores more of your death.
  4. **The assassin's kingdom**, last before the capital.
  5. **The old capital:** the most tangled place; the crown and the ending choice.
- **Early enemy families:** hollow echoes of the sacrificed region's people, and **network growth** (small grown root-and-machine creatures, cousins of the machine animals).
- **Telegraph idea:** a hollow echo shows its next move as a faint afterimage before its body does it; network creatures coil, rattle and charge up instead. Read from shape, never only from colour (D30). *(The afterimage is replaced by D68: no pale picture of an attack before it comes.)*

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

## D27 — Player look: masked outcast echo guard, modelled in Blender (2026-12-20, revised)
- **Style:** a masked outcast with echo-time tech. A teen build, lean and average height (about 1.7 m). Cel-shaded with ink outlines.
- **Outfit:**
  - A tattered off-white hood and capelet, with a long ragged back cloak. The hood drapes soft and rounded, never tall or pointed.
  - A plain white mask: the guard's ceremonial mask, with the crest scratched off, cracked, and echo light glowing in the eye holes.
  - A plain white sleeveless undershirt.
  - The red guard sash tied at the waist.
  - Very baggy dark trousers gathered above the shins.
  - Bandaged forearms, upper arm, hands, shins and feet, in a rogue style, with sandal soles and loose bandage tails.
- **Weapon:** a royal guard's white greatsword, broken in three and pieced back together. It is asymmetric: single-edged, with a clipped tip, a hooked spur on the back and a one-winged guard. Riveted brackets and a bandage binding hold the breaks; echo light glows in the cracks and fills a lost chunk near the tip as a translucent echo of the original blade. The surviving base keeps a crystal core with circuit lines and set gems.
- **Echo:** glow in the echo colour (gold for player 1; player 2 gets another colour). Fading legs and afterimage trails are a runtime effect in Unity, not part of the model. Cloth (hood, cloak, sash tails, bandage tails) can later use Unity's built-in Cloth component.
- **Known issue (playtest feedback, 2026-12-20):** the echo fragments by the cloak hem are modelled cubes bound to the pelvis, so they move rigidly with the body, which doesn't read as shedding echo. Replace them with a runtime effect in Unity (particles that spawn at the hem and drift up and fade in the player's echo colour, left behind in world space as the player moves), alongside the afterimages, and remove the cubes from the model.
- **Originality:** the references are for mood and outfit language only. The guard has their own design, not a recreation of any character.
- **Tools (user-approved 2026-12-20):**
  - Blender 4.2 LTS (already installed) for modelling, rigging and animation.
  - The model is built by scripts in `Art/Blender/`: `reshape_base_body.py` (the D28 base body slimmed to a 1.66 m teen build), `echo_art.py` (materials, mesh helpers, the greatsword) and `build_echo_guard.py` (clothes cut from the body's own surface so they keep its weights, hood, mask and cloak bound to the rig, the sword on the right hand, preview renders). It will be exported as FBX and imported with Unity's built-in importer. No new Unity packages.
  - Rendering is our own URP toon shader with outlines.
  - Previews are rendered from Blender for review.

## D28 — Third-party art: Quaternius base characters and animations (approved 2026-12-20)
- **Universal Base Characters [Standard]** and **Universal Animation Library [Standard]** by Quaternius, both **CC0 1.0** (public domain).
  - Downloaded from quaternius.itch.io on 2026-12-20, free tier.
  - Kept in `Art/ThirdParty/Quaternius/` with their licence files: `Superhero_Male_FullBody.fbx`, `Superhero_Female_FullBody.fbx`, `UAL1_Standard.fbx` (45 animations, humanoid rig, no root motion).
- **Use:** the base body and rig for the player (D27). Our own clothing, mask and sword are built on top in Blender, and every clip the player uses (our swings and the library's moves) is baked onto the model's own skeleton in Blender and imported as a **Generic** rig, so Unity plays the bones exactly as authored. Humanoid retargeting was tried first, but it clamps the wrist and turned the sword round mid-swing.
- The free tier only has Superhero proportions. The Teen body is in the paid Source tier ($19.99), which the user may buy later; until then the free body is slimmed in Blender (user approved the reshape, 2026-12-20).
- The library's actions also key a half turn on the armature object; the build keeps only bone channels.

## D29 — Charged heavy and a reference for every attack (2026-12-20)
- **Why:** playtest feedback: the swings looked rushed, the light combo and heavy looked alike, and none of it felt like the reference video ("10 Games With the BEST Sword Combat", MojoPlays) or Hob.
- **Charged heavy (user's call):** hold the heavy button to charge. The guard coils with the sword raised over his shoulder and can turn to aim, but not move. Releasing swings. A tap (under 0.5 s) is a weak swing (half damage); 0.5 s reaches level 1 (full damage) and 1.1 s level 2 (1.7× damage). The echo light flashes at each level. At 1.6 s it releases on its own. Getting hit while charging staggers you and loses the charge (charging counts as committed, D23). The heavy out of a roll and the plunging smash still fire on press. Numbers are in `SwordAttacks.asset`.
- **Every attack has a named reference.** We take the shape, timing beats and weight from these, never their animation, characters or look (originality, D26/D27). Swings are keyed in `Art/Blender/sword_swings.py` with the reference noted beside each one.

| Attack | Reference | What we take |
|---|---|---|
| Light 1 | Hob's opening light swing; the first light attack of an Elden Ring greatsword | A diagonal forehand from high over the right shoulder to low left. The body turns into it and the wind-up is clearly visible. |
| Light 2 | 2B's large-sword light chain in NieR: Automata | The follow-through of one swing is the wind-up of the next: a rising backhand back across the body from where light 1 ended. |
| Light 3 (finisher) | Geralt's spinning fast-attack sweeps in The Witcher 3 | A full turn of the body into a wide, flat sweep (matches its wide hitbox), ending square to the target. |
| Heavy (charged) | The Great Sword Charged Slash in Monster Hunter (Wilds); the charged heavy of Elden Ring greatswords | Hold with the sword over the shoulder, visible charge levels, then release into an overhead slam that bites the ground and holds on impact. Weak if released early; being hit while charging cancels it. |
| Dash slash (light out of a roll) | The Flying Swallow in Ninja Gaiden | One motion: a low burst forward with a flat cut that passes through the target. |
| Rolling lunge (heavy out of a roll) | Thrusts in Kingdom Come: Deliverance 2 | A straight two-handed thrust with the whole body behind it, back leg driving. |
| Aerial | Dante's Aerial Rave in Devil May Cry | Legs tucked, the sword drawn back flat, then one flat horizontal cut across the front with the hips turning into it. 0.15 s wind-up (was 0.07 s, too quick to read; the earlier downward diagonal didn't fit the jump). |
| Plunging smash (aerial heavy) | The jumping heavy attack with a greatsword in Elden Ring; Kratos' plunging attacks in God of War | Hanging at the peak, the sword swings down in front first, then he dives after it sword-first and the landing drives it into the ground with a held impact. |
| Parry | The deflect in Sekiro; the perfect parry in Ghost of Tsushima | Tight and crisp, with a spark and a short freeze on success. (No sword animation yet.) |

- **Swing trails:** each cut leaves a short ribbon from a third of the way up the blade to its tip, in the player's echo colour and fading over 0.16 s. It starts just before the hitbox goes live and ends just after, so it shows the cut, not the wind-up; the plunge trails from its swing through the dive. Reference: the weapon trails in Hades and Hob.

## D30 — Production order: enemies, then levels, then story scenes (2026-12-21)
- **User's call:** gameplay comes first. Build up the enemies, then the stages and levels, and do the story scenes last.
- **Enemies need readable wind-ups:** in the real game an enemy can't show it is about to attack only by changing colour. Each enemy needs a body you can read: a pose, a coil or a raised weapon that tells you what is coming and when. This comes first (M13) so every new enemy is built that way.
- **Deferred:** a Settings option for each player to choose their cloak colour and echo colour. *(Replaced by D68: the cloak's colour can be chosen now.)*

## D31 — Enemy names are placeholders (2026-12-21)
- Every enemy name so far is a **working name** only, not final: Lunger, Spitter, Bulwark, Shieldbearer, Duelist, Mender, Flickers, Warden, Phalanx, Burrower. The same goes for zone and boss names.
- Final names come with each enemy's look and story role, picked with the user. Until then, code and docs keep the working names.

## D32 — Enemy bodies, tells and hit reactions, first pass (2026-12-21, awaiting the user's review)
- **Asked for by the user:** upgraded initial enemies, with researched designs, staggers and attack animations. Sheets
  and research notes: `docs/design/enemies/`. Look and palette are a **first pass** until the user reviews them; the
  colours stay provisional until the tangled zone palette is picked.
- **Families:** the Lunger and the Bulwark are hollow echoes (human, built on the approved Quaternius base body and rig,
  D28): a gaunt, hooded, masked skirmisher with a long blade, and a captain's echo in plate with a two-handed maul,
  shown 1.65 times the player's size. The Spitter is a network growth: a plated bulb on four root legs with a
  flower-like vent, on its own small rig. Never human.
- **Tells come from the body.** Every attack phase (wind-up, strike, recovery) plays its own clip stretched to the
  configured time (`EnemyMotions`), so tuning never breaks the animation. Hollow echoes also show an **afterimage**: a
  faint ghost of the body in the attack's end pose, where it will land (D25). The yellow tint stays only as a faint
  second cue (at most a quarter strength on the models). *(The afterimage is replaced by D68: it is gone.)*
- **Hit reactions in tiers:** light hit = flinch; heavy hit = bigger stagger with a sliding step; parried = a long
  stumble with the weapon arm thrown wide (the counter window); the Bulwark never flinches while its poise holds and
  drops to one knee when it breaks. Hit stop freezes the animation too. Deaths play out (1.8 s) before the body shrinks
  away.
- **Pipeline:** `Art/Blender/build_hollow_echoes.py` (lunger, bulwark) and `build_spitter.py` export to
  `Assets/Echo/Art/Characters/Enemies/<Name>/`; `EnemyCharacterBuilder` imports them (Generic rig, one Animator state
  per clip) and the scene builders use them when present, keeping the placeholder shapes otherwise.
  `EnemyPreview.Render` writes in-engine renders to `Logs/EnemyPreview`.

## D33 — Fights that ask for a choice: second attack, light hits, turns (2026-12-21, trial, awaiting playtest)
- **Why:** research (combat designers on God of War, DmC, Nier: Automata) and our own numbers: every hit interrupted a Lunger and one light combo killed it, so one answer won every fight and a parry earned nothing extra.
- **Wide cut:** the Lunger's second attack, used within 1.7 m; the lunge beyond it. Never the same one three times in a row. 0.75 s wind-up, 12 damage, short and wide. Opposite tell and answer to the lunge: tall and wide means back away or parry; low and narrow means sidestep or parry.
- **Light hits don't stop a Lunger's attack** (user's suggestion). They still hurt; outside an attack they cause a 0.2 s flinch. Heavies and the combo finisher stop it (0.4 s); a parry stops it for 1 s. No hit shortens an opening. Turn off with `ResistLightHits` in `Lunger.asset` to compare. The Spitter is still interrupted by every hit.
- **Turns:** one melee enemy at a time attacks each player, with a 0.5 s gap (`AttackTurnGap`); the rest circle at 3.4 m. Spitters take separate turns, so a shot can still pair with a cut. Up to two Spitters may aim at the same player at once, starting at least 0.3 s apart so the shots can be read one by one (user's request, 2026-12-21; `MaxAttackers`, `AttackSpacing`). Turns are per player, so co-op pressure grows with the party. The Bulwark ignores turns.
- Echo charges are only a draft: `docs/design/ECHO_CHARGES.md`.

## D34 — Planted echo, test version (2026-12-21, awaiting playtest)
- **User's design:** press the button, act for about 2 seconds, and a translucent echo replays it automatically with a live sword, then fades. This replaces D25's "repeats your next combo". Full rules: `docs/design/ECHO_CHARGES.md`, section 2.
- **Cost:** one charge (D35). When the echo unlocks is still undecided.
- **How it works:** the pose of every body part and each live hitbox are recorded per frame and played back (`Echo.Echoes`), so the echo can't drift from what was on screen. Numbers are in `Assets/Echo/Config/PlantedEcho.asset`.
- **Known and accepted for now:** no limit on stagger chains between a player and their echo; the echo passes through walls and doors.
- Buttons: E, right bumper.

## D35 — Echo charges: skill earns them (2026-12-21, trial, awaiting playtest)
- The user asked for charges and for a fair way to load them. Parry = a full charge; combo finisher, or a heavy that stops an attack or breaks the Bulwark = a third; light hits and echo hits = nothing.
- Start with 1, hold 2, per player, no decay, kept through death. Spent on the first recorded move.
- Shown as two small bars under each health bar. The training panel can fill them.
- Numbers: `Assets/Echo/Config/PlantedEcho.asset`. Reasons: `docs/design/ECHO_CHARGES.md`, section 1.
- Other uses for a charge are still only ideas.

## D36 — Awakening replaces Level 01 as the campaign entry (2026-12-21, first pass, awaiting playtest)
- **User's request:** build the opening from `docs/gameplay/opening/AWAKENING.md` and `READINESS.md`. Begin on the title screen loads the Awakening scene. Level 01 leaves the build list; its scene and builder stay as a test setup for falls, checkpoints and encounters.
- **Approved assets:** the two Blender layouts, `Art/Blender/Awakening/AwakeningLayout.fbx` and `Expansion/Scenery.fbx`, are copied once into `Assets/Echo/Art/Environments/Awakening` and use flat URP palette materials. Collision is a separate invisible blockout. Villagers, creatures, sound, the wake-up animation and the duel are not in yet.
- **Past guard (guide):** a visual-only actor with its own look asset (`AwakeningGuideLook.asset`: model, animator, material), kept apart from the combat echo (D34). It runs from the seal to the arch, waits there, repeats for whoever is behind, and plays the deflect once when the whole party is through. Timing and per-player crossing live in plain C# (`AwakeningProgress`); numbers are in `Awakening.asset`.
- **Shared changes:** a joining player is placed beside, then on the other side of, then behind player 1, wherever there is ground, room and no wall in between. The shared camera accepts a per-scene distance and screen offset, so Awakening opens on the tree and arch without changing `Party.asset`.
- The revised guard, cloth and assassin (`Art/Blender/OpeningCast`) wait for the user's handoff before touching the shared character pipeline.

## D37 — From the first arch to the Fractured Bridge: the tutorial stretch (2026-12-21, awaiting playtest)
- **User's request:** build `docs/gameplay/opening/CLAUDE_TUTORIAL.md`. The temporary end at Z 19 is gone; the road continues up a narrow street, through three practice courts, to the village threshold at Z 100, where a temporary stop and a checkpoint hold. Greybox walls and floors until the Fractured Bridge art arrives.
- **Memories:** the remembered guard and assassin replay the paired takes from `Art/Blender/OpeningCast/Tutorial` (pursuit, combo, dodge, parry, and the death cut at frame 32). Both models are copied into `Assets/Echo/Art/Characters/Memories`, separate from the player's character pipeline. They sit at the same transform with the same axis correction and are sampled from one clock, with no Animator, colliders, hits, charges or camera weight. Only one memory plays at a time. A memory waits up to 3 s for a partner who is far behind, and replays for a player who missed it. A brass seal in each court replays its memory on request.
- **Lessons:** one success opens a court's visible memory seam for everyone. Combo: one player's own unbroken grounded chain of three light swings, read from real swings, so mashing doesn't count. Dodge: a harmless trace that locks at the tell; leaving the line passes, and rolling out gets stronger feedback. Parry: a closing ring; the first contact is a rehearsal, and only the real parry window counts. After two misses (four broken chains for the combo) a player sees a binding-aware hint, and the seam opens anyway, so neither a timed parry nor the combo's rhythm is ever forced. Until a lesson is passed its drill runs everywhere in the court up to the seam; after that only in the southern part. A missed parry also replays the memory once, slower.
- **Death and the fork:** the pear tree and brass flower appear over the street as a memory and break at the cut. A petal stream then leads right toward warm awnings. The ghost bridge to the left is scenery only; a brass broken lip marks the edge.
- **Checkpoints:** Z 34, 52, 70 and 96 (orders 1 to 4), forward only, set when a player walks past. Teleports and respawns never count as crossings. *(Places replaced by D68: Awakening has five now, at Z 52, 96, 150, 197.5 and 219. This also replaces the lists in D38 and D39.)*
- **Art (revised 2026-12-21):** the greybox is replaced by ChatGPT's `DuelStreet.fbx` and `FracturedBridge.fbx` (`Art/Blender/FracturedBridge`), with invisible collision at their widths (6 m street and necks, 14 m courts, a 12 m fork). The seams moved to the necks at Z 44, 62 and 80 and are 6 m wide. The death memory shows Duel Street's own pear tree, bloom and seal at Z 88. The three bridge spans are translucent, two-sided and have no collision. Memory playback uses a Playables graph on a bare Animator (`AnimationClip.SampleAnimation` was unreliable in builds), and the memory clips are imported uncompressed.
- Sequencing and per-player drills live in plain C# (`Echo.Tutorial`). Numbers are in `Assets/Echo/Config/Tutorial.asset`.

## D38 — The Forgotten Village and the start of Orchard Crossing (2026-12-21, first pass, awaiting playtest)
- **User's request:** start `docs/gameplay/opening/CLAUDE_NEXT.md`.
- **The fork (Z 100):** the left deck stops at Z 104 at the last intact stones, behind a rail; the ghost spans stay scenery. The right deck becomes a 4 m village road on a diagonal to (13, 0, 120).
- **Village:** `Village.fbx` and five looping villagers from `Art/Blender/ForgottenVillage`, all scenery, with no interaction, combat or cutscene. The street (X 11 to 15) is always open. The open cottage on the right can be entered; its roof and blue arch fade while anyone is inside. The raised roof over the western ruin is a memory. Villagers use one shared, shadowless lilac material and loop with offset phases.
- **Orchard Crossing (greybox plus the OC kit):** a walled stone path from the pear gate to a fight court (two waves: two Lungers, then a Lunger and a Spitter; gates close while it runs and stay open after the win), then a path to a safe end at the mill gate (Z 197). The layout follows `escape-05.png`; Level 01 is not reused.
- **Checkpoints:** the village road (12, 0, 118), the pear gate (13, 0, 150) and past the fight (13, 0, 187), orders 5 to 7.
- **Camera:** scenery taller than 1.6 m between the camera and a player's chest is drawn as shadows only until the line clears (`CameraOccluderFade`).
- The fight's numbers are in `Assets/Echo/Config/Orchard/OrchardFight.asset`.
- **Scenery collision (follow-up):** solid props from the art get simple colliders by Blender module name (`SceneryCollision`). Small props get boxes so they can't be climbed. Houses, arches and stalls get mesh colliders. Trees and posts get slim poles. Paving, petals, memories, the aqueduct and the fork marker stay walk-through so the route stays open. Starting a wave fight brings a living partner who is outside the court in beside a player who is inside, so a gate never shuts anyone out.

## D39 — Stage 03: the Mill Hare, the first crown shard and the road to Saltcoast (2026-12-21, first pass, awaiting playtest)
- **User's request:** implement Stage 03 of `docs/gameplay/opening/CLAUDE_NEXT.md`, from Orchard Crossing to Saltcoast Overlook, with continuous progression, co-op and reliable checkpoints. Placeholders are fine.
- **Mill court:** the orchard corridor (X 11 to 15) runs straight into a round court (centre (13, 0, 208), radius 9.1) using the `MH_Court` and `MH_Race` art, with arc rails open at both ends. `OC_MillWheel` sits at (21.58, 1.37, 213), and a translucent, tilted copy settles into it once the shard is taken. `MillRun.fbx` is not used.
- **The Mill Hare (`Echo.Bosses`):** the timing lives in `MillHareBrain` (plain C#, EditMode tests). Numbers are in `Assets/Echo/Config/MillHare.asset`, and health is 240.
  - Leap: a circle shows at the tell, locks at 0.7 s, launches at 1 s and lands 0.8 s later, hitting each player in it once. It is not parryable; a roll dodges it. 44 frames of recovery follow.
  - Back kick: only after a leap, and only if someone stands in the 90° rear cone within 2.8 m. It shows a wedge and flashes the hip cores, resolves at frame 22 and can be parried.
  - Below half health, every second leap leaves a violet echo: a ring shrinks for 0.9 s, then the impact repeats once in the same circle, and recovery lasts 0.9 s longer.
  - The model is posed from its six takes through Playables. The wrapper moves in Unity and root motion is off. With the −Z-forward export no extra turn is needed: the head leads toward the target, checked by a test.
- **Fight rules (`MillHareArena`):** walking within 7.8 m of the centre starts the fight and closes the way back. Anyone outside the court while it runs, a late joiner included, is brought in beside a player who is inside. A wipe resets the Hare to full health with nothing pending, opens the way back and waits; retry starts at (13, 0, 197.5). Defeat clears every warning and, after 1 s, shows one shared crown shard at the centre that either player takes once. Taking it opens the north route. The won state lives in the scene, so later checkpoint retries keep it.
- **Mill exit to Saltcoast (greybox from `mill-to-saltcoast.json`):** flat floors with invisible rails and grey road slabs.
  - First War Front: two strips 3 m deep, at Z 238 (charging X 5→21) and Z 250 (charging X 21→5, 2.4 s later). The cycle is 4.8 s, with a 1.2 s warning while spears rise, then a 1.6 s crossing. Only a crossing formation hits, once per player per charge. The ground between the strips is always safe, and there are no gates.
  - The Silent Road and its bend end the memory. A white lighthouse stand-in stands at (−10, 0, 316) and the sea lies to the west.
  - Saltcoast Overlook: a sentry stand-in at (10, 0, 303) turns toward the party once and says "That's him. That's the one who killed the king." as a subtitle. Movement is never locked. A block at Z 308 is the safe end of this build.
- **Checkpoints:** before the court (13, 0, 197.5), the mill exit (13, 0, 224) and the Overlook (10, 0, 294), orders 8 to 10.
- **Not done (flagged):**
  - There is no save system, so quitting loses the shard. It survives checkpoint retries only.
  - There is no audio system, so the echo's second sound cue has no sound yet.
  - Interiors, fog and final art for the route are deferred.

## D40 — Tutorial playtest follow-ups, first pass (2026-12-22, task 002, awaiting review and playtest)
- **Source:** `docs/gameplay/tutorial-review/README.md`, `docs/production/tasks/002-tutorial.md` and review items R01–R04.
- **Full-length memories:** `MemoryReplay` now builds its clip index on first use. Before, the director read clip lengths in its own `Awake` before the index existed and fell back to 2 s, which cut every memory at frame 60. The Death cut at frame 32 stays an explicit config value. With the full Pursuit take, the remembered guard's own vault clears the rubble and lands near Z 30, so no scripted arc was needed.
- **Combo dots:** three dots (dark plum backing, hollow rose rings) float over the remembered guard during the combo memory. They fill #FF78AF at local frames 16, 38 and 64 (`TutorialConfig.ComboContactFrames`), stay lit to the end of the take, then fade. Counts come from the sampled demo frame, so a skipped frame never loses a dot, and every viewing starts empty. Pink is used only for this lesson indicator.
- **Visible attacker:** during dodge and parry practice, the dark assassin is posed from the same take's clip. In dodge it stands at the lane's start, winding up while the lane aims and thrusting (frames 9→29) once it locks. In parry it stands 1.7 m from the player, facing them, and its swing reaches contact (frame 18) as the ring closes. It is never solid and deals no damage.
- **Reminders:** in any court still being practised, 5 s without progress after the last viewing brings the memory back (`TutorialConfig.ReminderIdle`). Only a new combo step resets the wait; idling, wandering and misses don't. A committed practice strike finishes first, drills restart from a fresh warning after the memory, and the hint shows after two viewings. Reminders stop once the lesson is passed or nobody is in the court.
- **Crossing:** the expansion aqueduct's centre span over the street at Z 29 is removed in the scene builder; the outer arches stay. No collider or second jump was added.
- **Mill Hare warnings (Stage 03 review):** the near mill gate is now two stone edge posts, a faint low panel and an unchanged solid collider. The landing and echo rings now lie flat (they were drawn upright). The echo has a still outer boundary plus the shrinking timing ring. The kick wedge is red with its own outline.
- **Not done yet:** task 002 step 4 (mixed Lunger and Spitter combat validation); the parry glint and click, and early/late feedback; showing the current binding on the first dodge; co-op attacker pairing beyond one attacker per player; the longer last duel; the lighting and backdrop pass.

## D41 — Fights with weight: heavy blows, a laser, snapping swings (2026-12-22, awaiting playtest)
- **Asked for by the user:** the animation felt linear, the kick had no wind-up or impact, players could walk through the Hare's legs, and the enemy swings and shooter felt weak.
- **Mill Hare back kick:** it leans onto its front legs, coils its hind legs, kicks at 1.0 s, flops onto its belly at 1.37 s and gets up by 3.2 s. The flop is the opening to hit it. This replaces the brief's kick at frame 22 of 54, which left no room for a wind-up.
- **The Hare is solid.** Its body and paws push players out (`HareBody`), so nobody walks through its legs.
- **Heavy blows throw** (`IncomingHit.Throws`; the Hare's kick, landing and echo landing). A thrown player loses control for 0.7 s and flies back. Hitting a wall at 4 m/s or more slams them for 0.8 s. They can't be hit again for 0.6 s afterwards. Unlike other hits (M10), a throw lands even if you were not mid-attack. Numbers: `PlayerVitalsConfig`, `MillHare.asset`.
- **The Hare's defeat** ends in a violet star and a burst of plates.
- **The Spitter fires a laser** instead of a slow projectile (replaces that part of the first enemy pass). A small violet four-pointed star glints for 0.5 s, spins up to full size in 0.1 s, and a beam fires along the aim line and stops at the first wall. It still locks 0.2 s before firing, does 10 damage and can be parried. The aim time is still 0.7 s.
- **Enemy swings:** a small step back in the wind-up, a hold, then a fast strike with a blade trail and a short hit stop. Damage and timings are unchanged.
- **Attack zones** (changes D24): the pink boxes are now flat patches on the ground, since the boxes hid the swing.
- **Wind-up tint** (changes D32): models warm to red before a swing and violet before a laser. Yellow turned the new purple cloth olive.

## D42 — Models and world look follow the concept sheets (2026-12-22, awaiting art review and playtest)
- **Asked for by the user:** new models and animation matching the splash art and gameplay mockups, because the in-game versions looked unlike them. This settles the visual direction for the pieces below; the rest stays undecided.
- **New models** for the guard, Mill Hare, Lunger, Spitter, Bulwark and the mill court, from sheets 39, 44, 45, 46, 48 and 50. Notes and previews: `docs/gameplay/claude-models/README.md`. The guard, Lunger and Bulwark keep their skeletons and clips. Those three enemy names remain file identifiers only (`docs/production/CAST.md`), and the Bulwark still appears only in the Arena and Training scenes, not in the campaign. The Spitter is now the lotus gun of its sheet with its own clips (replaces the plated bulb in D32).
- **Players are told apart by light, not cloth:** both guards wear the sheet's red sash and stand in a ring of their own echo colour, as in every gameplay mockup. The ring takes the same hit and parry flashes as the rest of the echo light. *(Replaced by D68: each player also chooses their cloak's colour.)*
- **Orchard floor:** the pink tiles and brick walls are replaced by grey flagstones, a brass ring in the fight court and rough stone walls (`MC_Path`, `MC_LowWall`), so the path and the mill court are one place. The walls keep their collision.
- **Look:** painted vertex colour on toon shading with violet shadows, an ink outline (not on leaves and petals), streaked teal water with foam, blossom trees, lilac haze and warm low sun. `AtmosphereBuilder` sets the light, haze and grading for Awakening.
- **Haze follows the camera:** it starts beyond the players however far the camera pulls back, so co-op zoom doesn't wash the fight out.
- **Pipeline:** the scripts in `Art/Blender/Claude/` write the models; the Unity scene builders copy and import them.

## D43 — The First War Front is its own stage (2026-12-22, awaiting art review and playtest)
- **Source:** the owner's direction in `docs/production/tasks/003-stage-flow.md`. This replaces D39's direct walk from the mill to the coast. Awakening still holds the village, orchard and mill; the War Front, Silent Road and Saltcoast Overlook are in `Assets/Echo/Scenes/WarFront.unity`, at the same Z coordinates as before.
- **The way out** (`StageGate`, `StageExit`): behind the mill is a short safe landing with a view of the coast. Standing at its far end for 0.4 s leaves. It stays shut until the party has the crown shard, and says so, even if someone gets past the mill's gate. In co-op it waits for both players and says "Waiting for Player 2" *(the words are replaced by D68: a sign without words shows it)*. Nobody is pulled along, and you can step back. A downed partner is waited for; one whose controller is gone is not, and comes along.
- **The journey** (`StageTravel`): a 0.35 s fade, then a painted view of the road with one or two runners for 2.6 s. Any new button press skips it; a button already held does not. The party runs in for 0.6 s and has control back before the first charge. Skipping ends in the same place. Pausing, joining and leaving are off on the way.
- **What the party keeps** (`PartyHandoff`): health, echo charges, devices and the shard. Restarting or being wiped in the War Front brings them back there, without the journey. It lasts until the title screen: there is still no save on disk (task 007).
- **If the stage can't load,** the players get control back where they were and can try again.
- **Checkpoints:** the landing (13, 0, 219) in Awakening, order 9. In the War Front: the start, then the Overlook (10, 0, 288).
- **The charges** hit as before. The capsules are now two ranks of five spear soldiers from sheet 49, drawn as gold and blue memories. Arrows on the ground light up in the direction of the charge during the warning.
- **Camera:** the War Front uses Awakening's camera (29° down, 20.5 m, from `Awakening.asset`), not the arena's 50°. The lower angle is the one in the gameplay mockups, and shows the arch, sea and town. Scenery between the camera and a player turns to shadow only, as in Awakening.
- **Invisible rails no longer stick into the path.** Beside every opening where a wide floor meets a narrow one, a 25 cm lip stopped players running along the edge. Fixed in `Blockout.Outline` for both levels, with a test over both scenes.
- **Changes to D41, from ChatGPT's review:** the laser's first glint is larger and has a dark edge. The Hare's defeat has no violet star, because that is the laser's warning; its plates now fall and settle. Each player's ring has a dark outer edge in their own colour.
- **End of the build:** the far gate of the Overlook, at Z 308. The market (task 004) starts there.
- **Title screen:** a "War Front" button starts there directly, for testing.

## D44 — Saltcoast's market (2026-12-22, awaiting art review and playtest)
- **Source:** `docs/production/tasks/004-market.md`, sheets 41 and `saltcoast/01-market.png`, and the floor plan of ChatGPT's market kit. The market is part of the War Front scene, so there is no loading between the Overlook and the salt gate.
- **The way in:** the Overlook's gate now stands open, 4 m wide. The sentry stands beside it at (13.3, 0, 306) instead of in the road. His line is unchanged.
- **The street:** X 4 to 18, Z 309 to 333, with a fish stall and a salt stall on the left and the quay on the right. Stalls, cart, table, baskets, barrels and pots are solid. So are the quay's edge and the walls beside the steps.
- **The steps** rise 0.75 m over Z 333 to 334.5 to a landing in front of the salt gate. The gate at Z 340 was shut and ended the build; since D47 it lifts. This replaces the stop at Z 308 (D43).
- **People** (`Bystander`): the fishmonger and his customer look up as the party passes, and the porter raises a hand toward the watch. Each does it once per visit, without words, and nobody takes control away. A salt worker beyond the wall never looks up. The brief asks for two reactions; the fish stall is one shared between two people.
- **Checkpoint:** (12, 0, 330), at the foot of the steps, order 1. The Overlook's stays.
- **Roofs are blue,** as on sheet 41, and the War Front's distant houses now match.
- **The harbour is held above the open sea** by its quay walls, because sheet 41 puts calm water beside the street while the sea to the west is far below. It fits the tide lock planned in task 005 but commits to nothing there.
- **Subtitles** sit on a dark strip fitted to the text (`Caption`), because pale paving hid them.
- **Not included:** interiors, buying, talking, combat, or any new story.

## D45 — Twin bells: a test stage for the planted echo (2026-12-22, awaiting playtest)
- **Source:** `docs/production/tasks/005-lock.md`, sheets `saltcoast/03-twin-bells.png` and `04-pincer.png`, and ChatGPT's tide lock kit. It is its own scene, `Assets/Echo/Scenes/TideLock.unity`, opened from the title screen. It is not in the campaign itself; since D47 the same lock stands behind the salt gate.
- **The rule:** each bell sounds for 0.7 s after a strike. When both sound at once the gate opens for good. Alone, your echo strikes the first bell while you strike the second. With two players, take a bell each; no echo needed.
- **Bells 9 m apart with 0.7 s, not the brief's 5 m with 1.2 s.** By my estimate, at 5 m one player standing between the bells can cut both ways in about 0.4 s and never needs the echo. At 9 m the fastest solo attempt I scripted took 0.77 s (a jumping cut, then a roll into a lunge). Moving the bells or changing attack speeds means measuring again. **Measured again** after recovery could be cut short by a roll: 0.59 s alone, so the bells now sound for 0.5 s.
- **A miss costs only the try.** A spring in the court gives a charge to a player who has none, so nobody gets stuck. After two misses a hint explains the echo, or tells two players to take a bell each. *(The rule for two and the hint are replaced by D68: for two, each bell has to sound from a blade and from an echo at once, and dials, a line of light and the shaking gate show it without words.)*
- **Bells are not foes** (`IHittable.IsFoe`): striking them earns no charge, and an echo doesn't turn toward them.
- **Turning shield:** a practice dummy in the training ground turns its shield to the nearest player. An echo or a partner can strike it from behind. It is a test target, not an enemy design.
- **Holding an enemy still, measured before changing anything:** one Lunger with its health made endless for the test, 60 s each. Heavy attacks alone stop every attack it tries, with or without echoes. Light combos let about 20 attacks through: one player without echoes, one with, and two with. So the echo adds no lock of its own. A real Lunger dies to the second heavy, so this matters only for a tougher enemy that staggers the same way. No values were changed.

## D46 — Clearer dodge and parry lessons, a parry glint in fights, and shields that break (2026-12-22, awaiting playtest)
- **Source:** the review comments on R03 in `docs/production/`, and the owner on 2026-12-22: "for the shield enemy you might be able to break their shield with 3 heavy attacks or something."
- **The key is named from the first try**, for the devices in use: "Shift — roll out of the line", "L — parry on the flash". With two players both keys are shown.
- **A miss says why:** "Still in the line", "Too early", "Too late" or "Missed". A parry pressed too late still counts as a try, up to 0.35 s after the blow. *(The words of this point and the one above are replaced by D68: pictures and the figures show it.)*
- **When to parry:** a gold glint opens on the blade 0.3 s before it lands. The lesson adds arrows that close on it. **The same glint now shows in real fights**, on the Lunger's lunge and cut and the Bulwark's sweep, because the lesson has to teach something the game goes on using. Attacks that can't be parried don't glint. This makes parrying easier to read; no timing changed.
- **Two pupils get an attacker each,** and each comes from the side away from the other pupil.
- **Shields** (`ShieldGuard`, `Assets/Echo/Config/Shield.asset`): three heavy blows from the front break a shield, from players or their echoes. Light blows never do. It is whole again after 4 s. Blows from behind still get through as before. Today only the training ground's shield dummy has one.
- **Small words over a fight** (damage, "Parry!") now have a dark edge and draw over everything. *("Parry!" is replaced by D68: a parry shows on the player's own blade. The damage numbers stay.)*
- **Still silent:** there is no sound for the glint.

## D47 — Saltcoast past the salt gate: lock, customs machine, dry tide, the Guard-lord (2026-12-22, awaiting playtest)
- **Source:** the owner on 2026-12-22: "focus on progressing the stage as much as possible. building out salt cove and its boss fight and its enemies and stage." Design from `docs/gameplay/saltcoast/README.md` beats 03 to 06 and `docs/production/tasks/005-lock.md`, `006-lord.md`, with ChatGPT's kits in `Art/Blender/Saltcoast/`.
- **One walk, no loading.** All of it is in `WarFront.unity`, straight on from the market. The salt gate (Z 340) lifts as the party comes up the steps. This replaces the stop there (D44).
- **The echo is now used in the campaign.** The lock (Z 341 to 357) is D45's twin bells with the same rule and numbers. Players have had their echo since Awakening, so nothing new is unlocked. The separate test scene stays.
- **Customs machine** (yard, Z 358 to 371; `CustomsMachine.asset`, `MachineShield.asset`). It never leaves its spot. Three ways past its shield: three heavy blows (D46), a parried shove, or a blow on the bell on its back. It stays on one player while they are within 8 m, so a partner can go round, and picks the nearest again after each opening. **The gate behind it opens when it is down.**
- **Dry tide:** a wave crosses a channel, and only while somebody is near. It takes 10 health, never the last point, and carries only the player it catches back to the ledge they came from. Run across behind it, or jump it. D50 says where the channels are now.
- **The Guard-lord** never dies: at the end she is disarmed. She gives no shard, and whose side she is on stays open, as the brief asks. With two players she turns to each in turn. Her fight was rebuilt after the first playtest: see D49.
- **Checkpoints:** lock, yard, the cliff path, the strand, the refuge behind the second channel, and the terrace under the court. A wipe starts only that fight over. *(Places replaced by D68: the whole War Front has four, where the front begins, the market, behind the customs machine and the terrace.)*
- **The wave is drawn at 65% of its modelled height,** so that jumping it looks possible.
- **Not built:** the Mirror Ray, the salt pans, any reward, the shortcut back to the quay, and people watching the duel. The way on ends with "This is the end of the build."
- **Still silent,** like the rest of the game.

## D48 — No single move may beat every enemy (2026-12-22, rule from the owner; first answers built, awaiting playtest)
- **The owner:** "you shouldn't be able to spam jump heavy attack to kill all enemies always." This sharpens D26: every move is the best answer somewhere, and none is the best answer everywhere.
- **Why the jumping heavy (plunging smash, D24) wins now:** 30 damage in an area 3 m wide and 2.8 m deep, and it interrupts like any heavy. A Spitter has 30 health and a Lunger 40, so one or two smashes end them, several at once. The only cost is 0.42 s of recovery on landing. *(Replaced by D68: the sword sticks in the ground, 0.7 s.)*
- **It should stay good** against groups and for breaking guards (D26).
- **Every new enemy and boss** is checked by repeating only this move. If that wins without trouble, the enemy isn't finished.
- **Built first:**
  - The plunging smash does 18, not 30 (`ComboConfig.AerialHeavy`). A Lunger takes three, a Spitter two. It still breaks a shield in three (D46).
  - It reaches 2.1 m ahead, not 2.4 m. From that distance the customs machine could be smashed without ever answering.
  - Quay crabs (D50) shrug it off: it only rings on their shell.
  - The Guard-lord falls for it once. For 9 s after that she hops out from under the next one and strikes back.
- **If Lungers are still too easy with it:** next, let it no longer interrupt a wind-up. One change at a time.

## D49 — How a boss must behave and show its attacks (2026-12-22, rules from the owner)
- **The owner, after playing the Guard-lord:** "its just staying the same place, shes a human, she should move around more … its unclear what the 2 bells do in the boss fight and the boss fight is boring if she can be avoided by just standing in the middle." And: "I don't want any of these bosses to have red line boxes to show where they will land, look at games like hobs and dark souls where they use dust to show the radius they attacked in or another way to show where the area of effect is without obviously highlighting it."
- **No red shapes on the ground for any boss:** no box, fan, circle or outline. What shows the danger is the body's wind-up, the path of the weapon, and dust, stones or water that the attack itself moves. This replaces the danger marks in D40 and D47.
- **A boss moves.** It closes the distance, circles and backs away. One that is a person moves like one.
- **No safe spot.** Before a boss is called finished, check that a player who stands still anywhere, or stays right beside it, gets hit.
- **Whatever is in the arena explains itself.** A player must be able to see what it does before needing it.
- **Built, awaiting playtest** (`GuardLord.asset`, takes in `Art/Blender/Claude/GuardLord/`):
  - **She hunts.** She walks at you, circles, backs off, and uses the whole court, now 13.9 by 14.2 m. Someone far away gets the shortest pause.
  - *Reap:* the hook drags on the stones, then goes round. Jump it or get back. From two thirds of her resolve a second swing follows.
  - *Lunge:* hook high, then a long step. Step aside, or parry on the gold glint.
  - *Dash:* coiled low, then right past you with the hook out to her right. Go to her left, or jump.
  - *Leap:* up, and the hook comes down where you stood. Move once she is in the air.
  - After every attack she is slow for 0.7 to 1 s. That is when to hit her.
  - Hit too much outside an opening (40 damage), she hops away and strikes back at once.
  - *Ward,* at two thirds and at one third of her resolve: she leaps to the middle, and two half cages of light close round her, one fed by each bell. Both bells swing and glow, and light runs along the floor from each to her. No blow lands, and she sends out rings of water to jump.
  - **The bells:** strike one and it goes quiet for 3 s: its light stops and its half of the cage is gone. Both quiet at once break the ward, and she is open for 4 s. 11.5 m apart, so two players take one each, and one player runs across or leaves an echo. Left alone the ward sinks after 13 s.
  - Every blow throws dust as far as it reaches. There is nothing red on the ground.
- **The Mill Hare, the customs machine and the Bulwark** lost their red marks too. A landing pushes dust ahead of it to the edge of the blow, the kick scrapes first, and the Hare's echo draws violet motes in.
- **The Lunger's pink patch stays** for now (D24): the rule is about bosses. *(Replaced by D68: it is gone.)*

## D50 — Every stretch needs a point, and a stage isn't a straight line (2026-12-22, rules from the owner)
- **The owner:** "the salt cove is literally a straightline, which is not good. the wave section seems kind of pointless." And "do we not have any minor enemies?"
- A stage bends, climbs or splits, and has small enemies between its big fights.
- A stretch that asks nothing of the player and shows nothing new gets a purpose or is cut.
- **Saltcoast now, awaiting playtest:** north through the lock and the yard as before, then round a cove in a horseshoe: up a cliff path to a lookout, down to a strand, east over the first channel to an islet, north over the second to a beach, and west up the headland to a terrace and the court (D51).
- **Quay crab** (`QuayCrab.asset`, `Art/Blender/Claude/QuayCrab/`), a small customs machine with a lid: 45 health, a thrust and a wide cut, both parryable. On its feet only 30% of a blow gets through. A heavy blow from the ground, a parry or a wave tips it on its back for 2.8 s, and then blows do half as much again. One waits on the strand, two pairs on the islet, and one pair on the headland's path. While they live, a low line of light shuts the way on; for the first two fights it lies behind the next channel.
- **What the waves are for:** they throw crabs over (20 damage), so leading a crab into the channel pays off. And they teach the jump that the Guard-lord's rings of water ask for later. The second channel's waves come quicker. The channels lie 35 cm lower than the rest, so you can see what floods.
- **An echo spring** on the terrace tops up charges before the duel.
- **The Guard-lord's resolve grows by 130 with a partner** (`GuardLord.asset`, `PartnerResolve`), because two players who took a bell each ended the duel in 30 to 47 seconds.

## D51 — A stage's land is one sculpted model, not repeated tiles (2026-12-22, rule from the owner)
- **The owner:** "we have been designing terrain wrong. we should generate whole terrain models not block by block … when we generate a stage we have to create the entire path of the stage not just assets repeated. think about how dark souls generates their terrain to keep their world expansive. or how breath of the wild does it. we need to generate it like that."
- **First the land, then the things on it.** A stage starts as one continuous landscape for its whole path: rises, slopes, cliffs, shoreline, and the far land you look out on. Walls, steps, houses and props are set into it afterwards. No floor is made of a tile placed again and again.
- **The path belongs to the land.** Its edges are cliffs, water, banks and walls that you can see, not an invisible rail beside a flat slab.
- **You can see where you are going and where you have been.** Each stage shows its goal from far off, hides it behind the land, and shows it again nearer.
- **It applies to** every stage not yet built (Greenwood first), and to Saltcoast past the salt gate, whose ground is built again this way. Awakening, the orchard, the mill and the war front stay as they are until the owner says otherwise.
- **Saltcoast's land, awaiting playtest:** `Art/Blender/Claude/SaltcoastLand/`.
  - `land.py` is the shape: one height for every point of the coast. `build.py` turns it into the ground, cliffs, stones, plants, town and sea. Unity uses the same ground mesh as the floor.
  - The path climbs from 0.75 m to 4.2 m at the lookout, drops to 0.4 m in the channels, and ends at 6.5 m in the court.
  - The lock keeps ChatGPT's kit floor, because the twin-bell test scene shares it. The yard and the court are flat floors set into the land, for the fights.
- **The lookout:** while everybody stands there, the camera sinks from 50 to 11.5 degrees and pulls back, and the haze opens, so you see the court and its bell tower across the water (`SaltcoastOverlook.asset`). With a partner further off, it stays as it is.

## D52 — Highmarch's road (2026-12-23, awaiting the owner's playtest)
- **Why:** the owner first asked to see the terrain of a new stage with a player walking through it, then for more areas and reasons to explore: something in an ice cave that opens the door above, guards, weak planks, holes in the lower bridges, a collectable, and a bigger map. It has no story or reward, and nothing in the campaign leads to it. Open `Assets/Echo/Scenes/Highmarch.unity` and press Play.
- **The way through:** landing, walled ramp over the gorge, a turn with a view of the gate, snow shelf, frozen tarn. There the road goes on over the high bridge and up the grand stair to a gate that is barred. Its chains lead to the frozen fall, behind which lies the winch cave. Winding the winch there opens the gate, and the cave's back door leads out onto a ledge at the high bridge. Behind the gate are a yard and the keep's inner door, where the build ends.
- **Other ways:** the low road crosses the gorge on a bridge with holes. From it a path goes down to a carriers' camp, over the worst bridge, and a lift goes from there up to the landing. The watch rock is a shortcut from the turn to the high bridge over two weak bridges.
- **Weak boards** break under whoever stands on them too long. They hold at a run. Falling costs health and puts you back on the side you came from.
- **The cave has its own entrance** (the owner's idea): its doorways are black from outside. The whole party goes through a short dark together, and inside it has its own light, haze and closer camera (`CavePassage`, `CaveLook`).
- **Lost parcels:** six, off the direct way. They are counted, and have no use yet. *(Replaced by D68: they are this stage's things to find, [the list](design/things-to-find.md).)*
- **Its own enemies** (the owner's request): Ramkin, Wayguard and Rimebell, in `docs/design/enemies/highmarch.md`. They stand guard from the start (`GuardPost`), come back after a wipe unless all of a group are beaten, and are not on any other stage.
- **The winch is a job for two** (`WinchWork`, `Highmarch.asset`): two levers 7.8 m apart, struck in turn. With two players it takes 14 strokes, and the wheel starts to run back 0.75 s after the last one, faster than one player can run between the levers. The noise calls guards twice, from both ways into the hall. One player needs 4 strokes, nothing runs back, and nobody comes.
- **The winch was chosen over a bribe.** The owner offered both; an item from the cave for a guard at the gate is still possible.
- **The land:** `Art/Blender/Claude/HighmarchLand/` (`land.py` is the shape, `build.py` the models), with shared helpers in `Art/Blender/Claude/landkit.py`. One ground mesh is both what you see and what you stand on (D51). The cave is a cut in that same ground under a lid, and the lid is hidden while you are inside.
- **The camera** sinks at the landing, the turn and the forecourt, as at Saltcoast's lookout (`Highmarch*View.asset`). An overlook's pitch may now go down to 0 degrees.
- **The toon shader** can fill a gorge with mist (`GorgeMist`), a material can opt out of the haze (`Fades Into The Haze`), and a place can be dark with up to 24 lamps in it. All of it is off, or unchanged, in every other scene.

## D53 — Two very skilled players come first (2026-12-23, rule from the owner)
- **The owner:** "ultimately the game is meant to be 2 players, and the battles and challenge should reflect that." And: "its 2 very skilled players."
- **Fights and jobs are made for two,** then made lighter for one. This does not change that everything can be played alone.
- **Harder means more to deal with, not more health:** more guards of different kinds, more of them attacking at once, and jobs under pressure that need both players.
- **First built on Highmarch's road, awaiting playtest:**
  - Every guard post has extra guards while two play (`GuardPost`). They come and go only where nobody can see them. 27 guards stand there for one player, and about twice as many for two.
  - One more enemy of a kind may attack the same player, and turns pass on faster, while both players are standing (`ExtraAttackersTogether`, `TurnGapTogether`). When one is down, it is back to the rules for one.
  - The winch, see D52.
- **How it is measured:** two simulated players of middling skill should lose most of their health in a big fight, and sometimes lose it. If they win easily, it is too easy. The numbers are final only after the two real players have played it.
- **Stages before Highmarch** were made for one player first and are unchanged, apart from the Guard-lord's extra resolve (D50).

## D54 — The salt pans and the Mirror Ray (2026-12-23, awaiting the owner's playtest)
- **Why:** the owner asked for the next stage to be designed and built without waiting for them. It is board task 006: the pans, the Ray, and a way on. Plan: `docs/design/levels/saltpans.md`.
- **Its own scene,** `SaltPans.unity`. The exit of the Guard-lord's court now leads there, with a travel picture of its own. It ends at a skiff on the quay behind the pool. The way back to town isn't built.
- **A field, not a road** (D50, D51): one sculpted land about 90 by 125 m. From the landing you see every goal at once and choose the order.
- **Three seals hold the gate,** each a job under pressure: ring out the wreck's bell, hold the pump mill's two valves, throw the store's lever across deep water. Two players hold both valves at once; one player holds one after the other (D53: made for two, lighter for one).
- **The tide** crosses all the low ground every 11 s for two players (15 s for one) and quicker with each broken seal. It is jumped, or avoided on raised ground, and it hits enemies too. There are no marks on the ground (D49): you see the wave.
- **Deep water** costs 12 health and puts you back on the last firm ground. Enemies drown in it.
- **Enemies of its own:** Raker (its hook pulls you in) and Pan Skate (a wide, low glide you jump). Neither falls to a smash from the air alone (D48): the skate dives under it. Crabs, spitters and lungers stand among them. `docs/design/enemies/saltpans.md`.
- **The Mirror Ray** is modelled from sheet `saltcoast/07-mirror-ray.png` by me; ChatGPT's `Art/Blender/Saltcoast/RiftFork/` is untouched and not used. It never stops moving, only its two flank relays can be hurt, and its reflection repeats its attacks. It settles and isn't killed.
- **Still the owner's:** what the Ray's defeat gives (nothing now), what the glass floats are for (only counted), healing between fights, and the return to town. *(The floats are replaced by D68: they are this stage's things to find.)*

## D55 — A level selector on the title screen (2026-12-23, owner's request)
- **Why:** the owner asked for a level selector instead of Begin and War Front. It replaces the start buttons of D21 and D36.
- **Title screen:** Levels, Settings, Controls, Quit. **Levels** lists the stages in the order of the journey (Awakening, War Front and Saltcoast, The Salt Pans, Highmarch's Road, and each new stage after them), then the arena, the training ground and the twin bells under Practice.
- **Every level is open from the start.** A stage picked here starts fresh with one player; player 2 joins in game. Walking on from stage to stage works as before.
- **One list:** `LevelsPanel` holds them all. A test fails if a build scene is missing from it.

## D56 — The Buried Pass and the Clockhorn Ram (2026-12-23, awaiting the owner's playtest)
- **Why:** the owner asked for Highmarch's boss, and then for the next regions. Plan: `docs/design/levels/buried-pass.md`.
- **Its own scene,** `BuriedPass.unity`. The keep's inner door at the end of Highmarch's road now leads there. The arch behind the court leads on to Ashforge (D57). *(Replaced by D68: a cave that the players walk into.)*
- **One idea, used twice:** cover. On the gale road the cover rolls (a wagon that climbs while somebody stays with it), in the court it breaks (three low walls).
- **The Clockhorn Ram** is modelled by me from sheet `highmarch/02-ram.png`; ChatGPT's own ram is untouched and not used. Its horns click once for every charge that follows. It never waits in one place, twice it calls an avalanche that runs uphill, and it folds up at the end instead of dying. *(The walls are replaced by D68: a broken one stays gone, and boulders fall instead.)*
- **Tuned for two** (D53): a quick simulated pair wins about three fights in four, in 200 to 280 s with four to six falls. A middling pair loses. One simulated player loses narrowly.
- **The last guards of the gale road** come only when the wagon breaks the snow at the top, because ordinary enemies can strike through thin things.
- **Shared by bosses now:** `BossGround` holds what the Ray's pool and the ram's court have in common (doors, camera, words, wipes).
- **Still the owner's:** what beating the ram gives (nothing now), and healing between fights.

## D57 — Ashforge and the Kiln Pangolin (2026-12-23, awaiting the owner's playtest)
- **Why:** the owner asked for the next levels "with terrain and objectives and enemies and such". Plan: `docs/design/levels/ashforge.md`. Enemies: `docs/design/enemies/ashforge.md`.
- **Its own scene,** `Ashforge.unity`. The arch at the end of the Buried Pass leads there. It ends at an arch behind the court. *(Both arches are replaced by D68: caves that the players walk into.)*
- **One goal, seen from the start:** the hoist up to the hanging furnace lacks a gear. The party casts it, follows it home and rides up. Everything on the way uses heat: slag you cool to cross, a ladle you drive with your sword, presses that also fall on enemies.
- **Two side ways** pay off later on the same stage, not in items: the water main makes the slag stay hard longer, the counterweight keeps the hoist fast. *(The water main is replaced by D68: nobody gets across the slag without it.)*
- **Three enemies of its own:** Cinderfin, Hookhand and Slagtoad. None falls to a smash from the air alone (D48).
- **The Kiln Pangolin** is modelled by me from sheet `ashforge/02-pangolin.png`; ChatGPT's files in `Art/Blender/Ashforge/` are untouched and not used. The fight is a rally: parries and heavy blows send the ball back, and four in one go burst it open.
- **Tuned for two only** (the owner: "make it so that its difficult for 2, and in the one player case, its fine if its very difficult"). Simulated pairs won two of six fights, in about 190 s with five to seven falls; three of the four they lost were close. A simulated single player loses every time. Easing solo is a later pass.
- **A hook now hauls you right up to its thrower,** however far away you were. That is only the Hookhand's; the Raker is unchanged.
- **Still the owner's:** what beating the pangolin gives (nothing now), and healing between fights.

## D58 — Fenlight and the Lantern Heron (2026-12-23, awaiting the owner's playtest)
- **Why:** the owner asked to move on to the next stage once a region is finished. Plan: `docs/design/levels/fenlight.md`. Enemies: `docs/design/enemies/fenlight.md`.
- **Its own scene,** `Fenlight.unity`. The arch at the end of Ashforge now leads there. It ends at an arch behind the drowned court. *(Both arches are replaced by D68: caves that the players walk into.)*
- **One goal, seen from the start:** the great lantern over the gate is out. The party carries the town's last flame to it.
- **One flame for the whole party** (`Flame`, `FlameWork`). Its bearer walks slower, can't strike and can't jump the wide gaps, so it is thrown from hand to hand with the attack button. Water and Snuffwings put it out; then it burns again at the last beacon.
- **What you carry takes the place of the sword** (`ILoad`): attack uses it, dodging sets it down. Nothing else changes in the controls.
- **Beacons** are checkpoints. Each lights its quarter of the town and opens the next piece of the way.
- **One water at two heights.** Low, the lagoon's bed is the road; high, the floats are. Two wheels raise it, once and for good. They are 44 m apart, and the camera keeps two players within 28 m of each other, so one wheel holds for 8 s while both run to the other (it was 1.5 s, which two players could no longer do).
- **Three enemies of its own:** Wakeblade, Snuffwing and Falselight.
- **The Lantern Heron** is modelled by me from sheet `fenlight/02-heron.png`; ChatGPT's files in `Art/Blender/Fenlight/` are untouched and not used. Running from its light is safe and gains nothing; answering it makes the bill stick. Its wing puts lanterns out, and the players' own flame lights them again.
- **Its light on the water** is no painted mark (D49): rings that run inward and follow you, and in the dark only plain ripples. *(Replaced by D68: the light and the rings are gone. Its body, eyes and bill tell it, and the water trembles only while the bird can't be seen.)*
- **Tuned for two only,** as in D57. Simulated pairs that use every move won three of eight fights, in about 200 s with three or more falls; most of the others ended with 40 to 55 % of its health left. While one player is down, the water hunts the other. A simulated single player lost all three, close to the end. Smashes from the air alone take 7 % off it. Of the guard groups on the way, a simulated pair wins about five in six.
- **Dusk:** the stage has its own light, in which every lamp warms what stands near it (`Dusk`, `SmallLight`). It is off in every other scene.
- **Still the owner's:** what beating the heron gives (nothing now), and healing between fights.

## D60 — Greenwood's settlement road, a test stage with one enemy (2026-12-22, awaiting art review and playtest)
- **Source:** the task "first playable piece of Greenwood", with ChatGPT's brief in `docs/gameplay/greenwood/` and its kits `Art/Blender/Greenwood/Approach` and `Cutter`. Built a second time after D49, D50 and D51. Pictures from the game: `docs/playtests/greenwood/`.
- **Its own scene, not the campaign.** `Assets/Echo/Scenes/Greenwood.unity`, on the title screen as "Greenwood (test)". The order of the regions stays open. Rebuild it with `-executeMethod Echo.Editor.GreenwoodSceneBuilder.Build`.
- **One sculpted land (D51).** `Art/Blender/Claude/Greenwood/land.py` is the shape of the whole valley, 98 by 142 m: ridge, gorge with its stream and fall, terrace, both banks and the hills round it. `build.py` turns it into one mesh, and players stand on that same mesh. No floor is a kit tile any more. The kit still gives the lodges, the wheel, the log pile, the stump and two plank bridges.
  - **Man-made only where the gorge needs it:** two bridges (the kit's `GW_Span`) and a felled cedar, planed flat on top.
  - **What stops you is there to be seen:** the gorge, a rock face, a bank, rocks on the brink, or a rail beside the courts and bridges. The collision runs along exactly that line.
  - **The goal shows, hides and shows again.** From the ridge you see the Root Hall's gate across the valley, and the picture opens for it (`GreenwoodLookout.asset`). In the log court it is behind the terrace. In the stump court it is there again, up the road.
  - The camera looks 29° down and never sees the horizon, so a far goal only shows from above. That is why the road starts on a ridge.
  - `land.py` keeps every hill below the camera's line to whoever walks north of it.
- **Every stretch has a point (D50), and none is straight:** the ridge shows the valley; the way down bends once and crosses the gorge; the log court is where the road splits; the main rise is the short way, and the woodcutter sees you come; the mill road is the long way, past the wheel and over the fall, and it ends at his back.
- **Checkpoints:** log court (Z 21) and head of the main rise (Z 40).
- **The woodcutter** (`Woodcutter.asset`) is an echo of one moment: he goes on felling a tree that is long gone.
  - **At work** he sees 6.5 m, to the front and sides only. The first blow he doesn't see coming always lands and breaks him open for 1.9 s. Whoever stands at his back for 5 s is noticed.
  - **On the hunt (D49):** he walks at you, steps into his stroke, circles, and comes again, one player after the other. With nobody on his ground he goes back to work, and is whole again.
  - **No safe spot.** A test stands still in over a hundred places in his court, and right beside him from eight sides: he hits every time.
  - His stroke takes 0.87 s to draw back and reaches 2.2 m, after a step of up to 0.9 m. Get away, jump it or parry it. A miss leaves him hanging over it for a little over a second. A parry breaks him open for 1.9 s.
  - **No red mark.** His body draws back, the gold glint counts down, and the stroke throws earth and chips up as far as it reaches.
  - **The jumping heavy alone doesn't beat him (D48).** On the hunt his axe is up: he catches any heavy blow ("caught!", a word that D68 took away) and swings back within 0.25 s. From the front, a test that does only this loses, with him at 80 of 110 health. **Open:** starting with an unseen blow from behind, the same test still wins.
  - The kit has no walking takes for him, so I made four on the same bones (`Art/Blender/Claude/Greenwood/steps.py`). Its README says not to turn him; that is for the Root Hall.
- **Known problems (2026-12-22):** in two test runs out of two, a player who ran and jumped got off the terrace at the head of the main rise (X -1.5, Z 38), though the edge has no gap there. With two players he didn't turn to player 2 within 5 s after a cut in his back.
- **Not built:** the lift rescue, the Root Hall, the Stag, any story text or reward, people, sound.

## D61 — Greenwood as a whole region, and the Belfry Stag (2026-12-23, awaiting the owner's playtest)
- **Why:** the owner asked to merge the settlement road (D60) and to finish the region. Plan: `docs/design/levels/greenwood.md`. Enemies: `docs/design/enemies/greenwood.md`.
- **The same scene,** `Greenwood.unity`, still only from Levels on the title screen. The place in the campaign stays open.
- **One land again (D51):** the valley's land goes on through the hollow cedar, the lift yard, the treetops, the river, the climb, the ringwood and the Root Hall's round court (`Art/Blender/Claude/Greenwood/upper.py`). Six checkpoints, the last one at the brink of the gorge. *(Replaced by D68: three, the stump court, the treetops and the brink. The two of D60 are gone.)*
- **What is stronger than you does the work.** Banded wood bars the way, and swords only ring on it. The woodcutter's stroke cuts the gate's bar and later the ringed cedar, which falls across the gorge. So a player stands where the stroke should go. He comes back as long as his wood stands (`Timber`).
- **The lift** hangs until the three that hold its wheel are beaten (`LiftSnag`).
- **The river** carries rafts of logs past. A lever on either bank shuts a boom and holds them still while somebody stays at it; alone, for 7 s more (`LogPond`). Whoever falls in is put back ashore, hurt. *(The levers and the boom are replaced by D68: the rafts always drift, and one goes down under two players.)*
- **Three enemies of its own:** Stumplash, Leafwing and Tollbell. For two there are three to nine at a time, and up to four of a kind attack at once.
- **The Belfry Stag** is modelled by me from sheet `greenwood/02-stag.png`. Four banded posts stand on its floor. It runs where its rack points, and a post in its way catches it. Each post holds once. At two shares of its health it rings its bells: the wood comes down in strips, and the posts stand again. From then on a violet echo runs each of its runs once more.
- **Tuned for two only,** as in D57 and D58. Two simulated players of quick reactions won two of four fights against the stag, in about 250 s and with five or six times down between them; two middling ones lost both. Alone the simulated player lost all three. The jumping heavy over and over loses in 20 s with 97 % of the stag's health left. The groups on the way: the quick pair won all of them, with one player down in three of the later ones.
- **More guards were added for two while tuning,** before the owner said that two are swarmed (D62). Thinning them out is issue 5 on `docs/issues/README.md`.
- **Still the owner's:** what beating the stag gives (nothing now), healing between fights, and where Greenwood stands among the regions.

## D62 — What the owner's playtest changes for every stage (2026-12-23, rules from the owner, not built yet)
- **The notes:** `docs/playtests/2026-12-23-owner-feedback.md`. Gemini works through them on `docs/issues/README.md`, while Claude goes on with the last stages. New stages follow these rules from the start.
- **Hard, but not crowded.** Two players had about twice the enemies, and it felt claustrophobic. This narrows D53: fights for two stay hard through better mixes and turns, with room to move, not through more bodies.
- **One group at a time** (2026-12-25): with two players a second guard group waits while more than one guard of another group is still fighting nearby. On Ashforge's hoist enemies come aboard one by one, never more than four at once (two for a player alone).
- **Attacks let go of you.** After the hit a player is not left standing.
- **Enemies arrive** when the party comes, instead of standing there. They leave when the boss is reached, and all of them break into pieces when beaten.
- **Every boss makes an entrance.**
- **Every boss and every enemy is its own.** Different attacks and a different answer to them, not one pattern in another shape. Other games may inspire, never be copied.
- **You see where to hit** and what is shielded, on the body itself.
- **Progress shows in the world while you work on it,** not only in a line of text when it is done.
- **The two stay together on screen.** Today nothing limits how far apart they get.
- **Levelling, reviving, easter eggs and cutscenes** are decided in D63.

## D63 — The assassin, the ending, and how two players grow (2026-12-23, chosen by the owner from suggestions, not built yet)
**Story** (settles what D25 left open)
- **The assassin is Fenlight's guard-lord,** the kind one who keeps the lanterns: the only lord who helps you from the start, with a lamp lit for everyone lost in the valley. So Fenlight is the last kingdom before the Lost Valley and the Old Capital. The lamps are the clue.
- **The player and the assassin lost the same person,** in the region the king gave up, the Lost Valley. One wants them back at any price, the other has to let go.
- **The last fights in the Old Capital:** first the hollow copy of the player that was used to frame them. It fights with the moves this pair has used most on the journey. Then the assassin with the half-mended crown.
- **The ending for two:** each player walks to one side of the crown, hold on or let go. On the same side, that is the ending. On different sides they duel each other, and the winner decides. Alone, you simply choose.
- **How it is told:** without words, by violet echoes that replay a scene in the real place while the players can walk through it. The camera takes over only for boss entrances and a few big moments.
- **Still open:** names, and who the lost person was to each of them.

**Growing**
- **One shared level, a choice for each.** Beaten enemies drop pieces of memory that fill one bar for both. At each level each player picks one of three upgrades for themself: damage, health, attack speed, echo length, an echo charge and the like. It lasts for the whole journey.
- **Because the sword grows, boss health is set together with it** and not on its own.

**Going down**
- **Your partner gets you up:** about 2 s beside you, and you return with half your health. Both down means back to the checkpoint. An option in the menu brings back the automatic return. Alone nothing changes.

**Easter eggs**
- **Tiny golden hares,** a few in every stage, in odd places. They run when they see you. Whoever catches one gets the point in the comparison of the two players. *(Replaced by D68: every stage has things of its own to find, [the list](design/things-to-find.md).)*

## D64 — Shown, not written (2026-12-24, the owner's wishes, partly built)
- **The owner:** "i don't want the player to have to read text, I want them to see visuals, maybe comic book panels or other ways that show the story at the beginning of each level". And: "everywhere where we use text is ugly".
- **The story opens each stage in pictures:** a page of panels without words. This adds to D63: the violet echo scenes inside the stages stay.
- **Hints, scores and warnings are pictures too:** icons, gestures, light, a change in the world. Where a word can't be avoided there are few, large, in a drawn style. This replaces the "short captions" of issue 17.
- **Where to hit** is shown by the boss's body itself. The marks that hover in front of it go.
- **Between two maps** each player says that they are ready; nothing goes on by itself. Every road picture looks like the first one (the way to the war front), and the players only move a short way across it. The comparison of the two players gets a page worth looking at.
- **The early stages reach the later ones' level:** their land is sculpted as in D51 (which left them out until the owner says otherwise: now they do), and their bosses are as rich as the later ones.
- **Built so far** (2026-12-24): the way between two maps, story pages for all ten stages, picture hints for attacks and exits, and the bosses' own marks ([WHERE_TO_HIT.md](design/WHERE_TO_HIT.md)). Not yet: the captions inside the older stages. *(Replaced by D68: they are gone too.)*
- **How the way between two maps goes:** a short run on a painted road, the page that compares the two, the story page, the stage. Each page waits until everybody has pressed ready; a second press takes it back. Holding the button for 0.6 s skips the story, and one player's hold is enough. Stories also come from the title's level choice.

## D65 — The Lost Valley, and the campaign in one line (2026-12-24, chosen by Claude, waiting for the owner's playtest)
- **The campaign runs through:** Awakening, the War Front, the salt pans, Greenwood, Highmarch, the Buried Pass, Ashforge, Fenlight, the Lost Valley. The Old Capital ends it (D66). `JourneyBuilder` connects them; it has to run again after any stage scene is rebuilt.
- **The valley's three homes can be put to rest in any order.** Each lacks one thing (the mill's crank, the market's guests, the washing's pole). Each home at rest puts four arches back into the broken bridge, frees its slope from the haze and gives the kite a ribbon.
- **Falling into the deep** puts you back on your last firm ground and costs 14 health, alone 60 % of that. A second fall within two seconds costs nothing.
- **The mill's wheel** throws whoever steps on while the race drives it. Somebody at the brake makes it slow enough to ride, or driftwood does if nobody is left above.
- **The boss is two hounds,** one of the dawn and one of the dusk, to be hit in the ribs from the side. Whichever is down is woken by the other, so the pair has to share the work. After a howl it is night and only the dark one is solid, then morning and only the pale one ([sheet](design/enemies/lost-valley.md)).

## D66 — The Old Capital, the two last fights and the choice (2026-12-24, chosen by Claude within D63, waiting for the owner's playtest)
- **The crown's isle hangs in the sky on three roots** and comes down a step with each one that lets go. That is how far you are, and one sees it from everywhere. The three jobs come in a fixed order: the scales, the runner on the round bridge, the hand in the lake.
- **The lake shows what is gone.** Whoever goes through the well in the hand walks in the reflection, where the pillars still stand. Going through it keeps you below; standing in it for 1.1 s brings you up. There is room below for one.
- **No new creatures here.** The guests of the five kingdoms come back as echoes, three at a time for two players. *(Replaced by D68: up to four.)*
- **The double learns from the whole campaign.** A counter (`MoveLedger`) keeps what each player struck with, parried and rolled away from, from the title on. Your favourite moves hardly hurt it, and it uses them against you.
- **The Lantern Keeper is the one who did it.** The six pieces of the crown are his health; each one that is struck out changes how he fights. Nobody strikes a last blow: at the end you both stand beside him until he lets go.
- **The last choice** is made with the feet: the throne (hold on) or the young tree (let go). Whoever wants something else than their partner fights for it. Blows on the partner count 40 % then and can be parried, and whoever loses gets up again. Only there can the players hurt each other.
- **The ending is two pages of pictures,** then the comparison of the two, then the title.

## D67 — Two versions become one (2026-12-25, put together by Claude, waiting for the owner's playtest and choice)
- **Why:** Antigravity's wave 9 (`gemini/integrated-wave9`, the owner's points PT-01 to PT-48) and `main` (Lost Valley, Old Capital, the ways between maps, story pages) were made side by side. The branch `merge/main-and-wave9` has both. `main` and Antigravity's branch are unchanged.
- **From Antigravity:** stages 1 to 8 as they are after wave 9, and what all stages share: parries only from the front, healing flasks, crates, camp fires, enemies who come near only when you do, music, menus without a mouse, saves, the testing page, crown pieces after bosses, scenery that turns see-through.
- **From `main`:** the Lost Valley and the Old Capital, the painted roads between maps, the comparison page, the story pages without words, and the marks inside the bosses that show where to hit.
- **Made twice, so one was left out:** Antigravity's Lost Valley and Old Capital, its Hounds and Lantern Keeper, its comic pages with captions, and its cards between maps. They can still be played on its branch.
- **Not settled, the owner's choice:** see [the playtest page](playtests/2026-12-25-joined-version.md). Until then the crown has nine pieces after the bosses but six on the story pages. *(Replaced by D68: the pages were drawn anew, with nine.)*
- **Rules that came out of joining them:**
  - A blow that doesn't push straight away from whoever strikes (a sweep, a hook) tells where it comes from (`IncomingHit.From`), or it can't be parried from the front.
  - An enemy turns towards you before it winds up, because it hardly turns after that. It used to strike past somebody who stood still.
  - Crates stand at the side of the way, never in a doorway and never on the wagon's road.
  - A stage's land (the object named "... Land") never turns see-through. It is cut into slices, and a slice that fades shows the hollow of the next one.

## D68 — The owner's notes on the joined version (2026-12-25; in work, waiting for the next playtest)
Word for word: [the notes](playtests/2026-12-25-owner-notes.md), 154 points. Grouped, ranked and with their state: [the board](issues/PLAYTEST-2.md). Order: core play first, then clear goals and progress, then art, then sound and music.
- **The joined version is the base.** Work goes on in it.
- **The story changes:** the players follow the shards. Nobody chases an assassin through the stages.
- **Strong moves have a price.** After the rolling heavy the player lands off balance, after the jumping heavy the sword sticks in the ground and has to be pulled out. Both leave them open for longer.
- **No boss and no camp can be beaten by standing in one spot** or by one move over and over.
- **No pale picture of an attack before it comes.** The body, the blade and its glint tell it. A parry shows on the player's own blade, in their colour.
- **No instructions in words** in the stages or over the fights. The place, the figures and pictures show it.
- **Enemies don't walk off edges,** but a blow can throw them over, and theirs can throw a player over.
- **Ways out are real places:** an opening in the land that the players walk into, never a box in front of a hill.
- **Dying means something:** a death page, checkpoints that are kept, and more than one thing to improve.
- **Every stage has things of its own to find.** Players choose their cloak's colour.

## D69 — The owner's second playtest (2026-12-25; in work, waiting for the next playtest)
Word for word: [the notes](playtests/2026-12-25-owner-notes-2.md), N155 to N202. Order and state: [the board](issues/PLAYTEST-3.md).
- **Every blow counts.** A boss may take less from a blow, never nothing without showing why. When it can be hurt a lot follows one rule that can be seen from across the hall. The double and the Lantern Keeper follow it; numbers in their configs.
- **One rule for falling,** in every stage. With a partner standing, whoever falls into the sea or off the land lies at the last checkpoint until helped up; in a boss fight with shut ways they lie where they last stood. Alone it costs 40 % of the health, and death as usual if that was the last of it.
- **Whoever comes back has 25 % health.** *(Replaced by D73.)*
- **Level caps** 5, 10 after the Mirror Ray, 15 after Ashforge's boss.
- **Each player owes the lessons their own blow:** two bolts in the cloaks' colours. A missed parry in the lesson hurts, but never kills.
- **Upgrades may be explained in words** (name, effect, numbers), an exception to D64. A setting turns it off.
- **The bell carriers daze** whoever their ring meets for a second; the same player not again for five seconds.
- **Loose goods break.** Crates and barrels a player can reach are objects of their own.
- **The opening** tells the years of echo and how the world remembers the two, before they wake.

## D70 — The friend is seen, and the last choice is made on purpose (2026-12-25; in work, waiting for the next playtest)
From the owner's notes N203 to N206. Fills in D63 and changes D66 in one point.
- **The Lantern Keeper is met in every kingdom** up to Fenlight. He helps once in each, always with the same greeting and the same warm light, so that it hurts when he turns out to be the one. Before this he was in no stage at all.
- **The reveal happens in front of the players:** he comes in as he always has, then the lamp turns and he takes out the dark hood.
- **The choice is no longer made by standing still.** A place lights up in the colour of whoever stands on it, and it counts only when they hold the button; it can be taken back until both have chosen.
- **What has happened and what is to be decided is shown first,** on a page of its own and with a look at the throne and the tree.

## D71 — Continue at the checkpoint, credits, and the last boss becomes his echo (2026-12-25; in work, waiting for the next playtest)
From the owner's notes N208 to N212.
- **Continue goes to the last checkpoint** of the journey. What the party had done before it stays done: beaten bosses, open ways, solved riddles.
- **The credits scroll.** Christopher Ojo: Big Dog and Director. ChatGPT: first draft splash art, storyboards, writing. Gemini: some design and bug fixes. Claude: design, art, terrain, combat, puzzles and more. Then thanks to whoever played.
- **The Lantern Keeper has one bar with sections.** With each section he draws more out of the crown: the world shakes, he grows and turns into an echo, foes and echoes join. D62 still holds: few at once, room to move.
- **In his last form the echo leaves him and shoves him aside.** Only that great echo is fought. When it falls the world shakes, it bursts, and the crown goes to the place of the choice.

- **He dies at the edge** (N214): thrown aside, he crawls out of the ring and lies there face down. He doesn't get up again.
- **Whoever loses to a boss begins that fight at its beginning** (N215), the last one too. A testing setting, off by default, lets every boss fight go on from a saved point of its health bar instead.
- **The credits show the story** (N213): its pictures and the bosses flash up beside the names, to music of their own.

## D72 — The Old Capital is the worst of the lost lands (2026-12-25; in work, waiting for the next playtest)
From the owner's note N218.
- **Pale, desolate and cold.** Bone-white and grey, hardly a colour left, cold light and a pale haze. No warm ivory, no gold light, no green.
- **The most broken place of all,** worse than the Lost Valley and every tangled zone: cracks that run out from where the crown broke, pieces that still hang in the air, houses split and leaning, dead plants.
- What still has a colour means something: the players, enemies, the ways to the jobs, the young tree at the choice.
- **Its guards are deep violet** with a dark outline, so that they stand out from the pale ground. The edge colour still tells which land they came from.

## D73 — What it costs to go down (2026-12-25; in work, waiting for the next playtest)
From the owner's note N219. Replaces the 25 % of D69.
- **Being helped up costs more each time:** 50 %, then 25, 10 and 5 % of the health. After that nobody can help: they are down for good.
- **Alone, or both down: the retry page.** "Try again" goes back to the last checkpoint with the health and echo they had when they came to it. "Continue" from the title does the same.
- Diamonds over the fallen player show how often they can still be helped up; the last one is red. A small dark one means nobody can.
- *Filled in by Claude, for the owner to judge:* down for good lasts until the party reaches the next checkpoint, the partner walks back to the last one, or a boss falls. They then get up with 50 %, and the count begins anew, as it does with a new try. Flasks count like health and echo, after the checkpoint has filled them up to two; that goes for every checkpoint, also Fenlight's beacons and those in Awakening, which only a script sets. Resting again at the same checkpoint never makes what is kept there less. A new try begins with one second in which enemies' blows miss, as after being helped up; attacking ends it.

## D74 — A checkpoint only remembers (2026-12-26; built, waiting for the next playtest)
From the owner's notes N221, N223, N230 and N239. Replaces what D69 to D73 say about flasks at checkpoints.
- **A checkpoint keeps what each has:** health, echo and flasks. It heals nobody and gives nothing. A new try gives exactly that back.
- **Every stage begins with full health, one flask and no echo,** also after Restart. Echo is earned by fighting; the fountain of the first lessons gives the first one.
- **Whoever tries again meets the foes again,** also those beaten before the checkpoint. Bosses that fell, solved riddles and found things stay as they are.
- **Levels and upgrades are never lost,** neither by dying nor by leaving the game. That holds for a stage played again from the list too (before, only finds went back into the journey from there).
- *Filled in by Claude, for the owner to judge:* each guard gives its memory once in a run of a stage, so that nobody grows by dying. A way that a fight opened shuts again if no checkpoint was kept after it. Guards wait until the party has left the checkpoint. Who leaves and joins again gets back what they left with.

## D75 — How hard it is, and what one may change (2026-12-26; built, waiting for the next playtest)
From N222, N224, N225, N233, N236, N246, N259, N261, N268 and N269 to N271.
- **Difficulty** is a setting: as many foes as there are players, as for two, Evil (as for three), Impossible (as for four; bosses take less, rest less and are quicker). D62 still holds: more come one after the other, not all at once. Riddles count the players who are really there.
- **Echoes hit harder** than the blows they repeat.
- **One sign for every blow that can be parried,** the same for foes and bosses.
- **Buttons can be changed.** J and K go forward and back in menus.
- **Two in a menu (N268):** each has a flower in their own colour and moves it alone; the page belongs to both, and whoever clicks first decides where it leads. *Filled in by Claude:* the other's press counts for nothing in the first 0.3 s of a new page. The light behind a flower has its colour (N271). Alone there is the one gold flower (N270).
- **Testing has a list of bosses (N269):** straight to a few steps before the fight, with what lies before it done (`BossStart`). *Filled in by Claude:* nothing of it touches the saved journey: no stage opens, no level is kept.
- **Cheats are set for each player,** the damage they take too. Lucky only turns aside the blow that would kill.

## D76 — The guards died, and the end is told anew (2026-12-26; built, waiting for the next playtest)
From N220, N238, N241, N250, N256, N262, N263, N265 and N266. Changes D70, D71 and the opening of D69.
- **The opening:** the two serve the king without masks. He is murdered, everybody points at them, they put on the masks and flee, the murderer follows, and they die. The world then remembers them.
- **The crown bursts once,** when the murderer puts it on. With the one point he kept he made the lost child again, and it broke into echo. That is why he needs the whole crown.
- **The lantern man is on fewer story pages,** so that nobody grows suspicious too early.
- **He comes as the murderer and becomes the friend** as he draws near.
- **The last boss seems to die after three parts,** then his echo rises with a full bar and two phases of its own. Echoes of beaten bosses help it, one move each.
- **After different choices the loser of the duel dies as an echo,** and only the winner is in the ending. In the duel a parry opens but doesn't hurt; both begin with full health, one flask and full echo.

## D77 — Health is worth something, and help comes when it is needed (2026-12-26; built, waiting for the next playtest)
From N272 to N288. Changes the numbers of D73 and D74, the opening of D76 and the last boss of D71.
- **The first stage begins hurt:** half health and no drink (`Awakening.asset`), for whoever starts the journey there or joins it at the start. Not for a party that goes on from a checkpoint.
- **Enemies leave less health:** a usual one in 10 % of cases (up to 30 % when somebody is nearly down), a heavy one in 40 to 60 %, a boss always; a drink from a heavy one in 15 % (`EchoFlask.asset`). Before it was 35 to 75 %, always, and 35 %.
- **Two settings:** health from enemies (none, little, usual, plenty) and finds in crates (rarely, usual, often, very often).
- **The lantern friend heals** each player 30 at every meeting. *Filled in by Claude:* it heals, it doesn't make the bar longer; whoever isn't hurt keeps what is left of it for when they come back.
- **Whoever fails the dodge or the parry three times in a row** sees its memory again, slower, every time. Whoever hasn't left the spot they woke on after 2.5 s sees how to walk, each player on their own.
- **Whoever the others wait for at the way out** is led there after 4 s: lights hop ahead of them along the way their partner took, an arrow shows where to walk, and the camera turns to them.
- **An echo crystal is only there while somebody has no echo left.** Then it grows, and gives.
- **Keys and pad are never in one row:** keys on the left, what it does in the middle, the pad's buttons on the right. In the controls each player has a side, and nobody can touch the other's.
- **Three journeys** can be kept; the one from before is the first. **The pause menu shows the story so far.**
- **The opening:** the crown's light holds the tangle back. The assassin takes the crown whole; it breaks on his head, and then the tangle comes.
- **The Lantern Keeper** never fights on all fours: a parry or his lantern struck out puts him on one knee, breathing hard; a piece worn away only makes him stagger. (Only at the false end does he still lie on the floor.) His sweeps get faster, some go right round, one, two or three past bosses come the nearer his end is (one fewer against somebody alone), and his stomp falls fast out of a sky without a shadow.

## D78 — Not every blow can be parried, and not every parry opens a boss (2026-12-26; built, waiting for the next playtest)
From the owner's notes N289 to N319. Refines D48, D53, D62 and D77.
- **Three kinds of blows.** A big announced blow of a weapon, claw or horn: a parry staggers the boss and opens it. Quick blows and the early blows of a row: a parry takes the damage away and nothing else, the boss goes on. A charge, a wing, a headbutt, a stomp, a landing: no parry holds it, it has to be dodged.
- **Two signs for it.** Gold splinters run together to a star: parry now (`ParryCue.Show`). Red splinters burst apart, with a low sound: get out of its way (`ParryCue.ShowHeavy`). Never both for one blow, and never a mark on the ground (D49).
- **The parry upgrade** has two steps of 0.015 s (it had three of 0.025 s). An old journey with three steps gets the third choice back.
- **Guests of the Lantern Keeper** do what the real bosses do, one after another, at most two of them at work at once. This replaces "up to three at once" in D77.
- **The lantern man** heals with his lamp only in the Salt Pans and in Fenlight, 15 health; elsewhere his other help is what he gives. This replaces the 30 of D77.
- **The way out** is shown by one small arrow in the player's colour, after a while, and only while they go the wrong way. No lights.
- **Difficulty, health from enemies and finds in crates** are on the page with the cheats. J and K always work in menus.
- **The opening:** the king grows old, his ring fades, and he draws it in by his own decision; the valley stays outside. In the memories between the stages the lost friend is a violet echo.

## D79 — Levels begin at 0, and the first upgrade is a lesson (2026-12-27; built, waiting for the next playtest)
From the owner's notes N323 to N328. Changes the level numbers of D63.
- **The journey begins at level 0.** Each of the six lessons of the first stage gives 10 memory, which together is the first level. There is one choice for every level now, so 15 in all (it was 14). A journey saved before this gets one more choice; one that never got anywhere begins at 0.
- **Mist closes the way into the orchard**, before the first real fight, until everybody there has used their first upgrade. If something is still missing for the level, the gate gives it. *Filled in by Claude:* the place, and that it waits for both players.
- **The buttons flash** until the first choice is made: first the one that opens the three, then the three themselves. After 30 s what is to be chosen glows, on the screen and at the feet. A slow golden pulse without the dark ground was tried (N327); the owner liked this better (N328).
- **Later choices are quiet:** at the player's feet a gold dot slowly grows into a ring and fades out, over and over, and the level has a soft light that breathes slowly.
- **A fight gives the same, however many come.** Where the difficulty or more players bring more enemies, each gives less. Helpers a boss calls give less with every call. Somebody alone in a fight as for two no longer gets 1.8 times as much from each enemy.

## D80 — The stage stats have a button of their own, the D-pad moves nobody, and player 1 chooses the button hints (2026-12-27; built, waiting for the next playtest)
From the owner's notes N336 to N340. Changes the bindings of D6 and D11.
- **Stage stats** can be put on any key or button on the *Controls* page, for the keyboard and for each pad. As made it is I and the left stick pressed in. On the left stick only a click for itself opens them: pressed in while running it does nothing. To put them away any press of the button counts. *Filled in by Claude:* that rule, for N336.
- **The D-pad no longer walks.** Down opens the upgrades, left, up and right choose one; in the menus it goes on as before.
- **Button hints (player 1)** in the settings: *Automatic* (whatever was used last, as before), *Controller* or *Keyboard*. It counts for whoever has the keyboard and a controller; both go on working.
- **A controller plugged in while two play** goes to whoever has only the keyboard. Before, it belonged to nobody.

## D81 — The game opens with its name, and what begins it is player 1's (2026-12-28; built, waiting for the next playtest)
From the owner's notes N341 to N346, N356 and N357. Refines D6.
- **The start page:** only the name of the game over the painting, and "Press … or … to begin" with Enter and A drawn in the sentence, not named. It comes once, when the game is started, not on the way back from a stage. Whoever goes back from the title (Esc, K, B) sees it again and can begin with the other device; two are not taken apart by that. *Filled in by Claude:* both.
- **Enter makes the keyboard player 1, A makes that controller player 1.** What they began with stays theirs: nobody can join with it, on the title or in a stage. Alone they may still use everything that is plugged in.
- **The second player** joins on the title by holding Start on another controller. Where player 1 began with a controller, the keyboard can join as well: hold Enter to join, hold Backspace to leave. A short press of Enter still takes the line one is on. Beside the masks stands "Hold … to join" with the button drawn in it; where both would do, the drawing slowly fades from one to the other, and a button that would do nothing is never shown.
- **The stars** are gone from the corner of the title. How many a journey has stands beside it on the page *Journeys*.
- **One icon at first (N357).** At the bottom of the title stands only player 1's mask. For every other controller that is connected one more comes in beside it, in the colour that player wears, faint until somebody holds Start on it. When the controller goes, so does the mask. There are never more masks than can play, which is four (D83). *Filled in by Claude:* a connected controller doesn't step in by itself, so that somebody alone may leave a second one plugged in.
- **Twelve cloak colours (N356):** Garnet, Mint, Sand, Copper and Pine are new. Violet stays the double's.

## D82 — Bosses attack in rows, Impossible hits harder, and the double glitches (2026-12-28; built, waiting for the next playtest)
From the owner's notes N347 to N355. Refines D48, D62, D75 and D78; replaces one rule of D34 and D35.
- **Rows of attacks.** Every boss strings one to five attacks together and only rests after the last. How often a row has how many depends on the difficulty (`Config/BossChains.asset`): as many foes as players: mostly one or two, never five; Impossible: mostly three to five. Between two attacks there is only a short beat, but each one still gives its own whole warning. The longer the row, the longer the boss is open after it. *Filled in by Claude:* a parry that opens the boss, an interrupted attack and the start of a new part end a row; set pieces stand alone; never the same attack three times running.
- **Damage goes by the difficulty now** (numbers of Evil changed by D83)**:** bosses hit 1.25 times as hard on Evil and 1.5 times on Impossible, and rest 0.7 and 0.5 times as long. Until now no boss hit harder on any difficulty. This changes D75.
- **No star that isn't a sign.** Light bursting out of the double's breast looked like a blow to come. While it is open its picture tears instead: the world remembers it only in pieces.
- **The double's new tricks:** it parries heavy blows and strikes back at once, waits in a stance one can see and hear, holds some cuts back, leaves several echoes for different times, and sends one after a player that goes home when it is parried or dodged for long enough. Numbers: `Config/Double.asset`; description: `docs/design/enemies/old-capital.md`. *Filled in by Claude:* a parried hunter opens the double; no hunter comes while one player is down or in the last part against two, where its other self already fights.
- **The players' echo** begins with the press of the button and is paid for then; it no longer waits for the first move, and pressing again no longer cancels it for free.

## D83 — Up to four players, and two difficulties beyond four (2026-12-28; built, waiting for the next playtest)
From the owner's notes N358 and N359. Extends D6; replaces the levels of D75. What was found, measured and is still open: [FINDINGS.md](gameplay/four-players/FINDINGS.md).
- **One to four play together,** with the keyboard and up to three controllers, or with four controllers. Each holds Start on their own to join, on the title or in a stage; whoever came last can leave. A controller plugged in later goes to whoever has only the keyboard, as before (D80), until somebody holds Start on it. Four cloaks are always four different ones. The menus have two marks: player 3 shares player 1's, player 4 player 2's.
- **Designed for two first.** One and two players find everything as it was. Riddles, several bosses, the last duel and the ending are still made for two; with three or four somebody looks on there. They are gone through one by one.
- **Difficulty goes by players, then beyond them:** *As many as play*, *As for two*, *As for three*, *As for four*, then **Evil** (as for five) and **Impossible** (as for six), whoever plays. The first four only change how many foes come, how much health bosses have and how long their rows are. Evil and Impossible don't add more foes than for four, because that only made fights longer: foes wait less for each other, come sooner and walk faster, and bosses hit harder and rest less. *Filled in by Claude:* the owner's two names stay, without a number beside them; whoever had chosen one keeps it, and finds it harder than before.
- **The double knows everybody:** it has a style from each player, goes for one after the other in somebody else's style, and anybody can hurt it. In the last part it and its echo take turns with all of them. With two nothing changes. *Filled in by Claude.*
- **Nobody is struck while they are held still:** as long as the camera shows them something or leads them, blows pass them by. Until now foes nearby could hit players who couldn't move. *Filled in by Claude.*

## D84 — The last duel is side against side (2026-12-29; tested, awaiting the owner's playtest)
The owner: "the last duel with 4 players should just be a 3 on 1 or 2 on 2 if they disagree" (N365). This changes D63 and D76 for three and four players; one and two stay as they are.
- **Sides:** everybody who chose the throne fights everybody who chose the tree, 3 on 1, 2 on 2, and with three players 2 on 1. A side has lost when all of it are down. Nobody is helped up, and blows of one's own side go right through.
- **Whoever stands alone can win.** *Filled in by Claude.* Both sides have as much life in all: one against three has three lives in one bar. And nobody is struck by two at once: after a blow only whoever struck it reaches that person for the next 0.8 s (`DuelTurn` in `OldCapital.asset`), shown by a ring in the striker's colour.
- **One sees who belongs together.** *Filled in by Claude.* Gold and pointed like a crown at the feet of those for the throne, green like a flower for those for the tree, the same light at the health bars.
- **Who is in the ending:** all who won, also those of them who fell. The losers burst as echoes, one after another. The save knows any set of the four; old saves mean what they meant. The painted pages of the endings have a place for each of the four. *Filled in by Claude.*

## D85 — Three guards stand between the kingdoms (2026-12-29; tested, awaiting the owner's playtest)
The owner: "then work on adding the new areas and draft boss guards to the main game" (N370). The journey has thirteen stages now.
- **Where:** the Drum Captain on the Muster Ground between Highmarch and the Buried Pass, the Cablewright on the Last Span between Ashforge and Fenlight, the Ferry Warden on her ferry between Fenlight and the Lost Valley. *Places proposed by Claude.*
- **None of them gives a piece of the crown** (changed by D99: each keeps a clasp of it)**.** The crown keeps its six; the light of the next piece shows the way on from there. *Filled in by Claude.*
- **Old saves** go on in the stage they stand in, with everything open that was open. *Filled in by Claude.*

## D86 — The players say how fast the comic pages go (2026-12-29; tested, awaiting the owner's playtest)
The owner: "add a setting that adjusts the comic book reading speed" (N374). In the settings: by hand, slow, usual, fast, very fast. By hand, nothing goes on until somebody presses, and the button grows when it is time. Turning a page and how a panel comes in stay as quick as they were. *The steps are Claude's.*

## D87 — With three or four, everybody has a part (2026-12-29; tested, awaiting the owner's playtest)
The owner: "update the riddles for the 3 and 4 player version" and "also update the boss fights" (N361, N364). With one or two players everything stays as it was, but for one thing named below. *How each is done was filled in by Claude.*
- **Riddles ask for as many hands as there are players,** or give the others a job meanwhile: a bell for each at the tide lock, turns at the wreck's bell and the lantern, hands that tire at the valves, the wagon pushed by some while the others keep the snowballs off, a job for each at the mill, a guest for each at the market. Small lights say it: as many as hands are wanted, pale while somebody is missing, in the cloak colour of whoever is there. If only two are on their feet, the rule for two comes back, so nothing gets stuck.
- **Bosses go for whoever was left alone longest,** and for whoever helps somebody up. Their patience counts for each player and not only as a sum, and short openings last a little longer. More health only where it grew for no reason less than elsewhere: the Woodcutter and the Bulwark now follow the same rule as all bosses.
- **For two as well:** by that same rule the Woodcutter and the Bulwark have half as much health again on Evil and Impossible.
- **In the lessons** three misses bring the memory back only for whoever missed.

## D88 — The coast's bells say whose turn it is (2026-12-29; tested, awaiting the owner's playtest)
The owner: "its difficult to recognize you need 2 people to hit the bell at the same time then roll and hit the next" (N363).
- **Every bell waits for one player** and is lit in their cloak colour; light runs from their feet to it. Nobody else's blow makes it answer. *This is new for two players as well.*
- **A ring of light closes round all bells at once;** closed, it is the moment to strike. The first bell struck sends a light over the floor to the others: when it arrives, the time is over.
- **After the first joint stroke** half of the ward breaks off for good, and each player's colour moves to the next bell. With three and four there is a bell for each.

## D89 — Everybody sees their own controller's buttons (2026-12-29; built, not tried with a real PlayStation controller)
The owner: "also add playstation controller support" (N362). Whoever holds a PlayStation controller sees cross, circle, square, triangle, L1, R2, Options and so on, drawn in the game's ink, also beside somebody with an Xbox controller. Its light has the cloak colour. Vibration and light work by cable only, because Unity's input package can't send them through the air. If a program such as Steam shows one controller twice, the copy is dropped. *Filled in by Claude.*

## D90 — Three endings, and nothing gives them away (2026-12-29; tested, awaiting the owner's playtest)
From the owner's notes N366 to N369, N371 to N373 and N379 to N382. They replace what `EndHoldOn` and `EndLetGo` told until now, and the visions before the choice that showed how it would end.
- **Before the choice:** the throne shows the golden ring round the land, as when the king was young, and the friend you lost. The tree shows only the crown in dark earth. Nobody knows what comes of it.
- **The throne:** "only 1 can be king" (D91). They save the city and bring their friend back, and the crown cracks a little. The friend grows old and dies; the king's player presses to bring him back, each time a little less himself, until the crown bursts and a new one of them opens their eyes at the stone. It begins again.
- **The tree:** "the tangled was healing us". It swallows the crown and the land, and the credits begin as after a bad end. Halfway a green shoot breaks through the names, and under the roots the forest is already there.
- **Nobody decides for a minute, "a hundred years":** they argue so long that they turn to stone. As with the tree the tangled comes over everything first and heals it, "and the town can only grow after that", round the statues. From then on the title shows them. *That nothing warns the players and that the hall changes during the minute was filled in by Claude.*
- **Only those who won are in the ending** (N375). After the tree that is the whole side, also those who fell.
- **A hint on the whole way:** a root of the tangled that is cut has a small green core. *Filled in by Claude.*

## D91 — One king (2026-12-29; tested, awaiting the owner's playtest)
The owner: "whoever survived must fight each other to take the crown" (N380). If the throne wins the duel of the sides (D84), or if everybody chose it, those of that side who still stand fight each other, each for themselves, until one is left. This is so for two as well. Alone nobody has to fight.

## D92 — Testing: "Clear next puzzle" (2026-12-29; tested, awaiting the owner's playtest)
The owner: "they can still continue the level without losing progress and teleporting to a boss" (N376). On the testing page of a stage. It does the next unsolved riddle along the way as if they had done it, with its own end; nobody is moved, and it is saved. A new riddle implements `IRiddle`.

## D93 — Yellow glow means: strike this (2026-12-29; tested, awaiting the owner's playtest)
The owner: "it is better to have it glow yellow alternately so they know after they hit one the other glows" (N377), and "in the tutorial you could have a winch by bridge by the river that glows yellow" (N378).
- **Two levers:** exactly the next one glows, and struck, its light runs over to the other. The turn is strict now, the left one first.
- **In Awakening** the middle of the bridge over the brook is missing. A winch with one yellow lever puts it out by a third with each of three blows.
- **Everywhere else** yellow stays for what is struck. What is held shines pale. *Filled in by Claude.*

## D94 — Two places to practise (2026-12-29; tested, awaiting the owner's playtest)
The owner: "I think the combat arena and training grounds could use a spruce up", "just more hills and platforms to jump from", "having an endless combat mode where you just fight enemies and you see how many enemies and bosses you can kill and what wave you get too", "some obstacles for jump hits, for dash attacks, for echo attacks, for parry timing, for dodge timing", "spawning in all kinds of enemies, potentially even different bosses" (N383 to N390).
- **The Combat Arena** is a round ground in the hills, a land of its own. It begins when somebody stands on the stone in its middle. Waves come without an end, every fifth is a boss, and never more than five foes are there at a time (D62). Stones rise and sink between the waves, and the time of the day changes. The page at the end shows the wave, the foes and the bosses; the best of each number of players is kept.
- **The Training Ground** is a valley with a place for every move of the tutorial, a course against the clock, and a ring to which any of 22 foes and 10 bosses can be called.
- **Bosses as guests:** a boss that can be called keeps its own fight, without the riddles and walls of its home. Those whose fight is made of their home stay there.
- **Twin Bells:** "the bell test may just be unnecessary and can be deleted" (N383). It leaves the menu and the game. The room stays in the project, as do the old arena and the old training room, because many tests stand in them. *Filled in by Claude.*

## D95 — Before every boss one can get ready (2026-12-30; built, waiting for the next playtest)
The owner: "its quite difficult to not have a reset that heals you before the boss fight. i think there hsould be some kind of healing or health pot load ups before then. Also i noticed that sometimes the checkpoitn wouldn't store the number of health pots you had" (N392, N393). Changes D74: checkpoints still only remember, but these two things now give.
- **A well before every boss:** a stone bowl with a green light and flasks circling round it, beside the way. As soon as somebody comes to it, everybody is whole and has at least two flasks. Each gets it once in a try; it is remembered at once, so a new try begins like that too. While the boss fights it gives nothing.
- **Between the double and the Lantern Keeper** nobody can get out to it: its light flies in to them.
- **A new try never begins with nothing:** at least half the health and one flask. A flask that lies there only once (from a boss, from the friend, on the bridge) stays with whoever took it, also after a new try. One that an enemy drops doesn't, because the enemy is there again as well.
- The numbers are in `Config/EchoFlask.asset`.

## D96 — One sees that one swings too fast (2026-12-30; built, waiting for the next playtest)
The owner: "there is no indicator that shows that you are swining too fast. that is something that should especially show up in the tutorial and in fights" (N391).
- A press that comes too soon shows an hourglass with a crossed sword beside the player, with a dull sound and a short buzz in the controller. The sign empties until the next press counts. It says when, not only that.
- In the lesson about the chain it comes as well, and there the button on the teaching sign goes down exactly when the next press is right.
- The rule itself is as before: pressing wildly lands only the first blow (`MashLockout`).
- **Hit streak** is the name in the stats for the most blows in a row without being hit (N394).

## D97 — Whoever wants to play, holds a button (2026-12-30; built, waiting for the next playtest)
The owner: "on the menu it should start with only be one player in the game regardless of how many controllers are plugged, the next players can only join and their icon show up only when they hold enter or start button, not just when they are turned on", "the same for the colour selector and such" (N397, N398). Changes D81 (N357), where every connected controller had its icon.
- One mask at first. Another comes, faint, while somebody holds Start or Enter, and is lit when they are in; let go too soon it goes again.
- The settings show a colour for each who has joined, and no others.
- In a stage Enter has to be held as well; until now a tap was enough.

## D98 — Trying things out (2026-12-30; built, waiting for the next playtest)
The owner: "a cheat that just allows 0 cooldown on your attacks", "something that lets you mess around with different upgrades and what differences that they make. and how it looks with no upgrades vs some upgrades vs maxed" (N395, N396).
- **No attack cooldown** is a cheat on the testing page, for each player by themselves: the next blow comes as soon as the last has struck, also in the air, and no press is too soon.
- *(The flowers are gone since D103.)* **In the Training Ground** three flowers stand by the dummies: a bud, one half open, one in full bloom. Whoever strikes one has no upgrades, half of each, or all, and a light in their colour hangs over it. A stone behind them opens a list with each upgrade by itself, what it gives now and what it gives at most.
- Each player tries for themselves. On leaving everybody has again what they came with, and nothing of it reaches the saved journey.

## D99 — The three guards hold the crown together (2026-12-30; built, waiting for the next playtest)
The owner: "with the new bosses joining the game idk if you updated the crown pieces and the story to reflect that" (N399). Changes D85, where the three gave no piece.
- The crown keeps its nine pieces. Each of the three guards keeps a golden clasp that holds two of them together, so that every boss of the journey gives a part of the crown.
- The Drum Captain keeps a red drum over crossed mallets, the Cablewright a cable hook, the Ferry Warden a lantern with an oar. Each rises when the fight is over and is taken like a piece; the way on opens when somebody has it, on the ferry by the ramp. *Filled in by Claude.*
- The crown's page and the crown on the maps show them in the order of the journey. The first pages and the endings are as they were: the crown there has no clasps. *Filled in by Claude.*
- **Old saves:** a guard who was beaten before counts as won, and the way on stays open.

## D100 — Versions (2026-12-30)
The owner left it to Claude how to count: "i want you to decide based on what weve done and what the industry currently uses, how to do the versioning".
- `MAJOR.MINOR.PATCH` (Semantic Versioning), one number for each build that is packed to be shared. New things raise MINOR, repairs alone raise PATCH; MAJOR is for a big release of the whole game or for saves that no longer work. The first zip of 2026-12-28 is 1.0.0. The list stands in `README.md`, the number in `ProjectSettings` and under Settings in the game.

## D101 — No healing before a boss, for whoever wants it hard (2026-12-30; built, waiting for the next playtest)
The owner: "maybe in the cheats theres a setting that says no health refresh at boss checkpoints, or when you select impossibility difficulty then that will also be the case" (N401). Changes D95.
- **"No healing before bosses"** stands on the testing page below "Finds in crates", for everybody, and is saved with the settings. With it the wells stand dry: no health and no flasks, nor does their light come between the double and the Lantern Keeper.
- **With Impossible** it is always so; the row says "On (Impossible)" and can't be changed. What was chosen for the other levels stays.
- It counts at once, also in the middle of a stage.
- A new try still begins with at least half the health and one flask, also with Impossible: without that, every try could be lost before it begins (N393). *Filled in by Claude.*

## D102 — A colour says whose, a picture says what (2026-12-30; built, waiting for the next playtest)
The owner: "for all players even in one and two players, the first hit should light up one light, and the echo hit should light up another light [...] because seeing two colours with 2 players you think that gold is for one player and purple is for the other" (N403).
- **Over each of the bells before the Customs Machine** hang two signs in the colour of its owner's cloak: a sword for their own blow, the echo's diamond for their echo's. Each lights up when its blow strikes, and a ring closes in on it until it has died away. The discs at the gate and the lines on the floor have the same colour.
- **With two players** each has a bell of their own now, as with three and four; until now it didn't matter who struck which. The time for it stays as it was. *Filled in by Claude.*
- **Alone** there is one sign at each bell. It shows which of the two is wanted there: the diamond stands over the bell one has struck first, for that is the one the echo strikes again. *Filled in by Claude.*
- **The gate with two discs** in the tutorial and the one in the Training Ground show the same two signs. Their discs are pale instead of violet and golden, and ring in the colour of whoever struck them. *Filled in by Claude.*

## D103 — The upgrade stone and the bows of the Training Ground (2026-12-30; built, waiting for the next playtest)
The owner: "just do none, some, all, or custom on the rock [...] custom shouldn't be set to all automatically", "the arrows keep going off with a loud sound. they keep shooting even when you are not close" (N404, N405). Changes D98.
- **The three flowers are gone.** The list on the stone begins with None, Some, All and Custom.
- **Custom** is each player's own mixture. Only a change to a single upgrade alters it, and it is still there after a look at the other three. It begins with what they came with; whoever came with everything begins with nothing. *Filled in by Claude.*
- **The bows** shoot only while somebody is in their lane or within two metres of it, and are less than half as loud.

## D104 — Echoes that count (2026-12-31; built, waiting for the next playtest)
The owner: "right now it seems like they are too slow and attack nothing or only show up useful in the hounds fight, they also do little damage to bosses so it seems like they are kind of pointless right now", "maybe you can use multiple echoes at once as well", "The echoes delay is maybe too long, maybe in cheats we can set echo delay", "maybe we could use an echo to attack our sword or push us giving us more momentum for an attack, or more movement tech" (N417, N418, N419, N425, N427). Changes D34 and N354.
- **Sooner.** Away from foes an echo still records its full two seconds, because riddles count on them. Once a blow has struck a foe the recording ends after 1.4 s, or 0.35 s after the last blow. The pause before the replay is 0.05 s instead of 0.2.
- **It goes after its foe.** An echo with blows in it dashes to a foe within 9 m of where they were struck, strikes there, and is a quarter faster. If one of its blows met a bell, a disc or anything else that isn't fought, it repeats exactly that, in that place.
- **Shields and bait.** A blow that only met a shield doesn't end the recording: there is time to go round, and the echo strikes from behind. An echo a boss has taken for a player goes after nobody and stays where it is.
- **Several at once.** Up to three echoes of one player can be out; a new one no longer replaces the last. Three charges instead of two (up to five with upgrades).
- **Harder.** 1.5 times the sword's damage on ordinary enemies (it was 1.25), 2 times on bosses, 3 times when a living player has just struck the same boss.
- **Ready for every boss.** The well before a boss fills every echo, as well as health and flasks; on Impossible it stands dry, as before.
- **Echoes open bosses.** Each blow of an echo leaves splinters of violet light that circle the boss. With enough of them (6 alone, 8 to 9 for two) it stands open. Swords leave none. A boss's own violet echo can only be broken by a player's echo.
- **An echo lends a hand** when its button is pressed in the middle of a move. It costs a third or two thirds of a charge:

| While | What the echo does | Costs |
|---|---|---|
| in the air | pushes you on, once for each jump | 1 of 3 |
| rolling | stays behind and takes the blow for you, and you roll on; free if it really took one | 1 of 3 |
| raising a heavy | strikes your blade: fully charged at once, and it goes 2.6 m further | 2 of 3 |
| parrying, or just after one that caught nothing | holds its own blade up for 1.5 s and parries the next blow for you | 2 of 3 |

- **Locked until the Tangled Mile** (N431, "Maybe these echo moves you don't unlock until the tutorial mid story area"). In the stages before it none of the four works: the button plants an echo as always. On the Tangled Mile each opens at its own lesson, for everybody, and from Ashforge on all are open. It goes by the stage, so an earlier one played again is as it was built, without the longer jump. In the Training Ground, where boards for all four stand, and in the arenas they are open.
- A push carries a jump up to 8 m far and 2.3 m high. Gates behind bosses are 6.2 m high for it, Ashforge's way out waits for its boss, and nothing pushes over Ashforge's slag before the crusts hold, because its riddle is the way across.
- **Testing:** "Echo delay" on the cheats page sets the time from the press to the echo, from 0.25 to 3 s, for each player.
- *Which moves, what they cost and all numbers were chosen by Claude.*

## D105 — Whoever falls lies near the edge (2026-12-31; built, waiting for the next playtest)
The owner: "falling off the edge for an instant kill should respawn near the edge the fell off, not the last checkpoint as it's too annoying to go all the way back for a fallen comrade" (N423). Changes D73 for two and more players.
- With a partner on their feet they lie where they last stood firmly. Only where nobody can stand there any more it is the checkpoint, as before.
- When the partner reaches the next checkpoint, they are brought along to it, as before.

## D106 — Bosses have more health from the start (2026-12-31; built, waiting for the next playtest)
The owner: "the boss health doesn't scale", then "Instead of boss health scaling with upgrades shouldn't it just by default be higher?" (N408, N426).
- Health never looks at upgrades: a well-built party is meant to feel stronger.
- Every boss has more than in 1.4.0, and the later in the journey the more: 1.25 times for the Hounds, about 1.4 for the Customs Machine and the Mirror Ray, 1.65 for the Stag and the Drum Captain, 1.75 to 1.85 from the Clockhorn Ram on. Alone a little less is added than for two.
- It is meant for echoes that now strike twice as hard and open bosses (D104). A fight should take two skilled players two to three minutes, and its later parts should be seen.
- *All factors were chosen by Claude.*

## D107 — Bosses have echoes, and an echo answers an echo (2026-12-31; built, waiting for the next playtest)
The owner: "the ram [...] its echo never showed up in the fight", "No echoes showed up. It would also be cool if these echoes would coordinate at times", "echoes could serve a greater purpose" (N411, N412, N414).
- The Stag, the Drum Captain, the Ram, the Pangolin, the Ferry Warden, the double and the Lantern Keeper each have an echo of their own from the second part of the fight on at the latest, and it is sure to come: it repeats only what its boss has really done in this fight.
- Boss and echo work together (two sides, two ends of a deck, blow for blow in a duet), and never strike the same player at the same moment.
- A parry or a player's echo breaks it. Echoes that strike a boss fill a strain on it; once it is full the boss is torn open.
- Every blow hits where and when it is seen to, whatever the move (N406): measured on the animation, not guessed.
- *How each of them does it was chosen by Claude.*

## D108 — The Cablewright hangs from its cables until they are struck loose (2026-12-31; built, waiting for the next playtest)
The owner: "Could add stuff where you need to interact with his cables to force him out of an invulnerable state" (N413).
- As each new part of the fight begins it hauls itself up between cables where no blade reaches it, and fights from there.
- Each end can be struck loose for a moment, by a sword or an echo. Once all are loose together it falls and lies wide open. Whoever can't manage it finds it easier after a while.

## D109 — The Drum Captain fights before full stands (2026-12-31; built, waiting for the next playtest)
The owner: "He should have a stadium filled with people cheering him on and loud colles music, and more diverse attack, we could have wind, and snowballs" (N410).
- Stands full of people who cheer, clap, stand up and throw snowballs, and a march of its own that follows the fight.
- The people are how the Drum Captain remembers them, not living ones.

## D110 — No picture gives away who waits next; the king and his guards (2026-12-31; built, waiting for the next playtest)
The owner: "I don't like how the in between stage stories just expose the next boss, it's better to be a surprise", "we can highlight their relation to the king", "a short live cutscene before a boss as if the boss notices us" (N420, N421, N422).
- No page between two stages shows the next guard. What the pages show instead is D112.
- The first time a boss is met there is a short live scene: it notices the party. It can be skipped, and a retry doesn't show it again.
- *Every tie between the king and a guard was invented by Claude.* Change any of them freely.

## D111 — The Tangled Mile: the echo moves are learned there, and a race opens the way on (2026-12-31; built, waiting for the next playtest)
The owner: "Maybe there can be a tangled area halfway through the game? That has a tutorial for the new moves, then some enemies, and an obstacle course with a timer and you have to hit a certain time in order to proceed, but you can go for a record time like there can be gold, silver, and bronze times or medals if you are facing a partner and there can be the trinkets there as well" (N429), and "Maybe these echo moves you don't unlock until the tutorial mid story area" (N431).
- A stage of its own between the Buried Pass and Ashforge, without a boss. Design: [tangled-mile/DESIGN.md](gameplay/tangled-mile/DESIGN.md).
- **The four echo moves are locked until then.** Each is given at its own lesson there (push, dodge, strike, guard) and works from then on, in every stage. The plain echo that repeats what somebody did is there from the start, as before.
- **The course against the clock.** Bronze opens the way on for everybody as soon as one of the party has it. Silver and gold are only for the record. After three runs that missed bronze its time grows by 8 % with every further one, up to 40 %, so nobody is stuck for good.
- The best time and medal are kept with the game. Against a partner the first at the bell gets the mark.
- Five courier seals to find, none of them on the shortest line.
- *Filled in by Claude:* the place and its story (the old king's couriers), the medal times, where the seals are.

## D112 — The pages between the stages tell one story (2026-12-31; being drawn, waiting for the next playtest)
The owner: "Why are the after beating a boss comics only 1 page still? And they don't contribute to the story much on top of just showing an interaction between the king and the boss? Do you think the story from all the panels right now is clear? Do you think that the in between comics add anything to the story?" (N432). Claude's answer was no, not in the middle; the owner then said to go on with redrawing them as one connected story.
- **Three pages after each boss** (two after the Muster Ground and the Tangled Mile's way on, where no boss fell): the guard comes to themselves, what they remember, and what you two do with it. Each comic ends on the land that comes next, without its guard.
- **Every comic adds one piece of the same night:** what the king ordered, what the guards did, and what became of the lost one. Whoever has seen them all knows the whole story before the last boss. The plan, picture by picture: [story-between.md](design/story-between.md).
- No words, as everywhere (D64). The lost one is always known by the kite.
- *What each guard did that night was invented by Claude.* Change any of it freely.

## Undecided — do not implement
Progression beyond D63, stamina, cooldowns, perfect dodges, weapons beyond the sword, classes, story beyond D25 and D63 (names, script), visual direction beyond the player (D27) and the pieces in D42 to D44, dynamic split-screen.
