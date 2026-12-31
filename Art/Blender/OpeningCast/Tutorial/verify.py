"""Compare exported armature and role samples against the actual Blender cut."""
import bpy,json,sys
from pathlib import Path
from mathutils import Vector
here=Path(__file__).resolve().parent
root=here.parents[3]
battle='--battle' in sys.argv
if battle:here=here/'LostBattle'
meta=json.loads((here/'timeline.json').read_text())
def load(file):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(file),anim_offset=0)
    a,=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
    return a
def rest(a):
    return {b.name:(b.parent.name if b.parent else '',b.matrix_local.copy()) for b in a.data.bones}
def points(arm):
    return [(arm.matrix_world@arm.pose.bones[n].matrix).translation for n in ['root','pelvis','Head','hand_l','hand_r','foot_l','foot_r']]
reference=rest(load(root/'Assets/Echo/Art/Characters/EchoGuard/EchoGuard_Animations.fbx'))
arm=load(here/'FBX'/('LostBattle.fbx' if battle else 'TutorialMemories.fbx'))
actual=rest(arm)
assert actual.keys()==reference.keys()
for n,(parent,m) in actual.items():
    assert reference[n][0]==parent
    assert max(abs(i-j) for r,s in zip(reference[n][1],m) for i,j in zip(r,s))<.0002,n
acts={a.name.split('|')[-1]:a for a in bpy.data.actions}
print('actions',list(acts),flush=True)
assert len(acts)==(2 if battle else 10)
stored={}
for take in meta['takes']:
    for role in ['Guard','Assassin']:
        n=take['name']+role
        ac=acts[n]
        start,end=ac.frame_range
        assert abs((end-start)-(take['last']-take['first']))<.01,(n,start,end)
        arm.animation_data_create().action=ac
        for f in range(int(end-start)+1):
            bpy.context.scene.frame_set(round(start)+f)
            stored[role,take['first']+f]=points(arm)
bpy.ops.wm.open_mainfile(filepath=str(here/('LostBattle.blend' if battle else 'Tutorial.blend')))
sc=bpy.context.scene
for o in sc.objects:
    if o.type=='MESH':o.hide_viewport=True
worst=0
for t in range(sc.frame_start,sc.frame_end+1):
    sc.frame_set(t)
    for role,obj in [('Guard','Armature'),('Assassin','AssassinRig')]:
        pts=points(bpy.data.objects[obj])
        e=max((a-b).length for a,b in zip(pts,stored[role,t]))
        if e>worst:
            worst=e;detail=(t,role,pts[1],stored[role,t][1])
print('Worst',worst,detail,flush=True)
assert worst<.003
report=dict(bones=len(actual),takes=sorted(acts),frameCount=sc.frame_end+1,maxLandmarkErrorMetres=worst)
(here/'verified.json').write_text(json.dumps(report,indent=2))
print('Verified',report)

