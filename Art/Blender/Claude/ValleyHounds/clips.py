"""The Hounds' movements: one set for both dogs. Run after build.py has written HoundDawn.blend and HoundDusk.blend.

blender -b --python-exit-code 1 -P clips.py [-- export] [preview <folder>] [only=Run,Walk] [check] [dog=dusk] [frames=0,4,8] [yaw=90]
export: bakes every clip into both .blend files, writes Hounds_Animations.fbx and contact.json, and checks feet and ground.
Without it only the named clips are made, to be looked at. Angles in degrees, frames at 30 a second, clips in place.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from houndkit import *
import foekit
from foekit import PARENT
import numpy as np

EXPORT = "export" in sys.argv
option = lambda name, default=None: next((a.split("=", 1)[1] for a in sys.argv if a.startswith(name + "=")), default)

LEGS = {k + q: (k, q, s) for k in "fb" for q, s in SIDES}
FORE_, HIND_ = ("fr", "fl"), ("br", "bl")
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0., arch=0., bend=0., twist=0., lay=0.,      # the body: nose up, tipped right, turned right; back humped, curled right, chest rolled; lay=1: rests on the ground
            neck=0., arc=0., nyaw=0., head=0., hyaw=0., hroll=0., jaw=0.,                          # neck and head: down, right, tipped right; arc bends the neck forward first
            ears=0., ear_r=0., ear_l=0., tail=0., tcurl=0., twag=0., troll=0., wind=.24, wave=5., swing=6., clock=0.,    # ears back; tail up, curled up, to the right, turned over; wind: how the hair streams, wave: how it flutters
            splay=0., **{k + n: 0. for n in LEGS for k in ("fwd_", "up_", "out_", "paw_", "curl_", "air_", "sh_", "knee_")})   # feet; paw: heel up; air=1 hangs from the body; sh: shoulder blade forward; knee: knee or elbow turned outward

def adopt(rig):
    """The skeleton again, from a file that was opened."""
    know(rig)
    for table in (foekit.REST, foekit.PARENT):
        table.clear()
    foekit.REST.update({b.name: b.matrix_local.copy() for b in rig.data.bones})
    foekit.PARENT.update({b.name: b.parent.name if b.parent else None for b in rig.data.bones})
    foekit._rig[:] = [rig]
    for key, end in (("painted", "_painted"), ("glow", "_echo"), ("heart", "_heart")):
        toonkit._m[key] = next(m for m in bpy.data.materials if m.name.endswith(end))

CHAIN = {}
for n, (k, q, s) in LEGS.items():
    a, b, c = (at_(FORE, j, s) for j in ("arm", "fore", "wrist")) if k == "f" else (at_(HIND, j, s) for j in ("thigh", "shank", "hock"))
    CHAIN[n] = Chain(a, b, c, (0, -1, -.12) if k == "f" else (0, 1, .10))
BALL = {n: at_(FORE if k == "f" else HIND, "toe", s) for n, (k, q, s) in LEGS.items()}
HEEL = {n: at_(FORE, "wrist", s) if k == "f" else at_(HIND, "hock", s) for n, (k, q, s) in LEGS.items()}
BLADE = {q: at_(FORE, "blade", s) for q, s in SIDES}
TELL = []      # with "tell": every frame in which a leg is too short for its mark
CLOUD = {}     # a few outermost points of every bone, to lay the body on the ground

def is_hair(body):
    a = body.data.attributes["hair"]
    out = np.empty(len(body.data.vertices), "f")
    a.data.foreach_get("value", out)
    return out > .5

def cloud(*bodies):
    """Hair counts for the bones that swing; the others may press theirs flat."""
    CLOUD.clear()
    ways = [V((cos(k * 2.39996) * math.sqrt(1 - h * h), sin(k * 2.39996) * math.sqrt(1 - h * h), h)) for k in range(70) for h in (1 - (2 * k + 1) / 70,)]
    held = {}
    for body in bodies:
        for v, hair in zip(body.data.vertices, is_hair(body)):
            g = max(v.groups, key=lambda g: g.weight)
            bone = body.vertex_groups[g.group].name
            if bone in SWINGING or not hair:
                held.setdefault(bone, []).append(v.co)
    for bone, points in held.items():
        points = [p - Z * .02 for p in points] if bone.startswith("breech") else points      # half of it hangs on the thigh
        CLOUD[bone] = [V(p) for p in {tuple(max(points, key=lambda p: p.dot(w))) for w in ways}]

exec(compile((ROOT / "swing.py").read_text(encoding="utf-8"), "swing.py", "exec"))

def pose(p, dz=0.):
    d = {"root": Matrix()}
    d["body"] = P = move((p["x"], p["y"], p["z"] + dz)) @ turn(HUB, -p["yaw"], "Z") @ turn(HUB, p["pitch"], "X") @ turn(HUB, p["roll"], "Y")
    d["chest"] = C = P @ turn(FRONT, -p["bend"] * .5, "Z") @ turn(FRONT, -p["arch"] * .5, "X") @ turn(FRONT, p["twist"], "Y")
    d["rump"] = R = P @ turn(WAIST, p["bend"] * .5, "Z") @ turn(WAIST, p["arch"] * .5, "X")
    d["heart"] = C
    d["neck_1"] = C @ turn(NECK, -p["nyaw"] * .5, "Z") @ turn(NECK, -p["neck"] * .55 - p["arc"], "X")
    d["neck_2"] = d["neck_1"] @ turn(MID, -p["nyaw"] * .5, "Z") @ turn(MID, -p["neck"] * .45 + p["arc"], "X")
    d["head"] = H = d["neck_2"] @ turn(SKULL, -p["hyaw"], "Z") @ turn(SKULL, -p["head"], "X") @ turn(SKULL, p["hroll"], "Y")
    d["jaw"] = H @ turn(JAW, -p["jaw"], "X")
    # Where the tail is wanted; swing.py lets it and all the hair follow. The pear hangs from the neck.
    up = R @ turn(TAIL_[0], p["troll"], TAIL_[1] - TAIL_[0])
    for i in range(5):
        up = d[f"tail_{i + 1}"] = up @ turn(TAIL_[i], -p["tail"] * (1, .55, .35, .25, .15)[i] - p["tcurl"] * (0, .6, .9, 1., 1.)[i], "X") @ turn(TAIL_[i], p["twag"] * (.7, .8, .9, 1., 1.)[i], "Z")
    a = radians(p["clock"])
    d["tag"] = move(d["neck_1"] @ TAG) @ Matrix.Rotation(radians(-p["yaw"]), 4, "Z") @ Matrix.Rotation(radians(p["swing"] * sin(a)), 4, "X") @ Matrix.Rotation(radians(p["swing"] * .7 * cos(a)), 4, "Y") @ move(-TAG)
    d["shards"] = move((p["x"], p["y"], (p["z"] + dz) * .7 + .035 * sin(a))) @ turn(HUB, -p["yaw"] + 9 * sin(a + 1), "Z")
    for n, (k, q, s) in LEGS.items():
        body, air = C if k == "f" else R, p["air_" + n]
        stood = BALL[n] + V((s * (p["splay"] + p["out_" + n]), p["fwd_" + n], p["up_" + n]))
        ball = stood.lerp(body @ stood, air)
        level = Matrix.Identity(3).to_quaternion().slerp(body.to_3x3().to_quaternion(), air).to_matrix().to_4x4() @ Matrix.Rotation(radians(-p["paw_" + n]), 4, "X")
        # The toes keep flat while the heel comes up; claws and pads stay above the ground.
        toe, foot = f"toe_{k}_{q}", ("wrist_" if k == "f" else "hock_") + q
        ground = (1 - soft(ramp(p["up_" + n], 0, .07))) * (1 - air)
        bend = p["paw_" + n] * ground - p["curl_" + n]
        if air < 1:
            low = lambda m, bone: min((m @ q_).z for q_ in CLOUD.get(bone, (V((0, 0, 1)),)))
            placed = move(ball) @ level @ move(-BALL[n])
            if air == 0 and low(placed @ turn(BALL[n], bend, "X"), toe) < 0:
                a0, b0 = bend, bend + 100
                top = max((low(placed @ turn(BALL[n], bend + 4 * j, "X"), toe), -j) for j in range(26))
                b0 = bend - 4 * top[1]
                for _ in range(10):
                    c0 = (a0 + b0) / 2
                    a0, b0 = (c0, b0) if low(placed @ turn(BALL[n], c0, "X"), toe) < min(0, top[0]) else (a0, c0)
                bend = b0
            under_ = min(low(placed @ turn(BALL[n], bend, "X"), toe), low(placed, foot))
            ball = ball + V((0, 0, max(0, -under_)))
        heel = ball + level.to_3x3() @ (HEEL[n] - BALL[n])
        if k == "f":
            to = (body.inverted() @ ball).y - BALL[n].y
            body = d["blade_" + q] = body @ turn(BLADE[q], max(-20, min(26, to * 46)) + p["sh_" + n], "X")
        a_, b_, end = CHAIN[n].solve(body.inverted() @ heel)
        if p["knee_" + n]:
            hip = at_(FORE, "arm", s) if k == "f" else at_(HIND, "thigh", s)
            out = move(hip) @ Matrix.Rotation(radians(-s * p["knee_" + n]) * (1 if k == "b" else -1), 4, (end - hip).normalized()) @ move(-hip)
            a_, b_ = out @ a_, out @ b_
        high = ("arm_", "fore_") if k == "f" else ("thigh_", "shank_")
        d[high[0] + q], d[high[1] + q] = body @ a_, body @ b_
        end = body @ end
        if air == 0 and TELL and (end - heel).length > .012:
            print("SHORT", TELL[-1], n, round((end - heel).length, 3), "on the ground" if p["up_" + n] == 0 else "")
        if air == 0:
            fault("foot off its mark" if p["up_" + n] == 0 else "foot short in the air", (end - heel).length)
        d[foot] = move(end) @ level @ move(-HEEL[n])
        d[toe] = d[foot] @ turn(BALL[n], bend, "X")
    return d

def solve(p):
    d = pose(p)
    if p["lay"] > 0:
        dz, kept = 0., dict(FAULTS)
        for again in range(6):
            low = min((d[bone] @ q).z for bone, points in CLOUD.items() if bone not in SWINGING and bone != "tag" for q in points)
            if abs(low) < .001 or (again and low > 0):
                break
            dz -= low * (p["lay"] if low > 0 else 1.05)
            d = pose(p, dz)
        # A lying dog's legs need not reach a mark.
        FAULTS.clear()
        FAULTS.update(kept)
    return d

every = lambda k, v, legs=LEGS: {k + n: v for n in legs}
both = lambda *parts: {k: sum(p.get(k, 0) for p in parts) for k in set().union(*parts)}
wanted = option("only")
wanted = wanted.split(",") if wanted else None
MADE, LOOPS, CONTACT = [], {}, {}
def make(name, *keys, also=None, beat=9., loop=False, contact=None, raised=None):
    """beat: degrees the hair's wave goes on in each frame. A loop's wave goes round a whole number of times. raised: how high the game carries it."""
    n = keys[-1][0]
    if loop:
        beat = 360 * max(1, round(beat * n / 360)) / n
    CONTACT[name] = dict(frames=n, loop=loop, **(contact or {}))
    if wanted and name not in wanted:
        return
    MADE.append(act_of(name, BASE, solve, keys, lambda f: (TELL.append(f"{name} {f}") if "tell" in sys.argv else None) or both({"clock": beat * f}, also(f) if also else {}), loop, raised))

# ---- gaits -----------------------------------------------------------------------------------------------------------------------
def slow_gait(speed, loop, stand_, late, lift, fold, middle=0.):
    """Feet that stand still on ground passing by: speed in metres a second (negative: backwards), stand_ frames of each loop on the ground."""
    step_ = speed / 30
    def feet(f):
        out = {}
        for n in LEGS:
            t = (f - late[n] * loop) % loop
            u = max(0, (t - stand_) / (loop - stand_))
            far = step_ * stand_
            k = t / stand_ if t < stand_ else 0
            out["fwd_" + n] = middle + (far / 2 - step_ * t if t <= stand_ else far * (EASE["inout"](u) - .5))
            out["up_" + n] = lift * sin(pi * u) ** 1.2
            heel = 30 * soft(ramp(k, .62, 1)) if t <= stand_ else 0
            out["paw_" + n] = heel if t <= stand_ else (30 + (fold - 30) * sin(pi * min(1, u * 1.3) * .5)) * (1 - soft(ramp(u, .45, 1))) if n[0] == "f" else (30 + (fold * .55 - 30) * sin(pi * min(1, u * 1.3) * .5)) * (1 - soft(ramp(u, .45, 1)))
            out["curl_" + n] = 24 * sin(pi * u)
        return out
    return feet

WALK, RUN, SPEED = 30, 15, 11.
STEP = SPEED / 30
# When each foot comes down and how long it carries, in frames; where it comes down and how high it is carried through the air.
FALL = dict(bl=(0., 3.0, .76, .34), br=(1.6, 3.0, .76, .34), fr=(6.9, 2.7, .455, .46), fl=(8.5, 2.7, .455, .46))
walk_feet = slow_gait(1.5, WALK, 19, dict(bl=0, fl=.25, br=.5, fr=.75), .15, 62)

def gallop_feet(f):
    out = {}
    for n, (down, carry, a, high) in FALL.items():
        t = (f - down) % RUN
        fore = n[0] == "f"
        if t <= carry:
            k = t / carry
            out["fwd_" + n], out["up_" + n] = a - STEP * t, 0.
            out["paw_" + n] = (-6 + 58 * soft(ramp(k, .30, 1))) if fore else (-10 + 62 * soft(ramp(k, .22, 1)))
            continue
        u, b, long = (t - carry) / (RUN - carry), a - STEP * carry, RUN - carry
        m0, m1 = -STEP * long * (.20 if fore else .16), -STEP * long * (.44 if fore else .32)
        u2, u3 = u * u, u ** 3
        out["fwd_" + n] = (2 * u3 - 3 * u2 + 1) * b + (u3 - 2 * u2 + u) * m0 + (3 * u2 - 2 * u3) * a + (u3 - u2) * m1
        out["up_" + n] = high * sin(pi * u ** .82) ** 1.15 + (.05 if fore else .0) * sin(pi * u)
        if fore:
            # Off the toes, then the paw folds right up under the forearm and opens again before it reaches.
            out["paw_" + n] = 52 + 78 * sin(pi * min(1, u / .62) * .5) if u < .42 else (52 + 78 * sin(pi * .42 / .62 * .5)) * (1 - soft(ramp(u, .42, .90))) - 6 * ramp(u, .8, 1)
            out["curl_" + n] = 30 * sin(pi * u)
        else:
            out["paw_" + n] = 52 + 26 * sin(pi * min(1, u / .5) * .5) if u < .30 else (52 + 26 * sin(pi * .30 / .5 * .5)) * (1 - soft(ramp(u, .30, .92))) - 10 * ramp(u, .8, 1)
            out["curl_" + n] = 34 * sin(pi * u)
    return out

def gallop(f, low=0.):
    """Two flights in every stride: one stretched (frame 5.6), one gathered (13.2). The back opens and closes with them."""
    w = 2 * pi / RUN
    arch = 6 + 29 * cos(w * (f - 13.2))
    pitch = 5.5 * cos(w * (f - 2.2))
    rise = .042 * cos(2 * w * (f - 5.7))
    fore = pitch - arch * .5
    return {**gallop_feet(f), "z": rise, "y": .030 * sin(w * (f - 9.)), "pitch": pitch, "arch": arch, "roll": 2.2 * sin(w * (f - 1.)), "twist": 2. * sin(w * (f - 8.)),
            "neck": .74 * fore + 5 * cos(w * (f - 13.6)), "head": .20 * fore - 3 * cos(w * (f - 12.4)), "ears": 9 * cos(2 * w * (f - 7.4)), "tail": -.45 * (pitch + arch * .5) + 4 * sin(w * (f - 4)), "tcurl": 5 * cos(w * (f - 8.5)), "twag": 5 * sin(w * f)}

def walk(f):
    a = 2 * pi * f / WALK
    return {**walk_feet(f), "z": .012 * cos(2 * a - .5), "roll": 1.6 * sin(a), "yaw": 1.2 * sin(a + .6), "bend": 5 * sin(a + .3), "twist": -2 * sin(a), "neck": 3.5 * cos(2 * a - 1.), "head": -3 * cos(2 * a - 1.6), "nyaw": -2 * sin(a), "tail": 4 * sin(2 * a), "twag": 11 * sin(a), "ears": 3 * cos(2 * a)}

# ---- stances ------------------------------------------------------------------------------------------------------------------------
STAND = dict(BASE, z=-.028, neck=10., head=2., tail=2., tcurl=6., splay=.01, fwd_fr=.03, fwd_fl=-.03, fwd_br=-.05, fwd_bl=.05)
RUNNING = dict(z=-.145, neck=34., arc=4., head=-12., ears=34., tail=26., tcurl=-9., wind=1., wave=11., swing=20.)
HERDING = dict(z=-.205, neck=84., arc=8., head=-44., ears=78., tail=22., tcurl=-8., wind=1., wave=12., swing=20., splay=.03, pitch=-1.)
# On its belly: elbows under the chest, forearms and pasterns along the ground, hocks beside the belly.
BELLY = dict(BASE, z=-.80, lay=1., pitch=9., arch=9., splay=.05, **every("fwd_", .47, FORE_), **every("paw_", -62., FORE_), **every("sh_", -6., FORE_), **every("up_", -.024, FORE_), **every("fwd_", .33, HIND_), **every("paw_", -78., HIND_), **every("out_", .09, HIND_), **every("knee_", 26., HIND_), tail=-2., tcurl=2., troll=78., wind=.06, wave=3.)
ASLEEP = dict(BELLY, neck=104., arc=9., head=-93., ears=22., tail=-4., tcurl=4., **every("out_", -.065, FORE_))
SITTING = dict(BASE, y=.02, z=-.475, pitch=45., arch=20., neck=34., head=14., splay=.0, **every("fwd_", .50, HIND_), **every("paw_", -76., HIND_), **every("out_", .12, HIND_), **every("knee_", 40., HIND_), **every("fwd_", .02, FORE_), tail=8., tcurl=10.)
# On its left side, right flank up.
FALLEN = dict(BASE, z=-1.0, lay=1., roll=-86., arch=34., twist=0., neck=66., head=-6., nyaw=-21., hyaw=8., hroll=0., ears=34., **every("air_", 1.),     # curled up: with its legs out it looks like a running dog from the game's camera
              fwd_fr=.10, up_fr=.50, out_fr=-.20, paw_fr=104., fwd_fl=.02, up_fl=.44, out_fl=.08, paw_fl=96., fwd_br=.34, up_br=.24, out_br=-.20, paw_br=20., fwd_bl=.46, up_bl=.20, out_bl=.08, paw_bl=12., tail=-26., tcurl=-22., twag=-6., wind=0., wave=2., swing=1.)

def breathe(f, n=60, size=1.):
    a = 2 * pi * f / n
    return {"z": .006 * size * cos(a), "arch": 1.2 * size * sin(a), "neck": 1.8 * size * sin(a - .6), "tail": 3 * size * sin(a - .4)}
flick = lambda f, at, n: sin(pi * (f - at) / n) ** 2 if at <= f <= at + n else 0
def shake(f, start_, stop, size=16):
    k = max(0, sin(pi * (f - start_) / (stop - start_))) if start_ <= f <= stop else 0
    return {"hroll": size * sin((f - start_) * 1.5) * k, "ears": 24 * k * sin((f - start_) * 1.5 + 1.), "twist": size * .35 * sin((f - start_) * 1.5 - .8) * k, "swing": 40 * k, "wave": 14 * k}

exec(compile((ROOT / "takes.py").read_text(encoding="utf-8"), "takes.py", "exec"))

# ---- bake, check, write -----------------------------------------------------------------------------------------------------------------
def carried(rig, name="Run", speed=SPEED):
    """A foot that carries weight must not slide on ground that passes by at this speed."""
    act = next(a for a in MADE if a.name == name)
    rig.animation_data.action = act
    n, worst = int(act.frame_range[1] - act.frame_range[0]), 0.
    track = {}
    for f in range(n + 1):
        bpy.context.scene.frame_set(f + 1)
        for k, q in (("f", "r"), ("f", "l"), ("b", "r"), ("b", "l")):
            b = rig.pose.bones[f"toe_{k}_{q}"]
            track.setdefault(k + q, []).append((b.matrix @ b.bone.matrix_local.inverted() @ BALL[k + q]).copy())
    for leg, line in track.items():
        for f, (a, b) in enumerate(zip(line, line[1:])):
            if a.z < .052 and b.z < .052:
                worst = max(worst, abs((b.y - a.y) + speed / 30), abs(b.x - a.x))
    print("SLIDE", name, "largest slip of a carrying foot in one frame", round(worst, 4), "m")

def shape(body):
    ev = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    co = np.empty(len(me.vertices) * 3, "f")
    me.vertices.foreach_get("co", co)
    ev.to_mesh_clear()
    return co.reshape(-1, 3)

HEADS = ("head", "jaw", "neck_1", "neck_2")
def ground_check(rig, pieces):
    """How low every clip gets, how high the back of the one that lies flat is, and whether hair hangs over the light."""
    body = pieces[0]
    names_ = lambda o: np.array([o.vertex_groups[max(v.groups, key=lambda g: g.weight).group].name for v in o.data.vertices])
    parts = [(o, names_(o), is_hair(o)) for o in pieces]
    limbs = [k + q for k in ("arm_", "fore_", "wrist_", "thigh_", "shank_", "hock_") for q in "rl"]      # a leg that swings past takes its own hair along
    sunk, chest_ = [], rig.pose.bones["chest"]
    for act in MADE:
        rig.animation_data.action = act
        low, soft_, over = [], [], []
        for f in range(int(act.frame_range[1])):
            bpy.context.scene.frame_set(f + 1)
            back_ = np.array((chest_.matrix @ chest_.bone.matrix_local.inverted()).inverted())
            for o, held, hair in parts:
                co = shape(o)
                z = co[:, 2] + (leap_height(f) if act.name == "LeapOff" else 0)
                i = int(np.where(hair, 9, z).argmin())
                if o is body:
                    low.append((round(float(z[i]), 3), f, held[i]))
                    if act.name == "FlatHold" and f == 0:
                        back = ~hair & np.isin(held, ("body", "rump", "chest"))
                        print("BACK", {str(y): round(float(co[back & (abs(co[:, 1] - y) < .06), 2].max(initial=0)), 3) for y in (-.7, -.6, -.5, -.4, -.3, -.2, -.1, 0.)})
                swings = hair & np.isin(held, list(SWINGING))
                i = int(np.where(swings, z, 9).argmin())
                soft_.append((round(float(z[i]), 3), f, held[i]))
                q = co @ back_[:3, :3].T + back_[:3, 3]
                window = hair & ~np.isin(held, limbs) & (q[:, 1] > -.18) & (q[:, 1] < .17) & (q[:, 2] > 1.02) & (q[:, 2] < 1.36) & (abs(q[:, 0]) > .15)
                if window.any():
                    over.append((int(window.sum()), f, *sorted(set(held[window]))))
        print("LOWEST", act.name, *min(low), "| hair", *min(soft_), "| over the light", *(max(over) if over else ("nothing",)))
        sunk += [act.name] * (min(low)[0] < -.012 or min(soft_)[0] < -.03)
    assert not sunk, sunk

def bake(name):
    bpy.ops.wm.open_mainfile(filepath=str(ROOT / f"{name}.blend"))
    bpy.context.scene.render.fps = 30
    for a in list(bpy.data.actions):
        bpy.data.actions.remove(a)
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    adopt(rig)
    pieces = [bpy.data.objects[name + k] for k in ("Body", "Flame") if name + k in bpy.data.objects]
    cloud(*pieces)
    MADE.clear()
    takes()
    return rig, pieces

if EXPORT:
    for name in ("HoundDawn", "HoundDusk"):
        rig, pieces = bake(name)
        for clip_, speed in (("Walk", 1.5), ("Run", SPEED), ("RunLow", SPEED), ("Bite", SPEED), ("Creep", CREEP_SPEED), ("Tug", TUG_SPEED)):
            carried(rig, clip_, speed)
        ground_check(rig, pieces)
        rig.animation_data.action = None
        rest(rig)
        if name == "HoundDawn":
            export(ROOT / "Hounds_Animations.fbx", rig, [], True)
        rig.animation_data.action = MADE[2]
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / f"{name}.blend"), compress=True)
        reach_of(rig)
    (ROOT / "contact.json").write_text(json.dumps(RESULT(), indent=1) + "\n", encoding="utf-8")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = 30
    bpy.ops.import_scene.fbx(filepath=str(ROOT / "Hounds_Animations.fbx"))
    found = {a.name.split("|")[-1]: round(a.frame_range[1] - a.frame_range[0]) for a in bpy.data.actions}
    print("REIMPORT", len(found), found)
    assert set(found) == set(CONTACT), set(CONTACT) ^ set(found)
elif PREVIEW:
    dog = "HoundDusk" if option("dog") == "dusk" else "HoundDawn"
    rig, pieces = bake(dog)
    size = (460, 340) if "small" in sys.argv else (640, 480)
    if "check" in sys.argv:
        ground_check(rig, pieces)
    view = Look(rig, pieces[:1], size, colours=colours_of(dog))
    yaw, scale, lift, at = float(option("yaw", 90)), float(option("scale", 3.5)), float(option("lift", .10)), float(option("at", .75))
    for act in MADE:
        n = int(act.frame_range[1] - act.frame_range[0])
        frames = [int(x) for x in option("frames").split(",")] if option("frames") else [round(i * n / 7) for i in range(8)]
        for f in frames:
            if f <= n:
                view.pose(act.name, f + 1)
                view.shot(f"c_{act.name}_{f:03d}", yaw, (0, -.05, at), scale, lift)
