# Level plan: the Buried Pass

**Changed after the owner's notes (D68); that version hasn't been played yet.**

Scene `Assets/Echo/Scenes/BuriedPass.unity`, reached through the inner door of Highmarch's keep, or from Levels on the title
screen. Numbers live in `Assets/Echo/Config/Gale.asset` and `ClockhornRam.asset`. The land is one sculpted model (D51):
`Art/Blender/Claude/BuriedPassLand/` (`land.py` is the shape, `build.py` the models). Drawn toward
`docs/splashart/15-highmarch-tangle.png`.

![The pass from above](../../gameplay/claude-models/BuriedPassLand.jpg)

## Purpose
- **Region:** Highmarch, behind the keep. An avalanche runs up the mountain here, and thin snow falls upward.
- **What it tests:** using cover. First cover that moves (the wagon), then cover that breaks (the walls and boulders in the court).
- **Story beat:** none written. Rewards and story stay with the owner.
- **Enemies used:** Ramkin, Wayguard and Rimebell ([sheet](../enemies/highmarch.md)). Boss: the Clockhorn Ram.

## Flow
1. **The door.** Start. Safe, with a view up the pass and the climbing snow beside it.
2. **The hollow.** A bowl with standing stones. First fight.
3. **The shoulder.** A narrow bend above it, and a few guards who hold it.
4. **The windbreak.** Checkpoint. A loaded wagon stands on the road, and the gale comes down it.
5. **The gale road.** The wagon climbs by itself while somebody stays with it. Every 5 to 6 s the gale blows for 4 s: it bites and pushes
   back everybody who is not behind the wagon. Three times guards come out of the snow. At the top the wagon goes through a wall
   of snow, and the last group comes out behind it. With two players the wagon rolls slowly back once nobody has been at it for 1.4 s, and snowballs come
   down the slope on the left, in pairs from half way on: 14 damage, and one that breaks on the wagon throws it back 0.7 m.
6. **The lee.** Checkpoint, then the causeway with a low view of the court.
7. **The court.** The Clockhorn Ram, buried in the middle.
8. **The cave.** A real opening in the rock that you walk into. Leads on to [Ashforge](ashforge.md).

## The gale
- You see it come: pennants on poles show the wind, it rises for 1.4 s, the streaks thicken, and the road ahead goes white.
- Behind the wagon there is room for two, about 5 m long and 3.4 m wide.
- While it blows, a hit costs 5 health every 0.8 s, and you slide back.
- The wagon rolls slower in the wind, and stops when nobody is near it.
- The road and the court have open edges, and a blow can throw you over.

## Camera and co-op
- Standard shared camera. It sinks at the door, the windbreak and the causeway. In the court it draws back and keeps the middle in view,
  until the way on opens.
- 16 guards for one player and 36 for two, counting those the wagon meets (D53).
- One can hold the lee and the wagon while the other meets the guards. The wagon only needs one of you.

## Status
- [x] Built, with its own land and boss
- [ ] Playtested by two
