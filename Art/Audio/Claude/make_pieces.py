"""The stage pieces, the title and the boss's piece, three times as long as they were: the piece everybody knows (A), then two new parts
in the same key and beat (B quieter and with other instruments, C with everything), and back. The last fight has a piece of its own.

  python make_pieces.py [name ...] [--to FOLDER]   (Blender's python, see synth.py; about three minutes for all)

Part A is made anew by its own maker (generate_supreme_audio.py, Antigravity/), to the byte as it was, and only its last second is laid
under the beginning of B. The instruments are theirs too. Every part is as long as the old piece, so a tense layer (make_music.py) still
fits over each: MusicRig takes the piece's sample modulo the layer's."""
import os
import re
import sys
import tempfile
from concurrent.futures import ProcessPoolExecutor

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [os.path.join(HERE, ".."), os.path.join(HERE, "..", "Antigravity")]

import synth
from measure import blocks, gated, read
from synth import SR, band, hall

SCALE = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}
KINDS = {"": (0, 4, 7), "m": (0, 3, 7), "7": (0, 4, 7, 10), "sus": (0, 5, 7), "5": (0, 7)}
CELLO = ((180.0, 2.2, 1.05), (450.0, 2.5, 0.9), (950.0, 2.9, 0.6))
VIOLIN = ((285.0, 2.3, 0.85), (530.0, 2.7, 1.05), (1180.0, 3.0, 0.72), (2650.0, 3.2, 0.35))
WARM = ((180.0, 2.0, 0.9), (440.0, 2.4, 0.7))


def pitch(name):
    """The number of a key on the keyboard: D4 is 62."""
    m = re.match(r"([A-G])(b|#)?(-?\d)$", name)
    return SCALE[m.group(1)] + {"b": -1, "#": 1, None: 0}[m.group(2)] + 12 * (int(m.group(3)) + 1)


def hz(key):
    return 440.0 * 2 ** ((key - 69) / 12)


def tones(symbol, low, count):
    """The notes of a chord ("Dm", "Bb", "A7", "Dsus") upward from a key."""
    m = re.match(r"([A-G][b#]?)(.*)$", symbol)
    root = pitch(m.group(1) + "0") % 12
    wanted = {(root + s) % 12 for s in KINDS[m.group(2)]}
    return [k for k in range(low, low + 60) if k % 12 in wanted][:count]


def bass(symbol, low):
    root = pitch(re.match(r"[A-G][b#]?", symbol).group(0) + "0") % 12
    return next(k for k in range(low, low + 12) if k % 12 == root)


def play(key):
    """One note of one instrument (runs in a process of its own)."""
    import generate_coast_shanty as shanty
    import generate_supreme_audio as old
    kind, args = key[0], key[1:]
    if kind == "piano":
        out = old.synth_felt_piano_note(hz(args[0]), args[1], args[2])
    elif kind in ("cello", "violin", "pad", "spic"):
        shape, vibrato, attack, release, bright = {
            "cello": (CELLO, 0.0105, 0.06, 0.2, 1.05), "violin": (VIOLIN, 0.011, 0.055, 0.17, 1.15),
            "pad": (WARM, 0.005, 0.55, 0.7, 0.75), "spic": (CELLO, 0.0, 0.014, 0.06, 1.2)}[kind]
        out = old.synth_bowed_string_note(hz(args[0]), dur=args[1], velocity=args[2], formants=shape, vibrato_hz=5.3, vibrato_depth=vibrato, attack_s=attack, release_s=release, bright=bright)
    elif kind == "harp":
        out = old.synth_harp_pluck(hz(args[0]), args[1], args[2])
    elif kind == "glass":
        out = old.synth_glass_chime(hz(args[0]), args[1], args[2], celesta=False)
    elif kind == "celesta":
        out = old.synth_glass_chime(hz(args[0]), args[1], args[2], celesta=True)
    elif kind == "horn":
        out = old.synth_brass_note(hz(args[0]), args[1], args[2], staccato=False)
    elif kind == "stab":
        out = old.synth_brass_note(hz(args[0]), args[1], args[2], staccato=True)
    elif kind == "timpani":
        out = old.synth_timpani(hz(args[0]), args[2], seed=args[0])
    elif kind == "anvil":
        out = old.synth_anvil_click(float(args[0]), args[2], seed=args[0])
    elif kind == "choir":
        out = old.synth_choir_pad(tuple(hz(k) for k in args[0]), dur=args[1], velocity=args[2], vowel_start=(340.0, 780.0), vowel_end=(560.0, 1120.0))
    elif kind == "squeeze":
        out = shanty.synth_concertina_chord(tuple(hz(k) for k in args[0]), dur=args[1], velocity=args[2], attack_s=0.05, release_s=0.14)
    elif kind == "deck":
        out = shanty.synth_bodhran(accent=args[2] > 0.5, seed=args[0])
    return np.asarray(out, dtype=np.float64)


