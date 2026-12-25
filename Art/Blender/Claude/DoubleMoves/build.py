"""The poses of the players' own double that the guard has no clip for, the king on the floor of its entrance, and small props.

blender -b --python build.py [-- <folder for preview pictures>]
Writes DoubleMoves_Animations.fbx (guard's bones: Open, Turn, Stance, Lantern), DoubleKing.fbx + _Animations (Reach), DoubleProps.fbx.
"""
import json, math, sys
from pathlib import Path
import bpy, bmesh
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
CHARS = HERE.parents[3] / "Assets/Echo/Art/Characters"
FPS = 30
shots = Path(sys.argv[sys.argv.index("--") + 1]) if "--" in sys.argv else None


def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = FPS


def load(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(path))
    return [o for o in bpy.data.objects if o not in before]


class Rig:
    """Turns bones about axes of the whole figure: x to its right, y ahead, z up."""

    def __init__(self, arm):
        self.arm = arm
        for b in arm.pose.bones:
            b.rotation_mode = "QUATERNION"

    def bone(self, name):
        return self.arm.pose.bones[name]

    def update(self):
        bpy.context.view_layer.update()

    def world(self, name):
        return self.arm.matrix_world @ self.bone(name).matrix

    def put(self, name, matrix):
        self.bone(name).matrix = self.arm.matrix_world.inverted() @ matrix
        self.update()

    def turn(self, name, axis, degrees):
        m = self.world(name)
        at = m.translation.copy()
        r = Matrix.Rotation(math.radians(degrees), 4, Vector(axis))
        self.put(name, Matrix.Translation(at) @ r @ Matrix.Translation(-at) @ m)

    def swing(self, name, now, wanted):
        """Turns a bone so that what points along now points along wanted."""
        m = self.world(name)
        at = m.translation.copy()
        r = Vector(now).rotation_difference(Vector(wanted)).to_matrix().to_4x4()
        self.put(name, Matrix.Translation(at) @ r @ Matrix.Translation(-at) @ m)

    def aim(self, name, child, wanted):
        self.swing(name, self.world(child).translation - self.world(name).translation, wanted)

    def move(self, name, by):
        self.put(name, Matrix.Translation(Vector(by)) @ self.world(name))

    def key(self, frame):
        for b in self.arm.pose.bones:
            b.keyframe_insert("location", frame=frame)
            b.keyframe_insert("rotation_quaternion", frame=frame)


def base(rig, action, seconds):
    """The pose of one of the guard's own clips, as plain bone values."""
    rig.arm.animation_data_create()
    rig.arm.animation_data.action = action
    frame = action.frame_range[0] + seconds * FPS
    bpy.context.scene.frame_set(int(frame), subframe=frame - int(frame))
    values = [(b, b.location.copy(), b.rotation_quaternion.copy()) for b in rig.arm.pose.bones]
    rig.arm.animation_data.action = None
    for b, at, turn in values:
        b.location, b.rotation_quaternion = at, turn
    rig.update()


def export(path, objects, bake):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.hide_set(False)
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_ALL",
                             add_leaf_bones=False, bake_anim=bake, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0., mesh_smooth_type="FACE", colors_type="LINEAR",
                             use_armature_deform_only=False, primary_bone_axis="Y", secondary_bone_axis="X")


def picture(name, look, frm, frames, action=None, arm=None):
    if shots is None:
        return
    scene = bpy.context.scene
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.data.lens = 60
    cam.location = frm
    cam.rotation_euler = (Vector(look) - Vector(frm)).to_track_quat("-Z", "Y").to_euler()
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "VERTEX"
    scene.render.resolution_x = scene.render.resolution_y = 320
    scene.render.image_settings.file_format = "JPEG"
    if arm:
        arm.animation_data.action = action
    for f in frames:
        scene.frame_set(f)
        scene.render.filepath = str(shots / f"{name}_{f:02d}.jpg")
        bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam)


# ---- The guard's bones --------------------------------------------------------------------------------------------------

fresh()
load(CHARS / "EchoGuard/EchoGuard.fbx")
body = [o for o in bpy.data.objects]
arm = next(o for o in body if o.type == "ARMATURE")
other = load(CHARS / "EchoGuard/EchoGuard_Animations.fbx")
clips = {a.name.split("|")[-1]: a for a in bpy.data.actions}
for o in other:
    bpy.data.objects.remove(o)
rig = Rig(arm)

