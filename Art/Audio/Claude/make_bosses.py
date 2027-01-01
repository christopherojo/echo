"""What the bosses sound like in the moves they have learnt since make_fight.py: thorns, stomps that call an avalanche, a gale, their echoes,
the moment they tear themselves loose, and the one sound all of them share when they notice the players. All made from noise and tones, with the
tools of make_fight.py, make_span.py and make_drum.py.

  python make_bosses.py [part of a name ...] [--to FOLDER]   (Blender's python, see synth.py; half a minute)

What begins with Drum belongs to the Drum Captain (Audio/DrumCaptain, DrumSounds.cs finds it by its name); all else goes to Audio/Fight, where
AudioLibraryBuilder.cs collects it.

An echo is heard through glass: shimmer() is its voice, and it has little below 150 Hz, so that one tells it from the real one with closed eyes.
PangolinEchoRoll is a circle of one second; every turn of the ball is silent once, also at the seam, so it may be played once or round and round."""
import os
import sys
from concurrent.futures import ProcessPoolExecutor

import numpy as np

import make_fight
import synth
from make_drum import SKIN, VOWELS, valley
from make_fight import (after, air, bells, chain, crack, edge, gallop, glass, grit, one, plates, push, room, rubble, sound, stamp, steel, swell,
                        throat, thud, wood)
from make_span import cable, creak, ratchet, running
from synth import SR, band, curve, grains, hz, resonate, ring, seconds, strike, sweep, tone

OTHERS = set(make_fight.SOUNDS)


# ---- What they have in common ---------------------------------------------------------------------------------------------------

def shimmer(r, t, pull, base=740.0, air_=0.5):
    """An echo's voice: thin glasses that are stroked, each a little beside the other, and a breath through them. pull: how loud (0 to 1)."""
    x = np.zeros(t.size)
    for q, s in ((1, 1.0), (1.498, 0.7), (2.0, 0.6), (2.76, 0.35), (3.51, 0.16)):
        for side in (-1, 1):
            f = base * q * (1 + side * 0.0035)
            x += s * np.sin(2 * np.pi * f * t + r.uniform(0, 6.28)) * (0.75 + 0.25 * np.sin(2 * np.pi * r.uniform(4, 9) * t + r.uniform(0, 6.28)))
    breath = resonate(band(r, t.size, 300, 4200), [(base, 1.0), (base * 1.5, 0.8), (base * 2.76, 0.4)], 11, 0.04)
    return one((one(x) + air_ * one(breath)) * pull)


def hollow(r, x, low=230, high=980):
    """The same thing with nothing inside: the weight is gone, what is left sounds like a jar."""
    thin = x - resonate(x, [(70, 1.0)], 0.9, 0.0)
    return one(resonate(thin, [(low, 1.0), (high, 0.8), (high * 2.1, 0.35)], 5, 0.3))


def drawn(r, t, at, long, low, high):
    """A breath drawn in: it narrows and climbs, and stops."""
    x = np.clip((t - at) / long, 0, 1)
    shape = np.sin(np.pi * np.clip(x ** 1.6, 0, 1)) ** 0.8
    f = low + (high - low) * x
    return one(sweep(r, t.size, f, 0.45) * shape + 0.5 * sweep(r, t.size, 2.3 * f, 0.35) * shape)


def roar(r, t, points, loud, formants, rough=0.6, breath=0.35):
    return throat(r, t, curve(t, *points), rough, formants, breath) * curve(t, *loud)


# ---- Belfry Stag ----------------------------------------------------------------------------------------------------------------

@sound("ThornBurst", -15.0, 0.4, 3)
def _(r, t, k):
    # Out of the ground at once: earth tears, dry wood springs up, what it threw comes down.
    x = 0.8 * thud(t, 0.004, 190, 74, 0.14) + 0.7 * crack(r, t, 0.006, 0.045, 400, 4200) + 0.6 * air(r, t, 0.035, 0.02, 0.12, 500, 2100 + 150 * k, 0.6)
    for i, at in enumerate((0.01, 0.034, 0.066)):
        x += (0.75 - 0.14 * i) * wood(r, t, at, (330 + 80 * i) * r.uniform(0.94, 1.06), 0.06, 1.3)
    return x + 0.35 * rubble(r, t, 0.05, 0.2, 12, 420, 2400)


@sound("ThornCreep", -18.0, 1.0, 2)
def _(r, t, k):
    # Under the earth and coming: roots that strain, soil that breaks, one small thorn after the other.
    come = curve(t, (0, 0), (0.12, 0.6), (0.75, 1), (1.0, 0))
    x = 0.9 * creak(r, t, 0.02, 0.9, 34, 110, (190 + 14 * k, 470, 1080)) + 0.55 * grit(r, t, 900 * come, 350, 2600, 0.003)
    for at in running(0.06, 0.86, 0.12, 0.055):
        x += r.uniform(0.25, 0.5) * wood(r, t, at + r.uniform(0, 0.02), r.uniform(420, 760), 0.045, 1.2)
    return x + 0.5 * one(band(r, t.size, 55, 210) * come)


@sound("StagTearLoose", -13.0, 0.8)
def _(r, t, k):
    # Its rack comes out of whatever held it: it strains, it breaks, its bells swing free, and it blows through its nose.
    x = 0.8 * creak(r, t, 0.0, 0.2, 60, 260, (210, 520, 1150)) + 0.9 * stamp(r, t, 0.19, 200, 62, 0.26, 0.5) + 0.8 * crack(r, t, 0.19, 0.06, 500, 5000)
    x += 0.7 * wood(r, t, 0.195, 290, 0.1, 1.3) + 0.5 * bells(r, t, 0.2, 0.16, 6, 420, 1050, 0.45)
    return room(r, x + 0.75 * roar(r, t, ((0, 120), (0.2, 150), (0.42, 205), (0.8, 120)), ((0, 0), (0.17, 0), (0.25, 1), (0.5, 0.7), (0.74, 0)), [(520, 1.0), (1180, 0.9), (2300, 0.5)], 0.5, 0.6), 0.8, 0.18)


# ---- Clockhorn Ram --------------------------------------------------------------------------------------------------------------

