"""Check the authored coordinates after a full FBX roundtrip in Blender."""
import bpy, json
from pathlib import Path
root=Path(__file__).resolve().parent
modules=json.loads((root/'modules.json').read_text())['modules']
bpy.ops.wm.read_factory_settings(use_empty=True)
for name,info in modules.items():
 bpy.ops.object.select_all(action='DESELECT')
 bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/('OC_'+name+'.fbx')))
 obj,=bpy.context.selected_objects
 verts=[obj.matrix_world@v.co for v in obj.data.vertices]
 bounds=[[round(fn(v[i] for v in verts),4) for i in range(3)] for fn in (min,max)]
 assert obj.location.length<.0001 and all(abs(a-b)<.001 for p,q in zip(bounds,info['bounds_m']) for a,b in zip(p,q)),(name,bounds,info)
 assert len(obj.data.polygons)==info['triangles'],name
 assert len(obj.material_slots)==len(info['materials']),name
print('Verified',len(modules),'exports')
