# The Cablewright, guard of the Last Span

A guard boss in an area of its own. Asked for by the owner in N207: "maybe there should be one more guard boss that we face in the
game, maybe in a new area". Built on the side branch `claude/new-guard-boss-0f32ed`. **It is not in the journey yet**: whether and
where it goes in is the owner's decision.

## Choices made without asking (say so if you want one changed)

| | Choice | Other way it could go |
|---|---|---|
| 1 | Name: **CABLEWRIGHT**. Area: **The Last Span**. Both are working names. | Any other name; only the boss bar and the level list show them. |
| 2 | The one idea: **nail the thrown pin into the ground, and the boss is tied to it.** | |
| 3 | Place in the journey, as a proposal: **between Ashforge and Fenlight**. | After Fenlight, or an optional side way. |
| 4 | It guards for a reason and is not evil: it holds up the last bridge. Beaten, it lets go, and **the bridge holds without it**. | |
| 5 | It leaves **no piece of the crown**: the seven pieces are given out already. *(Since 1.3.0 it keeps a clasp of it, D99.)* | It could give a level, or an upgrade. |
| 6 | Solo it takes one nailed pin to open it in every stage; two players must nail **both** pins in the last. | |
| 7 | It never goes down on all fours. When a pin is nailed it is jerked round and strains at the line, standing. | |
| 8 | Its armour takes most of a blow, never all of it: every hit counts a little. | Full armour while the line is wound in. |
| 9 | Two players must hold the winch with both pins at once; alone, one is enough. | One pin for two as well. |

## Who it was
Ashforge forged the cables and Fenlight lay on the other side of the gorge. The Cablewright strung the hanging bridges between the
two, and lived on them. When the king died and the war came, it cut them, one after the other, so that no army could cross. The last
one it could not bring itself to cut. It has held it ever since, with the great cable over its own shoulders, and lets nobody on it.
It is the game's question again, hold on or let go, in one body.

None of this is written on screen. One sees it: cut bridges hanging down the walls of the gorge, one that still stands, and at its
head somebody with the cable round them.

## Where: the Last Span
A deep, dry gorge between the works of Ashforge and the wet land of Fenlight. That is why it lies there: ochre and umber rock from the
one side, pale teal mist from the other coming up out of the deep. Dry grass, bridge towers and drums of green bronze (verdigris).
Neither Highmarch's snow nor Ashforge's black iron.

- **The way** is one forged landscape and winds down one wall of the gorge: from the gate to the drum yard, up to **the lookout**, from which
  one sees the whole gorge and the towers of the great bridge far off; back down to a chasm and over the first rope bridge; along the terrace
  past the old wheel, down to the landing and the winch yard; over the second bridge, round a stack of rock and up to the bridgehead.
  A side way leads out to a nook with the stump of a cut bridge.
- **Teaching without words, first bridge:** it has come down and hangs from the far side, in plain sight. On the near side a big pin stands
  loose in the ground with the bridge's cable on it. Each blow drives it deeper and hauls the bridge up a step.
- **Teaching without words, second bridge: the runaway winch.** The wind drives a drum that swings its loose line round the yard at the height
  of a knee, as the boss will. One jumps it, and hammers a pin between two passes. When the line meets a pin that is deep enough it
  catches, and the winch hauls up the bridge. A pin that is not deep enough is wrenched up a notch each time, or torn loose.
  Alone: one line, one pin. Two players: two lines opposite each other, and both pins must hold at once.
- **Three guard posts** of two foes each, one more with two players, each in a wide place: drum yard, terrace, landing.
- **Checkpoints:** at the chasm, at the winch yard, before the bridgehead. An echo spring stands in the winch yard.
- **To find:** five little pulleys, one of them in a box on the lookout.
- **The arena:** the round bridgehead, 16 m from the middle to the edge, paved, open to the gorge on three sides. No posts and no
  walls to hide behind. The great bridge leaves it in the north, and is the way on.

## Shape
Tall, heavy and broad above narrow legs, bent a little forward under what it carries: **a bronze pulley wheel as wide as its
shoulders on its back**, standing up like a disc. From the far camera that disc is the figure. Blue work coat, open and
weathered, quilted at the shoulders, leather apron, bronze arm guard on the throwing arm, a rust-red scarf, grey braids; the face weathered
and tired rather than wicked. Painted like the Guard-lord: warm and cool bands, ink line, worn edges.

**Weapon: the bridge pin**, a bronze wedge as long as an arm with an eye at its head, on a steel cable that runs over the wheel.

## The one idea: a fight with two ends
The pin is thrown and sticks in the ground. From then on the boss is at one end of a line and the pin at the other.

- **Hammer the pin.** Every blow on it drives it deeper: a light one by one notch, a heavy one by two. It sinks where one can see it.
- **Nailed fast, it does not come out.** The boss pulls, is jerked round, and stands **wide open** until it has torn it loose.
- **Meanwhile the boss is not idle.** It runs the line round like a scythe, sends waves along it, comes flying along it, or hauls it in.

With two players one hammers while the other keeps it busy, and they change over when the line comes round. Alone one hammers between
the sweeps; fewer notches are needed.

No other boss has anything on the ground that players work at while it fights, and none has a second end.

### Where to hit
| It looks like | It means | A blow does |
|---|---|---|
| Line wound in: cable thick on the wheel and round the body | Armoured | a third; it rings |
| Line out: the wheel is bare, its hub shines, the coat hangs open | Can be hurt | the whole |
| Pin nailed, or its throw parried: jerked round, arm stretched toward the pin | Wide open | half as much again |

