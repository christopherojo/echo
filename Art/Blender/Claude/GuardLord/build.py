"""The Guard-lord: a new body on her old bones, and all her takes with a coat that swings.

Blender 4.2, background:  blender -b --python-exit-code 1 -P build.py [-- to <folder>]
figure.py is the woman (after docs/gameplay/saltcoast/06-guard-lord.png); this file is how she moves, the export and the check.
The bones have the names and do the work they had in ChatGPT's model (Art/Blender/Saltcoast/GuardLord), so the hook goes where it went:
the takes Guard, Ward, BellBreak and Disarm still follow the contact.json there to the millimetre. New are fingers, and a second joint in the
nine tails of the coat (Mantle0..8 hang from the waist now, MantleLow0..8 below them).
All in place: the game moves her. Blender -Y is ahead, +X her left. 30 fps, frame 1 is time 0. look.py takes the pictures.
Writes GuardLord.fbx, GuardLord.blend and contact.json (per frame: lateral, height, forward of the bend of the hook).
"""
import json, sys
from pathlib import Path
ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT.parent / "LanternKeeper"))
from keeperkit import *

OUT = Path(sys.argv[sys.argv.index("to") + 1]) if "to" in sys.argv else ROOT
OLD = ROOT.parents[1] / "Saltcoast/GuardLord/contact.json"
start("GL", "ffd98a", 58)
exec(compile((ROOT / "figure.py").read_text(encoding="utf-8"), "figure.py", "exec"))
scene = bpy.context.scene

# ---- one mesh, turned to face the way her rig does --------------------------------------------------------------------------
mesh = joined(BODY, "GuardLord")
for v in mesh.data.vertices:
    v.co = around_(v.co)
bpy.ops.object.select_all(action="DESELECT")
mesh.select_set(True)
bpy.context.view_layer.objects.active = mesh
bpy.ops.object.vertex_group_limit_total(group_select_mode="ALL", limit=4)
bpy.ops.object.vertex_group_normalize_all(group_select_mode="ALL", lock_active=False)
mesh.parent = rig
mesh.modifiers.new("Rig", "ARMATURE").object = rig
print("MODEL tris", sum(len(p.vertices) - 2 for p in mesh.data.polygons), "bones", len(rig.data.bones), "height", round(max(v.co.z for v in mesh.data.vertices) + WAIST.z - UP, 2))

TIP = V((.17, -2.13, 0))

rz, rx, ry = (lambda t: Matrix.Rotation(t, 3, "Z")), (lambda t: Matrix.Rotation(t, 3, "X")), (lambda t: Matrix.Rotation(t, 3, "Y"))

# down: crouch. off: hips aside, ahead. yaw: chest, + to her left. hand: right fist. swing: shaft, - to her right. lift: tip up.
# lean: forward. trail: coat. two: left hand on the shaft. left/right foot: x, y, height, turned out, heel up.
# free: where the left hand goes when it is not on the shaft, from its shoulder, in the chest's own directions. open: right hand lets go.
# slide: how far the shaft has run back through her hands, butt first.
GUARD = dict(down=0., off=(0., 0.), yaw=-.34, hand=(-.38, -.39, 1.2), swing=-.34, lift=.19, lean=.04, trail=0., two=0.,
             left=(.31, -.26, 0., .23, 0.), right=(-.31, .26, 0., -.23, 0.), free=(.20, -.30, -.34), open=0., slide=0.)
def pose(base=GUARD, **changes):
    assert set(changes) <= set(GUARD), changes
    return {**base, **changes}

def mix_(a, b, u):
    return {k: tuple(p + (q - p) * u for p, q in zip(a[k], b[k])) if isinstance(a[k], tuple) else a[k] + (b[k] - a[k]) * u for k in a}

EASE = {"smooth": lambda u: u * u * (3 - 2 * u), "in": lambda u: u * u, "out": lambda u: 1 - (1 - u) ** 2, "line": lambda u: u,
        "snap": lambda u: 1 - (1 - u) ** 3}

frame = 1
BONE = {b.name: b.head_local.copy() for b in rig.data.bones}
before = {}
def setbone(name, at, turn=Matrix.Identity(3), stretch=1.):
    """Where a bone is and how it is turned, in her own space; it stands unturned in the pose she is bound in."""
    b = rig.pose.bones[name]
    b.rotation_mode = "QUATERNION"
    q = turn.to_quaternion()
    if name in before and q.dot(before[name]) < 0:
        q.negate()
    before[name] = q
    b.rotation_quaternion, b.location, b.scale = q, V(at) - BONE[name], (1, 1, stretch)
    for path in ("location", "rotation_quaternion", "scale"):
        b.keyframe_insert(data_path=path, frame=frame)

