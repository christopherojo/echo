"""
Sword swings for the echo guard (D27), keyed from a few readable poses and baked to bone keys.

Each swing reads in three beats: a wind-up you can see coming, a quick cut, and a follow-through that comes to rest in
the pose the next swing winds up from, so the light combo flows right, left, overhead. Frame counts match the
default timings in Assets/Echo/Config/SwordAttacks.asset (startup, active, recovery at 30 fps), so Unity plays them
at about normal speed.

A pose says where the arms point (from the shoulder, as a fraction of arm length), which way the blade points and its
edge faces, how the torso twists and bends, and where the feet stand; a temporary IK rig turns that into bone
rotations. The character faces +Y with its right hand on +X.

Run on its own to preview: blender -b Art/Blender/out/echo_guard.blend -P Art/Blender/sword_swings.py -- <out dir>
"""
import math
import os
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector

FPS = 30
HANDLE_GAP = 0.11  # the left hand sits this far below the right on the grip (m)


def V(x, y, z):
    return Vector((x, y, z)).normalized()


GUARD = dict(
    spin=0.0, twist=0.0, bend=6.0, drop=0.05, shift=(0.0, 0.0, 0.0),
    r_dir=V(0.5, 0.25, -0.83), r_reach=0.93, r_elbow=V(0.5, -0.4, -0.75),
    blade=V(0.45, 0.75, -0.48), edge=V(0.0, 0.35, -1.0),
    l_dir=V(-0.35, 0.12, -0.93), l_reach=0.93, l_elbow=V(-0.5, -0.4, -0.75), two=0.0,
    foot_l=(0.0, 0.0, 0.0), foot_r=(0.0, 0.0, 0.0),
)
STANCE_L, STANCE_R = Vector((-0.05, 0.12, 0.0)), Vector((0.06, -0.12, 0.0))
YAW_L, YAW_R = 8.0, -22.0

DIRECTIONS = ("r_dir", "r_elbow", "blade", "edge", "l_dir", "l_elbow")

