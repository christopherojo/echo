"""The Drum Captain's sounds: her war drum, both skins, and what happens to it, the people on the stands, and the march they came to hear.
Made like the fighting sounds (see make_fight.py) and the music (see make_pieces.py).

  python make_drum.py [part of a name ...] [--to FOLDER]   (Blender's python, see synth.py; two minutes for all)

They lie in Audio/DrumCaptain and belong to her prefab alone, not to the AudioLibrary. The right skin is a fourth lower than the left one, so
that one hears where in the bar one is; a stroke is dry at its start, for its place in time has to be plain.

The march (DrumMusic_1 to _3, one for each part of the fight) is a circle of 16 bars on her beat, to the sample: DrumMusic.cs lays it under her
drum. She plays the great drum herself, so there is none in it, and the bar on which she leaves out a stroke has a hole there too. Every four
bars a new section begins, for after a break it goes on from the next one. Brass and voices follow the rule of instruments.py: no pitch moves."""
import os
import sys
import zlib
from concurrent.futures import ProcessPoolExecutor

import numpy as np

import instruments
import make_fight as fight
import make_pieces as pieces
import synth
from instruments import hz
from make_fight import SR, air, crack, one, steel, thud, wood
from synth import band, curve, grains, hall, resonate, ring, seconds, strike, tone

OUT = os.path.join(synth.AUDIO, "DrumCaptain")
SOUNDS = {}


def sound(name, level, length, takes=1):
    def keep(maker):
        SOUNDS[name] = (maker, level, length, takes)
        return maker
    return keep


# A round skin's own tones, against its lowest; the first dies soonest, for it pushes the most air.
SKIN = ((1.0, 1.0, 0.75), (1.59, 0.55, 1.0), (2.14, 0.33, 0.8), (2.65, 0.2, 0.6), (3.16, 0.12, 0.4))


def skin(r, t, at, base, long, hard=1.0, bend=0.35):
    """A great drum: the beater's knock, the skin that gives and comes back, the barrel under it."""
    x = np.clip(t - at, 0, None)
    out = np.zeros(t.size)
    for ratio, strength, decay in SKIN:
        f = base * ratio * r.uniform(0.995, 1.005) * (1 + bend * np.exp(-x / 0.028))
        out += strength * np.sin(2 * np.pi * np.cumsum(np.where(t < at, 0, f)) / SR) * strike(t, at, long * decay, 0.0012)
    knock = one(band(r, t.size, 260, 1500) * strike(t, at, 0.05, 0.0006))
    slap = one(band(r, t.size, 1800, 5200) * strike(t, at, 0.022, 0.0004))
    barrel = one(resonate(band(r, t.size, 80, 700) * strike(t, at, 0.12, 0.001), ((118, 1.0), (196, 0.7), (331, 0.5)), 14))
    return one(out) + 0.42 * hard * knock + 0.2 * hard * slap + 0.35 * barrel


def valley(r, x, mix=0.16):
    """The mountain answers."""
    return hall(r, one(x), 2.2, mix, 1500.0)


@sound("DrumRight", -15.5, 1.5, 3)
def _(r, t, k):
    return valley(r, skin(r, t, 0.002, 61.0, 0.95, 1.5))


@sound("DrumLeft", -15.5, 1.4, 3)
def _(r, t, k):
    return valley(r, skin(r, t, 0.002, 81.5, 0.85, 1.1))


@sound("DrumBoth", -12.5, 2.2)
def _(r, t, k):
    x = skin(r, t, 0.002, 54.0, 1.35, 1.2) + 0.7 * skin(r, t, 0.006, 81.5, 1.0) + 0.25 * steel(r, t, 0.004, 310, 0.5, bright=0.7)
    return valley(r, x, 0.24)


@sound("DrumFaint", -22.0, 1.3, 2)
def _(r, t, k):
    # Tired, before the fight: more skin than beater.
    return valley(r, skin(r, t, 0.004, 61.0 if k == 0 else 78.0, 0.8, 0.35, 0.2), 0.35)


@sound("DrumTap", -20.0, 0.34, 4)
def _(r, t, k):
    # One of the many of a roll.
    return skin(r, t, 0.002, 61.0 if k % 2 == 0 else 81.5, 0.24, 0.8, 0.25)


