"""Echo / Saltcoast Guard Lord. Run in Blender 4.2 background mode. All dimensions in metres."""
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
# Saltcoast captain. All joint positions are local metres.
from mathutils import Quaternion
def attach(n):bind(n,(0,0,0),'Root')
def cuff(z,r,h,m):pole(0,0,z,h,r,m,n=16)
begin()
pole(0,0,-.08,.24,.2,'navy',.16,14)
for z in (.015,.08):cuff(z,.208,.036,'brass')
for i in range(10):
 a=i*tau/10
 box((.223*sin(a),.223*cos(a),-.082),(.122,.054,.235),'turquoise' if i%2 else 'navy',.016,rz(-a)@rx(.29))
# ceremonial mask at the sash
ball((.12,-.241,-.08),(.082,.04,.112),'pearl',2)
for i in (-1,1):ball((.12+i*.031,-.28,-.066),(.021,.012,.012),'ink')
attach('Hip')
begin()
pole(0,0,0,.37,.145,'navy',.221,14)
for i in range(3):pole(0,0,.045+i*.074,.052,.16+.017*i,'bronze',.17+.017*i,14)
ball((0,0,.356),(.255,.165,.172),'turquoise',3)
for i in (-1,1):
 rod((0,-.18,.175),(i*.204,-.106,.434),.022,'lime')
 for j in range(3):
  box((i*(.225+.028*j),0,.44-j*.045),(.155,.278,.072),'pearl' if j!=1 else 'brass',.022,ry(i*.32))
pole(0,0,.421,.165,.117,'skin',.097)
cuff(.467,.166,.067,'brass')
ball((0,-.181,.37),(.047,.025,.069),'bright',2)
attach('Torso')
begin()
ball((0,0,.134),(.158,.147,.206),'skin',3)
ball((0,-.136,.116),(.024,.031,.04),'skin')
for i in (-1,1):
 ball((i*.063,-.137,.15),(.025,.013,.012),'ink',2)
 rod((i*.037,-.147,.174),(i*.094,-.119,.188),.009,'ink')
 ball((i*.155,0,.068),(.017,.021,.042),'brass',2)
ball((0,-.131,.062),(.034,.013,.008),'bark')
ball((0,.044,.237),(.191,.176,.16),'chalk',3)
for i in range(16):
 a=i*tau/16
 ball((.159*cos(a),.022+.145*sin(a),.267+.03*cos(3*a)),(.055,.054,.073),'pearl',2)
ring((0,0,.244),.177,.017,'brass')
ball((0,.176,.34),(.125,.126,.106),'pearl',2)
rod((-.19,.14,.322),(.21,.14,.384),.013,'brass')
attach('Head')
for i in (-1,1):
 begin()
 box((0,-.065,.088),(.188,.316,.17),'bark',.039)
 box((0,-.135,.125),(.18,.17,.09),'bronze')
 cuff(.14,.097,.047,'brass')
 attach('Boot'+str(i))
 for n,l,r,m in [('Thigh',.52,.124,'navy'),('Shin',.50,.102,'bronze'),('Upper',.35,.084,'turquoise'),('Lower',.33,.074,'bark')]:
  begin()
  rod((0,0,0),(0,0,-l),r,m,r*.7,10)
  ball((0,0,0),(r,r,r),m,2)
  if n in ['Shin','Lower']:
   pole(0,0,-l*.8,l*.64,r*.8,'pearl',r*1.09)
   for z in [-l*.8,-l*.2]:cuff(z,r*1.07,.032,'brass')
  if n=='Upper':
   for j in range(3):pole(0,0,-.075*j,.06,.135-j*.009,'pearl',.114)
  attach(n+str(i))
 begin()
 ball((0,0,0),(.069,.088,.078),'bark',2)
 for j in range(4):box((0,-.054,-.048+j*.031),(.107,.06,.027),'bronze',.009)
 attach('Hand'+str(i))