# ---- the swings: (frame, changes from the previous key, easing into this key)
# Each swing follows a named reference (D29 in docs/DECISIONS.md) for its shape, beats and weight.
SWINGS = {
    "Guard_Idle": dict(loop=True, keys=[
        (0, {}, "inout"),
        (30, dict(bend=8.0, drop=0.065, r_reach=0.9, l_reach=0.9), "inout"),
        (60, {}, "inout"),
    ]),
    # Light 1 -- Hob's opening swing / an Elden Ring greatsword's first light attack: a diagonal forehand from high
    # over the right shoulder down to low left, the body turning into it. 0.2 s wind-up, 0.1 s cut, 0.4 s recovery.
    "Slash1": dict(keys=[
        (0, {}, "linear"),
        (6, dict(twist=-40.0, bend=4.0, drop=0.07, r_dir=V(0.45, -0.2, 0.85), r_reach=0.62, r_elbow=V(0.8, -0.2, -0.3),
                 blade=V(0.15, -0.55, 0.82), edge=V(0.0, 1.0, 0.4), l_dir=V(-0.3, 0.55, -0.75), l_reach=0.85),
         "inout"),
        (7.5, dict(twist=-5.0, bend=8.0, shift=(0.0, 0.05, 0.0), r_dir=V(0.3, 0.9, 0.25), r_reach=0.97,
                   r_elbow=V(0.5, -0.3, -0.8), blade=V(-0.1, 0.95, 0.3), edge=V(-0.6, 0.1, -0.8),
                   l_dir=V(-0.45, 0.35, -0.6)), "in"),
        (9, dict(twist=28.0, bend=12.0, shift=(0.0, 0.08, 0.0), r_dir=V(-0.35, 0.8, -0.45), r_reach=0.95,
                 r_elbow=V(0.2, -0.5, -0.85), blade=V(-0.6, 0.45, -0.65), edge=V(-0.3, -0.6, -0.5),
                 l_dir=V(-0.6, -0.45, -0.55)), "linear"),
        (14, dict(twist=40.0, bend=12.0, r_dir=V(-0.5, 0.4, -0.7), r_reach=0.9, blade=V(-0.6, -0.35, -0.7),
                  edge=V(0.0, -1.0, -0.1), l_dir=V(-0.55, -0.55, -0.6)), "out"),
        (21, dict(twist=18.0, bend=8.0, drop=0.06, shift=(0.0, 0.04, 0.0), r_dir=V(0.05, 0.5, -0.85),
                  blade=V(-0.15, 0.8, -0.58), edge=V(0.0, 0.35, -1.0), l_dir=V(-0.4, 0.1, -0.9), l_reach=0.92),
         "inout"),
    ]),
    # Light 2 -- 2B's large-sword chain (NieR: Automata): the follow-through of light 1 is this swing's wind-up; a
    # rising backhand back across the body. 0.18 s wind-up, 0.1 s cut, 0.42 s recovery.
    "Slash2": dict(keys=[
        (0, dict(twist=40.0, bend=12.0, drop=0.07, shift=(0.0, 0.06, 0.0), r_dir=V(-0.5, 0.4, -0.7), r_reach=0.9,
                 r_elbow=V(0.2, -0.5, -0.85), blade=V(-0.6, -0.35, -0.7), edge=V(0.0, -1.0, -0.1),
                 l_dir=V(-0.55, -0.55, -0.6), l_reach=0.85), "linear"),
        (5, dict(twist=50.0, bend=12.0, drop=0.085, r_dir=V(-0.5, 0.15, -0.75), r_reach=0.82,
                 blade=V(-0.45, -0.75, -0.48), edge=V(1.0, 0.2, 0.5), l_dir=V(-0.7, -0.3, -0.5)), "inout"),
        (7, dict(twist=8.0, shift=(0.0, 0.1, 0.0), r_dir=V(0.25, 0.95, 0.05), r_reach=0.97, r_elbow=V(0.5, -0.4, -0.75),
                 blade=V(0.3, 0.9, 0.3), edge=V(1.0, 0.0, 0.45), l_dir=V(-0.5, 0.3, -0.6)), "in"),
        (8.5, dict(twist=-28.0, shift=(0.0, 0.12, 0.0), r_dir=V(0.75, 0.5, 0.4), r_reach=0.95,
                   blade=V(0.8, 0.25, 0.55), edge=V(0.2, -0.8, 0.6), l_dir=V(-0.4, 0.7, -0.3), l_reach=0.85), "linear"),
        (13, dict(twist=-38.0, bend=4.0, drop=0.06, r_dir=V(0.6, 0.05, 0.75), r_reach=0.88, r_elbow=V(0.8, -0.2, -0.4),
                  blade=V(0.3, -0.6, 0.75), edge=V(0.2, -0.75, -0.6), l_dir=V(-0.35, 0.65, -0.45)), "out"),
        (21, dict(twist=-12.0, bend=7.0, drop=0.055, shift=(0.0, 0.06, 0.0), r_dir=V(0.45, 0.4, -0.75), r_reach=0.92,
                  r_elbow=V(0.5, -0.4, -0.75), blade=V(0.35, 0.75, -0.55), edge=V(0.0, 0.35, -1.0),
                  l_dir=V(-0.35, 0.15, -0.92), l_reach=0.93), "inout"),
    ]),
    # Light 3 -- Geralt's spinning sweeps (The Witcher 3): from light 2's raised finish, drop the sword to trail, turn
    # the whole body once to the left and sweep flat across the front. 0.3 s wind-up, 0.14 s cut, 0.56 s recovery.
    "Finisher": dict(keys=[
        (0, dict(twist=-38.0, bend=4.0, drop=0.06, shift=(0.0, 0.1, 0.0), r_dir=V(0.6, 0.05, 0.75), r_reach=0.88,
                 r_elbow=V(0.8, -0.2, -0.4), blade=V(0.3, -0.6, 0.75), edge=V(0.2, -0.75, -0.6),
                 l_dir=V(-0.35, 0.65, -0.45), l_reach=0.85), "linear"),
        (4, dict(twist=-45.0, bend=10.0, drop=0.1, shift=(0.0, 0.05, 0.0), r_dir=V(0.75, -0.3, -0.15), r_reach=0.82,
                 r_elbow=V(0.4, -0.3, -0.85), blade=V(0.6, -0.75, 0.05), edge=V(1.0, 0.4, 0.0),
                 l_dir=V(-0.5, 0.6, -0.5)), "inout"),
        (9, dict(spin=200.0, twist=-40.0, bend=12.0, drop=0.12, l_dir=V(-0.6, 0.3, -0.6)), "in"),
        (11, dict(spin=320.0, twist=0.0, r_dir=V(0.4, 0.9, -0.1), r_reach=0.98, r_elbow=V(0.4, -0.4, -0.8),
                  blade=V(0.2, 1.0, -0.05), edge=V(-1.0, 0.0, 0.0), l_dir=V(-0.6, -0.2, -0.6)), "linear"),
        (13, dict(spin=360.0, twist=35.0, shift=(0.0, 0.12, 0.0), r_dir=V(-0.4, 0.85, -0.25), blade=V(-0.85, 0.4, -0.2),
                  edge=V(-0.3, -1.0, 0.0), l_dir=V(-0.5, -0.6, -0.5)), "linear"),
        (20, dict(spin=375.0, twist=48.0, bend=12.0, drop=0.11, r_dir=V(-0.55, 0.3, -0.6), r_reach=0.9,
                  blade=V(-0.6, -0.6, -0.45), edge=V(0.0, -1.0, 0.1)), "out"),
        (30, dict(spin=360.0, twist=5.0, bend=8.0, drop=0.06, shift=(0.0, 0.1, 0.0), r_dir=V(0.5, 0.25, -0.83),
                  r_reach=0.93, r_elbow=V(0.5, -0.4, -0.75), blade=V(0.45, 0.75, -0.48), edge=V(0.0, 0.35, -1.0),
                  l_dir=V(-0.35, 0.12, -0.93), l_reach=0.93), "inout"),
    ]),
    # Heavy -- the Great Sword Charged Slash (Monster Hunter) / a greatsword's charged heavy (Elden Ring): hoist the
    # sword over the right shoulder in both hands and hold (this clip ends in the held pose)...
    "Heavy_Charge": dict(keys=[
        (0, {}, "linear"),
        (12, dict(twist=-20.0, bend=-4.0, drop=0.12, two=1.0, r_dir=V(0.35, -0.15, 0.9), r_reach=0.55,
                  r_elbow=V(0.9, -0.1, -0.3), blade=V(0.15, -0.85, 0.5), edge=V(0.0, 0.5, 0.85),
                  l_elbow=V(-0.7, -0.1, -0.6), foot_l=(-0.04, 0.08, 0.0), foot_r=(0.05, -0.08, 0.0)), "inout"),
    ]),
    # ...then on release a short extra lift and an overhead slam that bites the ground, held on impact.
    # 0.2 s release wind-up, 0.14 s cut, 0.61 s recovery.
    "Heavy": dict(keys=[
        (0, dict(twist=-20.0, bend=-4.0, drop=0.12, two=1.0, r_dir=V(0.35, -0.15, 0.9), r_reach=0.55,
                 r_elbow=V(0.9, -0.1, -0.3), blade=V(0.15, -0.85, 0.5), edge=V(0.0, 0.5, 0.85),
                 l_elbow=V(-0.7, -0.1, -0.6), foot_l=(-0.04, 0.08, 0.0), foot_r=(0.05, -0.08, 0.0)), "linear"),
        (4, dict(bend=-8.0, drop=0.1, r_dir=V(0.3, -0.25, 0.92), blade=V(0.1, -0.95, 0.3)), "out"),
        (8, dict(twist=0.0, bend=18.0, drop=0.08, shift=(0.0, 0.12, 0.0), r_dir=V(0.08, 0.8, 0.55), r_reach=0.98,
                 r_elbow=V(0.7, -0.2, -0.6), blade=V(0.0, 0.95, 0.3), edge=V(0.0, 0.3, -1.0),
                 l_elbow=V(-0.7, -0.2, -0.6), foot_l=(-0.04, 0.22, 0.05)), "in"),
        (10, dict(bend=36.0, drop=0.2, shift=(0.0, 0.24, 0.0), r_dir=V(0.05, 0.85, -0.5), r_reach=1.0,
                  r_elbow=V(0.6, -0.3, -0.7), blade=V(0.0, 0.72, -0.7), edge=V(0.0, -0.7, -0.72),
                  l_elbow=V(-0.6, -0.3, -0.7), foot_l=(-0.04, 0.32, 0.0)), "linear"),
        (19, dict(bend=33.0, drop=0.19, shift=(0.0, 0.25, 0.0), r_reach=0.98), "out"),
        (29, dict(twist=0.0, bend=10.0, drop=0.07, shift=(0.0, 0.14, 0.0), r_dir=V(0.5, 0.25, -0.83), r_reach=0.93,
                  r_elbow=V(0.5, -0.4, -0.75), blade=V(0.45, 0.75, -0.48), edge=V(0.0, 0.35, -1.0), two=0.0,
                  l_dir=V(-0.35, 0.12, -0.93), l_reach=0.93, l_elbow=V(-0.5, -0.4, -0.75), foot_l=(0.0, 0.14, 0.0),
                  foot_r=(0.0, 0.0, 0.0)), "inout"),
    ]),
    # Dash slash -- the Flying Swallow (Ninja Gaiden): out of the roll in a low crouch, burst forward and cut flat
    # through the target in one motion. 0.06 s wind-up, 0.1 s cut, 0.3 s recovery; chains into light 2.
    "Dash": dict(keys=[
        (0, dict(twist=-30.0, bend=25.0, drop=0.2, r_dir=V(0.6, -0.3, -0.4), r_reach=0.8, r_elbow=V(0.4, -0.3, -0.85),
                 blade=V(0.5, -0.8, -0.2), edge=V(1.0, 0.2, 0.0), l_dir=V(-0.4, 0.6, -0.5), l_reach=0.85), "linear"),
        (2, dict(twist=-20.0, bend=28.0, drop=0.22, shift=(0.0, 0.1, 0.0), foot_l=(0.0, 0.25, 0.0),
                 foot_r=(0.0, -0.2, 0.0)), "in"),
        (4, dict(twist=30.0, shift=(0.0, 0.25, 0.0), r_dir=V(-0.2, 0.9, -0.3), r_reach=0.98, blade=V(-0.6, 0.75, -0.15),
                 edge=V(-0.7, -0.6, 0.0), l_dir=V(-0.6, -0.4, -0.5)), "linear"),
        (8, dict(twist=42.0, bend=20.0, drop=0.16, r_dir=V(-0.5, 0.4, -0.7), r_reach=0.9, blade=V(-0.6, -0.35, -0.7),
                 edge=V(0.0, -1.0, -0.1), l_dir=V(-0.55, -0.55, -0.6)), "out"),
        (14, dict(twist=25.0, bend=12.0, drop=0.08, shift=(0.0, 0.12, 0.0), foot_l=(0.0, 0.12, 0.0),
                  foot_r=(0.0, -0.04, 0.0)), "inout"),
    ]),
    # Rolling lunge -- thrusts in Kingdom Come: Deliverance 2: hands chambered at the right hip, then a straight
    # two-handed thrust with the whole body behind it and both feet off the ground. It carries him too far: he lands on one
    # foot, tips over it, catches himself with the other and stands up again. 0.08 s, 0.16 s, 0.62 s.
    "Lunge": dict(keys=[
        (0, dict(twist=-35.0, bend=10.0, drop=0.15, two=1.0, r_dir=V(0.45, -0.35, -0.2), r_reach=0.55,
                 r_elbow=V(0.5, -0.6, -0.6), blade=V(0.05, 1.0, 0.05), edge=V(0.0, 0.0, -1.0),
                 l_elbow=V(-0.4, -0.6, -0.7), foot_l=(0.0, 0.1, 0.1), foot_r=(0.05, -0.2, 0.06)), "linear"),
        (3, dict(twist=-10.0, bend=20.0, drop=-0.04, shift=(0.0, 0.2, 0.0), r_dir=V(0.15, 0.98, -0.05), r_reach=1.0,
                 blade=V(0.02, 1.0, -0.02), foot_l=(0.0, 0.32, 0.24), foot_r=(0.03, -0.34, 0.3)), "in"),
        (7, dict(shift=(0.0, 0.28, 0.0), bend=26.0, drop=0.16, foot_l=(0.0, 0.38, 0.0), foot_r=(0.03, -0.3, 0.12)), "out"),
        (12, dict(twist=22.0, bend=46.0, drop=0.2, shift=(0.05, 0.4, 0.0), two=0.0, r_dir=V(0.35, 0.65, -0.65), r_reach=0.95,
                  blade=V(0.2, 0.75, -0.62), edge=V(0.0, 0.35, -1.0), l_dir=V(-0.9, -0.25, 0.25), l_reach=0.95,
                  l_elbow=V(-0.3, -0.7, -0.5), foot_r=(0.03, 0.05, 0.16)), "out"),
        (17, dict(twist=-16.0, bend=34.0, drop=0.17, shift=(-0.05, 0.36, 0.0), r_dir=V(0.7, 0.3, -0.6), blade=V(0.55, 0.55, -0.62),
                  l_dir=V(-0.8, 0.35, -0.2), foot_l=(0.0, 0.3, 0.0), foot_r=(0.03, 0.48, 0.0)), "inout"),
        (26, dict(twist=0.0, bend=7.0, drop=0.06, shift=(0.0, 0.14, 0.0), r_dir=V(0.5, 0.25, -0.83), r_reach=0.93,
                  r_elbow=V(0.5, -0.4, -0.75), blade=V(0.45, 0.75, -0.48), two=0.0, l_dir=V(-0.35, 0.12, -0.93),
                  l_reach=0.93, l_elbow=V(-0.5, -0.4, -0.75), foot_l=(0.0, 0.14, 0.0), foot_r=(0.0, 0.0, 0.0)),
         "inout"),
    ]),
    # Aerial -- Dante's Aerial Rave (Devil May Cry): legs tucked under him, the sword drawn back flat on the right, then
    # one flat horizontal cut across the front with the hips turning into it. 0.15 s wind-up, 0.12 s cut, 0.3 s recovery.
    "Aerial": dict(keys=[
        (0, dict(foot_l=(0.0, 0.08, 0.3), foot_r=(0.0, -0.12, 0.24)), "linear"),
        (4.5, dict(twist=-55.0, bend=6.0, r_dir=V(0.75, -0.45, 0.05), r_reach=0.85, r_elbow=V(0.4, -0.3, -0.85),
                   blade=V(0.55, -0.8, 0.12), edge=V(1.0, 0.35, 0.0), l_dir=V(-0.4, 0.6, -0.3), l_reach=0.8,
                   foot_l=(0.0, 0.1, 0.34), foot_r=(0.0, -0.1, 0.3)), "inout"),
        (6, dict(twist=-5.0, r_dir=V(0.35, 0.94, 0.0), r_reach=0.98, r_elbow=V(0.4, -0.4, -0.8),
                 blade=V(0.15, 1.0, 0.05), edge=V(-1.0, 0.1, 0.0), l_dir=V(-0.6, -0.1, -0.4)), "in"),
        (8, dict(twist=45.0, bend=8.0, r_dir=V(-0.6, 0.65, -0.05), r_reach=0.95, blade=V(-0.85, 0.45, -0.08),
                 edge=V(-0.3, -1.0, 0.0), l_dir=V(-0.55, -0.55, -0.4)), "linear"),
        (12, dict(twist=55.0, r_dir=V(-0.6, 0.35, -0.4), r_reach=0.88, blade=V(-0.75, -0.2, -0.55),
                  edge=V(0.0, -1.0, 0.1)), "out"),
        (17, dict(twist=15.0, bend=6.0, r_dir=V(0.3, 0.4, -0.85), r_reach=0.92, r_elbow=V(0.5, -0.4, -0.75),
                  blade=V(0.25, 0.8, -0.5), edge=V(0.0, 0.35, -1.0), l_dir=V(-0.35, 0.12, -0.93), l_reach=0.93,
                  foot_l=(0.0, 0.03, 0.15), foot_r=(0.0, -0.08, 0.12)), "inout"),
    ]),
    # Plunging smash -- a greatsword's jumping heavy (Elden Ring) / Kratos' Leviathan plunge (God of War): hanging at the
    # peak, he raises the sword and swings it down in front of him, then dives after it sword-first (this clip ends in
    # the held dive)... 0.32 s hang with the swing in it, then the dive.
    "Plunge_Air": dict(keys=[
        (0, dict(foot_l=(0.0, 0.05, 0.3), foot_r=(0.0, -0.15, 0.25)), "linear"),
        (4, dict(bend=-12.0, two=1.0, r_dir=V(0.15, -0.15, 0.97), r_reach=0.72, r_elbow=V(0.9, 0.0, -0.3),
                 blade=V(0.0, -0.45, 0.9), edge=V(0.0, 1.0, 0.45), l_elbow=V(-0.9, 0.0, -0.3),
                 foot_l=(0.0, 0.15, 0.3), foot_r=(0.0, -0.12, 0.32)), "inout"),
        (6.5, dict(bend=10.0, r_dir=V(0.08, 0.9, 0.42), r_reach=1.0, r_elbow=V(0.7, -0.2, -0.6),
                   blade=V(0.0, 1.0, 0.1), edge=V(0.0, 0.1, -1.0), l_elbow=V(-0.7, -0.2, -0.6)), "in"),
        (8.5, dict(bend=22.0, r_dir=V(0.05, 0.7, -0.7), blade=V(0.0, 0.35, -0.94), edge=V(0.0, -0.94, -0.35),
                   l_elbow=V(-0.6, -0.3, -0.7)), "out"),
        (12, dict(bend=40.0, drop=-0.05, shift=(0.0, 0.1, 0.0), r_dir=V(0.05, 0.55, -0.83),
                  blade=V(0.0, 0.25, -0.97), foot_l=(0.0, -0.25, 0.4), foot_r=(0.0, -0.4, 0.35)), "inout"),
        (16, dict(bend=42.0, foot_l=(0.0, -0.28, 0.42), foot_r=(0.0, -0.42, 0.36)), "inout"),
    ]),
    # ...then the landing drives the sword into the ground in front, where it sticks: he pulls at it, and it comes out with a
    # jerk that throws him back a little. 0.08 s cut, 0.7 s recovery.
    "Plunge_Land": dict(keys=[
        (0, dict(bend=40.0, drop=-0.05, shift=(0.0, 0.1, 0.0), two=1.0, r_dir=V(0.05, 0.55, -0.83), r_reach=1.0,
                 r_elbow=V(0.6, -0.3, -0.7), blade=V(0.0, 0.25, -0.97), edge=V(0.0, -0.94, -0.35),
                 l_elbow=V(-0.6, -0.3, -0.7), foot_l=(-0.05, 0.1, 0.0), foot_r=(0.05, -0.15, 0.0)), "linear"),
        # Arms almost straight down over the grip: any further forward, and the wrists can't point the blade at the ground.
        (2, dict(bend=42.0, drop=0.27, shift=(0.0, 0.14, 0.0), r_dir=V(0.0, 0.15, -0.99), r_reach=0.98,
                 r_elbow=V(0.9, -0.2, -0.2), blade=V(0.0, 0.3, -0.95), edge=V(0.0, -0.95, -0.3), l_elbow=V(-0.9, -0.2, -0.2),
                 foot_l=(-0.05, 0.2, 0.0), foot_r=(0.05, -0.2, 0.0)), "in"),
        (7, dict(bend=40.0, drop=0.25), "out"),
        (11, dict(bend=28.0, drop=0.34, shift=(0.0, 0.03, 0.0), r_dir=V(0.0, 0.33, -0.94), r_reach=1.0, foot_r=(0.05, -0.3, 0.0)), "inout"),
        (15, dict(bend=-8.0, drop=0.13, shift=(0.0, -0.1, 0.0), r_dir=V(0.2, 0.75, 0.3), r_reach=0.85, blade=V(0.05, 0.75, 0.65),
                  edge=V(0.0, 0.65, -0.75), foot_l=(-0.05, 0.12, 0.05)), "in"),
        (23, dict(bend=12.0, drop=0.08, shift=(0.0, 0.05, 0.0), r_dir=V(0.5, 0.25, -0.83), r_reach=0.93,
                  r_elbow=V(0.5, -0.4, -0.75), blade=V(0.45, 0.75, -0.48), edge=V(0.0, 0.35, -1.0), two=0.0,
                  l_dir=V(-0.35, 0.12, -0.93), l_reach=0.93, l_elbow=V(-0.5, -0.4, -0.75), foot_l=(0.0, 0.0, 0.0),
                  foot_r=(0.0, 0.0, 0.0)), "inout"),
    ]),
    # Parry -- the deflect in Sekiro / the perfect parry in Ghost of Tsushima: a quick snap of the sword up across the
    # front in both hands, blade angled up to the left with its edge out to meet the blow, held through the window,
    # then back to guard. Played over the window plus the whiff recovery.
    "Parry": dict(keys=[
        (0, {}, "linear"),
        (3, dict(twist=-10.0, bend=2.0, drop=0.09, two=1.0, r_dir=V(0.15, 0.8, 0.1), r_reach=0.62,
                 r_elbow=V(0.7, -0.3, -0.6), blade=V(-0.55, 0.25, 0.8), edge=V(0.2, 1.0, 0.05),
                 l_elbow=V(-0.7, -0.3, -0.6), foot_l=(-0.03, 0.06, 0.0), foot_r=(0.04, -0.12, 0.0)), "out"),
        (5, dict(bend=4.0, r_reach=0.66), "inout"),
        (8, dict(bend=3.0), "inout"),
        (16, {k: GUARD[k] for k in ("twist", "bend", "drop", "two", "r_dir", "r_reach", "r_elbow", "blade", "edge",
                                    "l_elbow", "foot_l", "foot_r")}, "inout"),
    ]),
    # ...and when it catches a blow, the sword is knocked back toward the shoulder, then snaps forward ready to counter.
    "Parry_Deflect": dict(keys=[
        (0, dict(twist=-10.0, bend=4.0, drop=0.09, two=1.0, r_dir=V(0.15, 0.8, 0.1), r_reach=0.66,
                 r_elbow=V(0.7, -0.3, -0.6), blade=V(-0.55, 0.25, 0.8), edge=V(0.2, 1.0, 0.05),
                 l_elbow=V(-0.7, -0.3, -0.6), foot_l=(-0.03, 0.06, 0.0), foot_r=(0.04, -0.12, 0.0)), "linear"),
        (2, dict(twist=-18.0, bend=-4.0, r_dir=V(0.2, 0.6, 0.2), r_reach=0.55, blade=V(-0.3, -0.1, 0.95)), "out"),
        (4, dict(twist=-6.0, bend=6.0, r_dir=V(0.25, 0.85, 0.0), r_reach=0.75, blade=V(-0.4, 0.45, 0.8)), "inout"),
        (10, {k: GUARD[k] for k in ("twist", "bend", "drop", "two", "r_dir", "r_reach", "r_elbow", "blade", "edge",
                                    "l_elbow", "foot_l", "foot_r")}, "inout"),
    ]),
}