class Part:
    """The notes of one part. All times in beats from its own start."""

    def __init__(self, beat, beats, wet=0.32, room=2.4, quieter=0.0):
        self.beat, self.beats, self.wet, self.room, self.quieter = beat, beats, wet, room, quieter
        self.notes = []
        self.extra = None

    def add(self, at, kind, key, long, loud, gain, pan=0.0):
        self.notes.append((at * self.beat, (kind, key, round(long * self.beat, 4), round(loud, 2)), gain, pan))

    def line(self, kind, text, gain, pan=0.0, loud=0.84, up=0, tie=0.97, at=0.0):
        """A tune: "A4/1.5 Bb4/.5 -/1": note and beats; - is a rest. Longer notes speak a little louder."""
        for word in text.replace("|", " ").split():
            name, long = word.split("/")
            long = float(long)
            if name != "-":
                self.add(at, kind, pitch(name) + up, long * tie, min(0.98, loud + 0.02 * min(long, 3)), gain, pan)
            at += long
        assert abs(at - self.beats) < 1e-6, "the tune has %s beats, the part %s" % (at, self.beats)

    def chords(self, names):
        """(start, symbol, beats) for each chord; names holds one for every stretch of the same length."""
        names = names.split()
        each = self.beats / len(names)
        return [(i * each, name, each) for i, name in enumerate(names)]

    def broken(self, kind, chord, low, order, step, gain, loud=0.55, long=2.4, spread=0.3):
        """A chord one note after the other: order holds the places in the chord, None is a rest."""
        at, name, each = chord
        keys = tones(name, low, 8)
        for i in range(int(round(each / step))):
            place = order[i % len(order)]
            if place is not None:
                pan = -spread + 2 * spread * (i % len(order)) / max(1, len(order) - 1)
                self.add(at + i * step, kind, keys[place], long, loud * (1.12 if i % len(order) == 0 else 1.0), gain, pan)

    def drum(self, kind, hits, every, gain, key, pan=0.0):
        """hits: (beat, strength) within a stretch of every beats."""
        for k in range(int(self.beats / every)):
            for at, loud in hits:
                self.add(k * every + at, kind, key, 1.0, loud, gain, pan)


# ---- The stages ------------------------------------------------------------------------------------------------------------------


def awakening():
    b, c = Part(1.0, 32, 0.45, 4.5, 3.0), Part(1.0, 32, 0.45, 4.5, 2.0)
    for chord in b.chords("Dm Bb F C Gm Dm Bb A"):
        b.broken("harp", chord, 45, (0, 2, 3, 2), 1.0, 0.55, 0.5, 3.0)
        b.add(chord[0], "pad", bass(chord[1], 36), 3.9, 0.45, 0.5, -0.15)
    b.line("cello", "A3/3 Bb3/1 | Bb3/2 F3/2 | A3/3 G3/1 | E3/4 | G3/2 Bb3/2 | A3/3 F3/1 | D3/4 | E3/2 C#3/2", 0.72, 0.12, 0.7)
    for at, key in ((7, "F5"), (15, "G5"), (23, "A5"), (30, "E5")):
        b.add(at, "glass", pitch(key), 4.2, 0.4, 0.5, 0.4 if at % 2 else -0.4)
    for chord in c.chords("Dm Gm C F Bb Gm Asus A"):
        c.add(chord[0], "choir", tuple(tones(chord[1], 50, 3)), 4.0, 0.55, 0.8)
        c.add(chord[0], "piano", bass(chord[1], 34), 3.6, 0.6, 0.75, -0.2)
        c.broken("piano", chord, 50, (None, 1, 2, 1), 1.0, 0.45, 0.4, 2.0, 0.2)
    c.line("piano", "A4/2 Bb4/2 | Bb4/1 A4/1 G4/2 | E4/2 G4/2 | F4/3 C5/1 | D5/2 Bb4/2 | Bb4/2 A4/1 G4/1 | A4/2 D4/2 | C#4/2 E4/2", 0.95, 0.1, 0.68)
    c.line("glass", "-/3 A5/5 -/4 G5/4 -/4 D5/4 -/4 A5/4", 0.45, -0.35, 0.36)

    def drone(t):
        """The low tone below everything goes on through all three parts, in step with the one in A."""
        breath = 2 * np.pi * 2.0 / 32.0 * t
        f = [round(hz(pitch(n)) * 32) / 32 for n in ("D1", "D2", "A1")]
        sub = 0.44 * np.sin(2 * np.pi * f[0] * t) + 0.30 * np.sin(2 * np.pi * f[1] * t) + 0.20 * np.sin(2 * np.pi * f[2] * t + 0.4)
        return [sub * (0.78 + 0.22 * np.sin(breath + p)) for p in (0.0, 1.1)]
    b.extra = c.extra = (drone, ("D2",), 0.75)
    return "Music_Awakening", 1411200, (b, c), 2.0


