# 003-hare-entry-v2

[Preview](Fit.mp4) · [Fit scene](Fit.blend) · [Temporary broken paving](BurrowRimV2.fbx) · [Measurements](verified.json)

Use the current Claude/MillHare actor's existing Emerge take at 30 fps for 54 frames. No animation swap. Preserve Body translations on the Generic rig. The FBX reimport faces Blender −Y. Align to the live actor's forward direction. The rim is symmetric along its length.

The first ear tips stick up 13.5 cm in the raw take. Lower a visual-only parent by 0.22 m on frame 0 and ease to zero by 10. Leave collision and navigation grounded. At 24 the face clears the paving, 31 ends the scan, 38 brings up the forepaws, 42 crests, 47 compresses and 54 returns to idle. Start Idle at local zero. Maximum surface difference at the handoff is 2.8 cm. Use a short blend if needed.

Place the separate rim at the actor origin, unit scale, no collider. Inner radii are 1.45 m across and 2.63 m fore/aft. Animate its local Unity Y through (0, −0.24), (10, −0.075), (24, 0), (42, 0.012), (54, −0.24) then hide. Clear both offsets on retry or cancellation. Use local paving materials and dust. The Blender floor is a fit test only.

Rebuild with Blender 4.2 background build.py here. It samples the seven-take FBX, corrects the Blender importer's connected Body assumption, measures floor clearance, renders and reimports the rim. Verify live playback separately.
