# Where to hit a boss

**Status: built 2026-12-24, last changed 2026-12-25 (D68), not playtested yet.** Replaces the hexagons and brackets of issue 6. One language for all bosses. The rules it serves are D49 (the body tells, nothing on the ground) and D62 (a player who has never seen the boss can point to the open and the shielded places in a still picture).

## What others have learned
1. **The weak spot is a part of the body, not a sign on it.** Guerrilla made the weak spots of its machines real components that come off piece by piece; targets that were too thin got too little to hit ([making of Horizon's machines](https://blog.playstation.com/2017/02/24/the-making-of-horizon-zero-dawns-machines/)).
2. **It must look inviting, not dangerous.** Players keep away from spikes. A thing should look clearly usable or clearly not, and stay open for at least one full combo ([Birkhead, boss design tips](https://www.gamedeveloper.com/design/opinion-boss-design---tips-from-a-combat-designer)).
3. **One cue, one meaning, always.** Once a cue is learned, attention is free for the fight ([Kubodera, readability in action RPGs](https://www.gamedeveloper.com/blogs/designing-for-difficulty-readability-in-arpgs)).
4. **Contrast goes where the player should look, and the rest stays calm.** Valve put light, detail and strong contrast on what matters and kept everything else quiet ([Valve on art and gameplay](https://www.gamedeveloper.com/art/in-depth-how-valve-makes-art-to-enhance-gameplay)).
5. **Wear must be visible.** Without bodies that come apart, hits feel like nothing ([Hugo Martin on Doom Eternal's demons](https://www.pcgamer.com/hugo-martin-doom-eternals-destructible-demon-system-makes-such-an-impact-2016s-doom-is-now-hard-to-play/)).
6. **The start of a movement takes the eye, a steady one doesn't** ([Abrams and Christ 2003](https://pubmed.ncbi.nlm.nih.gov/12930472/)). Brightness, size and movement guide attention at least as well as hue (Wolfe and Horowitz 2004, 2017, listed at the [Visual Attention Lab](https://search.bwh.harvard.edu/new/publications.html)).
7. **Never by colour alone.** Add a shape and another sense, such as sound ([Xbox guideline 103](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/103)). Large things need a contrast of 3 to 1 with what is behind them, and light with a dark edge works on any background ([guideline 102](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/102)).
8. **At most three flashes in a second** ([WCAG 2.3.1](https://www.w3.org/WAI/WCAG21/Understanding/three-flashes-or-below-threshold.html)).

## What follows for Echo
- The camera is 16 to 38 m away and looks down by 29 to 50 degrees. A part is 20 to 60 pixels wide there, so the sign must be a **patch about a metre across**, on the top or the side of the body.
- Most bosses are pale: ivory, marble, snow. Light alone vanishes on them. It needs **dark around it**.
- The scenes are painted in flat steps with ink lines. Light falls in **flat steps** too, with hard edges.
- Two players hit from two sides. A sign that turns to the camera lies about where the part is. A light in the body doesn't.
- Violet-white light already means the living machine (art bible), and every beast is built around such a core. The gold star (parry) and the violet star (laser) stay what they are, so nothing here is a star.

## The language: light gets out
| The body | What it says | What you see | What you hear |
|---|---|---|---|
| **Shut** | It only rings here | Closed, whole and dull. The core behind it is down to embers | |
| **Struck while shut** | Not here | A ring of light with a dark edge runs along the plates from where the blade met them. Cold sparks fly back at you | The clang of a shield |
| **Never covered** (a flank, a bell) | A blow counts, not for much | The core glows low, with a little of its light on the plates around it. Nothing dark, hardly a seam | |
| **It opens** | Now | One flare in half a second. Slivers of light burst out | The ward's opening note |
| **Wide open** | All you have | Plates dark as a crust over embers, broken by bright seams that run outward. The core at its brightest, its own frame left clear. Light on the plates beyond. Slivers stream away. One slow breath in 2.2 s | |
| **It shuts** | Too late | The light goes in, the plates are whole again | Plates closing |
| **It wears down** | Nearly there | The seams gape wider, reach further and burn brighter | |
| **You stand at an open part** | You can reach it | It answers a little brighter | |

Brightness and shape carry all of it. In grey it reads the same.

## Each boss
| Boss | Open | Shielded |
|---|---|---|
| Customs machine | The bell on its back, always; its chest when the guard is down. Yellow lamplight, the only light that is not violet | The shield |
| Guard-lord | Her chest, wide after the bells fall silent | All of her while she is warded; the ring runs along the cage of light |
| Mirror Ray | The relay under each lid | The shell, and relays with their lids down |
| Clockhorn Ram | Both flanks, wide when it skids, jams or reels | Horns and back |
| Kiln Pangolin | Its belly on its back; both flanks when it uncurls, reels or has lost its blades, until it has grown them back | The coat, and all of the ball |
| Lantern Heron | Its head and the basket of light in its chest while its bill is stuck | Its stilts |
| Belfry Stag | The star in each flank, wide when it is snagged, brakes, reels or lands | Rack and bells |
| Mill Hare | The core in each hip, wide while it recovers | Nothing rings. Its armour lets half of a blow through while it isn't open; at half its health it sheds that |
| The two Hounds | The light between the open ribs of each flank; bright and quick while it is open (after a run, a leap or snaps that missed, a reel). Only an open dog can be hurt. On a fallen one it beats faster and faster: a blow there sets its waking back. They bring their own light (`ValleyHound`), not `BossHitZones` | Head, chest and back plates. The one that isn't solid after a howl is a dark, see-through memory |
| The double | Its breast: wide after each attack, when enough blows have knocked its sword aside, and while it kneels between the parts; its back always a little. Every blow does something | Its sword, in front of it: a blow there still does a third |
| Lantern Keeper | Anywhere on him: a little while his light burns, much more while it is out and his breast beats warm. A parry opens him; so do the little flames round him and round the lamps, once they are all struck out | The crown over his head: whoever jumps on it is thrown off |

## In the project
- Numbers: `Assets/Echo/Config/HitZones.asset`. Looks only. What a blow does stays in each boss's own config.
- `BossHitZones` shows it on the boss's own materials (`EchoOpenings.hlsl`, used by `Echo/Toon` and `Echo/Glow`). `PartLight` and `ShieldRing` hold the timing.
- A new boss names its parts once (`Weak`, `Plate`) and says every frame what each one is. The part has to be on the side the camera sees. If the model hides it, change the pose or the model, not the sign.
