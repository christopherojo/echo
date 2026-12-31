"""Echo / Greenwood Cutter. Run in Blender 4.2 background mode. All dimensions in metres."""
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
# Forester. All joint positions are local metres.
from mathutils import Quaternion
def attach(n):bind(n,(0,0,0),'Root')
def cuff(z,r,h,m):pole(0,0,z,h,r,m,n=16)
# Hollow double of a forester. Ash bark, split moon mask, crooked shingle hat.
begin()
pole(0,0,-.16,.27,.24,'bark',.155)
for i in range(12):
 a=i*tau/12
 box((.209*sin(a),.209*cos(a),-.125),(.115,.038,.27+.1*cos(7*a)),'slate' if i%3 else 'lilac',.01,rz(-a)@rx(.24))
cuff(.02,.208,.07,'bronze')
box((0,-.215,.05),(.114,.046,.094),'bright')
attach('Hip')
begin()
pole(0,0,0,.42,.16,'slate',.28)
for i in (-1,1):
 rod((i*.14,-.106,.07),(-i*.19,-.195,.44),.033,'oak')
 for j in range(4):
  ball((i*(.21+j*.024),0,.446-.033*j),(.132,.172,.067),'bark' if j%2 else 'cool')
 for j in range(3):
  rod((i*.15,.22,.03),(-i*.21,.25,.64+j*.072),.042,'wood',.013)
pole(0,0,.395,.185,.19,'ink',.106)
ring((0,0,.438),.247,.044,'lilac')
attach('Torso')
begin()
ball((0,0,.13),(.182,.154,.216),'ink',3)
for i in (-1,1):
 ball((i*.078,-.112,.13),(.081,.073,.159 if i>0 else .128),'pale',2)
 ball((i*.063,-.183,.142),(.046,.014,.017),'vein',2)
pole(0,0,.24,.163,.34,'oak',.105,14)
ring((0,0,.244),.343,.014,'bronze')
for i in range(14):
 a=i*tau/14
 rod((.34*cos(a),.34*sin(a),.247),(.096*cos(a),.096*sin(a),.42),.012,'sand')
ball((0,0,.386),(.123,.123,.062),'wood')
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
begin()
rod((0,.42,0),(0,-1.2,0),.041,'oak',.046)
for y in [.36,.24,-.26,-.78,-.97,-1.16]:
 rod((0,y,0),(0,y-.06,0),.054,'bronze')
pts=[(-.12,-1.19),(.08,-1.2),(.28,-1.41),(.36,-1.27),(.39,-1.07),(.345,-.84),(.24,-.72),(.1,-.96),(-.12,-.96)]
prism([(x,y,-.067) for x,y in pts],[(x,y,.067) for x,y in pts],'cool',.024)
limb([(x,y,0) for x,y in pts[2:7]],[.016,.044,.048,.035,.003],'vein')
for z in [-.073,.073]:
 rod((.046,-1.066,z),(.26,-1.066,z),.019,'lilac')
attach('Axe')
for o in items.values():o.select_set(True)
bpy.context.view_layer.objects.active=items['Hip'];bpy.ops.object.join()
mesh=bpy.context.object;mesh.name='Cutter'
rig=bpy.data.objects.new('CutterRig',bpy.data.armatures.new('CutterRig'));demo.objects.link(rig)
bpy.context.view_layer.objects.active=rig;rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for name,(p,parent) in bones.items():
 b=rig.data.edit_bones.new(name);b.head=p;b.tail=V(p)+V((0,.15,0))
 if parent:b.parent=rig.data.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')
mesh.parent=rig;mesh.modifiers.new('Rig','ARMATURE').object=rig