for i in range(9):
 begin()
 w=.085
 def panel(z0,z1,width,m):
  pts=[(-w,0,z0),(w,0,z0),(width,.27,z1),(-width,.27,z1)]
  prism(pts,[(x,y+.019,z) for x,y,z in pts],m)
 panel(0,-1.09+.042*cos(i*4),.124,'navy' if i%2 else 'turquoise')
 rod((-.067,0,0),(-.10,.26,-1.03),.01,'brass')
 rod((-.12,.265,-1.03),(.12,.265,-1.03),.018,'lime')
 attach('Mantle'+str(i))
begin()
rod((0,.52,0),(0,-1.77,0),.038,'wood',.032,12)
for y in (.48,.21,-.18,-.46,-1.38,-1.53,-1.72):rod((0,y,0),(0,y-.048,0),.053,'brass')
limb([(0,-1.68,0),(0,-1.92,0),(.055,-2.07,0),(.17,-2.13,0),(.29,-2.04,0),(.32,-1.89,0)],[.068,.069,.058,.05,.038,.002],'pearl',10)
rod((0,-1.48,0),(.125,-1.69,0),.036,'brass',.002)
attach('Hook')
for o in items.values():o.select_set(True)
bpy.context.view_layer.objects.active=items['Hip'];bpy.ops.object.join()
mesh=bpy.context.object;mesh.name='GuardLord'
rig=bpy.data.objects.new('TideKeeperRig',bpy.data.armatures.new('TideKeeperRig'));demo.objects.link(rig)
bpy.context.view_layer.objects.active=rig;rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for name,(p,parent) in bones.items():
 b=rig.data.edit_bones.new(name);b.head=p;b.tail=V(p)+V((0,.15,0))
 if parent:b.parent=rig.data.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')
mesh.parent=rig;mesh.modifiers.new('Rig','ARMATURE').object=rig

rig.animation_data_create();sc.render.fps=30
# Crouch, twist, grip, yaw, tip lift, lean, coat trail.
G=(0,0,(-.38,-.39,1.2),-.34,.19,.04,0)
H=(.085,-.43,(-.49,.08,1.64),-.18,.42,-.13,.12)
T=(.15,.27,(-.21,-.99,1.03),.062,-.035,.35,.41)
L=(.18,-.63,(-.72,.03,.72),-1.31,-.282,.28,.21)
S=(.165,.07,(-.2,-.72,.73),.05,-.17,.31,.46)
R=(.115,.68,(.19,-.61,.91),1.18,-.05,.22,.58)
W=(.12,.15,(-.29,-.47,1.06),.87,.72,.02,.11)
B=(.22,-.13,(-.63,-.14,.65),-.55,-.21,.5,.13)
D=(.29,.07,(-.51,-.18,.54),-.7,-.19,.51,.06)
takes={'Guard':[(1,G),(19,(.027,.06,(-.37,-.38,1.24),-.31,.2,.05,.05)),(37,G)],
'Thrust':[(1,G),(13,H),(20,H),(25,T),(29,T),(41,B),(56,G)],
'Sweep':[(1,G),(14,L),(23,L),(28,S),(34,R),(39,R),(55,G)],
'Ward':[(1,G),(14,W),(44,W),(58,G)],
'BellBreak':[(1,W),(7,B),(27,B),(46,G)],
'Disarm':[(1,G),(9,H),(18,B),(33,D),(54,D)]}
def smooth(u):return u*u*(3-2*u)
def blend(a,b,u):
 return tuple((V(v).lerp(V(w),u) if type(v)==tuple else v+(w-v)*u) for v,w in zip(a,b))
def setbone(n,p,r=Matrix.Identity(3),scale=1):
 b=rig.pose.bones[n];b.rotation_mode='QUATERNION'
 q=r.to_quaternion()
 if q.dot(b.rotation_quaternion)<0:q.negate()
 b.rotation_quaternion=q;b.location=p;b.scale=(1,1,scale)
 for path in ['location','rotation_quaternion','scale']:b.keyframe_insert(data_path=path,frame=f)
def solve(a,b,pole,l1,l2,n1,n2):
 v=b-a;d=v.length;v.normalize()
 offset=(d*d+l1*l1-l2*l2)/(2*d)
 mid=a+v*offset+(pole-v*pole.dot(v)).normalized()*max(0,l1*l1-offset**2)**.5
 for p,q,n,l in [(a,mid,n1,l1),(mid,b,n2,l2)]:
  setbone(n,p,V((0,0,-1)).rotation_difference(q-p).to_matrix(),(q-p).length/l)
