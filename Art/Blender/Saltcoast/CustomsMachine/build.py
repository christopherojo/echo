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
ball((0,0,1.44),(.75,.48,.68),'bronze',3)
for z,r,h,m in [(.93,.49,.15,'brass'),(1.08,.54,.11,'navy'),(1.19,.56,.15,'brass'),(1.73,.66,.15,'brass'),(1.88,.56,.12,'pearl')]:
 pole(0,0,z,h,r,m,r*.9,16)
for i in (-1,1):
 ball((i*.46,-.25,1.56),(.34,.29,.38),'pearl',2)
 rod((i*.31,.39,1.12),(i*.34,.43,1.94),.051,'brass')
box((0,.49,1.93),(.88,.29,.13),'brass')
box((0,.32,.88),(.48,.1,.45),'navy')
for i in (-1,1):rod((0,.38,.79),(i*.15,.38,.97),.027,'bright')
bind('Body',(0,0,1),'Root')
begin()
pole(0,0,1.92,.33,.32,'ink',.29,16)
ball((0,0,2.25),(.36,.36,.23),'brass',3)
for z in [2,2.21]:pole(0,0,z,.052,.36,'bright',n=16)
for i in range(12):pole(.31*cos(i*pi/6),.31*sin(i*pi/6),2.05,.16,.027,'bronze')
box((0,-.323,2.13),(.24,.03,.055),'vein')
bind('Head',(0,0,1.95))
begin()
for z,h,r,t,m in [(1.22,.07,.37,.36,'bright'),(1.29,.14,.36,.24,'brass'),(1.43,.26,.24,.19,'brass'),(1.69,.07,.19,.1,'bright'),(1.76,.13,.05,.05,'bronze')]:
 pole(0,.65,z,h,r,m,t,24)
for z,r in [(1.32,.343),(1.65,.21)]:ring((0,.65,z),r,.019,'bright')
pole(0,.65,1.05,.22,.029,'bronze')
ball((0,.65,1.06),(.09,.09,.09),'bright',2)
bind('Bell',(0,.65,1.9))
for s in [-1,1]:
 x=s*.58
 begin()
 ball((x,0,.83),(.34,.32,.36),'brass',2)
 pole(x,0,.43,.45,.21,'bronze')
 pole(x,0,.32,.41,.255,'pearl',.2,10)
 for z in [.27,.58,.7]:pole(x,0,z,.07,.27,'brass')
 box((x,-.1,.15),(.53,.8,.30),'bronze',.075)
 for j in [-1,0,1]:box((x+j*.156,-.36,.16),(.15,.39,.29),'brass',.037)
 bind('Leg'+str(s),(x,0,.81),'Root')
 begin()
 ball((s*.83,0,1.65),(.34,.34,.29),'bronze',2)
 pole(s*.83,0,1.64,.31,.42,'pearl',.24,12)
 pole(s*.83,0,1.59,.08,.43,'brass',n=12)
 rod((s*.9,0,1.55),(s*1.03,-.19,1.13),.19,'bronze')
 rod((s*1.03,-.19,1.13),(s*.83,-.65,1.16),.24,'pearl',.19)
 for j in range(4):box((s*.83+(j-1.5)*.085,-.65,1.13),(.082,.23,.27),'bronze')
 bind('Arm'+str(s),(s*.8,0,1.7))
begin()
x=.38
box((x,-.85,1.13),(1.86,.19,1.91),'navy',.08)
for s in [-1,1]:
 box((x+s*.88,-.86,1.13),(.103,.25,1.96),'brass')
 for z in [.22,.48,1.78,2.04]:
  box((x,-.86,z),(1.9,.24,.084),'bronze')
  for a in (.8,.6):ball((x+s*a,-.997,z),(.035,.035,.035),'bright')
