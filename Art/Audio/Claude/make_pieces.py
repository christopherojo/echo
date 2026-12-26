"""The stage pieces, the title and the two pieces of the fights. Each has three parts of the same length (the title two): the tune everybody
knows (A), a quiet one (B), and everything together (C).

  python make_pieces.py [name ...] [--to FOLDER]   (Blender's python, see synth.py; about two minutes for all)

Written anew on 2026-12-26 for instruments.py: keys, beats, tunes and lengths are the ones from before, but nothing sings, slides or sways
any more. Felt piano, harp, lute, bowls and wood carry the tunes; low strings hold; there is room between the notes.
Every part is as long as the old piece was, so a tense layer (make_music.py) fits over each: MusicRig takes the piece's sample modulo the
layer's. Nobody listened while mixing: each voice of a part has a loudness against its tune in LU (Part.levels), and is brought to it."""
import os
import re
import sys
from concurrent.futures import ProcessPoolExecutor

import numpy as np

import synth
from instruments import hz, play
from measure import blocks, gated
from synth import SR, band, hall

SCALE = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}
KINDS = {"": (0, 4, 7), "m": (0, 3, 7), "7": (0, 4, 7, 10), "sus": (0, 5, 7), "5": (0, 7)}


def pitch(name):
    """The number of a key on the keyboard: D4 is 62."""
    m = re.match(r"([A-G])(b|#)?(-?\d)$", name)
    return SCALE[m.group(1)] + {"b": -1, "#": 1, None: 0}[m.group(2)] + 12 * (int(m.group(3)) + 1)


def tones(symbol, low, count):
    """The notes of a chord ("Dm", "Bb", "A7", "Dsus") upward from a key."""
    m = re.match(r"([A-G][b#]?)(.*)$", symbol)
    root = pitch(m.group(1) + "0") % 12
    wanted = {(root + s) % 12 for s in KINDS[m.group(2)]}
    return [k for k in range(low, low + 60) if k % 12 in wanted][:count]


def bass(symbol, low):
    root = pitch(re.match(r"[A-G][b#]?", symbol).group(0) + "0") % 12
    return next(k for k in range(low, low + 12) if k % 12 == root)


class Part:
    """The notes of one part, by voices. All times in beats from its own start; levels: LU of each voice against the tune (0)."""

    def __init__(self, beat, beats, room=2.4, wet=0.30, quieter=0.0, **levels):
        self.beat, self.beats, self.wet, self.room, self.quieter, self.levels = beat, beats, wet, room, quieter, levels
        self.bar = 4 if beats % 32 == 0 else 3
        self.voices = {}
        self.extra = None
        self.hand = np.random.default_rng(len(levels) * 100 + beats)

    def when(self, at):
        return at * self.beat

    def add(self, voice, at, kind, key, long, loud, pan=0.0):
        start = self.when(at)
        if kind in ("piano", "harp", "lute", "bowl", "wood") and at > 0:
            # A hand is never quite on the beat.
            start += self.hand.uniform(0.0, 0.009)
            loud *= self.hand.uniform(0.95, 1.05)
        note = (kind, key, round(self.when(at + long) - self.when(at), 2), round(min(max(loud, 0.1), 1.0) * 20) / 20)
        self.voices.setdefault(voice, []).append((start, note, loud / note[3], pan))

    def line(self, voice, kind, text, loud=0.7, pan=0.0, up=0, tie=1.15, late=0.0):
        """A tune: "A4/1.5 Bb4/.5 -/1": note and beats; - is a rest. Long notes and the first of a bar speak a little louder."""
        at = 0.0
        for word in text.replace("|", " ").split():
            name, long = word.split("/")
            long = float(long)
            if name != "-":
                self.add(voice, at + late, kind, pitch(name) + up, long * tie, loud + 0.03 * min(long, 3) + (0.04 if at % self.bar == 0 else 0), pan)
            at += long
        assert abs(at - self.beats) < 1e-6, "the tune has %s beats, the part %s" % (at, self.beats)

    def chords(self, names):
        """(start, symbol, beats) for each chord; names holds one for every stretch of the same length."""
        names = names.replace("|", " ").split()
        each = self.beats / len(names)
        return [(i * each, name, each) for i, name in enumerate(names)]

    def broken(self, voice, kind, chord, low, order, step, loud=0.5, long=2.4, spread=0.3):
        """A chord one note after the other: order holds the places in the chord, None is a rest."""
        at, name, each = chord
        keys = tones(name, low, 8)
        for i in range(int(round(each / step))):
            place = order[i % len(order)]
            if place is not None:
                pan = -spread + 2 * spread * (i % len(order)) / max(1, len(order) - 1)
                self.add(voice, at + i * step, kind, keys[place], long, loud * (1.12 if i % len(order) == 0 else 1.0), pan)

    def bars(self, voice, kind, rows, step, loud, long, pan=(-0.3, 0.3)):
        """Written out: one row of notes for every bar, step beats apart."""
        for b, row in enumerate(rows):
            for i, name in enumerate(row.split()):
                if name != "-":
                    self.add(voice, (b * len(row.split()) + i) * step, kind, pitch(name), long, loud * (1.12 if i == 0 else 0.94 if i % 2 else 1.0), np.interp(i, (0, 5), pan))

    def ground(self, voice, kind, chords, low, loud=0.5, pan=0.0, long=0.98):
        for at, name, each in chords:
            self.add(voice, at, kind, bass(name, low), each * long, loud, pan)

    def far(self, voice, kind, chords, low, count, loud=0.5):
        for at, name, each in chords:
            self.add(voice, at, kind, tuple(tones(name, low, count)), each, loud)

    def hits(self, voice, kind, key, strokes, every, pan=0.0):
        """strokes: (beat, strength) within a stretch of every beats."""
        for k in range(int(self.beats / every)):
            for at, loud in strokes:
                self.add(voice, k * every + at, kind, key, 1.0, loud, pan)


# ---- The stages ------------------------------------------------------------------------------------------------------------------


