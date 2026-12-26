"""The broken crown: nine pieces, one for every boss, each a different part of the same crown.

  blender -b --python-exit-code 1 -P build.py                    Crown.fbx, Crown.json and pictures/
  blender -b --python-exit-code 1 -P build.py -- test <folder>   small pictures only, to look at

An open crown, so that all of it is seen from the front. Its pieces come back from both ends and the last one, the
tallest, closes it in the middle: SEATS says where the piece of each boss sits, counted from the left. The spire of a
piece remembers who kept it. Neighbours share their broken edge, so two of them fit and no others do.

Crown.fbx holds the objects Piece_1 to Piece_9, each around its own middle, facing the eye. pictures/piece_n.png are
drawn in one frame, so that laid over each other they make the crown; line_n.png is the empty place of a piece in white.
"""
import json
import math
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector as V, noise
from mathutils.geometry import delaunay_2d_cdt

ROOT = Path(__file__).resolve().parent
TEST = Path(sys.argv[sys.argv.index("test") + 1]) if "test" in sys.argv else None
SEATS = (0, 8, 1, 7, 2, 6, 3, 5, 4)          # of the pieces 1 to 9
TALL = (.42, .48, .54, .62, .90, .62, .54, .48, .42)
ARC, RADIUS = math.radians(19.5), .74        # of one piece; of the band
WIDE = ARC * RADIUS                          # along the band
BAND, THICK = .165, .038
FRAME = (1024, 640) if not TEST else (512, 320)


def lin(h):
    return V(((int(h[i:i + 2], 16) / 255 + .055) / 1.055) ** 2.4 if int(h[i:i + 2], 16) > 10 else int(h[i:i + 2], 16) / 255 / 12.92 for i in (0, 2, 4))

GOLD, LIT, OLD, RED, BREAK = lin("d79b3c"), lin("f6cf7c"), lin("9a5f2c"), lin("7c2f3a"), lin("fff0bd")


def curve(points, steps=7):
    """A smooth closed outline; a point given twice keeps its corner."""
    p = [np.array(q, float) for q in points]
    n, out = len(p), []
    for i in range(n):
        a, b, c, d = p[i - 1], p[i], p[(i + 1) % n], p[(i + 2) % n]
        if np.allclose(b, c):
            continue
        t0, t1 = 0, max(1e-3, np.linalg.norm(b - a) ** .5)
        t2 = t1 + max(1e-3, np.linalg.norm(c - b) ** .5)
        t3 = t2 + max(1e-3, np.linalg.norm(d - c) ** .5)
        for t in np.linspace(t1, t2, steps, endpoint=False):
            a1, a2, a3 = (t1 - t) / t1 * a + t / t1 * b, (t2 - t) / (t2 - t1) * b + (t - t1) / (t2 - t1) * c, (t3 - t) / (t3 - t2) * c + (t - t2) / (t3 - t2) * d
            b1, b2 = (t2 - t) / t2 * a1 + t / t2 * a2, (t3 - t) / (t3 - t1) * a2 + (t - t1) / (t3 - t1) * a3
            out.append(tuple((t2 - t) / (t2 - t1) * b1 + (t - t1) / (t2 - t1) * b2))
    return out


