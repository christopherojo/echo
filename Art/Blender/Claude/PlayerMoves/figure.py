"""Poses a two-legged figure on the guard's bones (the players, the Lunger, the Raker, the Wayguard) by where its hands, feet and hips are.

A pose is a dict; whatever it leaves out stays as in the clip the figure starts from. x is to its right, y ahead, z up, metres and degrees:
  hips  (x, y, z) moved from where they are        lean  (ahead, to its right, turned to its left) of the hips
  chest, head  the same three, on top of the hips' (the chest's share goes over three bones)
  hand_l, hand_r, foot_l, foot_r  (x, y, z) in the world      elbow_l, elbow_r, knee_l, knee_r  which way they point
  toes_l, toes_r  (turned to its left, tipped down)            blade  where the thing in the right hand points, flat  where its flat side looks
Times in between are solved anew in every frame, so that a planted foot stays where it is.
"""
import math
import bpy
from mathutils import Matrix, Quaternion, Vector

FPS = 30


def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = FPS


def load(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(path))
    return [o for o in bpy.data.objects if o not in before]


def smooth(t):
    return t * t * (3 - 2 * t)


class Figure:
    def __init__(self, arm):
        self.arm = arm
        for b in arm.pose.bones:
            b.rotation_mode = "QUATERNION"
        arm.animation_data_create()
        rest = arm.matrix_world @ arm.data.bones["hand_r"].matrix_local
        self.blade_in_hand = rest.inverted().to_3x3() @ Vector((0, 1, 0))
        self.flat_in_hand = rest.inverted().to_3x3() @ Vector((0, 0, 1))
        self.made = []

    # ---- Bones in the world

    def world(self, name):
        return self.arm.matrix_world @ self.arm.pose.bones[name].matrix

    def at(self, name):
        return self.world(name).translation.copy()

    def put(self, name, matrix):
        self.arm.pose.bones[name].matrix = self.arm.matrix_world.inverted() @ matrix
        bpy.context.view_layer.update()

    def spin(self, name, rotation):
        m = self.world(name)
        at = m.translation.copy()
        self.put(name, Matrix.Translation(at) @ rotation.to_4x4() @ Matrix.Translation(-at) @ m)

    def aim(self, name, child, wanted):
        self.spin(name, (self.at(child) - self.at(name)).rotation_difference(Vector(wanted)).to_matrix())

    def values(self):
        return {b.name: (b.location.copy(), b.rotation_quaternion.copy()) for b in self.arm.pose.bones}

    def restore(self, values):
        for name, (at, turn) in values.items():
            b = self.arm.pose.bones[name]
            b.location, b.rotation_quaternion, b.scale = at, turn, (1, 1, 1)
        bpy.context.view_layer.update()

    def sample(self, action, seconds):
        """A moment of a clip, as plain bone values; below 0 its last frame."""
        self.arm.animation_data.action = action
        first, last = action.frame_range
        frame = last if seconds < 0 else first + seconds * FPS
        bpy.context.scene.frame_set(int(frame), subframe=frame - int(frame))
        values = self.values()
        self.arm.animation_data.action = None
        self.restore(values)
        return values

    def start(self, values):
        """The pose everything after this is told from."""
        self.base = values
        self.restore(values)
        self.usual = dict(hips=(0, 0, 0), lean=(0, 0, 0), chest=(0, 0, 0), head=(0, 0, 0), toes_l=(0, 0), toes_r=(0, 0),
                          hand_l=tuple(self.at("hand_l")), hand_r=tuple(self.at("hand_r")), foot_l=tuple(self.at("foot_l")), foot_r=tuple(self.at("foot_r")),
                          elbow_l=(-0.7, -0.6, -0.4), elbow_r=(0.7, -0.6, -0.4), knee_l=(-0.15, 1, 0), knee_r=(0.2, 1, 0),
                          blade=tuple((self.world("hand_r").to_3x3() @ self.blade_in_hand).normalized()), raw=0.0)

    @staticmethod
    def bend(ahead, side, turned):
        return (Matrix.Rotation(math.radians(turned), 3, "Z") @ Matrix.Rotation(math.radians(side), 3, "Y") @ Matrix.Rotation(math.radians(-ahead), 3, "X"))

    def reach(self, upper, lower, end, target, pole):
        """Two bones to a point, the joint between them towards the pole."""
        a, target = self.at(upper), Vector(target)
        one, two = (self.at(lower) - a).length, (self.at(end) - self.at(lower)).length
        way = target - a
        far = min(max(way.length, abs(one - two) + 0.01), one + two - 0.002)
        way.normalize()
        pole = Vector(pole)
        pole -= way * pole.dot(way)
        if pole.length < 1e-4:
            pole = Vector((0, 0, 1)) - way * way.z
        pole.normalize()
        along = (one * one - two * two + far * far) / (2 * far)
        joint = a + way * along + pole * math.sqrt(max(0, one * one - along * along))
        self.aim(upper, lower, joint - a)
        self.aim(lower, end, a + way * far - self.at(lower))

    def pose(self, p, raw=None):
        p = {**self.usual, **p}
        self.restore(self.base)
        feet = {s: self.world("foot_" + s).to_3x3() for s in "lr"}
        hand = self.world("hand_l").to_3x3()
        m = self.world("pelvis")
        hips = self.bend(*p["lean"])
        self.put("pelvis", Matrix.Translation(m.translation + Vector(p["hips"])) @ hips.to_4x4() @ Matrix.Translation(-m.translation) @ m)
        # The chest and the head bend about the hips' own axes, so that somebody who lies down can still sit up.
        for bone, share in (("spine_01", 0.25), ("spine_02", 0.35), ("spine_03", 0.4)):
            self.spin(bone, hips @ self.bend(*[v * share for v in p["chest"]]) @ hips.inverted())
        for bone, share in (("neck_01", 0.35), ("Head", 0.65)):
            self.spin(bone, hips @ self.bend(*[v * share for v in p["head"]]) @ hips.inverted())
        for s in "lr":
            self.reach("upperarm_" + s, "lowerarm_" + s, "hand_" + s, p["hand_" + s], p["elbow_" + s])
            self.reach("thigh_" + s, "calf_" + s, "foot_" + s, p["foot_" + s], p["knee_" + s])
            turned, tipped = p["toes_" + s]
            sole = Matrix.Rotation(math.radians(turned), 3, "Z") @ Matrix.Rotation(math.radians(-tipped), 3, "X") @ feet[s]
            at = self.at("foot_" + s)
            self.put("foot_" + s, Matrix.Translation(at) @ sole.to_4x4())
        now = self.world("hand_r").to_3x3() @ self.blade_in_hand
        self.spin("hand_r", now.rotation_difference(Vector(p["blade"]).normalized()).to_matrix())
        if "flat" in p:
            m = self.world("hand_r").to_3x3()
            axis, now = (m @ self.blade_in_hand).normalized(), m @ self.flat_in_hand
            a, b = (v - axis * v.dot(axis) for v in (now, Vector(p["flat"])))
            self.spin("hand_r", Matrix.Rotation(math.atan2(axis.dot(a.cross(b)), a.dot(b)), 3, axis))
        if raw is not None and p["raw"] > 0:
            for name, (at, turn) in raw.items():
                b = self.arm.pose.bones[name]
                b.location = b.location.lerp(at, p["raw"])
                b.rotation_quaternion = b.rotation_quaternion.slerp(turn, p["raw"])
            bpy.context.view_layer.update()

    # ---- Clips

    def clip(self, name, seconds, keys, raw=None):
        """keys: a function of the time (s) that gives a pose, or [(time, pose)], eased from one to the next."""
        frames = round(seconds * FPS)
        poses = []
        lowest = 9
        for i in range(frames + 1):
            t = i / FPS
            self.pose(keys(t) if callable(keys) else self.between(keys, t), raw)
            poses.append(self.values())
            lowest = min(lowest, *(self.at(b).z for b in ("ball_l", "ball_r", "calf_l", "calf_r", "hand_l", "hand_r", "Head", "pelvis")))
        action = bpy.data.actions.new(name)
        action.use_fake_user = True
        self.arm.animation_data.action = action
        last = {}
        for i, values in enumerate(poses):
            for bone, (at, turn) in values.items():
                if bone in last and last[bone].dot(turn) < 0:
                    turn.negate()
                last[bone] = turn
                b = self.arm.pose.bones[bone]
                b.location, b.rotation_quaternion, b.scale = at, turn, (1, 1, 1)
                b.keyframe_insert("location", frame=i + 1)
                b.keyframe_insert("rotation_quaternion", frame=i + 1)
        for curve in action.fcurves:
            for key in curve.keyframe_points:
                key.interpolation = "LINEAR"
        self.arm.animation_data.action = None
        self.made.append(action)
        print(f"CLIP {name} {frames / FPS:.2f} s, lowest joint {lowest:.3f}")

    def between(self, keys, t):
        """Every part of the pose goes its own way from the last key that names it to the next one that does."""
        out = {}
        for part in {part for _, pose in keys for part in pose}:
            named = [(at, pose[part]) for at, pose in keys if part in pose]
            if named[0][0] > 0:
                named.insert(0, (0, self.usual.get(part, named[0][1])))
            before = [k for k in named if k[0] <= t + 1e-6][-1]
            after = next((k for k in named if k[0] > t + 1e-6), before)
            share = 0 if after[0] == before[0] else smooth((t - before[0]) / (after[0] - before[0]))
            a, b = before[1], after[1]
            out[part] = a + (b - a) * share if isinstance(a, (int, float)) else tuple(x + (y - x) * share for x, y in zip(a, b))
        return out

    def export(self, path):
        keep = set(self.made)
        for action in list(bpy.data.actions):
            if action not in keep:
                bpy.data.actions.remove(action)
        # The bones themselves go into the file as they rest, not as the first clip leaves them.
        self.restore({b.name: (Vector((0, 0, 0)), Quaternion()) for b in self.arm.pose.bones})
        bpy.ops.object.select_all(action="DESELECT")
        self.arm.hide_set(False)
        self.arm.select_set(True)
        bpy.context.view_layer.objects.active = self.arm
        bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"ARMATURE"}, apply_scale_options="FBX_SCALE_ALL",
                                 add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                                 bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, use_armature_deform_only=False,
                                 primary_bone_axis="Y", secondary_bone_axis="X")
        print("WROTE", path)