def ease(kind, t):
    if kind == "in":
        return t * t
    if kind == "out":
        return 1 - (1 - t) * (1 - t)
    if kind == "inout":
        return t * t * (3 - 2 * t)
    return t


def slerp(a, b, t):
    return (Quaternion().slerp(a.rotation_difference(b), t)) @ a


def blend(a, b, t):
    out = {}
    for k, va in a.items():
        vb = b[k]
        if k in DIRECTIONS:
            out[k] = slerp(va, vb, t)
        elif isinstance(va, tuple):
            out[k] = tuple(x + (y - x) * t for x, y in zip(va, vb))
        else:
            out[k] = va + (vb - va) * t
    return out


def timeline(keys):
    """Full poses at each key: every key carries forward what the previous one set."""
    poses, current = [], dict(GUARD)
    for frame, changes, curve in keys:
        current = dict(current, **changes)
        poses.append((frame, current, curve))
    return poses


def pose_at(poses, frame):
    for (f0, p0, _), (f1, p1, curve) in zip(poses, poses[1:]):
        if frame <= f1:
            return blend(p0, p1, ease(curve, (frame - f0) / (f1 - f0)))
    return poses[-1][1]


def sword_frame(blade, edge):
    z = blade.normalized()
    x = (edge - z * edge.dot(z)).normalized()
    m = Matrix.Identity(3)
    m.col[0], m.col[1], m.col[2] = x, z.cross(x), z
    return m


