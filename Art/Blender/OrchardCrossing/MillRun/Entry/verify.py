import bpy,json
from pathlib import Path
d=Path(__file__).resolve().parent
def read(file):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(file),anim_offset=0)
    arm,=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
    mesh,=[o for o in bpy.context.scene.objects if o.type=='MESH']
    assert mesh.find_armature()==arm
    rest={b.name:(b.parent.name if b.parent else '',b.matrix_local.copy()) for b in arm.data.bones}
    return arm,mesh,rest
def sample(name,f):
    action,=[a for a in bpy.data.actions if a.name.endswith(name)]
    rig.animation_data.action=action
    bpy.context.scene.frame_set(round(action.frame_range[0])+f)
    obj=body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    return [obj.matrix_world@v.co for v in obj.data.vertices]
def gap(a,b):
    assert len(a)==len(b)
    return max((v-w).length for v,w in zip(a,b))
rig,body,ref=read(d.parent/'Actors/MillHare.fbx')
assert len(bpy.data.actions)==6
idle=sample('Idle',0)
assert gap(idle,sample('Defeat',0))<.001
assert gap(idle,sample('Defeat',50))>.3
rig,body,rest=read(d/'MillHareEntry.fbx')
assert ref.keys()==rest.keys()
for n,(parent,m) in rest.items():
    assert parent==ref[n][0] and max(abs(x-y) for a,b in zip(m,ref[n][1]) for x,y in zip(a,b))<.0002
act,=bpy.data.actions
assert abs(act.frame_range[1]-act.frame_range[0]-54)<.01
start=sample('Emerge',0)
end=sample('Emerge',54)
report=dict(bones=len(ref),duration=1.8,startTop=max(v.z for v in start),idleError=gap(end,idle),
            ears=max(v.z for v in sample('Emerge',12)))
print(report,flush=True)
assert report['startTop']<0 and report['ears']>0 and report['idleError']<.001
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(d/'BurrowRim.fbx'))
rim,=bpy.context.selected_objects
assert rim.location.length<.001 and len(rim.data.materials)==3
(d/'verified.json').write_text(json.dumps(report,indent=2))