# The sword's own directions in the hand, from the model at rest: along the blade, and its flat side.
rest = arm.matrix_world @ arm.data.bones["hand_r"].matrix_local
blade_in_hand = rest.inverted().to_3x3() @ Vector((0, 1, 0))
flat_in_hand = rest.inverted().to_3x3() @ Vector((0, 0, 1))


def hold(blade, flat=None):
    """Points the sword, by the hand."""
    rig.swing("hand_r", rig.world("hand_r").to_3x3() @ blade_in_hand, Vector(blade).normalized())
    if flat is not None:
        axis = (rig.world("hand_r").to_3x3() @ blade_in_hand).normalized()
        now = rig.world("hand_r").to_3x3() @ flat_in_hand
        want = Vector(flat)
        a, b = (v - axis * v.dot(axis) for v in (now, want))
        angle = math.atan2(axis.dot(a.cross(b)), a.dot(b))
        rig.turn("hand_r", axis, math.degrees(angle))


def arm_r(upper, lower):
    rig.aim("upperarm_r", "lowerarm_r", upper)
    rig.aim("lowerarm_r", "hand_r", lower)


def arm_l(upper, lower):
    rig.aim("upperarm_l", "lowerarm_l", upper)
    rig.aim("lowerarm_l", "hand_l", lower)


made = []


def take(name):
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    arm.animation_data.action = action
    made.append(action)
    return action


def pose(name, clip, at, keys):
    """keys: (frame, what to do on top of the clip's pose)."""
    done = []
    for frame, shape in keys:
        base(rig, clips[clip], at)
        shape()
        done.append((frame, [(b, b.location.copy(), b.rotation_quaternion.copy()) for b in arm.pose.bones]))
    take(name)
    last = {}
    for frame, values in done:
        for b, loc, turn in values:
            if b.name in last and last[b.name].dot(turn) < 0:
                turn = -turn
            last[b.name] = turn.copy()
            b.location, b.rotation_quaternion = loc, turn
        rig.key(frame)


def opened(breath):
    """It has nothing left in its arms: they hang wide, the blade drags behind it, and its breast lies bare."""
    def shape():
        rig.move("pelvis", (0, -0.03, -0.015 * breath))
        rig.turn("spine_01", (1, 0, 0), 5 + 2 * breath)
        rig.turn("spine_02", (1, 0, 0), 7 + 2 * breath)
        rig.turn("spine_03", (1, 0, 0), 9 + 3 * breath)
        rig.turn("neck_01", (1, 0, 0), -12 - 6 * breath)
        rig.turn("Head", (1, 0, 0), -16 - 8 * breath)
        rig.turn("Head", (0, 1, 0), 15)
        arm_r((0.62, -0.42, -0.66 - 0.04 * breath), (0.5, -0.45, -0.74))
        hold((0.42, -0.72, -0.55), (0.3, 0.4, 1))
        arm_l((-0.7, -0.25, -0.62 + 0.05 * breath), (-0.55, 0.18, -0.8))
        rig.turn("hand_l", (0, 1, 0), 25)
    return shape


pose("Open", "Guard_Idle", 0, [(0, opened(0)), (12, opened(1)), (24, opened(0))])


def upright(turned, up=1.0):
    """The sword stands before its face, and turns over about itself."""
    def shape():
        rig.turn("spine_03", (1, 0, 0), 3)
        arm_r((0.42, 0.62, -0.6), (-0.42, 0.62, 0.62))
        angle = math.radians(-90 + 180 * turned)
        hold((0.02, 0.1, 1), (math.sin(angle), math.cos(angle), 0))
        arm_l((-0.45, 0.45, -0.72), (0.62, 0.72, 0.2))
    return shape


pose("Turn", "Guard_Idle", 0, [(0, upright(0)), (3, upright(0.04)), (7, upright(0.55)), (11, upright(1)), (18, upright(1))])


def crossed(sway):
    """The sword lies across its breast in both hands."""
    def shape():
        rig.turn("spine_02", (0, 0, 1), -8)
        rig.turn("spine_03", (1, 0, 0), -4 + 1.5 * sway)
        rig.turn("Head", (1, 0, 0), -5)
        rig.turn("Head", (0, 0, 1), 8)
        arm_r((0.55, 0.45, -0.68), (-0.18, 0.92, 0.3 + 0.03 * sway))
        hold((-0.98, 0.1, 0.2), (0, 0.25, 1))
        arm_l((-0.62, 0.42, -0.62), (0.02, 0.86, 0.5 + 0.03 * sway))
        rig.turn("hand_l", (1, 0, 0), 50)
    return shape


