"""Echo / Saltcoast Tide Lock. Run in Blender 4.2 background mode. All dimensions in metres."""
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
 m=bpy.data.materials.new('TL_'+name)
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
demo=col('01   Tide Lock')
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
 me=bpy.data.meshes.new('TL_'+name)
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

# Hinged brass bell, timber supports and feedback dial have independent pivots.
# Blender -Y forward. Rigid enamel plates, rotating brass joints.
bones={'Root':((0,0,0),None)}
def bind(n,p,parent='Body'):
 finish(n,'joint')
 bones[n]=(p,parent)
 o=items[n]
 o.vertex_groups.new(name=n).add(list(range(len(o.data.vertices))),1,'REPLACE')
begin()
ball((0,0,0),(1.37,2.32,.61),'bronze',3)
ball((0,-.41,.14),(1.29,1.99,.58),'pearl',3)
for i in (-1,1):
 limb([(i*.72,-1.45,.21),(i*.94,-2.18,.05),(i*1.16,-2.66,.17),(i*.99,-3.02,.34)],[.31,.24,.16,.03],'brass')
 ball((i*.78,-1.95,.24),(.23,.18,.14),'vein',2)
 for j in range(4):
  ball((i*.69,.3+j*.42,.41-j*.074),(.56,.58,.20),'chalk' if j%2 else 'pearl',2)
for j in range(4):
 ring((0,-.54,.59+j*.042),.67-.042*j,.05,'brass',count=24)
ball((0,-.54,.73),(.51,.51,.25),'vein',2)
for i in range(10):
 a=i*tau/10
 rod((.68*sin(a),-.54+.68*cos(a),.63),(.43*sin(a),-.54+.43*cos(a),.84),.04,'bronze',.019)
bind('Body',(0,0,0),'Root')
for s in [-1,1]:
 prev='Body'
 for j in range(6):
  begin()
  x=1.03+j*1.05
  def wing(t,v,h):
   k=(j+t)/6
   return (s*(x+t*1.05),-1.38+3.15*k**1.6+v*(3.54*(1-k)+.11),h+.15*sin(v*pi)-.38*k*k)
  for a,b,m in [(0,.14,'brass'),(.14,.44,'pearl'),(.44,.82,'lilac'),(.82,1,'navy')]:
   pts=[(0,a),(1,a),(1,b),(0,b)]
   prism([wing(t,v,-.076) for t,v in pts],[wing(t,v,.065) for t,v in pts],m,.015)
  for v in [.16,.47,.82]:
   rod(wing(0,v,.08),wing(1,v,.08),.034,'bright')
  rod(wing(.07,0,.078),wing(.07,1,.078),.047,'bronze')
  if j in (0,2,4):
   p=wing(.29,.29,.113)
   ring(p,.33 if j==4 else .214,.043,'bronze')
   ball(p,(.255,.255,.142) if j==4 else (.122,.122,.073),'vein',2)
  n='Fin'+str(s)+'_'+str(j)
  bind(n,wing(0,.4,0),prev);prev=n
prev='Body'
for j in range(7):
 begin()
 y=1.65+j*.69
 rod((0,y,0),(0,y+.73,0),.28-.034*j,'bronze',.18-.023*j)
 rod((0,y+.08,0),(0,y+.47,0),.30-.036*j,'pearl',.22-.026*j)
 if j==6:
  for s in [-1,1]:rod((0,y+.17,0),(s*.45,y+.94,0),.11,'brass',.003)
 n='Tail'+str(j);bind(n,(0,y,0),prev);prev=n
for o in items.values():o.select_set(True)
bpy.context.view_layer.objects.active=items['Body'];bpy.ops.object.join()
mesh=bpy.context.object;mesh.name='MirrorRay'
rig=bpy.data.objects.new('MirrorRig',bpy.data.armatures.new('MirrorRig'));demo.objects.link(rig)
bpy.context.view_layer.objects.active=rig;rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for name,(p,parent) in bones.items():
 b=rig.data.edit_bones.new(name);b.head=p;b.tail=V(p)+V((0,.15,0))
 if parent:b.parent=rig.data.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')
