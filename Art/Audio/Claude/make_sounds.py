"""Echo's single sounds by Claude (2026-12-25): fights, stone and bells, the last thing found, dying, waking.

Run: see synth.py. Give names to make only those. Measure them afterwards with measure.py."""
import sys

import numpy as np

from instruments import play
from synth import SR, band, curve, grains, hall, hz, press, resonate, ring, save, seconds, shards, strike, sweep, tone

STEEL = [(1, 1.0, 0.7), (2.76, 0.7, 0.5), (5.4, 0.45, 0.3), (8.93, 0.25, 0.16)]
BELL = [(0.5, 0.8, 1.0), (1, 1.0, 0.8), (1.19, 0.6, 0.7), (1.5, 0.35, 0.5), (2.0, 0.6, 0.45), (2.52, 0.25, 0.3), (3.01, 0.2, 0.25), (4.1, 0.12, 0.15)]


def longer(partials, factor):
    return [(ratio, strength, decay * factor) for ratio, strength, decay in partials]


def bow_draw(rng):
    """Several long bows creak as they are bent; the strings tighten."""
    t = seconds(0.9)
    out = np.zeros(t.size)
    for i in range(4):
        rate = curve(t, (0, 14), (0.75, 60), (0.9, 6)) * rng.uniform(0.8, 1.25)
        push = grains(rng, t.size, rate, 0.0016) * band(rng, t.size, 200, 6000)
        out += resonate(push, [(f * rng.uniform(0.9, 1.1), s) for f, s in ((340, 1), (760, 0.8), (1450, 0.6), (2600, 0.3))], 9)
    out *= curve(t, (0, 0.2), (0.1, 0.7), (0.7, 1), (0.9, 0.3))
    string = tone(t, curve(t, (0, 150), (0.8, 240))) + 0.5 * tone(t, curve(t, (0, 303), (0.8, 484)))
    return press(out / np.std(out) * 0.25 + 0.07 * string * curve(t, (0, 0), (0.7, 1), (0.9, 0)) * (1 + 0.5 * band(rng, t.size, 5, 30)), 1.6), 0.05


def bow_loose(rng):
    """The strings of a whole row, a knock of wood, and the arrows leaving."""
    t = seconds(1.0)
    out = np.zeros(t.size)
    for i in range(6):
        at = 0.004 + 0.055 * rng.random()
        out += ring(t, at, rng.uniform(105, 165), [(1, 1, 0.32), (2.01, 0.8, 0.24), (3.04, 0.6, 0.16), (4.1, 0.4, 0.1), (6.3, 0.3, 0.05)], 3.0) * 0.4
        out += band(rng, t.size, 500, 2600) * strike(t, at, 0.05) * 0.35
    rush = sweep(rng, t.size, curve(t, (0, 4200), (0.25, 2600), (1, 700)), 0.8) * curve(t, (0, 0), (0.05, 1), (0.3, 0.6), (0.7, 0.12), (1, 0))
    return press(out + rush * 0.55 * (1 + 0.35 * band(rng, t.size, 25, 60)), 1.5), 0.1


def water_spout(rng):
    """The ground of the pool pushes, water shoots up, and comes down in drops."""
    t = seconds(2.0)
    boom = tone(t, curve(t, (0, 74), (0.5, 40), (2, 34))) * strike(t, 0.02, 0.8, 0.02)
    rush = sweep(rng, t.size, curve(t, (0, 320), (0.16, 1500), (0.55, 2600), (1.2, 1500), (2, 900)), 1.1) * curve(t, (0, 0.1), (0.1, 1), (0.45, 0.8), (1.0, 0.25), (2, 0))
    drops = np.zeros(t.size)
    for _ in range(90):
        at = 0.1 + 1.6 * rng.random()
        x = np.clip(t - at, 0, None)
        f = rng.uniform(260, 1500)
        drops += np.sin(2 * np.pi * (f * x + f * 5 * x * x)) * strike(t, at, rng.uniform(0.03, 0.11)) * rng.uniform(0.2, 1) * (1 if at < 1 else 0.6)
    out = 1.1 * boom + 0.55 * rush * (1 + 0.3 * band(rng, t.size, 8, 25)) + 0.16 * drops
    return press(hall(rng, out, 1.2, 0.18), 1.5), 0.3


