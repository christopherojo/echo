# Enemy sheets

One sheet per enemy, from [../ENEMY_TEMPLATE.md](../ENEMY_TEMPLATE.md). Names are working names (D31). Palettes are
provisional until the tangled zone palette is picked (see [../palettes.svg](../palettes.svg)).

| Sheet | Family | Job |
|-------|--------|-----|
| [Lunger](lunger.md) | Hollow echo | Teaches dodging a telegraphed lunge and punishing the recovery |
| [Spitter](spitter.md) | Network growth | Teaches closing distance and dodging or parrying a laser |
| [Bulwark](bulwark.md) | Hollow echo (mini-boss) | Tests reading three different wind-ups, poise and baiting |
| [Ramkin, Wayguard, Rimebell, the Clockhorn Ram](highmarch.md) | Machine animal, hollow echo, network growth, boss | Highmarch's own: a charge to sidestep, a lance to get inside, a fan of ice to stand between, and a boss to count |
| [Raker, Pan Skate, the Mirror Ray](saltpans.md) | Hollow echo, machine animal, boss | The salt pans' own: a hook that pulls you in, a glide to jump, and a boss that never lands |
| [Stumplash, Leafwing, Tollbell, the Belfry Stag](greenwood.md) | Growths, network growth, boss | Greenwood's own: a root to jump, a fall to step out of, a bell to silence, and a boss that only a post stops |
| [Cinderfin, Hookhand, Slagtoad, the Kiln Pangolin](ashforge.md) | Machine animal, hollow echo, machine, boss | Ashforge's own: fire left on the ground, a hook that drags you far, burning pools, and a ball to send back |
| [Wakeblade, Snuffwing, Falselight, the Lantern Heron](fenlight.md) | Hollow echo, moth, mud-dweller, boss | Fenlight's own: a cut the water repeats, a thief of light, a false lantern, and a bill to answer |
| [Gleaner, Snarebloom, Pipback, the two Hounds](lost-valley.md) | Hollow echo, stone flower, porcelain beetle, bosses | The Lost Valley's own: a low sweep, a trap only a partner opens quickly, a ball to hit with, and two that get each other up |
| [The double, the Lantern Keeper](old-capital.md) | Bosses | The two last fights |

## What the research said, and what we do about it

Sources are listed at the end.

1. **Every attack has three beats: wind-up, active, recovery.** The wind-up (the "opening pose") is the tell. The
   player should be able to name the attack from the wind-up alone. *We:* every attack gets its own wind-up pose,
   not a shared "about to attack" pose. The brains already split wind-up, active and recover; the animation plays a
   clip for each, stretched to the configured time, so tuning numbers never breaks the animation.
2. **Tells should be readable from the body first; colour, icons and sound are backups.** Colour-only tells fail for
   colour-blind players and in busy scenes. *We:* a faint tint (red before a swing, violet before a
   laser) stays as a second cue. There is no pale picture ahead of the body any more (D68). A glint on the blade says when to parry. The body does the telling: a crouch and drawn-back blade, plates opening, a weapon raised overhead.
3. **Similar tells for different attacks hurt legibility.** *We:* the Bulwark's three attacks wind up in three
   different directions: weapon back over the shoulder (sweep), crouch with weapon overhead (slam), head down and
   shoulder forward (charge).
4. **Consistency builds expectations.** The same family telegraphs the same way. *We:* hollow echoes draw their
   weapon back and glint, machine animals lower their heads or scrape, network growths coil and open plates.
5. **Hit reactions say: it registered, how hard, and from where.** Common tiers: a short flinch that does not stop
   the enemy, a stagger that interrupts the wind-up, and a big knockback or knockdown. *We:* light hit = flinch
   (head and chest snap back, step back); heavy hit = a bigger stagger with a sliding step; parried = a long stumble
   with the weapon arm thrown up and wide open (the counter window); boss guard break = drops to a knee.
6. **Hit stop and a short white flash sell the impact.** Already in (`HitStop`, flash). The flash now works on the
   toon material too.
7. **Silhouettes must read at the game camera's distance.** *We:* each enemy has one dominant shape. The Lunger is
   hunched and low with a forward blade; the Spitter is a wide plated bulb on root legs, never human; the Bulwark is
   twice the player's height, broad, with a huge maul.

## Sources
- [Enemy attacks and telegraphing (Game Developer)](https://gamedeveloper.com/design/enemy-attacks-and-telegraphing)
- [Anatomy of an enemy attack in Dark Souls 3 (Game Developer)](https://www.gamedeveloper.com/game-platforms/anatomy-of-an-enemy-attack-in-dark-souls-3)
- [Designing for difficulty: readability in ARPGs (Game Developer)](https://www.gamedeveloper.com/game-platforms/designing-for-difficulty-readability-in-arpgs)
- [Enemy design and enemy AI for melee combat systems (Game Developer)](https://gamedeveloper.com/design/enemy-design-and-enemy-ai-for-melee-combat-systems)
- [Hades II has a legibility problem](https://nex-3.com/blog/hades-ii-has-a-legibility-problem/)
- [The role of animations in hit effects (Game Developer)](https://gamedeveloper.com/programming/the-role-of-animations-in-hit-effects)
- [Direction based hit reaction (devlog)](https://swearsoft.itch.io/jackmclantern/devlog/76709/direction-based-hit-reaction)
- [Half Past Yellow on making enemies for Tempest Tower (Unity)](https://unity.com/blog/half-past-yellow-creating-enemy-visuals-tempest-tower)
- [How to design a recognizable character (Unity)](https://unity.com/blog/design-recognizable-video-game-characters)
