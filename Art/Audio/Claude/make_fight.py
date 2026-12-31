"""The sounds of the fighting, all made from noise and tones: the players' strikes and hits, a voice for every kind of enemy, one for every boss.

  python make_fight.py [part of a name ...] [--to FOLDER]   (Blender's python, see synth.py)

One sound has several takes: Light1.wav, Light1_2.wav, Light1_3.wav ... The game never plays the same one twice running
(AudioLibraryBuilder.cs finds them by their names). Every take has its own fixed seed, so the same call makes the same files.
A sound that was there before keeps its file; new ones go to Audio/Fight.

Every sound is built from layers: air (what moves), body (what it is made of), a crack (the moment itself), a low end (its weight).
Each is brought to the loudness in its line (LUFS of the loudest 0.4 s, see measure.py), so that a hit is louder than the swing before it
and a boss's warning louder than both. The volumes in the code come on top of that."""
import os
import sys
import zlib
from concurrent.futures import ProcessPoolExecutor

import numpy as np

import synth
from measure import blocks
from synth import SR, band, curve, grains, hall, hz, resonate, ring, seconds, shards, strike, sweep, tone

HOME = {}
for _folder, _names in {
    "Combat": "AirDrop BudRustle ClawSnap ClawTell EchoRush Finisher HareKick HareLand HookLow HookThrust Light1 Light2 Lunge RayDive RepeatWarning Roll SeedFlight SeedImpact SoldierSweep SpearBrace",
    "Saltcoast": "BladeHit Cut Dissolve Heavy Hook Parry RaySkim Record Replay Shield ShieldCrack Stone1 Stone2 Stone3 Windup",
}.items():
    for _name in _names.split():
        HOME[_name] = _folder

SOUNDS = {}


def sound(name, level, length, takes=1):
    """Registers a maker: maker(r, t, k) gives take k (from 0) as one channel."""
    def keep(maker):
        SOUNDS[name] = (maker, level, length, takes)
        return maker
    return keep


# ---- What things are made of ---------------------------------------------------------------------------------------------------


def one(x):
    return x / (np.abs(x).max() + 1e-12)


def swell(t, at, up, down):
    """Comes up to a moment and leaves it: quick to rise at the end, and gone soon after."""
    x = t - at
    return np.where(x < 0, np.exp(3.2 * np.clip(x, -9, 0) / up), np.exp(-6.9 * np.clip(x, 0, None) / down)) * np.clip(t / 0.004, 0, 1)


def air(r, t, at, up, down, low, high, width=0.75, end=0.5):
    """Something cuts through the air: the pitch climbs to the moment it passes and falls away again."""
    f = curve(t, (0, low), (at, high), (at + down * 0.8, high * end), (t[-1] + 1, high * end * 0.8))
    return one(sweep(r, t.size, f, width) * swell(t, at, up, down))


def push(t, at, up, down, high, low):
    """The low push of something heavy going by."""
    f = low + (high - low) * np.exp(-np.abs(t - at) / (0.6 * down))
    return one(tone(t, f) * swell(t, at, up, down))


def thud(t, at, high, low, decay, bend=0.03, attack=0.0015):
    """A blow into something soft and heavy: a tone that drops at once to its bottom."""
    x = np.clip(t - at, 0, None)
    f = low + (high - low) * np.exp(-x / bend)
    return np.sin(2 * np.pi * np.cumsum(np.where(t < at, 0, f)) / SR) * strike(t, at, decay, attack)


def crack(r, t, at, decay, low, high, attack=0.0006):
    """The moment itself."""
    return one(band(r, t.size, low, high) * strike(t, at, decay, attack))


STEEL = ((1.0, 0.7, 1.0), (2.32, 1.0, 0.8), (3.61, 0.75, 0.6), (4.94, 0.65, 0.45), (6.73, 0.5, 0.3), (8.9, 0.35, 0.2))


def steel(r, t, at, base, decay, beat=3.0, bright=1.0, attack=0.0006):
    """A blade, a shield, a plate: tones that don't belong together. No two takes have the same."""
    parts = [(q * r.uniform(0.985, 1.015), s * bright ** i * r.uniform(0.7, 1.0), decay * d) for i, (q, s, d) in enumerate(STEEL)]
    return one(ring(t, at, base, parts, beat, attack))


def wood(r, t, at, base, decay=0.09, bright=1.0):
    parts = [(q * r.uniform(0.97, 1.03), s, decay * d) for q, s, d in ((1, 1, 1), (2.41, 0.6 * bright, 0.6), (4.3, 0.4 * bright, 0.35), (6.9, 0.25 * bright, 0.25))]
    return one(ring(t, at, base, parts, 0, 0.0008))


def edge(r, t, at, up, down, base, bright=1.0):
    """The faint singing of an edge while it moves: narrow bands of the same noise, not a bell."""
    n = band(r, t.size, base * 0.8, base * 5)
    return one(resonate(n, [(base * q, s * bright ** i) for i, (q, s, _) in enumerate(STEEL[:5])], 40, 0.0) * swell(t, at, up, down))


def rubble(r, t, at, spread, count, low, high):
    """Bits that fall and roll after the blow."""
    out = np.zeros(t.size)
    for _ in range(count):
        a = at + spread * r.random() ** 1.6
        f = low * (high / low) ** r.random()
        out += r.uniform(0.2, 1.0) * ring(t, a, f, [(1, 1, r.uniform(0.02, 0.06)), (1.73, 0.7, 0.03), (2.9, 0.4, 0.02)], 0, 0.0006)
    return one(out)


def grit(r, t, rate, low, high, sharp=0.002):
    """Sand, gravel, salt: many small touches."""
    return one(grains(r, t.size, rate, sharp) * band(r, t.size, low, high))


def throat(r, t, pitch, rough, formants, breath=0.15, sharp=5.0, jitter=0.02):
    """An animal's voice: a rough buzz at a pitch (Hz over time), heard through a throat (its tones). rough 0 sings, 1 growls."""
    wander = band(r, t.size, 2.0, 24.0) * jitter
    phase = np.cumsum(np.broadcast_to(pitch, t.shape) * (1 + wander)) / SR
    buzz = 2 * (phase % 1) - 1
    buzz = buzz - np.convolve(buzz, np.ones(9) / 9, "same") * 0.2
    flutter = 1 - rough * np.clip(0.55 + 0.5 * band(r, t.size, 18.0, 55.0), 0, 1)
    source = buzz * flutter + breath * band(r, t.size, 300, 6000)
    return one(resonate(source, formants, sharp, 0.05))


def chain(r, t, at, spread, count, base=900.0, decay=0.12):
    """Links that knock against each other."""
    out = np.zeros(t.size)
    for i in range(count):
        a = at + spread * (i + r.uniform(-0.3, 0.3)) / max(count, 1)
        out += r.uniform(0.35, 1.0) * ring(t, max(a, 0.001), base * r.uniform(0.75, 1.5),
                                           [(1, 0.8, decay), (2.76, 1.0, decay * 0.7), (4.1, 0.6, decay * 0.4), (6.2, 0.4, decay * 0.25)], 0, 0.0005)
    return one(out)


def glass(r, t, at, base, decay, beat=2.0):
    """The echo's own tone: thin glass, struck softly."""
    return one(ring(t, at, base, [(1, 1, decay), (2.0, 0.45, decay * 0.7), (2.76, 0.3, decay * 0.45), (5.4, 0.18, decay * 0.25)], beat, 0.002))


def room(r, x, length=0.6, mix=0.18, dark=3200.0):
    """A little space round it, so that it stands somewhere and doesn't stop as if cut."""
    return synth.hall(r, x, length, mix, dark)


def after(t, at):
    return (t >= at).astype(float)


# ---- The players' strikes: each heavier than the last ----------------------------------------------------------------------------


def swing(r, t, at, low, high, down, weight, sing, base):
    """weight: how much is behind it (0 to 1), sing: how much the edge sings."""
    x = 0.75 * air(r, t, at, 0.035 + 0.03 * weight, down, low, high, 0.7)
    x += 0.7 * air(r, t, at + 0.01, 0.05, down * 1.15, low * 0.3, high * 0.26, 0.8)
    x += weight * 0.5 * push(t, at + 0.012, 0.05, down * 1.2, 130, 62)
    x += sing * 0.35 * edge(r, t, at + 0.004, 0.03, down * 1.3, base)
    return x


@sound("Light1", -20.5, 0.32, 4)
def _(r, t, k):
    return swing(r, t, 0.055 + 0.004 * k, 420, 2500 + 160 * k, 0.17, 0.2, 0.8, 1750 + 90 * k)


@sound("Light2", -20.0, 0.32, 4)
def _(r, t, k):
    # Back the other way: lower, and falling instead of rising.
    return swing(r, t, 0.045 + 0.004 * k, 900, 1750 + 120 * k, 0.19, 0.32, 0.7, 1380 + 70 * k)


@sound("Finisher", -18.0, 0.5, 3)
def _(r, t, k):
    return swing(r, t, 0.075, 300, 2000 + 130 * k, 0.3, 0.75, 0.9, 1120 + 60 * k) + 0.25 * air(r, t, 0.03, 0.02, 0.08, 2500, 5200)


@sound("Heavy", -17.0, 0.62, 3)
def _(r, t, k):
    x = swing(r, t, 0.085, 180, 1250 + 90 * k, 0.4, 1.0, 0.7, 760 + 40 * k)
    return x + 0.35 * air(r, t, 0.05, 0.04, 0.16, 1500, 3600)


@sound("HeavyFull", -15.0, 0.95, 2)
def _(r, t, k):
    # The same blade with everything behind it: the held light lets go with it.
    x = 1.1 * swing(r, t, 0.085, 150, 1150 + 90 * k, 0.55, 1.2, 0.8, 640 + 40 * k)
    x += 0.7 * thud(t, 0.03, 150, 46, 0.55, 0.06) + 0.4 * crack(r, t, 0.03, 0.09, 900, 6000)
    return room(r, x + 0.3 * glass(r, t, 0.03, hz("D5"), 0.8) + 0.2 * glass(r, t, 0.035, hz("A5"), 0.6), 0.9, 0.2)


@sound("Windup", -21.0, 0.85)
def _(r, t, k):
    # The player's own drawing back: cloth and a low glow that stays quiet. No warning of anybody's.
    x = 0.5 * air(r, t, 0.16, 0.1, 0.3, 350, 1100) + 0.3 * push(t, 0.55, 0.5, 0.5, 118, 92)
    return x + 0.25 * glass(r, t, 0.12, hz("D4"), 0.9) * curve(t, (0, 0), (0.5, 1), (0.85, 0.7)) + 0.25 * edge(r, t, 0.62, 0.5, 0.5, 900)


@sound("ChargeLevel1", -20.0, 0.5)
def _(r, t, k):
    return glass(r, t, 0.004, hz("A4"), 0.5) + 0.5 * glass(r, t, 0.012, hz("D5"), 0.4) + 0.5 * thud(t, 0.002, 150, 82, 0.16) + 0.12 * crack(r, t, 0.002, 0.03, 2500, 9000)


@sound("ChargeLevel2", -17.5, 0.8)
def _(r, t, k):
    x = glass(r, t, 0.004, hz("D5"), 0.8) + 0.7 * glass(r, t, 0.02, hz("A5"), 0.7) + 0.4 * glass(r, t, 0.04, hz("D6"), 0.5)
    return room(r, x + 0.8 * thud(t, 0.002, 180, 62, 0.28) + 0.25 * crack(r, t, 0.002, 0.05, 2500, 10000), 0.7, 0.2)


