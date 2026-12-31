from pathlib import Path
import bpy,math,json
from mathutils import Vector as V
root=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
s=bpy.context.scene;s.render.fps=30;s.frame_start=1;s.frame_end=240
kit={};rows=[]
for source,names in [('Greenwood/RootHall/RootHall','RH_Island RH_MillArch RH_Gate'),('OrchardCrossing/OrchardCrossing','OC_MillWheel OC_HarvestBasket OC_FallenPears OC_PearTree OC_Parapet')]:
 with bpy.data.libraries.load(str(root.parents[1]/(source+'.blend'))) as (a,b):
  b.objects=[next(n for n in sorted(a.objects) if n.startswith(k)) for k in names.split()]
 kit.update(zip(names.split(),[o.data for o in b.objects]))
def put(k,x,z,y=0,angle=0,size=1):
 o=bpy.data.objects.new(side+'_'+k,kit[k]);s.collection.objects.link(o)
 o.location=(x+offset,z,y);o.rotation_euler.z=math.radians(-angle);o.scale=(size,)*3
 rows.append([side,k,x,y,z,angle,size])
 return o
for side,offset,sign in [('Hall',0,-1),('Mill',36,1)]:
 # local +X runs away from mill, west from hall
 for j in range(2):
  put('RH_Island',sign*(3+6*j),0)
  for i in [-1,1]:
   for h in [1.5,4.5]:put('OC_Parapet',sign*(h+6*j),i*2.8,0,0,.64)
 if side=='Hall':put('RH_Island',3,0)
 throat=2 if side=='Hall' else 4
 put('RH_MillArch',throat,0,0,90)
 gate=put('RH_Gate',throat,0,0,90)
 for f,h in [(1,0),(31,0),(61,-3),(240,-3)]:
  gate.location.z=h;gate.keyframe_insert('location',frame=f)
 put('OC_PearTree',sign*10,2.8,-.15,0,.58)
 put('OC_HarvestBasket',sign*7,-2)
 put('OC_FallenPears',sign*6,-1.95)
 wheel=put('OC_MillWheel',sign*9,-4,-.5,0,.86)
 for f,v in [(1,0),(31,0),(61,math.pi),(190,math.pi*2)]:
  wheel.rotation_euler.y=v;wheel.keyframe_insert('rotation_euler',frame=f)
 cam=bpy.data.objects.new(side,bpy.data.cameras.new(side));s.collection.objects.link(cam)
 cam.location=(offset+6*sign,-13,10);cam.data.lens=31
 cam.rotation_euler=(V((offset+6*sign,0,0))-cam.location).to_track_quat('-Z','Y').to_euler()
 if offset==0:s.camera=cam
 for f in ([1,181] if offset==0 else [101]):
  s.timeline_markers.new(side,frame=f).camera=cam
bpy.ops.object.light_add(type='SUN',rotation=(.6,-.45,.5));bpy.context.object.data.energy=3
s.world=bpy.data.worlds.new('Sky');s.world.color=(.34,.4,.44)
for a in bpy.context.screen.areas:
 if a.type=='VIEW_3D':a.spaces.active.region_3d.view_perspective='CAMERA'
s.frame_set(1)
(root/'landings.json').write_text(json.dumps(rows,indent=1))
path=str(root/'MillLink.blend')
bpy.ops.wm.save_as_mainfile(filepath=path,compress=True)
bpy.ops.wm.open_mainfile(filepath=path)
s=bpy.context.scene
assert not bpy.data.libraries
for f in range(1,241):
 s.frame_set(f)
 for name in ['Hall_RH_Gate','Mill_RH_Gate']:
  o=s.objects[name]
  top=max((o.matrix_world@V(p)).z for p in o.bound_box)
  if f<=31:assert top>2.5
  if f>=61:assert top<0
 assert s.camera.name==('Mill' if 101<=f<=180 else 'Hall')
print('PASS',len(rows))

