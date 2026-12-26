# The last fight: the Lantern Keeper and his echo

After the owner's notes N200 to N206, N211 to N215 and D71. The second round is built, not yet run, played or measured. Numbers: `Assets/Echo/Config/LanternKeeper.asset`
(the class `LanternKeeperConfig` has the defaults). It replaces the Keeper's half of `enemies/old-capital.md` wherever the two differ.

**The idea:** he can't let go. Whenever they have beaten a part of him he takes more out of the crown instead, until what he has taken no longer
needs him: his own echo tears itself out, throws him aside and fights on alone.

## One rule from beginning to end
- Every blow that reaches him moves the bar. While his light burns a quarter of it counts; while it is out he is open and 1.4 times of it counts.
- **One bar**, one pull of the brush, for the whole fight, with a mark where each part ends. Eight pieces of health, two in each part, at most one for each opening.
- At the end of a part he draws from the crown: light runs to him from the lamps and the rim, the hall shakes, a little grit falls, the lamps gutter. The light running to him is the thing to look at. It hurts nobody, and he loses and wins nothing in it. Then he is larger: his reach, his body and the camera's distance go with him.
- Whoever loses begins the whole fight again, at its beginning (N215). With the testing switch `TestingCheats.KeepBossProgress` on, it goes on at the beginning of the part they had reached. The hollow double keeps the same rule.
- He turns into an echo step by step: from the second part on he is see-through and glows violet from within, a little (0.38), then more (0.7), at last altogether (1). `Echo/KeeperEcho` draws it: dark within, bright rims and veins, edges that fray and drift off.

## The four parts

| Part | Size | What he does | What answers it | What opens him |
|---|---|---|---|---|
| 1 Pole | 1 | swing, back swing, drop, prod; every stroke leaves an arc of light that cuts once more when he shuts the lantern | parry the lantern, step aside, cut the arcs loose | a parried lantern (1.8 s), three arcs cut in one round (3.6 s) |
| 2 Hooks | 1.25 | a hook for each of them, a dance of three cuts, a snatch round him, a chain that ties them together | parry together, parry the last cut, jump, run past him with the chain between them | both parried (4 s), one (1 s), last cut (1.8 s), tripped (4 s) |
| 3 Crown | 1.55 | the lighthouse, a lamp that drinks from one of them, hands that draw both in, a flail | go round on the dark side, put out the other one's lamp, strike in his hands, parry | the last flame out (3.4 to 4 s), flail parried (1.6 s) |
| 4 The great echo | 4.2 | see below | | |

From the second part on echoes stand in the ruins all round (8, 17, 30 of them): people of the city, and every fourth a warrior like the players. They glow violet, stand 1.3 to 6.4 m beyond the floor, none between the camera and the ring, and do nothing.

**Company, only in the third part:** a foe of the city in echo look. None in the first 8 s, one every 7 s at most, two at the same time, one shooter
at most, five in all (alone: one at a time, two in all). None comes while the lighthouse shines, while he holds them, while he is open or while somebody is down. They dissolve when the part ends.

## The great echo
It throws him aside, 3.6 m inside the rim, where he can get out and nobody stands. He crawls out over the edge, 14 strokes in 19 s, each slower than the one before, and lies there
face down, dead. No blade meets him, and he doesn't get up again. Should the echo fall before he is out, he lies down where he is.

It is 4.2 times a player's size. The camera has both players and the echo from its feet to its head in the picture, from 20 to 30 m away (`EchoNearest`, `EchoFarthest`), and the echo stays within 6.5 m of a spot 3 m beyond the middle.

Where he can crawl out is found by the scene's builder, against what one sees of the ruins: nothing in his way, no pillar beside him at the end, and a place from where the camera sees all of him. The echoes within 2.6 m of his way are gone before he gets there: he dies alone.

| Move | One sees | One answers | It opens |
|---|---|---|---|
| **The lantern comes down** | the pole goes up behind its head for 1.4 s, then strikes 9.5 m ahead | aside, then jump the ring that runs over the floor (below 0.45 m) | the lantern sticks in the floor for 2.6 s; five blows on it (alone three) and the echo falls onto its hands: 3.4 s |
| **A hand over the floor** | light gathers in a hand held out to one side for 1.2 s | jump as it passes (below 0.8 m) | nothing; its feet are free afterwards |
| **The long chain** | the lantern is whirled overhead for 1.55 s, then goes round low, twice, the second time faster | jump, get beyond 11.5 m, or parry | one parry holds the chain fast: 2.8 s, for the other one as well |
| **Their own echoes** | beside each of them stands an echo in their colour and raises its blade for the blow that player has used most | parry it (gold glint), or a step aside | both parried 3.8 s, one 1.6 s |
| **The shove** | after seven blows on it while it is shut (alone five) | 6.4 m away | nothing |

When it is open it lies on its hands, with its breast within reach. With only one piece left the ring, the hand and the echoes come twice.

## The end
The echo falls; after 1.6 s it bursts. Time runs at a quarter for 0.9 s, the hall shakes, the light goes out in one great ring, and the crown hangs free. Then it is quiet,
and they see him once, for 4 s, from close by and lying across the picture: he lies where he lay down, his lantern goes out, and the hall's lamps turn warm. After that the crown flies to its stand and the camera goes with it. Then the page and the choice.
No kneeling, no letting go: he is dead.

## Health and length

| | Two | Alone |
|---|---|---|
| a piece in parts 1 and 2 | 300 | 125 |
| a piece in parts 3 and 4 (1.6 times) | 480 | 200 |
| all together | 3120 | 1300 |

Meant to last 5 to 7 minutes for two very skilled players. That is an estimate from the old fight's times, not a measurement: `KeeperMeasured` (`-keeperFights`) measures it.
If it is too long, lower `PieceHealth` first, then `EchoPieces`.
