import bpy,math
from pathlib import Path
from mathutils import Vector as V
root=Path(__file__).parent
bpy.ops.wm.open_mainfile(filepath=str(root/'MirrorRay.blend'))
sc=bpy.context.scene;rig=bpy.data.objects['MirrorRig']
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
 guard.location=((-4.71,28.6,.61),(6.31,28.6,.61))[i]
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
sc.cycles.samples=2
for name,f in [('Breach',22),('Scythe',32),('Expose',24)]:
 rig.animation_data.action=bpy.data.actions[name];sc.frame_set(f)
 sc.render.filepath=str(root/('Duo'+name+'.png'));bpy.ops.render.render(write_still=True)
