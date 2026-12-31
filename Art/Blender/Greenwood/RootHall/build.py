"""Echo / Greenwood Root Hall. Run in Blender 4.2 background mode. All dimensions in metres."""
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
 m=bpy.data.materials.new('RH_'+name)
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
 me=bpy.data.meshes.new('RH_'+name)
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
begin()
for i in range(6):
 for j in range(6):
  x=i-2.5;y=j-2.5
  box((x,y,-.22),(.995,.995,.44),rng.choice(['pale','cool','stone','moss']),.047)
  h=rng.uniform(1.4,4)
  pole(x,y,-h,h-.3,.22,'cliff',.76,7)
for i in range(3):
 rod((-3+i*2,-3,-.45),(-2+i*2,3,-.5),.22,'bark')
end('Island')
begin()
pole(0,0,-1,1.97,1.65,'bark',1.12,14)
pole(0,0,.97,.04,1.1,'sand',n=24)
for r in [.25,.52,.83]:ring((0,0,1.02),r,.023,'oak')
for i in range(10):
 a=i*tau/10
 limb([(cos(a),sin(a),.81),(1.5*cos(a),1.5*sin(a),.19),(2.34*cos(a+.3),2.34*sin(a+.3),-.15)],[.21,.27,.13],'wood')
end('Stump')
begin()
pole(0,0,0,10,.98,'bark',.49,12)
for i in range(11):
 a=i*tau/11
 limb([(.96*cos(a),.96*sin(a),.02),(.83*cos(a+.22),.83*sin(a+.22),4),(.5*cos(a+.4),.5*sin(a+.4),9.8)],[.14,.12,.08],rng.choice(['oak','wood','vein','bark']))
 v=V((cos(a),sin(a),0))
 z=rng.uniform(4.8,8)
 limb([(0,0,z),v*2+V((0,0,z+.9)),v*3+V((0,0,z+2.3))],[.32,.24,.09],'bark')
 for j in range(3):
  p=v*(2.35+j*.6)+V((0,0,z+2.3+j*.29))
  ball(p,(2,2,1.15),rng.choice(['moss','leaf','meadow','ghost','lilac']),2)
 if i%2:
  rod(p,p-V((0,0,3)),.032,'root')
  ball(p-V((0,0,3)),(.12,.12,.31),'vein')
end('Crown')
begin()
for x in [-1.28,0,1.28]:
 rod((x,-4,-.79),(x,4,-.79),.69,'bark',n=13)
 for i in range(4):rod((x,-3+i*2,-.79),(x,-2.86+i*2,-.79),.708,'bronze')
for j in range(20):
 y=j*.4-3.8
 box((0,y,-.106),(rng.uniform(3.82,4.15),.39,.212),rng.choice(['oak','wood','plaster']))
 for x in [-1.6,1.6]:box((x,y,.008),(.09,.34,.02),'vein',.006)
for x in [-1.86,1.86]:
 for y in [-3.8,0,3.8]:
  pole(x,y,-.4,1.24,.095,'oak')
  pole(x,y,.72,.13,.11,'brass')
 limb([(x,y,.71 if y in (-3.8,0,3.8) else .47) for y in [-3.8,-2,0,2,3.8]],[.04]*5,'sand')
end('LogRoad')
begin()
for s in [-1,1]:
 x=s*2
 pole(x,0,0,4,.34,'bark',.26)
 for z in [.28,2.77,3.55]:pole(x,0,z,.16,.38,'brass')
 rod((0,0,4.6),(x*1.36,0,3.45),.23,'wood')
 for j in range(6):
  a=j*.4
  ball((x*s*a*.45*s,0,4.64-a*.37),(.54,.64,.41),'moss')
box((0,0,3.5),(5,.5,.27),'oak')
ring((0,0,2.96),.61,.094,'brass',rx(pi/2))
for j in range(4):
 a=j*pi/4
 rod((-.59*cos(a),0,2.96-.59*sin(a)),(.59*cos(a),0,2.96+.59*sin(a)),.05,'brass')
