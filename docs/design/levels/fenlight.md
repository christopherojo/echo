# Level plan: Fenlight

**Built, awaiting the owner's playtest** (`docs/DECISIONS.md` D58). Scene `Assets/Echo/Scenes/Fenlight.unity`, reached through the arch behind Ashforge's kiln court, or
from Levels on the title screen. Drawn toward [the town](../../gameplay/fenlight/01-town.png),
[the drowned court](../../gameplay/fenlight/02-heron.png), [low water](../../gameplay/fenlight/visuals/04-low.png),
[high water](../../gameplay/fenlight/visuals/05-high.png) and `docs/splashart/18-fenlight.png`, `19-fenlight-tangle.png`.
Names are working names (D31).

## Purpose
- **Region:** Fenlight, a lantern town on stilts at dusk. Half of it lies dark.
- **What it tests:** carrying something that must stay dry, and handing it to each other.
- **Story beat, rewards:** none written. They stay with the owner.
- **Enemies:** three of its own. Boss: the Lantern Heron.

## The goal, seen from the first step
Over a gate at the far side of the lagoon hangs a great lantern, and it is out. The gate opens to its light. The last flame burns
in the market, right in front of you. Bring it there.

## The flame
- One flame for the whole party. Whoever walks up to it takes it. The one who carries it walks slower and can't strike.
- **Attack throws it.** It flies about 8 m, and a partner near its path catches it. Dodging sets it down.
- It burns on dry ground for a few seconds. Water puts it out, and so do Snuffwings. Then it burns again at the last beacon.
- It lights beacons, and it burns dry reeds out of the way.
- A lit beacon is a checkpoint, a new place to fetch the flame, and it lights the lanterns of the whole quarter round it.

Alone you throw it ahead and run after it, or set it down and fight round it.

## The water
One water for the whole lagoon, at one of two heights. Two wheels change it. **Low:** the bed between the piles is a road, and the
floats lie on the mud. **High:** the floats are bridges, and the bed is deep water. Whoever falls in comes back on the last dry
ground, for some health.

## Flow
1. **Ferry landing.** Start. Safe. Town, lagoon, gate and dark lantern in one view.
2. **The market.** The flame in its shrine. First fight round it, so that you learn who wants it.
3. **The net yard** (west). Broken boardwalks: one crosses, the other throws. A wall of dry reeds. First beacon.
4. **Under the town.** Low water. Stairs down, between the piles, among false lights. Up to the sluice isle, second beacon.
5. **The sluice.** Both wheels, one on each bank, raise the water. Enemies come from both sides.
6. **The floats.** High water. A crossing that turns twice, with the flame in the air more often than in your hands.
7. **The gate.** Third beacon, the great lantern. The whole town lights up behind you.
8. **The drowned court.** Checkpoint, then the Lantern Heron.
9. **The arch.** The end of the road for now.

Side ways, off the direct one: a boat house whose spare lantern keeps the flame alive for one splash, and a reed cut that
leads back from the sluice to the market.

## Enemies
| Name | What it does | What it teaches |
|---|---|---|
| Wakeblade | A swordsman of reed and water. On wet ground the water repeats its cut once, in the same place. | Don't step back in too soon. |
| Snuffwing | A moth that goes for the flame, not for you. | Somebody has to guard the bearer. |
| Falselight | Lies in the mud under a lantern of its own. Its light is violet, and it sways. | Look before you walk to a light. |

## The Lantern Heron
A bird on stilts in ankle-deep water, among four lit lanterns.
- **Spear.** Its light gathers in the water where it will strike, follows you, and then stands still. A parry, or a dodge at the last
  moment, leaves the bill stuck in the floor: the opening. Running away early leaves nothing.
- **Skim.** It takes off and sweeps the court with one wing, low over the water.
- **Buffet.** For those who stay under it.
- **It puts lanterns out.** Where it is dark you see the rings on the water, but not its light. Carry the flame from a lantern that
  still burns to one that doesn't. With all four out it strikes from the dark, several times running.
- **From 62 % of its health on** the water strikes too: where the bill was, under you while it flies, and where the bill comes free.
- Against two it spears both in one go, Snuffwings come for the lanterns, and while one is down the water hunts the other.

## Camera and co-op
Standard shared camera. It sinks at the landing and at the gate, and draws back in the court. Made for two (D53): carrying and guarding
are two jobs at once. Alone everything is possible and very hard for now (D57).

## Status
- [x] Planned
- [x] Built
- [ ] Playtested by two