class Rig:
    """Temporary IK rig on the body armature: wrists, hand rotations, ankles and foot rotations follow empties."""

    def __init__(self, armature, base_action):
        self.arm = armature
        self.bones = armature.pose.bones
        rest = armature.data.bones
        for pb in self.bones:
            pb.rotation_mode = "QUATERNION"
        # Base pose: the rest pose with the fingers curled as in the library's sword idle.
        armature.animation_data_create()
        armature.animation_data.action = base_action
        bpy.context.scene.frame_set(1)
        fingers = ("thumb", "index", "middle", "ring", "pinky")
        self.base = {pb.name: pb.rotation_quaternion.copy() if pb.name.split("_")[0] in fingers else Quaternion()
                     for pb in self.bones}
        # The elbow is a hinge: learn its axis (in the upper arm's own frame) from the idle, where both elbows bend.
        self.hinge = {}
        for side in ("r", "l"):
            up, low, hand = (self.bones[f"{b}_{side}"] for b in ("upperarm", "lowerarm", "hand"))
            n = (low.head - up.head).cross(hand.head - low.head).normalized()
            self.hinge[side] = up.matrix.to_3x3().normalized().inverted() @ n
        armature.animation_data.action = None
        self.arms = {}
        for side in ("r", "l"):
            u0, l0, h0 = (rest[f"{b}_{side}"].matrix_local.to_3x3() for b in ("upperarm", "lowerarm", "hand"))
            a = (rest[f"lowerarm_{side}"].head_local - rest[f"upperarm_{side}"].head_local).length
            b = (rest[f"hand_{side}"].head_local - rest[f"lowerarm_{side}"].head_local).length
            self.arms[side] = dict(u0=u0, rel_l=u0.inverted() @ l0, rel_h=l0.inverted() @ h0, a=a, b=b, phi=0.0)

        def head(name):
            return rest[name].head_local.copy()

        self.reach_r = (head("lowerarm_r") - head("upperarm_r")).length + (head("hand_r") - head("lowerarm_r")).length
        self.reach_l = (head("lowerarm_l") - head("upperarm_l")).length + (head("hand_l") - head("lowerarm_l")).length
        self.ankle_l, self.ankle_r = head("foot_l") + STANCE_L, head("foot_r") + STANCE_R
        self.foot_rot_l = Matrix.Rotation(math.radians(YAW_L), 3, "Z") @ rest["foot_l"].matrix_local.to_3x3()
        self.foot_rot_r = Matrix.Rotation(math.radians(YAW_R), 3, "Z") @ rest["foot_r"].matrix_local.to_3x3()

        # How each hand holds the sword (see build_echo_guard.py): in the rest pose the blade points +Y out of the
        # fist's thumb side and the edge runs out along the forearm.
        hand_r, hand_l = rest["hand_r"].matrix_local.to_3x3(), rest["hand_l"].matrix_local.to_3x3()
        held_r = Matrix(((1, 0, 0), (0, 0, 1), (0, -1, 0)))  # columns: edge +X, flat -Z, blade +Y
        held_l = Matrix(((-1, 0, 0), (0, 0, 1), (0, 1, 0)))  # columns: edge -X, flat +Z, blade +Y
        self.hold_r = (hand_r.inverted() @ held_r).inverted()
        self.hold_l = (hand_l.inverted() @ held_l).inverted()
        knuckles = sum((head(f"{f}_01_r") for f in ("index", "middle", "ring", "pinky")), Vector()) / 4
        grip = knuckles + Vector((-0.035, 0.0, -0.035))
        self.grip_r = hand_r.inverted() @ (grip - head("hand_r"))
        grip_l = Vector((-grip.x, grip.y, grip.z))
        self.grip_l = hand_l.inverted() @ (grip_l - head("hand_l"))

        self.empties = {}
        for name in ("ankle_r", "ankle_l", "foot_r", "foot_l", "knee_r", "knee_l"):
            e = bpy.data.objects.new(f"IK_{name}", None)
            e.rotation_mode = "QUATERNION"
            bpy.context.scene.collection.objects.link(e)
            self.empties[name] = e
        self.ik = {}
        for side in ("r", "l"):
            self.ik[f"leg_{side}"] = self._ik(f"calf_{side}", f"ankle_{side}", f"knee_{side}")
            self._copy_rotation(f"foot_{side}", f"foot_{side}")
        self._calibrate_poles()

    def _ik(self, bone, target, pole):
        c = self.bones[bone].constraints.new("IK")
        c.target, c.pole_target, c.chain_count = self.empties[target], self.empties[pole], 2
        return c

    def _copy_rotation(self, bone, target):
        c = self.bones[bone].constraints.new("COPY_ROTATION")
        c.target = self.empties[target]
        return c

    def _calibrate_poles(self):
        """Find each IK's pole angle (it depends on bone roll) by trying angles until the joint points at its pole."""
        self.apply(GUARD)
        for chain, mid in (("leg_r", "calf_r"), ("leg_l", "calf_l")):
            con = self.ik[chain]
            best = None
            for deg in range(-180, 180, 5):
                con.pole_angle = math.radians(deg)
                bpy.context.view_layer.update()
                miss = (self.bones[mid].head - con.pole_target.location).length
                if best is None or miss < best[0]:
                    best = (miss, deg)
            con.pole_angle = math.radians(best[1])
        bpy.context.view_layer.update()

    def _turn(self, name, axis, degrees, about=None):
        pb = self.bones[name]
        m = pb.matrix.copy()
        pivot = m.translation.copy() if about is None else about
        r = Matrix.Rotation(math.radians(degrees), 4, axis)
        pb.matrix = Matrix.Translation(pivot) @ r @ Matrix.Translation(-pivot) @ m
        bpy.context.view_layer.update()

    def apply(self, p):
        for pb in self.bones:
            pb.rotation_quaternion = self.base[pb.name]
            pb.location = (0, 0, 0)
        bpy.context.view_layer.update()

        # A whole-body turn (spin) turns everything else in the pose with it, feet included.
        spin = Matrix.Rotation(math.radians(p["spin"]), 3, "Z")
        if p["spin"]:
            p = dict(p, **{k: spin @ p[k] for k in DIRECTIONS}, shift=tuple(spin @ Vector(p["shift"])))
            self._turn("root", "Z", p["spin"], about=Vector((0.0, 0.0, 0.0)))

        # Body: hips drop and move, the twist winds up through the spine, the head keeps watching ahead.
        twist, bend = p["twist"], p["bend"]
        pelvis = self.bones["pelvis"]
        pelvis.matrix = Matrix.Translation(Vector(p["shift"]) - Vector((0, 0, p["drop"]))) @ pelvis.matrix
        bpy.context.view_layer.update()
        self._turn("pelvis", "Z", twist * 0.3)
        right = Matrix.Rotation(math.radians(twist + p["spin"]), 3, "Z") @ Vector((1, 0, 0))
        for name, share_t, share_b in (("spine_01", 0.25, 0.3), ("spine_02", 0.25, 0.35), ("spine_03", 0.2, 0.35)):
            self._turn(name, "Z", twist * share_t)
            self._turn(name, right, -bend * share_b)
        self._turn("neck_01", "Z", -twist * 0.25)
        self._turn("Head", "Z", -twist * 0.2)
        self._turn("Head", right, bend * 0.4)

        # Right arm: wrist from the shoulder, hand turned so the blade and edge point where the pose says (as near
        # as a real wrist allows).
        e = self.empties
        shoulder_r = self.bones["upperarm_r"].head.copy()
        wrist_r = shoulder_r + p["r_dir"] * (p["r_reach"] * self.reach_r)
        hand_r = self._arm("r", wrist_r, sword_frame(p["blade"], p["edge"]) @ self.hold_r, p["r_elbow"], 1.0)

        # Left arm: free (counterbalancing) or on the grip below the right hand.
        shoulder_l = self.bones["upperarm_l"].head.copy()
        free_l = shoulder_l + p["l_dir"] * (p["l_reach"] * self.reach_l)
        grip_r = self.bones["hand_r"].head + hand_r @ self.grip_r
        hand_l = sword_frame(p["blade"], p["edge"]) @ self.hold_l
        held_l = grip_r - p["blade"] * HANDLE_GAP - hand_l @ self.grip_l
        self._arm("l", free_l.lerp(held_l, p["two"]), hand_l, p["l_elbow"], p["two"])

        # Feet planted on the stance; a step moves one.
        for side, ankle, rot in (("l", self.ankle_l, self.foot_rot_l), ("r", self.ankle_r, self.foot_rot_r)):
            spot = spin @ (ankle + Vector(p[f"foot_{side}"]))
            e[f"ankle_{side}"].location = spot
            e[f"foot_{side}"].rotation_quaternion = (spin @ rot).to_quaternion()
            yaw = (YAW_L if side == "l" else YAW_R) + p["spin"]
            e[f"knee_{side}"].location = spot + Matrix.Rotation(math.radians(yaw), 3, "Z") @ Vector((0, 0.6, 0.45))
        bpy.context.view_layer.update()

    def _arm(self, side, wrist, want, elbow_hint, hold):
        """
        Two-bone arm with a real elbow hinge, a forearm twist of at most 85 degrees and a wrist that bends at most
        65 degrees. Tries elbow positions round the shoulder-wrist line and keeps the one whose wrist comes nearest
        the wanted hand rotation, preferring the hinted elbow and the previous frame's choice. Returns the hand rotation.
        """
        arm = self.arms[side]
        up, low, hand = (self.bones[f"{b}_{side}"] for b in ("upperarm", "lowerarm", "hand"))
        a, b = arm["a"], arm["b"]
        s = up.head.copy()
        u = wrist - s
        d = min(max(u.length, 0.05), a + b - 0.002)
        u.normalize()
        w = s + u * d
        x = (a * a - b * b + d * d) / (2 * d)
        h = math.sqrt(max(a * a - x * x, 0.0))
        p0 = (elbow_hint - u * elbow_hint.dot(u)).normalized()
        want_q = want.to_quaternion()

        def build(phi):
            pole = Matrix.Rotation(math.radians(phi), 3, u) @ p0
            elbow = s + u * x + pole * h
            dir_u, dir_l = (elbow - s).normalized(), (w - elbow).normalized()
            n = dir_u.cross(dir_l)
            n = n.normalized() if n.length > 1e-4 else dir_u.cross(pole).normalized()
            u_min = arm["u0"].col[1].rotation_difference(dir_u).to_matrix() @ arm["u0"]
            hinge = u_min @ self.hinge[side]
            hinge = (hinge - dir_u * hinge.dot(dir_u)).normalized()
            roll = math.degrees(hinge.angle(n)) * (1 if hinge.cross(n).dot(dir_u) >= 0 else -1)
            upper = Matrix.Rotation(math.radians(roll), 3, dir_u) @ u_min
            bend = dir_u.angle(dir_l)
            lower = Matrix.Rotation(bend, 3, n) @ upper @ arm["rel_l"]
            neutral = (lower @ arm["rel_h"]).to_quaternion()
            local = neutral.inverted() @ want_q
            twist = Quaternion((local.w, 0.0, local.y, 0.0)).normalized()
            tw = math.degrees(2 * math.atan2(twist.y, twist.w))
            tw = (tw + 180) % 360 - 180
            t = max(-85.0, min(85.0, tw)) * hold
            lower = Matrix.Rotation(math.radians(t), 3, dir_l) @ lower
            neutral = (lower @ arm["rel_h"]).to_quaternion()
            local = neutral.inverted() @ want_q
            if local.w < 0:
                local.negate()
            swing = math.degrees(local.angle)
            if swing > 65:
                local = Quaternion().slerp(local, 65 / swing)
            local = Quaternion().slerp(local, hold)
            cost = (hold * (abs(tw - t) + max(0.0, swing - 50) * 1.5) + max(0.0, abs(roll) - 80) + 0.1 * abs(phi)
                    + 0.3 * abs((phi - arm["phi"] + 180) % 360 - 180))
            return cost, elbow, upper, lower, (neutral @ local).to_matrix()

        best = min((build(phi) + (phi,) for phi in range(-150, 151, 10)), key=lambda c: c[0])
        _, elbow, upper, lower, hand_rot, arm["phi"] = best
        for pb, pos, rot in ((up, s, upper), (low, elbow, lower), (hand, w, hand_rot)):
            pb.matrix = Matrix.Translation(pos) @ rot.to_4x4()
            bpy.context.view_layer.update()
        return hand_rot

    def capture(self):
        """The evaluated (visual) pose of every bone, in each bone's own space."""
        return {pb.name: self.arm.convert_space(pose_bone=pb, matrix=pb.matrix, from_space="POSE", to_space="LOCAL")
                for pb in self.bones}

    def remove(self):
        for pb in self.bones:
            for c in list(pb.constraints):
                pb.constraints.remove(c)
        for e in self.empties.values():
            bpy.data.objects.remove(e)
        for pb in self.bones:
            pb.rotation_quaternion = (1, 0, 0, 0)
            pb.location = (0, 0, 0)
        bpy.context.view_layer.update()


