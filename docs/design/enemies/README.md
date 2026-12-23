# Enemy sheets

One sheet per enemy, from [../ENEMY_TEMPLATE.md](../ENEMY_TEMPLATE.md). Names are working names (D31). Palettes are
provisional until the tangled zone palette is picked (see [../palettes.svg](../palettes.svg)).

| Sheet | Family | Job |
|-------|--------|-----|
| [Lunger](lunger.md) | Hollow echo | Teaches dodging a telegraphed lunge and punishing the recovery |
| [Spitter](spitter.md) | Network growth | Teaches closing distance and dodging a slow shot |
| [Bulwark](bulwark.md) | Hollow echo (mini-boss) | Tests reading three different wind-ups, poise and baiting |
| [Ramkin, Wayguard, Rimebell](highmarch.md) | Machine animal, hollow echo, network growth | Highmarch's own: a charge to sidestep, a lance to get inside, a fan of ice to stand between |
| [Raker, Pan Skate, the Mirror Ray](saltpans.md) | Hollow echo, machine animal, boss | The salt pans' own: a hook that pulls you in, a glide to jump, and a boss that never lands |

## What the research said, and what we do about it

Sources are listed at the end.

1. **Every attack has three beats: wind-up, active, recovery.** The wind-up (the "opening pose") is the tell. The
   player should be able to name the attack from the wind-up alone. *We:* every attack gets its own wind-up pose,
   not a shared "about to attack" pose. The brains already split wind-up, active and recover; the animation plays a
   clip for each, stretched to the configured time, so tuning numbers never breaks the animation.
2. **Tells should be readable from the body first; colour, icons and sound are backups.** Colour-only tells fail for
   colour-blind players and in busy scenes. *We:* the yellow glow stays, but faint and secondary. The body does the
   telling: a crouch and drawn-back blade, plates opening, a weapon raised overhead.
3. **Similar tells for different attacks hurt legibility.** *We:* the Bulwark's three attacks wind up in three
   different directions: weapon back over the shoulder (sweep), crouch with weapon overhead (slam), head down and
   shoulder forward (charge).
4. **Consistency builds expectations.** The same family telegraphs the same way. *We:* hollow echoes show an
   afterimage of the coming move (D25): a faint ghost of the body in the pose and place the attack will land, which
   then "fills in". Network growths coil and open plates.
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