def mountain(r, t, step):
    """It stamps up on its perch, and the slope answers. step 0 to 2: the blow gets deeper, and more and more snow moves after it."""
    weight = step / 2
    x = 1.0 * stamp(r, t, 0.002, 185 - 25 * step, 58 - 9 * step, 0.34 + 0.16 * step, 0.35 + 0.2 * step)
    x += (0.35 + 0.35 * weight) * crack(r, t, 0.003, 0.05 + 0.05 * weight, 260, 3200)
    # The slope: it starts a moment later and doesn't stop at once.
    slides = curve(t, (0, 0), (0.06, 0.25), (0.22 + 0.1 * step, 1), (t[-1] * 0.72, 0.5), (t[-1], 0))
    x += (0.25 + 0.55 * weight) * one(band(r, t.size, 42, 170) * slides * (0.7 + 0.3 * band(r, t.size, 3, 9)))
    x += (0.16 + 0.34 * weight) * one(sweep(r, t.size, curve(t, (0, 500), (t[-1], 1500 + 500 * weight)), 0.9) * slides)
    x += (0.15 + 0.3 * weight) * rubble(r, t, 0.1, 0.5 + 0.2 * step, 10 + 14 * step, 260, 1900)
    if step == 2:
        # A crack runs across the slope: now it goes.
        x += 0.6 * crack(r, t, 0.09, 0.05, 700, 5200) + 0.45 * crack(r, t, 0.17, 0.07, 500, 4200) + 0.5 * thud(t, 0.1, 120, 38, 0.6, 0.06)
    return valley(r, x, 0.14 + 0.05 * step)


@sound("RamPerchStomp1", -15.5, 1.0)
def _(r, t, k):
    return mountain(r, t, 0)


@sound("RamPerchStomp2", -13.5, 1.15)
def _(r, t, k):
    return mountain(r, t, 1)


@sound("RamPerchStomp3", -11.5, 1.35)
def _(r, t, k):
    return mountain(r, t, 2)


@sound("RamGale", -14.0, 2.6)
def _(r, t, k):
    # It draws the wind in: first its horns hum, then everything goes its way (from 0.5 s), higher and fuller until it lets go. A gap before the blast.
    pull = curve(t, (0, 0), (0.12, 0.25), (0.5, 0.4), (1.2, 0.85), (2.42, 1), (2.52, 0), (2.6, 0))
    f = curve(t, (0, 260), (0.5, 330), (1.2, 560), (2.45, 980))
    gusts = 1 + 0.28 * np.sin(2 * np.pi * np.cumsum(curve(t, (0, 2), (2.5, 7))) / SR)
    x = 1.0 * one(sweep(r, t.size, f, 0.75) * pull * gusts) + 0.5 * one(sweep(r, t.size, 2.9 * f, 0.5) * pull ** 1.5 * gusts)
    x += 0.45 * one(band(r, t.size, 50, 190) * pull)
    horn = curve(t, (0, 98), (1.2, 110), (2.45, 147))
    x += 0.42 * one((tone(t, horn) + 0.7 * tone(t, 2.01 * horn) + 0.5 * tone(t, 3.02 * horn) + 0.25 * tone(t, 4.9 * horn)) * pull)
    return x + 0.22 * grit(r, t, 1100 * pull, 1400, 5200, 0.0016)


@sound("RamBlast", -12.0, 1.0)
def _(r, t, k):
    # All of it at once, outwards.
    x = 1.0 * thud(t, 0.003, 165, 42, 0.55, 0.06) + 0.8 * crack(r, t, 0.003, 0.09, 220, 3600) + 1.0 * air(r, t, 0.045, 0.03, 0.7, 500, 1500, 0.95, 0.25)
    x += 0.6 * roar(r, t, ((0, 130), (0.12, 176), (0.9, 92)), ((0, 0), (0.03, 1), (0.4, 0.7), (0.85, 0)), [(430, 1.0), (980, 1.0), (2100, 0.6)])
    return room(r, x + 0.3 * steel(r, t, 0.005, 262, 0.7, 4.0, 0.7), 0.9, 0.18)


@sound("RamToll", -13.0, 1.2, 2)
def _(r, t, k):
    # A horn swung like a bell: the weight goes by, and bronze speaks. The next stroke comes before it is quiet again.
    x = 0.8 * air(r, t, 0.07, 0.045, 0.24, 180, 900, 0.8) + 0.7 * push(t, 0.075, 0.05, 0.26, 135, 62) + 0.3 * crack(r, t, 0.07, 0.02, 700, 4200)
    bell = ring(t, 0.07, 174 + 3 * k, [(0.5, 0.5, 1.0), (1, 1, 0.85), (1.19, 0.6, 0.7), (1.5, 0.45, 0.55), (2.0, 0.75, 0.5), (2.74, 0.4, 0.3), (3.76, 0.25, 0.18), (5.2, 0.12, 0.1)], 1.6, 0.002)
    return x + 1.0 * one(bell) + 0.3 * ratchet(r, t, running(0.16, 0.4, 0.05, 0.09), 1150)


@sound("RamEchoRun", -15.0, 1.0)
def _(r, t, k):
    # Its memory runs: hooves of glass.
    run = curve(t, (0, 0), (0.05, 1), (0.7, 0.9), (1.0, 0))
    x = 1.0 * hollow(r, gallop(r, t, 0.01, 0.105, 9, 120), 260, 1060) * curve(t, (0, 1), (0.75, 0.9), (1.0, 0.1))
    for i in range(9):
        x += r.uniform(0.18, 0.3) * glass(r, t, 0.01 + 0.105 * i + (0.05 if i % 2 else 0), r.choice((880, 1109, 1319)), 0.12)
    return x + 0.55 * shimmer(r, t, run, 659)


# ---- Ferry Warden ---------------------------------------------------------------------------------------------------------------

@sound("FerryEchoStamp", -14.0, 0.8)
def _(r, t, k):
    # The echo's foot on the deck: planks that answer, and glass instead of weight.
    x = 0.9 * hollow(r, stamp(r, t, 0.004, 230, 96, 0.24, 0.2), 190, 720) + 0.7 * wood(r, t, 0.004, 205, 0.15, 0.9) + 0.35 * wood(r, t, 0.03, 340, 0.08)
    x += 0.5 * glass(r, t, 0.006, 587, 0.6) + 0.35 * glass(r, t, 0.014, 880, 0.45)
    return room(r, x + 0.35 * shimmer(r, t, strike(t, 0.01, 0.7, 0.02), 587), 0.6, 0.16)