def snow():
    b, c = Part(60 / 64, 32, 0.42, 4.0, 1.0), Part(60 / 64, 32, 0.38, 3.6, 0.0)
    for chord in b.chords("A E F#m D Bm F#m D C#"):
        for i, key in enumerate(tones(chord[1], 45, 3)):
            b.add(chord[0], "pad", key, 3.95, 0.5, 0.52, (-0.35, 0.0, 0.35)[i])
        b.add(chord[0], "piano", bass(chord[1], 33), 3.5, 0.55, 0.6, -0.25)
    b.line("piano", "E5/2 C#5/1 E5/1 | B4/3 G#4/1 | A4/2 C#5/2 | D5/3 A4/1 | D5/1.5 C#5/.5 B4/2 | C#5/3 A4/1 | F#4/2 A4/2 | G#4/2 F4/2", 1.0, 0.15, 0.68)
    for chord in c.chords("F#m D Bm E A D Bm C#"):
        c.broken("piano", chord, 42, (0, 2, 3, 4, 5, 4, 3, 2), 0.5, 0.62, 0.5, 1.4, 0.35)
        c.add(chord[0], "choir", tuple(tones(chord[1], 54, 3)), 4.0, 0.28, 0.5)
        c.add(chord[0], "pad", bass(chord[1], 30), 3.9, 0.5, 0.5, -0.1)
    c.line("cello", "C#4/1.5 D4/.5 C#4/1 A3/1 | F#3/3 A3/1 | B3/2 D4/1 C#4/1 | B3/3 E4/1 | C#4/2 E4/2 | D4/1.5 C#4/.5 A3/2 | B3/2 F#3/1 B3/1 | G#3/2 F3/2", 0.8, 0.14, 0.78)
    return "Music_Snow", 1323000, (b, c), 0.8


def fire():
    b, c = Part(60 / 128, 64, 0.32, 2.4, 2.0), Part(60 / 128, 64, 0.26, 1.8, 0.0)
    for chord in b.chords("Dm Eb Dm Gm Bb Cm Eb A"):
        low = bass(chord[1], 33)
        for i in range(8):
            b.add(chord[0] + i, "spic", low + (12 if i % 4 == 3 else 0), 0.42, 0.7 if i % 4 == 0 else 0.55, 0.8, -0.2)
        for i, key in enumerate(tones(chord[1], 50, 3)):
            b.add(chord[0], "pad", key, 7.8, 0.42, 0.42, (-0.3, 0.3, 0.0)[i])
    b.line("horn", "D3/6 Eb3/2 | Eb3/6 F3/2 | D3/8 | G3/5 F3/1 Eb3/2 | Bb3/6 A3/2 | C4/4 Bb3/2 G3/2 | Eb3/6 D3/2 | C#3/4 E3/4", 0.85, 0.2, 0.82)
    b.drum("timpani", ((0, 0.7), (2.5, 0.4), (4, 0.6), (7, 0.35), (7.5, 0.45)), 8, 0.7, pitch("D2"))
    b.drum("anvil", ((1, 0.4), (3, 0.5)), 4, 0.7, 2640, 0.35)
    b.drum("anvil", ((3.5, 0.28), (6.25, 0.24)), 8, 0.6, 3400, -0.35)
    scale = [2, 3, 5, 7, 9, 10, 12]
    for at, name, each in c.chords("D D Eb D Bb Bb A A G G F F Eb Eb A A"):
        low = bass(name, 33)
        steps = [k for k in range(low, low + 14) if k % 12 in {s % 12 for s in (2, 3, 5, 7, 9, 10, 0)}]
        for i, place in enumerate((0, 0, 4, 0, 1, 0, 2, 4)):
            c.add(at + i * 0.5, "spic", steps[place], 0.42, 0.9 if i % 4 == 0 else 0.7, 0.92, -0.2)
        for off in (0, 1.5, 3.0):
            c.add(at + off, "stab", low + 12, 0.5, 0.8, 0.5, 0.3)
            c.add(at + off, "stab", low + 19, 0.5, 0.75, 0.42, 0.38)
    c.line("violin", "A4/1.5 Bb4/.5 A4/1 F4/1 | D4/2 F4/1 A4/1 | Bb4/2 G4/2 | A4/4 | D5/1.5 C5/.5 Bb4/2 | F4/2 Bb4/2 | A4/2 E4/1 G4/1 | C#4/4 | Bb4/1.5 A4/.5 G4/2 | D4/2 G4/2 | A4/1.5 G4/.5 F4/2 | C4/2 F4/2 | G4/1.5 F4/.5 Eb4/2 | Bb3/2 Eb4/2 | E4/2 C#4/2 | A3/2 C#4/1 E4/1", 0.85, 0.15, 0.88)
    c.drum("timpani", ((0, 0.75), (1.5, 0.45), (3, 0.55)), 4, 0.68, pitch("D2"))
    c.drum("anvil", ((1, 0.42), (2.5, 0.3), (3, 0.46), (3.75, 0.26)), 4, 0.62, 2420, 0.34)
    return "Music_Fire", 1323000, (b, c), 0.5


