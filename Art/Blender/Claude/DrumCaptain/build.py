"""The Drum Captain: a drillmaster with a war drum across her front, all her takes, and the drum that is left when she is gone.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=front,Downbeat:49:40,...]]
figure.py is the body; this file is how she moves, the export and the pictures. Everything stays in place: the game moves her.
She faces +Y with her right at +X. 30 frames a second, frame 1 is time 0. ONE BEAT IS 24 FRAMES here; the game plays every take faster
or slower so that it fits the beat of the moment, and what lands, lands on frame 25 (one beat) or 49 (two beats).
Writes DrumCaptain.fbx (DC_Body, DC_Mantle, DC_Drum, DC_Strap, DC_Skin_r/_l, DC_Light_r/_l, DC_Heart), DrumCaptain_Animations.fbx,
DrumCaptain.materials.json, WarDrum.fbx (the drum lying by itself, its middle at 0) and DrumCaptain.blend.
"""
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parent / "LanternKeeper"))
from keeperkit import *
import keeperkit

LIGHTS.clear()
LIGHTS.update(echo=("a86bff", 2.4, 1.), skin_r=("ffd37a", 2.2, 1.), skin_l=("ffd37a", 2.2, 1.), heart=("ffe2a0", 2.3, 1.))
start("DC", "a86bff", 311)
lights("DC_")
ONLY = next((a[5:].split(",") for a in sys.argv if a.startswith("only=")), None)
exec(compile((ROOT / "figure.py").read_text(encoding="utf-8"), "figure.py", "exec"))

rz, rx, ry = (lambda t: Matrix.Rotation(t, 3, "Z")), (lambda t: Matrix.Rotation(t, 3, "X")), (lambda t: Matrix.Rotation(t, 3, "Y"))
# down: crouch. off: hips aside, ahead. yaw: chest, + to her left. lean: forward. roll: over to her left. look, nod: the head.
# rh, lh: her fists; rb, lb: where the beaters point. rf, lf: x, y, height, turned out, heel up. trail: the gown blown back.
# tilt: the drum tips with its top away from her. swing: it swings round her, + to her left. rest: it lies on the ground before her.
# drop: the beaters lie on the ground.
GUARD = dict(down=.07, off=(0., 0.), yaw=0., lean=.02, roll=0., look=0., nod=.04, rh=(.93, .14, 1.52), lh=(-.93, .14, 1.52), rb=(-.12, .52, .84), lb=(.12, .52, .84),
             rf=(.22, -.08, 0., -.25, 0.), lf=(-.22, .10, 0., .20, 0.), trail=0., tilt=0., swing=0., rest=0., drop=0.)
def pose(base=GUARD, **changes):
    assert set(changes) <= set(GUARD), changes
    return {**base, **changes}
def mirrored(p):
    n = lambda v: (-v[0], *v[1:])
    foot = lambda f: (-f[0], f[1], f[2], -f[3], f[4])
    return {**p, "off": n(p["off"]), "yaw": -p["yaw"], "roll": -p["roll"], "look": -p["look"], "swing": -p["swing"], "rh": n(p["lh"]), "lh": n(p["rh"]), "rb": n(p["lb"]), "lb": n(p["rb"]), "rf": foot(p["lf"]), "lf": foot(p["rf"])}
def mix_(a, b, u):
    return {k: tuple(p + (q - p) * u for p, q in zip(a[k], b[k])) if isinstance(a[k], tuple) else a[k] + (b[k] - a[k]) * u for k in a}
EASED = {"smooth": lambda u: u * u * (3 - 2 * u), "in": lambda u: u * u, "fall": lambda u: u ** 3, "out": lambda u: 1 - (1 - u) ** 2, "line": lambda u: u, "snap": lambda u: 1 - (1 - u) ** 3}

frame = 1
BONE = {b.name: b.head_local.copy() for b in rig.data.bones}
before = {}
BAKE = True
def setbone(name, at, turn=Matrix.Identity(3), stretch=1.):
    b = rig.pose.bones[name]
    b.rotation_mode = "QUATERNION"
    q = turn.to_quaternion()
    if name in before and q.dot(before[name]) < 0:
        q.negate()
    before[name] = q
    b.rotation_quaternion, b.location, b.scale = q, V(at) - BONE[name], (1, 1, stretch)
    if BAKE:
        for path in ("location", "rotation_quaternion", "scale"):
            b.keyframe_insert(data_path=path, frame=frame)

