"""Build opening takes, a faceless attacker and cloth-separated model from the staged guard."""
import sys,math,json
from pathlib import Path
import bpy,bmesh
from mathutils import Vector,Matrix
from math import pi,sin,cos
root=Path(__file__).resolve().parent
sys.path.insert(0,str(root.parent))
import sword_swings as sw
from sword_swings import V
import echo_art as art
from OpeningCast.cast import sculpt
out=root/'FBX'
bpy.ops.wm.open_mainfile(filepath=str(root/('Fitting.blend' if '--fit' in sys.argv else 'echo_guard.blend')))
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
scene.render.fps=30
arm=next(o for o in scene.objects if o.type=='ARMATURE')
sword=next(o for o in scene.objects if o.type=='EMPTY' and o.name.startswith('Greatsword'))
base=next(a for a in bpy.data.actions if a.name.endswith('Sword_Idle'))
guard=bpy.data.collections['EchoGuard']
art.set_target(guard)
def choose(objects):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
def export(name,objects,anim=False):
    choose(objects)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},
        apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,bake_anim=anim,bake_anim_use_all_actions=anim,
        bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.0,mesh_smooth_type='FACE',colors_type='LINEAR',
        use_armature_deform_only=False,primary_bone_axis='Y',secondary_bone_axis='X')
def join(objects,name):
    choose(objects)
    bpy.ops.object.join()
    obj=bpy.context.object;obj.name=name;obj.data.name=name
    return obj
def reset(a):
    a.animation_data_clear()
    for pb in a.pose.bones:pb.matrix_basis=Matrix.Identity(4)
    bpy.context.view_layer.update()
reset(arm)
# Keep one single-sided panel per solver. The rigid head and sword are never cloth.
cloth=[]
fixed=[]
for o in list(guard.objects):
    if o.type!='MESH':continue
    moving=o.name in ['BackCloak','Hood','Trousers','Capelet','SashTail1','SashTail2']
    choose([o])
    for mod in list(o.modifiers):
        if mod.type=='ARMATURE':continue
        if moving and mod.type=='SOLIDIFY':
            o.modifiers.remove(mod)
        else:bpy.ops.object.modifier_apply(modifier=mod.name)
    if 'Shade' not in o.data.color_attributes:
        col=o.data.color_attributes.new('Shade','FLOAT_COLOR','CORNER')
        for c in col.data:c.color=(1,1,1,1)
    (cloth if moving else fixed).append(o)
shell=join(fixed,'GuardCore')
original=sword.matrix_world.copy()
parts=list(sword.children)
for o in parts:
    choose([o])
    for m in list(o.modifiers):bpy.ops.object.modifier_apply(modifier=m.name)
blade=join(parts,'Blade')
world=blade.matrix_world.copy()
blade.parent=arm;blade.parent_type='BONE';blade.parent_bone='hand_r'
bpy.context.view_layer.update()
blade.matrix_world=world
bpy.data.objects.remove(sword)
blade.name='Greatsword'
bpy.context.view_layer.update()
bind=arm.pose.bones['hand_r'].matrix.inverted()@original
export('GuardPanels',[arm,shell,blade]+cloth)
print('Panels',[(o.name,len(o.data.vertices)) for o in cloth],flush=True)
# Author movement with the game's two-bone IK and gripped fingers.
kneel=dict(drop=.438,bend=39,twist=11,foot_r=(.038,-.279,.025),foot_l=(-.035,.211,0),
           r_dir=V(.65,.41,-.76),r_reach=.899,blade=V(.81,.56,-.09),edge=V(.05,0,-1),
           l_dir=V(-.43,.48,-.72),l_reach=.9)
brace=dict(bend=13,drop=.121,twist=19,r_dir=V(.27,.93,-.31),r_reach=.82,
           blade=V(-.32,.665,.706),edge=V(.026,.89,-.41),two=.82,l_elbow=V(-.63,-.17,-.82))
cut=dict(bend=14,drop=.12,twist=-14,r_dir=V(.02,.98,.02),r_reach=.94,
         blade=V(.28,.89,-.346),edge=V(.1,-.25,-1),two=.53)