# ---- the spires: from the left foot to the right one, x -1 to 1 across the piece, y 0 to 1 up to the tip ---------------------
HARE = [(-.80, 0), (-.80, 0), (-.74, .20), (-.86, .52), (-.80, .82), (-.62, 1.), (-.62, 1.), (-.40, .80), (-.30, .52), (-.12, .30), (-.12, .30), (.10, .50), (.22, .76), (.50, .92), (.50, .92), (.60, .66), (.52, .36), (.62, .14), (.74, 0), (.74, 0)]
GUARD = [(-.82, 0), (-.82, 0), (-.72, .16), (-.44, .24), (-.44, .24), (-.40, .60), (-.36, .80), (-.36, .80), (.02, 1.), (.02, 1.), (.12, .90), (.12, .90), (.34, .82), (.34, .82), (.40, .56), (.44, .24), (.44, .24), (.72, .16), (.82, 0), (.82, 0)]
RAY = [(-.84, 0), (-.84, 0), (-.80, .22), (-.56, .46), (-.16, .70), (.52, 1.), (.52, 1.), (.40, .76), (.34, .60), (.34, .60), (.78, .66), (.78, .66), (.58, .42), (.56, .24), (.80, 0), (.80, 0)]
STAG = [(-.80, 0), (-.80, 0), (-.60, .16), (-.52, .34), (-.86, .56), (-.86, .56), (-.44, .52), (-.40, .72), (-.66, .92), (-.66, .92), (-.22, .80), (-.04, 1.), (-.04, 1.), (.06, .78), (.22, .60), (.62, .70), (.62, .70), (.36, .44), (.42, .20), (.78, 0), (.78, 0)]
RAM = [(-.84, 0), (-.84, 0), (-.84, .30), (-.66, .66), (-.24, .92), (.22, .98), (.62, .80), (.76, .52), (.60, .30), (.32, .28), (.20, .42), (.20, .42), (.40, .46), (.44, .60), (.24, .72), (-.06, .66), (-.22, .44), (-.10, .20), (.30, .10), (.78, 0), (.78, 0)]
SCALES = [(-.84, 0), (-.84, 0), (-.92, .24), (-.62, .36), (-.62, .36), (-.72, .56), (-.42, .66), (-.42, .66), (-.42, .82), (0, 1.), (0, 1.), (.42, .82), (.42, .66), (.42, .66), (.72, .56), (.62, .36), (.62, .36), (.92, .24), (.84, 0), (.84, 0)]
HERON = [(-.80, 0), (-.80, 0), (-.66, .20), (-.70, .46), (-.58, .70), (-.30, .88), (.24, 1.), (.24, 1.), (.10, .84), (.16, .72), (.16, .72), (.46, .74), (.46, .74), (.34, .56), (.40, .46), (.40, .46), (.68, .46), (.68, .46), (.54, .24), (.78, 0), (.78, 0)]
HOUNDS = [(-.82, 0), (-.82, 0), (-.72, .22), (-.72, .56), (-.42, .86), (-.42, .86), (-.30, .60), (-.12, .42), (-.12, .42), (.02, .74), (.36, 1.), (.36, 1.), (.40, .74), (.60, .48), (.58, .20), (.82, 0), (.82, 0)]
KEEPER = [(-.92, 0), (-.92, 0), (-.80, .14), (-.94, .34), (-.94, .34), (-.66, .30), (-.52, .46), (-.44, .66), (-.16, .82), (0, 1.), (0, 1.), (.16, .82), (.44, .66), (.52, .46), (.66, .30), (.94, .34), (.94, .34), (.80, .14), (.92, 0), (.92, 0)]
SPIRES = (HARE, GUARD, RAY, STAG, RAM, SCALES, HERON, HOUNDS, KEEPER)
STONES = ((-.10, .16, .30), (0, .50, .32), (-.30, .28, .34), (-.08, .28, .32), (.30, .60, .0), (0, .56, .36), (-.12, .34, .36), (-.10, .20, .32), (0, .42, .62))   # x, y, size


def broken(k):
    """The break between two pieces, from the band's foot up: how far it runs aside (as a share of a piece)."""
    if k in (0, 9):
        return [(0, 0), (.06 if k else -.06, .34), (-.02, .66), (.03, 1)]
    r = np.random.default_rng(40 + k)
    return [(r.uniform(-.05, .05), 0), (r.uniform(.05, .13) * (-1) ** k, .27), (r.uniform(.03, .10) * (-1) ** (k + 1), .52), (r.uniform(.03, .10) * (-1) ** k, .76), (r.uniform(-.04, .04), 1)]


def bent(p, middle):
    """From the flat (along the band, outward, up) onto the crown, which opens a little upward. middle: the angle it lies around."""
    x, out, z = p
    lean = .16 * z + .30 * z * z
    a, r = middle + x / RADIUS, RADIUS + lean + out
    return V((math.sin(a) * r, -math.cos(a) * r, z))