def wing_sweep(rng):
    """A wing as long as a house goes by close to the ground: heavy air, and the edge of every feather."""
    t = seconds(1.5)
    near = np.exp(-(((t - 0.55) / 0.28) ** 2))
    air = sweep(rng, t.size, curve(t, (0, 220), (0.5, 900), (0.8, 620), (1.5, 180)), 0.9) * near
    feathers = band(rng, t.size, 2200, 7000) * near ** 1.6 * np.clip(0.5 + 0.8 * tone(t, curve(t, (0, 17), (0.55, 34), (1.5, 15))), 0, None)
    push = band(rng, t.size, 38, 110) * near
    metal = ring(t, 0.5, 311, longer(STEEL, 1.1), 2.0, 0.08) * 0.10
    return press(air + 0.30 * feathers + 0.8 * push + metal, 1.5), 0.25


def stone_grind(rng):
    """A slab as tall as a door moves over stone, stops, and settles."""
    t = seconds(2.2)
    speed = curve(t, (0, 0), (0.18, 1), (0.8, 0.75), (1.3, 1), (1.75, 0.25), (1.8, 0))
    grit = grains(rng, t.size, 40 + 240 * speed, 0.003) * band(rng, t.size, 90, 5200)
    body = resonate(grit, [(74, 1.6), (133, 1.4), (247, 1.0), (470, 0.7), (910, 0.4), (1900, 0.2)], 6, 0.1) * speed * (0.75 + 0.25 * tone(t, 5.3) * tone(t, 1.7))
    out = body / np.std(body) * 0.3 + band(rng, t.size, 34, 75) * speed * 0.22
    out += (tone(t, curve(t, (0, 62), (2.2, 44))) * strike(t, 1.8, 0.35, 0.004) + band(rng, t.size, 120, 900) * strike(t, 1.8, 0.12)) * 0.8
    return press(hall(rng, out, 1.4, 0.2), 1.6), 0.2


def stone_slam(rng):
    """It comes down: weight first, then the crack of the edge, then crumbs."""
    t = seconds(1.6)
    out = 0.95 * tone(t, curve(t, (0, 78), (0.12, 47), (1.6, 36))) * strike(t, 0.004, 0.75, 0.004)
    out += ring(t, 0.004, 128, [(1, 0.9, 0.3), (1.63, 0.9, 0.24), (2.41, 0.5, 0.14), (3.77, 0.4, 0.1), (5.9, 0.25, 0.06)])
    out += band(rng, t.size, 250, 4200) * strike(t, 0.004, 0.09) * 0.8
    out += resonate(grains(rng, t.size, curve(t, (0, 0), (0.08, 130), (0.6, 40), (1.3, 0)), 0.002) * band(rng, t.size, 600, 6000), [(900, 1), (1700, 0.7), (3100, 0.5)], 7) * 0.7
    return press(hall(rng, out, 1.5, 0.2), 1.7), 0.2


def bell_hollow(rng):
    """A great old bell with a crack in it, far bigger than those of the lock: D3 that beats against itself."""
    t = seconds(4.6)
    out = ring(t, 0.004, hz("D3") * 1.0, longer(BELL, 5.2), 0.9, 0.004)
    out += resonate(band(rng, t.size, 200, 3000) * strike(t, 0.002, 0.07), [(410, 1), (980, 0.8), (1720, 0.5)], 8) * 0.8
    return press(hall(rng, out, 3.0, 0.28), 1.3), 0.6


def sword_stuck(rng):
    """The blade goes into the ground and stands there quivering."""
    t = seconds(1.0)
    thud = tone(t, curve(t, (0, 120), (0.06, 66), (1, 50))) * strike(t, 0.002, 0.24)
    earth = resonate(grains(rng, t.size, curve(t, (0, 900), (0.12, 200), (0.3, 0)), 0.0015) * band(rng, t.size, 300, 5000), [(420, 1), (1100, 0.6)], 4) * 0.8
    quiver = 0.5 + 0.5 * tone(t, curve(t, (0, 27), (1, 19)), 1.2)
    blade = ring(t, 0.004, 392, longer(STEEL, 1.35), 5.0) * (0.25 + 0.75 * quiver)
    return press(1.3 * thud + earth + 0.8 * blade + band(rng, t.size, 1500, 7000) * strike(t, 0.001, 0.03) * 0.5, 1.6), 0.15


