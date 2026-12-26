# Enemy sheets: the Lost Valley

Three ordinary enemies and one boss that only live in the valley that can't finish its last morning. Names are working names (D31).
Numbers are the configs' on 2026-12-25 (`Assets/Echo/Config/Gleaner.asset`, `Snarebloom.asset`, `Pipback.asset`); tune them there.
Models and clips: `Art/Blender/Claude/LostValleyFoes/` and `Art/Blender/Claude/ValleyHounds/`. Pictures to match:
`docs/splashart/27`, `29` and `30`. Changed after the owner's notes (D68); that version hasn't been played yet.

| | Gleaner | Snarebloom | Pipback |
|---|---|---|---|
| **What** | hollow echo of a pear picker, with a pruning hook and a basket on its back | stone flower that looks like a paving stone | porcelain beetle the size of a pear basket |
| **Job** | sweeps the ground low, and pulls you into the next cut | makes one of you look after the other | turns itself into something to hit with |
| **Health** | 75 | 45, and only while it is open | 40, and only while it is not curled up |
| **Attack** | hooks from 3.3 m (10, pulls you in, and the next cut follows after 0.55 s) or sweeps low within 2.5 m (16), from its left or its right hand. One sweep in three comes straight back again | trembles for 0.6 s under your feet, then snaps shut: 5, and 5 a second while it holds you | curls up when you swing near it. Leaps from up to 5.6 m, 14, every third time once more at once. Or rocks to and fro and rolls at you from up to 7 m, 12 |
| **Your answer** | parry it, or jump the sweep | step off it as it trembles; once somebody is caught, two blows by the other set them free | a heavy blow on the closed shell sends it off like a ball; a parry or a heavy blow sends it back when it rolls at you |
| **Opening** | blows from behind count 1.5 times; a heavy one there spills its basket, and it stands open for 2 s | 2.2 s after its prisoner is cut free | dizzy after it was sent rolling (2 s) or has rolled out (1.3 s); its point stuck after a leap (1.2 s); on its back after a parry (2.6 s) |

## How you beat them
- **Gleaner:** its body winds to the side the hook will come from. Look there first, and don't rush in after one sweep.
  One of you holds its eye, the other goes for the basket. Whoever smashes down on its raised hook from the front is swept away (8).
- **Snarebloom:** if nobody can help, pull (roll or heavy blow) in the moment its light flares. With a partner on their feet that
  moment is half as long, so the partner is the better way out. It lets go by itself after 5 s. Only one of them holds anybody at a time.
- **Pipback:** a closed Pipback is a ball that does 25 to whatever it meets, other enemies included. It bounces off walls.

They mix: a Pipback rolled into a Gleaner is as good as a heavy blow, and whoever is watching the Gleaner's hook isn't looking at the stones.

## Where they stand
**Since the owner's second playtest (N191)** the Snareblooms no longer stand in these groups. They lie in ten beds of their own along the ways, 17 for one player and 27 for two, sunk into the paving; none on the bridge or in the Hounds' court. They feel who is about to run over them, bite within 0.43 s (alone 0.53), and after a bite, a miss or some seconds they dig on to another place. A jumping heavy blow bursts one open and frees whoever it holds.

Few at a time and never on the bridge (D62). For two at most four of a group stand at once; the rest rise when some have fallen. They come when you do.

| Place | Two players | When |
|---|---|---|
| The pear road | 1 Snarebloom, 2 Pipbacks | you come by |
| The bell bank | 2 Pipbacks | you come by |
| The road to the mill | 1 Gleaner, 2 Pipbacks, 1 Snarebloom | you come by |
| The mill | 1 Gleaner, 2 Pipbacks | you come by |
| The mill, second time | 2 Pipbacks, 1 Gleaner | you take up the crank |
| Under the great arch | 3 Pipbacks, 2 Gleaners | you come by |
| The road to the market | 1 Gleaner, 1 Snarebloom, 2 Pipbacks | you come by |
| The market | 2 Pipbacks and 1 Gleaner, then 1 Gleaner, 1 Pipback and 1 Snarebloom | while one of you stands in the queue |
| The steps to the washing | 2 Snareblooms, 1 Pipback | you come by |
| The washing | 1 Gleaner, 1 Pipback; with the pole in your hands 1 Pipback and 1 Gleaner | you come by, you take up the pole |
| The road home | 2 Pipbacks, 1 Snarebloom, 1 Gleaner | you come by |
| The north bank | 2 Gleaners, 2 Pipbacks | you are over the bridge |
| The hill | 3 Pipbacks, 1 Gleaner, 1 Snarebloom | you come by |