def limb(a, b, pole, l1, l2, upper, lower):
    d = b - a
    reach = min(d.length, (l1 + l2) * .999)
    d.normalize()
    b = a + d * reach
    along = (reach * reach + l1 * l1 - l2 * l2) / (2 * reach)
    mid = a + d * along + (pole - d * pole.dot(d)).normalized() * max(0, l1 * l1 - along * along) ** .5
    for p, q, name, length in ((a, mid, upper, l1), (mid, b, lower, l2)):
        setbone(name, p, V((0, 0, -1)).rotation_difference(q - p).to_matrix(), (q - p).length / length)
    return mid, b

def hand_on(ahead_, back):
    """A fist closed round a shaft that runs ahead_, its wrist as near as may be to back."""
    y = -ahead_.normalized()
    e = back.normalized()
    z = e - y * e.dot(y) + (Z - y * y.z) * .30                        # a hand that lies along the shaft has its back up
    z = (z - y * z.dot(y)).normalized()
    return Matrix((y.cross(z), y, z)).transposed()

def fingers_of(s, at, turn, open_):
    side = str(s)
    whole = Matrix.Translation(at) @ turn.to_4x4() @ Matrix.Translation(-BONE["Hand" + side])
    def about(name, m, angle, axis="Y"):
        p = BONE[name + side]
        m = m @ Matrix.Translation(p) @ Matrix.Rotation(angle, 4, axis) @ Matrix.Translation(-p)
        setbone(name + side, m @ p, m.to_3x3())
        return m
    f = about("Fingers", whole, -s * .30 * open_)
    about("Tips", f, -s * 1.05 * open_)
    about("Thumb", whole, -s * -.75 * open_)

class Tail:
    """One of nine tails of the coat: two joints below the waist that lag behind and swing past where they should hang."""
    SPRING, DAMP = 11., .58
    def __init__(self, i):
        self.names = ("Mantle%d" % i, "MantleLow%d" % i)
        self.rest = [BONE[n] for n in self.names] + [around_(tail_at(i, HEM))]
        self.out = V((self.rest[0].x, self.rest[0].y + .004, 0)).normalized()
        self.p = self.v = None
    def step(self, m, wind, sub=4):
        """m: where her waist is. wind: how far it blows aside, as a share of hanging down."""
        self.top, self.away = m @ self.rest[0], (m.to_3x3() @ self.out).normalized()
        want = [self.top]
        for i in (1, 2):
            fall = self.rest[i] - self.rest[i - 1]
            want.append(want[-1] + ((m.to_3x3() @ fall).normalized() + wind * (.8 if i == 1 else 1.15)).normalized() * fall.length)
        if self.p is None:
            self.p, self.v = [w.copy() for w in want], [V((0, 0, 0)) for w in want]
        # Her hips carry it along; only the last part of a jolt is left for it to lag behind.
        carried = (self.top - self.p[0]) * .8
        self.p = [q + carried for q in self.p]
        h = 1 / 30 / sub
        for _ in range(sub):
            for i in (1, 2):
                spring = self.SPRING * (1. if i == 1 else .82)
                self.v[i] += ((want[i] - self.p[i]) * spring ** 2 - self.v[i] * 2 * self.DAMP * spring) * h
                self.p[i] = self.p[i] + self.v[i] * h
        self.p[0] = self.top.copy()
    def clear(self, legs):
        """Keeps the cloth outside her legs and off the floor, then to its length."""
        self.at = [q.copy() for q in self.p]
        a, b = self.at[1] - self.at[0], self.at[2] - self.at[1]
        bent = a.angle(b)
        if bent > .55:
            # It is stiff with gold thread: it bows, it doesn't fold.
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
                    self.at[j] += self.away * min(push, .20)
                self.at[i].z = max(self.at[i].z, .15 if i == 2 else .07)
                self.at[i] = self.at[i - 1] + (self.at[i] - self.at[i - 1]).normalized() * (self.rest[i] - self.rest[i - 1]).length
    def bake(self, m):
        turn = m.to_3x3()
        for i, n in enumerate(self.names):
            turn = (turn @ (self.rest[i + 1] - self.rest[i])).rotation_difference(self.at[i + 1] - self.at[i]).to_matrix() @ turn
            setbone(n, self.at[i], turn)
