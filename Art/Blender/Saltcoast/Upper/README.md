# Upper Saltcoast · 006

[Customs](Customs.png) · [Dry Tide](Tide.png) · [Duel court](CourtView.png) · [Editable scene](Upper.blend) · [Unity assembly](Upper.fbx) · [Placement list](modules.json)

First playable-scale scenery pass for [beats 04–06](../../../../docs/gameplay/saltcoast/README.md). Run build.py in Blender 4.2 background mode with --python-exit-code 1 to reproduce. Seven new modules share the ten Tide Lock modules and palette. Use the assembly at world zero OR instantiate the list. Reuse identical TL names. Unity metres, Z forward. Floor tops at Y 0.75 throughout. Use flush box floors and continuous boundary blockers, including the outside of both width changes. Keep brass inlays collider-free.

| Unity Z | X | Setup |
|---|---|---|
|359.5–371.5|6–18|Join the lock exit. Keep the centre clear for flanking. Use the arcade posts to bound the fight. Test a shield proxy at (12,0.75,365.5).|
|371.5–375.5|9–15|Blue safe ledge. Show one full warning and sweep before entry.|
|375.5–383.5|9–15|Dry channel. Instantiate FBX/TL_Surge.fbx separately, long axis down Z, centre Z 379.5. Sweep from X 8 to 16 across the lane after the gauge warning. Keep damage inside the channel and restore only the struck player to their last safe ledge.|
|383.5–387.5|9–15|Refill and shared retry point. Never strand the second player across a sealed gate.|
|387.5–399.5|6–18|Duel court. Ring centre (12,0.75,393.5). Bell pivots (9,2.45,398) and (15,2.45,398). Bell overlap interrupts the ward. Allow timeout and parry alternatives. Open the final gate only when onward floor is connected.|

Reimport checks cover individual triangle counts and 50 assembly objects. Runtime collision, current timing, enemies, shortcut, distant scenery and gate logic remain separate. The salt pans beyond the gate need their own route.