@sound("DrumWrong", -14.5, 0.8, 3)
def _(r, t, k):
    # The skin has been struck with an edge, in the wrong place at the wrong time: it chokes, flaps and goes flat.
    x = np.clip(t - 0.002, 0, None)
    f = 132 * r.uniform(0.96, 1.04) * (1 - 0.34 * np.clip(x / 0.32, 0, 1)) * (1 + 0.03 * np.sin(2 * np.pi * 23 * x))
    moan = np.sin(2 * np.pi * np.cumsum(f) / SR) + 0.6 * np.sin(2 * np.pi * np.cumsum(f * 1.47) / SR)
    flap = np.tanh(5 * moan * (0.6 + 0.4 * np.sin(2 * np.pi * 31 * x))) * strike(t, 0.002, 0.42, 0.002)
    return one(flap) + 0.7 * crack(r, t, 0.001, 0.05, 500, 3200) + 0.35 * wood(r, t, 0.004, 410, 0.08) + 0.3 * one(band(r, t.size, 900, 3000) * strike(t, 0.05, 0.3, 0.02))


@sound("DrumTight", -14.0, 0.7, 2)
def _(r, t, k):
    # The blade is thrown back by a skin as hard as a board.
    x = np.clip(t - 0.002, 0, None)
    f = 175 * (1 + 0.9 * np.exp(-x / 0.03))
    return 0.9 * one(np.sin(2 * np.pi * np.cumsum(f) / SR) * strike(t, 0.002, 0.22, 0.0008)) + 0.8 * crack(r, t, 0.001, 0.04, 900, 6500) + 0.45 * steel(r, t, 0.003, 720, 0.45)


@sound("DrumLost", -13.5, 1.9)
def _(r, t, k):
    # Both skins at once in the wrong moment, the beaters knock against the barrel, each later than the last.
    out = 1.0 * skin(r, t, 0.002, 74.0, 0.7, 1.2, 0.8)
    for at, base, loud in ((0.19, 292, 0.6), (0.33, 331, 0.45), (0.61, 270, 0.5), (1.02, 305, 0.3)):
        out += loud * wood(r, t, at, base, 0.13) + loud * 0.5 * thud(t, at, 150, 92, 0.16)
    x = np.clip(t - 0.05, 0, None)
    f = curve(x, (0, 118), (0.5, 96), (1.6, 58))
    out += 0.5 * one(np.tanh(3 * tone(t, f)) * strike(t, 0.05, 1.5, 0.08))
    return valley(r, out, 0.2)


@sound("DrumBoot", -21.0, 0.4, 3)
def _(r, t, k):
    # An iron boot in trodden snow; on the beat that isn't struck it is all there is to hear.
    snow = one(band(r, t.size, 700, 4200) * grains(r, t.size, 900, 0.003) * strike(t, 0.004, 0.2, 0.012))
    return 0.8 * thud(t, 0.002, 120, 62, 0.16) + 0.45 * snow + 0.16 * steel(r, t, 0.004, 540, 0.16)


@sound("DrumRank", -17.5, 0.6, 3)
def _(r, t, k):
    # Five pairs of boots that were once one step.
    out = np.zeros(t.size)
    for _ in range(9):
        at = 0.004 + abs(r.normal(0, 0.022))
        out += r.uniform(0.5, 1) * thud(t, at, 135, 66, 0.15) + 0.2 * r.uniform(0.3, 1) * steel(r, t, at + 0.004, r.uniform(420, 900), 0.2)
    return one(out) + 0.5 * one(band(r, t.size, 800, 3800) * grains(r, t.size, 1500, 0.003) * strike(t, 0.004, 0.28, 0.015))


@sound("DrumBlast", -14.0, 1.4)
def _(r, t, k):
    # What leaves the skins at a Broadside: the air itself, and snow.
    return one(air(r, t, 0.05, 0.04, 1.0, 500, 1500, 1.0, 0.25)) + 0.7 * thud(t, 0.002, 130, 42, 0.6, 0.06)


@sound("DrumDown", -14.5, 1.6)
def _(r, t, k):
    # At the end it is set down in the snow, and hums a while.
    x = skin(r, t, 0.02, 57.0, 1.5, 0.3, 0.1) + 0.8 * thud(t, 0.004, 110, 48, 0.3) + 0.3 * wood(r, t, 0.012, 180, 0.2)
    return valley(r, x, 0.3)


# ---- The people on the stands ----------------------------------------------------------------------------------------------------