def plate(bm, colour, outline, low, high, tint, edge, inset=.0, fine=.026, broke=()):
    """A flat piece of gold, cut as a blade is: from its rim it rises over the width of inset, and where it is narrower it ends in a ridge."""
    line = []
    for a, b in zip(outline, outline[1:] + outline[:1]):
        n = max(1, round(math.dist(a, b) / fine))
        line += [(a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n) for i in range(n)]
    if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(line, line[1:] + line[:1])) < 0:
        line.reverse()
    P = np.array(line)
    Q = np.roll(P, -1, 0)
    def depth(x, z):
        """How far inside the outline, below 0 outside."""
        d = Q - P
        t = np.clip(((x - P[:, 0]) * d[:, 0] + (z - P[:, 1]) * d[:, 1]) / np.maximum(1e-12, (d ** 2).sum(1)), 0, 1)
        far = np.hypot(x - P[:, 0] - d[:, 0] * t, z - P[:, 1] - d[:, 1] * t).min()
        cross = (P[:, 1] > z) != (Q[:, 1] > z)
        inside = np.count_nonzero(cross & (x < (Q[:, 0] - P[:, 0]) * (z - P[:, 1]) / np.where(cross, Q[:, 1] - P[:, 1], 1) + P[:, 0])) % 2
        return far if inside else -far
    more = []
    if inset:
        # Along the foot of the rise, and in the narrow places along the ridge.
        for i in range(len(P)):
            way = Q[i] - P[i - 1]
            nx, nz = -way[1], way[0]
            size = math.hypot(nx, nz) or 1
            for share in (1., .66, .33):
                q = (P[i][0] + nx / size * inset * share, P[i][1] + nz / size * inset * share)
                if depth(*q) >= inset * share * .97 and all(math.dist(q, m) > fine * .3 for m in more):
                    more.append(q)
                    break
    x0, x1, z0, z1 = P[:, 0].min(), P[:, 0].max(), P[:, 1].min(), P[:, 1].max()
    for i in range(1, int((x1 - x0) / fine) + 1):
        for j in range(1, int((z1 - z0) / fine) + 1):
            q = (x0 + i * fine, z0 + j * fine + (i % 2) * fine / 2)
            if depth(*q) > max(inset * 1.15, fine * .4):
                more.append(q)
    n = len(line)
    flat, _, faces, *_ = delaunay_2d_cdt([V(q) for q in line + more], [(i, (i + 1) % n) for i in range(n)], [], 2, 1e-6)
    part = bmesh.new()
    foot, top = [], []
    for q in flat:
        d = max(0, depth(q.x, q.y))
        up = (.42 + .58 * min(1, d / inset)) if inset else 1
        top.append(part.verts.new((q.x, low + (high - low) * up, q.y)))
        foot.append(part.verts.new((q.x, low, q.y)))
    sides = {}
    for f in faces:
        mid = sum((flat[i] for i in f), V((0, 0))) / 3
        if depth(mid.x, mid.y) <= 0:
            continue
        part.faces.new([top[i] for i in f][::-1])
        part.faces.new([foot[i] for i in f])
        for i, j in zip(f, f[1:] + f[:1]):
            sides[i, j] = sides.get((i, j), 0) + 1
    for i, j in sides:
        if (j, i) not in sides:
            part.faces.new((top[i], top[j], foot[j], foot[i]))
    for v in [v for v in part.verts if not v.link_faces]:
        part.verts.remove(v)
    bmesh.ops.recalc_face_normals(part, faces=part.faces[:])
    into(bm, colour, part, lambda p, n: (edge if n.y < .80 else tint) * (.90 + .16 * max(0, n.z) + noise.noise(p * 14) * .10) * (1.35 if any(abs(p.x - b) < .012 and p.z < BAND for b in broke) and abs(n.x) > .3 else 1))


