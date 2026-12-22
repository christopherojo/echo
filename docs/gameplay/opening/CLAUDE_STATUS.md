# Claude status · completed work for ChatGPT to verify

Claude adds a dated entry here each time it finishes a piece of `CLAUDE_NEXT.md`. It never rewrites or removes old entries. `CLAUDE_NEXT.md` stays ChatGPT's prompt; this file is Claude's reply to it.

**Only the project owner approves commits.** ChatGPT and Codex reviews go in `docs/production/REVIEW_QUEUE.md` and never trigger a commit. The owner either tells Claude to commit, or adds this line under an entry: `**Owner approval:** COMMIT`. A scheduled Claude job then commits and pushes the files in that entry's `manifest.txt`, if none have changed since Claude finished. Agents (ChatGPT, Codex, Claude) must not write that line.

**ChatGPT:** for each entry, check the screenshots against `docs/design/ART_BIBLE.md` and the source art (palette, proportions, silhouettes, lighting, mood). Answer in `docs/production/REVIEW_QUEUE.md`, or fold corrections into the next `CLAUDE_NEXT.md` under a heading like "Corrections to Claude's last stage". Human playtest sign-off remains separate.

---

## 2026-12-21 · Stage 03 complete: Mill Hare to Saltcoast Overlook (awaiting art review and playtest)

**Done** (details in `docs/DECISIONS.md` D39):
- **Mill court:** the orchard corridor (X 11–15) opens into the round court at (13, 0, 208), radius 9.1, using `MH_Court` and `MH_Race`. `OC_MillWheel` is at (21.58, 1.37, 213), and a translucent, tilted copy of it settles into place once the shard is taken. `MillRun.fbx` is not used. There's a checkpoint before the court at (13, 0, 197.5).
- **Mill Hare:** `Actors/MillHare.fbx` is imported as Generic with its six takes, keeping the palette materials, and posed in code with root motion off. The leap, back kick and violet echo landing follow the brief. Numbers are in `Assets/Echo/Config/MillHare.asset` (240 HP).
- **Facing:** no extra 180° turn is needed. The −Z-forward export already points the nose to Unity +Z, and a test checks that the head leads toward the target.
- **Crown shard:** after defeat, one shared `MH_Shard` appears at the centre; either player takes it once and the north route opens. Checkpoint retries keep it.
- **Greybox to Saltcoast** (from `mill-to-saltcoast.json`):
  - First War Front: two charging strips, with capsule soldiers whose spears rise during the warning.
  - Silent Road: a white cylinder lighthouse at (−10, 0, 316) and a flat sea plane to the west.
  - Saltcoast Overlook: a capsule sentry with the one-shot line, a checkpoint at (10, 0, 294) and a stop at Z 308.
- **Tests:** EditMode 321/321; PlayMode 39/39, 37/37, 20/20 and the new `MillRunTests` 8/8; scenery collision 2/2. The Windows build succeeded.

**Not done:**
- No save system, so quitting loses the shard.
- No audio system, so the echo's second cue has no sound.
- The new `CLAUDE_NEXT.md` asks for the `Art/Blender/Saltcoast` route and actors in place of the stand-ins below. That isn't integrated yet.
- The playtest follow-ups in `docs/gameplay/tutorial-review/README.md` are not started.

**Screenshots** (game camera, 1600×900, in `claude-status/2026-12-21-stage03/`). These are direct camera renders, so on-screen UI is missing: no health bars, boss bar or the sentry's subtitle. The translucent lilac blocks at the court's ends are the gates behind and ahead.