# Where a mouth sounds for a vowel (Hz, strength).
VOWELS = {
    "ah": ((720, 1.0), (1150, 0.75), (2550, 0.28)), "eh": ((560, 1.0), (1750, 0.6), (2500, 0.3)), "oh": ((470, 1.0), (840, 0.7), (2400, 0.12)),
    "oo": ((320, 1.0), (720, 0.45), (2300, 0.06)), "hm": ((240, 1.0), (560, 0.2)),
}
MEN, WOMEN = (105, 175), (200, 320)


def voices(r, t, count, spread, shape, bend, vowels, who=(MEN, MEN, WOMEN), rough=0.25, at=0.0, breath=0.3):
    """Many throats at once, none of them together. Each comes in within spread seconds (most of them early) and lives its own time.
    shape: (share of its time, loudness) points; bend: (share of its time, times its own pitch) points."""
    out = np.zeros(t.size)
    groups = {vowel: np.zeros(t.size) for vowel in vowels}
    names = list(groups)
    for i in range(count):
        start = at + 0.004 + spread * r.random() ** 1.5
        long = (t[-1] - start) * r.uniform(0.7, 1.0)
        x = np.clip((t - start) / long, 0, 1)
        low, high = who[i % len(who)]
        f = r.uniform(low, high) * curve(x, *bend) * (1 + 0.012 * band(r, t.size, 3, 9)) * r.uniform(0.93, 1.07)
        phase = np.cumsum(f) / SR + r.random()
        buzz = 2 * (phase % 1) - 1
        if i % 3 == 0:
            buzz *= 1 - rough * np.clip(0.6 + 0.6 * band(r, t.size, 25, 60), 0, 1)
        loud = curve(x, *shape) * (t >= start) * r.uniform(0.4, 1.0)
        groups[names[i % len(names)]] += buzz * loud
        out += loud
    air_ = band(r, t.size, 500, 4200) * out / np.sqrt(count)
    sung = sum(one(resonate(g, VOWELS[v], 5.0, 0.03)) for v, g in groups.items())
    return one(sung) + breath * one(air_)


def court(r, x, mix=0.34):
    """From over there: round a wide ring of stone, under the open sky."""
    return hall(r, one(x), 1.5, mix, 2600.0)


def many(r, t, at, count, spread, one_of):
    """The same small thing done by many people who mean the same moment."""
    out = np.zeros(t.size)
    for _ in range(count):
        out += r.uniform(0.3, 1.0) * one_of(max(0.001, at + r.normal(0, spread)))
    return one(out)


def hands(r, t, at, count, spread):
    """Mittens and bare hands."""
    noise = [band(r, t.size, low, high) for low, high in ((500, 1500), (800, 2300), (350, 1000))]
    return many(r, t, at, count, spread, lambda a: noise[r.integers(3)] * strike(t, a, r.uniform(0.03, 0.07), 0.0008))


@sound("DrumCrowdCheer", -17.0, 2.6, 3)
def _(r, t, k):
    x = voices(r, t, 54, 0.35, ((0, 0), (0.12, 1), (0.5, 0.8), (1, 0)), ((0, 1.15), (0.2, 1.5), (1, 1.1)), ("ah", "eh"), (MEN, WOMEN, WOMEN))
    return court(r, x + 0.22 * hands(r, t, 1.0, 110, 0.4))


@sound("DrumCrowdRoar", -14.5, 3.4, 2)
def _(r, t, k):
    # She has caught somebody, or the first stroke falls: all of them, from the belly.
    x = voices(r, t, 72, 0.28, ((0, 0), (0.1, 1), (0.45, 0.85), (1, 0)), ((0, 1.0), (0.15, 1.35), (0.6, 1.2), (1, 0.95)), ("ah", "oh"), (MEN, MEN, WOMEN), 0.5)
    under = one(band(r, t.size, 45, 130) * curve(t, (0, 0), (0.25, 1), (1.4, 0.7), (3.4, 0)))
    return court(r, x + 0.3 * under)