@sound("Lunge", -19.0, 0.4, 3)
def _(r, t, k):
    # Out of the roll: a thrust, narrow and straight, with the feet behind it.
    x = 0.9 * air(r, t, 0.05, 0.03, 0.16, 900, 3000 + 200 * k, 0.45) + 0.5 * edge(r, t, 0.06, 0.03, 0.26, 2050 + 120 * k)
    return x + 0.5 * thud(t, 0.012, 150, 80, 0.09) + 0.3 * grit(r, t, 900 * strike(t, 0.01, 0.16), 900, 5000) + 0.4 * push(t, 0.05, 0.03, 0.2, 170, 90)


@sound("LungeHeavy", -16.5, 0.75, 2)
def _(r, t, k):
    # Two blows of air in one: the whole body turns with it.
    x = swing(r, t, 0.06, 240, 1700 + 120 * k, 0.24, 0.9, 0.8, 900) + 1.0 * swing(r, t, 0.2, 200, 1100 + 90 * k, 0.4, 1.1, 0.7, 700)
    return x + 0.8 * thud(t, 0.008, 160, 58, 0.22) + 0.3 * grit(r, t, 1400 * strike(t, 0.01, 0.3), 600, 4000)


@sound("AirDrop", -19.0, 0.42, 3)
def _(r, t, k):
    x = 0.85 * air(r, t, 0.055, 0.03, 0.22, 1500, 2700 - 160 * k, 0.6, 0.3)
    return x + 0.6 * push(t, 0.08, 0.05, 0.22, 210, 72) + 0.35 * edge(r, t, 0.06, 0.03, 0.22, 1540 + 80 * k)


@sound("Plunge", -17.0, 0.8, 2)
def _(r, t, k):
    # Comes down from above, point first: everything falls with it.
    f = curve(t, (0, 2600), (0.45, 700), (0.8, 380))
    x = 0.8 * one(sweep(r, t.size, f, 0.55) * curve(t, (0, 0), (0.02, 0.6), (0.34, 1), (0.8, 0)))
    return x + 0.7 * one(tone(t, curve(t, (0, 230), (0.6, 60))) * curve(t, (0, 0), (0.05, 0.5), (0.35, 1), (0.8, 0))) + 0.5 * edge(r, t, 0.12, 0.08, 0.6, 980 + 70 * k)


@sound("Roll", -24.0, 0.42, 3)
def _(r, t, k):
    x = 0.8 * air(r, t, 0.06, 0.04, 0.24, 260, 900 + 60 * k, 0.9) + 0.6 * grit(r, t, 500 * swell(t, 0.13, 0.08, 0.26), 400, 3500, 0.004)
    return x + 0.7 * thud(t, 0.1, 120, 66, 0.12) + 0.45 * thud(t, 0.2 + 0.01 * k, 110, 70, 0.09)


@sound("ParryRaise", -23.0, 0.28, 2)
def _(r, t, k):
    # A short breath of steel. So a parry that came too early or too late is heard too.
    return 0.7 * air(r, t, 0.04, 0.02, 0.12, 900, 2200, 0.5) + 0.5 * edge(r, t, 0.05, 0.02, 0.22, 2300 + 200 * k) + 0.35 * thud(t, 0.004, 210, 130, 0.05)


@sound("Touchdown", -26.0, 0.3, 2)
def _(r, t, k):
    return thud(t, 0.003, 125 - 8 * k, 62, 0.13) + 0.5 * grit(r, t, 900 * strike(t, 0.004, 0.16), 500, 3500) + 0.35 * crack(r, t, 0.002, 0.03, 300, 1800)


@sound("EchoSwing", -23.0, 0.42, 3)
def _(r, t, k):
    # Your own blow, come back: the same air, hollow and with glass in it.
    x = 0.7 * air(r, t, 0.055, 0.03, 0.18, 700, 1900 + 180 * k, 0.4) + 0.3 * push(t, 0.06, 0.04, 0.2, 160, 100)
    x = resonate(x, [(hz("D5"), 1.0), (hz("A5"), 0.8), (hz("D6"), 0.5)], 14, 0.4)
    return room(r, one(x) + 0.3 * glass(r, t, 0.05, (hz("D5"), hz("F5"), hz("A5"))[k], 0.4), 0.5, 0.35)


@sound("Record", -20.0, 1.0)
def _(r, t, k):
    # Answers at once, then goes on glowing.
    x = glass(r, t, 0.003, hz("D5"), 0.9) + 0.6 * glass(r, t, 0.05, hz("A5"), 0.7) + 0.4 * thud(t, 0.002, 190, 98, 0.12)
    glow = one(tone(t, hz("D4")) + 0.5 * tone(t, hz("A4") * 1.003)) * curve(t, (0, 0), (0.3, 1), (1, 0))
    return room(r, x + 0.35 * glow + 0.3 * air(r, t, 0.09, 0.08, 0.3, 600, 2400), 0.9, 0.3)


@sound("Replay", -19.0, 1.0)
def _(r, t, k):
    x = 0.7 * glass(r, t, 0.003, hz("A4"), 0.6) + 0.8 * glass(r, t, 0.07, hz("D5"), 0.7) + glass(r, t, 0.14, hz("A5"), 0.8) + 0.4 * thud(t, 0.002, 210, 98, 0.12)
    return room(r, x + 0.4 * air(r, t, 0.12, 0.1, 0.35, 500, 3000), 0.9, 0.3)


# ---- What a blow meets -----------------------------------------------------------------------------------------------------------


def bite(r, t, k, weight):
    """A crack, a body that gives, steel that has gone in, bits. weight 0 to 1."""
    x = 0.9 * crack(r, t, 0.001, 0.022 + 0.012 * weight, 1400, 9000)
    x += (1.0 + 0.7 * weight) * one(resonate(band(r, t.size, 180, 3000) * strike(t, 0.003, 0.09 + 0.07 * weight), [(330 - 90 * weight + 25 * k, 1.0), (720 - 160 * weight + 40 * k, 0.9), (1500, 0.6)], 3.5, 0.2))
    x += (0.6 + 0.12 * weight) * thud(t, 0.001, 260 - 40 * weight, 92 - 34 * weight, 0.1 + 0.16 * weight, 0.018 + 0.016 * weight)
    x += 0.32 * steel(r, t, 0.002, 1500 - 420 * weight + 110 * k, 0.12 + 0.1 * weight)
    return x + 0.28 * rubble(r, t, 0.03, 0.12 + 0.1 * weight, 6 + int(6 * weight), 900, 4200)


@sound("BladeHit", -15.5, 0.34, 5)
def _(r, t, k):
    return bite(r, t, k, 0.12)


@sound("HitHeavy", -13.0, 0.7, 4)
def _(r, t, k):
    x = bite(r, t, k, 0.95) + 0.7 * crack(r, t, 0.009, 0.12, 250, 1600) + 0.3 * thud(t, 0.004, 120, 44, 0.42, 0.05)
    return room(r, x, 0.5, 0.12, 2200)


@sound("EchoBite", -14.0, 0.95, 2)
def _(r, t, k):
    # The player and his echo strike the same thing together: the heavy blow, answered at once by a fifth of glass that goes up.
    x = bite(r, t, k, 0.6) + 0.9 * glass(r, t, 0.012, hz("D5"), 0.6) + 0.9 * glass(r, t, 0.075, hz("A5"), 0.7) + 0.6 * glass(r, t, 0.14, hz("D6"), 0.6)
    return room(r, x, 0.7, 0.22)


@sound("Shield", -16.0, 0.6, 3)
def _(r, t, k):
    # Turned away: steel on steel, hard and high, nothing gives. Not to be taken for a hit.
    x = 0.7 * crack(r, t, 0.001, 0.014, 2500, 11000) + 1.0 * steel(r, t, 0.001, 690 + 55 * k, 0.5, 5.0) + 0.5 * steel(r, t, 0.002, 1240 + 90 * k, 0.28, 7.0)
    return x + 0.45 * thud(t, 0.001, 280, 170, 0.07) + 0.15 * shards(r, t, 0.01, 0.12, 8, 4000, 9000, (0.03, 0.08))


@sound("ShieldCrack", -12.5, 1.0, 2)
def _(r, t, k):
    x = 1.0 * crack(r, t, 0.001, 0.05, 700, 8000) + 0.8 * steel(r, t, 0.002, 430 + 40 * k, 0.7, 6.0) + 0.9 * thud(t, 0.001, 200, 54, 0.35, 0.04)
    return room(r, x + 0.6 * rubble(r, t, 0.05, 0.5, 26, 700, 5000) + 0.4 * crack(r, t, 0.045, 0.04, 1200, 7000), 0.8, 0.15)


@sound("Parry", -12.5, 1.1, 3)
def _(r, t, k):
    # The best sound there is: a hard bright stroke and a clear tone on D that stays.
    x = 0.9 * crack(r, t, 0.001, 0.02, 2200, 12000) + 0.8 * steel(r, t, 0.001, 1180 + 60 * k, 0.6, 4.0) + 0.7 * thud(t, 0.001, 240, 110, 0.12)
    x += 0.8 * one(ring(t, 0.001, hz("D6"), [(1, 1, 1.0), (1.5, 0.5, 0.8), (2.0, 0.5, 0.6), (3.01, 0.3, 0.35)], 2.2 + 0.4 * k))
    return room(r, x + 0.2 * shards(r, t, 0.02, 0.25, 12, 4500, 10000, (0.05, 0.2)), 1.0, 0.2, 6000)


@sound("HurtLight", -15.0, 0.42, 4)
def _(r, t, k):
    # Into you, not into them: dull and close, no brightness to win anything with.
    x = 0.65 * thud(t, 0.001, 190 - 10 * k, 72, 0.16, 0.03) + 1.4 * one(resonate(band(r, t.size, 120, 1500) * strike(t, 0.002, 0.13), [(240 + 20 * k, 1.0), (520 + 45 * k, 0.8)], 3.0, 0.2))
    x += 0.4 * crack(r, t, 0.001, 0.018, 900, 4500) + 0.25 * air(r, t, 0.09, 0.06, 0.2, 350, 900, 0.6)
    return x + 0.2 * steel(r, t, 0.002, 560 + 40 * k, 0.12)


@sound("HurtHeavy", -12.0, 1.1, 2)
def _(r, t, k):
    # Thrown off your feet: the blow, no air, and a hollow tone behind it.
    x = 0.75 * thud(t, 0.001, 170, 40, 0.6, 0.06) + 1.5 * one(resonate(band(r, t.size, 90, 1400) * strike(t, 0.002, 0.22), [(180, 1.0), (430 + 40 * k, 0.8)], 3.0, 0.25))
    x += 0.8 * crack(r, t, 0.001, 0.04, 700, 5000) + 0.45 * air(r, t, 0.16, 0.12, 0.5, 250, 800, 0.7)
    return room(r, x + 0.2 * one(tone(t, hz("D3") * 1.02) * curve(t, (0, 0), (0.12, 1), (1.1, 0))), 0.8, 0.18, 1500)