def limb(a, b, pole, l1, l2, upper, lower):
    d = b - a
    reach = min(d.length, (l1 + l2) * .999)
    d.normalize()
    b = a + d * reach
    along_ = (reach * reach + l1 * l1 - l2 * l2) / (2 * reach)
    mid = a + d * along_ + (pole - d * pole.dot(d)).normalized() * max(0, l1 * l1 - along_ * along_) ** .5
    for p, q, name, length in ((a, mid, upper, l1), (mid, b, lower, l2)):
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
    """Two joints that hang: a length of the gown, the plait, the horse tail, the flag. They lag behind and swing past where they should hang."""
    def __init__(self, names, end, spring, damp=.58, own=9., wide=0.):
        self.names, self.spring, self.damp, self.own, self.wide = names, spring, damp, own, wide        # own: how much it keeps its shape against its weight
        self.rest = [BONE[n] for n in names] + [end]
        self.out = V((self.rest[0].x, self.rest[0].y, 0)).normalized()
        self.p = self.v = None
    def step(self, m, wind, sub=4):
        self.top, self.away = m @ self.rest[0], (m.to_3x3() @ self.out).normalized()
        want = [self.top]
        for i in (1, 2):
            fall = self.rest[i] - self.rest[i - 1]
            d = (m.to_3x3() @ fall).normalized()
            if self.own < 9:
                d = (d * self.own + V((0, 0, -1))).normalized()
            want.append(want[-1] + (d + wind * (.8 if i == 1 else 1.15)).normalized() * fall.length)
        if self.p is None:
            self.p, self.v = [w.copy() for w in want], [V((0, 0, 0)) for w in want]
        carried = (self.top - self.p[0]) * .8
        self.p = [q + carried for q in self.p]
        h = 1 / 30 / sub
        for _ in range(sub):
            for i in (1, 2):
                spring = self.spring * (1. if i == 1 else .82)
                self.v[i] += ((want[i] - self.p[i]) * spring ** 2 - self.v[i] * 2 * self.damp * spring) * h
                self.p[i] = self.p[i] + self.v[i] * h
        self.p[0] = self.top.copy()
        self.at = [q.copy() for q in self.p]
    def lengths(self):
        for i in (1, 2):
            self.at[i] = self.at[i - 1] + (self.at[i] - self.at[i - 1]).normalized() * (self.rest[i] - self.rest[i - 1]).length
    def clear(self, legs):
        a, b = self.at[1] - self.at[0], self.at[2] - self.at[1]
        bent = a.angle(b)
        if bent > .55:
            self.at[2] = self.at[1] + a.normalized().slerp(b.normalized(), .55 / bent) * b.length
        for _ in range(3):
            for i in (1, 2):
                push = 0.
                for f in (.5, .75, 1.):
                    q = self.at[i - 1].lerp(self.at[i], f)
                    for a, b, r in legs:
                        d = b - a
                        gap = r - (q - a - d * max(0., min(1., (q - a).dot(d) / d.length_squared))).length
                        push = max(push, gap * 1.2 / f)
                for j in range(i, 3):
                    self.at[j] += self.away * min(push, .22)
                self.at[i].z = max(self.at[i].z, .12 if i == 2 else .07)
            self.lengths()
    def bake(self, m):
        turn_ = m.to_3x3()
        for i, n in enumerate(self.names):
            turn_ = (turn_ @ (self.rest[i + 1] - self.rest[i])).rotation_difference(self.at[i + 1] - self.at[i]).to_matrix() @ turn_
            setbone(n, self.at[i], turn_)
COAT = [Strand(("Tail%d" % i, "TailLow%d" % i), tail_at(i, HEM), 11.) for i in range(9)]
FLAG_S, PLUME_S, PLAIT_S = Strand(("Flag", "FlagLow"), FLAG[2], 10., .34, .6), Strand(("Plume", "PlumeLow"), TAIL_[2], 12., .34, 2.2), Strand(("Plait", "PlaitLow"), PLAIT[2], 13., .42, .8)

