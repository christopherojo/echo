"""Side steps for the enemies on two legs, who circle with their face to the players, and the Lunger's thrust anew.

blender -b --factory-startup --python build.py
Writes <Name>_Steps.fbx beside the clips each of them has; the game's import takes these on top, and in place of those of the same name.
Move_Left and Move_Right go as fast on their own feet as the walk of the same enemy, so one Stride in its config serves all three.
"""
import math, sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE.parent / "PlayerMoves"))
import bpy
from figure import FPS, Figure, fresh, load, smooth

ENEMIES = HERE.parents[3] / "Assets/Echo/Art/Characters/Enemies"
STANDS = 0.6                      # the share of a step in which the foot is on the ground


def aside(fig, way, pace, frames):
    """way: -1 to its left, 1 to its right; pace: m/s; one step of each foot in the time."""
    seconds = frames / FPS
    reach = pace * STANDS * seconds
    home = {side: fig.usual["foot_" + side] for side in "lr"}
    hands = {side: fig.usual["hand_" + side] for side in "lr"}

    def at(t):
        pose = {}
        for side, late in (("l", 0.0), ("r", 0.5)):
            u = (t / seconds + late) % 1
            if u < STANDS:
                x, up = reach * (0.5 - u / STANDS), 0
            else:
                v = (u - STANDS) / (1 - STANDS)
                x, up = reach * (smooth(v) - 0.5), 0.09 * math.sin(math.pi * v)
            hx, hy, hz = home[side]
            pose["foot_" + side] = (hx * 1.15 + way * x, hy, hz + up)
            pose["toes_" + side] = (0, 14 * up / 0.09)
        a = math.tau * t / seconds
        bob, sway = -0.045 + 0.016 * math.cos(2 * a), 0.02 * math.sin(a)
        pose["hips"] = (sway, 0, bob)
        pose["lean"] = (3, 4 * way, 0)
        pose["chest"] = (2, -3 * way, 4 * math.sin(a))
        for side in "lr":
            x, y, z = hands[side]
            pose["hand_" + side] = (x + sway, y + 0.012 * math.sin(a), z + bob * 0.9)
        return pose
    return at


for name, pace, frames in (("Lunger", 2.26, 8), ("Raker", 1.8, 10), ("Wayguard", 1.7, 11)):
    fresh()
    arm = next(o for o in load(ENEMIES / name / f"{name}_Animations.fbx") if o.type == "ARMATURE")
    clips = {a.name.split("|")[-1]: a for a in bpy.data.actions}
    fig = Figure(arm)
    fig.start(fig.sample(clips["Idle"], 0))
    fig.clip("Move_Left", frames / FPS, aside(fig, -1, pace, frames))
    fig.clip("Move_Right", frames / FPS, aside(fig, 1, pace, frames))
    if name == "Lunger":
        # Drawn back like a bow: side on, the free arm pointing at whom it means, the sword level above the shoulder.
        drawn = dict(hips=(0.02, -0.20, -0.13), lean=(-4, 0, -38), chest=(-4, 0, -26), head=(4, 0, 58), foot_l=(-0.10, 0.34, 0.085), toes_l=(0, 0), foot_r=(0.20, -0.46, 0.085), toes_r=(-50, 0), knee_r=(0.8, 0.6, 0),
                     hand_l=(-0.06, 0.62, 1.22), elbow_l=(-0.6, 0, -0.8), hand_r=(0.30, -0.44, 1.50), elbow_r=(0.7, -0.7, 0.5), blade=(-0.12, 0.97, -0.10))
        full = dict(drawn, hips=(0.02, -0.24, -0.15), hand_r=(0.31, -0.49, 1.52))
        fig.clip("Windup", 0.6, [(0.0, {}), (0.12, dict(hips=(0, 0.04, -0.10), lean=(14, 0, 0), hand_r=(0.40, 0.10, 0.86), foot_l=(-0.12, 0.30, 0.13))), (0.36, drawn), (0.6, full)])
        # It ends as the old thrust did, where its old recovery takes over.
        fig.clip("Strike", 0.2, [(0.0, dict(full, raw=0.0)), (0.1, dict(full, raw=1.0)), (0.2, dict(full, raw=1.0))], raw=fig.sample(clips["Strike"], -1))
    fig.export(ENEMIES / name / f"{name}_Steps.fbx")
