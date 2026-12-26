# Sound review: what everything sounds like, and what had to change

**Changed on 2026-12-26 (N235):** all 18 pieces were made anew without horn, violin, cello tunes and vibrato, because one of them wailed. Felt piano, harp, lute, glass bowls, wood and short low strings carry the tunes now; the choir is soft and still. What stands below about instruments, choir, the waking and the tense layers is older.

2026-12-25. Every sound in the game measured, every place that plays one read. **Nobody has listened yet:** numbers are measured, words about the character of a sound are my judgement from its spectrum and envelope and from how it is made. [Hear old and new side by side](sound-listen.html).

## What to change, and what has been changed

Ranked by how much a player notices. All of 1 to 10 is done in files and code; none of it has been run in Unity or heard by anybody.

| | Upgrade | Now |
|---|---|---|
| 1 | Being hit is heard | `HurtLight` (4 takes) and `HurtHeavy` (2); at a heavy hit the music and the lesser sounds step back for a moment |
| 2 | Bosses have voices of their own | 50 new sounds; every boss of the campaign warns with its own sound. Ram, stag and pangolin are heard at every run, stamp, sweep, throw, bounce and landing. The Ram's horns click once for each run to come, each click higher |
| 3 | Strikes have weight, and the hit is louder than the swing | all swings and hits made anew: light -20, finisher -18, heavy -17, fully charged -15; hits -15.5 and, for heavy strikes and finishers, -13 (LUFS). Under a tenth of a swing's energy is hiss now |
| 4 | Never the same sound twice running | 84 sounds have two to five takes (110 more files), each also played a little higher, lower or softer. No hit is dropped any more: the oldest makes room |
| 5 | Warnings get through | enemy warnings have more of their energy at 1.5 to 4 kHz, where the blades leave room; they are never the ones to be cut off. At a boss's warning music (-3 dB) and blows (-3 dB) step back for a third of a second |
| 6 | Every kind of enemy has its own voice | thirteen voices (steel, breath, chain, hooves, salt, ember, wings, wood, bell, lantern, bud, ice, pot) for warning and blow, one field on the enemy's config |
| 7 | Moves that are different sound different | rolling heavy, plunge, full charge, the charge's two levels, raising the blade, an echo's swings, landing; player and echo striking together (`EchoBite`) |
| 8 | Nothing is cut off | effects at 80 %, and a limiter on the listener keeps the sum under -1.5 dB |
| 9 | The music comes round a third as often | every piece is three times as long (80 to 96 s): the part you know, a quiet one, a full one, same tune, key and players. The title has 72 s. Stages that share a piece begin in different parts, and so do their bosses |
| 10 | The last fight has its own piece | `Music_LastFight`: choir and piano in C minor over the bosses' beat, so the tense layer fits. When a boss falls, the music goes almost silent for two seconds |

Along the way: the tense layer of the coast stood on E under a piece on D. It is on D now. Flask, orbs and bells were louder than blows and are evened out; chain, winch, roots and iron plates were too quiet and are louder. **Left alone, because they were good:** menus, wind and water beds, bells, the waking, the parry's long ring, guards' raised steel, the six other tense layers.

### The same fight, measured again

| | Before | Now |
|---|---|---|
| Loudness of the whole | -9.8 LUFS | -14.0 |
| Loudest 0.4 s | -6.3 | -10.5 |
| Highest true peak | +4.5 dB | -1.4 |
| Taken by the limiter | none there | at most 2.8 dB; more than 1 dB for 3 % of the time |
| Cues refused | 20 of 361 | 0 of 337 |
| Music and ambience alone | -20.6 | -21.6 (they step back at parries, warnings and hits) |
| Guard's steel | 48 % of its tones heard, -2.6 dB | 51 %, -0.2 |
| Lunger's warning | (the same steel) | 35 %, -1.7 |
| Spitter's warning | 1 %, -16.8 | 22 %, -4.5 |
| Machine, charge | 0 to 8 %, -16.9 and -7.5 | 41 %, 0.0 |
| Machine, slam | 14 to 21 %, -4.5 and -5.9 | 71 %, +3.3 |

"Heard" is the share of a warning's six strongest bands that are at least as loud as everything else at that moment. This is a model of a very crowded fight, not a recording of the game. The Spitter is still the hardest to hear; the violet star at its muzzle has to help.

### Left to do, or to decide

- **Listen.** Whether a sound is beautiful, fits its creature or tires after an hour cannot be measured. The bosses' animal voices (stag, hounds, heron, ram) are the riskiest: made from tones and noise, an animal is hard.
- Enemies' deaths, the Pipback and the Bulwark (arena only) keep their old sounds. The Snarebloom borrows the root's voice beside its own latch and clicks.
- Ambience beds repeat after 16 s. Their seams are clean and they are quiet; longer ones would be the next step.
- The Lantern Keeper and the guard-lord's court still borrow bells and chain from the world. It suits them, but a second look is worthwhile.

### Where the numbers are

`Assets/Echo/Config/SoundMix.asset` (made by the audio library builder): voices per sound, spread, level, ceiling, and how far and how long music and sounds step back at each kind of moment. `Voice` on each enemy's config. The sounds themselves come from `Art/Audio/Claude`: `make_fight.py` (all fighting), `make_pieces.py` (long pieces), `even.py` (levels of kept clips), `measure.py`, `mix.py` (the fight above). Same call, same files.

### What it costs

Effects kept in memory: 24 MB instead of 12. Music is streamed, so it costs no more memory; a build grows by roughly 25 MB (estimated, not built). The project folder grows by 102 MB, nearly all of it the longer pieces as WAV files.

## What was wrong (before)

**The short answer: the music and the big moments were fine, the fighting itself sounded cheap.** In the order a player notices it:

1. **Being hit made no sound at all.** Knockback, shake and a number, but silence. Only dying was heard.
2. **Three bosses fought almost silently.** The Clockhorn Ram, the Belfry Stag and the Kiln Pangolin had sounds for *being* struck, but none for their runs, stamps, sweeps, throws, rolls or landings. The Ram's horns "click once for every run to come": the clicks were only sparks. The guard-lord's leap landed silently, the Mirror Ray's tail and rising water came without a sound, and so did ice shards, slag lobs and the Tollbell's bell.
3. **The swing was louder than the hit.** A light swing measured -11.1 LUFS, the blade biting -13.9. A miss sounded stronger than a hit. And the swings were hiss: 71 to 76 % of their energy above 4 kHz, nothing between 250 and 1000 Hz, where a blade has its body.
4. **One clip for every hit, one for every guard, one for every parry.** Light, heavy, charged and plunging blows on wood, flesh, brass and stone were the same file. With two players 18 of 160 hits in forty seconds were **not played at all**: a cue could only sound twice at once, and the third was dropped.
5. **Warnings could not be heard.** In a simulated fight for two the Spitter's rustle lay 17 dB under everything else (1 % of its tones audible), and so did the knock that announces the Customs Machine's charge (0 %). The Lantern Heron warns with that same knock.
6. **Warnings and blows were shared.** Fourteen kinds of enemy raised the same steel and lunged with the same rush, whether knight, moth or root. The player's own charging sound was the warning of four bosses. Seven bosses landed with the hare's landing.
7. **Enemy blows sounded late.** The rushes swell and are loudest 0.23 to 0.36 s after they start, but they start on the blow, which lasts 0.15 to 0.27 s. The sound arrives when it is over.
8. **Everything at once was too loud and cut off.** The simulated fight: -9.8 LUFS, peaks at +4.5 dB. Music and ambience alone sat at -20.6.
9. **The music comes round too soon.** Every piece is 27 to 36 s long: twenty times in a ten minute stage. Ten stages share six pieces, and every boss up to the last has the same 29 seconds.
10. **One layer of music was in the wrong key:** the tense layer of the coast (E) lay over a piece in D.

