"""The Ferry Warden: a massive old ferrywoman in a coat of reeds, all her takes, her steering oar and the ferry's ballast yoke.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=front,Chop:27:40,...]]
figure.py is the body; this file is how she moves, the export and the pictures. Everything stays in place: the game moves her.
She faces +Y with her right at +X. 30 frames a second, frame 1 is time 0; the times are those in Assets/Echo/Config/FerryWarden.asset.
Writes FerryWarden.fbx (FW_Body, FW_Float: where to hit, FW_Oar, FW_Yoke: shown in the last stage), FerryWarden_Animations.fbx,
FerryWarden.materials.json, SteeringOar.fbx and BallastYoke.fbx (each at its own middle) and FerryWarden.blend.
"""
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parent / "LanternKeeper"))
from keeperkit import *
import keeperkit

LIGHTS.clear()
LIGHTS.update(echo=("a86bff", 2.4, 1.), float=("a6f0c8", 1.9, 1.))
start("FW", "a86bff", 411)
lights("FW_")
ONLY = next((a[5:].split(",") for a in sys.argv if a.startswith("only=")), None)
exec(compile((ROOT / "figure.py").read_text(encoding="utf-8"), "figure.py", "exec"))

rz, rx, ry = (lambda t: Matrix.Rotation(t, 3, "Z")), (lambda t: Matrix.Rotation(t, 3, "X")), (lambda t: Matrix.Rotation(t, 3, "Y"))
# down: crouch. lift: all of her off the deck. off: hips aside, ahead. yaw: chest, + to her left. lean: forward. roll: over to her left. look, nod: the head.
# oar: where its balance is; od: where its blade points; on: where the blade's flat looks. rg, lg: how far up the shaft (away from the blade) each hand holds it.
# ron, lon: 1 the hand is on the oar, 0 it is free and at rh, lh. ro, lo: how far the hands are open.
# rf, lf: x, y, height, turned out, heel up. trail: the reeds blown back. open: the reeds flung out from her. spin: all of her turned round.
GUARD = dict(down=.07, lift=0., off=(0., 0.), yaw=-.16, lean=.12, roll=0., look=.10, nod=.02, oar=(.05, .52, 1.02), od=(.92, .16, .34), on=(-.16, .97, .10), rg=-.36, lg=.36, ron=1., lon=1.,
             rh=(.62, .20, 1.0), lh=(-.62, .20, 1.0), ro=0., lo=0., rf=(.32, -.15, 0., -.38, 0.), lf=(-.31, .16, 0., .22, 0.), trail=0., open=0., spin=0.)
def pose(base=GUARD, **changes):
    assert set(changes) <= set(GUARD), changes
    return {**base, **changes}
def mirrored(p):
    n = lambda v: (-v[0], *v[1:])
    foot = lambda f: (-f[0], f[1], f[2], -f[3], f[4])
    return {**p, "off": n(p["off"]), "yaw": -p["yaw"], "roll": -p["roll"], "look": -p["look"], "rh": n(p["lh"]), "lh": n(p["rh"]), "rf": foot(p["lf"]), "lf": foot(p["rf"]),
            "oar": n(p["oar"]), "od": n(p["od"]), "on": n(p["on"]), "rg": p["lg"], "lg": p["rg"], "ron": p["lon"], "lon": p["ron"], "ro": p["lo"], "lo": p["ro"]}
def mix_(a, b, u):
    return {k: tuple(p + (q - p) * u for p, q in zip(a[k], b[k])) if isinstance(a[k], tuple) else a[k] + (b[k] - a[k]) * u for k in a}
EASED = {"smooth": lambda u: u * u * (3 - 2 * u), "in": lambda u: u * u, "out": lambda u: 1 - (1 - u) ** 2, "line": lambda u: u, "snap": lambda u: 1 - (1 - u) ** 3}

frame = 1
BONE = {b.name: b.head_local.copy() for b in rig.data.bones}
before = {}
def setbone(name, at, turn=Matrix.Identity(3), stretch=1.):
    b = rig.pose.bones[name]
    b.rotation_mode = "QUATERNION"
    q = (SPUN @ turn).to_quaternion()
    if name in before and q.dot(before[name]) < 0:
        q.negate()
    before[name] = q
    b.rotation_quaternion, b.location, b.scale = q, SPUN @ V(at) - BONE[name], (1, 1, stretch)
    if BAKE:
        for path in ("location", "rotation_quaternion", "scale"):
            b.keyframe_insert(data_path=path, frame=frame)
BAKE, SPUN = True, Matrix.Identity(3)

def limb(a, b, pole, l1, l2, upper=None, lower=None):
    d = b - a
    reach = min(d.length, (l1 + l2) * .999)
    d.normalize()
    b = a + d * reach
    along_ = (reach * reach + l1 * l1 - l2 * l2) / (2 * reach)
    mid = a + d * along_ + (pole - d * pole.dot(d)).normalized() * max(0, l1 * l1 - along_ * along_) ** .5
    for p, q, name, length in ((a, mid, upper, l1), (mid, b, lower, l2)):
        if name:
            setbone(name, p, V((0, 0, -1)).rotation_difference(q - p).to_matrix(), (q - p).length / length)
    return mid, b

def fingers_of(q, at, turn_, open_):
    s = side(q)
    whole = Matrix.Translation(at) @ turn_.to_4x4() @ Matrix.Translation(-BONE["Hand" + s])
    def about(name, m, angle):
        p = BONE[name + s]
        m = m @ Matrix.Translation(p) @ Matrix.Rotation(angle, 4, "Y") @ Matrix.Translation(-p)
        setbone(name + s, m @ p, m.to_3x3())
        return m
    f = about("Fingers", whole, -q * .35 * open_)
    about("Tips", f, -q * 1.15 * open_)
    about("Thumb", whole, q * .70 * open_)