@sound("DrumCrowdGasp", -17.5, 1.5, 2)
def _(r, t, k):
    # A breath drawn in by three hundred, and a low "oh".
    draw = one(synth.sweep(r, t.size, curve(t, (0, 700), (0.3, 1900), (1.5, 1900)), 0.8) * curve(t, (0, 0), (0.05, 0.4), (0.27, 1), (0.36, 0), (1.5, 0)))
    x = voices(r, t, 44, 0.12, ((0, 0), (0.1, 1), (0.4, 0.5), (1, 0)), ((0, 1.25), (0.25, 1.1), (1, 0.82)), ("oh",), at=0.3)
    return court(r, 0.8 * draw + x)


@sound("DrumCrowdClap", -19.0, 0.55, 4)
def _(r, t, k):
    # On her beat, so nearly together: a wide clap would blur the time.
    return court(r, hands(r, t, 0.022, 170, 0.011), 0.24)


@sound("DrumCrowdHands", -22.0, 0.5, 3)
def _(r, t, k):
    # The slow clap of the few who begin it.
    return court(r, hands(r, t, 0.018, 16, 0.009), 0.3)


@sound("DrumCrowdBoo", -18.0, 2.1, 2)
def _(r, t, k):
    return court(r, voices(r, t, 46, 0.4, ((0, 0), (0.15, 1), (0.7, 0.8), (1, 0)), ((0, 1.1), (0.2, 1.0), (1, 0.78)), ("oo", "oh"), (MEN, MEN, WOMEN), 0.35, breath=0.12))


@sound("DrumCrowdStamp", -17.0, 0.7, 4)
def _(r, t, k):
    # Boots on old boards over stone.
    boards = [(r.uniform(150, 330), r.uniform(0.05, 0.1)) for _ in range(12)]
    def boot(a):
        base, long = boards[r.integers(12)]
        return thud(t, a, 120, 58, 0.2) + 0.35 * wood(r, t, a, base, long, 0.6)
    return court(r, many(r, t, 0.028, 70, 0.013, boot), 0.26)


@sound("DrumCrowdThrow", -17.0, 1.3, 2)
def _(r, t, k):
    # "Hey!", and a hundred arms.
    x = voices(r, t, 50, 0.07, ((0, 0), (0.12, 1), (0.35, 0.7), (0.6, 0), (1, 0)), ((0, 1.1), (0.25, 1.5), (0.6, 1.2), (1, 1.2)), ("eh", "ah"))
    return court(r, x + 0.5 * air(r, t, 0.42, 0.25, 0.6, 350, 1300))


@sound("DrumCrowdWave", -18.0, 3.0, 2)
def _(r, t, k):
    # It comes round the stands, and goes by.
    x = voices(r, t, 60, 1.0, ((0, 0), (0.45, 1), (0.6, 0.9), (1, 0)), ((0, 0.9), (0.5, 1.45), (1, 0.95)), ("oh", "ah"), (MEN, WOMEN, WOMEN))
    return court(r, x)


@sound("DrumCrowdAnswer", -17.5, 1.9, 3)
def _(r, t, k):
    # Those who cheer for the two in the court: fewer, brighter, children among them.
    x = voices(r, t, 32, 0.22, ((0, 0), (0.14, 1), (0.5, 0.75), (1, 0)), ((0, 1.1), (0.22, 1.5), (1, 1.15)), ("eh", "ah"), (WOMEN, WOMEN, (300, 420), MEN), 0.1)
    return court(r, x)


@sound("DrumCrowdSigh", -21.0, 3.8)
def _(r, t, k):
    # At the end: a long breath let go.
    x = voices(r, t, 40, 0.8, ((0, 0), (0.25, 1), (0.5, 0.6), (1, 0)), ((0, 1.08), (0.4, 1.0), (1, 0.86)), ("ah", "oo"), rough=0.0, breath=0.75)
    return court(r, x, 0.45)


