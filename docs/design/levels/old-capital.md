# Level sheet: the Old Capital

**Status:** built (`Echo.Editor.OldCapitalSceneBuilder.Build`, land from Blender), 2026-12-24, and changed after the owner's notes (D68) on 2026-12-25. That version hasn't been played yet. Numbers: `Assets/Echo/Config/OldCapital.asset`. Story from D25 and D63, rules from D48 to D53 and D62.

The last stage. The king died here and the crown broke here. All names are working names. The two last fights are in [their own sheet](../enemies/old-capital.md); this one gives them their floor.

**Its look (D72, the owner):** pale, desolate and cold, the most damaged form of the Lost Valley and the tangled zones. Never warm, never bright and cheerful. Cracks run out from where the crown broke, wider the nearer to the last hall. Pieces of the city hang where they broke off and never came down. Of twenty houses one is whole; trees are bare and the great roots torn. The cracks and pieces are only seen: the ground to walk on is the same as before. In the ring of the last fights the cracks stay thin, so that attacks can be read. One place lives: the young tree at the choice and the grass around it.

**Pictures to match:** `docs/splashart/20-old-capital.png` above all, then `21-last-watch.png`, `22-hold-on.png`, `23-let-go.png`, `03-regicide.png`.
**Land:** `Art/Blender/Claude/OldCapitalLand/` (`land.py` holds every number below, `map.py` measures them, `parts.py` roots and houses, `build.py` makes the models, `views.py` takes the pictures). `FBX/places.json` has every place, opening, checkpoint, solid and pivot.

## The point of it

Everything here holds on. Three great roots hold the crown's isle up in the air over the lake. You two make each of them let go, and each time the isle comes down a step. You walk down, the crown comes down, and you meet at the water. Then somebody asks the same of you.

## The lake shows the sky

The camera looks 29 degrees down and never sees the sky. But it looks at still water all the time. So the dark sun, the tree and the isle are seen **in the lake**, in the same picture as the players.

The lake also remembers. **Above, the town is broken. In the water it stands as it did that night,** with lights in its windows.

## How you see that you are getting on

| What changes | When | Where you see it |
|---|---|---|
| **The isle sinks:** 36 m, 24 m, 12 m, 0 m above its place | after each root | in the lake it rises towards the surface, larger each time. It stands at the upper edge of the picture, seen best from the bridge to 5, from 7 and from 8. **From the scales the east pan hides it,** and from 5 the garden hides half of it. So the camera also takes one look of its own after each root, then looks along the way to the next job |
| **Lights run to the next job** | from the start on, and from each root that has let go | along the way itself |
| **A heart beats** in a knot, a pillar or a ring | while a blow does something there | on the thing itself; out of its turn it only glimmers |
| **A root slips away** | after each job | it slides over the town into the lake; its place stays empty |
| **The strands of a knot snap** one by one | with each blow, job 1 | behind the pan, in the same picture as you |
| **The coils come off the bollard,** three, two, one | each time the runner is caught, job 2 | right beside you |
| **The fingers open,** five of them, and the pillars fall | each step, job 3 | round you, above and in the water |
| **Lamps in the water stay lit** | as you pass each scene of the night walk | behind you, the whole way back |

No line of text says that something is finished.

## The places

Unity's own coordinates (x east, y up, z north), metres. "Height" is the floor.

| # | Place | Middle (x, z) | Radius | Height | What happens |
|---|---|---|---|---|---|
| 1 | **The hollow root** | 4.3, -28 | 5.8 | 21 | You come out of the Lost Valley. No enemies |
| 2 | **The broken bridge** | -1.7, -2.2 | 7.4 | 20 | The bridge breaks off at (0, 16). **The camera takes its first look: picture 20.** Isle, dark sun, town. 4 s |
| 3 | **The terrace** | -49.1, 29.9 | 11.1 | 13 | First fight. Its other half broke off along a diagonal and lies in the lake |
| 4 | **The scales** | west pan -59.4, 55; east pan -37.4, 55 | 10 each | 13, moves 3 m up and down | **Job 1.** The first root |
| 5 | **The king's square** | -1.7, 53 | 10.6 | 12 | Second fight, the largest before the hall. A dry fountain with a rim to step over, a raised walk in the west, the overturned table of the feast. From the bridge to it you see the isle in the water, lower than before |
| 6 | **The hanging garden** | 4.3, 86.3 | 7.1 | 7 | A way round, for whoever looks. Quiet. A small lamp burns here, of the kind you know from Fenlight |
| 6b | **The bastion** | 37, 58.1 | 6.9 | 7.6 | Checkpoint |
| 7 | **The round bridge** | 52, 80 | ring, middle line 12.2, 5.8 wide | 6.5 | **Job 2.** The second root, wound round a bollard |
| 8 | **The hand** | 0, 118 | 13.1 | 0, the lake itself | **Job 3.** The third root. The well is in the middle, radius 1.7 |
| 9 | **The night walk** | -20.6, 149; then 1, 161.6; then 14.8, 168.6 | 6.6, 7, 6.4 | 0 | Quiet. Three scenes on the water |
| 10 | **The hall** | 0, 198 | **18** | 1 | Checkpoint on the steps before it. **Both last fights, and the duel** |
| 11 | **The step of the choice** | throne -12.5, 228.5; crown's stand 0, 226.5; young tree 12.5, 228.5 | 38 m wide, 13 m deep | 2.2 | The end |