def awakening():
    """D minor, one beat a second. A piano in an empty place, a bowl that answers, a ground tone that never stops."""
    a = Part(1.0, 32, 5.5, 0.48, 2.0, bowl=-7, pad=-11, low=-9)
    b = Part(1.0, 32, 4.5, 0.42, 1.5, harp=-4, bowl=-8, low=-8)
    c = Part(1.0, 32, 4.5, 0.42, 0.0, second=-6, bowl=-9, choir=-10, low=-8)
    motif = "-/1 A4/2 Bb4/2 A4/2.5 F4/2.5 D4/3.5 E4/2 C#4/2.5 | A3/2 Bb3/2 A3/2.5 F3/2.5 D3/2.5 A4/2.5"
    a.line("tune", "piano", motif, 0.5, 0.1, tie=1.6)
    a.line("bowl", "bowl", motif, 0.35, -0.45, 12, 2.0, 0.62)
    chords = a.chords("Dm Bb Gm A Dm C Bb A")
    a.far("pad", "pad", chords, 50, 3, 0.4)
    a.ground("low", "low", chords[1::2], 36, 0.4)
    chords = b.chords("Dm Bb F C Gm Dm Bb A")
    for chord in chords:
        b.broken("harp", "harp", chord, 45, (0, 2, 3, None), 1.0, 0.45, 3.5)
    b.ground("low", "low", chords, 36, 0.45, -0.15)
    b.line("tune", "piano", "A3/3 Bb3/1 | Bb3/2 F3/2 | A3/3 G3/1 | E3/4 | G3/2 Bb3/2 | A3/3 F3/1 | D3/4 | E3/2 C#3/2", 0.5, 0.12, 12, 1.4)
    b.line("bowl", "bowl", "-/7 F5/8 G5/8 A5/7 E5/2", 0.35, -0.4)
    chords = c.chords("Dm Gm C F Bb Gm Asus A")
    c.far("choir", "choir", chords, 50, 3, 0.5)
    c.ground("low", "low", chords, 34, 0.5)
    for chord in chords:
        c.broken("second", "harp", chord, 46, (0, 2, 3, 4, 3, 2, None, None), 0.5, 0.45, 3.0, 0.35)
    c.line("tune", "piano", "A4/2 Bb4/2 | Bb4/1 A4/1 G4/2 | E4/2 G4/2 | F4/3 C5/1 | D5/2 Bb4/2 | Bb4/2 A4/1 G4/1 | A4/2 D4/2 | C#4/2 E4/2", 0.62, 0.1, tie=1.4)
    c.line("bowl", "bowl", "-/3 A5/8 G5/8 D5/8 A5/5", 0.35, -0.35)

    def drone(t):
        """The low tone below everything goes through all three parts and round the end: whole turns within a part."""
        breath = 2 * np.pi * 2.0 / 32.0 * t
        f = [round(hz(pitch(n)) * 32) / 32 for n in ("D1", "D2", "A1")]
        sub = 0.44 * np.sin(2 * np.pi * f[0] * t) + 0.30 * np.sin(2 * np.pi * f[1] * t) + 0.20 * np.sin(2 * np.pi * f[2] * t + 0.4)
        return [sub * (0.78 + 0.22 * np.sin(breath + p)) for p in (0.0, 1.1)]
    a.extra = b.extra = c.extra = (drone, -9.0)
    return "Music_Awakening", 1411200, (a, b, c)


def snow():
    """F sharp minor, 64 beats a minute: a piano by itself in a cold hall."""
    a = Part(60 / 64, 32, 4.2, 0.36, 0.5, left=-4, pad=-14)
    b = Part(60 / 64, 32, 4.4, 0.40, 1.0, low=-7, bowl=-9, pad=-13)
    c = Part(60 / 64, 32, 3.8, 0.34, 0.0, left=-4, low=-8, choir=-13)
    a.line("tune", "piano", "C#5/1.5 D5/1 C#5/1 A4/1.5 F#4/3 B4/1.5 A4/1 F#4/1.5 G#4/3 F#4/1 | C#5/1.5 E5/1.5 D5/1 C#5/2 B4/1 C#5/1 D5/1.5 C#5/1 A4/1.5 F#4/2 G#4/1 F4/1", 0.6, 0.15, tie=1.4)
    for bar, row in enumerate(("F#2 C#3 A3 - G#3 - C#3 -", "D2 A2 F#3 - C#3 - A2 -", "B1 F#2 D3 - A3 - F#3 -", "C#2 G#2 E3 - B3 - G#3 -", "F#2 C#3 A3 - F#3 - C#3 -", "G#2 E3 B3 - G#3 - E3 -", "D2 A2 F#3 - A3 - D3 -", "C#2 G#2 F#3 - - F3 G#2 -")):
        for i, name in enumerate(row.split()):
            if name != "-":
                a.add("left", bar * 4 + i * 0.5, "piano", pitch(name), 4 - i * 0.4, 0.5 - 0.02 * i, -0.25 + 0.05 * i)
    a.far("pad", "pad", a.chords("F#m Bm F#m D"), 50, 2, 0.3)
    chords = b.chords("A E F#m D Bm F#m D C#")
    b.ground("low", "low", chords, 33, 0.45, -0.15)
    b.far("pad", "pad", chords, 45, 3, 0.4)
    b.line("tune", "piano", "E5/2 C#5/1 E5/1 | B4/3 G#4/1 | A4/2 C#5/2 | D5/3 A4/1 | D5/1.5 C#5/.5 B4/2 | C#5/3 A4/1 | F#4/2 A4/2 | G#4/2 F4/2", 0.55, 0.15, tie=1.4)
    b.line("bowl", "bowl", "-/3 E5/8 F#5/8 C#5/8 G#5/5", 0.35, -0.4)
    chords = c.chords("F#m D Bm E A D Bm C#")
    for chord in chords:
        c.broken("left", "harp", chord, 42, (0, 2, 3, 4, 5, 4, 3, 2), 0.5, 0.5, 2.6, 0.35)
    c.far("choir", "choir", chords, 50, 3, 0.4)
    c.ground("low", "low", chords, 30, 0.5, -0.1)
    c.line("tune", "piano", "C#4/1.5 D4/.5 C#4/1 A3/1 | F#3/3 A3/1 | B3/2 D4/1 C#4/1 | B3/3 E4/1 | C#4/2 E4/2 | D4/1.5 C#4/.5 A3/2 | B3/2 F#3/1 B3/1 | G#3/2 F3/2", 0.68, 0.14, 12, 1.35)
    return "Music_Snow", 1323000, (a, b, c)


