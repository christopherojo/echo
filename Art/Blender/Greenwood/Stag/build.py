"""Echo / Greenwood Belfry Stag. Run in Blender 4.2 background mode. All dimensions in metres."""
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
# Woodland sentinel. Local axes: X across, -Y charge, Z up.
def attach(name):bind(name,(0,0,0),'Root')
def disc(s,x,y,z,r,m):
 rod((s*x,y,z),(s*(x+.07),y,z),r,m,n=18)
def blade(a,b,w,m):
 d=V(b)-V(a);u=d.orthogonal().normalized()*w;v=u.cross(d).normalized()*.036
 mid=V(a)+d*.44
 vs=[V(a),mid+u,V(b),mid-u,mid+v,mid-v]
 part(vs,[(i,(i+1)%4,4) for i in range(4)]+[((i+1)%4,i,5) for i in range(4)],m)
begin()
ball((0,0,0),(.52,1.17,.55),'root',3)
for j in range(7):
 y=-.71+.25*j
 rod((0,y,0),(0,y+.19,0),.49-.045*sin(3*y),'bronze',.525-.045*sin(3*y),14)
 ball((0,y,.32),(.422,.28,.242),'pearl' if j%2==0 else 'chalk',2)
for i in (-1,1):
 for y in (-.79,.73):
  ball((i*.32,y,.025),(.36,.48,.49),'pearl',3)
  for x,r,m in [(.605,.315,'bronze'),(.66,.253,'brass'),(.71,.19,'ink'),(.733,.12,'bright')]:
   disc(i,x,y,0,r,m)
  for j in range(8):
   a=j*pi/4
   ball((i*.709,y+.225*sin(a),.225*cos(a)),(.04,.034,.034),'bright')
 for j in range(5):
  rod((i*.42,-.6+.28*j,.32),(i*.48,-.44+.28*j,-.22),.057,'brass')
 ring((i*.565,0,.05),.314,.042,'brass',ry(pi/2),24)
 ball((i*.565,0,.05),(.121,.275,.275),'vein',2)
 for j in range(5):
  blade((i*.12,-.64+j*.3,.41),(i*(.63-.08*j),.16+j*.24,.79),.16,'moss' if j%2 else 'leaf')
attach('Barrel')
begin()
limb([(0,.86,.26),(0,1.4,.34),(0,1.64,.06),(0,1.77,-.27)],[.15,.19,.13,.02],'pearl')
attach('Tail')
begin()
rod((0,0,0),(0,-.52,.805),.38,'bronze',.245,14)
for j in range(5):
 y=-j*.106;z=j*.161
 rod((0,y,z),(0,y-.09,z+.13),.403-.029*j,'pearl',.36-.03*j,12)
 for i in [-1,1]:
  blade((i*.22,y+.07,z),(i*.16,y+.45,z+.38),.126,'brass' if j==3 else 'moss')
attach('Neck')
begin()
ball((0,0,0),(.325,.357,.334),'root',2)
limb([(0,.095,.057),(0,-.21,-.059),(0,-.48,-.15),(0,-.67,-.28)],[.289,.255,.185,.108],'pearl',12)
ball((0,-.67,-.261),(.122,.109,.079),'ink',2)
for i in [-1,1]:
 blade((i*.187,.066,.07),(i*.675,.312,.275),.121,'pearl')
 blade((i*.216,-.2,.014),(i*.171,-.67,-.22),.079,'lime')
 ball((i*.247,-.245,.038),(.053,.116,.05),'vein',2)
 rod((i*.127,-.18,.157),(i*.337,-.265,.114),.033,'brass')
 rod((i*.157,-.312,-.089),(i*.084,-.631,-.24),.022,'brass')
