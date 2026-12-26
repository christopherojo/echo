"""The Cablewright: an old rigger with a bridge's wheel on the back, all its takes, and the bridge pin it throws.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- preview <folder> [only=front,Cast:20:40,...]]
figure.py is the body; this file is how it moves, the export and the pictures. Everything stays in place: the game moves it.
It faces +Y with its right at +X. 30 frames a second, frame 1 is time 0; the times are those in Assets/Echo/Config/Cablewright.asset.
Writes Cablewright.fbx (CW_Body, CW_Coil: the cable that is wound in, CW_Hub: where to hit), Cablewright_Animations.fbx,
Cablewright.materials.json, BridgePin.fbx (its eye at 0, pointing down) and Cablewright.blend.
The wheel's turning and the cable that is out are the game's: Assets/Echo/Scripts/Runtime/Bosses/Cablewright.cs.
"""
import sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parent / "LanternKeeper"))
from keeperkit import *
import keeperkit

LIGHTS.clear()
LIGHTS.update(echo=("a86bff", 2.4, 1.), hub=("ffe2a0", 2.3, 1.))
start("CW", "a86bff", 207)
lights("CW_")
ONLY = next((a[5:].split(",") for a in sys.argv if a.startswith("only=")), None)
exec(compile((ROOT / "figure.py").read_text(encoding="utf-8"), "figure.py", "exec"))

rz, rx, ry = (lambda t: Matrix.Rotation(t, 3, "Z")), (lambda t: Matrix.Rotation(t, 3, "X")), (lambda t: Matrix.Rotation(t, 3, "Y"))
# down: crouch. off: hips aside, ahead. yaw: chest, + to its left. lean: forward. roll: over to its left. look, nod: the head.
# rh, lh: its fists. ro, lo: how far they are open. pin: the eye of the pin from the right fist; pd: where the pin points.
# orb: whirled beside it on a bit of cable (length, angle from ahead upward). stand: the pin still stands in the ground beside it.
# rf, lf: x, y, height, turned out, heel up. trail: the coat blown back. spin: all of it turned round.
GUARD = dict(down=.09, off=(0., 0.), yaw=-.32, lean=.13, roll=0., look=.18, nod=.02, rh=(.56, -.02, 1.08), lh=(-.33, .46, 1.24), ro=0., lo=0., pin=(0., 0., 0.), pd=(.30, -.50, -.81),
             orb=(0., -2.05), stand=0., rf=(.29, -.25, 0., -.42, 0.), lf=(-.24, .25, 0., .12, 0.), trail=0., spin=0.)
def pose(base=GUARD, **changes):
    assert set(changes) <= set(GUARD), changes
    return {**base, **changes}
def mirrored(p):
    n = lambda v: (-v[0], *v[1:])
    foot = lambda f: (-f[0], f[1], f[2], -f[3], f[4])
    return {**p, "off": n(p["off"]), "yaw": -p["yaw"], "roll": -p["roll"], "look": -p["look"], "rh": n(p["lh"]), "lh": n(p["rh"]), "rf": foot(p["lf"]), "lf": foot(p["rf"])}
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
    """Two joints that hang: a tail of the coat, or a braid. They lag behind and swing past where they should hang."""
    def __init__(self, names, end, spring, damp=.58, coat_=True):
        self.names, self.spring, self.damp, self.coat = names, spring, damp, coat_
        self.rest = [BONE[n] for n in names] + [end]
        self.out = V((self.rest[0].x, self.rest[0].y, 0)).normalized()
        self.p = self.v = None
    def step(self, m, wind, sub=4):
        self.top, self.away = m @ self.rest[0], (m.to_3x3() @ self.out).normalized()
        want = [self.top]
        for i in (1, 2):
            fall = self.rest[i] - self.rest[i - 1]
            d = (m.to_3x3() @ fall).normalized()
            if not self.coat:
                d = (d * .45 + V((0, 0, -1))).normalized()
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
BRAIDS = [Strand(("Braid" + side(q), "BraidLow" + side(q)), V((q * .086, .240, 1.37)), 13., .42, False) for q in (1, -1)]