def murmur():
    """People who talk while they wait: a circle of twelve seconds, both sides different."""
    r = np.random.default_rng(20261231)
    size = 12 * SR
    sides = [np.zeros(size), np.zeros(size)]
    for i in range(150):
        # One says something: a few syllables, then listens.
        low, high = MEN if i % 5 < 3 else WOMEN
        t = seconds(r.uniform(0.8, 2.2))
        beats = r.uniform(3.5, 5.5)
        loud = np.clip(np.sin(np.pi * beats * t + r.random() * 6), 0, 1) ** 0.7 * np.clip(np.sin(np.pi * t / t[-1]), 0, 1) ** 0.5
        f = r.uniform(low, high) * curve(t, (0, 1.08), (t[-1] * 0.4, 1.0), (t[-1], 0.86)) * (1 + 0.03 * np.sin(np.pi * beats * t))
        buzz = 2 * ((np.cumsum(f) / SR) % 1) - 1
        said = one(resonate(buzz * loud, VOWELS[("ah", "eh", "oh", "oo")[r.integers(4)]], 5.0, 0.03) + 0.05 * band(r, t.size, 600, 3500) * loud)
        near, pan = r.uniform(0.25, 1.0), r.uniform(0.1, 0.9)
        at = r.uniform(0, 12)
        synth.place(sides[0], said, at, near * np.cos(pan * np.pi / 2))
        synth.place(sides[1], said, at, near * np.sin(pan * np.pi / 2))
    return np.stack([hall(r, side, 1.8, 0.55, 1800.0, circle=True) for side in sides], axis=1)


# ---- The march -------------------------------------------------------------------------------------------------------------------


def brass(rng, key, long, loud, mouth, top):
    """Three players of one part. The harder they blow, the more of the upper tones there are, and these come last and go first."""
    t = seconds(long + 0.16)
    out = np.zeros(t.size)
    for p in range(3):
        f = hz(key) * 2 ** (0.9 * (p - 1) / 1200)
        late = 0.004 * p
        env = np.clip((t - late) / 0.035, 0, 1) * (0.78 + 0.22 * np.exp(-np.clip(t - late - 0.035, 0, None) / 0.12)) * np.clip((long + 0.12 - t) / 0.11, 0, 1)
        for k in range(1, 26):
            fk = f * k
            if fk > 7000:
                break
            strength = (0.35 + np.exp(-((np.log2(fk / mouth) / 0.95) ** 2))) / (1 + (fk / (top * (0.55 + 0.6 * loud))) ** 3)
            out += strength * env ** (1 + 0.22 * (k - 1)) * np.sin(2 * np.pi * fk * t + 0.7 * p * k)
    tongue = band(rng, t.size, mouth * 0.7, mouth * 3) * strike(t, 0.0, 0.05, 0.004)
    return out / np.abs(out).max() + 0.05 * loud * tongue


def horns(rng, key, long, loud):
    return brass(rng, key, long, loud, 420, 1500)


def trumpets(rng, key, long, loud):
    return brass(rng, key, long, loud, 950, 2600)


def folk(rng, keys, long, loud):
    """Voices on "ah" that come in firmly and stand."""
    mouth = lambda f: 0.06 + np.exp(-((np.log2(f / 620) / 0.42) ** 2)) + 0.5 * np.exp(-((np.log2(f / 1080) / 0.28) ** 2)) + 0.1 * np.exp(-((np.log2(f / 2500) / 0.25) ** 2))
    x = instruments.held(rng, keys, long, min(0.14, long * 0.4), 0.3, lambda f: [(k, mouth(f * k) / k ** 0.7) for k in range(1, 20) if f * k < 3200], 3, 1.2)
    size = SR // 20
    quiet = np.convolve(np.abs(x), np.ones(size) / size, "same")
    return x + 0.16 * band(rng, x.size, 500, 2600) * quiet


def shout(rng, keys, long, loud):
    """One "ho!" from all of them, on their notes."""
    x = folk(rng, keys, 0.16, loud)
    return x * np.exp(-np.arange(x.size) / SR / 0.16)


def field(rng, key, long, loud):
    """The marching drum with its gut strings: a crack, a rattle, a little body."""
    t = seconds(0.4)
    body = np.sin(2 * np.pi * (hz(key) * t + 1.2 * (1 - np.exp(-t / 0.015)))) * np.exp(-24 * t)
    rattle = band(rng, t.size, 700, 3400) * (strike(t, 0.0, 0.10 + 0.08 * loud, 0.0008) + 0.25 * strike(t, 0.012, 0.16, 0.006))
    return body + 0.32 * rattle


instruments.KINDS.update(horns=horns, trumpets=trumpets, folk=folk, shout=shout, field=field)


def chords(names):
    """One for every bar."""
    return [(bar * 4, name, 4) for bar, name in enumerate(names.split())]


def notes_of(text, first=0):
    """(beat, key, beats) of a tune written as in make_pieces.py; t is a third of a beat."""
    at = first
    for word in text.replace("|", " ").split():
        name, long = word.split("/")
        long = 1 / 3 if long == "t" else float(long)
        yield at, pieces.pitch(name), long
        at += long


