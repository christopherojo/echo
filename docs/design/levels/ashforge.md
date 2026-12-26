# Level plan: Ashforge's cold works

**Changed after the owner's notes (D68); that version hasn't been played yet.**

Scene `Assets/Echo/Scenes/Ashforge.unity`, reached through the cave at the end of the Buried Pass, or from Levels on the title
screen. Numbers live in `Assets/Echo/Config/Ashforge.asset` and `KilnPangolin.asset`. The land is one sculpted model (D51):
`Art/Blender/Claude/AshforgeLand/` (`land.py` is the shape, `build.py` the models). Drawn toward
[the city](../../splashart/16-ashforge.png), [the furnace](../../splashart/17-ashforge-tangle.png),
[the kiln court](../../gameplay/ashforge/02-pangolin.png) and ChatGPT's [east bank visuals](../../gameplay/ashforge/visuals/README.md).
Names are working names (D31).

![Ashforge from above](../../gameplay/claude-models/AshforgeLand.jpg)

## Purpose
- **Region:** Ashforge, a red city of kilns on a dry slope at sundown. Its works still run with nobody at them.
- **What it tests:** using heat. Molten metal is both the danger and the road: cooled, it is floor for a few seconds.
- **Story beat, rewards:** none written. They stay with the owner.
- **Enemies used:** Cinderfin, Hookhand and Slagtoad ([sheet](../enemies/ashforge.md)). Boss: the Kiln Pangolin.

## The goal, seen from the first step
A hoist leads up to a court under a furnace that hangs upside down in the sky. Its drive has lost a gear, and the empty hub shows
the gear's shape: five spokes. The party casts a new one, brings it home, and rides up.

## Flow
1. **Customs terrace.** Start. Safe, with a view up the whole slope. Two ways lead on: the road, or the quay below it.
2. **The quay.** The water main. Without it the slag's valves only spit, and nobody gets across. Lamps along its pipe lead back to it.
3. **The exchange.** The hub with the missing gear. The bars beside it are shut. The first big fight.
4. **The slag field.** A lake of molten metal, six landings, a valve on each. While somebody stays at a valve the channels beside
   it turn hard and carry you. Let go, they glow, then melt. Two players leapfrog: one holds, one crosses, and holds the next.
   A channel stays hard for 2.6 s after you leave the valve, 5 s if you play alone. Falling in costs 20 health and puts you back on firm ground.
   On the last stone stands the field's own main: opened, it keeps every channel cold for good. Checkpoint on the bank behind the lake.
5. **The casting yard.** A ladle hangs from a crane over a ring of four moulds. Strike it with your sword and it runs
   round the ring. It fills under the tap in the north and pours where it stands still: in the five-spoked mould, twice. Metal in a wrong
   mould is spoiled and calls more of them. The ladle also runs over whoever stands in its way, of either side.
6. **The press walk.** The cast gear rolls ahead on its rail and waits at each of four presses until somebody is near. They fall
   on you and on whatever follows you.
7. **The bath.** The gear stops to cool, and draws the next fight.
8. **The relief track** leads back down past the smithy (optional: a counterweight on a chain, so that the hoist keeps 80 % of its speed under weight instead of 30 %; without it the hoist
   grinds and sparks) to the hub. The gear drops in, the bars open, the drive turns. A light runs along the chain to the hoist, and the camera follows it.
9. **The hoist.** Everybody on. Enemies jump on along the way, and their weight slows it. They don't run over its edge; a blow throws them off. Whoever of you
   falls off is put back for 16 health.
10. **The kiln court.** Checkpoint at the landing, then the Kiln Pangolin.
11. **The cave** under the arch north of the court. You walk into it, and it leads to [Fenlight](fenlight.md).

## Camera and co-op
- Standard shared camera. It sinks at the terrace, the slag bank and the landing, and draws back in the court.
- 32 guards for one player and 68 for two, without the hoist's boarders and those a spoiled mould calls (D53).
- Every work can be done alone. Two do it faster by splitting up: one at the valve and one across, one at the ladle and one keeping them off.

## Status
- [x] Built, with its own land, works, enemies and boss
- [ ] Playtested by two
