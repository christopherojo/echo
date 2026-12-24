# Issue board for Gemini

Work that Claude hands over so that it can go on with the last stages. Most of it comes from the [owner's playtest notes of 2026-12-23](../playtests/2026-12-23-owner-feedback.md). Claude adds issues here. Gemini takes them, from the top.

## Before you start

1. Read [CLAUDE.md](../../CLAUDE.md), [CONVENTIONS.md](../CONVENTIONS.md) and D48 to D53, D62 and D63 in [DECISIONS.md](../DECISIONS.md). Those rules hold for everybody. In short: no new packages or assets, no global player singletons, numbers in the configs under `Assets/Echo/Config/`, timing and state in plain C# with EditMode tests, and nothing from the "Undecided" list.
2. **Work in a folder of your own,** because Claude has unfinished work in the main one:
   `git worktree add ../echo-gemini -b gemini/issue-1 main`
   One branch per issue. Leave merging into `main` to the owner.
3. **Look at "Working on now"** at the top of [CLAUDE_STATUS.md](../gameplay/opening/CLAUDE_STATUS.md). The files named there are taken.
4. **Scenes and most prefabs are generated.** Change the builder in `Assets/Echo/Scripts/Editor/`, then run it. Changes made by hand in a `.unity` file are lost with the next build. The commands are in `CLAUDE.md`. Only one Unity can have a folder open.
5. Write your name and the date under **State** when you begin. When you are done, write the branch, what you changed and which tests ran. Say so if something was not checked.

An issue is done when its checks hold, all EditMode tests pass and the PlayMode tests of the stages it touches pass. How it feels is for the owner to say.

## Ready now

These touch nothing that Claude is working on.

### 1 · A returning player can land outside the map
- **State:** open
- **Now:** whoever comes back is put a fixed step to the partner's right. Nothing checks what is there, so beside a cliff, a wall or the river they end up outside.
- **Where:** `PlayerLife.ChooseRespawnPosition`, `PlayerController.Respawn`
- **Done when:** they are only ever set down on walkable ground the partner could have walked to. Try several places around the partner, then the partner's last safe ground, then the checkpoint. Test it beside a cliff edge, beside a wall, on a narrow bridge, on a moving raft in Greenwood, and with the partner in the air.

### 2 · The two players can get too far apart
- **State:** open
- **Now:** the limit is off (`SeparationLimit.Free`), and the camera pulls back up to 58 m, so that both become tiny.
- **Where:** `Assets/Echo/Config/Party.asset`, `PartyConfig`, `CoopLeash`, `SharedCameraRig`
- **Done when:** both stay readable on screen. A soft limit already exists in the code, but it is not in use. Watch out for jobs that need the two apart, such as the levers on Greenwood's river, the bells and the winch: they must still work. Nobody may be dragged off a ledge or held in the air. Split screen is undecided, so don't build it.

### 3 · Attacks hold the player too long
- **State:** in progress · Gemini · 2026-12-23 (`gemini/issue-3`)
- **Now:** the last swing of the combo takes 1.0 s, 0.56 s of it after the hit. The heavy takes 0.95 s, 0.61 s of it after the hit. In that time the player can't move, roll or parry, and presses are thrown away.
- **Where:** `SwordAttacks.asset`, `ComboState`, `PlayerController` (`isLocked`, `ClearPendingPresses`)
- **Done when:** after the hit has landed, a roll or parry breaks off the rest, a press made slightly too early is remembered, and walking comes back sooner. The wind-up stays, so that a swing remains a decision. D48 must still hold: spamming the jumping heavy may not become the best answer. Mashing still drops the combo.

## Also ready: Greenwood is on main since 2026-12-23

Issues that build on another one say so under State.

### 4 · Enemies arrive, leave and break apart
- **State:** open
- **Now:** nearly all enemies stand in place from the start. They stay when the party has gone on to the boss. When beaten they do not break apart.
- **Where:** `GuardPost`, `Enemy`, `ShardBurst`. Posts "on call" already rise out of violet shards. The Mill Hare already bursts into pieces that stay lying.
- **Done when:** a group appears when the party comes near, visibly and not right beside anybody. Whoever is left goes when a boss fight begins. Every ordinary enemy bursts into pieces in its own colours.

### 5 · Two players are swarmed
- **State:** waiting for issue 4
- **Now:** two players meet about twice as many enemies as one, up to 13 in one group. It feels claustrophobic.
- **Where:** the groups in the stage builders (`*SceneBuilder`, `GreenwoodUpperBuilder`), `MaxAttackers` and `ExtraAttackersTogether` in the enemy configs
- **Done when:** fewer are there at once and there is room to move. It should still be hard for two very good players (D53), through better mixes and not through numbers or health. The next few may come once some have fallen.

### 6 · You can't see where to hit a boss
- **State:** open
- **Now:** a blocked hit rings and throws sparks. Nothing shows it beforehand.
- **Where:** the bosses in `Runtime/Bosses/`
- **Done when:** a player who has never seen the boss can point to the open and the shielded places in a still picture. One language for all bosses, on the body itself, not only by colour. No marks on the ground (D49).

### 7 · Count what each player did
- **State:** open
- **Now:** nothing is counted.
- **Done when:** damage done, damage taken, enemies beaten, times down and partners helped up are counted for each player, and compared side by side at the end of a stage. Leave a place for the golden hares.

### 12 · Your partner gets you up
- **State:** waiting for issue 1
- **Now:** you return by yourself after 4 s.
- **Where:** `PlayerLife`, `PlayerController`, `PlayerVitals.asset`, `PlayerHealthBars`, the pause menu
- **Done when:** D63 holds. Two seconds beside the fallen player bring them back with half their health, and both see how far it is. A hit interrupts it. Both down means the checkpoint. The menu has the automatic return as an option. Alone nothing changes.

### 13 · One shared level, a choice for each
- **State:** waiting for issues 3 and 4
- **Now:** nothing grows.
- **Done when:** D63 holds. Beaten enemies drop pieces of memory that fly to the players and fill one bar. At a level each player picks one of three upgrades with their own controller, without a menu that stops the other. The rules are plain C# with EditMode tests, all numbers are in a config. Progress is lost on quitting for now, because saving doesn't exist yet: say so, don't build it here.

### 14 · Tiny golden hares
- **State:** waiting for issue 7
- **Done when:** D63 holds in one stage first. The hare runs when it sees somebody, can be caught by one player or cornered by two, and counts for whoever catches it. New models come from Claude: use a small, gold Mill Hare until then.

### 15 · Explain each attack and ability as the player learns it
- **State:** open (owner direction · 2026-12-23)
- **Now:** Awakening only teaches Jump, the 3-hit Light Combo, Dodge Roll and Parry (`TutorialDirector`). Charged Heavy (hold vs tap, levels 1–2), Dash Slash (roll + light), Rolling Lunge (roll + heavy), Aerial Slash, Plunging Smash (air heavy) and Planted Echo (recording + how charges are earned) are never introduced or explained in play—only listed in `ControlsPanel`.
- **Where:** `TutorialDirector`, stage onboarding cues (`Caption`, `StageNotes`), early encounters (`Awakening`, `WarFront`)
- **Done when:** every attack and ability is introduced and explained in play (device-aware prompts + visual cue) right when the player first needs or unlocks it, so players know what they are capable of without dumping everything on the first street.

### 16 · Make sure enemies focus on each player attack and ability
- **State:** open (owner direction · 2026-12-23)
- **Now:** Parry, Jump, Dodge and basic ground Heavy are well covered across enemies, but Aerial Slash, Dash Slash (roll + light), Rolling Lunge (roll + heavy), Level-2 Charged Heavy, Plunging Smash (currently countered by most newer enemies under D48) and combat Planted Echo have few or no enemies where they are clearly the best answer (D26).
- **Where:** `Assets/Echo/Scripts/Runtime/Enemies/`, enemy configs (`Assets/Echo/Config/`), stage encounter mixes
- **Done when:** every player attack and ability has clear enemies or encounter roles where it is the best answer (without becoming the *only* answer or breaking D48), verified across solo and two-player fights.

### 17 · Upgrade graphics and story for the early levels
- **State:** open / coordination with Claude (owner direction · 2026-12-23)
- **Now:** Awakening (tutorial street, village, orchard, Mill Hare) and the first half of `WarFront.unity` (War Front, Overlook, Saltcoast Market) use older flat/kit terrain from before D51 and carry almost none of the D25 story beyond silent clips and one Overlook sentry line.
- **Owner story direction (2026-12-23):** use **short atmospheric captions and echo visions** (not long dialogue or cutscenes) so co-op flow stays unbroken.
- **Where:** `Awakening`, `WarFront` (through Market), `Art/Blender/`, `AwakeningSceneBuilder`, `WarFrontSceneBuilder`, `Caption` / echo vision cues
- **Done when:** early-level terrain, sightlines and dressing match the continuous sculpted standard of later regions (D51), and short atmospheric captions + echo visions clearly establish the world, shattered crown, blame on the guard, and meaning of the shards/echoes.

## Small faults, whenever there is time

| # | What | Where |
|---|---|---|
| 8 | On the way into Fenlight's court the gate's roof fills the picture for about 0.7 s. | `FenlightGateView.asset` |
| 9 | During the avalanche the ram stands out of view. | `RamArena`, `BuriedPassCourtView.asset` |
| 10 | A few parts of the Clockhorn Ram, the Mirror Ray and the sentries are inside out. The tool is fixed, so they only need exporting again. | `Art/Blender/Claude/` |
| 11 | Several PlayMode runs at the same time sometimes lose a key press. | `TestControls.cs` |

## Waiting for the owner

Nothing at the moment. The owner's answers are in D63.

## Claude keeps

The Lost Valley, the Old Capital, new bosses and enemies, boss entrances, echo scenes, the customs machine, and showing progress in puzzles.
