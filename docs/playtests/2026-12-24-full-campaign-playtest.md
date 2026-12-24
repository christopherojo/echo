# Owner Full-Campaign Playtest Notes & Master Issue Compilation (2026-12-24)

**Audience:** All AI agents (Antigravity/Gemini, Claude, Codex) and the project owner.
**Source:** Owner hands-on playtest of Wave 8 (`gemini/integrated-wave8` @ `1a10eeb`, Windows `Builds/Windows/Echo.exe`) across all 10 stages (`Awakening` through `OldCapital`), with 9 attached gameplay screenshots saved under [`2026-12-24-full-campaign-playtest/`](2026-12-24-full-campaign-playtest/).
**Story & presentation benchmark cited by owner:** *Hyper Light Drifter* opening & memory visions ([reference longplay](https://www.youtube.com/watch?v=yMThxt5d130)).
**Wave 9 Resolution Status (2026-12-24):** All **48 / 48** issues (`PT-01` – `PT-48`) implemented across 6 parallel tracks, independently audited & rebuilt to the Greenwood / Lost Valley craft bar, and integrated on `gemini/integrated-wave9` (`906/906` EditMode, `116/116` PlayMode across 12 integrated suites, `0` C# warnings, `0` shader warnings).

Every single playtest finding below has a unique ID (`PT-01` – `PT-48`), exact owner requirement, screenshot reference (where applicable), and assigned Wave 9 / Wave 10 track.

---

## Global Systems, Combat, UI & Audio (`PT-01` – `PT-12`)

- **`PT-01` · Directional Parry Only** *(Wave 9 Track 1)*
  - Players must only be able to parry incoming attacks coming from the direction they are facing. Pressing parry while facing away from the attacker must take the hit.
- **`PT-02` · Strategic Echo Flask Healing (Cap 3 + Hold 1.5 s)** *(Wave 9 Track 1)*
  - 5 flasks is too generous — cap Echo Flasks at **3 max** (starting 2, max 3).
  - Drinking must take longer so healing is strategic: allow slow walking while **holding `Q` / `LB` for `1.5 s`** to complete the heal (releasing early or getting staggered cancels without healing).
- **`PT-03` · Moving Platform Mid-Air Jump Suspension Glitch** *(Wave 9 Track 1)*
  - Jumping on moving platforms (Highmarch lifts, Ashforge hoist, Fenlight floating platforms, Greenwood moving platforms) leaves the character suspended/stuck half-airborne in mid-air. Fix rider physics / grounding across all moving platforms.
  - Evidence: [`07_ashforge_hoist_air_suspension.jpg`](2026-12-24-full-campaign-playtest/07_ashforge_hoist_air_suspension.jpg)
- **`PT-04` · Full Keyboard & Gamepad UI Navigation (Zero Mouse Required)** *(Wave 9 Track 2)*
  - Players must never need a mouse. On `StageTravel` and all overlays, `WASD` (`A` left, `D` right) / Stick / D-pad must select between `Chapter Page` and `Ready`, and Attack (`J` / `Enter` / Gamepad `A`) confirms — matching controller input seamlessly.
- **`PT-05` · Both Players Must Click Ready in 2P Co-op** *(Wave 9 Track 2)*
  - When 2 players are connected, **both Player 1 and Player 2** must confirm Ready (`P1 Ready ✓` + `P2 Ready ✓`) before advancing to the next stage.
- **`PT-06` · Stage Stats Screen: Per-Stage Collectibles, 2P Winners/Losers & On-Demand Stats Button** *(Wave 9 Track 2)*
  - Every stage stats page currently implies missing collectibles even where none existed — update `StageSummaryPanel` to show the **exact stage collectible name and `found / total`** (and ensure Easter eggs / Golden Hares exist across **all** stages!).
  - Clearly highlight **Winner / Loser** (or MVP crown) per category and overall when 2 players are connected.
  - Add an **on-demand Stats button / Pause-menu Stats view** (plus keyboard/pad shortcut) so players can check their stats anytime mid-run.
- **`PT-07` · Breakable Crates & Boxes Across All Levels** *(Wave 9 Track 1)*
  - Decorative crates/boxes placed throughout every stage should be breakable when struck, with roughly **1 in every 15 boxes** dropping a Health Orb, EXP burst, or Echo charge.
- **`PT-08` · Consistent Shared Checkpoint Visual (Campfire / Beacon Symbol)** *(Wave 9 Track 1)*
  - Checkpoints are not clear enough across stages — give **every checkpoint** a consistent, unmistakable shared visual identity (warm crackling stone-ring campfire / glowing sanctuary symbol) so players always recognize where they will respawn.
- **`PT-09` · Proximity Enemy Spawn-In Across All Levels** *(Wave 9 Track 1)*
  - Enemies must not stand visibly idle in the far distance (e.g., Ashforge). Across all stages, enemies should stay hidden until players approach their encounter area, then emerge from the ground or a puff of violet echo smoke.
- **`PT-10` · Universal Boss Crown Piece Drop, Crown Progress Screen Animation & Open-Path / Dark-Cave Exits** *(Wave 9 Track 2 + Stage Tracks)*
  - **Every boss** (Mill Hare, Guard-lord, Mirror Ray, Clockhorn Ram, Kiln Pangolin, Lantern Heron, Belfry Stag, Valley Hounds, Lantern Keeper) must drop a glowing floating **Crown Piece** on defeat (just like Mill Hare) that players walk over to collect before proceeding.
  - Picking up a Crown Piece must play a crisp **Crown Progress Animation** pulling up the crown diagram, filling the newly recovered shard slot into place, then smoothly fading away so play resumes.
  - **Every stage exit** must continue along a path leading off-screen or into a cave fading to darkness before triggering the transition — never walking into a dead-end wall or circle.
  - *(Lower-priority backlog note from owner: consider periodic minion spawns during boss fights in a follow-up tuning pass.)*
- **`PT-11` · Comic Story Panels Overhaul & HLD-Style Memory Vision Context** *(Wave 9 Track 2)*
  - Fix the zoom/Ken Burns shift in `StoryPanelOverlay` that makes the whole page shift on Next — keep the page frame locked and cleanly expand/reveal each new panel in place!
  - Rewrite comic panel text so it tells **what memory was recovered from defeating the boss, how much the character remembers, and why the next guard/foe matters** (not generic summaries of the next zone). Fix the crown piece count in Greenwood's comic section!
  - Add a richer *Hyper Light Drifter*-inspired opening story sequence & post-boss Crown Piece memory recovery vision beats.
- **`PT-12` · Semi-Transparent Camera Occlusion (No Vanishing Assets) & Enterable Houses** *(Wave 9 Track 1 + Track 3)*
  - Assets currently vanish abruptly at certain camera angles (`CameraOccluderFade`). Replace hard disappearing with smooth **semi-transparent alpha fading** so geometry never crudely pops in and out.
  - Village houses with open doors must have proper interior collision so players can walk inside, with their roofs/front walls smoothly fading semi-transparent while a player is indoors.

---

## Stage 01 · Awakening & Tutorial (`PT-13` – `PT-22`)

- **`PT-13` · Fix Awakening Opening Camera Moving Opposite the Player** *(Wave 9 Track 3)*
  - Camera in Awakening moves in the opposite direction of the player for some reason — diagnose `AwakeningDirector` / `SharedCameraRig` / `Cinemachine` framing and restore intuitive follow.
- **`PT-14` · Awakening Cleanup: Remove Stray Gold Circle, Floating Yellow Bridge Houses, Blocking Bricks & Extend Post-Hare Terrain** *(Wave 9 Track 3)*
  - Remove the useless **random golden circle in the bottom-left** of the tutorial & parry area.
  - Remove the **floating yellow houses** on the bridge section.
  - Remove the **collisionless bricks** blocking the path in the assassin-kills-you area.
  - Add proper collision to the **hill just before Mill Hare**.
  - Extend the terrain **much further past the Mill Hare arena** so the camera never sees the edge of the map.
  - Strengthen atmospheric **edge fog** across the entire Awakening stage for stronger mood lighting.
- **`PT-15` · Complete Interactive Tutorial Remake (2P-Required)** *(Wave 9 Track 3)*
  - **Jump brick:** Players can currently walk around the brick meant to teach jumping — block the sides so players MUST jump over it.
  - **2P co-op gate:** In 2-player mode, **both players must pass every tutorial section** before continuing.
  - **Dodge lesson:** Make the shadow deal real damage with a fast attack you can't just walk around, require **3 consecutive dodges** to pass, and follow immediately with a **Heal pickup/lesson** so players learn what heals look like and recover their HP.
  - **Parry lesson:** Remove the stray gold circle and require **3 consecutive successful parries** to pass.
  - **Assassin-kills-you memory:** Currently stays on screen for only 0.5 s — keep it visible and **slowly fade it out over 5 seconds**.
  - **Dedicated spacious full-mechanics tutorial:** Remove the cramped/hard-to-notice floating charms & heavy dummy from the narrow bridges and give **Heavy & Charged Heavy**, **Hit-Bell → Dodge-Attack → Second Bell**, **Jump-Slam ground target**, **Aerial Slash target**, **Planted Echo**, and **Echo Flask** proper, unmistakable, dedicated space in the revamped Awakening tutorial area!
- **`PT-16` · Awakening & Bridge Terrain Depth Overhaul + Enterable Houses** *(Wave 9 Track 3)*
  - Upgrade Awakening's opening & bridge terrain so it matches the depth, verticality, and craft complexity of Greenwood and Highmarch (and make the bridge stretch feel purposeful rather than an ugly empty straight line).
  - Fix collisions on open-door village houses so players can walk inside with smooth semi-transparent walls.

---

## Stages 02–03 · War Front, Saltcoast & Salt Pans (`PT-23` – `PT-31`)

- **`PT-23` · War Front Active Attacking Soldiers, Clear Opening & Better Checkpoints** *(Wave 9 Track 4)*
  - Add more soldiers and **active attacking soldiers** to the War Front so getting past them is a real combat challenge, not just an easy-to-walk-around animation.
  - Clarify/remove confusing opening & sentry ("that's who killed the king") animations that look out of place.
  - Remove the useless zero-threat first checkpoint and add a **checkpoint right after the `CustomsMachine` fight**.
- **`PT-24` · Replace Saltcoast / War Front "Dying Trumpet" Music with Coastal Maritime / Sea-Shanty Theme** *(Wave 9 Track 4)*
  - Replace the current grating WarFront/Saltcoast music with a spirited, atmospheric **coastal maritime / sea-shanty** theme (strings, rhythmic cello/accordion pulse) that fits *Echo*'s style.
- **`PT-25` · Saltcoast Floating Cliffside Houses, Walkable Grass & Lethal Deep Water** *(Wave 9 Track 4)*
  - Ground the cliffside market houses currently floating over the water edge ([`01_saltcoast_floating_house.jpg`](2026-12-24-full-campaign-playtest/01_saltcoast_floating_house.jpg)).
  - Allow walking on coastal grass and make jumping/falling into deep water below deal heavy damage / kill.
- **`PT-26` · Twin Bells Expansion + Purple Echo Essence Orb + CustomsMachine Arena, Stride & 360° Spin-Topple** *(Wave 9 Track 4)*
  - Expand the claustrophobic Twin Bells court and place a glowing **floating purple Echo Essence orb** above the center spring to visually show Echo recharge.
  - Expand `CustomsMachine`'s claustrophobic yard, replace his vibrating movement with true heavy stride motion, increase his turn speed, and add a **360° Shield Spin Knockback** when a player gets behind him that knocks players back and makes him **topple over and struggle back up**.
- **`PT-27` · Dry Tide Wave Overhaul & Remove Blue Arrows** *(Wave 9 Track 4)*
  - Remove the ugly blue ground arrows ([`02_saltcoast_wave_blue_arrows.jpg`](2026-12-24-full-campaign-playtest/02_saltcoast_wave_blue_arrows.jpg)).
  - Instead of teleporting in flat, animate the wave **rising from the ground at a 45° angle** before sweeping across faster and more frequently.
- **`PT-28` · Crab Corner Camera Blocker Fix & Flowing Water Barrier** *(Wave 9 Track 4)*
  - Remove/fade the huge mustard-yellow asset blocking the camera at the crab corner ([`03_saltcoast_crab_camera_blocker.jpg`](2026-12-24-full-campaign-playtest/03_saltcoast_crab_camera_blocker.jpg)).
  - Replace the hidden/ugly yellow barrier lines with **continuously flowing water that pushes players off the edge** and only stops once both crab waves are defeated.
- **`PT-29` · Guard-lord & Mirror Ray Crown Drops, Open-Path Exit & SaltCoast→Highmarch Diorama** *(Wave 9 Track 4)*
  - Guard-lord and Mirror Ray must both drop floating glowing **Crown Pieces** on defeat; Mirror Ray should **dive back into the water and swim away** leaving its Crown Piece behind.
  - Replace Saltcoast/SaltPans' dead-end circle exit with a **continuous path leading off-screen left** into the transition.
  - Re-render the **`SaltPans → Highmarch`** connecting-road diorama so it unmistakably shows the **Salt Coast on the left transitioning into snowy Highmarch on the right** (not mostly snow).

---

## Stages 04–05 · Highmarch & Buried Pass (`PT-32` – `PT-37`)

- **`PT-32` · Highmarch Falling Bridges (0.5 s One-Shot Trigger)** *(Wave 9 Track 5)*
  - Once anyone steps on a crumbling Highmarch bridge, it must fall after **0.5 s regardless of whether the player stays on it**.
- **`PT-33` · Highmarch Enemy-Locked Levers, Gate Cutscene, Stair Bridge & Broken Double Doors** *(Wave 9 Track 5)*
  - Lock levers until all room enemies are defeated.
  - When the gate grinds open, trigger **full-screen shake + a brief camera cutscene** showing the gate above slowly opening before returning to the cave.
  - Remove the unnecessary walk-through last wooden bridge piece overlapping the stairs ([`04_highmarch_bridge_stairs_overlap.jpg`](2026-12-24-full-campaign-playtest/04_highmarch_bridge_stairs_overlap.jpg)).
  - **Fix the broken double doors at the end of Highmarch**: solid collision while shut, open cleanly when unlocked, and reliably transition into Buried Pass!
- **`PT-34` · Clockhorn Ram Overhaul: Falling Cover Rocks, Top-to-Bottom Avalanche, Stamp Rock-Break & Dark Cave Exit** *(Wave 9 Track 5)*
  - When the Ram leaps onto the mountain, **boulders fall from the sky onto the arena first** (providing cover instead of static pillars), then you **see/hear it stomping its legs with screen shake** as the **avalanche sweeps top-to-bottom** down the mountain across the arena.
  - Its stamp attack shatters ground boulders and causes fresh rocks to rain down.
  - On defeat, drop its **Crown Piece**, **hop away up/down the mountain**, and open a **dark cave exit** fading into Ashforge.

---

## Stage 06 · Ashforge (`PT-38` – `PT-42`)

- **`PT-38` · Lava Mains Rise/Fall, Bottom-Main Easter Egg, Random Spoke, Molten Bucket Clarity, Valve Cutscenes & Hoist Wall** *(Wave 9 Track 5)*
  - Animate lava mains rising slowly from the lava and sinking back down; add a hidden **Easter Egg** reward for permanently activating the bottom main.
  - **Randomize the required spoke** on every run so players must pay attention.
  - Make the **lava bucket** unmistakably show **empty vs. glowing molten-full** after pouring under the tap, with clear visual cues for hitting it under the tap and over the hubs.
  - Trigger a brief **camera focus / cutscene** whenever valves turn so players immediately see what the middle & left valves changed ([`05_ashforge_middle_valve.jpg`](2026-12-24-full-campaign-playtest/05_ashforge_middle_valve.jpg), [`06_ashforge_left_valve.jpg`](2026-12-24-full-campaign-playtest/06_ashforge_left_valve.jpg)).
  - Fix the fake wall near the hoist ([`07_ashforge_hoist_air_suspension.jpg`](2026-12-24-full-campaign-playtest/07_ashforge_hoist_air_suspension.jpg)) and add clear visual movement cues guiding players to the hoist.
- **`PT-39` · Kiln Pangolin Scale-Break Clarity, 10% Heal Drop, Crown Piece & Dark Tunnel Exit** *(Wave 9 Track 5)*
  - Clearly show what breaking scales does (exposed glowing molten weak-spot + clear damage boost feedback) and give each broken scale a **1-in-10 chance to pop a Health Orb**.
  - Drop its **Crown Piece** on defeat and continue the exit path longer into darkness before transitioning to Fenlight.

---

## Stages 07–08 · Fenlight & Greenwood (`PT-43` – `PT-45`)

- **`PT-43` · Fenlight Floating Water Reflections & Clear Underwater Exploration** *(Wave 9 Track 5)*
  - Fix the detached floating vertical post-reflection streaks in the marsh water ([`08_fenlight_floating_reflections.jpg`](2026-12-24-full-campaign-playtest/08_fenlight_floating_reflections.jpg)).
  - Make the central underwater basin **clear, transparent, and non-reflective** (smoothly turning transparent as you wade in) so players can clearly see and explore submerged routes without confusing it with Saltcoast's lethal deep water.
- **`PT-44` · Lantern Heron Visibility-Per-Lamp Mechanic, Crown Piece & Dark Cave/Path Exit** *(Wave 9 Track 5)*
  - Make the Echo Heron start ghostly/near-invisible in the dark and become **progressively more opaque and readable with each lit arena lantern**, with clear visual feedback tying lantern-lighting to revealing her.
  - Drop her **Crown Piece** on defeat and extend the exit into a fading path/cave to Greenwood.
- **`PT-45` · Greenwood Levers, River Hazard/Log Ride, All-Stage Easter Eggs & Belfry Stag** *(Wave 9 Track 5)*
  - Adjust moving platform gaps so players **cannot bypass the levers** by jumping platform-to-platform.
  - Allow falling off the bridge into the river (taking damage or riding logs back to the earlier area).
  - Ensure **hidden Easter Eggs / Golden Hares exist in EVERY stage** (including Greenwood!).
  - Give **Belfry Stag** more randomness in tree spawns, escalating falling branches at lower HP, Mill-Hare-style disintegration, Crown Piece drop, and an open continuing exit path.

---

## Stages 09–10 · Lost Valley & Old Capital (`PT-46` – `PT-48`)

- **`PT-46` · Lost Valley Final Boss Bridge Wall Fix, NPC Quest Prompts, Ferris Wheel Both-Ways Hitbox & Harder Enemies** *(Wave 9 Track 6)*
  - **CRITICAL BLOCKER:** Remove the stone parapet / invisible wall blocking the end of the bridge into the Two Hounds boss court ([`09_lostvalley_boss_bridge_wall.jpg`](2026-12-24-full-campaign-playtest/09_lostvalley_boss_bridge_wall.jpg)).
  - Increase enemy count and combat difficulty throughout Lost Valley.
  - Fix the **Ferris wheel hitbox** so it works on both the way up AND the way down, add a clear visual marker for where to place the crank, and add clear **NPC quest prompts** (e.g., `"Help me with my ferris wheel"`, `"Help with my laundry"`, `"Please share my bread"` + visible progress indicator).
- **`PT-47` · Valley Hounds Boss Overhaul** *(Wave 9 Track 6)*
  - Fix the hounds **running backwards**, scale them up to imposing robotic-beast boss size matching Mill Hare/Ram/Stag, complete their attack/defeat choreography, Crown Piece drop, and open path transition to Old Capital.
- **`PT-48` · Complete Old Capital (`OldCapital.unity`)** *(Wave 9 Track 6)*
  - Finish Stage 10 so it plays like a true finale: populated approach encounters, clear checkpoints, Easter egg / Golden Hare, polished multi-phase `LanternKeeper` final boss, Crown Piece finale animation, and grand ending path.