mesh.parent=rig;mesh.modifiers.new('Rig','ARMATURE').object=rig
rig.animation_data_create();sc.render.fps=30
# Height, pitch, bank, inner fin lift, distal fin lift, tail pulse
idle=(1.25,0,0,6,-8,0)
low=(.66,0,0,1,1,0)
takes={'Surface':[(1,(-1.4,0,0,0,0,0)),(15,(-.87,-8,0,4,4,2)),(28,(2.3,-19,0,-4,5,7)),(48,idle)],
'Glide':[(1,idle),(15,(1.54,-4,0,10,-2,5)),(31,(1.19,3,0,1,6,-4)),(49,idle)],
'Breach':[(1,idle),(14,(.89,7,0,4,-2,4)),(22,(.83,7,0,6,-3,3)),(34,(3.27,-24,0,-8,8,-7)),(42,(2.95,19,0,15,1,-5)),(50,low),(65,low)],
'Scythe':[(1,idle),(15,(2.2,-5,-12,12,-3,3)),(23,(2.2,-5,-12,12,-3,3)),(32,(1.6,0,9,4,2,-6)),(40,(1.57,0,8,5,1,2)),(57,idle)],
'Expose':[(1,low),(24,(.69,0,0,1,1,2)),(46,low),(58,idle)],
'Settle':[(1,low),(13,(.99,-6,0,6,0,5)),(27,low),(44,(.54,0,0,1,1,0)),(65,(-1.36,0,0,0,0,0))]}
samples={}
for n,keys in takes.items():
 a=bpy.data.actions.new(n);a.use_fake_user=True;rig.animation_data.action=a
 samples[n]=[]
 for f in range(1,keys[-1][0]+1):
  (l,p),(r,q)=next((x,y) for x,y in zip(keys,keys[1:]) if x[0]<=f<=y[0])
  u=(f-l)/(r-l);u=u*u*(3-2*u)
  h,pitch,bank,flap,tip,tail=[v+(w-v)*u for v,w in zip(p,q)]
  for b in rig.pose.bones:
   b.rotation_mode='XYZ';b.rotation_euler=(0,0,0)
   if b.name=='Body':
    b.location.z=h;b.rotation_euler=(math.radians(pitch),math.radians(bank),0)
   if b.name.startswith('Fin'):
    s,j=map(int,b.name[3:].split('_'))
    b.rotation_euler.y=-s*math.radians(flap if j==0 else tip*.28)
   if b.name.startswith('Tail'):
    j=int(b.name[-1]);b.rotation_euler.z=math.radians(tail*cos(.55*j))
    b.rotation_euler.x=math.radians(-pitch*.5 if j==0 else 0)
   for path in ['location','rotation_euler']:b.keyframe_insert(data_path=path,frame=f)
  bpy.context.view_layer.update()
  def point(n,v):
   pos=rig.pose.bones[n].matrix@V(v)
   return [round(a,4) for a in (pos.x,pos.z,-pos.y)]
  samples[n].append([f,point('Body',(0,-.54,.73)),point('Fin-1_5',(-1.05,.46,0)),point('Fin1_5',(1.05,.46,0))])
# Find the exact outer relay centres relative to the two fin pivots.
targets={}
for n in takes:
 rig.animation_data.action=bpy.data.actions[n]
 targets[n]=[]
 for row in samples[n]:
  sc.frame_set(row[0])
  pair=[]
  for s in [-1,1]:
   j=4;k=(j+.29)/6
   origin=V(bones['Fin'+str(s)+'_4'][0])
   local=V((s*(1.03+(j+.29)*1.05),-1.38+3.15*k**1.6+.29*(3.54*(1-k)+.11),.113+.15*sin(.29*pi)-.38*k*k))-origin
   v=rig.pose.bones['Fin'+str(s)+'_4'].matrix@local
   pair.append([round(x,4) for x in (v.x,v.z,-v.y)])
  targets[n].append([row[0]]+pair)
(root/'relays.json').write_text(json.dumps(targets))
(root/'paths.json').write_text(json.dumps(samples))
sc.frame_set(1)
bpy.ops.export_scene.fbx(filepath=str(root/'MirrorRay.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,bake_anim_simplify_factor=0)
with bpy.data.libraries.load(str(root.parent/'Pans'/'Pans.blend')) as (src,dst):
 dst.collections=[n for n in src.collections if n.startswith('01')]
for c in dst.collections:sc.collection.children.link(c)
rig.location=(.8,30.75,.55)
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
sc.render.resolution_percentage=65
sc.cycles.samples=2
for n,f in [('Surface',28),('Breach',42),('Scythe',32),('Expose',24),('Settle',44)]:
 rig.animation_data.action=bpy.data.actions[n];sc.frame_set(f)
 cam=bpy.data.objects.new(n,bpy.data.cameras.new(n));studio.objects.link(cam)
 cam.location=(2,17,12);cam.data.lens=32;cam.rotation_euler=(V((.8,30.75,1.22))-cam.location).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(n+'.png'));bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'MirrorRay.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.context.scene.render.fps=30
bpy.ops.import_scene.fbx(filepath=str(root/'MirrorRay.fbx'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
assert len(rig.data.bones)==len(bones) and all(len(v.groups)==1 for v in mesh.data.vertices)
for n,keys in takes.items():
 a=next(a for a in bpy.data.actions if a.name.endswith('|'+n));rig.animation_data.action=a
 assert abs(a.frame_range[1]-a.frame_range[0]-keys[-1][0]+1)<.1
 for f,core,left,right in samples[n]:
  bpy.context.scene.frame_set(int(a.frame_range[0])+f-1)
  for bone,local,expected in [('Body',(0,-.54,.73),core),('Fin-1_5',(-1.05,.46,0),left),('Fin1_5',(1.05,.46,0),right)]:
   x,z,y=expected
   assert (rig.matrix_world@rig.pose.bones[bone].matrix@V(local)-V((x,-y,z))).length<.005
print('PASS',len(bones),len(mesh.data.vertices))