@sound("Dissolve", -20.0, 1.3)
def _(r, t, k):
    # Loses hold at once, then blows away.
    x = one(sweep(r, t.size, curve(t, (0, 1800), (1.3, 320)), 0.8) * curve(t, (0, 0), (0.02, 1), (0.4, 0.6), (1.3, 0)))
    x += 0.7 * one(tone(t, curve(t, (0, hz("A4")), (1.3, hz("D3")))) * curve(t, (0, 0), (0.03, 1), (1.2, 0)))
    return room(r, x + 0.3 * shards(r, t, 0.02, 0.9, 26, 1500, 6000), 0.9, 0.3)


def footfall(r, t, k):
    heel, sole = 0.002, 0.042 + 0.006 * k
    x = 0.55 * thud(t, heel, 150, 88 + 6 * k, 0.05) + 0.9 * wood(r, t, heel, 520 + 60 * k, 0.035) + 0.6 * crack(r, t, heel, 0.018, 900, 4200)
    return x + 0.5 * grit(r, t, 1600 * strike(t, sole, 0.07), 900, 6000) + 0.35 * crack(r, t, sole, 0.03, 400, 2400)


for _i in range(3):
    sound("Stone%d" % (_i + 1), -23.0, 0.2)(lambda r, t, k, i=_i: footfall(r, t, i))


# ---- Enemies: every kind says for itself what it is about to do ---------------------------------------------------------------------
# A warning begins low in the mix and grows into the band between 1 and 4 kHz, where nothing of the music lies.


def rush(r, t, at, low, high, down, weight):
    """A blow that is loudest when it lands, not after it."""
    x = 0.9 * air(r, t, at, 0.03, down, low, high, 0.7) + 0.6 * air(r, t, at + 0.01, 0.04, down, low * 0.35, high * 0.3, 0.8)
    return x + weight * 0.55 * push(t, at + 0.01, 0.04, down * 1.2, 140, 66)


@sound("SoldierSweep", -17.5, 0.5, 3)
def _(r, t, k):
    return rush(r, t, 0.06, 300, 1500 + 120 * k, 0.28, 0.8) + 0.45 * edge(r, t, 0.065, 0.03, 0.34, 950 + 70 * k) + 0.2 * chain(r, t, 0.02, 0.2, 5, 1600, 0.05)


@sound("SpearThrust", -17.0, 0.4, 2)
def _(r, t, k):
    return 1.0 * air(r, t, 0.05, 0.03, 0.14, 1100, 2700 + 200 * k, 0.4) + 0.6 * thud(t, 0.02, 160, 84, 0.12) + 0.4 * edge(r, t, 0.055, 0.02, 0.24, 1900) + 0.25 * wood(r, t, 0.012, 340, 0.06)


@sound("HollowTell", -14.8, 0.6, 2)
def _(r, t, k):
    # An echo of a man draws breath, the wrong way round, through a tube.
    x = band(r, t.size, 300, 5000) * curve(t, (0, 0.1), (0.36, 1), (0.42, 0.15), (0.6, 0))
    x = one(resonate(x, [(430 + 30 * k, 1.0), (1180 + 60 * k, 1.2), (2350, 1.0)], 11, 0.03))
    return x + 0.5 * one(tone(t, curve(t, (0, 240), (0.4, 370 + 20 * k))) * curve(t, (0, 0), (0.36, 1), (0.5, 0))) + 0.3 * glass(r, t, 0.36, 1480, 0.2)


@sound("EchoRush", -17.5, 0.5, 3)
def _(r, t, k):
    x = rush(r, t, 0.06, 350, 1450 + 130 * k, 0.26, 0.55)
    return one(resonate(x, [(470 + 30 * k, 1.0), (1240, 1.0), (2300, 0.6)], 7, 0.45)) + 0.2 * glass(r, t, 0.05, 1240, 0.25)


@sound("ClawTell", -15.5, 0.55, 2)
def _(r, t, k):
    # Horn on horn, quicker and quicker.
    x, at, gap = np.zeros(t.size), 0.004, 0.105
    while at < 0.46:
        x += (0.5 + at) * wood(r, t, at, 1150 + 90 * k + 700 * at, 0.045, 1.3)
        at, gap = at + gap, max(gap * 0.8, 0.034)
    return x + 0.2 * grit(r, t, 300 * curve(t, (0, 0.2), (0.45, 1), (0.5, 0)), 1500, 7000)


@sound("ClawSnap", -16.0, 0.32, 2)
def _(r, t, k):
    x = 1.0 * wood(r, t, 0.03, 620 + 50 * k, 0.07, 1.5) + 0.9 * crack(r, t, 0.03, 0.02, 1500, 9000) + 0.7 * wood(r, t, 0.045, 890, 0.05, 1.3)
    return x + 0.5 * thud(t, 0.03, 220, 95, 0.12) + 0.4 * air(r, t, 0.028, 0.02, 0.06, 900, 2500)


@sound("Cut", -18.0, 0.36, 2)
def _(r, t, k):
    # The other claw goes wide: a rough edge, not a blade.
    return rush(r, t, 0.05, 500, 1900 + 150 * k, 0.17, 0.4) + 0.45 * grit(r, t, 1300 * swell(t, 0.06, 0.03, 0.2), 1500, 6000)


@sound("ChainTell", -15.5, 0.75, 2)
def _(r, t, k):
    # The hook goes round overhead: three turns of a chain, each faster.
    x = np.zeros(t.size)
    for i, at in enumerate((0.1, 0.33, 0.52, 0.67)):
        x += (0.5 + 0.17 * i) * air(r, t, at, 0.07, 0.12, 700, 1700 + 230 * i, 0.4) + 0.45 * chain(r, t, max(at - 0.05, 0), 0.1, 5, 1500 + 60 * k, 0.06)
    return x


@sound("HookFling", -16.0, 0.55, 2)
def _(r, t, k):
    x = 0.9 * air(r, t, 0.055, 0.03, 0.2, 700, 2300 + 150 * k, 0.5) + 0.6 * chain(r, t, 0.02, 0.36, 15, 1350, 0.07) * curve(t, (0, 1), (0.5, 0.4))
    return x + 0.5 * push(t, 0.06, 0.04, 0.2, 150, 80) + 0.5 * steel(r, t, 0.3, 980 + 60 * k, 0.16)


@sound("HoofTell", -15.5, 0.65, 2)
def _(r, t, k):
    # Scrapes the ground twice and snorts.
    x = np.zeros(t.size)
    for at in (0.05, 0.27):
        x += grit(r, t, 2400 * swell(t, at + 0.09, 0.08, 0.1), 700, 4500) * 0.8 + 0.6 * thud(t, at, 190, 105, 0.06)
    snort = one(resonate(band(r, t.size, 250, 5000) * swell(t, 0.49, 0.05, 0.16), [(620 + 50 * k, 1.0), (1700, 1.0), (2900, 0.7)], 4, 0.2))
    return x + 1.1 * snort


def gallop(r, t, start, gap, count, base):
    x = np.zeros(t.size)
    for i in range(count):
        at = start + gap * i + (0.05 if i % 2 else 0) + r.uniform(-0.006, 0.006)
        x += r.uniform(0.75, 1.0) * (thud(t, at, base * 2, base, 0.1) + 0.7 * wood(r, t, at, base * 4.4, 0.04) + 0.35 * crack(r, t, at, 0.03, 500, 3000))
    return one(x)


@sound("Stampede", -15.5, 0.85, 2)
def _(r, t, k):
    return gallop(r, t, 0.004, 0.105, 7, 95 - 6 * k) + 0.4 * air(r, t, 0.12, 0.1, 0.6, 300, 900, 0.9)


@sound("SaltTell", -15.5, 0.6, 2)
def _(r, t, k):
    # Runners bite into salt.
    x = 0.8 * grit(r, t, 3800 * curve(t, (0, 0.1), (0.4, 1), (0.55, 0)), 1800, 8000, 0.0012) + 0.8 * edge(r, t, 0.42, 0.35, 0.2, 1500 + 120 * k)
    return x + 0.5 * thud(t, 0.005, 170, 100, 0.09) + 0.5 * thud(t, 0.2, 170, 105, 0.09)


@sound("SaltRush", -16.0, 0.95, 2)
def _(r, t, k):
    env = curve(t, (0, 0), (0.05, 1), (0.6, 0.75), (0.95, 0))
    x = 0.8 * one(band(r, t.size, 1300, 6500) * env) * (0.8 + 0.2 * np.sin(2 * np.pi * 11 * t)) + 0.6 * one(resonate(band(r, t.size, 700, 5000) * env, [(1650 + 90 * k, 1.0), (2480, 0.7)], 25, 0))
    return x + 0.7 * push(t, 0.08, 0.05, 0.7, 130, 80)


@sound("EmberTell", -15.5, 0.6, 2)
def _(r, t, k):
    # Slag that is breathed on: a flare, and cracks in it.
    x = 0.9 * one(band(r, t.size, 350, 2600) * curve(t, (0, 0.05), (0.42, 1), (0.6, 0)) * (0.7 + 0.3 * np.clip(band(r, t.size, 8, 26), -1, 1)))
    return x + 0.7 * grit(r, t, 70 * curve(t, (0, 0.3), (0.4, 1.6), (0.6, 0)), 1600, 8000, 0.0015) + 0.4 * one(tone(t, curve(t, (0, 90), (0.45, 190 + 14 * k))) * curve(t, (0, 0), (0.4, 1), (0.6, 0)))


@sound("EmberRush", -15.5, 0.8, 2)
def _(r, t, k):
    env = curve(t, (0, 0), (0.04, 1), (0.4, 0.7), (0.8, 0))
    x = one(band(r, t.size, 220, 2400) * env * (0.75 + 0.25 * np.clip(band(r, t.size, 12, 40), -1, 1)))
    return x + 0.7 * push(t, 0.06, 0.04, 0.55, 150, 62) + 0.5 * grit(r, t, 90 * env, 1800, 9000, 0.0015) + 0.3 * air(r, t, 0.06, 0.04, 0.3, 600, 2000 + 150 * k)


@sound("WingTell", -15.5, 0.55, 2)
def _(r, t, k):
    # It stands in the air: the wings get quick.
    x, at, gap = np.zeros(t.size), 0.02, 0.085
    while at < 0.47:
        x += (0.5 + at) * air(r, t, at + 0.012, 0.012, 0.05, 700, 1700 + 120 * k + 900 * at, 0.6)
        at, gap = at + gap, max(0.036, gap * 0.87)
    return x + 0.45 * throat(r, t, curve(t, (0, 900), (0.4, 1500 + 120 * k), (0.55, 1300)), 0.3, [(1900, 1.0), (3100, 0.8)], 0.3) * curve(t, (0.12, 0), (0.42, 1), (0.55, 0))


@sound("WingDive", -16.5, 0.5, 2)
def _(r, t, k):
    x = 1.0 * air(r, t, 0.06, 0.04, 0.24, 2600, 1900 + 150 * k, 0.5, 0.35) + 0.5 * push(t, 0.08, 0.05, 0.2, 200, 90)
    for i in range(4):
        x += 0.3 * air(r, t, 0.05 + 0.055 * i, 0.012, 0.04, 800, 1500, 0.6)
    return x