From 5 there are two ways to 7: over the bastion, or down through the garden. Both are worth going. The direct way is 401 m, 57 s at 7 m/s.

The radius is that of the largest circle that fits in. **Only the pans and the hall are round;** every other room has an outline of its own, with broken edges. The floors are flat, steps in them and between them are 0.25 m at most.

## The three jobs

None of them is in an earlier stage.

### 1. The scales: weigh
Two squares of the town hang from one great root like the pans of a pair of scales.
- **The rule:** whoever stands on a pan weighs. A player 1, a Wayguard 1, a Slagtoad 2. For each point of difference the lighter pan rises 1 m and the heavier one sinks 1 m, 3 m at most. It moves slowly enough to walk on.
- **The aim:** behind each pan, 3 m up, a knot holds the root. You reach it only from a pan that has risen by 1.85, 0.85 if you play alone. Out of reach it rings and holds. Lights climb from the other pan
  over the beam and down to it, because weight over there lifts you here.
- **So for two:** the heavy ones must be on your partner's side, and they mustn't be beaten yet. One holds out among them while the other cuts the knot, six strands. Then the other way round.
- **What teaches it:** a Slagtoad stands on the east pan from the start. When a pan is too light to lift your partner, another Slagtoad comes to it.
- **At the end** the root lets go. The pans settle level, and the way to the east is free.
- Nobody falls: the pans have rims, and whoever is knocked off is put back.

### 2. The runner on the round bridge: corner it
A guard of the town ran for help that night and never got there. His echo still runs his round, with the root's loose end wound round his wrist.
- **The rule:** it flees from whoever is nearest, and it is a little faster than you (7.5 m/s, 9 while the bell rings). It can't leave the ring, the root holds it. When
  somebody bars its way it stops short, looks at them and turns round.
- **The aim:** come at it from both sides at once. Then it turns at bay and strikes two to four times in a row. Every blow on it counts: three (alone) or five (for two) take one coil off the bollard; a parry or a charged heavy counts as two. The whole root jerks. It leaps over you and runs on. Three times.
- **It changes:** from the second time on it leaps over whoever only stands and waits. The third time it leaps once right over the bollard.
- **If nobody has caught it after 14 s,** two of light do it first: they close in from both sides, and it stands at bay between them.
- **What it tells:** when you have him the third time he sinks down and fades.
- He wears your own cloak, in violet.

### 3. The hand: open it, from both sides of the water
The third root ends in a hand. Its five fingers clutch five pillars. Above, only stumps are left. In the water the pillars stand.
- **The well** is a ring of gold in the middle. Who steps into it changes places with their reflection. They are in the water now, upside down, feet to feet with the one above. It takes one at a time: when the second steps in, the first comes out. **Going through it** keeps you below; **standing in it** for 1.1 s brings you up. Anywhere else a jumping heavy down onto the water breaks through it. A column of light stands over the
  well, the pillar or the ring whose turn it is. Whoever is below is seen above as an outline of light, and with nothing left to do there it leaps to
  show how one gets out.
- **In the water** gates of gold stand between the pillars. They are the only thing there that stops you.
- **One step:** the one in the water strikes the pillar until it falls (4 blows). So it has never stood above, the finger holds nothing and curls up. Under it a gold ring lies bare. The one above strikes the ring (3 blows), and the next gate in the water opens. Five times, once round.
- You can change places whenever you like. You will want to, because of the enemies.
- **Every broken ring but the last calls its own group** from the bays between the fingers, growing, with a reserve from the third on. The next pillar stays dark until at most one of them is left (alone: none).
- **At the end** the hand lies open. It slides into the lake, the isle comes down onto the water, and the way north is free.

## Enemies

