# Enemy sheets: the Lost Valley

Three ordinary enemies and one boss that only live in the valley that can't finish its last morning. Names are working names (D31).
Numbers are the configs' on 2026-12-24 (`Assets/Echo/Config/Gleaner.asset`, `Snarebloom.asset`, `Pipback.asset`); tune them there.
Models and clips: `Art/Blender/Claude/LostValleyFoes/` and `Art/Blender/Claude/ValleyHounds/`. Pictures to match:
`docs/splashart/27`, `29` and `30`.

| | Gleaner | Snarebloom | Pipback |
|---|---|---|---|
| **What** | hollow echo of a pear picker, with a pruning hook and a basket on its back | stone flower that looks like a paving stone | porcelain beetle the size of a pear basket |
| **Job** | shows you a blow before it comes, and sometimes the wrong end of it | makes one of you look after the other | turns itself into something to hit with |
| **Health** | 75 | 45, and only while it is open | 40, and only while it is not curled up |
| **Attack** | its echo hooks or sweeps 0.55 s ahead of it (hook 10, pulls you in; sweep 16). Every other time it uses the other end | trembles for 0.6 s under your feet, then snaps shut: 5, and 5 a second while it holds you | curls up when you come close, then leaps from up to 5.6 m, 14 |
| **Your answer** | parry the body, not the echo; jump the sweep | step off it as it trembles; once somebody is caught, two blows by the other set them free | a heavy blow on the closed shell sends it off like a ball |
| **Opening** | blows from behind count 1.5 times; a heavy one there spills its basket, and it stands open for 2 s | 2.2 s after its prisoner is cut free | on its back after a wall (2.6 s), belly up |

## How you beat them
- **Gleaner:** the violet copy moves first and can't hurt you. Watch which end of the pole the copy uses, then answer the real one.
  One of you holds its eye, the other goes for the basket.
- **Snarebloom:** if nobody can help, pull (roll or heavy blow) in the moment its light flares. With a partner on their feet that
  moment is half as long, so the partner is the better way out. It lets go by itself after 5 s. Only one of them holds anybody at a time.
- **Pipback:** a closed Pipback is a ball that does 25 to whatever it meets, other enemies included. It bounces off walls.

They mix: a Pipback rolled into a Gleaner is as good as a heavy blow, and whoever is watching the Gleaner's echo isn't looking at the stones.

## Where they stand
Few at a time and never on the bridge (D62). Nobody waits on the pear road or on the hill.

| Place | Two players | When |
|---|---|---|
| The bell bank | 2 Pipbacks | you come by |
| The mill | 1 Gleaner, 2 Pipbacks | you come by |
| The mill, second time | 2 Pipbacks, 1 Gleaner | you take up the crank |
| The steps to the washing | 2 Snareblooms | they lie there |
| The washing | 1 Gleaner; with the pole in your hands 1 Pipback and 1 Gleaner | you come by, you take up the pole |
| The market | 2 Pipbacks and 1 Gleaner, then 1 Gleaner and 1 Pipback | while one of you stands in the queue |
| The north bank | 2 Gleaners, one after the other | you are over the bridge |

## Rules they share
- Attack turns as in the other regions: one more attacker of a kind while both players stand (D53).
- No painted marks on the ground (D49): the Gleaner's echo and the Snarebloom's trembling are what you read.

## The two Hounds
Numbers are `Assets/Echo/Config/ValleyHounds.asset` on 2026-12-24. Rules in `HoundsBrain`, the court and its light in `HoundsCourt`, both dogs in `ValleyHound`, runs through the stage in `HoundsRun`.

| | |
|---|---|
| **Strength** | 360 each alone, 660 each for two. An opening ends after 50 damage |
| **Where to hit** | the ribs in either flank, from the side: half of a blow counts, 125 % while it is open. Head, chest, back and rump ring, and so does a smash from the air |
| **What the light says** | bright and quick: open. Steady: it can be hurt. Dark: nothing gets through |
| **Entrance** | one after the other over the arch, once round the party, then they lie down. They rise when somebody steps. After a wipe they start at once |
| **Crossing** | both stand and stare for 1 s, then run through from two sides at once; bite 22, can be parried. Whoever steps out of the line sees both skid, open for 1.75 s |
| **Over the back** | one lies flat, the other leaps over it, 28 where it lands. Run in underneath |
| **Herding** | both run a ring that closes in 4.6 s, in opposite directions; 18 to whoever they touch, then a spring from both sides, 20. Out through the gap |
| **Tug** | one creeps up, takes the cloak (6), drags (4 every 0.8 s) and flings (14). Five presses of attack or one cut by the partner end it |
| **Watch** | the other nudges a fallen one awake: 7 s, 13 s alone, slower while it is kept away. A blow on the fallen one's ribs sets the waking back. It wakes with 42 % of its strength, less each time |
| **Howl** | at 68 % and 36 % of their strength together: night, only the dark dog is solid; then the golden morning, only the pale one; then both. The second howl turns four times and faster. The other one is a see-through memory that hurts nobody |
| **End** | both down at once. They get up, walk to the pear tree and lie down there; the haze leaves the valley and the way on opens |

Bots, not people: two very good ones win in about 2 min and lose 60 to 90 health between them. Only jumping heavies lose, with four fifths of the dogs' strength left.

## Status
- [x] Behaviour, models and animations
- [x] Placed in the Lost Valley
- [x] The two Hounds, on the ring tower's hill (2026-12-24, not played by two people yet)
- [ ] Art review
- [ ] Playtested by two
