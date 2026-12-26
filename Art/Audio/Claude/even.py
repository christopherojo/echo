"""Brings the sounds that were good, but too loud or too quiet beside the rest, to their place. Changes nothing else about them.

  python even.py   (Blender's python, see synth.py)

The number is the loudness of the loudest 0.4 s (LUFS, see measure.py); the volume in the calling code comes on top. Run twice, it does
nothing the second time."""
import glob
import os

import numpy as np

from make_fight import level, synth_save
from measure import blocks, read
from synth import AUDIO, SR

WANTED = {
    # Healing was louder than any blow, a breath louder than a boss.
    "FlaskDrink": -15.0, "FlaskRefill": -15.0, "HealthMote": -17.0, "Sfx_LifeDraw": -11.5, "Sfx_SoftDeath": -9.9, "Sfx_WakingGather": -8.9, "Sfx_WaterSpout": -11.5, "Sfx_BowLoose": -11.0,
    # A boss's sounds that drowned.
    "HareDig": -16.0, "PlateClose": -15.0, "Chain": -17.0, "Winch": -16.0, "WardRise": -15.0, "WardOpen": -16.0, "GuardDisarm": -14.5,
    "Breach": -13.5, "DistantCall": -14.5, "RelayBreak": -14.0, "WakeReturn": -16.0, "RearBell": -14.5, "Sfx_SwordStuck": -13.5,
    # Things and small enemies.
    "RootTear": -17.0, "ShellFlip": -16.5, "ShellShatter": -15.0, "StoneSkid": -17.0,
    "Deck1": -24.0, "Deck2": -24.0, "Deck3": -24.0, "Shallows1": -23.5, "Shallows2": -23.5, "Shallows3": -23.5,
}

if __name__ == "__main__":
    for path in sorted(glob.glob(os.path.join(AUDIO, "**", "*.wav"), recursive=True)):
        name = os.path.basename(path)[:-4]
        if name not in WANTED:
            continue
        data = read(path)[0]
        was = blocks(data, SR).max()
        if abs(was - WANTED[name]) < 0.3:
            continue
        x, drive = level(data.mean(axis=1), WANTED[name])
        edge = 48
        x[:edge] *= np.linspace(0, 1, edge)
        x[-edge:] *= np.linspace(1, 0, edge)
        synth_save(path, x)
        print("%-18s %6.1f -> %6.1f%s" % (name, was, blocks(x[:, None], SR).max(), "  pressed %.1f" % drive if drive else ""))