@sound("WoodTell", -15.5, 0.65, 2)
def _(r, t, k):
    # A root pulls itself tight.
    creak = one(resonate(grains(r, t.size, curve(t, (0, 26), (0.5, 120), (0.65, 40)), 0.0012), [(420 + 40 * k, 1.0), (980, 1.0), (1720, 0.9), (2700, 0.5)], 14, 0.05))
    return 1.1 * creak * curve(t, (0, 0.3), (0.5, 1), (0.65, 0)) + 0.4 * grit(r, t, 500 * curve(t, (0, 0.2), (0.5, 1), (0.6, 0)), 400, 3000)


@sound("WoodLash", -15.5, 0.55, 2)
def _(r, t, k):
    x = 0.8 * air(r, t, 0.05, 0.03, 0.16, 500, 1700 + 120 * k, 0.6) + 0.8 * wood(r, t, 0.07, 240, 0.12) + 0.7 * crack(r, t, 0.07, 0.03, 900, 6000)
    return x + 0.8 * thud(t, 0.07, 180, 66, 0.2) + 0.4 * rubble(r, t, 0.09, 0.25, 10, 500, 2600)


@sound("BellTell", -15.5, 0.7, 2)
def _(r, t, k):
    # The mouth of the bell lifts: iron groans and the clapper touches once, choked.
    groan = one(resonate(grains(r, t.size, curve(t, (0, 40), (0.6, 95)), 0.0016), [(230, 1.0), (610 + 30 * k, 1.0), (1400, 0.8), (2300, 0.4)], 18, 0.03)) * curve(t, (0, 0.2), (0.5, 1), (0.7, 0))
    return groan + 0.6 * steel(r, t, 0.4, 560 + 20 * k, 0.22, 4.0)


@sound("BellToll", -13.5, 1.7, 2)
def _(r, t, k):
    # Its stroke is a ring of sound; it hurts where it goes.
    base = 196.0 * (1.0, 1.03)[k]
    x = one(ring(t, 0.002, base, [(1, 1, 1.6), (1.19, 0.7, 1.3), (2.0, 0.9, 1.2), (2.74, 0.6, 0.8), (3.76, 0.5, 0.5), (5.3, 0.35, 0.3)], 1.6))
    return room(r, x + 0.6 * crack(r, t, 0.001, 0.03, 700, 5000) + 0.7 * thud(t, 0.001, 160, 58, 0.4, 0.05) + 0.4 * air(r, t, 0.12, 0.08, 0.5, 200, 700), 1.4, 0.2)


@sound("LightTell", -15.5, 0.6, 2)
def _(r, t, k):
    # The lantern shivers: two high tones that rub against each other.
    x = one((tone(t, curve(t, (0, 1180), (0.45, 1420 + 40 * k))) + tone(t, curve(t, (0, 1235), (0.45, 1530 + 40 * k)))) * curve(t, (0, 0), (0.42, 1), (0.6, 0)))
    return x + 0.5 * throat(r, t, curve(t, (0, 90), (0.5, 160)), 0.7, [(700, 1.0), (1900, 0.8)], 0.3) * curve(t, (0, 0.2), (0.45, 1), (0.6, 0)) + 0.3 * shards(r, t, 0.1, 0.4, 10, 2500, 6000)


@sound("LightSnap", -15.5, 0.5, 2)
def _(r, t, k):
    x = 0.9 * wood(r, t, 0.035, 560 + 40 * k, 0.07, 1.3) + 0.8 * crack(r, t, 0.035, 0.025, 1500, 8000) + 0.6 * air(r, t, 0.035, 0.03, 0.12, 700, 2100)
    return x + 0.6 * throat(r, t, curve(t, (0, 210), (0.4, 120)), 0.8, [(620, 1.0), (1500, 0.9)], 0.3) * swell(t, 0.05, 0.03, 0.35) + 0.4 * thud(t, 0.035, 190, 80, 0.14)


@sound("BudRustle", -13.8, 0.62, 2)
def _(r, t, k):
    # Something fills up: it swells, squeaks, and holds its breath just before it spits.
    f = curve(t, (0, 260), (0.5, 760 + 40 * k), (0.62, 800))
    x = one((tone(t, f) + 0.6 * tone(t, 2.02 * f) + 0.4 * tone(t, 3.1 * f)) * curve(t, (0, 0.1), (0.48, 1), (0.54, 0.05), (0.62, 0)))
    return 0.8 * x + 0.8 * grit(r, t, 420 * curve(t, (0, 0.4), (0.48, 1.4), (0.55, 0)), 1200, 6000, 0.002) + 0.3 * one(tone(t, 5.2 * f) * curve(t, (0.2, 0), (0.48, 1), (0.52, 0)))


@sound("SeedFlight", -16.0, 0.4, 2)
def _(r, t, k):
    # A spit that goes by.
    x = 1.0 * thud(t, 0.002, 520, 150, 0.09, 0.02) + 0.6 * crack(r, t, 0.002, 0.025, 900, 6000) + 0.7 * air(r, t, 0.05, 0.03, 0.26, 3000, 2100 + 150 * k, 0.4, 0.35)
    return x + 0.35 * one(tone(t, curve(t, (0, 1650), (0.4, 520))) * curve(t, (0, 0), (0.03, 1), (0.36, 0)))


@sound("SeedImpact", -18.0, 0.3, 2)
def _(r, t, k):
    return 0.9 * thud(t, 0.001, 300, 120, 0.08) + 0.7 * crack(r, t, 0.001, 0.03, 700, 5000) + 0.6 * rubble(r, t, 0.02, 0.16, 8, 1200, 4500)


@sound("IceTell", -15.5, 0.65, 2)
def _(r, t, k):
    # Three frozen bells find their tones one after the other, as many as shards will come.
    x = np.zeros(t.size)
    for i, f in enumerate((1318, 1568, 1976)):
        x += (0.7 + 0.15 * i) * one(ring(t, 0.02 + 0.17 * i, f * (1 + 0.02 * k), [(1, 1, 0.4), (2.76, 0.6, 0.2), (5.4, 0.3, 0.1)], 6))
    return x + 0.35 * grit(r, t, 600 * curve(t, (0, 0.2), (0.5, 1), (0.65, 0)), 2500, 9000, 0.001)


@sound("IceShot", -16.0, 0.5, 2)
def _(r, t, k):
    x = 0.8 * crack(r, t, 0.002, 0.02, 2000, 11000) + 0.7 * shards(r, t, 0.004, 0.22, 22, 1800, 7000) * 1.5 + 0.5 * thud(t, 0.002, 330, 140, 0.08)
    for i in range(3):
        x += 0.5 * air(r, t, 0.03 + 0.045 * i, 0.02, 0.12, 1500, 2700 + 300 * i, 0.35)
    return x + 0.4 * glass(r, t, 0.003, 1976 + 60 * k, 0.4)


@sound("PotTell", -15.0, 0.65, 2)
def _(r, t, k):
    # The belly boils: bubbles that come up faster, and the skin that stretches.
    x, at = np.zeros(t.size), 0.01
    while at < 0.52:
        f = r.uniform(190, 300) * (1 + at)
        y = np.clip(t - at, 0, None)
        x += r.uniform(0.6, 1.0) * np.sin(2 * np.pi * (f * y + 900 * y ** 2)) * strike(t, at, 0.09, 0.006)
        at += r.uniform(0.03, 0.075) * (1.25 - at)
    return one(x) + 0.7 * throat(r, t, curve(t, (0, 62), (0.5, 105 + 6 * k)), 0.7, [(340, 1.0), (900, 0.7), (1800, 0.4)], 0.2) * curve(t, (0, 0.1), (0.5, 1), (0.6, 0))


@sound("PotLob", -15.5, 0.55, 2)
def _(r, t, k):
    x = 1.0 * thud(t, 0.002, 300, 70, 0.26, 0.05) + 0.7 * one(resonate(band(r, t.size, 200, 3500) * swell(t, 0.03, 0.02, 0.24), [(420 + 40 * k, 1.0), (1050, 0.9)], 4, 0.2))
    return x + 0.4 * air(r, t, 0.1, 0.06, 0.35, 500, 1100) + 0.4 * grit(r, t, 160 * strike(t, 0.02, 0.4), 1500, 7000)


@sound("SlagLand", -14.5, 0.95, 2)
def _(r, t, k):
    # A wet blow, then it hisses where it lies.
    x = 1.0 * thud(t, 0.002, 210, 58, 0.24, 0.035) + 0.7 * one(resonate(band(r, t.size, 150, 2500) * strike(t, 0.002, 0.16), [(300, 1.0), (760 + 60 * k, 0.9)], 3, 0.2))
    return x + 0.45 * one(band(r, t.size, 2200, 9000) * curve(t, (0, 0), (0.05, 1), (0.95, 0))) + 0.4 * grit(r, t, 60 * curve(t, (0, 1), (0.9, 0.1)), 1200, 7000, 0.002)


# ---- Bosses: each its own beast ------------------------------------------------------------------------------------------------------
# A heavy warning lasts as long as the time there is to do something about it, and stops just before the blow: that gap is a sound too.


def stamp(r, t, at, high, low, decay, dirt=0.5, body=1.0):
    """A great weight comes down."""
    x = 0.85 * thud(t, at, high, low, decay, 0.05) + body * 1.2 * one(resonate(band(r, t.size, 90, 1600) * strike(t, at, decay * 0.5), [(low * 3.1, 1.0), (low * 7.3, 0.7)], 2.5, 0.25))
    return x + 0.6 * crack(r, t, at, 0.035, 500, 4500) + dirt * rubble(r, t, at + 0.03, decay * 1.2, 18, 400, 2600)


# The Clockhorn Ram: clockwork and hooves.

@sound("RamClick", -14.0, 0.42)
def _(r, t, k):
    # One notch of the spring in its horns; the game raises the pitch with each. One click, one run.
    x = 1.0 * crack(r, t, 0.002, 0.008, 2000, 9000) + 1.0 * steel(r, t, 0.002, 1050, 0.24, 3.0) + 0.7 * wood(r, t, 0.002, 520, 0.06) + 0.6 * thud(t, 0.002, 260, 130, 0.09)
    return x + 0.4 * steel(r, t, 0.05, 1560, 0.1, 3.0)


@sound("RamRun", -14.0, 1.25, 2)
def _(r, t, k):
    whirr = one(resonate(grains(r, t.size, curve(t, (0, 150), (1.2, 60)), 0.0008), [(1300, 1.0), (2150, 0.8), (3300, 0.4)], 9, 0.1)) * curve(t, (0, 0), (0.02, 1), (1.2, 0))
    return 1.1 * gallop(r, t, 0.01, 0.125, 9, 74 - 4 * k) * curve(t, (0, 1), (0.9, 0.8), (1.25, 0)) + 0.45 * whirr + 0.4 * one(band(r, t.size, 120, 700) * curve(t, (0, 0), (0.15, 1), (1.25, 0)))


@sound("RamSweepTell", -15.5, 0.55)
def _(r, t, k):
    x = throat(r, t, curve(t, (0, 74), (0.3, 118), (0.55, 86)), 0.55, [(360, 1.0), (820, 1.0), (1900, 0.8), (2700, 0.4)], 0.5) * curve(t, (0, 0), (0.06, 0.8), (0.4, 1), (0.52, 0))
    return x + 0.45 * one(resonate(grains(r, t.size, curve(t, (0, 25), (0.5, 90)), 0.0008), [(1300, 1.0), (2300, 0.8)], 10, 0.05)) * curve(t, (0, 0.4), (0.48, 1), (0.52, 0))