stretched, lows = [], {}
UP_ARM, LOW_ARM, THIGH, SHIN = SHO.z - ELB.z, ELB.z - FIST.z, LEG.z - KNE.z, KNE.z - ANK.z
STAND = V((.66, .46, .62))
def put(p, name, bake=True):
    """Poses every bone for one frame."""
    global SPUN, BAKE
    BAKE = bake
    SPUN = rz(p["spin"])
    hip = V((p["off"][0], p["off"][1] - p["lean"] * .16, HIPS.z - p["down"]))
    chest_ = rz(p["yaw"]) @ ry(-p["roll"]) @ rx(-p["lean"])
    hips_ = rz(p["yaw"] * .5) @ ry(-p["roll"] * .5) @ rx(-p["lean"] * .30)
    up = hip + hips_ @ (WAIST - HIPS)
    on_chest = lambda v: up + chest_ @ (V(v) - WAIST)
    setbone("Hip", hip, hips_)
    setbone("Torso", up, chest_)
    neck, face_ = on_chest(NECK_), rz(p["yaw"] * .25 + p["look"]) @ ry(-p["roll"] * .3) @ rx(-p["lean"] * .35 - p["nod"])
    setbone("Head", neck, face_)
    setbone("Wheel", on_chest(HUB), chest_)
    setbone("PinB", hip + hips_ @ (BONE["PinB"] - HIPS), hips_ @ ry(-.10) @ rx(.22))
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
        legs += [(joint, knee, .140), (knee, foot_, .135), (sole + turn_ @ V((0, -.05, .06)), sole + turn_ @ V((0, .12, .05)), .125)]
        shoulder = on_chest(m_(SHO, q))
        target = V(p["rh"] if q > 0 else p["lh"])
        if (target - shoulder).length > (UP_ARM + LOW_ARM) * .995:
            target = shoulder + (target - shoulder).normalized() * (UP_ARM + LOW_ARM) * .995
        elbow, _ = limb(shoulder, target, V((q * .85, -.42, -.70)), UP_ARM, LOW_ARM, "Upper" + s, "Lower" + s)
        turn_ = V((0, 0, -1)).rotation_difference(target - elbow).to_matrix() @ rz(-q * .5)
        setbone("Hand" + s, target, turn_)
        fingers_of(q, target, turn_, p["ro"] if q > 0 else p["lo"])
        if q > 0:
            fist = target
    # The pin hangs from its eye: in the fist, on a bit of whirling cable, or still in the ground.
    length, angle = p["orb"]
    k = clamp(length / .30)
    whirl = V((.10, cos(angle), sin(angle))).normalized()
    eye, way = fist + V(p["pin"]) + whirl * length, V(p["pd"]).normalized().lerp(whirl, k).normalized()
    eye, way = eye.lerp(STAND, p["stand"]), way.lerp(V((.05, .16, -1)).normalized(), p["stand"]).normalized()
    setbone("Pin", eye, V((0, 0, -1)).rotation_difference(way).to_matrix())
    if p["stand"] < .5:
        lows[name] = min(lows.get(name, 9), round((eye + way * PIN_LONG).z, 2))
    m = Matrix.Translation(hip) @ (rz(p["yaw"] * .55) @ ry(-p["roll"] * .4) @ rx(-p["lean"] * .22)).to_4x4() @ Matrix.Translation(-HIPS)
    gust = V((.06 * sin(frame * 2 * pi / 40), .06 * sin(frame * 2 * pi / 20 + 1), 0)) if name in ("Guard", "Hold", "Taut") else V((0, 0, 0))
    blow = V((.55 * p["roll"], -.06 - 1.1 * p["trail"], .30 * max(0., p["trail"] - .15)))
    for i, t in enumerate(COAT):
        t.step(m, blow + gust * (.6 + .4 * sin(i * 1.7)))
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
    inside = chest_.transposed()
    for t in BRAIDS:
        t.step(hm, V((0, -.5 * p["trail"], 0)))
        for _ in range(2):
            for i, least in ((1, .235), (2, .265)):
                # Never into its own breast.
                local = inside @ (t.at[i] - up)
                if local.y < least:
                    t.at[i] += chest_ @ V((0, least - local.y, 0))
            t.lengths()
        t.bake(hm)