def fire():
    """D phrygian, 128 beats a minute: short low strings, great drums and dull iron; the piano hammers the tune in octaves."""
    beat = 60 / 128
    a = Part(beat, 64, 1.6, 0.20, 0.5, octave=-5, engine=-3, drum=-5, iron=-11)
    b = Part(beat, 64, 2.4, 0.28, 2.0, engine=-5, low=-7, drum=-7, iron=-12)
    c = Part(beat, 64, 1.6, 0.20, 0.0, octave=-4, engine=-3, weight=-5, drum=-4, iron=-11)
    rows = ("D2 D2 A2 D2 Eb2 D2 F2 D2 | D2 D2 A2 D2 G2 F2 Eb2 D2 | Eb2 Eb2 Bb2 Eb2 F2 Eb2 G2 Eb2 | A1 A1 E2 A1 Bb1 A1 C#2 E2 | D2 D2 A2 D2 Eb2 D2 F2 A2 | G2 G2 D3 G2 Ab2 G2 F2 D2 | Bb1 Bb1 F2 Bb1 C2 Bb1 D2 F2 | A1 A1 E2 A1 G2 F2 E2 C#2 |"
            "D2 A2 D2 F2 Eb2 Bb2 D2 A2 | D2 A2 F2 D2 G2 F2 Eb2 D2 | C2 G2 C2 Eb2 F2 Eb2 D2 C2 | Bb1 F2 Bb1 D2 Eb2 D2 C2 Bb1 | G2 D3 G2 Bb2 A2 G2 F2 Eb2 | F2 C3 F2 A2 G2 F2 Eb2 D2 | Eb2 Bb2 Eb2 G2 F2 Eb2 D2 C2 | A1 E2 A2 E2 Bb2 A2 G2 E2").split("|")
    for bar, row in enumerate(rows):
        for i, name in enumerate(row.split()):
            loud = 0.85 if i in (0, 4) else 0.7 if i in (2, 6) else 0.6
            a.add("engine", bar * 4 + i * 0.5, "stroke", pitch(name), 0.42, loud, -0.2)
            if (i == 6 and bar % 2 == 0) or (i == 3 and bar % 2):
                a.add("engine", bar * 4 + i * 0.5 + 0.25, "stroke", pitch(name), 0.2, loud * 0.85, -0.16)
    tune = "-/8 A3/1.5 Bb3/.5 A3/1 F3/1 | D3/1.5 Eb3/.5 E3/2 | A3/1.5 Bb3/.5 A3/1 F3/1 | G3/1.5 F3/.5 Eb3/1 D3/1 | Bb3/1.5 A3/.5 F3/2 | E3/2.5 C#3/1.5 | D4/1.5 Eb4/.5 F4/1.5 Eb4/.5 | D4/2 C4/1 Bb3/1 | A3/1.5 Bb3/.5 A3/1 F3/1 | D4/2 C4/1 Bb3/1 | A4/1.5 Bb4/.5 A4/1 F4/1 | D4/2 C4/1 Bb3/1 | A3/1.5 Bb3/.5 A3/1 F3/1 | E3/2 A3/2"
    a.line("tune", "piano", tune, 0.82, 0.15, 12)
    a.line("octave", "piano", tune, 0.72, 0.05)
    a.hits("drum", "drum", pitch("D2"), ((0, 0.8), (2.5, 0.5)), 4)
    a.hits("iron", "iron", pitch("D5"), ((1, 0.6), (3, 0.7)), 4, 0.35)
    a.hits("iron", "iron", pitch("A5"), ((2.5, 0.4), (3.75, 0.35)), 4, -0.33)
    chords = b.chords("Dm Eb Dm Gm Bb Cm Eb A")
    for at, name, _ in chords:
        root = bass(name, 33)
        for i in range(16):
            b.add("engine", at + i * 0.5, "stroke", root + (12 if i % 8 == 6 else 0), 0.4, 0.75 if i % 8 == 0 else 0.5, -0.2)
    b.ground("low", "low", chords, 38, 0.5, 0.1)
    b.line("tune", "piano", "D3/6 Eb3/2 | Eb3/6 F3/2 | D3/8 | G3/5 F3/1 Eb3/2 | Bb3/6 A3/2 | C4/4 Bb3/2 G3/2 | Eb3/6 D3/2 | C#3/4 E3/4", 0.72, 0.15, 12)
    b.line("tune", "lute", "-/2 A3/1 D4/1 A3/2 -/2 | -/2 Bb3/1 Eb4/1 Bb3/2 -/2 | -/2 A3/1 D4/1 F4/2 -/2 | -/2 Bb3/1 D4/1 G4/2 -/2 | -/2 F4/1 D4/1 Bb3/2 -/2 | -/2 Eb4/1 C4/1 G3/2 -/2 | -/2 Bb3/1 Eb4/1 G4/2 -/2 | -/2 A3/1 C#4/1 E4/2 -/2", 0.55, -0.25)
    b.hits("drum", "drum", pitch("D2"), ((0, 0.75), (2.5, 0.4), (4, 0.6), (7, 0.35), (7.5, 0.45)), 8)
    b.hits("iron", "iron", pitch("D5"), ((1, 0.5), (3, 0.6)), 4, 0.35)
    for at, name, _ in c.chords("D D Eb D Bb Bb A A G G F F Eb Eb A A"):
        root = bass(name, 33)
        steps = [k for k in range(root, root + 14) if k % 12 in {2, 3, 5, 7, 9, 10, 0}]
        for i, place in enumerate((0, 0, 4, 0, 1, 0, 2, 4)):
            c.add("engine", at + i * 0.5, "stroke", steps[place], 0.42, 0.9 if i % 4 == 0 else 0.7, -0.2)
        for off in (0, 1.5, 3.0):
            for up, pan in ((0, -0.1), (12, 0.2), (19, 0.3)):
                c.add("weight", at + off, "stroke", root + up, 0.6, 0.9, pan)
    tune = "A4/1.5 Bb4/.5 A4/1 F4/1 | D4/2 F4/1 A4/1 | Bb4/2 G4/2 | A4/4 | D5/1.5 C5/.5 Bb4/2 | F4/2 Bb4/2 | A4/2 E4/1 G4/1 | C#4/4 | Bb4/1.5 A4/.5 G4/2 | D4/2 G4/2 | A4/1.5 G4/.5 F4/2 | C4/2 F4/2 | G4/1.5 F4/.5 Eb4/2 | Bb3/2 Eb4/2 | E4/2 C#4/2 | A3/2 C#4/1 E4/1"
    c.line("tune", "piano", tune, 0.9, 0.12)
    c.line("octave", "piano", tune, 0.82, -0.05, -12)
    c.hits("drum", "drum", pitch("D2"), ((0, 0.9), (1.5, 0.55), (3, 0.7)), 4)
    c.hits("iron", "iron", pitch("D5"), ((1, 0.6), (3, 0.7)), 4, 0.35)
    return "Music_Fire", 1323000, (a, b, c)


