# Enemy sheets: the Old Capital's last two fights

First your own double, then the assassin with the half-mended crown (D25, D63). Names are working names (D31). Both are built, and were changed
after the owner's notes (D68); that version hasn't been played yet. Numbers are in `Assets/Echo/Config/Double.asset` and `LanternKeeper.asset`.
Model and clips of the assassin: `Art/Blender/Claude/LanternKeeper/`. The double needs no model of its own.

| | The double | The Lantern Keeper |
|---|---|---|
| **What** | the hollow copy of you that was used to frame you | Fenlight's guard-lord, the kind one. He lost the person you lost |
| **The idea** | it knows everything you have ever done. **Do what you never do** | he holds on: to every stroke, to you two, to the moment. **What he holds, the other one lets go** |
| **Fights with** | your own moves, counted since the first stage | a pole lantern, then two hooks on a chain, then the crown itself |
| **Health for two / alone** (as built, after measuring) | 1120 / 520; with the 520 / 260 first planned a skilled pair was through in under a minute | six pieces of the crown, 220 / 105 each; first planned 150 / 75 |
| **Should last** | 90 to 120 s | 3 to 5 min |
| **What is left, on the screen** | a bar that empties from both ends, in the colour of whose style it has | the six pieces of the crown |
| **How it ends** | it falls apart: there was nobody in it | he lets go. Nobody strikes the last blow |

Boss health is set together with the levels (D63). These numbers are for a sword that has not grown.

---

## Boss: the double

> **Changed by D82 (2026-12-28).** Where the older lines below differ, this holds:
> - **It strings one to five attacks together** before it opens, by difficulty, in every part. The longer the row, the longer it is open. Only a parry that opens it, a broken charge or its sword knocked aside ends a row early.
> - **While it is open its picture tears:** slices of it are missing and stand beside it, it jumps, and for a moment it falls back into something it did before. No light and no star comes out of its breast. The world remembers it only in pieces.
> - **Out of a roll it cuts sooner:** 0.36 s after the roll (it was 0.55 s). About three times in ten it holds the cut back until 0.64 s.
> - **Its stance** (sword across its breast in both hands) comes against anybody, not only against players who parry a lot. It lasts 1.1 s (it was 0.6 s), the whole blade burns white with a gleam running along it, and one hears a blade being raised. Seven pale blades rise in a half circle in front of it and stand there for as long as it waits (N355); they fly apart when it strikes back. Strike it from the front and it strikes back 0.35 s later; wait, and it is open.
> - **It parries heavy blows** now and then while it is on its feet (30 % at the usual difficulty, at most every 4 s). Its own blow follows 0.48 s later with the gold sign. Whoever parries that opens it for 1.5 s; everybody else is hit.
> - **Several echoes:** where it used to leave one, it now leaves up to three. The first repeats the attack, the others strike from other sides with other moves of its hand. How long each one waits is different every time.
> - **The echo that hunts:** from the second part on (from the first on Evil and Impossible) it points its sword, and an echo steps out and runs after one of you for about 7 s, striking again and again. Dodge it for long enough and it goes home by itself. Parry it and it goes back into the double like a blow, which opens it for 1.7 s. Blades only push it away.
> - **Alone,** it holds back while its echoes strike, except on Impossible.
> - **Against three or four** (D83) it has a style from each of them, goes for one after the other in somebody else's style, and in the last part it and its echo take turns with all of them.

**The place:** any flat floor of at least 12 m radius, best where the king died.

### One opponent, not two
With two players it is **one double that switches between your two styles**. Three reasons:
- **The story:** one copy was made to frame one guard. You two are echoes of that same guard, so it is a copy of you both.
- **The stage before it** ends with two Hounds. Two bodies again would be the same fight again.
- **It makes you talk.** It comes at you with *your partner's* moves, and at your partner with *yours*. You have both watched each other for
  hours. Whoever knows the move can call the answer across the sofa.

You always see whose style it has: the light in its eyes, in the cracks of its sword and on the floor round its feet is amber or cyan. Before
it switches it turns the sword over in its hand, and the light runs from the grip to the tip in the new colour (0.5 s, it does nothing else).