pose("Stance", "Parry", 0.2, [(0, crossed(0)), (15, crossed(1)), (30, crossed(0))])


def lifted(sway):
    """An arm that holds up a lantern."""
    def shape():
        arm_r((0.12, 0.9, -0.12), (0.0, 0.93, 0.32 + 0.03 * sway))
        hold((0, 0.35, 1), (1, 0, 0))
    return shape


pose("Lantern", "Guard_Idle", 0, [(0, lifted(0)), (30, lifted(1)), (60, lifted(0))])

for action in list(bpy.data.actions):
    if action not in made:
        bpy.data.actions.remove(action)
for action, frames in zip(made, ([0, 12], [0, 7, 11], [0], [0])):
    picture(action.name, (0, 0.1, 0.95), (1.8, 5.4, 3.0), frames, action, arm)
arm.animation_data.action = made[0]
export(HERE / "DoubleMoves_Animations.fbx", [arm], True)

# ---- The king -----------------------------------------------------------------------------------------------------------

fresh()
load(CHARS / "Residents/Fishmonger.fbx")
for o in [o for o in bpy.data.objects if o.name.startswith("Prop")]:
    bpy.data.objects.remove(o)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
arm.name = "Armature"
king = next(o for o in bpy.data.objects if o.type == "MESH")
king.name = "King_Body"
rig = Rig(arm)
arm.animation_data_create()


def reaching(out, sunk):
    """On his belly, on one elbow; the other arm stretches for the crown, and in the end it doesn't get there."""
    def shape():
        for b in arm.pose.bones:
            b.location, b.rotation_quaternion = (0, 0, 0), (1, 0, 0, 0)
        rig.update()
        m = rig.world("pelvis")
        flat = Matrix.Rotation(math.radians(-84), 4, "X")
        rig.put("pelvis", Matrix.Translation((0, -0.55, 0.2)) @ flat @ Matrix.Translation(-m.translation) @ m)
        up = 1 - sunk
        rig.turn("spine_01", (1, 0, 0), 8 * up)
        rig.turn("spine_02", (1, 0, 0), 11 * up)
        rig.turn("spine_03", (1, 0, 0), 11 * up)
        rig.turn("neck_01", (1, 0, 0), 14 * up)
        rig.turn("Head", (1, 0, 0), 22 * up + 4)
        rig.turn("Head", (0, 1, 0), -30 * sunk)
        rig.aim("upperarm_r", "lowerarm_r", (0.9 - 0.7 * out, 0.15 + 0.75 * out, 0.12 - 0.3 * sunk))
        rig.aim("lowerarm_r", "hand_r", (-0.5 + 0.45 * out, 0.95, 0.12 - 0.22 * sunk))
        rig.aim("upperarm_l", "lowerarm_l", (-0.75, 0.15, -0.5 * up - 0.12))
        rig.aim("lowerarm_l", "hand_l", (0.35, 0.92, -0.06))
        rig.aim("thigh_r", "calf_r", (0.12, -1, -0.05))
        rig.aim("calf_r", "foot_r", (0.08, -1, -0.03))
        rig.aim("thigh_l", "calf_l", (-0.3, -0.95, -0.05))
        rig.aim("calf_l", "foot_l", (0.12, -1, -0.03))
    return shape


action = bpy.data.actions.new("Reach")
arm.animation_data.action = action
for frame, out, sunk in ((0, 0.0, 0.1), (24, 0.35, 0.0), (36, 0.3, 0.05), (66, 1.0, 0.0), (76, 0.94, 0.0), (90, 1.0, 0.05), (104, 0.9, 0.9), (112, 0.92, 1.0), (130, 0.92, 1.0)):
    reaching(out, sunk)()
    rig.key(frame)

# His robe: a wide sheet from his shoulders over the floor behind him, in folds. Made in the pose of frame 24 and hung on the pelvis.
bpy.context.scene.frame_set(24)
robe = bpy.data.meshes.new("King_Robe")
bm = bmesh.new()
rows, cols = 15, 17
chest = rig.world("spine_03").translation
grid = []
for i in range(rows):
    v = i / (rows - 1)
    y = chest.y + 0.16 - 2.15 * v
    half = 0.27 + 0.42 * v ** 0.8
    line = []
    for k in range(cols):
        u = k / (cols - 1) * 2 - 1
        over = math.exp(-(u * half / (0.3 + 0.12 * v)) ** 4)
        fold = 0.035 * math.sin(u * 13 + v * 5) * (0.3 + v)
        high = max((chest.z + 0.19) * (1 - 0.8 * v), 0.4 - 0.08 * v)
        z = 0.03 + over * high + max(0, fold)
        ragged = 0.12 * math.sin(k * 2.7) * v if i == rows - 1 else 0
        line.append(bm.verts.new((u * half + 0.05 * math.sin(v * 6), y + ragged, z)))
    grid.append(line)