# ---- poses --------------------------------------------------------------------------------------------------------------------------
G = GUARD
breath = pose(down=.115, lean=.16, rh=(.56, -.03, 1.05), lh=(-.33, .45, 1.21), nod=.05)
TAUT = pose(down=.17, off=(0., -.10), yaw=-.22, lean=-.10, look=.10, nod=.10, rh=(.20, .50, 1.30), lh=(-.12, .66, 1.32), rf=(.32, -.34, 0., -.50, 0.), lf=(-.27, .34, 0., .10, 0.))
taut2 = pose(TAUT, down=.20, off=(0., -.13), lean=-.15, rh=(.20, .47, 1.27), lh=(-.12, .64, 1.29))
hold1 = pose(down=.13, lean=.24, yaw=0., look=0., nod=.22, rh=(.60, .16, 1.70), lh=(-.60, .16, 1.70), stand=1., rf=(.30, -.06, 0., -.35, 0.), lf=(-.30, .06, 0., .35, 0.))
hold2 = pose(hold1, down=.17, lean=.28, rh=(.60, .16, 1.655), lh=(-.60, .16, 1.655), nod=.27)
# The entrance: looks round, heaves the bridge's cable off its shoulders and lays it aside, pulls the pin out of the ground and whirls it once.
en_look = pose(hold1, look=.55, nod=-.12, yaw=.12)
en_up = pose(hold1, down=.05, lean=.02, look=.25, nod=-.10, rh=(.42, .26, 2.16), lh=(-.50, .26, 2.18))
en_lay = pose(hold1, down=.30, lean=.46, yaw=.85, look=.10, nod=.20, off=(-.06, .04), rh=(-.36, .74, .92), lh=(-.74, .36, .94), lf=(-.38, .24, 0., .5, 0.))
en_let = pose(en_lay, down=.24, lean=.34, ro=.8, lo=.8, rh=(-.30, .70, 1.02), lh=(-.70, .36, 1.04))
en_grab = pose(hold1, down=.34, lean=.62, yaw=.10, look=-.30, nod=.18, off=(.08, .02), rh=(.655, .455, .64), lh=(-.40, .02, 1.02), rf=(.34, .10, 0., -.3, 0.), lf=(-.28, -.18, 0., .3, .2))
en_pull = pose(en_grab, down=.12, lean=.10, stand=0., yaw=-.40, look=.10, nod=0., rh=(.62, .10, 1.34), pd=(.10, .30, -.95), rf=(.34, -.10, 0., -.4, 0.))
en_whirl = pose(down=.12, lean=.04, yaw=-.35, rh=(.56, .06, 1.52), lh=(-.42, .30, 1.20), orb=(.34, -2.05))
en_whirl2 = pose(en_whirl, orb=(.40, -2.05 - 4 * pi))
# Cast: whirled beside it, faster and faster; weight back, and then all of it behind the pin.
ca_a = pose(down=.13, off=(.03, -.10), yaw=-.62, lean=-.08, look=.42, rh=(.58, -.06, 1.50), lh=(-.30, .56, 1.42), orb=(.34, -2.05 - 1.4 * pi), rf=(.30, -.30, 0., -.6, 0.), lf=(-.22, .30, 0., .1, 0.))
ca_b = pose(ca_a, down=.24, off=(.04, -.22), yaw=-.95, lean=-.20, look=.70, rh=(.52, -.26, 1.62), lh=(-.12, .66, 1.52), orb=(.42, -2.05 - 3.4 * pi), lf=(-.22, .36, .06, .05, -.25))
ca_c = pose(down=.26, off=(0., .22), yaw=.62, lean=.46, look=-.40, nod=-.20, rh=(.16, .92, 1.46), lh=(-.52, -.14, 1.06), ro=.9, orb=(.30, 1.0 - 4 * pi), rf=(.24, -.40, 0., -.5, .75), lf=(-.22, .60, 0., .05, 0.), trail=.35)
ca_d = pose(ca_c, down=.30, off=(0., .24), yaw=.80, lean=.54, rh=(.02, .84, 1.12))
cb_a = pose(TAUT, down=.18, yaw=-.70, lean=.06, look=.50, rh=(.44, -.18, 1.02), lh=(-.20, .60, 1.34), pd=(.2, -.3, -.93))
cb_b = pose(ca_b, orb=(.40, -2.05 - 2.4 * pi))
cb_c = pose(ca_c, orb=(.30, 1.0 - 4 * pi))
# Round, the pin to its right: hangs out over the line and skids round.
RUN = pose(down=.27, off=(-.22, .02), yaw=-1.02, lean=.02, roll=.44, look=.80, nod=.05, rh=(.62, .22, 1.18), lh=(.40, .44, 1.24), rf=(.12, -.12, 0., -.2, 0.), lf=(-.26, .26, 0., .1, 0.), trail=.55)
ro_wind = pose(TAUT, down=.24, off=(.08, -.06), yaw=-.95, lean=.10, roll=-.10, look=.95, rh=(.60, .34, 1.26), lh=(.34, .54, 1.30), rf=(.30, -.12, 0., -.5, 0.), lf=(-.26, .20, 0., .2, 0.), trail=.0)
ro_set = pose(RUN, down=.33, off=(-.10, -.10), roll=.26, trail=.05, rf=(.16, -.30, 0., -.3, .35), lf=(-.24, .24, 0., .1, 0.))
# Ripple: both arms up to the sky, and the whole back comes down with them.
ri_up = pose(TAUT, down=.03, off=(0., -.06), yaw=0., lean=-.26, look=0., nod=-.12, rh=(.17, .12, 2.26), lh=(-.17, .16, 2.26), rf=(.28, -.24, 0., -.4, .22), lf=(-.26, .22, 0., .2, .10))
ri_hold = pose(ri_up, lean=-.32, off=(0., -.10), rh=(.17, .02, 2.26), lh=(-.17, .06, 2.26))
ri_hit = pose(TAUT, down=.42, off=(0., .06), yaw=0., lean=.74, look=0., nod=-.30, rh=(.18, .80, .62), lh=(-.18, .80, .62), rf=(.32, -.36, 0., -.4, .5), lf=(-.29, .36, 0., .2, 0.), trail=.35)
ri_over = pose(ri_hit, down=.45, lean=.80, trail=.0, rh=(.18, .78, .54), lh=(-.18, .78, .54))
# Zip: folds up small, the wheel over its head; flies stretched out; tears the pin out as it gets up.
zi_low = pose(TAUT, down=.44, off=(0., -.06), yaw=0., lean=.92, look=0., nod=-.55, rh=(.16, .74, .92), lh=(-.14, .82, .98), rf=(.28, -.40, 0., -.3, .6), lf=(-.26, .26, 0., .1, .1), trail=.0)
zi_deep = pose(zi_low, down=.50, off=(0., -.14), lean=1.02)
zi_fly = pose(TAUT, down=.24, off=(0., .10), yaw=0., lean=1.18, look=0., nod=-.75, rh=(.14, 1.10, 1.12), lh=(-.12, 1.16, 1.16), rf=(.20, -.62, .30, -.1, 1.0), lf=(-.18, -.44, .22, .1, .9), trail=1.3)
zi_land = pose(TAUT, down=.46, off=(0., -.02), yaw=.10, lean=.60, look=0., nod=-.10, rh=(.10, .84, .56), lh=(-.12, .82, .60), rf=(.32, -.34, 0., -.4, .4), lf=(-.32, .42, 0., .2, 0.), trail=-.25)
zi_tear = pose(zi_land, down=.10, off=(0., -.08), lean=-.14, yaw=-.45, look=.30, rh=(.50, .20, 1.66), lh=(-.30, .40, 1.40), pd=(.15, .75, -.45), trail=.2, rf=(.31, -.30, 0., -.45, 0.), lf=(-.26, .30, 0., .1, 0.))
# Haul: throws itself back and brings the line in hand over hand.
ha_back = pose(TAUT, down=.32, off=(0., -.24), lean=-.36, yaw=-.40, look=.25, nod=.20, rh=(.24, .28, 1.16), lh=(-.08, .60, 1.22), lf=(-.27, .42, 0., .1, -.25), rf=(.32, -.36, 0., -.5, 0.))
ha_a = pose(ha_back, yaw=.35, look=-.20, rh=(.16, .62, 1.26), lh=(-.34, .10, 1.10), lean=-.28)
ha_b = pose(ha_back, yaw=-.55, look=.35, rh=(.38, .06, 1.10), lh=(-.06, .58, 1.28), lean=-.34)
ha_got = pose(G, down=.16, off=(0., -.10), lean=-.08, yaw=-.50, rh=(.58, .12, 1.30), pd=(.2, .4, -.9))
# Cuff: the pin gripped short behind the hip, then flat across before it; and back again.
cu_wind = pose(down=.23, off=(.05, -.10), yaw=-1.06, lean=.18, look=.80, rh=(.56, -.42, 1.02), lh=(-.02, .60, 1.28), pd=(.42, -.88, -.20), rf=(.32, -.34, 0., -.7, 0.), lf=(-.24, .28, 0., .1, .1))
cu_hold = pose(cu_wind, down=.27, yaw=-1.20, rh=(.52, -.46, 1.02))
cu_mid = pose(down=.24, off=(0., .12), yaw=.10, lean=.28, look=0., rh=(.40, .70, 1.14), lh=(-.50, .12, 1.14), pd=(.42, .90, -.06), rf=(.28, -.36, 0., -.5, .55), lf=(-.24, .48, 0., .1, 0.), trail=.3)
cu_end = pose(cu_mid, yaw=1.02, look=-.65, rh=(-.32, .62, 1.18), lh=(-.60, -.16, 1.10), pd=(-.92, .34, .06), trail=.35)
cu_over = pose(cu_end, yaw=1.18, rh=(-.42, .50, 1.20), pd=(-.97, .02, .08), trail=.0)
cw_wind = pose(cu_over, down=.28, off=(-.05, .02), yaw=1.30, look=-.85, rh=(-.44, .44, 1.26), pd=(-.90, -.35, .16))
cw_mid = pose(cu_mid, off=(0., .16), lf=(-.26, .20, 0., .3, .3), rf=(.28, .34, 0., -.2, 0.), rh=(.20, .84, 1.16), pd=(.02, 1., -.04))
cw_end = pose(cw_mid, yaw=-.98, look=.60, rh=(.78, .34, 1.20), lh=(-.20, .52, 1.20), pd=(.95, .20, .02), trail=.35)
cw_over = pose(cw_end, yaw=-1.14, rh=(.80, .16, 1.18), pd=(.92, -.30, -.06), trail=.0)
# Shove: the wheel dips, and it goes once round behind it.
sh_dip = pose(down=.32, off=(0., -.05), yaw=.80, lean=.50, look=-.30, rh=(.34, .52, 1.16), lh=(-.42, .30, 1.02), pd=(.4, .5, -.55), rf=(.32, -.24, 0., -.2, .2), lf=(-.32, .22, 0., .3, 0.))
sh_go = pose(sh_dip, down=.30, yaw=-.30, lean=.66, spin=-pi, trail=.3, rf=(.34, -.10, 0., -.3, .3), lf=(-.32, .14, 0., .3, 0.))
sh_end = pose(sh_go, yaw=-.60, lean=.44, spin=-2 * pi, trail=.0)
sh_done = pose(G, spin=-2 * pi)
# Gather: takes everything in, and its wheel runs up.
ga_in = pose(down=.36, off=(0., -.04), yaw=0., lean=.56, look=0., nod=.25, rh=(.20, .46, 1.12), lh=(-.20, .46, 1.12), pd=(.5, .3, -.8), rf=(.34, -.14, 0., -.4, 0.), lf=(-.34, .14, 0., .4, 0.))
ga_out = pose(ga_in, down=.12, off=(0., .04), lean=-.30, nod=-.35, rh=(.86, .02, 1.36), lh=(-.86, .06, 1.40), pd=(.75, -.2, -.6), lo=.7, trail=.25)
# Reel: struck back off its line, arms wide.
re_hit = pose(down=.14, off=(0., -.26), yaw=.35, lean=-.52, look=-.30, nod=-.30, rh=(.74, .16, 1.60), lh=(-.76, .10, 1.42), lo=1., pd=(.8, .3, .2), rf=(.30, -.48, 0., -.5, 0.), lf=(-.28, .20, .08, .1, -.4), trail=-.3)
re_sway = pose(down=.26, off=(-.05, -.14), yaw=.20, lean=.22, roll=.10, look=-.15, nod=.42, rh=(.60, .12, 1.04), lh=(-.52, .18, .92), lo=.6, pd=(.35, .30, -.85), rf=(.34, -.34, 0., -.5, 0.), lf=(-.32, .16, 0., .3, 0.))
re_sway2 = pose(re_sway, down=.29, off=(.06, -.12), roll=-.10, yaw=.05, nod=.48)
# Nailed: jerked round to the pin by its own line, then it strains at it with its whole back.
na_jerk = pose(TAUT, down=.22, off=(0., .20), yaw=.75, lean=.62, look=-.50, nod=-.10, rh=(.12, .98, 1.12), lh=(-.70, -.02, 1.36), lo=.9, rf=(.26, -.46, 0., -.4, .8), lf=(-.26, .44, 0., .1, 0.), trail=-.35)
na_pull = pose(TAUT, down=.36, off=(0., -.30), yaw=-.15, lean=-.46, look=.08, nod=.36, rh=(.13, .40, 1.12), lh=(-.13, .52, 1.14), rf=(.34, -.10, 0., -.4, 0.), lf=(-.33, .32, 0., .2, -.22))
na_give = pose(na_pull, down=.26, off=(0., -.02), lean=.14, nod=.10, rh=(.13, .72, 1.12), lh=(-.13, .80, 1.14), lf=(-.33, .32, 0., .2, 0.))
nb_pull = pose(down=.20, off=(0., -.04), yaw=0., lean=-.08, look=.25, nod=.10, rh=(.88, .16, 1.50), lh=(-.88, .16, 1.50), rf=(.36, -.04, 0., -.5, 0.), lf=(-.36, .04, 0., .5, 0.))
nb_sag = pose(nb_pull, down=.31, lean=.24, look=-.20, nod=.45, rh=(.90, .20, 1.34), lh=(-.90, .20, 1.34))
# The end: it reaches back for the bridge, not for the pin; stands up straight; opens its hand.
en1 = pose(down=.18, off=(0., -.10), yaw=.55, lean=.10, look=.35, nod=.0, rh=(.50, .20, 1.10), lh=(-.62, -.42, 1.30), lo=.9, pd=(.3, .2, -.9), rf=(.30, .10, 0., -.3, 0.), lf=(-.28, -.22, 0., .5, .2))
en2 = pose(en1, lh=(-.66, -.46, 1.36), look=.55)
en3 = pose(down=.03, off=(0., 0.), yaw=0., lean=-.06, look=0., nod=-.22, rh=(.52, .26, 1.16), lh=(-.46, .10, .98), lo=.6, pd=(.15, .2, -.95), rf=(.20, -.05, 0., -.3, 0.), lf=(-.20, .05, 0., .3, 0.))
en4 = pose(en3, ro=1., lo=1., rh=(.56, .30, 1.20), lean=-.14, nod=-.34, stand=1.)