data={}
for name,keys in takes.items():
 act=bpy.data.actions.new(name);act.use_fake_user=True;rig.animation_data.action=act
 data[name]=[]
 for f in range(1,keys[-1][0]+1):
  (t1,a),(t2,b)=next((j,k) for j,k in zip(keys,keys[1:]) if j[0]<=f<=k[0])
  h,yaw,hand,angle,lift,lean,trail=blend(a,b,smooth((f-t1)/(t2-t1)))
  hip=V((0,-lean*.43,1.036-h))
  tr=rz(yaw)@rx(lean)
  setbone('Hip',hip,rz(yaw*.55))
  setbone('Torso',hip+V((0,0,.07)),tr)
  setbone('Head',hip+V((0,0,.07))+tr@V((0,0,.516)),rz(yaw*.27)@rx(lean*.36))
  for i in range(9):
   a=(4-i)*.32
   pos=hip+tr@V((.24*sin(a),.19*cos(a),.46))
   setbone('Mantle'+str(i),pos,rz(-a+yaw*.45)@rx(.16+trail*.62+.023*sin(i+f*.32)))
  for i in (-1,1):
   s=str(i);foot=V((i*.31,-i*.26,.161))
   setbone('Boot'+s,foot-V((0,0,.161)),rz(.23*i))
   solve(hip+V((i*.136,0,0)),foot,V((i*.3,-1,0)),.52,.50,'Thigh'+s,'Shin'+s)
   shoulder=hip+V((0,0,.07))+tr@V((i*.26,0,.4))
   target=hand.copy() if i==-1 else shoulder+tr@V((.12,-.41,-.23))
   diff=target-shoulder
   if diff.length>.675:target=shoulder+diff.normalized()*.675
   if i==-1:grip=target.copy()
   solve(shoulder,target,V((i*.8,.38,-.76)),.35,.33,'Upper'+s,'Lower'+s)
   setbone('Hand'+s,target)
  if name=='Disarm' and f>17:
   u=min(1,(f-17)/13)
   grip=grip.lerp(V((-.69,-.36,.067)),u*u);angle=angle*(1-u)-1.19*u;lift*=1-u
  rot=rz(angle)@rx(-lift)
  setbone('Hook',grip,rot)
  tip=grip+rot@V((.17,-2.13,0))
  data[name].append([f]+[round(v,4) for v in [tip.x,tip.z,-tip.y]])
sc.frame_set(1)
bpy.ops.export_scene.fbx(filepath=str(root/'GuardLord.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,bake_anim_simplify_factor=0)
(root/'contact.json').write_text(json.dumps(data))
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
sc.render.resolution_percentage=65
sc.render.resolution_x=920;sc.render.resolution_y=740
for name,f in [('Guard',1),('Thrust',25),('Sweep',23),('Sweep',34),('Ward',34),('BellBreak',16),('Disarm',54)]:
 rig.animation_data.action=bpy.data.actions[name];sc.frame_set(f)
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=(3.5,-5.8,3.1);cam.data.lens=50 if name=='Guard' else 37;cam.rotation_euler=(V((0,-.37,1.08))-cam.location).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+str(f)+'.png'));bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'GuardLord.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps=30
bpy.ops.import_scene.fbx(filepath=str(root/'GuardLord.fbx'),anim_offset=0)
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
assert len(rig.data.bones)==len(bones) and all(len(v.groups)==1 for v in mesh.data.vertices)
for n,keys in takes.items():
 a=next(a for a in bpy.data.actions if a.name.endswith('|'+n))
 rig.animation_data.action=a
 assert abs(a.frame_range[1]-a.frame_range[0]-keys[-1][0]+1)<.1
 for frame,x,z,y in data[n]:
  bpy.context.scene.frame_set(int(a.frame_range[0])+frame-1)
  tip=rig.matrix_world@rig.pose.bones['Hook'].matrix@V((.17,-2.13,0))
  assert (tip-V((x,-y,z))).length<.005,(tip,x,z,y)
 print(n,'min height',min(k[2] for k in data[n]))
print('PASS',len(bones),len(mesh.data.vertices))