end('MillArch')
begin()
for j in range(12):box((j*.33-1.815,0,1.33),(.3,.22,2.66),'wood')
for z in [.32,2.35]:box((0,0,z),(4,.39,.15),'bronze')
end('Gate')
begin()
for j in range(12):
 x=rng.uniform(-.6,.6);y=rng.uniform(-.5,.5)
 pole(x,y,-.04,rng.uniform(.25,.64),.077,'lilac',.01,5)
 ball((x,y,.14),(.21,.24,.17),'leaf')
end('Bed')
begin()
for r in [1,3.88,4.04]:ring((0,0,.028),r,.034,'brass',count=48)
for i in range(12):
 a=i*tau/12
 box((3.58*cos(a),3.58*sin(a),.03),(.55,.18,.052),'moss',.012,rz(a))
end('StagRing')
for n,o in items.items():
 o.data.transform(turn);export([o],root/'FBX'/(o.name+'.fbx'));o.data.transform(turn.inverted())
placements=[]
def put(n,x,y,z=.75,a=0):
 o=bpy.data.objects.new('RH_'+n,items[n].data);demo.objects.link(o)
 o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(module='RH_'+n,position=[x,z,y],yaw=-math.degrees(a)))
for y in [0,14,20]:
 for x in [-3,3]:put('Island',x,y,0)
put('Island',-9,20,0)
put('StagRing',0,17,0)
put('MillArch',-10,20,0,pi/2)
put('Gate',-10,20,0,pi/2)
for x in [-3.85,3.85]:
 put('Stump',x,1,0)
 put('Crown',x,1,1.03)
put('LogRoad',0,7,0)
for s in [-1,1]:
 for y in [-3,6,14,22,29]:
  x=s*(8.9 if y!=22 else 14)
  put('Stump',x,y,-2)
  put('Crown',x,y,-1)
 for y in [-1.5,2.4,11.6,14.4,16.4,22.35]:put('Bed',s*5.4,y,0)
 for y in [13,21]:
  if s>0 or y==13:put('Stump',s*5.3,y,-.15)
for x in [-6,0,6]:
 put('Crown',x,26,-1.8)
bpy.context.view_layer.update()
for o in demo.objects:o.matrix_world=turn@o.matrix_world
bpy.context.view_layer.update();export(demo.objects,root/'RootHall.fbx')
for o in demo.objects:o.matrix_world=turn.inverted()@o.matrix_world
bpy.context.view_layer.update()
(root/'modules.json').write_text(json.dumps(dict(unity=placements,modules=spec,palette=palette),indent=2))
kit.hide_render=kit.hide_viewport=True
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=3;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
sc.render.resolution_percentage=65
sc.world.color=(.29,.37,.62)
sc.render.resolution_percentage=58
sc.render.fps=30;sc.frame_start=1;sc.frame_end=121
for o in demo.objects:
 if o.name.startswith('RH_Crown') and abs(o.location.y-1)<.01:
  for f,h in [(1,.001),(12,.001),(56,1.03),(64,1)]:
   o.scale=(min(1,h*2),min(1,h*2),h);o.keyframe_insert(data_path='scale',frame=f)
 if o.name.startswith('RH_LogRoad'):
  for f,z in [(1,-5),(21,-5),(61,.12),(69,0)]:
   o.location.z=z;o.keyframe_insert(data_path='location',frame=f)
 if o.name.startswith('RH_Gate'):
  for f,z in [(1,0),(91,0),(121,-3)]:
   o.location.z=z;o.keyframe_insert(data_path='location',frame=f)
for name,pos,aim,f in [('Before',(0,-6,4),(0,7,1),1),('Restored',(0,-6,4),(0,7,1),72),('Stag',(2,6,8),(0,17,0),72),('Mill',(-2,16,4),(-10,20,1.4),121)]:
 sc.frame_set(f)
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=27;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'RootHall.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
for name in items:
 bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/('RH_'+name+'.fbx')))
 o=bpy.context.selected_objects[0]
 assert len(o.data.polygons)==spec[name]['triangles'],name
 bpy.data.objects.remove(o,do_unlink=True)
bpy.ops.import_scene.fbx(filepath=str(root/'RootHall.fbx'))
assert len(bpy.context.selected_objects)==len(placements)
print('PASS',len(items),len(placements))
