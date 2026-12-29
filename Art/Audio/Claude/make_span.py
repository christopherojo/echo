"""Everything that is heard at the Last Span: the Cablewright's own sounds, the gorge, and his music. All made from noise and tones.

  python make_span.py [sounds] [gorge] [music] [part of a name ...] [--to FOLDER]   (Blender's python, see synth.py; about a minute)

His sounds are built like those of make_fight.py and with its tools: a twisted cable that sings under load, a pin that strikes stone and
rings higher the deeper it is in, a wooden drum with its ratchet, boots, breath. His piece is a hauling song in a quick three, for the line
that goes round and round, with a hammer on the pin in its last beat; make_pieces.py plays it."""
import os
import sys
from concurrent.futures import ProcessPoolExecutor

import numpy as np

import make_fight
import make_pieces
import synth
from make_fight import after, air, chain, crack, edge, grit, one, push, room, rubble, sound, steel, swell, thud, wood
from make_music import tense
from make_pieces import Part, blow, level_of, pitch, tame, write
from synth import SR, band, curve, grains, hall, hz, place, press, resonate, ring, seconds, strike, sweep, tone

OTHERS = set(make_fight.SOUNDS)


# ---- What he is made of ---------------------------------------------------------------------------------------------------------

def cable(r, t, pull, base, bright=1.0):
    """A twisted cable that sings: its tone and all above it, rough as its strands slip past each other. pull: how tight it is (0 to 1)."""
    f = base * (0.72 + 0.28 * np.clip(pull, 0, 1.2))
    phase = 2 * np.pi * np.cumsum(f) / SR
    x = np.zeros(t.size)
    for k, s in ((1, 1.0), (2.01, 0.8), (3.03, 0.55 * bright), (4.07, 0.4 * bright), (5.9, 0.25 * bright)):
        x += s * np.sin(k * phase + r.uniform(0, 6.28))
    rough = np.clip(0.6 + 0.5 * band(r, t.size, 14, 50), 0, 1.4)
    strands = band(r, t.size, base * 3, base * 16)
    return one((x * rough + 0.8 * strands * rough) * np.clip(pull, 0, None))


def creak(r, t, at, long, low, high, body=(210, 520, 1150)):
    """Wood and rope that give a little under a load: small slips, closer together as it goes on."""
    rate = np.where((t > at) & (t < at + long), low + (high - low) * np.clip((t - at) / long, 0, 1) ** 1.4, 0.0)
    slips = grains(r, t.size, rate, 0.0012) * band(r, t.size, 120, 4500)
    shape = np.sin(np.pi * np.clip((t - at) / long, 0, 1)) ** 0.7
    return one(resonate(slips * shape, [(f * r.uniform(0.92, 1.08), s) for f, s in zip(body, (1.0, 0.9, 0.5))], 9, 0.05))


def ratchet(r, t, times, base=880.0):
    """The pawl falling into the drum's teeth."""
    x = np.zeros(t.size)
    for i, at in enumerate(times):
        loud = r.uniform(0.75, 1.0)
        x += loud * (0.8 * wood(r, t, at, base * r.uniform(0.94, 1.06), 0.03, 1.4) + 0.4 * ring(t, at, base * 2.7, [(1, 1, 0.05), (1.62, 0.6, 0.03)]) + 0.5 * thud(t, at, 190, 110, 0.05))
    return one(x)


def running(start, end, first, last):
    """Moments that follow each other faster and faster, or slower and slower: first and last are the gaps (s)."""
    times, at = [], start
    while at < end:
        times.append(at)
        at += first + (last - first) * (at - start) / (end - start)
    return times


# ---- His sounds -----------------------------------------------------------------------------------------------------------------

@sound("WrightTell", -14.2, 0.62, 2)
def _(r, t, k):
    # He sets his feet, leather and buckles, and the cable draws tight in his fists.
    x = 0.7 * thud(t, 0.006, 135, 66, 0.15) + 0.35 * chain(r, t, 0.02, 0.12, 4, 640, 0.05) + 0.6 * creak(r, t, 0.05, 0.4, 40, 150)
    pull = curve(t, (0, 0), (0.12, 0.1), (0.5, 1.0), (0.57, 0.9), (0.62, 0))
    return x + 1.0 * cable(r, t, pull, 330 + 24 * k)


