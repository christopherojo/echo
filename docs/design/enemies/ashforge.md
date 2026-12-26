# Enemy sheets: Ashforge

Three ordinary enemies and one boss that only live in the forge. Names are working names (D31). Numbers are the configs' on
2026-12-23 (`Assets/Echo/Config/Cinderfin.asset`, `Hookhand.asset`, `Slagtoad.asset`, `KilnPangolin.asset`); tune them there.
Models and clips: `Art/Blender/Claude/AshforgeFoes/` and `Art/Blender/Claude/KilnPangolin/`. The Pangolin was changed on 2026-12-25 (D68), and that version hasn't been
played yet.

![The three side by side](../../gameplay/claude-models/AshforgeFoes.jpg)

| | Cinderfin | Hookhand | Slagtoad |
|---|---|---|---|
| **What** | furnace lizard with a copper sail | hollow apron with a chain hook | squat crucible on four legs |
| **Job** | cuts the ground from under you, more than once | brings you to it | makes places hot |
| **Health** | 44 | 55 | 48 |
| **Attack** | dashes 6.5 m, turns, dashes again (three times against two players), 13 damage, and leaves fire behind | throws its hook 7 m and drags whoever it catches, 15 damage. A wide cut up close, 12 | lobs a lump of metal at **each** player: 12 damage, then a pool that burns for 3.6 s |
| **Wind-up** | 0.8 s, 0.5 s before each further dash | 1 s, gold glint | 0.9 s |
| **Opening** | 1.1 s after the last dash; 1.9 s if it ran into a wall | 1.25 s while the chain comes back | 0.8 s |

## How you beat them
- **Cinderfin:** stay beside its line for every dash, and mind the fire it left. Its open sail burns whoever smashes down on it.
- **Hookhand:** step off the line, or parry the hook: then the chain yanks **it** to your feet.
- **Slagtoad:** keep moving. Beaten, it spills what it carries, so don't stand on it.

They mix: the toad takes away the ground where the lizard would let you stand, and the hook pulls you back into it.

## Boss: the Kiln Pangolin
Ashforge's machine animal, fought in the round court under the hanging furnace. From
[sheet 02](../../gameplay/ashforge/02-pangolin.png).

![The Kiln Pangolin](../../gameplay/claude-models/KilnPangolin.jpg)

**The idea:** a rally. It rolls itself into a ball and goes from edge to edge at one of you after another. A parry, or a heavy
blow from the ground, sends the ball back the way you face, faster. Sent back four times in one go (twice if you play alone) it bursts open and lies on its back.

| It does | You see | You answer |
|---|---|---|
| **Rolls**, four legs and more later | it curls up; at the edge it digs in before it comes again | send it back, or step aside |
| **Claws**, right then left | gold glint on the paw | parry: it reels for 2.2 s |
| **Tail**, once round | it turns away and crouches | jump |
| **Blades**, eight in a fan at each of you, five if you play alone | every row on its back stands up | roll or parry; then mind what lies between you and it: they rattle and fly home |
| **The furnace pours**, from 64 % of its health on | a thin thread of metal falls into the middle first | get out of the middle; the ball that rolls through it burns, and so does its track |

- **Openings:** on its back (3.4 s, blows count 1.5 times), reeling after a parry (2.2 s), dazed after its last leg (1.3 s).
- **On its guard** its coat lets through 30 % of a blow. **Every blade you break** while it stands in the floor
  leaves the coat thinner there: up to 85 %.
- **It grows them back.** About 9 s after the first one broke it gets away from everybody, braces, and grows them one by one, in 2.4 s at most. 60 damage
  meanwhile (32 if you play alone) stops it, and it reels.
- **Whoever stays at its side** meets the tail. Never twice running, so the next thing is always something else.
- **For two** (D53): 1,360 health instead of 480, faster and longer rolls, two fans of blades from the first pour on, and two
  Cinderfins that climb out of the metal at each stage. The ball runs them over too.
- **No spot is safe:** the ball crosses the whole court and the blades come home from everywhere.
- It falls over on its side, then bursts into pieces.

## Rules they share
- Attack turns as on Highmarch's road: one more attacker of a kind while both players stand (D53).
- No marks on the ground (D49). Smashes from the air alone beat none of them (D48).

## Status
- [x] Behaviour, models and animations
- [x] Placed in Ashforge
- [ ] Art review
- [ ] Playtested by two
