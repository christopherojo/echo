"""Poses for the paired fight: numbers in, bone turns out. Plain mathutils, no Blender scene (so a whole take solves in seconds).

The words of a pose are those of sword_swings.py (where the arms point, how the blade lies, how the body twists and bends);
what is new here: feet stand at places on the court and stay there while they stand, a heel comes up when the leg is too
short, and a blade can be made to pass through a point (the other's blade, a chest, the ground).
"""
import math

import numpy as np
from mathutils import Matrix, Quaternion, Vector

V3 = Vector
FINGERS = ("thumb", "index", "middle", "ring", "pinky")
DIRS = ("r_dir", "r_elbow", "blade", "edge", "l_dir", "l_elbow")


def V(x, y, z):
    return Vector((x, y, z)).normalized()


def rot(deg, axis):
    return Matrix.Rotation(math.radians(deg), 3, axis)


def move(v):
    return Matrix.Translation(v)


def frame(a, b):
    """A right-handed frame with a along z and b (squared off) along x."""
    z = a.normalized()
    x = (b - z * b.dot(z)).normalized()
    return Matrix((x, z.cross(x), z)).transposed()


GUARD = dict(
    x=0., y=0., yaw=0.,                                          # where the figure is on the court and which way it faces
    drop=.06, shift=(0., 0., 0.), tilt=0., roll=0., hips=0.,     # pelvis: down, over, pitched forward, leaned to the right, turned
    twist=0., bend=6., side=0., look=0., nod=0.,                 # spine and head
    r_dir=V(.5, .25, -.83), r_reach=.93, r_elbow=V(.5, -.4, -.75), blade=V(.45, .75, -.48), edge=V(0, .35, -1),
    l_dir=V(-.35, .12, -.93), l_reach=.93, l_elbow=V(-.5, -.4, -.75), two=0.,
    heel_l=0., heel_r=0.,                                        # degrees a standing heel is up
    knee_l=0., knee_r=0.,                                        # degrees the knee points outward of the toes
    floor=0.,                                                    # 1 = the blade is kept off the ground
)
STANCE = {"l": (Vector((-.152, .169, 0)), 8.), "r": (Vector((.162, -.071, 0)), -22.)}   # the ball of each foot, and its yaw


def slope(a, b, c, ta, tb, tc):
    """Monotone cubic tangent: smooth through a key, flat at a turning point, never past it."""
    u, v = (b - a) / (tb - ta), (c - b) / (tc - tb)
    if u * v <= 0:
        return 0.
    p, q = 2 * (tc - tb) + (tb - ta), (tc - tb) + 2 * (tb - ta)
    return (p + q) / (p / u + q / v)


class Track:
    """Keys of (frame, changes[, 'hit']): each carries on what the one before set. 'hit' = arrives at full speed."""

    def __init__(self, keys, start=None):
        now, self.t, rows, self.hit = dict(GUARD, **(start or {})), [], [], []
        for k in keys:
            unknown = set(k[1]) - set(now)
            assert not unknown, unknown
            now = dict(now, **k[1])
            self.t.append(k[0])
            rows.append(now)
            self.hit.append(len(k) > 2)
        assert all(b > a for a, b in zip(self.t, self.t[1:])), self.t
        self.curves = {}
        for name, v in now.items():
            wide = isinstance(v, (tuple, Vector))
            for i in range(3 if wide else 1):
                self.curves[name, i] = self._tangents([r[name][i] if wide else r[name] for r in rows])
        self.wide = {n: isinstance(v, (tuple, Vector)) for n, v in now.items()}

    def _tangents(self, v):
        t, n = self.t, len(v)
        into = [0.] * n
        for i in range(1, n - 1):
            into[i] = slope(v[i - 1], v[i], v[i + 1], t[i - 1], t[i], t[i + 1])
        out = list(into)
        for i in range(1, n):
            if self.hit[i]:
                into[i] = 1.5 * (v[i] - v[i - 1]) / (t[i] - t[i - 1])
                out[i] = 0.
        return v, into, out

    def at(self, f):
        t = self.t
        f = min(max(f, t[0]), t[-1])
        i = next((k for k in range(len(t) - 1) if f <= t[k + 1]), len(t) - 2)
        h = t[i + 1] - t[i]
        u = (f - t[i]) / h
        a, b, c, d = 2 * u**3 - 3 * u**2 + 1, u**3 - 2 * u**2 + u, -2 * u**3 + 3 * u**2, u**3 - u**2
        p = {}
        for name, wide in self.wide.items():
            got = []
            for k in range(3 if wide else 1):
                v, into, out = self.curves[name, k]
                got.append(a * v[i] + b * h * out[i] + c * v[i + 1] + d * h * into[i + 1])
            p[name] = got[0] if not wide else Vector(got).normalized() if name in DIRS else Vector(got)
        return p


