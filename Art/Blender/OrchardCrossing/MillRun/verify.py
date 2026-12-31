"""Blender 4.2 FBX checks in a disposable, empty file."""
import bpy, json
from pathlib import Path
from mathutils import Vector
root = Path(__file__).resolve().parent
data = json.loads((root / 'modules.json').read_text())
bpy.ops.wm.read_factory_settings(use_empty=True)
for name, info in data['modules'].items():
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/('MH_'+name+'.fbx')))
    obj, = bpy.context.selected_objects
    pts = [obj.matrix_world @ v.co for v in obj.data.vertices]
    coords = [(-p.x, -p.y, p.z) for p in pts]
    for fn, expected in zip((min,max), info['bounds_m']):
        assert all(abs(fn(p[i] for p in coords)-expected[i]) < .001 for i in range(3)), name
    assert obj.location.length < .001 and len(obj.data.polygons)==info['triangles'], name
    assert len(obj.material_slots)==len(info['materials']), name
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'MillRun.fbx'))
objs=list(bpy.context.selected_objects)
assert len(objs)==len(data['unity'])
for row in data['unity']:
    x,h,z=row['position']
    o=next(o for o in objs if o.name.split('.')[0]==row['module'] and (o.matrix_world.translation-Vector((-x,-z,h))).length<.001)
    objs.remove(o)
print('Placements',len(data['unity']))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'Actors/MillHare.fbx'))
meta=json.loads((root/'takes.json').read_text())
rig,=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
body,=[o for o in bpy.context.scene.objects if o.type=='MESH']
assert body.find_armature()==rig and all(v.groups for v in body.data.vertices)
assert set(meta['bones'])==set(rig.data.bones.keys())
def sample(t):
    bpy.context.scene.frame_set(round(t))
    obj=body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    return [obj.matrix_world@v.co for v in obj.data.vertices]
for name,d in meta['durations'].items():
    act,=[a for a in bpy.data.actions if a.name.endswith(name)]
    rig.animation_data.action=act
    a,b=act.frame_range
    print(name,a,b)
    assert abs(b-a-d)<.01
    start=sample(a)
    def delta(t):return max((p-q).length for p,q in zip(start,sample(t)))
    assert delta(a+d/2)>.02
    if name=='Idle':assert delta(b)<.001
    if name=='Tell':end=sample(b)
    if name=='Leap':assert max((p-q).length for p,q in zip(start,end))<.001
    if name=='BackKick':assert delta(b)<.001 and delta(a+22)>1
assert 'BackKick' in meta['durations']
print('Verified',len(meta['bones']),'bones and',len(meta['durations']),'actions')