TAKES = {
    "Guard": [(1, G, ""), (21, breath, "smooth"), (41, G, "smooth")],
    "Taut": [(1, TAUT, ""), (15, taut2, "smooth"), (29, TAUT, "smooth")],
    "Hold": [(1, hold1, ""), (31, hold2, "smooth"), (61, hold1, "smooth")],
    "Entrance": [(1, hold1, ""), (14, en_look, "smooth"), (24, en_look, "line"), (36, en_up, "smooth"), (52, en_lay, "smooth"), (58, en_let, "smooth"), (71, en_grab, "smooth"), (76, en_grab, "line"), (83, en_pull, "out"), (87, en_whirl, "smooth"), (102, en_whirl2, "line"), (109, pose(G, orb=(0., -2.05 - 4 * pi)), "smooth")],
    "Cast": [(1, G, ""), (11, ca_a, "smooth"), (24, ca_b, "line"), (29, ca_c, "in"), (33, ca_d, "out"), (43, pose(TAUT, orb=(0., 1. - 4 * pi)), "smooth")],
    "CastAgain": [(1, TAUT, ""), (6, cb_a, "out"), (17, cb_b, "line"), (22, cb_c, "in"), (26, pose(ca_d, orb=(.3, 1. - 4 * pi)), "out"), (36, pose(TAUT, orb=(0., 1. - 4 * pi)), "smooth")],
    "Lean": [(1, TAUT, ""), (12, ro_wind, "smooth"), (23, ro_set, "smooth")],
    "Ripple": [(1, TAUT, ""), (12, ri_up, "out"), (18, ri_hold, "smooth"), (22, ri_hit, "in"), (27, ri_over, "out"), (36, ri_over, "line"), (52, TAUT, "smooth")],
    "Zip": [(1, TAUT, ""), (14, zi_low, "smooth"), (23, zi_deep, "smooth"), (25, zi_fly, "snap")],
    "ZipFly": [(1, zi_fly, ""), (5, pose(zi_fly, down=.22, rf=(.20, -.60, .34, -.1, 1.0)), "smooth"), (9, zi_fly, "smooth")],
    "ZipEnd": [(1, zi_fly, ""), (4, zi_land, "snap"), (9, zi_land, "line"), (14, zi_tear, "out"), (24, G, "smooth")],
    "Haul": [(1, TAUT, ""), (12, ha_back, "out"), (19, ha_a, "smooth")],
    "HaulPull": [(1, ha_a, ""), (7, ha_b, "smooth"), (13, ha_a, "smooth")],
    "HaulEnd": [(1, ha_a, ""), (5, ha_got, "out"), (12, G, "smooth")],
    "Cuff": [(1, G, ""), (12, cu_wind, "out"), (17, cu_hold, "smooth"), (20, cu_mid, "in"), (23, cu_end, "out"), (27, cu_over, "out"), (29, cu_over, "line"), (38, G, "smooth")],
    "CuffBack": [(1, cu_over, ""), (11, cw_wind, "smooth"), (16, cw_mid, "in"), (19, cw_end, "out"), (23, cw_over, "out"), (26, cw_over, "line"), (36, G, "smooth")],
    "Shove": [(1, G, ""), (11, sh_dip, "out"), (15, sh_dip, "line"), (19, sh_go, "in"), (23, sh_end, "out"), (26, sh_end, "line"), (38, sh_done, "smooth")],
    "Gather": [(1, G, ""), (16, ga_in, "smooth"), (24, ga_in, "line"), (29, ga_out, "out"), (40, ga_out, "line"), (52, G, "smooth")],
    "Reel": [(1, re_hit, ""), (4, re_hit, "line"), (14, re_sway, "smooth"), (28, re_sway2, "smooth"), (43, re_sway, "smooth"), (58, G, "smooth")],
    "Nailed": [(1, TAUT, ""), (5, na_jerk, "snap"), (10, na_jerk, "line"), (22, na_pull, "smooth")],
    "Strain": [(1, na_pull, ""), (9, pose(na_pull, down=.39, lean=-.52), "smooth"), (17, na_pull, "smooth"), (25, na_give, "smooth"), (35, na_pull, "smooth")],
    "StrainTwo": [(1, nb_pull, ""), (13, pose(nb_pull, down=.17, lean=-.18, nod=-.10), "smooth"), (25, nb_sag, "smooth"), (41, nb_pull, "smooth")],
    "LetGo": [(1, G, ""), (12, en1, "out"), (24, en2, "smooth"), (30, en2, "line"), (46, en3, "smooth"), (52, en3, "line"), (58, en4, "out"), (76, en4, "line")],
}
def stepping(turn_, reach, high):
    turn_ %= 1.
    if turn_ < .5:
        u = turn_ * 2
        return reach * (1 - 2 * u), 0., max(0., u - .62) * 1.4
    u = (turn_ - .5) * 2
    s = u * u * (3 - 2 * u)
    return reach * (2 * s - 1), high * sin(pi * u), .53 * (1 - u) ** 2 - .16 * sin(pi * u) * u