@sound("FerryEchoRun", -15.0, 1.5)
def _(r, t, k):
    # It runs the length of the boat: two feet, hollow planks, nobody in the boots.
    x = np.zeros(t.size)
    for i, at in enumerate(running(0.01, 1.3, 0.2, 0.165)):
        loud = r.uniform(0.85, 1.0)
        x += loud * (0.8 * wood(r, t, at, (176, 198)[i % 2] * r.uniform(0.98, 1.02), 0.12, 0.9) + 0.45 * thud(t, at, 210, 112, 0.1) + 0.3 * crack(r, t, at, 0.025, 500, 2600))
        x += 0.28 * glass(r, t, at + 0.004, (587, 659)[i % 2], 0.16)
    x = hollow(r, x, 210, 840) * curve(t, (0, 1), (1.1, 0.95), (1.5, 0.3))
    return x + 0.5 * shimmer(r, t, curve(t, (0, 0), (0.1, 1), (1.15, 0.9), (1.5, 0)), 494)


@sound("FerryOarHold", -15.5, 0.4)
def _(r, t, k):
    # The oar is up, and stays up: wet rope tightens round wood, and a breath is held.
    x = 1.0 * creak(r, t, 0.0, 0.3, 190, 60, (240, 610, 1420)) + 0.6 * drawn(r, t, 0.02, 0.28, 520, 1150) + 0.5 * wood(r, t, 0.008, 262, 0.07)
    return x + 0.35 * thud(t, 0.006, 150, 84, 0.09)


# ---- Lantern Heron, Mirror Ray --------------------------------------------------------------------------------------------------

@sound("HeronTear", -13.0, 0.8)
def _(r, t, k):
    # The floor lets its bill go: stone breaks, wings open, and it cries out once.
    x = 0.8 * crack(r, t, 0.006, 0.06, 500, 5000) + 0.8 * thud(t, 0.006, 180, 66, 0.2) + 0.4 * rubble(r, t, 0.03, 0.4, 20, 420, 2600)
    for at, loud in ((0.1, 0.8), (0.27, 0.6)):
        x += loud * (0.7 * air(r, t, at, 0.04, 0.16, 260, 1000, 0.8) + 0.45 * push(t, at, 0.04, 0.16, 125, 70))
    cry = roar(r, t, ((0, 260), (0.14, 350), (0.3, 320), (0.7, 205)), ((0, 0), (0.05, 0), (0.1, 1), (0.4, 0.7), (0.66, 0)), [(760, 1.0), (1560, 1.0), (2500, 0.6)], 0.65, 0.4)
    return room(r, x + 0.85 * cry, 0.9, 0.2)


@sound("HeronBuckle", -14.0, 0.5, 2)
def _(r, t, k):
    # A long leg gives way: a dry knock in the joint, the other one after it, and its weight in shallow water.
    x = 0.9 * wood(r, t, 0.004, 392 + 20 * k, 0.07, 1.2) + 0.7 * wood(r, t, 0.075, 311, 0.08, 1.1) + 0.7 * thud(t, 0.13, 165, 72, 0.16)
    x += 0.75 * crack(r, t, 0.13, 0.12, 350, 3600, 0.006) + 0.5 * air(r, t, 0.17, 0.05, 0.22, 420, 1900, 0.9)
    return x + 0.55 * roar(r, t, ((0, 300), (0.1, 330), (0.35, 190)), ((0, 0), (0.02, 1), (0.16, 0.8), (0.34, 0)), [(760, 1.0), (1500, 0.8)], 0.7, 0.5)


@sound("RayFront", -14.5, 1.0, 2)
def _(r, t, k):
    # One straight edge of water from wall to wall, and it comes: no splash, a rush that stays until it is past.
    go = curve(t, (0, 0), (0.05, 0.8), (0.16, 1), (0.66, 0.8), (1.0, 0))
    lap = 1 + 0.22 * np.sin(2 * np.pi * np.cumsum(curve(t, (0, 9), (1, 6.5))) / SR)
    x = 1.0 * one(sweep(r, t.size, curve(t, (0, 420), (0.16, 1250 + 90 * k), (1.0, 620)), 0.8) * go * lap)
    x += 0.6 * one(band(r, t.size, 70, 300) * go) + 0.45 * push(t, 0.1, 0.07, 0.6, 118, 58)
    drops = grains(r, t.size, 160 * go, 0.0025) * band(r, t.size, 600, 4200)
    return x + 0.4 * one(resonate(drops, [(980 + 60 * k, 1), (1650, 0.7), (2450, 0.35)], 9, 0.12))


# ---- Guard-lord, the Double, everybody ------------------------------------------------------------------------------------------

@sound("LordStagger", -13.0, 0.8)
def _(r, t, k):
    # The guard is broken: the shaft knocks on stone, plates shift against each other, one step back, the breath goes out.
    x = 0.8 * steel(r, t, 0.004, 430, 0.34, 3.0, 0.8) + 0.8 * thud(t, 0.004, 185, 70, 0.2) + 0.5 * crack(r, t, 0.004, 0.03, 700, 4800)
    x += 0.65 * plates(r, t, 0.06, 0.3, 9, 560, 0.1) + 0.55 * wood(r, t, 0.15, 248, 0.1) + 0.75 * stamp(r, t, 0.27, 165, 64, 0.2, 0.4)
    out = swell(t, 0.17, 0.05, 0.42) * after(t, 0.08)
    return room(r, x + 0.55 * one(resonate(band(r, t.size, 200, 3600) * out, [(560, 1.0), (1180, 0.7), (2400, 0.3)], 3, 0.1)), 0.7, 0.16)


@sound("BossSeesYou", -14.5, 1.2)
def _(r, t, k):
    # The same for all of them, whatever they are: the air is drawn in, and two deep tones fall on you, the second lower. No voice.
    x = 0.45 * drawn(r, t, 0.0, 0.26, 300, 820)
    for at, base, loud in ((0.27, 147, 0.75), (0.5, 98, 1.0)):
        x += loud * one(ring(t, at, base, [(0.5, 0.45, 0.8), (1, 1, 0.75), (1.5, 0.5, 0.6), (2.0, 0.6, 0.5), (3.01, 0.4, 0.34), (4.2, 0.28, 0.2), (6.1, 0.14, 0.12)], 1.1, 0.004))
        x += loud * (0.6 * thud(t, at, 140, 48, 0.3, 0.04) + 0.3 * crack(r, t, at, 0.03, 400, 3000))
    return room(r, x, 1.0, 0.2, 2200)