COAT = [Tail(i) for i in range(9)]

stretched = []
def put(p, name, bake=True, drop=None):
    """Poses every bone for one frame; returns the bend of the hook. drop: the hook leaves her hand, 0 to 1."""
    hip = V((p["off"][0], -p["off"][1] - p["lean"] * .43, 1.036 - p["down"]))
    chest = rz(p["yaw"]) @ rx(p["lean"])
    up = hip + V((0, 0, .07))
    setbone("Hip", hip, rz(p["yaw"] * .55))
    setbone("Torso", up, chest)
    setbone("Head", up + chest @ V((0, 0, .516)), rz(p["yaw"] * .2) @ rx(p["lean"] * .3))
    grip = V(p["hand"])
    shaft = rz(p["swing"]) @ rx(-p["lift"])
    legs = []
    for s in (1, -1):
        side = str(s)
        x, y, z, out, heel = p["left"] if s == 1 else p["right"]
        turn = rz(out) @ rx(heel)
        # The boot turns about its toe, so a raised heel lifts the ankle.
        toe = V((x, y, z)) + rz(out) @ V((0, -.19, 0))
        boot = toe + turn @ V((0, .19, 0))
        setbone("Boot" + side, boot, turn)
        ankle = boot + turn @ V((0, 0, .161))
        joint = hip + rz(p["yaw"] * .55) @ V((s * .136, 0, 0))
        if (ankle - joint).length > 1.035:
            stretched.append((name, frame, side, round((ankle - joint).length, 3)))
        knee, foot = limb(joint, ankle, V((s * .3, -1, 0)), .52, .50, "Thigh" + side, "Shin" + side)
        legs += [(joint, knee, .118), (knee, foot, .115), (boot + turn @ V((0, .05, .06)), boot + turn @ V((0, -.12, .05)), .105)]
        shoulder = up + chest @ V((s * .26, 0, .4))
        free = shoulder + chest @ V(p["free"])
        target = grip if s == -1 else free.lerp(grip + shaft @ V((0, .30, 0)), p["two"])
        if (target - shoulder).length > .675:
            target = shoulder + (target - shoulder).normalized() * .675
        if s == -1:
            grip = target.copy()
        elbow, _ = limb(shoulder, target, V((s * .8, .38, -.76)), .35, .33, "Upper" + side, "Lower" + side)
        held = hand_on(shaft @ V((0, -1, 0)), elbow - target)
        hangs = V((0, 0, -1)).rotation_difference(target - elbow).to_matrix() @ rz(s * .5)
        on = 1 - p["open"] if s == -1 else p["two"]
        turn = hangs.to_quaternion().slerp(held.to_quaternion(), on).to_matrix()
        setbone("Hand" + side, target, turn)
        fingers_of(s, target, turn, 1 - on)
    if drop is not None:
        grip = grip.lerp(V((-.69, -.36, .067)), drop * drop)
        shaft = rz(p["swing"] * (1 - drop) - 1.19 * drop) @ rx(-p["lift"] * (1 - drop))
    grip = grip + shaft @ V((0, p["slide"], 0))
    setbone("Hook", grip, shaft)
    # The coat goes with her waist; a dash blows it back, a hop away blows it forward.
    m = Matrix.Translation(hip) @ (rz(p["yaw"] * .62) @ rx(p["lean"] * .30)).to_4x4() @ Matrix.Translation(-BONE["Hip"])
    k = .10 + 1.15 * p["trail"]
    gust = V((.06 * sin(frame * 2 * pi / 36), .07 * sin(frame * 2 * pi / 18 + 1), 0)) if name == "Guard" else V((0, 0, 0))
    for i, t in enumerate(COAT):
        t.step(m, V((0, k, .30 * max(0., k - .2))) + gust * (.6 + .4 * sin(i * 1.7)))
        t.clear(legs)
    # Neighbours pull on each other: one piece of cloth, not nine ribbons.
    for _ in range(2):
        moved = [[t.at[j] - t.top for j in (1, 2)] for t in COAT]
        plain = [[m.to_3x3() @ (t.rest[j] - t.rest[0]) for j in (1, 2)] for t in COAT]
        for i, t in enumerate(COAT):
            near = [n for n in (i - 1, i + 1) if 0 <= n < 9]
            for j in (0, 1):
                t.at[j + 1] = t.top + moved[i][j].lerp(plain[i][j] + sum((moved[n][j] - plain[n][j] for n in near), V((0, 0, 0))) / len(near), .35)
    # A leg or a raised heel between two of them pushes both.
    for _ in range(4):
        for t, n in zip(COAT, COAT[1:]):
            for i, f in ((1, .7), (1, 1.), (2, .5), (2, 1.)):
                q = (t.at[i - 1].lerp(t.at[i], f) + n.at[i - 1].lerp(n.at[i], f)) * .5
                push = 0.
                for a, b, r in legs:
                    d = b - a
                    push = max(push, r - (q - a - d * max(0., min(1., (q - a).dot(d) / d.length_squared))).length)
                for c in (t, n):
                    for j in range(i, 3):
                        c.at[j] += c.away * min(push, .12)
    for t in COAT:
        t.at[2].z = max(t.at[2].z, .15)
    if bake:
        for t in COAT:
            t.bake(m)
    return grip + shaft @ TIP

