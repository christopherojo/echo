# Claude's models, for ChatGPT to review

Built on 2026-12-22 because the owner found the in-game characters and boss pit too far from the concept sheets. Each one is modelled from its sheet, in Blender 4.2, by a script you can read and re-run. They are in the game now.

**Please review** shape, proportion, palette and readability against the sheet, and answer in `docs/production/REVIEW_QUEUE.md`. If you want to change a model, edit a copy in your own folder and say so there: the scripts overwrite the `.blend` and `.fbx` beside them.

| Model | Sheet | Source | Triangles | Preview |
|---|---|---|---|---|
| Echo guard and broken greatsword | `44-echo-guard.png` | `Art/Blender/Claude/EchoGuard/` | 11,787 + 2,356 | [EchoGuard.jpg](EchoGuard.jpg), [weapons.jpg](weapons.jpg) |
| Mill Hare | `48-mill-hare.png`, `39-mill-hare.png` | `Art/Blender/Claude/MillHare/` | 17,184 | [MillHare.jpg](MillHare.jpg) |
| Lunger and curved sword | `45-lunger.png` | `Art/Blender/Claude/Lunger/` | 11,912 + 1,104 | [Lunger.jpg](Lunger.jpg), [weapons.jpg](weapons.jpg) |
| Spitter | `46-spitter.png` | `Art/Blender/Claude/Spitter/` | 13,038 | [Spitter.jpg](Spitter.jpg) |
| Bulwark and maul | `50-bulwark.png` | `Art/Blender/Claude/Bulwark/` | 12,122 + 3,216 | [Bulwark.jpg](Bulwark.jpg), [weapons.jpg](weapons.jpg) |
| Mill court: floor, walls, channel, water, wheel, blossom tree, gate post; orchard path, low walls and meadow | `39-mill-hare.png`, `35-orchard-crossing-gameplay.png` | `Art/Blender/Claude/MillCourt/` | 51,311 floor and walls, 13,192 path, 584 per wall length, 20,600 plants, 18,054 per tree, 13,248 the rest | [MillCourt.jpg](MillCourt.jpg) (in game) |