def grass():
    b, c = Part(0.6, 48, 0.36, 2.8, 1.0), Part(0.6, 48, 0.32, 2.4, 0.0)
    for chord in b.chords("Gm Gm C C Bb F Gm Gm F F C C Bb F D D"):
        b.broken("harp", chord, 43, (0, 2, 3, 4, 3, 2), 0.5, 0.72, 0.62, 3.5, 0.35)
    b.line("cello", "G3/2 A3/1 | Bb3/3 | C4/2 G3/1 | E3/3 | F3/2 D3/1 | C4/2 A3/1 | G3/1 A3/1 Bb3/1 | D4/3 | C4/2 A3/1 | F3/3 | G3/2 C4/1 | E4/3 | D4/2 Bb3/1 | A3/2 C4/1 | A3/3 | F#3/3", 0.8, -0.1, 0.72)
    for at, key in ((5, "D6"), (11, "G5"), (23, "D6"), (35, "E6"), (45, "A5")):
        b.add(at, "glass", pitch(key), 5, 0.36, 0.5, 0.42 if at % 2 else -0.42)
    for chord in c.chords("Gm F C Gm Bb F C D Gm C F Bb Gm C D Gm"):
        c.broken("harp", chord, 43, (0, 2, 4, 3, 5, 4), 0.5, 0.7, 0.62, 3.0, 0.35)
        for i, key in enumerate(tones(chord[1], 50, 2)):
            c.add(chord[0], "pad", key, 2.95, 0.48, 0.5, (-0.3, -0.05)[i])
    c.line("violin", "D5/1.5 E5/1.5 | F5/1 E5/1 C5/1 | E5/2 G5/1 | D5/3 | F5/1.5 D5/1.5 | C5/2 A4/1 | G4/1 C5/1 E5/1 | D5/3 | G5/1.5 F5/1.5 | E5/2 C5/1 | A4/1 C5/1 F5/1 | D5/3 | D5/1.5 E5/1.5 | C5/1.5 G4/1.5 | A4/2 F#4/1 | G4/3", 0.85, 0.16, 0.82)
    c.drum("deck", ((0, 0.7), (1.5, 0.3), (2, 0.3)), 3, 0.42, 11, -0.05)
    return "Music_Grass", 1270080, (b, c), 0.5