class Feet:
    """Where each foot stands. step() lifts one and puts it down where the figure will want it."""

    def __init__(self, track, start=0):
        self.track = track
        self.steps = {}
        for s in "lr":
            self.steps[s] = [(start - 2, start - 1) + self.spot(s, start) + (0.,)]

    def spot(self, side, f, off=(0., 0.), turn=0.):
        p = self.track.at(f)
        at, yaw = STANCE[side]
        r = rot(p["yaw"], "Z")
        w = Vector((p["x"], p["y"], 0)) + r @ (at + Vector((off[0], off[1], 0)))
        return w.x, w.y, p["yaw"] + yaw + turn

    def step(self, side, lift, land, off=(0., 0.), turn=0., at=None, high=.09):
        self.steps[side].append((lift, land) + self.spot(side, land if at is None else at, off, turn) + (high,))

    def put(self, side, lift, land, x, y, yaw, high=.09):
        self.steps[side].append((lift, land, x, y, yaw, high))

    def walk(self, first, last, count, lead="l", share=.62, high=.09, reach=0., tail=0., front=0.):
        """count steps in turn between two frames; each foot lands where the hips will be over it halfway through its stand.
        tail, front: how far from its place in a stance the last but one stays, and the last comes to stand: a lunge."""
        each = (last - first) / (count + 1 - share if count > 1 else 1)
        for i in range(count):
            side = lead if i % 2 == 0 else "lr"[lead == "l"]
            lift = first + i * each
            land = min(lift + each * (1 + share) * .72, last)
            ahead = land + each * .6 if i < count - 2 else last
            off = front if i == count - 1 else tail if i == count - 2 else reach
            self.step(side, lift, land, (0., off), at=min(ahead, last), high=high)

    def at(self, side, f):
        """(x, y, height, yaw, heel) and whether it stands."""
        row = self.steps[side]
        for i in range(len(row) - 1, 0, -1):
            lift, land, x, y, yaw, high = row[i]
            if f >= land:
                return Vector((x, y, 0)), yaw, 0., True
            if f > lift:
                _, _, x0, y0, yaw0, _ = row[i - 1]
                u = (f - lift) / (land - lift)
                e = u * u * (3 - 2 * u)
                turn = (yaw - yaw0 + 180) % 360 - 180
                up = high * math.sin(math.pi * min(1, u * 1.04)) ** 1.0
                far = math.hypot(x - x0, y - y0)
                heel = min(60., 26 + 60 * far) * math.sin(math.pi * u ** .7) * (1 - u) ** .6 - 14 * min(1, far) * max(0, (u - .6) / .4) * (1 - u) * 5
                return Vector((x0 + (x - x0) * e, y0 + (y - y0) * e, up)), yaw0 + turn * e, heel, False
        _, _, x, y, yaw, _ = row[0]
        return Vector((x, y, 0)), yaw, 0., True


