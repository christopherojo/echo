# Orchard · pear-picking memory

[Four-second loop](PickAndLose.mp4) · [Actor and motion](PearMemory.fbx) · [Editable scene](PearMemory.blend) · [Verification](verified.json)

| Front | Side | Back | Falling fruit |
|---|---|---|---|
| ![Offer](front.png) | ![Pick](side.png) | ![Rear](back.png) | ![Drop](fall.png) |

This separate variant reuses the village seller. Place once on level ground outside the combat rails under a low branch. The tree is supplied by the scene. In Blender local metres the fruit centre starts at (0.423, −0.377, 1.716). Align the branch with the stem above it. Keep the area beneath the hand clear.

Play PickAndLose in place, 30 fps, frames 0–120. The hand takes the pear at 31, presents it at 60 and loses it at 74. After a bounce it disappears near the feet and reforms on the branch. Preserve the Pear bone's local scale and translation. Use civilian echo materials and a muted pear colour. No pickup, damage, trigger or solid collision.

Blender 4.2 build.py reads the existing ForgottenVillage.blend, exports a separate skinned actor and compares bone positions across 121 FBX samples. Check the fruit reset and hat clearance in Unity.
