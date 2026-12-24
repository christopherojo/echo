"""
Generates 6 bespoke miniature connecting-road dioramas (1920x1080 painted PNG + matching full-width road.json)
matching Echo's beloved Mill->WarFront road.png miniature storybook aesthetic:
  1. SaltPans    (WarFront -> SaltPans)
  2. Highmarch   (SaltPans -> Highmarch)
  3. BuriedPass  (Highmarch -> BuriedPass)
  4. Ashforge    (BuriedPass -> Ashforge)
  5. Fenlight    (Ashforge -> Fenlight)
  6. Greenwood   (Fenlight -> Greenwood)

Each diorama frames a sweeping miniature road from the previous stage's exit landmark on the left (x ~ 0.12)
across a clear sunlit/misty middle path to the next stage's entrance landmark on the right (x ~ 0.88), with
a calm pastel misty horizon across the upper frame (framing StageSummaryPanel) and clean lower corners.
"""
import json
import math
import random
import sys
from math import cos, pi, radians, sin
from pathlib import Path

import bmesh
import bpy
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Euler, Matrix, Vector as V

REPO_ROOT = Path(__file__).resolve().parents[4]
TRAVEL_OUT = REPO_ROOT / "Art" / "Blender" / "Claude" / "TravelCard"

EXTRA_ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DRAFT = "draft" in EXTRA_ARGS
ONLY = [a for a in EXTRA_ARGS if a != "draft"]


# ---------------------------------------------------------------------------
# Color & Noise Helpers
# ---------------------------------------------------------------------------

def hex_lin(hex_str):
    s = hex_str.lstrip("#")
    vals = [int(s[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in vals)


def lerp_col(a, b, t):
    t = max(0.0, min(1.0, t))
    return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t)


def jitter_col(c, rng, amt=0.04):
    d = rng.uniform(-amt, amt)
    return (max(0.0, min(1.0, c[0] + d)), max(0.0, min(1.0, c[1] + d * 0.9)), max(0.0, min(1.0, c[2] + d * 0.8)))


def smoothstep(edge0, edge1, x):
    if edge1 == edge0:
        return 0.0
    t = max(0.0, min(1.0, (x - edge0) / (edge1 - edge0)))
    return t * t * (3.0 - 2.0 * t)


def fbm2(x, y, seed=0):
    v = 0.0
    amp = 0.5
    freq = 1.0
    for i in range(4):
        sx = x * freq + seed * 17.3 + i * 5.7
        sy = y * freq - seed * 11.1 + i * 9.2
        v += amp * (sin(sx) * cos(sy) + sin(sx * 0.63 + sy * 1.17) * 0.5) * 0.66
        freq *= 2.07
        amp *= 0.48
    return v


# ---------------------------------------------------------------------------
# Scene, Lighting & Material Setup
# ---------------------------------------------------------------------------

def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0.0
    scene.render.resolution_x, scene.render.resolution_y = (960, 540) if DRAFT else (1920, 1080)
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGB"
    return scene


def make_vcol_material(name, emission=0.0, roughness=0.92):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    attr = nt.nodes.new("ShaderNodeVertexColor")
    attr.layer_name = "Shade"
    end = nt.nodes.new("ShaderNodeOutputMaterial")
    if emission > 0.0:
        emit = nt.nodes.new("ShaderNodeEmission")
        emit.inputs["Strength"].default_value = emission
        nt.links.new(attr.outputs[0], emit.inputs["Color"])
        nt.links.new(emit.outputs[0], end.inputs[0])
    else:
        bsdf = nt.nodes.new("ShaderNodeBsdfDiffuse")
        bsdf.inputs["Roughness"].default_value = roughness
        nt.links.new(attr.outputs[0], bsdf.inputs[0])
        nt.links.new(bsdf.outputs[0], end.inputs[0])
    return mat


def make_solid_material(name, hex_color, emission=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    col = (*hex_lin(hex_color), 1.0)
    end = nt.nodes.new("ShaderNodeOutputMaterial")
    if emission > 0.0:
        emit = nt.nodes.new("ShaderNodeEmission")
        emit.inputs["Color"].default_value = col
        emit.inputs["Strength"].default_value = emission
        nt.links.new(emit.outputs[0], end.inputs[0])
    else:
        bsdf = nt.nodes.new("ShaderNodeBsdfDiffuse")
        bsdf.inputs["Color"].default_value = col
        bsdf.inputs["Roughness"].default_value = 0.85
        nt.links.new(bsdf.outputs[0], end.inputs[0])
    return mat


def add_point_light(scene, loc, energy, color, radius=1.2):
    light_data = bpy.data.lights.new("WarmLight", "POINT")
    light_data.energy = energy
    light_data.color = color
    light_data.shadow_soft_size = radius
    obj = bpy.data.objects.new("WarmLight", light_data)
    obj.location = V(loc)
    scene.collection.objects.link(obj)
    return obj


# ---------------------------------------------------------------------------
# Single-Batch Painted BMesh Utility
# ---------------------------------------------------------------------------

class PaintedBatch:
    def __init__(self, name, emission=0.0):
        self.name = name
        self.emission = emission
        self.bm = bmesh.new()
        self.layer = self.bm.loops.layers.color.new("Shade")

    def _paint_faces(self, faces, col):
        rgba = (col[0], col[1], col[2], 1.0)
        for f in faces:
            for loop in f.loops:
                loop[self.layer] = rgba

    def box(self, center, size, col, rot=(0.0, 0.0, 0.0)):
        mat = Matrix.Translation(V(center)) @ Euler(rot, "XYZ").to_matrix().to_4x4() @ Matrix.Diagonal((size[0], size[1], size[2], 1.0))
        res = bmesh.ops.create_cube(self.bm, size=1.0, matrix=mat)
        verts = set(res["verts"])
        faces = [f for f in self.bm.faces if all(v in verts for v in f.verts)]
        self._paint_faces(faces, col)

    def cyl(self, center, r_bot, r_top, height, col, segs=8, rot=(0.0, 0.0, 0.0)):
        mat = Matrix.Translation(V(center)) @ Euler(rot, "XYZ").to_matrix().to_4x4()
        res = bmesh.ops.create_cone(
            self.bm, cap_ends=True, cap_tris=False, segments=segs,
            radius1=r_bot, radius2=r_top, depth=height, matrix=mat
        )
        verts = set(res["verts"])
        faces = [f for f in self.bm.faces if all(v in verts for v in f.verts)]
        self._paint_faces(faces, col)

    def ico(self, center, scale, col, subdiv=1, rot=(0.0, 0.0, 0.0)):
        if isinstance(scale, (int, float)):
            scale = (scale, scale, scale)
        mat = Matrix.Translation(V(center)) @ Euler(rot, "XYZ").to_matrix().to_4x4() @ Matrix.Diagonal((scale[0], scale[1], scale[2], 1.0))
        res = bmesh.ops.create_icosphere(self.bm, subdivisions=subdiv, radius=1.0, matrix=mat)
        verts = set(res["verts"])
        faces = [f for f in self.bm.faces if all(v in verts for v in f.verts)]
        self._paint_faces(faces, col)

    def finalize(self, scene, smooth=False):
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        if smooth:
            mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))
        obj = bpy.data.objects.new(self.name, mesh)
        scene.collection.objects.link(obj)
        obj.data.materials.append(make_vcol_material(f"{self.name}_Mat", emission=self.emission))
        return obj


# ---------------------------------------------------------------------------
# Reusable Architectural, Horizon & Nature Props
# ---------------------------------------------------------------------------

def add_stone_arch(batch, center, yaw, span, height, thickness, stone_a, stone_b, rng):
    cx, cy, cz = center
    rot = Matrix.Rotation(yaw, 3, "Z")

    def place(lx, ly, lz, sx, sy, sz, pitch=0.0, col=None):
        p = V((cx, cy, cz)) + rot @ V((lx, ly, lz))
        batch.box(p, (sx, sy, sz), col or jitter_col(lerp_col(stone_a, stone_b, rng.random()), rng, 0.035), rot=(0.0, pitch, yaw))

    half = span * 0.5
    pillar_h = height * 0.56
    for side in (-1, 1):
        for i in range(4):
            z = (i + 0.5) * (pillar_h / 4.0)
            place(side * half + rng.uniform(-0.06, 0.06), rng.uniform(-0.05, 0.05), z, thickness * 1.12, thickness * 1.22, pillar_h / 4.0 * 0.96)
        place(side * half, 0.0, pillar_h + 0.14, thickness * 1.32, thickness * 1.38, 0.28)

    n_blocks = 9
    for i in range(n_blocks):
        ang = pi * (i + 0.5) / n_blocks
        lx = -cos(ang) * half
        lz = pillar_h + sin(ang) * (height - pillar_h)
        place(lx, rng.uniform(-0.04, 0.04), lz, thickness * 0.90, thickness * 1.12, span * 0.24, pitch=ang - pi * 0.5)


def add_stone_wall(batch, p0, p1, z_fn, height, thickness, stone_a, stone_b, rng, broken_end=False):
    v0, v1 = V((p0[0], p0[1], 0.0)), V((p1[0], p1[1], 0.0))
    d = v1 - v0
    length = d.length
    if length < 0.2:
        return
    yaw = math.atan2(d.y, d.x)
    segs = max(2, int(length / 1.15))
    for i in range(segs):
        t = (i + 0.5) / segs
        x = p0[0] + (p1[0] - p0[0]) * t
        y = p0[1] + (p1[1] - p0[1]) * t
        z = z_fn(x, y)
        h = height * (0.42 + 0.58 * (1.0 - t * 0.65)) if broken_end else height * rng.uniform(0.86, 1.10)
        c = jitter_col(lerp_col(stone_a, stone_b, rng.random()), rng, 0.035)
        batch.box((x, y, z + h * 0.42), (length / segs * 0.94, thickness, h), c, rot=(0.0, rng.uniform(-0.04, 0.04), yaw))


def add_banner(batch, base, height, pole_col, cloth_col, yaw=0.0, trim_col=None):
    bx, by, bz = base
    batch.cyl((bx, by, bz + height * 0.5), 0.08, 0.05, height, pole_col, segs=6)
    batch.ico((bx, by, bz + height + 0.08), 0.12, trim_col or cloth_col, subdiv=1)
    dx, dy = cos(yaw), sin(yaw)
    batch.box((bx + dx * 0.46, by + dy * 0.46, bz + height * 0.88), (0.96, 0.08, 0.08), pole_col, rot=(0.0, 0.0, yaw))
    batch.box((bx + dx * 0.50, by + dy * 0.50, bz + height * 0.57), (0.82, 0.08, height * 0.56), cloth_col, rot=(0.06, 0.0, yaw))
    if trim_col:
        batch.box((bx + dx * 0.50, by + dy * 0.50, bz + height * 0.31), (0.84, 0.10, 0.16), trim_col, rot=(0.06, 0.0, yaw))


