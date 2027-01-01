"""What the Tangled Mile sounds like: the lamps and the bell of the race, its medals, the roots, the post hammers, the beat of the race and the
stage's own air. All made from noise and tones, with the tools of make_fight.py, make_span.py, make_drum.py and make_pieces.py.

  python make_mile.py [sounds] [beat] [air] [part of a name ...] [--to FOLDER]   (Blender's python, see synth.py; a minute for all)

The key is F sharp, because the stage plays Music_Snow (F sharp minor, 64 beats a minute). The beat of the race is exactly twice as fast and its four
voices are as long as two lines of that piece, so CourseMusic.cs can lay them over it beat on beat. They use only F#, G#, B and C#, which suit
every chord of the piece. The medals are in A, its major key, so they also suit the bell (F#, with an A in it).
Nothing wails: no note of a horn or a wire ever slides (see instruments.py)."""
import os
import sys
import wave
from concurrent.futures import ProcessPoolExecutor

import numpy as np

import instruments
import make_drum
import make_fight
import make_pieces as pieces
import synth
from make_bosses import shimmer
from make_fight import air, bells, crack, glass, grit, one, push, room, rubble, sound, steel, swell, thud, wood
from make_sounds import BELL, longer
from make_span import creak
from synth import SR, band, curve, hall, hz, place, press, resonate, ring, seconds, strike, sweep

OTHERS = set(make_fight.SOUNDS)


# ---- The race -------------------------------------------------------------------------------------------------------------------


def lamp(r, t, note, decay, strength=1.0):
    """A shutter falls open, a small flame takes, and the glass round it gives its note."""
    x = glass(r, t, 0.012, hz(note), decay, 1.5) + 0.45 * one(ring(t, 0.012, hz(note), longer(BELL, decay), 1.2, 0.003))
    x += 0.4 * wood(r, t, 0.001, 310, 0.05, 1.1) + 0.3 * thud(t, 0.002, 190, 92, 0.1)
    return x + 0.22 * strength * air(r, t, 0.07, 0.03, 0.2, 260, 900, 0.9)


@sound("MileLamp1", -18.0, 0.95)
def _(r, t, k):
    return room(r, lamp(r, t, "F#4", 0.7), 0.7, 0.16)


@sound("MileLamp2", -17.6, 0.95)
def _(r, t, k):
    return room(r, lamp(r, t, "B4", 0.7), 0.7, 0.16)


@sound("MileLamp3", -17.2, 0.95)
def _(r, t, k):
    return room(r, lamp(r, t, "C#5", 0.7), 0.7, 0.16)


@sound("MileGo", -14.5, 1.7)
def _(r, t, k):
    # All three at once and one above them, and a horn with it: off.
    x = lamp(r, t, "F#5", 1.5, 2.0) + 0.5 * glass(r, t, 0.014, hz("C#5"), 1.2) + 0.4 * glass(r, t, 0.016, hz("F#4"), 1.3) + 0.25 * glass(r, t, 0.03, hz("C#6"), 0.9)
    horn = played(t, [(0.004, "horns", 66, 0.55, 0.9, 1.0), (0.004, "horns", 61, 0.55, 0.8, 0.7), (0.004, "trumpets", 78, 0.5, 0.7, 0.35)])
    return room(r, x + 0.75 * one(horn) + 0.5 * thud(t, 0.002, 180, 62, 0.3), 1.0, 0.22)


@sound("MileBell", -14.0, 2.6)
def _(r, t, k):
    # The post house's own bell, a hand's breadth of bronze on a beam, struck with a blade.
    x = one(ring(t, 0.002, hz("F#4"), longer(BELL, 2.4), 0.9, 0.0015)) + 0.3 * steel(r, t, 0.001, 1480, 0.3, 4.0, 0.8) + 0.35 * crack(r, t, 0.001, 0.02, 900, 5200)
    x += 0.4 * one(ring(t, 0.002, hz("F#3"), [(1, 1, 2.3), (2.0, 0.4, 1.4)], 0.5, 0.004)) + 0.3 * thud(t, 0.001, 240, 120, 0.1)
    # It swings on its beam afterwards.
    return room(r, x + 0.16 * creak(r, t, 0.5, 0.7, 30, 14, (260, 560, 1200)), 1.6, 0.22)