def grass():
    """G dorian, a slow three: harp and lute under trees, wood that knocks."""
    a = Part(0.6, 48, 2.6, 0.28, 0.0, harp=-5, low=-12)
    b = Part(0.6, 48, 3.0, 0.32, 1.5, harp=-4, wood=-8, bowl=-11)
    c = Part(0.6, 48, 2.4, 0.26, 0.0, harp=-5, second=-6, low=-10, frame=-10)
    a.bars("harp", "harp", ("G2 D3 G3 Bb3 D4 Bb3|F2 C3 F3 A3 C4 A3|E2 C3 G3 C4 E4 C4|G2 D3 G3 Bb3 D4 G3|Bb2 F3 Bb3 D4 F4 D4|F2 C3 F3 A3 C4 A3|D2 A2 D3 F3 A3 F3|G2 D3 G3 Bb3 D4 Bb3|"
                            "C3 G3 C4 E4 G4 E4|Bb2 F3 Bb3 D4 F4 D4|A2 E3 A3 C4 E4 C4|D2 A2 D3 G3 A3 F#3|G2 D3 G3 Bb3 D4 Bb3|F2 C3 F3 A3 C4 A3|C3 G3 C4 E4 C4 G3|G2 D3 G3 Bb3 D4 G3").split("|"), 0.5, 0.55, 3.0)
    a.line("tune", "lute", "D5/1.5 E5/1.5 | D5/1.5 Bb4/1.5 | G4/2 C5/1 | D5/3 | F5/2 D5/1 | C5/1.5 Bb4/.5 A4/1 | A4/1.5 G4/.5 F4/1 | G4/3 | E5/1.5 F5/.5 G5/1 | F5/1.5 E5/.5 D5/1 | C5/2 E5/1 | D5/3 | D5/1.5 E5/1.5 | D5/1.5 Bb4/1.5 | G4/2 A4/1 | Bb4/1.5 A4/1.5", 0.7, 0.14)
    a.ground("low", "low", a.chords("G Bb C G"), 43, 0.4, -0.1)
    for chord in b.chords("Gm Gm C C Bb F Gm Gm F F C C Bb F D D"):
        b.broken("harp", "harp", chord, 43, (0, 2, 3, 4, 3, 2), 0.5, 0.5, 3.2, 0.35)
    b.line("tune", "piano", "G3/2 A3/1 | Bb3/3 | C4/2 G3/1 | E3/3 | F3/2 D3/1 | C4/2 A3/1 | G3/1 A3/1 Bb3/1 | D4/3 | C4/2 A3/1 | F3/3 | G3/2 C4/1 | E4/3 | D4/2 Bb3/1 | A3/2 C4/1 | A3/3 | F#3/3", 0.58, -0.05, 12, 1.3)
    b.line("bowl", "bowl", "-/5 D5/6 G5/12 D5/12 E5/10 A5/3", 0.35, 0.4)
    b.line("wood", "wood", "-/2 D5/.5 E5/.5 -/9 G5/.5 E5/.5 -/11 A4/.5 C5/.5 -/11 E5/.5 G5/.5 -/11", 0.5, -0.4)
    chords = c.chords("Gm F C Gm Bb F C D Gm C F Bb Gm C D Gm")
    for chord in chords:
        c.broken("harp", "harp", chord, 43, (0, 2, 4, 3, 5, 4), 0.5, 0.58, 3.0, 0.35)
    c.ground("low", "low", chords, 36, 0.45)
    tune = "D5/1.5 E5/1.5 | F5/1 E5/1 C5/1 | E5/2 G5/1 | D5/3 | F5/1.5 D5/1.5 | C5/2 A4/1 | G4/1 C5/1 E5/1 | D5/3 | G5/1.5 F5/1.5 | E5/2 C5/1 | A4/1 C5/1 F5/1 | D5/3 | D5/1.5 E5/1.5 | C5/1.5 G4/1.5 | A4/2 F#4/1 | G4/3"
    c.line("tune", "lute", tune, 0.78, 0.16)
    c.line("second", "piano", tune, 0.55, -0.1, -12, 1.3)
    c.hits("frame", "frame", pitch("G2"), ((0, 0.7), (1.5, 0.35), (2, 0.4)), 3, -0.05)
    return "Music_Grass", 1270080, (a, b, c)


# The coast's old tune, bar by bar: the chord, then what the harp plays.
SHORE = ("Dm D3 A3 D4 F4 A4 F4|Dm D3 A3 F4 D4 A3 F3|C C3 G3 C4 E4 G4 E4|C C3 G3 E4 C4 G3 E3|Dm D3 A3 D4 F4 A4 F4|G G3 B3 D4 G4 D4 B3|C C3 G3 C4 E4 G4 E4|Am A2 E3 A3 D4 C4 A3|"
         "Dm D3 A3 D4 F4 A4 F4|F F3 C4 F4 A4 F4 C4|C C3 G3 C4 E4 G4 E4|G G3 B3 D4 G4 D4 B3|Dm D3 A3 D4 F4 A4 F4|C C3 G3 E4 G4 E4 C4|Am A2 E3 A3 C4 E4 C4|Dm D3 A3 D4 F4 D4 A3|"
         "F F3 C4 F4 A4 C5 A4|C C3 G3 C4 E4 G4 E4|G G3 D4 G4 B4 G4 D4|Dm D3 A3 D4 F4 A4 F4|F F3 C4 F4 A4 F4 C4|C C3 G3 C4 E4 G4 E4|G G3 B3 D4 F4 E4 D4|Am A2 E3 A3 C4 E4 A3").split("|")


def shore(part, bars):
    """What rocks like a boat: a low string on one and four, a plucked chord behind each."""
    for at, name, _ in bars:
        root = bass(name, 33)
        part.add("rock", at, "lute", root, 2.6, 0.8, -0.15)
        part.add("rock", at + 3, "lute", root + 7, 2.4, 0.7, -0.15)
        for off, loud in ((1, 0.55), (4, 0.48)):
            for i, key in enumerate(tones(name, 50, 3)):
                part.add("chord", at + off + 0.05 * i, "lute", key, 1.4, loud, -0.3 + 0.08 * i)


