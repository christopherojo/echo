"""Echo / Saltcoast Quay. Run in Blender 4.2 background mode. All dimensions in metres."""
import bpy, bmesh, random, math, sys, json
from math import pi, sin, cos
from mathutils import Vector as V, Matrix
from pathlib import Path
bpy.ops.wm.read_factory_settings(use_empty=True)
root=Path(__file__).resolve().parent
(root/'FBX').mkdir(exist_ok=True)
test='--preview' in sys.argv
sc=bpy.context.scene
sc.unit_settings.system='METRIC'
rng=random.Random(411)
tau=2*pi
palette=dict(turquoise="238e99",slate="42557b",salmon="cb664b",sand="d8b383",ocean="367da3",navy="264567",skin="ad6d47",blue="47799b",lime="f4d8ac",red="ad5541",dawn='ffd785',ice='9ce8ed',violet='d6a1ff',meadow='899059',goldcloth='d6923a',cliff='615678',pearl='efe2cd',ink='48384c',lilac='a480c5',mist='dac0ee',faint='b7a6d6',ghost='c697ff',water='93dafa',tile='735168',plaster='d6a77f',chalk='c3ada4',stone='a08c92',pale='ac9898',cool='908293',ash='908481',joint='716769',
 brass='dca956',bright='ffe097',bronze='905a33',oak='935e40',wood='744636',bark='4c3330',
 moss='84904b',leaf='b1b94e',pear='ead069',bud='c4677c',bloom='ed939e',petal='ffc7be',
 root='412d45',vein='d3a1ff',river='4e969c',foam='bde0d9')
mats={}
for name,h in palette.items():
 m=bpy.data.materials.new('QM_'+name)
 rgb=[((int(h[i:i+2],16)/255+.055)/1.055)**2.4 for i in (0,2,4)]
 m.diffuse_color=(*rgb,1);m.use_nodes=True
 bs=m.node_tree.nodes.get('Principled BSDF')
 bs.inputs['Base Color'].default_value=m.diffuse_color
 bs.inputs['Roughness'].default_value=.76
 if name in ('brass','bronze','bright'):
  bs.inputs['Metallic'].default_value=.38;bs.inputs['Roughness'].default_value=.36
 if name=='vein':
  bs.inputs['Emission Color'].default_value=m.diffuse_color
  bs.inputs['Emission Strength'].default_value=2.5
 mats[name]=m
def col(n):
 c=bpy.data.collections.new(n);sc.collection.children.link(c);return c
kit=col('00   New modules')
demo=col('01   Market')
studio=col('03   Studio')
items={};spec={}
def begin():
 global bm,slots
 bm=bmesh.new();slots=[]
def part(v,f,m,b=0):
 if m not in slots:slots.append(m)
 pts=[bm.verts.new(p) for p in v]
 faces=[bm.faces.new([pts[i] for i in face]) for face in f]
 for face in faces:face.material_index=slots.index(m)
 bmesh.ops.recalc_face_normals(bm,faces=faces)
 if b:
  bmesh.ops.bevel(bm,geom=pts+list({e for p in pts for e in p.link_edges}),offset=b,segments=1,affect='EDGES',clamp_overlap=True)
def prism(a,c,m,b=0):
 n=len(a);part(a+c,[tuple(range(n)),tuple(range(n,n*2))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],m,b)
def box(loc,d,m,b=.025,rot=None):
 x,y,z=[q/2 for q in d];r=rot or Matrix.Identity(3)
 prism(*[[V(loc)+r@V((i*x,j*y,h)) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]] for h in [-z,z]],m,b)
def rod(a,c,r,m,t=None,n=8,b=0):
 u=V(a);v=V(c);z=(v-u).normalized();x=z.orthogonal().normalized();y=z.cross(x)
 prism(*[[p+w*(cos(i*tau/n)*x+sin(i*tau/n)*y) for i in range(n)] for p,w in [(u,r),(v,t if t!=None else r)]],m,b)
