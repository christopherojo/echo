"""Claude's Spitter: the lotus gun of docs/gameplay/46-spitter.png, with its own skeleton and clips.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder>]
Four root legs under a brass hub carry a bowl of ceramic petals with a barrel through the front. To charge, the bowl
rears back, the petals fold open one after another and the barrel draws in; the shot slams it all back.
The lens and core are violet, not the sheet's red, to match the star it fires.
Writes Spitter.fbx, Spitter_Animations.fbx and Spitter.materials.json. The bone "muzzle" is where the laser leaves.
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from toonkit import *

ROOT = Path(__file__).resolve().parent
start("SP", "b070ff", 46)
CERAMIC, BRASS, STUD, WOOD = lin("dccbbc"), lin("b98d4e"), lin("d9b46e"), lin("6f5450")
CUP, TUBE, DARK = lin("6d3c3c"), lin("8a4a48"), lin("2c1f22")
brass = dict(bevel=.004, tone=(.70, 1.08), edge=.22, jitter=.04)

# ---- skeleton -----------------------------------------------------------------------------------------------------------
HUB, BOWL, BARREL, TIP = V((0, 0, .585)), V((0, 0, .665)), V((0, .30, .835)), V((0, .700, .835))
LEGS = {n: V((x, y, 0)).normalized() for n, x, y in (("fr", 1, 1), ("br", 1, -1), ("bl", -1, -1), ("fl", -1, 1))}
hip, knee, sole = (lambda d: d * .150 + V((0, 0, .60))), (lambda d: d * .515 + V((0, 0, .475))), (lambda d: d * .715 + V((0, 0, .03)))
# Petals: angle from the front, height, reach, width, base radius, whether it is one of the low outer ones.
PETALS = [(0, .50, .43, .240, 0), (62, .56, .47, .215, 0), (-62, .56, .47, .215, 0), (120, .62, .49, .225, 0), (-120, .62, .49, .225, 0), (180, .68, .46, .255, 0),
          (36, .34, .535, .190, 1), (-36, .34, .535, .190, 1), (91, .42, .575, .215, 1), (-91, .42, .575, .215, 1), (150, .46, .565, .210, 1), (-150, .46, .565, .210, 1)]
aim = lambda deg: V((sin(radians(deg)), cos(radians(deg)), 0))
hinge = lambda i: aim(PETALS[i][0]) * (.20 if PETALS[i][4] else .165) + V((0, 0, .70 if PETALS[i][4] else .74))

data = bpy.data.armatures.new("Armature")
rig = bpy.data.objects.new("Armature", data)
bpy.context.scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")
def bone(name, head, tail, parent=None):
    b = data.edit_bones.new(name)
    b.head, b.tail = head, tail
    if parent:
        b.parent = data.edit_bones[parent]
bone("root", V((0, 0, 0)), V((0, 0, .3)))
bone("pelvis", HUB, HUB + V((0, 0, .08)), "root")
bone("bowl", BOWL, BOWL + V((0, 0, .25)), "pelvis")
bone("head", BARREL, TIP, "bowl")
bone("muzzle", TIP, TIP + V((0, .1, 0)), "head")
for i in range(len(PETALS)):
    bone(f"petal_{i}", hinge(i), hinge(i) + V((0, 0, .2)), "bowl")
for n, d in LEGS.items():
    bone(f"leg_{n}_a", hip(d), knee(d), "pelvis")
    bone(f"leg_{n}_b", knee(d), sole(d), f"leg_{n}_a")
bpy.ops.object.mode_set(mode="OBJECT")
know(rig)

# ---- legs ---------------------------------------------------------------------------------------------------------------
for n, d in LEGS.items():
    a, b = f"leg_{n}_a", f"leg_{n}_b"
    side = V((-d.y, d.x, 0))
    bend = lambda p, d=d, a=a, b=b: mix({a: 1}, {b: 1}, ramp(p.dot(d) - p.z * .35, .28, .42))
    at = lambda r, z, d=d: d * r + V((0, 0, z))
    path = [at(.10, .585), at(.20, .605), at(.32, .600), at(.43, .560), at(.525, .480), at(.590, .380), at(.640, .270), at(.680, .150), at(.705, .06)]
    radii = [.068, .072, .078, .080, .082, .078, .074, .078, .090]
    tube(path, radii, lambda p: WOOD * (.92 + .5 * noise.noise(V((p.x * 16, p.y * 16, p.z * 5)))), bend, n=9, rough=.07, bevel=.006, tone=(.66, 1.12), jitter=.05)
    for k in range(5):
        # Root cords wound along the leg.
        t = 2 * pi * k / 5 + .5
        cord = []
        for i, (p, r) in enumerate(zip(path[1:], radii[1:])):
            q = path[min(i + 2, len(path) - 1)] - path[i]
            e = q.normalized()
            u = side.cross(e).normalized()
            cord.append(p + (side * cos(t + i * .16) + u * sin(t + i * .16)) * r * .90)
        tube(cord, [.013, .020, .022, .024, .022, .020, .022, .018], WOOD * (1.12 if k % 2 else .84), bend, n=5, bevel=0, tone=(.66, 1.12))
    for k in (-1, 0, 1):
        # Three blunt toes.
        out = (d + side * k * .62).normalized()
        c = at(.700, 0)
        hull([c + out * r + V((-out.y, out.x, 0)) * w + V((0, 0, z)) for r, w, z in ((-.03, .040, .0), (-.03, .040, .13), (.055, .040, .0), (.055, .036, .085), (.105, .026, .0), (.100, .022, .045)) for w in (-w, w)],
             WOOD * (.95 + .08 * k), only(b), bevel=.008, tone=(.66, 1.12))
    for (r, z), (r1, z1), w in (((.245, .605), (.33, .596), .098), ((.600, .360), (.638, .275), .094)):
        # Riveted brass bands.
        c, e = at(r, z), (at(r1, z1) - at(r, z)).normalized()
        band(c, e, w * .72, w, .030, BRASS, bend, 9, .2, **brass)
        u = side.cross(e).normalized()
        for q in range(5):
            t = pi * q / 4
            o = side * cos(t) + u * sin(t) * (1 if u.z > 0 else -1)
            stud(c + o * w * .97, o, .016, STUD, bend)

# ---- hub ----------------------------------------------------------------------------------------------------------------
band(HUB, (0, 0, 1), .10, .205, .056, BRASS, only("pelvis"), 12, .13, **brass)
band(HUB + V((0, 0, .062)), (0, 0, 1), .10, .185, .014, BRASS * .8, only("pelvis"), 12, .13, bevel=.002)
hull([HUB + V((cos(a) * r, sin(a) * r, z)) for r, z in ((.13, -.05), (.125, -.085), (.085, -.095)) for a in [2 * pi * k / 12 for k in range(12)]], BRASS * .72, only("pelvis"), bevel=.003)
hull([HUB + V((cos(a) * .15, sin(a) * .15, z)) for z in (-.05, .07) for a in [2 * pi * k / 10 for k in range(10)]], DARK, only("pelvis"), bevel=0)
for k in range(4):
    a = pi / 2 * k
    stud(HUB + V((cos(a) * .200, sin(a) * .200, 0)), (cos(a), sin(a), 0), .022, STUD, only("pelvis"))

# ---- bowl: dark cup, brass ring and glowing core --------------------------------------------------------------------------
bowl = only("bowl")
rings([oval((0, 0, z), r, r, 14) for z, r in ((.650, .120), (.685, .190), (.78, .262), (.92, .292), (1.055, .272))], CERAMIC * .62, bowl, caps=(True, False), bevel=.004, tone=(.6, 1.))
rings([oval((0, 0, z), r, r, 14) for z, r in ((1.040, .272), (1.092, .286), (1.105, .270), (1.096, .232), (1.040, .222))], BRASS, bowl, caps=(True, False), **brass)
rings([oval((0, 0, z), r, r, 14) for z, r in ((1.03, .235), (1.066, .226), (1.050, .13), (1.044, .055))], CUP, bowl, caps=(False, True), bevel=.003, tone=(.7, 1.1))
hull([V((cos(a) * r, sin(a) * r, z)) for r, z in ((.056, 1.040), (.050, 1.068), (.022, 1.082)) for a in [2 * pi * k / 8 for k in range(8)]], GLOW, bowl, bevel=0, mat="glow")
for k in range(7):
    # Light leaking along cracks in the cup.
    a = 2 * pi * k / 7 + random.uniform(-.2, .2)
    o, q = V((cos(a), sin(a), 0)), V((-sin(a), cos(a), 0))
    reach = random.uniform(.10, .165)
    hull([o * r + q * w + V((0, 0, 1.050 + .10 * (r - .05) + h)) for r, w in ((.045, .007), (reach, .0015)) for w in (-w, w) for h in (-.004, .007)], GLOW, bowl, bevel=0, mat="glow")

# ---- petals ---------------------------------------------------------------------------------------------------------------
def petal(i):
    deg, high, reach, wide, low = PETALS[i]
    out, side = aim(deg), V((cos(radians(deg)), -sin(radians(deg)), 0))
    root = hinge(i)
    profile = ((0., .34, 0.), (.16, .76, .52), (.36, 1.0, .82), (.62, 1.0, 1.), (.84, .76, 1.03), (1., .34, .99))
    grid = []
    for t, w, r in profile:
        row = []
        inner = out.dot(root)
        base = inner + (reach - inner) * r
        for u in (-1, -.52, 0, .52, 1):
            # A spoon: hollow across, with a raised rib down the outside.
            x = u * wide * w
            back = -abs(u) ** 1.7 * wide * (.52 if low else .46) * w + (.016 if u == 0 else 0)
            z = root.z - .03 + high * (t - abs(u) ** 1.4 * .13 * max(0, t - .5) * 2)
            n = (out * (1. - .5 * abs(u)) + side * u * .7 + V((0, 0, -.45 * (1 - t) + .15))).normalized()
            row.append((out * (base + back + random.uniform(-.004, .004)) + side * x + V((0, 0, z)), n))
        grid.append(row)
    sheet(grid, lambda p: CERAMIC * ((.90 if low else .98) + .10 * noise.noise(p * 5) - .22 * max(0, ramp(.86 - p.z, 0, .25))), only(f"petal_{i}"), .046, False,
          bevel=.007, tone=(.66, 1.06), edge=.12, jitter=.035)
for i in range(len(PETALS)):
    petal(i)
for deg, i in ((63, 6), (-63, 7), (120, 8), (-120, 9)):
    # Brass clips between the outer petals, each riding on one of them.
    o, q = aim(deg), V((cos(radians(deg)), -sin(radians(deg)), 0))
    c = o * .452 + V((0, 0, .900))
    hull([c + o * a + q * b + V((0, 0, z)) + o * z * .25 for a in (-.10, .016) for b in (-.030, .030) for z in (-.058, .058)], BRASS, only(f"petal_{i}"), **brass)

# ---- barrel ---------------------------------------------------------------------------------------------------------------
head, Y = only("head"), V((0, 1, 0))
C = lambda y: V((0, y, BARREL.z))
band(C(.470), Y, .070, .128, .052, BRASS, head, 10, .31, **brass)
band(C(.532), Y, .060, .112, .018, BRASS * .8, head, 10, .31, bevel=.003)
for s in (-1, 1):
    hull([V((s * x, y, BARREL.z + z)) for x in (.10, .205) for y in (.415, .500) for z in (-.042, .042)], BRASS * .92, head, **brass)
    stud(V((s * .165, .500, BARREL.z)), Y, .017, STUD, head)
rings([[C(y) + V((cos(a) * r, 0, sin(a) * r)) for a in [2 * pi * k / 10 + .31 for k in range(10)]] for y, r in ((.44, .085), (.535, .092), (.655, .096), (.690, .092), (.694, .066), (.655, .060))][::-1], TUBE, head, bevel=.004, tone=(.68, 1.10), edge=.14)
for k in range(5):
    a = 2 * pi * k / 5 + .31
    o = V((cos(a), 0, sin(a)))
    hull([C(y) + o * r + V((-sin(a), 0, cos(a))) * w for y in (.555, .675) for r in (.085, .100) for w in (-.009, .009)], TUBE * 1.28, head, bevel=.002)
band(C(.690), Y, .058, .083, .012, DARK * 1.4, head, 10, .31, bevel=.002)
hull([C(y) + V((cos(a) * r, 0, sin(a) * r)) for y, r in ((.655, .060), (.688, .050), (.704, .022)) for a in [2 * pi * k / 10 for k in range(10)]], GLOW, head, bevel=0, mat="glow")

# ---- clips ----------------------------------------------------------------------------------------------------------------
# A pose is a handful of numbers; every frame is baked, with the feet held on the ground by two-bone legs.
REST = {b.name: b.matrix_local.copy() for b in data.bones}
PARENT = {b.name: b.parent.name if b.parent else None for b in data.bones}
BASE = dict(x=0., y=0., z=0., pitch=0., roll=0., yaw=0.,       # the hub and all it carries
            lean=0., sway=0., twist=0., bow=0.,                  # the bowl on the hub: lean is back
            draw=0., droop=0.,                                   # the barrel along itself, and tipping down
            open=0., low=0., wave=0.,                            # inner and outer petals, degrees; wave ruffles them
            spread=0., **{k + n: 0. for n in LEGS for k in ("up_", "fwd_", "out_")})  # each foot
move = lambda v: Matrix.Translation(v)
def turn(c, deg, axis):
    return move(c) @ Matrix.Rotation(radians(deg), 4, axis) @ move(-c)

def solve(p, frame):
    d = {"root": Matrix()}
    d["pelvis"] = move(V((p["x"], p["y"], p["z"]))) @ turn(HUB, p["yaw"], "Z") @ turn(HUB, p["pitch"], "X") @ turn(HUB, p["roll"], "Y")
    d["bowl"] = d["pelvis"] @ move(V((0, 0, p["bow"]))) @ turn(BOWL, p["twist"], "Z") @ turn(BOWL, p["lean"], "X") @ turn(BOWL, p["sway"], "Y")
    d["head"] = d["bowl"] @ move(V((0, -p["draw"], 0))) @ turn(BARREL, -p["droop"], "X")
    d["muzzle"] = d["head"]
    for i, (deg, *_, low) in enumerate(PETALS):
        o = aim(deg)
        ruffle = p["wave"] * sin(frame * 2.1 + i * 2.4)
        # Folding outward is a turn about the petal's own sideways line.
        d[f"petal_{i}"] = d["bowl"] @ turn(hinge(i), -((p["low"] if low else p["open"]) + ruffle), V((cos(radians(deg)), -sin(radians(deg)), 0)))
    for n, o in LEGS.items():
        h, k, s = hip(o), knee(o), sole(o)
        side = V((-o.y, o.x, 0))
        hip_now = d["pelvis"] @ h
        goal = s + o * (p["spread"] + p["out_" + n]) + V((0, p["fwd_" + n], p["up_" + n]))
        a, b = (k - h).length, (s - k).length
        reach = goal - hip_now
        gap = min(reach.length, (a + b) * .999)
        e = reach.normalized()
        # The knee bends up and out.
        pole = (o * .8 + V((0, 0, 1))) - e * (o * .8 + V((0, 0, 1))).dot(e)
        pole.normalize()
        along = (a * a - b * b + gap * gap) / (2 * gap)
        knee_now = hip_now + e * along + pole * math.sqrt(max(0, a * a - along * along))
        def swing(from_, to_, at0, at1):
            return move(at1) @ (to_.normalized().rotation_difference(from_.normalized()).inverted().to_matrix().to_4x4()) @ move(-at0)
        d[f"leg_{n}_a"] = swing(k - h, knee_now - hip_now, h, hip_now)
        d[f"leg_{n}_b"] = swing(s - k, hip_now + e * gap - knee_now, k, knee_now)
    return d

EASE = {"inout": lambda t: t * t * (3 - 2 * t), "in": lambda t: t ** 2.6, "out": lambda t: 1 - (1 - t) ** 3,
        "spring": lambda t: 1 - math.exp(-5.5 * t) * cos(t * 9.5), "line": lambda t: t}

def clip(name, *keys):
    """keys: (frame, how it arrives, changes). Values carry over from one key to the next."""
    poses, now = [], dict(BASE)
    for f, how, changes in keys:
        assert set(changes) <= set(BASE), changes
        now = {**now, **changes}
        poses.append((f, how, now))
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = act
    for f in range(poses[-1][0] + 1):
        for (f0, _, a), (f1, how, b) in zip(poses, poses[1:]):
            if f <= f1:
                t = EASE[how]((f - f0) / (f1 - f0))
                p = {k: a[k] + (b[k] - a[k]) * t for k in a}
                break
        d = solve(p, f)
        for bone_ in rig.pose.bones:
            up = PARENT[bone_.name]
            r = REST[bone_.name]
            bone_.rotation_mode = "QUATERNION"
            bone_.matrix_basis = r.inverted() @ ((d[up].inverted() if up else Matrix()) @ d[bone_.name]) @ r
            for channel in ("location", "rotation_quaternion"):
                bone_.keyframe_insert(channel, frame=f + 1)
    # Neighbouring quaternions must not flip sign between frames.
    curves = {}
    for c in act.fcurves:
        for k in c.keyframe_points:
            k.interpolation = "LINEAR"
        if c.data_path.endswith("rotation_quaternion"):
            curves.setdefault(c.data_path, []).append(c)
    for four in curves.values():
        for i in range(1, len(four[0].keyframe_points)):
            if sum(c.keyframe_points[i].co.y * c.keyframe_points[i - 1].co.y for c in four) < 0:
                for c in four:
                    c.keyframe_points[i].co.y *= -1
    return act

CHARGED = dict(lean=21., bow=.045, z=-.050, y=-.085, pitch=5., open=30., low=36., draw=.120, droop=21., spread=.045)
def step(a, b, up=.12, reach=.13):
    """One diagonal pair in the air, the other pushing back."""
    out = {}
    for n in LEGS:
        lifted = n in a
        out["up_" + n], out["fwd_" + n] = (up if lifted else 0.), (0. if b is None else reach if n in b else -reach)
    return out
A, B = ("fr", "bl"), ("fl", "br")
CLIPS = [
    # Breathes: the bowl rides up and the petals ease open behind it, never all at once.
    clip("Idle", (0, "line", {}), (18, "inout", dict(bow=.022, z=-.012, lean=3., open=5., low=2., sway=1.5, draw=.012)), (26, "inout", dict(open=7., low=6., twist=2.)),
         (48, "inout", dict(BASE))),
    # A trot: diagonal pairs, the bowl swinging a beat behind the hub.
    clip("Move", (0, "line", dict(**step(A, A, .0), z=-.020, lean=-3., roll=2., sway=-3., twist=3.)), (3, "out", dict(**{**step(B, A), **{"fwd_" + n: 0. for n in LEGS}}, z=.028, lean=2., roll=0., open=3., low=6.)),
         (6, "in", dict(**step(A, B, .0), z=-.020, lean=-3., roll=-2., sway=3., twist=-3., open=0., low=0.)), (9, "out", dict(**{**step(A, A), **{"fwd_" + n: 0. for n in LEGS}}, z=.028, lean=2., roll=0., open=3., low=6.)),
         (12, "in", dict(**step(A, A, .0), z=-.020, lean=-3., roll=2., sway=-3., twist=3., open=0., low=0.))),
    # Charges for 0.7 s: a small dip, rears back while the petals fold open outside first, then everything strains and shakes.
    clip("Aim", (0, "line", {}), (3, "out", dict(z=-.035, lean=-7., open=-5., low=-4., draw=-.015, spread=.015)), (9, "inout", dict(z=-.040, y=-.050, lean=13., bow=.020, open=8., low=27., draw=.060, droop=13., pitch=3., spread=.035)),
         (15, "inout", dict(CHARGED, wave=.8)), (18, "inout", dict(open=33., low=38., wave=2.2, draw=.135)), (21, "in", dict(open=44., low=50., wave=3.2, lean=25., droop=25., z=-.070, draw=.150))),
    # Fires on frame 0: slams back onto its hind legs, petals snap shut on the recoil, then it rocks forward and settles.
    clip("Fire", (0, "line", dict(CHARGED, open=44., low=50., lean=25., droop=25., draw=.150, z=-.070)), (1, "line", dict(lean=2., droop=2., draw=-.075, open=58., low=62., y=.030, z=.015)),
         (4, "out", dict(lean=30., droop=6., draw=.170, y=-.190, z=-.010, pitch=13., open=-7., low=-6., bow=.03, **{"up_fr": .14, "up_fl": .11, "out_fr": .05, "out_fl": .04})),
         (9, "in", dict(lean=-13., droop=-5., draw=.030, y=-.045, z=-.080, pitch=-5., open=9., low=12., bow=-.015, **{"up_fr": 0., "up_fl": 0., "out_fr": .03, "out_fl": .03})),
         (18, "spring", dict(BASE))),
    # A cut lands: petals clap shut and the bowl is knocked over its back legs.
    clip("Stagger", (0, "line", {}), (2, "out", dict(lean=24., sway=9., twist=-14., pitch=8., y=-.09, z=-.03, open=-9., low=-9., droop=-14., draw=.05, up_fr=.10)), (6, "in", dict(lean=-9., sway=-4., twist=5., pitch=-3., y=-.03, z=-.045, open=6., low=9., droop=8., draw=0., up_fr=0.)),
         (13, "spring", dict(BASE))),
    clip("Stagger_Heavy", (0, "line", {}), (2, "out", dict(lean=36., sway=15., twist=-24., pitch=17., y=-.17, z=.02, open=-11., low=-11., droop=-22., draw=.08, up_fr=.24, up_fl=.17, out_fr=.05)),
         (7, "in", dict(lean=-17., sway=-8., twist=9., pitch=-7., y=-.05, z=-.12, open=16., low=22., droop=16., draw=0., up_fr=0., up_fl=0., spread=.05)), (16, "spring", dict(BASE))),
    # Dies: strains upright with every petal thrown wide, then the legs go and it drops on its hub and wilts.
    clip("Death", (0, "line", {}), (4, "out", dict(lean=26., bow=.06, z=.04, open=38., low=30., droop=-18., twist=10., wave=2.)), (9, "inout", dict(lean=20., sway=-7., wave=4., z=.02)),
         (15, "in", dict(z=-.400, lean=-15., sway=9., pitch=-4., roll=5., bow=0., open=52., low=38., droop=24., twist=16., spread=.10, wave=0.)), (19, "out", dict(z=-.345, lean=-9., open=66., low=44., droop=16.)),
         (24, "in", dict(z=-.400, lean=-18., sway=13., open=84., low=47., droop=30.)), (32, "out", dict(open=90., low=49.))),
]
body, _ = finish(ROOT, "Spitter", rig, "SpitterBody", actions=CLIPS, strength=2.6)

if PREVIEW:
    view = Preview(rig, (body,), (700, 620))
    rest(rig)
    for name, yaw, lift in (("a_front", 0, .06), ("b_side", 270, .06), ("c_back", 180, .06), ("d_top", 0, 9.)):
        view.shot(name, yaw, (0, 0, .72), 1.9, lift)
    for name, clip_, frame in (("e_aim09", "Aim", 10), ("e_aim15", "Aim", 16), ("e_aim21", "Aim", 22), ("f_fire1", "Fire", 2), ("f_fire4", "Fire", 5), ("f_fire9", "Fire", 10), ("g_move3", "Move", 4), ("g_move6", "Move", 7),
                               ("h_heavy", "Stagger_Heavy", 3), ("i_death4", "Death", 5), ("i_death15", "Death", 16), ("i_death32", "Death", 33)):
        view.pose(clip_, frame)
        view.shot(name, 300, (0, 0, .72), 2.3, .22)
