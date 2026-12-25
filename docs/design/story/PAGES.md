# The story pages

One wordless page before every stage (three before Awakening). Each answers: where are we, what is wrong here, what do we want here.

Made by `Art/Blender/Claude/StoryPages/pages.py` out of the paintings in `docs/splashart` (two digits, such as `03`), `docs/gameplay/menus`
(`m28` is `28-shard.png`) and `docs/gameplay/greenwood/story/06-evacuation.png`. No picture was painted new: figures are cut out, the hole
behind them is filled, light and small flying things are added. `awakening.py` and `kingdoms.py` hold one function per panel, in the order of the page.

**Signs that come back:** gold light is what we want. Violet is the past, and what tangles the land. Amber and teal are the two of you. Pear and
kite are the lost person. The lamp burns wherever somebody was before you. The mask is yours, and also the face of the one who did it.

**The crown that counts** (a small dark panel): six pieces, the ones you have in gold, the next one falling into place. It is a proposal: which
beast gives which piece is not decided anywhere. To take it out, delete the panel called `ring` in `kingdoms.py`; nothing else depends on it.

## Awakening

| Panel | Picture | What the player should understand |
|---|---|---|
| **1** dead | 36 | Once this valley was dry and dead. One small pear tree. |
| planted | 36 | People put light into the ground, and it takes root. |
| crowned | 02 | Someone is crowned, and the roots answer the crown. |
| kingdom | 37 | A king above a rich, happy land (the page's moment). |
| given | 38, 37 | The same hill, the same king, dark now: his land comes apart in violet. |
| lost | 04 | Two people with pears and a kite fade away. Somebody is missing. |
| **2** fallen | 03 | The king falls, his crown breaks. |
| over_him | 03, m20 | Someone with a hood and a mask stands before the moon. |
| mask | m20 | Remember this mask. |
| scattered | 38 | Six golden lights fly from the castle into six parts of the land. |
| **3** duel | 21 | There was one last fight. |
| broken | 21 | The sword broke. Pears in the grass. |
| asleep | m03 | You sleep, and somebody has put a lamp beside you. It is your mask. |
| two | 01 | You wake, and there are two of you. The broken crown lies in the water. |

## WarFront

| Panel | Picture | What the player should understand |
|---|---|---|
| first | m28 | You hold a golden piece. |
| ring | 01 | It is one of six. |
| war | 09 | On the way a battle that is long over is still being fought. |
| she_sees | 10, m20 | The captain of the coast looks at you and sees the one with the mask. |
| hook | m14 | So she bars the way. Her town, the bell and the sea lie behind her. |

## SaltPans

| Panel | Picture | What the player should understand |
|---|---|---|
| points | 10 | The captain shows you her town, whole and bright. |
| drowned | 11 | The same town with the past over it: empty, pale, under water. |
| ray | m09 | A giant ray sweeps over the flats, violet light in its body. |
| ring | 01 | It has the second piece. |

## Greenwood

| Panel | Picture | What the player should understand |
|---|---|---|
| village | 12 | A cheerful forest people and their lord. |
| fled | 06-evacuation | They left over the great trunk; only their shapes still walk there. One stayed. |
| antlers | 13 | Their houses and bells hang in the antlers of something huge. |
| stag | m17 | The stag, screaming, violet light in its ribs. |
| ring | 01 | The third piece. |

## Highmarch

| Panel | Picture | What the player should understand |
|---|---|---|
| climb | m22 | Up through the snow. The bridge to the keep is broken. |
| shut | 14 | Its lady lets nobody in: shield, lance, a look past you. |
| cave | m22 | But there is a cave in the ice. |
| beyond | m22 | Behind the keep something golden comes down. |

## BuriedPass

| Panel | Picture | What the player should understand |
|---|---|---|
| bridge | 15 | A lonely way through a broken, frozen land. |
| swept | m15 | Wagons are swept away, and the snow runs uphill. |
| piece | 15 | A piece of the crown hangs between two great horns. |
| ram | m15 | They belong to the ram. |
| ring | 01 | The fourth piece. |

## Ashforge

| Panel | Picture | What the player should understand |
|---|---|---|
| city | 16 | A proud city of smiths, its lord with drawn sword. |
| empty | m23 | You come by ropeway: the wheels turn, and nobody is there. |
| furnace | 17 | The great furnace hangs upside down and pours into nothing. |
| pangolin | m16 | Something armoured lives in the heat. |
| ring | 01 | The fifth piece. |

## Fenlight

| Panel | Picture | What the player should understand |
|---|---|---|
| boat | m25 | Quiet at last: a lantern town on the water. |
| keeper | 18, m21 | Its lord is no enemy. He holds up a light for you. |
| for_the_lost | m25, 04 | A lamp on the water for everyone who is gone. |
| heron | m18 | Something comes and picks the lights out. |
| ring | 01 | The last piece. |

## LostValley

| Panel | Picture | What the player should understand |
|---|---|---|
| there | m26 | The valley from the first page, in pieces in the sky. A kite. |
| bread | 32 | People without faces hand out bread, again and again, to nobody. |
| waits | 04 | One of the two from the first page still stands there, alone. |
| hounds | m19 | Two hounds, one of light and one of shadow, with pears on their collars, guard it. |

## OldCapital

| Panel | Picture | What the player should understand |
|---|---|---|
| six | m28, 01 | The crown is whole again. |
| capital | m27 | One last road, up to where it all began. |
| before_you | m12, m03 | An empty throne, and on its steps the lamp: somebody was here before you. |
| yourself | m20 | And at the end waits your own mask. |

## EndHoldOn

The ending on the throne's side. `StageTravel` shows it after the choice, then the comparison and the title.

| Panel | Picture | What the player should understand |
|---|---|---|
| threads | 22 | The capital stands whole again, held up by golden threads. |
| still | 22 | You sit on the throne now, without your mask, the light on your head. |
| forever | 22 | Everything is there, and nothing moves any more. It stays like this. |

## EndLetGo

The ending on the tree's side.

| Panel | Picture | What the player should understand |
|---|---|---|
| laid_down | 23 | Mask, sword and sash lie in the grass, laid down. |
| tree | 23 | The young tree blossoms. |
| grown_over | 23 | Grass grows through the crown. |
| morning | 23 | The throne is empty and overgrown, the sky is open: morning. |

## Left open on purpose

Who wore the mask that night, who the lost person was, and who carries the lamp. The Keeper's face with the piece (`m21`) appears nowhere; only the lamp in
its hand was taken from that picture, for the lord of Fenlight.

## Pictures we'd like

Each would replace a panel that is made do with now. All of them: the paintings' style as in `docs/splashart/03-regicide.png` (clean dark ink lines, flat
cel shading with soft light over it, rich detail in the distance), 16:9, no writing, no signs that look like letters, the important things away from the
outer tenth. It helps most if a figure stands clear against what is behind it, so that it can be cut out and moved.

