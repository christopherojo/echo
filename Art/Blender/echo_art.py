"""
Shared helpers for Echo's Blender art scripts: palette, toon and glow materials, mesh builders, the broken greatsword
and the outlined toon render setup. Imported by build_echo_guard.py.
"""
import math
import random

import bmesh
import bpy
from mathutils import Quaternion, Vector

rng = random.Random(7)

# ---------------------------------------------------------------- palette (sRGB hex)
PALETTE = {
    "skin": "#9a6548",
    "mask": "#eeebe2",
    "void": "#151319",
    "cloak": "#ddd8cc",
    "shirt": "#f1efe9",
    "crest": "#a89260",
    "trousers": "#2d303b",
    "bandage": "#d6cfbd",
    "bandage_dark": "#b7ae99",
    "leather_dark": "#2e2621",
    "scarf": "#a8323a",
    "metal": "#8e96a6",
    "ivory": "#e7e2d6",
    "taint": "#2b2233",
}
ECHO = "#f2c14e"


def lin(hex_color):
    hex_color = hex_color.lstrip("#")
    return tuple((int(hex_color[i:i + 2], 16) / 255.0) ** 2.2 for i in (0, 2, 4)) + (1.0,)


# ---------------------------------------------------------------- materials
_materials = {}
# What each material is, so engines can rebuild it: {name: {"kind", "color", "shade" | "strength", "alpha"}}.
MATERIAL_INFO = {}


def toon(name, shade=False):
    """
    Cel-shaded material: lit colour quantised into two bands, unlit by the world. shade=True multiplies the colour by
    the mesh's "Shade" colour attribute (painted detail such as the seams between bandage turns).
    """
    key = name + ("_shade" if shade else "")
    if key in _materials:
        return _materials[key]
    color = lin(PALETTE[name])
    mat = bpy.data.materials.new(key)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    diffuse = nt.nodes.new("ShaderNodeBsdfDiffuse")
    diffuse.inputs["Color"].default_value = (1, 1, 1, 1)
    to_rgb = nt.nodes.new("ShaderNodeShaderToRGB")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "CONSTANT"
    shadow = tuple(c * 0.42 for c in color[:3]) + (1.0,)
    ramp.color_ramp.elements[0].position = 0.0
    ramp.color_ramp.elements[0].color = shadow
    ramp.color_ramp.elements[1].position = 0.32
    ramp.color_ramp.elements[1].color = color
    emit = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(diffuse.outputs[0], to_rgb.inputs[0])
    nt.links.new(to_rgb.outputs["Color"], ramp.inputs["Fac"])
    if shade:
        attr = nt.nodes.new("ShaderNodeVertexColor")
        attr.layer_name = "Shade"
        mul = nt.nodes.new("ShaderNodeMix")
        mul.data_type = "RGBA"
        mul.blend_type = "MULTIPLY"
        mul.inputs["Factor"].default_value = 1.0
        nt.links.new(ramp.outputs["Color"], mul.inputs[6])
        nt.links.new(attr.outputs["Color"], mul.inputs[7])
        nt.links.new(mul.outputs[2], emit.inputs["Color"])
    else:
        nt.links.new(ramp.outputs["Color"], emit.inputs["Color"])
    nt.links.new(emit.outputs[0], out.inputs["Surface"])
    _materials[key] = mat
    MATERIAL_INFO[key] = {"kind": "toon", "color": PALETTE[name], "shade": shade}
    return mat