@sound("RamSweep", -14.0, 0.6, 2)
def _(r, t, k):
    return rush(r, t, 0.07, 160, 900 + 90 * k, 0.36, 1.2) + 0.35 * wood(r, t, 0.06, 300, 0.12) + 0.4 * grit(r, t, 1800 * swell(t, 0.09, 0.05, 0.3), 400, 3000)


@sound("RamHooves", -12.5, 0.95, 2)
def _(r, t, k):
    return room(r, stamp(r, t, 0.002, 170, 46, 0.4) + 0.8 * stamp(r, t, 0.055 + 0.01 * k, 180, 52, 0.3) + 0.3 * steel(r, t, 0.004, 480, 0.25), 0.8, 0.14, 2000)


@sound("RamCrash", -11.5, 1.6)
def _(r, t, k):
    x = 1.2 * stamp(r, t, 0.002, 190, 40, 0.6, 1.0) + 0.8 * steel(r, t, 0.003, 390, 0.9, 4.0) + 0.7 * crack(r, t, 0.002, 0.14, 300, 3500)
    unwind = one(resonate(grains(r, t.size, curve(t, (0, 0), (0.2, 160), (1.5, 8)), 0.0008), [(1450, 1.0), (2500, 0.7)], 12, 0.05)) * curve(t, (0.15, 0), (0.3, 1), (1.5, 0.2))
    return room(r, x + 0.4 * rubble(r, t, 0.1, 1.1, 40, 300, 2500) + 0.35 * unwind, 1.0, 0.16)


@sound("RamRoar", -12.5, 1.7)
def _(r, t, k):
    pitch = curve(t, (0, 95), (0.25, 168), (0.9, 150), (1.6, 80)) * (1 + 0.05 * np.sin(2 * np.pi * 13 * t))
    x = throat(r, t, pitch, 0.6, [(430, 1.0), (980, 1.1), (2100, 0.8), (3000, 0.4)], 0.35) * curve(t, (0, 0), (0.08, 1), (1.0, 0.8), (1.6, 0))
    return room(r, x + 0.4 * one(tone(t, pitch / 2) * curve(t, (0, 0), (0.1, 1), (1.6, 0))), 1.6, 0.3)


# The Belfry Stag: dry wood, bells hung in it.

def bells(r, t, at, spread, count, low=520, high=1500, decay=0.5):
    x = np.zeros(t.size)
    for _ in range(count):
        x += r.uniform(0.4, 1) * ring(t, at + spread * r.random(), low * (high / low) ** r.random(), [(1, 1, decay), (1.19, 0.5, decay * 0.8), (2.0, 0.6, decay * 0.6), (2.74, 0.5, decay * 0.4), (3.76, 0.3, decay * 0.2)], 3)
    return one(x)


@sound("StagScrape", -15.0, 0.6, 2)
def _(r, t, k):
    x = 1.0 * grit(r, t, 3000 * swell(t, 0.17, 0.13, 0.16), 500, 3800, 0.003) + 0.8 * thud(t, 0.02, 150, 70, 0.12) + 0.5 * wood(r, t, 0.02, 260, 0.08)
    return x + 0.4 * bells(r, t, 0.12, 0.12, 3, 700, 1300 + 60 * k, 0.3)


@sound("StagRun", -14.0, 1.25, 2)
def _(r, t, k):
    return gallop(r, t, 0.006, 0.15, 7, 82 - 4 * k) * curve(t, (0, 1), (0.9, 0.8), (1.25, 0)) + 0.55 * bells(r, t, 0.0, 0.9, 14, 560, 1500, 0.3) + 0.3 * one(band(r, t.size, 150, 900) * curve(t, (0, 0), (0.12, 1), (1.2, 0)))


@sound("StagRakeTell", -15.5, 0.55)
def _(r, t, k):
    creak = one(resonate(grains(r, t.size, curve(t, (0, 20), (0.5, 100)), 0.0014), [(300, 1.0), (760, 1.0), (1500, 0.9), (2400, 0.5)], 13, 0.05))
    return creak * curve(t, (0, 0.3), (0.45, 1), (0.53, 0)) + 0.5 * bells(r, t, 0.02, 0.4, 6, 800, 1700, 0.16)


@sound("StagRake", -14.0, 0.7, 2)
def _(r, t, k):
    x = rush(r, t, 0.07, 260, 1300 + 120 * k, 0.32, 0.9) + 0.4 * wood(r, t, 0.05, 330, 0.1)
    return x + 0.6 * bells(r, t, 0.04, 0.16, 7, 600, 1700, 0.35)


@sound("StagHoof", -12.5, 1.0, 2)
def _(r, t, k):
    return room(r, stamp(r, t, 0.002, 180, 50, 0.42, 0.6) + 0.55 * wood(r, t, 0.002, 170, 0.2) + 0.5 * bells(r, t, 0.02, 0.05, 5, 420, 1000, 0.6), 0.9, 0.15)


@sound("StagSnag", -13.0, 1.0)
def _(r, t, k):
    # The antlers are caught in the wood. Now.
    x = 1.0 * wood(r, t, 0.002, 210, 0.22, 1.3) + 0.9 * crack(r, t, 0.002, 0.05, 700, 6000) + 0.8 * thud(t, 0.002, 170, 60, 0.25) + 0.6 * bells(r, t, 0.02, 0.5, 14, 500, 1800, 0.3)
    return x + 0.5 * one(resonate(grains(r, t.size, curve(t, (0, 0), (0.15, 70), (0.9, 25)), 0.0014), [(520, 1.0), (1150, 1.0), (1900, 0.6)], 12, 0.05))


@sound("StagPeal", -13.0, 2.2, 2)
def _(r, t, k):
    # One of its great bells; a ring of sound goes out from it.
    x = one(ring(t, 0.002, (146.8, 174.6)[k], [(0.5, 0.6, 2.0), (1, 1, 2.0), (1.19, 0.75, 1.7), (1.5, 0.4, 1.4), (2.0, 0.9, 1.5), (2.74, 0.5, 0.9), (4.1, 0.4, 0.5)], 1.2))
    return room(r, x + 0.4 * crack(r, t, 0.001, 0.03, 600, 4500) + 0.5 * thud(t, 0.001, 130, 55, 0.4), 1.8, 0.22)


@sound("StagCall", -13.5, 1.9)
def _(r, t, k):
    pitch = curve(t, (0, 190), (0.35, 392), (1.1, 370), (1.8, 220)) * (1 + 0.012 * np.sin(2 * np.pi * 6 * t))
    x = throat(r, t, pitch, 0.25, [(640, 1.0), (1250, 1.1), (2500, 0.7)], 0.3, 6) * curve(t, (0, 0), (0.12, 1), (1.2, 0.8), (1.8, 0))
    return room(r, x + 0.3 * one(tone(t, pitch / 2) * curve(t, (0, 0), (0.2, 1), (1.7, 0))) + 0.25 * bells(r, t, 0.3, 1.0, 7, 600, 1300, 0.5), 2.0, 0.35)


# The Kiln Pangolin: plates over a fire.

def plates(r, t, at, spread, count, base=620, decay=0.1):
    x = np.zeros(t.size)
    for i in range(count):
        x += r.uniform(0.5, 1) * ring(t, at + spread * i / count + r.uniform(0, 0.008), base * r.uniform(0.8, 1.35), [(1, 1, decay), (1.71, 0.8, decay * 0.7), (2.93, 0.7, decay * 0.5), (4.6, 0.4, decay * 0.3)], 0, 0.0006)
    return one(x)


@sound("PangolinCurl", -14.0, 0.75)
def _(r, t, k):
    # Plate after plate folds in, faster and higher. The last one shuts.
    x, at, gap, i = np.zeros(t.size), 0.01, 0.085, 0
    while at < 0.6:
        x += (0.5 + 0.8 * at) * plates(r, t, at, 0.02, 2, 520 + 55 * i, 0.09)
        at, gap, i = at + gap, max(gap * 0.86, 0.03), i + 1
    return x + 0.9 * steel(r, t, 0.64, 520, 0.14) + 0.7 * thud(t, 0.64, 190, 80, 0.1) + 0.3 * one(band(r, t.size, 300, 1500) * curve(t, (0, 0), (0.6, 1), (0.64, 0)))


@sound("PangolinRoll", -14.0, 1.3, 2)
def _(r, t, k):
    # Round and heavy: the same edge hits the ground again and again.
    turn = 0.5 + 0.5 * np.sin(2 * np.pi * np.cumsum(curve(t, (0, 6), (0.4, 11), (1.3, 10))) / SR)
    env = curve(t, (0, 0), (0.06, 1), (0.8, 0.85), (1.3, 0))
    x = one(band(r, t.size, 60, 520) * turn ** 2 * env) * 1.1 + 0.6 * one(resonate(band(r, t.size, 400, 4000) * turn ** 4 * env, [(640 + 30 * k, 1.0), (1180, 0.9), (2100, 0.8)], 8, 0.1))
    return x + 0.6 * thud(t, 0.004, 170, 60, 0.25) + 0.4 * grit(r, t, 1500 * env, 700, 3800)


@sound("PangolinBounce", -13.0, 0.8, 2)
def _(r, t, k):
    return stamp(r, t, 0.002, 210, 62, 0.3, 0.6) + 0.8 * plates(r, t, 0.002, 0.09, 7, 560 + 40 * k, 0.16) + 0.4 * steel(r, t, 0.002, 440, 0.4)


@sound("PangolinCrack", -12.0, 1.4)
def _(r, t, k):
    # Bursts open on its back.
    x = stamp(r, t, 0.002, 190, 48, 0.5, 1.0) + 0.9 * crack(r, t, 0.002, 0.09, 900, 7000) + 0.8 * plates(r, t, 0.01, 0.7, 22, 700, 0.16) + 0.6 * steel(r, t, 0.004, 480, 0.8)
    return room(r, x + 0.35 * one(band(r, t.size, 2000, 8000) * curve(t, (0, 0), (0.1, 1), (1.4, 0))), 0.9, 0.15)


@sound("PangolinRattle", -14.5, 0.75)
def _(r, t, k):
    # The blades on its back stand up and shiver: the tail, or a throw.
    shiver = 0.5 + 0.5 * np.sign(np.sin(2 * np.pi * np.cumsum(curve(t, (0, 16), (0.65, 34))) / SR))
    x = one(resonate(band(r, t.size, 900, 7000) * shiver, [(1350, 1.0), (2280, 1.0), (3400, 0.7)], 9, 0.12)) * curve(t, (0, 0.2), (0.6, 1), (0.68, 0))
    return x + 0.5 * throat(r, t, curve(t, (0, 58), (0.6, 84)), 0.6, [(380, 1.0), (950, 0.7)], 0.3) * curve(t, (0, 0), (0.5, 1), (0.68, 0))


@sound("PangolinWhip", -14.0, 0.65, 2)
def _(r, t, k):
    return rush(r, t, 0.075, 200, 1200 + 100 * k, 0.34, 1.0) + 0.6 * plates(r, t, 0.02, 0.2, 9, 900, 0.07) + 0.35 * grit(r, t, 1500 * swell(t, 0.09, 0.05, 0.25), 600, 3500)


