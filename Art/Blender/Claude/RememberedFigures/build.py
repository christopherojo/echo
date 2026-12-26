"""The hooded one of the comics (StoryPages/Figures/Hood.blend) as the assassin of the memories (docs notes N157).

He has the Lantern Keeper's bones there; the takes of the opening (OpeningCast/Tutorial, Claude/LostBattle) are made for the
cast's 65. This stands him in the cast's rest pose, a head smaller, hangs him on its bones and gives him the blade that the takes
were drawn with, so that every contact stays where it is. Painted light and dark only: the memory's material gives the colours.

  FBX/Assassin.fbx   body, hood, cloak and the lamp on his chest in one mesh, the blade fixed to hand_r

Blender 4.2:  blender -b --factory-startup --python-exit-code 1 -P build.py -- [preview <folder>]
"""
import sys
from collections import defaultdict
from math import radians
from pathlib import Path

ROOT = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path.insert(0, str(ROOT.parent))

import bpy   # noqa: E402
from mathutils import Matrix, Vector as V   # noqa: E402
import toonkit as tk   # noqa: E402

HOOD = ROOT.parent / "StoryPages/Figures/Hood.blend"
CAST = ROOT.parents[1] / "OpeningCast/FBX/Assassin.fbx"
TAKES = ROOT.parents[1] / "OpeningCast/Tutorial/FBX/TutorialMemories.fbx"
BATTLE = ROOT.parent / "LostBattle/FBX/LostBattle.fbx"
PARTS = ("Hood_Body", "Hood_KindCloak", "Hood_Up", "Hood_Lamp")
SMALLER = .87
STILL = V((0, -.015, 0))
SHINES = ("HD_heart_warm",)

# ---- the cast's bones, and the blade --------------------------------------------------------------------------------
tk.start("RF", "ffffff", 157)
bpy.ops.import_scene.fbx(filepath=str(CAST))
rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
old = bpy.data.objects["Assassin"]
tk.know(rig)


def blade():
    """The loose pieces of the old model that the right hand holds: all but the hand."""
    me, at = old.data, old.matrix_world
    near = defaultdict(set)
    for e in me.edges:
        a, b = e.vertices
        near[a].add(b)
        near[b].add(a)
    held, seen = set(), set()
    for start in range(len(me.vertices)):
        if start in seen:
            continue
        piece, todo = {start}, [start]
        while todo:
            for n in near[todo.pop()] - piece:
                piece.add(n)
                todo.append(n)
        seen |= piece
        bones = {old.vertex_groups[g.group].name for i in piece for g in me.vertices[i].groups if g.weight > .01}
        ys = [(at @ me.vertices[i].co).y for i in piece]
        if bones == {"hand_r"} and (max(ys) > .15 or min(ys) < -.2):
            held |= piece
    keep = sorted(held)
    index = {v: i for i, v in enumerate(keep)}
    faces = [[index[v] for v in p.vertices] for p in me.polygons if all(v in index for v in p.vertices)]
    return [at @ me.vertices[v].co for v in keep], faces


steel, steel_faces = blade()
bpy.data.objects.remove(old)

# ---- the hooded one, bone by bone into their rest pose ----------------------------------------------------------------
with bpy.data.libraries.load(str(HOOD)) as (there, here):
    here.objects = [n for n in there.objects if n in PARTS or n == "Armature"]
his = next(o for o in here.objects if o.type == "ARMATURE")
FROM = {b.name: (b.head_local.copy(), b.tail_local.copy()) for b in his.data.bones}
TO = {"hips": "pelvis", "spine": "spine_01", "chest": "spine_03", "neck": "neck_01", "head": "Head"}
for s in "rl":
    TO.update({f"shoulder_{s}": f"clavicle_{s}", f"arm_{s}": f"upperarm_{s}", f"fore_{s}": f"lowerarm_{s}", f"hand_{s}": f"hand_{s}",
               f"leg_{s}": f"thigh_{s}", f"shin_{s}": f"calf_{s}", f"foot_{s}": f"foot_{s}", f"toe_{s}": f"ball_{s}"})
    TO.update({f"{f}_{s}": f"hand_{s}" for f in ("fing", "tip", "thumb")})