stretched, cramped, lows = [], [], {}
UP_ARM, LOW_ARM, THIGH, SHIN = SHO.z - ELB.z, ELB.z - FIST.z, LEG.z - KNE.z, KNE.z - ANK.z
LIES = V((0, .860, BELLY + .015))                                       # the drum's middle when it lies on the ground before her
def put(p, name, bake=True):
    """Poses every bone for one frame."""
    global BAKE
    BAKE = bake
    hip = V((p["off"][0], p["off"][1] - p["lean"] * .16, HIPS.z - p["down"]))
    chest_ = rz(p["yaw"]) @ ry(-p["roll"]) @ rx(-p["lean"])
    hips_ = rz(p["yaw"] * .5) @ ry(-p["roll"] * .5) @ rx(-p["lean"] * .30)
    up = hip + hips_ @ (WAIST - HIPS)
    on_chest = lambda v: up + chest_ @ (V(v) - WAIST)
    setbone("Hip", hip, hips_)
    setbone("Torso", up, chest_)
    neck, face_ = on_chest(NECK_), rz(p["yaw"] * .25 + p["look"]) @ ry(-p["roll"] * .3) @ rx(-p["lean"] * .35 - p["nod"])
    setbone("Head", neck, face_)
    # The drum hangs from her shoulders: it leans less than she does, and can swing round her or lie on the ground.
    hangs = rz(p["yaw"] * .85 + p["swing"]) @ ry(-p["roll"] * .8) @ rx(-p["lean"] * .55 - p["tilt"])
    middle = up + rz(p["yaw"] * .85 + p["swing"]) @ ry(-p["roll"] * .8) @ rx(-p["lean"] * .55) @ (DRUM_ - WAIST) + V((0, .0, -.05 * abs(p["swing"])))
    lies = rz(p["yaw"] * .4)
    k = p["rest"]
    middle = middle.lerp(V((p["off"][0] * .3, 0, 0)) + LIES, k)
    middle.z = max(middle.z, BELLY + .012)
    turn_ = hangs.to_quaternion().slerp(lies.to_quaternion(), k).to_matrix()
    setbone("Drum", middle, turn_)
    for q in (1, -1):
        setbone("Skin" + side(q), middle + turn_ @ (X * q * WIDE), turn_)
    legs = []
    for q in (1, -1):
        s = side(q)
        x, y, z, out, heel = p["rf"] if q > 0 else p["lf"]
        turn_ = rz(out) @ rx(-heel)
        toe = V((x, y, z)) + rz(out) @ V((0, .20, 0))
        sole = toe + turn_ @ V((0, -.20, 0))
        setbone("Boot" + s, sole, turn_)
        ankle, joint = sole + turn_ @ V((0, 0, ANK.z)), hip + hips_ @ (m_(LEG, q) - HIPS)
        if (ankle - joint).length > (THIGH + SHIN) * 1.004:
            stretched.append((name, frame, s, round((ankle - joint).length - THIGH - SHIN, 3)))
        knee, foot_ = limb(joint, ankle, V((q * .34, 1, 0)), THIGH, SHIN, "Thigh" + s, "Shin" + s)
        legs += [(joint, knee, .150), (knee, foot_, .180), (sole + turn_ @ V((0, -.05, .06)), sole + turn_ @ V((0, .12, .05)), .135)]
        shoulder = on_chest(m_(SHO, q))
        target = V(p["rh"] if q > 0 else p["lh"])
        if (target - shoulder).length > (UP_ARM + LOW_ARM) * .995:
            target = shoulder + (target - shoulder).normalized() * (UP_ARM + LOW_ARM) * .995
        elbow, _ = limb(shoulder, target, V((q * .90, -.42, -.55)), UP_ARM, LOW_ARM, "Upper" + s, "Lower" + s)
        # The hand holds the beater across its palm: the stick gives one axis, the forearm the other.
        stick, fore = V(p["rb"] if q > 0 else p["lb"]).normalized(), (target - elbow).normalized()
        between = stick.angle(fore)
        if between < .55 or between > 2.75:
            cramped.append((name, frame, s, round(between, 2)))
        down_ = (fore - stick * fore.dot(stick)).normalized()
        z_ = -down_
        turn_ = Matrix((stick.cross(z_), stick, z_)).transposed()
        # A wrist bends only so far.
        plain = V((0, 0, -1)).rotation_difference(fore).to_matrix() @ rz(-q * .5)
        turn_ = turn_.to_quaternion().slerp(plain.to_quaternion(), p["drop"]).to_matrix()
        setbone("Hand" + s, target, turn_)
        fingers_of(q, target, turn_, clamp(p["drop"] * 3))
        tip = target.lerp(V((q * .66, .10, .125)), EASED["in"](p["drop"]))
        lie = Y.rotation_difference(V((q * .35, .93, .02))).to_matrix()
        setbone("Beater" + s, tip, turn_.to_quaternion().slerp(lie.to_quaternion(), p["drop"]).to_matrix())
        if p["drop"] == 0:
            lows[name] = min(lows.get(name, 9), round((target + stick * REACH).z - KNOB, 2))
    m = Matrix.Translation(hip) @ (rz(p["yaw"] * .55) @ ry(-p["roll"] * .4) @ rx(-p["lean"] * .22)).to_4x4() @ Matrix.Translation(-HIPS)
    blow = V((.45 * p["roll"], -.05 - 1.0 * p["trail"], .28 * max(0., p["trail"] - .15)))
    for i, t in enumerate(COAT):
        t.step(m, blow)
        t.clear(legs)
    for _ in range(2):
        moved = [[t.at[j] - t.top for j in (1, 2)] for t in COAT]
        plain = [[m.to_3x3() @ (t.rest[j] - t.rest[0]) for j in (1, 2)] for t in COAT]
        for i, t in enumerate(COAT):
            near = [n for n in (i - 1, i + 1) if 0 <= n < 9]
            for j in (0, 1):
                t.at[j + 1] = t.top + moved[i][j].lerp(plain[i][j] + sum((moved[n][j] - plain[n][j] for n in near), V((0, 0, 0))) / len(near), .35)
    for t in COAT:
        t.at[2].z = max(t.at[2].z, .12)
        t.bake(m)
    hm = Matrix.Translation(neck) @ face_.to_4x4() @ Matrix.Translation(-NECK_)
    cm = Matrix.Translation(up) @ chest_.to_4x4() @ Matrix.Translation(-WAIST)
    inside = chest_.transposed()
    def outside(t, joint, least, way):
        """Never into her own breast or back."""
        local = inside @ (t.at[joint] - up)
        if local.y * way < least:
            t.at[joint] += chest_ @ V((0, (least - local.y * way) * way, 0))
    air = V((.05 * sin(frame * 2 * pi / 48), .05 * sin(frame * 2 * pi / 24 + 1), 0)) if name in LOOPS else V((0, 0, 0))
    PLAIT_S.step(hm, V((0, -.3 * p["trail"], 0)))
    for _ in range(2):
        outside(PLAIT_S, 1, .262, 1)
        outside(PLAIT_S, 2, .298, 1)
        PLAIT_S.lengths()
    PLAIT_S.bake(hm)
    PLUME_S.step(hm, V((0, -.5 * p["trail"], 0)) + air)
    for _ in range(2):
        outside(PLUME_S, 1, .02, -1)
        outside(PLUME_S, 2, .16, -1)
        PLUME_S.lengths()
    PLUME_S.bake(hm)
    FLAG_S.step(cm, V((0, -.9 * p["trail"] - .04, 0)) + air)
    for _ in range(2):
        outside(FLAG_S, 1, .345, -1)
        outside(FLAG_S, 2, .365, -1)
        FLAG_S.lengths()
    FLAG_S.bake(cm)

