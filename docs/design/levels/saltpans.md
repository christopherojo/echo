# Level plan: Saltcoast's salt pans

Board task 006. Scene `Assets/Echo/Scenes/SaltPans.unity`, reached from the Guard-lord's court. Numbers live in
`Assets/Echo/Config/SaltPans.asset` and `MirrorRay.asset`. The land is one sculpted model (D51):
`Art/Blender/Claude/SaltPansLand/` (`land.py` is the shape, `build.py` the models).

![The pans from the landing](../../gameplay/claude-models/SaltPansLand.jpg)

## Purpose
- **Region:** Saltcoast, after the Guard-lord.
- **What it tests:** reading one danger that never stops (the tide) while doing something else.
- **Story beat:** none written. Rewards and story stay with the owner.
- **Abilities required / gained:** none / none.
- **Enemies used:** Raker and Pan Skate (new, [sheet](../enemies/saltpans.md)), Quay Crab, Spitter, Lunger. Boss: the Mirror Ray.

## Flow
A wide field, not a corridor. From the landing you see the gate, the wreck, the pump mill and the store at once.

- **Main path:** landing, curved stair, apron, broken causeway, tide house in the middle. From there to three seals in any
  order, then the gate, the refuge and the Ray's pool. A quay behind the pool ends the stage.
- **Three seals hold the gate:**
  1. **The wreck's bell** (west). Ring it out: 3 tolls alone, 4 for two. It must hang still before it counts again, and each
     toll calls another boarding party.
  2. **The pump mill's valves** (north-west), out on the low ground. Two players hold both at once for 20 s. One player holds
     each for 5 s, one after the other. The falling water brings out what lived in it.
  3. **The store's lever** (east), across deep water. Go up the crane's stair and ride the ropeway's baskets, while two
     shooters aim from the racks.
- **Way back from the store:** west over the broken aqueduct, three jumps, down beside the gate.
- **Side finds:** seven glass floats off the direct ways. They are counted and have no use yet.
- **Checkpoints:** landing, apron, tide house, wreck, mill, store, gate, refuge. In the open field you come back at the last
  one you touched, whatever the order.

## The tide
Waves cross all the low ground from west to east, every 15 s alone and every 11 s for two, and quicker with each broken seal.
A wave costs 12 health and throws you along. Stand on anything raised, or jump it: the window is about 0.2 s wide. It also
hits enemies that are after you, except skates. The last seal stops it.

## Pacing
| Beat | Type | Notes |
|---|---|---|
| Landing | rest, view | The camera sinks and shows the whole field |
| Apron and causeway | fight | First crabs and rakers; the first wave comes while you are still on high ground |
| Tide house | fight | The hub, hard for two |
| Three seals | job, fight, traversal | Free order; the tide quickens each time |
| Gate | fight | Everything that stands on dry ground |
| Refuge | rest | Checkpoint, view over the pool |
| The Mirror Ray | boss | The pool is the whole arena, and it is reflected |

Minutes are not measured with real players.

## Camera and co-op
- Standard shared camera, with a low view at the landing and at the refuge. In the pool it draws back and keeps the middle in view.
- Every guard post has extra guards while two play (D53): 27 for one and 59 for two, and another 12 or 30 who only
  come when the bell or the valves call them.
- The valves need both players at once. The bell goes faster if one rings and one holds the deck. The store can be taken by one
  while the other fights below.

## Status
- [x] Built, with its own land, enemies and boss
- [ ] Playtested by two
- [ ] Art review