@sound("WrightCast", -14.0, 0.85, 2)
def _(r, t, k):
    # The pin leaves his hand, and the cable runs out after it over the wheel.
    x = 0.9 * air(r, t, 0.05, 0.03, 0.2, 500, 1900 + 140 * k, 0.5) + 0.5 * push(t, 0.06, 0.04, 0.2, 150, 80)
    run = curve(t, (0, 0), (0.06, 0.4), (0.18, 1), (0.6, 0.55), (0.8, 0))
    whirr = grains(r, t.size, 70 + 240 * run, 0.0016) * band(r, t.size, 500, 5200)
    return x + 0.85 * one(whirr * run) + 0.5 * cable(r, t, run, 250 + 20 * k, 0.7)


@sound("WrightHum", -17.5, 0.72, 3)
def _(r, t, k):
    # The line goes by at the height of a knee: a low song that comes and passes, and what it drags over the stones.
    near = swell(t, 0.3, 0.26, 0.42)
    x = 1.0 * cable(r, t, near, 172 + 9 * k, 0.6) + 0.7 * air(r, t, 0.3, 0.16, 0.3, 160, 620, 0.8)
    return x + 0.32 * grit(r, t, 900 * near, 900, 5200)


@sound("WrightTaut", -12.8, 1.0, 2)
def _(r, t, k):
    # All at once it is tight: a crack, a deep string, and the strands that settle.
    x = 0.9 * crack(r, t, 0.002, 0.02, 1400, 8500) + 0.9 * thud(t, 0.002, 190, 58, 0.26, 0.04)
    x += 1.1 * one(ring(t, 0.003, 116 + 6 * k, [(1, 1, 0.7), (2.02, 0.9, 0.5), (3.05, 0.7, 0.36), (4.1, 0.5, 0.25), (6.2, 0.35, 0.15)], 3.0, 0.002))
    return room(r, x + 0.35 * creak(r, t, 0.12, 0.5, 120, 25), 0.7, 0.14)


@sound("WrightStrain", -16.5, 1.1, 3)
def _(r, t, k):
    # It holds him, and he leans into it.
    x = 1.0 * creak(r, t, 0.02, 0.95, 26 + 5 * k, 95, (170 + 12 * k, 430, 980)) + 0.5 * cable(r, t, curve(t, (0, 0), (0.3, 0.7), (0.8, 1), (1.1, 0)), 205 + 12 * k, 0.5)
    return x + 0.25 * chain(r, t, 0.3, 0.4, 3, 560, 0.06)


@sound("WrightPinLand", -12.6, 0.8, 3)
def _(r, t, k):
    # The pin drives into the stone.
    x = 1.0 * crack(r, t, 0.001, 0.03, 900, 8000) + 1.0 * thud(t, 0.001, 210, 62, 0.22, 0.03) + 0.75 * steel(r, t, 0.002, 520 + 34 * k, 0.4, 5.0)
    return room(r, x + 0.5 * rubble(r, t, 0.04, 0.35, 16, 700, 4200), 0.6, 0.12)


@sound("WrightPinBlow", -14.8, 0.5, 4)
def _(r, t, k):
    # A blade's flat on the pin's head. The game plays it higher the deeper the pin is in.
    x = 0.7 * crack(r, t, 0.001, 0.012, 2200, 10000) + 1.0 * steel(r, t, 0.001, 760 + 26 * k, 0.26, 4.0, 0.9) + 0.7 * thud(t, 0.001, 230, 105, 0.1)
    return x + 0.2 * rubble(r, t, 0.02, 0.12, 5, 1200, 5000)


