# The Tangled Mile: how to read layout.json

`layout.json` is written by `Art/Blender/Claude/TangledMileLand/layout.py` out of `land.py`, the plan the land itself is made from. All places are Unity coordinates `[x, y, z]` in metres, `y` is the floor (signs, lamps, seals and the clock: their middle). `yaw`: 0 looks north (+z), 90 east (+x).

## The way
Out of the cave in the west (-54, -6), down to the hollow (-26, 0) at the shore of a deep basin. East over the gap, north through the snatchers' lane, east past the knot, to the hammers' plate (34, 11), north through their gate into the court (37, 31), west to the start (19, 34). The course runs west over the basin (y 8.6 to 12), turns at the far end, comes back east one storey higher along the mountain (y 14 to 18.6) and ends on a headland right above its start. The exit gate is north of the bell. So nothing that one walks on ever lies between the camera and another way.

## What the entries mean
- `hollow.courier`: the run of the courier who shows the push; `courier_jump` gives the numbers of the points where it leaps, is pushed, lands.
- `gap`, `course.gaps`: `width` between the edges, `rise` how much higher the other side is. `push`: `only`, `quicker` (`else` says what the slow way is) or `no need`.
- `snatchers.pairs`, `course.snatchers`: `at` the middle of the lane, `yaw` the way one walks, `left`/`right` the feet of the two roots. They turn their +x to the middle: `TM_SnatcherBase` and `TM_SnatcherArm` at the foot (the arm 0.35 higher), `TM_SnatcherTip` a child of the arm at (0, 1.45, 0). Left root: yaw = lane's yaw; right root: yaw + 180.
- `knot`, `course.knot`: `solid` is the box that stops everybody while it stands.
- `hammers`: each `pair.at` is the foot of a post, its +z looks at the plate; the hammer hangs 1.05 over it and turns round its own x from `up_degrees` to `down_degrees`. `strikes_at` is where both heads meet.
- `court.ways`: where a light shuts the court while one fights. `foes_from`: where the place remembers them; `foes_stand`: where they step to.
- `course.places`: in order, where somebody who falls stands again, and which way they look. `short` and `long` tell on which branch of the fork a place lies. `course.ways`: a line to walk along (the courier's run, and how far along somebody is).
- `course.moving`: `from` and `to` are the middle of the top, `seconds` for one way. Let all begin anew with the start gate, so that every run is alike.
- `course.clock`: `main` is the board by the start (`TM_ClockBoard`); `along` are places over the way the camera sees from the road next to them, for a clock that goes with the runners.
- `course.slide.path`: from the headland down to the start.
- `camera.views`: as `View(name, place, pitch, distance, below)`; `pull_back`: here the camera's closest distance should be this.
- `falls.boxes`: whoever is under `y` inside a box has fallen; the first box that holds the place counts.
- `modules`: every FBX, what it is, where its pivot is.

`FBX/places.json` holds `solids` (boxes as in the other stages) for `PlaceModules`.

## The gaps
The width is measured on the built mesh (`measure.py`), along the middle of the way; the reach is worked out with `CharacterMotor`'s own numbers. "Plain" is a jump with all three run upgrades (8.68 m/s), taken a tenth of a second late and with the feet on the very edge at both sides. "Push" is 7 m/s without upgrades, pushed between 0.25 and 0.4 s; its margin counts from a take-off 0.3 m before the edge.

| Gap | Built, rise | Best plain jump | With the push | Margins (out of reach / comfortable) |
|---|---|---|---|---|
| The lesson | 5.45 m, +1.5 m | 4.6 m | 6.2 to 6.9 m | 0.9 / 0.45 to 1.15 m |
| Short way, twice | 5.55 m, +1.4 m | 4.7 m | 6.3 to 7.1 m | 0.8 / 0.45 to 1.25 m |
| Courier seal beside the lesson | 5.65 m, -0.4 m | 6.2 m | 7.0 to 7.9 m | none for a fully upgraded run-up, else 1 m / 1 m and more |
| Course, A and B | 6.1 m, level | 6.2 m | 7.0 to 7.9 m | quicker with a push, never needed |

One trick crosses the push-only gaps without an echo: a light cut at the top of a fully upgraded jump (it hangs in the air) reaches 6.2 m at the lesson and 6.4 m on the short way. Without upgrades it stays at 5.1 and 5.3 m. A lesson 0.25 m wider would leave a beginner's push only 0.25 m, so it stays. To shut the trick the code would have to help.

The ordinary gaps of the course are 2.4 to 3.5 m. No lip on the way is higher than 0.18 m.

## Changes
- First version. The code can be written against it; the land is being modelled.
- Land built; these places moved. Short way: the road falls to 11.2 before the fork, the piece between (`Q1`) is at 12.6 and 1.95 in radius, each push now goes up 1.4 m instead of 1 m. Both knots are turned towards the camera (lesson 18 degrees, course 32 degrees more than the way), their `solid` with them. Hammers strike at 76 degrees, at y 8.75. Start gate: 1.5 tall, drops 1.7. The three seals at y 24.55, z 58.35, yaw 0 (their face is their -z). The arch to Ashforge at (26.3, 70.8), yaw 32, with its trigger behind it. Court: the fifth foe comes from (42.4, 37.2), the spring is at (44.8, 32.8).
- `lamps.warm` are now the real lanterns (the middle of the glass), taken from `FBX/places.json`.
- New modules `TM_RootBridge`, `TM_Hurdle`, `TM_SlideLight`; new place `course.slide.light`. `TM_KnotCore` sits at (0, 1.15, 0.9) in the bent knot.