# ---- poses --------------------------------------------------------------------------------------------------------------------------
G = GUARD
HIT = dict(rh=(.815, .250, 1.250), rb=(-.62, .73, -.27))                 # her right beater on its skin
HIT_L = dict(lh=(-.815, .250, 1.250), lb=(.62, .73, -.27))
UP_R = dict(rh=(.93, .14, 1.52), rb=(-.12, .52, .84))
HIGH_R = dict(rh=(.96, .06, 1.66), rb=(.05, .20, .98))
HIGH_L = dict(lh=(-.96, .06, 1.66), lb=(-.05, .20, .98))
# Left and right: the beater comes over the drum's shoulder and down before it.
st_r = pose(down=.17, off=(0., .16), yaw=.42, lean=.36, look=-.30, nod=-.10, rh=(.26, 1.00, 1.36), rb=(-.08, .60, -.80), lh=(-.92, -.06, 1.46), lb=(-.20, .10, .97), rf=(.24, -.40, 0., -.4, .55), lf=(-.24, .42, 0., .1, 0.), trail=.25, tilt=-.10)
st_l = mirrored(st_r)
wi_r = pose(down=.12, off=(.02, -.04), yaw=-.50, lean=-.08, look=.40, nod=.06, rh=(.86, -.20, 1.78), rb=(.30, -.42, .85), lh=(-.70, .42, 1.40), lb=(.45, .60, .66), rf=(.26, -.22, 0., -.5, 0.), lf=(-.24, .26, .10, .1, -.25))
# Downbeat: tall, both beaters over her head, and all of her comes down with them.
do_a = pose(down=.13, off=(0., -.04), lean=.10, nod=.12, rh=(.66, .30, 1.66), lh=(-.66, .30, 1.66), rb=(-.10, .50, .86), lb=(.10, .50, .86))
do_up = pose(down=.0, off=(0., -.05), lean=-.20, nod=-.02, rh=(.30, .02, 2.30), lh=(-.30, .02, 2.30), rb=(.10, -.62, .78), lb=(-.10, -.62, .78), rf=(.20, -.10, 0., -.3, 0.), lf=(-.20, .10, 0., .2, 0.), tilt=.08)
do_hold = pose(do_up, down=.02, off=(0., -.09), lean=-.27, rh=(.30, -.10, 2.28), lh=(-.30, -.10, 2.28), rb=(.10, -.78, .60), lb=(-.10, -.78, .60), lf=(-.20, .14, .22, .1, -.25))
do_hit = pose(down=.27, off=(0., .20), lean=.52, nod=-.24, rh=(.24, 1.06, 1.16), lh=(-.24, 1.06, 1.16), rb=(-.05, .50, -.86), lb=(.05, .50, -.86), rf=(.26, -.52, 0., -.4, .70), lf=(-.25, .50, 0., .15, 0.), trail=.35, tilt=-.20)
do_bounce = pose(do_hit, down=.24, lean=.42, rh=(.30, .98, 1.40), lh=(-.30, .98, 1.40), rb=(.0, .86, -.05), lb=(.0, .86, -.05), trail=.0)
# Broadside: arms flung wide, and both beaters home at once.
br_a = pose(down=.10, lean=-.12, nod=-.05, rh=(1.06, .02, 1.74), lh=(-1.06, .02, 1.74), rb=(.62, .10, .78), lb=(-.62, .10, .78), rf=(.30, .0, 0., -.4, 0.), lf=(-.30, .02, 0., .4, 0.))
br_b = pose(br_a, down=.05, lean=-.24, rh=(1.05, -.08, 1.86), lh=(-1.05, -.08, 1.86), rb=(.82, -.10, .56), lb=(-.82, -.10, .56), nod=-.12)
br_hit = pose(br_a, down=.24, lean=.16, nod=.06, **HIT, **HIT_L)
br_out = pose(br_hit, down=.17, lean=.02, rh=(1.02, .16, 1.34), lh=(-1.02, .16, 1.34), rb=(.30, .80, .52), lb=(-.30, .80, .52))
# Everybody up: one knee high, both arms up; then the boot and both beaters at once.
sl_up = pose(down=-.02, off=(.03, -.03), lean=-.16, nod=-.10, rh=(.52, .06, 2.20), lh=(-.52, .06, 2.20), rb=(.30, -.10, .95), lb=(-.30, -.10, .95), rf=(.19, -.04, 0., -.3, 0.), lf=(-.24, .30, .42, .1, -.10))
sl_hit = pose(down=.31, off=(-.02, .04), lean=.24, nod=.02, **HIT, **HIT_L, rf=(.30, -.18, 0., -.4, .15), lf=(-.32, .22, 0., .3, 0.), trail=-.25)
sl_over = pose(sl_hit, down=.26, lean=.16, rh=(1.00, .14, 1.40), lh=(-1.00, .14, 1.40), rb=(.20, .70, .68), lb=(-.20, .70, .68), trail=.0)
# About turn: over her right shoulder, then round with that arm stretched out. The game turns her.
tu_wind = pose(down=.20, off=(-.03, -.02), yaw=.62, lean=.12, look=-1.30, nod=.08, rh=(.42, .78, 1.52), rb=(-.90, .30, .30), lh=(-.88, -.10, 1.34), lb=(-.30, .50, .80), rf=(.26, .06, 0., -.3, 0.), lf=(-.24, -.04, 0., .3, .15))
tu_hit = pose(down=.22, off=(.03, .04), yaw=-.48, lean=.10, roll=-.08, look=-.10, rh=(1.04, .34, 1.36), rb=(.72, .69, -.08), lh=(-.80, .30, 1.44), lb=(-.40, .30, .86), rf=(.34, .16, 0., -.6, 0.), lf=(-.28, -.24, 0., .2, .5), trail=.55)
tu_over = pose(tu_hit, yaw=-.86, look=.55, rh=(1.02, -.10, 1.36), rb=(.93, -.36, .05), trail=.1)
# Call: a beater points at the edge of the ground.
ca_r = pose(down=.06, off=(.02, .02), yaw=-.30, lean=.02, look=-.42, nod=-.05, rh=(.86, .58, 1.66), rb=(.52, .84, .12), lh=(-.70, .30, 1.62), lb=(.35, .55, .76), rf=(.26, .06, 0., -.6, 0.), lf=(-.24, -.10, 0., .3, 0.))
ca_wind = pose(ca_r, yaw=.30, look=-.10, rh=(.62, .22, 1.80), rb=(-.50, .20, .84))
# Trip: somebody has struck the skin on her right between two beats.
tr_a = pose(down=.10, off=(-.12, -.05), yaw=.28, lean=-.06, roll=.22, look=-.55, nod=.0, rh=(.96, .16, 1.78), rb=(.65, .20, .73), lh=(-1.00, .10, 1.30), lb=(-.62, .40, .55), rf=(.16, .02, .13, -.2, -.2), lf=(-.34, .04, 0., .3, 0.), swing=.30)
tr_b = pose(tr_a, down=.18, off=(-.02, .02), roll=-.10, yaw=-.08, lean=.12, look=-.20, rf=(.30, .12, 0., -.3, 0.), swing=-.12)
# Out of step: the drum swings aside, the beaters beat air, her breast is open.
lo_a = pose(down=.06, off=(.0, -.24), yaw=-.20, lean=-.34, look=.30, nod=-.25, rh=(.92, .10, 1.94), rb=(.62, .10, .70), lh=(-.98, .08, 1.62), lb=(-.72, .30, .45), rf=(.30, -.42, 0., -.5, 0.), lf=(-.28, .20, .10, .2, -.4), swing=.55, trail=-.3)
re_a = pose(down=.22, off=(-.08, -.04), yaw=.10, lean=.18, roll=.17, look=-.35, nod=.30, rh=(.84, .34, 1.26), rb=(.25, .85, -.40), lh=(-.90, .0, 1.12), lb=(-.35, .60, -.62), rf=(.30, .20, 0., -.3, 0.), lf=(-.38, -.16, 0., .4, .1), swing=1.02)
re_b = pose(re_a, down=.15, off=(.10, .02), yaw=-.24, lean=.02, roll=-.15, look=.45, nod=-.08, rh=(.90, .06, 1.04), rb=(.40, .55, -.70), lh=(-.70, .46, 1.36), lb=(-.10, .90, -.20), rf=(.38, -.06, 0., -.4, 0.), lf=(-.26, .20, .02, .2, .1), swing=.72)
# Finding it again.
fi_l = pose(down=.18, off=(-.03, .0), lean=.18, look=.35, nod=.28, **HIT_L, rh=(.96, .10, 1.50), rb=(.05, .50, .85), rf=(.28, -.02, 0., -.3, 0.), lf=(-.28, .08, 0., .3, 0.), swing=.14)
fi_r = mirrored(pose(fi_l, swing=.10))
fi_mid = pose(fi_l, down=.14, lh=(-.92, .16, 1.42), lb=(.0, .60, .78), nod=.34, look=.10, swing=.10)
fi_up = pose(br_a, down=.03, nod=-.20, lean=-.16)
# Parried out of the Downbeat: thrown back, and down on one knee, the drum on the ground before her.
pa_a = pose(down=.06, off=(0., -.28), lean=-.42, nod=-.30, rh=(.80, .06, 2.02), lh=(-.80, .06, 2.02), rb=(.62, -.40, .66), lb=(-.62, -.40, .66), rf=(.28, -.46, 0., -.4, 0.), lf=(-.26, .14, .12, .2, -.4), trail=-.35, tilt=.30)
kn_a = pose(down=.49, off=(0., .04), lean=.40, nod=.32, rh=(.44, .60, .94), lh=(-.60, .56, .86), rb=(-.45, .88, .10), lb=(.35, .90, -.12), rf=(.24, -.60, 0., -.15, 1.20), lf=(-.30, .20, 0., .25, 0.), rest=1.)
kn_b = pose(kn_a, down=.52, lean=.47, nod=.42, rh=(.44, .62, .90), lh=(-.60, .58, .82))
# Between two stages: beaters crossed over her head, boots down on the new beat.
gs_up = pose(down=.0, off=(.03, -.02), lean=-.12, nod=-.10, rh=(.30, .16, 2.22), lh=(-.30, .16, 2.22), rb=(-.35, .10, .93), lb=(.35, .10, .93), lf=(-.22, .20, .30, .15, -.1), rf=(.20, -.02, 0., -.3, 0.))
gs_hit = pose(gs_up, down=.19, off=(0., 0.), lean=.04, nod=.08, rh=(.16, .24, 2.02), lh=(-.16, .24, 2.02), rb=(-.72, .12, .68), lb=(.72, .12, .68), lf=(-.26, .12, 0., .2, 0.), rf=(.24, -.06, 0., -.3, 0.))
# At the start: her back to the ground, weary, drumming for nobody; then she has felt them.
TIRED = pose(down=.13, lean=.16, nod=.34, rh=(.90, .20, 1.36), lh=(-.90, .20, 1.36), rb=(-.25, .75, .60), lb=(.25, .75, .60), rf=(.21, -.03, 0., -.3, 0.), lf=(-.21, .03, 0., .3, 0.))
ha_stop = pose(TIRED, down=.09, lean=.04, nod=.10, rh=(.90, .16, 1.42), lh=(-.90, .16, 1.42), rb=(-.10, .75, .65), lb=(.10, .75, .65))
ha_look = pose(ha_stop, yaw=-.34, look=-1.05, nod=-.02)
fa_snap = pose(down=.03, lean=-.06, nod=-.10, rh=(.80, .10, 1.24), lh=(-.80, .10, 1.24), rb=(-.20, .92, .32), lb=(.20, .92, .32), rf=(.17, .0, 0., -.25, 0.), lf=(-.17, .0, 0., .25, 0.), trail=.2)
# The end: a beater goes up for the next beat, and there is none.
en_up = pose(down=.06, lean=-.05, nod=-.06, **HIGH_R, lh=(-.86, .22, 1.32), lb=(.40, .80, .30), rf=(.20, -.04, 0., -.25, 0.), lf=(-.20, .06, 0., .25, 0.))
en_left = pose(en_up, look=.85, yaw=.12, nod=.02, rh=(.95, .08, 1.62))
en_right = pose(en_up, look=-.85, yaw=-.12, nod=.02, rh=(.94, .10, 1.54))
en_low = pose(en_up, down=.08, lean=.06, nod=.30, rh=(.66, .16, 1.04), lh=(-.66, .16, 1.04), rb=(.10, .95, -.28), lb=(-.10, .95, -.28))
en_let = pose(en_low, drop=1.)
en_bend = pose(en_let, down=.40, off=(0., -.06), lean=.60, nod=.10, rh=(.52, .62, .82), lh=(-.52, .62, .82), rf=(.28, -.12, 0., -.4, .1), lf=(-.28, .06, 0., .4, 0.), rest=1.)
en_stand = pose(en_bend, down=.03, off=(0., -.10), lean=.0, nod=.22, rh=(.52, .08, 1.00), lh=(-.52, .08, 1.00), rf=(.20, -.12, 0., -.3, 0.), lf=(-.20, -.08, 0., .3, 0.))
en_free = pose(en_stand, down=.01, lean=-.14, nod=-.34, rh=(.62, .16, 1.10), lh=(-.62, .16, 1.10))

