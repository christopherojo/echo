# Draft: echo charges and the planted echo

**Status: sections 1 (charges, trial), 2 (the planted echo) and 2b (against bosses) are built as a test version. The rest is ideas for the user to pick from.** Builds on D25 (planted and parry echo) and D26 (every move has a reason).

## The loop
**Fight well → earn a charge → spend it on an echo.** The same echo that flanks a shielded enemy holds a switch in a puzzle.

## 1. Earning a charge
**Built as a trial 2026-12-21 (D35): skill earns it.** The user asked for a fair suggestion; the numbers are for playtesting.

| What you do | Earns | Why |
|---|---|---|
| Parry | A full charge | The hardest and riskiest move |
| Land the light combo's finisher | A third | Needs good timing, not mashing |
| Stop an enemy's attack with a heavy, or break the Bulwark | A third | Needs good reading of the enemy |
| Plain light hits | Nothing | Mashing shouldn't pay |
| Hits by your echo | Nothing | Otherwise echoes would pay for themselves |

- **Start with 1, hold up to 2.** Enough to plan with, not enough to hoard.
- **Paid on your first move.** Pressing the button and cancelling is free.
- **One swing earns once,** however many enemies it hits.
- **Nothing drains over time,** and charges survive death.
- **Each player has their own** (co-op rule).
- **Later:** puzzle rooms get a network spring that refills you, so a puzzle never needs a fight first.