def blown(part, voice, kind, text, loud, pan, up=0, first=0):
    """A tune with breath in it: every note a little shorter than written, and the first of a bar marked."""
    for at, key, long in notes_of(text, first):
        part.add(voice, at, kind, key + up, long * 0.86, loud + (0.08 if at % 4 == 0 else 0), pan)


def sing(part, text, first, loud):
    """Men and women, an octave apart."""
    for at, key, long in notes_of(text, first):
        part.add("sung", at, "folk", (key - 12, key), long * 0.94, loud, 0.05)


def drums(part, usual, fourth):
    """The marching drum, bar after bar: (beat, strength). Every fourth bar leads into the next section."""
    for bar in range(16):
        for at, loud in fourth if bar % 4 == 3 else usual:
            part.add("field", bar * 4 + at, "field", 53, 0.4, loud, 0.22)


def engine(part, names, strokes):
    """Low strings under it: (beat, keys above the bass of the chord, strength)."""
    for at, name, _ in chords(names):
        for off, up, loud in strokes:
            part.add("engine", at + off, "stroke", pieces.bass(name, 28) + up, 0.45, loud, -0.18)


THEME = ("E4/1.5 B4/.5 B4/2 | A4/1 G4/.5 A4/.5 B4/2 | C5/1.5 B4/.5 A4/1 G4/1 | F#4/3 B3/1 |"
         "E4/1.5 B4/.5 D5/2 | C5/1 B4/.5 A4/.5 G4/2 | A4/1 C5/1 B4/1 F#4/1 | E4/3 B3/1")


def march_in():
    """E minor. The horns bring the tune, the trumpets answer from the other side, and then the stands sing."""
    p = pieces.Part(35280 / SR, 64, 1.7, 0.24, 0.0, trumpets=-3, choir=-3, sung=-2, engine=-5, field=-7, low=-9)
    names = "Em G C B Em C Am Em G C Am G C D Am B"
    song = "G4/1 B4/1 D5/2 | E5/1.5 D5/.5 C5/2 | A4/1 C5/1 E5/2 | D5/1.5 C5/.5 B4/2 | C5/1.5 D5/.5 E5/2 | F#5/1.5 E5/.5 D5/2 | E5/1 D5/.5 C5/.5 B4/2 | F#4/2 B4/2"
    blown(p, "tune", "horns", THEME, 0.8, -0.15, -12)
    blown(p, "tune", "horns", THEME, 0.62, -0.05)
    for bar, notes in ((3, "B4/t B4/t B4/t F#5/1"), (7, "B4/t B4/t B4/t E5/1"), (15, "B4/t B4/t B4/t D#5/t D#5/t D#5/t F#5/1")):
        blown(p, "trumpets", "trumpets", notes, 0.85, 0.3, 0, bar * 4 + 1)
    blown(p, "trumpets", "trumpets", " ".join(song.split("|")[4:]), 0.7, 0.25, 0, 48)
    sing(p, song, 32, 0.75)
    p.far("choir", "folk", chords(names)[4:8], 50, 3, 0.5)
    p.ground("low", "low", chords(names), 28, 0.5, -0.1)
    engine(p, names, ((0, 0, 0.9), (1.5, 0, 0.5), (2, 7, 0.7), (3, 0, 0.75), (3.5, 0, 0.5)))
    drums(p, ((0, 0.9), (1, 0.7), (1.5, 0.35), (1.75, 0.35), (2, 0.85), (3, 0.7), (3.25, 0.3), (3.5, 0.4), (3.75, 0.35)),
          ((0, 0.9), (1, 0.7), (2, 0.8), (2.5, 0.4), (2.75, 0.4), (3, 0.7), (3.25, 0.5), (3.5, 0.6), (3.75, 0.7)))
    return "DrumMusic_1", 35280, -11.8, p


