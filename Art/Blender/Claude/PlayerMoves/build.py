"""What the players do between the blows: standing, jumping, landing, falling, getting up, helping up, and what only the arms do.

blender -b --factory-startup --python build.py
Writes Assets/Echo/Art/Characters/EchoGuard/EchoGuard_Moves.fbx; CharacterBuilder takes its clips over those of the same name elsewhere.
Clips named _Loop end where they begin. The arms' clips (Call, Drink, Carry_Loop, Lantern_Loop) are played from the middle of the back upwards only.
"""
import math, sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE))
import bpy
from figure import Figure, fresh, load

CHARS = HERE.parents[3] / "Assets/Echo/Art/Characters/EchoGuard"
fresh()
arm = next(o for o in load(CHARS / "EchoGuard_Animations.fbx") if o.type == "ARMATURE")
clips = {a.name.split("|")[-1]: a for a in bpy.data.actions}
fig = Figure(arm)
fallen = fig.sample(clips["Death01"], -1)
running = fig.sample(clips["Jog_Fwd_Loop"], 0)
fig.start(fig.sample(clips["Guard_Idle"], 0))
turn = math.tau


# ---- Standing

def breathing(t):
    """On guard: deep, slow breaths, the weight going from foot to foot, the point of the sword never quite still."""
    a = turn * t / 2.8
    full, sway = 0.5 - 0.5 * math.cos(a), math.sin(a)
    return dict(hips=(0.014 * sway, 0, -0.022 + 0.02 * full), lean=(2 - 2 * full, 0, 2 * sway), chest=(5 - 13 * full, 2 * sway, 2 * sway), head=(-3 + 8 * full, 0, -3 * sway),
                hand_l=(-0.30 - 0.025 * full, 0.05, 0.90 + 0.045 * full), hand_r=(0.375 + 0.02 * full, 0.06, 0.925 + 0.05 * full),
                blade=(0.51 + 0.06 * sway, 0.79, -0.36 + 0.12 * full))


fig.clip("Breathe_Loop", 2.8, breathing)

shoulder = dict(hand_r=(0.31, 0.10, 1.13), elbow_r=(0.9, 0.1, -0.7), blade=(0.12, -0.74, 0.6), hand_l=(-0.33, -0.02, 0.86), hips=(-0.045, 0.02, 0.022), lean=(-3, -3, 0), chest=(-4, 4, 0))
fig.clip("Rest_Loop", 7.0, [
    (0.0, dict(shoulder, head=(0, 0, 0))),
    (0.9, dict(head=(-2, 0, 48), chest=(-5, 4, 12))),
    (1.9, dict(head=(2, 0, 52), chest=(-8, 4, 13), hand_r=(0.31, 0.10, 1.15))),
    (2.8, dict(hips=(0.05, 0.0, 0.018), lean=(-3, 3, 0), chest=(-3, -4, 0), head=(4, 0, 0), hand_r=(0.32, 0.10, 1.11), blade=(0.12, -0.74, 0.6))),
    (3.6, dict(head=(0, 0, -46), chest=(-5, -4, -12), hand_r=(0.32, 0.08, 1.13))),
    (4.5, dict(head=(3, 0, -50), chest=(-8, -4, -13))),
    # The sword is bounced on the shoulder.
    (5.2, dict(head=(8, -8, -6), chest=(2, 0, 0), hand_r=(0.31, 0.12, 1.08), blade=(0.12, -0.74, 0.6))),
    (5.45, dict(chest=(-9, 0, 0), hand_r=(0.31, 0.16, 1.25), blade=(0.08, -0.55, 0.85), hips=(0.01, 0.0, 0.03))),
    (5.75, dict(chest=(-2, 2, 0), hand_r=(0.31, 0.10, 1.10), blade=(0.12, -0.76, 0.56), head=(2, 4, 0), hips=(-0.03, 0.01, 0.01))),
    (7.0, dict(shoulder, head=(0, 0, 0))),
])


# ---- In the air and down again

def air(pose, flutter):
    def at(t):
        s = math.sin(turn * t / 0.6) * flutter
        moved = dict(pose)
        for part in ("hand_l", "hand_r", "foot_l", "foot_r"):
            x, y, z = moved[part]
            sign = 1 if part.startswith("hand") else -1
            moved[part] = (x, y + 0.4 * s, z + sign * s)
        return moved
    return at