# ---- the takes ----------------------------------------------------------------------------------------------------------
G = GUARD
# Lunge: weight back on the rear foot, hook high; then the front foot goes and everything follows it.
lu_back = pose(down=.10, off=(-.05, -.17), yaw=-.62, hand=(-.52, .10, 1.55), swing=-.20, lift=.36, lean=-.16, trail=.10, two=.0, left=(.30, -.20, .05, .1, -.20), free=(.24, -.44, .02))
lu_hold = pose(lu_back, down=.13, off=(-.06, -.21), hand=(-.54, .15, 1.58), lift=.42)
lu_hit = pose(down=.30, off=(.02, .16), yaw=.42, hand=(-.16, -.98, 1.02), swing=.04, lift=-.06, lean=.42, trail=.62, two=.0, left=(.24, -.60, 0., .05, 0.), right=(-.26, .47, 0., -.45, .85), free=(.40, .34, .06))
lu_over = pose(lu_hit, down=.34, off=(.02, .20), hand=(-.14, -1.0, .94), lift=-.13, lean=.48, trail=.35)
# Reap: low and turned away, the hook dragging on her right; then all the way round to her left.
re_wind = pose(down=.24, off=(-.06, -.08), yaw=-1.12, hand=(-.68, .02, .78), swing=-1.72, lift=-.30, lean=.24, trail=.18, two=.0, left=(.30, -.34, 0., -.15, 0.), right=(-.34, .30, 0., -.5, 0.), free=(.02, -.46, -.10))
re_hold = pose(re_wind, down=.27, yaw=-1.26, swing=-1.90, lift=-.31)
re_mid = pose(down=.22, off=(0., .10), yaw=.05, hand=(-.18, -.76, .74), swing=-.10, lift=-.20, lean=.32, trail=.70, left=(.28, -.46, 0., .1, 0.), right=(-.30, .38, 0., -.4, .55), free=(.44, .06, -.06))
re_end = pose(down=.17, off=(.04, .08), yaw=1.18, hand=(.24, -.58, .92), swing=1.32, lift=-.12, lean=.20, trail=.72, left=(.30, -.42, 0., .3, 0.), right=(-.28, .30, 0., -.2, .45), free=(.40, .28, -.10))
re_over = pose(re_end, yaw=1.36, hand=(.30, -.50, .95), swing=1.60, lift=-.05, trail=.40)
# ReapBack: from there the other way, a step with the right foot.
rb_wind = pose(re_over, down=.23, off=(.05, -.02), yaw=1.46, hand=(.33, -.44, .98), swing=1.86, lift=.0, trail=.2)
rb_mid = pose(down=.20, off=(0., .12), yaw=.10, hand=(-.10, -.78, .86), swing=.08, lift=-.16, lean=.30, trail=.65, left=(.30, -.06, 0., .3, .3), right=(-.24, -.36, 0., -.05, 0.), free=(.42, .12, .04))
rb_end = pose(down=.18, off=(-.04, .08), yaw=-1.12, hand=(-.62, -.30, .92), swing=-1.36, lift=-.05, lean=.16, trail=.75, left=(.30, .12, 0., .4, .35), right=(-.28, -.34, 0., -.3, 0.), free=(.44, -.12, .10))
rb_over = pose(rb_end, yaw=-1.28, swing=-1.62, lift=.03, trail=.4)
# Dash: wound down like a spring, the hook held out behind her right side; it stays out there all the way.
da_wind = pose(down=.36, off=(-.05, -.16), yaw=-.80, hand=(-.70, .20, .72), swing=-2.10, lift=-.16, lean=.52, trail=.10, left=(.26, -.36, 0., .0, 0.), right=(-.30, .46, 0., -.4, .5), free=(.10, -.44, -.18))
da_hold = pose(da_wind, down=.40, off=(-.05, -.20), lean=.58)
da_run = pose(down=.24, off=(0., .10), yaw=-.30, hand=(-.66, -.18, .86), swing=-1.40, lift=-.06, lean=.66, trail=1.45, free=(.32, .42, -.02))
da_stop = pose(down=.30, off=(0., -.18), yaw=.10, hand=(-.50, -.52, .86), swing=-.80, lift=-.14, lean=-.10, trail=.05, left=(.32, -.58, .068, .1, -.25), right=(-.32, .16, 0., -.4, 0.), free=(.46, -.10, .06))
# Leap: down, up with both knees drawn in and the hook over her head, and the hook lands first.
le_down = pose(down=.42, off=(0., -.06), yaw=-.25, hand=(-.50, .02, .92), swing=-.45, lift=-.05, lean=.44, trail=.05, left=(.30, -.22, 0., .15, .25), right=(-.30, .24, 0., -.2, .45), free=(.30, .30, -.24))
le_up = pose(down=-.02, off=(0., .06), yaw=-.45, hand=(-.44, .02, 1.78), swing=-.12, lift=1.05, lean=-.10, trail=.9, left=(.24, -.02, -.02, .1, .9), right=(-.24, .34, .02, -.1, 1.0), free=(.40, -.10, .32))
le_top = pose(down=.02, off=(0., .04), yaw=-.35, hand=(-.36, .10, 1.86), swing=-.02, lift=1.45, lean=-.12, trail=1.1, left=(.24, -.26, .34, .1, .35), right=(-.26, .22, .22, -.1, .8), free=(.44, -.22, .22))
le_hit = pose(down=.42, off=(0., .10), yaw=.30, hand=(-.14, -.78, .60), swing=.0, lift=-.26, lean=.62, trail=1.2, two=.0, left=(.32, -.36, 0., .1, 0.), right=(-.32, .36, 0., -.3, .5), free=(.38, .34, .06))
le_stuck = pose(le_hit, down=.46, off=(0., .06), lean=.56, trail=.3)
le_pull = pose(le_stuck, down=.32, off=(0., -.10), yaw=.05, hand=(-.26, -.66, .78), lift=-.24, lean=.24, trail=.05)
# Backstep: one hop away, hook across her.
ba_push = pose(down=.26, off=(0., .10), yaw=-.10, hand=(-.34, -.52, 1.06), swing=.10, lift=.12, lean=.24, trail=-.05, left=(.30, -.24, 0., .2, 0.), right=(-.30, .22, 0., -.2, 0.), free=(.30, -.20, -.30))
ba_air = pose(down=.06, off=(0., -.08), yaw=-.10, hand=(-.36, -.50, 1.18), swing=.24, lift=.30, lean=.10, trail=-.32, left=(.26, -.46, .10, .1, -.1), right=(-.28, .10, .12, -.2, .5), free=(.46, -.12, .10))
ba_land = pose(down=.30, off=(0., .02), yaw=-.24, hand=(-.40, -.44, 1.02), swing=-.10, lift=.10, lean=.26, trail=.12, left=(.32, -.32, 0., .2, 0.), right=(-.32, .32, 0., -.3, .4))
# Call: the hook upright before her, raised and driven into the stones for every wave.
ca_hold = pose(down=.06, off=(0., .02), yaw=.05, hand=(-.10, -.54, 1.30), swing=0., lift=1.42, lean=.02, trail=.12, two=1.)
ca_high = pose(down=-.01, off=(0., -.03), yaw=.0, hand=(-.10, -.46, 1.66), swing=0., lift=1.46, lean=-.10, trail=.2, two=1., left=(.31, -.26, 0., .23, .1), right=(-.31, .26, 0., -.23, .25))
ca_hit = pose(down=.24, off=(0., .05), yaw=.05, hand=(-.10, -.60, 1.02), swing=0., lift=1.40, lean=.26, trail=.55, two=1.)

