"""Finds the cloth a guard wears in their own colour (hood, cowl, cape, cloak) in EchoGuard.fbx and writes where its corners are, as shares of the
whole body's box, to cloak.json. InterfaceKitBuilder looks for them there in the imported model and gives that cloth a material of its own.

    blender -b -P cloak.py [-- picture.png]      with a picture: the guard in every colour of CloakColours, to look at
"""
import json, sys
from math import radians
from pathlib import Path
import bpy
from mathutils import Matrix, Vector as V

HERE = Path(__file__).resolve().parent
COLOURS = [(.95, .55, .2), (.2, .7, .85), (.80, .88, .25), (.95, .45, .66), (.45, .8, .36), (.84, .89, 1.), (.3, .46, 1.)]
STRENGTH = .72
# Every piece of cloth is a piece of its own in the model: how wide, and from where to where in height (m).
CLOTH = {"cloak": (.54, .43, 1.35), "hood": (.40, 1.37, 1.74), "cowl low": (.42, 1.23, 1.42), "cowl middle": (.38, 1.27, 1.45), "cowl high": (.28, 1.35, 1.47), "cape": (.66, 1.15, 1.38)}

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(HERE.parent / "EchoGuard" / "EchoGuard.fbx"))
body = bpy.data.objects["EchoGuard"]
mesh, place = body.data, body.matrix_world
at = [place @ v.co for v in mesh.vertices]
root = list(range(len(at)))
def find(i):
    while root[i] != i:
        root[i] = root[root[i]]
        i = root[i]
    return i
for edge in mesh.edges:
    a, b = find(edge.vertices[0]), find(edge.vertices[1])
    root[a] = b
pieces = {}
for i in range(len(at)):
    pieces.setdefault(find(i), []).append(i)

cloth = []
for name, (wide, low, high) in CLOTH.items():
    found = [p for p in pieces.values() if len(p) > 200
             and abs(max(at[i].x for i in p) - min(at[i].x for i in p) - wide) < .02
             and abs(min(at[i].z for i in p) - low) < .012 and abs(max(at[i].z for i in p) - high) < .012]
    assert len(found) == 1, (name, len(found))
    cloth += found[0]
least = [min(p[a] for p in at) for a in range(3)]
size = [max(p[a] for p in at) - least[a] for a in range(3)]
(HERE / "cloak.json").write_text(json.dumps({"points": [round((at[i][a] - least[a]) / size[a], 5) for i in cloth for a in range(3)]}))
print("CLOAK", len(cloth), "of", len(at))

if "--" in sys.argv:
    mine = set(cloth)
    shade = mesh.color_attributes[0]
    corner = shade.domain == "CORNER"
    old = [tuple(d.color) for d in shade.data]
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.color_type = "VERTEX"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.show_shadows = True
    scene.display.shading.show_cavity = True
    scene.view_settings.view_transform = "Standard"
    scene.render.film_transparent = False
    scene.world = bpy.data.worlds.new("w")
    scene.world.color = (.08, .1, .16)
    bpy.data.objects["Armature"].data.pose_position = "REST"
    for k, colour in enumerate(COLOURS):
        copy = body.copy()
        copy.data = mesh.copy()
        copy.modifiers.clear()
        copy.parent = None
        copy.matrix_world = Matrix.Translation((k * 1.05, 0, 0)) @ Matrix.Rotation(radians(28 if k % 2 else 205), 4, "Z") @ place
        scene.collection.objects.link(copy)
        tint = [1 + (c ** 2.2 - 1) * STRENGTH for c in colour]
        for n, d in enumerate(copy.data.color_attributes[0].data):
            v = mesh.loops[n].vertex_index if corner else n
            d.color = [old[n][a] * (tint[a] if v in mine else 1) for a in range(3)] + [1]
    for o in list(bpy.data.objects):
        if o.type == "MESH" and o.name in ("EchoGuard", "Greatsword"):
            o.hide_render = True
    camera = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
    scene.collection.objects.link(camera)
    camera.data.type, camera.data.ortho_scale = "ORTHO", 7.6
    camera.location = (3.15, 8, 2.6)
    camera.rotation_euler = (V((3.15, 0, .9)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = camera
    scene.render.resolution_x, scene.render.resolution_y = 1800, 460
    scene.render.filepath = sys.argv[-1]
    bpy.ops.render.render(write_still=True)