def short_bar():
    """The third stroke is missing, so nothing begins there: every note of the tune falls on the first, the second or the fourth."""
    p = pieces.Part(31752 / SR, 64, 1.7, 0.24, 0.0, trumpets=-3, shout=-6, choir=-6, engine=-4, field=-7, low=-9)
    names = "Em G Am B Em G Am B C G F B Em Am F B"
    tune = ("E4/1 B4/2 A4/1 | G4/1 A4/2 B4/1 | C5/1 C5/2 B4/.5 A4/.5 | B4/1 F#4/3 | E4/1 B4/2 C5/1 | D5/1 C5/2 B4/1 | A4/1 E5/2 D5/.5 C5/.5 | B4/3 B3/1 |"
            "E5/1 E5/2 D5/1 | D5/1 B4/2 G4/1 | F4/1 A4/2 C5/1 | B4/1 B4/2 F#4/1 | E5/1 G5/2 F#5/1 | E5/1 D5/2 C5/1 | C5/1 A4/2 F4/1 | B4/1 D#5/2 F#5/1")
    blown(p, "tune", "horns", tune, 0.85, -0.15, -12)
    blown(p, "tune", "horns", " ".join(tune.split("|")[:8]), 0.6, -0.05)
    blown(p, "trumpets", "trumpets", " ".join(tune.split("|")[8:]), 0.8, 0.28, 0, 32)
    for bar in (3, 7, 11):
        blown(p, "trumpets", "trumpets", "B4/.5 B4/.25 B4/.25", 0.8, 0.3, 0, bar * 4 + 3)
    for at, name, _ in chords(names):
        p.add("choir", at + 1, "folk", tuple(pieces.tones(name, 50, 3)), 1.8, 0.55)
        p.add("shout", at + 3, "shout", tuple(pieces.tones(name, 48, 4)), 0.3, 0.9, 0.1)
    p.ground("low", "low", chords(names), 28, 0.5, -0.1)
    engine(p, names, ((0, 0, 0.95), (0.5, 0, 0.5), (1, 7, 0.85), (3, 0, 0.9), (3.5, 0, 0.6)))
    drums(p, ((0, 0.9), (0.5, 0.35), (0.75, 0.4), (1, 0.9), (2.5, 0.25), (2.75, 0.35), (3, 1.0), (3.5, 0.5)),
          ((0, 0.9), (0.5, 0.35), (0.75, 0.4), (1, 0.9), (2.5, 0.3), (2.75, 0.4), (3, 1.0), (3.25, 0.5), (3.5, 0.7), (3.75, 0.6)))
    return "DrumMusic_2", 31752, -11.6, p


def two_camps():
    """The tune once more, twice as wide; then the other half of the stands answers, in G, for the two in the court."""
    p = pieces.Part(27342 / SR, 64, 1.7, 0.24, 0.0, trumpets=-1, shout=-7, sung=-2, choir=-6, engine=-4, field=-7, low=-9)
    names = "Em G C B Em C Am Em G D C D Em C Am B"
    song = ("G4/1 B4/1 D5/1 D5/.5 E5/.5 | F#5/1.5 E5/.5 D5/2 | E5/1 D5/1 C5/1 B4/1 | A4/1 B4/1 D5/2 | G4/1 B4/1 E5/1 E5/.5 F#5/.5 | G5/1.5 F#5/.5 E5/2 |"
            "F#5/1 E5/1 D#5/1 E5/1 | F#5/2 B4/1 B4/.5 B4/.5")
    blown(p, "tune", "horns", THEME, 0.85, -0.15, -12)
    blown(p, "trumpets", "trumpets", THEME, 0.8, 0.28)
    blown(p, "tune", "horns", song, 0.8, -0.15, -12, 32)
    blown(p, "trumpets", "trumpets", " ".join(song.split("|")[4:]), 0.8, 0.28, 0, 48)
    sing(p, song, 32, 0.8)
    for at, name, _ in chords(names):
        if at < 32:
            p.add("choir", at, "folk", tuple(pieces.tones(name, 50, 3)), 3.6, 0.55)
        for off, loud in ((3, 0.8), (3.5, 0.95)):
            p.add("shout", at + off, "shout", tuple(pieces.tones(name, 48, 4)), 0.3, loud, 0.1)
    p.ground("low", "low", chords(names), 28, 0.5, -0.1)
    engine(p, names, tuple((i * 0.5, 7 if i in (3, 6) else 12 if i == 5 else 0, 0.95 if i in (0, 7) else 0.7 if i % 2 == 0 else 0.5) for i in range(8)))
    drums(p, ((0, 0.9), (0.5, 0.35), (1, 0.8), (1.5, 0.35), (1.75, 0.35), (2, 0.9), (2.5, 0.4), (3, 0.9), (3.5, 1.0)),
          ((0, 0.9), (0.5, 0.35), (1, 0.8), (1.5, 0.4), (2, 0.9), (2.25, 0.4), (2.5, 0.5), (2.75, 0.5), (3, 0.9), (3.25, 0.5), (3.5, 1.0), (3.75, 0.6)))
    return "DrumMusic_3", 27342, -11.4, p