Five broken bridges run from the five kingdoms to the crown. Its guests still come over them, as echoes. **No new creature.** At most four at a time for two players, and they arrive when you do. Each fight is another mix: somebody who holds, somebody who comes from the air
or from far, somebody who punishes standing still.

| Place | Enemies for two | Why these |
|---|---|---|
| 3 The terrace | 1 Wayguard, 1 Slagtoad, 1 Hookhand, 1 Snuffwing, 1 Ramkin | you meet the light and the heavy ones before their weight matters |
| 4 The scales | 1 Slagtoad, 1 Wayguard, 1 Ramkin, 1 Spitter; a Slagtoad comes back when a pan is too light | the Slagtoad throws at both pans, so nobody is safe on the high one |
| 5 The king's square | 1 Raker, 1 Tollbell, 1 Wayguard, 1 Cinderfin, 1 Snuffwing | five kingdoms at one table |
| 6 The garden | none | |
| 7 The round bridge | 1 Raker and 1 Ramkin, later 1 Tollbell and 1 Snuffwing | the Raker pulls you out of the chase. While the bell rings, the runner is faster |
| 8 The hand | three pairs, one after the other: a Wakeblade each time, with a Snuffwing, a Hookhand, a Rimebell | whoever is above has them alone while the other is in the water |
| 9 to 11 | none but the two last ones | |

Their numbers stay as they are in their configs. The rooms are what is new.

## The night walk

About 90 s, no enemies, no hurry. You walk over the lake between columns that stand only in the water. **You walk the night backwards,** from its end to its beginning. Each scene plays forward, round you, in violet.

**Your reflection isn't yours.** Feet to feet with each of you walks somebody taller, in a dark cloak, with a small lamp in the hand. You never see a face. (Decided: it gives nothing away.) You see the night from that side.

1. **Under the pear tree** (-20.6, 149). The fight with which the game began, from the other side: your guard comes running at *you*, fights, and falls. It is the same recording, turned round.
2. **The street** (1, 161.6). Somebody runs towards you and right through you, only a shadow, too fast to see who. In the water the windows light up behind it, one after the other, and people point the way it went.
3. **The watch post** (14.8, 168.6). A guard sleeps on his feet. A hand sets a lamp down beside him, gently, and takes his sword. Something pale stands behind it, turned away.
4. The beginning of the night is **in the hall**. There the king reaches for his crown, and this is the entrance of the double.

This shows how it was done, not by whom. The lamp is a clue, and so is the one in the garden. The answer comes with the Lantern Keeper's entrance.

## The hall

One round, flat, empty floor, radius 18, on the isle. A low wall in pieces runs round it, 0.95 m outside the floor; in the north stand four broken pillars, also outside. Nothing on it, nothing in front of the camera.

- **The double** is fought here (it needs 12 m). This is where the king died. The two gold rings at 5 and 12 m are inlays, not marks for an attack.
- **The Lantern Keeper** is fought here (17 to 19 m). The low wall is the rim to run along. His small lamps burn where the hall's own flames did, on the wall and the pillars. The hook for the last one is on the pillar at the back on the right.
- **Between the two fights he comes** (D76): from afar the dark hooded one, no face. As he draws near, light breaks out of him and he is the lantern man. Then the story page (`LastWatch`): why he did it. After it he takes the crown and fights. The double stays beaten, so nobody has to beat it twice. Whoever goes down comes back on the steps in front of the hall and walks in when they are ready. While somebody fights, golden bars stand across the way back; those across the way up sink when the Keeper lets go.

## The choice

The Lantern Keeper ends his fight near **(0, 212)**, at the foot of the steps, so that he, the crown, the throne and the tree are in one picture. The floor there is empty. He lets go of the crown, and it lies in front of him. Then his light goes home into the lamps of the hall, which burn warm again, and only his hat stays. **The owner hasn't confirmed this end yet.** The crown rises
and settles on its stand, and only then can you choose.

North of the hall, one flat rise up, all in one picture:
- **on the left the throne:** hold on. Gold light, everything whole, everything still (picture 22);
- **in the middle the stand** of the crown, under a broken ring of gold;
- **on the right a young tree** in open earth: let go. Wind, grass, morning (picture 23).

Each of you walks to one side and stays there 2 s; a ring of light runs round you, as when you get your partner up. Until then you can change your mind. As long as you stand there, that side's light and air grow stronger.
- **The same side:** that is the ending.
- **Different sides:** the crown rises whole and hangs over the hall, and you two fight for it below. Both begin with full health, one flask and full echo. A parry doesn't hurt, it leaves the other one open for 0.75 s. The first to go down has lost, bursts as an echo and is gone; the winner's side is the ending, and only the winner is in it (`WhoIsLeft`).
- **Alone** you simply choose.