@sound("DoubleEchoClash", -15.0, 0.4, 3)
def _(r, t, k):
    # Two memories of blades meet: glass on glass, and it holds.
    x = 0.8 * crack(r, t, 0.001, 0.014, 1200, 6500) + 0.7 * steel(r, t, 0.001, 620 + 30 * k, 0.2, 5.0, 0.7)
    for q, loud in ((1, 1.0), (1.335, 0.7), (1.78, 0.45)):
        x += 0.5 * loud * glass(r, t, 0.002, (784 + 36 * k) * q, 0.34, 6.0)
    return x + 0.5 * thud(t, 0.001, 240, 118, 0.09) + 0.3 * shimmer(r, t, strike(t, 0.004, 0.36, 0.006), 784)


@sound("DoubleSwordUp", -14.5, 0.9)
def _(r, t, k):
    # The blade goes up before the face and begins to shine: cloth, steel along leather, a tone that grows and waits.
    grow = curve(t, (0, 0), (0.14, 0.15), (0.66, 1), (0.78, 0.9), (0.88, 0))
    x = 0.55 * air(r, t, 0.12, 0.08, 0.2, 420, 1700, 0.6) + 0.5 * edge(r, t, 0.2, 0.14, 0.3, 880) + 0.45 * grit(r, t, 1500 * swell(t, 0.13, 0.08, 0.1), 900, 4200)
    x += 0.9 * shimmer(r, t, grow, 587, 0.4) + 0.5 * one((tone(t, 146.8) + 0.6 * tone(t, 220.3)) * grow)
    return x + 0.35 * glass(r, t, 0.66, 1175, 0.22)


@sound("DoubleSwap", -15.0, 0.5)
def _(r, t, k):
    # They change places: one goes, one comes, and they pass each other in the middle.
    x = 0.8 * air(r, t, 0.1, 0.05, 0.14, 380, 1900, 0.5) + 0.8 * air(r, t, 0.24, 0.07, 0.18, 1700, 620, 0.5, 0.7) + 0.45 * push(t, 0.17, 0.06, 0.2, 150, 84)
    return x + 0.45 * glass(r, t, 0.09, 988, 0.22) + 0.5 * glass(r, t, 0.24, 740, 0.28) + 0.4 * shimmer(r, t, swell(t, 0.17, 0.08, 0.3), 740)


# ---- Cablewright ----------------------------------------------------------------------------------------------------------------

@sound("WrightPinHalf", -16.5, 0.4)
def _(r, t, k):
    # One of two is down, and the plate still gives: a dull knock, and it knocks back.
    x = 0.9 * thud(t, 0.002, 205, 98, 0.13) + 0.5 * crack(r, t, 0.002, 0.014, 700, 4200) + 0.6 * steel(r, t, 0.002, 330, 0.13, 6.0, 0.6)
    for at, loud in ((0.085, 0.55), (0.15, 0.38), (0.2, 0.25)):
        x += loud * (0.8 * steel(r, t, at, 395, 0.08, 6.0, 0.6) + 0.5 * wood(r, t, at, 240, 0.05))
    return x


@sound("WrightEndSlips", -14.5, 0.6)
def _(r, t, k):
    # An end of the cable loses its hold: strands jump, it whips through, and lies slack.
    slack = curve(t, (0, 0), (0.008, 1.1), (0.08, 1), (0.34, 0.15), (0.6, 0))
    x = 0.8 * cable(r, t, slack, 262, 0.8) + 0.7 * air(r, t, 0.09, 0.05, 0.2, 420, 1900, 0.6) + 0.6 * crack(r, t, 0.012, 0.025, 800, 5200)
    for at in (0.0, 0.03, 0.05, 0.065):
        x += 0.35 * wood(r, t, at + 0.004, 560 * r.uniform(0.9, 1.15), 0.035, 1.3)
    return x + 0.75 * thud(t, 0.33, 150, 68, 0.13) + 0.4 * crack(r, t, 0.33, 0.04, 400, 2800) + 0.3 * chain(r, t, 0.34, 0.16, 4, 720, 0.05)


@sound("WrightEndGrips", -14.5, 0.3)
def _(r, t, k):
    # The hook bites, and the line is a string again.
    x = 0.9 * crack(r, t, 0.001, 0.012, 1100, 6000) + 0.7 * steel(r, t, 0.001, 540, 0.1, 4.0, 0.8) + 0.7 * thud(t, 0.002, 220, 104, 0.1)
    return x + 0.9 * one(ring(t, 0.014, 155, [(1, 1, 0.26), (2.02, 0.9, 0.2), (3.05, 0.7, 0.14), (4.1, 0.5, 0.1), (6.2, 0.3, 0.06)], 3.0, 0.002))


@sound("WrightHoist", -14.0, 1.5)
def _(r, t, k):
    # Up into the cables: a hook flies, the drum takes the line in, and the load climbs with its tone. It stops where the pull does.
    up = curve(t, (0, 0), (0.2, 0), (0.34, 0.5), (1.2, 1), (1.38, 0.9), (1.5, 0))
    x = 0.7 * air(r, t, 0.06, 0.035, 0.16, 450, 1800, 0.5) + 0.6 * crack(r, t, 0.22, 0.02, 900, 5200) + 0.6 * steel(r, t, 0.22, 500, 0.14, 4.0)
    x += 0.9 * ratchet(r, t, running(0.28, 1.36, 0.1, 0.045), 720) + 0.55 * cable(r, t, up * (0.7 + 0.5 * np.clip(t / 1.4, 0, 1)), 236, 0.6)
    return x + 0.5 * creak(r, t, 0.3, 1.0, 40, 130, (150, 390, 880)) + 0.4 * one(band(r, t.size, 60, 240) * up)


@sound("WrightSwing", -13.4, 1.0)
def _(r, t, k):
    # The whole body on a long line, down, through, and up again: loudest at the lowest point.
    near = swell(t, 0.36, 0.26, 0.56)
    x = 1.0 * air(r, t, 0.36, 0.2, 0.46, 190, 980, 0.8) + 0.9 * push(t, 0.37, 0.17, 0.46, 122, 54) + 0.45 * cable(r, t, near, 185, 0.6)
    return x + 0.35 * creak(r, t, 0.02, 0.7, 50, 120, (160, 420, 940)) + 0.18 * chain(r, t, 0.3, 0.3, 5, 760, 0.06)