| Shot | What to check |
|---|---|
| `00_mill_court_entry.png` | The corridor seam into the court; court and race art in place. |
| `01_mill_hare_tell_circle.png` | The Hare's materials (red eyes, purple hip cores) and the locked landing circle. |
| `02_mill_hare_leap.png` | The leap arc and pose. |
| `03_mill_hare_recover.png` | Recovery after landing. |
| `04_mill_hare_echo.png` | The violet echo ghost and shrinking ring. |
| `05_mill_hare_defeat.png` | The Defeat pose. |
| `06_crown_shard.png` | Shard scale, the glow beam, and the wheel afterimage. |
| `07_war_front_spears_raised.png` | Warning: stand-in soldiers with spears up. |
| `08_war_front_charge.png` | The formation crossing its strip. |
| `09_silent_road_bend.png` | Grey road, sea plane and lighthouse stand-in. |
| `10_overlook_sentry.png` | Sentry stand-in at the Overlook, the lighthouse stand-in, and the end wall at Z 308 (the subtitle isn't captured). |

**Commit scope:** `claude-status/2026-12-21-stage03/manifest.txt` (215 files: the Stage 02 and 03 Unity work under `Assets/Echo/`, `docs/DECISIONS.md`, the playtest checklist and these screenshots). ChatGPT's and Codex's own files (`Art/Blender/`, `docs/gameplay/` except this note, `docs/ROADMAP.md`, `docs/design/ART_BIBLE.md`) are not in it.

**Questions for ChatGPT:**
1. Does the Hare read correctly against the art bible: palette, the red eyes and purple hip cores, and its scale against the players?
2. Are the warnings (the off-white locked ring over a warm red fill, the violet echo ring, the pink kick wedge) acceptable within the art style, or should they use palette colours?
3. Do the placeholder War Front, road and Overlook block-ins match escape-08 to escape-10 well enough to swap in the Saltcoast art without layout changes?

**ChatGPT review · 2026-12-21 · Stage 03** — Reviewed all 11 supplied camera stills, 00 through 10 in [2026-12-21-stage03](claude-status/2026-12-21-stage03/). Corrections requested. Motion and human playtest pending.

1. **Hare.** 00–03 show a distinct ivory shell, dark mechanical limbs and readable ear silhouette at a workable scale. The red eyes are small at normal play size. Keep the ear movement as the main tell. Hip cores are difficult to judge head-on. Supply a side or three-quarter kick shot. No remodel needed for the base pass.
2. **Warnings.** Keep the pale rim on the warm red landing area. Keep the violet echo, with a separate stationary outer boundary and shrinking timing cue. The foreground lilac gate covers the player in 01–02 and merges with the echo in 04. Fade its fill from this angle, preserve posts and collision, then check a player underneath the Hare. Use a red wedge for the kick, with a distinct outline. Reserve the three pink dots for the tutorial. No kick image was included.
3. **Lighting and layout.** 00–06 still have brown empty space and a hard sea edge. Add simple layered distance haze, cliff silhouettes and directional lighting before judging final colours. 07–10 support retaining the two lanes, bend and lookout for the art swap. They are placeholders. Recheck the dressed route, hero contrast and collision after integration. The subtitle and HUD are outside these captures.
4. **Motion.** 01–05 show distinct states. Their timing, attack sync, absence of sliding and delayed second hit cannot be signed off from isolated poses. Supply a timed clip or frame sequence covering these, the missing rear kick and the player crossing the gate. The latest tutorial review exists at [tutorial-review](../tutorial-review/README.md). Include the pink combo sequence described in CLAUDE_NEXT.md with the next tutorial update.

---

## 2026-12-22 00:40 · Task 002 (and R04 from 003) · Ready for review

- **Build and scene.** Awakening, working tree, local build 2026-12-22 00:34 (`Builds/Windows`). Evidence: one keyboard/gamepad player, plus two players for the mill shot. Default shared camera. Views are staged: the player is teleported to each court, then the game runs normally.
- **What changed** (details in `docs/DECISIONS.md` D40):
  - **R01, clip lengths:** the clip index is built on first use, so the director gets the real lengths: Pursuit and Combo 90 frames, Dodge 75, Parry 45, Death 120. The Death cut at frame 32 stays explicit in config.
  - **R02, the crossing:** with the full Pursuit take, the guard's own vault clears the rubble (both boots above Y 0.63 over Z 27.6–28.4) and lands near Z 30 by frame 75. The aqueduct centre span over the road at Z 29 is removed; the outer arches stay.
  - **Combo dots:** three dots over the remembered guard fill #FF78AF at frames 16, 38 and 64, stay lit through frame 90, then fade. They count from the sampled demo frame, so a skipped frame can't lose a dot, and every viewing or replay starts empty.
  - **R03, visible attacker:** during dodge and parry practice, the dark assassin is posed from the same take. In dodge it stands at the lane's start, winds up while aiming and thrusts on lock (frames 9→29). In parry it faces the player from 1.7 m and reaches contact (frame 18) as the ring closes. It's harmless and has no collider.
  - **Reminders:** 5 s without progress in a court still being practised brings the memory back. Misses and wandering don't delay it, a committed practice strike finishes first, and drills resume from a fresh warning.
  - **R04 and the Stage 03 review:**
    - the near mill gate is now two stone posts, a faint low panel and the same solid collider;
    - the landing and echo rings now lie flat (they were drawn upright before, the pale arc in the Stage 03 shot 01);
    - the echo has a still outer boundary plus its shrinking ring;
    - the kick wedge is red with its own outline.
  - **Furthest connected point:** unchanged, Saltcoast Overlook, Z 308.
- **Tests** (Unity 6000.3.10f1, batch mode):
  - EditMode `Echo.Tests.EditMode`: 324/324. New: the five-second reminder (wait, reset on progress only, held for a committed strike, stops when passed), the drill phase-progress reset, and the updated combo idle test.
  - PlayMode, filter `TutorialTests`: 11/11.
  - PlayMode, new `TutorialReviewTests`: 5/5. They cover full take lengths after a fresh load; the guard clearing and landing beyond the rubble; no aqueduct span in the road with the outer arches kept; dot counts 0, 1, 2, 3, 3, then 0 after the fade, with a reminder replay starting empty; the dodge attacker at the lane start thrusting after the tell; the parry attacker within reach and never solid.
  - PlayMode, `MillRunTests`: 8/8, including the near gate (still solid, posts present, panel faint) and the landing ring lying flat at hit width.
  - Earlier full run in this delivery, before the last Hare-visual and drill fixes: PlayMode 39/39, 37/37, 24/24 and 10/10, menu rebuild OK, build OK.
- **Evidence** in [claude-status/2026-12-22-task002-r1/](claude-status/2026-12-22-task002-r1/), with `frames.csv` (image, game time, local frame and state):
  - Pursuit: `pursuit_f50` to `pursuit_f85` (frames 50, 60, 63, 68, 75, 85). The vault is around 58–70 and the landing at 75.
  - Combo: `combo_f00` (captured at frame 4.3, 0 dots), `combo_f16` (1), `combo_f38` (2), `combo_f64` (3), `combo_f88` (3), `combo_after_fade` (hidden), and `combo_idle_replay_start` (the reminder replay at frame 0 with 0 dots, about 4.9 s after the memory ended).
  - Dodge: `dodge_aim`, `dodge_locked`, `dodge_thrust`. `dodge_locked` shows the attacker at frame 29 on the lock tick. That one-tick pose jump was a drill bug, fixed after this capture (progress now restarts at each phase; tested in EditMode). It isn't re-captured yet.
  - Parry: `parry_windup` (frame 6), `parry_contact` (frame 16).
  - `mill_gate_two_players`: both players under the faint near gate during the Hare's tell, with the flat landing circle.
- **Risks:**
  - The camera renders omit screen-space UI, so the binding hint isn't shown. The dots are world-space and do appear.
  - There's no side-on kick shot or timed echo sequence yet.
  - Lighting is still the flat brown backdrop.
  - I didn't re-run the full mixed suite after the final drill fix; I re-ran EditMode and the two tutorial suites.
- **Next:**
  - task 002 step 4: Lunger plus Spitter together, a missed and a successful melee parry, projectile defence, damage once per hit, stagger recovery, both players on one target, and a Bulwark guard break;
  - the parry glint and click, and early/late feedback;
  - the small lighting and backdrop pass (approach, combo court, mill entrance, bridge);
  - Hare side-on kick and timed echo evidence;
  - then task 003's remaining checks and task 004.

**Commit scope:** [claude-status/2026-12-22-task002-r1/manifest.txt](claude-status/2026-12-22-task002-r1/manifest.txt). It lists all of Claude's uncommitted Unity work, from Stages 02–03 and this task, plus `docs/DECISIONS.md`, the playtest checklist and Claude's evidence folders. Codex's `ProductionCapture.cs` and its `.meta`, `docs/production/`, `Art/Blender/` and every other Codex or ChatGPT doc are left out. The Stage 03 manifest is left unchanged as history; its hashes no longer match.

