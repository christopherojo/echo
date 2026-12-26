"""The music of the credits: the game's own five notes (A, B flat, A, F, D), first a piano alone, then everybody, then in D major and quiet.
It has a beginning and an end and is the only piece that doesn't go round.

  python make_credits.py [--to FOLDER]   (Blender's python, see synth.py; about a minute)

84 beats a minute, three to a bar, so a bar is 2.143 s: CreditsConfig brings its pictures on these bars. The instruments are those of the
other pieces (make_pieces.py)."""
import os
import sys
from concurrent.futures import ProcessPoolExecutor

import numpy as np

import synth
from make_pieces import bass, level_of, pitch, play, tones, write
from synth import SR, hall

BEAT = 60 / 84
BARS = 55
# The last bars take their time: beats and the length of one from there on.
SLOWER = ((0, 1.0), (50 * 3, 1.0), (52 * 3, 1.10), (53 * 3, 1.30), (54 * 3, 1.55), (BARS * 3, 1.6))
TAIL = 4.5
WANTED = -12.2


def when(beat):
    """Seconds from the start of the piece."""
    fine = np.linspace(0, beat, max(2, int(beat * 32) + 2))
    pace = np.interp(fine, [b for b, _ in SLOWER], [p for _, p in SLOWER])
    return float(np.sum((pace[1:] + pace[:-1]) / 2 * np.diff(fine)) * BEAT)


class Section:
    """Some bars that belong together, as loud as they should be against the loudest. All times in beats from its own start."""

    def __init__(self, first, bars, quieter, wet, room, swell=(0.0, 0.0)):
        self.first, self.beats, self.quieter, self.wet, self.room, self.swell = first * 3, bars * 3, quieter, wet, room, swell
        self.notes = []

    def add(self, at, kind, key, long, loud, gain, pan=0.0):
        start, end = when(self.first + at), when(self.first + at + long)
        # From soft to strong within the section (dB at its start and its end).
        gain *= 10 ** (np.interp(at, (0, self.beats), self.swell) / 20)
        self.notes.append((start, (kind, key, round(end - start, 3), round(min(loud, 0.99), 2)), gain, pan))

    def line(self, kind, text, gain, pan=0.0, loud=0.75, up=0, tie=0.98, at=0.0):
        """A tune: "A4/1.5 Bb4/.5 -/1": note and beats; - is a rest. The first beat of a bar and long notes speak a little louder."""
        for word in text.replace("|", " ").split():
            name, long = word.split("/")
            long = float(long)
            if name != "-":
                self.add(at, kind, pitch(name) + up, long * tie, loud + 0.02 * min(long, 3) + (0.03 if at % 3 == 0 else 0), gain, pan)
            at += long
        assert abs(at - self.beats) < 1e-6, "the tune has %s beats, the section %s" % (at, self.beats)

    def chords(self, names):
        names = names.replace("|", " ").split()
        assert len(names) * 3 == self.beats, (len(names), self.beats)
        return [(i * 3, name) for i, name in enumerate(names)]

    def broken(self, kind, chord, low, order, step, gain, loud=0.5, long=2.4, spread=0.3):
        at, name = chord
        keys = tones(name, low, 8)
        for i in range(int(round(3 / step))):
            place = order[i % len(order)]
            if place is not None:
                pan = -spread + 2 * spread * (i % len(order)) / max(1, len(order) - 1)
                self.add(at + i * step, kind, keys[place], long, loud * (1.12 if i == 0 else 1.0), gain, pan)

    def hold(self, kind, chord, low, count, loud, gain, pans=(-0.3, 0.0, 0.3)):
        """A chord as long as its bar, each note by itself."""
        for i, key in enumerate(tones(chord[1], low, count)):
            self.add(chord[0], kind, key, 2.95, loud, gain, pans[i % len(pans)])


def alone():
    """Bars 0 to 11: somebody at a piano remembers it."""
    s = Section(0, 12, 5.2, 0.36, 3.2, (-1.0, 0.5))
    s.line("piano", "A4/1.5 Bb4/.5 A4/1 | F4/1 D4/2 | A4/1.5 Bb4/.5 C5/1 | A4/3 | A4/1.5 Bb4/.5 A4/1 | F4/1 D4/1 F4/1 | A4/1.5 C5/.5 F5/1 | E5/2 C5/1 | D5/1.5 C5/.5 Bb4/1 | A4/1 F4/1 D4/1 | E4/1.5 F4/.5 G4/1 | E4/2 C#4/1", 1.0, 0.08, 0.62)
    for chord in s.chords("Dm Bb F Dm | Dm Bb F C | Gm Dm A7 A"):
        if chord[0] < 12:
            s.add(chord[0], "piano", bass(chord[1], 36), 2.9, 0.42, 0.62, -0.2)
            for off, key in zip((1, 2), tones(chord[1], 50, 2)):
                s.add(chord[0] + off, "piano", key, 1.9, 0.30, 0.55, -0.1)
        else:
            s.broken("piano", chord, 38, (0, 2, 3, 4, 3, 2), 0.5, 0.52, 0.42, 1.6, 0.22)
    return s