ring((x,-.97,1.13),.406,.046,'brass',rx(pi/2),32)
for s in [-1,1]:rod((x,-.99,.91),(x+s*.2,-.99,1.28),.045,'bright')
bind('Shield',(.83,-.65,1.13),'Arm1')
for o in items.values():o.select_set(True)
bpy.context.view_layer.objects.active=items['Body'];bpy.ops.object.join()
mesh=bpy.context.object;mesh.name='CustomsMachine'
rig=bpy.data.objects.new('CustomsRig',bpy.data.armatures.new('CustomsRig'));demo.objects.link(rig)
bpy.context.view_layer.objects.active=rig;rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for name,(p,parent) in bones.items():
 b=rig.data.edit_bones.new(name);b.head=p;b.tail=V(p)+V((0,.15,0))
 if parent:b.parent=rig.data.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')
mesh.parent=rig;mesh.modifiers.new('Rig','ARMATURE').object=rig
rig.animation_data_create();sc.render.fps=30
# frame, compression, torso pitch, guard open, bell swing, head scan
idle=(0,0,0,0,0)
takes={'Wake':[(1,-.35,28,47,0,-35),(12,-.31,25,40,0,22),(25,.055,-6,9,14,0),(34,0,0,0,-7,0),(43,*idle)],
'Brace':[(1,*idle),(16,-.038,4,3,4,14),(31,*idle)],
'Bash':[(1,*idle),(13,-.09,-12,18,8,0),(19,-.09,-12,18,8,0),(23,-.04,18,-12,-17,0),(28,-.06,14,-9,9,0),(46,*idle)],
'BellStagger':[(1,*idle),(5,-.11,17,33,-48,16),(14,-.21,26,72,40,19),(23,-.2,23,69,-28,17),(34,-.19,22,68,16,10),(47,-.14,15,35,-7,0),(58,*idle)],
'Shutdown':[(1,*idle),(8,.02,-9,15,26,0),(21,-.29,24,64,-25,26),(29,-.23,19,59,18,28),(44,-.35,28,47,-7,35),(56,-.35,28,47,0,35)]}
for name,keys in takes.items():
 act=bpy.data.actions.new(name);act.use_fake_user=True;rig.animation_data.action=act
 for f,h,pitch,guard,bell,head in keys:
  for b in rig.pose.bones:
   b.rotation_mode='XYZ';b.rotation_euler=(0,0,0);b.location=(0,0,0)
   if b.name=='Body':b.location.z=h;b.rotation_euler.x=math.radians(pitch)
   if b.name=='Bell':b.rotation_euler.x=math.radians(bell)
   if b.name=='Head':b.rotation_euler.z=math.radians(head)
   if b.name=='Arm1':b.rotation_euler.z=math.radians(guard);b.location.z=max(0,-h*.52)
   if b.name=='Arm-1':b.rotation_euler.y=math.radians(guard*.65)
   if b.name=='Shield':b.rotation_euler.x=math.radians(-pitch);b.location.z=max(0,-h*.48+sin(math.radians(pitch))*.68)
   b.keyframe_insert(data_path='location',frame=f);b.keyframe_insert(data_path='rotation_euler',frame=f)
sc.frame_set(1)
bpy.ops.export_scene.fbx(filepath=str(root/'CustomsMachine.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,bake_anim_simplify_factor=0)
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
sc.render.resolution_percentage=65
sc.render.resolution_x=960;sc.render.resolution_y=820
for name,f,pos in [('Brace',1,(-3,-5,3)),('Bash',23,(-4,-3,2.4)),('BellStagger',14,(2,5,3)),('Shutdown',56,(-3,-5,3)),('Wake',43,(-2,5,2.5))]:
 rig.animation_data.action=bpy.data.actions[name];sc.frame_set(f)
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=48;cam.rotation_euler=(V((0,0,1.18))-cam.location).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'));bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'CustomsMachine.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'CustomsMachine.fbx'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
assert len(rig.data.bones)==len(bones) and all(len(v.groups)==1 for v in mesh.data.vertices)
for n,keys in takes.items():
 a=next(a for a in bpy.data.actions if n in a.name)
 assert abs(a.frame_range[1]-a.frame_range[0]-keys[-1][0]+1)<.1
 rig.animation_data.action=a
 def sample(f):
  bpy.context.scene.frame_set(f)
  return rig.pose.bones['Body'].matrix.copy()
 assert sample(1)!=sample(keys[1][0])
print('PASS',len(bones),len(mesh.data.vertices),list(takes))
(root/'takes.json').write_text(json.dumps(takes,indent=2))