def played(t, notes):
    """Notes of instruments.py in one clip: (second, kind, key, seconds, strength, share)."""
    out = np.zeros(t.size)
    for at, kind, key, long, loud, share in notes:
        x = instruments.play((kind, key, long, loud))
        first = int(at * SR)
        out[first : first + x.size] += share * x[: max(0, t.size - first)]
    return out


def chime(r, t, at, note, decay=0.5):
    return one(ring(t, at, hz(note), longer(BELL, decay), 1.4, 0.002))


@sound("MileMedalBronze", -15.0, 0.9)
def _(r, t, k):
    # One horn: a short note and a long one.
    x = one(played(t, [(0.01, "horns", 64, 0.09, 0.7, 0.8), (0.15, "horns", 69, 0.42, 0.85, 1.0), (0.15, "horns", 61, 0.42, 0.7, 0.55)]))
    return room(r, x + 0.25 * chime(r, t, 0.155, "A5", 0.5) + 0.25 * thud(t, 0.15, 170, 84, 0.16), 0.5, 0.2)


@sound("MileMedalSilver", -14.0, 1.2)
def _(r, t, k):
    # Two of them, and a step further up.
    x = one(played(t, [(0.01, "horns", 64, 0.09, 0.75, 0.8), (0.15, "horns", 69, 0.17, 0.8, 0.9), (0.15, "horns", 61, 0.17, 0.7, 0.5),
                       (0.37, "horns", 73, 0.5, 0.9, 1.0), (0.37, "horns", 64, 0.5, 0.8, 0.6), (0.37, "trumpets", 76, 0.48, 0.75, 0.4)]))
    return room(r, x + 0.25 * chime(r, t, 0.155, "A5", 0.4) + 0.3 * chime(r, t, 0.375, "C#6", 0.6) + 0.35 * thud(t, 0.37, 170, 76, 0.22), 0.7, 0.22)


@sound("MileMedalGold", -12.5, 1.6)
def _(r, t, k):
    # Everybody: the same steps, one more, and the whole chord with a drum under it and the glass of the echoes over it.
    x = one(played(t, [(0.01, "horns", 64, 0.09, 0.8, 0.8), (0.15, "horns", 69, 0.15, 0.85, 0.9), (0.15, "horns", 61, 0.15, 0.7, 0.5),
                       (0.34, "horns", 73, 0.15, 0.9, 0.9), (0.34, "trumpets", 76, 0.15, 0.75, 0.4), (0.34, "horns", 64, 0.15, 0.8, 0.5),
                       (0.53, "horns", 69, 0.72, 0.95, 0.9), (0.53, "horns", 64, 0.72, 0.9, 0.7), (0.53, "horns", 57, 0.72, 0.9, 0.7), (0.53, "trumpets", 81, 0.68, 0.85, 0.55),
                       (0.53, "trumpets", 76, 0.68, 0.8, 0.45), (0.53, "trumpets", 73, 0.68, 0.8, 0.45), (0.53, "drum", 45, 1.0, 1.0, 1.3), (0.34, "drum", 45, 1.0, 0.7, 0.5)]))
    x += 0.2 * chime(r, t, 0.155, "A5", 0.4) + 0.22 * chime(r, t, 0.345, "C#6", 0.4) + 0.3 * chime(r, t, 0.535, "E6", 0.8)
    for i, note in enumerate(("A5", "C#6", "E6", "A6")):
        x += 0.14 * glass(r, t, 0.62 + 0.07 * i, hz(note), 0.6)
    return room(r, x, 1.1, 0.24)


@sound("MileMissed", -19.5, 0.6)
def _(r, t, k):
    # Two strings, plucked softly, one step down: next time. Nothing in it scolds.
    x = one(played(t, [(0.005, "lute", 64, 0.2, 0.55, 1.0), (0.17, "lute", 61, 0.35, 0.5, 0.95), (0.005, "wood", 52, 0.2, 0.4, 0.5), (0.17, "wood", 49, 0.3, 0.4, 0.55)]))
    return room(r, x, 0.5, 0.16, 2200)