@sound("WrightPinFast", -12.0, 1.3)
def _(r, t, k):
    # The last blow: it sits, and everybody hears it. A clear fifth over the stone.
    x = 0.8 * crack(r, t, 0.001, 0.03, 1200, 9000) + 1.1 * thud(t, 0.001, 200, 50, 0.4, 0.04) + 0.6 * steel(r, t, 0.001, 620, 0.5, 4.0)
    x += 0.8 * one(ring(t, 0.002, hz("E5"), [(1, 1, 0.9), (1.5, 0.7, 0.8), (2.0, 0.5, 0.6), (3.01, 0.25, 0.3)], 2.0))
    return room(r, x + 0.4 * rubble(r, t, 0.05, 0.4, 14, 500, 3000), 1.0, 0.2)


@sound("WrightPinTorn", -13.6, 0.8, 2)
def _(r, t, k):
    x = 0.8 * creak(r, t, 0.0, 0.16, 90, 320) + 0.9 * crack(r, t, 0.16, 0.05, 500, 6000) + 0.7 * thud(t, 0.16, 170, 70, 0.18)
    return x + 0.6 * rubble(r, t, 0.17, 0.4, 20, 600, 3800) + 0.5 * steel(r, t, 0.17, 700 + 50 * k, 0.25) * after(t, 0.16)


@sound("WrightPinDrag", -18.0, 0.6, 2)
def _(r, t, k):
    # Home over the stones, tip first.
    rub = np.sin(np.pi * np.clip(t / 0.58, 0, 1)) ** 0.5
    x = 1.0 * grit(r, t, 1500 * rub, 700, 5200, 0.003) + 0.5 * one(resonate(band(r, t.size, 500, 5000) * rub, [(1240 + 90 * k, 1.0), (2010, 0.7), (3300, 0.4)], 22, 0.0))
    return x + 0.4 * chain(r, t, 0.02, 0.5, 9, 900, 0.05)


@sound("WrightDrum", -14.4, 1.5, 2)
def _(r, t, k):
    # The wheel on his back takes the line in: the pawl clicks faster and faster.
    x = 1.0 * ratchet(r, t, running(0.03, 1.32, 0.15, 0.034), 820 + 40 * k)
    roll = curve(t, (0, 0.1), (0.9, 0.8), (1.3, 1), (1.5, 0))
    return x + 0.6 * one(sweep(r, t.size, 160 + 260 * roll, 0.8) * roll) + 0.45 * cable(r, t, roll, 236, 0.6)


@sound("WrightWinch", -14.0, 3.3)
def _(r, t, k):
    # The great drum winds the bridge up: slow teeth, a load on the rope, and wood that groans.
    x = 1.0 * ratchet(r, t, running(0.05, 3.0, 0.24, 0.12), 520)
    load = curve(t, (0, 0), (0.3, 0.8), (2.6, 1), (3.1, 0))
    x += 0.8 * creak(r, t, 0.1, 1.4, 25, 70, (120, 330, 760)) + 0.8 * creak(r, t, 1.5, 1.5, 30, 95, (140, 380, 820))
    return room(r, x + 0.5 * cable(r, t, load, 150, 0.4) + 0.35 * one(band(r, t.size, 60, 240) * load), 0.8, 0.12)


@sound("WrightZip", -13.6, 0.8)
def _(r, t, k):
    # The line whips him along.
    x = 0.9 * cable(r, t, swell(t, 0.24, 0.16, 0.4), 420, 0.9) + 1.0 * air(r, t, 0.24, 0.12, 0.36, 300, 1700, 0.7)
    return x + 0.8 * push(t, 0.24, 0.1, 0.35, 140, 60) + 0.6 * ratchet(r, t, running(0.02, 0.42, 0.045, 0.02), 1050)


@sound("WrightRipple", -14.2, 0.95, 2)
def _(r, t, k):
    # He lifts the cable and lets it fall: the slap, and the wave that runs away along it.
    x = 0.9 * thud(t, 0.05, 170, 64, 0.2) + 0.8 * crack(r, t, 0.05, 0.05, 300, 3500)
    gone = curve(t, (0, 0), (0.05, 1), (0.9, 0.1), (0.95, 0))
    wave = np.zeros(t.size)
    for i, at in enumerate(running(0.1, 0.85, 0.075, 0.1)):
        wave += (1 - 0.09 * i) * (thud(t, at, 210 + 14 * i, 120 + 9 * i, 0.05) + 0.5 * crack(r, t, at, 0.02, 600, 4200))
    return x + 0.55 * one(wave) + 0.55 * cable(r, t, gone, 215 + 14 * k, 0.6)