rig.animation_data_create();sc.render.fps=30
# height, lean, torso angle, lift, tool relative yaw, grip reach
rest=(.965,.12,-.16,.23,-.7,.325)
knelt=(.61,.56,-.2,-.46,-.66,.41)
wind=(.902,.21,-1.08,.14,-.44,.39)
mid=(.814,.35,-.12,-.32,.05,.50)
finish=(.886,.27,.9,-.18,.21,.44)
recoil=(.925,-.24,.44,.51,-.84,.37)
takes={
 'Remember':[(1,knelt),(9,knelt),(26,(1.031,.04,-.33,.37,-.65,.3)),(38,rest)],
 'Hone':[(1,rest),(20,(.934,.16,-.33,.12,-.63,.36)),(40,rest)],
 'Fell':[(1,rest),(12,(.963,.11,-.78,.53,-.41,.35)),(21,wind),(27,wind),(32,mid),(37,finish),(43,finish),(59,rest)],
 'Break':[(1,mid),(6,recoil),(15,(.823,.42,.41,-.32,-.36,.4)),(32,rest)],
 'Release':[(1,rest),(8,recoil),(20,(.71,.39,.06,-.5,-.43,.415)),(29,knelt),(43,knelt)]}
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
 a=bpy.data.actions.new(name);a.use_fake_user=True;rig.animation_data.action=a;data[name]=[]
 for f in range(1,keys[-1][0]+1):
  (t1,a1),(t2,a2)=next((x,y) for x,y in zip(keys,keys[1:]) if x[0]<=f<=y[0])
  h,bend,twist,lift,angle,reach=blend(a1,a2,smooth((f-t1)/(t2-t1)))
  hip=V((0,-.24*bend,h))
  tr=rz(twist)@rx(bend);chest=hip+V((0,0,.074))
  setbone('Hip',hip,rz(.46*twist))
  setbone('Torso',chest,tr)
  setbone('Head',chest+tr@V((0,0,.54)),rz(.39*twist)@rx(.41*bend))
  handle=chest+tr@V((0,-reach,.24))
  rot=rz(twist+angle)@rx(-lift)
  setbone('Axe',handle,rot)
  for i in [-1,1]:
   side=str(i);base=V((i*.28,-i*.19,0));setbone('Boot'+side,base,rz(i*.24))
   solve(hip+V((i*.134,0,0)),base+V((0,0,.153)),V((i*.57,-1,0)),.52,.5,'Thigh'+side,'Shin'+side)
   hand=handle+rot@V((0,i*.147,0))
   shoulder=chest+tr@V((i*.258,0,.376))
   solve(shoulder,hand,V((i*.82,.24,-.92)),.35,.33,'Upper'+side,'Lower'+side)
   setbone('Hand'+side,hand,rot)
  tip=handle+rot@V((.39,-1.07,0));data[name].append([f,round(tip.x,5),round(tip.z,5),round(-tip.y,5)])
sc.frame_set(1)
bpy.ops.export_scene.fbx(filepath=str(root/'Cutter.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,bake_anim_simplify_factor=0)
(root/'contact.json').write_text(json.dumps(data))
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
sc.render.resolution_percentage=65
for name,f in [('Remember',1),('Hone',1),('Fell',27),('Fell',32),('Fell',37),('Break',6),('Release',29)]:
 rig.animation_data.action=bpy.data.actions[name];sc.frame_set(f)
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=(3.5,-5.8,3.1);cam.data.lens=50 if name=='Guard' else 37;cam.rotation_euler=(V((0,-.37,1.08))-cam.location).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+str(f)+'.png'));bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Cutter.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps=30;bpy.ops.import_scene.fbx(filepath=str(root/'Cutter.fbx'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
assert len(rig.data.bones)==len(bones) and all(len(v.groups)==1 for v in mesh.data.vertices)
for n,keys in takes.items():
 a=next(a for a in bpy.data.actions if a.name.endswith('|'+n));rig.animation_data.action=a
 assert abs(a.frame_range[1]-a.frame_range[0]-keys[-1][0]+1)<.1
 for f,x,z,y in data[n]:
  bpy.context.scene.frame_set(int(a.frame_range[0])+f-1)
  tip=rig.matrix_world@rig.pose.bones['Axe'].matrix@V((.39,-1.07,0))
  assert (tip-V((x,-y,z))).length<.005
 print(n,min(a[2] for a in data[n]))
print('PASS',len(bones),len(mesh.data.vertices))
