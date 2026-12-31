"""Echo / War Front and Saltcoast. Run in Blender 4.2 background mode. All dimensions in metres."""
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
palette=dict(sand="d8b383",ocean="367da3",navy="264567",skin="ad6d47",blue="47799b",lime="f4d8ac",red="ad5541",dawn='ffd785',ice='9ce8ed',violet='d6a1ff',meadow='899059',goldcloth='d6923a',cliff='615678',pearl='efe2cd',ink='48384c',lilac='a480c5',mist='dac0ee',faint='b7a6d6',ghost='c697ff',water='93dafa',tile='735168',plaster='d6a77f',chalk='c3ada4',stone='a08c92',pale='ac9898',cool='908293',ash='908481',joint='716769',
 brass='dca956',bright='ffe097',bronze='905a33',oak='935e40',wood='744636',bark='4c3330',
 moss='84904b',leaf='b1b94e',pear='ead069',bud='c4677c',bloom='ed939e',petal='ffc7be',
 root='412d45',vein='d3a1ff',river='4e969c',foam='bde0d9')
mats={}
for name,h in palette.items():
 m=bpy.data.materials.new('SC_'+name)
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
demo=col('01   Route')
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
 me=bpy.data.meshes.new('SC_'+name)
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
route=json.loads((root.parents[2]/'docs/gameplay/opening/mill-to-saltcoast.json').read_text())['sections']
begin()
box((0,0,-.21),(2,2,.42),'sand',0)
for i in range(6):
 x,y=[rng.uniform(-.9,.9) for j in range(2)]
 ball((x,y,.001),(.14,.062,.009),'plaster' if i%2 else 'chalk')
end('Track')
begin()
for i in [-.5,.5]:
 for j in [-.5,.5]:box((i,j,-.21),(1,1,.42),stone(),.018)
end('Paving')
begin()
box((0,0,-4.65),(2.01,2.01,8.7),'cliff',.08)
for j in range(3):
 x=-.7+.7*j
 pole(x,.15,-9,rng.uniform(7.8,8.9),.87,'ash' if j%2 else 'cool',.63,7)
box((0,0,-.27),(2.1,2.2,.52),'moss',.14)
for i in range(16):
 x,y=[rng.uniform(-.95,.95) for j in range(2)]
 rod((x,y,-.08),(x+.21,y,.22+rng.random()*.39),.078,'leaf' if i%3 else 'pear',.006,5)
end('Bluff')
begin()
for x in [-1,-.5,0,.5,1]:
 for d in [-1,1]:
  rod((x,d*.54,0),(x,-d*.54,1.26),.113,'wood')
  rod((x,-d*.54,1.26),(x,-d*.79,1.56),.113,'oak',.005)
rod((-1.37,0,.68),(1.37,0,.68),.136,'bark')
end('Stakes')
for name,m,trim in [('West','goldcloth','navy'),('East','navy','brass')]:
 begin()
 pole(0,0,0,3.86,.072,'oak')
 rod((-.72,0,3.36),(.72,0,3.36),.06,'brass')
 pole(0,0,3.82,.33,.102,'brass',.005)
 for i in range(9):
  x=.128*(i-4);h=1.85-.13*abs(i-4)
  box((x,-.12,3.32-h/2),(.13,.042,h),m,.004)
 for s in [-1,1]:
  for t in [-1,1]:rod((s*.33,-.16,2.54),(0,-.16,2.54+t*.43),.041,trim)
 if name=='East':rod((0,-.17,2.02),(0,-.17,3.05),.04,trim)
 end(name)
begin()
for s in [-1,1]:
 for i in range(6):box((3.5*s,0,.31+i*.62),(1.09,1.27,.62),stone(),.034)
 box((3.5*s,0,3.77),(1.34,1.47,.31),'chalk')
for i in range(19):
 t=pi*(i+.5)/19
 box((3.5*cos(t),0,3.91+3.5*sin(t)),(1.13,1.23,.618),'chalk' if i==9 else stone(),.034,ry(-t))