## Alone

- **The scales:** the enemies on the other pan lift you by themselves. The difference has to be 1 instead of 2.
- **The runner:** it stops for breath every 7 s, for 1.7 s. Come close then, and it stands at bay.
- **The hand:** the gates in the water stand open. You go down, topple the pillars and come up again when you like.
- **The fights:** see their sheet. It may be very hard (D53).

## Length

Not measured, only added up: walking 1 min, three jobs about 2 to 2.5 min each, two fights 1.5 min, the night 1.5 min. **About 11 min to the hall.** The double 2 min, the Lantern Keeper 3 to 5, entrances and choice 1 to 2. **About 18 to 20 in all.** That is a little over the 12 to 18 that were asked for. Decided: the king's square stays the large fight, and the others get smaller (terrace, scales, round bridge). The lead session measures it in Unity.

**Checkpoints:** the middle of the bridge to the scales, the bastion, and the steps to the hall.
**Things to find:** five king's knights ([the list](../things-to-find.md)).

## What the lead session needed for this

- **The lake as a mirror.** The reflecting camera that the salt pans and Fenlight have (`MirrorView`). It sees everything, with two exceptions: **`OC_Night*` only it sees** (the whole town, its lit windows, the columns of the night walk, the hand's pillars and gates, upright in their true place, nothing below 0), **`OC_City*` it never sees** (the broken town, footings in the lake, stumps).
- **The lake's surface:** `OC_Water` is one flat sheet at 0, left out where land stands. `OC_WaterIsle` is the part under the isle and disappears when the isle is down. `OC_Glass` is what one walks on, `OC_Kerb` the stones at its edge.
- **What glows** has uv.x = 1, and uv.y runs along it in metres, so the crown's power can flow through the gold. `OC_GoldA`, `B`, `C` lead to the three jobs and go dark when their root lets go.
- **The isle, the roots:** all pieces whose names begin with `OC_Isle`, `OC_Keel`, `OC_Crown` and the lamps of the hall go to 36, 24, 12, 0 (`hangs` in `places.json`). The keel disappears when it is down. The roots that hold it (`OC_HawserA_0`, `B_0/1`, `C_0/1/2`) are drawn once for each height; the slide in between is the game's.
- **Pieces** have an origin of their own; `pieces` in `places.json` says where they stand, some of them several times.
- **Houses have no backs:** the camera always looks north, so walls that face due north are left out.
- **The hand is cheaper than it looks.** The player in the water stays on the same flat floor and only changes the collision layer. Only the picture is turned over. Blows reach only things on the same layer; the Wakeblade's reach both.
- **The pans' floor** can be the mesh of `OC_Pan` itself or the simpler `OC_PanFloor` (never shown, convex, 6.2 m deep, moves with the pan). Their rim is `OC_Rail`, which doesn't move: round the pans it reaches from 8.6 to 20.2 m, enough for every height. **The pans should stay level until both of you stand on them,** each on their own; then the two quays shut. Otherwise the first one's weight locks the second one out.
- **The pans** are moving floors for players and enemies. That is the largest risk in job 1: try it with cubes first.
- **The runner** needs only: run, strike, hit, leap. It uses the players' clips and their look, in violet.
- **The recording of the opening fight** must be replayable turned by 180 degrees under one parent.
- **Walk only on:** land, bridges, pans, `on_glass` and the isle. The rest of the lake has a wall that nobody sees (`OC_Rail`). It is one line round all floors together, with the pans level and the isle down, so no joint is closed by it. `closed` in `places.json` has the three boxes that keep a way shut, one for each root; `pans_closed` has the two between quay and pan, for as long as the pans aren't level.

## What comes from Codex's studies

**Taken:** the opening duel seen from the other side by turning one parent; a last quiet rise before the end; the broken town below.
**Left out:** the 978 m of approach (a straight line, D50), the repairs of the waterworks (too close to Fenlight's sluice), the archive with the shields, the elite guard (a new enemy), the hall with columns (they would stand before the camera). No model of theirs is used.

## Open

- Whether the pans (radius 10 now) still feel narrow with two and three enemies on them.
- What the lost person was to you and to him. The scenes work without saying it.

## Order of work

1. Walking the land in Unity with two, with the mirror and the isle coming down by a button.
2. The hall and the two fights. They are the risk, and they need nothing from the rest.
3. The hand, then the scales, then the runner.
4. The enemies in their rooms.
5. The night walk, the choice, the endings.
