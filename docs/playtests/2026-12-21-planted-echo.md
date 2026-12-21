# Playtest: planted echo, test version (D34)

Use the **training ground**. Press **E** (controller: **RB**), then act for 2 seconds. The echo starts by itself.

## Try
- [ ] **The basics:** press E, do a full combo on a dummy, walk away. Does the echo clearly repeat you?
- [ ] **Pincer:** press E, slash a Lunger, roll around it. Does the echo catch it from the other side?
- [ ] **Aim help:** switch it off on the panel and repeat. Does the echo miss too much? Does it look like it slides when on?
- [ ] **Interrupted:** get staggered while recording. The echo should play up to that point.
- [ ] **Early end:** press E again while recording to send the echo at once.
- [ ] **Co-op:** both players use one at the same time. Can you tell the echoes apart?

## Charges (D35)
Two small bars under your health. Parry = a full charge; combo finisher, or a heavy that stops an attack = a third. **Fill echo charges** on the training panel skips the earning.
- [ ] **Three Lungers, no filling:** how often do you get an echo? Too rare, about right, too often?
- [ ] **Parry:** does a full charge feel deserved, or do parries now give you endless echoes?
- [ ] **Clarity:** can you tell why you earned some, and when one is ready?
- [ ] **Spitter shots:** parrying them also gives a full charge. Too easy?

## Questions
- Is 2 seconds right? (`RecordTime` in `Assets/Echo/Config/PlantedEcho.asset`)
- Is half damage enough to feel worth it? (`DamageScale`)
- Can you see the echo well enough, without it being in the way? (`ReplayAlpha`)
- Do you ever feel you are doing homework, waiting for the recording to finish?

## Known gaps
- You and your echo can keep an enemy staggered.
- The echo passes through walls.
- Changes you make to the config in Play mode, including the aim help button, are kept.

## Result
_Awaiting playtest._
