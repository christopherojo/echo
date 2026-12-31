# Mirror Ray · the sides are the targets

[Arrival](Surface.png) · [Breach](Breach.png) · [Low wing](DuoScythe.png) · [Two flanks](DuoExpose.png) · [FBX](MirrorRay.fbx) · [Scene](MirrorRay.blend)

A 14.7 m span inside a 16 m court. Place at (0.8,0.55,30.75) in [Salt Pans](../Pans/README.md). Its body rises and sinks relative to this fixed pivot. Keep the central shell invulnerable. Attack the outer brass-ringed relays from either side. One player can finish from either side. Partners can cover both. Use a single health pool and deduplicate hits from the same swing. No dual-player requirement.

1. Surface once over 48 frames without damage. A distant preview from the causeway can reuse the rise. Loop Glide. Darken the reflected shadow beneath the ray so the ivory contours remain visible.
2. Breach signals at frames 14–22. Mark the central landing with rising ripples. At frame 50 (1.63 s) resolve a single body impact, never the entire wingspan. Keep the two dry shelves safe from this splash. Chain into Expose without a jump in body height.
3. Expose leaves both outer relays at about 0.84 m until frame 46. Swords should connect beside the wing. At 58 return to Glide. The linked co-op images use stationary scale stand-ins.
4. Scythe raises one wing through frame 23, banks, then sweeps low on local +X around frames 30–36. Warn the affected side with a sharp outline before committing. Test a roll and retreat on that side. The opposite wing is safe. Never rotate the entire arena hitbox. Rotate wrapper between cycles only with a new clear facing cue.
5. Queue Settle from the low pose on defeat. Stop damage immediately, clear queued actions and lower the machine into the pool. The shared shard should appear on dry stone independently. Reset the relays on retry.

[Relay centres](relays.json) and [core and tips](paths.json) list per-frame local coordinates in metres [X, height, forward], assuming Blender −Y faces forward. Frame 1 is zero seconds at 30 fps. Check handedness against the visible low side before binding. Use measured local centres or attach receivers to Fin-1_4 and Fin1_4. Do not make the entire wing vulnerable. Reimport checked 21 bones, skin coverage, six durations, and sampled both tips and core within 5 mm at every frame. External movement, wave effects, impact zones, cues and controller logic require Unity. Rebuild with build.py then duo.py in Blender 4.2. Duo uses the existing licensed guard motion source.
