"""Re-import every staged FBX and compare it with the current player rig."""
from pathlib import Path
import bpy, json, sys
from mathutils import Vector
root=Path(__file__).resolve().parent
folder=root/'FBX'
def read(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path),anim_offset=0)
    arm,=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
    bones={b.name:b.parent.name if b.parent else None for b in arm.data.bones}
    return arm,bones
def check(cond,*details):
    if not cond: raise ValueError(details)
arm,ref=read(root.parents[2]/'Assets/Echo/Art/Characters/EchoGuard/EchoGuard.fbx')
reference={b.name:b.matrix_local.copy() for b in arm.data.bones}
anim,_=read(root.parents[2]/'Assets/Echo/Art/Characters/EchoGuard/EchoGuard_Animations.fbx')
clip_reference={b.name:b.matrix_local.copy() for b in anim.data.bones}
report=[]
samples={}
layered='--layered' in sys.argv
if layered:
    root=root/'Layered'
    folder=root/'FBX'
for name in (('EchoGuard','EchoGuard_Animations') if layered else ('EchoGuard','GuardPanels','Assassin','EchoGuard_Animations','WakeHold','WakeRise','MemoryGuard','MemoryAssassin')):
    if '--fit' in sys.argv and name in ('EchoGuard','EchoGuard_Animations'):
        continue
    a,bones=read(folder/(name+'.fbx'))
    check(bones==ref,name,'changed skeleton',set(bones)^set(ref))
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    rest=reference if meshes else clip_reference
    diff=max(abs(v-w) for b in a.data.bones for r,t in zip(b.matrix_local,rest[b.name]) for v,w in zip(r,t))
    check(diff<.0002,name,diff)
    if meshes:
        checks=[]
        for o in meshes:
            if o.parent_type=='BONE':
                check(o.parent_bone=='hand_r',name,o.name,o.parent_bone)
                continue
            check(o.find_armature()==a,name,o.name)
            unbound=sum(not any(g.weight>.00001 for g in v.groups) for v in o.data.vertices)
            check(unbound==0,name,o.name,unbound)
            checks.append(o.name)
        if name=='GuardPanels':check({'Hood','Trousers','BackCloak','Capelet'}.issubset(checks),checks)
        report.append([name,len(bones),checks])
    else:
        actions=list(bpy.data.actions)
        if layered:check(len(actions)==20,len(actions))
        check(actions,name)
        if name!='EchoGuard_Animations':
            act,=actions
            f,t=act.frame_range
            check(abs(t-f-{'WakeRise':42,'WakeHold':48,'MemoryGuard':45,'MemoryAssassin':45}[name])<.01,name,f,t)
            check(any(max(k.co.y for k in c.keyframe_points)-min(k.co.y for k in c.keyframe_points)>.003 for c in act.fcurves),name)
            a.animation_data_create().action=act
            samples[name]={}
            for frame in [0,18,21,int(t-f)]:
                bpy.context.scene.frame_set(int(f)+frame)
                samples[name][frame]=[p.matrix.copy() for p in a.pose.bones]
            report.append([name,round(t-f)])
        else:report.append([name,[ac.name for ac in actions]])
    print('Verified',report[-1],flush=True)
def delta(p,q):
    return max(abs(x-y) for a,b in zip(p,q) for r,s in zip(a,b) for x,y in zip(r,s))
for name,i,other,j in [('WakeHold',0,'WakeHold',48),('WakeHold',0,'WakeRise',0),
                       ('MemoryGuard',18,'MemoryGuard',21),('MemoryAssassin',18,'MemoryAssassin',21)]:
    if layered:break
    err=delta(samples[name][i],samples[other][j])
    print('Continuity',name,i,other,j,err)
    check(err<.003,name,other,err)
if '--fit' not in sys.argv:
    (root/'checks.json').write_text(json.dumps(report,indent=2))