1. **The one before the moon** (Awakening, page 2, for `over_him`). Night in the marble throne hall of `03`. Seen from the floor, where the king lies, up at
   a slim hooded figure on the steps, exactly in front of a huge pale moon. It is nearly a silhouette: torn cloak, the sword with the winged guard pointing
   down, thin violet light along the edge. Only the plain white mask with its two dark eyes catches light. No blood, nothing that tells who it is.
2. **Six pieces fly** (Awakening, page 2, for `scattered`). The bright castle of `37` at night from far away, high on the right. From its highest tower six golden
   pieces of a crown fly off in wide arcs, each with a trail of light, toward six lands along the horizon: a white coast, a dark forest, snowy peaks, a red
   smoking slope, a lagoon with lanterns, a valley of blossom trees. Deep violet night, gold the only warm colour.
3. **The lamp is put down** (Awakening, page 3, before `asleep`). Close to the ground, among the roots of the great pear tree at night. A hand in a plain dark glove,
   cut off at the wrist by the picture's edge, sets a small iron lamp with warm glass beside the sleeping guard's bandaged foot. The guard is only a shape
   in the dark. Tender and quiet. Nothing about the hand gives away whose it is.
4. **The guard and the king** (Awakening, page 1 or 2). The throne room by day. The king of `37` stands at a high window with his back to us, a pear in his hand. Behind
   him, small in the wide hall, the guard with hood and mask kneels, sword laid on the floor, one hand raised as if asking him to stop. Between
   them violet roots grow through the cracks of the floor. Warm light from outside, cold light from the roots.
5. **They turn from each other** (WarFront or Highmarch). The five lords of `10`, `12`, `14`, `16` and `18` around a round stone table with an empty sixth chair on which a
   broken crown's place is marked by dust. All five are leaving in different directions, cloaks swinging, nobody looks at anybody. From slightly above,
   evening light through one tall window onto the empty chair.
6. **The coast's two times** (SaltPans, for `drowned`). The town of `10`, seen from the same place and just as large as there, but at dusk and under a hand's breadth of still
   water, with its windows dark, salt on the sills and pale violet people standing in the streets looking out to sea. It should lie exactly on top of `10`.
7. **The forest packs up** (Greenwood, for `fled`). The happy village of `12` in the early morning: families with bundles, a cart, a child looking back, the dog of `12`, all
   going away from us over the great fallen trunk into the mist. In front, large and from behind, the lord with moss on his shoulders, who stays, his axe
   lowered.
8. **The door closes** (Highmarch, for `shut`). From outside in the snow, seen past two small hooded figures from behind: the huge gate of the keep, almost shut, and in the last
   warm strip of light between its leaves the lady of `14` with shield and lance. Snow blows across.
9. **The cold hearth** (Ashforge, for `empty`). A great forge hall, fires burning, hammers and wheels moving, and nobody in it: a bench knocked over, gloves on an anvil,
   a half-finished sword still glowing. At the far door, small, one amber and one teal figure look in.
10. **A lamp for each** (Fenlight, for `for_the_lost`; at present two cut shapes stand over the water, the weakest panel of all). The lagoon at night, a wooden pier. The lord
    of `18`, hat put down beside him, kneels and lets a paper lantern go. Hundreds already drift out over the black water. In the mist over them, only just
    to be made out, stand a woman with a basket of pears and a boy with a kite, seen from behind.
11. **The laid table** (LostValley, for `waits`). A long table under blossom trees, laid for a feast: bread, pears, cups. Around it pale violet people without faces,
    laughing without sound. One chair is empty; a red kite leans on it. Late sun, long shadows, and only the chair throws none.
12. **The crown, front on** (for the counter). The crown of `01`, whole, exactly from the front and a little from above, its six points clearly apart, visible cracks between
    the six pieces, on plain dark violet. At present it is half of the crown in `01`, mirrored.
