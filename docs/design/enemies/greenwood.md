# Enemy sheets: Greenwood

Three ordinary enemies, an echo and one boss that only live in the cedar valley. Names are working names (D31). Numbers are the
configs' on 2026-12-23 (`Assets/Echo/Config/Stumplash.asset`, `Leafwing.asset`, `Tollbell.asset`, `Woodcutter.asset`,
`BelfryStag.asset`); tune them there. Models and clips: `Art/Blender/Claude/GreenwoodFoes/` and `Art/Blender/Claude/BelfryStag/`. The
woodcutter's model is ChatGPT's. Changed on 2026-12-25 (D68), and that version hasn't been played yet.

![The three side by side](../../gameplay/claude-models/GreenwoodFoes.jpg)

| | Stumplash | Leafwing | Tollbell |
|---|---|---|---|
| **What** | a stump with a red bud and one long root | a moth of leaves | a small thing under a bell |
| **Job** | takes the ground from you | takes the place you stand on | makes the others worse |
| **Health** | 64 | 30 | 46 |
| **Attack** | its root sweeps low all round, 3.1 m (15 damage). Walk away, and it dives, runs under the ground and comes up at your feet (20) | hangs over you, then falls onto its own shade (16) | rings: for 6 s everybody within 14 m stops waiting for a turn and is a third faster. Come close, and it swings the bell at you (13) |
| **Wind-up** | 0.9 s for the root, 0.67 s for coming up; the earth heaves over it while it digs | 1.1 s, its shade grows | 1.1 s |
| **Opening** | 1.1 s | 1.3 s, it lies on the ground | 0.8 s |

## How you beat them
- **Stumplash:** jump the root and cut as you land. Light blows don't stop it. When it dives, keep walking and turn round.
- **Leafwing:** step off the shade. While it lies there, one combo is enough. On the narrow ways in the treetops that takes thought.
- **Tollbell:** it keeps away from you. One of you goes after it while the other holds the rest.

## The woodcutter's echo
As in D60, now with a use: his axe cuts what your swords can't. He strikes at one of you. If a banded bar or the ringed cedar stands
in the way of his stroke, the stroke goes into it too. Your sword rings on that wood, and his axe gleams. **While his wood stands he comes back**, some time after you have beaten him. At
the ringed cedar there are two of him for two players.

## Boss: the Belfry Stag
Greenwood's machine animal, fought on the round floor of the Root Hall. From [sheet 02](../../gameplay/greenwood/02-stag.png).

![The Belfry Stag](../../gameplay/claude-models/BelfryStag.jpg)

**The idea:** it runs where its rack points, and only a post stops it. Four banded posts stand on the floor. Stand so that one is
between you and it, and get out of the way: its rack is caught, and the star in its flank lies open. Each post holds once.

| It does | You see | You answer |
|---|---|---|
| **Runs** at one of you, right through the court | it scrapes the floor, its rack comes down and points | step aside; better, behind a post |
| **Rakes** with its rack from side to side; against two, back again later | it comes on with its head low; gold glint | parry it, and it reels. Or get out of its reach |
| **Slams** both fore hooves down | it rears; then dark shades grow under you | back off, then keep moving: boughs fall onto the shades |
| **Stomps**, and roots break up in a line toward each of you | a fore hoof goes up, then the floor heaves | step out of the line |
| **Leaps** onto somebody, later twice in a row | it crouches; its shade is where it lands | leave the shade |
| **Tosses** whoever plunges at it from the air | its rack comes up from below | don't |
| **Kicks** whoever stays behind it | it looks round | go to its flank |
| **Rings all its bells** from the middle, at 68 % and at 34 % of its health | everything else stops | the wood comes down in strips. Stand between them, and move for the next ones. Then all posts stand again |

- **After the first peal a violet echo runs each of its runs once more,** a second later. After the second it runs three times in a row against two; against one it
  runs once, once, then twice.
- **Openings:** 4 s in a post, 2.3 s after a parry, 1.5 s after its last run, 1 s after its last leap. While it is caught, the star takes
  1.6 times a blow and the rest of it 1.2 times.
- **On its guard** its rack takes every blow from the front ("clang"). Its flank lets 70 % through and the rest of it 45 %. After 58
  damage in one go it answers at once.
- **For two** (D53): 1300 health instead of 600, more runs in a row, boughs and roots for each of you, and after each peal Leafwings
  come down (two, then three).
- **No spot is safe:** a run crosses the whole court, and boughs and roots go to where you are.
- It kneels, then bursts into pieces. Its piece of the crown lies in plain sight.

## Rules they share
- Attack turns as on Highmarch's road: one more attacker of a kind while both players stand (D53).
- No painted marks on the ground (D49): shades of things that really fall, and earth that heaves.

## Status
- [x] Behaviour, models and animations
- [x] Placed in Greenwood
- [ ] Art review
- [ ] Playtested by two