def bake(arm, name, frames):
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    arm.animation_data.action = action
    previous = {}
    for frame, pose in enumerate(frames):
        for pb in arm.pose.bones:
            loc, rot, _ = pose[pb.name].decompose()
            if pb.name in previous and previous[pb.name].dot(rot) < 0:
                rot.negate()
            previous[pb.name] = rot
            pb.rotation_quaternion = rot
            pb.keyframe_insert("rotation_quaternion", frame=frame)
            if pb.name in ("root", "pelvis"):
                pb.location = loc
                pb.keyframe_insert("location", frame=frame)
    for fc in action.fcurves:
        for k in fc.keyframe_points:
            k.interpolation = "LINEAR"
    arm.animation_data.action = None
    return action


def build_swings(armature, base_action):
    """Bakes every swing in SWINGS to an action named after it and returns them by name."""
    rig = Rig(armature, base_action)
    baked = {}
    for name, spec in SWINGS.items():
        poses = timeline(spec["keys"])
        last = int(math.ceil(poses[-1][0]))
        frames = []
        for arm in rig.arms.values():
            arm["phi"] = 0.0
        for frame in range(last + 1):
            rig.apply(pose_at(poses, frame))
            frames.append(rig.capture())
        baked[name] = frames
    rig.remove()
    return {name: bake(armature, name, frames) for name, frames in baked.items()}