# Heel: the shaft is drawn forward past her, she looks over her shoulder and sinks, and then its butt goes straight back.
he_wind = pose(down=.12, off=(0., .15), yaw=-.78, hand=(-.34, -.80, 1.12), swing=.02, lift=.06, lean=.24, trail=.05, left=(.30, -.44, 0., .2, 0.), right=(-.31, .10, 0., -.4, .2), free=(.10, -.44, .06), slide=-.10)
he_hold = pose(he_wind, down=.17, off=(0., .19), yaw=-.92, hand=(-.34, -.86, 1.10), slide=-.16)
he_hit = pose(down=.26, off=(0., -.26), yaw=-1.12, hand=(-.44, -.16, 1.06), swing=.0, lift=-.02, lean=-.22, trail=-.10, left=(.28, -.40, 0., .1, -.05), right=(-.32, .52, 0., -.9, 0.), free=(.36, -.36, .10), slide=1.02)
he_over = pose(he_hit, down=.28, slide=1.06)
# Butt: the shaft whips round so that its butt looks ahead, and she puts her shoulder behind it.
bu_wind = pose(down=.13, off=(-.03, -.14), yaw=-.96, hand=(-.46, -.16, 1.18), swing=-2.75, lift=.10, lean=-.06, trail=.10, left=(.30, -.22, .03, .1, -.1), right=(-.31, .32, 0., -.5, 0.), free=(.16, -.46, .04), slide=-.12)
bu_hold = pose(bu_wind, down=.17, off=(-.03, -.18), yaw=-1.06, slide=-.18)
bu_hit = pose(down=.26, off=(.02, .16), yaw=-.10, hand=(-.20, -.66, 1.14), swing=-3.10, lift=.02, lean=.34, trail=.50, left=(.26, -.58, 0., .05, 0.), right=(-.28, .42, 0., -.45, .7), free=(.40, .20, .04), slide=.84)
bu_over = pose(bu_hit, down=.28, slide=.88)
# Block: the shaft jumps across her to meet a blow, gives a hand's breadth, and stays there a moment.
bl_meet = pose(down=.10, off=(0., -.02), yaw=.02, hand=(-.32, -.50, 1.10), swing=1.18, lift=.55, lean=.02, trail=.10, two=.0, free=(.06, -.50, .06))
bl_give = pose(bl_meet, down=.16, off=(0., -.10), yaw=-.06, hand=(-.29, -.44, 1.12), lean=-.08, trail=-.06)