@sound("WrightComesDown", -14.0, 0.8)
def _(r, t, k):
    # Cut loose up there: a strand snaps, the drum runs free and everything falls. The ground is another sound (half a second later).
    fall = curve(t, (0, 0), (0.05, 0.5), (0.4, 1), (0.52, 0.5), (0.8, 0))
    x = 0.9 * crack(r, t, 0.002, 0.03, 900, 6000) + 0.7 * one(ring(t, 0.002, 185, [(1, 1, 0.3), (2.02, 0.8, 0.2), (3.1, 0.5, 0.12)], 5.0))
    x += 0.7 * ratchet(r, t, running(0.05, 0.6, 0.05, 0.022), 640) * curve(t, (0, 1), (0.5, 0.8), (0.75, 0))
    return x + 0.8 * one(sweep(r, t.size, curve(t, (0, 1100), (0.5, 330), (0.8, 260)), 0.7) * fall) + 0.4 * chain(r, t, 0.1, 0.5, 9, 680, 0.07)


@sound("WrightEchoCatch", -14.0, 0.4)
def _(r, t, k):
    # A violet hand closes round the pin: iron stops at once, and the line sings like glass.
    x = 0.7 * crack(r, t, 0.001, 0.016, 1000, 5600) + 0.7 * steel(r, t, 0.001, 640, 0.1, 5.0, 0.8) + 0.6 * thud(t, 0.002, 210, 100, 0.1)
    x += 0.6 * glass(r, t, 0.006, 698, 0.32) + 0.4 * glass(r, t, 0.02, 1047, 0.26)
    return x + 0.4 * shimmer(r, t, strike(t, 0.01, 0.38, 0.01), 698)


# ---- Kiln Pangolin --------------------------------------------------------------------------------------------------------------

@sound("PangolinEchoOut", -14.0, 1.2)
def _(r, t, k):
    # A violet body pulls itself out of the real one: a skin of glass that tears slowly, and comes off.
    tear = curve(t, (0, 0), (0.08, 0.35), (0.72, 1), (0.8, 0))
    slips = grains(r, t.size, curve(t, (0, 30), (0.72, 210), (0.76, 0)), 0.0012) * band(r, t.size, 500, 4600)
    x = 0.9 * one(resonate(slips, [(690, 1.0), (1180, 0.9), (1970, 0.6), (2900, 0.25)], 14, 0.06) * tear)
    x += 0.7 * shimmer(r, t, curve(t, (0, 0), (0.2, 0.3), (0.74, 1), (1.2, 0)), 587) + 0.45 * one(sweep(r, t.size, curve(t, (0, 240), (0.75, 760), (1.2, 500)), 0.6) * tear)
    x += 0.6 * crack(r, t, 0.75, 0.05, 700, 5000) + 0.6 * thud(t, 0.75, 190, 88, 0.2) + 0.5 * glass(r, t, 0.752, 880, 0.4)
    return room(r, x + 0.3 * plates(r, t, 0.1, 0.6, 10, 640, 0.08), 0.8, 0.16)


@sound("PangolinEchoGathers", -14.5, 0.7)
def _(r, t, k):
    # It rolls itself up out of light: a hum that climbs and closes. Then it stops, and the echo comes.
    grow = curve(t, (0, 0), (0.06, 0.3), (0.56, 1), (0.63, 0), (0.7, 0))
    pitch = curve(t, (0, 165), (0.6, 330))
    hum = tone(t, pitch) + 0.6 * tone(t, 2.01 * pitch) + 0.5 * tone(t, 3.0 * pitch) + 0.35 * tone(t, 4.98 * pitch) + 0.2 * tone(t, 7.1 * pitch)
    whirl = 1 + 0.35 * np.sin(2 * np.pi * np.cumsum(curve(t, (0, 7), (0.6, 22))) / SR)
    return 1.0 * one(hum * grow * whirl) + 0.5 * shimmer(r, t, grow, 740) + 0.45 * one(sweep(r, t.size, 4 * pitch, 0.5) * grow * whirl)


@sound("PangolinPieces", -13.5, 0.5)
def _(r, t, k):
    # A handful of glass against its shell, all of it almost at once.
    x = 0.8 * thud(t, 0.012, 190, 76, 0.16) + 0.6 * plates(r, t, 0.006, 0.08, 8, 600, 0.11)
    for at in np.sort(0.004 + 0.1 * r.random(9) ** 1.3):
        x += r.uniform(0.3, 0.7) * (0.6 * crack(r, t, at, 0.012, 1100, 6000) + 0.7 * glass(r, t, at, r.choice((784, 988, 1175, 1568)) * r.uniform(0.98, 1.02), r.uniform(0.1, 0.26)))
    return x + 0.35 * rubble(r, t, 0.08, 0.3, 12, 900, 3200)


@sound("PangolinPaw", -15.5, 0.4)
def _(r, t, k):
    # One paw up, and it holds: the breath goes in, claws and scales lift. This blow comes late.
    x = 1.0 * drawn(r, t, 0.0, 0.34, 420, 1250) + 0.4 * plates(r, t, 0.02, 0.26, 7, 760, 0.05)
    return x + 0.5 * throat(r, t, curve(t, (0, 70), (0.32, 104)), 0.7, [(400, 1.0), (960, 0.7)], 0.5) * curve(t, (0, 0), (0.05, 0.7), (0.28, 1), (0.35, 0))


@sound("PangolinLoose", -12.5, 0.8)
def _(r, t, k):
    # It has had enough: scales snap shut from front to back, and it roars.
    x = 0.8 * stamp(r, t, 0.003, 180, 56, 0.26, 0.5) + 0.7 * plates(r, t, 0.01, 0.16, 12, 560, 0.1)
    voice = roar(r, t, ((0, 84), (0.16, 138), (0.4, 122), (0.8, 70)), ((0, 0), (0.05, 0.8), (0.16, 1), (0.48, 0.75), (0.74, 0)), [(400, 1.0), (900, 1.0), (1900, 0.7), (2800, 0.3)], 0.7, 0.4)
    return room(r, x + 1.0 * voice + 0.35 * one(tone(t, curve(t, (0, 42), (0.16, 69), (0.8, 36))) * curve(t, (0, 0), (0.08, 1), (0.75, 0))), 0.9, 0.18)


