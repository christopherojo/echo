# Level plan: Saltcoast's salt pans

**Changed after the owner's notes (D68); that version hasn't been played yet.**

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
  order, then the gate, the refuge and the Ray's pool. Behind the pool an open stone causeway leads away to the west, and that is the way out.
- **Three seals hold the gate:**
  1. **The wreck's bell** (west). Ring it out: 3 tolls alone, 4 for two. It must hang still before it counts again, and each
     toll calls another boarding party.
  2. **The pump mill's valves** (north-west), out on the low ground. Two players hold both at once for 20 s. One player holds
     each for 5 s, one after the other. The falling water brings out what lived in it.
  3. **The store's lever** (east), across deep water. Go up the crane's stair and ride the ropeway's baskets, while two
     shooters aim from the racks. The baskets never stop; one comes by every 6.6 s.
- **What shows how far a seal is,** without a word: a light in the bell's mouth when it may be struck, and one brass tooth more on its ring
  for every toll. A ring of twelve teeth round each valve, and a light over the wheel to hold. The lever shines. The light of a broken seal
  flies to the gate, and once nobody is fighting the camera looks there for 2 s.
- **Way back from the store:** west over the broken aqueduct, three jumps, down beside the gate.
- **Side finds:** seven glass floats off the direct ways ([things to find](../things-to-find.md)).
- **Checkpoints:** the tide house and the refuge. You come back at the last one you touched, and at the landing before the first.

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
- Every guard post has extra guards while two play (D53): 27 for one and 59 for two, and another 12 or 29 who only
  come when the bell or the valves call them. The others rise when somebody comes near, and at most four extra ones join a post.
- The valves need both players at once. The bell goes faster if one rings and one holds the deck. The store can be taken by one
  while the other fights below.

## Status
- [x] Built, with its own land, enemies and boss
- [ ] Playtested by two
- [ ] Art review