def shrink(p):
    return p * SMALLER + STILL


def along(name):
    """Turns one of his limbs into theirs: as long as theirs, as thick as his own."""
    a, b = FROM[name]
    c, d = tk.HEAD[TO[name]], tk.TAIL[TO[name]]
    way, wanted = (b - a).normalized(), (d - c).normalized()
    turn = way.rotation_difference(wanted).to_matrix()
    longer = SMALLER if name.startswith("hand") else (d - c).length / (b - a).length

    def move(p):
        v = p - a
        far = v.dot(way)
        return c + turn @ (way * far * longer + (v - way * far) * SMALLER)
    return move


LIMBS = {n: along(n) for n in TO if n.split("_")[0] in ("arm", "fore", "hand", "leg", "shin")}
for s in "rl":
    for f in ("fing", "tip", "thumb"):
        LIMBS[f"{f}_{s}"] = LIMBS[f"hand_{s}"]
    ankle = tk.HEAD[f"foot_{s}"] - FROM[f"foot_{s}"][0] * SMALLER
    ankle.z = 0
    LIMBS[f"foot_{s}"] = LIMBS[f"toe_{s}"] = lambda p, off=ankle: p * SMALLER + off


def convert(o):
    me = o.data
    names = {g.index: g.name for g in o.vertex_groups}
    shine = [m.name.split(".")[0] in SHINES for m in me.materials]
    paint = me.color_attributes["Shade"].data
    points, weights = [], []
    for v in me.vertices:
        total = sum(g.weight for g in v.groups) or 1
        place, share = V(), defaultdict(float)
        for g in v.groups:
            name, w = names[g.group], g.weight / total
            here_ = LIMBS[name](v.co) if name in LIMBS else shrink(v.co)
            place += here_ * w
            if name in TO:
                share[TO[name]] += w
            else:
                # The cloak has no bones of its own here: its hem goes with the hips and a little with each leg.
                for bone, part in tk.cloak(shrink(v.co)).items():
                    share[bone] += w * part
        points.append(place)
        weights.append(share)
    faces, shades = [], []
    for p in me.polygons:
        faces.append(list(p.vertices))
        for k in p.loop_indices:
            c = paint[k].color
            light = max(c[0], c[1], c[2])
            # He is painted nearly black. The memory's two tones need the whole way from dark to light.
            shades.append(1. if shine[p.material_index] else .1 + .82 * min(1, (light / .11) ** .5))
    return points, faces, shades, weights


def mesh(name, points, faces, shades, weights):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(p) for p in points], [], faces)
    layer = me.color_attributes.new("Shade", "FLOAT_COLOR", "CORNER")
    for d, s in zip(layer.data, shades):
        d.color = (s, s, s, 1)
    me.materials.append(tk._m["painted"])
    for p in me.polygons:
        p.use_smooth = True
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    for i, share in enumerate(weights):
        top = sorted(share.items(), key=lambda w: -w[1])[:4]
        whole = sum(w for _, w in top)
        for bone, w in top:
            (o.vertex_groups.get(bone) or o.vertex_groups.new(name=bone)).add([i], w / whole, "REPLACE")
    return o


def nape(points, weights):
    """His hood leaves room for a plait at the back, which he hides. A patch closes it, just inside the cloth round it."""
    back = [(p, w) for p, w in zip(points, weights) if p.y < -.05 and 1.36 < p.z < 1.64 and abs(p.x) < .13]
    across, up = 7, 7
    grid, bones = [], []
    for j in range(up):
        for i in range(across):
            x, z = -.082 + .164 * i / (across - 1), 1.4 + .2 * j / (up - 1)
            near = sorted(back, key=lambda q: (q[0].x - x) ** 2 + (q[0].z - z) ** 2)[:10]
            pull = [1 / (.0004 + (q[0].x - x) ** 2 + (q[0].z - z) ** 2) for q in near]
            grid.append(V((x, sum(q[0].y * k for q, k in zip(near, pull)) / sum(pull) + .004, z)))
            bones.append(near[0][1])
    faces = [[j * across + i, j * across + i + 1, (j + 1) * across + i + 1, (j + 1) * across + i] for j in range(up - 1) for i in range(across - 1)]
    return grid, faces, [.55] * (4 * len(faces)), bones


