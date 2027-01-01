# The Tangled Mile (N429)

The owner, 2026-12-31: "Maybe there can be a tangled area halfway through the game? That has a tutorial for the new moves, then some enemies, and an obstacle course with a timer and you have to hit a certain time in order to proceed, but you can go for a record time like there can be gold, silver, and bronze times or medals if you are facing a partner and there can be the trinkets there as well."

Everything else here was filled in by Claude and is for the owner to judge. No boss in this stage: it is a breath between the Clockhorn Ram and Ashforge, and a place to race.

## Where
Between the Buried Pass and Ashforge: stage 8 of 14, seven before it, six after. Scene `TangledMile`. In the level list: "The Tangled Mile", "The couriers' road that remembers itself".

## What it is
The old king's couriers carried letters from Highmarch down to Ashforge on this road, and raced each other for it. The past has swallowed the road: pieces of it hang in the air, one arch stands there three times over, roots of wire and violet light hold it together. The couriers still run. They are echoes, and nobody has told them that there is nobody left to write to.
So the place shows what an echo is: a deed the world can't let go of, done again and again, on the same line.

## The way (a player who knows it: about 6 minutes; the first time 10 to 12)
One land, modelled whole (D51). It winds and climbs, never a straight line (D50): down out of the pass's cave into a hollow, round it upwards over the four lessons, through a court, and out over the course, which runs back over the hollow in a loop and ends right above its own start.

| Part | What is there |
|---|---|
| **1 Hollow** | Checkpoint. A courier's echo runs past, leaps where the road is gone, and an echo of its own pushes it over: shown, not told. |
| **2 The gap: push** | A gap no jump crosses (with every run-speed upgrade too), only a jump with the echo's push. A side ledge with a trinket needs a second one. |
| **3 The snatchers: dodge** | A narrow way between roots that snap at whoever comes past, twice, quicker than one roll lasts. They hold on to an echo that was left behind and stay shut round it for four seconds. Everybody walks through behind it. |
| **4 The knot: strike** | A knot of roots over the way with a green core. An ordinary charged blow bends it and it springs back; a blow that the echo has struck breaks it. |
| **5 The two hammers: guard** | Two old post-house hammers that swing at the same moment from two sides at whoever stands on the plate. One is for the player's own blade, one for the echo's. Both caught: they stay up, and the gate opens. |
| **6 The post house's court** | Checkpoint. Two fights, never more than five at once: foes of the stages before, as violet echoes among the road's things. They come out of what the place remembers. In the second one, two carry a light that only an echo's blow puts out. |
| **7 The course** | Checkpoint at its start. See below. |
| **8 The way on** | A gate with three seals over it. Behind it the arch that leads down to Ashforge. |

Beside each lesson stands a spring of echoes, so nobody is ever left without one, and the sign with the picture and the two buttons (`MoveSign`, `move_6` to `move_9`). Each lesson is crossed by everybody; what opens a way for all needs doing once, or once by each of the first two where it is quick.

## The course
- **Start.** Everybody who is alive stands in the start gate. Three lamps light one after the other with a note each, then the gate drops: all start together. Alone it is the same.
- **On the way** (35 to 45 seconds for somebody who knows it): two gaps that go faster with a push, a row of snatchers one rolls through, a knot that costs time unless it is struck with the echo, moving pieces of road, and one fork: a longer safe way and a short one that needs two pushes in a row. Whoever falls stands at the last place they reached a moment later; the clock goes on. Springs beside the way fill an echo in passing.
- **The clock** hangs large in the world where the camera sees it, one line for each player in their colour (`WorldNumber`/`TimeNumerals`), as in the Training Ground.
- **The couriers.** A violet echo of a courier runs the way at the pace of the next better medal than the best one so far: first bronze, then silver, then gold. One courier, not three. It never stands in anybody's way.
- **Bronze opens the gate for everybody**, as soon as one of the party has it. It stays open. Three seals over the gate: bronze, silver, gold; each lights up when it is won, with a mark in the winner's colour.
- **Against the partner.** Who rings the bell first gets a wreath of light over their head and a mark in their colour on the post by the start. The marks stay for the visit, the best time of each player and the best medal are kept with the game (as `CourseRecords`, under its own key).
- **Again at once.** From the bell a slide of roots leads down to the start, three seconds. Whoever wants on goes through the gate instead.
- **Not a wall.** After three runs that missed bronze, the bronze time grows by 8 % with each further one, up to 40 %; silver and gold stay. (Two skilled players make bronze on the second or third try.)
- All in the config: bronze 50 s, silver 40 s, gold 33 s, set after the runner's times: short 27 s, long 31 s.

## To find
Five "Courier seals", lead stamps on a ribbon: one under the gap, one behind the snatchers, one in the court up on a wall, two on the course's long way round. Never on the shortest line: the race and the search are two visits.

## Look
The tangled zones' palette (art bible: network glow, pale violet-white, roots, wire and plating grown together; pieces of buildings repeat, hang in the air), over the stone of Highmarch at its beginning and the first soot-brown of Ashforge at its end. Cold evening light, a warm lamp at each checkpoint. Roots that are cut have a small green core (D90: the tangled heals).

## Sound
Its own ambience bed: wind in wires, a far post horn that is answered by itself a moment later. In the court the usual fight music; on the course a quick beat that gains one voice with each medal's pace. Existing sounds first.

## Not in it
No boss, no upgrade shop, no new enemy kind, no text besides the usual menu names.