def together():
    """Bars 12 to 25: the road. The harp walks, a cello sings, a violin joins it."""
    s = Section(12, 14, 3.0, 0.34, 2.8, (-2.0, 1.5))
    chords = s.chords("Dm Bb F C | Dm Bb Gm A | F C Dm Bb | Gm C")
    for i, chord in enumerate(chords):
        s.broken("harp", chord, 41, (0, 2, 3, 4, 3, 2), 0.5, 0.66, 0.60, 3.0, 0.35)
        s.hold("pad", chord, 50, 3, 0.45, 0.42)
        s.add(chord[0], "piano", bass(chord[1], 34), 2.9, 0.5, 0.5, -0.15)
        if i >= 8:
            s.add(chord[0], "choir", tuple(tones(chord[1], 55, 3)), 3.0, 0.3, 0.4)
            s.add(chord[0], "deck", 11, 1.0, 0.55, 0.34)
            s.add(chord[0] + 2, "deck", 29, 1.0, 0.3, 0.28, 0.1)
    s.line("cello", "A3/1.5 Bb3/.5 A3/1 | F3/1 D3/2 | A3/1.5 Bb3/.5 C4/1 | C4/1 G3/1 E3/1 | A3/1.5 Bb3/.5 A3/1 | D4/2 F4/1 | D4/1.5 C4/.5 Bb3/1 | A3/2 C#4/1 | F3/3 | E3/3 | D3/2 A3/1 | Bb3/3 | G3/2 Bb3/1 | C4/1 G3/1 E3/1", 0.86, -0.12, 0.74)
    s.line("violin", "-/3 -/3 -/3 -/3 -/3 -/3 -/3 -/3 | C5/1.5 D5/.5 C5/1 | G4/1 C5/1 E5/1 | D5/1.5 E5/.5 F5/1 | D5/2 Bb4/1 | G4/1 Bb4/1 D5/1 | E5/1.5 D5/.5 C5/1", 0.72, 0.18, 0.74)
    for at, key in ((5, "D6"), (11, "G5"), (17, "F5"), (23, "A5")):
        s.add(at, "glass", pitch(key), 4, 0.34, 0.4, 0.4 if at % 2 else -0.4)
    return s


def everybody():
    """Bars 26 to 41: whom they met. The same five notes over major chords, with all there is."""
    s = Section(26, 16, 0.0, 0.32, 2.8, (-0.8, 0.6))
    chords = s.chords("F Bb F C | Dm Bb Gm C | F C Dm Bb | Gm Dm Bb A")
    for i, chord in enumerate(chords):
        at, name = chord
        s.broken("harp", chord, 48, (0, 2, 3, 4, 5, 4), 0.5, 0.52, 0.56, 2.6, 0.4)
        s.add(at, "choir", tuple(tones(name, 53, 4)), 3.0, 0.5, 0.62)
        s.hold("pad", chord, 45, 2, 0.5, 0.42, (-0.25, 0.25))
        low = bass(name, 33)
        for k, (off, loud) in enumerate(((0, 0.80), (1, 0.52), (1.5, 0.48), (2, 0.62), (2.5, 0.50))):
            s.add(at + off, "spic", low + (0, 12, 7, 12, 7)[k], 0.45, loud, 0.62, -0.22)
        s.add(at, "cello", low, 2.95, 0.7, 0.55, -0.15)
        s.add(at, "timpani", low if low >= 36 else low + 12, 1.0, 0.62 if i % 4 else 0.8, 0.42)
        s.add(at + 2, "timpani", low if low >= 36 else low + 12, 1.0, 0.36, 0.36)
        if i % 4 == 3:
            s.add(at + 2.5, "timpani", low if low >= 36 else low + 12, 1.0, 0.44, 0.36)
    tune = "A5/1.5 Bb5/.5 A5/1 | F5/1 D5/2 | A5/1.5 Bb5/.5 C6/1 | G5/3 | A5/1.5 Bb5/.5 A5/1 | F5/1 D5/1 F5/1 | G5/1.5 A5/.5 Bb5/1 | G5/2 E5/1 | C6/1.5 D6/.5 C6/1 | G5/1 E5/1 G5/1 | A5/1.5 G5/.5 F5/1 | D5/1 F5/1 Bb5/1 | Bb5/1.5 A5/.5 G5/1 | A5/1 F5/1 D5/1 | F5/2 Bb5/1 | A5/2 G5/.5 E5/.5"
    s.line("violin", tune, 0.70, 0.18, 0.86)
    s.line("violin", tune, 0.62, -0.10, 0.80, up=-12)
    s.line("horn", "C4/3 | D4/3 | C4/2 A3/1 | E4/3 | F4/3 | D4/3 | D4/2 Bb3/1 | C4/3 | A3/1 C4/1 F4/1 | E4/2 C4/1 | F4/2 D4/1 | Bb3/1 D4/1 F4/1 | D4/3 | F4/2 D4/1 | D4/3 | C#4/3", 0.62, 0.30, 0.76)
    return s