class Strand:
    """Reeds, or her plait: joints that hang. They lag behind and swing past where they should hang."""
    def __init__(self, names, end, spring, damp=.55, loose=.30):
        self.names, self.spring, self.damp, self.loose = names, spring, damp, loose          # loose: 0 goes where she turns, 1 hangs straight down
        self.rest = [BONE[n] for n in names] + [V(end)]
        self.out = V((self.rest[0].x, self.rest[0].y, 0)).normalized()
        self.p = self.v = None
    def step(self, m, wind, open_=0., sub=4):
        turn_ = m.to_3x3()
        self.top, self.away = m @ self.rest[0], (turn_ @ self.out).normalized()
        want = [self.top]
        for i in range(1, len(self.rest)):
            fall = self.rest[i] - self.rest[i - 1]
            d = (turn_ @ fall).normalized()
            d = (d * (1 - self.loose) + V((0, 0, -1)) * self.loose).normalized()
            want.append(want[-1] + (d + wind * (.55 + .30 * i) + self.away * open_ * (.45 + .25 * i)).normalized() * fall.length)
        if self.p is None:
            self.p, self.v = [w.copy() for w in want], [V((0, 0, 0)) for w in want]
        carried = (self.top - self.p[0]) * .85
        self.p = [q + carried for q in self.p]
        h = 1 / 30 / sub
        for _ in range(sub):
            for i in range(1, len(want)):
                spring = self.spring * (1. if i == 1 else .82)
                self.v[i] += ((want[i] - self.p[i]) * spring ** 2 - self.v[i] * 2 * self.damp * spring) * h
                self.p[i] = self.p[i] + self.v[i] * h
        self.p[0] = self.top.copy()
        self.at = [q.copy() for q in self.p]
    def lengths(self):
        for i in range(1, len(self.at)):
            self.at[i] = self.at[i - 1] + (self.at[i] - self.at[i - 1]).normalized() * (self.rest[i] - self.rest[i - 1]).length
    def clear(self, legs, least=.10):
        for _ in range(3):
            for i in range(1, len(self.at)):
                push = 0.
                for f in (.5, .75, 1.):
                    q = self.at[i - 1].lerp(self.at[i], f)
                    for a, b, r in legs:
                        d = b - a
                        gap = r - (q - a - d * max(0., min(1., (q - a).dot(d) / d.length_squared))).length
                        push = max(push, gap * 1.2 / f)
                for j in range(i, len(self.at)):
                    self.at[j] += self.away * min(push, .20)
                self.at[i].z = max(self.at[i].z, least)
            self.lengths()
    def bake(self, m):
        turn_ = m.to_3x3()
        for i, n in enumerate(self.names):
            turn_ = (turn_ @ (self.rest[i + 1] - self.rest[i])).rotation_difference(self.at[i + 1] - self.at[i]).to_matrix() @ turn_
            setbone(n, self.at[i], turn_)
LOW = [Strand(("Reed%d" % i, "ReedLow%d" % i), strand_at("low", i, HEM), 13.) for i in range(9)]
MID = [Strand(("Mid%d" % i,), strand_at("mid", i, MID_HEM), 14.) for i in range(9)]
TAIL_ = Strand(("Plait0", "Plait1", "Plait2"), PLAIT[3], 11., .40, .72)
LEADS = {q: Strand(("Lead" + side(q),), BONE["Lead" + side(q)] - Z * .40, 8., .22, 1.) for q in (1, -1)}
HANGING = LOW + MID + [TAIL_, *LEADS.values()]
def together(strands, much=.35):
    """Neighbours lie on each other: none stands out alone."""
    joints = range(1, len(strands[0].at))
    moved = [[t.at[j] - t.top for j in joints] for t in strands]
    plain = [[t.flat @ (t.rest[j] - t.rest[0]) for j in joints] for t in strands]
    for i, t in enumerate(strands):
        near = [n for n in (i - 1, i + 1) if 0 <= n < len(strands)]
        for j in range(len(joints)):
            t.at[j + 1] = t.top + moved[i][j].lerp(plain[i][j] + sum((moved[n][j] - plain[n][j] for n in near), V((0, 0, 0))) / len(near), much)

stretched, off_, deep = [], {}, {}
UP_ARM, LOW_ARM, THIGH, SHIN = SHO.z - ELB.z, ELB.z - FIST.z, LEG.z - KNE.z, KNE.z - ANK.z
THUMB = {1: 1, -1: 1}                                                 # which way each thumb points along the shaft: 1 to the blade. One way for all takes, so no fist ever turns over
wrists = {}
def gripping(q, shaft, elbow, wrist, name):
    """How a fist is turned that holds a shaft: its Y along the shaft, its fingers' root as straight on from the forearm as that allows."""
    f = (wrist - elbow).normalized()
    plain = V((0, 0, -1)).rotation_difference(f).to_matrix() @ rz(-q * .5)
    out = {}
    for sign in (1, -1):
        y = shaft * sign
        z = -(f - y * f.dot(y)).normalized()
        out[sign] = Matrix((y.cross(z), y, z)).transposed()
        a = out[sign].to_quaternion().rotation_difference(plain.to_quaternion()).angle
        wrists[(q, sign, name)] = max(wrists.get((q, sign, name), 0), min(a, 2 * pi - a))
    return out[THUMB[q]]