def ball(p,d,m,sub=1):
 if m not in slots:slots.append(m)
 verts=bmesh.ops.create_icosphere(bm,subdivisions=sub,radius=1)['verts']
 for v in verts:v.co=V(p)+V([a*s for a,s in zip(v.co,d)])
 for f in {f for v in verts for f in v.link_faces}:f.material_index=slots.index(m)
def finish(name,pivot):
 me=bpy.data.meshes.new('QM_'+name)
 for s in slots:me.materials.append(mats[s])
 bm.to_mesh(me);bm.free();me.update()
 assert not me.validate(),name
 o=bpy.data.objects.new(me.name,me);kit.objects.link(o);items[name]=o
 me.calc_loop_triangles()
 spec[name]=dict(pivot=pivot,triangles=len(me.loop_triangles),bounds_m=[[round(fn(v.co[i] for v in me.vertices),4) for i in range(3)] for fn in (min,max)],materials=slots)
def stone():return rng.choice(['stone','pale','cool','stone','pale'])

def limb(path,r,m='bark',n=7):
 path=list(map(V,path));rings=[]
 for i,p in enumerate(path):
  d=(path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized()
  u=d.orthogonal().normalized() if not i else (u-d*d.dot(u)).normalized()
  v=d.cross(u)
  rings.extend(p+r[i]*(u*cos(j*tau/n)+v*sin(j*tau/n)) for j in range(n))
 k=len(rings)
 part(rings,[tuple(range(n)),tuple(range(k-n,k))]+[(i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j) for i in range(len(path)-1) for j in range(n)],m)
def export(objects,file):
 bpy.ops.object.select_all(action='DESELECT')
 for o in objects:o.select_set(True)
 bpy.ops.export_scene.fbx(filepath=str(file),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_space_transform=True,bake_anim=False,use_triangles=True)
turn=Matrix.Rotation(pi,4,'Z')


def rz(t):return Matrix.Rotation(t,3,'Z')
def rx(t):return Matrix.Rotation(t,3,'X')
def ry(t):return Matrix.Rotation(t,3,'Y')
def end(n):finish(n,'base centre')
def pole(x,y,z,h,r,m,t=None,n=10):rod((x,y,z),(x,y,z+h),r,m,t,n)
def rim(x,y,z,r,w,m):
 pole(x,y,z,w,r,m)
def ring(c,r,w,m,rot=Matrix.Identity(3),count=16):
 p=[V(c)+rot@V((r*cos(i*tau/count),r*sin(i*tau/count),0)) for i in range(count)]
 for a,b in zip(p,p[1:]+p[:1]):rod(a,b,w,m,n=5)
begin()
for x in [-.5,.5]:
 for y in [-.5,.5]:box((x,y,-.21),(1,1,.42),rng.choice(['pale','chalk','ash']),.018)
end('Square')
begin()
for x in [-.5,.5]:
 box((x,0,-.96),(.996,1.96,1.88),'stone')
 box((x,0,.09),(.995,2,.18),'chalk')
end('Quay')
begin()
pole(0,0,-1.86,2.61,.19,'wood')
pole(0,0,.69,.12,.216,'brass')
for j in range(3):ring((0,0,.33+j*.066),.211,.034,'sand')
end('Bollard')
begin()
box((0,0,-.23),(56,58,.44),'turquoise',0)
for i in range(490):
 ball((rng.uniform(-27,27),rng.uniform(-28,28),0),(.08,rng.uniform(.17,.64),.021),'water' if i%4 else 'foam')
end('Water')
begin()
box((0,2.4,2.39),(5.92,4.8,4.78),'lime')
for s in [-1,1]:
 for j in range(6):
  u=(j+.5)*.54
  box((u*s,2.34,6.67-u*.59),(.693,5.65,.156),'slate' if j%3 else 'navy',.036,ry(.535*s))
 for x in [1.36,2.35]:
  box((s*x,-.025,3.59),(.7,.16,1.14),'navy')
  for m in [-1,1]:box((s*x+m*.29,-.146,3.59),(.19,.14,1.21),'blue')
  box((s*x,-.18,3.02),(.9,.31,.1),'chalk')
 for z in [.32,.89,1.46,2.03,2.6,3.17,3.74,4.31]:
  box((s*2.81,-.053,z),(.4,.23,.53),'chalk')
 for i in range(4):box((s*(.81+i*.62),-.08,.26),(.6,.23,.52),'pale')
prism(*[[(-3,y,4.71),(3,y,4.71),(0,y,6.55)] for y in [0,4.8]],'lime')
for i in range(8):box(((i-3.5)*.18,-.089,1.14),(.177,.22,2.28),'blue',.01)
box((0,-.22,2.31),(1.81,.4,.19),'oak')
ball((.54,-.238,1.15),(.072,)*3,'brass')
end('Store')
begin()
for j in range(12):
 x=(j-5.5)*.31;m='blue' if j%2 else 'pearl'
 box((x,-1.17,2.86),(.309,2.64,.09),m,.016,rx(.22))
 box((x,-2.445,2.449),(.307,.084,.31),m)
 ball((x,-2.446,2.307),(.153,.041,.123),m)
for s in [-1,1]:pole(s*1.74,-2.35,0,2.61,.058,'wood')
end('Canvas')
def fish(x,y,z):
 ball((x,y,z),(.108,.359,.109),'blue',2)
 ball((x+.05,y,z+.037),(.075,.289,.076),'foam')
 rod((x,y+.245,z),(x,y+.44,z),.035,'navy',.126,3)
 ball((x,y-.22,z+.084),(.026,)*3,'ink')
begin()
box((0,0,.848),(3.25,1.12,.136),'oak')
for s in [-1,1]:
 for j in [-1,1]:box((s*1.43,j*.421,.408),(.15,.15,.81),'wood')
 box((s*1.57,0,1),(.1,1.13,.19),'wood')
 box((0,.53*s,1),(3.19,.072,.17),'wood')
for i in range(10):fish(-1.29+i*.283,0,1.026)
end('Catch')
begin()
for j in range(12):
 t=tau*j/12;box((.414*cos(t),.414*sin(t),.445),(.083,.219,.89),'oak' if j%2 else 'wood',.009,rz(t))
for z in [.09,.67,.84]:ring((0,0,z),.45,.041,'bronze')
pole(0,0,.79,.21,.409,'pearl',.052)
end('Salt')
begin()
for s in [-1,1]:pole(s*1.51,0,0,2.75,.071,'wood')
for i in range(13):
 x=-1.5+i*.25
 def pt(x,t):return (x,-.14*sin(t*pi),2.51-.62*(1-(x/1.5)**2)-1.37*t)
 for j in range(6):
  if i<12:
   for k in [0,1]:rod(pt(x+k*.25,j/6),pt(x+(1-k)*.25,(j+1)/6),.013,'sand',n=4)
 if i%2==0:ball(pt(x,0),(.082,)*3,'salmon')
end('Net')
begin()
for s in [-1,1]:
 for i in range(12):
  def rail(k):return V((s*1.08*sin(pi*k/12),-3.1+k*6.2/12,.54+.39*cos(pi*k/6)))
  a,b=rail(i),rail(i+1)
  rod(a,b,.081,'sand')
  prism(*[[v+V((0,0,-.07)) for v in (a,b,b-V((.12*s,0,1)),a-V((.12*s,0,1)))] for a,b in [(a,b),(a+V((.08*s,0,0)),b+V((.08*s,0,0)))]],'wood')
for j in [-1,0,1]:box((0,j*1.12,.22),(1.79,.35,.112),'oak')
pole(0,0,.16,4.62,.063,'wood')
prism(*[[(x,.1,.86),(x,.1,4.63),(x,2.19,1.12)] for x in [-.046,.046]],'pearl')
for j in range(4):rod((.064,.086,1.2+j*.71),(.064,1.97-j*.424,1.39+j*.71),.067,'turquoise')
end('Skiff')
begin()
for j in range(5):box((0,.32*j,.077*(j+1)),(5,.34,.154*(j+1)),'chalk')
end('Steps')
begin()
box((0,0,.376),(6,5,.75),'pale')
for i in [-1,1]:
 box((i*2.76,0,1.21),(.45,5,.93),'chalk')
 pole(i*2.25,1.86,.75,3.44,.26,'pearl')
 box((i*2.25,1.86,4.17),(.74,.74,.27),'chalk')
box((0,1.86,4.51),(5.7,.74,.45),'slate')
ring((0,1.42,3.98),.51,.085,'brass',rx(pi/2))
for s in [-1,1]:rod((0,1.41,3.56),(.32*s,1.41,4.32),.052,'bright')
end('SaltGate')
for n,o in items.items():
 o.data.transform(turn);export([o],root/'FBX'/(o.name+'.fbx'));o.data.transform(turn.inverted())
placements=[]
def put(n,x,y,z=0,a=0):
 o=bpy.data.objects.new('QM_'+n,items[n].data);demo.objects.link(o)
 o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(module='QM_'+n,position=[x,z,y],yaw=-math.degrees(a)))