def add_blossom_tree(batch, base, scale, trunk_col, petal_a, petal_b, rng):
    bx, by, bz = base
    lean_x, lean_y = rng.uniform(-0.20, 0.20), rng.uniform(-0.15, 0.15)
    h = 2.35 * scale
    batch.cyl((bx, by, bz + h * 0.45), 0.25 * scale, 0.13 * scale, h, trunk_col, segs=7, rot=(lean_y, lean_x, 0.0))
    top = (bx + lean_x * h * 0.52, by - lean_y * h * 0.52, bz + h * 0.90)
    for ox, oy, oz, rad in [(0.0, 0.0, 0.32, 1.08), (0.72, 0.30, 0.08, 0.88), (-0.68, -0.22, 0.12, 0.85), (0.22, -0.62, 0.0, 0.78), (-0.30, 0.62, 0.22, 0.82)]:
        c = jitter_col(lerp_col(petal_a, petal_b, rng.random()), rng, 0.04)
        batch.ico((top[0] + ox * scale, top[1] + oy * scale, top[2] + oz * scale),
                  (rad * scale, rad * scale * 0.92, rad * scale * 0.70), c, subdiv=1,
                  rot=(rng.uniform(0, 3), rng.uniform(0, 3), rng.uniform(0, 3)))


def add_pine_tree(batch, base, scale, trunk_col, leaf_a, leaf_b, rng, snow_col=None):
    bx, by, bz = base
    batch.cyl((bx, by, bz + 0.65 * scale), 0.21 * scale, 0.13 * scale, 1.45 * scale, trunk_col, segs=6)
    for i, (tz, rad, th) in enumerate([(1.35, 1.50, 1.80), (2.38, 1.22, 1.60), (3.30, 0.88, 1.40), (4.05, 0.52, 1.10)]):
        c = jitter_col(lerp_col(leaf_a, leaf_b, i / 3.0), rng, 0.03)
        batch.cyl((bx, by, bz + tz * scale), rad * scale, 0.05 * scale, th * scale, c, segs=7, rot=(0.0, 0.0, rng.uniform(0, 3)))
        if snow_col is not None and i >= 1:
            batch.cyl((bx, by, bz + (tz + 0.26) * scale), rad * 0.74 * scale, 0.04 * scale, th * 0.50 * scale, snow_col, segs=7)


def add_cedar_tree(batch, base, scale, trunk_col, leaf_a, leaf_b, rng):
    bx, by, bz = base
    h = 4.6 * scale
    batch.cyl((bx, by, bz + h * 0.45), 0.34 * scale, 0.15 * scale, h, trunk_col, segs=7)
    for i, (tz, rad, th) in enumerate([(2.4, 2.05, 1.15), (3.45, 1.75, 1.05), (4.45, 1.38, 0.95), (5.35, 0.92, 0.82)]):
        c = jitter_col(lerp_col(leaf_a, leaf_b, i / 3.0), rng, 0.035)
        batch.ico((bx + rng.uniform(-0.14, 0.14) * scale, by + rng.uniform(-0.14, 0.14) * scale, bz + tz * scale),
                  (rad * scale, rad * scale * 0.92, th * scale * 0.56), c, subdiv=1, rot=(0.0, 0.0, rng.uniform(0, 3)))


def add_fern_tuft(batch, base, scale, col_a, col_b, rng):
    bx, by, bz = base
    for i in range(4):
        ang = i * (2 * pi / 4) + rng.uniform(-0.3, 0.3)
        c = jitter_col(lerp_col(col_a, col_b, rng.random()), rng, 0.035)
        batch.ico((bx + cos(ang) * 0.38 * scale, by + sin(ang) * 0.38 * scale, bz + 0.22 * scale),
                  (0.55 * scale, 0.32 * scale, 0.22 * scale), c, subdiv=1, rot=(0.0, -0.22, ang))


def add_rock(batch, base, scale, col, rng):
    bx, by, bz = base
    batch.ico((bx, by, bz + scale * 0.28),
              (scale * rng.uniform(0.9, 1.3), scale * rng.uniform(0.8, 1.15), scale * rng.uniform(0.52, 0.82)),
              jitter_col(col, rng, 0.045), subdiv=1, rot=(rng.uniform(0, 3), rng.uniform(0, 3), rng.uniform(0, 3)))


def add_skiff(batch, center, yaw, hull_col, trim_col, sail_col=None):
    cx, cy, cz = center
    rot = Matrix.Rotation(yaw, 3, "Z")

    def place(lx, ly, lz, sx, sy, sz, col, pitch=0.0):
        p = V((cx, cy, cz)) + rot @ V((lx, ly, lz))
        batch.box(p, (sx, sy, sz), col, rot=(0.0, pitch, yaw))

    place(0.0, 0.0, 0.22, 3.6, 1.45, 0.52, hull_col)
    place(1.9, 0.0, 0.36, 1.0, 0.82, 0.52, hull_col, pitch=-0.22)
    place(-1.85, 0.0, 0.32, 0.85, 0.95, 0.48, hull_col, pitch=0.18)
    place(0.0, 0.0, 0.52, 3.0, 1.20, 0.16, trim_col)
    place(0.3, 0.0, 0.60, 0.30, 1.26, 0.12, trim_col)
    place(-0.7, 0.0, 0.60, 0.30, 1.26, 0.12, trim_col)
    if sail_col:
        p_mast = V((cx, cy, cz)) + rot @ V((0.35, 0.0, 1.9))
        batch.cyl(p_mast, 0.08, 0.05, 3.0, trim_col, segs=6)
        place(0.58, 0.0, 2.05, 0.12, 1.75, 1.85, sail_col)


def add_lantern(batch, glow_batch, scene, base, height, pole_col, glow_col, yaw=0.0, light_energy=0.0):
    bx, by, bz = base
    batch.cyl((bx, by, bz + height * 0.5), 0.08, 0.05, height, pole_col, segs=6)
    dx, dy = cos(yaw), sin(yaw)
    batch.box((bx + dx * 0.34, by + dy * 0.34, bz + height * 0.94), (0.76, 0.07, 0.07), pole_col, rot=(0.0, 0.0, yaw))
    lx, ly, lz = bx + dx * 0.64, by + dy * 0.64, bz + height * 0.77
    batch.box((lx, ly, lz + 0.30), (0.36, 0.36, 0.08), pole_col)
    glow_batch.cyl((lx, ly, lz), 0.24, 0.24, 0.48, glow_col, segs=8)
    batch.box((lx, ly, lz - 0.28), (0.30, 0.30, 0.07), pole_col)
    if light_energy > 0.0 and scene is not None:
        add_point_light(scene, (lx, ly, lz - 0.2), light_energy, (1.0, 0.84, 0.45), radius=1.8)


def add_tower(batch, glow_batch, base, radius, height, stone_a, stone_b, roof_col, glow_col=None):
    bx, by, bz = base
    batch.cyl((bx, by, bz + height * 0.5), radius * 1.08, radius * 0.92, height, stone_a, segs=8)
    batch.cyl((bx, by, bz + height + 0.20), radius * 1.12, radius * 1.12, 0.46, stone_b, segs=8)
    for i in range(6):
        ang = i * (2 * pi / 6)
        batch.box((bx + cos(ang) * radius * 1.02, by + sin(ang) * radius * 1.02, bz + height + 0.58), (0.52, 0.52, 0.48), stone_b, rot=(0.0, 0.0, ang))
    batch.cyl((bx, by, bz + height + 1.50), radius * 1.16, 0.08, 2.15, roof_col, segs=8)
    if glow_col and glow_batch:
        batch.box((bx, by - radius * 0.96, bz + height * 0.62), (0.68, 0.22, 1.08), stone_b)
        glow_batch.box((bx, by - radius * 1.03, bz + height * 0.62), (0.48, 0.16, 0.88), glow_col)


def add_distant_mountains(batch, y_back, z_base, col_a, col_b, snow_col, rng, count=6):
    """Low, wide, softly overlapping painterly horizon hills fading cleanly into mist."""
    for i in range(count):
        mx = -56.0 + i * (112.0 / max(1, count - 1)) + rng.uniform(-5.0, 5.0)
        my = y_back + rng.uniform(6.0, 22.0)
        sx = rng.uniform(16.0, 26.0)
        sy = rng.uniform(10.0, 16.0)
        sz = rng.uniform(6.5, 11.5)
        c = lerp_col(col_a, col_b, rng.random())
        batch.ico((mx, my, z_base + sz * 0.15), (sx, sy, sz), c, subdiv=2, rot=(0.0, 0.0, rng.uniform(0, 3)))
        if snow_col and sz > 8.5:
            batch.ico((mx, my - 1.0, z_base + sz * 0.72), (sx * 0.45, sy * 0.42, sz * 0.36), snow_col, subdiv=1)


# ---------------------------------------------------------------------------
# Smooth Terrain Slab + Sweeping Road Paving
# ---------------------------------------------------------------------------

def build_terrain_mesh(name, scene, x_range, y_range, nx, ny, height_fn, color_fn, smooth=True):
    bm = bmesh.new()
    vcol = bm.loops.layers.color.new("Shade")
    x0, x1 = x_range
    y0, y1 = y_range
    grid = []
    for iy in range(ny + 1):
        row = []
        v_y = y0 + (y1 - y0) * (iy / ny)
        for ix in range(nx + 1):
            v_x = x0 + (x1 - x0) * (ix / nx)
            row.append(bm.verts.new(V((v_x, v_y, height_fn(v_x, v_y)))))
        grid.append(row)

    for iy in range(ny):
        for ix in range(nx):
            f = bm.faces.new((grid[iy][ix], grid[iy][ix + 1], grid[iy + 1][ix + 1], grid[iy + 1][ix]))
            for loop in f.loops:
                co = loop.vert.co
                c = color_fn(co.x, co.y, co.z)
                loop[vcol] = (c[0], c[1], c[2], 1.0)

    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    mesh.polygons.foreach_set("use_smooth", [smooth] * len(mesh.polygons))
    obj = bpy.data.objects.new(name, mesh)
    scene.collection.objects.link(obj)
    obj.data.materials.append(make_vcol_material(f"{name}_Mat"))
    return obj


def add_road_paving_stones(batch, road_y_fn, road_z_fn, x_start, x_end, width, stone_a, stone_b, rng, step=1.35):
    x = x_start
    while x <= x_end:
        y = road_y_fn(x)
        dy = (road_y_fn(x + 0.25) - road_y_fn(x - 0.25)) / 0.5
        yaw = math.atan2(dy, 1.0)
        z = road_z_fn(x)
        for side in (-0.32, 0.0, 0.32):
            off = side * width + rng.uniform(-0.16, 0.16)
            nx, ny = -sin(yaw) * off, cos(yaw) * off
            c = jitter_col(lerp_col(stone_a, stone_b, rng.random()), rng, 0.04)
            batch.box((x + nx + rng.uniform(-0.12, 0.12), y + ny, z + 0.05),
                      (step * rng.uniform(0.68, 0.90), width * rng.uniform(0.24, 0.33), 0.14),
                      c, rot=(0.0, 0.0, yaw + rng.uniform(-0.10, 0.10)))
        x += step


# ---------------------------------------------------------------------------
# Camera, Lighting, Compositor & Road Projection
# ---------------------------------------------------------------------------