@sound("WrightBlow", -13.8, 0.6, 3)
def _(r, t, k):
    # His fist with the cable wound round it, or his whole shoulder.
    x = 1.0 * air(r, t, 0.07, 0.045, 0.26, 200, 980 + 80 * k, 0.8) + 0.9 * push(t, 0.08, 0.05, 0.28, 128, 58) + 0.5 * thud(t, 0.02, 130, 62, 0.14)
    return x + 0.35 * chain(r, t, 0.05, 0.16, 5, 760, 0.06) + 0.3 * creak(r, t, 0.02, 0.2, 90, 180)


@sound("WrightStep", -19.0, 0.42, 4)
def _(r, t, k):
    # Nailed boots under a heavy man, and what hangs on his belt.
    x = 1.0 * thud(t, 0.004, 128 - 5 * k, 56, 0.14) + 0.5 * crack(r, t, 0.003, 0.02, 700, 4200) + 0.4 * thud(t, 0.075 + 0.005 * k, 150, 80, 0.06)
    return x + 0.4 * grit(r, t, 1100 * strike(t, 0.006, 0.14), 700, 4200) + 0.16 * chain(r, t, 0.05, 0.14, 3, 1150, 0.04)


@sound("WrightBreath", -18.5, 1.15, 3)
def _(r, t, k):
    # In through the nose, and out as somebody breathes who has hauled bridges all his life. Air only, no voice.
    into = np.sin(np.pi * np.clip(t / 0.42, 0, 1)) ** 1.5
    out = swell(t, 0.62, 0.12, 0.62) * after(t, 0.45)
    x = 0.55 * one(resonate(band(r, t.size, 300, 5000) * into, [(1050 + 60 * k, 1.0), (2300, 0.6)], 3.0, 0.1))
    return x + 1.0 * one(resonate(band(r, t.size, 150, 3600) * out, [(420 + 30 * k, 1.0), (880 + 40 * k, 0.8), (2100, 0.35)], 3.2, 0.08))


@sound("WrightFall", -10.8, 4.2)
def _(r, t, k):
    # He lets go of everything: the drum runs empty, the cable drops in coils, and what he wore comes down after it.
    x = 0.55 * ratchet(r, t, running(0.03, 1.9, 0.028, 0.2), 760) * curve(t, (0, 1), (1.6, 0.6), (2.0, 0))
    x += 0.6 * cable(r, t, curve(t, (0, 1), (0.7, 0.35), (1.3, 0)), 260, 0.7)
    for i, at in enumerate((1.55, 1.75, 1.98, 2.16)):
        x += (0.5 + 0.1 * i) * (thud(t, at, 150, 58, 0.24) + 0.5 * crack(r, t, at, 0.05, 400, 4000))
    x += 1.3 * thud(t, 2.45, 150, 40, 0.9, 0.05) + 0.9 * crack(r, t, 2.45, 0.16, 200, 4200) + 0.55 * steel(r, t, 2.46, 300, 1.0, 4.0)
    x += 0.55 * chain(r, t, 1.6, 1.4, 20, 620, 0.14) + 0.55 * rubble(r, t, 2.5, 1.2, 40, 400, 3600)
    return hall(r, x + 0.3 * one(ring(t, 2.46, hz("E3"), [(1, 1, 1.2), (1.5, 0.6, 1.0), (2.0, 0.5, 0.8)], 1.5)), 2.2, 0.2, 2800)


@sound("BridgeUp", -13.0, 1.5)
def _(r, t, k):
    # Rope and planks catch, all of them one after the other.
    x = 0.9 * thud(t, 0.004, 150, 54, 0.32, 0.04) + 0.8 * one(ring(t, 0.004, 98, [(1, 1, 0.7), (2.02, 0.8, 0.5), (3.1, 0.5, 0.3)], 2.0))
    for i in range(16):
        x += r.uniform(0.25, 0.55) * wood(r, t, 0.01 + 0.036 * i + r.uniform(0, 0.012), 300 * r.uniform(0.85, 1.4), 0.06)
    return room(r, x + 0.4 * creak(r, t, 0.55, 0.8, 55, 18), 0.8, 0.14)


