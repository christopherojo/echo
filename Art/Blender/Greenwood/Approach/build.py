"""Echo / Greenwood settlement. Run in Blender 4.2 background mode. All dimensions in metres."""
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
 m=bpy.data.materials.new('GW_'+name)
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
 me=bpy.data.meshes.new('GW_'+name)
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
# High timber road and split mill route.
def deck(n,w,d):
 begin()
 for j in range(2*d):
  y=j*.5-d*.5+.25
  for i in [-1,1]:
   box((w*.25*i,y,-.1),(w*.5-.012,.489,.2),rng.choice(['oak','plaster','oak','sand']))
   for x in (.2,w*.5-.19):pole(x*i,y,0,.012,.041,'bronze',n=6)
 for i in [-1,1]:
  x=(w*.5-.28)*i
  box((x,0,-.36),(.35,d,.37),'bark')
  for a in [-1,1]:
   pole(x,(d*.5-.23)*a,-7,6.85,.224,'wood')
 end(n)
deck('Span',4,8)
deck('Court',8,8)
deck('Landing',4,4)
deck('Step',4,2)
begin()
for j in range(16):
 box((0,j*.5-3.75,j*.125-.025),(4,.497,.3),'oak' if j%3 else 'plaster')
 box((0,j*.5-3.966,j*.125+.123),(4,.05,.018),'sand')
for i in [-1,1]:
 for h in [-.33,1]:
  rod((1.92*i,-4,h),(1.92*i,4,h+2),.079 if h>0 else .17,'bark')
 for j in range(5):
  x,y,z=1.92*i,j*2-4,j*.5
  pole(x,y,z-.35,1.5,.095,'wood')
  pole(x,y,z+.95,.11,.119,'sand')
end('Rise')
begin()
for j in [-2,0,2]:
 pole(0,j,-.3,1.44,.113,'bark')
 for z in [.78,.88,.98]:pole(0,j,z,.081,.133,'sand')
for j in [-2,0]:
 for z in [.44,.93]:
  limb([(0,j,z),(0,j+1,z-.15),(0,j+2,z)],[.05]*3,'sand')
end('Rail')
begin()
pole(0,0,-14,37,2.19,'bark',1.18,14)
for i in range(12):
 a=tau*i/12;x=cos(a);y=sin(a)
 limb([(4*x,4*y,-10),(2*x,2*y,-4),(1.77*x,1.77*y,5),(1.48*x,1.48*y,16)],[.82,.69,.4,.26],rng.choice(['wood','bark','oak']))
 z=6+i*.89
 rod((0,0,z),(4*x,4*y,z+3),.59,'bark',.18)
 for j in range(4):ball((x*4+rng.uniform(-2,2),y*4+rng.uniform(-2,2),z+3.1+j*.33),(2.7,2.7,1.13),rng.choice(['meadow','leaf','moss','pear']),2)
for i in range(7):
 a=tau*i/7
 ball((2*cos(a),2*sin(a),1.1),(.78,.68,.23),'moss')
end('Cedar')
begin()
box((0,0,-3),(6,4,6),'bark')
for i in range(15):
 box((i*.4-2.8,0,1.59),(.394,4,3.2),'wood' if i%2 else 'oak')
for s in [-1,1]:
 for z in [.2,2.72,3.09]:box((0,s*2,z),(6.22,.3,.23),'bark')
 for x in [-2.81,-1.1,1.1,2.81]:
  pole(x,s*2,0,3.3,.148,'bark')
  pole(x,s*2,2.55,.22,.17,'brass')
 for x in [-2,2]:
  box((x,s*2,1.68),(1.16,.15,1.25),'dawn')
  for j in [-1,0,1]:box((x+j*.49,s*2.11,1.68),(.079,.1,1.27),'bark')
  box((x,s*2.13,1.68),(1.18,.11,.09),'bronze')
 box((0,s*2,1.23),(1.77,.18,2.46),'ink')
 for j in [-1,1]:
  rod((0,s*2.4,5.33),(3.56*j,s*2.4,2.96),.18,'oak')
  box((j*.77,s*2.19,2.26),(.34,.08,1.27),'lime')
  box((j*.77,s*2.26,2.26),(.2,.03,.2),'leaf',.01,ry(pi/4))
 for i in range(8):
  x=i*.45+.21
  for j in range(9):
   box((s*x,j*.56-2.24,5.34-x*.67),(.59,.55,.18),rng.choice(['leaf','moss','meadow']),.043,ry(s*.588))
 for i in range(5):
  box((0,0,3.37+i*.39),(5.47-i*1.06,4.06,.39),'wood')
end('Lodge')
begin()
for x in [-.59,.59]:
 for r in [1.65,1.88]:ring((x,0,0),r,.106,'oak',ry(pi/2),24)
 for j in range(8):
  a=j*pi/4
  rod((x,0,0),(x,1.85*cos(a),1.85*sin(a)),.09,'wood')
for j in range(24):
 a=j*tau/24
 box((0,1.94*cos(a),1.94*sin(a)),(1.44,.42,.15),'plaster',.025,rx(a))