def put(p, name, bake=True):
    """Poses every bone for one frame."""
    global SPUN, BAKE
    BAKE = bake
    SPUN = rz(p["spin"])
    up_ = V((0, 0, p["lift"]))
    hip = V((p["off"][0], p["off"][1] - p["lean"] * .16, HIPS.z - p["down"])) + up_
    chest_ = rz(p["yaw"]) @ ry(-p["roll"]) @ rx(-p["lean"])
    hips_ = rz(p["yaw"] * .5) @ ry(-p["roll"] * .5) @ rx(-p["lean"] * .30)
    up = hip + hips_ @ (WAIST - HIPS)
    on_chest = lambda v: up + chest_ @ (V(v) - WAIST)
    setbone("Hip", hip, hips_)
    setbone("Torso", up, chest_)
    neck, face_ = on_chest(NECK_), rz(p["yaw"] * .25 + p["look"]) @ ry(-p["roll"] * .3) @ rx(-p["lean"] * .35 - p["nod"])
    setbone("Head", neck, face_)
    setbone("Yoke", on_chest(BONE["Yoke"]), chest_)
    legs = []
    for q in (1, -1):
        s = side(q)
        x, y, z, out, heel = p["rf"] if q > 0 else p["lf"]
        turn_ = rz(out) @ rx(-heel)
        toe = V((x, y, z)) + up_ + rz(out) @ V((0, .24, 0))
        sole = toe + turn_ @ V((0, -.24, 0))
        setbone("Boot" + s, sole, turn_)
        ankle, joint = sole + turn_ @ V((0, 0, ANK.z)), hip + hips_ @ (m_(LEG, q) - HIPS)
        if (ankle - joint).length > (THIGH + SHIN) * 1.004 and bake:
            stretched.append((name, frame, s, round((ankle - joint).length - THIGH - SHIN, 3)))
        knee, foot_ = limb(joint, ankle, V((q * .40, 1, 0)), THIGH, SHIN, "Thigh" + s, "Shin" + s)
        legs += [(joint, knee, .175), (knee, foot_, .200), (sole + turn_ @ V((0, -.05, .08)), sole + turn_ @ V((0, .12, .06)), .16)]
    # The oar, and her hands on it.
    shaft = V(p["od"]).normalized()
    flat = V(p["on"])
    flat = (flat - shaft * flat.dot(shaft)).normalized()
    middle = V(p["oar"]) + up_
    setbone("Oar", middle, Matrix(((-flat).cross(-shaft) * -1, flat, -shaft)).transposed())
    lowest_ = min((middle + shaft * d + shaft.cross(flat) * w).z for d, w in ((-TIP, HALF * .8), (-TIP, -HALF * .8), (1.5, HALF), (1.5, -HALF), (-BUTT, 0))) - p["lift"]
    deep[name] = min(deep.get(name, 9), round(lowest_, 2))
    for q in (1, -1):
        s = side(q)
        on_, along_, free, opened = (p["ron"], p["rg"], p["rh"], p["ro"]) if q > 0 else (p["lon"], p["lg"], p["lh"], p["lo"])
        shoulder, pole = on_chest(m_(SHO, q)), V((q * .90, -.35, -.62))
        grip, goal = middle - shaft * along_, V(free) + up_
        reach = (UP_ARM + LOW_ARM) * .995
        target, turn_ = goal.copy(), None
        for _ in range(4):
            if (target - shoulder).length > reach:
                target = shoulder + (target - shoulder).normalized() * reach
            elbow, _ = limb(shoulder, target, pole, UP_ARM, LOW_ARM)
            turn_ = V((0, 0, -1)).rotation_difference(target - elbow).to_matrix() @ rz(-q * .5)
            if on_ > .01:
                hold = gripping(q, shaft, elbow, target, name)
                turn_ = turn_.to_quaternion().slerp(hold.to_quaternion(), on_).to_matrix()
                target = goal.lerp(grip - turn_ @ m_(GRIP, q), on_)
        if (target - shoulder).length > reach:
            if on_ > .9:
                off_[name] = max(off_.get(name, (0,)), (round((target - shoulder).length - reach, 3), frame, s))
            target = shoulder + (target - shoulder).normalized() * reach
        elbow, _ = limb(shoulder, target, pole, UP_ARM, LOW_ARM, "Upper" + s, "Lower" + s)
        setbone("Hand" + s, target, turn_)
        fingers_of(q, target, turn_, opened)
        # The reeds on her shoulder go up with the arm, but not all the way.
        arm = chest_.transposed() @ (elbow - shoulder).normalized()
        angle = V((0, 0, -1)).angle(arm)
        axis = V((0, 0, -1)).cross(arm)
        raised = Matrix.Rotation(min(1.30, angle * (.42 + .10 * angle)) + p["open"] * .25, 3, axis.normalized() if axis.length > .01 else Y * -q)
        setbone("Flap" + s, on_chest(BONE["Flap" + s]), chest_ @ raised)
    # What hangs.
    low_m = Matrix.Translation(hip) @ (rz(p["yaw"] * .55) @ ry(-p["roll"] * .45) @ rx(-p["lean"] * .24)).to_4x4() @ Matrix.Translation(-HIPS)
    mid_turn = (rz(p["yaw"] * .85) @ ry(-p["roll"] * .7) @ rx(-p["lean"] * .50)).to_4x4()
    gust = V((.05 * sin(frame * 2 * pi / 40), .05 * sin(frame * 2 * pi / 20 + 1), 0)) if name in ("Guard", "Steer") else V((0, 0, 0))
    blow = V((.45 * p["roll"], -.04 - 1.1 * p["trail"], .30 * max(0., abs(p["trail"]) - .15)))
    for i, t in enumerate(LOW):
        t.flat = low_m.to_3x3()
        t.step(low_m, blow + gust * (.6 + .4 * sin(i * 1.7)), p["open"])
        t.clear(legs)
    for _ in range(2):
        together(LOW)
    for t in LOW:
        t.at[2].z = max(t.at[2].z, .10)
        t.bake(low_m)
    for i, t in enumerate(MID):
        top = on_chest(t.rest[0]).lerp(hip + hips_ @ (t.rest[0] - HIPS), .20)
        t.frame = Matrix.Translation(top) @ mid_turn @ Matrix.Translation(-t.rest[0])
        t.flat = mid_turn.to_3x3()
        t.step(t.frame, blow * .8 + gust * .5, p["open"])
    together(MID)
    for i, t in enumerate(MID):
        # Never under the layer below it.
        a, b = LOW[i].at[0], LOW[i].at[1]
        away = LOW[i].away
        k = clamp((a.z - t.at[1].z) / max(.05, a.z - b.z))
        gap = (a.lerp(b, k) + away * .035 - t.at[1]).dot(away)
        if gap > 0:
            t.at[1] += away * min(gap, .25)
            t.lengths()
        t.bake(t.frame)
    hm = Matrix.Translation(neck) @ (rz(p["yaw"] * .7 + p["look"] * .3) @ rx(-p["lean"] * .6 - p["nod"] * .4)).to_4x4() @ Matrix.Translation(-NECK_)
    inside = chest_.transposed()
    TAIL_.step(hm, V((.3 * p["roll"], -.4 * p["trail"], 0)))
    for _ in range(2):
        for i, least in ((1, .40), (2, .50), (3, .52)):
            local = inside @ (TAIL_.at[i] - up)                               # never into her own breast
            if local.y < least:
                TAIL_.at[i] += chest_ @ V((0, least - local.y, 0))
        TAIL_.lengths()
    TAIL_.bake(hm)
    for q, t in LEADS.items():
        frame_ = Matrix.Translation(on_chest(t.rest[0])) @ rz(p["yaw"]).to_4x4() @ Matrix.Translation(-t.rest[0])
        t.step(frame_, V((0, 0, 0)))
        t.bake(frame_)