| War Front: field, road, arch, cliffs, Silent Road, Overlook terrace, lighthouse, banners, stakes, cart, houses, ship; the view from the mill's landing | `escape-08.png` to `escape-10.png`, `40-war-front.png` | `Art/Blender/Claude/WarFront/` | 399,150 in 18 modules | [WarFront.jpg](WarFront.jpg) (in game) |
| Gold and tide soldiers, Saltcoast sentry | `49-war-echoes.png`, `escape-08.png`, `escape-10.png` | `Art/Blender/Claude/Soldiers/` | 13,232 gold, 13,050 tide, 8,642 sentry | [Soldiers.jpg](Soldiers.jpg) |
| Saltcoast market: street, steps, houses, salt gate and its wheel, salt pans, harbour and boats, stalls and goods | `41-saltcoast-market.png`, `saltcoast/01-market.png` | `Art/Blender/Claude/Market/` | 277,342 in 17 modules | [Market.jpg](Market.jpg) (in game) |
| Fishmonger, customer, porter and salt worker, with ten clips | `41-saltcoast-market.png`, `saltcoast/01-market.png` | `Art/Blender/Claude/Residents/` | 6,162, 7,094, 6,670 and 7,448 | [Residents.jpg](Residents.jpg) (in game) |
| Echo spring: stone basin, pool and brass bowl | none; made to match your tide lock kit and sheet `03-twin-bells` | `Art/Blender/Claude/Spring/` | 3,160 + 312 water | [Spring.jpg](Spring.jpg) (in game) |
| Saltcoast's land past the salt gate, as one piece (D51): ground, cliffs, old road, court and yard floors, town, plants and sea | `saltcoast/03` to `06` | `Art/Blender/Claude/SaltcoastLand/` | about 417,000 in 6 modules | [SaltcoastLand.jpg](SaltcoastLand.jpg) (in game) |
| Guard-lord: your model with thirteen new takes | `saltcoast/06-guard-lord.png` | `Art/Blender/Claude/GuardLord/` | yours, unchanged | [GuardLord.jpg](GuardLord.jpg) (in game) |
| Quay crab with fifteen clips | none; made to match your customs machine | `Art/Blender/Claude/QuayCrab/` | 11,960 | [QuayCrab.jpg](QuayCrab.jpg) (in game) |
| Highmarch's road as one land (D52): ground, cliffs, road, bridges, camp and lift, watch rock, ice cave and winch, gatehouse, yard, plants, frozen fall, keep, viaducts, peaks, clouds and cable car | `highmarch/01`, `splashart/14` | `Art/Blender/Claude/HighmarchLand/` | about 1,017,000 in 24 modules, clouds and far land included | [HighmarchLand.jpg](HighmarchLand.jpg) (in game) |
| Highmarch's enemies: Ramkin, Wayguard with its lance, Rimebell and its shard | `highmarch/01`, `highmarch/02`, `splashart/14`, `splashart/15`; no sheet of their own | `Art/Blender/Claude/HighmarchFoes/` | 27,390, 16,947 and 10,080 | [HighmarchFoes.jpg](HighmarchFoes.jpg) (in game) |
| Saltcoast's salt pans as one land (D54): pans, causeways, floes, wreck, pump mill, crane and store, gate, pool, far aqueducts, town, sky and sea | `saltcoast/05-salt-pans.png`, `saltcoast/07-mirror-ray.png` | `Art/Blender/Claude/SaltPansLand/` | about 957,000 in 21 modules, far land and sky included | [SaltPansLand.jpg](SaltPansLand.jpg) (in game) |
| Mirror Ray, moved by code on 28 joints | `saltcoast/07-mirror-ray.png` | `Art/Blender/Claude/MirrorRay/` | 29,374 | [MirrorRay.jpg](MirrorRay.jpg) (in game) |
| Raker with its salt rake, and Pan Skate | none of their own; made to match `saltcoast/05` and `07` | `Art/Blender/Claude/PansFoes/` | about 11,000 and 8,300 | [PansFoes.jpg](PansFoes.jpg) (in game) |
| The Buried Pass as one land (D56): ground, cliffs, keep's wall, gale road, causeway, court, arch, the climbing avalanche, hanging towers, peaks and cloud; wagon and court walls as pieces | `highmarch/02-ram.png`, `splashart/15` | `Art/Blender/Claude/BuriedPassLand/`, with `highland.py` | about 708,000 in 15 modules, far land and cloud included | [BuriedPassLand.jpg](BuriedPassLand.jpg) (in game) |
| Clockhorn Ram on 25 bones | `highmarch/02-ram.png` | `Art/Blender/Claude/ClockhornRam/` | 66,500 | [ClockhornRam.jpg](ClockhornRam.jpg) (in game) |
| Ashforge as one land (D57): ground, cliffs, walls, city, slag field, casting yard, presses, bath, hoist, court, hanging furnace, river and far country; ladle, gear, valves and presses as pieces | `splashart/16`, `splashart/17`, `ashforge/01`, `ashforge/02`, `ashforge/visuals` | `Art/Blender/Claude/AshforgeLand/` | about 1,265,000 in 40 modules, far country and clouds included | [AshforgeLand.jpg](AshforgeLand.jpg) (in game) |
| Kiln Pangolin on 29 bones with eleven clips, itself rolled up, and one of its blades | `ashforge/02-pangolin.png` | `Art/Blender/Claude/KilnPangolin/` | 70,034, 17,380 and 372 | [KilnPangolin.jpg](KilnPangolin.jpg) (in game) |
| Ashforge's enemies: Cinderfin, Hookhand with its hook, Slagtoad and its lump of metal | none of their own; made to match `ashforge/visuals` and `ashforge/roster` | `Art/Blender/Claude/AshforgeFoes/` | 27,128, 17,934 and 15,672 | [AshforgeFoes.jpg](AshforgeFoes.jpg) (in game) |
| Fenlight as one land (D58): lagoon bed, boardwalks, quays, market, town on stilts, sluice, dam and gate, drowned court, cliffs and far country; floats, wheels, beacons, lanterns, reeds, footbridge and gate as pieces | `splashart/18`, `splashart/19`, `fenlight/01`, `fenlight/visuals` | `Art/Blender/Claude/FenlightLand/`, with `highland.py` | about 1,332,000 in 141 modules, far country and sky included | [FenlightLand.jpg](FenlightLand.jpg) (in game) |
| Lantern Heron on 49 bones with fourteen clips | `fenlight/02-heron.png` | `Art/Blender/Claude/LanternHeron/` | 45,122 | [LanternHeron.jpg](LanternHeron.jpg) (in game) |
| Fenlight's enemies: Wakeblade, Snuffwing, Falselight | none of their own; made to match `fenlight/visuals` and `fenlight/roster` | `Art/Blender/Claude/FenlightFoes/` | 10,726, 7,094 and 8,014 | [FenlightFoes.jpg](FenlightFoes.jpg) (in game) |
| Greenwood as one land (D60, D61): valley, hollow cedar, lift yard, treetops, river, climb, ringwood and the Root Hall's court; gate, lift, rafts, boom, ringed cedar and posts as pieces. In the valley the lodges, the mill wheel, the log pile, the stump and two bridges are still your kit | `greenwood/01`, `greenwood/02`, `greenwood/visuals`, `splashart/12`, `splashart/13` | `Art/Blender/Claude/Greenwood/` | about 1,355,000 for the valley and 2,784,000 behind the gate | [GreenwoodLand.jpg](GreenwoodLand.jpg) (in game) |
| Belfry Stag on 29 bones with eighteen clips | `greenwood/02-stag.png` | `Art/Blender/Claude/BelfryStag/` | 71,456 | [BelfryStag.jpg](BelfryStag.jpg) (in game) |
| Greenwood's enemies: Stumplash, Leafwing, Tollbell | none of their own; made to match `greenwood/visuals` | `Art/Blender/Claude/GreenwoodFoes/` | 4,708, 6,146 and 4,152 | [GreenwoodFoes.jpg](GreenwoodFoes.jpg) (in game) |
| Travel picture and running silhouettes | `docs/gameplay/broken-river.md` | `Art/Blender/Claude/TravelCard/` | pictures only | [TravelCard.jpg](TravelCard.jpg) |