def echo_roll(r, level):
    """One second that closes on itself: a hollow ball on ten turns. Once in every turn it is quite silent, and so it is at the seam."""
    t = seconds(1.0)
    turn = np.sin(np.pi * 10 * t) ** 2
    x = 1.0 * one(band(r, t.size, 130, 620) * turn ** 1.5) + 0.7 * one(resonate_round(band(r, t.size, 300, 3600), [(420, 1.0), (930, 0.8), (1740, 0.4)], 7) * turn ** 2.5)
    # Whole numbers of swings in the second, or the seam would be heard.
    for f, s in ((587, 1.0), (591, 0.8), (880, 0.6), (884, 0.5), (1620, 0.25)):
        x += 0.16 * s * np.sin(2 * np.pi * f * t + r.uniform(0, 6.28)) * turn
    return make_fight.level(x, level)[0]


def resonate_round(x, freqs, sharpness):
    """synth.resonate for something that goes round: what still sounds at the end goes on at the start."""
    f = np.maximum(np.fft.rfftfreq(x.size, 1 / SR), 1.0)
    gain = sum(strength / (1 + 1j * sharpness * (f / f0 - f0 / f)) for f0, strength in freqs)
    return np.fft.irfft(np.fft.rfft(x) * gain, x.size)


ROUND = {"PangolinEchoRoll": (echo_roll, -14.5)}


# ---- Lantern Keeper -------------------------------------------------------------------------------------------------------------
# Two of them last as long as his wind-up and the flight after it (KeeperMoves.cs), and are loudest when the thing leaves his hand.

@sound("KeeperCast", -14.0, 1.15)
def _(r, t, k):
    # The great lantern goes round on its chain, twice, faster; at 0.9 s it leaves, and is there at 1.15 s. The crash is KeeperCastLands.
    x = np.zeros(t.size)
    for i, at in enumerate((0.3, 0.64)):
        x += (0.5 + 0.2 * i) * air(r, t, at, 0.11, 0.17, 240, 900 + 260 * i, 0.6) + (0.35 + 0.15 * i) * push(t, at, 0.1, 0.17, 118, 70)
        x += 0.3 * chain(r, t, at - 0.08, 0.16, 5, 760, 0.06)
    x += 1.0 * air(r, t, 0.95, 0.06, 0.22, 320, 1700, 0.65, 0.7) + 0.7 * push(t, 0.95, 0.06, 0.22, 150, 72) + 0.45 * chain(r, t, 0.88, 0.2, 9, 900, 0.05)
    lamp = curve(t, (0, 0), (0.25, 0.25), (0.9, 1), (1.12, 0.8), (1.15, 0))
    turns = 1 + 0.4 * np.sin(2 * np.pi * np.cumsum(curve(t, (0, 2), (0.9, 4.5))) / SR)
    for f in (262, 311, 415):
        x += 0.16 * one((tone(t, curve(t, (0, f), (0.9, f * 1.06), (1.15, f * 0.94))) + 0.5 * tone(t, 2.01 * curve(t, (0, f), (0.9, f * 1.06), (1.15, f * 0.94)))) * lamp * turns)
    return x


@sound("KeeperCastLands", -12.5, 0.75)
def _(r, t, k):
    # Iron, glass and light against stone, and the chain falls after it.
    x = 1.0 * stamp(r, t, 0.003, 190, 60, 0.28, 0.6) + 0.75 * steel(r, t, 0.004, 392, 0.45, 3.5, 0.8) + 0.45 * crack(r, t, 0.004, 0.05, 700, 5200)
    for at, f in ((0.008, 523), (0.03, 622), (0.055, 831)):
        x += 0.35 * glass(r, t, at, f, 0.4)
    return room(r, x + 0.45 * chain(r, t, 0.1, 0.35, 10, 620, 0.08), 0.8, 0.16)


@sound("KeeperChainDrag", -14.5, 1.3)
def _(r, t, k):
    # As long as he hauls (1.25 s): heavy links over stone, each falls over the edge of the next slab, quicker in the middle.
    pull = curve(t, (0, 0), (0.07, 0.7), (0.55, 1), (1.05, 0.8), (1.25, 0), (1.3, 0))
    x = 0.8 * one(resonate(band(r, t.size, 220, 3800) * pull * (0.6 + 0.4 * band(r, t.size, 10, 38)), [(410, 1.0), (930, 0.9), (1740, 0.5)], 4, 0.2))
    links = np.zeros(t.size)
    at = 0.02
    while at < 1.2:
        loud = float(np.interp(at, t, pull)) * r.uniform(0.5, 1.0)
        links += loud * (0.8 * ring(t, at, r.uniform(430, 700), [(1, 0.9, 0.09), (2.76, 0.8, 0.06), (4.1, 0.45, 0.04)], 0, 0.0008) + 0.6 * thud(t, at, 170, 92, 0.07))
        at += r.uniform(0.7, 1.3) * (0.085 - 0.035 * np.sin(np.pi * at / 1.25))
    return x + 1.0 * one(links) + 0.45 * one(band(r, t.size, 60, 260) * pull) + 0.3 * grit(r, t, 900 * pull, 700, 3800, 0.002)


@sound("KeeperHook", -14.5, 1.05)
def _(r, t, k):
    # One hook alone: two small quick turns, at 0.77 s it flies, and its chain runs out after it until it is there.
    x = np.zeros(t.size)
    for i, at in enumerate((0.16, 0.38, 0.57)):
        x += (0.4 + 0.15 * i) * air(r, t, at, 0.06, 0.1, 520, 1300 + 190 * i, 0.45) + 0.28 * chain(r, t, at - 0.04, 0.08, 3, 1020, 0.05)
    x += 1.0 * air(r, t, 0.83, 0.05, 0.2, 480, 1900, 0.6, 0.75) + 0.4 * edge(r, t, 0.83, 0.05, 0.2, 880) + 0.6 * push(t, 0.83, 0.05, 0.2, 165, 88)
    out = curve(t, (0.76, 0), (0.8, 1), (1.0, 0.8), (1.05, 0))
    return x + 0.6 * one(resonate(grains(r, t.size, 130 * out, 0.0012) * band(r, t.size, 400, 4200), [(820, 1.0), (1560, 0.8), (2500, 0.4)], 12, 0.08))