TAKES = {
    "Heel": [(1, G, ""), (9, he_wind, "out"), (14, he_hold, "smooth"), (16, he_hit, "in"), (18, he_over, "out"), (22, he_over, "line"), (34, G, "smooth")],
    "Butt": [(1, G, ""), (10, bu_wind, "smooth"), (14, bu_hold, "smooth"), (16, bu_hit, "in"), (18, bu_over, "out"), (22, bu_over, "line"), (34, G, "smooth")],
    "Block": [(1, bl_meet, ""), (3, bl_give, "out"), (7, bl_give, "line"), (14, G, "smooth")],
    "Lunge": [(1, G, ""), (12, lu_back, "out"), (18, lu_hold, "smooth"), (22, lu_hit, "snap"), (27, lu_over, "out"), (33, lu_over, "line"), (46, G, "smooth")],
    "Reap": [(1, G, ""), (13, re_wind, "out"), (20, re_hold, "smooth"), (24, re_mid, "in"), (28, re_end, "out"), (32, re_over, "out"), (36, re_over, "line"), (52, G, "smooth")],
    "ReapBack": [(1, re_over, ""), (10, rb_wind, "smooth"), (14, rb_mid, "in"), (18, rb_end, "out"), (22, rb_over, "out"), (27, rb_over, "line"), (44, G, "smooth")],
    "Dash": [(1, G, ""), (14, da_wind, "out"), (21, da_hold, "smooth"), (24, da_run, "snap"), (33, da_run, "line"), (37, da_stop, "out"), (43, da_stop, "line"), (56, G, "smooth")],
    "Leap": [(1, G, ""), (10, le_down, "out"), (15, le_down, "line"), (18, le_up, "snap"), (25, le_top, "out"), (30, le_top, "line"), (34, le_hit, "in"), (38, le_stuck, "out"), (47, le_stuck, "line"), (53, le_pull, "smooth"), (66, G, "smooth")],
    "Backstep": [(1, G, ""), (4, ba_push, "out"), (8, ba_air, "out"), (12, ba_land, "in"), (15, ba_land, "line"), (22, G, "smooth")],
    "Call": [(1, G, ""), (15, ca_hold, "smooth"), (33, ca_hold, "line"), (47, ca_high, "smooth"), (51, ca_high, "line"), (55, ca_hit, "in"), (59, ca_hit, "line"), (75, ca_hold, "smooth")],
}

