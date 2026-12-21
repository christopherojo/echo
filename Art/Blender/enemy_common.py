"""
Shared steps for Echo's enemy builds (build_hollow_echoes.py, build_spitter.py): palette entries, binding pieces to a
rig, contact-sheet previews and the export Unity's EnemyCharacterBuilder reads.

Every enemy exports to Assets/Echo/Art/Characters/Enemies/<Name>/:
    <Name>.fbx              the skinned model (one body mesh, a weapon as a child of its hand bone), no animation
    <Name>_Animations.fbx   every clip, armature only, imported as a Generic rig
    <Name>.materials.json   what each material slot is, so Unity can rebuild it as a toon or glow material
"""
import json
import math
import os

import bpy
import numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree

import echo_art as art
from reshape_base_body import ROOT

FPS = 30
EXPORT_ROOT = os.path.join(ROOT, "Assets/Echo/Art/Characters/Enemies")

# Provisional colours: hollow-echo greys, the network glow and the danger accent from docs/design/ART_BIBLE.md. They
# change with the tangled zone palette the user picks.
art.PALETTE.update({
    "husk": "#4f4a56",
    "husk_cloth": "#77707a",
    "husk_dark": "#2b2730",
    "husk_mask": "#cfc8bd",
    "husk_metal": "#8d8a94",
    "danger": "#e8483a",
    "network": "#d9c8ff",
    "plate": "#5f5c66",
    "brass": "#8a7d62",
    "captain_cloth": "#463c48",
    "root": "#3a2e2a",
    "root_dark": "#241c1a",
    "ceramic": "#d8d2c4",
    "wire": "#6d6a70",
})