def key(at_, *changes):
    out = {}
    for c in changes:
        out.update(c)
    return out
TAKES = {
    # One beat each: they start where the other hand's stroke has just landed, and land on frame 25.
    "StrokeR": [(1, st_l, ""), (4, st_l, "line"), (14, wi_r, "smooth"), (18, wi_r, "line"), (25, st_r, "in"), (29, pose(st_r, rh=(.20, .96, 1.24), lean=.40), "out"), (41, pose(G, lean=.06), "smooth"), (49, G, "smooth")],
    "Downbeat": [(1, G, ""), (9, do_a, "out"), (25, do_up, "smooth"), (40, do_hold, "smooth"), (49, do_hit, "in"), (54, do_bounce, "out"), (62, do_bounce, "line"), (75, G, "smooth")],
    "Broadside": [(1, G, ""), (22, br_a, "out"), (42, br_b, "smooth"), (49, br_hit, "in"), (56, br_out, "out"), (73, G, "smooth")],
    "Slam": [(1, G, ""), (15, sl_up, "out"), (19, sl_up, "line"), (25, sl_hit, "in"), (31, sl_over, "out"), (49, G, "smooth")],
    "AboutTurn": [(1, G, ""), (13, tu_wind, "out"), (18, tu_wind, "line"), (25, tu_hit, "in"), (30, tu_over, "out"), (34, tu_over, "line"), (49, G, "smooth")],
    "Call": [(1, G, ""), (12, ca_wind, "smooth"), (25, ca_r, "in"), (38, ca_r, "line"), (49, G, "smooth")],
    "TripR": [(1, G, ""), (4, tr_a, "snap"), (8, tr_a, "line"), (13, tr_b, "smooth"), (20, G, "smooth")],
    "Lost": [(1, G, ""), (5, lo_a, "snap"), (10, lo_a, "line"), (25, re_a, "smooth")],
    "Reel": [(1, re_a, ""), (20, re_b, "smooth"), (28, re_b, "line"), (45, re_a, "smooth"), (53, re_a, "line")],
    "Find": [(1, re_a, ""), (9, fi_l, "in"), (15, fi_mid, "smooth"), (22, fi_r, "in"), (27, fi_mid, "smooth"), (31, fi_l, "in"), (34, fi_r, "in"), (43, fi_up, "out"), (49, br_hit, "in"), (55, br_out, "out"), (65, G, "smooth")],
    "Parried": [(1, do_hit, ""), (4, pa_a, "snap"), (9, pa_a, "line"), (21, kn_a, "in"), (25, kn_b, "out"), (31, kn_a, "smooth")],
    "Knee": [(1, kn_a, ""), (16, kn_b, "smooth"), (31, kn_a, "smooth")],
    "Rise": [(1, kn_a, ""), (13, pose(sl_hit, rh=(.70, .40, 1.20), lh=(-.70, .40, 1.20)), "smooth"), (25, G, "smooth")],
    "Halt": [(1, pose(TIRED, **HIT), ""), (5, ha_stop, "snap"), (26, ha_stop, "line"), (38, ha_look, "smooth"), (56, ha_look, "line")],
    "Face": [(1, ha_look, ""), (8, fa_snap, "snap"), (24, fa_snap, "line"), (38, br_b, "out"), (43, br_b, "line"), (49, br_hit, "in"), (56, br_out, "out"), (73, G, "smooth")],
    "LetGo": [(1, G, ""), (10, en_up, "out"), (34, en_up, "line"), (50, en_left, "smooth"), (60, en_left, "line"), (78, en_right, "smooth"), (86, en_right, "line"), (106, en_low, "smooth"), (112, en_low, "line"),
              (120, en_let, "line"), (142, en_bend, "smooth"), (148, en_bend, "line"), (168, en_stand, "smooth"), (176, en_stand, "line"), (190, en_free, "smooth"), (205, en_free, "line")],
}
def beaten(u, hit, up, high):
    """The arm that strikes at the end of this beat: up it stays, higher still, and down."""
    keys = [(0., up, ""), (.52, up, "line"), (.76, high, "smooth"), (1., hit, "in")]
    for (t0, a, _), (t1, b, ease) in zip(keys, keys[1:]):
        if u <= t1:
            return {k: tuple(p + (q - p) * EASED[ease]((u - t0) / (t1 - t0)) for p, q in zip(a[k], b[k])) for k in a}
