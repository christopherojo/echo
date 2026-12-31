"""Fit a temporary broken paving rim around the current +Y Hare."""
from pathlib import Path
import bpy, numpy as np, math, json, random
from mathutils import Vector
out=Path(__file__).resolve().parent
src=out.parents[2]/'Claude'/'MillHare'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(src/'MillHare.fbx'),anim_offset=0)
sc=bpy.context.scene
arm,=[o for o in sc.objects if o.type=='ARMATURE']
mesh,=[o for o in sc.objects if o.type=='MESH']
acts={a.name.split('|')[-1]:a for a in bpy.data.actions}
assert len(acts)==7 and mesh.find_armature()==arm
# FBX importer infers connected bones and can suppress Body translation.
bpy.context.view_layer.objects.active=arm
bpy.ops.object.mode_set(mode='EDIT')
arm.data.edit_bones['Body'].use_connect=False
bpy.ops.object.mode_set(mode='OBJECT')
def sample(action,f):
    arm.animation_data.action=acts[action]
    sc.frame_set(round(acts[action].frame_range[0])+f)
    obj=mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
    co=np.empty(len(obj.data.vertices)*3,dtype=np.float32)
    obj.data.vertices.foreach_get('co',co)
    m=np.array(obj.matrix_world)
    return co.reshape(-1,3)@m[:3,:3].T+m[:3,3]
idle=sample('Idle',0)
frames=[sample('Emerge',f) for f in range(55)]
near=np.concatenate([v[(v[:,2]>-.08)&(v[:,2]<.26)] for v in frames])
radii=np.max(np.abs(near[:,:2]),axis=0)
radii*=np.max(np.linalg.norm(near[:,:2]/radii,axis=1))
radii+=.10
report=dict(top={i:round(float(frames[i][:,2].max()),3) for i in [0,10,24,31,38,42,47,54]},
            innerRadii=radii.tolist(),idleDelta=float(np.linalg.norm(frames[-1]-idle,axis=1).max()),
            defeatDelta=float(np.linalg.norm(sample('Defeat',0)-idle,axis=1).max()))
print(report,flush=True)
assert frames[0][:,2].max()<.22 and frames[10][:,2].max()>0
assert max(report['idleDelta'],report['defeatDelta'])<.04
wrapper=bpy.data.objects.new('VisualOffset',None);sc.collection.objects.link(wrapper)
for o in (mesh,arm):
    if o.parent is None:o.parent=wrapper
for f,h in [(0,-.22),(10,0)]:
    wrapper.location.z=h;wrapper.keyframe_insert('location',frame=f)
report['correctedStartTop']=round(float(sample('Emerge',0)[:,2].max()),3)
assert report['correctedStartTop']<0
sample('Emerge',0)
rng=random.Random(402)
def mat(name,c):
    m=bpy.data.materials.new(name);m.diffuse_color=(*c,1);return m
mats=[mat('Fracture',(.109,.074,.082)),mat('Slate',(.26,.22,.25)),mat('Paving',(.42,.36,.33))]
verts=[];faces=[];ids=[]
for j in range(36):
    a=j*math.tau/36
    b=a+math.tau/36*rng.uniform(.8,.99)
    w=rng.uniform(.18,.39);h=rng.uniform(.085,.205)
    i=len(verts)
    for z in [-.09,h]:
        for t,r in [(a,0),(a,w),(b,w),(b,0)]:
            verts.append(((radii[0]+r)*math.cos(t),(radii[1]+r)*math.sin(t),z*(.33 if r else 1)))
    for k,face in enumerate([(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]):
        faces.append(tuple(i+n for n in face));ids.append(rng.choice([1,1,2]) if k==1 else 0)
data=bpy.data.meshes.new('BurrowRimV2');data.from_pydata(verts,[],faces)
rim=bpy.data.objects.new('BurrowRimV2',data);sc.collection.objects.link(rim)
for m in mats:data.materials.append(m)
for p,j in zip(data.polygons,ids):p.material_index=j
bpy.ops.object.select_all(action='DESELECT');rim.select_set(True);bpy.context.view_layer.objects.active=rim
bev=rim.modifiers.new('Worn corners','BEVEL');bev.width=.014;bev.segments=1
bpy.ops.object.modifier_apply(modifier=bev.name)
file=out/'BurrowRimV2.fbx'
bpy.ops.export_scene.fbx(filepath=str(file),use_selection=True,bake_anim=False,apply_scale_options='FBX_SCALE_UNITS')
for f,h in [(0,-.24),(10,-.075),(24,0),(42,.012),(54,-.24)]:
    rim.location.z=h;rim.keyframe_insert('location',frame=f)
bpy.ops.mesh.primitive_plane_add(size=40);bpy.context.object.data.materials.append(mat('Court',(.31,.26,.29)))
sc.world=bpy.data.worlds.new('Dusk');sc.world.color=(.27,.21,.35)
bpy.ops.object.light_add(type='SUN',rotation=(.58,-.46,-.5));bpy.context.object.data.energy=3
bpy.ops.object.camera_add(location=(-5,-8,4.9));cam=bpy.context.object;sc.camera=cam
cam.rotation_euler=(Vector((0,0,1))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.lens=44
sc.render.engine='BLENDER_EEVEE_NEXT';sc.eevee.taa_render_samples=4
sc.render.resolution_x=768;sc.render.resolution_y=432;sc.render.resolution_percentage=100
sc.frame_start=0;sc.frame_end=54;sc.render.fps=30
sc.frame_set(24);bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Fit.blend'),compress=True)
for f in [10,24,38,42,47,54]:
    sc.frame_set(f);sc.render.filepath=str(out/f'fit-{f}.png');bpy.ops.render.render(write_still=True)
sc.render.image_settings.file_format='FFMPEG';sc.render.ffmpeg.format='MPEG4';sc.render.ffmpeg.codec='H264'
sc.render.filepath=str(out/'Fit.mp4');bpy.ops.render.render(animation=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(file))
o,=bpy.context.selected_objects
assert o.location.length<.001 and len(o.data.materials)==3
assert abs(o.dimensions.x-2*radii[0])<.85 and abs(o.dimensions.y-2*radii[1])<.85
(out/'verified.json').write_text(json.dumps(report,indent=2))