# ---- poses --------------------------------------------------------------------------------------------------------------------------
G = GUARD
breath = pose(down=.095, lean=.15, oar=(.05, .51, .995), nod=.05)
UPRIGHT = dict(od=(0., 0., 1.), on=(0., 1., 0.), rg=.02, lg=.34)                                 # the oar stands on its butt, the blade high
# Rowing at the far end, her back to the party: the blade in the water ahead of her, the grip at her breast.
ROW = pose(down=.10, yaw=.0, lean=.22, look=0., nod=.08, oar=(.06, .80, .62), od=(.05, .60, -.80), on=(.80, .30, .2), rg=.50, lg=.90, rf=(.30, -.20, 0., -.35, 0.), lf=(-.30, .20, 0., .15, 0.))
row_r = pose(ROW, yaw=.30, off=(.06, 0.), roll=-.05, od=(.42, .56, -.76), look=-.05)
row_l = pose(ROW, yaw=-.32, off=(-.06, 0.), roll=.05, od=(-.36, .58, -.76), look=.05)
en_stop = pose(ROW, down=.06, lean=.08, nod=-.05, od=(.02, .60, -.80))
en_ear = pose(en_stop, look=-.62, nod=-.02, yaw=-.06)
en_out = pose(down=.12, yaw=-.30, lean=-.02, look=-.20, oar=(.20, .55, 1.16), od=(.62, .76, .10), on=(-.2, .35, .9), rg=.0, lg=.56)
en_round = pose(G, down=.05, lean=.04, yaw=-.10, look=.0, nod=-.04, oar=(.06, .50, 1.16), od=(.80, -.10, .58), on=(.1, .97, .10), spin=pi, rf=(.32, -.05, 0., -.4, 0.), lf=(-.32, .05, 0., .4, 0.))
en_r_up = pose(en_round, off=(-.10, .02), roll=.14, down=.04, rf=(.40, .16, .30, -.35, .15), lean=-.04)
en_r = pose(en_round, off=(.12, .06), roll=-.12, down=.24, lean=.22, rf=(.42, .16, 0., -.35, 0.), lf=(-.32, .02, 0., .3, .15), open=.25)
en_l_up = pose(en_r, off=(.12, .06), roll=-.14, down=.06, lean=.0, lf=(-.42, .30, .30, .3, .15), open=0.)
en_l = pose(en_r, off=(-.10, .12), roll=.12, down=.26, lean=.24, lf=(-.42, .32, 0., .3, 0.), rf=(.42, .16, 0., -.35, .15), open=.25)
en_lift = pose(en_l, off=(0., .08), roll=0., down=.06, lean=-.06, nod=-.10, rf=(.40, .06, 0., -.38, 0.), oar=(.08, .46, 1.44), **UPRIGHT)
en_set = pose(en_lift, down=.18, lean=.20, nod=.04, oar=(.08, .50, 1.105), open=.30)
# Chop: the oar high over her head and behind it, all her weight back; then down before her. The blade sticks.
ch_up = pose(down=.10, off=(0., -.12), yaw=-.14, lean=-.20, look=.12, nod=.12, oar=(.05, .02, 1.96), od=(.04, -.80, .60), on=(1., 0., 0.), rg=-.16, lg=.36, rf=(.32, -.32, 0., -.42, 0.), lf=(-.30, .22, .05, .12, -.22))
ch_hold = pose(ch_up, down=.14, lean=-.27, off=(0., -.15), oar=(.05, -.02, 1.95), od=(.04, -.88, .47))
ch_mid = pose(ch_up, down=.10, off=(0., .08), lean=.12, yaw=-.05, nod=-.05, oar=(.04, .44, 1.84), od=(.02, .55, .83), rg=-.02, lg=.46, lf=(-.32, .40, .02, .10, -.1), rf=(.32, -.34, 0., -.42, .3), trail=.2)
ch_hit = pose(down=.28, off=(0., .20), yaw=.0, lean=.56, look=0., nod=-.28, oar=(.03, .80, .84), od=(.0, .93, -.36), on=(1., 0., 0.), rg=.12, lg=.58, rf=(.33, -.36, 0., -.42, .55), lf=(-.32, .52, 0., .12, 0.), trail=.30, open=.25)
ch_low = pose(ch_hit, down=.33, lean=.62, trail=-.05, open=.05)
ch_tug = pose(ch_hit, down=.30, off=(0., .06), lean=.24, nod=.0, trail=0., open=0., rf=(.33, -.36, 0., -.42, .2))
ch_tug2 = pose(ch_tug, down=.36, off=(0., .02), lean=.12, nod=.15)
ch_free = pose(down=.12, off=(0., -.08), yaw=-.20, lean=-.10, nod=-.05, oar=(.08, .52, 1.26), od=(.40, .80, .42), on=(.75, -.35, .1), rg=.0, lg=.52, lf=(-.31, .30, 0., .15, 0.))
# Butt: the other end of it, short and quick.
bu_wind = pose(down=.17, off=(.03, -.12), yaw=-.62, lean=.10, look=.50, oar=(.36, .04, 1.02), od=(.40, -.90, .12), on=(.1, .16, 1.), rg=-.22, lg=.40, rf=(.33, -.32, 0., -.6, 0.), lf=(-.29, .28, 0., .1, 0.))
bu_hold = pose(bu_wind, down=.21, yaw=-.74, off=(.04, -.17), look=.60, oar=(.38, -.04, 1.02))
bu_hit = pose(down=.22, off=(0., .22), yaw=-.06, lean=.34, look=-.14, nod=-.12, oar=(.08, .56, 1.10), od=(.16, -.98, .10), on=(.1, .12, 1.), rg=-.10, lg=.20, rf=(.32, -.34, 0., -.5, .55), lf=(-.30, .52, 0., .08, 0.), trail=.28)
bu_over = pose(bu_hit, yaw=.0, trail=.0, down=.24)
bb_wind = pose(bu_wind, off=(.03, .04), lf=(-.30, .52, 0., .08, 0.), rf=(.32, -.10, 0., -.5, 0.), oar=(.36, .16, 1.04))
bb_hit = pose(bu_hit, off=(0., .34), lf=(-.30, .52, 0., .08, 0.), rf=(.34, .10, 0., -.4, .3), oar=(.08, .68, 1.06))
# Scoop: down behind the blade, which lies flat on the planks; ahead with it; and up, over her shoulder.
sc_low = pose(down=.34, off=(0., -.08), yaw=-.22, lean=.48, look=.15, nod=-.30, oar=(.16, .50, .78), od=(.08, .90, -.42), on=(0., .42, .90), rg=.10, lg=.62, rf=(.36, -.30, 0., -.5, .1), lf=(-.33, .26, 0., .2, 0.))
sc_hold = pose(sc_low, down=.38, off=(0., -.13), lean=.52, oar=(.16, .42, .78))
sc_push = pose(sc_low, down=.38, off=(0., .26), yaw=.0, lean=.62, look=0., oar=(.10, .98, .76), rf=(.36, -.36, 0., -.5, .75), lf=(-.33, .54, 0., .15, 0.), trail=.40)
sc_up = pose(sc_push, down=.12, off=(0., .10), lean=-.06, nod=-.05, oar=(.08, .62, 1.52), od=(-.04, .62, .78), on=(0., -.78, .62), rg=.02, lg=.48, trail=.0, open=.25)
sc_over = pose(sc_up, down=.06, off=(0., .02), lean=-.30, nod=-.30, oar=(.06, .10, 1.94), od=(-.06, -.66, .75), on=(0., -.75, -.66), rg=-.10, lg=.38, rf=(.36, -.30, 0., -.5, .2), open=.1)
sc_back = pose(sc_up, down=.08, lean=.02, oar=(.10, .56, 1.30), od=(.45, .55, .70), on=(-.3, -.70, .65), open=0., rf=(.34, -.22, 0., -.4, 0.), lf=(-.31, .30, 0., .2, 0.))
# Stamp: knees deep, arms back; up; and down with both feet.
st_low = pose(down=.46, off=(0., -.06), yaw=0., lean=.50, look=0., nod=-.36, oar=(.74, -.18, .96), od=(.30, -.80, .52), on=(.9, .3, 0.), rg=.10, lon=0., lh=(-.74, -.34, 1.02), lo=.5, rf=(.38, -.08, 0., -.45, 0.), lf=(-.38, .08, 0., .45, 0.))
st_deep = pose(st_low, down=.51, lean=.56)
st_air = pose(down=.02, lift=.66, off=(0., .04), yaw=0., lean=-.06, look=0., nod=.16, oar=(.60, .14, 1.86), od=(.55, -.42, .72), on=(.6, .8, 0.), rg=.06, lon=0., lh=(-.70, .16, 1.88), lo=.7, rf=(.34, -.06, .20, -.4, .3), lf=(-.34, .06, .20, .4, .3), trail=-.1, open=.55)
st_hit = pose(down=.50, off=(0., .02), yaw=0., lean=.56, look=0., nod=-.30, oar=(.78, .22, .84), od=(.72, .56, .20), on=(-.3, .1, .95), rg=.10, lon=0., lh=(-.80, .24, .72), lo=.8, rf=(.46, -.04, 0., -.55, 0.), lf=(-.46, .06, 0., .55, 0.), open=.75)
st_after = pose(st_hit, down=.42, lean=.42, nod=-.10, open=.05)
# Leap: she looks up at where she is going, and is gone.
le_low = pose(down=.48, off=(0., -.14), yaw=0., lean=.62, look=0., nod=-.62, oar=(.02, .44, .74), od=(.98, .05, .10), on=(0., .95, .3), rg=-.36, lg=.36, rf=(.36, -.26, 0., -.4, .35), lf=(-.36, .12, 0., .35, 0.))
le_off = pose(down=-.02, lift=.10, off=(0., .10), yaw=0., lean=.22, look=0., nod=-.15, oar=(.02, .38, 1.86), od=(.98, .0, .16), on=(0., .7, .7), rg=-.38, lg=.38, rf=(.28, -.30, .06, -.3, 1.0), lf=(-.28, -.12, .02, .3, .9), trail=.25, open=.1)
le_air = pose(le_off, lift=0., down=.10, lean=.10, nod=.15, oar=(.02, .22, 2.02), rf=(.34, -.20, .34, -.4, .7), lf=(-.34, .14, .40, .4, .2), open=.50, trail=0.)
le_air2 = pose(le_air, lean=.14, rf=(.34, -.24, .32, -.4, .75), open=.56)
le_land = pose(st_hit, oar=(.02, .74, .70), od=(.98, .10, -.02), on=(0., .4, .9), rg=-.30, lg=.30, lon=1., lean=.60)
le_after = pose(le_land, down=.42, lean=.44, oar=(.02, .64, .80), nod=-.10, open=.05)
# Lance: breath held, the oar under her arm; then straight across.
la_wind = pose(down=.26, off=(.02, -.18), yaw=-.66, lean=.14, look=.62, nod=-.02, oar=(.30, .22, 1.00), od=(-.06, .99, -.08), on=(0., .08, 1.), rg=.34, lg=-.10, rf=(.33, -.38, 0., -.75, 0.), lf=(-.28, .28, 0., .05, 0.))
la_hold = pose(la_wind, down=.35, off=(.03, -.26), lean=.20, oar=(.31, .10, .98), lf=(-.28, .28, .04, .05, -.18))
LANCE = pose(down=.20, off=(0., .10), yaw=-.58, lean=.44, look=.54, nod=-.18, oar=(.28, .52, .90), od=(-.05, .99, -.10), on=(0., .10, .99), rg=.32, lg=-.08, rf=(.26, -.10, 0., -.25, 0.), lf=(-.24, .10, 0., .15, 0.), trail=.50, open=.1)
la_skid = pose(LANCE, down=.34, off=(0., -.12), lean=-.02, nod=.05, trail=-.35, oar=(.29, .40, .96), rf=(.36, -.22, 0., -.8, 0.), lf=(-.30, .46, 0., .05, -.18), open=.2)
la_puff = pose(down=.24, off=(0., -.02), yaw=-.10, lean=.36, look=.05, nod=.20, oar=(.06, .60, .92), od=(.70, .60, -.18), on=(-.3, .6, .7), rg=-.18, lg=.42, rf=(.34, -.20, 0., -.4, 0.), lf=(-.32, .30, 0., .2, 0.))
# Shove: the blade stood against a load, and all of her behind it.
sv_set = pose(down=.20, off=(0., -.12), yaw=-.30, lean=.16, look=.25, nod=-.08, oar=(.12, .42, 1.12), od=(.02, .82, -.56), on=(0., .56, .82), rg=.06, lg=.56, rf=(.34, -.34, 0., -.5, 0.), lf=(-.31, .26, 0., .1, 0.))
sv_back = pose(sv_set, down=.28, off=(0., -.24), lean=.10, oar=(.13, .26, 1.14))
sv_push = pose(sv_set, down=.30, off=(0., .28), yaw=.02, lean=.60, look=0., nod=-.25, oar=(.06, 1.02, .98), od=(.0, .88, -.47), rf=(.34, -.36, 0., -.5, .8), lf=(-.31, .60, 0., .1, 0.), trail=.42)
# The deck struck with the foot of the oar: every lashing bursts.
sd_up = pose(down=-.01, off=(0., -.04), yaw=0., lean=-.18, look=0., nod=-.22, oar=(.02, .42, 1.62), **{**UPRIGHT, "rg": -.10, "lg": .34}, rf=(.34, -.12, 0., -.4, .25), lf=(-.34, .14, 0., .3, .25))
sd_hit = pose(sd_up, down=.34, off=(0., .06), lean=.44, nod=-.30, oar=(.02, .52, 1.08), rf=(.38, -.12, 0., -.45, 0.), lf=(-.38, .18, 0., .35, 0.), open=1., trail=0.)
sd_look = pose(sd_hit, down=.22, lean=.20, nod=-.20, open=.10)
# The ballast: she gets under the beam with her back, and stands up with it.
ty_low = pose(down=.42, off=(0., .04), yaw=0., lean=.62, look=0., nod=-.10, oar=(.50, .62, 1.105), **UPRIGHT, ro=0., lon=0., lh=(-.62, -.02, 1.20), rf=(.36, -.06, 0., -.4, 0.), lf=(-.36, .10, 0., .35, 0.))
ty_deep = pose(ty_low, down=.46, lh=(-.66, -.08, 1.28))
ty_up = pose(ty_low, down=.05, off=(0., 0.), lean=.10, nod=.04, oar=(.50, .50, 1.105), lh=(-.70, -.10, 1.70))
ty_roar = pose(ty_up, down=.10, lean=-.26, nod=-.42, lh=(-.86, .20, 1.86), lo=0., open=.85, rf=(.42, -.06, 0., -.45, 0.), lf=(-.42, .10, 0., .4, 0.))
# Rock: astride, the oar stood before her, all her weight thrown from one foot to the other.
rk_r = pose(down=.30, off=(.24, .02), yaw=-.10, lean=.22, roll=-.24, look=.10, nod=.02, oar=(.17, .50, 1.105), od=(-.14, .0, .99), on=(0., 1., 0.), rg=-.06, lg=.32, rf=(.50, .0, 0., -.5, 0.), lf=(-.50, .02, 0., .5, .25), open=.45)
rk_r_deep = pose(rk_r, down=.35, off=(.27, .02), roll=-.28, open=.1)
rk_up = pose(rk_r, down=.0, off=(.02, .0), roll=.06, lean=.04, yaw=0., nod=-.10, oar=(.0, .44, 1.16), od=(0., 0., 1.), rf=(.50, .0, 0., -.5, .30), lf=(-.50, .02, .22, .5, .1), open=.1)
rk_l, rk_l_deep, rk_up_l = mirrored(rk_r), mirrored(rk_r_deep), mirrored(rk_up)
# Brace: the oar's foot driven between the planks, and she hangs on to it.
br_up = pose(sd_up, down=.10, lean=-.05)
br_in = pose(down=.36, off=(0., -.12), yaw=0., lean=.34, look=0., nod=-.10, oar=(.02, .42, 1.02), od=(0., .10, .99), on=(0., 1., -.1), rg=-.02, lg=.36, rf=(.36, -.38, 0., -.5, .2), lf=(-.34, .16, 0., .3, 0.), open=.35)
br_a = pose(br_in, down=.38, off=(0., -.10), lean=.08, nod=.16, open=0., od=(0., -.06, .99))
br_b = pose(br_a, down=.42, off=(0., -.13), lean=.03, nod=.24)
# Sliding down the deck backwards: feet that find nothing, one arm out, the oar trailing.
SLIDE = pose(down=.24, off=(0., -.10), yaw=.0, lean=.26, look=0., nod=.10, oar=(.86, .30, 1.36), od=(.50, .62, .60), on=(-.6, .75, 0.), rg=.10, lon=0., lh=(-.88, .30, 1.42), lo=.9, rf=(.36, .20, 0., -.4, -.12), lf=(-.36, .10, 0., .4, -.10), trail=-.45, open=.45)
slide2 = pose(SLIDE, down=.30, roll=.14, off=(-.06, -.14), lean=.12, oar=(.86, .10, 1.56), od=(.62, .20, .75), lh=(-.88, .42, 1.16), rf=(.38, .02, 0., -.4, .12), lf=(-.34, .30, .05, .4, -.2))
slide3 = pose(SLIDE, down=.22, roll=-.14, off=(.06, -.08), lean=.34, oar=(.88, .42, 1.20), od=(.42, .84, .34), lh=(-.84, .06, 1.62), rf=(.34, .30, .05, -.4, -.2), lf=(-.38, .02, 0., .4, .1))
# Crashed: thrown back over the rail, the reeds flown open; then hanging there.
cr_hit = pose(down=.20, off=(0., -.16), yaw=.10, lean=-.60, look=-.05, nod=-.40, oar=(.88, .06, 1.72), od=(.72, .10, .68), on=(-.3, .95, 0.), rg=.10, lon=0., lh=(-.94, .02, 1.66), lo=1., rf=(.38, .30, .10, -.4, -.45), lf=(-.38, .34, .06, .4, -.45), trail=.0, open=1.)
DAZED = pose(down=.40, off=(0., -.10), yaw=.04, lean=-.18, roll=.05, look=.10, nod=.50, oar=(.82, .16, .86), od=(.80, .56, -.20), on=(-.2, .1, .97), rg=.06, lon=0., lh=(-.86, -.02, 1.04), lo=.8, rf=(.42, .30, 0., -.55, -.12), lf=(-.42, .34, 0., .55, -.12), open=.62)
dazed2 = pose(DAZED, down=.43, roll=-.06, look=-.12, nod=.56, off=(.03, -.10), lh=(-.88, .0, .98), open=.55)
# On the brink where a rail once was: arms going round, heels over the water.
BRINK = pose(down=.10, off=(0., -.12), yaw=0., lean=-.26, look=0., nod=.10, oar=(.86, .14, 1.76), od=(.66, .10, .74), on=(-.3, .95, 0.), rg=.10, lon=0., lh=(-.80, -.12, 1.86), lo=1., rf=(.26, .06, .0, -.25, -.35), lf=(-.26, .06, .0, .25, -.35), open=.45)
brink2 = pose(BRINK, down=.22, off=(0., .04), lean=.34, nod=-.10, oar=(.86, .42, 1.12), od=(.60, .74, .20), on=(-.5, .4, .7), lh=(-.76, .50, 1.10), rf=(.26, .06, 0., -.25, .35), lf=(-.26, .06, 0., .25, .35), open=.2)
# Reel: her blow thrown back at her.
re_hit = pose(down=.14, off=(0., -.26), yaw=.34, lean=-.46, look=-.30, nod=-.25, oar=(.62, .22, 1.84), od=(.62, -.30, .72), on=(.4, .9, 0.), rg=.12, lon=0., lh=(-.90, .10, 1.50), lo=1., rf=(.34, -.50, 0., -.5, 0.), lf=(-.32, .16, .08, .1, -.4), trail=-.3, open=1.)
re_sway = pose(down=.24, off=(-.05, -.14), yaw=.18, lean=.14, roll=.10, look=-.15, nod=.42, oar=(.76, .26, 1.02), od=(.78, .52, -.28), on=(-.2, .2, .95), rg=.10, lon=0., lh=(-.74, .20, .92), lo=.6, rf=(.38, -.34, 0., -.5, 0.), lf=(-.36, .14, 0., .3, 0.), open=.55)
re_sway2 = pose(re_sway, down=.28, off=(.06, -.12), roll=-.10, yaw=.05, nod=.48, open=.45)
# A load took her feet away: one knee and a hand on the planks.
tr_hit = pose(down=.16, off=(0., .08), yaw=.20, lean=.62, look=-.1, nod=-.30, oar=(.80, .46, 1.36), od=(.60, .70, .40), on=(-.5, .5, .5), rg=.10, lon=0., lh=(-.72, .62, 1.24), lo=1., rf=(.34, -.44, .12, -.3, .9), lf=(-.34, .10, .0, .3, .5), open=.8, trail=-.2)
DOWN = pose(down=.47, off=(.02, .02), yaw=.16, lean=.66, roll=.08, look=-.10, nod=.02, oar=(.84, .50, .62), od=(.66, .74, -.10), on=(-.1, .1, .99), rg=.06, lon=0., lh=(-.52, .78, .20), lo=1., rf=(.30, -.40, 0., -.3, 1.05), lf=(-.38, .30, 0., .35, 0.), open=.55)
down2 = pose(DOWN, down=.50, lean=.72, nod=.14, look=.10, open=.45)
# The end: on one knee, both hands on the oar; she looks over to the landing; and lets go.
KNEE = dict(rf=(.26, -.42, 0., -.2, 1.10), lf=(-.36, .30, 0., .3, 0.))
en1 = pose(down=.46, off=(.0, .0), yaw=0., lean=.34, look=0., nod=.34, oar=(.04, .50, 1.105), **{**UPRIGHT, "rg": .16, "lg": .44}, **KNEE)
en2 = pose(en1, lean=.14, look=.95, nod=-.12, yaw=.18)
en3 = pose(en2, lean=.0, nod=-.20, ron=0., lon=0., ro=.8, lo=.8, rh=(.32, .42, 1.06), lh=(-.26, .46, .84))
en4 = pose(en3, lean=-.06, nod=-.30, look=.80, rh=(.56, .28, .70), lh=(-.50, .36, .66), ro=1., lo=1.)

