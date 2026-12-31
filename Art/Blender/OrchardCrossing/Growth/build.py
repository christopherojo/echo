"""Additional entrance on the current four-legged growth rig. Blender 4.2."""
import bpy,runpy,sys,json
from pathlib import Path
from mathutils import Vector
d=Path(__file__).resolve().parent
src=d.parents[1]/'Claude'/'Spitter'
sys.path.insert(0,str(src.parent))
import toonkit as kit
# Reuse the model generator's IK and easing. Join in memory only, bypass its exporter.
def assemble(root,name,rig,body_name,**kw):
    body=kit.joined(kit.BODY,body_name)
    body.parent=rig
    body.modifiers.new('Armature','ARMATURE').object=rig
    return body,None
finish,kit.finish=kit.finish,assemble
kit.PREVIEW=None
try:g=runpy.run_path(str(src/'build.py'))
finally:kit.finish=finish
rig,body=g['rig'],g['body']
sc=bpy.context.scene
sc.render.fps=30
# Folded bud twists through the seam, diagonal legs catch, lower petals lead.
act=g['clip']('GrowthRise',
 (0,'line',dict(z=-.32,open=-8.,low=-6.,lean=-16.,draw=.08,droop=14.,twist=-13.,spread=-.08)),
 (6,'out',dict(twist=6.,sway=5.,bow=.035,up_fr=.12,up_bl=.12)),
 (10,'inout',dict(twist=-8.,sway=-5.,bow=0.,up_fr=.02,up_bl=.02,up_fl=.15,up_br=.15)),
 (16,'out',dict(z=-.22,pitch=4.,lean=-9.,low=4.,spread=.075,twist=-3.,up_fl=.03,up_br=.03)),
 (19,'in',dict(z=-.34,pitch=0.,lean=-14.,spread=.12,up_fl=0.,up_br=0.,up_fr=0.,up_bl=0.)),
 (24,'out',dict(z=.018,lean=4.,sway=1.,twist=4.,low=20.,open=1.,droop=7.,draw=.06,spread=.065)),
 (28,'out',dict(z=-.035,open=13.,low=12.,droop=0.,draw=.01,twist=0.,lean=0.,spread=.03)),
 (32,'inout',dict(open=4.,low=2.,lean=-2.,sway=0.,spread=.01)),
 (38,'inout',dict(g['BASE'])))
rig.animation_data.action=act
bone=rig.pose.bones['pelvis']
inv=bone.bone.matrix_local.to_3x3().inverted()
for f in range(39):
    sc.frame_set(f+1)
    t=min(1,f/18)
    bone.location+=inv@Vector((0,0,-1.55*(1-t*t*(3-2*t))))
    bone.keyframe_insert('location',frame=f+1)
sc.frame_start=1;sc.frame_end=39
kit.PREVIEW=d
view=kit.Preview(rig,(body,),(640,480))
sc.eevee.taa_render_samples=4
bpy.ops.mesh.primitive_plane_add(size=32)
floor=bpy.context.object
mat=bpy.data.materials.new('Stone');mat.diffuse_color=(.25,.21,.26,1)
floor.data.materials.append(mat)
expected={}
def points(arm):
    return [(arm.matrix_world@b.matrix).translation.copy() for b in arm.pose.bones]
for name,frames in [('Death',[0,4,15,24,32]),('GrowthRise',[0,7,12,19,24,28,38])]:
    for f in frames:
        view.pose(name,f+1)
        view.shot(name+str(f),325,(0,0,.65),2.75,.47)
sc.render.image_settings.file_format='FFMPEG';sc.render.ffmpeg.format='MPEG4';sc.render.ffmpeg.codec='H264'
sc.render.filepath=str(d/'GrowthRise.mp4')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(d/'GrowthRise.blend'),compress=True)
bpy.ops.render.render(animation=True)
for f in range(39):
    sc.frame_set(f+1)
    expected[f]={b.name:p for b,p in zip(rig.pose.bones,points(rig))}
for action in list(bpy.data.actions):
    if action!=act:bpy.data.actions.remove(action)
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True);bpy.context.view_layer.objects.active=rig
fbx=d/'GrowthRise.fbx'
bpy.ops.export_scene.fbx(filepath=str(fbx),use_selection=True,object_types={'ARMATURE'},
    apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.,primary_bone_axis='Y',secondary_bone_axis='X')
def load(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path),anim_offset=0)
    arm,=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
    # Blender infers connected joints from coincident tails, suppressing authored translation.
    bpy.context.view_layer.objects.active=arm
    bpy.ops.object.mode_set(mode='EDIT')
    for b in arm.data.edit_bones:b.use_connect=False
    bpy.ops.object.mode_set(mode='OBJECT')
    return arm,{b.name:(b.parent.name if b.parent else None,b.matrix_local.copy()) for b in arm.data.bones}
arm,ref=load(src/'Spitter_Animations.fbx')
arm.animation_data.action=next(a for a in bpy.data.actions if a.name.endswith('Idle'))
bpy.context.scene.frame_set(0)
idle={b.name:p for b,p in zip(arm.pose.bones,points(arm))}
arm,actual=load(fbx)
assert ref.keys()==actual.keys()
for n,(parent,m) in actual.items():
    assert parent==ref[n][0] and max(abs(a-b) for r,s in zip(m,ref[n][1]) for a,b in zip(r,s))<.0002
take,=bpy.data.actions
assert take.name.endswith('GrowthRise') and abs(take.frame_range[1]-take.frame_range[0]-38)<.01
arm.animation_data.action=take
errors=[]
for f in range(39):
    bpy.context.scene.frame_set(f)
    errors.append(max((expected[f][b.name]-v).length for b,v in zip(arm.pose.bones,points(arm))))
gap=max((idle[b.name]-v).length for b,v in zip(arm.pose.bones,points(arm)))
report=dict(bones=len(ref),frames=39,maximumError=max(errors),idleGap=gap)
print(report,flush=True)
assert max(errors)<.002 and gap<.002
(d/'verified.json').write_text(json.dumps(report,indent=2))
