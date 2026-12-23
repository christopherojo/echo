# Enemy sheets: Highmarch's road

Three ordinary enemies that only live on the mountain. Names are working names (D31). Numbers are the configs' on
2026-12-23 (`Assets/Echo/Config/Ramkin.asset`, `Wayguard.asset`, `Rimebell.asset`); tune them there.
Models and clips: `Art/Blender/Claude/HighmarchFoes/`.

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
- **Wayguard:** the point drops to your chest and the whole body draws back. Its afterimage steps forward and the blade
  glints gold.
- **Rimebell:** the hanging bell rears up, its petals open on a violet heart, and three shards slide out and spread.

## How you beat them
- **Ramkin:** step aside late and hit it while it skids, or stand in front of a rock. Blows from the front glance off its
  horns while it runs; blows from the side stop it.
- **Wayguard:** parry the thrust, or get inside the lance. It catches a smash from the air on its shaft (D48), so use heavy
  blows from the ground or go behind it.
- **Rimebell:** stand between the shards, roll through them or parry them, then close in. It can't move, and any hit while
  it is open stops the shot. Closed, it turns smashes from the air away (D48).

## Rules they share
- For one player, at most two shooters aim at once and melee enemies wait for their turn, as everywhere. While two players
  stand, each can have two melee attackers and three shooters, starting at least 0.35 s and 0.8 s apart (D53).
- Ramkins and Wayguards stop at a drop. They never walk or charge off it.
- No marks on the ground (D49).

## Status
- [x] Behaviour, models and animations
- [x] Placed on Highmarch's road
- [ ] Art review
- [ ] Playtested by two