def walk(base, ahead_, aside, reach, cycle, lean):
    """One loop: it covers reach * 4 metres in a cycle of so many frames. Heavy: it drops onto each foot."""
    out = []
    for f in range(cycle + 1):
        t = f / cycle
        p = dict(base)
        for name, phase in (("lf", 0.), ("rf", .5)):
            x, y, _, o, _ = base[name]
            along_, z, heel = stepping(t + phase, reach, .11 if ahead_ else .08)
            p[name] = (x * (.72 if ahead_ else 1.) + aside * along_, y * (.42 if ahead_ else 1.) + ahead_ * along_, z, o * (.6 if ahead_ else 1.), heel * (1. if ahead_ else .35))
        bob = cos(4 * pi * t)
        rock = sin(2 * pi * t)
        move_ = lambda h, k: (h[0], h[1] + k * .030 * rock, h[2] + .018 * bob)
        p.update(down=base["down"] + .035 + .028 * bob, lean=base["lean"] + lean, roll=.05 * rock, yaw=base["yaw"] + .09 * rock * (1 if ahead_ else .4), rh=move_(base["rh"], -1), lh=move_(base["lh"], 1),
                 trail=.16 * abs(ahead_) + .04 * sin(4 * pi * t), off=(.03 * rock + .03 * aside, base["off"][1] + .03 * ahead_))
        out.append(p)
    return out
