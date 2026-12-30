# Echo with three and four players: findings

**Brought into the game on 2026-12-28** (D83, the owner's note N358). Below stands what the experiment on the side branch `claude/four-players-bacf5f` found; it is kept as it was written. Changed since:
- The Double fights three and four: a style from each, everybody can hurt it. (Part 1c lists it as a question.)
- Difficulty: Evil is as for five and Impossible as for six, whoever plays, with *As for three* and *As for four* before them. (Parts 2d and 2h speak of the older levels.) Bosses hit harder on both.
- The title shows one icon at first and one more for each controller. A controller that comes later can always join, also when somebody with only the keys could use it.
- The settings list a colour for as many as could play, also when their controllers came after the page was made.
- The Lantern Heron has a visible echo for each of four blows, and a blow of ordinary foes finds everybody in reach, not only the first eight things.

**And since 2026-12-29** (D84, D87, D88; N361 to N365; written, not played yet), so that these are no longer open below:
- **The last duel:** side against side, three against one, two against two, two against one. The places of the last choice have an arc for each.
- **Riddles:** the guard's bells and the tide lock have a bell for each; wreck's bell, lantern and market go by turns; valves, slag, ladle, lagoon, mill, washing line, scales and the clutched hand have a job for a third and a fourth. In the lake each sees somebody else. Left as they are, because everybody has something to do: winch, bridges, ropeway, timber, hoist, presses.
- **Lessons:** a bolt for each, three misses count for each alone, blows never come out of somebody, signs hang beside each other. Rows of two behind a cave door.
- **Bosses:** all go for whoever was left alone longest; patience counts for each (`Bosses/BossPatience`, `BossPrey`). The Ray's relays open both, and its tail has to be kept off; one down is no storm at the Heron any more; the Keeper throws his hooks twice, ties two pairs, has a lamp and a mirror for each; the Pangolin has three blades for each; Woodcutter and Bulwark grow like all bosses.
- **The three new guards** (D85) were made for one to four at once; the runaway winch has a pin for each.
- **Echo spring:** it fills faster when several wait. **Room for touched things** is 24.

Still open: story pages and credits show two figures; "Second player joins" and "Both" in the testing panel; everybody must be there at the ways out; leaving is for whoever joined last; the Kiln's Cinderfins come in the same number.

- Part 1: every place that assumes two players (this part comes from reading the code; two reviewers went through all of it).
- Part 2: what was built, measured and what follows from it.

## Part 1. Every place that assumes two

"Done here" means: changed on this branch, because three and four could not play otherwise.

### 1a. Works already

| Area | Why |
|---|---|
| Reviving, falling, shared wipe, checkpoints | Any living player lifts any other; all loops go over the whole party |
| Most riddles: bells, levers, valves, winch, wagon, hoist, lift, hand wheel, casting yard, tide lock, runner, homes of the valley, lantern of the Fenlight, sluices, presses, slag field, timber, rafts | They ask for "anybody near", "any two" or "everybody", never for player 2 by number |
| Stage exits, caves, travel between stages, ready marks, story viewer | Sized by the party |
| Upgrades, shared experience, journey totals | One level for all, a choice of one's own for each (D63) |
| Tether of light, revive rings, edge masks for players out of the picture | Any number |
| Turns of ordinary foes | One set of turns for each player, so four players can already be attacked by four foes at once, each by another |
| Belfry Stag, Clockhorn Ram, Kiln Pangolin, Lantern Heron, Mill Hare: whom they attack | True turns over all who live |
| Woodcutter, snare blooms, orchard pack, normal guards' reserves | Any number |

### 1b. Small changes

Crashes and dead ends first.

| Place | What went wrong with three or four | State |
|---|---|---|
| `Session/PlayerDeviceRoster` | Two seats | Done here: four |
| `Session/PlayerJoinManager` | Third and fourth would stand on each other; leaving and a lost controller only knew player 2 | Done here |
| `Menus/GameSettings`, `Session/CloakColours`, `Menus/CloakRow` | Two cloak colours, "the other one" passed over | Done here: four, all different |
| `UI/HudCorner`, `UI/PlayerHealthBars`, `UI/ProgressionHud`, `Menus/UpgradesPanel` | Two upper corners | Done here: three and four have the lower corners |
| `Menus/TitlePair`, `Menus/MenuPair` | Two masks, two menu flowers | Done here: four masks; three shares a flower with one, four with two |
| `Session/StageStats`, `StageComparison`, `UI/StageSummaryPanel` | A duel of two sides | Done here: a table with a column for each (`UI/PartyNumbers`) |
| `Capital/MirrorWell`, `Capital/CapitalHand` | **Dead end**: an error in every frame, the riddle of the hand could not be finished | Done here |
| `Capital/ChoiceSigns` | An error in every frame of the last choice | Done here |
| `Capital/NightWalk` | An error in every frame, the lake's scenes did not play | Done here; three and four see themselves in the lake instead of another |
| `Capital/CapitalReveal` | Three stood inside one, four inside two | Done here: a second row |
| `Bosses/KeeperMirrors` | An error in every frame of the Lantern Keeper's mirror act | Done here |
| `Tutorial/TutorialDirector` | Three and four were struck by nobody visible, and had to pass that to go on | Done here: an attacker of their own |
| `World/WeakBridge` | Under four a plank broke after 0.3 s | Done here: never faster than under two |
| `Echoes/EchoSpring` | The light flew into the wrong corner | Done here |
| `Bosses/HoundsBrain` | Went to and fro between the two nearest, the others were left alone | Done here: whoever was left alone longest |
| `Enemies/Enemy` | Always the nearest: with four, one is mobbed and three look on | Done here: they spread out |
| `Capital/ChoiceSpot` | Ring of light for two; a third in one place has no arc (their button works) | Open |
| `Tutorial/LessonBolts` | Barricades and echo gates show two bolts; the way waits for four | Open: rebuild the scene, place the bolts anew |
| `Awakening/AwakeningDirector`, `World/CavePassage` | Signs overlap; a row of four behind a cave door is long | Open |
| `Tutorial/ParrySides` | Knows one partner, may strike from inside a third player | Open |
| `Bosses/MirrorRayBrain` | Hunts only the first two who live; its echo mostly the last | Open |
| `Bosses/KeeperBrain` (hooks, tie, lighthouse) | Hooks and ties the first two only; its great moves hardly come, because with four somebody always counts as left alone | Open |
| `Bosses/HeronEchoes`, `Bosses/HeronBrain:868` | Three echoes drawn for four blows, so **one blow cannot be seen**; one down means a storm for the other three | Open |
| `Bosses/CustomsMachine`, `Bosses/GuardLord` | "The other one" is always the first other | Open |
| `Bosses/PangolinBrain`, `Bosses/MillHare`, the Bulwark | Blades shared out over more people; health that does not grow | Open |
| `Enemies/CrabPackPlan` | The pincer only ever takes one or two | Open |
| Patience of bosses ("temper") | Counts the blows of all: struck by four they answer more and run less, so they are open less | Open |
| `Enemies/Enemy:87`, `EnemyWake`, `IceShard` | Room for eight touched things at once; with four players somebody may be missed (concluded from the code, not seen) | Open |
| Pictures: story pages, credits, `Capital/LastDuel` colours | Two figures, two colours | Open |
| Labels such as "Second player joins", "Both" in the testing panel | Words for two | Open |

### 1c. Needs a decision about the design

| Place | Question |
|---|---|
| **The Double** (`Bosses/DoubleBrain`, `DoubleFight`, `Combat/MoveLedger`) | It copies two players' moves and knows no others: three and four can neither be hurt nor hurt it. If one and two are down and three stands, nothing goes on until somebody is lifted. Whom does it copy, and what does its twin do against four? |
| **The last duel and the last choice** (`Capital/LastDuel`, `DuelBout`, `DuelBars`, `WhoIsLeft`) | Strictly player 1 against player 2. With two for one side and one or two for the other: teams, champions, or a vote? Who is seen in the ending? |
| **Six on Impossible, what Evil means** (`Session/Difficulty`) | See part 2 |
| Scales of the capital | With four, three against one is weight enough: no guest is needed |
| Bells of the Guard Lord's ward, relays of the Mirror Ray, wheels, winch, tide lock | Two pairs of hands work, two look on |
| The Keeper's lamps, hooks, ties and mirrors | How many at once with four |
| Everybody must be there (stage exits, hoist, lift, last choice, tutorial) | One who has put the controller down holds up three |
| Tutorial | Three misses by anybody stop everybody's drill to show it again; far more frequent with four |
| Echo spring | One after the other, 2.2 s each: the fourth waits about 9 s |
| Leaving | Only whoever joined last can leave by holding the button, or numbers and colours would change for the others in the middle of a fight |
| A lost controller | If a middle player's is gone and they do not come back, those behind move up a place |
| Boss health | Each beyond two adds a quarter (as before). Four together strike twice as much as two, so they are done sooner |
| Room | Mill Hare 9 m and Belfry Stag 13.5 m are the narrowest courts |

## Part 2. What was built and measured

Everything measured here was played by **simulated players**. They press the buttons of a pad like people do, read the same attacks and make mistakes,
but they do not talk and do not learn. Compare the numbers with each other, never with a real evening. Only people can say whether it is fun.

### 2a. Joining, screen, saving

- Up to four, by keyboard and pads or by four pads, in the title and in the middle of a stage. Start held adds somebody, as before.
- Each has a colour of their own (orange, blue, pink, citron by default; four different ones always), a corner of their own with health, flask and
  echoes, their own upgrades, their own column in the numbers of the stage.
- Leaving is for whoever joined last, as before. If the pad of one in the middle is lost, the fight waits for it as before; when the others go on
  without them, those behind move up a place, and with it take over that place's colour, health and upgrades.
- Three and four are saved with the journey. Saves from before load, and one and two players are as they were.

![Title with four](01-title-with-four.jpg)
![Four corners, choices open, one down](02-hud-with-four.jpg)

What it costs: with all four choosing an upgrade at once, both edges of the screen are full. The fight behind them can still be seen in the middle.
A choice that only opens in a quiet moment would solve it.

### 2b. The one camera

Two gentle answers were tried: with three or four the camera stands 3 m further back when all are close together, and the invisible leash starts to
pull at 14 m instead of 18 m. How far apart they can get at most (28 m) is unchanged, because some levers need it.

Distance of the camera, and how tall a player is on a screen 1080 lines high:

| | 3 to 8 m apart | 14 m | 20 m | 26 m |
|---|---|---|---|---|
| Two, side by side | 16 m, 167 px | 17.5 m, 152 px | 24 m, 113 px | 30 m, 89 px |
| Two, one behind the other | | 26 m | 34.5 m | 38.5 m, 69 px |
| Four in a square | 19 m, 141 px | 20.5 m, 130 px | 29 m, 91 px | 33 m, 82 px |
| Three together, one strays | | | 25 m | 31 m |

- Everybody was in the picture all the time.
- **Four need no further camera than two do.** The leash sets the limit, not the number of players. What changes is how often it is far away.
- At 26 m the four colours can still be told apart, but the attacks of a foe at the edge are hard to read from its body.

![Four, 26 m apart](05-camera-four-26-m-apart.jpg)

The orange player and the fallen one stand behind the blocks at the top: scenery hides somebody more often from this far.

### 2c. Fights

What was changed for three and four, and only for them:

- **Foes share themselves out.** Before, all went for whoever was nearest: one was mobbed, three looked on.
- **One more foe may stand at a time** (four instead of three, five instead of four), but **never more than five**. Everybody else waits as before.
- **Belfry Stag:** with its first run an echo of it parts and runs at another player; its roots reach for one or two more players.
- **The two Hounds:** they go for whoever was left alone longest, and an opening bears half as much again, or it would be over before the last player is there.

Six fights each with simulated players, normal difficulty ("As many as play"). The middle value of the six:

| | Players | Whole time | Health lost by each player | per second of fighting | Foes in all | Most at once |
|---|---|---|---|---|---|---|
| Combat Arena | 2 | 48 s | 59 | 1.9 | 13 | 5 |
| | 3 | 50 s | 65 | 1.8 | 19 | 5 |
| | 4 | 58 s | 65 | 1.5 | 23 | 5 |
| War Front, three guard posts | 2 | 51 s | 79 | 4.2 | 7 | 3 |
| | 3 | 54 s | 105 | 4.8 | 11 | 4 |
| | 4 | 55 s | 73 | 3.5 | 14 | 4 |

- **It did not become a crowd**, and it hardly takes longer.
- **Four have it a little easier than two**, each for themselves: at any moment more than a third of them have nobody after them (a quarter with two in the arena).

The two bosses, four fights each. These simulated players are weak against bosses: even two on normal difficulty lost all eight of their fights. So this only
says who got further:

| | Players | Won | Boss health left when lost | Falls in a fight | Helped up in a fight |
|---|---|---|---|---|---|
| Belfry Stag | 2 | 0 of 4 | 45 % | 3.5 | 1.5 |
| | 3 | 0 of 4 | 33 % | 7.5 | 4.5 |
| | 4 | 2 of 4 | 14 % | 5.5 | 3.3 |
| The two Hounds | 2 | 0 of 4 | 83 % | 2.8 | 0.8 |
| | 3 | 0 of 4 | 49 % | 9.3 | 6.3 |
| | 4 | 0 of 4 | 23 % | 15.3 | 11.3 |

- **Falling costs four players much less.** Each can be helped up four times before the next checkpoint, with less health each time. Two players have eight
  helps between them, four have sixteen, and somebody nearly always has a hand free. If four turns out too easy, this is the first screw to turn, before any more health.
- Health that foes drop comes for each foe, not for each player. Four meet nearly twice as many foes as two, so there is about as much for each. I would leave it.
- Single fights say little: the set-up of one of the two won fights was played again for the film, and lost.
- The Stag's court makes the camera stand 29 m away, against 26 m with two. Its boughs cover small players.

![The Stag shakes its boughs down over four](06-stag-with-four.jpg)
![Twenty-four seconds against the Hounds](strip-hounds-with-four.jpg)

[A film of twelve seconds: four against the Hounds](film-hounds-with-four.gif)

**What the simulated players also showed: the leash.** Nobody can go further than 28 m from anybody else. With four, one is far away more often. In the picture
three stand in front of the last shooter in its corner and cannot reach it, because the fourth, nearly down, keeps to the opposite wall. This went on until
the time was up. It happened in 1 of 38 arena fights with four. (In earlier rounds it was about one in five. Most of that was the simulated players' own
fault: they could not walk round a block. Players who can, but never agree on a foe, were held up in 1 of 12 fights, for about four minutes.) Letting the group go 5 m further than whoever is alone was tried and
did not help; it is not in the code. What probably would: whoever is alone is slowly drawn after the others, or foes do not back into corners that far away.

![Three held back by one](07-held-back.jpg)

### 2d. "Impossible" as for six

**The rule on this branch.** Up to four fighters count as before. Whatever goes beyond makes the same fight denser instead of longer:

| | Evil | Impossible |
|---|---|---|
| One or two players | as for three (unchanged) | as for four (unchanged) |
| Three players | as for four | as for five |
| Four players | as for five | as for six |

| For each step beyond four | |
|---|---|
| Number of foes, health of bosses | stay as for four |
| Gap until the next foe may strike | 30 % shorter |
| Foes who wait | come after one has fallen, not two |
| Walking and resting of foes | 25 % faster; what they wind up takes as long as ever, so it can still be read |
| For six only | one more may strike the same player at once |
| Stag | an echo parts with every run, not only the first; roots for two more players |

So **Evil means: a fight for one more than really play, Impossible: for two more** (at least for three and for four, as today).

**Tried against it: simply counting six.** Six fights each, middle values:

| Four players | | Whole time | Health lost by each | per second of fighting | Foes |
|---|---|---|---|---|---|
| Arena | normal | 58 s | 65 | 1.5 | 23 |
| | Evil | 56 s | 66 | 1.5 | 23 |
| | **Impossible, this rule** | **56 s** | **64** | **1.6** | **23** |
| | Impossible, foes as for three | 49 s | 69 | 1.9 | 19 |
| | Impossible, six simply counted | 72 s | 85 | 1.4 | 33 |
| War Front | normal | 55 s | 73 | 3.5 | 14 |
| | Evil | 54 s | 80 | 3.8 | 14 |
| | **Impossible, this rule** | **54 s** | **89** | **4.5** | **14** |
| | Impossible, foes as for three | 51 s | 86 | 4.7 | 11 |
| | Impossible, six simply counted | 62 s | 91 | 3.8 | 21 |
| For comparison: two players, Impossible | Arena | 74 s | 109 | 1.8 | 22 |
| | War Front | 62 s | 121 | 4.0 | 14 |

| Four against a boss | Won | Health left when lost | At this pace the whole fight would take about |
|---|---|---|---|
| Stag, normal | 2 of 4 | 14 % | 2 min |
| Stag, this rule | 0 of 4 | 54 % | 4 min |
| Stag, six simply counted | 0 of 4 | 54 % | 6 min |
| Hounds, normal | 0 of 4 | 23 % | 7 min |
| Hounds, this rule | 0 of 4 | 32 % | 5 min |
| Hounds, six simply counted | 0 of 4 | 52 % | 6 min |

What that says:

1. **Simply counting six makes fights longer, not harder.** 15 to 30 % more time against foes, more than half as much again against the Stag, and per second it is
   easier than this rule. It would also break the hoist in Ashforge, which can bring at most twice its foes.
2. **With this rule, fights against foes are as long as normal ones.** Against the Stag it is clearly harder and about twice as long, against the Hounds a little harder. (The minutes for
   bosses are rough: they are reckoned from fights that were mostly lost, and the Hounds' differ too little to mean much.)
3. **Against ordinary foes it is not hard enough yet.** On the War Front each player loses about a fifth more than on normal, in the arena nothing more. Two players on
   Impossible lose far more, because each of them faces twice as many foes. Foes that hunt in pairs were tried too: no difference, so that is not in the code.
   The faster walking can only be judged by people, since simulated players always run at their foe and never back away.
4. **What would help next, in this order:** blows that do about a fifth more for each step (no longer fight, easy to understand; not built, and a decision for the owner),
   and only then more foes.
5. **Bosses on Impossible** also take a quarter less from every blow. With four that comes on top of half as much health again: together twice what two face on normal. For three and four I
   would leave it out, and let the denser attacks do the work. Counted with less health (as for three) the Stag took about a quarter less time.

### 2e. Riddles

No riddle was rebuilt. This part comes from reading the code, not from playing every riddle with four.

**What could break.** Four things stopped three or four players, and are mended here: the capital's mirror well and stone hand (the way on stayed
shut), the signs of the last choice, the scenes by the lake, and the attackers of the tutorial. Everything else asks for "anybody near", "any two"
or "everybody", so it can be solved.

**What gets worse without breaking.**

- **Waiting for everybody.** Stage exits, the hoist, the lift, the scales, the last choice and the tutorial wait until all four are there. One
  controller that was put down holds up three people.
- **Queues.** The echo spring fills one after the other, 2.2 s each.
- **Two bolts for four people.** The barricades and echo gates of the first lessons show two bolts, but wait until each of the four has done it.
- **Two work, two look on.** That is true of nearly every riddle for two. It is the main thing four players would notice between the fights.

**What each could give all four to do** (one line each, as ideas; none is built):

| Riddle | A job for all four |
|---|---|
| Bells (`BellSeal`) | One strikes, the others hold the guy ropes, or the bell swings away from the blow |
| Valves (`ValveSeal`) | Two hold the side cocks, or the wheels kick back |
| Levers (`LeverSeal`) | Two hold up a fallen beam so that the other two reach the second lever |
| Winch | Two walk in a treadwheel and keep what the other two have won |
| Gale wagon | Two push, two split the snowballs that roll at it |
| Hoist | It tips unless they spread out to its corners |
| Lift gate | Two hold the counterweights |
| Casting yard | Two push, one damps the ladle, one lifts the lid |
| Tide lock | A third, small bell answers only while the other two ring |
| Hand wheel | Small wheels in a row, each lights the next one's lamp |
| Scales of the capital | Two on the pans, two slide weights along the beam |
| Stone hand of the capital | One below, one at the ring, two hold the finger open |
| Runner on the bridge | Four posts that close like a net |
| Walk by the lake | Four reflections show a fifth light |
| Last duel | Two champions; the others hold the ring's light |
| Washing house | Two carry, one lifts the line, one clears the way |
| Mill house | One brakes, the riders pass on the crank |
| Market house | Four places at the table |
| Echo gate | A ring of four discs: each echo strikes the neighbour's |
| Barrier on the way | Four wedges, struck in a circle |
| Trials of the mechanics | Four bolts that fall one after the other like a chain |
| Fenlight lantern | A chain of four throws |
| Lagoon | Two at the wheels, two on the floats |
| Walk of the presses | Two hold a prop, two carry the next one |
| Slag field | Four valves make a cold path that moves on |
| Timber | Two lure the axe, two pull the ropes |
| Log pond | One steers with a pole, the others jump |
| Lift snag | Three pull the vines, one cuts |
| Cave passage | Only all lights together show the hall |
| Weak bridge | Two brace the ropes from the banks |

The best value for the least work: echo gate, barrier, hand wheel and hoist, because the same piece only has to stand there twice more.

### 2f. How much work the whole game would be

| Area | Size | Why |
|---|---|---|
| Joining, leaving, colours, health bars, upgrades, numbers, saving | Small | Works on this branch; what is left is polish (choices in a quiet moment, leaving for anybody) |
| Camera | Small to medium | One camera is enough. The leash needs an answer for the one who is far away, and each narrow place a look |
| Ordinary foes in all stages | Medium | The rule works everywhere at once, but every guard post has to be played and tuned |
| Bosses | **Large** | Twelve boss fights. Two are done here; three have a hole that four would fall into (Double, Lantern Heron, Lantern Keeper), the others mostly look past players three and four |
| Riddles | Medium, or **large** | Medium if two may look on. Large if all four shall have a job: about thirty riddles |
| Double, last duel, last choice, ending | Medium to **large** | Needs a design first: they are told as a story of two |
| Tutorial and first stage | Medium | Bolts, signs and lessons are laid out for two |
| Pictures and story pages | Small to medium | Two figures nearly everywhere |
| Testing and balance | **Large** | Everything has to be played with four people in one room, for each difficulty. Simulated players are weak against bosses |

All together: large, about as much as another round over the whole game, and from then on every new boss and riddle costs more.

### 2g. Edits to existing files

Runtime (all under `Assets/Echo/Scripts/Runtime/`):

| File | What changed |
|---|---|
| `Session/PlayerDeviceRoster` | Four seats; a pad nobody has may join; a gap is closed when somebody goes on without their pad |
| `Session/PlayerJoinManager` | Arriving in two rows; leaving and a lost pad for any seat |
| `Session/CloakColours`, `Menus/GameSettings`, `Menus/CloakRow`, `Menus/SettingsPanel` | Four cloaks, all different; two new settings, older files keep their two |
| `Session/Difficulty` | Evil and Impossible for three and four; `MostBodies`, `Bodies`, `Pressure` |
| `Session/PartyConfig`, `Player/PlayerController`, `CameraRig/SharedCameraRig` | With three or four: the leash starts sooner, the camera stands further back |
| `Session/StageStats`, `Session/StageComparison`, `UI/StageSummaryPanel` | Any number of players; columns from three on (new: `UI/PartyNumbers`) |
| `UI/HudCorner`, `UI/PlayerHealthBars`, `UI/ProgressionHud`, `Menus/UpgradesPanel` | Four corners |
| `Menus/TitlePair`, `Menus/MenuPair`, `Menus/MenuStack`, `Menus/TestingPanel` | Four masks; the menu flowers are shared |
| `Enemies/Enemy`, `Enemies/EnemyConfig`, `Enemies/MeleeEnemyBrain`, `Enemies/RangedEnemyBrain` | Three or four: foes spread out over them; under pressure turns closer together, and they walk faster and rest less |
| `Enemies/GuardPost`, `Enemies/GuardWavePlan`, `Arena/WaveArena` | One more body at a time, never more than five; the next comes after one has fallen, under pressure |
| `Bosses/BossNumbers`, `Capital/BridgeRunner` | Health by `Bodies` instead of `Fighters` |
| `Bosses/StagBrain`, `StagWood`, `BelfryStag` | The echo that parts for another player; roots for one or two more |
| `Bosses/HoundsBrain` (`.Hunt`, `.Figures`, `.Pair`), `HoundsConfig` | Whoever was left alone longest is next; an opening bears half as much again |
| `Bosses/KeeperMirrors`, `Combat/MoveLedger` | No error with players three and four |
| `Capital/MirrorWell`, `CapitalHand`, `ChoiceSigns`, `NightWalk`, `CapitalReveal` | The same, and places for them |
| `Tutorial/TutorialDirector`, `World/WeakBridge`, `Echoes/EchoSpring` | An attacker of their own; the plank; the right corner |

Tests: `PlayerDeviceRosterTests` ("refused when full" now fills four seats instead of two), `ScreenRulesTests` (the letters "3 4" are checked too), and the
simulated players (`PairPlaythroughFight`, `Kit`, `Foes`, `Bosses`, `Stag`) have room for four. New: `FourPlayersTests`, `FourPlayersPlayTests`,
`PartyHands`, `PartyTrials` (measures fights, only with `-partyTrials`), `PartyPictures` (only with `-partyPictures`).

**Files that `echo-merge` touches as well:** `Session/Difficulty`, `Enemies/Enemy`, `Enemies/GuardPost`, `Arena/WaveArena`, `UI/ProgressionHud`. The edits here
stand on other lines, but they have not been merged or tried together.

**One side effect with two players:** player 1 at the keyboard who holds Start on a spare pad, or the second player's friend who does, now adds a third
player. Before, nothing happened because the party was full.

### 2h. Recommendation

**Not for the whole journey now.** The technique works better than expected: one camera is enough, fights stay clear, nothing in the fights tried here broke. But the journey is a story
and a set of riddles for two, and with four the riddles would leave two people waiting. That is where it would feel wrong, not in the fights.

**What I would do instead:** let three and four into the places that are only fights: the Combat Arena, later perhaps with a row of bosses to choose from. That is a small to
medium piece of work, it is the part that works, and it takes nothing from the two-player journey. Before that: one evening with four real people on this branch.

### 2i. For the owner to decide

1. Three and four players: the whole journey, only the arena and single bosses, or not at all?
2. May two look on at riddles, or must everybody have a job?
3. Is "six" right as denser and not longer? And may foes also hit harder on Evil and Impossible?
4. Shall bosses on Impossible still take a quarter less when three or four play?
5. Four helps for each player, sixteen for four: keep, or three each?
6. Whoever is far away holds the others back: draw them along, or let them?
7. The Double, the last duel and the last choice: teams, champions, or a vote?
8. Leaving: only whoever joined last, or anybody?
9. If any of this comes into the game: the names in the settings ("Evil (three)", "Impossible (four)") are only right for one and two players.

### 2j. How to try it

1. Open the folder `.claude/worktrees/four-players-bacf5f` in Unity and start from the scene `MainMenu`.
2. Join with a keyboard and up to three pads, or with four pads: hold Start on a pad. It works in the title and in the middle of a stage.
3. In *Testing* (title, lower right) open all stages first. Then: **Combat Arena** and **War Front** are under *Levels* (three guard posts stand on the road to the market), the **Belfry Stag** and
   **the two Hounds** under *Testing*, *Bosses*.
4. Difficulty is in *Testing*. Try "As many as play" first, then "Impossible".

Things known to go wrong with three or four are marked "Open" in part 1. The simulated fights can be run again with the command line in `PartyTrials`.

### 2k. What was checked

- Whole EditMode suite: 2180 of 2180.
- PlayMode, 26 classes, those these changes touch (co-op, menus, reviving, upgrades, numbers, saving, arena, foes, bosses, capital, tutorial): 306 of 310 at the first go.
  The other four (`CoopSessionTests.Join_WithGamepad…`, `EnemyTests.TimedCombo…`, two of `KeeperTests`) passed twice when repeated; the first two look like
  simulated button presses that got lost, which happened in this project before. They have not been compared with the state before this branch.
- With four: joining, leaving, a lost pad, health bars, helping up, saving, going on into the next stage and *Continue* (`FourPlayersPlayTests`, all pass).
- Not checked: the rest of the PlayMode suite, a Windows build, four real pads, and four real people.

## Part 3. After the merge: two players on Evil and Impossible (2026-12-28)

Two simulated players, three fights for each line, middle values. Evil and Impossible as they are since D83 (as for five and for six, whoever plays).

| Place | Difficulty | Won | Health lost by each player | Falls in three fights | Foes in all | Most at once |
|---|---|---|---|---|---|---|
| Combat Arena | As many as play | 3 of 3 | 58 | 0 | 13 | 5 |
| | Evil | 2 of 3 | 148 | 4 | 23 | 5 |
| | Impossible | 2 of 3 | 157 | 6 | 23 | 5 |
| War Front | As many as play | 3 of 3 | 78 | 0 | 7 | 3 |
| | Evil | 3 of 3 | 94 | 0 | 14 | 3 |
| | Impossible | 3 of 3 | 110 | 2 | 14 | 3 |

| Belfry Stag | Won | Lost after | Its health left then |
|---|---|---|---|
| As many as play | 0 of 3 | 101 s | 47 % |
| Evil | 0 of 3 | 87 s | 76 % |
| Impossible | 0 of 3 | 79 s | 85 % |

- **Harder without a crowd:** twice as many foes come, but no more stand there at once than on normal, and the fights can still be won.
- **Against ordinary foes Evil and Impossible are close together.** The step from normal to Evil is large in the arena, the one from Evil to Impossible small.
- **Against a boss both are far harder.** These players lose to the Stag on normal too, so this says nothing about whether good players can win.
- Nothing was changed after this. Three fights for each line are few.
