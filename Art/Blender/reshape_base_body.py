"""
Reshapes the Quaternius superhero base body (D28) into the player's lean teen build (D27) while keeping its rig:
slims limbs and torso toward their bones, narrows the shoulders, enlarges the head a little and scales the whole
character down. Saves a .blend and renders front and side previews.

Run headless from the repo root:
    blender -b --factory-startup -P Art/Blender/reshape_base_body.py -- Art/Blender/out
"""
import math
import os
import sys

import bpy
from mathutils import Vector
from mathutils.geometry import intersect_point_line

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SOURCE = os.path.join(ROOT, "Art/ThirdParty/Quaternius/Superhero_Male_FullBody.fbx")

TARGET_HEIGHT = 1.66      # body only; the hood adds a few centimetres
HEAD_SCALE = 1.16         # a larger head reads younger and more stylized
SHOULDER_IN = 0.035       # metres each shoulder moves toward the spine
SHOULDER_DOWN = 0.015

# How much of each bone's flesh to keep, measured from the bone (1 = unchanged). Prefix match.
SLIM = [
    ("upperarm", 0.7), ("lowerarm", 0.78), ("hand", 0.92), ("clavicle", 0.74),
    ("spine_03", 0.78), ("spine_02", 0.8), ("spine_01", 0.86), ("pelvis", 0.9),
    ("neck", 0.8), ("thigh", 0.8), ("calf", 0.8), ("foot", 0.95), ("ball", 0.95),
]
ARM_CHAIN = ("upperarm", "lowerarm", "hand", "index", "middle", "ring", "pinky", "thumb")


def keep_for(bone_name):
    for prefix, keep in SLIM:
        if bone_name.startswith(prefix):
            return keep
    return 1.0