def step(turn, reach, high):
    """A foot in a walk: along the way it goes, height, heel. Down half the time, sliding back under her."""
    turn %= 1.
    if turn < .5:
        u = turn * 2
        return reach * (1 - 2 * u), 0., max(0., u - .62) * 1.5
    u = (turn - .5) * 2
    s = u * u * (3 - 2 * u)
    return reach * (2 * s - 1), high * sin(pi * u), .57 * (1 - u) ** 2 - .16 * sin(pi * u) * u

def walk(ahead, aside, reach, cycle, lean):
    """One loop: at reach metres either way per foot, she covers reach * 4 in a cycle (frames)."""
    frames = []
    for f in range(cycle + 1):
        t = f / cycle
        p = dict(GUARD)
        for name, s, phase in (("left", 1, 0.), ("right", -1, .5)):
            x, y, _, out, _ = GUARD[name]
            along, z, heel = step(t + phase, reach, .10 if ahead else .07)
            p[name] = (x * (.62 if ahead else 1.) + aside * along, y * (.45 if ahead else 1.) - ahead * along, z, out * (.6 if ahead else 1.), heel * (1. if ahead else .35))
        bob = cos(4 * pi * t)
        p.update(down=.075 + .022 * bob, lean=lean, yaw=-.34 + .07 * sin(2 * pi * t) * (1 if ahead else .4), trail=.16 * abs(ahead) + .05 + .04 * sin(4 * pi * t),
                 hand=(-.38, -.39 + .025 * sin(2 * pi * t), 1.17 + .015 * bob), off=(.02 * sin(2 * pi * t) + .03 * aside, .02 * ahead))
        frames.append(p)
    return frames

WALKS = {"Walk": (walk(1, 0, .44, 22, .12), .44 * 4 / (22 / 30)), "Side": (walk(0, 1, .27, 22, .06), .27 * 4 / (22 / 30))}

def at(keys, f):
    for (t0, a, _), (t1, b, ease) in zip(keys, keys[1:]):
        if f <= t1:
            return mix_(a, b, EASE[ease]((f - t0) / (t1 - t0)))
    return keys[-1][1]

# The four takes that came with her, as their numbers were; only her chest is turned as in all the others when she stands on guard.
theirs = lambda h, yaw, hand, angle, lift, lean, trail, **k: pose(down=h, yaw=yaw, hand=hand, swing=angle, lift=lift, lean=lean, trail=trail, **k)
BACK, HIGH = (.30, .30, -.22), (.36, .10, .28)
high_ = theirs(.085, -.43, (-.49, .08, 1.64), -.18, .42, -.13, .12)
ward_ = theirs(.12, .15, (-.29, -.47, 1.06), .87, .72, .02, .11, free=(.02, -.46, .02))
reel_ = theirs(.22, -.13, (-.63, -.14, .65), -.55, -.21, .5, .13, free=(.42, .02, -.24))
done_ = theirs(.29, .07, (-.51, -.18, .54), -.7, -.19, .51, .06, free=(.06, -.34, -.42), open=.75)
TAKES.update({
    "Guard": [(1, G, ""), (19, pose(down=.027, yaw=-.30, hand=(-.37, -.38, 1.24), swing=-.31, lift=.2, lean=.05, trail=.05, free=(.21, -.29, -.30)), "smooth"), (37, G, "smooth")],
    "Ward": [(1, G, ""), (14, ward_, "smooth"), (44, ward_, "line"), (58, G, "smooth")],
    "BellBreak": [(1, ward_, ""), (7, reel_, "smooth"), (27, reel_, "line"), (46, G, "smooth")],
    "Disarm": [(1, G, ""), (9, high_, "smooth"), (18, pose(reel_, open=.2), "smooth"), (33, done_, "smooth"), (54, done_, "line")]})
