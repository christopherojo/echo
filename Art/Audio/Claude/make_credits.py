"""The music of the credits: the game's own five notes (A, B flat, A, F, D), first a piano alone, then everybody, then in D major and quiet.
It has a beginning and an end and is the only piece that doesn't go round.

  python make_credits.py [--to FOLDER]   (Blender's python, see synth.py; about a minute)

84 beats a minute, three to a bar, so a bar is 2.143 s: CreditsConfig brings its pictures on these bars. The instruments are those of the
other pieces (instruments.py); since 2026-12-26 nothing is bowed or blown in it."""
import os
import sys
from concurrent.futures import ProcessPoolExecutor

import numpy as np

import synth
from make_pieces import Part, bass, level_of, mixed, pitch, render, tame, tones, write
from synth import SR, hall

BEAT = 60 / 84
BARS = 55
# The last bars take their time: beats and the length of one from there on.
SLOWER = ((0, 1.0), (50 * 3, 1.0), (52 * 3, 1.10), (53 * 3, 1.30), (54 * 3, 1.55), (BARS * 3, 1.6))
TAIL = 4.5
WANTED = -14.6


def when(beat):
    """Seconds from the start of the piece."""
    fine = np.linspace(0, beat, max(2, int(beat * 32) + 2))
    pace = np.interp(fine, [b for b, _ in SLOWER], [p for _, p in SLOWER])
    return float(np.sum((pace[1:] + pace[:-1]) / 2 * np.diff(fine)) * BEAT)


class Section(Part):
    """Some bars that belong together, as loud as they should be against the loudest. All times in beats from its own start."""

    def __init__(self, first, bars, quieter, wet, room, swell=(0.0, 0.0), **levels):
        super().__init__(BEAT, bars * 3, room, wet, quieter, **levels)
        self.first, self.swell = first * 3, swell

    def when(self, at):
        return when(self.first + at)

    def add(self, voice, at, kind, key, long, loud, pan=0.0):
        # From soft to strong within the section (dB at its start and its end).
        super().add(voice, at, kind, key, long, loud * 10 ** (np.interp(at, (0, self.beats), self.swell) / 28), pan)


def alone():
    """Bars 0 to 11: somebody at a piano remembers it."""
    s = Section(0, 12, 5.2, 0.36, 3.2, (-1.0, 0.5), left=-5)
    s.line("tune", "piano", "A4/1.5 Bb4/.5 A4/1 | F4/1 D4/2 | A4/1.5 Bb4/.5 C5/1 | A4/3 | A4/1.5 Bb4/.5 A4/1 | F4/1 D4/1 F4/1 | A4/1.5 C5/.5 F5/1 | E5/2 C5/1 | D5/1.5 C5/.5 Bb4/1 | A4/1 F4/1 D4/1 | E4/1.5 F4/.5 G4/1 | E4/2 C#4/1", 0.52, 0.08, tie=1.35)
    for i, chord in enumerate(s.chords("Dm Bb F Dm | Dm Bb F C | Gm Dm A7 A")):
        if i < 4:
            s.add("left", chord[0], "piano", bass(chord[1], 36), 2.9, 0.42, -0.2)
            for off, key in zip((1, 2), tones(chord[1], 50, 2)):
                s.add("left", chord[0] + off, "piano", key, 1.9, 0.32, -0.1)
        else:
            s.broken("left", "piano", chord, 38, (0, 2, 3, 4, 3, 2), 0.5, 0.40, 1.8, 0.22)
    return s