# ---- Roots -----------------------------------------------------------------------------------------------------------------------


@sound("SnatcherSnap", -15.0, 0.45, 3)
def _(r, t, k):
    # Two roots as thick as a man come together across the way: one blow of wood, green inside, and the twigs on them lash after it.
    x = 0.45 * air(r, t, 0.01, 0.008, 0.07, 500, 2400, 0.7) + 1.0 * crack(r, t, 0.006, 0.03, 500, 4200) + 0.9 * thud(t, 0.006, 230, 74 - 4 * k, 0.17, 0.022)
    x += 0.95 * wood(r, t, 0.006, 172 + 14 * k, 0.15, 1.5) + 0.6 * wood(r, t, 0.013, 268 + 18 * k, 0.1, 1.3)
    for at, loud in ((0.07, 0.4), (0.115, 0.28), (0.18, 0.16)):
        x += loud * wood(r, t, at + r.uniform(0, 0.012), r.uniform(480, 820), 0.045, 1.2)
    return x + 0.3 * grit(r, t, 1500 * strike(t, 0.02, 0.3), 1200, 5200, 0.003)


@sound("SnatcherCreak", -15.5, 0.6, 2)
def _(r, t, k):
    # They draw themselves tight: wood that strains, quicker and higher to the end, and the leaves on it tremble.
    pull = curve(t, (0, 0), (0.06, 0.55), (0.46, 1), (0.53, 0.5), (0.6, 0))
    x = 1.0 * creak(r, t, 0.0, 0.56, 46, 190, (230 + 16 * k, 560, 1260)) * (0.35 + 0.65 * pull) + 0.45 * grit(r, t, 1700 * pull * (0.5 + 0.5 * np.sin(2 * np.pi * 15 * t) ** 2), 1500, 4600, 0.003)
    return x + 0.35 * one(resonate(band(r, t.size, 90, 900) * pull, [(148, 1.0), (236, 0.7)], 9, 0.05))


@sound("KnotBreaks", -13.0, 1.1, 2)
def _(r, t, k):
    # Blade and echo in the same place: it bursts from the inside, splinters fly, and what held it slides back into the ground.
    x = 1.0 * crack(r, t, 0.002, 0.07, 350, 5200) + 1.0 * thud(t, 0.002, 210, 52, 0.36, 0.04) + 0.8 * wood(r, t, 0.003, 205 + 12 * k, 0.16, 1.5)
    for i, at in enumerate((0.03, 0.062, 0.1, 0.16, 0.235)):
        x += (0.75 - 0.12 * i) * (0.6 * crack(r, t, at, 0.03, 600, 4800) + 0.7 * wood(r, t, at, r.uniform(260, 620), 0.07, 1.3))
    x += 0.5 * rubble(r, t, 0.08, 0.55, 30, 420, 2600) + 0.45 * creak(r, t, 0.3, 0.6, 120, 26, (190, 430, 980)) + 0.3 * grit(r, t, 2600 * strike(t, 0.05, 0.8), 700, 4200, 0.003)
    return room(r, x + 0.22 * shimmer(r, t, strike(t, 0.006, 0.7, 0.01)), 0.7, 0.15)


@sound("KnotHolds", -16.5, 0.35, 3)
def _(r, t, k):
    # It gives, and it comes back: the blade is thrown off. Short and dull, so that one hears that nothing broke.
    x = 0.4 * steel(r, t, 0.001, 1180 + 80 * k, 0.08, 4.0, 0.8) + 1.0 * wood(r, t, 0.002, 150 + 9 * k, 0.16, 0.9) + 0.7 * thud(t, 0.001, 210, 96, 0.1, 0.02) + 0.5 * crack(r, t, 0.001, 0.02, 400, 2600)
    for at, loud in ((0.055, 0.5), (0.105, 0.34), (0.15, 0.22), (0.19, 0.12)):
        x += loud * wood(r, t, at, 150 + 9 * k, 0.08, 0.7)
    return x + 0.25 * grit(r, t, 1100 * strike(t, 0.02, 0.24), 1300, 4600, 0.003)


