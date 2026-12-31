import bpy,math
from pathlib import Path
from mathutils import Vector as V
root=Path(__file__).parent
import json
bpy.ops.wm.open_mainfile(filepath=str(root.parent/'RootHall'/'RootHall.blend'))
sc=bpy.context.scene;sc.frame_set(1)
for o in list(sc.objects):o.animation_data_clear()
with bpy.data.libraries.load(str(root/'Cutter.blend')) as (src,dst):
 dst.objects=['Cutter','CutterRig'];dst.actions=['Remember','Hone','Fell','Break','Release']
for o in dst.objects:sc.collection.objects.link(o)
rig=dst.objects[1];rig.location=(1.4,1.58,0)
# World-scale player proxies from current Unity skinned guard, one snapshot per player.
for i in range(2):
 with bpy.data.libraries.load(str(root.parents[1]/'OpeningCast'/'Recovery'/'ReformPreview.blend')) as (src,dst):
  dst.objects=['Armature','EchoGuard','Greatsword']
 for o in dst.objects:sc.collection.objects.link(o)
 guard=dst.objects[0]
 # Preview has shader reveal. Freeze the end pose via NLA strip.
 a=guard.animation_data.action
 guard.animation_data_clear()
 guard.animation_data_create()

 hold=guard.animation_data.nla_tracks.new().strips.new('Idle',-22,a)
 guard.location=((-1.22,-.69,0),(2.22,-.84,0))[i]
 guard.rotation_euler.z+=(-.36,1.1)[i]
 for o in dst.objects[1:]:
  for m in o.data.materials:
   if m and m.node_tree:
    m.node_tree.animation_data_clear()
    for node in m.node_tree.nodes:
     if node.type=='MATH' and node.operation=='LESS_THAN':node.inputs[1].default_value=-.5
 bpy.ops.mesh.primitive_torus_add(major_radius=.46,minor_radius=.032,location=guard.location+V((0,0,.068)))
 m=bpy.data.materials.new('Ring');m.use_nodes=True
 b=m.node_tree.nodes.get('Principled BSDF')
 b.inputs['Emission Color'].default_value=[(1,.44,.08,1),(.02,.78,1,1)][i];b.inputs['Emission Strength'].default_value=2.5
 bpy.context.object.data.materials.append(m)
cam=sc.camera
cam.location=(.1,-7.2,5.2);cam.data.lens=37
cam.rotation_euler=(V((0,1.1,.48))-cam.location).to_track_quat('-Z','Y').to_euler()
sc.render.resolution_x=1280;sc.render.resolution_y=720;sc.render.resolution_percentage=64
sc.cycles.samples=2
rig.animation_data_clear();track=rig.animation_data_create().nla_tracks.new()
start=1
for n,d in [('Remember',37),('Hone',39),('Fell',58),('Fell',31),('Break',31),('Release',42)]:
 a=bpy.data.actions[n];strip=track.strips.new(n,start,a);strip.action_frame_end=d+1;strip.frame_end=start+d
 start+=d
sc.frame_end=start
data=json.loads((root/'contact.json').read_text())
# Attacking edge only. A thin swept ribbon represents the past three blade samples.
hot=bpy.data.materials.new('StrikeCue');hot.use_nodes=True
shader=hot.node_tree.nodes.get('Principled BSDF');shader.inputs['Base Color'].default_value=(1,.025,.008,1)
shader.inputs['Emission Color'].default_value=(1,.01,.002,1);shader.inputs['Emission Strength'].default_value=2
for offset,end in [(76,37),(134,32)]:
 for f in range(27,end):
  pts=[]
  for j in (f,f+1):
   _,x,z,y=data['Fell'][j-1];pts.extend([(x*.82,-y*.82,z+.015),(x,-y,z)])
  me=bpy.data.meshes.new('Ribbon');me.from_pydata(pts,[],[(0,1,3,2)]);me.materials.append(hot)
  obj=bpy.data.objects.new('Committed',me);sc.collection.objects.link(obj)
  obj.location=rig.location
  for frame,v in [(f,True),(f+1,False),(min(end+1,f+4),True)]:
   obj.hide_render=v;obj.keyframe_insert(data_path='hide_render',frame=offset+frame)
bpy.ops.object.light_add(type='SUN',rotation=(-.78,-.25,.1));bpy.context.object.data.energy=1.8
for f in [103,108,113,171,225]:
 sc.frame_set(f);sc.render.filepath=str(root/f'Bank{f}.png');bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Bank.blend'),compress=True)

sc.render.resolution_percentage=35;sc.cycles.samples=1;sc.cycles.max_bounces=1
sc.frame_start=74;sc.frame_end=197
sc.render.image_settings.file_format='FFMPEG';sc.render.ffmpeg.format='MPEG4';sc.render.ffmpeg.codec='H264';sc.render.filepath=str(root/'Interrupt.mp4')
bpy.ops.render.render(animation=True)