# Off the ground: one long line from the toes of the back leg to the raised hand.
fig.clip("Air_Rise_Loop", 0.6, air(dict(hips=(0, 0.02, 0.07), lean=(8, 0, 0), chest=(-12, 0, -14), head=(-10, 0, 10),
                                        foot_l=(-0.12, -0.34, 0.20), toes_l=(0, 62), foot_r=(0.13, 0.20, 0.46), toes_r=(0, 20), knee_r=(0.1, 1, 0.5),
                                        hand_l=(-0.42, 0.16, 1.50), elbow_l=(-1, -0.2, -0.3), hand_r=(0.44, -0.22, 0.98), blade=(0.35, -0.85, -0.38)), 0.012))
fig.clip("Air_Top_Loop", 0.6, air(dict(hips=(0, 0, 0.09), lean=(14, 0, 0), chest=(8, 0, -6), head=(-10, 0, 4),
                                       foot_l=(-0.17, -0.20, 0.42), toes_l=(0, 50), foot_r=(0.16, 0.10, 0.50), toes_r=(0, 25), knee_l=(-0.4, 1, 0.3), knee_r=(0.3, 1, 0.5),
                                       hand_l=(-0.53, 0.14, 1.28), elbow_l=(-0.6, -0.5, 0.3), hand_r=(0.52, 0.02, 1.16), blade=(0.8, -0.3, 0.42)), 0.018))
fig.clip("Air_Fall_Loop", 0.6, air(dict(hips=(0, 0, 0.05), lean=(10, 0, 0), chest=(8, 0, 6), head=(12, 0, 0),
                                        foot_l=(-0.17, 0.20, 0.17), toes_l=(0, 12), foot_r=(0.17, -0.14, 0.13), toes_r=(0, 40),
                                        hand_l=(-0.50, -0.02, 1.48), elbow_l=(-1, -0.5, 0.2), hand_r=(0.48, -0.10, 1.44), elbow_r=(1, -0.4, 0.1), blade=(0.45, -0.5, 0.74)), 0.02))

fig.clip("Land", 0.33, [
    (0.0, dict(hips=(0, 0, -0.10), lean=(14, 0, 0), chest=(10, 0, 0), head=(4, 0, 0), foot_l=(-0.20, 0.10, 0.085), foot_r=(0.21, -0.16, 0.085),
               hand_l=(-0.46, 0.10, 1.05), hand_r=(0.52, -0.05, 1.08), blade=(0.6, -0.55, 0.4))),
    (0.07, dict(hips=(0, -0.03, -0.33), lean=(26, 0, 0), chest=(20, 0, -8), head=(-26, 0, 6), foot_l=(-0.20, 0.10, 0.085), foot_r=(0.21, -0.16, 0.085),
                hand_l=(-0.30, 0.40, 0.42), hand_r=(0.52, -0.04, 0.66), blade=(0.72, -0.62, -0.12))),
    (0.15, dict(hips=(0, -0.02, -0.25), lean=(20, 0, 0), chest=(16, 0, -5), head=(-18, 0, 4), hand_l=(-0.32, 0.32, 0.56), hand_r=(0.48, 0.0, 0.76), blade=(0.7, -0.1, -0.2))),
    (0.33, dict(hips=(0, 0, -0.02), lean=(2, 0, 0), chest=(4, 0, 0), head=(-2, 0, 0), foot_l=(-0.152, 0.042, 0.085), foot_r=(0.162, -0.198, 0.085),
                hand_l=(-0.30, 0.05, 0.90), hand_r=(0.375, 0.06, 0.925), blade=(0.51, 0.79, -0.36))),
])

# Into the run: down on the right foot, deep, and through under the body. Ends where the run begins.
fig.clip("Land_Run", 0.2, [
    (0.0, dict(hips=(0, 0, -0.12), lean=(20, 0, 0), chest=(14, 0, 0), head=(-14, 0, 0), foot_r=(0.10, 0.26, 0.085), foot_l=(-0.13, -0.30, 0.30), toes_l=(0, 50),
               hand_l=(-0.45, 0.10, 1.05), hand_r=(0.42, 0.10, 1.05), blade=(0.2, -0.5, 0.84), raw=0.0)),
    (0.08, dict(hips=(0, 0.02, -0.24), lean=(27, 0, 0), chest=(20, 0, 0), head=(-24, 0, 0), foot_r=(0.10, -0.16, 0.18), toes_r=(0, 25), foot_l=(-0.12, 0.0, 0.24), toes_l=(0, 20),
                hand_l=(-0.34, 0.24, 0.72), hand_r=(0.38, 0.18, 0.80), blade=(-0.1, -0.3, 0.95), raw=0.0)),
    (0.2, dict(foot_r=(0.10, -0.60, 0.40), toes_r=(0, 60), foot_l=(-0.10, 0.38, 0.14), toes_l=(0, 0), raw=1.0)),
], raw=running)