def back_up(u, hit, up):
    w = EASED["smooth"](clamp(u / .50))
    return {k: tuple(p + (q - p) * w for p, q in zip(hit[k], up[k])) for k in hit}
STANDS = .40                                                            # this much of a beat she stands; in the rest she takes the next step. The game moves her the same way
def marching(base, reach, high, dip, up, tall):
    """Two beats: the right boot and the right beater come down on the first, the left ones on the second."""
    out = []
    for f in range(49):
        beat, u = divmod((f % 48) / 24, 1.)
        s = EASED["smooth"](clamp((u - STANDS) / (1 - STANDS)))
        lands = "l" if beat == 0 else "r"                              # this one is in the air now and comes down on the next beat
        stays = "r" if lands == "l" else "l"
        q = 1 if lands == "r" else -1
        p = dict(base)
        x, y, _, o, _ = base[lands + "f"]
        w = clamp((u - STANDS * .7) / (1 - STANDS * .7))
        p[lands + "f"] = (x, y * .3 - reach + 2 * reach * s, high * sin(pi * w) ** 1.3, o, .55 * (1 - s) * clamp((u - .1) / .3) * (reach > 0) - .22 * sin(pi * w))
        x, y, _, o, _ = base[stays + "f"]
        p[stays + "f"] = (x, y * .3 + reach - 2 * reach * s, 0., o, 0.)
        drop = math.exp(-u * 5.5) * cos(u * 9)
        rise_ = sin(pi * clamp((u - .30) / .70))
        p.update(down=base["down"] + dip * drop - tall * rise_ + (.03 if reach else 0), lean=base["lean"] + .05 * drop - .03 * rise_, yaw=base["yaw"] + q * .10 * (1 - 2 * s), roll=-q * .035 * rise_, off=(-q * .030 * rise_, 0.), nod=base["nod"] + .05 * drop, trail=.10 * (reach > 0) * s)
        hit = {"r": dict(rh=HIT["rh"], rb=HIT["rb"]), "l": dict(lh=HIT_L["lh"], lb=HIT_L["lb"])}
        ups = {"r": dict(rh=up[0], rb=up[1]), "l": dict(lh=(-up[0][0], *up[0][1:]), lb=(-up[1][0], *up[1][1:]))}
        highs = {"r": dict(rh=up[2], rb=up[3]), "l": dict(lh=(-up[2][0], *up[2][1:]), lb=(-up[3][0], *up[3][1:]))}
        p.update(beaten(u, hit[lands], ups[lands], highs[lands]))
        p.update(back_up(u, hit[stays], ups[stays]))
        out.append(p)
    return out