def sword_pull(rng):
    """Jerked out: a grating haul that gets higher, then the steel is free and rings."""
    t = seconds(0.95)
    haul = curve(t, (0, 0.2), (0.06, 0.8), (0.26, 1), (0.31, 0))
    scrape = sweep(rng, t.size, curve(t, (0, 900), (0.3, 4200), (1, 4200)), 0.6) * haul * (0.5 + 0.9 * np.clip(grains(rng, t.size, 190, 0.004), 0, 1.4))
    free = ring(t, 0.30, 523, longer(STEEL, 1.2), 3.0, 0.006) + band(rng, t.size, 2500, 8000) * strike(t, 0.30, 0.07) * 0.6
    crumbs = resonate(grains(rng, t.size, curve(t, (0, 60), (0.3, 160), (0.7, 0)), 0.002) * band(rng, t.size, 400, 4000), [(700, 1), (1500, 0.6)], 5) * 0.4
    return press(0.55 * scrape + 0.6 * free + crumbs, 1.5), 0.15


def parry_ring(rng):
    """What stays in the air after a parry: a hollow glass bell on D that slowly beats. Lies under the clang of the blades."""
    t = seconds(2.4)
    glass = [(0.5, 0.55, 2.3), (1, 1.0, 2.0), (1.504, 0.5, 1.5), (2.01, 0.45, 1.2), (2.76, 0.4, 0.8), (4.2, 0.2, 0.45), (5.43, 0.16, 0.3)]
    out = ring(t, 0.003, hz("D5"), glass, 1.6, 0.003)
    out += ring(t, 0.003, hz("A5"), longer(glass, 0.6), 2.3, 0.003) * 0.3
    out += band(rng, t.size, 3000, 9000) * strike(t, 0.002, 0.05) * 0.35
    return press(hall(rng, out, 1.8, 0.25, 6000), 1.2), 0.4


def echo_burst(rng):
    """An echo flies to pieces: the air falls in, hollow ware breaks, and the breath that was in it goes out."""
    t = seconds(1.7)
    thump = tone(t, curve(t, (0, 150), (0.09, 62), (1.7, 45))) * strike(t, 0.03, 0.34, 0.012)
    crack = band(rng, t.size, 700, 7000) * strike(t, 0.03, 0.07) + sweep(rng, t.size, curve(t, (0, 500), (0.03, 2500), (1.7, 2500)), 0.8) * curve(t, (0, 0), (0.028, 0.6), (0.034, 0), (1.7, 0))
    pieces = shards(rng, t, 0.03, 0.75, 60, 750, 5200) + 0.6 * shards(rng, t, 0.05, 1.1, 26, 1800, 7800, (0.03, 0.1))
    breath = sweep(rng, t.size, curve(t, (0, 900), (1.7, 260)), 0.45) * curve(t, (0, 0), (0.08, 0.8), (0.4, 0.45), (1.5, 0))
    soul = (tone(t, curve(t, (0, hz("D4")), (1.7, hz("C4")))) + 0.6 * tone(t, curve(t, (0, hz("A4")), (1.7, hz("G4"))))) * curve(t, (0, 0), (0.12, 1), (1.4, 0))
    out = 1.1 * thump + 0.7 * crack + 1.5 * pieces + 0.33 * breath + 0.10 * soul
    return press(hall(rng, out, 1.3, 0.2, 5000), 1.6), 0.3


def boss_fall(rng):
    """Something great is over: a toll from below, a body that comes down, and three low notes of a piano, each deeper: A, F, D.
    (Until 2026-12-26 a hollow voice slid down there, and it wailed.)"""
    t = seconds(5.4)
    toll = ring(t, 0.01, hz("D2"), longer(BELL, 6.0), 0.6, 0.006) + 0.5 * ring(t, 0.01, hz("A2"), longer(BELL, 4.0), 0.9, 0.006)
    fall = tone(t, curve(t, (0, 66), (0.8, 40), (5.4, 34))) * strike(t, 0.42, 1.5, 0.02)
    rubble = resonate(grains(rng, t.size, curve(t, (0, 0), (0.4, 0), (0.45, 260), (1.6, 60), (3.0, 0)), 0.003) * band(rng, t.size, 120, 4200), [(110, 1.4), (230, 1), (520, 0.8), (1300, 0.4)], 5)
    notes = np.zeros(t.size)
    for at, key, loud in ((0.75, 57, 0.7), (1.55, 53, 0.65), (2.5, 50, 0.75)):
        for up, share in ((0, 1.0), (-12, 0.8)):
            sound = play(("piano", key + up, 3.0, loud))
            first = int(at * SR)
            notes[first : first + sound.size] += share * sound[: t.size - first]
    breath = sweep(rng, t.size, np.full(t.size, 420.0), 0.8) * curve(t, (0, 0), (0.7, 0.8), (4.6, 0))
    out = 0.9 * toll + 1.0 * fall + 0.5 * rubble / (np.std(rubble) * 6) + 2.6 * notes + 0.10 * breath
    return press(hall(rng, out, 3.4, 0.3, 3000), 1.5), 0.8