@sound("BridgeRests", -12.4, 2.6)
def _(r, t, k):
    # The great bridge comes to lie in its cables again.
    x = 1.2 * thud(t, 0.01, 110, 36, 0.9, 0.06) + 0.6 * crack(r, t, 0.01, 0.12, 120, 1800) + 0.8 * creak(r, t, 0.15, 1.5, 60, 14, (90, 260, 640))
    x += 0.7 * one(ring(t, 0.02, 62, [(1, 1, 1.8), (2.01, 0.9, 1.3), (3.03, 0.6, 0.9), (4.1, 0.4, 0.6)], 1.2, 0.01))
    return hall(r, x + 0.3 * rubble(r, t, 0.1, 1.0, 18, 300, 2400), 2.0, 0.2, 2400)


make_fight.TELLS.append("WrightTell")
MINE = [name for name in make_fight.SOUNDS if name not in OTHERS]


# ---- The gorge ------------------------------------------------------------------------------------------------------------------

def gorge(r):
    """16 s: wind that comes up out of the deep and goes by, ropes that creak at the two bridges, a loose pulley. No gust has a tone."""
    length = 16.0
    t = seconds(length)
    turn = 2 * np.pi * t / length
    gust = 0.5 + 0.28 * np.sin(turn + 2.2) + 0.22 * np.sin(turn * 2 + 0.7)
    out = []
    for phase in (0.0, 0.6):
        x = 0.9 * band(r, t.size, 40, 150) * (0.55 + 0.45 * gust)
        x += 0.75 * sweep(r, t.size, 430 * 2 ** (0.8 * np.sin(turn + 2.0 + phase)), 1.0) * gust
        x += 0.4 * band(r, t.size, 220, 900) * np.clip(gust - 0.4, 0, 1) ** 1.3 + 0.1 * band(r, t.size, 2200, 6500) * gust ** 2
        out.append(x)
    shared = 0.25 * (out[0] + out[1])
    out = [0.8 * c + shared for c in out]
    loud = float(np.std(out[0]))
    for at, long, low, high, side, gain in ((1.2, 1.3, 18, 42, -0.6, 1.0), (4.1, 0.7, 40, 20, 0.5, 0.7), (6.6, 1.6, 14, 38, 0.7, 1.0), (9.3, 0.6, 30, 55, -0.3, 0.7), (11.4, 1.4, 40, 14, -0.7, 0.9), (14.2, 0.9, 20, 44, 0.3, 0.8)):
        s = seconds(long + 0.2)
        give = 1.5 * gain * loud * creak(r, s, 0.05, long, low, high, (150 * r.uniform(0.9, 1.2), 390, 860))
        place(out[0], give, at, np.sqrt(0.5 - side / 2))
        place(out[1], give, at + 0.0007 * side, np.sqrt(0.5 + side / 2))
    for at, side in ((3.0, 0.6), (3.32, 0.6), (8.3, -0.5), (12.9, 0.4), (13.15, 0.4)):
        s = seconds(0.5)
        tap = 0.8 * loud * one(ring(s, 0.002, 640 * r.uniform(0.95, 1.05), [(1, 1, 0.12), (2.7, 0.5, 0.06)]) + 0.8 * wood(r, s, 0.002, 330, 0.06))
        place(out[0], tap, at, np.sqrt(0.5 - side / 2))
        place(out[1], tap, at, np.sqrt(0.5 + side / 2))
    return [press(hall(r, c, 2.8, 0.3, 2600, circle=True), 1.2) for c in out]


# ---- His music ------------------------------------------------------------------------------------------------------------------

BEAT, BEATS, SAMPLES = 0.4, 72, 1270080


def capstan(part, chords, loud, accents=(0, 3), hold=False):
    """Low strings in eighths, two times three to a bar: they go round like men at a capstan."""
    for at, name, each in chords:
        root = make_pieces.bass(name, 31)
        keys = make_pieces.tones(name, root, 5)
        for bar in range(int(each / 3)):
            for i, key in enumerate((0, 0, 2, 0, 1, 2)):
                if hold and i in (1, 4):
                    continue
                part.add("engine", at + 3 * bar + 0.5 * i, "stroke", keys[key], 0.36, loud * (1.0 if i in accents else 0.74), -0.24)


