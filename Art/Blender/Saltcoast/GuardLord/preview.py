import bpy,math
from pathlib import Path
from mathutils import Vector as V
root=Path(__file__).parent
bpy.ops.wm.open_mainfile(filepath=str(root.parent/'SeaCourt'/'SeaCourt.blend'))
sc=bpy.context.scene
with bpy.data.libraries.load(str(root/'GuardLord.blend')) as (src,dst):
 dst.objects=['GuardLord','TideKeeperRig']
 dst.actions=['Guard','Thrust','Sweep','Ward','BellBreak','Disarm']
for o in dst.objects:sc.collection.objects.link(o)
rig=dst.objects[1]
rig.location=(12,393.5,.75)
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
 guard.location=((10.85,390.4,.75),(14.65,392.4,.75))[i]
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
cam.location=(11.6,383.4,7.8);cam.data.lens=35
cam.rotation_euler=(V((12,393.2,1.15))-cam.location).to_track_quat('-Z','Y').to_euler()
sc.render.resolution_x=960;sc.render.resolution_y=540;sc.render.resolution_percentage=100
sc.cycles.samples=2;sc.render.fps=30
# Continuous action timeline with hold interrupted at full ward.
rig.animation_data_clear();track=rig.animation_data_create().nla_tracks.new()
start=1
for n,d in [('Guard',36),('Thrust',55),('Sweep',54),('Ward',30),('BellBreak',45),('Disarm',53)]:
 a=bpy.data.actions[n];strip=track.strips.new(n,start,a);strip.action_frame_end=d+1;strip.frame_end=start+d
 start+=d
sc.frame_end=start
for f in [56,61,114,119,125,165,214,274]:
 sc.frame_set(f);sc.render.filepath=str(root/f'Court{f}.png');bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Duel.blend'),compress=True)
sc.render.resolution_percentage=50;sc.cycles.samples=1
sc.render.image_settings.file_format='FFMPEG';sc.render.ffmpeg.format='MPEG4';sc.render.ffmpeg.codec='H264';sc.render.filepath=str(root/'Duel.mp4')
bpy.ops.render.render(animation=True)