### How your moves are counted
- **Per player and per stage,** from Awakening on. An attack counts when it hits an enemy. A parry counts when it catches something. A roll
  counts only while an enemy within 6 m is winding up, so that running about doesn't count. A planted echo counts when it plays.
- **Nine entries:** light combo, heavy, charged heavy, jumping heavy, rolling lunge, dash slash, aerial, and as habits parry, roll, echo.
  (Heavy and charged heavy are two entries of the one button: under and over 0.5 s.)
- **Shares, not sums.** Each stage gives shares that add up to 100 %, and the stages are averaged. A long stage weighs no more than a short one.
- **Too little to go by** (a stage picked from the level selector): with fewer than 60 counted moves the rest is filled up with the guard's
  school: light combo, heavy, dash slash, parry.
- The same counter can feed the comparison of the two players that the owner wants. It needs counting only once.

### How they become its moves
**Its hand** for each player is that player's three most used attacks and their most used habit. In the last third a fourth attack joins: the one
that player has used *least*. It picks from the hand by share, but no attack gets more than 45 % and none comes three times running.

Its moves look like yours, only the wind-up is longer. Its body and the glint on its blade tell what is coming; no pale picture goes ahead (D68).

| Your move | How it does it | Wind-up | Damage | Reach | What you see | Answer | It is open for |
|---|---|---|---|---|---|---|---|
| **Light combo** | three cuts, the third a beat late | 0.5 s, then 0.42 and 0.6 | 10, 10, 16 | 2 m; the last 1.8 m all round | sword high at the right shoulder; gold glint on each cut | parry the third. Or back off after the second | 1.6 s after a parried third, 0.6 s after a miss |
| **Heavy** | one cut from above | 0.65 s | 18 | 2.1 m, narrow | sword straight up, front foot comes forward | step to its side, or parry | 0.9 s |
| **Charged heavy** | follows you with its feet while it charges | 1.1 s, two flashes on the blade | 30 | 2.4 m | sword over the shoulder, deep in the knees | go in before the second flash. Any heavy blow breaks the charge, as it breaks yours | 1.8 s if broken, 1 s after a miss |
| **Jumping heavy** | hangs in the air, then dives | 0.55 s in the air | 22 | 1.6 m round the spot where it lands | it is above you, blade over its head. It locks on when it starts to hang | walk under it and out behind | 1.1 s |
| **Rolling lunge** | rolls at you, then a long thrust | 0.55 s, the roll | 20 | 4 m, narrow | a roll *toward* you, blade drawn back at the hip | half a step aside, or parry | 0.9 s |
| **Dash slash** | rolls past you and cuts flat behind itself | 0.5 s, the roll | 14 | 2.4 m, wide | a roll *beside* you, the blade trailing | turn round and parry. Don't back off, it reaches there | 0.7 s |
| **Aerial** | hops in, one flat cut | 0.5 s | 14 | 2 m, at head height | knees drawn up, sword flat behind it | wait until it lands, or parry | 0.7 s |

| Your habit | How it does it | What you see | Answer |
|---|---|---|---|
| **Parry** | stands still for 0.6 s and answers whoever strikes it from the front, 0.35 s later, 14 damage | sword held across its chest in both hands, both feet flat | wait. When the sword sinks it is open for 0.9 s. Or strike from behind |
| **Roll** | slips away from the last blow of a combo and comes back with its next attack | it leans the way it will roll | don't finish the combo. Strike where it comes up |
| **Planted echo** | an echo of it repeats its last two seconds, half the damage | the same faint marker your own echo leaves | remember what it just did and from where |

**If you have used nearly only one move** (more than 60 % of your blows), it doesn't become dull. That one move comes in three rhythms, and you
see which by its wind-up: once and plain; held half as long again; twice in a row from two sides. The rest of the hand
comes from the guard's school. And it opens just as wide as you do after that move. Who only ever smashed learns here what beats a smash.

