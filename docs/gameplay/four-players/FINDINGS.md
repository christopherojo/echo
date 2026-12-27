# Echo with three and four players: findings

An experiment on the side branch `claude/four-players-bacf5f`. Nothing here is decided; what needs a decision is listed as such.
This file does not change `docs/DECISIONS.md`.

- Part 1: every place that assumes two players (this part comes from reading the code; two reviewers went through all of it).
- Part 2: what was built and measured. Follows below as it is done.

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
