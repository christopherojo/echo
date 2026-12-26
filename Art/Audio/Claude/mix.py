"""A fight without Unity: plays the game's own cues at their own volumes through the same rules as SoundPlayer, and measures the sum.

  python mix.py old|new [--from FOLDER] [--wav FILE]   (Blender's python, see synth.py)

Forty seconds: two players who strike without a pause, three enemies, a boss, music, tense layer, ambience, two parries, two hits taken.
Reads from the sum: loudness, true peak, how much of the time it would be cut off, how many cues the limiter refused, how many voices ran
at once; and for each warning how much of it sticks out of everything else that plays (heard: share of its strongest third-octave bands
that are at least as loud as the rest while it sounds). Assumes that Unity plays a mono clip at full level on both sides at the middle.
"old" is the game as it was before 2026-12-25, "new" with the ducking and the limiter of SoundMix.asset (the same numbers as there)."""
import glob
import os
import sys
import wave

import numpy as np

from measure import blocks, gated, read, true_peak
from synth import AUDIO, SR

LENGTH = 40.0

# As in SoundMix.cs: depth, hold, attack, release of what steps back, first the music, then the lesser sounds.
SOUND_LEVEL, VOLUME_SPREAD, PITCH_SPREAD, CEILING, RELEASE = 0.8, 0.14, 0.035, -1.5, 0.16
STEPS = {
    "Parry": ((0.45, 0.45, 0.05, 0.9), (0.35, 0.12, 0.02, 0.3)),
    "BossWarning": ((0.30, 0.35, 0.04, 0.5), (0.30, 0.35, 0.03, 0.25)),
    "HurtLight": ((0.25, 0.20, 0.03, 0.5), None),
    "HurtHeavy": ((0.55, 0.35, 0.03, 0.9), (0.40, 0.18, 0.02, 0.5)),
}
MUSIC, AMBIENCE, TENSE = 0.42 * 0.7, 0.16, 0.44 * 0.7


def script(new):
    """(when, clip, volume, warning, pan). The volumes are those of the calling code."""
    out = []

    def add(at, clip, volume, warning=False, pan=0.0):
        out.append((at, clip, volume, warning, pan))

    for player, (start, pan) in enumerate(((0.4, -0.25), (0.75, 0.2))):
        at, turn = start, player
        while at < LENGTH - 3:
            if turn % 3 < 2:
                for i, (swing, wait) in enumerate((("Light1", 0.42), ("Light2", 0.42), ("Finisher", 0.75))):
                    add(at, swing, 0.9 if i == 2 else 0.8, pan=pan)
                    add(at + 0.12, "BladeHit" if not new or i < 2 else "HitHeavy", 0.9, pan=pan)
                    at += wait
            else:
                add(at, "Windup", 0.75, pan=pan)
                add(at + 0.75, "Heavy", 0.95, pan=pan)
                add(at + 0.85, "HitHeavy" if new else "BladeHit", 0.9, pan=pan)
                at += 1.5
            if turn % 2:
                add(at, "Roll", 0.75, pan=pan)
                at += 0.5
            turn += 1
    for i, (tell, loud, blow, late, every, pan) in enumerate((
            ("Sfx_BladeTell", 0.55 if new else 0.45, "SoldierSweep", 0.95, 3.1, -0.5),
            ("HollowTell" if new else "Sfx_BladeTell", 0.9 if new else 0.45, "EchoRush", 0.6, 2.7, 0.5),
            ("BudRustle", 0.9 if new else 0.75, "SeedFlight", 0.7, 3.4, 0.35))):
        at = 1.0 + 0.9 * i
        while at < LENGTH - 2:
            add(at, tell, loud, True, pan)
            add(at + late, blow, 0.8, pan=pan)
            at += every
    at, turn = 2.2, 0
    while at < LENGTH - 3:
        if turn % 2:
            for clip, loud in ((("MachineTell", 1.0),) if new else (("Chain", 0.78), ("SpearBrace", 0.74))):
                add(at, clip, loud, True)
            for clip, loud in ((("MachineCharge", 1.0),) if new else (("EchoRush", 0.88), ("PlateClose", 0.72))):
                add(at + 0.9, clip, loud)
        else:
            for clip, loud in ((("MachineSlamTell", 1.0),) if new else (("Windup", 0.82), ("Winch", 0.56))):
                add(at, clip, loud, True)
            for clip, loud in ((("MachineSlam", 1.0),) if new else (("HareLand", 0.95), ("PlateClose", 0.92))):
                add(at + 0.8, clip, loud)
        at += 2.9
        turn += 1
    for at in (9.0, 23.0):
        add(at, "Parry", 0.95, pan=-0.2)
        add(at, "Sfx_ParryRing", 0.45, pan=-0.2)
    if new:
        add(15.0, "HurtLight", 0.9, pan=0.2)
        add(29.0, "HurtHeavy", 1.0, pan=-0.2)
    return sorted(out)