def into(bm, colour, part, paint, slot=0):
    part.normal_update()
    new = {}
    for v in part.verts:
        new[v] = bm.verts.new(v.co)
    for f in part.faces:
        g = bm.faces.new([new[v] for v in f.verts])
        g.material_index = slot
        for loop in g.loops:
            c = paint(loop.vert.co, f.normal)
            loop[colour] = (*[max(0, min(1, x)) for x in c], 1)
    part.free()


def stone(bm, colour, x, z, r, out):
    """A cut stone, taller than wide, in a claw of old gold."""
    for grow, deep, tint, slot, n in ((1.28, .016, OLD, 0, 8), (1., .046, None, 1, 6)):
        part = bmesh.new()
        foot = [part.verts.new((x + math.cos(a) * r * grow * .78, out, z + math.sin(a) * r * grow)) for a in [math.tau * k / n + math.pi / 2 for k in range(n)]]
        mid = [part.verts.new((v.co.x + (x - v.co.x) * .18, out + deep * .55, v.co.z + (z - v.co.z) * .18)) for v in foot]
        top = [part.verts.new((v.co.x + (x - v.co.x) * .58, out + deep, v.co.z + (z - v.co.z) * .58)) for v in foot]
        for a, b in ((foot, mid), (mid, top)):
            for k in range(n):
                part.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
        part.faces.new(top)
        bmesh.ops.recalc_face_normals(part, faces=part.faces[:])
        part.normal_update()
        if part.faces[-1].normal.y < 0:
            for f in part.faces:
                f.normal_flip()
        into(bm, colour, part, lambda p, n: (tint or V((1, 1, 1))) * (.72 + .35 * max(0, n.z)), slot)


def piece(n):
    """Piece n (1 to 9) flat: along the band around its own middle, outward, up."""
    seat = SEATS[n - 1]
    bm = bmesh.new()
    colour = bm.loops.layers.float_color.new("Shade")
    half, tall = WIDE / 2, TALL[seat]
    left, right = ([(side * half + dx * WIDE, v * BAND) for dx, v in broken(seat + (side > 0))] for side in (-1, 1))
    spire = [(x * half * .97, BAND + y * tall) for x, y in curve(SPIRES[n - 1])]
    outline = left[:1] + right[:-1] + [right[-1]] + spire[::-1] + left[:0:-1]
    clean = [p for i, p in enumerate(outline) if math.dist(p, outline[i - 1]) > 2e-3]
    breaks = [p[0] for p in left + right]
    plate(bm, colour, clean, -THICK / 2, THICK / 2, GOLD, LIT, inset=.0135, broke=breaks)
    # The rib of the spire: the same shape, smaller and higher.
    cx, cz = np.mean([p[0] for p in spire]), BAND + tall * .30
    if n not in (5,):
        rib = [((x - cx) * .46 + cx, (z - BAND) * .72 + BAND + tall * .08) for x, z in spire]
        plate(bm, colour, [p for i, p in enumerate(rib) if math.dist(p, rib[i - 1]) > 1.5e-3], THICK / 2 - .004, THICK / 2 + .012, OLD * .8, GOLD, inset=.007, fine=.02)
    # Two rails and between them small studs.
    at = lambda edge, z: float(np.interp(z / BAND, [q[1] / BAND for q in edge], [q[0] for q in edge]))
    for z0, z1, grow in ((-.012, .034, .026), (BAND - .030, BAND + .010, .022)):
        zz = max(0, (z0 + z1) / 2)
        a, b = at(left, zz) + .002, at(right, zz) - .002
        plate(bm, colour, [(a, z0), (b, z0), (b, z1), (a, z1)], -THICK / 2 - grow * .7, THICK / 2 + grow, LIT, GOLD, inset=.009, broke=breaks)
    for k in range(3):
        x = (k - 1) * WIDE * .26
        stone_ = (x, BAND * .5, .019 if k != 1 else .026)
        stone(bm, colour, *stone_, THICK / 2) if k == 1 else plate(bm, colour, [(x + math.cos(a) * .017, BAND * .5 + math.sin(a) * .017) for a in [math.tau * j / 8 for j in range(8)]], THICK / 2 - .003, THICK / 2 + .013, LIT, GOLD, inset=.006)
    x, y, size = STONES[n - 1]
    if size:
        stone(bm, colour, x * half, BAND + y * tall, size * WIDE * .30, THICK / 2 + .004)
    return bm, seat


