"""Blender 4.2 FBX checks in a disposable, empty file."""
import bpy, json
from pathlib import Path
from mathutils import Vector
root = Path(__file__).resolve().parent
data = json.loads((root / 'modules.json').read_text())
bpy.ops.wm.read_factory_settings(use_empty=True)
for name, info in data['modules'].items():
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/('FV_'+name+'.fbx')))
    obj, = bpy.context.selected_objects
    pts = [obj.matrix_world @ v.co for v in obj.data.vertices]
    coords = [(-p.x, -p.y, p.z) for p in pts]
    for fn, expected in zip((min,max), info['bounds_m']):
        assert all(abs(fn(p[i] for p in coords)-expected[i]) < .001 for i in range(3)), name
    assert obj.location.length < .001 and len(obj.data.polygons)==info['triangles'], name
    assert len(obj.material_slots)==len(info['materials']), name
for section,file in [('01','Village')]:
    rows=[row for row in data['unity'] if row['section'].startswith(section)]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(root/(file+'.fbx')))
    objects = list(bpy.context.selected_objects)
    assert len(objects)==len(rows)
    for row in rows:
        x, h, z = row['position']
        matches = [o for o in objects if o.name.split('.')[0]==row['module'] and
                   (o.matrix_world.translation-Vector((-x,-z,h))).length < .001]
        assert matches, row
        objects.remove(matches[0])
print('Verified', len(data['modules']), 'modules and',len(data['unity']),'placements')
actors=json.loads((root/'actors.json').read_text())
for name,meta in actors.items():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(root/'Actors'/(name+'.fbx')),anim_offset=1)
    rig, = [o for o in bpy.context.selected_objects if o.type=='ARMATURE']
    body, = [o for o in bpy.context.selected_objects if o.type=='MESH']
    assert len(rig.data.bones)==meta['bones'] and all(v.groups for v in body.data.vertices), name
    assert body.find_armature()==rig, name
    act=rig.animation_data.action
    a,b=act.frame_range
    assert abs(b-a-(meta['frames']-1))<.1,(name,a,b)
    def sample(t):
        bpy.context.scene.frame_set(round(t))
        obj=body.evaluated_get(bpy.context.evaluated_depsgraph_get())
        return [obj.matrix_world@v.co for v in obj.data.vertices]
    start=sample(a)
    def delta(t):return max((p-q).length for p,q in zip(start,sample(t)))
    error=delta(b)
    movement=max(delta(a+(b-a)*i/8) for i in [1,2,3,4])
    print(name,'loop error',round(error,5),'peak sampled motion',round(movement,3))
    assert error<.002 and movement>.003,name
print('Verified',len(actors),'skinned loops')