## Rules they share
- Attack turns as in the other regions: one more attacker of a kind while both players stand (D53).
- No painted marks on the ground (D49) and no pale pictures (D68): the Gleaner's body and the Snarebloom's trembling are what you read.

## The two Hounds
**Since the owner's second playtest (N192),** where the lines below differ this holds: they hunt together. *Drive:* one runs at somebody and bites, half a second later the other comes down where they end up. *Feint:* the same start, but the runner stops and the other springs. Snaps, leaps, charges and vaults are followed by a second blow that needs another answer. A parry in the middle of a chain only turns that blow aside; parrying the last one throws the dog back. Alone the chains begin with the first howl.

Numbers are `Assets/Echo/Config/ValleyHounds.asset` on 2026-12-25. They stand half again as tall as they were drawn. Rules in `HoundsBrain`, the court and its light in `HoundsCourt`, both dogs in `ValleyHound`, runs through the stage in `HoundsRun`.

| | |
|---|---|
| **Strength** | 330 each alone, 580 each for two. An opening ends after 65 damage alone, 105 for two |
| **Where to hit** | the ribs in either flank, from the side, and only while it is open: 125 % there, half anywhere else on it, 15 % for a smash from the air. Otherwise every blow rings |
| **What the light says** | light pours out of the ribs: open. Dull: nothing gets through |
| **Entrance** | one after the other over the arch, once round the party, then they lie down. They rise when somebody steps. After a wipe they start at once |
| **Hunt** | one stands before its prey and holds its eyes, the other comes from the side: a long leap, three quick snaps (12 each), a feint and a charge, or a grab. Six attacks for two, each dog with its own prey, and they swap half way; three alone |
| **Crossing** | both stand and stare for 0.75 s, then run through from two sides at once; bite 24, can be parried. Whoever steps out of the line sees both skid, open for 1.45 s |
| **Over the back** | one lies flat, the other leaps over it, 28 where it lands. Run in underneath |
| **Herding** | both run a ring that closes in 3.4 s, in opposite directions; 18 to whoever they touch, then a spring from both sides, 22. Out through the gap |
| **Tug** | one creeps up, takes the cloak (6), drags (4 every 0.8 s) and flings (14). Five presses of attack or one cut by the partner end it |
| **Watch** | the other nudges a fallen one awake: 4.8 s, 7.5 s alone, slower while it is kept away. 85 damage on the one that nudges (50 alone) breaks that off, and a blow on the fallen one's ribs sets the waking back. It wakes with 42 % of its strength, less each time, never under 24 % |
| **Howl** | at 68 % and 36 % of their strength together: night, only the dark dog is solid; then the golden morning, only the pale one; then both. The second howl goes morning, night, morning, 6 s each instead of 8, and then both. The solid one hunts alone meanwhile. The other one is a see-through memory that hurts nobody |
| **End** | both down at once, but not before one has got the other up once. They get up, walk to the pear tree and lie down there; the haze leaves the valley and the way on opens |

Bots, not people, and measured before D68: two very good ones win in about 2 min and lose 60 to 90 health between them. Only jumping heavies lose, with four fifths of the dogs' strength left.

## Status
- [x] Behaviour, models and animations
- [x] Placed in the Lost Valley
- [x] The two Hounds, on the ring tower's hill (2026-12-24, not played by two people yet)
- [ ] Art review
- [ ] Playtested by two
