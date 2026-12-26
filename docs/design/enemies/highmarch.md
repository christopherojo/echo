# Enemy sheets: Highmarch's road

Three ordinary enemies that only live on the mountain. Names are working names (D31). Numbers are the configs' on
2026-12-23 (`Assets/Echo/Config/Ramkin.asset`, `Wayguard.asset`, `Rimebell.asset`); tune them there.
Models and clips: `Art/Blender/Claude/HighmarchFoes/`. Changed on 2026-12-25 (D68), and that version hasn't been played yet.

![The three side by side](../../gameplay/claude-models/HighmarchFoes.jpg)

| | Ramkin | Wayguard | Rimebell |
|---|---|---|---|
| **Family** | machine animal (kin of the Clockhorn Ram) | hollow echo | network growth |
| **Job** | keeps you moving | holds a place at the length of its lance | makes open ground unsafe |
| **Health** | 40 | 55 | 40 |
| **Attack** | charge: 7.5 m in a straight line at 10.4 m/s, 14 damage, throws you | thrust: reaches 4 m, misses inside 1.3 m, 16 damage. Shove within 1.5 m: 6 damage | three ice shards, 22° apart, 6.2 m/s, 13 m far, 9 damage each |
| **Wind-up** | 0.7 s | 0.95 s; shove 0.47 s | 0.9 s |
| **Opening** | 1 s skid; 1.9 s if it ran into a wall | 1 s; 0.7 s after a shove | 1 s, and 3.6 s from one shot to the next |

## How you read them
- **Ramkin:** it stops circling, turns to you and lowers its head while its horns wind in two clicks and a hoof scrapes.
  No gold glint, because a charge can't be parried.
- **Wayguard:** the point drops to your chest and the whole body draws back, and the blade glints gold.
- **Rimebell:** the hanging bell rears up, its petals open on a violet heart, and three shards slide out and spread.

## How you beat them
- **Ramkin:** step aside late and hit it while it skids, or stand in front of a rock. Blows from the front glance off its
  horns while it runs; blows from the side stop it.
- **Wayguard:** parry the thrust, or get inside the lance. It catches a smash from the air on its shaft (D48), so use heavy
  blows from the ground or go behind it.
- **Rimebell:** stand between the shards, roll through them or parry them, then close in. It can't move, and any hit while
  it is open stops the shot. Closed, it turns smashes from the air away (D48).

## Rules they share
- For each player, at most two shooters aim at once, 0.8 s apart, and melee enemies wait for their turn. While two players
  stand, each can have two melee attackers of a kind, starting at least 0.45 s apart (D53).
- Ramkins and Wayguards stop at a drop. They never walk or charge off it, but a blow can throw them over. Theirs can throw you over too: 14
  damage, and you are back where you last stood safely.
- No marks on the ground (D49).

## Boss: the Clockhorn Ram
Highmarch's machine animal, fought in the round court of the [Buried Pass](../levels/buried-pass.md). Numbers in
`Assets/Echo/Config/ClockhornRam.asset`, model in `Art/Blender/Claude/ClockhornRam/`, from
[sheet 02](../../gameplay/highmarch/02-ram.png).

![The Clockhorn Ram](../../gameplay/claude-models/ClockhornRam.jpg)

**The idea:** its horns are clocks. It lowers its head, and they click: once for every charge that follows. Count, and you know how often to
get out of the way. Three low walls stand in the court. A charge that meets one sticks the horns in it, and the wall is gone for good. After a while
a boulder falls somewhere, and that does as well.

| It does | You see and hear | You answer |
|---|---|---|
| **Charges**, one to three in a row | head down, one click each | step aside late, or stand so that a wall is between you |
| **Sweep** with its horns, there and back | gold glint on the horns | parry: it goes to its knees for 2.2 s |
| **Stamp** with both fore hooves | it rears up | get away, then jump the ring of snow, and mind the small rocks it shakes loose: a shade shows where each one falls (16) |
| **Kick** backwards | a hind leg lifts | don't stand behind it for long |
| **The avalanche**, at two thirds and at one third of its health | it leaps onto the slope and calls | get behind a wall that still stands; each wave of snow breaks the walls it meets |

- **Openings:** horns stuck in a wall (3.3 s, blows count 1.4 times), swaying after its last charge (2.1 s), on its knees after a parry (2.2 s).
- **On its guard:** blows from the front ring on its horns. Blows on the flank do 60 %, and too many of them make it answer at once.
- **The boulders:** one falls about 4.5 s after a wall broke, at a place nobody knows before. Its shade shows where (28 damage). They also come before an
  avalanche does, so there is always something to stand behind.
- **For two** (D53): 1,260 health instead of 560, one more charge in a row, and one more wave in each avalanche. After each avalanche two or three Ramkins come
  down with it. Its charge tramples them too. **For one,** its blows do 70 %.
- **No spot is safe:** it goes for whoever keeps away, the snow crosses the whole court, and its body pushes you off.
- **Smashes from the air** (D48): a simulated player who does nothing else loses in 25 s and takes off 2 % (measured before D68).
- The court's edge is open: a blow can throw you over it.
- It folds up, then bursts into pieces.

## Status
- [x] Behaviour, models and animations
- [x] Placed on Highmarch's road and in the Buried Pass
- [x] The Clockhorn Ram, with its court
- [ ] Art review
- [ ] Playtested by two