What is good and stays: parry with its long ring, all bells, flask and menu tones, the wind and water beds, everything of the waking, the tense layers, the character and key of every piece.

## Who makes which sound (before)

Grades: **good**, **weak** (own sound, but thin, late or too quiet), **shared** (borrowed from somebody else who can be in the same fight, or whose sound means something else), **missing**.

### Players

| Move | Swing | Lands on an enemy | On a guard | Grade |
|---|---|---|---|---|
| Light 1, 2 | `Light1`, `Light2`: short bright hiss | `BladeHit` | `Shield` | weak; hardly to be told apart |
| Light 3 | `Finisher`: longer hiss, a low push | `BladeHit` | `Shield` | weak: ends like the first |
| Heavy, tapped or charged | `Windup` rising hiss, `Heavy` wide hiss | `BladeHit` | `Shield`, `ShieldCrack` | weak; the charge's two levels: missing |
| Rolling light / rolling heavy | `Lunge` for both | `BladeHit` | `Shield` | shared |
| Light in the air / plunge | `AirDrop` for both; the plunge then `SwordStuck`, `SwordPull` | `BladeHit` | `Shield` | shared; stuck and pull good |
| A miss | the swing alone | | | reads as louder than a hit |
| Echo planted / plays | `Record`, `Replay`: loudest after half a second | its blows: `BladeHit`; its swings: nothing | | weak; swings missing |
| Parry | raising the blade: nothing; caught: `Parry` + `ParryRing` | | | good; raising: missing |
| Hit lightly / thrown by a heavy blow | nothing | | | **missing** |
| Dodge, steps | `Roll`; three steps each for stone, board, water | | | good; stone dull |
| Landing after a fall or jump | nothing | | | missing |
| Flask, orb, death, back again | own sounds | | | good; flask louder than a blow |
| Falls into the void | `Dissolve`: silent for 0.9 s | | | weak |

### Ordinary enemies

| Enemy | Warning | Blow | Grade |
|---|---|---|---|
| War Front guard, Wayguard, Wakeblade | `BladeTell`: cloth and singing steel | cut `SoldierSweep`, thrust `EchoRush` | good / late |
| Lunger | `BladeTell` | `EchoRush` | shared |
| Quay Crab | `ClawTell` | `Cut`, `ClawSnap` | good / weak |
| Raker, Gleaner, Hookhand (chained hooks) | `BladeTell` | `SoldierSweep`, `EchoRush` | shared: no chain |
| Ramkin, Pan Skate, Cinderfin (runs) | `BladeTell` | `EchoRush` | shared: no hooves, salt or fire |
| Leafwing, Snuffwing (flyers) | `BladeTell` | `EchoRush`, `SoldierSweep` | shared: steel from a moth |
| Stumplash (root) | `BladeTell` | `SoldierSweep` | shared |
| Tollbell | `BladeTell` | `SoldierSweep`; **the toll itself: nothing** | missing |
| Falselight (lurks as a lantern) | `BladeTell` | the same two | shared |
| Spitter | `BudRustle`: not to be heard | `SeedFlight` | weak |
| Rimebell | `BudRustle` | three shards: nothing | missing |
| Slagtoad | `BudRustle` | lob and splash: nothing | missing |
| Snarebloom, Pipback | grit, latch, clicks from the kit | the same | good enough, own motions carry it |

### Bosses

