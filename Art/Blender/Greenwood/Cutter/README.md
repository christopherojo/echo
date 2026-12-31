# Greenwood · the last cut

[Loop and interruption](Interrupt.mp4) · [Bank staging](Bank.blend) · [Actor](Cutter.blend) · [Animated Generic FBX](Cutter.fbx) · [Blade path](contact.json)

A hollow echo repeats a two-handed timber stroke toward a stump that has already been cut. The worker is tied to that place. Let players pass on the left, break the loop with a parry or put the echo to rest. The living settlement and the Awakening civilian remain separate. No story name or loot required.

### Root Hall staging

Place at (1.4,0,1.58), on the near bank before restoring the road. Face the starting bank, with the stroke ending near the right stump. Keep the body stationary, target acquisition off. Do not swivel to follow a partner. Use the [wide view](Bank103.png) to confirm the arch-side lane remains open. The software should disable active attacks when the tree starts returning and cancel the echo when the new crossing becomes safe. The path forward never needs a kill.

| Take | Frames at 30 fps | Interaction |
|---|---|---|
| [Remember](Remember1.png) | 1–38 | Fade in over the crouch, then stand. No contact. |
| [Hone](Hone1.png) | 1–40 | Idle cycle between strokes. Allow at least one safe beat to bypass. |
| [Fell](Bank108.png) | 1–59 | Raise at 12, hold turned left 21–27. Strike 28–36. The cutting edge passes centre near 31. Hold follow-through 37–43 and recover. Keep damage off on the return. |
| [Break](Bank171.png) | 1–32 | Match Fell frame 32 and recoil. Cancel the hit and ribbon immediately on parry. Give players the recovery to pass. |
| [Release](Bank225.png) | 1–43 | Blend from idle into recoil and kneel, dissolve by the end. Disable targeting and damage immediately. |

The contact table uses [frame, Blender X, height, forward] metres at the centre of the curved blade, relative to the fixed root. Frame 1 is time 0. Map forward to the importer's actual tool orientation. Use the animated axe socket and continuous swept contact instead of a damage cone. Start with a radius of 0.20 m at tool local Blender (0.39, −1.07, 0). Verify orientation on the imported object. Deduplicate once per victim and swing. The attacker poses use a 17-bone rig. Reimport checks single-bone coverage, five durations and every sampled edge position to within 5 mm. The attached ribbon in the preview shows the preceding three samples. Unity should tint the whole echo and add the actual trail.

The movie uses stationary player stand-ins to compare a full stroke with a second stroke interrupted at the central pose. It cannot prove collision or live parry success. Capture [wind-up](Bank103.png), [centre](Bank108.png), [follow-through](Bank113.png), parry interruption and simultaneous safe bypass. Verify a late join never resets the bridge or respawns a hostile after restoration.

Rebuild using Blender 4.2 in background mode, first build.py then preview.py. Preview uses neighbouring RootHall/RootHall.blend and OpeningCast/Recovery/ReformPreview.blend, with original guard licences retained. Only Cutter.fbx is the enemy export.
