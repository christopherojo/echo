# Where the game can go next (2026-12-27)

Answers to the owner's notes N331 to N335. **Proposals, nothing here is decided or built.** What the owner picks goes into `docs/DECISIONS.md`.
Facts come from the code, configs and earlier notes; nobody played for this. Efforts are estimates.

## Recommended order

| | What | Notes | Effort | Why now |
|---|---|---|---|---|
| 1 | **The sent echo**, first in the training ground behind a testing switch | N333 | medium | The echo is the game's own idea, and after Saltcoast's lock no riddle needs it |
| 2 | **A sharper Impossible** | N331, N332 | small to medium | Today it mostly makes fights longer |
| 3 | **The leaping crown piece** | N335 | small | Rivalry while playing, not only on the stats page |
| 4 | **The map after the stats**, with finds that are remembered | N334 | medium | A reason to go back; most parts exist |
| 5 | **The mail run** in Highmarch | N335 | medium | The stage with one riddle and no boss; uses the echo for two |
| 6 | **Stand in your own memory**, five short scenes | N335 | medium | The lost friend is missing from the middle stages. Needs the owner's yes: it is story |

Four players (N331) are tried out on their own branch, `docs/gameplay/four-players/FINDINGS.md` there.

## 1. Harder without being tedious (N331, N332)

**What Impossible did for two players until 2026-12-28** (since then D82 and D83 hold: it is as for six, denser instead of longer, and bosses hit 1.5 times as hard)**:** as many attack at once as on "for two", as many stand at once (4, or 5 in a few places), but twice as many come in all. Bosses have half as much health again, take three quarters of a blow, rest less (0.65) and are quicker (1.15).

| With today's rule | For two | For four (Impossible today) | For six |
|---|---|---|---|
| A usual post, foes in all | 5 | 10 | 15 |
| Standing at once | 4 | 4 | 4 |
| Blows a boss needs, against "for two" | 1 | 2 | 2.67 |

So only raising the number to six makes everything longer. It would also triple the chances of healing, because healing is not shared out as experience is. The best hint is in the owner's own notes: the two Hounds became "a good difficulty" (N313) after they got *less* health and better attacks.

**Proposed rule: six means pressure, not bodies.** Starting values, untested:

| | One player | Two players |
|---|---|---|
| Foes in all | 1.5 times "for two" (5 becomes 8) | the same |
| Standing at once | 3 | 4 (5 where the place is made for it) |
| Between two attack turns | as for two | 0.6 of it |
| Boss health | 1.25 times "for two" | 1.5 times |
| A boss takes | the whole blow | the whole blow |
| Boss rest / speed | 0.65 / 1.15 | 0.5 / 1.15 |

The shortest warning before a blow stays 0.45 s. *Owner's choice:* N233 asked that bosses take less damage; this drops that.

**More ways, best first:** bosses use their later tricks from the start (Impossible); foes who work in pairs, one covering the shooter (everybody, tighter on Impossible); held and second blows for ordinary foes in the late stages, so that parrying by rhythm fails (N147, N314); healing follows the fight and not the number of foes (everybody); a second try without the extra foes (Evil, Impossible); one foe from another stage in a post (Impossible); optional trials at a bell, such as "no flask" (everybody, large).

**Stop:** more foes in reserve as difficulty, health and resistance on top of each other, shorter warnings.

## 2. A new ability, or abilities that come later (N333)

**The sent echo (recommended).** Hold the echo button while recording, and the echo stands and waits. Any blade that strikes it sends it off that way, a light blow near, a heavy one far; there it lands its recorded blow.
- *Fights:* your partner bats your charged heavy into a boss's flank. Alone, you send your own.
- *Riddles:* ring a bell or break a bar across a gap.
- *Why:* N222 said that the 2 s wait makes echoes feel useless. Here somebody chooses the moment. No new button.
- *So that it doesn't beat everything (D48):* one charge, one use, a straight line, stops at the first solid thing, no bonus, shut armour still rings. Then one test that uses only this against every boss.

**Others:** *In step*, both echoes land in the same beat and the blow falls once more (small). *Shoulders*, spring high off a standing echo (small to write, large to check for short cuts). *Change places* with your echo while it replays (medium to large; an escape from everything). *The kept blow*, give a parried blow back (large).

**Holding abilities back:** the basics must stay from the start, because Awakening's gates need them. Four moves could wait for the stage that already has a door for them: leaping cut (War Front), leaping heavy (Salt Pans), rolling cut (Greenwood), rolling lunge (Highmarch). Cheap, but a small gain for a pair that knows these moves, and the first three stages lose something without the rolling cut. Better: the new ability comes with a stage of its own, Ashforge, whose ladle and rolling Pangolin already teach "strike it and it runs".