| Boss | Warning | Blow and landing | Grade |
|---|---|---|---|
| Mill Hare | drum `HareLand`, dig, and the crab's `ClawTell` | `HareLand`, `HareKick`, the player's `Lunge`, the lord's hooks | own but quiet; claw shared |
| Customs Machine | `Chain` + `SpearBrace`, the player's `Windup` | `EchoRush`, `SoldierSweep`, `PlateClose`, the hare's landing | shared throughout |
| Guard-lord | reap, lunge, dash: nothing (dust); ward: swell | `HookLow`, `HookThrust`, `Hook`; leap: **nothing** | missing / late |
| Mirror Ray | rake: water; tail, swell, slap: nothing | `RaySkim` (late), `Breach`, `RayDive` | weak / missing |
| Clockhorn Ram | **nothing** | **nothing** (stomping on the slope: the hare's landing) | missing |
| Kiln Pangolin | **nothing** | **nothing**; only broken and grown blades | missing |
| Lantern Heron | `SpearBrace`, the quietest clip of all | `HookThrust`, the player's `AirDrop`, `WingSweep` (good) | weak, shared |
| Woodcutter | only chips fly | the player's `Heavy` + a board step | shared |
| Belfry Stag | `BellHollow` when its line is fixed (good); rake, slam, leap: nothing | **nothing**; echoes `EchoRush` | missing |
| The two hounds | the crab's `ClawTell` | `EchoRush`, `ClawSnap`, the player's `AirDrop`, the hare's landing; the ray's call as a howl | shared |
| Lantern Keeper | the player's `Windup`, chain, winch, swell | `HookLow` for six moves, `Cut`, `HareLand` | shared, but rich |
| The Double | the player's `Windup`, `RepeatWarning` | the player's own swings | right by its nature; its warning must still not be yours |
| Bulwark (arena only) | none | sweep, rush, plate | left as it is, not in the campaign |

### The world, menus, pages, music

Bells, gates, winches, tide, water, slag, ice, crates, finds and checkpoints: all have sounds that fit; `StoneSkid` serves 18 different things and `Chain` six, but never two in one fight that would confuse. Menus: focus, confirm, back, all good. Story pages play cues from the same library. Music: title, six pieces for ten stages, one boss piece; a tense layer for each piece follows the fighting; both good ideas and well made, only far too short. Ambience: five beds of 16 s plus fog, seams clean, fine.

## Measured in a simulated fight for two (before)

Forty seconds, two players striking without a pause, three enemies, a boss, music, tense layer, ambience, through the same rules as the game (`Art/Audio/Claude/mix.py`).

| | Before |
|---|---|
| Loudness of the whole | -9.8 LUFS (consoles: about -24 over a whole session, so a fight at -16 to -14 leaves room) |
| Loudest 0.4 s | -6.3 LUFS |
| Highest true peak | +4.5 dB (should stay below -1) |
| Cues refused | 20 of 361, 18 of them hits |
| Voices at once | 11 of 16 |
| Spitter's warning against the rest | -16.8 dB, 1 % of its tones heard |
| Machine's charge warning | knock -16.9 dB, 0 % heard; chain -7.5 dB, 8 % |
| Steel raised | -2.6 dB, 48 % heard |

SoundPlayer itself: 16 voices, two per cue, new ones refused; when all 16 ran, the next in line was cut off, whatever it was. Ducking: music down by 3.6 dB at parries and bells, nothing at boss warnings, nothing at a boss's fall beyond that, effects never.

## How others do it, as craft

- **A strike is several layers:** air, body, metal, impact and a low end, with their timing against each other mattering as much as the layers ([weapon sounds in layers](https://violetrecording.com/how-to-design-weapon-sounds/), [why hits feel heavy](https://exputer.com/features/what-makes-combat-hits-feel-heavy-action-games/)).
- **The important sound wins:** louder, more important sounds push the others down for a moment, and voices are limited by importance rather than by turn ([Frostbite's adaptive mixing](https://www.slideshare.net/slideshow/adaptive-mixing-in-frostbite/3128152), [Wwise on the same idea](https://www.audiokinetic.com/en/blog/wwise-hdr-overview-and-best-practices-for-game-mixing), [Diablo IV audio systems, talk](https://gdcvault.com/play/1034343/-Diablo-IV-Audio-Systems)).
- **Loudness:** -24 LUFS over a long session and true peaks below -1 dB for consoles ([recommendation of the game audio guild](https://www.audiogang.org/wp-content/uploads/2015/04/IESD-Mix-Ref-Levels-v03.02.pdf)). I read summaries of these pages, not the talks themselves.
- From general practice, without a source at hand: three to six takes per common sound, never the same twice running; weight rising through a combo; a warning family per kind of attack; music in layers and pieces of two to four minutes.

## Appendix: every clip before

Measured with `Art/Audio/Claude/measure.py`. Loudness is LUFS (BS.1770): of the loudest 0.4 s for a single sound, of the whole for a loop. "Loudest after" is the time from the start to the loudest moment. The words are read from the spectrum, not heard.

| Clip | Length | LUFS* | True peak | Loudest after | Low / mid / 1-4k / high % | Sounds like | Grade | Why |
|---|---|---|---|---|---|---|---|---|
| Ambience_AlpineWind | 16.00 | -12.6 | -3.2 | loop | 40/54/5/1 | a bed of 16 s | good |  |
| Ambience_CoastSurf | 16.00 | -14.1 | -3.2 | loop | 64/28/8/0 | a bed of 16 s | good |  |
| Ambience_FogWind | 16.00 | -13.3 | -3.2 | loop | 42/46/12/0 | a bed of 16 s | good |  |
| Ambience_ForgeEmbers | 16.00 | -13.5 | -3.2 | loop | 83/16/1/0 | a bed of 16 s | good |  |
| Ambience_MarshNight | 16.00 | -12.8 | -3.2 | loop | 62/37/1/0 | a bed of 16 s | good |  |
| Ambience_MeadowWind | 16.00 | -12.3 | -3.2 | loop | 53/41/6/0 | a bed of 16 s | good |  |
| AirDrop | 0.46 | -10.5 | -1.5 | 0.18 | 40/0/38/21 | hiss going down over a low push | weak | same for the light in the air and the plunge; also hounds, heron, keeper, falling rocks |
| BudRustle | 0.52 | -23.6 | -11.0 | 0.01 | 0/0/64/36 | faint dry leaves | weak | every shooter's only warning, 17 dB under the fight |
| ClawSnap | 0.19 | -21.2 | -6.0 | 0.01 | 60/8/28/5 | one hard click | weak | very quiet; also hounds and snarebloom |
| ClawTell | 0.36 | -23.3 | -10.9 | 0.07 | 2/21/73/4 | dry clicking | shared | good for the crab; also hare, hounds and pipback |
| DistantCall | 1.80 | -17.8 | -12.0 | 0.81 | 92/4/3/0 | low hollow call | shared | ray, heron and hounds call with one voice |
| EchoBreak | 1.12 | -18.5 | -12.0 | 0.58 | 0/96/3/0 | the old swell | missing | not used any more (replaced by Sfx_EchoBurst) |
| EchoRush | 0.57 | -21.0 | -9.0 | 0.34 | 13/58/28/1 | soft rush, loudest after 0.34 s | shared | lunge of nearly every enemy, and a charge, a run, a shield's flight, an echo, a turning hall |
| Finisher | 0.40 | -8.5 | -1.3 | 0.10 | 18/0/18/64 | a longer hiss with a faint low push | weak | louder than the hit it ends in |
| FlaskDrink | 0.68 | -10.1 | -1.9 | 0.03 | 0/94/5/0 | cork, liquid, warm tone | good | louder than a blow |
| FlaskRefill | 0.55 | -9.0 | -1.9 | 0.14 | 0/63/37/0 | glass run | good | loud |
| HareDig | 0.84 | -20.9 | -5.9 | 0.01 | 45/49/3/3 | earth and knocks | good | quiet |
| HareKick | 0.36 | -22.7 | -6.0 | 0.01 | 64/31/3/2 | dull knock | weak | -22.7 LUFS for a boss's hardest kick |
| HareLand | 0.85 | -18.3 | -6.0 | 0.01 | 69/27/2/2 | low thump with rubble | shared | seven bosses land with it |
| HealthMote | 0.32 | -11.3 | -2.4 | 0.03 | 0/36/64/0 | drop of glass | good | loud |
| HookLow | 0.59 | -20.2 | -9.0 | 0.35 | 69/25/4/1 | low soft rush, loudest after 0.35 s | shared | late; guard-lord, hare, keeper (6 times) |
| HookThrust | 0.38 | -21.8 | -9.0 | 0.23 | 17/60/22/1 | soft rush, loudest after 0.23 s | shared | late; guard-lord, hare, heron, keeper |
| Light1 | 0.25 | -11.1 | -1.8 | 0.07 | 0/0/29/71 | a quarter second of bright hiss; no body, no steel | weak | 71 % of it lies above 4 kHz, nothing at 250-1000 Hz: spray can, not sword |
| Light2 | 0.23 | -11.2 | -1.6 | 0.07 | 0/0/24/76 | the same hiss, a little higher | weak | as Light1; the two are hard to tell apart |
| Lunge | 0.34 | -11.6 | -1.3 | 0.07 | 29/0/20/52 | short hiss with a low push | weak | same for the rolling light and the rolling heavy |
| PlateClose | 0.42 | -18.3 | -6.0 | 0.05 | 71/12/16/2 | dull iron thud with a short rattle | shared | the machine, the pangolin, the pipback, a snarebloom, the kneeling guard |
| RayDive | 1.26 | -18.3 | -12.0 | 0.58 | 94/3/3/0 | low swell | weak | quiet |
| RepeatWarning | 0.88 | -19.4 | -12.0 | 0.43 | 0/97/3/0 | hollow glow, loudest after 0.43 s | weak | a warning that starts slowly; quiet |
| Roll | 0.40 | -22.8 | -9.0 | 0.21 | 43/51/4/1 | soft cloth, a dull push | good | only too quiet beside the swings |
| RootTear | 0.58 | -23.0 | -6.0 | 0.01 | 36/57/5/3 | tearing, knocks | good | quiet |
| Scuttle | 0.43 | -25.9 | -10.9 | 0.04 | 0/16/79/5 | quick dry feet | missing | in the library, played nowhere |
| SeedFlight | 0.53 | -19.7 | -12.0 | 0.28 | 0/82/18/0 | small falling whistle | weak | only for the Spitter; Rimebell and Slagtoad shoot in silence |
| SeedImpact | 0.26 | -26.5 | -10.9 | 0.01 | 19/51/27/3 | a tap | weak |  |
| ShellFlip | 0.62 | -20.0 | -6.0 | 0.01 | 61/30/7/2 | knock and scrape | good | too quiet; also hounds, pipback |
| ShellShatter | 0.86 | -16.6 | -6.0 | 0.01 | 17/3/75/6 | dry breaking | good |  |
| SoldierSweep | 0.66 | -20.2 | -9.0 | 0.31 | 38/56/4/1 | low, soft rush, loudest after 0.31 s | weak | the blow is over before it is loud; shared by all blades, the Bulwark, the machine, the keeper |
| SpearBrace | 0.36 | -28.5 | -11.0 | 0.01 | 27/57/13/4 | a tiny dry knock | weak | the warning of the Customs Machine and the Lantern Heron is the quietest sound in the game (-28.5 LUFS) |
| StoneSkid | 0.77 | -17.5 | -6.0 | 0.08 | 23/67/7/3 | scraping grit | shared | used in 18 places, from a scale to a wagon |
| WardRise | 1.43 | -18.3 | -12.0 | 0.80 | 78/18/3/0 | low swell | good | quiet |
| Music_Awakening | 32.00 | -14.2 | -2.2 | loop | 86/13/1/0 | drone, voices, glass bells | weak | the whole piece comes round again after so many seconds |
| Music_Boss | 29.09 | -11.5 | -2.2 | loop | 55/40/6/0 | strings, brass, drums | weak | the whole piece comes round again after so many seconds |
| Music_Coast | 28.80 | -11.9 | -2.4 | loop | 32/62/5/0 | horn, strings, harp | weak | the whole piece comes round again after so many seconds |
| Music_Dusk | 26.67 | -13.9 | -2.2 | loop | 42/52/5/0 | celesta, low strings | weak | the whole piece comes round again after so many seconds |
| Music_Fire | 30.00 | -11.4 | -2.2 | loop | 69/29/2/0 | cello, drums | weak | the whole piece comes round again after so many seconds |
| Music_Grass | 28.80 | -10.9 | -2.2 | loop | 8/81/12/0 | violin, harp | weak | the whole piece comes round again after so many seconds |
| Music_Snow | 30.00 | -13.5 | -2.2 | loop | 57/41/2/0 | felt piano | weak | the whole piece comes round again after so many seconds |
| Music_TenseAwakening | 16.00 | -12.9 | -2.2 | loop | 74/19/7/0 | drum, ticks, trembling low strings | good | half as long as its piece |
| Music_TenseBoss | 14.55 | -12.7 | -2.2 | loop | 79/16/4/0 | drum, ticks, trembling low strings | good | half as long as its piece |
| Music_TenseCoast | 14.40 | -13.2 | -2.2 | loop | 77/18/5/0 | drum, ticks, trembling low strings | good | half as long as its piece |
| Music_TenseDusk | 13.33 | -13.8 | -2.2 | loop | 70/23/7/0 | drum, ticks, trembling low strings | good | half as long as its piece |
| Music_TenseFire | 15.00 | -13.2 | -2.2 | loop | 73/21/6/0 | drum, ticks, trembling low strings | good | half as long as its piece |
| Music_TenseGrass | 14.40 | -12.8 | -2.2 | loop | 72/21/6/0 | drum, ticks, trembling low strings | good | half as long as its piece |
| Music_TenseSnow | 15.00 | -13.0 | -2.2 | loop | 72/20/8/0 | drum, ticks, trembling low strings | good | half as long as its piece |
| Music_Title | 36.00 | -15.1 | -2.2 | loop | 46/53/1/0 | harp, felt piano, choir | weak | the whole piece comes round again after so many seconds |
| Music_Waking | 32.00 | -12.7 | -2.4 | loop | 20/78/2/0 | hollow notes in fog | good |  |
| Alarm | 2.40 | -17.3 | -8.0 | 0.01 | 65/34/1/0 | bell | good |  |
| BellEast | 2.40 | -17.4 | -8.0 | 0.02 | 0/88/12/0 | bell on A | good |  |
| BellWest | 2.40 | -17.5 | -8.0 | 0.04 | 0/97/3/0 | bell on D | good |  |
| BladeHit | 0.56 | -13.9 | 2.0 | 0.00 | 17/1/42/40 | a click and bright hiss, gone in 0.2 s; almost no body (1 % at 250-1000 Hz) | weak | one clip for every blow on everything, quieter than the swing before it, overshoots by 2 dB |
| Breach | 2.60 | -16.8 | -6.0 | 0.04 | 65/26/8/1 | water burst | good | quiet |
| Chain | 1.70 | -23.0 | -8.0 | 0.01 | 47/49/3/1 | chain, uneven | shared | gates, machine, keeper, snarebloom |
| Cut | 0.27 | -11.0 | -1.9 | 0.07 | 0/0/26/74 | bright hiss | weak | the crab's claw, the keeper's hands and his arcs of light: one hiss |
| Deck1 | 0.42 | -28.2 | -13.0 | 0.01 | 84/11/4/1 | hollow board | good |  |
| Deck2 | 0.42 | -28.7 | -13.0 | 0.00 | 86/8/5/1 | hollow board | good |  |
| Deck3 | 0.42 | -27.9 | -13.0 | 0.01 | 83/12/5/1 | hollow board | good |  |
| Dissolve | 2.65 | -20.5 | -11.6 | 2.58 | 55/43/1/0 | a thin breath; silent for 0.9 s, loudest at its end | weak | falling into the void answers a second late |
| FoamFall | 1.20 | -17.5 | -6.0 | 0.12 | 54/33/11/2 | foam | good |  |
| GateLatch | 1.30 | -18.6 | -5.0 | 0.03 | 89/8/2/1 | heavy latch | good |  |
| GuardDisarm | 1.30 | -18.2 | -5.0 | 0.01 | 13/61/26/0 | steel falling, ringing | good |  |
| Gull1 | 1.95 | -22.2 | -16.0 | 0.23 | 0/59/41/0 | gull | good |  |
| Gull2 | 1.95 | -22.0 | -16.0 | 0.24 | 0/10/90/0 | gull | good |  |
| Harbour | 16.00 | -26.1 | -14.0 | loop | 24/65/10/1 | a bed of 16 s | good | 12 dB quieter than the newer beds; only where no newer bed plays |
| Heavy | 0.50 | -9.5 | -1.2 | 0.12 | 18/15/19/48 | wide hiss with some low air | weak | shared with Woodcutter, Double, BridgeRunner, falling timber |
| HighWind | 16.00 | -26.2 | -14.0 | loop | 46/52/2/0 | a bed of 16 s | good | 12 dB quieter than the newer beds; only where no newer bed plays |
| Hook | 0.55 | -19.5 | -8.0 | 0.36 | 15/62/23/1 | soft rush, loudest after 0.36 s | weak | late and thin for a chained hook |
| Parry | 1.15 | -11.4 | 3.3 | 0.00 | 0/40/43/17 | bright steel with a tone that stays | good | one take, overshoots by 3.3 dB (distorts) |
| RaySkim | 1.04 | -19.1 | -8.0 | 0.70 | 38/56/5/1 | rush, loudest after 0.7 s | weak | the wing has passed before it is heard |
| RearBell | 2.40 | -17.0 | -8.0 | 0.03 | 0/65/35/0 | high bell | good |  |
| Record | 2.65 | -20.0 | -10.0 | 0.48 | 41/55/4/0 | a glow that takes 0.5 s to swell | weak | answers the button half a second late |
| Reform | 2.65 | -18.7 | -10.0 | 2.58 | 32/49/19/0 | rising glow, loudest at the very end | good | works as a swell |
| Refuge | 2.65 | -18.6 | -10.0 | 0.01 | 56/43/1/0 | soft low chord | good |  |
| RelayBreak | 1.30 | -16.7 | -5.0 | 0.01 | 13/55/32/1 | crack and glass | good |  |
| Replay | 2.65 | -20.6 | -10.0 | 0.47 | 0/88/11/0 | the same, higher | weak | half a second late |
| ReturnHarbour | 16.00 | -29.6 | -18.0 | loop | 27/63/9/1 | a bed of 16 s | good | 12 dB quieter than the newer beds; only where no newer bed plays |
| Shallows1 | 0.42 | -25.8 | -13.0 | 0.01 | 8/47/34/11 | small splash | good |  |
| Shallows2 | 0.42 | -27.2 | -13.0 | 0.01 | 6/47/37/11 | small splash | good |  |
| Shallows3 | 0.42 | -24.2 | -13.0 | 0.03 | 8/47/34/11 | small splash | good |  |
| Shard | 2.65 | -18.5 | -10.0 | 0.03 | 0/56/43/1 | glass bells | good |  |
| Shield | 0.72 | -14.4 | -1.7 | 0.01 | 32/52/15/0 | dull bell-like clang | good | one take only; also doors, ice, knots, crabs, seven bosses |
| ShieldCrack | 1.08 | -11.4 | -1.5 | 0.01 | 35/29/32/5 | crack, low thump, ringing pieces | good | one take only |
| Stone1 | 0.42 | -27.5 | -13.0 | 0.01 | 84/8/6/2 | dull low tap | weak | 84 % below 250 Hz: feet in socks |
| Stone2 | 0.42 | -28.1 | -13.0 | 0.01 | 80/13/5/2 | dull low tap | weak | 84 % below 250 Hz: feet in socks |
| Stone3 | 0.42 | -27.4 | -13.0 | 0.01 | 85/8/5/2 | dull low tap | weak | 84 % below 250 Hz: feet in socks |
| Surge | 3.60 | -15.6 | -6.0 | 0.04 | 64/26/8/1 | wave | good |  |
| TideDraw | 2.20 | -16.6 | -6.0 | 2.09 | 53/34/11/2 | water drawing back | good |  |
| Travel | 2.65 | -19.0 | -10.0 | 0.01 | 44/53/3/0 | low chord | good |  |
| UnderSalt | 16.00 | -26.8 | -14.0 | loop | 98/1/1/0 | a bed of 16 s | good | 12 dB quieter than the newer beds; only where no newer bed plays |
| WakeCancel | 0.66 | -16.5 | -6.0 | 0.04 | 54/34/9/2 | falling glow | good |  |
| WakeReturn | 1.10 | -19.0 | -8.0 | 0.67 | 19/63/16/1 | rising glow, 0.2 s of silence first | shared | ray, heron, hounds, keeper |
| WardOpen | 2.65 | -18.5 | -10.0 | 0.02 | 0/78/21/0 | bells opening | good |  |
| Winch | 1.70 | -21.0 | -8.0 | 0.68 | 81/16/2/1 | creaking drum | shared | winches, machine, keeper |
| Windup | 0.68 | -9.9 | -2.2 | 0.61 | 0/0/56/44 | rising bright hiss | shared | the player's own charge is also the warning of the Customs Machine, the Keeper, the Double and the runner |
| Sfx_BellHollow | 4.60 | -11.8 | -4.5 | 0.07 | 87/12/0/0 | great cracked bell | good |  |
| Sfx_BladeTell | 0.50 | -9.7 | -3.9 | 0.11 | 0/75/16/9 | cloth, then an edge that starts to sing | shared | good in itself, but every enemy without a shell warns with it |
| Sfx_BossFall | 5.40 | -12.5 | -3.7 | 0.06 | 81/13/6/0 | toll, fall, sinking voice | good |  |
| Sfx_BowDraw | 0.90 | -12.7 | -1.4 | 0.71 | 2/38/52/8 | creaking bows | good |  |
| Sfx_BowLoose | 1.00 | -8.5 | -1.6 | 0.03 | 11/7/60/21 | strings and arrows | good |  |
| Sfx_EchoBurst | 1.70 | -11.8 | -2.7 | 0.04 | 24/43/26/6 | thump, crack, ringing pieces, breath | good | shared by all bosses, but it is the same event |
| Sfx_Gleam | 0.55 | -12.9 | -1.6 | 0.01 | 0/11/55/34 | a touch of glass | good |  |
| Sfx_Heartbeat | 0.85 | -12.5 | -3.0 | 0.09 | 100/0/0/0 | muffled heart | good |  |
| Sfx_LastFound | 4.00 | -8.7 | -3.4 | 0.52 | 10/63/26/0 | six glass bells | good |  |
| Sfx_LifeDraw | 2.60 | -6.5 | -1.6 | 2.10 | 21/14/65/0 | breath going the wrong way | good | loud |
| Sfx_ParryRing | 2.40 | -11.7 | -1.7 | 0.05 | 0/89/11/0 | glass bell on D that slowly beats | good |  |
| Sfx_SoftDeath | 2.80 | -9.9 | -5.4 | 0.49 | 14/73/12/0 | a sinking hollow note | good |  |
| Sfx_StoneGrind | 2.20 | -12.4 | -1.5 | 0.21 | 35/34/29/2 | stone on stone | good |  |
| Sfx_StoneSlam | 1.60 | -15.2 | -2.9 | 0.01 | 79/7/13/1 | heavy stone | good |  |
| Sfx_SwordPull | 0.95 | -8.2 | -1.5 | 0.24 | 0/19/68/13 | scrape, then free | good |  |
| Sfx_SwordStuck | 1.00 | -16.1 | -1.6 | 0.01 | 46/32/21/1 | thud, quivering blade | good | quiet for the hardest landing |
| Sfx_WakingGather | 6.50 | -8.8 | -2.6 | 4.28 | 9/45/46/0 | fog gathering | good |  |
| Sfx_WaterSpout | 2.00 | -6.9 | -2.4 | 0.24 | 9/12/74/5 | water shooting up | good | loud |
| Sfx_WingSweep | 1.50 | -9.1 | -3.6 | 0.58 | 32/47/19/1 | a great wing passes | good |  |
| MenuBack | 0.24 | -15.3 | -2.6 | 0.03 | 88/12/0/0 | lower, falling | good |  |
| MenuConfirm | 0.42 | -11.9 | -2.2 | 0.01 | 0/97/3/0 | glass and wood tone | good |  |
| MenuFocus | 0.09 | -22.9 | -4.1 | 0.01 | 0/82/18/0 | small tick | good |  |

## Appendix: every clip that is new or changed

The first take of each. All single sounds stay below -1 dB true peak.

| Clip | Takes | Length | LUFS | Before | True peak | Loudest after | Low / mid / 1-4k / high % | Heard when |
|---|---|---|---|---|---|---|---|---|
| AirDrop | 3 | 0.42 | -19.0 | -10.5 | -6.4 | 0.08 | 59/0/37/4 | Light strike in the air: a cut that falls |
| AxeSwing | 2 | 0.60 | -14.0 | new | -2.0 | 0.08 | 62/20/17/1 | Woodcutter: axe: heavy head, long way round |
| AxeTell | 1 | 0.70 | -15.0 | new | -4.1 | 0.32 | 6/4/85/5 | Woodcutter: warning: feet planted, the haft creaks |
| BellTell | 2 | 0.70 | -15.5 | new | -1.9 | 0.50 | 41/25/34/0 | Tollbell: warning: a small bell, lifted |
| BellToll | 2 | 1.70 | -13.5 | new | -1.8 | 0.01 | 63/33/3/0 | Tollbell: the toll: a cracked bell that calls all the others |
| BladeHit | 5 | 0.34 | -15.5 | -13.9 | -1.8 | 0.01 | 30/28/34/9 | Light strike goes in: a crack, a body that gives, bits that fall |
| BladeStick | 3 | 0.55 | -15.0 | new | -2.6 | 0.01 | 60/9/26/5 | Kiln Pangolin: a blade sticks: thud, and it quivers |
| Breach | 1 | 2.83 | -13.5 | -16.8 | -2.7 | 0.03 | 68/24/7/1 |  |
| BudRustle | 2 | 0.62 | -13.8 | -23.6 | -1.9 | 0.48 | 0/23/73/4 | Spitter: warning: leaves shiver, a tone climbs; the old one could not be heard in a fight |
| Chain | 1 | 1.85 | -17.0 | -23.0 | -2.1 | 0.77 | 53/43/3/1 | Chain: louder: it is a warning too |
| ChainTell | 2 | 0.75 | -15.5 | new | -4.0 | 0.53 | 0/0/92/8 | Raker, Gleaner, Hookhand: warning: links gathered in the hand |
| ChargeLevel1 | 1 | 0.50 | -20.0 | new | -5.0 | 0.01 | 13/81/6/0 | Charge, first level: one glass note: let go now, or wait |
| ChargeLevel2 | 1 | 0.80 | -17.5 | new | -5.8 | 0.01 | 19/70/11/0 | Charge, full: two notes and a low push: that is all there is |
| ClawSnap | 2 | 0.32 | -16.0 | -21.2 | -2.4 | 0.03 | 33/37/25/5 | Quay Crab: claw: one hard snap |
| ClawTell | 2 | 0.55 | -15.5 | -23.3 | -2.4 | 0.46 | 0/0/95/5 | Quay Crab: warning: dry clicking that gets faster |
| Cut | 2 | 0.36 | -18.0 | -11.0 | -1.8 | 0.06 | 13/26/58/3 |  |
| Deck1 | 1 | 0.46 | -24.0 | -28.2 | -8.9 | 0.01 | 85/10/4/1 | Step on boards: a hollow board; a little louder |
| Deck2 | 1 | 0.46 | -24.0 | -28.7 | -8.4 | 0.01 | 88/6/5/1 |  |
| Deck3 | 1 | 0.46 | -24.0 | -27.9 | -9.3 | 0.01 | 85/10/5/1 |  |
| Dissolve | 1 | 1.30 | -20.0 | -20.5 | -12.0 | 0.18 | 2/71/27/0 | Falling into the void: goes at once, then thins out |
| DistantCall | 1 | 1.96 | -14.5 | -17.8 | -8.6 | 1.02 | 94/4/3/0 |  |
| DoubleTell | 2 | 0.60 | -14.5 | new | -5.0 | 0.45 | 24/2/74/1 | The Double: warning: your own charge, breathed the wrong way round |
| EchoBite | 2 | 0.95 | -14.0 | new | -2.3 | 0.01 | 15/46/38/1 | Player and echo strike together: the heavy blow, answered by glass that climbs |
| EchoRush | 3 | 0.50 | -17.5 | -21.0 | -2.0 | 0.06 | 10/30/60/0 | Lunger: lunge: a rush of air that arrives with him |
| EchoSwing | 3 | 0.42 | -23.0 | new | -9.5 | 0.06 | 16/16/68/0 | An echo's swing: your own blow come back, hollow |
| EmberRush | 2 | 0.80 | -15.5 | new | -3.4 | 0.09 | 38/22/38/2 | Cinderfin: leap: a tongue of fire |
| EmberTell | 2 | 0.60 | -15.5 | new | -5.1 | 0.39 | 24/8/65/4 | Cinderfin: warning: something hot boils up |
| Finisher | 3 | 0.50 | -18.0 | -8.5 | -3.1 | 0.09 | 27/40/30/3 | Third strike, end of the combo: wider and lower, with weight behind it |
| FlaskDrink | 1 | 0.68 | -15.0 | -10.1 | -6.8 | 0.03 | 0/94/5/0 | Flask: cork, liquid, a warm tone; now quieter |
| FlaskRefill | 1 | 0.55 | -15.0 | -9.0 | -8.0 | 0.14 | 0/63/37/0 | Flask filled: a run on glass; now quieter |
| GuardDisarm | 1 | 1.41 | -14.5 | -18.2 | -2.3 | 0.01 | 13/76/10/0 |  |
| HareDig | 1 | 0.91 | -16.0 | -20.9 | -2.1 | 0.01 | 47/48/3/2 |  |
| HareKick | 2 | 0.50 | -14.0 | -22.7 | -2.9 | 0.03 | 54/6/39/2 | Mill Hare: kick: a wooden mallet |
| HareLand | 3 | 0.85 | -13.0 | -18.3 | -2.7 | 0.01 | 68/14/16/1 | Mill Hare: landing: weight, planks, grit |
| HareTell | 2 | 0.62 | -14.5 | new | -2.8 | 0.46 | 33/52/14/1 | Mill Hare: warning: gears tighten in its shoulders; before it was the crab |
| HealthMote | 1 | 0.32 | -17.0 | -11.3 | -8.1 | 0.03 | 0/36/64/0 | Health orb: a drop of glass; now quieter |
| Heavy | 3 | 0.62 | -17.0 | -9.5 | -3.0 | 0.10 | 48/31/21/1 | Heavy strike: a broad, deep swing |
| HeavyFull | 2 | 0.95 | -15.0 | new | -1.8 | 0.10 | 51/27/22/0 | Heavy strike, fully charged: the same swing with the charge breaking out of it |
| HeronCall | 1 | 1.60 | -13.0 | new | -5.1 | 0.15 | 0/25/72/2 | Lantern Heron: all lanterns out: its own cry |
| HeronSpear | 2 | 0.55 | -13.5 | new | -2.7 | 0.06 | 50/11/35/4 | Lantern Heron: strikes: a spear into water |
| HeronTell | 1 | 0.70 | -14.5 | new | -2.4 | 0.56 | 0/31/65/4 | Lantern Heron: aims: a beak drawn back, a string tightened |
| HeronWings | 2 | 0.80 | -13.5 | new | -2.1 | 0.06 | 39/35/25/1 | Lantern Heron: beats its wings: one broad push of air |
| HeronWingsTell | 1 | 0.80 | -15.0 | new | -7.0 | 0.61 | 17/10/72/1 | Lantern Heron: wings are coming: a great breath of feathers |
| HitHeavy | 4 | 0.70 | -13.0 | new | -2.1 | 0.01 | 45/17/36/2 | Heavy strike goes in: the same, twice as deep and twice as long |
| HollowTell | 2 | 0.60 | -14.8 | new | -6.5 | 0.35 | 0/34/65/1 | Lunger: warning: a hollow man draws breath |
| HoofTell | 2 | 0.65 | -15.5 | new | -2.1 | 0.48 | 4/3/85/8 | Ramkin: warning: a hoof scrapes, a snort |
| Hook | 2 | 0.80 | -13.5 | -19.5 | -2.0 | 0.10 | 44/19/35/2 | Guard-lord: dash: hook and chain go by |
| HookFling | 2 | 0.55 | -16.0 | new | -1.8 | 0.06 | 42/1/44/13 | Raker, Gleaner, Hookhand: blow: chain running out behind a hook |
| HookLow | 2 | 0.65 | -14.0 | -20.2 | -2.2 | 0.07 | 53/27/20/0 | Guard-lord: reap: the long hook, low over the floor |
| HookThrust | 2 | 0.50 | -14.0 | -21.8 | -1.7 | 0.03 | 55/7/36/2 | Guard-lord: lunge: a hard, straight thrust |
| HoundGrowl | 3 | 0.75 | -14.5 | new | -5.9 | 0.44 | 8/5/81/7 | The hounds: warning: a growl; the echo of a hound growls quieter |
| HoundHowl | 1 | 2.10 | -13.0 | new | -4.6 | 0.84 | 0/48/52/0 | The hounds: howl: a howl over the valley |
| HoundLeap | 2 | 0.55 | -15.0 | new | -2.4 | 0.08 | 23/16/60/1 | The hounds: leap: breath and paws |
| HoundSnap | 3 | 0.45 | -14.0 | new | -2.3 | 0.05 | 21/31/44/4 | The hounds: snap: teeth |
| HurtHeavy | 2 | 1.10 | -12.0 | new | -2.9 | 0.01 | 61/36/3/0 | Thrown by a heavy blow: deep and dull; the rest of the world steps back for a moment |
| HurtLight | 4 | 0.42 | -15.0 | new | -2.2 | 0.01 | 51/41/8/0 | Struck by a light blow: a knock that goes through the body |
| IceShot | 2 | 0.50 | -16.0 | new | -3.7 | 0.01 | 1/9/60/31 | Rimebell: throw: three shards leave together |
| IceTell | 2 | 0.65 | -15.5 | new | -4.7 | 0.36 | 0/0/86/14 | Rimebell: warning: ice rings, thin and high |
| KeeperPole | 3 | 0.75 | -13.5 | new | -2.0 | 0.07 | 48/31/18/3 | Lantern Keeper: pole: a long pole with a lantern at its end |
| KeeperTell | 2 | 0.80 | -14.5 | new | -5.5 | 0.61 | 0/73/25/1 | Lantern Keeper: warning: his lantern sways, the light in it gathers |
| Light1 | 4 | 0.32 | -20.5 | -11.1 | -4.1 | 0.06 | 3/32/56/9 | Light strike 1: a short cut through the air with an edge in it |
| Light2 | 4 | 0.32 | -20.0 | -11.2 | -4.4 | 0.06 | 10/39/50/2 | Light strike 2: the same going back, a little higher |
| LightSnap | 2 | 0.50 | -15.5 | new | -1.8 | 0.04 | 22/36/39/4 | Falselight: bite: it snaps shut |
| LightTell | 2 | 0.60 | -15.5 | new | -9.2 | 0.41 | 0/1/99/0 | Falselight: warning: a lantern flickers and hums |
| LordLand | 1 | 1.10 | -12.0 | new | -1.6 | 0.01 | 42/37/20/1 | Guard-lord: leap lands: a plated body comes down |
| LordTell | 2 | 0.60 | -14.5 | new | -3.2 | 0.48 | 3/15/81/1 | Guard-lord: warning: armour turns and a breath is drawn |
| Lunge | 3 | 0.40 | -19.0 | -11.6 | -4.5 | 0.05 | 44/0/34/22 | Light strike out of a roll: short, thrown forward |
| LungeHeavy | 2 | 0.75 | -16.5 | new | -4.7 | 0.21 | 62/23/15/0 | Heavy strike out of a roll: the same with the whole body in it |
| MachineCharge | 1 | 1.20 | -13.0 | new | -3.2 | 0.03 | 35/60/3/2 | Customs Machine: charge: a ton of iron starts to move |
| MachineSlam | 1 | 1.30 | -12.0 | new | -3.0 | 0.01 | 41/35/21/3 | Customs Machine: slam: iron on stone |
| MachineSlamTell | 1 | 0.85 | -13.5 | new | -3.3 | 0.64 | 1/18/78/3 | Customs Machine: slam is coming: a ratchet hauls the shield up; before it was the player's own charge |
| MachineSpin | 1 | 1.00 | -14.0 | new | -1.7 | 0.09 | 36/26/36/2 | Customs Machine: spin, shield in flight: a plate whips round |
| MachineTell | 1 | 0.90 | -13.5 | new | -1.5 | 0.75 | 8/3/66/22 | Customs Machine: charge is coming: pressure rises in the boiler |
| Music_Awakening | 1 | 96.00 | -13.2 | -14.2 | -2.0 | loop | 91/9/0/0 | Awakening, Lost Valley: the part you know: drone, voices, glass bells |
| Music_Boss | 1 | 87.27 | -12.1 | -11.5 | -1.1 | loop | 50/43/7/0 | Bosses: the part you know: strings, brass, drums |
| Music_Coast | 1 | 86.40 | -12.3 | -11.9 | -1.9 | loop | 31/62/8/0 | War Front, Salt Pans: the part you know: horn, strings, harp |
| Music_Dusk | 1 | 80.00 | -14.2 | -13.9 | -2.1 | loop | 51/45/3/0 | Fenlight, Old Capital: the part you know: celesta, low strings |
| Music_Fire | 1 | 90.00 | -12.0 | -11.4 | -1.9 | loop | 56/40/4/0 | Ashforge: the part you know: cello, drums |
| Music_Grass | 1 | 86.40 | -11.2 | -10.9 | -1.9 | loop | 22/68/10/0 | Greenwood: the part you know: violin, harp |
| Music_LastFight | 1 | 87.27 | -13.7 | new | -2.0 | loop | 29/62/9/0 | The last two fights: new: choir and piano over the bosses' beat, in C minor |
| Music_Snow | 1 | 90.00 | -13.8 | -13.5 | -2.2 | loop | 50/47/2/0 | Highmarch, Buried Pass: the part you know: felt piano |
| Music_TenseCoast | 1 | 14.40 | -13.2 | -13.2 | -2.2 | loop | 81/14/5/0 | Fighting on the coast, laid over the piece: was in the wrong key, now in that of its piece |
| Music_Title | 1 | 72.00 | -15.3 | -15.1 | -2.2 | loop | 52/46/2/0 | Title music: harp, felt piano, choir; 72 s instead of 36 |
| PangolinBounce | 2 | 0.80 | -13.0 | new | -1.7 | 0.01 | 40/44/17/0 | Kiln Pangolin: bounces, struck back: a hollow shell; higher with every blow that sends it back |
| PangolinClaw | 2 | 0.50 | -14.5 | new | -2.0 | 0.06 | 59/13/27/1 | Kiln Pangolin: claws: scrape over tiles |
| PangolinCrack | 1 | 1.40 | -12.0 | new | -2.5 | 0.01 | 22/42/30/6 | Kiln Pangolin: cracks: fired clay gives way |
| PangolinCurl | 1 | 0.75 | -14.0 | new | -3.4 | 0.59 | 1/15/81/3 | Kiln Pangolin: curls up: plate after plate closes |
| PangolinPour | 1 | 1.90 | -15.0 | new | -3.0 | 0.48 | 18/63/7/11 | Kiln Pangolin: pours: molten, heavy, spitting |
| PangolinRattle | 1 | 0.75 | -14.5 | new | -4.3 | 0.53 | 0/4/86/9 | Kiln Pangolin: tail, throw or claws are coming: plates rattle like a snake |
| PangolinRoll | 2 | 1.30 | -14.0 | new | -2.1 | 0.76 | 41/40/18/1 | Kiln Pangolin: rolls: a millstone on its way |
| PangolinThrow | 2 | 0.80 | -14.5 | new | -1.7 | 0.06 | 44/0/49/6 | Kiln Pangolin: throws its blades: plates let go together |
| PangolinWhip | 2 | 0.65 | -14.0 | new | -1.8 | 0.08 | 41/35/24/0 | Kiln Pangolin: tail: a whip with weight |
| Parry | 3 | 1.10 | -12.5 | -11.4 | -2.3 | 0.01 | 10/2/82/6 | Parry caught: bright steel with a tone that stays |
| ParryRaise | 2 | 0.28 | -23.0 | new | -7.2 | 0.04 | 10/1/51/38 | Raising the blade to parry: cloth and a touch of steel |
| PlateClose | 1 | 0.46 | -15.0 | -18.3 | -2.8 | 0.06 | 72/11/16/1 | Iron plate shuts: louder |
| Plunge | 2 | 0.80 | -17.0 | new | -10.1 | 0.33 | 85/5/10/0 | Plunge from the air: a long fall of steel, down into the ground |
| PotLob | 2 | 0.55 | -15.5 | new | -3.1 | 0.01 | 47/38/14/1 | Slagtoad: throw: a wet heave |
| PotTell | 2 | 0.65 | -15.0 | new | -3.6 | 0.01 | 5/87/8/0 | Slagtoad: warning: a pot begins to boil over |
| PourTell | 1 | 1.10 | -15.0 | new | -2.5 | 0.83 | 2/35/60/2 | Kiln Pangolin: the furnace is about to pour: a deep glow that climbs |
| RamClick | 1 | 0.42 | -14.0 | new | -2.5 | 0.01 | 6/7/77/11 | Clockhorn Ram: a notch of its horns: one click for each run to come, each higher |
| RamCrash | 1 | 1.60 | -11.5 | new | -2.3 | 0.01 | 43/29/27/1 | Clockhorn Ram: into a wall: rock breaks and rolls |
| RamHooves | 2 | 0.95 | -12.5 | new | -2.9 | 0.01 | 60/27/12/1 | Clockhorn Ram: stamp, landing: both forehooves into the ice |
| RamRoar | 1 | 1.70 | -12.5 | new | -5.0 | 0.24 | 38/28/33/1 | Clockhorn Ram: calls the snow: a horn with a throat |
| RamRun | 2 | 1.25 | -14.0 | new | -1.8 | 0.51 | 59/38/3/0 | Clockhorn Ram: run: hooves on ice, getting nearer |
| RamSweep | 2 | 0.60 | -14.0 | new | -1.6 | 0.07 | 63/24/13/0 | Clockhorn Ram: horns sweep: heavy brass through the air |
| RamSweepTell | 1 | 0.55 | -15.5 | new | -7.9 | 0.35 | 1/9/85/5 | Clockhorn Ram: sweep is coming: a spring winds up |
| RayDive | 1 | 1.20 | -14.0 | -18.3 | -3.2 | 0.01 | 43/28/29/0 | Mirror Ray: dive: it goes under |
| RayLash | 2 | 0.60 | -14.0 | new | -2.2 | 0.07 | 32/1/56/11 | Mirror Ray: tail: a wet whip |
| RaySkim | 2 | 1.10 | -14.0 | -19.1 | -1.7 | 0.08 | 30/8/47/14 | Mirror Ray: wings: a wing skims the water |
| RayTell | 1 | 1.00 | -14.5 | new | -4.9 | 0.69 | 17/18/65/0 | Mirror Ray: warning: a long note from under the water |
| RearBell | 1 | 2.61 | -14.5 | -17.0 | -5.6 | 0.01 | 0/65/35/0 |  |
| Record | 1 | 1.00 | -20.0 | -20.0 | -9.8 | 0.03 | 2/82/16/0 | An echo is planted: answers at once, then glows |
| RelayBreak | 1 | 1.41 | -14.0 | -16.7 | -2.4 | 0.02 | 13/55/32/1 |  |
| RepeatWarning | 1 | 0.75 | -15.0 | -19.4 | -6.8 | 0.56 | 0/53/46/0 | The Double and the Keeper: last warning: a glassy pull that ends on the blow |
| Replay | 1 | 1.00 | -19.0 | -20.6 | -9.4 | 0.18 | 2/80/18/1 | An echo plays: three rising notes of glass |
| Roll | 3 | 0.42 | -24.0 | -22.8 | -10.3 | 0.10 | 43/28/28/0 | Dodge: cloth, a soft push |
| RootTear | 1 | 0.63 | -17.0 | -23.0 | -1.6 | 0.01 | 37/57/4/3 | Roots tear: louder |
| SaltRush | 2 | 0.95 | -16.0 | new | -6.6 | 0.09 | 32/0/54/14 | Pan Skate: run: a long hiss over salt |
| SaltTell | 2 | 0.60 | -15.5 | new | -5.6 | 0.41 | 3/0/61/37 | Pan Skate: warning: runners grind in salt |
| SeedFlight | 2 | 0.40 | -16.0 | -19.7 | -2.5 | 0.01 | 1/26/73/1 | Spitter: shot: a seed whistles off |
| SeedImpact | 2 | 0.30 | -18.0 | -26.5 | -1.8 | 0.00 | 21/36/33/10 |  |
| Sfx_BowLoose | 1 | 1.00 | -11.0 | -8.5 | -4.1 | 0.03 | 11/7/60/21 |  |
| Sfx_LifeDraw | 1 | 2.60 | -11.5 | -6.5 | -6.6 | 2.10 | 21/14/65/0 |  |
| Sfx_SwordStuck | 1 | 1.00 | -13.5 | -16.1 | -1.7 | 0.01 | 44/32/22/1 |  |
| Sfx_WaterSpout | 1 | 2.00 | -11.5 | -6.9 | -7.0 | 0.24 | 9/12/74/5 | Water shoots up: a little quieter |
| Shallows1 | 1 | 0.46 | -23.5 | -25.8 | -10.9 | 0.01 | 20/37/35/8 | Step in water: a small splash; a little louder |
| Shallows2 | 1 | 0.46 | -23.5 | -27.2 | -9.6 | 0.01 | 8/47/37/9 |  |
| Shallows3 | 1 | 0.46 | -23.5 | -24.2 | -12.5 | 0.03 | 9/50/33/8 |  |
| ShellFlip | 1 | 0.67 | -16.5 | -20.0 | -2.6 | 0.01 | 62/31/5/1 |  |
| ShellShatter | 1 | 0.94 | -15.0 | -16.6 | -4.6 | 0.01 | 17/3/76/4 |  |
| Shield | 3 | 0.60 | -16.0 | -14.4 | -1.7 | 0.01 | 4/27/57/12 | On a guard: dull bell of a shield that holds |
| ShieldCrack | 2 | 1.00 | -12.5 | -11.4 | -2.2 | 0.01 | 59/14/23/4 | A guard breaks: crack, thump, ringing pieces |
| SlagLand | 2 | 0.95 | -14.5 | new | -2.0 | 0.01 | 54/8/12/26 | Slagtoad: lump lands: splash, then it hisses |
| SoldierSweep | 3 | 0.50 | -17.5 | -20.2 | -3.5 | 0.07 | 38/22/39/1 | Guards: a cut: a broad blade, there when it strikes and not after |
| SpearBrace | 1 | 0.60 | -15.0 | -28.5 | -1.7 | 0.01 | 21/22/40/16 | Charging lines on the War Front: warning: shafts set against the ground; it was the quietest sound of the game |
| SpearThrust | 2 | 0.40 | -17.0 | new | -2.2 | 0.05 | 29/3/55/13 | Guards: a thrust: a narrow point going by |
| StagCall | 1 | 1.90 | -13.5 | new | -5.3 | 0.38 | 11/21/67/1 | Belfry Stag: calls: a belling stag |
| StagHoof | 2 | 1.00 | -12.5 | new | -2.0 | 0.01 | 62/26/11/1 | Belfry Stag: hooves: wood and earth |
| StagPeal | 2 | 2.20 | -13.0 | new | -1.9 | 0.04 | 71/29/0/0 | Belfry Stag: rings: the bells in its antlers |
| StagRake | 2 | 0.70 | -14.0 | new | -1.8 | 0.09 | 32/32/36/0 | Belfry Stag: antlers: a tree swung sideways |
| StagRakeTell | 1 | 0.55 | -15.5 | new | -2.0 | 0.39 | 4/43/52/1 | Belfry Stag: antlers are coming: branches creak |
| StagRun | 2 | 1.25 | -14.0 | new | -2.2 | 0.01 | 44/35/21/0 | Belfry Stag: run: hooves on boards and earth |
| StagScrape | 2 | 0.60 | -15.0 | new | -2.4 | 0.17 | 12/9/76/3 | Belfry Stag: scrapes: a hoof draws a line |
| StagSnag | 1 | 1.00 | -13.0 | new | -2.9 | 0.01 | 37/29/32/2 | Belfry Stag: caught in a post: timber splits |
| Stampede | 2 | 0.85 | -15.5 | new | -2.0 | 0.38 | 74/17/9/0 | Ramkin: run: hooves |
| Stone1 | 1 | 0.20 | -23.0 | -27.5 | -3.2 | 0.00 | 28/32/29/11 | Steps on stone: sole and grit, no longer felt slippers |
| Stone2 | 1 | 0.20 | -23.0 | -28.1 | -2.1 | 0.00 | 28/35/33/5 |  |
| Stone3 | 1 | 0.20 | -23.0 | -27.4 | -1.6 | 0.00 | 24/41/31/4 |  |
| Touchdown | 2 | 0.30 | -26.0 | new | -7.4 | 0.01 | 91/2/7/0 | Touching down: two feet, a little grit |
| WakeReturn | 1 | 1.20 | -16.0 | -19.0 | -5.1 | 0.72 | 22/66/11/1 | Glow comes back: louder |
| WardOpen | 1 | 2.88 | -16.0 | -18.5 | -7.6 | 0.01 | 0/82/18/0 |  |
| WardRise | 1 | 1.56 | -15.0 | -18.3 | -8.7 | 0.82 | 79/18/3/0 |  |
| Winch | 1 | 1.85 | -16.0 | -21.0 | -3.1 | 0.74 | 84/13/2/1 | Winch: louder |
| Windup | 1 | 0.85 | -21.0 | -9.9 | -10.8 | 0.17 | 66/10/23/1 | Charging: air drawn in, steel under strain |
| WingDive | 2 | 0.50 | -16.5 | new | -2.3 | 0.07 | 35/1/63/0 | Leafwing, Snuffwing: dive: wings folded, falling |
| WingTell | 2 | 0.55 | -15.5 | new | -3.4 | 0.44 | 0/0/98/2 | Leafwing, Snuffwing: warning: dry wings begin to shake |
| WoodLash | 2 | 0.55 | -15.5 | new | -2.0 | 0.07 | 53/11/35/1 | Stumplash: blow: and lashes |
| WoodTell | 2 | 0.65 | -15.5 | new | -1.8 | 0.46 | 2/36/62/1 | Stumplash: warning: a root creaks under tension |