BRISK = (UP_R["rh"], UP_R["rb"], HIGH_R["rh"], HIGH_R["rb"])
WEARY = ((.90, .20, 1.36), (-.25, .75, .60), (.92, .18, 1.40), (-.20, .70, .68))
def rolling():
    """The roll: both beaters going as fast as they can, four strokes to a beat."""
    out = []
    for f in range(25):
        t = (f % 24) / 12
        p = pose(down=.13 + .012 * sin(t * 4 * pi), lean=-.10, nod=-.20 + .02 * sin(t * 2 * pi), roll=.025 * sin(t * 2 * pi), look=.05 * sin(t * pi), rf=(.28, -.06, 0., -.35, 0.), lf=(-.28, .08, 0., .35, 0.))
        for hand, stick, ph, q in (("rh", "rb", 0., 1), ("lh", "lb", .5, -1)):
            k = abs(sin(pi * (t + ph))) ** 1.4
            a, b = (HIT["rh"], (.90, .20, 1.34)), (HIT["rb"], (-.36, .80, .20))
            p[hand] = tuple((q if i == 0 else 1) * lerp(a[0][i], a[1][i], k) for i in range(3))
            p[stick] = tuple((q if i == 0 else 1) * lerp(b[0][i], b[1][i], k) for i in range(3))
        out.append(p)
    return out
def stamping():
    out = []
    for f in range(49):
        beat, u = divmod((f % 48) / 24, 1.)
        a, b = (gs_hit, gs_up) if beat == 0 else (mirrored(gs_hit), mirrored(gs_up))
        c = mirrored(gs_hit) if beat == 0 else gs_hit
        w = EASED["smooth"](clamp((u - .15) / .45))
        p = mix_(a, b, w) if u < .72 else mix_(b, c, EASED["in"]((u - .72) / .28))
        out.append(p)
    return out
def at(keys, f):
    for (t0, a, _), (t1, b, ease) in zip(keys, keys[1:]):
        if f <= t1:
            return mix_(a, b, EASED[ease]((f - t0) / (t1 - t0)))
    return keys[-1][1]