### Where to hit: do what you never do
**Since the owner's second playtest (N200) every blow does something. Where the older lines below differ, this holds:**
- On its sword a blow does 35 %, from the side or behind 70 %, while it is open all of it. Favourite moves do 80 to 60 % of that, repeats go
  down to 50 %, a blow it hardly knows still does 1.4 times.
- Enough blows on its sword knock it aside: open for 1.7 s. Kneeling between the parts counts as open too. Its first three openings last at least 2.6 s.
- The echo of the last part takes blows as well; when it bursts, the double is open for 2.2 s. A piece breaks off at every ninth of its health.
- From the second part on it often goes straight into a second attack.

It has seen you strike a thousand times.
- **A blow you use a lot** (over 25 % of yours) finds its sword already there. "Clang", sparks in your colour, 40 % goes through. When you do hardly
  anything else (over 60 %) only 5 % does.
- **The same blow again and again** wears out: the second in a row does 80 %, then 40, 20 and 8 %.
- **An ordinary one** goes through in full.
- **A blow you hardly ever use** (under 8 %) it doesn't know. It does 1.4 times, and a piece breaks out of the body and drifts away.
- **It learns on.** In this fight each of your blows counts five times. A new trick is an old one after eight or ten blows. So it can't be beaten
  with one move (D48), whichever that is.
- **Each of you has their own list.** The simplest trick for two: fight like your partner.
- **Show it your favourite move from too far away.** It answers what it expects, strikes the air and is open for 1.2 s.

You see all this on its body: every piece that breaks off stays off. At the end one arm, half the cloak and half the mask are gone, and through the
holes you see the wall behind it.

### Its three parts
1. **One of you at a time.** It goes at one with the other's style, two or three attacks, then switches. The other one has its back.
2. **From two thirds on it plants echoes.** Every third attack is played again 2 s later by an echo in the other colour, from where it stood, for three
   quarters of the damage.
3. **From one third on it is you two.** It and its echo attack at the same time from two sides, one with each style. Now it also uses what
   you use least, and it goes at each of you with *your own* moves. In between it stands still for 1.5 s: that is when you both get at it.

**No safe spot:** it runs as fast as you do and goes for whoever keeps away. **While one of you is down** it stands over them in the parry stance.

**Its entrance:** you come in, and the violet scene of that night plays round you: the king reaches for his crown, and over him stands somebody
with your cloak, your sword and your walk. You can go round them. The king fades. The figure stays, turns round and becomes solid. Its mask is whole,
the crest is still on it. That is you, before.

**How it ends:** the mask falls and breaks, and the cloak sinks down empty. The echo of that night plays once more, and this time you see who
carries the copy in: a lantern, and the hand that holds it.

**Alone:** one style, your own. Its light stays violet. The echoes come from the second part on as well, 3 s later instead of 2, and never at the same
time as its own attack.

### How it differs from pair to pair
Seven attacks and three habits, three and one from each of two players: about 105 hands for one player and eleven thousand for a pair. Then the
shares set how often each one comes, and the lists set what goes through. Two pairs that both like the combo still meet two different doubles.

---

## Boss: the Lantern Keeper

> **Out of date since D71 (2026-12-25).** The fight now has four parts, one bar, a growing Keeper and his great echo at the end: see [LANTERN_KEEPER_2.md](../LANTERN_KEEPER_2.md). What follows is the version before.

![The Lantern Keeper](../../../Art/Blender/Claude/LanternKeeper/Sheet.jpg)

**Who he is:** in Fenlight he lights a lamp for everyone lost in the valley. He is the first lord who helps you. Tall, grey braid, wide straw hat,
indigo cloak, a white mask on his belt like every guard's, and a pole with a lantern. **On his breast hangs the smallest lamp of all.** It is the first
one he ever lit. Nobody says for whom.

**The place:** the round floor, 17 to 19 m radius, flat and empty, with a rim to run along and a hook to hang a lamp on. Nothing on it is needed for cover.