## 3. The map after the stats (N334)

After the stats both see the map with the stages they have beaten. "Go on" is chosen already, so the journey costs one press more at most. Both must agree.
- **There already:** a clean painting of the map with all places, a picture for each boss, stars, menus for two pads, and rules by which a stage played again leaves the journey alone.
- **To do:** the page itself, the order of leaving and saving in both directions, loading only after the choice.
- **First fix:** a stage visited again starts at 0 of its finds and doesn't show which are missing.
- **Traps:** a wrong order of saving would move the journey back; a stage from the list leads on to the next stage and never back to the journey; the map would come twice in a row, here and on the story page; after the ending there is no "Continue", so the map needs its own way in there.
- **Later:** best times and marks for difficulty.

## 4. Riddles, fights, adventure, rivalry, story and art (N335)

**Repeats today:** "one of you at each of two things" (War Front, Salt Pans, Highmarch, Fenlight, the Guard-lord's bells); "one holds, the other crosses" (Ashforge, Lost Valley). **Flattest:** Highmarch, the Buried Pass before the wagon, Greenwood's treetops.

| Idea | Where | What the two do | Alone | Effort |
|---|---|---|---|---|
| **The mail run** | Highmarch | A parcel slides along a rail and needs a blow at four posts: two from you, two from your echoes | two posts, one echo | medium |
| **Shadow play** | Fenlight | One moves the flame, one stands before a paper wall until the shadow fits | set the lantern down | large |
| **Lift the banner** | War Front | Who carries it can't strike, but the armies charge where they look; the other guards them | plant it, it keeps its direction | medium |
| **The morning begins again** | Lost Valley | The same twelve seconds again and again, with your last rounds fighting beside you | more rounds | large, risky |
| **The sea goes out** | Salt Pans | A drowned street lies bare; the further out, the better the find, until the water returns | more time | medium |
| **Above and below** | Greenwood | One in the treetops, one on the ground, each opens the other's way | first below, then above | medium |
| **Snowball game** | Buried Pass | Drive a growing snowball between two stones, first to three | a tame Ramkin plays | medium |
| **The leaping crown piece** | after bosses | It bounces three times, and you race for it | it comes to you | small |
| **Stand in your own memory** | Salt Pans to Ashforge | The lost friend flickers beside two empty outlines in your colours; step in, and the scene plays round you | a violet figure fills the other | medium |
| **Out of the picture** | every stage | The last comic panel becomes the stage, ink first, then colour spreads from your steps | the same | medium |

## Sources
Difficulty: [Attack turns in Kingdoms of Amalur, Game AI Pro ch. 28](http://www.gameaipro.com/GameAIPro/GameAIPro_Chapter28_Beyond_the_Kung-Fu_Circle_A_Flexible_System_for_Managing_NPC_Attacks.pdf) ·
[Odallus: a harder mode without more health](https://gamedeveloper.com/design/retooling-i-odallus-the-dark-call-i-for-its-new-veteran-mode) ·
[Co-op in Full Metal Furies](https://www.gamedeveloper.com/game-platforms/making-a-better-single-player-and-co-op-experience) ·
[Designing hard modes](https://www.gamedeveloper.com/design/difficulty-is-difficult-designing-for-hard-modes-in-games)
Abilities: [Hayashida on teaching by levels](https://www.gamedeveloper.com/design/the-structure-of-fun-learning-from-i-super-mario-3d-land-i-s-director) ·
[Items for one dungeon only](https://www.gamedeveloper.com/design/how-i-breath-of-the-wild-i-solved-i-the-legend-of-zelda-i-s-situational-item-problem) ·
[Echoes of Wisdom's makers](https://www.nintendo.com/sg/interview/bdge/02.html)
Co-op, rivalry, story: [We Were Here](https://news.xbox.com/en-us/2023/01/31/co-op-puzzle-design-for-we-were-here-forever/) ·
[Portal 2](https://gamedeveloper.com/design/synthesizing-i-portal-2-i-) ·
[Super Mario 3D World](https://iwataasks.nintendo.com/interviews/wiiu/super-mario-3d-world/0/4) ·
[Harvey Smith on telling by places](https://niemanstoryboard.org/2011/01/14/harvey-smith-on-environmental-storytelling-and-embedding-narrative/)
Read as articles, most of them through automatic summaries. For feel only, nothing is taken over.
