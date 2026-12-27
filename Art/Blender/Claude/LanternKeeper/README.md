# The Lantern Keeper and the hollow double

Models and clips for the Old Capital's last two fights. The fights: `docs/design/enemies/old-capital.md`. Nothing of this is in Unity yet.
Pictures: `Sheet.jpg` (close, beside the paintings) and `Sheet_Game.jpg` (pixel for pixel as the campaign camera sees them at 1080 lines, on a
floor as pale as the hall's).

## Build
```
blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=looks,<clips>] [frames=6] [yaw=35] [check]]
blender -b --python-exit-code 1 -P Double/build.py [-- preview <folder>]
blender -b --python-exit-code 1 -P dying.py
blender -b --python-exit-code 1 -P echo.py
```
Blender 4.2. `check` prints the lowest point of every clip, how far standing feet slip, his size, and opens the exported files again.

| File | |
|---|---|
| `LanternKeeper.fbx` | model, 15 meshes, 64 bones |
| `LanternKeeper_Animations.fbx` | the same rig with 60 clips, 30 frames a second |
| `LanternKeeper_Dying.fbx` | the same rig with the four clips of his end (`dying.py`); pictures in `Sheet_Dying.jpg` |
| `LanternKeeper_Echo.fbx` | the same rig with the clips of the king's and the great echo's new moves and of the false end (`echo.py`) |
| `LanternKeeper.materials.json` | what kind each material is (toon or glow), colour, strength |
| `contact.json` | clips, hits in frames (`clips`) and seconds (`times`), looks, materials, the lantern's path |
| `Double/EchoDouble.fbx`, `.materials.json` | the double's breast, cracks and shards |

**He looks to -Z in the FBX** (Y up, metres), like the Hounds: turn the model 180 degrees under its root. The double's part looks the same way as the
guard's own file and goes on the guard's bones, so it needs no turn of its own.

## Size
All meshes together 44,785 triangles; switched on at one time 30,500 to 31,900.

| | |
|---|---|
| Height, to the top of his hair | 1.98 m standing; 2.33 m with the crown; 2.35 m with pole and hat; 3.02 m in the third part, crown and lantern over him |
| Width | shoulders and cloak 0.95 m; with the pole held out 1.7 m |
| Weak spot | bone `heart`, 0.45 m round it, 1.4 m up |
| Reach from the spot between his feet | pole 2.2, lantern 3.3, `Drop` 2.9, `Prod` 1.8, hooks 1.1 to 1.2 (+ the step), thrown hooks 6, chain on the floor 2.3, `Flail` 1.9 (+ his advance), hands in `Grasp` 2.6 |

## Looks: which meshes are on
| Look | Meshes |
|---|---|
| kind | `LK_Body`, `LK_KindFace`, `LK_KindCloak`, `LK_KindHat`, `LK_KindLight`, `LK_Pole`, `LK_Lantern` |
| pole | `LK_Body`, `LK_FightFace`, `LK_FightCloak`, `LK_FightLight`, `LK_Pole`, `LK_Lantern`, `LK_Crown`, `LK_CrownLight` |
| hooks | `LK_Body`, `LK_FightFace`, `LK_FightCloak`, `LK_FightLight`, `LK_Hooks`, `LK_Lantern`, `LK_Crown`, `LK_CrownLight` |
| crown | `LK_Body`, `LK_FightFace`, `LK_FightCloak`, `LK_FightLight`, `LK_Lantern`, `LK_Crown`, `LK_CrownLight`, `LK_FightShreds` |

`LK_SmallLamp` only in `HangLamp` and `LightLamp`. Changes: `Entrance` frame 108 (kind to pole), `Part` 30 (pole to hooks), `Rise` 13 (hooks off) and 60 (shreds on).
A piece of the crown that is struck out: scale its bone `crown_1` to `crown_6` to nothing and let a loose one fall.

## Materials
| Material | What | For `WHERE_TO_HIT.md` |
|---|---|---|
| `LK_heart` | lamp on his breast and the bright cracks round it | weak: embers while shut, brightest while open |
| `LK_breast` | shirt and the burnt skin round the cracks | weak |
| `LK_flaps` | the two flaps that close over the breast | plate: dull while shut |
| `LK_cloak`, `LK_painted` | cloak; body, hair, pole, hooks | |
| `LK_lantern`, `LK_lamp`, `LK_ghost` | lantern frame, violet glass, violet flame | the lighthouse: strike here from the dark side |
| `LK_lamp_warm`, `LK_flame`, `LK_heart_warm` | the same, warm | |
| `LK_crown`, `LK_crown_light` | pieces, and the light between them | points up: nothing goes through from above |
| `LK_small`, `LK_small_light`, `LK_shred`, `LK_echo` | small lamp; shreds; other echo light | |
| `DB_heart`, `DB_hollow`, `DB_cracks`, `DB_echo` | the double: light in its breast; torn edge; cracks in mask and hood; shards | `DB_heart` weak |

The flaps hide the heart while he is shut: that is the model's own sign, the glow comes on top.

## Clips
Seconds. "Passes ahead" is when the part goes through the line straight ahead of him; frames are in `contact.json` and count from 0.
All clips stay on the spot; the game moves him with the speeds given.

**The kind one**

| Clip | Seconds | Loop | Wind-up ends | Passes ahead | Counts from-to | Can act again | What strikes (reach) | Moves |
|---|---|---|---|---|---|---|---|---|
| `Idle` | 3.20 | yes |  |  |  |  |  |  |
| `Walk` | 1.13 | yes |  |  |  |  |  | 1.05 m/s |
| `TurnR` | 0.80 | yes |  |  |  |  |  | +110 deg/s |
| `TurnL` | 0.80 | yes |  |  |  |  |  | -110 deg/s |
| `Greet` | 3.07 |  |  |  |  |  |  |  |
| `HangLamp` | 4.00 |  |  |  |  |  |  |  |

**First part: the pole**

| Clip | Seconds | Loop | Wind-up ends | Passes ahead | Counts from-to | Can act again | What strikes (reach) | Moves |
|---|---|---|---|---|---|---|---|---|
| `FightIdle` | 2.67 | yes |  |  |  |  |  |  |
| `FightWalk` | 1.00 | yes |  |  |  |  |  | 1.6 m/s |
| `FightBack` | 0.93 | yes |  |  |  |  |  | -1.3 m/s |
| `FightSideR` | 0.67 | yes |  |  |  |  |  | 1.2 m/s to his right |
| `FightSideL` | 0.67 | yes |  |  |  |  |  | 1.2 m/s to his left |
| `FightTurnR` | 0.73 | yes |  |  |  |  |  | +130 deg/s |
| `FightTurnL` | 0.73 | yes |  |  |  |  |  | -130 deg/s |
| `Swing` | 1.80 |  | 0.63; 0.73 | 0.84; 0.85 | 0.73-0.87; 0.80-0.93 | 1.60 | pole (2.23 m); lantern (3.3 m) |  |
| `SwingBack` | 1.60 |  | 0.47; 0.47 | 0.63; 0.65 | 0.53-0.67; 0.60-0.77 | 1.43 | pole (2.27 m); lantern (3.32 m) |  |
| `Drop` | 1.90 |  | 0.87 | 1.03 | 1.00-1.10 | 1.73 | pole and lantern (2.9 m) |  |
| `Prod` | 1.07 |  | 0.40 | 0.53 | 0.43-0.53 | 0.93 | foot of the pole (1.82 m) |  |
| `Shut` | 2.07 |  | 1.17 | 1.20 | 1.20-1.20 | 1.87 | the arcs in the air, one every 6 frames from here on |  |
| `Ward` | 0.80 |  |  |  |  |  |  |  |
| `Hit` | 0.50 |  |  |  |  |  |  |  |
| `Reel` | 0.67 |  |  |  |  |  |  |  |
| `Open` | 1.47 | yes |  |  |  |  |  |  |
| `Rally` | 0.80 |  |  |  |  |  |  |  |

**Second part: the hooks**

| Clip | Seconds | Loop | Wind-up ends | Passes ahead | Counts from-to | Can act again | What strikes (reach) | Moves |
|---|---|---|---|---|---|---|---|---|
| `Part` | 2.40 |  |  |  |  |  |  |  |
| `HooksIdle` | 1.60 | yes |  |  |  |  |  |  |
| `Run` | 0.60 | yes |  |  |  |  |  | 6.5 m/s |
| `HooksWalk` | 0.80 | yes |  |  |  |  |  | 2.4 m/s |
| `HooksTurnR` | 0.53 | yes |  |  |  |  |  | +200 deg/s |
| `HooksTurnL` | 0.53 | yes |  |  |  |  |  | -200 deg/s |
| `Both` | 1.87 |  | 0.90 | 1.00 | 0.93-1.07 | 1.73 | both hooks (6.0 m) |  |
| `Strung` | 1.33 | yes |  |  |  |  |  |  |
| `Dance` | 2.53 |  | 0.43; 0.80; 1.57 | 0.53; 0.90; 1.67 | 0.47-0.60; 0.83-0.97; 1.60-1.73 | 2.33 | right hook (1.12 m); left hook (1.12 m); both hooks (1.2 m) |  |
| `Snatch` | 1.43 |  | 0.57 | 0.67 | 0.60-0.73 | 1.30 | the chain in loops on the floor (2.3 m) |  |
| `Bind` | 2.00 |  | 1.37 | 1.43 | 1.40-1.50 | 1.83 | the chain lands and ties you (19.0 m) |  |
| `Hop` | 1.13 |  |  |  |  |  |  |  |
| `Trip` | 0.87 |  |  |  |  |  |  |  |
| `TripOpen` | 1.47 | yes |  |  |  |  |  |  |
| `TripEnd` | 0.87 |  |  |  |  |  |  |  |
| `HooksHit` | 0.50 |  |  |  |  |  |  |  |
| `HooksReel` | 0.67 |  |  |  |  |  |  |  |
| `HooksOpen` | 1.47 | yes |  |  |  |  |  |  |
| `HooksRally` | 0.80 |  |  |  |  |  |  |  |

**Third part: the crown**

| Clip | Seconds | Loop | Wind-up ends | Passes ahead | Counts from-to | Can act again | What strikes (reach) | Moves |
|---|---|---|---|---|---|---|---|---|
| `Rise` | 3.07 |  |  |  |  |  |  |  |
| `CrownIdle` | 3.00 | yes |  |  |  |  |  |  |
| `CrownMove` | 2.00 | yes |  |  |  |  |  | 3.0 m/s |
| `BeamStart` | 1.20 |  |  |  |  |  |  |  |
| `Beam` | 2.00 | yes | | | all of it | | the two beams, turned by the game (19 m) | |
| `BeamEnd` | 0.80 |  |  |  |  |  |  |  |
| `LightLamp` | 1.70 |  | 1.10 | 1.20 | 1.13-1.20 | 1.57 | the lamp goes up from his left hand (12.0 m) |  |
| `Grasp` | 4.10 |  | -; 0.90 | -; 3.17 | 0.90-3.10; 3.10-3.20 | 3.90 | the pull (12.0 m); his hands close (2.6 m) |  |
| `Flail` | 2.87 |  | 0.40; 0.87; 1.27; 1.67 | 0.62; 1.01; 1.42; 1.81 | 0.53-0.67; 0.93-1.07; 1.33-1.47; 1.73-1.87 | 2.60 | lantern, stroke 1 (1.85 m); lantern, stroke 2 (1.88 m); lantern, stroke 3 (1.85 m); lantern, stroke 4 (1.88 m) |  |
| `CrownHit` | 0.50 |  |  |  |  |  |  |  |
| `CrownReel` | 0.80 |  |  |  |  |  |  |  |
| `CrownOpen` | 1.47 | yes |  |  |  |  |  |  |
| `CrownRally` | 1.07 |  |  |  |  |  |  |  |

**The end**

| Clip | Seconds | Loop | Wind-up ends | Passes ahead | Counts from-to | Can act again | What strikes (reach) | Moves |
|---|---|---|---|---|---|---|---|---|
| `Kneel` | 2.00 |  |  |  |  |  |  |  |
| `KneelHold` | 2.67 | yes |  |  |  |  |  |  |
| `LetGo` | 4.20 |  |  |  |  |  |  |  |
| `LetGoHold` | 3.00 | yes |  |  |  |  |  |  |

The game no longer uses these four: he doesn't kneel any more (N214).

**His end** (`LanternKeeper_Dying.fbx`, all on the spot)

| Clip | Seconds | Loop | |
|---|---|---|---|
| `ToCrawl` | 1.47 |  | from `TripOpen` down onto his forearms, almost on his belly |
| `Crawl` | 2.00 | yes | two strokes of 0.42 m, one with each arm; the game slows it down |
| `LieDown` | 3.73 |  | the arms give way, he sinks onto his face |
| `Dead` | 1.00 | yes | he lies there; nothing moves |

The game uses only `Dead` of these now: he limps instead of crawling (`Limp`, below).

**The king, the great echo and the false end** (`LanternKeeper_Echo.fbx`, all on the spot and as large as he is; the game carries the height)

| Clip | Frames | |
|---|---|---|
| `Sweep`, `SweepL` | 92 | the palm lies on the floor from 24, creeps back until 36, crosses from 36 to 67, from his right to his left (`SweepL` the other way) |
| `Stomp` | 58 | the foot is down at 27 |
| `Leap` | 78 | crouches to 16, leaves the floor at 20, in the air 28 to 38, lands 44, stays down until 56 |
| `Pounce` | 74 | the king's leap: up at 17, the lantern lands at 33 |
| `Kick` | 52 | at 18 |
| `FallDown` | 120 | on his knees at 42, on his face at 86, then still |
| `Pulled` | 72 | from there torn up from 16 to 56, arms open at 66 |
| `KneeDown`, `Knee`, `KneeUp` | 26, 46 (loop), 26 | a blow puts him on one knee, on the floor at 11; a hand on the other knee, he heaves for breath; up again. The lantern stands beside him |
| `HooksKneeDown`, `HooksKnee`, `HooksKneeUp` | 26, 46 (loop), 26 | the same with the hooks in his hands and the lantern on his belt; also the man after he was flung aside |
| `Weary`, `WearyStand` | 44 (loop), 56 (loop) | bent and out of breath but on his feet; drawn for 1.2 m/s. The lantern hangs in the crown: king and echo only |
| `SpinPole`, `SpinHooks`, `SpinCrown` | 72 each | all the way round: wound up far to his right from 18 to 24, the weapon points ahead from 28 to 48 and the game turns him, 72 done. The hooks fly on chains the game draws |
| `ToLimp`, `Limp`, `GoDown` | 44, 60 (loop), 112 | the man: up off the knee, two dragging steps of 0.42 m, down again by the knee into `Dead` |

He is never on his hands and knees any more while they fight (N285).

**How he comes in**

| Clip | Seconds | Loop | Wind-up ends | Passes ahead | Counts from-to | Can act again | What strikes (reach) | Moves |
|---|---|---|---|---|---|---|---|---|
| `Entrance` | 5.00 |  |  |  |  |  |  |  |

### To know
- `Greet`: The left hand goes to the little lamp on his breast, he bows, then it opens towards you.
- `HangLamp`: LK_SmallLamp is on from frame 8: it comes out from under his cloak. From frame 54 it hangs still at 2.10 m; leave a lamp of the stage there and switch it off.
- `SwingBack`: Begins where Swing is at frame 33: go over there, without waiting for the end of Swing.
- `Ward`: The answer to a blow from above (D48): the points of the crown go up at frame 2 and are highest from 6 to 9.
- `Reel`: Everything goes through from frame 4 on. Then Open for as long as he is open, and Rally.
- `Part`: At frame 30 the pole snaps: LK_Pole off, LK_Hooks on. The lantern drops to his belt by 44.
- `Both`: The hooks leave his hands at frame 28. In the clip they stay in his fists: from 28 to 44 the game itself moves the bones hook_r and hook_l, after the animation, out to the two of you and back.
- `Strung`: After Both, when both of you parried: he hangs between the two tight chains. Blend in over 5 frames; HooksRally ends it.
- `Trip`: Everything goes through from frame 11 on. Then TripOpen for as long as he is open, and TripEnd. The game no longer uses these three: he goes down on one knee (`HooksKneeDown`).
- `Rise`: He lets the hooks fall at frame 13 (LK_Hooks off; let two loose ones drop). He takes the lantern from his belt and hangs it into the crown. At frame 60 LK_FightShreds comes on.
- `LightLamp`: The bow is the one from Greet.
- `Kneel`: Goes on from CrownOpen, after the last piece.
- `LetGo`: The crown leaves his hands at frame 40 and lies on the floor at 84, .64 m in front of him. The light on his breast turns warm there: LK_KindLight on, LK_FightLight off. He stays like the last frame.
- `LetGoHold`: After LetGo, for as long as you like: on his knees, breathing, the crown in front of him. LK_KindLight stays on.
- `Entrance`: Hat off at 23, it lies on the floor from 64 (leave one of the stage there at the change). LK_Crown is on from 70: it comes out from under his cloak. The change is at 108, in a flash: everything LK_Kind off, everything of the look 'pole' on.
- `HooksReel` and `CrownReel` work like `Reel`, each with its own `Open` and `Rally`.
- `CrownMove` serves every direction: he floats, so he needs no steps, and turning is only turning.
- The arcs of the first part follow `lantern_path` (`Swing`, `SwingBack`, `Drop`).
- The hooks run forward and turn; there are no side steps for them. `Dance` and `Flail` need the game to move him forward with each cut.

## The double
Our guard (`Art/Blender/Claude/EchoGuard/`) with its own clips, plus this skinned mesh of 654 triangles on the guard's 65 bones: a torn hollow breast full of violet
light, cracks in mask and hood, shards round it. The see-through ghosts of its last blade positions are a game effect. **The guard's cream cloth is lost on the pale
floor:** multiply the guard's material by about `#a596b8` for the double, as in the last three pictures of `Sheet_Game.jpg`.

## Where the fight sheet is no longer right
- He has short grey hair and a beard, no braid. The coat, collar, sash and lantern follow `docs/gameplay/menus/21-keeper.png`.
- When he is open the crown has slid back behind his head with its pieces apart; it doesn't hang round his shoulders.
- The lantern reaches 3.3 m, not 3.1; `Drop` 2.9, not 2.8. The lantern passes only about 0.01 s after the pole, but keeps hitting 0.07 s longer.
- In the third part the lantern hangs in the crown over his head and comes down only for `Flail`.
- The double: say that it is our own guard with a torn, hollow breast, a cracked mask and ghosts of its blade.

## Weak points
- His inner collar is narrower than in the painting, and the hair is a few broad locks, not fine strands.
- `HooksWalk`: standing feet slip by up to 0.1 m/s. Boot tips and a shin go up to 0.017 m into the floor on his knees and when he falls, the lantern 0.025 m in `Drop`.
- In a few poses a hand doesn't quite reach its grip (most in `Trip`, `Entrance`, `Snatch`). It didn't show in the preview pictures.
- From the game's camera the open heart is small, about 0.25 m of bright light. The opened flaps, the arms and the crown carry the sign; the glow should be strong.
- `LetGo` and `LetGoHold`: the opened flap on his left stands out stiffly like a board when seen from the side.
- `Swing`: pole and lantern count almost at the same time (0.73-0.87 and 0.80-0.93). The sheet wants the lantern clearly later; if the two
  can't be told apart in play, let only the lantern be parried.
- The double's breast is hidden by its own arm or sword in several of the guard's strokes.