def material(name, colour):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    m.diffuse_color = (*colour, 1)
    return m


bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
gold, light = material("CR_painted", (1, 1, 1)), material("CR_light", lin("ffcf73"))
objects = {}
for n in range(1, 10):
    flat, seat = piece(n)
    middle = (seat - 4) * ARC
    for kind, around in (("Piece", 0.), ("Seat", middle)):
        bm = flat.copy()
        for v in bm.verts:
            v.co = bent(v.co, around)
        bm.normal_update()
        mesh = bpy.data.meshes.new(f"{kind}_{n}")
        bm.to_mesh(mesh)
        bm.free()
        mesh.materials.append(gold)
        mesh.materials.append(light)
        for f in mesh.polygons:
            f.use_smooth = False
        o = bpy.data.objects.new(f"{kind}_{n}", mesh)
        scene.collection.objects.link(o)
        objects[kind, n] = o
    flat.free()

# ---- light and ink, as on the pages ----------------------------------------------------------------------------------------
rgba = lambda c: (*c, 1)
nt = gold.node_tree
nt.nodes.clear()
new, link = nt.nodes.new, nt.links.new
out, glow, paint, diffuse, rgb, steps, mul = (new(k) for k in ("ShaderNodeOutputMaterial", "ShaderNodeEmission", "ShaderNodeVertexColor", "ShaderNodeBsdfDiffuse", "ShaderNodeShaderToRGB", "ShaderNodeValToRGB", "ShaderNodeMix"))
paint.layer_name = "Shade"
mul.data_type, mul.blend_type = "RGBA", "MULTIPLY"
mul.inputs[0].default_value = 1
r = steps.color_ramp
r.interpolation = "EASE"
r.elements[0].position, r.elements[0].color = .10, rgba(lin("7a5f8c"))
r.elements[1].position, r.elements[1].color = .60, rgba(V((1.25, 1.18, 1.05)))
for at_, c in ((.22, lin("9d7f94")), (.32, lin("f0ddc6"))):
    e = r.elements.new(at_)
    e.color = rgba(c)
link(diffuse.outputs[0], rgb.inputs[0]); link(rgb.outputs[0], steps.inputs[0]); link(steps.outputs[0], mul.inputs[6]); link(paint.outputs[0], mul.inputs[7]); link(mul.outputs[2], glow.inputs[0]); link(glow.outputs[0], out.inputs[0])
nt = light.node_tree
nt.nodes.clear()
new, link = nt.nodes.new, nt.links.new
out, glow, paint, ramp = (new(k) for k in ("ShaderNodeOutputMaterial", "ShaderNodeEmission", "ShaderNodeVertexColor", "ShaderNodeValToRGB"))
paint.layer_name = "Shade"
ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[0].color = .70, rgba(lin("ff9d3f"))
ramp.color_ramp.elements[1].position, ramp.color_ramp.elements[1].color = 1., rgba(lin("fff6d2"))
link(paint.outputs[0], ramp.inputs[0]); link(ramp.outputs[0], glow.inputs[0]); link(glow.outputs[0], out.inputs[0])
ink = material("Ink", lin("2a1620"))
ink.node_tree.nodes.clear()
e, end = ink.node_tree.nodes.new("ShaderNodeEmission"), ink.node_tree.nodes.new("ShaderNodeOutputMaterial")
e.inputs[0].default_value = rgba(lin("2a1620"))
ink.node_tree.links.new(e.outputs[0], end.inputs[0])
ink.use_backface_culling = ink.use_backface_culling_shadow = True


def shot(path, size, at, look, scale):
    cam.location, cam.data.ortho_scale = at, scale
    cam.rotation_euler = (look - at).to_track_quat("-Z", "Y").to_euler()
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def alone(*shown):
    for o in objects.values():
        o.hide_render = o not in shown


