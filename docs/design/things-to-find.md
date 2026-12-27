# Things to find

Every stage has its own small thing that was lost there. Walking up to one picks it up for the party; "3 / 7" appears beside
it, in the finder's colour. When all of a stage are found they fly together into a star, and the stage keeps it.

| Stage | Things | How many | Where and how |
|---|---|---|---|
| Awakening | Whirligigs | 5 | One at the garden's edge, in sight of the start, so that everyone learns what they look like; one in a box on the belvedere over the valley; one inside the open cottage; one down the stairs where the path ends beside the brook; one in the orchard's far corner |
| War Front | Toy boats | 7 | One in the open where the front begins; in the old camp on the walk; one in a box; one from the porter in the market, who tosses it to whoever stays with him; behind the salt stall; at the islet's far end; behind the hill where the road turns away |
| Salt Pans | Glass floats | 7 | Where the tide carried them, off the way |
| Greenwood | Wooden owls | 6 | Behind the lodge; one in a box; up in the treetops; the rest beside the way |
| Highmarch | Lost parcels | 6 | On ledges and behind walls along the road |
| Buried Pass | Flock bells (they ring) | 5 | Behind the party as it comes in; one in a box; behind the rock in the bend |
| Ashforge | Bronze salamanders | 5 | One in a box; one under the great valve: it bursts up when the bottom main is opened |
| Fenlight | Firefly jars | 5 | The end of the broken jetty; up the dry river; one in a box |
| Lost Valley | Paper kites | 5 | One from the kite maker beside the pear road; one in a box |
| Old Capital | King's knights (chess pieces) | 5 | One in a box; the far side of the ring |
| The Last Span (Practice list only) | Little pulleys | 5 | On the first bend, in sight; one in a box at the lookout's far edge; down the side way at the cut bridge; beside the old wheel; behind the last shelf before the bridgehead |

Arena, Training Ground and Twin Bells have none.

## Rules

- No words, no arrows. A small light and a slow turn are all that tells of them.
- Dying loses nothing. Leaving a stage and playing it again puts everything out again, but what was found once stays in the save.
- The page at a stage's end shows one drawing for each, in the finder's colour, and got / total. The page at the end of the
  journey shows every stage with its star or its count.
- Old saves: the golden hares caught before count as the finds of the same number, so a stage may start with some of its star.

## Changing it

- Places, kinds and names: `Assets/Echo/Scripts/Runtime/World/StageCollectiblesCatalog.cs`. The number follows from the places.
- Reach, hopping, light, times, colours: `Assets/Echo/Resources/ThingsToFind.asset`.
- Models and drawings: `Art/Blender/Claude/ThingsToFind` (`build.py`, `glyphs.py`), then the menu "Echo/Build Things To Find".
  That writes the stage list, colours and drawings of the asset anew and leaves its numbers alone.
- No scene has to be built again: each stage puts its things out as it loads.
