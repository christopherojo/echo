import bpy,math
from pathlib import Path
from mathutils import Vector as V
root=Path(__file__).parent
base=root.parent/'MirrorRay'
bpy.ops.wm.open_mainfile(filepath=str(base/'MirrorRay.blend'))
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
import json
from math import radians,cos,sin
relay=json.loads((base/'relays.json').read_text())
# World root X, Z relative to centre and clockwise yaw. Each segment starts at the previous end.
route=[
 ('Glide',(-.62,1.04,-22),'drift away'),
 ('Scythe',(.68,-.75,-22),'rake east'),
 ('Glide',(.35,-.6,70),'turn broadside'),
 ('Breach',(-1.34,-.6,70),'cut across'),
 ('Expose',(-1.34,-.6,70),'recover'),
 ('Glide',(.32,-.7,180),'reverse'),
 ('Scythe',(-.88,.86,180),'rake west'),
 ('Glide',(-.31,.96,291),'bank back'),
 ('Breach',(1.26,.96,291),'return breach'),
 ('Expose',(1.26,.96,291),'recover'),
 ('Glide',(0,0,360),'reset')]
sc.render.fps=30;sc.cycles.samples=2;sc.render.resolution_percentage=50
sc.camera.data.lens=26
composite=bpy.data.actions.new('TidalTurn')
rows=[];prev=(0,0,0)
for idx,(name,end,label) in enumerate(route):
 a=bpy.data.actions[name];a.use_fake_user=True
 start=len(rows)+1;total=len(relay[name])
 for f,left,right in relay[name]:
  u=(f-1)/(total-1)
  if name=='Scythe':u=min(1,max(0,(f-20)/21))
  if name=='Breach':u=min(1,max(0,(f-22)/28))
  u=u*u*(3-2*u)
  x,z,yaw=[l+(r-l)*u for l,r in zip(prev,end)]
  x+=.8;z+=30.75;t=radians(yaw)
  def world(pt):
   dx,h,dz=pt
   return [round(x+dx*cos(t)-dz*sin(t),4),round(.55+h,4),round(z-dx*sin(t)-dz*cos(t),4)]
  pair=[world(left),world(right)]
  assert all(-7.2<p[0]<8.8 and 22.75<p[2]<38.75 for p in pair)
  k=len(rows)+1
  rows.append(dict(frame=k,clip=name,local=f,root=[round(x,4),.55,round(z,4)],yaw=round(yaw,3),relays=pair))
  for c in a.fcurves:
   curve=composite.fcurves.find(c.data_path,index=c.array_index) or composite.fcurves.new(c.data_path,index=c.array_index)
   curve.keyframe_points.insert(k,c.evaluate(f),options={'FAST'})
  for path,values in [('location',(x,z,.55)),('rotation_euler',(0,0,-t))]:
   for j,val in enumerate(values):
    curve=composite.fcurves.find(path,index=j) or composite.fcurves.new(path,index=j)
    curve.keyframe_points.insert(k,val,options={'FAST'})
 sc.timeline_markers.new(label,frame=start)
 prev=end
for c in composite.fcurves:c.update()
rig.animation_data.action=composite;sc.frame_start=1;sc.frame_end=len(rows)
for r in rows:
 sc.frame_set(r['frame'])
 for i,side in enumerate((-1,1)):
  j=4;k=(j+.29)/6
  bone=rig.pose.bones['Fin'+str(side)+'_4']
  local=V((side*(1.03+(j+.29)*1.05),-1.38+3.15*k**1.6+.29*(3.54*(1-k)+.11),.113+.15*sin(.29*math.pi)-.38*k*k))-bone.bone.head_local
  assert (rig.matrix_world@bone.matrix@local-V(r['relays'][i]).xzy).length<.001,(r,side)
assert (V(rows[0]['relays'][0])-V(rows[-1]['relays'][0])).length<.001
(root/'route.json').write_text(json.dumps(rows))
for f in [81,205,360,469]:
 sc.frame_set(f);sc.render.filepath=str(root/('Turn%d.png'%f));bpy.ops.render.render(write_still=True)
sc.frame_set(1)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'TidalTurn.blend'),compress=True)
print('PASS',len(rows))