def coast():
    """D dorian, six quick beats: a lute on a deck, harp, a hand drum. In the middle the sea by itself."""
    a = Part(0.2, 144, 1.8, 0.22, 0.0, rock=-5, chord=-8, harp=-9, frame=-9)
    b = Part(0.2, 144, 3.2, 0.34, 1.5, harp=-4, low=-8, frame=-11)
    c = Part(0.2, 144, 1.8, 0.22, 0.0, rock=-5, chord=-8, harp=-9, second=-5, low=-10, frame=-8)
    shore(a, a.chords(" ".join(row.split()[0] for row in SHORE)))
    a.bars("harp", "harp", [" ".join(row.split()[1:]) for row in SHORE], 1.0, 0.45, 6.0, (0.1, 0.4))
    a.line("tune", "lute", "A4/2 A4/1 B4/1 A4/1 G4/1 | F4/2 D4/1 A4/3 | G4/2 G4/1 A4/1 G4/1 F4/1 | E4/2 C4/1 G4/3 | A4/2 C5/1 D5/2 C5/1 | B4/2 A4/1 G4/3 | E4/1 G4/1 A4/1 G4/2 F4/1 | E4/3 D4/3 |"
           "A4/1 B4/1 A4/1 D5/2 C5/1 | A4/2 F4/1 C5/3 | G4/1 A4/1 G4/1 C5/2 B4/1 | G4/2 B4/1 D5/3 | F5/2 E5/1 D5/2 C5/1 | C5/2 A4/1 G4/3 | A4/2 G4/1 F4/1 E4/1 C4/1 | D4/6 |"
           "C5/2 A4/1 F4/2 A4/1 | G4/2 E4/1 C4/3 | B4/2 A4/1 G4/2 B4/1 | A4/3 D5/3 | F5/2 E5/1 D5/1 C5/1 A4/1 | G4/2 A4/1 C5/3 | B4/2 A4/1 G4/2 F4/1 | E4/3 G4/2 A4/1", 0.72, 0.15, tie=1.6)
    a.hits("frame", "frame", pitch("A2"), ((0, 0.75), (2, 0.35), (3, 0.6), (5, 0.35)), 6)
    chords = b.chords("Dm F C Dm G Dm F C G Am Dm Am")
    for chord in chords:
        b.broken("harp", "harp", chord, 45, (0, 2, 3, 4, 3, 2), 1.0, 0.52, 12.0, 0.35)
    b.ground("low", "low", chords, 36, 0.5, -0.1)
    b.line("tune", "piano", "A3/6 D4/6 | C4/6 A3/3 F3/3 | G3/9 E3/3 | D3/12 | B3/6 D4/6 | A3/9 F3/3 | C4/6 F4/6 | E4/9 C4/3 | D4/6 B3/6 | C4/6 A3/6 | D4/12 | E3/6 A3/6", 0.58, 0.12, 12, 1.4)
    b.hits("frame", "frame", pitch("G2"), ((0, 0.6),), 12)
    chords = c.chords("Dm Dm C C Dm F G Am Dm Dm C C F G Am Dm F C G Dm F C Am Am")
    shore(c, chords)
    for chord in chords:
        c.broken("harp", "harp", chord, 55, (0, 2, 3, 4, 3, 2), 1.0, 0.42, 5.0, 0.3)
    c.ground("low", "low", chords, 36, 0.4)
    tune = "D5/1 A4/1 F4/1 D4/1 F4/1 A4/1 | D5/2 E5/1 F5/2 D5/1 | E5/1 C5/1 G4/1 E4/1 G4/1 C5/1 | E5/2 D5/1 C5/2 G4/1 | D5/1 A4/1 F4/1 A4/1 D5/1 F5/1 | A5/2 G5/1 F5/2 C5/1 | D5/1 B4/1 G4/1 B4/1 D5/1 G5/1 | E5/3 A4/3 |"
    tune += "D5/1 A4/1 F4/1 D4/1 F4/1 A4/1 | D5/1 C5/1 A4/1 D5/2 A4/1 | G4/1 C5/1 E5/1 G5/2 E5/1 | D5/1 C5/1 G4/1 E4/2 G4/1 | A4/1 C5/1 F5/1 A5/2 F5/1 | G5/2 D5/1 B4/2 D5/1 | C5/1 E5/1 A5/1 E5/1 C5/1 A4/1 | D5/4 -/2 |"
    tune += "F5/3 A5/3 | G5/3 E5/3 | D5/3 G5/3 | F5/4 D5/2 | C5/3 F5/3 | E5/3 C5/3 | A4/3 C5/3 | E5/3 A4/3"
    c.line("tune", "lute", tune, 0.78, 0.16, tie=1.6)
    c.line("second", "piano", "-/96 F4/6 G4/6 B4/6 A4/6 | C5/6 G4/6 A4/12", 0.6, -0.1, -12)
    c.hits("frame", "frame", pitch("A2"), ((0, 0.85), (2, 0.35), (3, 0.75), (5, 0.4)), 6)
    return "Music_Coast", 1270080, (a, b, c)


def dusk():
    """C minor, 72 beats a minute: wooden bars and harp over dark water, then a piano, then both."""
    a = Part(60 / 72, 32, 3.8, 0.36, 0.0, harp=-5, low=-6)
    b = Part(60 / 72, 32, 3.8, 0.38, 1.0, left=-5, wood=-8, choir=-12)
    c = Part(60 / 72, 32, 3.6, 0.34, 0.0, wood=-6, left=-5, low=-8)
    tune = "G4/1 Ab4/1 G4/1 Eb4/1 | C4/.5 Eb4/.5 G4/1 F4/1 Eb4/1 | F4/.5 C4/.5 G4/1 Ab4/1 G4/1 | D4/.5 G4/.5 C4/1 B3/1 D4/1 | G4/1 Ab4/1 G4/1 Eb4/1 | C4/.5 G4/.5 Bb4/1 F4/1 G4/1 | Ab4/.5 Eb4/.5 G4/1 F4/1 Eb4/1 | D4/.5 B3/.5 F4/1 Eb4/1 D4/1"
    a.line("tune", "wood", tune, 0.62, 0.15, 12)
    a.line("harp", "harp", tune, 0.45, -0.2, 0, 3.0)
    for bar, pair in enumerate("C2 G2|Ab1 Eb2|F1 C2|G1 D2|C2 G2|Bb1 Eb2|Ab1 Eb2|G1 D2".split("|")):
        for i, name in enumerate(pair.split()):
            a.add("low", bar * 4, "low", pitch(name) + 12, 3.9, 0.5 if i == 0 else 0.4, -0.18 + 0.36 * i)
    for chord in b.chords("Cm Ab Eb Bb Fm Cm Ab G"):
        b.broken("left", "piano", chord, 36, (0, 2, 3, 2), 1.0, 0.45, 2.6, 0.25)
    b.far("choir", "choir", b.chords("Cm Eb Fm Ab"), 48, 3, 0.4)
    b.line("tune", "piano", "G4/2 Eb4/2 | C5/3 Ab4/1 | G4/2 Bb4/2 | F4/4 | Ab4/2 C5/2 | G4/3 Eb4/1 | Eb4/2 C4/2 | D4/2 B3/2", 0.58, 0.12, tie=1.4)
    b.line("wood", "wood", "-/3 G5/4 Eb5/7 D5/8 C5/7 G5/3", 0.45, -0.4)
    chords = c.chords("Cm Fm Bb Eb Ab Fm G G")
    for chord in chords:
        c.broken("wood", "wood", chord, 60, (0, 2, 1, 3, 2, 4, 3, 1), 0.5, 0.45, 2.0, 0.4)
        c.broken("left", "harp", chord, 43, (0, None, 2, None), 1.0, 0.5, 3.0, 0.2)
    c.ground("low", "low", chords, 36, 0.5)
    c.line("tune", "piano", "G3/1.5 Ab3/.5 G3/1 Eb3/1 | C4/3 Ab3/1 | D4/2 Bb3/2 | G3/3 Bb3/1 | C4/1.5 Bb3/.5 Ab3/2 | F3/2 Ab3/2 | G3/3 D3/1 | B3/2 G3/2", 0.65, 0.05, 12, 1.35)
    return "Music_Dusk", 1176000, (a, b, c)