@sound("KeeperEchoOut", -14.5, 0.8)
def _(r, t, k):
    # He steps out of himself: his lamp's chord comes up out of nothing, cloth, and a foot that weighs little.
    come = curve(t, (0, 0), (0.1, 0.2), (0.42, 1), (0.8, 0))
    x = 0.6 * shimmer(r, t, come, 523) + 0.5 * shimmer(r, t, come ** 1.5, 622, 0.3) + 0.6 * air(r, t, 0.36, 0.2, 0.26, 260, 980, 0.7)
    x += 0.7 * hollow(r, stamp(r, t, 0.43, 220, 92, 0.2, 0.2), 200, 760) + 0.4 * glass(r, t, 0.432, 831, 0.32)
    return room(r, x + 0.3 * one((tone(t, 131) + 0.6 * tone(t, 262.5)) * come), 0.7, 0.16)


@sound("KeeperLampDims", -15.0, 0.6)
def _(r, t, k):
    # The glass is struck, the flame gulps and shrinks to a glimmer; its tone sinks.
    sink = curve(t, (0, 622), (0.1, 610), (0.5, 440), (0.6, 430))
    left = curve(t, (0, 0), (0.01, 1), (0.16, 0.7), (0.5, 0.12), (0.6, 0))
    x = 0.55 * crack(r, t, 0.002, 0.02, 900, 5200) + 0.6 * glass(r, t, 0.003, 831, 0.24) + 0.7 * one((tone(t, sink) + 0.5 * tone(t, sink * 1.335) + 0.3 * tone(t, 2.0 * sink)) * left)
    return x + 0.6 * one(sweep(r, t.size, curve(t, (0, 1300), (0.35, 320), (0.6, 260)), 0.7) * curve(t, (0, 0), (0.03, 1), (0.12, 0.5), (0.18, 0.8), (0.42, 0))) + 0.45 * thud(t, 0.004, 185, 92, 0.14)


@sound("KeeperLampWakes", -15.0, 0.6)
def _(r, t, k):
    # It catches again: a puff, the flame stands up, and the same tone climbs back to where it was.
    climb = curve(t, (0, 430), (0.26, 622), (0.6, 622))
    stand = curve(t, (0, 0), (0.08, 0.25), (0.28, 1), (0.6, 0))
    x = 0.8 * one((tone(t, climb) + 0.5 * tone(t, climb * 1.335) + 0.3 * tone(t, 2.0 * climb)) * stand) + 0.6 * glass(r, t, 0.27, 831, 0.3) + 0.35 * glass(r, t, 0.3, 1245, 0.2)
    return x + 0.7 * one(sweep(r, t.size, curve(t, (0, 280), (0.24, 1300), (0.6, 700)), 0.7) * swell(t, 0.22, 0.14, 0.28)) + 0.5 * push(t, 0.2, 0.1, 0.24, 130, 78)


# ---- Drum Captain ---------------------------------------------------------------------------------------------------------------

def call(r, t, pitch, loud, way, rough=0.25, breath=0.25, jitter=0.02):
    """One throat, without a word, out of a cold collar. way: (time, vowel) points; the mouth goes from one to the next. Pitch and mouth lie between
    a man's and a woman's, so nobody can say which it is."""
    wander = band(r, t.size, 2.0, 20.0) * jitter
    phase = np.cumsum(pitch * (1 + wander)) / SR
    buzz = 2 * (phase % 1) - 1
    buzz = np.convolve(buzz, np.ones(7) / 7, "same") * (1 - rough * np.clip(0.55 + 0.5 * band(r, t.size, 22, 60), 0, 1))
    source = (buzz + breath * band(r, t.size, 400, 4200)) * loud
    out = np.zeros(t.size)
    times = [at for at, _ in way]
    for i, (_, vowel) in enumerate(way):
        share = np.interp(t, times, [1.0 if j == i else 0.0 for j in range(len(way))])
        out += share * resonate(source, [(1.06 * f, s) for f, s in VOWELS[vowel]], 5.0, 0.04)
    return one(out)


@sound("DrumGust", -14.5, 1.5, 2)
def _(r, t, k):
    # One breath of the gale across the whole ring, on the beat: it is there at once, leans on everybody and lets go, and it carries snow.
    go = curve(t, (0, 0), (0.07, 0.9), (0.2, 1), (0.75, 0.55), (1.5, 0))
    x = 1.0 * one(sweep(r, t.size, curve(t, (0, 340), (0.2, 950 + 70 * k), (1.5, 300)), 0.8) * go) + 0.55 * one(band(r, t.size, 48, 190) * go)
    x += 0.3 * one(resonate(band(r, t.size, 200, 2600) * go, [(430 + 25 * k, 1.0), (866, 0.5)], 16, 0.0))
    return valley(r, x + 0.2 * grit(r, t, 1500 * go, 1600, 5200, 0.0014), 0.12)


@sound("DrumBeaters", -17.5, 0.2, 3)
def _(r, t, k):
    # The two beaters knocked together over the head: hard wood, twice as one.
    return 1.0 * wood(r, t, 0.001, 620 + 26 * k, 0.09, 1.1) + 0.8 * wood(r, t, 0.011, 786 + 30 * k, 0.07) + 0.45 * crack(r, t, 0.001, 0.012, 900, 5200) + 0.4 * thud(t, 0.001, 300, 165, 0.05)


@sound("DrumSnowThrow", -18.0, 0.3, 3)
def _(r, t, k):
    # Mittens, an arm, and it is on its way.
    x = 0.9 * air(r, t, 0.07, 0.035, 0.15, 420, 1500 + 120 * k, 0.6) + 0.35 * push(t, 0.075, 0.04, 0.15, 170, 95)
    return x + 0.4 * grit(r, t, 2000 * strike(t, 0.004, 0.07, 0.006), 600, 3200, 0.002)


@sound("DrumSnowBurst", -16.5, 0.3, 3)
def _(r, t, k):
    # Snow against something: a soft blow, and it goes to powder.
    x = 1.0 * thud(t, 0.002, 240, 98 + 5 * k, 0.1) + 0.8 * one(band(r, t.size, 350, 2600) * strike(t, 0.002, 0.07, 0.0015))
    return x + 0.5 * one(band(r, t.size, 900, 4800) * grains(r, t.size, 1500 * strike(t, 0.01, 0.28, 0.01), 0.002))


