"""Wall release and interrupted fall for the current Orchard sword actor."""
from pathlib import Path
import sys,bpy,json,math
from mathutils import Quaternion,Vector,Matrix
d=Path(__file__).resolve().parent
art=d.parents[1]
sys.path.insert(0,str(art/'Claude'))
import toonkit as kit
kit.PREVIEW=d
bpy.ops.wm.open_mainfile(filepath=str(art/'Claude/Lunger/Lunger.blend'))
sc=bpy.context.scene
sc.render.fps=30
rig,=[o for o in sc.objects if o.type=='ARMATURE']
pieces=[o for o in sc.objects if o.type=='MESH']
path=art.parents[1]/'Assets/Echo/Art/Characters/Enemies/Lunger/Lunger_Animations.fbx'
for a in list(bpy.data.actions):bpy.data.actions.remove(a)
bpy.ops.import_scene.fbx(filepath=str(path),anim_offset=0)
ref,=[o for o in sc.objects if o.type=='ARMATURE' and o!=rig]
def skeleton(o):
    return {b.name:(b.parent.name if b.parent else '',b.matrix_local.copy()) for b in o.data.bones}
rest=skeleton(ref)
def check(o):
    other=skeleton(o)
    assert rest.keys()==other.keys()
    for n,(parent,m) in rest.items():
        assert other[n][0]==parent
        assert max(abs(a-b) for r,s in zip(m,other[n][1]) for a,b in zip(r,s))<.0002,(n,m,other[n][1])
check(rig)
actions={a.name.split('|')[-1]:a for a in bpy.data.actions}
bpy.data.objects.remove(ref,do_unlink=True)
rig.animation_data_create()
bones=rig.pose.bones
for b in bones:b.rotation_mode='QUATERNION'
def sample(name,f):
    rig.animation_data.action=actions[name]
    sc.frame_set(int(f),subframe=f-int(f))
    return {b.name:(b.rotation_quaternion.copy(),b.location.copy()) for b in bones}
def blend(p,q,t):
    t=max(0,min(1,t));t=t*t*(3-2*t)
    return {n:(rot.slerp(q[n][0],t),v.lerp(q[n][1],t)) for n,(rot,v) in p.items()}
idle=sample('Idle',0)
frozen=sample('Cut_Windup',13)
low=sample('Windup',12)
def adjust(p,n,axis,degrees):
    if n in p:
        r,v=p[n];p[n]=(r@Quaternion(axis,math.radians(degrees)),v)
def release(t):
    p=blend(frozen,low,(t-3)/9)
    run=sample('Move',max(0,t-11)%14)
    p=blend(p,run,(t-10)/6)
    p=blend(p,idle,(t-35)/9)
    adjust(p,'spine_02',(0,1,0),-19*max(0,1-t/16))
    adjust(p,'Head',(0,1,0),22*max(0,1-(t-5)/12))
    return p
def fall(t):
    # One short recoil, break the attempted recovery, then let momentum carry the fall.
    p=blend(sample('Strike',2),sample('Stagger_Heavy',4),t/4)
    p=blend(p,sample('Parried',8),(t-5)/5)
    v=max(0,min(1,(t-8)/41))
    p=blend(p,sample('Death',72*(v*v*(3-2*v))),(t-8)/8)
    adjust(p,'spine_03',(0,1,0),14*math.sin(.65*t)*max(0,1-t/21))
    adjust(p,'Head',(1,0,0),-13*math.sin(.4*t)*max(0,1-t/24))
    return p
frames={'WallRelease':[release(t) for t in range(45)],'BrokenFall':[fall(t) for t in range(53)]}
rig.animation_data.action=None
for a in list(bpy.data.actions):bpy.data.actions.remove(a)
clips={}
for name,poses in frames.items():
    act=clips[name]=bpy.data.actions.new(name)
    act.use_fake_user=True
    rig.animation_data.action=act
    for i,pose in enumerate(poses):
        for b in bones:
            r,v=pose[b.name]
            if i:r.make_compatible(b.rotation_quaternion)
            b.rotation_quaternion=r;b.location=v
            for k in ('location','rotation_quaternion'):b.keyframe_insert(k,frame=i+1)
    for fc in act.fcurves:
        for k in fc.keyframe_points:k.interpolation='LINEAR'
sc.frame_start=1;sc.frame_end=53
rig.animation_data.action=None
kit.rest(rig)
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True);bpy.context.view_layer.objects.active=rig
fbx=d/'SwordEcho.fbx'
bpy.ops.export_scene.fbx(filepath=str(fbx),use_selection=True,object_types={'ARMATURE'},
    apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.,primary_bone_axis='Y',secondary_bone_axis='X')
def points(obj):
    return {b.name:(obj.matrix_world@b.matrix).translation.copy() for b in obj.pose.bones}
expected={}
for name,poses in frames.items():
    rig.animation_data.action=clips[name]
    for f in range(len(poses)):
        sc.frame_set(f+1);expected[name,f]=points(rig)
kit._m.update(painted=bpy.data.materials['LG_painted'],glow=bpy.data.materials.get('LG_echo') or bpy.data.materials.new('LG_echo'),colour='e8504a')
view=kit.Preview(rig,pieces,(640,480))
sc.eevee.taa_render_samples=3
bpy.ops.mesh.primitive_plane_add(size=30)
floor=bpy.context.object
m=bpy.data.materials.new('Paving');m.diffuse_color=(.36,.31,.35,1);floor.data.materials.append(m)
bpy.context.preferences.filepaths.save_version=0
for name,keys in [('WallRelease',[0,10,18,29,44]),('BrokenFall',[0,6,16,26,36,52])]:
    sc.frame_end=len(frames[name])
    sc.render.image_settings.file_format='PNG'
    for f in keys:
        view.pose(name,f+1)
        view.shot(name+str(f),320,(0,0,1.04),4.15,.48)
    if name=='WallRelease':bpy.ops.wm.save_as_mainfile(filepath=str(d/'SwordEcho.blend'),compress=True)
    sc.render.image_settings.file_format='FFMPEG';sc.render.ffmpeg.format='MPEG4';sc.render.ffmpeg.codec='H264'
    sc.render.filepath=str(d/(name+'.mp4'))
    if '--check' not in sys.argv:bpy.ops.render.render(animation=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(fbx),anim_offset=0)
arm,=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
check(arm)
report={}
assert len(bpy.data.actions)==2
for act in bpy.data.actions:
    n=act.name.split('|')[-1];arm.animation_data.action=act
    assert abs(act.frame_range[1]-act.frame_range[0]-len(frames[n])+1)<.01
    errors=[]
    for f in range(len(frames[n])):
        bpy.context.scene.frame_set(f)
        errors.extend((p-expected[n,f][k]).length for k,p in points(arm).items())
    report[n]=dict(bones=len(rest),samples=len(frames[n]),maxError=max(errors))
    print(report[n],flush=True)
    assert max(errors)<.002
(d/'verified.json').write_text(json.dumps(report,indent=2))