## Moves and their answers
The common glint marks what can be parried. Nothing is drawn on the ground. By the rule D78: **a parried Cast opens the boss; a parried Cuff
only stops the blow; Round, Zip and Shove can't be parried**, they have to be dodged, and show the red sign (`ParryCue.ShowHeavy`). It runs down to the moment the
blow meets the player who is next (`CablewrightBrain.TimeToHeavy`), so that with the Round it says when to jump: it hangs on the line where
the line will meet them, and on the boss's chest when it comes itself. Whoever stands out of its way gets none.

| Move | Seen in the body | Answer |
|---|---|---|
| **Cast**: throws the pin at somebody far away | swings it round twice beside itself, leans back; glint | step aside, or parry: it flies back and staggers the boss. Missed, it sticks. |
| **Round**: runs with the line stretched, which sweeps the ground at knee height | leans into the line, looks along it | jump. Once in stage 1, on to one and a half rounds in stage 2, and it may turn back in stage 3 |
| **Ripple** (from stage 2): whips the line, a hump runs along it to the pin | both arms high, then down | whoever hammers jumps, or steps off the line; whoever is near the boss has an opening |
| **Zip**: is pulled along its line to the pin, wheel first | crouches, the wheel begins to turn and to spark | get off the line. It ends beside the pin, which it tears out |
| **Haul**: drags the pin home over the ground | leans back, hand over hand | jump it, or be elsewhere. Also what ends the line if nobody nails it |
| **Cuff**: a short swing of the pin on a bit of cable, twice from stage 2 | pin drawn back low behind the hip; glint | roll, or parry: that stops the blow and no more. Comes when somebody stays close with the line wound in |
| **Shove**: turns once right round and bats with the wheel | the wheel dips toward somebody | step back. Against whoever only stays behind it, or strikes on and on |

Nothing beats all of it: far away one is thrown at, close one is cuffed, on the line one is ridden down, beside the pin the line comes
round. Standing still is never right, and neither is only hammering or only hitting.

## Stages
| | From | New |
|---|---|---|
| 1 | full | Cast, Round, Zip, Haul, Cuff |
| 2 | two thirds | Ripple; the Round goes further and faster; second Cuff |
| 3 | one third | **Two pins.** Both stick, the line runs from one over the boss to the other. It rides between them. Alone: nail either. Two players: nail both. The Round may turn back |

Between stages it hauls everything in and its wheel runs up, howling. That is its only pause, and every blow counts whole then.

## Entrance
From the way one sees it, small and far, with the bridge's cable over its shoulders. When both step on to the bridgehead, it looks
round, lays the cable over the bollard (the bridge sags and creaks), takes the pin up from the ground, swings it once so that the
cable runs whistling over the wheel, and lets it hang. Then it begins.

## End
The last blow: it reaches back for the cable on the bollard, not for the pin. Then it opens its hand. The wheel spins free, and it
bursts into bronze pieces, as every boss does. The cable slips from the bollard. One waits for the bridge to fall. It drops by a hand's
breadth, and hangs, and holds. The way on is open.

## How it differs
| | Guard-lord | The Double | Lantern Keeper | Cablewright |
|---|---|---|---|---|
| Idea | break the ward with bells, duel | learns your own moves | light and dark, the crown's memory | nail the pin, two ends of one line |
| Weapon | long crook with a hook | your sword | lantern pole, chain hooks | thrown pin on a cable |
| What moves the fight | her steps | what you did before | his acts | where the pin lies |
| What players do besides hitting | ring bells | vary | mirrors, lanterns | hammer |
| How it is opened | parry, broken ward | break its habit | light | nailing, parry |
| Body | slender, quick, feathers | like you | robed, tall | broad, heavy, a wheel on its back |

Near things to keep apart: the Keeper's hooks **pull players**; this line never does. The Belfry Stag gets caught on posts that stand
there; here players make the post themselves, anywhere on the floor. The Ram is lured into walls; this boss cannot be lured into
anything.

## Sound
All made by `Art/Audio/Claude/make_span.py`; nothing from outside.

- **His own:** the cable running out, humming past, snapping tight and straining; the pin landing, struck, nailed fast, torn out and dragged; the
  drum on his back; the flight along the line; the wave; fist, steps, breath and fall. A pin rings higher the deeper it is in.
- **The gorge:** wind out of the deep and creaking ropes.
- **His music:** a hauling song in a quick three, E minor, with a hammer in it, and a tense layer over it.

## Numbers
The boss: `Assets/Echo/Config/Cablewright.asset`. The winch: `Assets/Echo/Config/LastSpan.asset`. Health goes through `BossNumbers` like everybody's, so that difficulty and a partner
count as elsewhere. Aim: 2 to 3 minutes for two skilled players.

## Try it
Title screen, Levels, Practice, **The Last Span (test)**. Or in the Editor: open
`Assets/Echo/Scenes/LastSpan.unity` and press Play. `Echo/Build Last Span` in the menu makes the scene anew.

## Pictures
Taken in the game with two players (`LastSpanCapture`, only with `-spanPictures FOLDER`).

![The gate](01-gate.png)
![The lookout](09-lookout.png)
![The old wheel](10-old-wheel.png)
![The bridge hangs](02-hanging-bridge.png)
![Three blows later](03-bridge-hauled-up.png)
![The runaway winch, two lines for two](11-runaway-winch.png)
![Both pins hold it, the bridge comes up](12-winch-held.png)
![The bridgehead](04-bridgehead.png)
![Cast, from close by](05-cast-close.png)
![The line mows](06-line-mows.png)
![The red sign: the line comes, jump](13-red-sign.png)
![Nailed fast](07-nailed.png)
![The bridge holds](08-bridge-holds.png)