TAKES = {
    "Guard": [(1, G, ""), (21, breath, "smooth"), (41, G, "smooth")],
    "Steer": [(1, row_l, ""), (31, row_r, "smooth"), (61, row_l, "smooth")],
    "Entrance": [(1, row_l, ""), (16, en_stop, "smooth"), (24, en_stop, "line"), (34, en_ear, "smooth"), (46, en_ear, "line"), (66, en_out, "smooth"), (72, en_out, "line"), (94, en_round, "smooth"), (99, en_round, "line"),
                 (110, en_r_up, "smooth"), (115, en_r, "in"), (124, en_r, "line"), (136, en_l_up, "smooth"), (141, en_l, "in"), (150, en_l, "line"), (162, en_lift, "smooth"), (166, en_set, "in"), (176, en_set, "line"), (192, pose(G, spin=pi), "smooth")],
    "Chop": [(1, G, ""), (15, ch_up, "smooth"), (24, ch_hold, "smooth"), (27, ch_mid, "in"), (29, ch_hit, "line"), (33, ch_low, "out"), (40, ch_low, "line"), (46, ch_tug, "smooth"), (50, ch_low, "smooth"), (57, ch_tug2, "smooth"), (62, ch_free, "out"), (74, G, "smooth")],
    "Butt": [(1, G, ""), (12, bu_wind, "smooth"), (18, bu_hold, "smooth"), (21, bu_hit, "in"), (25, bu_over, "out"), (28, bu_over, "line"), (40, G, "smooth")],
    "ButtAgain": [(1, bu_over, ""), (11, bb_wind, "smooth"), (16, pose(bb_wind, yaw=-.72, oar=(.38, .08, 1.02)), "smooth"), (19, bb_hit, "in"), (23, pose(bb_hit, trail=0., yaw=.0), "out"), (27, pose(bb_hit, trail=0., yaw=.0), "line"), (40, G, "smooth")],
    "Scoop": [(1, G, ""), (14, sc_low, "smooth"), (22, sc_hold, "smooth"), (27, sc_push, "in"), (33, sc_up, "out"), (39, sc_over, "out"), (45, sc_over, "line"), (55, sc_back, "smooth"), (66, G, "smooth")],
    "Stamp": [(1, G, ""), (14, st_low, "smooth"), (22, st_deep, "smooth"), (29, st_air, "out"), (32, pose(st_air, lift=.70), "line"), (37, st_hit, "in"), (44, st_after, "out"), (54, st_after, "line"), (66, G, "smooth")],
    "LeapUp": [(1, G, ""), (13, le_low, "smooth"), (19, pose(le_low, down=.52), "smooth"), (23, le_off, "in")],
    "LeapAir": [(1, le_air, ""), (9, le_air2, "smooth"), (17, le_air, "smooth")],
    "LeapLand": [(1, le_air, ""), (3, le_land, "line"), (10, le_after, "out"), (17, le_after, "line"), (31, G, "smooth")],
    "LanceWind": [(1, G, ""), (15, la_wind, "smooth"), (33, la_hold, "smooth"), (36, la_hold, "line"), (39, LANCE, "in")],
    "LanceEnd": [(1, LANCE, ""), (6, la_skid, "out"), (14, la_skid, "line"), (24, la_puff, "smooth"), (34, pose(la_puff, down=.27, nod=.28), "smooth"), (48, G, "smooth")],
    "Shove": [(1, G, ""), (11, sv_set, "smooth"), (18, sv_back, "smooth"), (22, sv_push, "in"), (28, pose(sv_push, trail=0.), "out"), (31, pose(sv_push, trail=0.), "line"), (44, G, "smooth")],
    "StrikeDeck": [(1, G, ""), (18, sd_up, "smooth"), (25, sd_up, "line"), (29, sd_hit, "in"), (36, sd_hit, "line"), (46, sd_look, "smooth"), (58, sd_look, "line"), (70, G, "smooth")],
    "TakeYoke": [(1, G, ""), (18, ty_low, "smooth"), (24, ty_deep, "smooth"), (42, ty_up, "smooth"), (47, ty_up, "line"), (55, ty_roar, "out"), (70, ty_roar, "line"), (84, G, "smooth")],
    "RockIn": [(1, G, ""), (16, rk_up_l, "smooth"), (24, rk_l, "in"), (28, rk_l_deep, "out")],
    "RockRight": [(1, rk_l_deep, ""), (6, rk_l_deep, "line"), (22, rk_up, "smooth"), (29, rk_r, "in"), (33, rk_r_deep, "out")],
    "RockOut": [(1, rk_r_deep, ""), (10, rk_r_deep, "line"), (26, G, "smooth")],
    "Brace": [(1, G, ""), (9, br_up, "smooth"), (13, br_in, "in"), (20, br_a, "smooth")],
    "Braced": [(1, br_a, ""), (13, br_b, "smooth"), (25, br_a, "smooth")],
    "Slide": [(1, SLIDE, ""), (6, slide2, "smooth"), (11, SLIDE, "smooth"), (16, slide3, "smooth"), (21, SLIDE, "smooth")],
    "Crash": [(1, SLIDE, ""), (3, cr_hit, "snap"), (8, cr_hit, "line"), (20, DAZED, "smooth")],
    "Dazed": [(1, DAZED, ""), (21, dazed2, "smooth"), (41, DAZED, "smooth")],
    "GetUp": [(1, DAZED, ""), (9, pose(DAZED, lean=.30, down=.38, nod=.20, open=.3), "smooth"), (24, G, "smooth")],
    "Brink": [(1, BRINK, ""), (9, brink2, "smooth"), (19, BRINK, "smooth")],
    "Reel": [(1, re_hit, ""), (4, re_hit, "line"), (14, re_sway, "smooth"), (28, re_sway2, "smooth"), (43, re_sway, "smooth"), (58, G, "smooth")],
    "Trip": [(1, SLIDE, ""), (4, tr_hit, "snap"), (12, DOWN, "smooth")],
    "Down": [(1, DOWN, ""), (17, down2, "smooth"), (33, DOWN, "smooth")],
    "Rise": [(1, DOWN, ""), (10, pose(la_puff, down=.34, lean=.44), "smooth"), (24, G, "smooth")],
    "LetGo": [(1, G, ""), (18, en1, "smooth"), (36, en1, "line"), (56, en2, "smooth"), (74, en2, "line"), (88, en3, "smooth"), (104, en4, "smooth"), (120, en4, "line")],
}
def stepping(turn_, reach, high):
    turn_ %= 1.
    if turn_ < .5:
        u = turn_ * 2
        return reach * (1 - 2 * u), 0., max(0., u - .62) * 1.4
    u = (turn_ - .5) * 2
    s = u * u * (3 - 2 * u)
    return reach * (2 * s - 1), high * sin(pi * u), .53 * (1 - u) ** 2 - .16 * sin(pi * u) * u