# ---- The post hammers --------------------------------------------------------------------------------------------------------------


@sound("HammerFalls", -14.0, 0.7, 2)
def _(r, t, k):
    # Heads of old oak on the iron of the plate: the wood stops, the iron hums on a little.
    x = 1.0 * thud(t, 0.002, 200, 50, 0.3, 0.035) + 0.9 * crack(r, t, 0.002, 0.035, 300, 4200) + 0.8 * wood(r, t, 0.002, 128 + 6 * k, 0.16, 1.4)
    x += 0.55 * one(ring(t, 0.002, 236 + 10 * k, [(1, 1, 0.5), (1.71, 0.7, 0.36), (2.62, 0.6, 0.24), (3.9, 0.35, 0.14), (5.3, 0.2, 0.08)], 3.0, 0.0008))
    # The second of them comes down a hair after the first.
    x += 0.5 * wood(r, t, 0.021, 150, 0.1, 1.3) + 0.35 * crack(r, t, 0.021, 0.02, 500, 3600) + 0.25 * rubble(r, t, 0.06, 0.3, 9, 500, 2200)
    return room(r, x, 0.6, 0.15, 2600)


@sound("HammerCreak", -14.5, 1.2)
def _(r, t, k):
    # Beam and rope take the weight: it climbs, and stops with a knock where they hang still for a moment before they fall.
    pull = curve(t, (0, 0), (0.1, 0.45), (1.0, 1), (1.06, 0.3), (1.2, 0))
    x = 1.0 * creak(r, t, 0.0, 0.55, 26, 80, (168, 430, 980)) * 0.8 + 1.1 * creak(r, t, 0.42, 0.62, 70, 210, (224, 590, 1420))
    f = 92 * 2 ** (0.75 * np.clip(t / 1.05, 0, 1))
    x += 0.5 * one(resonate(band(r, t.size, 80, 1400) * pull, [(130, 1.0), (262, 0.8), (540, 0.5)], 8, 0.05)) + 0.45 * one(sweep(r, t.size, 5.0 * f, 0.35, steps=24) * pull ** 1.5)
    for i, at in enumerate((0.08, 0.33, 0.55, 0.74, 0.9, 1.03)):
        x += (0.35 + 0.07 * i) * wood(r, t, at, 300 * 2 ** (i / 9), 0.06, 1.3)
    return x


@sound("MilePush", -16.0, 0.5, 2)
def _(r, t, k):
    # Two hands of an echo in one's back: soft and broad, and the wind goes along.
    x = 0.8 * thud(t, 0.012, 170, 70, 0.14, 0.03) + 0.9 * air(r, t, 0.07, 0.04, 0.3, 380, 1700 + 150 * k, 0.75, 0.7) + 0.5 * push(t, 0.04, 0.03, 0.22, 165, 88)
    x += 0.45 * shimmer(r, t, swell(t, 0.05, 0.04, 0.42), 740.0, 0.7) + 0.3 * one(resonate(band(r, t.size, 120, 1300) * strike(t, 0.01, 0.09), [(260, 1.0), (560, 0.7)], 3, 0.2))
    return room(r, x, 0.5, 0.2)


make_fight.TELLS += ["SnatcherCreak", "HammerCreak"]
MINE = [name for name in make_fight.SOUNDS if name not in OTHERS]


def make(job):
    """make_fight.py's way, and then the last moment taken out gently: what is low in a short blow would end on a knock otherwise."""
    name, k, folder = job
    told = make_fight.make(job)
    path = os.path.join(folder or os.path.join(synth.AUDIO, "Fight"), (name if k == 0 else "%s_%d" % (name, k + 1)) + ".wav")
    x = read(path)
    m = int(0.03 * SR)
    x[-m:] *= 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, m))
    make_fight.synth_save(path, x)
    return told