# ---- Knocked down, and up again

lying = dict(hips=(0, 0.02, -0.63), lean=(-88, 0, 0), chest=(6, 0, 0), head=(16, 0, 0),
             foot_l=(-0.21, 0.46, 0.085), toes_l=(12, 0), knee_l=(-0.35, 0.1, 1), foot_r=(0.19, 0.76, 0.07), toes_r=(-28, -55), knee_r=(0.3, 0, 1),
             hand_l=(-0.52, -0.42, 0.09), elbow_l=(-1, 0.4, 0.2), hand_r=(0.50, -0.30, 0.10), elbow_r=(1, 0.4, 0.2), blade=(0.86, 0.5, 0.0), flat=(0, 0, 1))
fig.clip("Thrown", 0.5, [
    # Bent round the blow: hips back, arms and legs left behind.
    (0.0, dict(hips=(0, -0.05, 0.0), lean=(6, 0, 0), chest=(26, 0, 0), head=(24, 0, 0), foot_l=(-0.16, 0.12, 0.10), foot_r=(0.17, 0.0, 0.10),
               hand_l=(-0.32, 0.32, 1.12), hand_r=(0.38, 0.30, 1.10), blade=(0.5, 0.75, 0.42))),
    (0.10, dict(hips=(0, -0.06, -0.10), lean=(-36, 0, 0), chest=(14, 0, 0), head=(26, 0, 0), foot_l=(-0.18, 0.52, 0.40), toes_l=(0, -30), foot_r=(0.18, 0.46, 0.26), toes_r=(0, -20),
                hand_l=(-0.42, 0.24, 1.14), elbow_l=(-1, -0.2, 0), hand_r=(0.48, 0.20, 1.06), elbow_r=(1, -0.2, 0), blade=(0.55, 0.6, 0.58))),
    (0.22, dict(hips=(0, 0.0, -0.40), lean=(-70, 0, 0), chest=(4, 0, 0), head=(20, 0, 0), foot_l=(-0.20, 0.66, 0.52), toes_l=(0, -40), knee_l=(-0.3, 0.2, 1), foot_r=(0.19, 0.74, 0.38), toes_r=(0, -45), knee_r=(0.3, 0.2, 1),
                hand_l=(-0.56, -0.08, 0.72), hand_r=(0.58, -0.02, 0.62), blade=(0.7, 0.4, 0.6), flat=(-0.5, 0.2, 0.8))),
    # Down: the shoulders first, the legs still coming.
    (0.31, dict(lying, chest=(-6, 0, 0), head=(-4, 0, 0), foot_l=(-0.20, 0.60, 0.36), foot_r=(0.19, 0.74, 0.30), toes_r=(-10, -50), blade=(0.86, 0.5, 0.05))),
    (0.40, dict(lying, hips=(0, 0.02, -0.59), head=(18, 0, 0), foot_r=(0.19, 0.76, 0.12))),
    (0.5, lying),
])
fig.clip("Get_Up", 0.42, [
    (0.0, lying),
    # Up on the left hand, the feet drawn in.
    (0.12, dict(hips=(0.02, 0.0, -0.55), lean=(-34, 0, -12), chest=(34, 0, -8), head=(14, 0, 0), foot_l=(-0.19, 0.28, 0.085), toes_l=(6, 0), knee_l=(-0.3, 0.5, 1), foot_r=(0.20, 0.14, 0.085), toes_r=(-10, 0), knee_r=(0.4, 0.5, 1),
                hand_l=(-0.34, -0.26, 0.07), elbow_l=(-0.6, -1, 0.3), hand_r=(0.48, 0.16, 0.42), elbow_r=(1, -0.3, 0), blade=(0.8, 0.55, 0.1))),
    (0.24, dict(hips=(0, 0.02, -0.34), lean=(24, 0, 0), chest=(26, 0, 0), head=(-26, 0, 0), foot_l=(-0.17, 0.14, 0.085), toes_l=(0, 0), knee_l=(-0.2, 1, 0.2), foot_r=(0.18, -0.10, 0.085), toes_r=(0, 0), knee_r=(0.25, 1, 0.2),
                hand_l=(-0.34, 0.26, 0.46), elbow_l=(-0.7, -0.6, -0.4), hand_r=(0.46, 0.12, 0.66), elbow_r=(0.7, -0.6, -0.4), blade=(0.62, 0.75, -0.1), flat=(0.7, -0.6, 0.3))),
    (0.42, dict(hips=(0, 0, -0.02), lean=(2, 0, 0), chest=(4, 0, 0), head=(-2, 0, 0), foot_l=(-0.152, 0.042, 0.085), foot_r=(0.162, -0.198, 0.085),
                hand_l=(-0.30, 0.05, 0.90), hand_r=(0.375, 0.06, 0.925), blade=(0.51, 0.79, -0.36))),
])