poses={
 'WakeHold':[(0,kneel,'linear'),(24,dict(bend=41,drop=.447),'inout'),(48,kneel,'inout')],
 'WakeRise':[(0,kneel,'linear'),(10,dict(bend=23,twist=5),'inout'),(19,dict(drop=.323,bend=28,shift=(0,.074,0),blade=V(.68,.73,-.19)),'inout'),(32,dict(sw.GUARD,drop=.073,bend=11),'inout'),(42,sw.GUARD,'inout')],
 'MemoryGuard':[(0,{},'linear'),(10,dict(drop=.08,bend=9,twist=13),'inout'),(18,brace,'inout'),(21,brace,'linear'),(28,dict(shift=(0,-.09,0),twist=28,drop=.169,blade=V(-.53,.42,.75)),'out'),(45,sw.GUARD,'inout')],
 'MemoryAssassin':[(0,dict(twist=-19),'linear'),(11,dict(twist=-42,bend=3,drop=.073,r_dir=V(.53,.14,.87),blade=V(.28,-.59,.8),r_reach=.79),'inout'),(18,cut,'in'),(21,cut,'linear'),(30,dict(twist=-31,shift=(0,-.12,0),blade=V(.69,.42,.6),r_dir=V(.65,.75,.05)),'out'),(45,dict(sw.GUARD,twist=-19),'inout')]}
sw.SWINGS={key:dict(keys=keys) for key,keys in poses.items()}
for o in [shell,blade]+cloth:o.hide_viewport=True
clips=sw.build_swings(arm,base)
# The combat stance uses forward knee poles. In a deep kneel the back
# ankle passes the pole, so solve that leg in its own bend plane.
def grounded(action):
    arm.animation_data.action=action
    for f in range(int(action.frame_range[1])+1):
        scene.frame_set(f)
        mix=1 if action.name=='WakeHold' else min(1,max(0,(32-f)/15))
        if not mix:continue
        for side in ('r','l'):
            thigh,shin,foot=[arm.pose.bones[n+'_'+side] for n in ('thigh','calf','foot')]
            ankle=foot.head.copy()
            foot_pose=foot.matrix.copy()
            hip=thigh.head.copy()
            axis=(ankle-hip).normalized()
            length=(ankle-hip).length
            along=(thigh.length**2-shin.length**2+length**2)/(2*length)
            center=hip+axis*along
            radius=math.sqrt(max(0,thigh.length**2-along**2))
            pole=Vector((.135,.31,-1)) if side=='r' else Vector((-.22,1,.12))
            target=(pole-axis*pole.dot(axis)).normalized()
            current=(shin.head-center).normalized()
            knee=center+current.lerp(target,mix).normalized()*radius
            for bone,tip in [(thigh,knee),(shin,ankle)]:
                delta=(bone.tail-bone.head).rotation_difference(tip-bone.head)
                bone.matrix=Matrix.Translation(bone.head) @ delta.to_matrix().to_4x4() @ Matrix.Translation(-bone.head) @ bone.matrix
                bpy.context.view_layer.update()
            foot.matrix=foot_pose
            for bone in (thigh,shin,foot):bone.keyframe_insert('rotation_quaternion',frame=f)
for key in ['WakeHold','WakeRise']:grounded(clips[key])
for o in [shell,blade]+cloth:o.hide_viewport=False
scene.frame_start=0
reset(arm)


# One identity-obscuring costume, built in the same bind space.
ass=arm.copy();ass.data=arm.data.copy();scene.collection.objects.link(ass)
ass.name='AssassinRig'
pieces=[]
art.PALETTE.update(ash='#332940',slate='#52445f',loss='#a98bc1',rift='#ddbdff')
art.PALETTE['taintDark']='#151319'
dark,ash,slate,loss,rift=art.toon('taintDark'),art.toon('ash'),art.toon('slate'),art.toon('loss'),art.glow('rift',1.6)
def skin(obj,bone):
    obj.vertex_groups.new(name=bone).add(list(range(len(obj.data.vertices))),1,'REPLACE')
    pieces.append(obj)