def read(path):
    with wave.open(path, "rb") as f:
        return np.frombuffer(f.readframes(f.getnframes()), "<i2") / 32767


# ---- The beat of the race -----------------------------------------------------------------------------------------------------------

BEATS, SAMPLES = 32, 661500  # 128 to the minute, and half a part of Music_Snow, as its tense layer is


def hoof(rng, key, long, loud):
    """A shod hoof on a hard road: two hollow tones, gone at once. Too short to have a note."""
    f = instruments.hz(key)
    t = seconds(0.16)
    x = sum(s * np.sin(2 * np.pi * f * q * t) * np.exp(-d * t) for q, s, d in ((0.5, 0.5, 46), (1, 1.0, 62), (1.83, 0.55, 90), (3.1, 0.25 * loud, 130)))
    return x * (1 - np.exp(-t * 1400)) + (0.1 + 0.16 * loud) * band(rng, t.size, 500, 3200) * strike(t, 0.0, 0.03, 0.0008)


instruments.KINDS["hoof"] = hoof


def strokes(part, voice, kind, key, rows, pan=0.0, long=0.3):
    """One row for every bar: sixteen steps, each a strength from 1 to 9 or a dot. Two keys take turns, step by step."""
    for bar, row in enumerate(rows):
        row = row.replace(" ", "")
        assert len(row) == 16, row
        for i, c in enumerate(row):
            if c != ".":
                part.add(voice, bar * 4 + i * 0.25, kind, key[i % len(key)], long, int(c) / 10, pan)


def steps(part, voice, kind, rows, loud, long, pan=0.0, accents=(0, 3, 6), up=0):
    """One row of eight notes for every bar; the accents stand three, three and two apart."""
    for bar, row in enumerate(rows):
        row = row.split()
        assert len(row) == 8, row
        for i, name in enumerate(row):
            if name != "-":
                part.add(voice, bar * 4 + i * 0.5, kind, pieces.pitch(name) + up, long, loud * (1.18 if i in accents else 0.86), pan * (1 if i % 2 else -1))


def part(wet=0.16, room_=1.1, **levels):
    return pieces.Part(SAMPLES / SR / BEATS, BEATS, room_, wet, 0.0, **levels)


def hooves():
    """From the gate on: a rider of the post on a hard road. Hooves, a hand drum under them, and a wooden bar on the second and fourth."""
    p = part(hoof=-2, wood=-8)
    low = ["9.....7...6.....", "9.....7.5...8...", "9.....7...6.....", "9.....7.6...7.5.", "9.....7...6.....", "9.....7.5...8...", "9.....7...6.....", "9...7...8...8.8."]
    hoof_ = ["..35 6.35 ..36 7.35", "..35 6.35 ..36 7.46", "..35 6.35 ..36 7.35", "..35 6.46 ..46 7566", "..35 6.35 ..36 7.35", "..35 6.35 ..36 7.46", "..35 6.35 ..36 7.35", "..56 6.56 ..67 7788"]
    strokes(p, "low", "frame", (42,), low, -0.05)
    strokes(p, "hoof", "hoof", (78, 73), hoof_, 0.22)
    strokes(p, "wood", "wood", (66,), ["....6.......7..."] * 7 + ["....6.......7.7."], -0.25)
    return p


def strings():
    """With bronze's pace: low strings that run along."""
    p = part(high=-5)
    steps(p, "low", "stroke", ["F#2 - F#2 C#3 F#2 - F#2 C#3", "F#2 - F#2 C#3 F#2 B2 C#3 B2", "F#2 - F#2 C#3 F#2 - F#2 C#3", "B2 - B2 F#3 C#3 - C#3 G#2",
                                "F#2 - F#2 C#3 F#2 - F#2 C#3", "F#2 - F#2 C#3 F#2 B2 C#3 B2", "B2 - B2 F#3 B2 - B2 F#3", "C#3 - C#3 G#2 C#3 B2 G#2 C#3"], 0.72, 0.34, 0.12)
    steps(p, "high", "stroke", ["- F#3 - - F#3 - - F#3", "- F#3 - - F#3 - G#3 -"] * 3 + ["- F#3 - - F#3 - - F#3", "- G#3 - - G#3 - G#3 B3"], 0.55, 0.28, 0.35)
    return p