def setup_camera_and_lighting(scene, cfg):
    cam_data = bpy.data.cameras.new("TravelEye")
    cam_data.sensor_fit = "VERTICAL"
    cam_data.angle = radians(cfg["fov"])
    cam_data.clip_start = 0.5
    cam_data.clip_end = 900.0
    cam = bpy.data.objects.new("TravelEye", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    eye = V(cfg["eye"])
    look = V(cfg["look"])
    cam.location = eye
    cam.rotation_euler = (look - eye).to_track_quat("-Z", "Y").to_euler()

    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy = cfg["sun_energy"]
    sun.data.color = cfg["sun_color"]
    sun.data.angle = radians(5.5)
    sun.rotation_euler = tuple(radians(a) for a in cfg["sun_rot"])
    scene.collection.objects.link(sun)

    fill = bpy.data.objects.new("Fill", bpy.data.lights.new("Fill", "SUN"))
    fill.data.energy = cfg.get("fill_energy", 0.78)
    fill.data.color = cfg.get("fill_color", (0.80, 0.88, 1.0))
    fill.data.use_shadow = False
    fill.rotation_euler = (radians(50), radians(10), radians(138))
    scene.collection.objects.link(fill)

    world = bpy.data.worlds.new(f"{cfg['name']}_World")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (*hex_lin(cfg["sky_color"]), 1.0)
    bg.inputs[1].default_value = cfg.get("sky_energy", 0.96)
    world.mist_settings.start = cfg["mist_start"]
    world.mist_settings.depth = cfg["mist_depth"]
    scene.view_layers[0].use_pass_mist = True

    scene.view_settings.exposure = cfg.get("exposure", 0.08)
    scene.use_nodes = True
    nt = scene.node_tree
    nt.nodes.clear()
    layers = nt.nodes.new("CompositorNodeRLayers")
    air = nt.nodes.new("CompositorNodeMath")
    haze = nt.nodes.new("CompositorNodeMixRGB")
    brush = nt.nodes.new("CompositorNodeKuwahara")
    out = nt.nodes.new("CompositorNodeComposite")

    air.operation = "MULTIPLY"
    air.inputs[1].default_value = cfg.get("mist_amount", 0.68)
    haze.inputs[2].default_value = (*hex_lin(cfg["haze_color"]), 1.0)
    brush.variation = "ANISOTROPIC"
    brush.inputs["Size"].default_value = 3 if DRAFT else cfg.get("brush_size", 5)

    nt.links.new(layers.outputs["Mist"], air.inputs[0])
    nt.links.new(air.outputs[0], haze.inputs[0])
    nt.links.new(layers.outputs["Image"], haze.inputs[1])
    nt.links.new(haze.outputs[0], brush.inputs["Image"])
    nt.links.new(brush.outputs[0], out.inputs[0])
    return cam


def project_road_path(scene, cam, road_points, z_start=0.088, z_end=0.078):
    out = []
    n = len(road_points)
    for i, pt in enumerate(road_points):
        uv = world_to_camera_view(scene, cam, V(pt))
        t = i / max(1, n - 1)
        out.append({
            "x": round(float(uv.x), 4),
            "y": round(float(uv.y), 4),
            "z": round(float(z_start + (z_end - z_start) * t), 4),
        })
    return out


# ---------------------------------------------------------------------------
# 6 Bespoke Connecting-Road Diorama Builders
# ---------------------------------------------------------------------------

def build_saltpans(scene):
    """1. WarFront -> SaltPans: Sea Court gate & green cliff -> curved limestone causeway over turquoise water -> white salt pans, pink blooms & skiff pier."""
    rng = random.Random(101)
    props = PaintedBatch("SP_Props")
    glow = PaintedBatch("SP_Glow", emission=1.05)

    grass_a, grass_b = hex_lin("7fa84f"), hex_lin("9ec263")
    stone_a, stone_b = hex_lin("dcd7cc"), hex_lin("bab5aa")
    salt_a, salt_b = hex_lin("f6f3ec"), hex_lin("e6e1d7")
    limestone_a, limestone_b = hex_lin("efeae0"), hex_lin("d8d1c4")
    sand_col = hex_lin("decb9f")
    water_shallow = hex_lin("77d4db")
    pan_brine_a, pan_brine_b = hex_lin("7bc5db"), hex_lin("beaddf")
    wood_col = hex_lin("7c5539")
    pink_a, pink_b = hex_lin("f798b8"), hex_lin("ffc4d8")
    blue_banner, gold_banner = hex_lin("2c5ead"), hex_lin("e3a53e")

    def road_y(x):
        return -2.4 + 0.14 * x + 2.0 * sin(x * 0.13 + 0.35)

    def road_z(x):
        t = smoothstep(-22.0, 22.0, x)
        return 2.4 * (1.0 - t) + 1.35 * t + 0.28 * sin(x * 0.15)

    def terrain_z(x, y):
        ry = road_y(x)
        d = abs(y - ry)
        rz = road_z(x)
        # Organic rounded coastal headlands on left and right
        dist_left = math.hypot((x + 20.5) * 0.78, (y + 2.0) * 0.85) + 1.6 * fbm2(x * 0.16, y * 0.16, 1)
        dist_right = math.hypot((x - 21.5) * 0.76, (y - 1.5) * 0.85) + 1.4 * fbm2(x * 0.16, y * 0.16, 2)
        left_land = 1.0 - smoothstep(7.5, 13.5, dist_left)
        right_land = 1.0 - smoothstep(8.0, 14.0, dist_right)
        causeway = 1.0 - smoothstep(2.0, 3.8, d)
        base = -1.6
        z = max(base, rz * causeway + base * (1.0 - causeway))
        z = max(z, (rz + 0.65 * fbm2(x * 0.18, y * 0.18, 3)) * left_land + base * (1.0 - left_land))
        z = max(z, (1.18 + 0.14 * fbm2(x * 0.20, y * 0.20, 4)) * right_land + base * (1.0 - right_land))
        if d < 2.25:
            blend = 1.0 - smoothstep(1.5, 2.25, d)
            z = z * (1.0 - blend) + rz * blend
        return z

    def terrain_col(x, y, z):
        ry = road_y(x)
        d = abs(y - ry)
        if d < 2.1:
            return lerp_col(limestone_a, limestone_b, 0.5 + 0.35 * sin(x * 0.7 + y * 0.5))
        if z < 0.22:
            return sand_col
        t_east = smoothstep(-5.0, 7.0, x)
        left_c = lerp_col(grass_a, grass_b, 0.5 + 0.5 * fbm2(x * 0.22, y * 0.22, 5))
        right_c = lerp_col(salt_a, salt_b, 0.5 + 0.5 * fbm2(x * 0.25, y * 0.25, 6))
        return lerp_col(left_c, right_c, t_east)

    build_terrain_mesh("SP_Terrain", scene, (-38, 38), (-22, 26), 120, 80, terrain_z, terrain_col, smooth=True)

    # Turquoise sea plane stretching to misty horizon
    bpy.ops.mesh.primitive_plane_add(size=520.0, location=(0.0, 80.0, 0.15))
    sea = bpy.context.object
    sea.data.materials.append(make_solid_material("SP_Sea", "56b3c0"))

    # Soft coastal surf & shallow foam along causeway
    for i in range(18):
        px = -9.5 + i * 1.15
        py = road_y(px)
        for s in (-3.2, 3.2):
            glow.ico((px, py + s + rng.uniform(-0.4, 0.4), 0.17), (1.35, 0.72, 0.04), lerp_col(water_shallow, hex_lin("e2f7f8"), 0.55), subdiv=1)

    add_road_paving_stones(props, road_y, road_z, -21.0, 20.5, 3.2, limestone_a, limestone_b, rng, step=1.45)

    for x in range(-9, 10, 2):
        ry = road_y(x)
        rz = road_z(x)
        dy = (road_y(x + 0.3) - road_y(x - 0.3)) / 0.6
        yaw = math.atan2(dy, 1.0)
        for side in (-1, 1):
            nx, ny = -sin(yaw) * 2.08 * side, cos(yaw) * 2.08 * side
            props.box((x + nx, ry + ny, rz + 0.18), (1.10, 0.36, 0.40), jitter_col(stone_a, rng, 0.03), rot=(0.0, 0.0, yaw))
        if x % 4 == 0:
            props.cyl((x, ry - 4.1, 0.55), 0.15, 0.13, 1.4, wood_col, segs=6)

    # LEFT LANDMARK: WarFront Sea Court stone gate, lighthouse & pink blossoms
    lx, ly, lz = -17.0, road_y(-17.0), road_z(-17.0)
    lyaw = math.atan2((road_y(lx + 0.4) - road_y(lx - 0.4)) / 0.8, 1.0) + pi * 0.5
    add_stone_arch(props, (lx, ly, lz), lyaw, span=5.0, height=4.6, thickness=1.05, stone_a=stone_a, stone_b=stone_b, rng=rng)
    add_stone_wall(props, (lx - 1.2, ly + 3.1), (lx - 4.5, ly + 8.5), terrain_z, 2.0, 0.90, stone_a, stone_b, rng, broken_end=True)
    add_tower(props, glow, (lx - 1.8, ly + 8.0, max(1.6, terrain_z(lx - 1.8, ly + 8.0))), 1.25, 6.2, hex_lin("f5f2eb"), stone_a, hex_lin("cc5a4e"), hex_lin("fff0b8"))
    add_banner(props, (lx + 2.4, ly + 2.8, terrain_z(lx + 2.4, ly + 2.8)), 3.7, wood_col, blue_banner, yaw=-0.3, trim_col=gold_banner)
    add_banner(props, (lx + 2.5, ly - 3.0, terrain_z(lx + 2.5, ly - 3.0)), 3.6, wood_col, gold_banner, yaw=0.2, trim_col=blue_banner)
    for tx, ty, sc in [(-20.8, ly - 5.2, 1.1), (-13.2, ly + 5.8, 0.98), (-18.6, ly + 3.8, 0.88)]:
        add_blossom_tree(props, (tx, ty, max(1.4, terrain_z(tx, ty))), sc, wood_col, pink_a, pink_b, rng)

    # RIGHT LANDMARK: Elevated white salt pan pools (clean above terrain, zero z-fighting!), arch, pink blooms & moored skiff
    rx, ry, rz = 16.5, road_y(16.5), road_z(16.5)
    for px, py, pw, pd, bcol in [
        (13.8, ry + 5.0, 4.8, 3.5, pan_brine_a),
        (19.4, ry + 5.4, 5.2, 3.8, pan_brine_b),
        (15.2, ry - 4.8, 4.8, 3.3, pan_brine_b),
        (21.0, ry - 4.4, 4.8, 3.5, pan_brine_a),
    ]:
        pz = max(1.42, terrain_z(px, py) + 0.16)
        props.box((px, py + pd * 0.5, pz + 0.16), (pw + 0.45, 0.42, 0.44), salt_a)
        props.box((px, py - pd * 0.5, pz + 0.16), (pw + 0.45, 0.42, 0.44), salt_a)
        props.box((px + pw * 0.5, py, pz + 0.16), (0.42, pd, 0.44), salt_a)
        props.box((px - pw * 0.5, py, pz + 0.16), (0.42, pd, 0.44), salt_a)
        glow.box((px, py, pz + 0.10), (pw - 0.12, pd - 0.12, 0.18), bcol)

    ryaw = math.atan2((road_y(rx + 0.4) - road_y(rx - 0.4)) / 0.8, 1.0) + pi * 0.5
    add_stone_arch(props, (rx + 0.8, ry, rz), ryaw, span=4.9, height=4.5, thickness=1.0, stone_a=salt_a, stone_b=hex_lin("cfd9ea"), rng=rng)

    # Timber skiff pier & moored skiff clearly framed in the turquoise cove on lower-right!
    pier_x, pier_y = 7.4, ry - 8.2
    for k in range(5):
        props.box((pier_x + k * 0.88, pier_y, 0.55), (0.80, 2.0, 0.16), wood_col)
    for px_p in (pier_x - 0.2, pier_x + 3.4):
        props.cyl((px_p, pier_y + 0.8, 0.35), 0.14, 0.14, 1.3, wood_col, segs=6)
        props.cyl((px_p, pier_y - 0.8, 0.35), 0.14, 0.14, 1.3, wood_col, segs=6)
    add_skiff(props, (pier_x - 2.4, pier_y - 0.6, 0.14), 0.25, hex_lin("724e36"), hex_lin("a37a58"), sail_col=hex_lin("faf5ea"))

    for bx, by, sc in [(11.8, ry + 3.2, 0.82), (13.6, ry - 2.8, 0.72), (20.8, ry + 2.5, 0.90), (20.2, ry - 2.1, 0.76)]:
        add_blossom_tree(props, (bx, by, max(1.25, terrain_z(bx, by))), sc, wood_col, pink_a, pink_b, rng)
    for rxp, ryp, sc in [(-12.5, -7.8, 1.0), (-8.5, 6.2, 0.85), (10.5, 6.5, 0.82)]:
        add_rock(props, (rxp, ryp, terrain_z(rxp, ryp)), sc, stone_b, rng)

    props.finalize(scene)
    glow.finalize(scene)

    cam = setup_camera_and_lighting(scene, {
        "name": "SaltPans",
        "eye": (0.0, -34.0, 21.5),
        "look": (0.0, 5.5, 1.4),
        "fov": 38.0,
        "sun_energy": 2.95,
        "sun_color": (1.0, 0.96, 0.88),
        "sun_rot": (44, -8, -42),
        "fill_energy": 0.78,
        "fill_color": (0.78, 0.90, 1.0),
        "sky_color": "d4e4f2",
        "sky_energy": 0.98,
        "haze_color": "e0ecf7",
        "mist_start": 34.0,
        "mist_depth": 95.0,
        "mist_amount": 0.72,
        "exposure": 0.06,
    })

    pts = [(x, road_y(x), road_z(x) + 0.10) for x in [(-16.0 + i * 32.5 / 11.0) for i in range(12)]]
    return cam, pts


def build_highmarch(scene):
    """2. SaltPans -> Highmarch: Pastel Salt Coast, turquoise water, white salt pools & pink blooms on the left half transitioning up into snowy Highmarch pines & red banners on the right half."""
    rng = random.Random(202)
    props = PaintedBatch("HM_Props")
    glow = PaintedBatch("HM_Glow", emission=1.08)

    salt_a, salt_b = hex_lin("f7f3eb"), hex_lin("e5dfd4")
    limestone_a, limestone_b = hex_lin("efe7d8"), hex_lin("d8cbb8")
    sand_col = hex_lin("e3cf9f")
    water_shallow = hex_lin("73d8df")
    pan_brine_a, pan_brine_b = hex_lin("79cde0"), hex_lin("c4b4e8")
    coastal_grass_a, coastal_grass_b = hex_lin("7fa852"), hex_lin("9ec267")
    pink_a, pink_b = hex_lin("f48bb0"), hex_lin("ffc0d6")
    rock_a, rock_b = hex_lin("838998"), hex_lin("a0a7b5")
    snow_a = hex_lin("eef4fc")
    road_stone_a, road_stone_b = hex_lin("d6cab6"), hex_lin("b5a794")
    wood_a, wood_b = hex_lin("82573a"), hex_lin("5e3e28")
    pine_a, pine_b = hex_lin("2b5a42"), hex_lin("437858")
    red_banner, gold_trim = hex_lin("c92d35"), hex_lin("f0c665")

    def road_y(x):
        return -2.4 + 0.14 * x + 2.2 * sin(x * 0.15 - 0.35)

    def road_z(x):
        # Left half stays low along the pastel salt coast (z ~ 1.1..1.8); right half climbs smoothly into snowy Highmarch!
        t = smoothstep(-4.0, 19.5, x)
        return 1.15 + 5.35 * (t ** 1.15)

    def terrain_z(x, y):
        ry = road_y(x)
        d = abs(y - ry)
        rz = road_z(x)
        # Left half (x < 0): flat coastal salt-pan spit & sandy shore surrounded by bright turquoise sea!
        dist_left = math.hypot((x + 15.5) * 0.72, (y + 0.8) * 0.82) + 1.1 * fbm2(x * 0.15, y * 0.15, 7)
        left_spit = 1.0 - smoothstep(8.2, 13.5, dist_left)
        causeway = 1.0 - smoothstep(2.0, 3.8, d)
        coast_z = max(-1.5, rz * causeway + (-1.5) * (1.0 - causeway))
        coast_z = max(coast_z, (1.10 + 0.18 * fbm2(x * 0.18, y * 0.18, 9)) * left_spit + (-1.5) * (1.0 - left_spit))

        # Right half (x > -2): alpine mountain flank rising steeply into snowy Highmarch!
        t_alpine = smoothstep(-3.0, 8.5, x)
        alpine_ridge = rz + 1.8 * smoothstep(3.5, 18.0, y) * (0.4 + 0.85 * smoothstep(0.0, 18.0, x)) + 0.8 * fbm2(x * 0.14, y * 0.14, 11)
        alpine_ridge -= smoothstep(-5.5, -16.0, y) * 2.6
        gully = math.exp(-((x - 1.2) / 2.5) ** 2) * 2.2 * smoothstep(1.8, 4.2, d)
        alpine_z = alpine_ridge - gully

        z = coast_z * (1.0 - t_alpine) + alpine_z * t_alpine
        if d < 2.4:
            blend = 1.0 - smoothstep(1.45, 2.4, d)
            z = z * (1.0 - blend) + rz * blend
        return z

    def terrain_col(x, y, z):
        ry = road_y(x)
        d = abs(y - ry)
        if d < 2.0:
            left_road = lerp_col(limestone_a, limestone_b, 0.5 + 0.35 * sin(x * 0.75))
            right_road = lerp_col(road_stone_a, road_stone_b, 0.5 + 0.35 * sin(x * 0.75))
            return lerp_col(left_road, right_road, smoothstep(-2.0, 8.0, x))
        if x < 1.5 and z < 0.30:
            return sand_col
        # Strictly NO snow on the left half! Snow begins only on the right alpine ascent (x > 4.5 and z > 3.6).
        coast_grass = lerp_col(coastal_grass_a, coastal_grass_b, 0.5 + 0.5 * fbm2(x * 0.22, y * 0.22, 8))
        coast_salt = lerp_col(salt_a, salt_b, 0.5 + 0.5 * fbm2(x * 0.24, y * 0.24, 5))
        left_land = lerp_col(coast_salt, coast_grass, smoothstep(-13.0, -3.5, x) * 0.85)
        right_rock = lerp_col(rock_a, rock_b, 0.5 + 0.4 * fbm2(x * 0.18, y * 0.18, 6))
        mid_land = lerp_col(left_land, right_rock, smoothstep(1.0, 9.0, x))
        t_snow = smoothstep(4.0, 10.5, x) * smoothstep(3.2, 5.4, z + 0.8 * fbm2(x * 0.20, y * 0.20, 12))
        return lerp_col(mid_land, snow_a, t_snow)

    build_terrain_mesh("HM_Terrain", scene, (-36, 36), (-22, 26), 128, 84, terrain_z, terrain_col, smooth=True)

    # Vivid turquoise coastal sea plane spanning the entire left bay and horizon!
    bpy.ops.mesh.primitive_plane_add(size=540.0, location=(-24.0, 72.0, 0.12))
    sea = bpy.context.object
    sea.data.materials.append(make_solid_material("HM_Sea", "4db5c4"))

    # Sparkling turquoise shallow surf foam along the pastel Salt Coast shoreline & causeway
    for i in range(16):
        px = -21.0 + i * 1.45
        py = road_y(px)
        glow.ico((px, py - 4.2 + rng.uniform(-0.7, 0.7), 0.16), (1.45, 0.78, 0.04), lerp_col(water_shallow, hex_lin("e8fbfc"), 0.52), subdiv=1)
        if px < -2.0:
            glow.ico((px, py + 7.2 + rng.uniform(-0.8, 0.8), 0.16), (1.65, 0.82, 0.04), lerp_col(water_shallow, hex_lin("e8fbfc"), 0.48), subdiv=1)

    # Distant misty snow peaks ONLY on the right alpine horizon (soft low base blending gently into pastel mist!)
    for i in range(5):
        mx = 6.5 + i * 11.5 + rng.uniform(-2.0, 2.0)
        my = 42.0 + rng.uniform(6.0, 18.0)
        sx, sy, sz = rng.uniform(15.0, 22.0), rng.uniform(11.0, 15.0), rng.uniform(7.5, 11.5)
        props.ico((mx, my, 0.8 + sz * 0.14), (sx, sy, sz), lerp_col(hex_lin("9fb4d1"), hex_lin("b9cae2"), rng.random()), subdiv=2)
        props.ico((mx, my - 1.0, 0.8 + sz * 0.72), (sx * 0.50, sy * 0.44, sz * 0.36), snow_a, subdiv=1)

    add_road_paving_stones(props, road_y, road_z, -19.5, 19.2, 3.1, road_stone_a, road_stone_b, rng, step=1.35)

    # LEFT HALF LANDMARK: Pastel Salt Coast — gleaming white salt pools with pastel blue/lilac brine, pink blossoms, lighthouse & moored skiff!
    lx, ly, lz = -15.5, road_y(-15.5), road_z(-15.5)
    for px, py, pw, pd, bcol in [
        (-18.0, ly + 4.4, 4.8, 3.3, pan_brine_a),
        (-12.3, ly + 4.7, 4.7, 3.4, pan_brine_b),
        (-7.2,  ly + 4.0, 4.1, 3.0, pan_brine_a),
        (-16.0, ly - 3.9, 4.4, 2.8, pan_brine_b),
    ]:
        pz = max(1.22, terrain_z(px, py) + 0.14)
        props.box((px, py + pd * 0.5, pz + 0.15), (pw + 0.42, 0.40, 0.42), salt_a)
        props.box((px, py - pd * 0.5, pz + 0.15), (pw + 0.42, 0.40, 0.42), salt_a)
        props.box((px + pw * 0.5, py, pz + 0.15), (0.40, pd, 0.42), salt_a)
        props.box((px - pw * 0.5, py, pz + 0.15), (0.40, pd, 0.42), salt_a)
        glow.box((px, py, pz + 0.09), (pw - 0.10, pd - 0.10, 0.16), bcol)

    # Charming white-and-terracotta coastal salt tower / lighthouse on the far-left shore
    add_tower(props, glow, (-20.0, ly + 7.4, max(1.2, terrain_z(-20.0, ly + 7.4))), 1.15, 5.4, salt_a, limestone_b, hex_lin("cf5d4f"), hex_lin("fff0ba"))

    # Wooden jetty & moored sailboat skiff fully inside the turquoise bay (100% in frame!)
    jetty_x, jetty_y = -6.2, ly - 4.0
    for k in range(4):
        props.box((jetty_x + k * 0.78, jetty_y, 0.46), (0.72, 1.75, 0.16), wood_a)
    for px_p in (jetty_x - 0.1, jetty_x + 2.3):
        props.cyl((px_p, jetty_y + 0.70, 0.24), 0.12, 0.12, 1.10, wood_b, segs=6)
        props.cyl((px_p, jetty_y - 0.70, 0.24), 0.12, 0.12, 1.10, wood_b, segs=6)
    add_skiff(props, (jetty_x + 4.3, jetty_y - 0.5, 0.16), -0.32, wood_a, wood_b, sail_col=salt_a)
    # Second graceful sailboat skiff drifting out in the calm upper-left turquoise salt bay!
    add_skiff(props, (-15.0, ly + 18.5, 0.16), 0.28, wood_a, wood_b, sail_col=salt_a)

    # Coastal pink bougainvillea & blossoms framing the pastel Salt Coast left half!
    for bx_t, by_t, sc in [(-19.5, ly - 2.2, 0.88), (-11.0, ly + 2.5, 0.80), (-5.8, ly - 2.8, 0.85), (-14.8, ly + 7.6, 0.92)]:
        add_blossom_tree(props, (bx_t, by_t, max(1.15, terrain_z(bx_t, by_t))), sc, wood_a, pink_a, pink_b, rng)

    # CENTER TRANSITION: Timber-and-stone switchback bridge spanning the coastal-to-alpine gully at x = 1.2
    bx, by, bz = 1.2, road_y(1.2), road_z(1.2)
    byaw = math.atan2((road_y(bx + 0.4) - road_y(bx - 0.4)) / 0.8, 1.0)
    rot_b = Matrix.Rotation(byaw, 3, "Z")
    for k in range(-4, 5):
        props.box(V((bx, by, bz + 0.08)) + rot_b @ V((k * 0.72, 0.0, 0.0)), (0.64, 3.4, 0.22), jitter_col(wood_a, rng, 0.04), rot=(0.0, 0.0, byaw))
    for side in (-1.70, 1.70):
        for k in (-3, 0, 3):
            props.box(V((bx, by, bz + 0.55)) + rot_b @ V((k * 0.9, side, 0.0)), (0.20, 0.20, 1.15), wood_b, rot=(0.0, 0.0, byaw))
        props.box(V((bx, by, bz + 0.96)) + rot_b @ V((0.0, side, 0.0)), (6.1, 0.16, 0.16), wood_a, rot=(0.0, 0.0, byaw))
    for side_x in (-2.4, 2.4):
        props.box(V((bx, by, bz - 1.1)) + rot_b @ V((side_x, 0.0, 0.0)), (1.1, 3.2, 2.2), rock_b, rot=(0.0, 0.0, byaw))

    # RIGHT HALF LANDMARK: Snow-capped Highmarch alpine gate, snow-dusted pines & bold red banners!
    rx, ry, rz = 16.5, road_y(16.5), road_z(16.5)
    ryaw = math.atan2((road_y(rx + 0.4) - road_y(rx - 0.4)) / 0.8, 1.0) + pi * 0.5
    add_stone_arch(props, (rx, ry, rz), ryaw, span=5.0, height=5.0, thickness=1.18, stone_a=rock_b, stone_b=rock_a, rng=rng)
    props.ico((rx, ry, rz + 5.15), (2.1, 0.9, 0.40), snow_a, subdiv=1)
    add_stone_wall(props, (rx - 1.0, ry + 3.3), (rx + 4.5, ry + 9.5), terrain_z, 2.4, 1.05, rock_b, rock_a, rng)
    add_stone_wall(props, (rx + 0.8, ry - 3.2), (rx + 5.0, ry - 8.5), terrain_z, 2.1, 1.0, rock_b, rock_a, rng, broken_end=True)

    for bx_p, by_p, yw in [(11.4, road_y(11.4) + 3.0, -0.2), (12.0, road_y(12.0) - 3.1, 0.25), (15.0, ry + 3.6, -0.15), (15.4, ry - 3.6, 0.15)]:
        add_banner(props, (bx_p, by_p, terrain_z(bx_p, by_p)), 4.2, wood_b, red_banner, yaw=yw, trim_col=gold_trim)

    for px, py, sc, frosty in [
        (4.2, road_y(4.2) + 5.4, 0.96, False), (5.8, road_y(5.8) - 5.2, 0.88, False),
        (8.4, road_y(8.4) + 5.8, 1.08, True), (9.8, road_y(9.8) - 5.6, 0.98, True),
        (12.4, road_y(12.4) + 6.4, 1.20, True), (14.4, ry + 7.2, 1.32, True),
        (18.6, ry + 5.8, 1.24, True), (19.6, ry - 5.2, 1.14, True),
    ]:
        add_pine_tree(props, (px, py, terrain_z(px, py)), sc, wood_b, pine_a, pine_b, rng, snow_col=snow_a if frosty else None)
    for rxp, ryp, sc in [(-3.0, 4.2, 0.95), (2.4, -4.8, 1.1), (7.5, -5.0, 1.25), (9.2, 4.4, 1.15)]:
        add_rock(props, (rxp, ryp, terrain_z(rxp, ryp)), sc, rock_a, rng)

    props.finalize(scene)
    glow.finalize(scene)

    cam = setup_camera_and_lighting(scene, {
        "name": "Highmarch",
        "eye": (-0.5, -34.5, 24.0),
        "look": (0.2, 5.2, 2.8),
        "fov": 38.5,
        "sun_energy": 3.0,
        "sun_color": (1.0, 0.96, 0.88),
        "sun_rot": (45, -10, -46),
        "fill_energy": 0.82,
        "fill_color": (0.78, 0.90, 1.0),
        "sky_color": "cfe1f5",
        "sky_energy": 0.98,
        "haze_color": "e0ecf9",
        "mist_start": 36.0,
        "mist_depth": 95.0,
        "mist_amount": 0.66,
        "exposure": 0.06,
    })

    pts = [(x, road_y(x), road_z(x) + 0.12) for x in [(-15.5 + i * 31.5 / 11.0) for i in range(12)]]
    return cam, pts


def build_buriedpass(scene):
    """3. Highmarch -> BuriedPass: Red-bannered alpine gatehouse -> true arched snow-drifted stone viaduct over misty chasm -> purple-pennant watchtower & warm lanterns."""
    rng = random.Random(303)
    props = PaintedBatch("BP_Props")
    glow = PaintedBatch("BP_Glow", emission=2.3)

    snow_a = hex_lin("ecebf7")
    granite_a, granite_b = hex_lin("75728c"), hex_lin("9491ad")
    slate_road_a, slate_road_b = hex_lin("9a97b0"), hex_lin("b5b2c9")
    wood_col = hex_lin("543b36")
    pine_a, pine_b = hex_lin("38545e"), hex_lin("4e7078")
    red_banner = hex_lin("c2323e")
    purple_banner, gold_trim = hex_lin("7644b5"), hex_lin("f5cc73")
    amber_glow = hex_lin("ffbf59")

    def road_y(x):
        return -2.2 + 0.13 * x + 1.5 * sin(x * 0.13)

    def road_z(x):
        return 4.6 + 0.65 * sin(x * 0.09) + 0.03 * x

    def terrain_z(x, y):
        ry = road_y(x)
        rz = road_z(x)
        # Smooth organic cliffs on left (x < -9) and right (x > 9) dropping cleanly into a wide misty chasm!
        left_cliff = smoothstep(-7.5, -14.5, x + 1.8 * fbm2(x * 0.14, y * 0.14, 11))
        right_cliff = smoothstep(7.5, 14.5, x + 1.8 * fbm2(x * 0.14, y * 0.14, 12))
        cliff_mask = max(left_cliff, right_cliff)
        chasm = -9.0 + 1.0 * fbm2(x * 0.14, y * 0.14, 13)
        cliff_h = rz + 1.0 * fbm2(x * 0.16, y * 0.16, 14) + 0.16 * max(0.0, y - ry)
        z = chasm + (cliff_h - chasm) * cliff_mask
        if abs(y - ry) < 2.4 and cliff_mask > 0.7:
            blend = (1.0 - smoothstep(1.5, 2.4, abs(y - ry))) * smoothstep(0.7, 0.95, cliff_mask)
            z = z * (1.0 - blend) + rz * blend
        return z

    def terrain_col(x, y, z):
        ry = road_y(x)
        if abs(y - ry) < 2.0 and abs(x) > 10.5:
            return lerp_col(slate_road_a, snow_a, 0.30)
        if z < -1.5:
            return hex_lin("5d567a")
        t_snow = smoothstep(2.4, 5.2, z + 0.9 * fbm2(x * 0.22, y * 0.22, 15))
        return lerp_col(granite_a, snow_a, t_snow)

    build_terrain_mesh("BP_Terrain", scene, (-36, 36), (-22, 26), 120, 80, terrain_z, terrain_col, smooth=True)

    # Luminous misty chasm floor & distant snow peaks
    bpy.ops.mesh.primitive_plane_add(size=520.0, location=(0.0, 70.0, -7.8))
    mist_floor = bpy.context.object
    mist_floor.data.materials.append(make_solid_material("BP_ChasmMist", "b4a6d6", emission=0.52))
    add_distant_mountains(props, 36.0, 0.5, hex_lin("7d759c"), hex_lin("968eb5"), snow_a, rng, count=8)

    # True arched stone viaduct bridge spanning cleanly across the chasm (-13..+13)!
    x = -13.0
    while x <= 13.0:
        py = road_y(x)
        pz = road_z(x)
        yaw = math.atan2((road_y(x + 0.3) - road_y(x - 0.3)) / 0.6, 1.0)
        # Solid bridge deck & spandrel skirt
        props.box((x, py, pz - 0.55), (1.15, 4.4, 1.1), granite_a, rot=(0.0, 0.0, yaw))
        x += 0.95
    # 4 Tall tapered viaduct piers & graceful underside arch ribs
    piers = [-10.5, -3.5, 3.5, 10.5]
    for px in piers:
        py, pz = road_y(px), road_z(px)
        yaw = math.atan2((road_y(px + 0.3) - road_y(px - 0.3)) / 0.6, 1.0)
        props.box((px, py, pz - 6.8), (1.75, 4.3, 12.2), granite_a, rot=(0.0, 0.0, yaw))
        props.box((px, py, pz - 1.0), (2.2, 4.7, 0.75), granite_b, rot=(0.0, 0.0, yaw))
    for i in range(len(piers) - 1):
        x0, x1 = piers[i], piers[i + 1]
        for s in range(7):
            t = (s + 0.5) / 7.0
            ax = x0 + (x1 - x0) * t
            ay = road_y(ax)
            arch_drop = (1.0 - sin(pi * t)) * 2.4
            az = road_z(ax) - 1.25 - arch_drop
            yaw = math.atan2((road_y(ax + 0.3) - road_y(ax - 0.3)) / 0.6, 1.0)
            props.box((ax, ay, az), (1.15, 4.1, 0.72), granite_b, rot=(0.0, (t - 0.5) * 0.7, yaw))

    # Snow-topped bridge parapets
    for x in range(-11, 13, 2):
        py, pz = road_y(x), road_z(x)
        yaw = math.atan2((road_y(x + 0.3) - road_y(x - 0.3)) / 0.6, 1.0)
        for side in (-1, 1):
            nx, ny = -sin(yaw) * 2.1 * side, cos(yaw) * 2.1 * side
            if not (x in (-3, 5) and side == -1):
                props.box((x + nx, py + ny, pz + 0.34), (1.42, 0.44, 0.72), jitter_col(granite_b, rng, 0.03), rot=(0.0, 0.0, yaw))
                props.box((x + nx, py + ny, pz + 0.74), (1.34, 0.46, 0.15), snow_a, rot=(0.0, 0.0, yaw))

    add_road_paving_stones(props, road_y, road_z, -19.0, 18.5, 3.2, slate_road_a, slate_road_b, rng, step=1.4)

    # LEFT LANDMARK: Red-bannered Highmarch gatehouse
    lx, ly, lz = -16.8, road_y(-16.8), road_z(-16.8)
    lyaw = math.atan2((road_y(lx + 0.4) - road_y(lx - 0.4)) / 0.8, 1.0) + pi * 0.5
    add_stone_arch(props, (lx, ly, lz), lyaw, span=5.0, height=4.9, thickness=1.12, stone_a=granite_b, stone_b=granite_a, rng=rng)
    props.ico((lx, ly, lz + 5.05), (2.0, 0.88, 0.42), snow_a, subdiv=1)
    add_banner(props, (lx + 2.4, ly + 2.9, terrain_z(lx + 2.4, ly + 2.9)), 3.9, wood_col, red_banner, yaw=-0.2, trim_col=gold_trim)
    add_banner(props, (lx + 2.4, ly - 2.9, terrain_z(lx + 2.4, ly - 2.9)), 3.8, wood_col, red_banner, yaw=0.2, trim_col=gold_trim)
    for px, py, sc in [(-21.0, ly + 5.0, 1.15), (-19.0, ly - 5.5, 1.0), (-14.5, ly + 6.0, 0.98)]:
        add_pine_tree(props, (px, py, terrain_z(px, py)), sc, wood_col, pine_a, pine_b, rng, snow_col=snow_a)

    # RIGHT LANDMARK: Purple-pennant Buried Pass watchtower & warm lanterns
    rx, ry, rz = 16.2, road_y(16.2), road_z(16.2)
    ryaw = math.atan2((road_y(rx + 0.4) - road_y(rx - 0.4)) / 0.8, 1.0) + pi * 0.5
    add_stone_arch(props, (rx, ry, rz), ryaw, span=5.0, height=5.0, thickness=1.18, stone_a=granite_a, stone_b=granite_b, rng=rng)
    add_tower(props, glow, (rx + 4.0, ry + 4.0, terrain_z(rx + 4.0, ry + 4.0)), 2.0, 7.2, granite_a, granite_b, hex_lin("4d4070"), amber_glow)
    add_stone_wall(props, (rx + 0.5, ry - 3.3), (rx + 5.5, ry - 8.4), terrain_z, 2.2, 1.05, granite_a, granite_b, rng, broken_end=True)
    add_banner(props, (rx - 2.3, ry + 2.9, terrain_z(rx - 2.3, ry + 2.9)), 4.2, wood_col, purple_banner, yaw=-0.15, trim_col=gold_trim)
    add_banner(props, (rx - 2.3, ry - 2.9, terrain_z(rx - 2.3, ry - 2.9)), 4.1, wood_col, purple_banner, yaw=0.15, trim_col=gold_trim)
    for lx_p, ly_p, yw in [(7.5, road_y(7.5) + 2.4, -1.3), (13.4, ry + 2.5, -1.4), (13.4, ry - 2.5, 1.4)]:
        add_lantern(props, glow, scene, (lx_p, ly_p, max(road_z(lx_p), terrain_z(lx_p, ly_p))), 2.6, wood_col, amber_glow, yaw=yw, light_energy=110.0)
    for px, py, sc in [(18.5, ry - 5.8, 1.08), (21.5, ry + 1.5, 1.2)]:
        add_pine_tree(props, (px, py, terrain_z(px, py)), sc, wood_col, pine_a, pine_b, rng, snow_col=snow_a)

    props.finalize(scene)
    glow.finalize(scene)

    cam = setup_camera_and_lighting(scene, {
        "name": "BuriedPass",
        "eye": (0.0, -34.0, 25.0),
        "look": (0.0, 5.5, 4.0),
        "fov": 38.0,
        "sun_energy": 2.8,
        "sun_color": (1.0, 0.90, 0.80),
        "sun_rot": (48, -8, -48),
        "fill_energy": 0.85,
        "fill_color": (0.80, 0.78, 1.0),
        "sky_color": "c5b8e3",
        "sky_energy": 0.98,
        "haze_color": "dcd2f0",
        "mist_start": 34.0,
        "mist_depth": 95.0,
        "mist_amount": 0.70,
        "exposure": 0.14,
    })

    pts = [(x, road_y(x), road_z(x) + 0.12) for x in [(-15.5 + i * 31.0 / 11.0) for i in range(12)]]
    return cam, pts


def build_ashforge(scene):
    """4. BuriedPass -> Ashforge: Frosted purple-bannered pass arch -> winding basalt switchback shifting snow->terracotta -> glowing amber kiln chimneys & brick ramparts."""
    rng = random.Random(404)
    props = PaintedBatch("AF_Props")
    glow = PaintedBatch("AF_Glow", emission=2.4)

    snow_col = hex_lin("eceaf5")
    slate_col = hex_lin("7d7a8f")
    basalt_a, basalt_b = hex_lin("787078"), hex_lin("92878e")  # lighter warm basalt so dark runner silhouettes read crisply!
    ochre_a, ochre_b = hex_lin("c47d56"), hex_lin("9e5b3f")
    brick_a, brick_b = hex_lin("b5543e"), hex_lin("8c3d2e")
    iron_col = hex_lin("433f47")
    purple_banner, gold_trim = hex_lin("7444b2"), hex_lin("f2c872")
    ember_a, ember_b = hex_lin("ff8026"), hex_lin("ffd46e")
    smoke_col = hex_lin("dec8be")

    def road_y(x):
        return -2.4 + 0.14 * x + 2.2 * sin(x * 0.15 + 0.55)

    def road_z(x):
        t = smoothstep(-20.0, 20.0, x)
        return 4.5 * (1.0 - t) + 1.8 * t + 0.35 * sin(x * 0.17)

    def terrain_z(x, y):
        ry = road_y(x)
        d = abs(y - ry)
        rz = road_z(x)
        z = rz + 1.4 * smoothstep(4.5, 16.0, y) + 0.80 * fbm2(x * 0.15, y * 0.15, 21)
        z -= smoothstep(-4.5, -16.0, y) * 2.2
        if d < 2.5:
            blend = 1.0 - smoothstep(1.5, 2.5, d)
            z = z * (1.0 - blend) + rz * blend
        return z

    def terrain_col(x, y, z):
        ry = road_y(x)
        d = abs(y - ry)
        t_warm = smoothstep(-9.0, 8.0, x)
        if d < 2.05:
            return lerp_col(basalt_b, basalt_a, 0.5 + 0.35 * sin(x * 0.7))
        cold = lerp_col(slate_col, snow_col, smoothstep(2.2, 4.9, z + 0.8 * fbm2(x * 0.24, y * 0.24, 22)))
        warm = lerp_col(ochre_b, ochre_a, 0.5 + 0.5 * fbm2(x * 0.22, y * 0.22, 23))
        return lerp_col(cold, warm, t_warm)

    build_terrain_mesh("AF_Terrain", scene, (-36, 36), (-22, 26), 120, 80, terrain_z, terrain_col, smooth=True)
    add_distant_mountains(props, 36.0, 1.5, hex_lin("a8776e"), hex_lin("bd8b7e"), None, rng, count=8)

    add_road_paving_stones(props, road_y, road_z, -19.0, 18.5, 3.2, basalt_a, basalt_b, rng, step=1.4)

    for x in range(-6, 13, 3):
        ry, rz = road_y(x), road_z(x)
        props.cyl((x, ry - 2.30, rz + 0.45), 0.11, 0.09, 1.0, iron_col, segs=6)

    # Rocky volcanic ember vents (sculpted dark basalt craters with glowing molten cores!)
    for ex, ey, es in [(3.8, road_y(3.8) - 4.8, 1.1), (8.2, road_y(8.2) + 4.8, 1.25), (11.0, road_y(11.0) - 5.0, 1.35)]:
        ez = terrain_z(ex, ey)
        add_rock(props, (ex - 0.5, ey, ez), es * 0.9, iron_col, rng)
        add_rock(props, (ex + 0.6, ey + 0.3, ez), es * 0.8, iron_col, rng)
        glow.ico((ex, ey, ez + 0.22), (es * 0.95, es * 0.55, 0.20), ember_a, subdiv=1)
        add_point_light(scene, (ex, ey, ez + 1.0), 80.0, (1.0, 0.55, 0.20), radius=1.5)

    # LEFT LANDMARK: Frosted purple-bannered Buried Pass arch
    lx, ly, lz = -16.8, road_y(-16.8), road_z(-16.8)
    lyaw = math.atan2((road_y(lx + 0.4) - road_y(lx - 0.4)) / 0.8, 1.0) + pi * 0.5
    add_stone_arch(props, (lx, ly, lz), lyaw, span=5.0, height=4.9, thickness=1.12, stone_a=slate_col, stone_b=hex_lin("9c98b0"), rng=rng)
    props.ico((lx, ly, lz + 5.05), (2.0, 0.88, 0.38), snow_col, subdiv=1)
    add_banner(props, (lx + 2.4, ly + 2.8, terrain_z(lx + 2.4, ly + 2.8)), 3.9, iron_col, purple_banner, yaw=-0.2, trim_col=gold_trim)
    add_banner(props, (lx + 2.4, ly - 2.9, terrain_z(lx + 2.4, ly - 2.9)), 3.8, iron_col, purple_banner, yaw=0.2, trim_col=gold_trim)
    for rxp, ryp, sc in [(-13.5, ly - 5.2, 1.2), (-19.2, ly + 5.4, 1.35), (-8.5, road_y(-8.5) + 5.2, 1.1)]:
        add_rock(props, (rxp, ryp, terrain_z(rxp, ryp)), sc, slate_col, rng)

    # RIGHT LANDMARK: Terracotta brick ramparts, foundry arch, glowing kiln chimneys & rising smoke puffs!
    rx, ry, rz = 16.0, road_y(16.0), road_z(16.0)
    ryaw = math.atan2((road_y(rx + 0.4) - road_y(rx - 0.4)) / 0.8, 1.0) + pi * 0.5
    add_stone_arch(props, (rx, ry, rz), ryaw, span=5.0, height=5.0, thickness=1.2, stone_a=brick_a, stone_b=brick_b, rng=rng)
    add_stone_wall(props, (rx - 0.8, ry + 3.3), (rx + 5.5, ry + 9.2), terrain_z, 2.7, 1.2, brick_a, brick_b, rng)
    add_stone_wall(props, (rx + 0.8, ry - 3.2), (rx + 5.2, ry - 8.8), terrain_z, 2.4, 1.15, brick_a, brick_b, rng)

    for kx, ky, kr, kh in [(rx + 4.2, ry + 4.0, 2.1, 8.8), (rx + 5.0, ry - 3.4, 1.8, 7.4), (rx + 1.4, ry + 6.8, 1.6, 6.4)]:
        kz = terrain_z(kx, ky)
        props.cyl((kx, ky, kz + kh * 0.25), kr * 1.15, kr * 0.90, kh * 0.5, brick_a, segs=8)
        props.cyl((kx, ky, kz + kh * 0.72), kr * 0.70, kr * 0.50, kh * 0.55, brick_b, segs=8)
        props.cyl((kx, ky, kz + kh + 0.1), kr * 0.60, kr * 0.60, 0.36, iron_col, segs=8)
        glow.box((kx - kr * 0.78, ky - kr * 0.45, kz + 1.2), (0.85, 0.85, 1.3), ember_b, rot=(0.0, 0.0, 0.45))
        glow.cyl((kx, ky, kz + kh + 0.20), kr * 0.40, kr * 0.40, 0.22, ember_a, segs=8)
        add_point_light(scene, (kx - kr * 1.3, ky - kr * 0.8, kz + 2.2), 180.0, (1.0, 0.68, 0.28), radius=2.0)
        # Soft painted smoke puffs drifting upward
        for p_i in range(3):
            props.ico((kx + p_i * 0.65, ky + p_i * 0.4, kz + kh + 1.0 + p_i * 1.1), (0.75 + p_i * 0.32, 0.65 + p_i * 0.28, 0.52 + p_i * 0.18), smoke_col, subdiv=1)

    for bx_p, by_p in [(rx - 2.5, ry + 2.7), (rx - 2.5, ry - 2.7)]:
        bz_p = terrain_z(bx_p, by_p)
        props.cyl((bx_p, by_p, bz_p + 0.62), 0.44, 0.58, 1.25, iron_col, segs=6)
        glow.ico((bx_p, by_p, bz_p + 1.32), (0.46, 0.46, 0.36), ember_b, subdiv=1)
        add_point_light(scene, (bx_p, by_p, bz_p + 2.0), 120.0, (1.0, 0.72, 0.32), radius=1.5)

    for rxp, ryp, sc in [(3.5, road_y(3.5) + 5.8, 1.3), (8.2, road_y(8.2) - 5.4, 1.2), (11.8, ry + 5.2, 1.05)]:
        add_rock(props, (rxp, ryp, terrain_z(rxp, ryp)), sc, basalt_a, rng)

    props.finalize(scene)
    glow.finalize(scene)

    cam = setup_camera_and_lighting(scene, {
        "name": "Ashforge",
        "eye": (0.0, -34.0, 24.0),
        "look": (0.0, 5.5, 3.0),
        "fov": 38.0,
        "sun_energy": 3.0,
        "sun_color": (1.0, 0.87, 0.68),
        "sun_rot": (46, -12, -52),
        "fill_energy": 0.84,
        "fill_color": (0.94, 0.80, 0.96),
        "sky_color": "dec0b8",
        "sky_energy": 0.98,
        "haze_color": "edd0c2",
        "mist_start": 34.0,
        "mist_depth": 95.0,
        "mist_amount": 0.68,
        "exposure": 0.22,
    })

    pts = [(x, road_y(x), road_z(x) + 0.12) for x in [(-15.5 + i * 31.0 / 11.0) for i in range(12)]]
    return cam, pts


def build_fenlight(scene):
    """5. Ashforge -> Fenlight: Smoldering terracotta forge arch -> descending mossy stone causeway into luminous dusk indigo -> glowing yellow paper lanterns over dark marsh boardwalks."""
    rng = random.Random(505)
    props = PaintedBatch("FL_Props")
    glow = PaintedBatch("FL_Glow", emission=2.6)

    brick_a, brick_b = hex_lin("a8523e"), hex_lin("7d3a30")
    moss_stone_a, moss_stone_b = hex_lin("73878a"), hex_lin("556778")
    marsh_moss = hex_lin("4b6b69")
    indigo_earth = hex_lin("434a78")
    board_a, board_b = hex_lin("6e5d73"), hex_lin("524559")
    reed_col = hex_lin("3f6669")
    lantern_yellow = hex_lin("ffe67a")
    ember_orange = hex_lin("ff903d")
    water_reflect = hex_lin("ffda73")

    def road_y(x):
        return -2.4 + 0.14 * x + 1.9 * sin(x * 0.14 - 0.3)

    def road_z(x):
        t = smoothstep(-20.0, 10.0, x)
        return 3.1 * (1.0 - t) + 0.72 * t

    def terrain_z(x, y):
        ry = road_y(x)
        d = abs(y - ry)
        rz = road_z(x)
        # Organic rounded forge headland on left!
        dist_left = math.hypot((x + 19.5) * 0.78, (y + 2.0) * 0.85) + 1.8 * fbm2(x * 0.16, y * 0.16, 31)
        left_bank = 1.0 - smoothstep(7.5, 14.0, dist_left)
        causeway = (1.0 - smoothstep(2.0, 3.6, d)) * smoothstep(5.5, -2.5, x)
        lagoon = -1.2 + 0.25 * fbm2(x * 0.15, y * 0.15, 32)
        bank_h = rz + 0.8 * fbm2(x * 0.18, y * 0.18, 33)
        z = max(lagoon, bank_h * left_bank + lagoon * (1.0 - left_bank))
        z = max(z, rz * causeway + lagoon * (1.0 - causeway))
        for ix, iy, ir in [(9.5, ry + 5.6, 3.8), (16.5, ry - 5.4, 4.0), (21.5, ry + 4.8, 4.4)]:
            dist = math.hypot(x - ix, y - iy)
            if dist < ir:
                z = max(z, 0.52 * (1.0 - dist / ir))
        if d < 2.2 and x < 3.5:
            blend = 1.0 - smoothstep(1.4, 2.2, d)
            z = z * (1.0 - blend) + rz * blend
        return z

    def terrain_col(x, y, z):
        ry = road_y(x)
        d = abs(y - ry)
        t_dusk = smoothstep(-10.0, 6.0, x)
        if d < 2.05 and x < 3.5:
            return lerp_col(moss_stone_a, moss_stone_b, t_dusk)
        left_c = lerp_col(brick_b, marsh_moss, smoothstep(-14.0, -4.0, x))
        return lerp_col(left_c, indigo_earth, t_dusk)

    build_terrain_mesh("FL_Terrain", scene, (-36, 36), (-22, 26), 120, 80, terrain_z, terrain_col, smooth=True)

    # Luminous dusk-indigo mirror marsh lagoon stretching to misty violet horizon
    bpy.ops.mesh.primitive_plane_add(size=520.0, location=(0.0, 80.0, 0.08))
    lagoon = bpy.context.object
    lagoon.data.materials.append(make_solid_material("FL_Lagoon", "3b4482", emission=0.42))

    # Distant misty dusk islands on horizon
    add_distant_mountains(props, 46.0, -2.5, hex_lin("5a5c94"), hex_lin("7170ab"), None, rng, count=6)

    add_road_paving_stones(props, road_y, road_z, -19.0, 2.2, 3.2, moss_stone_a, moss_stone_b, rng, step=1.4)

    # Weathered marsh boardwalk planks & pilings (x = 2.0..22.0)
    x = 2.0
    while x <= 22.0:
        ry, rz = road_y(x), road_z(x)
        yaw = math.atan2((road_y(x + 0.3) - road_y(x - 0.3)) / 0.6, 1.0)
        props.box((x, ry, rz), (0.68, 3.6, 0.16), jitter_col(lerp_col(board_a, board_b, rng.random()), rng, 0.03), rot=(0.0, 0.0, yaw))
        if int(x * 10) % 28 < 8:
            for side in (-1.75, 1.75):
                nx, ny = -sin(yaw) * side, cos(yaw) * side
                props.cyl((x + nx, ry + ny, rz - 0.4), 0.14, 0.12, 1.5, board_b, segs=6)
        x += 0.78

    # LEFT LANDMARK: Smoldering terracotta forge arch with warm glowing ember braziers
    lx, ly, lz = -16.8, road_y(-16.8), road_z(-16.8)
    lyaw = math.atan2((road_y(lx + 0.4) - road_y(lx - 0.4)) / 0.8, 1.0) + pi * 0.5
    add_stone_arch(props, (lx, ly, lz), lyaw, span=5.0, height=4.9, thickness=1.18, stone_a=brick_a, stone_b=brick_b, rng=rng)
    add_stone_wall(props, (lx - 1.0, ly + 3.3), (lx - 4.5, ly + 8.5), terrain_z, 2.1, 1.0, brick_a, brick_b, rng, broken_end=True)
    for bx_p, by_p in [(lx + 2.3, ly + 2.7), (lx + 2.3, ly - 2.7)]:
        bz_p = terrain_z(bx_p, by_p)
        props.cyl((bx_p, by_p, bz_p + 0.55), 0.38, 0.52, 1.1, board_b, segs=6)
        glow.ico((bx_p, by_p, bz_p + 1.18), (0.44, 0.44, 0.34), ember_orange, subdiv=1)
        add_point_light(scene, (bx_p, by_p, bz_p + 2.0), 150.0, (1.0, 0.62, 0.25), radius=1.8)

    # RIGHT LANDMARK: Fenlight boardwalk arch, warm glowing pavilions & yellow paper lanterns!
    rx, ry, rz = 16.2, road_y(16.2), road_z(16.2)
    ryaw = math.atan2((road_y(rx + 0.4) - road_y(rx - 0.4)) / 0.8, 1.0) + pi * 0.5
    add_stone_arch(props, (rx, ry, rz), ryaw, span=5.0, height=4.8, thickness=0.95, stone_a=board_a, stone_b=moss_stone_b, rng=rng)

    for tx, ty, tw, td in [(19.0, ry + 5.0, 5.0, 4.2), (18.5, ry - 4.8, 4.6, 3.8)]:
        props.box((tx, ty, 0.72), (tw, td, 0.24), board_a)
        props.box((tx, ty, 2.25), (tw * 0.72, td * 0.72, 2.7), indigo_earth)
        props.cyl((tx, ty, 4.3), tw * 0.56, 0.12, 1.85, board_b, segs=4, rot=(0.0, 0.0, pi * 0.25))
        glow.box((tx - tw * 0.37, ty - 0.2, 2.05), (0.16, 1.25, 1.05), lantern_yellow)
        add_point_light(scene, (tx - tw * 0.65, ty - 0.4, 2.3), 180.0, (1.0, 0.86, 0.45), radius=2.2)

    for lx_p, ly_p, yw in [
        (3.2, road_y(3.2) + 2.2, -1.4), (7.2, road_y(7.2) - 2.2, 1.4),
        (11.0, road_y(11.0) + 2.2, -1.4), (14.2, ry - 2.2, 1.4),
        (14.3, ry + 2.3, -1.4), (19.0, ry + 2.3, -1.2), (19.6, ry - 2.2, 1.2),
        (9.5, road_y(9.5) + 5.5, -0.8), (14.5, ry - 5.2, 0.8),
    ]:
        add_lantern(props, glow, scene, (lx_p, ly_p, 0.72), 2.9, board_b, lantern_yellow, yaw=yw, light_energy=135.0)
        glow.ico((lx_p + cos(yw) * 0.6, ly_p + sin(yw) * 0.6, 0.12), (0.68, 0.42, 0.03), water_reflect, subdiv=1)

    # Floating paper water-lanterns drifting on the dark indigo lagoon!
    for wl_x, wl_y in [(-1.5, -8.0), (2.8, 5.2), (6.4, -7.4), (11.8, -8.5), (12.8, 7.6), (4.5, 8.8)]:
        glow.box((wl_x, wl_y, 0.28), (0.45, 0.45, 0.36), lantern_yellow)
        glow.ico((wl_x, wl_y, 0.11), (0.72, 0.52, 0.03), water_reflect, subdiv=1)

    for _ in range(24):
        px, py = rng.uniform(-3.0, 22.0), rng.uniform(-11.0, 11.0)
        if abs(py - road_y(px)) > 3.0:
            props.cyl((px, py, 0.13), rng.uniform(0.35, 0.65), rng.uniform(0.35, 0.65), 0.05, reed_col, segs=7)
    for rxp, ryp in [(6.0, road_y(6.0) + 4.4), (12.0, road_y(12.0) - 4.6), (16.0, ry + 5.2)]:
        for _ in range(5):
            props.cyl((rxp + rng.uniform(-0.8, 0.8), ryp + rng.uniform(-0.8, 0.8), 1.05), 0.07, 0.02, 2.1, reed_col, segs=5, rot=(rng.uniform(-0.15, 0.15), rng.uniform(-0.15, 0.15), 0.0))

    props.finalize(scene)
    glow.finalize(scene)

    cam = setup_camera_and_lighting(scene, {
        "name": "Fenlight",
        "eye": (0.0, -34.0, 22.0),
        "look": (0.0, 5.5, 1.5),
        "fov": 38.0,
        "sun_energy": 2.45,
        "sun_color": (0.86, 0.85, 1.0),
        "sun_rot": (44, -6, -40),
        "fill_energy": 1.15,
        "fill_color": (0.70, 0.76, 1.0),
        "sky_color": "8a88c4",
        "sky_energy": 1.05,
        "haze_color": "a49fd8",
        "mist_start": 32.0,
        "mist_depth": 90.0,
        "mist_amount": 0.68,
        "exposure": 0.30,
    })

    pts = [(x, road_y(x), road_z(x) + 0.12) for x in [(-15.5 + i * 31.0 / 11.0) for i in range(12)]]
    return cam, pts


def build_greenwood(scene):
    """6. Fenlight -> Greenwood: Indigo lantern-lit marsh arch -> rising sunlit mossy cedar road with ferns -> turning wooden waterwheel, continuous waterfall & tall cedar grove."""
    rng = random.Random(606)
    props = PaintedBatch("GW_Props")
    glow = PaintedBatch("GW_Glow", emission=1.75)

    indigo_moss = hex_lin("536180")
    forest_grass_a, forest_grass_b = hex_lin("79a653"), hex_lin("9ec466")
    moss_road_a, moss_road_b = hex_lin("ba9e77"), hex_lin("a18661")
    stone_a, stone_b = hex_lin("94998f"), hex_lin("788076")
    wood_a, wood_b = hex_lin("825738"), hex_lin("5c3d27")
    cedar_a, cedar_b = hex_lin("356e45"), hex_lin("559455")
    fern_a, fern_b = hex_lin("63ab54"), hex_lin("8dcf67")
    water_a, foam_col = hex_lin("59c4c9"), hex_lin("e8faf8")
    lantern_yellow = hex_lin("ffe475")

    def road_y(x):
        return -2.4 + 0.14 * x + 1.9 * sin(x * 0.14 + 0.3)

    def road_z(x):
        t = smoothstep(-20.0, 20.0, x)
        return 1.15 + 3.2 * t + 0.30 * sin(x * 0.16)

    def terrain_z(x, y):
        ry = road_y(x)
        d = abs(y - ry)
        rz = road_z(x)
        cliff = smoothstep(8.0, 17.5, x) * smoothstep(2.0, 10.5, y) * 5.6
        marsh = smoothstep(-8.0, -18.0, x) * smoothstep(0.5, -7.5, y) * 1.5
        pond = math.exp(-((x - 16.0) ** 2 + (y - (road_y(16.0) - 4.8)) ** 2) / 14.0) * 1.8
        z = rz + cliff - marsh - pond + 0.62 * fbm2(x * 0.16, y * 0.16, 41)
        if d < 2.5:
            blend = 1.0 - smoothstep(1.5, 2.5, d)
            z = z * (1.0 - blend) + rz * blend
        return z

    def terrain_col(x, y, z):
        ry = road_y(x)
        d = abs(y - ry)
        t_sun = smoothstep(-12.0, 5.0, x)
        if d < 2.05:
            return lerp_col(moss_road_a, moss_road_b, 0.5 + 0.35 * sin(x * 0.65))
        sunlit = lerp_col(forest_grass_a, forest_grass_b, 0.5 + 0.5 * fbm2(x * 0.24, y * 0.24, 42))
        if z > 5.8:
            return lerp_col(stone_a, sunlit, 0.42)
        return lerp_col(indigo_moss, sunlit, t_sun)

    build_terrain_mesh("GW_Terrain", scene, (-36, 36), (-22, 26), 120, 80, terrain_z, terrain_col, smooth=True)

    # Forest stream & left marsh water plane
    bpy.ops.mesh.primitive_plane_add(size=520.0, location=(0.0, 80.0, 0.35))
    water_plane = bpy.context.object
    water_plane.data.materials.append(make_solid_material("GW_Water", "4aa0a8"))

    # Sunlit misty distant cedar hills across the horizon!
    add_distant_mountains(props, 36.0, 1.5, hex_lin("6e9670"), hex_lin("8ab084"), None, rng, count=8)

    add_road_paving_stones(props, road_y, road_z, -18.5, 18.5, 3.2, moss_road_a, moss_road_b, rng, step=1.45)

    # LEFT LANDMARK: Indigo lantern-lit Fenlight marsh arch with warm lantern lights
    lx, ly, lz = -16.8, road_y(-16.8), road_z(-16.8)
    lyaw = math.atan2((road_y(lx + 0.4) - road_y(lx - 0.4)) / 0.8, 1.0) + pi * 0.5
    add_stone_arch(props, (lx, ly, lz), lyaw, span=5.0, height=4.8, thickness=1.05, stone_a=hex_lin("5c6282"), stone_b=hex_lin("484d6b"), rng=rng)
    add_lantern(props, glow, scene, (lx + 2.4, ly + 2.6, terrain_z(lx + 2.4, ly + 2.6)), 2.9, wood_b, lantern_yellow, yaw=-1.2, light_energy=115.0)
    add_lantern(props, glow, scene, (lx + 2.4, ly - 2.6, terrain_z(lx + 2.4, ly - 2.6)), 2.8, wood_b, lantern_yellow, yaw=1.2, light_energy=115.0)

    # RIGHT LANDMARK: Turning wooden waterwheel, continuous sparkling waterfall & tall cedar grove!
    rx, ry, rz = 16.0, road_y(16.0), road_z(16.0)
    mx, my = rx + 1.8, ry + 4.8
    mz = terrain_z(mx, my)
    props.box((mx, my, mz + 1.55), (4.6, 3.6, 3.1), wood_a)
    props.cyl((mx, my, mz + 4.0), 3.3, 0.15, 2.2, hex_lin("4f7546"), segs=4, rot=(0.0, 0.0, pi * 0.25))
    # Turning wooden waterwheel on front face of mill lodge
    wx, wy, wz = mx - 0.2, my - 2.1, mz + 1.45
    props.cyl((wx, wy, wz), 0.36, 0.36, 0.92, wood_b, segs=8, rot=(pi * 0.5, 0.0, 0.0))
    for i in range(12):
        ang = i * (2 * pi / 12)
        px = wx + cos(ang) * 1.95
        pz = wz + sin(ang) * 1.95
        props.box((px, wy, pz), (0.60, 0.72, 0.24), wood_b, rot=(0.0, -ang, 0.0))
        if i % 2 == 0:
            props.box((wx + cos(ang) * 0.95, wy, wz + sin(ang) * 0.95), (1.92, 0.16, 0.16), wood_a, rot=(0.0, -ang, 0.0))

    # Continuous cascading turquoise waterfall ribbon + layered white foam clouds!
    fx, fy = rx + 5.2, ry + 7.4
    for step_i in range(14):
        t = step_i / 13.0
        wy_f = fy - t * 6.8
        wz_f = 9.0 - t * 5.8
        glow.box((fx - t * 0.9, wy_f, wz_f), (2.2 + t * 0.6, 0.95, 1.05), lerp_col(water_a, foam_col, 0.30 + 0.15 * sin(step_i * 1.7)), rot=(0.62, 0.0, -0.18))
    for ox, oy, oz, sc in [(4.2, 0.2, 3.1, 1.5), (3.4, -1.0, 2.8, 1.8), (5.0, -0.6, 2.9, 1.4)]:
        glow.ico((rx + ox, ry + oy, oz), (sc, sc * 0.85, 0.45), foam_col, subdiv=1)
    glow.ico((rx + 2.2, ry - 4.0, 2.4), (3.8, 2.6, 0.18), water_a, subdiv=1)

    for cx, cy, sc in [
        (-8.5, road_y(-8.5) + 6.2, 0.92), (-3.5, road_y(-3.5) + 6.6, 1.04),
        (2.5, road_y(2.5) + 6.0, 1.14), (7.5, road_y(7.5) + 6.5, 1.24),
        (11.2, road_y(11.2) + 7.2, 1.30), (20.8, ry + 6.4, 1.38),
        (21.2, ry - 1.5, 1.25), (19.0, ry - 6.6, 1.10),
        (6.8, road_y(6.8) - 6.0, 1.02), (-2.2, road_y(-2.2) - 6.2, 0.94),
    ]:
        add_cedar_tree(props, (cx, cy, terrain_z(cx, cy)), sc, wood_b, cedar_a, cedar_b, rng)

    for fx_p in range(-12, 14, 3):
        ry = road_y(fx_p)
        for side in (-1, 1):
            py = ry + side * rng.uniform(2.8, 4.5)
            add_fern_tuft(props, (fx_p + rng.uniform(-0.7, 0.7), py, terrain_z(fx_p, py)), rng.uniform(0.85, 1.25), fern_a, fern_b, rng)
    for rxp, ryp, sc in [(-11.5, -7.6, 1.05), (-4.0, 5.2, 1.0), (4.5, -5.2, 1.15), (11.5, -4.4, 1.1)]:
        add_rock(props, (rxp, ryp, terrain_z(rxp, ryp)), sc, stone_a, rng)

    props.finalize(scene)
    glow.finalize(scene)

    cam = setup_camera_and_lighting(scene, {
        "name": "Greenwood",
        "eye": (0.0, -34.0, 23.0),
        "look": (0.0, 5.5, 2.4),
        "fov": 38.0,
        "sun_energy": 3.1,
        "sun_color": (1.0, 0.94, 0.78),
        "sun_rot": (45, -10, -48),
        "fill_energy": 0.85,
        "fill_color": (0.84, 0.95, 0.86),
        "sky_color": "cfe3d0",
        "sky_energy": 0.98,
        "haze_color": "e1edd9",
        "mist_start": 34.0,
        "mist_depth": 95.0,
        "mist_amount": 0.66,
        "exposure": 0.16,
    })

    pts = [(x, road_y(x), road_z(x) + 0.12) for x in [(-15.5 + i * 31.0 / 11.0) for i in range(12)]]
    return cam, pts


# ---------------------------------------------------------------------------
# Entry Point
# ---------------------------------------------------------------------------

BUILDERS = [
    ("SaltPans", build_saltpans),
    ("Highmarch", build_highmarch),
    ("BuriedPass", build_buriedpass),
    ("Ashforge", build_ashforge),
    ("Fenlight", build_fenlight),
    ("Greenwood", build_greenwood),
]


def main():
    targets = [(name, fn) for name, fn in BUILDERS if not ONLY or name in ONLY]
    for name, builder in targets:
        scene = reset_scene()
        cam, road_pts = builder(scene)
        out_dir = TRAVEL_OUT / name
        out_dir.mkdir(parents=True, exist_ok=True)
        png_path = out_dir / "road.png"
        json_path = out_dir / "road.json"

        scene.render.filepath = str(png_path)
        bpy.ops.render.render(write_still=True)

        path = project_road_path(scene, cam, road_pts, z_start=0.088, z_end=0.078)
        json_path.write_text(json.dumps({"path": path}, indent=1), encoding="utf-8")

        xs = [p["x"] for p in path]
        ys = [p["y"] for p in path]
        zs = [p["z"] for p in path]
        print(f"[ConnectingRoads] {name}: rendered {png_path.name} | {len(path)} pts | x=[{min(xs):.3f}..{max(xs):.3f}] y=[{min(ys):.3f}..{max(ys):.3f}] z=[{min(zs):.3f}..{max(zs):.3f}]")


if __name__ == "__main__":
    main()