AFTER = {"ReapBack": "Reap"}                                         # the coat is still swinging from this one
LOOPS = ("Guard", "Walk", "Side")

contact = {}
rig.animation_data_create()
drop_at = lambda name, f: min(1., max(0., (f - 17) / 13)) if name == "Disarm" and f > 17 else None
def frames_of(name):
    if name in WALKS:
        return WALKS[name][0]
    poses = [at(TAKES[name], f) for f in range(1, TAKES[name][-1][0] + 1)]
    # The free arm only follows: it takes its time, and swings out round her shoulder rather than through it.
    free = [V(p["free"]) for p in poses]
    for i, p in enumerate(poses):
        near = [free[max(0, min(len(free) - 1, i + k))] for k in range(-4, 5)]
        f = sum(near, V((0, 0, 0))) / len(near)
        short = max(0., .46 - f.length)
        p["free"] = tuple(f + V((short * 1.3, 0, -short * .4)))
    return poses
for name in ("Guard", "Walk", "Side", "Lunge", "Reap", "ReapBack", "Dash", "Leap", "Backstep", "Call", "Ward", "BellBreak", "Disarm", "Heel", "Butt", "Block"):
    poses = frames_of(name)
    lead = bpy.data.actions.new("lead")                               # frames before the first, for the coat alone
    rig.animation_data.action = lead
    for t in COAT:
        t.p = None
    if name in LOOPS:
        run_in = poses[:-1] * 5
    elif name in AFTER:
        run_in = [G] * 20 + frames_of(AFTER[name])[:32]
    else:
        run_in = [poses[0]] * 40
    for k, p in enumerate(run_in):
        frame = k % (len(poses) - 1) + 1
        put(p, name, bake=False)
    bpy.data.actions.remove(lead)
    before.clear()
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data.action = action
    contact[name] = []
    for frame, p in enumerate(poses, 1):
        tip = put(p, name, drop=drop_at(name, frame))
        contact[name].append([frame] + [round(v, 4) for v in (tip.x, tip.z, -tip.y)])
    for c in action.fcurves:
        for k in c.keyframe_points:
            k.interpolation = "LINEAR"
    low = min(k[2] for k in contact[name])
    print(f"{name}: {len(poses)} frames, hook lowest {low:.2f}" + (f", keeps pace at {WALKS[name][1]:.2f} m/s" if name in WALKS else ""))
    assert low > -.03, f"{name}: the hook goes into the floor"
print("legs pulled past their length:", stretched[:12], len(stretched))
was = {**json.loads(OLD.read_text()), **{k: v for k, v in json.loads((ROOT / "contact.json").read_text()).items()}}
for name, path in contact.items():
    if name not in was:
        continue                                                      # a new take
    off = max((V(a[1:]) - V(b[1:])).length for a, b in zip(path, was[name])) if len(path) == len(was[name]) else 9.
    print(f"HOOK {name}: {off * 1000:.1f} mm from where it was")
    assert off < .004, name
OUT.mkdir(parents=True, exist_ok=True)
(OUT / "contact.json").write_text(json.dumps(contact))

for o in bpy.data.objects:
    o.select_set(o in (rig, mesh))
bpy.context.view_layer.objects.active = rig
rig.animation_data.action = bpy.data.actions["Guard"]
scene.frame_set(1)
bpy.ops.export_scene.fbx(filepath=str(OUT / "GuardLord.fbx"), use_selection=True, object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_UNITS",
                         add_leaf_bones=False, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_simplify_factor=0, mesh_smooth_type="FACE", colors_type="LINEAR")
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT / "GuardLord.blend"), compress=True)

# Read the export back: every take there, every old bone, and the hook where contact.json says.
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 30
bpy.ops.import_scene.fbx(filepath=str(OUT / "GuardLord.fbx"), anim_offset=0)
rig = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
worst = 0.
for name, path in contact.items():
    action = next(a for a in bpy.data.actions if a.name.endswith("|" + name))
    rig.animation_data.action = action
    assert abs(action.frame_range[1] - action.frame_range[0] - len(path) + 1) < .1, name
    for f, x, z, y in path:
        bpy.context.scene.frame_set(int(action.frame_range[0]) + f - 1)
        worst = max(worst, (rig.matrix_world @ rig.pose.bones["Hook"].matrix @ TIP - V((x, -y, z))).length)
assert worst < .006, worst
print(f"PASS {len(contact)} takes, hook within {worst * 1000:.1f} mm")