# ---- The fights --------------------------------------------------------------------------------------------------------------------


def engine(part, chord, loud, stabs, accents=(0, 3, 6)):
    """Low strings in eighths, three and three and two, and all of them at once on the same beats."""
    at, name, each = chord
    root = bass(name, 31)
    keys = tones(name, root, 5)
    for i in range(int(each * 2)):
        s = i % 8
        part.add("engine", at + i * 0.5, "stroke", keys[0] if s in (0, 1, 3, 6) else keys[1] if s in (2, 5) else keys[2], 0.38, loud * (1.0 if s in accents else 0.76), -0.24)
    for k in range(int(each / 4)):
        for off in stabs:
            blow(part, at + 4 * k + off, root)


def blow(part, at, root):
    """Where brass used to be: the lowest octave of the piano and all strings together."""
    part.add("weight", at, "piano", root, 0.9, 0.95, -0.15)
    for up, pan in ((0, -0.1), (12, 0.22), (19, 0.34)):
        part.add("weight", at, "stroke", root + up, 0.6, 0.95, pan)


BOSS_BEAT = 1282909 / synth.SR / 64


def boss():
    """C minor, 132 beats a minute."""
    a = Part(BOSS_BEAT, 64, 1.9, 0.22, 0.0, octave=-3, engine=-3, weight=-3, drum=-4)
    b = Part(BOSS_BEAT, 64, 2.6, 0.30, 1.5, octave=-4, engine=-4, choir=-9, drum=-5)
    c = Part(BOSS_BEAT, 64, 1.9, 0.22, 0.0, octave=-3, engine=-3, weight=-3, harp=-9, drum=-4)
    rows = "C2 G2 0 2.5|C2 G2 0 3|Ab1 Eb2 0 2.5|G1 D2 0 1.5 3|C2 G2 0 2.5|Bb1 F2 0 2.5|Ab1 Eb2 0 2|G1 D2 0 1.5 3|F1 C2 0 2.5|G1 D2 0 2.5|Ab1 Eb2 0 2 3.5|D2 Ab2 0 2|G1 D2 0 1.5 3|G1 D2 0 1 2 3|C2 G2 0 2.5|G1 D2 0 1.5 2.5 3.5".split("|")
    for bar, row in enumerate(rows):
        low, fifth, *stabs = row.split()
        colour = "Ab2" if low in ("C2", "F1") else "B2" if low == "G1" else fifth
        for i, place in enumerate((0, 0, 1, 0, 2, 1, 0, 1)):
            a.add("engine", bar * 4 + i * 0.5, "stroke", pitch((low, fifth, colour)[place]), 0.38, 0.9 if i in (0, 3, 6) else 0.7, -0.24)
        for off in stabs:
            blow(a, bar * 4 + float(off), pitch(low))
    tune = "G4/1.5 Ab4/.5 G4/1 Eb4/1 | C4/2 D4/1 Eb4/1 | Ab4/2 G4/1 F4/1 | G4/2.5 B4/1.5 | C5/1.5 D5/.5 Eb5/2 | D5/1.5 C5/.5 Bb4/2 | C5/2 Ab4/2 | G4/2.5 F4/.5 G4/1 | Ab4/1.5 C5/.5 F5/2 | Eb5/1.5 D5/.5 C5/1 B4/1 | C5/1.5 Eb5/.5 Ab5/2 | G5/1.5 F5/.5 D5/2 | G5/1.5 Ab5/.5 G5/1 Eb5/1 | D5/1.5 C5/.5 B4/2 | C5/2 Eb5/1 G5/1 | F5/1.5 D5/1 B4/1.5"
    a.line("tune", "piano", tune, 0.9, 0.12)
    a.line("octave", "piano", tune, 0.85, -0.05, -12)
    a.hits("drum", "drum", pitch("C2"), ((0, 0.9), (1.5, 0.55), (2.5, 0.65), (3.5, 0.5)), 4)
    for chord in b.chords("Cm Ab Fm G Cm Db G G"):
        low = bass(chord[1], 31)
        for k in range(2):
            for off, loud in ((0, 0.85), (1.5, 0.7), (3, 0.75), (3.5, 0.6)):
                b.add("engine", chord[0] + 4 * k + off, "stroke", low, 0.5, loud, -0.2)
                b.add("engine", chord[0] + 4 * k + off, "stroke", low + 12, 0.4, loud * 0.8, -0.05)
    b.far("choir", "choir", b.chords("Cm Ab Fm G Cm Db G G"), 48, 3, 0.5)
    tune = "G3/5 Ab3/1 G3/2 | Eb3/4 C3/4 | C4/5 Db4/1 C4/2 | B3/4 D3/4 | Eb4/5 D4/1 C4/2 | Db4/4 Ab3/4 | D4/5 Eb4/1 D4/2 | B3/4 G3/4"
    b.line("tune", "piano", tune, 0.8, 0.12, 12, 1.3)
    b.line("octave", "piano", tune, 0.72, -0.1, 0, 1.3)
    b.hits("drum", "drum", pitch("C2"), ((0, 0.85), (1.5, 0.45), (3, 0.6), (4, 0.7), (6.5, 0.45), (7, 0.55), (7.5, 0.65)), 8)
    for chord in c.chords("Cm Cm Fm Fm Bb Bb Eb G Cm Ab Fm G Ab Fm G G"):
        engine(c, chord, 0.92, (0, 1.5, 3))
        c.broken("harp", "harp", chord, 55, (0, 2, 4, 3, 5, 4, 3, 2), 0.5, 0.6, 2.0, 0.35)
    tune = "C5/1.5 D5/.5 Eb5/2 | G5/3 Eb5/1 | F5/1.5 Eb5/.5 C5/2 | Ab5/3 F5/1 | D5/1.5 Eb5/.5 F5/2 | Bb5/3 F5/1 | G5/2 Eb5/2 | D5/2 B4/2 | G5/1.5 Ab5/.5 G5/1 Eb5/1 | C5/2 Eb5/2 | F5/1.5 G5/.5 Ab5/2 | G5/2 D5/2 | C6/2 Ab5/2 | F5/2 C5/2 | B4/1 D5/1 G5/2 | F5/2 D5/1 B4/1"
    c.line("tune", "piano", tune, 0.95, 0.12)
    c.line("octave", "piano", tune, 0.9, -0.05, -12)
    c.hits("drum", "drum", pitch("C2"), ((0, 0.95), (1.5, 0.6), (2.5, 0.65), (3, 0.75)), 4)
    return "Music_Boss", 1282909, (a, b, c)