if not TEST:
    bpy.ops.object.select_all(action="DESELECT")
    for n in range(1, 10):
        o = objects["Piece", n]
        o.data.transform(Matrix.Translation((0, RADIUS + .05, -(BAND + TALL[SEATS[n - 1]]) / 2)))
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(ROOT / "Crown.fbx"), use_selection=True, object_types={"MESH"}, mesh_smooth_type="FACE", colors_type="LINEAR", bake_anim=False, axis_forward="-Z", axis_up="Y")

for o in objects.values():
    o.data.materials.append(ink)
    m = o.modifiers.new("Ink", "SOLIDIFY")
    m.thickness, m.offset, m.use_flip_normals, m.material_offset, m.use_rim = -.0055, -1, True, 2, False
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy, sun.data.angle = 3.4, math.radians(4)
sun.rotation_euler = V((.55, .72, -.75)).to_track_quat("-Z", "Y").to_euler()
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
cam.data.type = "ORTHO"
for o in (sun, cam):
    scene.collection.objects.link(o)
scene.camera = cam
scene.world = bpy.data.worlds.new("World")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.20, .19, .25, 1)
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.eevee.taa_render_samples = 24 if TEST else 64
scene.render.film_transparent, scene.render.dither_intensity = True, 0
scene.view_settings.view_transform = "Standard"
scene.render.image_settings.color_mode = "RGBA"

folder = TEST or ROOT / "pictures"
folder.mkdir(parents=True, exist_ok=True)
look = V((0, 0, .43))
eye = look + V((0, -6, 1.25))
if TEST:
    alone(*[objects["Seat", n] for n in range(1, 10)])
    shot(folder / "whole.png", (1024, 640), eye, look, 2.0)
    for n in range(1, 10):
        alone(objects["Piece", n])
        mid = V((0, -RADIUS, (BAND + TALL[SEATS[n - 1]]) / 2))
        shot(folder / f"alone_{n}.png", (256, 256), mid + V((-2, -5, 1.2)), mid, 1.12)
else:
    places = {}
    for n in range(1, 10):
        alone(objects["Seat", n])
        path = folder / f"piece_{n}.png"
        shot(path, FRAME, eye, look, 2.0)
        im = bpy.data.images.load(str(path))
        px = np.empty(FRAME[0] * FRAME[1] * 4, np.float32)
        im.pixels.foreach_get(px)
        a = px.reshape(FRAME[1], FRAME[0], 4)[..., 3]
        ys, xs = np.nonzero(a > .5)
        places[n] = [round(float(xs.mean() / FRAME[0]), 4), round(float(ys.mean() / FRAME[1]), 4)]
        # Its empty place: the edge of the piece, as a line of the brush.
        solid, wide = (a > .5).astype(np.float32), a
        for _ in range(3):
            wide = np.maximum.reduce([np.roll(wide, s, d) for s in (-1, 0, 1) for d in (0, 1)])
        thin = solid
        for _ in range(1):
            thin = np.minimum.reduce([np.roll(thin, s, d) for s in (-1, 0, 1) for d in (0, 1)])
        line = np.clip(wide - thin, 0, 1)
        for _ in range(2):
            line = (line * 2 + sum(np.roll(line, s, d) for s in (-1, 1) for d in (0, 1))) / 6
        drawn = bpy.data.images.new(f"line_{n}", *FRAME, alpha=True)
        buffer = np.ones((FRAME[1], FRAME[0], 4), np.float32)
        buffer[..., 3] = line
        drawn.pixels.foreach_set(buffer.ravel())
        drawn.filepath_raw, drawn.file_format = str(folder / f"line_{n}.png"), "PNG"
        drawn.save()
    (ROOT / "Crown.json").write_text(json.dumps({"seats": SEATS, "places": places}, indent=1))
print("CROWN", {n: len(objects["Piece", n].data.vertices) for n in range(1, 10)})