def coast():
    b, c = Part(0.2, 144, 0.36, 2.8, 1.5), Part(0.2, 144, 0.28, 1.8, 0.0)
    for chord in b.chords("Dm F C Dm G Dm F C G Am Dm Am"):
        b.add(chord[0], "squeeze", tuple(tones(chord[1], 50, 3)), 11.5, 0.42, 0.62, -0.25)
        b.broken("harp", chord, 50, (0, 1, 2, 3, 4, 3), 1.0, 0.6, 0.58, 8.0, 0.35)
        b.add(chord[0], "cello", bass(chord[1], 36), 11.0, 0.55, 0.6, -0.1)
    b.line("horn", "A3/6 D4/6 | C4/6 A3/3 F3/3 | G3/9 E3/3 | D3/12 | B3/6 D4/6 | A3/9 F3/3 | C4/6 F4/6 | E4/9 C4/3 | D4/6 B3/6 | C4/6 A3/6 | D4/12 | E3/6 A3/6", 0.75, 0.2, 0.74)
    b.drum("deck", ((0, 0.7), (3, 0.3)), 6, 0.5, 29)
    for at, name, each in c.chords("Dm Dm C C Dm F G Am Dm Dm C C F G Am Dm F C G Dm F C Am Am"):
        low, high = bass(name, 33), tuple(tones(name, 50, 3))
        c.add(at, "cello", low, 2.2, 0.86, 0.9, -0.2)
        c.add(at + 3, "cello", low + 7, 2.0, 0.78, 0.82, -0.2)
        c.add(at + 1, "squeeze", high, 1.8, 0.6, 0.7, -0.32)
        c.add(at + 4, "squeeze", high, 1.8, 0.55, 0.68, -0.28)
        c.broken("harp", (at, name, each), 55, (0, 2, 3, 4, 3, 2), 1.0, 0.36, 0.55, 5.0, 0.3)
    tune = "D5/1 A4/1 F4/1 D4/1 F4/1 A4/1 | D5/2 E5/1 F5/2 D5/1 | E5/1 C5/1 G4/1 E4/1 G4/1 C5/1 | E5/2 D5/1 C5/2 G4/1 | D5/1 A4/1 F4/1 A4/1 D5/1 F5/1 | A5/2 G5/1 F5/2 C5/1 | D5/1 B4/1 G4/1 B4/1 D5/1 G5/1 | E5/3 A4/3 |"
    tune += "D5/1 A4/1 F4/1 D4/1 F4/1 A4/1 | D5/1 C5/1 A4/1 D5/2 A4/1 | G4/1 C5/1 E5/1 G5/2 E5/1 | D5/1 C5/1 G4/1 E4/2 G4/1 | A4/1 C5/1 F5/1 A5/2 F5/1 | G5/2 D5/1 B4/2 D5/1 | C5/1 E5/1 A5/1 E5/1 C5/1 A4/1 | D5/4 -/2 |"
    tune += "F5/3 A5/3 | G5/3 E5/3 | D5/3 G5/3 | F5/4 D5/2 | C5/3 F5/3 | E5/3 C5/3 | A4/3 C5/3 | E5/3 A4/3"
    c.line("violin", tune, 0.85, 0.16, 0.84)
    c.line("horn", "-/96 F3/6 G3/6 B3/6 A3/6 | C4/6 G3/6 A3/12", 0.7, 0.3, 0.76)
    c.drum("deck", ((0, 0.8), (2, 0.3), (3, 0.8), (5, 0.3)), 6, 0.62, 11)
    return "Music_Coast", 1270080, (b, c), 0.4


def dusk():
    b, c = Part(60 / 72, 32, 0.42, 3.8, 1.0), Part(60 / 72, 32, 0.4, 3.4, 0.0)
    for chord in b.chords("Cm Ab Eb Bb Fm Cm Ab G"):
        b.add(chord[0], "choir", tuple(tones(chord[1], 48, 3)), 4.0, 0.32, 0.6)
        b.broken("piano", chord, 36, (0, 2, 3, 2), 1.0, 0.68, 0.48, 1.8, 0.3)
    b.line("piano", "G4/2 Eb4/2 | C5/3 Ab4/1 | G4/2 Bb4/2 | F4/4 | Ab4/2 C5/2 | G4/3 Eb4/1 | Eb4/2 C4/2 | D4/2 B3/2", 0.98, 0.12, 0.66)
    for at, key in ((3, "G5"), (7, "Eb5"), (14, "D6"), (22, "C6"), (29, "G5")):
        b.add(at, "celesta", pitch(key), 3.5, 0.5, 0.55, 0.4 if at % 2 else -0.4)
    for chord in c.chords("Cm Fm Bb Eb Ab Fm G G"):
        c.broken("celesta", chord, 67, (0, 2, 1, 3, 2, 4, 3, 1), 0.5, 0.46, 0.5, 2.6, 0.4)
        for i, key in enumerate(tones(chord[1], 40, 2)):
            c.add(chord[0], "pad", key, 3.9, 0.5, 0.6, (-0.2, 0.2)[i])
    c.line("cello", "G3/1.5 Ab3/.5 G3/1 Eb3/1 | C4/3 Ab3/1 | D4/2 Bb3/2 | G3/3 Bb3/1 | C4/1.5 Bb3/.5 Ab3/2 | F3/2 Ab3/2 | G3/3 D3/1 | B3/2 G3/2", 0.85, 0.05, 0.76)
    return "Music_Dusk", 1176000, (b, c), 0.8


# ---- The fights --------------------------------------------------------------------------------------------------------------------


def engine(part, chord, loud, gain, stabs, accents=(0, 3, 6)):
    """Low strings in eighths, three and three and two, and brass on the same beats."""
    at, name, each = chord
    low = bass(name, 31)
    keys = [k for k in tones(name, low, 5)]
    for i in range(int(each * 2)):
        s = i % 8
        part.add(at + i * 0.5, "spic", keys[0] if s in (0, 1, 3, 6) else keys[1] if s in (2, 5) else keys[2], 0.38, loud * (1.0 if s in accents else 0.76), gain, -0.24)
    for k in range(int(each / 4)):
        for off in stabs:
            part.add(at + 4 * k + off, "stab", keys[0] + 12, 0.55, 0.9, 0.66, 0.28)
            part.add(at + 4 * k + off, "stab", keys[0] + 19, 0.55, 0.88, 0.58, 0.38)