def thanks():
    """Bars 42 to 54: D major. The notes that were sad all the way, with the light on them; once more the old half tone, and home."""
    s = Section(42, 13, 4.6, 0.40, 3.8, (1.0, -1.0))
    for i, chord in enumerate(s.chords("D G D A | Bm G D A | D Gm D D | D")):
        if i < 11:
            s.broken("piano", chord, 38, (0, 2, 3, 4, 3, 2), 0.5, 0.46, 0.40, 1.8, 0.22)
        if i < 10:
            s.hold("pad", chord, 50, 3, 0.42, 0.40)
        if i < 4:
            s.broken("harp", chord, 50, (0, None, 2, None, 3, None), 0.5, 0.40, 0.42, 3.0, 0.4)
    s.line("piano", "A4/1.5 B4/.5 A4/1 | F#4/1 D4/2 | A4/1.5 B4/.5 D5/1 | C#5/3 | D5/1.5 C#5/.5 B4/1 | B4/1 G4/1 B4/1 | A4/2 F#4/1 | E4/3 | A4/1.5 B4/.5 A4/1 | G4/1 Bb4/1 D5/1 | A4/1.5 Bb4/.5 A4/1 | F#4/1 D4/2 | -/3", 0.98, 0.08, 0.60)
    s.line("cello", "F#3/3 | B3/2 G3/1 | F#3/2 A3/1 | E3/3 | F#3/2 B3/1 | D4/3 | A3/3 | C#4/2 A3/1 | D4/3 | D4/3 | -/3 | -/3 | -/3", 0.52, -0.15, 0.6)
    for at, key in ((5, "D6"), (11, "E6"), (17, "B5"), (23, "A5"), (29, "D6")):
        s.add(at, "glass", pitch(key), 4, 0.32, 0.40, 0.4 if at % 2 else -0.4)
    for off, key in ((0, "D2"), (1, "A2"), (2, "D3")):
        s.add(33 + off, "piano", pitch(key), 3.0 - off * 0.5, 0.36, 0.6, -0.2)
    # The last chord, one note after the other, from below.
    for i, key in enumerate(("D2", "A2", "D3", "F#3", "A3", "D4")):
        s.add(36 + 0.16 * i, "piano", pitch(key), 6.0, 0.46 - 0.02 * i, 0.72, -0.2 + 0.08 * i)
    s.add(37.2, "glass", pitch("F#5"), 5, 0.30, 0.42, 0.3)
    s.add(37.9, "glass", pitch("D6"), 5, 0.28, 0.40, -0.3)
    return s


def build(sections, notes):
    size = int((when(BARS * 3) + TAIL) * SR)
    out = np.zeros((size, 2))
    rng = np.random.default_rng(20261471)
    for s in sections:
        sides = [np.zeros(size), np.zeros(size)]
        for at, key, gain, pan in s.notes:
            first, sound = int(round(at * SR)), notes[key]
            sound = sound[: size - first]
            angle = (pan + 1) * 0.25 * np.pi
            sides[0][first : first + sound.size] += sound * gain * np.cos(angle)
            sides[1][first : first + sound.size] += sound * gain * np.sin(angle)
        wet = np.stack([hall(rng, side, s.room, s.wet, 3800.0) for side in sides], axis=1)
        inside = wet[int(when(s.first) * SR) : int(when(s.first + s.beats) * SR)]
        out += wet * 10 ** ((WANTED - s.quieter - level_of(inside)) / 20)
    # Only what sticks out is pressed.
    high = np.abs(out)
    knee, top = 0.62, 0.8
    out = np.where(high > knee, np.sign(out) * (knee + (top - knee) * np.tanh((high - knee) / (top - knee))), out)
    m, k = int(0.02 * SR), int(3.0 * SR)
    out[:m] *= np.linspace(0, 1, m)[:, None]
    out[-k:] *= (0.5 + 0.5 * np.cos(np.linspace(0, np.pi, k)))[:, None]
    return out


if __name__ == "__main__":
    folder = sys.argv[sys.argv.index("--to") + 1] if "--to" in sys.argv else os.path.join(synth.AUDIO, "Music")
    os.makedirs(folder, exist_ok=True)
    parts = alone(), together(), everybody(), thanks()
    keys = sorted({key for s in parts for _, key, _, _ in s.notes}, key=lambda k: (-k[2], str(k)))
    with ProcessPoolExecutor(8) as pool:
        sounds = dict(zip(keys, pool.map(play, keys, chunksize=2)))
    data = build(parts, sounds)
    write(folder, "Music_Credits", data)
    print("Music_Credits %.2f s, %d notes, %.1f LUFS, by parts %s" % (data.shape[0] / SR, len(keys), level_of(data), " ".join(
        "%.1f" % level_of(data[int(when(s.first) * SR) : int(when(s.first + s.beats) * SR)]) for s in parts)))