for i in range(rows - 1):
    for k in range(cols - 1):
        bm.faces.new((grid[i][k], grid[i + 1][k], grid[i + 1][k + 1], grid[i][k + 1]))
# Long white hair instead of a cap, down over the collar.
skull = rig.world("Head")
top = skull.translation + (skull.to_3x3() @ (arm.data.bones["Head"].matrix_local.inverted().to_3x3() @ (arm.matrix_world.inverted().to_3x3() @ Vector((0, 0, 1))))).normalized() * 0.13
hair = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=0.135)["verts"]
for vert in hair:
    vert.co = vert.co * (1 + 0.12 * math.sin(vert.co.x * 90 + vert.co.y * 60)) + top + Vector((0, -0.02, 0.02))
for k in range(9):
    a = (k / 8 - 0.5) * 2.6
    root = top + Vector((math.sin(a) * 0.12, -0.05 - 0.05 * math.cos(a), 0.02))
    tip = root + Vector((math.sin(a) * 0.2, -0.24 - 0.1 * math.cos(a * 2), -0.1))
    side = Vector((0.045 * math.cos(a), 0.045 * math.sin(a), 0))
    up = Vector((0, 0, 0.045))
    base_v = [bm.verts.new(root + side), bm.verts.new(root + up), bm.verts.new(root - side), bm.verts.new(root - up)]
    end = bm.verts.new(tip)
    for i in range(4):
        bm.faces.new((base_v[i], base_v[(i + 1) % 4], end))
heads = {vert.index for vert in king.data.vertices if (king.matrix_world @ vert.co).z > 1.6}
cut = bmesh.new()
cut.from_mesh(king.data)
bmesh.ops.delete(cut, geom=[v for v in cut.verts if v.index in heads], context="VERTS")
cut.to_mesh(king.data)
cut.free()
# A collar round his neck.
ring = []
for k in range(14):
    a = k / 14 * math.tau
    c = chest + Vector((0, 0.2, 0.06))
    ring.append([bm.verts.new(c + Vector((math.cos(a) * r, 0.05 * h + math.sin(a) * 0.05, math.sin(a) * r * 0.8))) for r, h in ((0.13, 1), (0.25, -1), (0.2, -2.2))])
for k in range(14):
    for h in range(2):
        a, b = ring[k], ring[(k + 1) % 14]
        bm.faces.new((a[h], a[h + 1], b[h + 1], b[h]))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
first = rows * cols
hairs = set(range(first, first + 42 + 9 * 5))
bm.verts.index_update()
bm.to_mesh(robe)
bm.free()
shade = robe.color_attributes.new("Shade", "FLOAT_COLOR", "CORNER")
for loop in robe.loops:
    n = robe.vertices[loop.vertex_index].normal
    # His robe is dark, his hair and later his face and hands are bright: that is what reads from afar.
    light = 0.95 if loop.vertex_index in hairs else 0.22 + 0.3 * max(0, n.z)
    shade.data[loop.index].color = (light, light, light, 1)
bright = {g.index for g in king.vertex_groups if g.name == "Head" or g.name.split("_")[0] in ("hand", "lowerarm", "neck", "thumb", "index", "middle", "ring", "pinky")}
for layer in king.data.color_attributes:
    points = layer.domain == "POINT"
    for i in range(len(layer.data)):
        vert = king.data.vertices[i if points else king.data.loops[i].vertex_index]
        main = max(vert.groups, key=lambda g: g.weight).group if vert.groups else -1
        light = 0.95 if main in bright else 0.35
        layer.data[i].color = (light, light, light, 1)
material = bpy.data.materials.new("KG_robe")
robe.materials.append(material)
cloth = bpy.data.objects.new("King_Robe", robe)
bpy.context.scene.collection.objects.link(cloth)
# Bound as it lies in this pose: its rest place is what the pelvis takes back to there.
pose_m = rig.world("pelvis")
rest_m = arm.matrix_world @ arm.data.bones["pelvis"].matrix_local
for vert in robe.vertices:
    vert.co = rest_m @ pose_m.inverted() @ vert.co