### Where to hit, and what is shielded
**Since the owner's second playtest (N201, N202) one rule holds for the whole fight. Where the tables below differ, this holds:**
- **While his light burns** every blow does 25 %, from any side and in every act; its number is small and dull.
- **While his light is out** every blow does 140 %: the lantern is dark, a warm light beats on his breast, the lamps of the hall turn warm.
- **Little flames** show what opens him: 10 round him at the lighthouse, 6 while he holds you, 3 round each lamp he lights. A light blow puts out
  one, a heavy one two. Everybody can strike every lamp, their own too; each blow stops the drain for a moment.
- Seven blows in a row while his light burns get an answer all round him. After most attacks he turns on the other one at once.
- A piece of the crown has 340 health for two, 140 alone; the last two are 1.7 times as strong.

| You see | It means |
|---|---|
| **The crown stands close over his head,** its points up, turning | from above nothing goes through. A jumping heavy meets the points: "clang", 10 damage, and you fly 4 m (D48) |
| **His cloak is drawn over his breast,** the pole, the hooks or the lamp in front of him | from the front a blow rings and does nothing. From the side and from behind 30 % goes through |
| **The crown has come apart** and hangs crooked round his shoulders, his arms are away from his body, the cloak lies open, **and the little lamp on his breast swings free** | he is open. Everything goes through, and on the breast 1.4 times. Now the jumping heavy is good too |

**The crown is his health.** It hangs together from six pieces. In every opening one of them can be struck out: it falls, rolls to the rim of the
floor and stays there dark. So you can count how far you are, on him and on the floor. One opening gives at most one piece. What is left of a piece stays
for the next opening. After two pieces he changes how he fights.

### First part: he holds on to every stroke
The pole, the lantern on its chain. He walks, keeps his distance and gives you room. He doesn't want this.

**New about it:** the lantern's light stays hanging in the air where it went, a violet arc at the height of your chest. It does nothing while it hangs. Then he
shuts the lantern, and **every arc cuts once more, in the order he drew them.**

| It does | Wind-up | Contact | After it | Damage | Reach | You see | You answer |
|---|---|---|---|---|---|---|---|
| **Stroke** (`Swing`), and at once **back** (`SwingBack`) if somebody is still there | 0.73 s, back 0.5 s | first the pole, 0.13 s; **then the lantern,** 0.2 s | 0.6 s | pole 10, lantern 18 | pole 2.3 m, lantern 3.2 m | he winds round to his right, the lantern swings out behind him. It comes later than the pole because it hangs on a chain | the pole isn't the blow. Parry the **lantern**: it winds round the pole and pulls him round, open 1.8 s. Or stay close to him: within 1 m neither hits |
| **Lamp down** (`Drop`) | 0.9 s | 0.13 s | 0.8 s | 22 | 2.9 m ahead, narrow | the pole goes straight up, the lantern far back | step aside. It leaves an arc that stands upright |
| **Prod** (`Prod`) | 0.43 s | 0.1 s | 0.5 s | 8, pushes you 2 m | 1.8 m | he turns the foot of the pole to you; gold glint | parry it, or take it: it is only there to get you away |
| **Shuts the lantern** (`Shut`), when four arcs hang or 9 s after the first | 1.2 s | one arc every 0.2 s | 0.8 s | 14 each | along each arc, 0.6 m wide | everything stops. He draws the lantern up to his face and lays his hand on it | don't be on an arc. Better: have cut them loose before |

- **Cutting them loose:** any blow at a hanging arc sends its light home into the lantern, and one of its panes cracks. **Three in one round, and the
  lantern bursts open:** he reels, open 3.6 s.
- **So nobody waits.** One of you keeps him busy, the other goes round and cuts. He knows it and turns to whoever cut last.

**Then the pole breaks** (`Part`, 2.4 s, no blow counts). What is left are its two hooks, on one chain. The lantern hangs on his belt.

### Second part: he holds on to you two
Two hooks, one chain. Now he runs (6.5 m/s, you run 7), comes close and doesn't stop.