def plucked():
    """With silver's: gut strings above it, in threes against the fours."""
    p = part(0.2, 1.4, bars=-5)
    rows = ["F#4 C#5 B4 F#4 C#5 B4 G#4 C#5", "F#4 C#5 B4 F#4 C#5 F#5 C#5 B4", "F#4 C#5 B4 F#4 C#5 B4 G#4 C#5", "B4 F#5 C#5 B4 G#5 F#5 C#5 B4",
            "F#4 C#5 B4 F#4 C#5 B4 G#4 C#5", "F#4 C#5 B4 F#4 C#5 F#5 C#5 B4", "B4 F#5 C#5 B4 F#5 C#5 B4 F#5", "C#5 G#5 F#5 C#5 G#5 F#5 C#5 G#4"]
    steps(p, "gut", "lute", rows, 0.62, 0.5, 0.28)
    steps(p, "bars", "wood", [" ".join(n if i in (0, 3, 6) else "-" for i, n in enumerate(row.split())) for row in rows], 0.5, 0.5, -0.35)
    return p


def post_horn():
    """With gold's: the horn of the post, which calls and is answered from the other side, and a great drum under it."""
    p = part(0.24, 1.7, bright=-6, answer=-3, drum=-5, bowl=-9)
    call = "F#4/.5 F#4/.25 F#4/.25 C#5/1.5 B4/.5 C#5/1 | -/4 | -/4 | -/4 | F#4/.5 F#4/.25 F#4/.25 C#5/1 F#5/2 | C#5/.5 F#5/.5 G#5/1.5 F#5/.5 C#5/1 | -/4 | -/2 F#4/.5 G#4/.5 C#5/1"
    reply = "-/4 | -/4 | F#4/.5 F#4/.25 F#4/.25 C#5/1.5 B4/.5 C#5/1 | -/2 G#4/.5 B4/.5 C#5/1 | -/4 | -/4 | B4/1.5 C#5/.5 F#5/2 | C#5/2 -/2"
    for voice, kind, text, loud, pan in (("call", "horns", call, 0.8, -0.3), ("bright", "trumpets", call, 0.6, -0.3), ("answer", "horns", reply, 0.6, 0.4)):
        at = 0.0
        for word in text.replace("|", " ").split():
            name, long = word.split("/")
            if name != "-":
                p.add(voice, at, kind, pieces.pitch(name), float(long) * 0.84, loud + (0.06 if at % 4 == 0 else 0), pan)
            at += float(long)
        assert at == BEATS, at
    for bar in range(8):
        p.add("drum", bar * 4, "drum", 42, 1.0, 0.9 if bar % 2 == 0 else 0.7)
        p.add("bowl", bar * 4, "bowl", 78 if bar % 4 < 3 else 80, 3.0, 0.5, 0.15)
    return p


BEAT = {"Music_MileBeat": (hooves, -13.0), "Music_MileBronze": (strings, -15.0), "Music_MileSilver": (plucked, -16.0), "Music_MileGold": (post_horn, -14.5)}


def loop(job):
    """One voice of the beat, as make_drum.py makes its march."""
    name, folder = job
    maker, loud = BEAT[name]
    p = maker()
    notes = {note: instruments.play(note) for played_ in p.voices.values() for _, note, _, _ in played_}
    rng = np.random.default_rng(20261510 + list(BEAT).index(name))
    dry = pieces.mixed(p.voices, p.levels, notes, SAMPLES)
    wet = np.stack([hall(rng, side, p.room, p.wet, 3200.0, circle=True) for side in dry.T], axis=1)
    return finish(name, folder, "Music", wet, loud)