def smoothstep(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


# ---------------------------------------------------------------- binding pieces to the armature
class Binder:
    """Binds meshes to an armature: rigid to one bone, or weighted like the nearest body vertices."""

    def __init__(self, armature, body=None):
        self.armature = armature
        self.body = body
        if body is not None:
            self.groups = {g.index: g.name for g in body.vertex_groups}
            self.tree = KDTree(len(body.data.vertices))
            for v in body.data.vertices:
                self.tree.insert(v.co, v.index)
            self.tree.balance()

    def nearest(self, co, allowed):
        total = {}
        for _, index, dist in self.tree.find_n(co, 6):
            for g in self.body.data.vertices[index].groups:
                name = self.groups.get(g.group)
                if name and name.startswith(allowed):
                    total[name] = total.get(name, 0.0) + g.weight / (dist + 0.01)
        s = sum(total.values())
        return {k: v / s for k, v in total.items()} if s else {allowed[0]: 1.0}

    def bind(self, obj, weights):
        """weights: a bone name (rigid), a {bone: weight} dict, a tuple of allowed bone prefixes (nearest body
        weights) or a function of the world position returning {bone: weight}."""
        bpy.context.view_layer.update()
        mw = obj.matrix_world.copy()
        for v in obj.data.vertices:
            co = mw @ v.co
            if isinstance(weights, str):
                ws = {weights: 1.0}
            elif isinstance(weights, dict):
                ws = weights
            elif isinstance(weights, tuple):
                ws = self.nearest(co, weights)
            else:
                ws = weights(co)
            for bone, wt in ws.items():
                group = obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
                group.add([v.index], wt, "REPLACE")
        obj.parent = self.armature
        obj.matrix_world = mw
        mod = obj.modifiers.new("Armature", "ARMATURE")
        mod.object = self.armature
        with bpy.context.temp_override(object=obj):
            bpy.ops.object.modifier_move_to_index(modifier=mod.name, index=0)
        return obj


def facing_front(obj):
    """echo_art.loft builds facing -Y; turn it to face +Y like the bodies."""
    from mathutils import Matrix
    obj.data.transform(Matrix.Rotation(math.pi, 4, "Z"))
    return obj


# ---------------------------------------------------------------- previews
class Previewer:
    """Orthographic toon renders: contact sheets of clip frames from the front and from the game camera."""

    def __init__(self, focus, scale, size=(300, 400)):
        art.setup_render(*size)
        self.scene = bpy.context.scene
        self.size = size
        self.focus = Vector(focus)
        self.scale = scale
        self.sun = bpy.data.objects.new("Key", bpy.data.lights.new("Key", "SUN"))
        self.sun.data.energy = 3.0
        self.scene.collection.objects.link(self.sun)
        self.target = bpy.data.objects.new("CameraTarget", None)
        self.scene.collection.objects.link(self.target)
        self.cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
        self.cam.data.type = "ORTHO"
        self.scene.collection.objects.link(self.cam)
        self.cam.constraints.new("TRACK_TO").target = self.target
        self.scene.camera = self.cam

    def _render(self, path, yaw, pitch):
        a, e = math.radians(yaw), math.radians(pitch)
        self.target.location = self.focus
        self.cam.data.ortho_scale = self.scale
        self.cam.location = self.focus + 8 * Vector((math.cos(e) * math.sin(a), math.cos(e) * math.cos(a), math.sin(e)))
        self.sun.rotation_euler = (math.radians(50), 0, math.radians(-35) - a - math.pi)
        self.scene.render.resolution_x, self.scene.render.resolution_y = self.size
        self.scene.render.filepath = path
        bpy.ops.render.render(write_still=True)

    def turnaround(self, armature, action, frame, path, views):
        """One pose from several (yaw, pitch) views, left to right."""
        return self.sheet(armature, [(action, [frame] * len(views))], path, views=None, per_frame_views=views)

    def sheet(self, armature, rows, path, views=((30, 8), (200, 50)), per_frame_views=None):
        """rows: [(action, [frames])]; one strip per action and view, stacked, frames left to right."""
        w, h = self.size
        cols = max(len(frames) for _, frames in rows)
        strips = [(action, frames, view) for action, frames in rows for view in (views or [None])]
        sheet = np.ones((h * len(strips), w * cols, 4), dtype=np.float32)
        tmp = os.path.join(os.path.dirname(path), "_frame.png")
        for r, (action, frames, view) in enumerate(strips):
            armature.animation_data.action = action
            y0 = (len(strips) - 1 - r) * h
            sheet[y0:y0 + h, :, :3] = 0.86
            for c, f in enumerate(frames):
                yaw, pitch = view if view else per_frame_views[c]
                bg = np.array([0.86, 0.86, 0.84] if pitch < 20 else [0.78, 0.8, 0.84], dtype=np.float32)
                self.scene.frame_set(int(f))
                self._render(tmp, yaw, pitch)
                img = bpy.data.images.load(tmp)
                px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
                alpha = px[..., 3:4]
                sheet[y0:y0 + h, c * w:(c + 1) * w, :3] = px[..., :3] * alpha + bg * (1 - alpha)
                bpy.data.images.remove(img)
        image = bpy.data.images.new("sheet", w * cols, h * len(strips), alpha=False)
        image.pixels = sheet.ravel()
        image.filepath_raw = path
        image.file_format = "PNG"
        image.save()
        bpy.data.images.remove(image)
        if os.path.exists(tmp):
            os.remove(tmp)
        armature.animation_data.action = None
        return path


# ---------------------------------------------------------------- export
def _apply_modifiers(obj, keep=("ARMATURE",)):
    for mod in list(obj.modifiers):
        if mod.type in keep:
            continue
        with bpy.context.temp_override(object=obj, active_object=obj, selected_objects=[obj]):
            bpy.ops.object.modifier_apply(modifier=mod.name)


def _ensure_shade(obj):
    if "Shade" not in obj.data.color_attributes:
        attr = obj.data.color_attributes.new("Shade", "FLOAT_COLOR", "CORNER")
        for item in attr.data:
            item.color = (1.0, 1.0, 1.0, 1.0)


def _join(objects, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    joined = bpy.context.view_layer.objects.active
    joined.name = name
    joined.data.name = name
    return joined


def export(name, armature, skinned, weapon_parts=(), weapon_bone=None, weapon_name="Weapon", actions=()):
    """Joins and exports the model, its materials and its clips (see the module docstring)."""
    folder = os.path.join(EXPORT_ROOT, name)
    os.makedirs(folder, exist_ok=True)

    armature.animation_data_create()
    armature.animation_data.action = None
    for bone in armature.pose.bones:
        bone.location = (0, 0, 0)
        bone.rotation_quaternion = (1, 0, 0, 0)
        bone.rotation_euler = (0, 0, 0)
        bone.scale = (1, 1, 1)
    bpy.context.view_layer.update()

    for o in skinned:
        _ensure_shade(o)
        _apply_modifiers(o)
    # Bake each piece's own rotation and scale into its mesh, so the joined body has a plain transform.
    bpy.ops.object.select_all(action="DESELECT")
    for o in skinned:
        o.select_set(True)
    bpy.context.view_layer.objects.active = skinned[0]
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    body = _join(list(skinned), f"{name}Body")
    meshes = [body]

    if weapon_parts:
        for o in weapon_parts:
            _ensure_shade(o)
            _apply_modifiers(o, keep=())
        world = {o: o.matrix_world.copy() for o in weapon_parts}
        for o in weapon_parts:
            o.parent = None
            o.matrix_world = world[o]
        weapon = _join(list(weapon_parts), weapon_name)
        mw = weapon.matrix_world.copy()
        weapon.parent = armature
        weapon.parent_type = "BONE"
        weapon.parent_bone = weapon_bone
        bpy.context.view_layer.update()
        weapon.matrix_world = mw
        meshes.append(weapon)

    bpy.ops.object.select_all(action="DESELECT")
    for o in [armature] + meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.export_scene.fbx(filepath=os.path.join(folder, f"{name}.fbx"), use_selection=True,
                             object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_ALL",
                             add_leaf_bones=False, bake_anim=False, mesh_smooth_type="FACE", colors_type="LINEAR",
                             use_armature_deform_only=False, primary_bone_axis="Y", secondary_bone_axis="X")
    used = {slot.material.name for o in meshes for slot in o.material_slots if slot.material}
    with open(os.path.join(folder, f"{name}.materials.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump({k: v for k, v in sorted(art.MATERIAL_INFO.items()) if k in used}, f, indent=2)
        f.write("\n")

    keep = {a.name for a in actions}
    for act in list(bpy.data.actions):
        if act.name not in keep:
            bpy.data.actions.remove(act)
    bpy.ops.object.select_all(action="DESELECT")
    armature.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.export_scene.fbx(filepath=os.path.join(folder, f"{name}_Animations.fbx"), use_selection=True,
                             object_types={"ARMATURE"}, apply_scale_options="FBX_SCALE_ALL", add_leaf_bones=False,
                             bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                             bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
                             use_armature_deform_only=False, primary_bone_axis="Y", secondary_bone_axis="X")
    print(f"[Echo] Exported {name}: {len(body.data.polygons)} faces, clips:", ", ".join(sorted(keep)))