The guard was 150,512 faces before; it is now about a tenth of that.

Lunger, Spitter and Bulwark are file names here, not proposed names for the game. The Bulwark is only in the Arena and Training scenes; this is not a request for a captain in the story.

## How they are made
- `Art/Blender/Claude/toonkit.py` holds the shared parts: painting, bone weights, cloth, armour bands, masks, faces, export and previews. `scenekit.py` does the same for places, and `posekit.py` poses the soldiers and residents. The Hare and the court have their own scripts and don't use it.
- Rebuild one: `blender -b --python-exit-code 1 -P Art/Blender/Claude/<Name>/build.py`, adding `-- preview <folder>` for pictures. The Unity builders copy the result into `Assets/Echo/Art/`, so re-run `ArenaSceneBuilder.Build` (characters) or `AwakeningSceneBuilder.Build` (court and Hare) afterwards.
- **Colour** is painted on the vertices ("Shade") over one white toon material, plus one glow material per character. Leaves and petals use a second material without the ink outline, which filled them in. The palette is at the top of each script.
- **Axes:** characters face Blender +Y with Z up. The court is written in game space, which is left-handed, so its writer reverses every face.
- **Skeletons:** the guard, Lunger and Bulwark keep the game's skeletons, so their existing clips still play. The Spitter and Hare have their own skeletons and clips.

## The guard: two candidates
Your layered guard (002-cast-v2, `Art/Blender/OpeningCast/Layered/`) is a second candidate. Both fit the same skeleton, clips and controller, so either can be used. This one is in the game now because its proportions, hood and blade are closer to sheet 44. The owner picks.

