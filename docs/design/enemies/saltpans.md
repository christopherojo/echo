# Enemy sheets: the salt pans

Two ordinary enemies and the boss of Saltcoast's salt pans. Names are working names (D31). Numbers are the configs' on
2026-12-23 (`Assets/Echo/Config/Raker.asset`, `PanSkate.asset`, `MirrorRay.asset`); tune them there. Models and clips:
`Art/Blender/Claude/PansFoes/` and `Art/Blender/Claude/MirrorRay/`. The Ray was changed on 2026-12-25 (D68), and that version hasn't been played yet.

![Raker and Pan Skate](../../gameplay/claude-models/PansFoes.jpg)

| | Raker | Pan Skate |
|---|---|---|
| **Family** | hollow echo of a salt worker | machine animal, small kin of the Mirror Ray |
| **Job** | takes your distance away: it pulls you to it | takes your footing away: it comes along the ground |
| **Where** | dry ground: causeways, towers, the wreck | the flooded pans; the tide does nothing to it |
| **Health** | 60 | 35 |
| **Attack** | hook: reaches 2.9 m, 14 damage, drags you in. Sweep within 1.7 m: 3.8 m wide, 12 damage | glide: 8.8 m in 0.8 s, 2.2 m wide, only 0.44 m high, 14 damage, throws you |
| **Wind-up** | 0.83 s; sweep 0.67 s | 0.7 s |
| **Opening** | 1.1 s; 0.8 s after a sweep | 1 s; 1.9 s if it ran into something |

## How you read them
- **Raker:** it lifts the long salt rake overhead for the hook, and swings it back to the side for the sweep. Both glint gold.
- **Pan Skate:** it stops circling, rears its wings up and drops flat on the water. No gold: a glide can't be parried.

## How you beat them
- **Raker:** parry either swing. Or let the hook miss and go in, or let it pull you and hit first: it is open for 1.1 s.
  It climbs after you onto the floes. Lead it down into a wave.
- **Pan Skate:** jump it, then hit it while it turns. A step aside is not enough, because its wings are wide. It dives under a
  smash from the air (D48), so strike it from the ground. A light cut in a jump does 1.6 times and knocks it down.
- **Together:** the Raker wants you to stand still for a parry and the skate wants you to jump. That is the point of mixing them.

## The Mirror Ray
![The Mirror Ray over its pool](../../gameplay/claude-models/MirrorRay.jpg)

It is always moving, and the pool has no safe spot (D49). Its shell turns every blade. Only the brass relay on each flank can be
hurt, and only while its lid is up. All its charge gone, it settles on the water, dives and swims away. It isn't killed.

| Attack | What it does | Answer | Opening |
|---|---|---|---|
| **Rake** | flies low across the pool with one wing in the water, 24 damage | jump the wing, or parry it: the Ray crashes and both lids open | 2.5 s; 3.2 s after a parry |
| **Breach** | dives, follows as a shadow, bursts out where the water swells, 28 damage; ring waves run outward | leave the swell, jump the ring | 2.5 s |
| **Skip** | skips across the pool like a stone, 5.6 m a leap, 28 damage where it touches | stand where it leaps over, or leave its line | 2.4 s |
| **Tail** | swings behind it, 18 damage | jump it, or don't linger behind | none |
| **Slap** | once both relays have given all they can in one opening, it slaps the water with both wings and is off; a ring runs out | jump the ring, or be gone in time | none |
| **Reflection** | from half its charge (90% for two), the reflection rises and repeats the attack from the other side for three quarters of the damage | read both; the reflection's wing can be parried too | none |

- **Charge:** 320 alone, 880 for two. One relay only takes so much in one opening (105 alone, 85 for two), so two players do best with one at each flank.
- **From half for two,** the reflection attacks almost at the same time as the Ray, not after it.
- **Your planted echo is a lure.** Where it wades, violet rings that hurt nobody run over the water. The Ray comes up under them, lies open for
  3.3 s, and its reflection breaks.

## Status
- [x] Behaviour, models and animations
- [x] Placed in the salt pans
- [ ] Art review
- [ ] Playtested by two