def wright():
    """E minor, 150 beats a minute, a quick three. The tune is a hauling song; iron on the last beat is the hammer on the pin."""
    a = Part(BEAT, BEATS, 2.0, 0.22, 0.0, octave=-3, engine=-3, weight=-4, drum=-4, iron=-10)
    b = Part(BEAT, BEATS, 3.0, 0.32, 1.7, octave=-5, engine=-7, low=-7, harp=-5, drum=-7, iron=-12)
    c = Part(BEAT, BEATS, 2.0, 0.22, 0.0, octave=-3, engine=-3, weight=-3, harp=-8, drum=-4, iron=-10)

    chords = a.chords("Em Em C D Em G F B Em Em C D Am C B B Am Am Em Em F F B B")
    capstan(a, chords, 0.9)
    for i, (at, name, _) in enumerate(chords):
        blow(a, at, make_pieces.bass(name, 31)) if i % 2 == 0 else None
        if i % 4 == 3:
            blow(a, at + 1.5, make_pieces.bass(name, 31))
    tune = ("E4/1 G4/1 B4/1 | B4/2 A4/1 | G4/1 E4/1 G4/1 | F#4/2 D4/1 | E4/1 G4/1 B4/1 | D5/2 B4/1 | C5/1 A4/1 F4/1 | F#4/2 D#4/1 |"
            "E4/1 G4/1 B4/1 | E5/2 B4/1 | C5/1 G4/1 E4/1 | A4/2 F#4/1 | C5/1 B4/1 A4/1 | G4/2 E4/1 | F#4/1 G4/1 A4/1 | B4/3 |"
            "C5/1.5 D5/.5 E5/1 | C5/2 A4/1 | B4/1.5 C5/.5 D5/1 | B4/2 G4/1 | A4/1.5 C5/.5 A4/1 | F4/2 A4/1 | B4/1 F#4/1 D#4/1 | B4/2 D#5/1")
    a.line("tune", "piano", tune, 0.9, 0.12)
    a.line("octave", "piano", tune, 0.82, -0.05, -12)
    a.hits("drum", "drum", pitch("E2"), ((0, 0.9), (1.5, 0.55), (3, 0.75), (4.5, 0.5), (5, 0.6)), 6)
    a.hits("iron", "iron", pitch("E5"), ((2, 0.75), (5, 0.6), (5.5, 0.7)), 6, 0.35)

    chords = b.chords("Em C Am B Em F C B Am Em F B")
    capstan(b, chords, 0.55, (0,), hold=True)
    b.ground("low", "low", chords, 33, 0.5, 0.1)
    for chord in chords:
        b.broken("harp", "harp", chord, 52, (0, 2, 3, 4, 3, 2), 0.5, 0.5, 3.0, 0.35)
    tune = ("G4/3 | B4/2 A4/1 | G4/3 | E4/3 | A4/3 | C5/2 B4/1 | F#4/3 | D#4/3 | E5/3 | B4/3 | C5/2 A4/1 | F4/3 |"
            "E4/3 | G4/3 | F#4/2 A4/1 | B4/3 | C5/3 | A4/3 | B4/3 | G4/3 | A4/2 C5/1 | F5/3 | D#5/3 | B4/3")
    b.line("tune", "piano", tune, 0.72, 0.12, 0, 1.4)
    b.line("octave", "piano", tune, 0.6, -0.1, -12, 1.4)
    b.hits("drum", "drum", pitch("E2"), ((0, 0.75), (4.5, 0.4), (6, 0.6), (10.5, 0.45), (11, 0.55)), 12)
    b.hits("iron", "iron", pitch("E5"), ((5, 0.5), (11, 0.55)), 12, 0.35)

    chords = c.chords("Em G D Am Em C F B Em G D Am C D Em Em F G Am Am F F B B")
    capstan(c, chords, 0.95)
    for at, name, _ in chords:
        blow(c, at, make_pieces.bass(name, 31))
        c.broken("harp", "harp", (at, name, 3), 55, (0, 2, 4, 5, 4, 2), 0.5, 0.6, 2.0, 0.35)
    tune = ("E5/1 B4/1 G4/1 | B4/1 D5/1 G5/1 | F#5/2 D5/1 | E5/1 C5/1 A4/1 | G5/1.5 F#5/.5 E5/1 | C5/1 E5/1 G5/1 | A5/2 F5/1 | F#5/1 D#5/1 B4/1 |"
            "E5/1 B4/1 G4/1 | B4/1 D5/1 G5/1 | A5/1 F#5/1 D5/1 | C5/1 E5/1 A5/1 | G5/2 E5/1 | F#5/2 D5/1 | B5/1.5 A5/.5 G5/1 | E5/3 |"
            "A5/1.5 G5/.5 F5/1 | G5/1.5 F5/.5 D5/1 | E5/1 C5/1 A4/1 | E5/2 A5/1 | C6/1.5 A5/.5 F5/1 | A5/2 F5/1 | F#5/1 A5/1 B5/1 | D#5/2 B4/1")
    c.line("tune", "piano", tune, 0.95, 0.12)
    c.line("octave", "piano", tune, 0.9, -0.05, -12)
    c.hits("drum", "drum", pitch("E2"), ((0, 0.95), (1, 0.45), (1.5, 0.65), (2.5, 0.5)), 3)
    c.hits("iron", "iron", pitch("E5"), ((2, 0.8), (5, 0.65), (5.5, 0.75)), 6, 0.35)
    return "Music_Wright", SAMPLES, (a, b, c)