def together():
    """Bars 12 to 25: the road. The harp walks, a lute has the tune, a piano joins it."""
    s = Section(12, 14, 3.0, 0.34, 2.8, (-2.0, 1.5), harp=-4, second=-3, left=-8, pad=-13, frame=-11, bowl=-11)
    chords = s.chords("Dm Bb F C | Dm Bb Gm A | F C Dm Bb | Gm C")
    for i, chord in enumerate(chords):
        s.broken("harp", "harp", chord, 41, (0, 2, 3, 4, 3, 2), 0.5, 0.52, 3.0, 0.35)
        s.add("left", chord[0], "piano", bass(chord[1], 34), 2.9, 0.5, -0.15)
        if i >= 8:
            s.add("frame", chord[0], "frame", pitch("G2"), 1.0, 0.6)
            s.add("frame", chord[0] + 2, "frame", pitch("G2"), 1.0, 0.35, 0.1)
    s.far("pad", "pad", chords, 50, 3, 0.4)
    s.line("tune", "lute", "A3/1.5 Bb3/.5 A3/1 | F3/1 D3/2 | A3/1.5 Bb3/.5 C4/1 | C4/1 G3/1 E3/1 | A3/1.5 Bb3/.5 A3/1 | D4/2 F4/1 | D4/1.5 C4/.5 Bb3/1 | A3/2 C#4/1 | F3/3 | E3/3 | D3/2 A3/1 | Bb3/3 | G3/2 Bb3/1 | C4/1 G3/1 E3/1", 0.70, -0.12, 12, 1.5)
    s.line("second", "piano", "-/3 -/3 -/3 -/3 -/3 -/3 -/3 -/3 | C5/1.5 D5/.5 C5/1 | G4/1 C5/1 E5/1 | D5/1.5 E5/.5 F5/1 | D5/2 Bb4/1 | G4/1 Bb4/1 D5/1 | E5/1.5 D5/.5 C5/1", 0.60, 0.18, tie=1.3)
    s.line("bowl", "bowl", "-/5 D6/6 G5/6 F5/6 A5/19", 0.34, 0.35)
    return s


def everybody():
    """Bars 26 to 41: whom they met. The same five notes over major chords, with all there is."""
    s = Section(26, 16, 0.0, 0.30, 2.6, (-0.8, 0.6), octave=-4, lute=-4, harp=-6, second=-6, choir=-10, engine=-5, low=-9, drum=-6)
    chords = s.chords("F Bb F C | Dm Bb Gm C | F C Dm Bb | Gm Dm Bb A")
    for i, (at, name, each) in enumerate(chords):
        s.broken("harp", "harp", (at, name, each), 48, (0, 2, 3, 4, 5, 4), 0.5, 0.56, 2.6, 0.4)
        low = bass(name, 33)
        for k, (off, loud) in enumerate(((0, 0.80), (1, 0.52), (1.5, 0.48), (2, 0.62), (2.5, 0.50))):
            s.add("engine", at + off, "stroke", low + (0, 12, 7, 12, 7)[k], 0.45, loud, -0.22)
        skin = low if low >= 36 else low + 12
        s.add("drum", at, "drum", skin, 1.0, 0.65 if i % 4 else 0.85)
        s.add("drum", at + 2, "drum", skin, 1.0, 0.4)
        if i % 4 == 3:
            s.add("drum", at + 2.5, "drum", skin, 1.0, 0.5)
    s.ground("low", "low", chords, 36, 0.5, -0.1)
    s.far("choir", "choir", chords, 53, 3, 0.5)
    tune = "A5/1.5 Bb5/.5 A5/1 | F5/1 D5/2 | A5/1.5 Bb5/.5 C6/1 | G5/3 | A5/1.5 Bb5/.5 A5/1 | F5/1 D5/1 F5/1 | G5/1.5 A5/.5 Bb5/1 | G5/2 E5/1 | C6/1.5 D6/.5 C6/1 | G5/1 E5/1 G5/1 | A5/1.5 G5/.5 F5/1 | D5/1 F5/1 Bb5/1 | Bb5/1.5 A5/.5 G5/1 | A5/1 F5/1 D5/1 | F5/2 Bb5/1 | A5/2 G5/.5 E5/.5"
    s.line("tune", "piano", tune, 0.85, 0.14, tie=1.25)
    s.line("octave", "piano", tune, 0.78, -0.08, -12, 1.25)
    s.line("lute", "lute", tune, 0.75, 0.30, -12, 1.4)
    s.line("second", "piano", "C4/3 | D4/3 | C4/2 A3/1 | E4/3 | F4/3 | D4/3 | D4/2 Bb3/1 | C4/3 | A3/1 C4/1 F4/1 | E4/2 C4/1 | F4/2 D4/1 | Bb3/1 D4/1 F4/1 | D4/3 | F4/2 D4/1 | D4/3 | C#4/3", 0.62, -0.25, tie=1.2)
    return s