def glow(name="echo", strength=2.5, alpha=1.0):
    key = f"{name}_{alpha}"
    if key in _materials:
        return _materials[key]
    mat = bpy.data.materials.new(key)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    emit = nt.nodes.new("ShaderNodeEmission")
    emit.inputs["Color"].default_value = lin(ECHO if name == "echo" else PALETTE[name])
    emit.inputs["Strength"].default_value = strength
    if alpha < 1.0:
        transparent = nt.nodes.new("ShaderNodeBsdfTransparent")
        mix = nt.nodes.new("ShaderNodeMixShader")
        mix.inputs["Fac"].default_value = alpha
        nt.links.new(transparent.outputs[0], mix.inputs[1])
        nt.links.new(emit.outputs[0], mix.inputs[2])
        nt.links.new(mix.outputs[0], out.inputs["Surface"])
        mat.surface_render_method = "BLENDED"
    else:
        nt.links.new(emit.outputs[0], out.inputs["Surface"])
    _materials[key] = mat
    MATERIAL_INFO[key] = {"kind": "glow", "color": ECHO if name == "echo" else PALETTE[name], "strength": strength,
                          "alpha": alpha}
    return mat


# ---------------------------------------------------------------- where new objects go
_target = [None]


def set_target(collection):
    _target[0] = collection


def link(obj):
    for c in obj.users_collection:
        c.objects.unlink(obj)
    (_target[0] or bpy.context.scene.collection).objects.link(obj)
    return obj


def finish(obj, mat, smooth=True, subdiv=0):
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    if smooth:
        for p in obj.data.polygons:
            p.use_smooth = True
    if subdiv:
        m = obj.modifiers.new("Subdivision", "SUBSURF")
        m.levels = subdiv
        m.render_levels = subdiv
    return link(obj)


def prim(kind, name, loc, scale=(1, 1, 1), rot=(0, 0, 0), mat=None, subdiv=0, smooth=True, **kw):
    ops = {
        "sphere": bpy.ops.mesh.primitive_uv_sphere_add,
        "cylinder": bpy.ops.mesh.primitive_cylinder_add,
        "cone": bpy.ops.mesh.primitive_cone_add,
        "cube": bpy.ops.mesh.primitive_cube_add,
        "torus": bpy.ops.mesh.primitive_torus_add,
    }
    if kind == "sphere":
        kw.setdefault("segments", 24)
        kw.setdefault("ring_count", 12)
    ops[kind](location=loc, rotation=[math.radians(a) for a in rot], **kw)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    return finish(obj, mat, smooth, subdiv)


def segment(name, a, b, radius, mat, verts=16, subdiv=0):
    """Cylinder from point a to point b."""
    a, b = Vector(a), Vector(b)
    d = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=d.length, location=(a + b) / 2)
    obj = bpy.context.active_object
    obj.name = name
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    return finish(obj, mat, True, subdiv)


def strip(name, points, widths, thickness, mat, normal=(1, 0, 0), subdiv=1):
    """Ribbon along a polyline (scarf tails, cloth panels). widths taper per point."""
    bm = bmesh.new()
    side = Vector(normal).normalized()
    rows = []
    for p, w in zip(points, widths):
        p = Vector(p)
        rows.append((bm.verts.new(p - side * w / 2), bm.verts.new(p + side * w / 2)))
    for (a0, a1), (b0, b1) in zip(rows, rows[1:]):
        bm.faces.new((a0, a1, b1, b0))
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = thickness
    if subdiv:
        sub = obj.modifiers.new("Subdivision", "SUBSURF")
        sub.levels = subdiv
        sub.render_levels = subdiv
    return finish(obj, mat, True)


def loft(name, rings, mat, segs=36, gap=0.0, folds=0, fold_amp=0.0, ragged=0.0, thickness=0.012, subdiv=1):
    """Cloth shell through horizontal rings (z, rx, ry, cy). gap = degrees left open at the front (-Y)."""
    bm = bmesh.new()
    closed = gap <= 0
    angles = []
    for i in range(segs + (0 if closed else 1)):
        if closed:
            t = 2 * math.pi * i / segs
        else:
            half = math.radians(gap) / 2
            t = half + (2 * math.pi - 2 * half) * i / segs
        angles.append(t)
    grid = []
    for ri, (z, rx, ry, cy) in enumerate(rings):
        depth = ri / max(1, len(rings) - 1)
        row = []
        for t in angles:
            k = 1.0 + fold_amp * depth * math.sin(folds * t)
            zz = z + (rng.uniform(-ragged, ragged * 0.4) if ri == len(rings) - 1 and ragged else 0.0)
            row.append(bm.verts.new((rx * k * math.sin(t), cy - ry * k * math.cos(t), zz)))
        grid.append(row)
    n = len(angles)
    for r in range(len(rings) - 1):
        for c in range(n if closed else n - 1):
            d = (c + 1) % n
            bm.faces.new((grid[r][c], grid[r][d], grid[r + 1][d], grid[r + 1][c]))
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.modifiers.new("Solidify", "SOLIDIFY").thickness = thickness
    if subdiv:
        sub = obj.modifiers.new("Subdivision", "SUBSURF")
        sub.levels = subdiv
        sub.render_levels = subdiv
    return finish(obj, mat)