def last_found(rng):
    """The last thing of a stage: four glass bells climb, one after the other, and stay together."""
    t = seconds(4.0)
    glass = [(1, 1.0, 2.0), (2.0, 0.4, 1.2), (2.76, 0.28, 0.7), (4.07, 0.14, 0.4), (0.5, 0.35, 1.8)]
    out = np.zeros(t.size)
    for i, (note, at) in enumerate((("D4", 0.0), ("A4", 0.17), ("D5", 0.34), ("F5", 0.51), ("A5", 0.72), ("D6", 0.98))):
        out += ring(t, 0.004 + at, hz(note), longer(glass, 0.75 + 0.12 * i), 1.1, 0.004) * (0.75 if i < 5 else 0.6)
        out += resonate(band(rng, t.size, 900, 5000) * strike(t, at + 0.002, 0.03), [(1300, 1), (2600, 0.6)], 6) * 0.3
    glow = sum(tone(t, hz(n) * d) for n in ("D3", "A3", "F4") for d in (0.998, 1.002)) * curve(t, (0, 0), (1.1, 1), (2.2, 0.7), (4, 0))
    dust = shards(rng, t, 0.98, 1.6, 26, 3000, 7600, (0.05, 0.16))
    return press(hall(rng, out + 0.07 * glow + 0.7 * dust, 2.8, 0.3, 6000), 1.15), 0.8


def soft_death(rng):
    """A traveller comes apart: one last heartbeat, a breath out, and three soft notes of glass that go home: A, F, D. Sad, never loud or
    harsh. (Until 2026-12-26 one hollow note that slid down.)"""
    t = seconds(2.8)
    beat = tone(t, curve(t, (0, 74), (0.2, 46), (2.8, 42))) * (strike(t, 0.01, 0.3, 0.012) + 0.6 * strike(t, 0.27, 0.34, 0.015))
    note = sum(ring(t, at, hz(name), [(0.5, 0.35, 2.0), (1, 1.0, 2.2), (2.003, 0.22, 1.1), (2.756, 0.12, 0.6)], 0, 0.008) * loud
               for name, at, loud in (("A4", 0.10, 0.9), ("F4", 0.52, 0.85), ("D4", 1.0, 1.0)))
    breath = sweep(rng, t.size, curve(t, (0, 1300), (2.8, 320)), 0.6) * curve(t, (0, 0), (0.3, 0.8), (1.0, 0.35), (2.5, 0))
    motes = shards(rng, t, 0.35, 1.8, 30, 1400, 4600, (0.05, 0.2))
    return press(hall(rng, 0.9 * beat + 0.42 * note + 0.2 * breath + 0.45 * motes, 2.4, 0.32), 1.2), 0.6


def waking_gather(rng):
    """The fog draws together into somebody: tone after tone joins on D, closer and closer, and they are one after 4.2 s.
    (Until 2026-12-26 the tones slid toward each other; the story pages play this, and it wailed there.)"""
    t = seconds(6.5)
    near = np.clip(t / 4.2, 0, 1)
    out = np.zeros(t.size)
    for k in range(1, 10):
        joins = 3.6 * (1 - 0.8 ** (k - 1)) / (1 - 0.8 ** 8)
        out += tone(t, hz("D3") * k, rng.uniform(0, 6)) / k ** 1.25 * np.clip((t - joins) / 0.9, 0, 1) ** 2
    out *= curve(t, (0, 0.3), (1.5, 0.4), (4.2, 1), (5, 0.4), (6.5, 0))
    breath = sweep(rng, t.size, curve(t, (0, 260), (4.1, 1500), (4.6, 700), (6.5, 300)), 0.7) * curve(t, (0, 0), (0.8, 0.25), (4.1, 1), (4.35, 0.35), (6, 0))
    motes = np.zeros(t.size)
    for _ in range(70):
        at = 4.2 * rng.random() ** 0.55
        motes += ring(t, at, hz("D5") * 2 ** rng.uniform(0, 2), [(1, 1, 0.22), (2.76, 0.4, 0.08)]) * rng.uniform(0.2, 1) * (at / 4.2)
    bloom = ring(t, 4.2, hz("D4"), longer(BELL, 1.7), 0.9, 0.02) + 1.2 * tone(t, 58.0) * strike(t, 4.2, 1.1, 0.03)
    return press(hall(rng, 0.45 * out + 0.4 * breath + 0.10 * motes + 0.55 * bloom, 3.0, 0.32), 1.3), 0.8