class Skeleton:
    def __init__(self, rig, grip_pose):
        """grip_pose: the bones' own turns in the library's sword idle, for the fingers and the elbows' hinges."""
        bones = rig.data.bones
        self.names = [b.name for b in bones]
        self.parent = {b.name: b.parent.name if b.parent else None for b in bones}
        self.rest = {b.name: b.matrix_local.copy() for b in bones}
        self.head = {n: m.translation.copy() for n, m in self.rest.items()}
        self.rel = {n: self.rest[p].inverted() @ self.rest[n] if p else self.rest[n] for n, p in self.parent.items()}
        self.fingers = {n: q for n, q in grip_pose.items() if n.split("_")[0] in FINGERS}
        idle = self.world({n: (grip_pose.get(n, Quaternion()), Vector()) for n in self.names})
        H = self.head
        self.arms = {}
        for s in "rl":
            up, low, hand = ("upperarm_" + s, "lowerarm_" + s, "hand_" + s)
            a, b = (H[low] - H[up]), (H[hand] - H[low])
            u0, l0, h0 = (self.rest[n].to_3x3() for n in (up, low, hand))
            n = (idle[low].translation - idle[up].translation).cross(idle[hand].translation - idle[low].translation).normalized()
            hinge = idle[up].to_3x3().normalized().inverted() @ n
            self.arms[s] = dict(u0=u0, rel_l=u0.inverted() @ l0, rel_h=l0.inverted() @ h0, a=a.length, b=b.length, hinge=hinge)
        self.reach = {s: self.arms[s]["a"] + self.arms[s]["b"] for s in "rl"}
        held_r = Matrix(((1, 0, 0), (0, 0, 1), (0, -1, 0)))
        held_l = Matrix(((-1, 0, 0), (0, 0, 1), (0, 1, 0)))
        hr, hl = self.rest["hand_r"].to_3x3(), self.rest["hand_l"].to_3x3()
        self.hold_r, self.hold_l = held_r.inverted() @ hr, held_l.inverted() @ hl
        knuckles = sum((H[f + "_01_r"] for f in FINGERS[1:]), Vector()) / 4
        grip = knuckles + Vector((-.035, 0, -.035))
        self.grip_r = hr.inverted() @ (grip - H["hand_r"])
        self.grip_l = hl.inverted() @ (Vector((-grip.x, grip.y, grip.z)) - H["hand_l"])
        # The blade's own axis in the hand: the same as the fragmented weapon of the assassin was built on.
        turn = Matrix.Rotation(-math.pi / 2, 4, "X")
        self.bind = self.rest["hand_r"].inverted() @ move(grip - turn.to_3x3() @ Vector((0, 0, -.13))) @ turn
        self.legs = {}
        for s in "rl":
            hip, knee, ankle, ball = (H[n + s] for n in ("thigh_", "calf_", "foot_", "ball_"))
            self.legs[s] = dict(a=(knee - hip).length, b=(ankle - knee).length, da=(knee - hip).normalized(), db=(ankle - knee).normalized(),
                                heel=ankle - ball)
        self.led = None

    # ---- turns of bones <-> places in the world
    def world(self, local):
        out = {}
        for n in self.names:
            q, v = local[n]
            m = self.rel[n] @ Matrix.LocRotScale(v, q, None)
            out[n] = out[self.parent[n]] @ m if self.parent[n] else m
        return out

    def local(self, world):
        out = {}
        for n in self.names:
            p = self.parent[n]
            m = (world[p] @ self.rel[n]).inverted() @ world[n] if p else self.rel[n].inverted() @ world[n]
            q = m.to_quaternion().normalized()
            out[n] = (q, m.translation.copy() if n in ("root", "pelvis") else Vector())
        return out

    def steel(self, world, along):
        return world["hand_r"] @ self.bind @ Vector((0, 0, along))

    # ---- one pose
    def solve(self, p, feet, phi=None, through=None):
        """
        p: a pose. feet: {side: (place, yaw, heel, stands)}. phi: {side: degrees the elbow is turned from its hint}, see easiest(). through: (point, along the blade, weight): the blade is brought to that point of the court.
        """
        H, D = self.head, {}
        court = move(Vector((p["x"], p["y"], 0))) @ Matrix.Rotation(math.radians(p["yaw"]), 4, "Z")
        back = court.inverted()
        D["root"] = Matrix()

        def turned(name, parent, *turns):
            d = D[parent]
            at = d @ H[name]
            r = Matrix.Identity(3)
            for t in turns:
                r = t @ r
            D[name] = move(at) @ r.to_4x4() @ move(-at) @ d

        hip = H["pelvis"]
        twist, bend = p["twist"], p["bend"]
        D["pelvis"] = move(p["shift"] - Vector((0, 0, p["drop"]))) @ move(hip) @ (
            rot(p["hips"] + twist * .3, "Z") @ rot(p["roll"], "Y") @ rot(-p["tilt"], "X")).to_4x4() @ move(-hip)
        face = (D["pelvis"].to_3x3() @ Vector((1, 0, 0)))
        across = rot(twist * .7, "Z") @ face
        ahead = Vector((0, 0, 1)).cross(across)
        up = "pelvis"
        for name, st, sb in (("spine_01", .25, .3), ("spine_02", .25, .35), ("spine_03", .2, .35)):
            turned(name, up, Matrix.Rotation(math.radians(twist * st), 3, D["pelvis"].to_3x3() @ Vector((0, 0, 1))),
                   Matrix.Rotation(math.radians(-bend * sb), 3, across), Matrix.Rotation(math.radians(p["side"] * sb), 3, ahead))
            up = name
        turned("neck_01", "spine_03", rot(-twist * .25 + p["look"] * .4, "Z"), Matrix.Rotation(math.radians(-p["nod"] * .4), 3, across))
        turned("Head", "neck_01", rot(-twist * .2 + p["look"] * .6, "Z"), Matrix.Rotation(math.radians(bend * .4 - p["nod"] * .6), 3, across))

        # The shoulders help a high reach.
        chest = D["spine_03"].to_3x3()
        for s, sign in (("r", 1), ("l", -1)):
            d = chest.inverted() @ p[s + "_dir"]
            lift = 20 * max(0., d.z) * (1 - .3 * (s == "l"))
            fwd = 12 * max(0., d.y)
            turned("clavicle_" + s, "spine_03", Matrix.Rotation(math.radians(-sign * lift), 3, chest @ Vector((0, 1, 0))),
                   Matrix.Rotation(math.radians(sign * fwd), 3, chest @ Vector((0, 0, 1))))

        self.asked = {}
        shoulder = {s: D["clavicle_" + s] @ H["upperarm_" + s] for s in "rl"}
        want = shoulder["r"] + p["r_dir"] * (p["r_reach"] * self.reach["r"])
        blade, edge = p["blade"], p["edge"]
        hold = frame(blade, edge)

        def right(at, blade):
            hold = frame(blade, edge)
            self._arm(D, "r", shoulder["r"], at, hold @ self.hold_r, p["r_elbow"], 1., phi)
            return D["hand_r"] @ self.rest["hand_r"] @ self.bind

        aim, at = blade.copy(), want.copy()
        b = right(at, aim)
        if not through or through[2] <= 0:
            self.led = None
        else:
            point, along, share = back @ through[0], through[1], through[2]

            def miss(v):
                """How far the blade passes the point, and a little of how far the arm is from what the pose asks."""
                got_to = right(want + Vector(v[:3]), (blade + Vector(v[3:])).normalized()) @ Vector((0, 0, along))
                return np.array([*(got_to - point), *(.012 * v[:3]), *(.005 * v[3:])])

            v = np.zeros(6) if self.led is None else self.led   # goes on from the frame before
            now = miss(v)
            soft = 1e-4
            for _ in range(12):
                slope_ = np.array([(miss(v + step) - now) / .004 for step in np.eye(6) * .004]).T
                go = np.linalg.solve(slope_.T @ slope_ + soft * np.eye(6), -slope_.T @ now)
                go *= min(1, .35 / max(1e-9, float(np.abs(go).max())))
                then = miss(v + go)
                if then @ then < now @ now:
                    done = now @ now - then @ then < 1e-9
                    v, now, soft = v + go, then, soft * .3
                    if done:
                        break
                else:
                    soft *= 12
            self.led = v
            at, aim = want + Vector(v[:3]) * share, (blade + Vector(v[3:]) * share).normalized()
            b = right(at, aim)
        if p["floor"] > 0:
            for _ in range(4):
                tip, guard = b @ Vector((0, 0, .97)), b @ Vector((0, 0, -.12))
                if tip.z >= .035:
                    break
                d = b.to_3x3() @ Vector((0, 0, 1))
                aim = (aim + Vector((0, 0, (.04 - tip.z) * p["floor"] * 1.1))).normalized()
                b = right(at, aim)

        free = shoulder["l"] + p["l_dir"] * (p["l_reach"] * self.reach["l"])
        two = p["two"]
        d = b.to_3x3().normalized() @ Vector((0, 0, 1))
        x = b.to_3x3().normalized() @ Vector((1, 0, 0))
        held_turn = (D["hand_r"].to_3x3() @ self.rest["hand_r"].to_3x3()) @ self.hold_r.inverted() @ self.hold_l
        grip = D["hand_r"] @ self.rest["hand_r"] @ self.grip_r
        held = grip - d * .11 - held_turn @ self.grip_l
        self._arm(D, "l", shoulder["l"], free.lerp(held, two), held_turn, p["l_elbow"], two, phi)

        # Legs.
        self.short = 0.
        spun = back.to_3x3()
        for s in "lr":
            leg = self.legs[s]
            place, yaw, heel, stands = feet[s]
            yaw -= p["yaw"]
            heel += p["heel_" + s] if stands else 0.
            ball = back @ place + Vector((0, 0, H["ball_" + s].z))
            hip = D["pelvis"] @ H["thigh_" + s]
            most = (leg["a"] + leg["b"]) * .997

            def ankle(h):
                r = rot(yaw, "Z") @ rot(-h, "X")
                lift = Vector((0, 0, max(0., math.sin(math.radians(-h)) * .16)))
                return ball + lift + r @ leg["heel"], r

            end, r = ankle(heel)
            if (end - hip).length > most and heel < 88:
                lo, hi = heel, 88.
                for _ in range(14):
                    mid = (lo + hi) / 2
                    if (ankle(mid)[0] - hip).length > most:
                        lo = mid
                    else:
                        hi = mid
                heel = hi
                end, r = ankle(heel)
            gap = (end - hip).length
            self.short = max(self.short, gap - most)
            e = (end - hip).normalized()
            gap = min(gap, most)
            pole = rot(((yaw + 180) % 360 - 180) * .6 + (-1 if s == "r" else 1) * p["knee_" + s], "Z") @ Vector((0, 1, .15))
            pole = (pole - e * pole.dot(e)).normalized()
            along = (leg["a"] ** 2 - leg["b"] ** 2 + gap * gap) / (2 * gap)
            knee = hip + e * along + pole * math.sqrt(max(0., leg["a"] ** 2 - along * along))
            end = hip + e * gap
            n = e.cross(pole).normalized()
            for name, d0, frm, to, at0 in (("thigh_" + s, leg["da"], hip, knee, H["thigh_" + s]), ("calf_" + s, leg["db"], knee, end, H["calf_" + s])):
                m = frame((to - frm), n) @ frame(d0, Vector((1, 0, 0))).inverted()
                D[name] = move(frm) @ m.to_4x4() @ move(-at0)
            D["foot_" + s] = move(end) @ r.to_4x4() @ move(-H["foot_" + s])
            toes = max(0., heel - 62) if stands else heel * .55
            at = D["foot_" + s] @ H["ball_" + s]
            D["ball_" + s] = move(at) @ (rot(yaw, "Z") @ rot(-toes, "X")).to_4x4() @ move(-H["ball_" + s])

        out = {}
        for n in self.names:
            if n in D:
                out[n] = court @ D[n] @ self.rest[n]
            else:
                q = self.fingers.get(n, Quaternion())
                out[n] = out[self.parent[n]] @ self.rel[n] @ q.to_matrix().to_4x4()
        return out

    def _arm(self, D, s, start, wrist, want, hint, hold, phi):
        """Two bones with a real elbow hinge; forearm and wrist turn only as far as a person's (as in sword_swings.py)."""
        ask = (s, start.copy(), wrist.copy(), want.to_quaternion(), hint, hold, D["clavicle_" + s].to_3x3())
        self.asked[s] = ask
        turn = phi[s] if phi is not None else 0.
        _, elbow, end, upper, lower, hand = self._elbow(ask, turn)
        for name, at, r in (("upperarm_" + s, start, upper), ("lowerarm_" + s, elbow, lower), ("hand_" + s, end, hand)):
            D[name] = move(at) @ r.to_4x4() @ self.rest[name].inverted()

    def _elbow(self, ask, turn):
        """The arm with its elbow turned so far round the line from shoulder to wrist, and how badly that sits."""
        s, start, wrist, want_q, hint, hold, chest = ask
        arm = self.arms[s]
        a, b, u0 = arm["a"], arm["b"], chest @ arm["u0"]
        u = wrist - start
        d = min(max(u.length, .1), a + b - .002)
        u.normalize()
        w = start + u * d
        x = (a * a - b * b + d * d) / (2 * d)
        h = math.sqrt(max(a * a - x * x, 0.))
        pole = Matrix.Rotation(math.radians(turn), 3, u) @ (hint - u * hint.dot(u)).normalized()
        elbow = start + u * x + pole * h
        du, dl = (elbow - start).normalized(), (w - elbow).normalized()
        n = du.cross(dl)
        n = n.normalized() if n.length > 1e-4 else du.cross(pole).normalized()
        least = u0.col[1].rotation_difference(du).to_matrix() @ u0
        hinge = least @ arm["hinge"]
        hinge = (hinge - du * hinge.dot(du)).normalized()
        roll = math.degrees(hinge.angle(n)) * (1 if hinge.cross(n).dot(du) >= 0 else -1)
        upper = Matrix.Rotation(math.radians(roll), 3, du) @ least
        lower = Matrix.Rotation(du.angle(dl), 3, n) @ upper @ arm["rel_l"]
        lower = lower.col[1].rotation_difference(dl).to_matrix() @ lower   # the bones are not quite in line at rest
        local = (lower @ arm["rel_h"]).to_quaternion().inverted() @ want_q
        tw = Quaternion((local.w, 0, local.y, 0)).normalized()
        tw = (math.degrees(2 * math.atan2(tw.y, tw.w)) + 180) % 360 - 180
        # Soft stops: a hard one would make the hand jerk where it is reached.
        t = 88 * math.tanh(tw / 88) if abs(tw) < 150 else math.copysign(88 * math.tanh(150 / 88) * (180 - abs(tw)) / 30, tw)
        t *= hold
        lower = Matrix.Rotation(math.radians(t), 3, dl) @ lower
        neutral = (lower @ arm["rel_h"]).to_quaternion()
        local = neutral.inverted() @ want_q
        if local.w < 0:
            local.negate()
        swing = math.degrees(local.angle)
        if swing > 68:
            local = Quaternion().slerp(local, 68 / swing)
        local = Quaternion().slerp(local, hold)
        cost = hold * (abs(tw - t) + max(0., swing - 50) * 1.5) + 1.5 * max(0., abs(roll) - 80) + .12 * abs(turn)
        return cost, elbow, w, upper, lower, (neutral @ local).to_matrix()

    def easiest(self, asked):
        """The turns of an elbow over a whole take that sit best without ever jumping: [ask per frame] -> [degrees per frame]."""
        turns = [t * 15. for t in range(-10, 11)]
        apart = np.abs(np.subtract.outer(turns, turns))
        change = np.where(apart > 32, 1e4, apart * 1.2)
        total, back = np.zeros(len(turns)), []
        for ask in asked:
            step = total[:, None] + change
            back.append(step.argmin(axis=0))
            total = step.min(axis=0) + [self._elbow(ask, t)[0] for t in turns]
        k, out = int(total.argmin()), []
        for row in reversed(back):
            out.append(turns[k])
            k = int(row[k])
        out.reverse()
        kernel = np.exp(-(np.arange(-7, 8) / 2.6) ** 2 / 2)
        wide = np.pad(out, 7, mode="edge")
        return np.convolve(wide, kernel / kernel.sum(), mode="valid").tolist()