make_pieces.SONGS["wright"] = wright
make_pieces.WANTED["wright"] = -12.1
LOOPS = {
    "Ambience_Gorge": ("Ambience", gorge, -14.5),
    "Music_TenseWright": ("Music", lambda r: tense(r, "E2", SAMPLES, 12, 6, [1, 0, .45, .85, 0, .6], [.3, .5, .8], 0.85), -12.8),
}


if __name__ == "__main__":
    words = sys.argv[1:]
    target = None
    if "--to" in words:
        i = words.index("--to")
        target = words[i + 1]
        words = words[:i] + words[i + 2:]
    for folder in ("Fight", "Music", "Ambience"):
        os.makedirs(target or os.path.join(synth.AUDIO, folder), exist_ok=True)
    kinds = [w for w in words if w in ("sounds", "gorge", "music")]
    names = [w.lower() for w in words if w not in kinds]
    wants = lambda kind, name: (not words) or kind in kinds or any(n in name.lower() for n in names)
    with ProcessPoolExecutor(8) as pool:
        for text in pool.map(make_fight.make, [(n, k, target) for n in MINE if wants("sounds", n) for k in range(make_fight.SOUNDS[n][3])]):
            print(text, flush=True)
        for i, (name, (folder, maker, wanted)) in enumerate(LOOPS.items()):
            if wants("gorge" if folder == "Ambience" else "music", name):
                data = np.stack([c - c.mean() for c in maker(np.random.default_rng(20261500 + i))], axis=1)
                for _ in range(3):
                    data, deepest, often = tame(data * 10 ** ((wanted - level_of(data)) / 20), 0.78)
                write(target or os.path.join(synth.AUDIO, folder), name, data)
                print("%-24s %6.2f s %6.1f LUFS" % (name, data.shape[0] / SR, level_of(data)), flush=True)
        if wants("music", "Music_Wright"):
            used = {note for part in wright()[2] for played in part.voices.values() for _, note, _, _ in played}
            title, data, deepest, often = make_pieces.build("wright", make_pieces.render(pool, used))
            write(target or os.path.join(synth.AUDIO, "Music"), title, data)
            print("%-18s %6.2f s  %.1f LUFS, by parts %s, peaks turned down by up to %.1f dB, %.1f %% of the time more than 1 dB" % (
                title, data.shape[0] / SR, level_of(data), " ".join("%.1f" % level_of(p) for p in np.array_split(data, 3)), -deepest, often))