if __name__ == "__main__":
    # Preview: bake the swings in the saved character file and render a contact sheet per swing: a row of frames from
    # the front and a row from the game's elevated camera.
    import time

    import numpy as np

    out = os.path.abspath(sys.argv[sys.argv.index("--") + 1]) if "--" in sys.argv else os.getcwd()
    scene = bpy.context.scene
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    idle = next(a for a in bpy.data.actions if a.name.endswith("Sword_Idle"))
    if os.environ.get("ECHO_ONLY"):
        SWINGS = {name: SWINGS[name] for name in os.environ["ECHO_ONLY"].split(",")}
    started = time.time()
    actions = build_swings(arm, idle)
    print(f"[Echo] baked {len(actions)} swings in {time.time() - started:.1f}s")
    cam, target, sun = bpy.data.objects["Camera"], bpy.data.objects["CameraTarget"], bpy.data.objects["Key"]
    STRIPS = {"Slash1": (0, 4, 6, 8, 9, 11, 14, 21), "Slash2": (0, 3, 5, 7, 8, 10, 13, 21),
              "Finisher": (0, 4, 7, 9, 10, 11, 13, 20), "Heavy_Charge": (0, 6, 12), "Heavy": (0, 4, 8, 10, 19, 29),
              "Dash": (0, 2, 4, 8, 14), "Lunge": (0, 3, 7, 12, 17, 26), "Aerial": (0, 4, 6, 8, 12, 17),
              "Plunge_Air": (0, 4, 6, 8, 12, 16), "Plunge_Land": (0, 2, 7, 11, 15, 23),
              "Parry": (0, 3, 5, 8, 16), "Parry_Deflect": (0, 2, 4, 10)}
    VIEWS = ((30, 8), (200, 50))  # (yaw, elevation): front three-quarter, and the game camera behind the player
    only = os.environ.get("ECHO_ONLY")
    w, h = 300, 400
    scene.render.resolution_x, scene.render.resolution_y = w, h
    cam.data.ortho_scale = 2.9
    target.location = (0, 0.2, 0.85)
    for name, frames in STRIPS.items():
        if only and name not in only.split(","):
            continue
        arm.animation_data.action = actions[name]
        sheet = np.ones((h * len(VIEWS), w * len(frames), 4), dtype=np.float32)
        for row, (yaw, pitch) in enumerate(VIEWS):
            a, e = math.radians(yaw), math.radians(pitch)
            cam.location = Vector(target.location) + 8 * Vector((math.cos(e) * math.sin(a), math.cos(e) * math.cos(a),
                                                                  math.sin(e)))
            sun.rotation_euler = (math.radians(50), 0, math.radians(-35) - a - math.pi)
            for col, f in enumerate(frames):
                scene.frame_set(f)
                path = os.path.join(out, "_frame.png")
                scene.render.filepath = path
                bpy.ops.render.render(write_still=True)
                img = bpy.data.images.load(path)
                px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
                alpha = px[..., 3:4]
                bg = np.array([0.86, 0.86, 0.84] if row == 0 else [0.78, 0.8, 0.84], dtype=np.float32)
                y0 = (len(VIEWS) - 1 - row) * h
                sheet[y0:y0 + h, col * w:(col + 1) * w, :3] = px[..., :3] * alpha + bg * (1 - alpha)
                bpy.data.images.remove(img)
        image = bpy.data.images.new(f"sheet_{name}", w * len(frames), h * len(VIEWS), alpha=False)
        image.pixels = sheet.ravel()
        image.filepath_raw = os.path.join(out, f"swing_{name}.png")
        image.file_format = "PNG"
        image.save()
    print(f"[Echo] swing previews in {out} after {time.time() - started:.1f}s")