def walk(base, ahead_, aside, reach, cycle, lean, swing=1.):
    """One loop: it covers reach * 4 metres in a cycle of so many frames. Heavy: she rolls over onto each foot, and the bell of reeds swings."""
    out = []
    for f in range(cycle + 1):
        t = f / cycle
        p = dict(base)
        for name, phase in (("lf", 0.), ("rf", .5)):
            x, y, _, o, _ = base[name]
            along_, z, heel = stepping(t + phase, reach, .13 if ahead_ else .09)
            p[name] = (x * (.86 if ahead_ else 1.) + aside * along_, y * (.35 if ahead_ else 1.) + ahead_ * along_, z, o * (.6 if ahead_ else 1.), heel * (1. if ahead_ else .35))
        bob, rock = cos(4 * pi * t), sin(2 * pi * t)
        p.update(down=base["down"] + .035 + .030 * bob, lean=base["lean"] + lean, roll=base["roll"] + .11 * rock * swing, yaw=base["yaw"] + .09 * rock * (1 if ahead_ else .4),
                 oar=(base["oar"][0] - .035 * rock, base["oar"][1], base["oar"][2] + .020 * bob), od=(base["od"][0], base["od"][1], base["od"][2] + .07 * rock * swing),
                 trail=base["trail"] + .14 * abs(ahead_), off=(base["off"][0] - .055 * rock * swing + .03 * aside, base["off"][1] + .03 * ahead_))
        out.append(p)
    return out