def shaft(a,b,r,t,bone,mat,n=7):
    a,b=Vector(a),Vector(b)
    d=(b-a).normalized();u=d.orthogonal().normalized();v=d.cross(u)
    vertices=[p+size*(u*cos(i*2*pi/n)+v*sin(i*2*pi/n)) for p,size in [(a,r),(b,t)] for i in range(n)]
    faces=[tuple(range(n)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    skin(sculpt('Splinter',vertices,faces,mat),bone)
def pos(b):return arm.data.bones[b].head_local.copy()
def shard(center,r,h,bone,mat,lean=.035):
    p=Vector(center)
    pts=[p+Vector((r,0,0)),p+Vector((0,r*.57,0)),p-Vector((r,0,0)),p-Vector((0,r*.57,0)),
         p+Vector((lean,-.019,h)),p-Vector((lean,-.01,h*.71))]
    skin(sculpt('Gap',pts,[(i,(i+1)%4,k) for i in range(4) for k in [4,5]],mat),bone)
for side,s in [('l',-1),('r',1)]:
    for stem,r,t in [('thigh',.115,.079),('calf',.09,.044),('foot',.061,.056),('upperarm',.081,.061),('lowerarm',.069,.048),('hand',.053,.04)]:
        bone=stem+'_'+side
        a=pos(bone);b=arm.data.bones[bone].tail_local
        shaft(a.lerp(b,-.06),a.lerp(b,1.06),r,t,bone,dark)
        if stem in ['upperarm','thigh','lowerarm','calf']:
            shaft(a.lerp(b,.08),a.lerp(b,.67),r*1.16,t*1.23,bone,ash)
            shaft(a.lerp(b,.71),a.lerp(b,.79),t*1.28,t*1.23,bone,slate)
    shoulder=pos('upperarm_'+side)
    for j in range(3):
        shard(shoulder+Vector((s*(.008+j*.053),0,.025-j*.023)),.089,.126-j*.017,'upperarm_'+side,slate if j==0 else ash,s*.044)
pel=pos('pelvis').z
neck=pos('neck_01').z
shaft((0,0,pel-.106),(0,0,pel+.168),.205,.14,'pelvis',ash,10)
shaft((0,0,pel+.073),(0,0,neck-.05),.15,.227,'spine_02',dark,11)
shaft((0,0,neck-.184),(0,0,neck+.04),.252,.098,'spine_03',ash,10)
shaft((0,0,neck-.043),(0,0,neck+.071),.159,.119,'neck_01',slate,10)
for i in range(11):
    t=i*pi/10
    x=.23*cos(t);y=-.18*sin(t)
    shard((x,y-.06,pel-.121),.079,.3+.102*cos(i*3),'pelvis',ash if i%2 else dark,-x*.38)
    shard((x*1.28,y-.107,neck-.167),.107,.266+.043*cos(i*5),'spine_03',slate if i%3==0 else ash,-x*.48)
z=pos('Head').z
shaft((0,0,z-.012),(0,0,z+.202),.092,.116,'Head',dark,9)
shaft((0,0,z+.2),(0,-.04,z+.27),.116,.053,'Head',ash)
for i in range(13):
    t=i*pi*2/13
    shard((.119*cos(t),.114*sin(t),z+.134+.029*cos(5*t)),.044,.13+.043*sin(3*t),'Head',ash if i%3 else slate,.021)
for i in range(19):
    t=i*2.399
    shard((.225*cos(t)-.11,-.153+.148*sin(t),z+.005+i*.019),.012+.015*(i%3),.022+.016*(i%4),'Head',loss if i%4==1 else ash,-.027)
for i in range(3):
    shard((.054*i-.067,.144,z+.143+.017*i),.012,.026,'Head',rift,.024)
def steel(z0,z1,r,t,m):
    shaft(original@Vector((0,0,z0)),original@Vector((0,0,z1)),r,t,'hand_r',m,5)
steel(-.32,.03,.023,.025,dark)
steel(.02,.28,.045,.062,slate)
steel(.307,.61,.067,.048,ash)
steel(.645,.94,.045,.001,slate)
steel(.015,.81,.012,.006,rift)
assa=join(pieces,'Assassin')
assa.parent=ass
assa.modifiers.new('Binding','ARMATURE').object=ass
oldname=arm.name
arm.name='GuardPreviewRig'
ass.name=oldname
export('Assassin',[ass,assa])
(out/'Assassin.materials.json').write_text(json.dumps({s.material.name:art.MATERIAL_INFO[s.material.name] for s in assa.material_slots},indent=2))
ass.name='AssassinRig';arm.name=oldname
# Solve the horizontal staging offset from the actual sword transforms on contact.
def setclip(rig,name):
    rig.animation_data_create();rig.animation_data.action=clips[name]
setclip(arm,'MemoryGuard');setclip(ass,'MemoryAssassin')
ass.rotation_mode='XYZ'
ass.rotation_euler.z=pi
scene.frame_end=45;scene.frame_set(18)
def axis(a):return a.matrix_world@a.pose.bones['hand_r'].matrix@bind
def at(m,d):return m@Vector((0,0,d))
left=axis(arm);right=axis(ass)
L,R=min(((i/100,j/100) for i in range(16,86) for j in range(15,81) if not 26<=j<=32 and not 58<=j<=66),
    key=lambda pair:abs(at(left,pair[0]).z-at(right,pair[1]).z)*100+abs(pair[0]-.52)+abs(pair[1]-.46))
a,b=at(left,L),at(right,R)
offset=a-b;offset.z=0
ass.location=offset
bpy.context.view_layer.update()
error=(at(axis(arm),L)-at(axis(ass),R)).length
print('Contact',L,R,offset,error,flush=True)
(root/'blocking.json').write_text(json.dumps(dict(fps=30,contactFrame=18,holdThrough=21,
    pivotBlender=list(offset),unityRightForward=[offset.x,offset.y],bladeOffsets=[L,R],
    axisErrorMetres=error,durations={key:keys[-1][0]/30 for key,keys in poses.items()}),indent=2))
scene.render.use_freestyle=False
scene.render.film_transparent=False
scene.world.color=(.31,.265,.365)
scene.eevee.taa_render_samples=4
cam=scene.camera
target=bpy.data.objects['CameraTarget']
sun=bpy.data.objects['Key']
def render(name,focus,loc,wide):
    cam.data.ortho_scale=wide
    target.location=focus;cam.location=Vector(focus)+Vector(loc)
    sun.rotation_euler=(.79,0,-1.67)
    scene.render.resolution_x=920;scene.render.resolution_y=660
    scene.render.filepath=str(root/(name+'.png'))
    bpy.ops.render.render(write_still=True)
focus=offset*.5+Vector((0,0,.91))
render('Contact',focus,(6,-1.45,2.65),max(3.32,offset.length+1.42))
render('Overhead',focus,(4,-1.4,4.8),4.34)
assa.hide_render=True
setclip(arm,'WakeRise');scene.frame_set(0)
render('Wake',(0,0,.568),(4.8,5,2.64),2.41)
for key in ['thigh_r','calf_r','foot_r','hand_r']:
    print('WAKE',key,arm.pose.bones[key].head,flush=True)
setclip(arm,'MemoryGuard');scene.frame_set(18)
assa.hide_render=False
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.region_3d.view_perspective='CAMERA'
        area.spaces.active.overlay.show_overlays=False
target.location=focus;cam.location=focus+Vector((6,-1.45,2.65));cam.data.ortho_scale=max(3.32,offset.length+1.42)
scene.render.fps=30
for ac in list(bpy.data.actions):
    if ac.name not in poses:bpy.data.actions.remove(ac)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'OpeningDuel.blend'),compress=True)
# FBX captures the armature's current evaluation as the bind transform on
# animation-only exports. Start each take from the same unposed skeleton.
for take in poses:
    bpy.ops.wm.open_mainfile(filepath=str(root/'OpeningDuel.blend'))
    a=bpy.data.objects[oldname]
    reset(a)
    a.animation_data_create()
    for ac in list(bpy.data.actions):
        if ac.name!=take:bpy.data.actions.remove(ac)
    assert len(bpy.data.actions)==1
    bpy.context.scene.frame_set(0)
    export(take,[a],True)