def thanks():
    """Bars 42 to 54: D major. The notes that were sad all the way, with the light on them; once more the old half tone, and home."""
    s = Section(42, 13, 4.6, 0.40, 3.8, (1.0, -1.0), left=-5, harp=-8, low=-9, pad=-13, bowl=-11)
    chords = s.chords("D G D A | Bm G D A | D Gm D D | D")
    for i, chord in enumerate(chords[:11]):
        s.broken("left", "piano", chord, 38, (0, 2, 3, 4, 3, 2), 0.5, 0.40, 2.0, 0.22)
        if i < 4:
            s.broken("harp", "harp", chord, 50, (0, None, 2, None, 3, None), 0.5, 0.42, 3.0, 0.4)
    s.far("pad", "pad", chords[:10], 50, 3, 0.4)
    s.ground("low", "low", chords[4:10], 36, 0.45, -0.15)
    s.line("tune", "piano", "A4/1.5 B4/.5 A4/1 | F#4/1 D4/2 | A4/1.5 B4/.5 D5/1 | C#5/3 | D5/1.5 C#5/.5 B4/1 | B4/1 G4/1 B4/1 | A4/2 F#4/1 | E4/3 | A4/1.5 B4/.5 A4/1 | G4/1 Bb4/1 D5/1 | A4/1.5 Bb4/.5 A4/1 | F#4/1 D4/2 | -/3", 0.52, 0.08, tie=1.35)
    s.line("bowl", "bowl", "-/5 D6/6 E6/6 B5/6 A5/6 D6/8.2 F#5/.7 D6/1.1", 0.32, 0.35)
    for off, key in ((0, "D2"), (1, "A2"), (2, "D3")):
        s.add("left", 33 + off, "piano", pitch(key), 3.0 - off * 0.5, 0.38, -0.2)
    # The last chord, one note after the other, from below.
    for i, key in enumerate(("D2", "A2", "D3", "F#3", "A3", "D4")):
        s.add("last", 36 + 0.16 * i, "piano", pitch(key), 6.0, 0.48 - 0.02 * i, -0.2 + 0.08 * i)
    s.levels["last"] = -2.0
    return s


def build(sections, notes):
    size = int((when(BARS * 3) + TAIL) * SR)
    out = np.zeros((size, 2))
    rng = np.random.default_rng(20261471)
    for s in sections:
        # Laid on a circle that is far longer than the piece, so that nothing comes round.
        dry = mixed(s.voices, s.levels, notes, size + 10 * SR)[:size]
        wet = np.stack([hall(rng, side, s.room, s.wet, 3400.0) for side in dry.T], axis=1)
        inside = wet[int(when(s.first) * SR) : int(when(s.first + s.beats) * SR)]
        out += wet * 10 ** ((WANTED - s.quieter - level_of(inside)) / 20)
    for _ in range(3):
        out = tame(out * 10 ** ((WANTED - level_of(out)) / 20))[0]
    m, k = int(0.02 * SR), int(3.0 * SR)
    out[:m] *= np.linspace(0, 1, m)[:, None]
    out[-k:] *= (0.5 + 0.5 * np.cos(np.linspace(0, np.pi, k)))[:, None]
    return out


if __name__ == "__main__":
    folder = sys.argv[sys.argv.index("--to") + 1] if "--to" in sys.argv else os.path.join(synth.AUDIO, "Music")
    os.makedirs(folder, exist_ok=True)
    parts = alone(), together(), everybody(), thanks()
    with ProcessPoolExecutor(8) as pool:
        sounds = render(pool, {note for s in parts for played in s.voices.values() for _, note, _, _ in played})
    data = build(parts, sounds)
    write(folder, "Music_Credits", data)
    print("Music_Credits %.2f s, %d notes, %.1f LUFS, by parts %s" % (data.shape[0] / SR, len(sounds), level_of(data), " ".join(
        "%.1f" % level_of(data[int(when(s.first) * SR) : int(when(s.first + s.beats) * SR)]) for s in parts)))
