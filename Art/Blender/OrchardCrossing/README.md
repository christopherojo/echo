# Orchard Crossing · Blender kit

[Kit sheet](Kit.png) · [Assembly study](Crossing.png) · [Editable Blender scene](OrchardCrossing.blend) · [FBXs](FBX/) · [Dimensions and palette](modules.json)

## Direction for Claude

Use [Awakening](../../../docs/gameplay/opening/AWAKENING.md) as the campaign entry. The [migration checklist](../../../docs/gameplay/opening/READINESS.md) identifies tests that still refer to Level01. The Blender courtyard is a material and scale study. Its route, encounter and size are open.

1. Prototype the wake-up at the site of the guard’s death in an isolated greybox. Let the player see a broken replay of their last duel. Keep the assassin unrecognizable. Try one action the player watches and then performs. Test whether a new player understands it without an explanation.
2. Check the replay with one and two players, including late join and retry. Distinguish harmless memory actors from active enemies and the two player echoes. Check camera framing and whether a second player can miss the cue.
3. In the training ground, compare sword contact and damage timing, then check the Lunger wind-up and Spitter shot at both camera extremes. Keep gameplay ownership in Unity. Avoid committing a full traversal route or boss encounter before the opening works.

## Assembly

The file opens on the module collection. Hide 01 and show 02 in the Outliner for the linked layout. Change both viewport and render visibility for a render. The saved camera frames the kit. The script renders the crossing first from a separate angle.

Each FBX contains one mesh at its authored pivot. Use metres. Dimensions are proposals for snapping modular art. Blender Z is up. Check orientation and scale with one tile and the stair on first Unity import. Use simple independent collision proxies so seams, inlays, grass, roots and petals do not catch a controller.

| Module | Placement |
|---|---|
| Paving A/B, Landing | 2 × 2 m tiles and 4 × 4 m pad. Top centre pivot. |
| BridgeDeck, BridgeArch | 4 × 2 m and 4 × 6 m. Both include their walking surface. |
| Steps | 4 m overall width, 3 m clear, 2.5 m run, 1 m rise. Lower edge pivot. Test a hidden ramp collider. |
| Foundation, parapets, pier, SplitArch | Retaining courses hang below the top plane. Walls and posts sit on it. The arch frames a 4 m opening. |
| InlayQuarter | Four copies at one origin in 90 degree increments. Omit where it might suggest an active combat cue. |
| MillWheel, Sluice, Millstream | Wheel pivots on X through its hub. Stream is a static surface study. Replace repeated water tiles with a shared surface for production. |
| PearTree, Grass, PetalDrift, HarvestBasket, FallenPears | Keep foliage out of player sightlines. The basket and fruit suggest an interrupted harvest. |
| NetworkBraid, EchoBlock, MemorySprout | Dressing only. No pickups, triggers or damage implied. |

Materials use flat colors. Match OC_ material names to the sRGB palette in modules.json. Check emission on OC_vein. No texture UVs, lightmap packing, collision, animation or gameplay scripts are included. Profile submesh draws and combine static dressing where useful after layout approval.

## Rebuild

Run from the project root using Blender 4.2. The build overwrites generated outputs here. Save hand edits separately first.

```powershell
$blender = 'C:/Program Files/Blender Foundation/Blender 4.2/blender.exe'
& $blender -b --factory-startup --python-exit-code 1 -P Art/Blender/OrchardCrossing/build.py
& $blender -b --factory-startup --python-exit-code 1 -P Art/Blender/OrchardCrossing/verify.py
```

Verification reimports each FBX in Blender and checks the origin, world bounds within 1 mm, triangle count and number of material slots. Unity import and playtesting remain separate checks.
