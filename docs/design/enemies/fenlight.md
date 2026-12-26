# Enemy sheets: Fenlight

Three ordinary enemies and one boss that only live in the lantern town. Names are working names (D31). Numbers are the configs' on
2026-12-23 (`Assets/Echo/Config/Wakeblade.asset`, `Snuffwing.asset`, `Falselight.asset`, `LanternHeron.asset`); tune them there.
Models and clips: `Art/Blender/Claude/FenlightFoes/` and `Art/Blender/Claude/LanternHeron/`. The Heron was changed on 2026-12-25 (D68), and that version hasn't been
played yet.

![The three side by side](../../gameplay/claude-models/FenlightFoes.jpg)

| | Wakeblade | Snuffwing | Falselight |
|---|---|---|---|
| **What** | swordsman of reed and water | moth with a candle snuffer | mud-dweller under a lantern of its own |
| **Job** | makes the place you just left dangerous once more | takes the light, not your health | makes you look before you walk to a light |
| **Health** | 58 | 22 | 70 |
| **Attack** | a long thrust (16 damage) or a wide cut (14). On wet ground the water does the same once more 0.85 s later, for 80 % | claps over the light: two touches put it out (three if you play alone). With no light about it goes for you, 8 damage | bites whoever comes within 3.4 m, 24 damage |
| **Wind-up** | 0.75 s and 0.62 s, gold glint | 0.7 s | 0.6 s |
| **Opening** | 1 s after the thrust, but not where the water is about to cut | 1.1 s | 1.3 s |

## How you beat them
- **Wakeblade:** parry it. A parried cut leaves nothing in the water. If you dodge, attack from another side than the one you left.
- **Snuffwing:** one good blow. Somebody has to walk beside the bearer, because the bearer can't strike.
- **Falselight:** its light is violet and sways, the town's are warm and hang still. Walk past it out of reach, or strike first.

They mix: moths make the bearer hurry, and whoever hurries under the town walks into a false light.

## Boss: the Lantern Heron
Fenlight's machine animal, fought in ankle-deep water in the drowned court behind the gate, among four lit lanterns. From
[sheet 02](../../gameplay/fenlight/02-heron.png).

![The Lantern Heron](../../gameplay/claude-models/LanternHeron.jpg)

**The idea:** courage and light. It aims its bill at one of you, and there it comes down. Whoever runs is left alone and gains
nothing. Whoever stands and answers at the last moment makes the bill stick in the floor, and only then does it come within reach.

| It does | You see | You answer |
|---|---|---|
| **Spears**, one of you after the other | its neck draws back and its eyes follow you; gold glint on the bill | parry, or roll at the last moment |
| **Sweeps** the court with one wing | it takes off, turns outside and comes back low | jump, get out from under that wing, or parry it: the pass ends, no other follows, and it reels for 0.9 s |
| **Puts lanterns out** with that wing | the lamp goes dark, and you see less of the bird | take light from a lantern that burns and carry it over |
| **Beats its wings** | it rises over whoever stays under it | step back, or jump |
| **The water strikes too**, from 62 % of its health on | the water trembles and swells: where the bill was, under you while it flies, and where it comes free | keep moving, and leave its head in time. It never strikes where light lies |
| **Strikes from the dark**, with every lantern out | its eyes, and the water trembling where the bill comes down; six strikes, four if you play alone | the same answers, faster. Three of them (two alone) hold its bill, and a spark lights one lantern |

- **How much you see of it** depends on the lanterns that burn: with none 7 %, then 20, 45 and 75 %, with all four everything. More of it shows near
  your own lantern and while its bill is stuck. Its eyes always glow. As it wakes, its wings blow out two lanterns.
- **With every lantern out** they catch again by themselves after 14 s, 10 s if you play alone.
- **Openings:** the bill sticks for 2.9 s if at most one strike of the round went unanswered, 1.4 s if only the last one was
  answered. At its head blows count 1.35 times. On its feet 30 % of a blow gets through its stilts, and a smash from the air none (D48).
- **Whoever hacks at its legs for long,** or stands under it, meets the wings.
- **For two** (D53): 1160 health instead of 580, three strikes a round instead of one, two sweeps in one go instead of one, and
  two Snuffwings whenever a lantern has gone out and the last ones are gone. While one player is down, the water hunts the other.
  One more strike is added after each stage.
- **No spot is safe:** the bill reaches everywhere, and every sweep is laid over somebody.
- It folds its legs, sinks into the water and closes its wings, then bursts into pieces.

## Rules they share
- Attack turns as on Highmarch's road: one more attacker of a kind while both players stand (D53).
- No painted marks on the ground (D49): while the heron can't be seen, the water trembles where its bill will come down.

## Status
- [x] Behaviour, models and animations
- [x] Placed in Fenlight
- [ ] Art review
- [ ] Playtested by two