def find(folder):
    return {os.path.basename(p)[:-4]: p for p in glob.glob(os.path.join(folder, "**", "*.wav"), recursive=True)}


def follow(gain, at, depth, hold, attack, release):
    """The curve of DuckCurve.cs: down to 1-depth, held, and back."""
    n = gain.size
    t = np.arange(n) / SR - at
    curve = np.interp(t, (0, attack, attack + hold, attack + hold + release), (0, depth, depth, 0), left=0, right=0)
    np.minimum(gain, 1 - curve, out=gain)


def thirds(x):
    power = np.abs(np.fft.rfft(x * np.hanning(x.size))) ** 2
    f = np.fft.rfftfreq(x.size, 1 / SR)
    edges = 100 * 2 ** (np.arange(0, 20) / 3)
    return np.array([power[(f >= a) & (f < b)].sum() for a, b in zip(edges[:-1], edges[1:])])


def limit(x):
    """What PeakLimiter.cs does to the sum: the gain that is needed 5 ms ahead, then slowly back."""
    top = 10 ** (CEILING / 20)
    need = np.minimum(1, top / np.maximum(np.abs(x).max(axis=1), 1e-9))
    ahead = int(0.005 * SR)
    gain, back, now = np.empty(need.size), 1 - np.exp(-1 / (RELEASE * SR)), 1.0
    coming = np.minimum.reduceat(need, np.arange(0, need.size, ahead))
    for i in range(coming.size):
        first = i * ahead
        size = min(ahead, need.size - first)
        goal = min(coming[i], coming[min(i + 1, coming.size - 1)])
        if goal < now:
            gain[first : first + size] = np.linspace(now, goal, size)
            now = goal
        else:
            gain[first : first + size] = np.minimum(1 - (1 - now) * (1 - back) ** np.arange(1, size + 1), goal)
            now = gain[first + size - 1]
    return np.clip(x * gain[:, None], -top, top), gain


