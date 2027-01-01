# The last fight: the Lantern Keeper and his echo

After the owner's notes N200 to N206, N211 to N215, N241, N257, N258, N260, N262, N263 and D71. The third round is built, not yet run in Unity, played or measured. Numbers: `Assets/Echo/Config/LanternKeeper.asset`
(the class `LanternKeeperConfig` has the defaults). It replaces the Keeper's half of `enemies/old-capital.md` wherever the two differ.

**The idea:** he can't let go. Whenever they have beaten a part of him he takes more out of the crown instead, until what he has taken no longer
needs him. It looks as if he had been beaten and were dead; then his own echo tears itself out, kicks him aside and fights on alone.

## One rule from beginning to end
- Every blow that reaches him moves the bar. While his light burns 0.4 of it counts (`ShutShare`, before N260 a quarter); while it is out he is open and 1.4 times of it counts.
- **His bar** is one pull of the brush with two marks: three parts, and nothing says that there is more. It runs empty with the third one and goes. When his echo stands there it comes back and fills up to full, with one mark at half. Eight pieces of health, two in each part, at most one for each opening.
- **Nobody who is down is a target** (N257), in no part and in no move. Whoever goes down in the middle of one is left at that moment: he turns to the other, or ends it. No lamp, no hands, no hooks for both, no chain, no echoes of their own begin while one of two is down, burning lamps go out, and his pauses are 0.7 s longer.
- **The gold star tells the truth** (N258): it shows only for a blow that will reach that player, and counts down to that very moment (`ParryCue`, on the clock of `BossNumbers`). What can be parried: the lantern, the prod, hooks and cuts, the flail, the king's leap, the long chain, their own echoes, and of the beaten bosses the Guard-lord and the hound.
- **Difficulty** (`BossNumbers`, `Difficulty`): strength, patience, pauses, lamps and company go by how many he is meant for; the chain, both hooks and their own echoes by who is really there and on their feet. So "as for two" can be won alone. Three and four: a quarter more health each, never more than one more foe at a time.
- At the end of a part he draws from the crown: light runs to him from the lamps and the rim, the hall shakes, a little grit falls, the lamps gutter. The light running to him is the thing to look at. It hurts nobody, and he loses and wins nothing in it. Then he is larger: his reach, his body and the camera's distance go with him.
- Whoever loses begins the whole fight again, at its beginning (N215). With the testing switch `TestingCheats.KeepBossProgress` on, it goes on at the beginning of the part they had reached. The hollow double keeps the same rule.
- He turns into an echo step by step: from the second part on he is see-through and glows violet from within, a little (0.38), then more (0.7), at last altogether (1). `Echo/KeeperEcho` draws it: dark within, bright rims and veins, edges that fray and drift off.

## The four parts

| Part | Size | What he does | What answers it | What opens him |
|---|---|---|---|---|
| 1 Pole | 1 | swing, back swing, drop, prod; every stroke leaves an arc of light that cuts once more when he shuts the lantern | parry the lantern, step aside, cut the arcs loose | a parried lantern (1.8 s), three arcs cut in one round (3.6 s) |
| 2 Hooks | 1.25 | a hook for each of them, a dance of three cuts, a snatch round him, a chain that ties them together | parry together, parry the last cut, jump, run past him with the chain between them | both parried (4 s), one (1 s), last cut (1.8 s), tripped (4 s) |
| 3 Crown | 1.55 | the lighthouse, a lamp that drinks from one of them, hands that draw both in, a flail of four strokes that each strike in one moment; and as the king his foot comes down (a ring, 9 m) and he leaps at them, up to 10 m, and lands with the lantern | go round on the dark side, put out the other one's lamp, strike in his hands, parry, jump the ring, step aside as he comes down | the last flame out (3.4 to 4 s), flail or leap parried (1.6 s) |
| 4 The great echo | 4.2 | see below | | |

From the second part on echoes stand in the ruins all round (8, 17, 30 of them): people of the city, and every fourth a warrior like the players. They glow violet, stand 1.3 to 6.4 m beyond the floor, none between the camera and the ring, and do nothing.

**Company, only in the third part:** a foe of the city in echo look. None in the first 8 s, one every 7 s at most, two at the same time, one shooter
at most, five in all (alone: one at a time, two in all). None comes while the lighthouse shines, while he holds them, while he is open or while somebody is down. They dissolve when the part ends.

