# 003-growth-v1 · Orchard wave two

[Preview](GrowthRise.mp4) · [Animation only](GrowthRise.fbx) · [Editable source](GrowthRise.blend) · [Reimport](verified.json)

Use the current four-legged growth rig and its existing controller. Add GrowthRise once at 30 fps, frames 0–38. Preserve pelvis translation and stationary root. Use the paving seam and a short dust cue, with no damage, targeting or laser star until a fresh attack warning after the entrance.

| Local frame | Action |
|---|---|
| 0–7 | Hidden below the floor, then folded petal tips appear. |
| 12–19 | Diagonal legs catch and the body compresses. |
| 24–28 | Lower plates spread before upper petals. Raise SP_echo from dim to idle intensity per instance. |
| 38 | Match Idle frame zero, activate the actor. Reset offsets and glow on cancellation. |

The preview shows the rig with constant emission. Unity owns the light ramp. Check culling with the below-floor start and prevent wave completion until the reserved arrival resolves.

Existing Death review — [recoil](Death4.png), [collapse](Death15.png), [rest](Death32.png). Keep the buckling legs and spent open petals. The core stays bright in the source, and the muzzle sinks into the paving at rest. Fade SP_echo to zero by frame 15, cancel the beam immediately, then dissolve the collapsed body before pooling. Avoid a visible uniform shrink. Check the muzzle in Game view before spending another modelling pass.

Rebuild using Blender 4.2 background build.py alongside the current Claude/Spitter source. The verifier checks hierarchy, rest matrices, all 39 bone position samples and the Idle handoff. Blender's inferred connected joints are disabled on reimport to preserve translation.