end('Arch')
begin()
pole(0,0,0,12,2.46,'pearl',1.41,16)
for z,r,m in [(0,2.6,'ash'),(4,2.26,'red'),(9,1.91,'red'),(12,2.17,'navy')]:pole(0,0,z,.61,r,m,n=16)
for z in [2,6,10]:box((0,-2.45+.089*z,z),(.56,.23,1.12),'navy')
pole(0,0,12.55,2,1.23,'bright',n=12)
for i in range(8):pole(1.25*cos(i*pi/4),1.25*sin(i*pi/4),12.5,2.1,.075,'navy')
pole(0,0,14.53,1.97,1.93,'red',.085)
end('Beacon')
begin()
for j in [-.5,.5]:box((j,0,.49),(.99,.64,.98),'chalk')
box((0,0,1.04),(2,.74,.18),'pale')
end('Rampart')
begin()
box((0,0,1.9),(4,5,3.8),'lime')
for s in [-1,1]:
 box((s*1.08,0,4.51),(2.69,5.42,.22),'red',.04,ry(.62*s))
 for h in [1.1,2.73]:box((s*.97,-2.5,h),(.64,.2,.93),'blue')
box((1,1.34,4.83),(.59,.61,2.19),'chalk')
end('Port')
begin()
box((0,0,-.33),(152,184,.6),'ocean',0)
for i in range(450):ball((rng.uniform(-69,69),rng.uniform(-80,80),0),(rng.uniform(.38,2),.08,.016),'water')
end('Sea')
begin()
rod((0,-3,.27),(0,3,.27),.96,'wood',.56,8)
pole(0,0,.45,7,.089,'wood')
for s in [-1,1]:
 prism(*[[(x,.05,1.56),(x,.05,6.97),(x,s*2.82,1.56)] for x in [-.04,.04]],'pearl' if s>0 else 'goldcloth')
end('Sail')
for n,o in items.items():
 o.data.transform(turn);export([o],root/'FBX'/(o.name+'.fbx'));o.data.transform(turn.inverted())
placements=[]
def put(n,x,y,z=0,a=0):
 o=bpy.data.objects.new('SC_'+n,items[n].data);demo.objects.link(o)
 o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(module='SC_'+n,position=[x,z,y],yaw=-math.degrees(a)))
for i,row in enumerate(route):
 l,r,a,b=row['floor']
 for y in ([218,220,222,224,226,227] if i==0 else range(a+1,b,2)):
  for x in range(l+1,r,2):put('Paving' if i in [0,4] else 'Track',x,y,-.025 if y==227 else 0)
  for x in [l-1,r+1]:
   put('Bluff',x,y)
   if i in [1,2,3]:
    for j in [1,3]:put('Bluff',x+(j+1)*(1 if x>r else -1),y,-.14*j)
    if i==1 or x>r:
     for j in [6,8,10]:put('Bluff',x+j*(1 if x>r else -1),y,.06*j)
  if i==4:
   for x in [l+.26,r-.26]:put('Rampart',x,y,0,pi/2)
for x,n in [(6.38,'West'),(19.62,'East')]:
 for y in [232,244,256]:
  put(n,x,y);put('Stakes',x,y+1.61,0,pi/2)
put('Arch',13,258);put('Arch',10,307)
for x in [5,15]:put('East',x,305)
for x in [3,5,7,13,15,17]:put('Rampart',x,307.65)
put('Sea',0,296,-8)
for y in range(309,344,2):
 for x in [8,10]:put('Paving',x,y,-.16*(y-307))
put('Beacon',-10,316)
for x in range(-14,-5,2):
 for y in range(312,321,2):put('Bluff',x,y)
for i in range(6):
 for j in range(6):
  x=-4+5*i+(3 if i>=3 else -2);y=314+j*6;h=-3-j*.93
  put('Port',x,y,h,rng.uniform(-.17,.17))
  for dx in [-2,0,2]:
   for dy in [-2,0,2]:put('Bluff',x+dx,y+dy,h-.06)