def last_fight():
    """The old capital: the same beat and key as every boss before, but still voices behind it, and the piano from the very beginning."""
    a = Part(BOSS_BEAT, 64, 3.0, 0.32, 1.0, octave=-4, engine=-5, choir=-8, drum=-5)
    b = Part(BOSS_BEAT, 64, 2.6, 0.28, 0.7, octave=-3, engine=-3, choir=-9, drum=-5)
    c = Part(BOSS_BEAT, 64, 2.2, 0.25, 0.0, octave=-3, second=-4, engine=-3, weight=-3, choir=-9, drum=-4)
    chords = a.chords("Cm Ab Fm G Cm Ab Db G")
    a.far("choir", "choir", chords, 48, 4, 0.6)
    for at, name, _ in chords:
        low = bass(name, 31)
        for i in range(16):
            a.add("engine", at + i * 0.5, "stroke", low + (0, 0, 7, 0, 12, 0, 7, 0)[i % 8], 0.38, 0.8 if i % 8 in (0, 3, 6) else 0.6, -0.24)
    motif = "G4/1.5 Ab4/.5 G4/1 Eb4/1 C4/4 | C5/1.5 Bb4/.5 Ab4/2 Eb4/4 | Ab4/1.5 G4/.5 F4/2 C4/4 | D4/2 F4/2 G4/4 | G4/1.5 Ab4/.5 G4/1 Eb4/1 C5/4 | Eb5/2 C5/2 Ab4/4 | F4/2 Ab4/2 Db5/4 | B4/2 D5/2 G4/4"
    a.line("tune", "piano", motif, 0.8, 0.12, tie=1.3)
    a.line("octave", "piano", motif, 0.7, -0.12, -12, 1.3)
    a.hits("drum", "drum", pitch("C2"), ((0, 0.8), (3, 0.45), (4, 0.6), (7, 0.5), (7.5, 0.6)), 8)
    chords = b.chords("Cm Bb Ab G Cm Bb Fm G Ab Ab Eb Eb Fm Fm G G")
    for chord in chords:
        engine(b, chord, 0.85, ())
    b.far("choir", "choir", chords, 50, 3, 0.5)
    tune = "C4/2 Eb4/2 | D4/2 F4/2 | Eb4/2 C4/2 | D4/2 B3/2 | G4/2 Eb4/2 | F4/2 D4/2 | Ab4/2 F4/2 | G4/4 | C5/3 Bb4/1 | Ab4/4 | G4/3 Bb4/1 | Eb4/4 | Ab4/2 G4/2 | F4/4 | G4/2 B4/2 | D5/4"
    b.line("tune", "piano", tune, 0.88, 0.12, tie=1.25)
    b.line("octave", "piano", tune, 0.82, -0.08, -12, 1.25)
    b.hits("drum", "drum", pitch("C2"), ((0, 0.85), (2, 0.5), (3, 0.6)), 4)
    chords = c.chords("Cm Ab Fm G Cm Ab Fm G Db Ab Fm G Cm Ab Fm G")
    for chord in chords:
        engine(c, chord, 0.92, (0, 1.5, 3))
    c.far("choir", "choir", chords, 50, 3, 0.6)
    tune = "G5/1.5 Ab5/.5 G5/1 Eb5/1 | C5/2 Eb5/2 | F5/1.5 Ab5/.5 C6/2 | B5/2 G5/2 | G5/1.5 Ab5/.5 G5/1 C6/1 | Eb6/3 C6/1 | Ab5/2 F5/2 | D5/2 G5/2 | F5/1.5 Ab5/.5 Db6/2 | C6/2 Ab5/2 | C6/1 Ab5/1 F5/2 | G5/4 | G5/1.5 Ab5/.5 G5/1 Eb5/1 | C5/4 | F5/2 Ab5/2 | B5/2 D5/2"
    c.line("tune", "piano", tune, 0.95, 0.15, -12)
    c.line("octave", "piano", tune, 0.9, -0.05, -24)
    c.line("second", "harp", tune, 0.7, 0.3)
    c.hits("drum", "drum", pitch("C2"), ((0, 0.95), (1.5, 0.6), (3, 0.75), (3.5, 0.6)), 4)
    return "Music_LastFight", 1282909, (a, b, c)


def title():
    """D minor, a slow three, one beat a second: a piano at night, a harp beside it, nothing else but air."""
    a = Part(1.0, 36, 4.2, 0.36, 0.0, harp=-5, left=-7, pad=-13, bowl=-13)
    b = Part(1.0, 36, 3.8, 0.34, 0.5, harp=-4, left=-7, pad=-13, bowl=-11)
    a.bars("harp", "harp", "D3 A3 E4 F4 A4 E4|C3 G3 D4 F4 A4 F4|Bb2 F3 D4 F4 A4 D4|A2 E3 D4 E4 C#4 E4|D3 A3 F4 A4 E5 A4|G2 D3 Bb3 F4 A4 D4|Bb2 F3 D4 A4 D5 A4|C3 G3 D4 E4 G4 D4|F2 C3 A3 E4 A4 C4|G2 D3 F3 Bb3 D4 F4|A2 F3 A3 D4 F4 A4|A2 E3 G3 D4 C#4 Bb3".split("|"), 0.5, 0.45, 3.2, (-0.35, 0.35))
    for i, name in enumerate("D2 C2 Bb1 A1 D2 G1 Bb1 C2 F2 G2 A1 A1".split()):
        a.add("left", i * 3, "piano", pitch(name), 3.2, 0.5, -0.25)
    a.line("tune", "piano", "-/1 A4/2 Bb4/1.5 A4/1.5 F4/3 D4/2 E4/1 | A4/1.5 Bb4/1.5 A4/1.5 F4/1.5 D4/2 E4/1 G4/2 E4/1 | A5/2 G5/1 F5/1.5 D5/1.5 A4/1 Bb4/1 A4/1 F4/1.5 E4/1.5", 0.58, 0.1, tie=1.35)
    a.far("pad", "pad", a.chords("Dm Bb Dm Bb F Dm"), 50, 3, 0.35)
    a.line("bowl", "bowl", "-/2 E5/6 A5/14 G5/3 C5/10 A5/1", 0.3, 0.45)
    for chord in b.chords("Bb F C Dm Bb F Gm A Dm Gm Asus A"):
        b.broken("harp", "harp", chord, 45, (0, 2, 3, 4, 3, 2), 0.5, 0.45, 3.0, 0.4)
        b.add("left", chord[0], "piano", bass(chord[1], 33), 3.2, 0.45, -0.2)
    b.far("pad", "pad", b.chords("Bb C Bb Gm Dm A"), 50, 3, 0.35)
    b.line("tune", "piano", "D4/2 F4/1 | C4/3 | E4/2 G4/1 | F4/2 A3/1 | Bb3/2 D4/1 | A3/3 | Bb3/1 A3/1 G3/1 | E3/3 | A3/1.5 Bb3/1.5 | G3/1.5 D3/1.5 | D4/3 | C#4/3", 0.55, 0.1, 12, 1.35)
    b.line("bowl", "bowl", "-/5 A5/6 E5/6 D5/6 A5/6 F5/6 E5/1", 0.3, 0.4)

    def wind(t):
        """Air, no tone in it: broad, and it only grows and falls."""
        rng = np.random.default_rng(4242)
        sway = 0.62 + 0.38 * np.sin(2 * np.pi * t / 18.0 - 0.4)
        return [band(rng, t.size, 150, 700) * sway for _ in range(2)]
    a.extra = b.extra = (wind, -20.0)
    return "Music_Title", 1587600, (a, b)