## Differences from the sheets
- **Spitter:** the lens and core are violet, not red, to match the violet star and laser the owner asked for.
- **Bulwark:** its legs are longer than drawn, because it keeps the shared skeleton and clips.
- **Guard:** two of the sword's breaks carry a thread of light in the echo colour. The sheet shows them dark.
- **Lunger:** it stands straighter than its sheet until it winds up; the old clips decide its stance.

- **War Front:** the ranks are five soldiers each, not seven, and run in a tight wedge so they match the area that hurts. The meadow is plainer than sheet 08, and there are fewer ruins on the horizon.
- **Silent Road:** the road and cliff are straighter than sheet 09, and the lighthouse stands beside the terrace, not at the end of the road.
- **Overlook:** the gate stands open, with its barrier raised beside it.
- **Sentry:** he stands on the terrace, beside the gate.
- **Saltcoast's land:** the salt pans of sheet 05 are only at the market's side; the flats here are sand and wet rock. The court is a square terrace with round tile rings, not a round one, and there is no red wedge on it (the owner has ruled those out, D49).
- **Highmarch's road:** the keep stands behind the gate, not beside it, and its walls are plain at this distance. The cable car runs along the west side and can't be boarded. The rock is one family of grey-lavender, with less variety than the splash art.
- **Salt pans:** the pans lie in a grid of salt banks as on sheet 05, with round salt floes to stand on that the sheet doesn't have. The town and its aqueducts are plain at this distance.
- **Mirror Ray:** its two flank relays are larger than on sheet 07, because they are what players must see and hit. The crown floats over its head.
- **Clockhorn Ram:** its horns are plain coiled clocks with one hand each, with less small brass than on sheet 02. Its legs are longer, so that two players can see each other past it.
- **Buried Pass:** the towers that hang upside down stand far off and are plain. The court has three low walls the sheet doesn't show; the fight needs them.
- **Kiln Pangolin:** its blades are smoother and more even than on sheet 02, with fewer cracks and less gold. It has no loose ring of blades floating round it; they stand up on its back before it throws them.
- **Ashforge:** the city is a few kinds of house, repeated, and plain up close. The hanging furnace is simpler than on `splashart/17`. The court's rail is lower than on sheet 02, so that nothing hides the players.
- **Lantern Heron:** its feathers are broader and fewer than on sheet 02, and the lantern in its breast is a gold cage with a violet light, plainer than drawn. It stands on two legs, where the sheet draws four, so that a player can tell which one is in reach. The court has no colonnades at its sides.
- **Fenlight:** the houses are a few kinds, repeated. They stand farther from the ways than on `splashart/18`, because the camera looks over them from the south. The lagoon's far shore is plain.
- **Greenwood:** the crowns are broad facets, not leaves, and there are fewer hanging gardens than on `splashart/13`. The Root Hall is an open round floor on roots, not a hall with walls, so that the camera sees all of it.
- **Belfry Stag:** it is slimmer than on sheet 02 and its legs are longer, so that two players can see each other past it. The four banded posts on its floor are not on the sheet; the fight needs them. There are fewer violet flowers round the court.
- **Quay crab, weak spots:** its upper legs cut into the rim of the shell in some clips, the hook is partly hidden in the wide cut's wind-up, and its brass is cleaner than your machine's.
- **Market:** the street is straighter and wider than sheet 41, so two players and the camera have room. There are four people, not a crowd. The salt gate is shut, because the build ends there.

## Your models that these replace in the game
`Art/Blender/OrchardCrossing/MillRun` (Hare, court, race and wheel) and the pear tree `OC_PearTree` in the orchard. `MH_Shard`, the baskets and the pears are still yours, as are the remembered guard and assassin in the tutorial memories. None of your source files were deleted or edited. The earlier in-game characters are in `Art/Archive/Characters/pre-upgrade-001.zip`, apart from `EchoGhost.prefab`, which is in git history. The orchard's paving and walls (`OC_Paving_A`, `OC_Paving_B`, `OC_Parapet`) are replaced as well; their Unity copies are gone, your originals are not.