| It does | Wind-up | Contact | After it | Damage | Reach | You see | You answer |
|---|---|---|---|---|---|---|---|
| **One for each of you** (`Both`) | 0.93 s | both at the same moment, 0.13 s | 0.9 s | 20 each | 6 m | arms crossed over his breast, both hooks glint gold, his head goes from one of you to the other | **both parry, within 0.35 s of each other.** The hooks drive into the floor beside you, and he hangs between two tight chains: open 4 s. If only one parries, that one is safe, and he is open for 1 s |
| **Dance** (`Dance`) | 0.5 s | right, left, **wait,** both | 0.8 s | 12, 12, 20 | 2 m, and a long step with each cut | a cut to each side; then both hooks go up and stay there a moment too long | parry or give way twice, and count to two before the third. Parrying the third opens him 1.8 s |
| **Snatch** (`Snatch`) | 0.6 s | 0.13 s, low | 0.7 s | 10, throws you | 2.3 m round him, 0.35 m high | the chain lies in loops round his feet, he bends and takes it in both hands | jump, or don't stand on his chain. It is for whoever stays beside him |
| **Ties you together** (`Bind`) | 1.4 s | when it lands | 0.6 s | none | anywhere | he whirls the chain over his head, faster and faster | it can't be dodged, and it isn't a punishment: see below |

- **Tied together** for 9 s: the chain runs from one of you to the other. More than 6 m apart it jerks you both to a stop. **But it is his chain, and
  it is between you.** Run past him, one on each side, while he is busy, and it takes his legs away: he falls (`Trip`), open 4 s.
  If only one of you comes, he sees it and steps over (`Hop`). So start together, right after he has struck.
- This is where he teaches you the answer to himself: what ties you to somebody is also what you can use.

**Then he drops the hooks and lifts the lantern into the crown** (`Rise`, 3 s). The cloak tears into shreds of violet echo. He no longer stands on
the floor. In the light in the middle of the hall you begin to see somebody, only an outline. It gets a little clearer as long as he isn't disturbed.

### Third part: he holds on to the moment
He drifts, a hand's breadth above the floor, and hardly looks at you any more. He looks at the outline.

| It does | Wind-up | Contact | After it | Damage | Reach | You see | You answer |
|---|---|---|---|---|---|---|---|
| **The lighthouse** (`BeamStart`, `Beam`, `BeamEnd`) | 1.2 s | 9 s | 0.8 s | 14 whenever it passes over you, and it pushes you out | two beams to the rim, 1.4 m wide, too high to jump | he goes to the middle and holds the lantern up with two of its shutters open. Before it turns the other way, his body turns first | **run with it, and inward.** At the rim it is twice as fast as you. Closer than 8 m you keep up, at 3 m you walk. Then both strike the lantern from the two dark sides, within 0.6 s: it goes out, open 4 s |
| **A lamp for you** (`LightLamp`) | 1.2 s | 8 s | 0.5 s | it drinks 60 % of that one's whole health, a sip every 0.5 s, but never the very last of it | the lamp hangs 12 m away | **he bows to one of you, as he did in Fenlight.** A small lamp goes up, a thread of light runs from it to you, and drops of your own light fly over to it | you can't strike your own lamp. **The other one must.** Two blows, or one heavy: 70 % of what it drank flies home. Burnt down, it gives him back 0.6 of a piece of his crown. The second time he lights both, on two sides |
| **Holds you both** (`Grasp`) | 0.9 s | pulls for 2.2 s, then his hands close | 0.9 s | 24 if they close round you; 4 every half second while you run against it | the pull reaches 12 m, the hands 2.6 m | both arms out, both hands open, light like fingers reaches for each of you | don't fight it. Let it bring you in, and **both strike him at the same moment** (0.5 s) before the hands close: open 3.4 s |
| **Swings the lantern** (`Flail`) | 0.6 s | four times, 0.4 s apart | 0.8 s | 12 each | 2.2 m, and he comes after you with 5 m/s | the lantern on its short chain, in an eight before him; gold glint | parry any of the four: the chain winds round his arm, open 1.4 s. Or keep out of it |