@sound("PangolinClaw", -14.5, 0.5, 2)
def _(r, t, k):
    return rush(r, t, 0.05, 350, 1500 + 120 * k, 0.2, 0.9) + 0.8 * thud(t, 0.09, 190, 74, 0.16) + 0.6 * grit(r, t, 2600 * swell(t, 0.1, 0.03, 0.18), 700, 5000) + 0.3 * steel(r, t, 0.09, 1250, 0.1)


@sound("PangolinThrow", -14.5, 0.8, 2)
def _(r, t, k):
    x = 0.8 * steel(r, t, 0.004, 1150 + 70 * k, 0.24) + 0.6 * crack(r, t, 0.003, 0.02, 1500, 9000)
    for i in range(5):
        x += 0.5 * air(r, t, 0.06 + 0.075 * i, 0.03, 0.06, 1200, 2700 - 200 * i, 0.4)
    return x + 0.4 * push(t, 0.05, 0.04, 0.3, 160, 90)


@sound("BladeStick", -15.0, 0.55, 3)
def _(r, t, k):
    # A plate drives into the floor and quivers.
    x = 0.9 * crack(r, t, 0.002, 0.02, 900, 7000) + 0.9 * thud(t, 0.002, 230, 82, 0.13) + 0.8 * steel(r, t, 0.003, 720 + 80 * k, 0.4) * (0.75 + 0.25 * np.sin(2 * np.pi * 27 * t))
    return x + 0.4 * rubble(r, t, 0.02, 0.2, 8, 900, 3800)


@sound("TooFast", -18.0, 0.26, 3)
def _(r, t, k):
    # Too soon: the blade knocks against its own guard, twice, and has no ring to it.
    x = 0.0
    for at, base, much in ((0.004, 300 + 14 * k, 1.0), (0.072, 214 + 10 * k, 0.75)):
        x = x + much * (0.9 * wood(r, t, at, base, 0.045, 1.1) + 0.45 * crack(r, t, at, 0.012, 700, 4200) + 0.35 * thud(t, at, 190, 120, 0.05))
    return x


@sound("PangolinPour", -15.0, 1.9)
def _(r, t, k):
    # Slag runs out of the ladle above.
    x = one(band(r, t.size, 90, 900) * curve(t, (0, 0), (0.25, 1), (1.3, 0.8), (1.9, 0)) * (0.8 + 0.2 * np.clip(band(r, t.size, 3, 14), -1.5, 1.5)))
    return x + 0.4 * one(band(r, t.size, 2000, 8500) * curve(t, (0, 0), (0.5, 1), (1.9, 0))) + 0.35 * grit(r, t, 60, 1200, 6500, 0.002) * curve(t, (0, 0), (0.3, 1), (1.9, 0))


@sound("PourTell", -15.0, 1.1)
def _(r, t, k):
    # The ladle tips: iron that doesn't want to.
    x = one(resonate(grains(r, t.size, curve(t, (0, 45), (0.9, 130)), 0.0012), [(280, 1.0), (930, 1.0), (1650, 1.0), (2600, 0.7)], 24, 0.02)) * curve(t, (0, 0.2), (0.25, 1), (0.9, 0.8), (1.1, 0))
    return x + 0.4 * chain(r, t, 0.02, 0.8, 11, 900, 0.12)


# The Lantern Heron: bamboo, water, a great throat.

@sound("HeronTell", -14.5, 0.7)
def _(r, t, k):
    # Clatters with its beak, faster and faster, and stops: now it strikes.
    x, at, gap = np.zeros(t.size), 0.004, 0.115
    while at < 0.58:
        x += (0.55 + 0.7 * at) * (wood(r, t, at, 830, 0.05, 1.4) + 0.4 * crack(r, t, at, 0.008, 1800, 7000))
        at, gap = at + gap, max(gap * 0.8, 0.033)
    return x


@sound("HeronSpear", -13.5, 0.55, 2)
def _(r, t, k):
    x = 1.0 * air(r, t, 0.05, 0.03, 0.14, 1000, 2500 + 150 * k, 0.4) + 0.9 * wood(r, t, 0.06, 420, 0.1, 1.3) + 0.8 * crack(r, t, 0.06, 0.025, 900, 6000)
    return x + 0.8 * thud(t, 0.06, 220, 74, 0.2) + 0.3 * one(band(r, t.size, 900, 6000) * swell(t, 0.1, 0.04, 0.35))


@sound("HeronWingsTell", -15.0, 0.8)
def _(r, t, k):
    # The wings go up and take all the air with them.
    x = 1.0 * one(sweep(r, t.size, curve(t, (0, 260), (0.65, 1500)), 0.8) * curve(t, (0, 0), (0.62, 1), (0.7, 0))) + 0.5 * grit(r, t, 260 * curve(t, (0, 0.2), (0.6, 1), (0.7, 0)), 1200, 5000, 0.003)
    return x + 0.5 * one(tone(t, curve(t, (0, 70), (0.65, 130))) * curve(t, (0, 0), (0.6, 1), (0.7, 0)))


@sound("HeronWings", -13.5, 0.8, 2)
def _(r, t, k):
    x = 1.0 * air(r, t, 0.06, 0.04, 0.5, 200, 750 + 60 * k, 1.0) + 0.6 * push(t, 0.06, 0.04, 0.45, 120, 50) + 0.5 * grit(r, t, 700 * swell(t, 0.07, 0.04, 0.4), 900, 4500, 0.003)
    return x + 0.4 * air(r, t, 0.09, 0.05, 0.35, 900, 2200)


@sound("HeronCall", -13.0, 1.6)
def _(r, t, k):
    x = np.zeros(t.size)
    for at, high, long in ((0.0, 330, 0.5), (0.55, 290, 0.95)):
        y = np.clip(t - at, 0, None)
        x += throat(r, t, curve(y, (0, high * 0.8), (0.07, high), (long, high * 0.6)), 0.65, [(780, 1.0), (1650, 1.2), (2700, 0.9)], 0.35, 7) * curve(y, (0, 0), (0.03, 1), (long * 0.6, 0.7), (long, 0)) * after(t, at)
    return room(r, x, 1.4, 0.28)


# The Mirror Ray: water and a voice under it.

@sound("RayTell", -14.5, 1.0)
def _(r, t, k):
    # The water draws together over it.
    x = one(sweep(r, t.size, curve(t, (0, 350), (0.85, 1900)), 0.7) * curve(t, (0, 0.05), (0.82, 1), (0.92, 0)))
    pitch = curve(t, (0, 105), (0.85, 210), (1.0, 200))
    return x + 0.8 * one((tone(t, pitch) + 0.6 * tone(t, 2.51 * pitch) + 0.5 * tone(t, 5.02 * pitch)) * curve(t, (0, 0), (0.8, 1), (0.92, 0)))


@sound("RaySkim", -14.0, 1.1, 2)
def _(r, t, k):
    # The wing cuts the surface: there at once, then the wake.
    x = 1.0 * air(r, t, 0.07, 0.05, 0.4, 350, 1300 + 120 * k, 0.9) + 0.5 * push(t, 0.08, 0.05, 0.5, 130, 55)
    return x + 1.0 * one(band(r, t.size, 700, 6000) * curve(t, (0, 0), (0.09, 1), (0.3, 0.5), (1.1, 0)) * (0.8 + 0.2 * np.clip(band(r, t.size, 6, 22), -1.5, 1.5)))


@sound("RayLash", -14.0, 0.6, 2)
def _(r, t, k):
    x = 1.0 * air(r, t, 0.06, 0.03, 0.15, 700, 2300 + 150 * k, 0.45) + 1.0 * crack(r, t, 0.075, 0.02, 1200, 8000) + 0.7 * thud(t, 0.075, 210, 80, 0.14)
    return x + 0.45 * one(band(r, t.size, 900, 7000) * swell(t, 0.1, 0.03, 0.4))


@sound("RayDive", -14.0, 1.2)
def _(r, t, k):
    x = 1.0 * thud(t, 0.004, 150, 44, 0.6, 0.08) + 0.9 * one(sweep(r, t.size, curve(t, (0, 1400), (0.8, 260)), 0.9) * curve(t, (0, 0), (0.03, 1), (0.4, 0.6), (1.2, 0)))
    for _ in range(12):
        at, f = 0.25 + 0.7 * r.random(), r.uniform(260, 620)
        y = np.clip(t - at, 0, None)
        x += 0.12 * np.sin(2 * np.pi * (f * y + 700 * y ** 2)) * strike(t, at, 0.09, 0.006)
    return x


# The guard-lord: a man in iron, four times too large.

@sound("LordTell", -14.5, 0.6, 2)
def _(r, t, k):
    # Lifts it: plates, straps, and the edge that begins to sing.
    x = 0.8 * plates(r, t, 0.01, 0.16, 5, 480, 0.12) + 0.7 * thud(t, 0.004, 140, 72, 0.14) + 0.7 * air(r, t, 0.3, 0.2, 0.2, 250, 900, 0.7)
    return x + 1.0 * edge(r, t, 0.48, 0.3, 0.12, 780 + 60 * k) * curve(t, (0, 0.2), (0.48, 1), (0.58, 0))


@sound("LordLand", -12.0, 1.1)
def _(r, t, k):
    return room(r, stamp(r, t, 0.002, 180, 42, 0.5, 0.8) + 0.8 * plates(r, t, 0.004, 0.14, 9, 420, 0.2) + 0.4 * steel(r, t, 0.01, 360, 0.5), 0.8, 0.14)


@sound("HookLow", -14.0, 0.65, 2)
def _(r, t, k):
    return rush(r, t, 0.07, 170, 950 + 90 * k, 0.36, 1.1) + 0.5 * edge(r, t, 0.08, 0.04, 0.4, 620 + 40 * k) + 0.35 * chain(r, t, 0.03, 0.25, 7, 1100, 0.07)


@sound("HookThrust", -14.0, 0.5, 2)
def _(r, t, k):
    x = 1.0 * air(r, t, 0.05, 0.03, 0.2, 700, 2000 + 150 * k, 0.45) + 0.9 * thud(t, 0.03, 180, 68, 0.2) + 0.5 * edge(r, t, 0.06, 0.03, 0.3, 1050)
    return x + 0.35 * plates(r, t, 0.01, 0.08, 4, 560, 0.09)


@sound("Hook", -13.5, 0.8, 2)
def _(r, t, k):
    x = rush(r, t, 0.08, 200, 1100 + 80 * k, 0.45, 1.1) + 0.6 * chain(r, t, 0.04, 0.45, 15, 950, 0.1)
    return x + 0.45 * edge(r, t, 0.09, 0.04, 0.45, 740)


# The Customs Machine: iron, chain, steam.

def steam(r, t, at, up, down):
    return one(band(r, t.size, 1800, 9000) * swell(t, at, up, down))


@sound("MachineTell", -13.5, 0.9)
def _(r, t, k):
    # The feet are set and the chain goes tight, notch by notch.
    x, at, gap, i = 0.9 * thud(t, 0.004, 160, 62, 0.2) + 0.7 * steel(r, t, 0.004, 380, 0.3), 0.12, 0.13, 0
    while at < 0.8:
        x += (0.6 + 0.5 * at) * (steel(r, t, at, 820 + 80 * i, 0.12) + 0.6 * crack(r, t, at, 0.01, 1500, 7000))
        at, gap, i = at + gap, max(gap * 0.84, 0.05), i + 1
    return x + 0.4 * steam(r, t, 0.75, 0.5, 0.12)