def build_body():
    """Imports the base body, reshapes it and returns (armature, body) with transforms applied."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SOURCE)
    armature = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    body = next(o for o in bpy.data.objects if o.type == "MESH" and o.name.startswith("SuperHero"))
    # Eyes and eyebrows are hidden behind the mask; keep only the eye centres, to place the mask's eye holes.
    eye_points = []
    for o in [o for o in bpy.data.objects if o.type == "MESH" and o is not body]:
        if o.name.startswith("Eyes"):
            eye_points += [o.matrix_world @ v.co for v in o.data.vertices]
        bpy.data.objects.remove(o)
    eyes = []
    for side in (1, -1):
        pts = [p for p in eye_points if p.x * side > 0]
        eyes.append(sum(pts, Vector()) / len(pts))
    body.name = "EchoBody"

    # Bake object transforms so mesh, armature and bones share one world space.
    for o in (armature, body):
        o.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    bones = {b.name: (armature.matrix_world @ b.head_local, armature.matrix_world @ b.tail_local) for b in armature.data.bones}
    group_names = {g.index: g.name for g in body.vertex_groups}
    mw, mwi = body.matrix_world, body.matrix_world.inverted()
    heights = [(mw @ v.co).z for v in body.data.vertices]
    floor, top = min(heights), max(heights)
    head_pivot = bones["Head"][0]

    def side_shift(name):
        if not (name.startswith(ARM_CHAIN) or name.startswith("clavicle")):
            return Vector()
        k = 1.0 if name.startswith(ARM_CHAIN) else 0.5
        head = bones[name][0]
        inward = -1.0 if head.x > 0 else 1.0
        return Vector((inward * SHOULDER_IN, 0, -SHOULDER_DOWN)) * k


    for v in body.data.vertices:
        p = mw @ v.co
        total = 0.0
        target = Vector()
        keep = 0.0
        shift = Vector()
        head_w = 0.0
        for g in v.groups:
            name = group_names.get(g.group)
            if name not in bones or g.weight <= 0.0:
                continue
            h, t = bones[name]
            closest, f = intersect_point_line(p, h, t)
            if f < 0.0:
                closest = h
            elif f > 1.0:
                closest = t
            target += closest * g.weight
            keep += keep_for(name) * g.weight
            shift += side_shift(name) * g.weight
            if name == "Head":
                head_w += g.weight
            total += g.weight
        if total <= 0.0:
            continue
        target /= total
        keep /= total
        shift /= total
        head_w /= total
        p = target + (p - target) * keep
        p = p.lerp(head_pivot + (p - head_pivot) * HEAD_SCALE, head_w)
        v.co = mwi @ (p + shift)

    # Move the bones to match.
    bpy.context.view_layer.objects.active = armature
    armature.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    eb = armature.data.edit_bones
    for b in eb:
        s = side_shift(b.name)
        b.head += s
        b.tail += s
    head_bone = eb["Head"]
    head_bone.tail = head_bone.head + (head_bone.tail - head_bone.head) * HEAD_SCALE
    bpy.ops.object.mode_set(mode="OBJECT")

    # Scale the whole character down to the target height, feet on the floor.
    heights = [(body.matrix_world @ v.co).z for v in body.data.vertices]
    floor, top = min(heights), max(heights)
    factor = TARGET_HEIGHT / (top - floor)
    armature.scale = (factor, factor, factor)
    armature.location.z -= floor * factor
    bpy.ops.object.select_all(action="DESELECT")
    armature.select_set(True)
    body.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    print(f"[Echo] height {TARGET_HEIGHT} m (scale {factor:.3f})")
    for key, eye in zip(("eye_r", "eye_l"), eyes):
        eye = (head_pivot + (eye - head_pivot) * HEAD_SCALE) * factor
        eye.z -= floor * factor
        body[key] = tuple(eye)
    return armature, body


if __name__ == "__main__":
    OUT = os.path.abspath(sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.path.join(ROOT, "Art/Blender/out"))
    os.makedirs(OUT, exist_ok=True)
    armature, body = build_body()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "echo_body.blend"))

    # ---------------------------------------------------------------- previews (cel-shaded, outlined)
    scene = bpy.context.scene
    mat = bpy.data.materials.new("Skin")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    diffuse = nt.nodes.new("ShaderNodeBsdfDiffuse")
    to_rgb = nt.nodes.new("ShaderNodeShaderToRGB")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    ramp.color_ramp.elements[0].color = (0.13, 0.065, 0.04, 1)
    ramp.color_ramp.elements[1].position = 0.32
    ramp.color_ramp.elements[1].color = (0.32, 0.15, 0.09, 1)
    emit = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(diffuse.outputs[0], to_rgb.inputs[0])
    nt.links.new(to_rgb.outputs[0], ramp.inputs[0])
    nt.links.new(ramp.outputs[0], emit.inputs[0])
    nt.links.new(emit.outputs[0], out.inputs[0])
    body.data.materials.clear()
    body.data.materials.append(mat)

    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.film_transparent = True
    scene.render.resolution_x, scene.render.resolution_y = 500, 760
    scene.render.use_freestyle = True
    scene.render.line_thickness_mode = "ABSOLUTE"
    scene.render.line_thickness = 1.4
    fs = bpy.context.view_layer.freestyle_settings
    style = bpy.data.linestyles.new("Ink")
    style.color = (0.06, 0.05, 0.07)
    for ls in fs.linesets:
        ls.linestyle = style
    if not fs.linesets:
        fs.linesets.new("Outline").linestyle = style
    scene.view_settings.view_transform = "Standard"
    scene.world = bpy.data.worlds.new("W")
    scene.world.color = (0.05, 0.05, 0.05)
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy = 3
    scene.collection.objects.link(sun)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 2.0
    scene.collection.objects.link(cam)
    scene.camera = cam
    # The base faces +Y; view it from the front.
    for name, yaw in (("front", 180), ("side", 90)):
        a = math.radians(yaw)
        cam.location = (-5 * math.sin(a), -5 * math.cos(a), 0.9)
        cam.rotation_euler = (math.radians(90), 0, -a)
        sun.rotation_euler = (math.radians(50), 0, math.radians(-35) - a)
        scene.render.filepath = os.path.join(OUT, f"body_{name}.png")
        bpy.ops.render.render(write_still=True)
    print("[Echo] Rendered body previews")