- **Why not stand still:** the light finds you at the rim, the lamp hangs on the far side, and the swing follows you.
- **The outline** needs time. Whenever nobody disturbs him for 12 s it gets clearer, and the next lighthouse turns faster. It goes pale again with every opening.
- **While one of you is down** he lights no lamp and holds nobody. He lights the way to the fallen one with a single slow beam. Even now.

### His entrance
You come in, and it is warm. A ring of small lamps hangs round the hall, one for everyone. He stands on the far side with his back to you and
hangs up another (`HangLamp`). He turns round and greets you as he always has (`Greet`). Then he takes off his hat and lays it down. He takes the half crown out from under his
cloak and lifts it over his head (`Entrance`, 5 s). The pieces come apart and hang there. **One lamp after the other round the hall turns violet,** the last one is the lantern
on his pole. Only now do you know.

### The end
The last piece falls. He sinks to his knees and holds what is left of the crown to himself with both hands (`Kneel`, then `KneelHold`).
- **Nothing more comes from him, and no blow does anything.** It doesn't ring either. The sword just goes past.
- **Stand beside him.** Two of light already stand there and show the places. After about 2 s, both of you, one on each side. It is the same thing you have done all through the game when one of
  you was down (D63). The same ring of light runs round.
- The outline in the middle comes to him and shuts the lantern. The little lamp on his breast turns from violet to warm.
- He opens his hands. The crown sinks out of them to the floor (`LetGo`). There it lies, between the two of you, for the last choice (D63).
- Then his light gathers and goes home into the lamps of the hall, which flare one after the other and burn warm again. He is gone; only his hat stays. The
  owner hasn't confirmed this end yet.

### Alone
- The arcs need two cut loose instead of three. He leaves 0.4 s more between his attacks.
- **One for each:** both hooks come to you, 0.5 s apart. Parry both.
- **Ties you together:** he ties you to your own echo. It follows your path 1.5 s behind you. Run round him, and it comes by on his other side.
- **The lighthouse:** one beam, one blow from behind. **The lamp for you** burns 12 s, and you can put it out yourself. **Holds you both:** one blow, just before the hands close.
- At the end you stand beside him alone. It may be very hard before that (D53).

### Repeats none of the earlier ones
| Earlier | What it did | He |
|---|---|---|
| Hare, Ram, Stag, Pangolin | runs or leaps at you and gets stuck | never runs into anything. He is opened by what you two do together |
| Hare, Ray, Stag | an echo repeats the last attack | the arcs hang there to be seen, wait for his signal, and can be taken away before |
| Guard-lord | low sweep to jump, two bells to silence | the pole and the lantern strike one after the other. Nothing in the hall is worked, only he |
| Ram | cover against the big attack | there is no cover. Near him is where it is safest |
| Heron | the dark hides it; lanterns to light again | his light shows nothing on the floor. The lamps are for you, and you put them out |
| Hounds | tug one of you by the cloak; get each other up | ties the two of you to each other |

He shares one thing with them on purpose: "both at the same moment" from the Hounds, now as a parry, as a blow and at last as standing beside somebody.

## What the lead session needed for this
- **Two looks, one rig.** Meshes that can be switched on and off: see the README beside the model. The kind one's hat and closed cloak go, and the crown, the open cloak and
  the shreds come, at the frame that `contact.json` calls `change`.
- **The chain and the arcs are drawn by the game:** the chain from the hooks' bones (a link comes with the model), the arcs along the lantern's path, which `contact.json` gives frame by frame.
- **The counter for the double** (`MoveLedger`) survives the change of scene. It isn't in the save, so after quitting the double falls back on the guard's school.
- **A test for D48:** a simulated player who only does jumping heavies must take no piece in the first part, and less than 10 % off the double.

## Rules they share
- No painted marks on the floor (D49). The arcs hang in the air, the beams are light, the outline is a person.
- No other enemies come in either fight (D62).

## Status
- [x] Fights designed
- [x] Model and animations of the Lantern Keeper
- [x] Behaviour
- [x] Placed in the Old Capital
- [ ] Art review
- [ ] Playtested by two