FRAMES = {n: [at(k, f) for f in range(1, k[-1][0] + 1)] for n, k in TAKES.items()}
FRAMES["March"] = marching(G, .40, .20, .075, BRISK, .045)
FRAMES["Mark"] = marching(G, 0., .20, .070, BRISK, .035)
FRAMES["Tired"] = marching(TIRED, 0., .035, .030, WEARY, .0)
FRAMES["Roll"] = rolling()
FRAMES["Stamp"] = stamping()
for n, m in (("StrokeR", "StrokeL"), ("AboutTurn", "AboutTurnL"), ("Call", "CallL"), ("TripR", "TripL")):
    FRAMES[m] = [mirrored(p) for p in FRAMES[n]]
LOOPS = ("March", "Mark", "Tired", "Roll", "Stamp", "Reel", "Knee")
CHAINED = {"Find": "Reel", "Rise": "Knee", "Reel": None}

rig.animation_data_create()
chosen = {k.split(":")[0] for k in ONLY} if ONLY else None
for name, poses in FRAMES.items():
    if chosen and name not in chosen and name != "Mark":
        continue
    lead = poses[:-1] * 3 if name in LOOPS else (FRAMES[CHAINED[name]][:29] if CHAINED.get(name) else []) or [poses[0]] * 30
    for t in COAT + [FLAG_S, PLUME_S, PLAIT_S]:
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
def worst(found):
    out = {}
    for n, f, s, d in found:
        if (n, s) not in out or d > out[(n, s)][1]:
            out[(n, s)] = (f, d)
    return sorted(out.items(), key=lambda k: -k[1][1])[:14]
print("TAKES", {n: round((len(p) - 1) / 24, 2) for n, p in FRAMES.items()}, "beats")
print("STRIDE", .40 * 2, "a beat, standing for", STANDS)
print("BEATERS LOWEST", {n: z for n, z in lows.items() if z < .06})
print("LEGS TOO LONG", worst(stretched))
print("WRISTS", worst([(n, f, s, round(abs(d - 1.57), 2)) for n, f, s, d in cramped]))

# The drum by itself, its middle at 0: what is left of her.
lone = []
shape_drum(lone, None)
lone_skin = []
for q in (1, -1):
    shape_skin(q, lone_skin, lone_skin, None)
lone_drum = joined(lone + [o for o in lone_skin], "WarDrum")
for v in lone_drum.data.vertices:
    v.co -= DRUM_
if not ONLY:
    bpy.ops.object.select_all(action="DESELECT")
    lone_drum.select_set(True)
    bpy.context.view_layer.objects.active = lone_drum
    bpy.ops.export_scene.fbx(filepath=str(ROOT / "WarDrum.fbx"), use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL", bake_anim=False, mesh_smooth_type="FACE", colors_type="LINEAR")
clips = {a.name: a for a in bpy.data.actions}
if PREVIEW:
    Path(PREVIEW).mkdir(parents=True, exist_ok=True)
NAMES = ("DC_Mantle", "DC_Drum", "DC_Strap", "DC_Skin_r", "DC_Skin_l", "DC_Light_r", "DC_Light_l", "DC_Heart")
made = finish_parts(ROOT if not ONLY else Path(PREVIEW), "DrumCaptain", rig, {"DC_Body": BODY, **{n: part(n) for n in NAMES}}, actions=None if ONLY else clips)

if PREVIEW:
    look = Look(rig, made, (640, 760), .007)
    dusk("dfe8f4")
    lone_drum.hide_render = True
    VIEWS = {"front": ("Mark", 14, 0), "quarter": ("Mark", 1, 40), "side": ("Mark", 14, 90), "back": ("Mark", 14, 180), "face": ("Mark", 14, 12), "drum": ("Mark", 14, 62), "game": ("Mark", 1, 25), "gameback": ("Mark", 14, 215), "bare": ("Mark", 14, 160)}
    def shoot(name, take, f, yaw, bare=False):
        rig.animation_data.action = clips[take]
        bpy.context.scene.frame_set(f)
        bpy.context.view_layer.update()
        look.show(*[k for k in made if not (bare and k == "DC_Mantle")])
        if name.startswith("game"):
            look.size(960, 540)
            look.game(name, yaw, at=(0, 0, 1.2), fov=20.)
            return
        near = {"face": (.80, V((0, .05, 2.03))), "drum": (1.35, V((.10, .50, 1.20)))}.get(name)
        look.size(*((640, 640) if near else (640, 760)))
        cam, a, b = look.cam, radians(yaw), radians((8 if name in VIEWS else 24) if name != "drum" else 22)
        d = V((sin(a) * cos(b), cos(a) * cos(b), sin(b)))
        focus = near[1] if near else V((0, 0, 1.50))
        cam.data.type, cam.data.ortho_scale = "ORTHO", near[0] if near else 3.7 if name in VIEWS else 4.0
        cam.location, cam.rotation_euler = focus + d * 12, (-d).to_track_quat("-Z", "Y").to_euler()
        s = V((sin(a - .75), cos(a - .75), 1.15)).normalized()
        look.sun.rotation_euler = (-s).to_track_quat("-Z", "Y").to_euler()
        bpy.context.scene.render.filepath = str(Path(PREVIEW) / f"{name}.png")
        bpy.ops.render.render(write_still=True)
    if ONLY:
        for k in ONLY:
            if ":" in k:
                take, f, yaw = k.split(":")
                shoot(f"{take}_{int(f):03d}_{yaw}", take, int(f), float(yaw))
            else:
                shoot(k, *VIEWS[k], bare=k == "bare")
    else:
        for name, v in VIEWS.items():
            shoot(name, *v, bare=name == "bare")
if not ONLY:
    reopened(ROOT, "DrumCaptain", list(BONE), list(clips))
    print("PASS")