@sound("DrumSnowBack", -15.0, 0.3, 2)
def _(r, t, k):
    # Met with the flat of the blade: it rings, and the ball goes back where it came from.
    x = 0.8 * steel(r, t, 0.001, 660 + 40 * k, 0.2, 4.0, 0.7) + 0.8 * thud(t, 0.001, 260, 110, 0.09) + 0.55 * one(band(r, t.size, 500, 3400) * strike(t, 0.001, 0.05, 0.001))
    return x + 0.7 * air(r, t, 0.09, 0.04, 0.16, 500, 1900, 0.5)


@sound("DrumTaunt", -14.5, 1.0, 2)
def _(r, t, k):
    # "Come on, then": two calls, the second opens upwards and stays there.
    if k == 0:
        pitch = curve(t, (0, 172), (0.16, 186), (0.24, 168), (0.34, 170), (0.6, 212), (0.86, 200))
        loud = curve(t, (0, 0), (0.03, 0.9), (0.16, 0.8), (0.25, 0), (0.33, 0), (0.38, 1), (0.66, 0.9), (0.9, 0))
        way = ((0, "oh"), (0.24, "oh"), (0.4, "eh"), (0.7, "ah"))
    else:
        # A laugh from the belly, three times, each lower than the last.
        pitch = curve(t, (0, 206), (0.2, 190), (0.24, 196), (0.45, 178), (0.5, 184), (0.9, 156))
        loud = np.clip(sum(curve(t, (at - 0.001, 0), (at + 0.03, s), (at + long * 0.6, 0.7 * s), (at + long, 0)) for at, long, s in ((0.01, 0.18, 1.0), (0.24, 0.19, 0.95), (0.48, 0.42, 0.9))), 0, 1)
        way = ((0, "ah"), (0.45, "ah"), (0.8, "oh"))
    return valley(r, call(r, t, pitch, loud, way, 0.3, 0.3), 0.2)


@sound("DrumRage", -12.8, 1.0)
def _(r, t, k):
    # The third wind: out of the chest, hoarse, and the skins shiver with it.
    pitch = curve(t, (0, 158), (0.14, 204), (0.5, 196), (0.95, 148)) * (1 + 0.02 * np.sin(2 * np.pi * 7 * t))
    loud = curve(t, (0, 0), (0.06, 0.8), (0.16, 1), (0.6, 0.85), (0.92, 0))
    x = call(r, t, pitch, loud, ((0, "oh"), (0.16, "ah"), (0.6, "ah"), (0.95, "oh")), 0.75, 0.5, 0.035)
    under = one(sum(s * tone(t, 61.0 * q) for q, s, _ in SKIN[:3]) * loud * np.clip(0.6 + 0.5 * band(r, t.size, 12, 40), 0, 1.3))
    return valley(r, x + 0.35 * under, 0.2)


@sound("DrumRolls", -15.0, 2.3)
def _(r, t, k):
    # The great drum goes off on its side: the barrel thunders, its iron rims find every stone under the snow, and both skins hum along.
    go = curve(t, (0, 0), (0.12, 0.9), (0.5, 1), (1.7, 0.75), (2.3, 0))
    turn = 0.5 + 0.5 * np.sin(2 * np.pi * np.cumsum(curve(t, (0, 2.5), (0.6, 5.2), (2.3, 3.0))) / SR)
    x = 1.0 * one(band(r, t.size, 48, 260) * go * (0.35 + 0.65 * turn ** 2)) + 0.55 * one((tone(t, 57.0) + 0.5 * tone(t, 81.5)) * go * (0.5 + 0.5 * turn))
    x += 0.75 * one(resonate(band(r, t.size, 150, 2400) * go * turn ** 2, [(196, 1.0), (331, 0.9), (720, 0.5)], 7, 0.08))
    for at in np.arange(0.12, 2.0, 0.17):
        at += r.uniform(-0.04, 0.04)
        x += float(np.interp(at, t, go)) * r.uniform(0.25, 0.5) * (wood(r, t, at, r.uniform(150, 260), 0.09, 0.8) + 0.3 * steel(r, t, at, r.uniform(380, 520), 0.12, 4.0, 0.6))
    return valley(r, x + 0.4 * grit(r, t, 1500 * go * (0.4 + 0.6 * turn), 600, 3600, 0.003), 0.14)


@sound("DrumLeapLand", -13.5, 0.6)
def _(r, t, k):
    # Down out of the sky without the drum, which comes rolling after: both boots, the frozen ground, iron, snow thrown aside.
    x = 1.0 * stamp(r, t, 0.003, 175, 50, 0.3, 0.4) + 0.5 * thud(t, 0.022, 160, 62, 0.16) + 0.45 * steel(r, t, 0.006, 380, 0.22, 4.0, 0.7) + 0.25 * chain(r, t, 0.03, 0.16, 5, 640, 0.06)
    return x + 0.65 * one(band(r, t.size, 450, 3600) * grains(r, t.size, 2200, 0.003) * strike(t, 0.01, 0.42, 0.02))


make_fight.TELLS += ["RamGale", "FerryOarHold", "DoubleSwordUp", "PangolinPaw", "PangolinEchoGathers", "KeeperCast"]
MINE = [name for name in make_fight.SOUNDS if name not in OTHERS]


def make(job):
    name, k, to = job
    to = to or os.path.join(synth.AUDIO, "DrumCaptain" if name.startswith("Drum") else "Fight")
    if name not in ROUND:
        return make_fight.make((name, k, to))
    maker, level = ROUND[name]
    x = maker(np.random.default_rng(make_fight.zlib.crc32(name.encode())), level)
    make_fight.synth_save(os.path.join(to, name + ".wav"), x)
    return "%-20s %.2f s %6.1f LUFS  goes round" % (name, x.size / SR, make_fight.blocks(x[:, None], SR).max())


if __name__ == "__main__":
    words = sys.argv[1:]
    target = None
    if "--to" in words:
        i = words.index("--to")
        target = words[i + 1]
        words = words[:i] + words[i + 2:]
        os.makedirs(target, exist_ok=True)
    jobs = [(name, k, target) for name in MINE for k in range(make_fight.SOUNDS[name][3])] + [(name, 0, target) for name in ROUND]
    jobs = [job for job in jobs if not words or any(w.lower() in job[0].lower() for w in words)]
    with ProcessPoolExecutor(6) as pool:
        for text in pool.map(make, jobs):
            print(text, flush=True)
    print("%d files of %d sounds" % (len(jobs), len({job[0] for job in jobs})))