parts = {o.name: convert(o) for o in here.objects if o.type == "MESH"}
parts["Nape"] = nape(parts["Hood_Up"][0], parts["Hood_Up"][3])
pieces = [mesh(name + "_cast", *part) for name, part in parts.items()]
pieces.append(mesh("Blade", steel, steel_faces, [.95] * sum(len(f) for f in steel_faces), [{"hand_r": 1}] * len(steel)))
for o in list(here.objects):
    bpy.data.objects.remove(o)
body = tk.joined(pieces, "Assassin")
body.parent = rig
body.modifiers.new("Armature", "ARMATURE").object = rig
rig.name = rig.data.name = "Armature"
if rig.animation_data:
    rig.animation_data_clear()
tk.rest(rig)

(ROOT / "FBX").mkdir(exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
for o in (rig, body):
    o.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=str(ROOT / "FBX/Assassin.fbx"), use_selection=True, object_types={"ARMATURE", "MESH"}, apply_scale_options="FBX_SCALE_ALL",
                         add_leaf_bones=False, bake_anim=False, mesh_smooth_type="FACE", colors_type="LINEAR", use_armature_deform_only=False,
                         primary_bone_axis="Y", secondary_bone_axis="X")
print("REMEMBERED", len(body.data.vertices), "points", sum(len(p.vertices) - 2 for p in body.data.polygons), "tris, height", round(max(v.co.z for v in body.data.vertices), 3),
      "materials", len(body.data.materials))

if tk.PREVIEW:
    tk.PREVIEW.mkdir(parents=True, exist_ok=True)
    for path in (TAKES, BATTLE):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=str(path))
        for o in set(bpy.data.objects) - before:
            bpy.data.objects.remove(o)
    rig.animation_data_create()
    view = tk.Preview(rig, [body], line=.0045)
    # The two tones and the line of the game's material.
    nt = tk._m["painted"].node_tree
    nt.nodes.clear()
    attr, ramp, glow, end = (nt.nodes.new(n) for n in ("ShaderNodeVertexColor", "ShaderNodeValToRGB", "ShaderNodeEmission", "ShaderNodeOutputMaterial"))
    attr.layer_name = "Shade"
    ramp.color_ramp.interpolation = "EASE"
    ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[1].position = .14, 1.05
    ramp.color_ramp.elements[1].position = 1
    ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (.004, .003, .01, 1), (.073, .051, .214, 1)
    for a, b in ((attr.outputs[0], ramp.inputs[0]), (ramp.outputs[0], glow.inputs[0]), (glow.outputs[0], end.inputs[0])):
        nt.links.new(a, b)
    bpy.data.materials["Ink"].node_tree.nodes["Emission"].inputs[0].default_value = (.342, .214, .888, 1)
    view.lower_arms(48)
    for name, yaw in (("a_front", 0), ("b_side", 90), ("c_back", 180)):
        view.shot(name, yaw)
    view.shot("z_nape", 180, (0, 0, 1.45), .7, .3)
    for name, clip, frame, yaw in (("d_dodge9", "DodgeAssassin", 9, 40), ("e_dodge29", "DodgeAssassin", 29, 60), ("f_parry", "ParryAssassin", 18, 40), ("g_combo", "ComboAssassin", 38, 30),
                                   ("h_pursuit", "PursuitAssassin", 40, 70), ("i_battle", "LostBattleAssassin", 104, 40)):
        view.pose(clip, frame)
        hips = rig.pose.bones["pelvis"].matrix.translation
        view.shot(name, yaw, (hips.x, hips.y, .9), 2.8, .45)