BOSS_BEAT = 1282909 / synth.SR / 64


def boss():
    b, c = Part(BOSS_BEAT, 64, 0.34, 2.6, 2.0), Part(BOSS_BEAT, 64, 0.28, 2.0, 0.0)
    for chord in b.chords("Cm Ab Fm G Cm Db G G"):
        low = bass(chord[1], 31)
        for k in range(2):
            for off, loud in ((0, 0.85), (1.5, 0.7), (3, 0.75), (3.5, 0.6)):
                b.add(chord[0] + 4 * k + off, "spic", low, 0.5, loud, 0.95, -0.22)
                b.add(chord[0] + 4 * k + off, "spic", low + 12, 0.4, loud * 0.8, 0.5, -0.1)
        b.add(chord[0], "choir", tuple(tones(chord[1], 48, 3)), 7.8, 0.55, 0.75)
    b.line("horn", "G3/5 Ab3/1 G3/2 | Eb3/4 C3/4 | C4/5 Db4/1 C4/2 | B3/4 D3/4 | Eb4/5 D4/1 C4/2 | Db4/4 Ab3/4 | D4/5 Eb4/1 D4/2 | B3/4 G3/4", 0.9, 0.22, 0.86)
    b.drum("timpani", ((0, 0.85), (1.5, 0.5), (3, 0.6), (4, 0.7), (6.5, 0.5), (7, 0.6), (7.5, 0.7)), 8, 0.7, pitch("C2"))
    for chord in c.chords("Cm Cm Fm Fm Bb Bb Eb G Cm Ab Fm G Ab Fm G G"):
        engine(c, chord, 0.92, 0.88, (0, 1.5, 3))
    c.line("violin", "C5/1.5 D5/.5 Eb5/2 | G5/3 Eb5/1 | F5/1.5 Eb5/.5 C5/2 | Ab5/3 F5/1 | D5/1.5 Eb5/.5 F5/2 | Bb5/3 F5/1 | G5/2 Eb5/2 | D5/2 B4/2 | G5/1.5 Ab5/.5 G5/1 Eb5/1 | C5/2 Eb5/2 | F5/1.5 G5/.5 Ab5/2 | G5/2 D5/2 | C6/2 Ab5/2 | F5/2 C5/2 | B4/1 D5/1 G5/2 | F5/2 D5/1 B4/1", 0.85, 0.15, 0.9)
    c.drum("timpani", ((0, 0.92), (1.5, 0.62), (2.5, 0.66), (3, 0.72)), 4, 0.66, pitch("C2"))
    return "Music_Boss", 1282909, (b, c), 0.4


