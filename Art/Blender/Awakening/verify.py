"""Blender 4.2 FBX checks in a disposable, empty file."""
import bpy, json
from pathlib import Path
from mathutils import Vector
root = Path(__file__).resolve().parent
data = json.loads((root / 'modules.json').read_text())
bpy.ops.wm.read_factory_settings(use_empty=True)
for name, info in data['modules'].items():
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/('AW_'+name+'.fbx')))
    obj, = bpy.context.selected_objects
    pts = [obj.matrix_world @ v.co for v in obj.data.vertices]
    coords = [(-p.x, -p.y, p.z) for p in pts]
    for fn, expected in zip((min,max), info['bounds_m']):
        assert all(abs(fn(p[i] for p in coords)-expected[i]) < .001 for i in range(3)), name
    assert obj.location.length < .001 and len(obj.data.polygons)==info['triangles'], name
    assert len(obj.material_slots)==len(info['materials']), name
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'AwakeningLayout.fbx'))
objects = list(bpy.context.selected_objects)
assert len(objects)==len(data['unity'])
for row in data['unity']:
    x, h, z = row['position']
    matches = [o for o in objects if o.name.split('.')[0]==row['module'] and
               (o.matrix_world.translation-Vector((-x,-z,h))).length < .001]
    assert matches, row
    objects.remove(matches[0])
print('Verified',len(data['modules']),'modules and',len(data['unity']),'placements')