def skid():
    """Round the pin: short hard steps that slide, all its weight on the line."""
    out = []
    for f in range(13):
        t = f / 12
        p = dict(RUN)
        for name, phase in (("lf", 0.), ("rf", .5)):
            x, y, _, o, _ = RUN[name]
            along_, z, heel = stepping(t + phase, .30, .12)
            p[name] = (x, along_ + (.10 if name == "lf" else -.04), z, o, heel)
        p.update(down=RUN["down"] + .03 * cos(4 * pi * t), roll=RUN["roll"] + .03 * sin(4 * pi * t), off=(RUN["off"][0], .02 * sin(4 * pi * t)))
        out.append(p)
    return out
WALKS = {"Walk": (walk(G, 1, 0, .42, 24, .08), .42 * 4 / .8), "Side": (walk(G, 0, 1, .25, 22, .04), .25 * 4 / (22 / 30)),
         "TautWalk": (walk(TAUT, 1, 0, .38, 24, .06), .38 * 4 / .8), "TautSide": (walk(TAUT, 0, 1, .25, 22, .02), .25 * 4 / (22 / 30))}
def at(keys, f):
    for (t0, a, _), (t1, b, ease) in zip(keys, keys[1:]):
        if f <= t1:
            return mix_(a, b, EASED[ease]((f - t0) / (t1 - t0)))
    return keys[-1][1]
