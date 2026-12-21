# Enemy sheet: Lunger

## Role
- **Family:** hollow echo
- **Where it appears:** everywhere, the most common enemy; the training ground and Level 01 now
- **Its job (D26):** teaches dodge-rolling a telegraphed attack, then punishing the long recovery
- **What it punishes:** standing still in front of it; attacking into its wind-up from too far away
- **Pairs well with:** Spitters (dodging one lunge into a shot), the Bulwark's phase-two summons

## Behaviour
| Attack | Wind-up (s) | Active (s) | Recovery (s) | Damage | Parryable | How you read it from the body |
|--------|-------------|------------|--------------|--------|-----------|-------------------------------|
| Lunge | 0.6 (stops turning 0.25 before) | 0.15 | 0.8 | 15 | Yes | Sinks into a deep crouch, blade drawn back low behind the hip, free hand reaching forward; its afterimage appears at the spot the lunge will end, in the thrust pose |
| Wide cut | 0.75 (stops turning 0.15 before) | 0.2 | 0.7 | 12 | Yes | Rears up tall, blade hauled high out to the side, back shoulder turned; its afterimage shows the end of the swing |

- **Choosing:** wide cut within 1.7 m, lunge beyond; never the same one three times in a row.
- **Turns:** while another Lunger attacks the same player, it circles at 3.4 m.
- **Movement:** jogs straight at the nearest player (3.5 m/s; players run at 7).
- **Reaction to hits:** light hits never stop its attacks; otherwise a 0.2 s flinch. Heavies and the combo finisher:
  0.4 s stagger, sliding step. Parried: stumbles back for 1 s with its blade arm thrown up.
- **Health:** 40 (three or four light hits).

## Look
- **Silhouette:** a hunched, gaunt figure leaning forward, one long blade held low in front, ragged hood.
- **Size relative to the player:** the same body, but hunched, so its head sits lower than the player's.
- **Palette:** ash grey-violet body and cloth, a blank cracked mask, network-glow fragments flaking off its edges, a
  danger-red edge on the blade (the striking part).
- **Reference for feel:** a fencer's lunge (long, low, committed); the hunched militia of old ruins.

## Name
- **Working name:** Lunger
- **Final name:** (with the user)

## Status
- [x] Graybox behaviour in game
- [x] Tuned in the training ground
- [x] Model and animations (first pass, 2026-12-21)
- [ ] Playtested