SONGS = {"awakening": awakening, "snow": snow, "fire": fire, "grass": grass, "coast": coast, "dusk": dusk, "boss": boss, "last_fight": last_fight, "title": title}

# As loud as the pieces were before (LUFS, measure.py), so that the mix with everything else stays as it was.
WANTED = {"awakening": -13.2, "snow": -13.8, "fire": -12.0, "grass": -11.2, "coast": -12.3, "dusk": -14.2, "boss": -12.1, "last_fight": -13.7, "title": -15.3}


# ---- Putting them together ------------------------------------------------------------------------------------------------------------


def level_of(x):
    return gated(blocks(x, SR))


def strength(x):
    """How loud a voice is where it plays: the loudness its loudest blocks reach. Not the average: a drum that is struck
    every two seconds would be taken for a quiet one and turned up until it drowned the rest."""
    return np.percentile(blocks(x, SR), 98)


def mixed(voices, levels, notes, size):
    """All voices of a part on their circle, each at its place against the tune. voices: name -> [(second, note, gain, pan)]."""
    out = np.zeros((size, 2))
    for name, played in voices.items():
        x = np.zeros((size, 2))
        for at, note, gain, pan in played:
            angle = (pan + 1) * 0.25 * np.pi
            sound = notes[note][:, None] * gain * np.array([np.cos(angle), np.sin(angle)])
            first = int(round(at * SR)) % size
            inside = min(sound.shape[0], size - first)
            x[first : first + inside] += sound[:inside]
            x[: sound.shape[0] - inside] += sound[inside:]
        out += x * 10 ** ((levels.get(name, 0.0) - 20 - strength(x)) / 20)
    return out


def tame(x, top=0.80):
    """Peaks are turned down for a moment instead of being cut: 12 ms ahead, over in 40. Works on a circle."""
    step = 64
    n = -(-x.shape[0] // step)
    high = np.zeros(n)
    np.maximum.at(high, np.arange(x.shape[0]) // step, np.abs(x).max(axis=1))
    need = np.minimum(1, top / np.maximum(high, 1e-9))
    reach = int(0.028 * SR / step)
    low = np.min([np.roll(need, s) for s in range(-reach, reach + 1)], axis=0)
    shape = np.hanning(2 * reach + 1)
    gain = np.fft.irfft(np.fft.rfft(low) * np.fft.rfft(np.roll(np.pad(shape / shape.sum(), (0, n - shape.size)), -reach)), n)
    gain = np.interp(np.arange(x.shape[0]), np.arange(n) * step + step / 2, gain, period=n * step)
    return np.clip(x * gain[:, None], -top - 0.04, top + 0.04), 20 * np.log10(gain.min()), 100 * np.mean(gain < 0.891)


def build(name, notes):
    title_, size, parts = SONGS[name]()
    total = size * len(parts)
    out = np.zeros((total, 2))
    rng = np.random.default_rng(20261401)
    for i, part in enumerate(parts):
        first = i * size
        late = {v: [(at + first / SR, note, gain, pan) for at, note, gain, pan in played] for v, played in part.voices.items()}
        dry = mixed(late, part.levels, notes, total)
        wet = np.stack([hall(rng, side, part.room, part.wet, 3000.0, circle=True) for side in dry.T], axis=1)
        out += wet * 10 ** ((WANTED[name] - part.quieter - level_of(wet[first : first + size])) / 20)
        if part.extra:
            maker, loud = part.extra
            under = np.stack(maker(np.arange(size) / SR), axis=1)
            out[first : first + size] += under * 10 ** ((WANTED[name] + loud - level_of(under)) / 20)
    deepest, often = 0.0, 0.0
    for _ in range(3):
        out *= 10 ** ((WANTED[name] - level_of(out)) / 20)
        out, deep, much = tame(out)
        deepest, often = min(deepest, deep), max(often, much)
    return title_, out, deepest, often


def write(folder, name, data):
    import wave
    with wave.open(os.path.join(folder, name + ".wav"), "wb") as f:
        f.setnchannels(2)
        f.setsampwidth(2)
        f.setframerate(SR)
        f.writeframes(np.round(data * 32767).astype("<i2").tobytes())


def render(pool, notes):
    """name -> sound for a set of notes, the long ones first."""
    keys = sorted(notes, key=lambda k: (-k[2], str(k)))
    return dict(zip(keys, pool.map(play, keys, chunksize=4)))


if __name__ == "__main__":
    words = sys.argv[1:]
    folder = os.path.join(synth.AUDIO, "Music")
    if "--to" in words:
        i = words.index("--to")
        folder = words[i + 1]
        words = words[:i] + words[i + 2:]
    names = words or list(SONGS)
    os.makedirs(folder, exist_ok=True)
    with ProcessPoolExecutor(8) as pool:
        used = {n: {note for part in SONGS[n]()[2] for played in part.voices.values() for _, note, _, _ in played} for n in names}
        notes = render(pool, set().union(*used.values()))
        print("%d notes" % len(notes), flush=True)
        for title_, data, deepest, often in pool.map(build, names, [{k: notes[k] for k in used[n]} for n in names]):
            write(folder, title_, data)
            print("%-18s %6.2f s  %.1f LUFS, by parts %s, peaks turned down by up to %.1f dB, %.1f %% of the time more than 1 dB" % (
                title_, data.shape[0] / SR, level_of(data), " ".join("%.1f" % level_of(p) for p in np.array_split(data, 2 if "Title" in title_ else 3)), -deepest, often), flush=True)
