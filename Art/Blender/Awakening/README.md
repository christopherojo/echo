# Awakening · first playable handoff

[Expansion · scenery, civilian echoes and wildlife](Expansion/README.md) adds a separate visual layer to this base scene.

[Target](../../../docs/gameplay/opening/escape-01.png) · [Blender render](Awakening.png) · [Kit](Kit.png) · [Layout FBX](AwakeningLayout.fbx) · [Individual exports](FBX/) · [Source](Awakening.blend)

## Claude · Unity work

Build a separate Awakening scene as the new campaign entry. See the [Level01 migration and readiness checklist](../../../docs/gameplay/opening/READINESS.md). The first test ends at the broken arch. Use existing movement and local joining. Keep the first pass small enough to test whether people understand their own echo without explanation.

1. Copy AwakeningLayout.fbx into Assets/Echo/Art/Environments/Awakening and instantiate once at identity. Use metre conversion and no automatic mesh colliders. Keep the visual root separate from collision and triggers. Check that AW_Flagstone1 spans 2 m, the tree is on the left and the arch ahead. If the importer gives the opposite heading on both axes, rotate the visual parent 180° around Y. Do not also place the modular set over the layout.
2. Block out two continuous boxes and simple boundary rails. Keep the 4 m opening at the north edge clear. Stop players walking onto the well and house islands, behind the tree or off the path end. Use a small trunk capsule with radius about 0.8 m. Leave petals, roots, drops, seal and memories free of colliders.
3. Frame both spawns and the uphill path. Start the camera near (0, 10, -14), aimed at (0, 0, 3.9), vertical FOV about 40° at 16:9. Follow the shared group as they move. Check the canopy never hides either guard. Allow immediate movement to interrupt the wake pose.
4. Play one harmless, translucent past guard from the seal toward the broken arch. Let it pass through players. Give it no player ring, input, damage, target lock or camera weight. Repeat if the group misses it. Let either player initiate the cue and allow a late join without resetting it. Trigger the next beat once the active party reaches the arch. Stop there for the first test.
5. Once readable, layer in a loop of villagers at the well and table, then suspended droplets, slow drifting stones and distant violet fog. Keep these effects outside the centre. Remap every AW_HouseMemory slot to a low-opacity lavender URP material with no shadow casting. AW_HouseRuin remains opaque. Fade AW_PearBloom independently of AW_PearTree. The Blender ghost shader and lighting are preview only. Reuse flat URP materials by AW_ name with the hex palette in modules.json. No authored texture UVs. Generate lightmap UVs if baking.

### Proposed Unity coordinates in metres

| Object | Centre (X, Y, Z) | Size or purpose |
|---|---|---|
| Plaza | (0, -0.2, 0) | 16 × 0.4 × 12 |
| North walk | (0, -0.2, 13) | 4 × 0.4 × 14 |
| Pear tree | (-5.48, 0, 0.8) | Shared blossom pivot |
| P1 / P2 | (-3, 0, -2) / (3, 0, -2) | Feet |
| Seal | (0, 0, 0) | Replay starts here |
| Broken arch | (0, 0, 10) | First test destination |

For modular placement use the individual FBXs instead. The unity list in modules.json contains Unity positions and Y rotations in degrees. The bounds in modules use the source Blender axes before export. The intact house is intentionally offset in the example layout. Snap both houses to a shared pivot for an exact restoration.

### Playtest

Run solo, two players, late join, one player waiting by the tree and retry. Check input ownership, shared framing, smooth tile seams, blocked edges and replay reset. Ask a fresh player where they would go. Watch whether they follow the echo before adding prompts. Put tuning in ScriptableObjects and test cue timing and reset in EditMode per docs/CONVENTIONS.md.

### Blender

The file opens on the linked assembly. Reveal collection 01 to inspect the source meshes east of the scene. Run Blender 4.2 in background with --python-exit-code 1 -P Art/Blender/Awakening/build.py from the project root to regenerate the outputs. This replaces generated files, so save manual changes under another name. Run verify.py the same way to check FBX bounds, pivots, triangle counts, material slot counts and placement origins. Unity import and performance require a separate check.