def slab(name, pts, thickness, mat, bevel=0.006, center=(0, 0, 0), taper=None):
    """
    Piece from an outline in the X/Z plane, extruded along Y. taper(x) scales the thickness per point, so a blade can
    be thick at the spine and thin at the cutting edge.
    """
    bm = bmesh.new()
    cx, cy, cz = center
    front, rear = [], []
    for x, z in pts:
        half = thickness / 2 * (taper(x) if taper else 1.0)
        front.append(bm.verts.new((x - cx, -half, z - cz)))
        rear.append(bm.verts.new((x - cx, half, z - cz)))
    bm.faces.new(front)
    bm.faces.new(list(reversed(rear)))
    n = len(pts)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((front[i], front[j], rear[j], rear[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = center
    obj.modifiers.new("Triangulate", "TRIANGULATE")
    if bevel:
        bev = obj.modifiers.new("Bevel", "BEVEL")
        bev.width = bevel
        bev.segments = 2
        bev.limit_method = "ANGLE"
        bev.harden_normals = True
    finish(obj, mat, smooth=bool(bevel))
    return obj


def chain(name, pts, y, radius, mat):
    out = []
    for a, b in zip(pts, pts[1:]):
        out.append(segment(name, (a[0], y, a[1]), (b[0], y, b[1]), radius, mat, 6))
    return out


def side_between(side, z0, z1, ascending=True):
    pts = [p for p in side if z0 < p[1] < z1]
    return pts if ascending else list(reversed(pts))


def greatsword():
    """
    A royal guard's sword, broken in three and pieced back together.
    Silhouette first: a curved, forward-weighted cutting edge; a spine with a barb by the guard and a crescent notch
    ending in a hooked barb; a clipped tip. Thick at the spine, thin at the edge. Echo-themed: the cracks glow, and the
    chunk torn from the spine near the tip is filled by a translucent echo of the original blade.
    """
    T = 0.05
    taper = lambda x: 0.3 + 0.7 * min(1.0, max(0.0, (0.1 - x) / 0.16))
    edge = [(0.072, 0.03), (0.075, 0.15), (0.08, 0.3), (0.088, 0.45), (0.097, 0.6), (0.105, 0.72), (0.107, 0.8),
            (0.097, 0.87), (0.072, 0.93)]
    tip = (0.015, 0.99)
    spine = [(-0.055, 0.03), (-0.055, 0.115), (-0.11, 0.17), (-0.062, 0.205), (-0.056, 0.3), (-0.056, 0.42),
             (-0.03, 0.455), (-0.012, 0.51), (-0.025, 0.56), (-0.07, 0.585), (-0.12, 0.6), (-0.06, 0.635), (-0.05, 0.75),
             (-0.04, 0.86), (-0.015, 0.94)]
    # Breaks (spine side -> edge side) and the jagged line where the spine chunk was torn away.
    b1 = [(-0.056, 0.33), (-0.03, 0.36), (0.0, 0.325), (0.03, 0.355), (0.06, 0.33), (0.082, 0.345)]
    b2 = [(-0.05, 0.69), (-0.02, 0.66), (0.01, 0.7), (0.045, 0.67), (0.075, 0.695), (0.102, 0.68)]
    torn = [(-0.05, 0.73), (-0.02, 0.76), (-0.032, 0.8), (0.0, 0.84), (-0.012, 0.9), (0.015, 0.99)]
    lift1, lift2 = 0.04, 0.08

    def up(pts, dz):
        return [(x, z + dz) for x, z in pts]

    base = ([spine[0], edge[0]] + side_between(edge, 0.03, b1[-1][1]) + list(reversed(b1))
            + side_between(spine, 0.03, b1[0][1], ascending=False))
    mid = (up(b1, lift1) + up(side_between(edge, b1[-1][1], b2[-1][1]), lift1) + up(list(reversed(b2)), lift1)
           + up(side_between(spine, b1[0][1], b2[0][1], ascending=False), lift1))
    top = (up(b2, lift2) + up(side_between(edge, b2[-1][1], 1.0), lift2) + up([tip], lift2)
           + up(list(reversed(torn[:-1])), lift2))
    lost = up([torn[0]] + side_between(spine, torn[0][1], 1.0) + [tip] + list(reversed(torn[1:-1])), lift2)

    parts = [slab("BladeBase", base, T, toon("ivory"), taper=taper)]
    mid_obj = slab("BladeMid", mid, T, toon("ivory"), center=(0.01, 0, 0.53), taper=taper)
    mid_obj.rotation_euler = (0, math.radians(1.2), 0)
    top_obj = slab("BladeTip", top, T, toon("ivory"), center=(0.04, 0, 0.86), taper=taper)
    top_obj.rotation_euler = (0, math.radians(-1.5), 0)
    ghost = slab("EchoFill", lost, T * 0.55, glow("echo", 1.4, 0.35), bevel=0.0)
    gap1 = slab("EchoGap1", b1 + list(reversed(up(b1, lift1))), T * 1.1, glow("echo", 2.4, 0.85), bevel=0.0)
    gap2 = slab("EchoGap2", up(b2, lift1) + list(reversed(up(b2, lift2))), T * 1.1, glow("echo", 2.4, 0.85), bevel=0.0)
    parts += [mid_obj, top_obj, ghost, gap1, gap2]
    for side in (-1, 1):
        parts += chain("GhostEdge", lost + [lost[0]], side * T * 0.3, 0.0035, glow("echo", 3.0))

    # Fuller: a recessed crystal channel down the spine half of the base and middle pieces, with circuit lines.
    parts.append(prim("cube", "Core", (-0.01, 0, 0.3), (0.016, T * 0.52, 0.22), mat=glow("echo", 1.2, 0.55)))
    for side in (-1, 1):
        y = (T * 0.52 + 0.003) * side
        parts += chain("Circuit", [(-0.01, 0.1), (-0.01, 0.32), (0.005, 0.39), (0.005, 0.52)], y, 0.0035,
                       glow("echo", 3.5))
        for z, dx in ((0.16, 0.04), (0.25, 0.045), (0.45, 0.05)):
            parts += chain("CircuitBranch", [(-0.01 if z < 0.35 else 0.005, z), (dx * 0.6, z + 0.02), (dx, z + 0.02)],
                           y * 0.92, 0.0025, glow("echo", 3.0))
            parts.append(prim("sphere", "CircuitNode", (dx, y * 0.92, z + 0.02), (0.006, 0.004, 0.006),
                              mat=glow("echo", 3.5)))
    # Taint creeping from the crescent notch.
    for side in (-1, 1):
        y = T * 0.5 * side
        px, pz = -0.012, 0.51 + lift1
        for k in range(6):
            nx, nz = px + rng.uniform(0.01, 0.03), pz + rng.uniform(-0.045, 0.045)
            parts.append(segment("Taint", (px, y, pz), (nx, y, nz), 0.0045 - k * 0.0006, toon("taint"), 6))
            px, pz = nx, nz
    # Repairs on the front face only: riveted brackets over both breaks, a binding round the upper break.
    for z, ang in ((0.345 + lift1 * 0.5, 8), (0.68 + lift1 + (lift2 - lift1) * 0.5, -6)):
        parts.append(prim("cube", "Bracket", (-0.032, -T / 2 - 0.006, z), (0.026, 0.006, 0.05), rot=(0, ang, 0),
                          mat=toon("metal")))
        for dz in (-0.03, 0.03):
            parts.append(prim("sphere", "Bolt", (-0.032, -T / 2 - 0.013, z + dz), (0.008, 0.005, 0.008),
                              mat=toon("leather_dark")))
    for k in range(3):
        parts.append(prim("cube", "Binding", (0.05, 0, 0.685 + lift2 + k * 0.022), (0.06, T * 0.4, 0.008),
                          rot=(0, 8 - k * 6, 0), mat=toon("bandage")))
    # Gem set in the base.
    parts.append(prim("cylinder", "Gem", (-0.005, 0, 0.1), (0.022, 0.022, T * 0.72), rot=(90, 0, 0),
                      mat=glow("echo", 2.2), vertices=16))
    parts.append(prim("cylinder", "Bezel", (-0.005, 0, 0.1), (0.03, 0.03, T * 0.62), rot=(90, 0, 0), mat=toon("metal"),
                      vertices=16))
    # One-winged guard: a long swept wing on the edge side, a broken stub on the spine side.
    parts.append(slab("Guard", [(-0.075, -0.03), (0.085, -0.03), (0.09, 0.03), (-0.075, 0.03)], 0.06, toon("ivory"),
                      bevel=0.01))
    parts.append(slab("GuardWing", [(0.07, -0.025), (0.19, -0.005), (0.25, 0.08), (0.2, 0.065), (0.16, 0.03),
                                    (0.07, 0.028)], 0.05, toon("ivory"), bevel=0.008))
    parts.append(slab("GuardStub", [(-0.07, -0.025), (-0.11, -0.02), (-0.125, 0.012), (-0.1, 0.0), (-0.092, 0.024),
                                    (-0.07, 0.028)], 0.05, toon("metal"), bevel=0.006))
    parts.append(prim("cylinder", "GuardGem", (0.0, 0, 0.0), (0.027, 0.027, 0.066), rot=(90, 0, 0),
                      mat=glow("echo", 2.5), vertices=16))
    # Grip and pommel.
    parts.append(segment("Grip", (0, 0, -0.03), (0, 0, -0.23), 0.021, toon("leather_dark"), 12))
    for k in range(5):
        z = -0.045 - k * 0.038
        parts.append(segment("GripWrap", (0, 0, z), (0, 0, z - 0.016), 0.024, toon("bandage"), 12))
    parts.append(prim("cylinder", "Pommel", (0, 0, -0.25), (0.033, 0.033, 0.024), mat=toon("ivory"), vertices=8))
    parts.append(prim("sphere", "PommelGem", (0, 0, -0.278), (0.018, 0.018, 0.018), mat=glow("echo", 2.5)))
    for i in range(4):
        parts.append(prim("cube", "Shard", (-0.08 - 0.028 * i, rng.uniform(-0.03, 0.03), 0.86 + 0.04 * i),
                          (0.008, 0.003, 0.012), rot=(0, rng.uniform(0, 90), 0), mat=glow("echo", 2.0, 0.45)))
    return parts

BLADE_LEN = 1.0


def setup_render(width, height):
    """EEVEE with transparent film and ink outlines (Freestyle)."""
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.film_transparent = True
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.use_freestyle = True
    scene.render.line_thickness_mode = "ABSOLUTE"
    scene.render.line_thickness = 1.5
    freestyle = bpy.context.view_layer.freestyle_settings
    lineset = freestyle.linesets.new("Outline")
    lineset.select_by_visibility = True
    lineset.select_silhouette = True
    lineset.select_border = True
    lineset.select_crease = True
    lineset.linestyle = bpy.data.linestyles.new("Ink")
    lineset.linestyle.color = (0.06, 0.05, 0.07)
    freestyle.crease_angle = math.radians(120)
    for other in freestyle.linesets:
        if other.linestyle is None:
            other.linestyle = lineset.linestyle
    scene.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("World")
    world.color = (0.05, 0.05, 0.05)
    scene.world = world