for y in range(309,340,2):
 for x in range(5,18,2):put('Square',x,y)
 put('Quay',19,y)
 if y%4==1:put('Bollard',18.59,y)
for y in range(311,340,6):put('Store',4,y,0,pi/2)
for y in [315,321,333]:
 put('Canvas',4.32,y,0,pi/2)
 put('Catch',6.45,y,0,pi/2)
 for j in range(2):put('Salt',5.27+j,y+2.24)
for y in [311,325,336]:
 put('Net',17.28,y,0,-pi/2)
 for x in [16,17]:put('Salt',x,y-1.24)
for y in [317,331]:put('Skiff',21.78,y,-.96,.12)
put('Water',47,324,-1.24)
put('Steps',12,333.06)
put('SaltGate',12,337)
for x in [5.5,7,16.6]:put('Salt',x,337)
put('Catch',15.47,319,0,-pi/2)
bpy.context.view_layer.update()
for o in demo.objects:o.matrix_world=turn@o.matrix_world
bpy.context.view_layer.update();export(demo.objects,root/'Market.fbx')
for o in demo.objects:o.matrix_world=turn.inverted()@o.matrix_world
bpy.context.view_layer.update()
(root/'modules.json').write_text(json.dumps(dict(unity=placements,modules=spec,palette=palette),indent=2))
kit.hide_render=kit.hide_viewport=True
# One skinned mesh per actor. Give each rigid sculpted section its own pivot.
actors=col('02   Performers')
actor_data={}
units={}
sc.render.fps=30
sc.frame_end=121
(root/'Actors').mkdir(exist_ok=True)
def start():
 global bones,weights
 begin();bones={};weights=bm.verts.layers.int.new('binding')