FRAMES = {n: [at(k, f) for f in range(1, k[-1][0] + 1)] for n, k in TAKES.items()}
FRAMES.update({n: w[0] for n, w in WALKS.items()})
FRAMES["Run"] = skid()
for n in ("Lean", "Run"):
    FRAMES[n + "Left"] = [mirrored(p) for p in FRAMES[n]]
# Out of Taut, which is not the same mirrored: the first third of it blends over.
FRAMES["LeanLeft"] = [mix_(TAUT, p, EASED["smooth"](min(1, i / 9))) for i, p in enumerate(FRAMES["LeanLeft"])]
LOOPS = ("Guard", "Taut", "Hold", "ZipFly", "HaulPull", "Strain", "StrainTwo", "Run", "RunLeft", *WALKS)
CHAINED = {"ZipEnd": "ZipFly", "HaulEnd": "HaulPull", "CuffBack": "Cuff"}

rig.animation_data_create()
chosen = {k.split(":")[0] for k in ONLY} if ONLY else None
for name, poses in FRAMES.items():
    if chosen and name not in chosen and name != "Guard":
        continue
    lead = poses[:-1] * 4 if name in LOOPS else (FRAMES[CHAINED[name]][:29] if name in CHAINED else []) or [poses[0]] * 30
    for t in COAT + BRAIDS:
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
print("PIN LOWEST", {n: z for n, z in lows.items() if z < .05})
print("LEGS TOO LONG", sorted({(n, s): d for n, _, s, d in stretched}.items(), key=lambda k: -k[1])[:14])

