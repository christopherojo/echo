# Duel Street and the Fractured Bridge

First Blender environment pass for [the tutorial handoff](../../../docs/gameplay/opening/CLAUDE_TUTORIAL.md). The street repeats a narrow approach and a broad court so players recognise a safe place to practise. At the fork, three versions of one bridge disagree about where the road used to go. The continuous stone curb, flowers and ochre cloth point toward the Forgotten Village.

## Unity assembly

Import DuelStreet.fbx and FracturedBridge.fbx as siblings at world zero, identity rotation and scale one. Their positions already include the Awakening offset. Leave automatic mesh colliders off. Alternatively assemble from modules.json using unity positions and Y yaw in degrees, one instance per row. Use only one method. AW and AX pieces come from Awakening and its Expansion. The 15 new FB meshes are in FBX. PracticeLane is an optional transient aid for the thrust.

Extend the builder palette lookup to accept FB_ alongside AW_ and AX_. Use the palette in modules.json, stripping Blender numeric suffixes from keys. Preserve existing memory material overrides. Give OldSpan, FloodSpan and SpiralSpan translucent, two-sided, non-shadowing gold, ice and violet materials. Fade each in separately from the same lip at (-5,0.028,104). Retain their distinct shapes. Keep the valley houses, aqueduct and floating debris visual only.

At Z 88 find PearTree, PearBloom and PearSeal by position within DuelStreet. Hide them until Death and dissolve them on interruption. The tree at the fork stays visible. The street render shows all static geometry. Animate the three ChainMarks chevrons via local X masks or three small light overlays. MemoryPost pairs bracket the actors and need no collision.

## Floor and boundaries

Unity metres, floor Y 0, symmetric about X 0 until the fork. Build continuous flat ground with side rails inset from the stone edges. Close exposed shoulders at each width change. Keep the central passage open.

| Z interval | Full width |
|---|---|
| 20–32, 44–50, 62–68, 80–84 | 6 m |
| 32–44, 50–62, 68–80 | 14 m |
| 84–92 and 92–100 | 12 m |

The rubble at (0,0,28) is about 2.07 m wide, 0.63 m high and 0.69 m deep. Use a simple box with both bypasses open. At Z 100 leave openings at X −5 to −1 and +1 to +5. Both decks are 4 m wide measured along X. Use four-corner ground meshes and rails following the sloped sides in plan.

- Left centre X = −3 − 0.5 × (Z − 100) to Z 104. Stop at the last intact stones with a visible warning along the broken edge. All three ghost spans have zero collision.
- Right centre X = 3 + 0.5 × (Z − 100) to Z 120. Place a checkpoint near (12,0,118) and a temporary end at (13,0,120). Keep side stalls decorative until the village is playable.

## Next art pass

Before extending the village, test visibility of the tell, both bypasses, the tree dissolve and the fork from the shared camera. Unity still needs the memory shader, petal guidance, thrust line, harmless practice hit volumes, boundary feedback, depth fog and sound cues. Check the court repetition in play before making more buildings.

For the Forgotten Village start at (13,0,120). Reuse the canopy, signs, houses, stalls and existing civilian loops. Build an intact house front with a matching erased version, a shuttered doorway, a market cart and the first recognisable village landmark. Stage one looping civilian activity that the players can investigate together. Decide on an encounter after testing that interaction.

## Rebuild

Run Blender 4.2 in background mode with --python-exit-code 1 -P followed by build.py, then repeat with verify.py. The build reads Awakening.blend and AwakeningExpanded.blend and regenerates this kit, both layouts, the manifest, Blender source and previews. Verification reimports the FBXs and checks module bounds, pivots, material counts, triangle counts and layout positions. Unity gameplay and camera checks are separate.