pose_h, rest_h = rig.world("Head"), arm.matrix_world @ arm.data.bones["Head"].matrix_local
hair_m = rest_h @ pose_h.inverted() @ (rest_m @ pose_m.inverted()).inverted()
group = cloth.vertex_groups.new(name="pelvis")
group.add([v.index for v in robe.vertices if v.index not in hairs], 1.0, "REPLACE")
for i in hairs:
    robe.vertices[i].co = hair_m @ robe.vertices[i].co
cloth.vertex_groups.new(name="Head").add(sorted(hairs), 1.0, "REPLACE")
cloth.parent = arm
cloth.matrix_parent_inverse = arm.matrix_world.inverted()
cloth.modifiers.new("Armature", "ARMATURE").object = arm
picture("King", (0, 0.1, 0.2), (2.4, 3.6, 2.6), [0, 66, 112], action, arm)
picture("KingSide", (0, -0.4, 0.2), (4.6, 0.4, 2.0), [0, 66, 112], action, arm)
export(HERE / "DoubleKing.fbx", [arm, king, cloth], False)
export(HERE / "DoubleKing_Animations.fbx", [arm], True)

# ---- Small things -------------------------------------------------------------------------------------------------------

fresh()


def solid(name, build, colour):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    build(bm)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    col = mesh.color_attributes.new("Shade", "FLOAT_COLOR", "CORNER")
    for p in mesh.polygons:
        light = 0.62 + 0.38 * max(0, p.normal.z)
        for i in p.loop_indices:
            col.data[i].color = (*[c * light for c in colour], 1)
    mesh.materials.append(bpy.data.materials.get("DP_painted") or bpy.data.materials.new("DP_painted"))
    o = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(o)
    return o


def crown(first, last):
    """A part of the crown: a band with tall points."""
    def build(bm):
        steps, r = 24, 0.17
        def at(a, radius, z):
            return bm.verts.new((math.cos(a) * radius, math.sin(a) * radius, z))
        rows = []
        for i in range(first, last + 1):
            a = i / steps * math.tau
            point = i % 4 == 0
            top = 0.075 if not point else (0.27 if i % 8 == 0 else 0.19)
            lean = 1.0 if not point else 1.18
            rows.append((at(a, r, 0), at(a, r * lean, top), at(a, r - 0.022, 0), at(a, r * lean - (0.022 if not point else 0.008), top)))
        for a, b in zip(rows, rows[1:]):
            bm.faces.new((a[0], b[0], b[1], a[1]))
            bm.faces.new((a[2], a[3], b[3], b[2]))
            bm.faces.new((a[1], b[1], b[3], a[3]))
            bm.faces.new((a[0], a[2], b[2], b[0]))
        for e, flip in ((rows[0], 1), (rows[-1], 0)):
            bm.faces.new((e[0], e[1], e[3], e[2]))
    return build


def crest(bm):
    """What the first guards wore on their masks: three blades of ivory over the brow."""
    for x, h, lean in ((0, 0.17, 0), (-0.05, 0.12, -0.05), (0.05, 0.12, 0.05)):
        a = bm.verts.new((x - 0.018, 0, 0)); b = bm.verts.new((x + 0.018, 0, 0)); c = bm.verts.new((x, 0.02, 0.01)); d = bm.verts.new((x, -0.012, 0.01))
        mid = [bm.verts.new((x + lean * 0.5 + s, o, h * 0.45)) for s, o in ((-0.022, 0), (0.022, 0), (0, 0.022), (0, -0.012))]
        tip = bm.verts.new((x + lean, -0.02, h))
        low = [a, b, c, d]
        for i, k in ((0, 2), (2, 1), (1, 3), (3, 0)):
            bm.faces.new((low[i], low[k], mid[k], mid[i]))
            bm.faces.new((mid[i], mid[k], tip))
        bm.faces.new((a, d, b, c))


gold, ivory = (0.95, 0.72, 0.3), (0.93, 0.89, 0.8)
things = [solid("Crown_A", crown(0, 13), gold), solid("Crown_B", crown(14, 23), gold), solid("Crest", crest, ivory)]
export(HERE / "DoubleProps.fbx", things, False)
things[1].location = (0.5, 0, 0)
things[2].location = (0.25, 0.4, 0)
picture("Props", (0.2, 0.1, 0.1), (1.0, 1.8, 1.2), [0])
(HERE / "DoubleProps.materials.json").write_text(json.dumps({"DP_painted": dict(kind="toon", color="#ffffff", shade=True, shadow=0.6)}, indent=2) + "\n", encoding="utf-8", newline="\n")
print("DONE")
