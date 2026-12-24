# Owner's playtest notes, 2026-12-23

Two players, several stages. The rules that follow from this are D62 in [DECISIONS.md](../DECISIONS.md). **Nothing here is built yet.** The column "In the code" says what was found behind a note on the same day, so that nobody has to look for it again.

| # | What the owner noticed or wants | In the code | Kind |
|---|---|---|---|
| 1 | **Two-player mode swarms you** and feels claustrophobic. | Groups were doubled for two (D53): Ashforge 34 → 71 enemies, Buried Pass 16 → 37, Fenlight 31 → 66, Greenwood 15 → 43, Highmarch 35 → 68, salt pans 39 → 89. The biggest single groups have 13 (Highmarch) and 9 (Buried Pass). | Change |
| 2 | **Attacks feel sluggish.** After a combo or a heavy you just stand there for a second and take damage. | The combo's last swing lasts 1.0 s, of which 0.56 s come after the hit. The heavy lasts 0.95 s, with 0.61 s after the hit. In all that time you can neither move, roll nor parry, and presses made then are thrown away (`PlayerController`, `SwordAttacks.asset`). | Change |
| 3 | **Boss health bars are quite large.** | For two: Ram 1260, Pangolin 1360, Heron 1160, Stag 1300. The sword's damage never grows: 10, 12, 20. | Change |
| 4 | **Maybe beating all enemies levels you up:** damage, echo length, charges, health, attack speed. Maybe they drop experience. | Nothing of the kind exists. | Decided in D63 |
| 5 | **Enemies should spawn in,** not already stand there when you walk in. They should go away if you reach the boss first. | `GuardPost` places everybody when the stage starts. Only posts "on call" rise out of violet shards, 20 of the 74 in these six stages. | Change |
| 6 | **All enemies should break into pieces,** like the rabbit boss. | The Mill Hare bursts into stone and brass that stays lying (`MillHare`, `ShardBurst` with `settle`). | Change |
| 7 | **Every boss should make an entrance,** by appearing or with an animation. | They wait in place and wake up. | Change |
| 8 | **Maybe cutscenes.** | None exist. | Decided in D63 |
| 9 | **Puzzles and quests should show progress as it happens,** not only say when something is finished. You can't tell whether what you did changed anything. | Most jobs answer with a line of text (`StageNotes`). | Change |
| 10 | **Some respawns put you outside the map.** | Found: a returning player is set down a fixed step to the partner's right, and nothing checks for ground or a wall there (`PlayerLife.ChooseRespawnPosition`). | Bug, [issue 1](../issues/README.md) |
| 11 | **At some point an option to revive your teammate,** instead of the return after a set time. | You return after 4 s beside the partner. | Decided in D63 |
| 12 | **Compare the two players:** damage done, damage taken, enemies beaten, experience, easter eggs and so on, as a contest for who carried. | Nothing is counted. | Later |
| 13 | **On many bosses you can't tell where to hit** and what is shielded. | A blocked hit rings and throws sparks, but nothing shows it beforehand. | Change |
| 14 | **The Saltcoast shield guy needs to be better.** Taken to mean the customs machine. | It knows one attack, the shield bash, every time after a 0.7 s pause. | Change |
| 15 | **All bosses should feel unique.** Mix up the attacks, look for inspiration if needed. The same goes for the enemies. | Many bosses share the pattern charge, get stuck, be open (Hare, Ram, Stag). | Rule from now on |
| 16 | **The camera lets you get too far apart.** | There is no limit (`SeparationLimit.Free`), and the camera pulls back up to 58 m. | Change, [issue 2](../issues/README.md) |

## In which order

Claude finishes Greenwood and begins the last stages first, as the owner asked. New stages follow D62 from the start. Gemini works on the notes themselves, from the [issue board](../issues/README.md). The **proposed** order:

1. Attacks (2), because every fight depends on them, with the two faults in respawning and the camera (10, 16). Health and crowds can only be judged afterwards.
2. Crowds, arriving and breaking apart (1, 5, 6). They are all in the same two classes.
3. Where to hit (13) and boss health (3).
4. Visible progress (9), stage by stage.
5. Entrances (7), and the customs machine (14).

## Answered by the owner the same day

Levelling, reviving, easter eggs and cutscenes are decided in D63. One thing is still taken for granted: that the "shield guy" (14) is the customs machine.