def finish(name, folder, home, data, loud):
    data = data - data.mean(axis=0)
    for _ in range(3):
        data, deepest, often = pieces.tame(data * 10 ** ((loud - pieces.level_of(data)) / 20), 0.78)
    pieces.write(folder or os.path.join(synth.AUDIO, home), name, data)
    return "%-20s %6.2f s %6.1f LUFS, peaks turned down by up to %.1f dB" % (name, data.shape[0] / SR, pieces.level_of(data), -deepest)


# ---- The air of the stage ------------------------------------------------------------------------------------------------------------

CALLS = (  # second, side, how loud, the call: (second, key, length)
    (9.5, -0.65, 0.72, ((0.0, 61, 0.16), (0.24, 66, 0.16), (0.48, 66, 0.34), (0.98, 73, 0.62))),
    (32.0, 0.55, 0.75, ((0.0, 66, 0.3), (0.45, 73, 0.18), (0.7, 71, 0.18), (0.95, 73, 0.7))),
)
ANSWERS_AFTER = 3.3


def far_horn(r, call, echo):
    """A post horn on the other side of the hills: only its middle is left. echo: the one that answers it is glass."""
    t = seconds(3.4)
    x = one(played(t, [(at + 0.004, "trumpets", key, long, 0.55, 1.0) for at, key, long in call]) + 0.8 * played(t, [(at, "horns", key, long, 0.6, 1.0) for at, key, long in call]))
    x = x - resonate(x, [(120, 1.0)], 0.8, 0.0)
    if echo:
        tones_ = sorted({instruments.hz(key) for _, key, _ in call})
        x = 0.45 * one(resonate(x, [(f, 1.0) for f in tones_] + [(2 * f, 0.6) for f in tones_], 30, 0.08))
        for at, key, long in call:
            x += 0.5 * glass(r, t, at + 0.01, 2 * instruments.hz(key), 0.5 + long, 1.0) * (0.6 + 0.4 * long)
    dark = np.fft.rfft(x, 2 * t.size) / (1 + (np.fft.rfftfreq(2 * t.size, 1 / SR) / (1500.0 if echo else 1900.0)) ** 3)
    return one(np.fft.irfft(dark, 2 * t.size)[: t.size])


