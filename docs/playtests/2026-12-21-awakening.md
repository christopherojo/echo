# Playtest — Awakening, first pass (D36) — 2026-12-21

- **Build / commit:** not yet committed
- **Testers:**
- **Setup:** (solo / co-op, devices used: keyboard, keyboard+mouse, Xbox controller)

Title screen → **Begin**. The first room ends past the broken arch, at a low block across the road (Z 19).

## What to try
- [ ] **Hold forward from the start, then roll.** You should move on the first frame, with no wall at the arch.
- [ ] **Stand still.** The ivory guard sets off after 1.5 s, waits at the arch, and about 6 s later runs again from just ahead of you. After a second missed run a movement hint appears; moving hides it. Nothing completes on its own.
- [ ] **Sprint past the guard.** It should jump to the arch and wait there, never trail behind you.
- [ ] **Co-op: one explores the tree while the other crosses.** Both stay on screen, nothing ends early, and the one who crossed can walk back.
- [ ] **Late join near an edge** (beside a rail on the road, or in a plaza corner). Player 2 should appear on the paving, never outside the rails.
- [ ] **Pause, leave, rejoin, restart.** Pause freezes the guard. If the player who is behind leaves, the opening completes for the rest. Restart starts it all again.
- [ ] **Fresh eyes:** give no directions. Who did they think the runner was? What was repeating? What would they do next?

## Known gaps
- The players' white cloaks are close to the ivory guide; only the sword glow separates them. Compare at the arch.
- No sound, villagers, creatures, petal pulse, wake-up pose or duel yet. The guide's "hold" is the parry pose.
- Completion shows no on-screen message; it moves the checkpoint to the landing and logs `Awakening: party through the arch`.

## What felt good

## What felt bad or confusing

## Bugs

## Tuning changes requested
| Parameter | Old | New | Why |
|-----------|-----|-----|-----|

## Verdict
- [ ] Milestone accepted
- [ ] Needs another pass (list blockers)