# ---- A partner helps

# From where the death leaves them; played as far as the help has come, so every moment has to stand as a picture.
fig.clip("Raise", 2.0, [
    (0.0, dict(hips=(0, -0.52, -0.74), lean=(-90, 0, 0), chest=(0, 0, 0), head=(0, 0, 0), foot_l=(-0.236, 0.19, 0.06), foot_r=(0.17, 0.16, 0.06), toes_l=(10, -50), toes_r=(-30, -50),
               knee_l=(-0.2, 0, 1), knee_r=(0.2, 0, 1), hand_l=(-0.42, -0.98, 0.05), hand_r=(0.42, -1.0, 0.05), elbow_l=(-1, -0.3, 0), elbow_r=(1, -0.3, 0), blade=(0.3, 0.95, 0), flat=(0, 0, 1), raw=1.0)),
    (0.5, dict(hips=(0, -0.50, -0.65), lean=(-72, 0, -8), chest=(26, 0, 0), head=(30, 0, 0), foot_l=(-0.20, 0.06, 0.085), toes_l=(8, 0), knee_l=(-0.3, 0.3, 1), foot_r=(0.18, 0.20, 0.07), toes_r=(-20, -30),
               hand_l=(-0.40, -0.72, 0.06), elbow_l=(-0.8, -0.8, 0.2), hand_r=(0.46, -0.34, 0.12), blade=(0.6, 0.8, 0), raw=0.0)),
    # Sitting up.
    (1.0, dict(hips=(0, -0.42, -0.60), lean=(-26, 0, -6), chest=(30, 0, 0), head=(16, 0, 0), foot_l=(-0.19, -0.02, 0.085), toes_l=(6, 0), knee_l=(-0.3, 0.5, 1), foot_r=(0.19, 0.10, 0.085), toes_r=(-14, 0), knee_r=(0.35, 0.4, 1),
               hand_l=(-0.36, -0.58, 0.07), hand_r=(0.46, -0.10, 0.30), elbow_r=(1, -0.3, 0), blade=(0.62, 0.78, -0.1), flat=(0.3, -0.2, 1))),
    # On one knee, the sword for a stick.
    (1.55, dict(hips=(0, -0.20, -0.36), lean=(16, 0, 0), chest=(22, 0, 0), head=(-6, 0, 0), foot_l=(-0.18, 0.14, 0.085), toes_l=(0, 0), knee_l=(-0.2, 1, 0.3), foot_r=(0.18, -0.46, 0.21), toes_r=(0, 46), knee_r=(0.3, 1, -0.2),
                hand_l=(-0.20, 0.22, 0.62), elbow_l=(-0.7, -0.6, -0.4), hand_r=(0.40, 0.12, 0.74), blade=(0.4, 0.64, -0.5), flat=(0.7, -0.6, 0.3))),
    (2.0, dict(hips=(0, -0.05, -0.13), lean=(12, 0, 0), chest=(14, 0, 0), head=(-10, 0, 0), foot_l=(-0.152, 0.10, 0.085), foot_r=(0.162, -0.26, 0.10), toes_r=(0, 14),
               hand_l=(-0.28, 0.14, 0.78), hand_r=(0.39, 0.08, 0.86), blade=(0.46, 0.72, -0.45))),
], raw=fallen)