WALKS = {"Walk": (walk(G, 1, 0, .36, 28, .08), .36 * 4 / (28 / 30)), "Side": (walk(G, 0, 1, .23, 24, .03), .23 * 4 / .8),
         "LanceRun": (walk(LANCE, 1, 0, .46, 14, .0, .5), .46 * 4 / (14 / 30))}
def at(keys, f):
    for (t0, a, _), (t1, b, ease) in zip(keys, keys[1:]):
        if f <= t1:
            return mix_(a, b, EASED[ease]((f - t0) / (t1 - t0)))
    return keys[-1][1]
FRAMES = {n: [at(k, f) for f in range(1, k[-1][0] + 1)] for n, k in TAKES.items()}
FRAMES.update({n: w[0] for n, w in WALKS.items()})
FRAMES["RockLeft"] = [mirrored(p) for p in FRAMES["RockRight"]]
LOOPS = ("Guard", "Steer", "LeapAir", "Braced", "Slide", "Dazed", "Brink", "Down", *WALKS)
CHAINED = {"Entrance": "Steer", "ButtAgain": "Butt", "LeapLand": "LeapAir", "LanceEnd": "LanceRun", "Crash": "Slide", "Trip": "Slide", "GetUp": "Dazed", "Rise": "Down", "RockRight": "RockIn", "RockLeft": "RockRight", "RockOut": "RockRight"}