MARCH = {"DrumMusic_1": march_in, "DrumMusic_2": short_bar, "DrumMusic_3": two_camps}


def compose(name):
    """One circle of the march, as make_pieces.py puts its parts together."""
    title, beat, loud, part = MARCH[name]()
    size = beat * part.beats
    notes = {note: instruments.play(note) for played in part.voices.values() for _, note, _, _ in played}
    rng = np.random.default_rng(20261231)
    dry = pieces.mixed(part.voices, part.levels, notes, size)
    out = np.stack([hall(rng, side, part.room, part.wet, 3000.0, circle=True) for side in dry.T], axis=1)
    for _ in range(3):
        out *= 10 ** ((loud - pieces.level_of(out)) / 20)
        out, deepest, often = pieces.tame(out)
    return out, "peaks turned down by up to %.1f dB, %.1f %% of the time more than 1 dB" % (-deepest, often)


def last_chord():
    """She is beaten: everybody at once, an open fifth on D, and then only the voices. The game's own toll for a fallen boss is in D too."""
    size = int(7.0 * SR)
    rng = np.random.default_rng(7)
    out = np.zeros((size, 2))
    for kind, key, long, loud, share, pan in (
            ("horns", 38, 2.6, 0.95, 1.0, -0.2), ("horns", 45, 2.6, 0.9, 0.8, -0.1), ("horns", 50, 2.6, 0.95, 0.9, 0.1), ("trumpets", 62, 2.3, 0.9, 0.55, 0.3),
            ("trumpets", 69, 2.3, 0.85, 0.5, 0.35), ("folk", (50, 57, 62, 69), 4.2, 0.8, 0.9, 0.0), ("stroke", 26, 1.2, 1.0, 1.4, -0.1), ("low", 38, 3.4, 0.9, 1.3, 0.0),
            ("drum", 38, 1.0, 1.0, 2.6, 0.0), ("field", 53, 0.4, 1.0, 0.5, 0.2)):
        sound_ = instruments.play((kind, key, long, loud))
        angle = (pan + 1) * 0.25 * np.pi
        out[: sound_.size] += share * sound_[:, None] * np.array([np.cos(angle), np.sin(angle)])
    out = np.stack([hall(rng, side, 3.0, 0.36, 2600.0) for side in out.T], axis=1)
    out[-SR:] *= (0.5 + 0.5 * np.cos(np.linspace(0, np.pi, SR)))[:, None]
    out *= 10 ** ((-11.0 - pieces.blocks(out, SR).max()) / 20)
    out, deepest, _ = pieces.tame(out)
    return out, "peaks turned down by up to %.1f dB" % -deepest


def babble():
    out = murmur()
    out, deepest, _ = pieces.tame(out * 10 ** ((-24.0 - pieces.level_of(out)) / 20))
    return out, "peaks turned down by up to %.1f dB" % -deepest


WIDE = {**{name: (compose, (name,)) for name in MARCH}, "DrumMusicEnd": (last_chord, ()), "DrumCrowdMurmur": (babble, ())}


def make(job):
    name, k, to = job
    if name in WIDE:
        maker, given = WIDE[name]
        data, told = maker(*given)
        pieces.write(to, name, data)
        return "%-20s %.2f s %6.1f LUFS  %s" % (name, data.shape[0] / SR, pieces.level_of(data), told)
    fight.SOUNDS[name] = SOUNDS[name]
    return fight.make((name, k, to))


if __name__ == "__main__":
    words = sys.argv[1:]
    target = OUT
    if "--to" in words:
        i = words.index("--to")
        target = words[i + 1]
        words = words[:i] + words[i + 2:]
    every = [(name, k, target) for name, (_, _, _, takes) in SOUNDS.items() for k in range(takes)] + [(name, 0, target) for name in WIDE]
    jobs = [job for job in every if not words or any(w.lower() in job[0].lower() for w in words)]
    os.makedirs(target, exist_ok=True)
    with ProcessPoolExecutor(6) as pool:
        for text in pool.map(make, jobs):
            print(text)