def post_road(r):
    """48 s: an evening wind over a road nobody mends, wires that hum in it, each on a tone of its own that stays where it is, a loose one that
    ticks against its post, and twice, far off, a horn, and a moment later the same call from the other side. Nobody is there to blow it."""
    length = 48.0
    t = seconds(length)
    turn = 2 * np.pi * t / length
    gust = np.clip(0.5 + 0.2 * np.sin(3 * turn + 2.2) + 0.17 * np.sin(5 * turn + 0.4) + 0.13 * np.sin(8 * turn + 4.0), 0, 1)
    out = []
    for side, phase in ((0, 0.0), (1, 0.7)):
        x = 0.75 * band(r, t.size, 45, 170) * (0.5 + 0.5 * gust)
        x += 0.8 * sweep(r, t.size, 360 * 2 ** (0.7 * np.sin(3 * turn + 2.0 + phase)), 0.95) * (0.25 + 0.75 * gust)
        x += 0.1 * band(r, t.size, 2000, 5200) * gust ** 2
        # The wires: each its own gust, and its own tone, which swells and fades but never moves.
        for i, (key, loud) in enumerate(((54, 0.5), (61, 0.55), (66, 0.5), (68, 0.28), (73, 0.24), (78, 0.1))):
            near = np.clip(0.45 + 0.55 * np.sin((2 + i) * turn + 1.7 * i + phase), 0, 1) * gust
            pan = 0.5 + (0.38 if i % 2 == side else -0.38)
            f = instruments.hz(key)
            hiss = resonate(band(r, t.size, 100, 2600), [(f, 1.0), (2 * f, 0.35)], 25, 0.0)
            hum = sum(s * np.sin(2 * np.pi * np.round(f * q * length) / length * t + r.uniform(0, 6.28)) for q, s in ((1, 1.0), (2, 0.3), (3, 0.1)))
            hum = hum * (0.6 + 0.3 * np.clip(band(r, t.size, 0.2, 1.1), -2, 2)) + 0.45 * hiss / np.std(hiss)
            x += 0.95 * loud * np.sqrt(pan) * hum * near ** 1.5
        out.append(x)
    shared = 0.2 * (out[0] + out[1])
    out = [0.84 * c + shared for c in out]
    loud = float(np.std(out[0]))

    def put(x, at, side, later=0.0006):
        place(out[0], x, at + max(0.0, later * side), np.sqrt(0.5 - side / 2))
        place(out[1], x, at + max(0.0, -later * side), np.sqrt(0.5 + side / 2))

    for at, count, side, gain in ((3.1, 3, 0.7, 0.9), (6.9, 2, 0.7, 0.6), (17.2, 4, -0.5, 0.9), (23.6, 2, 0.3, 0.6), (28.3, 3, 0.7, 0.8), (41.0, 4, -0.6, 0.9), (45.3, 2, 0.5, 0.6)):
        # A loose wire on its post.
        s = seconds(0.3 * count + 0.6)
        x = np.zeros(s.size)
        for i in range(count):
            when, much = 0.01 + 0.27 * i * r.uniform(0.9, 1.1), r.uniform(0.5, 1.0) * 0.85 ** i
            x += much * (ring(s, when, 740 * r.uniform(0.99, 1.01), [(1, 1, 0.22), (2.41, 0.5, 0.1), (3.9, 0.25, 0.05)]) + 0.8 * wood(r, s, when, 300, 0.06))
        put(1.1 * gain * loud * one(x), at, side)
    for at, long, low, high, side, gain in ((1.0, 1.1, 16, 34, -0.5, 0.8), (14.6, 1.5, 12, 30, 0.6, 0.9), (20.4, 0.8, 34, 16, -0.7, 0.7), (26.2, 1.3, 14, 36, 0.2, 0.9), (38.4, 1.6, 12, 28, -0.4, 0.9), (43.1, 0.8, 30, 14, 0.7, 0.7)):
        # Roots that draw tighter round something.
        s = seconds(long + 0.2)
        put(1.3 * gain * loud * creak(r, s, 0.03, long, low, high, (170 * r.uniform(0.9, 1.2), 420, 900)), at, side)
    out = [press(hall(r, c, 2.6, 0.26, 2600, circle=True), 1.1) for c in out]
    far = [np.zeros(t.size), np.zeros(t.size)]
    for at, side, gain, call in CALLS:
        for echo, when, where, much in ((False, at, side, 1.0), (True, at + ANSWERS_AFTER, -side, 0.7)):
            x = much * gain * far_horn(r, call, echo)
            place(far[0], x, when, np.sqrt(0.5 - where / 2))
            place(far[1], x, when, np.sqrt(0.5 + where / 2))
    far = [hall(r, c, 4.2, 0.62, 2200, circle=True) for c in far]
    top = max(np.abs(c).max() for c in far)
    return [c / np.std(out[0]) + 3.4 * f / top for c, f in zip(out, far)]


def bed(job):
    name, folder = job
    return finish(name, folder, "Ambience", np.stack(post_road(np.random.default_rng(20261520)), axis=1), -15.0)


if __name__ == "__main__":
    words = sys.argv[1:]
    target = None
    if "--to" in words:
        i = words.index("--to")
        target = words[i + 1]
        words = words[:i] + words[i + 2:]
        os.makedirs(target, exist_ok=True)
    kinds = [w for w in words if w in ("sounds", "beat", "air")]
    names = [w.lower() for w in words if w not in kinds]
    wants = lambda kind, name: not words or kind in kinds or any(n in name.lower() for n in names)
    with ProcessPoolExecutor(6) as pool:
        jobs = [pool.submit(make, (n, k, target)) for n in MINE if wants("sounds", n) for k in range(make_fight.SOUNDS[n][3])]
        jobs += [pool.submit(loop, (n, target)) for n in BEAT if wants("beat", n)]
        if wants("air", "Ambience_Mile"):
            jobs.append(pool.submit(bed, ("Ambience_Mile", target)))
        for job in jobs:
            print(job.result(), flush=True)