def last_fight():
    """The old capital: the same beat and key as every boss before, but voices instead of brass, and the piano from the very beginning."""
    a, b, c = Part(BOSS_BEAT, 64, 0.4, 3.4, 1.5), Part(BOSS_BEAT, 64, 0.36, 3.0, 0.7), Part(BOSS_BEAT, 64, 0.3, 2.4, 0.0)
    for chord in a.chords("Cm Ab Fm G Cm Ab Db G"):
        a.add(chord[0], "choir", tuple(tones(chord[1], 48, 4)), 7.9, 0.6, 0.85)
        low = bass(chord[1], 31)
        for i in range(16):
            a.add(chord[0] + i * 0.5, "spic", low + (0, 0, 7, 0, 12, 0, 7, 0)[i % 8], 0.38, 0.8 if i % 8 in (0, 3, 6) else 0.6, 0.7, -0.24)
    motif = "G4/1.5 Ab4/.5 G4/1 Eb4/1 C4/4 | C5/1.5 Bb4/.5 Ab4/2 Eb4/4 | Ab4/1.5 G4/.5 F4/2 C4/4 | D4/2 F4/2 G4/4 | G4/1.5 Ab4/.5 G4/1 Eb4/1 C5/4 | Eb5/2 C5/2 Ab4/4 | F4/2 Ab4/2 Db5/4 | B4/2 D5/2 G4/4"
    a.line("piano", motif, 1.1, 0.12, 0.86)
    a.line("piano", motif, 0.7, -0.12, 0.7, up=-12)
    a.drum("timpani", ((0, 0.8), (3, 0.5), (4, 0.6), (7, 0.55), (7.5, 0.6)), 8, 0.7, pitch("C2"))
    for chord in b.chords("Cm Bb Ab G Cm Bb Fm G Ab Ab Eb Eb Fm Fm G G"):
        engine(b, chord, 0.85, 0.8, ())
        b.add(chord[0], "choir", tuple(tones(chord[1], 55, 3)), 3.9, 0.5, 0.6)
    b.line("horn", "C4/2 Eb4/2 | D4/2 F4/2 | Eb4/2 C4/2 | D4/2 B3/2 | G4/2 Eb4/2 | F4/2 D4/2 | Ab4/2 F4/2 | G4/4 | C5/3 Bb4/1 | Ab4/4 | G4/3 Bb4/1 | Eb4/4 | Ab4/2 G4/2 | F4/4 | G4/2 B4/2 | D5/4", 0.95, 0.2, 0.88)
    b.drum("timpani", ((0, 0.85), (2, 0.55), (3, 0.6)), 4, 0.66, pitch("C2"))
    for chord in c.chords("Cm Ab Fm G Cm Ab Fm G Db Ab Fm G Cm Ab Fm G"):
        engine(c, chord, 0.92, 0.85, (0, 1.5, 3))
        c.add(chord[0], "choir", tuple(tones(chord[1], 55, 3)), 3.9, 0.6, 0.72)
    c.line("violin", "G5/1.5 Ab5/.5 G5/1 Eb5/1 | C5/2 Eb5/2 | F5/1.5 Ab5/.5 C6/2 | B5/2 G5/2 | G5/1.5 Ab5/.5 G5/1 C6/1 | Eb6/3 C6/1 | Ab5/2 F5/2 | D5/2 G5/2 | F5/1.5 Ab5/.5 Db6/2 | C6/2 Ab5/2 | C6/1 Ab5/1 F5/2 | G5/4 | G5/1.5 Ab5/.5 G5/1 Eb5/1 | C5/4 | F5/2 Ab5/2 | B5/2 D5/2", 0.82, 0.15, 0.92)
    c.line("piano", "G4/1.5 Ab4/.5 G4/1 Eb4/1 C4/4 -/8 G4/1.5 Ab4/.5 G4/1 C5/1 Eb5/4 -/8 F4/1.5 Ab4/.5 Db5/2 C5/4 -/8 G4/1.5 Ab4/.5 G4/1 Eb4/1 C4/4 -/8", 0.7, -0.15, 0.9)
    c.drum("timpani", ((0, 0.92), (1.5, 0.62), (3, 0.72), (3.5, 0.6)), 4, 0.66, pitch("C2"))
    return "Music_LastFight", 1282909, (a, b, c), 0.4


def title():
    b = Part(1.0, 36, 0.4, 3.6, 0.5)
    for chord in b.chords("Bb F C Dm Bb F Gm A Dm Gm Asus A"):
        b.broken("harp", chord, 45, (0, 2, 3, 4, 3, 2), 0.5, 0.62, 0.5, 3.0, 0.4)
        b.add(chord[0], "piano", bass(chord[1], 33), 2.8, 0.5, 0.6, -0.2)
    for chord in b.chords("Bb C Bb Gm Dm A"):
        b.add(chord[0], "choir", tuple(tones(chord[1], 50, 3)), 6.0, 0.3, 0.55)
    b.line("cello", "D4/2 F4/1 | C4/3 | E4/2 G4/1 | F4/2 A3/1 | Bb3/2 D4/1 | A3/3 | Bb3/1 A3/1 G3/1 | E3/3 | A3/1.5 Bb3/1.5 | G3/1.5 D3/1.5 | D4/3 | C#4/3", 0.7, 0.1, 0.66)
    b.line("piano", "-/5 A5/1 -/5 E5/1 -/5 D5/1 -/5 A5/1 -/5 F5/1 -/5 E5/1", 0.5, 0.35, 0.45)

    def wind(t):
        rng = np.random.default_rng(4242)
        sway = 0.62 + 0.38 * np.sin(2 * np.pi * t / 18.0 - 0.4)
        return [band(rng, t.size, 220, 620) * sway for _ in range(2)]
    b.extra = (wind, None, 0.012)
    return "Music_Title", 1587600, (b,), 1.5


SONGS = {"awakening": awakening, "snow": snow, "fire": fire, "grass": grass, "coast": coast, "dusk": dusk, "boss": boss, "last_fight": last_fight, "title": title}


# ---- Putting them together ------------------------------------------------------------------------------------------------------------


def first_part(name):
    """Part A, made by its own maker, or read back if it was made before in this folder."""
    folder = os.path.join(tempfile.gettempdir(), "echo-loops")
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, "Music_" + name.capitalize() + ".wav")
    if not os.path.exists(path):
        if name == "title":
            import generate_wave4c_audio as maker
            maker.MUSIC_DIR = folder
            maker.compose_title_theme()
        elif name == "coast":
            import generate_coast_shanty as maker
            maker.OUT_PATH = path
            maker.compose_maritime_shanty()
        else:
            import generate_supreme_audio as maker
            maker.MUSIC_DIR = folder
            getattr(maker, "compose_" + name)()
    return name, read(path)[0]