@sound("MachineCharge", -13.0, 1.2)
def _(r, t, k):
    x = 0.8 * steam(r, t, 0.03, 0.02, 0.4) + 1.0 * one(band(r, t.size, 60, 700) * curve(t, (0, 0), (0.05, 1), (0.9, 0.7), (1.2, 0)))
    for i in range(7):
        x += 0.55 * (thud(t, 0.03 + 0.13 * i, 170, 66, 0.12) + 0.5 * steel(r, t, 0.03 + 0.13 * i, 460, 0.1))
    return x + 0.4 * chain(r, t, 0.02, 0.9, 20, 1000, 0.07)


@sound("MachineSlamTell", -13.5, 0.85)
def _(r, t, k):
    # It goes up on its winch, higher and higher.
    pitch = curve(t, (0, 95), (0.72, 330), (0.85, 330))
    x = throat(r, t, pitch, 0.35, [(700, 1.0), (1500, 1.2), (2600, 0.9)], 0.15, 7, 0.01) * curve(t, (0, 0.2), (0.68, 1), (0.75, 0))
    return x + 0.6 * one(resonate(grains(r, t.size, curve(t, (0, 18), (0.7, 60)), 0.001), [(900, 1.0), (1900, 1.0)], 10, 0.1)) * after(0.74 - t, 0) + 0.3 * steam(r, t, 0.05, 0.03, 0.2)


@sound("MachineSlam", -12.0, 1.3)
def _(r, t, k):
    x = 1.2 * stamp(r, t, 0.002, 180, 38, 0.6, 0.9) + 0.9 * steel(r, t, 0.003, 290, 0.8, 4.0) + 0.6 * plates(r, t, 0.01, 0.25, 10, 500, 0.16)
    return room(r, x + 0.4 * steam(r, t, 0.12, 0.05, 0.7), 1.0, 0.16)


@sound("MachineSpin", -14.0, 1.0)
def _(r, t, k):
    x = np.zeros(t.size)
    for i in range(3):
        x += (1.0 - 0.15 * i) * rush(r, t, 0.08 + 0.26 * i, 220, 1300, 0.2, 0.9)
    return x + 0.5 * chain(r, t, 0.02, 0.8, 22, 1050, 0.07)


# The Mill Hare, the hounds, the keeper, the double, the woodcutter.

@sound("HareTell", -14.5, 0.62, 2)
def _(r, t, k):
    # A hare that drums: hollow and quick.
    x = np.zeros(t.size)
    for i, at in enumerate((0.004, 0.105, 0.2, 0.29, 0.375, 0.455)):
        x += (0.55 + 0.09 * i) * (thud(t, at, 260 + 12 * i, 125, 0.08) + 0.7 * wood(r, t, at, 480 + 24 * i + 20 * k, 0.05) + 0.3 * crack(r, t, at, 0.012, 1200, 5000))
    return x


@sound("HareKick", -14.0, 0.5, 2)
def _(r, t, k):
    x = 0.7 * thud(t, 0.03, 240, 68, 0.2, 0.03) + 1.0 * air(r, t, 0.03, 0.02, 0.14, 700, 1900 + 100 * k, 0.6) + 0.6 * crack(r, t, 0.03, 0.03, 700, 4500)
    return x + 0.5 * wood(r, t, 0.03, 380, 0.08) + 0.4 * grit(r, t, 1500 * strike(t, 0.04, 0.25), 500, 3500)


@sound("HareLand", -13.0, 0.85, 3)
def _(r, t, k):
    return stamp(r, t, 0.002, 180, 52 + 3 * k, 0.36, 0.7)


@sound("HoundGrowl", -14.5, 0.75, 3)
def _(r, t, k):
    pitch = curve(t, (0, 62 + 5 * k), (0.6, 104 + 6 * k), (0.75, 90))
    x = throat(r, t, pitch, 0.75, [(420 + 30 * k, 1.0), (1100, 1.1), (2150, 1.0), (3100, 0.5)], 0.35, 5) * curve(t, (0, 0), (0.1, 0.6), (0.6, 1), (0.72, 0))
    return x + 0.3 * one(tone(t, pitch) * curve(t, (0, 0), (0.5, 1), (0.72, 0)))


@sound("HoundSnap", -14.0, 0.45, 3)
def _(r, t, k):
    bark = throat(r, t, curve(t, (0, 260 + 20 * k), (0.12, 330), (0.3, 170)), 0.6, [(650, 1.0), (1350 + 60 * k, 1.2), (2500, 0.8)], 0.4, 4) * swell(t, 0.045, 0.02, 0.24)
    return bark + 0.9 * wood(r, t, 0.05, 760 + 50 * k, 0.04, 1.4) + 0.6 * crack(r, t, 0.05, 0.012, 1800, 8000) + 0.4 * thud(t, 0.045, 200, 90, 0.1)


@sound("HoundLeap", -15.0, 0.55, 2)
def _(r, t, k):
    bark = throat(r, t, curve(t, (0, 170), (0.12, 300 + 25 * k), (0.4, 210)), 0.6, [(600, 1.0), (1400, 1.1), (2400, 0.6)], 0.4, 4) * swell(t, 0.07, 0.04, 0.3)
    return 0.8 * bark + 0.7 * air(r, t, 0.08, 0.05, 0.3, 350, 1300, 0.7) + 0.6 * thud(t, 0.006, 170, 80, 0.1) + 0.3 * grit(r, t, 1500 * strike(t, 0.01, 0.2), 600, 3500)


@sound("HoundHowl", -13.0, 2.1)
def _(r, t, k):
    pitch = curve(t, (0, 196), (0.3, 370), (1.3, 392), (2.0, 262)) * (1 + 0.014 * np.sin(2 * np.pi * 5.3 * t) * curve(t, (0, 0), (0.6, 1)))
    second = curve(t, (0, 196), (0.5, 196), (0.8, 311), (1.4, 330), (2.0, 240))
    x = throat(r, t, pitch, 0.12, [(560, 1.0), (1120, 0.9), (2400, 0.4)], 0.2, 6, 0.008) * curve(t, (0, 0), (0.15, 1), (1.4, 0.9), (2.05, 0))
    x += 0.6 * throat(r, t, second, 0.15, [(620, 1.0), (1240, 0.8), (2300, 0.4)], 0.2, 6, 0.008) * curve(t, (0.4, 0), (0.7, 1), (1.5, 0.8), (2.05, 0))
    return room(r, x, 2.0, 0.35)


@sound("KeeperTell", -14.5, 0.8, 2)
def _(r, t, k):
    # Lamps that sway and glass that gathers: a chord that pulls itself up.
    x, f = np.zeros(t.size), (hz("C5"), hz("Eb5"), hz("Ab5"))
    for i, base in enumerate(f):
        x += one(tone(t, curve(t, (0, base * 0.94), (0.66, base * (1 + 0.01 * k)))) * curve(t, (0, 0), (0.62, 1), (0.7, 0))) * (1, 0.8, 0.7)[i]
    return 0.6 * x + 0.5 * chain(r, t, 0.02, 0.4, 7, 1300, 0.12) + 0.6 * one(sweep(r, t.size, curve(t, (0, 300), (0.66, 1800)), 0.7) * curve(t, (0, 0), (0.62, 1), (0.7, 0)))


@sound("KeeperPole", -13.5, 0.75, 3)
def _(r, t, k):
    x = rush(r, t, 0.065, 200, 1250 + 110 * k, 0.32, 1.0) + 0.45 * wood(r, t, 0.05, 280, 0.12)
    return x + 0.35 * chain(r, t, 0.05, 0.2, 5, 1500, 0.1) + 0.3 * glass(r, t, 0.07, (hz("C5"), hz("Eb5"), hz("G5"))[k], 0.5)


@sound("DoubleTell", -14.5, 0.6, 2)
def _(r, t, k):
    # Your own steel, turned round in time.
    x = steel(r, seconds(0.6), 0.02, 1180 + 60 * k, 0.6, 4.0)[::-1][: t.size]
    x = one(x[: t.size]) * curve(t, (0, 0.5), (0.5, 1), (0.58, 0))
    return x + 0.6 * one(sweep(r, t.size, curve(t, (0, 450), (0.52, 2100)), 0.6) * curve(t, (0, 0), (0.5, 1), (0.56, 0))) + 0.4 * one(tone(t, curve(t, (0, 82), (0.5, 165))) * curve(t, (0, 0), (0.5, 1), (0.58, 0)))


@sound("AxeTell", -15.0, 0.7)
def _(r, t, k):
    # Plants his feet, breathes in, draws the long axe back over the ground.
    breath = one(resonate(band(r, t.size, 250, 4000) * curve(t, (0, 0), (0.45, 1), (0.6, 0)), [(520, 1.0), (1500, 1.0), (2600, 0.6)], 5, 0.1))
    return breath + 0.8 * thud(t, 0.004, 150, 70, 0.15) + 0.7 * thud(t, 0.13, 150, 74, 0.13) + 0.6 * grit(r, t, 1400 * swell(t, 0.36, 0.2, 0.2), 600, 4000) + 0.4 * edge(r, t, 0.5, 0.3, 0.1, 1100)


@sound("AxeSwing", -14.0, 0.6, 2)
def _(r, t, k):
    return rush(r, t, 0.07, 170, 1050 + 90 * k, 0.34, 1.2) + 0.4 * edge(r, t, 0.08, 0.04, 0.35, 840)


@sound("SpearBrace", -15.0, 0.6)
def _(r, t, k):
    return 0.9 * steel(r, t, 0.004, 520, 0.2) + 0.7 * wood(r, t, 0.004, 330, 0.09) + 0.6 * thud(t, 0.004, 180, 88, 0.1) + 0.5 * edge(r, t, 0.35, 0.3, 0.2, 1200)


@sound("RepeatWarning", -15.0, 0.75)
def _(r, t, k):
    # Starts at once and pulls upward: what was just done will be done again.
    x = one(sum(tone(t, curve(t, (0, f * 0.75), (0.6, f))) * g for f, g in ((587, 1.0), (880, 0.8), (1760, 0.5))) * curve(t, (0, 0), (0.03, 0.6), (0.6, 1), (0.72, 0)))
    return x + 0.5 * one(sweep(r, t.size, curve(t, (0, 700), (0.62, 2600)), 0.5) * curve(t, (0, 0), (0.6, 1), (0.7, 0)))


# ---- The last fight and the castle's island (2026-12-26) -------------------------------------------------------------------------------


