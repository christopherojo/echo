"""Skeletons, joints and clips for Highmarch's foes that are not people (Ramkin, Rimebell).

A pose is a handful of numbers; the model's own solve() turns them into bones and clip() bakes every frame. Clips stay in
place: the game moves the root. Models face +Y with Z up. Angles in degrees.
"""
from toonkit import *

X, Y, Z = V((1, 0, 0)), V((0, 1, 0)), V((0, 0, 1))
REST, PARENT, FAULTS, _rig = {}, {}, {}, []
move = lambda v: Matrix.Translation(V(v))
turn = lambda c, deg, axis: move(c) @ Matrix.Rotation(radians(deg), 4, axis) @ move(-V(c))
lerp = lambda a, b, t: a + (b - a) * t

def skeleton(bones):
    """bones: (name, head, tail, parent or None), parents first."""
    data = bpy.data.armatures.new("Armature")
    rig = bpy.data.objects.new("Armature", data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for name, head, tail, parent in bones:
        b = data.edit_bones.new(name)
        b.head, b.tail = V(head), V(tail)
        if parent:
            b.parent = data.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    know(rig)
    REST.update({b.name: b.matrix_local.copy() for b in data.bones})
    PARENT.update({b.name: b.parent.name if b.parent else None for b in data.bones})
    _rig.append(rig)
    return rig

# ---- small makers ---------------------------------------------------------------------------------------------------
def frame_of(axis):
    d = V(axis).normalized()
    u = d.cross(Z if abs(d.z) < .9 else Y).normalized()
    return d, u, d.cross(u)

def lathe(c, axis, profile, tint, weight, n=12, caps=(True, True), spin=0., **kw):
    """Rings of (distance along the axis, radius); the profile carries its own chamfers."""
    c, (d, u, w) = V(c), frame_of(axis)
    return rings([[c + d * h + (u * cos(a) + w * sin(a)) * r for a in [spin + 2 * pi * k / n for k in range(n)]] for h, r in profile], tint, weight, caps=caps, **{**kw, "bevel": 0})

def ball(c, r, tint, weight, n=8, **kw):
    return lathe(c, Z, [(sin(radians(t)) * r, cos(radians(t)) * r) for t in (-64, -24, 24, 64)], tint, weight, n, **{"tone": (.70, 1.08), **kw})

def wisp(p, tint, size=9, much=.3):
    """The same paint, uneven."""
    return tint * (1 + much * noise.noise(V(p) * size))

def patch(at, us, vs, tint, weight, thick, **kw):
    """A plate cut from a surface: at(u, v) gives point and normal; vs may depend on u."""
    grid = [[at(u, v) for v in (vs(u) if callable(vs) else vs)] for u in us]
    return sheet(grid, tint, weight, thick, False, **kw)

steps = lambda a, b, n: [a + (b - a) * k / n for k in range(n + 1)]

class Chain:
    """Two bones from h over k to s, bending in the plane given by a pole."""
    def __init__(self, h, k, s, pole):
        self.h, self.k, self.s, self.pole, self.a, self.b = V(h), V(k), V(s), V(pole), (V(k) - V(h)).length, (V(s) - V(k)).length
        e = (self.s - self.h).normalized()
        self.n = -e.cross((self.k - self.h) - e * (self.k - self.h).dot(e)).normalized()

    def solve(self, goal):
        to = goal - self.h
        gap = max(abs(self.a - self.b) * 1.02, min(to.length, (self.a + self.b) * .999))
        e = to.normalized()
        pole = (self.pole - e * self.pole.dot(e)).normalized()
        along = (self.a ** 2 - self.b ** 2 + gap * gap) / (2 * gap)
        k = self.h + e * along + pole * math.sqrt(max(0, self.a ** 2 - along * along))
        s = self.h + e * gap
        n = -e.cross(pole).normalized()
        frame = lambda d, n: Matrix((d, n, d.cross(n))).transposed()
        swing = lambda d0, d1, at0, at1: move(at1) @ (frame(d1.normalized(), n) @ frame(d0.normalized(), self.n).transposed()).to_4x4() @ move(-at0)
        return swing(self.k - self.h, k - self.h, self.h, self.h), swing(self.s - self.k, s - k, self.k, k), s

# ---- clips ----------------------------------------------------------------------------------------------------------
EASE = {"inout": lambda t: t * t * (3 - 2 * t), "in": lambda t: t ** 2.4, "out": lambda t: 1 - (1 - t) ** 3,
        "spring": lambda t: 1 - math.exp(-5.5 * t) * cos(t * 9.5), "line": lambda t: t}

def fault(kind, size):
    FAULTS[kind] = max(FAULTS.get(kind, 0), size)

def clip(name, base, solve, *keys, also=None):
    """keys: (frame, how it arrives, changes); values carry over. also(frame) adds small motions on top."""
    poses, now = [], dict(base)
    for f, how, changes in keys:
        assert set(changes) <= set(base), set(changes) - set(base)
        now = {**now, **changes}
        poses.append((f, how, now))
    rig = _rig[0]
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.animation_data_create()
    rig.animation_data.action = act
    FAULTS.clear()
    last = {}
    for f in range(poses[-1][0] + 1):
        for (f0, _, a), (f1, how, b) in zip(poses, poses[1:]):
            if f <= f1:
                t = 1 if f == f1 else EASE[how]((f - f0) / (f1 - f0))
                p = {k: a[k] + (b[k] - a[k]) * t for k in a}
                break
        for k, v in (also(f) if also else {}).items():
            p[k] += v
        d = solve(p)
        for bone in rig.pose.bones:
            up, r = PARENT[bone.name], REST[bone.name]
            local = r.inverted() @ ((d[up].inverted() if up else Matrix()) @ d[bone.name]) @ r
            q = local.to_quaternion()
            if bone.name in last and last[bone.name].dot(q) < 0:
                q.negate()
            last[bone.name] = q
            bone.rotation_mode = "QUATERNION"
            bone.location, bone.rotation_quaternion = local.to_translation(), q
            bone.keyframe_insert("location", frame=f + 1)
            bone.keyframe_insert("rotation_quaternion", frame=f + 1)
    for c in act.fcurves:
        for k in c.keyframe_points:
            k.interpolation = "LINEAR"
    print("CLIP", name, f"{poses[-1][0] / 30:.3f} s", {k: round(v, 3) for k, v in FAULTS.items() if v > .006})
    return act

def lowest(rig, body, clips, floor=-.03, skip=()):
    """Prints how low each clip gets; complains if the body sinks into the ground."""
    for act in clips:
        low = (9, 0, "")
        rig.animation_data.action = act
        for f in range(int(act.frame_range[1])):
            bpy.context.scene.frame_set(f + 1)
            ev = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
            me = ev.to_mesh()
            co = [0.] * (len(me.vertices) * 3)
            me.vertices.foreach_get("co", co)
            groups = body.data.vertices
            i = min((j for j in range(len(groups)) if body.vertex_groups[groups[j].groups[0].group].name not in skip), key=lambda j: co[3 * j + 2])
            low = min(low, (round(co[3 * i + 2], 3), f, body.vertex_groups[groups[i].groups[0].group].name))
            ev.to_mesh_clear()
        print("LOWEST", act.name, *low)
        assert low[0] > floor, "it sinks into the ground"

def snow_ground(colour="dfe8f4"):
    """The stage's snow, so contact and contrast can be judged."""
    bpy.ops.mesh.primitive_plane_add(size=30)
    m = bpy.data.materials.new("Snow ground")
    m.use_nodes = True
    m.node_tree.nodes.clear()
    paint, end = m.node_tree.nodes.new("ShaderNodeEmission"), m.node_tree.nodes.new("ShaderNodeOutputMaterial")
    paint.inputs[0].default_value = (*lin(colour), 1)
    m.node_tree.links.new(paint.outputs[0], end.inputs[0])
    bpy.context.object.data.materials.append(m)

def reopened(root, name, bones, clips):
    """The exported files open again with everything in them."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(root / f"{name}.fbx"))
    assert set(bones) <= {b.name for o in bpy.data.objects if o.type == "ARMATURE" for b in o.data.bones}
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.render.fps = 30
    bpy.ops.import_scene.fbx(filepath=str(root / f"{name}_Animations.fbx"))
    found = {a.name.split("|")[-1]: round((a.frame_range[1] - a.frame_range[0]) / 30, 3) for a in bpy.data.actions}
    print("REIMPORT", len(found), found)
    assert set(found) == set(clips), found