shape_pin(pin_parts, None)
pin = joined(pin_parts, "BridgePin")
if not ONLY:
    bpy.ops.object.select_all(action="DESELECT")
    pin.select_set(True)
    bpy.context.view_layer.objects.active = pin
    bpy.ops.export_scene.fbx(filepath=str(ROOT / "BridgePin.fbx"), use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL", bake_anim=False, mesh_smooth_type="FACE", colors_type="LINEAR")
clips = {a.name: a for a in bpy.data.actions}
if PREVIEW:
    Path(PREVIEW).mkdir(parents=True, exist_ok=True)
made = finish_parts(ROOT if not ONLY else Path(PREVIEW), "Cablewright", rig, {"CW_Body": BODY, "CW_Coil": part("CW_Coil"), "CW_Hub": part("CW_Hub")}, actions=None if ONLY else clips)

if PREVIEW:
    Path(PREVIEW).mkdir(parents=True, exist_ok=True)
    made["BridgePin"] = pin
    look = Look(rig, made, (640, 760), .007)
    dusk("c79a6c")
    pin.parent = None
    VIEWS = {"front": ("Guard", 1, 0), "quarter": ("Guard", 1, 40), "side": ("Guard", 1, 90), "back": ("Guard", 1, 180), "face": ("Guard", 1, 14), "game": ("Guard", 1, 25), "gameback": ("Guard", 1, 200)}
    def shoot(name, take, f, yaw, bare=False):
        rig.animation_data.action = clips[take]
        bpy.context.scene.frame_set(f)
        bpy.context.view_layer.update()
        pin.matrix_world = rig.matrix_world @ rig.pose.bones["Pin"].matrix
        look.show(*[k for k in made if not (bare and k == "CW_Coil")])
        if name.startswith("game"):
            look.size(960, 540)
            look.game(name, yaw, at=(0, 0, 1.2), fov=20.)
            return
        look.size(*((640, 640) if name == "face" else (640, 760)))
        cam, a, b = look.cam, radians(yaw), radians(8 if name in VIEWS else 25)
        d = V((sin(a) * cos(b), cos(a) * cos(b), sin(b)))
        focus = V((0, .05, 2.08)) if name == "face" else V((0, 0, 1.22))
        cam.data.type, cam.data.ortho_scale = "ORTHO", .80 if name == "face" else 3.2 if name in VIEWS else 4.0
        cam.location, cam.rotation_euler = focus + d * 12, (-d).to_track_quat("-Z", "Y").to_euler()
        s = V((sin(a - .75), cos(a - .75), 1.15)).normalized()
        look.sun.rotation_euler = (-s).to_track_quat("-Z", "Y").to_euler()
        bpy.context.scene.render.filepath = str(Path(PREVIEW) / f"{name}.png")
        bpy.ops.render.render(write_still=True)
    if ONLY:
        for k in ONLY:
            if ":" in k:
                take, f, yaw = k.split(":")
                shoot(f"{take}_{int(f):03d}_{yaw}", take, int(f), float(yaw), take not in ("Guard", "Cuff", "CuffBack", "Shove", "Hold", "Entrance", "Cast"))
            else:
                shoot(k, *VIEWS[k])
    else:
        for name, v in VIEWS.items():
            shoot(name, *v)
if not ONLY:
    reopened(ROOT, "Cablewright", list(BONE), list(clips))
    print("PASS")