rig.animation_data_create()
chosen = {k.split(":")[0] for k in ONLY} if ONLY else None
for name, poses in FRAMES.items():
    if chosen and name not in chosen and name != "Guard":
        continue
    lead = poses[:-1] * 4 if name in LOOPS else (FRAMES[CHAINED[name]] if name in CHAINED else []) or [poses[0]] * 30
    for t in HANGING:
        t.p = None
    for k, p in enumerate(lead):
        frame = k % (len(poses) - 1) + 1
        put(p, name, bake=False)
    before.clear()
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data.action = action
    for frame, p in enumerate(poses, 1):
        put(p, name)
    for c in action.fcurves:
        for k in c.keyframe_points:
            k.interpolation = "LINEAR"
print("TAKES", {n: round((len(p) - 1) / 30, 3) for n, p in FRAMES.items()})
print("PACE", {n: round(w[1], 2) for n, w in WALKS.items()})
print("OAR LOWEST", {n: z for n, z in deep.items() if z < .0})
print("HANDS OFF THE OAR", {n: v for n, v in off_.items() if v[0] > .015})
for q in (1, -1):
    print("WRIST", side(q), {k: sorted(((n, round(a, 1)) for (h, w, n), a in wrists.items() if h == q and w == k and a > 2.), key=lambda t: -t[1]) for k in (1, -1)})
print("LEGS TOO LONG", sorted({(n, s): d for n, _, s, d in stretched}.items(), key=lambda k: -k[1])[:14])

def alone(name, shape):
    """A thing of hers by itself, for when it is not on her."""
    pieces = []
    shape(pieces)
    o = joined(pieces, name)
    if not ONLY:
        bpy.ops.object.select_all(action="DESELECT")
        o.select_set(True)
        bpy.context.view_layer.objects.active = o
        bpy.ops.export_scene.fbx(filepath=str(ROOT / f"{name}.fbx"), use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL", bake_anim=False, mesh_smooth_type="FACE", colors_type="LINEAR")
    bpy.data.objects.remove(o)
nought = V((0, 0, 0))
alone("SteeringOar", lambda into: shape_oar(nought, into, None))
alone("BallastYoke", lambda into: shape_yoke(nought, into, None, lambda q: {}))
clips = {a.name: a for a in bpy.data.actions}
if PREVIEW:
    Path(PREVIEW).mkdir(parents=True, exist_ok=True)
made = finish_parts(ROOT if not ONLY else Path(PREVIEW), "FerryWarden", rig, {"FW_Body": BODY, "FW_Float": part("FW_Float"), "FW_Oar": part("FW_Oar"), "FW_Yoke": part("FW_Yoke")}, actions=None if ONLY else clips)

if PREVIEW:
    look = Look(rig, made, (640, 760), .007)
    dusk("6d5a78")
    VIEWS = {"front": ("Guard", 1, 0), "quarter": ("Guard", 1, 40), "side": ("Guard", 1, 90), "back": ("Guard", 1, 180), "face": ("Guard", 1, 14), "game": ("Guard", 1, 25), "gameback": ("Guard", 1, 200), "yoke": ("Guard", 1, 30)}
    def shoot(name, take, f, yaw, yoke=False):
        rig.animation_data.action = clips[take]
        bpy.context.scene.frame_set(f)
        bpy.context.view_layer.update()
        look.show(*[k for k in made if yoke or k != "FW_Yoke"])
        if name.startswith("game"):
            look.size(960, 540)
            look.game(name, yaw, at=(0, 0, 1.2), fov=20.)
            return
        look.size(*((640, 640) if name == "face" else (700, 700)))
        cam, a, b = look.cam, radians(yaw), radians(8 if name in VIEWS else 25)
        d = V((sin(a) * cos(b), cos(a) * cos(b), sin(b)))
        focus = V((0, .10, 1.92)) if name == "face" else V((0, 0, 1.15 if name in VIEWS else 1.35))
        cam.data.type, cam.data.ortho_scale = "ORTHO", .80 if name == "face" else 3.4 if name in VIEWS else 4.8
        cam.location, cam.rotation_euler = focus + d * 12, (-d).to_track_quat("-Z", "Y").to_euler()
        s = V((sin(a - .75), cos(a - .75), 1.15)).normalized()
        look.sun.rotation_euler = (-s).to_track_quat("-Z", "Y").to_euler()
        bpy.context.scene.render.filepath = str(Path(PREVIEW) / f"{name}.png")
        bpy.ops.render.render(write_still=True)
    if ONLY:
        for k in ONLY:
            if ":" in k:
                take, f, yaw = k.split(":")
                shoot(f"{take}_{int(f):03d}_{yaw}", take, int(f), float(yaw), take.startswith(("Rock", "TakeYoke")))
            else:
                shoot(k, *VIEWS[k], k == "yoke")
    else:
        for name, v in VIEWS.items():
            shoot(name, *v, name == "yoke")
if not ONLY:
    reopened(ROOT, "FerryWarden", list(BONE), list(clips))
    print("PASS")