def run(new, folder, target=None):
    clips = find(folder)
    kept = {}

    def clip(name):
        if name not in kept:
            kept[name] = read(clips[name])[0]
        return kept[name]

    n = int(LENGTH * SR)
    rng = np.random.default_rng(3)
    others, apart, bed, warnings = np.zeros((n, 2)), np.zeros((n, 2)), np.zeros((n, 2)), []
    duck_music, duck_aside, duck_rest = np.ones(n), np.ones(n), np.ones(n)
    refused, played, voices, last = {}, 0, [], {}
    most = 3 if new else 2
    for at, name, volume, warning, pan in script(new):
        family = [name] + [k for k in (name + "_%d" % i for i in range(2, 7)) if k in clips]
        data = clip(family[rng.integers(len(family))] if new else name)[:, 0]
        running = [v for v in voices if v[1] == name and v[0] > at]
        if at - last.get(name, -9) < 0.04 or (len(running) >= most and not new):
            refused[name] = refused.get(name, 0) + 1
            continue
        last[name] = at
        played += 1
        pitch = 1 + (PITCH_SPREAD if new and len(family) > 1 else 0.03) * rng.uniform(-1, 1)
        data = np.interp(np.arange(0, data.size - 1, pitch), np.arange(data.size), data)
        voices.append((at + data.size / SR, name, at))
        first = int(at * SR)
        size = min(data.size, n - first)
        if new:
            volume *= SOUND_LEVEL * (1 - (rng.uniform(0, VOLUME_SPREAD) if len(family) > 1 and not warning else 0))
        sound = data[:size, None] * volume * np.array([min(1, 1 - pan), min(1, 1 + pan)])
        if warning:
            warnings.append((name, first, size, sound))
        elif name.startswith(("Parry", "Hurt")):
            apart[first : first + size] += sound
        else:
            others[first : first + size] += sound
        if name == "Parry":
            follow(duck_music, at, 0.34, 0.55, 0.05, 0.4)
        moment = "BossWarning" if name.startswith("Machine") and warning else name
        if new and moment in STEPS:
            for gain, step in zip((duck_aside, duck_rest), STEPS[moment]):
                if step:
                    follow(gain, at, *step)
    for name, volume, start in (("Music_Boss", MUSIC, 0), ("Music_TenseBoss", TENSE * 0.75, 12), ("Ambience_CoastSurf", AMBIENCE, 0)):
        loop = clip(name)
        data = loop[(np.arange(n)) % loop.shape[0]] * volume
        data[: start * SR] = 0
        bed += data * (duck_music * duck_aside)[:, None]
    others *= duck_rest[:, None]
    tells = np.zeros((n, 2))
    for _, first, size, sound in warnings:
        tells[first : first + size] += sound
    total = others + apart + bed + tells
    gain = np.ones(n)
    if new:
        total, gain = limit(total)
    levels = blocks(total, SR)
    print("%s: %d cues played, %d refused %s, at most %d voices" % (
        "new" if new else "old", played, sum(refused.values()), dict(sorted(refused.items())), max(sum(1 for w in voices if w[2] <= v[2] < w[0]) for v in voices)))
    print("  loudness %.1f LUFS, loudest 0.4 s %.1f, music and ambience alone %.1f, true peak %+.1f dB, cut off in %.3f %% of samples, the limiter takes up to %.1f dB, %.1f %% of the time more than 1 dB" % (
        gated(levels), levels.max(), gated(blocks(bed, SR)), 20 * np.log10(true_peak(total)), 100 * np.mean(np.abs(total) > 1), -20 * np.log10(gain.min()), 100 * np.mean(gain < 0.891)))
    heard = {}
    for name, first, size, sound in warnings:
        size = min(size, int(0.45 * SR))
        rest = ((others + apart + bed + tells)[first : first + size] - sound[:size]).mean(axis=1)
        mine, theirs = thirds(sound[:size].mean(axis=1)), thirds(rest)
        strong = np.argsort(mine)[-6:]
        heard.setdefault(name, []).append((np.mean(mine[strong] >= theirs[strong]), 10 * np.log10(mine[strong].sum() / theirs[strong].sum())))
    for name, marks in heard.items():
        marks = np.array(marks)
        print("  warning %-16s heard %3d %% of its bands, %+5.1f dB against the rest, worst %+5.1f" % (name, 100 * marks[:, 0].mean(), marks[:, 1].mean(), marks[:, 1].min()))
    if target:
        with wave.open(target, "wb") as f:
            f.setnchannels(2)
            f.setsampwidth(2)
            f.setframerate(SR)
            f.writeframes(np.round(np.clip(total, -1, 1) * 32767).astype("<i2").tobytes())


if __name__ == "__main__":
    folder = sys.argv[sys.argv.index("--from") + 1] if "--from" in sys.argv else AUDIO
    run(sys.argv[1] == "new", folder, sys.argv[sys.argv.index("--wav") + 1] if "--wav" in sys.argv else None)