@sound("IsleCrash", -8.8, 8.5)
def _(r, t, k):
    # 2.6 s of stone that gives way, in three heaves, each deeper; then a hill falls into the sea.
    down = 2.6
    heave = sum(swell(t, at, up, 0.5) * loud for at, up, loud in ((0.75, 0.6, 0.55), (1.6, 0.5, 0.75), (2.5, 0.8, 1.0))) * (t < down + 0.15)
    grind = grains(r, t.size, 20 + 150 * heave, 0.005) * band(r, t.size, 60, 2600)
    groan = one(resonate(grind, [(47, 1.7), (71, 1.6), (113, 1.2), (188, 1.0), (330, 0.6), (690, 0.3)], 9, 0.06) * heave)
    under = one(tone(t, curve(t, (0, 58), (down, 39), (9, 36))) * heave)
    snaps = sum(crack(r, t, at, 0.12, 180, 2600) * loud for at, loud in ((0.72, 0.35), (1.18, 0.25), (1.57, 0.5), (2.1, 0.4), (2.42, 0.6)))
    out = 0.42 * groan + 0.30 * under + 0.16 * snaps
    # The blow: weight, broken stone, and a second body right behind it.
    out += 1.3 * thud(t, down, 96, 38, 2.4, 0.06, 0.004) + 0.45 * thud(t, down + 0.24, 74, 41, 1.3, 0.06, 0.006)
    out += 0.95 * crack(r, t, down, 0.75, 70, 3800, 0.002) + 0.5 * crack(r, t, down + 0.2, 0.6, 90, 1900, 0.003)
    out += 0.4 * rubble(r, t, down + 0.05, 2.4, 170, 140, 1500)
    # The water: pushed aside, thrown up, and falling back for a long time.
    deep = one(band(r, t.size, 55, 330) * curve(t, (0, 0), (down, 0), (down + 0.35, 1), (down + 1.6, 0.45), (8.3, 0)))
    up = one(band(r, t.size, 300, 5200) * curve(t, (0, 0), (down + 0.04, 0), (down + 0.55, 1), (down + 1.5, 0.5), (down + 3.2, 0.16), (8.3, 0)))
    rain = one(grains(r, t.size, curve(t, (0, 0), (down + 0.7, 0), (down + 1.5, 900), (down + 3.0, 300), (8.0, 10)), 0.0018) * band(r, t.size, 700, 5000))
    out += 0.7 * deep + 0.62 * up + 0.3 * rain
    return hall(r, out, 3.2, 0.22, 2600)


@sound("IsleLock", -11.5, 4.5)
def _(r, t, k):
    # A small catch first, then the whole weight falls into its bed. Nothing rattles on: one clunk, and the ground hums.
    at = 0.085
    out = 0.3 * crack(r, t, 0.004, 0.03, 220, 2200) + 0.3 * wood(r, t, 0.004, 210, 0.05)
    out += 1.3 * thud(t, at, 128, 46, 1.0, 0.035, 0.002) + 1.1 * crack(r, t, at, 0.10, 160, 2400)
    out += 1.0 * one(ring(t, at, 93, [(1, 0.8, 0.55), (1.58, 0.8, 0.45), (2.37, 0.9, 0.34), (3.9, 0.7, 0.24), (5.6, 0.5, 0.16), (8.3, 0.3, 0.1)], 0, 0.001))
    out += 0.30 * one(ring(t, at + 0.004, hz("D2"), [(1, 1.0, 3.8), (2.0, 0.5, 2.4), (3.01, 0.22, 1.5)], 0, 0.02))
    out += 0.12 * one(band(r, t.size, 70, 420) * swell(t, at + 0.06, 0.05, 1.6))
    return hall(r, out, 2.6, 0.2, 1800)


@sound("KeeperFalseEnd", -21.0, 5.0)
def _(r, t, k):
    # The lantern breathes out: its flame gutters, slower and slower, one last soft breath, and the glass ticks as it grows cold.
    gutter = np.clip(0.5 + 0.5 * np.sin(2 * np.pi * np.cumsum(curve(t, (0, 9), (2.0, 3.2), (5, 1))) / SR), 0, 1) ** 1.5
    flame = one(band(r, t.size, 160, 1100) * (0.35 + 0.65 * gutter) * curve(t, (0, 0.9), (0.5, 1), (2.1, 0.3), (2.5, 0)))
    breath = one(resonate(band(r, t.size, 180, 2600) * curve(t, (0, 0), (2.2, 0), (2.75, 1), (4.2, 0.12), (4.8, 0)), [(430, 1.0), (980, 0.7), (1900, 0.25)], 4, 0.15))
    glow = one(sum(tone(t, hz(n)) * g for n, g in (("C3", 1.0), ("G3", 0.6), ("Eb4", 0.35))) * curve(t, (0, 1), (1.2, 0.55), (2.6, 0)) * (0.7 + 0.3 * gutter))
    ticks = sum(glass(r, t, at, base, 0.12, 0) * g for at, base, g in ((2.95, 1320, 0.10), (3.32, 1175, 0.08), (3.98, 1245, 0.06)))
    return hall(r, 0.6 * flame + 0.75 * breath + 0.5 * glow + ticks + 0.5 * thud(t, 0.004, 92, 48, 0.5), 2.8, 0.34, 2200)


@sound("KeeperHeart", -13.0, 1.9)
def _(r, t, k):
    # Two beats and no more. A second tone an octave higher, so that small speakers have them too.
    out = np.zeros(t.size)
    for at, loud in ((0.006, 0.92), (0.72, 1.0)):
        out += loud * (1.2 * thud(t, at, 104, 47, 0.42, 0.045, 0.006) + 0.5 * thud(t, at, 180, 94, 0.22, 0.04, 0.006) + 0.5 * crack(r, t, at, 0.09, 140, 800, 0.004))
        out += loud * 0.2 * thud(t, at + 0.17, 80, 43, 0.35, 0.045, 0.01)
    return hall(r, np.tanh(1.3 * out), 1.4, 0.16, 900)


@sound("KeeperRise", -10.5, 4.5)
def _(r, t, k):
    # Everything is drawn in, a chord fills from below without a slide in it, and at 2.6 s it is all inside him.
    full = 2.6
    near = np.clip(t / full, 0, 1)
    inside = np.where(t < full, near ** 2.2, np.exp(-5.0 * (t - full)))
    pull = one(sweep(r, t.size, curve(t, (0, 170), (full, 1500), (9, 1500)), 0.8) * np.where(t < full, near ** 2.6, 0))
    chord = np.zeros(t.size)
    for i, name in enumerate(("C2", "G2", "C3", "Eb3", "G3", "C4")):
        come = np.clip((t - 0.32 * i) / 0.9, 0, 1) * inside
        for q in range(1, 7):
            chord += tone(t, hz(name) * q, i + q) * come / q ** 1.5 * np.clip(0.25 + near - 0.12 * q, 0, 1)
    links = chain(r, t, 0.5, 2.0, 16, 620, 0.12) * near
    steps = sum(thud(t, at, 110, 50, 0.3) * loud for at, loud in ((0.9, 0.35), (1.55, 0.5), (2.05, 0.65), (2.38, 0.8)))
    burst = 1.4 * thud(t, full, 118, 41, 1.5, 0.05, 0.003) + 0.8 * crack(r, t, full, 0.3, 120, 3200) + 0.45 * glass(r, t, full, hz("C4"), 1.6, 1.0)
    burst += 0.5 * one(ring(t, full, hz("C2"), [(1, 1, 2.6), (1.5, 0.6, 2.0), (2.0, 0.6, 1.8), (3.0, 0.3, 1.2)], 0, 0.004)) + 0.35 * shards(r, t, full, 0.9, 40, 700, 3200)
    return hall(r, 0.5 * pull + 0.55 * one(chord) + 0.2 * links + 0.5 * steps + burst, 2.6, 0.24, 3000)


@sound("ParryStar", -16.5, 0.49)
def _(r, t, k):
    # Heard from its first moment, climbs a fifth while the splinters run together, and is there at exactly 0.35 s: that is the press.
    # A small glass star, gone 0.12 s later. Its strength lies where the blades leave room, below what tires the ear.
    now = 0.35
    f = curve(t, (0, hz("D5")), (0.04, hz("D5")), (now, hz("A5")), (1, hz("A5")))
    rise = curve(t, (0, 0.10), (0.06, 0.16), (0.2, 0.32), (now - 0.01, 0.72), (now + 0.004, 0.5), (now + 0.05, 0))
    climb = one(tone(t, f) + 0.55 * tone(t, 2 * f) + 0.22 * tone(t, 3 * f)) * rise
    dust = one(sweep(r, t.size, 2.6 * f, 0.3)) * rise
    star = one(ring(t, now - 0.002, hz("A5"), [(1, 1.0, 0.16), (2.0, 0.75, 0.14), (3.01, 0.35, 0.10)], 0, 0.002))
    return 0.62 * climb + 0.16 * dust + 1.0 * star


# ---- Files ---------------------------------------------------------------------------------------------------------------------------


def level(x, target):
    """To its loudness, with the peaks pressed only as far as it takes to stay under -1.5 dB."""
    x = one(x - x.mean())
    top = 10 ** (-1.6 / 20)
    drive = 0.0
    for _ in range(14):
        y = x if drive == 0 else one(np.tanh(drive * x))
        gain = 10 ** ((target - blocks(y[:, None], SR).max()) / 20)
        if gain <= top:
            break
        drive = max(0.6, drive * 1.3)
    return y * min(gain, top), drive


# These have to be heard through two players who strike without a pause: more of them where the ear is keenest and the blades leave room.
TELLS = [n for n in SOUNDS if n.endswith("Tell") or n in ("BudRustle", "RamClick", "StagScrape", "StagCall", "PangolinCurl", "PangolinRattle", "HoundGrowl", "RepeatWarning")]


def make(job):
    name, k, to = job
    maker, target, length, _ = SOUNDS[name]
    file = name if k == 0 else "%s_%d" % (name, k + 1)
    r = np.random.default_rng(zlib.crc32(file.encode()))
    t = seconds(length)
    x = maker(r, t, k)[: t.size]
    fade = min(int(0.35 * t.size), int(0.12 * SR))
    x = x * np.concatenate([np.ones(t.size - fade), 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, fade))])
    x[:32] *= np.linspace(0, 1, 32)
    # Nothing under 30 Hz: it takes room and nobody hears it.
    f = np.fft.rfftfreq(t.size, 1 / SR)
    x = np.fft.irfft(np.fft.rfft(x) * (1 / (1 + (30.0 / np.maximum(f, 0.1)) ** 6)), t.size)
    if name in TELLS:
        g = np.interp(np.log2(np.maximum(f, 1)), np.log2([60, 250, 1100, 1700, 4200, 7000]), [0.5, 0.8, 1.0, 2.0, 2.0, 1.0])
        x = np.fft.irfft(np.fft.rfft(x) * g, t.size)
    x[-64:] *= np.linspace(1, 0, 64)
    x[:32] *= np.linspace(0, 1, 32)
    x, drive = level(x, target)
    folder = to or os.path.join(synth.AUDIO, HOME.get(name, "Fight") if k == 0 else "Fight")
    os.makedirs(folder, exist_ok=True)
    synth_save(os.path.join(folder, file + ".wav"), x)
    got = blocks(x[:, None], SR).max()
    return "%-20s %.2f s %6.1f LUFS%s%s" % (file, length, got, "  pressed %.1f" % drive if drive > 2.2 else "", "  TOO QUIET" if got < target - 0.7 else "")


def synth_save(path, x):
    import wave
    with wave.open(path, "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(SR)
        out.writeframes(np.round(x * 32767).astype("<i2").tobytes())


if __name__ == "__main__":
    words = sys.argv[1:]
    target = None
    if "--to" in words:
        i = words.index("--to")
        target = words[i + 1]
        words = words[:i] + words[i + 2:]
    jobs = [(name, k, target) for name, (_, _, _, takes) in SOUNDS.items() for k in range(takes) if not words or any(w.lower() in name.lower() for w in words)]
    with ProcessPoolExecutor(12) as pool:
        for text in pool.map(make, jobs):
            print(text)
    print("%d files of %d sounds" % (len(jobs), len({j[0] for j in jobs})))