rod((-1.6,0,0),(1.6,0,0),.32,'bronze')
finish('Wheel','axle X')
begin()
box((0,0,-.4),(58,66,.66),'river')
for j in range(400):box((rng.uniform(-26,26),rng.uniform(-30,30),0),(.097,rng.uniform(.25,1.6),.027),rng.choice(['water','foam','turquoise']),0)
end('Stream')
begin()
for i in range(5):
 for j in range(5-i):
  x=.44*(j-(4-i)*.5);z=.24+i*.38
  rod((x,-1.4,z),(x,1.4,z),.225,'bark')
  rod((x,-1.43,z),(x,1.43,z),.19,'sand')
  rod((x,-1.45,z),(x,1.45,z),.099,'oak')
end('Logs')
begin()
for j in [1,2,3,4]:
 pole(0,0,j*.058,.059,1.32-j*.16,'plaster' if j%2 else 'sand',n=16)
pole(0,0,-5.6,5.66,1.7,'bark',1.34,16)
for j in range(11):
 a=tau*j/11
 ball((1.2*cos(a),1.2*sin(a),.09),(.27,.32,.16),'moss')
end('Stump')
for n,o in items.items():
 o.data.transform(turn);export([o],root/'FBX'/(o.name+'.fbx'));o.data.transform(turn.inverted())
placements=[]
def put(n,x,y,z=.75,a=0):
 o=bpy.data.objects.new('GW_'+n,items[n].data);demo.objects.link(o)
 o.location=(x,y,z);o.rotation_euler.z=a
 placements.append(dict(module='GW_'+n,position=[x,z,y],yaw=-math.degrees(a)))
def p(n,x,z,h=0,a=0):put(n,x,z,h,a)
p('Stream',1,17,-4.6)
p('Span',0,4)
p('Rise',0,20)
p('Span',0,36,2)
for s in [-1,1]:
 for z,h in [(2,0),(6,0),(34,2),(38,2)]:p('Rail',1.93*s,z,h)
for z,h in [(12,0),(28,2)]:
 p('Court',0,z,h)
 p('Landing',6,z,h);p('Step',9,z,h,pi/2);p('Landing',12,z,h)
 p('Lodge',-6.07,z,h,pi/2)
 for i in [-1,1]:
  p('Rail',7,z+1.92*i,h,pi/2)
  p('Rail',13.94,z+2*i,h)
 p('Step',12,15 if z==12 else 25,h)
p('Rise',12,20)
p('Wheel',6,16.35,-1.66,pi/2)
p('Logs',-2.7,14,0)
p('Stump',-2.42,29,2)
for x,z in [(-6,3),(6,4),(-5,20),(6,22),(-6,36),(5,36),(17,18),(16,32),(-13,15),(-12,30),(0,48),(10,45),(-10,44)]:
 p('Cedar',x,z,0, .28*x)
p('Lodge',10,40,2)
p('Lodge',-9,39,3)
bpy.context.view_layer.update()
for o in demo.objects:o.matrix_world=turn@o.matrix_world
bpy.context.view_layer.update();export(demo.objects,root/'Approach.fbx')
for o in demo.objects:o.matrix_world=turn.inverted()@o.matrix_world
bpy.context.view_layer.update()
(root/'modules.json').write_text(json.dumps(dict(unity=placements,modules=spec,palette=palette),indent=2))
kit.hide_render=kit.hide_viewport=True
sc.world=bpy.data.worlds.new('Mist');sc.world.color=(.52,.42,.72)
sun=bpy.data.objects.new('Sun',bpy.data.lights.new('Sun','SUN'));studio.objects.link(sun)
sun.rotation_euler=(.64,-.62,-.5);sun.data.energy=3.4;sun.data.angle=.15;sun.data.color=(1,.83,.64)
sc.render.engine='CYCLES';sc.cycles.samples=2;sc.cycles.max_bounces=2;sc.cycles.use_denoising=True
sc.render.resolution_x=1440;sc.render.resolution_y=810;sc.render.resolution_percentage=100
sc.render.resolution_percentage=54
sc.world.color=(.29,.37,.62)
sc.world.color=(.77,.82,.94);sc.view_settings.exposure=1.27
for name,pos,aim in [('Entry',(1,-4,5),(0,13,1)),('Village',(4,7,4),(-3,16,1.8)),('Fork',(1,8,6),(7,16,0)),('Wheel',(3,9,3),(6,16,0)),('Route',(5.5,19.99,39),(5.5,20,0))]:
 for tree in demo.objects:
  if tree.name.startswith('GW_Cedar'):tree.hide_render=name=='Route'
 cam=bpy.data.objects.new(name,bpy.data.cameras.new(name));studio.objects.link(cam)
 cam.location=pos;cam.data.lens=12 if name=='Route' else 27;cam.rotation_euler=(V(aim)-V(pos)).to_track_quat('-Z','Y').to_euler()
 sc.camera=cam;sc.render.filepath=str(root/(name+'.png'))
 bpy.ops.render.render(write_still=True)
for tree in demo.objects:tree.hide_render=False
sc.camera=bpy.data.objects['Entry']
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Approach.blend'),compress=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
for name in items:
 bpy.ops.import_scene.fbx(filepath=str(root/'FBX'/('GW_'+name+'.fbx')))
 o=bpy.context.selected_objects[0]
 assert len(o.data.polygons)==spec[name]['triangles'],name
 bpy.data.objects.remove(o,do_unlink=True)
bpy.ops.import_scene.fbx(filepath=str(root/'Approach.fbx'))
assert len(bpy.context.selected_objects)==len(placements)
print('PASS',len(items),len(placements))
