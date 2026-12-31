# Dry Tide v2 · Breaker

[3-second preview](Sweep.mp4) · [Warning](Lane13.png) · [Midpoint](Lane43.png) · [Exit](Lane57.png) · [Source](Breaker.blend) · [Animated mesh](Breaker.fbx)

Keep the [v1 scenery and sweep timing](../DryTide/README.md). Substitute Breaker.fbx for TL_RecalledTide. Four animated blend shapes ripple the lip. Reimport returned four distinct peaks, with slight sampling offset in [measured weights](check.json). Verify in Unity with blend shape import enabled. Match the curl facing +X. Use a parent at Y 0.75 Z 379.5 for translation and vertical scale. Apply the same timer to the crest hit volume, never the broad foam trail. The FBX encodes deformation only.

The preview includes warning chevrons at Z 375.95 and 383.05. Reproduce as ground cues in Unity. Give a harmless first cycle. Keep both ledges safe and suppress damage outside the channel. The preview ends before the safe waiting interval. Test that a slower character can cross. Return a wide shot and time-stamped contact and recovery frames with players on opposite sides. Check that the opaque curl does not hide player rings and the shading works from both sides.
