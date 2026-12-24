# Echo — Typography & OFL Font Proposal

> **Status:** Proposal awaiting owner sign-off.
> Per project policy, Echo keeps Unity's built-in `LegacyRuntime.ttf` everywhere until you pick a pairing below. No `.ttf` binaries have been imported yet.

---

## Visual Context

Echo's painted menus ([Title.png](../../Assets/Echo/Resources/Menus/Title.png), [Levels.png](../../Assets/Echo/Resources/Menus/Levels.png), and the stage preview backdrops under `Assets/Echo/Resources/Menus/Stages/`) share a distinct two-temperature palette:
- **Ground:** deep calm midnight navy (`#060f1b`) with translucent strips (`#091829c9`) and hairline warm-gold rules (`#bfa3824a`).
- **Text:** warm cream ivory (`#fff3d8`) resting, warm gold (`#ffda97`) selected.
- **Framing:** pear blossoms, lantern fire, and warm sunset ruins on the left; cool cyan memory echo and misty floating arches on the right.

Echo needs **one display face** (Title wordmark, stage titles, boss banners, section headers) paired with **one crisp UI sans** (menu strips, settings values, HUD counters, `◆ Hares: N`, stage stats, tooltips).

---

## Option A — *Cinzel* + *Inter* (Mythic Ruin & Precision)

- **Display:** [Cinzel](https://fonts.google.com/specimen/Cinzel) (SIL Open Font License 1.1)
  - *Specimen weights:* Regular (400), Medium (500), SemiBold (600)
- **Body / UI:** [Inter](https://fonts.google.com/specimen/Inter) (SIL Open Font License 1.1)
  - *Specimen weights:* Regular (400), Medium (500), SemiBold (600)

| Aspect | Notes |
| --- | --- |
| **Mood & comps** | Roman-inscriptional engraved caps with flared terminals. Closest visual cousin to *Dark Souls* / *Elden Ring* and the carved-stone arches & crown shards of *Awakening* and *Highmarch*. *Inter* brings the clean legibility of *Hades* secondary UI labels and modern co-op HUDs. |
| **Title treatment** | `E  C  H  O` in Cinzel Regular at 86–96 px with wide letter-spacing (`+0.18em`) sits effortlessly in the deep navy center of `Title.png`. |
| **Readability (1080p / 720p)** | Excellent for body/HUD via *Inter*'s tall x-height and crisp anti-aliasing. *Cinzel* caps stay sharp down to ~18 px, though long mixed-case sentences should stay on *Inter* (Cinzel is all-caps only). |
| **Glyph & numeral coverage** | Latin + Latin-Extended diacritics, punctuation, arrows. *Inter* includes **tabular lining figures (`tnum`)**, ideal for aligned damage/hare/volume numbers in `Settings` and `StageSummaryPanel`. |
| **Strengths** | Strongest heroic contrast against dark translucent gold-ruled strips; zero ambiguity between `0/O`, `1/l/I` in *Inter*. |
| **Trade-offs** | Slightly more monumental/classical than intimate or fairy-tale; lacks true lowercase in *Cinzel*. |

---

## Option B — *Cormorant Garamond* + *Plus Jakarta Sans* (Painterly Storybook & Warmth)

- **Display:** [Cormorant Garamond](https://fonts.google.com/specimen/Cormorant+Garamond) (SIL Open Font License 1.1)
  - *Specimen weights:* Medium (500), SemiBold (600), Italic (500i)
- **Body / UI:** [Plus Jakarta Sans](https://fonts.google.com/specimen/Plus+Jakarta+Sans) (SIL Open Font License 1.1)
  - *Specimen weights:* Regular (400), Medium (500), SemiBold (600)

| Aspect | Notes |
| --- | --- |
| **Mood & comps** | Delicate high-contrast old-style serif reminiscent of *Hollow Knight*'s quiet elegiac charm, *Ori*, and Echo's pear-blossom watercolor painting style. *Plus Jakarta Sans* pairs a warm geometric curve with crisp readability so HUD labels never feel sterile. |
| **Title treatment** | `Echo` (or tracked `E  C  H  O`) in Cormorant Garamond SemiBold plus italic lore subtitles (*"The start, up to the Mill Hare"*) leans directly into Echo's folktale tone. |
| **Readability (1080p / 720p)** | *Plus Jakarta Sans* reads cleanly at 16–26 px on both 1080p and 720p. *Cormorant Garamond* has thin hairlines, so display sizes should stay **≥ 28 px** at 1080p (Medium/SemiBold rather than Light) to avoid shimmer on 720p or soft displays. |
| **Glyph & numeral coverage** | Full Latin + Latin-Extended + Cyrillic (Cormorant) + true italics for flavor captions and boss epithets. Clean geometric numerals in *Plus Jakarta Sans*. |
| **Strengths** | Best harmony with the hand-painted blossoms, glowing lantern town (*Fenlight*), and cedar valley (*Greenwood*); true lowercase + italic voice for stage notes and epithets. |
| **Trade-offs** | Hairlines in Cormorant require slightly heavier weights/shadows over bright fog edges compared to *Cinzel*. |

---

## Side-by-Side Recommendation

| Criterion | Option A (*Cinzel* + *Inter*) | Option B (*Cormorant Garamond* + *Plus Jakarta Sans*) |
| --- | --- | --- |
| **Visual anchor** | *Dark Souls* / monumental ruin | *Hollow Knight* / painted folktale |
| **720p display crispness** | Higher (sturdy stems) | Good at ≥ 28 px SemiBold |
| **Lore / caption italics** | None on display (use *Inter* Italic) | True calligraphic italic |
| **Numbers in HUD / tables** | Excellent (*Inter* tabular numerals) | Very good |
| **License** | SIL OFL 1.1 (free, commercial OK) | SIL OFL 1.1 (free, commercial OK) |

**Lean:** **Option A (*Cinzel* + *Inter*)** if you want crisp legibility at every resolution and crisp co-op stat readability; **Option B (*Cormorant Garamond* + *Plus Jakarta Sans*)** if you want a softer, storybook pairing tailored to Echo's pear-blossom paintings and stage captions.

---

## Next Step (Waiting on Owner Sign-Off)

Reply with **"Option A"**, **"Option B"**, or **"Keep LegacyRuntime"**:
1. Once approved, we will download the official SIL OFL 1.1 `.ttf` files (and include their `OFL.txt` license files) under `Assets/Echo/Art/Fonts/`.
2. We will capture real side-by-side 1080p renders against `Title.png`, `Levels.png`, and `Pause` before wiring the winning font globally via `MenuUi.Font` (and HUD labels).

*Note: Live specimen previews can be inspected directly at the Google Fonts links above until `.ttf` binaries are approved for import.*