def helping(t):
    """On a knee, one hand on the fallen friend, the sword laid by."""
    a = turn * t / 1.6
    push = 0.5 - 0.5 * math.cos(a)
    return dict(hips=(0, -0.10 + 0.02 * push, -0.38 - 0.015 * push), lean=(18 + 3 * push, 0, 0), chest=(24 + 6 * push, 0, -14), head=(6 - 6 * push, 0, 8),
                foot_l=(-0.18, 0.22, 0.085), knee_l=(-0.2, 1, 0.3), foot_r=(0.17, -0.40, 0.21), toes_r=(0, 46), knee_r=(0.25, 1, -0.2),
                hand_l=(-0.06, 0.52, 0.40 - 0.05 * push), elbow_l=(-0.9, -0.3, 0.1), hand_r=(0.42, 0.16, 0.58), blade=(0.5, 0.78, -0.3))


fig.clip("Help_Loop", 1.6, helping)


# ---- Arms only

# The echo is called: the sword straight up for a moment, the other arm flung wide.
fig.clip("Call", 0.42, [
    (0.0, dict(hand_r=(0.40, 0.12, 0.96), blade=(0.3, 0.7, 0.3), chest=(8, 0, 6))),
    (0.12, dict(hand_r=(0.27, 0.16, 1.58), elbow_r=(1, 0.1, 0.1), blade=(0.32, 0.0, 0.95), chest=(-14, 0, 8), head=(-20, 0, 0), hand_l=(-0.56, 0.0, 1.38), elbow_l=(-0.4, -1, -0.4))),
    (0.27, dict(hand_r=(0.26, 0.15, 1.62), elbow_r=(1, 0.1, 0.1), blade=(0.34, -0.05, 0.94), chest=(-17, 0, 9), head=(-22, 0, 0), hand_l=(-0.57, -0.03, 1.42))),
    (0.42, dict(hand_r=(0.36, 0.14, 1.25), elbow_r=(0.8, -0.4, -0.4), blade=(0.25, 0.4, 0.9), chest=(-2, 0, 0), head=(-4, 0, 0), hand_l=(-0.36, 0.06, 0.95), elbow_l=(-0.7, -0.6, -0.4))),
])

drinking = dict(hand_l=(-0.05, 0.19, 1.43), elbow_l=(-1, 0.45, 0.25), chest=(-10, 0, -6), head=(-30, 0, 0), hand_r=(0.42, -0.02, 0.92), blade=(0.62, 0.55, -0.56))
fig.clip("Drink", 1.5, [
    (0.0, dict(hand_l=(-0.30, 0.16, 1.0), chest=(6, 0, 0), head=(10, 0, 0))),
    (0.2, drinking),
    (0.5, dict(drinking, head=(-36, 0, 0), chest=(-14, 0, -6), hand_l=(-0.04, 0.17, 1.46))),
    (0.7, dict(drinking, head=(-31, 0, 0), chest=(-11, 0, -6))),
    (0.95, dict(drinking, head=(-39, 0, 0), chest=(-16, 0, -6), hand_l=(-0.04, 0.15, 1.47))),
    (1.3, dict(drinking, head=(-40, 0, 0), chest=(-16, 0, -6), hand_l=(-0.04, 0.15, 1.47))),
    (1.5, dict(hand_l=(-0.32, 0.24, 1.22), elbow_l=(-1, 0.1, 0), chest=(0, 0, 0), head=(4, 0, 0))),
])


def carrying(t):
    s = math.sin(turn * t / 1.2)
    return dict(chest=(-9 + s, 0, 0), head=(4, 0, 0), hand_l=(-0.16, 0.40, 1.02 + 0.008 * s), elbow_l=(-0.7, -0.5, -0.6), hand_r=(0.17, 0.38, 1.0 + 0.008 * s), elbow_r=(0.7, -0.5, -0.6),
                blade=(0.62, -0.76, -0.2))


fig.clip("Carry_Loop", 1.2, carrying)


def lighting(t):
    s = math.sin(turn * t / 1.4)
    return dict(chest=(3, 0, -26), head=(-2, 0, 22), hand_l=(-0.32, 0.40, 1.44 + 0.012 * s), elbow_l=(-0.8, -0.2, -0.5), hand_r=(0.40, -0.06, 0.92), blade=(0.6, 0.46, -0.56))


fig.clip("Lantern_Loop", 1.4, lighting)

fig.export(CHARS / "EchoGuard_Moves.fbx")