ring((0,-.288,.107),.096,.024,'brass',rx(pi/2))
attach('Skull')
for i in [-1,1]:
 begin()
 def branch(pts,r,m):
  limb([(i*x,y,z) for x,y,z in pts],r,m,9)
 branch([(.16,0,.19),(.43,-.04,.53),(.91,.01,.71),(1.32,.05,.87),(1.63,.18,1.25),(1.71,.24,1.68)],[.134,.111,.10,.075,.051,.009],'brass')
 for j in range(3):
  x=.47+.414*j;z=.537+.165*j
  branch([(x,0,z),(x+.09,-.12,z+.37),(x+.037,-.223,z+.68),(x-.106,-.199,z+.859)],[.082,.061,.042,.004],'pearl')
  branch([(x+.083,-.104,z+.316),(x+.264,.08,z+.59),(x+.29,.12,z+.77)],[.05,.031,.003],'brass')
  for k in [-1,1]:
   blade((i*x,-.012,z),(i*(x+.14),.29*k,z+.11),.071,'leaf')
 branch([(.29,-.008,.36),(.39,-.41,.55),(.57,-.64,.61)],[.085,.059,.004],'bronze')
 attach('Rack'+str(i))
 begin()
 pole(0,0,-.177,.175,.113,'brass',.057)
 pole(0,0,-.196,.038,.129,'bright')
 ball((0,0,-.24),(.043,.042,.048),'bronze',2)
 attach('Chime'+str(i))
 for j in [-1,1]:
  tag=str(i)+'_'+str(j)
  for name,l,r in [('Arm',.768,.143),('Cannon',.755,.095)]:
   begin()
   rod((0,0,0),(0,0,-l),r,'root',r*.49,10)
   rod((0,0,-.11),(0,0,-l+.17),r*1.18,'pearl',r*.77,10)
   ball((0,0,0),(r,r,r),'bronze',2)
   for z in (-.08,-l+.136):pole(0,0,z,.054,r*1.15,'brass')
   attach(name+tag)
  begin()
  for k in [-1,1]:box((k*.056,-.039,.096),(.105,.267,.18),'bronze',.028,rx(.06))
  pole(0,0,.155,.084,.124,'brass')
  attach('Hoof'+tag)
for o in items.values():o.select_set(True)
bpy.context.view_layer.objects.active=items['Barrel'];bpy.ops.object.join()
mesh=bpy.context.object;mesh.name='BelfryStag'
rig=bpy.data.objects.new('StagRig',bpy.data.armatures.new('StagRig'));demo.objects.link(rig)
bpy.context.view_layer.objects.active=rig;rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for name,(p,parent) in bones.items():
 b=rig.data.edit_bones.new(name);b.head=p;b.tail=V(p)+V((0,.15,0))
 if parent:b.parent=rig.data.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')
