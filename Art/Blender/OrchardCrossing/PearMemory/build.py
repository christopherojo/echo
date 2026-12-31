"""Orchard civilian loop. The same pear repeatedly slips away."""
import bpy,math,json
from mathutils import Vector,Matrix
from pathlib import Path
d=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene;s.render.fps=30;s.frame_start=1;s.frame_end=121
with bpy.data.libraries.load(str(d.parents[1]/'ForgottenVillage/ForgottenVillage.blend')) as (src,lib):
    lib.objects=['PearSeller','FV_PearSeller']
rig,body=lib.objects
for o in lib.objects:s.collection.objects.link(o)
rig.animation_data_clear();rig.matrix_world=Matrix.Identity(4)
rig.name='PearMemory';body.name='Picker'
for a in list(bpy.data.actions):bpy.data.actions.remove(a)
for b in rig.pose.bones:b.matrix_basis=Matrix.Identity(4)
fruit=set()
for p in body.data.polygons:
    if body.data.materials[p.material_index].name.split('.')[0] in ('FV_pear','FV_wood','FV_moss') and p.center.y<-.31:
        fruit.update(p.vertices)
assert len(fruit)>30
bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT')
b=rig.data.edit_bones.new('Pear');b.head=(.23,-.51,1.09);b.tail=(.23,-.51,1.23);b.parent=rig.data.edit_bones['Root']
bpy.ops.object.mode_set(mode='OBJECT')
for group in body.vertex_groups:group.remove(list(fruit))
body.vertex_groups.new(name='Pear').add(list(fruit),1,'REPLACE')
act=bpy.data.actions.new('PickAndLose');rig.animation_data_create().action=act
def ramp(t,a,b):
    u=max(0,min(1,(t-a)/(b-a)))
    return u*u*(3-2*u)
def pose(t):
    tilt=ramp(t,3,26)-ramp(t,39,63)
    arm=ramp(t,8,31)-ramp(t,37,66)
    reach=ramp(t,14,31)-ramp(t,42,60)
    bend=ramp(t,77,95)-ramp(t,97,117)
    p=rig.pose.bones
    for b in p:b.rotation_mode='XYZ';b.matrix_basis=Matrix.Identity(4)
    p['Spine'].rotation_euler.x=.08-.16*tilt+.32*bend
    p['Head'].rotation_euler.x=.07-.31*tilt+.30*bend
    p['Head'].rotation_euler.y=.22*(ramp(t,0,17)-ramp(t,85,112))
    p['ArmR'].rotation_euler.x=.14-1.59*arm+.22*bend
    p['ArmR'].rotation_euler.z=-.46*arm
    p['ForeR'].rotation_euler.x=.55*reach-.19*(ramp(t,48,62)-ramp(t,73,84))
    p['ArmL'].rotation_euler.x=.54+.27*tilt-.48*bend
    p['ForeL'].rotation_euler.x=-.26-.4*bend
    bpy.context.view_layer.update()
    return (p['ForeR'].matrix@p['ForeR'].bone.matrix_local.inverted())@Vector((.23,-.51,1.09))
branch=pose(31);drop=pose(74)
for t in range(121):
    hand=pose(t)
    pos=branch.copy() if t<31 or t>=103 else hand.copy()
    if 74<t<103:
        sec=(t-74)/30
        pos=drop.copy();pos.y-=.13*min(1,sec*2)
        pos.z=max(.11,drop.z-4.905*sec**2)
        pos.z+=.075*max(0,1-((t-89)/3)**2)
    pear=rig.pose.bones['Pear']
    pear.location=pear.bone.matrix_local.inverted()@pos
    pear.scale=(1-.999*(ramp(t,94,102)-ramp(t,105,117)),)*3
    for b in rig.pose.bones:
        for prop in ('rotation_euler','location','scale'):b.keyframe_insert(prop,frame=t+1)
for fc in act.fcurves:
    for k in fc.keyframe_points:k.interpolation='LINEAR'
rig.animation_data.action=None
for b in rig.pose.bones:b.matrix_basis=Matrix.Identity(4)
bpy.context.view_layer.update()
for o in (rig,body):o.select_set(True)
file=d/'PearMemory.fbx'
bpy.ops.export_scene.fbx(filepath=str(file),use_selection=True,object_types={'MESH','ARMATURE'},add_leaf_bones=False,
    apply_scale_options='FBX_SCALE_UNITS',bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)
rig.animation_data.action=act
def points(arm):
    return {b.name:(arm.matrix_world@b.matrix).translation.copy() for b in arm.pose.bones}
expected=[]
for i in range(121):
    s.frame_set(i+1);expected.append(points(rig))
for m in body.data.materials:m.use_nodes=False
s.world=bpy.data.worlds.new('Mist');s.world.color=(.09,.07,.14)
bpy.ops.object.light_add(type='SUN',rotation=(.47,-.5,-.8));bpy.context.object.data.energy=3
bpy.ops.object.camera_add();cam=bpy.context.object;s.camera=cam
cam.data.type='ORTHO';cam.data.ortho_scale=2.92
s.render.engine='BLENDER_EEVEE_NEXT';s.eevee.taa_render_samples=3
s.render.resolution_x=640;s.render.resolution_y=528;s.render.resolution_percentage=100
bpy.context.preferences.filepaths.save_version=0
for name,t,x,y in [('front',60,0,-6),('side',31,6,0),('back',60,0,6),('fall',83,4,-6)]:
    cam.location=(x,y,1.58)
    cam.rotation_euler=(Vector((0,-.12,1.02))-cam.location).to_track_quat('-Z','Y').to_euler()
    s.frame_set(t+1);s.render.filepath=str(d/(name+'.png'));bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=str(d/'PearMemory.blend'),compress=True)
s.render.image_settings.file_format='FFMPEG';s.render.ffmpeg.format='MPEG4';s.render.ffmpeg.codec='H264'
s.render.filepath=str(d/'PickAndLose.mp4');bpy.ops.render.render(animation=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(file),anim_offset=0)
arm,=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
mesh,=[o for o in bpy.context.scene.objects if o.type=='MESH']
assert mesh.find_armature()==arm and all(v.groups for v in mesh.data.vertices)
take,=bpy.data.actions
assert abs(take.frame_range[1]-take.frame_range[0]-120)<.01
arm.animation_data.action=take
errors=[]
for i in range(121):
    bpy.context.scene.frame_set(i)
    errors.extend((v-expected[i][k]).length for k,v in points(arm).items())
report=dict(branch=list(branch),drop=list(drop),maxBoneError=max(errors),loopGap=max((p-expected[0][k]).length for k,p in points(arm).items()))
print(report,flush=True)
assert max(errors)<.002 and report['loopGap']<.002
(d/'verified.json').write_text(json.dumps(report,indent=2))