def bone(name,p,parent=None):
 bones[name]=(p,parent)
 for v in bm.verts:
  if not v[weights]:v[weights]=len(bones)
def bind(name,clip,duration,pose,scale=1):
 global bm
 bm.verts.index_update()
 groups={key:[] for key in bones}
 keys=list(bones)
 for v in bm.verts:
  assert v[weights]>0
  groups[keys[v[weights]-1]].append(v.index)
  v.co*=scale
 finish(name,'actor origin')
 body=items.pop(name);kit.objects.unlink(body);actors.objects.link(body)
 rig=bpy.data.objects.new(name,bpy.data.armatures.new(name+'Rig'));actors.objects.link(rig)
 bpy.context.view_layer.objects.active=rig
 bpy.ops.object.mode_set(mode='EDIT')
 for key,(p,parent) in bones.items():
  b=rig.data.edit_bones.new(key);b.head=V(p)*scale;b.tail=b.head+V((0,0,.13))
  if parent:b.parent=rig.data.edit_bones[parent]
 bpy.ops.object.mode_set(mode='OBJECT')
 for key,indices in groups.items():
  if indices:body.vertex_groups.new(name=key).add(indices,1,'REPLACE')
 mod=body.modifiers.new('Pose','ARMATURE');mod.object=rig;body.parent=rig
 rig.animation_data_create();act=bpy.data.actions.new(name+'_'+clip);rig.animation_data.action=act
 for j in range(duration+1):
  frame=1+j
  for key,b in rig.pose.bones.items():
   b.rotation_mode='XYZ';b.rotation_euler=(0,0,0);b.location=(0,0,0)
  pose(rig.pose.bones,j)
  for b in rig.pose.bones:
   b.keyframe_insert('rotation_euler',frame=frame)
   b.keyframe_insert('location',frame=frame)
 for fc in act.fcurves:
  for k in fc.keyframe_points:k.interpolation='LINEAR'
 sc.frame_end=duration+1
 sc.frame_set(1)
 bpy.ops.object.select_all(action='DESELECT')
 body.select_set(True);rig.select_set(True)
 bpy.ops.export_scene.fbx(filepath=str(root/'Actors'/(name+'.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0)
 actor_data[name]=dict(clip=act.name,frames=duration+1,fps=30,bones=len(bones),**spec.pop(name))

 units[name]=(rig,body)
for name in ['Fishmonger','Porter']:
 live=True
 coat='navy' if name=='Fishmonger' else 'salmon'
 start();bone('Root',(0,0,0))
 pole(0,0,.59,.52,.34,coat,.22)
 pole(0,0,.91,.51,.199,'pearl',.305)
 pole(0,0,.89,.104,.262,'wood')
 box((0,-.25,.94),(.163,.065,.108),'brass')
 pole(0,0,1.32,.18,.263,coat,.143)
 bone('Torso',(0,0,.9),'Root')
 ball((0,0,1.63),(.19,.18,.23),'skin' if live else 'ink',2)
 if live:
  ball((0,-.169,1.605),(.044,.046,.061),'skin')
  for s in [-1,1]:ball((s*.077,-.161,1.66),(.021,.021,.021),'ink')
 pole(0,0,1.71,.164,.236,coat,.143)
 pole(0,0,1.686,.049,.28,'sand',.261)
 if not live:
  pole(0,0,1.87,.33,.084,coat,.031)
  box((0,-.175,1.619),(.211,.044,.045),'bright')
 bone('Head',(0,0,1.42),'Torso')
 for s,tag in [(-1,'L'),(1,'R')]:
  a=(s*.146,0,.813);k=(s*.156,-.041,.466);f=(s*.157,0,.123)
  rod(a,k,.122,'ink',.09);bone('Thigh'+tag,a,'Root')
  rod(k,f,.11,'wood',.081)
  box((s*.157,-.056,.099),(.186,.323,.184),'ink',.042)
  bone('Shin'+tag,k,'Thigh'+tag)
  a=(s*.292,0,1.337);e=(s*.35,-.05,1.048);h=(s*.36,-.342,1.119)
  ball(a,(.15,.164,.143),'chalk',2);rod(a,e,.11,coat,.085)
  bone('Arm'+tag,a,'Torso')
  rod(e,h,.091,'wood',.066);ball(h,(.089,)*3,'skin')
  bone('Wrist'+tag,e,'Arm'+tag)
 def react(p,t):
  u=min(1,max(0,(t-5)/17))
  v=min(1,max(0,(t-15)/19))
  port=name=='Porter'
  p['Head'].rotation_euler.y=(.82 if port else -.84)*u
  p['Head'].rotation_euler.x=.25*(1-u)
  p['Torso'].rotation_euler.y=(.53 if port else -.52)*v
  p['Torso'].rotation_euler.x=.17*(1-v)
  p['ArmL'].rotation_euler.x=.92*v if port else -.62*v
  p['WristL'].rotation_euler.x=-.36*v if port else -.27*v
  p['ArmR'].rotation_euler.x=-.51*v if port else .34*sin(v*pi)
 bind(name,'Hail' if name=='Porter' else 'LookUp',45,react)
 rig,body=units[name]
 x,y,a=(5.56,315,pi/2) if name=='Fishmonger' else (16.46,319,-pi/2)
 rig.location=(x,y,0);rig.rotation_euler.z=a
 actor_data[name].update(position=[x,0,y],yaw=-math.degrees(a))
(root/'actors.json').write_text(json.dumps(actor_data,indent=2))
sc.frame_set(36)
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
for name,pos,aim in [('Quay',(12,305,10),(12,319,.5)),('Market',(14,310,6),(8,318,.8)),('Gate',(11,324,8),(12,335,1))]:
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=27;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Market.blend'),compress=True)