def blade_tell(rng):
    """Steel is raised: cloth, the start of an edge's song, rising. Shorter than any wind-up, so it says 'now' and is gone."""
    t = seconds(0.5)
    cloth = sweep(rng, t.size, curve(t, (0, 380), (0.25, 900), (0.5, 500)), 0.7) * curve(t, (0, 0), (0.07, 1), (0.3, 0.3), (0.5, 0))
    edge = sweep(rng, t.size, curve(t, (0, 2100), (0.4, 5200), (0.5, 5200)), 0.35) * curve(t, (0, 0), (0.1, 0.5), (0.34, 1), (0.5, 0))
    song = ring(t, 0.10, 640, longer(STEEL, 0.8), 6.0, 0.12)
    return press(0.8 * cloth + 0.35 * edge + 0.28 * song, 1.6), 0.08


def gleam(rng):
    """The gold gleam on a blade just before a blow that can be parried: a touch of glass, soft body, no beep."""
    t = seconds(0.55)
    out = ring(t, 0.004, 1174.7, [(0.5, 0.5, 0.35), (1, 0.8, 0.4), (1.51, 0.5, 0.3), (2.76, 0.5, 0.22), (4.3, 0.25, 0.12)], 5.0, 0.008)
    out += sweep(rng, t.size, curve(t, (0, 3500), (0.55, 8000)), 0.4) * curve(t, (0, 0), (0.05, 0.35), (0.35, 0))
    return press(out, 1.2), 0.15


def life_draw(rng):
    """Life is pulled out of somebody: a breath that goes the wrong way, a heart that hurries, two tones that rub."""
    t = seconds(2.6)
    pull = sweep(rng, t.size, curve(t, (0, 260), (2.3, 1900), (2.6, 2300)), 0.55) * curve(t, (0, 0), (1.6, 0.55), (2.35, 1), (2.45, 0), (2.6, 0))
    rub = sum(tone(t, curve(t, (0, f), (2.4, f * 1.06))) for f in (hz("D3"), hz("Eb3"), hz("A3"), hz("D3") * 3.01)) * curve(t, (0, 0), (0.5, 0.4), (2.3, 1), (2.45, 0), (2.6, 0))
    heart = np.zeros(t.size)
    at, gap = 0.12, 0.52
    while at < 2.3:
        heart += tone(t, 56.0) * (strike(t, at, 0.2, 0.01) + 0.6 * strike(t, at + gap * 0.3, 0.2, 0.01))
        at += gap
        gap *= 0.86
    return press(hall(rng, 0.6 * pull + 0.16 * rub + 0.9 * heart, 1.4, 0.2), 1.5), 0.12


SOUNDS = {
    "BowDraw": bow_draw, "BowLoose": bow_loose, "WaterSpout": water_spout, "WingSweep": wing_sweep, "StoneGrind": stone_grind,
    "StoneSlam": stone_slam, "BellHollow": bell_hollow, "SwordStuck": sword_stuck, "SwordPull": sword_pull, "ParryRing": parry_ring,
    "EchoBurst": echo_burst, "BossFall": boss_fall, "LastFound": last_found, "SoftDeath": soft_death, "WakingGather": waking_gather,
    "BladeTell": blade_tell, "Gleam": gleam, "LifeDraw": life_draw,
}

def level(data):
    """As loud as the swords and hits that are there: 50 ms at -10 dB at most, and no peak above -1.6 dB."""
    size = int(SR * 0.05)
    loud = max(np.sqrt(np.mean(data[i : i + size] ** 2)) for i in range(0, data.size - size, size // 2))
    return min(-1.6, 20 * np.log10(np.max(np.abs(data)) / loud) - 10.0)


if __name__ == "__main__":
    for i, (name, make) in enumerate(SOUNDS.items()):
        if len(sys.argv) > 1 and name not in sys.argv[1:]:
            continue
        data, fade = make(np.random.default_rng(20261225 + i))
        save("Sfx", "Sfx_" + name, [data], level(data), 0.0015, fade)
