"""Blender 4.2 FBX checks in a disposable, empty file."""
import bpy, json
from pathlib import Path
from mathutils import Vector
root = Path(__file__).resolve().parent
data = json.loads((root / 'modules.json').read_text())
bpy.ops.wm.read_factory_settings(use_empty=True)
for name, info in data['modules'].items():
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/('TL_'+name+'.fbx')))
    obj, = bpy.context.selected_objects
    pts = [obj.matrix_world @ v.co for v in obj.data.vertices]
    coords = [(-p.x, -p.y, p.z) for p in pts]
    for fn, expected in zip((min,max), info['bounds_m']):
        assert all(abs(fn(p[i] for p in coords)-expected[i]) < .001 for i in range(3)), name
    assert obj.location.length < .001 and len(obj.data.polygons)==info['triangles'], name
    assert len(obj.material_slots)==len(info['materials']), name
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'TideLock.fbx'))
objs=list(bpy.context.selected_objects)
assert len(objs)==len(data['unity'])
for row in data['unity']:
    x,h,z=row['position']
    o=next(o for o in objs if o.name.split('.')[0]==row['module'] and (o.matrix_world.translation-Vector((-x,-z,h))).length<.001)
    objs.remove(o)
print('Modules',len(data['modules']),'placements',len(data['unity']))
def points(name):
    return sorted(r['position'] for r in data['unity'] if r['module']=='TL_'+name)
assert points('Bell') == [[9.5,2.45,350],[14.5,2.45,350]]
assert len(points('Receiver'))==2 and points('LiftGate') == [[12,.75,356]]
assert data['modules']['LiftGate']['bounds_m'][1][2] < 3.5
for name in ('Bridge','Court','Exit'):
    assert data['modules'][name]['bounds_m'][1][2]==0
print("Verified puzzle anchors and route heights")