mesh.parent=rig;mesh.modifiers.new('Rig','ARMATURE').object=rig
rig.animation_data_create();sc.render.fps=30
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
# HEIGHT, lean, neck angle, head pitch, head yaw, bell swing, rearward shift
idle=(1.55,0,0,0,0,0,0)
spring=(1.38,7,26,44,0,15,.13)
run=(1.45,4,46,61,0,-12,0)
brace=(1.32,7,49,60,0,0,-.09)
knee=(1.05,14,23,36,0,7,0)
takes={
'Return':[(1,(.73,6,18,25,0,0,0)),(19,knee),(29,(1.6,-6,-13,-14,0,25,0)),(47,idle)],
'Listen':[(1,idle),(18,(1.59,-2,1,-4,17,9,0)),(37,(1.52,2,6,4,-12,-5,0)),(55,idle)],
'Scrape':[(1,idle),(11,(1.61,-3,-6,-9,0,-10,.06)),(20,spring),(30,spring),(36,run)],
'Charge':[(1,run),(5,(1.49,3,45,62,0,18,0)),(10,(1.4,6,44,62,0,4,0)),(15,(1.48,2,45,61,0,-20,0)),(19,run)],
'Brake':[(1,run),(7,brace),(16,(1.48,-2,14,14,0,-34,.13)),(27,idle)],
'Snag':[(1,run),(5,brace),(14,(1.41,6,50,57,2,39,.01)),(25,brace),(42,brace),(50,(1.51,0,22,26,0,-27,.1)),(62,idle)],
'Rake':[(1,idle),(16,(1.33,6,33,49,-59,18,0)),(24,(1.33,6,33,49,-59,18,0)),(32,(1.31,8,41,54,0,-26,0)),(41,(1.34,4,28,43,63,19,0)),(50,spring),(66,idle)],
'Canopy':[(1,idle),(17,(1.6,-14,-17,-11,0,34,.18)),(24,(1.64,-15,-18,-11,0,-27,.2)),(32,brace),(38,brace),(56,idle)],
'Kneel':[(1,idle),(15,knee),(24,(1.16,12,19,18,0,34,.02)),(43,(.63,0,28,32,0,-21,0)),(66,(.57,0,34,34,0,0,0))]}
data={}
for name,keys in takes.items():
 act=bpy.data.actions.new(name);act.use_fake_user=True;rig.animation_data.action=act
 data[name]=[]
 for f in range(1,keys[-1][0]+1):
  (t1,a),(t2,b)=next((j,k) for j,k in zip(keys,keys[1:]) if j[0]<=f<=k[0])
  u=(f-t1)/(t2-t1);u=u*u*(3-2*u)
  h,lean,neck,pitch,yaw,tilt,shift=[v+(w-v)*u for v,w in zip(a,b)]
  body=V((0,shift,h));r=rx(math.radians(lean))
  setbone('Barrel',body,r)
  setbone('Tail',body,r@rz(.12*sin(2*pi*(f-1)/(keys[-1][0]-1))))
  n=body+r@V((0,-.77,.16))
  nr=rz(math.radians(yaw*.6))@rx(math.radians(neck))
  setbone('Neck',n,nr)
  head=n+nr@V((0,-.52,.805))
  hr=rz(math.radians(yaw))@rx(math.radians(pitch))
  setbone('Skull',head,hr)
  for i in [-1,1]:
   setbone('Rack'+str(i),head,hr)
   setbone('Chime'+str(i),head+hr@V((i*.92,.015,.7)),rx(math.radians(tilt)))
   for j in [-1,1]:
    tag=str(i)+'_'+str(j)
    p=body+r@V((i*.445,j*.746,-.066))
    foot=V((i*.485,j*.855,0))
    if name=='Scrape' and j==-1 and i==1 and f<=23:
     t=(f-1)/22
     foot.z=.28*sin(t*pi);foot.y-=.29*sin(t*tau)
    if name=='Canopy' and j==-1 and f<=32:
     foot.z=.59*sin((f-1)/31*pi)**2
    if name=='Charge':
     # Support phase cancels 4.8 m/s root translation for alternating diagonal pairs.
     t=((f-1)/18+(.5 if i*j==1 else 0)+.25)%1
     foot.y+=.72*(4*t-1 if t<.5 else 3-4*t)
     foot.z=.345*max(0,-sin(t*tau))
    setbone('Hoof'+tag,foot)
    solve(p,foot+V((0,0,.185)),V((i*.23,-j,0)),.768,.755,'Arm'+tag,'Cannon'+tag)
  def pos(pt):
   v=head+hr@V(pt)
   return [round(c,4) for c in (v.x,v.z,-v.y)]
  data[name].append([f,pos((0,-.67,-.28)),pos((-1.71,.24,1.68)),pos((1.71,.24,1.68)),pos((-.57,-.64,.61)),pos((.57,-.64,.61))])
(root/'paths.json').write_text(json.dumps(data))
sc.frame_set(1)
bpy.ops.export_scene.fbx(filepath=str(root/'BelfryStag.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,bake_anim_simplify_factor=0)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'BelfryStag.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.context.scene.render.fps=30
bpy.ops.import_scene.fbx(filepath=str(root/'BelfryStag.fbx'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
assert len(rig.data.bones)==len(bones) and all(len(v.groups)==1 for v in mesh.data.vertices)
for n,keys in takes.items():
 a=next(a for a in bpy.data.actions if a.name.endswith('|'+n));rig.animation_data.action=a
 assert abs(a.frame_range[1]-a.frame_range[0]-keys[-1][0]+1)<.1
 for f,nose,left,right,l,r in data[n]:
  bpy.context.scene.frame_set(int(a.frame_range[0])+f-1)
  for bone,local,expected in [('Skull',(0,-.67,-.28),nose),('Rack-1',(-1.71,.24,1.68),left),('Rack1',(1.71,.24,1.68),right)]:
   x,z,y=expected
   assert (rig.matrix_world@rig.pose.bones[bone].matrix@V(local)-V((x,-y,z))).length<.005
 print(n,min(k[1][1] for k in data[n]))
print('PASS',len(bones),len(mesh.data.vertices))
