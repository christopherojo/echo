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
route=[('Glide',(.59,4.7,0),'Skim the wall'),('Scythe',(.59,-5.25,0),'Cut downstage'),('Glide',(.2,-2.6,0),'Draw back'),('Breach',(0,0,0),'Drive wake outward'),('Expose',(0,0,0),'Break relay to cancel'),('Glide',(0,0,0),'Clear')]
sc.render.fps=30;sc.cycles.samples=2;sc.render.resolution_percentage=50
sc.camera.data.lens=26
composite=bpy.data.actions.new('EdgePass')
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
# Short uneven crest thrown out to the east wall. Salt and foam separate on rebound.
import random
rng=random.Random(18)
mats=[]
for name,rgb in [('Sea glass',(.03,.52,.66,1)),('Ice',(.38,.82,.85,1)),('Salt',(.92,1,1,1))]:
 m=bpy.data.materials.new(name);m.diffuse_color=rgb;mats.append(m)
parts=[]
for j in range(25):
 y=(j-12)*.22;h=.28+.63*cos(y*.51)**2
 for k in range(3):
  bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=(.19*k+rng.uniform(-.08,.08),y,h*[.18,.49,1.14][k]))
  o=bpy.context.object;parts.append(o);o.scale=[(.38,.32,h*.48),(.24,.23,h*.44),(.06,.07,rng.uniform(.04,.15))][k]
  o.rotation_euler.y=.46;o.data.materials.append(mats[k])
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.ops.object.join();wave=bpy.context.object
bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
wave.name='BrokenCrest'
bpy.ops.export_scene.fbx(filepath=str(root/'BrokenCrest.fbx'),use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False,use_triangles=True)
tri=len(wave.data.polygons)
def crest(f,cancel):
 if f<205:return (0,.001,0)
 if f<=225:return (1.6+6.6*(f-205)/20,.12+.87*(f-205)/20,0)
 if f<=232:return (8.2,1+.53*sin(math.pi*(f-225)/7),math.pi*(f-225)/7)
 u=min(1,(f-232)/35)
 return (8.2-9.8*u, max(.001,min(1,(269-f)/6,(243-f)/6 if cancel else 1)),math.pi)
for r in rows:
 f=r['frame']
 for key,cancel in [('wake',False),('broken',True)]:
  x,h,a=crest(f,cancel)
  r[key]=dict(x=x,z=30.75,height=h,yaw=-math.degrees(a),active=233<=f<=262 and not(cancel and f>=237))
 if r['clip']=='Scythe':
  p=json.loads((base/'paths.json').read_text())['Scythe'][r['local']-1][3]
  r['wing']=[p[0]+r['root'][0],p[1]+.55,r['root'][2]-p[2]]
(root/'edge.json').write_text(json.dumps(rows))
for cancel in [False,True]:
 wave.animation_data_clear()
 for f in range(1,len(rows)+1):
  x,h,a=crest(f,cancel);wave.location=(x,30.75,.57);wave.scale=(min(1,h*4),min(1,h*5),h);wave.rotation_euler.z=a
  for k in ('location','scale','rotation_euler'):wave.keyframe_insert(k,frame=f)
 act=wave.animation_data.action;act.name='Interrupted' if cancel else 'Rebound';act.use_fake_user=True
 for f in ([246] if cancel else [81,228,246]):
  sc.frame_set(f);sc.render.filepath=str(root/(act.name+str(f)+'.png'));bpy.ops.render.render(write_still=True)
sc.frame_set(1);bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'EdgePass.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'BrokenCrest.fbx'))
assert len(bpy.context.selected_objects[0].data.polygons)==tri
print('PASS',len(rows),tri)