## He seems to be dead
The last blow of the third part. Nothing in it hurts anybody, nobody can strike him, and nothing that belongs to the end is raised (`Beaten`, `CrownFreed`, `Lost`, `ShowsHim`: only the great echo's end does that). Seconds from the blow:

| | |
|---|---|
| 0 | time runs at a quarter for a moment, music and wind go down, his bar runs empty; he staggers |
| 1.35 | his lantern goes out, the lamps round the hall burn low and warm, the bar is gone |
| 2.9 | he lies on his face, the crown before him. Peace |
| 3.1 to 5.8 | what he remembers (N241): two figures of light behind him, he on his knees, the king with the crown, who turns round and walks away. Light in the hall, not a page. `LanternKeeper._remembers` switches it off |
| 6.1 and 6.8 | his heart beats twice, violet, through him, the lamps and the floor |
| 7.3 | everything he took runs back into him and pulls him up |
| 9.7 | his echo tears itself out, steps behind him and kicks him to the rim (1.6 s later); it grows, and the bar fills |
| 14.7 | it stands there and fights |

## The great echo
It kicks him aside, 3.6 m inside the rim, where he can get out and nobody stands. He crawls out over the edge, 14 strokes in 19 s, each slower than the one before, and lies there
face down, dead. No blade meets him, and he doesn't get up again. Should the echo fall before he is out, he lies down where he is.

It is 4.2 times a player's size. The camera has both players and the echo from its feet to its head in the picture, from 20 to 30 m away (`EchoNearest`, `EchoFarthest`), and the echo stays within 6.5 m of a spot 3 m beyond the middle.

Where he can crawl out is found by the scene's builder, against what one sees of the ruins: nothing in his way, no pillar beside him at the end, and a place from where the camera sees all of him. The echoes within 2.6 m of his way are gone before he gets there: he dies alone.

| Move | One sees | One answers | It opens |
|---|---|---|---|
| **The lantern comes down** | the pole goes up behind its head for 1.4 s, then strikes 9.5 m ahead | aside, then jump the ring that runs over the floor (below 0.45 m) | the lantern sticks in the floor for 2.6 s; five blows on it (alone three) and the echo falls onto its hands: 3.4 s |
| **A hand over the floor** | the arm goes far back, the palm lies down on the floor at one side, and a ridge of light at the height of an ankle grows from it outward (1.2 s); then hand, ridge and the dust before them come across | jump as it passes, or stand beyond 16 m | nothing; its feet are free afterwards |
| **The foot** | a knee comes up for 1.2 s | jump the ring | nothing |
| **The leap** | it crouches 0.8 s and is gone upward; its shadow follows somebody for 0.9 s, then lies still for 0.8 s and darkens (0.5 s was too short to run out of it) | leave the shadow (3.4 m), then jump the ring. It lands no further than 8.5 m from the middle of its ground (`LeapFar`), where it is still seen whole | nothing |
| **An echo of a boss they have beaten** | it lifts its arms, and one of eight comes out of the air | see below | parried or not, it is gone after one move; a parry goes through the great echo as well: 1.6 s |
| **The long chain** | the lantern is whirled overhead for 1.55 s, then goes round low, twice, the second time faster | jump, get beyond 11.5 m, or parry | one parry holds the chain fast: 2.8 s, for the other one as well |
| **Their own echoes** | beside each of them stands an echo in their colour and raises its blade for the blow that player has used most | parry it (gold glint), or a step aside | both parried 3.8 s, one 1.6 s |
| **The shove** | after seven blows on it while it is shut (alone five) | 6.4 m away | nothing |

When it is open it lies on its hands, with its breast within reach.

**Echoes of beaten bosses** (`KeeperPast`): each has that boss's own model and clips, all of light, a third smaller. It takes shape for 0.5 s, does one thing, bursts. Random, never the same twice in a row; one at a time in the first half, two shortly after each other in the second. They give no memory and count as nobody.

| Who | Its one move | Answer |
|---|---|---|
| Mill Hare | leaps on somebody | out from under it |
| Guard-lord | walks up, one round swing | parry, or away |
| Mirror Ray | dives past, low | jump, or aside |
| Belfry Stag | a straight charge | aside |
| Clockhorn Ram | a charge that bends after them a little | aside, late |
| Kiln Pangolin | rolls after them for 2.4 s | keep turning |
| Lantern Heron | its light goes across a quarter of the floor | walk ahead of it, or through behind it |
| Hound | runs up and bites | parry, or away |

**The second half** begins with a roar: every third lamp of the hall bursts and stays dark, and the floor has thin cracks of light until the end. Its pauses are 0.7 of what they were; the ring, the foot, the hand, the leap (the second time at the other one), the mirrors and the call come twice. And, 9 s later at the earliest and then every 55 s:
**it goes outside.** It leaps over the edge and stands there up to its waist, north of the hall. Two foes of the city at a time come and fight, four in all (alone: one, two in all). Every four seconds the lantern comes in from out there: a shadow of 2.4 m that follows for 0.75 s and stays for half a second, then a small ring. After 15 s, or as soon as they have all fallen, it comes back with a leap.

## The end
The echo falls; after 1.6 s it bursts. Time runs at a quarter for 0.9 s, the hall shakes, the light goes out in one great ring, and the crown hangs free. Then it is quiet,
and they see him once, for 4 s, from close by and lying across the picture: he lies where he lay down, his lantern goes out, and the hall's lamps turn warm. After that the crown flies to its stand and the camera goes with it. Then the page and the choice.
No kneeling, no letting go: he is dead.

## Health and length

| | Two | Alone |
|---|---|---|
| a piece in parts 1 and 2 | 1000 | 460 |
| a piece in parts 3 and 4 (1.6 times) | 1600 | 736 |
| all together | 10400 | 4784 |

Since 2026-12-31 (D106); before it was 300 and 125, and two players were through in little more than a minute. Meant to last about 4 minutes, for two and alone. Not measured: `KeeperMeasured` (`-keeperFights`) does that. In a rough simulation of the rules alone (no way to walk round, no camera, nobody who hesitates)
the change of `ShutShare` from 0.25 to 0.4 makes the fight about a sixth shorter. If it is too short, raise `PieceHealth` first, not the resistance; if it is too long, lower `PieceHealth`, then `EchoPieces`.

## Three and four (D87, 2026-12-29; not played yet)

Only when more than two are really there; for one and two nothing changes. `KeeperBrain.Party.cs`, `KeeperTie.cs`.
- **Whose turn:** whoever has waited longest. What is meant for all uses up nobody's turn, so his great moves come about as often as with two.
- **Hooks:** two at a time, a second throw 1.05 s later at the others. **Ties:** two pairs; of three, the third hangs on their own echo.
- **Lamps:** two the first time, then one for each. **Mirrors:** never more at once than players. **Flames** of lighthouse and hands: more, so that each strikes out as many as with two.
- **Echoes of beaten bosses:** four at most, one after another, and everybody gets one before anybody gets a second.
- **Somebody down:** nothing goes for them; he goes first for whoever helps them up.