for x,y in [(-19,298),(-12,339),(-23,325),(4,357)]:put('Sail',x,y,-8,.89)
bpy.context.view_layer.update()
for o in demo.objects:o.matrix_world=turn@o.matrix_world
bpy.context.view_layer.update();export(demo.objects,root/'Route.fbx')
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
for name in ['Gold','Tide','Sentry']:
 live=name=='Sentry'
 coat='goldcloth' if name=='Gold' else 'navy'
 start();bone('Root',(0,0,0))
 pole(0,0,.59,.52,.34,coat,.22)
 pole(0,0,.91,.51,.199,'cool',.305)
 pole(0,0,.89,.104,.262,'wood')
 box((0,-.25,.94),(.163,.065,.108),'brass')
 pole(0,0,1.32,.18,.263,coat,.143)
 bone('Torso',(0,0,.9),'Root')
 ball((0,0,1.63),(.19,.18,.23),'skin' if live else 'ink',2)
 if live:
  ball((0,-.169,1.605),(.044,.046,.061),'skin')
  for s in [-1,1]:ball((s*.077,-.161,1.66),(.021,.021,.021),'ink')
 pole(0,0,1.71,.164,.236,'cool',.143)
 pole(0,0,1.686,.049,.28,'brass',.261)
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
  rod(e,h,.091,'wood',.066);ball(h,(.089,)*3,'ink')
  bone('Wrist'+tag,e,'Arm'+tag)
  if s==1:
   rod((.36,-.342,.08),(.36,-.342,2.28),.034,'wood')
   pole(.36,-.342,2.28,.346,.092,'chalk',.001,5)
   pole(.36,-.342,2.175,.106,.063,'brass')
   bone('Spear',h,'WristR')
  elif not live:
   for y,r,m in [(-.412,.41,'brass'),(-.45,.365,coat),(-.488,.131,'chalk')]:
    rod((-.36,y,1.12),(-.36,y-.047,1.12),r,m,n=12 if name=='Gold' else 6)
   bone('Shield',h,'WristL')
 def pose(p,t):
  if live:
   u=min(1,max(0,(t-8)/17))
   p['Head'].rotation_euler.y=.86*(1-min(t/11,1))
   p['Torso'].rotation_euler.y=.49*(1-u)
   p['ArmL'].rotation_euler.x=.96*u
   p['WristL'].rotation_euler.x=-.66*u
   p['Spear'].rotation_euler.x=.13*u
  else:
   w=min(1,max(0,(t-24)/12));a=max(0,t-36)*tau/12
   p['Torso'].rotation_euler.x=.26*w
   p['ArmR'].rotation_euler.x=.34*w
   p['Spear'].rotation_euler.x=.29+.49*sin(pi*min(1,t/26))+.68*w
   p['Root'].location.y=.077*sin(a)**2
   for tag,s in [('L',-1),('R',1)]:
    p['Thigh'+tag].rotation_euler.x=s*.82*sin(a)
    p['Shin'+tag].rotation_euler.x=-.92*max(0,s*cos(a))*w
 bind(name,'Notice' if live else 'Charge',36 if live else 84,pose)
 rig,body=units[name]
 if live:rig.location=(10,303,0)
 else:
  east=name=='Gold'
  rig.location=(10 if east else 16,238 if east else 250,0);rig.rotation_euler.z=pi/2 if east else -pi/2
  for dy in [-1,1]:
   dup=body.copy();actors.objects.link(dup)
   dup.location.x=dy
(root/'actors.json').write_text(json.dumps(actor_data,indent=2))
sc.frame_end=85;sc.frame_set(42)
def ghost(key,color,alpha):
 m=bpy.data.materials.new(key);m.use_nodes=True
 n=m.node_tree.nodes;link=m.node_tree.links.new
 mix=n.new('ShaderNodeMixShader');mix.inputs[0].default_value=alpha
 e=n.new('ShaderNodeEmission');e.inputs[0].default_value=(*color,1);e.inputs[1].default_value=1.55
 link(n.new('ShaderNodeBsdfTransparent').outputs[0],mix.inputs[1]);link(e.outputs[0],mix.inputs[2]);link(mix.outputs[0],n['Material Output'].inputs[0])
 return m
for o in actors.objects:
 if o.type=='MESH' and o.parent.name!='Sentry':
  for slot in o.material_slots:
   v=.35+slot.material.diffuse_color[0]
   rgb=(1,.6,.19) if o.parent.name=='Gold' else (.16,.64,1)
   slot.link='OBJECT';slot.material=ghost('Spirit',[v*c for c in rgb],.64)
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
for name,pos,aim in [('Front',(13,228,10),(13,245,0)),('Road',(13,263,7),(5,283,2)),('Overlook',(13,291,13),(6,308,1))]:
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=27;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Saltcoast.blend'),compress=True)