Not chosen: parry only (players who can't parry would never see the echo), or any hit fills it (rewards mashing).

## 2. The planted echo (1 charge)
**Agreed with the user 2026-12-21: record about 2 seconds, replay automatically, translucent, fades. A test version is built (D34).**

1. Press the echo button (**E** / **RB**). The recording starts with your **first move**, so standing still wastes nothing.
2. For 2 seconds everything you do is recorded: moving, rolling, jumping, attacking. A faint marker stands where you began.
3. The echo then replays it by itself from that spot, sword hits included, and fades.

**Example:** slash a shielded enemy three times, then roll around it. It turns to follow you, and your echo repeats the slashes into its back.

| Rule | Test version |
|---|---|
| Attack still going at 2 s | May finish (up to 0.8 s more), so a last swing isn't cut off |
| You get staggered or die | The recording stops just before it; the echo plays what it has |
| Being hit without a stagger | Recording carries on |
| Pressing again | While waiting: cancels. While recording: replays now. During the replay: replaces the echo |
| Strength | Half damage; staggers and breaks guards like your own hits |
| Can it be hit? | No. It is a memory |
| Aim help | Slides up to 1.5 m toward an enemy as it swings, because your own hits push enemies away. Can be switched off to compare |
| Co-op | One echo per player, in that player's colour |

**In puzzles (not built yet):** the echo loops until you replace it, never uses aim help, and fades if a door has closed in its way.

**Later:** stagger chains. You and your echo together could keep an enemy stuck, twice as much in co-op, so echoes may need a limit on how often they stagger (user agrees this comes down the line).

## 2b. The planted echo against bosses
**Built 2026-12-25 for the last three; the numbers are for playtesting.** From the owner's notes N053 and N054: being the distraction while the echo does the work shouldn't only be used once, and there should be reasons to parry for a charge. Each use follows from what the boss is. It is shown, never written, and never the only way to win.

| Boss | What the echo does there |
|---|---|
| Customs machine | Stands before its shield and holds its gaze, while you go round to the bell |
| Mirror Ray | Stirs the pool: it goes for those waves instead of yours |
| Lantern Keeper | Its stroke counts from where it stands, so it can take the side you leave; and it can strike his crown's points, which would prick you |
| The double | Your echo's strokes are answered like yours, but teach it nothing new |
| **Belfry Stag** | It goes by its ears. An echo's **sword** rings in its bells, and it runs at that, even with a post in between (its eyes would mind the post). Then it stands open, or its rack is caught |
| **Lantern Heron** | In the dark, the echo is the only **light**. It strikes at that, its bill sticks and its body shows. No lantern comes back for it: that stays the reward of a parry or a late dodge |
| **The two Hounds** | The echo is something that **runs**. The nearer one bites into it and can't let go, while the other stands there without its partner, then comes for whoever strikes the held one. It also leads the one on guard away from a fallen one, unless it is already getting it up |

| | Stag | Heron | Hounds |
|---|---|---|---|
| It has to be | At least 5 m from it when the sword rings; it goes for that up to 2 s later | Every lantern out | Within 10 m, and no attack for two under way |
| Open for about | 2 s, or 2.5 s in a post (4 s if a player leads it there) | 2.5 s stuck, about 2 s of it open | 2.1 s; the other waits 0.9 s |
| Falls for none again for | 16 s | 16 s | 20 s, both of them |
| And longer after each time by | 8 s | 8 s | 8 s |

So six times in three minutes at the very most, some twelve seconds of openings: worth a charge, never a fight. The wind-up before the blow stays, so whoever stands near the echo can still be hit. Numbers: `Bait...` in `BelfryStag.asset`, `LanternHeron.asset`, `ValleyHounds.asset`; the rule: `EchoBait`.

## 3. What else a charge could buy

| Idea | What it does | Fits because | Verdict |
|---|---|---|---|
| **Echoed heavy** | Hold a charged heavy with a charge ready: an afterimage lands the same blow again half a second later | Best answer to guards and the Bulwark; simple to read | **Try first after the planted echo** |
| **Wake a memory** | Spend a charge at a network node: a broken bridge, door or platform returns as it once was, for a while | Uses the story's own idea; gives puzzles and exploration a use for charges | **Try in the first puzzle room** |
| Parry echo (D25) | Spend a charge on a parry: an echo counterattacks for you | Already planned (M17) | Later; may make parries too strong if they also earn charges |
| Decoy | Enemies attack your planted echo for a few seconds | Strong in solo play | Part of the planted echo against some bosses (2b) |
| Lend a charge | Give your partner a charge, or bring them back sooner when they fall | Very co-op | Later; needs co-op playtests |
| Healing | Spend a charge to heal | Common in other games | **Avoid:** players would save charges and never use echoes |

**Recommendation:** three uses at most: planted echo, echoed heavy, wake a memory. Each has one clear job: *position*, *power*, *world*.

## 4. How hits should stagger
Built for the Lunger as a trial (2026-12-21). Easy parry-like rewards from light hits made parrying pointless.

| Your move | Lunger attacking | Lunger not attacking |
|---|---|---|
| Light hit | Hurts, doesn't stop it | 0.2 s flinch |
| Combo finisher | Stops it, 0.4 s | 0.4 s |
| Any heavy | Stops it, 0.4 s, big push | 0.4 s, big push |
| Parry | Stops it, **1 s**: room for a full combo | — |

Still to think about:
- Should a parry **also** add bonus damage to the next hit, or is the opening plus a charge enough?
- Should the Spitter follow the same rule? For now every hit interrupts it: reaching it is the challenge.

## 5. First puzzle ideas
1. **Two bells:** two switches must be struck within a second. Plant an echo at one, strike the other.
2. **The long gate:** a gate stays open only while its switch is being struck. The echo keeps striking while you go through.
3. **High switch:** an echo repeats an aerial slash to hit something you can't reach while standing on the plate.
4. **Remembered bridge:** wake a bridge with one charge, then use the second to keep its far switch struck from this side.
5. **Two-faced guardian:** its shield always faces the nearest target. The echo holds its attention while you strike its back.

Co-op versions add a switch or a side rather than changing the rule, so solo and co-op teach the same thing.

## 6. For the user to decide
1. **Earning:** do the trial numbers in section 1 feel fair?
2. ~~**Recording**~~ Decided: your next 2 seconds, replayed automatically.
3. **Other uses:** are echoed heavy and wake a memory the right two?
4. **When:** from the start of the game, or unlocked with the first shard?

## 7. How other games did it (researched 2026-12-21)

| Game | How it works | Cost or limit |
|---|---|---|
| [Devil May Cry 3, Doppelganger](https://devilmaycry.fandom.com/wiki/Doppelganger_Style) | A shadow performs your inputs live. A button makes it lag further behind you. A second controller can take it over | Drains the Devil Trigger gauge while active |
| Ratchet & Clank: A Crack in Time ([PlayStation Blog](https://blog.playstation.com/archive/2009/06/09/spending-and-bending-time-in-ratchet-and-clank-a-crack-in-time/), [Siliconera](https://www.siliconera.com/ratchet-and-clank-take-a-cue-from-cursor10/)) | Stand on a pad, record yourself, and a hologram replays it: holds switches, can fight | Up to a minute each, several at once, only at pads. The hard puzzles were described as optional |
| [Super Time Force](https://www.gamedeveloper.com/design/how-i-super-time-force-i-was-informed-by-quantum-physics) | Rewind and fight beside your past runs | The first prototype collapsed under paradoxes. The fix: changes never leave your past selves worse off |
| [Prince of Persia: The Lost Crown](https://progameguides.com/prince-of-persia-the-lost-crown/all-abilities-and-how-to-get-them-prince-of-persia-the-lost-crown/) | Leave a frozen copy, press again to return to it. It doesn't attack | One spot at a time (from memory, not checked) |
| Black Myth: Wukong ([Game8](https://game8.co/games/Black-Myth-Wukong/archives/470804), [Dexerto](https://dexerto.com/gaming/how-to-create-clones-in-black-myth-wukong-2867515)) | Clones fight on their own; early on they are mostly a distraction | 120 mana, 120 s cooldown |
| [Zelda: Echoes of Wisdom](https://www.nintendo.com/sg/interview/bdge/02.html) | Copies of objects and monsters, not of you | Its makers found that overly strong echoes win fights alone and make the rest pointless |

**Suggestions for Echo**
1. **Never rewind the world.** The echo only adds hits to the present, so there are no paradoxes to solve.
2. **Keep recordings to about 2 seconds.** That sets us apart from the minute-long recordings and keeps retries quick.
3. **The echo must not win fights alone:** half damage, one repeat, and you choose the spot.
4. **Make the delay clear and fixed first.** An adjustable delay is a possible later upgrade.
5. **Maybe later:** swap places with your echo. Co-op: your partner sets off your echo.

**Risk to test first:** enemies move, so an echo that swings at a fixed spot may often miss. The test version can switch between the exact path and aim help (a short slide toward the enemy). Puzzles always use the exact path.

**Hitboxes:** the echo replays the player's own attack boxes, so the hitbox review (see ROADMAP) will improve both at once.