def lay(target, sound, first):
    """Onto a circle: what is longer than the piece goes on at its start."""
    np.add.at(target, (first + np.arange(sound.size)) % target.size, sound)


def level_of(x):
    return gated(blocks(x, SR))


def build(name, loop, notes):
    title_, size, parts, blend = SONGS[name]()
    count = len(parts) + (0 if loop is None else 1)
    total = size * count
    out = np.zeros((total, 2))
    wanted = -13.0
    start = 0
    if loop is not None:
        assert loop.shape[0] == size
        out[:size] += loop
        wanted = level_of(loop)
        # What still rings when A ends: its own beginning once more, gone in a moment.
        m = int(blend * SR)
        fade = np.linspace(1, 0, m) if parts[0].extra else np.linspace(1, 0, m) ** 3
        out[size : size + m] += loop[:m] * fade[:, None]
        # And A's last moment under the end of the whole piece: its first sample follows its own last one, or there is a click.
        lead = int((blend if parts[-1].extra else 0.06) * SR)
        out[-lead:] += loop[-lead:] * np.linspace(0, 1, lead)[:, None]
        start = 1
    rng = np.random.default_rng(20261401)
    for i, part in enumerate(parts):
        first = (start + i) * size
        sides = [np.zeros(total), np.zeros(total)]
        for at, key, gain, pan in part.notes:
            angle = (pan + 1) * 0.25 * np.pi
            where = first + int(round(at * SR))
            lay(sides[0], notes[key] * gain * np.cos(angle), where)
            lay(sides[1], notes[key] * gain * np.sin(angle), where)
        wet = np.stack([hall(rng, s, part.room, part.wet, 3800.0, circle=True) for s in sides], axis=1)
        inside = wet[first : first + size]
        wet *= 10 ** ((wanted - part.quieter - level_of(inside)) / 20)
        out += wet
        if part.extra:
            maker, probe, loud = part.extra
            t = np.arange(size) / SR
            under = np.stack(maker(t), axis=1)
            if probe:
                # As loud as in A: weighed at its strongest tone.
                f = round(hz(pitch(probe[0])) * size / SR) * SR / size
                weigh = lambda x: np.abs(np.mean(x[:, 0] * np.exp(-2j * np.pi * f * t)))
                under *= weigh(loop) / weigh(under)
            else:
                under *= loud
            m = int(blend * SR)
            if i == 0:
                under[:m] *= np.linspace(0, 1, m)[:, None]
            if i == len(parts) - 1:
                under[-m:] *= np.linspace(1, 0, m)[:, None]
            out[first : first + size] += under
    # Only what sticks out is pressed; A stays as it was.
    high = np.abs(out)
    knee, top = 0.62, 0.8
    out = np.where(high > knee, np.sign(out) * (knee + (top - knee) * np.tanh((high - knee) / (top - knee))), out) if loop is None else np.concatenate(
        [np.clip(out[:size], -0.88, 0.88), (np.where(high > knee, np.sign(out) * (knee + (top - knee) * np.tanh((high - knee) / (top - knee))), out))[size:]])
    return title_, out


def write(folder, name, data):
    import wave
    with wave.open(os.path.join(folder, name + ".wav"), "wb") as f:
        f.setnchannels(2)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(np.round(data * 32767).astype("<i2").tobytes())


if __name__ == "__main__":
    words = sys.argv[1:]
    folder = os.path.join(synth.AUDIO, "Music")
    if "--to" in words:
        i = words.index("--to")
        folder = words[i + 1]
        words = words[:i] + words[i + 2:]
    names = words or list(SONGS)
    os.makedirs(folder, exist_ok=True)
    with ProcessPoolExecutor(12) as pool:
        loops = dict(pool.map(first_part, [n for n in names if n != "last_fight"]))
        keys = sorted({key for n in names for part in SONGS[n]()[2] for _, key, _, _ in part.notes}, key=lambda k: (-k[2], str(k)))
        notes = dict(zip(keys, pool.map(play, keys, chunksize=2)))
        print("%d notes" % len(notes))
        for title_, data in pool.map(build, names, [loops.get(n) for n in names], [{k: notes[k] for part in SONGS[n]()[2] for _, k, _, _ in part.notes} for n in names]):
            write(folder, title_, data)
            size = data.shape[0] // max(1, round(data.shape[0] / SR / 30))
            print("%-18s %6.2f s  %.1f MB  %.1f LUFS, by parts %s" % (title_, data.shape[0] / SR, data.shape[0] * 4 / 1e6, level_of(data), " ".join("%.1f" % level_of(p) for p in np.array_split(data, 2 if "Title" in title_ else 3))))
